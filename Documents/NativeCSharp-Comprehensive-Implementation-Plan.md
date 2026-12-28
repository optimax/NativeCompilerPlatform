# Native Compiler Platform — Comprehensive Architecture and Implementation Plan

**Status:** Consolidated project baseline and proposed execution plan  
**Prepared:** 2026-10-13; **updated:** 2026-10-14 (NC-010 approval); 2026-10-30 (consistency review: corrections, clarifications and new open items; then the user's decision that `using` frees, amending NC-002, with `FreeAndNil` returned to undecided and later adopted in generic form; items 1, 10, 20 to 24 decided; the design session's archives committed, with the first Windows results; 2026-11-06 (the work since 2026-11-03 recorded in §13, and §1, §11, §13.1, §16 and §18 brought to the present); 2026-11-17 (the header, §1's last paragraph, §13's milestones and §16's items 15, 17, 18 and 19 brought to the present, from the audit's section 9.1)  
**Primary target:** Windows x64, PE/COFF  
**Compiler implementation language:** C# (eventually self-hosted)  
**Backend:** LLVM; initially `lld-link` for linking  
**Runtime:** Native, without CoreCLR, garbage collection, JIT, or required .NET libraries  
**Source-language goal:** Native C# first (Roslyn-derived), then Native Pascal (Delphi 13, its own parser), both through the shared platform; further frontends later

> **Authority and interpretation.** This document consolidates decisions from the design session. Sections marked **Approved** record decisions already accepted. Items marked **Proposed**, **Open**, **Deferred**, or **Validation gate** are *not* approved merely by appearing here. Where a later approved decision conflicts with an earlier one, the later decision governs. In particular, NC-007 Revision 2 explicitly amends the NC-004 string/array reference layout, and the user's decision of 2026-10-30 amends NC-002 so that `using` frees its resource (§2.2). Approved NC-010 generalizes the compiler platform to multiple source languages without changing the Native C# bootstrap priority. The initial NC-007 proposal involving .NET reference assemblies was rejected and is superseded.
>
> **Status vocabulary.** **Approved**: binding. **Approved, amended**: binding as amended by the cited later decision. **Agreed architectural direction**: binding as a direction (invariants 8 and 9 rest on it), while its detailed design still needs approval before it is treated as a rule (confirmed by the user, 2026-10-30). **Proposed**, **Open**, **Deferred**, **Validation gate**: not binding. **Rejected/superseded**: not part of the design.
>
> **Source records.** The original NC specification texts are not in the repository. The decision records in `Documents/decisions/` were reconstructed from this plan on 2026-10-30 (Appendix B); where a record and this plan disagree, this plan governs.
>
> **Earlier draft.** `Native-CSharp-Technical-Design.md` (draft v0.1) predates these decisions. Where it conflicts with this plan, this plan governs; that draft's §0 lists each conflict. It remains the only description of the RAD component framework, GUI and IDE scope, which is deferred until after the first usable compiler (§16, item 20).

---

## 1. Executive summary

The Native Compiler Platform is a multilingual native compilation architecture whose first language, Native C#, is a compiled systems/application language that retains C# syntax and much of its semantics while producing directly executable native code. It uses native classes with deterministic, explicit destruction; reference-counted strings, arrays, delegates, and boxed values; compile-time specialized generics; native exception handling; and a native runtime. It does **not** require the CLR, CoreCLR, a JIT, a garbage collector, or CLI metadata for ordinary native execution.

The compiler itself will be written in C# and bootstrapped in stages. Microsoft C#/.NET 10 is permitted **only as the temporary Stage 0 build environment**. The final compiler is a native executable and must be capable of compiling its own source. LLVM is a native code-generation dependency, not a .NET dependency.

Rather than implementing the C# grammar and semantics from scratch, the compiler will reuse and adapt **Roslyn source code**: first the lexer/parser/syntax infrastructure, then as much of its symbol, binding, and semantic infrastructure as practical. A versioned, minimally patched upstream Roslyn snapshot will be maintained. Roslyn's IL/CLR-oriented emit path is replaced with a stable Native C# semantic representation, native intermediate representation (NIR), ownership lowering, and LLVM.

**NC-010 (approved)** adds independent language frontends, a language-neutral intermediate representation, multilingual native metadata, a shared runtime with language adapters, and a defined initial cross-language ABI subset. Native C# remains the first implemented frontend and the compiler self-hosting language; Object Pascal is a planned future frontend, not a committed initial implementation.

Since 2026-11-04 the Native C# compiler, `ncs`, compiles itself: built natively from its own source and the Roslyn source it reaches, it runs without .NET and rebuilds itself to a fixed point (§11, §13). Native modules (`.nlib`, M9), freeing the compiler's own object graphs (M10), a versioned object ABI with DLLs (M11) and a Roslyn upgrade rehearsal (M14) followed; the clean-machine test (M13) remains. Native Pascal, a frontend of its own (M15), is in `main`, and C# and Pascal programs use each other's libraries in part (M16; §13). The early C11 runtime proof of concept and M4A EH spike with which the project began were retired on 2026-12-13 (user decision (d), `DONE.md`; original runtime prototype archive kept in `Archives\NativeCSharp.RuntimePrototype.zip` and both folders preserved in git history, §11.3).

### 1.1 Non-negotiable project invariants

1. The shipped compiler and compiled applications do not require .NET, CoreCLR, Roslyn managed binaries, or a JIT.
2. Native classes are the default `class` representation; ordinary class references are non-owning.
3. `new` allocates native class objects; their destruction is explicit and deterministic.
4. Strings and arrays are reference-counted, with typed references pointing to a **common object header**.
5. A universal pointer-sized `object` reference can refer to native classes, strings, arrays, delegates, and boxes; its lifetime behavior is type-directed.
6. The language's generic types/methods are specialized at compile time, with stable runtime identities.
7. Native exceptions use platform-supported stack unwinding and compiler-inserted cleanup.
8. The compiler frontend is based on portable **Roslyn source**, synchronized with upstream releases through a controlled process.
9. A stable native semantic/NIR boundary isolates upstream Roslyn changes from backend implementation.
10. ABI and language compatibility claims must be supported by executable conformance tests, not merely successful parsing.
11. Language frontends are independent; the shared core, HNIR/LNIR, optimization, and LLVM backend do not depend on Roslyn or any specific source-language AST.
12. Source-language type identity, canonical runtime representation, and binary ABI identity are distinct concepts.
13. Multilingual `.nlib` metadata and cross-language ABI contracts are versioned; interoperability is opt-in and validated.
14. Native C# self-hosting remains on the critical path; the Object Pascal frontend is a later, independently gated workstream.

---

## 2. Decision register and approval status

| Specification | Status | Binding decision |
|---|---|---|
| **NC-001** | **Approved** | Native classes by default, pointer-sized references, native VMT/RTTI; no GC header. |
| **NC-002** | **Approved, amended** | Explicit class destruction; non-owning ordinary class references; `Object.Free`. **`using` frees its native class resource**, and **`FreeAndNil<T>`** clears a variable and frees its object, per the amendments of 2026-10-30 (§2.2). |
| **NC-003** | **Approved** | C# constructors, deterministic virtual destructor chain, partial-construction cleanup, fatal escaping destructor exceptions. |
| **NC-003.1** | **Approved, amended** | Debug allocation registry, pre-dereference checks, poisoning, quarantine, double-free/use-after-free diagnostics. **The registry is a build with `--trace`**, its checks before each use of a class object or counted object, per the amendment of 2026-11-16 (`Documents\decisions\NC-003.1-amendment-trace.md`). |
| **NC-004** | **Approved, amended** | Native primitives, structs, RC strings/arrays, interfaces, delegates, ABI/RTTI, managed value operations. **String and array references now point to the common object header**, per NC-007 Rev. 2. |
| **NC-005** | **Approved** | Native generic specialization, distinct logical type identity, generic virtual dispatch, `.nlib` templates and caches. |
| **NC-006** | **Approved, amended** | Native synchronous exceptions, Windows x64 unwind metadata/funclets, deterministic cleanup, cross-module ABI rules. **An access violation in an image's own code is the module's failure exception**, under exact tables and asynchronous regions, per the amendment of 2026-11-30 (`Documents\decisions\NC-006-amendment-faults.md`). |
| **NC-007 Rev. 1** | **Rejected/superseded** | CLR reference-assembly-based RTL exposure is not part of the design. |
| **NC-007 Rev. 2 (.1–.15)** | **Approved** | Common object header, universal `object`, polymorphic ownership, RC boxing, fat interfaces, native RTL, ABI validation. |
| **NC-008.1** | **Approved** | C# Stage 0 → native Stage 1 → self-hosted Stage 2 bootstrap. |
| **NC-008.19–.25** | **Agreed architectural direction** | Versioned Roslyn source fork, minimal upstream changes, stable semantic IR, synchronization and self-hosting tests. |
| **NC-008.2–.18** | **Proposed; not blanket-approved** | Initial detailed compiler architecture; its handwritten parser/binder proposals are superseded by the accepted Roslyn reuse direction. Remaining NIR/LLVM/build ideas require confirmation as implementation details. |
| **NC-009.1–.10** | **Approved** | Roslyn source portability program, native dependencies, ownership, metadata adapters, feasibility gates. |
| **NC-010.1–.10** | **Approved** | Independent language frontends; language-neutral NIR; three-layer type model; versioned frontend contract; multilingual `.nlib`; shared runtime plus adapters; constrained cross-language ABI; C# first and self-hosting; Pascal source/dialect study; interoperability tests. |
| **C11 runtime prototype** | **Completed proof of concept** | Illustrative runtime mechanisms tested on Linux and Windows x64 (§11), not production ABI or native compiler. |

### 2.1 Explicit amendments to NC-004

- **String references:** previously direct UTF-16 payload pointers; now pointer to a common object header at offset zero. UTF-16 data resides at a type-specific payload offset.
- **Array references:** previously direct element-storage pointers; now pointer to a common object header. Element storage resides at a type-specific offset.
- **All heap objects:** start with a TypeDescriptor/VMT pointer, including native classes, strings, arrays, boxes, and delegates.
- **`object` values:** pointer-sized with runtime-type-directed retain/release on copy/finalization; this differs from ordinary non-owning class-typed slots.
- **Interfaces:** remain fat references `(object pointer, interface dispatch pointer)`, with polymorphic lifetime operations on the underlying object.
- **Boxing:** produces a reference-counted heap object with a common header and concrete type identity.
- **Native destruction:** `Object.Free` is restricted to explicitly destructible native class objects, not RC strings/arrays/boxes.

All unaffected NC-004 provisions remain in force. The exact field offsets beyond the initial pointer, padding, flags, and calling conventions remain **unfrozen ABI details**.

### 2.2 Explicit amendments to NC-002

User decision of 2026-10-30 (TO-DO item "Remarks About Initial Documents"):

- **`using` frees.** A `using` statement or declaration has the semantics of `try { … } finally { o.Free(); }` for its resource, so that `using` never leaks a native class object. This replaces "`using` continues to mean `IDisposable`, not automatic native class ownership". The mechanism is specified in §4.7.
- **The `using` mechanism** (§4.7), accepted by the user the same day: `Dispose` runs before `Free` when the type implements `IDisposable`; a native class need not implement `IDisposable` to be a `using` resource; `using` frees its resource even when something else still references it, since writing `using` asserts ownership, and the compiler warns when a `using` variable escapes its scope.
- **`FreeAndNil` is generic.** Earlier versions of this plan listed `FreeAndNil(ref instance)` as approved with NC-002, but the user had not decided it. On the same day the user adopted it in the form §4.7 specifies: `FreeAndNil<T>(ref T? instance) where T : class`, supplied as `Object.FreeAndNil(ref p)` (§16, item 24).

Ordinary class references remain non-owning, and nothing else is freed automatically.

---

## 3. Language model and compatibility contract

### 3.1 Compatibility goals

- Preserve standard C# syntax and mainstream language semantics wherever possible.
- Reuse Roslyn's canonical syntax/parser implementation and, subject to feasibility, its symbol/binding/type-checking implementation.
- Explicitly document divergences introduced by native object lifetimes, RC containers, native ABI, and native runtime limitations.
- Version **C# compatibility** independently from **Native C# language/runtime extensions** and **object ABI**.
- Do not equate a syntax node being accepted with the corresponding feature being fully implemented.

### 3.2 Deliberate differences from CLR C#

| Area | Native C# behavior |
|---|---|
| Classes | Native allocation, non-owning ordinary references, explicit destruction. |
| `using` | Disposes (when the type implements `IDisposable`) and then frees a native class resource; native classes need not implement `IDisposable` to be used this way (§4.7). |
| Destructor syntax | `~ClassName()` is a deterministic native destructor, not a CLR finalizer. |
| Strings | Immutable UTF-16 reference-counted heap objects. |
| Arrays | Reference-counted shared mutable storage; full covariance deferred. |
| `object` | Pointer-sized polymorphic slot; runtime type controls retain/release. |
| Interfaces | Fat references with dispatch and polymorphic lifetime semantics. |
| Boxing | Native RC boxes; runtime type identity and unboxing checks. |
| Generics | Compile-time specialization, not CLR generic instantiation. |
| Static initialization | At program start, in source order, before `Main` (Delphi's unit initialization), not at a class's first use; C#'s timing is a build switch, `DriverOptions.InitializeOnFirstUse` (2026-10-31), which the Roslyn parser needs. (User decision, 2026-10-30.) |
| Exceptions | Native Windows x64 unwinding, not CLR exception machinery. |
| Reflection | Native RTTI; no general CLR reflection dependency. |
| RC cycles | May leak initially; cycle breaking/diagnostics needed. |

### 3.3 Initial language support versus long-term goals

A self-hosting subset must eventually include classes, structs, enums, interfaces, inheritance, virtual calls, constructors, strings, arrays, basic generics, delegates, control flow, exceptions, and the collection APIs actually used by the selected Roslyn source. Reflection, `dynamic`, async/await, iterators, LINQ, lambdas, and advanced patterns may be deferred **only if the selected compiler source and its compatibility libraries can build without them**. This is a dependency-driven restriction, not an assumption that current Roslyn source avoids those features.

Preliminary expectation, to be confirmed by the WS-C audit: Roslyn's compiler source uses lambdas, LINQ, iterators, pattern matching, tuples and `Span<T>`-based code throughout. Plan for these as likely critical-path features of the self-hosting subset rather than as deferrable ones.

---

## 4. Runtime object model — NC-001, NC-004, NC-007

### 4.1 Common header

Every heap object begins with a native pointer to its TypeDescriptor/VMT at offset zero. On Windows x64, the first word is eight bytes. The descriptor identifies runtime kind, inheritance, interfaces, generic specialization, ABI information, and lifetime callbacks.

Illustrative layouts (not yet ABI-frozen):

```text
Native class:  [TypeDescriptor*][instance fields...]
String:        [TypeDescriptor*][atomic RC][length/flags][UTF-16 payload][NUL]
Array<T>:      [TypeDescriptor*][atomic RC][length/flags][T elements...]
Box<T>:        [TypeDescriptor*][atomic RC][T payload]
Delegate:      [TypeDescriptor*][atomic RC][invocation metadata][target/closure...]
```

Typed string/array references and `object` references point to the **start of the object**, not to payload storage. Interop obtains a separately calculated, pinned/borrowed payload pointer valid for the call duration.

### 4.2 Ownership matrix

| Static slot / dynamic value | Representation | Copy behavior | End-of-lifetime behavior |
|---|---|---|---|
| Native class `Person` | One pointer | Copy pointer | No automatic `Free`, except for a `using` resource (§4.7) |
| `string` | One pointer | Retain | Release |
| `T[]` | One pointer | Retain | Release; finalize managed elements at zero |
| `object` → native class | One pointer | Dynamic retain is no-op | Dynamic release is no-op |
| `object` → string/array/box | One pointer | Dynamic retain | Dynamic release |
| Interface | Object pointer + dispatch pointer | Dynamic retain underlying object | Dynamic release underlying object |
| Delegate | One pointer | Retain | Release; ownership of closure state and of a native class target is open (§16, item 7) |
| Managed struct | Inline value | Generated field-wise copy that retains each RC field, recursing into nested structs; RC payloads are shared, not duplicated | Generated release of each RC field |
| Boxed value | One pointer | Retain box | Release box and finalize payload |
| Arena-owned compiler object | Native object pointer | Non-owning reference | Arena contract governs reclamation/finalization |

**Crucial:** Polymorphic `object` references do **not** keep native class objects alive. Explicit destruction can leave dangling `object` and interface references. Debug registry checks are required before dereference.

### 4.3 Type descriptors and runtime operations

Conceptual operations:

```text
NC_AllocateObject, NC_DestroyObject
NC_Retain, NC_Release
NC_AllocateString, NC_AllocateArray, NC_AllocateBox
NC_GetTypeDescriptor, NC_IsInstanceOf, NC_DynamicCast, NC_GetInterface
NC_CopyManaged, NC_MoveManaged, NC_FinalizeManaged
```

A descriptor must carry enough information to implement retain/release/destroy policies, type tests, interface dispatch, virtual methods, generic specialization identity, and managed-field cleanup. The production ABI must specify descriptor size/alignment, initialization, cross-module identity, callback calling conventions, and allocator ownership.

### 4.4 Strings

- Immutable UTF-16 with a terminating NUL for convenient interop.
- Atomic reference count; immortal/static literals are supported.
- Null is distinct from empty.
- Native `string` is object-header-addressed, not a direct `char*`.
- String comparison, hashing, slicing/substring, encoding, and marshaling contracts must be specified and tested.

### 4.5 Arrays

- `T[]` is a reference-counted heap object with shared mutable element storage.
- Assignment shares storage; mutations are visible through aliases.
- Element lifetime operations are specialized for `T`.
- Arrays of native class references do not own the referenced classes.
- `object[]` retains/releases dynamically managed elements.
- RC self-cycles and mutual cycles can leak.
- Full C# array covariance and runtime store checks are deferred, with documented compatibility limitations.

### 4.6 Boxing and interfaces

- Boxing allocates a new RC object containing a copied value and native RTTI.
- Unboxing checks the concrete boxed type and copies according to value semantics.
- Multiple `object` aliases to one box preserve reference identity.
- Interfaces are fat references; conversions preserve underlying object identity without wrappers.
- Generic/interface dispatch must use stable specialization-aware type descriptors.

### 4.7 Destruction and debugging

- `Object.Free(Object? instance)` is null-safe, invokes the virtual derived-to-base destructor chain, and deallocates the native object.
- `Object.FreeAndNil(ref instance)` clears the specified variable, then frees the object it held; other aliases are not cleared (NC-002 as amended, §2.2). It is generic, `FreeAndNil<T>(ref T? instance) where T : class`, with `T` inferred at the call (see the implementation notes below).
- `using` frees its native class resource (NC-002 as amended, §2.2); see **`using`** below.
- Failed constructors clean up initialized subobjects/managed fields and rethrow.
- Escaping destructor exceptions are fatal in the initial model.
- Debug registry states: Allocated → Destroying → Freed; validate registry **before** reading an object's header; poison VMT with `0xDEADDEADDEADDEAD` and optionally quarantine allocations.
- Release builds use fast allocation/deallocation and cannot promise detection of dangling references.

**`using`** (NC-002 as amended, §2.2). Every form of `using` has the semantics of `try { … } finally { o.Free(); }` for a native class resource: `using (var o = …)`, `using var o = …;`, `using (expression)`, and several resources in one statement, which are freed in reverse order. The compiler lowers each resource so that it is freed on every exit from the scope, normal or exceptional, including when the body or `Dispose` throws:

```text
var o = <resource>;      // a constructor that throws frees its partial object (NC-003)
try
{
    <body>
}
finally
{
    try { if (o != null) ((IDisposable)o).Dispose(); }   // only when the type implements IDisposable
    finally { Object.Free(o); }                          // null-safe
}
```

- `Dispose` runs first when the type implements `IDisposable`, so C# code that relies on it keeps working. A native class need not implement `IDisposable` to be a `using` resource; this is a Native C# extension, which Stage 0 rejects (§9.3).
- The `using` variable is read-only, and in the expression form the value is captured when the statement starts, so the object freed is always the object acquired.
- Only native class objects are freed. A value-type resource is disposed and then finalized at scope exit as before; a reference-counted resource (box, delegate, string, array) is disposed and then released as usual. A resource typed `object` or as an interface is freed only when it refers to a native class object at run time.
- Writing `using` asserts that the scope owns the resource. Any other reference to it dangles after the scope, as after any explicit `Free`, and the debug registry detects its use (NC-003.1). The compiler warns when a `using` variable escapes the scope, by being returned, stored in a field or collection, or captured by a lambda that outlives the scope.

**Implementation notes (open; not part of the approved NC-002 text):**

- `FreeAndNil` is generic because C# `ref` parameters are invariant: a `ref Object` parameter would not accept a `ref Person` argument (error CS1503 with the .NET 10 SDK). C# also rejects properties (CS0206), read-only fields (CS0199 for static ones, CS0192 for instance ones), `using` variables (CS1657) and value types (CS0452) as its argument; `using` therefore calls `Free`, and its variable leaves scope anyway. The order is Delphi's: clear the variable, then free, so the destructor never reaches the object through that variable. Interface-typed variables work: the specialization clears both words of the fat reference. It is not atomic; threads sharing a field need their own locking.
- A parameter typed `Object?` also accepts strings, arrays, interfaces and, by boxing, value types. Enforcing the restriction to destructible native class objects needs a compile-time diagnostic where the static type shows the violation, and a descriptor-kind check at run time for `object`-typed arguments.
- `Free` need not be a member of `System.Object` to be written `Object.Free(o)`: C# 14 extension members supply both `Object.Free(o)` and the null-safe `o.Free()` from ordinary static classes (checked with the .NET 10 SDK on 2026-10-30). This also lets the compiler's own source call `Free` in Stage 0 (§9.3).

### 4.8 Open lifetime-design risks

1. Dynamic retain/release requires a valid object pointer; debug checks mitigate but cannot fully prevent ABA/address reuse.
2. An `object` containing a native class is non-owning even when stored in an RC array, so container lifetime does not guarantee referent lifetime.
3. RC cycles leak without explicit breaking or a later optional cycle detector.
4. Concurrency must define atomic RC ordering and last-release synchronization; atomics do not prevent all use-after-free races.
5. Roslyn-derived code assumes managed object graphs remain reachable. For example, Roslyn's red syntax nodes hold parent pointers and lazily cache their children, so a syntax tree is a cyclic graph with no single owner of each node. Arenas and explicit RC ownership need empirical validation.
6. C# code written for a garbage collector leaks under these rules: every object created with `new` and neither freed nor held by `using` leaks. `using` covers scoped objects (§4.7); porting guidance and diagnostics are needed for the rest.

---

## 5. Constructors, destructors, values, and ABI

### 5.1 Construction/destruction — NC-003

- Support standard C# constructors, `this(...)`, `base(...)`, field initializers, and C#-compatible virtual dispatch behavior during construction.
- Each native class has a generated virtual destructor chain, even if no explicit destructor body is written.
- Destruction runs derived-to-base and finalizes managed fields at the appropriate stage.
- Constructor failure triggers safe partial cleanup and propagates the original exception.
- Do not silently implement a GC finalizer in place of native destruction.

### 5.2 Value types — NC-004

- Preserve C# primitive widths, 16-byte `decimal`, UTF-16 `char`, inline structs, and deterministic native layout.
- Generate copy/move/finalize operations for structs containing RC fields.
- Explicit layout/packing for interop; overlapping managed references are prohibited.
- Preserve Windows x64 ABI and COM ABI as distinct boundaries from the internal Native C# ABI.

### 5.3 ABI validation before freeze

Test layout, alignment, VMT pointer placement, RTTI, interface fat pointers, generic specialization descriptors, field offsets, inter-module allocator ownership, and calling conventions on actual Windows x64 toolchains. **Do not freeze the ABI on the basis of Linux-only prototype tests.**

---

## 6. Generics — NC-005

- C# generic syntax and constraints; compile-time monomorphization of types and methods.
- Distinct logical runtime identity, layouts, VMT/RTTI, and static state for each closed specialization.
- Generic virtual methods use descriptor-based dispatch and specialization machinery.
- Specialized copy/move/finalize operations for `T` and compound types.
- Generic templates may cross native module boundaries through versioned NIR templates in `.nlib` packages.
- DLL exports use concrete specializations or ABI-stable abstraction layers.
- Cache instantiated generic code; detect runaway recursion/specialization.
- Physical machine-code sharing is allowed only if it preserves distinct logical identities and ABI semantics.
- Start with closed-world executables; add cross-module generic templates later.

---

## 7. Exceptions and unwinding — NC-006

- Support synchronous `throw`, typed `catch`, filters, `finally`, and `throw;` identity-preserving rethrow.
- Exception objects have runtime-owned active lifetimes; explicit retention is required to keep an exception beyond its active handling context.
- On Windows x64, generate `.pdata`/`.xdata` and appropriate native language-specific handlers/LLVM funclets.
- Compiler-managed cleanup must execute on all exceptional edges, including partially constructed objects and managed locals.
- Define cross-module exception ABI and disallow exceptions escaping into foreign ABIs unless bridged.
- Treat hardware faults as fatal initially, not general C# catchable exceptions.
- Emit native stack traces and PDB/CodeView debug information.
- C# exception filters run during the first (search) pass, before inner `finally` blocks execute. The chosen personality routine must support this two-phase behavior; MSVC C++ exception handling (`__CxxFrameHandler3`/`4`) has no filter concept, which constrains §16, item 9.
- **Early feasibility gate (milestone M4A, §13):** demonstrate a custom Windows x64 LLVM EH proof of concept with correct `finally`, RC cleanup, and rethrow before expanding the language surface. *Spike done 2026-10-30 (`prototypes/NativeCompiler.EHSpike`, §13).*

---

## 8. Roslyn-derived compiler architecture — NC-008/NC-009

### 8.1 Frontend strategy

Use a pinned, minimally patched Roslyn source snapshot. Prioritize:

1. Lexer, parser, syntax nodes, trivia, diagnostics, language-version switches.
2. Symbols, declaration collection, binder, overload resolution, type inference, generic constraints, semantic analysis.
3. Selective Roslyn lowering for complex language constructs where semantically useful.
4. **Replace** IL/CLI emission with Native C# semantic IR → HNIR → LNIR → LLVM.

Roslyn's syntax and bound-node source generation must be retained or reproducibly materialized from pinned generated files. Do not build a parallel handwritten C# grammar unless the portability feasibility gate demonstrably fails and a new decision is approved.

### 8.2 Compiler pipeline

```text
C# / Native C# source files
   → Roslyn-derived lexer/parser and syntax trees
   → Roslyn-derived declarations/symbols/binder/semantic analysis
   → Native semantic adaptation (ownership, native types, ABI, destruction)
   → Stable Native Semantic IR boundary (C# frontend-local; isolates Roslyn)
   → HNIR (typed high-level operations; language-neutral frontend contract, §8A.3)
   → LNIR (CFG/SSA, block parameters, explicit cleanup/EH edges)
   → Generic specialization / optimizations / ownership verification
   → LLVM IR and optimization
   → COFF .obj
   → lld-link + native RTL + native libraries
   → PE executable or DLL
```

**As built** (2026-11-01): [`architecture/compiler-pipeline.svg`](architecture/compiler-pipeline.svg) draws the stages the Stage 0 compiler runs today: Roslyn's parse and bind, the Native C# frontend lowering to HNIR, the HNIR verifier, the specializer, lifetime lowering to LNIR, the LLVM backend and `lld-link`. The frontend lowers Roslyn's semantic model to HNIR directly; the separate Native Semantic IR above is not built yet, and specialization runs on HNIR, before LNIR.

**Design nuance:** the stable semantic IR boundary is agreed. The precise division between Roslyn's bound trees, selective Roslyn lowering, HNIR, and LNIR remains a detailed implementation choice. It should be fixed only after binder/lowering portability experiments.

**Relationship to NC-010:** the pipeline has two stable boundaries with different purposes. The Native Semantic IR is internal to the C# frontend and isolates upstream Roslyn changes (invariant 9). HNIR is the language-neutral contract that every frontend produces and the backend consumes (§8A.3–8A.4). Nothing in the Native Semantic IR may become a backend requirement unless it is expressible in language-neutral HNIR.

### 8.3 Semantic boundary and NIR

The Native Semantic IR is local to the C# frontend (§8A.1). It must normalize source-level semantics into stable operations, which the frontend then lowers into language-neutral HNIR, and identify:

- Concrete type identities, conversions, operators, overload resolutions.
- Object construction and destruction.
- Virtual/interface/delegate calls.
- Managed ownership transfer, retain/release, copy/move/finalize.
- Runtime type tests, boxing/unboxing, generic specializations.
- Structured exception regions and source locations.

HNIR represents higher-level typed constructs. LNIR represents basic blocks, SSA values (block parameters preferred), memory operations, explicit ownership actions, and normal/exceptional edges. Each representation requires a verifier. The LLVM backend must never need to reinterpret unbound syntax.

### 8.4 Roslyn source portability dependencies

Inventory actual transitive dependencies at a pinned revision, including:

- `System.Collections.Immutable`, generic collections, LINQ and text utilities.
- Threading, atomics, cancellation, synchronization.
- File I/O, streams, process/environment services.
- Reflection and compiler attributes.
- CLI metadata reading (`System.Reflection.Metadata` or equivalents).
- Generated syntax/bound-node sources and generators.
- Language features used **inside Roslyn itself**.
- Facilities that assume a garbage collector, wherever the audit finds them: weak references, `ConditionalWeakTable`, finalizers and `SafeHandle`, and object pools that rely on the collector to reclaim objects never returned to the pool.

Use native-compatible replacements, compatibility facades, or carefully isolated patches. The current dependency table is a **qualitative assessment**, not a completed source-level inventory.

### 8.5 Native metadata and modules

- Native modules contain public symbols, layouts, generic NIR templates, RTTI requirements, ABI versions, dependency identities, and exported native symbols.
- `.nlib` is our native package/metadata format, **not** a CLI assembly.
- A CLI metadata reader may be retained as an optional **input parser** without introducing CLR runtime dependence; this does not imply support for arbitrary .NET assembly execution.
- Distinguish source file, compilation unit, namespace, and binary module.
- Cross-module generic specialization and exceptions require stable ABI/version checks.

### 8.6 Upstream Roslyn synchronization

Maintain:

- Pinned Roslyn source revision/tag and provenance/license notices.
- Small, auditable patch series and compatibility adapters.
- Independent C# compatibility version, Native C# extension version, object ABI version, and self-hosting compiler baseline.
- Automated change reports for new syntax kinds, bound nodes, lowering patterns, runtime helpers, metadata requirements, and compiler-source dependencies.
- Conformance tests and native self-hosting checks before accepting upstream upgrades.

Roslyn's internal compiler representations are **not a stable public backend API**; do not couple LLVM emission directly to arbitrary upstream internal nodes.

---

## 8A. Multilanguage compiler platform — NC-010 (approved)

### 8A.1 Architectural principle and boundaries

The platform hosts **independent source-language frontends** over one shared native compilation infrastructure. Native C# is first; an Object Pascal frontend is planned only after its dialect, licensing, and source reuse strategy are evaluated. No Pascal frontend implementation is required to complete the initial C# self-hosting milestone.

```text
Native C# source                   Object Pascal source (future)
       |                                      |
Roslyn-derived C# frontend           Pascal frontend (TBD)
       |                                      |
C# semantic adaptation              Pascal semantic adaptation
       |                                      |
       +--------- versioned frontend contract +
                              |
             language-neutral HNIR -> LNIR
                              |
              shared ownership / EH / generic
                 lowering and optimization
                              |
                        LLVM -> COFF
                              |
              linker + shared native runtime
                              |
                      EXE / DLL / .nlib
```

The Roslyn-derived **semantic IR adapter** is frontend-local. It must not become the platform's universal type or symbol system. The shared IR must not expose Roslyn syntax nodes, bound nodes, or C#-specific `using`/property constructs as required backend primitives. Language-specific constructs lower into common operations while preserving their semantics.

### 8A.2 Three distinct type layers

| Layer | Purpose | Examples |
|---|---|---|
| **Source-language type** | Language-specific identity, overload resolution, visibility, implicit conversions, generic rules | C# `string`; Pascal `UnicodeString`; Pascal `set of` |
| **Canonical runtime type** | Shared runtime storage/ownership, type descriptor and dispatch operations | RC UTF-16 string object, native class object, boxed value |
| **ABI type** | Concrete size, alignment, calling convention, symbol/export contract, cross-module compatibility | Windows x64 pointer, record layout, interface pair |

Two source types must **not** be considered interchangeable simply because they have the same machine layout. Any cross-language conversion requires a declared semantic conversion or ABI adapter. The approved common object header applies to objects participating in the shared Native Compiler Platform object model; it does not silently redefine every external Pascal compiler's existing binary layout.

### 8A.3 Versioned frontend contract

Define a versioned interface and capability negotiation for:

1. Language identifier, dialect/version, target, and feature capabilities.
2. Source ingestion, parsing, diagnostics, and declaration discovery.
3. Module imports and native metadata resolution.
4. Source-type to canonical-runtime/ABI-type mappings.
5. Lowering of semantically validated declarations and bodies into shared HNIR.
6. Source spans, debug scopes, incremental dependency fingerprints, and exported declarations.
7. Explicit errors for unsupported source features and ABI conversions.

A minimal conceptual signature is `ILanguageFrontend.Compile(SourceModule, Options) -> FrontendResult`; **the exact API remains to be designed**. The backend consumes verified HNIR/LNIR, not frontend-private objects. Version compatibility is checked before loading or using frontend outputs.

### 8A.4 Language-neutral HNIR/LNIR

HNIR represents typed values, calls, memory, control flow, exceptions, generic specialization requirements, and lifetime effects. LNIR lowers these to explicit CFG/SSA, ownership, cleanup and EH edges, ready for LLVM. C# `using` and Pascal `try..finally`, for example, both lower to shared cleanup semantics without requiring identical source-level rules. Source-language-specific overload resolution and implicit conversions finish in the frontend.

The verifier must check types, ownership transfer, cleanup paths, valid control-flow edges, ABI calls, and cross-module type identity **without knowledge of which frontend produced the IR**. Every IR entity records source-language provenance for diagnostics and debugging without making the backend language-dependent.

### 8A.5 Multilingual `.nlib` format and interoperability

The native module format must support:

- Language ID, dialect and language version; module identity and ABI version.
- Public declarations, canonical runtime types, ABI layouts, calling conventions and symbol mangling.
- Type descriptors, class inheritance, interface maps, construction/destruction and ownership contracts.
- Generic specialization templates and feature/capability requirements.
- Language-specific metadata extensions without forcing other frontends to interpret them.
- Exception boundary rules, runtime adapters, dependency and compatibility hashes.

**Initial cross-language ABI subset:** ordinary scalar parameters/results, explicitly laid-out POD records, opaque handles, explicitly versioned native object pointers, and designated UTF-16 string adapter functions. More complex types (managed records, native generic instances, Pascal sets, closures/method pointers, variant records, dynamic arrays, exceptions across language boundaries) require separate conformance and ABI decisions. Shared runtime object identity does not automatically guarantee source-language compatibility.

Interoperability across DLL boundaries must use agreed allocator ownership, destructor responsibilities, type descriptors, and exception policies. Until exception interoperation is proven, language/foreign ABI boundaries must catch and translate errors rather than unwind across an unsupported boundary.

### 8A.6 Shared runtime with language adapters

Keep the approved core header, allocation, RTTI, dispatch, polymorphic ownership, and EH mechanisms. Add language-specific adapters for source-visible construction/destruction conventions, strings and dynamic arrays, managed records, interface lifetime rules, and exception mapping. **Do not assume Delphi and Free Pascal use identical semantics or layouts.**

**As decided (the user, 2026-11-16; the audit, `Documents\DevTools-Audit.md`, section 4.3):** the shared runtime is the kernel that HNIR and the backend give every language (strings, arrays, delegates, the object header, the class descriptor, allocation, dispatch and exceptions' unwinding), and above it two run-time libraries by design, each in its own language and idiom: the native core (.NET's types, in Native C#) and Native Pascal's run-time library (Delphi's RTL, in Native Pascal). Data or ported algorithms both need are generated from one source under one notice (the CORE-MATH ports, the Unicode tables); the two converge only where a program joining both languages would otherwise carry two copies of something large, case by case. A language's adapters are its frontend's lowering and its own library, not a layer over the other language's library.

### 8A.7 Object Pascal investigation and rollout

Before implementation, choose and document a target dialect (e.g., Delphi-compatible Object Pascal versus a specified Free Pascal mode), supported language version, expected compatibility level, and licensing constraints. Evaluate available compiler source such as Free Pascal for parser/semantic reuse; this is an investigation, **not** an approved choice of implementation. The Free Pascal compiler source is GPL-licensed (its run-time library uses a modified LGPL), so reusing it would bring GPL obligations to the Pascal frontend and possibly to the distributed compiler; licensing must be settled before any source is reused. Begin Pascal work only after the common frontend contract and shared IR have executable conformance tests. Avoid implementing two production frontends concurrently during C# bootstrap.

### 8A.8 NC-010 decision record

| Decision | Approved requirement |
|---|---|
| NC-010.1 | Independent language frontends |
| NC-010.2 | Language-neutral HNIR and LNIR |
| NC-010.3 | Distinct source, runtime, and ABI type layers |
| NC-010.4 | Versioned frontend contract |
| NC-010.5 | Multilingual native `.nlib` metadata |
| NC-010.6 | Shared runtime with language adapters |
| NC-010.7 | Initial restricted cross-language ABI subset |
| NC-010.8 | Native C# first and self-hosting language |
| NC-010.9 | Investigate Pascal compiler sources and dialects |
| NC-010.10 | Cross-language conformance tests before interoperability |

**Implementation status:** approved architecture; frontend contract, Pascal dialect, multilingual metadata schema, and interoperability details remain to be designed and tested.

---

## 9. Native C# bootstrap and self-hosting — NC-008.1

### 9.1 Approved stages

| Stage | Build environment | Output | Dependency rule |
|---|---|---|---|
| **Stage 0** | Microsoft C# compiler/.NET 10, temporary | Managed compiler with native LLVM backend | .NET allowed only here |
| **Stage 1** | Stage 0 compiling the compiler's own source | Native compiler executable | No CoreCLR/.NET at runtime |
| **Stage 2** | Stage 1 recompiling the same compiler source | Self-hosted native compiler | No CoreCLR/.NET at runtime or in native build execution |

The same compiler implementation is intended to serve all stages. Platform-dependent services are behind a narrow portability layer, not scattered through frontend logic.

### 9.2 Portable infrastructure

Provide native and managed bootstrap implementations for filesystem, console, process launching, environment, native library loading, memory arenas, and LLVM API bindings. LLVM C API may be called via P/Invoke in Stage 0 and native FFI in Stage 1/2. Avoid depending on managed third-party compiler wrappers.

### 9.3 Bootstrap source restrictions

The self-hostable C# subset must be defined **after inspecting the chosen Roslyn snapshot**. Its requirements are driven by real compiler source, not an aspirational minimal language. For any unsupported construct in that source, choose and document one of: implement it in Native C#, replace the dependency, isolate an adapter, or defer that Roslyn snapshot.

The same compiler source is compiled by two toolchains with different semantics: Microsoft C# against the .NET 10 class library in Stage 0, and the native compiler against the native core library in Stages 1 and 2. Source that must build in both:

- Cannot call members that exist only in the native core library. `System.Object` in .NET has no `Free`, but C# 14 extension members let a helper that both stages compile supply `Object.Free(o)` and `o.Free()` (in Stage 0, a no-op or a debug check; §4.7). Other native-only operations get the same treatment (decided: §16, item 22).
- Can use `using` to release scoped objects in both stages, as long as the resource type implements `IDisposable`, which Stage 0 requires (error CS1674 otherwise): Stage 0 disposes and its collector reclaims, while the native stages dispose and free.
- Must not rely on `~ClassName()` destructors, which Stage 0 compiles as CLR finalizers that run later, on the finalizer thread.
- Cannot show lifetime errors in Stage 0, where the garbage collector hides leaks and a no-op `Free` hides use-after-free. Lifetime correctness of the compiler is testable only from Stage 1 on.

### 9.4 Verification

- Stage 1 launches and runs without CoreCLR or managed assemblies.
- Stage 1 recompiles the compiler into Stage 2.
- Stage 1/2 agree on diagnostics, IR semantics, compiled program results, and ABI conformance.
- Byte-identical output is a desirable later reproducibility goal; normalize timestamps/paths/IDs before comparing binaries.
- Verify no hidden managed runtime dependency via imports, runtime tracing, clean-machine deployment, and automated build checks.

---

## 10. Runtime/compiler source structure (proposed)

```text
DevTools/                     # the repository (§16, item 21); everything for this effort lives here
  Documents/                  # design documents (user decision, 2026-10-30)
    decisions/
    architecture/
    abi/
    interop/
    research/
    conformance/
  upstream/
    roslyn/                   # shallow git submodule pinned to the revision (§16, item 1)
    roslyn-pin.json
  toolchains/                 # git-ignored, local: the pinned LLVM and CMake
  patches/
    roslyn-portability/
  src/
    frontends/
      csharp/                 # C# frontend; the only place that may reference Roslyn
        Roslyn.Portability/
        Roslyn.NativeMetadata/
        Roslyn.NativeSemantics/
        NativeCSharp.SemanticIR/
        NativeCSharp.Frontend/       # implements the frontend contract
      # pascal/               # Native Pascal (NativePascal.*), only after M15
    core/                     # language-neutral; must not reference Roslyn or any frontend
      NativeCompiler.FrontendContract/
      NativeCompiler.HNIR/
      NativeCompiler.LNIR/
      NativeCompiler.Generics/
      NativeCompiler.Optimization/
      NativeCompiler.LLVM/
      NativeCompiler.Linker/
      NativeCompiler.Platform/  # the driver both compilers call (was NativeCompiler.Driver)
  runtime/
    NativeAbiKernel/          # small C/platform substrate
    NativeCore/               # Native C# core types and RTTI
    NativeMemory/
    NativeCollections/
    NativeExceptions/
    NativeInterop/
  bootstrap/
    Stage0/
    Stage1/
    Stage2/
  tools/
    RoslynDependencyAudit/
    RoslynChangeAudit/
    NlibInspector/
  tests/
    Parser/
    Binder/
    IRVerifier/
    RuntimeOwnership/
    Generics/
    Exceptions/
    NativeExecution/
    Bootstrap/
    UpstreamCompatibility/
  prototypes/
    NativeCSharp.RuntimePrototype/
```

This layout is **proposed**, not an approved repository contract. It follows NC-010: the shared projects are kept apart from the C# frontend, carry a platform prefix rather than `NativeCSharp`, and must not reference Roslyn (invariant 11); the frontend contract (NC-010.4) has its own project. The prefixes follow the names decided in §16, item 21: `NativeCompiler` for the shared platform, `NativeCSharp` for the Native C# branch, `NativePascal` for the Native Pascal branch.

Stage 0 can use ordinary `.csproj` files; native builds must not require MSBuild or .NET in the final native toolchain. What describes a native build instead is chosen at Stage 1 (§16, item 23).

---

## 11. What exists and what does not

**As of 2026-11-06** (`main`; the root `HANDOFF.md` has the current numbers). The platform compiles Native C# to native Windows x64 executables and compiles itself. The C11 runtime prototype that this section first described (2026-10-30) is kept in §11.3.

### 11.1 Demonstrated

- **The platform's path.** Roslyn's frontend (the 5.9.0 package in Stage 0, its extracted source natively), the Native C# frontend to HNIR, pruning, the specialization pass, the lifetime lowering (LNIR), LLVM 23.1.4 and `lld-link` build Windows x64 executables that import only Windows' own DLLs: no CLR, garbage collector, JIT or C runtime (`ncs`; `Documents/NCS-User-Manual.md`). The backend and the IR reference nothing of Roslyn (§8A).
- **Native C#.** C# 14 with native classes freed explicitly and strings, arrays, boxes, delegates and tasks reference counted (NC-001 to NC-007): inheritance, virtual and interface dispatch, structs, generics specialized for the closed world (generic virtual methods with a slot per instantiation), exceptions with filters and `finally` under Windows SEH, iterators, `async` and `await`, LINQ and generic math, over a native core written in C# (`runtime/NativeCore`) and compiled with every program. `tests/NativeExecution` compares 273 programs (1,123 checks) with the CLR at `-O0` and `-O2`. What the frontend does not support it refuses with a diagnostic (NC0001), never approximates (`Documents/Native-CSharp-Language-Reference.md`, section 15).
- **Roslyn natively.** The extracted parser and binder, compiled by Stage 0, give output byte-identical to the CLR's (`tests/ParserNative`, `tests/BinderNative`; M5, M6).
- **Self-hosting.** Stage 1, `ncs.exe` built by Stage 0, runs without .NET; it builds Stage 2, which builds Stage 3, and the compiler's HNIR listings from Stages 0, 1 and 2 are equal byte for byte: the fixed point (`tests/SelfHost --stage2`, 2026-11-04; `Documents/Self-Hosting.md`).
- **Freeing the compiler's graphs (M10).** The compiler's class objects are made in regions, one per stage of a build, and freed when the stage ends (`Documents/architecture/compiler-ownership-v1-draft.md`, approved by the user on 2026-11-08; `ncs`'s default since TO-DO "Self-Hosting: Regions by Default", `--no-regions` not): its joining build commits at most 15.39 GB (22.26 GB without regions), and several builds in one process give the single build's output (TO-DO "Self-Hosting: Caches That Outlive a Build").
- **A clean machine (M13).** In Windows Sandbox, a Windows x64 without .NET, the package's native `ncs` and `npas` build and run C# and Pascal programs as the CLR runs them, and the MSI installs, checks and removes cleanly (`tests/SelfHost/layout.sh`, 2026-11-19).
- **Native Pascal**, on the `pascal-frontend` branch: the Aster parser, a frontend lowering Delphi 13 to the same HNIR, and `npas` (§13, "Work done toward M15").

### 11.2 Not demonstrated

- **Native modules (M9).** There is no `.nlib`: the core is compiled from source with every program (its lowering cached), and Stage 2's modules (`--emit-module`) are HNIR that only the same compiler and the same sources can join. No specialization across modules, and no DLLs.
- **A frozen object ABI (M11)** and runtime identity across modules: the layout is what the backend emits today (§16, items 2 and 8).
- **A Roslyn upgrade (M14).**
- **Concurrent reference counting:** a counted reference that threads share and replace must be read and replaced under a lock (the language reference's 12.4), so the native compiler binds on one thread. **Cycles** of counted references leak unnoticed (§16, item 12).
- **Debug information** *(built, 2026-11-16 to 2026-12-04; `Documents/architecture/native-debug-info-v1-draft.md`)*: CodeView through LLVM-C's DIBuilder, PDB beside the image (on by default at `-O0` and off at `-O2` in `ncs` and `npas`, `-g`/`--no-debug` overriding; shipped `ncs.exe` and `npas.exe` built with `-g` and `ncs.pdb`/`npas.pdb` kept in a symbols archive outside the package), types and natvis, and symbolized stack traces from the PDB via `dbghelp.dll` in both C# and Pascal; only the by-hand Visual Studio check remains.
- **Native Pascal in `main`,** and calls between languages (M16).

### 11.3 The C11 runtime prototype (2026-10-30)

**Artifact:** formerly `prototypes/NativeCSharp.RuntimePrototype/` (C11/CMake; retired 2026-12-13 per user decision (d), `DONE.md`), replaced by the LLVM backend's runtime kernel (`src/core/NativeCompiler.LLVM/Kernel`). Original archive retained in `Archives\NativeCSharp.RuntimePrototype.zip` (2026-10-13) and full prototype tree preserved in git history.

**On Windows x64** (2026-10-30): built with Clang-cl and linked with `lld-link` from LLVM 23.1.4, its checks pass in Debug, Release, and under AddressSanitizer (`build.cmd`; 14 as received, 55 with §13.1 steps 3 to 5). Findings for WS-B:

- MSVC 19.29 (Visual Studio 2019) cannot compile it: it has no `<stdatomic.h>` (error C1083). MSVC supports C11 atomics only from Visual Studio 2022 17.5, behind `/experimental:c11atomics`, so "MSVC and Clang-cl" in WS-B needs that newer MSVC or Clang-cl alone.
- As received, its tests were `assert()` calls, which a Release build (`/DNDEBUG`) removes, so Release passed having checked nothing. They now use a `CHECK` macro that runs in every configuration, and the runtime's one `assert` became an `abort()` check like its others.

**Demonstrated by the prototype:**

- Common `NcObject` descriptor pointer at offset zero.
- Header-addressed strings, arrays, and boxes.
- Runtime-kind-directed `nc_retain` / `nc_release`.
- Non-owning native class references.
- Mutable shared `object[]` with managed-element retain/release.
- Boxed integer allocation.
- Fat interface pair and illustrative `Person` dispatch.
- Compilation-scoped arena nodes.
- Tracked allocation counter and passing tests on Linux (design session) and on Windows x64 (Debug, Release, AddressSanitizer).
- Type descriptors with a base chain: inheritance-aware type tests, VMT slots whose overrides a call through a base's slot reaches, and the derived-to-base destructor chain (each level's destructor body, then its managed fields), which also disposes arena nodes (2026-10-30, §13.1 step 3).
- Generic `T[]` with element lifetime callbacks, of which `object[]` is one specialization, and managed struct copy, move and finalize; arena nodes' managed fields are finalized (2026-10-30, §13.1 step 4).
- The debug allocation registry: states, pre-dereference checks, poisoning, quarantine, and leak reports, with negative tests (2026-10-30, §13.1 step 5; 55 checks).

**Not demonstrated by the prototype** (the platform has since shown the four of the first line, §11.1):

- Native C# compiler, Roslyn port, LLVM backend, self-hosting.
- Windows x64 layout/calling convention/exception ABI.
- Specialization RTTI beyond one descriptor per array type, and VMT layout as a frozen ABI.
- A thread-scalable debug registry, and detection past address reuse.
- General interface maps, cross-module runtime identity, DLL ABI.
- Concurrent RC safety and cycle diagnostics.
- Native execution of representative Roslyn object graphs.

**Interpretation:** the prototype validates selected mechanisms only; the platform's backend lays objects out itself and does not use its code. It is not a production RTL, and its layout is not yet a frozen ABI.

---

## 12. Implementation workstreams

### WS-A — Governance, specifications, and conformance

**Outputs:** authoritative spec index, decision register, deviation matrix, ABI versioning policy, conformance test taxonomy.

**Tasks:**
1. Create machine-readable feature/approval inventory and change log. *Done 2026-10-30: `Documents/decisions/inventory.json` and `CHANGELOG.md`, checked by `tools/DecisionInventory`.*
2. Reconcile NC-004 with NC-007 Rev. 2 in formal ABI documentation.
3. Separate accepted semantics from implementation options.
4. Define supported C# version, native extensions, and feature-gating diagnostics.
5. Maintain a feature coverage matrix: parsed / bound / lowered / executable / conformant.

**Exit:** no contradictory normative object-layout or ownership statements remain.

### WS-B — Runtime kernel and object ABI

**Outputs:** Windows x64 C ABI kernel, type descriptors, allocator, VMT, RTTI, RC objects, boxes, interfaces, debug registry.

**Tasks:**
1. Port prototype build/tests to MSVC/Clang-cl Windows x64.
2. Specify descriptor ABI, allocation alignment, and payload offsets.
3. Implement type inheritance, VMT slots, interface maps, casts.
4. Implement generic typed arrays and element lifetime callbacks.
5. Implement managed struct copy/move/finalize.
6. Implement constructor/destructor chains and failed-construction cleanup.
7. Implement debug registry and quarantine.
8. Test cross-DLL ownership and allocator identity.

**Exit:** runtime conformance suite passes on Windows x64; ABI freeze still conditional on Roslyn-style object-graph tests.

### WS-C — Roslyn dependency and portability audit

**Outputs:** pinned upstream revision, transitive dependency graph, buildable reduced parser, patch policy.

**Tasks:**
1. Select and pin a specific Roslyn release commit; record source provenance and license.
2. Enumerate compiler core/C# project sources, generated sources, project/package references.
3. Compute reachable dependencies for lexer/parser and separately binder/semantics.
4. Classify dependencies as native-compatible, facade-needed, source-patch-needed, or excluded.
5. Identify C# language features used in compiler source.
6. Build a reduced managed parser harness using extracted source.
7. Compare parser diagnostics and syntax trees against the pinned upstream baseline.

**Exit:** reproducible parser extraction, dependency report, and a measured portability gap—not merely an estimate.

### WS-D — Native core and Roslyn compatibility libraries

**Outputs:** native `Object`, `String`, `Array`, `Type`, `Exception`, delegates, collections, immutable collections as required, platform facades.

**Tasks:**
1. Implement compiler-required core APIs in portable C# plus minimal native primitives.
2. Build generic `List<T>`/dictionary and required immutable data structures.
3. Implement text/source-span, hashing, equality, comparison, and diagnostic utilities.
4. Implement atomics, synchronization, cancellation, and filesystem abstractions.
5. Introduce explicit arena and persistent-object ownership policies.
6. Validate Roslyn-like graph sharing, cache invalidation, and lifetime escape rules.

**Exit:** representative extracted Roslyn subsystems execute safely under the native lifetime model.

### WS-E — Semantic frontend adaptation

**Outputs:** Roslyn-derived binder integration, native metadata provider, Native Semantic IR.

**Tasks:**
1. Port symbol/type lookup, declarations, overload resolution, conversions, constraints.
2. Integrate `.nlib` metadata alongside optional CLI metadata input.
3. Introduce native type/lifetime annotations and native destructor semantics.
4. Translate representative bound constructs into stable Native Semantic IR.
5. Preserve Roslyn diagnostics where semantically applicable; issue native-specific diagnostics for divergences.
6. Add upstream-node compatibility audit and exhaustive unsupported-node diagnostics.

**Exit:** bind and translate a representative C# corpus without relying on CLR emission.

### WS-F — NIR, optimization, and LLVM backend

**Outputs:** verified HNIR/LNIR, ownership pass, LLVM emitter, object/link driver.

**Tasks:**
1. Define IR schema, verifier, source mapping, control-flow and EH representation.
2. Implement arithmetic, locals, branches, loops, functions, and calls.
3. Add object allocation, constructors, virtual/interface calls, RTTI.
4. Add ownership retain/release, managed struct operations, cleanup edges.
5. Implement generic specialization and per-type runtime descriptors.
6. Implement Windows x64 LLVM EH and PDB/CodeView.
7. Produce COFF objects and link with `lld-link` and native RTL.

**Exit:** standalone PE programs pass execution tests and contain no CLR dependency.

### WS-G — Native modules and incremental builds

**Outputs:** `.nlib` schema, generic NIR template packaging, dependency resolution, cache keys.

**Tasks:**
1. Specify versioned native module identity, symbol names, ABI hashes, layout hashes.
2. Implement public/private dependency invalidation.
3. Cache parse, bound, NIR, specialization, and object outputs as justified by measured performance.
4. Add cross-module generic specialization, exception propagation, and DLL exports.
5. Test stale-cache detection, ABI mismatch, and deterministic rebuilds.

**Exit:** reproducible multi-module native builds with correct dependency invalidation.

### WS-H — Self-hosting and distribution

**Outputs:** Stage 0/1/2 builds, bootstrap equivalence harness, native compiler distribution.

**Tasks:**
1. Keep compiler source within a measured self-hostable C# subset.
2. Build Stage 0 under .NET 10 using the same compiler source and platform adapters.
3. Close native feature gaps needed to compile the compiler source.
4. Produce Stage 1 native compiler from Stage 0.
5. Use Stage 1 to produce Stage 2; compare behavior and normalized outputs.
6. Package native compiler, runtime, linker, LLVM dependency strategy, and licenses.
7. Verify deployment on clean Windows machines without .NET.

**Exit:** reproducible, standalone native self-hosting compiler and test suite.

---

## 13. Sequenced milestones and acceptance criteria

The following is a **proposed execution order**, not a commitment to dates or staffing. Workstreams overlap, but gates should not be skipped. Milestone numbers are identifiers; the Dependency column, not the numbering, gives the order.

| Milestone | Deliverable | Objective acceptance criterion | Dependency |
|---|---|---|---|
| **M0 — Baseline** | Consolidated specs and feature matrix | No unresolved contradictions in approved rules; NC-004 amendment explicit | None |
| **M1 — Runtime hardening** | Windows x64 prototype v2 | Common header, inheritance, typed arrays, managed-field cleanup, debug registry tests pass | M0 |
| **M2 — Roslyn audit** | Pinned source/dependency report | Reproducible transitive graph and parser extraction; upstream comparison suite passes | M0 |
| **M2A — Multilanguage core architecture** | Frontend contract, three-layer type model, language-neutral IR schema and `.nlib` envelope | Frontend-independent IR verifier tests; C# adapter smoke test; version mismatch rejected | M0/M2; **before NIR implementation** |
| **M3 — Native core** | Core types and compatibility APIs | RC/ownership tests, generic collections, arena graph tests pass | M1/M2 |
| **M4 — First native executable** | Minimal LLVM/COFF/link path | C#-style `Main` returns exit code 42 without CoreCLR | M1/M2A; minimal frontend path |
| **M4A — Windows EH spike** | Early EH feasibility gate of §7, on harness-generated IR | `finally`, RC cleanup and identity-preserving rethrow run correctly on Windows x64; feasibility of C# filter semantics assessed; candidate approach for §16, item 9 recorded | M4 |
| **M5 — Roslyn parser native** | Extracted parser compiled by the Stage 0 compiler and executed natively | Native parser output/diagnostics match pinned upstream corpus | M3/M6/M7, plus the generic and exception support (M8/M9) that the parser source uses |
| **M6 — Binder integration** | C# semantic adapter to language-neutral HNIR | Bind representative classes/generics/calls; compare diagnostics; validate HNIR without Roslyn dependencies in backend | M2/M2A/M4 |
| **M7 — Object model conformance** | Native class/string/array/box/interface execution | Lifetime, RTTI, casting, polymorphism, cleanup tests pass | M3/M6 |
| **M8 — Windows EH proof** | Native exception/unwind pipeline | `try/catch/finally`, filters, rethrow, RC cleanup pass on Windows x64 | M4A/M7 |
| **M9 — Generics and modules** | Specialized generics + `.nlib` | Cross-module specialization, RTTI, caching, ABI tests pass | M6–M8 |
| **M10 — Roslyn-like graphs** | Native compiler subsystem stress test | Shared syntax/symbol/cache graphs survive lifetime and invalidation tests | M3/M5/M7 |
| **M11 — ABI freeze candidate** | Object ABI v1 candidate | Windows x64 + DLL + EH + compiler-graph gates pass | M8–M10 |
| **M12 — Stage 1** | Native compiler built from the compiler source by Stage 0 | Stage 0 emits native compiler; it runs without .NET | M6–M11 + compiler-source feature closure |
| **M13 — Stage 2** | Self-hosted compiler | Stage 1 recompiles same source; equivalence and clean-machine tests pass | M12 |
| **M14 — Upstream upgrade rehearsal** | Controlled Roslyn version upgrade | Automated change report, passing compatibility/self-hosting regression | M13 |
| **M15 — Pascal frontend feasibility** | Dialect/source/licensing report and frontend spike | Chosen dialect and compatibility scope documented; Pascal sample lowers to shared HNIR | M2A; scheduled after C# critical path |
| **M16 — Multilanguage interoperability** | Pascal-to-C# and C#-to-Pascal native ABI subset | Scalar/POD/opaque handle and approved string-adapter calls work across modules; ownership, diagnostics and ABI rejection tests pass | M9/M11/M15 |

**Sequence note:** M2A is an architecture gate, not a demand to implement the Pascal frontend before C# code generation. M15–M16 came after Stage 1/2 self-hosting, as scheduled, so as not to delay it. Compiling any real C# source natively, the Roslyn parser included, needs the Stage 0 path through the binder adapter (M6), so M5 follows M6 despite its number. Stage 1 and Stage 2 (M12, M13) were reached ahead of M9 to M11 ("Self-hosting ahead of M9 to M11" below). The milestones after them were taken in this order, as `TO-DO.md` had them, ahead of further feature work: M13's clean-machine test; the designs of M9 (`.nlib`), M10 (who frees the compiler's objects) and M11 (an ABI freeze candidate), each followed by the implementation tasks it led to; then M14; M15 joined `main`, and M16 followed M9, M11 and M15. What remains (the notes below): M13's clean-machine test, which waits for Windows Sandbox on the development machine, and M16, whose crossings are built in part.

**Critical-path caution:** M4 can be built using a tiny temporary input subset/harness to validate LLVM and the linker, but that must not evolve into a second permanent handwritten parser/binder contrary to the Roslyn architecture. The Roslyn-derived compiler remains the production frontend.

**Work done toward M0** (2026-10-30). The decision records NC-001 to NC-010, with the two amendments, and the skeleton of the language compatibility matrix exist (Appendix B); the review of 2026-10-30 resolved the contradictions it found among approved rules, and the NC-004 amendment is explicit (§2.1, its record). The deviation matrix is §3.2 and the matrix's last section. WS-A's machine-readable inventory (`Documents/decisions/inventory.json`) and change log (`Documents/decisions/CHANGELOG.md`) exist. `tools/DecisionInventory` generates the inventory and checks that the records, their index, this register, the compatibility matrix and the change log agree. The matrix records its first progress, with its values defined.

**Work done toward M2.** The design session's archive `Archives\NativeCompiler_M0.zip` (2026-10-27; its "M0" is M2 here) supplied the inventory script `tools/RoslynDependencyAudit/inventory.py`, the parser harness `tests/Parser/ParserCompatibility` with a three-file corpus, and the pin manifest `upstream/roslyn-pin.json`. On 2026-10-30 the revision was pinned (§16, item 1), the inventory ran against it (`tools/RoslynDependencyAudit/reports/`), and the harness wrote reproducible reference snapshots from the matching package (`tests/Parser/baseline/`). M2's parser criterion is met (`Documents/architecture/roslyn-source-dependency-report.md`). The pinned source builds and parses identically to the package. A type-level closure is useless as a boundary, since it reaches 98% of the compiler. ILLink, rooted at the parser harness, keeps 7.6% of the core assembly's methods and 15% of the C# assembly's, from 211 files, and nothing from the binder, symbols, lowering or emit. The parser extracted as source (476 files, 114,761 of 789,556 lines) compiles and gives snapshots byte-identical to the baseline. The parser needs 194 .NET types, classified for WS-D. `tools/RoslynDependencyAudit/run-parser-audit.sh` reproduces all of it. The corpus has since grown to 12 files, parsed as C# 14, and all three parsers still match it. Measured the same way, binding (`GetDiagnostics`) keeps 77% of the C# assembly's methods and 36% of the core's, with 464 .NET types. That is an upper bound, since ILLink also keeps the lowering and code generation that method compilation can reach; extracted as source (M6, 2026-10-31), the binder is 1,818 of the 2,223 files and 609,594 lines, and the binder harness agrees with the package with its reduced assemblies, so the bound tightens little.

**Work done toward M2A** (2026-10-30). The frontend contract and the three-layer type model are drafted (`Documents/architecture/frontend-contract-v1-draft.md`, `type-model-v1-draft.md`; §16, items 15 and 18 stay open). HNIR has a first schema with a verifier that references nothing (`src/core/NativeCompiler.HNIR`, checked by `tests/IRVerifier`), and the contract's host checks a frontend's contract version and capabilities before running it (`src/core/NativeCompiler.FrontendContract`). The Native C# frontend lowers a small static subset to HNIR that verifies and refuses everything else with NC0001 (`src/frontends/csharp/NativeCSharp.Frontend`). The smoke test (`tests/FrontendContract`) passes, including the rejection of a frontend with contract 2.0. M2A's criteria are met for this subset. The `.nlib` envelope is not started; it belongs to M9.

**Work done toward M4 and M4A** (2026-10-30). M4's criterion is met through the platform's own path. The Native C# frontend lowers a small static subset to HNIR, `src/core/NativeCompiler.LLVM` lowers HNIR to LLVM IR and a COFF object through `LLVM-C.dll` 23.1.4, and `lld-link` links it with no C runtime. A C# `Main` returning 42 runs as an x64 executable with no imports. `tests/NativeExecution` compares such executables with the same programs on the CLR, at `-O0` and `-O2`: loops, recursion, `long` and `double` arithmetic, conversions, unchecked overflow and NaN comparisons. The path goes from HNIR straight to LLVM, without LNIR, as the critical-path caution below allows. Until exceptions exist, integer division by zero traps. M4A's criteria are met with IR that Clang generated from a C harness (`prototypes/NativeCompiler.EHSpike`): under Windows SEH with `__C_specific_handler`, `finally`, RC cleanup during unwinding, typed clauses with `when`, and identity-preserving rethrow pass at `-O0` and `-O2`, and a `when` filter runs before inner `finally` blocks, as in C#. The candidate for §16, item 9 is recorded there. Findings: LLVM's synchronous handling leaves hardware faults in straight-line code of the function holding the `try` uncaught, so `NullReferenceException` needs explicit null checks; rethrow keeps the object but not the original throw site; MSVC C++ exception handling cannot express `when`. The same checks then passed with IR the platform's backend emits from HNIR, at `-O0` and `-O2` (`tests/Exceptions`).
- **Lowering:** `throw` and rethrow call `RaiseException` with code `0xE04E4321`. Each `catch` clause is an SEH filter function that declines other codes, tests the class, binds the exception and evaluates `when`, reaching the parent's locals through `llvm.localescape` and `llvm.localrecover`. A `finally` runs inline on normal exit and in a cleanup funclet while unwinding.
- **Two findings:** LLVM's SEH lowering takes one handler per `catchswitch`, so each clause gets its own, chained in source order. A load through null is undefined behavior in LLVM, so null references need explicit checks.
- **Not covered yet:** exception-object lifetime, exceptions inside filters, and the runtime's exception classes, which belong to M7 and M8.

**Work done toward M6** (2026-10-30). The Stage 0 helper library exists (§16, item 22): `Object.Free`, `o.Free()` and `Object.FreeAndNil`. The Native C# frontend lowers native classes from C#: fields with initializers, constructors with `base(...)`, nonvirtual instance methods, `new`, `is`, reference equality, single inheritance and `Free`. Such programs run natively and agree with the CLR (`tests/NativeExecution`). HNIR now lets a constructor call its base constructor on its own receiver. A minimal native core (M3) supplies `System.Exception`: programs bind against .NET's in Stage 0, and the native module gets the core's definition, until the core library compiles from source and comes through `.nlib`. Exceptions now lower from C# as well (`throw`, `try`, typed, filtered and untyped `catch`, `finally`, `throw;`), and a C# program of the EH spike's scenarios agrees with the CLR at `-O0` and `-O2`. Virtual dispatch followed (M7): each class descriptor carries a VMT (base slots first, overrides replacing them), `virtual`/`abstract`/`override` lower from C#, and a virtual call during construction reaches the most derived override, as in C#. Destructors followed: `~C()` lowers, and `Free` runs the chain of the object's runtime class derived to base through its descriptor (NC-003), checked by native expected-deviation fixtures. `using` followed in every form, disposing and then freeing (NC-002 as amended), with classes implementing interfaces such as `IDisposable`. Interface references followed as fat `{ object, table }` pairs (NC-004), with per-class tables and thunks so that a virtual implementation dispatches on the runtime class. The statements and operators that programs use everywhere followed: `break` and `continue` (also through `finally`), `do`, `switch` on integers, `?:`, and the bitwise and shift operators with C#'s masking of the shift count. Properties followed, as accessor functions (virtual and through interfaces too), and static fields as HNIR module globals with constant initial values; when static initialization that runs code takes place is an open question, so it is refused for now. Object initializers followed, as HNIR sequence expressions evaluated in place.

**Work done toward M3** (2026-10-30). Strings are the first reference-counted type (`Documents/architecture/strings-and-lifetime-v1-draft.md`). HNIR has `char`, string concatenation, equality, length and indexing, and the explicit lifetime operations `Retain` and `Release`. LNIR starts as `src/core/NativeCompiler.LNIR`, whose lifetime lowering makes retains and releases explicit by an ownership convention (borrowed parameters, owned results, a release on every exit); the driver runs it on every module. The backend lays strings out with the common header and an atomic count, makes literals immortal, emits the runtime helpers, and releases string fields when an object is freed. `tests/RuntimeOwnership` checks HNIR programs for leaks at `-O0` and `-O2`. The Native C# frontend then lowers `string` and `char`, and a C# string program agrees with the CLR with no string left alive natively. Operations that fail then throw C#'s exceptions instead of trapping: the native core defines them, a module names the class for each failure, and the backend raises it. Arrays followed in HNIR, the lifetime lowering and the backend, as counted objects whose descriptor releases their counted elements, and then from C#, `foreach` included.

**Work done toward M9** (2026-10-30). The generics design is drafted (`Documents/architecture/generics-v1-draft.md`, from NC-005): generic definitions are HNIR templates, which `NativeCompiler.Generics` specializes for the closed world before the lifetime lowering, so that `.nlib` templates can later be specialized without their frontend; each specialization has its own descriptor, VMT, runtime name and static state; generic virtual methods get one slot per instantiation, which a closed world can enumerate. HNIR holds templates, `src/core/NativeCompiler.Generics` specializes them in the driver (`tests/Generics`), and the Native C# frontend lowers generic methods, classes and structs as templates, agreeing with the CLR; generic virtual methods of non-generic classes get a slot per instantiation. Cross-module generics stay open (§16, items 4, 8, 13 and 16).

**Work done toward M5** (2026-10-31). M5's criterion is met. The Roslyn parser, extracted as source ("Work done toward M2"), is compiled through the Stage 0 path, the Native C# frontend, HNIR, the specialization pass, the lifetime lowering, LLVM and `lld-link`, into a Windows x64 executable of the parser harness (`tests/Parser/ParserCompatibility`). Run over the corpus, it writes snapshots byte-identical to the pinned upstream baseline (`tests/ParserNative`).

**Work done toward M6** (2026-11-03). The Roslyn binder, extracted as source with System.Reflection.Metadata's source from dotnet/runtime, goes through every stage of the platform (TO-DO "M6: Binder: the Platform's Stages"), and the binder harness (`tests/Binder/BinderCompatibility`), compiled natively with it, binds the corpus against .NET's reference assemblies and reports diagnostics byte-identical to the CLR's run of the same harness (`tests/BinderNative`; TO-DO "M6: The Binder Natively"): M6's comparison of diagnostics, on that corpus.
- **The way there.** The frontend gap report (`tools/FrontendGapReport`) led it: from 10,184 refusals in 46 constructs to none, then the module through the platform's stages to no errors: 10,627 functions, 14,859 once specialized, a 17.7 MB object at `-O0`.
- **Time and memory.** The native harness runs the corpus in about 0.11 s, with a peak working set of 9.2 MB; the CLR's runs in about 0.36 s with 38.9 MB, its start and JIT included. It ends with 1,339 counted objects alive, since Roslyn's code frees nothing (§4.8).
- **What it took beyond the C# subset.** C#'s type initialization on first use, as a build switch (`DriverOptions.InitializeOnFirstUse`), since Roslyn's static initializers depend on C#'s order; the default stays at start, in source order, by the user's decision (§3.2). .NET's `ValueType` methods for structs that override none. An enumerator standing in for one that a collection keeps, which `foreach` would otherwise free. Two platform fixes found on the way: a derived class's private field named as its base's, and expressions nested deeper than a 1 MB stack allows, which the driver now compiles on a 256 MB stack.
- **What stays open.** The parser's two assemblies are one module, with stand-ins for the namespaces and attribute classes the extraction dropped, until modules import each other (`.nlib`, M9). A native exception now carries a stack trace, symbolized with method names, files and lines when the image's PDB is beside it and as module+offset otherwise (debug information part 6; the NCS User Manual's section 10.4). The corpus has 12 files. The binder (M6) is the next part of the compiler on the way to Stage 1.

**Self-hosting ahead of M9 to M11** (2026-11-03 to 11-04). The table makes M9 to M11 Stage 1's dependencies; Stage 1 and Stage 2 were reached without them, by the route TO-DO "How far Are We From Self-Hosted Compiler?" laid out, which did not say so. In their place: the whole compiler is one program, so the closed world that specialization needs holds without `.nlib`; `ncs`'s own modules (`--declare`, `--emit-module`, `--module`; the NCS User Manual's section 4) split Stage 2's build into four processes, each HNIR that only the same compiler and the same sources can join; and nothing that Roslyn allocates is freed, so its graphs survive natively without M10's policy. The gates remain open, and are now taken in the plan's order (the sequence note above, §18).

**Work done toward M12** (2026-11-04). M12's criterion is met: Stage 0 builds `ncs.exe` from the compiler's own source, the Roslyn source it reaches (`compiler-extracted`, `tools/RoslynDependencyAudit/run-compiler-audit.sh`) and System.Reflection.Metadata's source, and it runs without .NET, importing only Windows' DLLs and `LLVM-C.dll` (`tests/SelfHost`; `Documents/Self-Hosting.md`). The compiler's gap report (`tools/FrontendGapReport --compiler`) led it, from the refusals in the compiler's source to none. A native `ncs` still reads .NET's reference assemblies as metadata, as a C compiler reads headers, and needs `LLVM-C.dll`, `lld-link` and the core's source beside it.

**Work done toward M13** (2026-11-04). The equivalence is met: Stage 1 builds Stage 2 in four modules, Stage 2 builds Stage 3, and the compiler's HNIR listings from Stages 0, 1 and 2 are equal byte for byte, the fixed point (`tests/SelfHost --stage2`). It found four faults on the way, among them Roslyn binding on several threads without locks, which only a collector makes safe: natively the compiler binds on one thread. **The clean-machine test** passed on 2026-11-19 in Windows Sandbox, a Windows x64 without .NET: the package's native `ncs` and `npas` build and run C# and Pascal programs as the CLR runs them, and the MSI installs, checks and removes cleanly (`tests/SelfHost/layout.sh`, `OUT-sandbox.wsb`). M13 is met.

**Work done toward M3, M7 and M8** (to 2026-11-06). Their criteria are met for what `tests/NativeExecution` covers: 273 programs, 1,123 checks, each compared with the CLR at `-O0` and `-O2`, with the parser, the binder and the compiler as larger cases.
- **M3, the native core:** `runtime/NativeCore`, 193 C# files and about 65,000 lines compiled with every program, its lowering cached once per machine (`runtime/NativeCore.cache`, the NCS User Manual's section 8). It has .NET's collections, immutable collections, LINQ (every operator of .NET 10's `Enumerable`), strings and formatting with the invariant culture, generic math over the primitive numbers, `decimal`, `Int128`, `UInt128` and `BigInteger`, tasks and locks, streams and files, encodings, regular expressions ported from dotnet/runtime, and XML. **What remains:** the arena graph tests, since the platform has no arenas (M10).
- **M7, the object model:** native classes, structs, enums, records, interfaces (variance, static abstract members, default implementations), delegates, events, closures, iterators and `async` and `await`, with RTTI, casts and type tests as .NET's; a `using` variable that escapes draws NC0004.
- **M8, exceptions:** `try`, `catch`, `finally`, filters and rethrow under Windows SEH, with the exception objects' lifetime designed and freed (`Documents/architecture/exception-lifetime-v1-draft.md`); an exception that escapes the program is reported as .NET reports it, with a stack trace symbolized from the PDB where present (debug information part 6). **What remains:** the case of a failed construction's exception inside a later filter (the root `HANDOFF.md`, known issues).

**Work done toward M9** (to 2026-11-06). Generics are specialized for the closed world of one program, with constraints, constrained calls, static abstract members, generic virtual methods of classes and generic math. **What remains:** the criterion itself: `.nlib`, specialization across modules, its caching and its ABI tests; and a generic method called through an interface that several classes implement, which is refused (TO-DO "Native C#: Generic Methods Through Interfaces"). The `.nlib` design comes first (TO-DO "Modules: The .nlib Format (M9)").

**M10** is done (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)", 2026-11-08): the compiler's class objects are made in regions, one per stage of a build, and freed when the stage ends; the joining build of Stage 2 peaks at about 17 GB (about 23 GB without regions, 147 GB before TO-DO "Self-Hosting: The Compiler's Memory"), and several builds in one process each give the single build's output.

**M9's `.nlib`** is built (2026-11-06 to 11-10): the format (`Documents/architecture/nlib-v1-draft.md`, approved by the user on 2026-11-06) and the tasks of its section 12. C# libraries, Pascal units and both run-time libraries are `.nlib`s, and a C# library's generic templates are specialized after the join (`tests/Modules`; NativeExecution's `native-libraries`). **What remains:** Pascal's generics as HNIR templates (TO-DO-PAS "Native Pascal: Pascal's Generics as HNIR Templates"), and caching of what is compiled, not only of the frontends' outputs.

**M11** is met for C# (2026-11-09; TO-DO "Modules: An ABI Freeze Candidate (M11)" and "Modules: The DLL Gate (M11)", e07887e): the object ABI is written down (`Documents/architecture/object-abi-v1-draft.md`), `ncs` builds the core's DLL and a library's DLL, and the gate passes (NativeExecution's `dll-gate` and `object-abi`, `tests/Exceptions`, Stage 2). By the user's answer of 2026-11-16 the ABI is versioned, not frozen, until M11's gates pass for Pascal too (§16, item 2). **M14** is done (2026-11-09; TO-DO "Self-Hosting: A Roslyn Upgrade Rehearsal (M14)", d6e1588): a newer Roslyn was rehearsed on `claude/roslyn-rehearsal` with every check passing, the procedure is in `tools/RoslynDependencyAudit/README.md`, and `main` keeps Roslyn 5.9.0 until the next stable release's package ships (the user's answer (a)).

**M15** is met (2026-11-05 to 11-06) and in `main`, which merges the Pascal line's `pascal-frontend` as that line goes on: the dialect is Delphi 13, the user's decision (§16, item 17; `Documents/pascal/Native-Pascal-Dialect.md`), and Pascal programs lower to the shared HNIR and run natively. Aster, a parser written for the platform since no Roslyn exists for Object Pascal, a frontend behind the same contract (`ILanguageFrontend`), and `npas` compile units, classes, interfaces, generics (specialized in the frontend), exceptions, strings in their code pages, sets and the run-time library, units separately as `.nlib`s (`tests/PascalParser`, `tests/PascalSemantics`, `tests/PascalExecution`, `tests/PascalNative`; `implementation-pas.md` and `HANDOFF-PAS.md`).

**Work done toward M16** (2026-11-12 to 11-17). C# and Pascal cross by the design in `Documents/architecture/pascal-csharp-across-draft.md`, whose slices (its section 4) are the work. Slices 1 to 5 are built (9404a772, 9419d921): a C# program uses a Pascal unit's routines, globals, constants, strings, arrays, records, enumerations, classes and interfaces, and C# classes derive from Pascal's. Slice 6, Pascal using C#, has its platform part in `main` (f7f7d992, 92757673), and its Pascal part is the Pascal line's. **What remains:** that Pascal part, and slices 7 to 9 (C#'s generics from Pascal, exceptions across within one image, and across a DLL).

### 13.1 Near-term implementation sprint (recommended)

1. Establish a version-controlled specification repository and commit the current C11 prototype as an explicitly labeled prototype. *Done 2026-10-30: DevTools, `prototypes/NativeCSharp.RuntimePrototype/`.*
2. Run its tests on Windows x64 with MSVC/Clang-cl, AddressSanitizer where supported, and Debug/Release configurations. *Done 2026-10-30 with Clang-cl (Debug, Release, AddressSanitizer); MSVC needs Visual Studio 2022 17.5+ (§11).*
3. Extend type descriptors with inheritance and per-type lifecycle callbacks. *Done 2026-10-30 (§11.3).*
4. Implement generic typed array storage and managed-field finalization. *Done 2026-10-30 (§11.3).*
5. Add NC-003.1 debug allocation registry checks and negative tests. *Done 2026-10-30 (§11.3).*
6. In parallel, pin a Roslyn revision and produce the actual lexer/parser dependency graph. *Done 2026-10-30: Roslyn 5.9.0; `Documents/architecture/roslyn-source-dependency-report.md`.*
7. Build a reduced parser harness and compare syntax/diagnostics against upstream. *Done 2026-10-30: the extracted parser's snapshots equal the baseline (§13, "Work done toward M2").*
8. Define the frontend contract and three-layer type model; prototype a frontend-independent HNIR verifier before committing to the full HNIR/LNIR implementation. *Done 2026-10-30 as drafts and first projects (§13, "Work done toward M2A").*
9. Build the minimal LLVM → COFF → `lld-link` path (M4) and the Windows x64 EH spike (M4A). *Done 2026-10-30: M4 through the platform's own frontend, HNIR and backend; M4A on Clang's IR and again on the platform's (§13).*
10. Review results before selecting the minimum native core-library surface. *Done in effect: the core grew to what the parser, the binder and the compiler use, as their gap reports measured (§13, "Work done toward M6" and "Work done toward M12"). The sprint is complete; §13's sequence note and §18 give the order of what remains.*

This produces hard evidence for the highest risks—runtime ownership, Roslyn portability and native exception handling—without waiting for a complete compiler.

---

## 14. Test plan and quality gates

### 14.1 Unit tests

- Lexer/parser grammar, trivia, recovery, Unicode, language-version behavior.
- Binder overload resolution, conversions, generics, constraints, accessibility.
- Type descriptor lookup, inheritance, interface maps, boxing/unboxing.
- RC operations for strings/arrays/boxes/delegates and managed structs.
- Arena finalization, cache ownership, cross-arena escape detection.
- Generic specialization recursion, layout, statics, and lifetime callbacks.
- NIR verifier, SSA correctness, cleanup and EH edges.

### 14.2 Integration tests

- Native execution of standard C# snippets and documented Native C# deviations.
- String → `object` → string; RC interface → `object`; boxed struct → interface.
- Native class → `object` → interface with explicit `Free` and debug dangling-reference detection.
- `using` in every form frees its resource on normal exit, `return`, `break`, `goto` and exceptions, including when the body or `Dispose` throws, with the debug registry reporting no leak; a `using` variable that is returned, stored, or captured draws the escape warning (§4.7).
- Arrays with managed elements; alias mutation; replacement; finalization; cycles.
- Constructor failure, destructor chaining, nested `finally`, exception filters, rethrow.
- Cross-module generic calls, RTTI, exception propagation, DLL ownership.
- Clean-machine launch with no .NET runtime installed.

### 14.3 Differential tests against Roslyn

For the subset intended to be C#-compatible, compare:

- Parse tree shape and diagnostics.
- Symbol binding, selected overloads, inferred types, conversions.
- Observable execution outcomes where native semantics match CLR semantics.
- Intentional differences via explicit expected-deviation fixtures, never silently suppress mismatches.

### 14.4 Debug and memory tools

- Registry-based double-free/use-after-free detection.
- Heap poisoning/quarantine, allocation accounting, leak reports.
- Native sanitizer builds where supported.
- Multithreaded RC stress tests and last-release races.
- RC cycle demonstration tests (expected limitation), plus explicit cycle-breaking tests.
- Repeated Roslyn parser/binder workloads with cache creation and invalidation.

### 14.5 Continuous integration matrix (proposed)

| Dimension | Initial coverage |
|---|---|
| Host | Windows x64 mandatory; Linux prototype checks optional |
| Compiler toolchain | MSVC, Clang-cl/LLVM, pinned `lld-link` |
| Build | Debug and Release |
| Runtime checks | Registry/quarantine enabled and disabled |
| Language | Pinned C# compatibility baseline + native extension version |
| Bootstrap | Stage 0 → Stage 1 → Stage 2 when available |
| Packaging | Clean Windows VM with no .NET runtime |

### 14.6 Performance and robustness tracking (proposed)

Carried over from the earlier Technical Design (§14), which this plan otherwise does not cover:

- Cold and warm build latency, binary size, startup time, allocation throughput, virtual and interface call cost, and generic code growth, measured on matched workloads with documented optimization levels; Delphi and .NET Native AOT release builds serve as reference points.
- Robustness against malformed `.nlib` metadata and optional CLI metadata input, integer overflow in layout calculations, and unsafe native library loading.

---

## 15. Risk register and mitigations

| Risk | Impact | Mitigation / gate |
|---|---|---|
| Roslyn dependency footprint larger than expected | Self-hosting delays | Pinned transitive dependency audit and reduced parser/binder prototypes |
| Roslyn uses features absent from native subset | Bootstrap circularity | Compiler-source feature inventory; staged native implementation or isolated adapters |
| Managed lifetime assumptions embedded in Roslyn | Crashes/leaks | Arena/RC ownership contracts; representative native object-graph tests |
| Roslyn internal APIs change across releases | High maintenance | Stable semantic IR, minimal patch series, automated upstream-node audits |
| Native `object` stores non-owning class refs | Dangling references | Explicit semantics, debug pre-dereference registry checks, API guidance |
| RC cycles | Memory leaks | Document limitation, cycle-breaking APIs, diagnostics later |
| Native EH integration with LLVM/Windows | Fundamental backend blocker | Early Windows x64 EH prototype before broad feature implementation |
| Generic virtual methods and cross-module specialization | ABI/complexity | Descriptor-based dispatch prototype, `.nlib` templates, specialization limits |
| CLI assumptions in Roslyn binder | Large adaptation effort | Native metadata provider, retain optional CLI reader as data parser |
| Premature ABI freeze | Breaking compatibility | Gate on Windows x64, cross-DLL, EH, generic RTTI, Roslyn graph tests |
| LLVM upgrades | Backend breakage | Pin one LLVM major, compatibility adapter, integration tests |
| Source/runtime language divergence | Compatibility confusion | Explicit C# vs Native C# versioning and deviation matrix |
| Stage 0 and Stage 1 behavior differ | Bootstrap failure | Shared source, platform facade tests, differential compiler-output checks; native-only operations behind helpers both stages provide (§9.3) |
| C# code written for a garbage collector leaks or frees too early | Leaks, dangling references, porting effort | `using` frees scoped objects; porting guidance, diagnostics for common idioms, debug registry and leak reports (§4.7, §4.8) |
| Prototype results overinterpreted | False readiness | Distinguish proof-of-concept tests from production ABI/self-hosting validation |
| Roslyn types leak into shared IR/backend | Blocks Pascal frontend | Enforce frontend contract and language-neutral IR verifier at M2A |
| Pascal dialect ambiguity | Unbounded compatibility claims | Select and version explicit dialect before implementation |
| Same layout incorrectly treated as same type | Unsafe cross-language calls | Separate source/runtime/ABI identities and require adapters |
| Cross-language memory/EH incompatibility | Corruption or unwind failure | Start with restricted ABI; ownership and exception boundary tests |
| Multilanguage scope delays self-hosting | Schedule risk | C# remains critical path; Pascal milestones after shared architecture gate |

---

## 16. Outstanding decisions requiring separate approval

The following are **not settled** by the approved specifications:

1. **Exact Roslyn revision** — *decided by the user, 2026-10-30: the current stable version.* That is Roslyn **5.9.0** (NuGet `Microsoft.CodeAnalysis.CSharp` 5.9.0), commit `35d9211b841e7613c1d2f8f5af6d628ace696c4c` on `release/insiders`, recorded in `upstream/roslyn-pin.json`. Its newest language version is **C# 14**, the C# compatibility baseline. Its `global.json` requires .NET SDK 10.0.109 with patch roll-forward (a 10.0.1xx SDK, which Roslyn's build installs locally), so NC-008.1's .NET 10 holds.
2. **Detailed TypeDescriptor ABI:** exact offsets, flags, VMT layout, interface map format, RC header ordering, alignment, and allocator contracts. *Decided by the user, 2026-11-09* (`Documents/architecture/object-abi-v1-draft.md`, frozen as v1; the user's answers (a) to its questions, TO-DO "Modules: An ABI Freeze Candidate (M11)", and approval, TO-DO "Modules: The DLL Gate (M11)"): the layouts the backend emits, written down and reconciled with NC-004 and NC-007 Rev. 2, an interface map in each descriptor for separate images; a change to them takes a new ABI version. *Versioned, not frozen (the user, 2026-11-16, from the audit's section 3.6):* the ABI is versioned (`Nlib.AbiVersion`, 4 on that date), and is frozen only once the object model's part 4 and "Across" slices 6 to 9 have landed and M11's gates pass for Pascal too; the frozen version is numbered 1.0, the first a release promises.
3. **Roslyn ownership portability method:** which types use arenas, which use explicit RC, how long-lived syntax trees and symbol caches survive compilation boundaries, and whether limited source rewriting is necessary. *Decided by the user, 2026-11-08* (`Documents/architecture/compiler-ownership-v1-draft.md`; the user's answers (a) to the questions under TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)"): regions, one per stage of a build, whose objects go together when the stage ends, its module handed on as HNIR's bytes; references to them that escape into statics, the heap or other regions cleared and counted; what outlives builds made outside any region; Roslyn's source not rewritten. It is in the platform: `ncs` builds in regions by default (TO-DO "Self-Hosting: Regions by Default"), and several builds in one process give the single build's output (TO-DO "Self-Hosting: Caches That Outlive a Build").
4. **Native metadata format:** binary schema, versioning, signing/trust, generic NIR serialization, and module symbol mangling. *Decided by the user, 2026-11-06* (`Documents/architecture/nlib-v1-draft.md`; the user's answers (a), 2026-11-06, to the questions under TO-DO "Modules: The .nlib Format (M9)"): one file of hashed sections, language-neutral declarations with a view per language, HNIR (templates included) as the code, identities by hashes, symbols qualified by module, no signing in v1.
5. **Semantic IR boundary:** precise Roslyn bound/lowered node mapping, unsupported-node handling, and preservation of diagnostics. *State 2026-11-06, not recorded as a decision:* the frontend lowers what Roslyn binds to HNIR, refuses what it does not support with NC0001 at its place, and reports Roslyn's diagnostics as Roslyn gives them (the frontend's `implementation.md`; the language reference, sections 2 and 15).
6. **First self-hosting feature set:** measured from the selected Roslyn source and its native compatibility libraries. *Met 2026-11-04:* the compiler's gap report measured it, and everything Stage 1 needs is native (§13, "Work done toward M12").
7. **Runtime compatibility policy:** `Object`, boxing, reflection-like RTTI, delegate closure ownership, and edge cases involving polymorphic `object` slots.
8. **Cross-module ABI policy:** type identity, shared allocators, DLL version negotiation, exceptions across native module boundaries. *Decided by the user for `.nlib` linking, 2026-11-06* (`Documents/architecture/nlib-v1-draft.md`, section 10; the user's answers (a), 2026-11-06, to the questions under TO-DO "Modules: The .nlib Format (M9)"): every `.nlib` of a program joins one image, with one allocator, runtime and type identity, exceptions crossing modules and languages; separately linked images (DLLs) remain M11's. *Decided by the user for DLLs, 2026-11-09* (`Documents/architecture/object-abi-v1-draft.md`, section 10, frozen as v1; the user's answers (a)): one runtime and core image, `NativeCore.dll`, for a program that uses a native DLL; one descriptor per type in the process; the process heap shared; an ABI version and a layout hash checked at the client's build and start; exceptions crossing as within one image, between C# and Pascal as well.
9. **Windows exception implementation:** chosen LLVM EH lowering strategy and custom personality/handler design. *Candidate from the M4A spike (2026-10-30, retired 2026-12-13 with results preserved in §13 and `DONE.md`):* Windows SEH with `__C_specific_handler`; `throw` as `RaiseException` carrying the object pointer; the clauses of one `try` as one filter in source order; `finally` as a termination handler. Not decided; a custom personality remains possible. *State 2026-11-06:* the candidate is what the platform uses, for every native program (`tests/Exceptions`, `tests/NativeExecution`).
10. **Toolchain packaging:** static versus shared LLVM dependencies, CRT policy, linker redistribution, and licensing notices. *The LLVM version is decided by the user, 2026-10-30:* **LLVM 23.1.4**, the current stable release. Its `LLVM-C.dll` works from .NET 10, and its `lld-link` links COFF objects without a CRT (checked 2026-10-30).
11. **Array covariance schedule:** when full C# covariance/runtime store checks will be supported. *Done:* arrays are covariant as in C#, with the CLR's store checks (TO-DO "M3: Array Covariance and System.Array", the user's answer (a)).
12. **RC cycle diagnostics:** whether optional tracing/debug-only cycle detection is worth implementing. *Decided by the user, 2026-11-08:* not now (`Documents/architecture/compiler-ownership-v1-draft.md`, section 9, question 3, the user's answer (a)): regions free cycles of class objects together, and a cycle of counted objects shows at a leak check (`NativeDiagnostics.LiveObjects()`).
13. **Incremental compilation architecture:** initial granularity and cache invalidation rules after dependency measurements. *Decided by the user, 2026-11-06* (`Documents/architecture/nlib-v1-draft.md`, section 8; the user's answers (a), 2026-11-06, to the questions under TO-DO "Modules: The .nlib Format (M9)"): the module is the unit; a client is lowered again when a dependency's declarations change, never for its code alone; the executable's build stays whole-program over HNIR; finer caches wait for measurement.
14. **Release scope** — *amended by the user's later decisions and `Documents\DevTools-Project-Goals.md` (updated 2026-12-18):* Windows (`win-x64` initial, `win-arm64` approved 2026-12-13 and labeled preview pending real ARM64 hardware testing per user decision 2026-12-18, and `win-x86` 32-bit cross-compilation target approved 2026-12-17 and implemented 2026-12-17–2026-12-18 per `Documents\architecture\win32-target-v1-draft.md`) with PE/COFF + `lld-link` and CodeView PDB; macOS (`macos-arm64`, `macos-x64`, `macos-universal`, approved 2026-12-05) with Mach-O + `ld64.lld`/`llvm-lipo` and DWARF/``.dSYM``; Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31, approved and implemented 2026-12-17 per `Documents\architecture\linux-target-v1-draft.md`) with ELF + `ld.lld` and embedded/split DWARF; and shared native platform library (`NativeCompiler.Platform.dll` / `libNativeCompiler.Platform.dylib` / `libNativeCompiler.Platform.so`, approved 2026-12-04) with LLVM isolated to it. `musl` Linux and native 32-bit self-hosted compilers remain deferred.
15. **Frontend contract:** exact version negotiation, capability model, diagnostics and incremental-compilation API. *State 2026-11-17, not recorded as a decision:* the contract (`src/core/NativeCompiler.FrontendContract`; `Documents/architecture/frontend-contract-v1-draft.md`, section 10) serves both frontends in `main`, Native C#'s and Native Pascal's. It has a version, 1.0 while the platform is in development (19d4f404; the draft's 3.1), capabilities for the platform's and the languages' features (3.2), and the target (2.1). Its libraries are read once by the platform and refused in each language's words (`ILibraryWording`), and their code is joined as the platform's stage (`Documents/architecture/native-compiler-platform-driver-draft.md`, its slices 4 and 5). A `.nlib`'s declarations and identities serve as the incremental-compilation API (`Documents/architecture/nlib-v1-draft.md`, section 8), in place of the draft's `ExportSurface` and `DependencyFingerprint`, which are not built. The draft stays Proposed.
16. **Multilingual metadata:** extensible `.nlib` schema and ownership/ABI descriptors. *Decided by the user, 2026-11-06* (`Documents/architecture/nlib-v1-draft.md`, sections 3 to 5 and 7; the user's answers (a), 2026-11-06, to the questions under TO-DO "Modules: The .nlib Format (M9)"), by the user's requirement that Pascal and C# `.nlib`s be compatible: platform sections every frontend reads, language views each skips if not its own, each type's canonical kind and ownership in the declarations, Pascal's and C#'s strings one type, generics as HNIR templates from either language.
17. **Pascal dialect:** Delphi-compatible vs. specific Free Pascal mode, feature coverage and compiler-source licensing. *Decided by the user, 2026-11-05:* Delphi 13, without unnecessary limitations, with ten extensions the user accepted; no Free Pascal or Delphi source is copied (`Documents/pascal/Native-Pascal-Dialect.md`, `implementation-pas.md`).
18. **Interop policy:** exact approved cross-language type mappings, runtime adapter semantics, exception translation and allocation rules. *State 2026-11-17, not recorded as a decision:* the user's answers settle what is built so far. They are the seven decisions of `Documents/architecture/pascal-csharp-across-draft.md` (its section 3, 2026-11-12: `TObject` rebased onto `System.Object` at a join, inheritance and interfaces both ways, one `Exception` class at a join, joinable code, Pascal DLLs), exceptions crossing an image's boundary between C# and Pascal (`Documents/architecture/object-abi-v1-draft.md`, section 12, question 6), and the declared mappings (NC-010.3, "How a crossing is declared", 2026-11-16): each crossing type keeps its identity in the `.nlib`'s neutral declarations, and a conversion function is declared only where the languages' meanings differ. Built: "Across" slices 1 to 5 and slice 6's platform part (that draft's section 4); the rest waits for its slices 6 to 9.
19. **Multilanguage schedule:** timing of Pascal feasibility and implementation after C# critical-path milestones. *Decided by the user, 2026-11-05:* now, after Native C#'s Stage 2 (`implementation-pas.md`, section 1).
20. **Scope beyond the compiler** — *decided by the user, 2026-10-30, and amended 2026-12-09 to 2026-12-17 (`Documents\DevTools-Project-Goals.md`):* initially deferred until after the first usable compiler (§17). After self-hosting and cross-language milestones landed, the user approved a native Windows GUI framework (`Native.UI.Windows` v1, 2026-12-09), its v2 Option C architecture (composable 2-pass panels, zero-reflection MVVM observables/bindings/`RelayCommand`, Fluent themes & retained Direct2D shapes & `ItemsControl`, animations & `Storyboard`, and `.nuiform` v2 markup; approved 2026-12-10, confirmed 2026-12-13), and the self-hosted visual `FormDesigner` + reusable `CodeEditor` + `NuiformGen` tooling (approved 2026-12-15; all 7 phases landed 2026-12-16 and extracted into sibling repository `..\Native.UI` on 2026-12-17). Cross-platform GUI frameworks (`Native.UI.Mac`, `Native.UI.Linux`) and a full IDE remain deferred.
21. **Names and repository** — *decided by the user, 2026-10-30, and amended 2026-12-28:* the internal working repository is DevTools, and the clean public open-source export repository (without internal agent files or private commit history) is named **`NativeCompilerPlatform`** (`Native.UI` will likewise be released as its own clean public repository under the same license once ready). **Native Compiler Platform** is the project's official full name; **Native C#** names the C# branch of the compiler, and **Native Pascal** the Pascal branch. The layout in §10 derives its project prefixes from these names. No executable names are needed yet; spikes and prototypes use descriptive project names under `NativeCompiler.*`.
22. **Stage 0 source compatibility** — *decided by the user, 2026-10-30:* one helper library, compiled by both stages, supplies the native-only operations to the compiler's own source; C# 14 extension members give it `Object.Free(o)` and `o.Free()` (§4.7, §9.3). The full list of such operations follows from the WS-C audit. *Implemented 2026-10-30:* `src/frontends/csharp/NativeCSharp.Helpers`, with `Object.Free`, `o.Free()` and `Object.FreeAndNil`; in Stage 0, `Free` is a debug check (`tests/Helpers`).
23. **Native build description** — *decided by the user, 2026-10-30:* chosen at Stage 1; Stage 0 uses `.csproj` files.
24. **`FreeAndNil`** — *decided by the user, 2026-10-30:* provided, as `FreeAndNil<T>(ref T? instance) where T : class` (§2.2, §4.7). A C# 14 static extension member supplies it as `Object.FreeAndNil(ref p)` in both stages (checked on .NET 10). The `class` constraint still admits strings, arrays and boxes, which need the same diagnostic as `Free`.

These should be resolved through focused design records and prototypes, not by silently inferring answers during implementation.

---

## 17. Definition of done for the first usable compiler

A first usable **Native C# frontend/platform** release should satisfy **all** of the following:

- Uses the pinned Roslyn-derived frontend and reports its supported C# version and Native C# deviations.
- Produces native Windows x64 PE executables and, at the intended release scope, DLLs.
- Requires no CoreCLR, JIT, GC, or managed assemblies for compiled applications.
- Implements approved native classes, explicit destruction, RC strings/arrays/boxes, polymorphic `object`, interfaces, and managed value cleanup.
- Supports the declared generic, exception, and native RTTI feature set with passing conformance tests.
- Emits useful native debug information and stable compiler diagnostics.
- Validates the object ABI and native exception handling on Windows x64.
- Provides documented `.nlib` dependencies and reproducible build commands.
- Contains explicit diagnostics for unsupported C# features rather than silent miscompilation.
- Has a clean-machine deployment test and a regression suite for all documented language deviations.

**Multilanguage architecture gate:** shared IR and backend must remain language-neutral; frontend API and `.nlib` envelope must be versioned. **A functioning Pascal frontend and cross-language calls are not prerequisites for the first C# release.** They have separate M15/M16 gates.

**Separate self-hosting release gate:** Stage 1 compiles the same compiler source into Stage 2 with no managed runtime involved in native execution; compiler behavior matches across stages. This is a mandatory project objective, but it may follow the first limited native compiler prototype.

---

## 18. Immediate next action

**As of 2026-11-19.** The four feasibility tracks this section first set (runtime, Roslyn, multilanguage architecture and backend) were done by 2026-10-30, and the decision gate after them was passed by the work that followed (§13). Of the milestones this section then listed, M9 (`.nlib`), M10 (who frees Roslyn's objects), M11 (the object ABI with DLLs, met for C#), M13 (the clean-machine test) and M14 (a Roslyn upgrade rehearsal) are done, and M15 is in `main` (§13). What remains, as `TO-DO.md` has it:

1. **M16, C# and Pascal across `.nlib`:** the crossings of `Documents/architecture/pascal-csharp-across-draft.md`, built in part (§13), with the language-neutral driver of `Documents/architecture/native-compiler-platform-driver-draft.md`.

Native C#'s remaining features (the language reference's section 15) and the native debug information (`Documents/architecture/native-debug-info-v1-draft.md`) go on beside them.

**Decision gate:** each design task puts the choices it leaves open to the user before its implementation, in `TO-DO.md`.

---

## Appendix A — Key references and project provenance

- Roslyn repository: <https://github.com/dotnet/roslyn>
- Roslyn C# portable compiler source: <https://github.com/dotnet/roslyn/tree/main/src/Compilers/CSharp/Portable>
- Roslyn shared portable compiler source: <https://github.com/dotnet/roslyn/tree/main/src/Compilers/Core/Portable>
- LLVM: <https://llvm.org/>
- LLVM C API: <https://llvm.org/doxygen/group__LLVMC.html>
- LLD: <https://lld.llvm.org/>
- Runtime prototype: `Archives\NativeCSharp.RuntimePrototype.zip` (2026-10-13), formerly unpacked under `prototypes/NativeCSharp.RuntimePrototype/` and retired on 2026-12-13 (user decision (d), `DONE.md`; §11).
- Design-session archive `Archives\NativeCompiler_M0.zip` (2026-10-27), named "M0" there: the start of M2, the Roslyn source inventory and parser harness (§13).
- Earlier draft: `Native-CSharp-Technical-Design.md` (draft v0.1); superseded where it conflicts with this plan (see its §0).

Links identify source projects and documentation, **not** a verified pin or completed source audit. The actual Roslyn commit and LLVM version must be recorded when selected.

## Appendix B — Recommended documentation files to create next

Written on 2026-10-30, reconstructed from this plan (index: `Documents/decisions/README.md`):

```text
Documents/decisions/README.md
Documents/decisions/NC-001-native-classes.md
Documents/decisions/NC-002-explicit-destruction.md
Documents/decisions/NC-002-amendment-using-frees.md      # `using` frees; generic FreeAndNil
Documents/decisions/NC-003-construction-and-destruction.md
Documents/decisions/NC-003.1-debug-allocation-registry.md
Documents/decisions/NC-004-native-types-and-abi.md
Documents/decisions/NC-004-amendment-common-object-header.md
Documents/decisions/NC-005-generic-specialization.md
Documents/decisions/NC-006-native-exceptions.md
Documents/decisions/NC-007-rev2-object-model.md
Documents/decisions/NC-008-bootstrap-and-roslyn-strategy.md
Documents/decisions/NC-009-portability-assessment.md
Documents/decisions/NC-010-multilanguage-architecture.md
Documents/conformance/language-compatibility-matrix.md   # skeleton: every cell "not started"
```

Written or superseded since the initial plan:

```text
# Written:
Documents/architecture/object-abi-v1-draft.md
Documents/architecture/roslyn-source-dependency-report.md
Documents/architecture/frontend-contract-v1-draft.md

# Superseded by documents under different names:
native-semantic-ir.md ->
  src/core/NativeCompiler.{HNIR,LNIR}/implementation.md
multilingual-nlib-schema.md -> Documents/architecture/nlib-v1-draft.md
interop/cross-language-abi-subset.md -> pascal-csharp-across-draft.md
research/object-pascal-dialect-and-frontend-evaluation.md ->
  implementation-pas.md and Documents/pascal/
conformance/runtime-ownership-tests.md ->
  tests/RuntimeOwnership and strings-and-lifetime-v1-draft.md
```

## Appendix C — Abbreviations and glossary

The abbreviations this plan uses, and the project's own terms. Where a term is the project's coinage, the expansion is the one this plan and the repository use.

### Project terms

| Term | Meaning |
|---|---|
| **NC-*nnn*** | A numbered Native C# design decision (NC-001 to NC-010, with amendments such as NC-002's and NC-004's); records in `Documents/decisions/` |
| **NC*nnnn*** | A Native C# compiler diagnostic, a divergence from C# (`NC0001`: a construct this version of the frontend does not support) |
| **NCP*nnnn*** | A diagnostic of the platform (the HNIR verifier and later stages) |
| **CS*nnnn*** | A C# compiler diagnostic as Roslyn reports it (`CS0452`, `CS1503`) |
| **NIR** | Native intermediate representation: the compiler's own IR between Roslyn's semantic model and LLVM (§8.3) |
| **HNIR** | High-level NIR: typed, language-neutral operations that a frontend produces; the frontend contract (§8A.3, §8A.4) |
| **LNIR** | Low-level NIR: basic blocks and SSA values with explicit ownership, cleanup and EH edges, lowered from HNIR and handed to LLVM |
| **Lower, lowering** | To translate a construct into a simpler, lower-level form: C# into HNIR (the frontend), HNIR into LNIR (lifetime lowering), LNIR into LLVM IR (the backend) |
| **Refusal** | An `NC0001`: a construct the frontend cannot yet lower |
| **Native core** | The Native C# source (`runtime/NativeCore`) that replaces the .NET types a program uses, compiled with every program |
| **`.nlib`** | The native library format: compiled modules with their metadata, generic templates and caches, for separate compilation and other languages (§8.5, §8A.5) |
| **Stage 0, 1, 2** | The bootstrap stages: Stage 0 built with Microsoft C# on .NET 10, Stages 1 and 2 by the native compiler itself (§9.1) |
| **M*n*, M4A** | A milestone of §13 |
| **WS-A … WS-H** | A workstream of §12 |
| **Parser, binder** | Roslyn's syntax analysis, and its semantic analysis (names, types, overloads, flow analysis), each extracted from Roslyn as source to compile natively |

### Languages, runtimes and platforms

| Abbreviation | Meaning |
|---|---|
| **.NET** | Microsoft's managed platform; here only Stage 0's host |
| **CLR** | Common Language Runtime, .NET's managed runtime |
| **CoreCLR** | The CLR of .NET (Core) |
| **CLI** | Common Language Infrastructure (ECMA-335): the standard of .NET metadata and IL; also a command-line interface, by context |
| **IL** | Intermediate Language, .NET's bytecode |
| **JIT** | Just-in-time compilation |
| **AOT** | Ahead-of-time compilation (.NET Native AOT) |
| **GC** | Garbage collection |
| **RTL** | Run-time library (Delphi's and Object Pascal's term) |
| **RAD** | Rapid application development: the component framework of the earlier draft |
| **C11** | The 2011 ISO C standard, the runtime prototype's language |
| **LINQ** | Language-Integrated Query |
| **SDK** | Software development kit |

### Compiler and code generation

| Abbreviation | Meaning |
|---|---|
| **IR** | Intermediate representation |
| **AST** | Abstract syntax tree |
| **CFG** | Control-flow graph |
| **SSA** | Static single assignment |
| **LLVM** | The compiler infrastructure the backend targets (originally "Low Level Virtual Machine") |
| **LLD**, `lld-link` | LLVM's linker, and its MSVC-compatible driver |
| **O0, O2** | Optimization levels: none, and the standard optimizations |
| **MSVC** | Microsoft Visual C++, its toolchain and ABI (`x86_64-pc-windows-msvc`) |
| **API** | Application programming interface |
| **FFI** | Foreign function interface |
| **VM** | Virtual machine |

### Runtime and object model

| Abbreviation | Meaning |
|---|---|
| **ABI** | Application binary interface: layouts, calling conventions, names |
| **RC** | Reference counting, of strings, arrays and boxes |
| **VMT** | Virtual method table |
| **RTTI** | Run-time type information |
| **POD** | Plain old data: a record with no references, laid out as declared |
| **EH** | Exception handling |
| **SEH** | Structured exception handling, Windows' exception mechanism |
| **UTF-8, UTF-16** | The Unicode encodings; strings are UTF-16 |
| **NUL** | The character U+0000 that terminates a string's payload |
| **ABA** | The hazard of an address freed and reused, so that a stale pointer seems valid again |
| **COM** | Component Object Model, Windows' binary component interface |
| **CRT** | The C run-time library |

### Files, formats and tools

| Abbreviation | Meaning |
|---|---|
| **PE, COFF** | Portable Executable, Windows' executable format; Common Object File Format, its object files |
| **DLL, EXE** | A Windows dynamic-link library, and an executable |
| **PDB** | Program database, Windows' debug symbols (portable PDB for .NET) |
| **IDE** | Integrated development environment |
| **GUI** | Graphical user interface |
| **GPL, LGPL** | The GNU General Public License, and its Lesser variant |
| **TBD** | To be decided |

**End of updated consolidated implementation plan (NC-010 incorporated; consistency review of 2026-10-30 applied; NC-002 amended: `using` frees, generic `FreeAndNil`).**
