# Microsoft's Native AOT and Optimax Native C#

A comparison of 2026-11-23: how .NET's Native AOT and this project's Native C# each turn C# into a native executable, and what each choice gives and costs. 

Both produce a native executable from C# that runs without an installed .NET. They differ in what is inside that executable, and that changes what kind of C# program can be written.

## 1. Native AOT: .NET, compiled ahead of time

Roslyn compiles the C# to IL as usual. Microsoft's ILCompiler then turns that IL into machine code, together with the parts of .NET's own libraries the program reaches, using the same code generator as the JIT (RyuJIT).

The executable carries .NET's runtime with it: the garbage collector, the type system's services, exception handling and threading. The semantics are .NET's. Only the dynamic parts are limited: no code generated at run time, no assemblies loaded at run time, and only the reflection that trimming kept.

## 2. Native C#: C#'s syntax, without .NET's runtime

Roslyn serves only to parse and bind the source; its IL is never used. The C# frontend lowers the program into HNIR, the Native Compiler Platform's own intermediate language, which the Pascal frontend also produces. The platform then removes unreachable code, specializes generics, and makes every reference count explicit (the lifetime lowering, LNIR). LLVM generates the code and `lld-link` links it.

The result imports only Windows' own DLLs: no garbage collector, no CLR, no C runtime.

## 3. Side by side

| | Native AOT | Native C# |
|---|---|---|
| Memory | A garbage collector inside the executable | No collector. Class objects are freed explicitly (`Free`, or `using`). Strings, arrays, delegates, boxes and tasks are reference-counted. `--trace` catches double frees and uses after free. |
| Language | Standard C#: any AOT-compatible program runs unchanged | A dialect: the same syntax and types, but a program must free its class objects, or they leak |
| Library | .NET's own libraries, compiled in and trimmed | The project's own native core (`runtime\NativeCore`), written in C# against .NET 10's API, its behavior checked against the CLR by `tests\NativeExecution` |
| Code generator | RyuJIT, run ahead of time | LLVM, through HNIR |
| Generics | Shared code for reference types, specialized code for value types | Every instantiation specialized |
| Platforms | Windows, Linux and macOS, on x64 and ARM64 | Windows x64 only, for now. |
| Other languages | C# only, plus calls to C | A shared platform: Pascal (`npas`) compiles to the same HNIR, `.nlib` modules join both languages, and one object model and object ABI serve both, DLLs included |
| Hello world | Not measured in this project | 343 KB, starting in about 10 to 25 ms (`Native-CSharp-Getting-Started.md`, section 2) |

## 4. What each choice gives and costs

**Native AOT** keeps all of .NET's compatibility: existing code and NuGet packages work if they are trim-safe, and a program never thinks about lifetime. The cost is a garbage collector in every program, with its memory overhead and pauses, and an object model that belongs to .NET alone.

**Native C#** gives deterministic lifetimes and small executables with no runtime underneath. Its objects can be shared with Delphi-style Pascal (or just about any other language): a Pascal class and a C# class are one kind of object, and Pascal's `Free` fits naturally. The cost is that it is a dialect: code written for a garbage collector has to be adapted, and every .NET API a program uses must exist in the native core.

## 5. One source on both

Code written for Native C#, with its `Free` calls, still compiles and runs on ordinary .NET: `Native-CSharp-Getting-Started.md` builds each step of its example with both `ncs` and `dotnet run`. The reverse does not hold: a .NET program that counts on the garbage collector leaks its class objects under `ncs`.

## 6. Measurements

The project's documents name Native AOT as a reference point for performance (`Native-CSharp-Technical-Design.md`, and the measurements in `NativeCSharp-Comprehensive-Implementation-Plan.md`). `tools\CSpeed` measures it: six programs written alike in C# and in C, the C# built by `ncs -O2` and, from the same sources, by Native AOT (ILCompiler 10.0.12, the SDK's defaults, the baseline x86-64 for both), timed in turns under the same load, as ratios of their median passes to C's. On 2026-12-04, 18 passes (16% busy), by time (by the thread's cycles, the geometric means are the same: 1.06, 0.93 and 1.14):

| Program | Native C# / C | Native AOT / C | Native C# / Native AOT |
|---|---:|---:|---:|
| strings | 1.12 | 1.01 | 1.11 |
| hashing | 1.08 | 1.12 | 0.96 |
| sorting | 1.06 | 1.00 | 1.06 |
| numeric | 1.00 | 1.00 | 1.00 |
| allocation | 1.14 | 0.35 | 3.31 |
| generics | 0.97 | 1.67 | 0.58 |
| geometric mean | 1.06 | 0.93 | 1.14 |

Without `allocation` Native C# is 8% faster than Native AOT (geometric mean 0.92, and 0.90 in a second run). `allocation`, binary trees of 3.1 million small objects, is a collector's bump allocation against the process heap: Native AOT leaves the objects to its collector, which finds the trees dead, where Native C# frees each one. `generics`, a generic binary min-heap and drain algorithm constrained by a generic interface (`IEntry<T>`) and instantiated over two sealed classes and a struct, shows the opposite trade-off: Native C# specializes all three instantiations and inlines the interface calls directly, matching C (0.97 of C's time), whereas Native AOT specializes only the struct and shares one canonical body (`System.__Canon`) for the two classes, paying a generic-dictionary lookup and indirect interface dispatch on every comparison and `TypeCast.StelemRef` on every array store (1.67 of C's time, 1.72 times Native C#'s, with zero GC collections). `tools\CSpeed\README.md` gives the passes' ranges, the per-type breakdown, a second run, how each was built and what the differences are made of.

## 7. Sources

- Native AOT: Microsoft's documentation, "Native AOT deployment" (https://learn.microsoft.com/dotnet/core/deploying/native-aot/), and its implementation in .NET's runtime repository (`src/coreclr/tools/aot`).
- Native C#: `Documents\DevTools-Project-Goals.md`, `Documents\Native-CSharp-Getting-Started.md`, `Documents\NCS-User-Manual.md` and the root `implementation.md`.
