// C#'s rectangular arrays as objects (TO-DO "Native C#: Rectangular Arrays as Objects"): a T[,] is the core's Array2D and a T[,,]
// or more its ArrayND, structs, and as object, System.Array or the non-generic IEnumerable, ICollection and IList a rectangular array
// is the one box of this struct that it makes with its elements (Array2D's and ArrayND's Self), so that it is one object however
// often it is converted, as .NET's array is. The box holds the elements, an array of the element type in .NET's order (the last
// index varying fastest), whose descriptor knows the element type, and the lengths:
// - its type's name is the elements' with the rank's commas (System.Int32[,]; RuntimeType.OfObject), which ToString gives;
// - Equals and GetHashCode are its identity's, as there is one box for the elements;
// - a cast to T[,] or T[,,] and a type test of it are the frontend's calls of As2D, AsND and their kin, which give the struct back
//   with the same box, and refuse another object as .NET's cast does; in generic code, the specialization pass's calls of the
//   structs' FromObject and IsObject, which call them (TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters");
// - its IList and ICollection are .NET's Array's of more than one dimension: what needs one dimension throws, as .NET's does, and
//   SyncRoot is the array itself, as is its ICloneable's Clone a new array of its type and lengths (TO-DO "Native C#: Arrays' Last Gaps");
// - System.Array's members held as System.Array take it where .NET takes any array (ArrayMembers, StaticArrayMembers), with .NET's
//   checks and messages in its order: those of one dimension refuse it, and the rest work on its elements (ItemsOf, RankOf).
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections;

    /// <summary>What tells a rectangular array's box its own object (RectangularArray.Boxed).</summary>
    interface IRectangularSelf
    {
        void Know(object self);
    }

    struct RectangularArray : IList, ICloneable, IRectangularSelf
    {
        const string Need1D = "Array was not a one-dimensional array.";
        const string MultiDimensional = "Only single dimension arrays are supported here.";
        const string FixedSize = "Collection was of a fixed size.";
        const string RankMustMatch = "The specified arrays must have the same number of dimensions.";
        const string SingleDimensional = "Only single dimensional arrays are supported for the requested action.";
        const string RankIndex = "Array does not have that many dimensions.";

        /// <summary>The elements, in .NET's order: Array2D's or ArrayND's Items.</summary>
        public Array Items;

        /// <summary>The two lengths of an array of rank 2.</summary>
        public int Length0, Length1;

        /// <summary>The lengths of an array of rank 3 or more, one per dimension, which never change; null for rank 2.</summary>
        public int[]? Lengths;

        /// <summary>
        /// The box this value is in, as an address that does not count it (the box holds it, so a count would never end), which
        /// ICollection.SyncRoot gives back as the object, as .NET's array gives itself (TO-DO "Native C#: Arrays' Last Gaps").
        /// </summary>
        nint _self;

        /// <summary>The box of an array of rank 2 of its elements and lengths, its object.</summary>
        public static object Of(Array items, int length0, int length1)
        {
            var array = new RectangularArray();
            array.Items = items;
            array.Length0 = length0;
            array.Length1 = length1;
            return Boxed(array);
        }

        /// <summary>The box of an array of rank 3 or more of its elements and lengths, its object.</summary>
        public static object Of(Array items, int[] lengths)
        {
            var array = new RectangularArray();
            array.Items = items;
            array.Lengths = lengths;
            return Boxed(array);
        }

        /// <summary>A box of a value, its object, which knows itself (_self): every box of one is made here.</summary>
        static object Boxed(RectangularArray value)
        {
            object box = value;
            ((IRectangularSelf)box).Know(box);
            return box;
        }

        /// <summary>Called on the value in its box, with the box: its address, kept without a count.</summary>
        void IRectangularSelf.Know(object self) => _self = System.Runtime.CompilerServices.Unsafe.As<object, nint>(ref self);

        /// <summary>
        /// A new array of elements of the element type of the arrays' descriptor (Intrinsics.NewArrayOf) and of lengths, which are not
        /// negative: an array of more elements than an array holds fails as .NET's does.
        /// </summary>
        public static unsafe object Made(void* arrays, int[] lengths)
        {
            long count = 1;
            foreach (var length in lengths)
            {
                count *= length;
                if (count > int.MaxValue) throw new OutOfMemoryException("Array dimensions exceeded supported range.");
            }
            var items = (Array)Intrinsics.NewArrayOf(arrays, (int)count);
            if (lengths.Length == 2) return Of(items, lengths[0], lengths[1]);
            var kept = new int[lengths.Length];
            for (int i = 0; i < lengths.Length; i++) kept[i] = lengths[i];
            return Of(items, kept);
        }

        public int Rank => Lengths == null ? 2 : Lengths.Length;

        /// <summary>A dimension's length; IndexOutOfRangeException for a dimension the array does not have, as .NET's GetLength.</summary>
        public int LengthOf(int dimension)
        {
            if ((uint)dimension >= (uint)Rank) throw new IndexOutOfRangeException(RankIndex);
            return Lengths == null ? (dimension == 0 ? Length0 : Length1) : Lengths[dimension];
        }

        /// <summary>Where indices, one per dimension, are in Items, each checked against its dimension's length (IndexOutOfRangeException).</summary>
        public int Flattened(int[] indices)
        {
            int flat = 0;
            for (int i = 0; i < indices.Length; i++) flat = Flattened(flat, indices[i], i);
            return flat;
        }

        /// <summary>After the place the indices of the dimensions before it give (flat), where a dimension's index takes it, checked.</summary>
        public int Flattened(int flat, int index, int dimension)
        {
            int length = Lengths == null ? (dimension == 0 ? Length0 : Length1) : Lengths[dimension];
            if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
            return flat * length + index;
        }

        /// <summary>The array's type's runtime name, its elements' with the rank's commas (System.Int32[,]).</summary>
        public string TypeName()
        {
            var elements = Intrinsics.TypeNameOf(Items);
            return elements.Substring(0, elements.Length - 2) + "[" + new string(',', Rank - 1) + "]";
        }

        /// <summary>A new array of the same type and lengths with the same elements (Array.Clone, a shallow copy), its object.</summary>
        public object Cloned()
        {
            var copy = this;
            copy.Items = (Array)ArrayMembers.Clone(Items);
            return Boxed(copy);
        }

        /// <summary>ICloneable's Clone, as .NET's array's: a new array of the same type and lengths (TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => Cloned();

        public override string ToString() => TypeName();

        public override bool Equals(object? obj) => obj is RectangularArray other && (object)other.Items == (object)Items;

        public override int GetHashCode() => Intrinsics.IdentityHash(Items);

        // .NET's Array's IList and ICollection, for an array of more than one dimension.
        int ICollection.Count => Items.Length;

        bool IList.IsFixedSize => true;

        bool IList.IsReadOnly => false;

        bool ICollection.IsSynchronized => false;

        // Its own object, as .NET's array's SyncRoot is the array: the box's address read back as a reference, which the reader counts.
        object ICollection.SyncRoot
        {
            get
            {
                nint self = _self;
                return System.Runtime.CompilerServices.Unsafe.As<nint, object>(ref self);
            }
        }

        object? IList.this[int index]
        {
            get => throw new ArgumentException(Need1D);
            set => throw new ArgumentException(Need1D);
        }

        int IList.Add(object? value) => throw new NotSupportedException(FixedSize);

        void IList.Clear() => ((IList)Items).Clear();

        bool IList.Contains(object? value) => throw new RankException(MultiDimensional);

        int IList.IndexOf(object? value) => throw new RankException(MultiDimensional);

        void IList.Insert(int index, object? value) => throw new NotSupportedException(FixedSize);

        void IList.Remove(object? value) => throw new NotSupportedException(FixedSize);

        void IList.RemoveAt(int index) => throw new NotSupportedException(FixedSize);

        /// <summary>.NET's Array.CopyTo: a destination of more than one dimension refused, then Array.Copy's refusal of one of another rank.</summary>
        void ICollection.CopyTo(Array array, int index)
        {
            if (array != null && RankOf(array) != 1) throw new ArgumentException(SingleDimensional);
            if (array == null) throw new ArgumentNullException("destinationArray");
            throw new RankException(RankMustMatch);
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)Items).GetEnumerator();

        /// <summary>An array held as System.Array as its elements: a rectangular array's Items, else the array itself.</summary>
        public static Array ItemsOf(Array array) => (object)array is RectangularArray rectangular ? rectangular.Items : array;

        /// <summary>The rank of an array held as System.Array: a rectangular array's, else 1; NullReferenceException for null.</summary>
        public static int RankOf(Array array)
        {
            if ((object)array is RectangularArray rectangular) return rectangular.Rank;
            var length = Intrinsics.LengthOf(array);
            return 1;
        }

        /// <summary>An object's type's runtime name, a rectangular array's its own.</summary>
        static string NameOf(object value) => value is RectangularArray rectangular ? rectangular.TypeName() : Intrinsics.TypeNameOf(value);

        static InvalidCastException CastFailed<T>(object value, int rank) =>
            new InvalidCastException("Unable to cast object of type '" + NameOf(value) + "' to type '" + ((RuntimeType)(object)typeof(T)).RuntimeName + "[" + new string(',', rank - 1) + "]'.");

        // `o is T[,]`, `(T[,])o` and `o as T[,]`, and of T[,,] and more by their rank: whether the object is a rectangular array of the rank
        // whose elements are a T[] (as an array of T is, by C#'s and the platform's conversions of arrays), and the array, the same box.
        public static bool Is2D<T>(object? value) => value is RectangularArray rectangular && rectangular.Lengths == null && rectangular.Items is T[];

        public static Array2D<T> As2D<T>(object? value)
        {
            var array = new Array2D<T>();
            if (value == null) return array;
            if (value is RectangularArray rectangular && rectangular.Lengths == null && rectangular.Items is T[] items)
            {
                array.Items = items;
                array.Length0 = rectangular.Length0;
                array.Length1 = rectangular.Length1;
                array.Self = value;
                return array;
            }
            throw CastFailed<T>(value, 2);
        }

        public static Array2D<T> AsOrDefault2D<T>(object? value) => Is2D<T>(value) ? As2D<T>(value) : new Array2D<T>();

        // Of rank 3 and more, the rank is ArrayND's type's, TRank's.
        public static bool IsND<T, TRank>(object? value) where TRank : struct, IRank =>
            value is RectangularArray rectangular && rectangular.Lengths != null && rectangular.Lengths.Length == default(TRank).Rank && rectangular.Items is T[];

        public static ArrayND<T, TRank> AsND<T, TRank>(object? value) where TRank : struct, IRank
        {
            var array = new ArrayND<T, TRank>();
            if (value == null) return array;
            var rank = default(TRank).Rank;
            if (value is RectangularArray rectangular && rectangular.Lengths != null && rectangular.Lengths.Length == rank && rectangular.Items is T[] items)
            {
                array.Items = items;
                array.Lengths = rectangular.Lengths;
                array.Self = value;
                return array;
            }
            throw CastFailed<T>(value, rank);
        }

        public static ArrayND<T, TRank> AsOrDefaultND<T, TRank>(object? value) where TRank : struct, IRank =>
            IsND<T, TRank>(value) ? AsND<T, TRank>(value) : new ArrayND<T, TRank>();
    }
}
