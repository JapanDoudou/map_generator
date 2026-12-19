internal static class Assertions
{
    internal static void Check(bool condition, string ticket)
    {
        if (!condition)
            throw new InvalidOperationException(ticket);
    }

    internal static void Reject<T>(Action action, string ticket) where T : Exception
    {
        try
        { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"{ticket}: expected {typeof(T).Name}");
    }
}
