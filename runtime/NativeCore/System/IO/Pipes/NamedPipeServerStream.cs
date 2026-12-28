// Microsoft.Win32.SafeHandles.SafePipeHandle and System.IO.Pipes.NamedPipeServerStream over Win32 kernel32.
#nullable enable

namespace Microsoft.Win32.SafeHandles
{
    using System.Runtime.InteropServices;

    public sealed class SafePipeHandle : SafeHandle
    {
        public SafePipeHandle() : base(-1, true) { }

        public SafePipeHandle(nint preexistingHandle, bool ownsHandle) : base(-1, ownsHandle)
        {
            SetHandle(preexistingHandle);
        }

#if UNIX
        public override bool IsInvalid => handle < 0;

        protected override bool ReleaseHandle()
        {
            nint h = handle;
            handle = -1;
            if (h < 0) return true;
            return NativeCore.LibSystem.Close((int)h) == 0;
        }
#else
        public override bool IsInvalid => handle == 0 || handle == -1;

        protected override bool ReleaseHandle()
        {
            nint h = handle;
            handle = -1;
            if (h == 0 || h == -1) return true;
            return NativeCore.Kernel32.CloseHandle(h) != 0;
        }
#endif
    }
}

namespace System.IO.Pipes
{
    using System;
    using System.IO;
    using Microsoft.Win32.SafeHandles;

    public enum PipeDirection
    {
        In = 1,
        Out = 2,
        InOut = 3,
    }

    public unsafe class NamedPipeServerStream : Stream
    {
        const uint ERROR_PIPE_CONNECTED = 535;
        const uint ERROR_BROKEN_PIPE = 109;
        const uint ERROR_NO_DATA = 232;

        readonly SafePipeHandle _handle;
        readonly PipeDirection _direction;
        bool _isConnected;
        bool _disposed;

        public NamedPipeServerStream(PipeDirection direction, bool isAsync, bool isConnected, SafePipeHandle safePipeHandle)
        {
            if (safePipeHandle == null) throw new ArgumentNullException(nameof(safePipeHandle));
            if (safePipeHandle.IsInvalid) throw new ArgumentException("Invalid pipe handle.", nameof(safePipeHandle));
#if LINUX
            NativeCore.LibSystem.Signal(NativeCore.LibSystem.SIGPIPE, 1); // SIG_IGN
#endif
            _handle = safePipeHandle;
            _direction = direction;
            _isConnected = isConnected;
        }

        public SafePipeHandle SafePipeHandle => _handle;
        public bool IsConnected => !_disposed && _isConnected;
        public override bool CanRead => !_disposed && (_direction == PipeDirection.In || _direction == PipeDirection.InOut);
        public override bool CanWrite => !_disposed && (_direction == PipeDirection.Out || _direction == PipeDirection.InOut);
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public void WaitForConnection()
        {
            ThrowIfDisposed();
            if (_isConnected) throw new InvalidOperationException("Already in a connected state.");
#if UNIX
            _isConnected = true;
#else
            if (NativeCore.Kernel32.ConnectNamedPipe(_handle.DangerousGetHandle(), 0) == 0)
            {
                uint err = NativeCore.Kernel32.GetLastError();
                if (err != ERROR_PIPE_CONNECTED)
                    throw new IOException(NativeCore.Kernel32.ErrorText((int)err));
            }
            _isConnected = true;
#endif
        }

        public void WaitForPipeDrain()
        {
            ThrowIfDisposed();
            if (!_isConnected) throw new InvalidOperationException("Pipe isn't connected.");
#if UNIX
            NativeCore.LibSystem.FSync((int)_handle.DangerousGetHandle());
#else
            if (NativeCore.Kernel32.FlushFileBuffers(_handle.DangerousGetHandle()) == 0)
            {
                uint err = NativeCore.Kernel32.GetLastError();
                if (err != ERROR_BROKEN_PIPE && err != ERROR_NO_DATA)
                    throw new IOException(NativeCore.Kernel32.ErrorText((int)err));
            }
#endif
        }

        public void Disconnect()
        {
            ThrowIfDisposed();
            if (!_isConnected) return;
            _isConnected = false;
#if UNIX
            NativeCore.LibSystem.Shutdown((int)_handle.DangerousGetHandle(), 2);
#else
            if (NativeCore.Kernel32.DisconnectNamedPipe(_handle.DangerousGetHandle()) == 0)
            {
                uint err = NativeCore.Kernel32.GetLastError();
                throw new IOException(NativeCore.Kernel32.ErrorText((int)err));
            }
#endif
        }

        public override void Flush()
        {
            ThrowIfDisposed();
#if !UNIX
            if (_isConnected) NativeCore.Kernel32.FlushFileBuffers(_handle.DangerousGetHandle());
#endif
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ThrowIfDisposed();
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            if (!CanRead) throw new NotSupportedException();
            if (count == 0) return 0;
            fixed (byte* p = buffer)
            {
#if UNIX
                while (true)
                {
                    nint n = NativeCore.LibSystem.Read((int)_handle.DangerousGetHandle(), p + offset, (nuint)count);
                    if (n >= 0) return (int)n;
                    int err = NativeCore.LibSystem.Errno;
                    if (err == NativeCore.LibSystem.EINTR) continue;
                    if (err == NativeCore.LibSystem.EPIPE) return 0;
                    throw new IOException(NativeCore.LibSystem.ErrorText(err));
                }
#else
                uint read = 0;
                if (NativeCore.Kernel32.ReadFile(_handle.DangerousGetHandle(), p + offset, (uint)count, &read, 0) == 0)
                {
                    uint err = NativeCore.Kernel32.GetLastError();
                    if (err == ERROR_BROKEN_PIPE || err == ERROR_NO_DATA) return 0;
                    throw new IOException(NativeCore.Kernel32.ErrorText((int)err));
                }
                return (int)read;
#endif
            }
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            ThrowIfDisposed();
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            if (!CanWrite) throw new NotSupportedException();
            if (count == 0) return;
            fixed (byte* p = buffer)
            {
                int writtenTotal = 0;
                while (writtenTotal < count)
                {
#if UNIX
                    nint n = NativeCore.LibSystem.Write((int)_handle.DangerousGetHandle(), p + offset + writtenTotal, (nuint)(count - writtenTotal));
                    if (n < 0)
                    {
                        int err = NativeCore.LibSystem.Errno;
                        if (err == NativeCore.LibSystem.EINTR) continue;
                        throw new IOException(NativeCore.LibSystem.ErrorText(err));
                    }
                    writtenTotal += (int)n;
#else
                    uint written = 0;
                    if (NativeCore.Kernel32.WriteFile(_handle.DangerousGetHandle(), p + offset + writtenTotal, (uint)(count - writtenTotal), &written, 0) == 0)
                    {
                        uint err = NativeCore.Kernel32.GetLastError();
                        throw new IOException(NativeCore.Kernel32.ErrorText((int)err));
                    }
                    writtenTotal += (int)written;
#endif
                }
            }
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            _isConnected = false;
            _handle.Dispose();
            base.Dispose(disposing);
        }

        void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NamedPipeServerStream));
        }
    }
}
