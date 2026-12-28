// The native core's System.Text.Encoding (TO-DO "M3: Resources and Encodings", the user's answer (a)): UTF-8 and
// UTF-16, little- and big-endian, as .NET's: what is not valid becomes U+FFFD (each maximal invalid subsequence of
// UTF-8 one, each lone surrogate one), or throws where the encoding was made to throw. ASCII, Latin-1 and the code
// pages providers give, Windows-1252 among them, and the encoders that keep state between calls are in
// EncodingProvider.cs (TO-DO "M6: Binder: Encodings"). UTF-32, the fallbacks (EncodingFallbacks.cs), decoders that keep
// state, the span members, the names and flags of .NET's table of code pages, clones and the transcoding stream
// (TranscodingStream.cs) are TO-DO "Native C#: The Surface Report's Rest"'s.
#nullable enable
namespace System.Text
{
    public abstract class Encoding : ICloneable
    {
        static UTF8Encoding? s_utf8, s_default;
        static UnicodeEncoding? s_unicode, s_bigEndianUnicode;
        static UTF32Encoding? s_utf32;
        static Encoding? s_ascii, s_latin1;
        static EncodingProvider[]? s_providers;
        readonly int _codePage;
        EncoderFallback _encoderFallback;
        DecoderFallback _decoderFallback;
        bool _isReadOnly = true;

        protected Encoding() : this(0) { }

        /// <summary>An encoding of a code page, with the replacement fallbacks of "?".</summary>
        protected Encoding(int codePage)
        {
            if (codePage < 0) throw new ArgumentOutOfRangeException(nameof(codePage), codePage, "codePage ('" + codePage + "') must be a non-negative value.");
            _codePage = codePage;
            _encoderFallback = EncoderFallback.ReplacementFallback;
            _decoderFallback = DecoderFallback.ReplacementFallback;
        }

        protected Encoding(int codePage, EncoderFallback? encoderFallback, DecoderFallback? decoderFallback)
        {
            if (codePage < 0) throw new ArgumentOutOfRangeException(nameof(codePage), codePage, "codePage ('" + codePage + "') must be a non-negative value.");
            _codePage = codePage;
            _encoderFallback = encoderFallback ?? EncoderFallback.ReplacementFallback;
            _decoderFallback = decoderFallback ?? DecoderFallback.ReplacementFallback;
        }

        /// <summary>The fallbacks an encoding's constructor chooses, as .NET's SetDefaultFallbacks.</summary>
        private protected void SetFallbacks(EncoderFallback encoderFallback, DecoderFallback decoderFallback)
        {
            _encoderFallback = encoderFallback;
            _decoderFallback = decoderFallback;
        }

        public EncoderFallback EncoderFallback
        {
            get => _encoderFallback;
            set
            {
                if (_isReadOnly) throw new InvalidOperationException("Instance is read-only.");
                if (value == null) throw new ArgumentNullException(nameof(value));
                _encoderFallback = value;
            }
        }

        public DecoderFallback DecoderFallback
        {
            get => _decoderFallback;
            set
            {
                if (_isReadOnly) throw new InvalidOperationException("Instance is read-only.");
                if (value == null) throw new ArgumentNullException(nameof(value));
                _decoderFallback = value;
            }
        }

        /// <summary>Whether the fallbacks cannot be set: every encoding but a clone.</summary>
        public bool IsReadOnly => _isReadOnly;

        /// <summary>A copy whose fallbacks can be set.</summary>
        public virtual object Clone()
        {
            var clone = (Encoding)MemberwiseClone();
            clone._isReadOnly = false;
            return clone;
        }

        /// <summary>UTF-8 that writes a byte order mark (GetPreamble).</summary>
        public static Encoding UTF8
        {
            get
            {
                if (s_utf8 == null) { long outside = NativeCore.Lasting.Begin(); s_utf8 = new UTF8Encoding(true); NativeCore.Lasting.End(outside); }
                return s_utf8;
            }
        }

        /// <summary>UTF-8 without a byte order mark, as .NET's default.</summary>
        public static Encoding Default
        {
            get
            {
                if (s_default == null) { long outside = NativeCore.Lasting.Begin(); s_default = new UTF8Encoding(false); NativeCore.Lasting.End(outside); }
                return s_default;
            }
        }

        /// <summary>UTF-16, little-endian, with a byte order mark.</summary>
        public static Encoding Unicode
        {
            get
            {
                if (s_unicode == null) { long outside = NativeCore.Lasting.Begin(); s_unicode = new UnicodeEncoding(false, true); NativeCore.Lasting.End(outside); }
                return s_unicode;
            }
        }

        public static Encoding BigEndianUnicode
        {
            get
            {
                if (s_bigEndianUnicode == null) { long outside = NativeCore.Lasting.Begin(); s_bigEndianUnicode = new UnicodeEncoding(true, true); NativeCore.Lasting.End(outside); }
                return s_bigEndianUnicode;
            }
        }

        public static Encoding ASCII
        {
            get
            {
                if (s_ascii == null) { long outside = NativeCore.Lasting.Begin(); s_ascii = new NativeCore.SingleByteEncoding(20127); NativeCore.Lasting.End(outside); }
                return s_ascii;
            }
        }

        public static Encoding Latin1
        {
            get
            {
                if (s_latin1 == null) { long outside = NativeCore.Lasting.Begin(); s_latin1 = new NativeCore.SingleByteEncoding(28591); NativeCore.Lasting.End(outside); }
                return s_latin1;
            }
        }

        /// <summary>UTF-32, little-endian, with a byte order mark.</summary>
        public static Encoding UTF32
        {
            get
            {
                if (s_utf32 == null) { long outside = NativeCore.Lasting.Begin(); s_utf32 = new UTF32Encoding(false, true); NativeCore.Lasting.End(outside); }
                return s_utf32;
            }
        }

        /// <summary>A provider asked first by GetEncoding, in the order they were registered; one registered again is kept once.</summary>
        public static void RegisterProvider(EncodingProvider provider)
        {
            if (provider == null) throw new ArgumentNullException(nameof(provider));
            var providers = s_providers ?? new EncodingProvider[0];
            for (int i = 0; i < providers.Length; i++)
                if ((object)providers[i] == provider) return;
            var more = new EncodingProvider[providers.Length + 1];
            for (int i = 0; i < providers.Length; i++) more[i] = providers[i];
            more[providers.Length] = provider;
            s_providers = more;
        }

        /// <summary>The encoding of a code page: a registered provider's, else .NET's own (TO-DO "M6: Binder: Encodings").</summary>
        public static Encoding GetEncoding(int codepage)
        {
            if (s_providers != null)
                for (int i = 0; i < s_providers.Length; i++)
                    if (s_providers[i].GetEncoding(codepage) is { } provided) return provided;
            switch (codepage)
            {
                case 0: return Default;
                case 1200: return Unicode;
                case 1201: return BigEndianUnicode;
                case 12000: return UTF32;
                case 12001: return NativeCore.EncodingTable.UTF32BigEndian;
                case 65001: return UTF8;
                case 20127: return ASCII;
                case 28591: return Latin1;
                case 65000: throw new NotSupportedException("Support for UTF-7 is disabled. See https://aka.ms/dotnet-warnings/SYSLIB0001 for more information.");
                case 1: case 2: case 3: case 42:
                    throw new ArgumentException(codepage + " is not a supported code page.", nameof(codepage));
            }
            if (codepage < 0 || codepage > 65535) throw new ArgumentOutOfRangeException(nameof(codepage), "Valid values are between 0 and 65535, inclusive.");
            throw new NotSupportedException("No data is available for encoding " + codepage + ". For information on defining a custom encoding, see the documentation for the Encoding.RegisterProvider method.");
        }

        /// <summary>The encoding of a name, ignoring case: a registered provider's, else the code page of .NET's own names.</summary>
        public static Encoding GetEncoding(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (s_providers != null)
                for (int i = 0; i < s_providers.Length; i++)
                    if (s_providers[i].GetEncoding(name) is { } provided) return provided;
            return GetEncoding(NativeCore.EncodingTable.CodePageOf(name));
        }

        /// <summary>A registered provider's encoding of a code page with the fallbacks, else a clone of the code page's encoding given them.</summary>
        public static Encoding GetEncoding(int codepage, EncoderFallback encoderFallback, DecoderFallback decoderFallback)
        {
            if (s_providers != null)
                for (int i = 0; i < s_providers.Length; i++)
                    if (s_providers[i].GetEncoding(codepage, encoderFallback, decoderFallback) is { } provided) return provided;
            var clone = (Encoding)GetEncoding(codepage).Clone();
            clone.EncoderFallback = encoderFallback;
            clone.DecoderFallback = decoderFallback;
            return clone;
        }

        public static Encoding GetEncoding(string name, EncoderFallback encoderFallback, DecoderFallback decoderFallback)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (s_providers != null)
                for (int i = 0; i < s_providers.Length; i++)
                    if (s_providers[i].GetEncoding(name, encoderFallback, decoderFallback) is { } provided) return provided;
            return GetEncoding(NativeCore.EncodingTable.CodePageOf(name), encoderFallback, decoderFallback);
        }

        /// <summary>
        /// The encodings .NET knows by itself, in its order, then those the registered providers list that are not among them;
        /// the core's code pages provider lists none.
        /// </summary>
        public static EncodingInfo[] GetEncodings()
        {
            var infos = new System.Collections.Generic.List<EncodingInfo>(NativeCore.EncodingTable.Infos());
            if (s_providers != null)
                for (int i = 0; i < s_providers.Length; i++)
                    foreach (var info in s_providers[i].GetEncodings())
                    {
                        bool listed = false;
                        for (int j = 0; j < infos.Count && !listed; j++) listed = infos[j].CodePage == info.CodePage;
                        if (!listed) infos.Add(info);
                    }
            return infos.ToArray();
        }

        /// <summary>The bytes of one encoding as another's, through their chars.</summary>
        public static byte[] Convert(Encoding srcEncoding, Encoding dstEncoding, byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            return Convert(srcEncoding, dstEncoding, bytes, 0, bytes.Length);
        }

        public static byte[] Convert(Encoding srcEncoding, Encoding dstEncoding, byte[] bytes, int index, int count)
        {
            if (srcEncoding == null) throw new ArgumentNullException(nameof(srcEncoding));
            if (dstEncoding == null) throw new ArgumentNullException(nameof(dstEncoding));
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            return dstEncoding.GetBytes(srcEncoding.GetChars(bytes, index, count));
        }

        /// <summary>A stream that reads and writes an inner stream's text in another encoding (NativeCore.TranscodingStream).</summary>
        public static System.IO.Stream CreateTranscodingStream(System.IO.Stream innerStream, Encoding innerStreamEncoding, Encoding outerStreamEncoding, bool leaveOpen = false)
        {
            if (innerStream == null) throw new ArgumentNullException(nameof(innerStream));
            if (innerStreamEncoding == null) throw new ArgumentNullException(nameof(innerStreamEncoding));
            if (outerStreamEncoding == null) throw new ArgumentNullException(nameof(outerStreamEncoding));
            return new NativeCore.TranscodingStream(innerStream, innerStreamEncoding, outerStreamEncoding, leaveOpen);
        }

        /// <summary>Whether a name is one of these, ignoring case, as .NET's names of encodings are.</summary>
        internal static bool Named(string name, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
                if (string.Equals(name, names[i], StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>An encoder of this encoding that keeps a high surrogate ending one call for the next (TO-DO "M6: Binder: Encodings").</summary>
        public virtual Encoder GetEncoder() => new NativeCore.EncodingEncoder(this);

        /// <summary>A decoder of this encoding that keeps the bytes a call ends in that begin a char for the next.</summary>
        public virtual Decoder GetDecoder() => new NativeCore.EncodingDecoder(this);

        public virtual int CodePage => _codePage;

        // The names and flags of .NET's table of code pages; a code page not in it throws .NET's NotSupportedException.
        public virtual string WebName => Datum.WebName;

        public virtual string BodyName => Datum.BodyName;

        public virtual string HeaderName => Datum.HeaderName;

        public virtual string EncodingName => Datum.EncodingName;

        public virtual int WindowsCodePage => Datum.WindowsCodePage;

        public virtual bool IsBrowserDisplay => Datum.IsBrowserDisplay;

        public virtual bool IsBrowserSave => Datum.IsBrowserSave;

        public virtual bool IsMailNewsDisplay => Datum.IsMailNewsDisplay;

        public virtual bool IsMailNewsSave => Datum.IsMailNewsSave;

        NativeCore.CodePageDatum Datum => NativeCore.EncodingTable.Datum(_codePage, this is NativeCore.SingleByteEncoding)
            ?? throw new NotSupportedException("No data is available for encoding " + _codePage + ". For information on defining a custom encoding, see the documentation for the Encoding.RegisterProvider method.");

        public virtual bool IsSingleByte => false;

        public bool IsAlwaysNormalized() => IsAlwaysNormalized(NormalizationForm.FormC);

        public virtual bool IsAlwaysNormalized(NormalizationForm form) => false;

        public virtual ReadOnlySpan<byte> Preamble => GetPreamble();

        /// <summary>An encoding equals another of its code page with fallbacks equal to its own.</summary>
        public override bool Equals(object? value) =>
            value is Encoding that && _codePage == that._codePage && _encoderFallback.Equals(that._encoderFallback) && _decoderFallback.Equals(that._decoderFallback);

        public override int GetHashCode() => _codePage + _encoderFallback.GetHashCode() + _decoderFallback.GetHashCode();

        public abstract int GetByteCount(char[] chars, int index, int count);

        public abstract int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex);

        public abstract int GetCharCount(byte[] bytes, int index, int count);

        public abstract int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex);

        public abstract int GetMaxByteCount(int charCount);

        public abstract int GetMaxCharCount(int byteCount);

        public virtual byte[] GetPreamble() => new byte[0];

        public virtual int GetByteCount(char[] chars)
        {
            if (chars == null) throw new ArgumentNullException(nameof(chars));
            return GetByteCount(chars, 0, chars.Length);
        }

        public virtual int GetByteCount(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return GetByteCount(CharsOf(s), 0, s.Length);
        }

        public virtual byte[] GetBytes(char[] chars)
        {
            if (chars == null) throw new ArgumentNullException(nameof(chars));
            return GetBytes(chars, 0, chars.Length);
        }

        public virtual byte[] GetBytes(char[] chars, int index, int count)
        {
            var bytes = new byte[GetByteCount(chars, index, count)];
            GetBytes(chars, index, count, bytes, 0);
            return bytes;
        }

        public virtual byte[] GetBytes(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return GetBytes(CharsOf(s), 0, s.Length);
        }

        public virtual int GetBytes(string s, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return GetBytes(CharsOf(s), charIndex, charCount, bytes, byteIndex);
        }

        /// <summary>The count of the bytes of count chars of a string from index, with .NET's checks.</summary>
        public int GetByteCount(string s, int index, int count)
        {
            var chars = CharsOf(s, index, count);
            return GetByteCount(chars, 0, chars.Length);
        }

        public byte[] GetBytes(string s, int index, int count)
        {
            var chars = CharsOf(s, index, count);
            return GetBytes(chars, 0, chars.Length);
        }

        static char[] CharsOf(string s, int index, int count)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(index, s.Length - count, nameof(index));
            var chars = new char[count];
            s.CopyTo(index, chars, 0, count);
            return chars;
        }

        // The span members: the chars or bytes copied to an array, encoded or decoded there, and the result copied out.
        public virtual int GetByteCount(ReadOnlySpan<char> chars) => GetByteCount(chars.ToArray(), 0, chars.Length);

        public virtual int GetBytes(ReadOnlySpan<char> chars, Span<byte> bytes)
        {
            var encoded = GetBytes(chars.ToArray(), 0, chars.Length);
            if (encoded.Length > bytes.Length)
                throw new ArgumentException("The output byte buffer is too small to contain the encoded data, encoding codepage '" + CodePage + "' and fallback '"
                    + EncoderFallback.GetType().FullName + "'.", nameof(bytes));
            new ReadOnlySpan<byte>(encoded).CopyTo(bytes);
            return encoded.Length;
        }

        public virtual bool TryGetBytes(ReadOnlySpan<char> chars, Span<byte> bytes, out int bytesWritten)
        {
            var encoded = GetBytes(chars.ToArray(), 0, chars.Length);
            if (encoded.Length > bytes.Length)
            {
                bytesWritten = 0;
                return false;
            }
            new ReadOnlySpan<byte>(encoded).CopyTo(bytes);
            bytesWritten = encoded.Length;
            return true;
        }

        public virtual int GetCharCount(ReadOnlySpan<byte> bytes) => GetCharCount(bytes.ToArray(), 0, bytes.Length);

        public virtual int GetChars(ReadOnlySpan<byte> bytes, Span<char> chars)
        {
            var decoded = GetChars(bytes.ToArray(), 0, bytes.Length);
            if (decoded.Length > chars.Length)
                throw new ArgumentException("The output char buffer is too small to contain the decoded characters, encoding codepage '" + CodePage + "' and fallback '"
                    + DecoderFallback.GetType().FullName + "'.", nameof(chars));
            new ReadOnlySpan<char>(decoded).CopyTo(chars);
            return decoded.Length;
        }

        public virtual bool TryGetChars(ReadOnlySpan<byte> bytes, Span<char> chars, out int charsWritten)
        {
            var decoded = GetChars(bytes.ToArray(), 0, bytes.Length);
            if (decoded.Length > chars.Length)
            {
                charsWritten = 0;
                return false;
            }
            new ReadOnlySpan<char>(decoded).CopyTo(chars);
            charsWritten = decoded.Length;
            return true;
        }

        public string GetString(ReadOnlySpan<byte> bytes) => GetString(bytes.ToArray(), 0, bytes.Length);

        public virtual int GetCharCount(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            return GetCharCount(bytes, 0, bytes.Length);
        }

        public virtual char[] GetChars(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            return GetChars(bytes, 0, bytes.Length);
        }

        public virtual char[] GetChars(byte[] bytes, int index, int count)
        {
            var chars = new char[GetCharCount(bytes, index, count)];
            GetChars(bytes, index, count, chars, 0);
            return chars;
        }

        public virtual string GetString(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            return GetString(bytes, 0, bytes.Length);
        }

        public virtual string GetString(byte[] bytes, int index, int count)
        {
            var chars = GetChars(bytes, index, count);
            return NativeCore.Intrinsics.StringOf(chars, 0, chars.Length);
        }

        /// <summary>The string of byteCount bytes at a pointer, copied first (TO-DO "M6: Binder: Encodings").</summary>
        public unsafe string GetString(byte* bytes, int byteCount)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (byteCount < 0) throw new ArgumentOutOfRangeException(nameof(byteCount), "Non-negative number required.");
            var copy = new byte[byteCount];
            for (int i = 0; i < byteCount; i++) copy[i] = NativeCore.Intrinsics.ReadElement<byte>(bytes, i);
            return GetString(copy, 0, byteCount);
        }

        static char[] CharsOf(string s)
        {
            var chars = new char[s.Length];
            s.CopyTo(0, chars, 0, s.Length);
            return chars;
        }

        /// <summary>The arguments' checks of .NET's: a buffer and a range in it.</summary>
        internal static void CheckRange<T>(T[]? buffer, string bufferName, int index, int count, string indexName, string countName)
        {
            if (buffer == null) throw new ArgumentNullException(bufferName);
            if (index < 0) throw new ArgumentOutOfRangeException(indexName, "Non-negative number required.");
            if (count < 0) throw new ArgumentOutOfRangeException(countName, "Non-negative number required.");
            if (buffer.Length - index < count) throw new ArgumentOutOfRangeException(bufferName, "Index and count must refer to a location within the buffer.");
        }

        /// <summary>The checks of an output buffer: the index in it, and room for what is written there.</summary>
        internal static void CheckOutput<T>(T[]? buffer, string bufferName, int index, string indexName, int needed)
        {
            if (buffer == null) throw new ArgumentNullException(bufferName);
            if (index < 0 || index > buffer.Length) throw new ArgumentOutOfRangeException(indexName, "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
            if (buffer.Length - index < needed) throw new ArgumentException("The output buffer is too small to contain the result.", bufferName);
        }

        /// <summary>
        /// GetMaxByteCount's count, computed as .NET's: (charCount + 1) times the encoder fallback's longest replacement where
        /// that is more than one, times bytesPerChar; ArgumentOutOfRangeException where an int cannot hold it.
        /// </summary>
        internal int MaxBytes(int charCount, int bytesPerChar)
        {
            if (charCount < 0) throw new ArgumentOutOfRangeException(nameof(charCount), "Non-negative number required.");
            long count = (long)charCount + 1;
            if (_encoderFallback.MaxCharCount > 1) count *= _encoderFallback.MaxCharCount;
            count *= bytesPerChar;
            if (count > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(charCount), "Too many characters. The resulting number of bytes is larger than what can be returned as an int.");
            return (int)count;
        }

        /// <summary>GetMaxCharCount's count: chars times the decoder fallback's longest replacement where that is more than one.</summary>
        internal int MaxChars(long chars)
        {
            if (_decoderFallback.MaxCharCount > 1) chars *= _decoderFallback.MaxCharCount;
            if (chars > int.MaxValue) throw new ArgumentOutOfRangeException("byteCount", "Too many bytes. The resulting number of chars is larger than what can be returned as an int.");
            return (int)chars;
        }

        /// <summary>The count of trailing bytes a decoder keeps for its next call: those that begin a char they do not end.</summary>
        internal virtual int Incomplete(byte[] bytes, int index, int count) => 0;

        /// <summary>
        /// The chars of count bytes from index, written from charIndex when chars is not null; their count. The core's encodings
        /// give the fallback the bytes they cannot decode, at their index from origin, as a decoder asks; others decode as they do.
        /// </summary>
        internal virtual int Decode(byte[] bytes, int index, int count, char[]? chars, int charIndex, int origin, DecoderFallback fallback) =>
            chars == null ? GetCharCount(bytes, index, count) : GetChars(bytes, index, count, chars, charIndex);

        /// <summary>A fallback's chars written at a place when chars is not null; their count.</summary>
        internal static int Insert(char[] replacement, char[]? chars, int at)
        {
            if (chars != null)
                for (int i = 0; i < replacement.Length; i++) chars[at + i] = replacement[i];
            return replacement.Length;
        }
    }

    /// <summary>
    /// UTF-8: one to four bytes for each code point; a lone surrogate, and each maximal invalid subsequence of bytes, go to
    /// the fallbacks, U+FFFD's replacement or the exceptions of an encoding made to throw.
    /// </summary>
    public class UTF8Encoding : Encoding
    {
        readonly bool _emitIdentifier;

        public UTF8Encoding() : this(false) { }

        public UTF8Encoding(bool encoderShouldEmitUTF8Identifier) : this(encoderShouldEmitUTF8Identifier, false) { }

        public UTF8Encoding(bool encoderShouldEmitUTF8Identifier, bool throwOnInvalidBytes) : base(65001)
        {
            _emitIdentifier = encoderShouldEmitUTF8Identifier;
            if (throwOnInvalidBytes) SetFallbacks(EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            else SetFallbacks(EncoderReplacementFallback.Unicode, DecoderReplacementFallback.Unicode);
        }

        public override byte[] GetPreamble() => _emitIdentifier ? new byte[] { 0xEF, 0xBB, 0xBF } : new byte[0];

        public override int GetMaxByteCount(int charCount) => MaxBytes(charCount, 3);

        public override int GetMaxCharCount(int byteCount)
        {
            if (byteCount < 0) throw new ArgumentOutOfRangeException(nameof(byteCount), "Non-negative number required.");
            return MaxChars((long)byteCount + 1);
        }

        public override int GetByteCount(char[] chars, int index, int count)
        {
            CheckRange(chars, nameof(chars), index, count, nameof(index), nameof(count));
            return Encode(chars, index, count, null, 0, false);
        }

        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            CheckRange(chars, nameof(chars), charIndex, charCount, nameof(charIndex), nameof(charCount));
            CheckOutput(bytes, nameof(bytes), byteIndex, nameof(byteIndex), Encode(chars, charIndex, charCount, null, 0, false));
            return Encode(chars, charIndex, charCount, bytes, byteIndex, false);
        }

        public override int GetCharCount(byte[] bytes, int index, int count)
        {
            CheckRange(bytes, nameof(bytes), index, count, nameof(index), nameof(count));
            return Decode(bytes, index, count, null, 0, index, DecoderFallback);
        }

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
        {
            CheckRange(bytes, nameof(bytes), byteIndex, byteCount, nameof(byteIndex), nameof(byteCount));
            CheckOutput(chars, nameof(chars), charIndex, nameof(charIndex), Decode(bytes, byteIndex, byteCount, null, 0, byteIndex, DecoderFallback));
            return Decode(bytes, byteIndex, byteCount, chars, charIndex, byteIndex, DecoderFallback);
        }

        public override bool Equals(object? value) => value is UTF8Encoding other && other._emitIdentifier == _emitIdentifier
            && EncoderFallback.Equals(other.EncoderFallback) && DecoderFallback.Equals(other.DecoderFallback);

        public override int GetHashCode() => EncoderFallback.GetHashCode() + DecoderFallback.GetHashCode() + CodePage + (_emitIdentifier ? 1 : 0);

        /// <summary>
        /// The bytes of the chars, written from byteIndex when bytes is not null; their count. A lone surrogate is the encoder
        /// fallback's chars, encoded in turn (fallingBack), where one that is not valid either throws .NET's recursive fallback.
        /// </summary>
        int Encode(char[] chars, int index, int count, byte[]? bytes, int byteIndex, bool fallingBack)
        {
            int n = 0, end = index + count;
            for (int i = index; i < end; i++)
            {
                int c = chars[i];
                if (c >= 0xD800 && c <= 0xDFFF)
                {
                    if (c <= 0xDBFF && i + 1 < end && chars[i + 1] >= 0xDC00 && chars[i + 1] <= 0xDFFF)
                    {
                        c = 0x10000 + ((c - 0xD800) << 10) + (chars[i + 1] - 0xDC00);
                        i++;
                    }
                    else
                    {
                        if (fallingBack) throw NativeCore.Fallbacks.Recursive(chars, i);
                        var replacement = NativeCore.Fallbacks.Encoded(EncoderFallback, chars, i, false, i - index);
                        n += Encode(replacement, 0, replacement.Length, bytes, byteIndex + n, true);
                        continue;
                    }
                }
                if (c < 0x80)
                {
                    if (bytes != null) bytes[byteIndex + n] = (byte)c;
                    n++;
                }
                else if (c < 0x800)
                {
                    if (bytes != null)
                    {
                        bytes[byteIndex + n] = (byte)(0xC0 | (c >> 6));
                        bytes[byteIndex + n + 1] = (byte)(0x80 | (c & 0x3F));
                    }
                    n += 2;
                }
                else if (c < 0x10000)
                {
                    if (bytes != null)
                    {
                        bytes[byteIndex + n] = (byte)(0xE0 | (c >> 12));
                        bytes[byteIndex + n + 1] = (byte)(0x80 | ((c >> 6) & 0x3F));
                        bytes[byteIndex + n + 2] = (byte)(0x80 | (c & 0x3F));
                    }
                    n += 3;
                }
                else
                {
                    if (bytes != null)
                    {
                        bytes[byteIndex + n] = (byte)(0xF0 | (c >> 18));
                        bytes[byteIndex + n + 1] = (byte)(0x80 | ((c >> 12) & 0x3F));
                        bytes[byteIndex + n + 2] = (byte)(0x80 | ((c >> 6) & 0x3F));
                        bytes[byteIndex + n + 3] = (byte)(0x80 | (c & 0x3F));
                    }
                    n += 4;
                }
            }
            return n;
        }

        /// <summary>
        /// The chars of the bytes, written from charIndex when chars is not null; their count. A sequence stops at the first
        /// byte that cannot continue it (Unicode's maximal subparts), which then starts the next one; the fallback is given each
        /// invalid subsequence, at its index from origin.
        /// </summary>
        internal override int Decode(byte[] bytes, int index, int count, char[]? chars, int charIndex, int origin, DecoderFallback fallback)
        {
            int n = 0, end = index + count, i = index;
            while (i < end)
            {
                int b = bytes[i];
                int value = b, need = 0, min = 0x80, max = 0xBF;
                bool valid = true;
                if (b < 0x80) need = 0;
                else if (b >= 0xC2 && b <= 0xDF) { need = 1; value = b & 0x1F; }
                else if (b >= 0xE0 && b <= 0xEF)
                {
                    need = 2;
                    value = b & 0x0F;
                    if (b == 0xE0) min = 0xA0;
                    else if (b == 0xED) max = 0x9F;
                }
                else if (b >= 0xF0 && b <= 0xF4)
                {
                    need = 3;
                    value = b & 0x07;
                    if (b == 0xF0) min = 0x90;
                    else if (b == 0xF4) max = 0x8F;
                }
                else valid = false;
                int j = i + 1;
                for (int k = 0; valid && k < need; k++)
                {
                    if (j >= end || bytes[j] < min || bytes[j] > max) valid = false;
                    else
                    {
                        value = (value << 6) | (bytes[j] & 0x3F);
                        min = 0x80;
                        max = 0xBF;
                        j++;
                    }
                }
                if (!valid) n += Insert(NativeCore.Fallbacks.Decoded(fallback, bytes, i, j - i, i - origin), chars, charIndex + n);
                else if (value >= 0x10000)
                {
                    if (chars != null)
                    {
                        chars[charIndex + n] = (char)(0xD800 + ((value - 0x10000) >> 10));
                        chars[charIndex + n + 1] = (char)(0xDC00 + ((value - 0x10000) & 0x3FF));
                    }
                    n += 2;
                }
                else
                {
                    if (chars != null) chars[charIndex + n] = (char)value;
                    n++;
                }
                i = j;
            }
            return n;
        }

        /// <summary>The bytes a sequence the bytes end in has, when it is valid so far and not complete.</summary>
        internal override int Incomplete(byte[] bytes, int index, int count)
        {
            int end = index + count;
            for (int back = 1; back <= 3 && back <= count; back++)
            {
                int b = bytes[end - back];
                if (b < 0x80) return 0;
                if (b < 0xC0) continue;
                int need = b >= 0xC2 && b <= 0xDF ? 1 : b >= 0xE0 && b <= 0xEF ? 2 : b >= 0xF0 && b <= 0xF4 ? 3 : 0;
                if (need < back) return 0;
                int min = b == 0xE0 ? 0xA0 : b == 0xF0 ? 0x90 : 0x80, max = b == 0xED ? 0x9F : b == 0xF4 ? 0x8F : 0xBF;
                for (int k = end - back + 1; k < end; k++)
                {
                    if (bytes[k] < min || bytes[k] > max) return 0;
                    min = 0x80;
                    max = 0xBF;
                }
                return back;
            }
            return 0;
        }

        /// <summary>The bytes of the first sequence of count bytes, as Decode takes them: a code point's, or a maximal invalid subsequence's.</summary>
        internal static int FirstSequence(byte[] bytes, int count)
        {
            if (count == 0) return 0;
            int b = bytes[0];
            int need = 0, min = 0x80, max = 0xBF;
            if (b < 0x80) return 1;
            if (b >= 0xC2 && b <= 0xDF) need = 1;
            else if (b >= 0xE0 && b <= 0xEF)
            {
                need = 2;
                if (b == 0xE0) min = 0xA0;
                else if (b == 0xED) max = 0x9F;
            }
            else if (b >= 0xF0 && b <= 0xF4)
            {
                need = 3;
                if (b == 0xF0) min = 0x90;
                else if (b == 0xF4) max = 0x8F;
            }
            else return 1;
            int j = 1;
            for (int k = 0; k < need; k++)
            {
                if (j >= count || bytes[j] < min || bytes[j] > max) break;
                min = 0x80;
                max = 0xBF;
                j++;
            }
            return j;
        }
    }

    /// <summary>UTF-16, two bytes for each char in the order chosen; a lone surrogate, and an odd last byte, go to the fallbacks.</summary>
    public class UnicodeEncoding : Encoding
    {
        readonly bool _bigEndian, _byteOrderMark;

        public UnicodeEncoding() : this(false, true) { }

        public UnicodeEncoding(bool bigEndian, bool byteOrderMark) : this(bigEndian, byteOrderMark, false) { }

        public UnicodeEncoding(bool bigEndian, bool byteOrderMark, bool throwOnInvalidBytes) : base(bigEndian ? 1201 : 1200)
        {
            _bigEndian = bigEndian;
            _byteOrderMark = byteOrderMark;
            if (throwOnInvalidBytes) SetFallbacks(EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            else SetFallbacks(EncoderReplacementFallback.Unicode, DecoderReplacementFallback.Unicode);
        }

        public override byte[] GetPreamble() =>
            !_byteOrderMark ? new byte[0] : _bigEndian ? new byte[] { 0xFE, 0xFF } : new byte[] { 0xFF, 0xFE };

        public override int GetMaxByteCount(int charCount) => MaxBytes(charCount, 2);

        public override int GetMaxCharCount(int byteCount)
        {
            if (byteCount < 0) throw new ArgumentOutOfRangeException(nameof(byteCount), "Non-negative number required.");
            return MaxChars((long)(byteCount >> 1) + (byteCount & 1) + 1);
        }

        public override int GetByteCount(char[] chars, int index, int count)
        {
            CheckRange(chars, nameof(chars), index, count, nameof(index), nameof(count));
            return Encode(chars, index, count, null, 0, false);
        }

        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            CheckRange(chars, nameof(chars), charIndex, charCount, nameof(charIndex), nameof(charCount));
            CheckOutput(bytes, nameof(bytes), byteIndex, nameof(byteIndex), Encode(chars, charIndex, charCount, null, 0, false));
            return Encode(chars, charIndex, charCount, bytes, byteIndex, false);
        }

        public override int GetCharCount(byte[] bytes, int index, int count)
        {
            CheckRange(bytes, nameof(bytes), index, count, nameof(index), nameof(count));
            return Decode(bytes, index, count, null, 0, index, DecoderFallback);
        }

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
        {
            CheckRange(bytes, nameof(bytes), byteIndex, byteCount, nameof(byteIndex), nameof(byteCount));
            CheckOutput(chars, nameof(chars), charIndex, nameof(charIndex), Decode(bytes, byteIndex, byteCount, null, 0, byteIndex, DecoderFallback));
            return Decode(bytes, byteIndex, byteCount, chars, charIndex, byteIndex, DecoderFallback);
        }

        public override bool Equals(object? value) => value is UnicodeEncoding other && other.CodePage == CodePage && other._bigEndian == _bigEndian
            && other._byteOrderMark == _byteOrderMark && EncoderFallback.Equals(other.EncoderFallback) && DecoderFallback.Equals(other.DecoderFallback);

        public override int GetHashCode() => CodePage + EncoderFallback.GetHashCode() + DecoderFallback.GetHashCode() + (_byteOrderMark ? 4 : 0) + (_bigEndian ? 8 : 0);

        int Encode(char[] chars, int index, int count, byte[]? bytes, int byteIndex, bool fallingBack)
        {
            int n = 0, end = index + count;
            for (int i = index; i < end; i++)
            {
                int c = chars[i];
                bool pair = false;
                if (c >= 0xD800 && c <= 0xDFFF)
                {
                    if (c <= 0xDBFF && i + 1 < end && chars[i + 1] >= 0xDC00 && chars[i + 1] <= 0xDFFF) pair = true;
                    else
                    {
                        if (fallingBack) throw NativeCore.Fallbacks.Recursive(chars, i);
                        var replacement = NativeCore.Fallbacks.Encoded(EncoderFallback, chars, i, false, i - index);
                        n += Encode(replacement, 0, replacement.Length, bytes, byteIndex + n, true);
                        continue;
                    }
                }
                if (bytes != null) Put(bytes, byteIndex + n, c);
                n += 2;
                if (pair)
                {
                    i++;
                    if (bytes != null) Put(bytes, byteIndex + n, chars[i]);
                    n += 2;
                }
            }
            return n;
        }

        void Put(byte[] bytes, int at, int unit)
        {
            bytes[at] = (byte)(_bigEndian ? unit >> 8 : unit & 0xFF);
            bytes[at + 1] = (byte)(_bigEndian ? unit & 0xFF : unit >> 8);
        }

        int Unit(byte[] bytes, int at) => _bigEndian ? (bytes[at] << 8) | bytes[at + 1] : bytes[at] | (bytes[at + 1] << 8);

        /// <summary>
        /// The chars of the bytes; the fallback is given an odd last byte and each lone surrogate's two, at .NET's index from
        /// origin: a lone high surrogate's is where .NET has read to when it finds it alone, past the unit after it.
        /// </summary>
        internal override int Decode(byte[] bytes, int index, int count, char[]? chars, int charIndex, int origin, DecoderFallback fallback)
        {
            int n = 0, end = index + count, i = index;
            while (i < end)
            {
                if (i + 1 >= end)
                {
                    n += Insert(NativeCore.Fallbacks.Decoded(fallback, bytes, i, 1, i - origin), chars, charIndex + n);
                    i++;
                    continue;
                }
                int unit = Unit(bytes, i), size = 2;
                if (unit >= 0xD800 && unit <= 0xDFFF)
                {
                    if (unit <= 0xDBFF && i + 3 < end && Unit(bytes, i + 2) >= 0xDC00 && Unit(bytes, i + 2) <= 0xDFFF)
                    {
                        if (chars != null) chars[charIndex + n] = (char)unit;
                        n++;
                        unit = Unit(bytes, i + 2);
                        size = 4;
                    }
                    else
                    {
                        int at = unit > 0xDBFF ? i : i + 3 < end ? i + 2 : i + 2 < end ? i + 1 : i;
                        n += Insert(NativeCore.Fallbacks.Decoded(fallback, bytes, i, 2, at - origin), chars, charIndex + n);
                        i += 2;
                        continue;
                    }
                }
                if (chars != null) chars[charIndex + n] = (char)unit;
                n++;
                i += size;
            }
            return n;
        }

        /// <summary>An odd last byte, and a high surrogate the bytes end in, wait for the next call.</summary>
        internal override int Incomplete(byte[] bytes, int index, int count)
        {
            int keep = count & 1;
            int unitEnd = index + count - keep;
            if (unitEnd - index >= 2)
            {
                int unit = Unit(bytes, unitEnd - 2);
                if (unit >= 0xD800 && unit <= 0xDBFF) keep += 2;
            }
            return keep;
        }
    }

    /// <summary>
    /// UTF-32, four bytes for each code point in the order chosen; a lone surrogate, four bytes that are not a scalar value,
    /// and the one to three bytes that end the bytes, go to the fallbacks.
    /// </summary>
    public sealed class UTF32Encoding : Encoding
    {
        readonly bool _bigEndian, _byteOrderMark;

        public UTF32Encoding() : this(false, true) { }

        public UTF32Encoding(bool bigEndian, bool byteOrderMark) : this(bigEndian, byteOrderMark, false) { }

        public UTF32Encoding(bool bigEndian, bool byteOrderMark, bool throwOnInvalidCharacters) : base(bigEndian ? 12001 : 12000)
        {
            _bigEndian = bigEndian;
            _byteOrderMark = byteOrderMark;
            if (throwOnInvalidCharacters) SetFallbacks(EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
            else SetFallbacks(EncoderReplacementFallback.Unicode, DecoderReplacementFallback.Unicode);
        }

        public override byte[] GetPreamble() =>
            !_byteOrderMark ? new byte[0] : _bigEndian ? new byte[] { 0, 0, 0xFE, 0xFF } : new byte[] { 0xFF, 0xFE, 0, 0 };

        public override int GetMaxByteCount(int charCount) => MaxBytes(charCount, 4);

        /// <summary>.NET's: half the bytes and two, times half the decoder fallback's longest replacement where that is more than two.</summary>
        public override int GetMaxCharCount(int byteCount)
        {
            if (byteCount < 0) throw new ArgumentOutOfRangeException(nameof(byteCount), "Non-negative number required.");
            long count = (long)byteCount / 2 + 2;
            if (DecoderFallback.MaxCharCount > 2)
            {
                count *= DecoderFallback.MaxCharCount;
                count /= 2;
            }
            if (count > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(byteCount), "Too many bytes. The resulting number of chars is larger than what can be returned as an int.");
            return (int)count;
        }

        public override int GetByteCount(char[] chars, int index, int count)
        {
            CheckRange(chars, nameof(chars), index, count, nameof(index), nameof(count));
            return Encode(chars, index, count, null, 0, false);
        }

        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            CheckRange(chars, nameof(chars), charIndex, charCount, nameof(charIndex), nameof(charCount));
            CheckOutput(bytes, nameof(bytes), byteIndex, nameof(byteIndex), Encode(chars, charIndex, charCount, null, 0, false));
            return Encode(chars, charIndex, charCount, bytes, byteIndex, false);
        }

        public override int GetCharCount(byte[] bytes, int index, int count)
        {
            CheckRange(bytes, nameof(bytes), index, count, nameof(index), nameof(count));
            return Decode(bytes, index, count, null, 0, index, DecoderFallback);
        }

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
        {
            CheckRange(bytes, nameof(bytes), byteIndex, byteCount, nameof(byteIndex), nameof(byteCount));
            CheckOutput(chars, nameof(chars), charIndex, nameof(charIndex), Decode(bytes, byteIndex, byteCount, null, 0, byteIndex, DecoderFallback));
            return Decode(bytes, byteIndex, byteCount, chars, charIndex, byteIndex, DecoderFallback);
        }

        public override bool Equals(object? value) => value is UTF32Encoding other && other._bigEndian == _bigEndian && other._byteOrderMark == _byteOrderMark
            && EncoderFallback.Equals(other.EncoderFallback) && DecoderFallback.Equals(other.DecoderFallback);

        public override int GetHashCode() => EncoderFallback.GetHashCode() + DecoderFallback.GetHashCode() + CodePage + (_byteOrderMark ? 4 : 0) + (_bigEndian ? 8 : 0);

        int Encode(char[] chars, int index, int count, byte[]? bytes, int byteIndex, bool fallingBack)
        {
            int n = 0, end = index + count;
            for (int i = index; i < end; i++)
            {
                int c = chars[i];
                if (c >= 0xD800 && c <= 0xDFFF)
                {
                    if (c <= 0xDBFF && i + 1 < end && chars[i + 1] >= 0xDC00 && chars[i + 1] <= 0xDFFF)
                    {
                        c = 0x10000 + ((c - 0xD800) << 10) + (chars[i + 1] - 0xDC00);
                        i++;
                    }
                    else
                    {
                        if (fallingBack) throw NativeCore.Fallbacks.Recursive(chars, i);
                        var replacement = NativeCore.Fallbacks.Encoded(EncoderFallback, chars, i, false, i - index);
                        n += Encode(replacement, 0, replacement.Length, bytes, byteIndex + n, true);
                        continue;
                    }
                }
                if (bytes != null)
                    for (int k = 0; k < 4; k++) bytes[byteIndex + n + (_bigEndian ? 3 - k : k)] = (byte)(c >> (8 * k));
                n += 4;
            }
            return n;
        }

        internal override int Decode(byte[] bytes, int index, int count, char[]? chars, int charIndex, int origin, DecoderFallback fallback)
        {
            int n = 0, end = index + count, i = index;
            for (; i + 3 < end; i += 4)
            {
                long value = 0;
                for (int k = 0; k < 4; k++) value |= (long)bytes[i + (_bigEndian ? 3 - k : k)] << (8 * k);
                if (value > 0x10FFFF || value >= 0xD800 && value <= 0xDFFF)
                    n += Insert(NativeCore.Fallbacks.Decoded(fallback, bytes, i, 4, i - origin), chars, charIndex + n);
                else if (value >= 0x10000)
                {
                    if (chars != null)
                    {
                        chars[charIndex + n] = (char)(0xD800 + ((value - 0x10000) >> 10));
                        chars[charIndex + n + 1] = (char)(0xDC00 + ((value - 0x10000) & 0x3FF));
                    }
                    n += 2;
                }
                else
                {
                    if (chars != null) chars[charIndex + n] = (char)value;
                    n++;
                }
            }
            if (i < end) n += Insert(NativeCore.Fallbacks.Decoded(fallback, bytes, i, end - i, i - origin), chars, charIndex + n);
            return n;
        }

        internal override int Incomplete(byte[] bytes, int index, int count) => count & 3;
    }

    /// <summary>An encoding .NET lists (GetEncodings): its code page, name and English name.</summary>
    public sealed class EncodingInfo
    {
        readonly EncodingProvider? _provider;

        public EncodingInfo(EncodingProvider provider, int codePage, string name, string displayName) : this(codePage, name, displayName)
        {
            if (provider == null) throw new ArgumentNullException(nameof(provider));
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (displayName == null) throw new ArgumentNullException(nameof(displayName));
            _provider = provider;
        }

        internal EncodingInfo(int codePage, string name, string displayName)
        {
            CodePage = codePage;
            Name = name;
            DisplayName = displayName;
        }

        public int CodePage { get; }

        public string Name { get; }

        public string DisplayName { get; }

        public Encoding GetEncoding() => _provider?.GetEncoding(CodePage) ?? Encoding.GetEncoding(CodePage);

        public override bool Equals(object? value) => value is EncodingInfo that && CodePage == that.CodePage;

        public override int GetHashCode() => CodePage;
    }

    /// <summary>What a decoding fallback that throws throws, with the bytes it could not decode and their index.</summary>
    public sealed class DecoderFallbackException : ArgumentException
    {
        readonly byte[]? _bytesUnknown;
        readonly int _index;

        public DecoderFallbackException() : base("Value does not fall within the expected range.") { }
        public DecoderFallbackException(string? message) : base(message) { }
        public DecoderFallbackException(string? message, Exception? innerException) : base(message, innerException) { }

        public DecoderFallbackException(string? message, byte[]? bytesUnknown, int index) : base(message)
        {
            _bytesUnknown = bytesUnknown;
            _index = index;
        }

        public byte[]? BytesUnknown => _bytesUnknown;

        public int Index => _index;
    }

    /// <summary>What an encoding fallback that throws throws, with the char or surrogate pair it could not encode and its index.</summary>
    public sealed class EncoderFallbackException : ArgumentException
    {
        readonly char _charUnknown, _charUnknownHigh, _charUnknownLow;
        readonly int _index;

        public EncoderFallbackException() : base("Value does not fall within the expected range.") { }
        public EncoderFallbackException(string? message) : base(message) { }
        public EncoderFallbackException(string? message, Exception? innerException) : base(message, innerException) { }

        internal EncoderFallbackException(string? message, char charUnknown, int index) : base(message)
        {
            _charUnknown = charUnknown;
            _index = index;
        }

        internal EncoderFallbackException(string? message, char charUnknownHigh, char charUnknownLow, int index) : base(message)
        {
            _charUnknownHigh = charUnknownHigh;
            _charUnknownLow = charUnknownLow;
            _index = index;
        }

        public char CharUnknown => _charUnknown;

        public char CharUnknownHigh => _charUnknownHigh;

        public char CharUnknownLow => _charUnknownLow;

        public int Index => _index;

        public bool IsUnknownSurrogate() => _charUnknownHigh != '\0';
    }
}

namespace NativeCore
{
    using System;
    using System.Text;

    /// <summary>A code page's names and flags in .NET's table.</summary>
    sealed class CodePageDatum
    {
        internal readonly string WebName, BodyName, HeaderName, EncodingName;
        internal readonly int WindowsCodePage;
        internal readonly bool IsBrowserDisplay, IsBrowserSave, IsMailNewsDisplay, IsMailNewsSave;

        internal CodePageDatum(string webName, string bodyName, string headerName, string encodingName, int windowsCodePage,
            bool browserDisplay, bool browserSave, bool mailNewsDisplay, bool mailNewsSave)
        {
            WebName = webName;
            BodyName = bodyName;
            HeaderName = headerName;
            EncodingName = encodingName;
            WindowsCodePage = windowsCodePage;
            IsBrowserDisplay = browserDisplay;
            IsBrowserSave = browserSave;
            IsMailNewsDisplay = mailNewsDisplay;
            IsMailNewsSave = mailNewsSave;
        }
    }

    /// <summary>.NET's table of the encodings it knows by itself: their names, the names that find them, and their list.</summary>
    static class EncodingTable
    {
        static UTF32Encoding? s_utf32BigEndian;

        /// <summary>UTF-32, big-endian, with a byte order mark: code page 12001's encoding, made once.</summary>
        internal static Encoding UTF32BigEndian
        {
            get
            {
                if (s_utf32BigEndian == null) { long outside = Lasting.Begin(); s_utf32BigEndian = new UTF32Encoding(true, true); Lasting.End(outside); }
                return s_utf32BigEndian;
            }
        }

        /// <summary>A code page's names and flags as .NET measures them; Windows-1252's for the code pages provider's encoding (codePages).</summary>
        internal static CodePageDatum? Datum(int codePage, bool codePages)
        {
            switch (codePage)
            {
                case 1200: return new CodePageDatum("utf-16", "utf-16", "utf-16", "Unicode", 1200, false, true, false, false);
                case 1201: return new CodePageDatum("utf-16BE", "utf-16BE", "utf-16BE", "Unicode (Big-Endian)", 1200, false, false, false, false);
                case 12000: return new CodePageDatum("utf-32", "utf-32", "utf-32", "Unicode (UTF-32)", 1200, false, false, false, false);
                case 12001: return new CodePageDatum("utf-32BE", "utf-32BE", "utf-32BE", "Unicode (UTF-32 Big-Endian)", 1200, false, false, false, false);
                case 20127: return new CodePageDatum("us-ascii", "us-ascii", "us-ascii", "US-ASCII", 1252, false, false, true, true);
                case 28591: return new CodePageDatum("iso-8859-1", "iso-8859-1", "iso-8859-1", "Western European (ISO)", 1252, true, true, true, true);
                case 65001: return new CodePageDatum("utf-8", "utf-8", "utf-8", "Unicode (UTF-8)", 1200, true, true, true, true);
                case 65000: return new CodePageDatum("utf-7", "utf-7", "utf-7", "Unicode (UTF-7)", 1200, false, false, true, true);
                case 1252:
                    return codePages ? new CodePageDatum("windows-1252", "iso-8859-1", "windows-1252", "Western European (Windows)", 1252, true, true, true, true) : null;
            }
            return null;
        }

        /// <summary>The code page of one of .NET's names of its encodings, ignoring case; else .NET's ArgumentException.</summary>
        internal static int CodePageOf(string name)
        {
            if (Encoding.Named(name, "utf-8", "unicode-1-1-utf-8", "unicode-2-0-utf-8", "x-unicode-1-1-utf-8", "x-unicode-2-0-utf-8")) return 65001;
            if (Encoding.Named(name, "utf-16", "utf-16le", "unicode", "ucs-2", "iso-10646-ucs-2")) return 1200;
            if (Encoding.Named(name, "utf-16be", "unicodefffe")) return 1201;
            if (Encoding.Named(name, "utf-32", "utf-32le")) return 12000;
            if (Encoding.Named(name, "utf-32be")) return 12001;
            if (Encoding.Named(name, "us-ascii", "ascii", "us", "ansi_x3.4-1968", "ansi_x3.4-1986", "cp367", "csascii", "ibm367", "iso-ir-6", "iso646-us",
                "iso_646.irv:1991")) return 20127;
            if (Encoding.Named(name, "iso-8859-1", "latin1", "l1", "iso_8859-1", "cp819", "csisolatin1", "ibm819", "iso-ir-100", "iso8859-1", "iso_8859-1:1987"))
                return 28591;
            if (Encoding.Named(name, "utf-7", "csunicode11utf7", "unicode-1-1-utf-7", "unicode-2-0-utf-7", "x-unicode-1-1-utf-7", "x-unicode-2-0-utf-7"))
                return 65000;
            throw new ArgumentException("'" + name + "' is not a supported encoding name. For information on defining a custom encoding, see the documentation for the Encoding.RegisterProvider method.", nameof(name));
        }

        /// <summary>The encodings .NET lists by itself, in its order.</summary>
        internal static EncodingInfo[] Infos() => new[]
        {
            new EncodingInfo(1200, "utf-16", "Unicode"),
            new EncodingInfo(1201, "utf-16BE", "Unicode (Big-Endian)"),
            new EncodingInfo(12000, "utf-32", "Unicode (UTF-32)"),
            new EncodingInfo(12001, "utf-32BE", "Unicode (UTF-32 Big-Endian)"),
            new EncodingInfo(20127, "us-ascii", "US-ASCII"),
            new EncodingInfo(28591, "iso-8859-1", "Western European (ISO)"),
            new EncodingInfo(65001, "utf-8", "Unicode (UTF-8)"),
        };
    }
}
