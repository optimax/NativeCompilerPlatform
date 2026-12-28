# CSpeed

Native C# against C and against .NET's Native AOT: six programs written alike in C# and in C, built at `-O2` by `ncs` and by the pinned toolchain's `clang-cl`, the C# programs built once more by .NET's Native AOT from the same sources, timed under the same load, as ratios (TO-DO "Tools: A Benchmark of Native C# Against C", "Tools: Native C# Against .NET's Native AOT", and "Tools: CSpeed's Generic Program, Native C# Against Native AOT's Shared Generic Code"; `Documents\DevTools-Audit.md`, section 8.8, and its recommendation 13; `Documents\native-aot-vs-native-csharp.md`, section 6). The goals expect speeds comparable to C, C++ or Rust; `tools\MathSpeed` and `tools\HashSpeed` measure against the CLR.

```bash
dotnet run -c Release --project tools/CSpeed
```

## The programs

Each is `programs\<name>.cs` and `programs\<name>.c`: the same algorithm on the same data of the same sizes, each printing a checksum of its work, so that the work cannot be left out and the tool can check that the three builds agree.

| Program | What it does |
|---|---|
| `strings` | String building: 200,000 pieces ("item", the piece's number in decimal, a comma) appended to a builder, made a string, and the string's 2.1 million characters hashed (FNV-1a); 25 times |
| `hashing` | 2^20 keys drawn from 2^20 values counted in a hash table of 2^21 slots (open addressing, linear probing, MurmurHash3's 64-bit finalizer), then 2^20 other keys looked up; 3 times |
| `sorting` | 2^20 pseudo-random ints sorted by a quicksort (the median of three, Hoare's partition, recursion on the smaller part, insertion sort below 17 elements), then hashed with a count of the pairs out of order; 4 times |
| `numeric` | The Mandelbrot set's iterations in doubles over 640 by 640 points of [-1.5, 0.5] x [-1, 1], at most 400 a point |
| `allocation` | Binary trees of depths 4 to 14 by twos, 2^(18 - depth) of each: each node allocated after its children, counted, and freed children first (3.1 million nodes) |
| `generics` | A generic binary min-heap (`MinHeap<T>`) and drain algorithm constrained by a generic interface (`IEntry<T>`), instantiated over two sealed classes (`RecordA`, `RecordB`) and a struct (`ValueC`), each pushing and popping 2^15 elements 20 times and folding their weights |

Where C has a library's counterpart, each side uses its own: the C# `strings` a `StringBuilder` and its `Append(int)`, the C a buffer of UTF-16 characters that doubles its capacity from 16, as .NET's default, and its own decimal digits; the C# `allocation` class objects, freed by `Free` as Native C# frees them (the Language Reference, section 4), the C `HeapAlloc` and `HeapFree` on the process heap, where `ncs` allocates class objects and what the C runtime's `malloc` calls. Where C has none (the hash table, the sort), both are written by hand, line for line, and their arrays are zeroed on both sides, as C#'s `new` zeroes them. In `generics`, the C program writes out the heap and drain once for each of the three types (`RecordA` and `RecordB` on the process heap, `ValueC` by value), as Native C#'s specializer makes it. The pseudo-random numbers are Knuth's MMIX linear congruential generator on both.

`bench.cs` and `bench.h` are what the programs of each language share: the work's start and its report, as below.

`aot.cs` is what the Native AOT builds add, and `ncs` never compiles: Native C#'s `Free`, which .NET has not, as an extension method that does nothing. So on Native AOT the objects that `allocation`, `strings` and `generics` free are left to its garbage collector, one of the main differences below. The two builds of a C# program are otherwise of the same sources, and each calls its own library: `strings`' `StringBuilder` is .NET's own on Native AOT, the native core's under `ncs`.

## How they are built

- The C# program by `ncs -O2 <name>.cs bench.cs`: LLVM's `default<O2>` pipeline, for the baseline x86-64 processor.
- The C program by `clang-cl /c /O2 /clang:-O2 /GS- /Zl /X`, then linked by `NativeCompiler.Linker.LinkExecutable`, as `ncs` links its own programs: `lld-link` with the same options (`/nodefaultlib /opt:ref /opt:icf`), and the import libraries of `kernel32.dll` and of `ntdll.dll`'s `memcpy`, `memmove` and `memset` made by `llvm-dlltool`. So the C side needs nothing the toolchain does not pin: no C runtime, no Windows SDK, no Visual Studio. `bench.h` declares the Windows functions the programs call and defines `_fltused`; each program's entry point is `start`, which ends with `ExitProcess`.
  - `clang-cl`'s `/O2` is clang's `-O3`, so `-O2` is given to clang itself after it (`/clang:-O2`). It compiles for the baseline x86-64 processor, as `ncs` does.
  - `/GS-` leaves out the security cookie, which the C runtime would supply; `/Zl` the C runtime's default libraries; `/X` the system's headers.
  - In its Visual C++ mode clang wraps signed overflow (`-fwrapv`), as C#'s unchecked arithmetic does. It may contract `a * b + c` (`-ffp-contract=on`), but the baseline x86-64 processor has no fused multiply-add, so the doubles are computed as C# computes them, and `numeric`'s checksums agree.
  - Clang's `-O2` turns on LLVM's loop and straight-line (SLP) vectorizers (`-vectorize-loops`, `-vectorize-slp`); `ncs`'s `default<O2>` has both too, since LLVM turns them on for that pipeline whatever the C API's options say. The two pipelines differ in loop interchange only, which `ncs` runs and clang does not, and which interchanges no loop of the six programs (`src\core\NativeCompiler.LLVM\implementation.md`, "The Optimizer's Options").
- The C# program once more by .NET's Native AOT, from the same `<name>.cs` and `bench.cs` with `aot.cs`: `dotnet publish -c Release` of a project the tool writes in `work\aot\<name>`, with `PublishAot`, the runtime `win-x64`, `net10.0`, and otherwise the defaults of the SDK (11.0.100 on ATLAS).
  - The ILCompiler is 10.0.12 (`Microsoft.DotNet.ILCompiler` and `runtime.win-x64.Microsoft.DotNet.ILCompiler`), with the Native AOT runtime pack and the ILLink pack of the same version. The project pins them by `RuntimeFrameworkVersion`, since the SDK would ask for its own latest patch, 10.0.15, which the machine's NuGet cache has not. It restores from that cache alone: the `nuget.config` in `work\aot` has the cache as its only source (`<clear/>`), so the build never goes to the network, and fails where the cache lacks a package.
  - ILC's options are the SDK's for Release: `-O`, RyuJIT optimizing. No `OptimizationPreference` is set, so neither `--Ot` nor `--Os`, and not the static profile data (`.mibc`) that `Speed` would add.
  - The instruction set is ILC's default for x64, the baseline x86-64 (SSE2), the same as `ncs`'s and clang's: ILC writes the same object with `--instruction-set:x86-64` as without, and a different one with `x86-64-v2` (checked on `numeric`, 2026-11-30).
  - The garbage collector is the default one: the workstation collector, concurrent (`GCSettings.IsServerGC` false, `LatencyMode` `Interactive`).
  - The executable joins .NET's runtime for Native AOT (the collector, the type system's services) and links with Visual Studio's C++ linker (`link.exe`, which the ILCompiler finds by `vcvarsall.bat`) and the Windows SDK's libraries.
  - The tool puts Visual Studio's installer folder first on the `dotnet` process's path: `VsDevCmd.bat` runs `vswhere.exe` from that folder as the current directory, which `cmd` does not search where `NoDefaultCurrentDirectoryInExePath` is set, as it is in an agent's shell.

The executables are in the tool's output folder, `bin\Release\net10.0\work`: `<name>-c.exe`, `<name>-cs.exe` and `<name>-aot.exe`.

## How they are timed

The machine runs other builds and checks, so the time of a run varies several times over from one moment to the next. The tool follows the root `implementation.md`'s trap "A check of speed compares under the same load, or counts work":

- A pass runs each program's three builds one after the other, in one of six orders by turns: the three rotations of C, Native C# and Native AOT, then the three of the reverse order. So in three passes each build has run first, second and third, and in six each has run right after each of the others twice; a number of passes divisible by 6 balances them. The tool runs 9 passes by default.
- Each program times its own work, between `Bench.Start` and `Bench.Report` (`bench_start` and `bench_report`), which leaves out the process's start and the native core's or .NET's runtime's: the microseconds by the performance counter (`Stopwatch`, `QueryPerformanceCounter`), and the cycles Windows counts for the work's thread (`QueryThreadCycleTime`), its time on a processor without the time it waited for one.
- Each ratio is a C# build's median pass over the C program's, Native C# / C and Native AOT / C: 1 is the same speed, 2 twice C's time. The tool gives them by time and by the thread's cycles, with the least and the greatest of the passes' own ratios (each pass's C# run over the same pass's C run), and the geometric means of the six ratios, with Native C# / Native AOT, the quotient of the two.
- The cycles leave out the time a thread waits for a processor, so they swing less under load; they still take in what the other programs do to the caches, the memory and the processor core's other hardware thread. They also leave out what Native AOT's collector does on a thread of its own, which the time takes in.
- The tool gives how busy the processors were during the passes (`GetSystemTimes`), its own one thread of 24 included.

The tool exits 0 when every program builds and runs and each program's three builds give the same checksum, 1 when a build or a run fails or a program's checksums differ (it marks that row), and 2 on a wrong option.

The options:

- `--ncs <ncs.exe>`: the compiler, by default the Release build of `src\frontends\csharp\NativeCSharp.Compiler`. `ncs` reads the core's sources from its own repository's `runtime\NativeCore`, so another worktree's `ncs` measures that worktree's core.
- `--passes <n>`: the passes, by default 9.
- `--only <program>`: that program only; it may be given several times.

## Results

On ATLAS (24 logical processors), 2026-12-04, 07:34 to 07:36, with the `ncs` of `main` at 2ed0e1ae4, Native AOT's ILCompiler 10.0.12, 18 passes, the processors 16% busy during them:

By time:

| Program | C ms | Native C# ms | Native AOT ms | Native C# / C | The passes' ratios | Native AOT / C | The passes' ratios |
|---|---:|---:|---:|---:|---:|---:|---:|
| strings | 135.2 | 150.8 | 136.3 | 1.12 | 1.09 to 1.13 | 1.01 | 0.98 to 1.04 |
| hashing | 112.3 | 121.3 | 125.8 | 1.08 | 0.96 to 1.13 | 1.12 | 0.99 to 1.33 |
| sorting | 206.1 | 217.6 | 205.2 | 1.06 | 1.03 to 1.08 | 1.00 | 0.98 to 1.02 |
| numeric | 105.5 | 105.2 | 105.7 | 1.00 | 0.97 to 1.02 | 1.00 | 0.98 to 1.03 |
| allocation | 80.3 | 91.9 | 27.8 | 1.14 | 1.12 to 1.17 | 0.35 | 0.32 to 0.37 |
| generics | 146.6 | 142.0 | 244.2 | 0.97 | 0.92 to 1.01 | 1.67 | 1.58 to 1.74 |

By the thread's cycles:

| Program | Native C# / C | The passes' ratios | Native AOT / C | The passes' ratios |
|---|---:|---:|---:|---:|
| strings | 1.12 | 1.10 to 1.13 | 1.01 | 0.97 to 1.04 |
| hashing | 1.08 | 0.96 to 1.14 | 1.11 | 0.97 to 1.30 |
| sorting | 1.05 | 1.05 to 1.06 | 0.99 | 0.99 to 1.00 |
| numeric | 1.00 | 0.99 to 1.00 | 1.00 | 0.99 to 1.01 |
| allocation | 1.14 | 1.12 to 1.17 | 0.34 | 0.33 to 0.36 |
| generics | 0.97 | 0.93 to 0.99 | 1.67 | 1.62 to 1.74 |

The geometric means: Native C# / C 1.06 by time and by cycles, Native AOT / C 0.93 by time and by cycles, and so Native C# / Native AOT 1.14 by time and by cycles. A second run at 07:36 to 07:37, 18 passes at 36% busy, gave Native C# / C 1.12, 1.04, 1.06, 1.00, 1.15 and 0.97 by time (the geometric mean 1.05; 1.05 by cycles), Native AOT / C 1.05, 1.15, 1.00, 1.00, 0.36 and 1.68 (0.95; 0.95 by cycles), and Native C# / Native AOT 1.11 by time and by cycles.

What the Native AOT builds' ratios say, from the programs' code, the disassembly of the three builds (`llvm-objdump` on ILC's object, on the C object and on `ncs --keep-object`'s), and probe builds that are not part of the tool:

- Over the six, Native C# takes 1.14 times Native AOT's time (1.11 in the second run), and `allocation` accounts for more than all of it: without `allocation`, the geometric mean of the other five's Native C# / Native AOT is 0.92 (1.11, 0.96, 1.06, 1.00 and 0.58 by time; 0.90 in the second run).
- `generics`: Native C# takes 0.97 of C's time (0.97 by cycles; 0.97 and 0.96 in the second run), while Native AOT takes 1.67 of C's time (1.67 by cycles; 1.68 and 1.68 in the second run), so Native C# takes 0.58 of Native AOT's time (Native AOT 1.72 times Native C#'s). The disassembly explains the gap directly: `ncs` specializes `MinHeap<T>` and `Drain<T>` separately for `RecordA`, `RecordB` and `ValueC`, folding each class's constant interface table and inlining `Compare` and `Weight` directly into the heap loops. Native AOT specializes `MinHeap<ValueC>` and `Drain<ValueC>` for the struct, but emits one shared canonical body (`MinHeap<System.__Canon>` and `Drain<System.__Canon>`) for both classes: every constrained `Compare` and `Weight` call reads the interface dispatch cell out of the type's generic dictionary and makes an indirect call, and every store into `_items` calls `TypeCast.StelemRef` (write barrier and array covariance check). A probe build that timed the three instantiations separately confirmed it: `ValueC`, specialized by both, runs at nearly the same speed across all three (~44 ms in C, ~42 ms in Native C#, ~47 ms in Native AOT), whereas the two classes (`RecordA` and `RecordB`) take ~48 and ~58 ms in Native C# (matching C's ~44 and ~64 ms) against ~97 and ~103 ms in Native AOT. Native AOT ran zero garbage collections (`GC.CollectionCount` 0 for generations 0, 1 and 2, 0 ms pause), so none of its extra time is the collector.
- `allocation`: Native AOT takes 0.35 of C's time (0.34 by cycles; 0.36 in the second run; 0.29 on the busier 2026-11-30 run below), so Native C# takes 3.3 times Native AOT's. This measures a collector against a heap, not the code generators. `aot.cs`'s `Free` does nothing, so no node is freed one by one: Native AOT's `new Node` calls the runtime's allocation helper (`RhpNewFast`, which takes the object's room from the thread's allocation context) and two write barriers (`RhpAssignRef`) for its fields, and `Release` still walks each tree, its `Free` compiled to nothing. A probe build that prints `GC.CollectionCount` at the process's exit counted 5 collections in a run, one of them of generation 1, for the 95 MB of nodes, with 1.3 ms of pauses in all: by the time a collection comes the trees are dead, and it finds little alive. C and Native C# call `HeapAlloc` and `HeapFree` for each of the 3.1 million nodes, Native C# through `Free` and the destructor chain.
- `strings`: Native AOT takes 1.01 of C's time (1.01 by cycles; 1.05 and 1.06 in the second run), Native C# 1.12 (1.12). The builders differ: .NET's keeps a list of chunks of at most 8,000 characters and does not copy what it holds as it grows, and `ToString` copies each chunk once; the native core's is one array that doubles, copying what it holds each time (the header of `runtime\NativeCore\System\Text\StringBuilder.cs`), as C's buffer doubles by `HeapReAlloc`. And each round's string, 2.1 million characters (4.2 MB), goes to .NET's large object heap: the probe build counted 24 collections in a run, all of generation 2, which paused the program 41 to 47 ms in all (3 runs), about a fifth of its time. What else the difference is made of, the tool does not say.
- `hashing`: Native AOT takes 1.12 of C's time (1.11 by cycles; 1.15 and 1.15 in the second run), Native C# 1.08 (1.08; 1.04 in the second run). RyuJIT removes the bounds checks of the table's loops, since it sees the arrays' lengths and the slot is masked, where `ncs` keeps them; but it calls `Mix` for each key, where clang and `ncs` inline it. A probe build with `Mix` marked `AggressiveInlining`, run in turns with the three builds for 16 passes, took 1.09 of C's cycles where the AOT build took 1.12 and Native C# 1.06: the call is a quarter of the AOT build's 12% over C there, and half of its 6% over Native C#. The collector is not the rest: a run makes one collection, which paused it 0.2 to 6.2 ms (3 runs). What the rest is made of, the tool does not say; the AOT program's tables (24 MB a round, on the large object heap) stay until a collection, its working set 82 MB at the end, where C and Native C# free each round's tables by `HeapFree`.
- `sorting`: Native AOT takes 1.00 of C's time (0.99 by cycles), Native C# 1.06 (1.05). RyuJIT keeps bounds checks in the partition's loops, comparing `i` and `j` with the array's length at each step, where clang has none, and its build still runs at C's speed or faster. What the 5 to 6% between the three is made of, the tool does not say.
- `numeric`: the three at C's speed (1.00 across all three), each a scalar SSE2 loop over doubles, with no fused multiply-add on the baseline x86-64 and no vectors.

An earlier three-way run before `generics` was added, on ATLAS on 2026-11-30 (10:17 to 10:19, `main` at 53bf353c9, 18 passes at 96% busy with main's checks and another agent's), gave Native C# / C 1.19, 1.07, 1.07, 1.02 and 1.11 by time (geometric mean 1.09; 1.09 by cycles), Native AOT / C 1.10, 1.20, 0.98, 1.00 and 0.29 (0.82; 0.82 by cycles), and Native C# / Native AOT 1.33 by time (1.32 by cycles); a second run at 10:24 (81% busy) gave 1.09, 0.84 and 1.29 by time (1.07, 0.84 and 1.28 by cycles). Under heavy load a single pass's ratio swings widely (`hashing`'s 0.75 to 2.27 by time), while the medians and the cycles hold.

Earlier runs measured Native C# against C only. On ATLAS (24 logical processors), 2026-11-16, with the `ncs` of `main` at b376841e and its core with the builder's integers written without a string (TO-DO "Native C#: StringBuilder.Append of a Number Without a String Per Number"), 15 passes, the processors 46% busy during them with other agents' builds and checks:

| Program | C ms | Native C# ms | Native C# / C | The passes' ratios | By the thread's cycles | The passes' ratios |
|---|---:|---:|---:|---:|---:|---:|
| strings | 140.5 | 166.2 | 1.18 | 1.10 to 1.27 | 1.18 | 1.09 to 1.28 |
| hashing | 172.9 | 179.5 | 1.04 | 0.90 to 1.26 | 1.04 | 0.93 to 1.25 |
| sorting | 237.0 | 250.2 | 1.06 | 1.00 to 1.13 | 1.05 | 0.99 to 1.13 |
| numeric | 110.3 | 109.7 | 0.99 | 0.97 to 1.08 | 1.00 | 0.98 to 1.02 |
| allocation | 99.4 | 114.4 | 1.15 | 1.08 to 1.31 | 1.15 | 1.09 to 1.30 |

The geometric mean of the ratios is 1.08, by time and by cycles. The ratios are the result, not the milliseconds, which depend on the machine and its load: `hashing`'s C program, bound by the memory, took 141.6 ms a pass in another run at 32% busy and 273.2 ms in one at 100%. A run of `strings` alone the same hour, 9 passes at 34% busy, gave 1.22 by time (1.13 to 1.31).

Before the builder wrote integers into its own array, with the `ncs` and the core of `main` at 93acc29c (15 passes at 51% busy), `strings` was 3.62 by time (3.47 to 3.77; 507.0 ms against C's 140.0), the other four within 0.03 of the ratios above (1.06, 1.07, 1.01 and 1.17), and the geometric mean 1.37. Other runs that day gave the four within 0.1 of these, and `strings` 3.21 to 3.62, though a single pass's ratio swings widely under a full load:

- 9 passes at 32% busy: 3.53, 1.05, 1.07, 1.00 and 1.07 by time (the passes' ratios within 0.95 to 1.27 but for `strings`, 3.50 to 3.56); the geometric mean 1.33.
- 9 passes at 98% busy (the programs then timed in their own `Main`, the work the same): 3.21, 1.12, 1.02, 0.97 and 1.14 by time; the passes' ratios 2.49 to 3.94 for `strings`, 0.84 to 1.24 for `numeric` and 0.88 to 1.54 for `allocation`; the geometric mean 1.32.

What they say of Native C# against C:

- `numeric`, a loop of doubles over locals, runs at C's speed.
- `hashing` and `sorting`, loops over arrays, take 4 to 7% more than C; the C# arrays' indices are checked, the C's not. The tool does not say what the difference is made of.
- `allocation` takes 7 to 17% more than C, the most variable of the five: both allocate on the process heap, and the C# program's objects are freed through `Free`, which runs their destructor chain.
- `strings` takes 1.2 times C's time. The core's `StringBuilder.Append(int)` writes the number's digits into the builder's array, as C writes them into its buffer (`runtime\NativeCore\System\Text\StringBuilder.cs`, `AppendInteger`). Before, it made a string of the number (`Append(NativeCore.Number.Text(value, null))`) and copied it in, 3.5 times C's time; measured once then, 7 passes alternating with the C program: the same C# program appending each number's digits as chars, which gives the same text and checksum, took 225 ms a pass against `Append(int)`'s 506 ms and C's 139 ms, and without the numbers at all 83 ms. The tool does not say what the rest of the difference is made of; the C# builder's array indices are checked, the C buffer's not.
