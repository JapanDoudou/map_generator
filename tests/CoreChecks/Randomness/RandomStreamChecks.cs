using MapGenerator.Core;
using static Assertions;

internal static class RandomStreamChecks
{
    internal static void Run()
    {
        var terrain = new RandomStream(42, "relief", 7);
        ulong[] reference = [0xbeb15e6787a045c8, 0x2e3939b67baa5a75, 0x3e76bc9f0bb5a81b];
        var vegetation = new RandomStream(42, "vegetation", 7);
        Check(vegetation.Next() != reference[0], "MG-007 domain");
        var replay = new RandomStream(42, "relief", 7);
        foreach (ulong expected in reference)
        {
            Check(terrain.Next() == expected, "MG-007 v1");
            vegetation.Next();
            Check(replay.Next() == expected, "MG-007 isolation");
        }
        Check(new RandomStream(42, "relief", 8).Next() != reference[0], "MG-007 entity");
        Check(new RandomStream(43, "relief", 7).Next() != reference[0], "MG-007 seed");
        Reject<ArgumentException>(() => _ = new RandomStream(0, ""), "MG-007 empty domain");
    }
}
