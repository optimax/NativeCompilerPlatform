// C's types (6.2.5). A type's qualifiers are part of the object that names it; a struct, a union or an enum is known by its tag's
// object, every other type by its parts.
using System.Text;

namespace NativeC.Frontend;

public enum CKind
{
    Void, Bool, Char, SignedChar, UnsignedChar, Short, UnsignedShort, Int, UnsignedInt, Long, UnsignedLong, LongLong, UnsignedLongLong,
    Float, Double, LongDouble, Enum, Pointer, Array, Function, Struct,
}

[Flags]
public enum Qualifiers { None = 0, Const = 1, Volatile = 2, Restrict = 4, Atomic = 8 }

/// <summary>A member of a struct or a union: where it is, and, for a bit-field, its first bit in the unit there and its width.</summary>
public sealed record Member(string? Name, CType Type, long Offset, int Bit = 0, int? Width = null);

/// <summary>A struct's or a union's tag: its members and layout once its braces were read.</summary>
public sealed class StructTag(string? name, bool isUnion, object? unit = null)
{
    /// <summary>The translation unit it is declared in: two tags of one unit are two types, however alike they are.</summary>
    public object? Unit { get; } = unit;
    public string? Name { get; } = name;
    public bool IsUnion { get; } = isUnion;
    public bool IsComplete { get; set; }
    public List<Member> Members { get; } = new();
    public long Size { get; set; }
    public int Alignment { get; set; } = 1;

    /// <summary>A member by its name, those of unnamed structs and unions among them, with its offset in this one.</summary>
    public Member? Find(string name)
    {
        foreach (var member in Members)
        {
            if (member.Name == name) return member;
            if (member.Name is null && member.Type.Tag?.Find(name) is { } inner) return inner with { Offset = inner.Offset + member.Offset };
        }
        return null;
    }
}

public sealed class EnumTag(string? name)
{
    public string? Name { get; } = name;
    public bool IsComplete { get; set; }
}

public sealed class CType
{
    CType(CKind kind) => Kind = kind;

    public CKind Kind { get; }
    public Qualifiers Qualifiers { get; private init; }
    /// <summary>What a pointer points to, an array holds, or a function returns.</summary>
    public CType? Element { get; private init; }
    /// <summary>An array's length; null for one whose length is not known (int a[]).</summary>
    public long? Length { get; private init; }
    public CType[] Parameters { get; private init; } = [];
    public bool IsVariadic { get; private init; }
    /// <summary>Whether a function was declared with its parameters' types: int f(void), not int f().</summary>
    public bool HasPrototype { get; private init; }
    public StructTag? Tag { get; private init; }
    public EnumTag? EnumTag { get; private init; }

    public static readonly CType Void = new(CKind.Void), Bool = new(CKind.Bool), Char = new(CKind.Char), SignedChar = new(CKind.SignedChar),
        UnsignedChar = new(CKind.UnsignedChar), Short = new(CKind.Short), UnsignedShort = new(CKind.UnsignedShort), Int = new(CKind.Int),
        UnsignedInt = new(CKind.UnsignedInt), Long = new(CKind.Long), UnsignedLong = new(CKind.UnsignedLong), LongLong = new(CKind.LongLong),
        UnsignedLongLong = new(CKind.UnsignedLongLong), Float = new(CKind.Float), Double = new(CKind.Double), LongDouble = new(CKind.LongDouble);

    public static CType Pointer(CType to) => new(CKind.Pointer) { Element = to };
    public static CType Array(CType of, long? length) => new(CKind.Array) { Element = of, Length = length };
    public static CType Function(CType returns, CType[] parameters, bool variadic, bool prototype) =>
        new(CKind.Function) { Element = returns, Parameters = parameters, IsVariadic = variadic, HasPrototype = prototype };
    public static CType Struct(StructTag tag) => new(CKind.Struct) { Tag = tag };
    public static CType Enum(EnumTag tag) => new(CKind.Enum) { EnumTag = tag };

    /// <summary>The type with qualifiers added; an array's are its elements' (6.7.3, 9).</summary>
    public CType With(Qualifiers added)
    {
        if ((Qualifiers | added) == Qualifiers) return this;
        return Kind == CKind.Array ? Array(Element!.With(added), Length) : Copy(Qualifiers | added);
    }

    /// <summary>The type without its own qualifiers, as a value has it.</summary>
    public CType Unqualified => Qualifiers == Qualifiers.None ? this : Copy(Qualifiers.None);

    CType Copy(Qualifiers qualifiers) => new(Kind)
    {
        Qualifiers = qualifiers, Element = Element, Length = Length, Parameters = Parameters, IsVariadic = IsVariadic, HasPrototype = HasPrototype, Tag = Tag, EnumTag = EnumTag,
    };

    public bool IsInteger => Kind is >= CKind.Bool and <= CKind.UnsignedLongLong or CKind.Enum;
    public bool IsFloating => Kind is CKind.Float or CKind.Double or CKind.LongDouble;
    public bool IsArithmetic => IsInteger || IsFloating;
    public bool IsPointer => Kind == CKind.Pointer;
    public bool IsScalar => IsArithmetic || IsPointer;
    public bool IsAggregate => Kind is CKind.Struct or CKind.Array;
    public bool IsVoidPointer => IsPointer && Element!.Kind == CKind.Void;
    /// <summary>Whether objects of it can be made: its size is known, and it is not a function's.</summary>
    public bool IsComplete => Kind switch
    {
        CKind.Void or CKind.Function => false,
        CKind.Array => Length is not null && Element!.IsComplete,
        CKind.Struct => Tag!.IsComplete,
        _ => true,
    };

    public bool IsUnsigned => Kind is CKind.Bool or CKind.UnsignedChar or CKind.UnsignedShort or CKind.UnsignedInt or CKind.UnsignedLong or CKind.UnsignedLongLong;

    /// <summary>Whether two types are compatible (6.2.7), their own qualifiers included.</summary>
    public static bool Compatible(CType a, CType b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a.Qualifiers != b.Qualifiers) return false;
        // An enum is compatible with the int its values are kept in.
        if (a.Kind != b.Kind) return a.Kind == CKind.Enum && b.Kind == CKind.Int || a.Kind == CKind.Int && b.Kind == CKind.Enum;
        switch (a.Kind)
        {
            case CKind.Pointer: return Compatible(a.Element!, b.Element!);
            case CKind.Array: return (a.Length is null || b.Length is null || a.Length == b.Length) && Compatible(a.Element!, b.Element!);
            case CKind.Struct: return SameStruct(a.Tag!, b.Tag!);
            case CKind.Enum: return true;
            case CKind.Function:
                if (!Compatible(a.Element!, b.Element!)) return false;
                if (!a.HasPrototype || !b.HasPrototype) return true;
                if (a.Parameters.Length != b.Parameters.Length || a.IsVariadic != b.IsVariadic) return false;
                for (int i = 0; i < a.Parameters.Length; i++)
                    if (!Compatible(a.Parameters[i].Unqualified, b.Parameters[i].Unqualified)) return false;
                return true;
            default: return true;
        }
    }

    // Structs of one tag, or of two translation units that are written alike (6.2.7, 1): the same members at the same places.
    static bool SameStruct(StructTag a, StructTag b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (ReferenceEquals(a.Unit, b.Unit) || a.Name != b.Name || a.IsUnion != b.IsUnion) return false;
        if (!a.IsComplete || !b.IsComplete) return true;
        if (a.Size != b.Size || a.Members.Count != b.Members.Count) return false;
        for (int i = 0; i < a.Members.Count; i++)
            if (a.Members[i].Name != b.Members[i].Name || a.Members[i].Offset != b.Members[i].Offset || a.Members[i].Width != b.Members[i].Width
                || a.Members[i].Type.ToString() != b.Members[i].Type.ToString()) return false;
        return true;
    }

    /// <summary>The type of two compatible declarations together: an array's length and a function's parameters from whichever has them.</summary>
    public static CType Composite(CType a, CType b)
    {
        if (a.Kind == CKind.Array) return new CType(CKind.Array) { Element = Composite(a.Element!, b.Element!), Length = a.Length ?? b.Length };
        return a.Kind == CKind.Function && !a.HasPrototype ? b : a;
    }

    /// <summary>The type as C writes it, for messages: "const char *", "int (*)(int, ...)".</summary>
    public override string ToString() => Written("");

    string Written(string inner)
    {
        var qualifiers = new StringBuilder();
        if ((Qualifiers & Qualifiers.Const) != 0) qualifiers.Append("const ");
        if ((Qualifiers & Qualifiers.Volatile) != 0) qualifiers.Append("volatile ");
        if ((Qualifiers & Qualifiers.Restrict) != 0) qualifiers.Append("restrict ");
        if ((Qualifiers & Qualifiers.Atomic) != 0) qualifiers.Append("_Atomic ");
        switch (Kind)
        {
            case CKind.Pointer:
                var pointer = "*" + (inner.Length > 0 || qualifiers.Length > 0 ? qualifiers + inner : "");
                return Element!.Written(Element.Kind is CKind.Array or CKind.Function ? "(" + pointer.TrimEnd() + ")" : pointer.TrimEnd());
            case CKind.Array: return Element!.Written($"{inner}[{Length}]");
            case CKind.Function:
                var parameters = string.Join(", ", Parameters.Select(p => p.ToString()));
                return Element!.Written($"{inner}({(Parameters.Length == 0 && HasPrototype ? "void" : parameters)}{(IsVariadic ? ", ..." : "")})");
        }
        var name = Kind switch
        {
            CKind.Struct => (Tag!.IsUnion ? "union " : "struct ") + (Tag.Name ?? "<unnamed>"),
            CKind.Enum => "enum " + (EnumTag!.Name ?? "<unnamed>"),
            CKind.Bool => "_Bool",
            CKind.SignedChar => "signed char",
            CKind.UnsignedChar => "unsigned char",
            CKind.UnsignedShort => "unsigned short",
            CKind.UnsignedInt => "unsigned int",
            CKind.UnsignedLong => "unsigned long",
            CKind.LongLong => "long long",
            CKind.UnsignedLongLong => "unsigned long long",
            CKind.LongDouble => "long double",
            _ => Kind.ToString().ToLowerInvariant(),
        };
        return qualifiers + name + (inner.Length > 0 ? (inner[0] == '[' ? "" : " ") + inner : "");
    }
}
