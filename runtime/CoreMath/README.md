# CoreMath

The correctly rounded math library: CORE-MATH's correctly rounded functions, translated from C into C# (TO-DO "Native C#: Math's Transcendental Functions"), a small library of their own that `ncs` builds into `CoreMath.nlib` and that programs of every language join (`Documents\architecture\core-math-library-v1-draft.md`). CORE-MATH is at `upstream\core-math`, pinned by `upstream\core-math-pin.json`. Each function gives the exact value rounded once to the nearest double or float, ties to even. So its result is the same on every platform, and it equals .NET's (Windows' UCRT's) wherever UCRT's is correctly rounded.

The native core calls it: `runtime\NativeCore\NativeCore\MathTranscendental.cs` exposes the functions as `Math`'s and `MathF`'s members, by their qualified names (`CoreMath.CoreMathSin.cr_sin`), and `MathFused.cs`'s `FusedMultiplyAdd` members call the library's `Fused.Fma`. No program binds against the library: a C# program has `Math`, a Pascal program System's and System.Math's functions.

## A library of its own

The library calls nothing of the core, so that it joins a program of any language without bringing the core and C#'s object model with it (the draft, section 4). It may hold:

- static functions, in static classes;
- structs whose fields are primitives and pointers;
- globals of read-only data, its tables (`Intrinsics.ConstantData`).

Nothing else: no class or interface, no string, array, delegate or box, no static field, no initializer of any kind, finalizer, failure class, root, whole-program function, import, export or generic template. The build enforces it: the library's module must verify alone, and a module with anything else is refused with NC0003, naming what and where.

Its namespace is `CoreMath`, so that none of its names meets one of the core's in the core's compilation, which binds the library's view: its `Intrinsics` is not `NativeCore.Intrinsics`, and its `UInt128` hides the `System.UInt128` that a port's `using System;` would bring. Its public surface is the 38 port classes and their `cr_` functions, and `Fused.Fma` of `double` and `float`; everything else is internal.

## How it is built and found

`ncs` builds it as it builds the core, in a compilation of its own (`CoreMathLibrary`, beside `NativeCoreLibrary`): the library's files as `CoreMath/<file>`, against the pinned runtime pack's `System.Private.CoreLib` and `System.Runtime` for C#'s special types, with no core and no defines. Its files are platform source: the `extern` methods of `CoreMath.Intrinsics` are the platform's operations, lowered as the core's `NativeCore.Intrinsics` are. The module is `CoreMath` 1.0; its manifest names no module, only the pseudo-dependencies `compiler`, `references` and `source` that identify the build that made it.

Each build takes the first of:

1. where it names a core (`--core`, `--shared-core`), the library of the hash that core records, beside that core's file, beside the compiler or in the cache folder;
2. `CoreMath.nlib` beside the compiler, as a layout has it;
3. `CoreMath-<key>.nlib` in the core's cache folder (`runtime\NativeCore.cache`, or `NATIVE_COMPILER_CORE_CACHE`), the key the hash of the compiler, the references and this folder's source;
4. the library made from this folder (`NativeCoreFolders.MathSource()`: the folder `CoreMath` beside the core's source), and written to the cache folder.

Where none is, the build is refused with NC0003. The core records the library by its declarations' hash, and its cache key includes that hash, so the core is lowered again only where the library's declarations change; every build that joins the core joins the library's code before it, the core's DLL included. `ncs --emit-core <file>` writes `CoreMath.nlib` beside the core's file. `npas` cannot make it: it finds the library the core records among its library folders, beside `npas` and in the core's cache folder.

## The files

There is one C# file for each CORE-MATH C file, named after the function: `acos.cs` from `src\binary64\acos\acos.c`, `acosf.cs` from `src\binary32\acos\acosf.c`. Nineteen functions are ported in both sizes: `acos`, `acosh`, `asin`, `asinh`, `atan`, `atan2`, `atanh`, `cbrt`, `cos`, `cosh`, `exp`, `log`, `log10`, `log2`, `pow`, `sin`, `sinh`, `tan` and `tanh`.

- Each file is a public static class, `CoreMath<Name>` (`CoreMathAcos`, `CoreMathAcosf`), with the C function as `public static ... cr_<name>(...)`. The classes are `unsafe`, since their tables are made from a `byte*`.
- Its helpers keep their C names, and the headers it includes (`dint.h`, `qint.h`, `tint.h`, `pow.h`) are inlined.
- Each file starts with its source file's copyright and MIT notice, as the license asks. `THIRD-PARTY-NOTICES.md` has CORE-MATH's license.
- `CoreMathSupport.cs` holds what the C takes from its compiler and C library, and what the ports share:
  - `CoreMathBuiltins`: `__builtin_fma` (`Fused.cs`'s `Fused.Fma`: the processor's FMA where it has one, else an exact software FMA), `fabs`, `sqrt`, `copysign`, the roundings (the core's `MathRounding.cs`'s bit algorithms, restated without its digits, modes and exceptions), `fmax`, `fmin`, `nan`, `inf`, `isnan`, `mul_overflow`, the bit counts `clz` (HNIR `LeadingZeroCount`) and `ctz`, `NAN` and `INFINITY`;
  - the unions of a double or float with its bits (`b64u64_u`, `b32u32_u`);
  - the constant tables (`DoubleTable`, `UInt64Table`, `UInt128Table` and their kin), which read their values through a pointer to read-only data, made from literals of 16-bit units by `Intrinsics.ConstantData`.
- `Intrinsics.cs` declares the platform's operations the library uses (`BitsOf`, `DoubleOf`, `SingleOf`, `SquareRoot`, `FusedMultiplyAdd`, `ProcessorFeatures`, `MultiplyHigh`, `LeadingZeroCount`, `ReadElement`, `ConstantData`), `Fused.cs` the FMA, and `UInt128.cs` the 128-bit integer the ports use, restated from the core's.
- A port that uses 128-bit integers declares C's `uint128_t` itself, over the library's `UInt128`.

## The translation

The ports read as their C does, statement for statement, so that a later CORE-MATH fix can be carried across by comparing the two. Where C# differs from C:

- **Truth values.** C's ints used as conditions become explicit tests (`!= 0`), and its comparisons used as ints become `? 1 : 0`.
- **Conversions.** C's implicit narrowing (a 128-bit value to 64 bits, a `uint64_t` to an `int`) is written as a cast. Shift counts are `int`.
- **Unions** of a double with its bits become `Intrinsics.BitsOf` and `DoubleOf`. A union struct (`dint64_t`) becomes a struct with both views.
- **Pointers and arrays.**
  - A pointer parameter becomes `ref`, or `in` where it is only read. An out parameter that is read first is `ref` (`pow2`).
  - Functions whose operands may alias (`add_dint`, `add_tint`) take them by value: the C reads every aliased part before writing.
  - A one-element array local (`tint_t t[1]`) becomes a struct local.
  - A constant table is a table struct over read-only data (`CoreMathSupport.cs`), so that natively it is bytes of the image, not code: `new UInt64Table(Intrinsics.ConstantData("\u0000…"))`, the literal its 16-bit units, which the compiler makes a read-only HNIR data global of those bytes in `.rdata`, aligned to 16 bytes, never a string, and gives its address as a `byte*` (`Documents\architecture\core-math-library-v1-draft.md`, section 5.5). The struct holds the pointer and reads its values unaligned and unchecked, as the C reads its arrays (`Intrinsics.ReadElement`). A program that reaches no function of a table carries none of its bytes. A table is no string, the core's counted type: a struct that held its string retained and released it at each value read, with a cleanup (TO-DO "Native C#: The Core's Math at Speed"). On the CLR, `tools\CoreMathCheck`'s stub of `ConstantData` gives the literal's characters' address.
  - A local array (`double L[3]`) is a `stackalloc` pointer, not a span, whose element reads would be calls.
- **Scopes.** A name that C declares again in a nested block is renamed, or the block is made a sibling, since C# refuses the shadowing (CS0136).
- **Rounding.** .NET rounds to nearest only. The code that reads the rounding mode, and its branches for the other modes, is removed. So is the floating-point environment's flag code (`fenv.h`, `set_flag`), whose flags .NET does not expose.
- **FMA.** The backend targets baseline x86-64, which has no FMA instruction. `__builtin_fma` is the processor's FMA where it has one, and otherwise is computed exactly in integers and rounded once (`Fused.cs`), so the results are those of CORE-MATH built with the processor's FMA either way (TO-DO "Native C#: The Core's Math at Speed"). Each `cr_` function is marked `[MethodImpl(MethodImplOptions.AggressiveOptimization)]`, which the compiler takes for processor versions (HNIR `Function.ProcessorVersions`): it is compiled a second time for processors with FMA, with each FMA one instruction inline, and a call tests the processor's features once. Each of the environment variables `DOTNET_EnableAVX2=0`, `DOTNET_EnableAVX=0` and `DOTNET_EnableHWIntrinsic=0` runs the baseline code, software FMA and all, on any processor, as each leaves FMA out of .NET 10's code. .NET 10 ignores `DOTNET_EnableFMA`, and so does the library.

A translator drafted the files from the C, and each was then edited by hand. The drafts are not kept: the C# files are the source.

## How they are checked

`tools\CoreMathCheck` (its `README.md`) compares each port bit for bit with CORE-MATH's C, built as a DLL by the pinned LLVM:

- every float function of one argument on all 2^32 inputs;
- every double function on CORE-MATH's worst cases (its `.wc` files), special values, and at least 100 million random inputs (pairs for `atan2` and `pow`).

Natively, programs compiled by `ncs` hash every function's results over millions of inputs, and the hashes equal the CLR's, with the processor's FMA and with `DOTNET_EnableAVX2=0`, which runs the baseline code and the software FMA (2026-11-12: `f64hash` 3 s and 6 s, `f32hash` under 1 s and 1 s). `tools\MathSpeed` measures each function's time natively against the CLR's (`runtime\NativeCore\README.md` has the ratios). NativeExecution's `math-transcendental` agrees with the CLR where UCRT is correctly rounded. Its `math-correctly-rounded` checks the correctly rounded bits where UCRT's are off by one.

Moving `upstream\core-math` to a newer commit means carrying each changed C file's diff into its port, then running `tools\CoreMathCheck` on the functions that changed.
