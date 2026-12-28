// .NET's PriorityQueue<TElement, TPriority> in the native core (TO-DO "Native C#: PriorityQueue, SortedSet, SortedList and
// LinkedList"): .NET 10's quaternary min-heap over an array of (element, priority) tuples, ported from its code, so that
// equal priorities come out in .NET's order, the comparer is called on the same pairs in the same order, the array grows
// to the same capacities, and UnorderedItems gives the heap's array order. Its unordered items' enumerator detects a
// change as .NET's does (the queue's version), and an empty queue's gives .NET's empty enumerator.
#nullable enable
namespace System.Collections.Generic
{
    using System.Collections;
    using System.Diagnostics.CodeAnalysis;

    public class PriorityQueue<TElement, TPriority>
    {
        const int Arity = 4;
        const int Log2Arity = 2;

        (TElement Element, TPriority Priority)[] _nodes;
        readonly IComparer<TPriority> _comparer;
        UnorderedItemsCollection? _unorderedItems;
        int _size;
        int _version;

        public PriorityQueue()
        {
            _nodes = new (TElement, TPriority)[0];
            _comparer = Comparer<TPriority>.Default;
        }

        public PriorityQueue(int initialCapacity) : this(initialCapacity, null) { }

        /// <summary>Priorities ordered by the comparer, which the queue does not own; null for Comparer&lt;TPriority&gt;.Default.</summary>
        public PriorityQueue(IComparer<TPriority>? comparer)
        {
            _nodes = new (TElement, TPriority)[0];
            _comparer = comparer ?? Comparer<TPriority>.Default;
        }

        public PriorityQueue(int initialCapacity, IComparer<TPriority>? comparer)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(initialCapacity, nameof(initialCapacity));
            _nodes = new (TElement, TPriority)[initialCapacity];
            _comparer = comparer ?? Comparer<TPriority>.Default;
        }

        public PriorityQueue(IEnumerable<(TElement Element, TPriority Priority)> items) : this(items, null) { }

        public PriorityQueue(IEnumerable<(TElement Element, TPriority Priority)> items, IComparer<TPriority>? comparer)
        {
            ArgumentNullException.ThrowIfNull(items, nameof(items));
            _nodes = ToArray(items, out _size);
            _comparer = comparer ?? Comparer<TPriority>.Default;
            if (_size > 1) Heapify();
        }

        ~PriorityQueue() { Object.Free(_unorderedItems); }

        public int Count => _size;

        public int Capacity => _nodes.Length;

        public IComparer<TPriority> Comparer => _comparer;

        /// <summary>The items in the heap's order, a collection the queue makes once and frees with itself.</summary>
        public UnorderedItemsCollection UnorderedItems
        {
            get
            {
                if (_unorderedItems == null) _unorderedItems = new UnorderedItemsCollection(this);
                return _unorderedItems;
            }
        }

        public void Enqueue(TElement element, TPriority priority)
        {
            int currentSize = _size;
            _version++;
            if (_nodes.Length == currentSize) Grow(currentSize + 1);
            _size = currentSize + 1;
            MoveUp((element, priority), currentSize);
        }

        public TElement Peek()
        {
            if (_size == 0) throw new InvalidOperationException("Queue empty.");
            return _nodes[0].Element;
        }

        public TElement Dequeue()
        {
            if (_size == 0) throw new InvalidOperationException("Queue empty.");
            TElement element = _nodes[0].Element;
            RemoveRootNode();
            return element;
        }

        public TElement DequeueEnqueue(TElement element, TPriority priority)
        {
            if (_size == 0) throw new InvalidOperationException("Queue empty.");
            var root = _nodes[0];
            if (_comparer.Compare(priority, root.Priority) > 0) MoveDown((element, priority), 0);
            else _nodes[0] = (element, priority);
            _version++;
            return root.Element;
        }

        public bool TryDequeue([MaybeNullWhen(false)] out TElement element, [MaybeNullWhen(false)] out TPriority priority)
        {
            if (_size != 0)
            {
                var root = _nodes[0];
                element = root.Element;
                priority = root.Priority;
                RemoveRootNode();
                return true;
            }
            element = default!;
            priority = default!;
            return false;
        }

        public bool TryPeek([MaybeNullWhen(false)] out TElement element, [MaybeNullWhen(false)] out TPriority priority)
        {
            if (_size != 0)
            {
                var root = _nodes[0];
                element = root.Element;
                priority = root.Priority;
                return true;
            }
            element = default!;
            priority = default!;
            return false;
        }

        public TElement EnqueueDequeue(TElement element, TPriority priority)
        {
            if (_size != 0)
            {
                var root = _nodes[0];
                if (_comparer.Compare(priority, root.Priority) > 0)
                {
                    MoveDown((element, priority), 0);
                    _version++;
                    return root.Element;
                }
            }
            return element;
        }

        public void EnqueueRange(IEnumerable<(TElement Element, TPriority Priority)> items)
        {
            ArgumentNullException.ThrowIfNull(items, nameof(items));
            int count = 0;
            var collection = items as ICollection<(TElement Element, TPriority Priority)>;
            if (collection != null)
            {
                count = collection.Count;
                if (count > _nodes.Length - _size) Grow(checked(_size + count));
            }
            if (_size == 0)
            {
                if (collection != null)
                {
                    collection.CopyTo(_nodes, 0);
                    _size = count;
                }
                else
                {
                    int i = 0;
                    var nodes = _nodes;
                    foreach (var item in items)
                    {
                        if (nodes.Length == i)
                        {
                            Grow(i + 1);
                            nodes = _nodes;
                        }
                        nodes[i++] = (item.Element, item.Priority);
                    }
                    _size = i;
                }
                _version++;
                if (_size > 1) Heapify();
            }
            else
            {
                foreach (var item in items) Enqueue(item.Element, item.Priority);
            }
        }

        public void EnqueueRange(IEnumerable<TElement> elements, TPriority priority)
        {
            ArgumentNullException.ThrowIfNull(elements, nameof(elements));
            if (elements is ICollection<TElement> collection)
            {
                int count = collection.Count;
                if (count > _nodes.Length - _size) Grow(checked(_size + count));
            }
            if (_size == 0)
            {
                int i = 0;
                var nodes = _nodes;
                foreach (var element in elements)
                {
                    if (nodes.Length == i)
                    {
                        Grow(i + 1);
                        nodes = _nodes;
                    }
                    nodes[i++] = (element, priority);
                }
                _size = i;
                _version++;
                if (i > 1) Heapify();
            }
            else
            {
                foreach (var element in elements) Enqueue(element, priority);
            }
        }

        /// <summary>The first item in the heap's order whose element equals the one given removed, its element and priority given back.</summary>
        public bool Remove(TElement element, [MaybeNullWhen(false)] out TElement removedElement, [MaybeNullWhen(false)] out TPriority priority, IEqualityComparer<TElement>? equalityComparer = null)
        {
            int index = FindIndex(element, equalityComparer);
            if (index < 0)
            {
                removedElement = default!;
                priority = default!;
                return false;
            }
            var nodes = _nodes;
            var removed = nodes[index];
            removedElement = removed.Element;
            priority = removed.Priority;
            int newSize = --_size;
            if (index < newSize)
            {
                var lastNode = nodes[newSize];
                if (_comparer.Compare(lastNode.Priority, removed.Priority) < 0) MoveUp(lastNode, index);
                else MoveDown(lastNode, index);
            }
            nodes[newSize] = default;
            _version++;
            return true;
        }

        public void Clear()
        {
            Array.Clear(_nodes, 0, _size);
            _size = 0;
            _version++;
        }

        public int EnsureCapacity(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            if (_nodes.Length < capacity)
            {
                Grow(capacity);
                _version++;
            }
            return _nodes.Length;
        }

        public void TrimExcess()
        {
            int threshold = (int)(_nodes.Length * 0.9);
            if (_size < threshold)
            {
                Array.Resize(ref _nodes, _size);
                _version++;
            }
        }

        /// <summary>.NET's growth: twice the capacity (at most Array.MaxLength), at least 4 more, at least what is asked for.</summary>
        void Grow(int minCapacity)
        {
            int newCapacity = 2 * _nodes.Length;
            if ((uint)newCapacity > (uint)Array.MaxLength) newCapacity = Array.MaxLength;
            newCapacity = Math.Max(newCapacity, _nodes.Length + 4);
            if (newCapacity < minCapacity) newCapacity = minCapacity;
            Array.Resize(ref _nodes, newCapacity);
        }

        void RemoveRootNode()
        {
            int lastNodeIndex = --_size;
            _version++;
            if (lastNodeIndex > 0) MoveDown(_nodes[lastNodeIndex], 0);
            _nodes[lastNodeIndex] = default;
        }

        static int GetParentIndex(int index) => (index - 1) >> Log2Arity;

        static int GetFirstChildIndex(int index) => (index << Log2Arity) + 1;

        void Heapify()
        {
            var nodes = _nodes;
            int lastParentWithChildren = GetParentIndex(_size - 1);
            for (int index = lastParentWithChildren; index >= 0; --index) MoveDown(nodes[index], index);
        }

        void MoveUp((TElement Element, TPriority Priority) node, int nodeIndex)
        {
            var nodes = _nodes;
            while (nodeIndex > 0)
            {
                int parentIndex = GetParentIndex(nodeIndex);
                var parent = nodes[parentIndex];
                if (_comparer.Compare(node.Priority, parent.Priority) < 0)
                {
                    nodes[nodeIndex] = parent;
                    nodeIndex = parentIndex;
                }
                else break;
            }
            nodes[nodeIndex] = node;
        }

        void MoveDown((TElement Element, TPriority Priority) node, int nodeIndex)
        {
            var nodes = _nodes;
            int size = _size;
            int i;
            while ((i = GetFirstChildIndex(nodeIndex)) < size)
            {
                var minChild = nodes[i];
                int minChildIndex = i;
                int childIndexUpperBound = Math.Min(i + Arity, size);
                while (++i < childIndexUpperBound)
                {
                    var nextChild = nodes[i];
                    if (_comparer.Compare(nextChild.Priority, minChild.Priority) < 0)
                    {
                        minChild = nextChild;
                        minChildIndex = i;
                    }
                }
                if (_comparer.Compare(node.Priority, minChild.Priority) <= 0) break;
                nodes[nodeIndex] = minChild;
                nodeIndex = minChildIndex;
            }
            nodes[nodeIndex] = node;
        }

        int FindIndex(TElement element, IEqualityComparer<TElement>? equalityComparer)
        {
            equalityComparer ??= EqualityComparer<TElement>.Default;
            for (int i = 0; i < _size; i++)
                if (equalityComparer.Equals(element, _nodes[i].Element)) return i;
            return -1;
        }

        /// <summary>.NET's EnumerableHelpers.ToArray: a collection's items into an array of its count, others into one that starts at 4 and doubles.</summary>
        static (TElement Element, TPriority Priority)[] ToArray(IEnumerable<(TElement Element, TPriority Priority)> source, out int length)
        {
            if (source is ICollection<(TElement Element, TPriority Priority)> collection)
            {
                int count = collection.Count;
                if (count != 0)
                {
                    var array = new (TElement, TPriority)[count];
                    collection.CopyTo(array, 0);
                    length = count;
                    return array;
                }
            }
            else
            {
                (TElement, TPriority)[]? array = null;
                int count = 0;
                foreach (var item in source)
                {
                    if (array == null) array = new (TElement, TPriority)[4];
                    else if (count == array.Length)
                    {
                        int newLength = count << 1;
                        if ((uint)newLength > (uint)Array.MaxLength) newLength = Array.MaxLength <= count ? count + 1 : Array.MaxLength;
                        Array.Resize(ref array, newLength);
                    }
                    array[count++] = item;
                }
                if (array != null)
                {
                    length = count;
                    return array;
                }
            }
            length = 0;
            return new (TElement, TPriority)[0];
        }

        /// <summary>The queue's items in the heap's array order, as .NET's gives them.</summary>
        public sealed class UnorderedItemsCollection : IReadOnlyCollection<(TElement Element, TPriority Priority)>, ICollection
        {
            internal readonly PriorityQueue<TElement, TPriority> _queue;

            internal UnorderedItemsCollection(PriorityQueue<TElement, TPriority> queue) { _queue = queue; }

            public int Count => _queue._size;

            object ICollection.SyncRoot => this;

            bool ICollection.IsSynchronized => false;

            void ICollection.CopyTo(Array array, int index)
            {
                ArgumentNullException.ThrowIfNull(array, nameof(array));
                if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", nameof(array));
                if (array.GetLowerBound(0) != 0) throw new ArgumentException("The lower bound of target array must be zero.", nameof(array));
                if (index < 0 || index > array.Length) throw new ArgumentOutOfRangeException(nameof(index), index, "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
                if (array.Length - index < _queue._size) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
                try
                {
                    Array.Copy(_queue._nodes, 0, array, index, _queue._size);
                }
                catch (ArrayTypeMismatchException)
                {
                    throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
                }
            }

            public Enumerator GetEnumerator() => new Enumerator(_queue);

            IEnumerator<(TElement Element, TPriority Priority)> IEnumerable<(TElement Element, TPriority Priority)>.GetEnumerator() =>
                _queue.Count == 0 ? new NativeCore.EmptyEnumerator<(TElement Element, TPriority Priority)>() : GetEnumerator();

            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<(TElement Element, TPriority Priority)>)this).GetEnumerator();

            /// <summary>.NET's enumerator: a change to the queue since it was made throws at MoveNext and Reset; Current is the default outside the items.</summary>
            public struct Enumerator : IEnumerator<(TElement Element, TPriority Priority)>
            {
                readonly PriorityQueue<TElement, TPriority> _queue;
                readonly int _version;
                int _index;
                (TElement, TPriority) _current;

                internal Enumerator(PriorityQueue<TElement, TPriority> queue)
                {
                    _queue = queue;
                    _index = 0;
                    _version = queue._version;
                    _current = default;
                }

                public void Dispose() { }

                public bool MoveNext()
                {
                    var localQueue = _queue;
                    if (_version != localQueue._version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");
                    if ((uint)_index < (uint)localQueue._size)
                    {
                        _current = localQueue._nodes[_index];
                        _index++;
                        return true;
                    }
                    _current = default;
                    _index = -1;
                    return false;
                }

                public (TElement Element, TPriority Priority) Current => _current;

                object IEnumerator.Current => _current;

                void IEnumerator.Reset()
                {
                    if (_version != _queue._version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");
                    _index = 0;
                    _current = default;
                }
            }
        }
    }
}
