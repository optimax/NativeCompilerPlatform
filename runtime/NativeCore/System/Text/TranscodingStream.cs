// Encoding.CreateTranscodingStream's stream in the native core (TO-DO "Native C#: The Surface Report's Rest"), as .NET's
// TranscodingStream: what is read from the inner stream is decoded in its encoding and encoded in this one, what is written
// to this one is decoded in this one's and encoded in the inner's; neither writes a preamble nor skips one, a byte order
// mark being a char like any other. A char that a write ends in before it is complete waits for the next write, and for
// Dispose, which flushes it to the inner stream (U+FFFD's encoding where it stays incomplete) and disposes that unless
// leaveOpen; Flush only flushes the inner stream, as .NET's. It cannot seek.
#nullable enable
namespace NativeCore
{
    using System;
    using System.IO;
    using System.Text;

    sealed class TranscodingStream : Stream
    {
        const int ChunkSize = 4096;
        Stream? _innerStream;
        readonly Encoding _innerEncoding, _thisEncoding;
        readonly bool _leaveOpen;
        Decoder? _innerDecoder, _thisDecoder;
        Encoder? _innerEncoder, _thisEncoder;
        byte[]? _readBuffer;
        int _readOffset, _readCount;
        bool _readEnded;

        internal TranscodingStream(Stream innerStream, Encoding innerEncoding, Encoding thisEncoding, bool leaveOpen)
        {
            _innerStream = innerStream;
            _innerEncoding = innerEncoding;
            _thisEncoding = thisEncoding;
            _leaveOpen = leaveOpen;
        }

        /// <summary>The decoders and encoders the stream made go with it; the inner stream is its owner's.</summary>
        ~TranscodingStream()
        {
            if (_innerDecoder != null) Object.Free(_innerDecoder);
            if (_thisDecoder != null) Object.Free(_thisDecoder);
            if (_innerEncoder != null) Object.Free(_innerEncoder);
            if (_thisEncoder != null) Object.Free(_thisEncoder);
        }

        public override bool CanRead => _innerStream != null && _innerStream.CanRead;

        public override bool CanWrite => _innerStream != null && _innerStream.CanWrite;

        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException("Stream does not support seeking.");

        public override long Position
        {
            get => throw new NotSupportedException("Stream does not support seeking.");
            set => throw new NotSupportedException("Stream does not support seeking.");
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("Stream does not support seeking.");

        public override void SetLength(long value) => throw new NotSupportedException("Stream does not support seeking.");

        Stream Inner => _innerStream ?? throw new ObjectDisposedException("TranscodingStream", "Cannot access a closed Stream.");

        public override void Flush() => Inner.Flush();

        /// <summary>Bytes in this encoding: those of a chunk of the inner stream read and transcoded, until its end.</summary>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            var inner = Inner;
            if (!inner.CanRead) throw new NotSupportedException("Stream does not support reading.");
            _innerDecoder ??= _innerEncoding.GetDecoder();
            _thisEncoder ??= _thisEncoding.GetEncoder();
            if (count == 0) return 0;
            while (_readCount == 0 && !_readEnded)
            {
                var raw = new byte[ChunkSize];
                int read = inner.Read(raw, 0, raw.Length);
                bool end = read == 0;
                var chars = new char[_innerDecoder.GetCharCount(raw, 0, read, end)];
                int charCount = _innerDecoder.GetChars(raw, 0, read, chars, 0, end);
                _readBuffer = new byte[_thisEncoder.GetByteCount(chars, 0, charCount, end)];
                _readCount = _thisEncoder.GetBytes(chars, 0, charCount, _readBuffer, 0, end);
                _readOffset = 0;
                _readEnded = end;
            }
            int given = count < _readCount ? count : _readCount;
            for (int i = 0; i < given; i++) buffer[offset + i] = _readBuffer![_readOffset + i];
            _readOffset += given;
            _readCount -= given;
            return given;
        }

        /// <summary>The bytes decoded in this encoding and written to the inner stream in its own at once.</summary>
        public override void Write(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            var inner = Inner;
            if (!inner.CanWrite) throw new NotSupportedException("Stream does not support writing.");
            _thisDecoder ??= _thisEncoding.GetDecoder();
            _innerEncoder ??= _innerEncoding.GetEncoder();
            if (count == 0) return;
            Transcode(inner, buffer, offset, count, false);
        }

        void Transcode(Stream inner, byte[] buffer, int offset, int count, bool flush)
        {
            var chars = new char[_thisDecoder!.GetCharCount(buffer, offset, count, flush)];
            int charCount = _thisDecoder.GetChars(buffer, offset, count, chars, 0, flush);
            var bytes = new byte[_innerEncoder!.GetByteCount(chars, 0, charCount, flush)];
            int byteCount = _innerEncoder.GetBytes(chars, 0, charCount, bytes, 0, flush);
            if (byteCount > 0) inner.Write(bytes, 0, byteCount);
        }

        /// <summary>What writes left incomplete flushed to the inner stream, which is then disposed unless left open.</summary>
        protected override void Dispose(bool disposing)
        {
            var inner = _innerStream;
            if (inner == null) return;
            if (_thisDecoder != null) Transcode(inner, new byte[0], 0, 0, true);
            _innerStream = null;
            if (!_leaveOpen) inner.Dispose();
        }
    }
}
