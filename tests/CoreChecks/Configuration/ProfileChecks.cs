using MapGenerator.Core;
using static Assertions;

internal static class ProfileChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile
        {
            Continents = new(1, 3),
            Biomes = new(2, 2),
            Caves = new(0, 0),
            Dungeons = new(1, 1),
            Villages = new(2, 5),
            VillageOverrides = new() { [1] = new(0, 0) }
        };
        profile.Validate();
        Check(profile.VillagesFor(1) == new CountRange(0, 0) && profile.VillagesFor(2) == profile.Villages, "MG-006 priority");
        foreach (var invalid in new[]
        {
            profile with { Continents = new(0,1) }, profile with { Biomes = new(1,2) },
            profile with { Caves = new(-1,0) }, profile with { Dungeons = new(0,1) },
            profile with { Villages = new(3,2) }, profile with { VillageOverrides = new() { [4] = new(1,1) } },
            profile with { VillageOverrides = new() { [1] = new(-1,0) } }
        })
            Reject<ArgumentException>(() => invalid.Validate(), "MG-006 invalid profile");
        Reject<ArgumentException>(() => (profile with { MemoryBudgetBytes = 0 }).Validate(), "MG-009 zero");
    }
}
