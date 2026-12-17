using MapGenerator.Core;

static void Check(bool condition, string ticket)
{
    if (!condition) throw new Exception(ticket);
}

static void Reject<T>(Action action, string ticket) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception($"{ticket}: expected {typeof(T).Name}");
}

var grid = new Grid(7, 3, 2, 4);
var layer = new Layer<int>(grid);
foreach (int y in new[] {0, 2})
    foreach (int x in new[] {0, 6})
        layer[x, y] = y * 7 + x + 1;
Check(layer[0,0] == 1 && layer[6,0] == 7 && layer[0,2] == 15 && layer[6,2] == 21, "MG-005 corners");
Check(grid.ToUnits(5) == 10 && grid.ToMeters(5) == 20, "MG-005 scale");
foreach (var (x,y) in new[] {(7,0), (-1,1), (0,3), (0,-1)})
    Reject<ArgumentOutOfRangeException>(() => layer[x,y] = 0, "MG-005 bounds");
Reject<ArgumentOutOfRangeException>(() => new Grid(0,1), "MG-005 size");
Reject<ArgumentOutOfRangeException>(() => new Grid(int.MaxValue,2), "MG-005 overflow");
Reject<ArgumentOutOfRangeException>(() => new Grid(1,1,double.NaN), "MG-005 scale");

var profile = new WorldProfile
{
    Continents = new(1, 3), Biomes = new(2, 2), Caves = new(0, 0), Dungeons = new(1, 1),
    Villages = new(2, 5), VillageOverrides = new() { [1] = new(0, 0) }
};
profile.Validate();
Check(profile.VillagesFor(1) == new CountRange(0,0) && profile.VillagesFor(2) == profile.Villages, "MG-006 priority");
foreach (var invalid in new[]
{
    profile with { Continents = new(0,1) }, profile with { Biomes = new(1,2) },
    profile with { Caves = new(-1,0) }, profile with { Dungeons = new(0,1) },
    profile with { Villages = new(3,2) }, profile with { VillageOverrides = new() { [4] = new(1,1) } },
    profile with { VillageOverrides = new() { [1] = new(-1,0) } }
})
    Reject<ArgumentException>(() => invalid.Validate(), "MG-006 invalid profile");

var terrain = new RandomStream(42, "relief", 7);
ulong[] reference = [0xbeb15e6787a045c8, 0x2e3939b67baa5a75, 0x3e76bc9f0bb5a81b];
var vegetation = new RandomStream(42, "vegetation", 7);
Check(vegetation.Next() != reference[0], "MG-007 domain");
var replay = new RandomStream(42, "relief", 7);
foreach (ulong expected in reference)
{
    Check(terrain.Next() == expected, "MG-007 v1");
    vegetation.Next();
    Check(replay.Next() == expected, "MG-007 isolation");
}
Check(new RandomStream(42, "relief", 8).Next() != reference[0], "MG-007 entity");
Check(new RandomStream(43, "relief", 7).Next() != reference[0], "MG-007 seed");
Reject<ArgumentException>(() => new RandomStream(0, ""), "MG-007 empty domain");

var large = new Grid(4096,4096);
const long bytes = 64L * 1024 * 1024;
Check(Layer<float>.RequiredBytes(large) == bytes, "MG-009 64 MiB");
Check(Layer<byte>.RequiredBytes(grid) == 21, "MG-009 bytes");
long before = GC.GetAllocatedBytesForCurrentThread();
Reject<ArgumentException>(() => new Layer<float>(large, bytes - 1), "MG-009 budget");
Check(GC.GetAllocatedBytesForCurrentThread() - before < bytes, "MG-009 before allocation");
Check(new Layer<int>(grid, 84)[6,2] == 0, "MG-009 exact budget");
Reject<ArgumentException>(() => (profile with { MemoryBudgetBytes = 0 }).Validate(), "MG-009 zero");

var sample = SampleMap.Create();
Check(sample.Terrain.Grid == new Grid(512,512), "MG-010 dimensions");
Check(sample.Terrain[256,480] == (byte)Ground.Sea, "MG-010 bay");
Check(sample.Terrain[256,80] == (byte)Ground.River, "MG-010 spring");
Check(sample.Terrain[155,80] == (byte)Ground.Ridge, "MG-010 ridge");
Check(sample.Elevation[155,80] > sample.Elevation[110,220], "MG-010 elevation");
Reject<ArgumentException>(() => SampleMap.Create(512 * 512 * 4 - 1), "MG-010 total budget");
for (int y = 0; y < 512; y++)
for (int x = 0; x < 512; x++)
{
    int expected = (x, y) switch
    {
        (>= 90 and < 130, >= 200 and < 240) => 1,
        (>= 360 and < 400, >= 202 and < 242) => 2,
        (>= 115 and < 155, >= 335 and < 375) => 3,
        (>= 394 and < 414, >= 323 and < 343) => 4,
        _ => 0
    };
    Check(sample.Occupation[x,y] == expected, "MG-010 footprint");
    if (expected != 0) Check(sample.Terrain[x,y] == (byte)Ground.Land, "MG-010 dry");
}

var reached = new HashSet<(int x, int y)> { (256,80) };
var water = new Queue<(int x, int y)>(reached);
while (water.TryDequeue(out var cell))
{
    var (x,y) = cell;
    foreach (var (nx,ny) in new[] { (x-1,y), (x+1,y), (x,y-1), (x,y+1) })
    {
        if ((uint)nx >= 512 || (uint)ny >= 512) continue;
        var ground = (Ground)sample.Terrain[nx,ny];
        if (ground is Ground.River or Ground.Sea && reached.Add((nx,ny)))
            water.Enqueue((nx,ny));
    }
}
Check(reached.Contains((256,480)), "MG-010 river reaches bay");

using var release = new ManualResetEventSlim();
using var entered = new CountdownEvent(2);
int active = 0, finished = 0, dependent = 0;
var first = new GenerationStep("a", [], 6, (_, token) =>
{
    Check(Interlocked.Increment(ref active) <= 2, "MG-011 cap");
    if (!release.IsSet) entered.Signal();
    release.Wait(token);
    Interlocked.Decrement(ref active);
    Interlocked.Increment(ref finished);
});
var last = new GenerationStep("b", ["a"], 1, (_, _) =>
{
    Check(finished == 6, "MG-011 dependencies");
    dependent++;
});
var work = Task.Run(() => GenerationScheduler.Run([last, first], 2));
try
{
    Check(entered.Wait(TimeSpan.FromSeconds(10)) && dependent == 0, "MG-011 blocked");
}
finally { release.Set(); }
work.GetAwaiter().GetResult();
Check(dependent == 1, "MG-011 completion");
Reject<ArgumentException>(() => GenerationScheduler.Run([last, first with { Dependencies = ["b"] }]), "MG-011 cycle");
Reject<ArgumentException>(() => GenerationScheduler.Run([last]), "MG-011 missing");
Reject<ArgumentException>(() => GenerationScheduler.Run([first, first]), "MG-011 duplicate");
Reject<ArgumentException>(() => GenerationScheduler.Run([first], -1), "MG-011 threads");
Reject<ArgumentException>(() => GenerationScheduler.Run([first with { Count = 0 }]), "MG-011 count");
Reject<OperationCanceledException>(() => GenerationScheduler.Run([first], 1, new(true)), "MG-011 cancellation");
