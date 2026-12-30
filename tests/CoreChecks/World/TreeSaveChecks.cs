using MapGenerator.Core;
using static Assertions;

internal static class TreeSaveChecks
{
    internal static void Run()
    {
        var source = new EntityStore(new(12, 12));
        var oak = new WorldEntity("oak-a", new("oak", 3, 3, 1, 2), 4, 5, Heading.North);
        var other = oak with { Id = "oak-b", X = 6 };
        source.Add(oak);
        source.Add(other);
        source.Add(new("house", new("house", 1, 1, 0, 0), 9, 9, Heading.North));
        var game = new TreeSave(source, "77");
        game.Destroy(oak.Id);
        var json = game.Write();
        var replay = TreeSave.Read(source, "77", json);
        var active = replay.Build();
        Check(active.Items.Select(i => i.Id).SequenceEqual(["oak-b", "house"]), "MG-061 replay");
        Check(!active.TreeBlocks2D(4, 5) && !active.TreeBlocks3D(4, 5), "MG-061 cut");
        Check(active.TreeBlocks2D(5, 5) && active.TreeBlocks3D(6, 5), "MG-061 shared");
        Check(source.At(5, 5).Count == 2 && source.TreeBlocks3D(4, 5), "MG-061 original");
        replay.Restore(oak.Id);
        Check(TreeSave.Read(source, "77", replay.Write()).Build().At(5, 5).Count == 2, "MG-061 restore");
        Reject<InvalidDataException>(() => TreeSave.Read(source, "78", json), "MG-061 wrong map");
        Reject<InvalidDataException>(() => TreeSave.Read(source, "77", json.Replace("\"Version\":1", "\"Version\":2")), "MG-061 version");
        foreach (string invalid in new[] { "house", "missing", "oak-a\",\"oak-a" })
            Reject<InvalidDataException>(() => TreeSave.Read(source, "77", json.Replace("oak-a", invalid)), "MG-061 invalid id");
        Reject<InvalidDataException>(() => TreeSave.Read(source, "77", "{"), "MG-061 damaged");
        Reject<ArgumentException>(() => game.Destroy("house"), "MG-061 protected");
        game.Destroy(other.Id);
        replay.Destroy(other.Id);
        replay.Destroy(oak.Id);
        Check(game.Write() == replay.Write(), "MG-061 stable order");
    }
}
