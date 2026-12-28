// The corpus (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): each folder of tests\PascalSemantics\corpus is a
// program, <Folder>.dpr, with the units it uses beside it, written for these checks. Its diagnostics, one per line as
// "File(line,col) ID: message", must be those of <Folder>.diagnostics beside it (empty for a program without errors);
// --update rewrites the snapshots whose diagnostics changed, keeping their line ends, which are then read before they are
// committed. The run-time library is the real one (NativePascal.Helpers\Units).
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;

namespace PascalSemantics;

static class CorpusChecks
{
    public static void Run(Checks c, bool update)
    {
        var corpus = FindCorpus();
        if (corpus is null)
        {
            c.Check(false, "the corpus folder tests\\PascalSemantics\\corpus is found");
            return;
        }
        foreach (var folder in Directory.GetDirectories(corpus).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(folder);
            var main = Path.Combine(folder, name + ".dpr");
            if (!File.Exists(main))
            {
                c.Check(false, $"{name} has its program {name}.dpr");
                continue;
            }
            var compilation = PascalCompilation.Create(SourceText.From(File.ReadAllText(main), main));
            var actual = string.Concat(compilation.Diagnostics.Select(d =>
                $"{Path.GetFileName(d.Source.Path)}({d.Location.Line + 1},{d.Location.Character + 1}) {d.Id}: {d.Message}\n"));
            var snapshot = Path.Combine(folder, name + ".diagnostics");
            if (update)
            {
                // Only a snapshot whose diagnostics changed is written, with the line ends it has (CRLF for a new one, as git's
                // checkout writes them here), so that --update changes no other file (TO-DO-PAS "PascalSemantics: --update Keeps
                // the Snapshots' Line Ends").
                var old = File.Exists(snapshot) ? File.ReadAllText(snapshot) : null;
                bool lineFeeds = old is not null && old.Contains('\n') && !old.Contains("\r\n");
                if (old is null || old.Replace("\r\n", "\n") != actual) File.WriteAllText(snapshot, lineFeeds ? actual : actual.Replace("\n", "\r\n"));
                c.Check(true, name);
                continue;
            }
            if (!File.Exists(snapshot))
            {
                c.Check(false, $"{name} has a snapshot (run with --update to write {name}.diagnostics)");
                continue;
            }
            var expected = File.ReadAllText(snapshot).Replace("\r\n", "\n");
            c.Check(expected == actual, $"{name}'s diagnostics are its snapshot's:\n--- expected\n{expected}--- actual\n{actual}");
        }
    }

    public static string? FindCorpus()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var corpus = Path.Combine(folder.FullName, "tests", "PascalSemantics", "corpus");
            if (Directory.Exists(corpus)) return corpus;
        }
        return null;
    }
}
