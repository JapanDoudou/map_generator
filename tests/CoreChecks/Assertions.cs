internal static class Assertions
{
    internal static void Check(bool condition, string ticket)
    {
        if (!condition) throw new Exception(ticket);
    }

    internal static void Reject<T>(Action action, string ticket) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new Exception($"{ticket}: expected {typeof(T).Name}");
    }
}
