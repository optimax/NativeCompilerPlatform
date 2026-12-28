// An enumerator that stands for one an IEnumerable<T> keeps and gives out again (TO-DO "M5: The Parser Natively"):
// foreach frees the enumerator GetEnumerator gives it (Documents\architecture\enumerables-v1-draft.md, section 2), so a
// GetEnumerator that returns a field, a static field or this, as Roslyn's empty collections return their one shared
// enumerator, would have the loop free what it keeps. The C# frontend has such a GetEnumerator return a new one of these
// instead, which the loop frees, and which leaves the kept one alone.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    sealed class SharedEnumerator<T> : IEnumerator<T>
    {
        readonly IEnumerator<T> _kept;

        SharedEnumerator(IEnumerator<T> kept) { _kept = kept; }

        /// <summary>A new enumerator that forwards each member, Dispose included, to the kept one.</summary>
        public static IEnumerator<T> Of(IEnumerator<T> kept) => new SharedEnumerator<T>(kept);

        public T Current => _kept.Current;

        object? System.Collections.IEnumerator.Current => _kept.Current;

        public bool MoveNext() => _kept.MoveNext();

        void System.Collections.IEnumerator.Reset() => throw new NotSupportedException();

        public void Dispose() => _kept.Dispose();
    }

    /// <summary>
    /// The same for a non-generic IEnumerable's GetEnumerator (Roslyn's syntax lists give SpecializedCollections'
    /// shared empty enumerator there too; TO-DO "Self-Hosting: Stage 1"): Dispose goes to the kept one where it has one.
    /// </summary>
    sealed class SharedEnumerator : System.Collections.IEnumerator, IDisposable
    {
        readonly System.Collections.IEnumerator _kept;

        SharedEnumerator(System.Collections.IEnumerator kept) { _kept = kept; }

        public static System.Collections.IEnumerator Of(System.Collections.IEnumerator kept) => new SharedEnumerator(kept);

        public object? Current => _kept.Current;

        public bool MoveNext() => _kept.MoveNext();

        public void Reset() => throw new NotSupportedException();

        public void Dispose() => (_kept as IDisposable)?.Dispose();
    }
}
