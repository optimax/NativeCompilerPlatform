# Native C# Platform — Technical Design

**Status:** Draft architecture v0.1, **superseded in part** by `NativeCSharp-Comprehensive-Implementation-Plan.md` (the "Plan"). Where they conflict, the Plan governs; see §0.  
**Target:** Windows (`win-x64`, `win-arm64`, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`) (originally drafted for Windows x64)  
**Language:** C# syntax and most static semantics, with an explicitly documented native dialect  
**Compiler:** Roslyn-based front end, custom lowering, LLVM code generation  
**Runtime:** Native, Delphi-inspired, no CLR/JIT requirement

## 0. Status and reconciliation with the Plan

This draft predates the approved decisions NC-001 to NC-010 recorded in the Plan. It is kept for its rationale and because it is the only description of the RAD, GUI and IDE scope. Sections affected by a later decision carry a note pointing to this table.

| # | Topic | This draft | Governing decision | Plan |
|---|---|---|---|---|
| R1 | Frontend route | §3, §17, D-001: prototype Roslyn semantic-API lowering (A) against Roslyn-produced CIL (B), then choose | A pinned, minimally patched Roslyn **source** fork; IL/CLI emission is replaced by Native Semantic IR → HNIR → LNIR → LLVM. Route B is not pursued (NC-008.19–.25, NC-009) | §8.1 |
| R2 | .NET dependency of the compiler | §4, §12: the compiler may require .NET at build time; self-hosting is a long-term option | .NET 10 only as the temporary Stage 0; the shipped compiler is native, and self-hosting is on the critical path (NC-008.1) | §1.1, §9 |
| R3 | Core types for binding | §4, §8.1, §12 `NativeCs.CoreRefs`, §15: native core reference assemblies satisfy Roslyn binding | Rejected (NC-007 Rev. 1). Native core library plus `.nlib` metadata; a CLI metadata reader may remain as an optional input parser | §2, §8.5 |
| R4 | Ownership | §6.2, D-002: `new` returns an owned reference; owned/borrowed syntax; owned objects destroyed at scope exit | Ordinary class references are non-owning; destruction is explicit through `Object.Free`; nothing is freed automatically at scope exit except a `using` resource (NC-002 as amended) | §2.2, §4.2, §4.7 |
| R5 | `using` | §6.2, D-002: deterministic cleanup for owned native objects | Close in effect: `using` disposes and then frees its native class resource, as `try … finally Free`, without owned/borrowed annotations (NC-002 as amended on 2026-10-30) | §2.2, §4.7 |
| R6 | Destruction API | §6.3: `Destroy`, idempotence left to the runtime | Null-safe `Object.Free`, virtual destructor chain, debug allocation registry (NC-002, NC-003, NC-003.1); generic `FreeAndNil<T>` (NC-002 as amended) | §2.2, §4.7, §5.1 |
| R7 | Root type and heap objects | §5.1, §10, D-003: `NativeObject` root; strings and arrays are buffers without a type pointer | Universal pointer-sized `object`; every heap object (class, string, array, box, delegate) starts with a TypeDescriptor/VMT pointer (NC-007 Rev. 2) | §4.1 |
| R8 | Strings and arrays | §6.1, §6.4, D-005: string buffer header; array as descriptor plus storage; atomic or non-atomic reference counts | Header-addressed RC objects with atomic reference counts (NC-004 as amended); exact offsets remain open | §2.1, §4.4, §4.5, §16 item 2 |
| R9 | Interfaces | §6.1: pointer pair or tagged handle, per interface kind | Fat reference (object pointer, dispatch pointer) with polymorphic lifetime operations | §4.6 |
| R10 | Destructor syntax | §8: finalizers rejected | `~ClassName()` is a deterministic native destructor, not a finalizer (NC-003) | §3.2, §5.1 |
| R11 | Generics across modules | §7, D-004: explicit exports or stable instantiation ownership | Versioned NIR templates in `.nlib` packages; closed-world executables first (NC-005) | §6 |
| R12 | Exceptions | §8, §13 Phase 3: after the initial milestone | Early Windows x64 EH feasibility gate before the language surface grows (NC-006) | §7, §13 M4A |
| R13 | Linker | §4: LLD or link.exe, to be evaluated | `lld-link` (Windows), `ld64.lld` + `llvm-lipo` (macOS), `ld.lld` (Linux) | §16 item 14 |
| R14 | Array covariance | §6.4: do not inherit CLR covariance | Full covariance deferred, with its schedule still open | §4.5, §16 item 11 |
| R15 | Plan of work | §12 layout, §13 phases, §15 risks, §17 next experiment | Proposed layout, milestones M0–M16, risk register, coordinated feasibility tracks | §10, §13, §15, §18 |
| R16 | Multiple languages | Not covered | Independent frontends over a language-neutral IR (NC-010) | §8A |

**Not covered by the Plan.** The Plan does not specify the RAD component framework (§10), the GUI layer (§9 layer 6, D-009) or IDE integration (§11). After self-hosting landed, the user approved a native Windows GUI framework (`Native.UI.Windows` v1/v2, `CodeEditor`), `NuiformGen`, and a visual `FormDesigner` (Plan §16, item 20; now in sibling repository `..\Native.UI`), while cross-platform GUI (`Native.UI.Mac`, `Native.UI.Linux`) and a full IDE remain deferred. The performance and robustness checks of §14 are carried into the Plan as a proposal (Plan §14.6).

## 1. Executive summary

Build a Delphi-like native application development platform using C# syntax, a small native runtime, compile-time generic specialization, predictable object layouts, deterministic ownership, and eventually a RAD component framework and visual designer. The project does **not** initially target Delphi binary compatibility, arbitrary .NET assembly compatibility, or VCL compatibility. It aims to reproduce the *development and execution model*, not the proprietary toolchain.

The greatest architectural risk is not LLVM code generation; it is reconciling Roslyn's standard C# assumptions with a runtime that lacks garbage collection. Accordingly, the design deliberately separates **language compatibility**, **native ABI**, **ownership rules**, and **library compatibility**. No unsupported promise of full C# conformance should be made.

## 2. Goals and non-goals

### Goals

1. Native Windows x64 and x86 EXEs and DLLs, with no installed .NET runtime and no JIT.
2. Familiar C# syntax, IDE editing and diagnostics, classes, properties, interfaces, delegates, and useful generics.
3. Delphi-inspired class layout: object header containing a type/VMT pointer, inherited fields followed by derived fields, metadata outside instances.
4. Explicit, deterministic object lifetime; reference-counted immutable strings and dynamic arrays where practical.
5. Ahead-of-time specialization of generics, stable native interop, small runtime and incremental compilation.
6. RAD component model: owner-managed components, published/designable properties, events, persistence and a form designer.
7. Debuggable native code, practical diagnostics and measurable fast edit-build-run cycles.

### Non-goals for v1

- Binary compatibility with Delphi DCUs, BPLs, VCL objects or generic instantiations.
- Running arbitrary NuGet packages, reflection emit, `dynamic`, expression-tree compilation, or arbitrary CoreCLR-dependent libraries.
- Automatic memory safety equivalent to tracing GC.
- Full support for `async`/`await`, LINQ expression trees, source generators, or every current C# feature in the first milestone.
- Cross-platform GUI or Linux/macOS backends in the first release.

## 3. Architectural overview

```text
C# source + project + native core reference assemblies
             |
     Roslyn syntax / binding / diagnostics
             |
   Front-end adapter and semantic lowering
             |
   NativeC# IR (typed, ownership-aware)
             |
    ABI layout + generic specialization
             |
      LLVM IR / verification / passes
             |
        LLVM object generation
             |
       LLD + native runtime + Win32
             |
          Windows x64 EXE/DLL
```

**Two candidate front-end strategies:**

- **A — Roslyn syntax/semantic APIs to custom IR (preferred long-term):** greater control over native semantics, but Roslyn does not expose a supported complete lowered backend. Requires implementing lowerings for many C# constructs and careful handling of Roslyn internal assumptions.
- **B — Roslyn-produced CIL to native IR (preferred bootstrap experiment):** reuse Roslyn's lowering for lambdas, iterators and other features. Requires a minimal reference-assembly surface and mapping CIL operations/metadata to a different native object and lifetime model. IL does not encode the ownership discipline needed for deterministic destruction.

**Decision D-001:** Prototype both on the same small language corpus; select the implementation route after objective measurements. Do not commit the full architecture to an untested Roslyn extension point.

> **Superseded (§0, R1).** D-001 is resolved: the frontend is a pinned Roslyn source fork, not either route above.

## 4. Compiler subsystems

| Subsystem | Responsibility | Initial implementation |
|---|---|---|
| CLI/build driver | Projects, dependency graph, compiler switches, diagnostics | C#/.NET host tool |
| Front end | Parsing, binding, type checking | Roslyn |
| Native core contracts | Predefined types required for C# binding | Minimal metadata/reference assemblies |
| Lowering | Normalize expressions, control flow, constructors, properties, delegates | Custom typed IR or IL reader |
| Type/layout engine | Size, alignment, field offsets, inheritance, VMT | Deterministic ABI service |
| Generic instantiator | Type/method substitutions, caching, recursion limits | AOT monomorphization |
| Ownership analyzer | Lifetimes, escapes, cleanup, unsafe operations | Conservative diagnostics initially |
| LLVM emitter | LLVM IR, calls, control flow, debug locations | LLVM C API bindings |
| Runtime | Allocation, destruction, strings, arrays, metadata, exceptions | Native C/C++ or carefully defined ABI modules |
| Linker | COFF objects, CRT/Win32 imports, entry point | LLD/link.exe evaluation |

The compiler itself may require .NET at build time; **generated programs must not**.

> **Superseded (§0, R2, R3, R13).** Only the temporary Stage 0 compiler may require .NET; core reference assemblies are rejected; the linker is `lld-link`.

### 4.1 Intermediate representation

Use an SSA-friendly typed IR with explicit operations for:

- `alloc_object`, `call_constructor`, `destroy_object`, `release_owned`;
- `load_field`, `store_field`, `virtual_call`, `interface_call`;
- `retain_string`, `release_string`, `retain_array`, `release_array`;
- `invoke`, `landing_pad`, `cleanup` for exceptions;
- `generic_instance`, `type_handle`, `runtime_type_test`;
- native imports and calling conventions.

Maintain source spans, nullability/ownership metadata, and stable symbol identities. Validate the IR before LLVM emission. Avoid baking LLVM-specific types into the front end.

### 4.2 Incremental builds

Compilation unit: initially a source module plus dependency signature; later per-method IR/object caches. Cache keys include compiler version, target triple, ABI version, source hash, transitive public signatures, generic instantiations, runtime ABI and optimization settings. Invalidate conservatively before optimizing invalidation granularity. Measure cold and warm builds independently.

### 4.3 Debug and release modes

- **Debug:** LLVM `-O0`, source-level debug locations, no LTO, deterministic symbol names, fast linking.
- **Release:** LLVM `-O2`, optional LTO, dead-code elimination, optional profile-guided optimization.
- Both modes preserve identical externally visible ABI and object layout.

## 5. Native ABI v0.1 (proposed, not Delphi ABI)

**Target:** `x86_64-pc-windows-msvc`; little-endian, 64-bit pointers, Windows x64 calling convention for native external calls. Internal calls may use a private convention only if wrappers are generated at every external boundary.

NOTE: Native x86 compilation is also desirable. The compiler can be 64-bit, but it must support both x86 and x64 targets.

### 5.1 Class instances

```text
address +0x00 : TypeInfo*/VMT* (8 bytes)
address +0x08 : inherited instance fields, if any
                own fields, each aligned per ABI layout rules
                trailing padding to object alignment
```

- `NativeObject` has an 8-byte instance header, with no user fields.
- Inherited fields retain offsets in descendants; new fields append after the base's storage extent.
- Default field order is **declaration order in the native dialect**, unlike ordinary CLR layout guarantees. Explicit layout may be introduced separately.
- Field alignment: natural alignment capped by a specified packing policy; specify all primitive widths (`bool` = 1 byte in native fields, `char` = UTF-16 code unit, `nint` = pointer-sized).
- `sizeof(class)` is not exposed as C# `sizeof`; provide an ABI inspection API.
- Allocation header for allocator bookkeeping, if required, resides **before** the object pointer, not in the public instance layout.

> **Note (§0, R7).** Under NC-007 Rev. 2 the root is the universal `object`, and strings, arrays, boxes and delegates also start with the TypeDescriptor/VMT pointer.

### 5.2 VMT/type descriptor

A type descriptor contains ABI version, base-type pointer, instance size/alignment, class name, destructor, RTTI pointer, interface dispatch map, and virtual slot table. Use a fixed documented descriptor structure and **append-only virtual slot allocation** across inheritance. Exact negative VMT offsets are deliberately not copied from Delphi at this stage.

Virtual dispatch is an indirect call through a known slot; nonvirtual methods are direct calls. Interface dispatch uses interface IDs and explicit maps, with ABI thunks when necessary. `object` is the root native reference type.

### 5.3 Native calls and interoperability

Support `extern` functions with explicit DLL names, entry points and calling conventions; marshal UTF-16 strings through explicit wrappers. Public DLL exports must use stable unmangled names or an exported manifest. Do not expose compiler-private generic instantiations or unstable class layouts across independent modules until an ABI/versioning protocol is defined.

### 5.4 Example layout

For `class Person { public int Age; public double Height; }`, an illustrative x64 layout is VMT at `0`, `Age` at `8`, padding at `12`, `Height` at `16`, size `24`. Tests, not assumptions, are authoritative for each supported compiler target.

## 6. Memory and ownership model

This is a **new C# dialect**: replacing tracing-GC object lifetimes with manual lifetimes is not standard C# semantics.

> **Superseded in large part (§0, R4–R10, R14).** The approved object and ownership model is in Plan §4 and §5. In particular, nothing is destroyed automatically at scope exit except a `using` resource, which is disposed and then freed (Plan §4.7).

### 6.1 Type categories

| Category | Representation | Lifetime |
|---|---|---|
| Class | Pointer to native object | Explicit destroy / owner-managed |
| Struct | Inline value, or stack/local | Lexical/value semantics |
| `string` | Immutable UTF-16 logical value, ref-counted buffer | Compiler-managed retain/release |
| Dynamic array | Native descriptor + ref-counted storage | Compiler-managed retain/release; element policy specified |
| Interface | Object pointer + dispatch pointer or tagged handle | Explicitly specified per interface kind |
| Delegate | Function + environment representation | Owned or reference-counted environment |

### 6.2 Ownership rules, first proposal

- A `new` class expression returns an **owned reference**.
- Assignment of an owned reference to a plain local or field does not silently transfer ownership; transfer must be explicit or recognized by the compiler.
- Ordinary class references are **borrowed/non-owning** by default. The compiler should warn when a borrowed reference may outlive its owner.
- A `using` statement provides deterministic cleanup for owned native objects, but should not be treated as a general substitute for lifetime analysis.
- A component owner takes explicit responsibility for child destruction.
- Escaping borrows, shared mutable ownership, cycles and callbacks require specified policies; unsafe escape hatches remain possible.

**Open design decision D-002:** Choose concrete ownership syntax (`owned`, `borrowed`, attributes, library wrappers, or compiler-recognized `using`) after prototyping diagnostics and IDE ergonomics. Avoid promising sound static lifetime checking without a proven analysis.

### 6.3 Destruction and exceptions

Destruction is deterministic for owned objects, executed in reverse scope order during normal and exceptional exits. Constructors that fail must clean up initialized fields. Explicit `Destroy` is idempotent only if the runtime chooses to make it so; dangling aliases remain invalid. A debug allocator should poison freed objects and detect double frees where possible.

### 6.4 Strings and arrays

The logical `string` type is immutable. Backing storage may be shared via atomic or non-atomic reference counts, depending on threading policy; no mutation may be observable through aliases. A string buffer has length, capacity/flags if needed, reference count and UTF-16 data, with a terminal NUL for Win32 convenience. String interning and static literals need special lifetime tags. Arrays require separately specified covariance, slicing, bounds checks and element destruction; **do not inherit CLR array covariance accidentally**.

## 7. Generics

Use ahead-of-time monomorphization for both value and reference type arguments in v1. Each closed instantiation receives a deterministic symbol identity and, when required, a unique type descriptor and method bodies. Instantiation caching prevents duplicates across a link unit. Handle recursive generic types by interning a type shell before completing its members.

Constraints (`class`, `struct`, `new()`, interfaces) are checked at compile time. The runtime does not support open generic instantiation. Code size is monitored, and optional later deduplication may share machine code only when layouts and semantics permit. Generics across DLL boundaries require explicit exports or stable instantiation ownership.

> **Note (§0, R11).** Cross-module generics use versioned NIR templates in `.nlib` packages (Plan §6).

## 8. Language compatibility profile

**Initial supported subset:** primitive types, structs, classes, constructors, inheritance, virtual/override, interfaces, properties, indexers, methods, static members, control flow, exceptions (after initial milestone), basic generics, delegates/events (later milestone), lambdas after closure runtime exists, nullable value types after generic specialization is stable.

**Initially rejected or restricted:** `dynamic`, `Reflection.Emit`, arbitrary reflection-driven construction, expression-tree execution, runtime code generation, unbounded unsafe reflection, CLR threading APIs, general `async`/`await`, finalizers, and libraries expecting CoreCLR.

The compiler must produce explicit diagnostics for unsupported constructs rather than silently compiling them with incorrect behavior. Publish a conformance matrix by feature and language version.

> **Superseded in part (§0, R3, R10, R12).** The supported subset is now driven by what the selected Roslyn source needs for self-hosting (Plan §3.3, §9.3); `~ClassName()` is a native destructor; exceptions are an early gate. §8.1's reference assemblies are rejected.

### 8.1 Predefined types

Roslyn needs recognizable `System.Object`, `System.String`, `System.ValueType`, `System.Enum`, `System.Array`, delegates, exceptions and compiler-known attributes. Provide **native core reference assemblies** to satisfy binding, but map them to native runtime implementations. These reference assemblies are compiler inputs, not runtime CLR dependencies. Verify each Roslyn feature against the exact required metadata surface.

## 9. Runtime library

Proposed layers:

1. **Core:** allocator, object creation/destruction, type descriptors, diagnostics.
2. **Managed values:** UTF-16 strings, dynamic arrays, reference counting, managed fields.
3. **Language services:** exception objects/unwinding, interfaces, delegates, generic metadata.
4. **System:** files, streams, collections, clocks, threads, synchronization, Unicode conversion.
5. **Component:** ownership tree, property metadata, event binding, serialization.
6. **GUI:** Win32 message loop, windows/controls, DPI, themes, accessibility, resources.

Keep a small C ABI between compiler-generated code and runtime functions. Version it. Minimize hidden global state and specify initialization/finalization order for static data.

## 10. RAD component framework

> **Note (§0).** Not covered by the Plan; deferred until after the first usable compiler (Plan §16, item 20). Under NC-007 Rev. 2 the root of the hierarchy below is `object`, not `NativeObject`.

Proposed conceptual hierarchy:

```text
NativeObject
  PersistentObject      // RTTI + property persistence
    Component            // owner, name, component registry
      VisualControl      // bounds, parent, visibility, events
        WindowControl    // HWND-backed controls
          Form
```

The design-time metadata schema should include property name/type/default/category, editor hints, serialization rules, event signatures and component dependencies. Prefer an independent textual form resource format (JSON-like or a dedicated compact format), not DFM binary compatibility. The designer runs out of process or in an isolated host to protect the IDE from component crashes. Provide undo/redo, snap/grid, selection, hierarchy and code-behind generation only after runtime component creation works.

The GUI framework should first wrap actual Win32 controls, use per-monitor DPI awareness, handle Unicode and keyboard navigation, and support modern Windows themes. VCL API parity is not a v1 goal.

## 11. IDE and developer workflow

> **Note (§0).** Not covered by the Plan; deferred until after the first usable compiler (Plan §16, item 20).

Use existing editor infrastructure initially (Visual Studio Code extension or Visual Studio integration) rather than writing an IDE before the compiler works. Offer a project system, native compiler invocation, language diagnostics, build tasks, debug launch configuration, and component metadata browsing. For native debugging, emit CodeView/PDB data where supported by LLVM/Windows tooling; validate with actual Windows debuggers. Later, a RAD shell can embed an editor and visual designer.

## 12. Repository layout

> **Superseded (§0, R15).** See Plan §10.

```text
nativecs/
  docs/
    architecture.md
    abi.md
    ownership.md
    language-support.md
    decisions/
  src/
    NativeCs.Cli/
    NativeCs.FrontEnd/
    NativeCs.IR/
    NativeCs.Semantics/
    NativeCs.Layout/
    NativeCs.Generics/
    NativeCs.Llvm/
    NativeCs.Linker/
    NativeCs.CoreRefs/
    runtime/core/
    runtime/strings/
    runtime/components/
    runtime/win32/
    tools/abi-inspector/
  tests/
    language/
    layout/
    ownership/
    generics/
    codegen/
    interop/
    benchmarks/
  samples/
    hello-native/
    counter/
    generic-vector/
    win32-window/
```

Compiler projects target a supported .NET SDK; the runtime can use C/C++ initially, while a self-hosted native C# runtime is a long-term option.

## 13. Phased delivery and acceptance criteria

> **Superseded (§0, R15).** See Plan §13. Phases 4 and 5 have no counterpart in the Plan (§0, "Not covered by the Plan").

### Phase 0 — Feasibility spikes

- Produce an LLVM-generated Windows x64 console EXE without CLR dependencies.
- Establish minimal Roslyn predefined-type metadata and compile a basic class.
- Compare semantic-API lowering against Roslyn-IL lowering on a common test corpus.
- Verify COFF/PDB/linker/debugger integration and build timings.

**Gate:** demonstrate an end-to-end pipeline, document unsupported semantics and select a front-end path.

### Phase 1 — Native object core

- Root object, allocator, deterministic layout, constructors, fields, methods, destruction.
- Inheritance, virtual dispatch, ABI inspection tool.
- Native imports and console output via Win32.

**Gate:** `Counter` and inheritance examples execute correctly; layout tests verify every field and VMT slot; generated binary runs on a clean Windows machine without .NET.

### Phase 2 — Generics and managed values

- Specialized generic classes/methods, constraints, instantiation cache.
- Immutable strings, dynamic arrays, reference-count cleanup.
- Debug ownership diagnostics.

**Gate:** generic collections, nested instantiations and lifetime stress tests pass; memory leaks and use-after-free are measured under instrumentation.

### Phase 3 — Language runtime

- Interfaces, delegates/events, exception unwinding, closures, richer RTTI.
- Compiler errors for unsupported features.

**Gate:** a published feature matrix and deterministic regression suite.

### Phase 4 — Native component framework

- Components, ownership, metadata, persistence, Win32 controls, forms.

**Gate:** build and run a form with buttons, labels, edit fields, events and serialized layout.

### Phase 5 — RAD tooling

- Visual designer, property inspector, component palette, native debugger integration, packaging.

**Gate:** create, visually edit, debug and distribute a small GUI application end to end.

## 14. Validation strategy

> **Note (§0).** The Plan's test plan (Plan §14) governs; the performance and security items below are carried into it as Plan §14.6.

- **Golden layout tests:** sizeof, alignof, inherited offsets, VMT slots, dispatch, primitive widths.
- **Semantic differential tests:** compare C# behavior where intended to match Roslyn/.NET; document divergences.
- **Lifetime tests:** early returns, exceptions, ownership transfer, cycles, aliasing, strings/arrays, component trees.
- **Generics tests:** nested, recursive, constrained, cross-module and code-size stress.
- **Native ABI tests:** C exports/imports, callback conventions, stack alignment, PDB debugging.
- **Performance:** cold/warm build latency, binary size, startup, allocation throughput, virtual calls, generic code bloat.
- **Security:** malformed metadata/IL, integer overflow in layouts, unsafe pointer boundaries, library loading.

Track performance relative to a Delphi release build and .NET Native AOT, using matched workloads and explicitly documented optimization levels. Do not assume LLVM will beat either.

## 15. Key risks and mitigations

> **Superseded (§0, R15).** See Plan §15. The reference-assembly mitigation below no longer applies (§0, R3).

| Risk | Impact | Mitigation |
|---|---|---|
| Roslyn has no supported replacement backend | Very high | Two feasibility spikes; isolate front-end adapter |
| No-GC C# semantics produce dangling references | Very high | Explicit ownership rules, diagnostics, instrumented runtime |
| C# core types depend on CLR metadata expectations | High | Minimal reference assemblies, feature-by-feature validation |
| LLVM debug/link integration is complex | High | Test COFF/PDB/debugger in Phase 0 |
| Generic specialization causes code bloat | Medium | Instantiation cache, optional identical-code folding |
| Exceptions and callbacks complicate cleanup | High | Explicit cleanup IR, platform unwinding tests |
| RAD designer dominates effort | High | Defer designer until component framework is stable |
| LLVM compilation is slower than Delphi | High | Fast debug mode, IR/object caching, incremental compilation |
| Cross-DLL object lifetime ambiguity | High | ABI versioning, explicit allocator ownership and wrappers |

## 16. Decisions to resolve before implementation

- **D-001 Front end:** semantic API lowering vs CIL bootstrap. *Resolved: Roslyn source fork (§0, R1).*
- **D-002 Ownership syntax:** how owned/borrowed references are expressed and checked. *Resolved: non-owning references and explicit destruction (§0, R4).*
- **D-003 Class inheritance:** whether all classes derive from native `object`, and how root type maps to Roslyn's `System.Object`. *Resolved: universal `object` with a common header (§0, R7).*
- **D-004 Generic ABI:** closed instantiation identity, cross-module symbol naming and linkage. *Partly resolved by NC-005; naming and linkage open (Plan §16, items 4 and 8).*
- **D-005 String ABI:** header format, atomic reference counting and interop conventions. *Partly resolved: header-addressed, atomic reference counts (§0, R8); exact layout open (Plan §16, item 2).*
- **D-006 Exceptions:** Windows SEH/unwind model and cleanup lowering. *Partly resolved by NC-006; lowering strategy open (Plan §16, item 9).*
- **D-007 Module format:** static linkage initially; shared runtime and native packages later. *Resolved: `.nlib` modules, closed-world executables first (§0, R11); the format decided by the user, 2026-11-06 (Plan §16, item 4; `Documents/architecture/nlib-v1-draft.md`).*
- **D-008 Language scope:** explicit C# version and supported feature matrix. *Open (Plan §16, items 1 and 6).*
- **D-009 GUI stack:** raw Win32 wrappers first; custom-drawn controls later. *Deferred until after the first usable compiler (Plan §16, item 20).*

## 17. Recommended immediate next experiment

> **Superseded (§0, R1, R15).** See Plan §18.

Implement `NativeCs.Spike` that takes a tiny C# class, emits a native object layout and calls LLVM to produce a Windows x64 object file. The test executable should create a `Counter`, invoke `Increment`, print its value using an imported Win32 function, and destroy it. Run the same source through (A) Roslyn semantic lowering and (B) Roslyn IL lowering, recording engineering complexity, output size, compilation latency and source debugging quality. This experiment resolves the project's largest compiler architecture uncertainty before the runtime and RAD layers grow.

## 18. References

- Roslyn: https://github.com/dotnet/roslyn
- Roslyn compiler platform SDK: https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/
- LLVM Language Reference: https://llvm.org/docs/LangRef.html
- LLVM C API: https://llvm.org/doxygen/group__LLVMC.html
- LLVM GC integration: https://llvm.org/docs/GarbageCollection.html
- .NET Native AOT design and implementation: https://github.com/dotnet/runtime/tree/main/src/coreclr/tools/aot
- Mono LLVM backend: https://www.mono-project.com/docs/advanced/runtime/docs/llvm-backend/
- Microsoft x64 calling convention: https://learn.microsoft.com/en-us/cpp/build/x64-calling-convention
- Delphi documentation: https://docwiki.embarcadero.com/RADStudio/en/Main_Page

---

*This is a proposed engineering design, not a claim that Roslyn currently supports a plug-in LLVM backend or that ordinary C# code can safely run without a garbage collector unchanged.*
