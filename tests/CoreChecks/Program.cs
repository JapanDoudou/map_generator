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
