// ValueTask and ValueTask<TResult> (TO-DO "Async and Await II"), as .NET's: a task, or where the work completed at once, no
// task (and ValueTask<TResult>'s result itself); natively over the core's Task, without IValueTaskSource. Awaiting one awaits
// its task, or completes at once. Their builders, which C# requires of a task-like type, are extern: the frontend lowers async
// methods itself (NativeCore.AsyncMethods), and nothing calls them. IAsyncDisposable, IAsyncEnumerable<T> and IAsyncEnumerator<T>, which await using and
// await foreach take.
#nullable enable

namespace System.Threading.Tasks
{
    using System.Runtime.CompilerServices;

    [AsyncMethodBuilder(typeof(AsyncValueTaskMethodBuilder))]
    public readonly struct ValueTask : IEquatable<ValueTask>
    {
        readonly Task? _task;

        public ValueTask(Task task) { _task = task ?? throw new ArgumentNullException(nameof(task)); }

        /// <summary>A ValueTask that has completed: no task.</summary>
        public static ValueTask CompletedTask => default;

        public static ValueTask FromException(Exception exception) => new ValueTask(Task.FromException(exception));

        public static ValueTask<TResult> FromException<TResult>(Exception exception) => new ValueTask<TResult>(Task.FromException<TResult>(exception));

        public static ValueTask FromCanceled(CancellationToken cancellationToken) => new ValueTask(Task.FromCanceled(cancellationToken));

        public static ValueTask<TResult> FromCanceled<TResult>(CancellationToken cancellationToken) => new ValueTask<TResult>(Task.FromCanceled<TResult>(cancellationToken));

        public static ValueTask<TResult> FromResult<TResult>(TResult result) => new ValueTask<TResult>(result);

        public bool IsCompleted => _task == null || _task.IsCompleted;

        public bool IsCompletedSuccessfully => _task == null || _task.IsCompletedSuccessfully;

        public bool IsFaulted => _task != null && _task.IsFaulted;

        public bool IsCanceled => _task != null && _task.IsCanceled;

        /// <summary>Its task, or for one that completed at once, Task.CompletedTask.</summary>
        public Task AsTask() => _task ?? Task.CompletedTask;

        public ValueTask Preserve() => this;

        public ValueTaskAwaiter GetAwaiter() => new ValueTaskAwaiter(_task);

        public ConfiguredValueTaskAwaitable ConfigureAwait(bool continueOnCapturedContext) => new ConfiguredValueTaskAwaitable(_task, continueOnCapturedContext);

        public bool Equals(ValueTask other) => _task == other._task;

        public override bool Equals(object? obj) => obj is ValueTask other && Equals(other);

        public override int GetHashCode() => _task == null ? 0 : _task.GetHashCode();

        public static bool operator ==(ValueTask left, ValueTask right) => left.Equals(right);

        public static bool operator !=(ValueTask left, ValueTask right) => !left.Equals(right);
    }

    [AsyncMethodBuilder(typeof(AsyncValueTaskMethodBuilder<>))]
    public readonly struct ValueTask<TResult> : IEquatable<ValueTask<TResult>>
    {
        readonly Task<TResult>? _task;
        readonly TResult _result;

        public ValueTask(TResult result)
        {
            _task = null;
            _result = result;
        }

        public ValueTask(Task<TResult> task)
        {
            _task = task ?? throw new ArgumentNullException(nameof(task));
            _result = default!;
        }

        public bool IsCompleted => _task == null || _task.IsCompleted;

        public bool IsCompletedSuccessfully => _task == null || _task.IsCompletedSuccessfully;

        public bool IsFaulted => _task != null && _task.IsFaulted;

        public bool IsCanceled => _task != null && _task.IsCanceled;

        /// <summary>The result: its own, or its task's, waited for.</summary>
        public TResult Result => _task == null ? _result : _task.Result;

        /// <summary>Its task, or for one that completed at once, a task of its result.</summary>
        public Task<TResult> AsTask() => _task ?? Task.FromResult(_result);

        public ValueTask<TResult> Preserve() => this;

        public ValueTaskAwaiter<TResult> GetAwaiter() => new ValueTaskAwaiter<TResult>(_task, _result);

        public ConfiguredValueTaskAwaitable<TResult> ConfigureAwait(bool continueOnCapturedContext) => new ConfiguredValueTaskAwaitable<TResult>(_task, _result, continueOnCapturedContext);

        public bool Equals(ValueTask<TResult> other) =>
            _task != null || other._task != null ? _task == other._task : System.Collections.Generic.EqualityComparer<TResult>.Default.Equals(_result, other._result);

        public override bool Equals(object? obj) => obj is ValueTask<TResult> other && Equals(other);

        public override int GetHashCode() => _task != null ? _task.GetHashCode() : _result == null ? 0 : _result.GetHashCode();

        /// <summary>The result's text where it completed successfully, else empty, as .NET's.</summary>
        public override string? ToString() => IsCompletedSuccessfully ? Result?.ToString() ?? "" : "";

        public static bool operator ==(ValueTask<TResult> left, ValueTask<TResult> right) => left.Equals(right);

        public static bool operator !=(ValueTask<TResult> left, ValueTask<TResult> right) => !left.Equals(right);
    }
}

namespace System.Runtime.CompilerServices
{
    using System.Threading.Tasks;

    /// <summary>The builder C# names for an async method that gives a ValueTask; natively nothing calls it.</summary>
    public struct AsyncValueTaskMethodBuilder
    {
        public static extern AsyncValueTaskMethodBuilder Create();

        public extern ValueTask Task { get; }

        public extern void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine;

        public extern void SetStateMachine(IAsyncStateMachine stateMachine);

        public extern void SetResult();

        public extern void SetException(Exception exception);

        public extern void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion where TStateMachine : IAsyncStateMachine;

        public extern void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion where TStateMachine : IAsyncStateMachine;
    }

    /// <summary>The builder C# names for an async method that gives a ValueTask&lt;TResult&gt;; natively nothing calls it.</summary>
    public struct AsyncValueTaskMethodBuilder<TResult>
    {
        public static extern AsyncValueTaskMethodBuilder<TResult> Create();

        public extern ValueTask<TResult> Task { get; }

        public extern void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine;

        public extern void SetStateMachine(IAsyncStateMachine stateMachine);

        public extern void SetResult(TResult result);

        public extern void SetException(Exception exception);

        public extern void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : INotifyCompletion where TStateMachine : IAsyncStateMachine;

        public extern void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
            where TAwaiter : ICriticalNotifyCompletion where TStateMachine : IAsyncStateMachine;
    }

    /// <summary>A ValueTask's awaiter: its task's, or one that has completed.</summary>
    public readonly struct ValueTaskAwaiter : ICriticalNotifyCompletion
    {
        readonly Task? _task;

        internal ValueTaskAwaiter(Task? task) { _task = task; }

        public bool IsCompleted => _task == null || _task.IsCompleted;

        public void OnCompleted(Action continuation)
        {
            if (_task == null) System.Threading.SynchronizationContext.Dispatch(continuation, continueOnCapturedContext: true);
            else System.Threading.SynchronizationContext.ContinueTask(_task, continuation, continueOnCapturedContext: true);
        }

        public void UnsafeOnCompleted(Action continuation) => OnCompleted(continuation);

        public void GetResult() => _task?.Awaited();
    }

    public readonly struct ValueTaskAwaiter<TResult> : ICriticalNotifyCompletion
    {
        readonly Task<TResult>? _task;
        readonly TResult _result;

        internal ValueTaskAwaiter(Task<TResult>? task, TResult result)
        {
            _task = task;
            _result = result;
        }

        public bool IsCompleted => _task == null || _task.IsCompleted;

        public void OnCompleted(Action continuation)
        {
            if (_task == null) System.Threading.SynchronizationContext.Dispatch(continuation, continueOnCapturedContext: true);
            else System.Threading.SynchronizationContext.ContinueTask(_task, continuation, continueOnCapturedContext: true);
        }

        public void UnsafeOnCompleted(Action continuation) => OnCompleted(continuation);

        public TResult GetResult() => _task == null ? _result : _task.AwaitedResult();
    }

    /// <summary>ConfigureAwait for ValueTask: captures SynchronizationContext.Current when requested.</summary>
    public readonly struct ConfiguredValueTaskAwaitable
    {
        readonly Task? _task;
        readonly bool _continueOnCapturedContext;

        internal ConfiguredValueTaskAwaitable(Task? task, bool continueOnCapturedContext)
        {
            _task = task;
            _continueOnCapturedContext = continueOnCapturedContext;
        }

        public ConfiguredValueTaskAwaiter GetAwaiter() => new ConfiguredValueTaskAwaiter(_task, _continueOnCapturedContext);

        public readonly struct ConfiguredValueTaskAwaiter : ICriticalNotifyCompletion
        {
            readonly Task? _task;
            readonly bool _continueOnCapturedContext;

            internal ConfiguredValueTaskAwaiter(Task? task, bool continueOnCapturedContext)
            {
                _task = task;
                _continueOnCapturedContext = continueOnCapturedContext;
            }

            public bool IsCompleted => _task == null || _task.IsCompleted;

            public void OnCompleted(Action continuation)
            {
                if (_task == null) System.Threading.SynchronizationContext.Dispatch(continuation, _continueOnCapturedContext);
                else System.Threading.SynchronizationContext.ContinueTask(_task, continuation, _continueOnCapturedContext);
            }

            public void UnsafeOnCompleted(Action continuation) => OnCompleted(continuation);

            public void GetResult() => _task?.Awaited();
        }
    }

    public readonly struct ConfiguredValueTaskAwaitable<TResult>
    {
        readonly Task<TResult>? _task;
        readonly TResult _result;
        readonly bool _continueOnCapturedContext;

        internal ConfiguredValueTaskAwaitable(Task<TResult>? task, TResult result, bool continueOnCapturedContext)
        {
            _task = task;
            _result = result;
            _continueOnCapturedContext = continueOnCapturedContext;
        }

        public ConfiguredValueTaskAwaiter GetAwaiter() => new ConfiguredValueTaskAwaiter(_task, _result, _continueOnCapturedContext);

        public readonly struct ConfiguredValueTaskAwaiter : ICriticalNotifyCompletion
        {
            readonly Task<TResult>? _task;
            readonly TResult _result;
            readonly bool _continueOnCapturedContext;

            internal ConfiguredValueTaskAwaiter(Task<TResult>? task, TResult result, bool continueOnCapturedContext)
            {
                _task = task;
                _result = result;
                _continueOnCapturedContext = continueOnCapturedContext;
            }

            public bool IsCompleted => _task == null || _task.IsCompleted;

            public void OnCompleted(Action continuation)
            {
                if (_task == null) System.Threading.SynchronizationContext.Dispatch(continuation, _continueOnCapturedContext);
                else System.Threading.SynchronizationContext.ContinueTask(_task, continuation, _continueOnCapturedContext);
            }

            public void UnsafeOnCompleted(Action continuation) => OnCompleted(continuation);

            public TResult GetResult() => _task == null ? _result : _task.AwaitedResult();
        }
    }
}

namespace System
{
    using System.Threading.Tasks;

    /// <summary>What await using disposes of: DisposeAsync, awaited.</summary>
    public interface IAsyncDisposable
    {
        ValueTask DisposeAsync();
    }
}

namespace System.Collections.Generic
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>What await foreach enumerates.</summary>
    public interface IAsyncEnumerable<out T>
    {
        IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default);
    }

    public interface IAsyncEnumerator<out T> : IAsyncDisposable
    {
        T Current { get; }

        ValueTask<bool> MoveNextAsync();
    }
}
