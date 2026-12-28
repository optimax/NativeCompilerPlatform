// .NET's KeyValuePair<TKey, TValue> stays .NET's for C#, since .NET's IDictionary<TKey, TValue> names it; the
// frontend defines it natively (NativeCore.cs: a struct of a key and a value, and its members). These are what its
// members call, and KeyValuePair.Create, by the core's convention for .NET members.
#nullable enable

namespace NativeCore
{
    using System.Collections.Generic;
    /// <summary>A pair's text as .NET writes it: "[key, value]", a null as nothing.</summary>
    static class PairText
    {
        public static string Of<TKey, TValue>(TKey key, TValue value) => "[" + TupleText.Of(key) + ", " + TupleText.Of(value) + "]";
    }

    /// <summary>
    /// A boxed pair's Equals and GetHashCode, as .NET's ValueType compares a struct of references: the same type, and
    /// each field equal by its own Equals; a hash of the key (TO-DO "M6: Binder: Non-Generic Interfaces").
    /// </summary>
    static class PairEquality
    {
        public static bool Same<TKey, TValue>(TKey key, TValue value, object? obj) =>
            obj is KeyValuePair<TKey, TValue> other && object.Equals(key, other.Key) && object.Equals(value, other.Value);

        public static int HashOf<TKey, TValue>(TKey key, TValue value) => key == null ? 0 : key.GetHashCode();
    }

    /// <summary>The static members of KeyValuePair.</summary>
    static class StaticKeyValuePairMembers
    {
        public static KeyValuePair<TKey, TValue> Create<TKey, TValue>(TKey key, TValue value) => new KeyValuePair<TKey, TValue>(key, value);
    }
}
