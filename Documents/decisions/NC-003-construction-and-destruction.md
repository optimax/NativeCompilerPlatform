# NC-003 — Construction and destruction

**Status:** Approved  
**Source:** [the Plan](../NativeCSharp-Comprehensive-Implementation-Plan.md), §2 (register row NC-003), §3.2 (Destructor syntax), §4.7, §5.1, §7, §9.3, §12 (WS-B task 6), §14.2. Reconstructed from the Plan on 2026-10-30; the original specification text is not in the repository.  
**Amended by / amends:** none.

## Decision

Construction (Plan §5.1):

- Support standard C# constructors, `this(...)`, `base(...)`, field initializers, and C#-compatible virtual dispatch behavior during construction.
- Constructor failure triggers safe partial cleanup and propagates the original exception. Failed constructors clean up initialized subobjects and managed fields and rethrow (Plan §4.7).

Destruction (Plan §5.1, §3.2, §4.7):

- Each native class has a generated virtual destructor chain, even if no explicit destructor body is written.
- Destruction runs derived-to-base and finalizes managed fields at the appropriate stage.
- `~ClassName()` is a deterministic native destructor, not a CLR finalizer.
- Escaping destructor exceptions are fatal in the initial model.
- Do not silently implement a GC finalizer in place of native destruction.

## Consequences

- `Object.Free` invokes this virtual derived-to-base destructor chain ([NC-002](NC-002-explicit-destruction.md); Plan §4.7).
- In the `using` lowering, a constructor that throws frees its partial object ([NC-002 amendment](NC-002-amendment-using-frees.md); Plan §4.7).
- Compiler-managed cleanup must execute on all exceptional edges, including partially constructed objects and managed locals ([NC-006](NC-006-native-exceptions.md); Plan §7).
- Stage 0 (Plan §9.3): the compiler's own source must not rely on `~ClassName()` destructors, which Stage 0 compiles as CLR finalizers that run later, on the finalizer thread.
- Work and tests: WS-B task 6 (constructor/destructor chains and failed-construction cleanup); integration tests for constructor failure and destructor chaining (Plan §14.2); M7 cleanup tests (Plan §13).
- The C11 runtime prototype demonstrates the derived-to-base destructor chain with each level's managed-field finalization, over a base chain with VMT slots (2026-10-30, Plan §11.1). Failed-construction cleanup and a frozen VMT layout are not demonstrated (Plan §11.2).

## Rationale

Not recorded in the Plan.

The earlier draft ([Technical Design](../Native-CSharp-Technical-Design.md), superseded where it conflicts with the Plan) already required that "Constructors that fail must clean up initialized fields" (draft §6.3) and listed finalizers among the initially rejected features (draft §8); the Plan resolves the destructor syntax as a native destructor (draft §0, R10).

## Open points

- "Fatal in the initial model": the Plan qualifies the rule for escaping destructor exceptions as initial; no item in Plan §16 covers a later model.
- Plan §16, item 2: the detailed TypeDescriptor ABI, including the VMT layout and lifetime callbacks.
- Plan §16, item 9: the Windows exception implementation, through which cleanup on exceptional edges runs ([NC-006](NC-006-native-exceptions.md)).
- Plan §16, item 22, **decided** by the user on 2026-10-30 (one helper library for both stages). Destructors remain a hazard there: Stage 0 compiles `~ClassName()` as a CLR finalizer, so the compiler's own source must not rely on them (Plan §9.3).

## Related

- [NC-001 — Native classes](NC-001-native-classes.md)
- [NC-002 — Explicit destruction](NC-002-explicit-destruction.md)
- [NC-002 amendment — `using` frees](NC-002-amendment-using-frees.md)
- [NC-003.1 — Debug allocation registry](NC-003.1-debug-allocation-registry.md)
- [NC-006 — Native exceptions](NC-006-native-exceptions.md)
