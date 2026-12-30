using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace MapGenerator.Core;

// The published source stays read-only for the lifetime of the session.
public sealed class TreeSave
{
    private sealed record Document(int Version, string World, string[] Removed);
    private const int Version = 1;
    private readonly EntityStore source;
    private readonly string world;
    private readonly SortedSet<string> removed = new(StringComparer.Ordinal);

    public TreeSave(EntityStore source, string world)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(world);
        this.source = source;
        this.world = world;
    }

    public void Destroy(string id)
    {
        if (!source.IsTree(id))
            throw new ArgumentException($"Unknown tree '{id}'.", nameof(id));
        removed.Add(id);
    }

    public bool Restore(string id) => removed.Remove(id);

    public EntityStore Build(CancellationToken token = default) => source.WithoutTrees(removed, token);

    public string Write() => JsonSerializer.Serialize(new Document(Version, world, removed.ToArray()));

    public static TreeSave Read(EntityStore source, string world, string json)
    {
        Document? data;
        try
        {
            data = JsonSerializer.Deserialize<Document>(json);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Sauvegarde illisible.", error);
        }
        if (data?.Version != Version || data.World != world || data.Removed == null)
            throw new InvalidDataException("Version ou monde incompatible, ou liste des arbres absente.");
        var save = new TreeSave(source, world);
        foreach (string id in data.Removed)
            if (id == null || !source.IsTree(id) || !save.removed.Add(id))
                throw new InvalidDataException($"Arbre inconnu ou répété dans la sauvegarde « {id} ».");
        return save;
    }
}
