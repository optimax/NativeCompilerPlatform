// .NET's Tuple classes in the native core (TO-DO "M6: Binder: .NET Types the Binder Uses"): one to seven items,
// read-only, equal when their items are as object.Equals compares them, hashed and written as .NET's ("(1, a)", a
// null as nothing); Tuple.Create makes them. The structural interfaces and the eighth, rest, item are not here.
#nullable enable
namespace System
{
    public static class Tuple
    {
        public static Tuple<T1> Create<T1>(T1 item1) =>
            new Tuple<T1>(item1);

        public static Tuple<T1, T2> Create<T1, T2>(T1 item1, T2 item2) =>
            new Tuple<T1, T2>(item1, item2);

        public static Tuple<T1, T2, T3> Create<T1, T2, T3>(T1 item1, T2 item2, T3 item3) =>
            new Tuple<T1, T2, T3>(item1, item2, item3);

        public static Tuple<T1, T2, T3, T4> Create<T1, T2, T3, T4>(T1 item1, T2 item2, T3 item3, T4 item4) =>
            new Tuple<T1, T2, T3, T4>(item1, item2, item3, item4);

        public static Tuple<T1, T2, T3, T4, T5> Create<T1, T2, T3, T4, T5>(
            T1 item1, T2 item2, T3 item3, T4 item4, T5 item5) =>
            new Tuple<T1, T2, T3, T4, T5>(item1, item2, item3, item4, item5);

        public static Tuple<T1, T2, T3, T4, T5, T6> Create<T1, T2, T3, T4, T5, T6>(
            T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6) =>
            new Tuple<T1, T2, T3, T4, T5, T6>(item1, item2, item3, item4, item5, item6);

        public static Tuple<T1, T2, T3, T4, T5, T6, T7> Create<T1, T2, T3, T4, T5, T6, T7>(
            T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6, T7 item7) =>
            new Tuple<T1, T2, T3, T4, T5, T6, T7>(item1, item2, item3, item4, item5, item6, item7);

        /// <summary>.NET's combination of two items' hashes.</summary>
        internal static int CombineHashCodes(int h1, int h2) => ((h1 << 5) + h1) ^ h2;

        internal static int CombineHashCodes(int h1, int h2, int h3) => CombineHashCodes(CombineHashCodes(h1, h2), h3);

        internal static int CombineHashCodes(int h1, int h2, int h3, int h4) =>
            CombineHashCodes(CombineHashCodes(h1, h2), CombineHashCodes(h3, h4));

        internal static int CombineHashCodes(int h1, int h2, int h3, int h4, int h5) =>
            CombineHashCodes(CombineHashCodes(h1, h2, h3, h4), h5);

        internal static int CombineHashCodes(int h1, int h2, int h3, int h4, int h5, int h6) =>
            CombineHashCodes(CombineHashCodes(h1, h2, h3, h4), CombineHashCodes(h5, h6));

        internal static int CombineHashCodes(int h1, int h2, int h3, int h4, int h5, int h6, int h7) =>
            CombineHashCodes(CombineHashCodes(h1, h2, h3, h4), CombineHashCodes(h5, h6, h7));

        /// <summary>An item's hash as EqualityComparer&lt;object&gt;.Default gives it: 0 for null.</summary>
        internal static int HashOf<T>(T item) => item == null ? 0 : item.GetHashCode();
    }

    public class Tuple<T1>
    {
        readonly T1 m_Item1;

        public Tuple(T1 item1)
        {
            m_Item1 = item1;
        }

        public T1 Item1 => m_Item1;

        public override bool Equals(object? obj) =>
            obj is Tuple<T1> other
            && NativeCore.Equality.Same(m_Item1, other.m_Item1);

        public override int GetHashCode() => Tuple.HashOf(m_Item1);

        public override string ToString() =>
            "(" + NativeCore.TupleText.Of(m_Item1)
            + ")";
    }

    public class Tuple<T1, T2>
    {
        readonly T1 m_Item1;
        readonly T2 m_Item2;

        public Tuple(T1 item1, T2 item2)
        {
            m_Item1 = item1;
            m_Item2 = item2;
        }

        public T1 Item1 => m_Item1;

        public T2 Item2 => m_Item2;

        public override bool Equals(object? obj) =>
            obj is Tuple<T1, T2> other
            && NativeCore.Equality.Same(m_Item1, other.m_Item1)
            && NativeCore.Equality.Same(m_Item2, other.m_Item2);

        public override int GetHashCode() =>
            Tuple.CombineHashCodes(Tuple.HashOf(m_Item1), Tuple.HashOf(m_Item2));

        public override string ToString() =>
            "(" + NativeCore.TupleText.Of(m_Item1)
            + ", " + NativeCore.TupleText.Of(m_Item2)
            + ")";
    }

    public class Tuple<T1, T2, T3>
    {
        readonly T1 m_Item1;
        readonly T2 m_Item2;
        readonly T3 m_Item3;

        public Tuple(T1 item1, T2 item2, T3 item3)
        {
            m_Item1 = item1;
            m_Item2 = item2;
            m_Item3 = item3;
        }

        public T1 Item1 => m_Item1;

        public T2 Item2 => m_Item2;

        public T3 Item3 => m_Item3;

        public override bool Equals(object? obj) =>
            obj is Tuple<T1, T2, T3> other
            && NativeCore.Equality.Same(m_Item1, other.m_Item1)
            && NativeCore.Equality.Same(m_Item2, other.m_Item2)
            && NativeCore.Equality.Same(m_Item3, other.m_Item3);

        public override int GetHashCode() =>
            Tuple.CombineHashCodes(Tuple.HashOf(m_Item1), Tuple.HashOf(m_Item2), Tuple.HashOf(m_Item3));

        public override string ToString() =>
            "(" + NativeCore.TupleText.Of(m_Item1)
            + ", " + NativeCore.TupleText.Of(m_Item2)
            + ", " + NativeCore.TupleText.Of(m_Item3)
            + ")";
    }

    public class Tuple<T1, T2, T3, T4>
    {
        readonly T1 m_Item1;
        readonly T2 m_Item2;
        readonly T3 m_Item3;
        readonly T4 m_Item4;

        public Tuple(T1 item1, T2 item2, T3 item3, T4 item4)
        {
            m_Item1 = item1;
            m_Item2 = item2;
            m_Item3 = item3;
            m_Item4 = item4;
        }

        public T1 Item1 => m_Item1;

        public T2 Item2 => m_Item2;

        public T3 Item3 => m_Item3;

        public T4 Item4 => m_Item4;

        public override bool Equals(object? obj) =>
            obj is Tuple<T1, T2, T3, T4> other
            && NativeCore.Equality.Same(m_Item1, other.m_Item1)
            && NativeCore.Equality.Same(m_Item2, other.m_Item2)
            && NativeCore.Equality.Same(m_Item3, other.m_Item3)
            && NativeCore.Equality.Same(m_Item4, other.m_Item4);

        public override int GetHashCode() =>
            Tuple.CombineHashCodes(
                Tuple.HashOf(m_Item1),
                Tuple.HashOf(m_Item2),
                Tuple.HashOf(m_Item3),
                Tuple.HashOf(m_Item4));

        public override string ToString() =>
            "(" + NativeCore.TupleText.Of(m_Item1)
            + ", " + NativeCore.TupleText.Of(m_Item2)
            + ", " + NativeCore.TupleText.Of(m_Item3)
            + ", " + NativeCore.TupleText.Of(m_Item4)
            + ")";
    }

    public class Tuple<T1, T2, T3, T4, T5>
    {
        readonly T1 m_Item1;
        readonly T2 m_Item2;
        readonly T3 m_Item3;
        readonly T4 m_Item4;
        readonly T5 m_Item5;

        public Tuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5)
        {
            m_Item1 = item1;
            m_Item2 = item2;
            m_Item3 = item3;
            m_Item4 = item4;
            m_Item5 = item5;
        }

        public T1 Item1 => m_Item1;

        public T2 Item2 => m_Item2;

        public T3 Item3 => m_Item3;

        public T4 Item4 => m_Item4;

        public T5 Item5 => m_Item5;

        public override bool Equals(object? obj) =>
            obj is Tuple<T1, T2, T3, T4, T5> other
            && NativeCore.Equality.Same(m_Item1, other.m_Item1)
            && NativeCore.Equality.Same(m_Item2, other.m_Item2)
            && NativeCore.Equality.Same(m_Item3, other.m_Item3)
            && NativeCore.Equality.Same(m_Item4, other.m_Item4)
            && NativeCore.Equality.Same(m_Item5, other.m_Item5);

        public override int GetHashCode() =>
            Tuple.CombineHashCodes(
                Tuple.HashOf(m_Item1),
                Tuple.HashOf(m_Item2),
                Tuple.HashOf(m_Item3),
                Tuple.HashOf(m_Item4),
                Tuple.HashOf(m_Item5));

        public override string ToString() =>
            "(" + NativeCore.TupleText.Of(m_Item1)
            + ", " + NativeCore.TupleText.Of(m_Item2)
            + ", " + NativeCore.TupleText.Of(m_Item3)
            + ", " + NativeCore.TupleText.Of(m_Item4)
            + ", " + NativeCore.TupleText.Of(m_Item5)
            + ")";
    }

    public class Tuple<T1, T2, T3, T4, T5, T6>
    {
        readonly T1 m_Item1;
        readonly T2 m_Item2;
        readonly T3 m_Item3;
        readonly T4 m_Item4;
        readonly T5 m_Item5;
        readonly T6 m_Item6;

        public Tuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6)
        {
            m_Item1 = item1;
            m_Item2 = item2;
            m_Item3 = item3;
            m_Item4 = item4;
            m_Item5 = item5;
            m_Item6 = item6;
        }

        public T1 Item1 => m_Item1;

        public T2 Item2 => m_Item2;

        public T3 Item3 => m_Item3;

        public T4 Item4 => m_Item4;

        public T5 Item5 => m_Item5;

        public T6 Item6 => m_Item6;

        public override bool Equals(object? obj) =>
            obj is Tuple<T1, T2, T3, T4, T5, T6> other
            && NativeCore.Equality.Same(m_Item1, other.m_Item1)
            && NativeCore.Equality.Same(m_Item2, other.m_Item2)
            && NativeCore.Equality.Same(m_Item3, other.m_Item3)
            && NativeCore.Equality.Same(m_Item4, other.m_Item4)
            && NativeCore.Equality.Same(m_Item5, other.m_Item5)
            && NativeCore.Equality.Same(m_Item6, other.m_Item6);

        public override int GetHashCode() =>
            Tuple.CombineHashCodes(
                Tuple.HashOf(m_Item1),
                Tuple.HashOf(m_Item2),
                Tuple.HashOf(m_Item3),
                Tuple.HashOf(m_Item4),
                Tuple.HashOf(m_Item5),
                Tuple.HashOf(m_Item6));

        public override string ToString() =>
            "(" + NativeCore.TupleText.Of(m_Item1)
            + ", " + NativeCore.TupleText.Of(m_Item2)
            + ", " + NativeCore.TupleText.Of(m_Item3)
            + ", " + NativeCore.TupleText.Of(m_Item4)
            + ", " + NativeCore.TupleText.Of(m_Item5)
            + ", " + NativeCore.TupleText.Of(m_Item6)
            + ")";
    }

    public class Tuple<T1, T2, T3, T4, T5, T6, T7>
    {
        readonly T1 m_Item1;
        readonly T2 m_Item2;
        readonly T3 m_Item3;
        readonly T4 m_Item4;
        readonly T5 m_Item5;
        readonly T6 m_Item6;
        readonly T7 m_Item7;

        public Tuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6, T7 item7)
        {
            m_Item1 = item1;
            m_Item2 = item2;
            m_Item3 = item3;
            m_Item4 = item4;
            m_Item5 = item5;
            m_Item6 = item6;
            m_Item7 = item7;
        }

        public T1 Item1 => m_Item1;

        public T2 Item2 => m_Item2;

        public T3 Item3 => m_Item3;

        public T4 Item4 => m_Item4;

        public T5 Item5 => m_Item5;

        public T6 Item6 => m_Item6;

        public T7 Item7 => m_Item7;

        public override bool Equals(object? obj) =>
            obj is Tuple<T1, T2, T3, T4, T5, T6, T7> other
            && NativeCore.Equality.Same(m_Item1, other.m_Item1)
            && NativeCore.Equality.Same(m_Item2, other.m_Item2)
            && NativeCore.Equality.Same(m_Item3, other.m_Item3)
            && NativeCore.Equality.Same(m_Item4, other.m_Item4)
            && NativeCore.Equality.Same(m_Item5, other.m_Item5)
            && NativeCore.Equality.Same(m_Item6, other.m_Item6)
            && NativeCore.Equality.Same(m_Item7, other.m_Item7);

        public override int GetHashCode() =>
            Tuple.CombineHashCodes(
                Tuple.HashOf(m_Item1),
                Tuple.HashOf(m_Item2),
                Tuple.HashOf(m_Item3),
                Tuple.HashOf(m_Item4),
                Tuple.HashOf(m_Item5),
                Tuple.HashOf(m_Item6),
                Tuple.HashOf(m_Item7));

        public override string ToString() =>
            "(" + NativeCore.TupleText.Of(m_Item1)
            + ", " + NativeCore.TupleText.Of(m_Item2)
            + ", " + NativeCore.TupleText.Of(m_Item3)
            + ", " + NativeCore.TupleText.Of(m_Item4)
            + ", " + NativeCore.TupleText.Of(m_Item5)
            + ", " + NativeCore.TupleText.Of(m_Item6)
            + ", " + NativeCore.TupleText.Of(m_Item7)
            + ")";
    }
}
