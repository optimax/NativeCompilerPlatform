// POSIX ConsolePal (macOS and Linux):
// UTF-8 stdin/stdout/stderr via read(2)/write(2), isatty(3), ioctl(TIOCGWINSZ), ANSI terminal sequences,
// and non-canonical termios ReadKey. Compiled only under #if UNIX.
#nullable enable
#if UNIX

namespace NativeCore
{
    using System;
    using System.IO;
    using System.Text;

    static unsafe class ConsolePal
    {
        public const int UnicodeCodePage = 1200;
        public const int StdInput = LibSystem.StdInput;
        public const int StdOutput = LibSystem.StdOutput;
        public const int StdError = LibSystem.StdError;

        const string InvalidColor = "The ConsoleColor enum value was not defined on that enum. Please use a defined color from the enum.";

        static int s_lock;
        static int s_readKeyLock;
        static ConsoleColor s_foreground = (ConsoleColor)(-1);
        static ConsoleColor s_background = (ConsoleColor)(-1);
        static bool s_treatControlCAsInput;

        public static nint InputHandle => StdInput;
        public static nint OutputHandle => StdOutput;
        public static nint ErrorHandle => StdError;

        public static void Enter() { fixed (int* l = &s_lock) LibSystem.AcquireLock(l); }
        public static void Exit() { fixed (int* l = &s_lock) LibSystem.ReleaseLock(l); }

        static Encoding? s_utf8NoBom;
        static Encoding Utf8NoBom()
        {
            if (System.Threading.Volatile.Read(ref s_utf8NoBom) is { } encoding) return encoding;
            long outside = Lasting.Begin();
            var made = new UTF8Encoding(false);
            Lasting.End(outside);
            return System.Threading.Interlocked.CompareExchange(ref s_utf8NoBom, made, null) ?? made;
        }

        public static Encoding DefaultInputEncoding() => Utf8NoBom();
        public static Encoding DefaultOutputEncoding() => Utf8NoBom();

        public static bool IsHandleRedirected(nint handle) => LibSystem.IsATty((int)handle) == 0;

        static void WriteAnsi(string seq)
        {
            if (IsHandleRedirected(StdOutput)) return;
            var bytes = Encoding.UTF8.GetBytes(seq);
            fixed (byte* p = bytes) WriteAll(StdOutput, p, bytes.Length);
        }

        internal static void WriteAll(int fd, byte* ptr, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                nint written = LibSystem.Write(fd, ptr + offset, (nuint)(count - offset));
                if (written < 0)
                {
                    int err = LibSystem.Errno;
                    if (err == LibSystem.EINTR) continue;
                    if (err == LibSystem.EPIPE) return;
                    return;
                }
                if (written == 0) return;
                offset += (int)written;
            }
        }

        internal static int ReadBytes(int fd, byte* ptr, int count)
        {
            while (true)
            {
                nint read = LibSystem.Read(fd, ptr, (nuint)count);
                if (read >= 0) return (int)read;
                int err = LibSystem.Errno;
                if (err == LibSystem.EINTR) continue;
                if (err == LibSystem.EPIPE) return 0;
                throw LibSystem.PosixFailure(err);
            }
        }

        static int AnsiColorCode(ConsoleColor color, bool background)
        {
            int idx = (int)color;
            if ((idx & ~0xF) != 0) throw new ArgumentException(InvalidColor);
            int code = idx switch
            {
                0 => 30,  // Black
                1 => 34,  // DarkBlue
                2 => 32,  // DarkGreen
                3 => 36,  // DarkCyan
                4 => 31,  // DarkRed
                5 => 35,  // DarkMagenta
                6 => 33,  // DarkYellow
                7 => 37,  // Gray
                8 => 90,  // DarkGray
                9 => 94,  // Blue
                10 => 92, // Green
                11 => 96, // Cyan
                12 => 91, // Red
                13 => 95, // Magenta
                14 => 93, // Yellow
                _ => 97,  // White
            };
            return background ? code + 10 : code;
        }

        public static ConsoleColor ForegroundColor
        {
            get => s_foreground;
            set
            {
                if (value == (ConsoleColor)(-1))
                {
                    s_foreground = value;
                    WriteAnsi("\x1b[39m");
                    return;
                }
                int code = AnsiColorCode(value, false);
                s_foreground = value;
                WriteAnsi("\x1b[" + code.ToString() + "m");
            }
        }

        public static ConsoleColor BackgroundColor
        {
            get => s_background;
            set
            {
                if (value == (ConsoleColor)(-1))
                {
                    s_background = value;
                    WriteAnsi("\x1b[49m");
                    return;
                }
                int code = AnsiColorCode(value, true);
                s_background = value;
                WriteAnsi("\x1b[" + code.ToString() + "m");
            }
        }

        public static void ResetColor()
        {
            s_foreground = (ConsoleColor)(-1);
            s_background = (ConsoleColor)(-1);
            WriteAnsi("\x1b[0m");
        }

        public static void Clear() => WriteAnsi("\x1b[2J\x1b[3J\x1b[H");

        public static void SetCursorPosition(int left, int top)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(left, nameof(left));
            ArgumentOutOfRangeException.ThrowIfNegative(top, nameof(top));
            WriteAnsi("\x1b[" + (top + 1).ToString() + ";" + (left + 1).ToString() + "H");
        }

        public static (int Left, int Top) GetCursorPosition() => (0, 0);
        public static int CursorLeft => 0;
        public static int CursorTop => 0;

        public static bool CursorVisible
        {
            get => throw new PlatformNotSupportedException();
            set => WriteAnsi(value ? "\x1b[?25h" : "\x1b[?25l");
        }

        public static int CursorSize
        {
            get => 100;
            set => throw new PlatformNotSupportedException();
        }

        public static string Title
        {
            get => throw new PlatformNotSupportedException();
            set => WriteAnsi("\x1b]0;" + (value ?? "") + "\a");
        }

        static DarwinWinSize GetWindowSize()
        {
            DarwinWinSize ws = default;
            if (LibSystem.IoCtl(StdOutput, LibSystem.TIOCGWINSZ, &ws) == 0 && ws.Cols > 0 && ws.Rows > 0) return ws;
            if (LibSystem.IoCtl(StdError, LibSystem.TIOCGWINSZ, &ws) == 0 && ws.Cols > 0 && ws.Rows > 0) return ws;
            if (LibSystem.IoCtl(StdInput, LibSystem.TIOCGWINSZ, &ws) == 0 && ws.Cols > 0 && ws.Rows > 0) return ws;
            return default;
        }

        public static int WindowWidth
        {
            get => GetWindowSize().Cols;
            set => throw new PlatformNotSupportedException();
        }

        public static int WindowHeight
        {
            get => GetWindowSize().Rows;
            set => throw new PlatformNotSupportedException();
        }

        public static int WindowLeft
        {
            get => 0;
            set => throw new PlatformNotSupportedException();
        }

        public static int WindowTop
        {
            get => 0;
            set => throw new PlatformNotSupportedException();
        }

        public static int LargestWindowWidth => WindowWidth;
        public static int LargestWindowHeight => WindowHeight;

        public static int BufferWidth
        {
            get => WindowWidth;
            set => throw new PlatformNotSupportedException();
        }

        public static int BufferHeight
        {
            get => WindowHeight;
            set => throw new PlatformNotSupportedException();
        }

        public static void SetWindowSize(int width, int height) =>
            throw new PlatformNotSupportedException();

        public static void SetWindowPosition(int left, int top) =>
            throw new PlatformNotSupportedException();

        public static void SetBufferSize(int width, int height) =>
            throw new PlatformNotSupportedException();

        public static void MoveBufferArea(int sourceLeft, int sourceTop, int sourceWidth, int sourceHeight, int targetLeft, int targetTop, char sourceChar, ConsoleColor sourceForeColor, ConsoleColor sourceBackColor) =>
            throw new PlatformNotSupportedException();

        public static bool NumberLock => throw new PlatformNotSupportedException();
        public static bool CapsLock => throw new PlatformNotSupportedException();

        public static bool TreatControlCAsInput
        {
            get => s_treatControlCAsInput;
            set => s_treatControlCAsInput = value;
        }

        public static void Beep() => WriteAnsi("\a");

        public static void Beep(int frequency, int duration) =>
            throw new PlatformNotSupportedException();

        public static bool KeyAvailable
        {
            get
            {
                if (IsHandleRedirected(StdInput))
                    throw new InvalidOperationException("Cannot see if a key has been pressed when either application does not have a console or when console input has been redirected from a file. Try Console.In.Peek.");
                // struct pollfd { int fd; short events; short revents; } = 8 bytes; POLLIN = 1.
                int* pfd = stackalloc int[2];
                pfd[0] = StdInput;
                pfd[1] = 1;
                return LibSystem.Poll(pfd, 1, 0) > 0;
            }
        }

        public static ConsoleKeyInfo ReadKey(bool intercept)
        {
            if (IsHandleRedirected(StdInput))
                throw new InvalidOperationException("Cannot read keys when either application does not have a console or when console input has been redirected. Try Console.Read.");
            byte ch = 0;
            fixed (int* l = &s_readKeyLock)
            {
                LibSystem.AcquireLock(l);
                try
                {
                    byte* orig = stackalloc byte[72];
                    byte* raw = stackalloc byte[72];
                    bool hasTerm = LibSystem.TcGetAttr(StdInput, orig) == 0;
                    if (hasTerm)
                    {
                        for (int i = 0; i < 72; i++) raw[i] = orig[i];
#if MACOS
                        ulong* lflag = (ulong*)(raw + 24);
                        *lflag = *lflag & ~(LibSystem.ICANON | LibSystem.ECHO);
                        raw[32 + LibSystem.VMIN] = 1;
                        raw[32 + LibSystem.VTIME] = 0;
#else
                        uint* lflag = (uint*)(raw + 12);
                        *lflag = *lflag & ~(LibSystem.ICANON | LibSystem.ECHO);
                        raw[17 + LibSystem.VMIN] = 1;
                        raw[17 + LibSystem.VTIME] = 0;
#endif
                        LibSystem.TcSetAttr(StdInput, LibSystem.TCSANOW, raw);
                    }
                    try
                    {
                        int n = ReadBytes(StdInput, &ch, 1);
                        if (n <= 0) throw new InvalidOperationException("Cannot read keys when console input has ended.");
                    }
                    finally
                    {
                        if (hasTerm) LibSystem.TcSetAttr(StdInput, LibSystem.TCSANOW, orig);
                    }
                }
                finally { LibSystem.ReleaseLock(l); }
            }
            char c = (char)ch;
            ConsoleKey key = c switch
            {
                '\r' or '\n' => ConsoleKey.Enter,
                '\t' => ConsoleKey.Tab,
                '\b' or (char)127 => ConsoleKey.Backspace,
                (char)27 => ConsoleKey.Escape,
                ' ' => ConsoleKey.Spacebar,
                >= 'a' and <= 'z' => (ConsoleKey)(c - 'a' + (int)ConsoleKey.A),
                >= 'A' and <= 'Z' => (ConsoleKey)c,
                >= '0' and <= '9' => (ConsoleKey)c,
                _ => (ConsoleKey)0,
            };
            bool shift = c >= 'A' && c <= 'Z';
            bool ctrl = c >= 1 && c <= 26 && c != '\r' && c != '\n' && c != '\t' && c != '\b';
            if (ctrl) key = (ConsoleKey)(c - 1 + (int)ConsoleKey.A);
            var info = new ConsoleKeyInfo(c, key, shift, false, ctrl);
            if (!intercept) Console.Write(c);
            return info;
        }

        public static Encoding RemovePreamble(Encoding encoding)
        {
            if (encoding.GetPreamble().Length == 0) return encoding;
            long outside = Lasting.Begin();
            Encoding made = encoding.CodePage == 65001 ? new UTF8Encoding(false)
                : encoding.CodePage == 1201 ? new UnicodeEncoding(true, false)
                : encoding.CodePage == UnicodeCodePage ? new UnicodeEncoding(false, false)
                : encoding;
            Lasting.End(outside);
            return made;
        }

        public static void SetConsoleInputEncoding(Encoding encoding) { }
        public static void SetConsoleOutputEncoding(Encoding encoding) { }

        public static Stream OpenStandard(int standard, bool read, bool useFileApis) =>
            new ConsoleStream(standard, read, true);

        public static void SetCancelHandler(bool add) { }
    }

    sealed unsafe class ConsoleStream : Stream
    {
        readonly int _fd;
        bool _canRead, _canWrite;

        public ConsoleStream(nint handle, bool read, bool useFileApis)
        {
            _fd = (int)handle;
            _canRead = read;
            _canWrite = !read;
        }

        public override bool CanRead => _canRead;
        public override bool CanWrite => _canWrite;
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException("Stream does not support seeking.");

        public override long Position
        {
            get => throw new NotSupportedException("Stream does not support seeking.");
            set => throw new NotSupportedException("Stream does not support seeking.");
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("Stream does not support seeking.");
        public override void SetLength(long value) => throw new NotSupportedException("Stream does not support seeking.");

        public override void Flush()
        {
            if (!_canWrite) throw new NotSupportedException("Stream does not support writing.");
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (!_canRead) throw new NotSupportedException("Stream does not support reading.");
            if (count == 0) return 0;
            fixed (byte* start = buffer) return ConsolePal.ReadBytes(_fd, start + offset, count);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (!_canWrite) throw new NotSupportedException("Stream does not support writing.");
            if (count == 0) return;
            fixed (byte* start = buffer) ConsolePal.WriteAll(_fd, start + offset, count);
        }

        protected override void Dispose(bool disposing)
        {
            _canRead = false;
            _canWrite = false;
        }
    }
}

#endif
