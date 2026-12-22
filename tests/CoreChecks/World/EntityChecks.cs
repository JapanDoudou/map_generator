using MapGenerator.Core;
using static Assertions;

internal static class EntityChecks
{
    internal static void Run()
    {
        var store = new EntityStore(new(130, 80));
        var model = new EntityModel("house", 5, 4, 2, 3);
        var house = new WorldEntity("house-1", model, 64, 13, Heading.North);
        store.Add(house);
        for (int y = 10; y < 14; y++)
            for (int x = 62; x < 67; x++)
                Check(ReferenceEquals(store.At(x, y).Single(), house), "MG-046 crossing x=64");
        Check(store.At(61, 13).Count == 0 && store.At(67, 10).Count == 0, "MG-046 bounds");
        Check((house with { Orientation = Heading.East }).Area == new TileArea(64, 11, 4, 5), "MG-046 east");
        Check((house with { Orientation = Heading.South }).Area == new TileArea(62, 13, 5, 4), "MG-046 south");
        var other = house with { Id = "house-2", Orientation = Heading.West };
        Check(other.Area == new TileArea(61, 11, 4, 5), "MG-046 west");
        store.Add(other);
        Check(store.At(64, 13).Count == 2, "MG-046 overlap");
        Reject<ArgumentException>(() => store.Add(house with { X = 80 }), "MG-046 duplicate");
        Reject<ArgumentOutOfRangeException>(() => store.Add(house with { Id = "outside", X = 129 }), "MG-046 partial");
        Reject<ArgumentOutOfRangeException>(() => store.Add(house with { Id = "far", X = int.MinValue }), "MG-046 overflow");
        Reject<ArgumentOutOfRangeException>(() => store.At(130, 0), "MG-046 row wrap");
        Reject<ArgumentOutOfRangeException>(() => _ = new EntityModel("bad", 5, 4, 5, 0), "MG-046 anchor");
        Reject<ArgumentException>(() => store.Add(house with { Id = " " }), "MG-046 blank ID");
        Reject<InvalidOperationException>(() => store.Add(house with { Id = "bad", Orientation = (Heading)99 }), "MG-046 heading");
        Reject<ArgumentOutOfRangeException>(() => _ = new EntityModel("bad", 5, 4, 0, -1), "MG-046 negative offset");
        Reject<ArgumentOutOfRangeException>(() => _ = new EntityModel("bad", 0, 4, 0, 0), "MG-046 empty model");
        Reject<ArgumentException>(() => EntityPalette.Render(store, []), "MG-046 RGB length");
        Reject<OperationCanceledException>(() => EntityPalette.Render(store, new byte[3 * store.Grid.Count], new(true)), "MG-046 cancel");
        Check(store.At(80, 13).Count == 0 && store.At(129, 13).Count == 0, "MG-046 atomic");
        Check(store.Remove(house.Id) && !store.Remove(house.Id), "MG-046 remove");
        Check(store.At(64, 13).Single() == other && store.At(66, 10).Count == 0, "MG-046 preserve");
        var tree = new WorldEntity("tree-1", new("tree", 3, 3, 1, 1), 128, 78, Heading.North);
        store.Add(tree);
        Check(store.At(127, 77).Single() == tree && store.At(129, 79).Single() == tree, "MG-046 tree at corner");
        Check(store.Remove(tree.Id) && store.Items.Single() == other, "MG-046 independent IDs");
    }
}
