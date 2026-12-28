# NC-002 amendment — `using` frees; generic `FreeAndNil`

**Status:** Approved (user decisions of 2026-10-30: `using` frees, with the mechanism the user accepted the same day; `FreeAndNil` adopted in generic form the same day). It makes NC-002 "Approved, amended".  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), opening note, §2 (register row NC-002), §2.2, §3.2 (`using`), §4.2, §4.7 (**`using`**, implementation notes), §4.8 (risk 6), §9.3, §14.2, §15, §16 (item 24). The user's decisions answered the TO-DO item "Remarks About Initial Documents" and the "Questions from Claude" in `TO-DO.md`. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amends:** [NC-002 — Explicit destruction](NC-002-explicit-destruction.md).

## Decision

**`using` frees** (Plan §2.2). A `using` statement or declaration has the semantics of `try { … } finally { o.Free(); }` for its resource, so that `using` never leaks a native class object. This replaces "`using` continues to mean `IDisposable`, not automatic native class ownership".

**The mechanism** (Plan §2.2, §4.7), accepted by the user on 2026-10-30:

- `Dispose` runs before `Free` when the type implements `IDisposable`.
- A native class need not implement `IDisposable` to be a `using` resource. This is a Native C# extension, which Stage 0 rejects (Plan §9.3).
- `using` frees its resource even when something else still references it, since writing `using` asserts ownership. The compiler warns when a `using` variable escapes its scope: by being returned, stored in a field or collection, or captured by a lambda that outlives the scope.

**Forms and exits** (Plan §4.7). Every form has these semantics for a native class resource: `using (var o = …)`, `using var o = …;`, `using (expression)`, and several resources in one statement, which are freed in reverse order. Each resource is freed on every exit from the scope, normal or exceptional, including when the body or `Dispose` throws. The lowering:

```text
var o = <resource>;      // a constructor that throws frees its partial object (NC-003)
try
{
    <body>
}
finally
{
    try { if (o != null) ((IDisposable)o).Dispose(); }   // only when the type implements IDisposable
    finally { Object.Free(o); }                          // null-safe
}
```

**Further rules** (Plan §4.7):

- The `using` variable is read-only. In the expression form the value is captured when the statement starts.
- Only native class objects are freed. A value-type resource is disposed and then finalized at scope exit as before. A reference-counted resource (box, delegate, string, array) is disposed and then released as usual. A resource typed `object` or as an interface is freed only when it refers to a native class object at run time.
- Any other reference to the resource dangles after the scope, as after any explicit `Free`, and the debug registry detects its use ([NC-003.1](NC-003.1-debug-allocation-registry.md)).

**`FreeAndNil` is generic** (Plan §2.2, §4.7, §16 item 24). Earlier versions of the Plan listed `FreeAndNil(ref instance)` as approved with NC-002, but the user had not decided it. The user adopted it as `FreeAndNil<T>(ref T? instance) where T : class`, supplied by a C# 14 static extension member as `Object.FreeAndNil(ref p)` with `T` inferred, in both stages:

- It clears the variable first, then frees the object it held (Delphi's order), so the destructor never reaches the object through that variable. Other references are not cleared.
- Interface-typed variables work: the specialization clears both words of the fat reference.
- It is not atomic; threads sharing a field need their own locking.

**Not changed** (Plan §2.2): ordinary class references remain non-owning, and nothing else is freed automatically.

## Consequences

- Native C# differs from CLR C# here (Plan §3.2): `using` disposes (when the type implements `IDisposable`) and then frees a native class resource; native classes need not implement `IDisposable` to be used this way.
- Ownership matrix (Plan §4.2): a native class reference has no automatic `Free`, except for a `using` resource.
- Stage 0 (Plan §9.3): the compiler's own source can use `using` to release scoped objects in both stages only if the resource type implements `IDisposable`, which Stage 0 requires (error CS1674 otherwise). Stage 0 disposes and its collector reclaims; the native stages dispose and free.
- Code written for a garbage collector: `using` covers its scoped objects; the rest still needs porting guidance and diagnostics (Plan §4.8, risk 6; §15).
- Shared IR (NC-010): C# `using` lowers to shared cleanup semantics in HNIR, and the shared IR must not expose C#-specific `using` constructs as required backend primitives (Plan §8A.1, §8A.4).
- Test (Plan §14.2): `using` in every form frees its resource on normal exit, `return`, `break`, `goto` and exceptions, including when the body or `Dispose` throws, with the debug registry reporting no leak; a `using` variable that is returned, stored, or captured draws the escape warning.
- The earlier draft's `using` for owned native objects (draft §6.2, D-002) is close in effect, but without owned/borrowed annotations (draft §0, R5).
- `FreeAndNil` must be generic because C# `ref` parameters are invariant (CS1503). C# rejects properties (CS0206), read-only fields (CS0199), `using` variables (CS1657) and value types (CS0452) as its argument, which is why `using` calls `Free`. The `class` constraint still admits strings, arrays and boxes, which need the same diagnostic as `Free` (Plan §4.7; checked on .NET 10, 2026-10-30).

## Rationale

As the Plan states it:

- `using` frees "so that `using` never leaks a native class object" (Plan §2.2).
- `Dispose` runs first "so C# code that relies on it keeps working" (Plan §4.7).
- `using` frees its resource even when it is referenced elsewhere "since writing `using` asserts ownership" (Plan §2.2).
- The variable is read-only and the expression form captures its value at the start, "so the object freed is always the object acquired" (Plan §4.7).
- Garbage-collected C# code leaks under explicit destruction; `using` covers the scoped objects (Plan §4.8, risk 6; §15, risk "C# code written for a garbage collector leaks or frees too early").
- `FreeAndNil`: not recorded. The user asked what it involves, and adopted it once `TO-DO.md` set that out.

## Open points

- Plan §16, item 22, **decided** by the user on 2026-10-30 (one helper library for both stages). Still, a native class used as a `using` resource without `IDisposable` does not compile in Stage 0, so the compiler's own source keeps to `IDisposable` resources.
- The Plan names the three escape cases of the warning; it does not specify the analysis or the diagnostic further. Implemented in TO-DO "Native C#: The Escape Warning for using" as the frontend's warning `NC0004`, at each use by which a `using` variable escapes; the language reference's 4.5, rule 7, lists the escapes it finds and what it cannot follow.

## Related

- [NC-002 — Explicit destruction](NC-002-explicit-destruction.md)
- [NC-003 — Construction and destruction](NC-003-construction-and-destruction.md) (partial-object cleanup)
- [NC-003.1 — Debug allocation registry](NC-003.1-debug-allocation-registry.md)
- [NC-008 — Bootstrap and Roslyn strategy](NC-008-bootstrap-and-roslyn-strategy.md) (Stage 0)
- [NC-010 — Multilanguage architecture](NC-010-multilanguage-architecture.md) (shared cleanup semantics)
