using MapGenerator.Core;

internal static class ParcelChecks
{
    internal static void Run()
    {
        var request = new CityGenerationRequest(new() { Buildings = 100 }, 77, 2, new(3, 5, 64, 64),
            new(new(75, 80)), []);
        var city = CityGenerator.Generate(request);
        Check(city.Houses.Count > 4 && city.Houses.Count == city.Parcels.Count);
        var occupied = new HashSet<RoadPoint>(city.Streets);
        foreach (var house in city.Houses)
        {
            var a = house.Area;
            Check(a.X >= 3 && a.Y >= 5 && a.Right <= 67 && a.Bottom <= 69);
            Check(city.Parcels.Contains(a));
            for (int y = a.Y; y < a.Bottom; y++)
                for (int x = a.X; x < a.Right; x++)
                    Check(occupied.Add(new(x, y)));
            var door = new[] { new RoadPoint(house.X, a.Bottom), new(a.X - 1, house.Y),
                new(house.X, a.Y - 1), new(a.Right, house.Y) };
            Check(city.Streets.Contains(door[(int)house.Orientation]));
        }
        foreach (int percent in new[] { 0, 65 })
        {
            var other = CityGenerator.Generate(request with { Profile = new() { Buildings = percent } });
            Check(other.Parcels.SequenceEqual(city.Parcels));
            Check(other.Houses.Count == (city.Parcels.Count * percent + 50) / 100);
        }
    }

    private static void Check(bool success)
    {
        if (!success)
            throw new InvalidOperationException("MG-049 parcel regression");
    }
}
