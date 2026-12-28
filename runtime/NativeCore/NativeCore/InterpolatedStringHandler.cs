// .NET's DefaultInterpolatedStringHandler natively (TO-DO "Native C#: The Surface Report's Rest"): C# keeps binding .NET's
// struct where a program makes one itself and passes it to string.Create, and natively its value is the core's
// NativeDefaultInterpolatedStringHandler, which stands in for it (NativeCore.StandInStructName); the core implements its
// members by the usual convention (StaticDefaultInterpolatedStringHandlerMembers, DefaultInterpolatedStringHandlerMembers).
// An interpolated string itself is lowered by the frontend, as $"..." is a string, and never makes one.
#nullable enable

namespace NativeCore
{
    using System;

    /// <summary>
    /// .NET's DefaultInterpolatedStringHandler: the text written so far, in an array grown by doubling, made when first
    /// written to; each hole written with the provider it was made with, the current culture for none (TO-DO "Native C#:
    /// Cultures"). The initial buffer is not written to, as a string is made of the text in the end either way.
    /// </summary>
    struct NativeDefaultInterpolatedStringHandler
    {
        internal char[]? Chars;
        internal int Length;
        internal IFormatProvider? Provider;

        /// <summary>A part of the text, at its end.</summary>
        internal void Append(string? text)
        {
            if (text == null || text.Length == 0) return;
            if (Chars == null) Chars = new char[text.Length > 16 ? text.Length : 16];
            else if (Length + text.Length > Chars.Length)
            {
                var grown = new char[Chars.Length * 2 > Length + text.Length ? Chars.Length * 2 : Length + text.Length];
                for (int i = 0; i < Length; i++) grown[i] = Chars[i];
                Chars = grown;
            }
            var chars = Chars;
            for (int i = 0; i < text.Length; i++) chars[Length + i] = text[i];
            Length += text.Length;
        }

        /// <summary>The text written so far.</summary>
        public override string ToString() => Chars == null || Length == 0 ? "" : Intrinsics.StringOf(Chars, 0, Length);

        /// <summary>The text written so far, and nothing written after.</summary>
        internal string Take()
        {
            string text = ToString();
            Chars = null;
            Length = 0;
            return text;
        }
    }

    /// <summary>The constructors of .NET's DefaultInterpolatedStringHandler.</summary>
    static class StaticDefaultInterpolatedStringHandlerMembers
    {
        public static NativeDefaultInterpolatedStringHandler New(int literalLength, int formattedCount) => default;

        public static NativeDefaultInterpolatedStringHandler New(int literalLength, int formattedCount, IFormatProvider? provider)
        {
            var handler = default(NativeDefaultInterpolatedStringHandler);
            handler.Provider = provider;
            return handler;
        }

        public static NativeDefaultInterpolatedStringHandler New(int literalLength, int formattedCount, IFormatProvider? provider, Span<char> initialBuffer) =>
            New(literalLength, formattedCount, provider);
    }

    /// <summary>The instance members of .NET's DefaultInterpolatedStringHandler: each part written as an interpolated string writes it (Formatting.Hole).</summary>
    static class DefaultInterpolatedStringHandlerMembers
    {
        public static void AppendLiteral(this ref NativeDefaultInterpolatedStringHandler handler, string value) => handler.Append(value);

        public static void AppendFormatted<T>(this ref NativeDefaultInterpolatedStringHandler handler, T value) => handler.Append(Formatting.HoleIn(value, 0, null, handler.Provider));

        public static void AppendFormatted<T>(this ref NativeDefaultInterpolatedStringHandler handler, T value, string? format) =>
            handler.Append(Formatting.HoleIn(value, 0, format, handler.Provider));

        public static void AppendFormatted<T>(this ref NativeDefaultInterpolatedStringHandler handler, T value, int alignment) =>
            handler.Append(Formatting.HoleIn(value, alignment, null, handler.Provider));

        public static void AppendFormatted<T>(this ref NativeDefaultInterpolatedStringHandler handler, T value, int alignment, string? format) =>
            handler.Append(Formatting.HoleIn(value, alignment, format, handler.Provider));

        public static void AppendFormatted(this ref NativeDefaultInterpolatedStringHandler handler, ReadOnlySpan<char> value) => handler.Append(value.ToString());

        public static void AppendFormatted(this ref NativeDefaultInterpolatedStringHandler handler, ReadOnlySpan<char> value, int alignment, string? format) =>
            handler.Append(Formatting.Hole(value.ToString(), alignment, null));

        public static void AppendFormatted(this ref NativeDefaultInterpolatedStringHandler handler, string? value) => handler.Append(value);

        /// <summary>A string's format changes nothing, a string not being formattable, as .NET's.</summary>
        public static void AppendFormatted(this ref NativeDefaultInterpolatedStringHandler handler, string? value, int alignment, string? format) =>
            handler.Append(Formatting.Hole(value, alignment, null));

        public static void AppendFormatted(this ref NativeDefaultInterpolatedStringHandler handler, object? value, int alignment, string? format) =>
            handler.Append(Formatting.HoleIn(value, alignment, format, handler.Provider));

        public static void Clear(this ref NativeDefaultInterpolatedStringHandler handler) => handler.Take();

        public static ReadOnlySpan<char> get_Text(this NativeDefaultInterpolatedStringHandler handler) =>
            handler.Chars == null ? default : new ReadOnlySpan<char>(handler.Chars, 0, handler.Length);

        public static string ToString(this NativeDefaultInterpolatedStringHandler handler) => handler.ToString();

        public static string ToStringAndClear(this ref NativeDefaultInterpolatedStringHandler handler) => handler.Take();
    }
}
