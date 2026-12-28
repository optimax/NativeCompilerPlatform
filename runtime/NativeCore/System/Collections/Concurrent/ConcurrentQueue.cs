// System.Collections.Concurrent.ConcurrentQueue<T> (TO-DO "M6: Binder: .NET Types the Binder Uses"): the core's Queue<T>,
// which it owns and frees with itself, behind a lock each operation holds (TO-DO "Async and Await"), with
// ConcurrentQueue's own members (TryDequeue, TryPeek, IsEmpty); enumerating it enumerates a copy of its items, as .NET's
// takes a snapshot.
#nullable enable

namespace System.Collections.Concurrent
{
    using System.Collections.Generic;
    public class ConcurrentQueue<T> : IReadOnlyCollection<T>, ICollection
    {
        readonly Queue<T> _queue;
        readonly NativeCore.SystemLock _lock = new NativeCore.SystemLock();

        public ConcurrentQueue() { _queue = new Queue<T>(); }

        public ConcurrentQueue(IEnumerable<T> collection)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            _queue = new Queue<T>(collection);
        }

        ~ConcurrentQueue()
        {
            Object.Free(_queue);
            Object.Free(_lock);
        }

        public int Count
        {
            get
            {
                _lock.Enter();
                try { return _queue.Count; }
                finally { _lock.Exit(); }
            }
        }

        public bool IsEmpty => Count == 0;

        public void Enqueue(T item)
        {
            _lock.Enter();
            try { _queue.Enqueue(item); }
            finally { _lock.Exit(); }
        }

        public bool TryDequeue([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result)
        {
            _lock.Enter();
            try { return _queue.TryDequeue(out result); }
            finally { _lock.Exit(); }
        }

        public bool TryPeek([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result)
        {
            _lock.Enter();
            try { return _queue.TryPeek(out result); }
            finally { _lock.Exit(); }
        }

        public void Clear()
        {
            _lock.Enter();
            try { _queue.Clear(); }
            finally { _lock.Exit(); }
        }

        public T[] ToArray()
        {
            _lock.Enter();
            try { return _queue.ToArray(); }
            finally { _lock.Exit(); }
        }

        /// <summary>A copy of the items, from the first to the last, as .NET's snapshot.</summary>
        IEnumerator<T> IEnumerable<T>.GetEnumerator()
        {
            var items = ToArray();
            for (int i = 0; i < items.Length; i++) yield return items[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        // The non-generic ICollection, as .NET's has it, which refuses to be locked on (TO-DO "M6: Non-Generic Collections in the Core").
        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => throw new NotSupportedException(NativeCore.NonGeneric.Concurrent);

        void ICollection.CopyTo(Array array, int index)
        {
            NativeCore.NonGeneric.CopyChecks(array, index, Count, "array");
            if (!NativeCore.NonGeneric.Copied(this, array, index)) throw new ArrayTypeMismatchException(NativeCore.NonGeneric.Mismatch);
        }
    }
}
