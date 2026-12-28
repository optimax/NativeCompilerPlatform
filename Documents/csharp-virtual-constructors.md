# Virtual Constructors and Class References in Native C#

A discussion of 2026-11-15: what Delphi's virtual constructors and `class of` are, why C# has no equivalent, and how Native C# could offer one. It proposes; it decides nothing. The work is TO-DO "Native C#: Virtual Constructors and Class References Through an Attribute and a Library Type".

## 1. What Delphi has

Delphi lets a program hold a *kind* of object in a variable and ask it to make an instance:

```pascal
type
  TToyClass = class of TToy;      // a class reference: holds TToy or any descendant

var
  Kind: TToyClass;
  T: TToy;
begin
  Kind := TRobot;                 // chosen at run time
  T := Kind.Create;               // makes a TRobot
end;
```

`Create` is declared `virtual` in `TToy` and `override` in each descendant, so `Kind.Create` runs the constructor of the class the reference holds, not `TToy`'s. A routine written before `TRobot` existed can still make a `TRobot` correctly.

The VCL depends on this. Loading a form's `.dfm` reads class names, finds each class reference, and calls its virtual constructor, so the loader builds components it has never heard of.

## 2. Why C# does not have it

- In C#, a class is not a value with methods of its own. There is no `class of`. `typeof(Robot)` gives a `System.Type`, which describes the class but cannot be called as a constructor.
- A C# constructor belongs to exactly one type and is never virtual. `new Robot()` is decided at compile time.

C# reaches the same effect indirectly:

| Means | Example | Limit |
|---|---|---|
| Reflection | `Activator.CreateInstance(typeof(Robot))` | Slow, and checked only at run time |
| A factory delegate | `Func<Toy> make = () => new Robot();` | Each kind needs its factory written and passed |
| A generic constraint | `T Make<T>() where T : Toy, new()` | The type must be known at compile time, with a parameterless constructor only |

## 3. What the platform already has

The object model (`Documents\architecture\object-model-v1-draft.md`) gives every class, in either language, what Delphi's needs:

- **A class handle.** Every class's descriptor is its class reference (section 4). HNIR has a class handle type, `class(C)`.
- **Virtual constructors in the VMT.** `Function.Constructs` marks a virtual function that constructs. Its slot is in the VMT as Delphi's is (section 4.5).
- **Making an object through a handle.** HNIR's `NewThrough` allocates through the class side's allocator, then runs the constructor through the VMT when it is virtual.
- **C# classes derived from Pascal ones** already override Pascal's virtual constructors (part 3, built).
- **C#'s view of class references, class methods and virtual constructors** is part 4. Until then, the C# frontend refuses them with NCP1010.

So the run-time machinery exists. The open question is how C# source reaches it.

## 4. Option 1: extend C#'s syntax

The compiler is built from Roslyn's source, so the grammar and binder can be changed:

```csharp
class Toy { public virtual Toy() { } }
class Robot : Toy { public override Robot() { /* fit batteries */ } }

classof<Toy> kind = typeof(Robot);   // or: Toy.Class kind = Robot.Class;
Toy t = new kind();                  // makes a Robot, runs Robot's constructor
```

The mapping is direct: `classof<T>` is `class(T)`, a virtual constructor is a `Constructs` function, and `new kind(...)` is `NewThrough`.

Costs:

1. **It breaks "Native C# stays C#"** (`Documents\DevTools-Project-Goals.md`). Microsoft's compiler, Visual Studio and Rider would reject such code. It would have to be opt-in, for example a compiler switch, a `#pragma` or a file extension of its own.
2. **A fork of the language to maintain.** Every Roslyn upgrade means merging changes to the parser, the binder and the symbol model again.
3. **Rules to settle.** These include `readonly` fields, `required` members, chaining (`: base(...)`) from an override, and structs (none).
4. **Two goals pull against each other**: "Native C# stays C#" and cross-language use. Choosing between them is the user's decision.

## 5. Option 2: an attribute and a library type (recommended)

The same model in standard C#, which the native compiler recognizes:

```csharp
class Toy { [VirtualConstructor] public Toy() { } }
class Robot : Toy { [VirtualConstructor] public Robot() { /* fit batteries */ } }

ClassRef<Toy> kind = ClassRef.Of<Robot>();   // a library type, not a keyword
Toy t = kind.Create();                        // makes a Robot
```

- **`[VirtualConstructor]`** on a constructor makes it a `Constructs` function with a VMT slot. A descendant's constructor with the same parameters overrides it, as part 3 already does for C# classes derived from Pascal ones.
- **`ClassRef<T>`** is a struct wrapping a class handle `class(T)`. Its operations:
  - `ClassRef.Of<U>()`, where `U : T`;
  - `Create(...)`, lowered to `NewThrough`;
  - the conversions to and from Pascal's class references across a `.nlib`;
  - `Type`, giving the `RuntimeType`.
- **Everywhere else**, Microsoft's compiler accepts the code. On .NET, `ClassRef<T>` falls back to reflection. The native compiler lowers it directly, with no reflection.
- **Pascal and C# meet**: a Pascal `class of TToy` and a C# `ClassRef<Toy>` are the same handle, so either language can make the other's objects through it.

Questions for the design:

- How `Create`'s arguments are typed: generic overloads `Create<A1, ...>(...)`, matched against the virtual constructors at compile time, with a refusal where none matches.
- What a constructor that is not virtual does through a handle. This is the same choice as TO-DO "Platform: A Constructor That Is Not Virtual, Called Through a Handle of a C# Class".
- Where the attribute and `ClassRef<T>` live: in the native core, under a namespace of the platform's.

**Status: built** with the object model's part 4 (`architecture/object-model-v1-draft.md`, section 6.3; commit `dc857096`), as follows.

- **Where they live**: in the helper library both stages compile, `NativeCSharp.Helpers` (`ClassReferences.cs`), in namespace `System`, as `Free`, `NativeRegions` and `NativeDiagnostics` are, so that Microsoft's compiler and .NET run the same program; the native core supplies what the lowering calls (`RuntimeType.OfHandle`).
- **`Create`'s arguments**: generic overloads `Create()` to `Create<A1, …, A6>(…)`, matched against the virtual constructors of `T` at compile time by the arguments' types, each by value; NC0001 where none matches. On .NET the library throws `NotSupportedException` there instead, at run time.
- **The sample above is not C#**: a `ClassRef<Robot>` does not convert to a `ClassRef<Toy>`, since C# has no generic conversion operator. The built form is `ClassRef<Toy> kind = ClassRef<Toy>.Of<Robot>();`, and `ClassRef<Toy>.Of(robots)` widens a `ClassRef<Robot>`; `ClassRef.Of<Robot>()` gives a `ClassRef<Robot>`.
- **A constructor that is not virtual** through a handle of a C# class runs the class's public constructor of the same parameters, or raises `NotSupportedException` naming the class (TO-DO "Platform: A Constructor That Is Not Virtual, Called Through a Handle of a C# Class"; `Documents/architecture/object-model-v1-draft.md`, section 6.4). `ClassRef<T>.Create` still takes virtual constructors only.
- **Across a `.nlib`**: a `ClassRef<TShape>` of a Pascal class is Pascal's handle, and `Create` runs Pascal's virtual constructors; a Pascal member that takes or gives a `class of` stays NCP1010 until the Pascal declarations give its type as `class(C)` (the object model draft, section 6.3).

## 6. Recommendation

Start with option 2. It keeps C# valid C#, needs no change to Roslyn's language, and reaches the machinery the object model already has. It belongs with the object model's part 4. Consider option 1, behind a switch, only if option 2 proves too clumsy in practice.
