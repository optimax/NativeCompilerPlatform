// The native core's ImmutableStack<T> (TO-DO "M9: Immutable Dictionaries and Stacks"): .NET's linked stack, whose
// versions share their tails, with one empty stack per item type, made when first asked for. Its nodes are class
// objects, as in .NET: ported code that drops them leaks them (Plan §4.8).
#nullable enable

namespace System.Collections.Immutable
{
    using System.Collections.Generic;
    public sealed class ImmutableStack<T> : IEnumerable<T>
    {
        static ImmutableStack<T>? s_empty;
        readonly T _head;
        readonly ImmutableStack<T>? _tail;

        ImmutableStack() { _head = default!; }

        ImmutableStack(T head, ImmutableStack<T> tail)
        {
            _head = head;
            _tail = tail;
        }

        public static ImmutableStack<T> Empty
        {
            get
            {
                if (s_empty == null) { long outside = NativeCore.Lasting.Begin(); s_empty = new ImmutableStack<T>(); NativeCore.Lasting.End(outside); }
                return s_empty;
            }
        }

        public bool IsEmpty => _tail == null;

        public ImmutableStack<T> Clear() => Empty;

        public T Peek()
        {
            if (_tail == null) throw new InvalidOperationException("This operation does not apply to an empty instance.");
            return _head;
        }

        public ImmutableStack<T> Push(T value) => new ImmutableStack<T>(value, this);

        /// <summary>The stack without its top, which is the stack the top was pushed on: no new node.</summary>
        public ImmutableStack<T> Pop()
        {
            if (_tail == null) throw new InvalidOperationException("This operation does not apply to an empty instance.");
            return _tail;
        }

        public ImmutableStack<T> Pop(out T value)
        {
            value = Peek();
            return _tail!;
        }

        /// <summary>The items from the top.</summary>
        IEnumerator<T> IEnumerable<T>.GetEnumerator()
        {
            for (var stack = this; stack._tail != null; stack = stack._tail) yield return stack._head;
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();
    }

    /// <summary>The static members that make immutable stacks.</summary>
    public static class ImmutableStack
    {
        public static ImmutableStack<T> Create<T>() => ImmutableStack<T>.Empty;

        public static ImmutableStack<T> Create<T>(T item) => ImmutableStack<T>.Empty.Push(item);

        /// <summary>A stack of the items pushed in order, the last on top.</summary>
        public static ImmutableStack<T> Create<T>(params T[] items)
        {
            var stack = ImmutableStack<T>.Empty;
            for (int i = 0; i < items.Length; i++) stack = stack.Push(items[i]);
            return stack;
        }
    }
}
