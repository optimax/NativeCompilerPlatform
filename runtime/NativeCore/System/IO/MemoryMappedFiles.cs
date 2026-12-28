// System.IO.MemoryMappedFiles in the native core (TO-DO "M6: Binder: Memory-Mapped Files"): a file's contents mapped
// into memory with Windows' CreateFileMappingW, and views of it with MapViewOfFile, as System.Reflection.Metadata maps
// a PE image read from a FileStream. A view starts at the offset asked for rounded down to Windows' 64 KB allocation
// granularity, as .NET's does, and PointerOffset says how far into it the offset is. SafeBuffer gives a view's address
// to whoever acquires it; the view is unmapped when the buffer is disposed and its last pointer released.
#nullable enable

namespace System.IO.MemoryMappedFiles
{
    using Microsoft.Win32.SafeHandles;
    public enum MemoryMappedFileAccess
    {
        ReadWrite = 0,
        Read = 1,
        Write = 2,
        CopyOnWrite = 3,
        ReadExecute = 4,
        ReadWriteExecute = 5,
    }

    public unsafe class MemoryMappedFile : IDisposable
    {
        const long Granularity = 64 * 1024;
        nint _mapping;
        readonly long _capacity;
        readonly FileStream _stream;
        readonly bool _leaveOpen;

        MemoryMappedFile(nint mapping, long capacity, FileStream stream, bool leaveOpen)
        {
            _mapping = mapping;
            _capacity = capacity;
            _stream = stream;
            _leaveOpen = leaveOpen;
        }

        /// <summary>The file of a stream mapped, its whole length when capacity is 0; reading or reading and writing, without a name.</summary>
        public static MemoryMappedFile CreateFromFile(FileStream fileStream, string? mapName, long capacity, MemoryMappedFileAccess access, HandleInheritability inheritability, bool leaveOpen)
        {
            if (fileStream == null) throw new ArgumentNullException(nameof(fileStream), "fileStream cannot be null.");
            if (mapName != null) throw new NotSupportedException("The native core maps files without a name.");
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity), "The capacity may not be smaller than the file size.");
            long length = fileStream.Length;
            if (capacity == 0 && length == 0) throw new ArgumentException("A positive capacity must be specified for a Memory Mapped File backed by an empty file.");
            if (capacity == 0) capacity = length;
#if UNIX
            if (capacity > length && access != MemoryMappedFileAccess.Read)
            {
                if (NativeCore.LibSystem.FTruncate((int)fileStream.Handle, capacity) != 0)
                    throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, fileStream.Name);
            }
            return new MemoryMappedFile(fileStream.Handle, capacity, fileStream, leaveOpen);
#else
            uint protect = access == MemoryMappedFileAccess.Read ? 0x02u : 0x04u;
            nint mapping = NativeCore.Kernel32.CreateFileMappingW(fileStream.Handle, 0, protect, (uint)(capacity >> 32), (uint)capacity, null);
            if (mapping == 0) throw NativeCore.Kernel32.Failure(fileStream.Name);
            return new MemoryMappedFile(mapping, capacity, fileStream, leaveOpen);
#endif
        }

        /// <summary>A view of size bytes from offset: mapped from the offset rounded down to the granularity.</summary>
        public MemoryMappedViewAccessor CreateViewAccessor(long offset, long size, MemoryMappedFileAccess access)
        {
            if (_mapping == 0) throw new ObjectDisposedException(null, "Cannot access a closed file.");
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), "Non-negative number required.");
            if (size < 0) throw new ArgumentOutOfRangeException(nameof(size), "Non-negative number required.");
#if UNIX
            long page = NativeCore.StaticEnvironmentMembers.get_SystemPageSize();
            long start = offset - offset % page;
            long actualSize = size == 0 ? Math.Max(0, _capacity - offset) : size;
            long mapLength = actualSize + (offset - start);
            int prot = access switch
            {
                MemoryMappedFileAccess.Read => NativeCore.LibSystem.PROT_READ,
                MemoryMappedFileAccess.Write => NativeCore.LibSystem.PROT_WRITE,
                MemoryMappedFileAccess.ReadExecute => NativeCore.LibSystem.PROT_READ | NativeCore.LibSystem.PROT_EXEC,
                MemoryMappedFileAccess.ReadWriteExecute => NativeCore.LibSystem.PROT_READ | NativeCore.LibSystem.PROT_WRITE | NativeCore.LibSystem.PROT_EXEC,
                _ => NativeCore.LibSystem.PROT_READ | NativeCore.LibSystem.PROT_WRITE,
            };
            int flags = access == MemoryMappedFileAccess.CopyOnWrite ? NativeCore.LibSystem.MAP_PRIVATE : NativeCore.LibSystem.MAP_SHARED;
            void* view = NativeCore.LibSystem.MMap(null, (nuint)(mapLength > 0 ? mapLength : page), prot, flags, (int)_mapping, start);
            if ((nint)view == -1) throw NativeCore.LibSystem.PosixFailure(NativeCore.LibSystem.Errno, _stream.Name);
            return new MemoryMappedViewAccessor(new SafeMemoryMappedViewHandle((byte*)view, (ulong)(mapLength > 0 ? mapLength : page)), offset - start, actualSize);
#else
            long start = offset - offset % Granularity;
            uint desired = access == MemoryMappedFileAccess.Read ? 0x0004u : 0x0002u | 0x0004u;
            void* view = NativeCore.Kernel32.MapViewOfFile(_mapping, desired, (uint)(start >> 32), (uint)start, (nuint)(size + offset - start));
            if (view == null) throw NativeCore.Kernel32.Failure(_stream.Name);
            // The view's length: the size asked for from the view's start, or for a size of 0 the view as Windows has
            // it, whole pages (VirtualQuery's RegionSize), as .NET's.
            ulong length = (ulong)(size + offset - start);
            if (size == 0)
            {
#if X86
                var information = stackalloc byte[28];
                if (NativeCore.Kernel32.VirtualQuery(view, information, 28) != 0) length = *(uint*)(information + 12);
#else
                var information = stackalloc byte[48];
                if (NativeCore.Kernel32.VirtualQuery(view, information, 48) != 0) length = *(ulong*)(information + 24);
#endif
            }
            return new MemoryMappedViewAccessor(new SafeMemoryMappedViewHandle((byte*)view, length), offset - start, size == 0 ? (long)length - (offset - start) : size);
#endif
        }

        public void Dispose()
        {
            if (_mapping == 0) return;
#if !UNIX
            NativeCore.Kernel32.CloseHandle(_mapping);
#endif
            _mapping = 0;
            if (!_leaveOpen) _stream.Dispose();
        }

        ~MemoryMappedFile()
        {
            Dispose();
        }
    }

    /// <summary>A view of a mapped file: its handle, which gives the view's address, and where the offset asked for is in it.</summary>
    public sealed class MemoryMappedViewAccessor : IDisposable
    {
        readonly SafeMemoryMappedViewHandle _handle;
        readonly long _pointerOffset;
        readonly long _capacity;

        internal MemoryMappedViewAccessor(SafeMemoryMappedViewHandle handle, long pointerOffset, long capacity)
        {
            _handle = handle;
            _pointerOffset = pointerOffset;
            _capacity = capacity;
        }

        public SafeMemoryMappedViewHandle SafeMemoryMappedViewHandle => _handle;

        public long PointerOffset => _pointerOffset;

        public long Capacity => _capacity;

        public void Dispose() => _handle.Dispose();

        ~MemoryMappedViewAccessor()
        {
            _handle.Dispose();
            Object.Free(_handle);
        }
    }
}

namespace System.Runtime.InteropServices
{
    using Microsoft.Win32.SafeHandles;
    /// <summary>
    /// .NET's SafeBuffer: memory a handle keeps, whose address is acquired and released around its use; disposed while
    /// acquired, the handle is let go of when the last pointer is released, as .NET's counts them.
    /// </summary>
    public abstract unsafe class SafeBuffer : IDisposable
    {
        readonly byte* _base;
        readonly ulong _byteLength;
        int _acquired;
        bool _disposed, _released;

        private protected SafeBuffer(byte* address, ulong byteLength)
        {
            _base = address;
            _byteLength = byteLength;
        }

        public bool IsClosed => _released;

        /// <summary>The bytes the buffer holds; a mapped view's are whole pages.</summary>
        public ulong ByteLength => _byteLength;

        /// <summary>The address the handle is, as a number, without acquiring it.</summary>
        public nint DangerousGetHandle() => (nint)_base;

        public void AcquirePointer(ref byte* pointer)
        {
            if (_disposed) throw new ObjectDisposedException(null, "Safe handle has been closed.");
            pointer = _base;
            _acquired++;
        }

        public void ReleasePointer()
        {
            if (_acquired == 0) throw new InvalidOperationException("ReleasePointer was called without AcquirePointer.");
            _acquired--;
            if (_disposed && _acquired == 0) Release();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_acquired == 0) Release();
        }

        void Release()
        {
            if (_released) return;
            _released = true;
            ReleaseHandle(_base);
        }

        private protected abstract void ReleaseHandle(byte* address);
    }
}

namespace Microsoft.Win32.SafeHandles
{
    using Microsoft.Win32.SafeHandles;
    /// <summary>A mapped view's handle, which unmaps it when let go of.</summary>
    public sealed unsafe class SafeMemoryMappedViewHandle : System.Runtime.InteropServices.SafeBuffer
    {
        internal SafeMemoryMappedViewHandle(byte* view, ulong length) : base(view, length) { }

        private protected override void ReleaseHandle(byte* address)
        {
#if UNIX
            NativeCore.LibSystem.MUnmap(address, (nuint)ByteLength);
#else
            NativeCore.Kernel32.UnmapViewOfFile(address);
#endif
        }
    }
}
