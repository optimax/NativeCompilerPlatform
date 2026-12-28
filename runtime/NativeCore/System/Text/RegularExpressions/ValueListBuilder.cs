// .NET's ValueListBuilder<T> as the regular expressions use it (TO-DO "M6: Binder: Regular Expressions"): a list over a span,
// which it outgrows into an array; .NET's rents the array from ArrayPool, which a native program need not, since
// nothing here keeps it longer than the builder.
#nullable enable

namespace System.Text.RegularExpressions
{
    using static global::NativeCoreMemoryExtensions;

    internal ref partial struct ValueListBuilder<T>
    {
        private Span<T> _span;
        private int _pos;

        public ValueListBuilder(Span<T> initialSpan)
        {
            _span = initialSpan;
            _pos = 0;
        }

        public int Length
        {
            get => _pos;
            set => _pos = value;
        }

        public ref T this[int index] => ref _span[index];

        public void Append(T item)
        {
            if (_pos >= _span.Length) Grow();
            _span[_pos++] = item;
        }

        public T Pop()
        {
            _pos--;
            return _span[_pos];
        }

        public ReadOnlySpan<T> AsSpan() => _span.Slice(0, _pos);

        public void Dispose() { }

        private void Grow()
        {
            var array = new T[_span.Length == 0 ? 4 : _span.Length * 2];
            _span.CopyTo(array);
            _span = array;
        }
    }
}
