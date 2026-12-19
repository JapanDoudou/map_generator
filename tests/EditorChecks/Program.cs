using System;
using System.IO;
using System.Threading;
using MapGenerator.Editor.Generation;
using MapGenerator.Editor.Adapters.Core;

var request = new MapRequest(1024, 77, 3, 75000, 12, 0.22, 1, -2400, 4200);
var map = Generate(new TerrainGenerator());
var alternate = Generate(new Alternate());
if (map.Colors.Length != 3 * 1024 * 1024 || map.Heights.Length != 1024 * 1024 || map.Regions.Length != 1024 * 1024)
    throw new InvalidOperationException("MG-087 shape");
if (map.Colors.AsSpan().SequenceEqual(alternate.Colors) || alternate.Heights[0] != 123)
    throw new InvalidOperationException("MG-087 replacement");
File.WriteAllBytes(args[0], map.Colors);

MapFrame Generate(IMapGenerator generator) => generator.Generate(request, CancellationToken.None);

internal sealed class Alternate : IMapGenerator
{
    public MapFrame Generate(MapRequest request, CancellationToken token)
    {
        int count = request.Side * request.Side;
        var heights = new short[count];
        Array.Fill(heights, (short)123);
        return new(request, new byte[count * 3], heights, new int[count]);
    }
}
