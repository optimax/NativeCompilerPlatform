# Frontend Contract v1 — Draft

**Status:** Proposed (Plan §16, item 15, is open). Implements NC-010.4 ([decision record](../decisions/NC-010-multilanguage-architecture.md)); milestone M2A (Plan §13). The contract's version stays 1.0 while the platform is in development (section 3.1). The language's features as capabilities (section 3.2) and the target (section 2.1) are built; section 10 says what is built and what is not.
**Scope:** the boundary between a source-language frontend (Native C# now, Native Pascal later) and the shared Native Compiler Platform: HNIR and LNIR, the backend, and `.nlib` modules. The C# interfaces below are a sketch for the first implementation in `src\core\NativeCompiler.FrontendContract`, not a frozen API.

## 1. Rules the contract enforces

From NC-010 (Plan §8A.1, §8A.3, §8A.4) and invariant 11:

1. **One direction.** A frontend produces verified HNIR; the platform never calls back into frontend-private objects, and no Roslyn type (or any other frontend's type) crosses the boundary.
2. **Language-neutral output.** HNIR expresses typed values, calls, memory, control flow, exception regions, generic specialization requirements and lifetime effects. Overload resolution and implicit conversions are finished in the frontend; C# `using` and Pascal `try..finally` both arrive as shared cleanup regions.
3. **Versioned.** Every frontend declares the contract version it implements; the platform checks it before loading the frontend or using its output.
4. **Capabilities, not assumptions.** A frontend states which platform capabilities its output requires; the platform rejects output that needs one it lacks.
5. **Explicit refusal.** A construct the frontend cannot lower correctly is a diagnostic, never a silent miscompilation (invariant 10; Plan §17).
6. **Provenance.** Every HNIR entity records its source language and span, for diagnostics and debugging, without making the backend language-dependent.

## 2. Interface sketch

```csharp
public interface ILanguageFrontend
{
    FrontendDescriptor Descriptor { get; }
    FrontendResult Compile(SourceModule module, FrontendOptions options, IModuleResolver imports);
}

public sealed record FrontendDescriptor(
    string LanguageId,                // "native-csharp", "native-pascal"
    string Dialect,                   // e.g. "csharp-14"
    ContractVersion Contract,         // the contract version implemented
    CapabilitySet Requires);          // platform capabilities the output may use

public sealed record SourceModule(
    ModuleIdentity Identity,
    ImmutableArray<SourceDocument> Documents,      // path, text, checksum
    ImmutableArray<ModuleIdentity> References);    // .nlib modules to import

public sealed record FrontendOptions(
    TargetDescription Target,          // x86_64-pc-windows-msvc, ABI version
    CapabilitySet PlatformProvides,
    LanguageOptions Language);         // frontend-specific, opaque to the platform

public sealed record FrontendResult(
    HnirModule? Module,                // null when errors prevent lowering
    ImmutableArray<FrontendDiagnostic> Diagnostics,
    ExportSurface Exports,             // public declarations, for .nlib
    DependencyFingerprint Fingerprint);
```

### 2.1 The target

`TargetDescription(Triple, AbiVersion, PointerSize)` is the machine and system a build's code is for: its LLVM target triple, the version of the object ABI the code is laid out by (`Nlib.AbiVersion`, which a `.nlib` and a DLL record), and a pointer's size in bytes. `FrontendOptions.Target` carries it to the frontend. Where none is given it is `TargetDescription.WindowsX64`: `x86_64-pc-windows-msvc`, ABI 6, 8-byte pointers, the only target the platform builds for now.

- The driver gives the same target to the frontend and to the backend (`BackendOptions.TargetTriple`).
- A frontend reads it. It refuses a target it does not build for, in its own words, before it lowers anything, and it takes the ABI version it records from it.
- The pointer's size is there because a frontend lays out its types by it, and it should not have to parse a triple to find it.

Decision: the driver has no option for the target yet: no `BuildRequest.Target`, and no command-line option of a triple (the platform's `--target` says what a build makes, an executable or a library). With one target, such an option could only refuse every other value. It comes with a second target. The alternative, an option now, would be a command-line contract that nothing behind it keeps.

## 3. Version negotiation

- `ContractVersion` is `major.minor`. The platform accepts a frontend whose major version equals its own and whose minor version is not newer; any other pairing is rejected before `Compile` is called (the M2A acceptance test: "version mismatch rejected").
- `CapabilitySet` names platform features (section 3.2). The platform checks `Requires` against what it provides, and the HNIR verifier checks that a module uses only capabilities its frontend declared.

### 3.1 The version

The contract's version (`Verifier.PlatformContract`) stays 1.0 while the platform is in development. Until it is frozen, the contract changes as the work needs.

The `.nlib` container (`Nlib.FormatMajor`, `FormatMinor`) and the object ABI (`Nlib.AbiVersion`) keep versions of their own. The first is the file's layout; the second is how objects are laid out at run time, which belongs to the target (section 2.1). A module inside a `.nlib` carries its contract version, and the platform refuses a module of another major version (NCP0001) when it joins it.

### 3.2 Capabilities

A capability is a string that names a part of HNIR a module may use. Each module declares the ones it uses (`Module.Capabilities`), and three checks apply:

- the verifier refuses a module that uses one it does not declare (NCP0002);
- `FrontendHost` refuses a module that declares one its frontend's descriptor does not require (NCP0002);
- `FrontendHost.CheckLoadable` refuses a frontend that requires one the platform lacks (NCP0002).

The platform's features are `exceptions`, `exceptions.filters`, `exceptions.faults`, `ownership.free`, `dispatch.virtual`, `strings`, `arrays`, `generics.templates`, `generics.virtual-methods`, `delegates`, `delegates.parts`, `classes.handles` and `globals.data`: globals of constant bytes (`Global.Data`), read-only ones among them (`Global.ReadOnly`), a table of the image made at no cost when the program starts and never counted (`Documents\architecture\core-math-library-v1-draft.md`, section 5.2), which Native C# requires (the core's `Intrinsics.ConstantData`), and which a C# part joined into another language's build may use, since the join checks each part against the platform's capabilities, not its frontend's (`pascal-csharp-across-draft.md`, section 6.6). `exceptions.faults` says that the module's language takes the processor's access violations as its failures (`Documentsrchitectureccess-violation-v1-draft.md`, sections 5.2 and 6.1): the image converts a fault in its own code into the module's class for `Failure.NullReference` (below 64 KB) or `Failure.AccessViolation`, raised where it happened, and compiles the `try` statements that can take it as asynchronous regions; a frontend declares it once its language does so, Native C# with that draft's part 1, Native Pascal with its part 2.

The language's own features came with the change that added the target description (section 2.1). Each is HNIR that any frontend may use, but that was added for one language, so a platform for another target might lack it:

| Capability | What it covers |
| --- | --- |
| `classes.messages` | message methods (`ClassDef.Messages`, Delphi's `message` handlers) and the search of their tables (`ClassHandleOp.Dispatch`) |
| `classes.virtual-constructors` | virtual constructors (`Function.Constructs`), which `New` and `NewThrough` run |
| `interfaces.delegation` | interfaces a class answers through a getter (`ClassDef.Delegations`, Delphi's `implements`) |
| `interfaces.com` | COM interfaces (`InterfaceDef.ComId`) and the search of a class's COM tables (`ClassHandleOp.FirstComInterface`) |
| `structs.finalizers` | structs whose values end by their own code (`StructDef.Finalizer`, Pascal's managed records) |
| `pointers.null-faults` | functions in which a load or a store through null is the processor's fault (`Function.NullPointersFault`, Delphi's) |
| `generics.type-facts` | the generics' neutral forms (`Documents\architecture\generics-v1-draft.md`, section 12): distinct types, value hooks and a struct's `ValueInitializer` and `Assigner`, type facts, and the module's type information (`Module.TypeInfos`), Pascal's generics as templates |
| `parameters.in-place-where-in-memory` | parameters passed in place where their type's values live in memory, else by value, of a function or of a delegate type (`Parameter.InPlaceWhereInMemory`, `DelegateType.InPlaceWhereInMemory`, Pascal's `const X: T` of a routine and of a procedural type; the generics draft's section 12.10, items 9 and 10), which the specialization pass resolves in every function and every delegate type by one rule (`InPlaceParameters`, HNIR's), so that a module after it never declares it. Where a function's parameter without the flag is bound to a delegate type's with it at a type with no type parameter, the verifier takes it where the rule passes the type as the function's parameter is passed; by reference there the function could write the invoker's variable, which HNIR cannot see, so the frontend binds such a function only where its language refuses writes to that parameter (Pascal's `const`), its obligation, which the platform cannot check. A frontend that breaks it changes only the caller's variable: the lifetime lowering takes an `Invoke`'s argument by reference as one that may be written, so the counted references stay sound |
| `ownership.uncounted-store` | uncounted bitwise stores through pointers into unmanaged memory (`StoreUncounted`; `Documents\architecture\uncounted-reference-store-v1-draft.md`), for Delphi's open array constructors of interfaces and managed records; only in a module whose lifetimes are implicit, lowered by LNIR to a plain pointer store without retaining the value or releasing the overwritten slot |

Native C# requires `classes.virtual-constructors` and `interfaces.com` besides the platform's features (`globals.data` and `exceptions.faults` among them), because it lowers C# classes with virtual constructors and COM interfaces to them; it uses none of the generics' neutral forms. Native Pascal requires the first six (section 10), and `generics.type-facts` once its generics are templates (the generics draft's section 12.11); of the platform's features, it names `globals.data` too, which a module declares where it holds a typed constant's or an initialized variable's array of numbers as constant bytes (`core-math-library-v1-draft.md`, section 5.6).

## 4. Sources and diagnostics

- Documents carry a path, text and checksum; spans are document plus character range, matching Roslyn's `TextSpan` so that the C# frontend passes them through unchanged.
- Diagnostics have an identifier with a language prefix (`CS…` for C#-compatible ones, `NC…` for Native C# divergences), a severity, a span and a message. The platform adds its own (`NCP…`) for verifier and backend errors.

## 5. Imports and native metadata

`IModuleResolver` opens `.nlib` modules and returns their declarations in canonical runtime terms (section 6), with each language's extension metadata attached. A frontend reads its own extensions and ignores the others' (Plan §8A.5); it never sees another frontend's private objects.

## 6. Types

Each source type the frontend exports or uses at the boundary maps to the three layers of Plan §8A.2: its source-language type (frontend-private), its canonical runtime type (a native class, an RC string, array, box or delegate, an inline struct, a primitive, an interface pair), and its ABI type (size, alignment, calling convention, symbol). Two source types with the same layout are not interchangeable: crossing languages needs a declared conversion or ABI adapter. The type model itself is drafted separately ([type-model-v1-draft.md](type-model-v1-draft.md)).

## 7. Lowering into HNIR

The frontend emits HNIR types and functions in which:

- ownership is explicit: retain and release of RC values, `Free` of native classes, `using` and `FreeAndNil` already lowered (NC-002 as amended);
- exception regions are structured (try, filter, catch, finally, fault), so that LNIR and the backend can choose the Windows SEH lowering (Plan §16, item 9; the M4A spike);
- generic code is either specialized or marked as a template with its specialization requirements (NC-005);
- each operation carries a source span and debug scope.

## 8. Incremental compilation

`DependencyFingerprint` hashes the module's public surface and each document's content, so that dependents are rebuilt only when a surface they use changes (Plan §16, item 13, stays open).

## 9. Open points

- Plan §16, item 15: the exact API, version negotiation and capability model; this draft is the starting point.
- Plan §16, items 4 and 16: the `.nlib` schema that `ExportSurface` feeds.
- Plan §16, item 18: cross-language type mappings and adapters.
- Plan §16, item 13: incremental-compilation granularity.
- The HNIR schema itself: its first form is `src\core\NativeCompiler.HNIR`.

## 10. First implementation

`src\core\NativeCompiler.FrontendContract` implements a subset of section 2, enough for the M2A acceptance tests:

- `ILanguageFrontend.Compile(SourceModule, FrontendOptions)`. There are no imports, `ExportSurface` or `DependencyFingerprint` yet; they come with `.nlib` (M9).
- `FrontendOptions` holds only what any language's build has; section 2's `LanguageOptions` are the frontend's own properties, which its driver sets (`CSharpFrontend.References`, `NoWarn`, `Nullable`, `EmitModule`, `Modules`, `Core`; `Documents\architecture\native-compiler-platform-driver-draft.md`, its slice 2 in section 4). `FrontendResult.Ended` says that the frontend wrote the module where an option of its own says, which ends the build.
- The change that added the target description moved the last C#-shaped fields onto the C# frontend:
  - `FrontendOptions.SharedCore` and `WholeCore` are now `CSharpFrontend.SharedCore` and `WholeCore`. The platform keeps its own `DriverOptions.SharedCore` and `WholeCore` (`BuildRequest.SharedCore`, `BuildTarget.RuntimeImage`), which decide how it links. `ncs` sets both from one option.
  - `SourceModule.Resources` and `Declarations` are now `CSharpFrontend.Resources` and `Declarations`; `SourceModule` holds the module's name and documents. `SourceResource` and the platform's `ResourceFiles`, which read `.resx` files, stay where they are: they are neutral, and only C# uses them yet.
  - `FrontendResult.ProgramFunctions` is gone. The functions made from the whole program are the module's own list, `Module.WholeProgram`, which the C# frontend fills and the join unions. The driver keeps them for a client of a runtime's DLL (its pruning roots, `BackendOptions.ProgramFunctions`).
- The target (section 2.1): `TargetDescription` and `FrontendOptions.Target`, Windows x64 by default. The driver passes `TargetDescription.WindowsX64`, and its triple to the backend. Native C# refuses any other target with NC0003, and records `options.Target.AbiVersion` as its result's ABI version.
- The version (section 3.1): `Verifier.PlatformContract` is 1.0 while the platform is in development.
- The capabilities (section 3.2): the six language features are `Capabilities` constants and in `Verifier.PlatformCapabilities`. The verifier marks each where a module uses it. Native C# requires `classes.virtual-constructors` and `interfaces.com`.
- Native Pascal (TO-DO-PAS "Native Pascal: The Frontend Contract 2.0's Target and Capabilities"): `PascalFrontend` requires the six, and each module it makes, a program's or a unit's `.nlib` code, declares one only where its HNIR uses it (`Lowerer.WithLanguageCapabilities`). It refuses a target other than Windows x64 with NP0006, in Native C#'s form, since dcc64 takes no target and has no words for one, and it records `options.Target.AbiVersion` in its `.nlib`s and its result.
- The platform's helper library: `NativeRegions` and `NativeDiagnostics` (namespace `System`), which the platform's stage runner and command line use, are `src\core\NativeCompiler.Helpers`'s, not the C# frontend's `NativeCSharp.Helpers`'s. No project of the platform references a project under `src\frontends`; `tests\FrontendContract`'s guard checks this with no exemption. The C# frontend binds `NativeCompiler.Helpers.dll` as metadata beside `NativeCSharp.Helpers.dll` and lowers the two classes' methods itself (`CSharpFrontend.PlatformHelpers`), natively too. The core's cache key hashes it with the other references, and the native builds of `ncs` (SelfHost) and `npas` (PascalNative) leave its source out. SelfHost and `tests\SelfHost\layout.sh` put the DLL beside a native `ncs`.
- Native libraries (the driver draft, its slice 4 in section 4): the platform reads each `.nlib` given once (`LibrarySet`, `NlibLibrary` in `NativeCompiler.Modules`, which the contract now references) and refuses what is no language's (a file not found or not read, the container's refusals, capabilities the platform lacks, two libraries of one name from one module). `FrontendOptions.Libraries` keeps the paths; `FrontendOptions.ReadLibraries` holds the libraries read and taken. A frontend that implements `ILibraryWording` words the platform's refusals with its own code (`Refused(LibraryRefusal)`), and the build ends before it runs; one that does not reads its libraries by path as before, and `NlibReader.Open` serves it the files the platform read.
- The join (`Documents\architecture\native-compiler-platform-driver-draft.md`, its slice 5 in section 4): `FrontendResult.Join` lists the libraries' code the platform joins after the module (`NlibJoinPart`s), in the driver's `join` stage, and `FrontendResult.WholeProgram` the functions it merges rather than compares. `ILibraryWording.Conflicting(NlibJoinConflict)` words a conflict in the language's code; without it the platform says NCP1009. A module with parts to join is checked once joined (`FrontendHost.Check`), not alone. C# hands the core's and its libraries' code as `Join` since the driver draft's slice 7 (8c1ed1aa), and names no `WholeProgram`, since each code lists its own (`Module.WholeProgram`; `pascal-csharp-across-draft.md`, section 8.10); Pascal hands its units' code as `Join` since 960678ff.
- Provenance (rule 6): the module records its language (`Module.SourceLanguage`), each function the language of the code it was lowered from where that is another (`Function.Language`, which the join sets on a part's functions and the specializer gives a specialization from its template; `native-debug-info-v1-draft.md`, section 4.1, 5a76325f), and each node its span. Classes, structs, interfaces and globals keep their module's language for now (that draft's section 11), so rule 6 is built for functions and spans, not for every entity.
- `FrontendHost.CheckLoadable` applies section 3 before a frontend runs. NCP0001 rejects an incompatible contract version, and NCP0002 a required capability the platform lacks.
- `FrontendHost.Compile` runs a loadable frontend and then checks its module. It reports NCP0001 if the module's contract differs from the frontend's, NCP0002 for a capability the frontend did not declare, and every HNIR verifier error under its own code.
- `src\frontends\csharp\NativeCSharp.Frontend` is the first frontend. It binds with Roslyn and lowers a subset (static methods over `int`, `long`, `bool` and `double`, with locals, `if`, `while`, `for`, `return`, arithmetic, comparisons, calls and numeric conversions) and reports anything else as NC0001 at its span (rule 5). It sets the module's entry point, which the verifier checks (NCP0017).
- `tests\FrontendContract` checks these behaviors. It lowers a small program to HNIR that verifies, refuses a construct outside the subset, reports a C# error as Roslyn's diagnostic, and rejects frontends with a newer major contract or an unknown capability without running them. It also checks the fields that moved onto the C# frontend, the default target and C#'s refusal of another, and the guard over the platform's references. Its section 22 checks that Pascal's modules declare each of the six only where they use it. `tests\IRVerifier` checks each new capability's NCP0002.
