// C#'s rectangular arrays of rank 3 and more (TO-DO "Native C#: Arrays of Rank 3 and More"): the frontend makes a T[,,] this
// struct, its elements one array in .NET's order (the last index varying fastest), with its lengths, one per dimension. As
// Array2D's, copies share the elements, as array references do, and the lengths never change; a default one is C#'s null
// array, which fails as one where it is used. As an object, it is Self, the one box of its elements and lengths that it makes with
// them (RectangularArray; TO-DO "Native C#: Rectangular Arrays as Objects"). Its rank is its type's, TRank (Rank3 for a T[,,]), so that
// a value of a type parameter that is an X[,,] knows it (TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters"): its
// FromObject and IsObject, which the frontend names as its struct's object cast and test, refuse an array of another rank.
#nullable enable

namespace NativeCore
{
    using System;
    struct ArrayND<T, TRank> where TRank : struct, IRank
    {
        public T[]? Items;
        public int[]? Lengths;
        public object? Self;

        /// <summary>
        /// new T[l0, l1, ...]: zeroed elements; a negative length fails as C#'s does (OverflowException), and more elements than
        /// an array holds as .NET's (OutOfMemoryException), unless a length is 0.
        /// </summary>
        public static ArrayND<T, TRank> New(int[] lengths)
        {
            long count = 1;
            foreach (var length in lengths)
                if (length < 0) throw new OverflowException();
            foreach (var length in lengths)
            {
                count *= length;
                if (count > int.MaxValue) throw new OutOfMemoryException();
            }
            var array = new ArrayND<T, TRank>();
            array.Items = new T[(int)count];
            array.Lengths = lengths;
            array.Self = RectangularArray.Of(array.Items, lengths);
            return array;
        }

        /// <summary>An array of an initializer's elements, given in .NET's order, with its lengths.</summary>
        public static ArrayND<T, TRank> Of(T[] items, int[] lengths)
        {
            var array = new ArrayND<T, TRank>();
            array.Items = items;
            array.Lengths = lengths;
            array.Self = RectangularArray.Of(items, lengths);
            return array;
        }

        /// <summary>The array whose object an object is, as a value of a type parameter (`(T)o`); InvalidCastException for another object.</summary>
        public static ArrayND<T, TRank> FromObject(object? value) => RectangularArray.AsND<T, TRank>(value);

        /// <summary>Whether an object is an array of this type, as a value of a type parameter (`o is T`).</summary>
        public static bool IsObject(object? value) => RectangularArray.IsND<T, TRank>(value);

        /// <summary>
        /// Where an index of a dimension takes [..., index, ...] in Items, after the place the indices of the dimensions before it
        /// give (flat): the index checked against its own dimension's length (IndexOutOfRangeException).
        /// </summary>
        public int IndexOf(int flat, int index, int dimension)
        {
            if (Items == null) throw new NullReferenceException();
            var length = Lengths![dimension];
            if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
            return flat * length + index;
        }

        public int Length => Items == null ? throw new NullReferenceException() : Items.Length;

        public int Rank => Items == null ? throw new NullReferenceException() : Lengths!.Length;

        public int GetLength(int dimension)
        {
            if (Items == null) throw new NullReferenceException();
            if ((uint)dimension >= (uint)Lengths!.Length) throw new IndexOutOfRangeException();
            return Lengths[dimension];
        }

        public int GetLowerBound(int dimension) => GetLength(dimension) * 0;

        public int GetUpperBound(int dimension) => GetLength(dimension) - 1;
    }

    /// <summary>
    /// A rectangular array's rank as a type, ArrayND's TRank (TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters"): one
    /// struct for each rank from 3 to C#'s 32, whose runtime name is its rank's commas, so that ArrayND's names an X[,,] `X[,,]`.
    /// </summary>
    interface IRank
    {
        int Rank { get; }
    }

    struct Rank3 : IRank { public int Rank => 3; }
    struct Rank4 : IRank { public int Rank => 4; }
    struct Rank5 : IRank { public int Rank => 5; }
    struct Rank6 : IRank { public int Rank => 6; }
    struct Rank7 : IRank { public int Rank => 7; }
    struct Rank8 : IRank { public int Rank => 8; }
    struct Rank9 : IRank { public int Rank => 9; }
    struct Rank10 : IRank { public int Rank => 10; }
    struct Rank11 : IRank { public int Rank => 11; }
    struct Rank12 : IRank { public int Rank => 12; }
    struct Rank13 : IRank { public int Rank => 13; }
    struct Rank14 : IRank { public int Rank => 14; }
    struct Rank15 : IRank { public int Rank => 15; }
    struct Rank16 : IRank { public int Rank => 16; }
    struct Rank17 : IRank { public int Rank => 17; }
    struct Rank18 : IRank { public int Rank => 18; }
    struct Rank19 : IRank { public int Rank => 19; }
    struct Rank20 : IRank { public int Rank => 20; }
    struct Rank21 : IRank { public int Rank => 21; }
    struct Rank22 : IRank { public int Rank => 22; }
    struct Rank23 : IRank { public int Rank => 23; }
    struct Rank24 : IRank { public int Rank => 24; }
    struct Rank25 : IRank { public int Rank => 25; }
    struct Rank26 : IRank { public int Rank => 26; }
    struct Rank27 : IRank { public int Rank => 27; }
    struct Rank28 : IRank { public int Rank => 28; }
    struct Rank29 : IRank { public int Rank => 29; }
    struct Rank30 : IRank { public int Rank => 30; }
    struct Rank31 : IRank { public int Rank => 31; }
    struct Rank32 : IRank { public int Rank => 32; }
}
