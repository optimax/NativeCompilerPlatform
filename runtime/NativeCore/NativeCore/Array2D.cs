// C#'s rectangular arrays of rank 2 (TO-DO "M6: Multidimensional Arrays"): the frontend makes a T[,] this struct, its
// elements one array, row by row, with the two lengths. Copies share the elements, as array references do, and the
// lengths never change; a default one is C#'s null array, which fails as one where it is used. As an object, it is Self, the one box
// of its elements and lengths that it makes with them (RectangularArray; TO-DO "Native C#: Rectangular Arrays as Objects").
#nullable enable

namespace NativeCore
{
    using System;
    struct Array2D<T>
    {
        public T[]? Items;
        public int Length0;
        public int Length1;
        public object? Self;

        /// <summary>new T[length0, length1]: zeroed elements; a negative length fails as C#'s does.</summary>
        public static Array2D<T> New(int length0, int length1)
        {
            if (length0 < 0 || length1 < 0) throw new OverflowException();
            var array = new Array2D<T>();
            array.Items = new T[length0 * length1];
            array.Length0 = length0;
            array.Length1 = length1;
            array.Self = RectangularArray.Of(array.Items, length0, length1);
            return array;
        }

        /// <summary>An array of an initializer's rows, its elements given row by row.</summary>
        public static Array2D<T> Of(T[] items, int length0, int length1)
        {
            var array = new Array2D<T>();
            array.Items = items;
            array.Length0 = length0;
            array.Length1 = length1;
            array.Self = RectangularArray.Of(array.Items, length0, length1);
            return array;
        }

        /// <summary>
        /// The array whose object an object is, as a value of a type parameter (`(T)o`; TO-DO "Native C#: Rectangular Arrays as Values of
        /// Type Parameters"): the frontend names it as its struct's object cast; InvalidCastException for another object.
        /// </summary>
        public static Array2D<T> FromObject(object? value) => RectangularArray.As2D<T>(value);

        /// <summary>Whether an object is an array of this type, as a value of a type parameter (`o is T`): its struct's object test.</summary>
        public static bool IsObject(object? value) => RectangularArray.Is2D<T>(value);

        /// <summary>Where [i, j] is in Items, each index checked against its own length (IndexOutOfRangeException).</summary>
        public int IndexOf(int i, int j)
        {
            if (Items == null) throw new NullReferenceException();
            if ((uint)i >= (uint)Length0 || (uint)j >= (uint)Length1) throw new IndexOutOfRangeException();
            return i * Length1 + j;
        }

        public int Length => Items == null ? throw new NullReferenceException() : Items.Length;

        public int Rank => Items == null ? throw new NullReferenceException() : 2;

        public int GetLength(int dimension)
        {
            if (Items == null) throw new NullReferenceException();
            return dimension == 0 ? Length0 : dimension == 1 ? Length1 : throw new IndexOutOfRangeException();
        }

        public int GetLowerBound(int dimension) => GetLength(dimension) * 0;

        public int GetUpperBound(int dimension) => GetLength(dimension) - 1;
    }
}
