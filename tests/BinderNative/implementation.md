# BinderNative — Implementation

TO-DO "M6: The Binder Natively": the binder harness `tests\Binder\BinderCompatibility` built natively with the Roslyn binder extracted as source, run over the corpus against the SDK's .NET reference assemblies, and its snapshots compared byte for byte with the CLR's run of the same harness. The state is in this folder's `HANDOFF.md`.

```bash
dotnet run -c Release --project tests/BinderNative
```

It prints `PASS` or `FAIL` with the build's time, the native run's and the CLR's, each with its peak working set, and the counted objects alive when the native harness ends. It returns 1 when the build fails, either run fails, or the snapshots differ.

## Inputs

- The binder as the gap report has it (`tools\FrontendGapReport`, `--binder`): the extraction `binder-extracted` (`ExtractedParser.Load`) with System.Reflection.Metadata's source from `upstream\runtime` in place of .NET's assembly (`RuntimeLibrary.Load`). The binder audit (`tools\RoslynDependencyAudit\run-parser-audit.sh`) must have run on this machine. In a worktree, `upstream\roslyn` and `upstream\runtime` are junctions to the main checkout's (the root implementation.md's trap "The Roslyn extraction belongs to the checkout that made it").
- The harness's `Program.cs` as it is, with the two additions `tests\ParserNative` makes: the implicit usings of its SDK project as usings of its own file, and before its last `return`, a line that writes `NativeDiagnostics.LiveObjects()` to the standard error.
- `tests\Parser\corpus`, which the binder audit compiles too, and the newest .NET 10 targeting pack's reference assemblies of the SDK running the check (`packs\Microsoft.NETCore.App.Ref\10.0.*\ref\net10.0`), as the audit finds them.
- The CLR's run: the harness's Release build (`tests\Binder\BinderCompatibility\bin\Release\net10.0`, with the Roslyn package), run with the same corpus and references; its snapshots are what the native ones must equal.

## How it builds

- Through `Driver.BuildExecutable` at `-O2`, with the module's references, symbols and `NoWarn`, and `DriverOptions.InitializeOnFirstUse`, as `tests\ParserNative` builds the parser's harness. The driver keeps what the harness's entry point reaches (`Pruning`).
- The module is above `Driver.PartitionedFunctions`, so the backend compiles it in parts at once, one per processor (TO-DO "Build the Binder Harness Faster"). The check prints each stage's time (`DriverOptions.Timings`).
- The executable and both runs' snapshots go to `work\` under the build's output folder.

## Diagnosis

- `--catch`, as `tests\ParserNative`'s: the harness's statements in a `try` whose `catch` writes the exception that escapes them, and `DriverOptions.Trace`, which writes each initializer as it runs, where an operation fails, and the function of each `throw` (`throw in …`), the way to find where an exception began, since native exceptions carry no stack trace.
- `-O0`: the build without optimization, for iterating.
- `--harness <file>`: another program built with the binder instead of the harness (the driver keeps what it reaches), run once with the harness's arguments, what it writes printed: a small program that reproduces a failure.
- A pruned function's stub that is called writes `Process terminated. A function pruned as unreachable was called: …` and fails fast, as a `FailFast` does.
- The check prints the last 20 lines of the native run's standard error when it fails, and where the snapshots first differ.
