// The native core's encoder and decoder fallbacks (TO-DO "Native C#: The Surface Report's Rest"), as .NET's: what an
// encoding writes for a char it cannot encode (a lone surrogate, or a char a single-byte encoding has no byte for) and
// reads for bytes it cannot decode. The replacement fallbacks give their string (an encoder's twice for a surrogate
// pair), the exception fallbacks throw EncoderFallbackException and DecoderFallbackException with .NET's messages. The
// core's encodings ask their fallback's buffer for the chars and encode or insert them; what an encoder's fallback gives
// that the encoding cannot encode either throws .NET's ArgumentException of a recursive fallback. Latin-1's and the
// code pages' best-fit fallbacks are named as .NET's but replace with '?', the char the core writes for what has no byte.
#nullable enable
namespace System.Text
{
    public abstract class EncoderFallback
    {
        static EncoderFallback? s_replacement, s_exception;

        /// <summary>The replacement fallback of "?", made once.</summary>
        public static EncoderFallback ReplacementFallback
        {
            get
            {
                if (s_replacement == null) { long outside = NativeCore.Lasting.Begin(); s_replacement = new EncoderReplacementFallback(); NativeCore.Lasting.End(outside); }
                return s_replacement;
            }
        }

        public static EncoderFallback ExceptionFallback
        {
            get
            {
                if (s_exception == null) { long outside = NativeCore.Lasting.Begin(); s_exception = new EncoderExceptionFallback(); NativeCore.Lasting.End(outside); }
                return s_exception;
            }
        }

        public abstract EncoderFallbackBuffer CreateFallbackBuffer();

        public abstract int MaxCharCount { get; }
    }

    public sealed class EncoderReplacementFallback : EncoderFallback
    {
        static EncoderReplacementFallback? s_unicode;
        readonly string _strDefault;

        public EncoderReplacementFallback() : this("?") { }

        public EncoderReplacementFallback(string replacement)
        {
            if (replacement == null) throw new ArgumentNullException(nameof(replacement));
            if (!NativeCore.Fallbacks.IsWellFormed(replacement)) throw new ArgumentException("String contains invalid Unicode code points.", nameof(replacement));
            _strDefault = replacement;
        }

        /// <summary>The fallback of U+FFFD that the UTF encodings replace with, made once.</summary>
        internal static EncoderReplacementFallback Unicode
        {
            get
            {
                if (s_unicode == null) { long outside = NativeCore.Lasting.Begin(); s_unicode = new EncoderReplacementFallback("�"); NativeCore.Lasting.End(outside); }
                return s_unicode;
            }
        }

        public string DefaultString => _strDefault;

        public override EncoderFallbackBuffer CreateFallbackBuffer() => new EncoderReplacementFallbackBuffer(this);

        public override int MaxCharCount => _strDefault.Length;

        public override bool Equals(object? value) => value is EncoderReplacementFallback that && _strDefault == that._strDefault;

        public override int GetHashCode() => _strDefault.GetHashCode();
    }

    public sealed class EncoderExceptionFallback : EncoderFallback
    {
        public EncoderExceptionFallback() { }

        public override EncoderFallbackBuffer CreateFallbackBuffer() => new EncoderExceptionFallbackBuffer();

        public override int MaxCharCount => 0;

        public override bool Equals(object? value) => value is EncoderExceptionFallback;

        public override int GetHashCode() => 654;
    }

    public abstract class EncoderFallbackBuffer
    {
        protected EncoderFallbackBuffer() { }

        public abstract bool Fallback(char charUnknown, int index);

        public abstract bool Fallback(char charUnknownHigh, char charUnknownLow, int index);

        public abstract char GetNextChar();

        public abstract bool MovePrevious();

        public abstract int Remaining { get; }

        public virtual void Reset()
        {
            while (GetNextChar() != '\0') { }
        }
    }

    /// <summary>The replacement string, held twice so that a surrogate pair gets it twice and a char once.</summary>
    public sealed class EncoderReplacementFallbackBuffer : EncoderFallbackBuffer
    {
        readonly string _strDefault;
        int _fallbackCount = -1;
        int _fallbackIndex = -1;

        public EncoderReplacementFallbackBuffer(EncoderReplacementFallback fallback)
        {
            _strDefault = fallback.DefaultString + fallback.DefaultString;
        }

        public override bool Fallback(char charUnknown, int index)
        {
            if (_fallbackCount >= 1)
            {
                if (char.IsHighSurrogate(charUnknown) && _fallbackIndex + 1 < _strDefault.Length && char.IsLowSurrogate(_strDefault[_fallbackIndex + 1]))
                    throw NativeCore.Fallbacks.Recursive(char.ConvertToUtf32(charUnknown, _strDefault[_fallbackIndex + 1]));
                throw NativeCore.Fallbacks.Recursive(charUnknown);
            }
            _fallbackCount = _strDefault.Length / 2;
            _fallbackIndex = -1;
            return _fallbackCount != 0;
        }

        public override bool Fallback(char charUnknownHigh, char charUnknownLow, int index)
        {
            NativeCore.Fallbacks.CheckPair(charUnknownHigh, charUnknownLow);
            if (_fallbackCount >= 1) throw NativeCore.Fallbacks.Recursive(char.ConvertToUtf32(charUnknownHigh, charUnknownLow));
            _fallbackCount = _strDefault.Length;
            _fallbackIndex = -1;
            return _fallbackCount != 0;
        }

        public override char GetNextChar()
        {
            _fallbackCount--;
            _fallbackIndex++;
            if (_fallbackCount < 0) return '\0';
            if (_fallbackCount == int.MaxValue)
            {
                _fallbackCount = -1;
                return '\0';
            }
            return _strDefault[_fallbackIndex];
        }

        public override bool MovePrevious()
        {
            if (_fallbackCount >= -1 && _fallbackIndex >= 0)
            {
                _fallbackIndex--;
                _fallbackCount++;
                return true;
            }
            return false;
        }

        public override int Remaining => _fallbackCount < 0 ? 0 : _fallbackCount;

        public override void Reset()
        {
            _fallbackCount = -1;
            _fallbackIndex = 0;
        }
    }

    public sealed class EncoderExceptionFallbackBuffer : EncoderFallbackBuffer
    {
        public EncoderExceptionFallbackBuffer() { }

        public override bool Fallback(char charUnknown, int index) =>
            throw new EncoderFallbackException(NativeCore.Fallbacks.CharMessage(charUnknown, index), charUnknown, index);

        public override bool Fallback(char charUnknownHigh, char charUnknownLow, int index)
        {
            NativeCore.Fallbacks.CheckPair(charUnknownHigh, charUnknownLow);
            throw new EncoderFallbackException(NativeCore.Fallbacks.CharMessage(char.ConvertToUtf32(charUnknownHigh, charUnknownLow), index),
                charUnknownHigh, charUnknownLow, index);
        }

        public override char GetNextChar() => '\0';

        public override bool MovePrevious() => false;

        public override int Remaining => 0;
    }

    public abstract class DecoderFallback
    {
        static DecoderFallback? s_replacement, s_exception;

        /// <summary>The replacement fallback of "?", made once.</summary>
        public static DecoderFallback ReplacementFallback
        {
            get
            {
                if (s_replacement == null) { long outside = NativeCore.Lasting.Begin(); s_replacement = new DecoderReplacementFallback(); NativeCore.Lasting.End(outside); }
                return s_replacement;
            }
        }

        public static DecoderFallback ExceptionFallback
        {
            get
            {
                if (s_exception == null) { long outside = NativeCore.Lasting.Begin(); s_exception = new DecoderExceptionFallback(); NativeCore.Lasting.End(outside); }
                return s_exception;
            }
        }

        public abstract DecoderFallbackBuffer CreateFallbackBuffer();

        public abstract int MaxCharCount { get; }
    }

    public sealed class DecoderReplacementFallback : DecoderFallback
    {
        static DecoderReplacementFallback? s_unicode;
        readonly string _strDefault;

        public DecoderReplacementFallback() : this("?") { }

        public DecoderReplacementFallback(string replacement)
        {
            if (replacement == null) throw new ArgumentNullException(nameof(replacement));
            if (!NativeCore.Fallbacks.IsWellFormed(replacement)) throw new ArgumentException("String contains invalid Unicode code points.", nameof(replacement));
            _strDefault = replacement;
        }

        /// <summary>The fallback of U+FFFD that the UTF encodings replace with, made once.</summary>
        internal static DecoderReplacementFallback Unicode
        {
            get
            {
                if (s_unicode == null) { long outside = NativeCore.Lasting.Begin(); s_unicode = new DecoderReplacementFallback("�"); NativeCore.Lasting.End(outside); }
                return s_unicode;
            }
        }

        public string DefaultString => _strDefault;

        public override DecoderFallbackBuffer CreateFallbackBuffer() => new DecoderReplacementFallbackBuffer(this);

        public override int MaxCharCount => _strDefault.Length;

        public override bool Equals(object? value) => value is DecoderReplacementFallback that && _strDefault == that._strDefault;

        public override int GetHashCode() => _strDefault.GetHashCode();
    }

    public sealed class DecoderExceptionFallback : DecoderFallback
    {
        public DecoderExceptionFallback() { }

        public override DecoderFallbackBuffer CreateFallbackBuffer() => new DecoderExceptionFallbackBuffer();

        public override int MaxCharCount => 0;

        public override bool Equals(object? value) => value is DecoderExceptionFallback;

        public override int GetHashCode() => 879;
    }

    public abstract class DecoderFallbackBuffer
    {
        protected DecoderFallbackBuffer() { }

        public abstract bool Fallback(byte[] bytesUnknown, int index);

        public abstract char GetNextChar();

        public abstract bool MovePrevious();

        public abstract int Remaining { get; }

        public virtual void Reset()
        {
            while (GetNextChar() != '\0') { }
        }
    }

    public sealed class DecoderReplacementFallbackBuffer : DecoderFallbackBuffer
    {
        readonly string _strDefault;
        int _fallbackCount = -1;
        int _fallbackIndex = -1;

        public DecoderReplacementFallbackBuffer(DecoderReplacementFallback fallback)
        {
            _strDefault = fallback.DefaultString;
        }

        public override bool Fallback(byte[] bytesUnknown, int index)
        {
            if (_fallbackCount >= 1)
                throw new ArgumentException("Recursive fallback not allowed for bytes " + NativeCore.Fallbacks.Hex(bytesUnknown) + ".", nameof(bytesUnknown));
            if (_strDefault.Length == 0) return false;
            _fallbackCount = _strDefault.Length;
            _fallbackIndex = -1;
            return true;
        }

        public override char GetNextChar()
        {
            _fallbackCount--;
            _fallbackIndex++;
            if (_fallbackCount < 0) return '\0';
            if (_fallbackCount == int.MaxValue)
            {
                _fallbackCount = -1;
                return '\0';
            }
            return _strDefault[_fallbackIndex];
        }

        public override bool MovePrevious()
        {
            if (_fallbackCount >= -1 && _fallbackIndex >= 0)
            {
                _fallbackIndex--;
                _fallbackCount++;
                return true;
            }
            return false;
        }

        public override int Remaining => _fallbackCount < 0 ? 0 : _fallbackCount;

        public override void Reset()
        {
            _fallbackCount = -1;
            _fallbackIndex = -1;
        }
    }

    public sealed class DecoderExceptionFallbackBuffer : DecoderFallbackBuffer
    {
        public DecoderExceptionFallbackBuffer() { }

        public override bool Fallback(byte[] bytesUnknown, int index) =>
            throw new DecoderFallbackException("Unable to translate bytes " + NativeCore.Fallbacks.Hex(bytesUnknown) + " at index " + index
                + " from specified code page to Unicode.", bytesUnknown, index);

        public override char GetNextChar() => '\0';

        public override bool MovePrevious() => false;

        public override int Remaining => 0;
    }

    /// <summary>Latin-1's encoder fallback, named as .NET's; it replaces what has no byte with '?', a surrogate pair with two.</summary>
    sealed class EncoderLatin1BestFitFallback : EncoderFallback
    {
        static EncoderLatin1BestFitFallback? s_instance;

        EncoderLatin1BestFitFallback() { }

        internal static EncoderLatin1BestFitFallback Instance
        {
            get
            {
                if (s_instance == null) { long outside = NativeCore.Lasting.Begin(); s_instance = new EncoderLatin1BestFitFallback(); NativeCore.Lasting.End(outside); }
                return s_instance;
            }
        }

        public override EncoderFallbackBuffer CreateFallbackBuffer() => new EncoderReplacementFallbackBuffer((EncoderReplacementFallback)ReplacementFallback);

        public override int MaxCharCount => 1;

        public override bool Equals(object? value) => value is EncoderLatin1BestFitFallback;

        public override int GetHashCode() => 28591;
    }

    /// <summary>A code page's encoder fallback, named as .NET's; it replaces what has no byte with '?'.</summary>
    sealed class InternalEncoderBestFitFallback : EncoderFallback
    {
        readonly int _codePage;

        internal InternalEncoderBestFitFallback(int codePage) { _codePage = codePage; }

        public override EncoderFallbackBuffer CreateFallbackBuffer() => new EncoderReplacementFallbackBuffer((EncoderReplacementFallback)ReplacementFallback);

        public override int MaxCharCount => 1;

        public override bool Equals(object? value) => value is InternalEncoderBestFitFallback that && that._codePage == _codePage;

        public override int GetHashCode() => _codePage;
    }

    /// <summary>A code page's decoder fallback, named as .NET's; it replaces a byte the code page does not define with '?'.</summary>
    sealed class InternalDecoderBestFitFallback : DecoderFallback
    {
        readonly int _codePage;

        internal InternalDecoderBestFitFallback(int codePage) { _codePage = codePage; }

        public override DecoderFallbackBuffer CreateFallbackBuffer() => new DecoderReplacementFallbackBuffer((DecoderReplacementFallback)ReplacementFallback);

        public override int MaxCharCount => 1;

        public override bool Equals(object? value) => value is InternalDecoderBestFitFallback that && that._codePage == _codePage;

        public override int GetHashCode() => _codePage;
    }
}

namespace NativeCore
{
    using System;
    using System.Text;

    /// <summary>The fallbacks' checks and messages, and the chars an encoding's fallback gives, as its encodings ask for them.</summary>
    static class Fallbacks
    {
        const string Digits = "0123456789ABCDEF";

        /// <summary>Whether a replacement string has no lone surrogate, as .NET's replacement fallbacks require.</summary>
        internal static bool IsWellFormed(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1])) return false;
                    i++;
                }
                else if (char.IsLowSurrogate(c)) return false;
            }
            return true;
        }

        /// <summary>A code point as .NET's messages write it, `\\u` and at least four hexadecimal digits.</summary>
        internal static string CodePoint(int value)
        {
            var digits = "";
            for (int v = value; v != 0 || digits.Length < 4; v >>= 4) digits = Digits[v & 15] + digits;
            return "\\\\u" + digits;
        }

        internal static string CharMessage(int value, int index) => "Unable to translate Unicode character " + CodePoint(value) + " at index " + index + " to specified code page.";

        /// <summary>Bytes as .NET's fallbacks list them, `[C3][28]`, the first twenty and then ` ...`.</summary>
        internal static string Hex(byte[] bytes)
        {
            var text = "";
            int i = 0;
            for (; i < bytes.Length && i < 20; i++) text += "[" + Digits[bytes[i] >> 4] + Digits[bytes[i] & 15] + "]";
            if (i == 20) text += " ...";
            return text;
        }

        internal static ArgumentException Recursive(int value) => new ArgumentException("Recursive fallback not allowed for character " + CodePoint(value) + ".", "chars");

        internal static void CheckPair(char high, char low)
        {
            if (!char.IsHighSurrogate(high)) throw new ArgumentOutOfRangeException("charUnknownHigh", "Valid values are between 55296 and 56319, inclusive.");
            if (!char.IsLowSurrogate(low)) throw new ArgumentOutOfRangeException("charUnknownLow", "Valid values are between 56320 and 57343, inclusive.");
        }

        /// <summary>
        /// What an encoder fallback gives for the char at chars[at], or the surrogate pair there when pair, reported at index: the
        /// chars the encoding then encodes, empty when it gives none; an exception fallback throws.
        /// </summary>
        internal static char[] Encoded(EncoderFallback fallback, char[] chars, int at, bool pair, int index)
        {
            // The core's own fallbacks give their chars at once, as their buffers would; a program's gives them by a buffer it
            // makes for the core, which frees it (Documents/Native-CSharp-Language-Reference.md, 4.6).
            if (fallback is EncoderReplacementFallback replacement) return Repeated(replacement.DefaultString, pair ? 2 : 1);
            if (fallback is EncoderLatin1BestFitFallback || fallback is InternalEncoderBestFitFallback) return Repeated("?", pair ? 2 : 1);
            if (fallback is EncoderExceptionFallback)
                throw pair ? new EncoderFallbackException(CharMessage(char.ConvertToUtf32(chars[at], chars[at + 1]), index), chars[at], chars[at + 1], index)
                    : new EncoderFallbackException(CharMessage(chars[at], index), chars[at], index);
            var buffer = fallback.CreateFallbackBuffer();
            try
            {
                bool any = pair ? buffer.Fallback(chars[at], chars[at + 1], index) : buffer.Fallback(chars[at], index);
                var text = "";
                if (any)
                    for (char c = buffer.GetNextChar(); c != '\0'; c = buffer.GetNextChar()) text += c;
                return text.ToCharArray();
            }
            finally
            {
                Object.Free(buffer);
            }
        }

        /// <summary>What a decoder fallback gives for count bytes at bytes[at], reported at index: the chars it inserts.</summary>
        internal static char[] Decoded(DecoderFallback fallback, byte[] bytes, int at, int count, int index)
        {
            if (fallback is DecoderReplacementFallback replacement) return Repeated(replacement.DefaultString, 1);
            if (fallback is InternalDecoderBestFitFallback) return Repeated("?", 1);
            var unknown = new byte[count];
            for (int i = 0; i < count; i++) unknown[i] = bytes[at + i];
            if (fallback is DecoderExceptionFallback)
                throw new DecoderFallbackException("Unable to translate bytes " + Hex(unknown) + " at index " + index + " from specified code page to Unicode.", unknown, index);
            var buffer = fallback.CreateFallbackBuffer();
            try
            {
                var text = "";
                if (buffer.Fallback(unknown, index))
                    for (char c = buffer.GetNextChar(); c != '\0'; c = buffer.GetNextChar()) text += c;
                return text.ToCharArray();
            }
            finally
            {
                Object.Free(buffer);
            }
        }

        /// <summary>A replacement's chars, times over: an encoder's twice for a surrogate pair, as .NET's buffer gives them.</summary>
        static char[] Repeated(string text, int times)
        {
            var chars = new char[text.Length * times];
            for (int i = 0; i < chars.Length; i++) chars[i] = text[i % text.Length];
            return chars;
        }

        /// <summary>The recursive fallback's exception, for a char a fallback gave that the encoding cannot encode.</summary>
        internal static ArgumentException Recursive(char[] chars, int at) =>
            Recursive(at + 1 < chars.Length && char.IsHighSurrogate(chars[at]) && char.IsLowSurrogate(chars[at + 1]) ? char.ConvertToUtf32(chars[at], chars[at + 1]) : chars[at]);
    }
}
