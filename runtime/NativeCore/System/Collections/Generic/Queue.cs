// .NET's Queue<T> in the native core (TO-DO "M6: Binder: .NET Types the Binder Uses"): a ring of items in an array,
// first in first out, with .NET's members and exceptions; enumerated from the first item to the last. The array is
// sized as .NET's (TO-DO "Native C#: Dictionary, HashSet, Queue and Stack: the Rest"): a collection's count, then twice
// the size or 4 more, whichever is more; its enumerator detects every change but a trim that keeps the size, as .NET's.
#nullable enable
namespace System.Collections.Generic
{
    public class Queue<T> : IReadOnlyCollection<T>, ICollection
    {
        T[] _items;
        int _head;
        int _size;
        int _version;

        public Queue() { _items = new T[0]; }

        public Queue(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            _items = new T[capacity];
        }

        public Queue(IEnumerable<T> collection)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            _items = NativeCore.CollectionArrays.Of(collection, out _size);
        }

        public int Count => _size;

        /// <summary>The items there is room for.</summary>
        public int Capacity => _items.Length;

        public void Enqueue(T item)
        {
            if (_size == _items.Length) Grow(_size + 1);
            _items[(_head + _size) % _items.Length] = item;
            _size++;
            _version++;
        }

        /// <summary>Room for at least capacity items: twice the size or 4 more, whichever is more, or the capacity where that is more.</summary>
        void Grow(int capacity)
        {
            int size = 2 * _items.Length;
            if ((uint)size > (uint)Array.MaxLength) size = Array.MaxLength;
            if (size < _items.Length + 4) size = _items.Length + 4;
            if (size < capacity) size = capacity;
            SetCapacity(size);
        }

        /// <summary>The items, first to last, from the start of an array of a new size; a change an enumerator detects.</summary>
        void SetCapacity(int size)
        {
            var items = new T[size];
            for (int i = 0; i < _size; i++) items[i] = _items[(_head + i) % _items.Length];
            _items = items;
            _head = 0;
            _version++;
        }

        public int EnsureCapacity(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            if (_items.Length < capacity) Grow(capacity);
            return _items.Length;
        }

        /// <summary>The array cut to the items where they fill less than 90% of it, as .NET's.</summary>
        public void TrimExcess()
        {
            if (_size < (int)(_items.Length * 0.9)) SetCapacity(_size);
        }

        public void TrimExcess(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            ArgumentOutOfRangeException.ThrowIfLessThan(capacity, _size);
            if (capacity != _items.Length) SetCapacity(capacity);
        }

        public T Dequeue()
        {
            if (_size == 0) throw new InvalidOperationException("Queue empty.");
            var item = _items[_head];
            _items[_head] = default!;
            _head = (_head + 1) % _items.Length;
            _size--;
            _version++;
            return item;
        }

        public bool TryDequeue([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result)
        {
            if (_size == 0)
            {
                result = default!;
                return false;
            }
            result = Dequeue();
            return true;
        }

        public T Peek()
        {
            if (_size == 0) throw new InvalidOperationException("Queue empty.");
            return _items[_head];
        }

        public bool TryPeek([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result)
        {
            if (_size == 0)
            {
                result = default!;
                return false;
            }
            result = _items[_head];
            return true;
        }

        public bool Contains(T item)
        {
            for (int i = 0; i < _size; i++)
                if (EqualityComparer<T>.Default.Equals(_items[(_head + i) % _items.Length], item)) return true;
            return false;
        }

        public void Clear()
        {
            for (int i = 0; i < _size; i++) _items[(_head + i) % _items.Length] = default!;
            _head = 0;
            _size = 0;
            _version++;
        }

        /// <summary>The items from the first to the last.</summary>
        public T[] ToArray()
        {
            var items = new T[_size];
            for (int i = 0; i < _size; i++) items[i] = _items[(_head + i) % _items.Length];
            return items;
        }

        /// <summary>The items from the first to the last, the first at arrayIndex, as .NET's.</summary>
        public void CopyTo(T[] array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (arrayIndex < 0 || arrayIndex > array.Length) throw new ArgumentOutOfRangeException(nameof(arrayIndex), NativeCore.NonGeneric.IndexOutOfSize);
            if (array.Length - arrayIndex < _size) throw new ArgumentException(NativeCore.NonGeneric.OffLength);
            for (int i = 0; i < _size; i++) array[arrayIndex + i] = _items[(_head + i) % _items.Length];
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        const string Modified = "Collection was modified; enumeration operation may not execute.";

        /// <summary>As .NET 10's: the enumerator, boxed, or for an empty queue the empty enumerator, which a later enqueue does not change (TO-DO "Native C#: The Surface Report's Rest").</summary>
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => _size == 0 ? new NativeCore.EmptyEnumerator<T>() : GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        // The non-generic ICollection, as .NET's Queue<T> has it (TO-DO "M6: Non-Generic Collections in the Core").
        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        void ICollection.CopyTo(Array array, int index)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0 || index > array.Length) throw new ArgumentOutOfRangeException(nameof(index), NativeCore.NonGeneric.IndexOutOfSize);
            if (array.Length - index < _size) throw new ArgumentException(NativeCore.NonGeneric.OffLength);
            if (!NativeCore.NonGeneric.Copied(this, array, index)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
        }

        /// <summary>
        /// .NET's enumerator of a queue: the items from the first; Current is the default before the first and after the
        /// last, as .NET 10's; MoveNext and Reset after a change are an InvalidOperationException.
        /// </summary>
        public struct Enumerator : IEnumerator<T>
        {
            readonly Queue<T> _queue;
            readonly int _version;
            // -1 before the first, -2 after the last.
            int _index;
            T _current;

            internal Enumerator(Queue<T> queue)
            {
                _queue = queue;
                _version = queue._version;
                _index = -1;
                _current = default!;
            }

            public bool MoveNext()
            {
                if (_version != _queue._version) throw new InvalidOperationException(Modified);
                if (_index == -2) return false;
                _index++;
                if (_index == _queue._size)
                {
                    _index = -2;
                    _current = default!;
                    return false;
                }
                _current = _queue._items[(_queue._head + _index) % _queue._items.Length];
                return true;
            }

            public T Current => _current;

            object? IEnumerator.Current => _current;

            void IEnumerator.Reset()
            {
                if (_version != _queue._version) throw new InvalidOperationException(Modified);
                _index = -1;
                _current = default!;
            }

            public void Dispose() { }
        }
    }
}
