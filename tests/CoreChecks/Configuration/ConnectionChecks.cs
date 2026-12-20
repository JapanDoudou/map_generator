using MapGenerator.Core;
using static Assertions;
using static MapGenerator.Core.ConnectionRule;

internal static class ConnectionChecks
{
    internal static void Run()
    {
        var settings = new ConnectionSettings();
        Check(settings.Resolve(3)[1, 2] == Forbidden, "MG-043 isolated");
        var partial = settings with { Preset = ConnectionPreset.Partial };
        var plan = partial.Resolve(3);
        Check(plan[2, 1] == Allowed && plan[1, 3] == Forbidden && plan[3, 2] == Forbidden, "MG-043 partial");
        var connected = settings with { Preset = ConnectionPreset.Connected };
        var chain = connected.Resolve(4);
        Check(chain[1, 2] == Required && chain[3, 2] == Required && chain[3, 4] == Required && chain[1, 4] == Allowed, "MG-043 chain");
        var custom = connected with { Pairs = [new(2, 1, Forbidden), new(1, 3, Required)] };
        Check(custom.Resolve(3)[1, 2] == Forbidden && custom.Resolve(3)[3, 1] == Required, "MG-043 override");
        Reject<ArgumentException>(() => _ = plan[0, 1], "MG-043 ocean");
        Reject<ArgumentException>(() => _ = plan[1, 1], "MG-043 self");
        Reject<ArgumentException>(() => _ = plan[4, 1], "MG-043 absent");
        foreach (var invalid in new[]
        {
            partial with { Pairs = [new(1, 3, Required)] },
            partial with { Pairs = [new(3, 2, Allowed)] },
            settings with { Pairs = [new(1, 2, Allowed), new(2, 1, Forbidden)] },
            settings with { Pairs = [new(1, 2, (ConnectionRule)99)] },
            settings with { Preset = (ConnectionPreset)99 },
            settings with { Pairs = null! }
        })
            Reject<ArgumentException>(() => invalid.Resolve(3), "MG-043 conflict");
        var profile = new WorldProfile { Continents = new(2, 4), Connections = custom };
        Reject<ArgumentException>(profile.Validate, "MG-043 missing continent");
        Check(partial.Resolve(2)[1, 2] == Forbidden, "MG-043 only two");
        settings.Resolve(1);
    }
}
