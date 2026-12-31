using MapGenerator.Core;
using static Assertions;

internal static class ProgressionChecks
{
    internal static void Run()
    {
        string json = File.ReadAllText("profiles/progression.json");
        var profile = ProfileJson.Read("{\"version\":1,\"grid\":{\"width\":1024,\"height\":1024},\"progression\":" + json + "}");
        var settings = ProfileJson.Read(ProfileJson.Write(profile)).Progression!;
        var rule = settings.Rules.Single();
        Check(rule.Id == "hauts-plateaux" && rule.Mode == ObjectiveMode.Any && rule.Objectives.Count == 2, "MG-117 profile");
        Check(rule.Covers(3, 167784, new(7, 8), new(8, 8)) && rule.Covers(167784, 3, new(8, 8), new(7, 8)),
            "MG-117 every entrance and return");
        Check(!rule.Covers(3, 4, new(7, 8), new(8, 8)), "MG-117 unrelated");
        void Invalid(ProgressionSettings invalid) => Reject<ArgumentException>(() => (profile with { Progression = invalid }).Validate(),
            "MG-117 invalid");
        Invalid(settings with { Version = 2 });
        Invalid(settings with { StartTerritory = 0 });
        Invalid(settings with { Rules = [rule, rule] });
        Invalid(settings with { Rules = [rule with { Scope = FrontierScope.Passage }] });
        Invalid(settings with { Rules = [rule with { Source = rule.Target }] });
        Invalid(settings with { Rules = [rule with { Objectives = [] }] });
        Invalid(settings with { Rules = [rule with { Objectives = [new(ObjectiveKind.Dungeon, "x", "city-1")] }] });
        Invalid(settings with { Rules = [rule with { Objectives = [new(ObjectiveKind.CityEvent, " ")] }] });
        Invalid(settings with { Rules = [rule with { Barrier = (BarrierKind)8 }] });
        Replay(rule);
    }

    private static void LocalPassage(NaturalTerrain world, WorldProfile old, FrontierRule rule)
    {
        for (int y = 0; y < old.Grid.Height; y++)
            for (int x = 1; x < old.Grid.Width; x++)
            {
                var a = world.Territories[x - 1, y];
                var b = world.Territories[x, y];
                if (a == null || b == null || a.Id == b.Id)
                    continue;
                var local = rule with
                {
                    Source = a.Id,
                    Target = b.Id,
                    Scope = FrontierScope.Passage,
                    Passage = new(x - 1, y, x, y)
                };
                var setup = old with { Progression = new(1, a.Id, [local]) };
                var gate = NaturalTerrain.Generate(setup).Progression!.Rules.Single();
                Check(gate.Covers(a.Id, b.Id, new(x - 1, y), new(x, y)), "MG-117 local passage");
                var wrong = local with { Passage = new(x, y, x - 1, y) };
                Reject<ArgumentException>(() => NaturalTerrain.Generate(setup with { Progression = new(1, a.Id, [wrong]) }),
                    "MG-117 wrong direction");
                return;
            }
        Check(false, "MG-117 missing border");
    }

    private static void Replay(FrontierRule rule)
    {
        var old = ProfileJson.Read("""
            {"version":1,"seed":77,"grid":{"width":97,"height":83},"continents":{"min":2,"max":2},
              "connections":{"preset":"Connected"}}
            """);
        Check(!ProfileJson.Write(old).Contains("progression"), "MG-117 unchanged legacy profile");
        var first = NaturalTerrain.Generate(old);
        Check(first.Progression == null, "MG-117 free");
        LocalPassage(first, old, rule);
        var axis = first.Bridges.Single().Axis;
        var a = axis[0];
        var b = axis[^1];
        int source = first.Territories[a.X, a.Y]!.Id;
        int target = first.Territories[b.X, b.Y]!.Id;
        var gate = rule with
        {
            Scope = FrontierScope.Passage,
            Passage = new(a.X, a.Y, b.X, b.Y),
            Source = source,
            Target = target,
            Mode = ObjectiveMode.All,
            Barrier = BarrierKind.Geographic
        };
        var settings = new ProgressionSettings(1, source, [gate]);
        var profile = old with { Progression = settings };
        var replay = NaturalTerrain.Generate(ProfileJson.Read(ProfileJson.Write(profile)), 2, 13);
        var resolved = replay.Progression!.Rules.Single();
        Check(resolved.Covers(source, target, a, b) && resolved.Covers(target, source, b, a), "MG-117 specific gate");
        Check(!resolved.Covers(source, target, a, new(b.X + 1, b.Y)), "MG-117 other entrance");
        Check(axis.SequenceEqual(replay.Bridges.Single().Axis), "MG-117 preserve bridge");
        for (int y = 0; y < old.Grid.Height; y++)
            for (int x = 0; x < old.Grid.Width; x++)
                Check(first.Territories[x, y]?.Id == replay.Territories[x, y]?.Id &&
                    first.Relief.Elevation[x, y] == replay.Relief.Elevation[x, y], "MG-117 replay");
        Reject<ArgumentException>(() => NaturalTerrain.Generate(profile with { Progression = settings with { StartTerritory = 1 } }),
            "MG-117 missing territory");
        try
        {
            NaturalTerrain.Generate(profile with { Connections = new() });
            Check(false, "MG-117 isolated");
        }
        catch (ArgumentException error)
        {
            Check(error.Message.Contains("hauts-plateaux") && error.Message.Contains("interdit"), "MG-117 isolated diagnostic");
        }
    }
}
