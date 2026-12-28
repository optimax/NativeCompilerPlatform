// The native core's List<T>, Stack<T>, Dictionary<TKey, TValue> and HashSet<T> (M3): .NET's behavior and exceptions
// over arrays and the core's hash table; items and keys are compared as .NET's default comparer compares them
// (NativeCore.Equality). They implement the .NET interfaces programs convert them to, the native ones natively,
// enumerating through IEnumerable<T> with iterators; sets and dictionaries take comparers. The members of the
// interfaces that are not native yet are extern.
#nullable enable
namespace System.Collections.Generic
{
    public class KeyNotFoundException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131577);
        public KeyNotFoundException() : base("The given key was not present in the dictionary.") { }
        public KeyNotFoundException(string? message) : base(message) { }
        public KeyNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>
    /// .NET's List&lt;T&gt; over an array. Its version counts the changes .NET's counts (TO-DO "Native C#: List's Version and
    /// CopyTo's Names"): adding, inserting and removing items, Clear, Sort, Reverse and setting an item, not a change of
    /// the capacity; its enumerators and ForEach throw .NET's InvalidOperationException when the list changed.
    /// </summary>
    public class List<T> : IList<T>, IReadOnlyList<T>, IList
    {
        T[] _items;
        int _size;
        int _version;

        const string Modified = "Collection was modified; enumeration operation may not execute.";

        public List() { _items = new T[0]; }

        public List(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity), "Non-negative number required.");
            _items = new T[capacity];
        }

        public List(IEnumerable<T> collection)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            _items = new T[0];
            foreach (var item in collection) Add(item);
        }

        public int Count => _size;

        public int Capacity
        {
            get => _items.Length;
            set
            {
                if (value < _size) throw new ArgumentOutOfRangeException(nameof(value), "capacity was less than the current size.");
                var items = new T[value];
                for (int i = 0; i < _size; i++) items[i] = _items[i];
                _items = items;
            }
        }

        public T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
                return _items[index];
            }
            set
            {
                if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
                _items[index] = value;
                _version++;
            }
        }

        void Reserve(int count)
        {
            if (count <= _items.Length) return;
            var size = _items.Length == 0 ? 4 : _items.Length * 2;
            if (size < count) size = count;
            var items = new T[size];
            for (int i = 0; i < _size; i++) items[i] = _items[i];
            _items = items;
        }

        public void Add(T item)
        {
            Reserve(_size + 1);
            _items[_size] = item;
            _size++;
            _version++;
        }

        /// <summary>
        /// A collection's items added in order: a collection's copied at once, as .NET's are, so that the list itself or a
        /// view of it can be added; the items of another enumerable added one by one.
        /// </summary>
        public void AddRange(IEnumerable<T> collection)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            if (collection is ICollection<T> items)
            {
                int count = items.Count;
                if (count == 0) return;
                Reserve(_size + count);
                items.CopyTo(_items, _size);
                _size += count;
                _version++;
                return;
            }
            foreach (var item in collection) Add(item);
        }

        public void Insert(int index, T item)
        {
            if ((uint)index > (uint)_size) throw new ArgumentOutOfRangeException(nameof(index), "Index must be within the bounds of the List.");
            Reserve(_size + 1);
            for (int i = _size; i > index; i--) _items[i] = _items[i - 1];
            _items[index] = item;
            _size++;
            _version++;
        }

        public int IndexOf(T item)
        {
            for (int i = 0; i < _size; i++)
                if (NativeCore.Equality.Same(_items[i], item)) return i;
            return -1;
        }

        public bool Contains(T item) => IndexOf(item) >= 0;

        public void RemoveAt(int index)
        {
            if ((uint)index >= (uint)_size) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
            _size--;
            for (int i = index; i < _size; i++) _items[i] = _items[i + 1];
            _items[_size] = default!;
            _version++;
        }

        public bool Remove(T item)
        {
            var index = IndexOf(item);
            if (index < 0) return false;
            RemoveAt(index);
            return true;
        }

        public void Clear()
        {
            for (int i = 0; i < _size; i++) _items[i] = default!;
            _size = 0;
            _version++;
        }

        /// <summary>The items that match removed, the rest kept in their order; how many were removed (TO-DO "M6: Binder: Dictionary and List Members").</summary>
        public int RemoveAll(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            int kept = 0;
            for (int i = 0; i < _size; i++)
                if (!match(_items[i])) _items[kept++] = _items[i];
            int removed = _size - kept;
            for (int i = kept; i < _size; i++) _items[i] = default!;
            _size = kept;
            if (removed > 0) _version++;
            return removed;
        }

        public void Reverse() => Reverse(0, _size);

        /// <summary>The count items from index in the reverse order, with .NET's checks (TO-DO "M6: Binder: Regular Expressions").</summary>
        public void Reverse(int index, int count)
        {
            CheckRange(index, count);
            for (int i = index, j = index + count - 1; i < j; i++, j--)
            {
                var item = _items[i];
                _items[i] = _items[j];
                _items[j] = item;
            }
            _version++;
        }

        /// <summary>
        /// A collection's items inserted at index, in their order (TO-DO "M6: Binder: Regular Expressions"), as .NET 10's
        /// are: a collection's copied at once, the list's own items included; another enumerable's inserted one by one.
        /// </summary>
        public void InsertRange(int index, IEnumerable<T> collection)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            if ((uint)index > (uint)_size) throw new ArgumentOutOfRangeException(nameof(index), IndexMustBeLessOrEqual);
            if (collection is ICollection<T> items)
            {
                int count = items.Count;
                if (count == 0) return;
                Reserve(_size + count);
                if (index < _size) NativeCore.StaticArrayMembers.Copy(_items, index, _items, index + count, _size - index);
                if (items == this)
                {
                    NativeCore.StaticArrayMembers.Copy(_items, 0, _items, index, index);
                    NativeCore.StaticArrayMembers.Copy(_items, index + count, _items, index * 2, _size - index);
                }
                else items.CopyTo(_items, index);
                _size += count;
                _version++;
            }
            else if (index < _size)
                foreach (var item in collection) Insert(index++, item);
            else AddRange(collection);
        }

        /// <summary>The count items from index removed, those after them moved down, with .NET's checks.</summary>
        public void RemoveRange(int index, int count)
        {
            CheckRange(index, count);
            if (count == 0) return;
            for (int i = index; i < _size - count; i++) _items[i] = _items[i + count];
            for (int i = _size - count; i < _size; i++) _items[i] = default!;
            _size -= count;
            _version++;
        }

        void CheckRange(int index, int count)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Non-negative number required.");
            if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
        }

        public List<TOutput> ConvertAll<TOutput>(Converter<T, TOutput> converter)
        {
            if (converter == null) throw new ArgumentNullException(nameof(converter));
            var converted = new List<TOutput>(_size);
            for (int i = 0; i < _size; i++) converted.Add(converter(_items[i]));
            return converted;
        }

        /// <summary>The index of the first item that matches, or -1 (TO-DO "Self-Hosting: .NET Members the Compiler Uses").</summary>
        public int FindIndex(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = 0; i < _size; i++)
                if (match(_items[i])) return i;
            return -1;
        }

        /// <summary>Whether an item matches (the compiler's backend asks; TO-DO "Modules: Descriptors Across Images").</summary>
        public bool Exists(Predicate<T> match) => FindIndex(match) >= 0;

        /// <summary>The index of the last item that matches, or -1.</summary>
        public int FindLastIndex(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = _size - 1; i >= 0; i--)
                if (match(_items[i])) return i;
            return -1;
        }

        public bool TrueForAll(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = 0; i < _size; i++)
                if (!match(_items[i])) return false;
            return true;
        }

        // .NET 10's members the core lacked (TO-DO "Native C#: List<T>'s Missing Members"), with its checks in its order and its messages.
        const string NeedNonNegative = "Non-negative number required.";
        const string IndexMustBeLess = "Index was out of range. Must be non-negative and less than the size of the collection.";
        const string IndexMustBeLessOrEqual = "Index was out of range. Must be non-negative and less than or equal to the size of the collection.";
        const string CountOutOfRange = "Count must be positive and count must refer to a location within the string/array/collection.";
        const string BiggerThanCollection = "Larger than collection size.";

        /// <summary>A read-only view of the list, which sees its changes.</summary>
        public System.Collections.ObjectModel.ReadOnlyCollection<T> AsReadOnly() => new System.Collections.ObjectModel.ReadOnlyCollection<T>(this);

        public int BinarySearch(T item) => BinarySearch(0, _size, item, null);

        public int BinarySearch(T item, IComparer<T>? comparer) => BinarySearch(0, _size, item, comparer);

        /// <summary>The index of item in the sorted range, or the complement of the index of the first item greater than it (Array.BinarySearch).</summary>
        public int BinarySearch(int index, int count, T item, IComparer<T>? comparer)
        {
            CheckRange(index, count);
            return NativeCore.StaticArrayMembers.BinarySearch(_items, index, count, item, comparer);
        }

        public void CopyTo(T[] array) => CopyTo(array, 0);

        /// <summary>count items from index copied into array at arrayIndex, with .NET's check of the range and Array.Copy's, which name its parameters.</summary>
        public void CopyTo(int index, T[] array, int arrayIndex, int count)
        {
            if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            NativeCore.StaticArrayMembers.Copy(_items, index, array, arrayIndex, count);
        }

        /// <summary>The capacity made at least capacity, growing as Add grows it; the capacity it is.</summary>
        public int EnsureCapacity(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity), NeedNonNegative);
            Reserve(capacity);
            return _items.Length;
        }

        /// <summary>The first item that matches, or the default.</summary>
        public T? Find(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = 0; i < _size; i++)
                if (match(_items[i])) return _items[i];
            return default;
        }

        /// <summary>A new list of the items that match, in their order.</summary>
        public List<T> FindAll(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            var found = new List<T>();
            for (int i = 0; i < _size; i++)
                if (match(_items[i])) found.Add(_items[i]);
            return found;
        }

        /// <summary>The last item that matches, or the default.</summary>
        public T? FindLast(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = _size - 1; i >= 0; i--)
                if (match(_items[i])) return _items[i];
            return default;
        }

        public int FindIndex(int startIndex, Predicate<T> match) => FindIndex(startIndex, _size - startIndex, match);

        /// <summary>The index of the first item of the count from startIndex that matches, or -1.</summary>
        public int FindIndex(int startIndex, int count, Predicate<T> match)
        {
            if ((uint)startIndex > (uint)_size) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLessOrEqual);
            if (count < 0 || startIndex > _size - count) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            if (match == null) throw new ArgumentNullException(nameof(match));
            for (int i = startIndex; i < startIndex + count; i++)
                if (match(_items[i])) return i;
            return -1;
        }

        public int FindLastIndex(int startIndex, Predicate<T> match) => FindLastIndex(startIndex, startIndex + 1, match);

        /// <summary>The index of the last item of the count that end at startIndex that matches, or -1.</summary>
        public int FindLastIndex(int startIndex, int count, Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (_size == 0 ? startIndex != -1 : (uint)startIndex >= (uint)_size) throw new ArgumentOutOfRangeException(nameof(startIndex), IndexMustBeLess);
            if (count < 0 || startIndex - count + 1 < 0) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            for (int i = startIndex; i > startIndex - count; i--)
                if (match(_items[i])) return i;
            return -1;
        }

        /// <summary>The action on each item, in their order; an action that changes the list stops it with .NET's InvalidOperationException.</summary>
        public void ForEach(Action<T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            int version = _version;
            for (int i = 0; i < _size && version == _version; i++) action(_items[i]);
            if (version != _version) throw new InvalidOperationException(Modified);
        }

        /// <summary>A new list of the count items from index.</summary>
        public List<T> GetRange(int index, int count)
        {
            CheckRange(index, count);
            var range = new List<T>(count);
            for (int i = 0; i < count; i++) range._items[i] = _items[index + i];
            range._size = count;
            return range;
        }

        /// <summary>The same as GetRange, a new list of the length items from start.</summary>
        public List<T> Slice(int start, int length) => GetRange(start, length);

        public int IndexOf(T item, int index)
        {
            if (index > _size) throw new ArgumentOutOfRangeException(nameof(index), IndexMustBeLessOrEqual);
            return IndexOf(item, index, _size - index);
        }

        /// <summary>The index of the first of the count items from index equal to item, or -1.</summary>
        public int IndexOf(T item, int index, int count)
        {
            if (index > _size) throw new ArgumentOutOfRangeException(nameof(index), IndexMustBeLessOrEqual);
            if (count < 0 || index > _size - count) throw new ArgumentOutOfRangeException(nameof(count), CountOutOfRange);
            if (index < 0) throw new ArgumentOutOfRangeException("startIndex", IndexMustBeLessOrEqual);
            for (int i = index; i < index + count; i++)
                if (NativeCore.Equality.Same(_items[i], item)) return i;
            return -1;
        }

        public int LastIndexOf(T item) => _size == 0 ? -1 : LastIndexOf(item, _size - 1, _size);

        public int LastIndexOf(T item, int index)
        {
            if (index >= _size) throw new ArgumentOutOfRangeException(nameof(index), IndexMustBeLess);
            return LastIndexOf(item, index, index + 1);
        }

        /// <summary>The index of the last of the count items that end at index equal to item, or -1.</summary>
        public int LastIndexOf(T item, int index, int count)
        {
            if (_size != 0 && index < 0) throw new ArgumentOutOfRangeException(nameof(index), NeedNonNegative);
            if (_size != 0 && count < 0) throw new ArgumentOutOfRangeException(nameof(count), NeedNonNegative);
            if (_size == 0) return -1;
            if (index >= _size) throw new ArgumentOutOfRangeException(nameof(index), BiggerThanCollection);
            if (count > index + 1) throw new ArgumentOutOfRangeException(nameof(count), BiggerThanCollection);
            for (int i = index; i > index - count; i--)
                if (NativeCore.Equality.Same(_items[i], item)) return i;
            return -1;
        }

        /// <summary>The capacity made the count, where the list uses less than 90% of it.</summary>
        public void TrimExcess()
        {
            if (_size < (int)(_items.Length * 0.9)) Capacity = _size;
        }

        /// <summary>The items copied into array at arrayIndex, with Array.Copy's checks, which name its parameters as .NET's do.</summary>
        public void CopyTo(T[] array, int arrayIndex) => NativeCore.StaticArrayMembers.Copy(_items, 0, array, arrayIndex, _size);

        public T[] ToArray()
        {
            var array = new T[_size];
            for (int i = 0; i < _size; i++) array[i] = _items[i];
            return array;
        }

        // Sorts as .NET's Array.Sort does (NativeCore.ArraySort), so that equal items end where .NET's leave them (TO-DO "M6: Binder: SRM's Core Members").
        public void Sort() => Sort(0, _size, null);

        public void Sort(IComparer<T>? comparer) => Sort(0, _size, comparer);

        public void Sort(int index, int count, IComparer<T>? comparer)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Non-negative number required.");
            if (_size - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            NativeCore.ArraySort.Sort(_items, index, count, comparer);
            _version++;
        }

        public void Sort(Comparison<T> comparison)
        {
            if (comparison == null) throw new ArgumentNullException(nameof(comparison));
            NativeCore.ArraySort.Sort(_items, 0, _size, comparison);
            _version++;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        /// <summary>The array the items are in, for CollectionsMarshal.AsSpan.</summary>
        internal T[] Items => _items;

        bool ICollection<T>.IsReadOnly => false;

        /// <summary>
        /// The items in order, through the interface, as .NET 10's: the struct enumerator boxed (C# boxes it for this), so that
        /// it detects changes as the struct does, after the end too; an empty list's is .NET's shared empty enumerator. A new
        /// enumerator, which its caller frees.
        /// </summary>
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => _size == 0 ? new NativeCore.EmptyEnumerator<T>() : GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        // The non-generic IList and ICollection, as .NET's List<T> has them (TO-DO "M6: Non-Generic Collections in the Core").
        bool IList.IsFixedSize => false;

        bool IList.IsReadOnly => false;

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        object? IList.this[int index]
        {
            get => this[index];
            set => this[index] = NativeCore.NonGeneric.Cast<T>(value, "value");
        }

        int IList.Add(object? item)
        {
            Add(NativeCore.NonGeneric.Cast<T>(item, "item"));
            return _size - 1;
        }

        bool IList.Contains(object? item) => NativeCore.NonGeneric.IsCompatible<T>(item) && Contains((T)item!);

        int IList.IndexOf(object? item) => NativeCore.NonGeneric.IsCompatible<T>(item) ? IndexOf((T)item!) : -1;

        void IList.Insert(int index, object? item) => Insert(index, NativeCore.NonGeneric.Cast<T>(item, "item"));

        void IList.Remove(object? item)
        {
            if (NativeCore.NonGeneric.IsCompatible<T>(item)) Remove((T)item!);
        }

        void ICollection.CopyTo(Array array, int index)
        {
            NativeCore.NonGeneric.CopyChecks(array, index, _size, "destinationArray");
            if (!NativeCore.NonGeneric.Copied(this, array, index)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
        }

        /// <summary>
        /// An IEnumerator&lt;T&gt; as .NET 10's is (TO-DO "M6: Binder: Types II", "Native C#: List's Version and CopyTo's
        /// Names"): Current is the item MoveNext read, the default before the first item and after the last; MoveNext and
        /// Reset after a change of the list are an InvalidOperationException.
        /// </summary>
        public struct Enumerator : IEnumerator<T>
        {
            readonly List<T> _list;
            readonly int _version;
            // The index of the next item; -1 after the last.
            int _index;
            T _current;

            internal Enumerator(List<T> list)
            {
                _list = list;
                _version = list._version;
                _index = 0;
                _current = default!;
            }

            public T Current => _current;

            object? IEnumerator.Current => _index > 0 ? _current : throw new InvalidOperationException("Enumeration has either not started or has already finished.");

            public bool MoveNext()
            {
                if (_version != _list._version) throw new InvalidOperationException(Modified);
                if ((uint)_index < (uint)_list._size)
                {
                    _current = _list._items[_index];
                    _index++;
                    return true;
                }
                _current = default!;
                _index = -1;
                return false;
            }

            void IEnumerator.Reset()
            {
                if (_version != _list._version) throw new InvalidOperationException(Modified);
                _index = 0;
                _current = default!;
            }

            public void Dispose() { }
        }
    }

    /// <summary>
    /// Last in, first out, in an array sized as .NET's: 4 when the first item comes, then twice the size, or what
    /// EnsureCapacity asks for. Its enumerator gives the items from the top and detects a push, a pop and Clear, as .NET's
    /// (TO-DO "Native C#: Dictionary, HashSet, Queue and Stack: the Rest").
    /// </summary>
    public class Stack<T> : IReadOnlyCollection<T>, ICollection
    {
        T[] _items;
        int _size;
        int _version;

        public Stack() { _items = new T[0]; }

        public Stack(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            _items = new T[capacity];
        }

        /// <summary>
        /// The collection's items pushed in order, its last on top (TO-DO "Self-Hosting: .NET Members the Compiler Uses"):
        /// an array of a collection's count, as .NET's, or else one grown as the items come.
        /// </summary>
        public Stack(IEnumerable<T> collection)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            _items = NativeCore.CollectionArrays.Of(collection, out _size);
        }

        public int Count => _size;

        /// <summary>The items there is room for.</summary>
        public int Capacity => _items.Length;

        public void Push(T item)
        {
            if (_size == _items.Length) Grow(_size + 1);
            _items[_size] = item;
            _size++;
            _version++;
        }

        /// <summary>Room for at least capacity items: twice the size, 4 at first, or the capacity where that is more.</summary>
        void Grow(int capacity)
        {
            int size = _items.Length == 0 ? 4 : 2 * _items.Length;
            if ((uint)size > (uint)Array.MaxLength) size = Array.MaxLength;
            if (size < capacity) size = capacity;
            Resize(size);
        }

        void Resize(int size)
        {
            var items = new T[size];
            for (int i = 0; i < _size; i++) items[i] = _items[i];
            _items = items;
        }

        /// <summary>Room for capacity items, grown as a push grows it; the capacity then. Not a change an enumerator detects.</summary>
        public int EnsureCapacity(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            if (_items.Length < capacity) Grow(capacity);
            return _items.Length;
        }

        /// <summary>The array cut to the items where they fill less than 90% of it, as .NET's.</summary>
        public void TrimExcess()
        {
            if (_size < (int)(_items.Length * 0.9)) Resize(_size);
        }

        public void TrimExcess(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            ArgumentOutOfRangeException.ThrowIfLessThan(capacity, _size);
            if (capacity != _items.Length) Resize(capacity);
        }

        public T Pop()
        {
            if (_size == 0) throw new InvalidOperationException("Stack empty.");
            _size--;
            _version++;
            var item = _items[_size];
            _items[_size] = default!;
            return item;
        }

        public T Peek()
        {
            if (_size == 0) throw new InvalidOperationException("Stack empty.");
            return _items[_size - 1];
        }

        public bool TryPeek([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result)
        {
            result = _size == 0 ? default! : _items[_size - 1];
            return _size > 0;
        }

        public bool TryPop([System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T result)
        {
            if (_size == 0)
            {
                result = default!;
                return false;
            }
            result = Pop();
            return true;
        }

        public bool Contains(T item)
        {
            for (int i = 0; i < _size; i++)
                if (NativeCore.Equality.Same(_items[i], item)) return true;
            return false;
        }

        public void Clear()
        {
            for (int i = 0; i < _size; i++) _items[i] = default!;
            _size = 0;
            _version++;
        }

        /// <summary>The items from the top, the top at arrayIndex, as .NET's.</summary>
        public void CopyTo(T[] array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (arrayIndex < 0 || arrayIndex > array.Length) throw new ArgumentOutOfRangeException(nameof(arrayIndex), arrayIndex, NativeCore.NonGeneric.IndexOutOfSize);
            if (array.Length - arrayIndex < _size) throw new ArgumentException(NativeCore.NonGeneric.OffLength);
            for (int i = 0; i < _size; i++) array[arrayIndex + i] = _items[_size - 1 - i];
        }

        /// <summary>The items from the top.</summary>
        public T[] ToArray()
        {
            var items = new T[_size];
            for (int i = 0; i < _size; i++) items[i] = _items[_size - 1 - i];
            return items;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        const string Modified = "Collection was modified after the enumerator was instantiated.";

        /// <summary>As .NET 10's: the enumerator, boxed, or for an empty stack the empty enumerator, which a later push does not change (TO-DO "Native C#: The Surface Report's Rest").</summary>
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => _size == 0 ? new NativeCore.EmptyEnumerator<T>() : GetEnumerator();

        /// <summary>
        /// .NET's enumerator of a stack: the items from the top; Current is the default before the first and after the last,
        /// as .NET 10's; MoveNext and Reset after a change are an InvalidOperationException.
        /// </summary>
        public struct Enumerator : IEnumerator<T>
        {
            readonly Stack<T> _stack;
            readonly int _version;
            // -2 before the first, -1 after the last.
            int _index;
            T _current;

            internal Enumerator(Stack<T> stack)
            {
                _stack = stack;
                _version = stack._version;
                _index = -2;
                _current = default!;
            }

            public bool MoveNext()
            {
                if (_version != _stack._version) throw new InvalidOperationException(Modified);
                if (_index == -2)
                {
                    _index = _stack._size - 1;
                    if (_index < 0) return false;
                    _current = _stack._items[_index];
                    return true;
                }
                if (_index == -1) return false;
                if (--_index >= 0)
                {
                    _current = _stack._items[_index];
                    return true;
                }
                _current = default!;
                return false;
            }

            public T Current => _current;

            object? IEnumerator.Current => _current;

            void IEnumerator.Reset()
            {
                if (_version != _stack._version) throw new InvalidOperationException(Modified);
                _index = -2;
                _current = default!;
            }

            public void Dispose() { }
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        // The non-generic ICollection, as .NET's Stack<T> has it: the items from the top (TO-DO "M6: Non-Generic Collections in the Core").
        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        void ICollection.CopyTo(Array array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (arrayIndex < 0 || arrayIndex > array.Length) throw new ArgumentOutOfRangeException(nameof(arrayIndex), arrayIndex, NativeCore.NonGeneric.IndexOutOfSize);
            if (array.Length - arrayIndex < _size) throw new ArgumentException(NativeCore.NonGeneric.OffLength);
            if (!NativeCore.NonGeneric.Copied(this, array, arrayIndex)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible, nameof(array));
        }
    }

    /// <summary>
    /// A set of distinct items over the core's hash table, which it frees with itself; an ISet&lt;T&gt; as .NET's is, with its
    /// set operations (TO-DO "M6: Binder: Sets and Dictionaries"), and an IReadOnlySet&lt;T&gt; (TO-DO "M6: Binder: Types II").
    /// </summary>
    public class HashSet<T> : ISet<T>, IReadOnlyCollection<T>, IReadOnlySet<T>
    {
        readonly NativeCore.HashTable<T> _table;

        public HashSet() { _table = new NativeCore.HashTable<T>(); }

        /// <summary>Items compared by the comparer, which the set does not own; null for .NET's default equality.</summary>
        public HashSet(IEqualityComparer<T>? comparer) { _table = new NativeCore.HashTable<T>(comparer); }

        public HashSet(int capacity) : this(capacity, null) { }

        public HashSet(int capacity, IEqualityComparer<T>? comparer)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _table = new NativeCore.HashTable<T>(capacity, comparer);
        }

        public HashSet(IEnumerable<T> collection) : this(collection, null) { }

        /// <summary>
        /// A set of the collection's items, sized as .NET's makes it: a set of the same comparer copied as it is (HashTable.Clone),
        /// or else a table of the collection's count, trimmed where duplicates leave it more than three times their number.
        /// </summary>
        public HashSet(IEnumerable<T> collection, IEqualityComparer<T>? comparer)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            if (collection is HashSet<T> other && SameComparer(comparer, other))
            {
                _table = other._table.Clone(comparer);
                return;
            }
            int count = collection is ICollection<T> items ? items.Count : 0;
            _table = new NativeCore.HashTable<T>(count, comparer);
            foreach (var item in collection) _table.Add(item);
            if (_table.Count > 0 && _table.Capacity / _table.Count > 3) _table.Trim(_table.Count);
        }

        /// <summary>Whether a comparer given equals another set's, as .NET's Equals of comparers finds it (null: the default).</summary>
        static bool SameComparer(IEqualityComparer<T>? comparer, HashSet<T> other) =>
            (comparer ?? EqualityComparer<T>.Default).Equals(other.Comparer);

        public IEqualityComparer<T> Comparer => _table.Comparer ?? EqualityComparer<T>.Default;

        ~HashSet() { Object.Free(_table); }

        public int Count => _table.Count;

        /// <summary>The items there is room for, as .NET's: 0 until the first, then a prime of HashPrimes.</summary>
        public int Capacity => _table.Capacity;

        public bool Add(T item) => _table.Add(item);

        void ICollection<T>.Add(T item) => _table.Add(item);

        public bool Contains(T item) => _table.Find(item) >= 0;

        public bool Remove(T item) => _table.Remove(item);

        public void Clear() => _table.Clear();

        /// <summary>The set's item equal to a value, which the comparer may find equal without being the same.</summary>
        public bool TryGetValue(T equalValue, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T actualValue)
        {
            int entry = _table.Find(equalValue);
            actualValue = entry >= 0 ? _table.ItemAt(entry) : default!;
            return entry >= 0;
        }

        /// <summary>Room for capacity items, the table resized to .NET's prime; the capacity then. Not a change an enumerator detects, as in .NET.</summary>
        public int EnsureCapacity(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            return _table.EnsureCapacity(capacity);
        }

        public void TrimExcess() => _table.Trim(_table.Count);

        /// <summary>The items compacted, in their order, into a table of .NET's prime for capacity, where that is smaller.</summary>
        public void TrimExcess(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(capacity, Count);
            _table.Trim(capacity);
        }

        /// <summary>Nothing natively, where a set is not serialized: .NET's for a set not deserialized.</summary>
        public virtual void OnDeserialization(object? sender) { }

        /// <summary>
        /// A lookup of the set by items of another type, which its comparer compares with its own as .NET's
        /// IAlternateEqualityComparer (strings' comparers take spans of chars); an InvalidOperationException where it cannot.
        /// </summary>
        public AlternateLookup<TAlternate> GetAlternateLookup<TAlternate>() where TAlternate : allows ref struct
        {
            var comparer = _table.AlternateComparer<TAlternate>();
            if (comparer == null) throw new InvalidOperationException("The collection's comparer does not support the requested operation.");
            return new AlternateLookup<TAlternate>(this, comparer);
        }

        public bool TryGetAlternateLookup<TAlternate>(out AlternateLookup<TAlternate> lookup) where TAlternate : allows ref struct
        {
            var comparer = _table.AlternateComparer<TAlternate>();
            lookup = comparer == null ? default : new AlternateLookup<TAlternate>(this, comparer);
            return comparer != null;
        }

        /// <summary>.NET's lookup of a set by alternate items: an item added by one is the comparer's Create of it.</summary>
        public readonly struct AlternateLookup<TAlternate> where TAlternate : allows ref struct
        {
            readonly IAlternateEqualityComparer<TAlternate, T> _comparer;

            internal AlternateLookup(HashSet<T> set, IAlternateEqualityComparer<TAlternate, T> comparer)
            {
                Set = set;
                _comparer = comparer;
            }

            public HashSet<T> Set { get; }

            public bool Add(TAlternate item)
            {
                Set._table.AddAlternate(item, _comparer, out bool added);
                return added;
            }

            public bool Contains(TAlternate item) => Set._table.FindAlternate(item, _comparer) >= 0;

            public bool Remove(TAlternate item) => Set._table.RemoveAlternate(item, _comparer, out _) >= 0;

            public bool TryGetValue(TAlternate equalValue, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out T actualValue)
            {
                int entry = Set._table.FindAlternate(equalValue, _comparer);
                actualValue = entry >= 0 ? Set._table.ItemAt(entry) : default!;
                return entry >= 0;
            }
        }

        /// <summary>An equality of sets, as .NET's: the same items, by the sets' comparer where they share one, or else by the default equality.</summary>
        public static IEqualityComparer<HashSet<T>> CreateSetComparer() => new NativeCore.HashSetEqualityComparer<T>();

        public void CopyTo(T[] array) => CopyTo(array, 0, Count);

        public void CopyTo(T[] array, int arrayIndex) => CopyTo(array, arrayIndex, Count);

        /// <summary>At most count items, in the set's order, from arrayIndex on, with .NET's checks.</summary>
        public void CopyTo(T[] array, int arrayIndex, int count)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex, nameof(arrayIndex));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if (arrayIndex > array.Length || count > array.Length - arrayIndex) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
            for (int e = 0; e < _table.Entries && count != 0; e++)
                if (_table.IsUsed(e))
                {
                    array[arrayIndex++] = _table.ItemAt(e);
                    count--;
                }
        }

        /// <summary>Whether two sets have the same comparer and items: CreateSetComparer's test where they share one.</summary>
        internal bool SameItemsAs(HashSet<T> other)
        {
            if (Count != other.Count) return false;
            for (int e = 0; e < other._table.Entries; e++)
                if (other._table.IsUsed(e) && _table.Find(other._table.ItemAt(e)) < 0) return false;
            return true;
        }

        bool ICollection<T>.IsReadOnly => false;

        public void UnionWith(IEnumerable<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            foreach (var item in other) _table.Add(item);
        }

        public void ExceptWith(IEnumerable<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            foreach (var item in other) _table.Remove(item);
        }

        /// <summary>Only the items the other has too.</summary>
        public void IntersectWith(IEnumerable<T> other)
        {
            var others = Distinct(other);
            for (int e = 0; e < _table.Entries; e++)
                if (_table.IsUsed(e) && others.Find(_table.ItemAt(e)) < 0) _table.Remove(_table.ItemAt(e));
            Object.Free(others);
        }

        /// <summary>The items in one of the two only.</summary>
        public void SymmetricExceptWith(IEnumerable<T> other)
        {
            var others = Distinct(other);
            for (int e = 0; e < others.Entries; e++)
                if (others.IsUsed(e) && !_table.Remove(others.ItemAt(e))) _table.Add(others.ItemAt(e));
            Object.Free(others);
        }

        public bool Overlaps(IEnumerable<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            foreach (var item in other)
                if (_table.Find(item) >= 0) return true;
            return false;
        }

        public bool SetEquals(IEnumerable<T> other)
        {
            var others = Distinct(other);
            bool same = others.Count == _table.Count && Covers(others);
            Object.Free(others);
            return same;
        }

        public bool IsSubsetOf(IEnumerable<T> other)
        {
            var others = Distinct(other);
            bool subset = Within(others);
            Object.Free(others);
            return subset;
        }

        public bool IsProperSubsetOf(IEnumerable<T> other)
        {
            var others = Distinct(other);
            bool subset = others.Count > _table.Count && Within(others);
            Object.Free(others);
            return subset;
        }

        public bool IsSupersetOf(IEnumerable<T> other)
        {
            var others = Distinct(other);
            bool superset = Covers(others);
            Object.Free(others);
            return superset;
        }

        public bool IsProperSupersetOf(IEnumerable<T> other)
        {
            var others = Distinct(other);
            bool superset = _table.Count > others.Count && Covers(others);
            Object.Free(others);
            return superset;
        }

        /// <summary>The items that match removed; how many.</summary>
        public int RemoveWhere(Predicate<T> match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            int removed = 0;
            for (int e = 0; e < _table.Entries; e++)
                if (_table.IsUsed(e) && match(_table.ItemAt(e)) && _table.Remove(_table.ItemAt(e))) removed++;
            return removed;
        }

        /// <summary>The other's distinct items, compared as this set compares its own; the caller frees the table.</summary>
        NativeCore.HashTable<T> Distinct(IEnumerable<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            var others = new NativeCore.HashTable<T>(_table.Comparer);
            foreach (var item in other) others.Add(item);
            return others;
        }

        bool Covers(NativeCore.HashTable<T> others)
        {
            for (int e = 0; e < others.Entries; e++)
                if (others.IsUsed(e) && _table.Find(others.ItemAt(e)) < 0) return false;
            return true;
        }

        bool Within(NativeCore.HashTable<T> others)
        {
            for (int e = 0; e < _table.Entries; e++)
                if (_table.IsUsed(e) && others.Find(_table.ItemAt(e)) < 0) return false;
            return true;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        const string Modified = "Collection was modified; enumeration operation may not execute.";

        /// <summary>As .NET 10's: the enumerator, boxed, or for an empty set the empty enumerator, which a later add does not change (TO-DO "Native C#: The Surface Report's Rest").</summary>
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => Count == 0 ? new NativeCore.EmptyEnumerator<T>() : GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        /// <summary>
        /// .NET's enumerator of a set: the items in the table's order; Current is the default before the first and after
        /// the last, and IEnumerator's Current an InvalidOperationException there; MoveNext and Reset after an item added or
        /// a trim are an InvalidOperationException.
        /// </summary>
        public struct Enumerator : IEnumerator<T>
        {
            readonly HashSet<T> _set;
            readonly int _version;
            // The next entry to look at; past the last plus one once done.
            int _index;
            T _current;

            internal Enumerator(HashSet<T> set)
            {
                _set = set;
                _version = set._table.Version;
                _index = 0;
                _current = default!;
            }

            public bool MoveNext()
            {
                var table = _set._table;
                if (_version != table.Version) throw new InvalidOperationException(Modified);
                while (_index < table.Entries)
                {
                    int e = _index++;
                    if (table.IsUsed(e))
                    {
                        _current = table.ItemAt(e);
                        return true;
                    }
                }
                _index = table.Entries + 1;
                _current = default!;
                return false;
            }

            public T Current => _current;

            object? IEnumerator.Current
            {
                get
                {
                    if (_index == 0 || _index == _set._table.Entries + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
                    return _current;
                }
            }

            void IEnumerator.Reset()
            {
                if (_version != _set._table.Version) throw new InvalidOperationException(Modified);
                _index = 0;
                _current = default!;
            }

            public void Dispose() { }
        }
    }

    /// <summary>
    /// Keys mapped to values: the keys in the core's hash table, and each value at its key's entry. It enumerates its
    /// pairs, keys and values in the order the keys were added (until one is removed, as for HashSet&lt;T&gt;), and frees
    /// its table and its key and value collections with itself. A change while it is enumerated is not detected.
    /// </summary>
    public class Dictionary<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>, IDictionary where TKey : notnull
    {
        readonly NativeCore.HashTable<TKey> _keys;
        // The values at their keys' entries, as many as the table has room for once a key comes; null before, as the table
        // has no arrays before (TO-DO "Native C#: A Hash Table's Arrays Made at Its First Item"). Where a key is found, the
        // array is there: only Room, Clear and TrimExcess meet null. The places that make room for a key (Insert,
        // InsertHashed, AddRange, the alternate lookup's additions) test the values' length, 0 without them, kept beside them
        // (_room): natively a field compared with null, or copied to a local, is retained and released, which a refill of a
        // cleared dictionary, as Roslyn's pooled ones are, would pay at its first key.
        TValue[] _values = null!;
        int _room;

        public Dictionary() { _keys = new NativeCore.HashTable<TKey>(); }

        public Dictionary(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _keys = new NativeCore.HashTable<TKey>(capacity, null);
        }

        /// <summary>Keys compared by the comparer, which the dictionary does not own; null for .NET's default equality.</summary>
        public Dictionary(IEqualityComparer<TKey>? comparer) { _keys = new NativeCore.HashTable<TKey>(comparer); }

        public Dictionary(int capacity, IEqualityComparer<TKey>? comparer)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _keys = new NativeCore.HashTable<TKey>(capacity, comparer);
        }

        public Dictionary(IDictionary<TKey, TValue> dictionary) : this(dictionary, null) { }

        /// <summary>
        /// A copy of another dictionary's pairs, in its order, with keys compared by the comparer (TO-DO "M6: Binder: Sets and
        /// Dictionaries"), in a table of their count, as .NET's.
        /// </summary>
        public Dictionary(IDictionary<TKey, TValue> dictionary, IEqualityComparer<TKey>? comparer)
        {
            if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
            _keys = new NativeCore.HashTable<TKey>(dictionary.Count, comparer);
            AddRange(dictionary);
        }

        public Dictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection) : this(collection, null) { }

        /// <summary>The pairs in order, in a table of their count where they are a collection, as .NET's; a key twice is an ArgumentException.</summary>
        public Dictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection, IEqualityComparer<TKey>? comparer)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            int count = collection is ICollection<KeyValuePair<TKey, TValue>> pairs ? pairs.Count : 0;
            _keys = new NativeCore.HashTable<TKey>(count, comparer);
            AddRange(collection);
        }

        /// <summary>
        /// The pairs added in order, as .NET's AddRange adds them (TO-DO "Native C#: Dictionary Hashes a New Key Once"): another
        /// dictionary's, of the same comparer, copied with the hashes it has for them into entries in their order, its comparer
        /// not called; of another comparer, added from its entries; any other pairs added as they come, each key hashed once.
        /// Another dictionary is one of this type itself, not a class derived from it, whose pairs are added as they come, as
        /// .NET's (TO-DO "Native C#: The Other Dictionaries Hash a Key Once").
        /// </summary>
        void AddRange(IEnumerable<KeyValuePair<TKey, TValue>> pairs)
        {
            if (pairs.GetType() == typeof(Dictionary<TKey, TValue>))
            {
                var source = (Dictionary<TKey, TValue>)pairs;
                var keys = source._keys;
                if (keys.Count == 0) return;
                if (SameComparer(keys.Comparer, _keys.Comparer))
                {
                    for (int e = 0; e < keys.Entries; e++)
                        if (keys.IsUsed(e))
                        {
                            int entry = _keys.AddKnown(keys.ItemAt(e), keys.HashAt(e));
                            if (entry >= _room) Room();
                            _values[entry] = source._values[e];
                        }
                    return;
                }
                for (int e = 0; e < keys.Entries; e++)
                    if (keys.IsUsed(e)) Add(keys.ItemAt(e), source._values[e]);
                return;
            }
            foreach (var pair in pairs) Add(pair.Key, pair.Value);
        }

        /// <summary>Whether two dictionaries compare keys alike, as .NET's copy finds it: by the same comparer, or each by the default one (null).</summary>
        static bool SameComparer(IEqualityComparer<TKey>? left, IEqualityComparer<TKey>? right) =>
            left == right || (left == null || left == EqualityComparer<TKey>.Default) && (right == null || right == EqualityComparer<TKey>.Default);

        public IEqualityComparer<TKey> Comparer => _keys.Comparer ?? EqualityComparer<TKey>.Default;

        KeyCollection? _keyCollection;
        ValueCollection? _valueCollection;

        ~Dictionary()
        {
            Object.Free(_keys);
            Object.Free(_keyCollection);
            Object.Free(_valueCollection);
        }

        public int Count => _keys.Count;

        /// <summary>The value of a key: an entry of the table, the values kept at the same index.</summary>
        int EntryOf(TKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            return _keys.Find(key);
        }

        /// <summary>
        /// The entry of a key, added where it is not there (added), with a place for its value, the default: the key hashed
        /// once and compared with the keys of its hash, as .NET's TryInsert does (TO-DO "Native C#: Dictionary Hashes a New Key Once").
        /// </summary>
        int Insert(TKey key, out bool added)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            int entry = _keys.Insert(key, out added);
            if (entry >= _room) Room();
            return entry;
        }

        // ----- What ConcurrentDictionary, over a dictionary, asks of it to call a comparer as .NET's does (TO-DO "Native C#:
        // The Other Dictionaries Hash a Key Once"): a key hashed once by it, and entries found, added and removed by that
        // hash -----

        /// <summary>A key's hash, as the dictionary hashes it; a null key is an ArgumentNullException.</summary>
        internal int KeyHash(TKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            return _keys.HashOf(key);
        }

        internal int FindHashed(TKey key, int hash) => _keys.FindHashed(key, hash);

        /// <summary>The entry of a key of a hash, added where it is not there (added) with a place for its value, the default.</summary>
        internal int InsertHashed(TKey key, int hash, out bool added)
        {
            int entry = _keys.InsertHashed(key, hash, out added);
            if (entry >= _room) Room();
            return entry;
        }

        /// <summary>A used entry removed, its key not compared again.</summary>
        internal void RemoveAt(int entry)
        {
            _keys.RemoveAt(entry);
            _values[entry] = default!;
        }

        internal ref TValue ValueAt(int entry) => ref _values[entry];

        /// <summary>The values' array as large as the table: the values in their places, the first key's made.</summary>
        void Room()
        {
            var values = new TValue[_keys.Capacity];
            var old = _values;
            if (old != null)
                for (int i = 0; i < old.Length; i++) values[i] = old[i];
            _values = values;
            _room = values.Length;
        }

        public TValue this[TKey key]
        {
            get
            {
                var entry = EntryOf(key);
                if (entry < 0) throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
                return _values[entry];
            }
            set
            {
                int entry = Insert(key, out _);
                _values[entry] = value;
            }
        }

        public void Add(TKey key, TValue value)
        {
            int entry = Insert(key, out bool added);
            if (!added) throw new ArgumentException("An item with the same key has already been added. Key: " + key);
            _values[entry] = value;
        }

        public bool TryAdd(TKey key, TValue value)
        {
            int entry = Insert(key, out bool added);
            if (added) _values[entry] = value;
            return added;
        }

        public bool ContainsKey(TKey key) => EntryOf(key) >= 0;

        /// <summary>A reference to a key's value, the default added for a key not there (CollectionsMarshal.GetValueRefOrAddDefault); the key hashed once.</summary>
        internal ref TValue ValueRefOrAddDefault(TKey key, out bool exists)
        {
            int entry = Insert(key, out bool added);
            exists = !added;
            return ref _values[entry];
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            var entry = EntryOf(key);
            if (entry < 0)
            {
                value = default!;
                return false;
            }
            value = _values[entry];
            return true;
        }

        public bool Remove(TKey key) => Remove(key, out _);

        /// <summary>Whether the key was there, its value given and removed with it; the key hashed once, as .NET's.</summary>
        public bool Remove(TKey key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TValue value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            int entry = _keys.RemoveEntry(key);
            if (entry < 0)
            {
                value = default!;
                return false;
            }
            value = _values[entry];
            _values[entry] = default!;
            return true;
        }

        /// <summary>
        /// No keys, the size kept, as .NET's Clear: the values of the entries made so far cleared, those after them never set
        /// (a removal clears its value, a trim makes the array again). The whole array was cleared, through the field at each
        /// value, so that a table cleared for reuse after a large one paid for its size at each Clear, empty or not (the
        /// verifier's variables, a tenth of its time natively; TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at
        /// Speed"). A dictionary that never had a key has no values to clear.
        /// </summary>
        public void Clear()
        {
            int entries = _keys.Entries;
            _keys.Clear();
            var values = _values;
            if (values == null) return;
            int made = entries < values.Length ? entries : values.Length;
            for (int i = 0; i < made; i++) values[i] = default!;
        }

        /// <summary>Whether a key has the value, by .NET's default equality (TO-DO "M6: Binder: Dictionary and List Members").</summary>
        public bool ContainsValue(TValue value)
        {
            for (int e = 0; e < _keys.Entries; e++)
                if (_keys.IsUsed(e) && NativeCore.Equality.Same(_values[e], value)) return true;
            return false;
        }

        /// <summary>The pairs there is room for, as .NET's: 0 until the first, then a prime of HashPrimes.</summary>
        public int Capacity => _keys.Capacity;

        /// <summary>Room for capacity pairs, the table resized to .NET's prime; the capacity then. A change an enumerator detects where it grows, as in .NET.</summary>
        public int EnsureCapacity(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (_keys.Capacity >= capacity) return _keys.Capacity;
            _keys.Touch();
            return _keys.EnsureCapacity(capacity);
        }

        public void TrimExcess() => TrimExcess(Count);

        /// <summary>The pairs compacted, in their order, into a table of .NET's prime for capacity, where that is smaller.</summary>
        public void TrimExcess(int capacity)
        {
            if (capacity < Count) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (!_keys.Trims(capacity)) return;
            int size = NativeCore.HashPrimes.Get(capacity), placed = 0;
            var values = new TValue[size];
            for (int e = 0; e < _keys.Entries; e++)
                if (_keys.IsUsed(e)) values[placed++] = _values[e];
            _keys.Trim(capacity);
            _values = values;
            _room = size;
        }

        /// <summary>Nothing natively, where a dictionary is not serialized: .NET's for one not deserialized.</summary>
        public virtual void OnDeserialization(object? sender) { }

        /// <summary>
        /// A lookup of the dictionary by keys of another type, which its comparer compares with its own as .NET's
        /// IAlternateEqualityComparer (strings' comparers take spans of chars); an InvalidOperationException where it cannot.
        /// </summary>
        public AlternateLookup<TAlternateKey> GetAlternateLookup<TAlternateKey>() where TAlternateKey : notnull, allows ref struct
        {
            var comparer = _keys.AlternateComparer<TAlternateKey>();
            if (comparer == null) throw new InvalidOperationException("The collection's comparer does not support the requested operation.");
            return new AlternateLookup<TAlternateKey>(this, comparer);
        }

        public bool TryGetAlternateLookup<TAlternateKey>(out AlternateLookup<TAlternateKey> lookup) where TAlternateKey : notnull, allows ref struct
        {
            var comparer = _keys.AlternateComparer<TAlternateKey>();
            lookup = comparer == null ? default : new AlternateLookup<TAlternateKey>(this, comparer);
            return comparer != null;
        }

        /// <summary>.NET's lookup of a dictionary by alternate keys: a key added by one is the comparer's Create of it.</summary>
        public readonly struct AlternateLookup<TAlternateKey> where TAlternateKey : notnull, allows ref struct
        {
            readonly IAlternateEqualityComparer<TAlternateKey, TKey> _comparer;

            internal AlternateLookup(Dictionary<TKey, TValue> dictionary, IAlternateEqualityComparer<TAlternateKey, TKey> comparer)
            {
                Dictionary = dictionary;
                _comparer = comparer;
            }

            public Dictionary<TKey, TValue> Dictionary { get; }

            public TValue this[TAlternateKey key]
            {
                get
                {
                    int entry = Dictionary._keys.FindAlternate(key, _comparer);
                    if (entry < 0) throw new KeyNotFoundException("The given key '" + _comparer.Create(key) + "' was not present in the dictionary.");
                    return Dictionary._values[entry];
                }
                set
                {
                    int entry = Dictionary._keys.AddAlternate(key, _comparer, out _);
                    if (entry >= Dictionary._room) Dictionary.Room();
                    Dictionary._values[entry] = value;
                }
            }

            public bool ContainsKey(TAlternateKey key) => Dictionary._keys.FindAlternate(key, _comparer) >= 0;

            public bool TryAdd(TAlternateKey key, TValue value)
            {
                int entry = Dictionary._keys.AddAlternate(key, _comparer, out bool added);
                if (!added) return false;
                if (entry >= Dictionary._room) Dictionary.Room();
                Dictionary._values[entry] = value;
                return true;
            }

            public bool TryGetValue(TAlternateKey key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TValue value) => TryGetValue(key, out _, out value);

            public bool TryGetValue(TAlternateKey key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TKey actualKey, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TValue value)
            {
                int entry = Dictionary._keys.FindAlternate(key, _comparer);
                actualKey = entry >= 0 ? Dictionary._keys.ItemAt(entry) : default!;
                value = entry >= 0 ? Dictionary._values[entry] : default!;
                return entry >= 0;
            }

            public bool Remove(TAlternateKey key) => Remove(key, out _, out _);

            public bool Remove(TAlternateKey key, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TKey actualKey, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TValue value)
            {
                int entry = Dictionary._keys.RemoveAlternate(key, _comparer, out actualKey);
                value = entry >= 0 ? Dictionary._values[entry] : default!;
                if (entry >= 0) Dictionary._values[entry] = default!;
                return entry >= 0;
            }
        }

        /// <summary>The keys, a collection the dictionary makes once and frees with itself.</summary>
        public KeyCollection Keys
        {
            get
            {
                if (_keyCollection == null) _keyCollection = new KeyCollection(this);
                return _keyCollection;
            }
        }

        /// <summary>The values, a collection the dictionary makes once and frees with itself.</summary>
        public ValueCollection Values
        {
            get
            {
                if (_valueCollection == null) _valueCollection = new ValueCollection(this);
                return _valueCollection;
            }
        }

        ICollection<TKey> IDictionary<TKey, TValue>.Keys => Keys;
        ICollection<TValue> IDictionary<TKey, TValue>.Values => Values;
        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;
        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

        bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

        bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) =>
            TryGetValue(item.Key, out var value) && NativeCore.Equality.Same(value, item.Value);

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) =>
            TryGetValue(item.Key, out var value) && NativeCore.Equality.Same(value, item.Value) && Remove(item.Key);

        void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
        {
            Room(array, arrayIndex);
            for (int e = 0; e < _keys.Entries; e++)
                if (_keys.IsUsed(e)) array[arrayIndex++] = new KeyValuePair<TKey, TValue>(_keys.ItemAt(e), _values[e]);
        }

        /// <summary>Whether an array has room for the items from an index, as .NET's collections check it.</summary>
        void Room<T>(T[] array, int index)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            if (array.Length - index < Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        internal const string Modified = "Collection was modified; enumeration operation may not execute.";

        /// <summary>
        /// The items in the order of the keys, for foreach and as an IEnumerator&lt;T&gt; (a box), as .NET's (TO-DO "M6: Binder: Dictionary and List Members"): Current is
        /// the default before the first and after the last; MoveNext and Reset after a key added or a trim are an InvalidOperationException, as .NET's.
        /// </summary>
        public struct Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>
        {
            readonly Dictionary<TKey, TValue> _dictionary;
            readonly int _version;
            int _entry;

            internal Enumerator(Dictionary<TKey, TValue> dictionary)
            {
                _dictionary = dictionary;
                _version = dictionary._keys.Version;
                _entry = -1;
            }

            public bool MoveNext()
            {
                if (_version != _dictionary._keys.Version) throw new InvalidOperationException(Modified);
                while (++_entry < _dictionary._keys.Entries)
                    if (_dictionary._keys.IsUsed(_entry)) return true;
                _entry = _dictionary._keys.Entries;
                return false;
            }

            bool Started => _entry >= 0 && _entry < _dictionary._keys.Entries;

            public KeyValuePair<TKey, TValue> Current => Started ? new KeyValuePair<TKey, TValue>(_dictionary._keys.ItemAt(_entry), _dictionary._values[_entry]) : default!;

            object IEnumerator.Current => Started ? new KeyValuePair<TKey, TValue>(_dictionary._keys.ItemAt(_entry), _dictionary._values[_entry]) : throw new InvalidOperationException("Enumeration has either not started or has already finished.");

            void IEnumerator.Reset()
            {
                if (_version != _dictionary._keys.Version) throw new InvalidOperationException(Modified);
                _entry = -1;
            }

            public void Dispose() { }
        }

        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator()
        {
            int version = _keys.Version;
            for (int e = 0; ; e++)
            {
                if (version != _keys.Version) throw new InvalidOperationException(Modified);
                if (e >= _keys.Entries) yield break;
                if (_keys.IsUsed(e)) yield return new KeyValuePair<TKey, TValue>(_keys.ItemAt(e), _values[e]);
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<KeyValuePair<TKey, TValue>>)this).GetEnumerator();

        // The non-generic IDictionary and ICollection, as .NET's Dictionary has them (TO-DO "M6: Non-Generic Collections in the Core").
        bool IDictionary.IsFixedSize => false;

        bool IDictionary.IsReadOnly => false;

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        ICollection IDictionary.Keys => Keys;

        ICollection IDictionary.Values => Values;

        object? IDictionary.this[object key]
        {
            get => NativeCore.NonGeneric.IsKey<TKey>(key) && TryGetValue((TKey)key, out var value) ? value : null;
            set
            {
                var typed = NativeCore.NonGeneric.Entry<TKey, TValue>(key, value, false, out var item);
                this[typed] = item;
            }
        }

        void IDictionary.Add(object key, object? value)
        {
            var typed = NativeCore.NonGeneric.Entry<TKey, TValue>(key, value, false, out var item);
            Add(typed, item);
        }

        bool IDictionary.Contains(object key) => NativeCore.NonGeneric.IsKey<TKey>(key) && ContainsKey((TKey)key);

        IDictionaryEnumerator IDictionary.GetEnumerator() => new NativeCore.DictionaryEnumerator<TKey, TValue>(this, NativeCore.NonGeneric.Outside);

        void IDictionary.Remove(object key)
        {
            if (NativeCore.NonGeneric.IsKey<TKey>(key)) Remove((TKey)key);
        }

        void ICollection.CopyTo(Array array, int index)
        {
            NativeCore.NonGeneric.DictionaryChecks(array, index, Count, true);
            if (array is DictionaryEntry[] entries)
            {
                foreach (var pair in this) entries[index++] = new DictionaryEntry(pair.Key, pair.Value);
                return;
            }
            if (!NativeCore.NonGeneric.Copied(this, array, index)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
        }

        /// <summary>A dictionary's keys, in its order; read-only.</summary>
        public sealed class KeyCollection : ICollection<TKey>, IReadOnlyCollection<TKey>, ICollection
        {
            readonly Dictionary<TKey, TValue> _dictionary;

            internal KeyCollection(Dictionary<TKey, TValue> dictionary) { _dictionary = dictionary; }

            public int Count => _dictionary.Count;

            public bool Contains(TKey item) => _dictionary.ContainsKey(item);

            public void CopyTo(TKey[] array, int index)
            {
                _dictionary.Room(array, index);
                for (int e = 0; e < _dictionary._keys.Entries; e++)
                    if (_dictionary._keys.IsUsed(e)) array[index++] = _dictionary._keys.ItemAt(e);
            }

            bool ICollection<TKey>.IsReadOnly => true;

            void ICollection<TKey>.Add(TKey item) => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

            void ICollection<TKey>.Clear() => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

            bool ICollection<TKey>.Remove(TKey item) => throw new NotSupportedException("Mutating a key collection derived from a dictionary is not allowed.");

            public Enumerator GetEnumerator() => new Enumerator(_dictionary);

            /// <summary>
            /// The items in the order of the keys, for foreach and as an IEnumerator&lt;T&gt; (a box), as .NET's (TO-DO "M6: Binder: Dictionary and List Members"): Current is
            /// the default before the first and after the last; MoveNext and Reset after a key added or a trim are an InvalidOperationException, as .NET's.
            /// </summary>
            public struct Enumerator : IEnumerator<TKey>
            {
                readonly Dictionary<TKey, TValue> _dictionary;
                readonly int _version;
                int _entry;

                internal Enumerator(Dictionary<TKey, TValue> dictionary)
                {
                    _dictionary = dictionary;
                    _version = dictionary._keys.Version;
                    _entry = -1;
                }

                public bool MoveNext()
                {
                    if (_version != _dictionary._keys.Version) throw new InvalidOperationException(Modified);
                    while (++_entry < _dictionary._keys.Entries)
                        if (_dictionary._keys.IsUsed(_entry)) return true;
                    _entry = _dictionary._keys.Entries;
                    return false;
                }

                bool Started => _entry >= 0 && _entry < _dictionary._keys.Entries;

                public TKey Current => Started ? _dictionary._keys.ItemAt(_entry) : default!;

                object IEnumerator.Current => Started ? _dictionary._keys.ItemAt(_entry) : throw new InvalidOperationException("Enumeration has either not started or has already finished.");

                void IEnumerator.Reset()
                {
                    if (_version != _dictionary._keys.Version) throw new InvalidOperationException(Modified);
                    _entry = -1;
                }

                public void Dispose() { }
            }

            IEnumerator<TKey> IEnumerable<TKey>.GetEnumerator()
            {
                int version = _dictionary._keys.Version;
                for (int e = 0; ; e++)
                {
                    if (version != _dictionary._keys.Version) throw new InvalidOperationException(Modified);
                    if (e >= _dictionary._keys.Entries) yield break;
                    if (_dictionary._keys.IsUsed(e)) yield return _dictionary._keys.ItemAt(e);
                }
            }

            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<TKey>)this).GetEnumerator();

            // The non-generic ICollection, as .NET's has it (TO-DO "M6: Non-Generic Collections in the Core").
            bool ICollection.IsSynchronized => false;

            object ICollection.SyncRoot => _dictionary;

            void ICollection.CopyTo(Array array, int index)
            {
                NativeCore.NonGeneric.DictionaryChecks(array, index, Count, true);
                if (!NativeCore.NonGeneric.Copied(this, array, index)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
            }
        }

        /// <summary>A dictionary's values, in the order of its keys; read-only.</summary>
        public sealed class ValueCollection : ICollection<TValue>, IReadOnlyCollection<TValue>, ICollection
        {
            readonly Dictionary<TKey, TValue> _dictionary;

            internal ValueCollection(Dictionary<TKey, TValue> dictionary) { _dictionary = dictionary; }

            public int Count => _dictionary.Count;

            public void CopyTo(TValue[] array, int index)
            {
                _dictionary.Room(array, index);
                for (int e = 0; e < _dictionary._keys.Entries; e++)
                    if (_dictionary._keys.IsUsed(e)) array[index++] = _dictionary._values[e];
            }

            bool ICollection<TValue>.IsReadOnly => true;

            bool ICollection<TValue>.Contains(TValue item)
            {
                for (int e = 0; e < _dictionary._keys.Entries; e++)
                    if (_dictionary._keys.IsUsed(e) && NativeCore.Equality.Same(_dictionary._values[e], item)) return true;
                return false;
            }

            void ICollection<TValue>.Add(TValue item) => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

            void ICollection<TValue>.Clear() => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

            bool ICollection<TValue>.Remove(TValue item) => throw new NotSupportedException("Mutating a value collection derived from a dictionary is not allowed.");

            public Enumerator GetEnumerator() => new Enumerator(_dictionary);

            /// <summary>
            /// The items in the order of the keys, for foreach and as an IEnumerator&lt;T&gt; (a box), as .NET's (TO-DO "M6: Binder: Dictionary and List Members"): Current is
            /// the default before the first and after the last; MoveNext and Reset after a key added or a trim are an InvalidOperationException, as .NET's.
            /// </summary>
            public struct Enumerator : IEnumerator<TValue>
            {
                readonly Dictionary<TKey, TValue> _dictionary;
                readonly int _version;
                int _entry;

                internal Enumerator(Dictionary<TKey, TValue> dictionary)
                {
                    _dictionary = dictionary;
                    _version = dictionary._keys.Version;
                    _entry = -1;
                }

                public bool MoveNext()
                {
                    if (_version != _dictionary._keys.Version) throw new InvalidOperationException(Modified);
                    while (++_entry < _dictionary._keys.Entries)
                        if (_dictionary._keys.IsUsed(_entry)) return true;
                    _entry = _dictionary._keys.Entries;
                    return false;
                }

                bool Started => _entry >= 0 && _entry < _dictionary._keys.Entries;

                public TValue Current => Started ? _dictionary._values[_entry] : default!;

                object IEnumerator.Current => Started ? _dictionary._values[_entry] : throw new InvalidOperationException("Enumeration has either not started or has already finished.");

                void IEnumerator.Reset()
                {
                    if (_version != _dictionary._keys.Version) throw new InvalidOperationException(Modified);
                    _entry = -1;
                }

                public void Dispose() { }
            }

            IEnumerator<TValue> IEnumerable<TValue>.GetEnumerator()
            {
                int version = _dictionary._keys.Version;
                for (int e = 0; ; e++)
                {
                    if (version != _dictionary._keys.Version) throw new InvalidOperationException(Modified);
                    if (e >= _dictionary._keys.Entries) yield break;
                    if (_dictionary._keys.IsUsed(e)) yield return _dictionary._values[e];
                }
            }

            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<TValue>)this).GetEnumerator();

            // The non-generic ICollection, as .NET's has it (TO-DO "M6: Non-Generic Collections in the Core").
            bool ICollection.IsSynchronized => false;

            object ICollection.SyncRoot => _dictionary;

            void ICollection.CopyTo(Array array, int index)
            {
                NativeCore.NonGeneric.DictionaryChecks(array, index, Count, true);
                if (!NativeCore.NonGeneric.Copied(this, array, index)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
            }
        }
    }
}

namespace NativeCore
{
    /// <summary>
    /// HashSet&lt;T&gt;.CreateSetComparer's equality of sets, as .NET's HashSetEqualityComparer: the same set, or two sets of the
    /// same comparer with the same items, or else every item of the second equal to one of the first by the default
    /// equality; hashed by the exclusive or of the items' hashes. Any two of them are equal.
    /// </summary>
    sealed class HashSetEqualityComparer<T> : System.Collections.Generic.IEqualityComparer<System.Collections.Generic.HashSet<T>?>
    {
        public bool Equals(System.Collections.Generic.HashSet<T>? x, System.Collections.Generic.HashSet<T>? y)
        {
            if ((object?)x == y) return true;
            if (x == null || y == null) return false;
            if (x.Comparer.Equals(y.Comparer)) return x.SameItemsAs(y);
            foreach (T yi in y)
            {
                bool found = false;
                foreach (T xi in x)
                    if (Equality.Same(yi, xi))
                    {
                        found = true;
                        break;
                    }
                if (!found) return false;
            }
            return true;
        }

        public int GetHashCode(System.Collections.Generic.HashSet<T>? obj)
        {
            int hashCode = 0;
            if (obj != null)
                foreach (T t in obj)
                    if (t != null) hashCode ^= t.GetHashCode();
            return hashCode;
        }

        public override bool Equals(object? obj) => obj is HashSetEqualityComparer<T>;

        public override int GetHashCode() => System.Collections.Generic.EqualityComparer<T>.Default.GetHashCode();
    }
}
