// System.Console natively (TO-DO "M8: Console, Files and Arguments"): the standard output and error as TextWriters that
// write each text to their handles at once, so nothing waits for a flush, and the standard input as a TextReader, in the
// console's encodings, as .NET's (TO-DO "Native C#: Console's Terminal Members"): its output code page's for the output,
// its input code page's for the input, by the console's own UTF-16 functions where the encoding is UTF-16 and the handle
// a console's. SetOut, SetError and SetIn replace them; the terminal's members (colors, cursor, window, buffer, keys,
// title, redirection, Ctrl+C) are .NET's on Windows (NativeCore.ConsolePal). The core replaces .NET's Console, so that
// Out and Error are the core's TextWriter.
#nullable enable

namespace System
{
    using System;
    using System.IO;
    using System.Text;
    using NativeCore;
    public static class Console
    {
        static TextWriter? s_out;
        static TextWriter? s_error;
        static TextReader? s_in;
        static Encoding? s_inputEncoding, s_outputEncoding;
        static bool s_isOutTextWriterRedirected, s_isErrorTextWriterRedirected;
        // Whether each standard handle is redirected, found when first asked, as .NET's: 0 not yet, 1 no, 2 yes.
        static int s_stdInRedirected, s_stdOutRedirected, s_stdErrRedirected;
        static ConsoleCancelEventHandler? s_cancelCallbacks;
        static bool s_cancelRegistered;

        /// <summary>The standard input's reader, made once in the input encoding, as Out is (TO-DO "Native C#: What the Manuals Found").</summary>
        public static TextReader In
        {
            get
            {
                if (System.Threading.Volatile.Read(ref s_in) is { } reader) return reader;
                var encoding = InputEncoding;
                bool useFileApis = encoding.CodePage != ConsolePal.UnicodeCodePage || IsInputRedirected;
                var withoutPreamble = ConsolePal.RemovePreamble(encoding);
                long outside = Lasting.Begin();
                var made = new ConsoleReader(withoutPreamble, useFileApis);
                Lasting.End(outside);
                var other = System.Threading.Interlocked.CompareExchange(ref s_in, made, null);
                if (other == null) return made;
                Object.Free(made);
                return other;
            }
        }

        public static string? ReadLine() => In.ReadLine();

        public static int Read() => In.Read();

#if UNIX
        const int StdInId = ConsolePal.StdInput, StdOutId = ConsolePal.StdOutput, StdErrId = ConsolePal.StdError;
#else
        const int StdInId = Kernel32.StdInput, StdOutId = Kernel32.StdOutput, StdErrId = Kernel32.StdError;
#endif

        /// <summary>The standard output's writer, made once: a thread that loses the race to make it takes the other's (TO-DO "Async and Await").</summary>
        public static TextWriter Out => System.Threading.Volatile.Read(ref s_out) ?? Made(ref s_out, StdOutId);

        public static TextWriter Error => System.Threading.Volatile.Read(ref s_error) ?? Made(ref s_error, StdErrId);

        /// <summary>A standard handle's writer in the output encoding, without its preamble; by WriteConsoleW where that is UTF-16 and the handle a console's.</summary>
        static TextWriter Made(ref TextWriter? writer, int standard)
        {
            var encoding = OutputEncoding;
            bool useFileApis = encoding.CodePage != ConsolePal.UnicodeCodePage || (standard == StdOutId ? IsOutputRedirected : IsErrorRedirected);
            var withoutPreamble = ConsolePal.RemovePreamble(encoding);
            long outside = Lasting.Begin();
            var made = new ConsoleWriter(standard, withoutPreamble, useFileApis);
            Lasting.End(outside);
            var other = System.Threading.Interlocked.CompareExchange(ref writer, made, null);
            if (other == null) return made;
            Object.Free(made);
            return other;
        }

        public static void SetOut(TextWriter newOut)
        {
            if (newOut == null) throw new ArgumentNullException(nameof(newOut));
            ConsolePal.Enter();
            s_isOutTextWriterRedirected = true;
            System.Threading.Volatile.Write(ref s_out, newOut);
            ConsolePal.Exit();
        }

        public static void SetError(TextWriter newError)
        {
            if (newError == null) throw new ArgumentNullException(nameof(newError));
            ConsolePal.Enter();
            s_isErrorTextWriterRedirected = true;
            System.Threading.Volatile.Write(ref s_error, newError);
            ConsolePal.Exit();
        }

        public static void SetIn(TextReader newIn)
        {
            if (newIn == null) throw new ArgumentNullException(nameof(newIn));
            ConsolePal.Enter();
            System.Threading.Volatile.Write(ref s_in, newIn);
            ConsolePal.Exit();
        }

        /// <summary>The input code page's encoding, read when first asked; set, the console's code page too, and In made again.</summary>
        public static Encoding InputEncoding
        {
            get
            {
                if (System.Threading.Volatile.Read(ref s_inputEncoding) is { } encoding) return encoding;
#if UNIX
                var made = ConsolePal.DefaultInputEncoding();
#else
                var made = ConsolePal.EncodingOf(Kernel32.GetConsoleCP());
#endif
                return System.Threading.Interlocked.CompareExchange(ref s_inputEncoding, made, null) ?? made;
            }
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                ConsolePal.Enter();
                try
                {
                    ConsolePal.SetConsoleInputEncoding(value);
                    System.Threading.Volatile.Write(ref s_inputEncoding, value);
                    System.Threading.Volatile.Write(ref s_in, null);
                }
                finally { ConsolePal.Exit(); }
            }
        }

        /// <summary>The output code page's encoding, read when first asked; set, the console's code page too, and Out and Error made again unless set.</summary>
        public static Encoding OutputEncoding
        {
            get
            {
                if (System.Threading.Volatile.Read(ref s_outputEncoding) is { } encoding) return encoding;
#if UNIX
                var made = ConsolePal.DefaultOutputEncoding();
#else
                var made = ConsolePal.EncodingOf(Kernel32.GetConsoleOutputCP());
#endif
                return System.Threading.Interlocked.CompareExchange(ref s_outputEncoding, made, null) ?? made;
            }
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                ConsolePal.Enter();
                try
                {
                    ConsolePal.SetConsoleOutputEncoding(value);
                    if (s_out != null && !s_isOutTextWriterRedirected)
                    {
                        s_out.Flush();
                        System.Threading.Volatile.Write(ref s_out, null);
                    }
                    if (s_error != null && !s_isErrorTextWriterRedirected)
                    {
                        s_error.Flush();
                        System.Threading.Volatile.Write(ref s_error, null);
                    }
                    System.Threading.Volatile.Write(ref s_outputEncoding, value);
                }
                finally { ConsolePal.Exit(); }
            }
        }

        public static bool IsInputRedirected => Redirected(ref s_stdInRedirected, StdInId);

        public static bool IsOutputRedirected => Redirected(ref s_stdOutRedirected, StdOutId);

        public static bool IsErrorRedirected => Redirected(ref s_stdErrRedirected, StdErrId);

        static bool Redirected(ref int known, int standard)
        {
#if UNIX
            if (known == 0) known = ConsolePal.IsHandleRedirected(standard) ? 2 : 1;
#else
            if (known == 0) known = ConsolePal.IsHandleRedirected(Kernel32.GetStdHandle(standard)) ? 2 : 1;
#endif
            return known == 2;
        }

        public static Stream OpenStandardInput() =>
            ConsolePal.OpenStandard(StdInId, true, InputEncoding.CodePage != ConsolePal.UnicodeCodePage || IsInputRedirected);

        public static Stream OpenStandardInput(int bufferSize)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(bufferSize, nameof(bufferSize));
            return OpenStandardInput();
        }

        public static Stream OpenStandardOutput() =>
            ConsolePal.OpenStandard(StdOutId, false, OutputEncoding.CodePage != ConsolePal.UnicodeCodePage || IsOutputRedirected);

        public static Stream OpenStandardOutput(int bufferSize)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(bufferSize, nameof(bufferSize));
            return OpenStandardOutput();
        }

        public static Stream OpenStandardError() =>
            ConsolePal.OpenStandard(StdErrId, false, OutputEncoding.CodePage != ConsolePal.UnicodeCodePage || IsErrorRedirected);

        public static Stream OpenStandardError(int bufferSize)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(bufferSize, nameof(bufferSize));
            return OpenStandardError();
        }

        public static ConsoleColor ForegroundColor
        {
            get => ConsolePal.ForegroundColor;
            set => ConsolePal.ForegroundColor = value;
        }

        public static ConsoleColor BackgroundColor
        {
            get => ConsolePal.BackgroundColor;
            set => ConsolePal.BackgroundColor = value;
        }

        public static void ResetColor() => ConsolePal.ResetColor();

        public static void Clear() => ConsolePal.Clear();

        public static void SetCursorPosition(int left, int top)
        {
            const string Boundaries = "The value must be greater than or equal to zero and less than the console's buffer size in that dimension.";
            if (left < 0 || left >= short.MaxValue) throw new ArgumentOutOfRangeException(nameof(left), left, Boundaries);
            if (top < 0 || top >= short.MaxValue) throw new ArgumentOutOfRangeException(nameof(top), top, Boundaries);
            ConsolePal.SetCursorPosition(left, top);
        }

        public static (int Left, int Top) GetCursorPosition() => ConsolePal.GetCursorPosition();

        public static int CursorLeft
        {
            get => ConsolePal.CursorLeft;
            set => SetCursorPosition(value, CursorTop);
        }

        public static int CursorTop
        {
            get => ConsolePal.CursorTop;
            set => SetCursorPosition(CursorLeft, value);
        }

        public static bool CursorVisible
        {
            get => ConsolePal.CursorVisible;
            set => ConsolePal.CursorVisible = value;
        }

        public static int CursorSize
        {
            get => ConsolePal.CursorSize;
            set => ConsolePal.CursorSize = value;
        }

        public static string Title
        {
            get => ConsolePal.Title;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                ConsolePal.Title = value;
            }
        }

        public static int WindowWidth
        {
            get => ConsolePal.WindowWidth;
            set => ConsolePal.SetWindowSize(value, WindowHeight);
        }

        public static int WindowHeight
        {
            get => ConsolePal.WindowHeight;
            set => ConsolePal.SetWindowSize(WindowWidth, value);
        }

        public static int WindowLeft
        {
            get => ConsolePal.WindowLeft;
            set => ConsolePal.SetWindowPosition(value, WindowTop);
        }

        public static int WindowTop
        {
            get => ConsolePal.WindowTop;
            set => ConsolePal.SetWindowPosition(WindowLeft, value);
        }

        public static int BufferWidth
        {
            get => ConsolePal.BufferWidth;
            set => ConsolePal.SetBufferSize(value, BufferHeight);
        }

        public static int BufferHeight
        {
            get => ConsolePal.BufferHeight;
            set => ConsolePal.SetBufferSize(BufferWidth, value);
        }

        public static int LargestWindowWidth => ConsolePal.LargestWindowWidth;

        public static int LargestWindowHeight => ConsolePal.LargestWindowHeight;

        public static void SetWindowSize(int width, int height) => ConsolePal.SetWindowSize(width, height);

        public static void SetBufferSize(int width, int height) => ConsolePal.SetBufferSize(width, height);

        public static void SetWindowPosition(int left, int top) => ConsolePal.SetWindowPosition(left, top);

        public static void MoveBufferArea(int sourceLeft, int sourceTop, int sourceWidth, int sourceHeight, int targetLeft, int targetTop) =>
            ConsolePal.MoveBufferArea(sourceLeft, sourceTop, sourceWidth, sourceHeight, targetLeft, targetTop, ' ', ConsoleColor.Black, BackgroundColor);

        public static void MoveBufferArea(int sourceLeft, int sourceTop, int sourceWidth, int sourceHeight, int targetLeft, int targetTop,
            char sourceChar, ConsoleColor sourceForeColor, ConsoleColor sourceBackColor) =>
            ConsolePal.MoveBufferArea(sourceLeft, sourceTop, sourceWidth, sourceHeight, targetLeft, targetTop, sourceChar, sourceForeColor, sourceBackColor);

        public static bool TreatControlCAsInput
        {
            get => ConsolePal.TreatControlCAsInput;
            set => ConsolePal.TreatControlCAsInput = value;
        }

        public static bool KeyAvailable => ConsolePal.KeyAvailable;

        public static ConsoleKeyInfo ReadKey() => ConsolePal.ReadKey(false);

        public static ConsoleKeyInfo ReadKey(bool intercept) => ConsolePal.ReadKey(intercept);

#if UNIX
        public static bool CapsLock => throw new PlatformNotSupportedException();

        public static bool NumberLock => throw new PlatformNotSupportedException();

        public static void Beep() => Out.Write('\a');

        public static void Beep(int frequency, int duration) => throw new PlatformNotSupportedException();
#else
        /// <summary>The toggle of Caps Lock, from user32's keyboard state, as .NET's.</summary>
        public static bool CapsLock => (User32.GetKeyState(User32.CapitalKey) & 1) == 1;

        public static bool NumberLock => (User32.GetKeyState(User32.NumLockKey) & 1) == 1;

        /// <summary>.NET's beep: 800 Hz for 200 ms.</summary>
        public static void Beep() => Kernel32.Beep(800, 200);

        public static void Beep(int frequency, int duration)
        {
            if (frequency < 37 || frequency > 32767) throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "The frequency must be between 37 and 32767.");
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(duration, nameof(duration));
            Kernel32.Beep((uint)frequency, (uint)duration);
        }
#endif

        /// <summary>
        /// Ctrl+C and Ctrl+Break, as .NET's: the system's handler of the console's control events registered with the first
        /// handler and unregistered with the last (ConsolePal.SetCancelHandler).
        /// </summary>
        public static event ConsoleCancelEventHandler? CancelKeyPress
        {
            add
            {
                ConsolePal.Enter();
                try
                {
                    s_cancelCallbacks += value;
                    if (!s_cancelRegistered)
                    {
                        ConsolePal.SetCancelHandler(true);
                        s_cancelRegistered = true;
                    }
                }
                finally { ConsolePal.Exit(); }
            }
            remove
            {
                ConsolePal.Enter();
                try
                {
                    s_cancelCallbacks -= value;
                    if (s_cancelCallbacks == null && s_cancelRegistered)
                    {
                        ConsolePal.SetCancelHandler(false);
                        s_cancelRegistered = false;
                    }
                }
                finally { ConsolePal.Exit(); }
            }
        }

        /// <summary>CancelKeyPress's handlers run for a key: whether they cancelled what it does.</summary>
        internal static bool Cancelled(ConsoleSpecialKey key)
        {
            var handler = s_cancelCallbacks;
            if (handler == null) return false;
            var args = new ConsoleCancelEventArgs(key);
            handler(null, args);
            bool cancel = args.Cancel;
            Object.Free(args);
            return cancel;
        }

        public static void Write(string? value) => Out.Write(value);
        public static void Write(char value) => Out.Write(value);
        public static void Write(bool value) => Out.Write(value);
        public static void Write(int value) => Out.Write(value);
        public static void Write(long value) => Out.Write(value);
        public static void Write(object? value) => Out.Write(value);
        public static void Write(char[]? buffer) => Out.Write(buffer);
        public static void Write(char[] buffer, int index, int count) => Out.Write(buffer, index, count);
        public static void Write(ReadOnlySpan<char> value) => Out.Write(value);
        public static void Write(string format, params object?[] arg) => Out.Write(string.Format(format, arg));
        public static void Write(string format, params ReadOnlySpan<object?> arg) => Out.Write(string.Format(format, arg));
        public static void WriteLine() => Out.WriteLine();
        public static void WriteLine(string? value) => Out.WriteLine(value);
        public static void WriteLine(char value) => Out.WriteLine(value);
        public static void WriteLine(bool value) => Out.WriteLine(value);
        public static void WriteLine(int value) => Out.WriteLine(value);
        public static void WriteLine(long value) => Out.WriteLine(value);
        public static void WriteLine(object? value) => Out.WriteLine(value);
        public static void WriteLine(char[]? buffer) => Out.WriteLine(buffer);
        public static void WriteLine(char[] buffer, int index, int count) => Out.WriteLine(buffer, index, count);
        public static void WriteLine(ReadOnlySpan<char> value) => Out.WriteLine(value);
        public static void WriteLine(string format, params object?[] arg) => Out.WriteLine(string.Format(format, arg));
        public static void WriteLine(string format, params ReadOnlySpan<object?> arg) => Out.WriteLine(string.Format(format, arg));
    }
}

namespace NativeCore
{
    using System;
    using System.IO;
    using System.Text;
    /// <summary>
    /// The standard input as a TextReader (TO-DO "Native C#: What the Manuals Found"): its bytes read as they come (ReadFile)
    /// and decoded in the input encoding (TO-DO "Native C#: Console's Terminal Members"): UTF-8 by its sequences, UTF-16 by
    /// pairs of bytes, another code page by its char's one or two bytes (IsDBCSLeadByteEx); at a console in UTF-16, its chars
    /// read by ReadConsoleW. Under a lock, as .NET's synchronized Console.In reads. -1 at the input's end.
    /// </summary>
    sealed unsafe class ConsoleReader : TextReader
    {
        readonly SystemLock _lock = new SystemLock();
        readonly byte[] _bytes = new byte[4096];
        readonly byte[] _pair = new byte[2];
        readonly Encoding _encoding;
        readonly int _codePage;
        readonly bool _useFileApis;
        int _start, _end;
        // A char decoded for Peek, and the second char of two decoded at once (a surrogate pair's low one); -1 and 0 for none.
        int _peeked = -1;
        char _low;

        public ConsoleReader(Encoding encoding, bool useFileApis)
        {
            _encoding = encoding;
            _codePage = encoding.CodePage;
            _useFileApis = useFileApis;
        }

        ~ConsoleReader()
        {
            Object.Free(_lock);
        }

        // Reading asynchronously at once, as .NET's SyncTextReader of the console reads (TO-DO "Native C#: Task's Leftovers").

        public override System.Threading.Tasks.Task<string?> ReadLineAsync() => System.Threading.Tasks.Task.FromResult(ReadLine());

        public override System.Threading.Tasks.ValueTask<string?> ReadLineAsync(System.Threading.CancellationToken cancellationToken) =>
            cancellationToken.IsCancellationRequested ? System.Threading.Tasks.ValueTask.FromCanceled<string?>(cancellationToken) : new System.Threading.Tasks.ValueTask<string?>(ReadLine());

        public override System.Threading.Tasks.Task<string> ReadToEndAsync() => System.Threading.Tasks.Task.FromResult(ReadToEnd());

        public override System.Threading.Tasks.Task<string> ReadToEndAsync(System.Threading.CancellationToken cancellationToken) =>
            cancellationToken.IsCancellationRequested ? System.Threading.Tasks.Task.FromCanceled<string>(cancellationToken) : System.Threading.Tasks.Task.FromResult(ReadToEnd());

        public override System.Threading.Tasks.Task<int> ReadBlockAsync(char[] buffer, int index, int count)
        {
            CheckBlock(buffer, index, count);
            return System.Threading.Tasks.Task.FromResult(ReadBlock(buffer, index, count));
        }

        public override System.Threading.Tasks.Task<int> ReadAsync(char[] buffer, int index, int count)
        {
            CheckBlock(buffer, index, count);
            return System.Threading.Tasks.Task.FromResult(Read(buffer, index, count));
        }

        public override int Peek()
        {
            _lock.Enter();
            try
            {
                if (_peeked == -1) _peeked = Next();
                return _peeked;
            }
            finally { _lock.Exit(); }
        }

        public override int Read()
        {
            _lock.Enter();
            try
            {
                if (_peeked == -1) return Next();
                var c = _peeked;
                _peeked = -1;
                return c;
            }
            finally { _lock.Exit(); }
        }

        /// <summary>The next byte of the input, read when the buffer is empty (at a console in UTF-16, its chars as little-endian pairs); -1 at the end.</summary>
        int Byte()
        {
            if (_start == _end)
            {
#if UNIX
                int read;
                fixed (byte* buffer = _bytes) read = ConsolePal.ReadBytes(ConsolePal.StdInput, buffer, _bytes.Length);
                if (read <= 0) return -1;
                _start = 0;
                _end = read;
#else
                uint read;
                nint input = Kernel32.GetStdHandle(Kernel32.StdInput);
                fixed (byte* buffer = _bytes)
                {
                    if (_useFileApis)
                    {
                        if (Kernel32.ReadFile(input, buffer, (uint)_bytes.Length, &read, 0) == 0 || read == 0) return -1;
                    }
                    else
                    {
                        if (Kernel32.ReadConsoleW(input, (char*)buffer, (uint)_bytes.Length / 2, &read, 0) == 0 || read == 0) return -1;
                        read *= 2;
                    }
                }
                _start = 0;
                _end = (int)read;
#endif
            }
            return _bytes[_start++];
        }

        /// <summary>The next char in the input encoding.</summary>
        int Next()
        {
            if (_low != '\0')
            {
                var low = _low;
                _low = '\0';
                return low;
            }
            if (_codePage == 65001) return NextUtf8();
            var first = Byte();
            if (first < 0) return -1;
            if (_codePage == ConsolePal.UnicodeCodePage || _codePage == 1201)
            {
                var second = Byte();
                if (second < 0) return 0xFFFD;
                return _codePage == ConsolePal.UnicodeCodePage ? first | (second << 8) : (first << 8) | second;
            }
            _pair[0] = (byte)first;
            int count = 1;
#if !UNIX
            if (Kernel32.IsDBCSLeadByteEx((uint)_codePage, (byte)first) != 0)
            {
                var second = Byte();
                if (second >= 0)
                {
                    _pair[1] = (byte)second;
                    count = 2;
                }
            }
#endif
            var chars = _encoding.GetChars(_pair, 0, count);
            if (chars.Length == 0) return 0xFFFD;
            if (chars.Length > 1) _low = chars[1];
            return chars[0];
        }

        /// <summary>The next char of UTF-8: a sequence decoded, a malformed one as U+FFFD, beyond U+FFFF as a surrogate pair.</summary>
        int NextUtf8()
        {
            var first = Byte();
            if (first < 0x80) return first;
            int count = first >= 0xF0 ? 3 : first >= 0xE0 ? 2 : first >= 0xC0 ? 1 : 0;
            if (count == 0) return 0xFFFD;
            int code = first & (0x3F >> count);
            for (int i = 0; i < count; i++)
            {
                var next = Byte();
                if (next < 0 || (next & 0xC0) != 0x80) return 0xFFFD;
                code = (code << 6) | (next & 0x3F);
            }
            if (code < 0x10000) return code;
            code -= 0x10000;
            _low = (char)(0xDC00 + (code & 0x3FF));
            return 0xD800 + (code >> 10);
        }
    }

    /// <summary>
    /// A standard handle as a TextWriter: each text written at once in the output encoding (TO-DO "Native C#: Console's Terminal
    /// Members"), or by WriteConsoleW at a console in UTF-16; a surrogate pair split across two writes is kept together. Writes
    /// hold a lock, and a line is written with its new line at once, so that threads writing lines do not mix them, as .NET's
    /// synchronized Console.Out does (TO-DO "Async and Await").
    /// </summary>
    sealed unsafe class ConsoleWriter : TextWriter
    {
        readonly int _standard;
        readonly Encoding _encoding;
        readonly bool _useFileApis;
        readonly SystemLock _lock = new SystemLock();
        char _high;

        public ConsoleWriter(int standard, Encoding encoding, bool useFileApis)
        {
            _standard = standard;
            _encoding = encoding;
            _useFileApis = useFileApis;
        }

        ~ConsoleWriter()
        {
            Object.Free(_lock);
        }

        public override Encoding Encoding => _encoding;

        // Writing asynchronously at once, as .NET's SyncTextWriter of the console writes (TO-DO "Native C#: Task's Leftovers").

        public override System.Threading.Tasks.Task WriteAsync(char value)
        {
            Write(value);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteAsync(string? value)
        {
            Write(value);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteAsync(StringBuilder? value, System.Threading.CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return System.Threading.Tasks.Task.FromCanceled(cancellationToken);
            if (value != null) Write(value.ToString());
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteAsync(char[] buffer, int index, int count)
        {
            Write(buffer, index, count);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteAsync(ReadOnlyMemory<char> buffer, System.Threading.CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return System.Threading.Tasks.Task.FromCanceled(cancellationToken);
            Write(buffer.Span);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteLineAsync()
        {
            WriteLine();
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteLineAsync(char value)
        {
            WriteLine(value);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteLineAsync(string? value)
        {
            WriteLine(value);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteLineAsync(StringBuilder? value, System.Threading.CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return System.Threading.Tasks.Task.FromCanceled(cancellationToken);
            WriteLine(value?.ToString());
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteLineAsync(char[] buffer, int index, int count)
        {
            WriteLine(buffer, index, count);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task WriteLineAsync(ReadOnlyMemory<char> buffer, System.Threading.CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return System.Threading.Tasks.Task.FromCanceled(cancellationToken);
            WriteLine(buffer.Span);
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task FlushAsync()
        {
            Flush();
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override System.Threading.Tasks.Task FlushAsync(System.Threading.CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested) return System.Threading.Tasks.Task.FromCanceled(cancellationToken);
            Flush();
            return System.Threading.Tasks.Task.CompletedTask;
        }

        public override void WriteLine(string? value) => Write((value ?? "") + NewLine);

        public override void WriteLine(char[]? buffer) => Write((buffer == null ? "" : new string(buffer)) + NewLine);

        public override void WriteLine(char[] buffer, int index, int count)
        {
            Check(buffer, index, count);
            Write(new string(buffer, index, count) + NewLine);
        }

        public override void WriteLine(ReadOnlySpan<char> buffer) => Write(buffer.ToString() + NewLine);

        public override void Write(char value)
        {
            _lock.Enter();
            try { Pending(value); }
            finally { _lock.Exit(); }
        }

        void Pending(char value)
        {
            if (_high != '\0')
            {
                var pair = new char[2];
                pair[0] = _high;
                pair[1] = value;
                _high = '\0';
                Emit(new string(pair));
            }
            else if (char.IsHighSurrogate(value)) _high = value;
            else Emit(new string(value, 1));
        }

        /// <summary>.NET 10's StreamWriter's checks of a char range: ArgumentNullException, then its guards' ArgumentOutOfRangeException, then ArgumentException.</summary>
        static void Check(char[] buffer, int index, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(index));
            ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(count));
            if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
        }

        public override void Write(char[] buffer, int index, int count)
        {
            Check(buffer, index, count);
            Write(new string(buffer, index, count));
        }

        public override void Write(ReadOnlySpan<char> buffer) => Write(buffer.ToString());

        public override void Write(string? value)
        {
            if (value == null) return;
            _lock.Enter();
            try
            {
                if (_high != '\0')
                {
                    var high = _high;
                    _high = '\0';
                    value = new string(high, 1) + value;
                }
                Emit(value);
            }
            finally { _lock.Exit(); }
        }

        void Emit(string text)
        {
            if (text.Length == 0) return;
#if UNIX
            var bytes = _encoding.GetBytes(text);
            fixed (byte* start = bytes) ConsolePal.WriteAll(_standard, start, bytes.Length);
#else
            nint handle = Kernel32.GetStdHandle(_standard);
            if (!_useFileApis)
            {
                var chars = text.ToCharArray();
                fixed (char* start = chars)
                {
                    uint done;
                    Kernel32.WriteConsoleW(handle, start, (uint)chars.Length, &done, 0);
                }
                return;
            }
            var bytes = _encoding.GetBytes(text);
            fixed (byte* start = bytes)
            {
                uint written;
                Kernel32.WriteFile(handle, start, (uint)bytes.Length, &written, 0);
            }
#endif
        }
    }
}
