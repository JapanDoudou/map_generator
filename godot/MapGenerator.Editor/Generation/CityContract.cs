using System.Threading;

namespace MapGenerator.Editor.Generation;

public sealed record CitySettings(int Side, int Plaza, int Streets, int Buildings, int Slope);
public sealed record CityFrame(byte[] Colors, int BlockCount, int ParcelCount, int HouseCount, string Directory);

public interface ICityGenerator
{
    CitySettings Standard { get; }
    CitySettings Read(string json);
    string Write(CitySettings settings);
    CityFrame Generate(CitySettings settings, ulong seed, int relief, int[] gates, CancellationToken token);
}
