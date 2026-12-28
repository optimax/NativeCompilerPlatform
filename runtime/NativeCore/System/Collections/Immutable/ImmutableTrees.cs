// The trees under the core's ImmutableList<T> (ImmutableList.cs; TO-DO "Native C#: ImmutableList<T> in the Core": ListNode<T>
// and ListWalk<T>), ImmutableDictionary<TKey, TValue> and ImmutableHashSet<T> (TO-DO "Native C#: The Immutable
// Collections Hash an Item Once"), as .NET's System.Collections.Immutable keeps their items: buckets by their hash in
// .NET's order (.NET's SortedInt32KeyNode<HashBucket>; here a trie of the hash's bits, TO-DO "Native C#: The Immutable
// Collections' Bulk Work at Speed"), each bucket an item and a list of the other items of its hash in the order they came
// (.NET's ImmutableList<T>.Node, an AVL tree by position). The nodes are counted (Counted.cs), so that the versions of a
// collection share them, as .NET's do, each freed with its last reference: a change copies the nodes on its path, and a
// version is made without hashing or comparing an item it keeps. As .NET's, a node made for a builder, or within one
// AddRange, Union or Except, is changed in place until the collection it ends in freezes it, which a bucket's comparison
// of its list by reference sees; and the bucket that loses its first item takes the root of its list in its place. The
// shape of the hash trie is not seen by a program, only its order; the list's is, and follows .NET's ImmutableList.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// .NET's ImmutableList&lt;T&gt;.Node, the tree of an ImmutableList&lt;T&gt; (ImmutableList.cs) and of the items a hash
    /// bucket keeps after its first (null: .NET's EmptyNode): an AVL tree of the items in their order, its heights, counts,
    /// rotations, insertions and removals .NET's, so that its shape is .NET's, a node frozen when a collection takes it and
    /// changed in place before (Mutate*).
    /// </summary>
    [Counted]
    sealed class ListNode<T>
    {
        internal T Key;
        internal ListNode<T>? Left;
        internal ListNode<T>? Right;
        internal int Height;
        internal int Count;
        internal bool Frozen;

        ListNode(T key, ListNode<T>? left, ListNode<T>? right)
        {
            Key = key;
            Left = left;
            Right = right;
            Height = 1 + Math.Max(HeightOf(left), HeightOf(right));
            Count = 1 + CountOf(left) + CountOf(right);
        }

        internal static int HeightOf(ListNode<T>? node) => node == null ? 0 : node.Height;

        internal static int CountOf(ListNode<T>? node) => node == null ? 0 : node.Count;

        /// <summary>The index of the root's item: the one .NET's bucket takes as its first when it loses that.</summary>
        internal int RootIndex => CountOf(Left);

        /// <summary>The item at an index.</summary>
        internal static T ItemAt(ListNode<T> node, int index)
        {
            while (true)
            {
                int left = CountOf(node.Left);
                if (index == left) return node.Key;
                if (index < left) node = node.Left!;
                else
                {
                    index -= left + 1;
                    node = node.Right!;
                }
            }
        }

        /// <summary>The node at an index (in range).</summary>
        internal static ListNode<T> NodeAt(ListNode<T> node, int index)
        {
            while (true)
            {
                int left = CountOf(node.Left);
                if (index == left) return node;
                if (index < left) node = node.Left!;
                else
                {
                    index -= left + 1;
                    node = node.Right!;
                }
            }
        }

        /// <summary>The list with the item at its end: .NET's Node.Add.</summary>
        internal static ListNode<T> Add(ListNode<T>? node, T key)
        {
            if (node == null) return new ListNode<T>(key, null, null);
            var result = node.MutateRight(Add(node.Right, key));
            return result.IsBalanced ? result : result.BalanceRight();
        }

        /// <summary>The list with the item inserted at an index (in range): .NET's Node.Insert.</summary>
        internal static ListNode<T> Insert(ListNode<T>? node, int index, T key)
        {
            if (node == null) return new ListNode<T>(key, null, null);
            int left = CountOf(node.Left);
            if (index <= left)
            {
                var toLeft = node.MutateLeft(Insert(node.Left, index, key));
                return toLeft.IsBalanced ? toLeft : toLeft.BalanceLeft();
            }
            var toRight = node.MutateRight(Insert(node.Right, index - left - 1, key));
            return toRight.IsBalanced ? toRight : toRight.BalanceRight();
        }

        /// <summary>
        /// The list with other items at its end: .NET's Node.AddRange, whose CreateRange at the end of its walk down the
        /// right is the tree of the items given (made before, which is the same: the walk calls nothing of the program's),
        /// each node above balanced as its BalanceMany balances it.
        /// </summary>
        internal static ListNode<T>? Appended(ListNode<T>? node, ListNode<T>? range)
        {
            if (node == null) return range;
            return node.MutateRight(Appended(node.Right, range)).BalanceMany();
        }

        /// <summary>The list with the tree of other items inserted at an index (in range): .NET's Node.InsertRange, as Appended.</summary>
        internal static ListNode<T>? Inserted(ListNode<T>? node, int index, ListNode<T>? range)
        {
            if (node == null) return range;
            int left = CountOf(node.Left);
            var result = index <= left ? node.MutateLeft(Inserted(node.Left, index, range)) : node.MutateRight(Inserted(node.Right, index - left - 1, range));
            return result.BalanceMany();
        }

        /// <summary>
        /// A tree of items of an array in their order, frozen: .NET's NodeTreeFromList, its root the middle one (the left
        /// side the larger by one), so that every list made whole has .NET's shape.
        /// </summary>
        internal static ListNode<T>? FromList(T[] items, int start, int length)
        {
            if (length == 0) return null;
            int rightCount = (length - 1) / 2;
            int leftCount = length - 1 - rightCount;
            var left = FromList(items, start, leftCount);
            var right = FromList(items, start + leftCount + 1, rightCount);
            var node = new ListNode<T>(items[start + leftCount], left, right);
            node.Frozen = true;
            return node;
        }

        /// <summary>
        /// .NET's Node.BinarySearch over a range (index and count not negative): the index of an item the comparer finds
        /// equal, or the complement of where it goes, comparing (item, key) down the tree as .NET's does, so the comparisons
        /// made, and the one found among equal items, follow the tree's shape.
        /// </summary>
        internal static int BinarySearch(ListNode<T>? node, int index, int count, T item, IComparer<T> comparer)
        {
            if (node == null || count <= 0) return ~index;
            int at = CountOf(node.Left);
            if (index + count <= at) return BinarySearch(node.Left, index, count, item, comparer);
            if (index > at)
            {
                int beyond = BinarySearch(node.Right, index - at - 1, count, item, comparer);
                return beyond < 0 ? beyond - (at + 1) : beyond + at + 1;
            }
            int compare = comparer.Compare(item, node.Key);
            if (compare == 0) return at;
            if (compare > 0)
            {
                int adjustedCount = count - (at - index) - 1;
                int right = adjustedCount < 0 ? -1 : BinarySearch(node.Right, 0, adjustedCount, item, comparer);
                return right < 0 ? right - (at + 1) : right + at + 1;
            }
            if (index == at) return ~index;
            return BinarySearch(node.Left, index, at - index, item, comparer);
        }

        /// <summary>The list with a range (in range) in reverse: .NET's Node.Reverse, the ends swapped inwards by ReplaceAt.</summary>
        internal static ListNode<T>? Reverse(ListNode<T>? node, int index, int count)
        {
            var result = node;
            int start = index;
            int end = index + count - 1;
            while (start < end)
            {
                T a = ItemAt(result!, start);
                T b = ItemAt(result!, end);
                result = ReplaceAt(ReplaceAt(result!, end, a), start, b);
                start++;
                end--;
            }
            return result;
        }

        /// <summary>
        /// Whether the list has the item, compared as Equals(item, key) by the comparer or .NET's default equality, the
        /// node before its left and right, as .NET's Node.Contains looks.
        /// </summary>
        internal static bool Contains(ListNode<T>? node, T value, IEqualityComparer<T>? comparer)
        {
            while (node != null)
            {
                if (comparer == null ? Equality.Same(value, node.Key) : comparer.Equals(value, node.Key)) return true;
                if (Contains(node.Left, value, comparer)) return true;
                node = node.Right;
            }
            return false;
        }

        /// <summary>The list with the item at an index replaced: .NET's Node.ReplaceAt.</summary>
        internal static ListNode<T> ReplaceAt(ListNode<T> node, int index, T value)
        {
            int left = CountOf(node.Left);
            if (index == left) return node.MutateKey(value);
            if (index < left) return node.MutateLeft(ReplaceAt(node.Left!, index, value));
            return node.MutateRight(ReplaceAt(node.Right!, index - left - 1, value));
        }

        /// <summary>The list without the item at an index: .NET's Node.RemoveAt, a node of two children replaced by the next.</summary>
        internal static ListNode<T>? RemoveAt(ListNode<T> node, int index)
        {
            ListNode<T>? result;
            int left = CountOf(node.Left);
            if (index == left)
            {
                if (node.Right == null && node.Left == null) result = null;
                else if (node.Right == null) result = node.Left;
                else if (node.Left == null) result = node.Right;
                else
                {
                    var successor = node.Right;
                    while (successor.Left != null) successor = successor.Left;
                    var newRight = RemoveAt(node.Right, 0);
                    result = successor.MutateBoth(node.Left, newRight);
                }
            }
            else if (index < left) result = node.MutateLeft(RemoveAt(node.Left!, index));
            else result = node.MutateRight(RemoveAt(node.Right!, index - left - 1));
            return result == null || result.IsBalanced ? result : result.Balance();
        }

        /// <summary>Frozen with what it holds, as a collection takes it: a change copies it from then on.</summary>
        internal void Freeze()
        {
            if (Frozen) return;
            Left?.Freeze();
            Right?.Freeze();
            Frozen = true;
        }

        int BalanceFactor => HeightOf(Right) - HeightOf(Left);

        bool IsBalanced => (uint)(BalanceFactor + 1) <= 2;

        ListNode<T> Balance() => BalanceFactor <= -2 ? BalanceLeft() : BalanceRight();

        /// <summary>
        /// .NET's BalanceMany: a node whose two sides may differ by much in height, each balanced, rotated until it is
        /// balanced, the side a rotation brings down balanced again in turn.
        /// </summary>
        ListNode<T> BalanceMany()
        {
            var tree = this;
            while (!tree.IsBalanced)
            {
                if (tree.BalanceFactor >= 2)
                {
                    tree = tree.BalanceRight();
                    tree = tree.MutateLeft(tree.Left!.BalanceMany());
                }
                else
                {
                    tree = tree.BalanceLeft();
                    tree = tree.MutateRight(tree.Right!.BalanceMany());
                }
            }
            return tree;
        }

        ListNode<T> BalanceLeft() => Left!.BalanceFactor > 0 ? DoubleRight() : RotateRight();

        ListNode<T> BalanceRight() => Right!.BalanceFactor < 0 ? DoubleLeft() : RotateLeft();

        ListNode<T> RotateLeft()
        {
            var right = Right!;
            return right.MutateLeft(MutateRight(right.Left));
        }

        ListNode<T> RotateRight()
        {
            var left = Left!;
            return left.MutateRight(MutateLeft(left.Right));
        }

        ListNode<T> DoubleLeft()
        {
            var right = Right!;
            var rightLeft = right.Left!;
            var newLeft = MutateRight(rightLeft.Left);
            var newRight = right.MutateLeft(rightLeft.Right);
            return rightLeft.MutateBoth(newLeft, newRight);
        }

        ListNode<T> DoubleRight()
        {
            var left = Left!;
            var leftRight = left.Right!;
            var newLeft = left.MutateRight(leftRight.Left);
            var newRight = MutateLeft(leftRight.Right);
            return leftRight.MutateBoth(newLeft, newRight);
        }

        ListNode<T> MutateLeft(ListNode<T>? left)
        {
            if (Frozen) return new ListNode<T>(Key, left, Right);
            Left = left;
            Measure();
            return this;
        }

        ListNode<T> MutateRight(ListNode<T>? right)
        {
            if (Frozen) return new ListNode<T>(Key, Left, right);
            Right = right;
            Measure();
            return this;
        }

        ListNode<T> MutateBoth(ListNode<T>? left, ListNode<T>? right)
        {
            if (Frozen) return new ListNode<T>(Key, left, right);
            Left = left;
            Right = right;
            Measure();
            return this;
        }

        ListNode<T> MutateKey(T key)
        {
            if (Frozen) return new ListNode<T>(key, Left, Right);
            Key = key;
            return this;
        }

        void Measure()
        {
            Height = 1 + Math.Max(HeightOf(Left), HeightOf(Right));
            Count = 1 + CountOf(Left) + CountOf(Right);
        }
    }

    /// <summary>A bucket: a hash, its first item and the list of the others of the hash (.NET's HashBucket).</summary>
    struct HashBucket<T>
    {
        internal int Hash;
        internal T First;
        internal ListNode<T>? Others;

        internal HashBucket(int hash, T first, ListNode<T>? others)
        {
            Hash = hash;
            First = first;
            Others = others;
        }
    }

    /// <summary>
    /// A node of the trie of buckets by their hashes, which stands for .NET's SortedInt32KeyNode&lt;HashBucket&gt; (null:
    /// empty). Its key is the hash with the sign's bit flipped, so that the keys order as the hashes do, signed; a node
    /// takes Width bits of it from a shift (30, the five highest, at the top; then 25, 20, down to 0, whose slots are the
    /// lowest two bits'), as the slot of a bucket or of a node below (32 slots, so that a trie of 500,000 buckets of hashes
    /// spread is about four nodes deep where an AVL tree is twenty). A walk of the slots in order is a walk of the hashes
    /// from the least, .NET's order. A node is where the keys it holds first part, its shift its own (so keys that share
    /// their highest bits, small ints among them, pass no node of one way down), and holds two buckets or nodes or more:
    /// the root alone may hold one bucket. So its shape is the same whatever came and went before. Frozen when a collection
    /// takes it, and changed in place before. Its arrays are read into locals where it reads them more than once: a counted
    /// field read is retained, a local is not.
    /// </summary>
    [Counted]
    sealed class HashNode<T>
    {
        // The slots that hold a bucket and those that hold a node; Buckets and Nodes hold them in the slots' order, from
        // index 0, and may be longer (room for more in a node not frozen yet; null where there are none). Thawing: the slots
        // whose node below, or whose bucket's list, may not be frozen yet, which Freeze visits, so that a version freezes the
        // nodes it made, not every node they hold. Shift: where its bits begin; Prefix: a key of one of its buckets, whose
        // bits above its own every key below it shares.
        internal uint DataMap;
        internal uint NodeMap;
        internal uint Thawing;
        internal int Shift;
        internal ulong Prefix;
        internal HashBucket<T>[]? Buckets;
        internal HashNode<T>[]? Nodes;
        internal bool Frozen;

        // The bits of the key a node takes, its slots, and the levels of nodes from the top to the lowest (shifts 30 to 0).
        internal const int Width = 5;
        internal const int Slots = 1 << Width;
        internal const int Levels = (32 + Width - 1) / Width;

        /// <summary>The key of a hash: its bits with the sign's flipped, shifted left so that they fill the levels' bits (35).</summary>
        static ulong KeyOf(int hash) => (ulong)(unchecked((uint)hash) ^ 0x80000000u) << (Levels * Width - 32);

        /// <summary>The bit of a key's slot in a node whose bits begin at a shift.</summary>
        static uint BitOf(ulong key, int shift) => 1u << (int)((key >> shift) & (Slots - 1));

        /// <summary>Whether a key parts from the keys of a node above the node's bits: then it goes beside the node, not in it.</summary>
        static bool Apart(ulong key, HashNode<T> node) => ((key ^ node.Prefix) >> (node.Shift + Width)) != 0;

        /// <summary>The shift of the node where two keys that differ part: the level of the highest bit they differ in.</summary>
        static int Parting(ulong a, ulong b)
        {
            ulong v = a ^ b;
            int n = 0;
            if (v >= 1UL << 32) { v >>= 32; n += 32; }
            if (v >= 1UL << 16) { v >>= 16; n += 16; }
            if (v >= 1UL << 8) { v >>= 8; n += 8; }
            if (v >= 1UL << 4) { v >>= 4; n += 4; }
            if (v >= 1UL << 2) { v >>= 2; n += 2; }
            if (v >= 2UL) n += 1;
            return n / Width * Width;
        }

        /// <summary>The bits set in a map (BitOperations.PopCount, here without a loop).</summary>
        internal static int Bits(uint map)
        {
            unchecked
            {
                map -= (map >> 1) & 0x55555555u;
                map = (map & 0x33333333u) + ((map >> 2) & 0x33333333u);
                return (int)((((map + (map >> 4)) & 0x0F0F0F0Fu) * 0x01010101u) >> 24);
            }
        }

        /// <summary>The index in a node's array of the slot of a bit in its map.</summary>
        internal static int IndexOf(uint map, uint bit) => Bits(map & (bit - 1));

        /// <summary>Whether a bucket's list may not be frozen yet: one Freeze visits.</summary>
        static bool Thaws(ListNode<T>? others) => others != null && !others.Frozen;

        /// <summary>The bucket of a hash: its first item and the others' list; false where there is none.</summary>
        internal static bool Find(HashNode<T>? root, int hash, out T first, out ListNode<T>? others)
        {
            ulong key = KeyOf(hash);
            var node = root;
            while (node != null)
            {
                uint bit = BitOf(key, node.Shift);
                uint data = node.DataMap;
                if ((data & bit) != 0)
                {
                    var buckets = node.Buckets!;
                    int i = IndexOf(data, bit);
                    if (buckets[i].Hash != hash) break;
                    first = buckets[i].First;
                    others = buckets[i].Others;
                    return true;
                }
                uint below = node.NodeMap;
                if ((below & bit) == 0) break;
                node = node.Nodes![IndexOf(below, bit)];
            }
            first = default!;
            others = null;
            return false;
        }

        /// <summary>
        /// The trie with a bucket of an item added where it has none of the hash (there false), else the trie as it is, with
        /// the bucket's first item and list (there true): Find, then Set of a new bucket, in one walk.
        /// </summary>
        internal static HashNode<T> Add(HashNode<T>? root, int hash, T item, out bool there, out T first, out ListNode<T>? others) =>
            Put(root, new HashBucket<T>(hash, item, null), false, out there, out first, out others);

        /// <summary>
        /// The trie with the bucket of a hash added, or put in place of the one there. A node not frozen is changed in place,
        /// and the nodes above one that comes back as itself are left as they are; a frozen one is copied.
        /// </summary>
        internal static HashNode<T> Set(HashNode<T>? root, int hash, T first, ListNode<T>? others) =>
            Put(root, new HashBucket<T>(hash, first, others), true, out _, out _, out _);

        /// <summary>The trie with a bucket put where its hash goes: in place of one of the hash where replace is true, else that one given back (there true).</summary>
        static HashNode<T> Put(HashNode<T>? root, HashBucket<T> bucket, bool replace, out bool there, out T first, out ListNode<T>? others)
        {
            there = false;
            first = default!;
            others = null;
            ulong key = KeyOf(bucket.Hash);
            return root == null ? Single(key, bucket) : Lifted(Put(root, key, bucket, replace, ref there, ref first, ref others));
        }

        static HashNode<T> Put(HashNode<T> node, ulong key, HashBucket<T> bucket, bool replace, ref bool there, ref T first, ref ListNode<T>? others)
        {
            if (Apart(key, node)) return Beside(node, key, bucket);
            uint bit = BitOf(key, node.Shift);
            uint data = node.DataMap;
            if ((data & bit) != 0)
            {
                var buckets = node.Buckets!;
                int i = IndexOf(data, bit);
                int at = buckets[i].Hash;
                if (at != bucket.Hash) return node.Pushed(bit, i, Pair(buckets[i], KeyOf(at), bucket, key));
                if (replace) return node.Replaced(bit, i, bucket);
                there = true;
                first = buckets[i].First;
                others = buckets[i].Others;
                return node;
            }
            uint below = node.NodeMap;
            if ((below & bit) != 0)
            {
                int j = IndexOf(below, bit);
                var child = node.Nodes![j];
                var changed = Put(child, key, bucket, replace, ref there, ref first, ref others);
                return changed == child ? node : node.Relinked(bit, j, changed);
            }
            return node.Inserted(bit, bucket);
        }

        /// <summary>A root of one bucket, at the lowest level.</summary>
        static HashNode<T> Single(ulong key, HashBucket<T> bucket)
        {
            var node = new HashNode<T>();
            uint bit = BitOf(key, 0);
            node.DataMap = bit;
            node.Prefix = key;
            var buckets = new HashBucket<T>[1];
            buckets[0] = bucket;
            node.Buckets = buckets;
            if (Thaws(bucket.Others)) node.Thawing = bit;
            return node;
        }

        /// <summary>A root that holds one node and no bucket given up for that node, the one where its keys part.</summary>
        static HashNode<T> Lifted(HashNode<T> root) => root.DataMap == 0 && Bits(root.NodeMap) == 1 ? root.Nodes![0] : root;

        /// <summary>The node where two buckets of keys that differ part, holding the two.</summary>
        static HashNode<T> Pair(HashBucket<T> a, ulong aKey, HashBucket<T> b, ulong bKey)
        {
            var node = new HashNode<T>();
            int shift = Parting(aKey, bKey);
            uint aBit = BitOf(aKey, shift);
            uint bBit = BitOf(bKey, shift);
            var buckets = new HashBucket<T>[2];
            buckets[aBit < bBit ? 0 : 1] = a;
            buckets[aBit < bBit ? 1 : 0] = b;
            node.Buckets = buckets;
            node.DataMap = aBit | bBit;
            node.Shift = shift;
            node.Prefix = aKey;
            node.Thawing = (Thaws(a.Others) ? aBit : 0) | (Thaws(b.Others) ? bBit : 0);
            return node;
        }

        /// <summary>
        /// A node with a bucket whose key parts from a node's keys above the node's bits, where they part: the node below
        /// and the bucket beside it; or, where the node is a root of one bucket, the two buckets.
        /// </summary>
        static HashNode<T> Beside(HashNode<T> node, ulong key, HashBucket<T> bucket)
        {
            if (node.NodeMap == 0 && Bits(node.DataMap) == 1)
            {
                var only = node.Buckets![0];
                return Pair(only, KeyOf(only.Hash), bucket, key);
            }
            var parent = new HashNode<T>();
            int shift = Parting(key, node.Prefix);
            uint nodeBit = BitOf(node.Prefix, shift);
            uint bit = BitOf(key, shift);
            var nodes = new HashNode<T>[1];
            nodes[0] = node;
            parent.Nodes = nodes;
            parent.NodeMap = nodeBit;
            var buckets = new HashBucket<T>[1];
            buckets[0] = bucket;
            parent.Buckets = buckets;
            parent.DataMap = bit;
            parent.Shift = shift;
            parent.Prefix = key;
            parent.Thawing = (node.Frozen ? 0 : nodeBit) | (Thaws(bucket.Others) ? bit : 0);
            return parent;
        }

        /// <summary>The trie without the bucket of a hash it has; null where that was its last.</summary>
        internal static HashNode<T>? Remove(HashNode<T> root, int hash)
        {
            var result = Remove(root, KeyOf(hash));
            return result.DataMap == 0 && result.NodeMap == 0 ? null : Lifted(result);
        }

        static HashNode<T> Remove(HashNode<T> node, ulong key)
        {
            uint bit = BitOf(key, node.Shift);
            uint data = node.DataMap;
            if ((data & bit) != 0) return node.Unbucketed(bit, IndexOf(data, bit));
            int j = IndexOf(node.NodeMap, bit);
            var child = node.Nodes![j];
            var changed = Remove(child, key);
            // A node below left with one bucket gives it up to its slot here; one left with one node, that node.
            if (changed.NodeMap == 0 && Bits(changed.DataMap) == 1) return node.Inlined(bit, j, changed.Buckets![0]);
            if (changed.DataMap == 0 && Bits(changed.NodeMap) == 1) return node.Relinked(bit, j, changed.Nodes![0]);
            return changed == child ? node : node.Relinked(bit, j, changed);
        }

        /// <summary>
        /// Frozen with the nodes below and the buckets' lists that may not be yet (Thawing), as a collection takes it: a change
        /// copies it from then on.
        /// </summary>
        internal void Freeze()
        {
            if (Frozen) return;
            Frozen = true;
            uint thawing = Thawing;
            if (thawing == 0) return;
            Thawing = 0;
            uint below = NodeMap;
            if ((below & thawing) != 0)
            {
                var nodes = Nodes!;
                for (uint rest = below & thawing; rest != 0; rest &= rest - 1)
                {
                    var node = nodes[IndexOf(below, rest & unchecked(0u - rest))];
                    node.Freeze();
                }
            }
            uint data = DataMap;
            if ((data & thawing) != 0)
            {
                var buckets = Buckets!;
                for (uint rest = data & thawing; rest != 0; rest &= rest - 1)
                {
                    var others = buckets[IndexOf(data, rest & unchecked(0u - rest))].Others;
                    others?.Freeze();
                }
            }
        }

        /// <summary>This node where it is not frozen, else a copy of it that is not, its arrays with room for more buckets and nodes.</summary>
        HashNode<T> Thawed(int bucketRoom, int nodeRoom)
        {
            if (!Frozen) return this;
            var copy = new HashNode<T>();
            uint data = DataMap;
            uint below = NodeMap;
            copy.DataMap = data;
            copy.NodeMap = below;
            copy.Shift = Shift;
            copy.Prefix = Prefix;
            int count = Bits(data);
            if (count + bucketRoom > 0)
            {
                var from = Buckets;
                var to = new HashBucket<T>[count + bucketRoom];
                for (int k = 0; k < count; k++) to[k] = from![k];
                copy.Buckets = to;
            }
            count = Bits(below);
            if (count + nodeRoom > 0)
            {
                var from = Nodes;
                var to = new HashNode<T>[count + nodeRoom];
                for (int k = 0; k < count; k++) to[k] = from![k];
                copy.Nodes = to;
            }
            return copy;
        }

        /// <summary>An array of a count of items, or one twice as long (Slots at most) with them where it has no room for one more.</summary>
        static TItem[] Room<TItem>(TItem[]? items, int count)
        {
            if (items != null && items.Length > count) return items;
            var longer = new TItem[Math.Min(Slots, Math.Max(2, count * 2))];
            for (int k = 0; k < count; k++) longer[k] = items![k];
            return longer;
        }

        /// <summary>The bucket at an index, in the slot of a bit, replaced.</summary>
        HashNode<T> Replaced(uint bit, int index, HashBucket<T> bucket)
        {
            var node = Thawed(0, 0);
            var buckets = node.Buckets!;
            buckets[index] = bucket;
            if (Thaws(bucket.Others)) node.Thawing |= bit;
            return node;
        }

        /// <summary>A bucket put in the slot of a bit.</summary>
        HashNode<T> Inserted(uint bit, HashBucket<T> bucket)
        {
            var node = Thawed(1, 0);
            uint data = node.DataMap;
            int count = Bits(data);
            var had = node.Buckets;
            var buckets = Room(had, count);
            if (buckets != had) node.Buckets = buckets;
            int index = IndexOf(data, bit);
            for (int k = count; k > index; k--) buckets[k] = buckets[k - 1];
            buckets[index] = bucket;
            node.DataMap = data | bit;
            if (Thaws(bucket.Others)) node.Thawing |= bit;
            return node;
        }

        /// <summary>The bucket at an index, in the slot of a bit, taken out.</summary>
        HashNode<T> Unbucketed(uint bit, int index)
        {
            var node = Thawed(0, 0);
            uint data = node.DataMap;
            int count = Bits(data);
            var buckets = node.Buckets!;
            for (int k = index; k < count - 1; k++) buckets[k] = buckets[k + 1];
            buckets[count - 1] = default;
            node.DataMap = data & ~bit;
            node.Thawing &= ~bit;
            return node;
        }

        /// <summary>The bucket at an index, in the slot of a bit, replaced by the node below that holds it and another.</summary>
        HashNode<T> Pushed(uint bit, int index, HashNode<T> below)
        {
            var node = Thawed(0, 1).Unbucketed(bit, index);
            uint map = node.NodeMap;
            int count = Bits(map);
            var had = node.Nodes;
            var nodes = Room(had, count);
            if (nodes != had) node.Nodes = nodes;
            int at = IndexOf(map, bit);
            for (int k = count; k > at; k--) nodes[k] = nodes[k - 1];
            nodes[at] = below;
            node.NodeMap = map | bit;
            node.Thawing |= bit;
            return node;
        }

        /// <summary>The node below at an index, in the slot of a bit, replaced by its one bucket.</summary>
        HashNode<T> Inlined(uint bit, int index, HashBucket<T> bucket)
        {
            var node = Thawed(1, 0);
            uint map = node.NodeMap;
            int count = Bits(map);
            var nodes = node.Nodes!;
            for (int k = index; k < count - 1; k++) nodes[k] = nodes[k + 1];
            nodes[count - 1] = null!;
            node.NodeMap = map & ~bit;
            node.Thawing &= ~bit;
            return node.Inserted(bit, bucket);
        }

        /// <summary>The node below at an index, in the slot of a bit, replaced by another (a changed copy, or the one node below it).</summary>
        HashNode<T> Relinked(uint bit, int index, HashNode<T> below)
        {
            var node = Thawed(0, 0);
            var nodes = node.Nodes!;
            nodes[index] = below;
            if (below.Frozen) node.Thawing &= ~bit;
            else node.Thawing |= bit;
            return node;
        }
    }

    /// <summary>
    /// A walk over a trie of buckets in .NET's order: the hashes from the least, each bucket's first item, then its list's
    /// in order. Counted, so that an enumerator holding it frees it with itself.
    /// </summary>
    [Counted]
    sealed class HashWalk<T>
    {
        // The nodes from the root to the one walked (Levels at most), and the slots in each before the next to look at.
        readonly HashNode<T>?[] _nodes = new HashNode<T>?[HashNode<T>.Levels + 1];
        readonly uint[] _done = new uint[HashNode<T>.Levels + 1];
        int _depth;
        // The list of the bucket walked (kept from the last bucket that had one), how many items it has here, the next one's index.
        ListNode<T>? _others;
        int _othersCount;
        int _index;
        T _current = default!;

        internal HashWalk(HashNode<T>? root)
        {
            if (root == null) return;
            _nodes[0] = root;
            _depth = 1;
        }

        internal T Current => _current;

        internal bool MoveNext()
        {
            if (_index < _othersCount)
            {
                _current = ListNode<T>.ItemAt(_others!, _index++);
                return true;
            }
            var nodes = _nodes;
            var done = _done;
            int depth = _depth;
            while (depth > 0)
            {
                var node = nodes[depth - 1]!;
                uint data = node.DataMap;
                uint rest = (data | node.NodeMap) & ~done[depth - 1];
                if (rest == 0)
                {
                    nodes[--depth] = null;
                    continue;
                }
                uint bit = rest & unchecked(0u - rest);
                done[depth - 1] |= bit | (bit - 1);
                if ((data & bit) != 0)
                {
                    var buckets = node.Buckets!;
                    int i = HashNode<T>.IndexOf(data, bit);
                    _current = buckets[i].First;
                    var others = buckets[i].Others;
                    if (others == null) _othersCount = 0;
                    else
                    {
                        _others = others;
                        _othersCount = others.Count;
                    }
                    _index = 0;
                    _depth = depth;
                    return true;
                }
                nodes[depth] = node.Nodes![HashNode<T>.IndexOf(node.NodeMap, bit)];
                done[depth] = 0;
                depth++;
            }
            _depth = 0;
            return false;
        }
    }

    /// <summary>
    /// A walk over a list's tree in its order or in reverse, from an index, a count of items (.NET's ImmutableList&lt;T&gt;.Enumerator):
    /// the nodes from the root down to the next one on a stack of its own, as deep as the tree. Counted, so that an
    /// enumerator holding it frees it with itself; its copies share it, as .NET's share their stack, so that one disposed
    /// is disposed for all.
    /// </summary>
    [Counted]
    sealed class ListWalk<T>
    {
        readonly ListNode<T>? _root;
        readonly ListNode<T>?[]? _stack;
        readonly int _startIndex;
        readonly int _count;
        readonly bool _reversed;
        int _depth;
        int _remaining;
        ListNode<T>? _current;
        internal bool Disposed;

        /// <summary>A walk of count items from startIndex, the list's every item where count is -1 (from its last in reverse where startIndex is -1).</summary>
        internal ListWalk(ListNode<T>? root, int startIndex, int count, bool reversed)
        {
            _root = root;
            int all = ListNode<T>.CountOf(root);
            _startIndex = startIndex >= 0 ? startIndex : reversed ? all - 1 : 0;
            _count = count == -1 ? all : count;
            _reversed = reversed;
            if (_count > 0 && root != null) _stack = new ListNode<T>?[root.Height];
            Reset();
        }

        internal bool HasCurrent => _current != null;

        internal T Current => _current!.Key;

        ListNode<T>? Next(ListNode<T> node) => _reversed ? node.Left : node.Right;

        ListNode<T>? Previous(ListNode<T> node) => _reversed ? node.Right : node.Left;

        /// <summary>Back before the first item: the path down to it, as .NET's ResetStack makes it.</summary>
        internal void Reset()
        {
            _remaining = _count;
            _current = null;
            var stack = _stack;
            if (stack == null) return;
            for (int k = 0; k < _depth; k++) stack[k] = null;
            _depth = 0;
            var node = _root;
            int skip = _reversed ? ListNode<T>.CountOf(_root) - _startIndex - 1 : _startIndex;
            while (node != null)
            {
                int before = ListNode<T>.CountOf(Previous(node));
                if (skip == before) break;
                if (skip < before)
                {
                    stack[_depth++] = node;
                    node = Previous(node);
                }
                else
                {
                    skip -= before + 1;
                    node = Next(node);
                }
            }
            if (node != null) stack[_depth++] = node;
        }

        internal bool MoveNext()
        {
            if (_remaining > 0)
            {
                var node = Pop();
                if (node != null)
                {
                    _current = node;
                    _remaining--;
                    return true;
                }
            }
            _current = null;
            return false;
        }

        /// <summary>
        /// The next node off the stack, the path to the one after it pushed (null where the stack is empty): the stack's step
        /// alone, for ImmutableList's enumerator, whose copies share the stack and each keep their own current item and count
        /// left, as .NET's do.
        /// </summary>
        internal ListNode<T>? Pop()
        {
            var stack = _stack;
            if (stack == null || _depth == 0) return null;
            var node = stack[--_depth]!;
            stack[_depth] = null;
            for (var next = Next(node); next != null; next = Previous(next)) stack[_depth++] = next;
            return node;
        }
    }
}
