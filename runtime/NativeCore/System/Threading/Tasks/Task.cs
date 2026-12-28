// System.Threading.Tasks in the native core (TO-DO "M6: Binder: Tasks and Locks"), .NET's since TO-DO "Async and Await",
// step 3 (Documents/architecture/threads-and-async-v1-draft.md, section 4): a task's work runs on the thread pool
// (NativeCore.Pool); its status, result and exception are .NET's, its exception kept for every Wait, Result and await
// that observes it (Wait and Result throw it in an AggregateException, await as itself); continuations wait in a list
// that completing the task takes at once (a wait that gives up takes its own back, as .NET's RemoveContinuation does, and WhenAny
// its own from the other tasks once one completes),
// and run in the order they were added: an await's and ContinueWith's on the
// pool, never on the thread completing the task, the platform's own on it. Wait blocks on a system event made only when the task has not completed. A task is
// counted, as a string is (TO-DO "Async and Await", the user's answer (b) to question 1): the last of its references let
// go frees it, on whichever thread lets go, and the program never frees one; the thread completing it touches it no more
// once it took its continuations. Task.CompletedTask is one task, which its static field keeps.
#nullable enable

namespace System.Threading.Tasks
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    /// <summary>
    /// What runs when a task completes: a list, the last added first, which completing reverses. A continuation of the
    /// program's (an await's, ContinueWith's) runs on the pool, never on the thread completing the task, which may still be
    /// in the middle of something the continuation frees (a CancellationTokenSource running its callbacks); the platform's
    /// own run there.
    /// </summary>
    sealed class TaskContinuation
    {
        public readonly Action Run;
        public readonly bool OnPool;
        public TaskContinuation? Next;

        public TaskContinuation(Action run, bool onPool)
        {
            Run = run;
            OnPool = onPool;
        }
    }

    /// <summary>
    /// A thread blocked on a task: a system event, which completing sets, and its holds, the waiter's and the continuation's,
    /// and a cancellation's where the wait takes a token. A wait that gives up takes its continuation back (RemoveContinuation)
    /// and lets go of that hold itself, unless completing took the continuation first, which then signals it.
    /// </summary>
    sealed unsafe class TaskWaiter
    {
#if UNIX
        readonly NativeCore.SystemLock _gate = new NativeCore.SystemLock();
        bool _signaled;
        int _holds;

        public TaskWaiter() : this(2) { }

        public TaskWaiter(int holds) { _holds = holds; }

        public void Signal()
        {
            _gate.Enter();
            _signaled = true;
            _gate.WakeAll();
            _gate.Exit();
            Release();
        }

        public bool Wait(int millisecondsTimeout)
        {
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            bool signaled;
            _gate.Enter();
            try
            {
                while (!_signaled)
                    if (!_gate.WaitUntil(deadline)) break;
                signaled = _signaled;
            }
            finally
            {
                _gate.Exit();
            }
            Release();
            return signaled;
        }

        public void Release()
        {
            if (Interlocked.Decrement(ref _holds) != 0) return;
            Object.Free(_gate);
            Object.Free(this);
        }
#else
        readonly nint _event = NativeCore.Kernel32.CreateEventW(0, 1, 0, null);
        int _holds;

        public TaskWaiter() : this(2) { }

        public TaskWaiter(int holds) { _holds = holds; }

        public void Signal()
        {
            NativeCore.Kernel32.SetEvent(_event);
            Release();
        }

        /// <summary>Whether the event was set before the time passed; the waiter's hold is let go either way.</summary>
        public bool Wait(int millisecondsTimeout)
        {
            var signaled = NativeCore.Kernel32.WaitForSingleObject(_event, unchecked((uint)millisecondsTimeout)) == NativeCore.Kernel32.WaitObject0;
            Release();
            return signaled;
        }

        /// <summary>A hold let go of: the last frees the event and the waiter.</summary>
        public void Release()
        {
            if (Interlocked.Decrement(ref _holds) != 0) return;
            NativeCore.Kernel32.CloseHandle(_event);
            Object.Free(this);
        }
#endif
    }

    public class Task : IAsyncResult, IDisposable
    {
        internal const int Created = 0, WaitingForActivation = 1, WaitingToRun = 2, Running = 3, RanToCompletion = 5, Canceled = 6, Faulted = 7;
        // Not a TaskStatus: a completion setting the wait handle before its status is there (EndCompletion), which CurrentStatus waits out.
        const int Completing = -1;

        // Made when first needed (a static initializer of the core runs at every program's start).
        static TaskContinuation? s_completed;
        static Task? s_completedTask;
        static TaskFactory? s_factory;
        static int s_lastId;
        [ThreadStatic] static Task? t_current;

        /// <summary>What a completed task's list of continuations is: no continuation is added to it.</summary>
        static TaskContinuation CompletedList
        {
            get
            {
                var completed = Volatile.Read(ref s_completed);
                if (completed != null) return completed;
                long outside = NativeCore.Lasting.Begin();
                var made = new TaskContinuation(() => { }, false);
                NativeCore.Lasting.End(outside);
                completed = Interlocked.CompareExchange(ref s_completed, made, null);
                if (completed == null) return made;
                Object.Free(made);
                return completed;
            }
        }

        // What Start and RunSynchronously refuse besides a task started already: a promise's (an async method's, a
        // TaskCompletionSource's, Delay's, WhenAll's) and a continuation's, as .NET's InternalTaskOptions tell them.
        const int DelegateTask = 0, PromiseTask = 1, ContinuationTask = 2;

        int _status;
        int _completing;
        int _id;
        int _kind;
        readonly TaskCreationOptions _options;
        readonly object? _state;
        CancellationToken _token;
        // The registration by which a token given at construction cancels the task before it starts (Cancelable), and the
        // OperationCanceledException that canceled it, which await throws again, as .NET's task keeps it.
        CancellationTokenRegistration _unstarted;
        OperationCanceledException? _canceledWith;
        Action? _action;
        Action<object?>? _actionWithState;
        TaskContinuation? _continuations;
        // 1 while a continuation is taken back (RemoveContinuation), which completing waits for before it touches the nodes.
        int _pruning;
        // The exception it faulted with, kept until the task is freed (NativeCore.ExceptionLifetime.Keep), and the others of a WhenAll.
        Exception? _exception;
        Exception[]? _exceptions;
        AggregateException? _aggregate;
        // Its IAsyncResult's system event (a ManualResetEvent), made when first asked for and kept until the task is freed, or the
        // completed list where completing found none (EndCompletion), so that one made after is made set; and whether Dispose was called.
        object? _waitHandle;
        bool _disposed;

        /// <summary>
        /// A task without a delegate: a promise where it waits for activation, else one made completed (CompletedTask), whose
        /// list of continuations is the completed one, so that a continuation added to it runs at once, and so is its wait handle's
        /// field, so that its handle is made set.
        /// </summary>
        internal Task(int status, TaskCreationOptions options, object? state)
        {
            _status = status;
            _options = options;
            _state = state;
            _kind = status == WaitingForActivation ? PromiseTask : DelegateTask;
            if (status >= RanToCompletion)
            {
                _completing = 1;
                _continuations = CompletedList;
                _waitHandle = CompletedList;
            }
        }

        public Task(Action action) : this(action, CancellationToken.None, TaskCreationOptions.None) { }

        public Task(Action action, CancellationToken cancellationToken) : this(action, cancellationToken, TaskCreationOptions.None) { }

        public Task(Action action, TaskCreationOptions creationOptions) : this(action, CancellationToken.None, creationOptions) { }

        public Task(Action action, CancellationToken cancellationToken, TaskCreationOptions creationOptions) : this(Created, creationOptions, null)
        {
            _action = action ?? throw new ArgumentNullException(nameof(action));
            CheckCreationOptions(creationOptions);
            Cancelable(cancellationToken);
        }

        public Task(Action<object?> action, object? state) : this(action, state, CancellationToken.None, TaskCreationOptions.None) { }

        public Task(Action<object?> action, object? state, CancellationToken cancellationToken) : this(action, state, cancellationToken, TaskCreationOptions.None) { }

        public Task(Action<object?> action, object? state, TaskCreationOptions creationOptions) : this(action, state, CancellationToken.None, creationOptions) { }

        public Task(Action<object?> action, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions) : this(Created, creationOptions, state)
        {
            _actionWithState = action ?? throw new ArgumentNullException(nameof(action));
            CheckCreationOptions(creationOptions);
            Cancelable(cancellationToken);
        }

        internal Task(CancellationToken cancellationToken, TaskCreationOptions options, object? state) : this(Created, options, state)
        {
            CheckCreationOptions(options);
            Cancelable(cancellationToken);
        }

        /// <summary>
        /// The token of a task that Run or StartNew queues, as .NET's QueuedByRuntime: a canceled one does not cancel it before
        /// it is queued, Execute finds it.
        /// </summary>
        internal void QueuedWith(CancellationToken cancellationToken) => _token = cancellationToken;

        /// <summary>.NET's TaskConstructorCore's check: options a task can be created with.</summary>
        static void CheckCreationOptions(TaskCreationOptions options)
        {
            const TaskCreationOptions Known = TaskCreationOptions.AttachedToParent | TaskCreationOptions.DenyChildAttach | TaskCreationOptions.HideScheduler
                | TaskCreationOptions.LongRunning | TaskCreationOptions.PreferFairness | TaskCreationOptions.RunContinuationsAsynchronously;
            if ((options & ~Known) != 0) throw new ArgumentOutOfRangeException("creationOptions");
        }

        /// <summary>
        /// A token given at construction, the task's, as .NET's AssignCancellationToken keeps it: canceled already, the task is
        /// canceled now; one that can be canceled later cancels it then, unless it has started (CancelUnstarted).
        /// </summary>
        void Cancelable(CancellationToken cancellationToken)
        {
            _token = cancellationToken;
            if (cancellationToken.IsCancellationRequested) TrySetCanceled();
            else if (cancellationToken.CanBeCanceled) _unstarted = cancellationToken.Register(CancelUnstarted);
        }

        /// <summary>The token's cancellation of a task not started: canceled, so that Start refuses it, as .NET's InternalCancel.</summary>
        void CancelUnstarted()
        {
            if (Volatile.Read(ref _status) == Created) TrySetCanceled();
        }

        /// <summary>The token the task was made or canceled with, which a TaskCanceledException of it gives, as .NET's Task.CancellationToken.</summary>
        internal CancellationToken CanceledToken => _token;

        ~Task()
        {
            // The aggregate first: it lets go of the exceptions, which the task still keeps.
            Object.Free(_aggregate);
            if (_exceptions != null)
                for (int i = 0; i < _exceptions.Length; i++) NativeCore.ExceptionLifetime.Unkept(_exceptions[i]);
            else if (_exception != null) NativeCore.ExceptionLifetime.Unkept(_exception);
            if (_canceledWith != null) NativeCore.ExceptionLifetime.Unkept(_canceledWith);
            // Freed through the field, which the Free leaves null, since an object slot must not outlive the class object in it (the root
            // implementation.md's trap); the completed list there is not the task's.
            if (_waitHandle is ManualResetEvent) Object.Free(_waitHandle);
        }

        public int Id
        {
            get
            {
                if (_id == 0) Interlocked.CompareExchange(ref _id, Interlocked.Increment(ref s_lastId), 0);
                return _id;
            }
        }

        public static int? CurrentId => t_current?.Id;

        public object? AsyncState => _state;

        // ----- IAsyncResult (TO-DO "Native C#: Stream's Remaining Members") -----

        /// <summary>
        /// .NET's: a system event that completing the task sets, made outside any region when first asked for and kept until the task
        /// is freed; once the task is disposed, ObjectDisposedException. One made before the task completes is set by completing before
        /// the task is seen completed (EndCompletion); once completing has closed the field with the completed list, one is made set,
        /// when the status is there, so that whoever has it set sees the task completed.
        /// </summary>
        WaitHandle IAsyncResult.AsyncWaitHandle
        {
            get
            {
                if (_disposed) throw new ObjectDisposedException(null, "The task has been disposed.");
                var seen = Volatile.Read(ref _waitHandle);
                if (seen is ManualResetEvent handle) return handle;
                long outside = NativeCore.Lasting.Begin();
                var made = new ManualResetEvent(false);
                NativeCore.Lasting.End(outside);
                if (seen == null)
                {
                    seen = Interlocked.CompareExchange(ref _waitHandle, made, null);
                    if (seen == null) return made;
                    if (seen is ManualResetEvent other)
                    {
                        Object.Free(made);
                        return other;
                    }
                }
                FinalStatus();
                made.Set();
                seen = Interlocked.CompareExchange(ref _waitHandle, made, seen);
                if (seen is ManualResetEvent existing)
                {
                    Object.Free(made);
                    return existing;
                }
                return made;
            }
        }

        /// <summary>.NET's task: not completed synchronously, as its IAsyncResult says even of a task made completed.</summary>
        bool IAsyncResult.CompletedSynchronously => false;

        public TaskCreationOptions CreationOptions => _options;

        public TaskStatus Status => (TaskStatus)CurrentStatus;

        public bool IsCompleted => CurrentStatus >= RanToCompletion;

        public bool IsCompletedSuccessfully => CurrentStatus == RanToCompletion;

        public bool IsCanceled => CurrentStatus == Canceled;

        public bool IsFaulted => CurrentStatus == Faulted;

        /// <summary>
        /// The status as the program sees it: a completion setting the wait handle (Completing) waited out, so that whoever has seen
        /// the handle set sees the task completed.
        /// </summary>
        int CurrentStatus
        {
            get
            {
                int status = Volatile.Read(ref _status);
                return status != Completing ? status : FinalStatus();
            }
        }

        /// <summary>The status a completion writes, waited for where the completion has begun (EndCompletion) and not yet written it.</summary>
        int FinalStatus()
        {
            var spinner = new SpinWait();
            int status;
            while ((status = Volatile.Read(ref _status)) < RanToCompletion) spinner.SpinOnce();
            return status;
        }

        /// <summary>The exceptions it faulted with, in one AggregateException, which the task makes once and keeps; null unless it faulted.</summary>
        public AggregateException? Exception
        {
            get
            {
                if (!IsFaulted) return null;
                if (_aggregate == null)
                {
                    var made = Aggregated();
                    if (Interlocked.CompareExchange(ref _aggregate, made, null) != null) Object.Free(made);
                }
                return _aggregate;
            }
        }

        AggregateException Aggregated() => _exceptions != null ? new AggregateException(_exceptions) : new AggregateException(_exception!);

        /// <summary>A completed task, the one task, which its static field keeps.</summary>
        public static Task CompletedTask
        {
            get
            {
                var task = Volatile.Read(ref s_completedTask);
                if (task != null) return task;
                long outside = NativeCore.Lasting.Begin();
                var made = new Task(RanToCompletion, TaskCreationOptions.None, null);
                NativeCore.Lasting.End(outside);
                task = Interlocked.CompareExchange(ref s_completedTask, made, null);
                return task ?? made;
            }
        }

        // The tasks made completed are not promises in .NET: RunSynchronously finds them completed.
        public static Task<TResult> FromResult<TResult>(TResult result)
        {
            var task = new Task<TResult>(WaitingForActivation, TaskCreationOptions.None, null);
            task._kind = DelegateTask;
            task.TrySetResult(result);
            return task;
        }

        public static Task FromException(Exception exception)
        {
            if (exception == null) throw new ArgumentNullException(nameof(exception));
            var task = new Task(WaitingForActivation, TaskCreationOptions.None, null);
            task._kind = DelegateTask;
            task.TrySetException(exception);
            return task;
        }

        public static Task<TResult> FromException<TResult>(Exception exception)
        {
            if (exception == null) throw new ArgumentNullException(nameof(exception));
            var task = new Task<TResult>(WaitingForActivation, TaskCreationOptions.None, null);
            task._kind = DelegateTask;
            task.TrySetException(exception);
            return task;
        }

        public static Task FromCanceled(CancellationToken cancellationToken)
        {
            if (!cancellationToken.IsCancellationRequested) throw new ArgumentOutOfRangeException(nameof(cancellationToken));
            var task = new Task(WaitingForActivation, TaskCreationOptions.None, null);
            task._kind = DelegateTask;
            task.TrySetCanceled(cancellationToken, null);
            return task;
        }

        public static Task<TResult> FromCanceled<TResult>(CancellationToken cancellationToken)
        {
            if (!cancellationToken.IsCancellationRequested) throw new ArgumentOutOfRangeException(nameof(cancellationToken));
            var task = new Task<TResult>(WaitingForActivation, TaskCreationOptions.None, null);
            task._kind = DelegateTask;
            task.TrySetCanceled(cancellationToken, null);
            return task;
        }

        /// <summary>A promise: a task without a delegate, which its maker completes.</summary>
        static Task Promise() => new Task(WaitingForActivation, TaskCreationOptions.None, null);

        // ----- Running -----

        public static Task Run(Action action) => Run(action, CancellationToken.None);

        public static Task Run(Action action, CancellationToken cancellationToken)
        {
            var task = new Task(action, default, TaskCreationOptions.DenyChildAttach);
            task.QueuedWith(cancellationToken);
            task.Start();
            return task;
        }

        public static Task<TResult> Run<TResult>(Func<TResult> function) => Run(function, CancellationToken.None);

        public static Task<TResult> Run<TResult>(Func<TResult> function, CancellationToken cancellationToken)
        {
            var task = new Task<TResult>(function, default, TaskCreationOptions.DenyChildAttach);
            task.QueuedWith(cancellationToken);
            task.Start();
            return task;
        }

        /// <summary>Work that gives a task: the task Run gives completes as that one does.</summary>
        public static Task Run(Func<Task?> function) => Run(function, CancellationToken.None);

        public static Task Run(Func<Task?> function, CancellationToken cancellationToken)
        {
            if (function == null) throw new ArgumentNullException(nameof(function));
            var proxy = new Task(WaitingForActivation, TaskCreationOptions.None, null);
            Unwrapped(proxy, () => function(), cancellationToken);
            return proxy;
        }

        /// <summary>Runs work that gives a task on the pool: the proxy ends as that task does, or with what the work threw.</summary>
        static void Unwrapped(Task proxy, Func<Task?> function, CancellationToken cancellationToken)
        {
            NativeCore.Pool.Queue(() =>
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    proxy.TrySetCanceled(cancellationToken, null);
                    return;
                }
                Task? inner;
                try
                {
                    inner = function();
                }
                catch (OperationCanceledException e) when (cancellationToken.IsCancellationRequested && e.CancellationToken == cancellationToken)
                {
                    proxy.TrySetCanceled(cancellationToken, e);
                    return;
                }
                catch (Exception e)
                {
                    proxy.TrySetException(e);
                    return;
                }
                if (inner == null) proxy.TrySetCanceled();
                else inner.AddContinuation(() => proxy.CompleteAs(inner), onPool: false);
            });
        }

        public static Task<TResult> Run<TResult>(Func<Task<TResult>?> function) => Run(function, CancellationToken.None);

        public static Task<TResult> Run<TResult>(Func<Task<TResult>?> function, CancellationToken cancellationToken)
        {
            if (function == null) throw new ArgumentNullException(nameof(function));
            var proxy = new Task<TResult>(WaitingForActivation, TaskCreationOptions.None, null);
            Unwrapped(proxy, () => function(), cancellationToken);
            return proxy;
        }

        /// <summary>Ends as another task ended: its result, its exceptions (a WhenAll's all of them), or canceled; whether this ended it.</summary>
        internal bool CompleteAs(Task other)
        {
            if (!BeginCompletion()) return false;
            EndAs(other);
            return true;
        }

        /// <summary>
        /// A task that starts next's once first completes successfully and ends as that one ends; first's failure or cancellation
        /// ends it so, as an async method that awaits the two in turn (TextWriter.WriteLineAsync of a StringBuilder).
        /// </summary>
        internal static Task Sequenced(Task first, Func<Task> next)
        {
            var proxy = Promise();
            first.AddContinuation(() =>
            {
                if (!first.IsCompletedSuccessfully)
                {
                    proxy.CompleteAs(first);
                    return;
                }
                Task second;
                try
                {
                    second = next();
                }
                catch (Exception e)
                {
                    proxy.TrySetException(e);
                    return;
                }
                second.AddContinuation(() => proxy.CompleteAs(second), onPool: false);
            }, onPool: false);
            return proxy;
        }

        /// <summary>Queues the task on the pool (LongRunning on a thread of its own), with .NET's checks; natively the one scheduler is the pool's.</summary>
        public void Start()
        {
            if (IsCompleted) throw new InvalidOperationException("Start may not be called on a task that has completed.");
            StartChecked();
        }

        public void Start(TaskScheduler scheduler)
        {
            if (IsCompleted) throw new InvalidOperationException("Start may not be called on a task that has completed.");
            if (scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            StartChecked();
        }

        void StartChecked()
        {
            if (_kind == PromiseTask) throw new InvalidOperationException("Start may not be called on a promise-style task.");
            if (_kind == ContinuationTask) throw new InvalidOperationException("Start may not be called on a continuation task.");
            if (Interlocked.CompareExchange(ref _status, WaitingToRun, Created) != Created)
                throw new InvalidOperationException("Start may not be called on a task that was already started.");
            if ((_options & TaskCreationOptions.LongRunning) != 0) new Thread(Execute) { IsBackground = true }.Start();
            else NativeCore.Pool.Queue(Execute);
        }

        /// <summary>Runs the task on this thread, with .NET's checks.</summary>
        public void RunSynchronously() => RunSynchronouslyChecked();

        public void RunSynchronously(TaskScheduler scheduler)
        {
            if (scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            RunSynchronouslyChecked();
        }

        void RunSynchronouslyChecked()
        {
            if (_kind == ContinuationTask) throw new InvalidOperationException("RunSynchronously may not be called on a continuation task.");
            if (_kind == PromiseTask) throw new InvalidOperationException("RunSynchronously may not be called on a task not bound to a delegate, such as the task returned from an asynchronous method.");
            if (IsCompleted) throw new InvalidOperationException("RunSynchronously may not be called on a task that has already completed.");
            if (Interlocked.CompareExchange(ref _status, WaitingToRun, Created) != Created)
                throw new InvalidOperationException("RunSynchronously may not be called on a task that was already started.");
            Execute();
        }

        /// <summary>Runs the work, on whichever thread was given it: canceled first where its token was, else its result or the exception that escaped it.</summary>
        internal void Execute()
        {
            if (_token.IsCancellationRequested)
            {
                TrySetCanceled();
                return;
            }
            Volatile.Write(ref _status, Running);
            var outer = t_current;
            t_current = this;
            try
            {
                Work();
                TrySetCompleted();
            }
            catch (OperationCanceledException e) when (_token.IsCancellationRequested && e.CancellationToken == _token)
            {
                TrySetCanceled(_token, e);
            }
            catch (Exception e)
            {
                TrySetException(e);
            }
            finally
            {
                t_current = outer;
            }
        }

        /// <summary>The task's own work; Task&lt;TResult&gt;'s sets its result.</summary>
        private protected virtual void Work()
        {
            if (_action != null) _action();
            else _actionWithState?.Invoke(_state);
        }

        // ----- Completing -----

        /// <summary>Whether this caller is the one to complete it: only one ever is.</summary>
        private protected bool BeginCompletion() => Volatile.Read(ref _status) < RanToCompletion && Interlocked.Exchange(ref _completing, 1) == 0;

        /// <summary>Whether a caller has claimed its completion (BeginCompletion): it has completed, or is about to.</summary>
        bool Claimed => Volatile.Read(ref _completing) != 0;

        /// <summary>
        /// The wait handle set, then the status, then the continuations taken and run in the order they were added; the task is not
        /// touched after. A removal under way (RemoveContinuation) may still unlink one of those taken: it is waited for before the
        /// nodes are touched.
        /// </summary>
        private protected void EndCompletion(int status)
        {
            // A token's registration to cancel it unstarted is no more needed.
            var unstarted = _unstarted;
            _unstarted = default;
            unstarted.Dispose();
            var completed = CompletedList;
            // The wait handle set before anything sees the task completed (TO-DO "Native C#: A Task's Wait Handle Read as Not Set Right
            // After Wait"): .NET's continuations find it set, as here, but its Wait and IsCompleted may find the task completed before
            // its event is set (NativeExecution's task-wait-handle-seen-completed, measured). A handle made before is set while the status
            // is Completing, which whoever has seen it set waits out (CurrentStatus); where none was made, the completed list closes the
            // field, and one asked for after is made set.
            if (Interlocked.CompareExchange(ref _waitHandle, completed, null) is ManualResetEvent handle)
            {
                Interlocked.Exchange(ref _status, Completing);
                handle.Set();
            }
            Volatile.Write(ref _status, status);
            var taken = Interlocked.Exchange(ref _continuations, completed);
            if (Volatile.Read(ref _pruning) != 0)
            {
                var spinner = new SpinWait();
                while (Volatile.Read(ref _pruning) != 0) spinner.SpinOnce();
            }
            TaskContinuation? ordered = null;
            while (taken != null)
            {
                var next = taken.Next;
                taken.Next = ordered;
                ordered = taken;
                taken = next;
            }
            while (ordered != null)
            {
                var next = ordered.Next;
                var run = ordered.Run;
                var onPool = ordered.OnPool;
                Object.Free(ordered);
                if (onPool) NativeCore.Pool.Queue(run);
                else run();
                ordered = next;
            }
        }

        internal bool TrySetCompleted()
        {
            if (!BeginCompletion()) return false;
            EndCompletion(RanToCompletion);
            return true;
        }

        internal bool TrySetCanceled()
        {
            if (!BeginCompletion()) return false;
            EndCompletion(Canceled);
            return true;
        }

        /// <summary>
        /// Canceled with the token it records, which a TaskCanceledException of it gives, and the OperationCanceledException
        /// that await throws again, if any, as .NET's TrySetCanceled(token, exception).
        /// </summary>
        internal bool TrySetCanceled(CancellationToken cancellationToken, OperationCanceledException? exception)
        {
            if (!BeginCompletion()) return false;
            EndCanceled(cancellationToken, exception);
            return true;
        }

        // The ends of a completion its caller has claimed (BeginCompletion), so that the caller can let go of what else could have
        // ended it before the task completes and its awaiters go on (EndsFirst; TO-DO "Native C#: Task.WaitAsync's Crash and Leak").

        /// <summary>Canceled with the token and the exception to throw again, the completion claimed.</summary>
        private protected void EndCanceled(CancellationToken cancellationToken, OperationCanceledException? exception)
        {
            _token = cancellationToken;
            if (exception != null)
            {
                NativeCore.ExceptionLifetime.Keep(exception);
                _canceledWith = exception;
            }
            EndCompletion(Canceled);
        }

        /// <summary>Faulted with the exception, the completion claimed.</summary>
        private protected void EndFaulted(Exception exception)
        {
            _exception = NativeCore.ExceptionLifetime.Keep(exception);
            EndCompletion(Faulted);
        }

        /// <summary>Faulted with the exceptions (more than one: a WhenAll's), the completion claimed.</summary>
        void EndFaulted(Exception[] exceptions)
        {
            for (int i = 0; i < exceptions.Length; i++) NativeCore.ExceptionLifetime.Keep(exceptions[i]);
            _exceptions = exceptions;
            _exception = exceptions[0];
            EndCompletion(Faulted);
        }

        /// <summary>Ended as another task ended (its result, its exceptions, or canceled with its token), the completion claimed.</summary>
        private protected virtual void EndAs(Task other)
        {
            if (other.IsFaulted)
            {
                if (other._exceptions != null) EndFaulted(other._exceptions);
                else EndFaulted(other._exception!);
            }
            else if (other.IsCanceled) EndCanceled(other._token, other._canceledWith);
            else EndCompletion(RanToCompletion);
        }

        internal bool TrySetException(Exception exception)
        {
            if (!BeginCompletion()) return false;
            EndFaulted(exception);
            return true;
        }

        internal bool TrySetExceptions(Exception[] exceptions)
        {
            if (exceptions.Length == 1) return TrySetException(exceptions[0]);
            if (!BeginCompletion()) return false;
            EndFaulted(exceptions);
            return true;
        }

        /// <summary>
        /// Runs the action once the task completes, on the pool or on the completing thread. Where it has completed already,
        /// the platform's own runs at once, on this thread, and one of the program's goes to the pool, as .NET's await and
        /// ContinueWith schedule theirs: an awaiter is given its continuation after IsCompleted said no, and where the task
        /// completed in between, the method run here would go on inside its own suspension, whose frame still holds its
        /// values (TO-DO "NativeExecution: async-held-values Finds an Object Left Alive Now and Then Under Load": a
        /// statement's operands and the awaited task stayed alive to the method's end). The continuation added, which
        /// RemoveContinuation can take back, or null where it ran or was queued at once; the caller only compares it, since
        /// completing frees it once it runs.
        /// </summary>
        internal TaskContinuation? AddContinuation(Action action, bool onPool)
        {
            var node = new TaskContinuation(action, onPool);
            var completed = CompletedList;
            while (true)
            {
                var head = Volatile.Read(ref _continuations);
                if (head == completed)
                {
                    Object.Free(node);
                    if (onPool) NativeCore.Pool.Queue(action);
                    else action();
                    return null;
                }
                node.Next = head;
                if (Interlocked.CompareExchange(ref _continuations, node, head) == head) return node;
            }
        }

        /// <summary>
        /// A continuation taken back where completing has not taken it (a wait that gives up, as .NET's RemoveContinuation):
        /// whether it was, which frees it, so that it never runs. Adding stays lock-free: a removal only unlinks, removals take
        /// turns (_pruning), and completing takes the whole list at once, then waits for a removal under way before it touches
        /// a node. So a removal that finds the list taken leaves the continuation to run, one that finds it in the list unlinks
        /// it, from the list or from what completing took, and a continuation is never both run and taken back, nor neither.
        /// The node is compared, never read, until it is found in the list, where it is still alive.
        /// </summary>
        internal bool RemoveContinuation(TaskContinuation? node)
        {
            if (node == null) return false;
            var completed = CompletedList;
            if (Volatile.Read(ref _continuations) == completed) return false;
            if (Interlocked.CompareExchange(ref _pruning, 1, 0) != 0)
            {
                var spinner = new SpinWait();
                while (Interlocked.CompareExchange(ref _pruning, 1, 0) != 0) spinner.SpinOnce();
            }
            bool removed = false;
            var head = Volatile.Read(ref _continuations);
            // At the head, only an addition can move it meanwhile, or completing take it; inside, only a removal changes a link.
            while (head == node && !removed)
            {
                if (Interlocked.CompareExchange(ref _continuations, node.Next, node) == node) removed = true;
                else head = Volatile.Read(ref _continuations);
            }
            if (!removed && head != completed)
            {
                for (var previous = head; previous != null; previous = previous.Next)
                    if (previous.Next == node)
                    {
                        previous.Next = node.Next;
                        removed = true;
                        break;
                    }
            }
            Volatile.Write(ref _pruning, 0);
            if (removed) Object.Free(node);
            return removed;
        }

        // ----- Waiting -----

        /// <summary>
        /// Waits for it to complete, or for the time to pass; whether it completed. A wait that gives up takes its continuation
        /// back, as .NET's does (TO-DO "Native C#: A Timed-Out Wait's Continuation Removed"), so that a task that never completes
        /// keeps nothing of it; where completing took it first, it signals the waiter and lets go of its hold.
        /// </summary>
        internal bool Completed(int millisecondsTimeout)
        {
            if (IsCompleted) return true;
            if (millisecondsTimeout == 0) return false;
            var waiter = new TaskWaiter();
            var signal = AddContinuation(waiter.Signal, onPool: false);
            if (waiter.Wait(millisecondsTimeout)) return true;
            if (RemoveContinuation(signal)) waiter.Release();
            return false;
        }

        /// <summary>
        /// Waits for it to complete, for the time to pass, or for the token to be canceled, which throws
        /// OperationCanceledException; whether it completed. The cancellation signals the waiter too, which then has three
        /// holds; a registration taken back before it ran, and a continuation taken back where the wait gave up, let go of
        /// their holds here.
        /// </summary>
        bool Completed(int millisecondsTimeout, CancellationToken cancellationToken)
        {
            if (!cancellationToken.CanBeCanceled) return Completed(millisecondsTimeout);
            if (IsCompleted) return true;
            cancellationToken.ThrowIfCancellationRequested();
            if (millisecondsTimeout == 0) return false;
            var waiter = new TaskWaiter(3);
            var signal = AddContinuation(waiter.Signal, onPool: false);
            var registration = cancellationToken.Register(waiter.Signal);
            waiter.Wait(millisecondsTimeout);
            if (registration.Unregister()) waiter.Release();
            if (RemoveContinuation(signal)) waiter.Release();
            if (IsCompleted) return true;
            cancellationToken.ThrowIfCancellationRequested();
            return false;
        }

        /// <summary>A TimeSpan as Wait's milliseconds: -1 to int.MaxValue, else ArgumentOutOfRangeException of the parameter.</summary>
        static int WaitMilliseconds(TimeSpan timeout)
        {
            long milliseconds = (long)timeout.TotalMilliseconds;
            if (milliseconds < -1 || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(timeout));
            return (int)milliseconds;
        }

        /// <summary>A TimeSpan as a timer's milliseconds, -1 (infinite) as uint.MaxValue, as .NET's Task.ValidateTimeout.</summary>
        static uint TimerMilliseconds(TimeSpan timeout, string name)
        {
            long milliseconds = (long)timeout.TotalMilliseconds;
            if (milliseconds < -1 || milliseconds > 0xfffffffe)
                throw new ArgumentOutOfRangeException(name, "The value needs to translate in milliseconds to -1 (signifying an infinite timeout), 0, or a positive integer less than or equal to the maximum allowed timer duration.");
            return unchecked((uint)milliseconds);
        }

        public void Wait() => Wait(-1, default);

        public bool Wait(TimeSpan timeout) => Wait(NativeCore.SystemLock.Milliseconds(timeout));

        public bool Wait(int millisecondsTimeout) => Wait(millisecondsTimeout, default);

        public void Wait(CancellationToken cancellationToken) => Wait(-1, cancellationToken);

        public bool Wait(TimeSpan timeout, CancellationToken cancellationToken)
        {
            int milliseconds = WaitMilliseconds(timeout);
            cancellationToken.ThrowIfCancellationRequested();
            return Wait(milliseconds, cancellationToken);
        }

        /// <summary>.NET's Wait: true at once where it ran to completion; else its exception, or the token's cancellation where both were canceled.</summary>
        public bool Wait(int millisecondsTimeout, CancellationToken cancellationToken)
        {
            if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout));
            if (IsCompletedSuccessfully) return true;
            if (!Completed(millisecondsTimeout, cancellationToken)) return false;
            if (IsCanceled) cancellationToken.ThrowIfCancellationRequested();
            ThrowIfFailed(aggregate: true);
            return true;
        }

        /// <summary>A completed task's end as Wait, Result (in an AggregateException) and await (as itself) see it.</summary>
        internal void ThrowIfFailed(bool aggregate)
        {
            if (IsFaulted)
            {
                if (aggregate) throw Aggregated();
                throw _exception!;
            }
            if (IsCanceled)
            {
                if (aggregate) throw new AggregateException(new TaskCanceledException(this));
                // The OperationCanceledException that canceled it, as .NET's await throws it again; else a new one of the task.
                if (_canceledWith != null) throw _canceledWith;
                throw new TaskCanceledException(this);
            }
        }

        /// <summary>Await's end: waits where the task has not completed, then its exception or cancellation.</summary>
        internal void Awaited()
        {
            Completed(-1);
            ThrowIfFailed(aggregate: false);
        }

        public static void WaitAll(params Task[] tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            WaitAllCore(tasks, -1, default);
        }

        public static void WaitAll(params ReadOnlySpan<Task> tasks) => WaitAllCore(tasks, -1, default);

        public static void WaitAll(IEnumerable<Task> tasks, CancellationToken cancellationToken = default)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            WaitAllCore(NativeCore.StaticEnumerableMembers.ToArray(tasks), -1, cancellationToken);
        }

        public static bool WaitAll(Task[] tasks, TimeSpan timeout)
        {
            int milliseconds = WaitMilliseconds(timeout);
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return WaitAllCore(tasks, milliseconds, default);
        }

        public static bool WaitAll(Task[] tasks, int millisecondsTimeout) => WaitAll(tasks, millisecondsTimeout, default);

        public static void WaitAll(Task[] tasks, CancellationToken cancellationToken) => WaitAll(tasks, -1, cancellationToken);

        public static bool WaitAll(Task[] tasks, int millisecondsTimeout, CancellationToken cancellationToken)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return WaitAllCore(tasks, millisecondsTimeout, cancellationToken);
        }

        /// <summary>
        /// .NET's WaitAllCore: the token checked first, then the tasks for nulls, then each waited for in the time left; false
        /// where the time passed. Where one faulted or was canceled, the token's cancellation if none faulted and it was canceled,
        /// else their exceptions in one AggregateException, in the tasks' order, a canceled one's as a TaskCanceledException.
        /// </summary>
        static bool WaitAllCore(ReadOnlySpan<Task> tasks, int millisecondsTimeout, CancellationToken cancellationToken)
        {
            if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout));
            cancellationToken.ThrowIfCancellationRequested();
            for (int i = tasks.Length - 1; i >= 0; i--)
                if (tasks[i] == null) throw new ArgumentException("The tasks array included at least one null element.", nameof(tasks));
            long start = millisecondsTimeout == -1 ? 0 : Environment.TickCount64;
            foreach (var task in tasks)
            {
                int left = -1;
                if (millisecondsTimeout != -1)
                {
                    long elapsed = Environment.TickCount64 - start;
                    left = elapsed >= millisecondsTimeout ? 0 : (int)(millisecondsTimeout - elapsed);
                }
                if (!task.Completed(left, cancellationToken)) return false;
            }
            bool faulted = false, canceled = false;
            foreach (var task in tasks)
            {
                if (task.IsFaulted) faulted = true;
                else if (task.IsCanceled) canceled = true;
            }
            if (!faulted && !canceled) return true;
            if (!faulted) cancellationToken.ThrowIfCancellationRequested();
            var failed = new List<Exception>();
            foreach (var task in tasks)
            {
                if (task.IsFaulted) failed.AddRange(task._exceptions ?? new[] { task._exception! });
                else if (task.IsCanceled) failed.Add(new TaskCanceledException(task));
            }
            throw new AggregateException(Emptied(failed));
        }

        /// <summary>A list's items as an array, the list freed: a class object the platform makes, which nothing else frees.</summary>
        static T[] Emptied<T>(List<T> list)
        {
            var items = list.ToArray();
            Object.Free(list);
            return items;
        }

        public static int WaitAny(params Task[] tasks) => WaitAnyCore(tasks, -1, default);

        public static int WaitAny(Task[] tasks, TimeSpan timeout) => WaitAnyCore(tasks, WaitMilliseconds(timeout), default);

        public static int WaitAny(Task[] tasks, CancellationToken cancellationToken) => WaitAnyCore(tasks, -1, cancellationToken);

        public static int WaitAny(Task[] tasks, int millisecondsTimeout) => WaitAnyCore(tasks, millisecondsTimeout, default);

        public static int WaitAny(Task[] tasks, int millisecondsTimeout, CancellationToken cancellationToken) => WaitAnyCore(tasks, millisecondsTimeout, cancellationToken);

        /// <summary>
        /// .NET's WaitAnyCore: the index of the first task found completed, else of the first to complete in the time; -1 where
        /// none did, or there are none. Its continuations are taken back from the tasks however the wait ends, as .NET's
        /// CommonCWAnyLogicCleanup does where the wait succeeds or the time passes (.NET leaves them where the token cancels it).
        /// </summary>
        static int WaitAnyCore(Task[] tasks, int millisecondsTimeout, CancellationToken cancellationToken)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout));
            cancellationToken.ThrowIfCancellationRequested();
            int signaled = -1;
            for (int i = 0; i < tasks.Length; i++)
            {
                if (tasks[i] == null) throw new ArgumentException("The tasks array included at least one null element.", nameof(tasks));
                if (signaled == -1 && tasks[i].IsCompleted) signaled = i;
            }
            if (signaled != -1 || tasks.Length == 0) return signaled;
            var any = new Task<Task>(WaitingForActivation, TaskCreationOptions.None, null);
            var signals = new TaskContinuation?[tasks.Length];
            try
            {
                for (int i = 0; i < tasks.Length; i++)
                {
                    var task = tasks[i];
                    signals[i] = task.AddContinuation(() => any.TrySetResult(task), onPool: false);
                }
                if (!any.Wait(millisecondsTimeout, cancellationToken)) return -1;
            }
            finally
            {
                for (int i = 0; i < tasks.Length; i++) tasks[i].RemoveContinuation(signals[i]);
            }
            var first = any.ResultOfCompleted;
            for (int i = 0; i < tasks.Length; i++)
                if (tasks[i] == first) return i;
            return -1;
        }

        // ----- Combining -----

        /// <summary>When all the tasks complete (a copy of them, so that the caller may change its array); none is Task.CompletedTask, as .NET's.</summary>
        public static Task WhenAll(params Task[] tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return WhenAll((ReadOnlySpan<Task>)tasks);
        }

        public static Task WhenAll(params ReadOnlySpan<Task> tasks)
        {
            if (tasks.Length == 0) return CompletedTask;
            var copy = tasks.ToArray();
            var all = Promise();
            Joined(copy, all, () => all.TrySetCompleted());
            return all;
        }

        public static Task WhenAll(IEnumerable<Task> tasks) => WhenAll(NativeCore.StaticEnumerableMembers.ToArray(tasks));

        public static Task<TResult[]> WhenAll<TResult>(params Task<TResult>[] tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return WhenAll((ReadOnlySpan<Task<TResult>>)tasks);
        }

        public static Task<TResult[]> WhenAll<TResult>(params ReadOnlySpan<Task<TResult>> tasks)
        {
            var copy = tasks.ToArray();
            var all = new Task<TResult[]>(WaitingForActivation, TaskCreationOptions.None, null);
            Joined(copy, all, () =>
            {
                var results = new TResult[copy.Length];
                for (int i = 0; i < copy.Length; i++) results[i] = copy[i].ResultOfCompleted;
                all.TrySetResult(results);
            });
            return all;
        }

        public static Task<TResult[]> WhenAll<TResult>(IEnumerable<Task<TResult>> tasks) => WhenAll(NativeCore.StaticEnumerableMembers.ToArray(tasks));

        /// <summary>When the last of the tasks completes: the joined task faults with their exceptions, else is canceled where one was, else succeeds.</summary>
        static void Joined(Task[] tasks, Task all, Action succeeded)
        {
            foreach (var task in tasks)
                if (task == null) throw new ArgumentException("The tasks argument included a null value.", nameof(tasks));
            if (tasks.Length == 0)
            {
                succeeded();
                return;
            }
            var remaining = new int[] { tasks.Length };
            foreach (var task in tasks)
                task.AddContinuation(() =>
                {
                    if (Interlocked.Decrement(ref remaining[0]) != 0) return;
                    List<Exception>? failed = null;
                    var canceled = false;
                    foreach (var done in tasks)
                    {
                        if (done.IsFaulted) (failed ??= new List<Exception>()).AddRange(done._exceptions ?? new[] { done._exception! });
                        else if (done.IsCanceled) canceled = true;
                    }
                    if (failed != null) all.TrySetExceptions(Emptied(failed));
                    else if (canceled) all.TrySetCanceled();
                    else succeeded();
                }, onPool: false);
        }

        public static Task<Task> WhenAny(params Task[] tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return WhenAny((ReadOnlySpan<Task>)tasks);
        }

        public static Task<Task> WhenAny(params ReadOnlySpan<Task> tasks) => WhenAnyOf(tasks);

        public static Task<Task> WhenAny(IEnumerable<Task> tasks) => WhenAny(NativeCore.StaticEnumerableMembers.ToArray(tasks));

        /// <summary>.NET's WhenAny of two tasks: ArgumentNullException of a null one, by its parameter's name.</summary>
        public static Task<Task> WhenAny(Task task1, Task task2) => WhenAnyOf<Task>(new Task[] { task1, task2 });

        public static Task<Task<TResult>> WhenAny<TResult>(Task<TResult> task1, Task<TResult> task2) => WhenAnyOf<Task<TResult>>(new Task<TResult>[] { task1, task2 });

        public static Task<Task<TResult>> WhenAny<TResult>(params Task<TResult>[] tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return WhenAny((ReadOnlySpan<Task<TResult>>)tasks);
        }

        public static Task<Task<TResult>> WhenAny<TResult>(params ReadOnlySpan<Task<TResult>> tasks) => WhenAnyOf(tasks);

        /// <summary>.NET's WhenAny of a sequence: a copy of it, its nulls refused as they come, then an empty one.</summary>
        public static Task<Task<TResult>> WhenAny<TResult>(IEnumerable<Task<TResult>> tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            var list = new List<Task<TResult>>();
            try
            {
                foreach (var task in tasks)
                {
                    if (task == null) throw new ArgumentException("The tasks argument included a null value.", nameof(tasks));
                    list.Add(task);
                }
                if (list.Count == 0) throw new ArgumentException("The tasks argument contains no tasks.", nameof(tasks));
                return WhenAnyOf<Task<TResult>>(list.ToArray());
            }
            finally
            {
                Object.Free(list);
            }
        }

        /// <summary>
        /// .NET's WhenAny of a span: two tasks as WhenAny(task1, task2) takes them (ArgumentNullException of a null one), more
        /// copied, an empty span and a null refused; the first to complete is the result.
        /// </summary>
        static Task<TTask> WhenAnyOf<TTask>(ReadOnlySpan<TTask> tasks) where TTask : Task
        {
            if (tasks.Length == 2)
            {
                if (tasks[0] == null) throw new ArgumentNullException("task1");
                if (tasks[1] == null) throw new ArgumentNullException("task2");
            }
            if (tasks.Length == 0) throw new ArgumentException("The tasks argument contains no tasks.", nameof(tasks));
            var copy = tasks.ToArray();
            foreach (var task in copy)
                if (task == null) throw new ArgumentException("The tasks argument included a null value.", nameof(tasks));
            var any = new Task<TTask>(WaitingForActivation, TaskCreationOptions.None, null);
            AnyOf(any, copy);
            return any;
        }

        /// <summary>
        /// WhenAny's continuations (TO-DO "Native C#: WhenAny's Continuations Taken Back"): one on each task, published in its
        /// place as it is added; the first to run claims the promise, takes back the others' and completes it (FirstOf), as .NET's
        /// CompleteOnInvokePromise and TwoTaskWhenAnyPromise take theirs back, so that a task that never completes keeps nothing
        /// of the races it lost. A task completed already claims it at once, no more are added once it is claimed, and one added
        /// where its place was taken meanwhile is taken back here.
        /// </summary>
        static void AnyOf<TTask>(Task<TTask> any, TTask[] tasks) where TTask : Task
        {
            var signals = new TaskContinuation?[tasks.Length];
            for (int i = 0; i < tasks.Length && !any.Claimed; i++)
            {
                var task = tasks[i];
                var signal = task.AddContinuation(() => FirstOf(any, tasks, signals, task), onPool: false);
                if (signal != null && Interlocked.CompareExchange(ref signals[i], signal, null) != null) task.RemoveContinuation(signal);
            }
        }

        /// <summary>
        /// The first of WhenAny's tasks to complete: it claims the promise, takes back every continuation published, marking each
        /// place taken (CompletedList) so that one published after is taken back by its adder, then completes the promise with
        /// its task, last (the trap "A promise is completed last"). The continuation of a task completed meanwhile, which has run
        /// and is freed, is not read: that task's list is the completed one, which RemoveContinuation looks at first.
        /// </summary>
        static void FirstOf<TTask>(Task<TTask> any, TTask[] tasks, TaskContinuation?[] signals, TTask task) where TTask : Task
        {
            if (!any.BeginCompletion()) return;
            var taken = CompletedList;
            for (int i = 0; i < tasks.Length; i++)
            {
                var signal = Interlocked.Exchange(ref signals[i], taken);
                if (signal != null) tasks[i].RemoveContinuation(signal);
            }
            any.EndResult(task);
        }

        // ----- WhenEach -----

        public static IAsyncEnumerable<Task> WhenEach(params Task[] tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return Each(InCompletionOrder((ReadOnlySpan<Task>)tasks));
        }

        public static IAsyncEnumerable<Task> WhenEach(params ReadOnlySpan<Task> tasks) => Each(InCompletionOrder(tasks));

        public static IAsyncEnumerable<Task> WhenEach(IEnumerable<Task> tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return Each(InCompletionOrder((ReadOnlySpan<Task>)NativeCore.StaticEnumerableMembers.ToArray(tasks)));
        }

        public static IAsyncEnumerable<Task<TResult>> WhenEach<TResult>(params Task<TResult>[] tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return Each(InCompletionOrder((ReadOnlySpan<Task<TResult>>)tasks));
        }

        public static IAsyncEnumerable<Task<TResult>> WhenEach<TResult>(params ReadOnlySpan<Task<TResult>> tasks) => Each(InCompletionOrder(tasks));

        public static IAsyncEnumerable<Task<TResult>> WhenEach<TResult>(IEnumerable<Task<TResult>> tasks)
        {
            if (tasks == null) throw new ArgumentNullException(nameof(tasks));
            return Each(InCompletionOrder((ReadOnlySpan<Task<TResult>>)NativeCore.StaticEnumerableMembers.ToArray(tasks)));
        }

        /// <summary>
        /// WhenEach's order (.NET's WhenEachState): a promise for each place, the tasks checked for nulls at once; each task, as
        /// it completes, takes the next place, those completed already in their order, as .NET adds its completion actions.
        /// </summary>
        static Task<TTask>[] InCompletionOrder<TTask>(ReadOnlySpan<TTask> tasks) where TTask : Task
        {
            foreach (var task in tasks)
                if (task == null) throw new ArgumentException("The tasks argument included a null value.", nameof(tasks));
            var places = new Task<TTask>[tasks.Length];
            for (int i = 0; i < places.Length; i++) places[i] = new Task<TTask>(WaitingForActivation, TaskCreationOptions.None, null);
            var taken = new int[1];
            foreach (var task in tasks)
            {
                var completed = task;
                completed.AddContinuation(() => places[Interlocked.Increment(ref taken[0]) - 1].TrySetResult(completed), onPool: false);
            }
            return places;
        }

        /// <summary>WhenEach's sequence: each place's task as it completes, the async enumerable that .NET's iterator gives.</summary>
        static async IAsyncEnumerable<TTask> Each<TTask>(Task<TTask>[] places) where TTask : Task
        {
            for (int i = 0; i < places.Length; i++)
            {
                var next = await places[i];
                yield return next;
            }
        }

        // ----- Delays and yields -----

        public static Task Delay(int millisecondsDelay) => Delay(millisecondsDelay, CancellationToken.None);

        public static Task Delay(TimeSpan delay) => Delay(NativeCore.SystemLock.Milliseconds(delay), CancellationToken.None);

        public static Task Delay(TimeSpan delay, CancellationToken cancellationToken) => Delay(NativeCore.SystemLock.Milliseconds(delay), cancellationToken);

        public static Task Delay(int millisecondsDelay, CancellationToken cancellationToken)
        {
            if (millisecondsDelay < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsDelay), "The value needs to be either -1 (signifying an infinite timeout), 0, or a positive integer.");
            var delay = new Task(WaitingForActivation, TaskCreationOptions.None, null);
            if (cancellationToken.IsCancellationRequested) delay.TrySetCanceled(cancellationToken, null);
            else if (millisecondsDelay == 0) delay.TrySetCompleted();
            else new DelayPromise(delay, millisecondsDelay, cancellationToken);
            return delay;
        }

        public static Task Delay(TimeSpan delay, TimeProvider timeProvider) => Delay(delay, timeProvider, default);

        /// <summary>
        /// .NET's Delay on a TimeProvider: the system's as Delay without one (its delays beyond int.MaxValue milliseconds kept to
        /// it), another's timer made by its CreateTimer for the delay, once, and disposed when the delay ends, by the timer or by
        /// a cancellation. As WaitAsync's promise (EndsFirst), the first to end it claims it, lets go of the timer and the token's
        /// registration, then completes it, which lets the awaiter go on and free the source or the provider.
        /// </summary>
        public static Task Delay(TimeSpan delay, TimeProvider timeProvider, CancellationToken cancellationToken)
        {
            if (timeProvider == null) throw new ArgumentNullException(nameof(timeProvider));
            uint milliseconds = TimerMilliseconds(delay, nameof(delay));
            if (cancellationToken.IsCancellationRequested) return FromCanceled(cancellationToken);
            if (milliseconds == 0) return CompletedTask;
            if (timeProvider == TimeProvider.System) return Delay(milliseconds == uint.MaxValue ? -1 : milliseconds > int.MaxValue ? int.MaxValue : (int)milliseconds, cancellationToken);
            var promise = Promise();
            if (milliseconds == uint.MaxValue)
            {
                if (cancellationToken.CanBeCanceled) cancellationToken.Register(() => promise.TrySetCanceled(cancellationToken, null));
                return promise;
            }
            CancellationTokenRegistration registration = default;
            System.Threading.ITimer? timer = null;
            // 0 while this sets up, 1 once it has, 2 where the promise was claimed while it set up.
            int settled = 0;
            void LetGo()
            {
                registration.Dispose();
                timer?.Dispose();
            }
            timer = timeProvider.CreateTimer(_ =>
            {
                if (!promise.BeginCompletion()) return;
                if (Interlocked.CompareExchange(ref settled, 2, 0) != 0) LetGo();
                promise.EndCompletion(RanToCompletion);
            }, null, new TimeSpan(milliseconds * TimeSpan.TicksPerMillisecond), Timeout.InfiniteTimeSpan);
            if (cancellationToken.CanBeCanceled)
                registration = cancellationToken.Register(() =>
                {
                    if (!promise.BeginCompletion()) return;
                    if (Interlocked.CompareExchange(ref settled, 2, 0) != 0) LetGo();
                    promise.EndCanceled(cancellationToken, null);
                });
            if (Interlocked.CompareExchange(ref settled, 1, 0) != 0) LetGo();
            return promise;
        }

        // ----- WaitAsync -----

        public Task WaitAsync(CancellationToken cancellationToken) => WaitedAsync(uint.MaxValue, null, cancellationToken);

        public Task WaitAsync(TimeSpan timeout) => WaitedAsync(TimerMilliseconds(timeout, nameof(timeout)), null, default);

        public Task WaitAsync(TimeSpan timeout, TimeProvider timeProvider) => WaitAsync(timeout, timeProvider, default);

        public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => WaitedAsync(TimerMilliseconds(timeout, nameof(timeout)), null, cancellationToken);

        public Task WaitAsync(TimeSpan timeout, TimeProvider timeProvider, CancellationToken cancellationToken)
        {
            if (timeProvider == null) throw new ArgumentNullException(nameof(timeProvider));
            return WaitedAsync(TimerMilliseconds(timeout, nameof(timeout)), timeProvider, cancellationToken);
        }

        /// <summary>
        /// .NET's WaitAsync: this task itself where it completed or nothing can end the wait first, a canceled task for a canceled
        /// token, a TimeoutException's for no time, else a promise that ends first (EndsFirst). A null provider is the system's.
        /// </summary>
        Task WaitedAsync(uint milliseconds, TimeProvider? timeProvider, CancellationToken cancellationToken)
        {
            if (IsCompleted || (!cancellationToken.CanBeCanceled && milliseconds == uint.MaxValue)) return this;
            if (cancellationToken.IsCancellationRequested) return FromCanceled(cancellationToken);
            if (milliseconds == 0) return FromException(new TimeoutException());
            var promise = Promise();
            EndsFirst(promise, milliseconds, timeProvider, cancellationToken);
            return promise;
        }

        /// <summary>
        /// WaitAsync's promise (.NET's CancellationPromise): it ends as this task does, with a TimeoutException when the time
        /// passes (the system's timers, or the provider's), or canceled with the token when that is, whichever comes first. The
        /// first claims the promise, lets go of the others (the token's registration taken back, the core's timer canceled or the
        /// provider's disposed, its continuation taken back from this task, as .NET's Cleanup removes it, so that a task that never
        /// completes keeps nothing of the wait), and only then completes it, since completing lets the awaiter go on, which may free the token's
        /// source or the provider; .NET completes first and lets go after, which its collector makes safe (TO-DO "Native C#:
        /// Task.WaitAsync's Crash and Leak": a program that freed its CancellationTokenSource once the wait returned had it touched
        /// after). A claim while this still sets up leaves the letting go to it (settled), so neither reads what the other is
        /// writing. The callbacks share one closure, which holds no delegate: the letting go is a local function, not a delegate
        /// kept in the closure it was made of, a cycle that kept every wait's closure, promise and task alive.
        /// </summary>
        private protected void EndsFirst(Task promise, uint milliseconds, TimeProvider? timeProvider, CancellationToken cancellationToken)
        {
            CancellationTokenRegistration registration = default;
            System.Threading.ITimer? timer = null;
            TaskContinuation? ended = null;
            long due = 0;
            // 0 while this sets up, 1 once it has, 2 where the promise was claimed while it set up.
            int settled = 0;
            var source = this;
            void LetGo()
            {
                registration.Dispose();
                timer?.Dispose();
                if (due != 0) NativeCore.Timers.Cancel(due);
                source.RemoveContinuation(ended);
            }
            void Claimed()
            {
                if (Interlocked.CompareExchange(ref settled, 2, 0) != 0) LetGo();
            }
            ended = AddContinuation(() =>
            {
                if (!promise.BeginCompletion()) return;
                Claimed();
                promise.EndAs(source);
            }, onPool: false);
            if (milliseconds != uint.MaxValue)
            {
                if (timeProvider == null || timeProvider == TimeProvider.System)
                    due = NativeCore.Timers.After(milliseconds > int.MaxValue ? int.MaxValue : (int)milliseconds, () =>
                    {
                        if (!promise.BeginCompletion()) return;
                        Claimed();
                        promise.EndFaulted(new TimeoutException());
                    });
                else
                    timer = timeProvider.CreateTimer(_ =>
                    {
                        if (!promise.BeginCompletion()) return;
                        Claimed();
                        promise.EndFaulted(new TimeoutException());
                    }, null, new TimeSpan(milliseconds * TimeSpan.TicksPerMillisecond), Timeout.InfiniteTimeSpan);
            }
            if (cancellationToken.CanBeCanceled)
                registration = cancellationToken.Register(() =>
                {
                    if (!promise.BeginCompletion()) return;
                    Claimed();
                    promise.EndCanceled(cancellationToken, null);
                });
            if (Interlocked.CompareExchange(ref settled, 1, 0) != 0) LetGo();
        }

        public static YieldAwaitable Yield() => default;

        // ----- Continuations -----

        public TaskAwaiter GetAwaiter() => new TaskAwaiter(this);

        public ConfiguredTaskAwaitable ConfigureAwait(bool continueOnCapturedContext) =>
            new ConfiguredTaskAwaitable(this, continueOnCapturedContext ? ConfigureAwaitOptions.ContinueOnCapturedContext : ConfigureAwaitOptions.None);

        /// <summary>
        /// An await of these options: ForceYielding goes on later on the pool, SuppressThrowing does not throw what the task ended
        /// with; ContinueOnCapturedContext changes nothing natively, where there is no context to return to.
        /// </summary>
        public ConfiguredTaskAwaitable ConfigureAwait(ConfigureAwaitOptions options)
        {
            if ((options & ~(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ForceYielding)) != 0)
                throw new ArgumentOutOfRangeException(nameof(options));
            return new ConfiguredTaskAwaitable(this, options);
        }

        /// <summary>Await's end with SuppressThrowing: waits where the task has not completed, and throws nothing.</summary>
        internal void AwaitedQuietly() => Completed(-1);

        /// <summary>Whether a continuation of these options runs after a task that ended so.</summary>
        static bool Runs(TaskContinuationOptions options, Task antecedent)
        {
            if (antecedent.IsCompletedSuccessfully) return (options & TaskContinuationOptions.NotOnRanToCompletion) == 0;
            if (antecedent.IsFaulted) return (options & TaskContinuationOptions.NotOnFaulted) == 0;
            return (options & TaskContinuationOptions.NotOnCanceled) == 0;
        }

        /// <summary>.NET's CreationOptionsFromContinuationOptions: the options checked, and those the continuation task is created with.</summary>
        private protected static TaskCreationOptions CreationOptionsOf(TaskContinuationOptions options)
        {
            const TaskContinuationOptions NotOnAnything = TaskContinuationOptions.NotOnCanceled | TaskContinuationOptions.NotOnFaulted | TaskContinuationOptions.NotOnRanToCompletion;
            const TaskContinuationOptions Creation = TaskContinuationOptions.PreferFairness | TaskContinuationOptions.LongRunning | TaskContinuationOptions.DenyChildAttach
                | TaskContinuationOptions.HideScheduler | TaskContinuationOptions.AttachedToParent | TaskContinuationOptions.RunContinuationsAsynchronously;
            const TaskContinuationOptions Illegal = TaskContinuationOptions.ExecuteSynchronously | TaskContinuationOptions.LongRunning;
            if ((options & Illegal) == Illegal)
                throw new ArgumentOutOfRangeException("continuationOptions", "The specified TaskContinuationOptions combined LongRunning and ExecuteSynchronously.  Synchronous continuations should not be long running.");
            if ((options & ~(Creation | NotOnAnything | TaskContinuationOptions.LazyCancellation | TaskContinuationOptions.ExecuteSynchronously)) != 0)
                throw new ArgumentOutOfRangeException("continuationOptions");
            if ((options & NotOnAnything) == NotOnAnything)
                throw new ArgumentOutOfRangeException("continuationOptions", "The specified TaskContinuationOptions excluded all continuation kinds.");
            return (TaskCreationOptions)(int)(options & Creation);
        }

        /// <summary>
        /// .NET's ContinueWithCore: the continuation task, made with the token, waits for activation; a token canceled already
        /// cancels it at once, and one canceled later cancels it then, unless LazyCancellation leaves that to when it would run
        /// (Execute finds its token canceled). Once this task completes, the registration is let go of and the continuation
        /// starts: on the pool, or here for ExecuteSynchronously; canceled where its options rule it out. The scheduler, checked
        /// by the caller, is the pool's natively.
        /// </summary>
        private protected Task ContinueWithCore(Task continuation, CancellationToken cancellationToken, TaskContinuationOptions options)
        {
            continuation._token = cancellationToken;
            continuation._status = WaitingForActivation;
            continuation._kind = ContinuationTask;
            CancellationTokenRegistration registration = default;
            if (cancellationToken.CanBeCanceled && (options & TaskContinuationOptions.LazyCancellation) == 0)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    continuation.TrySetCanceled();
                    return continuation;
                }
                registration = cancellationToken.Register(() => continuation.TrySetCanceled());
            }
            AddContinuation(() =>
            {
                // Canceled by its token already: the registration ran, and its source may have been freed since.
                if (continuation.IsCompleted) return;
                registration.Dispose();
                if (!Runs(options, this)) continuation.TrySetCanceled();
                else continuation.Execute();
            }, onPool: (options & TaskContinuationOptions.ExecuteSynchronously) == 0);
            return continuation;
        }

        private protected Task ContinuedWith(Action<Task> continuationAction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler? scheduler, bool schedulerGiven)
        {
            if (continuationAction == null) throw new ArgumentNullException(nameof(continuationAction));
            if (schedulerGiven && scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            var creationOptions = CreationOptionsOf(continuationOptions);
            return ContinueWithCore(new Task(() => continuationAction(this), default, creationOptions), cancellationToken, continuationOptions);
        }

        private protected Task ContinuedWith(Action<Task, object?> continuationAction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler? scheduler, bool schedulerGiven)
        {
            if (continuationAction == null) throw new ArgumentNullException(nameof(continuationAction));
            if (schedulerGiven && scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            var creationOptions = CreationOptionsOf(continuationOptions);
            return ContinueWithCore(new Task(s => continuationAction(this, s), state, default, creationOptions), cancellationToken, continuationOptions);
        }

        private protected Task<TResult> ContinuedWith<TResult>(Func<Task, TResult> continuationFunction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler? scheduler, bool schedulerGiven)
        {
            if (continuationFunction == null) throw new ArgumentNullException(nameof(continuationFunction));
            if (schedulerGiven && scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            var creationOptions = CreationOptionsOf(continuationOptions);
            var continuation = new Task<TResult>(() => continuationFunction(this), default, creationOptions);
            ContinueWithCore(continuation, cancellationToken, continuationOptions);
            return continuation;
        }

        private protected Task<TResult> ContinuedWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler? scheduler, bool schedulerGiven)
        {
            if (continuationFunction == null) throw new ArgumentNullException(nameof(continuationFunction));
            if (schedulerGiven && scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            var creationOptions = CreationOptionsOf(continuationOptions);
            var continuation = new Task<TResult>(s => continuationFunction(this, s), state, default, creationOptions);
            ContinueWithCore(continuation, cancellationToken, continuationOptions);
            return continuation;
        }

        // Natively the one scheduler is the pool's: a scheduler given is checked, and none made where none is given.
        public Task ContinueWith(Action<Task> continuationAction) => ContinuedWith(continuationAction, default, TaskContinuationOptions.None, null, false);

        public Task ContinueWith(Action<Task> continuationAction, CancellationToken cancellationToken) => ContinuedWith(continuationAction, cancellationToken, TaskContinuationOptions.None, null, false);

        public Task ContinueWith(Action<Task> continuationAction, TaskScheduler scheduler) => ContinuedWith(continuationAction, default, TaskContinuationOptions.None, scheduler, true);

        public Task ContinueWith(Action<Task> continuationAction, TaskContinuationOptions continuationOptions) => ContinuedWith(continuationAction, default, continuationOptions, null, false);

        public Task ContinueWith(Action<Task> continuationAction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler) =>
            ContinuedWith(continuationAction, cancellationToken, continuationOptions, scheduler, true);

        public Task ContinueWith(Action<Task, object?> continuationAction, object? state) => ContinuedWith(continuationAction, state, default, TaskContinuationOptions.None, null, false);

        public Task ContinueWith(Action<Task, object?> continuationAction, object? state, CancellationToken cancellationToken) =>
            ContinuedWith(continuationAction, state, cancellationToken, TaskContinuationOptions.None, null, false);

        public Task ContinueWith(Action<Task, object?> continuationAction, object? state, TaskScheduler scheduler) =>
            ContinuedWith(continuationAction, state, default, TaskContinuationOptions.None, scheduler, true);

        public Task ContinueWith(Action<Task, object?> continuationAction, object? state, TaskContinuationOptions continuationOptions) =>
            ContinuedWith(continuationAction, state, default, continuationOptions, null, false);

        public Task ContinueWith(Action<Task, object?> continuationAction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler) =>
            ContinuedWith(continuationAction, state, cancellationToken, continuationOptions, scheduler, true);

        public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction) =>
            ContinuedWith(continuationFunction, default, TaskContinuationOptions.None, null, false);

        public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction, CancellationToken cancellationToken) =>
            ContinuedWith(continuationFunction, cancellationToken, TaskContinuationOptions.None, null, false);

        public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction, TaskScheduler scheduler) =>
            ContinuedWith(continuationFunction, default, TaskContinuationOptions.None, scheduler, true);

        public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction, TaskContinuationOptions continuationOptions) =>
            ContinuedWith(continuationFunction, default, continuationOptions, null, false);

        public Task<TResult> ContinueWith<TResult>(Func<Task, TResult> continuationFunction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler) =>
            ContinuedWith(continuationFunction, cancellationToken, continuationOptions, scheduler, true);

        public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state) =>
            ContinuedWith(continuationFunction, state, default, TaskContinuationOptions.None, null, false);

        public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, CancellationToken cancellationToken) =>
            ContinuedWith(continuationFunction, state, cancellationToken, TaskContinuationOptions.None, null, false);

        public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, TaskScheduler scheduler) =>
            ContinuedWith(continuationFunction, state, default, TaskContinuationOptions.None, scheduler, true);

        public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, TaskContinuationOptions continuationOptions) =>
            ContinuedWith(continuationFunction, state, default, continuationOptions, null, false);

        public Task<TResult> ContinueWith<TResult>(Func<Task, object?, TResult> continuationFunction, object? state, CancellationToken cancellationToken,
            TaskContinuationOptions continuationOptions, TaskScheduler scheduler) => ContinuedWith(continuationFunction, state, cancellationToken, continuationOptions, scheduler, true);

        public static TaskFactory Factory
        {
            get
            {
                var factory = Volatile.Read(ref s_factory);
                if (factory != null) return factory;
                long outside = NativeCore.Lasting.Begin();
                var made = new TaskFactory();
                NativeCore.Lasting.End(outside);
                factory = Interlocked.CompareExchange(ref s_factory, made, null);
                if (factory == null) return made;
                Object.Free(made);
                return factory;
            }
        }

        public void Dispose() => Dispose(true);

        /// <summary>
        /// .NET's: only a completed task (InvalidOperationException), its wait handle, if made, set and closed; disposed, its
        /// AsyncWaitHandle throws, its other members as before. The completed task (CompletedTask) is not disposed, as .NET's DoNotDispose.
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (ReferenceEquals(this, Volatile.Read(ref s_completedTask))) return;
                if (!IsCompleted) throw new InvalidOperationException("A task may only be disposed if it is in a completion state (RanToCompletion, Faulted or Canceled).");
                if (Volatile.Read(ref _waitHandle) is ManualResetEvent handle)
                {
                    handle.Set();
                    handle.Close();
                }
            }
            _disposed = true;
        }
    }

    public class Task<TResult> : Task
    {
        TResult _result = default!;
        readonly Func<TResult>? _function;
        readonly Func<object?, TResult>? _functionWithState;

        internal Task(int status, TaskCreationOptions options, object? state) : base(status, options, state) { }

        public Task(Func<TResult> function) : this(function, CancellationToken.None, TaskCreationOptions.None) { }

        public Task(Func<TResult> function, CancellationToken cancellationToken) : this(function, cancellationToken, TaskCreationOptions.None) { }

        public Task(Func<TResult> function, TaskCreationOptions creationOptions) : this(function, CancellationToken.None, creationOptions) { }

        public Task(Func<TResult> function, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
            : base(cancellationToken, creationOptions, null)
        {
            _function = function ?? throw new ArgumentNullException(nameof(function));
        }

        public Task(Func<object?, TResult> function, object? state) : this(function, state, CancellationToken.None, TaskCreationOptions.None) { }

        public Task(Func<object?, TResult> function, object? state, CancellationToken cancellationToken) : this(function, state, cancellationToken, TaskCreationOptions.None) { }

        public Task(Func<object?, TResult> function, object? state, TaskCreationOptions creationOptions) : this(function, state, CancellationToken.None, creationOptions) { }

        public Task(Func<object?, TResult> function, object? state, CancellationToken cancellationToken, TaskCreationOptions creationOptions)
            : base(cancellationToken, creationOptions, state)
        {
            _functionWithState = function ?? throw new ArgumentNullException(nameof(function));
        }

        private protected override void Work() => _result = _function != null ? _function() : _functionWithState!(AsyncState);

        /// <summary>The result of a class of the core's own whose Work is its own (Stream's ReadWriteTask).</summary>
        private protected void SetWorkResult(TResult result) => _result = result;

        /// <summary>The result: waits for the task, and throws its exception in an AggregateException, or TaskCanceledException in one.</summary>
        public TResult Result
        {
            get
            {
                Wait();
                return _result;
            }
        }

        /// <summary>The result of a task that ran to completion, with no wait.</summary>
        internal TResult ResultOfCompleted => _result;

        internal bool TrySetResult(TResult result)
        {
            if (!BeginCompletion()) return false;
            _result = result;
            EndCompletion(RanToCompletion);
            return true;
        }

        /// <summary>Ran to completion with the result, its completion claimed (BeginCompletion): WhenAny's promise (FirstOf).</summary>
        internal void EndResult(TResult result)
        {
            _result = result;
            EndCompletion(RanToCompletion);
        }

        private protected override void EndAs(Task other)
        {
            if (other is Task<TResult> typed && typed.IsCompletedSuccessfully)
            {
                _result = typed._result;
                EndCompletion(RanToCompletion);
            }
            else base.EndAs(other);
        }

        /// <summary>Await's end: its result, or its exception as itself.</summary>
        internal TResult AwaitedResult()
        {
            Awaited();
            return _result;
        }

        public new TaskAwaiter<TResult> GetAwaiter() => new TaskAwaiter<TResult>(this);

        public new ConfiguredTaskAwaitable<TResult> ConfigureAwait(bool continueOnCapturedContext) =>
            new ConfiguredTaskAwaitable<TResult>(this, continueOnCapturedContext ? ConfigureAwaitOptions.ContinueOnCapturedContext : ConfigureAwaitOptions.None);

        /// <summary>Task's options but SuppressThrowing, which .NET refuses for a task with a result.</summary>
        public new ConfiguredTaskAwaitable<TResult> ConfigureAwait(ConfigureAwaitOptions options)
        {
            if ((options & ~(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.ForceYielding)) != 0)
            {
                if ((options & ~(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ForceYielding)) != 0)
                    throw new ArgumentOutOfRangeException(nameof(options));
                throw new ArgumentOutOfRangeException(nameof(options), "Task<TResult>.ConfigureAwait does not support ConfigureAwaitOptions.SuppressThrowing. To suppress throwing, instead cast the Task<TResult> to its base class Task and await that with SuppressThrowing.");
            }
            return new ConfiguredTaskAwaitable<TResult>(this, options);
        }

        // ----- WaitAsync: Task's, giving the result -----

        public new Task<TResult> WaitAsync(CancellationToken cancellationToken) => WaitedAsyncOf(uint.MaxValue, null, cancellationToken);

        public new Task<TResult> WaitAsync(TimeSpan timeout) => WaitedAsyncOf(TimerMillisecondsOf(timeout), null, default);

        public new Task<TResult> WaitAsync(TimeSpan timeout, TimeProvider timeProvider) => WaitAsync(timeout, timeProvider, default);

        public new Task<TResult> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => WaitedAsyncOf(TimerMillisecondsOf(timeout), null, cancellationToken);

        public new Task<TResult> WaitAsync(TimeSpan timeout, TimeProvider timeProvider, CancellationToken cancellationToken)
        {
            if (timeProvider == null) throw new ArgumentNullException(nameof(timeProvider));
            return WaitedAsyncOf(TimerMillisecondsOf(timeout), timeProvider, cancellationToken);
        }

        static uint TimerMillisecondsOf(TimeSpan timeout)
        {
            long milliseconds = (long)timeout.TotalMilliseconds;
            if (milliseconds < -1 || milliseconds > 0xfffffffe)
                throw new ArgumentOutOfRangeException(nameof(timeout), "The value needs to translate in milliseconds to -1 (signifying an infinite timeout), 0, or a positive integer less than or equal to the maximum allowed timer duration.");
            return unchecked((uint)milliseconds);
        }

        Task<TResult> WaitedAsyncOf(uint milliseconds, TimeProvider? timeProvider, CancellationToken cancellationToken)
        {
            if (IsCompleted || (!cancellationToken.CanBeCanceled && milliseconds == uint.MaxValue)) return this;
            if (cancellationToken.IsCancellationRequested) return FromCanceled<TResult>(cancellationToken);
            if (milliseconds == 0) return FromException<TResult>(new TimeoutException());
            var promise = new Task<TResult>(WaitingForActivation, TaskCreationOptions.None, null);
            EndsFirst(promise, milliseconds, timeProvider, cancellationToken);
            return promise;
        }

        // ----- ContinueWith of a task with a result: Task's, the continuation given this task as itself -----

        Task Continued(Action<Task<TResult>> continuationAction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler? scheduler, bool schedulerGiven)
        {
            if (continuationAction == null) throw new ArgumentNullException(nameof(continuationAction));
            return ContinuedWith(task => continuationAction(this), cancellationToken, continuationOptions, scheduler, schedulerGiven);
        }

        Task Continued(Action<Task<TResult>, object?> continuationAction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler? scheduler, bool schedulerGiven)
        {
            if (continuationAction == null) throw new ArgumentNullException(nameof(continuationAction));
            return ContinuedWith((task, s) => continuationAction(this, s), state, cancellationToken, continuationOptions, scheduler, schedulerGiven);
        }

        Task<TNewResult> Continued<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler? scheduler, bool schedulerGiven)
        {
            if (continuationFunction == null) throw new ArgumentNullException(nameof(continuationFunction));
            return ContinuedWith<TNewResult>(task => continuationFunction(this), cancellationToken, continuationOptions, scheduler, schedulerGiven);
        }

        Task<TNewResult> Continued<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, CancellationToken cancellationToken,
            TaskContinuationOptions continuationOptions, TaskScheduler? scheduler, bool schedulerGiven)
        {
            if (continuationFunction == null) throw new ArgumentNullException(nameof(continuationFunction));
            return ContinuedWith<TNewResult>((task, s) => continuationFunction(this, s), state, cancellationToken, continuationOptions, scheduler, schedulerGiven);
        }

        public Task ContinueWith(Action<Task<TResult>> continuationAction) => Continued(continuationAction, default, TaskContinuationOptions.None, null, false);

        public Task ContinueWith(Action<Task<TResult>> continuationAction, CancellationToken cancellationToken) => Continued(continuationAction, cancellationToken, TaskContinuationOptions.None, null, false);

        public Task ContinueWith(Action<Task<TResult>> continuationAction, TaskScheduler scheduler) => Continued(continuationAction, default, TaskContinuationOptions.None, scheduler, true);

        public Task ContinueWith(Action<Task<TResult>> continuationAction, TaskContinuationOptions continuationOptions) => Continued(continuationAction, default, continuationOptions, null, false);

        public Task ContinueWith(Action<Task<TResult>> continuationAction, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler) =>
            Continued(continuationAction, cancellationToken, continuationOptions, scheduler, true);

        public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state) => Continued(continuationAction, state, default, TaskContinuationOptions.None, null, false);

        public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state, CancellationToken cancellationToken) =>
            Continued(continuationAction, state, cancellationToken, TaskContinuationOptions.None, null, false);

        public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state, TaskScheduler scheduler) =>
            Continued(continuationAction, state, default, TaskContinuationOptions.None, scheduler, true);

        public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state, TaskContinuationOptions continuationOptions) =>
            Continued(continuationAction, state, default, continuationOptions, null, false);

        public Task ContinueWith(Action<Task<TResult>, object?> continuationAction, object? state, CancellationToken cancellationToken, TaskContinuationOptions continuationOptions, TaskScheduler scheduler) =>
            Continued(continuationAction, state, cancellationToken, continuationOptions, scheduler, true);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction) =>
            Continued(continuationFunction, default, TaskContinuationOptions.None, null, false);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, CancellationToken cancellationToken) =>
            Continued(continuationFunction, cancellationToken, TaskContinuationOptions.None, null, false);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, TaskScheduler scheduler) =>
            Continued(continuationFunction, default, TaskContinuationOptions.None, scheduler, true);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, TaskContinuationOptions continuationOptions) =>
            Continued(continuationFunction, default, continuationOptions, null, false);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, TNewResult> continuationFunction, CancellationToken cancellationToken,
            TaskContinuationOptions continuationOptions, TaskScheduler scheduler) => Continued(continuationFunction, cancellationToken, continuationOptions, scheduler, true);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state) =>
            Continued(continuationFunction, state, default, TaskContinuationOptions.None, null, false);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, CancellationToken cancellationToken) =>
            Continued(continuationFunction, state, cancellationToken, TaskContinuationOptions.None, null, false);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, TaskScheduler scheduler) =>
            Continued(continuationFunction, state, default, TaskContinuationOptions.None, scheduler, true);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, TaskContinuationOptions continuationOptions) =>
            Continued(continuationFunction, state, default, continuationOptions, null, false);

        public Task<TNewResult> ContinueWith<TNewResult>(Func<Task<TResult>, object?, TNewResult> continuationFunction, object? state, CancellationToken cancellationToken,
            TaskContinuationOptions continuationOptions, TaskScheduler scheduler) => Continued(continuationFunction, state, cancellationToken, continuationOptions, scheduler, true);
    }

    /// <summary>A task that its owner completes, once: with a result, an exception, or canceled.</summary>
    public class TaskCompletionSource<TResult>
    {
        readonly Task<TResult> _task;

        public TaskCompletionSource() : this(null, TaskCreationOptions.None) { }

        public TaskCompletionSource(TaskCreationOptions creationOptions) : this(null, creationOptions) { }

        public TaskCompletionSource(object? state) : this(state, TaskCreationOptions.None) { }

        public TaskCompletionSource(object? state, TaskCreationOptions creationOptions) { _task = new Task<TResult>(System.Threading.Tasks.Task.WaitingForActivation, creationOptions, state); }

        public Task<TResult> Task => _task;

        const string Done = "An attempt was made to transition a task to a final state when it had already completed.";

        public void SetResult(TResult result)
        {
            if (!_task.TrySetResult(result)) throw new InvalidOperationException(Done);
        }

        public bool TrySetResult(TResult result) => _task.TrySetResult(result);

        public void SetException(Exception exception)
        {
            if (!TrySetException(exception)) throw new InvalidOperationException(Done);
        }

        public bool TrySetException(Exception exception)
        {
            if (exception == null) throw new ArgumentNullException(nameof(exception));
            return _task.TrySetException(exception);
        }

        public void SetCanceled()
        {
            if (!_task.TrySetCanceled()) throw new InvalidOperationException(Done);
        }

        public void SetCanceled(CancellationToken cancellationToken)
        {
            if (!_task.TrySetCanceled(cancellationToken, null)) throw new InvalidOperationException(Done);
        }

        public bool TrySetCanceled() => _task.TrySetCanceled();

        public bool TrySetCanceled(CancellationToken cancellationToken) => _task.TrySetCanceled(cancellationToken, null);
    }

    /// <summary>A task that its owner completes, without a result.</summary>
    public class TaskCompletionSource
    {
        readonly Task _task;

        public TaskCompletionSource() : this(null, TaskCreationOptions.None) { }

        public TaskCompletionSource(TaskCreationOptions creationOptions) : this(null, creationOptions) { }

        public TaskCompletionSource(object? state) : this(state, TaskCreationOptions.None) { }

        public TaskCompletionSource(object? state, TaskCreationOptions creationOptions) { _task = new Task(System.Threading.Tasks.Task.WaitingForActivation, creationOptions, state); }

        public Task Task => _task;

        const string Done = "An attempt was made to transition a task to a final state when it had already completed.";

        public void SetResult()
        {
            if (!_task.TrySetCompleted()) throw new InvalidOperationException(Done);
        }

        public bool TrySetResult() => _task.TrySetCompleted();

        public void SetException(Exception exception)
        {
            if (!TrySetException(exception)) throw new InvalidOperationException(Done);
        }

        public bool TrySetException(Exception exception)
        {
            if (exception == null) throw new ArgumentNullException(nameof(exception));
            return _task.TrySetException(exception);
        }

        public void SetCanceled()
        {
            if (!_task.TrySetCanceled()) throw new InvalidOperationException(Done);
        }

        public bool TrySetCanceled() => _task.TrySetCanceled();

        public void SetCanceled(CancellationToken cancellationToken)
        {
            if (!_task.TrySetCanceled(cancellationToken, null)) throw new InvalidOperationException(Done);
        }

        public bool TrySetCanceled(CancellationToken cancellationToken) => _task.TrySetCanceled(cancellationToken, null);
    }

    /// <summary>Task.Factory: StartNew, as Task.Run with the options given.</summary>
    public class TaskFactory
    {
        public Task StartNew(Action action) => StartNew(action, CancellationToken.None, TaskCreationOptions.None);

        public Task StartNew(Action action, CancellationToken cancellationToken) => StartNew(action, cancellationToken, TaskCreationOptions.None);

        public Task StartNew(Action action, TaskCreationOptions creationOptions) => StartNew(action, CancellationToken.None, creationOptions);

        public Task StartNew(Action action, CancellationToken cancellationToken, TaskCreationOptions creationOptions, TaskScheduler? scheduler = null)
        {
            var task = new Task(action, default, creationOptions);
            task.QueuedWith(cancellationToken);
            task.Start();
            return task;
        }

        public Task StartNew(Action<object?> action, object? state)
        {
            var task = new Task(action, state, CancellationToken.None, TaskCreationOptions.None);
            task.Start();
            return task;
        }

        public Task<TResult> StartNew<TResult>(Func<TResult> function) => StartNew(function, CancellationToken.None, TaskCreationOptions.None);

        public Task<TResult> StartNew<TResult>(Func<TResult> function, TaskCreationOptions creationOptions) => StartNew(function, CancellationToken.None, creationOptions);

        public Task<TResult> StartNew<TResult>(Func<TResult> function, CancellationToken cancellationToken, TaskCreationOptions creationOptions, TaskScheduler? scheduler = null)
        {
            var task = new Task<TResult>(function, default, creationOptions);
            task.QueuedWith(cancellationToken);
            task.Start();
            return task;
        }
    }

    /// <summary>The pool's scheduler, the only one natively: Current and Default.</summary>
    public class TaskScheduler
    {
        static TaskScheduler? s_default;

        public static TaskScheduler Default
        {
            get
            {
                var scheduler = Volatile.Read(ref s_default);
                if (scheduler != null) return scheduler;
                long outside = NativeCore.Lasting.Begin();
                var made = new TaskScheduler();
                NativeCore.Lasting.End(outside);
                scheduler = Interlocked.CompareExchange(ref s_default, made, null);
                if (scheduler == null) return made;
                Object.Free(made);
                return scheduler;
            }
        }

        public static TaskScheduler Current => Default;

        public virtual int MaximumConcurrencyLevel => int.MaxValue;
    }

    /// <summary>
    /// Task.Delay's timer and its cancellation, each holding the promise: whichever ends the delay first takes the task,
    /// so that the other finds none, and the promise is freed when both let go. A registration is let go before the task
    /// completes, while its source is surely alive.
    /// </summary>
    sealed class DelayPromise
    {
        Task? _task;
        CancellationTokenRegistration _registration;
        CancellationToken _token;
        // The core timer's number (Timers.After), 0 until it is made.
        long _due;
        // The registration's and the timer's: each lets go of its own once it has run or been taken back.
        int _holds = 2;

        public DelayPromise(Task task, int millisecondsDelay, CancellationToken cancellationToken)
        {
            _task = task;
            _token = cancellationToken;
            if (cancellationToken.CanBeCanceled) _registration = cancellationToken.Register(Canceled);
            else Release();
            if (millisecondsDelay > 0) Volatile.Write(ref _due, NativeCore.Timers.After(millisecondsDelay, Elapsed));
            else Release();
        }

        /// <summary>
        /// The time passed: the registration taken back before the task completes (it lets the awaiter go on, which may free the
        /// source), its hold let go of where it will not run (TO-DO "Native C#: Task.WaitAsync's Crash and Leak": a delay with a
        /// token was never freed once it elapsed).
        /// </summary>
        void Elapsed()
        {
            if (Interlocked.Exchange(ref _task, null) is { } task)
            {
                if (_registration.Unregister()) Release();
                task.TrySetCompleted();
            }
            Release();
        }

        /// <summary>The token canceled it: the timer taken back where it has not run, as .NET disposes its timer, and its hold let go of.</summary>
        void Canceled()
        {
            if (Interlocked.Exchange(ref _task, null) is { } task)
            {
                long due = Volatile.Read(ref _due);
                if (due != 0 && NativeCore.Timers.Cancel(due)) Release();
                task.TrySetCanceled(_token, null);
            }
            Release();
        }

        void Release()
        {
            if (Interlocked.Decrement(ref _holds) == 0) Object.Free(this);
        }
    }

    public class TaskCanceledException : OperationCanceledException
    {
        readonly Task? _task;

        public TaskCanceledException() : base("A task was canceled.") { }
        public TaskCanceledException(string? message) : base(message) { }
        public TaskCanceledException(string? message, Exception? innerException) : base(message, innerException) { }
        public TaskCanceledException(Task? task) : base("A task was canceled.", task != null ? task.CanceledToken : default) { _task = task; }

        public Task? Task => _task;
    }

    public class ParallelOptions
    {
        public CancellationToken CancellationToken { get; set; }

        int _maxDegreeOfParallelism = -1;

        public int MaxDegreeOfParallelism
        {
            get => _maxDegreeOfParallelism;
            set
            {
                if (value == 0 || value < -1) throw new ArgumentOutOfRangeException("MaxDegreeOfParallelism");
                _maxDegreeOfParallelism = value;
            }
        }
    }

    public readonly struct ParallelLoopResult
    {
        readonly bool _completed;

        internal ParallelLoopResult(bool completed) { _completed = completed; }

        public bool IsCompleted => _completed;

        public long? LowestBreakIteration => null;
    }

    /// <summary>
    /// Parallel's loops on the pool: as many workers as processors (or MaxDegreeOfParallelism), the calling thread one of
    /// them, each taking the next iteration until none is left or one failed; the exceptions in one AggregateException, as
    /// .NET's.
    /// </summary>
    public static class Parallel
    {
        public static ParallelLoopResult For(int fromInclusive, int toExclusive, Action<int> body) => For(fromInclusive, toExclusive, new ParallelOptions(), body);

        public static ParallelLoopResult For(int fromInclusive, int toExclusive, ParallelOptions parallelOptions, Action<int> body)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            if (parallelOptions == null) throw new ArgumentNullException(nameof(parallelOptions));
            if (fromInclusive >= toExclusive) return new ParallelLoopResult(true);
            var next = new long[] { fromInclusive };
            Loop(toExclusive - (long)fromInclusive, parallelOptions, () =>
            {
                var index = Interlocked.Increment(ref next[0]) - 1;
                if (index >= toExclusive) return false;
                body((int)index);
                return true;
            });
            return new ParallelLoopResult(true);
        }

        public static ParallelLoopResult ForEach<TSource>(IEnumerable<TSource> source, Action<TSource> body) => ForEach(source, new ParallelOptions(), body);

        public static ParallelLoopResult ForEach<TSource>(IEnumerable<TSource> source, ParallelOptions parallelOptions, Action<TSource> body)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (body == null) throw new ArgumentNullException(nameof(body));
            var items = NativeCore.StaticEnumerableMembers.ToArray(source);
            For(0, items.Length, parallelOptions, i => body(items[i]));
            return new ParallelLoopResult(true);
        }

        public static void Invoke(params Action[] actions)
        {
            if (actions == null) throw new ArgumentNullException(nameof(actions));
            For(0, actions.Length, i => actions[i]());
        }

        /// <summary>Workers that each run step until it gives false or a worker failed; the failures, aggregated, after all end.</summary>
        static void Loop(long count, ParallelOptions options, Func<bool> step)
        {
            var workers = Environment.ProcessorCount;
            if (options.MaxDegreeOfParallelism > 0 && options.MaxDegreeOfParallelism < workers) workers = options.MaxDegreeOfParallelism;
            if (count < workers) workers = (int)count;
            var failed = new List<Exception>();
            var gate = new NativeCore.SystemLock();
            var stop = new int[1];
            Action work = () =>
            {
                try
                {
                    while (Volatile.Read(ref stop[0]) == 0 && !options.CancellationToken.IsCancellationRequested && step()) { }
                }
                catch (Exception e)
                {
                    Volatile.Write(ref stop[0], 1);
                    gate.Enter();
                    failed.Add(NativeCore.ExceptionLifetime.Keep(e));
                    gate.Exit();
                }
            };
            var helpers = new Task[workers - 1];
            for (int i = 0; i < helpers.Length; i++) helpers[i] = Task.Run(work);
            work();
            foreach (var helper in helpers) helper.Wait();
            Object.Free(gate);
            var exceptions = failed.ToArray();
            Object.Free(failed);
            if (exceptions.Length > 0)
            {
                foreach (var exception in exceptions) NativeCore.ExceptionLifetime.Unkept(exception, release: false);
                throw new AggregateException(exceptions);
            }
            options.CancellationToken.ThrowIfCancellationRequested();
        }
    }
}

namespace System.Runtime.CompilerServices
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using System.Threading.Tasks;

    public readonly struct TaskAwaiter : ICriticalNotifyCompletion
    {
        readonly Task _task;

        internal TaskAwaiter(Task task) { _task = task; }

        public bool IsCompleted => _task.IsCompleted;

        public void OnCompleted(Action continuation) => System.Threading.SynchronizationContext.ContinueTask(_task, continuation, continueOnCapturedContext: true);

        public void UnsafeOnCompleted(Action continuation) => System.Threading.SynchronizationContext.ContinueTask(_task, continuation, continueOnCapturedContext: true);

        public void GetResult() => _task.Awaited();
    }

    public readonly struct TaskAwaiter<TResult> : ICriticalNotifyCompletion
    {
        readonly Task<TResult> _task;

        internal TaskAwaiter(Task<TResult> task) { _task = task; }

        public bool IsCompleted => _task.IsCompleted;

        public void OnCompleted(Action continuation) => System.Threading.SynchronizationContext.ContinueTask(_task, continuation, continueOnCapturedContext: true);

        public void UnsafeOnCompleted(Action continuation) => System.Threading.SynchronizationContext.ContinueTask(_task, continuation, continueOnCapturedContext: true);

        public TResult GetResult() => _task.AwaitedResult();
    }

    /// <summary>
    /// ConfigureAwait's: natively there is no context to return to, so it awaits as the task does, but for its options:
    /// ForceYielding, which goes on later on the pool even where the task completed, and SuppressThrowing, which throws nothing.
    /// </summary>
    public readonly struct ConfiguredTaskAwaitable
    {
        readonly Task _task;
        readonly ConfigureAwaitOptions _options;

        internal ConfiguredTaskAwaitable(Task task, ConfigureAwaitOptions options)
        {
            _task = task;
            _options = options;
        }

        public ConfiguredTaskAwaiter GetAwaiter() => new ConfiguredTaskAwaiter(_task, _options);

        public readonly struct ConfiguredTaskAwaiter : ICriticalNotifyCompletion
        {
            readonly Task _task;
            readonly ConfigureAwaitOptions _options;

            internal ConfiguredTaskAwaiter(Task task, ConfigureAwaitOptions options)
            {
                _task = task;
                _options = options;
            }

            public bool IsCompleted => (_options & ConfigureAwaitOptions.ForceYielding) == 0 && _task.IsCompleted;

            public void OnCompleted(Action continuation) => Continue(_task, _options, continuation);

            public void UnsafeOnCompleted(Action continuation) => Continue(_task, _options, continuation);

            /// <summary>What goes on after the task: capturing SynchronizationContext.Current when ContinueOnCapturedContext is set, else on the pool.</summary>
            internal static void Continue(Task task, ConfigureAwaitOptions options, Action continuation)
            {
                bool capture = (options & ConfigureAwaitOptions.ContinueOnCapturedContext) != 0;
                if ((options & ConfigureAwaitOptions.ForceYielding) != 0 && task.IsCompleted)
                    System.Threading.SynchronizationContext.Dispatch(continuation, capture);
                else
                    System.Threading.SynchronizationContext.ContinueTask(task, continuation, capture);
            }

            public void GetResult()
            {
                if ((_options & ConfigureAwaitOptions.SuppressThrowing) != 0) _task.AwaitedQuietly();
                else _task.Awaited();
            }
        }
    }

    public readonly struct ConfiguredTaskAwaitable<TResult>
    {
        readonly Task<TResult> _task;
        readonly ConfigureAwaitOptions _options;

        internal ConfiguredTaskAwaitable(Task<TResult> task, ConfigureAwaitOptions options)
        {
            _task = task;
            _options = options;
        }

        public ConfiguredTaskAwaiter GetAwaiter() => new ConfiguredTaskAwaiter(_task, _options);

        public readonly struct ConfiguredTaskAwaiter : ICriticalNotifyCompletion
        {
            readonly Task<TResult> _task;
            readonly ConfigureAwaitOptions _options;

            internal ConfiguredTaskAwaiter(Task<TResult> task, ConfigureAwaitOptions options)
            {
                _task = task;
                _options = options;
            }

            public bool IsCompleted => (_options & ConfigureAwaitOptions.ForceYielding) == 0 && _task.IsCompleted;

            public void OnCompleted(Action continuation) => ConfiguredTaskAwaitable.ConfiguredTaskAwaiter.Continue(_task, _options, continuation);

            public void UnsafeOnCompleted(Action continuation) => ConfiguredTaskAwaitable.ConfiguredTaskAwaiter.Continue(_task, _options, continuation);

            public TResult GetResult() => _task.AwaitedResult();
        }
    }

    /// <summary>Task.Yield(): an await that always lets the method go on later, on the pool.</summary>
    public readonly struct YieldAwaitable
    {
        public YieldAwaiter GetAwaiter() => default;

        public readonly struct YieldAwaiter : ICriticalNotifyCompletion
        {
            public bool IsCompleted => false;

            public void OnCompleted(Action continuation) => System.Threading.SynchronizationContext.Dispatch(continuation, continueOnCapturedContext: true);

            public void UnsafeOnCompleted(Action continuation) => System.Threading.SynchronizationContext.Dispatch(continuation, continueOnCapturedContext: true);

            public void GetResult() { }
        }
    }
}
