# Free Pascal Compatibility — Feasibility Study

**Status:** Draft v1, 2026-11-30, for TO-DO-PAS "Free Pascal Compatibility" (the user's request: "Evaluate the feasibility of making npas compatible with Free Pascal. Perhaps with a compiler switch."). An evaluation: nothing is built, and no code changed for it. The decisions that are the user's are section 12's questions.  
**Sources:** what npas does today is from npas built from 066ea720c (`claude/pas-stack-ea`'s tip) and from probes of small programs of our own, run on 2026-11-30, and dcc64 37.0's from the same probes. What Free Pascal (FPC) does is from the author's knowledge of FPC 3.2 (3.2.2, of 2021, is the release meant here, the last one the author knows; the user may know a later one), not from a compiler: FPC is not installed on this machine (no `fpc.exe` on the path or in the usual folders on 2026-11-30), and nothing was downloaded. Every FPC fact here is to be checked by a probe once FPC can be run as a black box (section 10); "(unsure)" marks the ones the author doubts most. No source or documentation text of FPC was read for this study or copied into it.  
**Examples:** the Pascal shown is Free Pascal's dialects, which npas does not compile. No example is followed by its output, so `tests\PascalExecution`, which builds a document's program only where a `text` block of its output comes right after it, builds none of them; none was compiled by FPC either. Outputs are given in the text.  
**Related:** [the Language Reference](Native-Pascal-Language-Reference.md) (what npas compiles, and how it differs from dcc64), [the Dialect](Native-Pascal-Dialect.md) (section 1: "Not Free Pascal's modes", which this study weighs), `Documents\DevTools-Project-Goals.md` (the goals win over earlier decisions).

---

## Contents

1. [The answer in short](#1-the-answer-in-short)
2. [What "compatible with Free Pascal" can mean](#2-what-compatible-with-free-pascal-can-mean)
3. [Free Pascal's modes](#3-free-pascals-modes)
4. [How far npas is from each mode today](#4-how-far-npas-is-from-each-mode-today)
5. [Directives, modeswitches and the preprocessor](#5-directives-modeswitches-and-the-preprocessor)
6. [The run-time library](#6-the-run-time-library)
7. [What the frontend's structure can take](#7-what-the-frontends-structure-can-take)
8. [What the platform would need](#8-what-the-platform-would-need)
9. [Copyright](#9-copyright)
10. [Testing](#10-testing)
11. [Recommendation: stages, order and cost](#11-recommendation-stages-order-and-cost)
12. [Questions for the user](#12-questions-for-the-user)

---

## 1. The answer in short

1. **Feasible, behind a switch.** npas can take FPC's programs when the command line asks for it (`npas --mode objfpc Prog.pas`, FPC's mode names), and then define FPC's conditional symbols, honour `{$mode}` and `{$modeswitch}` in each unit, and read each unit by its mode's rules. Without the switch npas stays the Delphi 13 compiler it is, and no Delphi program changes meaning.
2. **The language is the smaller part.** FPC's syntax beyond Delphi's is a short list (`generic` and `specialize`, operators declared outside records, macros, `+=` and its kin, nested comments, octal literals, ISO's file buffers), and most rules that differ by mode are a few switches in the binder (how a procedure variable is assigned and compared, how big `Integer` is, what `string` means). The old-style `object` types that FPC's fpc and tp modes rest on are compiled already (the frontend's `implementation.md`, "Old-Style object Types").
3. **The run-time library is the larger part.** FPC's programs use FPC's own units (`crt`, `dos`, `strings`, `fgl`, `getopts`, `custapp`, the FCL's) and FPC-only names in `System` and `SysUtils` (`QWord`, `PtrInt`, `LineEnding`, `WriteStr`), each to be written anew in Native Pascal from its interface, as the Delphi units were.
4. **One decision sets most of the cost: what `string` and `Char` are.** In every FPC mode but delphiunicode, `Char` is one byte and `string` a byte string (`ShortString`, or `AnsiString` under `{$H+}`); npas's are UTF-16. Keeping npas's UTF-16 in every mode reuses the run-time library as it is, with a recorded deviation for programs that count bytes; following FPC needs a byte-string flavour of much of the run-time library (section 6.4).
5. **Recommended:** measure first (FPC installed here as a black box, and a corpus), then the switch and the preprocessor, then FPC's delphiunicode, delphi and objfpc modes, then fpc and tp with Turbo Pascal's units; iso on request; macpas, extendedpascal and Objective-C never. With npas's UTF-16 strings, that is about 20 to 30 tasks of the size the Pascal line's tasks usually are (section 11); FPC's own units are open-ended, a few tasks each; a byte-string run-time library would at least double the whole.
6. **It changes a recorded decision.** The Dialect's section 1 says "Not Free Pascal's modes", following the user's choice of Delphi 13 as the language (TO-DO-PAS "Start the Project"). Whether and when that changes is the user's (question 1).

---

## 2. What "compatible with Free Pascal" can mean

### 2.1 Meanings

1. **Source compatibility** (the meaning this study takes): npas compiles a program written for FPC, in one of its modes and with its directives, and the program does what FPC's build of it does: the same output and the same exit code, as "Native Pascal behaves like Delphi" means it for dcc64 (the goals). Where npas cannot do that, it refuses, as it refuses for Delphi (`NP0001`; the Language Reference, section 2.1).
2. **Run-time library compatibility:** the units a program names (`System`, `SysUtils`, `Classes`, `crt`, `fgl`, the FCL's) have FPC's interfaces, so that `uses fgl, getopts;` compiles and the routines do what FPC's do. Source compatibility needs it for any real program.
3. **Command-line compatibility:** npas also takes FPC's options (`-Mobjfpc`, `-Fu`, `-Fi`, `-Sh`, `-Cr`), so that FPC's build scripts and makefiles run unchanged. Optional (question 3).
4. **Diagnostics:** FPC's messages and their numbers (`Error: Identifier not found "X"`), and FPC's refusals of programs it does not compile. Optional (question 5).
5. **Not meant:** binary compatibility with FPC's compiled units (`.ppu`, `.o`), its object layouts, its VMT and its strings' headers, as Delphi's DCUs and layouts are not (the Language Reference, section 1.1, point 4); compiling FPC's compiler or its run-time library from their sources; Lazarus's LCL and its forms (`.lfm`): npas's programs are console programs (the Language Reference, section 6, point 2) and a GUI is deferred (the goals, "Limits").

### 2.2 Whose programs

- **Teaching and competitive programming.** FPC is the Pascal of many judges and courses: console programs in the fpc or objfpc mode, ASCII text, `Integer`, `LongInt`, `Int64`, arrays, `ReadLn` and `WriteLn`. The cheapest programs to take, and the ones most sensitive to the size of `Integer` and to `WriteLn`'s text of reals.
- **Lazarus's console tools and libraries.** `{$mode objfpc}{$H+}` in every unit (Lazarus writes both), classes, exceptions, `generic` and `specialize`, FPC's units (`fgl`, `custapp`, `fpjson`, `process`).
- **Libraries for both Delphi and FPC.** They start each unit with `{$IFDEF FPC}{$mode delphi}{$ENDIF}` and keep FPC's differences in `{$IFDEF FPC}` branches. npas defines no `FPC`, so it compiles their Delphi branches today: the probe `DualSource` (a `TStringList` sorted, then `{$IFDEF FPC}`) built and printed `a,b` and `Delphi branch`.
- **Old Turbo Pascal programs.** The tp or fpc mode, objects, `crt` and `dos`, sometimes `graph`.

---

## 3. Free Pascal's modes

A mode is a unit's dialect: `{$mode objfpc}` at the top of a unit, or `-Mobjfpc` on FPC's command line for the units that name none. FPC's default, without either, is the fpc mode. Each mode is a set of features (modeswitches) and defaults; `{$modeswitch X}` turns one feature on in another mode (section 5). The mode is a unit's own, so one program may mix units of several modes.

| Mode | What it is | `Integer` | `string` | `Char` | Classes, exceptions, `Result` | Procedure variables |
|---|---|---|---|---|---|---|
| fpc | FPC's default: Turbo Pascal 7 with FPC's extensions (overloading without `overload`, operators declared outside records) | 16 bits | `ShortString` (`{$H-}`) | 1 byte | no; the function's name holds the result | `P := @Proc` |
| objfpc | FPC's Object Pascal, Lazarus's mode | 32 bits | `ShortString`, `AnsiString` under `{$H+}` | 1 byte | yes; `generic` and `specialize`; records with methods only with `{$modeswitch advancedrecords}` | `P := @Proc`; `P <> nil` compares the variable |
| delphi | Delphi's language of about Delphi 7 to 2007, with generics in Delphi's syntax | 32 bits | `AnsiString` (`{$H+}`) | 1 byte | yes | Delphi's: `P := Proc` |
| delphiunicode | delphi with Delphi 2009's strings | 32 bits | `UnicodeString` | 2 bytes | yes | Delphi's |
| tp | Turbo Pascal 7, strictly: no overloading, no default parameters | 16 bits | `ShortString` | 1 byte | no; objects only | Turbo Pascal's: `P := Proc` |
| macpas | Apple's Pascal (MPW, THINK, CodeWarrior): `{$IFC}`, `{$SETC}`, `univ` parameters, `leave` and `cycle`, `Str255` | 16 bits (unsure) | `ShortString` | 1 byte | Apple's `object` (unsure) | (unsure) |
| iso | ISO 7185 standard Pascal: program parameters, file buffer variables (`f^`, `get`, `put`), procedural parameters, conformant arrays, `goto` out of a routine, ISO's `mod` | 16 bits (unsure) | packed arrays of `Char` as strings | 1 byte | no | ISO's procedural parameters |
| extendedpascal | ISO 10206 Extended Pascal: schemata, modules (`module`, `export`, `import`), `otherwise`, `value` initializers; FPC's support is partial (unsure how far) | (unsure) | `string(N)` schemata | 1 byte | no | ISO's |

What FPC 3.2 does not have that Delphi 13 has, as far as the author knows: inline variables (`var X := 1;` among statements), anonymous methods and `reference to` (FPC's development version, 3.3.1, has them as modeswitches, not a release), custom attributes (3.3.1), Delphi 12's multiline strings (3.3.1 has its own, in backquotes), `NameOf`, `is not` and `not in`. FPC has its own management operators for records (`Initialize`, `Finalize`, `Copy`, `AddRef`), where Delphi 10.4's are `Initialize`, `Finalize` and `Assign`. npas accepting Delphi's forms in an FPC mode compiles programs FPC refuses, which harms none of FPC's programs.

---

## 4. How far npas is from each mode today

npas follows dcc64 37.0 (the Language Reference, section 1). The probes of 2026-11-30 (scratch programs, built with npas from 066ea720c; section 4.7 lists them) show where it stands.

### 4.1 What every mode meets

1. **`{$mode}` and `{$modeswitch}` are ignored without a word**, and so are FPC's other directives (`{$GOTO ON}`, `{$MACRO ON}`, `{$PACKRECORDS C}`, `{$CODEPAGE UTF8}`) and any directive npas does not know (`{$FOO}`): npas reads the rest of the unit as Delphi. dcc64 37.0 reports each of them as an error, `E1030 Invalid compiler directive: 'mode'` (probe `UnknownDirective`). So an FPC program that is also valid Delphi compiles today with Delphi's meaning, silently: the probe `FpcInteger` below printed `32768` and `4 8` where FPC's default mode prints `-32768` and `2 256` (expected, not run). This differs from dcc64 whatever is decided about FPC (section 11, stage A).

```pascal
program FpcInteger;
var
  I: Integer;
begin
  I := 32767;
  I := I + 1;                                // fpc mode: Integer is 16 bits, so -32768
  WriteLn(I);
  WriteLn(SizeOf(Integer), ' ', SizeOf(string));  // fpc mode: 2 256
end.
```

2. **FPC's conditional symbols are not defined** (`FPC`, `FPC_FULLVERSION`, `VER3_2`), so sources take their Delphi branches. Right for dual sources today; wrong for a program written for FPC alone, whose `{$IFDEF FPC}` branch holds what it needs.
3. **FPC-only names of `System`** are `E2003`: `QWord`, `DWord`, `PtrInt`, `PtrUInt`, `SizeInt`, `LineEnding`, `DirectorySeparator` (probe `FpcTypes`). So are `WriteStr` and `ReadStr`, FPC's `Write` and `Read` into and from a string (probe `WriteStrProbe`).
4. **`WriteLn` of an enumeration** is `E2054` (probe `EnumWrite`); FPC writes the member's name (`Green`), and `Str` and `Val` take names too.

```pascal
program EnumWrite;
{$mode objfpc}
type
  TColor = (Red, Green, Blue);
var
  S: string;
begin
  WriteLn(Green);              // FPC: Green; npas: E2054
  WriteStr(S, 'x=', 5:3);      // FPC: S is 'x=  5'; npas: E2003
  WriteLn(S);
end.
```

5. **The text of a real** is Delphi's: npas writes `WriteLn(D)` of 3.14 as ` 3.14000000000000E+0000` (probe `RealWrite`, as dcc64's); FPC on x86-64 writes 17 significant digits, ` 3.1400000000000001E+000` (unsure of the exponent's digits).
6. **Unhandled exceptions and run-time errors** are written as Delphi's, with npas's frames after them (the Language Reference, section 17); FPC writes `An unhandled exception occurred at $…` with the exception's class and message, and `Runtime error 201 at $…`, each with addresses, and its exit codes differ in places (217 for an unhandled exception; unsure).
7. **`Random`** gives Delphi 13's numbers (the Language Reference, section 11, point 7); FPC's generator is its own (a Mersenne Twister in 3.2, as far as the author knows), so a program that prints random numbers from a fixed `RandSeed` prints other numbers.
8. **Integer arithmetic.** dcc64 computes `LongInt * LongInt` in 32 bits; FPC on x86-64 widens the operands of an operation smaller than its native size, so that `I64 := A * B` of two `LongInt`s keeps the whole product there (unsure: the first thing to probe). Where it does, every mode's arithmetic differs from Delphi's in the cases that overflow 32 bits.
9. **FPC's units** are `F2613` (probe `TpUnits`: `Unit 'crt' not found.`).
10. **Nested comments.** In the fpc and objfpc modes a `{ }` comment may hold another (`{ a { b } c }` is one comment); npas ends it at the first `}` (probe `NestedComment`: `E2003 Undeclared identifier: 'still'`), as dcc64 does.
11. **`+=`, `-=`, `*=`, `/=`** under `{$COPERATORS ON}` (or FPC's `-Sc`) are `E2029` (probe `COperators`).
12. **Macros** (`{$macro on}`, `{$define LIMIT := 10}`, then `LIMIT` in the code) are `E2003`, and `{$I %FPCTARGETOS%}` (a compile-time string) is `F1026`, a file not found (probe `Macros`).
13. **What works already:** records with methods (probe `AdvancedRecord`, `1`), since npas takes them in every unit as Delphi does; old-style objects with virtual methods, `New(PSquare, Init(3))` and `Dispose(P, Done)` (probe `TpObject`, `9.0`, what FPC prints too); a `case` over strings. Ranges of strings, which FPC takes as labels (probe `CaseRanges`: `'banana'` taken by `'apple'..'grape':`), npas refuses with dcc64's `E2001` and `E2010`, as the Language Reference says (section 13, item 6: "Ranges of strings are not labels"; TO-DO-PAS "Native Pascal: A case Label That Is a Range of Strings Refused, as dcc64"): FPC's modes would take them again.

### 4.2 objfpc

| Construct | FPC's objfpc | npas today | Where it would go |
|---|---|---|---|
| `generic TBox<T> = class … end;` `TIntBox = specialize TBox<Integer>;` | a generic type and its instance, `specialize` also inline (`specialize TBox<Integer>.Create`) | `E2029` at `TBox` (probe `ObjFpcGenerics`) | the parser: two words; the binder: Delphi's generics then |
| `generic function Max<T>(A, B: T): T;` called `specialize Max<Integer>(1, 2)` | a generic routine outside classes | npas has generic routines outside classes as an extension (the Language Reference, section 13, item 2), in Delphi's syntax | the parser |
| An operator on a type parameter in a generic's body (`Result := A + B` of an unconstrained `T`) | resolved at each specialization (unsure in detail) | Delphi's rule: `E2015` where the body is bound | the binder: a generic's body bound again for each instance where it uses what its type parameter does not declare; the frontend lowers each instance as its own already (the Language Reference, section 7, item 1) |
| `operator + (const A, B: TVec) R: TVec;` | an operator declared outside any type, its result named; also `:=`, `explicit`, `**`, `><`, `in`, `enumerator`, on records, classes and built-in types | `E2029` at `+` (probe `GlobalOperator`) | the parser: a declaration; the binder: operators found among the scope's routines as well as the operands' types; the lowering: a routine's call |
| `F := @Five;` then `if F <> nil then` | `@` assigns the routine; `F <> nil` compares the variable; `F()` calls (where `F` alone calls too is unsure) | `@Five` and `F()` compiled; `F <> nil` is `E2015`, since Delphi's rule calls `F` there (probe `ProcVars`) | the binder: the mode's rule for a procedural value in an expression |
| `string` without `{$H+}` | `ShortString` | `UnicodeString`: npas ignores `{$H-}`, as dcc64 (the Language Reference, section 14, point 3) | the binder: `string` by the token's `{$H}` in an FPC mode |
| `Char`, `PChar`, string literals | one byte, `AnsiChar`, `PAnsiChar` | UTF-16 | section 6.4 (question 4) |
| A method's parameter named as a field of its class | refused (FPC's duplicate identifier) | taken, as Delphi takes it | nothing, unless npas is to refuse what FPC refuses (question 5) |
| `{$interfaces corba}` | interfaces that are not counted and descend from no `IUnknown`, a string as their GUID | every interface counted (the frontend's `implementation.md`, "Interfaces") | the binder and the lowering, maybe the platform (section 8) |
| `type helper for Integer` (`{$modeswitch typehelpers}`), several helpers of one type at once (`{$modeswitch multihelpers}`) | FPC's syntax for helpers of built-in types, and every helper in scope applied | `E2003 Undeclared identifier: 'helper'` (probe `TypeHelper`); Delphi's `record helper for Integer` is compiled, the nearest helper alone applied (the Dialect, section 3, item 1) | the parser; the binder's helper lookup by the modeswitch |
| `TVisit = procedure(X: Integer) is nested;` (`{$modeswitch nestedprocvars}`), given `@Add` of a nested routine | a procedural type that holds a nested routine with its frame | `E2029` at `is` (probe `NestedProcVar`); a nested routine's address is refused (the Language Reference, section 12) | the parser; the lowering: a delegate over the routine's frame, as anonymous methods' closures are made |
| `bitpacked record A: 0..7; B: Boolean; end` | fields packed to bits (1 byte here) | `E2029` at `record` (probe `BitPacked`) | the parser; the binder's layout and the lowering: shifts and masks |
| `Counter: LongInt; cvar; public;`, `external name 'x'` without a library, `public name 'x'` | C's variables and link-time symbols | `E2029` at `cvar`'s semicolon (probe `CVar`) | the parser and the binder; the linker for object files (section 8) |

### 4.3 delphi and delphiunicode

1. **delphiunicode** is the nearest to npas as it is: Delphi's syntax and procedure variables, `UnicodeString` and a two-byte `Char`. What it needs is what every mode needs (section 4.1): the switch, FPC's symbols and directives, FPC's names in `System` and `SysUtils`, `WriteStr` and enumerations' names, and FPC's run-time texts if they are to be FPC's (question 9).
2. **delphi** is delphiunicode with byte strings: `string` is `AnsiString` and `Char` one byte (section 6.4).
3. Both take generic routines outside classes in Delphi's syntax, which npas has as an extension; the global operators and `specialize` of objfpc are not part of them.

### 4.4 fpc and tp

1. **`Integer` is 16 bits** (`SmallInt`), as in Turbo Pascal; `MaxInt` is 32767. In FPC this is how its `System` declares `Integer`, and the objfpc and delphi modes use a unit (`objpas`) that declares it again as `LongInt` (as far as the author knows); npas could do the reverse: an implicit unit for the fpc and tp modes that declares `Integer` as `SmallInt` (section 7).
2. **`string` is `ShortString`**, of 255 characters at most, unless `{$H+}`; npas compiles short strings fully already (the Language Reference, section 3.2, item 2).
3. **No `Result`, no classes, no exceptions** in the fpc mode (they are modeswitches of objfpc and delphi); the function's name holds the result, as in Turbo Pascal and as npas compiles it too. npas taking `Result` and classes in an fpc unit compiles programs FPC refuses, harmlessly. Whether reading the function's name inside its own body is the result or a recursive call differs between the modes (unsure which way; a probe).
4. **tp's procedure variables** are Turbo Pascal's: `P := Proc` assigns, as Delphi's. tp has no overloading and no default parameters.
5. **`goto`** needs `{$goto on}` in the fpc and objfpc modes; npas takes `goto` always, harmlessly.
6. **Objects** (`object`, `constructor Init`, `destructor Done`, `virtual`, `New` and `Dispose` with them) are compiled as dcc64 compiles them (probe `TpObject`); FPC's objects may also have properties, `private` and `public` sections and class-like extras (unsure how many), each to be compared by probes.
7. **Turbo Pascal's units** (`crt`, `dos`, `strings`, `objects`) are missing (section 6.2).

### 4.5 iso and extendedpascal

1. **File buffer variables**: `f^` is the file's current element, `get(f)` moves on, `put(f)` writes it; npas reports `E2017 Pointer type required` at `f^` and `E2003` for `get` (probe `IsoFile`, below). The program parameters `program IsoFile(input, output);` were taken.

```pascal
program IsoFile(input, output);
{$mode iso}
var
  f: text;                     { no program parameter: ISO's local file (unsure how FPC 3.2 makes one) }
  c: char;
begin
  rewrite(f);
  writeln(f, 'abc');
  reset(f);
  c := f^;                     { the buffer: 'a' }
  get(f);
  writeln(c, f^)               { ab }
end.
```

2. **Procedural parameters** declared with a heading in the parameter list (`procedure Tabulate(function F(X: Real): Real)`), and **conformant arrays** (`procedure Sum(var A: array[Lo..Hi: Integer] of Real)`), need the parser.
3. **`goto` out of a routine** to a label of an enclosing one is ISO's; npas refuses it (the Language Reference, section 12). It would be lowered as an exception that the label's routine catches.
4. **ISO's `mod`** is never negative and an error for a divisor that is not positive (FPC's `{$modeswitch isomod}`; unsure of FPC's details).
5. **extendedpascal**: schemata, modules and the rest are large and FPC's own support is partial; not recommended (section 11).

### 4.6 macpas and Objective-C

macpas is for programs written for the classic Mac OS and its toolbox; `objcclass`, `objcprotocol` and `objccategory` declare Objective-C classes, which exist only on Apple's systems. Neither has a use on Windows; npas would refuse them with `NP0001`.

### 4.7 The probes

The programs were scratch files, not kept; each is described here enough to write it again. npas from 066ea720c, 2026-11-30.

| Probe | What it holds | npas |
|---|---|---|
| `FpcInteger` | section 4.1, item 1's program, no `{$mode}` | built; `32768`, `4 8` |
| `DualSource` | `{$IFDEF FPC}{$mode delphi}{$H+}{$ENDIF}`, a `TStringList` of `b` and `a` sorted, then `{$IFDEF FPC}` | built; `a,b`, `Delphi branch` |
| `UnknownDirective` | `{$FOO bar}`, `{$H+}`, `{$GOTO ON}`, `{$MACRO ON}`, `{$INLINE ON}`, `{$PACKRECORDS C}`, `{$CODEPAGE UTF8}`, then `WriteLn(1)` | built without a diagnostic; dcc64 37.0: `E1030` for `FOO`, `GOTO`, `MACRO`, `PACKRECORDS` and `CODEPAGE` |
| `FpcTypes` | variables of `QWord`, `DWord`, `PtrInt`, `PtrUInt`, `SizeInt`; `LineEnding`, `DirectorySeparator` | `E2003` for each |
| `EnumWrite`, `WriteStrProbe` | `WriteLn(Green)`; `WriteStr(S, 'x=', 5:3)` | `E2054`; `E2003 'WriteStr'` |
| `RealWrite` | `WriteLn` of a `Double` 3.14 and of `1.5` | built; ` 3.14000000000000E+0000`, ` 1.50000000000000E+0000` |
| `TpUnits` | `uses crt, strings;` | `F2613 Unit 'crt' not found.` |
| `NestedComment` | `{ an outer comment { an inner one } still the outer one }` under `{$mode objfpc}` | `E2003 'still'`, `E2003 'one'`; dcc64 37.0: `E1030` for `mode`, then `E2003 'still'` and `E2066` |
| `COperators` | `{$COPERATORS ON}`, `I += 2` | `E2029 Expression expected but '=' found` |
| `Macros` | `{$macro on}{$define LIMIT := 10}`, a loop to `LIMIT`, `WriteLn({$I %FPCTARGETOS%})` | `E2003 'LIMIT'`, `F1026 File not found: '%FPCTARGETOS%'` |
| `CaseRanges` | a `case` of a string with the labels `'apple'..'grape':` and `'kiwi':`, given `'kiwi'` and `'banana'` | built; `kiwi`, `early` |
| `AdvancedRecord` | `{$modeswitch advancedrecords}`, a record with a method `Bump` | built; `1` |
| `TpObject` | `TShape` and `TSquare = object(TShape)` with virtual `Area`, `New(PSquare, Init(3))`, `Dispose(P, Done)` | built; `9.0` |
| `ObjFpcGenerics` | `generic TBox<T> = class`, `TIntBox = specialize TBox<Integer>` | `E2029 '=' expected but identifier 'TBox' found`, and errors after it |
| `GlobalOperator` | `operator + (const A, B: TVec) R: TVec;` | `E2029 '=' expected but '+' found`, and errors after it |
| `ProcVars` | `F := @Five; WriteLn(F()); if F <> nil then` | `E2015` at `F <> nil` alone |
| `IsoFile` | section 4.5's program | `E2017` at `f^`, `E2003 'get'` |
| `BitPacked`, `CVar`, `NestedProcVar`, `TypeHelper` | the forms in section 4.2's table | `E2029` at `record`, at `cvar`'s semicolon, at `is`; `E2003 'helper'` |

---

## 5. Directives, modeswitches and the preprocessor

1. **`{$mode name}`** (fpc, objfpc, delphi, delphiunicode, tp, macpas, iso, extendedpascal): the unit's mode, before its first declaration. **`{$modeswitch name}`** and `{$modeswitch name-}`: one feature on or off. The ones that matter here: `advancedrecords`, `typehelpers`, `multihelpers`, `nestedprocvars`, `nonlocalgoto`, `unicodestrings` (`string` is `UnicodeString` and `Char` two bytes in that unit), `arrayoperators`, `classicprocvars`, `duplicatelocals`, `result`, `exceptions`, `class`, `out`, `cvar`, `isoio`, `isomod`, `isoprogramparas`, `isounaryminus`; and in FPC's development version `anonymousfunctions`, `functionreferences`, `prefixedattributes`, `multilinestrings`, `implicitfunctionspecialization` (names from memory; the list is to be checked against FPC's).
2. **Predefined symbols:** `FPC`, `VER3`, `VER3_2`, `VER3_2_2`, `FPC_FULLVERSION` (30202, a number `{$IF}` compares), the target's (`WINDOWS`, `WIN64`, `MSWINDOWS`, `CPUX86_64`, `CPUAMD64`, `CPU64`, `ENDIAN_LITTLE`), and the mode's (for example `FPC_OBJFPC`; unsure of the full list). Under the switch npas would define these, and its own `NATIVEPASCAL`, in place of Delphi's `DCC` and `VER370`.
3. **Macros:** `{$macro on}`, then `{$define NAME := tokens}` replaces `NAME` by the tokens wherever it appears, and FPC's own macros (`FPC_VERSION` and its kin). In Aster, a macro's tokens would be spliced into the token stream as an include file's are now (the parser's `implementation.md`, "Preprocessing", "Include files").
4. **Compile-time strings:** `{$I %DATE%}`, `%TIME%`, `%FILE%`, `%LINE%`, `%CURRENTROUTINE%`, `%FPCVERSION%`, `%FPCTARGET%`, `%FPCTARGETOS%`, `%FPCTARGETCPU%`, and `%NAME%` of any environment variable. `%DATE%`, `%TIME%` and the environment make a build depend on when and where it runs, where the platform's builds are reproducible (the goals); npas would give them as FPC does, since the program asks for them, and the platform's reproducibility then holds for programs that do not.
5. **Message directives:** FPC's `{$INFO}`, `{$NOTE}`, `{$HINT}`, `{$WARNING}`, `{$ERROR}`, `{$FATAL}`, `{$STOP}` beside Delphi's `{$MESSAGE}`.
6. **Switches with another meaning or none:** `{$H}` decides `string` in FPC's modes (npas ignores `{$H-}` today, as dcc64); `{$J}` (writable typed constants; FPC's default may be on where Delphi's is off, unsure); `{$GOTO}`, `{$INLINE}`, `{$COPERATORS}`, `{$MACRO}`, `{$SMARTLINK}`, `{$OPTIMIZATION}`, `{$CALLING}`, `{$NOTES}`, `{$CHECKPOINTER}`, `{$IMPLICITEXCEPTIONS}` and `{$ASMMODE}` (taken; inline assembler stays refused, as for Delphi: the Language Reference, section 12); `{$PACKRECORDS n|C|DEFAULT}`, `{$PACKENUM}` and `{$PACKSET}` (records', enumerations' and sets' layouts, `C` the C compiler's); `{$CODEPAGE}` (the source's code page); `{$INTERFACES COM|CORBA}`; `{$L file}` and `{$LINKLIB name}` (object files and libraries to link, section 8); `{$WARN 5024 OFF}` (FPC names its warnings by numbers, where npas reports `E1030` for a number, as dcc64).
7. **Lexical differences by mode:** nested `{ }` comments (fpc and objfpc), `&17` an octal literal (where Delphi's `&` makes an identifier of a reserved word; FPC has both, by what follows), `+=` and its kin under `{$COPERATORS ON}`; macpas's `{$IFC}`, `{$ELSEC}`, `{$ENDC}` and `{$SETC}`.

---

## 6. The run-time library

### 6.1 Units FPC shares with Delphi by name

`SysUtils`, `Classes`, `Math`, `StrUtils`, `DateUtils`, `TypInfo`, `Variants`, `IniFiles`, `Contnrs`, `SyncObjs`, `Generics.Collections` and `Generics.Defaults` (FPC 3.2 has them), `Character`, `Registry`, `Masks`, `ZStream`, `Rtti` (partial in FPC 3.2): a uses clause of FPC's short names finds npas's units already (`sysutils` is `System.SysUtils` by the unit scope names; the Language Reference, section 6, point 1). Their interfaces agree for the most part. What differs:

- **FPC-only names in them:** in `System`, the types `QWord`, `DWord`, `PtrInt`, `PtrUInt`, `SizeInt`, `SizeUInt`, `ValSInt`, `CodePointer`, `UnicodeChar`; the constants `LineEnding`, `DirectorySeparator`, `DriveSeparator`, `PathSeparator`, `AllFilesMask`; the routines `WriteStr`, `ReadStr`, `BitSizeOf`, `PopCnt`, `BsfDWord` and `BsrQWord` and their kin, `RolDWord` and `RorQWord` and their kin, `SarLongint`, `SarInt64`, `SwapEndian`, `NtoBE` and `BEtoN` and their kin, `IndexByte`, `CompareByte`, `FillDWord`, `FillQWord`, `HexStr`, `BinStr`, `OctStr`, `Align`, `SetTextLineEnding`, `SetTextCodePage`, `DefaultSystemCodePage`; in `SysUtils`, `ExecuteProcess`, `GetAppConfigDir`, `DefaultFormatSettings` (beside `FormatSettings`), `StrToQWord`, `ExceptionErrorMessage`; in `Classes`, `TFPList` and FPC's extras of `TStrings` and `TThread`. In the objfpc and delphi modes, FPC also gives the unit `objpas` implicitly (`Integer` as `LongInt`, `AssignFile`, `CloseFile`; as far as the author knows).
- **Behaviour:** the text of reals in `Write` and `Str` (section 4.1, item 5), `Random`'s numbers, the unhandled exception's and the run-time error's text, the exception messages' wording, `TStringList`'s details, `Format`'s corner cases; each to be found by probes, as dcc64's were.
- **Kept out of Delphi programs' sight:** FPC-only names should not appear to a Delphi program (a `{$IF Declared(QWord)}` would change, and a Delphi program would compile what dcc64 refuses). They would sit in a unit the FPC modes use implicitly after `System` and `SysUtils`, as FPC's `objpas` sits after its `System`, or carry a mark the binder reads.

### 6.2 FPC's own units

Written anew in Native Pascal from their interfaces, the ones a corpus asks for first. Sizes: S about one task, M two or three, L more.

| Unit | What it is | Size |
|---|---|---|
| `crt` | Turbo Pascal's console: `ClrScr`, `GotoXY`, `WhereX`, `TextColor`, `TextBackground`, `ReadKey`, `KeyPressed`, `Delay`, `Window`, `Sound` | M, over Windows' console functions |
| `dos` | Turbo Pascal's system unit: `FindFirst` and `SearchRec`, `GetDate`, `GetTime`, `GetEnv`, `Exec`, `FSplit`, `DiskFree` | M |
| `strings` | Turbo Pascal's routines of null-terminated strings: `StrLen`, `StrCopy`, `StrPas`, `StrPCopy`, `StrComp` | S; `SysUtils` has most under the same names |
| `objects` | Turbo Pascal's `TObject` object, `TCollection`, `TStream` objects | M |
| `fgl` | FPC's generic lists and maps: `TFPGList<T>`, `TFPGObjectList<T>`, `TFPGMap<TKey, TData>` | M |
| `getopts`, `custapp` | command-line parsing; `TCustomApplication` | S each |
| `ctypes`, `dynlibs` | C's types (`cint`, `clong`); `LoadLibrary` and `GetProcedureAddress` | S |
| `base64`, `md5`, `sha1`, `crc` | encodings and hashes | S each |
| `process`, `fpjson` and `jsonparser`, `regexpr`, `zipper`, `fphttpclient`, `sqldb`, `dom` and `xmlread` | the FCL's | M to L each, by request |
| `windows` | FPC's own translation of Windows' API, binding the `A` functions where `string` is a byte string (unsure of the details) | npas's `Winapi.Windows` binds the `W` ones; by question 4 |
| `graph`, `keyboard`, `video`, `mouse` | Turbo Pascal's graphics; FPC's console units | not recommended (graphics windows are no console program's) |

### 6.3 Not FPC's to give

Lazarus's units (`LCL`, `Forms`, `LazUTF8`, `LazFileUtils`) are Lazarus's, not FPC's; `LazUTF8`'s and `LazFileUtils`' routines are used by console programs too, and would be units of their own if a corpus asks.

### 6.4 The string question

FPC's `string` is a byte string in every mode but delphiunicode (and units under `{$modeswitch unicodestrings}`): `ShortString` under `{$H-}`, `AnsiString` under `{$H+}`, whose code page is the system's (Windows' ANSI code page, or UTF-8 where Lazarus's units set it); `Char` is `AnsiChar` and `PChar` is `PAnsiChar`. npas's `string` is UTF-16, `Char` two bytes, and its run-time library is written for them (`SysUtils`' routines, `TStrings`, the `W` functions of Windows).

```pascal
program Bytes;
{$mode objfpc}{$H+}
var
  S: string;
begin
  S := 'é';                       // the source saved as UTF-8
  WriteLn(Length(S));             // FPC: 2 (its bytes, unsure without {$codepage}); npas: 1
  WriteLn(SizeOf(Char));          // FPC: 1; npas: 2
end.
```

Three ways (question 4):

- **(a) npas's UTF-16 in every mode.** The run-time library is used as it is. A program whose text is ASCII prints what FPC's prints; one that counts bytes (`Length` of non-ASCII text, `SizeOf(Char)`, `Move(S[1], Buf, Length(S))`, `file of Char`, records of `Char`s written to a file, `PChar` given to an `A` function) differs, a recorded deviation.
- **(b) FPC's types.** In an FPC mode `string`, `Char` and `PChar` are FPC's, and the run-time library has a flavour for byte strings: every routine and class a program calls with a `string` it changes (`var` and `out` parameters, `TStrings`' items, results kept by reference) needs an `AnsiString` version. npas has byte strings, code pages and `System.AnsiStrings` already, but the flavour is a large part of `System`, `SysUtils`, `Classes` and `StrUtils` again.
- **(c) (a) first, (b) where a corpus shows it is needed.**

---

## 7. What the frontend's structure can take

The work fits the frontend's existing parts; none needs a new architecture.

1. **The command line** (`NativePascal.Compiler`'s `PascalTool`): an option of npas's own, as `--rtl` and `--past-unit-errors` are (the User Manual, section 4.2), passed to Aster's `ParseOptions` (which already carries the defines and whether Delphi's symbols are predefined) and to the binder.
2. **The preprocessor** (`Preprocessor.Apply`, `CompilerSettings`): `{$MODE}` and `{$MODESWITCH}` become settings as `{$SCOPEDENUMS}` and `{$WARN}` are: every token carries the settings in force where it is (`SyntaxToken.Settings`), so each unit's and each declaration's mode is known wherever the binder looks, an include file's too. FPC's symbols are `PredefinedSymbols` by mode; FPC's directives join `Apply`'s cases; macros splice tokens as `{$I}` does; `{$I %NAME%}` gives a string literal token where `{$I}` reads a file now.
3. **The lexer:** nested comments, `&` before a digit, and `+=` and its kin, each by the settings in force; it reads comments and numbers already by Delphi's rules in one place each.
4. **The parser** (`Syntax\Syntax.txt` and its generated nodes; `Parser.Declarations.cs`, `Parser.Types.cs`, `Parser.Statements.cs`): `generic` and `specialize` (a word before a generic declaration and an instance), `operator` declarations, `type helper`, `is nested`, `bitpacked`, `cvar`, `public name`, ISO's procedural parameters and conformant arrays. Each is a node or a token more on an existing node.
5. **The binder:** a rule by mode where a rule differs: a procedural value in an expression (`Binder.Bodies.cs`, `Binder.Calls.cs`); `string` by `{$H}`; `Char` by question 4; operators among the scope's routines (`Binder.Operators.cs`); the helpers by `multihelpers` (`Binder.Helpers.cs`); FPC's generic bodies bound again for each instance where they use what the type parameter does not declare (`Binder.Generics.cs`). `Integer`'s size and FPC's `System` additions come from an implicit unit the mode adds after `System`, as `Binder.UseSysInit` adds `SysInit` today (the frontend's `implementation.md`, "SysInit").
6. **The lowering** has most of it: enumerations' names are in their type information already (`GetEnumName`), so `WriteLn` of one writes its name; `WriteStr` and `ReadStr` are `Write` and `Read` through a text file whose device writes into a string, which npas's text file device drivers allow (the Language Reference, section 9, point 4); operators are calls; old-style objects are done. New: non-local `goto` (an exception the label's routine catches), bit fields (shifts and masks), file buffer variables (the run-time library's).
7. **Libraries** (`.nlib`): a unit compiled in one mode is used by a program of another, as FPC mixes modes per unit; a generic's body kept as Pascal in the `.nlib` (the frontend's `implementation.md`, "Generics" under "Lowering") keeps its tokens' settings, its mode among them.
8. **The run-time library:** new units in `NativePascal.Helpers\Units`, written in Native Pascal as the others; FPC's short unit names (`crt`, `fgl`) need no unit scope name.

---

## 8. What the platform would need

1. **Nothing for most of it:** HNIR, the specialization, the lifetime lowering and the backend take FPC's programs as they take Delphi's; the mode is the frontend's.
2. **CORBA interfaces** (`{$interfaces corba}`): references that are not counted. HNIR's interfaces are counted; either the lowering makes them plain references to the object and its table without retain and release, or the platform gives an uncounted interface reference. To be designed when objfpc's interfaces are taken up.
3. **Object files and C libraries** (`{$L file.o}`, `{$LINKLIB}`, `external name 'x'` without a library): `lld-link` takes COFF objects and import libraries, but an object compiled by a C compiler brings its C runtime, which the platform's programs do without (the goals: no C runtime). Refused until a task decides.
4. **Targets:** FPC's programs for other systems take their `{$IFDEF WINDOWS}` branches here; the platform targets Windows x64 only (the goals, "Limits").

---

## 9. Copyright

1. **FPC's compiler is under the GPL** (version 2, as far as the author knows); its run-time library and the FCL are under the LGPL with an exception that lets a program link them statically without the LGPL's obligations ("the modified LGPL"); Lazarus's LCL is under a modified LGPL too, its IDE under the GPL. FPC's documentation has its own terms. npas's license is MIT with an exception for compiled programs (the root `implementation.md`, section 1).
2. **npas takes no code of FPC's**, neither the compiler's nor the run-time library's: copying, adapting or translating it would make npas's units a work under the LGPL, and its frontend one under the GPL, which the project's license does not allow and its goals rule out ("Clean provenance": no Free Pascal source copied; the Dialect, section 5; the Plan's §8A.7).
3. **An FPC-compatible run-time library of our own follows the rule kept for Delphi's:** the interfaces only (unit names, type, routine and constant names, signatures, and the values a program sees, such as run-time error numbers), our own code, and FPC's behaviour learned by black-box probes of our own programs (section 10), never by reading FPC's sources. FPC's sources are public, but reading them to write ours would taint ours as reading Delphi's would; the documentation is read, not copied, as Delphi's is.
4. **Algorithms whose results must match FPC's** (`Random`'s generator, the text of reals): from their published descriptions (the Mersenne Twister's paper; how a binary real becomes decimal digits, as npas matched dcc64's digits by probes: the Language Reference, section 11, point 10) and from probes of FPC's outputs, not from FPC's code.
5. **Tests:** expected outputs are what our own programs print when FPC builds them, facts as dcc64's outputs are; the executables FPC builds for probes link FPC's run-time library and stay in scratch folders, never in the repository.

---

## 10. Testing

1. **FPC as a black box**, as dcc64 is: FPC 3.2.2 for x86_64-win64 installed on this machine, and agents run `fpc` on scratch copies of programs of their own, each probe catching its exceptions and never showing a dialog, its output captured as dcc64's is. FPC is not installed now (2026-11-30), and agents download and install nothing; installing it is the user's (question 6). Running FPC is no copying, and the GPL governs copying and distributing it, not running it.
2. **Without FPC**, behaviour would come from FPC's documentation and memory, and expected outputs would be written by hand: weaker than the dcc64 line's probes, and the "(unsure)" points of this study would stay unsure.
3. **Tests in the repository**, as the Delphi line's: `tests\PascalParser`'s corpus with FPC's syntax by mode; `tests\PascalSemantics` with FPC's rules by mode; `tests\PascalExecution` with programs of FPC's modes and FPC's outputs, built with the switch, at `-O0` and `-O2`. The documents' examples could take FPC's modes by a mark in the program's first line (a later detail).
4. **A corpus of FPC programs:** programs written for the checks, by mode and by unit, as the Delphi corpus is (nothing copied); and, to measure what real programs need, a corpus of open-source FPC programs kept outside the repository, which the user provides (question 7): how many compile, which constructs and units stop the others, and so the order of the work.

---

## 11. Recommendation: stages, order and cost

The stages below are this study's, defined here so that tasks can name them ("the Free Pascal study's stage B"). A task is one of the size the Pascal line's TO-DO-PAS tasks usually are: one subagent's run, with its tests and documents. The counts assume npas's UTF-16 strings (question 4's (a) or (c)) and npas's own diagnostics (question 5's (a)).

| Stage | What | Tasks | Needs |
|---|---|---|---|
| A. Measure and prepare | FPC installed by the user; a probe harness for `fpc` as for dcc64; folders for the tests of FPC's modes; the measurement corpus run, its report deciding the order of what follows. Beside it, for the Delphi line whatever is decided here: `E1030` for a directive dcc64 does not know, as dcc64 (section 4.1, item 1), and the Language Reference's section 13, item 6 and the compiler made to agree on ranges of strings (section 4.1, item 13) | 2, and 1 for the Delphi line | questions 1, 6, 7 |
| B. The switch and the preprocessor | `--mode`, FPC's symbols, `{$mode}` and `{$modeswitch}` as settings, FPC's directives taken, macros, `{$I %NAME%}`, nested comments, octal literals, `+=` | 3 to 4 | question 3 |
| C. delphiunicode and delphi, and what every mode needs | FPC's `System` and `SysUtils` names in an implicit unit, `WriteStr` and `ReadStr`, enumerations' names in `Write`, `Str` and `Val`, FPC's integer arithmetic as probed, and FPC's run-time texts (reals, run-time errors, unhandled exceptions, `Random`) | 4 to 6 | question 9 |
| D. objfpc | `generic` and `specialize`, operators outside types, procedure variables' rules, `{$H-}`'s `ShortString`, `type helper` and `multihelpers`, `is nested`, `bitpacked`, `cvar` and `external` forms, CORBA interfaces | 6 to 9 | section 8, item 2 |
| E. fpc and tp | `Integer` of 16 bits, the function's name and no `Result`, tp's rules, `crt`, `dos`, `strings`, `objects` | 4 to 6 | |
| F. FPC's own units | `fgl`, `getopts`, `custapp`, `ctypes`, `dynlibs`, then the FCL's by the corpus | 1 to 3 each | question 8 |
| G. iso | file buffer variables, `get`, `put`, `page`, program parameters, ISO's `mod`, procedural parameters, conformant arrays, `goto` out of a routine | 4 to 6 | a request |
| H. Byte strings | FPC's `string` and `Char` in its modes, with a byte-string flavour of the run-time library | 15 to 25 or more | question 4's (b) |

1. **Order:** A, then B (every mode needs it), then C (delphiunicode is the shortest way to FPC's programs compiling as FPC's), then D (where most FPC code is), then E; F as the corpus asks; G on request; H only if the corpus shows that byte strings matter and the user chooses them.
2. **Cost:** A to E are about 20 to 30 tasks. F is open-ended. H would at least double the whole, and touches the run-time library's largest units.
3. **Not recommended:** macpas, extendedpascal and Objective-C's classes (refused with `NP0001`), inline assembler (refused, as for Delphi), `graph` and the LCL (no console program's).
4. **When:** none of it blocks or is blocked by the Delphi work; stages B, C and D change the preprocessor, the parser and the binder, which the Delphi tasks change too, so they go best between Delphi tasks rather than beside them, while the run-time library's new units (in E and F) can go beside them. The user decides where it goes among the line's work (question 1).
5. **What does not change:** without the switch, npas is the Delphi 13 compiler it is; the Delphi line's rule (a program means what dcc64's build means) stays the rule for programs that do not ask for FPC.

---

## 12. Questions for the user

**Question 1. Should npas take Free Pascal's programs at all, and when?**

npas compiles Delphi 13, and the Dialect's section 1 says "Not Free Pascal's modes": a program written for FPC (`{$mode objfpc}`, `generic`, `specialize`, `uses crt;`) is refused or, where it is also valid Delphi, compiled with Delphi's meaning. Decided here: whether FPC's programs become a goal of the Pascal line, and where among its work.

- (a) Not now: this study is kept for later, and the Dialect stays as it is.
- (b) Yes, as a track of its own after the Delphi work you rank before it, in section 11's stages; the Dialect's section 1 then says npas also takes FPC's modes when the command line asks for them.
- (c) Yes, now, beside the Delphi work.

Recommended: (b). Delphi compatibility is the goal the project states ("Native Pascal behaves like Delphi"), and FPC's modes add to it without changing any Delphi program; most of the cost is new run-time library units that do not compete with the Delphi tasks for the same files. Assumed until you answer: (a), nothing done.

**Question 2. Which of FPC's modes?**

FPC has eight modes (section 3); some are for programs nobody runs on Windows. Decided here: which modes npas takes.

- (a) delphiunicode, delphi, objfpc, fpc and tp; iso when someone asks; macpas, extendedpascal and Objective-C's classes refused.
- (b) All eight.
- (c) Only objfpc, delphi and delphiunicode, the modes of Lazarus's and dual-source code.

Recommended: (a). It covers teaching, competitive programming, Lazarus's console code, dual sources and old Turbo Pascal programs; macpas and Objective-C have no use on Windows, and FPC's own extendedpascal is partial. Assumed until you answer: (a).

**Question 3. How does a program ask for FPC's rules?**

A Delphi program never contains `{$mode objfpc}` (dcc64 reports it as an error), but many dual-source units hold `{$IFDEF FPC}{$mode delphi}{$ENDIF}`, which npas skips today because it defines no `FPC`. Decided here: what turns FPC's rules on.

- (a) An option of npas's own, `--mode <name>` with FPC's mode names: under it npas defines FPC's symbols (so `{$IFDEF FPC}` branches are taken), honours `{$mode}` and `{$modeswitch}` in each unit, and uses the named mode for units that name none; without it, npas is the Delphi compiler it is.
- (b) As (a), and npas also takes FPC's own options (`-Mobjfpc`, `-Sh`, `-Fu`, `-Fi`, `-Cr`), so that FPC's build scripts and makefiles run unchanged.
- (c) No option: `{$mode}` in a source turns FPC's rules on for that unit, and FPC's symbols are never defined.

Recommended: (a). Delphi programs and dual sources keep compiling as today unless the command line asks; FPC's options can be added later if a corpus's build scripts need them. (c) would leave `{$IFDEF FPC}` branches untaken, which FPC-only programs rely on. Assumed until you answer: (a).

**Question 4. What are `string` and `Char` in FPC's modes?**

In FPC's modes but delphiunicode, `Char` is one byte and `string` a byte string, so `Length('é')` of a source saved as UTF-8 is 2 (as the author understands FPC to read one without `{$codepage}`) and `SizeOf(Char)` is 1; npas's are UTF-16, 1 and 2 (section 6.4). Decided here: whether npas follows FPC there.

- (a) npas's UTF-16 in every mode: the run-time library is used as it is; programs whose text is ASCII print what FPC's print, and programs that count bytes differ, a recorded deviation.
- (b) FPC's types in its modes, with a byte-string flavour of the run-time library: programs print what FPC's print, bytes included, for 15 to 25 tasks or more besides.
- (c) (a) first, and (b) later only where the corpus shows that programs need it.

Recommended: (c). Most of the programs FPC compiles that npas could take (teaching, competitive programming, console tools) are ASCII text, and the measurement tells whether (b)'s cost buys anything. Assumed until you answer: (c).

**Question 5. Which errors does npas report on FPC's programs?**

npas reports dcc64's codes and messages for Delphi's programs (`E2003 Undeclared identifier: 'X'`), and matches what dcc64 refuses. FPC's messages are its own (`Error: Identifier not found "X"`), and FPC refuses some programs Delphi takes (a method's parameter named as a field of its class, in objfpc). Decided here: how close to FPC npas's errors are in FPC's modes.

- (a) npas's own messages (Delphi's codes, `NP` codes for FPC's rules), refusing only what it cannot compile with FPC's meaning; a program FPC refuses may compile.
- (b) FPC's messages, numbers and refusals, matched by probes as dcc64's are.

Recommended: (a). A program's meaning is what users rely on; matching FPC's messages would double the diagnostics work, and their texts are FPC's GPL compiler's own, of which the project copies nothing. Assumed until you answer: (a).

**Question 6. May FPC be installed here, for agents to run as a black box?**

The Delphi line checks npas against dcc64 by running dcc64 on small programs of its own. FPC is not installed on this machine, and agents install nothing. Decided here: whether FPC becomes the reference that FPC's modes are checked against.

- (a) You install FPC 3.2.2 for x86_64-win64 (or the latest release you prefer), and agents run it on scratch programs of their own as they run dcc64, never copying anything of FPC's into the repository.
- (b) No FPC here: FPC's behaviour comes from its documentation and memory, and the expected outputs are written by hand.

Recommended: (a). Running FPC copies nothing; without it the outputs of reals, run-time errors and arithmetic (sections 4.1 and 6.1) cannot be checked, and this study's "(unsure)" points stay unsure. Assumed until you answer: (b), and nothing is checked against FPC.

**Question 7. A corpus of real FPC programs, to measure what they need?**

The Delphi corpus is programs written for the checks. Real FPC programs (open-source tools, teaching examples, contest solutions) show which constructs and units matter most, but their licenses vary, and agents use no network. Decided here: whether such programs are used to measure.

- (a) Only programs written for the checks, as for Delphi.
- (b) Also a measurement corpus of open-source FPC programs that you download into a folder outside the repository; agents compile them to count what stops them, and never commit, copy or adapt them.

Recommended: (b). It turns section 11's order and costs from estimates into counts. Assumed until you answer: (a).

**Question 8. Which of FPC's own units?**

FPC's programs name units Delphi has not: Turbo Pascal's `crt`, `dos`, `strings` and `objects`, FPC's `fgl`, `getopts`, `custapp`, `ctypes`, `dynlibs`, and the FCL's many (`fpjson`, `process`, `regexpr`, `sqldb`). Each is written anew. Decided here: how many npas gives.

- (a) Turbo Pascal's four and the five FPC units most programs use; each FCL unit as a task of its own when the corpus asks for it.
- (b) The FCL broadly, beside them.
- (c) None: only the names FPC shares with Delphi.

Recommended: (a). Those nine are small and cover most console programs; the FCL is large, and its units are worth writing only where programs use them. Assumed until you answer: (a).

**Question 9. Does a program in an FPC mode print FPC's texts?**

FPC's programs print some things otherwise than Delphi's: `WriteLn(3.14)` (` 3.1400000000000001E+000` as the author remembers FPC's, against Delphi's ` 3.14000000000000E+0000`), the text of an unhandled exception and of a run-time error, and `Random`'s numbers from a given seed. Decided here: which texts a program built in an FPC mode prints.

- (a) FPC's, in FPC's modes, found by probes; npas's platform guarantees stay (a UTF-8 console, fixed `FormatSettings`, text ordered in the invariant locale: the Language Reference, section 15, point 1).
- (b) npas's Delphi texts in every mode.

Recommended: (a). A program means what it prints, and FPC's tests and users compare output; (b) would make every program that writes a real differ. Assumed until you answer: (a).
