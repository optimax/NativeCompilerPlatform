# NC-004 amendment — Common object header

**Status:** Approved, as part of NC-007 Rev. 2. It makes NC-004 "Approved, amended".  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), opening note ("NC-007 Revision 2 explicitly amends the NC-004 string/array reference layout"), §1.1 (invariants 4 and 5), §2 (register rows NC-004 and NC-007 Rev. 2), §2.1, §4.1, §4.2. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amends:** [NC-004](NC-004-native-types-and-abi.md). **Made by:** [NC-007 Rev. 2](NC-007-rev2-object-model.md).

## Decision

The explicit amendments to NC-004 (Plan §2.1):

- **String references:** previously direct UTF-16 payload pointers; now a pointer to a common object header at offset zero. The UTF-16 data resides at a type-specific payload offset.
- **Array references:** previously direct element-storage pointers; now a pointer to a common object header. Element storage resides at a type-specific offset.
- **All heap objects** start with a TypeDescriptor/VMT pointer, including native classes, strings, arrays, boxes, and delegates.
- **`object` values** are pointer-sized, with runtime-type-directed retain/release on copy and finalization; this differs from ordinary non-owning class-typed slots.
- **Interfaces** remain fat references `(object pointer, interface dispatch pointer)`, with polymorphic lifetime operations on the underlying object.
- **Boxing** produces a reference-counted heap object with a common header and concrete type identity.
- **Native destruction:** `Object.Free` is restricted to explicitly destructible native class objects, not RC strings, arrays or boxes.

All unaffected NC-004 provisions remain in force. The exact field offsets beyond the initial pointer, padding, flags, and calling conventions remain **unfrozen ABI details** (Plan §2.1).

The header itself (Plan §4.1): every heap object begins with a native pointer to its TypeDescriptor/VMT at offset zero; on Windows x64 the first word is eight bytes. Typed string and array references and `object` references point to the start of the object, not to payload storage.

## Consequences

- Strings and arrays are reference-counted, with typed references pointing to a common object header (invariant 4).
- Interop obtains a separately calculated, pinned or borrowed payload pointer, valid for the call duration (Plan §4.1).
- A parameter typed `Object?` also accepts strings, arrays, interfaces and boxed values; enforcing `Free`'s restriction needs a compile-time diagnostic where the static type shows the violation and a descriptor-kind check at run time for `object`-typed arguments (Plan §4.7, implementation notes, open).
- The common object header applies to objects participating in the shared Native Compiler Platform object model; it does not silently redefine every external Pascal compiler's existing binary layout (Plan §8A.2; [NC-010](NC-010-multilanguage-architecture.md)).
- Work: WS-A task 2, "Reconcile NC-004 with NC-007 Rev. 2 in formal ABI documentation"; WS-A's exit, that no contradictory normative object-layout or ownership statements remain; M0's criterion, "NC-004 amendment explicit" (Plan §12, §13). This record makes the amendment explicit; the formal ABI document of Plan Appendix B is [the object ABI v1](../architecture/object-abi-v1-draft.md), frozen with the user's approval (2026-11-09), whose section 2 reconciles the two records.
- The earlier draft's string and array buffers without a type pointer (draft §6.1, §6.4, D-003, D-005) are superseded (draft §0, R7, R8).
- The C11 runtime prototype demonstrates the descriptor pointer at offset zero and header-addressed strings, arrays and boxes; it is a proof of concept, and its layout is not a frozen ABI (Plan §11).

## Rationale

The Plan states no separate rationale. It places the amendment in NC-007 Rev. 2, alongside the universal `object` whose lifetime behavior is directed by the runtime type (invariant 5; Plan §4.2), and the descriptor at offset zero that identifies a heap object's runtime kind and lifetime callbacks (Plan §4.1).

## Open points

- Plan §16, item 2: exact offsets, flags, RC header ordering and alignment.
- Plan §16, item 7: runtime compatibility policy for `Object`, boxing and polymorphic `object` slots.
- Plan §5.3: the layout must be validated on actual Windows x64 toolchains before the ABI is frozen; the layouts in Plan §4.1 are illustrative.

## Related

- [NC-004 — Native primitives, structs, strings, arrays, interfaces, delegates and ABI](NC-004-native-types-and-abi.md)
- [NC-007 Rev. 2 — Object model](NC-007-rev2-object-model.md)
- [NC-001 — Native classes](NC-001-native-classes.md)
- [NC-002 — Explicit destruction](NC-002-explicit-destruction.md)
