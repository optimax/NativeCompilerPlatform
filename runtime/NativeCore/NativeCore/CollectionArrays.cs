// .NET's EnumerableHelpers.ToArray for the core's Stack<T> and Queue<T> (TO-DO "Native C#: Dictionary, HashSet, Queue
// and Stack: the Rest"): the array a collection's items start them in, so that their Capacity is .NET's.
#nullable enable
namespace NativeCore
{
    static class CollectionArrays
    {
        /// <summary>
        /// A collection's items in an array: of exactly its count where it is an ICollection&lt;T&gt;, or else of 4, doubled
        /// whenever it is full, as .NET's; the items' count in length.
        /// </summary>
        public static T[] Of<T>(System.Collections.Generic.IEnumerable<T> source, out int length)
        {
            if (source is System.Collections.Generic.ICollection<T> collection)
            {
                int count = collection.Count;
                length = count;
                var exact = new T[count];
                if (count != 0) collection.CopyTo(exact, 0);
                return exact;
            }
            T[]? array = null;
            int made = 0;
            foreach (var item in source)
            {
                if (array == null) array = new T[4];
                else if (made == array.Length)
                {
                    int newLength = made << 1;
                    if ((uint)newLength > (uint)System.Array.MaxLength) newLength = System.Array.MaxLength <= made ? made + 1 : System.Array.MaxLength;
                    var grown = new T[newLength];
                    for (int i = 0; i < made; i++) grown[i] = array[i];
                    array = grown;
                }
                array[made++] = item;
            }
            length = made;
            return array ?? new T[0];
        }
    }
}
