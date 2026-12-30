using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

internal static class SettlementEntities
{
    internal static readonly EntityModel House = new("house", 5, 4, 2, 3);

    internal static EntityStore Build(Grid grid, NaturalNetwork network, CancellationToken token)
    {
        var store = new EntityStore(grid)
        {
            Cities = network.Cities.Values,
            Roads = network.Cities.Count > 0 ? network.Cells.Keys : [],
            Gates = network.Cities.Count > 0 ? network.Gates : []
        };
        var city = Reservation("city", network.Sites.FirstOrDefault(s => s.Kind == SettlementKind.City)?.Area.Width ?? NaturalSites.CitySide);
        var village = Reservation("village", NaturalSites.VillageSide);
        foreach (var site in network.Sites)
        {
            token.ThrowIfCancellationRequested();
            var model = site.Kind == SettlementKind.City ? city : village;
            int x = site.Area.X + model.AnchorX;
            int y = site.Area.Y + model.AnchorY;
            var reservation = new WorldEntity($"{model.Key}-{site.Number}", model, x, y, Heading.North);
            if (site.Kind != SettlementKind.City || !network.Cities.TryGetValue(site.Number, out var layout))
            {
                store.Add(reservation);
                if (site.Kind == SettlementKind.City)
                    store.Add(new($"house-{site.Number}", House, x, y + 1, Heading.North));
                continue;
            }
            store.AddCity(reservation, layout);
            foreach (var house in layout.Houses)
            {
                token.ThrowIfCancellationRequested();
                store.Add(house);
            }
        }
        return store;
    }

    private static EntityModel Reservation(string key, int side) => new(key, side, side, side / 2, side / 2);
}
