// What the C# frontend's async methods call (TO-DO "Async and Await", step 4; Documents/architecture/threads-and-async-v1-
// draft.md, section 5): the task an async method gives its caller, made before its body runs and completed when the
// body ends, with its result, or faulted with the exception that escaped it; an async void method's exception is
// unhandled, as .NET's, and ends the process; async Main's task waited for, its result the program's.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Threading.Tasks;
    static class AsyncMethods
    {
        public static Task Started() => new Task(Task.WaitingForActivation, TaskCreationOptions.None, null);

        public static Task<T> StartedOf<T>() => new Task<T>(Task.WaitingForActivation, TaskCreationOptions.None, null);

        public static void Completed(Task task) => task.TrySetCompleted();

        public static void CompletedWith<T>(Task<T> task, T result) => task.TrySetResult(result);

        public static void Faulted(Task task, Exception exception)
        {
            // An OperationCanceledException cancels the task with its token, kept for await to throw again, as .NET's AsyncTaskMethodBuilder.SetException.
            if (exception is OperationCanceledException canceled) task.TrySetCanceled(canceled.CancellationToken, canceled);
            else task.TrySetException(exception);
        }

#if UNIX
        public static void Unhandled(Exception exception) => LibSystem.ExitProcess(Startup.Unhandled(exception));
#else
        public static void Unhandled(Exception exception) => Kernel32.ExitProcess(unchecked((uint)Startup.Unhandled(exception)));
#endif

        /// <summary>async Main's task: waited for, its exception thrown as itself, as .NET's entry does.</summary>
        public static void Ended(Task task) => task.Awaited();

        public static int EndedWith(Task<int> task) => task.AwaitedResult();

        /// <summary>An async method that gives a ValueTask (TO-DO "Async and Await II"): its task, as a ValueTask.</summary>
        public static ValueTask Valued(Task task) => new ValueTask(task);

        public static ValueTask<T> ValuedOf<T>(Task<T> task) => new ValueTask<T>(task);

        /// <summary>An async iterator's MoveNextAsync once it has ended, and its DisposeAsync once there is nothing to dispose of.</summary>
        public static ValueTask<bool> NoMore() => new ValueTask<bool>(false);

        public static ValueTask Done() => default;
    }
}
