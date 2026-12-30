using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

internal static class ParcelPlanner
{
    private static readonly EntityModel[] Services = [Service("hotel"), Service("grocer"), Service("smith")];

    private static EntityModel Service(string key)
    {
        var house = SettlementEntities.House;
        return new(key, house.Width, house.Height, house.AnchorX, house.AnchorY);
    }

    internal static IReadOnlyList<WorldEntity> Settle(List<WorldEntity> buildings, TileArea plaza, int number)
    {
        int Distance(WorldEntity building) =>
            Math.Abs(building.X - Math.Clamp(building.X, plaza.X, plaza.Right - 1)) +
            Math.Abs(building.Y - Math.Clamp(building.Y, plaza.Y, plaza.Bottom - 1));

        // Stable ties retain the seeded parcel order.
        int rank = 0;
        foreach (int i in Enumerable.Range(0, buildings.Count).OrderBy(i => Distance(buildings[i])).Take(Services.Length))
        {
            var model = Services[rank++];
            buildings[i] = buildings[i] with { Model = model, Id = $"{model.Key}-{number}" };
        }
        return buildings.AsReadOnly();
    }

    // The house anchor is the threshold on the south wall before rotation.
    internal static List<WorldEntity> Divide(CityGenerationRequest request, List<IReadOnlyList<RoadPoint>> blocks,
        HashSet<RoadPoint> streets, CancellationToken token)
    {
        var random = new RandomStream(request.Seed, "city.parcels.v1", (ulong)request.Number);
        var occupied = new HashSet<RoadPoint>(streets);
        var lots = new List<WorldEntity>();
        foreach (var block in blocks)
            foreach (var p in block)
            {
                token.ThrowIfCancellationRequested();
                if (occupied.Contains(p))
                    continue;
                for (int i = 0; i < CityGenerator.Steps.Length; i++)
                {
                    var step = CityGenerator.Steps[i];
                    if (!streets.Contains(new(p.X - step.X, p.Y - step.Y)))
                        continue;
                    var house = new WorldEntity($"house-{request.Number}-{lots.Count + 1}",
                        SettlementEntities.House, p.X, p.Y, (Heading)i);
                    if (!Fits(house.Area, request.Area, occupied))
                        continue;
                    var a = house.Area;
                    for (int y = a.Y; y < a.Bottom; y++)
                        for (int x = a.X; x < a.Right; x++)
                            occupied.Add(new(x, y));
                    lots.Add(house);
                    break;
                }
            }
        for (int i = lots.Count - 1; i > 0; i--)
        {
            int j = (int)(random.Next() % (uint)(i + 1));
            (lots[i], lots[j]) = (lots[j], lots[i]);
        }
        return lots;
    }

    private static bool Fits(TileArea a, TileArea city, HashSet<RoadPoint> occupied)
    {
        if (a.X < city.X || a.Y < city.Y || a.Right > city.Right || a.Bottom > city.Bottom)
            return false;
        for (int y = a.Y; y < a.Bottom; y++)
            for (int x = a.X; x < a.Right; x++)
                if (occupied.Contains(new(x, y)))
                    return false;
        return true;
    }
}
