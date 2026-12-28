# NC-010 — Multilanguage architecture

**Status:** Approved (NC-010.1–.10). The Plan's update of 2026-10-14 records the approval. NC-010.3 confirmed by the user on 2026-11-16, with how a crossing is declared (below).  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), header, opening note, §1, §1.1 (invariants 11–14), §2 (register row NC-010.1–.10), §8.2 ("Relationship to NC-010"), §8A, §10, §13 (M2A, M15, M16, sequence note), §15, §16 (items 4, 8, 15–19, 21), §17, §18 (Track 3). Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by / amends:** none. NC-010 generalizes the compiler platform to multiple source languages without changing the Native C# bootstrap priority (Plan, opening note).

## Decision

The approved requirements (Plan §8A.8), each with what the Plan states for it:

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

The Plan states the content of these requirements in §8A.1–§8A.7 without numbering it; the assignment of its statements to NC-010.1 to .10 below is this record's.

**NC-010.1 — Independent language frontends** (invariant 11; Plan §8A.1). The platform hosts independent source-language frontends over one shared native compilation infrastructure. The shared core, HNIR/LNIR, optimization and LLVM backend do not depend on Roslyn or any specific source-language AST. The Roslyn-derived semantic IR adapter is frontend-local and must not become the platform's universal type or symbol system.

**NC-010.2 — Language-neutral HNIR and LNIR** (Plan §8A.1, §8A.4, §8.2):

- HNIR represents typed values, calls, memory, control flow, exceptions, generic specialization requirements and lifetime effects. LNIR lowers these to explicit CFG/SSA, ownership, cleanup and EH edges, ready for LLVM.
- The shared IR must not expose Roslyn syntax nodes, bound nodes, or C#-specific `using`/property constructs as required backend primitives. Language-specific constructs lower into common operations while preserving their semantics; C# `using` and Pascal `try..finally`, for example, both lower to shared cleanup semantics. Source-language-specific overload resolution and implicit conversions finish in the frontend.
- The verifier checks types, ownership transfer, cleanup paths, valid control-flow edges, ABI calls and cross-module type identity without knowledge of which frontend produced the IR. Every IR entity records source-language provenance for diagnostics and debugging without making the backend language-dependent.
- The Native Semantic IR is internal to the C# frontend and isolates upstream Roslyn changes; HNIR is the language-neutral contract that every frontend produces and the backend consumes. Nothing in the Native Semantic IR may become a backend requirement unless it is expressible in language-neutral HNIR.

**NC-010.3 — Three type layers** (invariant 12; Plan §8A.2):

| Layer | Purpose | Examples |
|---|---|---|
| **Source-language type** | Language-specific identity, overload resolution, visibility, implicit conversions, generic rules | C# `string`; Pascal `UnicodeString`; Pascal `set of` |
| **Canonical runtime type** | Shared runtime storage/ownership, type descriptor and dispatch operations | RC UTF-16 string object, native class object, boxed value |
| **ABI type** | Concrete size, alignment, calling convention, symbol/export contract, cross-module compatibility | Windows x64 pointer, record layout, interface pair |

Two source types must not be considered interchangeable simply because they have the same machine layout. Any cross-language conversion requires a declared semantic conversion or ABI adapter. The approved common object header applies to objects participating in the shared Native Compiler Platform object model; it does not silently redefine every external Pascal compiler's existing binary layout.

**How a crossing is declared** (confirmed by the user on 2026-11-16, answer (a) to TO-DO "Platform: The Three Type Layers Across Languages"; the audit, `Documents\DevTools-Audit.md`, section 3.4). The rule stands, and it is met by declared mappings, not by conversions at run time:

- Each type that crosses keeps its identity in the `.nlib`'s neutral declarations (NC-010.5), which are the declared mapping between the source types and the runtime type: a Pascal enumeration is declared as an enumeration, with its values, and seen as one in C#; an array of it is an array of that enumeration; Pascal's `ByteBool`, `WordBool` and `LongBool` are types of their own. So nothing crosses by its bytes alone.
- Where the two languages' types share HNIR's runtime type and their semantics agree, the code passes the value as it is: no thunk, wrapper or conversion at run time.
- A conversion function is declared only where the two languages' semantics differ.
- HNIR's nominal types remain the runtime layer, and the ABI layer is the backend's (the object ABI and the layout hash); neither is the cross-language contract by itself.

**NC-010.4 — Versioned frontend contract** (Plan §8A.3). A versioned interface with capability negotiation for: (1) language identifier, dialect/version, target and feature capabilities; (2) source ingestion, parsing, diagnostics and declaration discovery; (3) module imports and native metadata resolution; (4) source-type to canonical-runtime/ABI-type mappings; (5) lowering of semantically validated declarations and bodies into shared HNIR; (6) source spans, debug scopes, incremental dependency fingerprints and exported declarations; (7) explicit errors for unsupported source features and ABI conversions. A minimal conceptual signature is `ILanguageFrontend.Compile(SourceModule, Options) -> FrontendResult`; the exact API remains to be designed. The backend consumes verified HNIR/LNIR, not frontend-private objects. Version compatibility is checked before loading or using frontend outputs.

**NC-010.5 — Multilingual `.nlib` metadata** (invariant 13; Plan §8A.5). The native module format must support: language ID, dialect and language version, module identity and ABI version; public declarations, canonical runtime types, ABI layouts, calling conventions and symbol mangling; type descriptors, class inheritance, interface maps, construction/destruction and ownership contracts; generic specialization templates and feature/capability requirements; language-specific metadata extensions without forcing other frontends to interpret them; exception boundary rules, runtime adapters, dependency and compatibility hashes.

**NC-010.6 — Shared runtime with language adapters** (Plan §8A.6). Keep the approved core header, allocation, RTTI, dispatch, polymorphic ownership and EH mechanisms. Add language-specific adapters for source-visible construction/destruction conventions, strings and dynamic arrays, managed records, interface lifetime rules and exception mapping. Do not assume Delphi and Free Pascal use identical semantics or layouts. How it is built, as the user decided on 2026-11-16 (Plan §8A.6, "As decided"): one shared kernel, the one HNIR and the backend give every language, and above it two run-time libraries by design, each in its own language and idiom, sharing generated data and ported algorithms from one source.

**NC-010.7 — Initial restricted cross-language ABI subset** (Plan §8A.5): ordinary scalar parameters and results, explicitly laid-out POD records, opaque handles, explicitly versioned native object pointers, and designated UTF-16 string adapter functions. More complex types (managed records, native generic instances, Pascal sets, closures/method pointers, variant records, dynamic arrays, exceptions across language boundaries) require separate conformance and ABI decisions. Shared runtime object identity does not automatically guarantee source-language compatibility. Interoperability across DLL boundaries must use agreed allocator ownership, destructor responsibilities, type descriptors and exception policies; until exception interoperation is proven, language and foreign ABI boundaries must catch and translate errors rather than unwind across an unsupported boundary.

**NC-010.8 — Native C# first and self-hosting language** (invariant 14; Plan §1, §8A.1). Native C# remains the first implemented frontend and the compiler's self-hosting language, and its self-hosting stays on the critical path. Object Pascal is a planned future frontend, not a committed initial implementation; no Pascal frontend implementation is required to complete the initial C# self-hosting milestone.

**NC-010.9 — Investigate Pascal compiler sources and dialects** (Plan §8A.7). Before implementation, choose and document a target dialect (for example Delphi-compatible Object Pascal or a specified Free Pascal mode), supported language version, expected compatibility level, and licensing constraints. Evaluate available compiler source such as Free Pascal for parser and semantic reuse; this is an investigation, **not** an approved choice of implementation. The Free Pascal compiler source is GPL-licensed (its run-time library uses a modified LGPL), so reusing it would bring GPL obligations to the Pascal frontend and possibly to the distributed compiler; licensing must be settled before any source is reused. Begin Pascal work only after the common frontend contract and shared IR have executable conformance tests. Avoid implementing two production frontends concurrently during the C# bootstrap.

**NC-010.10 — Cross-language conformance tests before interoperability** (invariant 13; Plan §8A.5). Interoperability is opt-in and validated. Types beyond the initial ABI subset require separate conformance and ABI decisions. M16's acceptance criteria (Plan §13) are the Plan's interoperability tests: calls with scalars, POD records, opaque handles and approved string adapters across modules, with ownership, diagnostics and ABI rejection tests.

**Implementation status** (Plan §8A.8): approved architecture; the frontend contract, Pascal dialect, multilingual metadata schema and interoperability details remain to be designed and tested.

## Consequences

- **M2A** (Plan §13), before NIR implementation: the frontend contract, three-layer type model, language-neutral IR schema and `.nlib` envelope; acceptance is frontend-independent IR verifier tests, a C# adapter smoke test, and rejection of a version mismatch. M2A is an architecture gate, not a demand to implement the Pascal frontend before C# code generation.
- **M15 and M16** (Plan §13) are future milestones and must not delay Stage 1/2 self-hosting. M15: a dialect, source and licensing report and a frontend spike in which a Pascal sample lowers to shared HNIR. M16: Pascal-to-C# and C#-to-Pascal calls in the ABI subset, with ownership, diagnostics and ABI rejection tests.
- **First C# release** (Plan §17): shared IR and backend must remain language-neutral, and the frontend API and `.nlib` envelope must be versioned. A functioning Pascal frontend and cross-language calls are not prerequisites.
- **Layout** (Plan §10, proposed): the shared projects are kept apart from the C# frontend, carry the `NativeCompiler` prefix, and must not reference Roslyn; the frontend contract has its own project; Native Pascal projects (`NativePascal.*`) come only after M15.
- Work: sprint step 8 and Track 3, to specify the frontend contract and type-layer separation and prototype a frontend-independent HNIR verifier, and to show the backend accepting a small IR module without importing Roslyn types (Plan §13.1, §18).

## Rationale

As the Plan states it, in its risk register (Plan §15):

- "Roslyn types leak into shared IR/backend" would block a Pascal frontend; mitigation: enforce the frontend contract and language-neutral IR verifier at M2A.
- "Same layout incorrectly treated as same type" leads to unsafe cross-language calls; mitigation: separate source, runtime and ABI identities and require adapters.
- "Cross-language memory/EH incompatibility" risks corruption or unwind failure; mitigation: start with a restricted ABI, with ownership and exception boundary tests.
- "Pascal dialect ambiguity" risks unbounded compatibility claims; mitigation: select and version an explicit dialect before implementation.
- "Multilanguage scope delays self-hosting"; mitigation: C# remains the critical path, with Pascal milestones after the shared architecture gate.

The licensing constraint on Free Pascal source is stated in Plan §8A.7. The earlier draft does not cover multiple languages (draft §0, R16).

## Open points

- Plan §16, item 15: the frontend contract (version negotiation, capability model, diagnostics, incremental-compilation API).
- Plan §16, item 16: the extensible multilingual `.nlib` schema with ownership and ABI descriptors; item 4, the native metadata format.
- Plan §16, item 17: the Pascal dialect, feature coverage and compiler-source licensing.
- Plan §16, item 18: the interop policy (cross-language type mappings, runtime adapter semantics, exception translation, allocation rules).
- Plan §16, item 19: the timing of Pascal feasibility and implementation after the C# critical-path milestones.
- Plan §16, item 8: cross-module ABI policy.
- Plan §16, item 21, **decided** by the user on 2026-10-30: the solution lives in DevTools; **Native Compiler Platform** is the official full name, **Native C#** the C# branch and **Native Pascal** the Pascal branch; project prefixes `NativeCompiler`, `NativeCSharp` and `NativePascal` follow. Executable names are still open.

## Related

- [NC-008 — Bootstrap and Roslyn strategy](NC-008-bootstrap-and-roslyn-strategy.md) (Native Semantic IR; self-hosting)
- [NC-007 Rev. 2 — Object model](NC-007-rev2-object-model.md) (common object header)
- [NC-005 — Generic specialization](NC-005-generic-specialization.md) (`.nlib` templates)
- [NC-006 — Native exceptions](NC-006-native-exceptions.md) (exception boundaries)
- [NC-002 amendment — `using` frees](NC-002-amendment-using-frees.md) (shared cleanup semantics)
