// .NET's FormattableString as Native C# has it (TO-DO "M6: Binder: .NET Members III"): NativeFormattableString stands in for it
// (NativeCore.StandInName), as NativeVersion does for Version; its members are the core's by the usual convention.
// FormattableStringFactory.Create makes one of a composite format and its arguments, which it formats as string.Format
// does, with the provider given, the current culture's for none (TO-DO "Native C#: Cultures").
#nullable enable

namespace NativeCore
{
    using System;
    sealed class NativeFormattableString : IFormattable
    {
        readonly string _format;
        readonly object?[] _arguments;

        public NativeFormattableString(string format, object?[] arguments)
        {
            _format = format;
            _arguments = arguments;
        }

        /// <summary>The stand-in as the .NET type C# sees, and back.</summary>
        internal static System.FormattableString Of(NativeFormattableString formattable) => (System.FormattableString)(object)formattable;

        internal static NativeFormattableString Of(System.FormattableString formattable) => (NativeFormattableString)(object)formattable;

        public string Format => _format;

        /// <summary>The arguments themselves, as .NET's GetArguments gives them, not a copy.</summary>
        public object?[] Arguments => _arguments;

        public string ToString(string? format, IFormatProvider? formatProvider) => string.Format(formatProvider, _format, _arguments);

        public override string ToString() => string.Format(_format, _arguments);
    }

    static class StaticFormattableStringFactoryMembers
    {
        public static NativeFormattableString Create(string format, params object?[] arguments)
        {
            if (format == null) throw new ArgumentNullException(nameof(format));
            if (arguments == null) throw new ArgumentNullException(nameof(arguments));
            return new NativeFormattableString(format, arguments);
        }
    }

    /// <summary>FormattableString's static members of one that is not an interpolated string, which the frontend formats itself.</summary>
    static class StaticFormattableStringMembers
    {
        public static string Invariant(System.FormattableString formattable)
        {
            if (formattable == null) throw new ArgumentNullException(nameof(formattable));
            return NativeFormattableString.Of(formattable).ToString(null, NativeCultureInfo.Of(Cultures.Invariant));
        }

        public static string CurrentCulture(System.FormattableString formattable)
        {
            if (formattable == null) throw new ArgumentNullException(nameof(formattable));
            return NativeFormattableString.Of(formattable).ToString(null, null);
        }
    }

    static class FormattableStringMembers
    {
        public static string get_Format(this System.FormattableString formattable) => NativeFormattableString.Of(formattable).Format;

        public static int get_ArgumentCount(this System.FormattableString formattable) => NativeFormattableString.Of(formattable).Arguments.Length;

        public static object?[] GetArguments(this System.FormattableString formattable) => NativeFormattableString.Of(formattable).Arguments;

        public static object? GetArgument(this System.FormattableString formattable, int index) => NativeFormattableString.Of(formattable).Arguments[index];

        public static string ToString(this System.FormattableString formattable, IFormatProvider? formatProvider) => NativeFormattableString.Of(formattable).ToString(null, formatProvider);
    }
}
