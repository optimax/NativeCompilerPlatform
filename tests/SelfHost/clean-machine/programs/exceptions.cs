// Exceptions on a machine without .NET: a class of the program's, a filter, finally, a .NET exception the core throws, and
// numbers formatted with the invariant culture.
using System;
using System.Globalization;
static class Program
{
    sealed class LimitException(int limit) : Exception("over " + limit) { public int Limit { get; } = limit; }
    static int Check(int value, int limit) => value <= limit ? value : throw new LimitException(limit);
    static int Main()
    {
        var log = "";
        for (var i = 8; i <= 12; i += 2)
        {
            try { log += Check(i, 10) + ";"; }
            catch (LimitException e) when (e.Limit == 10) { log += "caught " + e.Message + ";"; }
            finally { log += "f;"; }
        }
        Console.WriteLine(log);
        try { int[] a = new int[2]; a[3] = 1; }
        catch (IndexOutOfRangeException e) { Console.WriteLine(e.GetType().Name + ": " + e.Message); }
        try { int.Parse("x1"); }
        catch (FormatException e) { Console.WriteLine(e.GetType().Name); }
        Console.WriteLine((1234567.891).ToString("N2", CultureInfo.InvariantCulture) + " " + (0.1 + 0.2).ToString(CultureInfo.InvariantCulture) + " " + Math.Sqrt(2).ToString("F5", CultureInfo.InvariantCulture));
        return 7;
    }
}
