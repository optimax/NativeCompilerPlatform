// The generic math interfaces' functions of the primitive numbers (TO-DO "Native C#: Generic Math's Integer and Floating-Point
// Members"), as .NET 10's types implement them: IBinaryInteger<T>'s PopCount, LeadingZeroCount, TrailingZeroCount, RotateLeft and
// RotateRight and IBinaryNumber<T>'s Log2 of sbyte to ulong, by BitOperations at their width; INumber<T>'s CopySign, MaxNumber and
// MinNumber and INumberBase<T>'s MaxMagnitude, MinMagnitude, MaxMagnitudeNumber and MinMagnitudeNumber of all of them (IEEE
// 754:2019's for float and double); and IFloatingPoint<T>'s Floor, Ceiling, Truncate and Round, IRootFunctions<T>'s Sqrt and
// IFloatingPointIeee754<T>'s BitIncrement, BitDecrement, ScaleB, ILogB, Ieee754Remainder and Lerp of float and double, by Math's
// and MathF's (MathRounding.cs; Lerp by the multiply-add estimate, Fused.Estimate, as .NET 10's). Written by a script (the work's
// scratch genmembers.py).
#nullable enable
namespace NativeCore
{
    using System;
    using System.Numerics;

    static partial class StaticSByteMembers
    {
        public static sbyte PopCount(sbyte value) => (sbyte)BitOperations.PopCount(unchecked((uint)(byte)value));
        public static sbyte LeadingZeroCount(sbyte value) => (sbyte)(BitOperations.LeadingZeroCount(unchecked((uint)(byte)value)) - 24);
        public static sbyte TrailingZeroCount(sbyte value) => (sbyte)(value == 0 ? 8 : BitOperations.TrailingZeroCount(unchecked((uint)(byte)value)));
        public static sbyte RotateLeft(sbyte value, int rotateAmount) =>
            unchecked((sbyte)(((byte)value << (rotateAmount & 7)) | ((byte)value >> ((8 - rotateAmount) & 7))));
        public static sbyte RotateRight(sbyte value, int rotateAmount) =>
            unchecked((sbyte)(((byte)value >> (rotateAmount & 7)) | ((byte)value << ((8 - rotateAmount) & 7))));
        public static sbyte Log2(sbyte value) =>
            value < 0 ? throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.") : (sbyte)BitOperations.Log2(unchecked((uint)(byte)value));

        /// <summary>The value's magnitude with the sign's sign; the least value made positive throws OverflowException, as .NET's.</summary>
        public static sbyte CopySign(sbyte value, sbyte sign)
        {
            sbyte absValue = value;
            if (absValue < 0) absValue = unchecked((sbyte)(-absValue));
            if (sign >= 0)
            {
                if (absValue < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
                return absValue;
            }
            return unchecked((sbyte)(-absValue));
        }

        /// <summary>The one of greater magnitude, the least value greatest, and the positive of two of one magnitude, as .NET's.</summary>
        public static sbyte MaxMagnitude(sbyte x, sbyte y)
        {
            sbyte absX = x;
            if (absX < 0)
            {
                absX = unchecked((sbyte)(-absX));
                if (absX < 0) return x;
            }
            sbyte absY = y;
            if (absY < 0)
            {
                absY = unchecked((sbyte)(-absY));
                if (absY < 0) return y;
            }
            if (absX > absY) return x;
            if (absX == absY) return x < 0 ? y : x;
            return y;
        }

        /// <summary>The one of lesser magnitude, the least value greatest, and the negative of two of one magnitude, as .NET's.</summary>
        public static sbyte MinMagnitude(sbyte x, sbyte y)
        {
            sbyte absX = x;
            if (absX < 0)
            {
                absX = unchecked((sbyte)(-absX));
                if (absX < 0) return y;
            }
            sbyte absY = y;
            if (absY < 0)
            {
                absY = unchecked((sbyte)(-absY));
                if (absY < 0) return x;
            }
            if (absX < absY) return x;
            if (absX == absY) return x < 0 ? x : y;
            return y;
        }
        public static sbyte MaxMagnitudeNumber(sbyte x, sbyte y) => MaxMagnitude(x, y);
        public static sbyte MinMagnitudeNumber(sbyte x, sbyte y) => MinMagnitude(x, y);
        public static sbyte MaxNumber(sbyte x, sbyte y) => x >= y ? x : y;
        public static sbyte MinNumber(sbyte x, sbyte y) => x <= y ? x : y;
    }

    static partial class StaticByteMembers
    {
        public static byte PopCount(byte value) => (byte)BitOperations.PopCount(unchecked((uint)(byte)value));
        public static byte LeadingZeroCount(byte value) => (byte)(BitOperations.LeadingZeroCount(unchecked((uint)(byte)value)) - 24);
        public static byte TrailingZeroCount(byte value) => (byte)(value == 0 ? 8 : BitOperations.TrailingZeroCount(unchecked((uint)(byte)value)));
        public static byte RotateLeft(byte value, int rotateAmount) =>
            unchecked((byte)(((byte)value << (rotateAmount & 7)) | ((byte)value >> ((8 - rotateAmount) & 7))));
        public static byte RotateRight(byte value, int rotateAmount) =>
            unchecked((byte)(((byte)value >> (rotateAmount & 7)) | ((byte)value << ((8 - rotateAmount) & 7))));
        public static byte Log2(byte value) => (byte)BitOperations.Log2(value);
        public static byte CopySign(byte value, byte sign) => value;
        public static byte MaxMagnitude(byte x, byte y) => x >= y ? x : y;
        public static byte MinMagnitude(byte x, byte y) => x <= y ? x : y;
        public static byte MaxMagnitudeNumber(byte x, byte y) => MaxMagnitude(x, y);
        public static byte MinMagnitudeNumber(byte x, byte y) => MinMagnitude(x, y);
        public static byte MaxNumber(byte x, byte y) => x >= y ? x : y;
        public static byte MinNumber(byte x, byte y) => x <= y ? x : y;
    }

    static partial class StaticInt16Members
    {
        public static short PopCount(short value) => (short)BitOperations.PopCount(unchecked((uint)(ushort)value));
        public static short LeadingZeroCount(short value) => (short)(BitOperations.LeadingZeroCount(unchecked((uint)(ushort)value)) - 16);
        public static short TrailingZeroCount(short value) => (short)(value == 0 ? 16 : BitOperations.TrailingZeroCount(unchecked((uint)(ushort)value)));
        public static short RotateLeft(short value, int rotateAmount) =>
            unchecked((short)(((ushort)value << (rotateAmount & 15)) | ((ushort)value >> ((16 - rotateAmount) & 15))));
        public static short RotateRight(short value, int rotateAmount) =>
            unchecked((short)(((ushort)value >> (rotateAmount & 15)) | ((ushort)value << ((16 - rotateAmount) & 15))));
        public static short Log2(short value) =>
            value < 0 ? throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.") : (short)BitOperations.Log2(unchecked((uint)(ushort)value));

        /// <summary>The value's magnitude with the sign's sign; the least value made positive throws OverflowException, as .NET's.</summary>
        public static short CopySign(short value, short sign)
        {
            short absValue = value;
            if (absValue < 0) absValue = unchecked((short)(-absValue));
            if (sign >= 0)
            {
                if (absValue < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
                return absValue;
            }
            return unchecked((short)(-absValue));
        }

        /// <summary>The one of greater magnitude, the least value greatest, and the positive of two of one magnitude, as .NET's.</summary>
        public static short MaxMagnitude(short x, short y)
        {
            short absX = x;
            if (absX < 0)
            {
                absX = unchecked((short)(-absX));
                if (absX < 0) return x;
            }
            short absY = y;
            if (absY < 0)
            {
                absY = unchecked((short)(-absY));
                if (absY < 0) return y;
            }
            if (absX > absY) return x;
            if (absX == absY) return x < 0 ? y : x;
            return y;
        }

        /// <summary>The one of lesser magnitude, the least value greatest, and the negative of two of one magnitude, as .NET's.</summary>
        public static short MinMagnitude(short x, short y)
        {
            short absX = x;
            if (absX < 0)
            {
                absX = unchecked((short)(-absX));
                if (absX < 0) return y;
            }
            short absY = y;
            if (absY < 0)
            {
                absY = unchecked((short)(-absY));
                if (absY < 0) return x;
            }
            if (absX < absY) return x;
            if (absX == absY) return x < 0 ? x : y;
            return y;
        }
        public static short MaxMagnitudeNumber(short x, short y) => MaxMagnitude(x, y);
        public static short MinMagnitudeNumber(short x, short y) => MinMagnitude(x, y);
        public static short MaxNumber(short x, short y) => x >= y ? x : y;
        public static short MinNumber(short x, short y) => x <= y ? x : y;
    }

    static partial class StaticUInt16Members
    {
        public static ushort PopCount(ushort value) => (ushort)BitOperations.PopCount(unchecked((uint)(ushort)value));
        public static ushort LeadingZeroCount(ushort value) => (ushort)(BitOperations.LeadingZeroCount(unchecked((uint)(ushort)value)) - 16);
        public static ushort TrailingZeroCount(ushort value) => (ushort)(value == 0 ? 16 : BitOperations.TrailingZeroCount(unchecked((uint)(ushort)value)));
        public static ushort RotateLeft(ushort value, int rotateAmount) =>
            unchecked((ushort)(((ushort)value << (rotateAmount & 15)) | ((ushort)value >> ((16 - rotateAmount) & 15))));
        public static ushort RotateRight(ushort value, int rotateAmount) =>
            unchecked((ushort)(((ushort)value >> (rotateAmount & 15)) | ((ushort)value << ((16 - rotateAmount) & 15))));
        public static ushort Log2(ushort value) => (ushort)BitOperations.Log2(value);
        public static ushort CopySign(ushort value, ushort sign) => value;
        public static ushort MaxMagnitude(ushort x, ushort y) => x >= y ? x : y;
        public static ushort MinMagnitude(ushort x, ushort y) => x <= y ? x : y;
        public static ushort MaxMagnitudeNumber(ushort x, ushort y) => MaxMagnitude(x, y);
        public static ushort MinMagnitudeNumber(ushort x, ushort y) => MinMagnitude(x, y);
        public static ushort MaxNumber(ushort x, ushort y) => x >= y ? x : y;
        public static ushort MinNumber(ushort x, ushort y) => x <= y ? x : y;
    }

    static partial class StaticInt32Members
    {
        public static int PopCount(int value) => (int)BitOperations.PopCount(unchecked((uint)(uint)value));
        public static int LeadingZeroCount(int value) => (int)(BitOperations.LeadingZeroCount(unchecked((uint)(uint)value)));
        public static int TrailingZeroCount(int value) => (int)BitOperations.TrailingZeroCount(unchecked((uint)(uint)value));
        public static int RotateLeft(int value, int rotateAmount) => unchecked((int)BitOperations.RotateLeft((uint)value, rotateAmount));
        public static int RotateRight(int value, int rotateAmount) => unchecked((int)BitOperations.RotateRight((uint)value, rotateAmount));
        public static int Log2(int value) =>
            value < 0 ? throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.") : (int)BitOperations.Log2(unchecked((uint)(uint)value));

        /// <summary>The value's magnitude with the sign's sign; the least value made positive throws OverflowException, as .NET's.</summary>
        public static int CopySign(int value, int sign)
        {
            int absValue = value;
            if (absValue < 0) absValue = unchecked((int)(-absValue));
            if (sign >= 0)
            {
                if (absValue < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
                return absValue;
            }
            return unchecked((int)(-absValue));
        }

        /// <summary>The one of greater magnitude, the least value greatest, and the positive of two of one magnitude, as .NET's.</summary>
        public static int MaxMagnitude(int x, int y)
        {
            int absX = x;
            if (absX < 0)
            {
                absX = unchecked((int)(-absX));
                if (absX < 0) return x;
            }
            int absY = y;
            if (absY < 0)
            {
                absY = unchecked((int)(-absY));
                if (absY < 0) return y;
            }
            if (absX > absY) return x;
            if (absX == absY) return x < 0 ? y : x;
            return y;
        }

        /// <summary>The one of lesser magnitude, the least value greatest, and the negative of two of one magnitude, as .NET's.</summary>
        public static int MinMagnitude(int x, int y)
        {
            int absX = x;
            if (absX < 0)
            {
                absX = unchecked((int)(-absX));
                if (absX < 0) return y;
            }
            int absY = y;
            if (absY < 0)
            {
                absY = unchecked((int)(-absY));
                if (absY < 0) return x;
            }
            if (absX < absY) return x;
            if (absX == absY) return x < 0 ? x : y;
            return y;
        }
        public static int MaxMagnitudeNumber(int x, int y) => MaxMagnitude(x, y);
        public static int MinMagnitudeNumber(int x, int y) => MinMagnitude(x, y);
        public static int MaxNumber(int x, int y) => x >= y ? x : y;
        public static int MinNumber(int x, int y) => x <= y ? x : y;
    }

    static partial class StaticUInt32Members
    {
        public static uint PopCount(uint value) => (uint)BitOperations.PopCount(unchecked((uint)(uint)value));
        public static uint LeadingZeroCount(uint value) => (uint)(BitOperations.LeadingZeroCount(unchecked((uint)(uint)value)));
        public static uint TrailingZeroCount(uint value) => (uint)BitOperations.TrailingZeroCount(unchecked((uint)(uint)value));
        public static uint RotateLeft(uint value, int rotateAmount) => unchecked((uint)BitOperations.RotateLeft((uint)value, rotateAmount));
        public static uint RotateRight(uint value, int rotateAmount) => unchecked((uint)BitOperations.RotateRight((uint)value, rotateAmount));
        public static uint Log2(uint value) => (uint)BitOperations.Log2(value);
        public static uint CopySign(uint value, uint sign) => value;
        public static uint MaxMagnitude(uint x, uint y) => x >= y ? x : y;
        public static uint MinMagnitude(uint x, uint y) => x <= y ? x : y;
        public static uint MaxMagnitudeNumber(uint x, uint y) => MaxMagnitude(x, y);
        public static uint MinMagnitudeNumber(uint x, uint y) => MinMagnitude(x, y);
        public static uint MaxNumber(uint x, uint y) => x >= y ? x : y;
        public static uint MinNumber(uint x, uint y) => x <= y ? x : y;
    }

    static partial class StaticInt64Members
    {
        public static long PopCount(long value) => (long)BitOperations.PopCount(unchecked((ulong)(ulong)value));
        public static long LeadingZeroCount(long value) => (long)(BitOperations.LeadingZeroCount(unchecked((ulong)(ulong)value)));
        public static long TrailingZeroCount(long value) => (long)BitOperations.TrailingZeroCount(unchecked((ulong)(ulong)value));
        public static long RotateLeft(long value, int rotateAmount) => unchecked((long)BitOperations.RotateLeft((ulong)value, rotateAmount));
        public static long RotateRight(long value, int rotateAmount) => unchecked((long)BitOperations.RotateRight((ulong)value, rotateAmount));
        public static long Log2(long value) =>
            value < 0 ? throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.") : (long)BitOperations.Log2(unchecked((ulong)(ulong)value));

        /// <summary>The value's magnitude with the sign's sign; the least value made positive throws OverflowException, as .NET's.</summary>
        public static long CopySign(long value, long sign)
        {
            long absValue = value;
            if (absValue < 0) absValue = unchecked((long)(-absValue));
            if (sign >= 0)
            {
                if (absValue < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
                return absValue;
            }
            return unchecked((long)(-absValue));
        }

        /// <summary>The one of greater magnitude, the least value greatest, and the positive of two of one magnitude, as .NET's.</summary>
        public static long MaxMagnitude(long x, long y)
        {
            long absX = x;
            if (absX < 0)
            {
                absX = unchecked((long)(-absX));
                if (absX < 0) return x;
            }
            long absY = y;
            if (absY < 0)
            {
                absY = unchecked((long)(-absY));
                if (absY < 0) return y;
            }
            if (absX > absY) return x;
            if (absX == absY) return x < 0 ? y : x;
            return y;
        }

        /// <summary>The one of lesser magnitude, the least value greatest, and the negative of two of one magnitude, as .NET's.</summary>
        public static long MinMagnitude(long x, long y)
        {
            long absX = x;
            if (absX < 0)
            {
                absX = unchecked((long)(-absX));
                if (absX < 0) return y;
            }
            long absY = y;
            if (absY < 0)
            {
                absY = unchecked((long)(-absY));
                if (absY < 0) return x;
            }
            if (absX < absY) return x;
            if (absX == absY) return x < 0 ? x : y;
            return y;
        }
        public static long MaxMagnitudeNumber(long x, long y) => MaxMagnitude(x, y);
        public static long MinMagnitudeNumber(long x, long y) => MinMagnitude(x, y);
        public static long MaxNumber(long x, long y) => x >= y ? x : y;
        public static long MinNumber(long x, long y) => x <= y ? x : y;
    }

    static partial class StaticUInt64Members
    {
        public static ulong PopCount(ulong value) => (ulong)BitOperations.PopCount(unchecked((ulong)(ulong)value));
        public static ulong LeadingZeroCount(ulong value) => (ulong)(BitOperations.LeadingZeroCount(unchecked((ulong)(ulong)value)));
        public static ulong TrailingZeroCount(ulong value) => (ulong)BitOperations.TrailingZeroCount(unchecked((ulong)(ulong)value));
        public static ulong RotateLeft(ulong value, int rotateAmount) => unchecked((ulong)BitOperations.RotateLeft((ulong)value, rotateAmount));
        public static ulong RotateRight(ulong value, int rotateAmount) => unchecked((ulong)BitOperations.RotateRight((ulong)value, rotateAmount));
        public static ulong Log2(ulong value) => (ulong)BitOperations.Log2(value);
        public static ulong CopySign(ulong value, ulong sign) => value;
        public static ulong MaxMagnitude(ulong x, ulong y) => x >= y ? x : y;
        public static ulong MinMagnitude(ulong x, ulong y) => x <= y ? x : y;
        public static ulong MaxMagnitudeNumber(ulong x, ulong y) => MaxMagnitude(x, y);
        public static ulong MinMagnitudeNumber(ulong x, ulong y) => MinMagnitude(x, y);
        public static ulong MaxNumber(ulong x, ulong y) => x >= y ? x : y;
        public static ulong MinNumber(ulong x, ulong y) => x <= y ? x : y;
    }

    static partial class StaticSingleMembers
    {
        public static float Floor(float x) => StaticMathFMembers.Floor(x);
        public static float Ceiling(float x) => StaticMathFMembers.Ceiling(x);
        public static float Truncate(float x) => StaticMathFMembers.Truncate(x);
        public static float Round(float x) => StaticMathFMembers.Round(x);
        public static float Round(float x, int digits) => StaticMathFMembers.Round(x, digits);
        public static float Round(float x, MidpointRounding mode) => StaticMathFMembers.Round(x, mode);
        public static float Round(float x, int digits, MidpointRounding mode) => StaticMathFMembers.Round(x, digits, mode);
        public static float Sqrt(float x) => StaticMathFMembers.Sqrt(x);
        public static float CopySign(float value, float sign) => StaticMathFMembers.CopySign(value, sign);
        public static float BitIncrement(float x) => StaticMathFMembers.BitIncrement(x);
        public static float BitDecrement(float x) => StaticMathFMembers.BitDecrement(x);
        public static float ScaleB(float x, int n) => StaticMathFMembers.ScaleB(x, n);
        public static int ILogB(float x) => StaticMathFMembers.ILogB(x);
        public static float Ieee754Remainder(float left, float right) => StaticMathFMembers.IEEERemainder(left, right);
        public static float Lerp(float value1, float value2, float amount) => Fused.Estimate(value1, 1.0f - amount, value2 * amount);
        public static float MaxMagnitude(float x, float y) => StaticMathFMembers.MaxMagnitude(x, y);
        public static float MinMagnitude(float x, float y) => StaticMathFMembers.MinMagnitude(x, y);

        /// <summary>IEEE 754:2019's maximumMagnitudeNumber: a NaN not propagated, +0 above -0.</summary>
        public static float MaxMagnitudeNumber(float x, float y)
        {
            float ax = StaticMathFMembers.Abs(x), ay = StaticMathFMembers.Abs(y);
            if (ax > ay || ay != ay) return x;
            if (ax == ay) return IsNegative(x) ? y : x;
            return y;
        }

        /// <summary>IEEE 754:2019's minimumMagnitudeNumber: a NaN not propagated, -0 below +0.</summary>
        public static float MinMagnitudeNumber(float x, float y)
        {
            float ax = StaticMathFMembers.Abs(x), ay = StaticMathFMembers.Abs(y);
            if (ax < ay || ay != ay) return x;
            if (ax == ay) return IsNegative(x) ? x : y;
            return y;
        }

        /// <summary>IEEE 754:2019's maximumNumber: a NaN not propagated, +0 above -0.</summary>
        public static float MaxNumber(float x, float y)
        {
            if (x != y) return y == y ? (y < x ? x : y) : x;
            return IsNegative(y) ? x : y;
        }

        /// <summary>IEEE 754:2019's minimumNumber: a NaN not propagated, -0 below +0.</summary>
        public static float MinNumber(float x, float y)
        {
            if (x != y) return y == y ? (x < y ? x : y) : x;
            return IsNegative(x) ? x : y;
        }
    }

    static partial class StaticDoubleMembers
    {
        public static double Floor(double x) => StaticMathMembers.Floor(x);
        public static double Ceiling(double x) => StaticMathMembers.Ceiling(x);
        public static double Truncate(double x) => StaticMathMembers.Truncate(x);
        public static double Round(double x) => StaticMathMembers.Round(x);
        public static double Round(double x, int digits) => StaticMathMembers.Round(x, digits);
        public static double Round(double x, MidpointRounding mode) => StaticMathMembers.Round(x, mode);
        public static double Round(double x, int digits, MidpointRounding mode) => StaticMathMembers.Round(x, digits, mode);
        public static double Sqrt(double x) => StaticMathMembers.Sqrt(x);
        public static double CopySign(double value, double sign) => StaticMathMembers.CopySign(value, sign);
        public static double BitIncrement(double x) => StaticMathMembers.BitIncrement(x);
        public static double BitDecrement(double x) => StaticMathMembers.BitDecrement(x);
        public static double ScaleB(double x, int n) => StaticMathMembers.ScaleB(x, n);
        public static int ILogB(double x) => StaticMathMembers.ILogB(x);
        public static double Ieee754Remainder(double left, double right) => StaticMathMembers.IEEERemainder(left, right);
        public static double Lerp(double value1, double value2, double amount) => Fused.Estimate(value1, 1.0 - amount, value2 * amount);
        public static double MaxMagnitude(double x, double y) => StaticMathMembers.MaxMagnitude(x, y);
        public static double MinMagnitude(double x, double y) => StaticMathMembers.MinMagnitude(x, y);

        /// <summary>IEEE 754:2019's maximumMagnitudeNumber: a NaN not propagated, +0 above -0.</summary>
        public static double MaxMagnitudeNumber(double x, double y)
        {
            double ax = StaticMathMembers.Abs(x), ay = StaticMathMembers.Abs(y);
            if (ax > ay || ay != ay) return x;
            if (ax == ay) return IsNegative(x) ? y : x;
            return y;
        }

        /// <summary>IEEE 754:2019's minimumMagnitudeNumber: a NaN not propagated, -0 below +0.</summary>
        public static double MinMagnitudeNumber(double x, double y)
        {
            double ax = StaticMathMembers.Abs(x), ay = StaticMathMembers.Abs(y);
            if (ax < ay || ay != ay) return x;
            if (ax == ay) return IsNegative(x) ? x : y;
            return y;
        }

        /// <summary>IEEE 754:2019's maximumNumber: a NaN not propagated, +0 above -0.</summary>
        public static double MaxNumber(double x, double y)
        {
            if (x != y) return y == y ? (y < x ? x : y) : x;
            return IsNegative(y) ? x : y;
        }

        /// <summary>IEEE 754:2019's minimumNumber: a NaN not propagated, -0 below +0.</summary>
        public static double MinNumber(double x, double y)
        {
            if (x != y) return y == y ? (x < y ? x : y) : x;
            return IsNegative(x) ? x : y;
        }
    }
}
