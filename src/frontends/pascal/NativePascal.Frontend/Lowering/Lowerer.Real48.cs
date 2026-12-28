// Real48 (TO-DO-PAS "Native Pascal: Real48 and raise … at"), Turbo Pascal's real of 6 bytes, as Delphi keeps it: stored
// in its 6 bytes (a struct of its own, $Real48, of three 16-bit words, so that it is laid out and aligned as Delphi's and
// HNIR tells it from any other type) and converted to and from a Double where it is read and written, by System's
// _Real48ToDouble and _DoubleToReal48 (which rounds to its 39 bits, a half to even, and raises EOverflow beyond its
// range). Its arithmetic is the Double's, as the binder types it Extended.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    const string Real48Name = "$Real48";

    /// <summary>Real48's struct, defined when first used.</summary>
    StructType Real48Type()
    {
        if (!structs.ContainsKey(Real48Name))
            structs[Real48Name] = new StructDef(Real48Name, [new Field("W0", HType.U16), new Field("W1", HType.U16), new Field("W2", HType.U16)]);
        return new StructType(Real48Name);
    }

    static bool IsReal48(HType type) => type is StructType { Name: Real48Name };

    /// <summary>A conversion to or from a Real48, through a Double; null where neither type is one, or the other is no number.</summary>
    Expr? Real48Conversion(Expr value, HType from, HType to, SyntaxNode at)
    {
        if (IsReal48(from) && IsReal48(to)) return value;
        if (IsReal48(from))
            return to.IsFloating || IsScaled(to) ? Coerce(SystemCall("_Real48ToDouble", value), HType.F64, to, at) : null;
        if (from.IsFloating || IsScaled(from) || from.IsInteger && from != HType.Bool && from != HType.Char)
            return SystemCall("_DoubleToReal48", Coerce(value, from, HType.F64, at));
        return null;
    }

    /// <summary>
    /// A constant as a Real48: its Double converted when the program runs, one below Real48's range 0 without its sign, as
    /// dcc64 37.0 converts a constant when it compiles (R := -0.0, R := -1e-40 000000000000, where a variable's -0 gives
    /// 000000000080: TO-DO-PAS "Native Pascal: A Real48 Read From a Minus Sign Alone, as dcc64", its probes); null where the
    /// type is not Real48.
    /// </summary>
    Expr? Real48Constant(object value, HType type, SyntaxNode? at)
    {
        if (!IsReal48(type)) return null;
        return value switch
        {
            double real => SystemCall("_DoubleToReal48", new Const(BelowReal48(real) ? 0.0 : real, HType.F64)),
            long integer => SystemCall("_DoubleToReal48", new Const((double)integer, HType.F64)),
            ulong integer => SystemCall("_DoubleToReal48", new Const((double)integer, HType.F64)),
            _ => null,
        };
    }

    /// <summary>Whether a Double is below Real48's range, its exponent's byte 0 after _DoubleToReal48 rounds its fraction.</summary>
    static bool BelowReal48(double real)
    {
        long bits = BitConverter.DoubleToInt64Bits(real);
        int exponent = (int)((bits >> 52) & 0x7FF);
        long fraction = (bits & 0xFFFFFFFFFFFFF) >> 13;
        long rest = bits & 0x1FFF;
        if (rest > 0x1000 || rest == 0x1000 && (fraction & 1) == 1) fraction++;
        if (fraction == 0x8000000000) exponent++;
        return exponent < 0x7FF && exponent - 1023 + 129 <= 0;
    }
}
