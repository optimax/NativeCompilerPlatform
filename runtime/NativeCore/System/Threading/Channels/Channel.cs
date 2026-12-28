// System.Threading.Channels (Channel, Channel<T>, ChannelReader<T>, ChannelWriter<T>, UnboundedChannelOptions).
#nullable enable

namespace System.Threading.Channels
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using System.Threading.Tasks;

    public abstract class ChannelOptions
    {
        public bool SingleWriter { get; set; }
        public bool SingleReader { get; set; }
        public bool AllowSynchronousContinuations { get; set; }
    }

    public sealed class UnboundedChannelOptions : ChannelOptions
    {
    }

    public abstract class ChannelReader<T>
    {
        public virtual Task Completion => Task.CompletedTask;
        public abstract bool TryRead([MaybeNullWhen(false)] out T item);
        public abstract ValueTask<bool> WaitToReadAsync(CancellationToken cancellationToken = default);

        public virtual async ValueTask<T> ReadAsync(CancellationToken cancellationToken = default)
        {
            while (await WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                if (TryRead(out T? item)) return item;
            }
            throw new InvalidOperationException("The channel has been closed.");
        }

        public virtual async IAsyncEnumerable<T> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            while (await WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                while (TryRead(out T? item))
                    yield return item;
            }
        }
    }

    public abstract class ChannelWriter<T>
    {
        public abstract bool TryWrite(T item);
        public virtual bool TryComplete(Exception? error = null) => false;

        public void Complete(Exception? error = null)
        {
            if (!TryComplete(error))
                throw new InvalidOperationException("The channel has already been closed.");
        }

        public virtual ValueTask WriteAsync(T item, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested)
                return new ValueTask(Task.FromCanceled(cancellationToken));
            if (TryWrite(item)) return default;
            throw new InvalidOperationException("The channel has been closed.");
        }
    }

    public abstract class Channel<TWrite, TRead>
    {
        public ChannelReader<TRead> Reader { get; protected set; } = null!;
        public ChannelWriter<TWrite> Writer { get; protected set; } = null!;

        public static implicit operator ChannelReader<TRead>(Channel<TWrite, TRead> channel) => channel.Reader;
        public static implicit operator ChannelWriter<TWrite>(Channel<TWrite, TRead> channel) => channel.Writer;
    }

    public abstract class Channel<T> : Channel<T, T>
    {
    }

    public static class Channel
    {
        public static Channel<T> CreateUnbounded<T>() => new UnboundedChannel<T>();

        public static Channel<T> CreateUnbounded<T>(UnboundedChannelOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            return new UnboundedChannel<T>();
        }
    }

    sealed class UnboundedChannel<T> : Channel<T>
    {
        readonly object _lock = new object();
        readonly Queue<T> _items = new Queue<T>();
        readonly Task _completion = new Task(Task.WaitingForActivation, TaskCreationOptions.RunContinuationsAsynchronously, null);
        Task<bool>? _waiter;
        bool _completed;
        Exception? _error;

        public UnboundedChannel()
        {
            Reader = new UnboundedReader(this);
            Writer = new UnboundedWriter(this);
        }

        ~UnboundedChannel()
        {
            Object.Free(Reader);
            Object.Free(Writer);
            Object.Free(_items);
            Object.Free(_lock);
        }

        bool TryWriteCore(T item)
        {
            Task<bool>? waiter;
            lock (_lock)
            {
                if (_completed) return false;
                _items.Enqueue(item);
                waiter = _waiter;
                _waiter = null;
            }
            waiter?.TrySetResult(true);
            return true;
        }

        bool TryCompleteCore(Exception? error)
        {
            Task<bool>? waiter;
            bool empty;
            lock (_lock)
            {
                if (_completed) return false;
                _completed = true;
                _error = error != null ? Object.AcquireException(error) : null;
                waiter = _waiter;
                _waiter = null;
                empty = _items.Count == 0;
            }
            if (waiter != null)
            {
                if (error != null) waiter.TrySetException(error);
                else waiter.TrySetResult(false);
            }
            if (empty) CompleteCompletionTask();
            return true;
        }

        bool TryReadCore([MaybeNullWhen(false)] out T item)
        {
            bool nowDone = false;
            lock (_lock)
            {
                if (_items.Count > 0)
                {
                    item = _items.Dequeue();
                    if (_completed && _items.Count == 0) nowDone = true;
                }
                else
                {
                    item = default!;
                    return false;
                }
            }
            if (nowDone) CompleteCompletionTask();
            return true;
        }

        ValueTask<bool> WaitToReadCore(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return new ValueTask<bool>(Task.FromCanceled<bool>(cancellationToken));
            Task<bool> waiter;
            lock (_lock)
            {
                if (_items.Count > 0) return new ValueTask<bool>(true);
                if (_completed)
                {
                    if (_error != null) return new ValueTask<bool>(Task.FromException<bool>(_error));
                    return new ValueTask<bool>(false);
                }
                waiter = _waiter ??= new Task<bool>(Task.WaitingForActivation, TaskCreationOptions.RunContinuationsAsynchronously, null);
            }
            if (cancellationToken.CanBeCanceled)
            {
                var reg = cancellationToken.Register(() => waiter.TrySetCanceled(cancellationToken, null));
                waiter.AddContinuation(() => reg.Dispose(), onPool: false);
            }
            return new ValueTask<bool>(waiter);
        }

        void CompleteCompletionTask()
        {
            if (_error != null) _completion.TrySetException(_error);
            else _completion.TrySetCompleted();
        }

        sealed class UnboundedReader : ChannelReader<T>
        {
            readonly UnboundedChannel<T> _parent;
            public UnboundedReader(UnboundedChannel<T> parent) => _parent = parent;
            public override Task Completion => _parent._completion;
            public override bool TryRead([MaybeNullWhen(false)] out T item) => _parent.TryReadCore(out item);
            public override ValueTask<bool> WaitToReadAsync(CancellationToken cancellationToken = default) => _parent.WaitToReadCore(cancellationToken);
        }

        sealed class UnboundedWriter : ChannelWriter<T>
        {
            readonly UnboundedChannel<T> _parent;
            public UnboundedWriter(UnboundedChannel<T> parent) => _parent = parent;
            public override bool TryWrite(T item) => _parent.TryWriteCore(item);
            public override bool TryComplete(Exception? error = null) => _parent.TryCompleteCore(error);
        }
    }
}
