// The checks of the Native Pascal frontend's semantic model (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): the
// corpus of programs with their diagnostics, and what names bind to. Each group is a class with a Run method; a failed
// check is printed with what it checks, and the program returns 1 if any failed. --update rewrites the corpus's snapshots.
using PascalSemantics;

var checks = new Checks();
CorpusChecks.Run(checks, update: args.Contains("--update"));
ScopeChecks.Run(checks);
TypeChecks.Run(checks);
ExpressionChecks.Run(checks);
GenericChecks.Run(checks);
TypeArgumentChecks.Run(checks);
RuntimeNameChecks.Run(checks);
HelperChecks.Run(checks);
AttributeChecks.Run(checks);
ComListedAgainChecks.Run(checks);
RttiChecks.Run(checks);
EnumeratorChecks.Run(checks);
UnicodeTableChecks.Run(checks, update: args.Contains("--update"));
CSharpLibraryChecks.Run(checks);
DebugDataChecks.Run(checks);
CSharpViewChecks.Run(checks);
CSharpNamespaceChecks.Run(checks);
CSharpPartsChecks.Run(checks);
PartialClassChecks.Run(checks);
Console.WriteLine($"PascalSemantics: {checks.Count} checks, {checks.Failures} failed");
return checks.Failures == 0 ? 0 : 1;

namespace PascalSemantics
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

        /// <summary>
        /// Whether a diagnostic is one of the data flow's hints and warnings (ValueFlow: H2077, H2164, W1036, W1037), which
        /// dcc64 gives the small programs of the checks of other things too, and which those checks leave aside.
        /// </summary>
        public static bool OfValueFlow(string id) => id is "H2077" or "H2164" or "W1036" or "W1037";
    }
}
