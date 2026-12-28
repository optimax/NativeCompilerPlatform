// System.IO.BufferedStream in the native core (TO-DO "Native C#: BinaryReader's Rest, BinaryWriter, BufferedStream and RandomAccess"):
// .NET 10's, measured on the CLR. A buffer over any stream, filled by one read of its size and written out when full; what it reads
// ahead given back by Seek before a write, or by Flush; a write that fits in two buffers buffered, a larger one written with what the
// buffer holds in one write of up to 81,920 bytes, else in two. Its asynchronous members run one at a time and in order, as .NET's
// semaphore lets them in: one the buffer satisfies while none runs completes at once, the others run on a thread of the pool that waits
// for each of the stream's calls, after the one before; the stream sees the calls .NET's makes.
#nullable enable

namespace System.IO
{
    using System.Threading;
    using System.Threading.Tasks;

    public sealed class BufferedStream : Stream
    {
        // The largest piece a write of the buffer's contents and the caller's goes out in at once (.NET's, below its large object heap).
        const int MaxShadowBufferSize = 81920;
        const int DefaultBufferSize = 4096;

        Stream? _stream;
        byte[]? _buffer;
        readonly int _bufferSize;
        int _readPos;
        int _readLen;
        int _writePos;
        // The task of the last read the buffer satisfied at once, given again for the same count (.NET's LastSyncCompletedReadTask).
        Task<int>? _lastSyncCompletedReadTask;
        // The lock of the asynchronous members, .NET's semaphore: the release of the last operation to take it, a task that completes
        // when it lets the next one in; null before the first.
        Task? _lastAsync;

        public BufferedStream(Stream stream) : this(stream, DefaultBufferSize) { }

        /// <summary>.NET's: the stream, then the size, then a closed stream (neither readable nor writable) refused; the buffer made when first used.</summary>
        public BufferedStream(Stream stream, int bufferSize)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (bufferSize <= 0) throw new ArgumentOutOfRangeException(nameof(bufferSize), "'bufferSize' must be greater than zero.");
            _stream = stream;
            _bufferSize = bufferSize;
            if (!stream.CanRead && !stream.CanWrite) throw Closed();
        }

        static ObjectDisposedException Closed() => new ObjectDisposedException(null, "Cannot access a closed Stream.");

        void EnsureNotClosed()
        {
            if (_stream == null) throw Closed();
        }

        void EnsureCanSeek()
        {
            if (!_stream!.CanSeek) throw new NotSupportedException("Stream does not support seeking.");
        }

        void EnsureCanRead()
        {
            if (!_stream!.CanRead) throw new NotSupportedException("Stream does not support reading.");
        }

        void EnsureCanWrite()
        {
            if (!_stream!.CanWrite) throw new NotSupportedException("Stream does not support writing.");
        }

        /// <summary>The buffer doubled, at most to 81,920 bytes, for a write of its contents and the caller's at once, keeping what it holds.</summary>
        void EnsureShadowBufferAllocated()
        {
            if (_buffer!.Length != _bufferSize || _bufferSize >= MaxShadowBufferSize) return;
            var shadow = new byte[Math.Min(_bufferSize + _bufferSize, MaxShadowBufferSize)];
            Array.Copy(_buffer, 0, shadow, 0, _writePos);
            _buffer = shadow;
        }

        void EnsureBufferAllocated()
        {
            if (_buffer == null) _buffer = new byte[_bufferSize];
        }

        /// <summary>The stream it buffers; null once disposed, as .NET's.</summary>
        public Stream UnderlyingStream => _stream!;

        public int BufferSize => _bufferSize;

        public override bool CanRead => _stream != null && _stream.CanRead;

        public override bool CanWrite => _stream != null && _stream.CanWrite;

        public override bool CanSeek => _stream != null && _stream.CanSeek;

        /// <summary>The stream's, what the buffer holds to write written first (with the stream's Flush).</summary>
        public override long Length
        {
            get
            {
                EnsureNotClosed();
                if (_writePos > 0) FlushWrite();
                return _stream!.Length;
            }
        }

        /// <summary>The stream's position, less what the buffer read ahead, plus what it holds to write; set by Seek.</summary>
        public override long Position
        {
            get
            {
                EnsureNotClosed();
                EnsureCanSeek();
                return _stream!.Position + (_readPos - _readLen + _writePos);
            }
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.");
                Seek(value, SeekOrigin.Begin);
            }
        }

        /// <summary>Flushed, then the stream disposed, even where flushing threw; the stream and the buffer let go of.</summary>
        protected override void Dispose(bool disposing)
        {
            try
            {
                var stream = _stream;
                if (disposing && stream != null)
                {
                    try
                    {
                        Flush();
                    }
                    finally
                    {
                        stream.Dispose();
                    }
                }
            }
            finally
            {
                _stream = null;
                _buffer = null;
                _writePos = 0;
                base.Dispose(disposing);
            }
        }

        /// <summary>
        /// .NET's: FlushAsync, then the stream's DisposeAsync even where it failed, the stream and the buffer let go of after both; what
        /// they throw in the task, DisposeAsync's in place of FlushAsync's.
        /// </summary>
        public override ValueTask DisposeAsync()
        {
            var stream = _stream;
            if (stream == null)
            {
                _buffer = null;
                _writePos = 0;
                return default;
            }
            var promise = new Task<int>(Task.WaitingForActivation, TaskCreationOptions.None, null);
            var flush = FlushAsync();
            flush.AddContinuation(() =>
            {
                Task disposing;
                try
                {
                    disposing = stream.DisposeAsync().AsTask();
                }
                catch (Exception e)
                {
                    disposing = Task.FromException(e);
                }
                disposing.AddContinuation(() => Disposed(flush, disposing, promise), onPool: false);
            }, onPool: false);
            return new ValueTask(promise);
        }

        void Disposed(Task flush, Task disposing, Task<int> promise)
        {
            _stream = null;
            _buffer = null;
            _writePos = 0;
            try
            {
                try
                {
                    flush.GetAwaiter().GetResult();
                }
                finally
                {
                    disposing.GetAwaiter().GetResult();
                }
            }
            catch (OperationCanceledException e)
            {
                promise.TrySetCanceled(e.CancellationToken, null);
                return;
            }
            catch (Exception e)
            {
                promise.TrySetException(e);
                return;
            }
            promise.TrySetResult(0);
        }

        /// <summary>
        /// .NET 10's: what it holds to write written and the stream flushed; what it read ahead given back by Seek where the stream seeks
        /// (else kept), and the stream flushed where it writes; with nothing buffered, the stream flushed where it writes.
        /// </summary>
        public override void Flush()
        {
            EnsureNotClosed();
            var stream = _stream!;
            if (_writePos > 0)
            {
                FlushWrite();
                return;
            }
            if (_readPos < _readLen)
            {
                if (stream.CanSeek) FlushRead();
                if (stream.CanWrite) stream.Flush();
                return;
            }
            if (stream.CanWrite) stream.Flush();
            _writePos = _readPos = _readLen = 0;
        }

        /// <summary>.NET's: canceled first where the token is, then the stream open, then under the lock as Flush, by the stream's async members.</summary>
        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            EnsureNotClosed();
            var release = LockRelease();
            return Locked(Lock(release), release, () =>
            {
                var stream = _stream!;
                if (_writePos > 0)
                {
                    FlushWriteWaiting(cancellationToken);
                    return 0;
                }
                if (_readPos < _readLen)
                {
                    if (stream.CanSeek) FlushRead();
                    if (stream.CanWrite) stream.FlushAsync(cancellationToken).GetAwaiter().GetResult();
                    return 0;
                }
                if (stream.CanWrite) stream.FlushAsync(cancellationToken).GetAwaiter().GetResult();
                return 0;
            }, cancellationToken);
        }

        /// <summary>What the buffer read ahead given back to the stream by a Seek from where it is.</summary>
        void FlushRead()
        {
            if (_readPos - _readLen != 0) _stream!.Seek(_readPos - _readLen, SeekOrigin.Current);
            _readPos = 0;
            _readLen = 0;
        }

        /// <summary>Before a write: what it read ahead given back, a stream that cannot seek .NET's NotSupportedException.</summary>
        void ClearReadBufferBeforeWrite()
        {
            if (_readPos == _readLen)
            {
                _readPos = _readLen = 0;
                return;
            }
            if (!_stream!.CanSeek)
                throw new NotSupportedException("Cannot write to a BufferedStream while the read buffer is not empty if the underlying stream is not seekable. Ensure that the stream underlying this BufferedStream can seek or avoid interleaving read and write operations on this BufferedStream.");
            FlushRead();
        }

        /// <summary>What it holds to write written, then the stream flushed, as .NET's has always flushed it.</summary>
        void FlushWrite()
        {
            _stream!.Write(_buffer!, 0, _writePos);
            _writePos = 0;
            _stream.Flush();
        }

        /// <summary>FlushWrite by the stream's WriteAsync and FlushAsync, each waited for (.NET's FlushWriteAsync).</summary>
        void FlushWriteWaiting(CancellationToken cancellationToken)
        {
            var stream = _stream!;
            stream.WriteAsync(new ReadOnlyMemory<byte>(_buffer, 0, _writePos), cancellationToken).AsTask().GetAwaiter().GetResult();
            _writePos = 0;
            stream.FlushAsync(cancellationToken).GetAwaiter().GetResult();
        }

        int ReadFromBuffer(byte[] buffer, int offset, int count)
        {
            int readBytes = _readLen - _readPos;
            if (readBytes == 0) return 0;
            if (readBytes > count) readBytes = count;
            Array.Copy(_buffer!, _readPos, buffer, offset, readBytes);
            _readPos += readBytes;
            return readBytes;
        }

        int ReadFromBuffer(Span<byte> destination)
        {
            int readBytes = Math.Min(_readLen - _readPos, destination.Length);
            if (readBytes > 0)
            {
                new ReadOnlySpan<byte>(_buffer, _readPos, readBytes).CopyTo(destination);
                _readPos += readBytes;
            }
            return readBytes;
        }

        /// <summary>
        /// .NET's: checked; from the buffer, and where it has fewer, one read more: what it holds to write written first, then a count of
        /// the buffer's size or more read straight in, a smaller one through the buffer filled by one read.
        /// </summary>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureNotClosed();
            EnsureCanRead();
            int bytesFromBuffer = ReadFromBuffer(buffer, offset, count);
            if (bytesFromBuffer == count) return bytesFromBuffer;
            int alreadySatisfied = bytesFromBuffer;
            if (bytesFromBuffer > 0)
            {
                count -= bytesFromBuffer;
                offset += bytesFromBuffer;
            }
            _readPos = _readLen = 0;
            if (_writePos > 0) FlushWrite();
            if (count >= _bufferSize) return _stream!.Read(buffer, offset, count) + alreadySatisfied;
            EnsureBufferAllocated();
            _readLen = _stream!.Read(_buffer!, 0, _bufferSize);
            bytesFromBuffer = ReadFromBuffer(buffer, offset, count);
            return bytesFromBuffer + alreadySatisfied;
        }

        /// <summary>As Read of an array; a span of the buffer's size or more read straight in by the stream's Read of a span.</summary>
        public override int Read(Span<byte> destination)
        {
            EnsureNotClosed();
            EnsureCanRead();
            int bytesFromBuffer = ReadFromBuffer(destination);
            if (bytesFromBuffer == destination.Length) return bytesFromBuffer;
            if (bytesFromBuffer > 0) destination = destination.Slice(bytesFromBuffer);
            _readPos = _readLen = 0;
            if (_writePos > 0) FlushWrite();
            if (destination.Length >= _bufferSize) return _stream!.Read(destination) + bytesFromBuffer;
            EnsureBufferAllocated();
            _readLen = _stream!.Read(_buffer!, 0, _bufferSize);
            return ReadFromBuffer(destination) + bytesFromBuffer;
        }

        /// <summary>From the buffer while it has bytes, even once disposed, as .NET's; else the buffer filled by one read.</summary>
        public override int ReadByte()
        {
            if (_readPos != _readLen) return _buffer![_readPos++];
            return ReadByteSlow();
        }

        int ReadByteSlow()
        {
            EnsureNotClosed();
            EnsureCanRead();
            if (_writePos > 0) FlushWrite();
            EnsureBufferAllocated();
            _readLen = _stream!.Read(_buffer!, 0, _bufferSize);
            _readPos = 0;
            if (_readLen == 0) return -1;
            return _buffer![_readPos++];
        }

        void WriteToBuffer(byte[] buffer, ref int offset, ref int count)
        {
            int bytesToWrite = Math.Min(_bufferSize - _writePos, count);
            if (bytesToWrite <= 0) return;
            EnsureBufferAllocated();
            Array.Copy(buffer, offset, _buffer!, _writePos, bytesToWrite);
            _writePos += bytesToWrite;
            count -= bytesToWrite;
            offset += bytesToWrite;
        }

        int WriteToBuffer(ReadOnlySpan<byte> buffer)
        {
            int bytesToWrite = Math.Min(_bufferSize - _writePos, buffer.Length);
            if (bytesToWrite > 0)
            {
                EnsureBufferAllocated();
                buffer.Slice(0, bytesToWrite).CopyTo(new Span<byte>(_buffer, _writePos, bytesToWrite));
                _writePos += bytesToWrite;
            }
            return bytesToWrite;
        }

        /// <summary>
        /// .NET's: checked; what it read ahead given back; a write that, with what the buffer holds, fits in less than two buffers goes
        /// into the buffer (written out when full); a larger one is written with what the buffer holds in one write where both fit in two
        /// buffers and 81,920 bytes, else after it.
        /// </summary>
        public override void Write(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureNotClosed();
            EnsureCanWrite();
            if (_writePos == 0) ClearReadBufferBeforeWrite();
            int totalUserBytes;
            bool useBuffer;
            checked
            {
                totalUserBytes = _writePos + count;
                useBuffer = totalUserBytes + count < _bufferSize + _bufferSize;
            }
            var stream = _stream!;
            if (useBuffer)
            {
                WriteToBuffer(buffer, ref offset, ref count);
                if (_writePos < _bufferSize) return;
                stream.Write(_buffer!, 0, _writePos);
                _writePos = 0;
                WriteToBuffer(buffer, ref offset, ref count);
            }
            else
            {
                if (_writePos > 0)
                {
                    if (totalUserBytes <= _bufferSize + _bufferSize && totalUserBytes <= MaxShadowBufferSize)
                    {
                        EnsureShadowBufferAllocated();
                        Array.Copy(buffer, offset, _buffer!, _writePos, count);
                        stream.Write(_buffer!, 0, totalUserBytes);
                        _writePos = 0;
                        return;
                    }
                    stream.Write(_buffer!, 0, _writePos);
                    _writePos = 0;
                }
                stream.Write(buffer, offset, count);
            }
        }

        /// <summary>As Write of an array; a span written past the buffer by the stream's Write of a span.</summary>
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            EnsureNotClosed();
            EnsureCanWrite();
            if (_writePos == 0) ClearReadBufferBeforeWrite();
            int totalUserBytes;
            bool useBuffer;
            checked
            {
                totalUserBytes = _writePos + buffer.Length;
                useBuffer = totalUserBytes + buffer.Length < _bufferSize + _bufferSize;
            }
            var stream = _stream!;
            if (useBuffer)
            {
                int bytesWritten = WriteToBuffer(buffer);
                if (_writePos < _bufferSize) return;
                buffer = buffer.Slice(bytesWritten);
                stream.Write(_buffer!, 0, _writePos);
                _writePos = 0;
                WriteToBuffer(buffer);
            }
            else
            {
                if (_writePos > 0)
                {
                    if (totalUserBytes <= _bufferSize + _bufferSize && totalUserBytes <= MaxShadowBufferSize)
                    {
                        EnsureShadowBufferAllocated();
                        buffer.CopyTo(new Span<byte>(_buffer, _writePos, buffer.Length));
                        stream.Write(_buffer!, 0, totalUserBytes);
                        _writePos = 0;
                        return;
                    }
                    stream.Write(_buffer!, 0, _writePos);
                    _writePos = 0;
                }
                stream.Write(buffer);
            }
        }

        /// <summary>Into the buffer; .NET 10's writes what the buffer holds (without a Flush) when it is one byte from full.</summary>
        public override void WriteByte(byte value)
        {
            if (_writePos > 0 && _writePos < _bufferSize - 1) _buffer![_writePos++] = value;
            else WriteByteSlow(value);
        }

        void WriteByteSlow(byte value)
        {
            EnsureNotClosed();
            if (_writePos == 0)
            {
                EnsureCanWrite();
                ClearReadBufferBeforeWrite();
                EnsureBufferAllocated();
            }
            if (_writePos >= _bufferSize - 1)
            {
                _stream!.Write(_buffer!, 0, _writePos);
                _writePos = 0;
            }
            _buffer![_writePos++] = value;
        }

        /// <summary>
        /// .NET's: what it holds to write written (and flushed), then the stream's Seek; else, from where it is, less what it read ahead,
        /// and where the place is in the buffer, the buffer kept and the stream sought back past it.
        /// </summary>
        public override long Seek(long offset, SeekOrigin origin)
        {
            EnsureNotClosed();
            EnsureCanSeek();
            var stream = _stream!;
            if (_writePos > 0)
            {
                FlushWrite();
                return stream.Seek(offset, origin);
            }
            if (_readLen - _readPos > 0 && origin == SeekOrigin.Current) offset -= _readLen - _readPos;
            long oldPos = Position;
            long newPos = stream.Seek(offset, origin);
            long readPosDelta = newPos - (oldPos - _readPos);
            if (0 <= readPosDelta && readPosDelta < _readLen)
            {
                _readPos = (int)readPosDelta;
                stream.Seek(_readLen - _readPos, SeekOrigin.Current);
            }
            else
            {
                _readPos = _readLen = 0;
            }
            return newPos;
        }

        /// <summary>.NET's: the value, then the stream open, seekable and writable, then Flush and the stream's SetLength.</summary>
        public override void SetLength(long value)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.");
            EnsureNotClosed();
            EnsureCanSeek();
            EnsureCanWrite();
            Flush();
            _stream!.SetLength(value);
        }

        /// <summary>.NET's: checked; what it read ahead written to the destination, or what it holds to write written, then the stream's CopyTo.</summary>
        public override void CopyTo(Stream destination, int bufferSize)
        {
            ValidateCopyToArguments(destination, bufferSize);
            EnsureNotClosed();
            EnsureCanRead();
            int readBytes = _readLen - _readPos;
            if (readBytes > 0)
            {
                destination.Write(_buffer!, _readPos, readBytes);
                _readPos = _readLen = 0;
            }
            else if (_writePos > 0)
            {
                FlushWrite();
            }
            _stream!.CopyTo(destination, bufferSize);
        }

        // ----- Asynchronous members, one at a time behind the lock, as .NET's semaphore -----

        /// <summary>
        /// The release of an operation's hold on the lock: a promise completed when it lets the next one in. It and an operation's task
        /// are counted, held by the stream's last release and the operation's closures until they are done, so freed with their last
        /// references, as FileIO.Start's task (TO-DO "Native C#: The Leaked Tasks of Synchronous Handles' Async Paths": both were
        /// TaskCompletionSources' tasks, and nothing freed the sources, or the tasks with them).
        /// </summary>
        static Task LockRelease() => new Task(Task.WaitingForActivation, TaskCreationOptions.None, null);

        /// <summary>
        /// Takes the lock for an operation whose release is given: null where it was free (taken at once), else the release of the
        /// operation before, after which this one runs, as .NET's semaphore lets its waiters in, in order.
        /// </summary>
        Task? Lock(Task release)
        {
            var previous = Interlocked.Exchange(ref _lastAsync, release);
            return previous != null && !previous.IsCompleted ? previous : null;
        }

        /// <summary>
        /// An operation's body under the lock, on a thread of the pool: at once where the lock was taken free (wait null), else once the
        /// operation before has released it, canceled then where the token is, as .NET's wait for the semaphore is canceled (here when it
        /// would run, not while it waits). The lock is released before the task completes, as .NET's finally releases the semaphore
        /// before its async method's task completes; what the body throws faults the task, an OperationCanceledException cancels it.
        /// </summary>
        Task<int> Locked(Task? wait, Task release, Func<int> body, CancellationToken cancellationToken)
        {
            var promise = new Task<int>(Task.WaitingForActivation, TaskCreationOptions.None, null);
            Action run = () =>
            {
                if (wait != null && cancellationToken.IsCancellationRequested)
                {
                    release.TrySetCompleted();
                    promise.TrySetCanceled(cancellationToken, null);
                    return;
                }
                int result;
                try
                {
                    result = body();
                }
                catch (OperationCanceledException e)
                {
                    release.TrySetCompleted();
                    promise.TrySetCanceled(e.CancellationToken, null);
                    return;
                }
                catch (Exception e)
                {
                    release.TrySetCompleted();
                    promise.TrySetException(e);
                    return;
                }
                release.TrySetCompleted();
                promise.TrySetResult(result);
            };
            if (wait == null) NativeCore.Pool.Queue(run);
            else wait.AddContinuation(Queuing(run), onPool: false);
            return promise;
        }

        /// <summary>
        /// The continuation that queues an operation's body once the operation before has released the lock, made here so that it is
        /// a closure of its own: a lambda of Locked capturing run would keep run in the closure run's delegate holds, a cycle no count
        /// frees, which kept every locked operation's closures, task and release alive (TO-DO "Native C#: The Leaked Tasks of
        /// Synchronous Handles' Async Paths").
        /// </summary>
        static Action Queuing(Action run) => () => NativeCore.Pool.Queue(run);

        Task<int> LastSyncCompletedReadTask(int value)
        {
            var task = _lastSyncCompletedReadTask;
            if (task != null && task.Result == value) return task;
            task = Task.FromResult(value);
            _lastSyncCompletedReadTask = task;
            return task;
        }

        /// <summary>
        /// .NET's: checked, canceled first where the token is, then the stream open and readable; where the lock is free and the buffer
        /// has the count, a completed task (the last one again for the same count), else the rest read under the lock.
        /// </summary>
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            EnsureNotClosed();
            EnsureCanRead();
            int bytesFromBuffer = 0;
            var release = LockRelease();
            var wait = Lock(release);
            if (wait == null)
            {
                try
                {
                    bytesFromBuffer = ReadFromBuffer(buffer, offset, count);
                }
                catch (Exception e)
                {
                    release.TrySetCompleted();
                    return Task.FromException<int>(e);
                }
                if (bytesFromBuffer == count)
                {
                    release.TrySetCompleted();
                    return LastSyncCompletedReadTask(bytesFromBuffer);
                }
            }
            return ReadFromUnderlyingStreamAsync(new Memory<byte>(buffer, offset + bytesFromBuffer, count - bytesFromBuffer), cancellationToken, bytesFromBuffer, wait, release);
        }

        /// <summary>As ReadAsync of an array: memory the buffer fills while the lock is free read at once, without a task.</summary>
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
            EnsureNotClosed();
            EnsureCanRead();
            int bytesFromBuffer = 0;
            var release = LockRelease();
            var wait = Lock(release);
            if (wait == null)
            {
                bool completeSynchronously = true;
                try
                {
                    bytesFromBuffer = ReadFromBuffer(buffer.Span);
                    completeSynchronously = bytesFromBuffer == buffer.Length;
                    if (completeSynchronously) return new ValueTask<int>(bytesFromBuffer);
                }
                finally
                {
                    if (completeSynchronously) release.TrySetCompleted();
                }
            }
            return new ValueTask<int>(ReadFromUnderlyingStreamAsync(buffer.Slice(bytesFromBuffer), cancellationToken, bytesFromBuffer, wait, release));
        }

        /// <summary>
        /// .NET's ReadFromUnderlyingStreamAsync, under the lock: the buffer read again, then what it holds to write written, then memory
        /// of the buffer's size or more read straight in by the stream's ReadAsync, a smaller one through the buffer filled by one.
        /// </summary>
        Task<int> ReadFromUnderlyingStreamAsync(Memory<byte> buffer, CancellationToken cancellationToken, int bytesAlreadySatisfied, Task? wait, Task release)
        {
            return Locked(wait, release, () =>
            {
                var stream = _stream!;
                var rest = buffer;
                int satisfied = bytesAlreadySatisfied;
                int bytesFromBuffer = ReadFromBuffer(rest.Span);
                if (bytesFromBuffer == rest.Length) return satisfied + bytesFromBuffer;
                if (bytesFromBuffer > 0)
                {
                    rest = rest.Slice(bytesFromBuffer);
                    satisfied += bytesFromBuffer;
                }
                _readPos = _readLen = 0;
                if (_writePos > 0) FlushWriteWaiting(cancellationToken);
                if (rest.Length >= _bufferSize) return satisfied + stream.ReadAsync(rest, cancellationToken).AsTask().GetAwaiter().GetResult();
                EnsureBufferAllocated();
                _readLen = stream.ReadAsync(new Memory<byte>(_buffer, 0, _bufferSize), cancellationToken).AsTask().GetAwaiter().GetResult();
                return satisfied + ReadFromBuffer(rest.Span);
            }, cancellationToken);
        }

        /// <summary>.NET's: checked, then as WriteAsync of memory.</summary>
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            return WriteAsync(new ReadOnlyMemory<byte>(buffer, offset, count), cancellationToken).AsTask();
        }

        // ----- The asynchronous programming model, as .NET's: the async members as an IAsyncResult (TaskToAsyncResult) -----

        public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state) =>
            TaskToAsyncResult.Begin(ReadAsync(buffer, offset, count, CancellationToken.None), callback, state);

        public override int EndRead(IAsyncResult asyncResult) => TaskToAsyncResult.End<int>(asyncResult);

        public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state) =>
            TaskToAsyncResult.Begin(WriteAsync(buffer, offset, count, CancellationToken.None), callback, state);

        public override void EndWrite(IAsyncResult asyncResult) => TaskToAsyncResult.End(asyncResult);

        /// <summary>
        /// .NET's: canceled first where the token is, then the stream open and writable; where the lock is free, what it read ahead given
        /// back, and memory that fits in the buffer's room (less than all of it) buffered at once; else written under the lock as Write.
        /// </summary>
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled(cancellationToken);
            EnsureNotClosed();
            EnsureCanWrite();
            var release = LockRelease();
            var wait = Lock(release);
            if (wait == null)
            {
                bool completeSynchronously = true;
                try
                {
                    if (_writePos == 0) ClearReadBufferBeforeWrite();
                    completeSynchronously = buffer.Length < _bufferSize - _writePos;
                    if (completeSynchronously)
                    {
                        WriteToBuffer(buffer.Span);
                        return default;
                    }
                }
                finally
                {
                    if (completeSynchronously) release.TrySetCompleted();
                }
            }
            return new ValueTask(WriteToUnderlyingStreamAsync(buffer, cancellationToken, wait, release));
        }

        /// <summary>.NET's WriteToUnderlyingStreamAsync, under the lock: Write's algorithm by the stream's WriteAsync, each waited for.</summary>
        Task WriteToUnderlyingStreamAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken, Task? wait, Task release)
        {
            return Locked(wait, release, () =>
            {
                var stream = _stream!;
                var rest = buffer;
                if (_writePos == 0) ClearReadBufferBeforeWrite();
                int totalUserBytes;
                bool useBuffer;
                checked
                {
                    totalUserBytes = _writePos + rest.Length;
                    useBuffer = totalUserBytes + rest.Length < _bufferSize + _bufferSize;
                }
                if (useBuffer)
                {
                    rest = rest.Slice(WriteToBuffer(rest.Span));
                    if (_writePos < _bufferSize) return 0;
                    stream.WriteAsync(new ReadOnlyMemory<byte>(_buffer, 0, _writePos), cancellationToken).AsTask().GetAwaiter().GetResult();
                    _writePos = 0;
                    WriteToBuffer(rest.Span);
                    return 0;
                }
                if (_writePos > 0)
                {
                    if (totalUserBytes <= _bufferSize + _bufferSize && totalUserBytes <= MaxShadowBufferSize)
                    {
                        EnsureShadowBufferAllocated();
                        rest.Span.CopyTo(new Span<byte>(_buffer, _writePos, rest.Length));
                        stream.WriteAsync(new ReadOnlyMemory<byte>(_buffer, 0, totalUserBytes), cancellationToken).AsTask().GetAwaiter().GetResult();
                        _writePos = 0;
                        return 0;
                    }
                    stream.WriteAsync(new ReadOnlyMemory<byte>(_buffer, 0, _writePos), cancellationToken).AsTask().GetAwaiter().GetResult();
                    _writePos = 0;
                }
                stream.WriteAsync(rest, cancellationToken).AsTask().GetAwaiter().GetResult();
                return 0;
            }, cancellationToken);
        }

        /// <summary>
        /// .NET's: checked, the stream open and readable, then canceled where the token is; under the lock, what it read ahead written to
        /// the destination by its WriteAsync, or what it holds to write written, then the stream's CopyToAsync.
        /// </summary>
        public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
        {
            ValidateCopyToArguments(destination, bufferSize);
            EnsureNotClosed();
            EnsureCanRead();
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            var release = LockRelease();
            return Locked(Lock(release), release, () =>
            {
                int readBytes = _readLen - _readPos;
                if (readBytes > 0)
                {
                    destination.WriteAsync(new ReadOnlyMemory<byte>(_buffer, _readPos, readBytes), cancellationToken).AsTask().GetAwaiter().GetResult();
                    _readPos = _readLen = 0;
                }
                else if (_writePos > 0)
                {
                    FlushWriteWaiting(cancellationToken);
                }
                _stream!.CopyToAsync(destination, bufferSize, cancellationToken).GetAwaiter().GetResult();
                return 0;
            }, cancellationToken);
        }
    }
}
