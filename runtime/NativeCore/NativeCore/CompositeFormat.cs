// .NET's CompositeFormat natively (TO-DO "M6: Binder: String Members"): C# keeps binding .NET's CompositeFormat, which
// .NET's string.Format takes, and natively its values are objects of NativeCompositeFormat, which stands in for it
// (NativeCore.StandInName), as NativeVersion does for Version; its members are the core's by the usual convention
// (StaticCompositeFormatMembers, CompositeFormatMembers). A composite format string checked once, with the number of
// arguments it needs, which string.Format formats as it formats the string itself.
#nullable enable

namespace NativeCore
{
    using System;
    sealed class NativeCompositeFormat
    {
        internal readonly string Format;
        internal readonly int MinimumArgumentCount;

        internal NativeCompositeFormat(string format, int minimumArgumentCount)
        {
            Format = format;
            MinimumArgumentCount = minimumArgumentCount;
        }

        /// <summary>The stand-in as the .NET type C# sees, and back.</summary>
        internal static System.Text.CompositeFormat Of(NativeCompositeFormat format) => (System.Text.CompositeFormat)(object)format;

        internal static NativeCompositeFormat Of(System.Text.CompositeFormat format) => (NativeCompositeFormat)(object)format;
    }

    /// <summary>The static members of .NET's CompositeFormat.</summary>
    static class StaticCompositeFormatMembers
    {
        /// <summary>The format checked: FormatException where it is not a composite format.</summary>
        public static System.Text.CompositeFormat Parse(string format)
        {
            if (format == null) throw new ArgumentNullException(nameof(format));
            return NativeCompositeFormat.Of(new NativeCompositeFormat(format, Formatting.ArgumentCount(format)));
        }
    }

    /// <summary>The instance members of .NET's CompositeFormat.</summary>
    static class CompositeFormatMembers
    {
        public static string get_Format(this System.Text.CompositeFormat format) => NativeCompositeFormat.Of(format).Format;

        public static int get_MinimumArgumentCount(this System.Text.CompositeFormat format) => NativeCompositeFormat.Of(format).MinimumArgumentCount;
    }
}
