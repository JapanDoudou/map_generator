using System.Collections.Generic;

namespace MapGenerator.Core;

public enum SettlementKind { City, Village }

public sealed record Settlement(SettlementKind Kind, int Number, TileArea Area, IReadOnlyList<Gate> Gates, int Score)
{
    public string Id => Kind == SettlementKind.City ? $"city-{Number}" : $"village-{Number}";
}
