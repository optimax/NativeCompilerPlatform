// System.Index and System.Range in the native core, under .NET's names: C#'s ^n and a..b. An index keeps .NET's
// encoding, a value from the start or the complement of a value from the end. NativeCore.Slicing gives strings and
// arrays C#'s implicit Index indexers, and both their Range indexers, which the frontend calls. C# slices an array with
// RuntimeHelpers.GetSubArray, which takes .NET's Range, not this one: the frontend lets that error (CS0656) pass and slices
// the array by Slicing.SubArray (TO-DO "Native C#: Slicing Arrays"), so .NET's RuntimeHelpers stays the program's.
#nullable enable

namespace System
{
    public readonly struct Index
    {
        readonly int _value;

        public Index(int value, bool fromEnd = false)
        {
            if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
            _value = fromEnd ? ~value : value;
        }

        public static Index Start => FromStart(0);
        public static Index End => FromEnd(0);

        public static Index FromStart(int value) => new Index(value, false);
        public static Index FromEnd(int value) => new Index(value, true);

        public int Value => _value < 0 ? ~_value : _value;
        public bool IsFromEnd => _value < 0;

        /// <summary>The offset from the start of a sequence of the length: from the end, length minus the value.</summary>
        public int GetOffset(int length) => _value < 0 ? length + _value + 1 : _value;

        public static implicit operator Index(int value) => FromStart(value);

        public bool Equals(Index other) => _value == other._value;

        public override bool Equals(object? value) => value is Index other && _value == other._value;

        public override int GetHashCode() => _value;

        public override string ToString() => IsFromEnd ? "^" + Value.ToString() : Value.ToString();
    }

    public readonly struct Range
    {
        public Index Start { get; }
        public Index End { get; }

        public Range(Index start, Index end)
        {
            Start = start;
            End = end;
        }

        public static Range StartAt(Index start) => new Range(start, Index.End);
        public static Range EndAt(Index end) => new Range(Index.Start, end);
        public static Range All => new Range(Index.Start, Index.End);

        /// <summary>The offset and length of the range in a sequence of the length; outside it, ArgumentOutOfRangeException.</summary>
        public (int Offset, int Length) GetOffsetAndLength(int length)
        {
            int start = Start.GetOffset(length);
            int end = End.GetOffset(length);
            if ((uint)end > (uint)length || (uint)start > (uint)end) throw new ArgumentOutOfRangeException("length");
            return (start, end - start);
        }

        public bool Equals(Range other) => other.Start.Equals(Start) && other.End.Equals(End);

        public override bool Equals(object? value) => value is Range other && other.Start.Equals(Start) && other.End.Equals(End);

        public override int GetHashCode() => Start.GetHashCode() * 31 + End.GetHashCode();

        public override string ToString() => Start.ToString() + ".." + End.ToString();
    }
}

namespace NativeCore
{
    /// <summary>C#'s implicit Index indexers of strings and arrays, and their Range indexers, as Roslyn binds them.</summary>
    static class Slicing
    {
        /// <summary>a..b, with Index.Start or Index.End where an operand is left out.</summary>
        public static System.Range Between(System.Index start, System.Index end) => new System.Range(start, end);

        /// <summary>The start of a range in a sequence of the length, for a type's Slice.</summary>
        public static int RangeStart(System.Range range, int length) => range.GetOffsetAndLength(length).Offset;

        /// <summary>The length of a range in a sequence of the length, for a type's Slice.</summary>
        public static int RangeLength(System.Range range, int length) => range.GetOffsetAndLength(length).Length;

        /// <summary>The offset an index gives in a sequence of the length.</summary>
        public static int Offset(System.Index index, int length) => index.GetOffset(length);

        /// <summary>text[range]: Substring of the range's offset and length.</summary>
        public static string Slice(string text, System.Range range)
        {
            var (offset, length) = range.GetOffsetAndLength(text.Length);
            return text.Substring(offset, length);
        }

        /// <summary>
        /// array[range], as .NET's RuntimeHelpers.GetSubArray makes it: a new array of the range's elements, the empty array of
        /// the type where it has none; ArgumentNullException for a null array, ArgumentOutOfRangeException for a range outside it.
        /// </summary>
        public static T[] SubArray<T>(T[] array, System.Range range)
        {
            if (array == null) throw new System.ArgumentNullException("array");
            var (offset, length) = range.GetOffsetAndLength(array.Length);
            if (length == 0) return System.Array.Empty<T>();
            var result = new T[length];
            System.Array.Copy(array, offset, result, 0, length);
            return result;
        }

    }
}
