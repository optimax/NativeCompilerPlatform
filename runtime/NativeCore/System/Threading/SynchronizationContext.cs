// System.Threading.SynchronizationContext and SendOrPostCallback (Documents/architecture/gui-framework-v1.md, Prereq P3).
// Provides per-thread synchronization context capture for await continuations so UI frameworks (such as Native.UI.Windows)
// resume async handlers on the UI thread unless ConfigureAwait(false) is specified.
#nullable enable

namespace System.Threading
{
    public delegate void SendOrPostCallback(object? state);

    public class SynchronizationContext
    {
        [ThreadStatic] static SynchronizationContext? t_current;

        public SynchronizationContext() { }

        public static SynchronizationContext? Current => t_current;

        public static void SetSynchronizationContext(SynchronizationContext? syncContext)
        {
            t_current = syncContext;
        }

        public virtual void Post(SendOrPostCallback d, object? state)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            NativeCore.Pool.Queue(() => d(state));
        }

        public virtual void Send(SendOrPostCallback d, object? state)
        {
            if (d == null) throw new ArgumentNullException(nameof(d));
            d(state);
        }

        public virtual void OperationStarted() { }

        public virtual void OperationCompleted() { }

        public virtual SynchronizationContext CreateCopy() => new SynchronizationContext();

        /// <summary>
        /// Schedules a task continuation, capturing SynchronizationContext.Current when requested and a custom context is
        /// installed on the calling thread. When no custom context is active, queues directly on the thread pool.
        /// </summary>
        internal static void ContinueTask(Tasks.Task task, Action continuation, bool continueOnCapturedContext)
        {
            if (continueOnCapturedContext)
            {
                var ctx = t_current;
                if (ctx != null && ctx.GetType() != typeof(SynchronizationContext))
                {
                    task.AddContinuation(() => ctx.Post(InvokeAction, continuation), onPool: false);
                    return;
                }
            }
            task.AddContinuation(continuation, onPool: true);
        }

        /// <summary>
        /// Dispatches a continuation asynchronously via SynchronizationContext.Current when requested and a custom context
        /// is active, otherwise onto the thread pool (used by Task.Yield, ForceYielding, and completed ValueTasks).
        /// </summary>
        internal static void Dispatch(Action continuation, bool continueOnCapturedContext)
        {
            if (continueOnCapturedContext)
            {
                var ctx = t_current;
                if (ctx != null && ctx.GetType() != typeof(SynchronizationContext))
                {
                    ctx.Post(InvokeAction, continuation);
                    return;
                }
            }
            NativeCore.Pool.Queue(continuation);
        }

        static void InvokeAction(object? state) => ((Action)state!)();
    }
}
