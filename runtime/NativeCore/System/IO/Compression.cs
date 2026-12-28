// System.IO.Compression's DeflateStream in the native core (TO-DO "M6: Binder: Deflate", the user's answer (b) to TO-DO
// "M6: Binder: XML and Compression"): raw deflate (RFC 1951), as Roslyn's EmbeddedText and System.Reflection.Metadata's
// portable PDBs use it. Decompression inflates what .NET's does (stored, fixed and dynamic Huffman blocks), the whole
// stream when first read, with .NET's InvalidDataException for data that is not deflate; a stream that ends early gives
// what it holds. Compression is the core's own (NativeCore.Deflater: LZ77 over a 32 KB window, each block's dynamic
// Huffman codes, or fixed codes or stored bytes where they are shorter): what it writes inflates to the bytes written,
// but is not .NET's bytes. It compresses when the stream is disposed; nothing written writes nothing, as .NET's.
// GZipStream and ZLibStream (TO-DO "Native C#: GZipStream and ZLibStream") hold a DeflateStream of their wrapper, whose
// headers and trailers NativeCore.Wrappers writes and reads as .NET's zlib does; ZLibCompressionOptions as .NET 9's.
// The inflater (NativeCore.Inflater) is a translation of Mark Adler's puff.c, version 2.3 (Copyright (C) 2002-2013 Mark
// Adler; zlib's contrib/puff), into C#, altered: it inflates into a growing array, gives what it inflated where the input
// ends early, and throws .NET's error for data that is not deflate. Its notice is in THIRD-PARTY-NOTICES.md.
#nullable enable

namespace System.IO.Compression
{
    using System.Threading;
    using System.Threading.Tasks;

    public enum CompressionMode { Decompress = 0, Compress = 1 }

    public enum CompressionLevel { Optimal = 0, Fastest = 1, NoCompression = 2, SmallestSize = 3 }

    public enum ZLibCompressionStrategy { Default = 0, Filtered = 1, HuffmanOnly = 2, RunLengthEncoding = 3, Fixed = 4 }

    /// <summary>
    /// .NET's options of zlib's deflate (TO-DO "Native C#: GZipStream and ZLibStream"): a level from -1 (zlib's default, 6) to 9 and a
    /// strategy, each checked as it is set. The core's compressor takes the level as the nearest CompressionLevel and has no
    /// strategies of its own; the wrappers' headers show both as zlib's do.
    /// </summary>
    public sealed class ZLibCompressionOptions
    {
        int _level = -1;
        ZLibCompressionStrategy _strategy;

        public int CompressionLevel
        {
            get => _level;
            set
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(value, -1, nameof(value));
                ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 9, nameof(value));
                _level = value;
            }
        }

        public ZLibCompressionStrategy CompressionStrategy
        {
            get => _strategy;
            set
            {
                ArgumentOutOfRangeException.ThrowIfLessThan((int)value, (int)ZLibCompressionStrategy.Default, nameof(value));
                ArgumentOutOfRangeException.ThrowIfGreaterThan((int)value, (int)ZLibCompressionStrategy.Fixed, nameof(value));
                _strategy = value;
            }
        }
    }

    /// <summary>.NET's error of zlib that is not invalid data: a zlib stream that needs a preset dictionary.</summary>
    public sealed class ZLibException : IOException
    {
        internal ZLibException() : base("The underlying compression routine returned an unexpected error code.") { }
    }

    public class DeflateStream : Stream
    {
        Stream? _stream;
        readonly bool _leaveOpen, _compress;
        readonly CompressionLevel _level;
        byte[] _bytes = new byte[0];
        int _length, _position;
        bool _inflated;
        // The wrapper GZipStream or ZLibStream gives it (Wrap), else raw deflate; zlib's level (-1 to 9) and strategy where
        // ZLibCompressionOptions give them (-2: the level from the CompressionLevel), which a wrapper's header shows.
        int _format;
        readonly int _zlibLevel = -2;
        readonly ZLibCompressionStrategy _strategy;

        internal const int Raw = 0, ZLib = 1, GZip = 2;

        public DeflateStream(Stream stream, CompressionMode mode) : this(stream, mode, false) { }

        public DeflateStream(Stream stream, CompressionMode mode, bool leaveOpen)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (mode != CompressionMode.Decompress && mode != CompressionMode.Compress) throw new ArgumentException("Enum value was out of legal range.", nameof(mode));
            if (mode == CompressionMode.Decompress && !stream.CanRead) throw new ArgumentException("Stream does not support reading.", nameof(stream));
            if (mode == CompressionMode.Compress && !stream.CanWrite) throw new ArgumentException("Stream does not support writing.", nameof(stream));
            _stream = stream;
            _leaveOpen = leaveOpen;
            _compress = mode == CompressionMode.Compress;
        }

        public DeflateStream(Stream stream, CompressionLevel compressionLevel) : this(stream, compressionLevel, false) { }

        public DeflateStream(Stream stream, CompressionLevel compressionLevel, bool leaveOpen) : this(stream, CompressionMode.Compress, leaveOpen)
        {
            if (compressionLevel < CompressionLevel.Optimal || compressionLevel > CompressionLevel.SmallestSize)
                throw new ArgumentOutOfRangeException(nameof(compressionLevel));
            _level = compressionLevel;
        }

        /// <summary>.NET 9's: zlib's level and strategy (ZLibCompressionOptions), the core's compressor at the nearest CompressionLevel.</summary>
        public DeflateStream(Stream stream, ZLibCompressionOptions compressionOptions, bool leaveOpen = false) : this(stream, CompressionMode.Compress, leaveOpen)
        {
            if (compressionOptions == null) throw new ArgumentNullException(nameof(compressionOptions));
            int level = compressionOptions.CompressionLevel;
            _zlibLevel = level;
            _strategy = compressionOptions.CompressionStrategy;
            _level = level == 0 ? CompressionLevel.NoCompression : level == -1 ? CompressionLevel.Optimal : level <= 3 ? CompressionLevel.Fastest
                : level <= 6 ? CompressionLevel.Optimal : CompressionLevel.SmallestSize;
        }

        /// <summary>The wrapper of GZipStream or ZLibStream, which hold the stream as .NET's do.</summary>
        internal void Wrap(int format) => _format = format;

        /// <summary>zlib's level the stream compresses at: ZLibCompressionOptions', or .NET's of each CompressionLevel (6, 1, 0, 9).</summary>
        int ZLibLevel => _zlibLevel == -1 ? 6 : _zlibLevel != -2 ? _zlibLevel
            : _level == CompressionLevel.Fastest ? 1 : _level == CompressionLevel.NoCompression ? 0 : _level == CompressionLevel.SmallestSize ? 9 : 6;

        public Stream BaseStream => _stream!;

        public override bool CanRead => _stream != null && !_compress && _stream.CanRead;

        public override bool CanWrite => _stream != null && _compress && _stream.CanWrite;

        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException("This operation is not supported.");

        public override long Position
        {
            get => throw new NotSupportedException("This operation is not supported.");
            set => throw new NotSupportedException("This operation is not supported.");
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This operation is not supported.");

        public override void SetLength(long value) => throw new NotSupportedException("This operation is not supported.");

        /// <summary>Nothing to send yet: the core compresses what was written when the stream is disposed.</summary>
        public override void Flush() => EnsureOpen();

        void EnsureOpen()
        {
            if (_stream == null) throw new ObjectDisposedException("System.IO.Compression.DeflateStream", "Cannot access a disposed object.");
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            return ReadCore(new Span<byte>(buffer, offset, count));
        }

        public override int Read(Span<byte> buffer) => ReadCore(buffer);

        public override int ReadByte()
        {
            if (!Inflated()) return -1;
            return _position < _length ? _bytes[_position++] : -1;
        }

        int ReadCore(Span<byte> buffer)
        {
            if (!Inflated()) return 0;
            int n = _length - _position < buffer.Length ? _length - _position : buffer.Length;
            for (int i = 0; i < n; i++) buffer[i] = _bytes[_position + i];
            _position += n;
            return n;
        }

        /// <summary>The stream's bytes inflated, once: whether there are any to read.</summary>
        bool Inflated()
        {
            EnsureOpen();
            if (_compress) throw new InvalidOperationException("Reading from the compression stream is not supported.");
            if (!_inflated)
            {
                _inflated = true;
                var input = new MemoryStream();
                try
                {
                    _stream!.CopyTo(input);
                    _bytes = _format == Raw ? NativeCore.Inflater.Inflate(input.GetBuffer(), (int)input.Length, out _length)
                        : NativeCore.Wrappers.Unwrap(input.GetBuffer(), (int)input.Length, _format, out _length);
                }
                finally
                {
                    Object.Free(input);
                }
            }
            return _length > 0;
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            Append(new ReadOnlySpan<byte>(buffer, offset, count));
        }

        /// <summary>
        /// A span through Write of an array, as .NET's goes for a class derived from DeflateStream (Roslyn's EmbeddedText
        /// counts what it writes so); WriteByte too, through Stream's.
        /// </summary>
        public override void Write(ReadOnlySpan<byte> buffer) => Write(buffer.ToArray(), 0, buffer.Length);

        /// <summary>Bytes kept to compress.</summary>
        void Append(ReadOnlySpan<byte> buffer)
        {
            EnsureWritable(buffer.Length);
            for (int i = 0; i < buffer.Length; i++) _bytes[_length + i] = buffer[i];
            _length += buffer.Length;
        }

        void EnsureWritable(int count)
        {
            EnsureOpen();
            if (!_compress) throw new InvalidOperationException("Writing to the compression stream is not supported.");
            if (_length + count <= _bytes.Length) return;
            int capacity = _bytes.Length < 256 ? 256 : _bytes.Length;
            while (capacity < _length + count) capacity *= 2;
            var bigger = new byte[capacity];
            for (int i = 0; i < _length; i++) bigger[i] = _bytes[i];
            _bytes = bigger;
        }

        // ----- The asynchronous programming model and CopyTo (TO-DO "Native C#: Stream's Remaining Members") -----

        void EnsureDecompressing()
        {
            if (_compress) throw new InvalidOperationException("Reading from the compression stream is not supported.");
        }

        void EnsureCompressing()
        {
            if (!_compress) throw new InvalidOperationException("Writing to the compression stream is not supported.");
        }

        /// <summary>.NET's: the mode, then the stream, checked at once; the read on the pool, as Stream's (the base stream read whole first).</summary>
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureDecompressing();
            EnsureOpen();
            return base.ReadAsync(buffer, offset, count, cancellationToken);
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            EnsureDecompressing();
            EnsureOpen();
            return base.ReadAsync(buffer, cancellationToken);
        }

        /// <summary>.NET's: the mode, then the stream, checked at once; the bytes kept to compress at once, as the core compresses at Dispose.</summary>
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureCompressing();
            EnsureOpen();
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            Append(new ReadOnlySpan<byte>(buffer, offset, count));
            return Task.CompletedTask;
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            EnsureCompressing();
            EnsureOpen();
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled(cancellationToken);
            Append(buffer.Span);
            return default;
        }

        public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? asyncCallback, object? asyncState) =>
            TaskToAsyncResult.Begin(ReadAsync(buffer, offset, count, CancellationToken.None), asyncCallback, asyncState);

        /// <summary>.NET's: the mode, then the stream, then the IAsyncResult (TaskToAsyncResult).</summary>
        public override int EndRead(IAsyncResult asyncResult)
        {
            EnsureDecompressing();
            EnsureOpen();
            return TaskToAsyncResult.End<int>(asyncResult);
        }

        public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? asyncCallback, object? asyncState) =>
            TaskToAsyncResult.Begin(WriteAsync(buffer, offset, count, CancellationToken.None), asyncCallback, asyncState);

        public override void EndWrite(IAsyncResult asyncResult)
        {
            EnsureCompressing();
            EnsureOpen();
            TaskToAsyncResult.End(asyncResult);
        }

        /// <summary>.NET's: checked, then the stream, readable (NotSupportedException), then the rest of the inflated bytes written at once.</summary>
        public override void CopyTo(Stream destination, int bufferSize)
        {
            ValidateCopyToArguments(destination, bufferSize);
            EnsureOpen();
            if (!CanRead) throw new NotSupportedException();
            if (!Inflated()) return;
            int position = _position;
            int count = _length - position;
            if (count <= 0) return;
            _position = _length;
            destination.Write(_bytes, position, count);
        }

        /// <summary>What was written compressed into the stream, which is closed unless it is to be left open.</summary>
        protected override void Dispose(bool disposing)
        {
            if (_stream == null) return;
            var stream = _stream;
            try
            {
                if (_compress && _length > 0)
                {
                    if (_format != Raw) NativeCore.Wrappers.WriteHeader(stream, _format, ZLibLevel, _strategy);
                    NativeCore.Deflater.Deflate(_bytes, _length, _level, stream);
                    if (_format != Raw) NativeCore.Wrappers.WriteTrailer(stream, _format, _bytes, _length);
                }
            }
            finally
            {
                _stream = null;
                if (!_leaveOpen) stream.Dispose();
            }
        }
    }
}

namespace System.IO.Compression
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// .NET's GZipStream (TO-DO "Native C#: GZipStream and ZLibStream"; RFC 1952): a DeflateStream of the gzip wrapper, which it holds
    /// as .NET's does, null once disposed; each member checks it first, so a disposed stream names this class.
    /// </summary>
    public class GZipStream : Stream
    {
        DeflateStream? _deflateStream;

        public GZipStream(Stream stream, CompressionMode mode) : this(stream, mode, false) { }

        public GZipStream(Stream stream, CompressionMode mode, bool leaveOpen)
        {
            _deflateStream = new DeflateStream(stream, mode, leaveOpen);
            _deflateStream.Wrap(DeflateStream.GZip);
        }

        public GZipStream(Stream stream, CompressionLevel compressionLevel) : this(stream, compressionLevel, false) { }

        public GZipStream(Stream stream, CompressionLevel compressionLevel, bool leaveOpen)
        {
            _deflateStream = new DeflateStream(stream, compressionLevel, leaveOpen);
            _deflateStream.Wrap(DeflateStream.GZip);
        }

        public GZipStream(Stream stream, ZLibCompressionOptions compressionOptions, bool leaveOpen = false)
        {
            _deflateStream = new DeflateStream(stream, compressionOptions, leaveOpen);
            _deflateStream.Wrap(DeflateStream.GZip);
        }

        public Stream BaseStream => _deflateStream?.BaseStream!;

        public override bool CanRead => _deflateStream != null && _deflateStream.CanRead;

        public override bool CanWrite => _deflateStream != null && _deflateStream.CanWrite;

        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException("This operation is not supported.");

        public override long Position
        {
            get => throw new NotSupportedException("This operation is not supported.");
            set => throw new NotSupportedException("This operation is not supported.");
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This operation is not supported.");

        public override void SetLength(long value) => throw new NotSupportedException("This operation is not supported.");

        DeflateStream Deflate()
        {
            ObjectDisposedException.ThrowIf(_deflateStream == null, this);
            return _deflateStream!;
        }

        public override void Flush() => Deflate().Flush();

        public override int ReadByte() => Deflate().ReadByte();

        public override int Read(byte[] buffer, int offset, int count) => Deflate().Read(buffer, offset, count);

        public override int Read(Span<byte> buffer) => Deflate().Read(buffer);

        public override void Write(byte[] buffer, int offset, int count) => Deflate().Write(buffer, offset, count);

        public override void Write(ReadOnlySpan<byte> buffer) => Deflate().Write(buffer);

        public override void WriteByte(byte value) => Deflate().WriteByte(value);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => Deflate().ReadAsync(buffer, offset, count, cancellationToken);

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => Deflate().ReadAsync(buffer, cancellationToken);

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => Deflate().WriteAsync(buffer, offset, count, cancellationToken);

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => Deflate().WriteAsync(buffer, cancellationToken);

        public override Task FlushAsync(CancellationToken cancellationToken) => Deflate().FlushAsync(cancellationToken);

        public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken) => Deflate().CopyToAsync(destination, bufferSize, cancellationToken);

        // .NET's (TO-DO "Native C#: Stream's Remaining Members"): ReadAsync and WriteAsync as an IAsyncResult, ended by the DeflateStream,
        // which a disposed stream no longer has (NullReferenceException, as .NET's); CopyTo the DeflateStream's.
        public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? asyncCallback, object? asyncState) =>
            TaskToAsyncResult.Begin(ReadAsync(buffer, offset, count, CancellationToken.None), asyncCallback, asyncState);

        public override int EndRead(IAsyncResult asyncResult) => _deflateStream!.EndRead(asyncResult);

        public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? asyncCallback, object? asyncState) =>
            TaskToAsyncResult.Begin(WriteAsync(buffer, offset, count, CancellationToken.None), asyncCallback, asyncState);

        public override void EndWrite(IAsyncResult asyncResult) => _deflateStream!.EndWrite(asyncResult);

        public override void CopyTo(Stream destination, int bufferSize) => Deflate().CopyTo(destination, bufferSize);

        /// <summary>
        /// The DeflateStream disposed, which writes the member where something was written, then let go of and freed: it is this
        /// stream's own, made by its constructor, and holds the bytes and the last asynchronous read (TO-DO "Native C#: GZipStream
        /// and ZLibStream Freed"). Where its Dispose throws, it is kept, as .NET's is, and freed with this stream.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing && _deflateStream != null) _deflateStream.Dispose();
                var deflate = _deflateStream;
                _deflateStream = null;
                Object.Free(deflate);
            }
            finally
            {
                base.Dispose(disposing);
            }
        }

        /// <summary>.NET's; the DeflateStream freed after its DisposeAsync, Stream's, which disposes it at once.</summary>
        public override ValueTask DisposeAsync()
        {
            if (GetType() != typeof(GZipStream)) return base.DisposeAsync();
            var deflate = _deflateStream;
            if (deflate == null) return default;
            _deflateStream = null;
            var disposed = deflate.DisposeAsync();
            Object.Free(deflate);
            return disposed;
        }

        /// <summary>A stream freed without Dispose frees its DeflateStream too.</summary>
        ~GZipStream() { Object.Free(_deflateStream); }
    }

    /// <summary>.NET's ZLibStream (RFC 1950): a DeflateStream of zlib's wrapper, held as GZipStream holds its own.</summary>
    public sealed class ZLibStream : Stream
    {
        DeflateStream? _deflateStream;

        public ZLibStream(Stream stream, CompressionMode mode) : this(stream, mode, false) { }

        public ZLibStream(Stream stream, CompressionMode mode, bool leaveOpen)
        {
            _deflateStream = new DeflateStream(stream, mode, leaveOpen);
            _deflateStream.Wrap(DeflateStream.ZLib);
        }

        public ZLibStream(Stream stream, CompressionLevel compressionLevel) : this(stream, compressionLevel, false) { }

        public ZLibStream(Stream stream, CompressionLevel compressionLevel, bool leaveOpen)
        {
            _deflateStream = new DeflateStream(stream, compressionLevel, leaveOpen);
            _deflateStream.Wrap(DeflateStream.ZLib);
        }

        public ZLibStream(Stream stream, ZLibCompressionOptions compressionOptions, bool leaveOpen = false)
        {
            _deflateStream = new DeflateStream(stream, compressionOptions, leaveOpen);
            _deflateStream.Wrap(DeflateStream.ZLib);
        }

        public Stream BaseStream => _deflateStream?.BaseStream!;

        public override bool CanRead => _deflateStream != null && _deflateStream.CanRead;

        public override bool CanWrite => _deflateStream != null && _deflateStream.CanWrite;

        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        DeflateStream Deflate()
        {
            ObjectDisposedException.ThrowIf(_deflateStream == null, this);
            return _deflateStream!;
        }

        public override void Flush() => Deflate().Flush();

        public override int ReadByte() => Deflate().ReadByte();

        public override int Read(byte[] buffer, int offset, int count) => Deflate().Read(buffer, offset, count);

        public override int Read(Span<byte> buffer) => Deflate().Read(buffer);

        public override void Write(byte[] buffer, int offset, int count) => Deflate().Write(buffer, offset, count);

        public override void Write(ReadOnlySpan<byte> buffer) => Deflate().Write(buffer);

        public override void WriteByte(byte value) => Deflate().WriteByte(value);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => Deflate().ReadAsync(buffer, offset, count, cancellationToken);

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => Deflate().ReadAsync(buffer, cancellationToken);

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => Deflate().WriteAsync(buffer, offset, count, cancellationToken);

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => Deflate().WriteAsync(buffer, cancellationToken);

        public override Task FlushAsync(CancellationToken cancellationToken) => Deflate().FlushAsync(cancellationToken);

        public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken) => Deflate().CopyToAsync(destination, bufferSize, cancellationToken);

        // As GZipStream's (TO-DO "Native C#: Stream's Remaining Members").
        public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? asyncCallback, object? asyncState) =>
            TaskToAsyncResult.Begin(ReadAsync(buffer, offset, count, CancellationToken.None), asyncCallback, asyncState);

        public override int EndRead(IAsyncResult asyncResult) => _deflateStream!.EndRead(asyncResult);

        public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? asyncCallback, object? asyncState) =>
            TaskToAsyncResult.Begin(WriteAsync(buffer, offset, count, CancellationToken.None), asyncCallback, asyncState);

        public override void EndWrite(IAsyncResult asyncResult) => _deflateStream!.EndWrite(asyncResult);

        public override void CopyTo(Stream destination, int bufferSize) => Deflate().CopyTo(destination, bufferSize);

        /// <summary>The DeflateStream disposed, then let go of and freed, as GZipStream's.</summary>
        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing && _deflateStream != null) _deflateStream.Dispose();
                var deflate = _deflateStream;
                _deflateStream = null;
                Object.Free(deflate);
            }
            finally
            {
                base.Dispose(disposing);
            }
        }

        public override ValueTask DisposeAsync()
        {
            var deflate = _deflateStream;
            if (deflate == null) return default;
            _deflateStream = null;
            var disposed = deflate.DisposeAsync();
            Object.Free(deflate);
            return disposed;
        }

        ~ZLibStream() { Object.Free(_deflateStream); }
    }
}

namespace NativeCore
{
    using System;
    using System.IO;
    using System.IO.Compression;

    /// <summary>
    /// zlib's (RFC 1950) and gzip's (RFC 1952) wrappers around deflate's data, written and read as .NET's zlib does (TO-DO "Native C#:
    /// GZipStream and ZLibStream"): a gzip header without a name or a time, its extra flags and zlib's level bits as zlib sets them
    /// from the level and the strategy, Windows' OS byte; the CRC-32 or Adler-32 checked where the trailer is all there, a header's CRC
    /// checked, gzip members read one after another while what is left starts as one does, what is left otherwise ignored; data that
    /// ends early gives what it holds, as .NET's.
    /// </summary>
    static class Wrappers
    {
        static InvalidDataException Invalid() => new InvalidDataException("The archive entry was compressed using an unsupported compression method.");

        public static void WriteHeader(Stream stream, int format, int level, ZLibCompressionStrategy strategy)
        {
            bool weak = level < 2 || strategy >= ZLibCompressionStrategy.HuffmanOnly;
            if (format == DeflateStream.GZip)
            {
                var header = new byte[10];
                header[0] = 0x1f;
                header[1] = 0x8b;
                header[2] = 8;
                header[8] = (byte)(level == 9 ? 2 : weak ? 4 : 0);
                header[9] = 0x0a;
                stream.Write(header, 0, 10);
            }
            else
            {
                int flg = (weak ? 0 : level < 6 ? 1 : level == 6 ? 2 : 3) << 6;
                flg += 31 - (0x7800 + flg) % 31;
                var header = new byte[2];
                header[0] = 0x78;
                header[1] = (byte)flg;
                stream.Write(header, 0, 2);
            }
        }

        public static void WriteTrailer(Stream stream, int format, byte[] data, int length)
        {
            var trailer = new byte[format == DeflateStream.GZip ? 8 : 4];
            if (format == DeflateStream.GZip)
            {
                uint crc = Crc32(data, 0, length);
                for (int i = 0; i < 4; i++) trailer[i] = (byte)(crc >> (8 * i));
                for (int i = 0; i < 4; i++) trailer[4 + i] = (byte)((uint)length >> (8 * i));
            }
            else
            {
                uint adler = Adler32(data, 0, length);
                for (int i = 0; i < 4; i++) trailer[i] = (byte)(adler >> (24 - 8 * i));
            }
            stream.Write(trailer, 0, trailer.Length);
        }

        public static uint Crc32(byte[] data, int start, int length)
        {
            uint crc = 0xFFFFFFFF;
            for (int i = start; i < start + length; i++)
            {
                crc ^= data[i];
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
            return ~crc;
        }

        public static uint Adler32(byte[] data, int start, int length)
        {
            uint a = 1, b = 0;
            for (int i = start; i < start + length; i++)
            {
                a = (a + data[i]) % 65521;
                b = (b + a) % 65521;
            }
            return b << 16 | a;
        }

        static uint ReadUInt32(byte[] input, int at) => (uint)(input[at] | input[at + 1] << 8 | input[at + 2] << 16 | input[at + 3] << 24);

        /// <summary>The bytes a zlib stream or the gzip members of the input inflate to.</summary>
        public static byte[] Unwrap(byte[] input, int length, int format, out int outputLength)
        {
            if (format == DeflateStream.ZLib) return UnwrapZLib(input, length, out outputLength);
            var output = new byte[0];
            outputLength = 0;
            int at = 0;
            while (true)
            {
                // A member after the first only where what is left starts as one does (.NET's ResetStreamForLeftoverInput).
                if (at > 0 && (at >= length || input[at] != 0x1f || (at + 1 < length && input[at + 1] != 0x8b))) break;
                int body = GZipHeader(input, at, length);
                if (body < 0) break;
                var member = Inflater.Inflate(input, body, length, out int memberLength, out int end, out bool complete);
                output = Appended(output, outputLength, member, memberLength);
                outputLength += memberLength;
                if (!complete || end + 8 > length) break;
                if (ReadUInt32(input, end) != Crc32(member, 0, memberLength) || ReadUInt32(input, end + 4) != (uint)memberLength) throw Invalid();
                at = end + 8;
            }
            return output;
        }

        static byte[] Appended(byte[] output, int outputLength, byte[] member, int memberLength)
        {
            if (outputLength == 0) return member;
            var both = new byte[outputLength + memberLength];
            for (int i = 0; i < outputLength; i++) both[i] = output[i];
            for (int i = 0; i < memberLength; i++) both[outputLength + i] = member[i];
            return both;
        }

        /// <summary>Where a gzip member's deflate data starts, past its header, which is checked as zlib checks it; -1 where the input ends first.</summary>
        static int GZipHeader(byte[] input, int at, int length)
        {
            if (length - at < 2) return -1;
            if (input[at] != 0x1f || input[at + 1] != 0x8b) throw Invalid();
            if (length - at < 4) return -1;
            int flags = input[at + 3];
            if (input[at + 2] != 8 || (flags & 0xe0) != 0) throw Invalid();
            int p = at + 10;
            if (p > length) return -1;
            if ((flags & 4) != 0)
            {
                if (p + 2 > length) return -1;
                p += 2 + (input[p] | input[p + 1] << 8);
                if (p > length) return -1;
            }
            for (int field = 8; field <= 16; field += 8)
            {
                if ((flags & field) == 0) continue;
                while (p < length && input[p] != 0) p++;
                if (p >= length) return -1;
                p++;
            }
            if ((flags & 2) != 0)
            {
                if (p + 2 > length) return -1;
                if ((input[p] | input[p + 1] << 8) != (Crc32(input, at, p - at) & 0xffff)) throw Invalid();
                p += 2;
            }
            return p;
        }

        static byte[] UnwrapZLib(byte[] input, int length, out int outputLength)
        {
            outputLength = 0;
            if (length < 2) return new byte[0];
            int cmf = input[0], flg = input[1];
            if ((cmf & 0x0f) != 8 || (cmf >> 4) > 7 || (cmf << 8 | flg) % 31 != 0) throw Invalid();
            if ((flg & 0x20) != 0) throw new ZLibException();
            var output = Inflater.Inflate(input, 2, length, out outputLength, out int end, out bool complete);
            if (complete && end + 4 <= length)
            {
                uint adler = (uint)(input[end] << 24 | input[end + 1] << 16 | input[end + 2] << 8 | input[end + 3]);
                if (adler != Adler32(output, 0, outputLength)) throw Invalid();
            }
            return output;
        }
    }
}

namespace NativeCore
{
    using System;
    using System.IO;
    using System.IO.Compression;

    /// <summary>The lengths and distances of deflate's codes (RFC 1951, 3.2.5), made where they are needed rather than kept.</summary>
    static class DeflateTables
    {
        public static int LengthBase(int code) => code < 8 ? code + 3 : code == 28 ? 258 : ((4 + (code - 8) % 4) << ((code - 8) / 4 + 1)) + 3;

        public static int LengthExtra(int code) => code < 8 || code == 28 ? 0 : (code - 8) / 4 + 1;

        public static int DistanceBase(int code) => code < 4 ? code + 1 : ((2 + code % 2) << (code / 2 - 1)) + 1;

        public static int DistanceExtra(int code) => code < 4 ? 0 : code / 2 - 1;
    }

    /// <summary>Raw deflate inflated (RFC 1951): puff.c translated and altered (see the file's head): what ends early gives what it holds; what is not deflate throws .NET's error.</summary>
    sealed class Inflater
    {
        readonly byte[] _input;
        readonly int _inputLength;
        int _byte, _bitBuffer, _bitCount;
        byte[] _output = new byte[1024];
        int _length;

        /// <summary>Thrown inside where the input ends, caught at the top: the stream gives what it inflated before.</summary>
        sealed class Ended : Exception { }

        Inflater(byte[] input, int inputLength)
        {
            _input = input;
            _inputLength = inputLength;
        }

        static InvalidDataException Invalid() => new InvalidDataException("The archive entry was compressed using an unsupported compression method.");

        public static byte[] Inflate(byte[] input, int inputLength, out int length) => Inflate(input, 0, inputLength, out length, out int end, out bool complete);

        /// <summary>
        /// Deflate's data from start inflated (TO-DO "Native C#: GZipStream and ZLibStream"): where it ended, the byte after its last block,
        /// at which a wrapper's trailer starts, and whether its last block came before the input ended.
        /// </summary>
        public static byte[] Inflate(byte[] input, int start, int inputLength, out int length, out int end, out bool complete)
        {
            var inflater = new Inflater(input, inputLength);
            inflater._byte = start;
            byte[] output;
            complete = false;
            try
            {
                inflater.Blocks();
                complete = true;
            }
            catch (Ended)
            {
            }
            finally
            {
                output = inflater._output;
                length = inflater._length;
                end = inflater._byte;
                Object.Free(inflater);
            }
            return output;
        }

        int Bits(int count)
        {
            int value = _bitBuffer;
            while (_bitCount < count)
            {
                if (_byte >= _inputLength) throw new Ended();
                value |= _input[_byte++] << _bitCount;
                _bitCount += 8;
            }
            _bitBuffer = value >> count;
            _bitCount -= count;
            return value & ((1 << count) - 1);
        }

        void Emit(byte value)
        {
            if (_length == _output.Length)
            {
                var bigger = new byte[_output.Length * 2];
                for (int i = 0; i < _length; i++) bigger[i] = _output[i];
                _output = bigger;
            }
            _output[_length++] = value;
        }

        void Blocks()
        {
            // An empty input is an empty stream, as .NET's; no data after a wrapper's header ends early.
            if (_byte >= _inputLength) throw new Ended();
            int last;
            do
            {
                last = Bits(1);
                switch (Bits(2))
                {
                    case 0: Stored(); break;
                    case 1: Fixed(); break;
                    case 2: Dynamic(); break;
                    default: throw Invalid();
                }
            }
            while (last == 0);
        }

        void Stored()
        {
            _bitBuffer = 0;
            _bitCount = 0;
            if (_byte + 4 > _inputLength) throw new Ended();
            int length = _input[_byte] | _input[_byte + 1] << 8;
            int complement = _input[_byte + 2] | _input[_byte + 3] << 8;
            _byte += 4;
            if (length != (~complement & 0xFFFF)) throw Invalid();
            for (int i = 0; i < length; i++)
            {
                if (_byte >= _inputLength) throw new Ended();
                Emit(_input[_byte++]);
            }
        }

        /// <summary>A canonical Huffman code's counts of each length and its symbols in order (puff.c's construct): whether it is not over-subscribed, and how many codes it leaves.</summary>
        static int Construct(short[] count, short[] symbol, int[] lengths, int offset, int n)
        {
            for (int len = 0; len <= 15; len++) count[len] = 0;
            for (int s = 0; s < n; s++)
            {
                int len = lengths[offset + s];
                count[len]++;
            }
            if (count[0] == n) return 0;
            int left = 1;
            for (int len = 1; len <= 15; len++)
            {
                left <<= 1;
                left -= count[len];
                if (left < 0) return left;
            }
            var offs = new short[16];
            for (int len = 1; len < 15; len++) offs[len + 1] = (short)(offs[len] + count[len]);
            for (int s = 0; s < n; s++)
            {
                int len = lengths[offset + s];
                if (len == 0) continue;
                int at = offs[len];
                offs[len] = (short)(at + 1);
                symbol[at] = (short)s;
            }
            return left;
        }

        int Decode(short[] count, short[] symbol)
        {
            int code = 0, first = 0, index = 0;
            for (int len = 1; len <= 15; len++)
            {
                code |= Bits(1);
                int c = count[len];
                if (code - c < first) return symbol[index + (code - first)];
                index += c;
                first += c;
                first <<= 1;
                code <<= 1;
            }
            throw Invalid();
        }

        void Codes(short[] lengthCount, short[] lengthSymbol, short[] distanceCount, short[] distanceSymbol)
        {
            while (true)
            {
                int symbol = Decode(lengthCount, lengthSymbol);
                if (symbol < 256)
                {
                    Emit((byte)symbol);
                    continue;
                }
                if (symbol == 256) return;
                symbol -= 257;
                if (symbol >= 29) throw Invalid();
                int length = DeflateTables.LengthBase(symbol) + Bits(DeflateTables.LengthExtra(symbol));
                int code = Decode(distanceCount, distanceSymbol);
                if (code >= 30) throw Invalid();
                int distance = DeflateTables.DistanceBase(code) + Bits(DeflateTables.DistanceExtra(code));
                if (distance > _length) throw Invalid();
                for (int i = 0; i < length; i++) Emit(_output[_length - distance]);
            }
        }

        void Fixed()
        {
            var lengths = new int[288 + 30];
            for (int s = 0; s < 144; s++) lengths[s] = 8;
            for (int s = 144; s < 256; s++) lengths[s] = 9;
            for (int s = 256; s < 280; s++) lengths[s] = 7;
            for (int s = 280; s < 288; s++) lengths[s] = 8;
            for (int s = 0; s < 30; s++) lengths[288 + s] = 5;
            var lengthCount = new short[16];
            var lengthSymbol = new short[288];
            var distanceCount = new short[16];
            var distanceSymbol = new short[30];
            Construct(lengthCount, lengthSymbol, lengths, 0, 288);
            Construct(distanceCount, distanceSymbol, lengths, 288, 30);
            Codes(lengthCount, lengthSymbol, distanceCount, distanceSymbol);
        }

        void Dynamic()
        {
            int nlen = Bits(5) + 257, ndist = Bits(5) + 1, ncode = Bits(4) + 4;
            if (nlen > 286 || ndist > 30) throw Invalid();
            var lengths = new int[320];
            int[] order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };
            for (int i = 0; i < ncode; i++) lengths[order[i]] = Bits(3);
            var count = new short[16];
            var symbol = new short[19];
            if (Construct(count, symbol, lengths, 0, 19) != 0) throw Invalid();
            for (int i = 0; i < 19; i++) lengths[i] = 0;
            int index = 0;
            while (index < nlen + ndist)
            {
                int s = Decode(count, symbol);
                if (s < 16)
                {
                    lengths[index++] = s;
                    continue;
                }
                int repeat, value = 0;
                if (s == 16)
                {
                    if (index == 0) throw Invalid();
                    value = lengths[index - 1];
                    repeat = 3 + Bits(2);
                }
                else repeat = s == 17 ? 3 + Bits(3) : 11 + Bits(7);
                if (index + repeat > nlen + ndist) throw Invalid();
                while (repeat-- > 0) lengths[index++] = value;
            }
            if (lengths[256] == 0) throw Invalid();
            var lengthCount = new short[16];
            var lengthSymbol = new short[nlen];
            int err = Construct(lengthCount, lengthSymbol, lengths, 0, nlen);
            if (err < 0 || err > 0 && nlen - lengthCount[0] != 1) throw Invalid();
            var distanceCount = new short[16];
            var distanceSymbol = new short[ndist];
            err = Construct(distanceCount, distanceSymbol, lengths, nlen, ndist);
            if (err < 0 || err > 0 && ndist - distanceCount[0] != 1) throw Invalid();
            Codes(lengthCount, lengthSymbol, distanceCount, distanceSymbol);
        }
    }

    /// <summary>
    /// Raw deflate written (RFC 1951): LZ77 over a 32 KB window by hash chains with a lazy match, in blocks of each one's
    /// dynamic Huffman codes, or fixed codes or stored bytes where they are shorter; the last block final.
    /// </summary>
    sealed class Deflater
    {
        const int Window = 32768, MaxMatch = 258, MinMatch = 3, BlockItems = 32768;
        readonly byte[] _input;
        readonly int _length;
        readonly Stream _stream;
        // The bits written, a byte at a time into a buffer sent to the stream when full and at the end.
        readonly byte[] _out = new byte[8192];
        int _outLength, _bitBuffer, _bitCount;
        // A block's items: a literal (distance 0) or a match's length and distance.
        readonly int[] _lengths = new int[BlockItems], _distances = new int[BlockItems];
        int _items;

        Deflater(byte[] input, int length, Stream stream)
        {
            _input = input;
            _length = length;
            _stream = stream;
        }

        public static void Deflate(byte[] input, int length, CompressionLevel level, Stream stream)
        {
            var deflater = new Deflater(input, length, stream);
            try
            {
                if (level == CompressionLevel.NoCompression) deflater.StoredAll();
                else deflater.Compress(level == CompressionLevel.Fastest ? 8 : level == CompressionLevel.SmallestSize ? 1024 : 128);
                deflater.FlushBits();
            }
            finally
            {
                Object.Free(deflater);
            }
        }

        void WriteBits(int value, int count)
        {
            _bitBuffer |= value << _bitCount;
            _bitCount += count;
            while (_bitCount >= 8)
            {
                WriteByte((byte)_bitBuffer);
                _bitBuffer >>= 8;
                _bitCount -= 8;
            }
        }

        void WriteByte(byte value)
        {
            if (_outLength == _out.Length)
            {
                _stream.Write(_out, 0, _outLength);
                _outLength = 0;
            }
            _out[_outLength++] = value;
        }

        void AlignToByte()
        {
            if (_bitCount > 0) WriteByte((byte)_bitBuffer);
            _bitBuffer = 0;
            _bitCount = 0;
        }

        void FlushBits()
        {
            AlignToByte();
            if (_outLength > 0) _stream.Write(_out, 0, _outLength);
            _outLength = 0;
        }

        void StoredAll()
        {
            for (int start = 0; start < _length; start += 65535)
            {
                int n = _length - start < 65535 ? _length - start : 65535;
                Stored(start, n, start + n >= _length);
            }
        }

        void Stored(int start, int n, bool last)
        {
            WriteBits(last ? 1 : 0, 1);
            WriteBits(0, 2);
            AlignToByte();
            WriteByte((byte)n);
            WriteByte((byte)(n >> 8));
            WriteByte((byte)~n);
            WriteByte((byte)(~n >> 8));
            for (int i = 0; i < n; i++) WriteByte(_input[start + i]);
        }

        static int Hash(byte[] b, int at) => (b[at] << 10 ^ b[at + 1] << 5 ^ b[at + 2]) & 0x7FFF;

        /// <summary>The longest earlier match of the bytes at pos within the window, along at most chain links: its length (0 for none) and distance.</summary>
        int LongestMatch(int[] head, int[] previous, int pos, int chain, out int distance)
        {
            distance = 0;
            int best = 0, limit = _length - pos < MaxMatch ? _length - pos : MaxMatch;
            if (limit < MinMatch) return 0;
            int candidate = head[Hash(_input, pos)];
            while (candidate >= 0 && pos - candidate <= Window && chain-- > 0)
            {
                if (_input[candidate + best] == _input[pos + best])
                {
                    int n = 0;
                    while (n < limit && _input[candidate + n] == _input[pos + n]) n++;
                    if (n > best)
                    {
                        best = n;
                        distance = pos - candidate;
                        if (n == limit) break;
                    }
                }
                candidate = previous[candidate];
            }
            return best >= MinMatch ? best : 0;
        }

        void Insert(int[] head, int[] previous, int pos)
        {
            if (pos + MinMatch > _length) return;
            int h = Hash(_input, pos);
            previous[pos] = head[h];
            head[h] = pos;
        }

        void Compress(int chain)
        {
            var head = new int[0x8000];
            for (int i = 0; i < head.Length; i++) head[i] = -1;
            var previous = new int[_length];
            int pos = 0, blockStart = 0;
            while (pos < _length)
            {
                int length = LongestMatch(head, previous, pos, chain, out int distance);
                Insert(head, previous, pos);
                if (length > 0 && length < MaxMatch && pos + 1 < _length)
                {
                    // A lazy match: a longer one at the next byte takes this byte as a literal.
                    int next = LongestMatch(head, previous, pos + 1, chain, out int nextDistance);
                    if (next > length)
                    {
                        Item(_input[pos], 0);
                        pos++;
                        Insert(head, previous, pos);
                        length = next;
                        distance = nextDistance;
                    }
                }
                if (length > 0)
                {
                    Item(length, distance);
                    for (int i = 1; i < length; i++) Insert(head, previous, pos + i);
                    pos += length;
                }
                else
                {
                    Item(_input[pos], 0);
                    pos++;
                }
                if (_items >= BlockItems - 2)
                {
                    Block(blockStart, pos - blockStart, pos >= _length);
                    blockStart = pos;
                }
            }
            if (_items > 0 || blockStart < _length) Block(blockStart, pos - blockStart, true);
        }

        void Item(int lengthOrLiteral, int distance)
        {
            _lengths[_items] = lengthOrLiteral;
            _distances[_items] = distance;
            _items++;
        }

        static int LengthCode(int length)
        {
            for (int code = 28; code >= 0; code--)
                if (length >= DeflateTables.LengthBase(code)) return code;
            return 0;
        }

        static int DistanceCode(int distance)
        {
            for (int code = 29; code >= 0; code--)
                if (distance >= DeflateTables.DistanceBase(code)) return code;
            return 0;
        }

        /// <summary>A block of the items: the shortest of dynamic codes, fixed codes and stored bytes.</summary>
        void Block(int start, int n, bool last)
        {
            var literalFrequencies = new int[286];
            var distanceFrequencies = new int[30];
            for (int i = 0; i < _items; i++)
            {
                int literal = _distances[i] == 0 ? _lengths[i] : 257 + LengthCode(_lengths[i]);
                literalFrequencies[literal]++;
                if (_distances[i] == 0) continue;
                int distance = DistanceCode(_distances[i]);
                distanceFrequencies[distance]++;
            }
            literalFrequencies[256] = 1;
            var literalLengths = Huffman.Lengths(literalFrequencies, 15);
            var distanceLengths = Huffman.Lengths(distanceFrequencies, 15);
            // At least one distance code, as inflaters want one.
            bool anyDistance = false;
            for (int i = 0; i < 30; i++) anyDistance |= distanceLengths[i] > 0;
            if (!anyDistance) distanceLengths[0] = 1;
            int nlen = 286, ndist = 30;
            while (nlen > 257 && literalLengths[nlen - 1] == 0) nlen--;
            while (ndist > 1 && distanceLengths[ndist - 1] == 0) ndist--;
            // The code lengths run-length coded (16 repeats the last, 17 and 18 zeros), and their own code.
            var all = new int[nlen + ndist];
            for (int i = 0; i < nlen; i++) all[i] = literalLengths[i];
            for (int i = 0; i < ndist; i++) all[nlen + i] = distanceLengths[i];
            var runSymbols = new int[all.Length];
            var runExtras = new int[all.Length];
            int runs = RunLengths(all, runSymbols, runExtras);
            var codeFrequencies = new int[19];
            for (int i = 0; i < runs; i++)
            {
                int run = runSymbols[i];
                codeFrequencies[run]++;
            }
            var codeLengths = Huffman.Lengths(codeFrequencies, 7);
            int[] order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };
            int ncode = 19;
            while (ncode > 4 && codeLengths[order[ncode - 1]] == 0) ncode--;
            long dynamicBits = 3 + 5 + 5 + 4 + 3L * ncode;
            for (int i = 0; i < runs; i++) dynamicBits += codeLengths[runSymbols[i]] + (runSymbols[i] == 16 ? 2 : runSymbols[i] == 17 ? 3 : runSymbols[i] == 18 ? 7 : 0);
            long fixedBits = 3;
            var fixedLiterals = FixedLiteralLengths();
            for (int i = 0; i < _items; i++)
            {
                if (_distances[i] == 0)
                {
                    dynamicBits += literalLengths[_lengths[i]];
                    fixedBits += fixedLiterals[_lengths[i]];
                    continue;
                }
                int lengthCode = LengthCode(_lengths[i]), distanceCode = DistanceCode(_distances[i]);
                int extra = DeflateTables.LengthExtra(lengthCode) + DeflateTables.DistanceExtra(distanceCode);
                dynamicBits += literalLengths[257 + lengthCode] + distanceLengths[distanceCode] + extra;
                fixedBits += fixedLiterals[257 + lengthCode] + 5 + extra;
            }
            dynamicBits += literalLengths[256];
            fixedBits += fixedLiterals[256];
            long storedBits = 8L * (n + 5 * ((n + 65534) / 65535 + (n == 0 ? 1 : 0))) + 8;
            if (storedBits < dynamicBits && storedBits < fixedBits)
            {
                if (n == 0) Stored(start, 0, last);
                for (int s = 0; s < n; s += 65535)
                {
                    int count = n - s < 65535 ? n - s : 65535;
                    Stored(start + s, count, last && s + count >= n);
                }
            }
            else if (fixedBits <= dynamicBits)
            {
                var fixedDistances = new int[30];
                for (int i = 0; i < 30; i++) fixedDistances[i] = 5;
                WriteBits(last ? 1 : 0, 1);
                WriteBits(1, 2);
                Symbols(fixedLiterals, fixedDistances);
            }
            else
            {
                WriteBits(last ? 1 : 0, 1);
                WriteBits(2, 2);
                WriteBits(nlen - 257, 5);
                WriteBits(ndist - 1, 5);
                WriteBits(ncode - 4, 4);
                for (int i = 0; i < ncode; i++) WriteBits(codeLengths[order[i]], 3);
                var codeCodes = Huffman.Codes(codeLengths);
                for (int i = 0; i < runs; i++)
                {
                    int s = runSymbols[i];
                    WriteBits(codeCodes[s], codeLengths[s]);
                    if (s == 16) WriteBits(runExtras[i], 2);
                    else if (s == 17) WriteBits(runExtras[i], 3);
                    else if (s == 18) WriteBits(runExtras[i], 7);
                }
                Symbols(literalLengths, distanceLengths);
            }
            _items = 0;
        }

        static int[] FixedLiteralLengths()
        {
            var lengths = new int[288];
            for (int s = 0; s < 288; s++) lengths[s] = s < 144 ? 8 : s < 256 ? 9 : s < 280 ? 7 : 8;
            return lengths;
        }

        /// <summary>The items in the codes of the lengths given, then the end of the block.</summary>
        void Symbols(int[] literalLengths, int[] distanceLengths)
        {
            var literalCodes = Huffman.Codes(literalLengths);
            var distanceCodes = Huffman.Codes(distanceLengths);
            for (int i = 0; i < _items; i++)
            {
                if (_distances[i] == 0)
                {
                    WriteBits(literalCodes[_lengths[i]], literalLengths[_lengths[i]]);
                    continue;
                }
                int lengthCode = LengthCode(_lengths[i]), distanceCode = DistanceCode(_distances[i]);
                WriteBits(literalCodes[257 + lengthCode], literalLengths[257 + lengthCode]);
                WriteBits(_lengths[i] - DeflateTables.LengthBase(lengthCode), DeflateTables.LengthExtra(lengthCode));
                WriteBits(distanceCodes[distanceCode], distanceLengths[distanceCode]);
                WriteBits(_distances[i] - DeflateTables.DistanceBase(distanceCode), DeflateTables.DistanceExtra(distanceCode));
            }
            WriteBits(literalCodes[256], literalLengths[256]);
        }

        /// <summary>Code lengths run-length coded: the symbols (0-15, or 16, 17, 18 with their extra bits), how many.</summary>
        static int RunLengths(int[] lengths, int[] symbols, int[] extras)
        {
            int runs = 0, i = 0;
            while (i < lengths.Length)
            {
                int value = lengths[i], run = 1;
                while (i + run < lengths.Length && lengths[i + run] == value) run++;
                if (value == 0 && run >= 3)
                {
                    int take = run > 138 ? 138 : run;
                    symbols[runs] = take >= 11 ? 18 : 17;
                    extras[runs++] = take >= 11 ? take - 11 : take - 3;
                    i += take;
                    continue;
                }
                if (value != 0 && run >= 4)
                {
                    symbols[runs] = value;
                    extras[runs++] = 0;
                    int take = run - 1 > 6 ? 6 : run - 1;
                    symbols[runs] = 16;
                    extras[runs++] = take - 3;
                    i += 1 + take;
                    continue;
                }
                symbols[runs] = value;
                extras[runs++] = 0;
                i++;
            }
            return runs;
        }
    }

    /// <summary>Huffman code lengths of frequencies, no longer than a limit, and the canonical codes of lengths, bit-reversed as deflate writes them.</summary>
    static class Huffman
    {
        /// <summary>
        /// Each symbol's code length: a Huffman tree's depths, a used symbol at least 1; frequencies halved (a used one
        /// kept at least 1) until no length passes the limit.
        /// </summary>
        public static int[] Lengths(int[] frequencies, int limit)
        {
            int n = frequencies.Length;
            var weights = new int[n];
            for (int i = 0; i < n; i++) weights[i] = frequencies[i];
            while (true)
            {
                var lengths = Depths(weights);
                int max = 0;
                for (int i = 0; i < n; i++) if (lengths[i] > max) max = lengths[i];
                if (max <= limit) return lengths;
                for (int i = 0; i < n; i++)
                    if (weights[i] > 0) weights[i] = weights[i] / 2 > 0 ? weights[i] / 2 : 1;
            }
        }

        static int[] Depths(int[] weights)
        {
            int n = weights.Length;
            var lengths = new int[n];
            // Nodes: the leaves first, then the inner nodes the merging makes; each with a weight and a parent.
            var weight = new long[2 * n];
            var parent = new int[2 * n];
            var alive = new bool[2 * n];
            int nodes = 0, used = 0;
            for (int i = 0; i < n; i++)
            {
                weight[i] = weights[i];
                parent[i] = -1;
                alive[i] = weights[i] > 0;
                if (alive[i]) used++;
            }
            nodes = n;
            if (used == 0) return lengths;
            if (used == 1)
            {
                for (int i = 0; i < n; i++) if (alive[i]) lengths[i] = 1;
                return lengths;
            }
            for (int merged = 0; merged < used - 1; merged++)
            {
                int a = -1, b = -1;
                for (int i = 0; i < nodes; i++)
                {
                    if (!alive[i]) continue;
                    if (a < 0 || weight[i] < weight[a])
                    {
                        b = a;
                        a = i;
                    }
                    else if (b < 0 || weight[i] < weight[b]) b = i;
                }
                weight[nodes] = weight[a] + weight[b];
                parent[nodes] = -1;
                alive[nodes] = true;
                alive[a] = alive[b] = false;
                parent[a] = parent[b] = nodes;
                nodes++;
            }
            for (int i = 0; i < n; i++)
            {
                if (weights[i] == 0) continue;
                int depth = 0;
                for (int p = i; parent[p] >= 0; p = parent[p]) depth++;
                lengths[i] = depth;
            }
            return lengths;
        }

        /// <summary>The canonical code of each length (RFC 1951, 3.2.2), its bits reversed, since deflate writes a code from its first bit.</summary>
        public static int[] Codes(int[] lengths)
        {
            var count = new int[16];
            for (int i = 0; i < lengths.Length; i++)
            {
                int len = lengths[i];
                count[len]++;
            }
            count[0] = 0;
            var next = new int[16];
            int code = 0;
            for (int bits = 1; bits <= 15; bits++)
            {
                code = (code + count[bits - 1]) << 1;
                next[bits] = code;
            }
            var codes = new int[lengths.Length];
            for (int i = 0; i < lengths.Length; i++)
            {
                int len = lengths[i];
                if (len == 0) continue;
                int c = next[len]++, reversed = 0;
                for (int b = 0; b < len; b++)
                {
                    reversed = reversed << 1 | c & 1;
                    c >>= 1;
                }
                codes[i] = reversed;
            }
            return codes;
        }
    }
}
