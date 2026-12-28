// HNIR: the language-neutral, typed, structured IR that every frontend produces and the backend consumes
// (Plan §8A.3, §8A.4; Documents/architecture/frontend-contract-v1-draft.md). This first schema covers what M2A and
// M4 need: classes, structs and interfaces; functions with locals; structured statements with exception regions;
// calls, object creation, explicit Free (NC-002), fields, RC strings and arrays. Lifetime effects of RC values stay
// implicit here; LNIR makes them explicit retain/release operations.
using System.Collections.Immutable;

namespace NativeCompiler.Hnir;

public readonly record struct ContractVersion(int Major, int Minor)
{
    public override string ToString() => $"{Major}.{Minor}";
}

/// <summary>A source location: document and character range, as the frontend reports it.</summary>
public readonly record struct SourceSpan(string Document, int Start, int Length);

/// <summary>
/// The empty array of an element type, one for the whole process: what the model's records hold for none (their defaults, what
/// HnirBinary's reader reads for an empty array) and the passes make of nothing. Natively each `[]` is an array of its own on the
/// heap, and the records' defaults made one for every record (TO-DO "Self-Hosting: The Compiler's Own Allocations"); on the CLR
/// `[]` is ImmutableArray's own empty array already. Its initializer runs at the start, or on first use outside any region.
/// </summary>
public static class Empty<T>
{
    public static readonly ImmutableArray<T> Array = [];
}

public enum PrimitiveKind { Bool, Char, I8, I16, I32, I64, U8, U16, U32, U64, F32, F64, NInt, NUInt }

/// <summary>A canonical runtime type (Documents/architecture/type-model-v1-draft.md; the kinds are the object ABI's, Documents/architecture/object-abi-v1-draft.md, section 3).</summary>
public abstract record HType
{
    public static readonly HType Void = new VoidType();
    public static readonly HType Null = new NullType();
    public static readonly HType String = new StringType();
    public static readonly HType Object = new ObjectType();
    public static readonly HType Bool = new PrimitiveType(PrimitiveKind.Bool);
    /// <summary>A UTF-16 code unit: unsigned, 16 bits.</summary>
    public static readonly HType Char = new PrimitiveType(PrimitiveKind.Char);
    public static readonly HType I8 = new PrimitiveType(PrimitiveKind.I8);
    public static readonly HType U8 = new PrimitiveType(PrimitiveKind.U8);
    public static readonly HType I16 = new PrimitiveType(PrimitiveKind.I16);
    public static readonly HType U16 = new PrimitiveType(PrimitiveKind.U16);
    public static readonly HType I32 = new PrimitiveType(PrimitiveKind.I32);
    public static readonly HType U32 = new PrimitiveType(PrimitiveKind.U32);
    public static readonly HType U64 = new PrimitiveType(PrimitiveKind.U64);
    public static readonly HType F32 = new PrimitiveType(PrimitiveKind.F32);
    public static readonly HType I64 = new PrimitiveType(PrimitiveKind.I64);
    public static readonly HType F64 = new PrimitiveType(PrimitiveKind.F64);

    /// <summary>
    /// The primitive types by kind, one object each, which HnirBinary's reader gives for every primitive type it reads: natively
    /// each was an object of its own on the heap (TO-DO "Self-Hosting: The Compiler's Own Allocations").
    /// </summary>
    static readonly PrimitiveType[] s_primitives = [(PrimitiveType)Bool, (PrimitiveType)Char, (PrimitiveType)I8, (PrimitiveType)I16,
        (PrimitiveType)I32, (PrimitiveType)I64, (PrimitiveType)U8, (PrimitiveType)U16, (PrimitiveType)U32, (PrimitiveType)U64,
        (PrimitiveType)F32, (PrimitiveType)F64, new PrimitiveType(PrimitiveKind.NInt), new PrimitiveType(PrimitiveKind.NUInt)];

    /// <summary>The primitive type of a kind: the one object of it, or a new one for a number that is no kind.</summary>
    public static PrimitiveType Primitive(PrimitiveKind kind) => (uint)kind < (uint)s_primitives.Length ? s_primitives[(int)kind] : new PrimitiveType(kind);

    /// <summary>True for the types a reference (pointer-sized slot) holds.</summary>
    public bool IsReference => this is ClassType or StringType or ArrayType or ObjectType or InterfaceType or NullType or DelegateType;
    /// <summary>True for the integer kinds, char among them (a UTF-16 code unit).</summary>
    public bool IsInteger => this is PrimitiveType { Kind: not (PrimitiveKind.Bool or PrimitiveKind.F32 or PrimitiveKind.F64) };
    /// <summary>True for the unsigned integer kinds, char among them; they compare, divide, shift and widen without a sign.</summary>
    public bool IsUnsigned => this is PrimitiveType { Kind: PrimitiveKind.U8 or PrimitiveKind.U16 or PrimitiveKind.U32 or PrimitiveKind.U64 or PrimitiveKind.Char or PrimitiveKind.NUInt };
    public bool IsFloating => this is PrimitiveType { Kind: PrimitiveKind.F32 or PrimitiveKind.F64 };
    /// <summary>
    /// True for reference-counted values: strings and arrays, and the object slot, which counts dynamically: a string,
    /// an array or a box in it is retained and released, a native class object is not (Plan §4.2).
    /// </summary>
    public bool IsCounted => this is StringType or ArrayType or ObjectType or DelegateType;
}

public sealed record VoidType : HType { public override string ToString() => "void"; }
/// <summary>The type of the null literal; assignable to every reference type.</summary>
public sealed record NullType : HType { public override string ToString() => "null"; }
public sealed record PrimitiveType(PrimitiveKind Kind) : HType { public override string ToString() => Kind.ToString().ToLowerInvariant(); }
/// <summary>
/// An address of a value of Element (C#'s T*; void* with Element void): not counted, not followed by any lifetime,
/// valid while what it points to is (TO-DO "M8: Pointers").
/// </summary>
public sealed record PointerType(HType Element) : HType { public override string ToString() => Element + "*"; }
/// <summary>
/// Bits bits of elements of a numeric primitive type, operated on together (C#'s Vector64&lt;T&gt;, Vector128&lt;T&gt;,
/// Vector256&lt;T&gt;; TO-DO "M8: SIMD"): as many elements as fit.
/// </summary>
public sealed record VectorType(HType Element, int Bits) : HType
{
    public override string ToString() => $"vector{Bits}<{Element}>";

    /// <summary>The bytes of an element of a primitive type a vector holds; null for any other type.</summary>
    public static int? ElementBytes(HType element, int pointerSize = 8) => element is PrimitiveType p ? p.Kind switch
    {
        PrimitiveKind.I8 or PrimitiveKind.U8 => 1,
        PrimitiveKind.I16 or PrimitiveKind.U16 => 2,
        PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.F32 => 4,
        PrimitiveKind.I64 or PrimitiveKind.U64 or PrimitiveKind.F64 => 8,
        PrimitiveKind.NInt or PrimitiveKind.NUInt => pointerSize,
        _ => null,
    } : null;

    /// <summary>The elements, once the element type is known.</summary>
    public int? Count => CountFor(8);

    /// <summary>The elements for the given target pointer size in bytes (4 or 8).</summary>
    public int? CountFor(int pointerSize) => ElementBytes(Element, pointerSize) is { } bytes ? Bits / 8 / bytes : null;
}
/// <summary>A struct field of Length elements inline (C#'s fixed-size buffer); its address is a pointer to the first.</summary>
public sealed record FixedBufferType(HType Element, int Length) : HType { public override string ToString() => $"{Element}[{Length}]"; }
/// <summary>
/// A reference to a native class object: non-owning, destroyed explicitly (NC-001, NC-002). TypeArguments construct a
/// generic class (`Box<T>[int]`); they are empty for a class that is not generic.
/// </summary>
public sealed record ClassType(string Name) : HType
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
    public bool Equals(ClassType? other) => other is not null && Name == other.Name && TypeArguments.SequenceEqual(other.TypeArguments);
    public override int GetHashCode() => HashCode.Combine(Name, TypeArguments.Length);
    public override string ToString() => Name + Generic.Display(TypeArguments);
}
/// <summary>
/// A class handle (Documents/architecture/object-model-v1-draft.md, section 4.2; capability classes.handles): a reference to a
/// class's descriptor, as Delphi's TClass is to its VMT, written class(C): one word, null or the descriptor of the class or of
/// one derived from it, never counted and never freed. A handle of a class is assignable where a handle of a base is expected;
/// it converts unchecked to a handle of a derived class and to and from void*, and to no class, object or interface type.
/// TypeArguments construct a generic class, as ClassType's do.
/// </summary>
public sealed record ClassHandleType(string Class) : HType
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
    public bool Equals(ClassHandleType? other) => other is not null && Class == other.Class && TypeArguments.SequenceEqual(other.TypeArguments);
    public override int GetHashCode() => HashCode.Combine(Class, TypeArguments.Length);
    public override string ToString() => "class(" + Class + Generic.Display(TypeArguments) + ")";

    /// <summary>The class the handle's type names, as a class type: the type of the objects a NewThrough of it makes.</summary>
    public ClassType Instance => new(Class) { TypeArguments = TypeArguments };
}
public sealed record StructType(string Name) : HType
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
    public bool Equals(StructType? other) => other is not null && Name == other.Name && TypeArguments.SequenceEqual(other.TypeArguments);
    public override int GetHashCode() => HashCode.Combine(Name, TypeArguments.Length);
    public override string ToString() => Name + Generic.Display(TypeArguments);
}
/// <summary>An immutable UTF-16 string, reference counted (NC-004).</summary>
public sealed record StringType : HType { public override string ToString() => "string"; }
/// <summary>
/// An enum, which is its underlying integer type wherever it is a value. It keeps its identity only where the language
/// needs it: as a type argument (`List<T>[Color]`), as an array's element (`Color[]`, whose elements are values: ArrayType.Value),
/// in a box (Box.Enum), and in a type test. Generic.Substitute gives a
/// type parameter's enum argument as its underlying type where a value has the type.
/// </summary>
public sealed record EnumType(string Name, PrimitiveType Underlying) : HType { public override string ToString() => Name; }
/// <summary>
/// A language's type whose HNIR type is another of its types' (Documents/architecture/generics-v1-draft.md, section 12.2):
/// Pascal's `TCount = type Integer`, a subrange, TDateTime, a named dynamic array (`TInts = array of Integer`), named by Name,
/// its identity, over its Underlying type, in the terms of where it is used (`DistinctType(Unit.TMy, T[])` with TypeArguments
/// `[T]` in a template over T, of `TMy<T> = array of T`). It has an EnumType's rules for any underlying type: as a type argument
/// it names its specializations (`TBox<T>[Unit.TCount]`), and the type queries see it (TypeFact, TypeName, Module.TypeInfos);
/// so does an array of it there, at any depth of arrays (`TBox<T>[Unit.TCount[]]`, Pascal's `TBox<TArray<TCount>>`;
/// Generic.SubstituteArgument). Wherever a value has the type, it is its underlying type, an array's element too
/// (Generic.Substitute, Generic.Valued). Only in a module that declares generics.templates; the specialization pass leaves none.
/// </summary>
public sealed record DistinctType(string Name, HType Underlying) : HType
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
    public bool Equals(DistinctType? other) => other is not null && Name == other.Name && Underlying.Equals(other.Underlying) && TypeArguments.SequenceEqual(other.TypeArguments);
    public override int GetHashCode() => HashCode.Combine(Name, TypeArguments.Length);
    public override string ToString() => Name + Generic.Display(TypeArguments);
}
/// <summary>A reference-counted array with shared mutable storage (NC-004).</summary>
public sealed record ArrayType(HType Element) : HType
{
    public override string ToString() => Element + "[]";

    /// <summary>
    /// The type of the elements as values: an enum element's underlying type. The array keeps the enum, its descriptor and tables
    /// the enum's (TO-DO "Native C#: Arrays of Enums Through Non-Generic Interfaces").
    /// </summary>
    public HType Value => Element is EnumType e ? e.Underlying : Element;

    /// <summary>
    /// The kind of an integer element as .NET's arrays are each other's (TO-DO "Native C#: Arrays of Enums Through Non-Generic
    /// Interfaces"): an enum is its underlying type, and the integers of one size, signed or not, are one kind, named by the signed
    /// one (sbyte and byte, short and ushort, int and uint, long and ulong, nint and nuint); null for any other element, char and
    /// bool among them, whose arrays are only themselves.
    /// </summary>
    public PrimitiveType? IntegerKind => Value switch
    {
        PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 } => new PrimitiveType(PrimitiveKind.I8),
        PrimitiveType { Kind: PrimitiveKind.I16 or PrimitiveKind.U16 } => new PrimitiveType(PrimitiveKind.I16),
        PrimitiveType { Kind: PrimitiveKind.I32 or PrimitiveKind.U32 } => new PrimitiveType(PrimitiveKind.I32),
        PrimitiveType { Kind: PrimitiveKind.I64 or PrimitiveKind.U64 } => new PrimitiveType(PrimitiveKind.I64),
        PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.NUInt } => new PrimitiveType(PrimitiveKind.NInt),
        _ => null,
    };

    /// <summary>
    /// The kind of an integer element as a Convert between arrays takes it (Verifier.ElementsAlike): IntegerKind's, but nint's and
    /// nuint's kind is long's, so that an nint[] and a long[] are one array, the same pointer, as Delphi's TArray&lt;NativeInt&gt;
    /// and TArray&lt;Int64&gt; are on Win64, and with them, signed or not as IntegerKind takes them, an nuint[] and a ulong[] (TO-DO
    /// "Platform: nint[] and long[] One Array on the 64-bit Target"). HNIR's nint is 64 bits: the platform has one target, Windows
    /// x64, and no notion of another pointer size, which would have to give HNIR a target and this rule with it. Only the
    /// conversion takes it: C# has no such conversion, and the runtime's tests and casts keep IntegerKind, .NET's, so an array
    /// made as an nint[] is no long[] to them.
    /// </summary>
    public PrimitiveType? ConvertKind => ConvertKindFor(8);

    /// <summary>The integer element kind for array conversion at the given target pointer size (nint/nuint match i64 on 64-bit and i32 on 32-bit).</summary>
    public PrimitiveType? ConvertKindFor(int pointerSize) => IntegerKind switch
    {
        PrimitiveType { Kind: PrimitiveKind.NInt } => HType.Primitive(pointerSize == 4 ? PrimitiveKind.I32 : PrimitiveKind.I64),
        var kind => kind,
    };
}
/// <summary>The polymorphic object slot (NC-007 Rev. 2).</summary>
public sealed record ObjectType : HType { public override string ToString() => "object"; }
/// <summary>An interface reference: object pointer plus dispatch pointer (NC-004, NC-007 Rev. 2).</summary>
public sealed record InterfaceType(string Name) : HType
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
    public bool Equals(InterfaceType? other) => other is not null && Name == other.Name && TypeArguments.SequenceEqual(other.TypeArguments);
    public override int GetHashCode() => HashCode.Combine(Name, TypeArguments.Length);
    public override string ToString() => Name + Generic.Display(TypeArguments);
}
/// <summary>A value type's value or none (C#'s T?): inline, the value and a flag (NC-004); its zero has no value.</summary>
public sealed record NullableType(HType Value) : HType { public override string ToString() => Value + "?"; }
/// <summary>
/// A delegate: a reference-counted object holding a function and its target (NC-004), typed by the function's
/// parameters and result, as C#'s delegate types and Func and Action are. It does not keep its target object alive
/// (TO-DO "M7: Delegates and Lambdas").
/// </summary>
public sealed record DelegateType(ImmutableArray<HType> Parameters, HType Return) : HType
{
    /// <summary>Which parameters are by reference (C#'s ref, out and in); empty when none is.</summary>
    public ImmutableArray<bool> ByRef { get; init; } = Empty<bool>.Array;
    public bool IsByRef(int parameter) => !ByRef.IsDefaultOrEmpty && ByRef[parameter];
    /// <summary>
    /// Which parameters are passed in place where in memory, as a function's (Parameter.InPlaceWhereInMemory; TO-DO-PAS "Platform: A
    /// Delegate Type's const Parameter Passed in Place Where in Memory"; Documents/architecture/generics-v1-draft.md, section 12.10,
    /// item 10): Pascal's `const X: T` of a procedural type, read only by the function the delegate calls; empty when none is, never
    /// with ByRef on one parameter. Capability parameters.in-place-where-in-memory; the specialization pass resolves it where it closes
    /// the type, to ByRef or to a parameter by value, by the function's rule (InPlaceParameters), so that no later stage meets it. Part
    /// of the type, as ByRef is: before the pass a delegate type with it and one without are two types.
    /// </summary>
    public ImmutableArray<bool> InPlaceWhereInMemory { get; init; } = Empty<bool>.Array;
    // A flag beyond the array's end is none: the verifier refuses an array not one for each parameter (NCP0043) and goes on.
    public bool IsInPlace(int parameter) => !InPlaceWhereInMemory.IsDefaultOrEmpty && parameter < InPlaceWhereInMemory.Length && InPlaceWhereInMemory[parameter];
    /// <summary>The calling convention of native code invoked through this delegate type (honored on 32-bit Win32; Default on 64-bit targets).</summary>
    public CallConvention CallingConvention { get; init; }
    public bool Equals(DelegateType? other) => other is not null && Return == other.Return && CallingConvention == other.CallingConvention
        && Parameters.SequenceEqual(other.Parameters)
        && Enumerable.Range(0, Parameters.Length).All(i => IsByRef(i) == other.IsByRef(i) && IsInPlace(i) == other.IsInPlace(i));
    public override int GetHashCode() => HashCode.Combine(Return, Parameters.Length, CallingConvention);
    public override string ToString() =>
        $"delegate{(CallingConvention != CallConvention.Default ? "[" + CallingConvention.ToString().ToLowerInvariant() + "]" : "")}({string.Join(", ", Parameters.Select((p, i) => (IsByRef(i) ? "ref " : "") + (IsInPlace(i) ? "in-place-where-in-memory " : "") + p))}) -> {Return}";

    /// <summary>
    /// Whether a parameter's or the result's type in one delegate's signature passes as the type in another's, the same bits both
    /// ways, by value or by reference: the same type, or nint and long (int on 32-bit), nuint and ulong (uint on 32-bit), and arrays
    /// of them in turn, as Delphi's procedural types over NativeInt and Int64/Integer are one on the target.
    /// </summary>
    public static bool PassesAlike(HType a, HType b, int pointerSize = 8) => a == b
        || a is ArrayType aArray && b is ArrayType bArray && PassesAlike(aArray.Element, bArray.Element, pointerSize)
        || (pointerSize == 4
            ? a is PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.I32 } && b is PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.I32 }
              || a is PrimitiveType { Kind: PrimitiveKind.NUInt or PrimitiveKind.U32 } && b is PrimitiveType { Kind: PrimitiveKind.NUInt or PrimitiveKind.U32 }
            : a is PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.I64 } && b is PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.I64 }
              || a is PrimitiveType { Kind: PrimitiveKind.NUInt or PrimitiveKind.U64 } && b is PrimitiveType { Kind: PrimitiveKind.NUInt or PrimitiveKind.U64 });
}
/// <summary>
/// A type parameter of the generic definition around it (a class's, a struct's, an interface's, a global's, or a
/// function's own), in a template that NativeCompiler.Generics specializes (Documents/architecture/generics-v1-draft.md).
/// </summary>
public sealed record TypeParameterType(string Name) : HType { public override string ToString() => Name; }

/// <summary>C#'s constraints on a type parameter, besides a base class and interfaces.</summary>
[Flags]
public enum TypeParameterConstraints { None = 0, Class = 1, Struct = 2, Unmanaged = 4, NotNull = 8, New = 16 }

/// <summary>A type parameter of a generic definition, with the constraints its type arguments must satisfy.</summary>
public sealed record TypeParameterDef(string Name)
{
    public TypeParameterConstraints Constraints { get; init; }
    /// <summary>A class that a type argument must be or derive from.</summary>
    public HType? BaseClass { get; init; }
    /// <summary>Interfaces that a type argument must implement.</summary>
    public ImmutableArray<HType> Interfaces { get; init; } = Empty<HType>.Array;
    /// <summary>Type parameters in scope that a type argument must convert to: C#'s `where U : T` (TO-DO "M6: Binder: ImmutableArray").</summary>
    public ImmutableArray<string> ConvertsTo { get; init; } = Empty<string>.Array;
    /// <summary>
    /// A generic interface's type parameter's variance (C#'s out and in; TO-DO "M6: Interface Variance"): a reference to
    /// the interface with one reference type argument converts to it with another that the first converts to (out), or
    /// that converts to the first (in).
    /// </summary>
    public TypeParameterVariance Variance { get; init; }
}

public enum TypeParameterVariance { None, Out, In }

public sealed record Field(string Name, HType Type);

public sealed record ClassDef(string Name, string? Base, ImmutableArray<Field> Fields, ImmutableArray<string> Interfaces)
{
    public SourceSpan? Span { get; init; }
    /// <summary>
    /// For each method of each interface the class implements, its bases' included: the function that implements
    /// it, as the frontend's language decides. A conversion to the interface builds its dispatch table from these.
    /// </summary>
    public ImmutableArray<Implementation> Implementations { get; init; } = Empty<Implementation>.Array;
    /// <summary>
    /// The name the class reports at run time, as .NET's Type.ToString() writes it: `Namespace.Outer+Inner`, a generic
    /// definition's with its arity (`Box`1`), an instantiation's with its arguments' (`Box`1[System.Int32]`, which the
    /// specialization pass writes; TO-DO "M6: Binder: Type Reflection"); null for Name itself.
    /// </summary>
    public string? RuntimeName { get; init; }
    /// <summary>A generic class's type parameters; its functions have them in scope.</summary>
    public ImmutableArray<TypeParameterDef> TypeParameters { get; init; } = Empty<TypeParameterDef>.Array;
    /// <summary>The type arguments of a constructed base (`class V : Visitor<bool>`); empty when the base is not generic.</summary>
    public ImmutableArray<HType> BaseTypeArguments { get; init; } = Empty<HType>.Array;
    /// <summary>
    /// The constructed generic interfaces the class implements (`IEquatable<Point>`), in its own terms; the
    /// specialization pass turns each into a name in Interfaces.
    /// </summary>
    public ImmutableArray<InterfaceType> ConstructedInterfaces { get; init; } = Empty<InterfaceType>.Array;
    /// <summary>
    /// For a generic type: the static function, with the type's type parameters, that initializes an instantiation's
    /// static fields. The specialization pass puts each instantiation's in the module's Initializers.
    /// </summary>
    public string? Initializer { get; init; }
    /// <summary>
    /// Its objects are reference counted, as strings are, and never freed explicitly: a count after the descriptor, each
    /// reference retained and released, the last release destroying and freeing the object (C#'s tasks; TO-DO "Async and Await", the user's answer (b) to question 1).
    /// Its base is counted or the root class, the classes derived from it are counted, and the interfaces it implements are.
    /// </summary>
    public bool Counted { get; init; }
    /// <summary>
    /// No class derives from it (C#'s sealed; TO-DO "Native C#: A Sealed Class's Type Test as One Comparison"), which the
    /// verifier holds (NCP0035), so an object is its instance exactly where the object's descriptor is its own: a type test, a
    /// cast or a catch against it compares the descriptor once in every image, a library's and a DLL's among them, where a
    /// class of another image may derive from a class that is not sealed.
    /// </summary>
    public bool Sealed { get; init; }
    /// <summary>
    /// The class's language's type information (Documents/architecture/object-model-v1-draft.md, section 4.2): the name of a
    /// global of the module, whose address the class's descriptor holds in its word -24 (Pascal's TypeInfo record, Delphi's
    /// ClassInfo), which ClassHandleCall's TypeInfo reads; its contents may be set by a data initializer. Null for none.
    /// </summary>
    public string? TypeInfo { get; init; }
    /// <summary>
    /// The class's own message methods (Delphi's dynamic methods by message id), the message table its descriptor's word -40
    /// points to, which ClassHandleCall's Dispatch searches from an object's class up (the draft's section 4.2).
    /// </summary>
    public ImmutableArray<MessageMethod> Messages { get; init; } = Empty<MessageMethod>.Array;
    /// <summary>
    /// The interfaces the class answers by GUID through a function rather than a table of its own (Delphi's implements by a
    /// property of an interface type; the draft's section 4.2), listed after its own interfaces in its interface table by GUID.
    /// </summary>
    public ImmutableArray<InterfaceDelegation> Delegations { get; init; } = Empty<InterfaceDelegation>.Array;
    /// <summary>
    /// Whether only constructors of its own make the class's objects (C#'s rule, that no object is made without its class's
    /// constructor), and which of them a handle makes them by (Documents/architecture/object-model-v1-draft.md, section 4.5; TO-DO
    /// "Platform: A Constructor That Is Not Virtual, Called Through a Handle of a C# Class"): null for Delphi's rule, by which
    /// NewThrough runs a base's constructor that is not virtual on an object of the class as it runs it on the base's. Otherwise
    /// such a NewThrough, through a handle of the class or of a class derived from it that has none itself, runs the one of these
    /// whose parameters are the constructor's, or refuses at run time where none has them (Failure.NotSupported); the table its
    /// descriptor's word -56 points to.
    /// </summary>
    public OwnConstructors? OwnConstructors { get; init; }
    /// <summary>
    /// The slots of the class's tables for interfaces it lists (TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as
    /// Delphi's"): numbers other than 0, which the frontend assigns as its language shares an object's interface pointers
    /// (Delphi's: an interface and a descendant the class lists share one), each table's header holding its own. A reference
    /// converted to a base keeps its table's slot (the tables per derived interface), a COM reference converted to an interface
    /// of the platform's its COM table's, and two interface references compare equal where their objects and their slots are
    /// (Binary's Eq and Ne). A table of an interface the class names none for takes its nearest base's slot for it, else, for
    /// an interface one it names derives from (a frontend's hidden interface over it), that one's, 0 where none names one, as
    /// every table of a language that names none (C#'s), whose references then compare by their objects.
    /// </summary>
    public ImmutableArray<InterfaceSlot> Slots { get; init; } = Empty<InterfaceSlot>.Array;
}

/// <summary>An interface a class lists (ClassDef.Interfaces) and the slot of the class's table for it, not 0 (ClassDef.Slots).</summary>
public sealed record InterfaceSlot(string Interface, int Slot);

/// <summary>
/// The constructors by which a handle makes the objects of a class whose own constructors alone make them (ClassDef.OwnConstructors):
/// constructors of the class (FunctionKind.Constructor), no two of the same parameters (the same types, passed alike, in order),
/// none for a class a handle never makes (C#'s abstract class, or one without a public constructor).
/// </summary>
public sealed record OwnConstructors(ImmutableArray<string> Constructors)
{
    /// <summary>
    /// A constructor's parameters after its receiver, as NewThrough matches a class's own constructors with the constructor it names:
    /// each type as the listing writes it, `ref ` before one passed by reference, joined by ", ".
    /// </summary>
    public static string Signature(ImmutableArray<Parameter> parameters) =>
        string.Join(", ", parameters.Skip(1).Select(p => (p.ByRef ? "ref " : "") + p.Type));
}

/// <summary>
/// A message method of a class (ClassDef.Messages): its message id and its function, an instance or virtual function of the class
/// of the receiver and one parameter, by reference or of a pointer type, returning void, which ClassHandleCall's Dispatch calls with
/// the object and the message's address.
/// </summary>
public sealed record MessageMethod(int Id, string Function);

/// <summary>
/// An interface a class answers by GUID through a getter (ClassDef.Delegations): Getter is a static function of the object (of the
/// class's type) and the address of a variable of the interface (void*), returning bool, which stores the reference where the
/// address points as an assignment does and gives whether it is not null.
/// </summary>
public sealed record InterfaceDelegation(string Interface, string Getter);

/// <summary>
/// The function that implements a method for a class or a struct: an interface's method (an abstract function the
/// interface owns), or for a struct one of the root class's virtual methods (object's), which the struct overrides.
/// </summary>
public sealed record Implementation(string InterfaceMethod, string Function)
{
    /// <summary>For a method of a generic interface: the type arguments of the constructed interface it implements; empty otherwise.</summary>
    public ImmutableArray<HType> InterfaceTypeArguments { get; init; } = Empty<HType>.Array;
    /// <summary>
    /// For a class only: one of the interfaces the class itself lists, the method's interface or one derived from it, whose
    /// table, with the tables of its bases within it, this implementation fills instead of the method's own one, which every
    /// other table takes (TO-DO-PAS "Platform: An Interface's Base Methods Implemented per Derived Interface"): Delphi's method
    /// resolution clauses, `function IBaz.Foo = Foo2` beside `function IFoo.Foo = Foo1` where IBaz derives from IFoo, so that
    /// IBaz's table calls Foo2 for IFoo's method and IFoo's own table Foo1. It follows the method's own implementation, of no
    /// generic interface; null for that one. An interface's retain, release or query implemented via a listed interface counts
    /// that interface's references or answers its COM table's queries (TO-DO "Platform: Retain, Release and Query Taken per
    /// Table via Its Listed Interface"): via an interface that is not COM, its tables' header names the class's pair via it;
    /// via a COM interface the class lists, which takes only those three, its COM table's AddRef, Release and QueryInterface
    /// call them.
    /// </summary>
    public string? Via { get; init; }
}

public sealed record StructDef(string Name, ImmutableArray<Field> Fields)
{
    public SourceSpan? Span { get; init; }
    public ImmutableArray<TypeParameterDef> TypeParameters { get; init; } = Empty<TypeParameterDef>.Array;
    /// <summary>
    /// The interfaces the struct implements. A struct is not converted to one, which would box it; a constrained call
    /// on a struct type argument calls the implementing function on the struct's place.
    /// </summary>
    public ImmutableArray<string> Interfaces { get; init; } = Empty<string>.Array;
    /// <summary>The constructed generic interfaces the struct implements, as for a class.</summary>
    public ImmutableArray<InterfaceType> ConstructedInterfaces { get; init; } = Empty<InterfaceType>.Array;
    /// <summary>The name the struct reports at run time, as a class's (ClassDef.RuntimeName); null for one made of Name (RuntimeNames.Default).</summary>
    public string? RuntimeName { get; init; }
    /// <summary>For each method of each interface, and each of the root class's virtual methods the struct overrides, its function.</summary>
    public ImmutableArray<Implementation> Implementations { get; init; } = Empty<Implementation>.Array;
    /// <summary>
    /// For a generic type: the static function, with the type's type parameters, that initializes an instantiation's
    /// static fields. The specialization pass puts each instantiation's in the module's Initializers.
    /// </summary>
    public string? Initializer { get; init; }
    /// <summary>
    /// For a frontend's struct whose values end by its own code (Pascal's managed records, their class operator Finalize;
    /// TO-DO "Platform: Array Elements Finalized by the Frontend"): the static function, with the type's type parameters,
    /// of one by-reference parameter of the struct that returns void, which ends one value of it whole, its fields' too.
    /// The runtime calls it for each element of an array of the struct when it destroys the array, wherever its last
    /// reference goes, for a box's value, and for a class's field of the struct when it destroys the object, before it
    /// releases their counted parts; the frontend calls it wherever else a value ends (a local, a global). Null for a
    /// struct whose values need nothing more.
    /// </summary>
    public string? Finalizer { get; init; }
    /// <summary>
    /// For a frontend's struct whose values begin by its own code (Pascal's managed records, their class operator Initialize;
    /// Documents/architecture/generics-v1-draft.md, section 12.3; capability generics.type-facts): the static function, with the
    /// type's type parameters, of one by-reference parameter of the struct that returns void, which begins one value whole, its
    /// fields' too, in a place that holds the struct's zero. ValueHook(Initialize) calls it, and the platform calls it for a
    /// class's field of the struct when New or NewThrough makes the object, before its constructor, the mirror of Finalizer's
    /// call when the object is destroyed. The specialization pass makes an instantiation's with it and drops one whose body
    /// comes out empty. Null for none.
    /// </summary>
    public string? ValueInitializer { get; init; }
    /// <summary>
    /// As ValueInitializer, for assignment (Pascal's class operator Assign, or else field by field with its fields' operators):
    /// the static function, with the type's type parameters, of two by-reference parameters of the struct, the target and then
    /// the source, that returns void. ValueHook(Assign) calls it. Null for none.
    /// </summary>
    public string? Assigner { get; init; }
    /// <summary>
    /// For a struct that stands for a reference type and carries its own object (C#'s rectangular arrays, the C# core's Array2D
    /// and ArrayND, whose Self is the array's object; TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters"): the
    /// field, of type object, that is a value's object, null for the struct's default. Where a type argument's value is of
    /// the struct, the specialization pass makes it that object instead of a box: converted to object or to an interface it is
    /// the field's object, a type test of it tests the object, and a constrained call on it is a call on the object; as a type
    /// argument it satisfies `class` and interface constraints, which its object's run-time conversion checks (NCP0022). Null
    /// for other structs.
    /// </summary>
    public string? ObjectField { get; init; }
    /// <summary>
    /// With ObjectField: the static function, with the struct's type parameters, of one object
    /// parameter, that returns the struct whose object it is (the default struct for null), or throws InvalidCastException for
    /// an object of another type, by which the specialization pass converts an object or an interface reference to the struct
    /// as a type argument. The pass makes its uses calls of its specialization, so a specialized struct names none.
    /// </summary>
    public string? ObjectCast { get; init; }
    /// <summary>
    /// With ObjectField: the static function, with the struct's type parameters, of one object
    /// parameter, that returns a bool, whether the object is one of the struct (false for null), by which the specialization
    /// pass tests an object or an interface reference against the struct as a type argument; as ObjectCast, a specialized
    /// struct names none.
    /// </summary>
    public string? ObjectTest { get; init; }
    /// <summary>
    /// The struct is a fixed-length array of one element type (Native Pascal's static arrays; Documents/architecture/
    /// strings-and-lifetime-v1-draft.md, section 9.3): its fields are its elements, in order, all of one type, or, for a long
    /// array, its parts, each a struct marked so whose innermost element type is the same (NCP0044). A call whose result is of
    /// such a struct, or a distinct type over one, is never given its target itself: its result always goes through a
    /// temporary of the statement, as dcc64 37.0 makes a static array's. Listed `fixed-array`.
    /// </summary>
    public bool FixedArray { get; init; }
    /// <summary>
    /// The struct's minimum alignment in bytes, where it exceeds its fields' natural alignment (Delphi 13's `end align N`;
    /// TO-DO-PAS "Platform: Structs Aligned Beyond Their Fields"): 0 for natural alignment, else a power of two up to 16
    /// (1, 2, 4, 8 or 16, the alignment of the stack, the process heap, regions, arrays and boxes on Windows x64; NCP0046).
    /// Effective alignment is the greatest of this and the struct's fields' alignments; globals, locals, temporaries, class
    /// fields and struct fields holding it are placed at multiples of it, and its size is rounded up to it. Listed `alignment N`.
    /// </summary>
    public int Alignment { get; init; }
}

/// <summary>An interface: the names of the functions (with a receiver parameter) that implementations provide.</summary>
public sealed record InterfaceDef(string Name, ImmutableArray<string> Methods)
{
    public ImmutableArray<TypeParameterDef> TypeParameters { get; init; } = Empty<TypeParameterDef>.Array;
    /// <summary>The name the interface reports at run time, as a class's (ClassDef.RuntimeName); null for one made of Name (RuntimeNames.Default).</summary>
    public string? RuntimeName { get; init; }
    /// <summary>
    /// For a generic interface's specialization: the definition it was made of, the type arguments that close it, and
    /// the definition's type parameters' variance, by which a reference converts to it from another of its definition's
    /// specializations (TO-DO "M6: Interface Variance"). Null and empty otherwise.
    /// </summary>
    public string? Origin { get; init; }
    public ImmutableArray<HType> OriginArguments { get; init; } = Empty<HType>.Array;
    public ImmutableArray<TypeParameterVariance> Variances { get; init; } = Empty<TypeParameterVariance>.Array;
    /// <summary>
    /// The interfaces it extends, in its own terms (C#'s `interface IList<T> : ICollection<T>`): what implements it
    /// implements them, and a reference to it converts to them and to their bases (Generic.Bases). Its Methods are its
    /// own; a base's are called through a reference to the base.
    /// </summary>
    public ImmutableArray<InterfaceType> Bases { get; init; } = Empty<InterfaceType>.Array;
    /// <summary>
    /// Arrays implement it (Module.ArrayInterfaces), so its references may hold counted objects: they are retained and
    /// released, as each one's table says (Documents/architecture/enumerables-v1-draft.md, section 3).
    /// </summary>
    public bool Counted { get; init; }
    /// <summary>
    /// For a counted interface whose objects count their references themselves (Delphi's IInterface; TO-DO-PAS "Native
    /// Pascal: Interfaces"): its methods, its own or a base's, each of only the receiver, that retain and release a
    /// reference to it (_AddRef and _Release). A reference to an object of a class that is not counted is retained and
    /// released by calling the class's implementations of them, which its table's header names. Null for none.
    /// </summary>
    public string? Retain { get; init; }
    public string? Release { get; init; }
    /// <summary>
    /// For an interface whose objects answer COM's QueryInterface themselves (Delphi's IInterface.QueryInterface): its method,
    /// its own or a base's, of the receiver, the interface ID's address (a pointer, or a struct by reference) and the address
    /// the reference is stored at (a pointer, or a pointer by reference), that returns an i32, the HRESULT. The QueryInterface of
    /// the COM tables of a class that implements it calls the class's implementation of it with the object, the ID and the
    /// address the caller gave, and gives what it returns. Null for none: the tables answer for the class's COM interfaces
    /// themselves (ComId).
    /// </summary>
    public string? Query { get; init; }
    /// <summary>
    /// For a COM interface (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"): its interface ID as the registry
    /// writes it ("000214F9-0000-0000-C000-000000000046"); null for one of the platform's own. A reference to it is one pointer,
    /// the COM object's, whose first word is its table: IUnknown's QueryInterface, AddRef and Release, then its base's methods (it
    /// has at most one base, a COM interface), then its own Methods, each called with that pointer as its receiver in Windows x64's
    /// convention. Its references are counted by AddRef and Release; one converted to a COM interface that is not itself or a base
    /// or one of IUnknown's ID (IsUnknown) is asked for it by QueryInterface, a new reference. A class that implements it holds, per COM interface it lists, a hidden
    /// pointer to a table whose entries find the object and call the class's implementations; a class object is not counted, so
    /// that table's AddRef and Release count nothing, but for a class that implements an interface whose objects count
    /// themselves (Retain and Release), whose tables' AddRef and Release call its implementations of them.
    /// </summary>
    public string? ComId { get; init; }
    /// <summary>IUnknown's interface ID, as ComId writes it.</summary>
    public const string UnknownId = "00000000-0000-0000-C000-000000000046";
    /// <summary>
    /// Whether this is a COM interface of IUnknown's ID (ComId), which every COM reference is (TO-DO-PAS "Platform: A Class or a
    /// COM Reference Converted to COM's IUnknown Without a Query"): a COM reference converts to it as to a base, the same pointer,
    /// and a class that lists any COM interface converts to it as its object's first COM interface's pointer, neither asked.
    /// </summary>
    public bool IsUnknown => ComId is { } id && string.Equals(id, UnknownId, StringComparison.OrdinalIgnoreCase);
    /// <summary>
    /// The GUID a language finds the interface by (Delphi's interface GUID: QueryInterface, as and Supports), as the registry
    /// writes it ("00000000-0000-0000-C000-000000000046"), for an interface that is not a COM one; null for none. The interface
    /// descriptor carries it, and ClassHandleCall's GetInterface and ClassGetInterface compare it through the classes' interface
    /// tables, for a class of any language (Documents/architecture/object-model-v1-draft.md, sections 4.1 and 4.7).
    /// </summary>
    public string? Guid { get; init; }
}

/// <summary>
/// Arrays implement a generic interface with one type parameter, their element type (IEnumerable&lt;T&gt;): each method of
/// the interface is implemented by a generic function with one type parameter, the element type, whose first
/// parameter is the array. After specialization, one per element type converted: Element is that type, Interface the
/// constructed interface's name, and the implementations name their specializations.
/// </summary>
public sealed record ArrayInterface(string Interface, ImmutableArray<Implementation> Implementations)
{
    /// <summary>The element type of the arrays the specialized table is for; null while generic.</summary>
    public HType? Element { get; init; }
}

public sealed record Parameter(string Name, HType Type)
{
    /// <summary>
    /// By reference (C#'s ref, out and in): the argument is a place of exactly the parameter's type, which the callee
    /// reads and writes; the parameter never owns what the place holds.
    /// </summary>
    public bool ByRef { get; init; }
    /// <summary>
    /// Read only, passed as its argument's place where the target passes a value of its type in memory, else by value (TO-DO-PAS
    /// "Platform: A const Parameter Passed in Place Where Its Type Lives in Memory, Resolved per Instance"; Documents/architecture/
    /// generics-v1-draft.md, section 12.10, item 9): one form for every type a template's parameter may have, Pascal's `const X: T`.
    /// The callee only reads it (NCP0043). Capability parameters.in-place-where-in-memory; the specialization pass resolves it in
    /// every function of a closed type, a template's instantiation or not, to ByRef or to a parameter by value, so that no later
    /// stage meets it. Never with ByRef.
    /// </summary>
    public bool InPlaceWhereInMemory { get; init; }
    /// <summary>What a debugger shows of it (VariableDebug); null where it is not described.</summary>
    public VariableDebug? Debug { get; init; }
}

public sealed record Local(string Name, HType Type)
{
    /// <summary>A reference to a place (C#'s ref local, TO-DO "M6: Ref Locals and Returns"): bound once (BindRef), then read and written through; it owns nothing.</summary>
    public bool ByRef { get; init; }
    /// <summary>What a debugger shows of it (VariableDebug); null where it is not described (a temporary, the lifetime lowering's own).</summary>
    public VariableDebug? Debug { get; init; }
}

/// <summary>
/// A source variable as a debugger shows it (Documents/architecture/native-debug-info-v1-draft.md, section 4.2): the name the
/// source gives it (x for the local x$2), where it is declared, for its line, and the source range in which its name is visible
/// (its block, loop, clause or lambda body), null for the whole function (a parameter, a Pascal routine's var section). Its type is
/// the variable's HNIR type, unless Type says otherwise. Declared and Scope name one document, and Scope contains Declared's start (NCP0041).
/// </summary>
public sealed record VariableDebug(string Name, SourceSpan? Declared, SourceSpan? Scope)
{
    /// <summary>
    /// The type the debugger shows where the variable's own lost an enum's identity (debug information's part 5, the draft's
    /// section 4.2): the variable's type with an EnumType where it holds the enum's underlying integer (a C# local of an enum, a
    /// nullable of one), whose name and members Module.Enums gives. Null: the variable's type. With its enums made their underlying
    /// integers, it is the variable's type (NCP0041).
    /// </summary>
    public HType? Type { get; init; }
    /// <summary>
    /// The source variables kept in fields of what this variable refers to, which a debugger shows under their own names beside
    /// it (debug information's part 5, the draft's sections 4.2 and 11): a closure's captured variables, through the closure's local
    /// or the closure a lambda takes. Each names a field of the variable's type: of the struct an array of one holds (a C# closure),
    /// of a class, or of a struct the variable holds (NCP0041).
    /// </summary>
    public ImmutableArray<HeldVariable> Held { get; init; } = Empty<HeldVariable>.Array;
}

/// <summary>A source variable kept in a field of what another variable refers to (VariableDebug.Held): the field, and what a debugger shows of it.</summary>
public sealed record HeldVariable(string Field, VariableDebug Debug);

/// <summary>
/// An enum as a debugger shows it (debug information's part 5, the draft's section 4.2): its name, as its EnumType names it, its
/// underlying integer type, and its members, each a name and a value of that type (an unsigned one's bits as a long). A module
/// lists those its variables' debug types name (VariableDebug.Type); a join adds the libraries' it lacks, by name.
/// </summary>
public sealed record EnumDef(string Name, PrimitiveType Underlying, ImmutableArray<EnumMember> Members);

/// <summary>A member of an enum (EnumDef): its name and its value, an unsigned one's bits as a long.</summary>
public sealed record EnumMember(string Name, long Value);

/// <summary>
/// A language of a module's code and its name in DWARF's DW_LANG_* list without the prefix (C_sharp, Pascal83), which the backend
/// gives LLVM, so that it never maps a language's ID itself (Documents/architecture/native-debug-info-v1-draft.md, section 4.1).
/// </summary>
public sealed record LanguageInfo(string Id, string Dwarf);

/// <summary>
/// A source file a module's spans name (Documents/architecture/native-debug-info-v1-draft.md, section 4.3), so that its code keeps
/// its lines without its sources: Document is the name the spans give it, Checksum the SHA-256 of its bytes as 64 lower-case hex
/// digits (empty where unknown), LineLengths each line's length in the text the spans count in, its line end included (a CR, an
/// LF or a CR LF; a last line without one as it is), as the driver's messages count lines. SourceFiles.Complete makes them.
/// </summary>
public sealed record SourceFile(string Document, string Checksum, ImmutableArray<int> LineLengths)
{
    /// <summary>The file's path where a join gave its document another name (NlibJoin: a library's file of another version than the program's); null: Document.</summary>
    public string? Path { get; init; }
}

/// <summary>The ABI calling convention of a function or delegate type (honored on Win32; 64-bit targets use their single OS ABI).</summary>
public enum CallConvention { Default, Cdecl, StdCall, ThisCall, FastCall, Pascal, Safecall }

public enum FunctionKind
{
    Static,
    /// <summary>Nonvirtual instance function; its first parameter is the receiver, of the owner's class type.</summary>
    Instance,
    /// <summary>Virtual instance function; dispatch on the first parameter.</summary>
    Virtual,
    /// <summary>Constructor; its first parameter is the object being constructed.</summary>
    Constructor,
    /// <summary>
    /// Destructor (C#'s ~ClassName, NC-003): at most one per class, with only its receiver, returning void. Free runs
    /// the destructors of the object's runtime class and its bases, derived to base, and then releases the counted fields
    /// of every class of the object, so a destructor finds every field alive; nothing calls one directly.
    /// </summary>
    Destructor,
}

public sealed record Function(string Name, FunctionKind Kind, string? Owner, ImmutableArray<Parameter> Parameters,
    HType Return, ImmutableArray<Local> Locals, Block Body)
{
    public SourceSpan? Span { get; init; }
    /// <summary>C#'s ref return: the function returns a place, so a call of it is a place; its returns are places.</summary>
    public bool ReturnsByRef { get; init; }
    /// <summary>For a virtual function that overrides another: the overridden function's name.</summary>
    public string? Overrides { get; init; }
    /// <summary>A virtual function with no implementation (C#'s abstract): a VMT slot that overrides fill. Its body is empty.</summary>
    public bool IsAbstract { get; init; }
    /// <summary>
    /// A function never inlined into its callers (C#'s [MethodImpl(MethodImplOptions.NoInlining)]; TO-DO "Native C#: The Core's
    /// Math at Speed"): a large path that its callers seldom take stays out of them, so that they stay small enough to inline.
    /// </summary>
    public bool NoInline { get; init; }
    /// <summary>
    /// A function in which a load or a store through a null pointer is the processor's fault, as Delphi's code has it, not
    /// undefined behaviour (LLVM's null_pointer_is_valid; TO-DO-PAS "Native Pascal: A Store Through a Constant nil Pointer at
    /// -O2 as dcc64"): the optimizer keeps such an access where it knows the pointer null, so that the program ends at the
    /// fault, instead of taking the path as one never run. The Pascal frontend sets it on its functions; C#'s and the core's
    /// keep LLVM's assumption. A function that inlines one with it has it too, by LLVM's rule for inlining it.
    /// </summary>
    public bool NullPointersFault { get; init; }
    /// <summary>
    /// A function compiled twice where it evaluates FusedMultiplyAdd or reads SystemValue(ProcessorFeatures), itself or by the
    /// functions it calls (C#'s [MethodImpl(MethodImplOptions.AggressiveOptimization)]; TO-DO "Native C#: The Core's Math at
    /// Speed"): for baseline x86-64, and for processors with FMA, where each FusedMultiplyAdd is one instruction inline. It
    /// tests the features once, as it starts, and the version for FMA calls the versions of the functions it calls.
    /// </summary>
    public bool ProcessorVersions { get; init; }
    /// <summary>
    /// A static tail-call handler compiled with LLVM's preserve_none calling convention (LLVM CC 21) so hot interpreter
    /// state stays in registers across musttail transitions without callee-saved spills.
    /// </summary>
    public bool PreserveNone { get; init; }
    /// <summary>The ABI calling convention of this function (honored on 32-bit Win32 for imports, exports, COM, and callbacks).</summary>
    public CallConvention CallingConvention { get; init; }
    /// <summary>
    /// A function of a system library (TO-DO "M8: Console, Files and Arguments"): the library (kernel32) and the
    /// function's name in it. It has no body, and its parameters and result are primitives and pointers, or COM interfaces'
    /// references (InterfaceDef.ComId); a parameter by reference is passed as its place's address, and is of a primitive, a pointer,
    /// a struct without counted fields, or a COM interface. A COM reference by reference is an out parameter, as for a COM interface's
    /// methods: the place's reference is released and the place cleared before the call, and it owns what the callee stores there.
    /// </summary>
    public string? ImportLibrary { get; init; }
    public string? ImportName { get; init; }
    /// <summary>
    /// An import that never calls the program back on the calling thread while it runs (TO-DO "Native C#: Imports That Never Call
    /// Back, for Borrowed Arguments"): no callback, message dispatch, hook, COM activation or alertable wait, by the system's
    /// documentation. The lifetime lowering's summaries take it as writing nothing of the program's but through what it is given;
    /// an import without it may run whatever native code may call back. A frontend sets it only where its own run-time library
    /// declares the import so (the C# frontend: the native core's NativeCore.NeverCallsBackAttribute), never on a program's own
    /// declarations. Only an import carries it.
    /// </summary>
    public bool NeverCallsBack { get; init; }
    /// <summary>A generic function's own type parameters, after its owner's, which are in scope too.</summary>
    public ImmutableArray<TypeParameterDef> TypeParameters { get; init; } = Empty<TypeParameterDef>.Array;
    /// <summary>
    /// A virtual function that constructs (Delphi's virtual constructor; Documents/architecture/object-model-v1-draft.md, sections
    /// 4.2 and 4.5): its receiver is the new object, it returns void, and it keeps its slot in the VMT, an override of it constructs
    /// too. New of the class names it, which calls the class's slot directly, and NewThrough runs it through the new object's VMT.
    /// </summary>
    public bool Constructs { get; init; }
    /// <summary>
    /// The language ID of the code it was lowered from (native-csharp, native-pascal: its frontend's FrontendDescriptor.LanguageId);
    /// null for its module's SourceLanguage (Documents/architecture/native-debug-info-v1-draft.md, section 4.1). A join sets it on a
    /// library's functions of another language than the program's (NlibJoin), and the specializer gives a specialization its template's.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Whether the function is a class-side virtual function (the draft's sections 4.2 and 4.5): a virtual function whose first
    /// parameter is a handle of its owner, class(C) for a function of C, its slot on the class side of the descriptor.
    /// </summary>
    public bool IsClassSide => Kind == FunctionKind.Virtual && Owner is { } owner && Parameters.Length > 0 && !Parameters[0].ByRef
        && Parameters[0].Type is ClassHandleType handle && handle.Class == owner;
}

/// <summary>A module-level variable (C#'s static field), which holds its Initial value, or its type's zero, when the program starts.</summary>
public sealed record Global(string Name, HType Type)
{
    public SourceSpan? Span { get; init; }
    /// <summary>A constant of the global's type; null for the type's zero.</summary>
    public Const? Initial { get; init; }
    /// <summary>A static field of a generic type has the type's parameters: each specialization has a global of its own.</summary>
    public ImmutableArray<TypeParameterDef> TypeParameters { get; init; } = Empty<TypeParameterDef>.Array;
    /// <summary>
    /// For a static field of a generic type: the type's Initializer, which runs for each instantiation of the global. For a
    /// global of type information (Module.TypeInfos; Documents/architecture/generics-v1-draft.md, section 12.5), of any global:
    /// the static function, with the global's type parameters, without parameters, returning void, that fills it, which the
    /// specialization pass lists among the module's DataInitializers the first time a TypeFact reaches the global.
    /// </summary>
    public string? Initializer { get; init; }
    /// <summary>
    /// Each thread has a copy of its own, which starts as Initial, or its type's zero (C#'s [ThreadStatic]; TO-DO "Async
    /// and Await"). A counted value that a thread's copy holds when the thread ends is not released.
    /// </summary>
    public bool ThreadLocal { get; init; }
    /// <summary>
    /// The global's value when the program starts as constant bytes, in the target's order (little-endian), empty for none
    /// (Documents/architecture/core-math-library-v1-draft.md, section 5.2; capability globals.data): of a global whose type is
    /// a fixed-size buffer of a primitive (u16[42]) or a struct whose only field is one, exactly as many bytes as the buffer's
    /// elements take (DataBytes), never with Initial, Initializer, ThreadLocal or type parameters (NCP0045). The backend makes
    /// it an initializer of the image: nothing runs at the start, and pruning drops one that no kept function names.
    /// </summary>
    public ImmutableArray<byte> Data { get; init; } = Empty<byte>.Array;
    /// <summary>
    /// The global is never written: only one with Data, which the backend places in read-only memory, so that a write through a
    /// pointer to it faults, as one to C's static const array does; the verifier refuses a write of it or of a part of it (NCP0045).
    /// </summary>
    public bool ReadOnly { get; init; }

    /// <summary>Whether the global has constant bytes (Data).</summary>
    public bool HasData => !Data.IsDefaultOrEmpty;

    /// <summary>The bytes an element of a data global's buffer takes: a primitive's size, one for a bool, two for a char; null for another type.</summary>
    public static int? DataBytes(HType element, int pointerSize = 8) =>
        element is PrimitiveType { Kind: PrimitiveKind.Bool } ? 1 : element is PrimitiveType { Kind: PrimitiveKind.Char } ? 2 : VectorType.ElementBytes(element, pointerSize);

    /// <summary>
    /// The name a frontend gives a data global by its content (the draft's section 5.5): `$data.` and the first 16 hex digits of the
    /// SHA-256 of its element type as the listing writes it (`u16`), a zero byte and its bytes; so two of the same element type and
    /// bytes have one name, which a join keeps once, and two that differ have two.
    /// </summary>
    public static string DataName(HType element, ImmutableArray<byte> data)
    {
        var type = System.Text.Encoding.UTF8.GetBytes(element.ToString()!);
        var hashed = new byte[type.Length + 1 + data.Length];
        type.CopyTo(hashed, 0);
        data.CopyTo(hashed, type.Length + 1);
        return DataPrefix + SourceFiles.Checksum(hashed)[..16];
    }

    /// <summary>The prefix of the names DataName gives, which the backend gives no debug entry (the draft's section 5.4).</summary>
    public const string DataPrefix = "$data.";
}

/// <summary>
/// An operation's failure, which a language reports with an exception (C#'s NullReferenceException and the like).
/// NotSupported is the platform's refusal at run time of what it cannot do natively though the language can (TO-DO "Native
/// C#: Variance in Type Tests": an array of a class's references seen as an array of an interface's, whose references are
/// two words; a call through a variant interface whose values cannot be converted so), with its reason (FailureClass.Detailed).
/// The processor's access violation is a failure too, in a module that declares exceptions.faults (Documents/architecture/
/// access-violation-v1-draft.md, sections 5.2 and 6.1): NullReference where its data address is below 64 KB (Windows' null area,
/// .NET's rule), as well as a null reference the platform checks; AccessViolation at 64 KB or above. A module that names no class
/// for one leaves such a fault to end the process.
/// </summary>
public enum Failure { NullReference, DivideByZero, Overflow, IndexOutOfRange, InvalidCast, NoValue, ArgumentOutOfRange, ArrayTypeMismatch, NotSupported, AccessViolation }

/// <summary>The class the platform throws for a failure, and its constructor, which takes only the receiver.</summary>
public sealed record FailureClass(string Class, string Constructor)
{
    /// <summary>
    /// Where the processor's access violation becomes the failure (NullReference or AccessViolation, in a module that declares
    /// exceptions.faults; Documents/architecture/access-violation-v1-draft.md, sections 5.6 and 6.1): a constructor of Class that the
    /// platform runs in place of Constructor, of the receiver, the code address and the data address (void*) and the access (int: 0 a
    /// read, 1 a write, 8 an execution, as Windows' ExceptionInformation[0]), so that the language's message can name them (Pascal's
    /// EAccessViolation). Null to run Constructor there too, as C#'s NullReferenceException does.
    /// </summary>
    public string? FaultConstructor { get; init; }

    /// <summary>
    /// For a cast that fails (InvalidCast): a static function of the object (as object) and the runtime name of the type it was
    /// cast to (a string), returning void, that throws the language's exception naming both (C#'s "Unable to cast object of type
    /// 'X' to type 'Y'."; TO-DO "Native C#: A Failed Interface Cast's Message"). The platform calls it where it has the object
    /// and the type's name (a reference cast to a class, an interface, a string or an array), and makes the class elsewhere;
    /// null to make the class everywhere. For a refusal at run time (NotSupported): a function of the same kind, of the object
    /// and the reason (a string), that throws the language's exception saying why; where there is none, the platform makes
    /// the class.
    /// </summary>
    public string? Detailed { get; init; }
}

/// <summary>
/// A function the image exports for any program to call (TO-DO "Platform: DLLs Loaded by Any Program"): by the name the
/// frontend gives (null for none), by an ordinal from 1 to 65535 (0 for none), or both. It is a static function whose
/// parameters and result are primitives or pointers, called as a C function of Windows x64 is, a bool as a byte (NCP0030).
/// </summary>
public sealed record Export(string Function, string? Name, int Ordinal);

/// <summary>A module, as a frontend hands it to the platform.</summary>
public sealed record Module(string Name, string SourceLanguage, ContractVersion Contract, ImmutableHashSet<string> Capabilities,
    ImmutableArray<ClassDef> Classes, ImmutableArray<StructDef> Structs, ImmutableArray<InterfaceDef> Interfaces,
    ImmutableArray<Function> Functions)
{
    /// <summary>The function a program starts in: static, without parameters, returning int or void. Null for a library.</summary>
    public string? EntryPoint { get; init; }
    /// <summary>
    /// What a program does with an exception that escapes its entry point or an initializer (TO-DO "M8: Unhandled Exceptions"): a static
    /// function of one parameter, of the class of the exceptions to hand it, that returns the exit code. Null for none:
    /// the exception then ends the program with the platform's exception code.
    /// </summary>
    public string? UnhandledHandler { get; init; }
    /// <summary>
    /// Static functions without parameters, returning void, that a program runs once at its start, in this order,
    /// before its entry point: Delphi's unit initialization, which the C# frontend uses for static initialization.
    /// </summary>
    public ImmutableArray<string> Initializers { get; init; } = Empty<string>.Array;
    /// <summary>
    /// The Initializers that a module initializing on first use runs the first time an EnsureInitialized names them,
    /// instead of at start: C#'s types (TO-DO "M5: The Parser Natively"). The others run at start in either case. A
    /// generic type's Initializer here stands for its instantiations', which the specialization pass lists instead.
    /// </summary>
    public ImmutableArray<string> FirstUseInitializers { get; init; } = Empty<string>.Array;
    /// <summary>Whether the FirstUseInitializers run on first use rather than at start: the build's choice (the driver's InitializeOnFirstUse).</summary>
    public bool InitializeOnFirstUse { get; init; }
    /// <summary>
    /// Static functions without parameters, returning void, that a DLL runs once, in this order, when it is unloaded
    /// (TO-DO "Platform: DLLs Loaded by Any Program"): Delphi's unit finalization. A program runs them once, in this order, when
    /// its entry point has returned, or its unhandled-exception handler has, before it exits ("Across" slice 1,
    /// Documents/architecture/pascal-csharp-across-draft.md, section 4): a join lists them in the reverse order of the
    /// initialization (NlibJoin). Each runs once: RunFinalizers runs those not begun yet, and the program's end and a DLL's
    /// unloading run the rest ("Across" slice 3, the draft's section 5.2). Native Pascal lists its units' finalization
    /// sections, in the reverse order of their initialization, and its Halt runs RunFinalizers (the draft's section 5.7).
    /// </summary>
    public ImmutableArray<string> Finalizers { get; init; } = Empty<string>.Array;
    /// <summary>
    /// Static functions without parameters, returning void, that set what the module's globals hold at the start where a constant
    /// cannot (Global.Initial): Pascal's typed constants of arrays and records, its class references, its managed globals made
    /// empty ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.2). A program runs all of them,
    /// in their order, before any of its Initializers, as a DLL does when it is loaded; never on first use. A join lists the
    /// libraries' before the program's, as it lists the initializers (NlibJoin). A generic class's, struct's or global's
    /// Initializer here stands for its instantiations', which the specialization pass lists in its place, in the order it
    /// makes them (Documents/architecture/generics-v1-draft.md, section 12.5).
    /// </summary>
    public ImmutableArray<string> DataInitializers { get; init; } = Empty<string>.Array;
    /// <summary>
    /// The modules whose initializers this module's follow, by their names (a library's manifest name, compared ignoring case),
    /// in the order its language starts them: a Pascal unit's interface's and then its implementation's uses clauses, System
    /// first ("Across" slice 3, the draft's section 5.2). NlibJoin.InitializationOrder orders a build's libraries by it. Empty
    /// for none: a C# module, which comes after its dependencies.
    /// </summary>
    public ImmutableArray<string> InitializeAfter { get; init; } = Empty<string>.Array;
    /// <summary>
    /// Those of its functions that are chains of tests over what the module knows, each answering null for what it does not
    /// (C#'s program functions, the core's intrinsics made from the whole program): a join merges two modules' of one name
    /// (NlibJoin.MergeTests) rather than comparing them ("Across" slice 3, the draft's section 5.5). Static functions of the module.
    /// </summary>
    public ImmutableArray<string> WholeProgram { get; init; } = Empty<string>.Array;
    /// <summary>
    /// A static function of one int parameter, returning void, that a DLL calls with the reason its entry point is called
    /// for other than its loading: a thread's start (2) and end (3), and its unloading (0), before the finalizers (Pascal's
    /// DllProc; TO-DO "Platform: DLLs Loaded by Any Program"). Null for none.
    /// </summary>
    public string? LibraryNotification { get; init; }
    /// <summary>The functions the image exports for any program to call, by the names the frontend gives (TO-DO "Platform: DLLs Loaded by Any Program").</summary>
    public ImmutableArray<Export> Exports { get; init; } = Empty<Export>.Array;
    public ImmutableArray<Global> Globals { get; init; } = Empty<Global>.Array;
    /// <summary>
    /// Set by the lifetime lowering (NativeCompiler.LNIR), which makes every retain and release explicit; a frontend
    /// leaves it false and writes no Retain or Release (Documents/architecture/strings-and-lifetime-v1-draft.md).
    /// </summary>
    public bool LifetimesExplicit { get; init; }
    /// <summary>
    /// Set by the platform's lowering of given results (NativeCompiler.LNIR's GivenResults; Documents/architecture/
    /// strings-and-lifetime-v1-draft.md, section 9.3), after specialization: every call of a function whose result is given
    /// (GivenResults.IsGiven) is a GivenCall's, given its storage; ResultPlace is only in a function whose result is given, and
    /// a Return there has no value. A frontend leaves it false and writes no GivenCall.
    /// </summary>
    public bool ResultsGiven { get; init; }
    /// <summary>For each failure an operation can meet, the class the platform throws; a failure without one traps.</summary>
    public ImmutableDictionary<Failure, FailureClass> Failures { get; init; } = ImmutableDictionary<Failure, FailureClass>.Empty;
    /// <summary>The functions that give primitive types and string the language's semantics for the root class's virtual methods.</summary>
    public ImmutableArray<ValueMethod> ValueMethods { get; init; } = Empty<ValueMethod>.Array;
    /// <summary>The interfaces arrays implement, with their implementing functions.</summary>
    public ImmutableArray<ArrayInterface> ArrayInterfaces { get; init; } = Empty<ArrayInterface>.Array;
    /// <summary>The interfaces primitive types implement, as .NET's do, with their implementing functions.</summary>
    public ImmutableArray<ValueInterface> ValueInterfaces { get; init; } = Empty<ValueInterface>.Array;
    /// <summary>
    /// The root class, which every class of the module's language derives from and whose virtual methods are object's: C#'s
    /// System.Object, Pascal's TObject (the "Across" draft's slice 1, section 4). The value methods, a struct's
    /// overrides of object's methods, a constrained call of one without a base-class constraint and the counted kinds' tables
    /// are its. Other classes without a base are hierarchies of their own (closures' frames). Null: the
    /// module names none (a hand-made one), and any class without a base stands for it (IsRoot), as before roots were named.
    /// </summary>
    public string? RootClass { get; init; }
    /// <summary>
    /// Whether RootClass is the root of every value, strings, arrays, boxes and delegates included, whose VMT every counted
    /// kind's descriptor has: C#'s System.Object, which the core's code names so, not Pascal's TObject. A join makes it the
    /// joined module's root and rebases the other roots onto it ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md,
    /// section 7.2; NlibJoin).
    /// </summary>
    public bool ValuesRoot { get; init; }
    /// <summary>
    /// The methods of root classes by their roles (RootRoles): System.Object's ToString, Equals and GetHashCode, which a
    /// rebased root's override at a join, and a root's Free and construction protocol, which HNIR's Free and New run for its
    /// classes' objects ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md, section 7.2).
    /// </summary>
    public ImmutableArray<RootMethod> RootMethods { get; init; } = Empty<RootMethod>.Array;
    /// <summary>
    /// For each language of the module's code, its DWARF name (LanguageInfo; Documents/architecture/native-debug-info-v1-draft.md,
    /// section 4.1): each frontend lists its own, and a join adds the libraries' it lacks, by Id. A language without one is C to the backend.
    /// </summary>
    public ImmutableArray<LanguageInfo> Languages { get; init; } = Empty<LanguageInfo>.Array;
    /// <summary>
    /// The source files the module's spans name, each once by its document (SourceFile; the draft's section 4.3): made by the
    /// platform after the frontend (SourceFiles.Complete), merged by a join; a document without one has no lines for the backend.
    /// </summary>
    public ImmutableArray<SourceFile> SourceFiles { get; init; } = Empty<SourceFile>.Array;
    /// <summary>
    /// The enums its variables' debug types name (EnumDef; VariableDebug.Type; debug information's part 5, the draft's section 4.2),
    /// each once by its name: a frontend lists those of its code, a join adds the libraries' it lacks. An enum without an entry is
    /// its underlying integer to the debugger.
    /// </summary>
    public ImmutableArray<EnumDef> Enums { get; init; } = Empty<EnumDef>.Array;
    /// <summary>
    /// The type information of its language's types that its templates ask for by TypeFact (TypeInfoEntry;
    /// Documents/architecture/generics-v1-draft.md, section 12.5; capability generics.type-facts), each type's written by the
    /// module that declares it, unioned by a join. The specialization pass matches them and drops them.
    /// </summary>
    public ImmutableArray<TypeInfoEntry> TypeInfos { get; init; } = Empty<TypeInfoEntry>.Array;
    /// <summary>
    /// The language's exception class and shared members for cross-language unification at a join ("Across" slice 8,
    /// Documents/architecture/pascal-csharp-across-draft.md, section 10). Null where the module defines no base exception class.
    /// </summary>
    public ExceptionModel? ExceptionModel { get; init; }
    /// <summary>
    /// Lifetime hook functions provided (ValuesRoot) or consumed (another language's runtime) so a joined program uses
    /// one exception lifetime protocol ("Across" slice 8). Null where the module neither provides nor consumes them.
    /// </summary>
    public ExceptionHooks? ExceptionHooks { get; init; }

    /// <summary>Whether a class is the module's root: the one RootClass names, or, in a module that names none, any class without a base.</summary>
    public bool IsRoot(ClassDef c) => RootClass is { } root ? c.Name == root : c.Base is null;
}

/// <summary>
/// A language's base exception class and its shared members for cross-language unification at a join ("Across" slice 8,
/// Documents/architecture/pascal-csharp-across-draft.md, section 10): at a join of a values-root module and another
/// language's exception class, NlibJoin unifies them into the values-root's class (rebased onto the other language's
/// root class) and maps their shared fields, virtual methods, and shared exception classes.
/// </summary>
public sealed record ExceptionModel(string Class)
{
    /// <summary>The string field holding the exception's message (`_message` in C#, `FMessage` in Pascal).</summary>
    public string? MessageField { get; init; }
    /// <summary>The virtual function reading the exception's message (`System.Exception.get_Message()`, `System.SysUtils.Exception.GetMessage`).</summary>
    public string? MessageGetter { get; init; }
    /// <summary>The field holding the inner exception (`_innerException` in C#, `FInnerException` in Pascal).</summary>
    public string? InnerField { get; init; }
    /// <summary>The virtual ToString override on the exception class.</summary>
    public string? ToStringMethod { get; init; }
    /// <summary>The virtual GetBaseException method on the exception class.</summary>
    public string? GetBaseExceptionMethod { get; init; }
    /// <summary>The function reading the exception's stack trace (provider: `System.Exception.get_StackTrace()`; consumer: `System.SysUtils._ExceptionStackTrace`).</summary>
    public string? StackTraceGetter { get; init; }
    /// <summary>Additional shared exception classes beyond Module.Failures, keyed by neutral role name.</summary>
    public ImmutableArray<SharedExceptionClass> SharedClasses { get; init; } = Empty<SharedExceptionClass>.Array;
}

/// <summary>A shared exception class by neutral role name (ExceptionModel.SharedClasses).</summary>
public sealed record SharedExceptionClass(string Role, string Class);

/// <summary>
/// Lifetime hook functions a module either provides (ValuesRoot: NativeCore's ExceptionLifetime) or consumes
/// (another language's runtime, e.g. System's _ExceptionRaised/_ExceptionCaught/_ExceptionReleased/_ExceptionAcquired/
/// _ExceptionUnacquired/_ClearRaised) so a joined program uses one lifetime protocol ("Across" slice 8).
/// </summary>
public sealed record ExceptionHooks
{
    public string? Thrown { get; init; }
    public string? Caught { get; init; }
    public string? Released { get; init; }
    public string? Acquired { get; init; }
    public string? Unacquired { get; init; }
    public string? ClearRaised { get; init; }
}

/// <summary>
/// A type's information in its language's terms (Module.TypeInfos; Documents/architecture/generics-v1-draft.md, section 12.5):
/// Global, the global that holds it, filled by the global's Initializer (null for a type without information, as Delphi's
/// enumeration of given values); Kind, a number of the language's own (Pascal's TTypeKind's ordinal); Name, the type's name
/// in an instance's name (RuntimeNames.Instance's `{N:d}`), for a generic entry a pattern of its parameters. An entry of
/// TypeParameters describes the instantiations of a generic class, struct, interface or DistinctType whose type arguments
/// are its parameters, in order (`Unit.TBox<T>` of `[T]`), or the arrays of any element, as an array of its one parameter
/// (System's `T[]`, Pascal's `TArray<T>`; section 12.2), its Global a generic global of those parameters; one whose Type is
/// its own one parameter describes every type no other entry describes, which is for other languages' types only.
/// </summary>
public sealed record TypeInfoEntry(HType Type)
{
    public string? Global { get; init; }
    public int Kind { get; init; }
    public string? Name { get; init; }
    public ImmutableArray<TypeParameterDef> TypeParameters { get; init; } = Empty<TypeParameterDef>.Array;

    /// <summary>The key that says which types an entry describes: two entries of one key describe one type.</summary>
    public string Key => TypeParameters.IsEmpty ? ExactKey(Type)
        : TypeParameters.Length == 1 && Type is TypeParameterType p && p.Name == TypeParameters[0].Name ? CatchAll
        : GenericKey(Type) ?? ExactKey(Type);

    /// <summary>The key of the catch-all entry.</summary>
    public const string CatchAll = "*";

    /// <summary>The key of the entry that describes a closed type exactly.</summary>
    public static string ExactKey(HType type) => type switch
    {
        ClassType => "class " + type,
        StructType => "struct " + type,
        InterfaceType => "interface " + type,
        DistinctType => "distinct " + type,
        EnumType => "enum " + type,
        _ => type.ToString(),
    };

    /// <summary>
    /// The key of the generic entry that describes a constructed type: its definition and its number of type arguments, an array's
    /// that of the arrays of one element type (section 12.5); null for any other type.
    /// </summary>
    public static string? GenericKey(HType type) => type switch
    {
        ClassType { TypeArguments.IsEmpty: false } c => "class " + c.Name + "`" + c.TypeArguments.Length,
        StructType { TypeArguments.IsEmpty: false } s => "struct " + s.Name + "`" + s.TypeArguments.Length,
        InterfaceType { TypeArguments.IsEmpty: false } i => "interface " + i.Name + "`" + i.TypeArguments.Length,
        DistinctType { TypeArguments.IsEmpty: false } d => "distinct " + d.Name + "`" + d.TypeArguments.Length,
        ArrayType => ArrayKey,
        _ => null,
    };

    /// <summary>The key of the generic entry of the arrays, an array of its one type parameter (System's `T[]`, Pascal's `TArray<T>`).</summary>
    public const string ArrayKey = "array`1";

    /// <summary>The type arguments of a constructed type, which bind a generic entry's parameters: an array's its element.</summary>
    public static ImmutableArray<HType> ArgumentsOf(HType type) => type switch
    {
        ClassType c => c.TypeArguments,
        StructType s => s.TypeArguments,
        InterfaceType i => i.TypeArguments,
        DistinctType d => d.TypeArguments,
        ArrayType a => ImmutableArray.Create(a.Element),
        _ => Empty<HType>.Array,
    };
}

/// <summary>
/// A root class's function for a role (RootRoles; Module.RootMethods): its class, the root that lists it, which the module's
/// root is or a join rebases onto it.
/// </summary>
public sealed record RootMethod(string Class, string Role, string Function);

/// <summary>
/// The roles of a root class's methods (Module.RootMethods; "Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md,
/// section 7.2): System.Object's three virtual methods, which a join makes a rebased root's override; Free, which HNIR's Free of
/// an object of the root's classes calls in place of its own; the construction protocol HNIR's New runs around a constructor:
/// Constructing before it, Constructed after it, Unconstructed where either raises, the exception then going on; and Caught, which
/// a catch of any object (Catch.AnyObject) calls on what it takes before its body runs, the module's root's: the language that
/// raised it lets go of it, since another language's handler holds it now (C#'s runtime ends its flight; the across draft's 8.8).
/// NewInstance and FreeInstance (Documents/architecture/object-model-v1-draft.md, section 6.5, part B): the root's class-side virtual
/// function of only its handle that gives a new object of the handle's class (Native Pascal's TObject.NewInstance), whose override in a
/// class's slot New, NewThrough and CopyOf take their object from, and the root's virtual function of only the object that ends it and
/// gives its memory back (TObject.FreeInstance), which the backend frees an object it made so through; a root that names one names the
/// other, Free and Unconstructed too (NCP0037).
/// </summary>
public static class RootRoles
{
    public const string ToStringMethod = "ToString";
    public const string EqualsMethod = "Equals";
    public const string GetHashCodeMethod = "GetHashCode";
    public const string Free = "Free";
    public const string Constructing = "Constructing";
    public const string Constructed = "Constructed";
    public const string Unconstructed = "Unconstructed";
    public const string Caught = "Caught";
    public const string NewInstance = "NewInstance";
    public const string FreeInstance = "FreeInstance";

    /// <summary>Whether a name is one of the roles.</summary>
    public static bool IsRole(string role) =>
        IsVirtual(role) || role is Free or Constructing or Constructed or Unconstructed or Caught or NewInstance or FreeInstance;

    /// <summary>Whether a role is one of System.Object's virtual methods, which a rebased root's function overrides.</summary>
    public static bool IsVirtual(string role) => role is ToStringMethod or EqualsMethod or GetHashCodeMethod;

    /// <summary>The role's function for a class: the nearest of the class and its bases that names one, or null.</summary>
    public static string? Of(Module module, IReadOnlyDictionary<string, ClassDef> classes, string className, string role)
    {
        if (module.RootMethods.IsEmpty) return null;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (string? c = className; c is not null && seen.Add(c); c = classes.TryGetValue(c, out var definition) ? definition.Base : null)
            foreach (var m in module.RootMethods)
                if (m.Class == c && m.Role == role) return m.Function;
        return null;
    }

    /// <summary>
    /// For each class under a root that names a role of a virtual function (NewInstance, FreeInstance), the function its slot of the
    /// role holds: the nearest of the class and its bases that has a function overriding, through its chain of overrides, the role's
    /// function of the class's root (Of), that function; else the role's function itself. Empty where no root names the role. Made once
    /// per pass that asks (pruning, the lifetime lowering), over the module's functions and classes.
    /// </summary>
    public static Dictionary<string, string> InSlots(Module module, string role)
    {
        var slots = new Dictionary<string, string>(StringComparer.Ordinal);
        var roleFunctions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in module.RootMethods) if (r.Role == role) roleFunctions.Add(r.Function);
        if (roleFunctions.Count == 0) return slots;
        var classes = new Dictionary<string, ClassDef>(StringComparer.Ordinal);
        foreach (var c in module.Classes) classes.TryAdd(c.Name, c);
        var overrides = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var f in module.Functions) if (f.Kind == FunctionKind.Virtual) overrides.TryAdd(f.Name, f.Overrides);
        // Each class's own function of the slot, by its class: a virtual function whose chain of overrides reaches a role's function, with that function.
        var own = new Dictionary<string, (string Function, string Role)>(StringComparer.Ordinal);
        foreach (var f in module.Functions)
        {
            if (f.Kind != FunctionKind.Virtual || f.Owner is not { } owner) continue;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (string? g = f.Name; g is not null && seen.Add(g); g = overrides.TryGetValue(g, out var next) ? next : null)
                if (roleFunctions.Contains(g))
                {
                    own.TryAdd(owner, (f.Name, g));
                    break;
                }
        }
        foreach (var c in module.Classes)
        {
            if (Of(module, classes, c.Name, role) is not { } roleFunction) continue;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var held = roleFunction;
            for (string? x = c.Name; x is not null && seen.Add(x); x = classes.TryGetValue(x, out var definition) ? definition.Base : null)
                if (own.TryGetValue(x, out var found) && found.Role == roleFunction)
                {
                    held = found.Function;
                    break;
                }
            slots[c.Name] = held;
        }
        return slots;
    }
}

/// <summary>
/// For a primitive type, an enum or string: the static function that implements one of the root class's virtual
/// methods (object's) with the language's value semantics, the value first (an enum's as its underlying type). A
/// constrained call on that type argument calls it.
/// </summary>
public sealed record ValueMethod(HType Type, string Method, string Function);

/// <summary>
/// The names of a system library's functions (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"). An import's
/// name "#N" names the export by its ordinal N, 1 to 65535, as .NET's EntryPoint "#N" and Pascal's index N do: the import
/// library lists it as NONAME, under a symbol of its library and ordinal, which the backend's calls name.
/// </summary>
public static class Imports
{
    /// <summary>The ordinal an import's name gives ("#3"), or null for an import by name.</summary>
    public static int? Ordinal(string name) =>
        name.Length > 1 && name[0] == '#' && name.Skip(1).All(char.IsAsciiDigit) && name.Length <= 6 && int.Parse(name.AsSpan(1)) is var n && n is >= 1 and <= 65535 ? n : null;

    /// <summary>Whether a name starting with '#' is a valid ordinal (#1 to #65535); a name not starting with '#' is a name.</summary>
    public static bool IsValid(string name) => name.Length > 0 && (name[0] != '#' || Ordinal(name) is not null);

    /// <summary>The symbol of an import: its name, or for one by ordinal __nc_ordinal_{library}_{N} (the library without .dll, in lower case).</summary>
    public static string Symbol(string library, string name) => Ordinal(name) is int n ? $"__nc_ordinal_{Library(library)}_{n}" : name;

    /// <summary>A library's name as the import libraries group it: without .dll, in lower case.</summary>
    public static string Library(string library) =>
        (library.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? library[..^4] : library).ToLowerInvariant();
}

/// <summary>
/// A primitive type, or C#'s decimal (a struct whose definition does not list it), implements an interface as .NET's
/// type does (int's IComparable&lt;int&gt;; TO-DO "M6: Binder: The Primitive Types' Interfaces"): each of the interface's
/// own methods by a static function that takes the value first, then the method's parameters after its receiver. A
/// type parameter's constraint to the interface, or to one it extends, holds for the type, and a constrained call of
/// the method on it calls the function. The specialization pass resolves those calls and drops the list.
/// </summary>
public sealed record ValueInterface(HType Type, InterfaceType Interface, ImmutableArray<Implementation> Implementations);

// Statements.

public abstract record Stmt { public SourceSpan? Span { get; init; } }
public sealed record Block(ImmutableArray<Stmt> Statements) : Stmt
{
    public static Block Of(params Stmt[] statements) => new([.. statements]);
}
public sealed record ExprStmt(Expr Expression) : Stmt;
/// <summary>Target: a local, a parameter, a field, or an array element.</summary>
public sealed record Assign(Expr Target, Expr Value) : Stmt;
/// <summary>
/// Stores Value bitwise into the memory Pointer addresses (unaligned, as Deref stores) without retaining Value and without
/// releasing what that memory previously held (Documents/architecture/uncounted-reference-store-v1-draft.md; capability
/// ownership.uncounted-store): for unmanaged argument buffers such as Delphi's open array constructors of interfaces or
/// managed records. Pointer has type T* (T not void), and Value is assignable to T (except a COM reference to object).
/// Only in a module whose lifetimes are implicit (NCP0020): the lifetime lowering turns it into a plain assignment to *Pointer,
/// reading places and pass-through conversions without retaining and with no release of *Pointer, so the backend never meets
/// one. Listed `store-uncounted *pointer = value`.
/// </summary>
public sealed record StoreUncounted(Expr Pointer, Expr Value) : Stmt;
public sealed record If(Expr Condition, Block Then, Block? Else) : Stmt;
/// <summary>A loop: Condition is tested before each iteration; Step runs after the body and on Continue (a for loop's incrementors).</summary>
public sealed record While(Expr Condition, Block Body) : Stmt
{
    public Block? Step { get; init; }
}
/// <summary>Leaves the innermost loop or breakable block, running the finally blocks it leaves.</summary>
public sealed record Break : Stmt;
/// <summary>Goes to the innermost loop's step, then its condition, running the finally blocks it leaves.</summary>
public sealed record Continue : Stmt;
/// <summary>A place in a block that Goto jumps to; its name is unique in its function.</summary>
public sealed record Label(string Name) : Stmt;
/// <summary>
/// Jumps to a label of a block around it (C#'s goto), running the finally blocks it leaves; never into a block, and
/// never out of a finally.
/// </summary>
public sealed record Goto(string Label) : Stmt;
/// <summary>A block that Break leaves (C#'s switch); Continue passes through it to the enclosing loop.</summary>
public sealed record BreakableBlock(Block Body) : Stmt;
public sealed record Return(Expr? Value) : Stmt;
/// <summary>Binds a by-reference local to a place (C#'s ref var x = ref place).</summary>
public sealed record BindRef(string Local, Expr Place) : Stmt;
/// <summary>
/// Explicit destruction of a native class object (NC-002); `using` and FreeAndNil lower to it. Of an object of a class whose
/// root names a Free role (Module.RootMethods), it calls the role's function on the object instead, which destroys it by its
/// language's protocol ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md, section 7.5).
/// </summary>
public sealed record Free(Expr Instance) : Stmt
{
    /// <summary>
    /// The object's destructors, its counted fields released and its memory freed, whatever its root's roles: the role's own
    /// free (Native Pascal's FreeInstance, $free), which a Free role's function ends in.
    /// </summary>
    public bool InstanceOnly { get; init; }
}
/// <summary>
/// An object's fields ended as its freeing ends them, by its descriptor's destroy function (word 8: its classes' destructors, derived
/// to base, then each class's fields from the last, a struct's finalizer first), its memory and its descriptor kept: Native Pascal's
/// CleanupInstance (Documents/architecture/object-model-v1-draft.md, section 6.5). Of an object of a class that is not counted
/// (NCP0038); a null object fails as a null reference. Under --trace, an object freed already is reported, and the object is not
/// marked freed, its memory the program's to give back; in a module that uses regions, an object in a region fails fast, since its
/// region ends it. Listed end-instance(o).
/// </summary>
public sealed record EndInstance(Expr Instance) : Stmt;
/// <summary>Releases a reference-counted value (null is ignored); only in a module with LifetimesExplicit.</summary>
public sealed record Release(Expr Value) : Stmt;
public sealed record Throw(Expr Exception) : Stmt;
/// <summary>Rethrows the exception being handled, keeping its identity (NC-006).</summary>
public sealed record Rethrow : Stmt;
/// <summary>
/// Runs those of the program's finalizers (Module.Finalizers) that have not begun, in their order ("Across" slice 3,
/// Documents/architecture/pascal-csharp-across-draft.md, section 5.2): one that runs it (Pascal's Halt in a finalization
/// section) goes on with the next. The program runs the same once its entry function has returned, or its unhandled-exception
/// handler has, and a DLL once it is unloaded, so no finalizer runs twice. Nothing in a module without finalizers.
/// </summary>
public sealed record RunFinalizers : Stmt;
/// <summary>
/// Ends the process at once, as .NET's Environment.FailFast does (a failed Debug.Assert): no handler, filter or finally
/// runs. The message, a string or null, is evaluated; a constant one is written to the standard error, as .NET's is.
/// </summary>
public sealed record FailFast(Expr? Message) : Stmt;
/// <summary>
/// The initializer a function needs to have run (C#'s type initialization on first use; TO-DO "M5: The Parser Natively"). In a module
/// that initializes on first use (Module.InitializeOnFirstUse), one of its FirstUseInitializers runs here the first
/// time any statement names it; otherwise nothing happens, since the initializer ran at start.
/// </summary>
public sealed record EnsureInitialized(string Initializer) : Stmt
{
    /// <summary>For a generic type's initializer: the instantiation's type arguments, whose initializer the specialization pass names.</summary>
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
}
/// <summary>A protected region with handlers and an optional finally (NC-006).</summary>
public sealed record Try(Block Body, ImmutableArray<Catch> Catches, Block? Finally) : Stmt;
/// <summary>Catches instances of ExceptionClass; the optional filter runs in the first pass, before inner finally blocks.</summary>
public sealed record Catch(string ExceptionClass, string? Local, Expr? Filter, Block Body)
{
    /// <summary>
    /// A catch of any object (Documents/architecture/pascal-csharp-across-draft.md, 8.8 and 8.10): it takes every exception, whichever
    /// language raised it, as a catch of the module's root (Module.RootClass; after a join, the joined root, System.Object where C# code
    /// joins), and calls the root's Caught role (RootRoles) on it before its body. ExceptionClass names the root as the clause's code
    /// knows it (Pascal's TObject: a unit's code cannot name System.Object), a class whose base is none or the module's root, which its
    /// local holds: the object taken need not be its instance.
    /// </summary>
    public bool AnyObject { get; init; }
}

// Expressions.

public abstract record Expr { public SourceSpan? Span { get; init; } }
/// <summary>A constant: bool, char, an integer or floating value, a string (StringType), or null (NullType).</summary>
public sealed record Const(object? Value, HType Type) : Expr;
public sealed record LocalRef(string Name) : Expr;
public sealed record ParamRef(string Name) : Expr;
/// <summary>
/// A field of a class object, or of a struct (Class names the struct). A struct's field is a place when its instance
/// is one (Verifier.IsPlace); a field of a struct value that is not, such as a call's result, can only be read.
/// </summary>
public sealed record FieldRef(Expr Instance, string Class, string Field) : Expr;
/// <summary>The zero value of a type: false, 0, null, or a struct of zeros (C#'s default).</summary>
public sealed record Default(HType Type) : Expr;
/// <summary>A module-level variable, which an assignment can target; TypeArguments instantiate a generic one.</summary>
public sealed record GlobalRef(string Name) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
}
public sealed record ArrayElement(Expr Array, Expr Index) : Expr;
public sealed record ArrayLength(Expr Array) : Expr;
public sealed record NewArray(HType Element, Expr Length) : Expr;
/// <summary>
/// Whether the array in a place is not null and nothing else holds it (its count is 1): a bool, the place read without a
/// retain (TO-DO "Platform: An Unshared Array Resized in Place").
/// </summary>
public sealed record ArrayIsUnique(Expr Array) : Expr;
/// <summary>
/// Resizes the unique array in a place (ArrayIsUnique) to a length, in place, void: the elements past the length ended as
/// the array's destroy ends them (each struct's finalizer, then its counted parts released), the kept ones moved bitwise
/// with no retain or release, the added ones zeroed; the place then holds the array, which may have moved. A null array
/// fails as a null reference, a negative length as Overflow, as NewArray's; a shared one traps (TO-DO "Platform: An
/// Unshared Array Resized in Place").
/// </summary>
public sealed record ResizeArray(Expr Array, Expr Length) : Expr;
/// <summary>
/// Allocates a native class object and runs the named constructor on it. TypeArguments construct a generic class. Of a class
/// whose root names construction roles (Module.RootMethods), the roles run around the constructor ("Across" slice 5,
/// Documents/architecture/pascal-csharp-across-draft.md, section 7.4).
/// </summary>
public sealed record New(string Class, string Constructor, ImmutableArray<Expr> Arguments) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
    /// <summary>The object allocated and the constructor run, whatever its root's roles: Native Pascal's makers' NewInstance, which run their own protocol.</summary>
    public bool InstanceOnly { get; init; }
}
/// <summary>
/// A class's handle (Documents/architecture/object-model-v1-draft.md, section 4.2): its descriptor's address, a constant of type
/// class(C); in a client image, the descriptor it imports. TypeArguments construct a generic class.
/// </summary>
public sealed record ClassHandle(string Class) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
}
/// <summary>
/// An object's class (the draft's section 4.2): its descriptor, word 0 of the object, a handle of the instance's static class. A
/// null object fails as a null reference.
/// </summary>
public sealed record ClassOf(Expr Instance) : Expr;
/// <summary>
/// A new object of the class a handle holds (the draft's sections 4.2 and 4.4): made by the class's allocator (its descriptor's word
/// -48), the constructor run on it, through the new object's VMT where it is a Constructs function, directly otherwise, the root's
/// construction roles around it as New runs them. Its type is the handle's class, of which or of whose base the constructor is.
/// A null handle fails as a null reference.
/// </summary>
public sealed record NewThrough(Expr Handle, string Constructor, ImmutableArray<Expr> Arguments) : Expr
{
    /// <summary>
    /// The object allocated by the handle's class and the named constructor run, as NewThrough runs it, with none of the root's
    /// construction roles, as New's InstanceOnly: Native Pascal's TObject.NewInstance, NewThrough of TObject's empty Create (TO-DO-PAS
    /// "Native Pascal: TObject.NewInstance, an Object Made Without Its Constructor, as Delphi"; the object model draft, section 4.4).
    /// </summary>
    public bool InstanceOnly { get; init; }
}
/// <summary>
/// An object of the class a handle holds, begun by the class's allocator (its descriptor's word -48; the draft's section 6.5):
/// without Memory, in memory the allocator takes, as NewThrough's (the process heap, the thread's region where the module uses
/// regions); with it, in the instance size's bytes at Memory (word -16), which it zeroes. Then what the allocator does to any new
/// object: the descriptor stored, a counted class's count, the hidden COM fields set, the fields of structs that name a
/// ValueInitializer begun. No constructor and no role runs: Native Pascal's TObject.NewInstance, and with Memory its InitInstance.
/// Its type is the handle's class. A null handle, and a null Memory, fail as a null reference before anything is written; a value
/// initializer that raises ends the fields of its class before it and the exception goes on, the memory not freed. Memory is a
/// pointer, and with it the handle's class is not counted (NCP0038): a counted class's allocator given memory, for a handle of a
/// base that holds one, fails fast. Listed begin-instance(h) and begin-instance(h, p).
/// </summary>
public sealed record BeginInstance(Expr Handle, Expr? Memory) : Expr;
/// <summary>
/// A read of a class's descriptor, or a search of the tables it points to, as ClassHandleOp says (the draft's section 4.2). A handle
/// argument is a class handle of any class or a void*, an instance one an object of any class.
/// </summary>
public sealed record ClassHandleCall(ClassHandleOp Op, ImmutableArray<Expr> Arguments) : Expr
{
    /// <summary>A descriptor's address as ClassHandleCall's Parent gives it and its handle arguments take: a void*.</summary>
    public static readonly HType Address = new PointerType(HType.Void);

    /// <summary>The kinds of the operation's arguments, in order: a handle (H), an instance (O), a void* (P) or an i32 (I).</summary>
    public static string ArgumentKinds(ClassHandleOp op) => op switch
    {
        ClassHandleOp.GetInterface => "OPP",
        ClassHandleOp.ClassGetInterface => "HP",
        ClassHandleOp.FirstComInterface => "OP",
        ClassHandleOp.Dispatch => "OIP",
        _ => "H",
    };

    /// <summary>The type of the operation's result.</summary>
    public static HType ResultType(ClassHandleOp op) => op switch
    {
        ClassHandleOp.Parent or ClassHandleOp.TypeInfo => Address,
        ClassHandleOp.Name => HType.String,
        ClassHandleOp.InstanceSize => HType.I32,
        _ => HType.Bool,
    };
}

/// <summary>
/// ClassHandleCall's operations (Documents/architecture/object-model-v1-draft.md, section 4.2). Parent(handle): the base's
/// descriptor, null for a class without one (void*). Name(handle): the class's runtime name (string). InstanceSize(handle): the
/// bytes the platform allocates for an object of the class, its hidden COM fields included, word -16 (i32). TypeInfo(handle):
/// word -24 (void*). GetInterface(instance, iid, out): from the object's class up, the first interface-table entry whose
/// interface's GUID is the 16 bytes at iid, its reference stored where out points as an assignment stores one, or its getter's
/// answer; false where none and for null (bool).
/// ClassGetInterface(handle, iid): whether the class or a base lists the GUID's interface (bool). FirstComInterface(instance, out):
/// the first COM interface's reference from the object's class up, stored where out points, retained (bool). Dispatch(instance, id,
/// message): the nearest message method of the id called with the object and the message (bool). A null handle fails as a null
/// reference.
/// </summary>
public enum ClassHandleOp { Parent, Name, InstanceSize, TypeInfo, GetInterface, ClassGetInterface, FirstComInterface, Dispatch }
/// <summary>
/// A new object of a class with a copy of an object's fields, its counted ones retained: .NET's MemberwiseClone, a
/// shallow copy (TO-DO "M6: Binder: MemberwiseClone"). The object is of exactly that class, as each class's own override of the
/// frontend's virtual that makes it ensures.
/// </summary>
public sealed record CopyOf(Expr Object, string Class) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
}
/// <summary>
/// A direct call: a static function, or a nonvirtual instance function with the receiver first. TypeArguments are the
/// function's full instantiation: its owner's type arguments, then its own.
/// </summary>
public sealed record Call(string Function, ImmutableArray<Expr> Arguments) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
}
/// <summary>A call dispatched on its first argument's runtime type; TypeArguments as for Call.</summary>
public sealed record VirtualCall(string Function, ImmutableArray<Expr> Arguments) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
}
/// <summary>
/// A call of an interface method, or of a virtual method of a class the constraints reach, on a value of a type
/// parameter, the receiver first: what the call does depends on the type argument (a struct's own method on its place,
/// an interface call on a class), so the specialization pass decides. TypeArguments are the full instantiation, as for
/// Call: the owner's type arguments (a generic interface as one of the constraints constructs it), then the method's own.
/// </summary>
public sealed record ConstrainedCall(HType Constrained, string Function, ImmutableArray<Expr> Arguments) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
    /// <summary>
    /// A static abstract or virtual member of an interface the constraints reach (C# 11's `T.Zero`, `a + b` of a T; TO-DO
    /// "Native C#: Generic Math"): no receiver, the arguments the member's own; the type argument's implementation of it,
    /// or the interface's own body of a static virtual one that the type does not implement.
    /// </summary>
    public bool Static { get; init; }
}
/// <summary>
/// A new delegate of Type for Function: a static function without a Target, or an instance function bound to Target,
/// a virtual one resolved through Target's VMT when the delegate is made, as C# binds it, unless Direct (base.M's), or
/// a static function whose first parameter takes Target (a closure), or an interface's method bound to the object of
/// Target, a reference to the interface, resolved through its table when the delegate is made to the implementation
/// of the object's class, as the CLR binds it (TO-DO "Native C#: A Delegate of an Interface Method"); a null Target
/// fails, but where NullTarget. The delegate keeps a counted Target alive. A class method's delegate (Documents/architecture/
/// object-model-v1-draft.md, section 4.2) has a class handle as its Target: a class-side virtual function's, resolved through the
/// handle's class side when the delegate is made unless Direct, or a static function's that takes the handle first; the handle is
/// never counted, and DelegateTarget gives it as its void*.
/// TypeArguments as for Call.
/// </summary>
public sealed record MakeDelegate(string Function, Expr? Target, HType Type) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
    public bool Direct { get; init; }
    /// <summary>
    /// Whether a null Target makes a delegate on null instead of failing: a static function's, which takes it as its first
    /// argument, as the CLR binds C#'s extension method to its receiver (TO-DO "Native C#: An Extension Method's Group as a Delegate").
    /// </summary>
    public bool NullTarget { get; init; }
}
/// <summary>Calls a delegate's function, on its target if it has one, with the arguments; a null delegate fails.</summary>
public sealed record Invoke(Expr Delegate, ImmutableArray<Expr> Arguments) : Expr
{
    /// <summary>True for a direct call through a function pointer (no delegate allocation or thunk).</summary>
    public bool Direct { get; init; }
    /// <summary>True when calling a <see cref="Function.PreserveNone"/> target directly (LLVM preserve_none).</summary>
    public bool PreserveNone { get; init; }
}
/// <summary>
/// C#'s combination of delegates (a + b, a += b; TO-DO "M6: Combined Delegates and Events"): a delegate of the operands' one
/// type that invokes a's delegates, then b's, in order, each with the same arguments, its result the last one's; where one
/// is null, the other.
/// </summary>
public sealed record CombineDelegates(Expr Left, Expr Right) : Expr;
/// <summary>
/// C#'s removal of a delegate (a - b, a -= b): a without the last run of b's delegates in a's, each matched by its function
/// and target; a where there is none, the one delegate left, or null for none.
/// </summary>
public sealed record RemoveDelegate(Expr Source, Expr Value) : Expr;
/// <summary>
/// Whether two delegates of one type, either of which may be null, are equal, as .NET's Delegate.Equals compares them
/// (TO-DO-PAS "Platform: Delegates Compared"): a bool, true for two nulls, false for null and a delegate, and for two
/// delegates true where they invoke the same delegates in the same order, each matched by its function and target (the
/// same delegate, or one made again of the same method on the same object). Left is evaluated before Right.
/// </summary>
public sealed record DelegatesEqual(Expr Left, Expr Right) : Expr;
/// <summary>
/// A delegate's function as the address of its code, Delphi's TMethod.Code of a method pointer (TO-DO-PAS "Platform: A
/// Delegate's Code"; capability delegates.parts): a void*, null for a null delegate, the same for one function whatever its
/// target, a virtual function's as the delegate resolved it when it was made, as FunctionCode gives it. Of a delegate without
/// a target, a combined one or one of native code, the address of the platform's code that calls on.
/// </summary>
public sealed record DelegateCode(Expr Delegate) : Expr;
/// <summary>
/// A delegate's target as a void*, Delphi's TMethod.Data of a method pointer (TO-DO-PAS "Platform: A Delegate's Code";
/// capability delegates.parts): null for a null delegate and for one without a target.
/// </summary>
public sealed record DelegateTarget(Expr Delegate) : Expr;
/// <summary>
/// A delegate of Type made of a code address and a target, Delphi's TNotifyEvent(M) of a TMethod (TO-DO-PAS "Platform: A
/// Delegate's Code"; capability delegates.parts): invoked, it calls Code with Target first and then the delegate's arguments,
/// as a delegate that MakeDelegate made of an instance function on a target calls it. Code is a void*, as DelegateCode or
/// FunctionCode gives it, of a function whose first parameter takes Target and whose others and result are Type's; Target
/// is a void*, which the delegate does not keep alive (a native class object, which is not counted). Null where Code is null.
/// Code is evaluated before Target.
/// </summary>
public sealed record DelegateOf(Expr Code, Expr Target, HType Type) : Expr;
/// <summary>
/// A function's code as a delegate made of it on a target holds it (TO-DO-PAS "Platform: A Delegate's Code"; capability
/// delegates.parts): a void*, what DelegateCode gives of such a delegate and DelegateOf calls; Delphi's @TFoo.Method and
/// a published method's MethodAddress. The function is an instance or a virtual function of a class, or a static function
/// whose first parameter takes a target; a virtual one's is its own code, not its overrides'. TypeArguments name a generic
/// function's instantiation, the function's full instantiation as Call's (Documents/architecture/generics-v1-draft.md,
/// section 12.8); the specialization pass makes it its specialization's, so after it the function is not generic.
/// </summary>
public sealed record FunctionCode(string Function) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
}
/// <summary>new T() on a type parameter with the new() or struct constraint.</summary>
public sealed record NewOf(HType Type) : Expr;
/// <summary>On strings, Add concatenates (a null operand counts as empty), and Eq and Ne compare the code units (null equals only null).</summary>
public sealed record Binary(BinaryOp Op, Expr Left, Expr Right) : Expr;
public sealed record Unary(UnaryOp Op, Expr Operand) : Expr;
/// <summary>
/// A numeric or reference conversion. A reference converted to a class it is not statically known to belong to (a
/// downcast, from a base class, object or an interface) is checked: null passes, and an object of another class
/// fails (Failure.InvalidCast).
/// </summary>
public sealed record Convert(Expr Value, HType To) : Expr;
public sealed record IsInstance(Expr Value, string Class) : Expr;
/// <summary>Condition ? Then : Else; only the chosen branch is evaluated.</summary>
public sealed record Conditional(Expr Condition, Expr Then, Expr Else) : Expr;
/// <summary>
/// Runs Statements, then yields Value: an object initializer (`new C { X = 1 }`) is the new object in a temporary,
/// the assignments of its members, then the temporary. The statements are assignments, expression statements, bindings
/// of by-reference locals (BindRef: C#'s increment whose value is used, of a reference a call returns) and, after the
/// lifetime lowering, releases of the temporaries the expression used.
/// </summary>
public sealed record Sequence(ImmutableArray<Stmt> Statements, Expr Value) : Expr;
/// <summary>Throws Exception where a value of Type is expected (C#'s throw expression); it never yields one.</summary>
public sealed record ThrowExpression(Expr Exception, HType Type) : Expr;
/// <summary>A nullable holding a value.</summary>
public sealed record MakeNullable(Expr Value) : Expr;
/// <summary>Whether a nullable holds a value.</summary>
public sealed record HasValue(Expr Nullable) : Expr;
/// <summary>A nullable's value. Checked, one without a value fails (Failure.NoValue); unchecked, it yields the type's zero.</summary>
public sealed record ValueOf(Expr Nullable, bool Checked) : Expr;
/// <summary>A string's length in UTF-16 code units, an int; a null string fails.</summary>
public sealed record StringLength(Expr String) : Expr;
/// <summary>The code unit at Index, a char; a null string, or an index outside [0, length), fails.</summary>
public sealed record StringChar(Expr String, Expr Index) : Expr;
/// <summary>
/// A new string of Length code units of Source, a string or a char array, from Start: owned. A null Source fails as a
/// null reference, and a range outside it (a negative Start or Length, or one past its end) as an index out of range.
/// </summary>
public sealed record StringOf(Expr Source, Expr Start, Expr Length) : Expr;
/// <summary>
/// Makes the string in Place, a place of a string, its own, and yields the address of its first code unit, a char*, to
/// write its code units through (TO-DO-PAS "Platform: A String's Characters Written in Place"): a string whose count is
/// one is kept, any other (a shared one, a literal, or null) is replaced by a new one of its code units and released.
/// With a Length, the string gets that many code units: one whose count is one and is not shorter is cut where it is,
/// its NUL after the last unit kept; otherwise the new one keeps the units that fit, the others zero. A negative Length
/// fails as an index out of range. A null string counts as empty, so the place then holds a new empty string.
/// </summary>
public sealed record UniqueString(Expr Place, Expr? Length) : Expr;
/// <summary>Yields Value retained. An explicit lifetime operation, which only a module with LifetimesExplicit holds.</summary>
public sealed record Retain(Expr Value) : Expr;
/// <summary>
/// A move out of a place (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"): the place's
/// value, the place left holding its type's zero (Default's), with no retain and no release; the value is the taker's, as a
/// call's result is. Of any type: a reference of a counted or a COM interface, a string, an array, a class's, a delegate, a
/// scalar, a struct whole, its counted parts moved with it, and in a template a type parameter, which the specialization pass
/// closes. Place is a place that an assignment may write (Verifier.IsPlace, NCP0006 otherwise; NCP0043 for a parameter passed
/// in place where in memory), and the value is of its type. Not atomic: a place other threads write takes Atomic's Exchange.
/// The lifetime lowering makes it the hand-over its moves at a last use make, unconditionally: the value loaded with no
/// retain, the zero stored with no release (the LNIR implementation.md, "Moves at a last use"); so it is only in a module whose
/// lifetimes are implicit (NCP0020), and the backend never meets one. Of a struct that names a Finalizer, whoever ends the
/// place later runs the finalizer on the zero. Listed `take place`.
/// </summary>
public sealed record Take(Expr Place) : Expr;
/// <summary>
/// The place of the function's result (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9.2; format 38), in a
/// function whose result is not void and not returned by reference, of the function's result type. Where the result is given
/// (GivenResults.IsGiven: a struct with value hooks), it is the storage the caller gave, begun, which the function writes and
/// neither begins nor ends; otherwise a local the platform makes, of the result's zero, whose value a Return without a value
/// returns (the lowering of given results makes it one). A language whose functions have a result variable (Native Pascal's
/// Result) lowers it to this, so that one body serves an instance whose result is given and one whose result is not. Listed
/// `result-place`.
/// </summary>
public sealed record ResultPlace : Expr;
/// <summary>
/// A call of a function whose result is given, given its storage (Documents/architecture/strings-and-lifetime-v1-draft.md,
/// section 9.3): Call is a Call, a VirtualCall or an Invoke of such a function, Storage a local or a parameter by value of its
/// result type, or ResultPlace, begun, which the callee writes the result into; void, only an expression statement's. Only the platform's
/// lowering of given results writes it (Module.ResultsGiven), where every such call is one. Listed `given <storage> <- <call>`.
/// </summary>
public sealed record GivenCall(Expr Call, Expr Storage) : Expr;
/// <summary>The number of reference-counted objects alive, for leak checks; immortal literals are not counted.</summary>
public sealed record LiveObjects : Expr;

/// <summary>
/// An operation on regions (Documents/architecture/compiler-ownership-v1-draft.md; TO-DO "Self-Hosting: Who Frees Roslyn's
/// Objects (M10)"), each region an i64 handle, 0 none: New makes one; Current is this thread's; Use(r) makes r this thread's,
/// so that the class objects the thread makes are r's; Free(r) finalizes r's objects, releases its memory, and gives the
/// number of references to them it found outside r, which it cleared, once r's holds are released; Hold(r) and Release(r)
/// bracket the work another thread does in r (a thread started, or a task run, while r is current), which Free(r) waits for.
/// </summary>
public sealed record RegionCall(RegionOp Op, ImmutableArray<Expr> Arguments) : Expr;
/// <summary>
/// The runtime name of an object's type, a string: its class's ClassDef.RuntimeName, or for a string, an array or a
/// box, .NET's name of its type (`System.String`, `System.Int32[]`); a null object fails.
/// </summary>
public sealed record TypeNameOf(Expr Instance) : Expr;
/// <summary>The runtime name of a type, as TypeNameOf gives it for its objects: a string constant (C#'s typeof).</summary>
public sealed record TypeName(HType Type) : Expr;
/// <summary>
/// A value's hook run on a place (Documents/architecture/generics-v1-draft.md, section 12.3; capability generics.type-facts):
/// an expression statement, void, in a module that declares generics.templates, which the specialization pass resolves by the
/// place's closed type. On a struct that names the hook: a call of its ValueInitializer (Initialize), Finalizer (Finalize) or
/// Assigner (Assign) on the place, and for Assign on Source, a place of the place's type. On any other type: nothing for
/// Initialize, the place holds the zero; for Finalize the place made its type's zero where the type holds what the lifetime
/// lowering releases, else nothing; an Assign for Assign. Source is null but for Assign.
/// </summary>
public sealed record ValueHook(ValueHookKind Kind, Expr Place, Expr? Source) : Expr;
/// <summary>The hooks ValueHook runs.</summary>
public enum ValueHookKind { Initialize, Finalize, Assign }
/// <summary>
/// What a template asks of a type, a constant of the closed type (Documents/architecture/generics-v1-draft.md, section 12.4;
/// capability generics.type-facts), as TypeFactKind says; in a module that declares generics.templates, which the
/// specialization pass resolves and folds.
/// </summary>
public sealed record TypeFact(TypeFactKind Kind, HType Type) : Expr
{
    /// <summary>The type of a fact of a kind: bool, void* or int.</summary>
    public static HType TypeOf(TypeFactKind kind) => kind switch
    {
        TypeFactKind.TypeInfo => new PointerType(HType.Void),
        TypeFactKind.Kind or TypeFactKind.Form => HType.I32,
        _ => HType.Bool,
    };
}
/// <summary>
/// Initializes, Assigns, Finalizes: whether the type is a struct naming that hook, after empty ones are dropped (a bool).
/// Managed: whether a value of the type needs anything when it ends: a reference the lifetime lowering releases (a string, an
/// array, a delegate, object, a counted class, a counted interface), a struct naming a hook, or a struct, nullable or fixed
/// buffer holding either (a bool). TypeInfo: the address of the type's information, its Module.TypeInfos entry's global, or
/// null (a void*). Kind: that entry's Kind, or -1 (an int). Form: what the type is to the platform (TypeForms; an int).
/// </summary>
public enum TypeFactKind { Initializes, Assigns, Finalizes, Managed, TypeInfo, Kind, Form }
/// <summary>
/// The numbers TypeFact(Form) gives (Documents/architecture/generics-v1-draft.md, section 12.4), by which a language describes
/// a type it has no information of: string 1, object 2, a class 3, a class handle 4, an interface 5, an array 6, a delegate 7,
/// a pointer 8, a struct 9, a nullable 10, a vector 11; a primitive Primitive plus its PrimitiveKind, an enum Enum plus its
/// underlying type's; a DistinctType its underlying type's; 0 for any other.
/// </summary>
public static class TypeForms
{
    public const int None = 0, String = 1, Object = 2, Class = 3, ClassHandle = 4, Interface = 5, Array = 6, Delegate = 7, Pointer = 8,
        Struct = 9, Nullable = 10, Vector = 11, Primitive = 16, Enum = 48;

    /// <summary>The form of a closed type.</summary>
    public static int Of(HType type) => type switch
    {
        StringType => String,
        ObjectType => Object,
        ClassType => Class,
        ClassHandleType => ClassHandle,
        InterfaceType => Interface,
        ArrayType => Array,
        DelegateType => Delegate,
        PointerType => Pointer,
        StructType => Struct,
        NullableType => Nullable,
        VectorType => Vector,
        PrimitiveType p => Primitive + (int)p.Kind,
        EnumType e => Enum + (int)e.Underlying.Kind,
        DistinctType d => Of(d.Underlying),
        _ => None,
    };
}
/// <summary>A new box holding a copy of a primitive value, as an object (NC-007 Rev. 2); reference counted.</summary>
public sealed record Box(Expr Value) : Expr
{
    /// <summary>The enum the value is of, which the box keeps (`o is Color`); null for a primitive.</summary>
    public EnumType? Enum { get; init; }
}
/// <summary>The value in a box of Type; a null object fails as a null reference, anything else as an invalid cast.</summary>
public sealed record Unbox(Expr Object, HType Type) : Expr;
/// <summary>Whether a reference is an instance of Type: a class (as IsInstance), a string, or a box of a primitive; false for null.</summary>
public sealed record TypeTest(Expr Value, HType Type) : Expr
{
    /// <summary>
    /// Against an array type of interfaces or object: whether the reference is such an array natively as it is, where the
    /// language's answer (false otherwise) takes an array that is one only by a change of its elements' representation too (a
    /// Cat[] is an IAnimal[], an IAnimal[] an object[]), which a conversion to the type then refuses (TO-DO "Native C#: Variance
    /// in Type Tests"). For a language's own library, whose fast paths for arrays fall back on other paths.
    /// </summary>
    public bool AsItIs { get; init; }
}
/// <summary>A hash of an object's identity, an int, the same for the object's whole life; a null object fails.</summary>
public sealed record IdentityHash(Expr Instance) : Expr;
/// <summary>A value's bits as another primitive type of its size: i64, u64 and f64; i32, u32 and f32 (BitConverter).</summary>
public sealed record BitCast(Expr Value, HType To) : Expr;
/// <summary>
/// The square root of a double or a float, of its type, correctly rounded as IEEE 754 requires (Math.Sqrt; TO-DO "M6: Binder: .NET Members III"):
/// NaN for a negative number or NaN, -0 for -0.
/// </summary>
public sealed record SquareRoot(Expr Value) : Expr;
/// <summary>
/// X * Y + Z rounded once, as IEEE 754's fusedMultiplyAdd, of three doubles or three floats, of their type, by the processor's
/// FMA instruction (TO-DO "Native C#: The Core's Math at Speed"). Baseline x86-64 has none: a module evaluates it only where
/// SystemValue(ProcessorFeatures) has ProcessorFeature.Fma, and keeps a computation of its own for the other processors.
/// </summary>
public sealed record FusedMultiplyAdd(Expr X, Expr Y, Expr Z) : Expr;
/// <summary>
/// The high 64 bits of the 128-bit product of two ulongs, a ulong (C#'s Math.BigMul; TO-DO "Native C#: The Core's Math at
/// Speed"): one instruction on x64, where the product's halves by 32 bits take a dozen.
/// </summary>
public sealed record MultiplyHigh(Expr Left, Expr Right) : Expr;
/// <summary>
/// The count of a uint's or a ulong's leading zero bits, an int, its width for zero (TO-DO "Native C#: The Core's Math at
/// Speed"): a few instructions, where a search by halves takes six tests.
/// </summary>
public sealed record LeadingZeroCount(Expr Value) : Expr;
/// <summary>A vector of its elements, each given, or one given for all (C#'s Vector128.Create).</summary>
public sealed record MakeVector(VectorType Type, ImmutableArray<Expr> Elements) : Expr;
/// <summary>A vector's element at an index; one outside it fails as ArgumentOutOfRange, as .NET's GetElement.</summary>
public sealed record VectorElement(Expr Vector, Expr Index) : Expr;
/// <summary>The address of a place (C#'s &amp;x): a pointer to its type, or for a fixed-size buffer to its element.</summary>
public sealed record AddressOf(Expr Place) : Expr;
/// <summary>What a pointer points to (C#'s *p, p[i], p-&gt;f): a place, read and written without assuming alignment.</summary>
public sealed record Deref(Expr Pointer) : Expr;
/// <summary>Count elements on the stack, zeroed, for the rest of the function (C#'s stackalloc): a pointer to the first.</summary>
public sealed record StackAlloc(HType Element, Expr Count) : Expr;
/// <summary>The bytes a value of a type takes (sizeof, Unsafe.SizeOf): an int constant once the type is closed.</summary>
public sealed record SizeOf(HType Type) : Expr;
/// <summary>
/// The byte offset of a field in an object of a class, its descriptor word counted, the class's own field of that name or else its
/// nearest base's, or in a struct (the across draft's 8.10, item 9): an int constant once the type is closed, as SizeOf is. Pascal's
/// run-time type information takes a field's offset so where the class has an ancestor of another language.
/// </summary>
public sealed record FieldOffset(HType Type, string Field) : Expr;
/// <summary>A value of the system the program runs on (Environment, RuntimeHelpers), as SystemValueKind says.</summary>
public sealed record SystemValue(SystemValueKind Kind) : Expr;
/// <summary>Whether a type is a reference or a struct with one in it, at any depth (RuntimeHelpers.IsReferenceOrContainsReferences): a constant once the type is closed.</summary>
public sealed record ContainsReferences(HType Type) : Expr;
/// <summary>
/// Whether a type is a value type: a primitive, an enum, a struct, a vector or a nullable value (C#'s
/// typeof(T).IsValueType; TO-DO "M6: Binder: .NET Types the Binder Uses"): a constant once the type is closed.
/// </summary>
public sealed record IsValueType(HType Type) : Expr;
/// <summary>
/// An atomic operation (TO-DO "Async and Await"; Documents/architecture/threads-and-async-v1-draft.md, section 2) on
/// a place of a 32- or 64-bit integer, a pointer, a float, a double or a reference (an interface's, a pair, under a lock
/// the backend keeps), and but for Add, And and Or of an 8- or 16-bit integer, a char or a bool, as AtomicOp says: Read gives its value, Write stores Value, Exchange stores Value and gives the old value,
/// CompareExchange stores Value where the place holds Comparand and gives the old value either way, Add, And and Or
/// (integers only) combine Value into it and give the old value; Fence, with no place, orders memory alone. Read
/// orders as an acquire, Write as a release, the others sequentially. A counted reference stored is retained, and one
/// that Exchange or CompareExchange gives is the caller's, as a call's result is.
/// </summary>
public sealed record Atomic(AtomicOp Op, Expr? Place, Expr? Value, Expr? Comparand) : Expr;
/// <summary>
/// The address of a function for the system to call (C#'s &amp;Method of an [UnmanagedCallersOnly] method; TO-DO
/// "Async and Await"): a void*. The function is static, and its parameters and result are integers, pointers or void;
/// nothing thrown may leave it. TypeArguments name a generic function's instantiation, as FunctionCode's do, which the
/// specialization pass makes its specialization's (Documents/architecture/generics-v1-draft.md, section 12.8).
/// </summary>
public sealed record FunctionAddress(string Function) : Expr
{
    public ImmutableArray<HType> TypeArguments { get; init; } = Empty<HType>.Array;
}
/// <summary>
/// An operation on the element type of arrays at run time, as ElementTypeOp says (TO-DO "Native C#: Array's Forms of
/// System.Array"; the object ABI's section 4, word 72): .NET's members of System.Array that copy, clone and make arrays whose
/// element types the program knows only at run time. An element type is a void*, the descriptor of its arrays, whose record of
/// the element type the backend makes for each array type of the image: what kind of type it is (ElementKinds), its size, its
/// identity, and the interfaces an interface converts to.
/// </summary>
public sealed record ElementTypeCall(ElementTypeOp Op, ImmutableArray<Expr> Arguments) : Expr
{
    /// <summary>An element type's type: a void*.</summary>
    public static readonly HType Handle = new PointerType(HType.Void);

    /// <summary>The types of the operation's arguments, in order.</summary>
    public static HType[] ArgumentTypes(ElementTypeOp op) => op switch
    {
        ElementTypeOp.Of => [HType.Object],
        ElementTypeOp.Named => [HType.String],
        ElementTypeOp.Kind => [Handle],
        ElementTypeOp.NewArray => [Handle, HType.I32],
        ElementTypeOp.IsInstance => [Handle, HType.Object],
        _ => [Handle, Handle],
    };

    /// <summary>The type of the operation's result.</summary>
    public static HType ResultType(ElementTypeOp op) => op switch
    {
        ElementTypeOp.Of or ElementTypeOp.Named => Handle,
        ElementTypeOp.Kind => HType.I32,
        ElementTypeOp.NewArray => HType.Object,
        _ => HType.Bool,
    };
}

/// <summary>
/// ElementTypeCall's operations, by their arguments and result. Of(object array): the element type of an array, an object that is
/// one, not null (void*). Named(string name): the element type of the arrays of a runtime name (System.Int32[]) among those the
/// image makes, or null (void*). Kind(void* type): what the element type is, as ElementKinds numbers it (int). NewArray(void* type,
/// int length): a new array of the element type, zeroed, an object; a negative length fails as Overflow. IsInstance(void* type,
/// object value): whether an object, not null, is of the element type: of the class or one derived from it, of a type that
/// implements the interface, or a box of the value type itself (of a nullable's value type) (bool). Converts(void* from, void* to):
/// whether a value of the first converts to the second by reference or by boxing, as .NET's CanCastTo of two element types (bool).
/// </summary>
public enum ElementTypeOp { Of, Named, Kind, NewArray, IsInstance, Converts }

/// <summary>
/// The kinds of element types that ElementTypeCall's Kind gives: a reference type of one word (a class, string, an array, a
/// delegate, object); an interface; a value type of no primitive kind (a struct, a vector, a pointer); a nullable value; a
/// primitive type, Primitive plus its PrimitiveKind; an enum, Enum plus its underlying type's PrimitiveKind.
/// </summary>
public static class ElementKinds
{
    public const int Reference = 0, Interface = 1, Value = 2, Nullable = 3, Primitive = 16, Enum = 48;

    /// <summary>The kind of an element type of a closed array type.</summary>
    public static int Of(HType element) => element switch
    {
        InterfaceType => Interface,
        NullableType => Nullable,
        EnumType e => Enum + (int)e.Underlying.Kind,
        PrimitiveType p => Primitive + (int)p.Kind,
        _ when element.IsReference => Reference,
        _ => Value,
    };
}

/// <summary>Atomic's operations.</summary>
public enum AtomicOp { Read, Write, Exchange, CompareExchange, Add, And, Or, Fence }

/// <summary>
/// TickCount:milliseconds since the system started (i64). ProcessorCount: the processors the program may run on
/// (i32). StackAvailable: the bytes left on the thread's stack below the caller (i64). ImageBase: the address the image
/// was loaded at, its module handle (i64; Pascal's HInstance, TO-DO "Platform: DLLs Loaded by Any Program").
/// </summary>
public enum SystemValueKind { TickCount, ProcessorCount, StackAvailable, ModulePath, Committed, ImageBase, ProcessorFeatures }

/// <summary>
/// The bits of SystemValue(ProcessorFeatures), a long: the features of the processor running the program that baseline x86-64
/// lacks and that a module may use where it has them (TO-DO "Native C#: The Core's Math at Speed").
/// </summary>
public static class ProcessorFeature
{
    /// <summary>FMA3, with AVX's registers saved by the operating system: FusedMultiplyAdd may be evaluated.</summary>
    public const long Fma = 1;
}

/// <summary>The operations on regions (RegionCall).</summary>
public enum RegionOp { New, Current, Use, Free, Hold, Release }

public enum BinaryOp { Add, Sub, Mul, Div, Rem, And, Or, Xor, Shl, Shr, Eq, Ne, Lt, Le, Gt, Ge, LogicalAnd, LogicalOr }
public enum UnaryOp { Neg, Not, BitNot }

/// <summary>The capabilities a module can require (frontend contract draft, section 3).</summary>
public static class Capabilities
{
    public const string Exceptions = "exceptions";
    public const string ExceptionFilters = "exceptions.filters";
    /// <summary>
    /// The module's language takes the processor's access violations as its failures (Documents/architecture/access-violation-v1-draft.md,
    /// sections 5.2 and 6.1): the image converts a fault in its own code into the module's class for Failure.NullReference (below
    /// 64 KB) or Failure.AccessViolation, raised where the fault happened, and compiles the try statements that can take it as
    /// asynchronous regions. A module that names a class for AccessViolation, or a FailureClass.FaultConstructor, uses it.
    /// </summary>
    public const string ExceptionFaults = "exceptions.faults";
    public const string OwnershipFree = "ownership.free";
    public const string VirtualDispatch = "dispatch.virtual";
    public const string Strings = "strings";
    public const string Arrays = "arrays";
    /// <summary>Generic definitions, which NativeCompiler.Generics specializes before anything else lowers the module.</summary>
    public const string GenericTemplates = "generics.templates";
    /// <summary>Virtual functions with type parameters of their own, which the specialization pass makes one slot per instantiation.</summary>
    public const string GenericVirtualMethods = "generics.virtual-methods";
    /// <summary>
    /// What a language's templates ask of their type arguments (Documents/architecture/generics-v1-draft.md, section 12): ValueHook
    /// and TypeFact, which the specialization pass resolves, a struct's ValueInitializer and Assigner, and the module's TypeInfos.
    /// </summary>
    public const string GenericTypeFacts = "generics.type-facts";
    /// <summary>
    /// Parameters passed in place where their type's values live in memory, else by value (Parameter.InPlaceWhereInMemory), which
    /// the specialization pass resolves in every function: its result never declares it, so the verifier refuses one left (NCP0043).
    /// </summary>
    public const string InPlaceParameters = "parameters.in-place-where-in-memory";
    public const string Delegates = "delegates";
    /// <summary>A delegate's parts, its code and its target, and a delegate made of them (DelegateCode, DelegateTarget, DelegateOf, FunctionCode).</summary>
    public const string DelegateParts = "delegates.parts";
    /// <summary>
    /// Class handles (Documents/architecture/object-model-v1-draft.md, section 4.2): the type class(C), ClassHandle, ClassOf,
    /// NewThrough, BeginInstance, ClassHandleCall and class-side virtual functions.
    /// </summary>
    public const string ClassHandles = "classes.handles";
    /// <summary>
    /// Globals of constant bytes (Global.Data), read-only ones among them (Global.ReadOnly; Documents/architecture/core-math-library-v1-draft.md,
    /// section 5.2): a constant table in the image, made at no cost when the program starts and never counted.
    /// </summary>
    public const string GlobalData = "globals.data";

    // A language's own features (the frontend contract draft, section 3.2): each is HNIR any frontend may use,
    // added for one language, which a platform for another target may lack.

    /// <summary>Message methods (ClassDef.Messages, Delphi's message handlers) and the search of their tables (ClassHandleOp.Dispatch).</summary>
    public const string MessageMethods = "classes.messages";
    /// <summary>Virtual constructors (Function.Constructs, Delphi's), which New and NewThrough run.</summary>
    public const string VirtualConstructors = "classes.virtual-constructors";
    /// <summary>Interfaces a class answers through a getter (ClassDef.Delegations, Delphi's implements).</summary>
    public const string InterfaceDelegation = "interfaces.delegation";
    /// <summary>COM interfaces (InterfaceDef.ComId) and the search of a class's COM tables (ClassHandleOp.FirstComInterface).</summary>
    public const string ComInterfaces = "interfaces.com";
    /// <summary>Structs whose values end by their own code (StructDef.Finalizer, Pascal's managed records).</summary>
    public const string StructFinalizers = "structs.finalizers";
    /// <summary>Functions in which a load or a store through null is the processor's fault (Function.NullPointersFault, Delphi's).</summary>
    public const string NullPointersFault = "pointers.null-faults";
    /// <summary>Uncounted bitwise stores through pointers into unmanaged memory (StoreUncounted; Documents/architecture/uncounted-reference-store-v1-draft.md).</summary>
    public const string UncountedStore = "ownership.uncounted-store";
}

/// <summary>Type arguments and their substitution in generic templates (Documents/architecture/generics-v1-draft.md).</summary>
public static class Generic
{
    /// <summary>A definition's type parameters as types: how a template refers to its own instantiation.</summary>
    public static ImmutableArray<HType> ParameterTypes(ImmutableArray<TypeParameterDef> parameters)
    {
        // None for a definition that is not generic, as every one of a specialized module is, without a query; the array made is
        // the result's, not copied (natively a spread of it went through a list into a new array).
        if (parameters.IsEmpty) return Empty<HType>.Array;
        var types = new HType[parameters.Length];
        for (var i = 0; i < types.Length; i++) types[i] = new TypeParameterType(parameters[i].Name);
        return System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsImmutableArray(types);
    }

    /// <summary>
    /// Each type parameter mapped to its type argument, for as many as both have. It and Substitute are made without
    /// LINQ or lambdas: every stage calls them, and natively nothing they made for an answer is freed (TO-DO
    /// "Self-Hosting: The Compiler's Memory").
    /// </summary>
    public static Dictionary<string, HType> Map(ImmutableArray<TypeParameterDef> parameters, ImmutableArray<HType> arguments)
    {
        var map = new Dictionary<string, HType>(StringComparer.Ordinal);
        for (int i = 0; i < parameters.Length && i < arguments.Length; i++) map.Add(parameters[i].Name, arguments[i]);
        return map;
    }

    /// <summary>
    /// A type with the mapped type parameters replaced by their arguments: the type of a value, so a type parameter's
    /// enum argument is its underlying type, while the type arguments inside it keep their enums (SubstituteArgument). A type
    /// in which nothing is replaced is the type itself, not a copy: natively a copy of every type of a template, its array
    /// of type arguments with it, was much of what the specializer and the verifier allocated (TO-DO "Self-Hosting: The
    /// Compiler's Own Allocations").
    /// </summary>
    public static HType Substitute(HType type, IReadOnlyDictionary<string, HType> map)
    {
        if (map.Count == 0) return type;
        switch (type)
        {
            case TypeParameterType p:
                return map.TryGetValue(p.Name, out var argument) ? Valued(argument) : p;
            case DistinctType d:
            {
                // As a type argument it keeps its identity: its parts substituted, its underlying type as a value's.
                var (underlying, typeArguments) = (Substitute(d.Underlying, map), Substituted(d.TypeArguments, map, arguments: true));
                return ReferenceEquals(underlying, d.Underlying) && typeArguments == d.TypeArguments ? d : d with { Underlying = underlying, TypeArguments = typeArguments };
            }
            case ClassType { TypeArguments.IsEmpty: false } c:
            {
                var typeArguments = Substituted(c.TypeArguments, map, arguments: true);
                return typeArguments == c.TypeArguments ? c : c with { TypeArguments = typeArguments };
            }
            case StructType { TypeArguments.IsEmpty: false } s:
            {
                var typeArguments = Substituted(s.TypeArguments, map, arguments: true);
                return typeArguments == s.TypeArguments ? s : s with { TypeArguments = typeArguments };
            }
            case ClassHandleType { TypeArguments.IsEmpty: false } h:
            {
                var typeArguments = Substituted(h.TypeArguments, map, arguments: true);
                return typeArguments == h.TypeArguments ? h : h with { TypeArguments = typeArguments };
            }
            case InterfaceType { TypeArguments.IsEmpty: false } i:
            {
                var typeArguments = Substituted(i.TypeArguments, map, arguments: true);
                return typeArguments == i.TypeArguments ? i : i with { TypeArguments = typeArguments };
            }
            case ArrayType a:
            {
                // An enum element keeps its identity; a DistinctType's, at any depth of arrays, is its underlying type
                // (Documents/architecture/generics-v1-draft.md, section 12.2): `T[]` at T := Unit.TCount[] is i32[][].
                var element = Element(SubstituteArgument(a.Element, map));
                return ReferenceEquals(element, a.Element) ? a : new ArrayType(element);
            }
            case NullableType n:
            {
                var value = Substitute(n.Value, map);
                return ReferenceEquals(value, n.Value) ? n : new NullableType(value);
            }
            case DelegateType d:
            {
                var (parameters, returned) = (Substituted(d.Parameters, map, arguments: false), Substitute(d.Return, map));
                return parameters == d.Parameters && ReferenceEquals(returned, d.Return) ? d : d with { Parameters = parameters, Return = returned };
            }
            case PointerType p:
            {
                var element = Substitute(p.Element, map);
                return ReferenceEquals(element, p.Element) ? p : new PointerType(element);
            }
            case VectorType v:
            {
                var element = Substitute(v.Element, map);
                return ReferenceEquals(element, v.Element) ? v : v with { Element = element };
            }
            case FixedBufferType f:
            {
                var element = Substitute(f.Element, map);
                return ReferenceEquals(element, f.Element) ? f : f with { Element = element };
            }
            default:
                return type;
        }
    }

    /// <summary>
    /// Types with the mapped type parameters replaced: as type arguments (SubstituteArgument), or as values' types (Substitute);
    /// the types themselves where none is replaced. The array made is the result's, not copied: natively a spread of it went
    /// through a list, grown, into a new array, five allocations for one, the most the specializer and the verifier made after
    /// the empty arrays (TO-DO "Self-Hosting: The Compiler's Own Allocations").
    /// </summary>
    static ImmutableArray<HType> Substituted(ImmutableArray<HType> types, IReadOnlyDictionary<string, HType> map, bool arguments)
    {
        HType[]? substituted = null;
        for (int i = 0; i < types.Length; i++)
        {
            var type = arguments ? SubstituteArgument(types[i], map) : Substitute(types[i], map);
            if (substituted is null)
            {
                if (ReferenceEquals(type, types[i])) continue;
                substituted = new HType[types.Length];
                for (var k = 0; k < i; k++) substituted[k] = types[k];
            }
            substituted[i] = type;
        }
        return substituted is null ? types : System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsImmutableArray(substituted);
    }

    /// <summary>
    /// A type argument with the mapped type parameters replaced: an enum argument keeps its identity, and a DistinctType its, as
    /// an array's element too, at any depth of arrays (`T[]` at T := Unit.TCount is Unit.TCount[]; Documents/architecture/
    /// generics-v1-draft.md, section 12.2).
    /// </summary>
    public static HType SubstituteArgument(HType type, IReadOnlyDictionary<string, HType> map)
    {
        if (type is TypeParameterType p) return map.TryGetValue(p.Name, out var argument) ? argument : p;
        if (type is not ArrayType a) return Substitute(type, map);
        var element = SubstituteArgument(a.Element, map);
        return ReferenceEquals(element, a.Element) ? a : new ArrayType(element);
    }

    /// <summary>
    /// A type argument as the type of a value: an enum's underlying integer, a DistinctType's underlying type as a value's, an
    /// array's elements as values (Element; Documents/architecture/generics-v1-draft.md, section 12.2); any other type itself.
    /// </summary>
    public static HType Valued(HType argument) => argument switch
    {
        EnumType e => e.Underlying,
        DistinctType d => Valued(d.Underlying),
        ArrayType a => Values(a),
        _ => argument,
    };

    /// <summary>
    /// A type argument as what a value of it is, an enum's identity kept, which boxes and type tests need: a DistinctType its
    /// underlying type, at its top and as an array's element at any depth (section 12.2); any other type itself.
    /// </summary>
    public static HType Plain(HType argument)
    {
        while (argument is DistinctType distinct) argument = distinct.Underlying;
        return argument is ArrayType a ? Values(a) : argument;
    }

    /// <summary>An array as the type of a value: its elements as values (Element); the array itself where they are already.</summary>
    static ArrayType Values(ArrayType a)
    {
        var element = Element(a.Element);
        return ReferenceEquals(element, a.Element) ? a : new ArrayType(element);
    }

    /// <summary>
    /// An array's element as the elements are as values: a DistinctType its underlying type, an array of them so in turn, at any
    /// depth; an enum kept, as the array keeps it (ArrayType.Value); the element itself where nothing changes.
    /// </summary>
    static HType Element(HType element) => element switch
    {
        DistinctType d => d.Underlying,
        ArrayType inner => Values(inner),
        _ => element,
    };

    /// <summary>
    /// An interface's bases and theirs, each once, as the interface with its type arguments constructs them: each
    /// direct base, then that base's own bases, depth first. A reference to the interface converts to each; the
    /// backend keeps the same object's tables for them, in this order, below its table's header. An interface the
    /// module does not define, and a cycle, end the walk; the verifier reports them (NCP0005).
    /// </summary>
    public static List<InterfaceType> Bases(InterfaceType i, IReadOnlyDictionary<string, InterfaceDef> interfaces)
    {
        var bases = new List<InterfaceType>();
        void Add(InterfaceType t)
        {
            if (!interfaces.TryGetValue(t.Name, out var definition)) return;
            var map = Map(definition.TypeParameters, t.TypeArguments);
            foreach (var b in definition.Bases)
                if (Substitute(b, map) is InterfaceType based && based.Name != i.Name && !bases.Contains(based))
                {
                    bases.Add(based);
                    Add(based);
                }
        }
        Add(i);
        return bases;
    }

    /// <summary>
    /// Type arguments as they follow a name in HNIR's text: `Box<T>[int]`; nothing for none. Joined without a builder: the
    /// specializer names every instantiation by it, and the builder made it a third of the pass natively (TO-DO "Self-Hosting:
    /// Specialization and HNIR's Forms Natively at Speed").
    /// </summary>
    public static string Display(ImmutableArray<HType> arguments)
    {
        if (arguments.IsEmpty) return "";
        var text = "[" + arguments[0].ToString();
        for (var i = 1; i < arguments.Length; i++) text = text + ", " + arguments[i].ToString();
        return text + "]";
    }
}

/// <summary>
/// The names closed types report at run time, as .NET's Type.ToString() writes them (TO-DO "M6: Binder: Type Reflection"):
/// System.Int32, System.String[], System.Nullable`1[System.Int32], a class's, struct's or interface's RuntimeName (an
/// instantiation's with its arguments' names, which the specialization pass writes), an enum's its EnumType's Name. The
/// core's RuntimeType reads their structure from them.
/// </summary>
public static class RuntimeNames
{
    /// <summary>A closed type's name; named defines a class's, struct's or interface's by its HNIR name, or null for Default's.</summary>
    public static string Of(HType type, Func<HType, string?> named) => type switch
    {
        PrimitiveType p => "System." + p.Kind switch
        {
            PrimitiveKind.Bool => "Boolean", PrimitiveKind.Char => "Char", PrimitiveKind.I8 => "SByte", PrimitiveKind.I16 => "Int16",
            PrimitiveKind.I32 => "Int32", PrimitiveKind.I64 => "Int64", PrimitiveKind.U8 => "Byte", PrimitiveKind.U16 => "UInt16",
            PrimitiveKind.U32 => "UInt32", PrimitiveKind.U64 => "UInt64", PrimitiveKind.F32 => "Single", PrimitiveKind.F64 => "Double",
            PrimitiveKind.NInt => "IntPtr", _ => "UIntPtr",
        },
        StringType => "System.String",
        ObjectType => "System.Object",
        ArrayType a => Of(a.Element, named) + "[]",
        PointerType p => Of(p.Element, named) + "*",
        NullableType n => "System.Nullable`1[" + Of(n.Value, named) + "]",
        VectorType v => $"System.Runtime.Intrinsics.Vector{v.Bits}`1[" + Of(v.Element, named) + "]",
        ClassType c => named(c) ?? Default(c.Name),
        StructType s => named(s) ?? Default(s.Name),
        InterfaceType i => named(i) ?? Default(i.Name),
        EnumType e => e.Name,
        DistinctType d => d.TypeArguments.IsEmpty ? d.Name : Instance(d.Name, d.TypeArguments.Select(a => Of(a, named))),
        _ => type.ToString(),
    };

    /// <summary>
    /// The runtime name of a definition named by its C# display (System.Collections.Generic.IEnumerable&lt;T&gt;), where its
    /// frontend gave it none: the display before its type parameters, with their count (IEnumerable`1).
    /// </summary>
    public static string Default(string name)
    {
        int open = name.IndexOf('<');
        if (open < 0 || !name.EndsWith('>')) return name;
        int count = 1, depth = 0;
        for (int i = open + 1; i < name.Length - 1; i++)
            if (name[i] == '<') depth++;
            else if (name[i] == '>') depth--;
            else if (name[i] == ',' && depth == 0) count++;
        return name[..open] + "`" + count;
    }

    /// <summary>
    /// An instantiation's name: its definition's and its arguments', as .NET's ToString writes them (Box`1[System.Int32,System.String]).
    /// A definition's name that is a pattern, holding {0}, {1}, … (a struct that stands for a rectangular array: `{0}[,]`; TO-DO "Native
    /// C#: Rectangular Arrays as Values of Type Parameters"), is its instantiations' names with their arguments' names in those places.
    /// </summary>
    public static string Instance(string definition, IEnumerable<string> arguments) => Instance(definition, arguments, null);

    /// <summary>
    /// An instantiation's name, as Instance's, where a pattern's {N:d} is the argument's described name (Documents/architecture/
    /// generics-v1-draft.md, section 12.5): described's, where given, else its runtime name, as {N} is.
    /// </summary>
    public static string Instance(string definition, IEnumerable<string> arguments, IReadOnlyList<string>? described)
    {
        if (!IsPattern(definition)) return definition + "[" + string.Join(",", arguments) + "]";
        var names = arguments.ToList();
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < definition.Length; i++)
        {
            int close = Placeholder(definition, i, out var index, out var isDescribed);
            if (close > i && index < names.Count)
            {
                text.Append(isDescribed && described is not null && index < described.Count ? described[index] : names[index]);
                i = close;
            }
            else text.Append(definition[i]);
        }
        return text.ToString();
    }

    /// <summary>Whether a definition's name is a pattern of its instantiations' names: it holds {0} or {0:d}.</summary>
    public static bool IsPattern(string definition) =>
        definition.IndexOf("{0}", StringComparison.Ordinal) >= 0 || definition.IndexOf("{0:d}", StringComparison.Ordinal) >= 0;

    /// <summary>The argument indices of a pattern's placeholders, {N} and {N:d}, in their order.</summary>
    public static List<int> Placeholders(string pattern)
    {
        var indices = new List<int>();
        for (int i = 0; i < pattern.Length; i++)
        {
            int close = Placeholder(pattern, i, out var index, out _);
            if (close <= i) continue;
            indices.Add(index);
            i = close;
        }
        return indices;
    }

    /// <summary>
    /// The placeholder {N} or {N:d} at a position of a pattern: the position of its closing brace, its index and whether it asks
    /// for the described name; -1 where none is there.
    /// </summary>
    static int Placeholder(string pattern, int at, out int index, out bool described)
    {
        index = -1;
        described = false;
        if (pattern[at] != '{') return -1;
        int close = pattern.IndexOf('}', at);
        if (close < 0) return -1;
        int digitsEnd = close;
        if (close - at > 2 && pattern[close - 2] == ':' && pattern[close - 1] == 'd')
        {
            described = true;
            digitsEnd = close - 2;
        }
        if (digitsEnd == at + 1) return -1;
        int value = 0;
        for (int k = at + 1; k < digitsEnd; k++)
        {
            if (pattern[k] < '0' || pattern[k] > '9') return -1;
            value = value * 10 + (pattern[k] - '0');
        }
        index = value;
        return close;
    }
}
