# NC-004 — Native primitives, structs, strings, arrays, interfaces, delegates and ABI

**Status:** Approved, amended (by NC-007 Rev. 2: string and array references point to the common object header)  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), opening note, §1.1 (invariant 4), §2 (register row NC-004), §2.1, §3.2, §4.1–§4.6, §5.2, §5.3. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by:** [NC-004 amendment — Common object header](NC-004-amendment-common-object-header.md), made by [NC-007 Rev. 2](NC-007-rev2-object-model.md).

## Decision

The register summarizes NC-004 as "native primitives, structs, RC strings/arrays, interfaces, delegates, ABI/RTTI, managed value operations". The Plan does not separate NC-004's text from NC-007 Rev. 2's in its §4; the statements below are those the Plan attributes to these topics, as in force after the amendment.

**Primitives and structs** (Plan §5.2):

- Preserve C# primitive widths, 16-byte `decimal`, UTF-16 `char`, inline structs, and deterministic native layout.
- Generate copy, move and finalize operations for structs containing RC fields. A managed struct is an inline value; its copy is a generated field-wise copy that retains each RC field, recursing into nested structs, so RC payloads are shared, not duplicated; its end of lifetime is a generated release of each RC field (Plan §4.2).
- Explicit layout and packing for interop; overlapping managed references are prohibited.
- Preserve the Windows x64 ABI and the COM ABI as boundaries distinct from the internal Native C# ABI.

**Strings** (Plan §4.4, §4.2):

- Immutable UTF-16, with a terminating NUL.
- Atomic reference count; immortal/static literals are supported.
- Null is distinct from empty.
- Native `string` is object-header-addressed, not a direct `char*` (as amended).
- String comparison, hashing, slicing/substring, encoding and marshaling contracts must be specified and tested.
- Copying a `string` retains it; the end of its lifetime releases it.

**Arrays** (Plan §4.5, §4.2):

- `T[]` is a reference-counted heap object with shared mutable element storage.
- Assignment shares storage; mutations are visible through aliases.
- Element lifetime operations are specialized for `T`.
- Arrays of native class references do not own the referenced classes.
- `object[]` retains and releases dynamically managed elements.
- RC self-cycles and mutual cycles can leak.
- Full C# array covariance and runtime store checks are deferred, with documented compatibility limitations.
- Copying an array reference retains it; release finalizes managed elements when the count reaches zero.

**Interfaces** (Plan §2.1, §4.6): fat references `(object pointer, interface dispatch pointer)`. Conversions preserve the underlying object's identity without wrappers. Lifetime operations on the underlying object are polymorphic (NC-007 Rev. 2).

**Delegates** (Plan §4.2, §4.1): one pointer; copying retains, the end of its lifetime releases. Ownership of closure state and of a native class target is open (Plan §16, item 7). Illustrative layout: `[TypeDescriptor*][atomic RC][invocation metadata][target/closure...]`.

**ABI, RTTI and managed value operations** (Plan §4.3): a type descriptor must carry enough information to implement retain/release/destroy policies, type tests, interface dispatch, virtual methods, generic specialization identity, and managed-field cleanup. The Plan's conceptual runtime operations include `NC_CopyManaged`, `NC_MoveManaged` and `NC_FinalizeManaged` beside allocation, retain/release and type-test operations.

**Amended provisions** (Plan §2.1; see the [amendment](NC-004-amendment-common-object-header.md)):

- String references were direct UTF-16 payload pointers; they now point to a common object header at offset zero, with the UTF-16 data at a type-specific payload offset.
- Array references were direct element-storage pointers; they now point to a common object header, with element storage at a type-specific offset.
- All unaffected NC-004 provisions remain in force. Exact field offsets beyond the initial pointer, padding, flags and calling conventions remain unfrozen ABI details.

## Consequences

- Native C# differs from CLR C# here (Plan §3.2): strings are immutable UTF-16 reference-counted heap objects; arrays are reference-counted shared mutable storage, with full covariance deferred; interfaces are fat references with dispatch and polymorphic lifetime semantics; RC cycles may leak initially, and cycle breaking or diagnostics are needed.
- Interop obtains a separately calculated, pinned or borrowed payload pointer, valid for the call duration (Plan §4.1).
- ABI validation before freeze (Plan §5.3): layout, alignment, interface fat pointers, field offsets and calling conventions are tested on actual Windows x64 toolchains; the ABI is not frozen on Linux-only prototype tests.
- Work: WS-A task 2, "Reconcile NC-004 with NC-007 Rev. 2 in formal ABI documentation"; M0's criterion, "NC-004 amendment explicit" (Plan §12, §13); WS-B tasks 2, 4 and 5 (descriptor ABI and payload offsets, generic typed arrays, managed struct copy/move/finalize).
- Tests: RC operations for strings, arrays, boxes, delegates and managed structs (Plan §14.1); arrays with managed elements, alias mutation, replacement, finalization and cycles (Plan §14.2); RC cycle demonstration tests as an expected limitation, plus explicit cycle-breaking tests (Plan §14.4).
- The C11 runtime prototype demonstrates header-addressed strings and arrays and a mutable shared `object[]`; it does not demonstrate generic `T[]` or managed struct copy/move/finalize (Plan §11).

## Rationale

The Plan gives one reason: the terminating NUL is "for convenient interop" (Plan §4.4). Otherwise not recorded in the Plan.

The earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md), superseded where it conflicts with the Plan) lists "reference-counted immutable strings and dynamic arrays where practical" among its goals (draft §2, goal 4) and warns: "do not inherit CLR array covariance accidentally" (draft §6.4).

## Open points

- Plan §16, item 2: the detailed TypeDescriptor ABI, including RC header ordering and alignment. The layouts emitted, reconciled with this record and NC-007 Rev. 2, are written down in [the object ABI v1](../architecture/object-abi-v1-draft.md), approved by the user (2026-11-09): decided; versioned, not frozen, since the user's decision of 2026-11-16 (its status line).
- Plan §16, item 7: runtime compatibility policy, including boxing and delegate closure ownership.
- Plan §16, item 8: cross-module ABI policy, including shared allocators; for separately linked images, decided by [the object ABI v1](../architecture/object-abi-v1-draft.md), section 10 (the user's answers, 2026-11-09).
- Plan §16, item 11: the schedule for full array covariance and runtime store checks.
- Plan §16, item 12: RC cycle diagnostics.
- Plan §16, item 14: release scope (Windows x64 first).
- Plan §4.8, risks 3 and 4: RC cycles; atomic RC ordering and last-release synchronization.

## Related

- [NC-004 amendment — Common object header](NC-004-amendment-common-object-header.md)
- [NC-007 Rev. 2 — Object model](NC-007-rev2-object-model.md)
- [NC-001 — Native classes](NC-001-native-classes.md)
- [NC-005 — Generic specialization](NC-005-generic-specialization.md)
- [NC-010 — Multilanguage architecture](NC-010-multilanguage-architecture.md) (cross-language string adapters)
