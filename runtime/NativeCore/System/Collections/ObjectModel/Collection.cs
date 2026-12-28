// .NET's Collection<T> in the native core (TO-DO "Native C#: PriorityQueue, SortedSet, SortedList and LinkedList"): a list
// that a program derives from to see its changes, through the protected virtual InsertItem, SetItem, RemoveItem and
// ClearItems, ported from .NET 10's code with its checks, exceptions and messages. Made without a list, it makes a
// List<T> and frees it with itself; made over a list, it does not own that list.
// .NET's ICollection.CopyTo refuses up front an array whose element type and T are not assignable either way; natively
// (no runtime type relations) the array's own store check refuses such an array at the first item it cannot hold, so an
// array of an unrelated reference type is refused only once an item that is not null is stored in it.
#nullable enable

namespace System.Collections.ObjectModel
{
    using System.Collections.Generic;

    public class Collection<T> : IList<T>, IList, IReadOnlyList<T>
    {
        readonly IList<T> items;
        readonly List<T>? _owned;

        public Collection()
        {
            _owned = new List<T>();
            items = _owned;
        }

        /// <summary>A collection over the list, which it does not own: its changes are the list's.</summary>
        public Collection(IList<T> list)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            items = list;
        }

        ~Collection() { Object.Free(_owned); }

        public int Count => items.Count;

        protected IList<T> Items => items;

        public T this[int index]
        {
            get => items[index];
            set
            {
                if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
                if ((uint)index >= (uint)items.Count) throw new ArgumentOutOfRangeException(nameof(index), IndexMustBeLess);
                SetItem(index, value);
            }
        }

        const string IndexMustBeLess = "Index was out of range. Must be non-negative and less than the size of the collection.";

        public void Add(T item)
        {
            if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
            int index = items.Count;
            InsertItem(index, item);
        }

        public void Clear()
        {
            if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
            ClearItems();
        }

        public void CopyTo(T[] array, int index) => items.CopyTo(array, index);

        public bool Contains(T item) => items.Contains(item);

        public IEnumerator<T> GetEnumerator() => items.GetEnumerator();

        public int IndexOf(T item) => items.IndexOf(item);

        public void Insert(int index, T item)
        {
            if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
            if ((uint)index > (uint)items.Count) throw new ArgumentOutOfRangeException(nameof(index), NativeCore.NonGeneric.IndexOutOfSize);
            InsertItem(index, item);
        }

        public bool Remove(T item)
        {
            if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
            int index = items.IndexOf(item);
            if (index < 0) return false;
            RemoveItem(index);
            return true;
        }

        public void RemoveAt(int index)
        {
            if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
            if ((uint)index >= (uint)items.Count) throw new ArgumentOutOfRangeException(nameof(index), IndexMustBeLess);
            RemoveItem(index);
        }

        protected virtual void ClearItems() => items.Clear();

        protected virtual void InsertItem(int index, T item) => items.Insert(index, item);

        protected virtual void RemoveItem(int index) => items.RemoveAt(index);

        protected virtual void SetItem(int index, T item) => items[index] = item;

        bool ICollection<T>.IsReadOnly => items.IsReadOnly;

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)items).GetEnumerator();

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => items is ICollection collection ? collection.SyncRoot : this;

        void ICollection.CopyTo(Array array, int index)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.");
            if (array.GetLowerBound(0) != 0) throw new ArgumentException("The lower bound of target array must be zero.");
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), NativeCore.NonGeneric.NonNegative);
            if (array.Length - index < Count) throw new ArgumentException(NativeCore.NonGeneric.NotLongEnough);
            if (array is T[] tArray)
            {
                items.CopyTo(tArray, index);
                return;
            }
            if (array is not object?[] objects) throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
            int count = items.Count;
            try
            {
                for (int i = 0; i < count; i++) objects[index++] = items[i];
            }
            catch (ArrayTypeMismatchException)
            {
                throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
            }
        }

        object? IList.this[int index]
        {
            get => items[index];
            set => this[index] = NativeCore.NonGeneric.Cast<T>(value, nameof(value));
        }

        bool IList.IsReadOnly => items.IsReadOnly;

        bool IList.IsFixedSize => items is IList list ? list.IsFixedSize : items.IsReadOnly;

        int IList.Add(object? value)
        {
            if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
            Add(NativeCore.NonGeneric.Cast<T>(value, nameof(value)));
            return Count - 1;
        }

        bool IList.Contains(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) && Contains((T)value!);

        int IList.IndexOf(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) ? IndexOf((T)value!) : -1;

        void IList.Insert(int index, object? value)
        {
            if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
            Insert(index, NativeCore.NonGeneric.Cast<T>(value, nameof(value)));
        }

        void IList.Remove(object? value)
        {
            if (items.IsReadOnly) throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
            if (NativeCore.NonGeneric.IsCompatible<T>(value)) Remove((T)value!);
        }
    }
}
