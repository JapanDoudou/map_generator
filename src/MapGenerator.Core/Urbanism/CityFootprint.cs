using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

internal static class CityFootprint
{
    // Six cardinal steps cover a 5 × 4 lot from the street facing its central door.
    internal static HashSet<RoadPoint> Grow(TileArea area, HashSet<RoadPoint> streets, CancellationToken token)
    {
        var occupied = new HashSet<RoadPoint>(streets);
        var frontier = new Queue<RoadPoint>(streets);
        for (int distance = 0; distance < 6; distance++)
        {
            for (int i = frontier.Count; i > 0; i--)
            {
                token.ThrowIfCancellationRequested();
                var point = frontier.Dequeue();
                foreach (var step in CityGenerator.Steps)
                {
                    RoadPoint next = new(point.X + step.X, point.Y + step.Y);
                    if (next.X < area.X || next.X >= area.Right || next.Y < area.Y || next.Y >= area.Bottom)
                        continue;
                    if (occupied.Add(next))
                        frontier.Enqueue(next);
                }
            }
        }
        return occupied;
    }
}
