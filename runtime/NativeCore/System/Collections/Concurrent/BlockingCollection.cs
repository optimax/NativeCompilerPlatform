// System.Collections.Concurrent.BlockingCollection<T>: bounded/unbounded blocking queue with TakeFromAny.
#nullable enable

namespace System.Collections.Concurrent
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Threading;

    public class BlockingCollection<T> : IReadOnlyCollection<T>, ICollection, IDisposable
    {
        readonly object _lock = new object();
        readonly Queue<T> _queue = new Queue<T>();
        readonly List<ManualResetEventSlim> _waiters = new List<ManualResetEventSlim>();
        readonly int _boundedCapacity;
        bool _addingCompleted;
        bool _disposed;

        public BlockingCollection() : this(-1) { }

        public BlockingCollection(int boundedCapacity)
        {
            if (boundedCapacity == 0 || boundedCapacity < -1)
                throw new ArgumentOutOfRangeException(nameof(boundedCapacity));
            _boundedCapacity = boundedCapacity;
        }

        ~BlockingCollection()
        {
            Dispose(false);
            Object.Free(_waiters);
            Object.Free(_queue);
            Object.Free(_lock);
        }

        public int BoundedCapacity => _boundedCapacity;

        public int Count
        {
            get
            {
                ThrowIfDisposed();
                lock (_lock) return _queue.Count;
            }
        }

        public bool IsAddingCompleted
        {
            get
            {
                ThrowIfDisposed();
                lock (_lock) return _addingCompleted;
            }
        }

        public bool IsCompleted
        {
            get
            {
                ThrowIfDisposed();
                lock (_lock) return _addingCompleted && _queue.Count == 0;
            }
        }

        bool ICollection.IsSynchronized => false;
        object ICollection.SyncRoot => throw new NotSupportedException();

        public void Add(T item) => Add(item, CancellationToken.None);

        public void Add(T item, CancellationToken cancellationToken)
        {
            if (!TryAdd(item, Timeout.Infinite, cancellationToken))
                throw new InvalidOperationException("The collection has been marked as complete with regards to additions.");
        }

        public bool TryAdd(T item) => TryAdd(item, 0, CancellationToken.None);

        public bool TryAdd(T item, int millisecondsTimeout, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            lock (_lock)
            {
                if (_addingCompleted)
                    throw new InvalidOperationException("The collection has been marked as complete with regards to additions.");
                if (_boundedCapacity > 0 && _queue.Count >= _boundedCapacity)
                    return false;
                _queue.Enqueue(item);
                SignalWaitersLocked();
                return true;
            }
        }

        public void CompleteAdding()
        {
            ThrowIfDisposed();
            lock (_lock)
            {
                if (_addingCompleted) return;
                _addingCompleted = true;
                SignalWaitersLocked();
            }
        }

        public bool TryTake([MaybeNullWhen(false)] out T item)
        {
            ThrowIfDisposed();
            lock (_lock)
            {
                if (_queue.Count > 0)
                {
                    item = _queue.Dequeue();
                    return true;
                }
                item = default!;
                return false;
            }
        }

        public T Take() => Take(CancellationToken.None);

        public T Take(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            using var signal = new ManualResetEventSlim(false);
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                bool completed;
                lock (_lock)
                {
                    ThrowIfDisposed();
                    if (_queue.Count > 0) return _queue.Dequeue();
                    completed = _addingCompleted;
                    if (!completed)
                    {
                        signal.Reset();
                        _waiters.Add(signal);
                    }
                }
                if (completed)
                    throw new InvalidOperationException("The collection is empty and marked as complete for adding.");
                try
                {
                    signal.Wait(cancellationToken);
                }
                finally
                {
                    lock (_lock) _waiters.Remove(signal);
                }
            }
        }

        public static int TakeFromAny(BlockingCollection<T>[] collections, out T? item) =>
            TakeFromAny(collections, out item, CancellationToken.None);

        public static int TakeFromAny(BlockingCollection<T>[] collections, out T? item, CancellationToken cancellationToken)
        {
            int index = TryTakeFromAnyCore(collections, out item, Timeout.Infinite, cancellationToken, throwWhenAllCompleted: true);
            return index;
        }

        public static int TryTakeFromAny(BlockingCollection<T>[] collections, out T? item) =>
            TryTakeFromAnyCore(collections, out item, 0, CancellationToken.None, throwWhenAllCompleted: false);

        static int TryTakeFromAnyCore(BlockingCollection<T>[] collections, out T? item, int millisecondsTimeout,
            CancellationToken cancellationToken, bool throwWhenAllCompleted)
        {
            if (collections == null) throw new ArgumentNullException(nameof(collections));
            if (collections.Length == 0) throw new ArgumentException("The collections argument contains no elements.", nameof(collections));
            for (int i = 0; i < collections.Length; i++)
            {
                if (collections[i] == null) throw new ArgumentException("A collection element is null.", nameof(collections));
                collections[i].ThrowIfDisposed();
            }

            // Fast path: check in priority order.
            bool anyActive = false;
            for (int i = 0; i < collections.Length; i++)
            {
                var c = collections[i];
                lock (c._lock)
                {
                    c.ThrowIfDisposed();
                    if (c._queue.Count > 0)
                    {
                        item = c._queue.Dequeue();
                        return i;
                    }
                    if (!c._addingCompleted) anyActive = true;
                }
            }
            if (!anyActive)
            {
                item = default;
                if (throwWhenAllCompleted)
                    throw new ArgumentException("All collections have been marked as complete for adding and are empty.", nameof(collections));
                return -1;
            }
            if (millisecondsTimeout == 0)
            {
                item = default;
                return -1;
            }

            using var signal = new ManualResetEventSlim(false);
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                signal.Reset();
                anyActive = false;
                int registeredCount = 0;
                try
                {
                    for (int i = 0; i < collections.Length; i++)
                    {
                        var c = collections[i];
                        lock (c._lock)
                        {
                            c.ThrowIfDisposed();
                            if (c._queue.Count > 0)
                            {
                                item = c._queue.Dequeue();
                                return i;
                            }
                            if (!c._addingCompleted)
                            {
                                c._waiters.Add(signal);
                                anyActive = true;
                            }
                        }
                        registeredCount = i + 1;
                    }
                    if (!anyActive)
                    {
                        item = default;
                        if (throwWhenAllCompleted)
                            throw new ArgumentException("All collections have been marked as complete for adding and are empty.", nameof(collections));
                        return -1;
                    }
                    if (!signal.Wait(millisecondsTimeout, cancellationToken))
                    {
                        item = default;
                        return -1;
                    }
                }
                finally
                {
                    for (int i = 0; i < registeredCount; i++)
                    {
                        var c = collections[i];
                        lock (c._lock) c._waiters.Remove(signal);
                    }
                }
            }
        }

        void SignalWaitersLocked()
        {
            for (int i = 0; i < _waiters.Count; i++)
                _waiters[i].Set();
        }

        public IEnumerator<T> GetEnumerator()
        {
            ThrowIfDisposed();
            T[] copy;
            lock (_lock) copy = _queue.ToArray();
            return ((IEnumerable<T>)copy).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void CopyTo(Array array, int index)
        {
            ThrowIfDisposed();
            T[] copy;
            lock (_lock) copy = _queue.ToArray();
            Array.Copy(copy, 0, array, index, copy.Length);
        }

        public void Dispose() => Dispose(true);

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            lock (_lock)
            {
                if (_disposed) return;
                _disposed = true;
                _addingCompleted = true;
                SignalWaitersLocked();
            }
        }

        void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(BlockingCollection<T>));
        }
    }
}
