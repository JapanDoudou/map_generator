using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public sealed record SampleRoad(RoadPath Path, int Width, IReadOnlySet<RoadPoint> Cells)
{
    public static SampleRoad Build(SampleMap map, CancellationToken token = default)
    {
        const int width = 3;
        var heights = map.Elevation;
        RoadTile Sample(int x,int y)
        {
            var terrain = (Ground)map.Terrain[x,y];
            double grade = 0;
            void Measure(int u,int v)
            {
                if ((Ground)map.Terrain[u,v] == Ground.Land)
                    grade = Math.Max(grade,Math.Abs(heights[x,y]-heights[u,v])/heights.Grid.MetersPerTile);
            }
            if (x>0) Measure(x-1,y);
            if (y>0) Measure(x,y-1);
            if (x+1<heights.Grid.Width) Measure(x+1,y);
            if (y+1<heights.Grid.Height) Measure(x,y+1);
            return new(terrain,grade,Reserved:map.Occupation[x,y]!=0,Depth:terrain==Ground.River ? 2 : 0);
        }

        var grid = new RoadGrid(heights.Grid,Sample,new(Slope:0.035,MaxGrade:5),token);
        // Facing approaches immediately outside the fixed MG-010 reservations.
        RoadAccess west = new(new(131,220,Heading.East,width),21);
        RoadAccess east = new(new(358,222,Heading.West,width),22);
        var route = GateRouter.Connect(grid,[west],[east],turn:1,token:token,width:width,
            crossings:new(16,12,0.5)) ?? throw new InvalidOperationException("No sample route.");
        return new(route.Path,width,new RoadSurface(grid,width).Raster(route.Path));
    }
}
