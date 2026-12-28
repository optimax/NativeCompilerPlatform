// Conversions by variance whose type arguments are represented differently natively (TO-DO "M6: Variance Across
// Representations"): a class's reference is the object, an interface's the object and its table, so List<Cat> as
// IEnumerable<IAnimal>, or IEqualityComparer<object> as IEqualityComparer<IShape>, cannot keep the source's table as
// the other conversions by variance do (TO-DO "M6: Interface Variance"). Where such a conversion is, the frontend calls
// one of these, which converts each element as it passes, as C# converts it: a sequence, a read-only list or
// collection that gives each element as the target's type, a comparer that takes its arguments so. A null source
// converts to null. As LINQ's lazy results, what they make is a class object the program frees; the converted reference
// is not the source, so ReferenceEquals tells them apart and a cast back to the source's type fails.
#nullable enable

namespace NativeCore
{
    using System.Collections;
    using System.Collections.Generic;
    static class Variance
    {
        public static IEnumerable<TTo>? Enumerable<TFrom, TTo>(IEnumerable<TFrom>? source) => source == null ? null : Elements<TFrom, TTo>(source);

        public static IReadOnlyCollection<TTo>? ReadOnlyCollection<TFrom, TTo>(IReadOnlyCollection<TFrom>? source) =>
            source == null ? null : new VariantReadOnlyCollection<TFrom, TTo>(source);

        public static IReadOnlyList<TTo>? ReadOnlyList<TFrom, TTo>(IReadOnlyList<TFrom>? source) =>
            source == null ? null : new VariantReadOnlyList<TFrom, TTo>(source);

        public static IEqualityComparer<TTo>? EqualityComparer<TFrom, TTo>(IEqualityComparer<TFrom>? source) =>
            source == null ? null : new VariantEqualityComparer<TFrom, TTo>(source);

        public static IComparer<TTo>? Comparer<TFrom, TTo>(IComparer<TFrom>? source) =>
            source == null ? null : new VariantComparer<TFrom, TTo>(source);

        /// <summary>A value as the other type: a class's reference as an interface's, or the reverse, as C# converts it.</summary>
        internal static TTo As<TFrom, TTo>(TFrom value) => (TTo)(object?)value!;

        internal static IEnumerable<TTo> Elements<TFrom, TTo>(IEnumerable<TFrom> source)
        {
            foreach (var item in source) yield return As<TFrom, TTo>(item);
        }
    }

    /// <summary>A read-only collection whose elements are given as another type.</summary>
    class VariantReadOnlyCollection<TFrom, TTo> : IReadOnlyCollection<TTo>
    {
        readonly IReadOnlyCollection<TFrom> _source;

        public VariantReadOnlyCollection(IReadOnlyCollection<TFrom> source) { _source = source; }

        public int Count => _source.Count;

        public IEnumerator<TTo> GetEnumerator()
        {
            foreach (var item in _source) yield return Variance.As<TFrom, TTo>(item);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>A read-only list whose elements are given as another type.</summary>
    sealed class VariantReadOnlyList<TFrom, TTo> : IReadOnlyList<TTo>
    {
        readonly IReadOnlyList<TFrom> _source;

        public VariantReadOnlyList(IReadOnlyList<TFrom> source) { _source = source; }

        public int Count => _source.Count;

        public TTo this[int index] => Variance.As<TFrom, TTo>(_source[index]);

        public IEnumerator<TTo> GetEnumerator()
        {
            foreach (var item in _source) yield return Variance.As<TFrom, TTo>(item);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>A comparer of equality that takes its arguments as another type.</summary>
    sealed class VariantEqualityComparer<TFrom, TTo> : IEqualityComparer<TTo>
    {
        readonly IEqualityComparer<TFrom> _source;

        public VariantEqualityComparer(IEqualityComparer<TFrom> source) { _source = source; }

        public bool Equals(TTo? x, TTo? y) => _source.Equals(Variance.As<TTo?, TFrom>(x), Variance.As<TTo?, TFrom>(y));

        public int GetHashCode(TTo value) => _source.GetHashCode(Variance.As<TTo, TFrom>(value)!);
    }

    /// <summary>A comparer that takes its arguments as another type.</summary>
    sealed class VariantComparer<TFrom, TTo> : IComparer<TTo>
    {
        readonly IComparer<TFrom> _source;

        public VariantComparer(IComparer<TFrom> source) { _source = source; }

        public int Compare(TTo? x, TTo? y) => _source.Compare(Variance.As<TTo?, TFrom>(x), Variance.As<TTo?, TFrom>(y));
    }
}
