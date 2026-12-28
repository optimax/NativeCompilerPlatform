// Console's terminal members natively (TO-DO "Native C#: Console's Terminal Members"), as .NET's ConsolePal on Windows:
// the screen buffer's colors, cursor, window and size read and set through the console's functions (on the standard
// output, else the error, else the input, as .NET tries them), keys read as the console's input records, whether each
// standard handle is redirected, the encodings of the console's code pages, the standard handles as streams, and Ctrl+C
// and Ctrl+Break given to Console.CancelKeyPress. Where no handle is a console's (the output redirected), the colors read
// as .NET's defaults and setting them does nothing, and the other members throw the Windows error .NET throws.
#nullable enable
#if !UNIX

namespace NativeCore
{
    using System;
    using System.IO;
    using System.Text;

    static unsafe class ConsolePal
    {
        const nint InvalidHandle = -1;
        const int ErrorInvalidHandle = 6, ErrorBrokenPipe = 109, ErrorInsufficientBuffer = 122, ErrorNoData = 232;
        public const int UnicodeCodePage = 1200;
        const string BufferBoundaries = "The value must be greater than or equal to zero and less than the console's buffer size in that dimension.";
        const string InvalidColor = "The ConsoleColor enum value was not defined on that enum. Please use a defined color from the enum.";

        /// <summary>CONSOLE_SCREEN_BUFFER_INFO: the buffer's size, the cursor, the attributes, the window and its largest size.</summary>
        struct BufferInfo
        {
            public short SizeX, SizeY, CursorX, CursorY, Attributes, Left, Top, Right, Bottom, MaxX, MaxY;
        }

        /// <summary>INPUT_RECORD with its KEY_EVENT_RECORD: 20 bytes.</summary>
        struct InputRecord
        {
            public ushort EventType, Padding;
            public int KeyDown;
            public ushort RepeatCount, VirtualKeyCode, VirtualScanCode;
            public char UnicodeChar;
            public uint ControlKeyState;
        }

        const ushort KeyEvent = 1;
        const uint RightAltPressed = 1, LeftAltPressed = 2, RightCtrlPressed = 4, LeftCtrlPressed = 8, ShiftPressed = 0x10;

        // The console's lock (encodings, writers, CancelKeyPress), ReadKey's, and a key's repeats still to give.
        static nint s_lock, s_readKeyLock;
        static InputRecord s_cachedInputRecord;
        // The output's colors when first read, which ResetColor sets again.
        static bool s_haveReadDefaultColors;
        static byte s_defaultColors;

        public static nint InputHandle => Kernel32.GetStdHandle(Kernel32.StdInput);
        public static nint OutputHandle => Kernel32.GetStdHandle(Kernel32.StdOutput);
        public static nint ErrorHandle => Kernel32.GetStdHandle(Kernel32.StdError);

        public static void Enter()
        {
            fixed (nint* l = &s_lock) Kernel32.AcquireSRWLockExclusive(l);
        }

        public static void Exit()
        {
            fixed (nint* l = &s_lock) Kernel32.ReleaseSRWLockExclusive(l);
        }

        static Exception LastFailure() => Kernel32.Win32Failure((int)Kernel32.GetLastError());

        static uint Coord(int x, int y) => (uint)(ushort)(short)x | ((uint)(ushort)(short)y << 16);

        /// <summary>
        /// The screen buffer's information from the output, else the error, else the input; with none a console's, the error
        /// thrown, unless asked not to and it is ERROR_INVALID_HANDLE (succeeded false). The first read keeps the colors.
        /// </summary>
        static BufferInfo GetBufferInfo(bool throwOnNoConsole, out bool succeeded)
        {
            succeeded = false;
            BufferInfo info = default;
            nint output = OutputHandle;
            if (output == InvalidHandle)
            {
                if (throwOnNoConsole) throw new IOException("There is no console.");
                return info;
            }
            if (Kernel32.GetConsoleScreenBufferInfo(output, (byte*)&info) == 0 && Kernel32.GetConsoleScreenBufferInfo(ErrorHandle, (byte*)&info) == 0
                && Kernel32.GetConsoleScreenBufferInfo(InputHandle, (byte*)&info) == 0)
            {
                int error = (int)Kernel32.GetLastError();
                if (error == ErrorInvalidHandle && !throwOnNoConsole) return info;
                throw Kernel32.Win32Failure(error);
            }
            if (!s_haveReadDefaultColors)
            {
                s_defaultColors = (byte)(info.Attributes & 0xFF);
                s_haveReadDefaultColors = true;
            }
            succeeded = true;
            return info;
        }

        static BufferInfo GetBufferInfo() => GetBufferInfo(true, out _);

        /// <summary>A color's attribute bits, the background's shifted; one beyond the sixteen is .NET's ArgumentException.</summary>
        public static int ColorAttribute(ConsoleColor color, bool isBackground)
        {
            if ((((int)color) & ~0xF) != 0) throw new ArgumentException(InvalidColor);
            return isBackground ? (int)color << 4 : (int)color;
        }

        public static ConsoleColor ForegroundColor
        {
            get
            {
                var info = GetBufferInfo(false, out bool succeeded);
                return succeeded ? (ConsoleColor)(info.Attributes & 0x0F) : ConsoleColor.Gray;
            }
            set => SetColor(ColorAttribute(value, false), 0x0F);
        }

        public static ConsoleColor BackgroundColor
        {
            get
            {
                var info = GetBufferInfo(false, out bool succeeded);
                return succeeded ? (ConsoleColor)((info.Attributes & 0xF0) >> 4) : ConsoleColor.Black;
            }
            set => SetColor(ColorAttribute(value, true), 0xF0);
        }

        /// <summary>The output's attributes with the bits of a mask replaced; nothing without a console, and its failure ignored, as .NET's.</summary>
        static void SetColor(int color, int mask)
        {
            var info = GetBufferInfo(false, out bool succeeded);
            if (!succeeded) return;
            Kernel32.SetConsoleTextAttribute(OutputHandle, (ushort)(((ushort)info.Attributes & ~mask) | color));
        }

        public static void ResetColor()
        {
            if (!s_haveReadDefaultColors)
            {
                GetBufferInfo(false, out bool succeeded);
                if (!succeeded) return;
            }
            Kernel32.SetConsoleTextAttribute(OutputHandle, s_defaultColors);
        }

        public static void Clear()
        {
            nint output = OutputHandle;
            if (output == InvalidHandle) throw new IOException("There is no console.");
            var info = GetBufferInfo();
            uint size = (uint)(info.SizeX * info.SizeY);
            uint written;
            if (Kernel32.FillConsoleOutputCharacterW(output, ' ', size, 0, &written) == 0) throw LastFailure();
            if (Kernel32.FillConsoleOutputAttribute(output, (ushort)info.Attributes, size, 0, &written) == 0) throw LastFailure();
            if (Kernel32.SetConsoleCursorPosition(output, 0) == 0) throw LastFailure();
        }

        public static void SetCursorPosition(int left, int top)
        {
            if (Kernel32.SetConsoleCursorPosition(OutputHandle, Coord(left, top)) != 0) return;
            int error = (int)Kernel32.GetLastError();
            var info = GetBufferInfo();
            if (left >= info.SizeX) throw new ArgumentOutOfRangeException(nameof(left), left, BufferBoundaries);
            if (top >= info.SizeY) throw new ArgumentOutOfRangeException(nameof(top), top, BufferBoundaries);
            throw Kernel32.Win32Failure(error);
        }

        public static (int Left, int Top) GetCursorPosition()
        {
            var info = GetBufferInfo();
            return (info.CursorX, info.CursorY);
        }

        public static int CursorLeft => GetBufferInfo().CursorX;

        public static int CursorTop => GetBufferInfo().CursorY;

        /// <summary>CONSOLE_CURSOR_INFO: its size in percent, and whether it is visible.</summary>
        static void CursorInfo(uint* info)
        {
            if (Kernel32.GetConsoleCursorInfo(OutputHandle, info) == 0) throw LastFailure();
        }

        public static bool CursorVisible
        {
            get
            {
                uint* info = stackalloc uint[2];
                CursorInfo(info);
                return info[1] != 0;
            }
            set
            {
                uint* info = stackalloc uint[2];
                CursorInfo(info);
                info[1] = value ? 1u : 0u;
                if (Kernel32.SetConsoleCursorInfo(OutputHandle, info) == 0) throw LastFailure();
            }
        }

        public static int CursorSize
        {
            get
            {
                uint* info = stackalloc uint[2];
                CursorInfo(info);
                return (int)info[0];
            }
            set
            {
                if (value < 1 || value > 100) throw new ArgumentOutOfRangeException(nameof(value), value, "The cursor size is invalid. It must be a percentage between 1 and 100.");
                uint* info = stackalloc uint[2];
                CursorInfo(info);
                info[0] = (uint)value;
                if (Kernel32.SetConsoleCursorInfo(OutputHandle, info) == 0) throw LastFailure();
            }
        }

        /// <summary>The console's title: read again into a buffer twice as large while it fills one, as .NET's.</summary>
        public static string Title
        {
            get
            {
                int capacity = 256;
                while (true)
                {
                    var buffer = new char[capacity];
                    uint result;
                    // .NET clears the last error before the call, so that an empty title, which sets none, reads as one.
                    Kernel32.SetLastError(0);
                    fixed (char* chars = buffer) result = Kernel32.GetConsoleTitleW(chars, (uint)capacity);
                    if (result == 0)
                    {
                        int error = (int)Kernel32.GetLastError();
                        if (error == ErrorInsufficientBuffer)
                        {
                            capacity *= 2;
                            continue;
                        }
                        if (error == 0) return "";
                        throw Kernel32.Win32Failure(error);
                    }
                    if (result >= capacity - 1)
                    {
                        capacity *= 2;
                        continue;
                    }
                    return new string(buffer, 0, (int)result);
                }
            }
            set
            {
                var text = Kernel32.Text(value);
                fixed (char* chars = text)
                    if (Kernel32.SetConsoleTitleW(chars) == 0) throw LastFailure();
            }
        }

        public static int WindowWidth
        {
            get
            {
                var info = GetBufferInfo();
                return info.Right - info.Left + 1;
            }
        }

        public static int WindowHeight
        {
            get
            {
                var info = GetBufferInfo();
                return info.Bottom - info.Top + 1;
            }
        }

        public static int WindowLeft => GetBufferInfo().Left;

        public static int WindowTop => GetBufferInfo().Top;

        public static int BufferWidth => GetBufferInfo().SizeX;

        public static int BufferHeight => GetBufferInfo().SizeY;

        public static int LargestWindowWidth => (short)(Kernel32.GetLargestConsoleWindowSize(OutputHandle) & 0xFFFF);

        public static int LargestWindowHeight => (short)(Kernel32.GetLargestConsoleWindowSize(OutputHandle) >> 16);

        public static void SetBufferSize(int width, int height)
        {
            var info = GetBufferInfo();
            const string Less = "The console buffer size must not be less than the current size and position of the console window, nor greater than or equal to short.MaxValue.";
            if (width < info.Right + 1 || width >= short.MaxValue) throw new ArgumentOutOfRangeException(nameof(width), width, Less);
            if (height < info.Bottom + 1 || height >= short.MaxValue) throw new ArgumentOutOfRangeException(nameof(height), height, Less);
            if (Kernel32.SetConsoleScreenBufferSize(OutputHandle, Coord(width, height)) == 0) throw LastFailure();
        }

        /// <summary>
        /// The window's size, its position kept: the buffer grown first where the window would not fit it, and shrunk back if the
        /// window cannot be set; with the output redirected, .NET's IOException first.
        /// </summary>
        public static void SetWindowSize(int width, int height)
        {
            if (Console.IsOutputRedirected) throw new IOException("Cannot set window size when console output has been redirected.");
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width, nameof(width));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height, nameof(height));
            var info = GetBufferInfo();
            const string Largest = "The value must be less than the console's current maximum window size of {0} in that dimension. Note that this value depends on screen resolution and the console font.";
            bool resizeBuffer = false;
            int sizeX = info.SizeX, sizeY = info.SizeY;
            if (info.SizeX < info.Left + width)
            {
                if (info.Left >= short.MaxValue - width) throw new ArgumentOutOfRangeException(nameof(width), string.Format(Largest, short.MaxValue - width));
                sizeX = info.Left + width;
                resizeBuffer = true;
            }
            if (info.SizeY < info.Top + height)
            {
                if (info.Top >= short.MaxValue - height) throw new ArgumentOutOfRangeException(nameof(height), string.Format(Largest, short.MaxValue - height));
                sizeY = info.Top + height;
                resizeBuffer = true;
            }
            if (resizeBuffer && Kernel32.SetConsoleScreenBufferSize(OutputHandle, Coord(sizeX, sizeY)) == 0) throw LastFailure();
            short* window = stackalloc short[4];
            window[0] = info.Left;
            window[1] = info.Top;
            window[2] = (short)(info.Left + width - 1);
            window[3] = (short)(info.Top + height - 1);
            if (Kernel32.SetConsoleWindowInfo(OutputHandle, 1, window) != 0) return;
            int error = (int)Kernel32.GetLastError();
            if (resizeBuffer) Kernel32.SetConsoleScreenBufferSize(OutputHandle, Coord(info.SizeX, info.SizeY));
            uint bounds = Kernel32.GetLargestConsoleWindowSize(OutputHandle);
            int largestX = (short)(bounds & 0xFFFF), largestY = (short)(bounds >> 16);
            // .NET formats its text with the largest size, which the text does not show.
            const string TooLarge = "The new console window size would force the console buffer size to be too large.";
            if (width > largestX) throw new ArgumentOutOfRangeException(nameof(width), width, TooLarge);
            if (height > largestY) throw new ArgumentOutOfRangeException(nameof(height), height, TooLarge);
            throw Kernel32.Win32Failure(error);
        }

        public static void SetWindowPosition(int left, int top)
        {
            var info = GetBufferInfo();
            const string Position = "The window position must be set such that the current window size fits within the console's buffer, and the numbers must not be negative.";
            int newRight = left + info.Right - info.Left;
            if (left < 0 || newRight > info.SizeX - 1 || newRight < left) throw new ArgumentOutOfRangeException(nameof(left), left, Position);
            int newBottom = top + info.Bottom - info.Top;
            if (top < 0 || newBottom > info.SizeY - 1 || newBottom < top) throw new ArgumentOutOfRangeException(nameof(top), top, Position);
            short* window = stackalloc short[4];
            window[0] = (short)left;
            window[1] = (short)top;
            window[2] = (short)newRight;
            window[3] = (short)newBottom;
            if (Kernel32.SetConsoleWindowInfo(OutputHandle, 1, window) == 0) throw LastFailure();
        }

        /// <summary>A rectangle of the buffer moved: read, its place filled with a char in two colors, then written where it goes, as .NET's.</summary>
        public static void MoveBufferArea(int sourceLeft, int sourceTop, int sourceWidth, int sourceHeight, int targetLeft, int targetTop,
            char sourceChar, ConsoleColor sourceForeColor, ConsoleColor sourceBackColor)
        {
            if (sourceForeColor < ConsoleColor.Black || sourceForeColor > ConsoleColor.White) throw new ArgumentException(InvalidColor, nameof(sourceForeColor));
            if (sourceBackColor < ConsoleColor.Black || sourceBackColor > ConsoleColor.White) throw new ArgumentException(InvalidColor, nameof(sourceBackColor));
            var info = GetBufferInfo();
            int sizeX = info.SizeX, sizeY = info.SizeY;
            if (sourceLeft < 0 || sourceLeft > sizeX) throw new ArgumentOutOfRangeException(nameof(sourceLeft), sourceLeft, BufferBoundaries);
            if (sourceTop < 0 || sourceTop > sizeY) throw new ArgumentOutOfRangeException(nameof(sourceTop), sourceTop, BufferBoundaries);
            if (sourceWidth < 0 || sourceWidth > sizeX - sourceLeft) throw new ArgumentOutOfRangeException(nameof(sourceWidth), sourceWidth, BufferBoundaries);
            if (sourceHeight < 0 || sourceTop > sizeY - sourceHeight) throw new ArgumentOutOfRangeException(nameof(sourceHeight), sourceHeight, BufferBoundaries);
            if (targetLeft < 0 || targetLeft > sizeX) throw new ArgumentOutOfRangeException(nameof(targetLeft), targetLeft, BufferBoundaries);
            if (targetTop < 0 || targetTop > sizeY) throw new ArgumentOutOfRangeException(nameof(targetTop), targetTop, BufferBoundaries);
            if (sourceWidth == 0 || sourceHeight == 0) return;
            // CHAR_INFO: a char and its attributes, one uint each.
            var data = new uint[sourceWidth * sourceHeight];
            uint size = Coord(sourceWidth, sourceHeight);
            short* region = stackalloc short[4];
            region[0] = (short)sourceLeft;
            region[1] = (short)sourceTop;
            region[2] = (short)(sourceLeft + sourceWidth - 1);
            region[3] = (short)(sourceTop + sourceHeight - 1);
            nint output = OutputHandle;
            fixed (uint* cells = data)
                if (Kernel32.ReadConsoleOutputW(output, cells, size, 0, region) == 0) throw LastFailure();
            ushort attributes = (ushort)(ColorAttribute(sourceBackColor, true) | ColorAttribute(sourceForeColor, false));
            uint written;
            for (int i = sourceTop; i < sourceTop + sourceHeight; i++)
            {
                if (Kernel32.FillConsoleOutputCharacterW(output, sourceChar, (uint)sourceWidth, Coord(sourceLeft, i), &written) == 0) throw LastFailure();
                if (Kernel32.FillConsoleOutputAttribute(output, attributes, (uint)sourceWidth, Coord(sourceLeft, i), &written) == 0) throw LastFailure();
            }
            region[0] = (short)targetLeft;
            region[1] = (short)targetTop;
            region[2] = (short)(targetLeft + sourceWidth);
            region[3] = (short)(targetTop + sourceHeight);
            fixed (uint* cells = data) Kernel32.WriteConsoleOutputW(output, cells, size, 0, region);
        }

        public static bool TreatControlCAsInput
        {
            get
            {
                nint input = InputHandle;
                if (input == InvalidHandle) throw new IOException("There is no console.");
                uint mode;
                if (Kernel32.GetConsoleMode(input, &mode) == 0) throw LastFailure();
                // ENABLE_PROCESSED_INPUT
                return (mode & 1) == 0;
            }
            set
            {
                nint input = InputHandle;
                if (input == InvalidHandle) throw new IOException("There is no console.");
                uint mode;
                if (Kernel32.GetConsoleMode(input, &mode) == 0) throw LastFailure();
                mode = value ? mode & ~1u : mode | 1u;
                if (Kernel32.SetConsoleMode(input, mode) == 0) throw LastFailure();
            }
        }

        static bool IsKeyDownEvent(InputRecord record) => record.EventType == KeyEvent && record.KeyDown != 0;

        /// <summary>Shift, Control, Alt, Caps Lock, Num Lock and Scroll Lock, which ReadKey and KeyAvailable pass over.</summary>
        static bool IsModKey(InputRecord record)
        {
            int key = record.VirtualKeyCode;
            return (key >= 0x10 && key <= 0x12) || key == 0x14 || key == 0x90 || key == 0x91;
        }

        static bool IsAltKeyDown(InputRecord record) => (record.ControlKeyState & (LeftAltPressed | RightAltPressed)) != 0;

        /// <summary>Whether a key is waiting: the events before it that are not a key pressed, or are a modifier's, read and dropped.</summary>
        public static bool KeyAvailable
        {
            get
            {
                if (s_cachedInputRecord.EventType == KeyEvent) return true;
                InputRecord record;
                uint read;
                while (true)
                {
                    if (Kernel32.PeekConsoleInputW(InputHandle, (byte*)&record, 1, &read) == 0)
                    {
                        int error = (int)Kernel32.GetLastError();
                        if (error == ErrorInvalidHandle)
                            throw new InvalidOperationException("Cannot see if a key has been pressed when either application does not have a console or when console input has been redirected from a file. Try Console.In.Peek.");
                        throw Kernel32.Win32Failure(error);
                    }
                    if (read == 0) return false;
                    if (!IsKeyDownEvent(record) || IsModKey(record))
                    {
                        if (Kernel32.ReadConsoleInputW(InputHandle, (byte*)&record, 1, &read) == 0) throw LastFailure();
                    }
                    else return true;
                }
            }
        }

        /// <summary>
        /// The next key pressed, as .NET reads it: modifiers alone, keys released (but Alt's, which ends an Alt+NumPad char) and the
        /// keys of an Alt+NumPad sequence passed over; a key repeated given again from the record kept; shown unless intercepted.
        /// </summary>
        public static ConsoleKeyInfo ReadKey(bool intercept)
        {
            InputRecord record;
            fixed (nint* l = &s_readKeyLock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
                try
                {
                    if (s_cachedInputRecord.EventType == KeyEvent)
                    {
                        record = s_cachedInputRecord;
                        if (s_cachedInputRecord.RepeatCount == 0) s_cachedInputRecord.EventType = 0;
                        else s_cachedInputRecord.RepeatCount = (ushort)(s_cachedInputRecord.RepeatCount - 1);
                    }
                    else
                    {
                        while (true)
                        {
                            uint read;
                            if (Kernel32.ReadConsoleInputW(InputHandle, (byte*)&record, 1, &read) == 0 || read == 0)
                                throw new InvalidOperationException("Cannot read keys when either application does not have a console or when console input has been redirected. Try Console.Read.");
                            ushort keyCode = record.VirtualKeyCode;
                            if (!IsKeyDownEvent(record) && keyCode != 0x12) continue;
                            if (record.UnicodeChar == '\0' && IsModKey(record)) continue;
                            var key = (ConsoleKey)keyCode;
                            if (IsAltKeyDown(record) && ((key >= ConsoleKey.NumPad0 && key <= ConsoleKey.NumPad9) || key == ConsoleKey.Clear || key == ConsoleKey.Insert
                                || (key >= ConsoleKey.PageUp && key <= ConsoleKey.DownArrow)))
                                continue;
                            if (record.RepeatCount > 1)
                            {
                                record.RepeatCount = (ushort)(record.RepeatCount - 1);
                                s_cachedInputRecord = record;
                            }
                            break;
                        }
                    }
                }
                finally
                {
                    Kernel32.ReleaseSRWLockExclusive(l);
                }
            }
            uint state = record.ControlKeyState;
            var info = new ConsoleKeyInfo(record.UnicodeChar, (ConsoleKey)record.VirtualKeyCode, (state & ShiftPressed) != 0,
                (state & (LeftAltPressed | RightAltPressed)) != 0, (state & (LeftCtrlPressed | RightCtrlPressed)) != 0);
            if (!intercept) Console.Write(record.UnicodeChar);
            return info;
        }

        /// <summary>Whether a standard handle is not a console's: not a char device, or one GetConsoleMode refuses (the null device).</summary>
        public static bool IsHandleRedirected(nint handle)
        {
            // FILE_TYPE_CHAR
            if ((Kernel32.GetFileType(handle) & 2) != 2) return true;
            uint mode;
            return Kernel32.GetConsoleMode(handle, &mode) == 0;
        }

        /// <summary>
        /// The encoding of a console's code page, as .NET's: the one Encoding has (UTF-8's with its preamble), else one by
        /// Windows' conversions (OSEncoding).
        /// </summary>
        public static Encoding EncodingOf(uint codePage)
        {
            try
            {
                return Encoding.GetEncoding((int)codePage);
            }
            catch (NotSupportedException) { }
            long outside = Lasting.Begin();
            var made = new OSEncoding((int)codePage);
            Lasting.End(outside);
            return made;
        }

        /// <summary>An encoding that writes no preamble, as the console's writers and readers take theirs (.NET's RemovePreamble); made lasting.</summary>
        public static Encoding RemovePreamble(Encoding encoding)
        {
            if (encoding.GetPreamble().Length == 0) return encoding;
            long outside = Lasting.Begin();
            Encoding made = encoding.CodePage == 65001 ? new UTF8Encoding(false) : encoding.CodePage == 1201 ? new UnicodeEncoding(true, false)
                : encoding.CodePage == UnicodeCodePage ? new UnicodeEncoding(false, false) : encoding;
            Lasting.End(outside);
            return made;
        }

        public static void SetConsoleInputEncoding(Encoding encoding)
        {
            if (encoding.CodePage != UnicodeCodePage && Kernel32.SetConsoleCP((uint)encoding.CodePage) == 0) throw LastFailure();
        }

        public static void SetConsoleOutputEncoding(Encoding encoding)
        {
            if (encoding.CodePage != UnicodeCodePage && Kernel32.SetConsoleOutputCP((uint)encoding.CodePage) == 0) throw LastFailure();
        }

        /// <summary>
        /// A standard handle as a stream, as .NET's: Stream.Null for no handle, or an output one that cannot be written; through
        /// the console's own functions for UTF-16 at a console, else its bytes.
        /// </summary>
        public static Stream OpenStandard(int standard, bool read, bool useFileApis)
        {
            nint handle = Kernel32.GetStdHandle(standard);
            byte junk = 0;
            uint written;
            if (handle == 0 || handle == InvalidHandle || (!read && Kernel32.WriteFile(handle, &junk, 0, &written, 0) == 0)) return Stream.Null;
            return new ConsoleStream(handle, read, useFileApis);
        }

        /// <summary>Registers or unregisters the handler of Ctrl+C and Ctrl+Break, which gives them to Console.CancelKeyPress.</summary>
        public static void SetCancelHandler(bool add)
        {
            delegate* unmanaged<uint, int> handler = &CtrlHandler;
            if (Kernel32.SetConsoleCtrlHandler(handler, add ? 1 : 0) == 0) throw LastFailure();
        }

        /// <summary>
        /// The system's call on Ctrl+C (0) or Ctrl+Break (1), on a thread of its own: Console.CancelKeyPress's handlers run, and
        /// the process goes on when they cancel it; else the next handler, the system's, ends it. Other events are not handled.
        /// An exception escaping a handler is unhandled, reported as .NET reports it.
        /// </summary>
        [System.Runtime.InteropServices.UnmanagedCallersOnly]
        static int CtrlHandler(uint type)
        {
            if (type > 1) return 0;
            try
            {
                return Console.Cancelled(type == 0 ? ConsoleSpecialKey.ControlC : ConsoleSpecialKey.ControlBreak) ? 1 : 0;
            }
            catch (Exception e)
            {
                Kernel32.ExitProcess(unchecked((uint)Startup.Unhandled(e)));
            }
            return 0;
        }
    }

    /// <summary>
    /// A code page's encoding by Windows' conversions (MultiByteToWideChar, WideCharToMultiByte), as .NET's OSEncoding: what
    /// Console's encodings are for a console's code page Encoding has none of, named "Codepage - " and its number.
    /// </summary>
    sealed unsafe class OSEncoding : Encoding
    {
        public OSEncoding(int codePage) : base(codePage) { }

        public override string WebName => "Codepage - " + Number.Format(CodePage);

        public override string EncodingName => WebName;

        public override int GetByteCount(char[] chars, int index, int count)
        {
            CheckRange(chars, nameof(chars), index, count, nameof(index), nameof(count));
            if (count == 0) return 0;
            fixed (char* start = chars) return Kernel32.WideCharToMultiByte((uint)CodePage, 0, start + index, count, null, 0, 0, 0);
        }

        public override int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            CheckRange(chars, nameof(chars), charIndex, charCount, nameof(charIndex), nameof(charCount));
            CheckOutput(bytes, nameof(bytes), byteIndex, nameof(byteIndex), GetByteCount(chars, charIndex, charCount));
            if (charCount == 0) return 0;
            fixed (char* start = chars)
            fixed (byte* output = bytes)
                return Kernel32.WideCharToMultiByte((uint)CodePage, 0, start + charIndex, charCount, output + byteIndex, bytes.Length - byteIndex, 0, 0);
        }

        public override int GetCharCount(byte[] bytes, int index, int count)
        {
            CheckRange(bytes, nameof(bytes), index, count, nameof(index), nameof(count));
            if (count == 0) return 0;
            fixed (byte* start = bytes) return Kernel32.MultiByteToWideChar((uint)CodePage, 0, start + index, count, null, 0);
        }

        public override int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
        {
            CheckRange(bytes, nameof(bytes), byteIndex, byteCount, nameof(byteIndex), nameof(byteCount));
            CheckOutput(chars, nameof(chars), charIndex, nameof(charIndex), GetCharCount(bytes, byteIndex, byteCount));
            if (byteCount == 0) return 0;
            fixed (byte* start = bytes)
            fixed (char* output = chars)
                return Kernel32.MultiByteToWideChar((uint)CodePage, 0, start + byteIndex, byteCount, output + charIndex, chars.Length - charIndex);
        }

        public override int GetMaxByteCount(int charCount) => charCount * 14;

        public override int GetMaxCharCount(int byteCount) => byteCount * 4;
    }

    /// <summary>
    /// A standard handle as a stream, as .NET's console stream: bytes read and written by ReadFile and WriteFile, or as UTF-16
    /// by ReadConsoleW and WriteConsoleW; a pipe closed reads as its end and takes writes silently. It cannot seek.
    /// </summary>
    sealed unsafe class ConsoleStream : Stream
    {
        readonly nint _handle;
        readonly bool _useFileApis;
        bool _canRead, _canWrite;

        public ConsoleStream(nint handle, bool read, bool useFileApis)
        {
            _handle = handle;
            _canRead = read;
            _canWrite = !read;
            _useFileApis = useFileApis;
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
            uint read;
            int done;
            fixed (byte* start = buffer)
                done = _useFileApis ? Kernel32.ReadFile(_handle, start + offset, (uint)count, &read, 0) : Kernel32.ReadConsoleW(_handle, (char*)(start + offset), (uint)(count / 2), &read, 0);
            if (done == 0)
            {
                int error = (int)Kernel32.GetLastError();
                if (error == 109 || error == 232) return 0;
                throw Kernel32.Win32Failure(error);
            }
            return _useFileApis ? (int)read : (int)read * 2;
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);
            if (!_canWrite) throw new NotSupportedException("Stream does not support writing.");
            while (count > 0)
            {
                uint written;
                int done;
                fixed (byte* start = buffer)
                    done = _useFileApis ? Kernel32.WriteFile(_handle, start + offset, (uint)count, &written, 0) : Kernel32.WriteConsoleW(_handle, (char*)(start + offset), (uint)(count / 2), &written, 0);
                if (done == 0)
                {
                    int error = (int)Kernel32.GetLastError();
                    if (error == 109 || error == 232) return;
                    throw Kernel32.Win32Failure(error);
                }
                if (!_useFileApis) written *= 2;
                if (written == 0) return;
                offset += (int)written;
                count -= (int)written;
            }
        }

        protected override void Dispose(bool disposing)
        {
            _canRead = false;
            _canWrite = false;
        }
    }
}
#endif
