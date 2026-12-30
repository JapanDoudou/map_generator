using MapGenerator.Core;
using static Assertions;

internal static class WorldCityChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile
        {
            Grid = new(377, 351),
            Seed = 77,
            City = new() { Side = 32 },
            CitiesPerContinent = 2,
            Terrain = new(MinimumArea: 60000)
        };
        GenerationResult? first = null;
        foreach (int threads in new[] { 1, 2, 4, 0 })
        {
            var result = GenerationPipeline.Run(profile, threads: threads, blockSize: threads == 1 ? 64 : 31);
            first ??= result;
            var network = result.Network;
            Check(result.Entities.Items.SequenceEqual(first.Entities.Items), "MG-101 entity replay");
            Check(network.Cells.SequenceEqual(first.Network.Cells), "MG-101 roads replay");
            var colors = EntityPalette.Render(result.Entities, new byte[3 * profile.Grid.Count]);
            foreach (var gate in network.Gates)
            {
                int i = 3 * (gate.Y * profile.Grid.Width + gate.X);
                Check(colors[i] == 255 && colors[i + 1] == 116 && colors[i + 2] == 92, "MG-101 visible gates");
            }
            foreach (var site in network.Sites.Where(s => s.Kind == SettlementKind.City))
            {
                Check(site.Area.Width == 32, "MG-101 footprint");
                Check(!result.Entities.At(site.Area.X, site.Area.Y).Any(e => e.Model.Key == "city"),
                    "MG-103 square city");
                var gates = site.Gates.Where(g => network.Gates.Contains(new(g.X, g.Y))).ToArray();
                var plan = CityGenerator.Generate(new(profile.City, profile.Seed, site.Number, site.Area,
                    result.Terrain.Relief.Elevation, gates));
                Check(gates.Length > 0 && plan.Houses.Count > 0 && plan.Houses.All(result.Entities.Items.Contains),
                    "MG-101 houses");
                var a = site.Area;
                for (int y = a.Y; y < a.Bottom; y++)
                    for (int x = a.X; x < a.Right; x++)
                    {
                        bool indexed = result.Entities.At(x, y).Any(e => e.Model.Key == "city");
                        Check(indexed == plan.Footprint.Contains(new(x, y)), "MG-103 city index");
                    }
                if (threads == 0)
                {
                    var hotel = plan.Houses.Single(h => h.Model.Key == "hotel");
                    Check(result.Entities.Remove($"city-{site.Number}"), "MG-103 remove");
                    Check(result.Entities.At(hotel.X, hotel.Y).SequenceEqual([hotel]), "MG-103 preserve hotel");
                }
                var interior = network.Cells.Keys.Where(p => p.X >= a.X && p.X < a.Right && p.Y >= a.Y && p.Y < a.Bottom);
                Check(plan.Streets.SetEquals(interior), "MG-101 interior roads");
            }
        }
    }
}
