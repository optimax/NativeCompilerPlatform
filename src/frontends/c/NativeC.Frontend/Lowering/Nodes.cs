// HNIR's nodes as C's lowering uses them: every pointer a void*, addresses with distances in bytes.
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;

namespace NativeC.Frontend;

internal static class Nodes
{
    public static readonly PointerType VoidPointer = new(HType.Void);
    static readonly PointerType bytePointer = new(HType.U8);

    /// <summary>The place of a type at an address.</summary>
    public static Expr At(Expr address, HType type) => new Deref(new HConvert(address, new PointerType(type)));

    /// <summary>A place's address, a void*.</summary>
    public static Expr AddressOf(Expr place) => place is Deref { Pointer: HConvert { Value: var address, To: PointerType } } ? address : new HConvert(new AddressOf(place), VoidPointer);

    /// <summary>An address some bytes further.</summary>
    public static Expr Offset(Expr address, long distance)
    {
        if (distance == 0) return address;
        // One distance after another is one.
        if (address is HConvert { Value: Binary { Op: BinaryOp.Add, Left: var start, Right: Const { Value: long before } } } && start is HConvert { To: PointerType { Element: PrimitiveType { Kind: PrimitiveKind.U8 } } })
            return new HConvert(new Binary(BinaryOp.Add, start, new Const(before + distance, HType.I64)), VoidPointer);
        return Offset(address, new Const(distance, HType.I64));
    }

    /// <summary>An address some bytes further, the distance an I64.</summary>
    public static Expr Offset(Expr address, Expr distance) => new HConvert(new Binary(BinaryOp.Add, new HConvert(address, bytePointer), distance), VoidPointer);

    /// <summary>The bytes from one address to another, an I64.</summary>
    public static Expr Distance(Expr from, Expr to) => new Binary(BinaryOp.Sub, new HConvert(to, bytePointer), new HConvert(from, bytePointer));

    public static Expr Convert(Expr value, HType from, HType to) => from == to ? value : new HConvert(value, to);

    public static Const Int(int value) => new(value, HType.I32);
}
