// System.IO.RandomAccess in the native core (TO-DO "Native C#: BinaryReader's Rest, BinaryWriter, BufferedStream and RandomAccess"):
// .NET 10's on Windows, measured on the CLR. A file's bytes read and written at offsets through its handle (FileIO.ReadAt and WriteAt,
// overlapped for a handle opened Asynchronous; Windows moves a synchronous handle's file pointer past them, as .NET's), its length read
// (FILE_STANDARD_INFO's end of file) and set (FileIO.SetLength), its buffers flushed to the disk (FlushFileBuffers); .NET's checks in
// its order, a handle that cannot seek (a pipe, a device) refused by all but FlushToDisk. Lists of buffers are read one after another
// until one is not filled, and written one after another. The asynchronous forms check at once, a canceled token's task canceled, what
// they throw in the task; an asynchronous handle is bound to the pool first, as .NET binds it, and its reads and writes are started by
// the calling thread and completed by the binding's callback (FileIO.ReadAsync and WriteAsync, lists one operation at a time:
// ScatterGather; TO-DO "Native C#: FileStream's Asynchronous I/O Completed by the Thread Pool"), a synchronous one's run on the pool.
#nullable enable

namespace System.IO
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Win32.SafeHandles;

    public static unsafe class RandomAccess
    {
        /// <summary>The file's length: FILE_STANDARD_INFO's end of file, as .NET's GetFileLength.</summary>
        public static long GetLength(SafeFileHandle handle)
        {
            ValidateInput(handle, 0);
            bool added = false;
            handle.DangerousAddRef(ref added);
            try
            {
#if UNIX
                NativeCore.DarwinStat st = default;
                if (NativeCore.LibSystem.FStat((int)handle.DangerousGetHandle(), &st) != 0)
                    throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, handle.Path);
                return st.Size;
#else
                byte* info = stackalloc byte[24];
                if (NativeCore.Kernel32.GetFileInformationByHandleEx(handle.DangerousGetHandle(), 1, info, 24) == 0)
                    throw NativeCore.Kernel32.Win32Failure((int)NativeCore.Kernel32.GetLastError(), handle.Path);
                return *(long*)(info + 8);
#endif
            }
            finally
            {
                handle.DangerousRelease();
            }
        }

        /// <summary>The file's end set, after the handle's checks and then the length's.</summary>
        public static void SetLength(SafeFileHandle handle, long length)
        {
            ValidateInput(handle, 0);
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Non-negative number required.");
            bool added = false;
            handle.DangerousAddRef(ref added);
            try
            {
                NativeCore.FileIO.SetLength(handle.DangerousGetHandle(), length, handle.Path);
            }
            finally
            {
                handle.DangerousRelease();
            }
        }

        /// <summary>Up to the span's length read at the offset; 0 at the end of the file.</summary>
        public static int Read(SafeFileHandle handle, Span<byte> buffer, long fileOffset)
        {
            ValidateInput(handle, fileOffset);
            return ReadAtOffset(handle, buffer, fileOffset);
        }

        /// <summary>Into each buffer in turn from the offset on, until one is not filled; the bytes read.</summary>
        public static long Read(SafeFileHandle handle, IReadOnlyList<Memory<byte>> buffers, long fileOffset)
        {
            ValidateInput(handle, fileOffset);
            if (buffers == null) throw new ArgumentNullException(nameof(buffers));
            return ReadScatterAtOffset(handle, buffers, fileOffset);
        }

        /// <summary>The span written at the offset; an empty one writes nothing.</summary>
        public static void Write(SafeFileHandle handle, ReadOnlySpan<byte> buffer, long fileOffset)
        {
            ValidateInput(handle, fileOffset);
            WriteAtOffset(handle, buffer, fileOffset, false);
        }

        /// <summary>Each buffer written in turn from the offset on.</summary>
        public static void Write(SafeFileHandle handle, IReadOnlyList<ReadOnlyMemory<byte>> buffers, long fileOffset)
        {
            ValidateInput(handle, fileOffset);
            if (buffers == null) throw new ArgumentNullException(nameof(buffers));
            WriteGatherAtOffset(handle, buffers, fileOffset, false);
        }

        /// <summary>
        /// On an asynchronous handle, a read started here and completed by the callback of the handle's binding to the pool, a token
        /// canceling it in flight (FileIO.ReadAsync; TO-DO "Native C#: FileStream's Asynchronous I/O Completed by the Thread Pool"); on a
        /// synchronous one, a read on a thread of the pool.
        /// </summary>
        public static ValueTask<int> ReadAsync(SafeFileHandle handle, Memory<byte> buffer, long fileOffset, CancellationToken cancellationToken = default)
        {
            ValidateInput(handle, fileOffset);
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
            handle.EnsureThreadPoolBinding();
            if (handle.IsAsync) return new ValueTask<int>(NativeCore.FileIO.ReadAsync(handle, buffer, fileOffset, true, cancellationToken, null, handle.Path));
            return new ValueTask<int>(Queued(() => ReadAtOffset(handle, buffer.Span, fileOffset), cancellationToken));
        }

        public static ValueTask<long> ReadAsync(SafeFileHandle handle, IReadOnlyList<Memory<byte>> buffers, long fileOffset, CancellationToken cancellationToken = default)
        {
            ValidateInput(handle, fileOffset);
            if (buffers == null) throw new ArgumentNullException(nameof(buffers));
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<long>(cancellationToken);
            handle.EnsureThreadPoolBinding();
            if (handle.IsAsync) return new ValueTask<long>(NativeCore.ScatterGather.ReadAsync(handle, buffers, fileOffset, cancellationToken));
            return new ValueTask<long>(Queued(() => ReadScatterAtOffset(handle, buffers, fileOffset), cancellationToken));
        }

        /// <summary>
        /// The memory written at the offset: to an asynchronous handle by a write started here and completed by the binding's callback,
        /// even an empty one, as .NET's overlapped write is queued whatever its length (a handle that may not write faults the task); to
        /// a synchronous one on the pool.
        /// </summary>
        public static ValueTask WriteAsync(SafeFileHandle handle, ReadOnlyMemory<byte> buffer, long fileOffset, CancellationToken cancellationToken = default)
        {
            ValidateInput(handle, fileOffset);
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled(cancellationToken);
            handle.EnsureThreadPoolBinding();
            if (handle.IsAsync) return new ValueTask(NativeCore.FileIO.WriteAsync(handle, buffer, fileOffset, true, cancellationToken, null, handle.Path));
            return new ValueTask(Queued(() =>
            {
                WriteAtOffset(handle, buffer.Span, fileOffset, false);
                return 0;
            }, cancellationToken));
        }

        public static ValueTask WriteAsync(SafeFileHandle handle, IReadOnlyList<ReadOnlyMemory<byte>> buffers, long fileOffset, CancellationToken cancellationToken = default)
        {
            ValidateInput(handle, fileOffset);
            if (buffers == null) throw new ArgumentNullException(nameof(buffers));
            if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled(cancellationToken);
            handle.EnsureThreadPoolBinding();
            if (handle.IsAsync) return new ValueTask(NativeCore.ScatterGather.WriteAsync(handle, buffers, fileOffset, cancellationToken));
            return new ValueTask(Queued(() =>
            {
                WriteGatherAtOffset(handle, buffers, fileOffset, false);
                return 0;
            }, cancellationToken));
        }

        /// <summary>
        /// The file's buffers written to the disk (FlushFileBuffers), a handle that cannot seek allowed; a handle that may not write, which
        /// Windows refuses, passes as .NET 10's does (measured on the CLR); any other failure .NET's exception with the handle's path.
        /// </summary>
        public static void FlushToDisk(SafeFileHandle handle)
        {
            ValidateInput(handle, 0, allowUnseekableHandles: true);
            bool added = false;
            handle.DangerousAddRef(ref added);
            try
            {
#if UNIX
                if (NativeCore.LibSystem.FSync((int)handle.DangerousGetHandle()) != 0)
                {
                    int err = NativeCore.LibSystem.Errno;
                    if (err != NativeCore.LibSystem.EINVAL && err != NativeCore.LibSystem.ENOTTY && err != NativeCore.LibSystem.EROFS)
                        throw NativeCore.LibSystem.PosixFailure(err, handle.Path);
                }
#else
                if (NativeCore.Kernel32.FlushFileBuffers(handle.DangerousGetHandle()) != 0) return;
                int error = (int)NativeCore.Kernel32.GetLastError();
                if (error != 5) throw NativeCore.Kernel32.Win32Failure(error, handle.Path);
#endif
            }
            finally
            {
                handle.DangerousRelease();
            }
        }

        /// <summary>
        /// .NET's checks, in its order: the handle given, valid, then one that cannot seek closed (ObjectDisposedException) or refused
        /// (NotSupportedException, unless allowed), then the offset not negative.
        /// </summary>
        static void ValidateInput(SafeFileHandle handle, long fileOffset, bool allowUnseekableHandles = false)
        {
            if (handle == null) throw new ArgumentNullException(nameof(handle));
            if (handle.IsInvalid) throw new ArgumentException("Invalid handle.", nameof(handle));
#if UNIX
            bool isDisk = false;
            if (!handle.IsClosed)
            {
                NativeCore.DarwinStat st = default;
                isDisk = NativeCore.LibSystem.FStat((int)handle.DangerousGetHandle(), &st) == 0
                    && (st.Mode & NativeCore.LibSystem.S_IFMT) == NativeCore.LibSystem.S_IFREG;
            }
            if (handle.IsClosed || !isDisk)
#else
            if (handle.IsClosed || NativeCore.Kernel32.GetFileType(handle.DangerousGetHandle()) != 1)
#endif
            {
                if (handle.IsClosed) throw new ObjectDisposedException(null, "Cannot access a closed file.");
                if (!allowUnseekableHandles) throw new NotSupportedException("Stream does not support seeking.");
            }
            else if (fileOffset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fileOffset), "Non-negative number required.");
            }
        }

        /// <summary>
        /// The work on a thread of the pool, canceled where the token is when it would run; what it throws faults the task. The task is
        /// a promise the work completes, held by the work's closure until it is done, so freed with its last reference (TO-DO "Native
        /// C#: The Leaked Tasks of Synchronous Handles' Async Paths": a TaskCompletionSource's was never freed).
        /// </summary>
        static Task<T> Queued<T>(Func<T> work, CancellationToken cancellationToken)
        {
            var promise = new Task<T>(Task.WaitingForActivation, TaskCreationOptions.None, null);
            NativeCore.Pool.Queue(() =>
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    promise.TrySetCanceled(cancellationToken, null);
                    return;
                }
                T result;
                try
                {
                    result = work();
                }
                catch (Exception e)
                {
                    promise.TrySetException(e);
                    return;
                }
                promise.TrySetResult(result);
            });
            return promise;
        }

        static int ReadAtOffset(SafeFileHandle handle, Span<byte> buffer, long fileOffset)
        {
            bool added = false;
            handle.DangerousAddRef(ref added);
            try
            {
                fixed (byte* start = buffer) return NativeCore.FileIO.ReadAt(handle.DangerousGetHandle(), start, buffer.Length, fileOffset, handle.IsAsync, true, handle.Path);
            }
            finally
            {
                handle.DangerousRelease();
            }
        }

        /// <summary>The span written at the offset; an empty one without a write, unless evenEmpty (an asynchronous handle's WriteAsync).</summary>
        static void WriteAtOffset(SafeFileHandle handle, ReadOnlySpan<byte> buffer, long fileOffset, bool evenEmpty)
        {
            if (buffer.IsEmpty && !evenEmpty) return;
            bool added = false;
            handle.DangerousAddRef(ref added);
            try
            {
                fixed (byte* start = buffer) NativeCore.FileIO.WriteAt(handle.DangerousGetHandle(), start, buffer.Length, fileOffset, handle.IsAsync, true, handle.Path);
            }
            finally
            {
                handle.DangerousRelease();
            }
        }

        static long ReadScatterAtOffset(SafeFileHandle handle, IReadOnlyList<Memory<byte>> buffers, long fileOffset)
        {
            long total = 0;
            int count = buffers.Count;
            for (int i = 0; i < count; i++)
            {
                var span = buffers[i].Span;
                int read = ReadAtOffset(handle, span, fileOffset + total);
                total += read;
                if (read != span.Length) break;
            }
            return total;
        }

        static void WriteGatherAtOffset(SafeFileHandle handle, IReadOnlyList<ReadOnlyMemory<byte>> buffers, long fileOffset, bool evenEmpty)
        {
            int count = buffers.Count;
            for (int i = 0; i < count; i++)
            {
                var span = buffers[i].Span;
                WriteAtOffset(handle, span, fileOffset, evenEmpty);
                fileOffset += span.Length;
            }
        }
    }
}

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Win32.SafeHandles;
    /// <summary>
    /// RandomAccess's lists of buffers on an asynchronous handle (TO-DO "Native C#: FileStream's Asynchronous I/O Completed by the Thread
    /// Pool"), as .NET's async methods read and write them: one overlapped operation at a time, each completed by the callback of the
    /// handle's binding to the pool (FileIO.ReadAsync, WriteAsync), the next started by the continuation, so none holds a thread while in flight. Apart
    /// from RandomAccess, whose unsafe context cannot await.
    /// </summary>
    static class ScatterGather
    {
        /// <summary>.NET's ReadScatterAtOffsetMultipleSyscallsAsync: each buffer read in turn until one is not filled; the bytes read.</summary>
        public static async Task<long> ReadAsync(SafeFileHandle handle, IReadOnlyList<Memory<byte>> buffers, long fileOffset, CancellationToken cancellationToken)
        {
            long total = 0;
            int count = buffers.Count;
            for (int i = 0; i < count; i++)
            {
                var buffer = buffers[i];
                int read = await FileIO.ReadAsync(handle, buffer, fileOffset + total, true, cancellationToken, null, handle.Path);
                total += read;
                if (read != buffer.Length) break;
            }
            return total;
        }

        /// <summary>.NET's WriteGatherAtOffsetMultipleSyscallsAsync: each buffer written in turn, an empty one too, as an overlapped write is.</summary>
        public static async Task WriteAsync(SafeFileHandle handle, IReadOnlyList<ReadOnlyMemory<byte>> buffers, long fileOffset, CancellationToken cancellationToken)
        {
            int count = buffers.Count;
            for (int i = 0; i < count; i++)
            {
                var buffer = buffers[i];
                await FileIO.WriteAsync(handle, buffer, fileOffset, true, cancellationToken, null, handle.Path);
                fileOffset += buffer.Length;
            }
        }
    }
}
