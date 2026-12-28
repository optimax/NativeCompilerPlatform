// The checks of Aster, the Native Pascal parser (TO-DO-PAS "Aster: Text, Tokens and the Lexer" and the Aster tasks after it).
// Each group is a class with a Run method; a failed check is printed with what it checks, and the program returns 1 if any failed.
using PascalParser;

var checks = new Checks();
LexerChecks.Run(checks);
PreprocessorChecks.Run(checks);
TreeChecks.Run(checks);
ParserChecks.Run(checks);
RecoveryChecks.Run(checks);
CorpusChecks.Run(checks, update: args.Contains("--update"));
LargeUnitChecks.Run(checks);
Console.WriteLine($"PascalParser: {checks.Count} checks, {checks.Failures} failed");
return checks.Failures == 0 ? 0 : 1;

namespace PascalParser
{
    public sealed class Checks
    {
        public int Count { get; private set; }
        public int Failures { get; private set; }

        public void Check(bool ok, string what)
        {
            Count++;
            if (ok) return;
            Failures++;
            Console.Error.WriteLine("CHECK failed: " + what);
        }

        public void Equal<T>(T expected, T actual, string what) =>
            Check(EqualityComparer<T>.Default.Equals(expected, actual), $"{what}: expected [{expected}], got [{actual}]");
    }
}
