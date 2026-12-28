// Constant values beside .NET's own (TO-DO-PAS "Native Pascal: Types and Constant Expressions"): a set constant, and nil.
// Integers are long (ulong beyond Int64), reals double, Booleans bool, characters char, strings string, enumerations'
// members their ordinal as long with their type beside them.
namespace NativePascal.Frontend.Symbols;

/// <summary>A set constant: which of the ordinals 0 to 255 it holds.</summary>
public sealed class SetValue : IEquatable<SetValue>
{
    readonly ulong[] bits = new ulong[4];

    public static SetValue Empty => new();

    public bool Contains(int ordinal) => ordinal is >= 0 and <= 255 && (bits[ordinal >> 6] & (1UL << (ordinal & 63))) != 0;

    internal void Add(int ordinal) => bits[ordinal >> 6] |= 1UL << (ordinal & 63);

    public IEnumerable<int> Ordinals
    {
        get
        {
            for (int i = 0; i < 256; i++)
                if (Contains(i)) yield return i;
        }
    }

    public bool IsEmpty => (bits[0] | bits[1] | bits[2] | bits[3]) == 0;

    /// <summary>
    /// The bytes the type dcc64 37.0 gives a set constant that no declaration types spans, the first and how many, which its
    /// SizeOf gives (Binder.FoldSet, FoldBinary); null for [] and an operation of two such, 32 bytes. Not compared.
    /// </summary>
    public (int First, int Count)? Bytes { get; internal set; }

    public SetValue Union(SetValue other) => Combine(other, (a, b) => a | b);
    public SetValue Difference(SetValue other) => Combine(other, (a, b) => a & ~b);
    public SetValue Intersection(SetValue other) => Combine(other, (a, b) => a & b);
    /// <summary>Whether every ordinal of this set is in <paramref name="other"/>.</summary>
    public bool IsSubsetOf(SetValue other) => Difference(other).IsEmpty;

    SetValue Combine(SetValue other, Func<ulong, ulong, ulong> combine)
    {
        var result = new SetValue();
        for (int i = 0; i < 4; i++) result.bits[i] = combine(bits[i], other.bits[i]);
        return result;
    }

    public bool Equals(SetValue? other) => other is not null && bits[0] == other.bits[0] && bits[1] == other.bits[1]
        && bits[2] == other.bits[2] && bits[3] == other.bits[3];

    public override bool Equals(object? obj) => Equals(obj as SetValue);

    public override int GetHashCode() => HashCode.Combine(bits[0], bits[1], bits[2], bits[3]);

    public override string ToString() => "[" + string.Join(", ", Ordinals) + "]";
}

/// <summary>The constant nil.</summary>
public sealed class NilValue
{
    public static NilValue Instance { get; } = new();

    NilValue() { }

    public override string ToString() => "nil";
}

/// <summary>
/// A constant pointer other than nil: an ordinal constant typecast to a pointer type, <c>PChar(10)</c>, as Delphi's
/// <c>MakeIntResource(1)</c> and <c>RT_RCDATA</c> are (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Smaller Constructs").
/// </summary>
public sealed class PointerValue
{
    public PointerValue(ulong address) => Address = address;

    public ulong Address { get; }

    public override bool Equals(object? obj) => obj is PointerValue other && other.Address == Address;

    public override int GetHashCode() => Address.GetHashCode();

    public override string ToString() => "Pointer(" + Address + ")";
}
