# Strings and Lifetime Lowering v1 — Draft

**Status:** Built (2026-10-30: strings in HNIR and the backend 410cee9c, the lifetime lowering ed39f302, strings from C# 076cb473); the string's layout is the [object ABI](object-abi-v1-draft.md)'s (its section 3). The first reference-counted type, and the first explicit lifetime operations (Plan §8A.4); milestone M3 (Plan §13). Implements NC-004 and NC-007 Rev. 2 for strings ([NC-004](../decisions/NC-004-native-types-and-abi.md), [NC-007 Rev. 2](../decisions/NC-007-rev2-object-model.md)); companion to the [type model draft](type-model-v1-draft.md).

This draft fixes what the M3 tasks implement: the string's layout, its operations in HNIR, the ownership convention, the pass that makes lifetimes explicit, the runtime helpers, and how leaks are checked. Nothing here freezes the ABI (Plan §16, item 2).

## 1. Representation

A string reference points to the object's start (NC-004 as amended). On Windows x64:

| Offset | Size | Contents |
|---|---|---|
| 0 | 8 | descriptor pointer: the module's string descriptor |
| 8 | 4 | reference count, atomic; negative for an immortal string |
| 12 | 4 | length in UTF-16 code units |
| 16 | 2 × length | the code units |
| 16 + 2 × length | 2 | NUL |

- **Immortal strings.** A literal is a constant global with a negative count, never written: retain and release leave it alone. The empty string is the literal `""`; a concatenation whose result is empty returns it, as C# returns `String.Empty`.
- **Null is distinct from empty** (Plan §4.4). A null string is the null pointer.
- **The descriptor** is the strings' descriptor, `desc.String`, laid out as every descriptor is (the object ABI's section 4): its base `desc.Counted`, which marks it counted, its name, its interface map and the root class's VMT, so that `object`'s virtual methods dispatch on strings. It identifies the kind for type tests and for retain and release through `object`.
- The length is 32 bits, as C#'s `Length` is an `int`.

## 2. Operations in HNIR

| HNIR | Meaning |
|---|---|
| `Const(string, String)` | a literal |
| `Binary(Add, string, string)` | concatenation; a null operand counts as empty, and the result is never null (C#'s `string.Concat`) |
| `Binary(Eq` or `Ne, string, string)` | ordinal equality of the code units, null-safe: null equals only null |
| `StringLength(s)` | the length, an `int`; a null string fails |
| `StringChar(s, i)` | the code unit at `i`, a `char`; a null string or an index outside `[0, Length)` fails |
| `StringOf(source, start, length)` | a new string of `length` code units of a string or a `char[]` from `start`, owned; a null source, or a range outside it, fails (added with the native core's `StringBuilder`, 2026-10-30) |
| `UniqueString(place, length?)` | the string in a place made its own, and the address of its first code unit, a `char*`, to write its units through: a string whose count is one is kept (with a length not above its own, cut where it is, its NUL after the last unit kept), any other (shared, a literal, null, or too short) replaced by a new one of its units that fit, the others zero, and released; a negative length fails. A value parameter made its own counts as assigned, so it is retained on entry and the caller's string is never written (TO-DO-PAS "Platform: A String's Characters Written in Place", 2026-11-07) |

`char` is HNIR's `Char` primitive, an unsigned 16-bit code unit. It converts to and from the integer types and compares as an unsigned integer; C#'s arithmetic on `char` is arithmetic on `int` after an implicit conversion, which the frontend makes explicit.

A failure traps, as division by zero does, until the native core has `NullReferenceException` and `IndexOutOfRangeException` (Plan §7). A concatenation longer than `int.MaxValue` traps too, where C# throws `OutOfMemoryException`.

## 3. Ownership convention

The convention says who holds a counted reference (+1) and when it is released (Plan §4.2: copying retains, the end of a lifetime releases).

- **Owning slots** hold +1: locals, fields, globals, and the parameters a function assigns.
- **Parameters are borrowed.** The caller keeps each argument alive for the duration of the call. A function that assigns a parameter retains it on entry and releases it on exit, as it does a local.
- **Parameters handed over.** In a module where every call of a function is the module's own (an executable, or a DLL that joins the core), a function called only directly that stores a by-value parameter of a type whose end runs no code into a slot, or returns it, before anything can leave it, and never reads it after, takes the argument over: the caller passes it owned, and the callee releases it should it end before the store (`NativeCompiler.LNIR`'s `implementation.md`, "Parameters handed over").
- **Results are owned.** A function returns its RC result retained; the caller releases it or moves it into a slot.
- **Values.** An RC expression is *owned* (a call, a concatenation, an explicit `Retain`) or *borrowed* (a local or parameter read, and a literal, which is immortal). A field or global read is retained, and so owned: a call made while the value is in use could store another value in the field and release this one.
- **Storing** into an owning slot moves an owned value and retains a borrowed one. The slot's old value is released after the store, so storing a slot's own value into it is safe.
- **Returning** moves an owned value and retains a borrowed one.
- **A last use moves.** An owned variable's value that goes into a store, a return or an argument handed over where the variable is not read again before it is written or the function ends is moved, the variable cleared, where it was retained and the variable released as the function ended; only for types whose end runs no code, so that no destructor runs earlier, and not for a struct the backend copies in memory, beyond 256 bytes, whose move would cost code that grows with its fields (`NativeCompiler.LNIR`'s `implementation.md`, "Moves at a last use").
- **Borrowing uses**, such as an argument, an operand of concatenation, equality, `Length` or indexing, or a condition, release an owned value after the use. An expression statement releases its owned result.
- **`?:`** yields an owned value: each branch retains a borrowed result.
- **Scopes.** An owned local starts null and is released on every exit from its function: each `return`, the end of the body, and an exception passing through.
- **Fields** are released when their object is freed, by the object's `__destroy`: every class's fields after the last destructor of the chain has run, the derived class's first, as Delphi frees an object and as the CLR keeps an object's fields until its finalizers have run (NC-003; the backend's `implementation.md`, Destructors; not the C11 prototype's order, each class's fields after its own destructor, as C++ destroys members). A destructor can still read every field of the object, a derived class's too, which a base's destructor reaches through a virtual method.
- **Globals** are never released.
- **`object` slots** are counted dynamically (Plan §4.2): a string, an array or a box in one is retained and released, a native class object is not. Every counted kind's descriptor has `desc.Counted` as its base, which is how `__nc_retain` and `__nc_release` tell them apart. Boxes hold one primitive value behind the common header, with a descriptor per type that unboxing and type tests compare. Interfaces still hold only native class objects.

## 4. Lifetime lowering

HNIR keeps lifetimes implicit (Plan §8A.4). `NativeCompiler.LNIR`'s first pass, the lifetime lowering, rewrites a verified module into HNIR with explicit operations:

- `Retain(e)`, an expression that yields `e` retained;
- `Release(e)`, a statement that releases `e` (null is ignored);
- owned temporaries, as locals named `$rc<n>`, which hold an owned value between its creation and its last borrowing use. A temporary is released and set to null after that use. When an exception skips that, the catch clause that takes it in the same function releases it as the clause begins, with every temporary of its `try`'s body and filters; being a local, it is otherwise released by the function's `finally` as the exception leaves (TO-DO "Native C#: Temporaries of an Expression That Throws"). A temporary is so null whenever its expression runs, and is assigned without a release first, but in a filter, which an exception inside it makes decline;
- each function body wrapped in a `try`/`finally` that releases its owned locals and assigned parameters, so that every exit, normal or exceptional, releases them. A function without RC slots is unchanged.

The lowered module says so (`Module.LifetimesExplicit`). The verifier rejects `Retain` and `Release` in a module that does not, since frontends never write them, and the backend refuses an RC type in a module that is not lowered. The pass is the first step of LNIR; the CFG, SSA and explicit cleanup edges that Plan §8A.4 describes come later, under the same ownership rules.

## 5. Runtime helpers

The backend emits these internal functions at the first use of a string, so a program without strings imports nothing for them:

| Helper | Does |
|---|---|
| `__nc_retain(p)` | null and immortal objects aside, adds one to the count atomically |
| `__nc_release(p)` | null and immortal objects aside, subtracts one atomically; at zero, frees the object |
| `__nc_string_new(n)` | allocates a string of `n` code units with a count of one and its NUL |
| `__nc_concat(a, b)` | concatenation, by section 2's rules |
| `__nc_string_equals(a, b)` | ordinal equality, by section 2's rules |

Memory comes from the process heap, as class objects' does. LLVM turns copy loops into `memcpy` and `memset` calls, which the C runtime normally supplies; without it, the module imports them from `ntdll`, which exports them, as it already imports `__C_specific_handler`.

## 6. Leak checks

Each allocation of an RC object adds one to an atomic module count, and each free subtracts one. The helper library's `NativeDiagnostics.LiveObjects()` reads it: natively an HNIR `LiveObjects` expression, and at Stage 0 a method that returns 0, since the CLR has no such count. A native fixture (`ExpectNative`) returns the count at the end of `Main`, which must be zero, with every literal immortal and so not counted.

## 7. Arrays

Arrays are the second counted type and follow the same rules (NC-004, Plan §4.5):

- **Layout:** the strings' header (descriptor, count, length) and then the elements, zeroed at creation, in their natural size; an interface element is a pair.
- **Descriptors:** `desc.Array` for elements that are not counted, and `desc.Array.Counted`, whose destroy function releases each element. The last release of any counted object runs its descriptor's destroy function, if it has one, before freeing it; strings have none.
- **Operations:** `NewArray` (a negative length fails, as C# throws `OverflowException`), `ArrayElement` read and written with a null check and a bounds check (`IndexOutOfRangeException`), and `ArrayLength`. `ArrayIsUnique` tells whether the array in a place has a count of 1, and `ResizeArray` resizes such an array in place, ending the dropped elements as its destroy would and moving the kept ones bitwise (TO-DO "Platform: An Unshared Array Resized in Place").
- **Ownership:** an array is counted like a string; an element of a counted type is owned by the array, read like a field (retained) and stored like a field (the old element released after the new value exists). An array of native class references does not own them.

## 8. Structs with counted fields

A struct with a counted field, directly or in a struct field, is counted field by field (NC-004's generated copy and finalize): retaining it retains each counted field, releasing it releases each one, and the ownership rules of section 3 apply to it as to a string. A field of a struct in a place is read and written in that place, never through a copy. Arrays of such structs have a descriptor per struct whose destroy function releases those fields in each element, and an object's `__destroy` releases every counted field of its class, struct fields included.

## 9. Results with value hooks

The user's answer (a) of 2026-11-29 to TO-DO "Platform: A Result With Value Hooks in Storage the Caller Gives, as dcc64": the caller gives such a result its storage, as dcc64 37.0 does, by a rule of the platform's, "no difference in semantic between Pascal code and C# code. The platform decides what happens, and the same thing should happen in both cases." Found by the Pascal line (the Language Reference's section 16, items 419 and 339; its probe `rt13\M1.dpr`).

A *struct with value hooks* is one HNIR's rule for parameters passed in place calls so (`InPlaceParameters.HasValueHooks`; the generics draft's section 12.10, item 9): a struct whose definition names a `ValueInitializer`, an `Assigner` or a `Finalizer`, or that holds a field of such a struct, directly, through a distinct type or through a fixed buffer; a distinct type over one is one too. Today Native Pascal's custom managed records and the records and static arrays that hold them are the only ones; C# code refuses them (NCP1010, the across draft's section 6.5).

### 9.1 The rule

A function whose result type, closed, is a struct with value hooks has a *given result*: its caller gives the storage of the result, already begun (the struct's `ValueInitializer` has run on it), and ends it (its `Finalizer`) when it is done with it. The function neither begins nor ends the storage, on any exit, an exception included; it writes the result into it.

The result's type alone decides, as the type decides a parameter passed in place: HNIR carries no flag for it. A function, its overrides and the slot they fill, an interface's method and its implementations, a delegate type and the functions given as one agree because their result types are the same. Which storage a call is given depends on the type too, never on the language: a fixed-length array's result always goes through a temporary (section 9.3). A template's result of a type parameter is decided for each instance by the specialization pass, as its parameters passed in place are (Specializer's `Rewrite`).

### 9.2 In the function: `ResultPlace`

HNIR's expression `ResultPlace` is the place of the function's result, in a function whose result is not void and not returned by reference (HNIR format 38; CoreMath part 1 took 37 first). For a given result it is the storage the caller gave. For any other result it is a local the platform makes, begun as a local of its type is, whose value a `Return` without a value returns. A language whose functions have a result variable (Native Pascal's `Result`, an `Exit(V)` assigning it) lowers it to `ResultPlace`, so the same code serves an instance whose result is given and one whose result is not.

`Return(value)` stays as it is. Of a given result, the value is stored into the storage as an assignment of the type stores it (its `Assigner` where the struct names one, else a copy). A call whose result is given is instead given the storage itself, so `return F(x);` writes nothing twice, except a call whose result is a fixed-length array, which goes through a temporary and is then assigned (section 9.3). C#'s `return e;` is `Return(e)`.

### 9.3 At the call: the storage

The platform's lowering of given results gives each call of a function with a given result its storage. It is a pass after specialization and before the lifetime lowering, so it sees every instance closed, and every language's code passes through it. The storage is:

- **The target itself**, in two cases, with no temporary made, and neither the `Assigner` nor a `Finalizer` run for the assignment:
  - where a statement assigns the call to a local variable or a parameter by value of the result's type, `x = F(…)`, and nothing of the call's arguments names `x` (no read of it, no address of it taken). The local is begun already, as every local of the type is (the Language Reference's section 16 listed this as item 339 until part B).
  - A parameter by value is the function's own copy, begun and ended as a local is: inside `procedure P(V: TR)`, dcc64 37.0's `V := MakeR(3)` hands `MakeR` the parameter `V` as its result, and Native Pascal makes such a parameter its own copy as dcc64 does. The pass runs after specialization, when no parameter is passed in place where in memory: each is resolved by reference or by value, and one resolved by value is one no statement writes, since the verifier refuses any write to it before the pass (NCP0043). The backend passes every parameter by value as a copy of its argument, a large struct's as the address of a copy its caller makes (ByCopy), so a call given the parameter writes nothing of its caller's. A parameter by reference (`var`, `out`, a `const` one passed in place) gets a temporary, as other targets do.
  - where a statement assigns the call to `ResultPlace` of a function whose own result is given. Native Pascal's `Result := F(…)` gives the inner call the storage the function was given.
  - This holds for a record, a record holding a static array among them, never for a fixed-length array (below).
- **A temporary of the statement**, for every other call. All of a statement's temporaries are begun when the statement starts, in the order HNIR evaluates their calls, before anything of the statement is evaluated. They are ended when the statement ends, the last begun first, on every exit (a finally). A call that a short-circuit skips, or that an exception keeps from running, still has its temporary begun and ended (the Language Reference's section 16 listed this as item 419 until part B).

A statement's extent, for its temporaries:

- an expression statement, an assignment, a `Return` and a local's initialization: the statement;
- an `if`'s condition and a loop's condition: each evaluation of the condition, its temporaries ended before a branch or the body runs;
- a `switch`'s selector: the whole `switch`, its temporaries ended after it, as dcc64 ends a `case` selector's.

Native Pascal's `case`, `if` and loops lower to these forms, as its `R := F(…)` does to the assignment. Every other target gets a temporary and the type's assignment, as dcc64 37.0 gives none of them itself. The Pascal line's probe `resprobe\P1.dpr` (2026-11-29) tried these: a local the arguments name, a global, a field of a global or local record, an element of a static or dynamic array, a class's field, a pointer's target, and a `var` or `out` parameter.

**Fixed-length arrays** (ATLAS DevTools' decision of 2026-11-29, from the probes below). A call whose result is a fixed-length array is never given its target itself: its result always goes through a temporary of the statement, then the type's assignment into the target, at every level. That includes a local of its type and the caller's `ResultPlace`, which a record's result is given itself (`Result := F(…)` and `return F(…)` in a function whose result is the array). The rule is the type's, not the language's.

In HNIR the type says so: `StructDef.FixedArray`, listed `fixed-array`, marks a struct that is a fixed-length array of one element type. Its fields are its elements, in order, all of one type. A long array is laid out in parts, each part a struct marked so, and its parts share one innermost element type, the last part shorter. The verifier checks this shape (NCP0044). A distinct type over such a struct is a fixed-length array too.

Native Pascal marks every static array's struct (part B). The C# frontend lowers no struct as a fixed-length array. Its fixed buffers are `FixedBufferType` fields of a primitive element type in an ordinary struct, never with value hooks. It has no case for `[InlineArray]`, whose structs it does not lower as arrays; should it lower them so, it marks them, and the rule holds unchanged.

dcc64 37.0's probes (the platform's own probes, `G1.dpr` and `G2.dpr`, run on 2026-11-29) show the rule. `TR` is a record whose `Initialize` gives `V` the next multiple of 10 and logs `I<V>`, whose `Finalize` logs `F<V>`, and whose `Assign` logs `A<Dest.V><<Src.V>`. `TPlain` has `Initialize` and `Finalize` only (`PI`, `PF`). Each function logs its name, its argument and its result's `V` as it starts (`MakeArr2:40,50`). Each line is a statement and what it logged.

- `TArr = array[1..2] of TR`.
- `THolder = record Tag: Integer; R: TR end`.
- `TBoxArr = record Tag: Integer; A: TArr end`.
- `THolderArr = array[1..2] of record Tag: Integer; R: TR end`.
- `TPlainArr = array[1..2] of TPlain`.

A record's result, a record holding a static array's too, is given the local itself, and `Result := MakeR(N + 1)` gives the inner call the outer one's storage:

```text
R := MakeR(1): MakeR1:10                                  (G1; R: TR, a local)
H := MakeHolder(4): MakeHolder4:120                       (G1; H: THolder)
B := MakeBoxArr(1): MakeBoxArr1:10,20                     (G2; B: TBoxArr)
R := RThroughResult(6): RThroughResult6:90 MakeR7:90 back (G2; RThroughResult does Result := MakeR(N + 1))
```

A static array's result goes through a temporary: begun before the call, assigned element by element (a copy where the element has no `Assign`), then finalized. This holds for a local, for one an `out` parameter was given before, and for `Result` in a function whose result is the array:

```text
A := MakeArr(2): I40 I50 MakeArr2:40,50 A20<40 A30<50 F40 F50                       (G1; A: TArr, a local)
OutArr(A): F60 F70 I80 I90 OutArr                                                   (G1; another local A: TArr)
A := MakeArr(3): I100 I110 MakeArr3:100,110 A80<100 A90<110 F100 F110               (G1; that A, after OutArr(A))
H := MakeHolderArr(2): I100 I110 MakeHolderArr2:100,110 A30<100 A40<110 F100 F110   (G2; H: THolderArr)
P := MakePlainArr(3): PI120 PI130 MakePlainArr3:120,130 PF120 PF130                 (G2; P: TPlainArr)
A := ArrThroughResult(4): I140 I150 ArrThroughResult4:140,150 I160 I170 MakeArr5:160,170 A140<160 A150<170 F160 F170 back A70<140 A80<150 F140 F150
                                                                                    (G2; ArrThroughResult does Result := MakeArr(N + 1))
```

A discarded call is a temporary of the statement for both, as above:

```text
MakeR(5);: I130 MakeR5:130 F130                                                     (G1)
MakeArr(6);: I140 I150 MakeArr6:140,150 F140 F150                                   (G1)
```

`tests\PascalExecution`' `BigManagedArrays`, whose expected output is dcc64's, shows the same for `A := MakeBig` of a 5000-element array of `TR`: `I0 F5000 A5000 first A44098=49098r last F54097`.

### 9.4 Through slots, interfaces and delegates

The backend passes the storage's address as the function's last parameter, after the receiver and the others, the function returning void, at every size but 0. This is ABI version 2's large result (the object ABI draft, section 7), extended to every given result: a struct of 256 bytes or fewer was returned by value until now. A given result of no bytes has nothing to write, so no address is passed, and the caller still begins and ends it. The functions in slots, interfaces' tables and delegates' code are compiled so, and thunks forward the address as they forward a large result's. A multicast delegate gives each of its calls the same storage, so the last call's result is what stays.

The object ABI's version 9 and HNIR's format 38 (37 where it was built; CoreMath part 1 took 37 in `main` first). A module made before them is refused as for any version change, since its functions begin their results themselves.

### 9.5 The lifetime lowering

The given storage is the caller's: a local, a parameter by value or a temporary, which the call writes. A parameter by value given so is one the function writes, retained on entry as a parameter stored into is. Borrowing's summaries take a call with a given result as a write of that place, and a temporary's beginning and end as calls of the struct's hooks. What section 8 does for a struct's counted fields is unchanged.

### 9.6 The parts

- **Part A, the platform's** (TO-DO "Platform: Results With Value Hooks Given by the Caller (HNIR Format 37, Object ABI 9)"):
  - `ResultPlace`, the rule and the Verifier's checks (format 38);
  - `StructDef.FixedArray` and its checks (format 38, section 9.3);
  - the lowering of given results, a fixed-length array's result through a temporary at every level;
  - the specialization pass's resolution for each instance;
  - the backend's passing (ABI 9) and Borrowing's writes;
  - the checks: IRVerifier, with the fixed arrays' shape; FrontendContract's modules made by hand reproducing `M1.dpr`'s order at -O0 and -O2, and a fixed array's result through a temporary for a local and through a function's `Result`, a record holding one given itself, and a parameter by value given itself, through a temporary where the call's argument names it; Generics' template of `T` at a struct with hooks and at `i32`, its result and a parameter by value of `T`; NativeExecution and SelfHost Stage 1 unchanged, since C# has no such struct.

  Part A changes what Native Pascal's code does today (the two causes under part B). So main never sees part A alone: no gate keeps today's Pascal code out of the rule (ATLAS DevTools' decision of 2026-11-29).
- **Part B, the Pascal line's** (TO-DO-PAS "Native Pascal: A Statement's Custom Managed Record Results Initialized When It Starts, as dcc64"). Native Pascal's frontend, each built (section 9.7, part B as built):
  - **drops its own temporary at a call** of a function whose result is given (`MakesManaged`, `Made`). Today it writes `sequence { managed$1 = call F(…); live$2 = true } => managed$1`, or `managed$2 = call F(…)` at a statement's level, and finalizes `managed$1` itself. Instead it leaves the call bare where its value is used (an argument, a condition, a discarded call), and writes `R := F(…)` as a plain assignment, so that the platform gives the storage. Left as it is, the platform gives the call a second temporary and copies it into the frontend's, so the value is begun once more and ended twice. A temporary of its own assigned at a statement's level is given itself as begun storage, which the frontend never began (cause 1). Built: `Made` leaves the call bare.
  - **drops its own handling of `Result`.** Today it begins its local `Result` itself (the record's `ValueInitializer`, or `TemplateResultBegun` and its kin in a template), finalizes it where the body raises, and ends with `return Result`, counting on the bits to move out. Instead `Result` is `ResultPlace`, `Exit(V)` an assignment to it, and the function's returns are without a value, with no beginning and no end of `Result`. Left as it is, the platform stores the local into the storage with the type's `Assigner`, over storage its own temporary never began, and the local is never ended (cause 2). Built: `FunctionContext.ResultGiven`.
  - **marks every static array's struct `FixedArray`** (`Lowerer.StaticArrays.cs`' `ArrayStruct`, a long array's parts too), so that a static array's result goes through a temporary, as dcc64's does. Built.
  - **begins every local of a struct with value hooks** that a statement may assign a call to, since the platform gives such a local itself and takes it as begun. Built: every managed local is begun where its routine starts, as before (`InitializeLocals`), and so are the locals of npas's own that it gives a call itself, a `with` statement's and a for-in loop's managed enumerator;
  - lowers `case` as a switch (section 9.7). Built;
  - runs `M1.dpr` as dcc64 does. Built: `tests\PascalExecution`' `GivenManagedResults` holds `M1.dpr`'s statements and the probes' of part B as built below, with dcc64 37.0's output.

  Until part B, `tests\PascalExecution` fails 27 checks (with part B, none): nine programs, each at -O0, at -O2 and at -O0 against the run-time library's `.nlib` files, the three outputs alike. Every changed statement is one of the two causes:
  - `DiscardedResults`: `MakeManaged(51);` and `MakeMixed(52);` finalize their results twice (cause 1).
  - `BigManagedArrays`: `A := MakeBig` assigns into the frontend's unbegun temporary (`A0=49098r`) and never finalizes `Result`'s 5000 elements (cause 2), then copies the temporary into `A`.
  - `ManagedValues`: an extra `Assign` and a finalize of an unbegun record for each result (causes 1 and 2). `while Make(I).Name <> 'm2' do Inc(I)` never ends, since `Make`'s `return Result` is now `TTracked.Assign` into the storage, and that operator appends `*` to `Name` (cause 2).
  - `ConstructorTemporaryStart` (`if Total(MakeBox(2)) > 0`), `DefaultManagedVariables` (`MakeBoxExit;`, whose function does `Exit(Default(TBox))`), `ValueOpenArrayManagedRecords` (`PV(MakeR(8))`), and `GenericTemplateArrays`, `GenericTemplateCounted` and `GenericTemplateValues` (their templates of result `T` at a managed record): an extra `Initialize`, an extra `Assign` and a second `Finalize` (causes 1 and 2).

  The two parts land together. Part A is built on a branch of its own with its checks, PascalExecution aside. The Pascal line builds part B over it, and both land in one push of the Pascal line, as `TObject.NewInstance`'s platform commits did (1f1af7ba3).
- **C#** needs nothing while it refuses these structs. If the across draft lets C# code use them, its calls follow this section unchanged.

### 9.7 As built

Part A as built (TO-DO "Platform: Results With Value Hooks Given by the Caller (HNIR Format 37, Object ABI 9)"; LNIR's `GivenResultsLowering`, HNIR's `GivenResults`) reads the sections above so where they leave a choice:

- **HNIR's forms.** Besides `ResultPlace`, format 38 has the statement `GivenCall(call, storage)`, which only the lowering of given results writes, `Module.ResultsGiven`, which it sets, and `StructDef.FixedArray` (section 9.3), which a frontend sets. In a module whose results are given, every call of a given result is a `GivenCall`'s, a given function's returns are without a value, and only a given function names `ResultPlace` or returns without a value (NCP0044). The backend refuses a module whose functions have given results but which the pass has not lowered.
- **Each instance** (9.1). The specialization pass keeps a template's `ResultPlace`, typed as the instance's result; whether the instance's result is given is decided after it, by the lowering of given results from the closed result type. An instance of a struct whose hooks do nothing, which the pass leaves without them, is not given, which nothing observes.
- **Not naming the storage** (9.2, 9.3). A target is given itself only from a statement in a block, not from an assignment inside an expression's sequence (the specialization pass's temporaries for arguments passed in place), which copies the temporary its call is given. The condition that the call's arguments do not name the target holds for `ResultPlace` too: `return F(Result)` and `Result := F(Result)` give the call a temporary, then the type's assignment, and for a parameter by value: `V := F(V.X)` does the same. A returned value that is not a place is copied, since an `Assigner` takes a place.
- **A parameter by value** (9.3) is given itself as a local is: one neither by reference nor passed in place where in memory (`Parameter.InPlaceWhereInMemory`, none left after specialization). The verifier refuses a `GivenCall` into a parameter by reference or passed in place where in memory (NCP0044), and the lifetime lowering takes a parameter given as a `GivenCall`'s storage as assigned (`FunctionLowering.Assigned`), retained on entry and released as it ends.
- **Fixed-length arrays** (9.3). `GivenResults.IsFixedArray` asks a struct's `FixedArray`, through a distinct type. The lowering gives such a call neither a local nor `ResultPlace` itself. The call goes to a temporary of the statement, then the type's assignment, in an assignment and in a return alike. The verifier refuses a `GivenCall` of one into `ResultPlace` (NCP0044). A struct marked so needs a field at least, its fields all of one type, or each field a struct marked so, all of one innermost element type, the first field's through the parts (NCP0044).
- **A switch** (9.3) is a breakable block whose first statement assigns its selector to a local, the form C# lowers a `switch` to and Native Pascal's `case` is to take (part B); its selector's temporaries are held over the whole block.
- **Beginning and ending** a temporary are those of a value hook: zeroed, then the struct's `ValueInitializer` where it names one; its `Finalizer`, else its zero where it holds counted parts. One whose beginning raises ends those begun before it.
- **Borrowing** (9.5) takes a function's `ResultPlace` as a by-reference parameter after its others, and a `GivenCall` as a call passing its storage for it, so that what a callee writes or lets go there reaches the storage as through any by-reference argument.

Part B as built (TO-DO-PAS "Native Pascal: A Statement's Custom Managed Record Results Initialized When It Starts, as dcc64"; Native Pascal's `Lowerer.ManagedRecords.cs` and the files it names) reads the sections above so where they leave a choice. Its probes are dcc64 37.0's of the Pascal line's own programs (2026-11-29), each statement's log as in 9.3's:

- **A statement given whole.** The platform gives a call its storage from the statement that holds it (9.3; 9.7's *not naming the storage*), so Native Pascal gives it each such statement as one HNIR statement. `R := F(…)` is a plain `Assign` of the call (`AssignManagedFrom`). Where its order of evaluation takes the arguments' calls first into temporaries (`Lowerer.Order.cs`), their statements run inside the call's first argument (`GivenFirst`), so that the call stays the assignment's value. A statement whose call of a given result is itself taken first, into a temporary of npas's that keeps a copy of the bits of the platform's temporary, is one expression statement of a sequence (`OneStatement`), so that the platform's temporary is the statement's: `N := G + MakeR(1).V` logs `I90 MakeR1:90 F91`, `TakeR(MakeR(6), G)` `I140 MakeR6:140 TakeR146,601 F146`, as dcc64's. `Write` and `WriteLn` are one statement so too (`WrittenAsOne`): `WriteLn(MakeR(7).V, ' ', MakeR(8).V)` ends both after the line.
- **A place and its value.** An assignment of a call making a managed record evaluates the call before the place's calls, whatever the record's size (`ValueFirst`), as dcc64 37.0 does: `Arr[Index(1)] := MakeR(4)` logs `I100 MakeR4:100 Index1 A20<104 F104`, a 24-byte record holding a string alike. A value of another type converted by `Implicit` comes after the place, its temporary still begun first: the place's calls run in the call's first argument (`InOrder`), `Arr[Index(2)] := 7` logging `I130 Index2 Imp7:130 A30<137 F137`.
- **Conversions and `Exit`.** dcc64 37.0 gives `Implicit`'s call a temporary and `Assign` even for a local (`R := 7`: `I40 Imp7:40 A20<47 F47`, `var W: TR := 10` too), and so `Exit(V)` (`Exit(MakeR(5))`, `Exit(N)`). Native Pascal assigns them through the local's or `ResultPlace`'s address (`NotItself`: `Deref(AddressOf(R))`), a target the platform does not give itself, so the call gets a temporary and the `Assigner`. An explicit typecast (`TR(8)`), an operator, and a call through a procedural value, an anonymous method, a method pointer, a virtual method, an interface or a property's reader are given the local itself, as dcc64 gives it; a for-in loop's `Current` too.
- **`Break` in a `case`.** HNIR's `Break` leaves the innermost breakable block, which a `case` now is, so a `Break` inside a `case` inside a loop is a `goto` to a label right after the loop (`BreakOut`).
- **Temporaries of npas's own.** A `with` statement's call and a for-in loop's managed enumerator are locals of npas's, begun before the call is given them itself and ended after the statement, as dcc64 37.0 holds them (`with MakeR(11) do`: `I150 MakeR11:150 with 161 F161`). A record constructor's called on the type and `Default(T)`'s stay npas's own temporaries (`NewManagedRecord`), as before; `Default(T)` assigned to a variable still differs from dcc64's, which npas keeps (the Language Reference's section 3.4, item 2, its deviation; the user's answer (a) to TO-DO-PAS "Native Pascal: Default(T) Given to a Managed Record With an Assign Operator, as dcc64?", 2026-11-30).
- **Templates.** A template's `Result` of a type parameter is `ResultPlace`, which each instance's pass gives as 9.1 says. A call of a result of a type parameter is the platform's given call at an instance whose argument has value hooks: made as a statement, the call alone (`TypeFact`'s `HookedFact`, which the pass folds); its value used, assigned in a sequence to npas's temporary as before, which is then a copy of the bits of the platform's temporary and which npas does not end there, so that at every other instance the template's code is what it was; assigned, a plain assignment of the call; `Exit(V)` through a temporary and the `Assigner`. `Write` and `WriteLn` are one statement only at such an instance.
- **A value parameter.** Assigned a call (`V := MakeR(3)` inside `procedure P(V: TR)`), the parameter, the routine's own copy (`CopyManagedParameter`), is given to the call itself, as a local is (9.3), as dcc64 37.0 gives it (`ByValue(R): I50 A50<10 in10 MakeR3:10 V13 F13`), and through a temporary and `Assign` where the call's arguments name it (`V := MakeR(V.V)`, `V := CopyR(V)`), a value `Implicit` converts (`NotItself` takes the parameter's address, as a local's), and a static array's result (TO-DO-PAS "Native Pascal: A Value Parameter Assigned a Call, Given to the Call as dcc64 Gives It"; `tests\PascalExecution`' `ValueParameterGivenResults`, dcc64's output).
- **A captured variable.** A local, a value parameter or `Result` that only nested routines use stays the routine's own local, parameter or `ResultPlace`, the frame holding its address: assigned a call in its routine, it is given to the call itself (9.3); in a nested routine, reached through that address (`Deref`), the call gets a temporary and the `Assigner`, as dcc64 37.0 gives it. One an anonymous method captures is a field of its frame, a counted class, which the platform begins when it makes the frame and ends when the frame goes, as any class's field of a struct with value hooks (no form of its own); a call assigned to it gets a temporary and the `Assigner`, as dcc64's (TO-DO-PAS "Native Pascal: A Custom Managed Record Captured by an Anonymous Method or Used by a Nested Routine, as dcc64"; `tests\PascalExecution`' `CapturedManagedRecords`, dcc64's output). An inline variable of a program's block or of a unit's initialization section so too, its frame held by a global of its unit's, which the unit releases after its other globals, as dcc64 37.0 holds it (TO-DO-PAS "Native Pascal: An Inline Variable of a Program's Main Block Captured by an Anonymous Method"; `MainBlockCaptures`).

## 10. Not in v1

- conversions of strings to `object` and interfaces (section 3);
- string members other than `Length`, the indexer and `string.Empty`, interpolation, `+` with a non-string operand, and `switch` on strings;
- comparison other than ordinal equality, hashing, substrings, encodings and marshaling (Plan §4.4 asks for their contracts);
- boxes and delegates, which reuse the convention;
- cycle detection (Plan §4.8, risk 3).
