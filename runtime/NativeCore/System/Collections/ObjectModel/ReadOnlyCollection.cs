// .NET's ReadOnlyCollection<T> in the native core (TO-DO "M6: Binder: .NET Exceptions"): a read-only view of a list,
// which it does not own; its changes throw NotSupportedException, as .NET's do. AggregateException's InnerExceptions.
#nullable enable

namespace System.Collections.ObjectModel
{
    using System.Collections.Generic;
    public class ReadOnlyCollection<T> : IList<T>, IReadOnlyList<T>, IList
    {
        readonly IList<T> _list;
        static ReadOnlyCollection<T>? s_empty;

        /// <summary>An empty collection, one for each T, made when first asked for and kept, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public static ReadOnlyCollection<T> Empty
        {
            get
            {
                if (s_empty == null) { long outside = NativeCore.Lasting.Begin(); s_empty = new ReadOnlyCollection<T>(Array.Empty<T>()); NativeCore.Lasting.End(outside); }
                return s_empty;
            }
        }

        public ReadOnlyCollection(IList<T> list)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            _list = list;
        }

        public int Count => _list.Count;

        public T this[int index] => _list[index];

        public bool Contains(T value) => _list.Contains(value);

        public void CopyTo(T[] array, int index) => _list.CopyTo(array, index);

        public int IndexOf(T value) => _list.IndexOf(value);

        public IEnumerator<T> GetEnumerator() => _list.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        T IList<T>.this[int index]
        {
            get => _list[index];
            set => throw new NotSupportedException("Collection is read-only.");
        }

        bool ICollection<T>.IsReadOnly => true;

        void ICollection<T>.Add(T value) => throw new NotSupportedException("Collection is read-only.");

        void ICollection<T>.Clear() => throw new NotSupportedException("Collection is read-only.");

        void IList<T>.Insert(int index, T value) => throw new NotSupportedException("Collection is read-only.");

        bool ICollection<T>.Remove(T value) => throw new NotSupportedException("Collection is read-only.");

        void IList<T>.RemoveAt(int index) => throw new NotSupportedException("Collection is read-only.");

        // The non-generic IList and ICollection, as .NET's has them: read-only, locked on the list's own lock (TO-DO "M6: Non-Generic Collections in the Core").
        bool IList.IsFixedSize => true;

        bool IList.IsReadOnly => true;

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => _list is ICollection collection ? collection.SyncRoot : this;

        object? IList.this[int index]
        {
            get => _list[index];
            set => throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);
        }

        int IList.Add(object? value) => throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);

        void IList.Clear() => throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);

        bool IList.Contains(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) && Contains((T)value!);

        int IList.IndexOf(object? value) => NativeCore.NonGeneric.IsCompatible<T>(value) ? IndexOf((T)value!) : -1;

        void IList.Insert(int index, object? value) => throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);

        void IList.Remove(object? value) => throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);

        void IList.RemoveAt(int index) => throw new NotSupportedException(NativeCore.NonGeneric.ReadOnly);

        void ICollection.CopyTo(Array array, int index)
        {
            NativeCore.NonGeneric.DictionaryChecks(array, index, Count, false);
            if (!NativeCore.NonGeneric.Copied(_list, array, index)) throw new ArgumentException(NativeCore.NonGeneric.Incompatible);
        }
    }
}
