// .NET's DBNull natively (TO-DO "Native C#: The Surface Report's Rest"): the one value that stands for a database's null,
// DBNull.Value and Convert.DBNull, an object of the core's NativeDBNull, which stands in for .NET's class
// (NativeCore.StandInName). Its text is empty and its TypeCode DBNull; Convert's conversions of it to other types throw
// .NET's InvalidCastException (ConvertMembers.cs), and Convert.IsDBNull knows it. Not natively: its IConvertible and
// ISerializable, which the core does not have.
#nullable enable

namespace NativeCore
{
    using System;

    /// <summary>The stand-in for .NET's DBNull: its one object, made when first asked for and kept for the process.</summary>
    sealed class NativeDBNull
    {
        static System.DBNull? s_value;

        NativeDBNull() { }

        /// <summary>The one DBNull: a static initializer that allocates would run in every program.</summary>
        internal static System.DBNull Value
        {
            get
            {
                if (s_value != null) return s_value;
                long outside = Lasting.Begin();
                var made = new NativeDBNull();
                Lasting.End(outside);
                var result = (System.DBNull)(object)made;
                if (System.Threading.Interlocked.CompareExchange(ref s_value, result, null) is { } earlier)
                {
                    Object.Free(made);
                    return earlier;
                }
                return result;
            }
        }

        public override string ToString() => "";
    }

    static class StaticDBNullMembers
    {
        public static System.DBNull get_Value() => NativeDBNull.Value;
    }

    static class DBNullMembers
    {
        public static string ToString(this System.DBNull value, IFormatProvider? provider) => "";

        public static TypeCode GetTypeCode(this System.DBNull value) => TypeCode.DBNull;
    }
}
