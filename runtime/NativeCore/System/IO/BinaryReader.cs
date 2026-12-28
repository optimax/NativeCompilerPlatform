// System.IO.BinaryReader in the native core: .NET 10's, its numbers and bytes first as System.Reflection.Metadata's PEBinaryReader
// reads a PE image's headers (TO-DO "M6: Binder: SRM's Core Members"), then its text, its 7-bit encoded integers and the rest (TO-DO
// "Native C#: BinaryReader's Rest, BinaryWriter, BufferedStream and RandomAccess"), measured on the CLR: the stream's members it calls
// (ReadByte, ReadExactly of a span, Read of a span, Position, Seek), its decoder kept across reads, an end met before a value is whole
// .NET's EndOfStreamException, and its checks and messages in .NET's order.
#nullable enable

namespace System.IO
{
    using System.Text;
    public class BinaryReader : IDisposable
    {
        // The bytes ReadString and the char reads take from the stream at a time, as .NET's.
        const int MaxCharBytesSize = 128;

        readonly Stream _stream;
        readonly Decoder _decoder;
        readonly int _maxCharsSize;
        // UTF-16's reads take two bytes for a char; a reader of a MemoryStream itself reads its numbers without asking whether it was
        // disposed, as .NET's reads them from the stream's buffer (MemoryStream.InternalReadSpan).
        readonly bool _twoBytesPerChar;
        readonly bool _isMemoryStream;
        readonly bool _leaveOpen;
        readonly byte[] _buffer = new byte[16];
        byte[]? _charBytes;
        char[]? _charBuffer;
        char[]? _singleChar;
        bool _disposed;

        public BinaryReader(Stream input) : this(input, Encoding.UTF8, false) { }

        public BinaryReader(Stream input, Encoding encoding) : this(input, encoding, false) { }

        public BinaryReader(Stream input, Encoding encoding, bool leaveOpen)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (encoding == null) throw new ArgumentNullException(nameof(encoding));
            if (!input.CanRead) throw new ArgumentException("Stream was not readable.");
            _stream = input;
            _decoder = encoding.GetDecoder();
            _maxCharsSize = encoding.GetMaxCharCount(MaxCharBytesSize);
            _twoBytesPerChar = encoding is UnicodeEncoding;
            _isMemoryStream = input.GetType() == typeof(MemoryStream);
            _leaveOpen = leaveOpen;
        }

        /// <summary>The decoder it made, freed with it.</summary>
        ~BinaryReader() { Object.Free(_decoder); }

        public virtual Stream BaseStream => _stream;

        public virtual void Close() => Dispose(true);

        public void Dispose() => Dispose(true);

        /// <summary>The stream closed too, unless the reader was made to leave it open.</summary>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            if (disposing && !_leaveOpen) _stream.Close();
            _disposed = true;
        }

        void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(null, "Cannot access a closed file.");
        }

        static EndOfStreamException EndOfStream() => new EndOfStreamException("Unable to read beyond the end of the stream.");

        /// <summary>.NET's: -1 for a stream that cannot seek, else the next char read and the position put back.</summary>
        public virtual int PeekChar()
        {
            ThrowIfDisposed();
            if (!_stream.CanSeek) return -1;
            long position = _stream.Position;
            int c = Read();
            _stream.Position = position;
            return c;
        }

        /// <summary>The next char, or -1 at the end of the stream.</summary>
        public virtual int Read()
        {
            ThrowIfDisposed();
            return InternalReadOneChar();
        }

        public virtual bool ReadBoolean() => InternalReadByte() != 0;

        public virtual byte ReadByte() => InternalReadByte();

        public virtual sbyte ReadSByte() => unchecked((sbyte)InternalReadByte());

        /// <summary>The stream's next byte, by its ReadByte; EndOfStreamException at the end.</summary>
        byte InternalReadByte()
        {
            ThrowIfDisposed();
            int b = _stream.ReadByte();
            if (b == -1) throw EndOfStream();
            return (byte)b;
        }

        public virtual char ReadChar()
        {
            int value = Read();
            if (value == -1) throw EndOfStream();
            return (char)value;
        }

        public virtual short ReadInt16() => unchecked((short)Fill2());

        public virtual ushort ReadUInt16() => Fill2();

        public virtual int ReadInt32() => unchecked((int)Fill4());

        public virtual uint ReadUInt32() => Fill4();

        public virtual long ReadInt64() => unchecked((long)Fill8());

        public virtual ulong ReadUInt64() => Fill8();

        public virtual Half ReadHalf() => BitConverter.UInt16BitsToHalf(Fill2());

        public virtual float ReadSingle() => BitConverter.UInt32BitsToSingle(Fill4());

        public virtual double ReadDouble() => BitConverter.UInt64BitsToDouble(Fill8());

        /// <summary>
        /// Sixteen bytes, as decimal.GetBytes writes them: the low, middle and high words, then the flags; flags that are not a decimal's
        /// .NET's IOException around the constructor's ArgumentException.
        /// </summary>
        public virtual decimal ReadDecimal()
        {
            InternalRead(16);
            var bits = new int[] { unchecked((int)Word(0)), unchecked((int)Word(4)), unchecked((int)Word(8)), unchecked((int)Word(12)) };
            try
            {
                return new decimal(bits);
            }
            catch (ArgumentException e)
            {
                throw new IOException("Decimal constructor requires an array or span of four valid decimal bytes.", e);
            }
        }

        ushort Fill2()
        {
            InternalRead(2);
            return (ushort)(_buffer[0] | _buffer[1] << 8);
        }

        uint Fill4()
        {
            InternalRead(4);
            return Word(0);
        }

        ulong Fill8()
        {
            InternalRead(8);
            return (ulong)Word(4) << 32 | Word(0);
        }

        uint Word(int at) => (uint)(_buffer[at] | _buffer[at + 1] << 8 | _buffer[at + 2] << 16 | _buffer[at + 3] << 24);

        /// <summary>count bytes into the buffer by the stream's ReadExactly of a span; a MemoryStream's without the reader's check.</summary>
        void InternalRead(int count)
        {
            if (!_isMemoryStream) ThrowIfDisposed();
            _stream.ReadExactly(new Span<byte>(_buffer, 0, count));
        }

        /// <summary>
        /// .NET's: a length as a 7-bit encoded integer, then that many bytes decoded, 128 at a time by the stream's Read of a span, the
        /// decoder keeping what a piece ends in that does not end a char for the next; a negative length .NET's IOException.
        /// </summary>
        public virtual string ReadString()
        {
            ThrowIfDisposed();
            int stringLength = Read7BitEncodedInt();
            if (stringLength < 0) throw new IOException("BinaryReader encountered an invalid string length of " + stringLength + " characters.");
            if (stringLength == 0) return string.Empty;
            _charBytes ??= new byte[MaxCharBytesSize];
            _charBuffer ??= new char[_maxCharsSize];
            int done = 0;
            StringBuilder? builder = null;
            try
            {
                do
                {
                    int readLength = Math.Min(MaxCharBytesSize, stringLength - done);
                    int n = _stream.Read(new Span<byte>(_charBytes, 0, readLength));
                    if (n == 0) throw EndOfStream();
                    int charsRead = _decoder.GetChars(_charBytes, 0, n, _charBuffer, 0, false);
                    if (done == 0 && n == stringLength) return new string(_charBuffer, 0, charsRead);
                    builder ??= new StringBuilder(Math.Min(stringLength, 360));
                    builder.Append(_charBuffer, 0, charsRead);
                    done += n;
                } while (done < stringLength);
                return builder.ToString();
            }
            finally
            {
                if (builder != null) Object.Free(builder);
            }
        }

        public virtual int Read(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            ThrowIfDisposed();
            return InternalReadChars(new Span<char>(buffer, index, count));
        }

        public virtual int Read(Span<char> buffer)
        {
            ThrowIfDisposed();
            return InternalReadChars(buffer);
        }

        public virtual char[] ReadChars(int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            ThrowIfDisposed();
            if (count == 0) return new char[0];
            var chars = new char[count];
            int n = InternalReadChars(new Span<char>(chars));
            if (n == count) return chars;
            var shorter = new char[n];
            for (int i = 0; i < n; i++) shorter[i] = chars[i];
            return shorter;
        }

        /// <summary>
        /// .NET's InternalReadChars: as many bytes as chars are left (twice as many for UTF-16), one fewer (three for UTF-16) while the
        /// decoder holds bytes of a char, so that no byte past the chars is read; at most 128 at a time but from a MemoryStream itself;
        /// fewer chars only at the end of the stream.
        /// </summary>
        int InternalReadChars(Span<char> buffer)
        {
            int total = 0;
            var known = _decoder as NativeCore.EncodingDecoder;
            while (!buffer.IsEmpty)
            {
                int numBytes = buffer.Length;
                if (_twoBytesPerChar) numBytes <<= 1;
                if (numBytes > 1 && (known == null || known.HasState))
                {
                    numBytes--;
                    if (_twoBytesPerChar && numBytes > 2) numBytes -= 2;
                }
                _charBytes ??= new byte[MaxCharBytesSize];
                byte[] bytes = _charBytes;
                if (numBytes > MaxCharBytesSize)
                {
                    if (_isMemoryStream) bytes = new byte[numBytes];
                    else numBytes = MaxCharBytesSize;
                }
                numBytes = _stream.Read(new Span<byte>(bytes, 0, numBytes));
                if (numBytes == 0) break;
                int charsRead = _decoder.GetChars(new ReadOnlySpan<byte>(bytes, 0, numBytes), buffer, false);
                buffer = buffer.Slice(charsRead);
                total += charsRead;
            }
            return total;
        }

        /// <summary>
        /// .NET's InternalReadOneChar: a byte at a time (two for UTF-16) until the decoder gives a char; where it fails (a surrogate pair,
        /// which one char cannot hold, or an encoding that throws), a stream that can seek is put back where the read began.
        /// </summary>
        int InternalReadOneChar()
        {
            int charsRead = 0;
            long position = 0;
            if (_stream.CanSeek) position = _stream.Position;
            _charBytes ??= new byte[MaxCharBytesSize];
            _singleChar ??= new char[1];
            while (charsRead == 0)
            {
                int numBytes = _twoBytesPerChar ? 2 : 1;
                int r = _stream.ReadByte();
                _charBytes[0] = (byte)r;
                if (r == -1) numBytes = 0;
                if (numBytes == 2)
                {
                    r = _stream.ReadByte();
                    _charBytes[1] = (byte)r;
                    if (r == -1) numBytes = 1;
                }
                if (numBytes == 0) return -1;
                try
                {
                    charsRead = _decoder.GetChars(_charBytes, 0, numBytes, _singleChar, 0, false);
                }
                catch
                {
                    if (_stream.CanSeek) _stream.Seek(position - _stream.Position, SeekOrigin.Current);
                    throw;
                }
            }
            return _singleChar[0];
        }

        public virtual int Read(byte[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            ThrowIfDisposed();
            return _stream.Read(buffer, index, count);
        }

        public virtual int Read(Span<byte> buffer)
        {
            ThrowIfDisposed();
            return _stream.Read(buffer);
        }

        /// <summary>Up to count bytes, by the stream's ReadAtLeast: fewer only at the end of the stream, as .NET's.</summary>
        public virtual byte[] ReadBytes(int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            ThrowIfDisposed();
            if (count == 0) return new byte[0];
            var bytes = new byte[count];
            int done = _stream.ReadAtLeast(new Span<byte>(bytes), count, false);
            if (done == count) return bytes;
            var shorter = new byte[done];
            for (int i = 0; i < done; i++) shorter[i] = bytes[i];
            return shorter;
        }

        public virtual void ReadExactly(Span<byte> buffer)
        {
            ThrowIfDisposed();
            _stream.ReadExactly(buffer);
        }

        /// <summary>
        /// .NET 10's FillBuffer, which reads into no buffer a derived reader can see: none (a Read of none, then EndOfStreamException), one
        /// byte by ReadByte, or more skipped by Seek where the stream can seek, else read by ReadExactly.
        /// </summary>
        protected virtual void FillBuffer(int numBytes)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(numBytes, nameof(numBytes));
            ThrowIfDisposed();
            if (numBytes == 0)
            {
                _stream.Read(new byte[0], 0, 0);
                throw EndOfStream();
            }
            if (numBytes == 1)
            {
                if (_stream.ReadByte() == -1) throw EndOfStream();
                return;
            }
            if (_stream.CanSeek)
            {
                _stream.Seek(numBytes, SeekOrigin.Current);
                return;
            }
            _stream.ReadExactly(new Span<byte>(new byte[numBytes]));
        }

        /// <summary>.NET's: seven bits a byte by ReadByte, the high bit for more; a fifth byte beyond int's four bits FormatException.</summary>
        public int Read7BitEncodedInt()
        {
            uint result = 0;
            byte b;
            for (int shift = 0; shift < 4 * 7; shift += 7)
            {
                b = ReadByte();
                result |= (b & 0x7Fu) << shift;
                if (b <= 0x7Fu) return unchecked((int)result);
            }
            b = ReadByte();
            if (b > 0b_1111u) throw new FormatException("Too many bytes in what should have been a 7-bit encoded integer.");
            result |= (uint)b << (4 * 7);
            return unchecked((int)result);
        }

        /// <summary>.NET's: as Read7BitEncodedInt, a tenth byte beyond long's one bit FormatException.</summary>
        public long Read7BitEncodedInt64()
        {
            ulong result = 0;
            byte b;
            for (int shift = 0; shift < 9 * 7; shift += 7)
            {
                b = ReadByte();
                result |= (b & 0x7Ful) << shift;
                if (b <= 0x7Fu) return unchecked((long)result);
            }
            b = ReadByte();
            if (b > 0b_1u) throw new FormatException("Too many bytes in what should have been a 7-bit encoded integer.");
            result |= (ulong)b << (9 * 7);
            return unchecked((long)result);
        }
    }
}
