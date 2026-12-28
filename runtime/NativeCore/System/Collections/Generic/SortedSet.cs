// .NET's SortedSet<T> in the native core (TO-DO "Native C#: PriorityQueue, SortedSet, SortedList and LinkedList"): .NET 10's
// red-black tree (top-down insertion and removal), its views (GetViewBetween), its set operations and its enumerator,
// ported from its code, so that the comparer is called on the same pairs in the same order, a view sees its set's changes,
// and an enumerator detects a change as .NET's does (the set's version; adding an item the set has already counts as one).
// The set owns its nodes: it frees a node when it removes it and the rest with itself. A view (GetViewBetween's result,
// the caller's to free) shares its set's nodes and frees none of them; free it before its set, or leave it unused after.
// Natively the set is not ISerializable or IDeserializationCallback (no formatter serialization), and its enumerator keeps
// the item it is at, which .NET reads from the node, so that a node removed after MoveNext is never read.
#nullable enable
namespace System.Collections.Generic
{
    using System.Collections;
    using System.Diagnostics.CodeAnalysis;
    using System.Numerics;

    public class SortedSet<T> : ISet<T>, ICollection<T>, ICollection, IReadOnlyCollection<T>, IReadOnlySet<T>
    {
        // .NET's TreeRotation.
        const int RotateLeftCase = 0;
        const int RotateLeftRightCase = 1;
        const int RotateRightCase = 2;
        const int RotateRightLeftCase = 3;

        Node? root;
        readonly IComparer<T> comparer;
        int count;
        int version;

        public SortedSet() { comparer = Comparer<T>.Default; }

        /// <summary>Items ordered by the comparer, which the set does not own; null for Comparer&lt;T&gt;.Default.</summary>
        public SortedSet(IComparer<T>? comparer) { this.comparer = comparer ?? Comparer<T>.Default; }

        public SortedSet(IEnumerable<T> collection) : this(collection, Comparer<T>.Default) { }

        public SortedSet(IEnumerable<T> collection, IComparer<T>? comparer) : this(comparer)
        {
            ArgumentNullException.ThrowIfNull(collection, nameof(collection));
            if (collection is SortedSet<T> sortedSet && !(sortedSet is TreeSubSet) && HasEqualComparer(sortedSet))
            {
                if (sortedSet.Count > 0)
                {
                    count = sortedSet.count;
                    root = sortedSet.root!.DeepClone(count);
                }
                return;
            }
            T[] elements = ToArray(collection, out int length);
            if (length > 0)
            {
                Array.Sort(elements, 0, length, this.comparer);
                int index = 1;
                for (int i = 1; i < length; i++)
                    if (this.comparer.Compare(elements[i], elements[i - 1]) != 0) elements[index++] = elements[i];
                length = index;
                root = ConstructRootFromSortedArray(elements, 0, length - 1, null);
                count = length;
            }
        }

        /// <summary>A set frees its nodes with itself; a view's are its set's.</summary>
        ~SortedSet()
        {
            if (this is TreeSubSet) return;
            FreeTree(root);
        }

        /// <summary>Frees a tree of the set's nodes.</summary>
        static void FreeTree(Node? node)
        {
            while (node != null)
            {
                FreeTree(node.Left);
                var right = node.Right;
                Object.Free(node);
                node = right;
            }
        }

        /// <summary>.NET's EnumerableHelpers.ToArray: a collection's items into an array of its count, others into one that starts at 4 and doubles.</summary>
        static T[] ToArray(IEnumerable<T> source, out int length)
        {
            if (source is ICollection<T> collection)
            {
                int size = collection.Count;
                if (size != 0)
                {
                    var array = new T[size];
                    collection.CopyTo(array, 0);
                    length = size;
                    return array;
                }
            }
            else
            {
                T[]? array = null;
                int size = 0;
                foreach (var item in source)
                {
                    if (array == null) array = new T[4];
                    else if (size == array.Length)
                    {
                        int newLength = size << 1;
                        if ((uint)newLength > (uint)Array.MaxLength) newLength = Array.MaxLength <= size ? size + 1 : Array.MaxLength;
                        Array.Resize(ref array, newLength);
                    }
                    array[size++] = item;
                }
                if (array != null)
                {
                    length = size;
                    return array;
                }
            }
            length = 0;
            return new T[0];
        }

        void AddAllElements(IEnumerable<T> collection)
        {
            foreach (T item in collection)
                if (!Contains(item)) Add(item);
        }

        void RemoveAllElements(IEnumerable<T> collection)
        {
            T min = Min;
            T max = Max;
            foreach (T item in collection)
                if (!(comparer.Compare(item, min) < 0 || comparer.Compare(item, max) > 0) && Contains(item)) Remove(item);
        }

        bool ContainsAllElements(IEnumerable<T> collection)
        {
            foreach (T item in collection)
                if (!Contains(item)) return false;
            return true;
        }

        /// <summary>Calls the action on the set's nodes in order, until it returns false.</summary>
        internal virtual bool InOrderTreeWalk(Func<Node, bool> action)
        {
            if (root == null) return true;
            var stack = new Stack<Node>(2 * Log2(Count + 1));
            try
            {
                Node? current = root;
                while (current != null)
                {
                    stack.Push(current);
                    current = current.Left;
                }
                while (stack.Count != 0)
                {
                    current = stack.Pop();
                    if (!action(current)) return false;
                    Node? node = current.Right;
                    while (node != null)
                    {
                        stack.Push(node);
                        node = node.Left;
                    }
                }
                return true;
            }
            finally
            {
                Object.Free(stack);
            }
        }

        /// <summary>Calls the action on the set's nodes level by level, until it returns false.</summary>
        internal virtual bool BreadthFirstTreeWalk(Func<Node, bool> action)
        {
            if (root == null) return true;
            var processQueue = new Queue<Node>();
            try
            {
                processQueue.Enqueue(root);
                while (processQueue.Count != 0)
                {
                    Node current = processQueue.Dequeue();
                    if (!action(current)) return false;
                    if (current.Left != null) processQueue.Enqueue(current.Left);
                    if (current.Right != null) processQueue.Enqueue(current.Right);
                }
                return true;
            }
            finally
            {
                Object.Free(processQueue);
            }
        }

        public int Count
        {
            get
            {
                VersionCheck(true);
                return count;
            }
        }

        public IComparer<T> Comparer => comparer;

        bool ICollection<T>.IsReadOnly => false;

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        /// <summary>Brings a view up to date with its set (its root, and its count when asked); a set is always.</summary>
        internal virtual void VersionCheck(bool updateCount = false) { }

        internal virtual int TotalCount() => Count;

        /// <summary>Whether a view's set has changed since the view last brought itself up to date; a set never is.</summary>
        internal virtual bool IsStale => false;

        internal virtual bool IsWithinRange(T item) => true;

        public bool Add(T item) => AddIfNotPresent(item);

        void ICollection<T>.Add(T item) => Add(item);

        internal virtual bool AddIfNotPresent(T item)
        {
            if (root == null)
            {
                root = new Node(item, false);
                count = 1;
                version++;
                return true;
            }
            Node? current = root;
            Node? parent = null;
            Node? grandParent = null;
            Node? greatGrandParent = null;
            version++;
            int order = 0;
            while (current != null)
            {
                order = comparer.Compare(item, current.Item);
                if (order == 0)
                {
                    root.ColorBlack();
                    return false;
                }
                if (current.Is4Node)
                {
                    current.Split4Node();
                    if (Node.IsNonNullRed(parent)) InsertionBalance(current, ref parent!, grandParent!, greatGrandParent!);
                }
                greatGrandParent = grandParent;
                grandParent = parent;
                parent = current;
                current = order < 0 ? current.Left : current.Right;
            }
            var node = new Node(item, true);
            if (order > 0) parent!.Right = node;
            else parent!.Left = node;
            if (parent.IsRed) InsertionBalance(node, ref parent!, grandParent!, greatGrandParent!);
            root.ColorBlack();
            ++count;
            return true;
        }

        public bool Remove(T item) => DoRemove(item);

        internal virtual bool DoRemove(T item)
        {
            if (root == null) return false;
            version++;
            Node? current = root;
            Node? parent = null;
            Node? grandParent = null;
            Node? match = null;
            Node? parentOfMatch = null;
            bool foundMatch = false;
            while (current != null)
            {
                if (current.Is2Node)
                {
                    if (parent == null) current.ColorRed();
                    else
                    {
                        Node sibling = parent.GetSibling(current)!;
                        if (sibling.IsRed)
                        {
                            if (parent.Right == sibling) parent.RotateLeft();
                            else parent.RotateRight();
                            parent.ColorRed();
                            sibling.ColorBlack();
                            ReplaceChildOrRoot(grandParent, parent, sibling);
                            grandParent = sibling;
                            if (parent == match) parentOfMatch = sibling;
                            sibling = parent.GetSibling(current)!;
                        }
                        if (sibling.Is2Node) parent.Merge2Nodes();
                        else
                        {
                            Node newGrandParent = parent.Rotate(parent.GetRotation(current, sibling))!;
                            newGrandParent.Red = parent.Red;
                            parent.ColorBlack();
                            current.ColorRed();
                            ReplaceChildOrRoot(grandParent, parent, newGrandParent);
                            if (parent == match) parentOfMatch = newGrandParent;
                        }
                    }
                }
                int order = foundMatch ? -1 : comparer.Compare(item, current.Item);
                if (order == 0)
                {
                    foundMatch = true;
                    match = current;
                    parentOfMatch = parent;
                }
                grandParent = parent;
                parent = current;
                current = order < 0 ? current.Left : current.Right;
            }
            if (match != null)
            {
                ReplaceNode(match, parentOfMatch, parent!, grandParent);
                --count;
                Object.Free(match);
            }
            root?.ColorBlack();
            return foundMatch;
        }

        public virtual void Clear()
        {
            FreeTree(root);
            root = null;
            count = 0;
            ++version;
        }

        public virtual bool Contains(T item) => FindNode(item) != null;

        public void CopyTo(T[] array) => CopyTo(array, 0, Count);

        public void CopyTo(T[] array, int index) => CopyTo(array, index, Count);

        public void CopyTo(T[] array, int index, int count)
        {
            ArgumentNullException.ThrowIfNull(array, nameof(array));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if (count > array.Length - index) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
            count += index;
            InOrderTreeWalk(node =>
            {
                if (index >= count) return false;
                array[index++] = node.Item;
                return true;
            });
        }

        void ICollection.CopyTo(Array array, int index)
        {
            ArgumentNullException.ThrowIfNull(array, nameof(array));
            if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.", nameof(array));
            if (array.GetLowerBound(0) != 0) throw new ArgumentException("The lower bound of target array must be zero.", nameof(array));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            if (array.Length - index < Count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");
            if (array is T[] tarray)
            {
                CopyTo(tarray, index);
                return;
            }
            if (array is not object?[] objects) throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
            try
            {
                InOrderTreeWalk(node =>
                {
                    objects[index++] = node.Item;
                    return true;
                });
            }
            catch (ArrayTypeMismatchException)
            {
                throw new ArgumentException("Target array type is not compatible with the type of items in the collection.", nameof(array));
            }
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        void InsertionBalance(Node current, ref Node parent, Node grandParent, Node greatGrandParent)
        {
            bool parentIsOnRight = grandParent.Right == parent;
            bool currentIsOnRight = parent.Right == current;
            Node newChildOfGreatGrandParent;
            if (parentIsOnRight == currentIsOnRight) newChildOfGreatGrandParent = currentIsOnRight ? grandParent.RotateLeft() : grandParent.RotateRight();
            else
            {
                newChildOfGreatGrandParent = currentIsOnRight ? grandParent.RotateLeftRight() : grandParent.RotateRightLeft();
                parent = greatGrandParent;
            }
            grandParent.ColorRed();
            newChildOfGreatGrandParent.ColorBlack();
            ReplaceChildOrRoot(greatGrandParent, grandParent, newChildOfGreatGrandParent);
        }

        void ReplaceChildOrRoot(Node? parent, Node child, Node? newChild)
        {
            if (parent != null) parent.ReplaceChild(child, newChild);
            else root = newChild;
        }

        void ReplaceNode(Node match, Node? parentOfMatch, Node successor, Node? parentOfSuccessor)
        {
            Node? replacement = successor;
            if (successor == match) replacement = match.Left;
            else
            {
                successor.Right?.ColorBlack();
                if (parentOfSuccessor != match)
                {
                    parentOfSuccessor!.Left = successor.Right;
                    successor.Right = match.Right;
                }
                successor.Left = match.Left;
            }
            if (replacement != null) replacement.Red = match.Red;
            ReplaceChildOrRoot(parentOfMatch, match, replacement);
        }

        internal virtual Node? FindNode(T item)
        {
            Node? current = root;
            while (current != null)
            {
                int order = comparer.Compare(item, current.Item);
                if (order == 0) return current;
                current = order < 0 ? current.Left : current.Right;
            }
            return null;
        }

        /// <summary>
        /// .NET's index of an item for the set operations' marks: a set's is the item's place in a full binary tree of its
        /// shape (beyond its count when the tree is deep, where .NET's marks do not reach), a view's its place in order.
        /// </summary>
        internal virtual int InternalIndexOf(T item)
        {
            Node? current = root;
            int index = 0;
            while (current != null)
            {
                int order = comparer.Compare(item, current.Item);
                if (order == 0) return index;
                current = order < 0 ? current.Left : current.Right;
                index = order < 0 ? 2 * index + 1 : 2 * index + 2;
            }
            return -1;
        }

        Node? FindRange(T from, T to, bool lowerBoundActive, bool upperBoundActive)
        {
            Node? current = root;
            while (current != null)
            {
                if (lowerBoundActive && comparer.Compare(from, current.Item) > 0) current = current.Right;
                else if (upperBoundActive && comparer.Compare(to, current.Item) < 0) current = current.Left;
                else return current;
            }
            return null;
        }

        public static IEqualityComparer<SortedSet<T>> CreateSetComparer() => CreateSetComparer(null);

        /// <summary>A new comparer of sets, which the caller frees; it does not own the member comparer.</summary>
        public static IEqualityComparer<SortedSet<T>> CreateSetComparer(IEqualityComparer<T>? memberEqualityComparer) => new SetEqualityComparer(memberEqualityComparer);

        static bool SortedSetEquals(SortedSet<T>? set1, SortedSet<T>? set2, IComparer<T> comparer)
        {
            if (set1 == null) return set2 == null;
            if (set2 == null) return false;
            if (set1.HasEqualComparer(set2)) return set1.Count == set2.Count && set1.SetEquals(set2);
            foreach (T item1 in set1)
            {
                bool found = false;
                foreach (T item2 in set2)
                {
                    if (comparer.Compare(item1, item2) == 0)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) return false;
            }
            return true;
        }

        bool HasEqualComparer(SortedSet<T> other) => ReferenceEquals(Comparer, other.Comparer) || Comparer.Equals(other.Comparer);

        public void UnionWith(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            var asSorted = other as SortedSet<T>;
            var treeSubset = this as TreeSubSet;
            if (treeSubset != null) VersionCheck();
            if (asSorted != null && treeSubset == null && Count == 0)
            {
                var dummy = new SortedSet<T>(asSorted, comparer);
                FreeTree(root);
                root = dummy.root;
                count = dummy.count;
                version++;
                dummy.root = null;
                Object.Free(dummy);
                return;
            }
            if (asSorted != null && treeSubset == null && HasEqualComparer(asSorted) && asSorted.Count > Count / 2)
            {
                var merged = new T[asSorted.Count + Count];
                int c = 0;
                Enumerator mine = GetEnumerator();
                Enumerator theirs = asSorted.GetEnumerator();
                bool mineEnded = !mine.MoveNext(), theirsEnded = !theirs.MoveNext();
                while (!mineEnded && !theirsEnded)
                {
                    int comp = Comparer.Compare(mine.Current, theirs.Current);
                    if (comp < 0)
                    {
                        merged[c++] = mine.Current;
                        mineEnded = !mine.MoveNext();
                    }
                    else if (comp == 0)
                    {
                        merged[c++] = theirs.Current;
                        mineEnded = !mine.MoveNext();
                        theirsEnded = !theirs.MoveNext();
                    }
                    else
                    {
                        merged[c++] = theirs.Current;
                        theirsEnded = !theirs.MoveNext();
                    }
                }
                if (!mineEnded || !theirsEnded)
                {
                    Enumerator remaining = mineEnded ? theirs : mine;
                    do
                    {
                        merged[c++] = remaining.Current;
                    }
                    while (remaining.MoveNext());
                }
                FreeTree(root);
                root = null;
                root = ConstructRootFromSortedArray(merged, 0, c - 1, null);
                count = c;
                version++;
            }
            else AddAllElements(other);
        }

        static Node? ConstructRootFromSortedArray(T[] arr, int startIndex, int endIndex, Node? redNode)
        {
            int size = endIndex - startIndex + 1;
            Node root;
            switch (size)
            {
                case 0:
                    return null;
                case 1:
                    root = new Node(arr[startIndex], false);
                    if (redNode != null) root.Left = redNode;
                    break;
                case 2:
                    root = new Node(arr[startIndex], false);
                    root.Right = new Node(arr[endIndex], false);
                    root.Right.ColorRed();
                    if (redNode != null) root.Left = redNode;
                    break;
                case 3:
                    root = new Node(arr[startIndex + 1], false);
                    root.Left = new Node(arr[startIndex], false);
                    root.Right = new Node(arr[endIndex], false);
                    if (redNode != null) root.Left.Left = redNode;
                    break;
                default:
                    int midpt = (startIndex + endIndex) / 2;
                    root = new Node(arr[midpt], false);
                    root.Left = ConstructRootFromSortedArray(arr, startIndex, midpt - 1, redNode);
                    root.Right = size % 2 == 0
                        ? ConstructRootFromSortedArray(arr, midpt + 2, endIndex, new Node(arr[midpt + 1], true))
                        : ConstructRootFromSortedArray(arr, midpt + 1, endIndex, null);
                    break;
            }
            return root;
        }

        public virtual void IntersectWith(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (Count == 0) return;
            if (ReferenceEquals(other, this)) return;
            var asSorted = other as SortedSet<T>;
            var treeSubset = this as TreeSubSet;
            if (treeSubset != null) VersionCheck();
            if (asSorted != null && treeSubset == null && HasEqualComparer(asSorted))
            {
                var merged = new T[Count];
                int c = 0;
                Enumerator mine = GetEnumerator();
                Enumerator theirs = asSorted.GetEnumerator();
                bool mineEnded = !mine.MoveNext(), theirsEnded = !theirs.MoveNext();
                T max = Max;
                while (!mineEnded && !theirsEnded && Comparer.Compare(theirs.Current, max) <= 0)
                {
                    int comp = Comparer.Compare(mine.Current, theirs.Current);
                    if (comp < 0) mineEnded = !mine.MoveNext();
                    else if (comp == 0)
                    {
                        merged[c++] = theirs.Current;
                        mineEnded = !mine.MoveNext();
                        theirsEnded = !theirs.MoveNext();
                    }
                    else theirsEnded = !theirs.MoveNext();
                }
                FreeTree(root);
                root = null;
                root = ConstructRootFromSortedArray(merged, 0, c - 1, null);
                count = c;
                version++;
            }
            else IntersectWithEnumerable(other);
        }

        void IntersectWithEnumerable(IEnumerable<T> other)
        {
            var toSave = new List<T>(Count);
            try
            {
                foreach (T item in other)
                    if (Contains(item)) toSave.Add(item);
                Clear();
                foreach (T item in toSave) Add(item);
            }
            finally
            {
                Object.Free(toSave);
            }
        }

        public void ExceptWith(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (count == 0) return;
            if (ReferenceEquals(other, this))
            {
                Clear();
                return;
            }
            if (other is SortedSet<T> asSorted && HasEqualComparer(asSorted))
            {
                if (!(comparer.Compare(asSorted.Max, Min) < 0 || comparer.Compare(asSorted.Min, Max) > 0))
                {
                    T min = Min;
                    T max = Max;
                    foreach (T item in other)
                    {
                        if (comparer.Compare(item, min) < 0) continue;
                        if (comparer.Compare(item, max) > 0) break;
                        Remove(item);
                    }
                }
            }
            else RemoveAllElements(other);
        }

        public void SymmetricExceptWith(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (Count == 0)
            {
                UnionWith(other);
                return;
            }
            if (ReferenceEquals(other, this))
            {
                Clear();
                return;
            }
            if (other is SortedSet<T> asSorted && HasEqualComparer(asSorted)) SymmetricExceptWithSameComparer(asSorted);
            else
            {
                T[] elements = ToArray(other, out int length);
                Array.Sort(elements, 0, length, Comparer);
                SymmetricExceptWithSameComparer(elements, length);
            }
        }

        void SymmetricExceptWithSameComparer(SortedSet<T> other)
        {
            foreach (T item in other)
            {
                if (!Contains(item)) Add(item);
                else Remove(item);
            }
        }

        void SymmetricExceptWithSameComparer(T[] other, int count)
        {
            if (count == 0) return;
            T previous = other[0];
            for (int i = 0; i < count; i++)
            {
                while (i < count && i != 0 && comparer.Compare(other[i], previous) == 0) i++;
                if (i >= count) break;
                T current = other[i];
                if (!Contains(current)) Add(current);
                else Remove(current);
                previous = current;
            }
        }

        public bool IsSubsetOf(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (Count == 0) return true;
            if (other is SortedSet<T> asSorted && HasEqualComparer(asSorted))
            {
                if (Count > asSorted.Count) return false;
                return IsSubsetOfSortedSetWithSameComparer(asSorted);
            }
            var result = CheckUniqueAndUnfoundElements(other, false);
            return result.UniqueCount == Count && result.UnfoundCount >= 0;
        }

        bool IsSubsetOfSortedSetWithSameComparer(SortedSet<T> asSorted)
        {
            SortedSet<T> prunedOther = asSorted.GetViewBetween(Min, Max);
            try
            {
                foreach (T item in this)
                    if (!prunedOther.Contains(item)) return false;
                return true;
            }
            finally
            {
                Object.Free(prunedOther);
            }
        }

        public bool IsProperSubsetOf(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (other is ICollection c && Count == 0) return c.Count > 0;
            if (other is SortedSet<T> asSorted && HasEqualComparer(asSorted))
            {
                if (Count >= asSorted.Count) return false;
                return IsSubsetOfSortedSetWithSameComparer(asSorted);
            }
            var result = CheckUniqueAndUnfoundElements(other, false);
            return result.UniqueCount == Count && result.UnfoundCount > 0;
        }

        public bool IsSupersetOf(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (other is ICollection c && c.Count == 0) return true;
            if (other is SortedSet<T> asSorted && HasEqualComparer(asSorted))
            {
                if (Count < asSorted.Count) return false;
                return ContainsSortedSet(asSorted);
            }
            return ContainsAllElements(other);
        }

        /// <summary>Whether the items of a set with an equal comparer are all in the part of this set between its least and greatest.</summary>
        bool ContainsSortedSet(SortedSet<T> asSorted)
        {
            SortedSet<T> pruned = GetViewBetween(asSorted.Min, asSorted.Max);
            try
            {
                foreach (T item in asSorted)
                    if (!pruned.Contains(item)) return false;
                return true;
            }
            finally
            {
                Object.Free(pruned);
            }
        }

        public bool IsProperSupersetOf(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (Count == 0) return false;
            if (other is ICollection c && c.Count == 0) return true;
            if (other is SortedSet<T> asSorted && HasEqualComparer(asSorted))
            {
                if (asSorted.Count >= Count) return false;
                return ContainsSortedSet(asSorted);
            }
            var result = CheckUniqueAndUnfoundElements(other, true);
            return result.UniqueCount < Count && result.UnfoundCount == 0;
        }

        public bool SetEquals(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (other is SortedSet<T> asSorted && HasEqualComparer(asSorted))
            {
                Enumerator mine = GetEnumerator();
                Enumerator theirs = asSorted.GetEnumerator();
                bool mineEnded = !mine.MoveNext();
                bool theirsEnded = !theirs.MoveNext();
                while (!mineEnded && !theirsEnded)
                {
                    if (Comparer.Compare(mine.Current, theirs.Current) != 0) return false;
                    mineEnded = !mine.MoveNext();
                    theirsEnded = !theirs.MoveNext();
                }
                return mineEnded && theirsEnded;
            }
            var result = CheckUniqueAndUnfoundElements(other, true);
            return result.UniqueCount == Count && result.UnfoundCount == 0;
        }

        public bool Overlaps(IEnumerable<T> other)
        {
            ArgumentNullException.ThrowIfNull(other, nameof(other));
            if (Count == 0) return false;
            if (other is ICollection<T> c && c.Count == 0) return false;
            if (other is SortedSet<T> asSorted && HasEqualComparer(asSorted) && (comparer.Compare(Min, asSorted.Max) > 0 || comparer.Compare(Max, asSorted.Min) < 0)) return false;
            foreach (T item in other)
                if (Contains(item)) return true;
            return false;
        }

        /// <summary>
        /// .NET's count of the other's items that are this set's, each once, and of those that are not (stopping at the
        /// first when asked). An item is marked by its InternalIndexOf in bits as many as the set's count, and .NET marks
        /// none past them: an item found there counts again each time the other has it.
        /// </summary>
        (int UniqueCount, int UnfoundCount) CheckUniqueAndUnfoundElements(IEnumerable<T> other, bool returnIfUnfound)
        {
            if (Count == 0)
            {
                int numElementsInOther = 0;
                foreach (T item in other)
                {
                    numElementsInOther++;
                    break;
                }
                return (0, numElementsInOther);
            }
            int originalLastIndex = Count;
            var bits = new int[originalLastIndex > 0 ? (originalLastIndex - 1) / 32 + 1 : 0];
            int unfoundCount = 0;
            int uniqueFoundCount = 0;
            foreach (T item in other)
            {
                int index = InternalIndexOf(item);
                if (index >= 0)
                {
                    uint word = (uint)index / 32;
                    int bit = 1 << (int)((uint)index % 32 & 31);
                    bool marked = word < (uint)bits.Length && (bits[word] & bit) != 0;
                    if (!marked)
                    {
                        if (word < (uint)bits.Length) bits[word] |= bit;
                        uniqueFoundCount++;
                    }
                }
                else
                {
                    unfoundCount++;
                    if (returnIfUnfound) break;
                }
            }
            return (uniqueFoundCount, unfoundCount);
        }

        public int RemoveWhere(Predicate<T> match)
        {
            ArgumentNullException.ThrowIfNull(match, nameof(match));
            var matches = new List<T>(Count);
            try
            {
                BreadthFirstTreeWalk(n =>
                {
                    if (match(n.Item)) matches.Add(n.Item);
                    return true;
                });
                int actuallyRemoved = 0;
                for (int i = matches.Count - 1; i >= 0; i--)
                    if (Remove(matches[i])) actuallyRemoved++;
                return actuallyRemoved;
            }
            finally
            {
                Object.Free(matches);
            }
        }

        public T? Min => MinInternal;

        internal virtual T MinInternal
        {
            get
            {
                if (root == null) return default!;
                Node current = root;
                while (current.Left != null) current = current.Left;
                return current.Item;
            }
        }

        public T? Max => MaxInternal;

        internal virtual T MaxInternal
        {
            get
            {
                if (root == null) return default!;
                Node current = root;
                while (current.Right != null) current = current.Right;
                return current.Item;
            }
        }

        /// <summary>The items in reverse order, a new iterator the caller frees; its enumerator detects a change as GetEnumerator's does.</summary>
        public IEnumerable<T> Reverse()
        {
            var e = new Enumerator(this, true);
            while (e.MoveNext()) yield return e.Current;
        }

        /// <summary>A view of the items from lowerValue to upperValue, a new object the caller frees before the set.</summary>
        public virtual SortedSet<T> GetViewBetween(T lowerValue, T upperValue)
        {
            if (Comparer.Compare(lowerValue, upperValue) > 0) throw new ArgumentException("Must be less than or equal to upperValue.", nameof(lowerValue));
            return new TreeSubSet(this, lowerValue, upperValue, true, true);
        }

        public bool TryGetValue(T equalValue, [MaybeNullWhen(false)] out T actualValue)
        {
            Node? node = FindNode(equalValue);
            if (node != null)
            {
                actualValue = node.Item;
                return true;
            }
            actualValue = default;
            return false;
        }

        static int Log2(int value) => BitOperations.Log2((uint)value);

        /// <summary>A node of the tree, red or black; the set frees it.</summary>
        internal sealed class Node
        {
            public T Item;
            public Node? Left;
            public Node? Right;
            public bool Red;

            public Node(T item, bool red)
            {
                Item = item;
                Red = red;
            }

            public static bool IsNonNullRed(Node? node) => node != null && node.Red;

            public static bool IsNullOrBlack(Node? node) => node == null || !node.Red;

            public bool IsBlack => !Red;

            public bool IsRed => Red;

            public bool Is2Node => !Red && IsNullOrBlack(Left) && IsNullOrBlack(Right);

            public bool Is4Node => IsNonNullRed(Left) && IsNonNullRed(Right);

            public void ColorBlack() => Red = false;

            public void ColorRed() => Red = true;

            /// <summary>A copy of the tree under this node, which the copying set owns.</summary>
            public Node DeepClone(int count)
            {
                Node newRoot = ShallowClone();
                var pendingNodes = new Stack<(Node Source, Node Target)>(2 * Log2(count) + 2);
                try
                {
                    pendingNodes.Push((this, newRoot));
                    while (pendingNodes.Count != 0)
                    {
                        var next = pendingNodes.Pop();
                        if (next.Source.Left is Node left)
                        {
                            Node clonedNode = left.ShallowClone();
                            next.Target.Left = clonedNode;
                            pendingNodes.Push((left, clonedNode));
                        }
                        if (next.Source.Right is Node right)
                        {
                            Node clonedNode = right.ShallowClone();
                            next.Target.Right = clonedNode;
                            pendingNodes.Push((right, clonedNode));
                        }
                    }
                }
                finally
                {
                    Object.Free(pendingNodes);
                }
                return newRoot;
            }

            public int GetRotation(Node current, Node sibling)
            {
                bool currentIsLeftChild = Left == current;
                return IsNonNullRed(sibling.Left)
                    ? (currentIsLeftChild ? RotateRightLeftCase : RotateRightCase)
                    : (currentIsLeftChild ? RotateLeftCase : RotateLeftRightCase);
            }

            public Node? GetSibling(Node node) => node == Left ? Right : Left;

            public Node ShallowClone() => new Node(Item, Red);

            public void Split4Node()
            {
                ColorRed();
                Left!.ColorBlack();
                Right!.ColorBlack();
            }

            public Node? Rotate(int rotation)
            {
                switch (rotation)
                {
                    case RotateRightCase:
                        Left!.Left!.ColorBlack();
                        return RotateRight();
                    case RotateLeftCase:
                        Right!.Right!.ColorBlack();
                        return RotateLeft();
                    case RotateRightLeftCase:
                        return RotateRightLeft();
                    case RotateLeftRightCase:
                        return RotateLeftRight();
                    default:
                        return null;
                }
            }

            public Node RotateLeft()
            {
                Node child = Right!;
                Right = child.Left;
                child.Left = this;
                return child;
            }

            public Node RotateLeftRight()
            {
                Node child = Left!;
                Node grandChild = child.Right!;
                Left = grandChild.Right;
                grandChild.Right = this;
                child.Right = grandChild.Left;
                grandChild.Left = child;
                return grandChild;
            }

            public Node RotateRight()
            {
                Node child = Left!;
                Left = child.Right;
                child.Right = this;
                return child;
            }

            public Node RotateRightLeft()
            {
                Node child = Right!;
                Node grandChild = child.Left!;
                Right = grandChild.Left;
                grandChild.Left = this;
                child.Left = grandChild.Right;
                grandChild.Right = child;
                return grandChild;
            }

            public void Merge2Nodes()
            {
                ColorBlack();
                Left!.ColorRed();
                Right!.ColorRed();
            }

            public void ReplaceChild(Node child, Node? newChild)
            {
                if (Left == child) Left = newChild;
                else Right = newChild;
            }
        }

        /// <summary>
        /// .NET's enumerator of a set: its path of nodes is one stack that the enumerator's copies share, as .NET's
        /// Stack&lt;Node&gt; is; natively two arrays (the nodes, and how many), as deep as the set's tree can be.
        /// </summary>
        public struct Enumerator : IEnumerator<T>
        {
            readonly SortedSet<T> _tree;
            readonly int _version;
            readonly Node?[] _stack;
            readonly int[] _depth;
            Node? _current;
            T _item;
            readonly bool _reverse;

            internal Enumerator(SortedSet<T> set) : this(set, false) { }

            internal Enumerator(SortedSet<T> set, bool reverse)
            {
                _tree = set;
                set.VersionCheck();
                _version = set.version;
                _stack = new Node?[2 * Log2(set.TotalCount() + 1) + 2];
                _depth = new int[1];
                _current = null;
                _item = default!;
                _reverse = reverse;
                Initialize();
            }

            void Push(Node node) => _stack[_depth[0]++] = node;

            Node Pop()
            {
                Node node = _stack[--_depth[0]]!;
                _stack[_depth[0]] = null;
                return node;
            }

            void Initialize()
            {
                _current = null;
                _item = default!;
                Node? node = _tree.root;
                while (node != null)
                {
                    Node? next = _reverse ? node.Right : node.Left;
                    Node? other = _reverse ? node.Left : node.Right;
                    if (_tree.IsWithinRange(node.Item))
                    {
                        Push(node);
                        node = next;
                    }
                    else if (next == null || !_tree.IsWithinRange(next.Item)) node = other;
                    else node = next;
                }
            }

            public bool MoveNext()
            {
                _tree.VersionCheck();
                if (_version != _tree.version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");
                if (_depth[0] == 0)
                {
                    _current = null;
                    _item = default!;
                    return false;
                }
                Node current = Pop();
                _current = current;
                _item = current.Item;
                Node? node = _reverse ? current.Left : current.Right;
                while (node != null)
                {
                    Node? next = _reverse ? node.Right : node.Left;
                    Node? other = _reverse ? node.Left : node.Right;
                    if (_tree.IsWithinRange(node.Item))
                    {
                        Push(node);
                        node = next;
                    }
                    else if (other == null || !_tree.IsWithinRange(other.Item)) node = next;
                    else node = other;
                }
                return true;
            }

            public void Dispose() { }

            public T Current => _current != null ? _item : default!;

            object? IEnumerator.Current
            {
                get
                {
                    if (_current == null) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
                    return _item;
                }
            }

            void IEnumerator.Reset()
            {
                if (_version != _tree.version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");
                while (_depth[0] != 0) Pop();
                // A view whose set changed since it last looked still has its old root, which .NET walks here and natively
                // may be freed: the walk is left out, which nothing sees, as the next MoveNext finds the change and throws.
                if (_tree.IsStale)
                {
                    _current = null;
                    _item = default!;
                    return;
                }
                Initialize();
            }
        }

        /// <summary>.NET's SortedSetEqualityComparer: sets equal by Comparer&lt;T&gt;.Default, hashed by the member comparer.</summary>
        sealed class SetEqualityComparer : IEqualityComparer<SortedSet<T>>
        {
            readonly IComparer<T> _comparer;
            readonly IEqualityComparer<T> _memberEqualityComparer;

            public SetEqualityComparer(IEqualityComparer<T>? memberEqualityComparer)
            {
                _comparer = Comparer<T>.Default;
                _memberEqualityComparer = memberEqualityComparer ?? EqualityComparer<T>.Default;
            }

            public bool Equals(SortedSet<T>? x, SortedSet<T>? y) => SortedSetEquals(x, y, _comparer);

            public int GetHashCode(SortedSet<T> obj)
            {
                int hashCode = 0;
                if (obj != null)
                {
                    foreach (T t in obj)
                        if (t != null) hashCode ^= _memberEqualityComparer.GetHashCode(t) & 0x7FFFFFFF;
                }
                return hashCode;
            }

            public override bool Equals(object? obj) => obj is SetEqualityComparer comparer && ReferenceEquals(_comparer, comparer._comparer);

            public override int GetHashCode() => _comparer.GetHashCode() ^ _memberEqualityComparer.GetHashCode();
        }

        /// <summary>.NET's view of a set between two bounds: its root is its set's highest node in range, and it counts on demand.</summary>
        internal sealed class TreeSubSet : SortedSet<T>
        {
            readonly SortedSet<T> _underlying;
            readonly T _min;
            readonly T _max;
            int _countVersion;
            readonly bool _lBoundActive;
            readonly bool _uBoundActive;

            public TreeSubSet(SortedSet<T> underlying, T min, T max, bool lowerBoundActive, bool upperBoundActive) : base(underlying.Comparer)
            {
                _underlying = underlying;
                _min = min;
                _max = max;
                _lBoundActive = lowerBoundActive;
                _uBoundActive = upperBoundActive;
                root = _underlying.FindRange(_min, _max, _lBoundActive, _uBoundActive);
                count = 0;
                version = -1;
                _countVersion = -1;
            }

            internal override bool AddIfNotPresent(T item)
            {
                if (!IsWithinRange(item)) throw new ArgumentOutOfRangeException(nameof(item));
                bool ret = _underlying.AddIfNotPresent(item);
                VersionCheck();
                return ret;
            }

            public override bool Contains(T item)
            {
                VersionCheck();
                return base.Contains(item);
            }

            internal override bool DoRemove(T item)
            {
                if (!IsWithinRange(item)) return false;
                bool ret = _underlying.Remove(item);
                VersionCheck();
                return ret;
            }

            public override void Clear()
            {
                if (Count == 0) return;
                var toRemove = new List<T>();
                try
                {
                    BreadthFirstTreeWalk(n =>
                    {
                        toRemove.Add(n.Item);
                        return true;
                    });
                    while (toRemove.Count != 0)
                    {
                        _underlying.Remove(toRemove[toRemove.Count - 1]);
                        toRemove.RemoveAt(toRemove.Count - 1);
                    }
                }
                finally
                {
                    Object.Free(toRemove);
                }
                root = null;
                count = 0;
                version = _underlying.version;
            }

            internal override bool IsWithinRange(T item)
            {
                int comp = _lBoundActive ? Comparer.Compare(_min, item) : -1;
                if (comp > 0) return false;
                comp = _uBoundActive ? Comparer.Compare(_max, item) : 1;
                return comp >= 0;
            }

            internal override T MinInternal
            {
                get
                {
                    VersionCheck();
                    Node? current = root;
                    T result = default!;
                    while (current != null)
                    {
                        int comp = _lBoundActive ? Comparer.Compare(_min, current.Item) : -1;
                        if (comp > 0) current = current.Right;
                        else
                        {
                            result = current.Item;
                            if (comp == 0) break;
                            current = current.Left;
                        }
                    }
                    return result;
                }
            }

            internal override T MaxInternal
            {
                get
                {
                    VersionCheck();
                    Node? current = root;
                    T result = default!;
                    while (current != null)
                    {
                        int comp = _uBoundActive ? Comparer.Compare(_max, current.Item) : 1;
                        if (comp < 0) current = current.Left;
                        else
                        {
                            result = current.Item;
                            if (comp == 0) break;
                            current = current.Right;
                        }
                    }
                    return result;
                }
            }

            internal override bool InOrderTreeWalk(Func<Node, bool> action)
            {
                VersionCheck();
                if (root == null) return true;
                var stack = new Stack<Node>(2 * Log2(count + 1));
                try
                {
                    Node? current = root;
                    while (current != null)
                    {
                        if (IsWithinRange(current.Item))
                        {
                            stack.Push(current);
                            current = current.Left;
                        }
                        else if (_lBoundActive && Comparer.Compare(_min, current.Item) > 0) current = current.Right;
                        else current = current.Left;
                    }
                    while (stack.Count != 0)
                    {
                        current = stack.Pop();
                        if (!action(current)) return false;
                        Node? node = current.Right;
                        while (node != null)
                        {
                            if (IsWithinRange(node.Item))
                            {
                                stack.Push(node);
                                node = node.Left;
                            }
                            else if (_lBoundActive && Comparer.Compare(_min, node.Item) > 0) node = node.Right;
                            else node = node.Left;
                        }
                    }
                    return true;
                }
                finally
                {
                    Object.Free(stack);
                }
            }

            internal override bool BreadthFirstTreeWalk(Func<Node, bool> action)
            {
                VersionCheck();
                if (root == null) return true;
                var processQueue = new Queue<Node>();
                try
                {
                    processQueue.Enqueue(root);
                    while (processQueue.Count != 0)
                    {
                        Node current = processQueue.Dequeue();
                        if (IsWithinRange(current.Item) && !action(current)) return false;
                        if (current.Left != null && (!_lBoundActive || Comparer.Compare(_min, current.Item) < 0)) processQueue.Enqueue(current.Left);
                        if (current.Right != null && (!_uBoundActive || Comparer.Compare(_max, current.Item) > 0)) processQueue.Enqueue(current.Right);
                    }
                    return true;
                }
                finally
                {
                    Object.Free(processQueue);
                }
            }

            internal override Node? FindNode(T item)
            {
                if (!IsWithinRange(item)) return null;
                VersionCheck();
                return base.FindNode(item);
            }

            internal override int InternalIndexOf(T item)
            {
                int index = -1;
                foreach (T i in this)
                {
                    index++;
                    if (Comparer.Compare(item, i) == 0) return index;
                }
                return -1;
            }

            internal override void VersionCheck(bool updateCount = false)
            {
                if (version != _underlying.version)
                {
                    root = _underlying.FindRange(_min, _max, _lBoundActive, _uBoundActive);
                    version = _underlying.version;
                }
                if (updateCount && _countVersion != _underlying.version)
                {
                    count = 0;
                    InOrderTreeWalk(n =>
                    {
                        count++;
                        return true;
                    });
                    _countVersion = _underlying.version;
                }
            }

            internal override int TotalCount() => _underlying.Count;

            internal override bool IsStale => version != _underlying.version;

            public override SortedSet<T> GetViewBetween(T lowerValue, T upperValue)
            {
                if (_lBoundActive && Comparer.Compare(_min, lowerValue) > 0) throw new ArgumentOutOfRangeException(nameof(lowerValue));
                if (_uBoundActive && Comparer.Compare(_max, upperValue) < 0) throw new ArgumentOutOfRangeException(nameof(upperValue));
                return (TreeSubSet)_underlying.GetViewBetween(lowerValue, upperValue);
            }
        }
    }
}
