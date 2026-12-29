using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

internal static class ParcelPlanner
{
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
