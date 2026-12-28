// The generic math of decimal (TO-DO "Native C#: Generic Math of decimal, char and the Native Integers"), as .NET's decimal implements
// it: its operators, checked or not alike since decimal arithmetic always throws OverflowException; its identities, bounds and
// constants; its predicates, by its bits (a negative zero is negative, canonical when its significand has no trailing zero); Clamp,
// Sign, CopySign and the magnitudes; and CreateChecked, CreateSaturating and CreateTruncating from the other numbers, a double
// saturating at decimal's bounds and NaN giving 0 but in the checked one. Abs, Max, Min, Floor, Ceiling, Truncate and Round are
// Decimal.cs's.
#nullable enable
namespace NativeCore
{
    using System;
    static partial class StaticDecimalMembers
    {
        public static decimal op_Addition(decimal left, decimal right) => left + right;
        public static decimal op_CheckedAddition(decimal left, decimal right) => left + right;
        public static decimal op_Subtraction(decimal left, decimal right) => left - right;
        public static decimal op_CheckedSubtraction(decimal left, decimal right) => left - right;
        public static decimal op_Multiply(decimal left, decimal right) => left * right;
        public static decimal op_CheckedMultiply(decimal left, decimal right) => left * right;
        public static decimal op_Division(decimal left, decimal right) => left / right;
        public static decimal op_CheckedDivision(decimal left, decimal right) => left / right;
        public static decimal op_Modulus(decimal left, decimal right) => left % right;
        public static decimal op_UnaryPlus(decimal value) => value;
        public static decimal op_UnaryNegation(decimal value) => -value;
        public static decimal op_CheckedUnaryNegation(decimal value) => -value;
        public static decimal op_Increment(decimal value) => value + 1m;
        public static decimal op_CheckedIncrement(decimal value) => value + 1m;
        public static decimal op_Decrement(decimal value) => value - 1m;
        public static decimal op_CheckedDecrement(decimal value) => value - 1m;
        public static bool op_Equality(decimal left, decimal right) => left == right;
        public static bool op_Inequality(decimal left, decimal right) => left != right;
        public static bool op_LessThan(decimal left, decimal right) => left < right;
        public static bool op_LessThanOrEqual(decimal left, decimal right) => left <= right;
        public static bool op_GreaterThan(decimal left, decimal right) => left > right;
        public static bool op_GreaterThanOrEqual(decimal left, decimal right) => left >= right;
        public static decimal get_Zero() => 0m;
        public static decimal get_One() => 1m;
        public static decimal get_AdditiveIdentity() => 0m;
        public static decimal get_MultiplicativeIdentity() => 1m;
        public static decimal get_NegativeOne() => -1m;
        public static decimal get_MinValue() => decimal.MinValue;
        public static decimal get_MaxValue() => decimal.MaxValue;
        public static decimal get_E() => 2.7182818284590452353602874714m;
        public static decimal get_Pi() => 3.1415926535897932384626433833m;
        public static decimal get_Tau() => 6.2831853071795864769252867666m;
        public static int get_Radix() => 10;
        public static bool IsZero(decimal value) => value == 0m;
        public static bool IsNegative(decimal value) => Of(value).IsNegative;
        public static bool IsPositive(decimal value) => !Of(value).IsNegative;
        public static bool IsInteger(decimal value) => value == Truncate(value);
        public static bool IsEvenInteger(decimal value) => value == Truncate(value) && (Of(Truncate(value)).Lo & 1) == 0;
        public static bool IsOddInteger(decimal value) => value == Truncate(value) && (Of(Truncate(value)).Lo & 1) != 0;
        public static bool IsFinite(decimal value) => true;
        public static bool IsNaN(decimal value) => false;
        public static bool IsInfinity(decimal value) => false;
        public static bool IsPositiveInfinity(decimal value) => false;
        public static bool IsNegativeInfinity(decimal value) => false;
        public static bool IsNormal(decimal value) => value != 0m;
        public static bool IsSubnormal(decimal value) => false;
        public static bool IsRealNumber(decimal value) => true;
        public static bool IsComplexNumber(decimal value) => false;
        public static bool IsImaginaryNumber(decimal value) => false;
        public static bool IsCanonical(decimal value) => Of(value).Scale == 0 || !(Of(value).Mantissa % 10).IsZero;
        public static decimal Clamp(decimal value, decimal min, decimal max) =>
            min > max ? throw new ArgumentException("'" + min + "' cannot be greater than " + max + ".") : value < min ? min : value > max ? max : value;
        public static int Sign(decimal d) => d < 0m ? -1 : d > 0m ? 1 : 0;
        public static decimal CopySign(decimal value, decimal sign) => Of(value).IsNegative == Of(sign).IsNegative ? value : Negate(value);
        public static decimal MaxMagnitude(decimal x, decimal y)
        {
            decimal ax = Abs(x), ay = Abs(y);
            if (ax > ay) return x;
            if (ax == ay) return Of(x).IsNegative ? y : x;
            return y;
        }
        public static decimal MinMagnitude(decimal x, decimal y)
        {
            decimal ax = Abs(x), ay = Abs(y);
            if (ax < ay) return x;
            if (ax == ay) return Of(x).IsNegative ? x : y;
            return y;
        }
        public static decimal MaxMagnitudeNumber(decimal x, decimal y) => MaxMagnitude(x, y);
        public static decimal MinMagnitudeNumber(decimal x, decimal y) => MinMagnitude(x, y);
        public static decimal MaxNumber(decimal x, decimal y) => Max(x, y);
        public static decimal MinNumber(decimal x, decimal y) => Min(x, y);
        public static decimal CreateChecked<TOther>(TOther value) =>
            value is NativeHalf h ? (decimal)h : value is NativeInt128 w ? (decimal)w : value is NativeUInt128 x ? (decimal)x : value is System.Numerics.BigInteger big ? (decimal)big : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s, 1 => u, 2 => (decimal)d, _ => m };
        public static decimal CreateSaturating<TOther>(TOther value) =>
            value is NativeHalf h ? Saturated(h) : value is NativeInt128 w ? Saturated(w.IsNegative ? w.Magnitude : w.Bits, w.IsNegative) : value is NativeUInt128 x ? Saturated(x, false) : value is System.Numerics.BigInteger big ? Saturated(big) : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s, 1 => u, 2 => Saturated(d), _ => m };
        public static decimal CreateTruncating<TOther>(TOther value) =>
            value is NativeHalf h ? Saturated(h) : value is NativeInt128 w ? Saturated(w.IsNegative ? w.Magnitude : w.Bits, w.IsNegative) : value is NativeUInt128 x ? Saturated(x, false) : value is System.Numerics.BigInteger big ? Saturated(big) : NumberCreation.Kind(value, out var s, out var u, out var d, out var m) switch { 0 => s, 1 => u, 2 => Saturated(d), _ => m };
        /// <summary>A BigInteger exactly, or past decimal's range its nearest end (TO-DO "Native C#: BigInteger's INumber<T> and .NET's Spans").</summary>
        static decimal Saturated(System.Numerics.BigInteger value) =>
            value > new System.Numerics.BigInteger(decimal.MaxValue) ? decimal.MaxValue : value < new System.Numerics.BigInteger(decimal.MinValue) ? decimal.MinValue : (decimal)value;
        /// <summary>A 128-bit integer's magnitude and sign exactly, or past 96 bits the nearest end (TO-DO "Native C#: Int128 and UInt128").</summary>
        static decimal Saturated(NativeUInt128 magnitude, bool negative) =>
            magnitude.Upper > uint.MaxValue ? (negative ? decimal.MinValue : decimal.MaxValue) : negative ? -(decimal)magnitude : (decimal)magnitude;
        /// <summary>A Half as its conversion gives it (through float), NaN 0.0 and the infinities the ends (TO-DO "Native C#: Half").</summary>
        static decimal Saturated(NativeHalf h) => h.IsNaN ? 0.0m : h.Magnitude == NativeHalf.PositiveInfinityBits ? (h.IsNegative ? decimal.MinValue : decimal.MaxValue) : (decimal)h;
        static decimal Saturated(double d) =>
            d >= 79228162514264337593543950335.0 ? decimal.MaxValue : d <= -79228162514264337593543950335.0 ? decimal.MinValue : d != d ? 0m : (decimal)d;
    }
}
