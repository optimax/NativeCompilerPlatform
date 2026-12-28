// The members of System.Collections.Generic.CollectionExtensions that the core implements (NativeCore.Implementation;
// TO-DO "M6: Binder: .NET Members III"), over the dictionary interfaces the core defines, with .NET's checks and results.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    static class StaticCollectionExtensionsMembers
    {
        public static TValue? GetValueOrDefault<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> dictionary, TKey key) => GetValueOrDefault(dictionary, key, default(TValue)!);

        /// <summary>The key's value, or defaultValue where the dictionary has none.</summary>
        public static TValue GetValueOrDefault<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> dictionary, TKey key, TValue defaultValue)
        {
            if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
            return dictionary.TryGetValue(key, out TValue? value) ? value : defaultValue;
        }

        /// <summary>Adds the key and its value where the dictionary has none; false, and nothing added, where it has one.</summary>
        public static bool TryAdd<TKey, TValue>(IDictionary<TKey, TValue> dictionary, TKey key, TValue value)
        {
            if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
            if (dictionary.ContainsKey(key)) return false;
            dictionary.Add(key, value);
            return true;
        }

        /// <summary>Removes the key, giving its value; false, and the default, where the dictionary has none.</summary>
        public static bool Remove<TKey, TValue>(IDictionary<TKey, TValue> dictionary, TKey key, out TValue value)
        {
            if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
            if (dictionary.TryGetValue(key, out value!))
            {
                dictionary.Remove(key);
                return true;
            }
            value = default!;
            return false;
        }
    }
}
