// The native core's System.IO.TextWriter and StringWriter (M3): what programs write text through, as .NET's: every
// write comes down to Write(char), which a writer overrides, and the others may be overridden for speed. A string
// writer's encoding is UTF-16 without a byte order mark, as .NET's; numbers and other formattable values are written with
// the writer's format provider, the current culture's where it has none, as .NET's (TO-DO "Native C#: Cultures").
#nullable enable

namespace System.IO
{
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    public abstract class TextWriter : IDisposable
    {
        static TextWriter? s_null;

        /// <summary>A writer with no backing store that drops everything written to it, as .NET's TextWriter.Null; made when first read.</summary>
        public static TextWriter Null
        {
            get
            {
                if (s_null == null) { long outside = NativeCore.Lasting.Begin(); s_null = new NullTextWriter(); NativeCore.Lasting.End(outside); }
                return s_null;
            }
        }

        /// <summary>A thread-safe wrapper around the given writer, as .NET's TextWriter.Synchronized.</summary>
        public static TextWriter Synchronized(TextWriter writer)
        {
            if (writer == null) throw new ArgumentNullException(nameof(writer));
            return writer is SyncTextWriter ? writer : new SyncTextWriter(writer);
        }

        sealed class NullTextWriter : TextWriter
        {
            internal NullTextWriter() : base(System.Globalization.CultureInfo.InvariantCulture) { }
            public override Encoding Encoding => Encoding.Unicode;
            public override void Write(char value) { }
            public override void Write(char[]? buffer) { }
            public override void Write(char[] buffer, int index, int count) { }
            public override void Write(string? value) { }
            public override void Write(bool value) { }
            public override void Write(int value) { }
            public override void Write(long value) { }
            public override void Write(object? value) { }
            public override void Write(string format, params object?[] arg) { }
            public override void Write(string format, params ReadOnlySpan<object?> arg) { }
            public override void Write(ReadOnlySpan<char> buffer) { }
            public override void WriteLine() { }
            public override void WriteLine(char[]? buffer) { }
            public override void WriteLine(char[] buffer, int index, int count) { }
            public override void WriteLine(ReadOnlySpan<char> buffer) { }
            public override void WriteLine(string? value) { }
            public override void WriteLine(char value) { }
            public override void WriteLine(bool value) { }
            public override void WriteLine(int value) { }
            public override void WriteLine(long value) { }
            public override void WriteLine(object? value) { }
            public override void WriteLine(string format, params object?[] arg) { }
            public override void WriteLine(string format, params ReadOnlySpan<object?> arg) { }
            public override Task WriteAsync(char value) => Task.CompletedTask;
            public override Task WriteAsync(string? value) => Task.CompletedTask;
            public override Task WriteAsync(StringBuilder? value, CancellationToken cancellationToken = default) => cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;
            public override Task WriteAsync(char[] buffer, int index, int count) => Task.CompletedTask;
            public override Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) => cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;
            public override Task WriteLineAsync(char value) => Task.CompletedTask;
            public override Task WriteLineAsync(string? value) => Task.CompletedTask;
            public override Task WriteLineAsync(StringBuilder? value, CancellationToken cancellationToken = default) => cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;
            public override Task WriteLineAsync(char[] buffer, int index, int count) => Task.CompletedTask;
            public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) => cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;
            public override Task WriteLineAsync() => Task.CompletedTask;
            public override Task FlushAsync() => Task.CompletedTask;
            public override Task FlushAsync(CancellationToken cancellationToken) => cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;
        }

        sealed class SyncTextWriter : TextWriter
        {
            readonly TextWriter _out;

            internal SyncTextWriter(TextWriter writer) { _out = writer; }

            public override Encoding Encoding => _out.Encoding;
            public override IFormatProvider FormatProvider => _out.FormatProvider;
            public override string NewLine
            {
                get { lock (_out) return _out.NewLine; }
                set { lock (_out) _out.NewLine = value; }
            }
            public override void Close() { lock (_out) _out.Close(); }
            protected override void Dispose(bool disposing) { if (disposing) { lock (_out) _out.Dispose(); } }
            public override void Flush() { lock (_out) _out.Flush(); }
            public override void Write(char value) { lock (_out) _out.Write(value); }
            public override void Write(char[]? buffer) { lock (_out) _out.Write(buffer); }
            public override void Write(char[] buffer, int index, int count) { lock (_out) _out.Write(buffer, index, count); }
            public override void Write(string? value) { lock (_out) _out.Write(value); }
            public override void Write(bool value) { lock (_out) _out.Write(value); }
            public override void Write(int value) { lock (_out) _out.Write(value); }
            public override void Write(long value) { lock (_out) _out.Write(value); }
            public override void Write(object? value) { lock (_out) _out.Write(value); }
            public override void Write(string format, params object?[] arg) { lock (_out) _out.Write(format, arg); }
            public override void Write(string format, params ReadOnlySpan<object?> arg) { lock (_out) _out.Write(format, arg); }
            public override void Write(ReadOnlySpan<char> buffer) { lock (_out) _out.Write(buffer); }
            public override void WriteLine() { lock (_out) _out.WriteLine(); }
            public override void WriteLine(char[]? buffer) { lock (_out) _out.WriteLine(buffer); }
            public override void WriteLine(char[] buffer, int index, int count) { lock (_out) _out.WriteLine(buffer, index, count); }
            public override void WriteLine(ReadOnlySpan<char> buffer) { lock (_out) _out.WriteLine(buffer); }
            public override void WriteLine(string? value) { lock (_out) _out.WriteLine(value); }
            public override void WriteLine(char value) { lock (_out) _out.WriteLine(value); }
            public override void WriteLine(bool value) { lock (_out) _out.WriteLine(value); }
            public override void WriteLine(int value) { lock (_out) _out.WriteLine(value); }
            public override void WriteLine(long value) { lock (_out) _out.WriteLine(value); }
            public override void WriteLine(object? value) { lock (_out) _out.WriteLine(value); }
            public override void WriteLine(string format, params object?[] arg) { lock (_out) _out.WriteLine(format, arg); }
            public override void WriteLine(string format, params ReadOnlySpan<object?> arg) { lock (_out) _out.WriteLine(format, arg); }
            public override Task WriteAsync(char value) { Write(value); return Task.CompletedTask; }
            public override Task WriteAsync(string? value) { Write(value); return Task.CompletedTask; }
            public override Task WriteAsync(StringBuilder? value, CancellationToken cancellationToken = default) { if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken); if (value != null) Write(value.ToString()); return Task.CompletedTask; }
            public override Task WriteAsync(char[] buffer, int index, int count) { Write(buffer, index, count); return Task.CompletedTask; }
            public override Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) { if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken); Write(buffer.Span); return Task.CompletedTask; }
            public override Task WriteLineAsync(char value) { WriteLine(value); return Task.CompletedTask; }
            public override Task WriteLineAsync(string? value) { WriteLine(value); return Task.CompletedTask; }
            public override Task WriteLineAsync(StringBuilder? value, CancellationToken cancellationToken = default) { if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken); WriteLine(value?.ToString()); return Task.CompletedTask; }
            public override Task WriteLineAsync(char[] buffer, int index, int count) { WriteLine(buffer, index, count); return Task.CompletedTask; }
            public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) { if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken); WriteLine(buffer.Span); return Task.CompletedTask; }
            public override Task WriteLineAsync() { WriteLine(); return Task.CompletedTask; }
            public override Task FlushAsync() { Flush(); return Task.CompletedTask; }
            public override Task FlushAsync(CancellationToken cancellationToken) { if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken); Flush(); return Task.CompletedTask; }
        }

        /// <summary>The format provider given, null for the current culture's, read when each value is written (.NET's _internalFormatProvider).</summary>
        readonly IFormatProvider? _formatProvider;

        protected TextWriter() { }
        protected TextWriter(IFormatProvider? formatProvider) { _formatProvider = formatProvider; }

        /// <summary>The provider values are written with: the one given, else the current culture.</summary>
        public virtual IFormatProvider FormatProvider => _formatProvider ?? System.Globalization.CultureInfo.CurrentCulture;

        public abstract Encoding Encoding { get; }

        string _newLine = Environment.NewLine;

        /// <summary>What WriteLine ends a line with, Environment.NewLine by default and where null is set (TO-DO "Self-Hosting: .NET Members the Compiler Uses").</summary>
        public virtual string NewLine
        {
            get => _newLine;
            set => _newLine = value ?? Environment.NewLine;
        }

        public virtual void Write(char value) { }

        public virtual void Write(char[]? buffer)
        {
            if (buffer != null) Write(buffer, 0, buffer.Length);
        }

        public virtual void Write(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer), "Buffer cannot be null.");
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), "Non-negative number required.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Non-negative number required.");
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            for (int i = 0; i < count; i++) Write(buffer[index + i]);
        }

        public virtual void Write(string? value)
        {
            if (value == null) return;
            for (int i = 0; i < value.Length; i++) Write(value[i]);
        }

        public virtual void Write(bool value) => Write(value ? "True" : "False");
        public virtual void Write(int value) => Write(NativeCore.Number.Text(value, _formatProvider));
        public virtual void Write(long value) => Write(NativeCore.Number.Text(value, _formatProvider));
        /// <summary>An object's text: a formattable one's with the writer's provider, another's ToString; nothing for null.</summary>
        public virtual void Write(object? value)
        {
            if (value == null) return;
            if (value is IFormattable formattable) Write(formattable.ToString(null, _formatProvider));
            else Write(value.ToString());
        }

        public virtual void Write(string format, params object?[] arg) => Write(string.Format(_formatProvider, format, arg));

        /// <summary>A format of a span of arguments (TO-DO "Native C#: Files, Directories and Paths: the Common Rest"), as .NET's.</summary>
        public virtual void Write(string format, params ReadOnlySpan<object?> arg) => Write(string.Format(_formatProvider, format, arg));

        /// <summary>A span's chars, through Write(char[], int, int) of a copy, as .NET's default (TO-DO "Native C#: Console's Terminal Members").</summary>
        public virtual void Write(ReadOnlySpan<char> buffer)
        {
            var chars = buffer.ToArray();
            Write(chars, 0, chars.Length);
        }

        public virtual void WriteLine() => Write(NewLine);

        public virtual void WriteLine(char[]? buffer)
        {
            Write(buffer);
            WriteLine();
        }

        public virtual void WriteLine(char[] buffer, int index, int count)
        {
            Write(buffer, index, count);
            WriteLine();
        }

        public virtual void WriteLine(ReadOnlySpan<char> buffer)
        {
            Write(buffer);
            WriteLine();
        }

        public virtual void WriteLine(string? value)
        {
            Write(value);
            WriteLine();
        }

        public virtual void WriteLine(char value)
        {
            Write(value);
            WriteLine();
        }

        public virtual void WriteLine(bool value)
        {
            Write(value);
            WriteLine();
        }

        public virtual void WriteLine(int value)
        {
            Write(value);
            WriteLine();
        }

        public virtual void WriteLine(long value)
        {
            Write(value);
            WriteLine();
        }

        public virtual void WriteLine(object? value)
        {
            Write(value);
            WriteLine();
        }

        public virtual void WriteLine(string format, params object?[] arg) => WriteLine(string.Format(_formatProvider, format, arg));

        public virtual void WriteLine(string format, params ReadOnlySpan<object?> arg) => WriteLine(string.Format(_formatProvider, format, arg));

        public virtual void Flush() { }
        // Writing asynchronously, as .NET's TextWriter (TO-DO "Native C#: Task's Leftovers"): each write on the pool (Task.Run, as
        // .NET's Task.Factory.StartNew on the default scheduler), a canceled token's task canceled first; an array's memory written
        // by the array's form. Writers that write at once (StringWriter, StreamWriter, the console's) override them.

        public virtual Task WriteAsync(char value) => Task.Run(() => Write(value));

        public virtual Task WriteAsync(string? value) => Task.Run(() => Write(value));

        /// <summary>A builder's chunks, each by WriteAsync of its memory, as .NET's: the core's builder is one chunk.</summary>
        public virtual Task WriteAsync(StringBuilder? value, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            if (value == null) return Task.CompletedTask;
            var chunks = value.GetChunks();
            chunks.MoveNext();
            return WriteAsync(chunks.Current, cancellationToken);
        }

        public Task WriteAsync(char[]? buffer) => buffer == null ? Task.CompletedTask : WriteAsync(buffer, 0, buffer.Length);

        public virtual Task WriteAsync(char[] buffer, int index, int count) => Task.Run(() => Write(buffer, index, count));

        public virtual Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) =>
            cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken)
            : System.Runtime.InteropServices.MemoryMarshal.TryGetArray(buffer, out var array) ? WriteAsync(array.Array!, array.Offset, array.Count)
            : Task.Run(() => Write(buffer.Span), cancellationToken);

        public virtual Task WriteLineAsync(char value) => Task.Run(() => WriteLine(value));

        public virtual Task WriteLineAsync(string? value) => Task.Run(() => WriteLine(value));

        /// <summary>A builder's chunks, then the line's end, each by WriteAsync of its memory in turn, as .NET's.</summary>
        public virtual Task WriteLineAsync(StringBuilder? value, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            if (value == null) return WriteAsync(NewLine.ToCharArray(), cancellationToken);
            var chunks = value.GetChunks();
            chunks.MoveNext();
            return Task.Sequenced(WriteAsync(chunks.Current, cancellationToken), () => WriteAsync(NewLine.ToCharArray(), cancellationToken));
        }

        public Task WriteLineAsync(char[]? buffer)
        {
            buffer ??= new char[0];
            return WriteLineAsync(buffer, 0, buffer.Length);
        }

        public virtual Task WriteLineAsync(char[] buffer, int index, int count) => Task.Run(() => WriteLine(buffer, index, count));

        public virtual Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default) =>
            cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken)
            : System.Runtime.InteropServices.MemoryMarshal.TryGetArray(buffer, out var array) ? WriteLineAsync(array.Array!, array.Offset, array.Count)
            : Task.Run(() => WriteLine(buffer.Span), cancellationToken);

        public virtual Task WriteLineAsync() => WriteAsync(NewLine.ToCharArray());

        public virtual Task FlushAsync() => Task.Run(() => Flush());

        public virtual Task FlushAsync(CancellationToken cancellationToken) => cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : FlushAsync();


        public void Dispose() => Dispose(true);

        /// <summary>The writer disposed, as .NET's Close (TO-DO "Native C#: Files, Directories and Paths: the Common Rest").</summary>
        public virtual void Close() => Dispose(true);

        protected virtual void Dispose(bool disposing) { }
    }

    /// <summary>
    /// A writer into a StringBuilder: its own, which it frees with itself, or one it is given. Closed (Dispose, Close), it
    /// writes no more, as .NET's (TO-DO "Native C#: The Surface Report's Rest"). Its async members write at once and give
    /// completed tasks, a canceled token's canceled ones, as .NET's; they are its own virtual members, as StreamWriter's are,
    /// since the core's TextWriter does not declare them.
    /// </summary>
    public class StringWriter : TextWriter
    {
        readonly StringBuilder _builder;
        readonly bool _ownsBuilder;
        bool _isOpen = true;

        // Without a provider, the culture current when it is made, as .NET's: one set as the current culture, else none, so
        // that it writes with the current culture, the user's unless the program sets another before it writes.
        public StringWriter() : this(new StringBuilder(), NativeCore.Cultures.CurrentSet) { _ownsBuilder = true; }

        public StringWriter(IFormatProvider? formatProvider) : this(new StringBuilder(), formatProvider) { _ownsBuilder = true; }

        public StringWriter(StringBuilder sb) : this(sb, NativeCore.Cultures.CurrentSet) { }

        public StringWriter(StringBuilder sb, IFormatProvider? formatProvider) : base(formatProvider)
        {
            if (sb == null) throw new ArgumentNullException(nameof(sb));
            _builder = sb;
        }

        ~StringWriter()
        {
            if (_ownsBuilder) Object.Free(_builder);
        }

        static UnicodeEncoding? s_encoding;

        public override Encoding Encoding
        {
            get
            {
                if (s_encoding == null) { long outside = NativeCore.Lasting.Begin(); s_encoding = new UnicodeEncoding(false, false); NativeCore.Lasting.End(outside); }
                return s_encoding;
            }
        }

        public virtual StringBuilder GetStringBuilder() => _builder;

        void ThrowIfClosed()
        {
            if (!_isOpen) throw new ObjectDisposedException(null, "Cannot write to a closed TextWriter.");
        }

        protected override void Dispose(bool disposing)
        {
            _isOpen = false;
            base.Dispose(disposing);
        }

        public override void Write(char value)
        {
            ThrowIfClosed();
            _builder.Append(value);
        }

        public override void Write(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), index, "index ('" + index + "') must be a non-negative value.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "count ('" + count + "') must be a non-negative value.");
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            ThrowIfClosed();
            _builder.Append(buffer, index, count);
        }

        public override void Write(string? value)
        {
            ThrowIfClosed();
            if (value != null) _builder.Append(value);
        }

        public override void Write(ReadOnlySpan<char> buffer)
        {
            ThrowIfClosed();
            _builder.Append(buffer);
        }

        public override Task WriteAsync(char value)
        {
            Write(value);
            return Task.CompletedTask;
        }

        public override Task WriteAsync(string? value)
        {
            Write(value);
            return Task.CompletedTask;
        }

        public override Task WriteAsync(char[] buffer, int index, int count)
        {
            Write(buffer, index, count);
            return Task.CompletedTask;
        }

        public override Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            Write(buffer.Span);
            return Task.CompletedTask;
        }

        public override Task WriteAsync(StringBuilder? value, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            ThrowIfClosed();
            _builder.Append(value);
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(char value)
        {
            WriteLine(value);
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(string? value)
        {
            WriteLine(value);
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(StringBuilder? value, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            ThrowIfClosed();
            _builder.Append(value);
            WriteLine();
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(char[] buffer, int index, int count)
        {
            WriteLine(buffer, index, count);
            return Task.CompletedTask;
        }

        public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            WriteLine(buffer.Span);
            return Task.CompletedTask;
        }

        public override Task FlushAsync() => Task.CompletedTask;

        public override string ToString() => _builder.ToString();
    }
}
