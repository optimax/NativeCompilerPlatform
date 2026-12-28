// The conversion operators of .NET's Half (TO-DO "Native C#: Half"), the core's NativeHalf's own, which the frontend calls
// for .NET's (NativeCore.Implementation), as .NET's are: from the integers and decimal through float (an integer that a
// Half holds is exact in a float, and a decimal rounds twice, as .NET's does), from double rounded once; to the integers
// and decimal through float (to the narrow integers as C#'s cast of a float, saturated at int's range and wrapped, as
// .NET's JIT converts one), to Int128 and UInt128 through double, the checked ones throwing OverflowException where the
// value does not fit; Int128's and UInt128's to Half through double.
#nullable enable

namespace NativeCore
{
    using System;
    readonly partial struct NativeHalf
    {
        public static implicit operator NativeHalf(byte value) => FromSingle(value);
        public static implicit operator NativeHalf(sbyte value) => FromSingle(value);
        public static explicit operator NativeHalf(char value) => FromSingle(value);
        public static explicit operator NativeHalf(short value) => FromSingle(value);
        public static explicit operator NativeHalf(ushort value) => FromSingle(value);
        public static explicit operator NativeHalf(int value) => FromSingle(value);
        public static explicit operator NativeHalf(uint value) => FromSingle(value);
        public static explicit operator NativeHalf(long value) => FromSingle(value);
        public static explicit operator NativeHalf(ulong value) => FromSingle(value);
        public static explicit operator NativeHalf(nint value) => FromSingle(value);
        public static explicit operator NativeHalf(nuint value) => FromSingle(value);
        public static explicit operator NativeHalf(float value) => FromSingle(value);
        public static explicit operator NativeHalf(double value) => FromDouble(value);
        public static explicit operator NativeHalf(decimal value) => FromSingle((float)value);

        public static explicit operator float(NativeHalf value) => value.ToSingle();
        public static explicit operator double(NativeHalf value) => value.ToDouble();
        public static explicit operator decimal(NativeHalf value) => (decimal)value.ToSingle();
        public static explicit operator byte(NativeHalf value) => unchecked((byte)value.ToSingle());
        public static explicit operator checked byte(NativeHalf value) => checked((byte)value.ToSingle());
        public static explicit operator sbyte(NativeHalf value) => unchecked((sbyte)value.ToSingle());
        public static explicit operator checked sbyte(NativeHalf value) => checked((sbyte)value.ToSingle());
        public static explicit operator char(NativeHalf value) => unchecked((char)value.ToSingle());
        public static explicit operator checked char(NativeHalf value) => checked((char)value.ToSingle());
        public static explicit operator short(NativeHalf value) => unchecked((short)value.ToSingle());
        public static explicit operator checked short(NativeHalf value) => checked((short)value.ToSingle());
        public static explicit operator ushort(NativeHalf value) => unchecked((ushort)value.ToSingle());
        public static explicit operator checked ushort(NativeHalf value) => checked((ushort)value.ToSingle());
        public static explicit operator int(NativeHalf value) => (int)value.ToSingle();
        public static explicit operator checked int(NativeHalf value) => checked((int)value.ToSingle());
        public static explicit operator uint(NativeHalf value) => (uint)value.ToSingle();
        public static explicit operator checked uint(NativeHalf value) => checked((uint)value.ToSingle());
        public static explicit operator long(NativeHalf value) => (long)value.ToSingle();
        public static explicit operator checked long(NativeHalf value) => checked((long)value.ToSingle());
        public static explicit operator ulong(NativeHalf value) => (ulong)value.ToSingle();
        public static explicit operator checked ulong(NativeHalf value) => checked((ulong)value.ToSingle());
        public static explicit operator nint(NativeHalf value) => (nint)value.ToSingle();
        public static explicit operator checked nint(NativeHalf value) => checked((nint)value.ToSingle());
        public static explicit operator nuint(NativeHalf value) => (nuint)value.ToSingle();
        public static explicit operator checked nuint(NativeHalf value) => checked((nuint)value.ToSingle());
        public static explicit operator NativeInt128(NativeHalf value) => Int128Arithmetic.ToInt128(value.ToDouble(), false);
        public static explicit operator checked NativeInt128(NativeHalf value) => Int128Arithmetic.ToInt128(value.ToDouble(), true);
        public static explicit operator NativeUInt128(NativeHalf value) => Int128Arithmetic.ToUInt128(value.ToDouble(), false);
        public static explicit operator checked NativeUInt128(NativeHalf value) => Int128Arithmetic.ToUInt128(value.ToDouble(), true);
    }

    readonly partial struct NativeInt128
    {
        public static explicit operator NativeHalf(NativeInt128 value) => NativeHalf.FromDouble(Int128Arithmetic.ToDouble(value));
    }

    readonly partial struct NativeUInt128
    {
        public static explicit operator NativeHalf(NativeUInt128 value) => NativeHalf.FromDouble(Int128Arithmetic.ToDouble(value));
    }
}
