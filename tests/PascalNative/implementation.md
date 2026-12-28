# PascalNative — Implementation

TO-DO-PAS "npas Natively": `npas`, the Native Pascal compiler, built natively by Stage 0 (the platform's driver in this process, with the C# frontend) from its own C# source, as `tests\SelfHost` builds `ncs`, then checked. The state is in this folder's `HANDOFF.md`.

```bash
dotnet run -c Release --project tests/PascalNative
```

```bash
dotnet run -c Release --project tests/PascalExecution -- --compiler tests/PascalNative/bin/Release/net10.0/work/npas.exe
```

The first builds shared-platform `work\npas.exe` (thin client, ~34 MB, with `work\NativeCore.dll`, `work\NativeCompiler.Platform.dll`, and all three `.pdb`s beside it) and checks it; pass `--platform-dir <SelfHost\work\platform>` (or `--shared-platform-dir`) to reuse `tests\SelfHost`'s pre-built `NativeCore.dll` and `NativeCompiler.Platform.dll` (linking thin `npas.exe` against the exact same DLLs in ~70 s for packaging with `tests\SelfHost\layout.sh`), or run standalone to build them in `work\platform\`. `--single-module` opts into the legacy single-module `work\npas.exe` build (`--shared-platform` is accepted as a no-op alias). It prints the build's time and stages, each check as `ok:` or `FAILED:`, and `PASS` or `FAIL`, and returns 1 when the build or a check fails. `-O0` builds unoptimized, `--reuse` checks existing outputs, `--trace` builds with tracing, and `--no-debug` omits debug information (debug information is on by default, question 2's answer (b), `Documents\architecture\native-debug-info-v1-draft.md`, section 9 part 8b). The second runs every check of `tests\PascalExecution` through that `npas`: the programs at `-O0` and `-O2`, the documents' examples, the refusals and the command lines.

## Inputs

- `npas`'s source: `src\frontends\pascal\NativePascal.Compiler`'s project and the projects it references, found through their `ProjectReference`s: the Pascal line's `NativePascal.Frontend`, `NativePascal.Parser` and `NativePascal.Helpers` (`RuntimeLibrary`, which finds the units), and the platform's `NativeCompiler.Platform`, `FrontendContract`, `HNIR`, `LNIR`, `Generics`, `LLVM`, `Linker` and `Modules`: 130 files of 12 projects (2026-11-12), one module. `NativeCompiler.Helpers`, the platform's helper library, which the platform references for its command line's regions, is left out, as SelfHost leaves it out of `ncs`'s source: the C# frontend lowers its members itself and binds its assembly. Nothing of the C# frontend is reached (`NativeCSharp.Helpers` was, until TO-DO "Platform: The Frontend Contract's Version, Capabilities and Target" moved regions into the platform's library). Nothing of Roslyn: `npas` has no C# frontend, and the Pascal frontend needs no native core, since a Pascal program's run-time library is its own units and the backend emits the platform's runtime itself.
- Each file with the implicit usings of an SDK project as usings of its own, on its first line so that its lines keep their numbers, as `tools\FrontendGapReport\CompilerSources.cs` gives `ncs`'s; `System.Net.Http` is left out, which `npas` does not use and the platform does not have. Every project enables nullable annotations, so the build passes `CSharpFrontend.Nullable = "enable"`.
- The default references of the C# frontend (the host's `System.Private.CoreLib`, `System.Runtime`, `System.Linq`, `System.Security.Cryptography` and the helper library), with the native core's declarations, which give `System.Collections.Immutable`'s types among others.

## How it builds

- Through `Driver.BuildExecutable` with the C# frontend, at `-O2`, with debug information on by default (`DriverOptions.Debug`, writing `work\npas.pdb` beside `work\npas.exe`; `--no-debug` turns it off; question 2's answer (b), `Documents\architecture\native-debug-info-v1-draft.md`, section 9 part 8b), types initialized on first use (`DriverOptions.InitializeOnFirstUse`, C#'s order, as the CLR initializes `npas`'s types), linked with a stack of `Driver.StackSize` (256 MB reserved): the driver's work runs on `Driver.OnLargeStack`, which natively runs at once on the program's own stack.
- Into `work\npas.exe` under the check's output folder. Beside it the check puts what a native `npas` finds beside itself, where the CLR's has its own folder: the toolchain's `LLVM-C.dll`, which Windows loads when `npas` starts (the backend's `[LibraryImport]`s), and the run-time library's units under `rtl\`, which `RuntimeLibrary` finds beside the executable. The toolchain's `lld-link` and `llvm-dlltool` are found as Stage 0 finds them, from the checkout above the executable.

## Checks

- **Imports.** `llvm-readobj --coff-imports`: in the shared-platform default, `NativeCore.dll` imports Windows' system DLLs only; `NativeCompiler.Platform.dll` imports `NativeCore.dll`, `LLVM-C.dll`, and Windows' system DLLs (the only image importing `LLVM-C.dll`); and thin `npas.exe` imports `NativeCompiler.Platform.dll`, `NativeCore.dll`, and Windows' system DLLs (no `LLVM-C.dll`, nothing of .NET's). Under `--single-module`, `npas.exe` imports Windows' system DLLs and `LLVM-C.dll`.
- **`--regions --repeat 2`** exercises multi-image region management across `NativeCore.dll`, `NativeCompiler.Platform.dll`, and thin `npas.exe`.
- **`npas --help`** exits with 0 and lists the options.
- **A program** (classes with virtual methods, an interface, a record, strings, `TList<string>`, `TDictionary`, a dynamic array, an anonymous method, an exception, `SysUtils`' `Format`) built by the native `npas` (`npas program.dpr -o … -O0|-O2 --emit-hnir … --listings-without-spans`) and by Stage 0 (`Driver.BuildExecutable` with the Pascal frontend), each as `program.exe` in a folder of its own, since `npas` names the module by its executable: the two executables' output and exit code must be equal, and so must their HNIR listings after the frontend and after specialization, byte for byte. It also checks `npas`'s default debug information: `-O0` writes `program.pdb` by default and `-O2` writes none.
- `tests\PascalExecution --compiler <work\npas.exe>` is the full check: every program, example, refusal and command line of the Pascal checks through the native `npas`.

## The C# the Pascal line writes

What the native build found, which the Pascal line's C# keeps to (`implementation-pas.md`, "C# that `ncs` can compile"):

- The native core's `List<T>` has no `Exists` or `Find`: LINQ's `Any` and `FirstOrDefault` say the same.
- The Native C# frontend lowers no lifted `decimal` operator (`decimal?` compared): the ordinal bounds `TypeSymbol.Low` and `High` are `decimal?`, so each is unwrapped (`type.Low is { } low && low >= 0`) before it is compared, false where it is null as a lifted comparison is.
- The native core lists a folder's files with `Directory.EnumerateFiles` (`.ToList()` before deleting them), not `Directory.GetFiles`, which it does not have (`NC0001`; npas's `--build-rtl`, `PascalFrontend.RuntimeLibraryOrder`).
- A relational pattern on a `decimal` (`element is >= 0 and <= 255`) is lowered as a comparison of primitives, which the HNIR verifier refuses (`NCP0014`): `decimal`s are compared with operators.
- Nor does it lower a unary minus of a `decimal` (`NCP0014`, "Neg needs a numeric operand"): a Currency literal's exact value (`Lowerer.Currency.cs`, `LiteralScaled`) is read from its digits as an `Int64`, without `decimal`.
- No `??=` and no assignment to a member of a computed object whose value is used; no conditional of two tuple literals converted to another tuple type: each written as statements.
- The native core has neither `Directory.GetCurrentDirectory` (`Path.GetFullPath(".")` gives it) nor `Path.IsPathRooted` (the preprocessor's `IsRooted`, Windows' rule).
- Two local functions of one name and signature in lambdas of one class (`Expr Instance()` in `Lowerer.Rtti.cs`' and `Lowerer.PublishedProperties.cs`' lambdas of one parameter list) are one function's name to the Native C# frontend, `NCP0003` ("duplicate function"): each local function in a lambda has a name of its own in the class.
