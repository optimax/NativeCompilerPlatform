// DivRem (TO-DO "Native C#: DivRem in Generic Math"): Math.DivRem's forms with an out remainder and with a tuple, and
// IBinaryInteger<T>.DivRem of sbyte to ulong, char and the native integers, as .NET's: the quotient by C#'s division (a
// DivideByZeroException for a zero divisor, an OverflowException for the least int, long or nint by -1) and the remainder
// as the dividend less the quotient times the divisor, the narrow types' results truncated to their width.
#nullable enable

namespace NativeCore
{
    static partial class StaticMathMembers
    {
        public static int DivRem(int a, int b, out int result) { int quotient = a / b; result = a - quotient * b; return quotient; }
        public static long DivRem(long a, long b, out long result) { long quotient = a / b; result = a - quotient * b; return quotient; }
        public static (sbyte Quotient, sbyte Remainder) DivRem(sbyte left, sbyte right) { sbyte quotient = unchecked((sbyte)(left / right)); return (quotient, unchecked((sbyte)(left - quotient * right))); }
        public static (byte Quotient, byte Remainder) DivRem(byte left, byte right) { byte quotient = (byte)(left / right); return (quotient, unchecked((byte)(left - quotient * right))); }
        public static (short Quotient, short Remainder) DivRem(short left, short right) { short quotient = unchecked((short)(left / right)); return (quotient, unchecked((short)(left - quotient * right))); }
        public static (ushort Quotient, ushort Remainder) DivRem(ushort left, ushort right) { ushort quotient = (ushort)(left / right); return (quotient, unchecked((ushort)(left - quotient * right))); }
        public static (int Quotient, int Remainder) DivRem(int left, int right) { int quotient = left / right; return (quotient, unchecked(left - quotient * right)); }
        public static (uint Quotient, uint Remainder) DivRem(uint left, uint right) { uint quotient = left / right; return (quotient, unchecked(left - quotient * right)); }
        public static (long Quotient, long Remainder) DivRem(long left, long right) { long quotient = left / right; return (quotient, unchecked(left - quotient * right)); }
        public static (ulong Quotient, ulong Remainder) DivRem(ulong left, ulong right) { ulong quotient = left / right; return (quotient, unchecked(left - quotient * right)); }
        public static (nint Quotient, nint Remainder) DivRem(nint left, nint right) { nint quotient = left / right; return (quotient, unchecked(left - quotient * right)); }
        public static (nuint Quotient, nuint Remainder) DivRem(nuint left, nuint right) { nuint quotient = left / right; return (quotient, unchecked(left - quotient * right)); }
    }

    static partial class StaticSByteMembers { public static (sbyte Quotient, sbyte Remainder) DivRem(sbyte left, sbyte right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticByteMembers { public static (byte Quotient, byte Remainder) DivRem(byte left, byte right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticInt16Members { public static (short Quotient, short Remainder) DivRem(short left, short right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticUInt16Members { public static (ushort Quotient, ushort Remainder) DivRem(ushort left, ushort right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticInt32Members { public static (int Quotient, int Remainder) DivRem(int left, int right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticUInt32Members { public static (uint Quotient, uint Remainder) DivRem(uint left, uint right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticInt64Members { public static (long Quotient, long Remainder) DivRem(long left, long right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticUInt64Members { public static (ulong Quotient, ulong Remainder) DivRem(ulong left, ulong right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticIntPtrMembers { public static (nint Quotient, nint Remainder) DivRem(nint left, nint right) => StaticMathMembers.DivRem(left, right); }
    static partial class StaticUIntPtrMembers { public static (nuint Quotient, nuint Remainder) DivRem(nuint left, nuint right) => StaticMathMembers.DivRem(left, right); }

    static partial class StaticCharMembers
    {
        public static (char Quotient, char Remainder) DivRem(char left, char right)
        {
            var (quotient, remainder) = StaticMathMembers.DivRem((ushort)left, (ushort)right);
            return ((char)quotient, (char)remainder);
        }
    }
}
