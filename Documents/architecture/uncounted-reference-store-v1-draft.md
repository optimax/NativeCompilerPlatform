# Uncounted Reference Store in HNIR — Draft v1

Status: **Implemented** (landed on `main` in `fc96a3c52`, 2026-12-04, introducing HNIR format 41 for TO-DO "Platform: A Reference Stored Uncounted, for Pascal's Open Array Constructors of Interfaces" following user-approved TO-DO-PAS answer (b); HNIR is now at format 43 on `main`; no open questions remain).

## 1. Problem

Delphi's `dcc64 37.0` does not retain or release elements written straight into an open array constructor `[e0, e1, ...]` when calling a routine with a value open array parameter `procedure TakeValue(A: array of IThing)`:

- `TakeValue([TThing.Create('a')])`: `TThing.Create('a')` starts with reference count 0; converting the object to `IThing` and placing it in the caller's temporary argument array does not retain it. The callee copies the argument array on entry (`_AddRef`, count 1), making the callee's copy the new object's only holder, so `A[0] := nil` destroys it immediately.
- `TakeValue([MakeThing('e')])`: `MakeThing('e')` returns a reference owned by the caller's statement temporary (count 1); placing it into the argument array does not retain it, so the callee sees count 2 (callee's copy plus the caller's statement temporary), and the caller's statement temporary releases it after the call.
- `TakeValue([I])` (or a field, global, array element, or `var` parameter of `IThing`, count 1): placing it into the argument array does not retain it, so the callee sees count 2 and releases its copy on return, leaving `I` at count 1.

The user approved matching `dcc64 37.0` for value open arrays while keeping `const` open arrays counted by the caller so nothing leaks (TO-DO-PAS "Native Pascal: An Object Given as an Interface in an Open Array Constructor Counted as dcc64's", answer (b)).

Before HNIR format 41, a frontend could not express this in HNIR:

1. Assigning an interface element into an array or through a pointer (`Assign`) is always lowered by LNIR's lifetime lowering to a counted store (retaining the new value and releasing the old slot).
2. Copying bits through a helper (`_Move(&tmp, dst, SizeOf(I))`) required materializing a non-place expression such as `Convert(New(TThing, 'a'), IThing)` in a counted local `tmp`, which retained it and released it after the call.
3. HNIR does not convert references to raw pointers or allow `BitCast` on references.

## 2. Chosen HNIR Form

Add a dedicated HNIR statement `StoreUncounted(Expr Pointer, Expr Value) : Stmt` gated by a new language capability `Capabilities.UncountedStore` (`"ownership.uncounted-store"`).

```text
store-uncounted *pointer = value
```

### 2.1 Semantics

`StoreUncounted(Pointer, Value)` evaluates `Pointer` (of type `T*`, where `T` is not `void`), then evaluates `Value` (assignable to `T`), and stores `Value`'s representation bitwise into the memory addressed by `Pointer` (unaligned, alignment 1, as a store through `Deref(Pointer)`):

- **No retain on `Value`:** `Value` is never retained by the store. Places (locals, parameters, by-reference variables, globals, fields, array elements, `ResultPlace`, pointer targets, calls returning a reference) and pass-through conversions (`Convert` that neither boxes nor runs COM `QueryInterface` nor moves a COM count nor allocates a native delegate), `Sequence`s, `Conditional`s, nullable wrappers, and `Unbox`es of them are read directly without retaining. In particular, `Convert(New(TThing, ...), IThing)` and `Convert(New(TComThing, ...), IComThing)` produce their interface values (`{ ptr, ptr }` or COM `ptr`) directly with zero retains and zero releases.
- **No release of `*Pointer`:** whatever bytes were previously at `Pointer` are overwritten without calling any release or destructor.
- **No ownership transfer:** `StoreUncounted` does not take ownership of `Value`. If `Value` produces a freshly owned counted value (for example a call returning an interface or string, a `NewArray`, a `Box`, or a COM `QueryInterface`), the lifetime lowering holds it in a statement temporary and releases it when the `StoreUncounted` statement finishes. Therefore, when the destination buffer will be read after the store (such as across a call), the caller keeps any owned call result in a longer-lived temporary (such as a Pascal statement temporary) and passes that variable to `StoreUncounted`.
- **Untracked destination storage:** because the destination is addressed by a `T*` pointer (typically pointing into a `u64[]` raw buffer or a `StackAlloc` buffer), the lifetime lowering never tracks or releases the stored elements when the buffer is freed.
- **Allowed inside `Sequence`:** `StoreUncounted` is valid inside a `Sequence` expression (`Verifier.Sequenced`), matching `Assign`, so a frontend can populate a temporary argument buffer inline in an argument expression.
- **Works for every type and in generic templates:** `T` may be a Native Pascal counted interface (2-word `{ ptr, ptr }`), a COM interface (1-word `ptr`), a string, an array, a delegate, `object`, a counted class, a struct with counted fields (small or large > 256 bytes, copied bitwise via `llvm.memmove` without retaining fields), a scalar, or a `TypeParameterType` in a generic template (closed by `NativeCompiler.Generics.Specializer`).

### 2.2 Why a Dedicated Pointer-Target Statement

Three alternatives were considered:

1. **An untracked array type or flag (`NewArray { Uncounted = true }`)**: rejected. It would require either a new array type or runtime descriptor flag so `__nc_array_destroy` skips element releases, plus special cases across the type system, variance, element types, and LNIR's array stores, and would not cover `StackAlloc` or raw `u64[]` buffers already used by Pascal's `OpenArrayBits`.
2. **A `bool Uncounted` flag on `Assign`**: rejected. `Assign` is among the highest-frequency nodes in HNIR; adding a bool member to `Assign` would add a serialized byte to every `Assign` in every `.nlib` (including Native C#'s core and Roslyn). It would also risk passes that match `Assign` (`GivenResultsLowering`, `LastUses`, `HandedOver`, `Borrowing`, `Specializer.Copies`) conflating uncounted stores with counted assignments, and would allow writing uncounted values into tracked locals, globals, class fields, or counted array elements whose automatic release at scope/object end would cause double-frees.
3. **`StoreUncounted(Expr Pointer, Expr Value) : Stmt` (chosen)**: adds zero bytes to `Assign` and zero cost to C# modules; makes unsound stores into tracked locals, parameters, globals, fields, or counted arrays unrepresentable at the AST level (the target is always a pointer to raw memory); gives every compiler pass an explicit case; and mirrors `Take(Place)` by existing only before lifetime lowering (`!LifetimesExplicit`) and lowering cleanly into a plain LNIR `Assign(Deref(pointer), value)` so the LLVM backend needs no new store path.

## 3. Verifier Rules

`NativeCompiler.Hnir.Verifier` enforces the following rules on `StoreUncounted(Pointer, Value)`:

| Rule | Code | Check |
| --- | --- | --- |
| Capability | `NCP0002` | Records `Capabilities.UncountedStore` (`"ownership.uncounted-store"`) as used; a module that does not declare it is refused. |
| Lifetime stage | `NCP0020` | Refused in a module with `LifetimesExplicit == true` (the lifetime lowering replaces every `StoreUncounted` with a plain `Assign` through `Deref`, matching `Take`). |
| Pointer operand | `NCP0006` | `Pointer` must have type `PointerType(T)` where `T` is not `VoidType`. Non-pointers, `null` (untyped), and `void*` are refused. |
| Value operand | `NCP0006` | `Value` must be assignable to `T` (`Expect(TypeOf(Value), T)`). |
| COM to `object` | `NCP0032` | Storing a COM interface reference into `object*` is refused, matching `Convert`. |
| Sequences | `NCP0019` | Permitted as a statement inside `Sequence` (`Verifier.Sequenced`). |

## 4. Pipeline Behavior

- **HNIR binary format (`HnirBinary`)**: bumped from format **40** to **41** (`HnirBinary.Generated.cs` regenerated by `tools\HnirBinary`).
- **HNIR text (`HnirText`)**: printed as `store-uncounted *<pointer> = <value>`.
- **Nodes & Pruning (`Nodes`, `Pruning`)**: walks `Pointer` and `Value`, reaching all referenced types, functions, globals, and constructors.
- **Specialization (`NativeCompiler.Generics.Specializer`)**: rewrites `Pointer` and `Value` in `Stmt`, closing type parameters in generic templates.
- **Given-results lowering (`GivenResultsLowering`)**: lowers `Pointer` and `Value` in both block and sequence statements, wrapping any given-result call temporaries around the statement (never giving `*Pointer` directly to a `GivenCall` or calling a struct's `Assigner`).
- **Borrowing (`Borrowing.cs`)**: when the pointer's element type is counted, conservatively marks `into.Everything()` (as a pointer store may alias memory) without setting `Releases = true` or adding `ImplicitWrites` (because nothing is released).
- **Addresses (`Addresses.cs`)**: marks `Value` as `Lost`, marks struct pointer fields in the target type as `Reinterpreted`, and marks `Pointer` as `Lost` when the target element type is counted (so storing uncounted through `&countedParam` still marks the parameter written-through and keeps lifetime soundness).
- **Last uses & Handed over (`LastUses.cs`)**: treats both `Pointer` and `Value` as non-owning reads (`owned: false`), so variables are never moved/cleared by `StoreUncounted` and parameters are never handed over.
- **Lifetime lowering (`LifetimeLowering.cs`)**: lowers `StoreUncounted(Pointer, Value)` inside `InPlace` to a plain LNIR `Assign(Deref(Value(Pointer)), ReadUncounted(Value))` (inserting `Default(T)` for `NullType` or `Convert(..., T)` when `TypeOf(Value) != T` so the LLVM store always has exact target type `T`, e.g., 16-byte `{ ptr, ptr }` for a non-COM interface). Emits zero `Retain` and zero `Release` for the target slot or borrowed source.
- **LLVM backend (`NativeCompiler.LLVM`)**: refuses a module declaring `Capabilities.UncountedStore` with `!LifetimesExplicit`, and refuses any unlowered `StoreUncounted` statement. Lowered `Assign(Deref(ptr), val)` uses the existing unaligned `LLVMBuildStore` (and `AssignInMemory` `llvm.memmove` without retain for structs > 256 bytes), handling Native Pascal 2-word interfaces, COM 1-word interfaces, strings, arrays, delegates, classes, `object`, and structs identically at `-O0` and `-O2`.

## 5. Impact on Native C#

Native C# is completely unaffected:

- `CSharpFrontend` neither requires nor declares `"ownership.uncounted-store"` and never emits `StoreUncounted`.
- If a C# module ever emitted `StoreUncounted`, the verifier would reject it with `NCP0002`.
- `Assign` is unchanged, so C# `.nlib` files incur zero size or compile-time overhead from this feature.
- When a C# program joins a Pascal `.nlib` that declares `"ownership.uncounted-store"`, `NlibJoin` unions the capabilities and the platform lowers Pascal's `StoreUncounted` statements without affecting any C# function.
