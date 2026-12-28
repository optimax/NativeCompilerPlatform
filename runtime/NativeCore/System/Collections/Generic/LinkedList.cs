// .NET's LinkedList<T> and LinkedListNode<T> in the native core (TO-DO "Native C#: PriorityQueue, SortedSet, SortedList and
// LinkedList"): .NET 10's circular doubly linked list, ported from its code, with its members, exceptions and messages, and
// its enumerator, which detects a change as .NET's does (the list's version). A node belongs to its list while it is in
// it: the list frees the nodes still in it when it is freed. A node out of a list (made with new, or removed: by Remove,
// RemoveFirst, RemoveLast or Clear, which .NET leaves usable, its list, next and previous null) is the program's to free,
// as .NET programs keep such nodes (moved from one place or list to another, or read after their removal).
#nullable enable
namespace System.Collections.Generic
{
    using System.Collections;

    public class LinkedList<T> : ICollection<T>, ICollection, IReadOnlyCollection<T>
    {
        internal LinkedListNode<T>? head;
        internal int count;
        internal int version;

        public LinkedList() { }

        public LinkedList(IEnumerable<T> collection)
        {
            ArgumentNullException.ThrowIfNull(collection, nameof(collection));
            foreach (T item in collection) AddLast(item);
        }

        /// <summary>The nodes still in the list are freed with it; those removed are the program's.</summary>
        ~LinkedList()
        {
            var node = head;
            if (node == null) return;
            do
            {
                var next = node.next;
                Object.Free(node);
                node = next;
            }
            while (node != head);
        }

        public int Count => count;

        public LinkedListNode<T>? First => head;

        public LinkedListNode<T>? Last => head == null ? null : head.prev;

        bool ICollection<T>.IsReadOnly => false;

        void ICollection<T>.Add(T value) => AddLast(value);

        public LinkedListNode<T> AddAfter(LinkedListNode<T> node, T value)
        {
            ValidateNode(node);
            var result = new LinkedListNode<T>(node.list!, value);
            InternalInsertNodeBefore(node.next!, result);
            return result;
        }

        public void AddAfter(LinkedListNode<T> node, LinkedListNode<T> newNode)
        {
            ValidateNode(node);
            ValidateNewNode(newNode);
            InternalInsertNodeBefore(node.next!, newNode);
            newNode.list = this;
        }

        public LinkedListNode<T> AddBefore(LinkedListNode<T> node, T value)
        {
            ValidateNode(node);
            var result = new LinkedListNode<T>(node.list!, value);
            InternalInsertNodeBefore(node, result);
            if (node == head) head = result;
            return result;
        }

        public void AddBefore(LinkedListNode<T> node, LinkedListNode<T> newNode)
        {
            ValidateNode(node);
            ValidateNewNode(newNode);
            InternalInsertNodeBefore(node, newNode);
            newNode.list = this;
            if (node == head) head = newNode;
        }

        public LinkedListNode<T> AddFirst(T value)
        {
            var result = new LinkedListNode<T>(this, value);
            if (head == null) InternalInsertNodeToEmptyList(result);
            else
            {
                InternalInsertNodeBefore(head, result);
                head = result;
            }
            return result;
        }

        public void AddFirst(LinkedListNode<T> node)
        {
            ValidateNewNode(node);
            if (head == null) InternalInsertNodeToEmptyList(node);
            else
            {
                InternalInsertNodeBefore(head, node);
                head = node;
            }
            node.list = this;
        }

        public LinkedListNode<T> AddLast(T value)
        {
            var result = new LinkedListNode<T>(this, value);
            if (head == null) InternalInsertNodeToEmptyList(result);
            else InternalInsertNodeBefore(head, result);
            return result;
        }

        public void AddLast(LinkedListNode<T> node)
        {
            ValidateNewNode(node);
            if (head == null) InternalInsertNodeToEmptyList(node);
            else InternalInsertNodeBefore(head, node);
            node.list = this;
        }

        /// <summary>Every node taken out of the list, as .NET's; the nodes are then the program's.</summary>
        public void Clear()
        {
            var current = head;
            while (current != null)
            {
                var temp = current;
                current = current.Next;
                temp.Invalidate();
            }
            head = null;
            count = 0;
            version++;
        }

        public bool Contains(T value) => Find(value) != null;

        public void CopyTo(T[] array, int index)
        {
            ArgumentNullException.ThrowIfNull(array, nameof(array));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            if (index > array.Length) throw new ArgumentOutOfRangeException(nameof(index), index, "Must be less than or equal to the size of the collection.");
            if (array.Length - index < Count) throw new ArgumentException("Insufficient space in the target location to copy the information.");
            var node = head;
            if (node != null)
            {
                do
                {
                    array[index++] = node!.item;
                    node = node.next;
                }
                while (node != head);
            }
        }

        public LinkedListNode<T>? Find(T value)
        {
            var node = head;
            var c = EqualityComparer<T>.Default;
            if (node != null)
            {
                if (value != null)
                {
                    do
                    {
                        if (c.Equals(node!.item, value)) return node;
                        node = node.next;
                    }
                    while (node != head);
                }
                else
                {
                    do
                    {
                        if (node!.item == null) return node;
                        node = node.next;
                    }
                    while (node != head);
                }
            }
            return null;
        }

        public LinkedListNode<T>? FindLast(T value)
        {
            if (head == null) return null;
            var last = head.prev;
            var node = last;
            var c = EqualityComparer<T>.Default;
            if (node != null)
            {
                if (value != null)
                {
                    do
                    {
                        if (c.Equals(node!.item, value)) return node;
                        node = node.prev;
                    }
                    while (node != last);
                }
                else
                {
                    do
                    {
                        if (node!.item == null) return node;
                        node = node.prev;
                    }
                    while (node != last);
                }
            }
            return null;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => Count == 0 ? new NativeCore.EmptyEnumerator<T>() : GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        /// <summary>The first node of the value taken out of the list, as .NET's; the node is then the program's.</summary>
        public bool Remove(T value)
        {
            var node = Find(value);
            if (node != null)
            {
                InternalRemoveNode(node);
                return true;
            }
            return false;
        }

        public void Remove(LinkedListNode<T> node)
        {
            ValidateNode(node);
            InternalRemoveNode(node);
        }

        public void RemoveFirst()
        {
            if (head == null) throw new InvalidOperationException("The LinkedList is empty.");
            InternalRemoveNode(head);
        }

        public void RemoveLast()
        {
            if (head == null) throw new InvalidOperationException("The LinkedList is empty.");
            InternalRemoveNode(head.prev!);
        }

        /// <summary>
        /// .NET's IDeserializationCallback.OnDeserialization, which completes a list that formatter serialization made: a list
        /// made otherwise, as every list is natively, has nothing to complete, and .NET's does nothing for it either.
        /// </summary>
        public virtual void OnDeserialization(object? sender) { }

        void InternalInsertNodeBefore(LinkedListNode<T> node, LinkedListNode<T> newNode)
        {
            newNode.next = node;
            newNode.prev = node.prev;
            node.prev!.next = newNode;
            node.prev = newNode;
            version++;
            count++;
        }

        void InternalInsertNodeToEmptyList(LinkedListNode<T> newNode)
        {
            newNode.next = newNode;
            newNode.prev = newNode;
            head = newNode;
            version++;
            count++;
        }

        internal void InternalRemoveNode(LinkedListNode<T> node)
        {
            if (node.next == node) head = null;
            else
            {
                node.next!.prev = node.prev;
                node.prev!.next = node.next;
                if (head == node) head = node.next;
            }
            node.Invalidate();
            count--;
            version++;
        }

        internal static void ValidateNewNode(LinkedListNode<T> node)
        {
            ArgumentNullException.ThrowIfNull(node, nameof(node));
            if (node.list != null) throw new InvalidOperationException("The LinkedList node already belongs to a LinkedList.");
        }

        internal void ValidateNode(LinkedListNode<T> node)
        {
            ArgumentNullException.ThrowIfNull(node, nameof(node));
            if (node.list != this) throw new InvalidOperationException("The LinkedList node does not belong to current LinkedList.");
        }

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        void ICollection.CopyTo(Array array, int index)
        {
            ArgumentNullException.ThrowIfNull(array, nameof(array));
            if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", nameof(array));
            if (array.GetLowerBound(0) != 0) throw new ArgumentException("The lower bound of target array must be zero.", nameof(array));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            if (array.Length - index < Count) throw new ArgumentException("Insufficient space in the target location to copy the information.");
            if (array is T[] tArray)
            {
                CopyTo(tArray, index);
                return;
            }
            if (array is not object?[] objects) throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
            var node = head;
            try
            {
                if (node != null)
                {
                    do
                    {
                        objects[index++] = node!.item;
                        node = node.next;
                    }
                    while (node != head);
                }
            }
            catch (ArrayTypeMismatchException)
            {
                throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
            }
        }

        /// <summary>
        /// .NET's enumerator: a change to the list since it was made throws at MoveNext and Reset; Current keeps the last
        /// item it gave, and the non-generic Current throws before the first and after the last.
        /// </summary>
        public struct Enumerator : IEnumerator<T>
        {
            readonly LinkedList<T> _list;
            LinkedListNode<T>? _node;
            readonly int _version;
            T _current;
            int _index;

            internal Enumerator(LinkedList<T> list)
            {
                _list = list;
                _version = list.version;
                _node = list.head;
                _current = default!;
                _index = 0;
            }

            public T Current => _current;

            object? IEnumerator.Current
            {
                get
                {
                    if (_index == 0 || _index == _list.Count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
                    return Current;
                }
            }

            public bool MoveNext()
            {
                if (_version != _list.version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");
                if (_node == null)
                {
                    _index = _list.Count + 1;
                    return false;
                }
                ++_index;
                _current = _node.item;
                _node = _node.next;
                if (_node == _list.head) _node = null;
                return true;
            }

            void IEnumerator.Reset()
            {
                if (_version != _list.version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");
                _current = default!;
                _node = _list.head;
                _index = 0;
            }

            public void Dispose() { }
        }
    }

    /// <summary>A node of a LinkedList&lt;T&gt;, as .NET's: its list, next and previous null while it is in none.</summary>
    public sealed class LinkedListNode<T>
    {
        internal LinkedList<T>? list;
        internal LinkedListNode<T>? next;
        internal LinkedListNode<T>? prev;
        internal T item;

        public LinkedListNode(T value) { item = value; }

        internal LinkedListNode(LinkedList<T> list, T value)
        {
            this.list = list;
            item = value;
        }

        public LinkedList<T>? List => list;

        public LinkedListNode<T>? Next => next == null || next == list!.head ? null : next;

        public LinkedListNode<T>? Previous => prev == null || this == list!.head ? null : prev;

        public T Value
        {
            get => item;
            set => item = value;
        }

        /// <summary>A reference to the node's value.</summary>
        public ref T ValueRef => ref item;

        internal void Invalidate()
        {
            list = null;
            next = null;
            prev = null;
        }
    }
}
