// The thread pool and the timers behind tasks (TO-DO "Async and Await", step 3; Documents/architecture/threads-and-async-
// v1-draft.md, section 4): work waits in the core's queue, and each piece is a callback of Windows' thread pool, whose
// threads are background threads; the timers are one background thread of the core's, which runs each action when its
// time comes. Both are made when first needed: a static initializer of the core runs at every program's start.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using System.Threading;
    static unsafe class Pool
    {
        /// <summary>A piece of work, and the region current where it was queued, which it holds and runs in (NativeRegions.Hold).</summary>
        struct Work
        {
            public Action Run;
            public long Region;
        }

#if UNIX
        static SystemLock? s_gate;
        static Queue<Work>? s_work;
        static int s_workers;
        static int s_idle;

        static SystemLock Gate()
        {
            var g = Volatile.Read(ref s_gate);
            if (g != null) return g;
            long outside = NativeCore.Lasting.Begin();
            var made = new SystemLock();
            NativeCore.Lasting.End(outside);
            var existing = Interlocked.CompareExchange(ref s_gate, made, null);
            if (existing == null) return made;
            Object.Free(made);
            return existing;
        }

        public static void Queue(Action work)
        {
            long region = NativeRegions.Current();
            NativeRegions.Hold(region);
            var gate = Gate();
            bool spawn = false;
            gate.Enter();
            if (s_work == null) { long outside = NativeCore.Lasting.Begin(); s_work = new Queue<Work>(); NativeCore.Lasting.End(outside); }
            s_work.Enqueue(new Work { Run = work, Region = region });
            if (s_idle == 0 && s_workers < Math.Max(4, Environment.ProcessorCount * 2))
            {
                s_workers++;
                spawn = true;
            }
            gate.WakeOne();
            gate.Exit();
            if (spawn)
            {
                nint tid = 0;
                delegate* unmanaged<void*, void*> entry = &WorkerEntry;
                if (LibSystem.PthreadCreate(&tid, null, (void*)entry, null) == 0)
                    LibSystem.PthreadDetach(tid);
                else
                {
                    gate.Enter();
                    s_workers--;
                    gate.Exit();
                }
            }
        }

        [UnmanagedCallersOnly]
        static void* WorkerEntry(void* arg)
        {
            var gate = Gate();
            while (true)
            {
                long region = Perform(gate);
                NativeRegions.Use(0);
                NativeRegions.Release(region);
            }
        }

        // Run each queued work item in a helper that returns so LNIR releases Work.Run (and any captured
        // state machine / strings) before the worker releases its region and goes back to sleep on gate.Wait.
        static long Perform(SystemLock gate)
        {
            Work work;
            gate.Enter();
            while (s_work == null || s_work.Count == 0)
            {
                s_idle++;
                gate.Wait(uint.MaxValue);
                s_idle--;
            }
            work = s_work.Dequeue();
            gate.Exit();
            NativeRegions.Use(work.Region);
            try
            {
                work.Run();
            }
            catch (Exception e)
            {
                LibSystem.ExitProcess(Startup.Unhandled(e));
            }
            return work.Region;
        }
#else
        static nint s_lock;
        static Queue<Work>? s_work;

        /// <summary>
        /// Runs the work on a thread of the pool, later, in the region current now, whose free waits for it (TO-DO "Runtime:
        /// Regions Across Threads"); an exception escaping it is unhandled, as .NET's.
        /// </summary>
        public static void Queue(Action work)
        {
            long region = NativeRegions.Current();
            NativeRegions.Hold(region);
            fixed (nint* l = &s_lock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
                if (s_work == null) { long outside = NativeCore.Lasting.Begin(); s_work = new Queue<Work>(); NativeCore.Lasting.End(outside); }
                s_work.Enqueue(new Work { Run = work, Region = region });
                Kernel32.ReleaseSRWLockExclusive(l);
            }
            delegate* unmanaged<void*, void*, void> callback = &Callback;
            if (Kernel32.TrySubmitThreadpoolCallback(callback, null, 0) == 0) throw new OutOfMemoryException("The thread pool took no more work.");
        }

        /// <summary>One callback of the system's pool: the next piece of work, run in its region, which it then lets go.</summary>
        [UnmanagedCallersOnly]
        static void Callback(void* instance, void* context)
        {
            long region = Perform();
            NativeRegions.Use(0);
            NativeRegions.Release(region);
        }

        /// <summary>
        /// The next piece of work, run in its region, which is given. The work is released when this returns, before its region
        /// is let go and after it has completed what waits for it (a task, a Parallel.For), so its objects outlive that
        /// completion for a moment, which a count of the live objects can see (TO-DO "Native C#: The Objects Alive After
        /// tasks-and-locks").
        /// </summary>
        static long Perform()
        {
            Work work;
            fixed (nint* l = &s_lock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
                work = s_work!.Dequeue();
                Kernel32.ReleaseSRWLockExclusive(l);
            }
            NativeRegions.Use(work.Region);
            try
            {
                work.Run();
            }
            catch (Exception e)
            {
                Kernel32.ExitProcess(unchecked((uint)Startup.Unhandled(e)));
            }
            return work.Region;
        }
#endif
    }

    /// <summary>The timers: actions by the time they are due, which a background thread of the core runs in that order.</summary>
    static class Timers
    {
        sealed class Due
        {
            public readonly long At;
            public readonly long Order;
            public readonly Action Run;

            public Due(long at, long order, Action run)
            {
                At = at;
                Order = order;
                Run = run;
            }
        }

        static SystemLock? s_lock;
        static List<Due>? s_due;
        static long s_order;

        /// <summary>
        /// The timers' lock, made with their list and thread by the first to ask. The lock is entered before it is published and
        /// left once the list is made, so that a thread that finds it waits in Enter until then: every use of the list is under
        /// the lock (TO-DO "Native C#: A Timed-Out Wait's Continuation Removed": 16 threads starting their first timed waits at
        /// once found the lock made and the list not yet, a NullReferenceException in After).
        /// </summary>
        static SystemLock Lock()
        {
            var made = Volatile.Read(ref s_lock);
            if (made != null) return made;
            long outside = NativeCore.Lasting.Begin();
            var gate = new SystemLock();
            gate.Enter();
            made = Interlocked.CompareExchange(ref s_lock, gate, null);
            if (made == null)
            {
                s_due = new List<Due>();
                new Thread(Run) { IsBackground = true, Name = ".NET Timer" }.Start();
                NativeCore.Lasting.End(outside);
                gate.Exit();
                return gate;
            }
            NativeCore.Lasting.End(outside);
            gate.Exit();
            Object.Free(gate);
            return made;
        }

        /// <summary>
        /// Runs the action on the timers' thread after so many milliseconds; its number, by which Cancel takes it back. The number
        /// is kept from under the lock: once the lock is let go, the timers' thread may run the action and free its Due, and the
        /// number read from the Due then came from freed memory (TO-DO "Native C#: timed-out-wait-continuations Crashed Once With
        /// a Heap Corruption at -O2": its WaitAsync of 1 ms, built with --trace, reported the read in 6 of 100 runs; where the
        /// memory held another timer's Due by then, the wait's Cancel would have taken that timer back).
        /// </summary>
        public static long After(int milliseconds, Action action)
        {
            var gate = Lock();
            gate.Enter();
            long order = ++s_order;
            long outside = NativeCore.Lasting.Begin();
            var due = new Due(Environment.TickCount64 + milliseconds, order, action);
            NativeCore.Lasting.End(outside);
            var due_ = s_due!;
            int at = due_.Count;
            while (at > 0 && (due_[at - 1].At > due.At)) at--;
            due_.Insert(at, due);
            gate.WakeAll();
            gate.Exit();
            return order;
        }

        /// <summary>
        /// The action of the number taken back where it has not run, and let go of, as .NET's timer is disposed (TO-DO "Native C#:
        /// Task.WaitAsync's Crash and Leak": a wait or a delay that ended otherwise kept its action, and what it held, until its
        /// time came); whether it was. One that is running or has run is not touched.
        /// </summary>
        public static bool Cancel(long number)
        {
            var gate = Lock();
            gate.Enter();
            var due = s_due!;
            Due? taken = null;
            for (int i = 0; i < due.Count; i++)
                if (due[i].Order == number)
                {
                    taken = due[i];
                    due.RemoveAt(i);
                    break;
                }
            gate.Exit();
            if (taken == null) return false;
            Object.Free(taken);
            return true;
        }

        static void Run()
        {
            var gate = Lock();
            gate.Enter();
            while (true)
            {
                var due = s_due!;
                if (due.Count == 0)
                {
                    gate.Wait(uint.MaxValue);
                    continue;
                }
                var next = due[0];
                var left = next.At - Environment.TickCount64;
                if (left > 0)
                {
                    gate.Wait(left >= uint.MaxValue ? uint.MaxValue - 1 : (uint)left);
                    continue;
                }
                due.RemoveAt(0);
                gate.Exit();
                var run = next.Run;
                Object.Free(next);
                run();
                run = null!;
                gate.Enter();
            }
        }
    }
}

namespace System.Threading
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using System.Threading;
    public delegate void WaitCallback(object? state);

    /// <summary>.NET's ThreadPool on Windows' (NativeCore.Pool): work queued runs on a background thread of it.</summary>
    public static class ThreadPool
    {
        public static bool QueueUserWorkItem(WaitCallback callBack) => QueueUserWorkItem(callBack, null);

        public static bool QueueUserWorkItem(WaitCallback callBack, object? state)
        {
            if (callBack == null) throw new ArgumentNullException(nameof(callBack));
            NativeCore.Pool.Queue(() => callBack(state));
            return true;
        }

        public static bool QueueUserWorkItem<TState>(Action<TState> callBack, TState state, bool preferLocal)
        {
            if (callBack == null) throw new ArgumentNullException(nameof(callBack));
            NativeCore.Pool.Queue(() => callBack(state));
            return true;
        }

        public static bool UnsafeQueueUserWorkItem(WaitCallback callBack, object? state) => QueueUserWorkItem(callBack, state);

        public static bool UnsafeQueueUserWorkItem<TState>(Action<TState> callBack, TState state, bool preferLocal) => QueueUserWorkItem(callBack, state, preferLocal);

        /// <summary>The system's pool chooses its threads: these settings are taken and change nothing.</summary>
        public static bool SetMinThreads(int workerThreads, int completionPortThreads) => workerThreads >= 0 && completionPortThreads >= 0;

        public static bool SetMaxThreads(int workerThreads, int completionPortThreads) => workerThreads > 0 && completionPortThreads > 0;

        public static void GetMinThreads(out int workerThreads, out int completionPortThreads)
        {
            workerThreads = Environment.ProcessorCount;
            completionPortThreads = Environment.ProcessorCount;
        }

        public static void GetMaxThreads(out int workerThreads, out int completionPortThreads)
        {
            workerThreads = 32767;
            completionPortThreads = 1000;
        }
    }
}
