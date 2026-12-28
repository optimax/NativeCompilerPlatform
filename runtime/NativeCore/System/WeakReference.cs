// Weak references without a collector (TO-DO "M3: Weak References", the user's answer (a)): the core's
// WeakReference<T> holds its target strongly until the program sets another, and ConditionalWeakTable is a dictionary
// of keys by identity that keeps its entries. A recorded deviation: what a program caches stays alive until the cache
// is freed, and nothing frees a target for a weak reference, which owns nothing.
#nullable enable
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System
{
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    public sealed class WeakReference<T> where T : class
    {
        T? _target;

        public WeakReference(T target) { _target = target; }

        public WeakReference(T target, bool trackResurrection) { _target = target; }

        /// <summary>The target, which is never taken back natively; false only for a reference made with null.</summary>
        public bool TryGetTarget([MaybeNullWhen(false), NotNullWhen(true)] out T target)
        {
            target = _target!;
            return _target != null;
        }

        public void SetTarget(T target) => _target = target;
    }
}

namespace System.Runtime.CompilerServices
{
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    /// <summary>
    /// Values attached to objects, keys compared by identity: a dictionary the table owns and frees with itself, which
    /// keeps its entries (it owns neither the keys nor the values). GetOrCreateValue is NativeCoreRuntimeExtensions'.
    /// Safe across threads, as .NET's: each operation holds the dictionary's monitor (TO-DO "Async and Await": the
    /// compiler's frontend lowers on several threads, and its caches and Roslyn's are such tables). A value that reads
    /// null though the key was given another was one of a region's objects, cleared when the region was freed
    /// (Documents/architecture/compiler-ownership-v1-draft.md), while the key outlives it: the key then has no value, as
    /// a key the table never had; the keys given null are kept apart to tell them from those.
    /// </summary>
    public sealed class ConditionalWeakTable<TKey, TValue> where TKey : class where TValue : class?
    {
        readonly Dictionary<TKey, TValue> _entries = new Dictionary<TKey, TValue>(NativeCore.ReferenceComparer<TKey>.Instance);
        readonly HashSet<TKey> _nulls = new HashSet<TKey>(NativeCore.ReferenceComparer<TKey>.Instance);

        ~ConditionalWeakTable() { Object.Free(_entries); Object.Free(_nulls); }

        public delegate TValue CreateValueCallback(TKey key);

        public void Add(TKey key, TValue value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            lock (_entries)
            {
                if (Found(key, out _)) throw new ArgumentException("An item with the same key has already been added.");
                Store(key, value);
            }
        }

        public void AddOrUpdate(TKey key, TValue value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            lock (_entries) Store(key, value);
        }

        public bool TryAdd(TKey key, TValue value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            lock (_entries)
            {
                if (Found(key, out _)) return false;
                Store(key, value);
                return true;
            }
        }

        public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            lock (_entries) return Found(key, out value);
        }

        public bool Remove(TKey key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            lock (_entries)
            {
                if (_nulls.Count > 0) _nulls.Remove(key);
                return _entries.Remove(key);
            }
        }

        public void Clear()
        {
            lock (_entries)
            {
                _entries.Clear();
                _nulls.Clear();
            }
        }

        /// <summary>
        /// The key's value, which the callback makes and the table keeps when the key has none. The callback runs outside
        /// the lock, as .NET's, so it may use the table; two threads may both make a value, and the first kept is the
        /// key's, the other dropped (not freed: the table owns no values).
        /// </summary>
        public TValue GetValue(TKey key, CreateValueCallback createValueCallback)
        {
            if (TryGetValue(key, out var value)) return value;
            return Keep(key, createValueCallback(key));
        }

        /// <summary>The key's value, or else the one given, which the table then keeps.</summary>
        internal TValue Keep(TKey key, TValue made)
        {
            lock (_entries)
            {
                if (Found(key, out var value)) return value;
                Store(key, made);
                return made;
            }
        }

        /// <summary>The key's value, under the lock; a value cleared with its region's objects is none, and its entry goes.</summary>
        bool Found(TKey key, [MaybeNullWhen(false)] out TValue value)
        {
            if (!_entries.TryGetValue(key, out value)) return false;
            if (value != null || _nulls.Contains(key)) return true;
            _entries.Remove(key);
            return false;
        }

        /// <summary>The key's value set, under the lock, and whether it was given null.</summary>
        void Store(TKey key, TValue value)
        {
            _entries[key] = value;
            if (value == null) _nulls.Add(key);
            else if (_nulls.Count > 0) _nulls.Remove(key);
        }
    }
}

namespace NativeCore
{
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    /// <summary>Equality by identity, and the identity's hash (RuntimeHelpers.GetHashCode), whatever Equals the type overrides.</summary>
    sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
    {
        static ReferenceComparer<T>? s_instance;

        public static ReferenceComparer<T> Instance
        {
            get
            {
                if (s_instance == null) { long outside = NativeCore.Lasting.Begin(); s_instance = new ReferenceComparer<T>(); NativeCore.Lasting.End(outside); }
                return s_instance;
            }
        }

        public bool Equals(T? x, T? y) => (object?)x == (object?)y;

        public int GetHashCode(T obj) => Intrinsics.IdentityHash(obj);
    }

    /// <summary>The static members of RuntimeHelpers that the core implements.</summary>
    static partial class StaticRuntimeHelpersMembers
    {
        /// <summary>A hash of the object's identity, as object's GetHashCode gives it unless overridden; 0 for null.</summary>
        public static int GetHashCode(object? o) => o == null ? 0 : Intrinsics.IdentityHash(o);
    }
}

/// <summary>
/// ConditionalWeakTable's GetOrCreateValue, which needs a parameterless constructor of the values, so it cannot be the
/// core class's member (its tables of arrays could not be declared): an extension method in the global namespace, which
/// C# finds for the core's class.
/// </summary>
public static partial class NativeCoreRuntimeExtensions
{
    public static TValue GetOrCreateValue<TKey, TValue>(this System.Runtime.CompilerServices.ConditionalWeakTable<TKey, TValue> table, TKey key)
        where TKey : class where TValue : class, new()
    {
        if (table.TryGetValue(key, out var value)) return value;
        return table.Keep(key, new TValue());
    }
}
