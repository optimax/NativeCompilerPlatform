# NC-002 — Explicit destruction

**Status:** Approved, amended (by the user's decisions of 2026-10-30: `using` frees; `FreeAndNil` is generic)  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), opening note, §1.1 (invariants 2 and 3), §2 (register row NC-002), §2.1 (last bullet), §2.2, §3.2 (Classes), §4.2, §4.7, §4.8, §9.3. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by:** [NC-002 amendment — `using` frees; generic `FreeAndNil`](NC-002-amendment-using-frees.md) (2026-10-30).

## Decision

As in force after the amendment:

- Class destruction is explicit and deterministic (invariant 3; register).
- Ordinary class references are non-owning (invariant 2; register). Nothing is freed automatically, except a `using` resource (Plan §2.2, §4.2).
- `Object.Free(Object? instance)` is null-safe, invokes the virtual derived-to-base destructor chain ([NC-003](NC-003-construction-and-destruction.md)), and deallocates the native object (Plan §4.7).
- `Object.Free` is restricted to explicitly destructible native class objects, not reference-counted strings, arrays or boxes (Plan §2.1, from [NC-007 Rev. 2](NC-007-rev2-object-model.md)).
- `using` frees its native class resource, with the semantics of `try { … } finally { o.Free(); }` ([NC-002 amendment](NC-002-amendment-using-frees.md); Plan §2.2, §4.7).
- `Object.FreeAndNil<T>(ref T? instance) where T : class` clears the specified variable, then frees the object it held; other aliases are not cleared ([NC-002 amendment](NC-002-amendment-using-frees.md); Plan §2.2, §4.7).

Statements changed by the amendment (Plan §2.2):

- **Replaced:** "`using` continues to mean `IDisposable`, not automatic native class ownership".
- **Re-decided:** `FreeAndNil`. Earlier versions of the Plan listed `FreeAndNil(ref instance)` as approved with NC-002, but the user had not decided it; on 2026-10-30 the user adopted it in generic form (Plan §16, item 24).

## Consequences

- Native C# differs from CLR C# here (Plan §3.2): classes have native allocation, non-owning ordinary references and explicit destruction.
- Explicit destruction can leave dangling `object` and interface references; debug registry checks are required before dereference (Plan §4.2; [NC-003.1](NC-003.1-debug-allocation-registry.md)). Release builds cannot promise detection of dangling references (Plan §4.7).
- C# code written for a garbage collector leaks under these rules: every object created with `new` and neither freed nor held by `using` leaks. `using` covers scoped objects; porting guidance and diagnostics are needed for the rest (Plan §4.8, risk 6; §15).
- Stage 0 (Plan §9.3): .NET's `System.Object` has no `Free`; C# 14 extension members let a helper that both stages compile supply `Object.Free(o)` and `o.Free()` (in Stage 0, a no-op or a debug check). Stage 0's garbage collector hides leaks and a no-op `Free` hides use-after-free, so the compiler's own lifetime correctness is testable only from Stage 1 on.
- `FreeAndNil` is generic because C# `ref` parameters are invariant (CS1503 for a `ref Object` parameter given a `ref Person` argument). C# rejects properties (CS0206), read-only fields (CS0199), `using` variables (CS1657) and value types (CS0452) as its argument; the `class` constraint still admits strings, arrays and boxes, which need the same diagnostic as `Free` (Plan §4.7, §16, item 24).
- Tests (Plan §14.2): native class → `object` → interface with explicit `Free` and debug dangling-reference detection.

## Rationale

Not recorded in the Plan.

The earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md), superseded where it conflicts with the Plan) lists "explicit, deterministic object lifetime" among its goals (draft §2, goal 4). Its owned/borrowed proposal and its `Destroy` API (draft §6.2, §6.3, D-002) were not adopted (draft §0, R4, R6).

## Open points

- Plan §4.7, implementation notes, marked there as "open; not part of the approved NC-002 text":
  - A parameter typed `Object?` also accepts strings, arrays, interfaces and, by boxing, value types. Enforcing the restriction to destructible native class objects needs a compile-time diagnostic where the static type shows the violation, and a descriptor-kind check at run time for `object`-typed arguments.
  - `Free` need not be a member of `System.Object`: C# 14 extension members supply both `Object.Free(o)` and the null-safe `o.Free()` from ordinary static classes.
- Plan §16, item 22, **decided** by the user on 2026-10-30: one helper library, compiled by both stages, supplies `Object.Free`, `o.Free()` and `Object.FreeAndNil` to the compiler's own source through C# 14 extension members.
- Plan §16, item 7: edge cases involving polymorphic `object` slots.
- Plan §4.8, risks 1, 2 and 6.

## Related

- [NC-002 amendment — `using` frees](NC-002-amendment-using-frees.md)
- [NC-001 — Native classes](NC-001-native-classes.md)
- [NC-003 — Construction and destruction](NC-003-construction-and-destruction.md)
- [NC-003.1 — Debug allocation registry](NC-003.1-debug-allocation-registry.md)
- [NC-004 amendment — Common object header](NC-004-amendment-common-object-header.md)
- [NC-007 Rev. 2 — Object model](NC-007-rev2-object-model.md)
- [NC-008 — Bootstrap and Roslyn strategy](NC-008-bootstrap-and-roslyn-strategy.md) (Stage 0)
