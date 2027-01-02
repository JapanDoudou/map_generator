using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using MapGenerator.Core;
using MapGenerator.Editor.Generation;

namespace MapGenerator.Editor.Adapters.Core;

internal sealed class TreeSession(EntityStore source, byte[] colors, MapRequest request, ProgressionSettings? progression,
    CampSettings? camps, ExplorationSettings? exploration, WorldNames names)
{
    // Preserve the existing keys when no extra sites are requested. File paths alone do not describe the world.
    private readonly string world = Convert.ToHexString(SHA256.HashData(Identity(request, progression, camps, exploration)));

    private static byte[] Identity(MapRequest request, ProgressionSettings? progression, CampSettings? camps,
        ExplorationSettings? exploration)
    {
        if (exploration is { Active: true })
            return JsonSerializer.SerializeToUtf8Bytes(new { request, progression, camps, exploration });
        if (camps is { Connected: > 0 } or { Isolated: > 0 })
            return JsonSerializer.SerializeToUtf8Bytes(new { request, progression, camps });
        return progression == null
            ? JsonSerializer.SerializeToUtf8Bytes(request)
            : JsonSerializer.SerializeToUtf8Bytes(new { request, progression });
    }

    internal EntityView Open(CancellationToken token) => View(source, new(source, world), token);

    private EntityView View(EntityStore active, TreeSave save, CancellationToken token)
    {
        var rendered = TerrainGenerator.RenderEntities(active, colors, names, token);
        return rendered with { EditTree = Edit, Inspect = Inspect };

        WorldEntity? TreeAt(int index) =>
            source.At(index % source.Grid.Width, index / source.Grid.Width).FirstOrDefault(item => item.Model.IsTree);

        string? Inspect(int index)
        {
            var text = rendered.Inspect(index);
            if (text == null && TreeAt(index) is { } tree)
                return $"Arbre coupé · {tree.Id} · Clic droit pour restaurer";
            return text;
        }

        EntityView? Edit(int index, bool reload, string directory, CancellationToken cancellation)
        {
            string path = Path.Combine(directory, world + ".json");
            if (reload)
            {
                if (!File.Exists(path))
                    throw new FileNotFoundException("Aucune sauvegarde pour ce monde.");
                var loaded = TreeSave.Read(source, world, File.ReadAllText(path));
                return View(loaded.Build(cancellation), loaded, cancellation);
            }
            if (TreeAt(index) is not { } tree)
                return null;
            var next = TreeSave.Read(source, world, save.Write());
            if (!next.Restore(tree.Id))
                next.Destroy(tree.Id);
            var result = View(next.Build(cancellation), next, cancellation);
            Directory.CreateDirectory(directory);
            string temp = path + "." + Guid.NewGuid() + ".tmp";
            try
            {
                File.WriteAllText(temp, next.Write());
                cancellation.ThrowIfCancellationRequested();
                File.Move(temp, path, true);
            }
            finally
            {
                File.Delete(temp);
            }
            return result;
        }
    }
}
