// What a name means: its symbol; and what an expression gives: its operand.
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

internal enum SymbolKind { Typedef, Object, Function, EnumConstant }

/// <summary>An ordinary identifier: a typedef name, an object, a function or an enumeration's constant.</summary>
internal sealed class Symbol(string name, SymbolKind kind, CType type)
{
    public string Name { get; } = name;
    public SymbolKind Kind { get; } = kind;
    public CType Type { get; set; } = type;
    /// <summary>For an enumeration's constant, its value.</summary>
    public long Value { get; init; }
    /// <summary>For an object of a function, the local or parameter it is in; null for a static one and a function.</summary>
    public Expr? Local { get; init; }
    /// <summary>For a static object or a function: the program's, by which the units' declarations of one name are one.</summary>
    public Linked? Linked { get; init; }
}

/// <summary>A function or a static object of the program, which several declarations may name.</summary>
internal sealed class Linked(string name, string hnirName, bool isExternal)
{
    public string Name { get; } = name;
    public string HnirName { get; } = hnirName;
    /// <summary>Whether other units see it.</summary>
    public bool IsExternal { get; } = isExternal;
    public CType Type { get; set; } = CType.Void;
    public bool IsDefined { get; set; }
    /// <summary>An object declared without an initializer or extern (6.9.2), which is defined, as zeros, if nothing else defines it.</summary>
    public bool IsTentative { get; set; }
    public bool IsThreadLocal { get; set; }
    /// <summary>An object's bytes and the addresses in them, once an initializer gave them.</summary>
    public byte[]? Data { get; set; }
    public List<Relocation> Relocations { get; } = new();
    public Function? Function { get; set; }
    /// <summary>The system library a function is imported from, and its name there.</summary>
    public (string Library, string Name)? Import { get; set; }
    /// <summary>A constant the frontend made, a string or an initializer's image, which the program cannot write.</summary>
    public bool IsReadOnly { get; set; }
    /// <summary>Where it was first used, for the message that nothing defines it.</summary>
    public SourceSpan? Used { get; set; }
    /// <summary>The function of the correctly rounded math library it stands for ([[nc::math("cr_sin")]]).</summary>
    public string? MathName { get; set; }
    /// <summary>Whether an imported function's address is taken, which HNIR gives only of the program's own: a function that calls it stands for it.</summary>
    public bool NeedsForwarder { get; set; }
    /// <summary>The function whose address stands for this one's.</summary>
    public string AddressName => Import is null ? HnirName : HnirName + "$address";
}

/// <summary>An address in an object's data: that of a function or an object, with a distance; or, without one, a number as an address.</summary>
internal readonly record struct Relocation(long At, Linked? Target, long Distance);

/// <summary>A constant's value: an integer's bits, a real, or an address, of a function or an object and a distance or an integer's alone.</summary>
internal readonly record struct Constant(long Bits, double Real, Linked? Target = null)
{
    public static Constant Of(long bits) => new(bits, 0);
    public static Constant Of(double real) => new(0, real);
}

/// <summary>
/// What an expression gives. Its node has no side effects: those of the expression are statements that were written before it, so it is
/// read once, where it is used.
/// </summary>
internal sealed class Operand
{
    public required CType Type { get; init; }
    /// <summary>The value, or, for a place, the place; null for a function's name and for void.</summary>
    public Expr? Node { get; init; }
    /// <summary>Whether it is a place (an lvalue), which can be read, have its address taken and be assigned to.</summary>
    public bool IsPlace { get; init; }
    /// <summary>For a bit-field's place: the member; the node is then its unit's place.</summary>
    public Member? BitField { get; init; }
    /// <summary>For a comparison or a logical operator: the condition its int is 1 for.</summary>
    public Expr? Truth { get; init; }
    public Constant? Constant { get; init; }
    /// <summary>For a function's name, the function.</summary>
    public Linked? Function { get; init; }
    /// <summary>For a place in a static object, the object and the distance in it, which make its address a constant.</summary>
    public (Linked Object, long Distance)? Static { get; init; }
    /// <summary>A null pointer constant (6.3.2.3, 3): an integer constant 0, or one cast to void *.</summary>
    public bool IsNullConstant => Constant is { Target: null, Bits: 0 } && (Type.IsInteger || Type.IsVoidPointer && Type.Element!.Qualifiers == Qualifiers.None);
}
