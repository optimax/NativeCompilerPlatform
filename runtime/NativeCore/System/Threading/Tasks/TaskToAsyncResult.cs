// .NET 8's TaskToAsyncResult in the native core (TO-DO "Native C#: Stream's Remaining Members"): a task as the IAsyncResult
// of a Begin method and back, as .NET's FileStream, DeflateStream, GZipStream and ZLibStream make their BeginRead and
// BeginWrite of ReadAsync and WriteAsync; with .NET's checks and messages, measured on the CLR. The IAsyncResult is counted
// ([NativeCore.Counted], Counted.cs), so it is freed with its last reference, as a task is, and End leaves it whole, as .NET's:
// a second End gives the result again, and AsyncState and the wait handle answer after End (TO-DO "Native C#: The IAsyncResult
// of Streams' Begin and End Freed").
#nullable enable

namespace System.Threading.Tasks
{
    /// <summary>
    /// .NET's: Begin wraps a task with the Begin method's state and callback, the callback run at once where the task has completed
    /// (CompletedSynchronously), else when it completes, on a thread of the pool; End waits for the task and throws its exception as
    /// itself; an IAsyncResult it did not make is ArgumentException.
    /// </summary>
    public static class TaskToAsyncResult
    {
        public static IAsyncResult Begin(Task task, AsyncCallback? callback, object? state)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            return new TaskAsyncResult(task, state, callback);
        }

        public static void End(IAsyncResult asyncResult) => Unwrap(asyncResult).GetAwaiter().GetResult();

        public static TResult End<TResult>(IAsyncResult asyncResult) => Unwrap<TResult>(asyncResult).GetAwaiter().GetResult();

        public static Task Unwrap(IAsyncResult asyncResult)
        {
            if (asyncResult == null) throw new ArgumentNullException(nameof(asyncResult));
            var wrapped = asyncResult as TaskAsyncResult;
            if (wrapped == null) throw new ArgumentException("Value does not fall within the expected range.", nameof(asyncResult));
            return wrapped.Wrapped;
        }

        public static Task<TResult> Unwrap<TResult>(IAsyncResult asyncResult)
        {
            if (asyncResult == null) throw new ArgumentNullException(nameof(asyncResult));
            var wrapped = asyncResult as TaskAsyncResult;
            var task = wrapped == null ? null : wrapped.Wrapped as Task<TResult>;
            if (task == null) throw new ArgumentException("Value does not fall within the expected range.", nameof(asyncResult));
            return task;
        }

        /// <summary>
        /// .NET's TaskAsyncResult: the task, the state, and the callback until it has run, let go then, so that a callback that
        /// refers to its IAsyncResult does not keep it alive. Counted, freed with its last reference.
        /// </summary>
        [NativeCore.Counted]
        sealed class TaskAsyncResult : IAsyncResult
        {
            internal readonly Task Wrapped;
            readonly object? _state;
            readonly bool _completedSynchronously;
            AsyncCallback? _callback;

            internal TaskAsyncResult(Task task, object? state, AsyncCallback? callback)
            {
                Wrapped = task;
                _state = state;
                if (task.IsCompleted)
                {
                    _completedSynchronously = true;
                    if (callback != null) callback(this);
                }
                else if (callback != null)
                {
                    _callback = callback;
                    task.AddContinuation(InvokeCallback, onPool: true);
                }
            }

            void InvokeCallback()
            {
                var callback = _callback!;
                _callback = null;
                callback(this);
            }

            public object? AsyncState => _state;

            public bool CompletedSynchronously => _completedSynchronously;

            public bool IsCompleted => Wrapped.IsCompleted;

            public WaitHandle AsyncWaitHandle => ((IAsyncResult)Wrapped).AsyncWaitHandle;
        }
    }
}
