// System.ReadOnlySpan<T> and System.Span<T> in the native core, under .NET's names (TO-DO "M9: Spans and Memory",
// the user's answer (a)): a view of an array, or for chars of a string, from a start for a length. C# binds the
// program's spans to them; ref struct rules stay Roslyn's. A string-backed span reads its chars through object, the
// one conversion from char to T that a template has. A span over memory a pointer gives (TO-DO "M8: Pointers") reads
// and writes its elements through the core's pointer intrinsics; what it points to must outlive it, as in .NET.
//
// The extension methods of .NET's MemoryExtensions that the core implements are in NativeCoreMemoryExtensions, in the
// global namespace: C# looks for extension methods in a namespace's own classes before the namespaces it imports, so
// they win over .NET's, which `using System` imports and which take .NET's spans. System.MemoryExtensions keeps the
// static methods the compiler calls for C#'s span conversions.
//
// The spans convert implicitly to .NET's of their elements (TO-DO "Native C#: A Program's Spans as .NET's Span Arguments"),
// so that C# passes them where .NET's members take .NET's spans, as on the CLR: natively the two are one, and the
// conversion is the span itself.
#nullable enable
extern alias dotnet;
using System;

namespace System
{
    using System;
    public readonly unsafe ref struct ReadOnlySpan<T>
    {
        readonly T[]? _array;
        readonly string? _text;
        readonly void* _pointer;
        readonly int _start;
        readonly int _length;

        public ReadOnlySpan(T[]? array)
        {
            _array = array;
            _text = null;
            _start = 0;
            _length = array == null ? 0 : array.Length;
        }

        public ReadOnlySpan(T[]? array, int start, int length)
        {
            if (array == null)
            {
                if (start != 0 || length != 0) throw new ArgumentOutOfRangeException();
                _array = null;
                _text = null;
                _start = 0;
                _length = 0;
                return;
            }
            if ((uint)start > (uint)array.Length || (uint)length > (uint)(array.Length - start)) throw new ArgumentOutOfRangeException();
            _array = array;
            _text = null;
            _start = start;
            _length = length;
        }

        internal ReadOnlySpan(T[]? array, string? text, int start, int length)
        {
            _array = array;
            _text = text;
            _start = start;
            _length = length;
        }

        internal ReadOnlySpan(void* pointer, int start, int length)
        {
            _array = null;
            _text = null;
            _pointer = pointer;
            _start = start;
            _length = length;
        }

        /// <summary>A span of the one T at a reference, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public ReadOnlySpan(ref readonly T reference)
        {
            _array = null;
            _text = null;
            _pointer = System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AsRef(in reference));
            _start = 0;
            _length = 1;
        }

        /// <summary>A span of length Ts at pointer.</summary>
        public ReadOnlySpan(void* pointer, int length)
        {
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));
            _array = null;
            _text = null;
            _pointer = pointer;
            _start = 0;
            _length = length;
        }

        public static ReadOnlySpan<T> Empty => default;

        public int Length => _length;

        public bool IsEmpty => _length == 0;

        /// <summary>
        /// A read-only reference to the element, as .NET's gives (TO-DO "M6: Binder: Read-Only Span References"): an array's element, the T at the
        /// pointer, or a string's char at its address, which the span's string keeps alive.
        /// </summary>
        public ref readonly T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)_length) throw new IndexOutOfRangeException();
                if (_pointer != null) return ref NativeCore.Intrinsics.RefElement<T>(_pointer, _start + index);
                // The array read once: natively each read of the field retains and releases it, and Roslyn's lexer reads its
                // text a char at a time (TO-DO "Self-Hosting: The C# Frontend's Lowering and the Core Natively at Speed").
                var array = _array;
                if (array != null) return ref array[_start + index];
                return ref NativeCore.Intrinsics.RefElement<T>(NativeCore.Intrinsics.PointerOfChar(_text!, _start + index), 0);
            }
        }

        public ReadOnlySpan<T> Slice(int start)
        {
            if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException();
            if (_pointer != null) return new ReadOnlySpan<T>(_pointer, _start + start, _length - start);
            return new ReadOnlySpan<T>(_array, _text, _start + start, _length - start);
        }

        public ReadOnlySpan<T> Slice(int start, int length)
        {
            if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException();
            if (_pointer != null) return new ReadOnlySpan<T>(_pointer, _start + start, length);
            return new ReadOnlySpan<T>(_array, _text, _start + start, length);
        }

        public T[] ToArray()
        {
            var copy = new T[_length];
            for (int i = 0; i < _length; i++) copy[i] = this[i];
            return copy;
        }

        public void CopyTo(Span<T> destination)
        {
            if ((uint)_length > (uint)destination.Length) throw new ArgumentException("Destination is too short.", "destination");
            for (int i = 0; i < _length; i++) destination[i] = this[i];
        }

        public bool TryCopyTo(Span<T> destination)
        {
            if ((uint)_length > (uint)destination.Length) return false;
            for (int i = 0; i < _length; i++) destination[i] = this[i];
            return true;
        }

        /// <summary>A char span's chars as a string; for other spans .NET's name of the span and its length.</summary>
        public override string ToString()
        {
            if (_text != null) return _text.Substring(_start, _length);
            // T is char exactly when its default is a char; each char goes through object, as T's conversion to char must.
            if (default(T) is char)
            {
                var chars = new char[_length];
                for (int i = 0; i < _length; i++) chars[i] = (char)(object)this[i]!;
                return new string(chars);
            }
            return "System.ReadOnlySpan<" + typeof(T).Name + ">[" + _length.ToString() + "]";
        }

        public override extern bool Equals(object? obj);

        public override extern int GetHashCode();

        public static implicit operator ReadOnlySpan<T>(T[]? array) => new ReadOnlySpan<T>(array);

        /// <summary>A segment's items, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public static implicit operator ReadOnlySpan<T>(ArraySegment<T> segment) => new ReadOnlySpan<T>(segment.Array, segment.Offset, segment.Count);

        /// <summary>The span as .NET's, for a .NET member's parameter: natively the same span.</summary>
        public static implicit operator dotnet::System.ReadOnlySpan<T>(ReadOnlySpan<T> span) => NativeCore.Intrinsics.DotNetReadOnlySpan(span);

        /// <summary>Whether both view the same memory for the same length, as .NET compares spans: not their items.</summary>
        public static bool operator ==(ReadOnlySpan<T> left, ReadOnlySpan<T> right) => left._length == right._length && left._start == right._start
            && (object?)left._array == (object?)right._array && (object?)left._text == (object?)right._text && left._pointer == right._pointer;

        public static bool operator !=(ReadOnlySpan<T> left, ReadOnlySpan<T> right) => !(left == right);

        /// <summary>The items in order, for foreach and spreads (TO-DO "M6: Binder: Spans"); Current is the item, not a reference to it.</summary>
        public Enumerator GetEnumerator() => new Enumerator(this);

        public ref struct Enumerator
        {
            readonly ReadOnlySpan<T> _span;
            int _index;

            internal Enumerator(ReadOnlySpan<T> span)
            {
                _span = span;
                _index = -1;
            }

            public bool MoveNext()
            {
                int index = _index + 1;
                if (index >= _span.Length) return false;
                _index = index;
                return true;
            }

            public T Current => _span[_index];
        }

        /// <summary>Declared so that C# accepts fixed over a span; the frontend takes the address through NativeCore.Pointers.</summary>
        public extern ref readonly T GetPinnableReference();

        internal T[]? Array => _array;
        internal string? Text => _text;
        internal void* Pointer => _pointer;
        internal int Start => _start;
    }

    public readonly unsafe ref struct Span<T>
    {
        readonly T[]? _array;
        readonly void* _pointer;
        readonly int _start;
        readonly int _length;

        public Span(T[]? array)
        {
            _array = array;
            _start = 0;
            _length = array == null ? 0 : array.Length;
        }

        public Span(T[]? array, int start, int length)
        {
            if (array == null)
            {
                if (start != 0 || length != 0) throw new ArgumentOutOfRangeException();
                _array = null;
                _start = 0;
                _length = 0;
                return;
            }
            if ((uint)start > (uint)array.Length || (uint)length > (uint)(array.Length - start)) throw new ArgumentOutOfRangeException();
            _array = array;
            _start = start;
            _length = length;
        }

        /// <summary>A span of the one T at a reference, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public Span(ref T reference)
        {
            _array = null;
            _pointer = System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference);
            _start = 0;
            _length = 1;
        }

        /// <summary>A span of length Ts at pointer.</summary>
        public Span(void* pointer, int length)
        {
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));
            _array = null;
            _pointer = pointer;
            _start = 0;
            _length = length;
        }

        Span(void* pointer, int start, int length)
        {
            _array = null;
            _pointer = pointer;
            _start = start;
            _length = length;
        }

        public static Span<T> Empty => default;

        public int Length => _length;

        public bool IsEmpty => _length == 0;

        /// <summary>A reference to the element, as .NET's gives (TO-DO "M6: Binder: Span Element References"): an array's element, or the T at the pointer.</summary>
        public ref T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)_length) throw new IndexOutOfRangeException();
                if (_pointer != null) return ref NativeCore.Intrinsics.RefElement<T>(_pointer, _start + index);
                return ref _array![_start + index];
            }
        }

        public Span<T> Slice(int start)
        {
            if ((uint)start > (uint)_length) throw new ArgumentOutOfRangeException();
            if (_pointer != null) return new Span<T>(_pointer, _start + start, _length - start);
            return new Span<T>(_array, _start + start, _length - start);
        }

        public Span<T> Slice(int start, int length)
        {
            if ((uint)start > (uint)_length || (uint)length > (uint)(_length - start)) throw new ArgumentOutOfRangeException();
            if (_pointer != null) return new Span<T>(_pointer, _start + start, length);
            return new Span<T>(_array, _start + start, length);
        }

        public void Clear()
        {
            for (int i = 0; i < _length; i++) this[i] = default!;
        }

        public void Fill(T value)
        {
            for (int i = 0; i < _length; i++) this[i] = value;
        }

        public void CopyTo(Span<T> destination) => ((ReadOnlySpan<T>)this).CopyTo(destination);

        public bool TryCopyTo(Span<T> destination) => ((ReadOnlySpan<T>)this).TryCopyTo(destination);

        public T[] ToArray() => ((ReadOnlySpan<T>)this).ToArray();

        /// <summary>A char span's chars as a string; for other spans .NET's name of the span and its length.</summary>
        public override string ToString() => default(T) is char ? ((ReadOnlySpan<T>)this).ToString() : "System.Span<" + typeof(T).Name + ">[" + Length.ToString() + "]";

        public override extern bool Equals(object? obj);

        public override extern int GetHashCode();

        public static implicit operator Span<T>(T[]? array) => new Span<T>(array);

        /// <summary>A segment's items, as .NET's (TO-DO "Native C#: The Surface Report's Rest").</summary>
        public static implicit operator Span<T>(ArraySegment<T> segment) => new Span<T>(segment.Array, segment.Offset, segment.Count);

        /// <summary>The span as .NET's, for a .NET member's parameter: natively the same span.</summary>
        public static implicit operator dotnet::System.Span<T>(Span<T> span) => NativeCore.Intrinsics.DotNetSpan(span);

        /// <summary>The span as .NET's read-only span, for a .NET member's parameter: natively the core's read-only span of it.</summary>
        public static implicit operator dotnet::System.ReadOnlySpan<T>(Span<T> span) => NativeCore.Intrinsics.DotNetReadOnlySpan((ReadOnlySpan<T>)span);

        /// <summary>Whether both view the same memory for the same length, as .NET compares spans: not their items.</summary>
        public static bool operator ==(Span<T> left, Span<T> right) => left._length == right._length && left._start == right._start
            && (object?)left._array == (object?)right._array && left._pointer == right._pointer;

        public static bool operator !=(Span<T> left, Span<T> right) => !(left == right);

        /// <summary>The items in order, for foreach and spreads (TO-DO "M6: Binder: Spans"); Current is the item, not a reference to it.</summary>
        public Enumerator GetEnumerator() => new Enumerator(this);

        public ref struct Enumerator
        {
            readonly Span<T> _span;
            int _index;

            internal Enumerator(Span<T> span)
            {
                _span = span;
                _index = -1;
            }

            public bool MoveNext()
            {
                int index = _index + 1;
                if (index >= _span.Length) return false;
                _index = index;
                return true;
            }

            public T Current => _span[_index];
        }

        /// <summary>Declared so that C# accepts fixed over a span; the frontend takes the address through NativeCore.Pointers.</summary>
        public extern ref T GetPinnableReference();

        public static implicit operator ReadOnlySpan<T>(Span<T> span) => span._pointer != null
            ? new ReadOnlySpan<T>(span._pointer, span._start, span._length) : new ReadOnlySpan<T>(span._array, span._start, span._length);

        internal T[]? Array => _array;
        internal int Start => _start;
    }

    /// <summary>
    /// The static methods of .NET's MemoryExtensions that C#'s span conversions call, and its nested types
    /// (MemoryExtensions.cs); the extension methods are NativeCoreMemoryExtensions.
    /// </summary>
    public static partial class MemoryExtensions
    {
        public static ReadOnlySpan<char> AsSpan(string? text) => NativeCoreMemoryExtensions.AsSpan(text);
    }
}

/// <summary>The members of .NET's MemoryExtensions that the core implements over its spans, as extension methods.</summary>
public static partial class NativeCoreMemoryExtensions
{
    /// <summary>The span's items in the reverse order, in place (TO-DO "M6: Binder: Regular Expressions").</summary>
    public static void Reverse<T>(this Span<T> span)
    {
        for (int i = 0, j = span.Length - 1; i < j; i++, j--)
        {
            var item = span[i];
            span[i] = span[j];
            span[j] = item;
        }
    }

    public static ReadOnlySpan<char> AsSpan(this string? text) =>
        text == null ? default : new ReadOnlySpan<char>(null, text, 0, text.Length);

    public static ReadOnlySpan<char> AsSpan(this string? text, int start)
    {
        if (text == null) { if (start != 0) throw new ArgumentOutOfRangeException(nameof(start)); return default; }
        if ((uint)start > (uint)text.Length) throw new ArgumentOutOfRangeException(nameof(start));
        return new ReadOnlySpan<char>(null, text, start, text.Length - start);
    }

    /// <summary>A string's chars from a start for a length; .NET names the start for either out of range.</summary>
    public static ReadOnlySpan<char> AsSpan(this string? text, int start, int length)
    {
        if (text == null) { if (start != 0 || length != 0) throw new ArgumentOutOfRangeException(nameof(start)); return default; }
        if ((uint)start > (uint)text.Length || (uint)length > (uint)(text.Length - start)) throw new ArgumentOutOfRangeException(nameof(start));
        return new ReadOnlySpan<char>(null, text, start, length);
    }

    public static Span<T> AsSpan<T>(this T[]? array) => new Span<T>(array);

    public static Span<T> AsSpan<T>(this T[]? array, int start) => new Span<T>(array, start, array == null ? 0 : array.Length - start);

    public static Span<T> AsSpan<T>(this T[]? array, int start, int length) => new Span<T>(array, start, length);

    public static bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other)
    {
        if (span.Length != other.Length) return false;
        for (int i = 0; i < span.Length; i++)
            if (!NativeCore.Equality.Same(span[i], other[i])) return false;
        return true;
    }

    public static bool SequenceEqual<T>(this Span<T> span, ReadOnlySpan<T> other) => SequenceEqual((ReadOnlySpan<T>)span, other);

    /// <summary>Equality of the elements by a comparer, .NET's default equality for null.</summary>
    public static bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other, System.Collections.Generic.IEqualityComparer<T>? comparer = null)
    {
        if (span.Length != other.Length) return false;
        for (int i = 0; i < span.Length; i++)
            if (!Same(span[i], other[i], comparer)) return false;
        return true;
    }

    public static bool SequenceEqual<T>(this Span<T> span, ReadOnlySpan<T> other, System.Collections.Generic.IEqualityComparer<T>? comparer = null) =>
        SequenceEqual((ReadOnlySpan<T>)span, other, comparer);

    public static bool StartsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) =>
        value.Length <= span.Length && SequenceEqual(span.Slice(0, value.Length), value);

    public static bool EndsWith<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) =>
        value.Length <= span.Length && SequenceEqual(span.Slice(span.Length - value.Length), value);

    public static int IndexOf<T>(this ReadOnlySpan<T> span, T value)
    {
        for (int i = 0; i < span.Length; i++)
            if (NativeCore.Equality.Same(span[i], value)) return i;
        return -1;
    }

    public static bool Contains<T>(this ReadOnlySpan<T> span, T value) => IndexOf(span, value) >= 0;

    // The searches System.Reflection.Metadata's source calls (TO-DO "M6: Binder: SRM's Spans"), items compared as .NET's default
    // equality compares them (NativeCore.Equality).
    public static int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1)
    {
        for (int i = 0; i < span.Length; i++)
            if (NativeCore.Equality.Same(span[i], value0) || NativeCore.Equality.Same(span[i], value1)) return i;
        return -1;
    }

    public static int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2)
    {
        for (int i = 0; i < span.Length; i++)
            if (NativeCore.Equality.Same(span[i], value0) || NativeCore.Equality.Same(span[i], value1) || NativeCore.Equality.Same(span[i], value2)) return i;
        return -1;
    }

    public static int IndexOfAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values)
    {
        for (int i = 0; i < span.Length; i++)
            if (values.IndexOf(span[i]) >= 0) return i;
        return -1;
    }

    public static int IndexOfAny<T>(this ReadOnlySpan<T> span, System.Buffers.SearchValues<T> values)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        for (int i = 0; i < span.Length; i++)
            if (values.Contains(span[i])) return i;
        return -1;
    }

    public static int LastIndexOf<T>(this ReadOnlySpan<T> span, T value)
    {
        for (int i = span.Length - 1; i >= 0; i--)
            if (NativeCore.Equality.Same(span[i], value)) return i;
        return -1;
    }

    public static int Count<T>(this ReadOnlySpan<T> span, T value)
    {
        int count = 0;
        for (int i = 0; i < span.Length; i++)
            if (NativeCore.Equality.Same(span[i], value)) count++;
        return count;
    }

    /// <summary>The first index of a run of items equal to value's, or -1; 0 for an empty value, as .NET's.</summary>
    public static int IndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value)
    {
        for (int i = 0; i + value.Length <= span.Length; i++)
            if (SequenceEqual(span.Slice(i, value.Length), value)) return i;
        return -1;
    }

    public static bool Contains(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) => IndexOf(span, value, comparisonType) >= 0;

    /// <summary>
    /// The first index of value as comparisonType has it (TO-DO "M6: Binder: Regular Expressions"): ordinally, or else as string's
    /// IndexOf of a comparison finds it (by culture, by the culture's collation; TO-DO "Native C#: CompareInfo's Searches and Sort Keys").
    /// </summary>
    public static int IndexOf(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) =>
        comparisonType == StringComparison.Ordinal ? IndexOf(span, value) : span.ToString().IndexOf(value.ToString(), comparisonType);

    public static int LastIndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value)
    {
        for (int i = span.Length - value.Length; i >= 0; i--)
            if (SequenceEqual(span.Slice(i, value.Length), value)) return i;
        return -1;
    }

    /// <summary>The first index of an item not among the values; -1 where all are.</summary>
    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values)
    {
        for (int i = 0; i < span.Length; i++)
            if (IndexOf(values, span[i]) < 0) return i;
        return -1;
    }

    public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value)
    {
        for (int i = 0; i < span.Length; i++)
            if (!System.Collections.Generic.EqualityComparer<T>.Default.Equals(span[i], value)) return i;
        return -1;
    }

    /// <summary>The first index of a char in [low, high], or not in it.</summary>
    public static int IndexOfAnyInRange(this ReadOnlySpan<char> span, char lowInclusive, char highInclusive)
    {
        for (int i = 0; i < span.Length; i++)
            if ((uint)(span[i] - lowInclusive) <= (uint)(highInclusive - lowInclusive)) return i;
        return -1;
    }

    public static int IndexOfAnyExceptInRange(this ReadOnlySpan<char> span, char lowInclusive, char highInclusive)
    {
        for (int i = 0; i < span.Length; i++)
            if ((uint)(span[i] - lowInclusive) > (uint)(highInclusive - lowInclusive)) return i;
        return -1;
    }

    /// <summary>How many items at the start of both are equal.</summary>
    public static int CommonPrefixLength<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other)
    {
        int length = Math.Min(span.Length, other.Length), i = 0;
        while (i < length && System.Collections.Generic.EqualityComparer<T>.Default.Equals(span[i], other[i])) i++;
        return i;
    }

    public static int CommonPrefixLength<T>(this Span<T> span, ReadOnlySpan<T> other) => CommonPrefixLength((ReadOnlySpan<T>)span, other);

    /// <summary>
    /// Whether two spans share memory, and where other starts in span's items: spans of one string or one array by
    /// their starts, of memory by their addresses; never spans of different things.
    /// </summary>
    public static unsafe bool Overlaps<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other, out int elementOffset)
    {
        elementOffset = 0;
        if (span.Length == 0 || other.Length == 0) return false;
        long offset;
        if (span.Text != null && (object)span.Text == (object?)other.Text || span.Array != null && span.Array == other.Array) offset = other.Start - span.Start;
        else if (span.Pointer != null && other.Pointer != null)
        {
            long bytes = (byte*)other.Pointer - (byte*)span.Pointer + (long)(other.Start - span.Start) * NativeCore.Intrinsics.SizeOf<T>();
            if (bytes % NativeCore.Intrinsics.SizeOf<T>() != 0) throw new ArgumentException("The span's items are not aligned with the other's.");
            offset = bytes / NativeCore.Intrinsics.SizeOf<T>();
        }
        else return false;
        if (offset >= span.Length || -offset >= other.Length) return false;
        elementOffset = (int)offset;
        return true;
    }

    /// <summary>The span without the white space at its start and end, as char.IsWhiteSpace tells it.</summary>
    public static ReadOnlySpan<char> Trim(this ReadOnlySpan<char> span) => TrimStart(TrimEnd(span));

    public static ReadOnlySpan<char> TrimStart(this ReadOnlySpan<char> span)
    {
        int start = 0;
        while (start < span.Length && char.IsWhiteSpace(span[start])) start++;
        return span.Slice(start);
    }

    public static ReadOnlySpan<char> TrimEnd(this ReadOnlySpan<char> span)
    {
        int end = span.Length;
        while (end > 0 && char.IsWhiteSpace(span[end - 1])) end--;
        return span.Slice(0, end);
    }

    /// <summary>
    /// The ranges of the source between separators, into destination, as .NET's: when there are more pieces than
    /// room, the last range holds the rest, separators included (but those that would only make empty pieces the
    /// options remove); the options remove empty pieces and trim them. How many ranges were written (SplitRanges).
    /// </summary>
    public static int Split(this ReadOnlySpan<char> source, Span<System.Range> destination, char separator, System.StringSplitOptions options = System.StringSplitOptions.None)
    {
        CheckSplitOptions(options);
        return SplitRanges(source, destination, 1, separator, default, default, options);
    }

    /// <summary>
    /// Equality ordinally (TO-DO "M6: Binder: Regular Expressions"), or else as string's Equals of a comparison has it (by culture,
    /// the culture's collation's Compare), with .NET's exception for a comparison that is none.
    /// </summary>
    public static bool Equals(this System.ReadOnlySpan<char> span, ReadOnlySpan<char> other, StringComparison comparisonType) =>
        comparisonType == StringComparison.Ordinal ? OrdinalEquals(span, other) : string.Equals(span.ToString(), other.ToString(), comparisonType);

    /// <summary>
    /// Whether two spans have the same units, compared as chars: SequenceEqual compares each pair by .NET's default equality,
    /// which natively costs a call and a box a unit, and Roslyn's string table compares each identifier lexed so (TO-DO
    /// "Self-Hosting: The C# Frontend's Lowering and the Core Natively at Speed").
    /// </summary>
    static bool OrdinalEquals(ReadOnlySpan<char> span, ReadOnlySpan<char> other)
    {
        if (span.Length != other.Length) return false;
        for (int i = 0; i < span.Length; i++)
            if (span[i] != other[i]) return false;
        return true;
    }

    public static bool StartsWith(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) =>
        comparisonType == StringComparison.Ordinal ? StartsWith(span, value) : span.ToString().StartsWith(value.ToString(), comparisonType);
}

/// <summary>
/// .NET's ISpanFormattable.TryFormat into the core's span (TO-DO "M6: Binder: The Primitive Types' Interfaces"): C# binds
/// a call with the core's span here, since .NET's takes .NET's span and C# tries extension methods when no instance
/// method applies. The value's text, as its IFormattable gives it, written if it fits; nothing written otherwise.
/// </summary>
public static class NativeCoreFormattableExtensions
{
    public static bool TryFormat<T>(this T value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
        where T : ISpanFormattable
    {
        var text = value.ToString(format.IsEmpty ? null : format.ToString(), provider);
        if (text.Length > destination.Length)
        {
            charsWritten = 0;
            return false;
        }
        for (int i = 0; i < text.Length; i++) destination[i] = text[i];
        charsWritten = text.Length;
        return true;
    }
}
