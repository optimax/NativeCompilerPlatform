# DevTools Goals

DevTools project builds a Native Compiler Platform (NCP).

The Native Compiler Platform (NCP) is one compiler infrastructure for several languages. It takes them to native executables and dynamic libraries for Windows (`win-x64`, `win-arm64`, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`) that need no .NET, CLR, garbage collector or JIT. Each language has a frontend that ends at a shared intermediate form (an IR), and everything after that point knows nothing about which language produced the code.

## Initial Languages

- **Native C#** (ncs.exe): C# syntax and most of its meaning. The frontend is built from Roslyn’s own source, pinned at 5.9.0 (C# 14), rather than a handwritten parser.

- **Native Pascal** (npas.exe): the Delphi 13 dialect plus some extensions, such as helpers like C#’s extension methods, multi-file partial units/classes/methods, try…except…finally, and case on strings. Its parser, Aster, is written for the platform, since no Roslyn exists for Pascal.

Both compilers are written in C#, and each frontend finishes its own language’s rules (overloads, conversions, visibility) before it hands over code.

The languages, as implemented by NCP front-ends, are as close to their root platforms (C# on .NET, Delphi 13) as possible, so that programs written for the root platform still compile with NCP.

`ncs` and `npas` become thin front ends over one language-neutral core.

Nothing should prevent a third (or fourth, ...) language to be added as a front end, as long as it can use the shared platform's interface.  

## The Shared Core

The following projects form the platform, and none of them references a frontend:

- **The Frontend Contract**: a versioned interface (ILanguageFrontend) that checks a frontend’s capabilities before using what it produces.

- **HNIR**: a typed, high-level IR that every frontend produces. It has a verifier and a binary format of its own, and records which language each piece came from without depending on it.

- **Specialization**: generics are expanded into concrete types and methods for a closed world, the whole program known at build time.

- **Lifetime Lowering (LNIR)**: reference-count increments and decrements are made explicit in the code.

- **The Backend**: LLVM 23 through its C API, writing COFF, Mach-O, and ELF object files, linked by `lld-link`, `ld64.lld` (`llvm-lipo` for universal macOS binaries), and `ld.lld`.

- **The Driver** (NativeCompiler.Platform): runs the stages above in order. It also holds the command line both compilers share, reads each library once, joins libraries’ code into the program, and refuses what no language allows. Each language only words those refusals in its own terms.

## Memory and Objects

Nothing is collected by a garbage collector:

- **Class instances** are freed explicitly with Free. A C# using frees its object when it ends, and references to class instances don’t keep them alive. This fits Pascal’s own Free/Destroy naturally.

- **Strings, arrays, delegates, boxes and C#’s tasks** are reference-counted, and so are Pascal’s interfaces. A task is counted because C#’s async code never frees a task it awaits or keeps.

- **Every heap object** starts with a common object header.

The C# and Pascal object models are one unified implementation: one class descriptor, a class handle in HNIR, virtual constructors, class methods, and interfaces found by GUID. 

The platform sets its own layout rules and owes Delphi or CLR no binary compatibility.

## Runtime and Libraries

- The native core is written in Native C#. It is .NET’s types under their own names: LINQ, generic math, a port of .NET’s regular expressions, and correctly rounded math ported from CORE-MATH. It is compiled with each program and cut down to what the program uses, or linked as a shared DLL.

- Pascal’s run-time library is written in Native Pascal.

- `.nlib` (native library) files are the shared library format. Each holds HNIR code, declarations any language can read, and a hash for each section. 
- A C# program can use a Pascal library and the reverse: strings are one type, classes and interfaces cross, and exceptions cross DLL boundaries in both directions. 

## Self-Hosting

- `ncs` compiles itself. Stage 1 is the compiler built natively from its own source, and Stage 2 checks that the C# compiler running on .NET, Stage 1 and Stage 2 produce identical output.

- `npas` is also built natively, and that build is checked to contain nothing of Roslyn or the C# frontend.

## Limits

- The platform targets Windows (`win-x64`, `win-arm64`, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`).

- .NET is allowed only for the first-stage compiler, the C# build that runs on .NET (the bootstrapping compiler). 

- Consuming NuGet packages or compiled .NET assemblies is not a goal, for now: dependencies come as source, compiled into `.nlib` libraries.

- Three type layers are kept apart: a type in the source language, the shared runtime’s type, and the binary-interface type. Two types are never treated as the same just because their bytes match; crossing between languages needs a declared mapping: each type keeps its identity in the libraries’ declarations (an enumeration stays an enumeration), and a conversion is declared only where the languages’ meanings differ.
- DevTools is the base Native Compiler Platform; GUI frameworks (`Native.UI.Windows`, and future `Native.UI.Mac` / `Native.UI.Linux`), visual form tooling (`FormDesigner`, `NuiformGen`), and reusable editor controls live in the separate `Native.UI` repository. A full IDE remains deferred.
- Thin `ncs` and `npas` frontends share one native platform library (`NativeCompiler.Platform.dll` / `libNativeCompiler.Platform.dylib` / `libNativeCompiler.Platform.so`) and shared `NativeCore` library; only `NativeCompiler.Platform` imports LLVM.

## Goal Summary

- **Native code with no runtime underneath.** \
  Compiled programs and the shipped compiler need no .NET, CLR, garbage collector or JIT. Programs run natively, and so does ncs itself.

- **Native C# stays C#.** \
  It keeps C# syntax and mainstream semantics by reusing Roslyn’s own source rather than a handwritten parser, and every deliberate difference is documented.

- **Predictable memory without a garbage collector.**\
  Class instances are freed explicitly with Free or using. Strings, arrays, delegates, boxes and tasks are reference-counted, every heap object starts with the common object header, and a debug mode (`--trace`) catches double frees and use after free, of class objects and counted objects alike, in both languages.

- **Self-hosting.**\
  The compiler, written in C#, compiles itself: the C# build on .NET produces Stage 1 natively, and Stage 1 rebuilds the compiler as Stage 2 with identical output.

- **One language-neutral platform.**\
  Independent frontends sit over one IR, one specialization step and one backend. 

- **Native Pascal.** \
  Delphi 13 language compiled through the same platform, with some extensions: more helpers, try…except…finally, case on strings, and others.

- **C# and Pascal used across languages.** \
  C# programs use Pascal libraries and the reverse: classes, interfaces, strings, arrays, exceptions and generics cross, and exceptions cross DLL boundaries. 

- **Libraries and generics built once, used anywhere.** \
  Generics are expanded at compile time, and `.nlib` libraries carry templates that other modules expand, plus DLLs and caching.

- **A frozen, tested object ABI v1.** \
  This needs the Windows x64, DLL, exception and compiler-object-graph gates, backed by executable conformance tests, for both languages. Until the cross-language object model and exceptions settle, the ABI is versioned, not frozen; the first frozen version is 1.0. 
- **Keeping up with Roslyn and Delphi.** \
  A minimally patched, pinned Roslyn snapshot sits behind a stable boundary, so an upgrade is a controlled, rehearsed step. Delphi compatibility also assured.

- **Native debug information.** \
  The compiler produces useful native debug information: CodeView PDB on Windows, DWARF / `.dSYM` bundles on macOS, and embedded/split DWARF v4 on Linux.
- **A standalone distribution.** \
  The compiler, the native core, LLVM, the linker and the license notices get packaged and installed on a clean Windows, macOS, or Linux machine without .NET, C# tools, or Delphi. (GUI libraries and `FormDesigner` ship separately from the `Native.UI` repository.)
- **.NET’s everyday API in the native core.**
  \
This is what lets ordinary C# programs run unchanged, beyond what the compiler itself needs.
- **Native async and await.** \
  async and await, threads, and a thread pool, as in .NET.
- **Incremental, reproducible builds.** \
The module is the unit that gets rebuilt, with dependency invalidation and deterministic rebuilds. 
- **Speed and memory.** \
  The compiler’s and the programs’. Expecting native speeds comparable to C, C++, or Rust.
- **Native Pascal behaves like Delphi.** \
It matches `dcc64`’s names, messages and results, checked by probes against `dcc64`, without copying any Borland or Embarcadero code.
- **User documentation for both languages.** \
  Each has a user manual, a getting-started tutorial and a language reference, kept current with the features. The cross-language design counts the work done only when both manuals and both language references describe it.
- **Clean provenance.**\
  Exact third-party notices, and no Free Pascal, Delphi, or any other proprietary source code copied. Declarations generated from Microsoft’s Windows metadata are allowed, under its notice.


