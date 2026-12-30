// The checks of Caesar, the Native C parser. Each group is a class with a Run method; a failed check is printed with what it checks,
// and the program returns 1 if any failed.
using CaesarParser;

var checks = new Checks();
LexerChecks.Run(checks);
PreprocessorChecks.Run(checks);
// The parser recurses as deep as its source nests, so it runs on a large stack, as the driver gives it.
var parsing = new Thread(() => ParserChecks.Run(checks), 256 << 20);
parsing.Start();
parsing.Join();
Console.WriteLine($"{(checks.Failures == 0 ? "PASS" : "FAIL")}: CaesarParser: {checks.Count} checks, {checks.Failures} failed");
return checks.Failures == 0 ? 0 : 1;

namespace CaesarParser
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
            Console.WriteLine("FAILED " + what);
        }

        public void Equal<T>(T expected, T actual, string what) =>
            Check(EqualityComparer<T>.Default.Equals(expected, actual), $"{what}: expected [{expected}], got [{actual}]");
    }
}
