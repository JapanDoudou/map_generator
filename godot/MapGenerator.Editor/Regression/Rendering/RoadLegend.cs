using MapGenerator.Core;

namespace MapGenerator.Editor;

internal static class RoadLegend
{
    internal static (string Label, int Color) Describe(SampleMap map, SampleNetwork network, RoadPoint point, RoadKind kind)
    {
        if (network.Gates.Contains(point))
            return ("Porte", 0xffc04b);
        if (map.Occupation[point.X, point.Y] != 0)
            return ("Rue", 0xe7a654);
        if ((Ground)map.Terrain[point.X, point.Y] == Ground.River)
            return ("Pont", 0xff6344);
        if (network.Wear.Changed.Contains(point))
            return ("Sentier usé", 0xb47c47);
        return kind == RoadKind.Track ? ("Chemin", 0xfff3cf) : ("Route", 0xffdf75);
    }
}
