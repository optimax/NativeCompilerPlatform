// HNIR listings compared up to order (the driver draft's slice 7, Documents/architecture/native-compiler-platform-driver-draft.md,
// section 4). Since the platform joins C#'s code (NlibJoin), a program built against a library lists the core's and the
// library's definitions after its own, where a build of all the sources lists them in its own order, and the tests of the core's
// program functions in the order the join merges them, the program's code's own after those it adds. Ordered only reorders a
// listing's lines: it never drops, rewrites or merges one. It sorts the module header's entries, each with its own lines, but
// for its initializers and finalizers, which keep their order, as the program runs them in it; the top-level definitions, each
// with its lines, by their first line; and, in each of the core's program functions the join merges (NativeCore.ProgramFunctions),
// its tests, each an if with its lines, its end kept after them. Two listings equal once ordered have the same definitions,
// each with the same lines in the same order, the same header and the same tests.
public static class ListingOrder
{
    /// <summary>The core's program functions whose tests the join merges (NativeCore.ProgramFunctions), by their method's name.</summary>
    static readonly string[] ProgramFunctions = ["ResourceString", "AssemblyAttributes", "EnumUnderlying", "EnumBits", "TypeParameterNames", "AssemblyOf", "ArrayTypeNamed", "CreateInstance", "TypeKind"];

    /// <summary>The header's entries whose order is the program's, which keep it.</summary>
    static readonly string[] OrderedEntries = ["initializer", "finalizer"];

    /// <summary>A listing with its lines reordered as the comparison up to order has them, the line ends kept.</summary>
    public static string Ordered(string listing)
    {
        var lines = listing.Split('\n').ToList();
        var ending = lines.Count > 0 && lines[^1].Length == 0;
        if (ending) lines.RemoveAt(lines.Count - 1);
        var output = new List<string>();
        int i = 0;
        // What comes before the module's header, if anything, as it is.
        while (i < lines.Count && !lines[i].StartsWith("module ", StringComparison.Ordinal) && !Starts(lines[i])) output.Add(lines[i++]);
        if (i < lines.Count && lines[i].StartsWith("module ", StringComparison.Ordinal))
        {
            output.Add(lines[i++]);
            var entries = new List<List<string>>();
            for (; i < lines.Count && !Starts(lines[i]); i++)
                if (entries.Count == 0 || Unit(lines[i], 2)) entries.Add([lines[i]]);
                else entries[^1].Add(lines[i]);
            // Each kind of entry where it first comes, as the listing writes them; within a kind, sorted, but the ordered ones.
            var kinds = entries.Select(Kind).Distinct(StringComparer.Ordinal).ToList();
            foreach (var kind in kinds)
            {
                var ofKind = entries.Where(e => Kind(e) == kind);
                if (!OrderedEntries.Contains(kind)) ofKind = ofKind.OrderBy(e => string.Join("\n", e), StringComparer.Ordinal);
                foreach (var entry in ofKind) output.AddRange(entry);
            }
        }
        var definitions = new List<List<string>>();
        for (; i < lines.Count; i++)
            if (definitions.Count == 0 || Starts(lines[i])) definitions.Add([lines[i]]);
            else definitions[^1].Add(lines[i]);
        foreach (var definition in definitions.Select(d => Merged(d[0]) ? Tests(d) : d)
            .OrderBy(d => d[0], StringComparer.Ordinal).ThenBy(d => string.Join("\n", d), StringComparer.Ordinal))
            output.AddRange(definition);
        return string.Join("\n", output) + (ending ? "\n" : "");
    }

    /// <summary>Whether a line begins a top-level definition.</summary>
    static bool Starts(string line) =>
        line.StartsWith("class ", StringComparison.Ordinal) || line.StartsWith("struct ", StringComparison.Ordinal) || line.StartsWith("interface ", StringComparison.Ordinal)
        || line.StartsWith("global ", StringComparison.Ordinal) || line.StartsWith("thread-local ", StringComparison.Ordinal) || line.StartsWith("func ", StringComparison.Ordinal);

    /// <summary>Whether a line begins an entry or a statement at this indentation: not deeper, and not the closing brace of the one before.</summary>
    static bool Unit(string line, int indentation) =>
        line.Length > indentation && line.AsSpan(0, indentation).IsWhiteSpace() && line[indentation] != ' ' && line[indentation] != '}';

    static string Kind(List<string> entry) => entry[0].TrimStart().Split(' ')[0];

    /// <summary>Whether a definition is one of the core's program functions the join merges.</summary>
    static bool Merged(string first) =>
        first.StartsWith("func ", StringComparison.Ordinal) && ProgramFunctions.Any(f => first.Contains("\"NativeCore.Intrinsics." + f + "(", StringComparison.Ordinal));

    /// <summary>A program function with its tests sorted, in the places tests had, its other statements where they were.</summary>
    static List<string> Tests(List<string> function)
    {
        var open = function.FindIndex(l => l.TrimEnd('\r') == "{");
        var close = function.FindLastIndex(l => l.TrimEnd('\r') == "}");
        if (open < 0 || close <= open) return function;
        var statements = new List<List<string>>();
        for (int i = open + 1; i < close; i++)
            if (statements.Count == 0 || Unit(function[i], 2)) statements.Add([function[i]]);
            else statements[^1].Add(function[i]);
        var places = Enumerable.Range(0, statements.Count).Where(s => statements[s][0].StartsWith("  if ", StringComparison.Ordinal)).ToList();
        var sorted = places.Select(p => statements[p]).OrderBy(s => string.Join("\n", s), StringComparer.Ordinal).ToList();
        for (int p = 0; p < places.Count; p++) statements[places[p]] = sorted[p];
        return [.. function.Take(open + 1), .. statements.SelectMany(s => s), .. function.Skip(close)];
    }
}
