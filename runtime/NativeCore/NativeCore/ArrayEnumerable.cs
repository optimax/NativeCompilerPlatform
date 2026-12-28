// Arrays as IEnumerable<T> (Documents/architecture/enumerables-v1-draft.md, section 4): the function their table calls
// for GetEnumerator, and their enumerator; and the functions of arrays as the collection interfaces. The frontend leaves out the explicit implementations of the non-generic
// IEnumerator's members, which nothing natively can call.
#nullable enable

namespace NativeCore
{
    using System.Collections;
    using System.Collections.Generic;
    static class ArrayEnumerable
    {
        /// <summary>IEnumerable&lt;T&gt;.GetEnumerator() of an array: a new enumerator, a box, freed with its last reference.</summary>
        public static IEnumerator<T> GetEnumerator<T>(T[] array) => new ArrayEnumerator<T>(array);

        /// <summary>IEnumerable.GetEnumerator() of an array (TO-DO "M6: Binder: Non-Generic Interfaces"): the same enumerator, as an IEnumerator.</summary>
        public static System.Collections.IEnumerator GetNonGenericEnumerator<T>(T[] array) => new ArrayEnumerator<T>(array);
    }

    /// <summary>
    /// Arrays as IReadOnlyCollection&lt;T&gt;, IReadOnlyList&lt;T&gt;, ICollection&lt;T&gt; and IList&lt;T&gt;: the functions their
    /// tables call (NativeCore.For in the frontend), as .NET's arrays have them: fixed in size, so what would add or
    /// remove throws NotSupportedException, read-only as a collection, an index out of range throwing
    /// ArgumentOutOfRangeException, and IndexOf and Contains with .NET's default equality.
    /// </summary>
    static class ArrayCollection
    {
        const string FixedSize = "Collection was of a fixed size.";

        public static int Count<T>(T[] array) => array.Length;

        public static bool IsReadOnly<T>(T[] array) => true;

        public static T Item<T>(T[] array, int index)
        {
            if ((uint)index >= (uint)array.Length) throw OutOfRange();
            return array[index];
        }

        public static void SetItem<T>(T[] array, int index, T value)
        {
            if ((uint)index >= (uint)array.Length) throw OutOfRange();
            array[index] = value;
        }

        static System.ArgumentOutOfRangeException OutOfRange() =>
            new System.ArgumentOutOfRangeException("index", "Index was out of range. Must be non-negative and less than the size of the collection.");

        public static int IndexOf<T>(T[] array, T item)
        {
            for (int i = 0; i < array.Length; i++)
                if (Equality.Same(array[i], item)) return i;
            return -1;
        }

        public static bool Contains<T>(T[] array, T item) => IndexOf(array, item) >= 0;

        public static void CopyTo<T>(T[] array, T[] destination, int index)
        {
            if (destination == null) throw new System.ArgumentNullException("destinationArray");
            if (index < 0) throw new System.ArgumentOutOfRangeException("destinationIndex", "Number was less than the array's lower bound in the first dimension.");
            if (destination.Length - index < array.Length) throw new System.ArgumentException("Destination array was not long enough. Check the destination index, length, and the array's lower bounds.", "destinationArray");
            for (int i = 0; i < array.Length; i++) destination[index + i] = array[i];
        }

        public static void Add<T>(T[] array, T item) => throw new System.NotSupportedException(FixedSize);

        public static void Clear<T>(T[] array) => throw new System.NotSupportedException(FixedSize);

        public static bool Remove<T>(T[] array, T item) => throw new System.NotSupportedException(FixedSize);

        public static void Insert<T>(T[] array, int index, T item) => throw new System.NotSupportedException(FixedSize);

        public static void RemoveAt<T>(T[] array, int index) => throw new System.NotSupportedException(FixedSize);

        // The non-generic ICollection and IList, as .NET's arrays have them (TO-DO "M6: Non-Generic Collections in the Core"): fixed in size but not
        // read-only, an element set as SetValue sets it, and IndexOf and Contains by the value's Equals.
        public static object SyncRoot<T>(T[] array) => array;

        public static bool IsSynchronized<T>(T[] array) => false;

        public static bool IsFixedSize<T>(T[] array) => true;

        public static bool IsReadOnlyList<T>(T[] array) => false;

        /// <summary>ICloneable's Clone, as .NET's array's (TO-DO "Native C#: Arrays' Last Gaps"): Array.Clone, a new array of its type at run time.</summary>
        public static object CloneObject<T>(T[] array) => ArrayMembers.Clone(array);

        /// <summary>ICollection's CopyTo, as .NET's: the array's Array.CopyTo, which copies between element types as Array.Copy does.</summary>
        public static void NonGenericCopyTo<T>(T[] array, System.Array destination, int index) => ArrayMembers.CopyTo(array, destination, index);

        public static object? ItemObject<T>(T[] array, int index) => array[index];

        /// <summary>
        /// IList's setter, as .NET's SetValue: the index checked first, a value of the element type stored, null as the
        /// element type's zero (a Nullable's null; TO-DO "Native C#: Array's Static Members"), another value as SetWidened takes it.
        /// </summary>
        public static void SetItemObject<T>(T[] array, int index, object? value)
        {
            if ((uint)index >= (uint)array.Length) throw new System.IndexOutOfRangeException();
            if (value is T item) array[index] = item;
            else if (value == null) array[index] = default!;
            else ArrayMembers.SetWidened(array, value, index);
        }

        public static int AddObject<T>(T[] array, object? value) => throw new System.NotSupportedException(FixedSize);

        public static void ClearItems<T>(T[] array)
        {
            for (int i = 0; i < array.Length; i++) array[i] = default!;
        }

        public static int IndexOfObject<T>(T[] array, object? value)
        {
            if (value is not T item) return -1;
            for (int i = 0; i < array.Length; i++)
                if (Equality.Same(array[i], item)) return i;
            return -1;
        }

        public static bool ContainsObject<T>(T[] array, object? value) => IndexOfObject(array, value) >= 0;

        public static void InsertObject<T>(T[] array, int index, object? value) => throw new System.NotSupportedException(FixedSize);

        public static void RemoveObject<T>(T[] array, object? value) => throw new System.NotSupportedException(FixedSize);
    }

    /// <summary>
    /// An array's enumerator, as .NET's SZGenericArrayEnumerator and ArrayEnumerator: the array, which it keeps alive, and the index of the
    /// current element; Current before the first or after the last throws InvalidOperationException. A struct, so that as IEnumerator&lt;T&gt;
    /// or IEnumerator it is a box, counted and freed with its last reference, as the core's other enumerators are (a string's, List's, Stack's,
    /// Queue's, HashSet's; TO-DO "Native C#: An Array's Enumerator and LINQ's Cast Freed"): a program that gets it by calling GetEnumerator()
    /// need not free it, and foreach's Free of it does nothing, as Free through a counted interface frees only class objects.
    /// </summary>
    struct ArrayEnumerator<T> : IEnumerator<T>
    {
        readonly T[] _array;
        int _index;

        public ArrayEnumerator(T[] array)
        {
            _array = array;
            _index = -1;
        }

        public T Current
        {
            get
            {
                if (_index < 0) throw new System.InvalidOperationException("Enumeration has not started. Call MoveNext.");
                if (_index >= _array.Length) throw new System.InvalidOperationException("Enumeration already finished.");
                return _array[_index];
            }
        }

        public bool MoveNext()
        {
            if (_index < _array.Length) _index++;
            return _index < _array.Length;
        }

        public void Dispose() { }

        object? IEnumerator.Current => Current;

        void IEnumerator.Reset() => _index = -1;
    }
}
