// The benchmark of strings' hashing and the lookups of dictionaries and sets of strings that tools\HashSpeed runs on the
// CLR, in its own process, and natively, compiled by ncs with NativeMain.cs (TO-DO "Self-Hosting: Specialization and HNIR's
// Forms Natively at Speed"). The keys are names as the compiler's are: locals, fields, types and specialized functions, of
// about 5, 12, 35 and 100 characters. Each row is a pass over 4,096 of them, repeated to about 20 ms, five times over: its
// time is the least of the five, in nanoseconds an operation. A row's result goes into Sink, so that nothing is left out.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

static class HashBench
{
    const int Count = 4096;
    public static long Sink;

    /// <summary>Names of one kind: 0 locals, 1 fields, 2 types, 3 specialized functions; another seed gives other names.</summary>
    static string[] Names(int kind, int seed)
    {
        var names = new string[Count];
        for (int i = 0; i < Count; i++)
        {
            int n = i * 7919 + seed * 104729;
            names[i] = kind switch
            {
                0 => "$t" + n.ToString(CultureInfo.InvariantCulture),
                1 => "_field" + n.ToString(CultureInfo.InvariantCulture),
                2 => "NativeCompiler.Hnir.Node" + n.ToString(CultureInfo.InvariantCulture) + "Type",
                _ => "System.Collections.Generic.Dictionary<TKey, TValue>.TryGetValue(TKey,out TValue)[string, NativeCompiler.Hnir.Node" + n.ToString(CultureInfo.InvariantCulture) + "]",
            };
        }
        return names;
    }

    /// <summary>A quarter of each kind, mixed: what a table of the compiler's names holds.</summary>
    static string[] Mixed(int seed)
    {
        var kinds = new[] { Names(0, seed), Names(1, seed), Names(2, seed), Names(3, seed) };
        var names = new string[Count];
        for (int i = 0; i < Count; i++) names[i] = kinds[i & 3][i];
        return names;
    }

    /// <summary>Copies of the strings, equal and not the same objects, as a lookup's key usually is.</summary>
    static string[] Copies(string[] names)
    {
        var copies = new string[names.Length];
        for (int i = 0; i < names.Length; i++) copies[i] = new string(names[i].AsSpan());
        return copies;
    }

    /// <summary>The least time of five, in nanoseconds an operation, of a pass of Count operations repeated to about 20 ms.</summary>
    static double Measure(Func<long> pass)
    {
        Sink += pass();
        var watch = Stopwatch.StartNew();
        int passes = 1;
        while (true)
        {
            watch.Restart();
            for (int i = 0; i < passes; i++) Sink += pass();
            if (watch.ElapsedTicks * 50 >= Stopwatch.Frequency || passes >= 1 << 20) break;
            passes *= 2;
        }
        double best = double.MaxValue;
        for (int repetition = 0; repetition < 5; repetition++)
        {
            watch.Restart();
            for (int i = 0; i < passes; i++) Sink += pass();
            double ns = watch.ElapsedTicks * (1e9 / Stopwatch.Frequency) / ((double)passes * Count);
            if (ns < best) best = ns;
        }
        return best;
    }

    static long Hashes(string[] names)
    {
        long t = 0;
        for (int i = 0; i < names.Length; i++) t += names[i].GetHashCode();
        return t;
    }

    static long OrdinalHashes(string[] names, StringComparer comparer)
    {
        long t = 0;
        for (int i = 0; i < names.Length; i++) t += comparer.GetHashCode(names[i]);
        return t;
    }

    static long Lookups(Dictionary<string, int> table, string[] keys)
    {
        long t = 0;
        for (int i = 0; i < keys.Length; i++)
            if (table.TryGetValue(keys[i], out var value)) t += value;
        return t;
    }

    static long Contains(HashSet<string> set, string[] keys)
    {
        long t = 0;
        for (int i = 0; i < keys.Length; i++)
            if (set.Contains(keys[i])) t++;
        return t;
    }

    static long Fill(string[] keys, IEqualityComparer<string>? comparer)
    {
        var table = new Dictionary<string, int>(comparer);
        for (int i = 0; i < keys.Length; i++) table.TryAdd(keys[i], i);
        return table.Count;
    }

    static long SetFill(string[] keys)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < keys.Length; i++) set.Add(keys[i]);
        return set.Count;
    }

    static long Sets(Dictionary<string, int> table, string[] keys)
    {
        for (int i = 0; i < keys.Length; i++) table[keys[i]] = i;
        return table.Count;
    }

    static long Equal(string[] a, string[] b)
    {
        long t = 0;
        for (int i = 0; i < a.Length; i++)
            if (string.Equals(a[i], b[i])) t++;
        return t;
    }

    /// <summary>Each row: its name, a space, and its time in nanoseconds an operation.</summary>
    public static List<string> Run()
    {
        var rows = new List<string>();
        void Row(string name, Func<long> pass) => rows.Add(name + " " + Measure(pass).ToString("F2", CultureInfo.InvariantCulture));
        string[] locals = Names(0, 1), fields = Names(1, 1), types = Names(2, 1), functions = Names(3, 1);
        string[] mixed = Mixed(1), found = Copies(mixed), missing = Mixed(2);
        var ordinal = StringComparer.Ordinal;
        var byOrdinal = new Dictionary<string, int>(ordinal);
        var byDefault = new Dictionary<string, int>();
        var set = new HashSet<string>(ordinal);
        for (int i = 0; i < mixed.Length; i++) { byOrdinal[mixed[i]] = i; byDefault[mixed[i]] = i; set.Add(mixed[i]); }

        Row("GetHashCode locals", () => Hashes(locals));
        Row("GetHashCode fields", () => Hashes(fields));
        Row("GetHashCode types", () => Hashes(types));
        Row("GetHashCode functions", () => Hashes(functions));
        Row("Ordinal.GetHashCode mixed", () => OrdinalHashes(mixed, ordinal));
        Row("string.Equals mixed copies", () => Equal(mixed, found));
        Row("Dictionary(Ordinal).TryGetValue found", () => Lookups(byOrdinal, found));
        Row("Dictionary(Ordinal).TryGetValue missing", () => Lookups(byOrdinal, missing));
        Row("Dictionary.TryGetValue found", () => Lookups(byDefault, found));
        Row("HashSet(Ordinal).Contains found", () => Contains(set, found));
        Row("Dictionary(Ordinal)[key] = value existing", () => Sets(byOrdinal, found));
        Row("Dictionary(Ordinal).TryAdd new", () => Fill(mixed, ordinal));
        Row("HashSet(Ordinal).Add new", () => SetFill(mixed));
        return rows;
    }
}
