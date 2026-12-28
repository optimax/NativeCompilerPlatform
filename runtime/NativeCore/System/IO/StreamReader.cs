// .NET's TextReader, StreamReader and StreamWriter in the native core (TO-DO "M6: Binder: Streams", "Native C#: Files,
// Directories and Paths: the Common Rest"): text read from a stream through .NET's buffering, its encoding detected from a
// byte order mark as .NET does (UTF-8, UTF-16 in either order; not UTF-32, which the core does not decode), else the one
// given, else UTF-8; and text written to a stream in an encoding, with its preamble first.
#nullable enable

namespace System.IO
{
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    /// <summary>.NET's TextReader: chars read one by one, by blocks or to the end, each through the next.</summary>
    public abstract class TextReader : IDisposable
    {
        protected TextReader() { }

        public virtual int Peek() => -1;

        public virtual int Read() => -1;

        public virtual int Read(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer), "Buffer cannot be null.");
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Non-negative number required.");
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            int n = 0;
            for (; n < count; n++)
            {
                int c = Read();
                if (c == -1) break;
                buffer[index + n] = (char)c;
            }
            return n;
        }

        /// <summary>As many chars as asked for, unless the text ends first.</summary>
        public virtual int ReadBlock(char[] buffer, int index, int count)
        {
            int done = 0, n;
            while ((n = Read(buffer, index + done, count - done)) > 0 && (done += n) < count) { }
            return done;
        }

        /// <summary>The next line, ended by "\r\n", "\n" or "\r", or the text up to the end; null at the end (TO-DO "Native C#: What the Manuals Found").</summary>
        public virtual string? ReadLine()
        {
            var c = Read();
            if (c == -1) return null;
            var line = new StringBuilder();
            while (c != -1 && c != '\n' && c != '\r')
            {
                line.Append((char)c);
                c = Read();
            }
            if (c == '\r' && Peek() == '\n') Read();
            var result = line.ToString();
            Object.Free(line);
            return result;
        }

        public virtual string ReadToEnd()
        {
            var text = new StringBuilder();
            int c;
            while ((c = Read()) != -1) text.Append((char)c);
            var result = text.ToString();
            Object.Free(text);
            return result;
        }
        /// <summary>Chars read into a span through Read of an array, as .NET's: IOException where that reads more than asked.</summary>
        public virtual int Read(Span<char> buffer)
        {
            var array = new char[buffer.Length];
            int read = Read(array, 0, buffer.Length);
            if ((uint)read > (uint)buffer.Length) throw new IOException("The read operation returned an invalid length.");
            for (int i = 0; i < read; i++) buffer[i] = array[i];
            return read;
        }

        /// <summary>A block read into a span through ReadBlock of an array, as .NET's.</summary>
        public virtual int ReadBlock(Span<char> buffer)
        {
            var array = new char[buffer.Length];
            int read = ReadBlock(array, 0, buffer.Length);
            if ((uint)read > (uint)buffer.Length) throw new IOException("The read operation returned an invalid length.");
            for (int i = 0; i < read; i++) buffer[i] = array[i];
            return read;
        }

        // Reading asynchronously, as .NET's TextReader (TO-DO "Native C#: Task's Leftovers"): each read on the pool (Task.Run, as
        // .NET's Task.Factory.StartNew on the default scheduler), a canceled token's task canceled; an array's memory read by
        // the array's form, whose token is none. Readers that read at once (StringReader, StreamReader, the console's) override them.

        public virtual Task<string?> ReadLineAsync() => Task.Run(() => ReadLine());

        public virtual ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken) => new ValueTask<string?>(Task.Run(() => ReadLine(), cancellationToken));

        public virtual Task<string> ReadToEndAsync() => ReadToEndAsync(default);

        /// <summary>The text to the end, read on the pool by blocks of 4096 chars, each through Read of a span, as .NET's.</summary>
        public virtual Task<string> ReadToEndAsync(CancellationToken cancellationToken) => Task.Run(() =>
        {
            var text = new StringBuilder();
            var chars = new char[4096];
            int read;
            while ((read = Read(new Span<char>(chars))) != 0) text.Append(chars, 0, read);
            var result = text.ToString();
            Object.Free(text);
            return result;
        }, cancellationToken);

        public virtual Task<int> ReadAsync(char[] buffer, int index, int count)
        {
            CheckBlock(buffer, index, count);
            return Task.Run(() => Read(new Span<char>(buffer, index, count)));
        }

        public virtual ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default) =>
            new ValueTask<int>(System.Runtime.InteropServices.MemoryMarshal.TryGetArray<char>(buffer, out var array) ? ReadAsync(array.Array!, array.Offset, array.Count)
                : Task.Run(() => Read(buffer.Span), cancellationToken));

        public virtual Task<int> ReadBlockAsync(char[] buffer, int index, int count)
        {
            CheckBlock(buffer, index, count);
            return ReadBlockOnPool(new Memory<char>(buffer, index, count), default);
        }

        public virtual ValueTask<int> ReadBlockAsync(Memory<char> buffer, CancellationToken cancellationToken = default) =>
            new ValueTask<int>(System.Runtime.InteropServices.MemoryMarshal.TryGetArray<char>(buffer, out var array) ? ReadBlockAsync(array.Array!, array.Offset, array.Count)
                : ReadBlockOnPool(buffer, cancellationToken));

        /// <summary>.NET's ReadBlockAsyncInternal: reads into the rest of the memory until it is full or a read gives none, on the pool.</summary>
        Task<int> ReadBlockOnPool(Memory<char> buffer, CancellationToken cancellationToken) => Task.Run(() =>
        {
            int done = 0, read;
            do
            {
                read = Read(buffer.Span.Slice(done));
                done += read;
            }
            while (read > 0 && done < buffer.Length);
            return done;
        }, cancellationToken);

        /// <summary>.NET's checks of an asynchronous read's array: the array, the index and the count, then that they fit.</summary>
        private protected static void CheckBlock(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), index, "index ('" + index + "') must be a non-negative value.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "count ('" + count + "') must be a non-negative value.");
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
        }

        public void Dispose() => Dispose(true);

        public virtual void Close() => Dispose(true);

        protected virtual void Dispose(bool disposing) { }
    }

    /// <summary>
    /// .NET's StringReader (TO-DO "M6: Binder: XML Tree"): a string's chars read through, as XDocument.Parse reads its text.
    /// Its async members (TO-DO "Native C#: The Surface Report's Rest") read at once and give completed tasks, a canceled
    /// token's canceled ones, as .NET's, overriding TextReader's, which read on the pool.
    /// </summary>
    public class StringReader : TextReader
    {
        string? _s;
        int _pos;

        public StringReader(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            _s = s;
        }

        string Text => _s ?? throw new ObjectDisposedException(null, "Cannot read from a closed TextReader.");

        public override int Peek()
        {
            var s = Text;
            return _pos < s.Length ? s[_pos] : -1;
        }

        public override int Read()
        {
            var s = Text;
            return _pos < s.Length ? s[_pos++] : -1;
        }

        public override int Read(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            var s = Text;
            int n = s.Length - _pos < count ? s.Length - _pos : count;
            for (int i = 0; i < n; i++) buffer[index + i] = s[_pos + i];
            _pos += n;
            return n;
        }

        /// <summary>.NET's checks of an array's range, with ArgumentNullException's and ArgumentOutOfRangeException's own messages.</summary>
        static void CheckBuffer(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), index, "index ('" + index + "') must be a non-negative value.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "count ('" + count + "') must be a non-negative value.");
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
        }

        /// <summary>
        /// The chars to the span's end or the string's; a derived reader's through Read(char[], int, int), which it may have
        /// overridden, as .NET's TextReader reads a span.
        /// </summary>
        public override int Read(Span<char> buffer)
        {
            if (GetType() != typeof(StringReader))
            {
                var array = new char[buffer.Length];
                int read = Read(array, 0, array.Length);
                if ((uint)read > (uint)buffer.Length) throw new IOException("The read operation returned an invalid length.");
                for (int i = 0; i < read; i++) buffer[i] = array[i];
                return read;
            }
            var s = Text;
            int n = s.Length - _pos;
            if (n > 0)
            {
                if (n > buffer.Length) n = buffer.Length;
                for (int i = 0; i < n; i++) buffer[i] = s[_pos + i];
                _pos += n;
            }
            return n;
        }

        public override int ReadBlock(Span<char> buffer) => Read(buffer);

        public override Task<int> ReadAsync(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            return Task.FromResult(Read(buffer, index, count));
        }

        public override ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default) =>
            cancellationToken.IsCancellationRequested ? ValueTask.FromCanceled<int>(cancellationToken) : new ValueTask<int>(Read(buffer.Span));

        public override Task<int> ReadBlockAsync(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            return Task.FromResult(ReadBlock(buffer, index, count));
        }

        public override ValueTask<int> ReadBlockAsync(Memory<char> buffer, CancellationToken cancellationToken = default) =>
            cancellationToken.IsCancellationRequested ? ValueTask.FromCanceled<int>(cancellationToken) : new ValueTask<int>(ReadBlock(buffer.Span));

        public override Task<string?> ReadLineAsync() => Task.FromResult(ReadLine());

        public override ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken) =>
            cancellationToken.IsCancellationRequested ? ValueTask.FromCanceled<string?>(cancellationToken) : new ValueTask<string?>(ReadLine());

        public override Task<string> ReadToEndAsync() => Task.FromResult(ReadToEnd());

        public override Task<string> ReadToEndAsync(CancellationToken cancellationToken) =>
            cancellationToken.IsCancellationRequested ? Task.FromCanceled<string>(cancellationToken) : Task.FromResult(ReadToEnd());

        public override string ReadToEnd()
        {
            var s = Text;
            var rest = _pos == 0 ? s : s.Substring(_pos);
            _pos = s.Length;
            return rest;
        }

        protected override void Dispose(bool disposing) => _s = null;
    }

    /// <summary>
    /// .NET's StreamReader (TO-DO "M6: Binder: Streams", "Native C#: Files, Directories and Paths: the Common Rest"), its buffering
    /// ported: the stream read a buffer of bytes at a time (1024 unless a size is given, 128 at least); the given encoding's preamble
    /// skipped, else a byte order mark detected, in the first; each buffer decoded but for the bytes that begin a character it ends
    /// in, which go with the next, as .NET's decoders keep them. Its async members complete at once, on the caller's thread; a
    /// cancelled token cancels them where .NET's read the stream with it, the buffered chars dropped as .NET's drop them.
    /// </summary>
    public class StreamReader : TextReader
    {
        const int DefaultBufferSize = 1024, MinBufferSize = 128;
        static StreamReader? s_null;

        readonly Stream _stream;
        readonly bool _closable;
        readonly bool _isNull;
        Encoding _encoding;
        bool _detectEncoding, _checkPreamble, _isBlocked, _disposed;
        readonly byte[] _byteBuffer;
        int _byteLen, _bytePos;
        readonly byte[] _held = new byte[4];
        int _heldLength;
        string _chars = "";
        int _charPos, _charLen;

        public StreamReader(Stream stream) : this(stream, true) { }

        public StreamReader(Stream stream, bool detectEncodingFromByteOrderMarks) : this(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks, DefaultBufferSize, false) { }

        public StreamReader(Stream stream, Encoding? encoding) : this(stream, encoding, true, DefaultBufferSize, false) { }

        public StreamReader(Stream stream, Encoding? encoding, bool detectEncodingFromByteOrderMarks) : this(stream, encoding, detectEncodingFromByteOrderMarks, DefaultBufferSize, false) { }

        public StreamReader(Stream stream, Encoding? encoding, bool detectEncodingFromByteOrderMarks, int bufferSize) : this(stream, encoding, detectEncodingFromByteOrderMarks, bufferSize, false) { }

        public StreamReader(Stream stream, Encoding? encoding = null, bool detectEncodingFromByteOrderMarks = true, int bufferSize = -1, bool leaveOpen = false)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (!stream.CanRead) throw new ArgumentException("Stream was not readable.");
            if (bufferSize == -1) bufferSize = DefaultBufferSize;
            else if (bufferSize <= 0) throw NotPositive(bufferSize);
            _stream = stream;
            _encoding = encoding ?? Encoding.UTF8;
            if (bufferSize < MinBufferSize) bufferSize = MinBufferSize;
            _byteBuffer = new byte[bufferSize];
            _detectEncoding = detectEncodingFromByteOrderMarks;
            _checkPreamble = _encoding.GetPreamble().Length > 0;
            _closable = !leaveOpen;
        }

        /// <summary>A file's reader: the file opened to read, others allowed to read it too, and closed with the reader.</summary>
        public StreamReader(string path) : this(path, true) { }

        public StreamReader(string path, bool detectEncodingFromByteOrderMarks) : this(path, Encoding.UTF8, detectEncodingFromByteOrderMarks, DefaultBufferSize) { }

        public StreamReader(string path, Encoding? encoding) : this(path, encoding, true, DefaultBufferSize) { }

        public StreamReader(string path, Encoding? encoding, bool detectEncodingFromByteOrderMarks) : this(path, encoding, detectEncodingFromByteOrderMarks, DefaultBufferSize) { }

        public StreamReader(string path, Encoding? encoding, bool detectEncodingFromByteOrderMarks, int bufferSize)
            : this(OpenPath(path, bufferSize), encoding, detectEncodingFromByteOrderMarks, bufferSize, false) { }

        /// <summary>A file's reader of FileStreamOptions (TO-DO "Native C#: The Surface Report's Rest"): options that do not read refused, as .NET's.</summary>
        public StreamReader(string path, FileStreamOptions options) : this(path, Encoding.UTF8, true, options) { }

        public StreamReader(string path, Encoding? encoding, bool detectEncodingFromByteOrderMarks, FileStreamOptions options)
            : this(OpenPath(path, options), encoding, detectEncodingFromByteOrderMarks, DefaultBufferSize, false) { }

        static Stream OpenPath(string path, FileStreamOptions options)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(path));
            if (options == null) throw new ArgumentNullException(nameof(options));
            if ((options.Access & FileAccess.Read) == 0) throw new ArgumentException("Stream was not readable.", nameof(options));
            return new FileStream(path, options);
        }

        /// <summary>.NET's NullStreamReader: nothing to read, UTF-16 its encoding, never closed.</summary>
        StreamReader() : this(Stream.Null, Encoding.Unicode, false, MinBufferSize, true) { _isNull = true; }

        static Stream OpenPath(string path, int bufferSize)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(path));
            if (bufferSize <= 0) throw NotPositive(bufferSize);
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096);
        }

        static ArgumentOutOfRangeException NotPositive(int bufferSize) =>
            new ArgumentOutOfRangeException(nameof(bufferSize), bufferSize, "bufferSize ('" + bufferSize + "') must be a non-negative and non-zero value.");

        /// <summary>.NET's StreamReader.Null: a reader of nothing, made when first asked for.</summary>
        public static StreamReader Null
        {
            get
            {
                if (s_null == null) { long outside = NativeCore.Lasting.Begin(); s_null = new StreamReader(); NativeCore.Lasting.End(outside); }
                return s_null;
            }
        }

        /// <summary>The encoding read with: the one detected once the reader has read.</summary>
        public virtual Encoding CurrentEncoding => _isNull ? Encoding.Unicode : _encoding;

        public virtual Stream BaseStream => _stream;

        void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException("StreamReader", "Cannot read from a closed TextReader.");
        }

        /// <summary>Whether the stream is at its end and nothing is buffered: a buffer read to find out.</summary>
        public bool EndOfStream
        {
            get
            {
                ThrowIfDisposed();
                if (_charPos < _charLen) return false;
                return ReadBuffer(default) == 0;
            }
        }

        /// <summary>What is buffered dropped, and the decoder's bytes, so that reading goes on from the stream's position.</summary>
        public void DiscardBufferedData()
        {
            _byteLen = 0;
            _charLen = 0;
            _charPos = 0;
            _heldLength = 0;
            _isBlocked = false;
        }

        public override int Peek()
        {
            ThrowIfDisposed();
            if (_charPos == _charLen && ReadBuffer(default) == 0) return -1;
            return _chars[_charPos];
        }

        public override int Read()
        {
            ThrowIfDisposed();
            if (_charPos == _charLen && ReadBuffer(default) == 0) return -1;
            return _chars[_charPos++];
        }

        public override int Read(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            return ReadSpan(new Span<char>(buffer, index, count));
        }

        public override int Read(Span<char> buffer) => ReadSpan(buffer);

        public override int ReadBlock(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            ThrowIfDisposed();
            return base.ReadBlock(buffer, index, count);
        }

        public override int ReadBlock(Span<char> buffer)
        {
            int i, n = 0;
            do
            {
                i = ReadSpan(buffer.Slice(n));
                n += i;
            } while (i > 0 && n < buffer.Length);
            return n;
        }

        public override string? ReadLine() => ReadLineCore(default);

        public override string ReadToEnd() => ReadToEndCore(default);

        public override Task<string?> ReadLineAsync() => ReadLineAsync(default).AsTask();

        public override ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            try { return new ValueTask<string?>(ReadLineCore(cancellationToken)); }
            catch (Exception e) { return new ValueTask<string?>(Faulted<string?>(e, cancellationToken)); }
        }

        public override Task<string> ReadToEndAsync() => ReadToEndAsync(default);

        public override Task<string> ReadToEndAsync(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            try { return Task.FromResult(ReadToEndCore(cancellationToken)); }
            catch (Exception e) { return Faulted<string>(e, cancellationToken); }
        }

        public override Task<int> ReadAsync(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            ThrowIfDisposed();
            try { return Task.FromResult(ReadAsyncCore(new Span<char>(buffer, index, count), default)); }
            catch (Exception e) { return Faulted<int>(e, default); }
        }

        public override ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (cancellationToken.IsCancellationRequested) return new ValueTask<int>(Task.FromCanceled<int>(cancellationToken));
            try { return new ValueTask<int>(ReadAsyncCore(buffer.Span, cancellationToken)); }
            catch (Exception e) { return new ValueTask<int>(Faulted<int>(e, cancellationToken)); }
        }

        public override Task<int> ReadBlockAsync(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            ThrowIfDisposed();
            try { return Task.FromResult(ReadBlockAsyncCore(new Span<char>(buffer, index, count), default)); }
            catch (Exception e) { return Faulted<int>(e, default); }
        }

        public override ValueTask<int> ReadBlockAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (cancellationToken.IsCancellationRequested) return new ValueTask<int>(Task.FromCanceled<int>(cancellationToken));
            try { return new ValueTask<int>(ReadBlockAsyncCore(buffer.Span, cancellationToken)); }
            catch (Exception e) { return new ValueTask<int>(Faulted<int>(e, cancellationToken)); }
        }

        /// <summary>The task of an async member that threw: cancelled where its token was, else faulted, as an async method's.</summary>
        static Task<T> Faulted<T>(Exception e, CancellationToken cancellationToken) =>
            e is OperationCanceledException && cancellationToken.IsCancellationRequested ? Task.FromCanceled<T>(cancellationToken) : Task.FromException<T>(e);

        static void CheckBuffer(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), index, "index ('" + index + "') must be a non-negative value.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "count ('" + count + "') must be a non-negative value.");
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
        }

        /// <summary>.NET's ReadSpan: buffered chars, then buffers read, until the span is full or a buffer comes short of the stream.</summary>
        int ReadSpan(Span<char> buffer)
        {
            ThrowIfDisposed();
            int charsRead = 0, count = buffer.Length;
            while (count > 0)
            {
                int n = _charLen - _charPos;
                if (n == 0) n = ReadBuffer(default);
                if (n == 0) break;
                if (n > count) n = count;
                for (int i = 0; i < n; i++) buffer[charsRead + i] = _chars[_charPos + i];
                _charPos += n;
                charsRead += n;
                count -= n;
                if (_isBlocked) break;
            }
            return charsRead;
        }

        /// <summary>.NET's ReadAsyncInternal: as ReadSpan, but a buffer read first where none is buffered, even for an empty span.</summary>
        int ReadAsyncCore(Span<char> buffer, CancellationToken cancellationToken)
        {
            if (_charPos == _charLen && ReadBuffer(cancellationToken) == 0) return 0;
            int charsRead = 0, count = buffer.Length;
            while (count > 0)
            {
                int n = _charLen - _charPos;
                if (n == 0) n = ReadBuffer(cancellationToken);
                if (n == 0) break;
                if (n > count) n = count;
                for (int i = 0; i < n; i++) buffer[charsRead + i] = _chars[_charPos + i];
                _charPos += n;
                charsRead += n;
                count -= n;
                if (_isBlocked) break;
            }
            return charsRead;
        }

        int ReadBlockAsyncCore(Span<char> buffer, CancellationToken cancellationToken)
        {
            int i, n = 0;
            do
            {
                i = ReadAsyncCore(buffer.Slice(n), cancellationToken);
                n += i;
            } while (i > 0 && n < buffer.Length);
            return n;
        }

        /// <summary>.NET's ReadLine: up to "\r\n", "\n" or "\r", a buffer read past a "\r" ending one to find a "\n".</summary>
        string? ReadLineCore(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            if (_charPos == _charLen && ReadBuffer(cancellationToken) == 0) return null;
            StringBuilder? line = null;
            do
            {
                int i = _charPos;
                while (i < _charLen && _chars[i] != '\r' && _chars[i] != '\n') i++;
                if (i < _charLen)
                {
                    var result = line == null ? _chars.Substring(_charPos, i - _charPos) : line.Append(_chars, _charPos, i - _charPos).ToString();
                    if (line != null) Object.Free(line);
                    char ch = _chars[i];
                    _charPos = i + 1;
                    if (ch == '\r' && (_charPos < _charLen || ReadBuffer(cancellationToken) > 0) && _chars[_charPos] == '\n') _charPos++;
                    return result;
                }
                (line ??= new StringBuilder()).Append(_chars, _charPos, _charLen - _charPos);
            } while (ReadBuffer(cancellationToken) > 0);
            var rest = line.ToString();
            Object.Free(line);
            return rest;
        }

        string ReadToEndCore(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            var text = new StringBuilder();
            do
            {
                text.Append(_chars, _charPos, _charLen - _charPos);
                _charPos = _charLen;
                ReadBuffer(cancellationToken);
            } while (_charLen > 0);
            var result = text.ToString();
            Object.Free(text);
            return result;
        }

        /// <summary>
        /// .NET's ReadBuffer: the buffered chars dropped, then the stream read (a cancelled token cancelling before each read) until a
        /// buffer gives chars or the stream ends, the decoder's bytes then decoded whatever they are.
        /// </summary>
        int ReadBuffer(CancellationToken cancellationToken)
        {
            _charLen = 0;
            _charPos = 0;
            if (!_checkPreamble) _byteLen = 0;
            bool eofReached = false;
            do
            {
                if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
                if (_checkPreamble)
                {
                    int len = _stream.Read(_byteBuffer, _bytePos, _byteBuffer.Length - _bytePos);
                    if (len == 0) { eofReached = true; break; }
                    _byteLen += len;
                }
                else
                {
                    _byteLen = _stream.Read(_byteBuffer, 0, _byteBuffer.Length);
                    if (_byteLen == 0) { eofReached = true; break; }
                }
                _isBlocked = _byteLen < _byteBuffer.Length;
                if (IsPreamble()) continue;
                if (_detectEncoding && _byteLen >= 2) DetectEncoding();
                Decode(_byteLen, false);
            } while (_charLen == 0);
            if (eofReached)
            {
                Decode(_byteLen, true);
                _bytePos = 0;
                _byteLen = 0;
            }
            return _charLen;
        }

        /// <summary>.NET's IsPreamble: the given encoding's preamble matched so far, and dropped once whole.</summary>
        bool IsPreamble()
        {
            if (!_checkPreamble) return false;
            var preamble = _encoding.GetPreamble();
            int len = _byteLen < preamble.Length ? _byteLen : preamble.Length;
            for (int i = _bytePos; i < len; i++)
                if (_byteBuffer[i] != preamble[i])
                {
                    _bytePos = 0;
                    _checkPreamble = false;
                    return false;
                }
            _bytePos = len;
            if (_bytePos == preamble.Length)
            {
                CompressBuffer(preamble.Length);
                _bytePos = 0;
                _checkPreamble = false;
                _detectEncoding = false;
            }
            return _checkPreamble;
        }

        /// <summary>.NET's DetectEncoding of a byte order mark: UTF-16 big- or little-endian, or UTF-8 (UTF-32's the core does not decode).</summary>
        void DetectEncoding()
        {
            _detectEncoding = false;
            bool changed = true;
            if (_byteBuffer[0] == 0xFE && _byteBuffer[1] == 0xFF) { _encoding = Encoding.BigEndianUnicode; CompressBuffer(2); }
            else if (_byteBuffer[0] == 0xFF && _byteBuffer[1] == 0xFE) { _encoding = Encoding.Unicode; CompressBuffer(2); }
            else if (_byteLen >= 3 && _byteBuffer[0] == 0xEF && _byteBuffer[1] == 0xBB && _byteBuffer[2] == 0xBF) { _encoding = Encoding.UTF8; CompressBuffer(3); }
            else
            {
                changed = false;
                if (_byteLen == 2) _detectEncoding = true;
            }
            if (changed) _heldLength = 0;
        }

        void CompressBuffer(int n)
        {
            for (int i = n; i < _byteLen; i++) _byteBuffer[i - n] = _byteBuffer[i];
            _byteLen -= n;
        }

        /// <summary>The decoder's bytes and the buffer's decoded, but for those that begin a character they end in, unless flushing.</summary>
        void Decode(int count, bool flush)
        {
            int length = _heldLength + count;
            var input = new byte[length];
            for (int i = 0; i < _heldLength; i++) input[i] = _held[i];
            for (int i = 0; i < count; i++) input[_heldLength + i] = _byteBuffer[i];
            int complete = flush ? length : Complete(_encoding, input, length);
            _chars = complete == 0 ? "" : _encoding.GetString(input, 0, complete);
            _charLen = _chars.Length;
            _heldLength = length - complete;
            for (int i = 0; i < _heldLength; i++) _held[i] = input[complete + i];
        }

        /// <summary>
        /// How many of the bytes .NET's decoder decodes before the input ends: UTF-8's all but a character's valid beginning, UTF-16's all
        /// but an odd byte and a high surrogate; any other encoding's all (single-byte ones, and Encoding's own decoder, keep none).
        /// </summary>
        static int Complete(Encoding encoding, byte[] bytes, int length)
        {
            if (encoding is UTF8Encoding)
            {
                int start = length - 1;
                while (start >= 0 && start > length - 4 && (bytes[start] & 0xC0) == 0x80) start--;
                if (start < 0) return length;
                int lead = bytes[start];
                int needed = lead >= 0xC2 && lead <= 0xDF ? 2 : lead >= 0xE0 && lead <= 0xEF ? 3 : lead >= 0xF0 && lead <= 0xF4 ? 4 : 1;
                if (start + needed <= length) return length;
                if (start + 1 < length)
                {
                    int second = bytes[start + 1];
                    int low = lead == 0xE0 ? 0xA0 : lead == 0xF0 ? 0x90 : 0x80, high = lead == 0xED ? 0x9F : lead == 0xF4 ? 0x8F : 0xBF;
                    if (second < low || second > high) return length;
                }
                return start;
            }
            if (encoding is UnicodeEncoding)
            {
                int even = length & ~1;
                if (even >= 2)
                {
                    int unit = encoding.CodePage == 1201 ? bytes[even - 2] << 8 | bytes[even - 1] : bytes[even - 1] << 8 | bytes[even - 2];
                    if (unit >= 0xD800 && unit <= 0xDBFF) return even - 2;
                }
                return even;
            }
            return length;
        }

        protected override void Dispose(bool disposing)
        {
            if (_isNull || _disposed) return;
            _disposed = true;
            if (!_closable) return;
            try
            {
                if (disposing) _stream.Close();
            }
            finally
            {
                _charPos = 0;
                _charLen = 0;
                base.Dispose(disposing);
            }
        }
    }

    /// <summary>
    /// .NET's StreamWriter: text written to a stream in an encoding (UTF-8 without a byte order mark by default), the encoding's
    /// preamble first unless the stream was past its start when the writer was made; the chars wait in a builder until Flush or
    /// Dispose. Its async members (TO-DO "Native C#: Files, Directories and Paths: the Common Rest") complete at once, on the caller's
    /// thread. One that leaves its stream open is not closed by Dispose, and writes on, as .NET's.
    /// </summary>
    public class StreamWriter : TextWriter
    {
        const int DefaultBufferSize = 1024, MinBufferSize = 128;
        static StreamWriter? s_null;

        readonly Stream _stream;
        readonly Encoding _encoding;
        readonly bool _closable;
        readonly StringBuilder _pending = new StringBuilder();
        bool _haveWrittenPreamble;
        bool _disposed;

        public StreamWriter(Stream stream) : this(stream, null, -1, false) { }

        public StreamWriter(Stream stream, Encoding? encoding) : this(stream, encoding, -1, false) { }

        public StreamWriter(Stream stream, Encoding? encoding, int bufferSize) : this(stream, encoding, bufferSize, false) { }

        public StreamWriter(Stream stream, Encoding? encoding = null, int bufferSize = -1, bool leaveOpen = false)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (!stream.CanWrite) throw new ArgumentException("Stream was not writable.");
            if (bufferSize != -1 && bufferSize <= 0) throw NotPositive(bufferSize);
            _stream = stream;
            _encoding = encoding ?? new UTF8Encoding(false, true);
            if (_stream.CanSeek && _stream.Position > 0) _haveWrittenPreamble = true;
            _closable = !leaveOpen;
        }

        /// <summary>A file's writer (TO-DO "Self-Hosting: .NET Members the Compiler Uses"): created, or appended to, others allowed to read it, and closed with the writer.</summary>
        public StreamWriter(string path) : this(path, false) { }

        public StreamWriter(string path, bool append) : this(path, append, new UTF8Encoding(false, true), DefaultBufferSize) { }

        public StreamWriter(string path, bool append, Encoding? encoding) : this(path, append, encoding, DefaultBufferSize) { }

        public StreamWriter(string path, bool append, Encoding? encoding, int bufferSize) : this(OpenPath(path, bufferSize, append), encoding, bufferSize, false) { }

        /// <summary>A file's writer of FileStreamOptions (TO-DO "Native C#: The Surface Report's Rest"): options that do not write refused, as .NET's.</summary>
        public StreamWriter(string path, FileStreamOptions options) : this(path, new UTF8Encoding(false, true), options) { }

        public StreamWriter(string path, Encoding? encoding, FileStreamOptions options) : this(OpenPath(path, options), encoding, 4096, false) { }

        static Stream OpenPath(string path, FileStreamOptions options)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(path));
            if (options == null) throw new ArgumentNullException(nameof(options));
            if ((options.Access & FileAccess.Write) == 0) throw new ArgumentException("Stream was not writable.", nameof(options));
            return new FileStream(path, options);
        }

        static Stream OpenPath(string path, int bufferSize, bool append)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(path));
            if (bufferSize <= 0) throw NotPositive(bufferSize);
            return new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, 4096);
        }

        static ArgumentOutOfRangeException NotPositive(int bufferSize) =>
            new ArgumentOutOfRangeException(nameof(bufferSize), bufferSize, "bufferSize ('" + bufferSize + "') must be a non-negative and non-zero value.");

        /// <summary>.NET's StreamWriter.Null: a writer into Stream.Null that leaves it open, made when first asked for.</summary>
        public static StreamWriter Null
        {
            get
            {
                if (s_null == null) { long outside = NativeCore.Lasting.Begin(); s_null = new StreamWriter(Stream.Null, new UTF8Encoding(false, true), MinBufferSize, true); NativeCore.Lasting.End(outside); }
                return s_null;
            }
        }

        public override Encoding Encoding => _encoding;

        public virtual Stream BaseStream => _stream;

        public virtual bool AutoFlush { get; set; }

        void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException("StreamWriter", "Cannot write to a closed TextWriter.");
        }

        public override void Write(char value)
        {
            ThrowIfDisposed();
            _pending.Append(value);
            if (AutoFlush) Flush();
        }

        public override void Write(string? value)
        {
            if (string.IsNullOrEmpty(value)) return;
            ThrowIfDisposed();
            _pending.Append(value);
            if (AutoFlush) Flush();
        }

        public override void Flush()
        {
            ThrowIfDisposed();
            if (!_haveWrittenPreamble)
            {
                _haveWrittenPreamble = true;
                var preamble = _encoding.GetPreamble();
                if (preamble.Length > 0) _stream.Write(preamble, 0, preamble.Length);
            }
            if (_pending.Length > 0)
            {
                var bytes = _encoding.GetBytes(_pending.ToString());
                _stream.Write(bytes, 0, bytes.Length);
                _pending.Clear();
            }
            _stream.Flush();
        }

        public override Task WriteAsync(char value)
        {
            ThrowIfDisposed();
            try { Write(value); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task WriteAsync(string? value)
        {
            if (value == null) return Task.CompletedTask;
            ThrowIfDisposed();
            try { Write(value); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task WriteAsync(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            ThrowIfDisposed();
            try { Write(buffer, index, count); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try { Write(buffer.Span); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync()
        {
            ThrowIfDisposed();
            try { WriteLine(); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(char value)
        {
            ThrowIfDisposed();
            try { WriteLine(value); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(string? value)
        {
            if (value == null) return WriteLineAsync();
            ThrowIfDisposed();
            try { WriteLine(value); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(char[] buffer, int index, int count)
        {
            CheckBuffer(buffer, index, count);
            ThrowIfDisposed();
            try { WriteLine(buffer, index, count); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try { WriteLine(buffer.Span); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        public override Task FlushAsync() => FlushAsync(default);

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try { Flush(); }
            catch (Exception e) { return Task.FromException(e); }
            return Task.CompletedTask;
        }

        /// <summary>The chars written and the stream closed, as Dispose does, a failure in the task given.</summary>
        public virtual ValueTask DisposeAsync()
        {
            try { Dispose(true); }
            catch (Exception e) { return new ValueTask(Task.FromException(e)); }
            return default;
        }

        static void CheckBuffer(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), index, "index ('" + index + "') must be a non-negative value.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "count ('" + count + "') must be a non-negative value.");
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                if (!_disposed && disposing) Flush();
            }
            finally
            {
                if (_closable && !_disposed)
                {
                    try
                    {
                        if (disposing) _stream.Dispose();
                    }
                    finally
                    {
                        _disposed = true;
                        base.Dispose(disposing);
                    }
                }
            }
        }

        ~StreamWriter() { Object.Free(_pending); }
    }
}
