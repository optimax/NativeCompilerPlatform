// The native core's System.Text.StringBuilder (M3): .NET's behavior over one growing char array, of which ToString
// copies the used part (HNIR StringOf). .NET's builder is a list of chunks; this one is a single array that grows as
// .NET's chunks add capacity while a builder stays under .NET's chunk size (8,000 characters): to the larger of the
// length needed and twice the capacity. A maximum capacity is checked where .NET checks it.
#nullable enable
namespace System.Text
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;

    public sealed class StringBuilder
    {
        const int DefaultCapacity = 16;
        char[] _chars;
        int _length;
        int _maxCapacity;

        public StringBuilder()
        {
            _chars = new char[DefaultCapacity];
            _maxCapacity = int.MaxValue;
        }

        public StringBuilder(int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity), "'capacity' must be greater than zero.");
            _chars = new char[capacity == 0 ? DefaultCapacity : capacity];
            _maxCapacity = int.MaxValue;
        }

        public StringBuilder(int capacity, int maxCapacity)
        {
            if (capacity > maxCapacity) throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity exceeds maximum capacity.");
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCapacity, nameof(maxCapacity));
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            if (capacity == 0) capacity = DefaultCapacity < maxCapacity ? DefaultCapacity : maxCapacity;
            _chars = new char[capacity];
            _maxCapacity = maxCapacity;
        }

        public StringBuilder(string? value) : this(value, DefaultCapacity) { }

        public StringBuilder(string? value, int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            value ??= "";
            if (capacity == 0) capacity = DefaultCapacity;
            _chars = new char[capacity > value.Length ? capacity : value.Length];
            _maxCapacity = int.MaxValue;
            for (int i = 0; i < value.Length; i++) _chars[i] = value[i];
            _length = value.Length;
        }

        public StringBuilder(string? value, int startIndex, int length, int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            ArgumentOutOfRangeException.ThrowIfNegative(startIndex, nameof(startIndex));
            value ??= "";
            if (startIndex > value.Length - length) throw new ArgumentOutOfRangeException(nameof(length), "Index and length must refer to a location within the string.");
            if (capacity == 0) capacity = DefaultCapacity;
            _chars = new char[capacity > length ? capacity : length];
            _maxCapacity = int.MaxValue;
            for (int i = 0; i < length; i++) _chars[i] = value[startIndex + i];
            _length = length;
        }

        public int MaxCapacity => _maxCapacity;

        public int Length
        {
            get => _length;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Length cannot be less than zero.");
                if (value > _maxCapacity) throw new ArgumentOutOfRangeException(nameof(value), "capacity was less than the current size.");
                Reserve(value);
                // A longer builder is padded with '\0', as .NET pads it.
                for (int i = _length; i < value; i++) _chars[i] = '\0';
                _length = value;
            }
        }

        public int Capacity
        {
            get => _chars.Length;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value, nameof(value));
                if (value > _maxCapacity) throw new ArgumentOutOfRangeException(nameof(value), "Capacity exceeds maximum capacity.");
                if (value < _length) throw new ArgumentOutOfRangeException(nameof(value), "capacity was less than the current size.");
                if (value == _chars.Length) return;
                var chars = new char[value];
                for (int i = 0; i < _length; i++) chars[i] = _chars[i];
                _chars = chars;
            }
        }

        /// <summary>The capacity made at least capacity, as .NET's; the capacity then.</summary>
        public int EnsureCapacity(int capacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(capacity, nameof(capacity));
            if (Capacity < capacity) Capacity = capacity;
            return Capacity;
        }

        public char this[int index]
        {
            get
            {
                if (index < 0 || index >= _length) throw new IndexOutOfRangeException();
                return _chars[index];
            }
            set
            {
                if (index < 0 || index >= _length) throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
                _chars[index] = value;
            }
        }

        /// <summary>Room for count chars in all, at least doubling the array when it grows.</summary>
        void Reserve(int count)
        {
            if (count <= _chars.Length) return;
            var size = _chars.Length * 2;
            if (size < count) size = count;
            var chars = new char[size];
            for (int i = 0; i < _length; i++) chars[i] = _chars[i];
            _chars = chars;
        }

        /// <summary>Room for count more chars appended: beyond the capacity, .NET's check of the maximum first.</summary>
        void Appending(int count)
        {
            if (count <= _chars.Length - _length) return;
            int length = _length + count;
            if (length > _maxCapacity || length < count) throw new ArgumentOutOfRangeException("valueCount", "The length cannot be greater than the capacity.");
            Reserve(length);
        }

        /// <summary>Room for count more chars inserted, as .NET's MakeRoom checks the maximum.</summary>
        void Inserting(int count)
        {
            int length = _length + count;
            if (length > _maxCapacity || length < count) throw new ArgumentOutOfRangeException("requiredLength", "capacity was less than the current size.");
            Reserve(length);
        }

        public StringBuilder Append(char value)
        {
            if (_length == _chars.Length)
            {
                if (_length + 1 > _maxCapacity) throw new ArgumentOutOfRangeException("requiredLength", "capacity was less than the current size.");
                Reserve(_length + 1);
            }
            _chars[_length] = value;
            _length++;
            return this;
        }

        public StringBuilder Append(char value, int repeatCount)
        {
            if (repeatCount < 0) throw new ArgumentOutOfRangeException(nameof(repeatCount), "Count cannot be less than zero.");
            if (repeatCount == 0) return this;
            int length = _length + repeatCount;
            if (length > _maxCapacity || length < repeatCount) throw new ArgumentOutOfRangeException(nameof(repeatCount), "The length cannot be greater than the capacity.");
            Reserve(length);
            for (int i = 0; i < repeatCount; i++) _chars[_length + i] = value;
            _length = length;
            return this;
        }

        public StringBuilder Append(string? value)
        {
            if (value != null) Append(value, 0, value.Length);
            return this;
        }

        public StringBuilder Append(string? value, int startIndex, int count)
        {
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than the size of the collection.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be less than zero.");
            if (value == null)
            {
                if (startIndex == 0 && count == 0) return this;
                throw new ArgumentNullException(nameof(value));
            }
            if (startIndex > value.Length - count) throw new ArgumentOutOfRangeException(nameof(value), "Index and count must refer to a location within the string.");
            Appending(count);
            for (int i = 0; i < count; i++) _chars[_length + i] = value[startIndex + i];
            _length += count;
            return this;
        }

        public StringBuilder Append(char[]? value)
        {
            if (value != null) Append(value, 0, value.Length);
            return this;
        }

        public StringBuilder Append(char[]? value, int startIndex, int charCount)
        {
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex), "Value must be positive.");
            if (charCount < 0) throw new ArgumentOutOfRangeException(nameof(charCount), "Value must be positive.");
            if (value == null)
            {
                if (startIndex == 0 && charCount == 0) return this;
                throw new ArgumentNullException(nameof(value));
            }
            if (charCount > value.Length - startIndex) throw new ArgumentOutOfRangeException(nameof(charCount), "Index and count must refer to a location within the buffer.");
            Appending(charCount);
            for (int i = 0; i < charCount; i++) _chars[_length + i] = value[startIndex + i];
            _length += charCount;
            return this;
        }

        public StringBuilder Append(StringBuilder? value)
        {
            if (value == null) return this;
            var count = value._length;
            Appending(count);
            for (int i = 0; i < count; i++) _chars[_length + i] = value._chars[i];
            _length += count;
            return this;
        }

        public StringBuilder Append(StringBuilder? value, int startIndex, int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(startIndex, nameof(startIndex));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if (value == null)
            {
                if (startIndex == 0 && count == 0) return this;
                throw new ArgumentNullException(nameof(value));
            }
            if (count == 0) return this;
            if (count > value._length - startIndex) throw new ArgumentOutOfRangeException(nameof(startIndex), LessOrEqual);
            Appending(count);
            for (int i = 0; i < count; i++) _chars[_length + i] = value._chars[startIndex + i];
            _length += count;
            return this;
        }

        public StringBuilder Append(bool value) => Append(value ? "True" : "False");
        // An integer as its ToString writes it, a negative one with the current culture's negative sign, as .NET's (TO-DO "Native
        // C#: Cultures"): its text written into the array, without a string (AppendInteger).
        public StringBuilder Append(int value) => AppendSigned(value);
        public StringBuilder Append(long value) => AppendSigned(value);
        public StringBuilder Append(uint value) => AppendInteger(value, null);
        public StringBuilder Append(ulong value) => AppendInteger(value, null);
        public StringBuilder Append(short value) => AppendSigned(value);
        public StringBuilder Append(ushort value) => AppendInteger(value, null);
        public StringBuilder Append(byte value) => AppendInteger(value, null);
        public StringBuilder Append(sbyte value) => AppendSigned(value);
        public StringBuilder Append(double value) => Append(value.ToString());
        public StringBuilder Append(float value) => Append(value.ToString());
        public StringBuilder Append(decimal value) => Append(value.ToString());
        public StringBuilder Append(ReadOnlyMemory<char> value) => Append(value.Span);

        /// <summary>An object's ToString, as .NET appends it; nothing for null.</summary>
        public StringBuilder Append(object? value) => value == null ? this : Append(value.ToString());

        public StringBuilder Append(ReadOnlySpan<char> value)
        {
            Appending(value.Length);
            for (int i = 0; i < value.Length; i++) _chars[_length + i] = value[i];
            _length += value.Length;
            return this;
        }

        /// <summary>A signed integer appended as NativeCore.Number.Text writes it: after the current culture's negative sign when negative.</summary>
        StringBuilder AppendSigned(long value)
        {
            if (value >= 0) return AppendInteger((ulong)value, null);
            // -long.MinValue does not fit a long, so the magnitude is taken as an unsigned value.
            return AppendInteger(unchecked((ulong)(-(value + 1)) + 1), NativeCore.NativeNumberFormatInfo.Current.NegativeSign);
        }

        /// <summary>
        /// An integer's text appended as Append of the string would append it, written into the array without the string: the sign
        /// given, if any, then the magnitude's decimal digits (TO-DO "Native C#: StringBuilder.Append of a Number Without a String Per Number").
        /// </summary>
        StringBuilder AppendInteger(ulong magnitude, string? sign)
        {
            int digits = NativeCore.Number.DigitCount(magnitude);
            int count = sign == null ? digits : sign.Length + digits;
            Appending(count);
            WriteInteger(_length, magnitude, digits, sign);
            _length += count;
            return this;
        }

        /// <summary>A signed integer inserted as NativeCore.Number.Text writes it (InsertInteger).</summary>
        StringBuilder InsertSigned(int index, long value)
        {
            if (value >= 0) return InsertInteger(index, (ulong)value, null);
            return InsertInteger(index, unchecked((ulong)(-(value + 1)) + 1), NativeCore.NativeNumberFormatInfo.Current.NegativeSign);
        }

        /// <summary>
        /// An integer's text inserted as Insert of the string with a count of 1 inserts it, .NET's OutOfMemoryException beyond the
        /// maximum capacity included, written into the array without the string.
        /// </summary>
        StringBuilder InsertInteger(int index, ulong magnitude, string? sign)
        {
            CheckInsert(index);
            int digits = NativeCore.Number.DigitCount(magnitude);
            int count = sign == null ? digits : sign.Length + digits;
            if (count > _maxCapacity - _length) throw new OutOfMemoryException();
            Inserting(count);
            for (int i = _length - 1; i >= index; i--) _chars[i + count] = _chars[i];
            WriteInteger(index, magnitude, digits, sign);
            _length += count;
            return this;
        }

        /// <summary>The sign, if any, at index, then the magnitude's digits (their count given) after it, in room made for them.</summary>
        void WriteInteger(int index, ulong magnitude, int digits, string? sign)
        {
            if (sign != null)
            {
                for (int i = 0; i < sign.Length; i++) _chars[index + i] = sign[i];
                index += sign.Length;
            }
            NativeCore.Number.WriteDigits(magnitude, _chars, index + digits);
        }

        // $"..." appended: the handler has appended each part already (the frontend appends them; TO-DO "Native C#: StringBuilder's Missing Members").
        public StringBuilder Append([InterpolatedStringHandlerArgument("")] ref AppendInterpolatedStringHandler handler) => this;
        public StringBuilder Append(IFormatProvider? provider, [InterpolatedStringHandlerArgument("", "provider")] ref AppendInterpolatedStringHandler handler) => this;

        public StringBuilder AppendLine() => Append("\r\n");
        public StringBuilder AppendLine(string? value) => Append(value).Append("\r\n");
        public StringBuilder AppendLine([InterpolatedStringHandlerArgument("")] ref AppendInterpolatedStringHandler handler) => AppendLine();
        public StringBuilder AppendLine(IFormatProvider? provider, [InterpolatedStringHandlerArgument("", "provider")] ref AppendInterpolatedStringHandler handler) => AppendLine();

        // The format's items filled as string.Format fills them (NativeCore.Formatting), then appended (TO-DO "M6: Binder: StringBuilder and Numbers").
        public StringBuilder AppendFormat(string format, object? arg0) => Append(NativeCore.Formatting.Composite(format, new object?[] { arg0 }));
        public StringBuilder AppendFormat(string format, object? arg0, object? arg1) => Append(NativeCore.Formatting.Composite(format, new object?[] { arg0, arg1 }));
        public StringBuilder AppendFormat(string format, object? arg0, object? arg1, object? arg2) =>
            Append(NativeCore.Formatting.Composite(format, new object?[] { arg0, arg1, arg2 }));
        public StringBuilder AppendFormat(string format, params object?[] args) => Append(NativeCore.Formatting.Composite(format, args));
        public StringBuilder AppendFormat(string format, params ReadOnlySpan<object?> args) => Append(NativeCore.Formatting.Composite(format, args.ToArray()));
        public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0) => Append(NativeCore.Formatting.Composite(provider, format, new object?[] { arg0 }));
        public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0, object? arg1) =>
            Append(NativeCore.Formatting.Composite(provider, format, new object?[] { arg0, arg1 }));
        public StringBuilder AppendFormat(IFormatProvider? provider, string format, object? arg0, object? arg1, object? arg2) =>
            Append(NativeCore.Formatting.Composite(provider, format, new object?[] { arg0, arg1, arg2 }));
        public StringBuilder AppendFormat(IFormatProvider? provider, string format, params object?[] args) => Append(NativeCore.Formatting.Composite(provider, format, args));
        public StringBuilder AppendFormat(IFormatProvider? provider, string format, params ReadOnlySpan<object?> args) => Append(NativeCore.Formatting.Composite(provider, format, args.ToArray()));

        // A CompositeFormat's items, as string.Format fills them with one: too few arguments throw before anything is appended.
        public StringBuilder AppendFormat(IFormatProvider? provider, CompositeFormat format, params object?[] args) => Append(Composite(format, args));
        public StringBuilder AppendFormat(IFormatProvider? provider, CompositeFormat format, params ReadOnlySpan<object?> args) => Append(Composite(format, args.ToArray()));
        public StringBuilder AppendFormat<TArg0>(IFormatProvider? provider, CompositeFormat format, TArg0 arg0) => Append(Composite(format, new object?[] { arg0 }));
        public StringBuilder AppendFormat<TArg0, TArg1>(IFormatProvider? provider, CompositeFormat format, TArg0 arg0, TArg1 arg1) =>
            Append(Composite(format, new object?[] { arg0, arg1 }));
        public StringBuilder AppendFormat<TArg0, TArg1, TArg2>(IFormatProvider? provider, CompositeFormat format, TArg0 arg0, TArg1 arg1, TArg2 arg2) =>
            Append(Composite(format, new object?[] { arg0, arg1, arg2 }));

        static string Composite(CompositeFormat format, object?[] args)
        {
            if (format == null) throw new ArgumentNullException(nameof(format));
            if (args == null) throw new ArgumentNullException(nameof(args));
            var composite = NativeCore.NativeCompositeFormat.Of(format);
            if (args.Length < composite.MinimumArgumentCount) throw new FormatException("Index (zero based) must be greater than or equal to zero and less than the size of the argument list.");
            return NativeCore.Formatting.Composite(composite.Format, args);
        }

        // The values joined by the separator, each as its ToString writes it and nothing for null (TO-DO "Native C#: StringBuilder's Missing Members").
        public StringBuilder AppendJoin(string? separator, params object?[] values) => JoinObjects(separator ?? "", values);
        public StringBuilder AppendJoin(string? separator, params string?[] values) => JoinStrings(separator ?? "", values);
        public StringBuilder AppendJoin(string? separator, params ReadOnlySpan<object?> values) => JoinObjects(separator ?? "", values.ToArray());
        public StringBuilder AppendJoin(string? separator, params ReadOnlySpan<string?> values) => JoinStrings(separator ?? "", values.ToArray());
        public StringBuilder AppendJoin<T>(string? separator, IEnumerable<T> values) => JoinValues(separator ?? "", values);
        public StringBuilder AppendJoin(char separator, params object?[] values) => JoinObjects(new string(separator, 1), values);
        public StringBuilder AppendJoin(char separator, params string?[] values) => JoinStrings(new string(separator, 1), values);
        public StringBuilder AppendJoin(char separator, params ReadOnlySpan<object?> values) => JoinObjects(new string(separator, 1), values.ToArray());
        public StringBuilder AppendJoin(char separator, params ReadOnlySpan<string?> values) => JoinStrings(new string(separator, 1), values.ToArray());
        public StringBuilder AppendJoin<T>(char separator, IEnumerable<T> values) => JoinValues(new string(separator, 1), values);

        StringBuilder JoinObjects(string separator, object?[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) Append(separator);
                var value = values[i];
                if (value != null) Append(NativeCore.Formatting.Hole(value, 0, null));
            }
            return this;
        }

        StringBuilder JoinStrings(string separator, string?[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) Append(separator);
                Append(values[i]);
            }
            return this;
        }

        StringBuilder JoinValues<T>(string separator, IEnumerable<T> values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            using (var e = values.GetEnumerator())
            {
                if (!e.MoveNext()) return this;
                var value = e.Current;
                if (value != null) Append(NativeCore.Formatting.Hole(value, 0, null));
                while (e.MoveNext())
                {
                    Append(separator);
                    value = e.Current;
                    if (value != null) Append(NativeCore.Formatting.Hole(value, 0, null));
                }
            }
            return this;
        }

        /// <summary>Each oldChar in the range made newChar (TO-DO "M6: Binder: StringBuilder and Numbers").</summary>
        public StringBuilder Replace(char oldChar, char newChar) => Replace(oldChar, newChar, 0, _length);

        public StringBuilder Replace(char oldChar, char newChar, int startIndex, int count)
        {
            CheckRange(startIndex, count);
            for (int i = startIndex; i < startIndex + count; i++)
                if (_chars[i] == oldChar) _chars[i] = newChar;
            return this;
        }

        public StringBuilder Replace(string oldValue, string? newValue) => Replace(oldValue, newValue, 0, _length);

        public StringBuilder Replace(string oldValue, string? newValue, int startIndex, int count)
        {
            if (oldValue == null) throw new ArgumentNullException(nameof(oldValue));
            if (oldValue.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(oldValue));
            return Replace(NativeCoreMemoryExtensions.AsSpan(oldValue), NativeCoreMemoryExtensions.AsSpan(newValue ?? ""), startIndex, count);
        }

        public StringBuilder Replace(ReadOnlySpan<char> oldValue, ReadOnlySpan<char> newValue) => Replace(oldValue, newValue, 0, _length);

        /// <summary>Each oldValue that starts in the range and ends in it, from the left and not overlapping, made newValue.</summary>
        public StringBuilder Replace(ReadOnlySpan<char> oldValue, ReadOnlySpan<char> newValue, int startIndex, int count)
        {
            if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException(nameof(startIndex), LessOrEqual);
            if (count < 0 || startIndex > _length - count) throw new ArgumentOutOfRangeException(nameof(count), LessOrEqual);
            if (oldValue.Length == 0) throw new ArgumentException("Span may not be empty.", nameof(oldValue));
            int end = startIndex + count, matches = 0;
            for (int i = startIndex; i <= end - oldValue.Length;)
                if (Matches(i, oldValue))
                {
                    matches++;
                    i += oldValue.Length;
                }
                else i++;
            if (matches == 0) return this;
            int length = _length + matches * (newValue.Length - oldValue.Length);
            if (length > _length) Inserting(length - _length);
            var chars = new char[length > _chars.Length ? length : _chars.Length];
            int to = 0;
            for (int i = 0; i < startIndex; i++) chars[to++] = _chars[i];
            for (int i = startIndex; i < end;)
                if (i <= end - oldValue.Length && Matches(i, oldValue))
                {
                    for (int j = 0; j < newValue.Length; j++) chars[to++] = newValue[j];
                    i += oldValue.Length;
                }
                else chars[to++] = _chars[i++];
            for (int i = end; i < _length; i++) chars[to++] = _chars[i];
            _chars = chars;
            _length = length;
            return this;
        }

        bool Matches(int index, ReadOnlySpan<char> value)
        {
            for (int j = 0; j < value.Length; j++)
                if (_chars[index + j] != value[j]) return false;
            return true;
        }

        /// <summary>A range of the builder, as .NET's Replace checks it.</summary>
        void CheckRange(int startIndex, int count)
        {
            if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException(nameof(startIndex), "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
            if (count < 0 || startIndex > _length - count) throw new ArgumentOutOfRangeException(nameof(count), "Index was out of range. Must be non-negative and less than the size of the collection.");
        }

        /// <summary>An index where text may go, as .NET's Insert checks it.</summary>
        void CheckInsert(int index)
        {
            if ((uint)index > (uint)_length) throw new ArgumentOutOfRangeException(nameof(index), LessOrEqual);
        }

        const string LessOrEqual = "Index was out of range. Must be non-negative and less than or equal to the size of the collection.";

        /// <summary>count chars of a span at index, the rest moved up.</summary>
        StringBuilder InsertChars(int index, ReadOnlySpan<char> value)
        {
            CheckInsert(index);
            if (value.Length == 0) return this;
            var count = value.Length;
            Inserting(count);
            for (int i = _length - 1; i >= index; i--) _chars[i + count] = _chars[i];
            for (int i = 0; i < count; i++) _chars[index + i] = value[i];
            _length += count;
            return this;
        }

        public StringBuilder Insert(int index, string? value)
        {
            CheckInsert(index);
            return value == null ? this : InsertChars(index, NativeCoreMemoryExtensions.AsSpan(value));
        }

        public StringBuilder Insert(int index, string? value, int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            CheckInsert(index);
            if (value == null || value.Length == 0 || count == 0) return this;
            long inserting = (long)value.Length * count;
            if (inserting > _maxCapacity - _length) throw new OutOfMemoryException();
            if (count == 1) return InsertChars(index, NativeCoreMemoryExtensions.AsSpan(value));
            var chars = new char[(int)inserting];
            for (int i = 0; i < count; i++)
                for (int j = 0; j < value.Length; j++) chars[i * value.Length + j] = value[j];
            return InsertChars(index, new ReadOnlySpan<char>(chars));
        }

        public StringBuilder Insert(int index, char value)
        {
            CheckInsert(index);
            Inserting(1);
            for (int i = _length - 1; i >= index; i--) _chars[i + 1] = _chars[i];
            _chars[index] = value;
            _length++;
            return this;
        }

        public StringBuilder Insert(int index, char[]? value)
        {
            CheckInsert(index);
            return value == null ? this : InsertChars(index, new ReadOnlySpan<char>(value));
        }

        public StringBuilder Insert(int index, char[]? value, int startIndex, int charCount)
        {
            CheckInsert(index);
            if (value == null)
            {
                if (startIndex == 0 && charCount == 0) return this;
                throw new ArgumentNullException(nameof(value));
            }
            ArgumentOutOfRangeException.ThrowIfNegative(startIndex, nameof(startIndex));
            ArgumentOutOfRangeException.ThrowIfNegative(charCount, nameof(charCount));
            if (startIndex > value.Length - charCount) throw new ArgumentOutOfRangeException(nameof(startIndex), LessOrEqual);
            return InsertChars(index, new ReadOnlySpan<char>(value, startIndex, charCount));
        }

        public StringBuilder Insert(int index, ReadOnlySpan<char> value) => InsertChars(index, value);
        public StringBuilder Insert(int index, bool value) => Insert(index, value ? "True" : "False", 1);
        // An integer as its ToString writes it, without a string (InsertInteger).
        public StringBuilder Insert(int index, byte value) => InsertInteger(index, value, null);
        public StringBuilder Insert(int index, sbyte value) => InsertSigned(index, value);
        public StringBuilder Insert(int index, short value) => InsertSigned(index, value);
        public StringBuilder Insert(int index, ushort value) => InsertInteger(index, value, null);
        public StringBuilder Insert(int index, int value) => InsertSigned(index, value);
        public StringBuilder Insert(int index, uint value) => InsertInteger(index, value, null);
        public StringBuilder Insert(int index, long value) => InsertSigned(index, value);
        public StringBuilder Insert(int index, ulong value) => InsertInteger(index, value, null);
        public StringBuilder Insert(int index, float value) => Insert(index, value.ToString(), 1);
        public StringBuilder Insert(int index, double value) => Insert(index, value.ToString(), 1);
        public StringBuilder Insert(int index, decimal value) => Insert(index, value.ToString(), 1);
        public StringBuilder Insert(int index, object? value) => value == null ? this : Insert(index, value.ToString(), 1);

        public StringBuilder Remove(int startIndex, int length)
        {
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Length cannot be less than zero.");
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex), "StartIndex cannot be less than zero.");
            if (length > _length - startIndex) throw new ArgumentOutOfRangeException(nameof(length), "Index was out of range. Must be non-negative and less than the size of the collection.");
            for (int i = startIndex; i + length < _length; i++) _chars[i] = _chars[i + length];
            _length -= length;
            return this;
        }

        public StringBuilder Clear()
        {
            _length = 0;
            return this;
        }

        /// <summary>count chars from sourceIndex copied into an array at destinationIndex, as .NET checks them.</summary>
        public void CopyTo(int sourceIndex, char[] destination, int destinationIndex, int count)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            ArgumentOutOfRangeException.ThrowIfNegative(destinationIndex, nameof(destinationIndex));
            if (destinationIndex > destination.Length - count) throw new ArgumentException("Either offset did not refer to a position in the string, or there is an insufficient length of destination character array.");
            CopyTo(sourceIndex, new Span<char>(destination, destinationIndex, destination.Length - destinationIndex), count);
        }

        public void CopyTo(int sourceIndex, Span<char> destination, int count)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if ((uint)sourceIndex > (uint)_length) throw new ArgumentOutOfRangeException(nameof(sourceIndex), LessOrEqual);
            if (sourceIndex > _length - count) throw new ArgumentException("Source string was not long enough. Check sourceIndex and count.");
            if (count > destination.Length) throw new ArgumentException("Destination is too short.", nameof(destination));
            for (int i = 0; i < count; i++) destination[i] = _chars[sourceIndex + i];
        }

        /// <summary>Whether another builder has the same characters (not its capacity, since .NET Core 3.0).</summary>
        public bool Equals(StringBuilder? sb)
        {
            if (sb == null || sb._length != _length) return false;
            for (int i = 0; i < _length; i++)
                if (sb._chars[i] != _chars[i]) return false;
            return true;
        }

        public bool Equals(ReadOnlySpan<char> span)
        {
            if (span.Length != _length) return false;
            for (int i = 0; i < _length; i++)
                if (span[i] != _chars[i]) return false;
            return true;
        }

        public override string ToString() => NativeCore.Intrinsics.StringOf(_chars, 0, _length);

        public string ToString(int startIndex, int length)
        {
            if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex), "StartIndex cannot be less than zero.");
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), "Length cannot be less than zero.");
            if (startIndex > _length - length) throw new ArgumentOutOfRangeException(nameof(length), "Index and length must refer to a location within the string.");
            return NativeCore.Intrinsics.StringOf(_chars, startIndex, length);
        }

        public ChunkEnumerator GetChunks() => new ChunkEnumerator(this);

        /// <summary>The chunks of a builder, as memory over its characters: one chunk, its one array's used part.</summary>
        public struct ChunkEnumerator
        {
            readonly StringBuilder _builder;
            bool _started;

            internal ChunkEnumerator(StringBuilder builder)
            {
                _builder = builder;
                _started = false;
            }

            public ChunkEnumerator GetEnumerator() => this;

            /// <summary>The one chunk, once, empty for an empty builder, as .NET's first chunk is.</summary>
            public bool MoveNext()
            {
                if (_started) return false;
                _started = true;
                return true;
            }

            public ReadOnlyMemory<char> Current => new ReadOnlyMemory<char>(_builder._chars, 0, _builder._length);
        }

        /// <summary>
        /// .NET's handler of $"..." appended to a builder: each part appended as it comes, a hole as an interpolated string
        /// writes it (NativeCore.Formatting.Hole). The frontend appends the parts of a $"..." passed to Append or AppendLine
        /// itself; a handler made by the program appends through these.
        /// </summary>
        [InterpolatedStringHandler]
        public struct AppendInterpolatedStringHandler
        {
            readonly StringBuilder _builder;

            public AppendInterpolatedStringHandler(int literalLength, int formattedCount, StringBuilder stringBuilder) { _builder = stringBuilder; }

            public AppendInterpolatedStringHandler(int literalLength, int formattedCount, StringBuilder stringBuilder, IFormatProvider? provider) { _builder = stringBuilder; }

            public void AppendLiteral(string value) => _builder.Append(value);

            public void AppendFormatted<T>(T value) => _builder.Append(NativeCore.Formatting.Hole(value, 0, null));

            public void AppendFormatted<T>(T value, int alignment) => _builder.Append(NativeCore.Formatting.Hole(value, alignment, null));

            public void AppendFormatted<T>(T value, string? format) => _builder.Append(NativeCore.Formatting.Hole(value, 0, format));

            public void AppendFormatted<T>(T value, int alignment, string? format) => _builder.Append(NativeCore.Formatting.Hole(value, alignment, format));

            public void AppendFormatted(ReadOnlySpan<char> value) => _builder.Append(value);

            public void AppendFormatted(ReadOnlySpan<char> value, int alignment = 0, string? format = null) => _builder.Append(NativeCore.Formatting.Hole(value.ToString(), alignment, null));

            public void AppendFormatted(string? value) => _builder.Append(value);

            public void AppendFormatted(string? value, int alignment = 0, string? format = null) => _builder.Append(NativeCore.Formatting.Hole(value, alignment, null));

            public void AppendFormatted(object? value, int alignment = 0, string? format = null) => _builder.Append(NativeCore.Formatting.Hole(value, alignment, format));
        }
    }
}
