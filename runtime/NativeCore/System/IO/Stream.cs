// .NET's streams in the native core (TO-DO "M6: Binder: Streams"), Stream and MemoryStream moved out of
// Utf8JsonWriter.cs: Stream with the members Roslyn's binder uses and overrides (CanRead, CanSeek, CanWrite, Length,
// Position, Read, Seek, SetLength, Write, ReadByte, WriteByte, the span overloads, WriteAsync, CopyTo, ReadExactly),
// MemoryStream over a growing array or a given one, FileStream over a file kernel32 opens, and UnmanagedMemoryStream
// over a pointer, with .NET's checks and messages. FileMode, FileAccess, FileShare and SeekOrigin are .NET's enums.
// The asynchronous members (TO-DO "Native C#: Stream's Async Members") are .NET's: Stream's defaults run Read and Write
// on the pool one at a time, MemoryStream's and UnmanagedMemoryStream's complete at once, FileStream's read and write at
// positions taken as they start. The rest (TO-DO "Native C#: Stream's Remaining Members") is .NET's too: the Begin and End
// methods (a ReadWriteTask, or TaskToAsyncResult), CopyTo(Stream, int), Synchronized, the timeouts, FileStream's Flush(bool),
// Lock and Unlock, and UnmanagedMemoryStream's writing and SafeBuffer.
#nullable enable

namespace System.IO
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Win32.SafeHandles;
    public abstract class Stream : IDisposable, IAsyncDisposable
    {
        static Stream? s_null;
        // The last of its asynchronous reads and writes, after which the next one runs (Serialized), or null.
        Task? _lastAsync;

        /// <summary>A stream that reads nothing and drops what it is given, as .NET's Stream.Null (TO-DO "Native C#: Console's Terminal Members"); made when first read.</summary>
        public static Stream Null
        {
            get
            {
                if (s_null == null) { long outside = NativeCore.Lasting.Begin(); s_null = new NullStream(); NativeCore.Lasting.End(outside); }
                return s_null;
            }
        }

        sealed class NullStream : Stream
        {
            public override bool CanRead => true;
            public override bool CanSeek => true;
            public override bool CanWrite => true;
            public override long Length => 0;
            public override long Position { get => 0; set { } }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) => 0;
            public override long Seek(long offset, SeekOrigin origin) => 0;
            public override void SetLength(long value) { }
            public override void Write(byte[] buffer, int offset, int count) { }

            // .NET's: completed tasks, without checks (TO-DO "Native C#: Stream's Remaining Members"), and a copy of nothing.
            public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state) => TaskToAsyncResult.Begin(Task.FromResult(0), callback, state);
            public override int EndRead(IAsyncResult asyncResult) => TaskToAsyncResult.End<int>(asyncResult);
            public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state) => TaskToAsyncResult.Begin(Task.CompletedTask, callback, state);
            public override void EndWrite(IAsyncResult asyncResult) => TaskToAsyncResult.End(asyncResult);
            public override void CopyTo(Stream destination, int bufferSize) { }
        }

        /// <summary>
        /// .NET's SyncStream (Synchronized; TO-DO "Native C#: Stream's Remaining Members"): each member of the stream it wraps under a
        /// lock of that stream, its Can members and timeouts without; its Begin methods, where they are Stream's, wait for the stream's
        /// earlier operations without blocking (BeginReadWrite), as .NET's call BeginReadInternal with serializeAsynchronously.
        /// </summary>
        sealed class SyncStream : Stream
        {
            readonly Stream _stream;

            internal SyncStream(Stream stream) { _stream = stream; }

            public override bool CanRead => _stream.CanRead;
            public override bool CanWrite => _stream.CanWrite;
            public override bool CanSeek => _stream.CanSeek;
            public override bool CanTimeout => _stream.CanTimeout;

            public override long Length
            {
                get { lock (_stream) return _stream.Length; }
            }

            public override long Position
            {
                get { lock (_stream) return _stream.Position; }
                set { lock (_stream) _stream.Position = value; }
            }

            public override int ReadTimeout
            {
                get => _stream.ReadTimeout;
                set => _stream.ReadTimeout = value;
            }

            public override int WriteTimeout
            {
                get => _stream.WriteTimeout;
                set => _stream.WriteTimeout = value;
            }

            public override void Close()
            {
                lock (_stream)
                {
                    try
                    {
                        _stream.Close();
                    }
                    finally
                    {
                        base.Dispose(true);
                    }
                }
            }

            protected override void Dispose(bool disposing)
            {
                lock (_stream)
                {
                    try
                    {
                        if (disposing) _stream.Dispose();
                    }
                    finally
                    {
                        base.Dispose(disposing);
                    }
                }
            }

            public override ValueTask DisposeAsync()
            {
                lock (_stream) return _stream.DisposeAsync();
            }

            public override void Flush()
            {
                lock (_stream) _stream.Flush();
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                lock (_stream) return _stream.Read(buffer, offset, count);
            }

            public override int Read(Span<byte> buffer)
            {
                lock (_stream) return _stream.Read(buffer);
            }

            public override int ReadByte()
            {
                lock (_stream) return _stream.ReadByte();
            }

            public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state)
            {
                lock (_stream)
                {
                    t_serializeAsynchronously = true;
                    try
                    {
                        return _stream.BeginRead(buffer, offset, count, callback, state);
                    }
                    finally
                    {
                        t_serializeAsynchronously = false;
                    }
                }
            }

            public override int EndRead(IAsyncResult asyncResult)
            {
                if (asyncResult == null) throw new ArgumentNullException(nameof(asyncResult));
                lock (_stream) return _stream.EndRead(asyncResult);
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                lock (_stream) return _stream.Seek(offset, origin);
            }

            public override void SetLength(long value)
            {
                lock (_stream) _stream.SetLength(value);
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                lock (_stream) _stream.Write(buffer, offset, count);
            }

            public override void Write(ReadOnlySpan<byte> buffer)
            {
                lock (_stream) _stream.Write(buffer);
            }

            public override void WriteByte(byte value)
            {
                lock (_stream) _stream.WriteByte(value);
            }

            public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state)
            {
                lock (_stream)
                {
                    t_serializeAsynchronously = true;
                    try
                    {
                        return _stream.BeginWrite(buffer, offset, count, callback, state);
                    }
                    finally
                    {
                        t_serializeAsynchronously = false;
                    }
                }
            }

            public override void EndWrite(IAsyncResult asyncResult)
            {
                if (asyncResult == null) throw new ArgumentNullException(nameof(asyncResult));
                lock (_stream) _stream.EndWrite(asyncResult);
            }
        }

        /// <summary>.NET's: a stream whose members run one at a time under a lock of it; a synchronized stream itself.</summary>
        public static Stream Synchronized(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            return stream is SyncStream ? stream : new SyncStream(stream);
        }

        // ----- Timeouts: none, as .NET's default (TO-DO "Native C#: Stream's Remaining Members") -----

        public virtual bool CanTimeout => false;

        public virtual int ReadTimeout
        {
            get => throw new InvalidOperationException("Timeouts are not supported on this stream.");
            set => throw new InvalidOperationException("Timeouts are not supported on this stream.");
        }

        public virtual int WriteTimeout
        {
            get => throw new InvalidOperationException("Timeouts are not supported on this stream.");
            set => throw new InvalidOperationException("Timeouts are not supported on this stream.");
        }

        // ----- The asynchronous programming model (TO-DO "Native C#: Stream's Remaining Members") -----

        const string WrongAsyncResult = "Either the IAsyncResult object did not come from the corresponding async method on this type, or the End method was called multiple times with the same IAsyncResult.";

        // Set by SyncStream around its call of the stream's Begin method: Stream's then waits for the earlier operations without blocking.
        [ThreadStatic] static bool t_serializeAsynchronously;

        /// <summary>
        /// .NET's default: checked, then Read on a thread of the pool once the stream's earlier asynchronous reads and writes are done, a
        /// Begin method's once its End method was called (this one blocks until then, as .NET's waits for its semaphore); the callback is
        /// run when it completes.
        /// </summary>
        public virtual IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state)
        {
            bool serializeAsynchronously = t_serializeAsynchronously;
            t_serializeAsynchronously = false;
            ValidateBufferArguments(buffer, offset, count);
            return BeginReadWrite(true, buffer, offset, count, callback, state, serializeAsynchronously);
        }

        /// <summary>.NET's default: what Read returned, or what it threw; .NET's exceptions for an IAsyncResult that is not a read's of a Begin method.</summary>
        public virtual int EndRead(IAsyncResult asyncResult)
        {
            if (asyncResult == null) throw new ArgumentNullException(nameof(asyncResult));
            var task = asyncResult as ReadWriteTask;
            if (task == null) throw new ArgumentException(WrongAsyncResult);
            if (task.EndCalled) throw new InvalidOperationException(WrongAsyncResult);
            if (!task.IsRead) throw new ArgumentException(WrongAsyncResult);
            try
            {
                return task.GetAwaiter().GetResult();
            }
            finally
            {
                EndTracking(task);
            }
        }

        public virtual IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state)
        {
            bool serializeAsynchronously = t_serializeAsynchronously;
            t_serializeAsynchronously = false;
            ValidateBufferArguments(buffer, offset, count);
            return BeginReadWrite(false, buffer, offset, count, callback, state, serializeAsynchronously);
        }

        public virtual void EndWrite(IAsyncResult asyncResult)
        {
            if (asyncResult == null) throw new ArgumentNullException(nameof(asyncResult));
            var task = asyncResult as ReadWriteTask;
            if (task == null) throw new ArgumentException(WrongAsyncResult);
            if (task.EndCalled) throw new InvalidOperationException(WrongAsyncResult);
            if (task.IsRead) throw new ArgumentException(WrongAsyncResult);
            try
            {
                task.GetAwaiter().GetResult();
            }
            finally
            {
                EndTracking(task);
            }
        }

        /// <summary>
        /// .NET's BeginReadInternal and BeginWriteInternal: the stream readable or writable, then the task, which runs after the stream's
        /// last asynchronous operation, the stream's last until its End method is called (its Released task).
        /// </summary>
        IAsyncResult BeginReadWrite(bool isRead, byte[] buffer, int offset, int count, AsyncCallback? callback, object? state, bool serializeAsynchronously)
        {
            if (isRead && !CanRead) throw new NotSupportedException("Stream does not support reading.");
            if (!isRead && !CanWrite) throw new NotSupportedException("Stream does not support writing.");
            var task = new ReadWriteTask(this, isRead, buffer, offset, count, callback, state);
            var previous = Interlocked.Exchange(ref _lastAsync, task.Released);
            if (previous == null) task.Start();
            else if (serializeAsynchronously) previous.AddContinuation(() => task.Start(), onPool: false);
            else
            {
                previous.Completed(-1);
                task.Start();
            }
            return task;
        }

        /// <summary>
        /// .NET's FinishTrackingAsyncOperation: the operation ended, the stream's next one let run. Another stream's task releases this
        /// stream's semaphore in .NET: SemaphoreFullException where nothing holds it, NullReferenceException where it was never made.
        /// </summary>
        void EndTracking(ReadWriteTask task)
        {
            task.EndCalled = true;
            if (ReferenceEquals(task.Stream, this))
            {
                task.Released.TrySetCompleted();
                return;
            }
            var last = Volatile.Read(ref _lastAsync);
            if (last == null) throw new NullReferenceException();
            if (last.IsCompleted) throw new SemaphoreFullException();
        }

        public abstract bool CanRead { get; }

        public abstract bool CanSeek { get; }

        public abstract bool CanWrite { get; }

        public abstract long Length { get; }

        public abstract long Position { get; set; }

        public abstract void Flush();

        public abstract int Read(byte[] buffer, int offset, int count);

        public abstract long Seek(long offset, SeekOrigin origin);

        public abstract void SetLength(long value);

        public abstract void Write(byte[] buffer, int offset, int count);

        /// <summary>The next byte, or -1 at the end: through Read of one byte, as .NET's default does.</summary>
        public virtual int ReadByte()
        {
            var one = new byte[1];
            return Read(one, 0, 1) == 0 ? -1 : one[0];
        }

        public virtual void WriteByte(byte value)
        {
            var one = new byte[1];
            one[0] = value;
            Write(one, 0, 1);
        }

        /// <summary>Into a span: through an array of its length, as .NET's default does with a pooled one.</summary>
        public virtual int Read(Span<byte> buffer)
        {
            var bytes = new byte[buffer.Length];
            int read = Read(bytes, 0, bytes.Length);
            for (int i = 0; i < read; i++) buffer[i] = bytes[i];
            return read;
        }

        public virtual void Write(ReadOnlySpan<byte> buffer) => Write(buffer.ToArray(), 0, buffer.Length);

        // ----- Asynchronous members (TO-DO "Native C#: Stream's Async Members") -----

        public Task<int> ReadAsync(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count, CancellationToken.None);

        /// <summary>
        /// .NET's default: the arguments checked, canceled where the token is, else Read on a thread of the pool, after the stream's
        /// earlier asynchronous reads and writes, as .NET's BeginRead runs them one at a time and in order; what Read throws faults the task.
        /// </summary>
        public virtual Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            var task = new Task<int>(() => Read(buffer, offset, count), CancellationToken.None, TaskCreationOptions.DenyChildAttach);
            Serialized(task);
            return task;
        }

        /// <summary>Into the array a memory views, as .NET's default reads one (the core's memory of bytes views an array, or is empty).</summary>
        public virtual ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            MemoryMarshal.TryGetArray<byte>(buffer, out var segment);
            return new ValueTask<int>(ReadAsync(segment.Array ?? new byte[0], segment.Offset, segment.Count, cancellationToken));
        }

        public Task WriteAsync(byte[] buffer, int offset, int count) => WriteAsync(buffer, offset, count, CancellationToken.None);

        /// <summary>.NET's default: checked, canceled where the token is, else Write on the pool, after the earlier reads and writes (ReadAsync).</summary>
        public virtual Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            var task = new Task(() => Write(buffer, offset, count), CancellationToken.None, TaskCreationOptions.DenyChildAttach);
            Serialized(task);
            return task;
        }

        public virtual ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            MemoryMarshal.TryGetArray(buffer, out var segment);
            return new ValueTask(WriteAsync(segment.Array ?? new byte[0], segment.Offset, segment.Count, cancellationToken));
        }

        /// <summary>The task started once the stream's asynchronous read or write before it has ended, as .NET's semaphore orders them.</summary>
        void Serialized(Task task)
        {
            var previous = Interlocked.Exchange(ref _lastAsync, task);
            if (previous == null) task.Start();
            else previous.AddContinuation(() => task.Start(), onPool: false);
        }

        public Task FlushAsync() => FlushAsync(CancellationToken.None);

        /// <summary>.NET's default: Flush on the pool, not after the reads and writes, canceled where the token is when it would run.</summary>
        public virtual Task FlushAsync(CancellationToken cancellationToken) => Task.Run(() => Flush(), cancellationToken);

        public Task CopyToAsync(Stream destination) => CopyToAsync(destination, GetCopyBufferSize());

        public Task CopyToAsync(Stream destination, int bufferSize) => CopyToAsync(destination, bufferSize, CancellationToken.None);

        public Task CopyToAsync(Stream destination, CancellationToken cancellationToken) => CopyToAsync(destination, GetCopyBufferSize(), cancellationToken);

        /// <summary>
        /// .NET's: the destination and the size checked, then this stream, then the rest of it read and written by ReadAsync and WriteAsync
        /// in pieces of bufferSize, on a thread of the pool that waits for each; canceled where the token is, faulted by what they throw.
        /// </summary>
        public virtual Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
        {
            ValidateCopyToArguments(destination, bufferSize);
            if (!CanRead)
            {
                if (CanWrite) throw new NotSupportedException("Stream does not support reading.");
                throw new ObjectDisposedException(GetType().Name, "Cannot access a closed Stream.");
            }
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            return Task.Run(() =>
            {
                var buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(bufferSize);
                int read;
                while ((read = ReadAsync(new Memory<byte>(buffer), cancellationToken).AsTask().GetAwaiter().GetResult()) != 0)
                    destination.WriteAsync(new ReadOnlyMemory<byte>(buffer, 0, read), cancellationToken).AsTask().GetAwaiter().GetResult();
            }, cancellationToken);
        }

        /// <summary>.NET's: 81920 bytes, fewer where a stream that seeks has fewer left, at least one.</summary>
        int GetCopyBufferSize()
        {
            int bufferSize = 81920;
            if (CanSeek)
            {
                long length = Length;
                long position = Position;
                if (length <= position) bufferSize = 1;
                else if (length - position < bufferSize) bufferSize = (int)(length - position);
            }
            return bufferSize;
        }

        /// <summary>.NET's checks of CopyTo's destination and size, with its exceptions.</summary>
        protected static void ValidateCopyToArguments(Stream destination, int bufferSize)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bufferSize, nameof(bufferSize));
            if (!destination.CanWrite)
            {
                if (destination.CanRead) throw new NotSupportedException("Stream does not support writing.");
                throw new ObjectDisposedException(destination.GetType().Name, "Cannot access a closed Stream.");
            }
        }

        /// <summary>.NET's: Dispose, what it throws in the task.</summary>
        public virtual ValueTask DisposeAsync()
        {
            try
            {
                Dispose();
                return default;
            }
            catch (Exception e)
            {
                return ValueTask.FromException(e);
            }
        }

        public ValueTask ReadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            new ValueTask(ReadAtLeastAsync(buffer, buffer.Length, true, cancellationToken).AsTask());

        public ValueTask ReadExactlyAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken = default)
        {
            ValidateBufferArguments(buffer, offset, count);
            return new ValueTask(ReadAtLeastAsync(new Memory<byte>(buffer, offset, count), count, true, cancellationToken).AsTask());
        }

        /// <summary>
        /// .NET's: checked, then ReadAsync until minimumBytes have come, on a thread of the pool that waits for each; fewer only at the end
        /// of the stream, where throwOnEndOfStream faults the task with EndOfStreamException.
        /// </summary>
        public ValueTask<int> ReadAtLeastAsync(Memory<byte> buffer, int minimumBytes, bool throwOnEndOfStream = true, CancellationToken cancellationToken = default)
        {
            ValidateReadAtLeastArguments(buffer.Length, minimumBytes);
            return new ValueTask<int>(Task.Run(() =>
            {
                int total = 0;
                while (total < minimumBytes)
                {
                    int read = ReadAsync(buffer.Slice(total), cancellationToken).AsTask().GetAwaiter().GetResult();
                    if (read == 0)
                    {
                        if (throwOnEndOfStream) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
                        return total;
                    }
                    total += read;
                }
                return total;
            }, cancellationToken));
        }

        /// <summary>.NET's checks of ReadAtLeast's minimum, with its messages.</summary>
        static void ValidateReadAtLeastArguments(int bufferLength, int minimumBytes)
        {
            if (minimumBytes < 0) throw new ArgumentOutOfRangeException(nameof(minimumBytes), "Non-negative number required.");
            if (bufferLength < minimumBytes) throw new ArgumentOutOfRangeException(nameof(minimumBytes), "Must not be greater than the length of the buffer.");
        }

        /// <summary>The rest of this stream into another, in pieces of .NET's default size (GetCopyBufferSize).</summary>
        public void CopyTo(Stream destination) => CopyTo(destination, GetCopyBufferSize());

        /// <summary>
        /// .NET's (TO-DO "Native C#: Stream's Remaining Members"): the destination and the size checked, then this stream, then the rest
        /// of it read and written through an array the shared ArrayPool rents for the size (16 bytes and up, a power of two), each Read
        /// asking for the whole array, as .NET's does.
        /// </summary>
        public virtual void CopyTo(Stream destination, int bufferSize)
        {
            ValidateCopyToArguments(destination, bufferSize);
            if (!CanRead)
            {
                if (CanWrite) throw new NotSupportedException("Stream does not support reading.");
                throw new ObjectDisposedException(GetType().Name, "Cannot access a closed Stream.");
            }
            var buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(bufferSize);
            try
            {
                int read;
                while ((read = Read(buffer, 0, buffer.Length)) != 0) destination.Write(buffer, 0, read);
            }
            finally
            {
                System.Buffers.ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        /// <summary>A span filled, or EndOfStreamException (TO-DO "M6: Binder: SRM's Core Members").</summary>
        public void ReadExactly(Span<byte> buffer) => ReadAtLeast(buffer, buffer.Length, true);

        /// <summary>At least minimumBytes into the span, more if they come; fewer only at the end of the stream, where throwOnEndOfStream throws.</summary>
        public int ReadAtLeast(Span<byte> buffer, int minimumBytes, bool throwOnEndOfStream = true)
        {
            ValidateReadAtLeastArguments(buffer.Length, minimumBytes);
            int total = 0;
            while (total < minimumBytes)
            {
                int read = Read(buffer.Slice(total));
                if (read == 0)
                {
                    if (throwOnEndOfStream) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
                    return total;
                }
                total += read;
            }
            return total;
        }

        /// <summary>Exactly count bytes, or EndOfStreamException.</summary>
        public void ReadExactly(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            while (count > 0)
            {
                int read = Read(buffer, offset, count);
                if (read == 0) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
                offset += read;
                count -= read;
            }
        }

        public void Dispose() => Dispose(true);

        public virtual void Close() => Dispose(true);

        protected virtual void Dispose(bool disposing) { }
        /// <summary>.NET's checks of a buffer range: ArgumentNullException, then ArgumentOutOfRangeException, then ArgumentException.</summary>
        protected static void ValidateBufferArguments(byte[] buffer, int offset, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), "Non-negative number required.");
            if ((uint)count > (uint)(buffer.Length - offset)) throw new ArgumentOutOfRangeException(nameof(count), "Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
        }
    }

    /// <summary>
    /// .NET's ReadWriteTask (TO-DO "Native C#: Stream's Remaining Members"): what Stream's BeginRead and BeginWrite give, a Task&lt;int&gt;
    /// of the Begin method's state that runs Read or Write on a thread of the pool, the callback run on the pool when it completes; its
    /// Released task completes when EndRead or EndWrite ends it, as .NET's End releases the stream's semaphore.
    /// </summary>
    sealed class ReadWriteTask : Task<int>
    {
        internal readonly Stream Stream;
        internal readonly bool IsRead;
        internal readonly Task Released = new Task(WaitingForActivation, TaskCreationOptions.None, null);
        internal bool EndCalled;
        readonly byte[] _buffer;
        readonly int _offset, _count;
        readonly AsyncCallback? _callback;

        internal ReadWriteTask(Stream stream, bool isRead, byte[] buffer, int offset, int count, AsyncCallback? callback, object? state)
            : base(Created, TaskCreationOptions.DenyChildAttach, state)
        {
            Stream = stream;
            IsRead = isRead;
            _buffer = buffer;
            _offset = offset;
            _count = count;
            _callback = callback;
            if (callback != null) AddContinuation(InvokeCallback, onPool: true);
        }

        private protected override void Work()
        {
            if (IsRead) SetWorkResult(Stream.Read(_buffer, _offset, _count));
            else Stream.Write(_buffer, _offset, _count);
        }

        void InvokeCallback() => _callback!(this);
    }

    /// <summary>
    /// .NET's MemoryStream: a growing array of its own (doubling, from 256 bytes) or a given one, with an origin when it
    /// is a range of it, a position and a length; closed by Dispose, after which its members throw ObjectDisposedException.
    /// </summary>
    public class MemoryStream : Stream
    {
        byte[] _buffer;
        readonly int _origin;
        int _position;
        int _length;
        int _capacity;
        bool _expandable;
        bool _writable;
        readonly bool _exposable;
        bool _isOpen;

        public MemoryStream() : this(0) { }

        public MemoryStream(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity), "Non-negative number required.");
            _buffer = new byte[capacity];
            _capacity = capacity;
            _expandable = true;
            _writable = true;
            _exposable = true;
            _isOpen = true;
        }

        public MemoryStream(byte[] buffer) : this(buffer, true) { }

        public MemoryStream(byte[] buffer, bool writable)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            _buffer = buffer;
            _length = _capacity = buffer.Length;
            _writable = writable;
            _isOpen = true;
        }

        public MemoryStream(byte[] buffer, int index, int count) : this(buffer, index, count, true, false) { }

        public MemoryStream(byte[] buffer, int index, int count, bool writable) : this(buffer, index, count, writable, false) { }

        public MemoryStream(byte[] buffer, int index, int count, bool writable, bool publiclyVisible)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Non-negative number required.");
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            _buffer = buffer;
            _origin = _position = index;
            _length = _capacity = index + count;
            _writable = writable;
            _exposable = publiclyVisible;
            _isOpen = true;
        }

        public override bool CanRead => _isOpen;

        public override bool CanSeek => _isOpen;

        public override bool CanWrite => _writable;

        void EnsureNotClosed()
        {
            if (!_isOpen) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
        }

        void EnsureWriteable()
        {
            if (!CanWrite) throw new NotSupportedException("Stream does not support writing.");
        }

        /// <summary>Room for value bytes from the start of the buffer, as .NET's grows it; whether it made a new array.</summary>
        bool EnsureCapacity(int value)
        {
            if (value < 0) throw new IOException("Stream was too long.");
            if (value <= _capacity) return false;
            int capacity = value < 256 ? 256 : value;
            if (capacity < _capacity * 2) capacity = _capacity * 2;
            if ((uint)(_capacity * 2) > 0x7FFFFFC7) capacity = value > 0x7FFFFFC7 ? value : 0x7FFFFFC7;
            Capacity = capacity;
            return true;
        }

        public virtual int Capacity
        {
            get
            {
                EnsureNotClosed();
                return _capacity - _origin;
            }
            set
            {
                if (value < Length) throw new ArgumentOutOfRangeException(nameof(value), "capacity was less than the current size.");
                EnsureNotClosed();
                if (!_expandable && value != Capacity) throw new NotSupportedException("Memory stream is not expandable.");
                if (!_expandable || value == _capacity) return;
                var buffer = new byte[value];
                for (int i = 0; i < _length; i++) buffer[i] = _buffer[i];
                _buffer = buffer;
                _capacity = value;
            }
        }

        public override long Length
        {
            get
            {
                EnsureNotClosed();
                return _length - _origin;
            }
        }

        public override long Position
        {
            get
            {
                EnsureNotClosed();
                return _position - _origin;
            }
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.");
                EnsureNotClosed();
                if (value > int.MaxValue - _origin) throw new ArgumentOutOfRangeException(nameof(value), "Stream length must be non-negative and less than 2^31 - 1 - origin.");
                _position = _origin + (int)value;
            }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureNotClosed();
            int n = _length - _position;
            if (n > count) n = count;
            if (n <= 0) return 0;
            for (int i = 0; i < n; i++) buffer[offset + i] = _buffer[_position + i];
            _position += n;
            return n;
        }

        public override int ReadByte()
        {
            EnsureNotClosed();
            if (_position >= _length) return -1;
            return _buffer[_position++];
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            EnsureNotClosed();
            int from = origin == SeekOrigin.Begin ? _origin : origin == SeekOrigin.Current ? _position : origin == SeekOrigin.End ? _length
                : throw new ArgumentException("Invalid seek origin.");
            if (offset > int.MaxValue - from) throw new ArgumentOutOfRangeException(nameof(offset), "Stream length must be non-negative and less than 2^31 - 1 - origin.");
            if (from + offset < _origin) throw new IOException("An attempt was made to move the position before the beginning of the stream.");
            _position = from + (int)offset;
            return _position - _origin;
        }

        public override void SetLength(long value)
        {
            if (value < 0 || value > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(value), "Stream length must be non-negative and less than 2^31 - 1 - origin.");
            EnsureWriteable();
            if (value > int.MaxValue - _origin) throw new ArgumentOutOfRangeException(nameof(value), "Stream length must be non-negative and less than 2^31 - 1 - origin.");
            int length = _origin + (int)value;
            if (!EnsureCapacity(length) && length > _length)
                for (int i = _length; i < length; i++) _buffer[i] = 0;
            _length = length;
            if (_position > length) _position = length;
        }

        public virtual byte[] ToArray()
        {
            var bytes = new byte[_length - _origin];
            for (int i = 0; i < bytes.Length; i++) bytes[i] = _buffer[_origin + i];
            return bytes;
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureNotClosed();
            EnsureWriteable();
            int end = _position + count;
            if (end < 0) throw new IOException("Stream was too long.");
            if (end > _length)
            {
                bool zero = _position > _length;
                if (end > _capacity && EnsureCapacity(end)) zero = false;
                if (zero) for (int i = _length; i < _position; i++) _buffer[i] = 0;
                _length = end;
            }
            for (int i = 0; i < count; i++) _buffer[_position + i] = buffer[offset + i];
            _position = end;
        }

        public override void WriteByte(byte value)
        {
            EnsureNotClosed();
            EnsureWriteable();
            if (_position >= _length)
            {
                int length = _position + 1;
                bool zero = _position > _length;
                if (length >= _capacity && EnsureCapacity(length)) zero = false;
                if (zero) for (int i = _length; i < _position; i++) _buffer[i] = 0;
                _length = length;
            }
            _buffer[_position++] = value;
        }

        /// <summary>The array itself, when the stream was made to show it; UnauthorizedAccessException otherwise.</summary>
        public virtual byte[] GetBuffer()
        {
            if (!_exposable) throw new UnauthorizedAccessException("MemoryStream's internal buffer cannot be accessed.");
            return _buffer;
        }

        public virtual bool TryGetBuffer(out ArraySegment<byte> buffer)
        {
            if (!_exposable)
            {
                buffer = default;
                return false;
            }
            buffer = new ArraySegment<byte>(_buffer, _origin, _length - _origin);
            return true;
        }

        public virtual void WriteTo(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            EnsureNotClosed();
            stream.Write(_buffer, _origin, _length - _origin);
        }

        public override void Flush() { }

        // ----- Asynchronous members, completed at once, as .NET's (TO-DO "Native C#: Stream's Async Members") -----

        /// <summary>.NET's: checked, canceled where the token is, else Read at once, what it throws in the task.</summary>
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            try
            {
                return Task.FromResult(Read(buffer, offset, count));
            }
            catch (Exception e)
            {
                return Task.FromException<int>(e);
            }
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
            try
            {
                return new ValueTask<int>(Read(buffer.Span));
            }
            catch (Exception e)
            {
                return ValueTask.FromException<int>(e);
            }
        }

        /// <summary>.NET's: checked, canceled where the token is, else Write at once and the completed task, what it throws in the task.</summary>
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try
            {
                Write(buffer, offset, count);
                return Task.CompletedTask;
            }
            catch (Exception e)
            {
                return Task.FromException(e);
            }
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled(cancellationToken);
            try
            {
                Write(buffer.Span);
                return default;
            }
            catch (Exception e)
            {
                return ValueTask.FromException(e);
            }
        }

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            return Task.CompletedTask;
        }

        /// <summary>
        /// .NET's (TO-DO "Native C#: Stream's Remaining Members"): checked, then the rest of the buffer written to the destination at once,
        /// from the buffer itself, past which the position moves first; a class derived from MemoryStream copies as Stream does.
        /// </summary>
        public override void CopyTo(Stream destination, int bufferSize)
        {
            if (GetType() != typeof(MemoryStream))
            {
                base.CopyTo(destination, bufferSize);
                return;
            }
            ValidateCopyToArguments(destination, bufferSize);
            EnsureNotClosed();
            int position = _position;
            int count = _length - position;
            if (count <= 0) return;
            _position += count;
            destination.Write(_buffer, position, count);
        }

        /// <summary>
        /// .NET's: checked, then the rest of the buffer written to the destination at once, by WriteAsync (Write for another MemoryStream);
        /// a class derived from MemoryStream copies as Stream does.
        /// </summary>
        public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
        {
            ValidateCopyToArguments(destination, bufferSize);
            EnsureNotClosed();
            if (GetType() != typeof(MemoryStream)) return base.CopyToAsync(destination, bufferSize, cancellationToken);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            int position = _position;
            int count = _length - _position;
            if (count <= 0) return Task.CompletedTask;
            _position += count;
            if (destination is not MemoryStream memory) return destination.WriteAsync(_buffer, position, count, cancellationToken);
            try
            {
                memory.Write(_buffer, position, count);
                return Task.CompletedTask;
            }
            catch (Exception e)
            {
                return Task.FromException(e);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _isOpen = false;
                _writable = false;
                _expandable = false;
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// .NET's FileStream over a file kernel32 opens (TO-DO "M6: Binder: Streams"): FileMode, FileAccess and FileShare as
    /// CreateFileW's disposition, access and sharing; reads, writes and seeks straight through the handle, without .NET's
    /// buffer; closed by Dispose.
    /// </summary>
    public unsafe class FileStream : Stream
    {
        nint _handle;
        readonly string? _path;
        readonly FileAccess _access;
        readonly FileOptions _options;
        readonly bool _isAsync;
        // The handle's object: the one the stream was made of, or one made when SafeFileHandle was first asked for, which it disposes.
        SafeFileHandle? _fileHandle;
        // .NET's OSFileStreamStrategy (TO-DO "Native C#: The File System's Leftovers"): a disk file is read and written at the stream's
        // own position, not at the handle's file pointer; where an Append stream began, before which it does not seek, or -1.
        readonly bool _seekable;
        long _filePosition;
        readonly long _appendStart = -1;

        static bool IsSeekableHandle(nint handle)
        {
#if UNIX
            NativeCore.DarwinStat st = default;
            return NativeCore.LibSystem.FStat((int)handle, &st) == 0
                && (st.Mode & NativeCore.LibSystem.S_IFMT) == NativeCore.LibSystem.S_IFREG;
#else
            return NativeCore.Kernel32.GetFileType(handle) == 1;
#endif
        }

        public FileStream(string path, FileMode mode) : this(path, mode, mode == FileMode.Append ? FileAccess.Write : FileAccess.ReadWrite, FileShare.Read) { }

        public FileStream(string path, FileMode mode, FileAccess access) : this(path, mode, access, FileShare.Read) { }

        public FileStream(string path, FileMode mode, FileAccess access, FileShare share) : this(path, mode, access, share, 4096, FileOptions.None) { }

        /// <summary>With .NET's buffer size, which the core's unbuffered stream checks and does not use (TO-DO "M6: Binder: SRM's Core Members").</summary>
        public FileStream(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize) : this(path, mode, access, share, bufferSize, FileOptions.None) { }

        public FileStream(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize, bool useAsync)
            : this(path, mode, access, share, bufferSize, useAsync ? FileOptions.Asynchronous : FileOptions.None) { }

        /// <summary>
        /// .NET's FileStream of a path (TO-DO "Native C#: Files, Directories and Paths: the Common Rest"): its arguments checked as .NET
        /// checks them, then the file opened by CreateFileW with the options as its flags, an inheritable share making the handle
        /// inheritable; Asynchronous opens it for overlapped I/O. A disk file opened to Append is at its end, before which the stream
        /// does not seek, as .NET's.
        /// </summary>
        public FileStream(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize, FileOptions options)
        {
            NativeCore.FileHandles.ValidateArguments(path, mode, access, share, bufferSize, options, 0);
            var full = NativeCore.StaticPathMembers.GetFullPath(path);
            _handle = NativeCore.FileHandles.Open(full, mode, access, share, options, 0);
            _path = full;
            _access = access;
            _options = options;
            _isAsync = (options & FileOptions.Asynchronous) != 0;
            if (_isAsync) Bound(full, options);
            _seekable = IsSeekableHandle(_handle);
            if (mode == FileMode.Append && _seekable) _appendStart = _filePosition = Length;
        }

        /// <summary>
        /// An asynchronous stream's handle given its object at once and bound to the pool, as .NET binds the handle it opens (TO-DO
        /// "Native C#: Stream's Async Members"; SafeFileHandle.EnsureThreadPoolBinding).
        /// </summary>
        void Bound(string path, FileOptions options)
        {
            _fileHandle = new SafeFileHandle(_handle, path, options);
            _fileHandle.EnsureThreadPoolBinding();
        }

        /// <summary>
        /// .NET's FileStream of FileStreamOptions (TO-DO "Native C#: The Surface Report's Rest"): the path, the options, their mode and
        /// access together (named as the options) and the preallocation checked, then the file opened as the other constructors open it,
        /// its space preallocated where asked for.
        /// </summary>
        public FileStream(string path, FileStreamOptions options)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(path));
            if (options == null) throw new ArgumentNullException(nameof(options));
            NativeCore.FileHandles.ValidateOptions(options);
            var full = NativeCore.StaticPathMembers.GetFullPath(path);
            _handle = NativeCore.FileHandles.Open(full, options.Mode, options.Access, options.Share, options.Options, options.PreallocationSize);
            _path = full;
            _access = options.Access;
            _options = options.Options;
            _isAsync = (options.Options & FileOptions.Asynchronous) != 0;
            if (_isAsync) Bound(full, options.Options);
            _seekable = IsSeekableHandle(_handle);
            if (options.Mode == FileMode.Append && _seekable) _appendStart = _filePosition = Length;
        }

        /// <summary>
        /// .NET's FileStream of a handle (TO-DO "Native C#: The Surface Report's Rest"): the handle checked (valid, the access, the buffer
        /// size, not closed), asynchronous as the handle is; its own position starting where the handle's file pointer is (TO-DO "Native
        /// C#: The File System's Leftovers"), its path the handle's, "[Unknown]" for one made of a handle; disposing the stream disposes
        /// the handle.
        /// </summary>
        public FileStream(SafeFileHandle handle, FileAccess access) : this(handle, access, 4096) { }

        public FileStream(SafeFileHandle handle, FileAccess access, int bufferSize)
        {
            NativeCore.FileHandles.ValidateHandle(handle, access, bufferSize);
            _isAsync = handle.IsAsync;
            handle.EnsureThreadPoolBinding();
            _fileHandle = handle;
            _handle = handle.DangerousGetHandle();
            _path = handle.Path;
            _access = access;
            _options = _isAsync ? FileOptions.Asynchronous : FileOptions.None;
            _seekable = IsSeekableHandle(_handle);
            if (_seekable) _filePosition = NativeCore.FileIO.FilePointer(_handle, _path);
        }

        public FileStream(SafeFileHandle handle, FileAccess access, int bufferSize, bool isAsync)
        {
            NativeCore.FileHandles.ValidateHandle(handle, access, bufferSize);
            if (isAsync && !handle.IsAsync)
                throw new ArgumentException("Handle does not support asynchronous operations. The parameters to the FileStream constructor may need to be changed to indicate that the handle was opened synchronously (that is, it was not opened for overlapped I/O).", nameof(handle));
            if (!isAsync && handle.IsAsync)
                throw new ArgumentException("Handle does not support synchronous operations. The parameters to the FileStream constructor may need to be changed to indicate that the handle was opened asynchronously (that is, it was opened explicitly for overlapped I/O).", nameof(handle));
            _isAsync = isAsync;
            handle.EnsureThreadPoolBinding();
            _fileHandle = handle;
            _handle = handle.DangerousGetHandle();
            _path = handle.Path;
            _access = access;
            _options = isAsync ? FileOptions.Asynchronous : FileOptions.None;
            _seekable = IsSeekableHandle(_handle);
            if (_seekable) _filePosition = NativeCore.FileIO.FilePointer(_handle, _path);
        }

        public string Name => _path ?? "[Unknown]";

        public virtual bool IsAsync => _isAsync;

        /// <summary>
        /// The file's handle as .NET's SafeFileHandle: the one the stream was made of, or one made when first asked for, of the stream's
        /// path and options, which the stream disposes; a closed one where the stream was disposed before. A disk file's handle is given
        /// with its file pointer at the stream's position, as .NET's.
        /// </summary>
        public virtual SafeFileHandle SafeFileHandle
        {
            get
            {
                if (_fileHandle == null)
                {
                    _fileHandle = new SafeFileHandle(_handle, _path, _options);
                    if (_handle == 0) _fileHandle.SetHandleAsInvalid();
                }
#if UNIX
                if (CanSeek && NativeCore.LibSystem.LSeek((int)_handle, _filePosition, NativeCore.LibSystem.SEEK_SET) < 0)
                    throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, _path);
#else
                if (CanSeek && NativeCore.Kernel32.SetFilePointerEx(_handle, _filePosition, null, 0) == 0) throw NativeCore.Kernel32.Failure(_path);
#endif
                return _fileHandle;
            }
        }

        /// <summary>The file's Windows handle, which a mapping of it takes (TO-DO "M6: Binder: Memory-Mapped Files").</summary>
        internal nint Handle => _handle;

        /// <summary>Open until disposed, or until the handle it was made of is closed.</summary>
#if UNIX
        bool IsOpen => _handle >= 0 && (_fileHandle == null || !_fileHandle.IsClosed);
#else
        bool IsOpen => _handle != 0 && (_fileHandle == null || !_fileHandle.IsClosed);
#endif

        public override bool CanRead => IsOpen && (_access & FileAccess.Read) != 0;

        /// <summary>.NET's: open, and a disk file (GetFileType), not a pipe or a device.</summary>
        public override bool CanSeek => IsOpen && _seekable;

        public override bool CanWrite => IsOpen && (_access & FileAccess.Write) != 0;

        void EnsureOpen()
        {
            if (!IsOpen) throw new ObjectDisposedException(null, "Cannot access a closed file.");
        }

        /// <summary>Open, and a disk file, as .NET's FileStream checks before the members that need a position.</summary>
        void EnsureSeekable()
        {
            EnsureOpen();
            if (!_seekable) throw new NotSupportedException("Stream does not support seeking.");
        }

        public override long Length
        {
            get
            {
                EnsureSeekable();
#if UNIX
                NativeCore.DarwinStat st = default;
                if (NativeCore.LibSystem.FStat((int)_handle, &st) != 0) throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, _path);
                return st.Size;
#else
                long size;
                if (NativeCore.Kernel32.GetFileSizeEx(_handle, &size) == 0) throw NativeCore.Kernel32.Failure(_path);
                return size;
#endif
            }
        }

        /// <summary>The stream's own position, as .NET's; set as Seek from the beginning, Append's start kept.</summary>
        public override long Position
        {
            get
            {
                EnsureSeekable();
                return _filePosition;
            }
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.");
                Seek(value, SeekOrigin.Begin);
            }
        }

        /// <summary>
        /// .NET's: the origin checked, then the stream; the position moves, the handle's file pointer does not. Before the beginning is
        /// Windows' ERROR_INVALID_PARAMETER of the path, before an Append stream's start .NET's IOException, the position left as it was.
        /// </summary>
        public override long Seek(long offset, SeekOrigin origin)
        {
            if (origin < SeekOrigin.Begin || origin > SeekOrigin.End) throw new ArgumentException("Invalid seek origin.", nameof(origin));
            EnsureSeekable();
            long position = origin == SeekOrigin.Begin ? offset : origin == SeekOrigin.Current ? _filePosition + offset : Length + offset;
#if UNIX
            if (position < 0) throw new IOException("An attempt was made to move the position before the beginning of the stream.");
#else
            if (position < 0) throw NativeCore.Kernel32.Win32Failure(87, _path);
#endif
            if (_appendStart != -1 && position < _appendStart) throw new IOException("Unable seek backward to overwrite data that previously existed in a file opened in Append mode.");
            _filePosition = position;
            return position;
        }

        /// <summary>At the stream's position, which moves past what was read (FileIO.ReadAt).</summary>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureOpen();
            if ((_access & FileAccess.Read) == 0) throw new NotSupportedException("Stream does not support reading.");
            if (count == 0) return 0;
            int read;
            fixed (byte* start = buffer) read = NativeCore.FileIO.ReadAt(_handle, start + offset, count, _filePosition, _isAsync, _seekable, _path);
            if (_seekable) _filePosition += read;
            return read;
        }

        /// <summary>At the stream's position, which moves past what was written (FileIO.WriteAt).</summary>
        public override void Write(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureOpen();
            if ((_access & FileAccess.Write) == 0) throw new NotSupportedException("Stream does not support writing.");
            if (count == 0) return;
            fixed (byte* start = buffer) NativeCore.FileIO.WriteAt(_handle, start + offset, count, _filePosition, _isAsync, _seekable, _path);
            if (_seekable) _filePosition += count;
        }

        /// <summary>.NET's: checked, not before an Append stream's start, the end of the file set and the position kept within it.</summary>
        public override void SetLength(long value)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.");
            EnsureSeekable();
            if ((_access & FileAccess.Write) == 0) throw new NotSupportedException("Stream does not support writing.");
            if (_appendStart != -1 && value < _appendStart) throw new IOException("Unable to truncate data that previously existed in a file opened in Append mode.");
            NativeCore.FileIO.SetLength(_handle, value, _path);
            if (_filePosition > value) _filePosition = value;
        }

        /// <summary>.NET's: Flush(false), so that a class derived from FileStream gets its Flush(bool).</summary>
        public override void Flush() => Flush(false);

        /// <summary>
        /// .NET's (TO-DO "Native C#: Stream's Remaining Members"): the stream open; nothing buffered to write, and a writable file's
        /// buffers written to the disk where flushToDisk asks (FlushFileBuffers), Windows' error as .NET's exception of the path.
        /// </summary>
        public virtual void Flush(bool flushToDisk)
        {
            EnsureOpen();
#if UNIX
            if (flushToDisk && (_access & FileAccess.Write) != 0 && NativeCore.LibSystem.FSync((int)_handle) != 0)
                throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, _path);
#else
            if (flushToDisk && (_access & FileAccess.Write) != 0 && NativeCore.Kernel32.FlushFileBuffers(_handle) == 0) throw NativeCore.Kernel32.Failure(_path);
#endif
        }

        /// <summary>.NET's: a range of the file locked against other handles (LockFile), the arguments checked before the stream.</summary>
        public virtual void Lock(long position, long length) => LockOrUnlock(position, length, true);

        /// <summary>.NET's: a range locked before unlocked (UnlockFile); Windows' error, a range not locked as one, as .NET's exception of the path.</summary>
        public virtual void Unlock(long position, long length) => LockOrUnlock(position, length, false);

        void LockOrUnlock(long position, long length, bool lockIt)
        {
            if (position < 0 || length < 0) throw new ArgumentOutOfRangeException(position < 0 ? nameof(position) : nameof(length), "Non-negative number required.");
            EnsureOpen();
#if UNIX
            int op = lockIt ? (NativeCore.LibSystem.LOCK_EX | NativeCore.LibSystem.LOCK_NB) : NativeCore.LibSystem.LOCK_UN;
            if (NativeCore.LibSystem.FLock((int)_handle, op) != 0) throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, _path);
#else
            uint positionLow = unchecked((uint)position), positionHigh = unchecked((uint)(position >> 32));
            uint lengthLow = unchecked((uint)length), lengthHigh = unchecked((uint)(length >> 32));
            int done = lockIt ? NativeCore.Kernel32.LockFile(_handle, positionLow, positionHigh, lengthLow, lengthHigh)
                : NativeCore.Kernel32.UnlockFile(_handle, positionLow, positionHigh, lengthLow, lengthHigh);
            if (done == 0) throw NativeCore.Kernel32.Failure(_path);
#endif
        }

        /// <summary>.NET's: checked, then the stream (as a stream, closed), readable, then Stream's copy; the file read at the stream's position.</summary>
        public override void CopyTo(Stream destination, int bufferSize)
        {
            ValidateCopyToArguments(destination, bufferSize);
            if (!IsOpen) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
            if ((_access & FileAccess.Read) == 0) throw new NotSupportedException("Stream does not support reading.");
            base.CopyTo(destination, bufferSize);
        }

        // ----- The asynchronous programming model (TO-DO "Native C#: Stream's Remaining Members") -----

        /// <summary>.NET's: checked, the stream open and readable, then ReadAsync as an IAsyncResult (TaskToAsyncResult).</summary>
        public override IAsyncResult BeginRead(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureOpen();
            if ((_access & FileAccess.Read) == 0) throw new NotSupportedException("Stream does not support reading.");
            return TaskToAsyncResult.Begin(ReadAsync(buffer, offset, count, CancellationToken.None), callback, state);
        }

        public override int EndRead(IAsyncResult asyncResult)
        {
            if (asyncResult == null) throw new ArgumentNullException(nameof(asyncResult));
            return TaskToAsyncResult.End<int>(asyncResult);
        }

        public override IAsyncResult BeginWrite(byte[] buffer, int offset, int count, AsyncCallback? callback, object? state)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureOpen();
            if ((_access & FileAccess.Write) == 0) throw new NotSupportedException("Stream does not support writing.");
            return TaskToAsyncResult.Begin(WriteAsync(buffer, offset, count, CancellationToken.None), callback, state);
        }

        public override void EndWrite(IAsyncResult asyncResult)
        {
            if (asyncResult == null) throw new ArgumentNullException(nameof(asyncResult));
            TaskToAsyncResult.End(asyncResult);
        }

        // ----- Asynchronous members (TO-DO "Native C#: Stream's Async Members") -----

        /// <summary>
        /// .NET's: checked, the stream open and readable (thrown at once), canceled where the token is, else read at the stream's position
        /// on a thread of the pool (ReadAtAsync).
        /// </summary>
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureOpen();
            if ((_access & FileAccess.Read) == 0) throw new NotSupportedException("Stream does not support reading.");
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            return ReadAtAsync(buffer, offset, count, cancellationToken);
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            EnsureOpen();
            if ((_access & FileAccess.Read) == 0) throw new NotSupportedException("Stream does not support reading.");
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
            MemoryMarshal.TryGetArray<byte>(buffer, out var segment);
            return new ValueTask<int>(ReadAtAsync(segment.Array ?? new byte[0], segment.Offset, segment.Count, cancellationToken));
        }

        /// <summary>.NET's: checked, open and writable (thrown at once), canceled where the token is, else written on the pool (WriteAtAsync).</summary>
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            EnsureOpen();
            if ((_access & FileAccess.Write) == 0) throw new NotSupportedException("Stream does not support writing.");
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            return WriteAtAsync(buffer, offset, count, cancellationToken);
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            EnsureOpen();
            if ((_access & FileAccess.Write) == 0) throw new NotSupportedException("Stream does not support writing.");
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled(cancellationToken);
            MemoryMarshal.TryGetArray(buffer, out var segment);
            return new ValueTask(WriteAtAsync(segment.Array ?? new byte[0], segment.Offset, segment.Count, cancellationToken));
        }

        /// <summary>.NET's unbuffered stream's: canceled where the token is, else the stream open (thrown at once) and nothing to flush.</summary>
        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            EnsureOpen();
            return Task.CompletedTask;
        }

        /// <summary>
        /// .NET's OSFileStreamStrategy: a disk file's position moved past the bytes asked for as the read starts, so that reads and writes
        /// started together go to the places they were started at, and moved back by those that did not come (the end of the file, a
        /// failure, a cancellation). On an asynchronous handle the read is started here and completed by the callback of the handle's
        /// binding to the pool, holding no thread while in flight, a token canceling it in flight (FileIO.ReadAsync; TO-DO "Native C#:
        /// FileStream's Asynchronous I/O Completed by the Thread Pool"); on a synchronous one it runs on a thread of the pool
        /// (FileIO.ReadAt), a token canceled before it ran canceling it. The task is a promise the work completes, as FileIO.Start's,
        /// counted and held by the work's closure until the work is done, so freed with the last reference (no TaskCompletionSource,
        /// a class object that nothing would free, and its task with it: TO-DO "Native C#: The Leaked Tasks of Synchronous Handles'
        /// Async Paths").
        /// </summary>
        Task<int> ReadAtAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (count == 0) return Task.FromResult(0);
            nint handle = _handle;
            long at = _seekable ? Interlocked.Add(ref _filePosition, count) - count : 0;
            if (_isAsync) return NativeCore.FileIO.ReadAsync(_fileHandle!, new ReadOnlyMemory<byte>(buffer, offset, count), at, _seekable, cancellationToken, _seekable ? this : null, _path);
            var promise = new Task<int>(Task.WaitingForActivation, TaskCreationOptions.None, null);
            NativeCore.Pool.Queue(() =>
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    Unadvanced(count);
                    promise.TrySetCanceled(cancellationToken, null);
                    return;
                }
                int read;
                try
                {
                    read = ReadAt(handle, buffer, offset, count, at);
                }
                catch (Exception e)
                {
                    promise.TrySetException(e);
                    return;
                }
                Unadvanced(count - read);
                promise.TrySetResult(read);
            });
            return promise;
        }

        /// <summary>
        /// As ReadAtAsync: the position moved past the bytes as the write starts, back by those not written; started here and completed by
        /// the binding's callback on an asynchronous handle, on a thread of the pool on a synchronous one, its task a promise the work
        /// completes.
        /// </summary>
        Task WriteAtAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (count == 0) return Task.CompletedTask;
            nint handle = _handle;
            long at = _seekable ? Interlocked.Add(ref _filePosition, count) - count : 0;
            if (_isAsync) return NativeCore.FileIO.WriteAsync(_fileHandle!, new ReadOnlyMemory<byte>(buffer, offset, count), at, _seekable, cancellationToken, _seekable ? this : null, _path);
            var promise = new Task(Task.WaitingForActivation, TaskCreationOptions.None, null);
            NativeCore.Pool.Queue(() =>
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    Unadvanced(count);
                    promise.TrySetCanceled(cancellationToken, null);
                    return;
                }
                try
                {
                    WriteAt(handle, buffer, offset, count, at);
                }
                catch (Exception e)
                {
                    promise.TrySetException(e);
                    return;
                }
                promise.TrySetCompleted();
            });
            return promise;
        }

        int ReadAt(nint handle, byte[] buffer, int offset, int count, long at)
        {
            fixed (byte* start = buffer) return NativeCore.FileIO.ReadAt(handle, start + offset, count, at, _isAsync, _seekable, _path);
        }

        void WriteAt(nint handle, byte[] buffer, int offset, int count, long at)
        {
            fixed (byte* start = buffer) NativeCore.FileIO.WriteAt(handle, start + offset, count, at, _isAsync, _seekable, _path);
        }

        /// <summary>A disk file's position moved back by bytes an asynchronous read or write did not move it past, as .NET's OnIncompleteOperation.</summary>
        internal void Unadvanced(int bytes)
        {
            if (_seekable && bytes != 0) Interlocked.Add(ref _filePosition, -bytes);
        }

        /// <summary>
        /// The file closed: its handle's object disposed, where it has one, as .NET's stream disposes it; a stream freed undisposed leaves
        /// that object to its own finalizer, as .NET's does.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
#if UNIX
            if (_handle >= 0)
            {
                if (_fileHandle == null) NativeCore.LibSystem.Close((int)_handle);
                else if (disposing) _fileHandle.Dispose();
                _handle = -1;
            }
#else
            if (_handle != 0)
            {
                if (_fileHandle == null) NativeCore.Kernel32.CloseHandle(_handle);
                else if (disposing) _fileHandle.Dispose();
                _handle = 0;
            }
#endif
            base.Dispose(disposing);
        }

        /// <summary>A freed stream closes its file, as .NET's finalizer does.</summary>
        ~FileStream() { Dispose(false); }
    }

    /// <summary>
    /// .NET's UnmanagedMemoryStream (TO-DO "Native C#: Stream's Remaining Members"): bytes at a pointer, or in a SafeBuffer at an
    /// offset, which it does not own; a length within a capacity, readable or writable as its FileAccess says; writing past the length
    /// moves it, zeroing the bytes between, never past the capacity; with .NET's checks and messages, measured on the CLR. A buffer's
    /// bytes are reached between its AcquirePointer and ReleasePointer, its length is its capacity, and PositionPointer and SetLength
    /// refuse it, as .NET's do. ModuleMetadata reads an image through one.
    /// </summary>
    public unsafe class UnmanagedMemoryStream : Stream
    {
        SafeBuffer? _buffer;
        byte* _mem;
        long _offset;
        long _length;
        long _capacity;
        long _position;
        FileAccess _access;
        bool _isOpen;

        /// <summary>.NET's: a stream not yet initialized (Initialize), closed until it is.</summary>
        protected UnmanagedMemoryStream() { }

        public UnmanagedMemoryStream(SafeBuffer buffer, long offset, long length) => Initialize(buffer, offset, length, FileAccess.Read);

        public UnmanagedMemoryStream(SafeBuffer buffer, long offset, long length, FileAccess access) => Initialize(buffer, offset, length, access);

        public UnmanagedMemoryStream(byte* pointer, long length) => Initialize(pointer, length, length, FileAccess.Read);

        public UnmanagedMemoryStream(byte* pointer, long length, long capacity, FileAccess access) => Initialize(pointer, length, capacity, access);

        protected void Initialize(SafeBuffer buffer, long offset, long length, FileAccess access)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            ArgumentOutOfRangeException.ThrowIfNegative(offset, nameof(offset));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            if (buffer.ByteLength < (ulong)(offset + length)) throw new ArgumentException("Offset and length were greater than the size of the SafeBuffer.");
            if (access < FileAccess.Read || access > FileAccess.ReadWrite) throw new ArgumentOutOfRangeException(nameof(access));
            if (_isOpen) throw new InvalidOperationException("The method cannot be called twice on the same instance.");
            byte* pointer = null;
            try
            {
                buffer.AcquirePointer(ref pointer);
                if (pointer + offset + length < pointer) throw new ArgumentException("The UnmanagedMemoryStream capacity would wrap around the high end of the address space.");
            }
            finally
            {
                if (pointer != null) buffer.ReleasePointer();
            }
            _offset = offset;
            _buffer = buffer;
            _length = length;
            _capacity = length;
            _access = access;
            _isOpen = true;
        }

        protected void Initialize(byte* pointer, long length, long capacity, FileAccess access)
        {
            if (pointer == null) throw new ArgumentNullException(nameof(pointer));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            if (length > capacity) throw new ArgumentOutOfRangeException(nameof(length), "The length cannot be greater than the capacity.");
            if ((ulong)capacity > (ulong)nuint.MaxValue - (ulong)(nuint)pointer)
                throw new ArgumentOutOfRangeException(nameof(capacity), "The UnmanagedMemoryStream capacity would wrap around the high end of the address space.");
            if (access < FileAccess.Read || access > FileAccess.ReadWrite) throw new ArgumentOutOfRangeException(nameof(access), "Enum value was out of legal range.");
            if (_isOpen) throw new InvalidOperationException("The method cannot be called twice on the same instance.");
            _mem = pointer;
            _offset = 0;
            _length = length;
            _capacity = capacity;
            _access = access;
            _isOpen = true;
        }

        public override bool CanRead => _isOpen && (_access & FileAccess.Read) != 0;

        public override bool CanSeek => _isOpen;

        public override bool CanWrite => _isOpen && (_access & FileAccess.Write) != 0;

        void EnsureNotClosed()
        {
            if (!_isOpen) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
        }

        void EnsureReadable()
        {
            if (!CanRead) throw new NotSupportedException("Stream does not support reading.");
        }

        void EnsureWriteable()
        {
            if (!CanWrite) throw new NotSupportedException("Stream does not support writing.");
        }

        public override void Flush() => EnsureNotClosed();

        public override long Length
        {
            get
            {
                EnsureNotClosed();
                return Interlocked.Read(ref _length);
            }
        }

        public long Capacity
        {
            get
            {
                EnsureNotClosed();
                return _capacity;
            }
        }

        public override long Position
        {
            get
            {
                if (!CanSeek) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
                return Interlocked.Read(ref _position);
            }
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(value));
                if (!CanSeek) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
                Interlocked.Exchange(ref _position, value);
            }
        }

        /// <summary>The position's address, not past the capacity; set to one not before the start. A SafeBuffer's stream refuses it.</summary>
        public byte* PositionPointer
        {
            get
            {
                if (_buffer != null) throw new NotSupportedException("This operation is not supported for an UnmanagedMemoryStream created from a SafeBuffer.");
                EnsureNotClosed();
                long position = Interlocked.Read(ref _position);
                if (position > _capacity) throw new IndexOutOfRangeException("Unmanaged memory stream position was beyond the capacity of the stream.");
                return _mem + position;
            }
            set
            {
                if (_buffer != null) throw new NotSupportedException("This operation is not supported for an UnmanagedMemoryStream created from a SafeBuffer.");
                EnsureNotClosed();
                if (value < _mem) throw new IOException("An attempt was made to move the position before the beginning of the stream.");
                long position = (long)value - (long)_mem;
                ArgumentOutOfRangeException.ThrowIfNegative(position, "offset");
                Interlocked.Exchange(ref _position, position);
            }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            return ReadCore(new Span<byte>(buffer, offset, count));
        }

        /// <summary>.NET's: a class derived from UnmanagedMemoryStream reads a span as Stream does.</summary>
        public override int Read(Span<byte> buffer) => GetType() == typeof(UnmanagedMemoryStream) ? ReadCore(buffer) : base.Read(buffer);

        int ReadCore(Span<byte> buffer)
        {
            EnsureNotClosed();
            EnsureReadable();
            long position = Interlocked.Read(ref _position);
            long length = Interlocked.Read(ref _length);
            long n = length - position < buffer.Length ? length - position : buffer.Length;
            if (n <= 0) return 0;
            int count = (int)n;
            if (count < 0) return 0;
            byte* pointer = null;
            try
            {
                pointer = Acquired();
                byte* from = pointer + position + _offset;
                for (int i = 0; i < count; i++) buffer[i] = from[i];
            }
            finally
            {
                Released(pointer);
            }
            Interlocked.Exchange(ref _position, position + n);
            return count;
        }

        public override int ReadByte()
        {
            EnsureNotClosed();
            EnsureReadable();
            long position = Interlocked.Read(ref _position);
            long length = Interlocked.Read(ref _length);
            if (position >= length) return -1;
            Interlocked.Exchange(ref _position, position + 1);
            byte* pointer = null;
            try
            {
                pointer = Acquired();
                return pointer[position + _offset];
            }
            finally
            {
                Released(pointer);
            }
        }

        /// <summary>The bytes' address: the pointer's, or the buffer's, acquired (Released lets it go).</summary>
        byte* Acquired()
        {
            if (_buffer == null) return _mem;
            byte* pointer = null;
            _buffer.AcquirePointer(ref pointer);
            return pointer;
        }

        void Released(byte* pointer)
        {
            if (_buffer != null && pointer != null) _buffer.ReleasePointer();
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            EnsureNotClosed();
            long position;
            if (origin == SeekOrigin.Begin) position = offset;
            else if (origin == SeekOrigin.Current) position = Interlocked.Read(ref _position) + offset;
            else if (origin == SeekOrigin.End) position = Interlocked.Read(ref _length) + offset;
            else throw new ArgumentException("Invalid seek origin.");
            if (position < 0) throw new IOException("An attempt was made to move the position before the beginning of the stream.");
            Interlocked.Exchange(ref _position, position);
            return position;
        }

        /// <summary>.NET's: within the capacity, the bytes it grows by zeroed, the position kept within it; a SafeBuffer's stream refuses it.</summary>
        public override void SetLength(long value)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(value));
            if (_buffer != null) throw new NotSupportedException("This operation is not supported for an UnmanagedMemoryStream created from a SafeBuffer.");
            EnsureNotClosed();
            EnsureWriteable();
            if (value > _capacity) throw new IOException("Unable to expand length of this stream beyond its capacity.");
            long position = Interlocked.Read(ref _position);
            long length = Interlocked.Read(ref _length);
            for (long i = length; i < value; i++) _mem[i] = 0;
            Interlocked.Exchange(ref _length, value);
            if (position > value) Interlocked.Exchange(ref _position, value);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            WriteCore(new ReadOnlySpan<byte>(buffer, offset, count));
        }

        /// <summary>.NET's: a class derived from UnmanagedMemoryStream writes a span as Stream does.</summary>
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (GetType() == typeof(UnmanagedMemoryStream)) WriteCore(buffer);
            else base.Write(buffer);
        }

        /// <summary>
        /// .NET's: at the position, not past the capacity; a pointer's stream zeroes the bytes from its length to the position and moves
        /// the length past what was written (a buffer's length is its capacity).
        /// </summary>
        void WriteCore(ReadOnlySpan<byte> buffer)
        {
            EnsureNotClosed();
            EnsureWriteable();
            long position = Interlocked.Read(ref _position);
            long length = Interlocked.Read(ref _length);
            long n = position + buffer.Length;
            if (n < 0) throw new IOException("Stream was too long.");
            if (n > _capacity) throw new NotSupportedException("Unable to expand length of this stream beyond its capacity.");
            if (_buffer == null)
            {
                for (long i = length; i < position; i++) _mem[i] = 0;
                if (n > length) Interlocked.Exchange(ref _length, n);
            }
            if (_buffer != null && _capacity - position < buffer.Length) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
            byte* pointer = null;
            try
            {
                pointer = Acquired();
                byte* to = pointer + position + _offset;
                for (int i = 0; i < buffer.Length; i++) to[i] = buffer[i];
            }
            finally
            {
                Released(pointer);
            }
            Interlocked.Exchange(ref _position, n);
        }

        public override void WriteByte(byte value)
        {
            EnsureNotClosed();
            EnsureWriteable();
            long position = Interlocked.Read(ref _position);
            long length = Interlocked.Read(ref _length);
            long n = position + 1;
            if (position >= length)
            {
                if (n < 0) throw new IOException("Stream was too long.");
                if (n > _capacity) throw new NotSupportedException("Unable to expand length of this stream beyond its capacity.");
                if (_buffer == null)
                {
                    for (long i = length; i < position; i++) _mem[i] = 0;
                    Interlocked.Exchange(ref _length, n);
                }
            }
            byte* pointer = null;
            try
            {
                pointer = Acquired();
                pointer[position + _offset] = value;
            }
            finally
            {
                Released(pointer);
            }
            Interlocked.Exchange(ref _position, n);
        }

        // ----- Asynchronous members, completed at once, as .NET's (TO-DO "Native C#: Stream's Async Members") -----

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            try
            {
                return Task.FromResult(Read(buffer, offset, count));
            }
            catch (Exception e)
            {
                return Task.FromException<int>(e);
            }
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
            try
            {
                return new ValueTask<int>(Read(buffer.Span));
            }
            catch (Exception e)
            {
                return ValueTask.FromException<int>(e);
            }
        }

        /// <summary>.NET's: checked, canceled where the token is, else written at once, what Write throws in the task.</summary>
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try
            {
                Write(buffer, offset, count);
                return Task.CompletedTask;
            }
            catch (Exception e)
            {
                return Task.FromException(e);
            }
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled(cancellationToken);
            try
            {
                Write(buffer.Span);
                return default;
            }
            catch (Exception e)
            {
                return ValueTask.FromException(e);
            }
        }

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            try
            {
                Flush();
                return Task.CompletedTask;
            }
            catch (Exception e)
            {
                return Task.FromException(e);
            }
        }

        /// <summary>Closed: the pointer let go of, the buffer left to its owner.</summary>
        protected override void Dispose(bool disposing)
        {
            _isOpen = false;
            _mem = null;
            base.Dispose(disposing);
        }
    }
}
