# Contributing to Native Compiler Platform

Thank you for your interest in contributing to the **Native Compiler Platform (NCP)** (`ncs`, `npas`, and `ncp`).

## Ground Rules

- **Clean provenance:** Never copy code from GPL-licensed compilers (such as Free Pascal) or proprietary compilers/libraries (such as Embarcadero Delphi / VCL). Any third-party dependency added or upgraded must be recorded in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- **Keep it lightweight:** Prefer clear, maintainable C# and Pascal code without heavy frameworks or unnecessary abstraction layers.
- **Language-neutral platform:** `src/core/` (`NativeCompiler.HNIR`, `NativeCompiler.LNIR`, `NativeCompiler.Generics`, `NativeCompiler.Modules`, `NativeCompiler.LLVM`, `NativeCompiler.Linker`, `NativeCompiler.Platform`, `NativeCompiler.FrontendContract`) must never reference any language frontend or Roslyn types.
- **No silent approximations:** A language frontend must either lower a construct faithfully (or according to a documented deviation) or report an explicit diagnostic (`NC0001` / `NP0001`).

## Prerequisites

- Git (with Git Bash on Windows)
- .NET 10 SDK (or .NET 11 SDK; `DevTools.slnx` targets `net10.0`)
- Python 3.10+ (for `tools/DecisionInventory` and `tools/AsterSyntax`)
- LLVM 23.1.4 via `tools/fetch-toolchains.sh` (required for native compilation and execution tests)

## Building and Running Checks

Build the solution in Release mode:

```bash
dotnet build DevTools.slnx -c Release
```

Fast checks that require no LLVM download:

```bash
python tools/DecisionInventory/decision_inventory.py --check
python tools/AsterSyntax/generate.py --check
dotnet run -c Release --no-build --project tests/IRVerifier
dotnet run -c Release --no-build --project tests/Helpers
dotnet run -c Release --no-build --project tests/Modules
dotnet run -c Release --no-build --project tests/PascalParser
dotnet run -c Release --no-build --project tests/PascalSemantics
```

Full native suites (require `tools/fetch-toolchains.sh`, and for `ParserNative`/`SelfHost` require initialized `upstream/roslyn` and `upstream/runtime`):

```powershell
# Run from Windows PowerShell (not Git Bash) on Windows:
dotnet run -c Release --no-build --project tests/Generics
dotnet run -c Release --no-build --project tests/NativeExecution
dotnet run -c Release --no-build --project tests/PascalExecution
dotnet run -c Release --no-build --project tests/PlatformDrivers
dotnet run -c Release --no-build --project tests/SelfHost
```

If you modify HNIR model types in `src/core/NativeCompiler.HNIR`, regenerate binary serialization with `dotnet run -c Release --project tools/HnirBinary`. If you modify `tools/AsterSyntax/Syntax.txt`, regenerate Aster nodes with `python tools/AsterSyntax/generate.py`.

## Submitting Pull Requests

1. Keep each pull request focused on one bug fix or feature.
2. Include regression tests for bug fixes and new compiler or runtime behavior.
3. Update user manuals or language references in `Documents/` whenever user-visible CLI flags or language semantics change.
4. Ensure `dotnet build DevTools.slnx -c Release` finishes with **0 warnings and 0 errors** and all affected test suites pass.
5. By submitting a contribution, you agree that your work is licensed under the repository's [LICENSE](LICENSE) (MIT License with Compiled-Program Exception).
