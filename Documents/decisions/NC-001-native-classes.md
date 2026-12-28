# NC-001 — Native classes

**Status:** Approved  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), §1.1 (invariants 2 and 3), §2 (register row NC-001), §3.2 (Classes, Reflection), §4.1, §4.2, §4.3. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by / amends:** none. [NC-007 Rev. 2](NC-007-rev2-object-model.md) puts the same type-descriptor pointer at the start of every heap object, not only native class objects.

## Decision

- Native classes are the default `class` representation (invariant 2).
- A class reference is pointer-sized: one pointer (register; Plan §4.2).
- Ordinary class references are non-owning (invariant 2). Destruction is explicit; see [NC-002](NC-002-explicit-destruction.md).
- `new` allocates native class objects (invariant 3).
- A native class object has a native VMT and native RTTI, and no garbage-collector header (register).
- Under the common object header ([NC-007 Rev. 2](NC-007-rev2-object-model.md); Plan §4.1), the object begins with a native pointer to its TypeDescriptor/VMT at offset zero, eight bytes on Windows x64. The descriptor identifies runtime kind, inheritance, interfaces, generic specialization, ABI information, and lifetime callbacks.
- Illustrative layout, not ABI-frozen (Plan §4.1):

  ```text
  Native class:  [TypeDescriptor*][instance fields...]
  ```

- Ownership (Plan §4.2): copying a native class reference copies the pointer; there is no automatic `Free` at the end of its lifetime, except for a `using` resource ([NC-002 amendment](NC-002-amendment-using-frees.md)). Held in an `object` slot, dynamic retain and release of a native class object are no-ops.

## Consequences

- Native C# differs from CLR C# here (Plan §3.2): classes have native allocation, non-owning ordinary references and explicit destruction; reflection is native RTTI, with no general CLR reflection dependency.
- Polymorphic `object` references do not keep native class objects alive. Explicit destruction can leave dangling `object` and interface references, so debug registry checks are required before dereference (Plan §4.2; [NC-003.1](NC-003.1-debug-allocation-registry.md)).
- Arrays of native class references do not own the referenced classes (Plan §4.5).
- Arena-owned compiler objects are native object pointers held by non-owning references; the arena contract governs their reclamation and finalization (Plan §4.2).
- The layout is not frozen. Field offsets beyond the initial pointer, padding, flags and calling conventions are unfrozen ABI details (Plan §2.1). Layout, alignment, VMT pointer placement, RTTI and field offsets must be tested on actual Windows x64 toolchains, and the ABI must not be frozen on Linux-only prototype tests (Plan §5.3).
- Work: WS-B task 3 (type inheritance, VMT slots, interface maps, casts); M1 (inheritance tests) and M7 (lifetime, RTTI, casting, polymorphism) (Plan §12, §13).
- The C11 runtime prototype, a completed proof of concept, demonstrates the descriptor pointer at offset zero and non-owning native class references; it does not demonstrate full inheritance or VMTs (Plan §11.1, §11.2).

## Rationale

Not recorded in the Plan.

The earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md), superseded where it conflicts with the Plan) gives as a goal a "Delphi-inspired class layout: object header containing a type/VMT pointer, inherited fields followed by derived fields, metadata outside instances" (draft §2, goal 3), and aims to reproduce Delphi's development and execution model, not its toolchain (draft §1). The draft's `NativeObject` root (D-003) is superseded by the universal `object` (draft §0, R7).

## Open points

- Plan §16, item 2: the detailed TypeDescriptor ABI (offsets, flags, VMT layout, interface map format, alignment, allocator contracts).
- Plan §16, item 7: runtime compatibility policy, including `Object`, reflection-like RTTI, and edge cases of polymorphic `object` slots.
- Plan §16, item 8: cross-module ABI policy (type identity, shared allocators).
- Plan §16, item 14: release scope; Windows x64 first, no other target committed.
- Plan §4.8, risk 2: an `object` holding a native class is non-owning even inside an RC array.
- The draft's layout proposals (declaration-order fields, an allocator header before the object pointer, append-only virtual slots; draft §5.1, §5.2) are not decisions.

## Related

- [NC-002 — Explicit destruction](NC-002-explicit-destruction.md)
- [NC-003 — Construction and destruction](NC-003-construction-and-destruction.md)
- [NC-003.1 — Debug allocation registry](NC-003.1-debug-allocation-registry.md)
- [NC-004 amendment — Common object header](NC-004-amendment-common-object-header.md)
- [NC-007 Rev. 2 — Object model](NC-007-rev2-object-model.md)
