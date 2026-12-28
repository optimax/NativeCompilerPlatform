// .NET's SafeHandle and SafeHandleZeroOrMinusOneIsInvalid in the native core (TO-DO "Native C#: The Surface Report's Rest"):
// the base of SafeFileHandle, which File.OpenHandle gives and FileStream takes, and of a program's own handles. A handle is
// counted as .NET's counts it (its state's closed and disposed bits and its count of references above them): Dispose and
// DangerousRelease let go of a reference, and the last one, where the handle is owned and valid, releases it (ReleaseHandle).
// Natively a finalizer is a destructor, run when the object is freed: it disposes a handle not disposed already, as .NET's
// finalizer does one GC.SuppressFinalize has not suppressed.
#nullable enable

namespace System.Runtime.InteropServices
{
    using System;
    using System.Threading;
    public abstract class SafeHandle : System.Runtime.ConstrainedExecution.CriticalFinalizerObject, IDisposable
    {
        // .NET's StateBits: closed, disposed, and the references counted from 4 up.
        const int Closed = 1, Disposed = 2, RefCount = unchecked((int)0xFFFFFFFC), RefCountOne = 4;

        protected nint handle;
        int _state;
        readonly bool _ownsHandle;
        bool _finalizeSuppressed;

        protected SafeHandle(nint invalidHandleValue, bool ownsHandle)
        {
            handle = invalidHandleValue;
            _state = RefCountOne;
            _ownsHandle = ownsHandle;
            _finalizeSuppressed = !ownsHandle;
        }

        ~SafeHandle()
        {
            if (!_finalizeSuppressed) Dispose(false);
        }

        public bool IsClosed => (Volatile.Read(ref _state) & Closed) == Closed;

        /// <summary>Whether releasing it closes the handle, as .NET's internal OwnsHandle.</summary>
        internal bool OwnsHandle => _ownsHandle;

        public abstract bool IsInvalid { get; }

        protected void SetHandle(nint handle) => this.handle = handle;

        public nint DangerousGetHandle() => handle;

        public void Close() => Dispose();

        public void Dispose()
        {
            Dispose(true);
            _finalizeSuppressed = true;
        }

        protected virtual void Dispose(bool disposing) => InternalRelease(true);

        /// <summary>The handle closed without releasing it: what holds it now releases it.</summary>
        public void SetHandleAsInvalid()
        {
            Interlocked.Or(ref _state, Closed);
            _finalizeSuppressed = true;
        }

        protected abstract bool ReleaseHandle();

        /// <summary>A reference more, which keeps a disposed handle open until it is let go of; a closed one is .NET's ObjectDisposedException.</summary>
        public void DangerousAddRef(ref bool success)
        {
            int oldState, newState;
            do
            {
                oldState = Volatile.Read(ref _state);
                ObjectDisposedException.ThrowIf((oldState & Closed) != 0, this);
                newState = oldState + RefCountOne;
            } while (Interlocked.CompareExchange(ref _state, newState, oldState) != oldState);
            success = true;
        }

        public void DangerousRelease() => InternalRelease(false);

        /// <summary>.NET's InternalRelease: a reference let go of, the handle closed at the last one, and released there where it is owned and valid.</summary>
        void InternalRelease(bool disposeOrFinalizeOperation)
        {
            bool performRelease;
            int oldState, newState;
            do
            {
                oldState = Volatile.Read(ref _state);
                if (disposeOrFinalizeOperation && (oldState & Disposed) != 0) return;
                ObjectDisposedException.ThrowIf((oldState & RefCount) == 0, this);
                performRelease = (oldState & (RefCount | Closed)) == RefCountOne && _ownsHandle && !IsInvalid;
                newState = oldState - RefCountOne;
                if ((oldState & RefCount) == RefCountOne) newState |= Closed;
                if (disposeOrFinalizeOperation) newState |= Disposed;
            } while (Interlocked.CompareExchange(ref _state, newState, oldState) != oldState);
            if (performRelease) ReleaseHandle();
        }
    }
}

namespace Microsoft.Win32.SafeHandles
{
    using System;
    /// <summary>.NET's: a handle of 0 or -1 is not one.</summary>
    public abstract class SafeHandleZeroOrMinusOneIsInvalid : System.Runtime.InteropServices.SafeHandle
    {
        protected SafeHandleZeroOrMinusOneIsInvalid(bool ownsHandle) : base(0, ownsHandle) { }

        public override bool IsInvalid => handle == 0 || handle == -1;
    }
}
