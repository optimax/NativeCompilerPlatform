// The corpus's checks (TO-DO-PAS "Aster: The Parser", "Aster: The Parser Corpus and Checks"): each file of
// tests\PascalParser\corpus, Pascal written for these checks (nothing copied from Delphi's or Free Pascal's sources), parses
// without errors into a tree that prints the file back exactly and that matches its snapshot, the file's name with
// .tree after it (TreePrinter's form); a warning it has (W1011 for Script.dpr's text after its end.) its snapshot lists
// first. The files of corpus\errors are broken on purpose: they have diagnostics, which
// their snapshots list first (! line,column ID: message), before the tree that shows where the parser picked up. With
// --update the checks write the snapshots instead of comparing them; a changed snapshot is then read and reviewed before
// it is committed.
using NativePascal.Aster;

namespace PascalParser;

static class CorpusChecks
{
    static readonly string[] Extensions = [".pas", ".dpr", ".dpk"];

    public static void Run(Checks c, bool update)
    {
        var folder = FindCorpus();
        c.Check(folder is not null, "the corpus folder tests\\PascalParser\\corpus is found");
        if (folder is null) return;
        // The corpus's files have no errors; those of its errors folder have, and their snapshots start with them.
        foreach (var (directory, broken) in new[] { (folder, false), (Path.Combine(folder, "errors"), true) })
        {
            var files = Directory.Exists(directory)
                ? Directory.GetFiles(directory)
                    .Where(path => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .ToList()
                : [];
            c.Check(files.Count > 0, $"the corpus has files in {directory}");
            foreach (var path in files) CheckFile(c, path, broken, update);
        }
    }

    /// <summary>One file: it prints back exactly, has diagnostics or none as its folder says, and matches its snapshot.</summary>
    static void CheckFile(Checks c, string path, bool broken, bool update)
    {
        string name = (broken ? "errors/" : "") + Path.GetFileName(path);
        string text = File.ReadAllText(path);
        var tree = SyntaxTree.Parse(text, Path.GetFileName(path));
        string printed = tree.Root.ToFullString();
        c.Check(printed == text, $"{name} prints back exactly; first difference at offset {FirstDifference(text, printed)}");
        var diagnostics = tree.GetDiagnostics();
        if (broken) c.Check(diagnostics.Count > 0, $"{name} has diagnostics");
        else c.Check(diagnostics.All(d => d.Severity == DiagnosticSeverity.Warning), $"{name} has no errors: {string.Join("; ", diagnostics.Take(5))}");

        var lines = diagnostics.Select(d => $"! {d.Location.Line + 1},{d.Location.Character + 1} {d.Id}: {d.Message}\n");
        string snapshot = string.Concat(lines) + TreePrinter.Tree(tree.Root);
        string snapshotPath = path + ".tree";
        if (update)
        {
            File.WriteAllText(snapshotPath, snapshot);
            return;
        }
        if (!File.Exists(snapshotPath))
        {
            c.Check(false, $"{name} has a snapshot (run with --update to write {name}.tree)");
            return;
        }
        string expected = File.ReadAllText(snapshotPath).Replace("\r\n", "\n");
        c.Check(expected == snapshot, $"{name}'s tree matches {name}.tree; {FirstDifferentLine(expected, snapshot)}");
    }

    /// <summary>The corpus folder, looked for up from the program's folder and from the current one.</summary>
    static string? FindCorpus()
    {
        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "tests", "PascalParser", "corpus");
                if (Directory.Exists(candidate)) return candidate;
            }
        return null;
    }

    static int FirstDifference(string a, string b)
    {
        int length = Math.Min(a.Length, b.Length);
        for (int i = 0; i < length; i++)
            if (a[i] != b[i]) return i;
        return a.Length == b.Length ? -1 : length;
    }

    static string FirstDifferentLine(string expected, string actual)
    {
        var a = expected.Split('\n');
        var b = actual.Split('\n');
        for (int i = 0; i < Math.Max(a.Length, b.Length); i++)
        {
            string left = i < a.Length ? a[i] : "(none)", right = i < b.Length ? b[i] : "(none)";
            if (left != right) return $"line {i + 1}: expected [{left.Trim()}], got [{right.Trim()}]";
        }
        return "no line differs";
    }
}
