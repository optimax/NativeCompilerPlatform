// System.ArraySegment<T>, System.ReadOnlyMemory<T> and System.Memory<T> in the native core, under .NET's names (TO-DO
// "M9: Spans and Memory"): views of an array, or for chars of a string, that may be stored where a span may not, and
// give spans of what they view. MemoryMarshal has what the program calls of it; the rest of it is declared for binding
// and refused at use.
#nullable enable
using System;

namespace System
{
    using System;
    public readonly struct ArraySegment<T>
    {
        readonly T[]? _array;
        readonly int _offset;
        readonly int _count;

        public ArraySegment(T[] array)
        {
            if (array == null) throw new ArgumentNullException("array");
            _array = array;
            _offset = 0;
            _count = array.Length;
        }

        public ArraySegment(T[] array, int offset, int count)
        {
            if (array == null) throw new ArgumentNullException("array");
            if ((uint)offset > (uint)array.Length || (uint)count > (uint)(array.Length - offset)) throw new ArgumentOutOfRangeException();
            _array = array;
            _offset = offset;
            _count = count;
        }

        public static ArraySegment<T> Empty => new ArraySegment<T>(new T[0]);

        public T[]? Array => _array;
        public int Offset => _offset;
        public int Count => _count;

        public T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)_count) throw new ArgumentOutOfRangeException("index");
                return _array![_offset + index];
            }
            set
            {
                if ((uint)index >= (uint)_count) throw new ArgumentOutOfRangeException("index");
                _array![_offset + index] = value;
            }
        }

        public ArraySegment<T> Slice(int index) => new ArraySegment<T>(_array!, _offset + index, _count - index);

        public ArraySegment<T> Slice(int index, int count) => new ArraySegment<T>(_array!, _offset + index, count);

        public T[] ToArray()
        {
            var copy = new T[_count];
            for (int i = 0; i < _count; i++) copy[i] = _array![_offset + i];
            return copy;
        }

        /// <summary>The items in order, for foreach (TO-DO "M6: Binder: Spans").</summary>
        public Enumerator GetEnumerator()
        {
            if (_array == null) throw new InvalidOperationException("The underlying array is null.");
            return new Enumerator(_array, _offset, _offset + _count);
        }

        public struct Enumerator
        {
            readonly T[] _array;
            readonly int _start;
            readonly int _end;
            int _current;

            internal Enumerator(T[] array, int start, int end)
            {
                _array = array;
                _start = start;
                _end = end;
                _current = start - 1;
            }

            public bool MoveNext()
            {
                if (_current >= _end) return false;
                _current++;
                return _current < _end;
            }

            public T Current
            {
                get
                {
                    if (_current < _start) throw new InvalidOperationException("Enumeration has not started. Call MoveNext.");
                    if (_current >= _end) throw new InvalidOperationException("Enumeration already finished.");
                    return _array[_current];
                }
            }

            public void Dispose() { }
        }

        public override extern bool Equals(object? obj);

        public override int GetHashCode() => _array == null ? 0 : _offset * 31 + _count;

        public static implicit operator ArraySegment<T>(T[] array) => new ArraySegment<T>(array);
    }

    public readonly struct ReadOnlyMemory<T>
    {
        readonly T[]? _array;
        readonly string? _text;
        readonly int _start;
        readonly int _length;

        public ReadOnlyMemory(T[]? array) : this(array, 0, array == null ? 0 : array.Length) { }

        public ReadOnlyMemory(T[]? array, int start, int length)
        {
            if (array == null ? start != 0 || length != 0 : (uint)start > (uint)array.Length || (uint)length > (uint)(array.Length - start))
                throw new ArgumentOutOfRangeException();
            _array = array;
            _text = null;
            _start = start;
            _length = length;
        }

        internal ReadOnlyMemory(T[]? array, string? text, int start, int length)
        {
            _array = array;
            _text = text;
            _start = start;
            _length = length;
        }

        public static ReadOnlyMemory<T> Empty => default;

        public int Length => _length;

        public bool IsEmpty => _length == 0;

        public ReadOnlySpan<T> Span => new ReadOnlySpan<T>(_array, _text, _start, _length);

        public ReadOnlyMemory<T> Slice(int start)
        {
            if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException();
            return new ReadOnlyMemory<T>(_array, _text, _start + start, _length - start);
        }

        public ReadOnlyMemory<T> Slice(int start, int length)
        {
            if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException();
            return new ReadOnlyMemory<T>(_array, _text, _start + start, length);
        }

        public T[] ToArray() => Span.ToArray();

        /// <summary>A char memory's chars as a string; for other memories .NET's name of the memory and its length.</summary>
        public override string ToString() => default(T) is char ? Span.ToString() : "System.ReadOnlyMemory<" + typeof(T).Name + ">[" + _length.ToString() + "]";

        public override extern bool Equals(object? obj);

        /// <summary>Whether both view the same array or string, from the same start, as long (TO-DO "M6: Binder: .NET Members III").</summary>
        public bool Equals(ReadOnlyMemory<T> other) => _array == other._array && (object?)_text == (object?)other._text && _start == other._start && _length == other._length;

        public override int GetHashCode() => _start * 31 + _length;

        public static implicit operator ReadOnlyMemory<T>(T[]? array) => new ReadOnlyMemory<T>(array);

        internal T[]? Array => _array;
        internal int Start => _start;
    }

    public readonly struct Memory<T>
    {
        readonly T[]? _array;
        readonly int _start;
        readonly int _length;

        public Memory(T[]? array) : this(array, 0, array == null ? 0 : array.Length) { }

        public Memory(T[]? array, int start, int length)
        {
            if (array == null ? start != 0 || length != 0 : (uint)start > (uint)array.Length || (uint)length > (uint)(array.Length - start))
                throw new ArgumentOutOfRangeException();
            _array = array;
            _start = start;
            _length = length;
        }

        public static Memory<T> Empty => default;

        public int Length => _length;

        public bool IsEmpty => _length == 0;

        public Span<T> Span => new Span<T>(_array, _start, _length);

        public Memory<T> Slice(int start)
        {
            if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException();
            return new Memory<T>(_array, _start + start, _length - start);
        }

        public Memory<T> Slice(int start, int length)
        {
            if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException();
            return new Memory<T>(_array, _start + start, length);
        }

        public T[] ToArray() => ((ReadOnlySpan<T>)Span).ToArray();

        public void CopyTo(Memory<T> destination) => Span.CopyTo(destination.Span);

        /// <summary>A char memory's chars as a string; for other memories .NET's name of the memory and its length.</summary>
        public override string ToString() => default(T) is char ? Span.ToString() : "System.Memory<" + typeof(T).Name + ">[" + _length.ToString() + "]";

        public override extern bool Equals(object? obj);

        public override int GetHashCode() => _start * 31 + _length;

        public static implicit operator Memory<T>(T[]? array) => new Memory<T>(array);

        public static implicit operator ReadOnlyMemory<T>(Memory<T> memory) => new ReadOnlyMemory<T>(memory._array, null, memory._start, memory._length);

        public static implicit operator Memory<T>(ArraySegment<T> segment) => new Memory<T>(segment.Array, segment.Offset, segment.Count);
    }
}

namespace System.Runtime.InteropServices
{
    using System;
    public static class MemoryMarshal
    {
        /// <summary>The array a memory views, when it views one: its segment of it.</summary>
        public static bool TryGetArray<T>(ReadOnlyMemory<T> memory, out ArraySegment<T> segment)
        {
            if (memory.Array is { } array)
            {
                segment = new ArraySegment<T>(array, memory.Start, memory.Length);
                return true;
            }
            segment = default;
            return false;
        }

        /// <summary>
        /// A span's items as bytes (TO-DO "M6: Binder: Spans"): the same memory for an array or a pointer, which must outlive the
        /// bytes, as for fixed (NativeCore.Pointers); a string's chars copied, which bytes that cannot be changed do not tell apart.
        /// </summary>
        public static unsafe ReadOnlySpan<byte> AsBytes<T>(ReadOnlySpan<T> span) where T : struct
        {
            if (NativeCore.Intrinsics.ContainsReferences<T>()) throw new ArgumentException("Cannot use type '" + typeof(T) + "'. Only value types without pointers or references are supported.");
            int length = checked(span.Length * NativeCore.Intrinsics.SizeOf<T>());
            if (span.Text is { } text)
            {
                var bytes = new byte[length];
                for (int i = 0; i < span.Length; i++)
                {
                    char c = text[span.Start + i];
                    bytes[2 * i] = (byte)c;
                    bytes[2 * i + 1] = (byte)(c >> 8);
                }
                return new ReadOnlySpan<byte>(bytes);
            }
            return new ReadOnlySpan<byte>(NativeCore.Pointers.Reference(span), length);
        }

        public static unsafe Span<byte> AsBytes<T>(Span<T> span) where T : struct
        {
            if (NativeCore.Intrinsics.ContainsReferences<T>()) throw new ArgumentException("Cannot use type '" + typeof(T) + "'. Only value types without pointers or references are supported.");
            return new Span<byte>(NativeCore.Pointers.SpanReference(span), checked(span.Length * NativeCore.Intrinsics.SizeOf<T>()));
        }

        /// <summary>
        /// A span's items as items of another type (TO-DO "M6: Binder: .NET Members III"): the same memory, which must outlive the
        /// result, as for fixed (NativeCore.Pointers); as many whole items as its bytes hold, as .NET's.
        /// </summary>
        public static unsafe Span<TTo> Cast<TFrom, TTo>(Span<TFrom> span) where TFrom : struct where TTo : struct =>
            new Span<TTo>(NativeCore.Pointers.SpanReference(span), CastLength<TFrom, TTo>(span.Length));

        public static unsafe ReadOnlySpan<TTo> Cast<TFrom, TTo>(ReadOnlySpan<TFrom> span) where TFrom : struct where TTo : struct =>
            new ReadOnlySpan<TTo>(NativeCore.Pointers.Reference(span), CastLength<TFrom, TTo>(span.Length));

        static int CastLength<TFrom, TTo>(int length)
        {
            if (NativeCore.Intrinsics.ContainsReferences<TFrom>()) throw new ArgumentException("Cannot use type '" + typeof(TFrom) + "'. Only value types without pointers or references are supported.");
            if (NativeCore.Intrinsics.ContainsReferences<TTo>()) throw new ArgumentException("Cannot use type '" + typeof(TTo) + "'. Only value types without pointers or references are supported.");
            ulong items = (ulong)(uint)length * (ulong)NativeCore.Intrinsics.SizeOf<TFrom>() / (ulong)NativeCore.Intrinsics.SizeOf<TTo>();
            if (items > int.MaxValue) throw new OverflowException("Arithmetic operation resulted in an overflow.");
            return (int)items;
        }

        // A reference to a span's first element: the frontend's, a place (CSharpFrontend's Reference).
        public static extern ref T GetReference<T>(ReadOnlySpan<T> span);

        public static extern ref T GetReference<T>(Span<T> span);
    }

    /// <summary>.NET's CollectionsMarshal for the core's List&lt;T&gt; (TO-DO "M6: Binder: Spans").</summary>
    public static class CollectionsMarshal
    {
        /// <summary>The list's items over its own array, changed through it: valid until the list grows, as in .NET.</summary>
        public static Span<T> AsSpan<T>(System.Collections.Generic.List<T>? list) => list == null ? default : new Span<T>(list.Items, 0, list.Count);

        /// <summary>A reference to a key's value, its default added first when the key is not there (TO-DO "M6: Binder: SRM's Core Members").</summary>
        public static ref TValue GetValueRefOrAddDefault<TKey, TValue>(System.Collections.Generic.Dictionary<TKey, TValue> dictionary, TKey key, out bool exists) where TKey : notnull =>
            ref dictionary.ValueRefOrAddDefault(key, out exists);
    }
}

/// <summary>The memory and segment members of .NET's MemoryExtensions that the core implements.</summary>
public static partial class NativeCoreMemoryExtensions
{
    public static Memory<T> AsMemory<T>(this T[]? array) => new Memory<T>(array);

    public static Memory<T> AsMemory<T>(this T[]? array, int start) => new Memory<T>(array, start, array == null ? 0 : array.Length - start);

    public static Memory<T> AsMemory<T>(this T[]? array, int start, int length) => new Memory<T>(array, start, length);

    public static ReadOnlyMemory<char> AsMemory(this string? text) =>
        text == null ? default : new ReadOnlyMemory<char>(null, text, 0, text.Length);

    // The rest of .NET's MemoryExtensions of strings (TO-DO "M6: Binder: String Members"), with .NET's checks.

    public static ReadOnlyMemory<char> AsMemory(this string? text, int start)
    {
        if (text == null)
        {
            if (start != 0) throw new ArgumentOutOfRangeException(nameof(start));
            return default;
        }
        if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException(nameof(start));
        return new ReadOnlyMemory<char>(null, text, start, text.Length - start);
    }

    public static ReadOnlyMemory<char> AsMemory(this string? text, int start, int length)
    {
        if (text == null)
        {
            if (start != 0 || length != 0) throw new ArgumentOutOfRangeException(nameof(start));
            return default;
        }
        if ((ulong)(uint)start + (uint)length > (uint)text.Length) throw new ArgumentOutOfRangeException(nameof(start));
        return new ReadOnlyMemory<char>(null, text, start, length);
    }

    public static ReadOnlyMemory<char> AsMemory(this string? text, System.Index startIndex)
    {
        if (text == null)
        {
            if (!startIndex.Equals(System.Index.Start)) throw new ArgumentNullException(nameof(text));
            return default;
        }
        int start = startIndex.GetOffset(text.Length);
        if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException();
        return new ReadOnlyMemory<char>(null, text, start, text.Length - start);
    }

    public static ReadOnlyMemory<char> AsMemory(this string? text, System.Range range)
    {
        if (text == null)
        {
            if (!range.Start.Equals(System.Index.Start) || !range.End.Equals(System.Index.Start)) throw new ArgumentNullException(nameof(text));
            return default;
        }
        var (start, length) = range.GetOffsetAndLength(text.Length);
        return new ReadOnlyMemory<char>(null, text, start, length);
    }

    public static ReadOnlySpan<char> AsSpan(this string? text, System.Index startIndex)
    {
        if (text == null)
        {
            if (!startIndex.Equals(System.Index.Start)) throw new ArgumentOutOfRangeException(nameof(startIndex));
            return default;
        }
        int start = startIndex.GetOffset(text.Length);
        if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException(nameof(startIndex));
        return new ReadOnlySpan<char>(null, text, start, text.Length - start);
    }

    public static ReadOnlySpan<char> AsSpan(this string? text, System.Range range)
    {
        if (text == null)
        {
            if (!range.Start.Equals(System.Index.Start) || !range.End.Equals(System.Index.Start)) throw new ArgumentNullException(nameof(text));
            return default;
        }
        var (start, length) = range.GetOffsetAndLength(text.Length);
        return new ReadOnlySpan<char>(null, text, start, length);
    }

    public static Span<T> AsSpan<T>(this ArraySegment<T> segment) => new Span<T>(segment.Array, segment.Offset, segment.Count);

    public static Span<T> AsSpan<T>(this ArraySegment<T> segment, int start)
    {
        if ((uint)start > (uint)segment.Count) throw new ArgumentOutOfRangeException(nameof(start));
        return new Span<T>(segment.Array, segment.Offset + start, segment.Count - start);
    }

    public static Span<T> AsSpan<T>(this ArraySegment<T> segment, int start, int length)
    {
        if ((uint)start > (uint)segment.Count) throw new ArgumentOutOfRangeException(nameof(start));
        if ((uint)length > (uint)(segment.Count - start)) throw new ArgumentOutOfRangeException(nameof(length));
        return new Span<T>(segment.Array, segment.Offset + start, length);
    }

    // The rest of .NET's MemoryExtensions of arrays and segments (TO-DO "Native C#: Span Members of MemoryExtensions"), with
    // .NET's checks: a null array allows only the whole of nothing.

    public static Span<T> AsSpan<T>(this ArraySegment<T> segment, System.Index startIndex) => AsSpan(segment, startIndex.GetOffset(segment.Count));

    public static Span<T> AsSpan<T>(this ArraySegment<T> segment, System.Range range)
    {
        var (start, length) = range.GetOffsetAndLength(segment.Count);
        return new Span<T>(segment.Array, segment.Offset + start, length);
    }

    public static Span<T> AsSpan<T>(this T[]? array, System.Index startIndex)
    {
        if (array == null)
        {
            if (!startIndex.Equals(System.Index.Start)) throw new ArgumentNullException(nameof(array));
            return default;
        }
        int start = startIndex.GetOffset(array.Length);
        if ((uint)start > (uint)array.Length) throw new ArgumentOutOfRangeException();
        return new Span<T>(array, start, array.Length - start);
    }

    public static Span<T> AsSpan<T>(this T[]? array, System.Range range)
    {
        if (array == null)
        {
            if (!range.Start.Equals(System.Index.Start) || !range.End.Equals(System.Index.Start)) throw new ArgumentNullException(nameof(array));
            return default;
        }
        var (start, length) = range.GetOffsetAndLength(array.Length);
        return new Span<T>(array, start, length);
    }

    public static Memory<T> AsMemory<T>(this T[]? array, System.Index startIndex)
    {
        if (array == null)
        {
            if (!startIndex.Equals(System.Index.Start)) throw new ArgumentNullException(nameof(array));
            return default;
        }
        int start = startIndex.GetOffset(array.Length);
        if ((uint)start > (uint)array.Length) throw new ArgumentOutOfRangeException();
        return new Memory<T>(array, start, array.Length - start);
    }

    public static Memory<T> AsMemory<T>(this T[]? array, System.Range range)
    {
        if (array == null)
        {
            if (!range.Start.Equals(System.Index.Start) || !range.End.Equals(System.Index.Start)) throw new ArgumentNullException(nameof(array));
            return default;
        }
        var (start, length) = range.GetOffsetAndLength(array.Length);
        return new Memory<T>(array, start, length);
    }

    public static Memory<T> AsMemory<T>(this ArraySegment<T> segment) => new Memory<T>(segment.Array, segment.Offset, segment.Count);

    public static Memory<T> AsMemory<T>(this ArraySegment<T> segment, int start)
    {
        if ((uint)start > (uint)segment.Count) throw new ArgumentOutOfRangeException(nameof(start));
        return new Memory<T>(segment.Array, segment.Offset + start, segment.Count - start);
    }

    public static Memory<T> AsMemory<T>(this ArraySegment<T> segment, int start, int length)
    {
        if ((uint)start > (uint)segment.Count) throw new ArgumentOutOfRangeException(nameof(start));
        if ((uint)length > (uint)(segment.Count - start)) throw new ArgumentOutOfRangeException(nameof(length));
        return new Memory<T>(segment.Array, segment.Offset + start, length);
    }

    /// <summary>An array's items copied into a span or memory: ArgumentException where it is too short; a null array is no items.</summary>
    public static void CopyTo<T>(this T[]? source, Span<T> destination) => new ReadOnlySpan<T>(source).CopyTo(destination);

    public static void CopyTo<T>(this T[]? source, Memory<T> destination) => new ReadOnlySpan<T>(source).CopyTo(destination.Span);

    // .NET's APIs that take .NET's spans, over the core's (TO-DO "M6: Binder: .NET APIs of Spans"): C# finds these where .NET's do not apply.
    // string.CopyTo and decimal.GetBits of spans are the convention's (StringMembers, StaticDecimalMembers), since the core's
    // spans convert to .NET's (TO-DO "Native C#: A Program's Spans as .NET's Span Arguments").

    extension(string)
    {
        /// <summary>
        /// string.Create over the core's spans: .NET's takes a SpanAction of .NET's spans, which a lambda written for
        /// the core's cannot be, so C# then finds this one. The chars are made in an array, then copied into the string.
        /// </summary>
        public static string Create<TState>(int length, TState state, NativeCoreSpanAction<char, TState> action) where TState : allows ref struct
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (length <= 0)
            {
                if (length == 0) return "";
                throw new ArgumentOutOfRangeException(nameof(length));
            }
            var chars = new char[length];
            action(new Span<char>(chars), state);
            return new string(chars);
        }
    }
}

/// <summary>.NET's SpanAction over the core's spans, for string.Create; its state may be a span, as .NET's (TO-DO "M6: Binder: StringBuilder and Numbers").</summary>
public delegate void NativeCoreSpanAction<T, in TArg>(Span<T> span, TArg arg) where TArg : allows ref struct;
