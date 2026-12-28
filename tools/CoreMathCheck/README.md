# CoreMathCheck

Checks the ports of CORE-MATH's functions in the CoreMath library (`runtime\CoreMath`, its `README.md`), and the native core's `Math`, `MathF` and generic math members built on them, against CORE-MATH's C and the CLR (TO-DO "Native C#: Math's Transcendental Functions").

The tool compiles the library's files (all but its `Intrinsics.cs`) and the core's math members for the CLR, with stubs of the library's intrinsics and of the few core helpers the members call (`Stubs.cs`). It is not in `DevTools.slnx`, because its main check needs a reference DLL that the local toolchain builds.

## The reference

`oracle\build.sh` builds `oracle\bin\coremath.dll` from `upstream\core-math`'s C. It uses the pinned LLVM (`toolchains\LLVM-23.1.4`, from `tools\fetch-toolchains.sh`, or the `LLVM` variable): clang `-O2` for x86-64-v3, with the processor's FMA for `__builtin_fma` and no FMA contraction. The DLL has no C runtime: `crt.c` and `include\` give what CORE-MATH needs of one. `lp64.py` copies the sources with C's `long` as 64 bits, as CORE-MATH assumes.

```bash
bash tools/CoreMathCheck/oracle/build.sh
```

To build only some functions, name them: `bash tools/CoreMathCheck/oracle/build.sh exp pow`. Each name also builds its float twin (`expf`, `powf`).

## The checks

```bash
dotnet build -c Release tools/CoreMathCheck
```

```bash
dotnet tools/CoreMathCheck/bin/Release/net10.0/CoreMathCheck.dll [--random=N] [--fma] acos expf pow ...
```

The library's `fma` is the processor's where it has FMA, else its software one (`runtime\CoreMath\Fused.cs`; TO-DO "Native C#: The Core's Math at Speed"), which the core's `FusedMultiplyAdd` members call too. The checks take the software one, unless `--fma` gives them the processor's (`Math.FusedMultiplyAdd`): both must pass.

Each named function is compared bit for bit with the reference, and the tool prints `PASS` or the first failures:

- a float function of one argument on all 2^32 inputs;
- a double function on CORE-MATH's worst cases (the function's `.wc` file), special values, and N random inputs (default 20 million);
- a function of two arguments on its worst cases and N random pairs.

The exit code is 0 when every function passes.

The other modes:

- `ucrt NAME...`: compares the reference with .NET's `Math` (Windows' UCRT) on 2 million random inputs, and reports how often and by how many ulps they differ. It checks the reference's build: they should differ rarely, by an ulp.
- `generic`: checks the core's `Math`, `MathF` and generic math members against the CLR on 2 million random inputs.
  - Members that .NET computes itself (`Hypot`, `SinPi`, the degree conversions, the estimates) must agree bit for bit.
  - Members that call UCRT on the CLR may differ by up to 2 ulps.
  - .NET's formulas applied to the core's functions (`ExpM1` as `Exp(x) - 1`) must agree bit for bit.
- `hash32`: prints what `native\f32hash.cs` must print natively, computed from the reference.
- `hash64`: prints what `native\f64hash.cs` must print natively, computed from the library's classes, through the core's members, on the CLR. It needs no reference.
- `show`: picks inputs for NativeExecution's math tests: those at which UCRT agrees with the library, and one per function at which it does not, with the library's bits.

## Natively

`native\f32hash.cs` and `native\f64hash.cs` hash each function's results over 4 million and 1 million inputs. `f64hash.cs` covers `Math`'s double functions, `double`'s and `float`'s generic math members, and both through a type parameter. Compile them with `ncs` and compare their output with `hash32` and `hash64`:

```bash
ncs native/f64hash.cs -o f64hash.exe -O2
```

`genhash64.py` writes `native\f64hash.cs` and `Hash64.cs` from one list of members.

`native\pashash.dpr` does the same for Native Pascal (TO-DO-PAS "Native Pascal: System and System.Math on the CoreMath Library"): it hashes System's and System.Math's transcendental functions of a `Double` over `f64hash.cs`'s inputs and of a `Single` over `f32hash.cs`'s, and prints, under the names those print, a line for each function Pascal has, 20 of `hash64`'s lines and 15 of `hash32`'s, which must equal them. Build it with `npas`:

```bash
npas native/pashash.dpr -o pashash.exe -O2
```
