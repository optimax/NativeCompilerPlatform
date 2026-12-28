# NC-007 Rev. 2 — Object model

**Status:** Revision 2 (NC-007.1–.15): Approved. Revision 1: Rejected/superseded.  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), opening note, §1.1 (invariants 4 and 5), §2 (register rows NC-007 Rev. 1 and NC-007 Rev. 2 (.1–.15)), §2.1, §3.2, §4.1–§4.6, §4.8, §5.3, §8.5, §11, §15; the earlier draft's §0 (R3, R7, R9). Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amends:** [NC-004](NC-004-native-types-and-abi.md), through the [NC-004 amendment](NC-004-amendment-common-object-header.md). **Supersedes:** NC-007 Rev. 1 (below).

The Plan names the sub-decisions NC-007.1 to .15 but does not list them one by one. This record restates what the Plan attributes to Revision 2 as a whole, under the headings of the register's summary: "Common object header, universal `object`, polymorphic ownership, RC boxing, fat interfaces, native RTL, ABI validation."

## Decision

### Revision 2 (Approved)

**Common object header** (invariant 4; Plan §4.1, §2.1):

- Every heap object begins with a native pointer to its TypeDescriptor/VMT at offset zero; on Windows x64 the first word is eight bytes. This includes native classes, strings, arrays, boxes and delegates.
- The descriptor identifies runtime kind, inheritance, interfaces, generic specialization, ABI information, and lifetime callbacks.
- Typed string and array references and `object` references point to the start of the object, not to payload storage.
- Illustrative layouts, not yet ABI-frozen:

  ```text
  Native class:  [TypeDescriptor*][instance fields...]
  String:        [TypeDescriptor*][atomic RC][length/flags][UTF-16 payload][NUL]
  Array<T>:      [TypeDescriptor*][atomic RC][length/flags][T elements...]
  Box<T>:        [TypeDescriptor*][atomic RC][T payload]
  Delegate:      [TypeDescriptor*][atomic RC][invocation metadata][target/closure...]
  ```

**Universal `object`** (invariant 5): a universal pointer-sized `object` reference can refer to native classes, strings, arrays, delegates, and boxes; its lifetime behavior is type-directed. `object` values have runtime-type-directed retain/release on copy and finalization, unlike ordinary non-owning class-typed slots (Plan §2.1).

**Polymorphic ownership** (Plan §4.2):

| Static slot / dynamic value | Representation | Copy behavior | End-of-lifetime behavior |
|---|---|---|---|
| Native class `Person` | One pointer | Copy pointer | No automatic `Free`, except for a `using` resource |
| `string` | One pointer | Retain | Release |
| `T[]` | One pointer | Retain | Release; finalize managed elements at zero |
| `object` → native class | One pointer | Dynamic retain is no-op | Dynamic release is no-op |
| `object` → string/array/box | One pointer | Dynamic retain | Dynamic release |
| Interface | Object pointer + dispatch pointer | Dynamic retain underlying object | Dynamic release underlying object |
| Delegate | One pointer | Retain | Release; ownership of closure state and of a native class target is open (Plan §16, item 7) |
| Managed struct | Inline value | Generated field-wise copy that retains each RC field, recursing into nested structs; RC payloads are shared, not duplicated | Generated release of each RC field |
| Boxed value | One pointer | Retain box | Release box and finalize payload |
| Arena-owned compiler object | Native object pointer | Non-owning reference | Arena contract governs reclamation/finalization |

Polymorphic `object` references do **not** keep native class objects alive. Explicit destruction can leave dangling `object` and interface references; debug registry checks are required before dereference (Plan §4.2). The registry is a build with `--trace`, which checks before each use of a class object that its descriptor word is not the freed objects' (`desc.Freed`) ([NC-003.1 amendment](NC-003.1-amendment-trace.md)).

**RC boxing** (Plan §4.6, §2.1):

- Boxing allocates a new reference-counted object, with a common header and concrete type identity, containing a copied value and native RTTI.
- Unboxing checks the concrete boxed type and copies according to value semantics.
- Multiple `object` aliases to one box preserve reference identity.

**Fat interfaces** (Plan §4.6, §2.1):

- Interfaces are fat references `(object pointer, interface dispatch pointer)`, with polymorphic lifetime operations on the underlying object.
- Conversions preserve the underlying object's identity without wrappers.
- Generic and interface dispatch must use stable, specialization-aware type descriptors.

**Type descriptors and runtime operations** (Plan §4.3): a descriptor must carry enough information to implement retain/release/destroy policies, type tests, interface dispatch, virtual methods, generic specialization identity, and managed-field cleanup. The production ABI must specify descriptor size and alignment, initialization, cross-module identity, callback calling conventions, and allocator ownership. Conceptual operations:

```text
NC_AllocateObject, NC_DestroyObject
NC_Retain, NC_Release
NC_AllocateString, NC_AllocateArray, NC_AllocateBox
NC_GetTypeDescriptor, NC_IsInstanceOf, NC_DynamicCast, NC_GetInterface
NC_CopyManaged, NC_MoveManaged, NC_FinalizeManaged
```

**Native RTL:** the Plan does not detail this heading in one place. What it states: reflection is native RTTI, with no general CLR reflection dependency (Plan §3.2); `.nlib` is the native package and metadata format, not a CLI assembly, and a CLI metadata reader may be retained as an optional input parser without introducing CLR runtime dependence (Plan §8.5). The earlier draft's reconciliation names the replacement for Revision 1's reference assemblies as a native core library plus `.nlib` metadata (draft §0, R3).

**ABI validation** (Plan §5.3): test layout, alignment, VMT pointer placement, RTTI, interface fat pointers, generic specialization descriptors, field offsets, inter-module allocator ownership, and calling conventions on actual Windows x64 toolchains. **Do not freeze the ABI on the basis of Linux-only prototype tests.**

**Amendment to NC-004:** string and array references point to the common object header, and the related changes of Plan §2.1; see the [NC-004 amendment](NC-004-amendment-common-object-header.md).

### Revision 1 (Rejected/superseded)

"CLR reference-assembly-based RTL exposure is not part of the design" (register). The initial NC-007 proposal involving .NET reference assemblies was rejected and is superseded (Plan, opening note). The earlier draft's native core reference assemblies for Roslyn binding (draft §4, §8.1, §12 `NativeCs.CoreRefs`, §15) correspond to it and are rejected with it (draft §0, R3).

## Consequences

- Native C# differs from CLR C# here (Plan §3.2): `object` is a pointer-sized polymorphic slot whose runtime type controls retain/release; interfaces are fat references with dispatch and polymorphic lifetime semantics; boxes are native RC boxes with runtime type identity and unboxing checks; reflection is native RTTI.
- The ABI is not frozen. M11, the ABI freeze candidate, requires the Windows x64, DLL, EH and compiler-graph gates (Plan §13); WS-B's exit keeps the freeze conditional on Roslyn-style object-graph tests (Plan §12).
- Work: WS-B (descriptor ABI, VMT slots, interface maps, casts, typed arrays, debug registry, cross-DLL ownership); M1 and M7 (Plan §12, §13).
- Tests (Plan §14.2): string → `object` → string; RC interface → `object`; boxed struct → interface; native class → `object` → interface with explicit `Free` and debug dangling-reference detection.
- The shared runtime keeps the approved core header, allocation, RTTI, dispatch, polymorphic ownership and EH mechanisms, and adds language adapters (Plan §8A.6; [NC-010](NC-010-multilanguage-architecture.md)).
- The C11 runtime prototype is a completed proof of concept, not a decision. It demonstrates the descriptor pointer at offset zero, header-addressed strings, arrays and boxes, kind-directed `nc_retain`/`nc_release`, non-owning native class references, a shared `object[]`, a boxed integer, a fat interface pair and arena nodes (Plan §11.1); it is not a production RTL, and its layout is not a frozen ABI (Plan §11).
- The earlier draft's `NativeObject` root, buffers without a type pointer, and pointer-pair-or-tagged-handle interfaces are superseded (draft §0, R7, R9).

## Rationale

Not recorded in the Plan, for Revision 2 or for the rejection of Revision 1.

The earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md)) had argued for reference assemblies as "compiler inputs, not runtime CLR dependencies" (draft §8.1); the Plan rejects that approach without recording why.

## Open points

- Plan §16, item 2: the detailed TypeDescriptor ABI (exact offsets, flags, VMT layout, interface map format, RC header ordering, alignment, allocator contracts): decided by [the object ABI v1](../architecture/object-abi-v1-draft.md), approved by the user (2026-11-09); versioned, not frozen, since the user's decision of 2026-11-16 (its status line).
- Plan §16, item 7: runtime compatibility policy (`Object`, boxing, reflection-like RTTI, delegate closure ownership, edge cases of polymorphic `object` slots).
- Plan §16, item 8: cross-module ABI policy (type identity, shared allocators, DLL version negotiation): for separately linked images, decided by [the object ABI v1](../architecture/object-abi-v1-draft.md), section 10 (the user's answers, 2026-11-09).
- Plan §16, item 12: RC cycle diagnostics.
- Plan §4.8, risks 1 to 5: dynamic retain/release needs a valid pointer (ABA); an `object` holding a native class is non-owning even in an RC array; RC cycles leak; atomic RC ordering and last-release synchronization; Roslyn's managed object graphs.

## Related

- [NC-004 amendment — Common object header](NC-004-amendment-common-object-header.md)
- [NC-004 — Native primitives, structs, strings, arrays, interfaces, delegates and ABI](NC-004-native-types-and-abi.md)
- [NC-001 — Native classes](NC-001-native-classes.md)
- [NC-002 — Explicit destruction](NC-002-explicit-destruction.md)
- [NC-003.1 — Debug allocation registry](NC-003.1-debug-allocation-registry.md)
- [NC-005 — Generic specialization](NC-005-generic-specialization.md)
- [NC-009 — Roslyn source portability program](NC-009-portability-assessment.md) (metadata adapters)
