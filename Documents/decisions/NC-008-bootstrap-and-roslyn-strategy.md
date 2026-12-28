# NC-008 — Bootstrap and Roslyn strategy

**Status:** NC-008.1: Approved. NC-008.19–.25: Agreed architectural direction. NC-008.2–.18: Proposed; not blanket-approved.  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), §1, §1.1 (invariants 1, 8, 9 and 14), §2 (register rows NC-008.1, NC-008.19–.25, NC-008.2–.18), §8.1, §8.2, §8.3, §8.6, §9, §10, §13 (M4, M12–M14), §15, §16 (items 1, 5, 6, 10, 13, 21, 22, 23), §17. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by / amends:** none.

NC-008 has three parts with different statuses. The Plan does not list NC-008.2 to .25 one by one; it records them only through the register's summaries and the sections cited below.

Status vocabulary (Plan, opening note): **Approved** is binding. **Agreed architectural direction** is binding as a direction (invariants 8 and 9 rest on it), while its detailed design still needs approval before it is treated as a rule. **Proposed** is not binding.

## Decision

### NC-008.1 — Bootstrap (Approved)

C# Stage 0 → native Stage 1 → self-hosted Stage 2 (register). The stages (Plan §9.1):

| Stage | Build environment | Output | Dependency rule |
|---|---|---|---|
| **Stage 0** | Microsoft C# compiler/.NET 10, temporary | Managed compiler with native LLVM backend | .NET allowed only here |
| **Stage 1** | Stage 0 compiling the compiler's own source | Native compiler executable | No CoreCLR/.NET at runtime |
| **Stage 2** | Stage 1 recompiling the same compiler source | Self-hosted native compiler | No CoreCLR/.NET at runtime or in native build execution |

- Microsoft C#/.NET 10 is permitted only as the temporary Stage 0 build environment. The final compiler is a native executable and must be capable of compiling its own source. LLVM is a native code-generation dependency, not a .NET dependency (Plan §1).
- The shipped compiler and compiled applications do not require .NET, CoreCLR, Roslyn managed binaries, or a JIT (invariant 1).
- The same compiler implementation is intended to serve all stages. Platform-dependent services are behind a narrow portability layer, not scattered through frontend logic (Plan §9.1).
- Native C# self-hosting remains on the critical path (invariant 14).

### NC-008.19–.25 — Roslyn source strategy (Agreed architectural direction)

Register summary: "Versioned Roslyn source fork, minimal upstream changes, stable semantic IR, synchronization and self-hosting tests." Plan §8 covers NC-008 and NC-009 together; the assignment of its §8.1, §8.2 and §8.6 to NC-008.19–.25 follows the register's summary and is this record's. As the Plan states the direction:

- **Versioned Roslyn source fork.** The compiler frontend is based on portable Roslyn source, synchronized with upstream releases through a controlled process (invariant 8). Use a pinned, minimally patched Roslyn source snapshot (Plan §8.1), prioritizing:
  1. Lexer, parser, syntax nodes, trivia, diagnostics, language-version switches.
  2. Symbols, declaration collection, binder, overload resolution, type inference, generic constraints, semantic analysis.
  3. Selective Roslyn lowering for complex language constructs where semantically useful.
  4. **Replace** IL/CLI emission with Native C# semantic IR → HNIR → LNIR → LLVM.
- Roslyn's syntax and bound-node source generation must be retained or reproducibly materialized from pinned generated files. Do not build a parallel handwritten C# grammar unless the portability feasibility gate demonstrably fails and a new decision is approved (Plan §8.1).
- **Minimal upstream changes.** A small, auditable patch series and compatibility adapters (Plan §8.6).
- **Stable semantic IR.** A stable native semantic/NIR boundary isolates upstream Roslyn changes from backend implementation (invariant 9). The stable semantic IR boundary is agreed; the precise division between Roslyn's bound trees, selective Roslyn lowering, HNIR and LNIR remains a detailed implementation choice, to be fixed only after binder/lowering portability experiments (Plan §8.2). The Native Semantic IR is local to the C# frontend; HNIR is the language-neutral contract ([NC-010](NC-010-multilanguage-architecture.md); Plan §8.2, §8.3).
- Roslyn's internal compiler representations are not a stable public backend API; do not couple LLVM emission directly to arbitrary upstream internal nodes (Plan §8.6).
- **Synchronization** (Plan §8.6): maintain the pinned Roslyn source revision/tag with provenance and license notices; independent C# compatibility, Native C# extension, object ABI and self-hosting compiler baseline versions; automated change reports for new syntax kinds, bound nodes, lowering patterns, runtime helpers, metadata requirements and compiler-source dependencies.
- **Self-hosting tests.** Conformance tests and native self-hosting checks before accepting upstream upgrades (Plan §8.6).

### NC-008.2–.18 — Initial detailed compiler architecture (Proposed; not blanket-approved)

Register: "Initial detailed compiler architecture; its handwritten parser/binder proposals are superseded by the accepted Roslyn reuse direction. Remaining NIR/LLVM/build ideas require confirmation as implementation details."

- The handwritten parser and binder proposals are superseded.
- The remaining NIR, LLVM and build ideas are not binding; each needs confirmation as an implementation detail.
- The Plan does not say which of its passages derive from NC-008.2–.18, so it does not mark which of its NIR, LLVM or build details still need that confirmation.

## Consequences

- **Portable infrastructure** (Plan §9.2): native and managed bootstrap implementations for filesystem, console, process launching, environment, native library loading, memory arenas and LLVM API bindings. The LLVM C API may be called by P/Invoke in Stage 0 and by native FFI in Stages 1 and 2. Avoid depending on managed third-party compiler wrappers.
- **Bootstrap source restrictions** (Plan §9.3): the self-hostable C# subset is defined after inspecting the chosen Roslyn snapshot, driven by real compiler source. For any unsupported construct, choose and document one of: implement it in Native C#, replace the dependency, isolate an adapter, or defer that Roslyn snapshot. Source that must build both in Stage 0 and natively cannot call native-only members except through helpers both stages compile (C# 14 extension members can supply `Object.Free`); can use `using` only on types that implement `IDisposable`; must not rely on `~ClassName()` destructors; and cannot show lifetime errors in Stage 0.
- **Verification** (Plan §9.4): Stage 1 runs without CoreCLR or managed assemblies; Stage 1 recompiles the compiler into Stage 2; Stages 1 and 2 agree on diagnostics, IR semantics, compiled program results and ABI conformance; byte-identical output is a later goal, after normalizing timestamps, paths and IDs; no hidden managed runtime dependency, checked by imports, runtime tracing, clean-machine deployment and automated build checks.
- **Builds** (Plan §10): Stage 0 can use ordinary `.csproj` files; native builds must not require MSBuild or .NET in the final native toolchain.
- **Milestones** (Plan §13, §17): M4 may use a tiny temporary input harness, which must not evolve into a second permanent handwritten parser or binder; M12 (Stage 1), M13 (Stage 2) and M14 (upstream upgrade rehearsal); the self-hosting release gate of Plan §17. Work: WS-C, WS-E and WS-H (Plan §12).
- The earlier draft's frontend routes (Roslyn semantic-API lowering or Roslyn-produced CIL, D-001) are resolved by the Roslyn source fork; route B is not pursued (draft §0, R1). Its allowance of .NET at compiler build time is replaced by NC-008.1 (draft §0, R2).

## Rationale

As the Plan states it:

- The compiler reuses and adapts Roslyn source "rather than implementing the C# grammar and semantics from scratch" (Plan §1).
- Roslyn's internal compiler representations are not a stable public backend API (Plan §8.6); the risk register lists "Roslyn internal APIs change across releases" with impact "High maintenance", mitigated by a stable semantic IR, a minimal patch series and automated upstream-node audits (Plan §15).
- "Stage 0 and Stage 1 behavior differ", with impact "Bootstrap failure", is mitigated by shared source, platform facade tests, differential compiler-output checks, and native-only operations behind helpers both stages provide (Plan §15).

The reasons for NC-008.1's staging itself are not recorded in the Plan. The earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md)) observes of its route B that "IL does not encode the ownership discipline needed for deterministic destruction" (draft §3).

## Open points

- Plan §16, item 1, **decided** by the user on 2026-10-30: Roslyn **5.9.0** (NuGet `Microsoft.CodeAnalysis.CSharp` 5.9.0), commit `35d9211b841e7613c1d2f8f5af6d628ace696c4c` on `release/insiders`, recorded in `upstream/roslyn-pin.json`. Its newest language version, **C# 14**, is the C# compatibility baseline. Its `global.json` requires .NET SDK 10.0.109 with patch roll-forward, so NC-008.1's .NET 10 holds.
- Plan §16, item 21, **decided** by the user on 2026-10-30: the solution lives in DevTools; Native Compiler Platform, Native C# and Native Pascal; the layout's project prefixes (Plan §10) follow. No executable names are needed yet.
- Plan §16, item 10, **decided** by the user on 2026-10-30: LLVM 23.1.4. Static versus shared LLVM dependencies, CRT policy, linker redistribution and licensing notices stay open.
- Plan §16, item 22, **decided** by the user on 2026-10-30: one helper library, compiled by both stages, supplies native-only operations to the compiler's own source through C# 14 extension members.
- Plan §16, item 23, **decided** by the user on 2026-10-30: what describes native builds is chosen at Stage 1; Stage 0 uses `.csproj` files.
- Plan §16, item 5: the semantic IR boundary (Roslyn bound/lowered node mapping, unsupported nodes, diagnostics).
- Plan §16, item 6: the first self-hosting feature set.
- Plan §16, item 13: incremental compilation architecture.
- Plan §10: `upstream/roslyn` is a shallow git submodule pinned to the revision, and everything for this effort lives in DevTools (user decisions, 2026-10-30); the rest of the layout is proposed, not approved.
- "Agreed architectural direction" means binding as a direction, with its details still to be approved (confirmed by the user, 2026-10-30).

## Related

- [NC-009 — Roslyn source portability program](NC-009-portability-assessment.md)
- [NC-010 — Multilanguage architecture](NC-010-multilanguage-architecture.md)
- [NC-002 — Explicit destruction](NC-002-explicit-destruction.md) and its [amendment](NC-002-amendment-using-frees.md) (Stage 0 restrictions)
- [NC-003 — Construction and destruction](NC-003-construction-and-destruction.md) (destructors in Stage 0)
