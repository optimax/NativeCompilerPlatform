# How ncs Compiles Itself

TO-DO "Self-Hosting: Explain", written once TO-DO "Self-Hosting: Stage 2" was done (2026-11-04).

## 1. The short answer

The assumption was that .NET is no longer needed and that all compilation goes through `ncs`. That is half right.

- **Right:** a native `ncs` (Stage 1 and after) runs without .NET. It is an ordinary Windows executable that imports only Windows' own DLLs (`kernel32.dll`, `ntdll.dll`, `icu.dll`, and for `TimeZoneInfo`, as .NET's does, `advapi32.dll` and `user32.dll`) and LLVM's `LLVM-C.dll`; no CLR, garbage collector or JIT is loaded. It compiles C# programs, and its own source, to native executables, and what it builds is byte for byte what the .NET-hosted compiler builds.
- **Not quite:**
  - **.NET's files are still read**, though never run. Roslyn binds C# against metadata, so a native `ncs` reads `System.Private.CoreLib.dll`, `System.Runtime.dll`, `System.Linq.dll` and `System.Security.Cryptography.dll` of the pinned runtime pack (`Microsoft.NETCore.App.Runtime.win-x64` 10.0.12) from `runtime-pack` beside it, as Stage 0 does, and the helper libraries' `NativeCSharp.Helpers.dll` and `NativeCompiler.Helpers.dll` from its own folder, as a C compiler reads headers. The code those files describe is not used: the native core's code, from its `.nlib`, is joined into every program instead. They could ship beside `ncs` as a reference pack.
  - **.NET still starts the chain.** The first compiler, Stage 0, is built by the .NET SDK and runs on .NET. Only once a native `ncs` exists can it build the next one. Keeping a native `ncs` as the seed would remove that step; the repository does not do so yet.
  - **Everything else in the repository is .NET.** `DevTools.slnx`, the checks (`tests\*`), the tools (`tools\*`), and the extraction of Roslyn's source that the compiler is built from (`tools\RoslynDependencyAudit\run-compiler-audit.sh`) are built and run by the .NET SDK. `ncs` compiles Native C# programs; it does not replace `dotnet build` for this repository.

## 2. The stages

| Stage | What it is | Built by | Runs on |
|---|---|---|---|
| 0 | `ncs` from `src\frontends\csharp\NativeCSharp.Compiler` and the projects it references, with the Roslyn package | `dotnet build` | .NET 10 |
| 1 | the same source, with the Roslyn it reaches as source (extracted from `upstream\roslyn`), System.Reflection.Metadata's source (`upstream\runtime`) and the native core, compiled to `ncs.exe` | Stage 0 | Windows, natively |
| 2 | the same source again | Stage 1 | Windows, natively |
| 3 | the same source again | Stage 2 | Windows, natively |

Each stage compiles the same files from the same folder (`tests\SelfHost`'s `work\source`), so the compilers can be compared by what they produce: their HNIR listings of the compiler must be equal byte for byte. When Stage 3's listing equals Stage 2's, the compiler has reached its **fixed point**: it builds itself, and that build builds the same thing again.

What a native stage needs beside its `ncs.exe` (the manual's section 11.2): `LLVM-C.dll` and `lld-link` from `toolchains\LLVM-23.1.4`; the native core's `.nlib`, `NativeCore.nlib`, which the layout ships beside `ncs.exe`, or the core's source, `runtime\NativeCore`, from which it makes one in its cache; and the metadata files above.

### Why Stage 2 builds in modules

Natively there is no garbage collector, and Roslyn, written for one, frees nothing it allocates; nor does the compiler's own code. Stage 1 building the whole compiler in one process committed 82 GB on a 64 GB machine and was still growing. So Stage 1 builds it in four modules, each in a process of its own (`--declare`, `--emit-module`, `--module`; the manual's section 4): Roslyn's `Microsoft.CodeAnalysis`, `Microsoft.CodeAnalysis.CSharp`, `System.Reflection.Metadata`, and the compiler's own projects, which join the other three into the executable. Each module's build binds the others' sources for their declarations only. A build in modules makes the same module as a build of everything: Stage 0 checks that first, on the CLR.

Roslyn's modules then take 1 to 6.3 GB each natively. The last one, which joins them and runs the platform's stages (pruning, specialization, the lifetime lowering, LLVM) over the whole compiler, peaks at about 14.7 GB (main's checks of 2026-11-17, on 4a73e527): each stage's class objects are made in a region of their own and freed when the stage ends (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)"; about 23 GB without, `--no-regions`, measured on 2026-11-08). It committed 147 GB before TO-DO "Self-Hosting: The Compiler's Memory" found what the stages allocated for nothing. What the CLR's collector makes cheap is what a native build keeps: a semantic model made for each identifier of a class took over 100 GB on its own before it was fixed, and the backend asking afresh, for every class of every interface it looks up at run time, which interfaces the class implements, about 45 GB on the CLR.

## 3. Where it stands

All three stages are done and checked (`tests\SelfHost --stage2`, first on 2026-11-04; main's checks run it daily and after each change to the compiler, and the figures below are from their run of 2026-11-17 on 4a73e527):

- **Stage 1:** its imports are Windows' and LLVM's only, and the programs it builds equal Stage 0's (output, exit codes, HNIR listings).
- **Stage 2:** Stage 1 builds the compiler in modules (the joining module in about 4 minutes), and Stage 2 builds the check's program as Stage 0 does, at `-O0` and `-O2`. Stage 1's listing of the compiler equals Stage 0's: 123,163,187 bytes, and 434,764,723 after specialization.
- **Stage 3, the fixed point:** Stage 2 builds the compiler again, and its listing equals Stage 1's, and Stage 3's executable equals Stage 2's but for the link's timestamp. The compiler builds itself, and that build builds the same thing again.

On the way, the runs found and fixed four things: the joining build put its own documents, and the .NET enums it uses, in another order than the whole build does, which reordered the listing (two fixes); Stage 1 corrupted its heap building Roslyn's first module, because Roslyn binds on several threads and stores values without locks, which only a garbage collector makes safe (the compiler now binds on one thread natively); and the memory above.

## 4. Running it

```bash
dotnet run -c Release --project tests/SelfHost
```

builds Stage 1 and checks it (about 6 minutes on 24 processors). Where Stage 2's time goes, stage by stage, natively against the CLR, is [Self-Hosting-Stage-2-Time.md](Self-Hosting-Stage-2-Time.md) (`--stage-times`, measured on 2026-11-12). With `--stage2` it goes on to Stage 2 and Stage 3 (about 20 minutes in all), stopping any native build that commits more than `--memory-limit` GB (85% of the machine's memory by default). Build the solution first, and run the Roslyn extraction once on the machine (`tools/RoslynDependencyAudit/run-compiler-audit.sh`, about 6 minutes), in the checkout where SelfHost runs. `tests\SelfHost\implementation.md` has the details.
