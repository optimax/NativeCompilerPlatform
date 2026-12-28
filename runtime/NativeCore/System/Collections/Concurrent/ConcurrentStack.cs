// System.Collections.Concurrent.ConcurrentStack<T> (TO-DO "M6: Binder: .NET Members III"): the core's Stack<T>, which it owns
// and frees with itself, behind a lock each operation holds (TO-DO "Async and Await"), with ConcurrentStack's own members
// (TryPop, TryPeek, IsEmpty); enumerating it enumerates a copy of its items, from the top, as .NET's takes a snapshot.
#nullable enable

namespace System.Collections.Concurrent
{
    using System.Collections.Generic;
    public class ConcurrentStack<T> : IReadOnlyCollection<T>, ICollection
    {
        readonly Stack<T> _stack;
        readonly NativeCore.SystemLock _lock = new NativeCore.SystemLock();

        public ConcurrentStack() { _stack = new Stack<T>(); }

        public ConcurrentStack(IEnumerable<T> collection)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            _stack = new Stack<T>();
            foreach (var item in collection) _stack.Push(item);
        }

        ~ConcurrentStack()
        {
            Object.Free(_stack);
            Object.Free(_lock);
        }

        public int Count
        {
            get
            {
                _lock.Enter();
                try { return _stack.Count; }
                finally { _lock.Exit(); }
            }
        }

        public bool IsEmpty => Count == 0;

        public void Push(T item)
        {
            _lock.Enter();
            try { _stack.Push(item); }
            finally { _lock.Exit(); }
        }

        public bool TryPop([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result)
        {
            _lock.Enter();
            try
            {
                if (_stack.Count == 0)
                {
                    result = default!;
                    return false;
                }
                result = _stack.Pop();
                return true;
            }
            finally { _lock.Exit(); }
        }

        public bool TryPeek([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result)
        {
            _lock.Enter();
            try
            {
                if (_stack.Count == 0)
                {
                    result = default!;
                    return false;
                }
                result = _stack.Peek();
                return true;
            }
            finally { _lock.Exit(); }
        }

        public void Clear()
        {
            _lock.Enter();
            try { _stack.Clear(); }
            finally { _lock.Exit(); }
        }

        /// <summary>The items from the top, as they would be popped.</summary>
        public T[] ToArray()
        {
            _lock.Enter();
            try
            {
                var items = new T[_stack.Count];
                int i = 0;
                foreach (var item in _stack) items[i++] = item;
                return items;
            }
            finally { _lock.Exit(); }
        }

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
            if (!NativeCore.NonGeneric.Copied(this, array, index)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
        }
    }
}
