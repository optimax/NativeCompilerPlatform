// What the frontend lowers a collection expression with spreads to (TO-DO "M6: Binder: ImmutableArray"): its items
// gathered in a list, in order, then made the target, an array, a span or a builder method's argument. A spread of an
// array, an ImmutableArray<T> or a span (TO-DO "M6: Binder: Spans") is added here item by item; one of another
// collection through List's AddRange.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Immutable;
    static class CollectionExpressions
    {
        public static void AddArray<T>(List<T> list, T[] items)
        {
            for (int i = 0; i < items.Length; i++) list.Add(items[i]);
        }

        public static void AddImmutableArray<T>(List<T> list, ImmutableArray<T> items)
        {
            var array = items.array!;
            for (int i = 0; i < array.Length; i++) list.Add(array[i]);
        }

        public static void AddReadOnlySpan<T>(List<T> list, ReadOnlySpan<T> items)
        {
            for (int i = 0; i < items.Length; i++) list.Add(items[i]);
        }

        public static void AddSpan<T>(List<T> list, Span<T> items)
        {
            for (int i = 0; i < items.Length; i++) list.Add(items[i]);
        }

        /// <summary>
        /// The items gathered, added in order to the collection a collection expression makes (a List&lt;T&gt;, a HashSet&lt;T&gt;);
        /// the list is freed (TO-DO "Self-Hosting: Constructs the Compiler Uses"), also when an Add throws (a comparer's hash
        /// that throws), as the frontend then frees the collection (TO-DO "Native C#: An Initializer That Throws Frees What It Made").
        /// </summary>
        public static void AddFreeing<T>(ICollection<T> target, List<T> list)
        {
            try
            {
                foreach (var item in list) target.Add(item);
            }
            finally
            {
                Object.Free(list);
            }
        }

        /// <summary>The items gathered, as an array; the list is freed.</summary>
        public static T[] ToArrayFreeing<T>(List<T> list)
        {
            var items = list.ToArray();
            Object.Free(list);
            return items;
        }
    }
}
