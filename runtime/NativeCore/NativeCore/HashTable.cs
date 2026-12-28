// Equality as .NET's default comparer sees it, and a hash table of distinct items for the core's sets and,
// later, dictionaries (M3).
#nullable enable
namespace NativeCore
{
    /// <summary>.NET's EqualityComparer<T>.Default, for the core's collections: Equals and GetHashCode, null-safe.</summary>
    static class Equality
    {
        /// <summary>
        /// Whether two items are equal, as .NET's default equality has them: both null, or a struct's IEquatable&lt;T&gt;.Equals
        /// where it implements it, which EqualityComparer&lt;T&gt;.Default prefers to Equals(object) (Roslyn's BinderCacheKey
        /// throws from the latter; TO-DO "M6: The Binder Natively"), or else the first's Equals of the second. A class's
        /// Equals(object) is taken to agree with its IEquatable's, which spares it a lookup of its table. The test is a constant
        /// once T is known, and the call through the cast is the value's own Equals, without a box (the specializer's
        /// ValueInterfaceCall; TO-DO "Native C#: EqualityComparer's Default on a Value at Speed"), which a pattern's variable
        /// would hold.
        /// </summary>
        public static bool Same<T>(T a, T b)
        {
            if (a == null) return b == null;
            if (b == null) return false;
            if (typeof(T).IsValueType && a is System.IEquatable<T>) return ((System.IEquatable<T>)a).Equals(b);
            return a.Equals(b);
        }

        /// <summary>An item's hash: 0 for null, else its GetHashCode.</summary>
        public static int Hash<T>(T item) => item == null ? 0 : item.GetHashCode();

        /// <summary>An item's text: "" for null, else its ToString, as Nullable&lt;T&gt;.ToString() writes it (TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest").</summary>
        public static string Text<T>(T item) => item == null ? "" : item.ToString() ?? "";
    }

    /// <summary>
    /// .NET's HashHelpers: the sizes of its Dictionary's and HashSet's tables, primes from a table and, past it, the next
    /// prime p with p - 1 not a multiple of 101 (TO-DO "Native C#: Dictionary, HashSet, Queue and Stack: the Rest"), so
    /// that Capacity, EnsureCapacity and TrimExcess give .NET's numbers.
    /// </summary>
    static class HashPrimes
    {
        const int Count = 72;
        const int MaxPrimeArrayLength = 0x7FFFFFC3;

        /// <summary>The table's primes, each about 1.2 times the last.</summary>
        static int At(int i) => i switch
        {
            0 => 3, 1 => 7, 2 => 11, 3 => 17, 4 => 23, 5 => 29, 6 => 37, 7 => 47, 8 => 59, 9 => 71, 10 => 89, 11 => 107,
            12 => 131, 13 => 163, 14 => 197, 15 => 239, 16 => 293, 17 => 353, 18 => 431, 19 => 521, 20 => 631, 21 => 761,
            22 => 919, 23 => 1103, 24 => 1327, 25 => 1597, 26 => 1931, 27 => 2333, 28 => 2801, 29 => 3371, 30 => 4049,
            31 => 4861, 32 => 5839, 33 => 7013, 34 => 8419, 35 => 10103, 36 => 12143, 37 => 14591, 38 => 17519, 39 => 21023,
            40 => 25229, 41 => 30293, 42 => 36353, 43 => 43627, 44 => 52361, 45 => 62851, 46 => 75431, 47 => 90523,
            48 => 108631, 49 => 130363, 50 => 156437, 51 => 187751, 52 => 225307, 53 => 270371, 54 => 324449, 55 => 389357,
            56 => 467237, 57 => 560689, 58 => 672827, 59 => 807403, 60 => 968897, 61 => 1162687, 62 => 1395263,
            63 => 1674319, 64 => 2009191, 65 => 2411033, 66 => 2893249, 67 => 3471899, 68 => 4166287, 69 => 4999559,
            70 => 5999471, _ => 7199369,
        };

        static bool IsPrime(int candidate)
        {
            if ((candidate & 1) == 0) return candidate == 2;
            int limit = (int)System.Math.Sqrt(candidate);
            for (int divisor = 3; divisor <= limit; divisor += 2)
                if (candidate % divisor == 0) return false;
            return true;
        }

        /// <summary>The size of a table for at least min items: the table's first prime at least min, or one past it.</summary>
        public static int Get(int min)
        {
            for (int i = 0; i < Count; i++)
                if (At(i) >= min) return At(i);
            for (int i = min | 1; i < int.MaxValue; i += 2)
                if (IsPrime(i) && (i - 1) % 101 != 0) return i;
            return min;
        }

        /// <summary>The size a full table grows to: a prime at least twice its size.</summary>
        public static int Expand(int oldSize)
        {
            int newSize = 2 * oldSize;
            if ((uint)newSize > MaxPrimeArrayLength && MaxPrimeArrayLength > oldSize) return MaxPrimeArrayLength;
            return Get(newSize);
        }
    }

    /// <summary>
    /// Distinct items in chained buckets, as .NET's Dictionary and HashSet keep them: each entry has its item, its hash and
    /// the index of the next entry in its bucket (-1 at the end); a bucket holds the index of its first entry plus one (0:
    /// empty). A removed entry leaves its bucket for a list of free ones, and the next item added takes the one freed last,
    /// so that a walk over the entries meets the items in .NET's order and adding and removing does not grow the table
    /// (TO-DO "Async and Await": a monitor's table does so at every lock). The table is sized as .NET's (HashPrimes): no
    /// arrays until the first item, or a capacity asked for, then 3, and a full table grows to a prime twice its size; Clear
    /// keeps the size; Trim compacts the items in their order into a smaller table. Items are compared by a comparer given,
    /// which the table does not own, or else by .NET's default equality; null hashes to 0 either way. Version counts the
    /// changes an enumerator of .NET's sees: an item added, and a trim.
    /// </summary>
    sealed class HashTable<T>
    {
        // The buckets, and the entries in one array of HashEntry, each entry's hash, next and item side by side, as .NET's
        // entries keep them: a lookup reads one array of entries and natively retains it once, where it read the hashes, the
        // items and the next entries from three arrays, each retained and released and each a cache line of its own (TO-DO
        // "Self-Hosting: Specialization and HNIR's Forms Natively at Speed"). None until the first item or a capacity asked
        // for, as .NET's table makes them, so that a table made and left empty allocates nothing (TO-DO "Native C#: A Hash
        // Table's Arrays Made at Its First Item": Roslyn makes many, two empty arrays each, about 2% of the C# frontend's
        // lowering natively); an empty array shared by every table would be alive at a program's end and count among its
        // objects. The two are made and replaced together, so a method tests the buckets once (a lookup, an insertion) and
        // reads the entries only where there are some (Entries is 0 without them).
        int[]? _buckets;
        HashEntry<T>[]? _slots;
        // The arrays' length, 0 without them: what an addition and a removal test, where natively a field compared with
        // null, or copied to a local, is retained and released, which a refill of a cleared table, as Roslyn's pooled ones
        // are, would pay at its first item.
        int _size;
        int _entries;
        int _count;
        // The free entries, the last freed first, through their Next; -1 for none.
        int _freeList = -1;
        int _version;
        readonly System.Collections.Generic.IEqualityComparer<T>? _comparer;

        public HashTable() { }

        public HashTable(System.Collections.Generic.IEqualityComparer<T>? comparer) { _comparer = comparer; }

        /// <summary>A table with room for capacity items from the start, as .NET's constructors with a capacity make it.</summary>
        public HashTable(int capacity, System.Collections.Generic.IEqualityComparer<T>? comparer)
        {
            _comparer = comparer;
            if (capacity > 0) Initialize(capacity);
        }

        public int Count => _count;

        /// <summary>The entries there is room for: .NET's Capacity, 0 without arrays.</summary>
        public int Capacity => _size;

        /// <summary>The changes an enumerator detects; Touch counts one more (Dictionary's EnsureCapacity).</summary>
        public int Version => _version;

        public void Touch() => _version++;

        /// <summary>The comparer given, or null for .NET's default equality.</summary>
        public System.Collections.Generic.IEqualityComparer<T>? Comparer => _comparer;

        int Hash(T item) => _comparer == null ? Equality.Hash(item) : item == null ? 0 : _comparer.GetHashCode(item);

        bool Same(T a, T b) => _comparer == null ? Equality.Same(a, b) : _comparer.Equals(a, b);

        /// <summary>The entries made so far, removed ones included: what a walk over the items goes through, in order.</summary>
        public int Entries => _entries;

        /// <summary>Whether an entry holds an item, which is not removed: an entry below Entries, so the arrays are there.</summary>
        public bool IsUsed(int entry) => _slots![entry].Used;

        public T ItemAt(int entry) => _slots![entry].Item;

        /// <summary>The entry that holds the item, or -1: without arrays, -1 and the item not hashed, as .NET's.</summary>
        public int Find(T item)
        {
            var buckets = _buckets;
            if (buckets == null) return -1;
            return FindIn(buckets, item, Hash(item));
        }

        /// <summary>
        /// The entry of an item of a hash, or -1, by its bucket's chain, which holds only used entries (Unlink takes an entry
        /// out of it). The entries are read once into a local: natively an array read through a field is retained and released
        /// at each read (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed"); an entry's fields are read
        /// in place.
        /// </summary>
        int FindIn(int[] buckets, T item, int hash)
        {
            var slots = _slots!;
            for (int e = buckets[Bucket(hash, buckets.Length)] - 1; e >= 0; e = slots[e].Next)
                if (slots[e].Hash == hash && Same(slots[e].Item, item)) return e;
            return -1;
        }

        static int Bucket(int hash, int buckets) => (int)((uint)hash % (uint)buckets);

        /// <summary>Whether the item was added: not where an equal one is there. The item is hashed once, as .NET's HashSet hashes it.</summary>
        public bool Add(T item)
        {
            Insert(item, out bool added);
            return added;
        }

        /// <summary>
        /// The entry of the item, added where an equal one is not there (added): the item hashed once and compared with the
        /// items of its hash, as .NET's HashSet and Dictionary insert one (TO-DO "Native C#: Dictionary Hashes a New Key Once").
        /// </summary>
        public int Insert(T item, out bool added)
        {
            // InsertHashed's, written here again: the hot path of Dictionary's and HashSet's insertions, without a call more.
            var hash = Hash(item);
            var buckets = _buckets;
            if (buckets != null)
            {
                int found = FindIn(buckets, item, hash);
                if (found >= 0)
                {
                    added = false;
                    return found;
                }
            }
            added = true;
            return Place(item, hash);
        }

        /// <summary>The hash of an item, as the table hashes it: by its comparer, or .NET's default equality (0 for null).</summary>
        public int HashOf(T item) => Hash(item);

        /// <summary>
        /// The entry of an item of a hash its caller made (HashOf, or a hash of its own, as a lookup's), or -1: compared with
        /// the items of that hash, the newest first, as Find compares it (TO-DO "Native C#: The Other Dictionaries Hash a Key Once").
        /// </summary>
        public int FindHashed(T item, int hash)
        {
            var buckets = _buckets;
            if (buckets == null) return -1;
            return FindIn(buckets, item, hash);
        }

        /// <summary>Insert of an item of a hash its caller made.</summary>
        public int InsertHashed(T item, int hash, out bool added)
        {
            var buckets = _buckets;
            if (buckets != null)
            {
                int found = FindIn(buckets, item, hash);
                if (found >= 0)
                {
                    added = false;
                    return found;
                }
            }
            added = true;
            return Place(item, hash);
        }

        /// <summary>
        /// An item another table of the same comparer holds, with the hash it has there, added without hashing or comparing
        /// it: a copy of that table's items, as .NET's Dictionary copies another's entries with their hash codes; its entry.
        /// </summary>
        public int AddKnown(T item, int hash) => Place(item, hash);

        /// <summary>The hash of an entry's item.</summary>
        public int HashAt(int entry) => _slots![entry].Hash;

        /// <summary>
        /// A new item into the entry freed last, or the next one, the arrays made at the first item (of 3 entries, as .NET's)
        /// and the table grown when full; a change.
        /// </summary>
        int Place(T item, int hash)
        {
            int entry;
            if (_freeList >= 0)
            {
                entry = _freeList;
                _freeList = _slots![entry].Next;
            }
            else
            {
                if (_entries == _size)
                {
                    if (_size == 0) Initialize(0);
                    else Resize(HashPrimes.Expand(_entries));
                }
                entry = _entries++;
            }
            var buckets = _buckets!;
            var slots = _slots!;
            var bucket = Bucket(hash, buckets.Length);
            slots[entry].Item = item;
            slots[entry].Hash = hash;
            slots[entry].Used = true;
            slots[entry].Next = buckets[bucket] - 1;
            buckets[bucket] = entry + 1;
            _count++;
            _version++;
            return entry;
        }

        public bool Remove(T item) => RemoveEntry(item) >= 0;

        /// <summary>The entry the item was removed from, or -1 where it is not there: the item hashed once, as .NET's Remove hashes it.</summary>
        public int RemoveEntry(T item) => _size == 0 ? -1 : RemoveHashed(item, Hash(item));

        /// <summary>RemoveEntry of an item of a hash its caller made.</summary>
        public int RemoveHashed(T item, int hash)
        {
            var buckets = _buckets;
            if (buckets == null) return -1;
            int bucket = Bucket(hash, buckets.Length);
            var slots = _slots!;
            for (int e = buckets[bucket] - 1, previous = -1; e >= 0; previous = e, e = slots[e].Next)
                if (slots[e].Hash == hash && Same(slots[e].Item, item))
                {
                    Unlink(bucket, e, previous);
                    return e;
                }
            return -1;
        }

        /// <summary>A used entry removed, found by its place, its item not compared: what a caller found and checked before.</summary>
        public void RemoveAt(int entry)
        {
            var buckets = _buckets!;
            var slots = _slots!;
            int bucket = Bucket(slots[entry].Hash, buckets.Length);
            for (int e = buckets[bucket] - 1, previous = -1; e >= 0; previous = e, e = slots[e].Next)
                if (e == entry)
                {
                    Unlink(bucket, e, previous);
                    return;
                }
        }

        /// <summary>An entry out of its bucket and onto the free list; not a change an enumerator detects, as in .NET.</summary>
        void Unlink(int bucket, int e, int previous)
        {
            var slots = _slots!;
            if (previous < 0) _buckets![bucket] = slots[e].Next + 1;
            else slots[previous].Next = slots[e].Next;
            slots[e].Used = false;
            slots[e].Item = default!;
            slots[e].Next = _freeList;
            _freeList = e;
            _count--;
        }

        /// <summary>
        /// No items, the size kept, as .NET's Clear; not a change an enumerator detects, as in .NET. The arrays are walked as
        /// locals: a field's array is retained and released at each element natively, which made Roslyn's pooled tables, cleared
        /// at each statement bound, a third of the C# frontend's lowering (TO-DO "Self-Hosting: The C# Frontend's Lowering and
        /// the Core Natively at Speed"). A table without arrays has no entries, and stays without them.
        /// </summary>
        public void Clear()
        {
            if (_entries == 0) return;
            var buckets = _buckets!;
            for (int b = 0; b < buckets.Length; b++) buckets[b] = 0;
            var slots = _slots!;
            for (int e = 0; e < _entries; e++)
            {
                slots[e].Item = default!;
                slots[e].Used = false;
            }
            _entries = 0;
            _count = 0;
            _freeList = -1;
        }

        /// <summary>New, empty arrays of the size for capacity items; the size.</summary>
        int Initialize(int capacity)
        {
            int size = HashPrimes.Get(capacity);
            _buckets = new int[size];
            _slots = new HashEntry<T>[size];
            _size = size;
            _entries = 0;
            _freeList = -1;
            return size;
        }

        /// <summary>The entries, free ones included, in their places in arrays of a new size, the used ones chained again.</summary>
        void Resize(int size)
        {
            var old = _slots!;
            var slots = new HashEntry<T>[size];
            var buckets = new int[size];
            for (int e = 0; e < _entries; e++)
            {
                slots[e] = old[e];
                if (!old[e].Used) continue;
                var bucket = Bucket(old[e].Hash, size);
                slots[e].Next = buckets[bucket] - 1;
                buckets[bucket] = e + 1;
            }
            _slots = slots;
            _buckets = buckets;
            _size = size;
        }

        /// <summary>
        /// Room for capacity items, as .NET's EnsureCapacity makes it: the arrays made where there are none and capacity is
        /// more than 0, or else grown; the capacity then.
        /// </summary>
        public int EnsureCapacity(int capacity)
        {
            if (_size >= capacity) return _size;
            if (_size == 0) return Initialize(capacity);
            int size = HashPrimes.Get(capacity);
            Resize(size);
            return size;
        }

        /// <summary>Whether Trim(capacity) makes the table smaller: never one without arrays, as .NET's.</summary>
        public bool Trims(int capacity) => HashPrimes.Get(capacity) < _size;

        /// <summary>
        /// The items, in their order, compacted into a table of the size for capacity items where that is smaller, as .NET's
        /// TrimExcess does (a change); whether it did. An empty table so trimmed has arrays of the smaller size, as .NET's.
        /// </summary>
        public bool Trim(int capacity)
        {
            if (!Trims(capacity)) return false;
            var old = _slots!;
            int entries = _entries;
            _version++;
            Initialize(capacity);
            var slots = _slots!;
            var buckets = _buckets!;
            int count = 0;
            for (int e = 0; e < entries; e++)
                if (old[e].Used)
                {
                    var bucket = Bucket(old[e].Hash, buckets.Length);
                    slots[count].Item = old[e].Item;
                    slots[count].Hash = old[e].Hash;
                    slots[count].Used = true;
                    slots[count].Next = buckets[bucket] - 1;
                    buckets[bucket] = count + 1;
                    count++;
                }
            _entries = count;
            return true;
        }

        // ----- Alternate keys (TO-DO "Native C#: Dictionary, HashSet, Queue and Stack: the Rest"): an item found, added or
        // removed by another type's value, which a comparer hashes and compares as the item it stands for -----

        /// <summary>The entry of the item an alternate stands for, or -1.</summary>
        public int FindAlternate<TAlternate>(TAlternate alternate, System.Collections.Generic.IAlternateEqualityComparer<TAlternate, T> comparer)
            where TAlternate : allows ref struct
        {
            var buckets = _buckets;
            if (buckets == null) return -1;
            int hash = comparer.GetHashCode(alternate);
            var slots = _slots!;
            for (int e = buckets[Bucket(hash, buckets.Length)] - 1; e >= 0; e = slots[e].Next)
                if (slots[e].Used && slots[e].Hash == hash && comparer.Equals(alternate, slots[e].Item)) return e;
            return -1;
        }

        /// <summary>
        /// The item an alternate stands for, made by the comparer, added where it is not there; its entry either way. The
        /// alternate is hashed once, as .NET's alternate lookups hash it.
        /// </summary>
        public int AddAlternate<TAlternate>(TAlternate alternate, System.Collections.Generic.IAlternateEqualityComparer<TAlternate, T> comparer, out bool added)
            where TAlternate : allows ref struct
        {
            int hash = comparer.GetHashCode(alternate);
            var buckets = _buckets;
            if (buckets != null)
            {
                var slots = _slots!;
                for (int e = buckets[Bucket(hash, buckets.Length)] - 1; e >= 0; e = slots[e].Next)
                    if (slots[e].Used && slots[e].Hash == hash && comparer.Equals(alternate, slots[e].Item))
                    {
                        added = false;
                        return e;
                    }
            }
            added = true;
            return Place(comparer.Create(alternate), hash);
        }

        /// <summary>The item an alternate stands for removed; the entry it was in, or -1, and the item.</summary>
        public int RemoveAlternate<TAlternate>(TAlternate alternate, System.Collections.Generic.IAlternateEqualityComparer<TAlternate, T> comparer, out T removed)
            where TAlternate : allows ref struct
        {
            removed = default!;
            if (_size == 0) return -1;
            int hash = comparer.GetHashCode(alternate);
            int bucket = Bucket(hash, _buckets!.Length);
            var slots = _slots!;
            for (int e = _buckets[bucket] - 1, previous = -1; e >= 0; previous = e, e = slots[e].Next)
                if (slots[e].Hash == hash && comparer.Equals(alternate, slots[e].Item))
                {
                    removed = slots[e].Item;
                    Unlink(bucket, e, previous);
                    return e;
                }
            return -1;
        }

        /// <summary>
        /// The comparer of alternates of the table's comparer, or null where it has none: a comparer's own, or for strings
        /// compared by the default equality, StringComparer.Ordinal's, which hashes a span as the equal string hashes.
        /// </summary>
        public System.Collections.Generic.IAlternateEqualityComparer<TAlternate, T>? AlternateComparer<TAlternate>() where TAlternate : allows ref struct
        {
            object? comparer = _comparer;
            if (comparer == null || comparer is DefaultEqualityComparer<T>) comparer = OrdinalComparer.Instance is System.Collections.Generic.IEqualityComparer<T> ? OrdinalComparer.Instance : null;
            return comparer as System.Collections.Generic.IAlternateEqualityComparer<TAlternate, T>;
        }

        /// <summary>
        /// A table as .NET's HashSet copies one of the same comparer: its arrays, free entries and all, where it is no
        /// larger than the set would grow to, or else its items added in order to a table of their size. A copy of an empty
        /// table has no arrays, as .NET's.
        /// </summary>
        public HashTable<T> Clone(System.Collections.Generic.IEqualityComparer<T>? comparer)
        {
            var copy = new HashTable<T>(comparer);
            if (_count == 0) return copy;
            var ownBuckets = _buckets!;
            var ownSlots = _slots!;
            if (HashPrimes.Expand(_count + 1) >= ownBuckets.Length)
            {
                int size = ownSlots.Length;
                var buckets = new int[size];
                var slots = new HashEntry<T>[size];
                for (int i = 0; i < size; i++)
                {
                    buckets[i] = ownBuckets[i];
                    slots[i] = ownSlots[i];
                }
                copy._buckets = buckets;
                copy._slots = slots;
                copy._size = size;
                copy._entries = _entries;
                copy._count = _count;
                copy._freeList = _freeList;
                return copy;
            }
            copy.Initialize(_count);
            for (int e = 0; e < _entries; e++)
                if (ownSlots[e].Used) copy.Add(ownSlots[e].Item);
            return copy;
        }
    }

    /// <summary>
    /// An entry of a HashTable: its item's hash, the next entry of its bucket (or, freed, of the free list; -1 at the end),
    /// whether it holds an item, and the item.
    /// </summary>
    struct HashEntry<T>
    {
        public int Hash;
        public int Next;
        public bool Used;
        public T Item;
    }
}
