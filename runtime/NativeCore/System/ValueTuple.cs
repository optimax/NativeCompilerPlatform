// System.ValueTuple in the native core, under .NET's names, for C#'s tuples (arities 2 to 7; an eighth element
// would need TRest): public fields Item1 to Item7, .NET's ToString, and Equals of another tuple of the same type
// and GetHashCode with .NET's default equality of each element, Equals(object) of a box of the same tuple type, and
// CompareTo of another, item by item by each type's default order.
#nullable enable

namespace NativeCore
{
    /// <summary>Text of a tuple's element as .NET writes it: empty for null.</summary>
    static class TupleText
    {
        public static string Of<T>(T value) => value == null ? "" : value.ToString() ?? "";
    }
}

namespace System
{
    public struct ValueTuple<T1, T2> : System.IComparable<ValueTuple<T1, T2>>
    {
        public T1 Item1;
        public T2 Item2;

        public ValueTuple(T1 item1, T2 item2)
        {
            Item1 = item1;
            Item2 = item2;
        }

        public bool Equals(ValueTuple<T1, T2> other) => NativeCore.Equality.Same(Item1, other.Item1) && NativeCore.Equality.Same(Item2, other.Item2);

        /// <summary>The first items that differ, compared by Comparer&lt;T&gt;.Default, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public int CompareTo(ValueTuple<T1, T2> other)
        {
            int c;
            if ((c = System.Collections.Generic.Comparer<T1>.Default.Compare(Item1, other.Item1)) != 0) return c;
            return System.Collections.Generic.Comparer<T2>.Default.Compare(Item2, other.Item2);
        }

        public override bool Equals(object? obj) => obj is ValueTuple<T1, T2> other && Equals(other);

        public override int GetHashCode()
        {
            int hash = NativeCore.Equality.Hash(Item1);
            hash = hash * 31 + NativeCore.Equality.Hash(Item2);
            return hash;
        }

        public override string ToString() => "(" + NativeCore.TupleText.Of(Item1) + ", " + NativeCore.TupleText.Of(Item2) + ")";
    }

    public struct ValueTuple<T1, T2, T3> : System.IComparable<ValueTuple<T1, T2, T3>>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;

        public ValueTuple(T1 item1, T2 item2, T3 item3)
        {
            Item1 = item1;
            Item2 = item2;
            Item3 = item3;
        }

        public bool Equals(ValueTuple<T1, T2, T3> other) => NativeCore.Equality.Same(Item1, other.Item1) && NativeCore.Equality.Same(Item2, other.Item2) && NativeCore.Equality.Same(Item3, other.Item3);

        /// <summary>The first items that differ, compared by Comparer&lt;T&gt;.Default, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public int CompareTo(ValueTuple<T1, T2, T3> other)
        {
            int c;
            if ((c = System.Collections.Generic.Comparer<T1>.Default.Compare(Item1, other.Item1)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T2>.Default.Compare(Item2, other.Item2)) != 0) return c;
            return System.Collections.Generic.Comparer<T3>.Default.Compare(Item3, other.Item3);
        }

        public override bool Equals(object? obj) => obj is ValueTuple<T1, T2, T3> other && Equals(other);

        public override int GetHashCode()
        {
            int hash = NativeCore.Equality.Hash(Item1);
            hash = hash * 31 + NativeCore.Equality.Hash(Item2);
            hash = hash * 31 + NativeCore.Equality.Hash(Item3);
            return hash;
        }

        public override string ToString() => "(" + NativeCore.TupleText.Of(Item1) + ", " + NativeCore.TupleText.Of(Item2) + ", " + NativeCore.TupleText.Of(Item3) + ")";
    }

    public struct ValueTuple<T1, T2, T3, T4> : System.IComparable<ValueTuple<T1, T2, T3, T4>>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public T4 Item4;

        public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4)
        {
            Item1 = item1;
            Item2 = item2;
            Item3 = item3;
            Item4 = item4;
        }

        public bool Equals(ValueTuple<T1, T2, T3, T4> other) => NativeCore.Equality.Same(Item1, other.Item1) && NativeCore.Equality.Same(Item2, other.Item2) && NativeCore.Equality.Same(Item3, other.Item3) && NativeCore.Equality.Same(Item4, other.Item4);

        /// <summary>The first items that differ, compared by Comparer&lt;T&gt;.Default, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public int CompareTo(ValueTuple<T1, T2, T3, T4> other)
        {
            int c;
            if ((c = System.Collections.Generic.Comparer<T1>.Default.Compare(Item1, other.Item1)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T2>.Default.Compare(Item2, other.Item2)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T3>.Default.Compare(Item3, other.Item3)) != 0) return c;
            return System.Collections.Generic.Comparer<T4>.Default.Compare(Item4, other.Item4);
        }

        public override bool Equals(object? obj) => obj is ValueTuple<T1, T2, T3, T4> other && Equals(other);

        public override int GetHashCode()
        {
            int hash = NativeCore.Equality.Hash(Item1);
            hash = hash * 31 + NativeCore.Equality.Hash(Item2);
            hash = hash * 31 + NativeCore.Equality.Hash(Item3);
            hash = hash * 31 + NativeCore.Equality.Hash(Item4);
            return hash;
        }

        public override string ToString() => "(" + NativeCore.TupleText.Of(Item1) + ", " + NativeCore.TupleText.Of(Item2) + ", " + NativeCore.TupleText.Of(Item3) + ", " + NativeCore.TupleText.Of(Item4) + ")";
    }

    public struct ValueTuple<T1, T2, T3, T4, T5> : System.IComparable<ValueTuple<T1, T2, T3, T4, T5>>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public T4 Item4;
        public T5 Item5;

        public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5)
        {
            Item1 = item1;
            Item2 = item2;
            Item3 = item3;
            Item4 = item4;
            Item5 = item5;
        }

        public bool Equals(ValueTuple<T1, T2, T3, T4, T5> other) => NativeCore.Equality.Same(Item1, other.Item1) && NativeCore.Equality.Same(Item2, other.Item2) && NativeCore.Equality.Same(Item3, other.Item3) && NativeCore.Equality.Same(Item4, other.Item4) && NativeCore.Equality.Same(Item5, other.Item5);

        /// <summary>The first items that differ, compared by Comparer&lt;T&gt;.Default, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public int CompareTo(ValueTuple<T1, T2, T3, T4, T5> other)
        {
            int c;
            if ((c = System.Collections.Generic.Comparer<T1>.Default.Compare(Item1, other.Item1)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T2>.Default.Compare(Item2, other.Item2)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T3>.Default.Compare(Item3, other.Item3)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T4>.Default.Compare(Item4, other.Item4)) != 0) return c;
            return System.Collections.Generic.Comparer<T5>.Default.Compare(Item5, other.Item5);
        }

        public override bool Equals(object? obj) => obj is ValueTuple<T1, T2, T3, T4, T5> other && Equals(other);

        public override int GetHashCode()
        {
            int hash = NativeCore.Equality.Hash(Item1);
            hash = hash * 31 + NativeCore.Equality.Hash(Item2);
            hash = hash * 31 + NativeCore.Equality.Hash(Item3);
            hash = hash * 31 + NativeCore.Equality.Hash(Item4);
            hash = hash * 31 + NativeCore.Equality.Hash(Item5);
            return hash;
        }

        public override string ToString() => "(" + NativeCore.TupleText.Of(Item1) + ", " + NativeCore.TupleText.Of(Item2) + ", " + NativeCore.TupleText.Of(Item3) + ", " + NativeCore.TupleText.Of(Item4) + ", " + NativeCore.TupleText.Of(Item5) + ")";
    }

    public struct ValueTuple<T1, T2, T3, T4, T5, T6> : System.IComparable<ValueTuple<T1, T2, T3, T4, T5, T6>>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public T4 Item4;
        public T5 Item5;
        public T6 Item6;

        public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6)
        {
            Item1 = item1;
            Item2 = item2;
            Item3 = item3;
            Item4 = item4;
            Item5 = item5;
            Item6 = item6;
        }

        public bool Equals(ValueTuple<T1, T2, T3, T4, T5, T6> other) => NativeCore.Equality.Same(Item1, other.Item1) && NativeCore.Equality.Same(Item2, other.Item2) && NativeCore.Equality.Same(Item3, other.Item3) && NativeCore.Equality.Same(Item4, other.Item4) && NativeCore.Equality.Same(Item5, other.Item5) && NativeCore.Equality.Same(Item6, other.Item6);

        /// <summary>The first items that differ, compared by Comparer&lt;T&gt;.Default, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public int CompareTo(ValueTuple<T1, T2, T3, T4, T5, T6> other)
        {
            int c;
            if ((c = System.Collections.Generic.Comparer<T1>.Default.Compare(Item1, other.Item1)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T2>.Default.Compare(Item2, other.Item2)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T3>.Default.Compare(Item3, other.Item3)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T4>.Default.Compare(Item4, other.Item4)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T5>.Default.Compare(Item5, other.Item5)) != 0) return c;
            return System.Collections.Generic.Comparer<T6>.Default.Compare(Item6, other.Item6);
        }

        public override bool Equals(object? obj) => obj is ValueTuple<T1, T2, T3, T4, T5, T6> other && Equals(other);

        public override int GetHashCode()
        {
            int hash = NativeCore.Equality.Hash(Item1);
            hash = hash * 31 + NativeCore.Equality.Hash(Item2);
            hash = hash * 31 + NativeCore.Equality.Hash(Item3);
            hash = hash * 31 + NativeCore.Equality.Hash(Item4);
            hash = hash * 31 + NativeCore.Equality.Hash(Item5);
            hash = hash * 31 + NativeCore.Equality.Hash(Item6);
            return hash;
        }

        public override string ToString() => "(" + NativeCore.TupleText.Of(Item1) + ", " + NativeCore.TupleText.Of(Item2) + ", " + NativeCore.TupleText.Of(Item3) + ", " + NativeCore.TupleText.Of(Item4) + ", " + NativeCore.TupleText.Of(Item5) + ", " + NativeCore.TupleText.Of(Item6) + ")";
    }

    public struct ValueTuple<T1, T2, T3, T4, T5, T6, T7> : System.IComparable<ValueTuple<T1, T2, T3, T4, T5, T6, T7>>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public T4 Item4;
        public T5 Item5;
        public T6 Item6;
        public T7 Item7;

        public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6, T7 item7)
        {
            Item1 = item1;
            Item2 = item2;
            Item3 = item3;
            Item4 = item4;
            Item5 = item5;
            Item6 = item6;
            Item7 = item7;
        }

        public bool Equals(ValueTuple<T1, T2, T3, T4, T5, T6, T7> other) => NativeCore.Equality.Same(Item1, other.Item1) && NativeCore.Equality.Same(Item2, other.Item2) && NativeCore.Equality.Same(Item3, other.Item3) && NativeCore.Equality.Same(Item4, other.Item4) && NativeCore.Equality.Same(Item5, other.Item5) && NativeCore.Equality.Same(Item6, other.Item6) && NativeCore.Equality.Same(Item7, other.Item7);

        /// <summary>The first items that differ, compared by Comparer&lt;T&gt;.Default, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public int CompareTo(ValueTuple<T1, T2, T3, T4, T5, T6, T7> other)
        {
            int c;
            if ((c = System.Collections.Generic.Comparer<T1>.Default.Compare(Item1, other.Item1)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T2>.Default.Compare(Item2, other.Item2)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T3>.Default.Compare(Item3, other.Item3)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T4>.Default.Compare(Item4, other.Item4)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T5>.Default.Compare(Item5, other.Item5)) != 0) return c;
            if ((c = System.Collections.Generic.Comparer<T6>.Default.Compare(Item6, other.Item6)) != 0) return c;
            return System.Collections.Generic.Comparer<T7>.Default.Compare(Item7, other.Item7);
        }

        public override bool Equals(object? obj) => obj is ValueTuple<T1, T2, T3, T4, T5, T6, T7> other && Equals(other);

        public override int GetHashCode()
        {
            int hash = NativeCore.Equality.Hash(Item1);
            hash = hash * 31 + NativeCore.Equality.Hash(Item2);
            hash = hash * 31 + NativeCore.Equality.Hash(Item3);
            hash = hash * 31 + NativeCore.Equality.Hash(Item4);
            hash = hash * 31 + NativeCore.Equality.Hash(Item5);
            hash = hash * 31 + NativeCore.Equality.Hash(Item6);
            hash = hash * 31 + NativeCore.Equality.Hash(Item7);
            return hash;
        }

        public override string ToString() => "(" + NativeCore.TupleText.Of(Item1) + ", " + NativeCore.TupleText.Of(Item2) + ", " + NativeCore.TupleText.Of(Item3) + ", " + NativeCore.TupleText.Of(Item4) + ", " + NativeCore.TupleText.Of(Item5) + ", " + NativeCore.TupleText.Of(Item6) + ", " + NativeCore.TupleText.Of(Item7) + ")";
    }
}
