// System.Threading's synchronization types in the native core, across threads (TO-DO "Async and Await", step 2): each keeps
// its state under a system lock (NativeCore.SystemLock) and waits on its condition variable, as .NET's types behave:
// SemaphoreSlim, ManualResetEventSlim, CountdownEvent and SpinLock; and the system's events behind WaitHandle,
// EventWaitHandle, ManualResetEvent and AutoResetEvent. A wait's time is -1 for none or milliseconds, or a TimeSpan.
#nullable enable

namespace System.Threading
{
    public class SemaphoreSlim : IDisposable
    {
        readonly NativeCore.SystemLock _gate = new NativeCore.SystemLock();
        readonly int _maximum;
        System.Collections.Generic.Queue<System.Threading.Tasks.Task<bool>>? _asyncWaiters;
        int _count;

        public SemaphoreSlim(int initialCount) : this(initialCount, int.MaxValue) { }

        public SemaphoreSlim(int initialCount, int maxCount)
        {
            if (initialCount < 0 || initialCount > maxCount) throw new ArgumentOutOfRangeException(nameof(initialCount), initialCount, "The initialCount argument must be non-negative and less than or equal to the maximumCount.");
            if (maxCount <= 0) throw new ArgumentOutOfRangeException(nameof(maxCount), maxCount, "The maximumCount argument must be a positive number. If a maximum is not required, use the constructor without a maxCount parameter.");
            _count = initialCount;
            _maximum = maxCount;
        }

        ~SemaphoreSlim()
        {
            if (_asyncWaiters != null) Object.Free(_asyncWaiters);
            Object.Free(_gate);
        }

        public int CurrentCount => Volatile.Read(ref _count);

        public void Wait() => Wait(-1);

        public bool Wait(TimeSpan timeout) => Wait(NativeCore.SystemLock.Milliseconds(timeout));

        public bool Wait(int millisecondsTimeout)
        {
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            _gate.Enter();
            try
            {
                while (_count == 0)
                    if (!_gate.WaitUntil(deadline)) return false;
                _count--;
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public System.Threading.Tasks.Task WaitAsync() => WaitAsync(CancellationToken.None);

        public System.Threading.Tasks.Task WaitAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return System.Threading.Tasks.Task.FromCanceled(cancellationToken);
            System.Threading.Tasks.Task<bool> waiter;
            _gate.Enter();
            try
            {
                if (_count > 0 && (_asyncWaiters == null || _asyncWaiters.Count == 0))
                {
                    _count--;
                    return System.Threading.Tasks.Task.CompletedTask;
                }
                _asyncWaiters ??= new System.Collections.Generic.Queue<System.Threading.Tasks.Task<bool>>();
                waiter = new System.Threading.Tasks.Task<bool>(System.Threading.Tasks.Task.WaitingForActivation,
                    System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously, null);
                _asyncWaiters.Enqueue(waiter);
            }
            finally
            {
                _gate.Exit();
            }
            if (cancellationToken.CanBeCanceled)
            {
                var reg = cancellationToken.Register(() => waiter.TrySetCanceled(cancellationToken, null));
                waiter.AddContinuation(() => reg.Dispose(), onPool: false);
            }
            return waiter;
        }

        public int Release() => Release(1);

        /// <summary>Lets so many more threads in; the count before.</summary>
        public int Release(int releaseCount)
        {
            if (releaseCount < 1) throw new ArgumentOutOfRangeException(nameof(releaseCount), releaseCount, "The releaseCount argument must be greater than zero.");
            System.Collections.Generic.List<System.Threading.Tasks.Task<bool>>? toWake = null;
            int before;
            _gate.Enter();
            try
            {
                before = _count;
                if (_maximum - before < releaseCount) throw new SemaphoreFullException();
                int remaining = releaseCount;
                if (_asyncWaiters != null)
                {
                    while (remaining > 0 && _asyncWaiters.Count > 0)
                    {
                        var waiter = _asyncWaiters.Dequeue();
                        if (waiter.IsCompleted) continue; // Canceled while queued
                        (toWake ??= new System.Collections.Generic.List<System.Threading.Tasks.Task<bool>>()).Add(waiter);
                        remaining--;
                    }
                }
                if (remaining > 0)
                {
                    _count = before + remaining;
                    _gate.WakeAll();
                }
            }
            finally
            {
                _gate.Exit();
            }
            if (toWake != null)
            {
                for (int i = 0; i < toWake.Count; i++)
                {
                    if (!toWake[i].TrySetResult(true))
                    {
                        // Race: canceled right as we dequeued it; return the slot.
                        Release(1);
                    }
                }
                Object.Free(toWake);
            }
            return before;
        }

        public void Dispose() { }
    }

    public class SemaphoreFullException : SystemException
    {
        public SemaphoreFullException() : base("Adding the specified count to the semaphore would cause it to exceed its maximum count.") { }
        public SemaphoreFullException(string? message) : base(message) { }
        public SemaphoreFullException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class ManualResetEventSlim : IDisposable
    {
        readonly NativeCore.SystemLock _gate = new NativeCore.SystemLock();
        bool _set;

        public ManualResetEventSlim() : this(false) { }

        public ManualResetEventSlim(bool initialState) { _set = initialState; }

        public ManualResetEventSlim(bool initialState, int spinCount) : this(initialState) { }

        ~ManualResetEventSlim()
        {
            Object.Free(_gate);
        }

        public bool IsSet => Volatile.Read(ref _set);

        public void Set()
        {
            _gate.Enter();
            _set = true;
            _gate.WakeAll();
            _gate.Exit();
        }

        public void Reset()
        {
            _gate.Enter();
            _set = false;
            _gate.Exit();
        }

        public void Wait() => Wait(-1);

        public void Wait(CancellationToken cancellationToken) => Wait(-1, cancellationToken);

        public bool Wait(TimeSpan timeout) => Wait(NativeCore.SystemLock.Milliseconds(timeout));

        public bool Wait(int millisecondsTimeout) => Wait(millisecondsTimeout, CancellationToken.None);

        public bool Wait(int millisecondsTimeout, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            CancellationTokenRegistration reg = default;
            if (cancellationToken.CanBeCanceled)
            {
                reg = cancellationToken.Register(() =>
                {
                    _gate.Enter();
                    _gate.WakeAll();
                    _gate.Exit();
                });
            }
            try
            {
                _gate.Enter();
                try
                {
                    while (!_set)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (!_gate.WaitUntil(deadline)) return false;
                    }
                    return true;
                }
                finally
                {
                    _gate.Exit();
                }
            }
            finally
            {
                reg.Dispose();
            }
        }

        public void Dispose() { }
    }

    public class CountdownEvent : IDisposable
    {
        readonly NativeCore.SystemLock _gate = new NativeCore.SystemLock();
        int _initial, _count;

        public CountdownEvent(int initialCount)
        {
            if (initialCount < 0) throw new ArgumentOutOfRangeException(nameof(initialCount));
            _initial = _count = initialCount;
        }

        ~CountdownEvent()
        {
            Object.Free(_gate);
        }

        public int CurrentCount => Volatile.Read(ref _count);

        public int InitialCount => _initial;

        public bool IsSet => Volatile.Read(ref _count) <= 0;

        public bool Signal() => Signal(1);

        /// <summary>Counts down; whether that set the event.</summary>
        public bool Signal(int signalCount)
        {
            if (signalCount <= 0) throw new ArgumentOutOfRangeException(nameof(signalCount));
            _gate.Enter();
            try
            {
                if (_count < signalCount) throw new InvalidOperationException("Invalid attempt made to decrement the event's count below zero.");
                _count -= signalCount;
                if (_count > 0) return false;
                _gate.WakeAll();
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void AddCount() => AddCount(1);

        public void AddCount(int signalCount)
        {
            if (!TryAddCount(signalCount)) throw new InvalidOperationException("The event is already signaled and cannot be incremented.");
        }

        public bool TryAddCount() => TryAddCount(1);

        public bool TryAddCount(int signalCount)
        {
            if (signalCount <= 0) throw new ArgumentOutOfRangeException(nameof(signalCount));
            _gate.Enter();
            try
            {
                if (_count <= 0) return false;
                if (_count > int.MaxValue - signalCount) throw new InvalidOperationException("The increment operation would cause the CurrentCount to overflow.");
                _count += signalCount;
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void Reset() => Reset(_initial);

        public void Reset(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            _gate.Enter();
            _initial = _count = count;
            if (count == 0) _gate.WakeAll();
            _gate.Exit();
        }

        public void Wait() => Wait(-1);

        public bool Wait(TimeSpan timeout) => Wait(NativeCore.SystemLock.Milliseconds(timeout));

        public bool Wait(int millisecondsTimeout)
        {
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            _gate.Enter();
            try
            {
                while (_count > 0)
                    if (!_gate.WaitUntil(deadline)) return false;
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void Dispose() { }
    }

    /// <summary>A spin lock: a word taken by a compare-exchange, spun on, yielding as SpinWait does; not recursive.</summary>
    public struct SpinLock
    {
        int _held;

        public SpinLock(bool enableThreadOwnerTracking) { _held = 0; }

        public bool IsHeld => Volatile.Read(ref _held) != 0;

        public void Enter(ref bool lockTaken)
        {
            if (lockTaken) throw new ArgumentException("The tookLock argument must be set to false before calling this method.", nameof(lockTaken));
            var spinner = new SpinWait();
            while (Interlocked.CompareExchange(ref _held, 1, 0) != 0) spinner.SpinOnce();
            lockTaken = true;
        }

        public void TryEnter(ref bool lockTaken)
        {
            if (lockTaken) throw new ArgumentException("The tookLock argument must be set to false before calling this method.", nameof(lockTaken));
            lockTaken = Interlocked.CompareExchange(ref _held, 1, 0) == 0;
        }

        public void Exit() => Exit(true);

        public void Exit(bool useMemoryBarrier)
        {
            if (Volatile.Read(ref _held) == 0) throw new SynchronizationLockException("The calling thread does not hold the lock.");
            Volatile.Write(ref _held, 0);
        }
    }

    /// <summary>A system object a thread can wait for: WaitOne blocks until it is signaled.</summary>
    public abstract class WaitHandle : IDisposable
    {
        public const int WaitTimeout = 0x102;

#if UNIX
        private protected NativeCore.SystemLock? _gate;
        private protected bool _signaled;
        private protected bool _manualReset;
        private protected bool _closed;

        ~WaitHandle()
        {
            Close();
        }

        public bool WaitOne() => WaitOne(-1);

        public bool WaitOne(TimeSpan timeout) => WaitOne(NativeCore.SystemLock.Milliseconds(timeout));

        public bool WaitOne(int millisecondsTimeout)
        {
            if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout), "Number must be either non-negative and less than or equal to Int32.MaxValue or -1.");
            if (_closed || _gate == null) throw new ObjectDisposedException(null, "Safe handle has been closed.");
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            _gate.Enter();
            try
            {
                while (!_signaled)
                    if (!_gate.WaitUntil(deadline)) return false;
                if (!_manualReset) _signaled = false;
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public virtual void Close()
        {
            _closed = true;
            if (_gate != null)
            {
                Object.Free(_gate);
                _gate = null;
            }
        }
#else
        private protected nint _handle;

        ~WaitHandle()
        {
            Close();
        }

        public bool WaitOne() => WaitOne(-1);

        public bool WaitOne(TimeSpan timeout) => WaitOne(NativeCore.SystemLock.Milliseconds(timeout));

        public bool WaitOne(int millisecondsTimeout)
        {
            if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout), "Number must be either non-negative and less than or equal to Int32.MaxValue or -1.");
            if (_handle == 0) throw new ObjectDisposedException(null, "Safe handle has been closed.");
            return NativeCore.Kernel32.WaitForSingleObject(_handle, unchecked((uint)millisecondsTimeout)) == NativeCore.Kernel32.WaitObject0;
        }

        public virtual void Close()
        {
            if (_handle != 0) NativeCore.Kernel32.CloseHandle(_handle);
            _handle = 0;
        }
#endif

        public void Dispose() => Close();
    }

    public enum EventResetMode { AutoReset, ManualReset }

    public class EventWaitHandle : WaitHandle
    {
        public unsafe EventWaitHandle(bool initialState, EventResetMode mode)
        {
            if (mode != EventResetMode.AutoReset && mode != EventResetMode.ManualReset) throw new ArgumentException("Value of flags is invalid.", nameof(mode));
#if UNIX
            _gate = new NativeCore.SystemLock();
            _signaled = initialState;
            _manualReset = mode == EventResetMode.ManualReset;
#else
            _handle = NativeCore.Kernel32.CreateEventW(0, mode == EventResetMode.ManualReset ? 1 : 0, initialState ? 1 : 0, null);
#endif
        }

        public bool Set()
        {
#if UNIX
            if (_closed || _gate == null) throw new ObjectDisposedException(null, "Safe handle has been closed.");
            _gate.Enter();
            _signaled = true;
            if (_manualReset) _gate.WakeAll();
            else _gate.WakeOne();
            _gate.Exit();
            return true;
#else
            return NativeCore.Kernel32.SetEvent(_handle) != 0;
#endif
        }

        public bool Reset()
        {
#if UNIX
            if (_closed || _gate == null) throw new ObjectDisposedException(null, "Safe handle has been closed.");
            _gate.Enter();
            _signaled = false;
            _gate.Exit();
            return true;
#else
            return NativeCore.Kernel32.ResetEvent(_handle) != 0;
#endif
        }
    }

    public sealed class ManualResetEvent : EventWaitHandle
    {
        public ManualResetEvent(bool initialState) : base(initialState, EventResetMode.ManualReset) { }
    }

    public sealed class AutoResetEvent : EventWaitHandle
    {
        public AutoResetEvent(bool initialState) : base(initialState, EventResetMode.AutoReset) { }
    }
}
