// Constants (6.6): their values in their types, as HNIR's nodes, and in an object's bytes.
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;

namespace NativeC.Frontend;

internal static class Constants
{
    /// <summary>An integer's bits as its type keeps them: cut to its size, and extended by its sign.</summary>
    public static long Fit(long bits, CType type, TargetLayout layout)
    {
        if (type.Kind == CKind.Bool) return bits != 0 ? 1 : 0;
        if (type.IsPointer) return layout.PointerSize == 4 ? (uint)bits : bits;
        return layout.SizeOf(type) switch
        {
            1 => type.IsUnsigned ? (byte)bits : (sbyte)bits,
            2 => type.IsUnsigned ? (ushort)bits : (short)bits,
            4 => type.IsUnsigned ? (uint)bits : (int)bits,
            _ => bits,
        };
    }

    /// <summary>A constant converted from one type to another; null where only the running program can.</summary>
    public static Constant? Converted(Constant value, CType from, CType to, TargetLayout layout)
    {
        if (value.Target is not null) return to.IsPointer || to.IsInteger && to.Kind != CKind.Bool && layout.SizeOf(to) == layout.PointerSize ? value : to.Kind == CKind.Bool ? Constant.Of(1) : null;
        if (from.IsFloating)
        {
            if (to.IsFloating) return Constant.Of(to.Kind == CKind.Float ? (float)value.Real : value.Real);
            if (to.Kind == CKind.Bool) return Constant.Of(value.Real != 0 ? 1 : 0);
            // Out of the type's range it is undefined (6.3.1.4), and left to the running program.
            if (double.IsNaN(value.Real) || value.Real <= -9223372036854775809.0 || value.Real >= 18446744073709551616.0) return null;
            return Constant.Of(Fit(value.Real >= 9223372036854775808.0 ? unchecked((long)(ulong)value.Real) : (long)value.Real, to, layout));
        }
        if (!to.IsFloating) return value with { Bits = Fit(value.Bits, to, layout) };
        bool unsigned = from.IsUnsigned && layout.SizeOf(from) == 8;
        // Straight to a float, rounded once.
        return Constant.Of(to.Kind == CKind.Float ? unsigned ? (float)(ulong)value.Bits : value.Bits : unsigned ? (ulong)value.Bits : value.Bits);
    }

    /// <summary>The address of a function or an object and a distance; without one, the distance as an address.</summary>
    public static Expr Address(Linked? target, long distance)
    {
        if (target is null) return distance == 0 ? new Default(Nodes.VoidPointer) : new HConvert(new Const(distance, HType.I64), Nodes.VoidPointer);
        return target.Type.Kind == CKind.Function ? new FunctionAddress(target.AddressName) : Nodes.Offset(Nodes.AddressOf(new GlobalRef(target.HnirName)), distance);
    }

    /// <summary>A constant as a node of its type.</summary>
    public static Expr Node(Constant value, CType type, TargetLayout layout)
    {
        if (type.IsPointer) return Address(value.Target, value.Bits);
        var scalar = (PrimitiveType)layout.Scalar(type);
        if (value.Target is not null) return new HConvert(Address(value.Target, value.Bits), scalar);
        long bits = value.Bits;
        return new Const(scalar.Kind switch
        {
            PrimitiveKind.I8 => (sbyte)bits,
            PrimitiveKind.U8 => (byte)bits,
            PrimitiveKind.I16 => (short)bits,
            PrimitiveKind.U16 => (ushort)bits,
            PrimitiveKind.I32 => (int)bits,
            PrimitiveKind.U32 => (uint)bits,
            PrimitiveKind.I64 => bits,
            PrimitiveKind.U64 => (object)(ulong)bits,
            PrimitiveKind.F32 => (float)value.Real,
            _ => value.Real,
        }, scalar);
    }

    /// <summary>Writes a number into an object's bytes; an address is the caller's to keep (Relocation).</summary>
    public static void Write(byte[] data, long at, Constant value, CType type, TargetLayout layout)
    {
        long bits = type.Kind == CKind.Float ? BitConverter.SingleToInt32Bits((float)value.Real) : type.IsFloating ? BitConverter.DoubleToInt64Bits(value.Real) : value.Bits;
        for (int i = 0; i < layout.SizeOf(type); i++) data[at + i] = (byte)(bits >> 8 * i);
    }

    public static Constant Read(byte[] data, long at, CType type, TargetLayout layout)
    {
        long bits = 0;
        int size = (int)layout.SizeOf(type);
        for (int i = 0; i < size; i++) bits |= (long)data[at + i] << 8 * i;
        if (type.Kind == CKind.Float) return Constant.Of((double)BitConverter.Int32BitsToSingle((int)bits));
        return type.IsFloating ? Constant.Of(BitConverter.Int64BitsToDouble(bits)) : Constant.Of(Fit(bits, type, layout));
    }
}
