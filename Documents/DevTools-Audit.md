# DevTools Audit: The Architecture Against the Project Goals

**Date:** 2026-11-15
**Audited against:** `Documents\DevTools-Project-Goals.md` (untracked at the time of the audit).
**Source audited:** `main` at 5fb5b63d, with the user's uncommitted edits to `TO-DO.md`.
**Method:** I read the source, the project files, the design documents, the handoffs and the to-do lists. Where a document and the source disagree, the source is taken as true and the disagreement is reported (section 9).
**Not done:** No build, test or check was run for this audit. Where a finding depends on a test passing, it rests on the test's code and on the latest recorded run, not on a run made for this audit.

**Verdicts used:**

- **Met:** the source does what the goal says.
- **Mostly met:** the goal holds, with gaps named.
- **Partly met:** the mechanism exists but covers only part of the goal.
- **Not met:** the goal does not hold yet.
- **Deferred:** the goals themselves put it later.

------

## 1. Summary

**The architecture is aligned with the goals in its central idea, and the code holds to it.** Two frontends end at one typed IR, and nothing after that IR knows which language produced the code. Specialization, the lifetime lowering, the LLVM backend (with the runtime kernel), the linker and the driver are shared, and test frontends that are neither C# nor Pascal go through them.

What falls short is mostly the second half of each goal:

- **The parts that make it one platform for both languages in use are incomplete.** Pascal's generics bypass the shared specialization. `npas` is not yet on the shared command line. C# does not yet use the unified class side. Pascal cannot use a C# library, and nothing crosses between the languages across a DLL.
- **Two goals contradict the design as built** and need the user's decision:
  - the three type layers with declared conversions, which the cross-language design deliberately does without (section 3.4);
  - "owes Delphi no binary compatibility" against a Pascal frontend that copies dcc64's field layout (section 3.3).
- **The conditions of a usable, shippable compiler are unmet:** debug information, a distribution, the clean-machine test, and LLVM's notice.
- **The documents have fallen behind the code.** The root `implementation.md`, the Plan and several drafts describe the state of early November (section 9).

| Goal | Verdict | In short | Section |
|---|---|---|---|
| **The shared core** | | | |
| Nothing after HNIR knows the language | Met | No language named in `src\core`'s code; test frontends use the pipeline | 2.1 |
| No core project references a frontend | Mostly met | One deliberate, guarded exception: `NativeCSharp.Helpers` | 2.2 |
| The Frontend Contract | Partly met | Versioned and checked, but the version never moves, capabilities are coarse, provenance is per module, and no target is described | 2.3 |
| HNIR | Met | Typed, verified, binary format; grows by each language's semantics | 2.4 |
| Specialization | Partly met | Shared for C#; Pascal instantiates its generics itself | 2.5 |
| Lifetime Lowering (LNIR) | Met | Explicit retains and releases on HNIR | 2.6 |
| The Backend | Met | LLVM 23.1.4, COFF, `lld-link`; also the runtime kernel | 2.7 |
| The Driver | Mostly met | Stages, libraries read once, join, refusals worded by language; `npas` not on the shared command line; runtime libraries not found by the platform | 2.8 |
| Room for a third language | Partly met | Nothing structural prevents it; no shared run-time library, no target description | 2.9 |
| **Memory and objects** | | | |
| No garbage collector | Mostly met | Counted classes (tasks, closures) and the compiler's regions go beyond the goals' statement | 3.1 |
| One object model for both languages | Partly met | One descriptor and class handle, used by Pascal; C# not yet; three interface paths | 3.2 |
| The platform's own layout rules | Partly met | The ABI is the platform's, but Pascal's fields follow dcc64 | 3.3 |
| Three type layers kept apart | **Not met** | No ABI-type model, no declared conversions; crossings share HNIR types | 3.4 |
| A debug mode for double free and use after free | Partly met | `--trace` misses use of a freed class object; no test expects a report | 3.5 |
| A frozen, tested object ABI v1 | Partly met | Approved and gated (C# only); at version 4 six days later | 3.6 |
| **Runtime and libraries** | | | |
| The native core in Native C#, pruned or a DLL | Met | 314 files; pruning; the core's DLL | 4.1 |
| Pascal's run-time library in Native Pascal | Met | About 105,000 lines of Pascal, nothing of the C# core | 4.2 |
| `.nlib` files | Partly met | Hashed sections and neutral declarations, but each language binds its own libraries through private views; `npas` reads no C# library | 4.4 |
| Libraries and generics built once, used anywhere | Partly met | C# templates in `.nlib`, library DLLs; Pascal's generics are not templates; only frontends' outputs cached | 4.5 |
| .NET's everyday API in the core | Mostly met | 5,555 of 5,556 members of 110 chosen types | 4.6 |
| **Across languages** | | | |
| C# and Pascal used across languages | Partly met | C# uses Pascal, in one image; not the reverse, not generics, not across a DLL | 5 |
| **Self-hosting** | | | |
| `ncs` compiles itself | Mostly met | Fixed point of HNIR listings; Stage 2 not run on `main`'s current code | 6.1 |
| `npas` built natively without Roslyn | Mostly met | Checked by source list; PascalNative not in main's or a landing's checks | 6.2 |
| **Limits** | | | |
| Windows x64 now, others later | Met now | No seam for other targets; HNIR and the contract assume Windows x64 | 7.1 |
| .NET only for Stage 0 | Mostly met | A native `ncs` reads .NET's assemblies as metadata | 7.2 |
| GUI, IDE and component framework deferred | Mostly met | None of the platform's own; the VCL's build competes for effort | 7.4 |
| One native DLL for the platform | Deferred | As the goals say | 7.5 |
| **The other goals** | | | |
| Native C# stays C# | Mostly met | Roslyn's source; 2,576 checks against the CLR | 8.1 |
| Keeping up with Roslyn and Delphi | Met | Pinned, unedited, upgrade rehearsed; dcc64 probes by hand | 8.2 |
| Native Pascal | Met | `npas` compiles programs and is built natively | 6.2, 8.3 |
| Native Pascal behaves like Delphi | Mostly met | 427 probes of dcc64's output; known differences listed | 8.3 |
| Native debug information | **Not met** | No CodeView, no PDB, no stack traces | 8.4 |
| A standalone distribution | **Not met** | A layout for `ncs` only; no installer; no clean-machine run | 8.5 |
| Native async and await | Met | For C#; Pascal has threads, as Delphi | 8.6 |
| Incremental, reproducible builds | Partly met | Modules and invalidation; no rebuild, no incremental back half, no reproducible executables | 8.7 |
| Speed and memory | **Not met** | Never measured against C, C++ or Rust; the native compiler took 3.9 times the CLR's time (2026-11-12) | 8.8 |
| User documentation for both languages | Mostly met | Six documents; Pascal's lag `main` | 8.9 |
| Clean provenance | Partly met | No LLVM notice; stale Roslyn entry; Pascal's copies uncovered | 8.10 |

------

## 2. One Language-Neutral Platform

### 2.1 Nothing after HNIR knows the source language — Met

- No code in `src\core` names C#, Pascal, Delphi or Roslyn. Every such mention is a comment. Nothing reads `Module.SourceLanguage` to decide anything.
- The pipeline takes HNIR from frontends that are neither C# nor Pascal. Test frontends hand HNIR straight to the platform: `PassThrough` in `tests\Exceptions`, `tests\Generics`, `tests\RuntimeOwnership` and `tests\NativeExecution`, and `RolesFrontend`, `WordingFrontend`, `JoiningFrontend` and others in `tests\FrontendContract` (from `Program.cs:3032`).
- This is the architecture's strongest point. The goal "everything after that point knows nothing about which language produced the code" holds in the code, not only on paper.

### 2.2 The shared core references no frontend — Mostly met, one deliberate exception

- `src\core`'s projects reference only each other, with one exception: `NativeCompiler.Platform.csproj` references `src\frontends\csharp\NativeCSharp.Helpers`, for `NativeRegions` and `NativeDiagnostics`.
- Since `NativePascal.Compiler` references the platform, `npas` reaches a project under `src\frontends\csharp` too.
- The exception is deliberate: the driver draft's question 5 (a) (`Documents\architecture\native-compiler-platform-driver-draft.md`). It is guarded: `tests\FrontendContract` section 5 (`Program.cs:130-154`) walks the platform's references and exempts exactly this project, provided it references nothing. PascalNative leaves the project out of the native `npas` (`tests\PascalNative\Program.cs:129`).
- It still contradicts the goals' literal "none of them references a frontend". The project holds services of the language the compilers are written in, not of a source language. Its location says otherwise.
- **Since the audit:** the user ruled that the goals win over earlier answers (2026-11-15), so the exception is to go, against the driver draft's question 5 (a). The work is TO-DO "Platform: The Frontend Contract's Version, Capabilities and Target".
- **Recommendation:** move `NativeRegions` and `NativeDiagnostics`, which the platform needs, into a project under `src\core`. Leave `Object.Free` and its kin, which C# programs use, in `NativeCSharp.Helpers`. Then drop the exemption from the guard.

### 2.3 The Frontend Contract — Partly met

What holds:

- `ILanguageFrontend` (`src\core\NativeCompiler.FrontendContract\Contract.cs:178`) is versioned (`ContractVersion`) and capability-checked. `FrontendHost.CheckLoadable` refuses a frontend whose contract or capabilities the platform lacks. `FrontendHost.Check` refuses a module whose contract differs from its frontend's, or that uses a capability its frontend did not declare, and verifies it.
- `ILibraryWording` lets each language word the platform's refusals in its own terms. Both frontends implement it (C#'s NC0003; Pascal's F2613, F2048, F2051).

What does not:

- **The version never moves.** The contract is 1.0 (`Verifier.cs:16`). Meanwhile HNIR's binary format went to 25 (`HnirBinary.cs:23`), the `.nlib` format to 5.0 and the object ABI to 4 (`Nlib.cs:28-41`). Compatibility is really enforced by the HNIR format number, which must match exactly (`NlibReader.cs:179`). So the contract's version tells a frontend author nothing about what changed.
- **The capabilities are coarse.** There are 11 (`Model.cs:1320-1340`): exceptions, filters, `Free`, virtual dispatch, strings, arrays, generic templates, generic virtual methods, delegates, a delegate's parts, class handles. Much that was added for one language is not a capability: message methods, interface delegation (`implements`), COM interfaces, managed records' finalizers, `Constructs` functions, and the per-function flag that makes a load through null a fault. The mechanism works; it describes little of HNIR.
- **The contract is still a draft.** `Documents\architecture\frontend-contract-v1-draft.md` says "Proposed (Plan §16, item 15, is open)", and the Plan's item 15 is still open.
- **Provenance is per module, not per piece.** The goals say HNIR "records which language each piece came from". The contract draft's rule 6 and NC-010 say every entity does. In the code a node records its span, and the language is recorded once, on the `Module` (`Model.cs:606`). When the platform joins libraries' code, the joined module takes the program's language (`NlibJoin.cs:485`). After a C# program joins a Pascal unit, nothing says which functions are Pascal's. Debug information and cross-language diagnostics will need this.
- **C#-shaped fields remain in the neutral contract.** `FrontendOptions.WholeCore` and `SharedCore` are about the C# core and its DLL. `FrontendResult.ProgramFunctions` is "C#'s core intrinsics". `SourceModule.Resources` is a `.resx` set for `ResourceManager`. `SourceModule.Declarations` serves C#'s Stage 2. The driver draft's section 1.4 listed these leaks; slice 2 moved some of them out (`References`, `NoWarn`, `Nullable` and others), not these.
- **No target is described.** The draft's sketch gave `FrontendOptions` a `TargetDescription` (triple, ABI version). The code has none, so each frontend assumes Windows x64 on its own. This matters for the portability goal (section 7.1).

### 2.4 HNIR — Met, with a growth risk

- HNIR is typed. It has a verifier (`Verifier.cs`, 186 KB) and a binary format of its own (`HnirBinary.cs`, with its reader and writer generated by `tools\HnirBinary`).
- **Its code is neutral; its feature set is the union of both languages'.** The model's comments describe many nodes and flags by the language they came from: Delphi's `TClass` (class handles), dynamic methods by message number (`MessageMethod`), `implements` (`InterfaceDelegation`), Delphi's `IInterface` counting and `QueryInterface`, managed records' `Finalize`, virtual constructors (`Constructs`), "a load through null is the processor's fault, as Delphi's code has it" (a per-function flag the Pascal frontend sets); C#'s constrained calls, `ref` returns, fixed buffers, vectors and `[ThreadStatic]`.
- That is reasonable for two languages. It is also the main cost a third language will meet: each language's semantics become HNIR's, and nothing but review governs what HNIR takes in.
- **Recommendation:** write down when a feature becomes an HNIR node, when it stays a frontend's lowering onto existing nodes, and when it needs a capability. Tie a contract version bump to changes in that surface.

### 2.5 Specialization — Partly met: shared for C# only

- `src\core\NativeCompiler.Generics` expands generic templates into concrete types and methods for a closed world (`Specializer.cs`). C#'s generics go through it.
- **Pascal's generics do not.** The Pascal binder makes each instance itself, "a `TypeSymbol` of its own made once for each definition and list of arguments" (`PascalCompilation.Instances`; `src\frontends\pascal\NativePascal.Frontend\implementation.md`, line 74). The Pascal frontend emits no HNIR type parameter.
- TO-DO-PAS "Native Pascal: Pascal's Generics as HNIR Templates" is idle. It names why: what Pascal builds for each element type has no neutral form in HNIR yet (`SetLength`, `Copy`, `Delete`, `Insert`, managed records' operators and finalizers, `TypeInfo(T)`, `SizeOf(T)`, `Default(T)` of records).
- So the goal's "one specialization step" holds for one of the two languages. The consequences for libraries and for generics across languages are in section 5.

### 2.6 Lifetime Lowering (LNIR) — Met

- `LifetimeLowering.Lower` (`src\core\NativeCompiler.LNIR`) makes every retain and release explicit (HNIR's `Retain` and `Release`) and marks the module `LifetimesExplicit`. The driver verifies the result again (NCP1007).
- LNIR is HNIR in a lowered state, not a separate IR. That fits the goal's wording. The project's `implementation.md` says "LNIR's passes", so it should not be read as a second schema.

### 2.7 The Backend — Met, and it is also the runtime kernel

- LLVM 23.1.4 through LLVM-C, COFF objects, `lld-link` (`src\core\NativeCompiler.LLVM`, `src\core\NativeCompiler.Linker`).
- **The runtime kernel is emitted by the backend.** Allocation, retain and release, strings, arrays, delegates, interface lookup by GUID, regions, threads and thread-local storage are LLVM IR the backend writes (the `__nc_*` functions), calling Windows directly (`HeapAlloc`, `VirtualAlloc`; 27 imports).
- For neutrality that is good: every frontend inherits the kernel. For portability and maintainability it is not: the kernel is entangled with code generation, and `Backend.cs` alone is 516 KB in one file.
- The C11 runtime kernel that the root `implementation.md` section 3 still lists ("Runtime kernel: C11 (Plan WS-B), with CMake") is used by no build.

### 2.8 The Driver (NativeCompiler.Platform) — Mostly met

What holds:

- `Driver.Pipeline` (`Driver.cs:267`) runs the stages in order: frontend, join, pruning, specialization, lifetime lowering, backend, link. Each stage can run in a region of its own, the module handed between stages as HNIR bytes.
- It reads each library once (`LibrarySet.Read`, `Driver.cs:332`), refuses what no language allows (the library set's checks, NCP1008, NCP1009) and has a language word the refusal (`ILibraryWording.Refused` and `Conflicting`).
- It joins libraries' code into the program as a stage of its own (`Driver.cs:409`). Both frontends now hand their libraries' code to it (`FrontendResult.Join`).

What does not yet:

- **`npas` is not on the shared command line.** `ncs` is `Tool.Main(args, new CSharpTool())` (`NativeCSharp.Compiler\Program.cs:18`). `npas` keeps its own `Main` and option parsing (`NativePascal.Compiler\Program.cs:54`) and calls `Driver.Build` itself (line 176). TO-DO-PAS "Native Pascal: npas on the Platform's Command Line" is idle. Until then `npas` lacks the shared options: `--map`, `--partitions`, `--repeat` and `--regions` among them (the platform's `HANDOFF.md`).
- **The platform does not find runtime libraries.** Each language's tool registers its own folders. The driver draft's slice 6 is idle (TO-DO "Platform: The Driver's Slice 6, Runtime .nlibs Found by the Platform").
- **The frontend chooses what is joined.** The platform joins whatever `FrontendResult.Join` holds. For C# that is the core's code, which the C# frontend lowers and caches itself (`NativeCoreLibrary`, in `NativeCSharp.Frontend`).
- So `ncs` is thin today and `npas` is not yet. The single native DLL for the platform is deferred, as the goals say (the driver draft's slice 10).

### 2.9 Room for a third language — Partly met

What a new frontend gets today:

- the contract;
- the shared command line (`ILanguageTool`; `tests\FrontendContract` drives a test language's tool through it);
- the runtime kernel in the backend;
- specialization, the lifetime lowering, the backend and the link.

What stands in its way:

- no target description in the contract (section 2.3);
- HNIR's growth by each language's semantics (section 2.4);
- coarse capabilities and a contract version that does not move (section 2.3);
- no shared run-time library. The native core is C# source that only the C# frontend lowers. A third language reaches it only through the core's `.nlib`, once a non-C# frontend can bind C#'s declarations (section 5); otherwise it writes its own run-time library, as Pascal did.

Nothing structural prevents a third language. Today it would cost about what Pascal cost, less the platform work Pascal paid for.

------

## 3. Memory and Objects

### 3.1 No garbage collector: Free, `using`, counted kinds, the common header — Mostly met

What holds:

- Class references own nothing (`Model.cs:109-119`; `Documents\architecture\object-abi-v1-draft.md`, section 6).
- `Free` runs the destructor through the descriptor's word 8, then frees the memory (`Backend.cs:5036-5068`).
- C#'s `using` calls `Dispose`, then frees (`CSharpFrontend.cs:3794-3802`).
- Strings, arrays, delegates and boxes are counted. Pascal's interfaces are counted through `_AddRef` and `_Release` (`Lowerer.Interfaces.cs:60-69`). C#'s interfaces on class objects are not counted, as the goals' model implies.

Where the code goes beyond the goals' statement, which should say so:

- **Some classes are counted.** `ClassDef.Counted` (`Model.cs:267-272`) counts C#'s tasks (the user's answer to "Async and Await") and Pascal's closure frames (`Lowerer.Closures.cs:320`). The goals say class instances are freed explicitly, without exception. Since the audit, the goals win over earlier answers. But this conflict is also one between two goals (explicit freeing against "Native C# stays C#", whose async code never frees a task), so it is the user's to decide: TO-DO "Platform: Counted Tasks Against the Goals' Explicit Free".
- **Regions.** The native compiler frees its class objects by stage, in regions. Each region's free clears the references to its objects that it finds in statics, on the heap and in thread-local storage (`Regions.cs`; `Documents\architecture\compiler-ownership-v1-draft.md`). That is a scan close to a collector's, used only by programs that make regions, the compiler among them. It is the reason the compiler's memory is bounded. The goals should name it, since "nothing is collected" is not quite how the compiler itself runs.

The common header:

- It is common only in its first word (the descriptor). The count at offset 8, the length at 12 and the payload at 16 are the counted kinds'. A region's object has a 16-byte prefix.
- **The header is not defined in one place.** `VmtOffset` and `InterfaceMapOffset` are named constants (`Backend.cs:7356-7359`, `ClassSide.cs:23`). The offsets 8, 12 and 16 are literals at about three dozen places in `Backend.cs`.
- **Recommendation:** name the header's offsets as constants in one file of the backend and use them everywhere. A frozen ABI deserves one definition.

### 3.2 One object model for both languages — Partly met: built on the platform's side, used by Pascal only

The platform's side is done and in `main`:

- one class descriptor, made without a language branch (`ClassSide.cs`, `Backend.cs`'s `DeclareClasses`);
- HNIR's class handle: `ClassHandleType` (`Model.cs:127-136`), with `ClassHandle`, `ClassOf`, `NewThrough` and `ClassHandleCall` (`Model.cs:915-971`), `Function.Constructs` for virtual constructors, and the capability `classes.handles`;
- interface tables by GUID on the descriptor.

Pascal uses all of it. Its metaclasses and whole-program chains are gone. This is the object model's part 2 at 0080a636 and part 3 at e4db88ff (`Documents\architecture\object-model-v1-draft.md`, section 5).

C# does not use it yet:

- The C# frontend emits no class-handle operation. It renames the type and makes `Constructs` overrides, and nothing more.
- C#'s use of Pascal class references, class methods and virtual constructors is refused (NCP1010), waiting for the draft's part 4.
- `GetType()` still goes by name (`TypeNameOf`), so a `RuntimeType`'s identity is a string's.
- The C# frontend never sets `InterfaceDef.Guid`; it sets only `ComId` for `[ComImport]`. So "interfaces found by GUID" is Pascal's path only.

Paths that are still two or three where the goal says one:

- **Interfaces.** There are three paths, which the object model draft (section 4.7) admits can answer differently for one object:
  - the interface map at descriptor word 24, used by C#'s `is` and `as`, which includes base interfaces;
  - the GUID table at word −32, used by `__nc_get_interface` with Delphi's rule of listed interfaces only;
  - COM's one-pointer references (`Com.cs`).
- **Destruction.** There are two paths: the descriptor's word 8, and a per-root `Free` role chosen by type tests (`FreeByRole`, `Backend.cs:4947-4983`).
- **Exceptions.** An exception's lifetime is per language (Pascal's `_ExceptObject`, C#'s `ExceptionLifetime`) until "Across" slice 8.
- **Open:** TO-DO "Platform: A Constructor That Is Not Virtual, Called Through a Handle of a C# Class". Such a call builds a C# object without running its constructor.

**Verdict:** the unified implementation exists. It is unified at the descriptor, not yet at the language surface. The goal is met when C# reaches the class side (the draft's part 4), the interface paths agree, and one `Exception` exists.

### 3.3 The platform's own layout rules — Partly met

- The object ABI is the platform's own (`object-abi-v1-draft.md`, sections 3 and 4).
- But the Pascal frontend still places a class's fields at dcc64's offsets. It pads with `pad$N` and `bytes$N` fields and leaves 8 empty bytes for each listed interface (`Lowerer.ClassLayouts.cs:1-12`, `67-90`).
- `InstanceSize` (word −16) leaves out the hidden COM fields to match dcc64 (`ClassSide.cs:10`, `71-73`).
- The user's answer A7 (b) in `TO-DO.md` (uncommitted at the audit) says the opposite: `InstanceSize` is the size the platform allocates, since "we are under no obligation to maintain binary compatibility with Delphi object layout". That answer has not reached the code. It is expected to become a task once part 1's questions are all answered.
- **Recommendation:** with A7 (b), also decide whether the Pascal frontend keeps dcc64's field offsets at all. Matching dcc64's `SizeOf` and offsets is a compatibility promise of its own (programs that compute offsets), separate from binary compatibility. The goals' "Native Pascal behaves like Delphi" and "owes Delphi no binary compatibility" pull against each other here, and only the user can rank them.

### 3.4 Three type layers kept apart — Not met as stated

- The layers exist implicitly: the frontends' symbols, HNIR's nominal types (`Model.cs:113-143`), and LLVM's types with the layout hash and `__nc_abi` (`Images.cs:360-389`).
- **There is no model of the binary-interface type in the code, and nothing expresses a declared conversion.**
- Crossing between languages shares HNIR types directly. The across draft (section 6.7) says so: "no thunk, wrapper or conversion". Pascal's enumerations cross as integers, `array of TKind` becomes C#'s `byte[]?`, and `ByteBool`, `WordBool` and `LongBool` cross as integers.
- That contradicts the goals ("Two types are never treated as the same just because their bytes match; crossing between languages needs a declared conversion"). It also contradicts NC-010.3 and NC-010.10, which are Approved, and `type-model-v1-draft.md`, section 3.
- **This needs a decision.** Either the goals and NC-010 drop the rule, recording that HNIR's nominal types are the cross-language contract; or the across slices gain declared conversions (an enumeration as an enumeration, not as an integer) before more crossings land. Every crossing that lands under the current rule makes the second choice dearer.

### 3.5 A debug mode for double frees and use after free — Partly met

`--trace` (`BackendOptions.Trace`; `Tool.cs:331`; `npas`'s `Program.cs:108`) catches:

- a second `Free` of a class object (marked by `desc.Freed`; freed memory is never reused: `Backend.cs:5049-5064`);
- a retain or release of a freed counted object (`CheckNotFreed`, `Backend.cs:8212-8258`);
- an object slot holding a freed class object (`CheckClassNotFreed`, `Backend.cs:8285-8300`).

It misses:

- **A field read, a method call or an interface call on a freed class object.** The Language Reference, section 18, lists that as undetected ("Using a class object after it was freed, through any reference"). The goals say the debug mode "catches double frees and use after free". That is true of counted objects, not of class objects, which are the ones freed by hand.
- **A double free inside a region**, which is ignored silently (`Regions.cs:1353-1373`).
- **Probably a Pascal double free.** `TObject.Free` calls the virtual `Destroy` (`System.pas:1236-1240`) through the freed object's descriptor, which `--trace` replaces with `desc.Freed`, a null global with no VMT (`Backend.cs:8160-8168`). The call would then crash before the backend's check reports anything. This is inferred from the code, not run. It is worth one test.

The tests check only the negative. NativeExecution, RuntimeOwnership and FrontendContract check that correct programs report nothing under `--trace`. No test asserts that a double free or a use after free *is* reported, and PascalExecution runs nothing traced.

NC-003.1's debug allocation registry (states, checks before dereference, poisoning, quarantine) exists only in the C11 prototype, not in the backend. NC-007 Rev. 2 still requires "debug registry checks before dereference".

**Recommendation:** add tests that expect each report: a double free and a use after free, in both languages, at -O0 and -O2. Then either add a check before a class object's field and method accesses under `--trace` (the descriptor is already swapped for `desc.Freed`, so a check of word 0 suffices), or narrow the goal to what `--trace` does.

### 3.6 A frozen, tested object ABI v1 — Partly met

Done:

- The ABI was written down and approved as v1 on 2026-11-09, and M11's gate passed (`DONE.md`, "Modules: An ABI Freeze Candidate (M11)" and "Modules: The DLL Gate (M11)").
- Conformance tests exist: NativeExecution's `object-abi` (`Program.cs:17418`, the class side's words included) and `dll-gate`, `tests\Exceptions`, and SelfHost `--stage2`.

Still moving:

- **The ABI went from version 1 to 4 in six days** (`Nlib.cs:41`), each change by the rule that a change takes a new version. More are pending: A7 (b), and a possible version 5 for the constructor question.
- Versioning works as designed. But "frozen" describes a policy, not a state.

Gaps in what the gates cover:

- The gates are C# only. There is no Pascal DLL until "Across" slice 9.
- The class side's slots across a DLL boundary are not checked (the object model draft, section 4.11).
- Exceptions between C# and Pascal across a DLL, which the user added to the ABI's question 6, are not built.
- Regions do not work across DLLs.
- The object model's parts 2 and 3 (e4db88ff) have passed only main's Stage 1 tier. The last `--stage2` ran on 7a13b7eb, and the one on e4db88ff was stopped for the handoff.

**Recommendation:** call the ABI frozen only when the cross-language object model and exceptions settle (parts 4 and "Across" slices 6 to 9). Until then it is a versioned ABI, which is what the code does.

------

## 4. Runtime and Libraries

### 4.1 The native core in Native C#, cut down per program or a shared DLL — Met

- `runtime\NativeCore` is 314 C# files, about 132,000 lines. It holds LINQ, generic math, the port of .NET's regular expressions (`System\Text\RegularExpressions`), the CORE-MATH ports (`NativeCore\CoreMath`), JSON, collections, tasks and files.
- Pruning keeps only what the program reaches. It runs after the join and before specialization (`Driver.cs:441-450`).
- The core as a shared DLL is `Driver.BuildCoreLibrary` with `DriverOptions.SharedCore`. NativeExecution's `core-dll` (`tests\NativeExecution\Program.cs:17622` on) checks a client's imports and its output against the CLR's.
- **Gap:** each C# library's code carries its own copies of the core definitions it uses (`NativeLibraries.cs:4-5`). The join keeps one copy only where the copies are identical, and refuses copies that differ. Two libraries built against different cores therefore cannot be joined.
- **Gap:** a client of the core's DLL cannot use Pascal units yet (`Documents\architecture\pascal-csharp-across-draft.md`, section 6.13).

### 4.2 Pascal's run-time library in Native Pascal — Met

- `src\frontends\pascal\NativePascal.Helpers\Units` is about 105,000 lines of Pascal. Its `external` declarations are Windows functions and HNIR intrinsics only; nothing in it calls the C# core. `RuntimeLibrary.cs` only finds the folder.

### 4.3 Two run-time libraries, not one shared runtime with adapters — a design choice the goals do not state

The goals say the core is .NET's types and that Pascal's run-time library is Pascal. They do not say whether the two share anything. In the code they share only what HNIR shares: strings, arrays, delegates, the object header and, since the object model's parts 1 to 3, the class descriptor. Everything above that is written twice:

- `System.CoreMath.pas` (27,544 lines) is a machine translation of the core's CORE-MATH ports (`tools\CoreMathPascal`); since the audit both are gone, and `System` and `System.Math` call the correctly rounded math library the core calls, `CoreMath.nlib` (TO-DO-PAS "Native Pascal: System and System.Math on the CoreMath Library");
- `System.Character.pas` (line 107) copies the core's Unicode tables;
- the regular expressions are two engines: .NET's port in the core, a PCRE-syntax engine in `System.RegularExpressions.pas`;
- collections, formatting and the exception classes are separate. There are two `Exception` classes until "Across" slice 8 makes them one.

A program that mixes the languages joins both libraries. Pruning limits the cost to what it reaches.

The Plan's section 8A.6 asked for "a shared runtime with language adapters". The code has a shared kernel (in the backend, section 2.7) and two libraries above it. That is a defensible choice, since Delphi's RTL and .NET's class library differ in names and semantics. But it doubles the maintenance of every algorithm both need, and a third language would add a third copy. **It should be a recorded decision, not an outcome.**

### 4.4 `.nlib` files — Partly met

What holds:

- Each file is hashed sections. A SHA-256 in the section table is checked on read (`Nlib.cs:77`, `101-106`; `NlibReader.cs:161`). There are also hashes of the declarations, the code and the identity.
- The code section is HNIR.
- Both frontends write the neutral `declarations` section (`NativeLibraries.cs:155`, `PascalFrontend.cs:322`).
- A `.nlib`'s bytes are deterministic (`tests\Modules\Program.cs:51`).

What does not:

- **No language binds through the neutral declarations except C# reading Pascal's.** C# reads another language's declarations (`CSharpFrontend.cs:215-217`, `DeclaredViews.cs:120-129`). `npas` refuses any library of another language: "which Native Pascal does not bind yet" (`UnitLibrary.cs:203`). And each frontend binds its own language's libraries through sections only it owns, never through the declarations:
  - C#'s `view` is the library's whole source with the bodies removed, private declarations included (`NativeLibraries.cs:9-11`);
  - Pascal's `view` is the unit's text up to `implementation` (`PascalFrontend.cs:294-298`);
  - each also has a `lowering` section of its own.
- So "declarations any language can read" is true of the format and of one direction of use. The neutral declarations are a third surface beside two language-specific ones, not the one surface every language binds through.
- **Risk:** the declarations' hash also covers the views (`Nlib.cs:80`). A change to a private C# signature therefore invalidates every client of the library, though no client can see it.
- The format's `notices` section kind exists (`Nlib.cs:48`), but nothing writes one. Libraries carry no third-party notices.

### 4.5 Specialization across modules, libraries' DLLs and caching — Partly met

- C#'s generic templates travel in a library's code section and are specialized after the join. NativeExecution's `native-libraries` (`Program.cs:16170` on) has a library with a generic class and a generic async method.
- A C# library can be a DLL against the core's DLL (NativeExecution's `core-dll` and `dll-gate`).
- Pascal's generics are not templates (section 2.5). They stay Pascal source in the unit's view and are specialized by the Pascal frontend in each client.
- **Caching is of front ends' outputs only.**
  - The core's `.nlib` is cached per machine (`runtime\NativeCore.cache`). It is keyed by the compiler's files by name, length and time written, by the references and by the core's source (`NativeCoreLibrary.cs:1-16`). A key by time written is not a key by content.
  - Pascal's run-time units are reused while their source hash matches (`PascalCompilation.cs:759-767`).
  - Nothing compiled is cached: every build runs pruning, specialization, the lifetime lowering and LLVM over the whole program.

### 4.6 .NET's everyday API in the native core — Mostly met, measured on a chosen list

- `tools\CoreSurfaceReport` probes every public member of a chosen list of 110 types against .NET 10.0.12. Its report (`tools\RoslynDependencyAudit\reports\core-surface.md`, 2026-11-12) gives 5,555 of 5,556 members native, with `Exception.TargetSite` refused (it needs reflection).
- The list is chosen by hand. It leaves out `System.Net`, reflection, and types the core has source for, such as `Thread`, `CancellationToken` and `ConcurrentDictionary`. The measure says how complete the chosen types are, not how much of an ordinary program's API is covered.
- **Recommendation:** add a corpus measure: compile a set of ordinary open-source C# programs and count their refusals, as the gap reports do for Roslyn.

------

## 5. C# and Pascal Across Languages

The goals state the crossings in the present tense ("A C# program can use a Pascal library and the reverse ... exceptions cross DLL boundaries in both directions"). The code has one direction, in one image.

| Crossing | State | Evidence |
|---|---|---|
| C# uses a Pascal unit: routines, globals, records, enumerations, strings, dynamic arrays | **Met**, one image | `tests\FrontendContract` section 9 (`Program.cs:599` on) |
| C# uses Pascal classes: makers, derived classes, interfaces | **Met**, one image | `tests\FrontendContract` section 10 (`Program.cs:1249` on) |
| A C# exception through Pascal code, caught in C# | **Met**, one image | `tests\FrontendContract\Program.cs:1612-1653` |
| Pascal raises, C# catches | **Not tested** | — |
| A C# exception in Pascal's catch-alls | **Not met**: it passes every Pascal catch-all | TO-DO "Platform: A Catch of Any Object, for Pascal's Catch-Alls" [QUESTION] |
| Pascal uses a C# library | **Not met** | TO-DO "Modules: "Across" Slice 6, Pascal Using C#" [QUESTION]; its platform part [PAUSED] on `claude/across-slice6-platform`; `npas` refuses C# `.nlib`s (section 4.4) |
| Generics across: Pascal's from C#, C#'s from Pascal | **Not met** | TO-DO-PAS "Native Pascal: Pascal's Generics as HNIR Templates" and TO-DO "Modules: "Across" Slice 7" [IDLE] |
| One `Exception` class for both languages | **Not met** | TO-DO "Modules: "Across" Slice 8, Exceptions Across Within One Image" [IDLE] |
| C# and Pascal across a DLL, exceptions both ways | **Not met** | TO-DO "Modules: "Across" Slice 9" and "Platform: The Driver's Slice 9, npas --target library and --shared-core" [IDLE]. The only DLL with Pascal code is a plain C-ABI DLL through `UnmanagedCallersOnly` (`FrontendContract\Program.cs:1173-1209`) |
| C# and C# across a DLL, exceptions both ways and through `finally` | **Met** | NativeExecution's `dll-gate` (`Program.cs:17756-17816`) |

Strings are one type (HNIR's `StringType`), and classes are one descriptor since the object model's part 3 (section 3). So the remaining crossings are not blocked by layout. They are blocked by binding and by generics:

- `npas` cannot bind a C# library's declarations;
- Pascal's generics have no HNIR template form;
- the two `Exception` hierarchies are not yet one.

The design for all of this exists (`Documents\architecture\pascal-csharp-across-draft.md`, its slices). What is missing is the work, and the user's answers to slice 6's five questions and to the catch-all question.

**Verdict: Partly met.** The goals document should not state the crossings as done until slices 6 to 9 land.

------

## 6. Self-Hosting

### 6.1 `ncs` compiles itself — Mostly met

- `tests\SelfHost` builds Stage 1 natively from the compiler's own source with Stage 0. It compares Stage 0's HNIR listing of the compiler with Stage 1's, and Stage 1's with Stage 2's, byte for byte, whole and in modules, with and without specialization (`Program.cs:169-180`, `Same` at line 431).
- Stages 1 and 2 also build a test program, which must give Stage 0's output, exit code and listing (`Stage`, line 208).
- A native stage's imports are checked: Windows' DLLs and `LLVM-C.dll` only (line 214).

Gaps:

- **"Identical output" is identical HNIR listings.** The compilers' executables and objects are never compared. With no `/Brepro` at the link (section 8.7), they could not be compared today.
- **Stage 2 has not passed on `main`'s current code.** It last passed on 7a13b7eb. `main`'s code tip e4db88ff is 67 commits and 79 changed files in `src` later, the object model's parts 2 and 3 among them, and only Stage 1 passed there. The run on e4db88ff was stopped for the handoff. Running it is the root `HANDOFF.md`'s first next step.
- **A native `ncs` still needs .NET's files beside it.** It reads `System.Private.CoreLib.dll`, `System.Runtime.dll`, `System.Linq.dll`, `System.Security.Cryptography.dll` and `NativeCSharp.Helpers.dll` as metadata for Roslyn's binding (`CSharpFrontend.cs:107-115`; `tests\SelfHost\layout.sh` copies them from the host's runtime). Nothing of .NET runs. But the shipped compiler carries .NET's binaries, which then need their own notices (section 8.10), and its references change with the host's .NET patch version.
- **Recommendation:** lay out the pinned reference pack's assemblies (`Microsoft.NETCore.App.Ref` 10.0.9, the one the pinned Roslyn builds against) instead of the host runtime's implementation assemblies. That makes the shipped compiler's references fixed, smaller and reference-only.

### 6.2 `npas` built natively, with nothing of Roslyn — Mostly met

- `tests\PascalNative` builds `npas` natively and runs the Pascal checks through it. It checks its imports, and checks that its source projects include no `NativeCSharp.*`, no `Microsoft.CodeAnalysis*` and nothing under `upstream\roslyn` (`Program.cs:63-76`).
- The check is of the source list, not of the binary. It leaves `NativeCSharp.Helpers` out by name first (`Program.cs:129`), because the platform references it (section 2.2).
- **PascalNative is in neither `tools\Checks\main-checks.ps1` nor `worktree-checks.ps1`.** Only the Pascal line runs it, by hand. A platform change can break the native `npas` while every check of a landing passes. The driver draft records that the Pascal line agreed to slice 1 on the condition that PascalNative runs in its checks.
- **Recommendation:** add PascalNative to `worktree-checks.ps1` and to main's Stage 1 tier.

------

## 7. Limits

### 7.1 Windows x64 now, other targets later — Met now; no seam for later

The only seam is `BackendOptions.TargetTriple` (`Backend.cs:31`). Everything else is wired to Windows x64:

- the CPU, "x86-64" (`Backend.cs:539`, `622`);
- Windows SEH throughout the backend (`__C_specific_handler`, `RaiseException`, funclets);
- the runtime kernel's direct calls of Windows (section 2.7);
- the linker's fixed export tables of `kernel32`, `ntdll` and `icu` (`Linker.cs:16-57`);
- HNIR's model and verifier, which assume Windows x64's calling convention and COM (`Model.cs:433`, `601`; `Verifier.cs:1457`);
- 38 of the core's files, which call `kernel32` or `user32` directly;
- the cultures, which come from Windows' `icu.dll`.

NC-009 ("portability assessment") is about the portability of Roslyn's source to Native C#, not about targets. No document designs for a second target.

That is in line with "Windows x64 only in the short term". The goals' "ultimately, x86 and non-Windows platforms" will cost more with each feature that lands this way. Two of the places are in the shared, supposedly neutral, part: HNIR's model assumes the calling convention, and the frontend contract has no target description (section 2.3).

**Recommendation:** write a short target-portability note now, while it is cheap. It should cover:

- what must stay target-neutral in HNIR;
- the kernel moved out of `Backend.cs` into a target layer;
- the core's operating-system calls behind one platform-abstraction layer, as .NET's own `Interop` and `*.Windows.cs` files are;
- a `TargetDescription` in the contract.

It needs no second target to be useful: it stops new Windows assumptions from entering the neutral layers.

### 7.2 .NET only for the first-stage compiler — Mostly met

- Programs need no .NET. Their imports are `kernel32`, `ntdll` (for `__C_specific_handler` and the memory functions) and `icu` (`Linker.cs:16-57`), with no C runtime.
- A native `ncs` and a native `npas` run no .NET code. Stage 0 calls LLVM-C by P/Invoke, and the native stages call it directly (`LlvmApi.cs:15-22`).
- The one qualification is the .NET metadata files a native `ncs` reads (section 6.1).
- The checks and tools run on .NET. They are development tools, not shipped, so the goal's wording allows them only implicitly. It could say so.

### 7.3 Three type layers

See section 3.4: **not met as stated.**

### 7.4 No component framework, GUI or IDE before the first usable compiler — Mostly met

- The platform has none of its own.
- The Pascal line, at the user's request (TO-DO-PAS "Compile VCL" and "Compile VCL: Only the VCL From the Installation"), works on compiling Delphi's VCL: component streaming, `.dfm` resources, window procedures, `System.Actions` and `System.ImageList`.
- That is a compatibility workload, not a framework of the platform's own, so it does not break the deferral's letter. It does compete for effort with the Plan's section 17 conditions for the first usable compiler, of which debug information and the clean-machine test are unmet (section 8).

### 7.5 A single native DLL for the platform — Deferred, as the goals say

The driver draft's slice 10 is idle (TO-DO "Platform: The Driver's Slice 10, the Platform as One Native DLL"), with its decision first.

------

## 8. The Other Goals of the Summary

### 8.1 Native C# stays C# — Mostly met

- The frontend is Roslyn's own source, pinned at 5.9.0, unedited (section 8.2).
- Native programs are compared with the CLR's: NativeExecution had 2,576 checks in its latest run of main's checks, at -O0 and -O2.
- The deliberate differences are in the Language Reference and the compatibility matrix.
- The goals' own status line ("Largely met") is fair.

### 8.2 Keeping up with Roslyn and Delphi — Met for Roslyn; Delphi by hand

- `upstream\roslyn` sits at the pinned commit with no local change (`upstream\roslyn-pin.json`).
  - Stage 0 uses the NuGet package 5.9.0 (`NativeCSharp.Frontend.csproj:14`).
  - Stage 1 compiles the extracted source, whose "patches" are the extraction's repairs that restore declarations, not edits of Roslyn's code (`tools\RoslynDependencyAudit\README.md`, steps 8 and 13).
- The upgrade procedure is written ("Upgrading Roslyn", with `upgrade-report.py`) and was rehearsed (M14, 2026-11-09). The rehearsal is on `claude/roslyn-rehearsal` (e242fc49) and passed Stage 2 with Roslyn 5.13.0-1.
- Risks:
  - Stage 0 runs the binary package while Stage 1 compiles an extracted subset; during the rehearsal they were different versions.
  - The extraction must be run again whenever the compiler starts using a Roslyn member it did not (the root `implementation.md`, section 6, "The Roslyn extraction follows what the compiler reaches").
- Delphi: see section 8.3.

### 8.3 Native Pascal behaves like Delphi — Mostly met, checked by hand

- 247 programs of `tests\PascalExecution` and 180 corpora of `tests\PascalSemantics` give dcc64's output as their expected result.
- dcc64 is run by hand, on scratch copies, and its output pasted in. No check runs it, which is right while dcc64 cannot be redistributed or assumed present, but it means a probe is only as current as its last manual run.
- The extensions are tested: case over strings (`Strings.dpr`), try…except…finally (`Exceptions.dpr`), exception filters and helpers.
- The known differences are written down:
  - the dialect document's section 2: `asm` and dispinterfaces refused, a fixed locale, 16-byte interfaces, `TVarRec`'s layout;
  - the Pascal Language Reference's section 16, eight known defects;
  - the VCL's build, which still had 142 to 224 diagnostics (`HANDOFF-PAS.md`, section 1).
- No Borland, Embarcadero or Free Pascal source was found (section 8.10).

### 8.4 Native debug information — Not met

- There is no DIBuilder or CodeView code in `src`, and the link has no `/debug`. A native program has no PDB. Its stack trace (since 9deb45bd) names each frame by module and offset only (`   at app.exe+0x1A2B`); the audit said it had none, as the NCS User Manual did.
- The NCS User Manual says so (lines 1161 and 1390). The NPAS User Manual does not mention it.
- **Since the audit:** `ncs -g` writes a PDB beside the image (`Documents\architecture\native-debug-info-v1-draft.md`, section 9, part 4), and a C# program's stack traces name each frame's method, file and line from it, offsets without it (part 6; the NCS User Manual's section 10.4). A Pascal program's report is part 7.
- The Plan's section 17 makes debug information a condition of the first usable compiler.
- This is the largest gap between the platform and a compiler people can use. It also depends on provenance: a debugger needs to know which language each function is in (section 2.3).

### 8.5 A standalone distribution — Not met

What exists:

- `tests\SelfHost\layout.sh` lays out the native `ncs` with `LLVM-C.dll`, `lld-link`, `llvm-dlltool`, `NativeCore.nlib`, the .NET metadata files and a Windows Sandbox configuration (`.wsb`).

What is missing:

- an installer or package of any kind (no WiX, MSI or zip);
- `npas` and the Pascal run-time library's `.nlib`s in the layout;
- `THIRD-PARTY-NOTICES.md` and `Documents\License.txt` in the layout.

The clean-machine test has never run on a clean machine. It waits for the user to enable Windows Sandbox: TO-DO "Self-Hosting: The Clean-Machine Test (M13)", [QUESTION] since 2026-11-06.

### 8.6 Native async and await, threads and a thread pool — Met for C#

- The core has threads, a thread pool and tasks (`Pool.cs`, `Threads.cs`, `System\Threading\Tasks\Task.cs`). About 40 NativeExecution tests compare async, task and thread programs with the CLR.
- The limits are documented:
  - a counted reference that threads share and replace must be read and replaced under a lock (the Language Reference's 12.4);
  - a task that never completes keeps what its continuations hold (the root `HANDOFF.md`, section 6).
- Pascal has threads and no async, as Delphi has none.

### 8.7 Incremental, reproducible builds — Partly met

What holds:

- The module is the unit (`.nlib`).
- A library is invalidated by its declarations' hash (`NativeLibraries.cs:13-17`; NativeExecution's `native-identities`).
- A `.nlib`'s bytes are deterministic (`tests\Modules\Program.cs:51`).

What does not:

- **Nothing rebuilds a stale module.** It is refused (NC0003) and the user rebuilds it. The build has no dependency graph of its own.
- **The back half is not incremental.** Every build prunes, specializes, lowers and runs LLVM over the whole program, the core included. Only frontends' outputs are cached (section 4.5).
- **Executables are not reproducible.** The link passes no `/Brepro` (`Linker.cs:189-190`), and `DONE.md` records executables that differ in their PE time stamp. The driver draft's slice 8 plans to compare executables "apart from the PE header's `TimeDateStamp`".
- The core's cache is keyed by files' times written, not their content (section 4.5).

**Recommendation:** pass `/Brepro` to `lld-link`, then make SelfHost compare the Stage 1 and Stage 2 executables byte for byte, and key the core's cache by content hashes. Each is small, and together they make "deterministic rebuilds" checkable rather than asserted.

**Since the audit:** the user ruled that two builds differ in their timestamp (2026-11-15). So the link gets no `/Brepro`, and SelfHost compares the stages' executables leaving out the timestamps the link writes, as the driver draft's slice 8 does (TO-DO "Platform: Reproducible Executables and the Core's Cache Keyed by Content").

### 8.8 Speed and memory — Not met; not measured against the goal's yardstick

- The goals expect speeds comparable to C, C++ or Rust. **No comparison with any of them exists.** Every measurement is against the CLR (`tools\HashSpeed`, `tools\MathSpeed`, `Documents\Self-Hosting-Stage-2-Time.md`).
- Against the CLR:
  - the native `ncs` took 3.9 times the CLR's time overall, its own code 3.5 to 7.4 times slower, and its joining build peaked at 20.5 GB against the CLR's 12.4 GB (`Self-Hosting-Stage-2-Time.md`, section 5, 2026-11-12). Specialization was later brought to 2.2 times (`DONE.md`);
  - the core's string hashing and lookups are about three times the CLR's, and its `Math` about 0.95 times (`runtime\NativeCore\README.md`).
- Natively the compiler pays for what it would not pay for on the CLR: an atomic retain and release on reads of counted fields, and calls that a large module's partitions keep from inlining. The root `implementation.md`'s section 6 has several of these.
- **Recommendation:** add a small benchmark set of programs written alike in Native C# and in C (`clang-cl` is in `toolchains`), measured at -O2, so that the goal has a number. Keep the CLR comparisons for the compiler itself.

### 8.9 User documentation for both languages — Mostly met

- All six documents exist: for each language, a user manual, a getting-started tutorial and a language reference.
- C# using Pascal is described in all four documents the goals' rule names:
  - the NCS User Manual's 4.3;
  - the C# Language Reference's 16.7;
  - the NPAS User Manual's 5.3;
  - the Pascal Language Reference's section 6.
- **The Pascal documents lag `main`.** Their text on the object model's part 3, in `main` since e4db88ff, is only on `claude/pas-stack-diag15`, not landed.
- Both language references' status lines carry old dates ("Draft, 2026-11-04 … implements it on that date"; "2026-11-08") over newer content.

### 8.10 Clean provenance — Partly met

- `THIRD-PARTY-NOTICES.md` covers Roslyn, dotnet/runtime, Dragon4, the Unicode Character Database, `puff.c`, CORE-MATH, AMD's aocl-libm-ose and Microsoft's Windows metadata.
- No Borland, Embarcadero or Free Pascal source was found (a scan for copyright text), and the VCL and Winapi tools' outputs are git-ignored (`.gitignore:130-136`).

Gaps:

- **LLVM and `lld-link` (Apache License 2.0 with LLVM Exceptions) have no notice**, though `layout.sh` ships `LLVM-C.dll`, `lld-link.exe` and `llvm-dlltool.exe`. The root `implementation.md`, section 1, already says their exact license texts must be added when they are distributed.
- **The Roslyn entry is stale.** It says Roslyn is compiled only into ParserNative and BinderNative and "not redistributed yet". It is compiled into the native `ncs` that the layout ships.
- **The CORE-MATH and Unicode entries name only the core's paths.** The Pascal run-time library has its own copies (`System.CoreMath.pas`, the tables in `System.Character.pas`). Since the audit, `System.CoreMath.pas` is gone, and the CORE-MATH entry names Native Pascal's functions as built on the one library (TO-DO-PAS "Native Pascal: System and System.Math on the CoreMath Library").
- **The .NET binaries the layout ships are not covered as binaries** (section 6.1).
- **21 Winapi units generated from Microsoft's Windows metadata are committed** in `NativePascal.Helpers\Units`, under the Windows SDK's terms, by the user's answer (a). That is in tension with the goals' "no ... proprietary source". The goals should either carve out generated declarations under a permissive notice, or the units should be generated at build time and not committed. Since the audit, the user amended the goals to allow them (TO-DO "Provenance: The Windows Metadata Units and "No Proprietary Source"", answered (a)).

------

## 9. Documents and Process

The design is well documented, and the documents are followed: every structural fact above was found where the documents said it would be. What erodes is their currency. Several permanent documents describe a state one to two weeks old, and an agent reading them first, as `AGENTS.md` asks, is misled before it reaches the source.

### 9.1 Stale or contradictory permanent documents

**The root `implementation.md`:**

- Section 1 describes Pascal as further frontends "later, beginning with an evaluated Object Pascal dialect". Section 2's table of projects lacks all four `NativePascal.*` projects and the Pascal checks. They are in `implementation-pas.md`, which the table does not name.
- Section 3 lists "Runtime kernel: C11 (Plan WS-B)". No build uses it; the kernel is the backend's (section 2.7).
- Section 4's "Object Pascal only after its own gates (M15, M16)" no longer describes the work: M15 is passed and Pascal is a product.

**The Plan** (`Documents\NativeCSharp-Comprehensive-Implementation-Plan.md`, last updated 2026-11-06):

- Its header still says "additional frontends later, beginning with an evaluated Object Pascal dialect".
- Section 13 says M15 is met "on the `pascal-frontend` branch, not in `main`", and that "M11, M14 and M16 have not moved". In fact M11 and M14 are done (2026-11-09), and M16's crossings are partly built.
- Section 16 still lists items 15 (the frontend contract) and 18 (interop policy) as open, while code for both has landed.

**Design drafts:**

- `native-compiler-platform-driver-draft.md`'s status line says "nothing here is coded yet", then lists slices 1 to 5 and 7 as coded.
- `pascal-csharp-across-draft.md`'s status line and section 4 say slice 4 is "coded on `claude/across-slice4`" and that slice 5's Pascal part "waits". `DONE.md` marks both done, and the draft's own section 7.16 describes slice 5's Pascal part as built.
- `object-abi-v1-draft.md`:
  - section 1 says "ncs builds executables only" and "nothing has crossed an image boundary";
  - section 2's table gives the descriptor as `{ base, destroy, name, VMT… }`, "interfaces not in it", which contradicts its own section 4;
  - section 7 says version 2 is "awaiting the user's confirmation", though it was answered and landed.
- `type-model-v1-draft.md` is still "Proposed" and contradicts the frozen ABI:
  - it says offsets beyond the first word are not frozen;
  - it gives `T?` as `{bool, T}`, where the ABI has `{T, i1}`;
  - its passing rules and RC header (with a flags word) differ from the ABI's.
- `strings-and-lifetime-v1-draft.md:21` gives the descriptor as `{base, destroy, VMT}` and names "the debug registry", which does not exist.
- `nlib-v1-draft.md`:
  - sections 3 to 5 call the declarations "the source of truth for binding", where the code binds each language's own libraries through its views and a per-language `lowering` section the draft does not list;
  - section 1 counts the core at "193 files, about 65,000 lines";
  - section 11 says `TObject` stays distinct from `object`, which the across draft's decisions 1 and 4 changed.
- `frontend-contract-v1-draft.md`'s rule 6 (provenance per entity) and NC-010 against the code's per-module language (section 2.3).
- `runtime\NativeCore\README.md:5-9` says the core is compiled with every program "until M9". The code binds the core's `.nlib` and compiles from source only when the cache misses.

**Decision records:**

- NC-003.1 and NC-007 Rev. 2 require a debug registry checked before each dereference. The backend's `--trace` is something else (section 3.5).
- NC-010.3 and NC-010.10 (Approved) require declared conversions between languages. The across design crosses without them (section 3.4).

**Handoffs:**

- `src\core\NativeCompiler.Platform\HANDOFF.md`:
  - its objective is still "M4's path from source to executable";
  - its known issues still say "One module per executable; no references to other modules (.nlib, M9)";
  - its validation is "NativeExecution 62 checks";
  - it says Pascal still joins its units itself, though `PascalFrontend` now implements `ILibraryWording` and hands its units to the platform's join.
- The root `HANDOFF.md`'s section 5 gives a validation of 2026-11-07, with NativeExecution at 1,164 checks; main's checks of 2026-11-15 ran 2,576.
- `HANDOFF-PAS.md`:
  - it is headed "Updated 2026-11-08" over material from 2026-11-12;
  - it counts 96 programs and 17 semantics corpora, where there are 409 programs and 191 corpora;
  - it says the Language Reference lists no known defect, where it lists eight.

**Other documents:**

- `README.md` says "A Native Pascal frontend is planned later", and its layout table leaves out `src` and `runtime`.
- The root `implementation.md`:
  - line 13 says the notices "still say 'Optimax DevTools'", which they no longer do;
  - line 120 describes the notices as "Roslyn, for the parser harness";
  - it gives SDK 10.0.401 where the NCS User Manual's 3.1 gives 10.0.302.
- `implementation-pas.md:38` says the Winapi generator writes into a git-ignored folder; its units are committed.
- `Documents\Self-Hosting.md`:
  - it lists a native stage's imports without `advapi32` and `user32`, which the check allows;
  - it says a native stage needs the core's source, where the layout ships `NativeCore.nlib`;
  - its sizes and memory figures are older.
- `Documents\Self-Hosting-Stage-2-Time.md` (2026-11-12) still describes `llvm-split`, which the backend no longer uses, and gives ratios since improved. As a dated measurement it can stay, if it says it is one.
- NC-009's "Open points" say the dependency report "does not exist yet", while the same record links it, and list ownership (item 3) as open, which was decided on 2026-11-08.
- `threads-and-async-v1-draft.md`'s introduction says a Native C# program "has had one thread".
- The clean-machine task in `TO-DO.md` describes the layout as holding `runtime\NativeCore` and `llvm-split.exe`, where `layout.sh` ships `NativeCore.nlib` and `llvm-dlltool`.

**Code comments:**

- `tests\SelfHost\Program.cs`:
  - line 25 gives `--memory-limit`'s default as 48 GB, where lines 50-51 use 85% of the machine's memory;
  - line 47 says "natively nothing Roslyn allocates is freed", which regions changed.
- `LlvmApi.cs:3` says Stages 1 and 2 "will" call LLVM natively; they do.
- `Lowerer.Delegation.cs` (lines 3 and 10) still names the removed `$GetInterface`.

**The goals document itself** (`Documents\DevTools-Project-Goals.md`):

- It mixes goals with status ("Largely met", "Working."), and some of the status is not true of `main`:
  - line 35's command line both compilers share (`npas` has its own);
  - line 58's exceptions across DLLs both ways (C# with C# only);
  - lines 29 and 91's one specialization step (C#'s only);
  - the debug mode catching use after free (counted objects only).
- Typos: "thers" (line 94), "Supported threads and async ," (line 115).
- "(§3.1, invariant 8)" refers to the Plan without saying so.
- **Fixed after the audit (2026-11-15).** The goals document now holds goals only:
  - its status statements are removed;
  - the two typos are corrected;
  - its reference names the Plan.
  The sentences listed above stay in the present tense as goals, the intended design, which the rest of this audit measures `main` against.

**Recommendation:** keep the goals free of status, and keep status in one place (`HANDOFF.md`). Then bring the root `implementation.md`, the Plan's header and section 13, and the drafts' status lines up to date in one pass. The drafts whose design is fully built (the ABI, the driver's slices 1 to 5 and 7, the across slices 1 to 5) can then say "Built" with the commit, and keep only the open parts open.

### 9.2 Process and size

These are not architecture, but they bear on whether the architecture can be kept and extended:

- **Monolithic files.** `CSharpFrontend.cs` is 880 KB, `Backend.cs` 516 KB, `Verifier.cs` 186 KB, `Specializer.cs` 151 KB, and `tests\NativeExecution\Program.cs` is 56,228 lines. The Pascal frontend, by contrast, is split into about 100 files by concern. The C# frontend and the backend would gain from the same split, beginning with the backend's runtime kernel (section 2.7).
- **Records too large to read.**
  - The root `HANDOFF.md` is 276 KB, and its "Updated" line is a list of task titles; `AGENTS.md`, section 14, asks that it describe the current state, not the history.
  - `DONE.md` and `DONE-PAS.md` are 1.2 MB each, and `TO-DO-PAS.md` is 405 KB with 248 tasks.
  - Agents grep these instead of reading them, so what is in them is effectively lost unless it is also in an `implementation.md`.
- **Branches and worktrees.** There are 220 local branches (177 of them the Pascal line's) and 24 worktrees. Three of the worktrees are in another session's scratchpad, and the root `HANDOFF.md` lists eight branches as deletable. Pruning what is merged would make the state of the work legible.
- **Two lines, one platform.** The C# line and the Pascal line agree each platform change by message, and land through merges and picks with a full check each time (the root `HANDOFF.md`, section 7). It works, at the cost of latency: the object model's parts went through four branches in a day. The more the platform is shared, which is the goals' direction, the more this coordination costs. That is an argument for finishing the driver's and the across slices, so that fewer changes touch both lines' files.

------

## 10. Recommendations

The recommendations of the sections above, in two lists: decisions only the user can make, then work in the order I would take it. Each names the section with its evidence.

**The user's ruling after the audit (2026-11-15): the goals win over earlier answers.** It is recorded in the root `implementation.md`, section 4.

- The user answered decisions 1 to 6 below, each made a question in `TO-DO.md`, by its choice (a):
  - item 1: the type layers kept, each crossing type declared in the `.nlib` as what it is, so nothing crosses by its bytes alone;
  - item 2: classes laid out by the platform's rules, records as Delphi lays them out;
  - item 3: two run-time libraries above one kernel, by design;
  - item 4: `--trace` extended to class objects;
  - item 5: a versioned object ABI until the object model's part 4 and "Across" slices 6 to 9 land, then frozen;
  - item 6: the goals amended, so that declarations generated from Microsoft's Windows metadata under its notice are allowed, and no proprietary source code is copied.
- Where an earlier answer conflicted with the goals, the documents now follow the goals:
  - the platform's reference to `NativeCSharp.Helpers` goes (section 2.2; the driver draft's question 5);
  - Pascal's generics become HNIR templates as a goal, not when a crossing needs them (section 2.5);
  - a type no longer crosses between languages by its bytes alone (section 3.4; the across draft's section 6.7).
- The driver draft's question 9 (a) stands: two builds differ in their timestamp (the user, 2026-11-15), so the link gets no `/Brepro` and the checks compare executables leaving the timestamps out (section 8.7).
- Where two goals conflict, the user decides: counted tasks against class instances freed explicitly (section 3.1).
- The decisions and work below became tasks in `TO-DO.md`.

### 10.1 Decisions for the user

1. **The three type layers** (section 3.4). Either keep the rule of NC-010.3 and NC-010.10 and give the across slices declared conversions (an enumeration crossing as an enumeration) before more crossings land; or amend NC-010 and the goals so that HNIR's nominal types are the cross-language contract. The longer this waits, the dearer the first choice gets.
2. **Pascal's layout** (section 3.3). With A7 (b) (`InstanceSize` the size the platform allocates), decide whether the Pascal frontend still places fields at dcc64's offsets. That is a source-compatibility promise distinct from binary compatibility, and the goals rank neither.
3. **Two run-time libraries or one** (section 4.3). Record whether the C# core and Pascal's run-time library stay separate above the kernel, as built, or converge on shared implementations (math, Unicode, regular expressions, collections) with language-facing adapters, as the Plan's 8A.6 says.
4. **What `--trace` promises** (section 3.5). Either extend it to catch use of a freed class object, or narrow the goal to what it does.
5. **When the ABI is "frozen"** (section 3.6). I suggest calling it a versioned ABI until the object model's part 4 and "Across" slices 6 to 9 land, then freezing it.
6. **The Windows metadata units** (section 8.10). Either carve generated declarations out of "no proprietary source", or generate them at build time instead of committing them.
7. **The goals document** (section 9.1). Keep goals and status apart. When this audit was written, it stated as done some things `main` does not do. Done after the audit: the goals document holds goals only.
8. **The clean-machine test** (section 8.5). It waits for Windows Sandbox to be enabled on this machine. Done after the audit: it passed in Windows Sandbox on 2026-11-19, the package's check and the MSI's (TO-DO "Self-Hosting: The Clean-Machine Test (M13)").

### 10.2 Work, in order

1. **Run main's `--stage2` on e4db88ff** (section 6.1). This is already the root `HANDOFF.md`'s first step, and nothing since 7a13b7eb has passed it.
2. **Put PascalNative in `tools\Checks\worktree-checks.ps1` and main's Stage 1 tier** (section 6.2). A platform change can break the native `npas` unseen today.
3. **Notices** (section 8.10):
   - LLVM's and `lld-link`'s exact license texts;
   - the Roslyn entry brought up to date;
   - the Pascal run-time library's copies of CORE-MATH and Unicode covered;
   - the .NET binaries the layout ships;
   - `THIRD-PARTY-NOTICES.md` and `License.txt` in the layout.
4. **The documents' currency pass** (section 9.1): the root `implementation.md`, the Plan's header and section 13, the drafts' status lines, the platform's and the Pascal line's handoffs, `README.md`.
5. **`npas` on the shared command line** (TO-DO-PAS "Native Pascal: npas on the Platform's Command Line"; section 2.8). This completes "thin front ends".
6. **The rest of "Across"**, in its draft's order (section 5): slice 6 (Pascal using C#, after the user's answers), Pascal's generics as HNIR templates with the neutral HNIR forms they need, slices 7 to 9. Then the object model's part 4, so that C# uses the class side (section 3.2).
7. **Debug information** (section 8.4): CodeView through LLVM's DIBuilder and `/debug` at the link, with per-function language provenance in HNIR (section 2.3). It is the first usable compiler's largest missing condition, and stack traces come with it.
8. **A distribution** (section 8.5): one layout, then a package, for `ncs` and `npas` with the core's and the run-time library's `.nlib`s, LLVM, the pinned reference assemblies (section 6.1) and the notices; then the clean-machine test on it.
9. **Reproducibility** (section 8.7): SelfHost comparing the stages' executables, and the core's cache keyed by content. The audit proposed `/Brepro` here; since then the user ruled that two builds differ in their timestamp, so the comparison leaves it out.
10. **The contract** (section 2.3):
    - a rule tying the contract version to HNIR's surface;
    - capabilities for language-specific features;
    - a `TargetDescription`;
    - the C#-shaped fields moved to the C# frontend;
    - `NativeRegions` and `NativeDiagnostics` moved under `src\core` (section 2.2).
11. **Tests that expect `--trace`'s reports** (section 3.5): a double free and a use after free in both languages, which also settles the suspected Pascal case.
12. **A target-portability note** (section 7.1), and the runtime kernel moved out of `Backend.cs` into a layer of its own (section 2.7). Then split `CSharpFrontend.cs` and `Backend.cs` by concern, as the Pascal frontend is split (section 9.2).
13. **A benchmark against C** (section 8.8), so that the speed goal has a measure.
14. **Housekeeping** (section 9.2): delete the merged branches the root `HANDOFF.md` lists, remove stale worktrees, and cut the root `HANDOFF.md` to the current state.
