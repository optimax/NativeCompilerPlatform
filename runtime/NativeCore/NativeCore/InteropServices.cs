// .NET's GCHandle and Marshal's memory members as Native C# has them (TO-DO "M6: Binder: .NET Members III"). NativeGCHandle
// stands in for GCHandle (NativeCore.StandInStructName), as NativeRune does for Rune: the object it holds, which it keeps
// alive until Free. Pinning is free, since nothing moves objects: a pinned array's address is its first element's, a
// string's its first char's, and an empty one's null. Marshal's AllocHGlobal and FreeHGlobal are kernel32's LocalAlloc
// and LocalFree, as .NET's on Windows; Copy copies bytes between unmanaged memory and an array of primitives.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Runtime.InteropServices;
    unsafe struct NativeGCHandle
    {
#if UNIX
        static int s_lock;
        static void Lock() { fixed (int* l = &s_lock) LibSystem.AcquireLock(l); }
        static void Unlock() { fixed (int* l = &s_lock) LibSystem.ReleaseLock(l); }
#else
        static nint s_lock;
        static void Lock() { fixed (nint* l = &s_lock) Kernel32.AcquireSRWLockExclusive(l); }
        static void Unlock() { fixed (nint* l = &s_lock) Kernel32.ReleaseSRWLockExclusive(l); }
#endif
        static object?[]? s_targets;
        static byte[]? s_flags; // bit 0: allocated, bit 1: pinned
        static int s_live;

        readonly int _id;

        internal NativeGCHandle(int id) => _id = id;

        internal static NativeGCHandle Allocate(object? target, bool pinned)
        {
            Lock();
            try
            {
                if (s_targets is null)
                {
                    s_targets = new object?[16];
                    s_flags = new byte[16];
                }
                int slot = -1;
                for (int i = 1; i < s_flags!.Length; i++)
                {
                    if ((s_flags[i] & 1) == 0) { slot = i; break; }
                }
                if (slot < 0)
                {
                    int oldLen = s_flags.Length;
                    int newLen = oldLen * 2;
                    var nt = new object?[newLen];
                    var nf = new byte[newLen];
                    Array.Copy(s_targets, nt, oldLen);
                    Array.Copy(s_flags, nf, oldLen);
                    s_targets = nt;
                    s_flags = nf;
                    slot = oldLen;
                }
                s_targets[slot] = target;
                s_flags[slot] = (byte)(pinned ? 3 : 1);
                s_live++;
                return new NativeGCHandle(slot);
            }
            finally
            {
                Unlock();
            }
        }

        public bool IsAllocated
        {
            get
            {
                if (_id <= 0) return false;
                Lock();
                try { return s_flags is not null && _id < s_flags.Length && (s_flags[_id] & 1) != 0; }
                finally { Unlock(); }
            }
        }

        public object? Target
        {
            get
            {
                Lock();
                try
                {
                    CheckLocked();
                    return s_targets![_id];
                }
                finally { Unlock(); }
            }
            set
            {
                Lock();
                try
                {
                    CheckLocked();
                    if ((s_flags![_id] & 2) != 0 && !Pinnable(value)) throw new ArgumentException("Object contains references.", nameof(value));
                    s_targets![_id] = value;
                }
                finally { Unlock(); }
            }
        }

        /// <summary>The pinned object's data: its first element's or char's address.</summary>
        public IntPtr Address
        {
            get
            {
                object? target;
                Lock();
                try
                {
                    CheckLocked();
                    if ((s_flags![_id] & 2) == 0) throw new InvalidOperationException("Handle is not pinned.");
                    target = s_targets![_id];
                }
                finally { Unlock(); }
                return (IntPtr)AddressOf(target);
            }
        }

        internal IntPtr RawIntPtr => (IntPtr)_id;

        internal void Release()
        {
            Lock();
            try
            {
                CheckLocked();
                s_targets![_id] = null;
                s_flags![_id] = 0;
                if (--s_live == 0)
                {
                    s_targets = null;
                    s_flags = null;
                }
            }
            finally { Unlock(); }
        }

        void CheckLocked()
        {
            if (_id <= 0 || s_flags is null || _id >= s_flags.Length || (s_flags[_id] & 1) == 0)
                throw new InvalidOperationException("Handle is not initialized.");
        }

        /// <summary>Whether an object can be pinned: null, a string, or an array of primitives, as .NET pins what holds no references.</summary>
        internal static bool Pinnable(object? value) => value == null || value is string || AddressOf(value) != null || Length(value) == 0;

        static int Length(object value) => value is string text ? text.Length : value is byte[] || value is sbyte[] || value is char[] || value is short[] || value is ushort[]
            || value is int[] || value is uint[] || value is long[] || value is ulong[] || value is float[] || value is double[] || value is bool[] ? Intrinsics.LengthOf(value) : -1;

        static void* AddressOf(object? value)
        {
            if (value == null || Length(value) <= 0) return null;
            if (value is string text) return Intrinsics.PointerOfChar(text, 0);
            if (value is byte[] bytes) return Intrinsics.PointerOf(bytes, 0);
            if (value is sbyte[] sbytes) return Intrinsics.PointerOf(sbytes, 0);
            if (value is char[] chars) return Intrinsics.PointerOf(chars, 0);
            if (value is short[] shorts) return Intrinsics.PointerOf(shorts, 0);
            if (value is ushort[] ushorts) return Intrinsics.PointerOf(ushorts, 0);
            if (value is int[] ints) return Intrinsics.PointerOf(ints, 0);
            if (value is uint[] uints) return Intrinsics.PointerOf(uints, 0);
            if (value is long[] longs) return Intrinsics.PointerOf(longs, 0);
            if (value is ulong[] ulongs) return Intrinsics.PointerOf(ulongs, 0);
            if (value is float[] floats) return Intrinsics.PointerOf(floats, 0);
            if (value is double[] doubles) return Intrinsics.PointerOf(doubles, 0);
            if (value is bool[] bools) return Intrinsics.PointerOf(bools, 0);
            return null;
        }
    }

    static class StaticGCHandleMembers
    {
        public static NativeGCHandle Alloc(object? value) => NativeGCHandle.Allocate(value, false);

        public static NativeGCHandle Alloc(object? value, GCHandleType type)
        {
            if ((uint)type > (uint)GCHandleType.Pinned) throw new ArgumentOutOfRangeException(nameof(type), "Enum value was out of legal range.");
            if (type == GCHandleType.Pinned && !NativeGCHandle.Pinnable(value)) throw new ArgumentException("Object contains references.", nameof(value));
            return NativeGCHandle.Allocate(value, type == GCHandleType.Pinned);
        }

        public static IntPtr ToIntPtr(NativeGCHandle value) => value.RawIntPtr;

        public static NativeGCHandle FromIntPtr(IntPtr value)
        {
            if (value == IntPtr.Zero) throw new InvalidOperationException("Handle is not initialized.");
            return new NativeGCHandle((int)value);
        }
    }

    static class GCHandleMembers
    {
        public static bool get_IsAllocated(this NativeGCHandle handle) => handle.IsAllocated;

        public static object? get_Target(this NativeGCHandle handle) => handle.Target;

        public static void set_Target(this NativeGCHandle handle, object? value) => handle.Target = value;

        public static IntPtr AddrOfPinnedObject(this NativeGCHandle handle) => handle.Address;

        /// <summary>Lets the object go: the handle is not allocated after it, as .NET's.</summary>
        public static void Free(this ref NativeGCHandle handle)
        {
            handle.Release();
            handle = default;
        }
    }

    /// <summary>
    /// A COM method's HRESULT as .NET maps one to an exception (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"),
    /// as the CLR gives them (TO-DO "Native C#: Exception's Remaining Members"): the HRESULTs of .NET's own exceptions their
    /// exception with its default message; the Win32 errors of the file exceptions and access denied that exception with
    /// Windows' message for the HRESULT (Message); any other failure a COMException with that message; each exception's
    /// HResult the HRESULT. A call of a COM interface's method without [PreserveSig] checks its HRESULT by Check.
    /// </summary>
    static unsafe class ComErrors
    {
        /// <summary>Throws the exception of a failure HRESULT (negative); a success is nothing.</summary>
        public static void Check(int hr)
        {
            if (hr < 0) throw ExceptionFor(hr)!;
        }

        /// <summary>The exception of an HRESULT: null for a success, as .NET's Marshal.GetExceptionForHR.</summary>
        public static Exception? ExceptionFor(int hr)
        {
            if (hr >= 0) return null;
            Exception made = unchecked((uint)hr) switch
            {
                0x80004001 => new NotImplementedException(),                       // E_NOTIMPL
                0x80004002 => new InvalidCastException(),                          // E_NOINTERFACE, COR_E_INVALIDCAST
                0x80004003 => new NullReferenceException(),                         // E_POINTER, COR_E_NULLREFERENCE
                0x8007000E => new OutOfMemoryException(),                           // E_OUTOFMEMORY
                0x80070057 => new ArgumentException(),                              // E_INVALIDARG, COR_E_ARGUMENT
                0x80131500 => new Exception(),                                      // COR_E_EXCEPTION
                0x80131501 => new SystemException(),                                // COR_E_SYSTEM
                0x80131502 => new ArgumentOutOfRangeException(),                    // COR_E_ARGUMENTOUTOFRANGE
                0x80131522 => new TypeLoadException(),                              // COR_E_TYPELOAD
                0x80070026 => new System.IO.EndOfStreamException(),                // ERROR_HANDLE_EOF
                0x80131620 => new System.IO.IOException(),                         // COR_E_IO
                0x80131509 => new InvalidOperationException(),                      // COR_E_INVALIDOPERATION
                0x80131515 => new NotSupportedException(),                          // COR_E_NOTSUPPORTED
                0x80020012 => new DivideByZeroException(),                          // DISP_E_DIVBYZERO
                0x80131516 => new OverflowException(),                              // COR_E_OVERFLOW
                0x80131537 => new FormatException(),                                // COR_E_FORMAT
                0x80131508 => new IndexOutOfRangeException(),                       // COR_E_INDEXOUTOFRANGE
                0x8013153B => new OperationCanceledException(),                     // COR_E_OPERATIONCANCELED
                0x80070005 => new UnauthorizedAccessException(Message(hr)),         // E_ACCESSDENIED
                0x80070002 or 0x80070015 or 0x8007007E => new System.IO.FileNotFoundException(Message(hr)),   // ERROR_FILE_NOT_FOUND, _NOT_READY, _MOD_NOT_FOUND
                0x80070003 => new System.IO.DirectoryNotFoundException(Message(hr)), // ERROR_PATH_NOT_FOUND
                0x80070020 => new System.IO.FileLoadException(Message(hr)),        // ERROR_SHARING_VIOLATION
                0x80070570 => new BadImageFormatException(Message(hr)),             // ERROR_FILE_CORRUPT
                _ => new COMException(Message(hr), hr),
            };
            made.HResult = hr;
            return made;
        }

        /// <summary>
        /// .NET's message of an HRESULT it has no exception of its own for: Windows' text for it with the HRESULT in hexadecimal
        /// after it, and its name for the ones .NET names (Name); the hexadecimal alone where Windows has no text; E_FAIL's a
        /// text of its own.
        /// </summary>
        static string Message(int hr)
        {
            if (unchecked((uint)hr) == 0x80004005) return "Unexpected HRESULT has been returned from a call to a COM component.";
            var hex = "0x" + unchecked((uint)hr).ToString("X8");
#if UNIX
            return Name(hr) is { } name ? hex + " (" + name + ")" : hex;
#else
            char* buffer = stackalloc char[1024];
            // FORMAT_MESSAGE_FROM_SYSTEM | FORMAT_MESSAGE_IGNORE_INSERTS; an insert (%1) is left out, as .NET's text leaves it.
            int length = (int)Kernel32.FormatMessageW(0x1200, 0, (uint)hr, 0, buffer, 1024, 0);
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < length; i++)
            {
                if (buffer[i] == '%' && i + 1 < length && buffer[i + 1] >= '1' && buffer[i + 1] <= '9')
                {
                    i++;
                    while (i + 1 < length && buffer[i + 1] >= '0' && buffer[i + 1] <= '9') i++;
                    continue;
                }
                text.Append(buffer[i]);
            }
            var message = text.ToString().TrimEnd();
            Object.Free(text);
            if (message.Length == 0) return hex;
            return Name(hr) is { } name ? message + " (" + hex + " (" + name + "))" : message + " (" + hex + ")";
#endif
        }

        /// <summary>The names .NET writes after the hexadecimal of these HRESULTs; null for the others.</summary>
        static string? Name(int hr) => unchecked((uint)hr) switch
        {
            0x80004004 => "E_ABORT",
            0x8000FFFF => "E_UNEXPECTED",
            0x80070005 => "E_ACCESSDENIED",
            0x80070006 => "E_HANDLE",
            0x800401F0 => "CO_E_NOTINITIALIZED",
            0x800401F3 => "CO_E_CLASSSTRING",
            0x80040154 => "REGDB_E_CLASSNOTREG",
            0x80040110 => "CLASS_E_NOAGGREGATION",
            0x80040111 => "CLASS_E_CLASSNOTAVAILABLE",
            0x80010106 => "RPC_E_CHANGED_MODE",
            0x8001010E => "RPC_E_WRONG_THREAD",
            0x80010105 => "RPC_E_SERVERFAULT",
            0x80020006 => "DISP_E_UNKNOWNNAME",
            0x80020003 => "DISP_E_MEMBERNOTFOUND",
            0x80020005 => "DISP_E_TYPEMISMATCH",
            0x8002000B => "DISP_E_BADINDEX",
            0x8002000A => "DISP_E_OVERFLOW",
            0x8002802B => "TYPE_E_ELEMENTNOTFOUND",
            0x80030002 => "STG_E_FILENOTFOUND",
            0x80030005 => "STG_E_ACCESSDENIED",
            _ => null,
        };
    }

    /// <summary>Marshal.GetDelegateForFunctionPointer's check (TO-DO "Platform: Delegates of Native Code"): the frontend converts the address it passes.</summary>
    static class NativeDelegates
    {
        /// <summary>The address of native code, ArgumentNullException for zero, as .NET's.</summary>
        public static IntPtr Checked(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) throw new ArgumentNullException(nameof(ptr));
            return ptr;
        }
    }

    static unsafe class StaticMarshalMembers
    {
        const uint Fixed = 0;

        /// <summary>The exception of an HRESULT, null for a success (ComErrors).</summary>
        public static Exception? GetExceptionForHR(int errorCode) => ComErrors.ExceptionFor(errorCode);

        /// <summary>Throws the exception of a failure HRESULT; a success is nothing (ComErrors).</summary>
        public static void ThrowExceptionForHR(int errorCode) => ComErrors.Check(errorCode);

        public static IntPtr AllocHGlobal(int cb) => AllocHGlobal((IntPtr)cb);

        /// <summary>A block of the process's heap, kernel32's LocalAlloc's, as .NET's on Windows; OutOfMemoryException where there is none.</summary>
        public static IntPtr AllocHGlobal(IntPtr cb)
        {
#if UNIX
            nuint size = (nuint)cb;
            var block = (nint)LibSystem.Malloc(size == 0 ? 1 : size);
#else
            var block = Kernel32.LocalAlloc(Fixed, (nuint)cb);
#endif
            if (block == 0) throw new OutOfMemoryException();
            return block;
        }

        /// <summary>Frees a block of AllocHGlobal's; null, and a Win32 atom (below 64K), are left alone, as .NET's.</summary>
        public static void FreeHGlobal(IntPtr hglobal)
        {
#if UNIX
            if (hglobal != IntPtr.Zero) LibSystem.Free((void*)hglobal);
#else
            if (((long)hglobal & ~0xFFFFL) != 0) Kernel32.LocalFree(hglobal);
#endif
        }

        /// <summary>The UTF-8 text up to its zero byte; null for null (TO-DO "Self-Hosting: Native Library Imports").</summary>
        public static string? PtrToStringUTF8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return null;
            int length = 0;
            while (((byte*)ptr)[length] != 0) length++;
            return PtrToStringUTF8(ptr, length);
        }

        /// <summary>The UTF-8 text of so many bytes.</summary>
        public static string PtrToStringUTF8(IntPtr ptr, int byteLen)
        {
            if (ptr == IntPtr.Zero) throw new ArgumentNullException(nameof(ptr));
            if (byteLen < 0) throw new ArgumentOutOfRangeException(nameof(byteLen), "Non-negative number required.");
            var bytes = new byte[byteLen];
            for (int i = 0; i < byteLen; i++) bytes[i] = ((byte*)ptr)[i];
            return System.Text.Encoding.UTF8.GetString(bytes);
        }

        public static void Copy(IntPtr source, byte[] destination, int startIndex, int length) => ToManaged(source, destination, startIndex, length);
        public static void Copy(byte[] source, int startIndex, IntPtr destination, int length) => FromManaged(source, startIndex, destination, length);
        public static void Copy(IntPtr source, char[] destination, int startIndex, int length) => ToManaged(source, destination, startIndex, length);
        public static void Copy(char[] source, int startIndex, IntPtr destination, int length) => FromManaged(source, startIndex, destination, length);
        public static void Copy(IntPtr source, short[] destination, int startIndex, int length) => ToManaged(source, destination, startIndex, length);
        public static void Copy(short[] source, int startIndex, IntPtr destination, int length) => FromManaged(source, startIndex, destination, length);
        public static void Copy(IntPtr source, int[] destination, int startIndex, int length) => ToManaged(source, destination, startIndex, length);
        public static void Copy(int[] source, int startIndex, IntPtr destination, int length) => FromManaged(source, startIndex, destination, length);
        public static void Copy(IntPtr source, long[] destination, int startIndex, int length) => ToManaged(source, destination, startIndex, length);
        public static void Copy(long[] source, int startIndex, IntPtr destination, int length) => FromManaged(source, startIndex, destination, length);
        public static void Copy(IntPtr source, float[] destination, int startIndex, int length) => ToManaged(source, destination, startIndex, length);
        public static void Copy(float[] source, int startIndex, IntPtr destination, int length) => FromManaged(source, startIndex, destination, length);
        public static void Copy(IntPtr source, double[] destination, int startIndex, int length) => ToManaged(source, destination, startIndex, length);
        public static void Copy(double[] source, int startIndex, IntPtr destination, int length) => FromManaged(source, startIndex, destination, length);

        static void ToManaged<T>(IntPtr source, T[] destination, int startIndex, int length)
        {
            if (source == IntPtr.Zero) throw new ArgumentNullException(nameof(source));
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            Check(destination.Length, startIndex, length);
            if (length == 0) return;
            CopyBytes((void*)source, Intrinsics.PointerOf(destination, startIndex), length * Intrinsics.SizeOf<T>());
        }

        static void FromManaged<T>(T[] source, int startIndex, IntPtr destination, int length)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (destination == IntPtr.Zero) throw new ArgumentNullException(nameof(destination));
            Check(source.Length, startIndex, length);
            if (length == 0) return;
            CopyBytes(Intrinsics.PointerOf(source, startIndex), (void*)destination, length * Intrinsics.SizeOf<T>());
        }

        static void Check(int arrayLength, int startIndex, int length)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(startIndex, nameof(startIndex));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            if ((ulong)(uint)startIndex + (uint)length > (uint)arrayLength) throw new ArgumentOutOfRangeException();
        }

        static void CopyBytes(void* from, void* to, int bytes)
        {
            for (int i = 0; i < bytes; i++) ((byte*)to)[i] = ((byte*)from)[i];
        }
    }

    /// <summary>
    /// The static members of NativeLibrary that the core implements: dynamic shared-library loading, symbol lookup,
    /// and handle release backed by LoadLibraryW/GetProcAddress/FreeLibrary on Windows and dlopen/dlsym/dlclose on
    /// Linux and macOS; SetDllImportResolver validates its arguments.
    /// </summary>
    static unsafe class StaticNativeLibraryMembers
    {
        public static void SetDllImportResolver(System.Reflection.Assembly assembly, DllImportResolver resolver)
        {
            if (assembly == null) throw new ArgumentNullException(nameof(assembly));
            if (resolver == null) throw new ArgumentNullException(nameof(resolver));
        }

        public static IntPtr Load(string libraryPath)
        {
            if (libraryPath == null) throw new ArgumentNullException(nameof(libraryPath));
            if (TryLoadCore(libraryPath, searchAppDir: false, out var handle)) return handle;
            throw LoadFailure(libraryPath);
        }

        public static IntPtr Load(string libraryName, System.Reflection.Assembly assembly, DllImportSearchPath? searchPath)
        {
            if (libraryName == null) throw new ArgumentNullException(nameof(libraryName));
            if (assembly == null) throw new ArgumentNullException(nameof(assembly));
            bool searchApp = searchPath is null
                || (searchPath.Value & (DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.ApplicationDirectory | DllImportSearchPath.LegacyBehavior)) != 0;
            if (TryLoadCore(libraryName, searchAppDir: searchApp, out var handle)) return handle;
            throw LoadFailure(libraryName);
        }

        public static bool TryLoad(string libraryPath, out IntPtr handle)
        {
            if (libraryPath == null) throw new ArgumentNullException(nameof(libraryPath));
            return TryLoadCore(libraryPath, searchAppDir: false, out handle);
        }

        public static bool TryLoad(string libraryName, System.Reflection.Assembly assembly, DllImportSearchPath? searchPath, out IntPtr handle)
        {
            if (libraryName == null) throw new ArgumentNullException(nameof(libraryName));
            if (assembly == null) throw new ArgumentNullException(nameof(assembly));
            bool searchApp = searchPath is null
                || (searchPath.Value & (DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.ApplicationDirectory | DllImportSearchPath.LegacyBehavior)) != 0;
            return TryLoadCore(libraryName, searchAppDir: searchApp, out handle);
        }

        public static IntPtr GetExport(IntPtr handle, string name)
        {
            if (!TryGetExport(handle, name, out var address))
                throw new EntryPointNotFoundException($"Unable to find an entry point named '{name}' in shared library.");
            return address;
        }

        public static bool TryGetExport(IntPtr handle, string name, out IntPtr address)
        {
            if (handle == IntPtr.Zero) throw new ArgumentNullException(nameof(handle));
            if (name == null) throw new ArgumentNullException(nameof(name));
#if UNIX
            fixed (byte* sym = LibSystem.ToUtf8(name)) address = LibSystem.DlSym(handle, sym);
#else
            var utf8 = System.Text.Encoding.UTF8.GetBytes(name);
            var buf = new byte[utf8.Length + 1];
            for (int i = 0; i < utf8.Length; i++) buf[i] = utf8[i];
            fixed (byte* sym = buf) address = Kernel32.GetProcAddress(handle, sym);
#endif
            return address != IntPtr.Zero;
        }

        public static void Free(IntPtr handle)
        {
            if (handle == IntPtr.Zero) return;
#if UNIX
            LibSystem.DlClose(handle);
#else
            Kernel32.FreeLibrary(handle);
#endif
        }

        static DllNotFoundException LoadFailure(string libraryPath) =>
#if UNIX
            new($"Unable to load shared library '{libraryPath}' or one of its dependencies.");
#else
            new($"Unable to load DLL '{libraryPath}' or one of its dependencies: The specified module could not be found.");
#endif

        static bool TryLoadCore(string libraryPath, bool searchAppDir, out IntPtr handle)
        {
            if (libraryPath.Length == 0)
            {
                handle = IntPtr.Zero;
                return false;
            }
            nint h = 0;
#if UNIX
            int flags = LibSystem.RTLD_LAZY | LibSystem.RTLD_LOCAL;
            fixed (byte* name = LibSystem.ToUtf8(libraryPath)) h = LibSystem.DlOpen(name, flags);
            if (h == 0 && libraryPath.IndexOf('/') < 0)
            {
#if LINUX
                const string Ext = ".so";
                bool hasExt = libraryPath.EndsWith(Ext, StringComparison.Ordinal) || libraryPath.Contains(".so.");
#else
                const string Ext = ".dylib";
                bool hasExt = libraryPath.EndsWith(Ext, StringComparison.Ordinal);
#endif
                if (!hasExt)
                {
                    fixed (byte* name = LibSystem.ToUtf8("lib" + libraryPath + Ext)) h = LibSystem.DlOpen(name, flags);
                    if (h == 0)
                        fixed (byte* name = LibSystem.ToUtf8(libraryPath + Ext)) h = LibSystem.DlOpen(name, flags);
                }
                if (h == 0 && searchAppDir)
                {
                    var baseDir = StaticAppContextMembers.get_BaseDirectory();
                    if (!string.IsNullOrEmpty(baseDir))
                    {
                        fixed (byte* name = LibSystem.ToUtf8(System.IO.Path.Combine(baseDir, libraryPath))) h = LibSystem.DlOpen(name, flags);
                        if (h == 0 && !hasExt)
                        {
                            fixed (byte* name = LibSystem.ToUtf8(System.IO.Path.Combine(baseDir, "lib" + libraryPath + Ext))) h = LibSystem.DlOpen(name, flags);
                            if (h == 0)
                                fixed (byte* name = LibSystem.ToUtf8(System.IO.Path.Combine(baseDir, libraryPath + Ext))) h = LibSystem.DlOpen(name, flags);
                        }
                    }
                }
            }
#else
            fixed (char* name = Kernel32.Text(libraryPath)) h = Kernel32.LoadLibraryW(name);
            if (h == 0 && searchAppDir && libraryPath.IndexOf('\\') < 0 && libraryPath.IndexOf('/') < 0)
            {
                var baseDir = StaticAppContextMembers.get_BaseDirectory();
                if (!string.IsNullOrEmpty(baseDir))
                {
                    fixed (char* name = Kernel32.Text(System.IO.Path.Combine(baseDir, libraryPath))) h = Kernel32.LoadLibraryW(name);
                }
            }
#endif
            handle = h;
            return h != 0;
        }
    }

    /// <summary>
    /// What a [LibraryImport] declaration's call passes (TO-DO "Self-Hosting: Native Library Imports"; the frontend's
    /// LibraryImports): a string as a copy in UTF-8 ending in a zero byte, which Release gives back after the call; an array
    /// as its first element's address, null for null or an empty one, since nothing moves objects. An ASCII string shorter
    /// than <see cref="BufferBytes"/> is copied char by char into the thread's buffer, lent to one string at a time (.NET's
    /// marshaller copies a short string into the caller's stack): the compiler's backend passes LLVM-C a name in nearly every
    /// call, and their copies, each through Encoding's char array and byte array and a block of its own, were 7% of its
    /// lowering natively (TO-DO "Self-Hosting: The Backend's IR Natively at Speed"). Any other string, and one while the buffer is
    /// lent (a second string of the call, or a call from a callback), is a copy in a block of its own, as before.
    /// </summary>
    static unsafe class ImportMarshalling
    {
        /// <summary>The bytes of the thread's buffer, its zero byte included; it is made on the thread's first short string and kept.</summary>
        const int BufferBytes = 1024;

        [ThreadStatic] static IntPtr t_buffer;
        [ThreadStatic] static bool t_lent;

        public static IntPtr Utf8(string? value)
        {
            if (value == null) return IntPtr.Zero;
            int length = value.Length;
            int ascii = 0;
            while (ascii < length && value[ascii] < 0x80) ascii++;
            if (ascii < length)
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(value);
                var block = StaticMarshalMembers.AllocHGlobal(bytes.Length + 1);
                for (int i = 0; i < bytes.Length; i++) ((byte*)block)[i] = bytes[i];
                ((byte*)block)[bytes.Length] = 0;
                return block;
            }
            IntPtr copy;
            if (!t_lent && length < BufferBytes)
            {
                if (t_buffer == IntPtr.Zero) t_buffer = StaticMarshalMembers.AllocHGlobal(BufferBytes);
                copy = t_buffer;
                t_lent = true;
            }
            else copy = StaticMarshalMembers.AllocHGlobal(length + 1);
            for (int i = 0; i < length; i++) ((byte*)copy)[i] = (byte)value[i];
            ((byte*)copy)[length] = 0;
            return copy;
        }

        public static void Release(IntPtr copy)
        {
            if (copy != IntPtr.Zero && copy == t_buffer) t_lent = false;
            else StaticMarshalMembers.FreeHGlobal(copy);
        }

        public static IntPtr Address<T>(T[]? array) => array == null || array.Length == 0 ? IntPtr.Zero : (IntPtr)Intrinsics.PointerOf(array, 0);
    }
}
