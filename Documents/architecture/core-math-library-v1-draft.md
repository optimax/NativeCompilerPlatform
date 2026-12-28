# The Correctly Rounded Math Library v1 — Draft

**Status:** The design of TO-DO "Platform: The Correctly Rounded Math Functions, One Implementation for C# and Pascal", written on 2026-11-29 from `main` at af5c0fe31, on the user's answer (a) to its question: one copy of CORE-MATH's functions, a small library of their own built once by `ncs` into a `.nlib` that ships beside both compilers, which C#'s `Math` and Pascal's `System` and `System.Math` both call. Parts 1 and 2 and the Pascal part are built (section 14, their notes). It leaves no question to the user (section 16).

Other documents and tasks call this design "CoreMath". Its parts are defined in section 14: "CoreMath" part 1 and part 2 are the platform's (the C# line's), and the "CoreMath" Pascal part is the Pascal line's.

## 1. The requirement

The user (2026-11-23, TO-DO-PAS "Native Pascal: System.Math's Results in Their Last Bit, Correctly Rounded or dcc64's"): "The transcendental functions must have the exact same implementation for both C# and Pascal." Asked whether that means one copy or one source with a generated Pascal copy, the user chose (a), one copy (2026-11-29): a C# program's `Math.Sin` and a Pascal program's `Sin` run the same code, so their results cannot drift apart.

Done when the library is built from one source by `ncs`, ships beside `ncs` and `npas`, C#'s `Math`, `MathF` and the generic math members call it, Pascal's `System` and `System.Math` call it, and the Pascal translation of the ports and the tool that writes it are gone, with the checks of section 11 passing.

## 2. Where things stand

As found on 2026-11-29:

- **The ports.** CORE-MATH's 19 functions in both sizes are C# in the native core, `runtime\NativeCore\NativeCore\CoreMath` (its `README.md`): one static class per C file (`CoreMathSin`), the entry point `internal static cr_<name>`, the helpers private, and `CoreMathSupport.cs` with C's builtins, the unions and the table structs. `MathTranscendental.cs` is the only caller (`StaticMathMembers.Sin(a) => CoreMathSin.cr_sin(a)`); `GenericMathTranscendental.cs` forwards to `Math`'s and `MathF`'s members.
- **What the ports take from the core.** All of it in `CoreMathSupport.cs` and the type `UInt128`: `Intrinsics` (`BitsOf`, `DoubleOf`, `SingleOf`, `SquareRoot`, `ReadElement`, `PointerOfChar`), `Fused.Fma` and `Fused.Clz64` (`MathFused.cs`, whose software FMA calls `StaticMathMembers.BigMul`), the roundings `StaticMathMembers.Round`, `Floor`, `Ceiling` and `Truncate` and their `MathF` twins (`MathRounding.cs`, one of them with `MidpointRounding.AwayFromZero`), and the core's `System.UInt128`, which 11 ports use (243 conversions). `__builtin_nan` takes a `string` it ignores (3 calls). No port has a static field, a string other than its tables, an array, a class or an exception.
- **The tables.** 293 tables, 104,569 units (about 200 KB), are string literals of 16-bit units (`new UInt64Table("\u0000…")`), each table struct holding the address of its literal's first unit (`Intrinsics.PointerOfChar`), since an array initializer would be code that stores each element at the start. A literal is a string, the core's counted type, immortal, read through its characters. (Part 1 made them read-only data, 5.5.)
- **Pascal's copy.** `src\frontends\pascal\NativePascal.Helpers\Units\System.CoreMath.pas` (1.5 MB) is the ports translated statement for statement by `tools\CoreMathPascal`, checked bit for bit against them on 2^20 inputs a function (`check.py`, not among the checks). The compilation links the unit only when the lowering first reaches a transcendental function (`PascalCompilation.LinkCoreMath`): System's `Sin`, `Cos`, `ArcTan`, `Ln` and `Exp` are intrinsics lowered to calls of `cr_sin`, `cr_cos`, `cr_atan`, `cr_log` and `cr_exp` (`Lowerer.CoreMath.cs`), and System.Math's routines call externals `external '$coremath' name 'cr_tan'` that are the unit's functions. Its tables are typed constants that `$init` copies at the start from a string constant (`Lowerer.ConstantBytes`).
- **HNIR has no constant data.** A global holds its `Initial` constant (a scalar or a string, `Const`) or its type's zero, and the rest is code: a C# `"…"u8` literal is an array filled element by element, Pascal's typed constant arrays are copied by `$init`.
- **A Pascal program reaches the core's functions only by joining the whole core** (`uses NativeCore.System`), which puts it in C#'s object model (`TObject` rebased onto `System.Object`, the core's initializers joined; `pascal-csharp-across-draft.md`, section 8.5). `npas` finds the core beside itself or in the core's cache folder that an `ncs` build fills (the same draft, section 8.4).

## 3. Decisions

Each is detailed in the section it names.

1. **One library of its own, `CoreMath`** (section 4): the ports move to `runtime\CoreMath`, and `ncs` builds them into `CoreMath.nlib`, a C# module that names no other module. *Why:* a library that needs the core would bring the core, and with it C#'s object model, into every Pascal program that calls `Sin`; one that needs nothing joins any program of any language.
2. **Only plain code** (section 4.2): static functions, structs of primitives and pointers, read-only data; no class, string, array, delegate, box, interface, static field, initializer, failure class or root, which its build checks. *Why:* these are what a Pascal program can join without the core, and what keeps the library's code the same in every program.
3. **Tables are read-only data in HNIR** (section 5): a global with constant bytes, `Global.Data`, in read-only memory, `Global.ReadOnly`; HNIR format 37, or 38 where the given results' 37 lands first (section 12). *Why:* a string is a counted type the library must not hold, and Pascal's copy pays for its tables in start-up code; data costs nothing at the start, is never counted, and serves Pascal's own typed constants later.
4. **The library's own support** (section 6): its `UInt128`, roundings and intrinsics restated from the core's, and the core's FMA moved into it. *Why:* the library cannot call the core, and the FMA is part of what the ports compute, so the core's `FusedMultiplyAdd` then runs the very FMA the ports run.
5. **The core is built against the library** (section 7): a C# library dependency of the core's, private to it, through the library's C# view. *Why:* it is the platform's ordinary path for a library (`nlib-v1-draft.md`, sections 5 and 8), so nothing new decides how the core binds and joins it.
6. **Found as the core is, shown to no one** (section 8): beside each compiler, in the core's cache folder, made from its source by `ncs`; neither language's programs bind against it. *Why:* both compilers already find the core so (the across draft's section 8.4), and a program has `Math` and `System.Math` for the functions.
7. **Joined as HNIR** (section 9): inlining and processor versions as today. *Why:* the join merges the library's code into the program's module before pruning and LLVM, as it merges the core's.
8. **Pascal calls it where it called its copy** (section 10): the same lazy link, its source unchanged but for the copy's removal. *Why:* the link is already where the lowering reaches a function; only what it links changes.

## 4. The library: its source, its module and its build

### 4.1 Source and module

- **Source:** `runtime\CoreMath`, beside `runtime\NativeCore`: the 38 ports and `CoreMathSupport.cs` moved from the core with their history (`git mv`), `README.md` moved from the core's `CoreMath` folder, and three files of its own: `Fused.cs` (moved from `MathFused.cs`), `UInt128.cs` and `Intrinsics.cs` (section 6).
- **Namespace:** `CoreMath`, so that none of its names meets one of the core's (its `Intrinsics` the core's `NativeCore.Intrinsics`, its `UInt128` the core's `System.UInt128`) in the core's compilation, which binds the library's view (section 7), and Pascal's view of the core's `NativeCore` namespace never shows it.
- **Module:** `CoreMath`, version 1.0, language `native-csharp`; the file `CoreMath.nlib`. Its manifest names no module: like the core's, it names only the pseudo-dependencies `compiler`, `references` and `source` by SHA-256, which identify the build that made it (`NativeCoreLibrary`'s rule) and name no library.

### 4.2 What it may hold

Static functions (static classes hold them), structs whose fields are primitives and pointers, and globals with read-only data (section 5). Nothing else: no class or interface, no string, array, delegate or box, no static field (with or without an initializer), no initializer, data initializer, finalizer or first-use initializer, no failure class, no root class or root method, no whole-program function, no import, no generic template. Its functions may hold HNIR failures (an integer division's), which take the program's failure classes at the join, as any part's do (`NlibJoin`, "The module's tables"); CORE-MATH never fails so.

Its build enforces this: the library's module must verify alone (`FrontendHost.Check` of the module by itself), so every function, type and global it names is its own, and nothing of the core can be reached; and a module with anything the list leaves out is refused (NC0003, naming what and where). A use of .NET's library is refused before that, since the compilation has no core to give it (4.3).

### 4.3 How `ncs` builds it

As the core is built, in a compilation of its own (`NativeCoreLibrary.Made`), but without the core:

- **The compilation:** the library's files, as `CoreMath/<file>`, against the pinned runtime pack's metadata (`System.Private.CoreLib`, `System.Runtime`) for C#'s special types, with no core source, no core view and no helper library. Primitives, their constants (`long.MaxValue`, `double.PositiveInfinity`), operators, structs, pointers, `stackalloc`, `ref`, `in` and `out`, and `[MethodImpl]` lower as in the core.
- **Platform source:** files under `CoreMath/` are platform source as the core's are (`NativeCore.IsCore`'s rule, widened to them): their `extern` methods of `CoreMath.Intrinsics` are the platform's operations, lowered as `NativeCore.Intrinsics`' of the same names are (`NativeCore.Intrinsic`, widened to that class); any other `extern` is NC0001.
- **The writer:** `NativeLibraries.Make`, as for any C# library: the code (complete as `Completed` makes a module's, which for this module adds nothing), the C# lowering section, the C# view, the declarations and the symbols. The manifest as 4.1 has it.
- **Errors** in its source are reported as the core's are, and a library with errors is never written (the root `implementation.md`, "The core's view binds in every program's compilation").

### 4.4 Its surface

Public: the 38 port classes (`public static class CoreMathSin`) and their entry points (`public static double cr_sin(double x)`), the names CORE-MATH's C library gives them and Native Pascal's externals already use; and `Fused.Fma` of `double` and of `float`, which the core's `FusedMultiplyAdd` members call. Everything else stays internal: the helpers keep their C names, and the declarations list only the surface.

## 5. Constant tables as read-only data

### 5.1 What HNIR lacks

A table must be bytes in the image, read through a pointer, made at no cost when the program starts and never counted. HNIR cannot say that: `Global.Initial` is one scalar or string constant, a fixed-size buffer is a struct field's type that only code fills, and a string literal is a counted string. So it needs a format change.

### 5.2 The form: `Global.Data` and `Global.ReadOnly`

- **`Global.Data`** (`ImmutableArray<byte>`, empty for none): the global's value when the program starts, its bytes in the target's order (little-endian on every target the platform considers: `target-portability-note.md`). Allowed on a global whose type is a fixed-size buffer of a primitive (`FixedBufferType(u16, 42)`, as a struct's field has), or a struct whose only field is one (Native Pascal's static array of numbers, `Lowerer.StaticArrays.cs`), with exactly as many bytes as the buffer's elements take. Never with `Initial`, `Initializer`, `ThreadLocal` or type parameters.
- **`Global.ReadOnly`** (`bool`): the global is never written. Only a global with `Data` may be read-only. The backend puts it in read-only memory, so a write through a pointer to it faults, as a write to C's `static const` array does.
- **Capability `globals.data`**, a platform feature (`frontend-contract-v1-draft.md`, section 3.2), declared by a module that has a global with `Data`. The C# frontend requires it from part 1, the Pascal frontend since it makes such globals itself (section 5.6, as built); a joined part is checked against the platform's capabilities, not its frontend's (the across draft's section 6.6), so a Pascal build joins the library before then.

### 5.3 The verifier, the listing and the binary form

- **NCP0045**, the next free code: `Data` on a global of another type, of a length that is not the type's, or with `Initial`, `Initializer`, `ThreadLocal` or type parameters; `ReadOnly` without `Data`; a read-only global, or a part of it, assigned, compound-assigned, incremented, given as a `ref` or `out` argument, bound by reference (`BindRef`), taken (`Take`), returned by reference, or operated on atomically (the places the verifier's `NotWritten` already tells apart). Taking its address (`AddressOf`) is allowed: the code reads through the pointer. Code 44 is the given results' (`strings-and-lifetime-v1-draft.md`, section 9).
- **The listing** writes ` readonly` and ` data <n> bytes sha256 <hex>` after the global's type, not the bytes: a listing compares two definitions (the join's rule), which the hash does, and a table of thousands of words would bury a listing.
- **The binary form** writes the bytes as a length and the bytes (`tools\HnirBinary` regenerates `HnirBinary.Generated.cs`, and gains a form for a byte array if it has none: `ByteArray`). `HnirBinary.FormatVersion` goes from 36 to 37, or to 38 where the given results' 37 lands first (section 12).

### 5.4 Pruning, the join and the backend

- **Pruning** drops a global with `Data` that no kept function names. A program that never reaches a table carries none of its bytes, at `-O0` too, where LLVM's passes that drop an unused global do not run: the core and the library are joined into every C# program, and the tables are about 200 KB.
- **The join** keeps a global defined alike in two parts once and refuses one defined differently, as for any global (`NlibJoin`); a name the C# frontend gives by content (5.5) is equal exactly where the data is.
- **The backend** makes a global with `Data` an LLVM global of its type (`[42 x i16]`, or the struct of it) with its bytes as the initializer, `internal`, `unnamed_addr` where its frontend named it by its content (5.5; not a Pascal typed constant, named by its symbol, whose address is its own: 5.6, as built), aligned to at least 16 bytes so that a table read as wider words stays as aligned as C's arrays are; a read-only one is `constant`, which places it in `.rdata`, a writable one in `.data`. Internal rather than `private`, as part 1 found: LLVM gives a private global no symbol in a COFF object, and the symbol is what shows where the global is (the checks, the linker's map). Its LLVM name is `data.<name>`, which no image exports or imports (the backend's `Images.cs` shares the internal globals named `global.`), so each image that uses it has its own copy: right for a read-only one, and a writable one shared by two images (a program and the core's DLL) would be two, which no frontend makes yet. Reads through `GlobalRef`, its fields and `AddressOf` are as for any global. A global with `Data` gets no debug entry where its frontend named it (`$data.`).
- **LNIR and the specializer** have nothing to do: the types allowed hold nothing counted, and a global with `Data` has no type parameters.

### 5.5 How the C# frontend makes it

A platform library's `Intrinsics` declares `ConstantData`, whose argument is a constant string, the table's 16-bit units, which is never made a string:

```csharp
public static unsafe extern byte* ConstantData(string units);
```

`Intrinsics.ConstantData("\u0000…")` is lowered to a read-only global of type `u16[n]`, its bytes the units' little-endian, named `$data.<the first 16 hex digits of the SHA-256 of its element type and bytes>` (`Global.DataName`: the type as the listing writes it, a zero byte, the bytes; each named once in a module), and the call's value to its address as `byte*` (`Convert(AddressOf(GlobalRef))`). An argument that is not a constant is NC0001. The core's `NativeCore.Intrinsics` declares it too (part 1), so that the ports' tables become data while still in the core, and the core's other literal tables may follow (section 15).

A table keeps its literal's text, so a port still reads as its C does: `static UInt64Table _T => new UInt64Table(Intrinsics.ConstantData("\u0000…"));`. The table structs (`DoubleTable`, `DoubleRows`, `DoubleCube`, `UInt64Table`, `UInt64Rows`, `FloatTable`, `UInt32Table`, `UInt128Table`, `UInt16Table`, `UInt16Rows`, `UShortShortRows`, and the ports' own `tint_t_table`, `uint128_t_table`, `dint64_t_table` and `qint64_t_table`) take the `byte*` only, their string constructors removed, and still read unaligned and unchecked (`Intrinsics.ReadElement`). Since a read-only global is constant to LLVM, a read at a constant index (`Sgn[s]` of two entries) may fold, which a literal's characters never did. A `byte*` is a pointer type, which C# allows only in an unsafe context (CS0214), so each port's class is `static unsafe class`, as five were already (part 1).

### 5.6 How Native Pascal can use it

The math needs nothing of Pascal here: Pascal reads the library's tables through the library's code. The form fits Pascal's own constants, as a task of the Pascal line's own (section 15): a typed constant or an initialized variable of a static array of numbers, Booleans or characters, whose bytes `Lowerer.ConstantBytes` computes already, becomes a global of its array's struct with those bytes as `Data`, in place of `$init`'s copy from a string constant, read-only where it is a typed constant under `{$J-}`, as the Pascal line finds dcc64 37.0 places it.

As built (TO-DO-PAS "Native Pascal: Typed Constants of Numbers as Read-Only Data"): dcc64 37.0 places a typed constant, under `{$J-}` and `{$J+}` alike, among the initialized variables in its image's writable `.data`, in the order declared, and a write through a pointer to one under `{$J-}` changes it as a variable's would; only the compiler refuses an assignment (`E2064`, `E2197` for a `var` argument). So the Pascal frontend's data globals are all writable, none `ReadOnly`: a program sees what dcc64's sees, and pruning, the join and the backend treat them as 5.4 has it. Each is named by its symbol, not by its content, and has an address of its own: the backend makes a data global `unnamed_addr` only where its name is a content name (`Global.DataPrefix`), since LLVM, at `-O2`, marks constant an internal global it finds never written and then merged two Pascal tables of the same bytes, `@A = @B` `True` where dcc64's is `False`. A record of numbers, and an array of such records, stays `$init`'s: `Data` is a buffer or a struct of one, and a struct of several fields with its padding would be a form of its own. A typed constant of a generic body stays `$init`'s too, as its value is each instance's.

### 5.7 Forms not chosen

- **An expression of constant bytes** (a pointer to an anonymous blob at each use): its bytes repeat in the HNIR of each function that uses it, merged only by LLVM, and Pascal's typed constants, which are named and addressable, could not be one.
- **String literals, as now:** a counted type the library is to be free of, with a header and a terminator of no use, read through a string by a Pascal program.
- **Typed constants (`Initial`) of a struct or array value:** `Const` would become an aggregate, which every pass that reads constants would have to learn; the bytes are what the backend needs, and both frontends have them.

## 6. The library's source from the core's ports

The ports' text changes only where the core leaves them:

- **Each file:** `namespace NativeCore` becomes `namespace CoreMath`; the class and its `cr_` function become `public`; the copyright and MIT notice at its head stay as they are.
- **Tables:** as 5.5, by a script over the 293 tables, the ports' own table structs' among them. The script must keep each `\u` escape as text: the agent's file tools may turn one into its character (the root `implementation.md`, section 6), and lone surrogates are among the units. A check that each table's units are unchanged compares the literals before and after.
- **`__builtin_nan()`** and `__builtin_nanf()` lose their unused `string` parameter, and the three calls their `("")`.
- **`Intrinsics.cs`:** the platform operations the library uses, as `extern` methods of `CoreMath.Intrinsics`: `BitsOf`, `DoubleOf`, `SingleOf`, `SquareRoot`, `FusedMultiplyAdd`, `ProcessorFeatures` with `FmaFeature`, `MultiplyHigh`, `LeadingZeroCount`, `ReadElement<T>` and `ConstantData`, each documented as the core's is.
- **`Fused.cs`:** `MathFused.cs`'s `Fused.Fma` (both sizes), `Software` (both sizes, `NoInline` kept), `Sum`, `Normalize`, `ShiftRightSticky`, `ShiftRight`, `Bit`, `Below`, `Clz128` and `Clz64`, moved, `BigMul` replaced by `Intrinsics.MultiplyHigh` and the low product. `Fused.Estimate` stays in the core: it is .NET's multiply-add estimate, not CORE-MATH's.
- **`UInt128.cs`:** `CoreMath.UInt128`, a struct of two `ulong`s with the conversions and operators the ports use (from and to `ulong`, `+`, `-`, `*`, `<<`, `>>`, `&`, `|`, `^`, the comparisons), restated from the core's `UInt128` (`Int128Operators.cs`, `Int128Math.cs`), the product by `MultiplyHigh` as there. Its name is the core's, so the ports' text does not change: in a port, `CoreMath.UInt128` hides the `System.UInt128` that `using System;` would bring, since a namespace's own types are found before its using directives' (C#'s name lookup). The build finds a missing operator as a C# error.
- **`CoreMathSupport.cs`:** the builtins without the core: `__builtin_fma` calls `Fused.Fma`; `__builtin_roundeven`, `roundeven_finite`, `__builtin_round`, `__builtin_floor`, `__builtin_ceil` and `__builtin_trunc` (and their float twins) are `MathRounding.cs`'s bit algorithms for `Round`, `Truncate`, `Floor` and `Ceiling`, restated with no exception (round away from zero is the truncation of the value plus `0x1.fffffffffffffp-2` signed, as `MathRounding.cs` computes it); the clz builtins call `Fused.Clz64`. The core keeps its `MathRounding.cs`: its members are .NET's API, with digits, modes and exceptions, and forwarding the core's everyday `Math.Floor` to C's builtins would gain nothing; both are checked bit for bit (the ports by `tools\CoreMathCheck`, the core's by NativeExecution against the CLR).

## 7. The core on the library

- **The members.** `MathTranscendental.cs` calls the library: `StaticMathMembers.Sin(double a) => CoreMath.CoreMathSin.cr_sin(a)`, qualified, with no `using CoreMath;`, so no name of the library's meets one of the core's in a core file. `MathFused.cs` keeps `Fused.Estimate`, and its `FusedMultiplyAdd` members (`Math`'s, `MathF`'s, `double`'s, `float`'s) call `CoreMath.Fused.Fma`. `GenericMathTranscendental.cs` is unchanged: its members forward to `Math`'s and `MathF`'s, and the formulas .NET applies (`ExpM1` as `Exp(x) - 1`, `SinPi`, `Hypot`) stay the core's, since they are .NET's, not CORE-MATH's.
- **The core's build** (`NativeCoreLibrary.Made`) takes the library first (8.1), binds its C# view among the core's declarations, as `--declare` binds another module's sources, and its lowering names the library's functions by their HNIR names, as a client of any C# library does. The core's manifest records `CoreMath` by its declarations' hash, a dependency the core uses privately (`nlib-v1-draft.md`, section 8, rule 2): a library built against the core records the core alone. Wherever else the core's whole source is compiled with its bodies, the library's view goes with it (`tools\FrontendGapReport`, `Program.cs`, where it compiles `CSharpFrontend.CoreSources` with a program).
- **The core's cache key** (`NativeCoreLibrary.Wanted.Key`) gains the library's declarations' hash: the core is lowered again where the library's declarations change, never for a change of its code alone, which every build then joins (8.4).
- **Every build that joins the core joins the library** (`FrontendResult.Join`): its part before the core's, since it names nothing of the core and has no initializers. The core's DLL (`--emit-core-dll`, the default core DLL of `--shared-core`) holds the library's code as it holds the core's.
- **A user's program does not see the library.** The core's view in a program's compilation has no bodies, so it names nothing of the library, and no program's compilation binds the library's view. A build that names `CoreMath.nlib` itself (`-r`) gets it as an ordinary C# library, which must then be the one of the hash the core records (NC0003 otherwise, as for any dependency of another hash).

## 8. Finding, making and shipping `CoreMath.nlib`

### 8.1 `ncs`

`ncs` finds or makes the library as it does the core, each build taking the first of (`CoreMathLibrary`, beside `NativeCoreLibrary`):

1. where the build names a core (`--core`, `--shared-core`'s), the library of the hash that core records: beside that core's file, beside the compiler, or in the cache folder; refused otherwise (NC0003, naming the library, its hash and `ncs --emit-core`);
2. `CoreMath.nlib` beside the compiler, as a layout has it, made by this compiler (its pseudo-dependencies);
3. `CoreMath-<key>.nlib` in the core's cache folder (`NativeCoreFolders.Cache`), the key the SHA-256 of the compiler, the references and the library's source, as the core's is;
4. the library made from its source, `runtime\CoreMath`, which the platform names (`NativeCoreFolders.MathSource`): the folder `CoreMath` beside the core's source folder (`NativeCoreFolders.Source`, `NATIVE_COMPILER_CORE`'s or the nearest `runtime\NativeCore`), and written to the cache folder.

Where none is, the build is refused: NC0003, "the correctly rounded math library is not here: neither CoreMath.nlib beside the compiler nor its source (runtime\CoreMath beside the core's source) was found". The cache keeps the latest few of the library's files by their own count, so that they never push the core's 16 out (`NativeCoreLibrary.Kept`, which deletes every `.nlib` past the newest 16 today, takes the core's files alone). `ncs --emit-core <file>` writes `CoreMath.nlib` beside the core's file, so a layout gets both. `--show-nlib` lists it as any library.

### 8.2 `npas`

`npas` cannot make the library; it finds it as a file already built, as it finds the core (the driver draft's question 7; the across draft's section 8.4), through `npas`'s library folders (`PascalTool.LibraryFolders`: the folder beside `npas`, the run-time library's, the core's cache folder) after `--library-path`'s and `NATIVE_COMPILER_LIBRARIES`', taking the first of:

1. the library of the hash recorded by what the build joins: the core's manifest, or a run-time library unit's `.nlib` built against the library (section 10, item 4);
2. `CoreMath.nlib` beside `npas`, as a layout has it;
3. the newest `CoreMath` in the core's cache folder, as `PascalCompilation.CoreInCache` takes the newest core (TO-DO-PAS "npas: The Core Looked For in the Core's Cache Too"): with nothing recording a hash, it is the one the latest C# build beside the source made.

A build that needs the library and has none is refused in the Pascal line's words, as F2613 refuses a C# library's dependency not found, naming `CoreMath.nlib`, where it was looked for, and `ncs --emit-core`. A build that needs no transcendental function needs no library (section 10).

### 8.3 The layout and the package

- `tests\SelfHost\layout.sh` runs `ncs --emit-core` before `npas --build-rtl`, so that `bin\CoreMath.nlib` is there when the run-time library's units are built against it, and lays out `bin\NativeCore.nlib` and `bin\CoreMath.nlib` beside both compilers. The MSI takes the folder whole (`Package.wxs`), so it needs no change.
- `clean-machine\check.cmd` sets `NATIVE_COMPILER_CORE` to an empty folder, so the library's source beside it is not found either, and both compilers take the layout's `bin\CoreMath.nlib`. Its programs gain a C# and a Pascal program of the transcendental functions (section 11.4).
- In the repository, the native `ncs` of `tests\SelfHost` finds the library's source beside the core's, as it finds the core's, and the native `npas` of `tests\PascalNative` finds the library in the core's cache folder, as it finds the core: neither needs a file laid beside it.

### 8.4 Identity and invalidation

By `nlib-v1-draft.md`'s section 8: the core and a run-time library unit that calls the library record its declarations' hash. A CORE-MATH fix that changes the library's code alone makes nothing stale: every build of either language joins the new code, so C# and Pascal programs get the fix together, which is what one copy is for. A change of the library's declarations (a function added) makes the core and those units stale: the core is lowered again by the key (section 7), and the run-time library's `.nlib`s are built again (`npas --build-rtl`; `RuntimeNlib`'s check). Where several files of the recorded hash are found (the cache keeps several), the newest is taken.

## 9. Joined as HNIR: inlining and processor versions

The executable's build joins the library's code into the program's module before pruning, specialization, the lifetime lowering and LLVM (`nlib-v1-draft.md`, section 6), so a call of the library is a call within one module:

- **Inlining** is as today: LLVM inlines across what was the boundary as within any module (`Math.Sin`, a forwarder, into its callers; a table's indexer into the port). The one boundary it stops at is the backend's partitions of a module above `Driver.PartitionedFunctions` functions (the root `implementation.md`, "A small function is most often not inlined in a large module"), as it does for the core's code today.
- **Processor versions survive.** `Function.ProcessorVersions` (the `cr_` functions' `[MethodImpl(MethodImplOptions.AggressiveOptimization)]`) and `Function.NoInline` (`Fused.Software`) are HNIR flags of the library's functions, carried by the `.nlib`'s code (HNIR format 15 on) and copied by the join. The backend's `DeclareProcessorVersions` sees the joined module whole, so each `cr_` function gets its FMA version, `Fused.Fma` its own, with each FMA one instruction inline, in a Pascal program as in a C# one. It skips a function of another image, which the library's never is: in a program it is the program's own, and in the core's DLL the DLL's.
- **A Pascal function calling the library** calls `cr_sin` directly (section 10); `cr_sin` tests the processor's features once as it starts, as from C#. Pascal's copy has no processor versions (`tools\CoreMathPascal` skips the attribute), so a Pascal program's transcendental functions gain them with the library.

## 10. Pascal on the library

The Pascal line's part, agreed with it as the across draft's section 4 has its slices agreed. Its items:

1. **The link.** `PascalCompilation.LinkCoreMath` takes the library (8.2) instead of loading the unit `System.CoreMath`, still when the lowering first reaches a transcendental function, so a program that uses none needs no library. The library is added to the build as code to join and declarations to read, never as a unit: no Pascal view is made of it (`uses CoreMath` finds nothing), and it brings no core, no root and no initializer, so the program stays in Pascal's object model.
2. **The functions.** `Lowerer.CoreMathFunction(name)` gives the library's function of that name (`cr_sin`) from its declarations: the member of that name and its HNIR name. `CoreMathIntrinsic` (System's `Sin`, `Cos`, `ArcTan`, `Ln`, `Exp`) and `CoreMathExternal` (System.Math's `external '$coremath' name 'cr_tan'`) keep their shape, so `System.pas` and `System.Math.pas` keep their declarations; only comments that name `System.CoreMath` change.
3. **The join.** `Lowerer.LibraryParts` hands the library's code to the join where it now hands the linked unit's, after the units (`new NlibJoinPart("CoreMath", code)`), and where the build joins the core, the one library the core records, once.
4. **The run-time library's `.nlib`s.** A unit whose code calls the library (System.Math, and any that reaches it) records `CoreMath` by its declarations' hash in its manifest, as a unit records a C# library it was built against; `npas --build-rtl` writes no `System.CoreMath.nlib`; a unit's `.nlib` is stale where the recorded hash is not the library's (`RuntimeNlib`).
5. **The copy goes.** `System.CoreMath.pas` is deleted, with `tools\CoreMathPascal` (section 11.1), and what names them: `Lowerer.CoreMath.cs`'s and `Lowerer.StaticArrays.cs`' comments, `PascalCompilation.CoreMathUnitName`, `implementation-pas.md`, the Pascal frontend's `implementation.md`, the root `implementation.md`'s table row, and `THIRD-PARTY-NOTICES.md`'s sentence on the Pascal translation.
6. **The manuals.** The NPAS User Manual lists `CoreMath.nlib` beside `npas` among what a build needs, with its refusal; the Native Pascal Language Reference says that System's and System.Math's transcendental functions are CORE-MATH's correctly rounded functions, the same code as Native C#'s `Math`.

The part waits for part 2 in `main`. One thing cannot wait: from part 2 on, the core's code calls the library, so a Pascal build that joins the core (`uses NativeCore.System`) must join the library the core records, or its module names functions nobody defines. Part 2 therefore carries that much of item 3 as the platform part's adapter (the driver draft's section 4: "The platform part keeps the old path working until then, so there is no flag day"): where `npas` takes the core (`PascalCompilation.TakeCoreBeside`, or a C# library's dependency on the core), it takes the library of the hash the core records from `npas`'s folders and hands its code to the join before the core's; the core's own dependencies stay ones that name no library (`InitializedAfter`). It is agreed with the Pascal line before part 2 lands.

**The Pascal checks need a library built by `ncs`.** `tests\PascalExecution` takes the library from the core's cache folder, which a C# build fills, as it takes the core today (`NativeCoreFolders.Cache()`); main's checks build C# before the Pascal suites. A fresh worktree whose `runtime\NativeCore.cache` is empty needs one C# build first (or `NATIVE_COMPILER_CORE_CACHE` naming the main checkout's cache). The other way, PascalExecution making the library itself through the C# frontend (a reference to `NativeCSharp.Frontend`, as `tests\PascalNative` has), is the Pascal line's to choose instead; this design assumes the first.

## 11. Tools, checks and notices

### 11.1 `tools\CoreMathPascal`

Frozen by part 1 and deleted by the Pascal part. Part 1 changes the ports' tables, which its translator does not know, and no check runs it (`gen.py --check` and `check.py` are manual); between part 1 and the Pascal part, `System.CoreMath.pas` stays as committed, the same bits, which PascalExecution's `Transcendental` and the Pascal hash program of 11.2 check, and CORE-MATH's pin does not move. Its `README.md` says so from part 1.

### 11.2 `tools\CoreMathCheck`

- **On the CLR:** its project compiles the library's files (`runtime\CoreMath\*.cs` but `Intrinsics.cs`) in place of the core's `CoreMath` folder, with the core's `MathFused.cs`, `MathRounding.cs`, `MathTranscendental.cs` and `GenericMathTranscendental.cs` for its `generic` mode. `Stubs.cs` gives `CoreMath.Intrinsics` as the CLR has the operations (`ConstantData` a pointer to the literal's characters, which the CLR keeps in its frozen heap, as `PointerOfChar`'s stub does now; `MultiplyHigh` by `Math.BigMul`) and keeps the core's stubs that `generic` needs. Every function is compared bit for bit with CORE-MATH's C, with the software FMA and with `--fma`, as its `README.md` says; `hash64` computes from the library's classes.
- **Natively:** `native\f32hash.cs` and `native\f64hash.cs` are unchanged C# programs, whose output must equal `hash32`'s and `hash64`'s with the processor's FMA and with `DOTNET_EnableAVX2=0`.
- **Pascal, natively** (the Pascal part): a Pascal program, `native\pashash.dpr`, built by `npas` at `-O2`, hashes System's and System.Math's transcendental functions, double and single, over `f64hash.cs`'s and `f32hash.cs`'s inputs, and prints the same lines for the functions Pascal has, which must equal `hash64`'s and `hash32`'s. It replaces `check.py`, and shows that Pascal's calls land on the library with its argument types (a `Single` passed as a `Single`).

### 11.3 `tools\MathSpeed`

Unchanged as a tool. Each platform part runs it twice in one session, `--ncs` of `main`'s compiler and of the part's, and its done criteria compare the two runs: the geometric mean of the ratios not more than 5% worse, and no function worse by more than the run-to-run noise its `README.md` and the core's `README.md` ("Math's speed": up to a third under load). Part 2's runs go into the core's `README.md` table as a column. A Pascal side of the benchmark is not needed: Pascal's calls are the library's code (section 15).

### 11.4 The suites and the clean-machine check

- **NativeExecution:** `math-transcendental` and `math-correctly-rounded` pass unchanged; listings that join the core list the library's functions as a part's, which `ListingOrder.cs` compares up to order.
- **IRVerifier and Modules:** the new form's rules and round trip (part 1); the library's manifest has no module dependency, and its code names no class, root, failure class, initializer, string or counted type (part 2, `tests\FrontendContract`, which builds C#).
- **PascalExecution:** `Transcendental` passes unchanged through every part; the Pascal part adds that a program's listing calls the library's `cr_sin` and has no `System.CoreMath`, that a program with no transcendental function builds with no library to be found, and that one with `Sin` and no library is refused naming it.
- **SelfHost:** Stage 1 and `--stage2` for each platform part (each changes `src`: the testing policy); the native `ncs` makes the library from its source in its first build, as it makes the core, which runs the library's lowering natively.
- **PascalNative** for each part (the platform's source is in `npas`, and the Pascal part's adapter in part 2).
- **The clean-machine check** (part 2): `programs\math.cs` and `programs\pascal\MathBits.dpr` (not `math.dpr`: a program may not take the name of the unit `Math` it uses) print the bits of `Sin`, `Cos`, `Tan`, `Exp`, `Log`, `Pow` and `Atan2` (and the `MathF` and `Single` forms) at arguments where UCRT is correctly rounded (`tools\CoreMathCheck`'s `show`), so the CLR's run and Stage 0's `npas` give the expected output.

### 11.5 Notices

CORE-MATH is MIT. Each port keeps its source file's copyright and notice at its head, in `runtime\CoreMath` (the license asks for it in copies and substantial portions). `THIRD-PARTY-NOTICES.md`'s CORE-MATH section names the library's source, `runtime\CoreMath`, and `CoreMath.nlib` in the layout (part 2), and loses its sentence on the Pascal translation (the Pascal part); the layout ships that file already. No license file, license metadata or notice is added to the library or its `.nlib` (`AGENTS.md`, "Licensing"; the root `implementation.md`, section 1): the format's `notices` section stays unwritten, as for every library today. What a compiled program that calls these functions carries of CORE-MATH's code is what it carries today, through the core or Pascal's copy.

## 12. Versions

- **HNIR's binary format:** 36 to 37 with part 1 (`Global.Data`, `Global.ReadOnly`; `HnirBinary.FormatVersion`), or 37 to 38 where the given results' 37 (`strings-and-lifetime-v1-draft.md`, section 9) lands in `main` first, the next free number when part 1 lands; every `.nlib` is built again, as for any HNIR change: the core's cache by its key (the compiler's content changed), the run-time library's `.nlib`s by `npas --build-rtl`, the tests' own libraries by the tests.
- **The `.nlib` container:** 6.0, unchanged. The manifest and the sections are as they were; the manifest's HNIR version refuses older code.
- **The object ABI:** 8, unchanged. No descriptor, layout or calling convention changes; a data global is private to its image.
- **The frontend contract:** 1.0, unchanged (`frontend-contract-v1-draft.md`, section 3.1); the platform's features gain `globals.data`, which the C# frontend requires from part 1.
- **The verifier:** NCP0045 (NCP0044 is the given results').
- **Part 2 and the Pascal part** change no format. The core's declarations' hash changes with part 2 (its view's `Fused` loses members, and its manifest gains a dependency), so C# libraries built against the core are built again, as after any change of the core.

## 13. The goals and earlier decisions

- **The goals** (`Documents\DevTools-Project-Goals.md`) say the native core is .NET's types, among them "correctly rounded math ported from CORE-MATH", and that Pascal's run-time library is written in Native Pascal. Both stay true: the core's `Math` is CORE-MATH's correctly rounded math, its port in a library the core is built on; `System` and `System.Math` stay Pascal, and the library is neither run-time library's but the platform's, below both. The goals' `.nlib` files as "the shared library format" and their "Libraries … built once, used anywhere" are what the user's answer asks for.
- **The root `implementation.md`, section 4, "Two run-time libraries above one kernel, by design"** (the user's answer (a), 2026-11-16) has data and ported algorithms that both languages need generated from one source, the CORE-MATH ports its example, and the two run-time libraries converging "only where … decided case by case". The user's answer of 2026-11-29 decides that case for CORE-MATH: part 2 adds that the CORE-MATH functions are one platform library below both run-time libraries, and the Pascal part takes the CORE-MATH ports out of the bullet's example. The Unicode tables stay generated per language.
- **`nlib-v1-draft.md`, section 11** ("The native cores as the first `.nlib`s") gains a bullet for the library with part 2, pointing here.

## 14. Parts

Each part lands with its checks in `main` as a task of its own, in this order.

### Part 1: read-only data in HNIR, and the ports' tables as data

What it changes:

- **HNIR** (`src\core\NativeCompiler.HNIR`): `Global.Data` and `Global.ReadOnly` (`Model.cs`); `Capabilities.GlobalData`, `globals.data`, in `Verifier.PlatformCapabilities`; NCP0045 (`Verifier.cs`); the listing (`HnirText.cs`); `HnirBinary.FormatVersion` 37 (38 where the given results' 37 lands first, section 12), `HnirBinary.Generated.cs` by `tools\HnirBinary`; pruning of unnamed data globals (`Pruning.cs`).
- **The backend** (`src\core\NativeCompiler.LLVM`): the global's initializer, constancy, linkage and alignment (5.4).
- **The C# frontend:** `ConstantData` lowered for `NativeCore.Intrinsics` (5.5); the descriptor requires `globals.data`.
- **The core:** `NativeCore.Intrinsics.ConstantData`; the table structs from `byte*` only; the 293 tables on `ConstantData` (section 6's script, the literals compared before and after).
- **Tools:** `tools\CoreMathCheck\Stubs.cs` gains `ConstantData`; `tools\CoreMathPascal` was frozen in Part 1 and deleted in `a6f41e022` once Native Pascal moved onto `runtime\CoreMath` (11.1).
- **Documents:** HNIR's `implementation.md` (the form, NCP0045, the format's list), the Modules `implementation.md`'s version list, `frontend-contract-v1-draft.md`'s section 3.2, the C# frontend's `implementation.md` (the intrinsic), the core's `CoreMath\README.md` (tables as data) and `runtime\NativeCore\README.md` ("Math's speed", "Tables").

Done when:

- IRVerifier refuses each of NCP0045's cases and accepts a read-only `u16[n]` and a struct of one buffer, and a module with data globals goes through HNIR's bytes and back unchanged.
- A hand-made module, built as `tests\Exceptions` builds its modules and in the suite that suits it, reads a read-only table and a writable one at `-O0`, `-O2` and `-O2` in parts and returns their values; the read-only global's symbol is in `.rdata` of the kept object; and a program that reaches no table has none of its bytes at `-O0`.
- `f32hash` and `f64hash` built by `ncs` print what `hash32` and `hash64` print, with the processor's FMA and with `DOTNET_EnableAVX2=0`; NativeExecution passes.
- MathSpeed as 11.3.
- Main's checks pass, with SelfHost Stage 1 and `--stage2`, and PascalNative.

Notes, as built:

- **Format and code.** HNIR format 37 and NCP0045 (section 12). The backend's data globals are `internal`, not `private` (5.4). The ports' classes became `unsafe` (5.5).
- **What a program carries.** Every C# program reaches `cr_sin`, `cr_cos`, `cr_tan` and `cr_pow` through the core's calendars and formatting, so even a hello world keeps their tables at `-O0` (52 data globals in a program of `Math.Sin`): pruning drops the others, and the done criterion "reaches no table" is shown by `tests\Exceptions`' hand-made module, whose unused data global's bytes are not in its executable. A hello world is 2,238,976 bytes at `-O0` (2,240,512 before) and 480,256 at `-O2` (the same); a program of `Math.Sin` 2,248,192 at `-O0` (2,249,728) and 601,088 at `-O2` (602,624).
- **Speed.** As the core's `README.md`, "Math's speed", records: the ratios' geometric mean 2.3% higher, the least native times' 1.2%, no function slower beyond its run-to-run spread; the math's instructions are unchanged but for the tables' displacements.

### Part 2: the CoreMath library, and the core on it

What it changes:

- **The library:** `runtime\CoreMath` as sections 4 and 6 have it: the ports moved with their history, `Intrinsics.cs`, `UInt128.cs`, `Fused.cs`, `CoreMathSupport.cs` without the core, its `README.md` (a library of its own, what it may hold, how it is built and found).
- **The platform:** `NativeCoreFolders.MathSource()` and the library's file name (`src\core\NativeCompiler.Platform\NativeCoreFolders.cs`).
- **The C# frontend:** the library's build (4.3) and its checks of 4.2; `CoreMathLibrary`, found or made (8.1); the core built against it, recording it, its key gaining its declarations' hash (section 7); the library's part joined wherever the core's is, the core's DLL included; `--emit-core` writing it beside; NC0003's texts.
- **The core:** `MathTranscendental.cs` and `MathFused.cs` as section 7 has them; the `CoreMath` folder gone from `runtime\NativeCore`.
- **The Pascal adapter** (section 10, the paragraph after its items): `npas` joins the library the core records, agreed with the Pascal line first.
- **Tools:** `tools\CoreMathCheck` on the library (11.2); `tools\FrontendGapReport`'s compilation of the core's source with the library's view (section 7); `tests\SelfHost\layout.sh`, `clean-machine\check.cmd` and its programs (8.3, 11.4).
- **Documents:** the root `implementation.md` (section 2's table: `runtime\CoreMath` added, `upstream\core-math`'s and `tools\CoreMathCheck`'s rows naming the library; section 4's bullet, as 13 has it; section 6's trap "The CLR's transcendental functions are not always correctly rounded", naming the library), `nlib-v1-draft.md`'s section 11, the C# frontend's `implementation.md` (the library's build, the core on it), `runtime\NativeCore\README.md`, the NCS User Manual (section 8 and the layout's files: `CoreMath.nlib` beside `ncs`, made like the core, `--emit-core` writing both, NC0003), `THIRD-PARTY-NOTICES.md`'s CORE-MATH section (11.5).

Done when:

- `tools\CoreMathCheck` passes every function on the library, with the software FMA and with `--fma`, as its `README.md` runs it (every float function on all 2^32 inputs; every double function on its worst cases and 20 million random inputs), and its `generic` mode passes.
- `f32hash` and `f64hash` as in part 1; NativeExecution passes.
- `CoreMath.nlib`'s manifest names no module, and its code verifies alone and has none of what 4.2 leaves out (`tests\FrontendContract`); the core's manifest records it by its declarations' hash; a build with the library's source and no `CoreMath.nlib` anywhere makes it, and one with neither is refused with NC0003's text.
- A Pascal program that joins the core (PascalExecution's programs of `NativeCore.System`) builds and runs as before; PascalExecution passes.
- MathSpeed as 11.3, its runs added to the core's `README.md`.
- `layout.sh` and `check.cmd` pass, the math programs among them.
- Main's checks pass, with SelfHost Stage 1 and `--stage2`, and PascalNative.

Notes, as built, where this design left the choice open:

- **The library's compilation** binds the runtime pack's `System.Private.CoreLib.dll` and `System.Runtime.dll` beside the compiler, with no defines (a build's `-d` does not reach it), and `Completed` makes its code without a root (`rooted: false`), so that it names no `System.Object`. Its checks of 4.2 are an allow-list (`CSharpFrontend.MathLibraryProblems`): the kinds of type, function, node and global it may hold, each other one refused with where, and the verifier's errors of the module alone.
- **`UInt128.cs`** has the conversions the ports use and no more: from `ulong` (implicit), from `long` and `int` (explicit, the latter so that `(UInt128)1` is not ambiguous), and to `ulong`, `long`, `uint` and `int` (explicit, direct, so that none goes through `double`); no conversion of a floating type.
- **A switch expression's throw** (`Lowering.Patterns.cs`) is made only where the arms' tests can all fail: `log10f.cs` has a switch whose last arm is `_`, whose throw named the core's exception's lifetime, which the library's compilation has not.
- **The library's source folder** is asked of the platform (`NativeCoreFolders.MathSource(NativeCoreFolders.Source())`), not derived from the frontend's `CoreFolder`, since a partial class's static fields in two files are initialized in no set order.
- **The cache** keeps the 8 latest `CoreMath-<key>.nlib` files apart from the 16 cores (`NativeCoreLibrary.Kept` leaves them out of its count).
- **A core the build names that records no library** (made before part 2) joins none, and its programs call the core's own code, as before.
- **`-r CoreMath.nlib`** is taken only where its declarations' hash is the one the core records, and then its part is the library's in place of the found one.
- **`npas`'s adapter** (section 10's paragraph after its items) looks in the libraries given (`-l`, `--reference`), then in `npas`'s library folders (`--library-path`, `NATIVE_COMPILER_LIBRARIES`, beside `npas`, the run-time library's, the core's cache folder), the core's file's folder, and the core's cache folder, the first folder's file of the recorded hash, the newest there; with none, F2613 before lowering, naming `CoreMath.nlib`, the folders searched and `ncs --emit-core`. The name constants are restated in the Pascal frontend (`DeclaredLibrary.MathName`, `MathFile`), which references no platform project for them.
- **`tools\CoreMathPascal`** is left as frozen by part 1: its check project still names the core's old folder, and no check runs it (11.1).

### The Pascal part: System and System.Math on the library

What it changes: section 10's items 1 to 6, on the Pascal line, with `tools\CoreMathCheck\native\pashash.dpr` (11.2).

Done when:

- PascalExecution's `Transcendental` passes; a program's listing calls the library's `cr_sin` and has no `System.CoreMath`; a program with no transcendental function builds with no library to be found (`NATIVE_COMPILER_CORE_CACHE=off`, none beside `npas`); one with `Sin` and no library is refused naming `CoreMath.nlib`.
- `npas --build-rtl` writes the run-time library without `System.CoreMath.nlib`, System.Math's `.nlib` records the library, and a program built against those `.nlib`s finds it by that hash.
- `pashash.dpr` built by `npas` prints what `hash64` and `hash32` print for its functions.
- PascalNative, `layout.sh` and `check.cmd` pass (its Pascal math program with the library), and main's checks pass.
- TO-DO-PAS "Native Pascal: System.Math's Results in Their Last Bit, Correctly Rounded or dcc64's" can close.

Notes, as built, where this design left the choice open:

- **One place finds the library** (`NativePascal.Frontend\MathLibrary.cs`): the libraries given, then the folders of 8.2, the newest `CoreMath*.nlib` of a folder first, with or without a hash to match. The library the core or a unit's `.nlib` records is found before lowering (`PascalFrontend.RecordMath`, part 2's adapter widened to the units' `.nlib`s); the lowering's calls take it, else the first found (`PascalCompilation.LinkCoreMath`). Where none is found, the first call is F2613 at that call, once for the build, naming `CoreMath.nlib` and the folders: `Unit 'CoreMath' not found. Sin, Cos, ArcTan, Ln, Exp and System.Math's transcendental functions call the correctly rounded math library CoreMath.nlib, which is not in '…': name it with -l or --reference, …, or write it beside the core with ncs --emit-core`.
- **The join** takes the library's code whole, as the joined units' (the join is before pruning, and the joined module verified), its part just before the core's where the build joins the core, else after the units (`Lowerer.LibraryParts`).
- **A unit's `.nlib` is stale** where the library it records is not the one the build would find first (`RuntimeNlib`, by `PascalCompilation.DefaultMath`), or where none is found; its source is compiled instead, which lowers only what the program reaches, so a program of `System.Math` that calls none of its transcendental functions builds with no library.
- **`npas --build-rtl` with no library** (section 10's last paragraph did not cover it): the solution's build runs `--build-rtl` (`NativePascal.Compiler.csproj`) before any C# build has filled the core's cache, so in a fresh checkout there is none. `--build-rtl` then leaves the units whose builds fail only for want of the library, `System.Math` alone, to their sources, and says so in a line, with exit code 0 (`Program.BuildRuntimeLibrary`): `npas: System.Math left to its source: its code calls the correctly rounded math library CoreMath.nlib, which is not in '…'; …`. Builds compile `System.Math` from its source until `--build-rtl` runs again with the library there (the next solution build, which writes the `.nlib`s again where npas changed, or by hand).
- **The results.** Every result is the bits it was but one: the translation gave a `Single`'s NaN of an argument outside the domain of `ArcCos`, `ArcSin` and `ArcTanh` (2, -2 and the infinities) and of `Log2` (a negative number, -Inf) as $7FC00000, a positive NaN; the library gives $FFC00000, as C#'s `MathF` does and as dcc64 37.0's program does (a probe of the four functions over twelve inputs). `pashash` printed the same before and after for the other 31 lines, its 35 lines now equal to `hash64`'s and to those of `f32hash` built by `ncs`, which part 2 found equal to `hash32`'s; PascalExecution's eight programs of the transcendental functions write the same at `-O0` and `-O2`. Where a `Single` argument is a NaN, npas's result is that NaN, quieted, and dcc64's program's $FFC00000; `ArcTanh(-0.0)` is -0.0 in npas's, 0 in dcc64's: both as they were before this part.
- **What a program carries.** Hello is unchanged, 53,248 bytes at `-O0` and 40,960 at `-O2`. A program of `Sin`, `Exp`, `Ln`, `Power` and `ArcTan2` is 495,104 bytes at `-O0` (549,888 with the translation) and 325,632 at `-O2` (368,640), its build 1.3 s at `-O0` (1.4 to 2.1) and 2.3 s at `-O2` (3.0 to 4.3); `pashash` builds in 3.3 s at `-O2` (11.9) and runs in 0.9 s (3.9), the library's FMA versions (section 9). `npas --build-rtl` writes 67 units in about 22 s, 68 in 22 s before.

## 15. Not in the parts

Each could be a task of its own; none is needed for the user's requirement.

- **Native Pascal: typed constants of numbers as read-only data** (section 5.6), the Pascal line's, once part 1 is in `main`: the start-up copies of every typed constant array go, the run-time library's among them.
- **The core's other literal tables as data** (the cultures', calendars', Unicode's), by `NativeCore.Intrinsics.ConstantData`, where measurement shows a gain.
- **C#'s own constant data:** `"…"u8` and `static ReadOnlySpan<T> X => new T[] { … }` of constants lowered to read-only data, as .NET makes them, in place of arrays filled by code.
- **A Pascal side of `tools\MathSpeed`:** it would measure the same code through Pascal's calls.
- **The library's `notices` section:** writing third-party notices into `.nlib` files is a decision for every library at once (11.5).

## 16. Questions

None for the user. The decisions above change nothing a program of either language sees but its speed: the functions' results are the bits they are today (the Pascal translation agrees with the ports bit for bit wherever it was checked, and from the Pascal part on it is the ports), a Pascal program's functions gain the FMA versions (section 9), and the library is shown to no program. Two choices are recorded as assumptions for others to confirm rather than as questions:

- The library's name, `CoreMath` (`CoreMath.nlib`, `runtime\CoreMath`, namespace `CoreMath`), after CORE-MATH and the names the work already uses (`CoreMathCheck`, `$coremath`); it is a file of the package, renamed before part 2 lands if the user wants another.
- The Pascal checks take the library from the core's cache folder, which a C# build fills (section 10's last paragraph), unless the Pascal line chooses to make it in PascalExecution.
