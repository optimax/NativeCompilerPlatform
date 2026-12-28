# Native C# Language Reference

**Status:** Current as of 2026-12-25 (`main` at `517d2fa3a`). Describes Native C# as implemented by `ncs` (Stage 0 and self-hosted native Stage 1/2).  
**Language baseline:** C# 14, as the pinned Roslyn 5.9.0 defines it.  
**Companion documents:** the [NCS User Manual](NCS-User-Manual.md) describes the compiler: setting it up, its command line, options, environment variables, the format of its diagnostics, and its outputs. [Getting Started with Native C#](Native-CSharp-Getting-Started.md) is a tutorial. This document names a compiler option only where a language rule depends on it.  
**Design authority:** the decision records in [`decisions`](decisions/README.md) (NC-001 to NC-010 and their amendments), the drafts in [`architecture`](architecture/), the user's recorded answers in `TO-DO.md` and `DONE.md`, and the frontend's `implementation.md` (`src\frontends\csharp\NativeCSharp.Frontend`). Several statements in those documents are older than the compiler; where they and the compiler disagree, this document describes the compiler. Where the compiler departs from a decision, section 19 says so.

---

## Contents

1. [Scope and conventions](#1-scope-and-conventions)
2. [Conformance model](#2-conformance-model)
3. [Object model and representation](#3-object-model-and-representation)
4. [Class objects and explicit destruction](#4-class-objects-and-explicit-destruction)
5. [Counted types](#5-counted-types)
6. [Exceptions](#6-exceptions)
7. [Static initialization](#7-static-initialization)
8. [Generics by specialization](#8-generics-by-specialization)
9. [Type identity and reflection](#9-type-identity-and-reflection)
10. [Weak references without a collector](#10-weak-references-without-a-collector)
11. [Boxing and interfaces](#11-boxing-and-interfaces)
12. [Threads, locks, tasks, async and await](#12-threads-locks-tasks-async-and-await)
13. [Pointers, unsafe code and native interop](#13-pointers-unsafe-code-and-native-interop)
14. [The .NET library surface](#14-the-net-library-surface)
15. [Refused constructs](#15-refused-constructs)
16. [Native C# extensions](#16-native-c-extensions)
17. [Platform guarantees](#17-platform-guarantees)
18. [Undefined behaviour](#18-undefined-behaviour)
19. [Known defects](#19-known-defects)
20. [Summary of differences](#20-summary-of-differences)
- [Appendix A. Sources](#appendix-a-sources)

---

## 1. Scope and conventions

### 1.1 Scope

1. Native C# (NCS) is C# compiled ahead of time to native executables and dynamic libraries for Windows (`win-x64`, `win-arm64` preview, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31) that need no .NET runtime, CLR, JIT, or garbage collector. Target selection uses `--platform <name>` (defaulting to the host platform).
2. This document specifies only where Native C# differs from C# as the C# language specification and .NET define it, and how programs are written differently because of it. It does not restate C#.
3. Roslyn parses and binds every program. Its errors are reported as they are, with their `CS` codes, and a program with one is not compiled. A construct that Native C# compiles behaves as on .NET unless a section here says otherwise.
4. The essential differences are three:
   - **class objects are freed explicitly** (section 4): there is no garbage collector;
   - **strings, arrays, boxes, delegates and closures are reference counted** (section 5);
   - **generics are specialized at compile time, and reflection is what the compiler can answer** (sections 8 and 9).

   Most other differences follow from these, or from the .NET library being the native core's re-implementation of it (section 14).

### 1.2 Terms

| Term | Meaning |
|---|---|
| **class object** | An instance of a class (a *native class*, NC-001). Freed explicitly. |
| **counted object** | A string, an array, a box, a delegate or a closure. Freed when its reference count reaches zero. |
| **the core** | The native core library, `runtime\NativeCore`: .NET's types re-implemented in Native C# under .NET's names, compiled with every program. |
| **the helper library** | `NativeCSharp.Helpers`, which supplies `Object.Free`, `o.Free()`, `Object.FreeAndNil`, `Object.AcquireException` and `NativeDiagnostics.LiveObjects()` to both builds (section 16). |
| **the CLR build** | The same source compiled by Microsoft's C# compiler and run on .NET, with the helper library referenced. |
| **refused** | The compiler reports `NC0001` at the construct and produces no executable. |
| **deviation** | A deliberate, recorded difference in behaviour from .NET. |
| **extension** | Something Native C# accepts or provides that .NET's C# rejects or lacks. |
| **undefined behaviour** | The platform guarantees nothing: the program may crash, corrupt memory, or appear to work (section 18). |
| **must** | An obligation on the program. Violating it is undefined behaviour unless the rule says otherwise. |

### 1.3 Status

1. The object ABI (layouts beyond the first word of an object, descriptor formats, calling conventions between compiled functions) is not frozen (NC-004, NC-007 Rev. 2). Nothing in this document makes a layout a contract except where it says so.
2. A program is one module, compiled with the core in a closed world, its native libraries joined (16.5), unless it is built against the core's DLL or a library's DLL (16.6), whose object ABI is the v1 draft's candidate (`Documents/architecture/object-abi-v1-draft.md`), not frozen.
3. Two questions on threads are open in `TO-DO.md` ("Async and Await", questions 1 and 2). Sections 12.4 and 12.6 describe the behaviour the compiler has until they are answered, and say so.

---

## 2. Conformance model

### 2.1 Compile, refuse, never approximate

1. For every construct of a program, the compiler either lowers it to native code whose behaviour is C#'s (or a deviation this document records), or refuses it with `NC0001` at its source span. It never compiles a construct partly, or as a guessed equivalent (the frontend's rule "Refuse, never approximate"; Plan invariant 10).
2. A refusal names what is missing:

   ```text
   program.cs(12,9): error NC0001: a call of 'System.GC.Collect', a method outside the program, is not supported by this version of the Native C# frontend: InvocationExpression
   ```

3. Section 19 lists the places where the compiler was observed to break rule 1.

### 2.2 Diagnostics a program meets because it is Native C#

| Code | When |
|---|---|
| `CS…` | C#'s own errors. Some arise only natively, because the core replaces .NET's types with its own: a member the core's type lacks (`CS0117`, `CS1061`), a .NET exception class the core does not define (`CS0155`), an assembly the default references leave out (`CS0234`). Section 14.2. |
| `NC0001` | A construct, type or library member outside what Native C# implements (section 15). |
| `NC0002` | The frontend failed on a member with an internal error: a compiler defect. The other members are still lowered, so one failure does not hide the rest. |
| `NC0004` | A warning: a `using` variable escapes its scope, which frees its resource (4.5, rule 7). |
| `NCP…` | The platform's later stages. A program meets `NCP2002` when a generic instantiation does not end (section 8.3). |

The format of diagnostics, and the compiler's warnings and exit codes, are the [User Manual](NCS-User-Manual.md)'s.

### 2.3 One source, two builds

A Native C# program is C# source that the CLR build can usually compile too, with the helper library referenced. Where it can, the two builds agree except for the deviations listed here; section 16.4 says how to write code that compiles in both.

---

## 3. Object model and representation

### 3.1 Kinds of values

| Kind | Examples | Representation | Lifetime |
|---|---|---|---|
| Value | primitives, enums, structs, tuples, `T?` of a value type, `decimal`, spans, anonymous types | inline | as C#; counted fields of a struct are retained on copy and released at the end of its lifetime (5.2) |
| Class object | `class C`, records, `new object()` | one pointer to the object | explicit: `Free`, `FreeAndNil`, `using` (section 4) |
| String | `string` | one pointer | counted, immutable |
| Array | `T[]`, `T[][]`, `T[,]`, `T[,,]` | one pointer (a rectangular array is a struct over one counted array, with its object, a box; 5.6) | counted |
| Box | a value converted to `object` or an interface | one pointer | counted |
| Delegate | `Func<int>`, a declared delegate type | one pointer | counted |
| Closure | the variables lambdas capture | one pointer (internal) | counted |
| `object` | `object` and `System.Array` slots | one pointer | directed by the referent's runtime type (5.2) |
| Interface | `IDisposable`, `IEnumerable<T>` | two words: the object and its interface table | see 5.2, rule 8 |
| Pointer | `T*`, `delegate* unmanaged<…>`, `nint` | an address | none |

1. Every heap object, class objects and counted objects alike, begins with a pointer to its type descriptor (NC-007 Rev. 2). A string, array or `object` reference points to the object's start, not to its payload.
2. A string's payload is UTF-16 followed by a NUL. An array's elements follow its header. These offsets are not frozen.
3. Interfaces are fat references: converting a reference to an interface makes the pair, and converting back gives the same object. No wrapper is made, so identity is kept (NC-004). An exception is a string as `IEnumerable<char>` (5.5).
4. **Deviation:** anonymous types are structs natively, not classes (the user's answer (b) in TO-DO "M6: Binder: Query Expressions"), so the anonymous objects that queries make need no freeing. Their `Equals`, `GetHashCode` and `ToString` are C#'s. They differ from .NET's only where a program compares them by reference or assigns one null: each conversion to `object` makes a box of its own, so `object o1 = anon, o2 = anon; ReferenceEquals(o1, o2)` is false natively and true on .NET.

### 3.2 The root class

1. Every class derives from the core's `System.Object`, whose virtual methods are `ToString`, `Equals(object)` and `GetHashCode`, with .NET's defaults: the runtime type's name, reference equality, and a hash of the object's identity.
2. Strings, arrays and boxes have the root class's table, so these three methods work on them through `object` and dispatch to their types' own behaviour.
3. `new object()` makes a class object of the root class, usable as a marker or a lock. It is a class object: the program frees it.
4. A class's base classes are the program's or the core's (section 14). Of the members a class inherits from .NET's own metadata, it may override only those three; overriding any other is refused. Deriving from a .NET class the core does not provide is refused (`a class deriving from 'System.MarshalByRefObject'`); for exception classes, see 6.1.
5. Calling `object`'s `ToString` directly on a struct that does not override it is refused (`a call of 'System.ValueType.ToString', a method outside the program`); its `Equals` and `GetHashCode` work, as on a box of the value (TO-DO "M6: Binder: Objects II"). Through a box all three work, with .NET's `ValueType` behaviour: `((object)p).ToString()` is the struct's type name, and `Equals` compares the fields.

### 3.3 Layout

1. A class's instance fields follow its base class's, each class's own in declaration order.
2. Structs are laid out inline, with natural alignment. `bool` is one byte, `char` two, `decimal` sixteen.
3. `[StructLayout(LayoutKind.Explicit)]` is accepted only for a union: two or more instance fields, all at offset 0, all primitives of one size of 32 or 64 bits. Reading one field reinterprets the bits of another. Every other explicit layout is refused.

   ```csharp
   [StructLayout(LayoutKind.Explicit)]
   struct Bits { [FieldOffset(0)] public float F; [FieldOffset(0)] public int I; }   // accepted
   // b.F = 1.0f; then b.I is 1065353216
   ```

4. A `StructLayout` whose `Pack` is below the struct's natural alignment, or whose `Size` is above its natural size, is refused (`NC0001`): natively the struct keeps its natural layout, which would change its size and offsets. One that changes nothing is accepted.

---

## 4. Class objects and explicit destruction

NC-001, NC-002 (amended 2026-10-30), NC-003, NC-003.1.

### 4.1 Allocation and references

1. `new C(…)` allocates a class object on the process heap. So do `with` on a record class (a new record), `new object()`, and a call of an iterator method (its iterator object). Nothing frees such an object but the program, except in the cases rule 3 names. A task is counted instead (12.6), and so are the core's LINQ results (4.6).
2. References to class objects are **non-owning**: class-typed variables, fields, array elements and parameters, values of a type parameter whose argument is a class, and `object` and interface slots holding a class object. Copying one copies the pointer; the end of its lifetime does nothing.
3. Nothing is freed automatically, except a `using` resource (4.5) and the partial object of a failed constructor (4.4).
4. A class object that is never freed lives until the process ends. Its destructor never runs, and the counted objects its fields hold stay alive too:

   ```csharp
   class Leaky { public string S = "x" + 42; ~Leaky() { Console.WriteLine("never printed"); } }

   var l = new Leaky();
   l = null;
   Console.WriteLine(NativeDiagnostics.LiveObjects());   // 1: the string in the lost object
   ```

5. C# written for a garbage collector therefore leaks every object it allocates outside `using` (Plan §4.8, risk 6). Porting such code means deciding, for each class object, who frees it (4.6).

### 4.2 `Free` and `FreeAndNil`

The helper library declares them in namespace `System` as C# 14 extension members of `object`, so a file that imports `System` writes:

```csharp
Object.Free(o);            // static form
o.Free();                  // instance form; null-safe
Object.FreeAndNil(ref o);  // clears o, then frees what it held
```

Their declarations: `static void Free(object? instance)`, `void Free()` on an `object?` receiver, and `static void FreeAndNil<T>(ref T? instance) where T : class`.

1. `Free` runs the destructor chain of the object's **runtime** class (4.3), releases the counted objects its fields hold, and frees its memory.
2. Freeing a null reference does nothing: `n.Free()` with `n == null` is allowed.
3. The operand's static type must be a class type, a native interface type, `object` or a type parameter. `Free` of an expression typed `string` or an array type is refused (`Free of something other than a native class object`); `Free(null)` does nothing, as item 2 says (TO-DO "Native C#: What the Manuals Found"). Through `object` or a type parameter, `Free` looks at the object where it runs (TO-DO "Native C#: Object.Free of a Pascal Object Held as object or a Type Parameter"): a class object is freed as through its class, a Pascal object by Pascal's `Free` (16.7, item 5), and a string, an array, a box or a delegate is left to its reference count. A type parameter's value of a class or an interface type is freed as through that type. `Free` of an `object` variable (a local, one a lambda captures among them, a parameter the method assigns, a static field, or a field or an array's element reached through locals, parameters, constants, operators and other such fields and elements, without a call) takes its value and leaves the variable null, so that no later release of it reads the object freed, `Item = null` after `Object.Free(Item)` included (item 7, 5.4); an `object` parameter the method does not assign is its caller's slot, and another expression's value is the program's to let go of first, as 5.4 says. On .NET (Stage 0), a string, a delegate or a box through `object` or a type parameter is refused with `InvalidOperationException` (16.1).
4. Through an interface that arrays implement (`IEnumerable<T>` and the collection interfaces, 11.1), `Free` frees a class object and leaves an array to its reference count. On .NET (Stage 0), `Free` likewise leaves alone an array reached through an interface or `object`, and refuses only a statically typed one, so a program frees a sequence that may be an array the same way in both builds (4.6).
5. `FreeAndNil(ref v)` copies `v`, sets `v` to null, then frees the copy, so a destructor never reaches the object through `v`. Other references to the object are not cleared. It works on interface-typed variables (both words are cleared). It is not atomic: threads sharing the variable need their own lock.
6. C# itself rejects as `FreeAndNil`'s argument a property (CS0206), a read-only field (CS0199, CS0192), a `using` variable (CS1657) and a value type (CS0452).
7. After `Free`, every other reference to the object dangles. Using it, freeing it again, or letting an `object` slot that holds it be released is undefined behaviour (section 18). Building with `--trace` (User Manual) reports each where it happens, a second free and a field access, for example:

   ```text
   Free of an object freed already in Program.Main()
   Field access on an object freed already in Program.Main()
   ```

```csharp
// .NET C#                                   // Native C#
var p = new Person("Ann");                   var p = new Person("Ann");
Use(p);                                      Use(p);
// the collector reclaims p later           p.Free();   // ~Person runs now
```

### 4.3 Destructors

1. `~C()` declares a native destructor, run when the object is freed: by `Free`, `FreeAndNil`, the end of a `using`, or a failed construction or initializer (4.4). It is not a finalizer, and nothing else runs it: not a collector, not the end of the process.
2. Every class has a destructor chain, whether or not it declares `~C()`. Freeing an object runs its runtime class's destructor, then its base class's, up to the root, and only then releases the counted fields of every class of the object, the runtime class's first (NC-003; as the CLR keeps an object's fields until its finalizers have run). So a destructor may read every field of the object, a derived class's too, which a base's destructor reaches through a virtual method:

   ```csharp
   class Base    { public string Tag = "base-" + 1;   ~Base()    { Console.WriteLine("~Base " + Tag); } }
   class Derived : Base { public string[] Items = { "a", "b" }; ~Derived() { Console.WriteLine("~Derived " + Items.Length); } }

   Base b = new Derived();
   b.Free();   // ~Derived 2
               // ~Base base-1
   ```

3. An exception that escapes a destructor ends the process at once (NC-003): no handler runs, nothing is written, and the exit code is `0x80131623`. A `catch` around the `Free` does not see it.
4. In the CLR build the same `~C()` is a finalizer, run later on the finalizer thread or not at all. Code for both builds must not rely on when a destructor runs there.
5. `GC.SuppressFinalize`, `GC.ReRegisterForFinalize` and `GC.KeepAlive` do nothing natively (the first two throw `ArgumentNullException` for null), so the usual `Dispose` pattern compiles. Other members of `GC`, such as `GC.Collect`, are refused.

### 4.4 Construction

1. Constructors run in C#'s order (field initializers, the base constructor, the body), and a virtual call made during construction reaches the most derived override, as in C#.
2. When a constructor invoked by `new` throws, the partially constructed object is freed before the exception continues: its destructor chain runs on it (fields the constructor did not reach are zero or null), its counted fields are released, and its memory is freed (NC-003; TO-DO "M7: Failed Construction"). A constructor reached through `this(…)` or `base(…)` leaves this to the `new` around it, so the object is freed once.

   ```csharp
   class Part
   {
       public int[] Data;
       public Part(bool fail) { Data = new int[4]; if (fail) throw new InvalidOperationException("ctor failed"); }
       ~Part() { Console.WriteLine("~Part, Data " + Data.Length); }
   }

   try { new Part(true); }
   catch (InvalidOperationException e) { Console.WriteLine("caught " + e.Message); }
   // ~Part, Data 4
   // caught ctor failed
   ```

3. So is an object an initializer was building when it throws (TO-DO "Native C#: An Initializer That Throws Frees What It Made"): when a member's value or setter of an object initializer, an element or an `Add` of a collection initializer or of a collection expression (a spread's too), or a member of a record class's `with` throws, the new object, which the program never received, is freed before the exception continues, wherever it is caught: its destructor chain runs and its counted fields are released, the values stored so far among them. A setter that stored `this` elsewhere leaves a dangling reference there, as a constructor that does. A class object the initializer completed and stored into the one being built (`new Outer { Inner = new Part(false), Tag = Fails() }`) is not freed with it, as no freed object's class-typed fields are: it is lost unless the class's destructor frees it. In a `when` filter an initializer that throws leaves its object alive.

### 4.5 `using` frees

NC-002 amendment, Plan §4.7.

1. For a class-object resource, `using` disposes the resource (where its type implements `IDisposable`) and then frees it, on every exit from the scope, normal or exceptional, including when the body or `Dispose` throws. The compiler lowers each resource as:

   ```text
   r = <resource>;
   try { try { <body> } finally { if (r != null) r.Dispose(); } }   // Dispose only where the type implements IDisposable
   finally { Free(r); }
   ```

2. Several resources are disposed and freed in reverse order:

   ```csharp
   using (var a = new Res("a"))
   using (var b = new Res("b"))
   {
       Console.WriteLine("body");
   }
   // body, Dispose b, ~Res b, Dispose a, ~Res a
   ```

3. **Extension:** a class need not implement `IDisposable` to be a `using` resource; it is then only freed. The statement form `using (var x = new C())`, the declaration form `using var x = new C();` and the expression form `using (new C())` accept such a class.
4. A struct resource is disposed on its variable (no copy, no box) and not freed, as in C#.
5. A resource typed as an interface is disposed through the interface and freed when it holds a class object. A resource of a type parameter (`where T : IDisposable`) is disposed through its constraint and freed as `Free` frees a type parameter's value (4.2, item 3): a class object freed, a Pascal object by Pascal's `Free`, a struct's value only disposed.
6. A counted resource (a box, a string, an array) is disposed and then released as any counted value.
7. Writing `using` asserts that the scope owns the resource: it is freed even while other references to it exist, and they dangle afterwards. Returning a `using` variable returns a freed object. The compiler warns where a `using` variable whose resource is freed escapes its scope (`NC0004`, NC-002 amendment), at each use by which it escapes:

   ```csharp
   static Res Escape()
   {
       using var r = new Res("escaping");
       return r;          // warning NC0004: the using variable 'r' escapes its scope: it is returned, and the scope's end frees it
   }                      // Dispose escaping, ~Res escaping: the caller receives a dangling reference
   ```

   - **The escapes:** returned, also through a `ref` or `out` parameter; stored in a field, a static field or property, a property, an array element or an indexer, or a variable declared outside the scope; added to a collection (`Add`, `Insert`, `Push`, `Enqueue`, `TryAdd`, `AddFirst`, `AddLast`, `AddBefore`, `AddAfter`); copied to a local of the scope that escapes so; captured by a lambda or a local function that is itself returned, stored so or subscribed to an event.
   - **What it follows:** the variable's own uses, through parentheses, casts, `as`, `!`, `??`, `?:` and switch arms, and those of the locals of the scope it is copied to. A store through a local of the scope (`holder.Kept = r` where `holder` is the scope's) is the scope's own business. The analysis cannot follow every alias, so it is silent where it cannot tell: a call that keeps its argument, an object made in the scope that holds it (an object or collection initializer), a lambda passed to a call (a deferred query's, a task's), a tuple.
   - It is a warning: the build goes on. `--nowarn NC0004` silences it. A struct resource (only disposed) and a task (left to its count) are not freed, and draw none.
   - A lambda or a local function may capture a `using` variable, as in C#: the variable is its closure's, where the resource is acquired, disposed and freed, so a capture that escapes refers to a freed object after the scope's end, which this warning reports.

### 4.6 Who frees what

Native C# has no ownership annotations: the program decides which reference owns each class object, and the owner frees it. These conventions hold for the compiler's own code and for the core:

1. **A new object belongs to its creator,** and to whoever the creator hands it to by the program's own convention. A method that returns a class object it made gives it to its caller.
2. **Core methods that return new class objects** give them to the caller, who frees them: `ToList`, `ToHashSet`, `ToDictionary`, `ToLookup` (whose groups are counted and live on where the program keeps one), the immutable collections' versions (`ImmutableStack<T>`, `ImmutableList<T>`, `ImmutableDictionary<TKey, TValue>`, `ImmutableHashSet<T>`; `ImmutableArray<T>` is a struct; a version a change gives back unchanged, `Empty`, and the other list that `ImmutableList`'s `AddRange` to an empty list, `CreateRange` and `ToImmutableList` give back, as .NET's, are not new), the adapters a variance conversion makes (11.1), and tasks (12.6). LINQ's lazy operators (`Where`, `Select`, `OrderBy`, `ThenBy`, `GroupBy`, `Join`, `GroupJoin`, `Distinct`, `Concat`, `Zip`, `Chunk`, `Cast<T>`, `Range`, …: all that `Enumerable` makes lazily) return counted objects, not class objects (TO-DO "Native C#: An Array's Enumerator and LINQ's Cast Freed", TO-DO "Native C#: LINQ's Other Stages Freed"): each stage holds the stages before it and is freed with its last reference, as a struct's box is, so a chain, a query (whose `from T x`, `where`, `orderby`, `join` and `group` the program cannot free) and a stage stored or passed on leave nothing once nothing refers to them; the groups `GroupBy` and `GroupJoin` hand out are counted too, and live on where the program keeps one. A program need not free a lazy result, and freeing one does nothing, as freeing an array through an interface does; code that frees each lazy result unless it is its source, `if (!ReferenceEquals(result, source)) result.Free();`, as the earlier convention asked, still holds in both builds. Where .NET's LINQ returns an empty array, `[]` (`Take(0)`, `TakeLast(0)`, `Take` of an empty range, an operator over an empty array, `Range` and `Repeat` of nothing), the core returns a counted iterator (4.2). And .NET's LINQ gives back its source itself from `Cast<T>` of a source that is an `IEnumerable<T>` already (by variance too: a `List<string>` for `Cast<object>`), `OfType<T>` of one when `T` is a value type, `AsEnumerable`, `Skip` and `SkipLast` of 0 or less on a LINQ result, and `Concat` with an empty array (`Enumerable.Empty`'s and `Take(0)`'s among them), which gives the other sequence; the core's make a new object there, but for `AsEnumerable`, which returns its source (TO-DO "Native C#: LINQ's Results That Are Their Sources"), `Cast<T>` and `OfType<T>`, which return a source that a native type test finds an `IEnumerable<T>` already, as .NET's (TO-DO "Native C#: LINQ's Last Differences From .NET's Iterators"; .NET's variance beyond what the frontend's type tests see, a `string[]` for `Cast<object>`, gives a new object), and for a lazy result of the core's, which `Skip` and `SkipLast` of 0 or less give back, as .NET's give back theirs (TO-DO "Native C#: LINQ's Selectors Called Where .NET Calls Them"): `ReferenceEquals` tells the others apart. So `list.Cast<int>()` of a `List<int>` is the list itself, a class object, which a program that frees each lazy result unless it is its source leaves alone, and which a `Free` of the result would free.
3. **Enumerators:** `GetEnumerator()` called through `IEnumerable<T>` gives a new enumerator, which its caller frees. `foreach` over an `IEnumerable<T>` frees the enumerator it gets after disposing it. An implementation of `IEnumerable<T>.GetEnumerator()` must therefore return a new object on each call; where it returns an enumerator it keeps (a field's, a static field's, `this`), the compiler wraps it in a new `NativeCore.SharedEnumerator` so that `foreach` frees only the wrapper. The enumerators of arrays of any rank (through `IEnumerable<T>`, `IEnumerable` and `System.Array`'s `GetEnumerator()`), of strings, of LINQ's lazy results and of `ToLookup`'s lookups, and those `List<T>`, `Stack<T>`, `Queue<T>` and `HashSet<T>` give through their interfaces are counted, freed with their last reference: a program that calls `GetEnumerator()` on them need not free what it gets, and freeing it does nothing (TO-DO "Native C#: An Array's Enumerator and LINQ's Cast Freed", TO-DO "Native C#: LINQ's Other Stages Freed"). A lazy result's enumerator frees what it made for itself (`Distinct`'s set, `TakeLast`'s queue, a join's lookup) when it ends or is disposed, and disposes the enumerator of its source then: one walked by hand and dropped before its end without `Dispose` keeps them, as .NET's never disposes its source; dispose what you walk by hand, as `foreach` does.
4. **Iterators:** an iterator method returns a new object, which belongs to its caller. One returning the non-generic `IEnumerable` or `IEnumerator` is an iterator of `object`, as C#'s compiler makes it, its object an `IEnumerable<object>` and `IEnumerator<object>` too (TO-DO "Native C#: Non-Generic Iterators"). Its `GetEnumerator()` returns a new object each time, where C# hands out the iterator itself first (a deviation: `ReferenceEquals(seq, seq.GetEnumerator())` is false natively). `foreach` over a direct call of a nonvirtual iterator method of the program frees both the iterator and its enumerator.
5. **Objects the core keeps,** which the program must not free: `Encoding.UTF8` and the other encodings' instances, `EqualityComparer<T>.Default`, `Comparer<T>.Default`, the cultures `CultureInfo`'s properties (`InvariantCulture`, `CurrentCulture`, `CurrentUICulture`, `InstalledUICulture`, `Parent`), `GetCultureInfo` and `GetCultures` give, with their number formats, date and time formats, text infos, compare infos and calendars (`new CultureInfo(name)`, `CreateSpecificCulture`, `Clone`, `OptionalCalendars`, `StringComparer.Create` and `CompareInfo.GetStringComparer` make new objects, which belong to the caller), and a dictionary's `Keys` and `Values` (freed with the dictionary). Tasks are counted (12.6): freeing one does nothing.
6. **Collections own their storage, not their elements.** A core collection frees its internal objects in its destructor; class objects stored in it are not freed with it.
7. **Exceptions** follow their own rule (6.2). **Threads** are freed only after they end (12.1).

---

## 5. Counted types

NC-004, NC-007 Rev. 2; `Documents\architecture\strings-and-lifetime-v1-draft.md`.

### 5.1 Which values are counted

Strings, arrays, boxes, delegates and closures are counted objects. `object` slots, and the interfaces that arrays, strings or boxes can implement, are counted dynamically (5.2). Class objects are never counted.

### 5.2 Counting rules

1. Storing a counted reference into a variable, field or array element retains it; the end of that slot's lifetime, or overwriting it, releases the old value. Arguments are borrowed: the caller keeps them alive for the call, and a function result is handed to the caller already retained. When the count reaches zero, the object releases what it holds (an array its counted elements, a box its value's counted fields) and is freed. The program writes none of this: the compiler inserts every retain and release.
2. Reference counts are atomic. A counted object may be shared by threads, each holding its own reference (12.4 for shared fields).
3. String literals are immortal: never counted, never freed.
4. A class object's counted fields are released when the object is freed (4.3, rule 2). Static fields are never released: what they hold lives until the process ends.
5. An array releases its counted elements when it is freed. An array of class references does not own the class objects.
6. A struct with counted fields, directly or through nested structs, is copied field by field, each counted field retained, and released field by field at the end of its lifetime.
7. An `object` slot (a variable, field or element of type `object`) retains and releases what it holds according to its runtime type: a counted object is counted; a class object is not, and is not kept alive. To decide, the release reads the referent's header (5.4).
8. An interface reference is counted only where the interface can hold a counted object: an interface that arrays implement (`IEnumerable<T>` and the collection interfaces), the comparison interfaces, the non-generic collection interfaces, and those of the program's interfaces that one of its structs implements (its boxes). References of the program's other interfaces are not counted. Whether a referent is counted is told by its interface table, never by reading the object, so an interface slot holding a freed class object is safe until it is used.
9. `NativeDiagnostics.LiveObjects()` returns the number of counted objects alive, literals excepted. It is the leak check of the platform's tests. Class objects are not in it; a lost class object shows only through the counted objects it holds. A thread of the pool releases the work it ran (a task's delegate, a `Parallel.For` iteration's, and what they hold) just after the work completes, so a count taken as soon as a wait for that work returns may still include them for a moment; a leak check after such work waits until the count comes back down (NativeExecution `tasks-and-locks`; TO-DO "Native C#: The Objects Alive After tasks-and-locks"). In the CLR build it returns 0.

### 5.3 Cycles

Counted objects that refer to each other are never freed: there is no cycle collector (Plan §3.2, "RC cycles").

```csharp
static void MakeCycle()
{
    object[] a = new object[1], b = new object[1];
    a[0] = b;
    b[0] = a;
}
MakeCycle();
Console.WriteLine(NativeDiagnostics.LiveObjects());   // 2
```

A program breaks a cycle before letting go of it, by setting one of its references to null.

A closure is made once for each entry of the scope whose variables are captured, as C#'s compiler makes it, so a delegate variable that another lambda captures lives in its scope's closure; where the delegate's own lambda captures variables of that scope, the delegate's target is that same closure, a cycle that keeps the closure, the delegate and all they hold:

```csharp
static void Schedule(Task before, int x)
{
    Action run = () => Console.WriteLine(x);    // run's target: the closure holding x, and run
    before.ContinueWith(t => Task.Run(run));    // captures run: run joins that closure
}
```

Make the capturing lambda in a method of its own (`static Action<Task> Later(Action run) => t => Task.Run(run);`), whose closure is its own, or set the variable to null once it has run (TO-DO "Native C#: The Leaked Tasks of Synchronous Handles' Async Paths", where the core's `BufferedStream` kept every async operation alive so).

### 5.4 Class objects inside counted objects

1. An `object[]`, a closure or a delegate that holds a class object does not keep it alive (Plan §4.2, §4.8 risk 2).
2. **A program must not free a class object while an `object` slot that will later be released still refers to it.** The release reads the object's header to tell a class object from a counted one; reading a freed object's header is undefined behaviour, and can corrupt the heap once the memory is reused. Clear the slot first, or free the object after the slot's lifetime ends. Interface slots (5.2, rule 8) and delegates (5.7) are not affected, and neither is the `object` variable, field or element `Free` frees an object through, which `Free` leaves null (4.2, item 3).

### 5.5 Strings

1. Strings are immutable UTF-16, null is distinct from empty, and the operators and members the core implements behave as .NET's, with the differences below.
2. `string.GetHashCode()` mixes the string's chars four at a time into a 64-bit value (a multiply by 2^64 over the golden ratio and a rotation for each four, the seed FNV-1a's 64-bit offset basis and the length): the same value in every run (`"abc".GetHashCode()` is `1410915413`), where .NET's is randomized per process.
3. A string implements natively those of .NET's interfaces of string that the core defines and implements: `IEnumerable<char>`, `IEnumerable`, `IComparable<string>`, `IEquatable<string>` and `IComparable` (TO-DO "Native C#: Interfaces of Strings and Enum Boxes"). Converting a string to one gives the string itself, with the strings' table for it, so `(IEnumerable<char>)"abc" is string` is true, as on .NET; a type test of a string's object against one is true, and a `where T : IComparable<T>` constraint holds for `string`. Converting a string to another interface is refused (`a string converted to another type`).
4. A string is an `ICloneable` too, whose `Clone` is the string itself (TO-DO "Native C#: Arrays' Last Gaps"). `string`'s other .NET interfaces (`IConvertible`, `IParsable<string>`, `ISpanParsable<string>`) are not native: a program cannot name them as native interfaces, so no test of one is lowered.
5. Searches by culture (`StartsWith(string)`, `EndsWith(string)`, `IndexOf(string)`, `LastIndexOf(string)`, their forms with a culture's `StringComparison` or a `CultureInfo`, `IndexOf(char, StringComparison)`, `Contains`, `Replace` and `Equals` with a culture's `StringComparison`, and the spans' `IndexOf`, `LastIndexOf`, `StartsWith`, `EndsWith`, `Contains` and `Equals` with one) are the culture's `CompareInfo` searches and comparisons, as .NET's (14.3): `"a\u00ADb".IndexOf("ab")` is 0 and `"Strasse".Equals("Straße", StringComparison.InvariantCulture)` false, as on the CLR, and `GetHashCode(StringComparison)` by culture is the collation's, so that what `Equals` finds equal hashes alike (TO-DO "Native C#: CompareInfo's Searches and Sort Keys"). `LastIndexOf(string, int, int, StringComparison)` goes through `CompareInfo.LastIndexOf` for the ordinal comparisons too, with its checks, as .NET's. Ordering by culture (`CompareTo`, `string.Compare`, `CompareInfo.Compare`) uses ICU's collation of the culture's locale from Windows' `icu.dll`, which .NET uses on Windows too (the root collation for the invariant culture; the current culture's where no culture is given, 14.3), and so do `StringComparer.InvariantCulture`, `CurrentCulture`, their `IgnoreCase` forms, `FromComparison`, `Create` and `CompareInfo.GetStringComparer`, which `StringComparer.IsWellKnownCultureAwareComparer` recognizes with their compare info and options: they compare and equate as .NET's, and hash a string by its ICU sort key, so that strings the collation finds equal hash alike, the hash FNV-1a's as in item 2 (TO-DO "Native C#: StringComparer's Culture Comparers"). Normalization is Windows' own (TO-DO "M6: Binder: String Members").
6. `fixed (char* p = s)` gives the address of the first char, null for a null string, and for an empty string the address of a zero char.

### 5.6 Arrays

1. Arrays are counted; assignment shares the elements, as in C#.
2. Arrays of references are covariant, with the CLR's store checks: storing an object of the wrong type into a covariant array throws `ArrayTypeMismatchException`. Converting an array to an array of an interface type (`Sq[]` to `IShape[]`) is refused, since an interface element is two words natively, and so is any conversion that would make one array natively another array of its elements, where the CLR shares the array (TO-DO "Native C#: An Array Whose Elements Change Their Representation Converted as the Same Array"): an array of interfaces to an `object[]` (`IShape[]` to `object[]`) or back, the same one level down or more (`IShape[][]` to `object[][]`; an `IShape[][]` to an `object[]` is the same array, its elements arrays), and an array of rectangular arrays, natively the core's structs, to an `object[]` or to an interface of `object`. They are refused (NC0001, "an array converted to '…'") wherever the conversion is made: implicitly, by a cast up or down, by a method group's or a delegate's variance (5.7, item 7), as an extension method's receiver, in a tuple, by a deconstruction, by `foreach` and around a user-defined conversion. Type tests answer as the CLR's (TO-DO "Native C#: Variance in Type Tests"): a `Sq[]` is an `IShape[]` and an `IShape[]` an `object[]` for `is`, but a cast, `as`, a pattern's variable or a generic `(T[])o` that would make one of them the other throws `NotSupportedException` with the reason where it runs (11.1); the core's own fast paths for arrays (`source is TSource[] array` in LINQ) take an array only as it is natively and fall back on their other paths. Arrays of arrays are seen through at any depth, as the CLR's are: a `Sq[][]` is an `IShape[][]`, an `object[][]` and an `IEnumerable<IShape>[]`, an `IShape[][]` an `object[][]`, a `string[][]` an `IEquatable<string>[][]`; a conversion that would make one of them the other where they are not so natively (`(IShape[][])o` of a `Sq[][]`, `(object[][])o` of an `IShape[][]`) throws `NotSupportedException` with the reason, as for one level.
3. One-dimensional, jagged and rectangular arrays of any rank C# allows are supported. A rectangular array is a struct of the core over one counted array, its elements in .NET's order (the last index varying fastest), with its lengths: element access, `Length`, `Rank`, `GetLength`, `GetLowerBound`, `GetUpperBound`, initializers and `foreach` are .NET's, and every index of an access is evaluated before any is checked. Copies share the elements, as array references do. As `object`, `System.Array` and the non-generic `IEnumerable`, `ICollection` and `IList`, it is one object, the box of its elements and lengths that it makes with them (TO-DO "Native C#: Rectangular Arrays as Objects"), however often it is converted: its type is named by its element type and rank (`GetType().Name` is `Int32[,,]`, `ToString()` `System.Int32[,,]`, and `typeof(int[,,])` is the same type object), its `Equals` and `GetHashCode` are its identity's, and casts, `as`, `is` and patterns give the array back where the rank matches and its elements' array is of the element type, as .NET's (`(int[,])(object)new uint[2, 2]` passes; another object is `InvalidCastException` with .NET's message). Its `IList` and `ICollection`, and `System.Array`'s members of it, are .NET's for an array of more than one dimension, with .NET's checks and messages in its order: `GetValue` and `SetValue` by indices, the lengths and bounds, `Clone` (a new array of its type and lengths), `Copy` and `ConstrainedCopy` between arrays of one rank, `Clear` of its elements as of one array's, and the refusals of what needs one dimension (`IndexOf`, `LastIndexOf`, `Reverse`, `Sort`, `BinarySearch`, the indexer, `CopyTo` from it: `RankException` or `ArgumentException`). `Array.CreateInstance` and `CreateInstanceFromArrayType` of more than one length make one (item 6). As a value of a type parameter (`T` of `int[,]`; TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters") it is the same object as outside: generic code's `object o = t` is that object, not a box, and `GetType()`, `ToString()`, `Equals`, `GetHashCode`, `typeof(T)` (`System.Int32[,]`), `(T)o` (`InvalidCastException` with .NET's message for another array type), `o is T`, `o as T`, `is T t`, `==` and `null` under `class`, and the members of interface constraints it meets (`ICollection`, `IList`, `IEnumerable`) are .NET's, in generic classes, methods, collections and comparers alike. As `ICloneable` it is its object too, whose `Clone` is a new array of its type and lengths, its `ICollection.SyncRoot` is itself, and it casts, tests and converts by `as` to a rectangular array of the rank of a type derived from its element type, as .NET's (`(Dog[,])animals`, `InvalidCastException` with .NET's message for an array of another type; TO-DO "Native C#: Arrays' Last Gaps"). A rectangular array converted to `IStructuralEquatable` or `IStructuralComparable`, which are not native (for arrays of one dimension neither), or to a rectangular array of interfaces, whose elements are pairs natively (item 2), is refused.
4. Arrays implement `IEnumerable<T>`, `IReadOnlyCollection<T>`, `IReadOnlyList<T>`, `ICollection<T>` and `IList<T>` (fixed in size, as .NET's), and the non-generic `IEnumerable`, `ICollection` and `IList`; an array of an enum gives its elements as the enum. `System.Array` is a view of any array, a rectangular array's object among them: `is Array`, `as Array`, `(Array)` and the patterns of `Array` of an object, an interface reference or a type parameter's value are .NET's (TO-DO "Native C#: Arrays' Last Gaps"). Arrays implement `ICloneable`, whose `Clone` is `Array.Clone`'s. A jagged array of rectangular arrays, and a rectangular array of arrays, are named as .NET names them (`System.Int32[,][]` for an `int[][,]`). As on .NET, the arrays of the integers of one size, signed or not, and of the enums over them pass each other's type tests and casts (`(object)colors is int[]` and `uint[]`, where `Color` is an `int` enum).
5. Slicing an array with a range (`a[1..3]`, `a[^2..]`) makes a new array of the range's elements, as .NET's `RuntimeHelpers.GetSubArray` does (TO-DO "Native C#: Slicing Arrays"): the type's empty array where the range has none, `ArgumentNullException` for a null array and `ArgumentOutOfRangeException` for a range outside it. `a[^1]` works too.
6. `System.Array`'s members that need an array's element type at run time are .NET's, by the element type each array's descriptor records (TO-DO "Native C#: Array's Forms of System.Array"; the object ABI's section 4, word 72), with .NET's checks and messages in its order: `Copy`, `ConstrainedCopy` and `CopyTo` between arrays held as `System.Array`, as .NET's `CanAssignArrayType` classifies their element types (the same type, the integers of one size and the enums over them, and a reference type to one it converts to, copied as they are; a value type to a reference type it converts to, boxed; a reference type to a value type, unboxed, each element of exactly that type; a primitive type to one it widens to, widened; a reference type to one that converts to it, each element cast and checked; anything else `ArrayTypeMismatchException`, even of no elements), element by element, so that those before one refused stay copied, and `ConstrainedCopy` only what is copied as it is; `Clone` of an array held as `System.Array`, of its own type; `CreateInstance` and `CreateInstanceFromArrayType` of a `Type`, where `typeof(X)` written in the call makes `X`'s arrays, and another `Type` an array of an element type whose arrays the program makes, else `NotSupportedException` with the reason (and for lower bounds other than 0); `Sort` and `BinarySearch` with the non-generic `IComparer`, and `Comparer.Default` and `Comparer.DefaultInvariant`, sorted by .NET's introspective sort, so that equal keys stay where .NET's leaves them. The forms that C# binds for a `T[]` of references (`Copy`, `ConstrainedCopy` and `CopyTo` of two of them, `Clone` of one) copy and clone by the arrays' element types at run time too, so that a covariant array (a `string[]` held as `object[]`) is cloned as a `string[]` and copied to and from as .NET copies it (TO-DO "Native C#: Arrays' Last Gaps"). **Refused:** `CreateInstance` and `CreateInstanceFromArrayType` of a `Type` known only at run time whose arrays the program makes nowhere, with `NotSupportedException` and the reason: natively an array type is its descriptor, its element type's record and its interfaces' tables, which the compiler makes for the array types the program uses and cannot make at run time.

### 5.7 Delegates, lambdas and closures

1. Delegates and closures are counted. A closure is made per entry of the scope that declares the captured variables, as C# makes one, so lambdas share captured variables as in C#.
2. A delegate does not keep a class-object target alive, and neither retains nor releases it; a closure does not keep a captured class object alive. Calling a delegate after its target was freed is undefined behaviour. A delegate of an instance method made on a null reference throws where it is made, as on .NET (TO-DO "Native C#: Method Groups by Variance and Delegates on a Null Receiver"): `ArgumentException` ("Delegate to an instance method cannot have null 'this'.") for a class's method that is neither virtual, abstract nor an override (one implementing an interface's method too), `NullReferenceException` for a virtual one, an override and an interface's method (item 8).
3. `==`, `!=`, `Equals` and `GetHashCode` of delegates are .NET's (TO-DO "Native C#: Delegates Equal by Method and Target"): two delegates are equal where they invoke the same methods on the same targets in the same order (`Func<int,int> a = Twice, b = Twice; a == b` is true), so a delegate finds an equal one as a `Dictionary`'s or a `HashSet`'s key, and equal delegates hash alike; methods of the same code stay unequal. A capturing lambda's target is the closure C# gives it, of the innermost scope whose variables it captures, so its delegates made in a loop whose body captures variables of its own are equal from one iteration to the next. **Deviations:** a delegate carries no type natively, so two delegates of different delegate types of one method and target are equal through `object` (`((object)func).Equals(myDelegate)`; false on .NET); `new D(d)` is `d` itself (item 5), so it is equal to `d` (false on .NET); an adapter delegate of a conversion by variance (item 7) is not equal to the delegate it adapts (true on .NET), and an adapter delegate of a method group converted by variance (item 7) is not equal to another delegate of the method (true on .NET); a lambda that a lambda inside it captures from, made in a loop's body whose own variables are captured, is the iteration's closure's, so its delegates of two iterations are unequal (equal on .NET). The hash's value differs from .NET's, as .NET does not specify it. Reference identity differs too: C# caches a delegate of a static method or of a lambda that captures nothing, so `(object)a == (object)b` of two such conversions is true on .NET and false natively, where each conversion makes a delegate.
4. `+`, `-`, `+=` and `-=` combine and remove delegates. `System.Delegate` and `System.MulticastDelegate` are an object that is a delegate, of any type (TO-DO "Native C#: FileSystemWatcher's Site and SynchronizingObject"): a delegate converts to them as to `object`, the same reference, and a cast of one of them to a delegate type, as of an `object`, checks only that it is a delegate, so a cast to another delegate type than its own is not caught and invoking the result is undefined behaviour; a cast of an `object` to them checks that it is a delegate (`InvalidCastException`); `==` between two `System.Delegate`s, and `Equals` and `GetHashCode` of either, compare and hash as item 3 says, while `==` between two `MulticastDelegate`s compares references, as C# binds it on .NET too. Their other members (`Delegate.Combine`, `Delegate.Remove`, `DynamicInvoke`, `Method`, `Target`, `GetInvocationList`), and a type test or `as` against them, are refused: a native delegate does not carry its type, which combining two of them and invoking one with an `object[]` need.
5. `new D(d)` where `d` already has `D`'s native type is `d` itself, not a new delegate.
6. **Deviation:** a struct's instance method used as a delegate is bound to a box of the receiver, and each call runs on a copy of the box's value, so a change the method makes is not kept for the next call:

   ```csharp
   struct Acc { public int Total; public int Add(int x) { Total += x; return Total; } }

   var acc = new Acc();
   Func<int, int> add = acc.Add;
   Console.WriteLine(add(2) + " " + add(3));   // native: 2 3      .NET: 2 5
   ```

   It is refused in a generic context, for methods with `ref` parameters, and converted to a delegate type by variance where a parameter or the result changes its representation (item 7: `Func<IShape> f = s.Make;` of a `Square Make()`).
7. A delegate converted by variance where the parameter or result representations differ natively (a class reference passed as an interface reference) becomes an adapter delegate, a new object, where .NET gives the same delegate. A method group converted to a delegate type by variance (`Func<object> f = shelf.Label;` of a `string Label()`) is a delegate of the method itself, as on .NET, where each parameter and the result keep their representation: a class's, a string's, an array's or a delegate's reference as `object`, or a class's as a base's (TO-DO "Native C#: Method Groups by Variance and Delegates on a Null Receiver"), or an array of such references as an array of what each is so (`Func<object[]> f = shelf.Names;` of a `string[] Names()`, a `string[]` given for an `object[]` parameter; TO-DO "Native C#: An Array by Variance as the Same Reference in a Method Group"), the array itself, whose covariant stores are checked (5.6). **Deviation:** otherwise (a class's result as an interface's, an interface's as `object`, a class given for an interface parameter, a rectangular array as a rectangular array of a base element type or as `object`, an array as an interface of a base of its element type), the delegate is an adapter's, which converts each value as it passes, so it is not equal to another delegate of the method (equal on .NET); a delegate converted by variance likewise (`Func<string[,]>` as `Func<object[,]>`). Refused: a method group or a delegate converted by variance where an array would natively become another array of its elements (`Func<IShape[]> f = shelf.Squares;` of a `Square[] Squares()`, an `IShape[]` given for an `object[]` parameter, `Func<Square[]>` as `Func<IShape[]>`; 5.6, item 2).
8. A method group of an interface's instance method (`ITwo t; Func<int> f = t.One;`) is a delegate of the implementation of the class of the object the reference refers to, bound to that object, as on .NET (TO-DO "Native C#: A Delegate of an Interface Method"): equal to another delegate of the interface's method on the object and to a delegate of the class's method on it (an override in the object's class wins), whether through an interface reference, a type parameter's value or `this` in a default member, for explicit implementations, default members, generic methods of interfaces and interfaces of generic types alike. A struct converted to the interface, a type parameter's value of a struct too, is a box, which the delegate's calls change, as on .NET, not the variable; each conversion makes a box of its own. A null reference throws `NullReferenceException` where the delegate is made, as .NET's does. Converted to a delegate type by variance (`Func<object> f = i.GetName;` of a `string GetName()`; TO-DO "Native C#: Method Groups by Variance and Delegates on a Null Receiver"), where each parameter and the result keep their representation (item 7), it is the same delegate of the class's method, equal to another of the interface's method on the object by the same variance and to one of the class's method by it, as on .NET (and natively to the delegate of the interface's method without variance too, item 3). **Deviations:** converted by variance where a parameter or the result does not keep its representation (`Func<IItem> f = shelf.Top;` of an `Item Top()`, `Func<object> f = shelf.Any;` of an `IItem Any()`, `Action<Item> f = shelf.Put;` of a `void Put(IItem item)`), it is a delegate of an adapter bound to the object, which converts the object to the interface and the values as they pass at each call (item 7), not equal to another delegate of the method (equal on .NET); a null reference still throws `NullReferenceException` where it is made. A delegate made through an interface converted by variance whose values change representation (11.1, item 3) is equal to another such delegate on the object but not to a delegate of the class's method on it (equal on .NET). In a program built against the core's DLL (`--shared-core`) or a library's, a delegate of an interface's method on an object of a class of that DLL is equal to a delegate of the class's method, whether its implementation is virtual (TO-DO "Native C#: An Interface Method's Delegate Equal Across Images") or not (`IList<int>.IndexOf` of a `List<int>`, `IDisposable.Dispose` of a `MemoryStream`; TO-DO "Native C#: A Function of Another Image Has One Address in the Process"): a method of a DLL has one address in the process, the same in the program's delegates and function pointers (`&M` of an `[UnmanagedCallersOnly]` method) as in the DLL's, so delegates of it made in the program and in the DLL are equal too, as on .NET. Refused: a COM interface's methods (13.5). Method groups of .NET's methods are refused but for static ones the core implements.
9. Field-like events, instance and static, support `+=`, `-=`, invocation and assignment. An event with its own `add` and `remove` accessors, an interface's event, and virtual, abstract and overriding events are supported too: `+=` and `-=` call their accessors, through the object's tables (TO-DO "Native C#: Events With Their Own Accessors"). `+=` and `-=` on a .NET event are refused.
10. Async lambdas and async local functions are refused (12.7).
11. A method group of an extension method (`Func<string> f = p.Shout;` of a `static string Shout(this Plain p)`, or of a C# 14 extension block's instance method) is a delegate of the method closed over the receiver, as on .NET (TO-DO "Native C#: An Extension Method's Group as a Delegate"): it passes the receiver to the method as its first argument, is equal to another delegate of the method on the same receiver, keeps a string's, an array's or a delegate's receiver alive (a class object not, item 2), and is made on a null receiver too, without an exception, the method then given null. C# itself refuses a struct's receiver (CS1113). Converted by variance where each value keeps its representation (item 7) it is the same delegate. **Deviations:** on a receiver of an interface type (`Func<string> f = shape.Describe;` of a `static string Describe(this IShape s)`, LINQ's `Func<int> f = numbers.Count;`), or converted by variance where a value changes its representation (item 7), it is an adapter delegate bound to the object, which converts the receiver and the values at each call, so it is not equal to another delegate of the method (equal on .NET); that is refused in a generic context. Refused: a receiver of a type parameter that may be an interface (constrained to `class` and to no class), and a .NET method the core does not implement.

---

## 6. Exceptions

NC-006; `Documents\architecture\exception-lifetime-v1-draft.md`.

### 6.1 Exception classes

1. `System.Exception` and its standard subclasses are the core's. Every exception a program throws or catches derives from the core's `System.Exception`.
2. A .NET exception class the core does not define, and a class derived from one, is not a native exception: throwing it is a C# error natively (CS0029) and so is catching it (CS0155, `The type caught or thrown must be derived from System.Exception`). The core defines: `AggregateException`, `ArgumentException`, `ArgumentNullException`, `ArgumentOutOfRangeException`, `ArithmeticException`, `ArrayTypeMismatchException`, `BadImageFormatException`, `CryptographicException`, `DecoderFallbackException`, `DirectoryNotFoundException`, `DivideByZeroException`, `DllNotFoundException`, `EncoderFallbackException`, `EndOfStreamException`, `ExternalException`, `COMException`, `FileLoadException`, `FileNotFoundException`, `FormatException`, `IOException`, `IndexOutOfRangeException`, `InsufficientExecutionStackException`, `InvalidCastException`, `InvalidDataException`, `InvalidOperationException`, `KeyNotFoundException`, `LockRecursionException`, `MissingManifestResourceException`, `NotImplementedException`, `NotSupportedException`, `NullReferenceException`, `ObjectDisposedException`, `OperationCanceledException`, `OutOfMemoryException`, `OverflowException`, `PlatformNotSupportedException`, `RankException`, `RegexMatchTimeoutException`, `RegexParseException`, `SemaphoreFullException`, `SwitchExpressionException`, `SynchronizationLockException`, `SystemException`, `TaskCanceledException`, `ThreadStateException`, `TimeoutException`, `TypeLoadException`, `UnauthorizedAccessException`, `XPathException`, `XmlException`, and `System.ComponentModel.Win32Exception`.
3. Exceptions have .NET's constructors, default messages, `Message`, `InnerException`, `ParamName`, `Data`, `HResult` (each class's .NET value until the program sets another), `HelpLink`, `GetBaseException`, and `ToString` as .NET writes it, a thrown exception's stack trace after the message (TO-DO "Native C#: Exception's Remaining Members").
   - `StackTrace` is null until the exception is thrown; then it is the frames where it was first thrown, one `   at ` line each, as .NET's. A program built with debug information (`ncs -g`) whose PDB is beside it names each frame of its own and of the core by its function, file and line, as .NET does: `   at Program.Main(string[]) in D:\app\Program.cs:line 12`. The function is named as the compiler names it, its parameters by their types without their names, and one without a line (the platform's start, `$start`) by its name alone. Without the PDB (a build without `-g`, an executable copied without its PDB, or with another build's beside it), and in Windows' own DLLs, a frame is named by its module and the offset of its return address in it, `   at app.exe+0x1A2B`, which the PDB of the same build (`llvm-symbolizer`) or the linker's map (`ncs --map`) names afterwards. The program's own functions, the core's and Windows' are frames alike, and at `-O2` a call the optimizer inlined is a frame of its own, where .NET leaves it out. A rethrow keeps the frames, `throw;` as on .NET and `throw e;` too, where .NET starts them again.
   - `Source` is null until the exception is thrown; then it is the program's name (its executable's, without the extension), since the program and the core are one image, where .NET names the assembly that threw it (`System.Private.CoreLib` for its own).
   - `TargetSite` needs reflection: NC0001.
4. The operations C# defines to fail throw as on .NET: `NullReferenceException` (by explicit checks of references, and by the processor's fault for a pointer's or a `ref`'s access below 64 KB, 6.4), `DivideByZeroException`, `OverflowException` (in `checked` arithmetic and conversions), `IndexOutOfRangeException`, `InvalidCastException`, `ArrayTypeMismatchException`. A reference cast that fails (to a class, an interface, a string or an array) has .NET's message, `Unable to cast object of type 'X' to type 'Y'.`, both types by their runtime names (9.1), a generic one with its arguments (`System.Collections.Generic.IList`1[System.Int32]`) and a nested one by its own name, as .NET names them (TO-DO "Native C#: A Failed Interface Cast's Message"). A failed unboxing (`(int)o` of another type's box), a cast that a COM object refuses (13.5) and a cast of an object to a delegate type (natively a test that it is a delegate) keep the default message, `Specified cast is not valid.`, where .NET names the two types. What the platform cannot do natively though C# can, it refuses where it runs with `NotSupportedException`, whose message names the object's runtime type and the reason (`Natively, an object of type 'Cat[]' is not converted to 'IAnimal[]': …`; 5.6, 11.1).
5. Filters (`when`) run in the first pass, before inner `finally` blocks, and `throw;` keeps the exception's identity, as on .NET.

### 6.2 Who frees an exception

An exception is a class object, so it must be freed; the runtime frees it when its handling ends (the user's answer in TO-DO "M8: Freeing Handled Exceptions", Delphi's rule).

1. **Throwing gives the exception to the runtime.** From `throw e` on, the runtime owns `e`. An exception object that is created and not thrown is an ordinary class object, which its creator frees.
2. **A catch clause holds what it caught** while it runs; its variable is valid there.
3. **The runtime frees it when the clause is left**: by its end, `return`, `break`, `continue`, `goto`, or another exception that a handler takes.
4. **A rethrow keeps it alive.** `throw;`, or `throw e;` of the caught object, makes it active again; the clause that catches it next holds it.
5. **`Object.AcquireException(e)`** takes the exception out of the runtime's hands and returns it: handling no longer frees it, and the program frees it with `Free`, or throws it again, which gives it back to the runtime. The argument must be a native exception (refused otherwise). In the CLR build it returns its argument.
6. **An inner exception belongs to its outer one.** `new E(message, inner)` acquires `inner`, and the outer exception's destructor frees it, so `catch (IOException e) { throw new ParseError("…", e); }` neither leaks nor dangles.
7. An exception variable captured by a lambda is acquired automatically, since the lambda may run after the clause; the exception is then the program's to free.

```csharp
class MyError : Exception { public MyError(string m) : base(m) { } ~MyError() { Console.WriteLine("~MyError " + Message); } }

static Exception saved;

try { throw new MyError("one"); }
catch (MyError e) { Console.WriteLine("caught " + e.Message); }    // caught one
                                                                   // ~MyError one   (the clause ended)
try { throw new MyError("two"); }
catch (MyError e) { saved = Object.AcquireException(e); }          // not freed here
saved.Free();                                                      // ~MyError two
```

| Case | Who frees the exception, and when |
|---|---|
| `catch (E e) { … }` completes, or is left by `return`, `break`, `continue`, `goto` | the runtime, at that exit |
| `catch (E e) { throw; }`, or `throw e;` | the runtime, when the clause that catches it again ends |
| `catch (E e) { throw new F(); }` | the runtime frees `e` when a handler takes the `F` |
| `catch (E e) { throw new F("…", e); }` | `F`'s destructor, through `InnerException` |
| `catch (E e) { saved = Object.AcquireException(e); }` | the program, with `saved.Free()` |
| a `finally` replaces it with another exception while it unwinds | the runtime, when a handler takes the replacement |
| a filter raises an exception, which makes the filter false | the runtime, when a handler takes the exception being filtered, or another one, above where the filter's was raised |
| unhandled: the process ends | nobody |

8. Freeing an exception that the runtime owns (`e.Free()` inside the clause that holds `e`, or through a reference kept past the clause) is a double free: undefined behaviour, not diagnosed.

### 6.3 Unhandled exceptions

1. An exception that escapes `Main`, a static initializer, a thread's delegate, a thread-pool callback or an `async void` method ends the process. It writes `Unhandled exception. ` and the exception's `ToString()` to the standard error and exits with .NET's code for it, `0xE0434352`, or `0xC0000005` for a `NullReferenceException` that the platform raised, at a null reference's use or at a fault (6.4, item 3), as .NET 10 ends it; one the program threw keeps `0xE0434352`:

   ```text
   Unhandled exception. System.InvalidOperationException: boom
      at Program.Main() in D:\app\Program.cs:line 6
      at $entry
      at $start
      at __nc_entry
      at KERNEL32.DLL+0x2E8D7
      at ntdll.dll+0x8C53C
   ```

   Built without debug information, or run without its PDB, the same program's frames are its modules and offsets:

   ```text
   Unhandled exception. System.InvalidOperationException: boom
      at app.exe+0x10A0
      at app.exe+0x6CDD7
      at KERNEL32.DLL+0x2E8D7
      at ntdll.dll+0x8C53C
   ```

2. Unlike .NET, the stack trace's frames are named only where the PDB is beside the program, by module and offset otherwise, and include the platform's start and Windows' own frames (6.1); an exception escaping a static initializer is not wrapped in a `TypeInitializationException`.

### 6.4 Ends of the process without unwinding

1. An exception escaping a destructor: the process fails fast with `0x80131623`, writing nothing (4.3).
2. A failed `Debug.Assert` or a `Debug.Fail`, where `DEBUG` is defined (the compiler defines no symbols by default), and `Environment.FailFast`: the process ends where it stands, as on .NET. No filter, `catch` or `finally` runs, here or in a caller. A failed assertion writes what .NET writes to the standard error, `Process terminated.`, `Assertion failed.`, the message and the detail each on a line of its own where not empty (`Debug.Assert(condition)` gives the condition's text, as .NET 10's), and the stack trace, its frames named as an exception's are (6.1, 6.3), and exits with `0x80131623`:

   ```csharp
   try { Debug.Assert(count > 0, "no items"); }
   catch (Exception) when (Log("filter")) { }   // never runs
   finally { Console.WriteLine("finally"); }    // never runs: the process ends
   ```

   ```text
   Process terminated.
   Assertion failed.
   no items
      at app.exe+0xA7C8A
      at app.exe+0x17E8D
      …
   ```

3. **An access violation below the address 64 KB is a `NullReferenceException`**, as on .NET (NC-006 and its amendment; `Documents\architecture\access-violation-v1-draft.md`): a read or a write through a pointer or a `ref` at null, at 8 or at `0xFFFC`, in the program's own code or the core's, raises `NullReferenceException` where it happened, with .NET's message, which `catch (NullReferenceException)`, `catch (SystemException)`, `catch (Exception)` and a bare `catch` take, in the same method or in a caller, its filters, `finally` blocks and `using`s running as for a thrown exception. The `finally` around the faulting statement runs, and a handler in the same method sees the method's variables as the source has them where it faulted. So does a fault in a copy the program makes (`Unsafe.CopyBlock`, and the copies and counts the compiler leaves to Windows' `memcpy`, `memmove`, `memset`, `strlen` and `wcslen`), raised at the program's call, and a call through a null function pointer (`delegate*`), raised at the call, where .NET 10 ends the process with its fatal error. Uncaught, it ends the process as .NET's does: `Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.`, the stack trace, and `0xC0000005` (6.3). The stack trace begins at the method that faulted.

   ```csharp
   int* p = null;
   try { *p = 1; }
   catch (NullReferenceException) { Console.WriteLine("caught"); }   // runs
   finally { Console.WriteLine("finally"); }                          // runs, after the catch
   ```

   Every other fault is not an exception: an access violation at 64 KB or above (.NET's `AccessViolationException`, which no handler takes), an illegal instruction or a stack overflow writes a fault report to the standard error by default (below) and ends the process where it stands, on whatever thread it happens, with the fault's code (`0xC0000005`, `0xC000001D`, `0xC00000FD`): no filter, no `catch` and no `finally` runs, in the function that faulted or in any of its callers, as .NET ends a process on a corrupting fault. So does an access violation inside a system library's own code, other than those copies, and one while the exception of another fault is being made. A fault that a system library takes in a handler of its own (around a callback it makes to the program, say) is that library's. A DLL (`--target dll`, 13.2, item 4) converts the faults of its own code into its own exceptions, whichever program loads it; what a fault in the loading program's code does is that program's.

   ```csharp
   int* p = (int*)(nint)(args.Length * 0x10000);
   try { *p = 1; }
   catch (Exception e) { Console.WriteLine("caught"); }   // never runs
   finally { Console.WriteLine("finally"); }               // never runs: the process ends
   ```

   What a method owns where it faults outside every `try` that could see the fault (its strings, arrays, delegates and boxes, the temporaries of the statement that faulted) is not released, where .NET's collector reclaims it: a leak, where a checked failure (a null reference's member, an index out of range) releases everything as for a thrown exception. Inside such a `try` (one with a clause that takes `NullReferenceException`, or with a `finally` of the program's own, `using`, `foreach` and `lock` among them), the compiler keeps the method's memory accesses in the source's order and its variables in memory where the handler or the `finally` reads them, which costs some optimization there (TO-DO "Platform: "Access Violation" Part 1, Faults as the Platform's Exceptions"; the draft's section 7).

   By default (when the environment variable `NATIVE_COMPILER_FAULT_REPORT` is unset, empty, or anything other than `0`), the process first writes a report of the fault to the standard error, then ends the same way, with the same code; setting `NATIVE_COMPILER_FAULT_REPORT=0` suppresses the report. It gives the fault's code; where the instruction that faulted is; for an access violation, whether it read, wrote or executed, and at which address; and the stack: the faulting instruction, then each caller's return address, a line each, at most 32 lines. Where a matching PDB is beside the image or in the executable's folder (and the fault is not a stack overflow or heap corruption), each frame names its function, source file and line through `System32`'s `dbghelp.dll` (expanding inlined calls innermost first, as in 6.1 and 6.3); otherwise, and for system DLLs, each frame is its image and offset, which the linker's map (`ncs --map`) or `llvm-symbolizer` names (an offset is the address's RVA, the map's `Rva+Base` less the preferred base, `0x140000000`). The variable is read only at the fault, and without a PDB (or on a stack overflow) `dbghelp.dll` is not loaded and nothing is allocated:

   ```text
   Fault report: exception 0xC0000005 at Program.Faulting(int*) in
     X:\ncp\app.cs:line 6, a write to 0x0000000000010010
      at Program.Faulting(int*) in X:\ncp\app.cs:line 6
      at Program.Caller(int*) in X:\ncp\app.cs:line 8
      at KERNEL32.DLL+0x2E8D7
      at ntdll.dll+0x8C53C
   ```

4. Inside a `try` that can see a fault (item 3), an access through a pointer the compiler knows to be null stays the access, and raises `NullReferenceException`. Elsewhere, reading or writing through a pointer the optimizer knows to be null is undefined behaviour, which it may remove where the value is not used, or compile to a trap (a store through a constant null pointer ended with `0x80000003`), at `-O2`. Member access through a null *reference* is not affected: it is checked explicitly and throws `NullReferenceException`.
5. At `-O2`, LLVM may turn a recursion that accumulates (`f(n + 1) + 1`) into a loop, so runaway recursion that .NET ends with a stack overflow may run forever natively.

---

## 7. Static initialization

The user's answer in TO-DO "M7: Static Initialization": Delphi's unit initialization by default, C#'s timing as an option.

### 7.1 At program start (the default)

1. Every class's and struct's static initialization (its static field and auto-property initializers that run code, in declaration order, then its static constructor's body) runs once, at program start, before `Main`, in source order: the source files in the order the compiler is given them, each in declaration order. A program's dependencies are initialized before it (5).
2. A constant initializer is the field's initial value and runs no code.
3. A static initializer that reads a static field of a type later in source order sees that field's zero. This is the visible deviation from C#, which initializes a type at its first use:

   ```csharp
   class A { public static int X = Init(); static int Init() { Console.WriteLine("A init, B.Y = " + B.Y); return 1; } }
   class B { public static int Y = Make(); static int Make() { Console.WriteLine("B init"); return 7; } }
   class Program
   {
       static Program() { Console.WriteLine("Program cctor"); }
       static void Main() { Console.WriteLine("Main"); Console.WriteLine(A.X + " " + B.Y); }
   }
   ```

   | Default (at start) | `--first-use` |
   |---|---|
   | `A init, B.Y = 0` | `Program cctor` |
   | `B init` | `Main` |
   | `Program cctor` | `B init` |
   | `Main` | `A init, B.Y = 7` |
   | `1 7` | `1 7` |

4. A generic type's static initialization runs once for each specialization the program uses (8.1), before the program's other initializers, which may read them.
5. The core's own static initializers run at the start of every program too, and a native library's (`ncs -l`) at the start of every program built against it: the dependencies' initializers first, the core's, then each library's in the order the build names them, each in its own source order, then the program's. A program's static initializer may so read what the core and its libraries initialize, as a Delphi unit's initialization may read the units it uses.

### 7.2 On first use: `--first-use`

1. Compiled with `--first-use` (the driver's `InitializeOnFirstUse`), each type is initialized just before the first statement that uses one of its static fields, static methods, accessors or constructors, as C# does. Initialization is once across threads: the first thread to need it runs it, and others wait.
2. Code ported from .NET that depends on C#'s order needs this option. Roslyn's own source is such code.

### 7.3 Thread-static fields

A `[ThreadStatic]` static field is thread-local. Its initializer is assigned by its class's initialization on the thread that runs it; other threads start with the type's zero, as on .NET.

---

## 8. Generics by specialization

NC-005; `Documents\architecture\generics-v1-draft.md`.

### 8.1 Specialization

1. Generic types and methods are specialized at compile time: each closed construction the program reaches becomes its own code, type descriptor, virtual table and runtime name, and a generic type has its own static fields per construction (`Counter<int>.Count` and `Counter<string>.Count` are two fields), as in C#.
2. The lifetime rules apply per specialization: in `List<T>`, a `T` that is a string is counted, a class is not, and `object` is counted dynamically.
3. Generic virtual methods, of generic and non-generic classes, are supported: each instantiation the program calls gets a slot of its own.
4. Generic methods declared in interfaces are supported, called through the interface or through a type parameter it constrains: each instantiation the program calls is a method of the interface's table, which each class and struct that implements the interface fills with its implementation at the same type arguments, so a call loads its slot from the object's table as any interface call does, with no type tests. A generic interface method with a default body is native too: a class that does not implement it fills each instantiation's slot with the body at the same type arguments, as it does a non-generic default member's; a struct must implement it, as it must a non-generic default member (11.1), and a derived interface's default body for a base interface's generic method is refused.

### 8.2 No instantiation at run time

Every instantiation must be reachable from the program's code at compile time. `Type.MakeGenericType`, `MethodInfo.MakeGenericMethod`, `Activator.CreateInstance` and other runtime construction are refused. `typeof(List<>)` is a type object of the definition's name (9.1).

### 8.3 Instantiations that do not end

C# accepts polymorphic recursion, which the CLR instantiates lazily at run time; the platform cannot. A type argument nested deeper than 16, or more than 10,000 instantiations of one definition, is error `NCP2002`:

```csharp
static int Depth<T>(int n) => n == 0 ? 0 : 1 + Depth<List<T>>(n - 1);
// error NCP2002: … the instantiation of 'Program.Depth<T>(int)' does not end
```

### 8.4 Constraints

1. `class`, `struct`, `unmanaged`, `notnull`, `new()`, base-class, interface and type-parameter constraints are supported. The `delegate` constraint is treated as a class constraint.
2. The `System.Enum` constraint is supported (TO-DO "Native C#: The Enum Constraint"): natively it is a constraint to the core's `NativeCore.IEnumValue<T>` too, which each enum implements, so that on a `T` constrained to it `HasFlag`, `ToString` with and without a format, `CompareTo`, `Equals`, `GetHashCode` and a conversion to `Enum` give .NET's results, and so do `Enum.GetValues<T>()`, `GetNames<T>()`, `GetName`, `IsDefined`, `Parse<T>` and `TryParse<T>`, of a `T` or of an enum. `System.Enum` as a type is an enum's box: its `ToString`, `Equals`, `GetHashCode`, `CompareTo` and `ToString(format)`, type tests and patterns against enums and unboxing to one work; `HasFlag` on it and a type test against `System.Enum` are refused. On an enum's value, `ToString(format)`, `Equals`, `GetHashCode` and `GetTypeCode` give .NET's results too, and so do `Enum.TryFormat`, `Enum.GetValuesAsUnderlyingType` and the forms of `Parse` and `TryParse` that read a `ReadOnlySpan<char>` (TO-DO "Native C#: Enum's Members by Type and Format"). The members of `Enum` that take a `System.Type` (`GetValues`, `GetNames`, `GetName`, `IsDefined`, `Parse`, `TryParse`, `ToObject`, `Format`, `GetValuesAsUnderlyingType`) work where the `Type` is `typeof(E)` of an enum, or of a type parameter constrained to `System.Enum`, written in the call; a `Type` known only at run time is refused, with a message saying so, since natively there are no run-time types (`GetUnderlyingType` takes any, 9.2).
3. Primitive types satisfy the interface constraints of the interfaces they implement natively (11.3), so `where T : IComparable<T>` takes `int`.
4. On a value of a type parameter constrained to `struct`, `ToString`, `Equals` and `GetHashCode` (which C# binds to `System.ValueType`'s) work for every type argument, also on a `T?`'s value and after `?.` (TO-DO "Native C#: ValueType's Methods on a Type Parameter Constrained to struct"): a struct's own overrides, or for a struct without them `ValueType`'s behaviour as through a box (3.2), an enum's and a primitive type's own.
5. An array satisfies a constraint to an interface arrays implement (5.6) of its element type, so `where L : IReadOnlyList<int>` takes `int[]`, and `IList<T>`, `ICollection<T>`, `IReadOnlyCollection<T>` and `IEnumerable<T>` alike (TO-DO "Native C#: An Array as the Type Argument of a Type Parameter Constrained to IReadOnlyList<T>"). A constraint to such an interface of another element type, which .NET's covariance would satisfy (`string[]` for `IEnumerable<object>`), is refused (NCP0022).

### 8.5 Static abstract members and generic math

1. An interface's static abstract and static virtual members (C# 11) are supported: properties, methods, generic methods, operators and conversions. A call through a type parameter (`T.Zero`, `a + b` of a `T`, `T.Parse(s, null)`) is resolved for each type argument at specialization: the type's own implementation, or the interface's body of a static virtual member the type does not implement. An interface's plain static methods are supported too.
2. .NET's generic math interfaces (`System.Numerics`, `IParsable<T>`, `ISpanParsable<T>` and `IUtf8SpanParsable<T>`) are native once a program uses them. The primitive numbers (`sbyte` to `ulong`, `nint`, `nuint`, `char`, `float`, `double`), `decimal`, `Int128`, `UInt128` and `Half` implement their operators, checked ones included, `Zero`, `One`, the identities, `MinValue`, `MaxValue`, `NegativeOne`, `AllBitsSet`, `Radix`, `Abs`, `Max`, `Min`, `Clamp`, `Sign`, the `Is…` predicates, `Parse` and `TryParse` (`IParsable<T>`'s, `ISpanParsable<T>`'s from a span, and `INumberBase<T>`'s with a `NumberStyles`), `IBinaryInteger<T>`'s `DivRem` (the quotient and the remainder as a tuple), `PopCount`, `LeadingZeroCount`, `TrailingZeroCount`, `RotateLeft`, `RotateRight` and `Log2`, `CopySign`, `MaxNumber`, `MinNumber`, `MaxMagnitude` and `MinMagnitude` (and their `Number` forms), the floating-point types' `Floor`, `Ceiling`, `Truncate`, `Round` (by a `MidpointRounding` too), `Sqrt`, `BitIncrement`, `BitDecrement`, `ScaleB`, `ILogB`, `Ieee754Remainder` and `Lerp`, and `CreateChecked<TOther>`, `CreateSaturating<TOther>` and `CreateTruncating<TOther>` from any of them and `BigInteger` as .NET's types do, so `Sum<T>(…) where T : INumber<T>` takes them and `T.CreateChecked(count)` converts a count. Checked throws `OverflowException` where the value does not fit, saturating clamps to the type's range, and truncating keeps an integer's low bits; from a floating-point value, saturating and truncating drop the fraction and saturate, NaN giving 0, as .NET 9's and later do. A `TOther` that is none of these throws `NotSupportedException`, as .NET's does for a type that does not convert. `IBinaryInteger<T>`'s members over bytes are native too (TO-DO "Native C#: Generic Math Over Bytes"): `GetByteCount`, `GetShortestBitLength`, `TryWriteBigEndian`, `TryWriteLittleEndian`, `WriteBigEndian` and `WriteLittleEndian`, through a type parameter or the interface, and `TryReadBigEndian`, `TryReadLittleEndian`, `ReadBigEndian` and `ReadLittleEndian`, and so are `INumberBase<T>`'s `Parse` and `TryParse` of UTF-8 text with a `NumberStyles`. A program's spans are the core's (14.3), which convert to the .NET spans these members take, as an array does. So are `IFloatingPoint<T>`'s (TO-DO "Native C#: The Floating-Point Types' Exponents and Significands"), of `float`, `double` and `decimal`, through a type parameter or the interface: `GetExponentByteCount`, `GetExponentShortestBitLength`, `GetSignificandByteCount`, `GetSignificandBitLength`, and the writes of the exponent and the significand in either order (`TryWriteExponentBigEndian` and the rest, and their `Write` forms), as .NET's: a `double`'s exponent unbiased in 16 bits (-1023 for zeros and subnormals, 1024 for infinities and NaNs) and its 53-bit significand with the implicit bit, a `float`'s in 8 bits (-128 for infinities and NaNs, wrapped as .NET's) and 24 bits, and a `decimal`'s exponent 95 less its scale and its 96-bit integer; the sign is in neither. `IUtf8SpanFormattable`'s `TryFormat` and `IUtf8SpanParsable<T>`'s `Parse` and `TryParse` with a provider are native too (TO-DO "Native C#: The UTF-8 Interfaces"), through a type parameter, the interface and on the types: the numbers, `decimal`, `Int128`, `UInt128` and `BigInteger` write the text their `ToString` gives with the format and the provider in UTF-8, all of it or, into a span too short, nothing (`false`, `bytesWritten` 0), and read UTF-8 text as their `Parse` reads it decoded; a `char` writes itself and reads one character that the bytes encode exactly.
3. `BigInteger` implements `INumber<T>`, `IBinaryInteger<T>` and `ISignedNumber<T>` as .NET's does (14.3), so `Sum<T>(…) where T : INumber<T>` takes it too. A tuple in a .NET member's signature (`DivRem`'s) is the core's `ValueTuple` of two to seven elements, with its fields, `ToString`, `Equals` and `GetHashCode`. A static member whose signature takes or returns a type the core lacks (the UTF-8 `Parse`'s span of bytes) is refused where it is called (`NC0001`). One that the core does not implement for a type argument (`Sin`, `Exp`, `Log`, `Pow` and the other functions .NET takes from the C runtime, `double`'s `Log2`) is error `NCP2004` where the call is specialized.
4. `Enumerable.Sequence` and `Enumerable.InfiniteSequence` (.NET 10) are supported, with .NET's results and exceptions.

---

## 9. Type identity and reflection

The user's answers in TO-DO "M9: Type Identity" (b), "M6: Binder: Type Reflection" (a) and "M9: Reflection and Attributes" (a).

### 9.1 Type objects

1. A `System.Type` value is an object of the core's `NativeCore.RuntimeType`, which stands in for .NET's `Type`. There is one object per runtime name, so `==` on types compares references.
2. Runtime names are .NET's `Type.ToString()`:

   ```csharp
   new Box<int>().GetType()        // Shapes.Box`1[System.Int32]
   typeof(Box<>)                   // Shapes.Box`1[T]
   typeof(Box<string>).FullName    // Shapes.Box`1[[System.String, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e]]
   new Outer.Inner().ToString()    // Shapes.Outer+Inner
   ((object)3.5m).GetType()        // System.Decimal
   ```

   An enum nested in a generic type reports its definition's name, where .NET's carries the outer type's arguments.
3. `GetType()` of a value is known where it is written; of an object it reads the object's descriptor. `GetType()` of a nullable value is refused.
4. A type object tells its name and the structure its name and the compiler's tables tell: `Name`, `FullName`, `Namespace`, `AssemblyQualifiedName`, `IsArray`, `GetElementType`, `GetArrayRank`, `IsPointer`, `IsGenericType`, `IsGenericTypeDefinition`, `GetGenericTypeDefinition`, `GenericTypeArguments`, `GetGenericArguments`, `DeclaringType`, `IsEnum`, `GetEnumUnderlyingType`, `IsPrimitive`.
5. `typeof(T).IsValueType` is a constant once `T` is closed. `IsValueType` of any other `Type` value is refused, and so is a type test against `System.ValueType`.
6. A class's type object keeps its class's handle, its descriptor, once `typeof(C)` (of a class that is not generic), `GetType()` of one of its objects, or a class reference's `Type` (16.1) has given it. `BaseType` reads it, and `IsSubclassOf`, `IsAssignableFrom` and `IsInstanceOfType` walk its bases, as .NET's do, a Pascal class's too. Of other types they answer by kind, as .NET's: a struct's and a primitive's base is `System.ValueType`, an enum's `System.Enum`, an array's `System.Array`, an interface's `null`, `int?` is assignable from `int`, and `Animal[]` from `Dog[]`. Whether a type implements an interface is not known: `IsAssignableFrom` of an interface raises `NotSupportedException`, and so does `BaseType` of a type parameter, a delegate or a generic class's type that no object or reference has given a handle.
7. `Activator.CreateInstance(Type)` makes an object of a class by its public constructor without parameters; of an abstract class, or one without such a constructor, it raises `MissingMethodException` with .NET's message (`Cannot dynamically create an instance of type 'Cat'. Reason: No parameterless constructor defined.`), and of a type that is not a class (a struct, an interface, a generic class) `NotSupportedException`.

### 9.2 Reflection the compiler answers

1. Attribute classes are ordinary classes. Attributes on declarations are not made at run time.
2. `typeof(X).Assembly` is the program's one assembly: its `Location` is the executable's path, and its `GetCustomAttribute<T>()` makes the program's assembly attributes as written.
3. `typeof(X).GetFields(flags)`, for a type `X` of the program and constant flags, gives the fields the flags select, with their names, types, constant values and kinds, in declaration order (.NET does not promise an order).
4. All other reflection is refused: `GetMethods`, `GetProperties`, `GetCustomAttributes` of members, `MethodInfo`, `Activator`'s members but `CreateInstance(Type)` (9.1), `MakeGenericType` and the like (`the type 'System.Reflection.MethodInfo' is not supported`).

### 9.3 Not available

`dynamic` is refused. Expression trees and `System.Linq.Expressions` are not among the default references, so `Expression<…>` is a C# error (CS0234, CS0246). `System.Reflection.Emit` and any run-time code generation do not exist natively.

---

## 10. Weak references without a collector

The user's answer (a) in TO-DO "M3: Weak References".

1. `WeakReference<T>` holds its target strongly: `TryGetTarget` succeeds until the program sets another target. It never notices the target being freed, so a target freed elsewhere dangles.
2. `ConditionalWeakTable<TKey, TValue>` is a dictionary keyed by identity that keeps its entries until they are removed or the table is freed; it owns neither keys nor values. It is safe across threads, as .NET's is.
3. Both are class objects of the core, which the program frees. What a program caches through them stays alive until the cache is freed.
4. `GCHandle` keeps its object until `Free`; pinning costs nothing, since nothing moves objects.

---

## 11. Boxing and interfaces

### 11.1 Native interfaces

1. The program's interfaces are native, and so are the .NET interfaces the core defines natively: `IDisposable`, `IEquatable<T>`, `IEnumerable<T>`, `IEnumerator<T>`, the generic collection, set, dictionary and comparison interfaces, `IFormattable`, `ISpanFormattable`, `IFormatProvider` (whose `GetFormat` cannot be called natively, so formatting and parsing refuse a provider of the program's own, 14.3), `IGrouping<TKey, TElement>`, `IOrderedEnumerable<T>`, and the non-generic `IEnumerable`, `IEnumerator`, `ICollection`, `IList`, `IDictionary`, and `ICloneable` (TO-DO "Native C#: Arrays' Last Gaps"), which arrays, strings, the program's types that list it and the core's types that stand in for .NET's that implement it implement as .NET's do, among them `CultureInfo`, `NumberFormatInfo`, `DateTimeFormatInfo`, `TextInfo` and `Calendar`, whose `Clone` through it is .NET's writable copy. **Deviation:** a delegate is no `ICloneable` natively, nor any other interface: converting one to an interface is refused, and a test of a delegate held as an object against `ICloneable` is false.
2. A .NET interface that is not native (`IProgress<T>`) may be listed in a type's base list; it is left out of the type natively, and a conversion to it is refused where it is written.
3. Interface variance (`List<Cat>` as `IEnumerable<Animal>`) is supported. Where an implicit conversion changes how elements are represented (a class reference as an interface reference) and the interface is one of the core's `IEnumerable<T>`, `IReadOnlyCollection<T>`, `IReadOnlyList<T>`, `IEqualityComparer<T>` and `IComparer<T>`, it makes a core adapter, a new class object that the program frees, which is not the source: `ReferenceEquals` tells them apart and a cast back to the source's type fails. Any other such conversion (the program's own variant interfaces, an array as `IEnumerable<IAnimal>`), and every type test, `as`, cast and pattern from `object` or another interface, gives the object itself, as on the CLR (TO-DO "Native C#: Variance in Type Tests"): its type gets an adapted table for the interface, whose entries convert the arguments and the result as they pass (a `Cat` reference to an `IAnimal` one), so that `(IEnumerable<IAnimal>)(object)cats` is the list, `ReferenceEquals` holds and a cast back works. Type tests, `as`, casts and patterns follow C#'s variance and array covariance for the core's and the program's interfaces (`out` and `in` type parameters): a `string[]` is an `IEnumerable<object>`, an `IList<object>` and an `object[]`, a `List<Cat>` an `IEnumerable<IAnimal>`, an `IComparer<object>` an `IComparer<IAnimal>`, in generic code too. A call through such a reference whose values cannot be converted natively (a method of `IList<IAnimal>` that takes an `IAnimal` into a `Cat[]`, `IndexOf` or a store; a result that is an array of the type argument; a delegate of it) throws `NotSupportedException` with the reason where it is called; the reference itself, and the calls that convert, work. A delegate does not carry its type natively (5.7), so a type test against a delegate type stays refused.
4. A default interface member (a method or property with a body, a generic method included: 8.1) is supported for classes. A struct that relies on one, without its own implementation, is refused (C# boxes the struct for the call).
5. Static abstract and static virtual interface members, and .NET's generic math interfaces, are supported (8.5).
6. A value of a type parameter is tested and cast against a native interface for each type argument as on the CLR (TO-DO "Native C#: Type Tests of an Unconstrained Type Parameter Against Interfaces"): `t is IList`, `t as IEnumerable<T>`, `(IComparable<T>)t`, type, declaration and property patterns, and `case null` in a switch on it. A class's object answers by its class, a struct by the interfaces it lists (implemented explicitly too) and their bases, a primitive, `decimal`, an enum's value or a string by those it implements natively (11.3, 5.5), an array by those of 5.6 (item 4), a rectangular array by its object's (the non-generic `IEnumerable`, `ICollection` and `IList`, and `ICloneable`), a nullable by its value (false, and null for `as`, where it has none), and null by none; a type argument that does not implement the interface fails the cast where it runs, with .NET's message (6.1). An array type argument is tested by its object's runtime type, with covariance and variance (item 3). Not yet as on the CLR: a nullable enum's box, which is a box of the enum's underlying type, so that its `ToString` through an interface gives the number (outside generic code too).
7. An interface declared with `[Guid("…")]` (`System.Runtime.InteropServices.GuidAttribute`) that is not a COM interface (13.5) keeps its GUID: its descriptor holds it, and a native library's declarations carry it (16.5), so that Pascal's `Supports`, `as` and `QueryInterface` find the interface by it in the classes that list it. C# itself reads it nowhere, as on .NET: casts, `is` and `as` answer by the interface, and its references are counted as any native interface's (a box's by its count, a class object's not at all), never through methods of the object's.

### 11.2 Boxes

1. Boxing a value makes a new counted box with the value's runtime type. Copies of the `object` reference share the box (`ReferenceEquals(b1, b2)` is true for aliases), and unboxing checks the type as the CLR does.
2. A struct converted to an interface is a box holding a copy, as in C#: calls through the interface change the copy.
3. An enum boxes as itself: `o is Color` is true and `o is int` false, and unboxing to the underlying type works, as on the CLR.
4. A nullable value boxes to null or to a box of its value, as on the CLR.

### 11.3 Primitives in interfaces

1. A primitive type (and `decimal`) implements natively those of .NET's interfaces of it that the core defines and implements a member for (`IComparable<T>`, `IEquatable<T>`, `IFormattable`, `ISpanFormattable`). Its boxes implement them: `(object)5UL is IFormattable` is true, and `IComparable<int> c = 5;` is a box with that interface's table.
2. An enum's box implements `IComparable`, `IFormattable` and `ISpanFormattable`, as .NET's do (TO-DO "Native C#: Interfaces of Strings and Enum Boxes"): `(object)Color.Green is IFormattable` is true, `IFormattable f = Color.Green;` is a box of the enum, its `ToString(format, provider)` takes .NET's formats (`G`, `D`, `X`, `F` and their lower case, `X` with two digits per byte of the enum's type; any other is `FormatException`), and its `CompareTo` compares another box of the enum by value (for an enum of one or two bytes, their difference, as .NET's), takes null as less, and throws `ArgumentException` for anything else.
3. The primitive types' boxes implement `IComparable` too, `CompareTo(object)` as .NET's: 1 for null, `ArgumentException` for another type. A string's implementations are in 5.5.

---

## 12. Threads, locks, tasks, async and await

The user's answer (b) in TO-DO "Async and Await": threads and a thread pool, as .NET's; `Documents\architecture\threads-and-async-v1-draft.md`.

### 12.1 Threads

1. `Thread.Start` makes a system thread. `Join`, `IsAlive`, `IsBackground`, `Name`, `Sleep`, `Yield` and `CurrentThread` behave as .NET's; `ManagedThreadId` counts from 1, the main thread's.
2. When `Main` returns, the program waits for its foreground threads before it exits, as .NET does.
3. An exception escaping a thread's delegate ends the process as an unhandled exception (6.3).
4. A `Thread` is a class object of the core, which the program frees only after the thread has ended.

### 12.2 Memory model and atomics

1. The memory model is ECMA-335's: `Volatile`, `Interlocked`, locks, a thread's start and join, and a task's completion order memory accesses; other accesses may be reordered by the compiler and the processor, and a racing read reads some value written.
2. `Interlocked`'s operations are atomic. `Volatile.Read` and `Volatile.Write` are an acquire and a release, atomic for 32- and 64-bit values and references.
3. A `volatile` field's read is an acquire and its write a release, as .NET's; a compound assignment or an increment of one reads and writes it so, not atomically, as in .NET.

### 12.3 Locks

1. `lock (o)` is C#'s lowering over the core's monitors, which are recursive and support `Monitor.Wait`, `Pulse` and `PulseAll`. A monitor lives in a table keyed by the object while it is in use, so no object carries a lock word. `lock` on a `System.Threading.Lock` (C# 13) uses that lock.
2. `ReaderWriterLockSlim`, `SemaphoreSlim`, `ManualResetEventSlim`, `CountdownEvent`, `SpinLock`, `SpinWait`, the system events behind `WaitHandle`, the concurrent collections, `Lazy<T>`, `ConditionalWeakTable` and `Console` are safe across threads, as .NET's are. What .NET leaves unsafe (`List<T>`, `Dictionary<TKey, TValue>`, `StringBuilder`) is unsafe natively too.

### 12.4 Shared counted references

1. A counted reference that one thread reads while another replaces it races: the reader loads the reference, the writer stores another and releases the first, which may be freed before the reader retains it. Where the reader only indexes or measures it, compares it, or passes it to a call that cannot replace it, the compiler reads it without a retain at all, so the first may be freed while the reader still uses it, until the call returns. .NET's collector has no such race.
2. This is a deviation (TO-DO "Async and Await", the user's answer (a) to question 2): **a counted reference (a string, array, delegate, task, `object` or counted interface) that threads share and replace must be read and replaced under a lock.** Publishing a value once (`Interlocked.CompareExchange(ref field, value, null)`, `Lazy<T>`) is safe, and so is taking it out with `Interlocked.Exchange`, which gives the reference to the one thread that took it.

```csharp
// .NET: safe              // Native C#: read and replace under one lock
s_config = newText;        lock (s_gate) s_config = newText;
var t = s_config;          string t; lock (s_gate) t = s_config;
```

### 12.5 The thread pool and tasks

1. `ThreadPool` and tasks run on Windows' thread pool, whose threads are background threads. `Task` and `Task<T>` have .NET's states, results and exceptions: `Wait` and `Result` throw an `AggregateException`, `await` the first exception itself. `Run`, `ContinueWith`, `WhenAll`, `WhenAny`, `WhenEach`, `WaitAll`, `WaitAny`, `WaitAsync`, `Delay`, `Yield`, `FromResult`, `FromException`, `FromCanceled`, `TaskCompletionSource`, `CancellationTokenSource` (with registrations and `CancelAfter`), `TimeProvider` (its `LocalTimeZone` `TimeZoneInfo.Local`, 14.3) and `Parallel.For`, `ForEach` and `Invoke` are supported: every public member of .NET 10's `Task`. A canceled task keeps its token (`FromCanceled`, `Run`, `Delay`, a `TaskCompletionSource`'s, work and async methods that throw `OperationCanceledException`), which its `TaskCanceledException` gives, and an unstarted task is canceled when its token is, as .NET's. `TextReader`'s and `TextWriter`'s async members run on the pool, as .NET's; a reader's or a writer's that reads or writes at once (`StringReader`, `StreamReader`, the console's) completes at once. `Stream`'s async members are .NET's: its defaults run `Read` and `Write` on the pool one at a time and in order, `MemoryStream`'s complete at once, and `FileStream`'s read and write at positions taken as they start, so that several started together go to their own places; on a handle opened for asynchronous I/O (`FileOptions.Asynchronous`, `useAsync`, `isAsync`, `File.OpenHandle`'s), `FileStream`'s and `RandomAccess`'s reads and writes are started by the calling thread and completed by the handle's binding to Windows' thread pool, as .NET's, so that none holds a thread while it waits (hundreds waiting on a pipe take no more threads than none), a token cancels one in flight (a canceled task with that token, as .NET's), and `Dispose` closes the handle, so that Windows completes those still waiting as it completes a closed handle's (a pipe's reads with 0 bytes, as .NET's), then waits for their completions (14.3, Files); `CopyToAsync`, `ReadAtLeastAsync` and `ReadExactlyAsync` wait on a thread of the pool for each read and write. `BeginRead`, `EndRead`, `BeginWrite` and `EndWrite` are .NET's: `Stream`'s run `Read` and `Write` on the pool after the stream's earlier asynchronous operations, a `Begin` method's until its `End` method is called (a second `Begin` blocks until then, as .NET's waits for its semaphore; a synchronized stream's waits without blocking), and `FileStream`'s, the compression streams' and `Stream.Null`'s are their async members through `TaskToAsyncResult`; a `Task` is an `IAsyncResult`, its wait handle made when first asked for, and `Dispose` of a task is .NET's (only a completed one; its wait handle refused after). `CopyTo(destination, bufferSize)` reads through the shared `ArrayPool`'s array for the size, asking for the whole array each time, as .NET's; `Stream.Synchronized`, the timeouts (none but a stream's own), `FileStream`'s `Flush(true)`, `Lock` and `Unlock`, and `UnmanagedMemoryStream`'s writing within its capacity and its `SafeBuffer` constructors are .NET's. `DeflateStream`, `GZipStream` and `ZLibStream` read what .NET's write, and .NET's read what they write, but they compress with the core's own compressor, so the compressed bytes between a gzip or zlib header and its trailer are not .NET's (the header and the trailer are), and a stream inflates all its input when first read, so damage is reported by that first read. `BinaryReader` and `BinaryWriter` are .NET's, byte for byte, with the stream calls .NET's make (a reader's decoder kept across reads, chars read one byte at a time from a stream that cannot seek), and `BufferedStream` is .NET's over any stream, the calls the stream sees .NET's; its async members run one at a time and in order, as .NET's semaphore lets them, one the buffer satisfies while none runs completed at once, the others on a thread of the pool that waits for each of the stream's calls, and a canceled token seen when one would run rather than while it waits; its `Begin` and `End` methods are its async members through `TaskToAsyncResult`, as .NET's. `RandomAccess` is .NET's, its async forms on a synchronous handle run on the pool.
2. An await's continuation, and `ContinueWith`'s, runs on the pool, never on the thread that completed the task (but `ContinueWith`'s with `ExecuteSynchronously`). An await of a task that has completed already continues at once, unless `ConfigureAwaitOptions.ForceYielding` makes it go on later, on the pool.
3. There is no synchronization context: `ConfigureAwait(bool)` and `ConfigureAwaitOptions.ContinueOnCapturedContext` change nothing natively; a `TaskScheduler` passed to `ContinueWith`, `Start` or `RunSynchronously` is checked, and the work runs on the pool. `ConfigureAwaitOptions.ForceYielding` and `SuppressThrowing` act as .NET's.

### 12.6 Tasks are counted

A task is counted, as a string is (TO-DO "Async and Await", the user's answer (b) to question 1): tasks are shared by their awaiters, continuations and threads by design, so only their count can tell when the last one lets go.

1. `Task`, `Task<T>` and the classes derived from them, a program's among them, are counted classes: each reference to a task is counted, and the last one let go, on whichever thread, frees the task, after its destructor if it has one. The program never frees a task, and an `await` leaves none behind:

   ```csharp
   for (int i = 0; i < 1000; i++)
       total += await AddLater(i, 1);   // each task freed once the await has its result
   ```

2. `Free` and `FreeAndNil` of a task do nothing but let the reference go; `using` disposes a task and does not free it. Programs written when tasks were freed explicitly compile and run unchanged.
3. A task held as `object` or as an interface it implements (`IDisposable`) is counted there too.
4. A task whose continuations refer to it, directly or through other tasks, is freed once it completes, when its continuations are let go; a task that never completes keeps what its continuations refer to (a cycle no count frees), where .NET's collector would free them. A wait that gives up takes its continuation back, as .NET's does: `Wait`, `WaitAll` and `WaitAny` with a timeout or a token, and `WaitAsync` once its time or its token ends it (`WaitAny` takes its continuations back from every task however it ends, also where its token cancels it, which .NET 10 leaves them), so a task that never completes keeps nothing of the waits that gave up on it. `WhenAny` takes its continuations back from the other tasks once one completes, as .NET's does (TO-DO "Native C#: WhenAny's Continuations Taken Back"), so a task that never completes keeps nothing of the races it lost.
5. An async method's state machine frees itself when the method completes. A `TaskCompletionSource` and a `CancellationTokenSource` are class objects, the program's to free; freeing a `TaskCompletionSource` lets go of its task, which lives on while referenced. A `CancellationTokenSource` may be freed once what registered on its tokens has ended: the core's waits and delays (`WaitAsync`, `Delay`, `ContinueWith` with a token) take their registration back before their task completes, so a source freed as soon as such a task completes is never touched again. A linked source (`CreateLinkedTokenSource`) takes its registrations with its tokens back when it is disposed or freed, as .NET's `Dispose` does; the tokens' sources must outlive it.
6. The `IAsyncResult` that `TaskToAsyncResult.Begin` makes, which the `Begin` methods of `FileStream`, `BufferedStream`, `DeflateStream`, `GZipStream`, `ZLibStream` and `Stream.Null` give, is counted as a task is, and freed with its last reference: `End` may be called on it again (giving the result again) and its `AsyncState` and `AsyncWaitHandle` used after `End`, as .NET 10's. It lets go of its callback once the callback has run, so a callback that refers to its `IAsyncResult` does not keep it. `Stream`'s own `Begin` methods (`MemoryStream`'s) give a counted task.

### 12.7 async and await

1. Async methods, lambdas and local functions returning `void`, `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` are supported, and so is `async Main` returning `Task` or `Task<int>` (the program waits for its task, and its result is the exit code). `await` of any awaitable (C#'s pattern) may appear in any expression, in `try` blocks and in `catch` and `finally` clauses, in loops' conditions and steps, and after `??` and `?.`, each evaluated where C# evaluates it.
2. `await using` and `IAsyncDisposable`, async iterators (`IAsyncEnumerable<T>`, `IAsyncEnumerator<T>`) and `await foreach` are supported, with `break` and `continue` in its body. An async iterator's `[EnumeratorCancellation]` parameter is given the `CancellationToken` passed to `GetAsyncEnumerator`, as C# gives it: that token where the argument was none, the argument where the token is none or the same, else a token linking both (`CancellationTokenSource.CreateLinkedTokenSource`, disposed by `DisposeAsync`). `TaskAsyncEnumerableExtensions`' `WithCancellation`, `ConfigureAwait` (of a sequence and of an `IAsyncDisposable`) and `ToBlockingEnumerable` are .NET's, and `await foreach` and `await using` take what they give.
3. Refused: a `break`, `continue` or `goto` that would leave a `try` whose `finally` awaits, an `await using`'s scope or an `await foreach`; a `yield return` in a `try` whose `finally` awaits; an async local function that captures a variable that changes; custom async method builders (`[AsyncMethodBuilder]` on the program's own types).
4. An async method's object frees itself when it completes; its task is counted (12.6). An async lambda's object holds the closure the lambda takes until it completes.

---

## 13. Pointers, unsafe code and native interop

The user's answers (b) in TO-DO "M8: Low-Level Code", "M8: Pointers" and "M8: SIMD".

### 13.1 Unsafe code

1. **Extension:** `unsafe` code compiles without a compiler switch (the CLR build needs `AllowUnsafeBlocks`).
2. Pointers, pointer arithmetic, `&`, `*`, `->`, `stackalloc` (also into a `Span<T>`, and with an initializer, its element type written or not), fixed-size buffers, `sizeof` and `fixed` are supported.
3. Nothing moves objects natively, so `fixed` pins nothing: an array gives its first element's address (null for a null or empty array), a span its first element's, a string its first char's (5.5). The memory must outlive the pointer, as in C#.
4. `Unsafe`'s members over references and pointers, `MemoryMarshal.GetReference` and spans over pointers are supported.
5. **Deviation:** an array read or written as an array of an element type of another representation through references (`Unsafe.As<int[], float[]>(a)[i]` beside accesses through `a`) is not supported. The compiler tells LLVM that elements of arrays of different representations never alias each other (TO-DO "Native C#: Stores Through a Field's Array as Fast as Through a Parameter at -O2"), so at -O2 such a program may read stale values, where the CLR tolerates it. Arrays that may be one array share a kind and are safe: arrays of references, and arrays of integers and enums of one size (`int[]` and `uint[]`). Spans and `MemoryMarshal.Cast` go through pointers and stay correct.

### 13.2 Function pointers

1. `&Method` is allowed only for a static `[UnmanagedCallersOnly]` method, as a `delegate* unmanaged<…>`, to hand to the system (thread starts, callbacks). Nothing may be thrown out of such a method.
2. The address of any other method is refused.
3. A call through a function pointer calls the native code at its address with Windows x64's convention, as does a delegate made by `Marshal.GetDelegateForFunctionPointer<TDelegate>` (of a `GetProcAddress` result, say; zero throws `ArgumentNullException`): its parameters integers, floating-point numbers, `bool`s and pointers by value or any type by `ref`, and its result one of those or `void`; a `bool` is passed as one byte, as `[MarshalAs(UnmanagedType.U1)]` has .NET pass it (.NET's default for a delegate is a 4-byte `BOOL`).
4. In a DLL that any program loads (`ncs --target dll`; the NCS User Manual, "DLLs for any program"), a static `[UnmanagedCallersOnly(EntryPoint = "name")]` method is exported by that name, taking and returning integers, floating-point numbers and pointers, as .NET's NativeAOT exports it from a shared library. Its static initializers run when the DLL is loaded.
5. While a system library's function runs, it may call the program back on the calling thread: a window procedure through `DispatchMessage` or `SendMessage`, an `EnumWindows` callback, any method whose address the program gave it, a COM object's methods. A counted value read from a field, a global or an array's element and passed to a call is passed without a retain only where nothing the call runs can replace it (12.4, rule 1), so the compiler takes a call of every imported function as able to run whatever of the program native code may reach, and keeps such a value retained across it: a program's own `[LibraryImport]` and `[DllImport]` functions (13.3) are always taken so. The native core's own imports of the Windows and ICU functions that never call back, by their documentation (`ReadFile`, `WriteFile`, `CreateFileW`, `WaitForSingleObject`, `Sleep`, the console's, the registry's, ICU's collation and the like; the core's `README.md` lists them), are marked so, and a call that reaches only those of the imports passes such a value without a retain. Code that native code runs on another thread (a thread's start, the thread pool's callbacks, an I/O completion) is no call back here: what it replaces while this thread uses it is a shared reference (12.4). A call that lets one of the core's locks go (`Monitor.Wait` and `Monitor.Exit` of `lock`'s monitor, a `System.Threading.Lock`'s `Exit`, an event set) is taken as able to replace anything, since another thread may then replace what the caller read under the lock. A `SpinLock`, or a lock a program makes of `Interlocked` and `Volatile` alone, is let go by an atomic store, which is not: a value read under such a lock and passed to a call that lets the lock go may be freed by another thread meanwhile, so read it into a local first.

### 13.3 `[LibraryImport]`

1. `[LibraryImport]` declarations are supported: the compiler writes the implementation that .NET's source generator would, and the program imports the function by the attribute's `EntryPoint` or the method's name; an `EntryPoint` of `#N` imports it by its ordinal N (1 to 65535), as .NET does. Windows loads the library when the program starts, from beside the executable or the path.
2. Parameters and results may be integers, floating-point numbers, pointers and enums (as their underlying type); a `string` parameter with `StringMarshalling.Utf8` (passed as a NUL-terminated UTF-8 copy, released after the call); an array parameter (its first element's address, null for a null or empty array); and `out` parameters of those types.
3. Refused: `bool`, `char`, UTF-16 strings, `ref` parameters, and other marshalling.
4. The library is named as Windows names it, with or without `.dll`: `[LibraryImport("kernel32")]` and `[LibraryImport("kernel32.dll")]` import the same library.

```csharp
static partial class Native
{
    [LibraryImport("kernel32")] internal static partial uint GetCurrentProcessId();
    [LibraryImport("kernel32", EntryPoint = "GetTickCount64")] internal static partial ulong Ticks();
}
```

5. `[DllImport]` declarations are supported as `[LibraryImport]` ones are (rules 1, 2 and 4), and pass COM interfaces' references as well (13.5), as results and `out` parameters too, and `ref`, `in` and `out` parameters of the types rule 2 allows and of structs made of them (`in Guid`). Refused: strings (whose marshalling `[DllImport]` decides by its `CharSet`), `PreserveSig = false`, `SetLastError = true` and the `ThisCall` and `FastCall` conventions; the others are Windows x64's one convention.
6. Other `extern` methods are refused (`an extern method`).

### 13.4 Vectors

`Vector64<T>`, `Vector128<T>` and `Vector256<T>` are native vector types with `Create`, `Load`, `Store`, element access, the arithmetic and bitwise operators and reinterpretations; their comparisons are refused. `Vector128.IsHardwareAccelerated` is true, `Vector64`'s and `Vector256`'s false; `Sse2.IsSupported` is true, `Avx2.IsSupported` false. Code that branches on them takes the 128-bit path, where .NET on an AVX2 processor takes the 256-bit one.

### 13.5 COM interfaces

1. An interface with `[ComImport, Guid("…"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]` is a COM interface: a reference to it is the COM object's pointer, and its methods are the slots of the object's table after `IUnknown`'s three, in declaration order, as .NET lays them out (an interface derived from another redeclares the base's methods with `new` first). Refused: a generic COM interface, one of another `ComInterfaceType`, one without a `[Guid]`, a member other than a method, and an interface that is not COM extending one.
2. A reference is counted by `AddRef` and `Release`, at once: a copy adds a reference, and one overwritten, dropped or going out of scope releases it, where .NET's runtime-callable wrapper releases the object when the collector finalizes the wrapper.
3. A cast, `as` and `is` from one COM interface to another ask the object (`QueryInterface`); a cast it refuses throws `InvalidCastException`. COM references compare as pointers.
4. A method with `[PreserveSig]` returns what the object returns. One without returns its C# result and throws for a failure HRESULT, as .NET does: `NotImplementedException`, `InvalidCastException` (`E_NOINTERFACE`), `NullReferenceException` (`E_POINTER`), `OutOfMemoryException`, `ArgumentException`, `UnauthorizedAccessException`, `FileNotFoundException`, `DirectoryNotFoundException`, `EndOfStreamException`, `FileLoadException`, `BadImageFormatException`, `IOException` and the CLR's own HRESULTs' exceptions, and a `COMException`, whose `ErrorCode` is the HRESULT, for any other; each one's `HResult` is the HRESULT, and its message .NET's: the class's default one for the CLR's own HRESULTs, else Windows' text for the HRESULT followed by it in hexadecimal and, for the common ones .NET names, its name (`Class not registered (0x80040154 (REGDB_E_CLASSNOTREG))`), the hexadecimal alone where Windows has no text, and E_FAIL's text of its own. `Marshal.ThrowExceptionForHR` throws the same. `Marshal.GetExceptionForHR` returns .NET's `Exception` in its signature, which is not the core's, so its result is refused natively (TO-DO "Native C#: .NET's Classes in .NET's Signatures").
5. A class may implement COM interfaces and be handed to COM (an argument, a stored reference): Windows calls its methods through tables in the object. Its implementations of them must be `[PreserveSig]` methods. COM does not count such an object: its `AddRef` and `Release` do nothing, and it lives as the program's other objects do, so it must outlive COM's references to it, where .NET's wrapper keeps it alive while COM holds one. A struct implementing a COM interface is refused.
6. `[DllImport]` functions take and return COM references (13.3).

```csharp
[ComImport, Guid("0000010c-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPersist { void GetClassID(out Guid classId); }

static class Shell
{
    [DllImport("ole32.dll")]
    static extern int CoCreateInstance(in Guid clsid, IntPtr outer, uint context, in Guid iid, out IPersist created);
}
```

---

## 14. The .NET library surface

### 14.1 The core

1. The core is Native C# source (`runtime\NativeCore`) under .NET's own names, compiled with every program; the program's code binds to it without change. The specialization pass and pruning keep only what the program reaches.
2. A .NET type is reached natively in one of four ways:
   - **replaced:** the core declares the type in source (`Console`, `List<T>`, `Dictionary<TKey, TValue>`, `StringBuilder`, `Task`, `Exception`, `Span<T>`, `File`, …), and C# binds to the core's instead of .NET's;
   - **implemented by convention:** the type stays .NET's for C# (`string`, `char`, the integers, `Math`, `Environment`, `GC`, …), and the members the core implements in `NativeCore.{T}Members` and `NativeCore.Static{T}Members` replace the calls;
   - **stood in for:** the type stays .NET's for C#, and its values are objects or structs of a core type (`Type`, `CultureInfo`, `NumberFormatInfo`, `DateTimeFormatInfo`, `TextInfo`, `CompareInfo`, `SortKey`, `SortVersion`, `Calendar`, `Version`, `AssemblyName`, `DateTime`, `TimeSpan`, `DateOnly`, `TimeOnly`, `Rune`, `FormattableString`, `GCHandle`, `decimal`);
   - **defined natively by the frontend:** `System.Object`, `IDisposable`, `IEnumerable<T>` and the interfaces of 11.1, `KeyValuePair<TKey, TValue>`.
3. The compilation references .NET's `System.Private.CoreLib`, `System.Runtime`, `System.Linq` and `System.Security.Cryptography`, and the helper library, for binding only; the executable depends on none of them.
4. A .NET member's signature that names a class the core replaces names .NET's class, which C# keeps apart from the core's of the same name. Natively such a member's result is an object of the core's class: `Array.AsReadOnly` gives the core's `ReadOnlyCollection<T>` over the array, and its members, `foreach` over it, and its conversions to `object` and to its interfaces are the core's. C# still sees two types, though, and two uses are C# errors natively, though the CLR build compiles: storing such a result in a variable of the class by its name (`ReadOnlyCollection<int> view = Array.AsReadOnly(numbers);`, CS0029; write `var`, or an interface such as `IReadOnlyList<int>`), and passing a program's object where such a member takes .NET's class (CS1503), unless the core gives the member a form of its own that takes the core's class, which C# binds where .NET's does not apply: `Environment.FailFast(message, exception)`, whose .NET form takes .NET's `Exception` and not a program's, is native so (the core's extension member `NativeCoreEnvironmentExtensions.FailFast`).

### 14.2 Using a .NET member the core does not implement

| What the program uses | What happens | Example (observed) |
|---|---|---|
| A member missing from a type the core replaces | C# error natively, though the CLR build compiles | `BitConverter.ToInt128(bytes, 0)`: `error CS0117: 'BitConverter' does not contain a definition for 'ToInt128'` |
| A member the core declares but does not implement yet (`extern`), of its own type or of a .NET type it stands in for | `NC0001`, naming the member | `sb.Append(1.5)`: `'System.Text.StringBuilder.Append(double)', which the native core does not implement yet`; `new AssemblyName("a")`: `'System.Reflection.AssemblyName.AssemblyName(string)', which the native core does not implement yet` |
| A member of a type that stays .NET's, which the core does not implement | `NC0001` | `Math.Abs(n)` of an `nint`, `GC.Collect()`: `a call of 'System.GC.Collect', a method outside the program` |
| A .NET type the core does not provide, used as a type | `NC0001` | `the type 'System.Reflection.MethodInfo' is not supported` |
| A .NET exception the core does not define | C# error natively | `catch (AccessViolationException)`: CS0155 |
| A type in an assembly the defaults leave out | C# error | `System.Linq.Expressions`: CS0234 |

In every case the program is not compiled: no .NET code ever runs natively.

### 14.3 Library behaviour that differs

| Area | Native behaviour |
|---|---|
| Culture | Cultures as .NET 10's on Windows (TO-DO "Native C#: Cultures"): each culture's data from Windows' `icu.dll`, read as .NET's `System.Globalization.Native` reads it, the user's culture with the overrides the user set (NLS's `GetLocaleInfoEx`), and what .NET keeps in tables of its own (LCIDs, Windows' three-letter names, code pages, list separators) as .NET's; `CultureInfo`'s, `NumberFormatInfo`'s, `DateTimeFormatInfo`'s and `TextInfo`'s members, `GetCultureInfo(name, altName)` and `ClearCachedData` with them, and all of `CompareInfo`'s: its comparisons, hashes and comparers, and its searches and sort keys (TO-DO "Native C#: CompareInfo's Searches and Sort Keys"). `IndexOf`, `LastIndexOf`, `IsPrefix` and `IsSuffix` (of strings, chars, spans and runes, with a start, a count and options, and the forms giving the matched length) take .NET's ASCII fast paths first (the root's and English's collations, without `IgnoreSymbols`) and otherwise search by ICU's `usearch` and collation elements as .NET's `System.Globalization.Native` calls them, with .NET's checks, exceptions and messages; like .NET's, the core keeps one ICU search per sort name and options and reuses it (the user's locale's shared with a culture of its name, as .NET's sort handles are), since ICU's searches carry state from one use to the next that shows in rare results. `GetSortKey`, `GetSortKeyLength` and `SortKey` are ICU's sort keys (`ucol_getSortKey`, its terminating zero included) with .NET's `Compare`, `Equals`, `GetHashCode` and `ToString`; `Version` is .NET's `SortVersion` of the collator's ICU version and the culture's LCID; `IsSortable` is .NET's (no lone surrogates, private-use or unassigned characters); `GetCompareInfo(int)` refuses custom cultures' LCIDs, as .NET's. `GetCompareInfo` with an `Assembly` takes any assembly where .NET takes only its core library's (`Only mscorlib's assembly is valid.` on the CLR), since natively every `Assembly` is the program's one (9.2); null is refused as .NET refuses it. `SortVersion.SortId` is .NET's `Guid`, which natively is the program's: it converts to the program's `Guid` implicitly and its own members (`ToString`, `Equals`, `CompareTo`, `ToByteArray`, `TryFormat`, its operators with another of .NET's) are the core's; an operator between it and the program's `Guid` (`version.SortId == Guid.Empty`) is ambiguous for C# natively (CS9342), as the two types are apart for C#, so a program converts first (`Guid id = version.SortId`) or calls `Equals`. The current culture and UI culture are the user's, as .NET's (the user's answer (a) in that TO-DO), per thread where a program sets them and the default threads' where it sets those: `1.5.ToString()` is `1,5` on a German Windows, as on the CLR, and a program that must not vary passes `CultureInfo.InvariantCulture`, as on .NET. One switch in the core, `Cultures.CurrentIsUsers` (`runtime\NativeCore\NativeCore\Cultures.cs`), makes the invariant culture the current one instead. Numbers, dates, times and time spans are formatted and parsed by the provider's culture, the current culture's for none (a culture, a `NumberFormatInfo` or a `DateTimeFormatInfo`); case mapping is the culture's (every culture but the invariant one takes `ı` up to `I` and `İ` down to `i`, Turkish and Azeri `i` up to `İ` and `I` down to `ı` too), and so is `ToTitleCase`. Refused with `NotSupportedException` at run time, each naming its reason: a format provider of the program's own, since its `GetFormat` cannot be called natively (11.1); reading dates in free form by a culture whose month names begin with digits, which .NET reads by rules the core does not have, where a format reads them; culture names with an alternate sort order (`de-DE_phoneb`) or with extensions or keywords (`-u-`, `-t-`, `-x-`, `@`). |
| Parsing numbers | The integers', `bool`'s, `double`'s, `float`'s, `Half`'s and `decimal`'s `Parse` and `TryParse` read what .NET's read with the provider's number format, the current culture's for none (TO-DO "Native C#: Cultures"): its signs (a hyphen too where the minus sign is another dash, as .NET's), its decimal and group separators (a space where the culture's is a no-break space, as .NET's), its currency symbol, and its infinity and NaN symbols in any case; a `double` or a `float` is the text's value rounded to the nearest, ties to even, too large an infinity, as .NET Core 3.0's and later. `Int128`'s, `UInt128`'s and `BigInteger`'s read the integers' styles too: white space, a leading or trailing sign, parentheses, thousands separators, and hexadecimal digits, which are the bits of a two's complement. An integer's style with decimal points, exponents or currency symbols throws `NotSupportedException`. |
| Formatting integers | The integers', `Int128`'s, `UInt128`'s and `BigInteger`'s `ToString` write .NET's standard formats with the provider's number format, the current culture's for none (TO-DO "Native C#: The Integers' Standard Formats", "Native C#: Cultures"): G with a precision (scientific past it, as .NET's; `BigInteger`'s G and R with a precision pad with zeros as D, as .NET's), D, N, F, E, P, C (the culture's currency symbol and patterns; the invariant culture's `¤`, a negative value in parentheses), and X and B of the two's complement. Any other format is a custom one ("Custom numeric formats" below), but a standard format's form (a letter and digits) whose letter is not an integer's, or whose digits pass nine significant ones, throws .NET's `FormatException` (TO-DO "Native C#: The UTF-8 Interfaces"). |
| Formatting decimals | `decimal`'s `ToString`, its formattable interfaces and interpolated holes write .NET's standard formats with the provider's number format, the current culture's for none (TO-DO "Native C#: decimal's Standard Formats", "Native C#: Cultures"): G without a precision (its digits, trailing zeros kept, never scientific) and with one (rounded, scientific past it), R as G, F, N, E, P and C (the culture's currency symbol and patterns), rounded half away from zero, a value that rounds to nothing written without its sign, as .NET's; D, X and B throw .NET's `FormatException`; a custom format is written as "Custom numeric formats" says. |
| Custom numeric formats | The numbers' `ToString`, `TryFormat` and interpolated holes write .NET's custom numeric formats with the provider's number format (its signs, separators, group sizes, percent and per mille symbols), the current culture's for none, as .NET's `NumberToStringFormat` writes them, of the integers, `Int128`, `UInt128`, `BigInteger`, `double`, `float` and `decimal` alike (TO-DO "Native C#: Custom Numeric Formats"): `0` and `#`, the point, `,` between digits for groups of three and before the point for thousands, `%` and `‰` scaling, `E0`, `E+0` and `E-0`, the sections for negative and zero values (a value that rounds to zero takes the zero section), and quoted and escaped literals. The digits are those .NET formats: a `double`'s 15 significant ones and a `float`'s 7, rounded again half away from zero to the format's places (`9.995` in `"0.00"` is `10.00`, as .NET's), and a `decimal`'s and an integer's all of them; a value that rounds to nothing keeps its sign for a `double` or a `float` (`-0.00`) and loses it for the others. |
| `Math` | `Floor`, `Ceiling`, `Truncate`, `Round`, `CopySign`, `BitIncrement`, `BitDecrement`, `ScaleB`, `ILogB`, `MaxMagnitude`, `MinMagnitude`, `IEEERemainder`, `Sign`, `Min`, `Max`, `Clamp`, `Abs`, `Sqrt`, `BigMul` and `DivRem` (the tuple forms of each integer type, the `out` forms of `int` and `long`), and `MathF`'s of these, give .NET's bits; `Abs`, `Max`, `Min`, `Clamp`, `Sign`, `Floor`, `Ceiling`, `Truncate` and `Round` (to digits, by a `MidpointRounding`) take a `decimal` too, as `decimal`'s own do. `Acos`, `Acosh`, `Asin`, `Asinh`, `Atan`, `Atan2`, `Atanh`, `Cbrt`, `Cos`, `Cosh`, `Exp`, `Log`, `Log10`, `Log2`, `Pow`, `Sin`, `Sinh`, `Tan` and `Tanh`, of `Math` and `MathF`, are correctly rounded (CORE-MATH's, TO-DO "Native C#: Math's Transcendental Functions"): the exact value rounded once to the nearest, the same on every platform. .NET takes them from the C runtime (Windows' UCRT), whose results agree wherever they are correctly rounded and are off in the last bit at some arguments: `Math.Cbrt(2)` is 1.2599210498948732 natively and 1.259921049894873 with .NET on Windows. The generic math interfaces' members (`T.Sin`, `double.SinPi`, `Hypot`, `RootN`, `ExpM1`, …) are .NET's formulas on these, so they differ where these do. `Log` with a base and `SinCos` are .NET's code on these; `FusedMultiplyAdd` gives .NET's bits; `ReciprocalEstimate` and `ReciprocalSqrtEstimate` give the exact reciprocals, where .NET's depend on the processor. `MultiplyAddEstimate` of `double`, `float` and `Half` (directly or through `INumberBase<T>`), and their `Lerp`, are fused where the processor has FMA and not where it has none, as .NET's, so they agree with .NET's on each machine. The functions take the processor's FMA where it has one, with the same results (TO-DO "Native C#: The Core's Math at Speed"); `DOTNET_EnableAVX2=0`, `DOTNET_EnableAVX=0` or `DOTNET_EnableHWIntrinsic=0` makes a program leave it out, as each does .NET 10 (which ignores `DOTNET_EnableFMA`, and so does a program). A method marked `[MethodImpl(MethodImplOptions.AggressiveOptimization)]` that reaches a fused multiply-add is compiled for FMA too, and `NoInlining` keeps a method out of its callers. |
| `BigInteger` | The core's: its arithmetic, comparisons, shifts, bitwise operators (two's complement of any length, `>>>` as .NET's), conversions (to `double` from its magnitude's top 64 bits, truncated, as .NET's), the operator interfaces of generic math with its identities, and `INumber<T>`'s and `IBinaryInteger<T>`'s statics (`IsEvenInteger`, `Log2`, `PopCount`, `Clamp`, `DivRem`, …) are .NET's. So are its conversions with `Int128` and `UInt128`, its bytes signed or not and in either order (`ToByteArray(isUnsigned, isBigEndian)`, `TryWriteBytes`, the constructor from a span), and `INumberBase<T>`, `INumber<T>`, `IBinaryInteger<T>` and `ISignedNumber<T>`, which it implements, and its creation from and to the other numbers (`CreateChecked<TOther>` and its kin), its members over bytes (`IBinaryInteger<T>`'s, 8.5) and the UTF-8 interfaces. `Parse` and `ToString` read and write as the integers' do (Parsing numbers, Formatting integers). |
| `Int128`, `UInt128` | The core's structs that stand in for them (two 64-bit words, the signed one in two's complement): their arithmetic, comparisons, shifts, bitwise and checked operators, conversions with the other numbers (to `double` correctly rounded, from `double` saturating, or throwing `OverflowException` when checked; with `decimal` exactly), `CompareTo`, `Equals` and generic math (8.5) are .NET's. `ToString`, `Parse` and `TryParse` write and read as the integers' do (Parsing numbers, Formatting integers). |
| `Half` | The core's struct that stands in for it (its 16 bits): its conversions with the other numbers rounded as .NET's (to the nearest, ties to even; a `decimal` through `float`, as .NET's), its arithmetic and functions as `float`'s rounded to `Half`, comparisons with NaN unordered, `Equals`, `CompareTo` and `GetHashCode`, its constants and tests, `ToString` (the shortest text that reads back, and the other formats) and `Parse` and `TryParse`, `BitConverter`'s forms, and generic math (8.5) are .NET's. `ConvertToInteger` and `ConvertToIntegerNative` are refused, as for `float` and `double`. |
| Hash codes | `string.GetHashCode` (5.5) and `HashCode` (seed 0) give the same values in every run; .NET randomizes both per process. |
| Calendars | .NET 10's calendars (TO-DO "Native C#: Calendars"): `GregorianCalendar` of each `GregorianCalendarTypes`, `JapaneseCalendar` (its eras ICU's, as .NET's), `TaiwanCalendar`, `KoreanCalendar`, `ThaiBuddhistCalendar`, `JulianCalendar`, `HebrewCalendar`, `HijriCalendar` (its adjustment the user's, as .NET reads it), `UmAlQuraCalendar`, `PersianCalendar` and the East Asian lunisolar calendars (`ChineseLunisolarCalendar`, `JapaneseLunisolarCalendar`, `KoreanLunisolarCalendar`, `TaiwanLunisolarCalendar`), ported from .NET's: `Calendar`'s members, `CalendarWeekRule`, `ISOWeek`, read-only calendars and clones, with .NET's checks and messages. A culture's `Calendar` and `OptionalCalendars` are its calendars as ICU gives them to .NET; a date and time format's `Calendar` takes any of them (another is `ArgumentOutOfRangeException`, as on .NET), and dates are then formatted and parsed by that calendar: its names, patterns and eras as ICU gives them (the user's patterns where the user's calendar is that one), the Japanese and Taiwan calendars' years (`元` for a Japanese era's first), Hebrew numerals and the Hebrew calendar's leap month; in free form also the Japanese eras in Japanese and the Taiwan calendar's in `zh-TW`, which make the date that calendar's, and Hebrew numerals in any culture, as .NET reads them. `DateTime`'s, `DateTimeOffset`'s and `DateOnly`'s constructors with a `Calendar` take its dates. A culture's clone has a clone of its calendar, as .NET 10's. Local times are `TimeZoneInfo.Local`'s (Time zones). |
| Time zones | `TimeZoneInfo` is the core's, .NET 10's on Windows (TO-DO "Native C#: TimeZoneInfo"): the system's zones read from the registry as .NET reads them (each zone's `TZI` and `Dynamic DST`), `Local` by Windows' current zone, `Utc`, `FindSystemTimeZoneById`, `GetSystemTimeZones`, IANA ids by Windows' ICU as .NET's, the conversions, the queries, `AdjustmentRule`, `TransitionTime`, custom zones and the serialized form, with .NET's results, caching, exceptions and messages; `DateTime`'s and `DateTimeOffset`'s local times and `TimeProvider.LocalTimeZone` are `Local`'s. A zone's names are Windows' resources in the user's Windows display language, as .NET's are in a `CurrentUICulture` it has not changed; natively `CurrentUICulture` is the invariant culture (Culture), which does not choose them. A zone's `GetHashCode` hashes its id ignoring case with the core's hash, the same in every run (Hash codes). The three types implement `IEquatable<T>` but not `ISerializable` or `IDeserializationCallback`, since the core has no binary serialization: converting one to them is a C# error natively. |
| Resources | `ResourceManager` reads the strings of the `.resx` files given to the compiler, compiled into the program; invariant culture only: the current UI culture's resources are not looked for. |
| Encodings | UTF-8, UTF-16 and UTF-32 (both byte orders), ASCII, Latin-1 and Windows-1252. Latin-1's and Windows-1252's best-fit fallbacks write `?` where .NET's write a near char (`A` for `Ā`), and the code pages provider lists no encodings for `Encoding.GetEncodings`. |
| Exceptions | Stack traces name frames by function, file and line where the program's PDB is beside it (`ncs -g`), else by module and offset, kept by `throw e;` too; `Source` is the program's name (6.1, 6.3). |
| `Environment` | .NET's members on Windows' API, with .NET's checks and exceptions; the variables of the user and the machine (`EnvironmentVariableTarget.User` and `Machine`) are the registry's, as .NET's (TO-DO "Native C#: Environment's Variables of the User and the Machine"). `FailFast`, with and without an exception (14.1), writes "Process terminated.", the message, its frames (named as an exception's, 6.1) and the exception's text to the standard error and ends the process with .NET's 0x80131623, as .NET's. |
| `GC` | `KeepAlive`, `SuppressFinalize` and `ReRegisterForFinalize` do nothing; the rest is refused. |
| LINQ | Lazy results, their enumerators and the groups they hand out are counted, freed with their last reference; a program's `Free` of one does nothing (4.6). Where .NET's is an empty array the core's is a counted iterator, and where .NET's is the source itself the core's is a new object (but for `AsEnumerable`, `Cast<T>` and `OfType<T>` of a source already of the type, and a lazy result of the core's that `Skip` or `SkipLast` gives back). An enumerator dropped before its end without `Dispose` keeps what it made for itself (4.6). Selectors, predicates and key selectors are called on the elements .NET 10's are, where its iterators answer without enumerating (`First`, `Last`, `ElementAt`, `Count`, `Any`, `Contains`, `Skip`, `Take` and the rest), measured on the CLR (TO-DO "Native C#: LINQ's Selectors Called Where .NET Calls Them", TO-DO "Native C#: LINQ's Last Differences From .NET's Iterators": `Cast<T>`, `OfType<T>`, `Shuffle` and its `Take`, and a `Union` of a `Union` too); `ImmutableDictionary` and `ImmutableHashSet` enumerate in .NET's order of their hashes, so that a comparer's calls in `WithComparers` and `WithComparer` follow it (TO-DO "Native C#: The Immutable Collections Hash an Item Once"). A dictionary hashes a key once, as .NET's, and so do the grouping operators, the joins, `CountBy` and `AggregateBy` (TO-DO "Native C#: Dictionary Hashes a New Key Once"); `ConcurrentDictionary` and `ImmutableDictionary` call a comparer as .NET's, and the grouping operators and the joins compare a null key as .NET's (TO-DO "Native C#: The Other Dictionaries Hash a Key Once"); `ImmutableHashSet`, `ImmutableDictionary`'s builder and `ImmutableInterlocked.GetOrAdd` too, their versions sharing the nodes of a trie of hash buckets in .NET's order, so that one is made without hashing an item it keeps (TO-DO "Native C#: The Immutable Collections Hash an Item Once"; the trie, TO-DO "Native C#: The Immutable Collections' Bulk Work at Speed"). |
| `ArrayPool<T>` | Gives arrays of .NET's lengths; arrays returned to it are dropped, not kept. |
| Regular expressions | A port of .NET's own engine (its parser and backtracking interpreter); `RegexOptions.Compiled` is interpreted. |
| Spans | The core's `Span<T>` enumerator gives values, not references: `foreach (ref var x in span)` is a C# error natively (CS1510). .NET's own spans, which the core's hide, are `dotnet::System.Span<T>` and `dotnet::System.ReadOnlySpan<T>` (every reference also has the alias `dotnet`), and natively the core's. The core's spans convert implicitly to .NET's of their elements (a `Span<T>` to .NET's `Span<T>` and `ReadOnlySpan<T>`, a `ReadOnlySpan<T>` to .NET's `ReadOnlySpan<T>`), so a program passes its spans (`AsSpan()`, slices, `stackalloc`) where .NET's members take .NET's spans, as on the CLR (TO-DO "Native C#: A Program's Spans as .NET's Span Arguments"): `value.TryFormat(buffer.AsSpan(4), out n, default, null)`, `int.Parse(text.AsSpan(1, 3))`. |
| Files | `FileSystemInfo`, `FileInfo` and `DirectoryInfo` are .NET 10's on Windows, every member, with .NET's checks, exceptions and messages (TO-DO "Native C#: FileInfo, DirectoryInfo and FileSystemInfo"): an info reads its path's data when a member first asks for it and keeps it until `Refresh` or an operation that forgets it, and an enumeration's infos keep the data the enumeration read, as .NET's. Each info a member gives (`Directory`, `Parent`, `Root`, `CopyTo`, `Replace`, `CreateSubdirectory`, `Directory.CreateDirectory`, the infos of `GetFiles`, `GetDirectories`, `GetFileSystemInfos` and their `Enumerate` forms) is a new class object its caller frees (4.6), and so is the sequence an `Enumerate` form returns; an array of infos is counted (5.6) and does not free them. Disposing an asynchronous `FileStream` or `SafeFileHandle` waits for the completions of its reads and writes still in flight once the handle is closed (TO-DO "Native C#: FileStream's Asynchronous I/O Completed by the Thread Pool"), since the core has no collector to keep the stream for them, where .NET's `Dispose` returns at once: closing completes them at once unless another handle keeps the file open (a duplicate, or one a child process inherited), and then `Dispose` waits until they complete. |
| `Process.Start` | `UseShellExecute` and a redirected standard input are refused. |
| `DriveInfo`, `FileSystemWatcher` | .NET's on Windows' API, with .NET's checks, messages and exceptions (TO-DO "Native C#: DriveInfo and FileSystemWatcher"); a `DriveInfo` is not `ISerializable`. A `FileSystemWatcher` is a `Component`, as .NET's (TO-DO "Native C#: FileSystemWatcher's Site and SynchronizingObject"): a site in design mode enables it without its watching, and where a `SynchronizingObject` says `InvokeRequired`, each event's handler goes to its `BeginInvoke` with the watcher and the arguments in an `object[]`, which holds the watcher: let the array go before freeing the watcher (5.4). The events' arguments, and an error's exception, are freed when the handlers return (4.6): a handler that keeps something of them keeps the name or the path, not the arguments; those given to `BeginInvoke`, whose handler runs when the synchronizing object runs it, are never freed by the watcher. Once the watching stops (`EnableRaisingEvents = false`, `Dispose`), no further event of the batch being raised is raised, where .NET's raises the rest of that batch unless it was disposed. |
| Component model | `System.ComponentModel`'s `IComponent`, `ISite`, `IContainer`, `Component`, `Container`, `ComponentCollection`, `EventHandlerList`, `ContainerFilterService` and `ISynchronizeInvoke`, and `System.IServiceProvider` and `EventHandler`, are .NET 10's (TO-DO "Native C#: FileSystemWatcher's Site and SynchronizingObject"), with these differences. `Component` is not a `MarshalByRefObject`, and neither it nor `Container` has a finalizer that calls `Dispose(false)`: a base's destructor runs after the derived class's fields are released (4.3), so a derived class that must run `Dispose(false)` when freed calls it in its own destructor. `ComponentCollection` is not a `ReadOnlyCollectionBase`, which the core does not have (its `InnerList` is an `ArrayList`): it implements `ICollection` itself, its `Count` and `GetEnumerator` virtual. `EventHandlerList`'s `AddHandler`, `AddHandlers` and `RemoveHandler` are refused (14.2), since they combine delegates as `System.Delegate` (5.7): set a key's delegate with the indexer, combined with `+` of its own type, as `Component`'s `Disposed` is kept; a key, in an `object` slot, must outlive the list. `Container` refuses a name another component's site has, ignoring case, always: .NET lets a component whose `InheritanceAttribute`, read by `TypeDescriptor`, is `InheritedReadOnly` keep it. The sites its own `CreateSite` makes and the collections `Components` makes are the container's, kept until it is freed, so a site or collection given before a change stays usable; a component's `Events` are freed with it. |

---

## 15. Refused constructs

Everything below is refused with `NC0001`, each row checked by a program natively (NativeExecution `refused-constructs`; TO-DO "Native C#: The Refused Constructs, Rechecked"). Sections 11 to 14 refuse further library members. Expression trees are C#'s error CS0234 natively: `System.Linq.Expressions` is not among a native program's references.

| Area | Refused |
|---|---|
| Dynamic code | `dynamic`; reflection beyond 9.2; run-time generic instantiation |
| Destruction | `Free` of an expression typed `string` or an array (`Free(null)` does nothing, 4.2) |
| Classes | deriving from a .NET class the core does not provide (`SynchronizationContext`); overrides of .NET members other than `ToString`, `Equals` and `GetHashCode` |
| Structs | `ToString` called directly on a struct that does not override it (3.2); a struct relying on a default interface member; explicit layouts other than unions (3.3) |
| Interfaces | generic math over types the core lacks (`NFloat`; 8.5); conversions to non-native .NET interfaces; arrays of interface type as covariant targets (refused at run time where a conversion would make one, 5.6); a call through a variant interface whose values do not convert natively (refused at run time, 11.1) |
| Delegates and events | the members of `System.Delegate` (`Delegate.Combine`, `Delegate.Remove`, `DynamicInvoke`) and a type test against it (5.7); `+=` and `-=` on a .NET event; method groups of a COM interface's methods, and of a struct's method converted by variance where a value changes its representation (5.7) |
| Arrays | rectangular arrays as interfaces other than the non-generic `IEnumerable`, `ICollection` and `IList` and `ICloneable`, or as rectangular arrays of interfaces; `Array.CreateInstance` of a `Type` known only at run time whose arrays the program makes nowhere (5.6) |
| Strings | conversion to an interface other than `IEnumerable<char>`, `IEnumerable`, `IComparable<string>`, `IEquatable<string>` and `IComparable` |
| Enums | `HasFlag` on a `System.Enum`; a type test against `System.Enum`; the members of `Enum` that take a `System.Type` other than an enum's `typeof(E)` written in the call, `GetUnderlyingType` excepted (8.4) |
| Expressions | `GetType()` of a nullable value; a type test against `System.ValueType` |
| Async | as listed in 12.7 |
| Interop | `extern` methods without `[LibraryImport]` or `[DllImport]`; calls through function pointers of other types than 13.2's; `&Method` of other than `[UnmanagedCallersOnly]` methods; `[LibraryImport]` and `[DllImport]` marshalling beyond 13.3; COM interfaces beyond 13.5 |

---

## 16. Native C# extensions

### 16.1 The helper library

| Member | Natively | In the CLR build |
|---|---|---|
| `Object.Free(o)`, `o.Free()` | frees a class object, and through `object` or a type parameter leaves a counted value to its count (4.2) | a debug check: refuses strings, statically typed arrays, delegates and boxes, and a second `Free` of one object, with `InvalidOperationException`, and leaves an array reached through an interface or `object` alone (4.2); the collector reclaims |
| `Object.FreeAndNil(ref v)` | clears `v`, then frees (4.2) | clears `v`, then the debug check |
| `Object.AcquireException(e)` | keeps a caught exception past its clause (6.2) | returns `e` |
| `NativeDiagnostics.LiveObjects()` | the counted objects alive (5.2) | 0 |
| `[VirtualConstructor]` on a public constructor | a virtual constructor: `ClassRef<T>.Create` of its parameters' types runs the made class's constructor of the same parameters, the attribute optional on a descendant's | marks the constructor, which `Create` finds by reflection |
| `ClassRef<T>` (`where T : class`) | a class reference, the class's handle, the same as a Pascal `class of T`: `ClassRef.Of<T>()`, `ClassRef<T>.Of<U>()` for `U` derived from `T`, `ClassRef<T>.Of(reference)` widening a `ClassRef<U>`, `Create(…)`, `Type`, `==` and `!=` | a struct holding the `Type`, `Create` by reflection |

They are C# 14 extension members, attributes and types in namespace `System`; a file calls them after `using System;`. Without the helper library referenced, the CLR build does not know them.

**Class references.** A `ClassRef<T>` holds a class, `T` or one derived from it, and makes its objects through the virtual constructors `T` has, as Delphi's `class of` does:

```csharp
class Toy { [VirtualConstructor] public Toy(string name) { } }
class Robot : Toy { public Robot(string name) : base(name) { /* fit batteries */ } }

ClassRef<Toy> kind = ClassRef<Toy>.Of<Robot>();
Toy t = kind.Create("r2");                  // a Robot, made by Robot(string)
Console.WriteLine(kind.Type.BaseType);      // Toy
```

1. `[VirtualConstructor]` on a public instance constructor of a class introduces a virtual constructor of its parameters, unless a base already has one of the same parameters, which it then overrides. Every class derived from it answers with its own public constructor of the same parameters (the same types, passed alike), its field initializers and its body run, whether it carries the attribute or not. Where a class has no such constructor, or is abstract, `Create` raises `NotSupportedException`, which names the class and the virtual constructor (`'Kite' cannot be made by the virtual constructor 'Toy.Toy(string)': it has no public constructor of its parameters`). On a constructor that is not public, the attribute is refused (NC0001).
2. `Create(…)` takes up to six arguments, and its overload is chosen by their types: the virtual constructor of `T` whose parameters are exactly those types, each passed by value, runs; where none is, the call is refused (NC0001, `… which matches no virtual constructor of 'Toy'`), and the CLR build raises `NotSupportedException` there instead. A default `ClassRef<T>` holds no class: `Create` and `Type` raise `NullReferenceException`.
3. A class reference is a value of its own, not an object: `Equals`, `GetHashCode`, `ToString` and a conversion to `object` are refused, and so is `ClassRef<T>` of an interface or of a type parameter.
4. Not yet: `ClassRef<T>` of a generic class, `[VirtualConstructor]` on a record's constructor, a virtual constructor whose parameters pass by reference called through `Create`, and a C# library's `[VirtualConstructor]` from another module.

### 16.2 Other extensions

1. `using` on a class that does not implement `IDisposable` (4.5). The CLR build rejects it with CS1674.
2. `unsafe` code without a compiler switch (13.1).

### 16.3 Same syntax, other meaning

`~C()` is a deterministic destructor natively and a finalizer in the CLR build (4.3).

### 16.4 Writing code for both builds

1. Free class objects with the helper library's members: the CLR build ignores the frees (beyond its checks), and the native build needs them.
2. Use `using` only on `IDisposable` types if the CLR build must compile the code.
3. Do not rely on destructors in the CLR build.
4. Do not rely on what differs (section 20): static initialization order across types, the equality of delegates of different types and the identity of delegates, hash codes, interface tests of strings and enum boxes.
5. **Distinguishing targets in source code:** at compile time, `ncs` automatically predefines target symbols in addition to any user `-d` / `--define` symbols (`CSharpFrontend.EffectiveDefines`): `MACOS`, `UNIX`, `POSIX`, and `ARM64` (for `macos-arm64`) or `X64` (for `macos-x64`); `ARM64` for `win-arm64`; and no extra target symbol beyond user defines for `win-x64`. For `macos-universal`, the compiler builds the `arm64` and `x86_64` slices separately with each slice's defines and joins them with `llvm-lipo`. At run time, `OperatingSystem.IsWindows()`, `OperatingSystem.IsMacOS()`, `OperatingSystem.IsLinux()`, and `RuntimeInformation.ProcessArchitecture` report the compiled target.

### 16.5 Native libraries

A library built to a native library (`ncs --emit-nlib`, the [ncs User Manual](NCS-User-Manual.md), 4.3) and a program built against it (`-l`) make the program a build of both sources together would make:

1. **One program.** The library's code is HNIR, compiled with the program into one executable: its classes, interfaces, delegates and exceptions are the program's, its generics are instantiated with the program's types (section 8), and an exception thrown in one is caught in the other as within one.
2. **Static initialization** runs the library's types before the program's, the libraries in the order the build names them, as a build of their sources in that order (section 7).
3. **What a program sees** is what the library makes visible outside it, as with another assembly: its public and protected members. A use of its `internal` or `private protected` members, or of a `protected` one outside a derived class, and a `partial` part added to one of its types, are refused with `NC0005`. `InternalsVisibleTo` is not honoured.
4. **What the library declares** crosses as its source declares it: overloads, default values, `params`, attributes, nullable annotations, extension members and operators, since the program binds the library's declarations as C# source without bodies.
5. **A module's name.** A library of a module named on the command line (`-r NAME=file.nlib` or `--reference NAME=file.nlib`) is under the root namespace `NAME` only, its namespaces and types as declared within it (`NAME.Awesome.Text.Greeter`), which `extern alias NAME;` with `NAME::Awesome.Text.Greeter` names too, as C# writes an assembly referenced with the alias `NAME` (where only `NAME::` names it; the root namespace without `extern alias` is Native C#'s own), in an interpolation hole parenthesized, as for a unit (16.7). **Two libraries of one name** from two modules (`-r VendorA=a\Awesome.Text.nlib -r VendorB=b\Awesome.Text.nlib`), declaring the same namespace and types, are each under their module's root, `VendorA.Awesome.Text` and `VendorB.Awesome.Text`, each with its own classes, structs, enumerations, statics and static initialization: their types are two types, which `is` and `as` tell apart (a boxed `VendorA::Awesome.Text.Color` is not a `VendorB::Awesome.Text.Color`), and a C# class may derive from either's classes and implement either's interfaces. A program's own type of their types' name stays beside them, as does a library of the name from a module the command line does not name, under no root. A source that does not tell them apart is an error at its place: C#'s own where a name means types of both (`CS0104` for `Greeter` after `using` both namespaces, `CS0121` for an ambiguous call), and `NC0006` beside C#'s error where their namespace, or a type of theirs in no namespace, is named without its module (`Awesome.Text.Greeter`), naming the modules and how to name one. Two libraries of one name from one module, neither named, are refused (`NC0003`), and so is a module named as a namespace .NET's references, the core or another library declare (`-r System=…`). **Deviation:** where another library of the build, the program or a declared source (`--declare`) has a type of the name of one of a named library's types, that library's types report their runtime names under its module's name, as its code names them: `typeof(VendorA::Awesome.Text.Greeter).FullName` is `VendorA::Awesome.Text.Greeter`, and so is the type in an enumeration's message, where .NET gives `Awesome.Text.Greeter`; a library named alone reports its own. Such a library built as a DLL (16.6) is refused (`NC0003`), as its programs import its code by its names, and a C# library built against it records it under its module's name, which its programs name it from.

### 16.6 Libraries as DLLs

A library built as a DLL (`ncs --target library`, the [ncs User Manual](NCS-User-Manual.md), 4.3) is an image of its own: its code is compiled once into its DLL, against the native core's DLL, and a program built against its `.nlib` imports it. 16.5's rules 3 and 4 hold as they are; the others become:

1. **One program still.** The library's classes, interfaces and statics are the process's once, and the core is one DLL for both: a program constructs the library's classes, calls their methods, derives from them (the library's code reaching its overrides) and implements its interfaces, a type test or a conversion answers as within one image, and an exception thrown in one is caught by class in the other.
2. **Static initialization and finalization** run the library's types (and a Pascal library DLL's `initialization` sections) once, when the first program that uses it starts: after the core's and before the program's. When the program ends, each library DLL with finalizers runs its finalization once (`__nc_library_stop`) in reverse order.
3. **Generics** are instantiated in each image that uses them: an instantiation the core or the library makes is that image's, which the program imports; one the program makes with its own types is its own. One that two libraries make, neither binding the other, is each one's own (not yet one type).
4. **Versions.** A program refuses to start with a library's DLL of another layout than the one it was built against (a public type's fields, virtual functions or interfaces, a public function's signature): it fails fast before anything of it runs, as `Environment.FailFast` does (the ncs User Manual, 4.3).
5. **Not yet:** regions (`NativeRegions`) in a program that uses a library's DLL.

### 16.7 Pascal units

A Pascal unit's native library (`npas --emit-nlib`) is bound by its declarations, the platform's public surface of every language, from which the compiler generates C# declarations without bodies (the [ncs User Manual](NCS-User-Manual.md), 4.3, "Pascal units' libraries"). A C# library builds against a unit; a program, and a DLL that any program loads, joins its code and the code of the units it uses, the run-time library's among them.

1. **Names.** A unit `A.B` is the namespace `A.B` of its types and the static class `A.B.Unit` of its routines, variables, typed constants and constants. A unit of a module named on the command line (`-r NAME=file.nlib` or `--reference NAME=file.nlib`), or found in a folder given a module's name, is under the root namespace `NAME` only, which `extern alias NAME;` with `NAME::A.B.Unit` names too, as C# writes an alias (in an interpolation hole parenthesized, `{(NAME::A.B.Unit.F())}`, since a `:` there begins the format), as for a C# library of a named module (16.5, rule 5). The run-time library's units are under `NativePascal` (`NativePascal.System.SysUtils.Unit.IntToStr(42)`), so that `System` and `System.Math` stay .NET's. Pascal's names are kept as declared (`Unit.Add`, `TPoint.X`), a C# keyword escaped; a declaration C# cannot declare under its name (a member named as its type, a unit's type named `Unit`, a second overload of one C# signature) is left out.

   **Units of one name from two modules** (`-r VendorA=a\Awesome.Text.nlib -r VendorB=b\Awesome.Text.nlib`) are each under their module's root, `VendorA.Awesome.Text` and `VendorB.Awesome.Text`, each with its own classes, records, globals, initialization and finalization, and a unit built against one of them uses that one. Their classes are two classes, which `is` and `as` tell apart, and a C# class may derive from either; a program's own namespace or class of the unit's name (`Awesome.Text.TGreeter`) stays beside them, as does a unit of the name from a module the command line does not name, under no root. A source that does not tell them apart is an error at its place: C#'s own where a name means declarations of both (`CS0104` for `TGreeter` after `using` both namespaces, `CS0121` for a call after `using static` both units), and `NC0006` beside C#'s error where a unit's name is used alone while the build has the unit only under modules' roots (`Awesome.Text.Unit.DoThis()`), naming the modules and how to name one. Two units of one name from one module, neither named, are refused (`NC0003`).
2. **Types.** An enumeration is a C# `enum` of its integer type and values; a record is a `struct` with its public named fields in their order, its methods, constructors, operators (`class operator Add` as `operator +`, a comparison only with its partner), conversions, class variables, constants and properties read and written through methods, a `default` property as an indexer. Pascal's `Integer` is `int`, `Char` `char`, `Boolean` `bool`, `Double` and `Extended` `double`, a pointer a C# pointer (its member `unsafe`). A `string` is `string?` and a dynamic array `T[]?`, the declarations being in a `#nullable enable` context, so a program that enables nullable warnings is warned where it takes either as never null: Pascal's `nil` string and array are C#'s `null`. A string or an array crosses as it is, never copied; a string Pascal never assigned is `null`, and an empty string it made (`''`) is `""`, so `string.IsNullOrEmpty` tests for Pascal's `''`. An enumeration's values have their names in C# (`ToString`, an interpolated hole), as a .NET enumeration's do, and its runtime name is the unit's (`typeof(TKind).FullName` is `Shapes.TKind`).

   **An array of an enumeration** (`TKinds = array of TKind`) is an array of the enumeration, `TKind[]?`, the very array type of the unit's code: it crosses by value, `ref` and `out`, as a result, as a record's field and as a unit's variable, the same array on both sides, never converted or copied, so an element either language writes the other reads, and a `var` array the unit gives a new length (`SetLength`) is C#'s variable's new array. At run time it is a `TKind[]` as C#'s own are: `GetType()` names the unit's `Shapes.TKind[]`, `is TKind[]` holds (and `is byte[]`, as in .NET), and its elements boxed through `IEnumerable` are `TKind`s, written by their names. An array of arrays nests it (`TKind[][]?`), and a pointer to an enumeration is `TKind*`. A unit built by an `npas` whose arrays of an enumeration are arrays of its integer declares them so (`byte[]?`).

   **`ByteBool`, `WordBool` and `LongBool`** are structs of the run-time library (`NativePascal.System.ByteBool`), each with two implicit conversions, to and from `bool`, which call the unit's own functions, so that each means what a Pascal assignment means: C#'s `true` is stored as Pascal stores `True` (all ones, -1), and any value but 0 is true (a `ByteBool` of 1 included). C# uses one as a `bool`: `if (flag)`, `!flag`, `&&`, `||`, and `==` and `!=` of two are `bool`'s after the conversions (a `ByteBool` of 1 equals one of -1, as Pascal compares them); `ToString()`, an interpolated hole and `Console.WriteLine` write `True` or `False`; `default` and a new array's elements are `False`. It passes as its integer of 1, 2 or 4 bytes, never converted: a value, a result, `ref`, `out`, a record's field, an array's element (`ByteBool[]?`, the unit's array type) and a pointer. A box of one is a `ByteBool` (`is ByteBool`), and `Equals` of two compares their bits, as .NET compares a struct's. C# has no conversion between one and its integer; Pascal's `ByteBool(B)`, which keeps the bits, is Pascal's. A default of `True` leaves the parameter without its default, and a unit's constant of `True` is refused where it is used (`NCP1010`), since C# has no constant of a struct; one of `False` is `default`. All of this needs a unit built by an `npas` whose `System` declares the three; one built before declares `sbyte`, `short` and `int`.
3. **Parameters.** A `var` parameter is `ref`, `out` is `out`, a `const` record that Pascal passes by address is `in`, and a default is C#'s default of the parameter (an enumeration's as a cast of its integer). A routine is called by the function the unit's code defines, with the arguments its declarations give: a record's method with the record's address first, as a C# struct's method takes `this`, so nothing stands between the two languages.
4. **Classes.** A unit's class is a C# class of its name, its base its ancestor's; `TObject` (`NativePascal.System.TObject`) derives from `object`, so a Pascal object is an `object`, converted, tested, cast and kept as any class's. Its public and protected fields, of their types, and its methods are a C# class's: a virtual method `virtual`, an override `override`, an abstract one `virtual` (calling it raises Pascal's `EAbstractError`), a static method `static`; `TObject`'s `ToString()` and `GetHashCode()` override `object`'s, and its `Equals(TObject)` is an overload beside `object`'s `Equals(object)`. `new` of one of its constructors calls the constructor's maker in the unit's code, which makes the object, runs the constructor and `AfterConstruction`, and destroys the object where either raises. A constructor the class inherits has a maker only in a unit built by an `npas` that makes inherited constructors' makers: without one, `new` of it is refused (`NCP1010`), and a C# constructor may still chain to it. Its destructor (`Destroy`) is declared, and refused where it is called.
5. **Objects' lifetimes.** A class's objects are not counted, in either language: whoever makes one frees it, once, in either language, and a reference kept after that is dangling. `obj.Free()` is `TObject`'s `Free`: `BeforeDestruction`, `Destroy` through the object's class, then its memory and its counted fields, a C# class's included. `Object.Free`, `Object.FreeAndNil` and `using` reach the same `Free` through any C# type of the object, `object` and a type parameter's included (4.2, item 3), where the run-time library's `TObject` names it as its root's `Free` role. An interface's references are counted through its `_AddRef` and `_Release`, so a `TInterfacedObject` is destroyed when the last reference goes, C#'s or Pascal's; `Free` of an interface's reference is refused (`NCP1010`), as Delphi frees such an object by its count.
6. **Deriving.** A C# class may derive from any Pascal class of a unit's interface, the run-time library's among them: its fields follow the Pascal class's, and its overrides of virtual methods are what Pascal's calls through the object reach. Its constructor chains to a Pascal constructor (`: base(2.0)`), whose function runs on the object as Pascal's `inherited Create` does. Its `~C()` overrides `TObject.Destroy`: its body, then its base's destructor, run by `Free`, by Pascal's `Free` and by an interface's last `_Release`. A method that overrides `Destroy` by name, a call of `Destroy()`, and a member that overrides or implements what C# cannot use (`IInterface.QueryInterface`) are refused (`NCP1010`). What Pascal's code sees of such a class is item 11.
7. **Interfaces.** A unit's interface is a C# interface, under `IInterface` (`NativePascal.System.IInterface`), its GUID `[Guid("…")]` where the unit's declarations carry it. A C# class implements one by deriving from a Pascal class that implements `IInterface` (`TInterfacedObject`) and listing it: its own methods implement the interface's methods, and its base's implementations stand for the rest. Pascal's code calls them through the interface as it calls its own objects'.
8. **What C# cannot use** is declared, and every use of it is refused with `NCP1010`, which says why: what only Pascal can use (a set, a static array, a variant or packed record, a routine of an open-array parameter, a byte or short string, a `Variant`, a file, `Currency`, `Comp`, `Real48`, a record with `Initialize`, `Finalize` or `Assign` operators, a class reference and a class method), and, not yet, a unit's procedural types, method pointers and `reference to` types, every member that takes or gives one, a class's properties and events, a record's property read or written through a field or with an index specifier, and a class or an interface whose ancestor is in a unit the build does not have. A program's own declaration of such a name is its own.
9. **Starting and ending.** Each unit's initialization runs as the program starts, before the program's static initializers, the units in the order they use each other; its finalization runs after `Main`, in the reverse order. In a DLL, they run as it is loaded and as it is unloaded.
10. **Output.** Pascal's `Write` and `WriteLn` write their text when each statement ends, and `Console` at each call, so their lines come out in the order the program writes them, with no `Flush(Output)`.
11. **What Pascal sees of a C# class.** A C# class derived from a Pascal class is, to Pascal's code, a class as its own are: `ClassName`, `ClassType`, `ClassParent` and `InstanceSize` of its object answer for the C# class (`Circle`, its own size), and `as`, `Supports` and `QueryInterface` find the Pascal interfaces it lists by their GUIDs. A Pascal class reference of it (`TShapeClass(Obj.ClassType).Create(5)`) makes an object of the C# class: each virtual constructor of its Pascal ancestors runs the class's public constructor of the same parameters, with its field initializers and its body, as `new` does. Its parameters are the same when they are as many, each of the type C#'s declarations give the Pascal parameter (nullable annotations aside), and passed alike (`ref` for `var`, `out` for `out`, `in` for a `const` passed by address, by value otherwise), as an override's are; their names, defaults and `params` do not matter. Where the class has no such constructor, is abstract, or the virtual constructor is one C# cannot use, the call raises `NotSupportedException`, which names the class and the virtual constructor (`'Square' cannot be made by the virtual constructor 'Shapes.TShape.Create(int)': it has no public constructor of its parameters`), after the object made is destroyed as one whose constructor raises (`BeforeDestruction`, `Destroy` with its `~C()`). A C# class derived from another C# class answers for its own constructors, never its base's. A constructor that is not virtual, `TObject.Create` among them, called through a class reference of a C# class runs the class's public constructor of the same parameters as well, with its field initializers and its body, in the Pascal constructor's place; here the parameters are the same when the compiled code's are (HNIR's types and passing: `int` for `Integer`, `ref` for `var`), and two public constructors whose parameters are the same there are not taken. Where none is, the class has no public constructor or is abstract, the call raises `NotSupportedException` naming the class (`Natively, an object of type 'Ring' cannot be made through a class reference by a constructor that is not virtual: its class is abstract or has no public constructor of the parameters ()`), and the object is freed, no constructor having run on it. A C# class derived from another answers by its own constructors here too. All of this needs units built by an `npas` of the object model (any unit of HNIR's format 29 or later, built for the compiler's own format, now 30: one of another format is refused for its format).
12. **Class references of Pascal's classes.** A `ClassRef<TShape>` (16.1) of a unit's class holds the class's handle, the one a Pascal `class of TShape` holds, of a Pascal class or of a C# class derived from one, and `Create` runs the class's virtual constructors through it: Pascal's own, a Pascal override, and the C# class's answer of item 11 (`ClassRef<TShape>.Of<TPolygon>().Create(5)` runs `TPolygon.Create`). The virtual constructors C# can call so are those of its declarations whose parameters it can use, by value. Its `Type` is the class's, its name Pascal's `ClassName` (`TPolygon`), and `BaseType` and `IsSubclassOf` walk Pascal's ancestors (9.1). A Pascal member that takes or gives a class reference, and a class method, stay refused (`NCP1010`) until the unit's declarations give them in a form C# can use.
13. **Exceptions across languages.** In a mixed C#+Pascal program — both within one image and across DLL boundaries (`--shared-core`, `ncs --target library`, `npas --target library`) — Pascal's `System.SysUtils.Exception` and C#'s `System.Exception` unify into one class following one lifetime protocol (`ExceptionLifetime`), keeping both languages' members (`Message`, `InnerException`, `StackTrace`, `ToString()`, `GetBaseException()`, and Pascal's constructors; within one image, Pascal's `HelpContext` too). In C#'s view, `System.SysUtils.Exception` derives from `System.Exception`, so `catch (Exception e)` and `catch (EMyPascalError e)` catch Pascal exceptions (and `throw new EMyPascalError(...)` throws them) without `CS0155`, `Object.AcquireException(e)` acquires them, and cross-language `finally` and `throw;` preserve identity with zero leaks. Shared built-in failure classes unify onto C#'s parent chain (`EInvalidCast` with `InvalidCastException`, `EDivByZero` with `DivideByZeroException`, `EIntOverflow` with `OverflowException`, `ERangeError` with `IndexOutOfRangeException`, `EAccessViolation` with `NullReferenceException`, `EArgumentOutOfRangeException` with `ArgumentOutOfRangeException`, and companion shared `System` exception classes), so failures raised in either language are caught by the other's name and base classes (`ArithmeticException`, `SystemException`). A Pascal `raise` of a non-`Exception` object (`raise TObject.Create`) skips `catch (Exception)` and is caught and freed cleanly (running `TObject.Destroy`) by C#'s bare `catch { }`, both within one image and across DLL boundaries.
14. **Not yet:** a unit's generic types and routines, which its declarations do not hold, are not seen.

`Environment.Exit` runs the program's module finalizers that have not begun before it ends the process, as Pascal's `Halt` does, so each Pascal unit runs its finalization: a C# program alone has none, so it ends at once as before. Pascal's `Halt` ends a C# program the same way, and so does an exception that escapes `Main`.

### 16.8 C# libraries used from Pascal

A Native C# library built with `ncs --emit-nlib` (and the native core, `NativeCore.nlib`) carries neutral declarations and complete platform code, including the core's whole-program functions it defines (`Module.WholeProgram`), so a Native Pascal program, unit or library (`npas`) binds its declarations and joins its code without running the C# frontend (the [ncs User Manual](NCS-User-Manual.md), 4.3, "A C# library used from Pascal"; the [Native Pascal Language Reference](pascal/Native-Pascal-Language-Reference.md), section 13, point 8):

1. **Namespaces and modules.** Each C# namespace is seen in Pascal as a unit of its name; where a Pascal unit of the build has that name (`System`, `System.Math`, `System.Threading`), Pascal's unit wins and C#'s namespace is reached with its module's name in front (`NativeCore` for the core, the name `npas --reference NAME=` gives a library, else its manifest's). Two C# libraries of one name from two modules keep their types and code apart under their modules' prefixes, as in C# (16.5, rule 5).
2. **Types and values.** Primitives, `string`, dynamic arrays (`T[]` as `TArray<T>`, with Pascal's empty string and array reaching C# as `null`), enumerations (of underlying types Pascal supports), structs (public fields, constructors, methods, operators, properties, static members; usable as locals, parameters, results and fields of Pascal classes), classes, interfaces and `object` cross directly. `object` is HNIR's object slot: Pascal class objects, C# class objects, strings, arrays and boxed Pascal primitives, enumerations and records convert to it.
3. **Classes, inheritance and destruction.** Pascal constructs C# objects with `Create` (running field initializers and C# constructors, freeing the object if construction throws), calls instance, virtual, static methods, properties and fields, reads class descriptor services (`ClassName`, `ClassType`, `ClassParent`, `InstanceSize`, `InheritsFrom`, `is`, `as`), and frees them with `Free` (running `~C()` derived to base). A Pascal class may derive from a non-sealed C# class, overriding its virtual and abstract methods (reached by virtual calls from C# code), placing its fields after the C# base's, chaining its constructor once to a C# base constructor, and running its `Destroy` before `~C()` when freed from Pascal or from C# (`Object.Free`, `using` after `Dispose`). A C# program may in turn use a Pascal unit's `.nlib` whose class derives from a C# library's class (`new` through its maker, overrides reached through the C# base, freed by `Object.Free` and `using`). An abstract C# class with an `internal abstract` or `private protected abstract` member that no class between it and the declaring class overrides is marked `Sealed` in its declarations so external Pascal code cannot derive from it (`E2353`) or construct it (`NP0007`).
4. **Interfaces and `[Guid]`.** A C# interface crosses without `IInterface` and is counted by HNIR's rule (class objects are uncounted). A Pascal class implements a C# interface directly without `_AddRef`, `_Release` or `QueryInterface`, and C# code calls it through the interface as any C# object. Placing `[Guid("…")]` (`System.Runtime.InteropServices.GuidAttribute`) on a non-COM C# interface records its GUID in its declarations and descriptor so Pascal's `Supports` and `GetInterface` find it in classes that list it; C# does not read that GUID natively.
5. **Initialization, finalization and exceptions.** In a Pascal program joining C# or linking against `NativeCore.dll` and C# or Pascal library DLLs (`npas --shared-core`, `npas --target library`), each C# library's static initializers and each Pascal library DLL's `initialization` run at start in dependency order (after Pascal units it was built against, before Pascal units that use it), `Environment.Exit` and exit run finalizers (including library DLL `__nc_library_stop` in reverse order), and C#'s `System.Exception` and Pascal's `System.SysUtils.Exception` unify into one class following one lifetime protocol (`ExceptionLifetime`). Pascal catches C# exceptions by `on E: Exception`, by specific C# exception class (`on E: MyCsError`), and by bare `except`/`else`, reads `E.Message`, `E.InnerException`, `E.BaseException`, and `E.StackTrace`, raises and subclasses C# exceptions, re-raises with `raise;`, and acquires/releases with `AcquireExceptionObject`/`ReleaseExceptionObject` with zero leaks. Shared built-in failure classes unify onto C#'s parent chain (`SystemException`, `ArithmeticException`, `ArgumentException`), so failures raised in C# are caught by Pascal's matching classes (`EInvalidCast`, `EDivByZero`, `EIntOverflow`, `ERangeError`, `EAccessViolation`, `EArgumentOutOfRangeException`, `Exception`) and vice versa — within one image and across DLL boundaries.
6. **Not usable from Pascal (`NP0007`).** `ref struct` types and members using them, delegate types and events (until procedural types cross), nullable value types (`T?`), multidimensional arrays, function pointers, `ref` returns, `long`/`ulong` enums, `[ComImport]` interfaces, static abstract interface members, parameterless struct constructors, two names differing only in case in one scope, writing `readonly` fields, pointer/class-reference/procedural/file type arguments to C# generics, C# generic constraint violations, overrides of C# generic virtual methods, and implementing C# interfaces with generic methods.

---

## 17. Platform guarantees

1. A compiled program needs no .NET, CLR, JIT, garbage collector or Roslyn binaries (Plan invariant 1).
2. Destruction is deterministic: a class object's destructor chain runs exactly when the program frees it (by `Free`, `FreeAndNil`, `using`, or a failed construction or initializer), and at no other time.
3. A counted object is freed when its last reference goes, on every path out of a scope, normal or exceptional.
4. Reference counts are atomic; allocation is the process heap's, which Windows serializes.
5. Member access, calls and element access through a null reference throw `NullReferenceException`; array and string indexing are bounds checked; integer division by zero throws; `checked` arithmetic and conversions throw `OverflowException`; casts and covariant array stores are checked. Arithmetic is unchecked by default, as in C#.
6. Exception handling is Windows x64's structured exception handling: filters run in the first pass, and every `finally` and compiler-inserted cleanup runs on the way out of an exception (but not when the process ends as 6.4 describes).
7. Nothing moves objects: an address taken stays valid while the object lives.
8. Formatting, parsing and case mapping follow the provider's culture, the current culture's for none, which is the user's as on .NET unless `Cultures.CurrentIsUsers` makes it the invariant culture (14.3).

---

## 18. Undefined behaviour

A build without `--trace` does not detect these. A build with `--trace` (User Manual) is the debug mode that catches double frees and uses after free (the user's decision of 2026-11-16, NC-003.1 as amended): it reports, where it happens, before the object is read, a field access, a method call (virtual or not) or an interface call on a freed class object (item 1; for item 6, the first such use the delegate's method makes of its target), a second free, inside a region too (item 2), a release of an `object` slot that holds a freed class object (item 3), and a retain or release of a freed counted object, and the program ends with exit code `0xDF`. Items 4, 5, 7 and 8 it reports only where they come to one of these (a `using` variable kept past its scope and used, item 8, is a use of a freed object), and a use that only copies or compares a freed object's reference it does not see.

1. Using a class object after it was freed, through any reference: a variable, a field, an `object` or interface slot, a delegate's target, a closure, a `WeakReference<T>`.
2. Freeing a class object twice. It typically shows later as heap corruption (exit code `0xC0000374`) in an unrelated allocation.
3. Freeing a class object while an `object` slot that will later be released still refers to it (5.4).
4. Freeing an object the core or the runtime keeps: an exception inside the clause that holds it (6.2), `Task.CompletedTask`, the shared instances of 4.6, rule 5, a `Thread` that has not ended.
5. Reading and replacing a counted reference shared by threads without a lock (12.4).
6. Calling a delegate whose class-object target was freed.
7. Reading or writing memory through an invalid pointer, a null pointer included, or after the memory it points into is freed; a span over a pointer outliving its memory.
8. Returning or keeping a `using` variable past its scope and then using it (4.5).

A race on a value that is not a counted reference (an `int` field, say) is not undefined behaviour: as on .NET, a racing read reads some value written (12.2).

---

## 19. Known defects

Where the compiler contradicts a decision or the rule of 2.1. None is known (2026-11-05, with the Stage 0 compiler): the escape warning for `using` variables (4.5, rule 7) and the freeing of exceptions that a `finally` replaces or a filter raises (6.2), the two observed on 2026-11-04, are implemented.

---

## 20. Summary of differences

| Area | .NET C# | Native C# | Section |
|---|---|---|---|
| Class objects | reclaimed by the garbage collector | freed explicitly with `Free`, `FreeAndNil` or `using`; never freed otherwise | 4.1, 4.2 |
| `~C()` | finalizer, run by the collector at an unspecified time | destructor, run when the object is freed; an escaping exception fails fast | 4.3 |
| Failed construction or initializer | the collector reclaims the object | the partial object's destructors run and it is freed | 4.4 |
| `using` | disposes an `IDisposable` | disposes, then frees a class object; `IDisposable` not required | 4.5 |
| Strings, arrays, boxes, delegates, closures | collected | reference counted; cycles leak | 5 |
| `object` slots | keep any object alive | keep counted objects alive, not class objects | 5.2, 5.4 |
| String hash, `HashCode` | randomized per process | the same in every run | 5.5, 14.3 |
| String as an interface | the string itself; implements its interfaces | the string itself; implements those the core defines (`IEnumerable<char>`, `IComparable<string>`, `IEquatable<string>`, …) | 5.5 |
| Array covariance | to any reference element type | not to arrays of interface types, but for type tests, where a conversion is then refused at run time | 5.6 |
| Delegate equality | equal methods, targets and types; C# caches delegates of static methods and of lambdas without captures | equal methods and targets, of any delegate types; each conversion makes a delegate | 5.7 |
| Struct method as delegate | calls on the box, changes kept | calls on a copy, changes lost | 5.7 |
| Exception lifetime | collected | freed when handling ends; `AcquireException` to keep | 6.2 |
| Stack traces | methods, files and lines | methods, files and lines with the PDB beside the program (`-g`), else modules and offsets; inlined calls are frames; `throw e;` keeps them | 6.1, 6.3 |
| Static initializer exception | wrapped in `TypeInitializationException` | not wrapped | 6.3 |
| Hardware faults | an access violation near address zero is a catchable `NullReferenceException` | the same, but what the faulting method owns outside a `try` that could see it leaks; a call through a null function pointer is one too, where .NET ends the process; any other fault ends the process, no `catch` or `finally` running | 6.4 |
| Static initialization | at a type's first use | at start, in source order; first use with `--first-use` | 7 |
| Generics | instantiated at run time as needed | specialized at compile time; no run-time instantiation; `NCP2002` for unbounded recursion | 8 |
| Reflection | full | names, structure, assembly attributes, fields of program types | 9 |
| `dynamic`, expression trees, `Reflection.Emit` | available | not available | 9.3 |
| Weak references | cleared by the collector | hold their targets strongly | 10 |
| Anonymous types | classes | structs; each conversion to `object` is a new box | 3.1 |
| Enum boxes | implement `IComparable`, `IFormattable`, … | implement `IComparable`, `IFormattable` and `ISpanFormattable`, as .NET's | 11.3 |
| Shared counted references across threads | safe | read and replaced under a lock | 12.4 |
| Tasks | collected | counted; a cycle through a task that never completes is not freed | 12.6 |
| Synchronization context | per application model | none; `ConfigureAwait(bool)` changes nothing | 12.5 |
| `unsafe` | needs `AllowUnsafeBlocks` | always allowed | 13.1 |
| Function pointer calls | supported | of integers, floats, `bool`s (one byte) and pointers | 13.2 |
| `[LibraryImport]` | any marshalling | integers, floats, pointers, enums, UTF-8 strings, arrays, `out` | 13.3 |
| `[DllImport]` | any marshalling | as `[LibraryImport]`, without strings, with COM references and `ref`, `in` and `out` of unmanaged types | 13.3 |
| COM interfaces | runtime-callable wrappers, released by the collector; a program's objects kept alive by COM | one pointer, counted by `AddRef` and `Release` at once; a program's objects not counted by COM | 13.5 |
| Culture | the user's; every culture's data from ICU | the user's; every culture's data from Windows' `icu.dll` as .NET reads it; .NET's calendars | 14.3 |
| .NET library | all of it | the core's re-implementation; anything else does not compile | 14 |

---

## Appendix A. Sources

- Decision records: [NC-001](decisions/NC-001-native-classes.md), [NC-002](decisions/NC-002-explicit-destruction.md) and its [amendment](decisions/NC-002-amendment-using-frees.md), [NC-003](decisions/NC-003-construction-and-destruction.md), [NC-003.1](decisions/NC-003.1-debug-allocation-registry.md), [NC-004](decisions/NC-004-native-types-and-abi.md) and its [amendment](decisions/NC-004-amendment-common-object-header.md), [NC-005](decisions/NC-005-generic-specialization.md), [NC-006](decisions/NC-006-native-exceptions.md), [NC-007 Rev. 2](decisions/NC-007-rev2-object-model.md).
- Drafts: [strings and lifetime](architecture/strings-and-lifetime-v1-draft.md), [exception lifetime](architecture/exception-lifetime-v1-draft.md), [generics](architecture/generics-v1-draft.md), [enumerables](architecture/enumerables-v1-draft.md), [threads and async](architecture/threads-and-async-v1-draft.md), [type model](architecture/type-model-v1-draft.md).
- [The Plan](NativeCSharp-Comprehensive-Implementation-Plan.md), §3.2 (deliberate differences), §4 (object model), §4.7 (`using`), §4.8 (lifetime risks).
- [Language compatibility matrix](conformance/language-compatibility-matrix.md).
- `src\frontends\csharp\NativeCSharp.Frontend\implementation.md`, `src\frontends\csharp\NativeCSharp.Helpers\implementation.md`, `runtime\NativeCore\README.md`.
- The user's answers recorded in `DONE.md` (M7: Static Initialization; M8: Freeing Handled Exceptions; M3: String Formatting and Culture; M3: Weak References; M9: Type Identity; M9: Reflection and Attributes; M3: Array Covariance and System.Array; M6: Binder: String Members; M6: Binder: Query Expressions) and the open questions in `TO-DO.md` (Async and Await; Async and Await II).
