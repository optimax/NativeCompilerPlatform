# Roslyn Source Audit: Inventory, Parser and Binder Closures, Parser Extraction

Milestone M2 of the Plan (`Documents\NativeCSharp-Comprehensive-Implementation-Plan.md`, §13; workstream WS-C). The design session's archive `Archives\NativeCompiler_M0.zip` calls it "M0"; in the Plan, M0 is the specification baseline. The findings are in `Documents\architecture\roslyn-source-dependency-report.md`; this file describes the tools and the method.

## Layout

| Path (from the repository root) | What |
|---|---|
| `upstream\roslyn` | Roslyn's source: a shallow git submodule pinned to the revision |
| `upstream\roslyn-pin.json` | The pinned revision and matching package version |
| `upstream\runtime`, `upstream\runtime-pin.json` | dotnet/runtime's source at v10.0.9, sparse: System.Reflection.Metadata's, for the binder (TO-DO "M6: Binder: System.Reflection.Metadata"; the root `implementation.md`), and System.Text.RegularExpressions', which the core ports (TO-DO "M6: Binder: Regular Expressions") |
| `tools\RoslynDependencyAudit\run-parser-audit.sh` | Runs the whole audit, steps 1 to 14 below |
| `tools\RoslynDependencyAudit\inventory.py` | The static source and MSBuild-XML inventory |
| `tools\RoslynDependencyAudit\ParserClosure\` | The type-level closure of the parser |
| `tools\RoslynDependencyAudit\TrimReport\` | What ILLink keeps for the parser, by source area, and the .NET types it uses |
| `tools\RoslynDependencyAudit\ParserExtract\` | The parser as reduced source, compiled |
| `tools\RoslynDependencyAudit\Shared\` | The evaluated project inputs, shared by the C# tools |
| `tools\RoslynDependencyAudit\reports\` | The generated reports |
| `tools\RoslynDependencyAudit\snapshot-diff.py` | What changed between two harnesses' snapshots, for an upgrade |
| `tools\RoslynDependencyAudit\upgrade-report.py` | The change report of an upgrade: the reports of the old pin against the regenerated ones |
| `tests\Parser\ParserCompatibility\` | The snapshot program; its Roslyn is the package, or `-p:RoslynBinDir=<folder>` |
| `tests\Parser\corpus\`, `tests\Parser\baseline\` | The C# corpus and the reference snapshots |
| `tests\Binder\BinderCompatibility\` | The binder's snapshot program: each corpus file compiled, and `GetDiagnostics`; its Roslyn is chosen as the parser harness's is |

Intermediate files (MSBuild evaluations, source-built, trimmed and reduced assemblies, the extracted sources) go to `upstream\roslyn\artifacts\devtools\`, which Roslyn's `.gitignore` excludes.

## Prerequisites

Git for Windows (Git Bash), the .NET 10 SDK, Python 3.10 or later, and network access for the first build: Roslyn's own script installs the SDK its `global.json` names (10.0.109 at 5.9.0) into `upstream\roslyn\.dotnet`, and the build restores Roslyn's NuGet packages.

```bash
git -c core.longpaths=true submodule update --init --depth 1 upstream/roslyn
tools/RoslynDependencyAudit/run-parser-audit.sh
```

## Method

1. **Pin.** Roslyn 5.9.0, the current stable release (Plan §16, item 1), commit `35d9211b841e7613c1d2f8f5af6d628ace696c4c`. Do not use a floating `main`.
2. **Build** `Microsoft.CodeAnalysis.CSharp` and `Microsoft.CodeAnalysis` in Release from the submodule, with Roslyn's SDK.
3. **Evaluate** both projects with MSBuild for `net10.0`: compile items (shared `.projitems` included), reference assemblies, preprocessor symbols, language version, nullable context, `NoWarn`. The tools add what the build generates beside them: the syntax generator's output (committed in `src\Compilers\CSharp\Portable\Generated`), the resource classes, the assembly attributes; they replace the signed `InternalsVisibleTo` with an unsigned one, and suppress Roslyn's experimental-API diagnostics, which its build turns off through analyzer config files.
4. **Type-level closure** (`ParserClosure`): every type reachable from the parser's entry points by references in source. It shows why whole types cannot separate the parser from the compiler.
5. **Source-built harness:** the snapshots with the assemblies of step 2 must equal the baseline.
6. **Trim:** the harness published self-contained with `PublishTrimmed=true` and `TrimMode=full`; ILLink keeps what is statically reachable from the harness's calls, independent of the corpus. Its snapshots must equal the baseline.
7. **Member-level closure** (`TrimReport`): a method counts as kept if one with the same type, name and decoded signature survives trimming; the full assemblies' embedded portable PDBs map methods to source files and lines. It also lists the .NET types the trimmed assemblies reference.
8. **Extract** (`ParserExtract`): the full sources are pruned to the declarations the trimming kept (types, fields, the members whose source lines carry kept methods, and kept methods without IL), and compiled. Each compile error that a declaration of the full sources fixes restores that declaration: a missing symbol, an operator's required partner, an interface or abstract member's implementation, an overridden member, a using's target, the interface a conversion needs, or the overload that a call binds to in the full sources. Removing an overload can rebind a call to another one instead of failing, as when `x.Equals(y, kind)` falls back to the static `object.Equals(object, object)` (CS0176). Each round first keeps, in each type the repairs restored that can be created (a class or struct, not abstract, with a kept or implicit instance constructor) and in its base classes, the overrides of .NET's members: .NET's code calls them (`Stream.CopyTo` calls `Write`, a dictionary `Equals` and `GetHashCode`), and no compile error asks for them, so a restored type would lose them and still compile, as the binder's `EmbeddedText.CountingDeflateStream` lost its `Write` (TO-DO "M6: Binder Extraction: Overrides of .NET's Members"). The types ILLink kept are left as it decided, since it knew which it saw created: applying the rule to them pulls a third of the symbol model into the parser. Overrides of Roslyn's own virtual members are left to the repairs, as before: keeping them in restored types pulls Edit and Continue's emit into the binder (`PEDeltaAssemblyBuilder`), which no kept code runs. What the repairs restore, ILLink found unreachable from the harness's root, so none of this changes what the harness runs; it keeps the extracted source from differing silently from Roslyn's where a wider root reaches it. The loop repeats until the reduced sources compile; then the reduced assemblies are emitted with their neutral resources, and the extracted source replaces the previous run's in `--out-src`. A removed declaration leaves its preprocessor directives behind, so `#if` and `#endif` stay balanced. `--trace <file>` writes each restored declaration with the error that restored it.
9. **Reduced harness:** the snapshots with the reduced assemblies must equal the baseline.
10. **Binder harness:** `BinderCompatibility` compiles each corpus file on its own against the .NET 10 reference assemblies and records `CSharpCompilation.GetDiagnostics`: parsing, declarations, method bodies and flow analysis, without emit. Its snapshots with the package and with the source-built assemblies must agree. They are compared within the run rather than with a committed baseline, since they depend on the SDK's reference assemblies.
11. **Binder trimmed:** the binder harness published trimmed like the parser's; its snapshots must agree too.
12. **Binder closure** (`TrimReport --name binder`): what binding keeps, reported like the parser's, and the binder's kept members (`--kept-out`).
13. **Binder extracted** (`ParserExtract --name binder`; TO-DO "M6: The Binder Extracted as Source"): the binder as reduced source, by step 8's method, seeded by step 12. It needs repairs the parser did not: the constructor of the nearest creation (one passed in a lambda to an outer call), a class's own constructors where its implicit one finds no base constructor, an interpolated string handler's constructors and `Append` methods, which no source names, the member an error says is missing behind a kept type, a conversion's interface where the error spans a call, and where a call now binds to a more general overload (`GetPublicSymbol`) or type inference fails, what the calls, names and creations involved bind to in the full sources. These run only where step 8's repairs fail, so the parser's extraction stays as it was, byte for byte. The report (`reports/binder-extraction.md`) says, for each error it cannot repair, what the full sources name there and whether it is kept.
14. **Binder reduced:** the binder harness with the reduced assemblies must agree with the package.

`run-compiler-audit.sh`, after `run-parser-audit.sh`, measures and extracts the Roslyn the compiler reaches (TO-DO "Self-Hosting: Roslyn for the Compiler, Extracted"), from `ncs` (`src\frontends\csharp\NativeCSharp.Compiler`), whose frontend takes another Roslyn through `-p:RoslynBinDir`. Each `ncs` builds the parser's harness (`tests\ParserNative --compiler`), which must pass: the native snapshots equal the baseline, and the frontend's listing (27.5 MB of HNIR) equals the one the Roslyn package's frontend writes in the check's process.

15. **Compiler source-built:** `ncs` against the source-built assemblies.
16. **Compiler trimmed:** `ncs` published self-contained and trimmed by ILLink (`TrimMode=full`); ILLink keeps `NativeCompiler.HNIR` whole (the frontend walks its nodes by reflection) and copies `NativeCSharp.Helpers` as it is (the core is compiled against its C# 14 extension members, whose metadata for compilers ILLink drops). Neither references Roslyn.
17. **Compiler closure** (`TrimReport --name compiler`): what the compiler keeps of Roslyn (`compiler-trimmed.md`).
18. **Compiler extracted** (`ParserExtract --name compiler`): that Roslyn as reduced source (`compiler-extracted`, `compiler-reduced`; `compiler-extraction.md`).
19. **Compiler reduced:** `ncs` against the reduced assemblies.

The inventory (`inventory.py`, a static census) is separate:

```powershell
python tools/RoslynDependencyAudit/inventory.py --repo upstream/roslyn `
  --out tools/RoslynDependencyAudit/reports --require-clean `
  --expected-revision 35d9211b841e7613c1d2f8f5af6d628ace696c4c
```

## The baseline

`tests\Parser\baseline\upstream-syntax-5.9.0.json` holds the pinned package's snapshots of the corpus. It is regenerated after a change to the corpus:

```bash
dotnet run -c Release --project tests/Parser/ParserCompatibility -- tests/Parser/corpus tests/Parser/baseline/upstream-syntax-5.9.0.json
```

Each `*.cs` file is parsed as C# 14. Its snapshot records the file's SHA-256, the kinds of every node and token (with the tokens inside structured trivia, so directives count), and each diagnostic's code, severity and span. The output is byte-identical from run to run, so the comparisons use `cmp`.

## Upgrading Roslyn

A move of the pin (the Plan's M14) is made on a branch, in a worktree with both submodules, and checked before `main` takes it.

1. **Choose the revision:** Roslyn's next release, the `Microsoft.CodeAnalysis.CSharp` package whose `.nuspec` names its commit (`<repository commit=...>`). Where none is newer than the pin, a rehearsal takes the newest commit of the pin's branch (`release/insiders`).
2. **Fetch it** into the shallow submodule, and **pin it** in `upstream\roslyn-pin.json`: `revision`, `branch`, `status`, `packageVersion` (the package that names the commit, or `""` where none does), `languageVersion` (`LanguageVersion.CurrentVersion`, `src\Compilers\CSharp\Portable\LanguageVersion.cs`) and `sdk` (its `global.json`).

   ```bash
   git -C upstream/roslyn fetch --depth 1 origin <commit>
   git -C upstream/roslyn -c core.longpaths=true checkout <commit>
   ```

3. **The reference snapshots.** With a package, its version replaces 5.9.0 as `RoslynPackageVersion`'s default in the projects that name it (`NativeCSharp.Frontend`, `tests\Helpers`, the two harnesses, `tools\FrameworkAssemblies`, `ParserClosure`, `ParserExtract`), and the baseline is regenerated from it, as above, under its version's name, which `run-parser-audit.sh` and `tests\ParserNative` then name. Without one (a rehearsal), `run-parser-audit.sh` takes the revision's source-built snapshots as the reference that the trimmed and reduced ones must equal, and writes what changed from 5.9.0's baseline and package: `reports\upgrade-parser.md` (the parser's syntax) and `reports\upgrade-binder.md` (the binder's diagnostics). Where the syntax changed, the branch's baseline is the source-built snapshots (`upstream\roslyn\artifacts\devtools\source-built-syntax.json`), which `tests\ParserNative` compares with; the host's frontend keeps the old package, so the native builds compile the new Roslyn's source with the old frontend.
4. **Run the audits:** `run-parser-audit.sh`, which installs the revision's SDK into `upstream\roslyn\.dotnet`, then `run-compiler-audit.sh`. Where an extraction fails, its report (`reports\*-extraction.md`) lists the errors its repairs could not repair; a repair is added to `ParserExtract` after the ones before it, so that the old pin's extractions stay as they were.
5. **Run the checks** against the regenerated extraction: `tests\ParserNative`; `tests\BinderNative`, after building `tests\Binder\BinderCompatibility` in Release against the reference Roslyn (in a rehearsal, `-p:RoslynBinDir=upstream\roslyn\artifacts\devtools\source-built`), since it compares with that harness's run; the gap reports (`tools\FrontendGapReport`, with no option, `--binder` and `--compiler`); and `tests\SelfHost --stage2`.
6. **Report:** `python tools/RoslynDependencyAudit/upgrade-report.py` writes `reports\upgrade.md`, comparing the reports at `HEAD` (the old pin's) with the regenerated ones: the pins, the snapshots, each extraction's files and totals, what trimming keeps and the .NET types it references, and the gap reports' refusals, failures and .NET members.
7. **Decide:** whether `main` takes the pin is the user's decision; until then the branch keeps it, with its reports.

## Limits

- The corpus (`tests\Parser\corpus`, 12 files, parsed as C# 14) samples the language rather than covering it. Trimming and extraction do not depend on it; the snapshot comparison does.
- The extraction is managed C#, compiled by .NET; it shows which source the parser needs, not that Native C# can compile it.

## Remaining tasks

- Confirm each .NET dependency's class (`Documents\architecture\roslyn-source-dependency-report.md`, section 6) when the code that uses it is ported; review the inventory's indicators the same way.
- The binder's gap report: the Native C# frontend and the platform's stages over the extracted binder (TO-DO "M6: Binder Gap Report").
- The compiler's gap report: the compiler's own source with `compiler-extracted` (TO-DO "Self-Hosting: The Compiler's Gap Report").
- Grow the corpus as Native C# needs it, for example with Roslyn's own parser test inputs; regenerate the baseline from the package, and rerun `run-parser-audit.sh`.

## Licensing

Roslyn is MIT licensed. Preserve applicable upstream licensing and attribution when redistributing adapted portions of its source; the extracted sources stay under `upstream\roslyn\artifacts` and are not redistributed.
