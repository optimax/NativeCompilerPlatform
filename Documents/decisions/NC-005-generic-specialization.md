# NC-005 — Generic specialization

**Status:** Approved  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), §1.1 (invariant 6), §2 (register row NC-005), §3.2 (Generics), §4.6, §6, §8A.5, §13 (M9), §15. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by / amends:** none.

## Decision

The language's generic types and methods are specialized at compile time, with stable runtime identities (invariant 6). In detail (Plan §6):

- C# generic syntax and constraints; compile-time monomorphization of types and methods.
- Distinct logical runtime identity, layouts, VMT/RTTI, and static state for each closed specialization.
- Generic virtual methods use descriptor-based dispatch and specialization machinery.
- Specialized copy/move/finalize operations for `T` and compound types.
- Generic templates may cross native module boundaries through versioned NIR templates in `.nlib` packages.
- DLL exports use concrete specializations or ABI-stable abstraction layers.
- Cache instantiated generic code; detect runaway recursion and specialization.
- Physical machine-code sharing is allowed only if it preserves distinct logical identities and ABI semantics.
- Start with closed-world executables; add cross-module generic templates later.

Generic and interface dispatch must use stable, specialization-aware type descriptors (Plan §4.6).

## Consequences

- Native C# differs from CLR C# here (Plan §3.2): generics are compile-time specialization, not CLR generic instantiation.
- Work: WS-F task 5 (generic specialization and per-type runtime descriptors); WS-G task 4 (cross-module generic specialization); M9, "Cross-module specialization, RTTI, caching, ABI tests pass" (Plan §12, §13).
- Tests: generic specialization recursion, layout, statics and lifetime callbacks (Plan §14.1); cross-module generic calls and RTTI (Plan §14.2).
- Generic specialization descriptors are among the layouts to validate on Windows x64 before the ABI is frozen (Plan §5.3).
- Native generic instances are outside the initial cross-language ABI subset and need separate conformance and ABI decisions (Plan §8A.5; [NC-010](NC-010-multilanguage-architecture.md)).
- The self-hosting subset must include basic generics (Plan §3.3).
- Risk (Plan §15): generic virtual methods and cross-module specialization bring ABI complexity; mitigation is a descriptor-based dispatch prototype, `.nlib` templates and specialization limits.
- The C11 runtime prototype does not demonstrate generic `T[]` or specialization RTTI (Plan §11.3).

## Rationale

Not recorded in the Plan.

The earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md), superseded where it conflicts with the Plan) lists "ahead-of-time specialization of generics" among its goals (draft §2, goal 5), and states that the runtime does not support open generic instantiation (draft §7). Its cross-module proposal (explicit exports or stable instantiation ownership, D-004) is superseded by versioned NIR templates in `.nlib` packages (draft §0, R11).

## Open points

- Plan §16, item 4: native metadata format, including generic NIR serialization and module symbol mangling.
- Plan §16, item 8: cross-module ABI policy (type identity, DLL version negotiation).
- Plan §16, item 13: incremental compilation architecture (granularity and cache invalidation rules), which governs the caches of instantiated code.
- Plan §16, item 16: multilingual `.nlib` schema.
- The draft's D-004 is only partly resolved by NC-005; naming and linkage are open (draft §16; Plan §16, items 4 and 8).

## Related

- [NC-004 — Native primitives, structs, strings, arrays, interfaces, delegates and ABI](NC-004-native-types-and-abi.md)
- [NC-007 Rev. 2 — Object model](NC-007-rev2-object-model.md)
- [NC-010 — Multilanguage architecture](NC-010-multilanguage-architecture.md)
