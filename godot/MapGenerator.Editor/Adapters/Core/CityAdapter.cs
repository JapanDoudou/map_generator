using System.Linq;
using System.Threading;
using MapGenerator.Core;
using MapGenerator.Editor.Generation;

namespace MapGenerator.Editor.Adapters.Core;

internal sealed class CityAdapter : ICityGenerator
{
    public CitySettings Standard => Settings(new());
    public CitySettings Read(string json) => Settings(CityProfile.Read(json));
    public string Write(CitySettings settings) => Profile(settings).Write();

    public CityFrame Generate(CitySettings settings, ulong seed, int relief, int[] gates, CancellationToken token)
    {
        var result = CityPreview.Generate(Profile(settings), seed, relief, gates.Select(g => (Heading)g).ToArray(), token);
        var plan = result.Layout;
        var plaza = plan.Plaza;
        var places = plan.Houses.Where(h => h.Model.Key != "house")
            .OrderBy(h => h.Model.Key, System.StringComparer.Ordinal)
            .Select(h => $"{PlaceName(h.Model.Key)}  ({h.X}, {h.Y})");
        string directory = string.Join("\n", places.Prepend($"Place centrale  ({plaza.X + plaza.Width / 2}, {plaza.Y + plaza.Height / 2})"));
        return new(result.Colors, plan.Blocks.Count, plan.Parcels.Count, plan.Houses.Count, directory);
    }

    internal static string PlaceName(string key) => key switch
    {
        "hotel" => "Hôtel · violet",
        "grocer" => "Épicerie · vert",
        "smith" => "Forge · orange",
        _ => "Maison"
    };

    private static CitySettings Settings(CityProfile p) => new(p.Side, p.PlazaSide, p.Streets, p.Buildings, p.Slope);
    private static CityProfile Profile(CitySettings s) => new()
    {
        Side = s.Side,
        PlazaSide = s.Plaza,
        Streets = s.Streets,
        Buildings = s.Buildings,
        Slope = s.Slope
    };
}
