# ParserNative — Implementation

M5's exit (Plan §13; TO-DO "M5: The Parser Natively"): the parser harness `tests\Parser\ParserCompatibility` built natively with the Roslyn parser extracted as source, run over the parser corpus, and its snapshots compared byte for byte with the baseline. The state is in this folder's `HANDOFF.md`.

```bash
dotnet run -c Release --project tests/ParserNative
```

It prints `PASS` or `FAIL` with the build's time, the native run's and its peak working set, the CLR's run of the same harness and its peak working set (`tests\Parser\ParserCompatibility`'s Release build, when it is there), and the counted objects alive when the native harness ends. It returns 1 when the build fails or the snapshots differ.

## Inputs

- The extracted parser as `tools\FrontendGapReport\ExtractedParser.cs` loads it, the gap report's module: the core and C# assemblies as one module, with their references, preprocessor symbols and `NoWarn`, the stand-ins for what the extraction dropped, and the two resource sets. The parser audit (`tools\RoslynDependencyAudit\run-parser-audit.sh`) must have run on this machine. In a worktree whose `upstream\roslyn` is a junction to the main checkout's, the audit's paths, the main checkout's, are mapped through the junction's target, so the check runs there as in the main checkout (TO-DO "Tools: ParserNative in a Worktree"; the root implementation.md's trap "The Roslyn extraction belongs to the checkout that made it").
- The harness's `Program.cs` as it is, with two additions to this build's copy: the implicit usings its SDK project gives it (`System`, `System.Collections.Generic`, `System.IO`, `System.Linq`), as usings of its own file, since global ones would reach Roslyn's files too; and before its last `return`, a line that writes `NativeDiagnostics.LiveObjects()` to the standard error.
- `tests\Parser\corpus` and `tests\Parser\baseline\upstream-syntax-5.9.0.json`.

## How it builds

- Through `Driver.BuildExecutable` at `-O2`, with the module's references and `NoWarn` (`CSharpFrontend.References`, `NoWarn`).
- With `DriverOptions.InitializeOnFirstUse`: Roslyn's static initializers depend on C#'s order, a type initialized when it is first used (`MessageProvider.Instance` read by `ErrorFacts`' initializer; an empty collection's instance reading its enumerator's). The platform's default, Delphi's order at start, initializes them too early.
- The executable and the snapshots go to `work\` under the build's output folder.

## Listings

The build writes the module's listings to `work\` (TO-DO "Tooling: HNIR and LNIR as Text"): `ParserCompatibility.hnir` after the frontend (about 28 MB), `.specialized.hnir` and `.lnir`. The frontend compiles the module once more and its listing is written again (`ParserCompatibility.again.hnir`), through the driver's steps after the frontend: the source files its spans name completed from the build's texts (`SourceFiles.Complete`, as `Driver` does; Documents/architecture/native-debug-info-v1-draft.md, section 4.3), then the join. The check fails unless the two are byte-identical, which keeps listings deterministic.

## Through the Compiler's Command Line

`--compiler <ncs.exe>` (TO-DO "Self-Hosting: The Compiler Program") builds the harness with `ncs` instead of the driver in the check's process: every argument in a response file (`work\ncs\ncs.rsp`), the documents that are not files of the same text (the harness with its additions, the extraction's namespace stubs) written under `work\ncs`, and the resource sets as `.resx` files there. The second compilation reads the same paths, so the listings compare as they do in process.

## Diagnosis

`--catch` builds the harness with its statements in a `try` whose `catch` writes the exception that escapes them (as the native program reports an unhandled exception by itself since TO-DO "M8: Unhandled Exceptions"), and with `DriverOptions.Trace`: the program writes each initializer it runs at start, and where an operation fails, the failure and the function's HNIR name. Native exceptions carry no stack trace; the last line of the standard error says where one began. The check prints the last 20 lines of the standard error when it fails.
