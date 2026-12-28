// System.IO.BinaryWriter in the native core (TO-DO "Native C#: BinaryReader's Rest, BinaryWriter, BufferedStream and RandomAccess"):
// .NET 10's, measured on the CLR. Numbers little-endian, a decimal as decimal.GetBytes, a string as its encoded length (a 7-bit encoded
// integer) and its encoded bytes, chars in the writer's encoding; each written by the stream's member .NET's calls (WriteByte, Write of
// a span, Write of an array), a derived writer's spans through its Write of an array as .NET's; the stream closed, or flushed when left
// open, by Dispose. The writer has no state of its own to close: once disposed, its writes go to the stream, which throws if closed.
#nullable enable

namespace System.IO
{
    using System.Text;
    using System.Threading.Tasks;
    public class BinaryWriter : IDisposable, IAsyncDisposable
    {
        // The most bytes .NET encodes into one rented array; beyond, an encoder writes them in pieces of this size.
        const int MaxArrayPoolRentalSize = 64 * 1024;

        static BinaryWriter? s_null;

        protected Stream OutStream;
        readonly Encoding _encoding;
        readonly bool _leaveOpen;
        // UTF-8 whose replacement is at most one char: a char is at most three bytes, so a short string is written with its length at once.
        readonly bool _useFastUtf8;
        readonly byte[] _buffer = new byte[16];

        /// <summary>
        /// .NET's BinaryWriter.Null, a writer to Stream.Null; a property here, made when first read and kept for the process, since a
        /// static field's initializer would run at every program's start (the core's README, "No static tables").
        /// </summary>
        public static BinaryWriter Null
        {
            get
            {
                if (s_null == null) { long outside = NativeCore.Lasting.Begin(); s_null = new BinaryWriter(); NativeCore.Lasting.End(outside); }
                return s_null;
            }
        }

        /// <summary>.NET's protected constructor: a writer to Stream.Null, in UTF-8, which a derived writer gives its OutStream.</summary>
        protected BinaryWriter()
        {
            OutStream = Stream.Null;
            _encoding = Encoding.UTF8;
            _useFastUtf8 = true;
        }

        public BinaryWriter(Stream output) : this(output, Encoding.UTF8, false) { }

        public BinaryWriter(Stream output, Encoding encoding) : this(output, encoding, false) { }

        public BinaryWriter(Stream output, Encoding encoding, bool leaveOpen)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            if (encoding == null) throw new ArgumentNullException(nameof(encoding));
            if (!output.CanWrite) throw new ArgumentException("Stream was not writable.");
            OutStream = output;
            _encoding = encoding;
            _leaveOpen = leaveOpen;
            _useFastUtf8 = encoding.CodePage == 65001 && encoding.EncoderFallback.MaxCharCount <= 1;
        }

        /// <summary>The stream, flushed first (by the writer's Flush), as .NET's.</summary>
        public virtual Stream BaseStream
        {
            get
            {
                Flush();
                return OutStream;
            }
        }

        public virtual void Close() => Dispose(true);

        public void Dispose() => Dispose(true);

        /// <summary>The stream flushed where the writer was made to leave it open, else closed.</summary>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing) return;
            if (_leaveOpen) OutStream.Flush();
            else OutStream.Close();
        }

        /// <summary>
        /// .NET's: a BinaryWriter itself flushes a stream left open by its FlushAsync, or closes it; a derived writer disposes as its
        /// Dispose does; what they throw is in the task.
        /// </summary>
        public virtual ValueTask DisposeAsync()
        {
            try
            {
                if (GetType() == typeof(BinaryWriter))
                {
                    if (_leaveOpen) return new ValueTask(OutStream.FlushAsync());
                    OutStream.Close();
                }
                else Dispose();
                return default;
            }
            catch (Exception e)
            {
                return ValueTask.FromException(e);
            }
        }

        public virtual void Flush() => OutStream.Flush();

        public virtual long Seek(int offset, SeekOrigin origin) => OutStream.Seek(offset, origin);

        public virtual void Write(bool value) => OutStream.WriteByte((byte)(value ? 1 : 0));

        public virtual void Write(byte value) => OutStream.WriteByte(value);

        public virtual void Write(sbyte value) => OutStream.WriteByte(unchecked((byte)value));

        public virtual void Write(byte[] buffer)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            OutStream.Write(buffer, 0, buffer.Length);
        }

        /// <summary>The range written as it is, the stream checking it.</summary>
        public virtual void Write(byte[] buffer, int index, int count) => OutStream.Write(buffer, index, count);

        /// <summary>To the stream's Write of a span; a derived writer's through its Write of an array, as .NET's.</summary>
        public virtual void Write(ReadOnlySpan<byte> buffer)
        {
            if (GetType() == typeof(BinaryWriter)) OutStream.Write(buffer);
            else
            {
                var array = buffer.ToArray();
                Write(array, 0, array.Length);
            }
        }

        /// <summary>A char in the writer's encoding; a surrogate alone .NET's ArgumentException, whatever the encoding.</summary>
        public virtual void Write(char ch)
        {
            if (char.IsSurrogate(ch)) throw new ArgumentException("Unicode surrogate characters must be written out as pairs together in the same call, not individually. Consider passing in a character array instead.");
            if (_useFastUtf8)
            {
                int c = ch, n;
                if (c < 0x80)
                {
                    _buffer[0] = (byte)c;
                    n = 1;
                }
                else if (c < 0x800)
                {
                    _buffer[0] = (byte)(0xC0 | (c >> 6));
                    _buffer[1] = (byte)(0x80 | (c & 0x3F));
                    n = 2;
                }
                else
                {
                    _buffer[0] = (byte)(0xE0 | (c >> 12));
                    _buffer[1] = (byte)(0x80 | ((c >> 6) & 0x3F));
                    _buffer[2] = (byte)(0x80 | (c & 0x3F));
                    n = 3;
                }
                OutStream.Write(new ReadOnlySpan<byte>(_buffer, 0, n));
                return;
            }
            int most = _encoding.GetMaxByteCount(1);
            var bytes = most > 8 ? new byte[most] : _buffer;
            var one = new char[] { ch };
            int count = _encoding.GetBytes(one, 0, 1, bytes, 0);
            OutStream.Write(new ReadOnlySpan<byte>(bytes, 0, count));
        }

        public virtual void Write(char[] chars)
        {
            if (chars == null) throw new ArgumentNullException(nameof(chars));
            WriteChars(chars, 0, chars.Length, false);
        }

        public virtual void Write(char[] chars, int index, int count)
        {
            if (chars == null) throw new ArgumentNullException(nameof(chars));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if (index > chars.Length - count) throw new ArgumentOutOfRangeException(nameof(index), "Index and count must refer to a location within the string.");
            WriteChars(chars, index, count, false);
        }

        /// <summary>Through the writer's own Write of an array, as .NET's has written chars of a span since it had them.</summary>
        public virtual void Write(ReadOnlySpan<char> chars)
        {
            var array = chars.ToArray();
            WriteChars(array, 0, array.Length, true);
        }

        /// <summary>
        /// .NET's WriteCharsCommonWithoutLengthPrefix: the chars encoded at once where they and their most bytes fit in 64 KB, else by an
        /// encoder in pieces of 64 KB; written to the stream, or through the writer's Write of an array (useThisWriteOverride).
        /// </summary>
        void WriteChars(char[] chars, int index, int count, bool useThisWriteOverride)
        {
            if (count <= MaxArrayPoolRentalSize)
            {
                int most = _encoding.GetMaxByteCount(count);
                if (most <= MaxArrayPoolRentalSize)
                {
                    var bytes = new byte[most];
                    int written = _encoding.GetBytes(chars, index, count, bytes, 0);
                    WriteToOutStream(bytes, written, useThisWriteOverride);
                    return;
                }
            }
            var piece = new byte[MaxArrayPoolRentalSize];
            var encoder = _encoding.GetEncoder();
            try
            {
                bool completed;
                do
                {
                    encoder.Convert(chars, index, count, piece, 0, piece.Length, true, out int charsUsed, out int bytesUsed, out completed);
                    if (bytesUsed != 0) WriteToOutStream(piece, bytesUsed, useThisWriteOverride);
                    index += charsUsed;
                    count -= charsUsed;
                } while (!completed);
            }
            finally
            {
                Object.Free(encoder);
            }
        }

        void WriteToOutStream(byte[] bytes, int count, bool useThisWriteOverride)
        {
            if (useThisWriteOverride) Write(bytes, 0, count);
            else OutStream.Write(bytes, 0, count);
        }

        /// <summary>
        /// A length-prefixed string: .NET's in UTF-8 writes a string of at most 42 chars with its length at once, of at most 21,845 its
        /// length (Write7BitEncodedInt) and then its bytes; any other its byte count and then its chars as Write of chars does.
        /// </summary>
        public virtual void Write(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (_useFastUtf8)
            {
                if (value.Length <= 127 / 3)
                {
                    var bytes = new byte[128];
                    int written = _encoding.GetBytes(value, 0, value.Length, bytes, 1);
                    bytes[0] = (byte)written;
                    OutStream.Write(new ReadOnlySpan<byte>(bytes, 0, written + 1));
                    return;
                }
                if (value.Length <= MaxArrayPoolRentalSize / 3)
                {
                    var bytes = new byte[value.Length * 3];
                    int written = _encoding.GetBytes(value, 0, value.Length, bytes, 0);
                    Write7BitEncodedInt(written);
                    OutStream.Write(bytes, 0, written);
                    return;
                }
            }
            Write7BitEncodedInt(_encoding.GetByteCount(value));
            var chars = value.ToCharArray();
            WriteChars(chars, 0, chars.Length, false);
        }

        public virtual void Write(short value) => Little(unchecked((ushort)value), 2);

        public virtual void Write(ushort value) => Little(value, 2);

        public virtual void Write(int value) => Little(unchecked((uint)value), 4);

        public virtual void Write(uint value) => Little(value, 4);

        public virtual void Write(long value) => Little(unchecked((ulong)value), 8);

        public virtual void Write(ulong value) => Little(value, 8);

        public virtual void Write(Half value) => Little(BitConverter.HalfToUInt16Bits(value), 2);

        public virtual void Write(float value) => Little(BitConverter.SingleToUInt32Bits(value), 4);

        public virtual void Write(double value) => Little(BitConverter.DoubleToUInt64Bits(value), 8);

        /// <summary>Sixteen bytes, as decimal.GetBytes: the low, middle and high words, then the flags, each little-endian.</summary>
        public virtual void Write(decimal value)
        {
            var bits = decimal.GetBits(value);
            for (int i = 0; i < 4; i++) Put(unchecked((uint)bits[i]), i * 4, 4);
            OutStream.Write(new ReadOnlySpan<byte>(_buffer, 0, 16));
        }

        void Little(ulong value, int size)
        {
            Put(value, 0, size);
            OutStream.Write(new ReadOnlySpan<byte>(_buffer, 0, size));
        }

        void Put(ulong value, int at, int size)
        {
            for (int i = 0; i < size; i++) _buffer[at + i] = (byte)(value >> (8 * i));
        }

        /// <summary>.NET's: seven bits a byte, the high bit for more, each byte by the writer's Write of a byte.</summary>
        public void Write7BitEncodedInt(int value)
        {
            uint rest = unchecked((uint)value);
            while (rest > 0x7Fu)
            {
                Write(unchecked((byte)(rest | ~0x7Fu)));
                rest >>= 7;
            }
            Write((byte)rest);
        }

        public void Write7BitEncodedInt64(long value)
        {
            ulong rest = unchecked((ulong)value);
            while (rest > 0x7Fu)
            {
                Write(unchecked((byte)((uint)rest | ~0x7Fu)));
                rest >>= 7;
            }
            Write((byte)rest);
        }
    }
}
