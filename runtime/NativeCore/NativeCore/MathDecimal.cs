// The decimal overloads of System.Math (TO-DO "Native C#: Math's decimal Overloads"): Abs, Max, Min, Clamp, Sign, Floor, Ceiling,
// Truncate and Round with digits and modes, as .NET's, which are decimal's own (Decimal.cs, GenericMathDecimal.cs).
#nullable enable

namespace NativeCore
{
    using System;
    static partial class StaticMathMembers
    {
        public static decimal Abs(decimal value) => StaticDecimalMembers.Abs(value);
        public static decimal Max(decimal val1, decimal val2) => StaticDecimalMembers.Max(val1, val2);
        public static decimal Min(decimal val1, decimal val2) => StaticDecimalMembers.Min(val1, val2);
        public static decimal Clamp(decimal value, decimal min, decimal max) => StaticDecimalMembers.Clamp(value, min, max);
        public static int Sign(decimal value) => StaticDecimalMembers.Sign(value);
        public static decimal Floor(decimal d) => StaticDecimalMembers.Floor(d);
        public static decimal Ceiling(decimal d) => StaticDecimalMembers.Ceiling(d);
        public static decimal Truncate(decimal d) => StaticDecimalMembers.Truncate(d);
        public static decimal Round(decimal d) => StaticDecimalMembers.Round(d);
        public static decimal Round(decimal d, int decimals) => StaticDecimalMembers.Round(d, decimals);
        public static decimal Round(decimal d, MidpointRounding mode) => StaticDecimalMembers.Round(d, mode);
        public static decimal Round(decimal d, int decimals, MidpointRounding mode) => StaticDecimalMembers.Round(d, decimals, mode);
    }
}
