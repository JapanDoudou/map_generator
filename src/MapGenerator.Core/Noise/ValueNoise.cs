namespace MapGenerator.Core;

internal static class ValueNoise
{
    internal static double Sample(int x, int y, int spacing)
    {
        int i = x / spacing, j = y / spacing;
        double u = Smooth((double)(x % spacing) / spacing);
        double v = Smooth((double)(y % spacing) / spacing);
        double top = double.Lerp(Value(i, j), Value(i + 1, j), u);
        double bottom = double.Lerp(Value(i, j + 1), Value(i + 1, j + 1), u);
        return double.Lerp(top, bottom, v);
    }

    private static double Smooth(double t) => t * t * (3 - 2 * t);

    private static double Value(int i, int j)
    {
        unchecked
        {
            uint hash = (uint)i * 0x9e3779b9u ^ (uint)j * 0x85ebca6bu;
            hash = (hash ^ (hash >> 16)) * 0x7feb352du;
            hash = (hash ^ (hash >> 15)) * 0x846ca68bu;
            return (hash ^ (hash >> 16)) / (double)uint.MaxValue * 2 - 1;
        }
    }
}
