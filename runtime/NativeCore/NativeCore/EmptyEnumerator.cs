// The enumerator .NET's collections give through IEnumerable<T> when they are empty (EnumerableHelpers.GetEmptyEnumerator,
// an empty array's enumerator; TO-DO "Native C#: PriorityQueue, SortedSet, SortedList and LinkedList"). .NET hands out
// one shared enumerator for each T, whose position all its users share: Current throws "not started" until any of them
// moves it, and "already finished" from then until any of them resets it. Natively each call gives a new enumerator,
// which foreach frees, and the position is shared through a static field of each T, so the enumerators answer as .NET's.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections;
    using System.Collections.Generic;

    sealed class EmptyEnumerator<T> : IEnumerator<T>
    {
        /// <summary>Whether the shared empty enumerator of T has been moved (its index at its end) since it was last reset.</summary>
        static bool s_moved;

        public T Current => throw new InvalidOperationException(s_moved ? "Enumeration already finished." : "Enumeration has not started. Call MoveNext.");

        object? IEnumerator.Current => Current;

        public bool MoveNext()
        {
            s_moved = true;
            return false;
        }

        void IEnumerator.Reset() => s_moved = false;

        public void Dispose() { }
    }
}
