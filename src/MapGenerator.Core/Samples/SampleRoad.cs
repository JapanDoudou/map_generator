using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public sealed record SampleRoad(RoadPath Path, int Width, IReadOnlySet<RoadPoint> Cells)
{
    internal static RoadGrid Terrain(SampleMap map, CancellationToken token)
    {
        var heights = map.Elevation;
        RoadTile Sample(int x, int y)
        {
            var terrain = (Ground)map.Terrain[x, y];
            double grade = 0;
            void Measure(int u, int v)
            {
                if ((Ground)map.Terrain[u, v] == Ground.Land)
                    grade = Math.Max(grade, Math.Abs(heights[x, y] - heights[u, v]) / heights.Grid.MetersPerTile);
            }
            if (x > 0)
                Measure(x - 1, y);
            if (y > 0)
                Measure(x, y - 1);
            if (x + 1 < heights.Grid.Width)
                Measure(x + 1, y);
            if (y + 1 < heights.Grid.Height)
                Measure(x, y + 1);
            // Broad patches of difficult ground complement the local elevation gradient.
            double cover = 1 + ValueNoise.Sample(x, y, 31);
            return new(terrain, grade, Reserved: map.Occupation[x, y] != 0,
                Depth: terrain == Ground.River ? 2 : 0, Resistance: 0.65 * cover * cover);
        }

        return new RoadGrid(heights.Grid, Sample, new(Slope: 0.24, MaxGrade: 5), token);

    }

    internal static readonly NetworkOptions Options = new(Width: 3, Turn: 0, Crossings: new(16, 12, 0.5));
    internal static TownEntrance ReferenceEntrance(int site, Heading side, int width)
    {
        var (x, y, size) = SampleMap.Sites[site];
        return TownEntrance.Create(x, y, size, side, width);
    }

    internal static readonly RoadAccess West = ReferenceEntrance(0, Heading.East, 3).Access;
    internal static readonly RoadAccess East = ReferenceEntrance(1, Heading.West, 3).Access;

    public static SampleRoad Build(SampleMap map, CancellationToken token = default)
    {
        var grid = Terrain(map, token);
        var route = GateRouter.Connect(grid, [West], [East], Options.Turn, token, Options.Width, Options.Crossings)
            ?? throw new InvalidOperationException("No sample route.");
        return new(route.Path, Options.Width, new RoadSurface(grid, Options.Width).Raster(route.Path));
    }
}
