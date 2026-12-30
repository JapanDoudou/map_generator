using MapGenerator.Core;

internal static class ParcelChecks
{
    internal static void Run()
    {
        var request = new CityGenerationRequest(new() { Buildings = 100 }, 77, 2, new(3, 5, 64, 64),
            new(new(75, 80)), []);
        var city = CityGenerator.Generate(request);
        Check(city.Houses.Count > 4 && city.Houses.Count == city.Parcels.Count);
        string[] places = ["hotel", "grocer", "smith"];
        Assertions.Check(places.All(key => city.Houses.Count(h => h.Model.Key == key) == 1), "MG-103 missing landmarks");
        var occupied = new HashSet<RoadPoint>(city.Streets);
        foreach (var house in city.Houses)
        {
            var a = house.Area;
            Check(a.X >= 3 && a.Y >= 5 && a.Right <= 67 && a.Bottom <= 69);
            Check(city.Parcels.Contains(a));
            for (int y = a.Y; y < a.Bottom; y++)
                for (int x = a.X; x < a.Right; x++)
                    Check(city.Footprint.Contains(new(x, y)) && occupied.Add(new(x, y)));
            var door = new[] { new RoadPoint(house.X, a.Bottom), new(a.X - 1, house.Y),
                new(house.X, a.Y - 1), new(a.Right, house.Y) };
            Check(city.Streets.Contains(door[(int)house.Orientation]));
        }
        foreach (int percent in new[] { 0, 2, 4, 6, 65 })
        {
            var other = CityGenerator.Generate(request with { Profile = new() { Buildings = percent } });
            var services = other.Houses.Where(h => h.Model.Key != "house").Select(h => h.Model.Key).ToHashSet();
            Check(services.SetEquals(places.Take(other.Houses.Count)));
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
