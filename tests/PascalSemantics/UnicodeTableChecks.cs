// System.Character's Unicode tables (TO-DO-PAS "Native Pascal: The Run-Time Library", its fourth part): the run-time
// library classifies characters by the tables the C# frontend's NativeCore searches (runtime\NativeCore\NativeCore\
// UnicodeData.cs, which tools\UnicodeData generates from the CLR's), copied into System.Character.pas, so that a Pascal
// program and a C# program classify a character alike. Each table of the copy must be NativeCore's; --update copies
// them again, between the unit's two markers. System.SysUtils' LettersAndNumbers, which Format reads, is derived from
// NativeCore's Categories alike (LettersAndNumbers).
using System.Text;
using System.Text.RegularExpressions;

namespace PascalSemantics;

static class UnicodeTableChecks
{
    const string Begin = "{ The tables, NativeCore's UnicodeData: copied by tests\\PascalSemantics --update, which checks them; do not edit. }";
    const string End = "{ The end of the tables. }";

    public static void Run(Checks c, bool update)
    {
        var root = FindRoot();
        if (root is null)
        {
            c.Check(false, "the repository holds runtime\\NativeCore and the run-time library's System.Character.pas");
            return;
        }
        var data = Path.Combine(root, "runtime", "NativeCore", "NativeCore", "UnicodeData.cs");
        var unit = Path.Combine(root, "src", "frontends", "pascal", "NativePascal.Helpers", "Units", "System.Character.pas");
        var tables = Regex.Matches(File.ReadAllText(data), "internal const string (\\w+) =\\s*((?:\"[0-9A-F]*\"\\s*\\+?\\s*)+);")
            .Select(match => (Name: match.Groups[1].Value, Parts: Regex.Matches(match.Groups[2].Value, "\"([0-9A-F]*)\"").Select(part => part.Groups[1].Value).ToList()))
            .ToList();
        c.Check(tables.Count == 5, $"NativeCore's UnicodeData has its five tables: found {tables.Count}");
        LettersAndNumbers(c, update, root, tables);
        var text = File.ReadAllText(unit);
        int begin = text.IndexOf(Begin, StringComparison.Ordinal), end = text.IndexOf(End, StringComparison.Ordinal);
        if (begin < 0 || end < begin)
        {
            c.Check(false, "System.Character.pas has its tables' markers");
            return;
        }
        var block = text.Substring(begin + Begin.Length, end - begin - Begin.Length);
        if (update)
        {
            var written = new StringBuilder("\r\nconst\r\n");
            foreach (var (name, parts) in tables)
            {
                written.Append("  ").Append(name).Append(" =\r\n");
                for (int i = 0; i < parts.Count; i++) written.Append("    '").Append(parts[i]).Append(i < parts.Count - 1 ? "' +\r\n" : "';\r\n");
            }
            // Written only where the tables changed, so that --update leaves the unit, and the run-time library's .nlib files
            // built from it, as they are otherwise.
            var updated = text[..(begin + Begin.Length)] + written + text[end..];
            if (updated != text) File.WriteAllText(unit, updated, new UTF8Encoding(false));
            block = written.ToString();
        }
        var copied = Regex.Matches(block, "(\\w+) =\\s*((?:'[0-9A-F]*'\\s*\\+?\\s*)+);")
            .ToDictionary(match => match.Groups[1].Value, match => string.Concat(Regex.Matches(match.Groups[2].Value, "'([0-9A-F]*)'").Select(part => part.Groups[1].Value)));
        foreach (var (name, parts) in tables)
            c.Check(copied.TryGetValue(name, out var copy) && copy == string.Concat(parts),
                $"System.Character.pas's {name} is NativeCore's (run tests\\PascalSemantics with --update to copy it)");
    }

    const string LettersBegin = "{ The letters and numbers beyond ASCII, NativeCore's UnicodeData's: derived by tests\\PascalSemantics --update, which checks them; do not edit. }";
    const string LettersEnd = "{ The end of the letters and numbers. }";

    /// <summary>
    /// System.SysUtils' LettersAndNumbers, which Format reads (TO-DO-PAS "Native Pascal: Format's Specifier of a Character
    /// Beyond ASCII, as dcc64"): the first character of each run of letters and numbers (.NET's categories 0 to 4 and 8 to
    /// 10) and of each run of other characters after one, from U+0080 to U+FFFF, derived from NativeCore's Categories,
    /// whose records are a run's first code point in six hexadecimal digits and its category in two; --update writes it
    /// again between the unit's two markers, 16 characters to a line, in the unit's own line ends.
    /// </summary>
    static void LettersAndNumbers(Checks c, bool update, string root, List<(string Name, List<string> Parts)> tables)
    {
        var unit = Path.Combine(root, "src", "frontends", "pascal", "NativePascal.Helpers", "Units", "System.SysUtils.pas");
        var categories = string.Concat(tables.Where(table => table.Name == "Categories").SelectMany(table => table.Parts));
        var runs = new List<(int First, int Category)>();
        for (int i = 0; i + 8 <= categories.Length; i += 8)
            runs.Add((Convert.ToInt32(categories.Substring(i, 6), 16), Convert.ToInt32(categories.Substring(i + 6, 2), 16)));
        var firsts = new List<int>();
        bool inRun = false;
        int next = 0;
        for (int codePoint = 0x80; codePoint <= 0xFFFF; codePoint++)
        {
            while (next < runs.Count && runs[next].First <= codePoint) next++;
            int category = next > 0 ? runs[next - 1].Category : 0;
            bool member = category >= 0 && category <= 4 || category >= 8 && category <= 10;
            if (member == inRun) continue;
            firsts.Add(codePoint);
            inRun = member;
        }
        var text = File.ReadAllText(unit);
        int begin = text.IndexOf(LettersBegin, StringComparison.Ordinal), end = text.IndexOf(LettersEnd, StringComparison.Ordinal);
        if (begin < 0 || end < begin)
        {
            c.Check(false, "System.SysUtils.pas has its letters' and numbers' markers");
            return;
        }
        var block = text.Substring(begin + LettersBegin.Length, end - begin - LettersBegin.Length);
        if (update)
        {
            var lineEnd = text.Contains("\r\n") ? "\r\n" : "\n";
            var written = new StringBuilder(lineEnd + "const" + lineEnd + "  LettersAndNumbers =" + lineEnd);
            for (int i = 0; i < firsts.Count; i += 16)
            {
                written.Append("    ");
                for (int j = i; j < Math.Min(i + 16, firsts.Count); j++) written.Append($"#${firsts[j]:X4}");
                written.Append(i + 16 < firsts.Count ? " +" : ";").Append(lineEnd);
            }
            var updated = text[..(begin + LettersBegin.Length)] + written + text[end..];
            if (updated != text) File.WriteAllText(unit, updated, new UTF8Encoding(false));
            block = written.ToString();
        }
        var copied = string.Concat(Regex.Matches(block, "#\\$[0-9A-F]{4}").Select(match => match.Value));
        c.Check(copied == string.Concat(firsts.Select(first => $"#${first:X4}")),
            "System.SysUtils.pas's LettersAndNumbers is derived from NativeCore's Categories (run tests\\PascalSemantics with --update to write it)");
    }

    static string? FindRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "runtime", "NativeCore", "NativeCore", "UnicodeData.cs"))
                && Directory.Exists(Path.Combine(folder.FullName, "src", "frontends", "pascal", "NativePascal.Helpers", "Units")))
                return folder.FullName;
        return null;
    }
}
