// The native core's encodings by code page and by name (TO-DO "M6: Binder: Encodings"): .NET's EncodingProvider and
// the CodePagesEncodingProvider that Roslyn registers, which here knows Windows-1252 alone (code page 0, the system's
// ANSI code page in .NET, is taken to be it); the single-byte encodings ASCII, Latin-1 and Windows-1252, a char they
// cannot encode given to the encoder fallback (Latin-1's and Windows-1252's write '?' where .NET's best fit writes a
// near char it has, ',' for U+201A), a byte ASCII does not define to the decoder fallback ('?'); and the encoder of any
// of the core's encodings, which keeps a high surrogate that ends one call for the next, as .NET's do. Decoder, and the
// decoder of any encoding that keeps the bytes a call ends in that begin a char for the next, are TO-DO "Native C#: The
// Surface Report's Rest"'s.
#nullable enable
namespace System.Text
{
    public abstract class EncodingProvider
    {
        public EncodingProvider() { }

        public abstract Encoding? GetEncoding(string name);

        public abstract Encoding? GetEncoding(int codepage);

        /// <summary>The provider's encoding of a name, a clone given the fallbacks, as .NET's.</summary>
        public virtual Encoding? GetEncoding(string name, EncoderFallback encoderFallback, DecoderFallback decoderFallback)
        {
            var encoding = GetEncoding(name);
            if (encoding == null) return null;
            encoding = (Encoding)encoding.Clone();
            encoding.EncoderFallback = encoderFallback;
            encoding.DecoderFallback = decoderFallback;
            return encoding;
        }

        public virtual Encoding? GetEncoding(int codepage, EncoderFallback encoderFallback, DecoderFallback decoderFallback)
        {
            var encoding = GetEncoding(codepage);
            if (encoding == null) return null;
            encoding = (Encoding)encoding.Clone();
            encoding.EncoderFallback = encoderFallback;
            encoding.DecoderFallback = decoderFallback;
            return encoding;
        }

        /// <summary>The encodings the provider lists for Encoding.GetEncodings: none unless it says.</summary>
        public virtual System.Collections.Generic.IEnumerable<EncodingInfo> GetEncodings() => new EncodingInfo[0];
    }

    /// <summary>.NET's provider of the Windows code pages; here Windows-1252, made once.</summary>
    public sealed class CodePagesEncodingProvider : EncodingProvider
    {
        static CodePagesEncodingProvider? s_instance;
        static Encoding? s_windows1252;

        CodePagesEncodingProvider() { }

        public static EncodingProvider Instance
        {
            get
            {
                if (s_instance == null) { long outside = NativeCore.Lasting.Begin(); s_instance = new CodePagesEncodingProvider(); NativeCore.Lasting.End(outside); }
                return s_instance;
            }
        }

        static Encoding Windows1252
        {
            get
            {
                if (s_windows1252 == null) { long outside = NativeCore.Lasting.Begin(); s_windows1252 = new NativeCore.SingleByteEncoding(1252); NativeCore.Lasting.End(outside); }
                return s_windows1252;
            }
        }

        public override Encoding? GetEncoding(int codepage) => codepage == 0 || codepage == 1252 ? Windows1252 : null;

        public override Encoding? GetEncoding(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            return Encoding.Named(name, "windows-1252", "cp1252", "x-ansi") ? Windows1252 : null;
        }
    }

    /// <summary>An encoder of chars to bytes that may keep state between calls.</summary>
    public abstract class Encoder
    {
        protected Encoder() { }

        public abstract int GetByteCount(char[] chars, int index, int count, bool flush);

        public abstract int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex, bool flush);

        public virtual void Reset() { }

        public abstract void Convert(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex, int byteCount, bool flush,
            out int charsUsed, out int bytesUsed, out bool completed);
    }

    /// <summary>A decoder of bytes to chars that may keep state between calls, as .NET's.</summary>
    public abstract class Decoder
    {
        DecoderFallback? _fallback;

        protected Decoder() { }

        public DecoderFallback? Fallback
        {
            get => _fallback;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _fallback = value;
            }
        }

        public virtual void Reset() { }

        public abstract int GetCharCount(byte[] bytes, int index, int count);

        public virtual int GetCharCount(byte[] bytes, int index, int count, bool flush) => GetCharCount(bytes, index, count);

        public virtual int GetCharCount(ReadOnlySpan<byte> bytes, bool flush) => GetCharCount(bytes.ToArray(), 0, bytes.Length, flush);

        public abstract int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex);

        public virtual int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex, bool flush) =>
            GetChars(bytes, byteIndex, byteCount, chars, charIndex);

        /// <summary>The chars of the bytes into a span, through an array as long as it, whose decoder's checks are the span's.</summary>
        public virtual int GetChars(ReadOnlySpan<byte> bytes, Span<char> chars, bool flush)
        {
            var output = new char[chars.Length];
            int written = GetChars(bytes.ToArray(), 0, bytes.Length, output, 0, flush);
            new ReadOnlySpan<char>(output, 0, written).CopyTo(chars);
            return written;
        }

        /// <summary>.NET's Convert of a decoder: the bytes, then half as many and so on, until their chars fit.</summary>
        public virtual void Convert(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex, int charCount, bool flush,
            out int bytesUsed, out int charsUsed, out bool completed)
        {
            Encoding.CheckRange(bytes, nameof(bytes), byteIndex, byteCount, nameof(byteIndex), nameof(byteCount));
            Encoding.CheckRange(chars, nameof(chars), charIndex, charCount, nameof(charIndex), nameof(charCount));
            bytesUsed = byteCount;
            while (bytesUsed > 0)
            {
                if (GetCharCount(bytes, byteIndex, bytesUsed, flush) <= charCount)
                {
                    charsUsed = GetChars(bytes, byteIndex, bytesUsed, chars, charIndex, flush);
                    completed = bytesUsed == byteCount;
                    return;
                }
                flush = false;
                bytesUsed /= 2;
            }
            throw new ArgumentException("Conversion buffer overflow.");
        }

        public virtual void Convert(ReadOnlySpan<byte> bytes, Span<char> chars, bool flush, out int bytesUsed, out int charsUsed, out bool completed)
        {
            var output = new char[chars.Length];
            Convert(bytes.ToArray(), 0, bytes.Length, output, 0, output.Length, flush, out bytesUsed, out charsUsed, out completed);
            new ReadOnlySpan<char>(output, 0, charsUsed).CopyTo(chars);
        }
    }
}

namespace NativeCore
{
    using System;
    using System.Text;

    /// <summary>
    /// The encoder of one of the core's encodings, which encode each char or surrogate pair on its own: a high
    /// surrogate that ends a call without flush is kept for the next, as .NET's encoders keep it.
    /// </summary>
    sealed class EncodingEncoder : Encoder
    {
        readonly Encoding _encoding;
        char _pending;

        public EncodingEncoder(Encoding encoding) { _encoding = encoding; }

        public override void Reset() => _pending = '\0';

        /// <summary>The kept high surrogate, then the chars; held is the high surrogate they end with when not flushed.</summary>
        char[] Input(char[] chars, int index, int count, bool flush, out int end, out char held)
        {
            Encoding.CheckRange(chars, "chars", index, count, "index", "count");
            int kept = _pending != '\0' ? 1 : 0;
            var input = new char[kept + count];
            if (kept == 1) input[0] = _pending;
            for (int i = 0; i < count; i++) input[kept + i] = chars[index + i];
            end = input.Length;
            held = '\0';
            if (!flush && end > 0 && char.IsHighSurrogate(input[end - 1])) held = input[--end];
            return input;
        }

        public override int GetByteCount(char[] chars, int index, int count, bool flush)
        {
            var input = Input(chars, index, count, flush, out int end, out _);
            return _encoding.GetByteCount(input, 0, end);
        }

        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex, bool flush)
        {
            var input = Input(chars, charIndex, charCount, flush, out int end, out char held);
            int written = _encoding.GetBytes(input, 0, end, bytes, byteIndex);
            _pending = held;
            return written;
        }

        /// <summary>
        /// As many chars as fit in byteCount bytes, a surrogate pair whole; completed when all were used. When none fit,
        /// .NET's ArgumentException.
        /// </summary>
        public override void Convert(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex, int byteCount, bool flush,
            out int charsUsed, out int bytesUsed, out bool completed)
        {
            Encoding.CheckRange(bytes, "bytes", byteIndex, byteCount, "byteIndex", "byteCount");
            var input = Input(chars, charIndex, charCount, flush, out int end, out char held);
            int kept = input.Length - charCount;
            int taken = 0, size = 0;
            while (taken < end)
            {
                int unit = taken + 1 < end && char.IsHighSurrogate(input[taken]) && char.IsLowSurrogate(input[taken + 1]) ? 2 : 1;
                int unitSize = _encoding.GetByteCount(input, taken, unit);
                if (size + unitSize > byteCount) break;
                size += unitSize;
                taken += unit;
            }
            if (taken < end && taken <= kept)
                throw new ArgumentException("The output byte buffer is too small to contain the encoded data, encoding codepage '" + _encoding.CodePage
                    + "' and fallback '" + _encoding.EncoderFallback.GetType().FullName + "'.", "bytes");
            bytesUsed = _encoding.GetBytes(input, 0, taken, bytes, byteIndex);
            if (taken == end)
            {
                _pending = held;
                charsUsed = charCount;
            }
            else
            {
                _pending = '\0';
                charsUsed = taken - kept;
            }
            completed = charsUsed == charCount;
        }
    }

    /// <summary>
    /// The decoder of an encoding: the bytes a call ends in that begin a char they do not end (Encoding.Incomplete) are kept
    /// for the next call, unless it flushes, when the fallback is given them; the fallback reports an index from the call's
    /// bytes, -1 for a byte kept from the call before, as .NET's.
    /// </summary>
    sealed class EncodingDecoder : Decoder
    {
        readonly Encoding _encoding;
        byte[]? _pending;

        public EncodingDecoder(Encoding encoding)
        {
            _encoding = encoding;
            Fallback = encoding.DecoderFallback;
        }

        public override void Reset() => _pending = null;

        /// <summary>Whether it keeps bytes of a char for the next call, as .NET's DecoderNLS.HasState (BinaryReader asks it).</summary>
        internal bool HasState => _pending != null;

        /// <summary>The kept bytes, then the bytes; end is where what is decoded now ends, kept the count of the kept bytes.</summary>
        byte[] Input(byte[] bytes, int index, int count, string indexName, string countName, out int kept)
        {
            Encoding.CheckRange(bytes, "bytes", index, count, indexName, countName);
            kept = _pending == null ? 0 : _pending.Length;
            var input = new byte[kept + count];
            for (int i = 0; i < kept; i++) input[i] = _pending![i];
            for (int i = 0; i < count; i++) input[kept + i] = bytes[index + i];
            return input;
        }

        /// <summary>Where the decoding of input up to length stops: before the incomplete char it ends in, unless flushed.</summary>
        int End(byte[] input, int length, bool flush) => flush ? length : length - _encoding.Incomplete(input, 0, length);

        int Decode(byte[] input, int end, char[]? chars, int charIndex, int kept) => _encoding.Decode(input, 0, end, chars, charIndex, kept, Fallback!);

        void Keep(byte[] input, int from, int to)
        {
            if (from == to)
            {
                _pending = null;
                return;
            }
            _pending = new byte[to - from];
            for (int i = from; i < to; i++) _pending[i - from] = input[i];
        }

        ArgumentException TooSmall() => new ArgumentException("The output char buffer is too small to contain the decoded characters, encoding codepage '"
            + _encoding.CodePage + "' and fallback '" + Fallback!.GetType().FullName + "'.", "chars");

        public override int GetCharCount(byte[] bytes, int index, int count) => GetCharCount(bytes, index, count, false);

        public override int GetCharCount(byte[] bytes, int index, int count, bool flush)
        {
            var input = Input(bytes, index, count, "index", "count", out int kept);
            return Decode(input, End(input, input.Length, flush), null, 0, kept);
        }

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex) =>
            GetChars(bytes, byteIndex, byteCount, chars, charIndex, false);

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex, bool flush)
        {
            var input = Input(bytes, byteIndex, byteCount, "byteIndex", "byteCount", out int kept);
            if (chars == null) throw new ArgumentNullException(nameof(chars));
            if (charIndex < 0 || charIndex > chars.Length) throw new ArgumentOutOfRangeException(nameof(charIndex), "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
            int end = End(input, input.Length, flush);
            if (Decode(input, end, null, 0, kept) > chars.Length - charIndex)
            {
                // .NET's UTF-8 decoder first decodes the char its kept bytes begin and lets go of them where that fits, before it finds
                // that the rest does not (DecoderNLS.DrainLeftoverDataForGetChars); UTF-16's and UTF-32's keep their state.
                if (kept > 0 && _encoding is UTF8Encoding && Decode(input, UTF8Encoding.FirstSequence(input, end), null, 0, kept) <= chars.Length - charIndex)
                    _pending = null;
                throw TooSmall();
            }
            int written = Decode(input, end, chars, charIndex, kept);
            Keep(input, end, input.Length);
            return written;
        }

        /// <summary>
        /// As many bytes as their chars fit in charCount, stopping where a char ends, unless all of them fit, when an incomplete
        /// one they end in is kept; completed when all were used. When no char fits, .NET's ArgumentException.
        /// </summary>
        public override void Convert(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex, int charCount, bool flush,
            out int bytesUsed, out int charsUsed, out bool completed)
        {
            Encoding.CheckRange(chars, nameof(chars), charIndex, charCount, nameof(charIndex), nameof(charCount));
            var input = Input(bytes, byteIndex, byteCount, "byteIndex", "byteCount", out int kept);
            int full = input.Length;
            int taken = full, end = End(input, full, flush);
            if (Decode(input, end, null, 0, kept) > charCount)
            {
                // The longest prefix whose chars fit, then back to where a char ends.
                int low = 0, high = full - 1;
                while (low < high)
                {
                    int middle = (low + high + 1) / 2;
                    if (Decode(input, End(input, middle, false), null, 0, kept) <= charCount) low = middle;
                    else high = middle - 1;
                }
                taken = low;
                while (taken > 0 && _encoding.Incomplete(input, 0, taken) != 0) taken--;
                if (taken <= kept) throw TooSmall();
                end = taken;
            }
            charsUsed = Decode(input, end, chars, charIndex, kept);
            Keep(input, end, taken == full ? full : end);
            bytesUsed = taken - kept;
            completed = taken == full;
        }
    }

    /// <summary>ASCII (20127), Latin-1 (28591) or Windows-1252 (1252): a byte for each char, the fallbacks for what has none.</summary>
    sealed class SingleByteEncoding : Encoding
    {
        // Windows-1252's chars for bytes 0x80 to 0x9F; the five it does not define are their own code points, as .NET's are.
        static readonly string s_windows1252 = "€\u0081‚ƒ„…†‡ˆ‰Š‹Œ\u008DŽ\u008F"
            + "\u0090‘’“”•–—˜™š›œ\u009DžŸ";

        public SingleByteEncoding(int codePage) : base(codePage)
        {
            if (codePage == 28591) SetFallbacks(EncoderLatin1BestFitFallback.Instance, DecoderFallback.ReplacementFallback);
            else if (codePage == 1252) SetFallbacks(new InternalEncoderBestFitFallback(1252), new InternalDecoderBestFitFallback(1252));
        }

        public override bool IsSingleByte => true;

        public override bool IsAlwaysNormalized(NormalizationForm form) => CodePage == 28591 && form == NormalizationForm.FormC;

        /// <summary>A byte's char, or -1 where ASCII does not define it.</summary>
        int CharOf(byte b) => b < 0x80 ? b : CodePage == 20127 ? -1 : CodePage == 1252 && b < 0xA0 ? s_windows1252[b - 0x80] : b;

        /// <summary>A char's byte, or -1 where the encoding has none.</summary>
        int ByteOf(char c)
        {
            if (c < 0x80) return c;
            if (CodePage == 28591) return c <= 0xFF ? c : -1;
            if (CodePage == 1252)
            {
                if (c >= 0xA0 && c <= 0xFF) return c;
                for (int i = 0; i < 32; i++)
                    if (s_windows1252[i] == c) return 0x80 + i;
            }
            return -1;
        }

        public override int GetMaxByteCount(int charCount) => MaxBytes(charCount, 1);

        public override int GetMaxCharCount(int byteCount)
        {
            if (byteCount < 0) throw new ArgumentOutOfRangeException(nameof(byteCount), "Non-negative number required.");
            return MaxChars(byteCount);
        }

        public override int GetByteCount(char[] chars, int index, int count)
        {
            CheckRange(chars, "chars", index, count, "index", "count");
            return Encode(chars, index, count, null, 0, index, false);
        }

        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            CheckRange(chars, "chars", charIndex, charCount, "charIndex", "charCount");
            CheckOutput(bytes, "bytes", byteIndex, "byteIndex", Encode(chars, charIndex, charCount, null, 0, charIndex, false));
            return Encode(chars, charIndex, charCount, bytes, byteIndex, charIndex, false);
        }

        /// <summary>A byte for each char the encoding has; the encoder fallback's chars for one it has not, a surrogate pair together.</summary>
        int Encode(char[] chars, int index, int count, byte[]? bytes, int byteIndex, int origin, bool fallingBack)
        {
            int written = 0, end = index + count;
            for (int i = index; i < end; i++)
            {
                int b = ByteOf(chars[i]);
                if (b < 0)
                {
                    if (fallingBack) throw Fallbacks.Recursive(chars, i);
                    bool pair = char.IsHighSurrogate(chars[i]) && i + 1 < end && char.IsLowSurrogate(chars[i + 1]);
                    var replacement = Fallbacks.Encoded(EncoderFallback, chars, i, pair, i - origin);
                    written += Encode(replacement, 0, replacement.Length, bytes, byteIndex + written, 0, true);
                    if (pair) i++;
                    continue;
                }
                if (bytes != null) bytes[byteIndex + written] = (byte)b;
                written++;
            }
            return written;
        }

        public override int GetCharCount(byte[] bytes, int index, int count)
        {
            CheckRange(bytes, "bytes", index, count, "index", "count");
            return Decode(bytes, index, count, null, 0, index, DecoderFallback);
        }

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
        {
            CheckRange(bytes, "bytes", byteIndex, byteCount, "byteIndex", "byteCount");
            CheckOutput(chars, "chars", charIndex, "charIndex", Decode(bytes, byteIndex, byteCount, null, 0, byteIndex, DecoderFallback));
            return Decode(bytes, byteIndex, byteCount, chars, charIndex, byteIndex, DecoderFallback);
        }

        internal override int Decode(byte[] bytes, int index, int count, char[]? chars, int charIndex, int origin, DecoderFallback fallback)
        {
            int n = 0;
            for (int i = index; i < index + count; i++)
            {
                int c = CharOf(bytes[i]);
                if (c < 0) n += Insert(Fallbacks.Decoded(fallback, bytes, i, 1, i - origin), chars, charIndex + n);
                else
                {
                    if (chars != null) chars[charIndex + n] = (char)c;
                    n++;
                }
            }
            return n;
        }
    }
}
