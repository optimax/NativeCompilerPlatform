# NC-009 — Roslyn source portability program

**Status:** Approved  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), §2 (register row NC-009.1–.10), §3.3, §4.2, §4.8 (risk 5), §8.1, §8.4, §8.5, §9.3, §12 (WS-C, WS-D, WS-E), §13 (M2, M3, M5, M10, and "Work done toward M2"), §15, §16 (items 1, 3, 5, 6, 22). Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by / amends:** none.

The Plan names the sub-decisions NC-009.1 to .10 but does not list them one by one. Its register summarizes them as "Roslyn source portability program, native dependencies, ownership, metadata adapters, feasibility gates". The grouping below follows that summary; the statements are the Plan's.

## Decision

**Portability program and native dependencies** (Plan §8.4):

- Inventory the actual transitive dependencies at a pinned revision, including:
  - `System.Collections.Immutable`, generic collections, LINQ and text utilities;
  - threading, atomics, cancellation, synchronization;
  - file I/O, streams, process and environment services;
  - reflection and compiler attributes;
  - CLI metadata reading (`System.Reflection.Metadata` or equivalents);
  - generated syntax and bound-node sources and generators;
  - language features used inside Roslyn itself;
  - facilities that assume a garbage collector: weak references, `ConditionalWeakTable`, finalizers and `SafeHandle`, and object pools that rely on the collector to reclaim objects never returned to the pool.
- Use native-compatible replacements, compatibility facades, or carefully isolated patches.
- The current dependency table is a qualitative assessment, not a completed source-level inventory.

**Self-hostable subset** (Plan §9.3, §3.3):

- The self-hostable C# subset must be defined after inspecting the chosen Roslyn snapshot; its requirements are driven by real compiler source, not an aspirational minimal language.
- For any unsupported construct in that source, choose and document one of: implement it in Native C#, replace the dependency, isolate an adapter, or defer that Roslyn snapshot.
- Reflection, `dynamic`, async/await, iterators, LINQ, lambdas and advanced patterns may be deferred only if the selected compiler source and its compatibility libraries can build without them. This is a dependency-driven restriction, not an assumption that current Roslyn source avoids those features.

**Ownership** (Plan §4.8, risk 5; §4.2): Roslyn-derived code assumes managed object graphs remain reachable; for example, red syntax nodes hold parent pointers and lazily cache their children, so a syntax tree is a cyclic graph with no single owner of each node. Arenas and explicit RC ownership need empirical validation. Arena-owned compiler objects are held by non-owning references, and the arena contract governs their reclamation and finalization.

**Metadata adapters** (Plan §8.5): `.nlib` is the native package and metadata format, not a CLI assembly. A CLI metadata reader may be retained as an optional input parser without introducing CLR runtime dependence; this does not imply support for arbitrary .NET assembly execution.

**Feasibility gates** (Plan §8.1): do not build a parallel handwritten C# grammar unless the portability feasibility gate demonstrably fails and a new decision is approved. The Plan does not define "the portability feasibility gate" further; measurable portability criteria appear in WS-C's exit and in milestones M2, M5 and M10 (see Consequences).

## Consequences

- **WS-C** (Plan §12): pin a Roslyn release commit with provenance and license; enumerate compiler core and C# project sources, generated sources, and project and package references; compute reachable dependencies for lexer/parser and separately for binder/semantics; classify each as native-compatible, facade-needed, source-patch-needed, or excluded; identify C# language features used in compiler source; build a reduced managed parser harness from extracted source; compare its diagnostics and syntax trees with the pinned upstream baseline. Exit: reproducible parser extraction, a dependency report, and a measured portability gap, not merely an estimate.
- **WS-D** (Plan §12): native core and compatibility libraries, including immutable collections as required, explicit arena and persistent-object ownership policies, and validation of Roslyn-like graph sharing, cache invalidation and lifetime escape rules.
- **WS-E** (Plan §12): native metadata provider alongside optional CLI metadata input; native diagnostics for divergences; upstream-node compatibility audit and exhaustive unsupported-node diagnostics.
- **Milestones** (Plan §13): M2 (reproducible transitive graph and parser extraction; upstream comparison suite passes); M3 (native core); M5 (native parser output and diagnostics match the pinned upstream corpus); M10 (shared syntax, symbol and cache graphs survive lifetime and invalidation tests).
- **Preliminary expectation**, to be confirmed by the WS-C audit (Plan §3.3): Roslyn's compiler source uses lambdas, LINQ, iterators, pattern matching, tuples and `Span<T>`-based code throughout; plan for these as likely critical-path features of the self-hosting subset.
- **Work done toward M2** (Plan §13): on 2026-10-30 the revision was pinned and the parser audit ran ([dependency report](../architecture/roslyn-source-dependency-report.md)). The parser, extracted as source (476 of 2,223 files), compiles and parses a 12-file corpus identically to the pinned package. Its 194 .NET dependencies are classified by kind. Binding, measured the same way, keeps 77% of the C# assembly's methods, an upper bound (M6).

## Rationale

As the Plan states it:

- The dependency table is only "a qualitative assessment" (Plan §8.4); WS-C is to produce "a measured portability gap—not merely an estimate" (Plan §12).
- The deferral rule is "a dependency-driven restriction, not an assumption that current Roslyn source avoids those features" (Plan §3.3).
- The risk register lists, among others: a Roslyn dependency footprint larger than expected; Roslyn using features absent from the native subset (bootstrap circularity); managed lifetime assumptions embedded in Roslyn (crashes, leaks); and CLI assumptions in the Roslyn binder, mitigated by a native metadata provider with an optional CLI reader as data parser (Plan §15).
- The near-term sprint aims to produce "hard evidence for the highest risks", Roslyn portability among them (Plan §13.1).

The earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md)) names the greatest architectural risk as "reconciling Roslyn's standard C# assumptions with a runtime that lacks garbage collection" (draft §1).

## Open points

- Plan §16, item 1, **decided** by the user on 2026-10-30: Roslyn 5.9.0, commit `35d9211b841e7613c1d2f8f5af6d628ace696c4c`, recorded in `upstream/roslyn-pin.json` and checked out as the shallow submodule `upstream/roslyn`; C# 14 is the compatibility baseline.
- Plan §16, item 3, **decided** by the user on 2026-11-08: regions, one per stage of a build, whose objects go together when the stage ends; Roslyn's source not rewritten ([compiler ownership draft](../architecture/compiler-ownership-v1-draft.md)).
- Plan §16, item 5: the semantic IR boundary.
- Plan §16, item 6, **met** on 2026-11-04: the compiler's gap report measured the first self-hosting feature set from the selected Roslyn source, and everything Stage 1 needs is native (Plan §13, "Work done toward M12").
- Plan §16, item 22, **decided** by the user on 2026-10-30: one helper library for both stages; the WS-C audit determines which native-only operations it must supply.
- Plan §4.8, risks 5 and 6.

## Related

- [NC-008 — Bootstrap and Roslyn strategy](NC-008-bootstrap-and-roslyn-strategy.md)
- [NC-007 Rev. 2 — Object model](NC-007-rev2-object-model.md) (`.nlib`, native RTL)
- [NC-002 amendment — `using` frees](NC-002-amendment-using-frees.md) (GC-written code)
- [NC-010 — Multilanguage architecture](NC-010-multilanguage-architecture.md)
