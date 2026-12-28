// System.Threading's locks in the native core (TO-DO "M6: Binder: Tasks and Locks"), across threads since TO-DO "Async and
// Await": a ReaderWriterLockSlim keeps each thread's holds (its reads, the one writer's and the one upgradeable reader's)
// under a system lock, waits on its condition variable, prefers waiting writers to new readers, and throws as .NET's does
// where a lock is taken against its policy or let go without being held; SpinWait spins, then yields the processor.
#nullable enable

namespace System.Threading
{
    using System.Collections.Generic;
    public class ReaderWriterLockSlim : IDisposable
    {
        readonly bool _recursion;
        readonly NativeCore.SystemLock _gate = new NativeCore.SystemLock();
        // Each reading thread's reads, by its system id: one thread's in fields (_soleReader, 0 for none), the others' in the
        // table. Natively Roslyn reads its semantic models' locks on one thread, and the table's lookups and changes at each
        // read were a twentieth of the C# frontend's lowering (TO-DO "Self-Hosting: The C# Frontend's Lowering and the Core
        // Natively at Speed").
        uint _soleReader;
        int _soleReads;
        readonly Dictionary<uint, int> _readers = new Dictionary<uint, int>();
        int _readersTotal;
        uint _writer, _upgrader;
        int _writes, _upgrades, _waitingWriters, _waitingReaders, _waitingUpgraders;

        public ReaderWriterLockSlim() : this(LockRecursionPolicy.NoRecursion) { }

        public ReaderWriterLockSlim(LockRecursionPolicy recursionPolicy) { _recursion = recursionPolicy == LockRecursionPolicy.SupportsRecursion; }

        ~ReaderWriterLockSlim()
        {
            Object.Free(_readers);
            Object.Free(_gate);
        }

        public LockRecursionPolicy RecursionPolicy => _recursion ? LockRecursionPolicy.SupportsRecursion : LockRecursionPolicy.NoRecursion;

#if UNIX
        static uint Me => NativeCore.LibSystem.CurrentThreadId();
#else
        static uint Me => NativeCore.Kernel32.GetCurrentThreadId();
#endif

        T Locked<T>(Func<T> read)
        {
            _gate.Enter();
            try { return read(); }
            finally { _gate.Exit(); }
        }

        int ReadsOf(uint thread) => thread == _soleReader ? _soleReads : _readers.Count > 0 && _readers.TryGetValue(thread, out var reads) ? reads : 0;

        /// <summary>A thread's reads set, under the gate: in the fields where it has them or where they are free, else in the table; none is no entry.</summary>
        void SetReads(uint thread, int reads)
        {
            if (thread == _soleReader)
            {
                _soleReads = reads;
                if (reads == 0) _soleReader = 0;
            }
            else if (_readers.Count > 0 && _readers.ContainsKey(thread))
            {
                if (reads == 0) _readers.Remove(thread);
                else _readers[thread] = reads;
            }
            else if (reads > 0)
            {
                if (_soleReader == 0)
                {
                    _soleReader = thread;
                    _soleReads = reads;
                }
                else _readers[thread] = reads;
            }
        }

        /// <summary>The threads that read, under the gate.</summary>
        int Readers => (_soleReader != 0 ? 1 : 0) + _readers.Count;

        public bool IsReadLockHeld => Locked(() => ReadsOf(Me) > 0);

        public bool IsWriteLockHeld => _writer == Me;

        public bool IsUpgradeableReadLockHeld => _upgrader == Me;

        public int RecursiveReadCount => Locked(() => ReadsOf(Me));

        public int RecursiveWriteCount => _writer == Me ? _writes : 0;

        public int RecursiveUpgradeCount => _upgrader == Me ? _upgrades : 0;

        public int CurrentReadCount => Locked(() => Readers);

        public int WaitingReadCount => _waitingReaders;

        public int WaitingWriteCount => _waitingWriters;

        public int WaitingUpgradeCount => _waitingUpgraders;

        public void EnterReadLock() => TryEnterReadLock(-1);

        public bool TryEnterReadLock(TimeSpan timeout) => TryEnterReadLock(NativeCore.SystemLock.Milliseconds(timeout));

        public bool TryEnterReadLock(int millisecondsTimeout)
        {
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            var me = Me;
            _gate.Enter();
            try
            {
                var reads = ReadsOf(me);
                if (!_recursion)
                {
                    if (reads > 0) throw new LockRecursionException("Recursive read lock acquisitions not allowed in this mode.");
                    if (_writer == me) throw new LockRecursionException("A read lock may not be acquired with the write lock held in this mode.");
                }
                // A thread that holds a lock of it already reads at once; others wait for the writer, and for writers waiting.
                if (reads == 0 && _writer != me && _upgrader != me)
                {
                    _waitingReaders++;
                    try
                    {
                        while (_writer != 0 || _waitingWriters > 0)
                            if (!_gate.WaitUntil(deadline)) return false;
                    }
                    finally
                    {
                        _waitingReaders--;
                    }
                }
                SetReads(me, reads + 1);
                _readersTotal++;
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void ExitReadLock()
        {
            var me = Me;
            _gate.Enter();
            try
            {
                var reads = ReadsOf(me);
                if (reads == 0) throw new SynchronizationLockException("The read lock is being released without being held.");
                SetReads(me, reads - 1);
                if (--_readersTotal == 0) _gate.WakeAll();
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void EnterUpgradeableReadLock() => TryEnterUpgradeableReadLock(-1);

        public bool TryEnterUpgradeableReadLock(TimeSpan timeout) => TryEnterUpgradeableReadLock(NativeCore.SystemLock.Milliseconds(timeout));

        public bool TryEnterUpgradeableReadLock(int millisecondsTimeout)
        {
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            var me = Me;
            _gate.Enter();
            try
            {
                if (_upgrader == me)
                {
                    if (!_recursion) throw new LockRecursionException("Recursive upgradeable lock acquisitions not allowed in this mode.");
                    _upgrades++;
                    return true;
                }
                if (ReadsOf(me) > 0) throw new LockRecursionException("Upgradeable lock may not be acquired with read lock held.");
                if (!_recursion && _writer == me) throw new LockRecursionException("Upgradeable lock may not be acquired with write lock held in this mode. Acquiring Upgradeable lock gives the ability to read along with an option to upgrade to a writer.");
                if (_writer != me)
                {
                    _waitingUpgraders++;
                    try
                    {
                        while (_upgrader != 0 || _writer != 0 || _waitingWriters > 0)
                            if (!_gate.WaitUntil(deadline)) return false;
                    }
                    finally
                    {
                        _waitingUpgraders--;
                    }
                }
                _upgrader = me;
                _upgrades = 1;
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void ExitUpgradeableReadLock()
        {
            _gate.Enter();
            try
            {
                if (_upgrader != Me) throw new SynchronizationLockException("The upgradeable lock is being released without being held.");
                if (--_upgrades == 0)
                {
                    _upgrader = 0;
                    _gate.WakeAll();
                }
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void EnterWriteLock() => TryEnterWriteLock(-1);

        public bool TryEnterWriteLock(TimeSpan timeout) => TryEnterWriteLock(NativeCore.SystemLock.Milliseconds(timeout));

        public bool TryEnterWriteLock(int millisecondsTimeout)
        {
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            var me = Me;
            _gate.Enter();
            try
            {
                if (_writer == me)
                {
                    if (!_recursion) throw new LockRecursionException("Recursive write lock acquisitions not allowed in this mode.");
                    _writes++;
                    return true;
                }
                if (ReadsOf(me) > 0) throw new LockRecursionException("Write lock may not be acquired with read lock held. This pattern is prone to deadlocks. Please ensure that read locks are released before taking a write lock. If an upgrade is necessary, use an upgrade lock in place of the read lock.");
                // Writers take turns with each other and with the upgradeable reader, and wait for the readers to leave.
                _waitingWriters++;
                try
                {
                    while (_writer != 0 || _readersTotal > 0 || _upgrader != 0 && _upgrader != me)
                        if (!_gate.WaitUntil(deadline)) return false;
                }
                finally
                {
                    if (--_waitingWriters == 0) _gate.WakeAll();
                }
                _writer = me;
                _writes = 1;
                return true;
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void ExitWriteLock()
        {
            _gate.Enter();
            try
            {
                if (_writer != Me) throw new SynchronizationLockException("The write lock is being released without being held.");
                if (--_writes == 0)
                {
                    _writer = 0;
                    _gate.WakeAll();
                }
            }
            finally
            {
                _gate.Exit();
            }
        }

        public void Dispose() { }
    }

    public struct SpinWait
    {
        const int YieldAfter = 10;
        int _count;

        public int Count => _count;

        /// <summary>Whether the next spin yields the processor: after ten spins, or always on one processor.</summary>
        public bool NextSpinWillYield => _count >= YieldAfter || Environment.ProcessorCount == 1;

        public void SpinOnce()
        {
            if (NextSpinWillYield)
            {
                if (_count % 20 == 19) Thread.Sleep(1);
                else if (!Thread.Yield()) Thread.Sleep(0);
            }
            else Thread.SpinWait(4 << _count);
            if (_count < int.MaxValue) _count++;
        }

        public void Reset() => _count = 0;

        public static void SpinUntil(Func<bool> condition) => SpinUntil(condition, -1);

        public static bool SpinUntil(Func<bool> condition, TimeSpan timeout) => SpinUntil(condition, NativeCore.SystemLock.Milliseconds(timeout));

        public static bool SpinUntil(Func<bool> condition, int millisecondsTimeout)
        {
            if (condition == null) throw new ArgumentNullException(nameof(condition));
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            var spinner = new SpinWait();
            while (!condition())
            {
                if (deadline != long.MaxValue && Environment.TickCount64 >= deadline) return false;
                spinner.SpinOnce();
            }
            return true;
        }
    }

    public class LockRecursionException : Exception
    {
        public LockRecursionException() : base("Exception of type 'System.Threading.LockRecursionException' was thrown.") { }
        public LockRecursionException(string? message) : base(message) { }
        public LockRecursionException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// .NET 9's Lock, which C# 13's lock statement takes as itself (TO-DO "Async and Await"): recursive, held by one thread at
    /// a time, as an object's monitor is (NativeCore.ObjectMonitor), without Wait and Pulse.
    /// </summary>
    public sealed class Lock
    {
        readonly NativeCore.ObjectMonitor _monitor = new NativeCore.ObjectMonitor();

        ~Lock()
        {
            Object.Free(_monitor);
        }

        public bool IsHeldByCurrentThread => _monitor.HeldByCurrentThread;

        public void Enter() => _monitor.Enter(long.MaxValue);

        public bool TryEnter() => _monitor.Enter(Environment.TickCount64);

        public bool TryEnter(int millisecondsTimeout) => _monitor.Enter(NativeCore.SystemLock.Deadline(millisecondsTimeout));

        public bool TryEnter(TimeSpan timeout) => TryEnter(NativeCore.SystemLock.Milliseconds(timeout));

        public void Exit() => _monitor.Exit();

        public Scope EnterScope()
        {
            Enter();
            return new Scope(this);
        }

        /// <summary>A held lock, which Dispose lets go.</summary>
        public ref struct Scope
        {
            readonly Lock _lock;

            internal Scope(Lock held) { _lock = held; }

            public void Dispose() => _lock.Exit();
        }
    }

    public class SynchronizationLockException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131518);
        public SynchronizationLockException() : base("Object synchronization method was called from an unsynchronized block of code.") { }
        public SynchronizationLockException(string? message) : base(message) { }
        public SynchronizationLockException(string? message, Exception? innerException) : base(message, innerException) { }
    }
}
