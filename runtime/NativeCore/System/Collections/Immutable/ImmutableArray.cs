// The native core's ImmutableArray<T> and its builder (M3; TO-DO "M6: Binder: ImmutableArray"): .NET's struct over an
// array that nobody changes once it is made, a default value (IsDefault) without one, and a mutable builder that
// makes them. Items are compared with Equals, as .NET's default comparer compares them (NativeCore.Equality), or with
// a comparer given. Two arrays are equal when they hold the same array, as in .NET. It implements .NET's interfaces,
// which programs convert it to, as .NET's does: read-only, the changes of IList<T> throwing NotSupportedException; the
// non-generic ones are extern. Collection expressions build it through Create.
#nullable enable
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Collections.Immutable
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    [CollectionBuilder(typeof(ImmutableArray), "Create")]
    public readonly struct ImmutableArray<T> : IReadOnlyList<T>, IList<T>, IList
    {
        internal readonly T[]? array;

        internal ImmutableArray(T[]? items) { array = items; }

        /// <summary>An empty array; a property here, since a generic type's static initialization runs no code yet.</summary>
        public static ImmutableArray<T> Empty => new ImmutableArray<T>(new T[0]);

        public T this[int index] => array![index];

        public int Length => array!.Length;

        public bool IsDefault => array == null;

        public bool IsEmpty => array!.Length == 0;

        public bool IsDefaultOrEmpty => array == null || array.Length == 0;

        /// <summary>Whether both hold the same array, or neither holds one: .NET compares the arrays, not their items.</summary>
        public static bool operator ==(ImmutableArray<T> left, ImmutableArray<T> right) => (object?)left.array == (object?)right.array;

        public static bool operator !=(ImmutableArray<T> left, ImmutableArray<T> right) => (object?)left.array != (object?)right.array;

        /// <summary>As the operator above, a null one being the default one.</summary>
        public static bool operator ==(ImmutableArray<T>? left, ImmutableArray<T>? right) =>
            (object?)left.GetValueOrDefault().array == (object?)right.GetValueOrDefault().array;

        public static bool operator !=(ImmutableArray<T>? left, ImmutableArray<T>? right) =>
            (object?)left.GetValueOrDefault().array != (object?)right.GetValueOrDefault().array;

        public bool Equals(ImmutableArray<T> other) => (object?)array == (object?)other.array;

        public override bool Equals(object? obj) => obj is ImmutableArray<T> other && (object?)array == (object?)other.array;

        public override int GetHashCode() => array == null ? 0 : array.GetHashCode();

        public int IndexOf(T item) => IndexOf(item, 0, Length, null);

        public int IndexOf(T item, int startIndex) => IndexOf(item, startIndex, Length - startIndex, null);

        public int IndexOf(T item, int startIndex, int count) => IndexOf(item, startIndex, count, null);

        public int IndexOf(T item, int startIndex, IEqualityComparer<T>? equalityComparer) => IndexOf(item, startIndex, Length - startIndex, equalityComparer);

        /// <summary>The first index in the range whose item equals this one, by the comparer or by Equals; -1 for none.</summary>
        public int IndexOf(T item, int startIndex, int count, IEqualityComparer<T>? equalityComparer)
        {
            var items = array!;
            if (count == 0 && startIndex == 0) return -1;
            if ((uint)startIndex >= (uint)items.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (count < 0 || startIndex + count > items.Length) throw new ArgumentOutOfRangeException(nameof(count), "Count must be positive and count must refer to a location within the string/array/collection.");
            for (int i = startIndex; i < startIndex + count; i++)
                if (equalityComparer == null ? NativeCore.Equality.Same(items[i], item) : equalityComparer.Equals(items[i], item)) return i;
            return -1;
        }

        public int LastIndexOf(T item) => Length == 0 ? -1 : LastIndexOf(item, Length - 1, Length, null);

        public int LastIndexOf(T item, int startIndex) => Length == 0 && startIndex == 0 ? -1 : LastIndexOf(item, startIndex, startIndex + 1, null);

        public int LastIndexOf(T item, int startIndex, int count) => LastIndexOf(item, startIndex, count, null);

        /// <summary>The last index in the range that ends at startIndex whose item equals this one; -1 for none.</summary>
        public int LastIndexOf(T item, int startIndex, int count, IEqualityComparer<T>? equalityComparer)
        {
            var items = array!;
            if (startIndex == 0 && count == 0) return -1;
            if ((uint)startIndex >= (uint)items.Length) throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (count < 0 || startIndex - count + 1 < 0) throw new ArgumentOutOfRangeException(nameof(count), "Count must be positive and count must refer to a location within the string/array/collection.");
            for (int i = startIndex; i > startIndex - count; i--)
                if (equalityComparer == null ? NativeCore.Equality.Same(items[i], item) : equalityComparer.Equals(items[i], item)) return i;
            return -1;
        }

        public bool Contains(T item) => IndexOf(item) >= 0;

        public bool Contains(T item, IEqualityComparer<T>? equalityComparer) => Length != 0 && IndexOf(item, 0, Length, equalityComparer) >= 0;

        public Enumerator GetEnumerator() => new Enumerator(array!);

        int IReadOnlyCollection<T>.Count => array!.Length;

        /// <summary>The array's enumerator (C# boxes the struct for this); a default ImmutableArray has none.</summary>
        IEnumerator<T> IEnumerable<T>.GetEnumerator()
        {
            if (array == null) throw new InvalidOperationException("This operation cannot be performed on a default instance of ImmutableArray<T>.  Consider initializing the array, or checking the ImmutableArray<T>.IsDefault property.");
            return ((IEnumerable<T>)array).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        T IList<T>.this[int index]
        {
            get => array![index];
            set => throw new NotSupportedException("Specified method is not supported.");
        }

        int ICollection<T>.Count => array!.Length;

        bool ICollection<T>.IsReadOnly => true;

        int IList<T>.IndexOf(T item) => IndexOf(item);

        bool ICollection<T>.Contains(T item) => IndexOf(item) >= 0;

        void ICollection<T>.CopyTo(T[] destination, int destinationIndex) => CopyTo(destination, destinationIndex);

        void IList<T>.Insert(int index, T item) => throw new NotSupportedException("Specified method is not supported.");

        void IList<T>.RemoveAt(int index) => throw new NotSupportedException("Specified method is not supported.");

        // The non-generic IList and ICollection, as .NET's has them: read-only, and not to be locked on (TO-DO "M6: Non-Generic Collections in the Core").
        bool IList.IsFixedSize => true;

        bool IList.IsReadOnly => true;

        int ICollection.Count => array!.Length;

        bool ICollection.IsSynchronized => true;

        object ICollection.SyncRoot => throw new NotSupportedException("Specified method is not supported.");

        object? IList.this[int index]
        {
            get => array![index];
            set => throw new NotSupportedException("Specified method is not supported.");
        }

        int IList.Add(object? value) => throw new NotSupportedException("Specified method is not supported.");

        void IList.Clear() => throw new NotSupportedException("Specified method is not supported.");

        // null is an element too where T holds it, a reference or a T? (TO-DO "M6: Binder: the Platform's Stages").
        bool IList.Contains(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) && IndexOf((T)value!) >= 0;

        int IList.IndexOf(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) ? IndexOf((T)value!) : -1;

        void IList.Insert(int index, object? value) => throw new NotSupportedException("Specified method is not supported.");

        void IList.Remove(object? value) => throw new NotSupportedException("Specified method is not supported.");

        void IList.RemoveAt(int index) => throw new NotSupportedException("Specified method is not supported.");

        void ICollection.CopyTo(Array destination, int destinationIndex)
        {
            NativeCore.NonGeneric.CopyChecks(destination, destinationIndex, array!.Length, "destinationArray");
            if (!NativeCore.NonGeneric.Copied(array!, destination, destinationIndex)) throw new ArrayTypeMismatchException(NativeCore.NonGeneric.Mismatch);
        }

        void ICollection<T>.Add(T item) => throw new NotSupportedException("Specified method is not supported.");

        void ICollection<T>.Clear() => throw new NotSupportedException("Specified method is not supported.");

        bool ICollection<T>.Remove(T item) => throw new NotSupportedException("Specified method is not supported.");

        public Builder ToBuilder()
        {
            var builder = new Builder(Length);
            builder.AddRange(this);
            return builder;
        }

        /// <summary>A copy of the items; internal, since .NET's ImmutableArray<T> has none (LINQ's ToArray takes its place).</summary>
        internal T[] ToArray()
        {
            var items = array!;
            var copy = new T[items.Length];
            for (int i = 0; i < items.Length; i++) copy[i] = items[i];
            return copy;
        }

        public void CopyTo(T[] destination) => CopyTo(0, destination, 0, Length);

        public void CopyTo(T[] destination, int destinationIndex) => CopyTo(0, destination, destinationIndex, Length);

        public void CopyTo(int sourceIndex, T[] destination, int destinationIndex, int length)
        {
            var items = array!;
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (sourceIndex < 0 || destinationIndex < 0 || length < 0 || sourceIndex > items.Length - length || destinationIndex > destination.Length - length)
                throw new ArgumentException("Destination array was not long enough. Check the destination index, length, and the array's lower bounds.");
            for (int i = 0; i < length; i++) destination[destinationIndex + i] = items[sourceIndex + i];
        }

        public void CopyTo(Span<T> destination) => new ReadOnlySpan<T>(array!).CopyTo(destination);

        public ReadOnlySpan<T> AsSpan() => new ReadOnlySpan<T>(array);

        public ReadOnlySpan<T> AsSpan(int start, int length) => new ReadOnlySpan<T>(array, start, length);

        public ReadOnlyMemory<T> AsMemory() => new ReadOnlyMemory<T>(array);

        /// <summary>A new array of the items with the changes made; each of these leaves this one as it is.</summary>
        public ImmutableArray<T> Add(T item) => Insert(Length, item);

        public ImmutableArray<T> Insert(int index, T item)
        {
            var items = array!;
            if ((uint)index > (uint)items.Length) throw new ArgumentOutOfRangeException(nameof(index), "Index must be within the bounds of the List.");
            var copy = new T[items.Length + 1];
            for (int i = 0; i < index; i++) copy[i] = items[i];
            copy[index] = item;
            for (int i = index; i < items.Length; i++) copy[i + 1] = items[i];
            return new ImmutableArray<T>(copy);
        }

        public ImmutableArray<T> AddRange(ImmutableArray<T> items) => InsertRange(Length, items);

        public ImmutableArray<T> AddRange(ImmutableArray<T> items, int length) => InsertRange(Length, new ImmutableArray<T>(items.array!).Slice(0, length));

        public ImmutableArray<T> AddRange(T[] items) => InsertRange(Length, items);

        public ImmutableArray<T> AddRange(T[] items, int length)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if (length < 0 || length > items.Length) throw new ArgumentOutOfRangeException(nameof(length));
            return InsertRange(Length, ImmutableArray.Create(items, 0, length));
        }

        public ImmutableArray<T> AddRange(IEnumerable<T> items) => InsertRange(Length, items);

        public ImmutableArray<T> AddRange<TDerived>(ImmutableArray<TDerived> items) where TDerived : T
        {
            var added = items.array!;
            var copy = new T[added.Length];
            for (int i = 0; i < added.Length; i++) copy[i] = added[i];
            return InsertRange(Length, new ImmutableArray<T>(copy));
        }

        public ImmutableArray<T> AddRange<TDerived>(TDerived[] items) where TDerived : T
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            var copy = new T[items.Length];
            for (int i = 0; i < items.Length; i++) copy[i] = items[i];
            return InsertRange(Length, new ImmutableArray<T>(copy));
        }

        public ImmutableArray<T> AddRange(ReadOnlySpan<T> items) => InsertRange(Length, new ImmutableArray<T>(items.ToArray()));

        public ImmutableArray<T> InsertRange(int index, ImmutableArray<T> items)
        {
            var self = array!;
            var added = items.array!;
            if ((uint)index > (uint)self.Length) throw new ArgumentOutOfRangeException(nameof(index), "Index must be within the bounds of the List.");
            if (self.Length == 0) return items;
            if (added.Length == 0) return this;
            var copy = new T[self.Length + added.Length];
            for (int i = 0; i < index; i++) copy[i] = self[i];
            for (int i = 0; i < added.Length; i++) copy[index + i] = added[i];
            for (int i = index; i < self.Length; i++) copy[added.Length + i] = self[i];
            return new ImmutableArray<T>(copy);
        }

        public ImmutableArray<T> InsertRange(int index, T[] items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            return InsertRange(index, ImmutableArray.Create(items, 0, items.Length));
        }

        public ImmutableArray<T> InsertRange(int index, IEnumerable<T> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            var added = ImmutableArray.CreateRange(items);
            return InsertRange(index, added);
        }

        public ImmutableArray<T> SetItem(int index, T item)
        {
            var items = array!;
            if ((uint)index >= (uint)items.Length) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
            var copy = ToArray();
            copy[index] = item;
            return new ImmutableArray<T>(copy);
        }

        public ImmutableArray<T> Replace(T oldValue, T newValue) => Replace(oldValue, newValue, null);

        public ImmutableArray<T> Replace(T oldValue, T newValue, IEqualityComparer<T>? equalityComparer)
        {
            var index = Length == 0 ? -1 : IndexOf(oldValue, 0, Length, equalityComparer);
            if (index < 0) throw new ArgumentException("Cannot find the old value", nameof(oldValue));
            return SetItem(index, newValue);
        }

        public ImmutableArray<T> Remove(T item) => Remove(item, null);

        public ImmutableArray<T> Remove(T item, IEqualityComparer<T>? equalityComparer)
        {
            var index = Length == 0 ? -1 : IndexOf(item, 0, Length, equalityComparer);
            return index < 0 ? this : RemoveAt(index);
        }

        public ImmutableArray<T> RemoveAt(int index) => RemoveRange(index, 1);

        public ImmutableArray<T> RemoveRange(int index, int length)
        {
            var items = array!;
            if ((uint)index > (uint)items.Length) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (length < 0 || index > items.Length - length) throw new ArgumentOutOfRangeException(nameof(length), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (length == 0) return this;
            var copy = new T[items.Length - length];
            for (int i = 0; i < index; i++) copy[i] = items[i];
            for (int i = index + length; i < items.Length; i++) copy[i - length] = items[i];
            return new ImmutableArray<T>(copy);
        }

        public ImmutableArray<T> RemoveAll(Predicate<T> match)
        {
            var items = array!;
            if (match == null) throw new ArgumentNullException(nameof(match));
            int kept = 0;
            for (int i = 0; i < items.Length; i++)
                if (!match(items[i])) kept++;
            if (kept == items.Length) return this;
            var copy = new T[kept];
            kept = 0;
            for (int i = 0; i < items.Length; i++)
                if (!match(items[i])) copy[kept++] = items[i];
            return new ImmutableArray<T>(copy);
        }

        public ImmutableArray<T> Clear() => Empty;

        public ImmutableArray<T> Slice(int start, int length)
        {
            var items = array!;
            if ((uint)start > (uint)items.Length || (uint)length > (uint)(items.Length - start)) throw new ArgumentOutOfRangeException();
            return ImmutableArray.Create(items, start, length);
        }

        /// <summary>A sorted copy, sorted as Array.Sort sorts (NativeCore.ArraySort); this one when it is sorted already.</summary>
        public ImmutableArray<T> Sort() => Sort(0, Length, (IComparer<T>?)null);

        public ImmutableArray<T> Sort(IComparer<T>? comparer) => Sort(0, Length, comparer);

        public ImmutableArray<T> Sort(Comparison<T> comparison)
        {
            if (comparison == null) throw new ArgumentNullException(nameof(comparison));
            var comparer = new NativeCore.ComparisonComparer<T>(comparison);
            var sorted = Sort(0, Length, comparer);
            Object.Free(comparer);
            return sorted;
        }

        public ImmutableArray<T> Sort(int index, int count, IComparer<T>? comparer)
        {
            var items = array!;
            if (index < 0 || count < 0 || index > items.Length - count) throw new ArgumentOutOfRangeException(nameof(index));
            var order = comparer ?? Comparer<T>.Default;
            // .NET copies only when an item is out of order.
            for (int i = index + 1; i < index + count; i++)
                if (order.Compare(items[i - 1], items[i]) > 0)
                {
                    var copy = ToArray();
                    NativeCore.ArraySort.Sort(copy, index, count, order);
                    return new ImmutableArray<T>(copy);
                }
            return this;
        }

        /// <summary>
        /// The items as an array of a base type: the same array as .NET's, when its type is a class's. Natively an array of
        /// interface references is not the array of classes it holds (its elements are pairs), so they are copied.
        /// </summary>
        public static ImmutableArray<T> CastUp<TDerived>(ImmutableArray<TDerived> items) where TDerived : class, T =>
            new ImmutableArray<T>(items.array == null ? null : ImmutableArray.ArrayAs<TDerived, T>(items.array));

        /// <summary>The same array as one of another element type, or the default array when it is not one (.NET's `as`).</summary>
        public ImmutableArray<TOther> As<TOther>() where TOther : class =>
            new ImmutableArray<TOther>(array == null ? null : ImmutableArray.ArrayAs<T, TOther>(array));

        /// <summary>The same array as one of another element type, or InvalidCastException when it is not one.</summary>
        public ImmutableArray<TOther> CastArray<TOther>() where TOther : class
        {
            if (array == null) return default;
            return new ImmutableArray<TOther>(ImmutableArray.ArrayAs<T, TOther>(array) ?? throw new InvalidCastException("Unable to cast the array to one of '" + typeof(TOther).ToString() + "'."));
        }

        /// <summary>The items that are of a type, in order.</summary>
        public IEnumerable<TResult> OfType<TResult>()
        {
            var items = array!;
            for (int i = 0; i < items.Length; i++)
                if ((object?)items[i] is TResult result) yield return result;
        }

        /// <summary>The array's items one by one; Current before the first MoveNext fails, as an index out of range.</summary>
        public struct Enumerator
        {
            readonly T[] _array;
            int _index;

            internal Enumerator(T[] array)
            {
                _array = array;
                _index = -1;
            }

            public T Current => _array[_index];

            public bool MoveNext()
            {
                _index++;
                return _index < _array.Length;
            }
        }

        /// <summary>A growing array of items, which ToImmutable copies and MoveToImmutable hands over; a list, as .NET's is.</summary>
        public sealed class Builder : IList<T>, IReadOnlyList<T>
        {
            T[] _elements;
            int _count;

            internal Builder(int capacity)
            {
                if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity), "Non-negative number required.");
                _elements = new T[capacity];
            }

            public int Count
            {
                get => _count;
                set
                {
                    if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.");
                    Reserve(value);
                    // A shorter builder forgets the items past its count, as .NET's does.
                    for (int i = value; i < _count; i++) _elements[i] = default!;
                    _count = value;
                }
            }

            public int Capacity
            {
                get => _elements.Length;
                set
                {
                    if (value < _count) throw new ArgumentOutOfRangeException(nameof(value), "Capacity was less than the current size.");
                    var elements = new T[value];
                    for (int i = 0; i < _count; i++) elements[i] = _elements[i];
                    _elements = elements;
                }
            }

            public T this[int index]
            {
                get
                {
                    if (index < 0 || index >= _count) throw new IndexOutOfRangeException();
                    return _elements[index];
                }
                set
                {
                    if (index < 0 || index >= _count) throw new IndexOutOfRangeException();
                    _elements[index] = value;
                }
            }

            void Reserve(int count)
            {
                if (count <= _elements.Length) return;
                var size = _elements.Length * 2;
                if (size < count) size = count;
                if (size < 4) size = 4;
                var elements = new T[size];
                for (int i = 0; i < _count; i++) elements[i] = _elements[i];
                _elements = elements;
            }

            public void Add(T item)
            {
                Reserve(_count + 1);
                _elements[_count] = item;
                _count++;
            }

            public void AddRange(ImmutableArray<T> items) => AddRange(items, items.Length);

            public void AddRange(ImmutableArray<T> items, int length)
            {
                var source = items.array!;
                if (length < 0 || length > source.Length) throw new ArgumentOutOfRangeException(nameof(length));
                Reserve(_count + length);
                for (int i = 0; i < length; i++) _elements[_count + i] = source[i];
                _count += length;
            }

            public void AddRange<TDerived>(ImmutableArray<TDerived> items) where TDerived : T
            {
                var source = items.array!;
                Reserve(_count + source.Length);
                for (int i = 0; i < source.Length; i++) _elements[_count + i] = source[i];
                _count += source.Length;
            }

            public void AddRange(T[] items)
            {
                if (items == null) throw new ArgumentNullException(nameof(items));
                AddRange(items, items.Length);
            }

            public void AddRange(T[] items, int length)
            {
                if (items == null) throw new ArgumentNullException(nameof(items));
                if (length < 0 || length > items.Length) throw new ArgumentOutOfRangeException(nameof(length));
                Reserve(_count + length);
                for (int i = 0; i < length; i++) _elements[_count + i] = items[i];
                _count += length;
            }

            public void AddRange<TDerived>(TDerived[] items) where TDerived : T
            {
                if (items == null) throw new ArgumentNullException(nameof(items));
                Reserve(_count + items.Length);
                for (int i = 0; i < items.Length; i++) _elements[_count + i] = items[i];
                _count += items.Length;
            }

            public void AddRange(Builder items)
            {
                Reserve(_count + items._count);
                for (int i = 0; i < items._count; i++) _elements[_count + i] = items._elements[i];
                _count += items._count;
            }

            public void AddRange<TDerived>(ImmutableArray<TDerived>.Builder items) where TDerived : T
            {
                Reserve(_count + items.Count);
                for (int i = 0; i < items.Count; i++) _elements[_count + i] = items[i];
                _count += items.Count;
            }

            public void AddRange(ReadOnlySpan<T> items)
            {
                Reserve(_count + items.Length);
                for (int i = 0; i < items.Length; i++) _elements[_count + i] = items[i];
                _count += items.Length;
            }

            public void AddRange(IEnumerable<T> items)
            {
                if (items == null) throw new ArgumentNullException(nameof(items));
                foreach (var item in items) Add(item);
            }

            public void Clear()
            {
                for (int i = 0; i < _count; i++) _elements[i] = default!;
                _count = 0;
            }

            public int IndexOf(T item) => IndexOf(item, 0, _count, null);

            public int IndexOf(T item, int startIndex) => IndexOf(item, startIndex, _count - startIndex, null);

            public int IndexOf(T item, int startIndex, int count) => IndexOf(item, startIndex, count, null);

            public int IndexOf(T item, int startIndex, IEqualityComparer<T>? equalityComparer) => IndexOf(item, startIndex, _count - startIndex, equalityComparer);

            public int IndexOf(T item, int startIndex, int count, IEqualityComparer<T>? equalityComparer)
            {
                if (count == 0 && startIndex == 0) return -1;
                if ((uint)startIndex >= (uint)_count) throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
                if (count < 0 || startIndex + count > _count) throw new ArgumentOutOfRangeException(nameof(count), "Count must be positive and count must refer to a location within the string/array/collection.");
                for (int i = startIndex; i < startIndex + count; i++)
                    if (equalityComparer == null ? NativeCore.Equality.Same(_elements[i], item) : equalityComparer.Equals(_elements[i], item)) return i;
                return -1;
            }

            public int LastIndexOf(T item)
            {
                for (int i = _count - 1; i >= 0; i--)
                    if (NativeCore.Equality.Same(_elements[i], item)) return i;
                return -1;
            }

            public bool Contains(T item) => IndexOf(item) >= 0;

            public void Insert(int index, T item)
            {
                if (index < 0 || index > _count) throw new ArgumentOutOfRangeException(nameof(index), "Index must be within the bounds of the List.");
                Reserve(_count + 1);
                for (int i = _count; i > index; i--) _elements[i] = _elements[i - 1];
                _elements[index] = item;
                _count++;
            }

            public void InsertRange(int index, ImmutableArray<T> items)
            {
                if (index < 0 || index > _count) throw new ArgumentOutOfRangeException(nameof(index), "Index must be within the bounds of the List.");
                var source = items.array!;
                Reserve(_count + source.Length);
                for (int i = _count - 1; i >= index; i--) _elements[i + source.Length] = _elements[i];
                for (int i = 0; i < source.Length; i++) _elements[index + i] = source[i];
                _count += source.Length;
            }

            public void RemoveAt(int index)
            {
                if (index < 0 || index >= _count) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
                for (int i = index; i < _count - 1; i++) _elements[i] = _elements[i + 1];
                _count--;
                _elements[_count] = default!;
            }

            public void RemoveRange(int index, int length)
            {
                if (index < 0 || length < 0 || index > _count - length) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
                for (int i = index + length; i < _count; i++) _elements[i - length] = _elements[i];
                for (int i = _count - length; i < _count; i++) _elements[i] = default!;
                _count -= length;
            }

            public bool Remove(T element)
            {
                var index = IndexOf(element);
                if (index < 0) return false;
                RemoveAt(index);
                return true;
            }

            public void RemoveAll(Predicate<T> match)
            {
                if (match == null) throw new ArgumentNullException(nameof(match));
                int kept = 0;
                for (int i = 0; i < _count; i++)
                    if (!match(_elements[i])) _elements[kept++] = _elements[i];
                for (int i = kept; i < _count; i++) _elements[i] = default!;
                _count = kept;
            }

            public void Reverse()
            {
                for (int i = 0, j = _count - 1; i < j; i++, j--)
                {
                    var item = _elements[i];
                    _elements[i] = _elements[j];
                    _elements[j] = item;
                }
            }

            /// <summary>Sorted in place as Array.Sort sorts (NativeCore.ArraySort).</summary>
            public void Sort() => NativeCore.ArraySort.Sort(_elements, 0, _count, (IComparer<T>?)null);

            public void Sort(IComparer<T>? comparer) => NativeCore.ArraySort.Sort(_elements, 0, _count, comparer);

            public void Sort(Comparison<T> comparison) => NativeCore.ArraySort.Sort(_elements, 0, _count, comparison);

            public void Sort(int index, int count, IComparer<T>? comparer)
            {
                if (index < 0 || count < 0 || index > _count - count) throw new ArgumentOutOfRangeException(nameof(index));
                NativeCore.ArraySort.Sort(_elements, index, count, comparer);
            }

            public void CopyTo(T[] array) => CopyTo(array, 0);

            public void CopyTo(T[] array, int index)
            {
                if (array == null) throw new ArgumentNullException(nameof(array));
                if (index < 0 || index > array.Length - _count) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
                for (int i = 0; i < _count; i++) array[index + i] = _elements[i];
            }

            public T[] ToArray()
            {
                var copy = new T[_count];
                for (int i = 0; i < _count; i++) copy[i] = _elements[i];
                return copy;
            }

            public ImmutableArray<T> ToImmutable() => _count == 0 ? Empty : new ImmutableArray<T>(ToArray());

            /// <summary>The items as an immutable array without a copy, when Count is Capacity; the builder is then empty.</summary>
            public ImmutableArray<T> MoveToImmutable()
            {
                if (_count != _elements.Length) throw new InvalidOperationException("MoveToImmutable can only be performed when Count equals Capacity.");
                var items = _elements;
                _elements = new T[0];
                _count = 0;
                return new ImmutableArray<T>(items);
            }

            /// <summary>The items as an immutable array, the builder then empty: without a copy when Count is Capacity.</summary>
            public ImmutableArray<T> DrainToImmutable()
            {
                var items = _count == _elements.Length ? _elements : ToArray();
                _elements = new T[0];
                _count = 0;
                return new ImmutableArray<T>(items);
            }

            /// <summary>The items, in order, as .NET's builder gives them.</summary>
            public IEnumerator<T> GetEnumerator()
            {
                for (int i = 0; i < _count; i++) yield return _elements[i];
            }

            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

            bool ICollection<T>.IsReadOnly => false;
        }
    }

    /// <summary>The static members that make immutable arrays; ToImmutableArray of a sequence is NativeCoreImmutableExtensions'.</summary>
    public static class ImmutableArray
    {
        public static ImmutableArray<T> Create<T>() => ImmutableArray<T>.Empty;

        public static ImmutableArray<T> Create<T>(T item)
        {
            var items = new T[1];
            items[0] = item;
            return new ImmutableArray<T>(items);
        }

        public static ImmutableArray<T> Create<T>(T item1, T item2)
        {
            var items = new T[2];
            items[0] = item1;
            items[1] = item2;
            return new ImmutableArray<T>(items);
        }

        public static ImmutableArray<T> Create<T>(T item1, T item2, T item3)
        {
            var items = new T[3];
            items[0] = item1;
            items[1] = item2;
            items[2] = item3;
            return new ImmutableArray<T>(items);
        }

        public static ImmutableArray<T> Create<T>(T item1, T item2, T item3, T item4)
        {
            var items = new T[4];
            items[0] = item1;
            items[1] = item2;
            items[2] = item3;
            items[3] = item4;
            return new ImmutableArray<T>(items);
        }

        public static ImmutableArray<T> Create<T>(params T[]? items)
        {
            if (items == null || items.Length == 0) return ImmutableArray<T>.Empty;
            var copy = new T[items.Length];
            for (int i = 0; i < items.Length; i++) copy[i] = items[i];
            return new ImmutableArray<T>(copy);
        }

        /// <summary>A copy of the span's items: what a collection expression of an ImmutableArray&lt;T&gt; makes ([CollectionBuilder]).</summary>
        public static ImmutableArray<T> Create<T>(ReadOnlySpan<T> items) => items.IsEmpty ? ImmutableArray<T>.Empty : new ImmutableArray<T>(items.ToArray());

        public static ImmutableArray<T> Create<T>(Span<T> items) => items.IsEmpty ? ImmutableArray<T>.Empty : new ImmutableArray<T>(items.ToArray());

        public static ImmutableArray<T> Create<T>(T[] items, int start, int length)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            if ((uint)start > (uint)items.Length) throw new ArgumentOutOfRangeException(nameof(start), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if ((uint)length > (uint)(items.Length - start)) throw new ArgumentOutOfRangeException(nameof(length), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (length == 0) return ImmutableArray<T>.Empty;
            var copy = new T[length];
            for (int i = 0; i < length; i++) copy[i] = items[start + i];
            return new ImmutableArray<T>(copy);
        }

        public static ImmutableArray<T> Create<T>(ImmutableArray<T> items, int start, int length)
        {
            var source = items.array!;
            if (start == 0 && length == source.Length) return items;
            return Create(source, start, length);
        }

        public static ImmutableArray<T>.Builder CreateBuilder<T>() => new ImmutableArray<T>.Builder(8);

        public static ImmutableArray<T>.Builder CreateBuilder<T>(int initialCapacity) => new ImmutableArray<T>.Builder(initialCapacity);

        public static ImmutableArray<T> CreateRange<T>(IEnumerable<T> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            var list = new List<T>(items);
            var array = list.Count == 0 ? ImmutableArray<T>.Empty : new ImmutableArray<T>(list.ToArray());
            Object.Free(list);
            return array;
        }

        public static ImmutableArray<TResult> CreateRange<TSource, TResult>(ImmutableArray<TSource> items, Func<TSource, TResult> selector) =>
            CreateRange(items, 0, items.Length, selector);

        public static ImmutableArray<TResult> CreateRange<TSource, TResult>(ImmutableArray<TSource> items, int start, int length, Func<TSource, TResult> selector)
        {
            var source = items.array!;
            if (selector == null) throw new ArgumentNullException(nameof(selector));
            if ((uint)start > (uint)source.Length || (uint)length > (uint)(source.Length - start)) throw new ArgumentOutOfRangeException();
            if (length == 0) return ImmutableArray<TResult>.Empty;
            var mapped = new TResult[length];
            for (int i = 0; i < length; i++) mapped[i] = selector(source[start + i]);
            return new ImmutableArray<TResult>(mapped);
        }

        public static ImmutableArray<TResult> CreateRange<TSource, TArg, TResult>(ImmutableArray<TSource> items, Func<TSource, TArg, TResult> selector, TArg arg) =>
            CreateRange(items, 0, items.Length, selector, arg);

        public static ImmutableArray<TResult> CreateRange<TSource, TArg, TResult>(ImmutableArray<TSource> items, int start, int length, Func<TSource, TArg, TResult> selector, TArg arg)
        {
            var source = items.array!;
            if (selector == null) throw new ArgumentNullException(nameof(selector));
            if ((uint)start > (uint)source.Length || (uint)length > (uint)(source.Length - start)) throw new ArgumentOutOfRangeException();
            if (length == 0) return ImmutableArray<TResult>.Empty;
            var mapped = new TResult[length];
            for (int i = 0; i < length; i++) mapped[i] = selector(source[start + i], arg);
            return new ImmutableArray<TResult>(mapped);
        }

        public static int BinarySearch<T>(this ImmutableArray<T> array, T value) => BinarySearch(array, 0, array.Length, value, null);
        public static int BinarySearch<T>(this ImmutableArray<T> array, T value, IComparer<T>? comparer) => BinarySearch(array, 0, array.Length, value, comparer);
        public static int BinarySearch<T>(this ImmutableArray<T> array, int index, int length, T value) => BinarySearch(array, index, length, value, null);

        /// <summary>Array.BinarySearch: the index of an item the comparer finds equal, else the complement of where it would go.</summary>
        public static int BinarySearch<T>(this ImmutableArray<T> array, int index, int length, T value, IComparer<T>? comparer)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Non-negative number required.");
            if (array.Length - index < length) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            var order = comparer ?? Comparer<T>.Default;
            int lo = index, hi = index + length - 1;
            while (lo <= hi)
            {
                int i = lo + ((hi - lo) >> 1);
                int c = order.Compare(array[i], value);
                if (c == 0) return i;
                if (c < 0) lo = i + 1;
                else hi = i - 1;
            }
            return ~lo;
        }

        public static ImmutableArray<T> ToImmutableArray<T>(this ImmutableArray<T>.Builder builder) => builder.ToImmutable();

        /// <summary>
        /// The array as one of another element type, as .NET's `as TTo[]` sees it: the same array when its type is one of
        /// that element type or of a class derived from it. Natively an array of interface references (pairs, twice the
        /// size of a class reference) is not the array of classes it holds, nor one of another interface's, so between
        /// those the items are copied when each converts. Null otherwise.
        /// </summary>
        internal static TTo[]? ArrayAs<TFrom, TTo>(TFrom[] items)
        {
            if ((object)items is TTo[] same) return same;
            if (default(TFrom) != null || NativeCore.Intrinsics.SizeOf<TFrom>() == NativeCore.Intrinsics.SizeOf<object>()
                && NativeCore.Intrinsics.SizeOf<TTo>() == NativeCore.Intrinsics.SizeOf<object>()) return null;
            var copy = new TTo[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                object? item = items[i];
                if (item is TTo converted) copy[i] = converted;
                else if (item != null) return null;
            }
            return copy;
        }
    }

    /// <summary>
    /// .NET's ImmutableInterlocked for the core's immutable arrays (its dictionaries' members are in ImmutableDictionary.cs):
    /// without threads, as the core's Interlocked is, a plain read, comparison and store of the variable.
    /// </summary>
    public static partial class ImmutableInterlocked
    {
        /// <summary>Sets the variable to the value when it holds the default array; whether it did.</summary>
        public static bool InterlockedInitialize<T>(ref ImmutableArray<T> location, ImmutableArray<T> value)
        {
            if (!location.IsDefault) return false;
            location = value;
            return true;
        }

        /// <summary>The variable's array, which it sets to the value when that is the comparand's.</summary>
        public static ImmutableArray<T> InterlockedCompareExchange<T>(ref ImmutableArray<T> location, ImmutableArray<T> value, ImmutableArray<T> comparand)
        {
            var original = location;
            if (original == comparand) location = value;
            return original;
        }

        public static ImmutableArray<T> InterlockedExchange<T>(ref ImmutableArray<T> location, ImmutableArray<T> value)
        {
            var original = location;
            location = value;
            return original;
        }

        /// <summary>The variable set to what the transformer makes of it; whether that is another array.</summary>
        public static bool Update<T>(ref ImmutableArray<T> location, Func<ImmutableArray<T>, ImmutableArray<T>> transformer)
        {
            var original = location;
            var updated = transformer(original);
            if (original == updated) return false;
            location = updated;
            return true;
        }

        public static bool Update<T, TArg>(ref ImmutableArray<T> location, Func<ImmutableArray<T>, TArg, ImmutableArray<T>> transformer, TArg transformerArgument)
        {
            var original = location;
            var updated = transformer(original, transformerArgument);
            if (original == updated) return false;
            location = updated;
            return true;
        }
    }
}

namespace System.Runtime.InteropServices
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    /// <summary>.NET's ImmutableCollectionsMarshal for the core's ImmutableArray&lt;T&gt;: the array it holds, without a copy.</summary>
    public static class ImmutableCollectionsMarshal
    {
        public static System.Collections.Immutable.ImmutableArray<T> AsImmutableArray<T>(T[]? array) => new System.Collections.Immutable.ImmutableArray<T>(array);

        public static T[]? AsArray<T>(System.Collections.Immutable.ImmutableArray<T> array) => array.array;
    }
}

/// <summary>
/// ImmutableArray's extension methods of a sequence, in the global namespace (NativeCoreImmutableExtensions, as for the
/// dictionaries): .NET's of the same signature in System.Collections.Immutable would make a call ambiguous (CS0121).
/// </summary>
public static partial class NativeCoreImmutableExtensions
{
    public static System.Collections.Immutable.ImmutableArray<T> ToImmutableArray<T>(this System.Collections.Generic.IEnumerable<T> items) =>
        System.Collections.Immutable.ImmutableArray.CreateRange(items);

    public static System.Collections.Immutable.ImmutableArray<T> ToImmutableArray<T>(this System.ReadOnlySpan<T> items) =>
        System.Collections.Immutable.ImmutableArray.Create(items);

    public static System.Collections.Immutable.ImmutableArray<T> ToImmutableArray<T>(this System.Span<T> items) =>
        System.Collections.Immutable.ImmutableArray.Create(items);
}
