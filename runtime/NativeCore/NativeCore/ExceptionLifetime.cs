// The runtime's ownership of exceptions (NC-006; Documents/architecture/exception-lifetime-v1-draft.md, decided on
// 2026-10-31): throwing gives an exception to the runtime, a catch clause holds what it caught, and when no clause
// holds it, it is not in flight again (a rethrow) and the program has not acquired it, the runtime frees it. The C#
// frontend calls these around each throw and each catch clause; Object.AcquireException calls Acquire, and an
// exception's inner exception is acquired by it (System.Exception). The state is in System.Exception's fields, and
// each thread's exceptions in flight are in a list of the thread's, with where each was raised: a handler entered at
// or above that place ends its flight, which frees an exception that a finally replaced or a filter raised
// (TO-DO "Native C#: Exceptions a Finally Replaces"). Its owners are one atomic count (Exception's _nativeOwners), the
// program's acquisition a bit of it, so that whoever brings it to nothing frees it, once, on any thread (TO-DO "Native
// C#: The Other Exception Owners That Let Go on Two Threads").
#nullable enable

namespace NativeCore
{
    using System;
    static class ExceptionLifetime
    {
        /// <summary>
        /// The bit of an exception's owners (_nativeOwners) set while the program has acquired it (Acquire), and so frees it
        /// itself; the bits below count its other owners: each thread it is in flight on, each catch clause that holds it, and
        /// each task and outer exception that keeps it. Only the change that ends the count frees it. Claims of their own (a
        /// flag in flight, a count of clauses), each owner clearing its own and then looking at the others', let two owners on
        /// two threads each see the other gone and both free it: a clause left (Released), or a flight ended (Caught), as the
        /// task that kept it was freed (Unkept); and a flight ended on one thread cleared the flag under its flight on another,
        /// so that the task's free freed it in flight (TO-DO "Native C#: The Other Exception Owners That Let Go on Two Threads").
        /// </summary>
        const int Acquired = 1 << 30;

        /// <summary>An exception in flight on this thread, and where it was raised: the room left on the stack there.</summary>
        struct Flight
        {
            public Exception Raised;
            public long At;
        }

        // The thread's exceptions in flight (TO-DO "Native C#: Exceptions a Finally Replaces"), in an array of the
        // thread's own rather than through the exceptions, since a task's exception may be thrown on several threads.
        [ThreadStatic] static Flight[]? t_flights;
        [ThreadStatic] static int t_flying;

        /// <summary>
        /// throw and rethrow, and the platform's failures (the frontend's constructors of Module.Failures): the exception
        /// is in flight, raised where the stack has `at` bytes of room (StackAvailable where it is raised), and the
        /// runtime's again even if the program had acquired it: its flight on this thread, where it was not in flight here
        /// yet, is counted among its owners before the acquisition is let go of, so that the count does not end between.
        /// Where it is first thrown, its frames are kept for its StackTrace (TO-DO "Native C#: Exception's Remaining
        /// Members"): those above this function, which is too large and called from too many places to be inlined into
        /// its callers, so that the first is the thrower's.
        /// </summary>
        public static unsafe Exception? Thrown(Exception? e, long at)
        {
            if (e != null)
            {
                if (e._nativeFrames == 0)
                {
                    nint* frames = stackalloc nint[StackTraces.Most];
#if UNIX
                    int raw = LibSystem.Backtrace(frames, StackTraces.Most);
                    int count = raw > 1 ? raw - 1 : 0;
                    for (int k = 0; k < count; k++) frames[k] = frames[k + 1];
#else
                    int count = Kernel32.RtlCaptureStackBackTrace(1, StackTraces.Most, frames, null);
                    // A fault's, from the routine that faulted on (StackTraces.FromFault).
                    if (e.PlatformRaised) count = StackTraces.FromFault(frames, count);
#endif
                    e._nativeFrames = StackTraces.Keep(frames, count);
                }
                int i = IndexOf(e);
                if (i < 0)
                {
                    if (t_flights == null) t_flights = new Flight[4];
                    else if (t_flying == t_flights.Length)
                    {
                        var more = new Flight[t_flights.Length * 2];
                        Array.Copy(t_flights, more, t_flying);
                        t_flights = more;
                    }
                    i = t_flying++;
                    t_flights[i].Raised = e;
                    System.Threading.Interlocked.Increment(ref e._nativeOwners);
                }
                t_flights![i].At = at;
                System.Threading.Interlocked.And(ref e._nativeOwners, ~Acquired);
            }
            return e;
        }

        /// <summary>
        /// The platform's NullReferenceException, at a null reference used or a fault converted (the C# frontend's `$raised` constructor of
        /// Failure.NullReference, before Thrown; Documents/architecture/access-violation-v1-draft.md, section 6.3): marked so, which
        /// Startup.Unhandled reads, as .NET 10 ends a process with 0xC0000005 where such an exception is not caught.
        /// </summary>
        public static void PlatformRaised(Exception e) => e._hresult = Exception.PlatformRaisedMark;

        // The exceptions that the filters of catch clauses accepted on this thread, with where each filter ran (TO-DO
        // "Native C#: Exceptions a Finally Replaces"). A filter runs in the first pass, and it binds the clause's
        // variable then; a finally that runs in the second pass may raise another exception, whose own first pass can
        // reach the same clause and bind it again. So a handler takes its exception from here instead: the one accepted
        // last by a filter that ran below its frame. Those accepted before it there were dispatches that a later
        // exception cut short.
        [ThreadStatic] static Flight[]? t_accepted;
        [ThreadStatic] static int t_accepting;

        /// <summary>
        /// The filter of a catch clause that the frontend makes, with the clause's condition (`when`, or true): where it
        /// holds, the clause takes `e`, and the runtime notes that its filter, with `at` bytes of room on the stack, did.
        /// The exception's flight is then counted from there, below where it was raised last: the platform throws a
        /// failed construction on from its own clause ($new) without telling the runtime (Thrown) where.
        /// </summary>
        public static bool Accepted(Exception e, bool condition, long at)
        {
            if (condition)
            {
                if (t_accepted == null) t_accepted = new Flight[4];
                else if (t_accepting == t_accepted.Length)
                {
                    var more = new Flight[t_accepted.Length * 2];
                    Array.Copy(t_accepted, more, t_accepting);
                    t_accepted = more;
                }
                t_accepted[t_accepting].Raised = e;
                t_accepted[t_accepting].At = at;
                t_accepting++;
                int i = IndexOf(e);
                if (i >= 0) t_flights![i].At = at;
            }
            return condition;
        }

        /// <summary>
        /// A catch clause takes its exception, its handler's frame having `at` bytes of room on the stack: the one its
        /// filter accepted in this dispatch (Accepted; `e`, what its filter bound, where none is noted), which it gives.
        /// That exception is no longer in flight on this thread, and held by the clause instead: the flight's place in its
        /// count is the clause's, so the count never passes through nothing between (a task's exception may be caught, or
        /// still in flight, on other threads), or one more where it was not in flight here. And every other exception in
        /// flight on the thread that was raised at or below that frame has ended its flight: the unwinding that would have
        /// carried it on is gone, since a finally replaced it with another exception, or a filter's own exception was
        /// swallowed, or the platform rethrew it from a frame above (a failed construction). Each is counted one owner
        /// fewer, and freed where that ends its count, one at a time, since a destructor may throw and catch too.
        /// </summary>
        public static Exception Caught(Exception e, long at)
        {
            Exception? delivered = null;
            while (t_accepting > 0 && t_accepted![t_accepting - 1].At <= at)
            {
                delivered ??= t_accepted[t_accepting - 1].Raised;
                t_accepted[--t_accepting] = default;
            }
            if (t_accepting == 0) t_accepted = null;
            if (delivered != null) e = delivered;
            int i = IndexOf(e);
            if (i >= 0) Remove(i);
            else System.Threading.Interlocked.Increment(ref e._nativeOwners);
            NotifyCaught(e);
            while (Ended(at) is { } ended)
            {
                NotifyCaught(ended);
                if (System.Threading.Interlocked.Decrement(ref ended._nativeOwners) == 0) Object.Free(ended);
            }
            return e;
        }

        static Action<object>? s_notifyCaught;
        static Func<object, bool>?[]? s_freeOther;
        static int s_freeOtherCount;

        /// <summary>
        /// Notifies another language's exception list (Pascal's System._ClearRaised, wired by NlibJoin when joined, or
        /// registered across a DLL boundary via RegisterNotifyCaught) that an exception left flight; a no-op in a C#-only build.
        /// </summary>
        public static void NotifyCaught(object taken) => s_notifyCaught?.Invoke(taken);

        /// <summary>Registers another image's callback to be notified when an exception leaves flight.</summary>
        public static void RegisterNotifyCaught(Action<object> handler) => s_notifyCaught += handler;

        /// <summary>Unregisters a callback previously registered by RegisterNotifyCaught.</summary>
        public static void UnregisterNotifyCaught(Action<object> handler) => s_notifyCaught -= handler;

        /// <summary>Registers another image's destructor-protocol callback for freeing non-Exception objects on bare catch exit.</summary>
        public static void RegisterFreeOther(Func<object, bool> handler)
        {
            if (s_freeOther == null) s_freeOther = new Func<object, bool>?[4];
            else if (s_freeOtherCount == s_freeOther.Length)
            {
                var more = new Func<object, bool>?[s_freeOther.Length * 2];
                Array.Copy(s_freeOther, more, s_freeOtherCount);
                s_freeOther = more;
            }
            s_freeOther[s_freeOtherCount++] = handler;
        }

        /// <summary>Unregisters a callback previously registered by RegisterFreeOther.</summary>
        public static void UnregisterFreeOther(Func<object, bool> handler)
        {
            if (s_freeOther == null) return;
            for (int i = s_freeOtherCount - 1; i >= 0; i--)
            {
                if (s_freeOther[i] == handler)
                {
                    s_freeOtherCount--;
                    for (int j = i; j < s_freeOtherCount; j++) s_freeOther[j] = s_freeOther[j + 1];
                    s_freeOther[s_freeOtherCount] = null;
                    if (s_freeOtherCount == 0) s_freeOther = null;
                    return;
                }
            }
        }

        /// <summary>Bare catch filter for any object: delegates to Accepted for Exception, otherwise passes condition through.</summary>
        public static bool AcceptedObject(object obj, bool condition, long at)
        {
            if (obj is Exception e) return Accepted(e, condition, at);
            return condition;
        }

        /// <summary>
        /// Bare catch handler entry for any object: delegates to Caught for Exception; for a non-Exception object of
        /// another language, clears its flight in that language's list and ends any replaced Exception flights at or below `at`.
        /// </summary>
        public static object CaughtObject(object obj, long at)
        {
            if (obj is Exception e) return Caught(e, at);
            while (t_accepting > 0 && t_accepted![t_accepting - 1].At <= at)
                t_accepted[--t_accepting] = default;
            if (t_accepting == 0) t_accepted = null;
            NotifyCaught(obj);
            while (Ended(at) is { } ended)
            {
                NotifyCaught(ended);
                if (System.Threading.Interlocked.Decrement(ref ended._nativeOwners) == 0) Object.Free(ended);
            }
            return obj;
        }

        /// <summary>Bare catch rethrow (`throw;`) for any object: delegates to Thrown for Exception, otherwise returns `obj`.</summary>
        public static object ThrownObject(object obj, long at)
        {
            if (obj is Exception e) return Thrown(e, at)!;
            return obj;
        }

        /// <summary>Bare catch handler exit for any object: delegates to Released for Exception, else frees via other language's protocol or Object.Free if not rethrown.</summary>
        public static void ReleasedObject(object obj, bool rethrown)
        {
            if (obj is Exception e) Released(e);
            else if (!rethrown)
            {
                if (s_freeOther != null)
                    for (int i = 0; i < s_freeOtherCount; i++)
                        if (s_freeOther[i]!(obj)) return;
                Object.Free(obj);
            }
        }

        /// <summary>The first exception in flight raised at or below a frame with `at` bytes of room, taken off the thread's list; null where there is none.</summary>
        static Exception? Ended(long at)
        {
            for (int i = 0; i < t_flying; i++)
                if (t_flights![i].At <= at)
                {
                    var ended = t_flights[i].Raised;
                    Remove(i);
                    return ended;
                }
            return null;
        }

        static int IndexOf(Exception e)
        {
            for (int i = 0; i < t_flying; i++)
                if (t_flights![i].Raised == e) return i;
            return -1;
        }

        /// <summary>Takes the i-th flight off the thread's list, and lets go of the list when it empties: a thread with no exception in flight owns nothing.</summary>
        static void Remove(int i)
        {
            var flights = t_flights!;
            t_flying--;
            for (int j = i; j < t_flying; j++) flights[j] = flights[j + 1];
            flights[t_flying] = default;
            if (t_flying == 0) t_flights = null;
        }

        /// <summary>
        /// Another language's catch of any object took an object (System.Object's Caught role in HNIR; Documents/architecture/
        /// pascal-csharp-across-draft.md, 8.8): an exception in flight ends its flight here, and the handler that took it holds
        /// it now and frees it by its own language's rule (Pascal's: as its handling ends, unless kept), so that no clause of
        /// C#'s ends its flight later and frees it as one a finally replaced: its flight here is counted one owner fewer,
        /// and never freed here. A Pascal object is left as it is.
        /// </summary>
        public static void CaughtElsewhere(object taken)
        {
            if (taken is Exception e)
            {
                int i = IndexOf(e);
                if (i >= 0)
                {
                    Remove(i);
                    System.Threading.Interlocked.Decrement(ref e._nativeOwners);
                }
            }
        }

        /// <summary>
        /// A catch clause is left, however it is left: one owner fewer, and the runtime frees the exception where that ends
        /// its count: no clause holds it, it is in flight on no thread, no task or outer exception keeps it, and the program
        /// has not acquired it.
        /// </summary>
        public static void Released(Exception e)
        {
            if (System.Threading.Interlocked.Decrement(ref e._nativeOwners) == 0) Object.Free(e);
        }

        /// <summary>
        /// An outer exception freed lets go of its inner one, which it kept (Exception's and AggregateException's constructors):
        /// freed now, or by the runtime when the clause that holds it is left, or when the clause that catches it again is (it
        /// is in flight). The outer's keep is counted with the tasks' (Unkept), so that one decrement decides which of them frees
        /// it: an outer exception that only cleared its flag and then looked, freed on one thread while the task that kept the
        /// inner one was freed on another, could see the task's keep gone as the task's thread saw the flag cleared, and both
        /// freed it (TO-DO "Native C#: timed-out-wait-continuations Crashed Once With a Heap Corruption at -O2": WaitAsync's
        /// TimeoutException, which the timers' thread let go of with the promise as the waiter freed its AggregateException).
        /// The acquisition its constructor made is let go of first, while its keep still counts, so that the count does not
        /// end between.
        /// </summary>
        public static void Disowned(Exception e)
        {
            System.Threading.Interlocked.And(ref e._nativeOwners, ~Acquired);
            Unkept(e);
        }

        /// <summary>
        /// A task keeps the exception it faulted with (TO-DO "Async and Await"), for every Wait, Result and await that
        /// throws it: handling it, however often, does not free it while a task keeps it. An outer exception keeps its inner
        /// ones so too (Disowned).
        /// </summary>
        public static T Keep<T>(T e) where T : Exception
        {
            System.Threading.Interlocked.Increment(ref e._nativeOwners);
            return e;
        }

        /// <summary>A task or an outer exception that kept it is freed: the exception is freed where that ends its count, or else handed on (release false).</summary>
        public static void Unkept(Exception e, bool release = true)
        {
            if (System.Threading.Interlocked.Decrement(ref e._nativeOwners) == 0 && release) Object.Free(e);
        }

        /// <summary>
        /// Object.AcquireException: the program keeps the exception past its handling, and frees it itself. The bit keeps the
        /// count from ending until Thrown or Disowned lets go of it.
        /// </summary>
        public static T Acquire<T>(T e) where T : Exception
        {
            if (e != null) System.Threading.Interlocked.Or(ref e._nativeOwners, Acquired);
            return e;
        }

        /// <summary>Non-generic Acquire hook for another language's AcquireExceptionObject.</summary>
        public static void AcquireObject(Exception e)
        {
            if (e != null) System.Threading.Interlocked.Or(ref e._nativeOwners, Acquired);
        }

        /// <summary>Clears the program's acquisition bit for another language's ReleaseExceptionObject.</summary>
        public static void UnacquireObject(Exception e)
        {
            if (e != null) System.Threading.Interlocked.And(ref e._nativeOwners, ~Acquired);
        }
    }
}
