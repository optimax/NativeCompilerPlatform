// .NET 10's file handles, FileStreamOptions, symbolic links, encryption and File.ReadLinesAsync on Windows (TO-DO "Native C#: The
// Surface Report's Rest"), ported with .NET's checks in its order, its messages and its exceptions: SafeFileHandle, which
// File.OpenHandle gives and FileStream takes and gives, and the attributes and times read and set through one; FileStreamOptions,
// which File.Open, FileStream, StreamReader and StreamWriter take; links made by CreateSymbolicLinkW and read from their reparse
// points (FSCTL_GET_REPARSE_POINT) or, for the final target, by GetFinalPathNameByHandleW; advapi32's EncryptFileW and
// DecryptFileW; and the lines of a file as an IAsyncEnumerable.
#nullable enable

namespace System.IO
{
    using System;
    /// <summary>.NET's FileStreamOptions: each value checked as it is set, with .NET's messages; Unix's creation mode is not on Windows.</summary>
    public sealed class FileStreamOptions
    {
        FileMode _mode = FileMode.Open;
        FileAccess _access = FileAccess.Read;
        FileShare _share = FileShare.Read;
        FileOptions _options;
        long _preallocationSize;
        int _bufferSize = 4096;

        public FileMode Mode
        {
            get => _mode;
            set
            {
                if (value < FileMode.CreateNew || value > FileMode.Append) throw new ArgumentOutOfRangeException(nameof(value), "Enum value was out of legal range.");
                _mode = value;
            }
        }

        public FileAccess Access
        {
            get => _access;
            set
            {
                if (value < FileAccess.Read || value > FileAccess.ReadWrite) throw new ArgumentOutOfRangeException(nameof(value), "Enum value was out of legal range.");
                _access = value;
            }
        }

        public FileShare Share
        {
            get => _share;
            set
            {
                var plain = value & ~FileShare.Inheritable;
                if (plain < FileShare.None || plain > (FileShare.ReadWrite | FileShare.Delete)) throw new ArgumentOutOfRangeException(nameof(value), "Enum value was out of legal range.");
                _share = value;
            }
        }

        public FileOptions Options
        {
            get => _options;
            set
            {
                if (value != FileOptions.None && (value & ~NativeCore.FileHandles.ValidOptions) != 0) throw new ArgumentOutOfRangeException(nameof(value), "Enum value was out of legal range.");
                _options = value;
            }
        }

        public long PreallocationSize
        {
            get => _preallocationSize;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(value));
                _preallocationSize = value;
            }
        }

        public int BufferSize
        {
            get => _bufferSize;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(value));
                _bufferSize = value;
            }
        }

#if UNIX
        UnixFileMode? _unixCreateMode;
        public UnixFileMode? UnixCreateMode
        {
            get => _unixCreateMode;
            set => _unixCreateMode = value;
        }
#else
        /// <summary>.NET's on Windows: none, and setting one, null too, PlatformNotSupportedException.</summary>
        public UnixFileMode? UnixCreateMode
        {
            get => null;
            set => throw new PlatformNotSupportedException("Unix file modes are not supported on this platform.");
        }
#endif
    }
}

namespace Microsoft.Win32.SafeHandles
{
    using System;
    using System.IO;
    /// <summary>
    /// .NET's SafeFileHandle on Windows: a file's handle, closed by CloseHandle when the last reference to it is let go of; the path
    /// and options of one File.OpenHandle or a FileStream opened, and for one made of a handle the options Windows reports
    /// (NtQueryInformationFile's FileModeInformation), as .NET's. A handle opened Asynchronous is opened for overlapped I/O, as .NET's,
    /// which FileIO reads and writes (TO-DO "Native C#: The File System's Leftovers").
    /// </summary>
    public sealed unsafe class SafeFileHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        readonly string? _path;
        FileOptions _fileOptions = (FileOptions)(-1);

        public SafeFileHandle() : base(true) { }

        public SafeFileHandle(nint preexistingHandle, bool ownsHandle) : base(ownsHandle) => SetHandle(preexistingHandle);

        /// <summary>A handle the core opened, which it owns, of the full path and with the options it was opened with.</summary>
        internal SafeFileHandle(nint handle, string? path, FileOptions options) : base(true)
        {
            SetHandle(handle);
            _path = path;
            _fileOptions = options;
        }

        /// <summary>The full path it was opened with, null for a handle it was given.</summary>
        internal string? Path => _path;

        public bool IsAsync => (GetFileOptions() & FileOptions.Asynchronous) != 0;

#if UNIX
        public override bool IsInvalid => handle < 0;

        internal FileOptions GetFileOptions()
        {
            if (_fileOptions != (FileOptions)(-1)) return _fileOptions;
            return _fileOptions = FileOptions.None;
        }

        internal nint ThreadPoolIo => 0;

        internal void EnsureThreadPoolBinding() { }

        protected override bool ReleaseHandle() => NativeCore.LibSystem.Close((int)handle) == 0;
#else
        /// <summary>.NET's GetFileOptions: the options it was opened with, else those Windows reports of the handle, kept.</summary>
        internal FileOptions GetFileOptions()
        {
            if (_fileOptions != (FileOptions)(-1)) return _fileOptions;
            bool added = false;
            DangerousAddRef(ref added);
            try
            {
                byte* status = stackalloc byte[16];
                uint mode = 0;
                // FileModeInformation (16): the CreateOptions of the handle.
                int ntStatus = NativeCore.NtDll.NtQueryInformationFile(handle, status, &mode, 4, 16);
                if (ntStatus != 0) throw NativeCore.Kernel32.Win32Failure((int)NativeCore.NtDll.RtlNtStatusToDosError(ntStatus), null);
                var result = FileOptions.None;
                // FILE_SYNCHRONOUS_IO_ALERT and _NONALERT, FILE_WRITE_THROUGH, FILE_RANDOM_ACCESS, FILE_SEQUENTIAL_ONLY, FILE_DELETE_ON_CLOSE.
                if ((mode & 0x30) == 0) result |= FileOptions.Asynchronous;
                if ((mode & 0x2) != 0) result |= FileOptions.WriteThrough;
                if ((mode & 0x800) != 0) result |= FileOptions.RandomAccess;
                if ((mode & 0x4) != 0) result |= FileOptions.SequentialScan;
                if ((mode & 0x1000) != 0) result |= FileOptions.DeleteOnClose;
                return _fileOptions = result;
            }
            finally
            {
                DangerousRelease();
            }
        }

        // Windows' thread pool's I/O object of an asynchronous handle, once a FileStream is made of it (EnsureThreadPoolBinding), or 0.
        nint _threadPoolIo;

        /// <summary>The handle's binding to Windows' thread pool, which its asynchronous operations start on (FileIO.Start), or 0.</summary>
        internal nint ThreadPoolIo => _threadPoolIo;

        /// <summary>
        /// .NET's EnsureThreadPoolBindingInitialized (TO-DO "Native C#: Stream's Async Members"): an asynchronous handle bound to Windows'
        /// thread pool once, as .NET binds one when a FileStream is made of it or opens it. A handle bound already by another object (two
        /// SafeFileHandles of one handle) fails with .NET's IOException, disposing this one where it owns the handle. The binding's
        /// callback completes the asynchronous reads and writes started on it (FileIO.Start; TO-DO "Native C#: FileStream's Asynchronous
        /// I/O Completed by the Thread Pool"); the synchronous ones of an asynchronous handle wait on an event whose low bit keeps their
        /// completions off the binding (FileIO.ReadAt and WriteAt). As .NET's, the handle is not set to skip the port on a success.
        /// </summary>
        internal void EnsureThreadPoolBinding()
        {
            if (_threadPoolIo != 0 || !IsAsync) return;
            delegate* unmanaged<void*, void*, void*, uint, nuint, void*, void> callback = &NativeCore.FileIO.Completed;
            nint io = NativeCore.Kernel32.CreateThreadpoolIo(handle, callback, null, 0);
            if (io == 0)
            {
                var inner = new ArgumentException("'handle' has already been bound to the thread pool, or was not opened for asynchronous I/O.", "handle");
                if (OwnsHandle) Dispose();
                throw new IOException("BindHandle for ThreadPool failed on this handle.", inner);
            }
            _threadPoolIo = io;
        }

        /// <summary>
        /// The handle closed, then, where it is bound to the pool, the callbacks of its operations still pending waited for and the binding
        /// closed (TO-DO "Native C#: FileStream's Asynchronous I/O Completed by the Thread Pool"). Closing first lets Windows complete those
        /// operations as it does for a closed handle, as .NET's Dispose does (measured on the CLR: a pipe's pending reads complete as
        /// broken, 0 bytes, where a cancellation would cancel them); waiting means no callback touches a stream once it is disposed, and
        /// the binding is closed with nothing pending on it, as Windows requires. A callback completing its task is not waited for: it
        /// leaves the binding first (FileIO.Finish), so a continuation that disposes the handle on that thread does not wait for itself.
        /// </summary>
        protected override bool ReleaseHandle()
        {
            bool closed = NativeCore.Kernel32.CloseHandle(handle) != 0;
            if (_threadPoolIo != 0)
            {
                NativeCore.Kernel32.WaitForThreadpoolIoCallbacks(_threadPoolIo, 0);
                NativeCore.Kernel32.CloseThreadpoolIo(_threadPoolIo);
                _threadPoolIo = 0;
            }
            return closed;
        }
#endif
    }
}

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Win32.SafeHandles;
    /// <summary>
    /// .NET's RandomAccess.ReadAtOffset and WriteAtOffset on Windows (TO-DO "Native C#: The File System's Leftovers"), which its
    /// FileStream reads and writes by: a disk file at an offset given in an OVERLAPPED (Windows moves a synchronous handle's file pointer
    /// past what it read or wrote, as .NET's), another (a pipe, a device) where it is; on a handle opened for overlapped I/O, the
    /// operation waited for by an event of its own, whose low bit set keeps it from a completion port, as .NET's sync-over-async I/O.
    /// The end of a file and a broken pipe read nothing. The asynchronous reads and writes of a handle opened for overlapped I/O are
    /// started by the calling thread and completed by the callback of the handle's binding to Windows' thread pool, as .NET's
    /// (Start; TO-DO "Native C#: FileStream's Asynchronous I/O Completed by the Thread Pool"), so none holds a thread while in flight.
    /// </summary>
#if UNIX
    static unsafe class FileIO
    {
        public static Task<int> ReadAsync(SafeFileHandle handle, ReadOnlyMemory<byte> buffer, long offset, bool seekable, CancellationToken cancellationToken, FileStream? stream, string? path)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            bool added = false;
            handle.DangerousAddRef(ref added);
            try
            {
                int read;
                fixed (byte* p = buffer.Span)
                    read = ReadAt(handle.DangerousGetHandle(), p, buffer.Length, offset, false, seekable, path);
                if (stream != null && read < buffer.Length) stream.Unadvanced(buffer.Length - read);
                return Task.FromResult(read);
            }
            catch (Exception e) { return Task.FromException<int>(e); }
            finally { handle.DangerousRelease(); }
        }

        public static Task WriteAsync(SafeFileHandle handle, ReadOnlyMemory<byte> buffer, long offset, bool seekable, CancellationToken cancellationToken, FileStream? stream, string? path)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            bool added = false;
            handle.DangerousAddRef(ref added);
            try
            {
                fixed (byte* p = buffer.Span)
                    WriteAt(handle.DangerousGetHandle(), p, buffer.Length, offset, false, seekable, path);
                return Task.CompletedTask;
            }
            catch (Exception e) { return Task.FromException(e); }
            finally { handle.DangerousRelease(); }
        }

        public static int ReadAt(nint handle, byte* buffer, int count, long offset, bool isAsync, bool seekable, string? path)
        {
            if (count == 0) return 0;
            while (true)
            {
                nint read = seekable
                    ? LibSystem.PRead((int)handle, buffer, (nuint)count, offset)
                    : LibSystem.Read((int)handle, buffer, (nuint)count);
                if (read >= 0) return (int)read;
                int err = LibSystem.Errno;
                if (err == LibSystem.EINTR) continue;
                if (err == LibSystem.EPIPE) return 0;
                throw LibSystem.PosixFailure(err, path);
            }
        }

        public static void WriteAt(nint handle, byte* buffer, int count, long offset, bool isAsync, bool seekable, string? path)
        {
            while (count > 0)
            {
                nint written = seekable
                    ? LibSystem.PWrite((int)handle, buffer, (nuint)count, offset)
                    : LibSystem.Write((int)handle, buffer, (nuint)count);
                if (written < 0)
                {
                    int err = LibSystem.Errno;
                    if (err == LibSystem.EINTR) continue;
                    throw LibSystem.PosixFailure(err, path);
                }
                buffer += written;
                offset += written;
                count -= (int)written;
            }
        }

        public static long FilePointer(nint handle, string? path)
        {
            long pos = LibSystem.LSeek((int)handle, 0, LibSystem.SEEK_CUR);
            if (pos < 0) throw LibSystem.PosixFailure(LibSystem.Errno, path);
            return pos;
        }

        public static void SetLength(nint handle, long value, string? path)
        {
            while (true)
            {
                if (LibSystem.FTruncate((int)handle, value) == 0) return;
                int err = LibSystem.Errno;
                if (err == LibSystem.EINTR) continue;
                if (err == LibSystem.EINVAL) throw new ArgumentOutOfRangeException("length", "Specified file length was too large for the file system.");
                throw LibSystem.PosixFailure(err, path);
            }
        }
    }
#else
    static unsafe class FileIO
    {
        const int HandleEof = 38, BrokenPipe = 109, NoData = 232, OperationAborted = 995, IoPending = 997;

        /// <summary>
        /// .NET's RandomAccess.QueueAsyncReadFile and QueueAsyncWriteFile on Windows: an overlapped read into the buffer, or write of it,
        /// at the offset (none for a file without one), started by the calling thread on the handle's binding to the pool
        /// (StartThreadpoolIo, the operation's own OVERLAPPED, which its number follows: FileOperation) and completed by the binding's
        /// callback (Completed, Finish). Where Windows refuses it at once, no callback comes (CancelThreadpoolIo): a read at the end of a
        /// file or of a broken pipe gives 0, anything else the task faulted with .NET's exception of the path, as .NET's. A token that can
        /// be canceled cancels the operation once Windows has it pending (CancelIoEx), as .NET registers it. A stream given has its
        /// position moved back by the bytes that did not come, as .NET's OnIncompleteOperation. The task is made on the calling thread,
        /// in its region, which the operation holds and the callback completes it in: a read's a Task of the bytes, a write's a Task.
        /// </summary>
        public static Task<int> ReadAsync(SafeFileHandle handle, ReadOnlyMemory<byte> buffer, long offset, bool seekable, CancellationToken cancellationToken, FileStream? stream, string? path) =>
            (Task<int>)Start(handle, buffer, offset, seekable, true, cancellationToken, stream, path);

        public static Task WriteAsync(SafeFileHandle handle, ReadOnlyMemory<byte> buffer, long offset, bool seekable, CancellationToken cancellationToken, FileStream? stream, string? path) =>
            Start(handle, buffer, offset, seekable, false, cancellationToken, stream, path);

        static Task Start(SafeFileHandle handle, ReadOnlyMemory<byte> buffer, long offset, bool seekable, bool read, CancellationToken cancellationToken, FileStream? stream, string? path)
        {
            bool added = false;
            handle.DangerousAddRef(ref added);
            var block = (byte*)Kernel32.LocalAlloc(0x40, FileOperation.BlockSize);
            if (block == null)
            {
                handle.DangerousRelease();
                throw new OutOfMemoryException();
            }
#if X86
            *(long*)(block + 8) = seekable ? offset : 0;
#else
            *(long*)(block + 16) = seekable ? offset : 0;
#endif
            var task = read ? new Task<int>(Task.WaitingForActivation, TaskCreationOptions.None, null) : new Task(Task.WaitingForActivation, TaskCreationOptions.None, null);
            var operation = new FileOperation(block, handle.DangerousGetHandle(), buffer, stream, path, cancellationToken, task);
            long key = FileOperations.Add(operation);
#if X86
            *(long*)(block + 24) = key;
#else
            *(long*)(block + 32) = key;
#endif
            NativeRegions.Hold(operation.Region);
            int error = 0;
            try
            {
                nint io = handle.ThreadPoolIo;
                Kernel32.StartThreadpoolIo(io);
                fixed (byte* start = buffer.Span)
                {
                    int done = read ? Kernel32.ReadFile(operation.Handle, start, (uint)buffer.Length, null, (nint)block)
                        : Kernel32.WriteFile(operation.Handle, start, (uint)buffer.Length, null, (nint)block);
                    if (done == 0) error = (int)Kernel32.GetLastError();
                }
                if (error != 0 && error != IoPending) Kernel32.CancelThreadpoolIo(io);
            }
            finally
            {
                handle.DangerousRelease();
            }
            if (error != 0 && error != IoPending)
            {
                FileOperations.Take(key);
                NativeRegions.Release(operation.Region);
                Kernel32.LocalFree((nint)block);
                Object.Free(operation);
                stream?.Unadvanced(buffer.Length);
                if (!read) return Task.FromException(Kernel32.Win32Failure(error, path));
                if (error == HandleEof || error == BrokenPipe) return Task.FromResult(0);
                return Task.FromException<int>(Kernel32.Win32Failure(error, path));
            }
            if (error == IoPending && cancellationToken.CanBeCanceled) operation.Registration = Cancelable(cancellationToken, key);
            if (operation.Release()) Finish(operation, null);
            return task;
        }

        /// <summary>.NET's RegisterForCancellation: the token's cancellation cancels the operation of the number while it is in flight.</summary>
        static CancellationTokenRegistration Cancelable(CancellationToken cancellationToken, long key) => cancellationToken.Register(() => FileOperations.Cancel(key));

        /// <summary>
        /// The binding's callback, on a thread of Windows' pool: the operation its OVERLAPPED names taken out of those in flight, so that a
        /// cancellation no longer reaches it, and finished in the region it was started in once its starting thread is done with it too;
        /// an exception escaping is unhandled, as on .NET's pool. As .NET's, the handle does not skip the port on a success, so this runs
        /// for an operation Windows completed at once too.
        /// </summary>
        [System.Runtime.InteropServices.UnmanagedCallersOnly]
        internal static void Completed(void* instance, void* context, void* overlapped, uint result, nuint transferred, void* io)
        {
#if X86
            var operation = FileOperations.Take(*(long*)((byte*)overlapped + 24));
#else
            var operation = FileOperations.Take(*(long*)((byte*)overlapped + 32));
#endif
            long region = operation.Region;
            NativeRegions.Use(region);
            try
            {
                operation.Error = result;
                operation.Transferred = (int)transferred;
                if (operation.Release()) Finish(operation, instance);
            }
            catch (Exception e)
            {
                Kernel32.ExitProcess(unchecked((uint)Startup.Unhandled(e)));
            }
            NativeRegions.Use(0);
            NativeRegions.Release(region);
        }

        /// <summary>
        /// .NET's OverlappedValueTaskSource.Complete: the cancellation's registration taken back, a stream's position moved back by the
        /// bytes that did not come, the operation's memory freed; then, on the callback's thread once it has left the binding (so that a
        /// continuation disposing the handle there does not wait for this callback), the task completed: the bytes on a success, at the
        /// end of a file, of a broken pipe or of a pipe being closed; canceled on ERROR_OPERATION_ABORTED, with the token where it was
        /// canceled (else the handle was closed), as .NET's ValueTask as a task is; else faulted with .NET's exception of the path.
        /// </summary>
        static void Finish(FileOperation operation, void* instance)
        {
            operation.Registration.Dispose();
            int bytes = operation.Transferred, count = operation.Count;
            if (bytes != count) operation.Stream?.Unadvanced(count - bytes);
            uint error = operation.Error;
            var task = operation.Task;
            var token = operation.Token;
            var path = operation.Path;
            Kernel32.LocalFree((nint)operation.Overlapped);
            Object.Free(operation);
            if (instance != null) Kernel32.DisassociateCurrentThreadFromCallback(instance);
            if (error == 0 || error == HandleEof || error == BrokenPipe || error == NoData)
            {
                if (task is Task<int> read) read.TrySetResult(bytes);
                else task.TrySetCompleted();
            }
            else if (error == OperationAborted)
            {
                var canceled = token.IsCancellationRequested ? new OperationCanceledException(token) : new OperationCanceledException();
                task.TrySetCanceled(canceled.CancellationToken, canceled);
            }
            else task.TrySetException(Kernel32.Win32Failure((int)error, path));
        }

        /// <summary>An OVERLAPPED (20 bytes on Win32: offset at 8, event at 16; 32 bytes on Win64: offset at 16, event at 24).</summary>
        static void Prepare(byte* overlapped, long offset, bool seekable, nint wait)
        {
#if X86
            *(int*)overlapped = 0;
            *(int*)(overlapped + 4) = 0;
            *(long*)(overlapped + 8) = seekable ? offset : 0;
            *(nint*)(overlapped + 16) = wait;
#else
            *(long*)overlapped = 0;
            *(long*)(overlapped + 8) = 0;
            *(long*)(overlapped + 16) = seekable ? offset : 0;
            *(nint*)(overlapped + 24) = wait;
#endif
        }

        /// <summary>An event for an overlapped operation, its low bit set; 0 for a synchronous handle.</summary>
        static nint Event(bool isAsync)
        {
            if (!isAsync) return 0;
            nint wait = Kernel32.CreateEventW(0, 1, 0, null);
            if (wait == 0) throw Kernel32.Failure(null);
            return wait | 1;
        }

        /// <summary>Up to count bytes read at the offset; 0 at the end.</summary>
        public static int ReadAt(nint handle, byte* buffer, int count, long offset, bool isAsync, bool seekable, string? path)
        {
            byte* overlapped = stackalloc byte[32];
            nint wait = Event(isAsync);
            try
            {
                Prepare(overlapped, offset, seekable, wait);
                uint read = 0;
                int error = 0;
                if (Kernel32.ReadFile(handle, buffer, (uint)count, isAsync ? null : &read, isAsync || seekable ? (nint)overlapped : 0) == 0) error = (int)Kernel32.GetLastError();
                if (isAsync && (error == 0 || error == IoPending)) error = Kernel32.GetOverlappedResult(handle, overlapped, &read, 1) != 0 ? 0 : (int)Kernel32.GetLastError();
                if (error == 0) return (int)read;
                if (error == HandleEof || error == BrokenPipe) return 0;
                throw Kernel32.Win32Failure(error, path);
            }
            finally
            {
                if (wait != 0) Kernel32.CloseHandle(wait & ~(nint)1);
            }
        }

        /// <summary>
        /// All count bytes written at the offset, in as many writes as Windows takes; none in one write of nothing, which Windows refuses
        /// where the handle may not write, as .NET's RandomAccess writes an empty buffer to an asynchronous handle (its other callers
        /// write nothing without calling).
        /// </summary>
        public static void WriteAt(nint handle, byte* buffer, int count, long offset, bool isAsync, bool seekable, string? path)
        {
            byte* overlapped = stackalloc byte[32];
            nint wait = Event(isAsync);
            try
            {
                do
                {
                    Prepare(overlapped, offset, seekable, wait);
                    uint written = 0;
                    int error = 0;
                    if (Kernel32.WriteFile(handle, buffer, (uint)count, isAsync ? null : &written, isAsync || seekable ? (nint)overlapped : 0) == 0) error = (int)Kernel32.GetLastError();
                    if (isAsync && (error == 0 || error == IoPending)) error = Kernel32.GetOverlappedResult(handle, overlapped, &written, 1) != 0 ? 0 : (int)Kernel32.GetLastError();
                    if (error != 0) throw Kernel32.Win32Failure(error, path);
                    buffer += written;
                    offset += written;
                    count -= (int)written;
                } while (count > 0);
            }
            finally
            {
                if (wait != 0) Kernel32.CloseHandle(wait & ~(nint)1);
            }
        }

        /// <summary>A handle's file pointer, as .NET's FileStreamHelpers.Seek of 0 from the current place gives it.</summary>
        public static long FilePointer(nint handle, string? path)
        {
            long position;
            if (Kernel32.SetFilePointerEx(handle, 0, &position, 1) == 0) throw Kernel32.Failure(path);
            return position;
        }

        /// <summary>
        /// .NET's RandomAccess.SetFileLength, which its FileStream sets the length by: the end of the file set (FileEndOfFileInfo); too large
        /// a length is ArgumentOutOfRangeException of 'length', for FileStream.SetLength too (measured on the CLR).
        /// </summary>
        public static void SetLength(nint handle, long value, string? path)
        {
            if (Kernel32.SetFileInformationByHandle(handle, 6, (byte*)&value, 8) != 0) return;
            int error = (int)Kernel32.GetLastError();
            if (error == 87) throw new ArgumentOutOfRangeException("length", "Specified file length was too large for the file system.");
            throw Kernel32.Win32Failure(error, path);
        }
    }

    /// <summary>
    /// One asynchronous read or write in flight (FileIO.Start), .NET's OverlappedValueTaskSource: its block of native memory (the
    /// OVERLAPPED, then the operation's number, which the callback finds it by), the handle's value, the buffer (held, so that its array
    /// lives until the operation completes), the stream whose position it moved, the path for an error, the token and its registration,
    /// the task, and the region it was started in. Its starting thread and its callback each hold it: the last to let go finishes it.
    /// </summary>
    sealed unsafe class FileOperation
    {
#if X86
        public const int BlockSize = 32;
#else
        public const int BlockSize = 40;
#endif

        public readonly byte* Overlapped;
        public readonly nint Handle;
        public readonly ReadOnlyMemory<byte> Buffer;
        public readonly int Count;
        public readonly FileStream? Stream;
        public readonly string? Path;
        public readonly CancellationToken Token;
        // A read's Task of the bytes, a write's Task, as .NET's.
        public readonly Task Task;
        public readonly long Region = NativeRegions.Current();
        public CancellationTokenRegistration Registration;
        public uint Error;
        public int Transferred;
        int _holds = 2;

        public FileOperation(byte* overlapped, nint handle, ReadOnlyMemory<byte> buffer, FileStream? stream, string? path, CancellationToken token, Task task)
        {
            Overlapped = overlapped;
            Handle = handle;
            Buffer = buffer;
            Count = buffer.Length;
            Stream = stream;
            Path = path;
            Token = token;
            Task = task;
        }

        /// <summary>A hold let go of: whether it was the last.</summary>
        public bool Release() => Interlocked.Decrement(ref _holds) == 0;
    }

    /// <summary>
    /// The asynchronous file operations in flight, by the number each one's OVERLAPPED carries, under one lock: the binding's callback
    /// takes an operation out as it completes, and a cancellation reaches one only while it is in, so never once it is freed. The table
    /// is made outside any region and freed once empty, so that it holds nothing while nothing is in flight.
    /// </summary>
    static unsafe class FileOperations
    {
        static nint s_lock;
        static Dictionary<long, FileOperation>? s_operations;
        static long s_lastKey;

        public static long Add(FileOperation operation)
        {
            long key = Interlocked.Increment(ref s_lastKey);
            fixed (nint* l = &s_lock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
                long outside = Lasting.Begin();
                (s_operations ??= new Dictionary<long, FileOperation>()).Add(key, operation);
                Lasting.End(outside);
                Kernel32.ReleaseSRWLockExclusive(l);
            }
            return key;
        }

        public static FileOperation Take(long key)
        {
            fixed (nint* l = &s_lock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
                var operations = s_operations!;
                var operation = operations[key];
                operations.Remove(key);
                if (operations.Count == 0)
                {
                    s_operations = null;
                    Object.Free(operations);
                }
                Kernel32.ReleaseSRWLockExclusive(l);
                return operation;
            }
        }

        /// <summary>The operation of the number canceled (CancelIoEx of its OVERLAPPED) where it is still in flight.</summary>
        public static void Cancel(long key)
        {
            fixed (nint* l = &s_lock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
                if (s_operations != null && s_operations.TryGetValue(key, out var operation)) Kernel32.CancelIoEx(operation.Handle, operation.Overlapped);
                Kernel32.ReleaseSRWLockExclusive(l);
            }
        }
    }
#endif

    /// <summary>
    /// .NET's FileStreamHelpers and SafeFileHandle.Open on Windows: the arguments of a file to open checked as .NET checks them, the
    /// file opened by CreateFileW and preallocated, and FILE_BASIC_INFO of a handle read and written, a reference held around the call
    /// as .NET's marshaller holds one.
    /// </summary>
    static unsafe class FileHandles
    {
        public const FileOptions ValidOptions = FileOptions.WriteThrough | FileOptions.Asynchronous | FileOptions.RandomAccess | FileOptions.DeleteOnClose
            | FileOptions.SequentialScan | FileOptions.Encrypted | (FileOptions)0x20000000;

        /// <summary>.NET's FileStreamHelpers.ValidateArguments: the path, the enums' ranges, the sizes, then the combinations.</summary>
        public static void ValidateArguments(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize, FileOptions options, long preallocationSize)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(path));
            var plainShare = share & ~FileShare.Inheritable;
            string? badArgument = null;
            if (mode < FileMode.CreateNew || mode > FileMode.Append) badArgument = nameof(mode);
            else if (access < FileAccess.Read || access > FileAccess.ReadWrite) badArgument = nameof(access);
            else if (plainShare < FileShare.None || plainShare > (FileShare.ReadWrite | FileShare.Delete)) badArgument = nameof(share);
            if (badArgument != null) throw new ArgumentOutOfRangeException(badArgument, "Enum value was out of legal range.");
            if (options != FileOptions.None && (options & ~ValidOptions) != 0) throw new ArgumentOutOfRangeException(nameof(options), "Enum value was out of legal range.");
            if (bufferSize < 0) throw new ArgumentOutOfRangeException(nameof(bufferSize), "Non-negative number required.");
            if (preallocationSize < 0) throw new ArgumentOutOfRangeException(nameof(preallocationSize), "Non-negative number required.");
            if ((access & FileAccess.Write) == 0 && (mode == FileMode.Truncate || mode == FileMode.CreateNew || mode == FileMode.Create || mode == FileMode.Append))
                throw new ArgumentException("Combining FileMode: " + mode + " with FileAccess: " + access + " is invalid.", nameof(access));
            if ((access & FileAccess.Read) != 0 && mode == FileMode.Append) throw new ArgumentException("Append access can be requested only in write-only mode.", nameof(access));
            if (preallocationSize > 0) ValidatePreallocation(mode, access);
        }

        /// <summary>.NET's FileStream of FileStreamOptions: the combinations, named as the options, then the preallocation's.</summary>
        public static void ValidateOptions(FileStreamOptions options)
        {
            var (mode, access) = (options.Mode, options.Access);
            if ((access & FileAccess.Read) != 0 && mode == FileMode.Append) throw new ArgumentException("Append access can be requested only in write-only mode.", nameof(options));
            if ((access & FileAccess.Write) == 0 && (mode == FileMode.Truncate || mode == FileMode.CreateNew || mode == FileMode.Create || mode == FileMode.Append))
                throw new ArgumentException("Combining FileMode: " + mode + " with FileAccess: " + access + " is invalid.", nameof(options));
            if (options.PreallocationSize > 0) ValidatePreallocation(mode, access);
        }

        /// <summary>.NET's: space preallocated only for a file written that is made new.</summary>
        static void ValidatePreallocation(FileMode mode, FileAccess access)
        {
            if ((access & FileAccess.Write) == 0) throw new ArgumentException("Preallocation size can be requested only in write mode.", nameof(access));
            if (mode != FileMode.Create && mode != FileMode.CreateNew) throw new ArgumentException("Preallocation size can be requested only for new files.", nameof(mode));
        }

        /// <summary>
        /// .NET's SafeFileHandle.Open on Windows: CreateFileW with the mode (Append as OpenOrCreate), the access, the share (an inheritable
        /// handle for FileShare.Inheritable) and the options as flags (Asynchronous is FILE_FLAG_OVERLAPPED, whose I/O FileIO does), then
        /// the space preallocated; a drive's root not found is access denied, as .NET's.
        /// </summary>
        public static nint Open(string fullPath, FileMode mode, FileAccess access, FileShare share, FileOptions options, long preallocationSize)
        {
#if UNIX
            int flags = access switch
            {
                FileAccess.Read => LibSystem.O_RDONLY,
                FileAccess.Write => LibSystem.O_WRONLY,
                _ => LibSystem.O_RDWR,
            };
            if ((share & FileShare.Inheritable) == 0) flags |= LibSystem.O_CLOEXEC;
            switch (mode)
            {
                case FileMode.CreateNew: flags |= LibSystem.O_CREAT | LibSystem.O_EXCL; break;
                case FileMode.Create: flags |= LibSystem.O_CREAT | LibSystem.O_TRUNC; break;
                case FileMode.OpenOrCreate: flags |= LibSystem.O_CREAT; break;
                case FileMode.Truncate: flags |= LibSystem.O_TRUNC; break;
                case FileMode.Append: flags |= LibSystem.O_CREAT | LibSystem.O_APPEND; break;
            }
            var utf8 = LibSystem.ToUtf8(fullPath);
            int fd;
            fixed (byte* p = utf8)
            {
                while (true)
                {
                    fd = LibSystem.Open(p, flags, 0x1B6u /* 0666 */);
                    if (fd >= 0 || LibSystem.Errno != LibSystem.EINTR) break;
                }
            }
            if (fd < 0) throw LibSystem.PosixFailure(LibSystem.Errno, fullPath);
            if ((options & FileOptions.DeleteOnClose) != 0)
                fixed (byte* p = utf8) LibSystem.Unlink(p);
            if (preallocationSize > 0)
            {
                if (LibSystem.FTruncate(fd, preallocationSize) != 0)
                {
                    int err = LibSystem.Errno;
                    LibSystem.Close(fd);
                    fixed (byte* p = utf8) LibSystem.Unlink(p);
                    throw LibSystem.PosixFailure(err, fullPath);
                }
            }
            return fd;
#else
            uint desired = ((access & FileAccess.Read) != 0 ? Kernel32.GenericRead : 0) | ((access & FileAccess.Write) != 0 ? Kernel32.GenericWrite : 0);
            uint disposition = mode == FileMode.Append ? 4u : (uint)mode;
            // SECURITY_SQOS_PRESENT | SECURITY_ANONYMOUS, as .NET opens every file; the options as the flags.
            uint flags = (uint)options | 0x100000u;
            var attributes = new long[3];
            attributes[0] = 24;
            attributes[2] = (share & FileShare.Inheritable) != 0 ? 1 : 0;
            var text = Kernel32.Text(fullPath);
            nint handle;
            fixed (long* security = attributes)
            fixed (char* name = text)
                handle = Kernel32.CreateFileW(name, desired, (uint)(share & ~FileShare.Inheritable), (nint)security, disposition, flags, 0);
            if (handle == -1)
            {
                int error = (int)Kernel32.GetLastError();
                if (error == 3 && fullPath.Length == StaticPathMembers.GetRootLength(StaticPathMembers.Span(fullPath))) error = 5;
                throw Kernel32.Win32Failure(error, fullPath);
            }
            if (preallocationSize > 0) Preallocate(fullPath, preallocationSize, handle);
            return handle;
#endif
        }

#if !UNIX
        /// <summary>
        /// .NET's Preallocate: FILE_ALLOCATION_INFO set by SetFileInformationByHandle; where the disk is full or the file would be too
        /// large (measured on the CLR: a size past what the volume allows), the handle closed, the file deleted and .NET's IOException
        /// thrown; any other failure passed over.
        /// </summary>
        static void Preallocate(string fullPath, long preallocationSize, nint handle)
        {
            long size = preallocationSize;
            if (Kernel32.SetFileInformationByHandle(handle, 5, (byte*)&size, 8) != 0) return;
            int error = (int)Kernel32.GetLastError();
            // ERROR_DISK_FULL; ERROR_FILE_TOO_LARGE, and ERROR_INVALID_PARAMETER, which Windows gives for a size past the largest file, as .NET 10 reads it.
            if (error != 112 && error != 223 && error != 87) return;
            Kernel32.CloseHandle(handle);
            var text = Kernel32.Text(fullPath);
            fixed (char* name = text) Kernel32.DeleteFileW(name);
            throw new IOException("Failed to create '" + fullPath + "' with allocation size '" + preallocationSize + "' because " + (error == 112 ? "the disk was full." : "the file was too large."));
        }
#endif

        /// <summary>.NET's FileStream.ValidateHandle: a valid handle, the access's range, the buffer size, then a closed handle.</summary>
        public static void ValidateHandle(SafeFileHandle handle, FileAccess access, int bufferSize)
        {
            if (handle.IsInvalid) throw new ArgumentException("Invalid handle.", nameof(handle));
            if (access < FileAccess.Read || access > FileAccess.ReadWrite) throw new ArgumentOutOfRangeException(nameof(access), "Enum value was out of legal range.");
            if (bufferSize < 0) throw new ArgumentOutOfRangeException(nameof(bufferSize), "Non-negative number required.");
            if (handle.IsClosed) throw new ObjectDisposedException(null, "Cannot access a closed file.");
        }

#if UNIX
        public static DateTime UtcTime(SafeFileHandle fileHandle, int offset)
        {
            bool added = false;
            fileHandle.DangerousAddRef(ref added);
            try
            {
                DarwinStat st = default;
                if (LibSystem.FStat((int)fileHandle.DangerousGetHandle(), &st) != 0)
                    throw LibSystem.PosixFailure(LibSystem.Errno, fileHandle.Path);
                long ticks = offset switch
                {
                    0 => LibSystem.UnixTimeToUtcTicks(st.BirthTimeSec, st.BirthTimeNSec),
                    8 => LibSystem.UnixTimeToUtcTicks(st.ATimeSec, st.ATimeNSec),
                    _ => LibSystem.UnixTimeToUtcTicks(st.MTimeSec, st.MTimeNSec),
                };
                return new DateTime(ticks, DateTimeKind.Utc);
            }
            finally { fileHandle.DangerousRelease(); }
        }

        public static FileAttributes Attributes(SafeFileHandle fileHandle)
        {
            bool added = false;
            fileHandle.DangerousAddRef(ref added);
            try
            {
                DarwinStat st = default;
                if (LibSystem.FStat((int)fileHandle.DangerousGetHandle(), &st) != 0)
                    throw LibSystem.PosixFailure(LibSystem.Errno, fileHandle.Path);
                return LibSystem.AttributesFromStat(in st);
            }
            finally { fileHandle.DangerousRelease(); }
        }

        public static void SetBasicInfo(SafeFileHandle fileHandle, long creationTime, long lastAccessTime, long lastWriteTime, uint fileAttributes)
        {
            bool added = false;
            fileHandle.DangerousAddRef(ref added);
            try
            {
                int fd = (int)fileHandle.DangerousGetHandle();
                if (lastAccessTime != 0 || lastWriteTime != 0)
                {
                    DarwinStat st = default;
                    if (LibSystem.FStat(fd, &st) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fileHandle.Path);
                    DarwinTimeVal* tv = stackalloc DarwinTimeVal[2];
                    tv[0] = lastAccessTime != 0
                        ? LibSystem.UtcTicksToTimeVal(DateTime.FromFileTimeUtc(lastAccessTime).Ticks)
                        : new DarwinTimeVal { TvSec = st.ATimeSec, TvUSec = (int)(st.ATimeNSec / 1000) };
                    tv[1] = lastWriteTime != 0
                        ? LibSystem.UtcTicksToTimeVal(DateTime.FromFileTimeUtc(lastWriteTime).Ticks)
                        : new DarwinTimeVal { TvSec = st.MTimeSec, TvUSec = (int)(st.MTimeNSec / 1000) };
                    if (LibSystem.FUTimes(fd, tv) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fileHandle.Path);
                }
                if (fileAttributes != 0)
                {
                    DarwinStat st = default;
                    if (LibSystem.FStat(fd, &st) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, fileHandle.Path);
                    uint mode = (uint)(st.Mode & 0x0FFF);
                    if ((fileAttributes & (uint)FileAttributes.ReadOnly) != 0) mode &= ~0x92u;
                    else mode |= 0x80u;
                    LibSystem.FChMod(fd, mode);
                }
            }
            finally { fileHandle.DangerousRelease(); }
        }
#else
        /// <summary>.NET's FileSystem.GetFileBasicInfo: FILE_BASIC_INFO of the handle (its times at 0, 8, 16 and 24, its attributes at 32).</summary>
        public static void GetBasicInfo(SafeFileHandle fileHandle, byte* info)
        {
            bool added = false;
            fileHandle.DangerousAddRef(ref added);
            try
            {
                if (Kernel32.GetFileInformationByHandleEx(fileHandle.DangerousGetHandle(), 0, info, 40) == 0)
                    throw Kernel32.Win32Failure((int)Kernel32.GetLastError(), fileHandle.Path);
            }
            finally
            {
                fileHandle.DangerousRelease();
            }
        }

        /// <summary>The UTC time at an offset of the handle's FILE_BASIC_INFO.</summary>
        public static DateTime UtcTime(SafeFileHandle fileHandle, int offset)
        {
            byte* info = stackalloc byte[40];
            GetBasicInfo(fileHandle, info);
            return DateTime.FromFileTimeUtc(*(long*)(info + offset));
        }

        public static FileAttributes Attributes(SafeFileHandle fileHandle)
        {
            byte* info = stackalloc byte[40];
            GetBasicInfo(fileHandle, info);
            return (FileAttributes)(*(int*)(info + 32));
        }

        /// <summary>.NET's FileSystem.SetFileTime of a handle: FILE_BASIC_INFO set, its times and attributes that are 0 left as they are.</summary>
        public static void SetBasicInfo(SafeFileHandle fileHandle, long creationTime, long lastAccessTime, long lastWriteTime, uint fileAttributes)
        {
            byte* info = stackalloc byte[40];
            for (int i = 0; i < 40; i++) info[i] = 0;
            *(long*)info = creationTime;
            *(long*)(info + 8) = lastAccessTime;
            *(long*)(info + 16) = lastWriteTime;
            *(uint*)(info + 32) = fileAttributes;
            bool added = false;
            fileHandle.DangerousAddRef(ref added);
            try
            {
                if (Kernel32.SetFileInformationByHandle(fileHandle.DangerousGetHandle(), 0, info, 40) == 0)
                    throw Kernel32.Win32Failure((int)Kernel32.GetLastError(), fileHandle.Path);
            }
            finally
            {
                fileHandle.DangerousRelease();
            }
        }
#endif
    }

    /// <summary>
    /// .NET's symbolic links on Windows (FileSystem.Windows' CreateSymbolicLink, ResolveLinkTarget, GetLinkTarget): made by
    /// CreateSymbolicLinkW, unprivileged where Windows allows it (Developer Mode); read from the reparse point, a symbolic link's or a
    /// mount point's substitute name (a relative one joined to the link's directory where a full path is asked for); the final target
    /// by GetFinalPathNameByHandleW of the link opened, or, where the target cannot be reached, by following the links one by one.
    /// </summary>
    static unsafe class FileLinks
    {
        const uint ReparseTagSymlink = 0xA000000C, ReparseTagMountPoint = 0xA0000003;

        /// <summary>.NET's FileSystem.VerifyValidPath.</summary>
        public static void VerifyValidPath(string path, string argName)
        {
            if (path == null) throw new ArgumentNullException(argName);
            if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", argName);
            if (path.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", argName);
        }

        /// <summary>.NET's Interop.Kernel32.CreateSymbolicLink: the paths as given, the error of the link's path as given.</summary>
        public static void Create(string path, string pathToTarget, bool isDirectory)
        {
#if UNIX
            var target = LibSystem.ToUtf8(pathToTarget);
            var link = LibSystem.ToUtf8(path);
            fixed (byte* t = target)
            fixed (byte* l = link)
                if (LibSystem.Symlink(t, l) != 0) throw LibSystem.PosixFailure(LibSystem.Errno, path, isDirectory);
#else
            var link = Kernel32.Text(StaticPathMembers.EnsureExtendedPrefixIfNeeded(path));
            var target = Kernel32.Text(StaticPathMembers.EnsureExtendedPrefixIfNeeded(pathToTarget));
            // RTL_OSVERSIONINFOEXW: the major version at 4, the build at 12; SYMBOLIC_LINK_FLAG_ALLOW_UNPRIVILEGED_CREATE from Windows 10's build 14972.
            byte* version = stackalloc byte[276];
            for (int i = 0; i < 276; i++) version[i] = 0;
            *(uint*)version = 276;
            NtDll.RtlGetVersion(version);
            int major = *(int*)(version + 4), build = *(int*)(version + 12);
            uint flags = major >= 11 || major == 10 && build >= 14972 ? 2u : 0u;
            if (isDirectory) flags |= 1;
            byte made;
            fixed (char* l = link)
            fixed (char* t = target)
                made = Kernel32.CreateSymbolicLinkW(l, t, flags);
            if (made == 0) throw Kernel32.Win32Failure((int)Kernel32.GetLastError(), path);
#endif
        }

        public static FileSystemInfo? ResolveLinkTarget(string linkPath, bool returnFinalTarget, bool isDirectory)
        {
            var targetPath = returnFinalTarget ? GetFinalLinkTarget(linkPath, isDirectory) : GetImmediateLinkTarget(linkPath, isDirectory, true, true);
            if (targetPath == null) return null;
            return isDirectory ? new DirectoryInfo(targetPath) : new FileInfo(targetPath);
        }

        public static string? GetLinkTarget(string linkPath, bool isDirectory) => GetImmediateLinkTarget(linkPath, isDirectory, false, false);

#if UNIX
        static string? GetImmediateLinkTarget(string linkPath, bool isDirectory, bool throwOnError, bool returnFullPath)
        {
            var utf8 = LibSystem.ToUtf8(linkPath);
            byte* buf = stackalloc byte[4096];
            nint len;
            fixed (byte* p = utf8) len = LibSystem.ReadLink(p, buf, 4096);
            if (len < 0)
            {
                int err = LibSystem.Errno;
                if (err == LibSystem.EINVAL) return null;
                if (!throwOnError) return null;
                throw LibSystem.PosixFailure(err, linkPath, isDirectory);
            }
            var target = LibSystem.FromUtf8(buf, (int)len);
            if (returnFullPath && target.Length > 0 && target[0] != '/')
                return StaticPathMembers.GetFullPath(target, Path.GetDirectoryName(StaticPathMembers.GetFullPath(linkPath)) ?? "/");
            return target;
        }

        static string? GetFinalLinkTarget(string linkPath, bool isDirectory)
        {
            var immediate = GetImmediateLinkTarget(linkPath, isDirectory, true, true);
            if (immediate == null) return null;
            var utf8 = LibSystem.ToUtf8(linkPath);
            byte* resolved = stackalloc byte[4096];
            fixed (byte* p = utf8)
            {
                byte* rp = LibSystem.RealPath(p, resolved);
                if (rp != null) return LibSystem.FromUtf8(rp);
            }
            string current = immediate;
            for (int depth = 0; depth < 64; depth++)
            {
                var next = GetImmediateLinkTarget(current, isDirectory, false, true);
                if (next == null) break;
                current = next;
            }
            return current;
        }
#else
        /// <summary>The path opened without access, any sharing, as .NET's OpenSafeFileHandle opens it, its extended prefix where it needs one.</summary>
        static nint OpenLink(string path, uint flags)
        {
            var text = Kernel32.Text(StaticPathMembers.EnsureExtendedPrefixIfNeeded(path));
            fixed (char* name = text) return Kernel32.CreateFileW(name, 0, 7, 0, 3, flags, 0);
        }

        /// <summary>.NET's GetImmediateLinkTarget: the reparse point's target, absolute or relative; null where it is not a link.</summary>
        static string? GetImmediateLinkTarget(string linkPath, bool isDirectory, bool throwOnError, bool returnFullPath)
        {
            // FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OPEN_REPARSE_POINT.
            var handle = OpenLink(linkPath, 0x02200000);
            if (handle == -1)
            {
                if (!throwOnError) return null;
                int error = (int)Kernel32.GetLastError();
                if (isDirectory && error == 2) error = 3;
                throw Kernel32.Win32Failure(error, linkPath);
            }
            try
            {
                // FSCTL_GET_REPARSE_POINT into MAXIMUM_REPARSE_DATA_BUFFER_SIZE bytes.
                const int size = 16 * 1024;
                byte* data = stackalloc byte[size];
                uint returned;
                if (Kernel32.DeviceIoControl(handle, 0x000900A8, null, 0, data, size, &returned, 0) == 0)
                {
                    if (!throwOnError) return null;
                    int error = (int)Kernel32.GetLastError();
                    // ERROR_NOT_A_REPARSE_POINT.
                    if (error == 4390) return null;
                    throw Kernel32.Win32Failure(error, linkPath);
                }
                uint tag = *(uint*)data;
                int substituteOffset = *(ushort*)(data + 8), substituteLength = *(ushort*)(data + 10);
                if (tag == ReparseTagSymlink)
                {
                    // SymbolicLinkReparseBuffer: 20 bytes, its Flags at 16 (SYMLINK_FLAG_RELATIVE).
                    var target = new string((char*)(data + 20 + substituteOffset), 0, substituteLength / 2);
                    bool isRelative = (*(uint*)(data + 16) & 1) != 0;
                    if (!isRelative)
                    {
                        if (target.StartsWith("\\??\\UNC\\", StringComparison.Ordinal)) return StaticPathMembers.Join(StaticPathMembers.Span("\\\\"), StaticPathMembers.Span(target.Substring(8)));
                        return target.Substring(4);
                    }
                    if (returnFullPath) return StaticPathMembers.Join(StaticPathMembers.GetDirectoryName(StaticPathMembers.Span(linkPath)), StaticPathMembers.Span(target));
                    return target;
                }
                if (tag == ReparseTagMountPoint)
                {
                    // MountPointReparseBuffer: 16 bytes; its target is absolute, \??\ before it.
                    var target = new string((char*)(data + 16 + substituteOffset), 0, substituteLength / 2);
                    return target.Substring(4);
                }
                return null;
            }
            finally
            {
                Kernel32.CloseHandle(handle);
            }
        }

        /// <summary>.NET's GetFinalLinkTarget: null for what is not a symbolic link or mount point (FindFirstFileW's data), else the final path.</summary>
        static string? GetFinalLinkTarget(string linkPath, bool isDirectory)
        {
            byte* data = stackalloc byte[592];
            var text = Kernel32.Text(StaticPathMembers.TrimEndingDirectorySeparator(linkPath));
            nint find;
            fixed (char* name = text) find = Kernel32.FindFirstFileW(name, data);
            if (find == -1)
            {
                int error = (int)Kernel32.GetLastError();
                if (isDirectory && error == 2) error = 3;
                throw Kernel32.Win32Failure(error, linkPath);
            }
            Kernel32.FindClose(find);
            // WIN32_FIND_DATAW: the attributes at 0, dwReserved0 (the reparse tag) at 36.
            uint attributes = *(uint*)data, reparseTag = *(uint*)(data + 36);
            if ((attributes & 0x400) == 0 || reparseTag != ReparseTagSymlink && reparseTag != ReparseTagMountPoint) return null;
            // OPEN_EXISTING | FILE_FLAG_BACKUP_SEMANTICS as the flags, as .NET passes them.
            var handle = OpenLink(linkPath, 0x02000003);
            if (handle == -1)
            {
                int error = (int)Kernel32.GetLastError();
                if (FileSystemData.IsPathUnreachableError(error)) return GetFinalLinkTargetSlow(linkPath, isDirectory);
                throw Kernel32.Win32Failure(error, linkPath);
            }
            try
            {
                var buffer = new char[4096];
                uint result;
                fixed (char* chars = buffer) result = Kernel32.GetFinalPathNameByHandleW(handle, chars, (uint)buffer.Length, 0);
                if (result > buffer.Length)
                {
                    buffer = new char[result];
                    fixed (char* chars = buffer) result = Kernel32.GetFinalPathNameByHandleW(handle, chars, (uint)buffer.Length, 0);
                }
                if (result == 0) throw Kernel32.Win32Failure((int)Kernel32.GetLastError(), linkPath);
                // Its extended prefix (\\?\) dropped unless the link's path has one.
                int start = StaticPathMembers.IsExtendedPath(linkPath) ? 0 : 4;
                return new string(buffer, start, (int)result - start);
            }
            finally
            {
                Kernel32.CloseHandle(handle);
            }
        }

        /// <summary>A broken link's final target: the links followed one by one, the last target found.</summary>
        static string? GetFinalLinkTargetSlow(string linkPath, bool isDirectory)
        {
            var current = GetImmediateLinkTarget(linkPath, isDirectory, false, true);
            string? previous = null;
            while (current != null)
            {
                previous = current;
                current = GetImmediateLinkTarget(current, isDirectory, false, true);
            }
            return previous;
        }
#endif
    }

    /// <summary>.NET's File.Encrypt and Decrypt on Windows: advapi32's EncryptFileW and DecryptFileW of the full path.</summary>
    static unsafe class FileEncryption
    {
#if UNIX
        public static void Encrypt(string path) => throw new PlatformNotSupportedException("File encryption is not supported on this platform.");
        public static void Decrypt(string path) => throw new PlatformNotSupportedException("File encryption is not supported on this platform.");
#else
        public static void Encrypt(string path)
        {
            var fullPath = StaticPathMembers.GetFullPath(path);
            var text = Kernel32.Text(StaticPathMembers.EnsureExtendedPrefixIfNeeded(fullPath));
            int done;
            fixed (char* name = text) done = Advapi32.EncryptFileW(name);
            if (done == 0) ThrowEncryptDecryptFail(fullPath);
        }

        public static void Decrypt(string path)
        {
            var fullPath = StaticPathMembers.GetFullPath(path);
            var text = Kernel32.Text(StaticPathMembers.EnsureExtendedPrefixIfNeeded(fullPath));
            int done;
            fixed (char* name = text) done = Advapi32.DecryptFileW(name, 0);
            if (done == 0) ThrowEncryptDecryptFail(fullPath);
        }

        /// <summary>
        /// .NET's ThrowExceptionEncryptDecryptFail: access denied on a volume that does not support encryption (GetVolumeInformationW's
        /// FILE_SUPPORTS_ENCRYPTION) is NotSupportedException; else the error's exception of the path.
        /// </summary>
        static void ThrowEncryptDecryptFail(string fullPath)
        {
            int error = (int)Kernel32.GetLastError();
            if (error == 5)
            {
                var name = NormalizeDriveName(StaticPathMembers.GetPathRoot(fullPath)!);
                var text = Kernel32.Text(name);
                uint fileSystemFlags;
                int read;
                fixed (char* root = text) read = Kernel32.GetVolumeInformationW(root, null, 0, null, null, &fileSystemFlags, null, 0);
                if (read == 0) throw Kernel32.Win32Failure((int)Kernel32.GetLastError(), name);
                if ((fileSystemFlags & 0x20000) == 0) throw new NotSupportedException("File encryption is not supported on this platform.");
            }
            throw Kernel32.Win32Failure(error, fullPath);
        }

        /// <summary>.NET's DriveInfoInternal.NormalizeDriveName: a drive's root with its separator; a share's is not a drive.</summary>
        static string NormalizeDriveName(string driveName)
        {
            string? name;
            if (driveName.Length == 1) name = driveName + ":\\";
            else
            {
                name = StaticPathMembers.GetPathRoot(driveName);
                if (string.IsNullOrEmpty(name) || name.StartsWith("\\\\", StringComparison.Ordinal))
                    throw new ArgumentException("Drive name must be a root directory (i.e. 'C:\\') or a drive letter ('C').", nameof(driveName));
            }
            if (name.Length == 2 && name[1] == ':') name += "\\";
            char letter = driveName[0];
            if (!(letter >= 'A' && letter <= 'Z' || letter >= 'a' && letter <= 'z'))
                throw new ArgumentException("Drive name must be a root directory (i.e. 'C:\\') or a drive letter ('C').", nameof(driveName));
            return name;
        }
#endif
    }

    /// <summary>
    /// The lines of File.ReadLinesAsync, as .NET's async iterator gives them: the reader opened at the call, read with a token linked from
    /// the call's and the enumerator's (a canceled one throwing where the reader must read the file, as StreamReader's ReadLineAsync
    /// does), and disposed at the end, at an exception or by DisposeAsync; a further enumeration opens the file again once that reader
    /// is closed. The first enumeration on the thread that made it is the object itself, as a C# iterator's is.
    /// </summary>
    sealed class ReadLinesAsyncIterator : IAsyncEnumerable<string>, IAsyncEnumerator<string>
    {
        const int NotStarted = 0, Running = 1, Finished = 2;

        readonly string _path;
        readonly Encoding _encoding;
        readonly StreamReader _opened;
        readonly CancellationToken _enumerableToken;
        readonly int _threadId = Thread.CurrentThread.ManagedThreadId;
        bool _taken;
        CancellationToken _enumeratorToken;
        int _state;
        StreamReader? _reader;
        CancellationTokenSource? _linked;
        string? _current;

        public ReadLinesAsyncIterator(string path, Encoding encoding, StreamReader opened, CancellationToken cancellationToken)
        {
            _path = path;
            _encoding = encoding;
            _opened = opened;
            _enumerableToken = cancellationToken;
        }

        /// <summary>.NET's AsyncStreamReader: the file opened to read asynchronously and sequentially, its encoding detected from a byte order mark.</summary>
        public static StreamReader Open(string path, Encoding encoding) =>
            new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan), encoding, true);

        public IAsyncEnumerator<string> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        {
            var enumerator = !_taken && _threadId == Thread.CurrentThread.ManagedThreadId ? this : new ReadLinesAsyncIterator(_path, _encoding, _opened, _enumerableToken);
            enumerator._taken = true;
            enumerator._enumeratorToken = cancellationToken;
            return enumerator;
        }

        public string Current => _current!;

        public ValueTask<bool> MoveNextAsync()
        {
            if (_state == Finished) return new ValueTask<bool>(false);
            if (_state == NotStarted)
            {
                _state = Running;
                _reader = _opened.BaseStream.CanRead ? _opened : Open(_path, _encoding);
                _linked = CancellationTokenSource.CreateLinkedTokenSource(_enumerableToken, _enumeratorToken);
            }
            var token = _linked!.Token;
            ValueTask<string?> read;
            try { read = _reader!.ReadLineAsync(token); }
            catch (Exception e)
            {
                Finish();
                return new ValueTask<bool>(Task.FromException<bool>(e));
            }
            if (read.IsCompletedSuccessfully)
            {
                var line = read.Result;
                if (line != null)
                {
                    _current = line;
                    return new ValueTask<bool>(true);
                }
                Finish();
                return new ValueTask<bool>(false);
            }
            var failed = read.AsTask();
            Finish();
            if (failed.IsCanceled) return new ValueTask<bool>(Task.FromCanceled<bool>(token));
            return new ValueTask<bool>(Task.FromException<bool>(failed.Exception!.InnerException!));
        }

        /// <summary>The iterator ended: its reader and linked token source disposed, its current line none.</summary>
        void Finish()
        {
            _state = Finished;
            _current = null;
            var (reader, linked) = (_reader, _linked);
            _reader = null;
            _linked = null;
            try { reader?.Dispose(); }
            finally { linked?.Dispose(); }
        }

        public ValueTask DisposeAsync()
        {
            if (_state == Running) Finish();
            else _state = Finished;
            return default;
        }
    }
}
