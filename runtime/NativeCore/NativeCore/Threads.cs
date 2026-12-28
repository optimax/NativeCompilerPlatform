// Threads (TO-DO "Async and Await", step 2; Documents/architecture/threads-and-async-v1-draft.md, section 3): the system's
// slim reader/writer locks and condition variables behind the core's locks, the monitors C#'s lock and Monitor take,
// the system threads behind Thread, and the foreground threads a program waits for when Main returns.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using System.Threading;
    /// <summary>
    /// A system lock: a slim reader/writer lock taken exclusively, not recursive, with two condition variables to wait on
    /// while it is held (the second for whatever a user needs apart). A class object, so that the system's words never move.
    /// </summary>
    sealed unsafe class SystemLock
    {
#if UNIX
        // Heap-allocated 160-byte block: pthread_mutex_t (64 bytes @ 0), pthread_cond_t #1 (48 bytes @ 64), pthread_cond_t #2 (48 bytes @ 112).
        nint _state;

        byte* Ensure()
        {
            var p = Interlocked.CompareExchange(ref _state, 0, 0);
            if (p != 0) return (byte*)p;
            var block = (byte*)LibSystem.Calloc(1, 160);
            if (block == null) throw new OutOfMemoryException();
            LibSystem.PthreadMutexInit(block, null);
            LibSystem.PthreadCondInit(block + 64, null);
            LibSystem.PthreadCondInit(block + 112, null);
            var existing = Interlocked.CompareExchange(ref _state, (nint)block, 0);
            if (existing != 0)
            {
                LibSystem.PthreadCondDestroy(block + 112);
                LibSystem.PthreadCondDestroy(block + 64);
                LibSystem.PthreadMutexDestroy(block);
                LibSystem.Free(block);
                return (byte*)existing;
            }
            return block;
        }

        ~SystemLock()
        {
            var p = Interlocked.Exchange(ref _state, 0);
            if (p != 0)
            {
                var block = (byte*)p;
                LibSystem.PthreadCondDestroy(block + 112);
                LibSystem.PthreadCondDestroy(block + 64);
                LibSystem.PthreadMutexDestroy(block);
                LibSystem.Free(block);
            }
        }

        public void Enter() => LibSystem.PthreadMutexLock(Ensure());

        public bool TryEnter() => LibSystem.PthreadMutexTryLock(Ensure()) == 0;

        public void Exit() => LibSystem.PthreadMutexUnlock(Ensure());

        public bool Wait(uint milliseconds, bool second = false)
        {
            var block = Ensure();
            var cond = second ? block + 112 : block + 64;
            if (milliseconds == uint.MaxValue)
            {
                LibSystem.PthreadCondWait(cond, block);
                return true;
            }
            DarwinTimeSpec ts = default;
            LibSystem.ClockGetTime(LibSystem.CLOCK_REALTIME, &ts);
            long addNs = (long)milliseconds * 1_000_000L;
            ts.TvSec += addNs / 1_000_000_000L;
            ts.TvNSec += addNs % 1_000_000_000L;
            if (ts.TvNSec >= 1_000_000_000L)
            {
                ts.TvSec += 1;
                ts.TvNSec -= 1_000_000_000L;
            }
            return LibSystem.PthreadCondTimedWait(cond, block, &ts) != LibSystem.ETIMEDOUT;
        }

        public void WakeOne(bool second = false)
        {
            var block = Ensure();
            LibSystem.PthreadCondSignal(second ? block + 112 : block + 64);
        }

        public void WakeAll(bool second = false)
        {
            var block = Ensure();
            LibSystem.PthreadCondBroadcast(second ? block + 112 : block + 64);
        }

        public bool WaitUntil(long deadline, bool second = false)
        {
            if (deadline == long.MaxValue)
            {
                Wait(uint.MaxValue, second);
                return true;
            }
            var left = deadline - Environment.TickCount64;
            if (left <= 0) return false;
            Wait(left >= uint.MaxValue ? uint.MaxValue - 1 : (uint)left, second);
            return true;
        }
#else
        nint _lock, _condition, _second;

        public void Enter()
        {
            fixed (nint* l = &_lock) Kernel32.AcquireSRWLockExclusive(l);
        }

        public bool TryEnter()
        {
            fixed (nint* l = &_lock) return Kernel32.TryAcquireSRWLockExclusive(l) != 0;
        }

        public void Exit()
        {
            fixed (nint* l = &_lock) Kernel32.ReleaseSRWLockExclusive(l);
        }

        /// <summary>Lets the lock go while it waits to be woken or for the time to pass, then takes it again; false when the time passed.</summary>
        public bool Wait(uint milliseconds, bool second = false)
        {
            fixed (nint* l = &_lock)
            fixed (nint* c = &_condition)
            fixed (nint* d = &_second)
                return Kernel32.SleepConditionVariableSRW(second ? d : c, l, milliseconds, 0) != 0;
        }

        public void WakeOne(bool second = false)
        {
            fixed (nint* c = &_condition)
            fixed (nint* d = &_second)
                Kernel32.WakeConditionVariable(second ? d : c);
        }

        public void WakeAll(bool second = false)
        {
            fixed (nint* c = &_condition)
            fixed (nint* d = &_second)
                Kernel32.WakeAllConditionVariable(second ? d : c);
        }

        /// <summary>Waits, holding the lock, until woken or deadline (TickCount64; long.MaxValue for none) passes; false once it passed.</summary>
        public bool WaitUntil(long deadline, bool second = false)
        {
            if (deadline == long.MaxValue)
            {
                Wait(Kernel32.Infinite, second);
                return true;
            }
            var left = deadline - Environment.TickCount64;
            if (left <= 0) return false;
            Wait(left >= Kernel32.Infinite ? Kernel32.Infinite - 1 : (uint)left, second);
            return true;
        }
#endif

        /// <summary>When a wait of so many milliseconds ends: long.MaxValue for -1, which is forever; a negative time otherwise fails.</summary>
        public static long Deadline(int millisecondsTimeout)
        {
            if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException("millisecondsTimeout", "Number must be either non-negative and less than or equal to Int32.MaxValue or -1.");
            return millisecondsTimeout == -1 ? long.MaxValue : Environment.TickCount64 + millisecondsTimeout;
        }

        /// <summary>A TimeSpan's milliseconds for a wait: -1 or 0 to Int32.MaxValue, as .NET takes them.</summary>
        public static int Milliseconds(TimeSpan timeout)
        {
            var milliseconds = (long)timeout.TotalMilliseconds;
            if (milliseconds < -1 || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException("timeout", "The value needs to translate in milliseconds to -1 (signifying an infinite timeout), 0, or a positive integer less than or equal to the maximum allowed timer duration.");
            return (int)milliseconds;
        }
    }

    /// <summary>
    /// An object's monitor (C#'s lock, Monitor): recursive, held by one thread at a time, with Wait, Pulse and PulseAll.
    /// Threads taking it wait on the gate's first condition, and one is woken when it is let go; a Wait takes a ticket and
    /// waits on the second, and a Pulse lets the oldest waiting ticket go, PulseAll every one. Monitors finds or makes it
    /// for its object and lets it go when no thread holds, takes or waits on it.
    /// </summary>
    sealed class ObjectMonitor
    {
        readonly SystemLock _gate = new SystemLock();
        uint _owner;
        int _recursion, _contenders;
        long _nextTicket, _released;

        /// <summary>The threads that hold, take or wait on it, counted by Monitors under its stripe's lock.</summary>
        internal int Users;

        /// <summary>The next idle monitor in its stripe's list (Monitors).</summary>
        internal ObjectMonitor? NextIdle;

        ~ObjectMonitor()
        {
            Object.Free(_gate);
        }

#if UNIX
        static uint Me => LibSystem.CurrentThreadId();
#else
        static uint Me => Kernel32.GetCurrentThreadId();
#endif

        public bool HeldByCurrentThread => _owner == Me;

        public bool Enter(long deadline)
        {
            var me = Me;
            _gate.Enter();
            try
            {
                if (_owner == me)
                {
                    _recursion++;
                    return true;
                }
                if (!Take(me, deadline)) return false;
                _recursion = 1;
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        /// <summary>Under the gate: waits until no thread holds it, then holds it; false when the time passed first.</summary>
        bool Take(uint me, long deadline)
        {
            if (_owner != 0)
            {
                _contenders++;
                try
                {
                    while (_owner != 0)
                        if (!_gate.WaitUntil(deadline)) return false;
                }
                finally
                {
                    _contenders--;
                }
            }
            _owner = me;
            return true;
        }

        /// <summary>Under the gate: no thread holds it now, and one waiting to take it is woken.</summary>
        void LetGo()
        {
            _owner = 0;
            if (_contenders > 0) _gate.WakeOne();
        }

        public void Exit()
        {
            _gate.Enter();
            try
            {
                Owned();
                if (--_recursion == 0) LetGo();
            }
            finally
            {
                _gate.Exit();
            }
        }

        void Owned()
        {
            if (_owner != Me) throw new SynchronizationLockException("Object synchronization method was called from an unsynchronized block of code.");
        }

        /// <summary>Lets the monitor go, waits for a pulse or for the time to pass, then holds it again as before; whether it was pulsed.</summary>
        public bool Wait(long deadline)
        {
            var me = Me;
            _gate.Enter();
            try
            {
                Owned();
                var recursion = _recursion;
                var ticket = _nextTicket++;
                _recursion = 0;
                LetGo();
                var pulsed = true;
                while (ticket >= _released)
                    if (!_gate.WaitUntil(deadline, second: true))
                    {
                        pulsed = false;
                        break;
                    }
                Take(me, long.MaxValue);
                _recursion = recursion;
                return pulsed;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void Pulse(bool all)
        {
            _gate.Enter();
            try
            {
                Owned();
                if (all) _released = _nextTicket;
                else if (_released < _nextTicket) _released++;
                _gate.WakeAll(second: true);
            }
            finally
            {
                _gate.Exit();
            }
        }
    }

    /// <summary>
    /// The objects' monitors, in 16 stripes by the object's identity, each a table keyed by the object under a lock of its
    /// own: a monitor is found, or taken from the stripe's idle ones, when first used, and given back when idle again, so
    /// that the table holds only objects in use, which are alive. A stripe's table is made when it is used and freed when
    /// it is empty, and the stripes are static fields, not an array: while no thread uses a monitor the core holds no
    /// counted object for them (a program's count of live objects stays its own).
    /// </summary>
    static class Monitors
    {
        sealed class Stripe
        {
            public readonly SystemLock Lock = new SystemLock();
            // The first four objects in use, held inline, so that an uncontended lock makes no table (TO-DO "Async and Await
            // II"); others in a table made when needed and freed when empty. A slot is cleared when its monitor goes idle.
            public object? Key0, Key1, Key2, Key3;
            public ObjectMonitor? Monitor0, Monitor1, Monitor2, Monitor3;
            public Dictionary<object, ObjectMonitor>? Monitors;
            public ObjectMonitor? Idle;

            /// <summary>The inline slot that holds an object, 0 to 3; for null, a free one; -1 for none.</summary>
            public int SlotOf(object? obj) =>
                ReferenceEquals(Key0, obj) ? 0 : ReferenceEquals(Key1, obj) ? 1 : ReferenceEquals(Key2, obj) ? 2 : ReferenceEquals(Key3, obj) ? 3 : -1;

            public ObjectMonitor? MonitorAt(int slot) => slot switch { 0 => Monitor0, 1 => Monitor1, 2 => Monitor2, _ => Monitor3 };

            public void Set(int slot, object? obj, ObjectMonitor? monitor)
            {
                switch (slot)
                {
                    case 0: Key0 = obj; Monitor0 = monitor; break;
                    case 1: Key1 = obj; Monitor1 = monitor; break;
                    case 2: Key2 = obj; Monitor2 = monitor; break;
                    default: Key3 = obj; Monitor3 = monitor; break;
                }
            }

            /// <summary>The object's monitor in use: inline, or in the table; null for none.</summary>
            public ObjectMonitor? InUse(object obj)
            {
                var slot = SlotOf(obj);
                if (slot >= 0) return MonitorAt(slot);
                return Monitors != null && Monitors.TryGetValue(obj, out var monitor) ? monitor : null;
            }
        }

        // Made when first needed, by whichever thread wins: a static initializer of the core runs at every program's start.
        static Stripe? s_0, s_1, s_2, s_3, s_4, s_5, s_6, s_7, s_8, s_9, s_10, s_11, s_12, s_13, s_14, s_15;

        static Stripe Made(ref Stripe? stripe)
        {
            long outside = NativeCore.Lasting.Begin();
            var made = new Stripe();
            NativeCore.Lasting.End(outside);
            var other = Interlocked.CompareExchange(ref stripe, made, null);
            if (other == null) return made;
            Object.Free(made.Lock);
            Object.Free(made);
            return other;
        }

        static Stripe StripeOf(object obj)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
            switch ((uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj) % 16)
            {
                case 0: return Volatile.Read(ref s_0) ?? Made(ref s_0);
                case 1: return Volatile.Read(ref s_1) ?? Made(ref s_1);
                case 2: return Volatile.Read(ref s_2) ?? Made(ref s_2);
                case 3: return Volatile.Read(ref s_3) ?? Made(ref s_3);
                case 4: return Volatile.Read(ref s_4) ?? Made(ref s_4);
                case 5: return Volatile.Read(ref s_5) ?? Made(ref s_5);
                case 6: return Volatile.Read(ref s_6) ?? Made(ref s_6);
                case 7: return Volatile.Read(ref s_7) ?? Made(ref s_7);
                case 8: return Volatile.Read(ref s_8) ?? Made(ref s_8);
                case 9: return Volatile.Read(ref s_9) ?? Made(ref s_9);
                case 10: return Volatile.Read(ref s_10) ?? Made(ref s_10);
                case 11: return Volatile.Read(ref s_11) ?? Made(ref s_11);
                case 12: return Volatile.Read(ref s_12) ?? Made(ref s_12);
                case 13: return Volatile.Read(ref s_13) ?? Made(ref s_13);
                case 14: return Volatile.Read(ref s_14) ?? Made(ref s_14);
                default: return Volatile.Read(ref s_15) ?? Made(ref s_15);
            }
        }

        /// <summary>The object's monitor, which the calling thread now counts as a user of until Done.</summary>
        public static ObjectMonitor Use(object obj)
        {
            var stripe = StripeOf(obj);
            stripe.Lock.Enter();
            try
            {
                var monitor = stripe.InUse(obj);
                if (monitor == null)
                {
                    monitor = stripe.Idle ?? new ObjectMonitor();
                    stripe.Idle = monitor.NextIdle;
                    monitor.NextIdle = null;
                    var free = stripe.SlotOf(null);
                    if (free >= 0) stripe.Set(free, obj, monitor);
                    else (stripe.Monitors ??= new Dictionary<object, ObjectMonitor>(ReferenceEqualityComparer.Instance!)).Add(obj, monitor);
                }
                monitor.Users++;
                return monitor;
            }
            finally
            {
                stripe.Lock.Exit();
            }
        }

        /// <summary>The object's monitor where a thread uses it; null where none does.</summary>
        public static ObjectMonitor? Find(object obj)
        {
            var stripe = StripeOf(obj);
            stripe.Lock.Enter();
            try
            {
                return stripe.InUse(obj);
            }
            finally
            {
                stripe.Lock.Exit();
            }
        }

        /// <summary>One use fewer: an idle monitor leaves its slot or the table for the stripe's idle ones, and an empty table is freed.</summary>
        public static void Done(object obj, ObjectMonitor monitor)
        {
            var stripe = StripeOf(obj);
            stripe.Lock.Enter();
            try
            {
                if (--monitor.Users == 0)
                {
                    var slot = stripe.SlotOf(obj);
                    if (slot >= 0) stripe.Set(slot, null, null);
                    else
                    {
                        var monitors = stripe.Monitors!;
                        monitors.Remove(obj);
                        if (monitors.Count == 0)
                        {
                            stripe.Monitors = null;
                            Object.Free(monitors);
                        }
                    }
                    monitor.NextIdle = stripe.Idle;
                    stripe.Idle = monitor;
                }
            }
            finally
            {
                stripe.Lock.Exit();
            }
        }

        /// <summary>The monitor a thread holds, for Exit, Wait and Pulse: SynchronizationLockException where none is held.</summary>
        public static ObjectMonitor Held(object obj) =>
            Find(obj) ?? throw new SynchronizationLockException("Object synchronization method was called from an unsynchronized block of code.");
    }

    /// <summary>The static members of Monitor: each object's monitor (Monitors).</summary>
    static class StaticMonitorMembers
    {
        public static void Enter(object obj) => Monitors.Use(obj).Enter(long.MaxValue);

        public static void Enter(object obj, ref bool lockTaken)
        {
            if (lockTaken) throw new ArgumentException("The lockTaken argument must be set to false before calling this method.", nameof(lockTaken));
            Enter(obj);
            lockTaken = true;
        }

        public static bool TryEnter(object obj) => TryEnter(obj, 0);

        public static bool TryEnter(object obj, int millisecondsTimeout)
        {
            var deadline = SystemLock.Deadline(millisecondsTimeout);
            var monitor = Monitors.Use(obj);
            if (monitor.Enter(deadline)) return true;
            Monitors.Done(obj, monitor);
            return false;
        }

        public static bool TryEnter(object obj, TimeSpan timeout) => TryEnter(obj, SystemLock.Milliseconds(timeout));

        public static void TryEnter(object obj, ref bool lockTaken) => TryEnter(obj, 0, ref lockTaken);

        public static void TryEnter(object obj, int millisecondsTimeout, ref bool lockTaken)
        {
            if (lockTaken) throw new ArgumentException("The lockTaken argument must be set to false before calling this method.", nameof(lockTaken));
            lockTaken = TryEnter(obj, millisecondsTimeout);
        }

        public static void TryEnter(object obj, TimeSpan timeout, ref bool lockTaken) => TryEnter(obj, SystemLock.Milliseconds(timeout), ref lockTaken);

        public static void Exit(object obj)
        {
            var monitor = Monitors.Held(obj);
            monitor.Exit();
            Monitors.Done(obj, monitor);
        }

        public static bool IsEntered(object obj) => Monitors.Find(obj) is { } monitor && monitor.HeldByCurrentThread;

        public static bool Wait(object obj) => Monitors.Held(obj).Wait(long.MaxValue);

        public static bool Wait(object obj, int millisecondsTimeout) => Monitors.Held(obj).Wait(SystemLock.Deadline(millisecondsTimeout));

        public static bool Wait(object obj, TimeSpan timeout) => Wait(obj, SystemLock.Milliseconds(timeout));

        public static void Pulse(object obj) => Monitors.Held(obj).Pulse(false);

        public static void PulseAll(object obj) => Monitors.Held(obj).Pulse(true);
    }

    /// <summary>
    /// What C#'s lock statement calls, as C# lowers it: Monitor.Enter(o, ref taken) in a try whose finally exits when
    /// taken; on a System.Threading.Lock, its Enter and Exit.
    /// </summary>
    static class Locks
    {
        public static void Enter(object obj, ref bool taken) => StaticMonitorMembers.Enter(obj, ref taken);

        public static void Exit(object obj) => StaticMonitorMembers.Exit(obj);

        public static void EnterLock(System.Threading.Lock held)
        {
            if (held == null) throw new NullReferenceException();
            held.Enter();
        }

        public static void ExitLock(System.Threading.Lock held) => held.Exit();
    }

    /// <summary>
    /// The system threads behind Thread: a started thread is registered by a number, which the system gives the thread's
    /// entry, and the entry finds the Thread by it, so that no object travels as a pointer.
    /// </summary>
    static unsafe class Threads
    {
#if UNIX
        static int s_lock;
        static Dictionary<int, Thread>? s_starting;
        static int s_lastKey;

        static void Locked(Action<Dictionary<int, Thread>> change)
        {
            fixed (int* l = &s_lock)
            {
                LibSystem.AcquireLock(l);
                try
                {
                    if (s_starting == null) { long outside = NativeCore.Lasting.Begin(); s_starting = new Dictionary<int, Thread>(); NativeCore.Lasting.End(outside); }
                    var starting = s_starting;
                    change(starting);
                    if (starting.Count == 0)
                    {
                        s_starting = null;
                        Object.Free(starting);
                    }
                }
                finally
                {
                    LibSystem.ReleaseLock(l);
                }
            }
        }

        public static nint Start(Thread thread, int maxStackSize, out uint systemId)
        {
            var key = Interlocked.Increment(ref s_lastKey);
            Locked(starting => starting.Add(key, thread));
            nint tid = 0;
            delegate* unmanaged<void*, void*> entry = &Entry;
            int rc;
            if (maxStackSize > 0)
            {
                // Darwin pthread_attr_t is 64 bytes (8-byte aligned).
                long* attr = stackalloc long[8];
                LibSystem.PthreadAttrInit(attr);
                nuint stack = (nuint)maxStackSize;
                if (stack < 16384) stack = 16384;
                LibSystem.PthreadAttrSetStackSize(attr, stack);
                rc = LibSystem.PthreadCreate(&tid, attr, (void*)entry, (void*)(nint)key);
                LibSystem.PthreadAttrDestroy(attr);
            }
            else
            {
                rc = LibSystem.PthreadCreate(&tid, null, (void*)entry, (void*)(nint)key);
            }
            if (rc != 0)
            {
                Locked(starting => starting.Remove(key));
                throw new OutOfMemoryException("Thread failed to start.");
            }
#if MACOS
            ulong id = 0;
            LibSystem.PthreadThreadIdNp(tid, &id);
            systemId = (uint)id;
#else
            systemId = unchecked((uint)(ulong)tid);
#endif
            return tid;
        }

        [UnmanagedCallersOnly]
        static void* Entry(void* parameter)
        {
            var key = (int)(nint)parameter;
            Thread thread = null!;
            Locked(starting =>
            {
                thread = starting[key];
                starting.Remove(key);
            });
            try
            {
                thread.Run();
            }
            catch (Exception e)
            {
                LibSystem.ExitProcess(Startup.Unhandled(e));
            }
            return null;
        }
#else
        // The threads starting, by their numbers, under a system lock of a static word (a static initializer of the core
        // runs at every program's start): the table is made when the first thread starts.
        static nint s_lock;
        static Dictionary<int, Thread>? s_starting;
        static int s_lastKey;

        /// <summary>A change of the threads starting, under the lock; the table is freed once empty, so that it holds no counted object while none starts.</summary>
        static void Locked(Action<Dictionary<int, Thread>> change)
        {
            fixed (nint* l = &s_lock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
                try
                {
                    if (s_starting == null) { long outside = NativeCore.Lasting.Begin(); s_starting = new Dictionary<int, Thread>(); NativeCore.Lasting.End(outside); }
                    var starting = s_starting;
                    change(starting);
                    if (starting.Count == 0)
                    {
                        s_starting = null;
                        Object.Free(starting);
                    }
                }
                finally
                {
                    Kernel32.ReleaseSRWLockExclusive(l);
                }
            }
        }

        /// <summary>Starts a system thread for the Thread, with the stack size asked for (0 for the program's own), and gives its handle and id.</summary>
        public static nint Start(Thread thread, int maxStackSize, out uint systemId)
        {
            var key = Interlocked.Increment(ref s_lastKey);
            Locked(starting => starting.Add(key, thread));
            uint id;
            delegate* unmanaged<void*, uint> entry = &Entry;
            var handle = Kernel32.CreateThread(0, (nuint)maxStackSize, entry, (void*)(nint)key, maxStackSize > 0 ? Kernel32.StackSizeIsReservation : 0, &id);
            if (handle == 0)
            {
                Locked(starting => starting.Remove(key));
                throw new OutOfMemoryException("Thread failed to start.");
            }
            systemId = id;
            return handle;
        }

        /// <summary>
        /// A system thread's start: the Thread registered by the number it is given runs; an exception escaping it is
        /// unhandled, reported as .NET reports it, and ends the process with .NET's exit code.
        /// </summary>
        [UnmanagedCallersOnly]
        static uint Entry(void* parameter)
        {
            var key = (int)(nint)parameter;
            Thread thread = null!;
            Locked(starting =>
            {
                thread = starting[key];
                starting.Remove(key);
            });
            try
            {
                thread.Run();
            }
            catch (Exception e)
            {
                Kernel32.ExitProcess(unchecked((uint)Startup.Unhandled(e)));
            }
            return 0;
        }
#endif
    }

    /// <summary>
    /// The foreground threads running, which keep the program when Main returns, as .NET's.
    /// </summary>
    static unsafe class ForegroundThreads
    {
#if UNIX
        static SystemLock? s_gate;
        static int s_count;

        static SystemLock Gate()
        {
            var gate = Volatile.Read(ref s_gate);
            if (gate != null) return gate;
            long outside = NativeCore.Lasting.Begin();
            var made = new SystemLock();
            NativeCore.Lasting.End(outside);
            var existing = Interlocked.CompareExchange(ref s_gate, made, null);
            if (existing == null) return made;
            Object.Free(made);
            return existing;
        }

        public static void Change(int by)
        {
            var gate = Gate();
            gate.Enter();
            s_count += by;
            if (s_count == 0) gate.WakeAll();
            gate.Exit();
        }

        public static void Exiting()
        {
            if (Volatile.Read(ref s_count) <= 0) return;
            var gate = Gate();
            gate.Enter();
            while (s_count > 0) gate.Wait(uint.MaxValue);
            gate.Exit();
        }
#else
        static nint s_lock, s_none;
        static int s_count;

        public static void Change(int by)
        {
            fixed (nint* l = &s_lock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
                if (s_none == 0) s_none = Kernel32.CreateEventW(0, 1, 1, null);
                s_count += by;
                if (s_count == 0) Kernel32.SetEvent(s_none);
                else Kernel32.ResetEvent(s_none);
                Kernel32.ReleaseSRWLockExclusive(l);
            }
        }

        /// <summary>When Main returns: waits until no foreground thread runs.</summary>
        public static void Exiting()
        {
            while (Volatile.Read(ref s_count) > 0) Kernel32.WaitForSingleObject(s_none, Kernel32.Infinite);
        }
#endif
    }
}
