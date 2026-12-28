// System.Linq.ImmutableArrayExtensions in the native core (TO-DO "M6: Binder: Spans"): .NET's LINQ over an
// ImmutableArray<T> without an enumerator, for the core's ImmutableArray<T>, which .NET's do not take. C# binds a
// program's calls of them where `using System.Linq` or `using static System.Linq.ImmutableArrayExtensions` brings them
// in, before Enumerable's, as it binds .NET's. They do what .NET's do, its exceptions included: a default array throws
// NullReferenceException, and First, Last and Single of a predicate that matches nothing say there are no elements.
#nullable enable

namespace System.Linq
{
    using System.Collections.Generic;
    using System.Collections.Immutable;
    public static class ImmutableArrayExtensions
    {
        static Exception NoElements() => new InvalidOperationException("Sequence contains no elements");
        static Exception MoreThanOne() => new InvalidOperationException("Sequence contains more than one element");

        public static IEnumerable<TResult> Select<T, TResult>(this ImmutableArray<T> immutableArray, Func<T, TResult> selector) =>
            Enumerable.Select(immutableArray.array!, selector);

        public static IEnumerable<T> Where<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate) =>
            Enumerable.Where(immutableArray.array!, predicate);

        public static bool Any<T>(this ImmutableArray<T> immutableArray) => immutableArray.Length > 0;

        public static bool Any<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate)
        {
            var array = immutableArray.array!;
            _ = array.Length;
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            for (int i = 0; i < array.Length; i++)
                if (predicate(array[i])) return true;
            return false;
        }

        public static bool All<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate)
        {
            var array = immutableArray.array!;
            _ = array.Length;
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            for (int i = 0; i < array.Length; i++)
                if (!predicate(array[i])) return false;
            return true;
        }

        /// <summary>Whether both have equal items in order, by the comparer or by .NET's default equality.</summary>
        public static bool SequenceEqual<TDerived, TBase>(this ImmutableArray<TBase> immutableArray, ImmutableArray<TDerived> items, IEqualityComparer<TBase>? comparer = null)
            where TDerived : TBase
        {
            if ((object?)immutableArray.array == (object?)items.array) return true;
            if (immutableArray.Length != items.Length) return false;
            comparer ??= EqualityComparer<TBase>.Default;
            for (int i = 0; i < immutableArray.Length; i++)
                if (!comparer.Equals(immutableArray.array![i], items.array![i])) return false;
            return true;
        }

        public static bool SequenceEqual<TDerived, TBase>(this ImmutableArray<TBase> immutableArray, IEnumerable<TDerived> items, IEqualityComparer<TBase>? comparer = null)
            where TDerived : TBase
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            comparer ??= EqualityComparer<TBase>.Default;
            int i = 0;
            int n = immutableArray.Length;
            foreach (var item in items)
            {
                if (i == n || !comparer.Equals(immutableArray.array![i], item)) return false;
                i++;
            }
            return i == n;
        }

        public static bool SequenceEqual<TDerived, TBase>(this ImmutableArray<TBase> immutableArray, ImmutableArray<TDerived> items, Func<TBase, TBase, bool> predicate)
            where TDerived : TBase
        {
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            if ((object?)immutableArray.array == (object?)items.array) return true;
            if (immutableArray.Length != items.Length) return false;
            for (int i = 0; i < immutableArray.Length; i++)
                if (!predicate(immutableArray.array![i], items.array![i])) return false;
            return true;
        }

        /// <summary>The items folded from the first; an empty array's default, as .NET's gives it.</summary>
        public static T? Aggregate<T>(this ImmutableArray<T> immutableArray, Func<T, T, T> func)
        {
            if (func == null) throw new ArgumentNullException(nameof(func));
            if (immutableArray.Length == 0) return default;
            var result = immutableArray.array![0];
            for (int i = 1; i < immutableArray.array.Length; i++) result = func(result, immutableArray.array[i]);
            return result;
        }

        public static TAccumulate Aggregate<TAccumulate, T>(this ImmutableArray<T> immutableArray, TAccumulate seed, Func<TAccumulate, T, TAccumulate> func)
        {
            if (func == null) throw new ArgumentNullException(nameof(func));
            var result = seed;
            var array = immutableArray.array!;
            for (int i = 0; i < array.Length; i++) result = func(result, array[i]);
            return result;
        }

        public static TResult Aggregate<TAccumulate, TResult, T>(this ImmutableArray<T> immutableArray, TAccumulate seed, Func<TAccumulate, T, TAccumulate> func,
            Func<TAccumulate, TResult> resultSelector)
        {
            if (resultSelector == null) throw new ArgumentNullException(nameof(resultSelector));
            return resultSelector(Aggregate(immutableArray, seed, func));
        }

        public static T ElementAt<T>(this ImmutableArray<T> immutableArray, int index) => immutableArray[index];

        public static T? ElementAtOrDefault<T>(this ImmutableArray<T> immutableArray, int index) =>
            index < 0 || index >= immutableArray.Length ? default : immutableArray[index];

        public static T First<T>(this ImmutableArray<T> immutableArray) => immutableArray.Length > 0 ? immutableArray[0] : throw NoElements();

        public static T First<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate)
        {
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            var array = immutableArray.array!;
            for (int i = 0; i < array.Length; i++)
                if (predicate(array[i])) return array[i];
            throw NoElements();
        }

        public static T? FirstOrDefault<T>(this ImmutableArray<T> immutableArray) => immutableArray.Length > 0 ? immutableArray[0] : default;

        public static T? FirstOrDefault<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate)
        {
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            var array = immutableArray.array!;
            for (int i = 0; i < array.Length; i++)
                if (predicate(array[i])) return array[i];
            return default;
        }

        public static T Last<T>(this ImmutableArray<T> immutableArray) =>
            immutableArray.Length > 0 ? immutableArray[immutableArray.Length - 1] : throw NoElements();

        public static T Last<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate)
        {
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            var array = immutableArray.array!;
            for (int i = array.Length - 1; i >= 0; i--)
                if (predicate(array[i])) return array[i];
            throw NoElements();
        }

        public static T? LastOrDefault<T>(this ImmutableArray<T> immutableArray) =>
            immutableArray.Length > 0 ? immutableArray[immutableArray.Length - 1] : default;

        public static T? LastOrDefault<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate)
        {
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            var array = immutableArray.array!;
            for (int i = array.Length - 1; i >= 0; i--)
                if (predicate(array[i])) return array[i];
            return default;
        }

        public static T Single<T>(this ImmutableArray<T> immutableArray) => immutableArray.Length switch
        {
            0 => throw NoElements(),
            1 => immutableArray[0],
            _ => throw MoreThanOne(),
        };

        public static T Single<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate)
        {
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            var array = immutableArray.array!;
            bool found = false;
            T result = default!;
            for (int i = 0; i < array.Length; i++)
            {
                if (!predicate(array[i])) continue;
                if (found) throw MoreThanOne();
                found = true;
                result = array[i];
            }
            return found ? result : throw NoElements();
        }

        public static T? SingleOrDefault<T>(this ImmutableArray<T> immutableArray) => immutableArray.Length switch
        {
            0 => default,
            1 => immutableArray[0],
            _ => throw MoreThanOne(),
        };

        public static T? SingleOrDefault<T>(this ImmutableArray<T> immutableArray, Func<T, bool> predicate)
        {
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            var array = immutableArray.array!;
            bool found = false;
            T? result = default;
            for (int i = 0; i < array.Length; i++)
            {
                if (!predicate(array[i])) continue;
                if (found) throw MoreThanOne();
                found = true;
                result = array[i];
            }
            return result;
        }

        /// <summary>A copy of the items, which the caller owns.</summary>
        public static T[] ToArray<T>(this ImmutableArray<T> immutableArray)
        {
            var array = immutableArray.array!;
            var copy = new T[array.Length];
            for (int i = 0; i < array.Length; i++) copy[i] = array[i];
            return copy;
        }
    }
}
