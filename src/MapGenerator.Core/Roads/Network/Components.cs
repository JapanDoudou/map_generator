using System.Linq;

namespace MapGenerator.Core;

internal sealed class Components(int count)
{
    private readonly int[] parent = Enumerable.Range(0, count).ToArray();
    public int Count { get; private set; } = count;

    public int Root(int i)
    {
        while (parent[i] != i)
        {
            parent[i] = parent[parent[i]];
            i = parent[i];
        }
        return i;
    }

    public bool Join(int a, int b)
    {
        int x = Root(a), y = Root(b);
        if (x == y)
            return false;
        parent[y] = x;
        Count--;
        return true;
    }
}
