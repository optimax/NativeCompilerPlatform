// The console's types (TO-DO "Native C#: Console's Terminal Members"), as .NET's: ConsoleColor, ConsoleKey (its values
// Windows' virtual-key codes), ConsoleModifiers and ConsoleSpecialKey with .NET's members and values, ConsoleKeyInfo,
// and Console.CancelKeyPress's arguments and handler; and System.EventArgs, which they derive from, and System.EventHandler.
#nullable enable

namespace System
{
    /// <summary>The base of events' arguments, as .NET's; Empty is made when first read.</summary>
    public class EventArgs
    {
        static EventArgs? s_empty;

        public EventArgs() { }

        public static EventArgs Empty
        {
            get
            {
                if (s_empty == null) { long outside = NativeCore.Lasting.Begin(); s_empty = new EventArgs(); NativeCore.Lasting.End(outside); }
                return s_empty;
            }
        }
    }

    /// <summary>.NET's handler of an event without data, of the core's EventArgs (Component's Disposed; TO-DO "Native C#: FileSystemWatcher's Site and SynchronizingObject").</summary>
    public delegate void EventHandler(object? sender, EventArgs e);

    public enum ConsoleColor
    {
        Black = 0,
        DarkBlue = 1,
        DarkGreen = 2,
        DarkCyan = 3,
        DarkRed = 4,
        DarkMagenta = 5,
        DarkYellow = 6,
        Gray = 7,
        DarkGray = 8,
        Blue = 9,
        Green = 10,
        Cyan = 11,
        Red = 12,
        Magenta = 13,
        Yellow = 14,
        White = 15,
    }

    public enum ConsoleKey
    {
        None = 0,
        Backspace = 8,
        Tab = 9,
        Clear = 12,
        Enter = 13,
        Pause = 19,
        Escape = 27,
        Spacebar = 32,
        PageUp = 33,
        PageDown = 34,
        End = 35,
        Home = 36,
        LeftArrow = 37,
        UpArrow = 38,
        RightArrow = 39,
        DownArrow = 40,
        Select = 41,
        Print = 42,
        Execute = 43,
        PrintScreen = 44,
        Insert = 45,
        Delete = 46,
        Help = 47,
        D0 = 48,
        D1 = 49,
        D2 = 50,
        D3 = 51,
        D4 = 52,
        D5 = 53,
        D6 = 54,
        D7 = 55,
        D8 = 56,
        D9 = 57,
        A = 65,
        B = 66,
        C = 67,
        D = 68,
        E = 69,
        F = 70,
        G = 71,
        H = 72,
        I = 73,
        J = 74,
        K = 75,
        L = 76,
        M = 77,
        N = 78,
        O = 79,
        P = 80,
        Q = 81,
        R = 82,
        S = 83,
        T = 84,
        U = 85,
        V = 86,
        W = 87,
        X = 88,
        Y = 89,
        Z = 90,
        LeftWindows = 91,
        RightWindows = 92,
        Applications = 93,
        Sleep = 95,
        NumPad0 = 96,
        NumPad1 = 97,
        NumPad2 = 98,
        NumPad3 = 99,
        NumPad4 = 100,
        NumPad5 = 101,
        NumPad6 = 102,
        NumPad7 = 103,
        NumPad8 = 104,
        NumPad9 = 105,
        Multiply = 106,
        Add = 107,
        Separator = 108,
        Subtract = 109,
        Decimal = 110,
        Divide = 111,
        F1 = 112,
        F2 = 113,
        F3 = 114,
        F4 = 115,
        F5 = 116,
        F6 = 117,
        F7 = 118,
        F8 = 119,
        F9 = 120,
        F10 = 121,
        F11 = 122,
        F12 = 123,
        F13 = 124,
        F14 = 125,
        F15 = 126,
        F16 = 127,
        F17 = 128,
        F18 = 129,
        F19 = 130,
        F20 = 131,
        F21 = 132,
        F22 = 133,
        F23 = 134,
        F24 = 135,
        BrowserBack = 166,
        BrowserForward = 167,
        BrowserRefresh = 168,
        BrowserStop = 169,
        BrowserSearch = 170,
        BrowserFavorites = 171,
        BrowserHome = 172,
        VolumeMute = 173,
        VolumeDown = 174,
        VolumeUp = 175,
        MediaNext = 176,
        MediaPrevious = 177,
        MediaStop = 178,
        MediaPlay = 179,
        LaunchMail = 180,
        LaunchMediaSelect = 181,
        LaunchApp1 = 182,
        LaunchApp2 = 183,
        Oem1 = 186,
        OemPlus = 187,
        OemComma = 188,
        OemMinus = 189,
        OemPeriod = 190,
        Oem2 = 191,
        Oem3 = 192,
        Oem4 = 219,
        Oem5 = 220,
        Oem6 = 221,
        Oem7 = 222,
        Oem8 = 223,
        Oem102 = 226,
        Process = 229,
        Packet = 231,
        Attention = 246,
        CrSel = 247,
        ExSel = 248,
        EraseEndOfFile = 249,
        Play = 250,
        Zoom = 251,
        NoName = 252,
        Pa1 = 253,
        OemClear = 254,
    }

    [Flags]
    public enum ConsoleModifiers
    {
        None = 0,
        Alt = 1,
        Shift = 2,
        Control = 4,
    }

    public enum ConsoleSpecialKey
    {
        ControlC = 0,
        ControlBreak = 1,
    }

    /// <summary>A key pressed, as Console.ReadKey gives it: its char, its key and the modifiers held, as .NET's.</summary>
    public readonly struct ConsoleKeyInfo : IEquatable<ConsoleKeyInfo>
    {
        readonly char _keyChar;
        readonly ConsoleKey _key;
        readonly ConsoleModifiers _mods;

        public ConsoleKeyInfo(char keyChar, ConsoleKey key, bool shift, bool alt, bool control)
        {
            // .NET limits a key to 0 to 255, without asking whether ConsoleKey names it.
            if ((int)key < 0 || (int)key > 255) throw new ArgumentOutOfRangeException(nameof(key), "Console key values must be between 0 and 255 inclusive.");
            _keyChar = keyChar;
            _key = key;
            _mods = 0;
            if (shift) _mods |= ConsoleModifiers.Shift;
            if (alt) _mods |= ConsoleModifiers.Alt;
            if (control) _mods |= ConsoleModifiers.Control;
        }

        public char KeyChar => _keyChar;
        public ConsoleKey Key => _key;
        public ConsoleModifiers Modifiers => _mods;

        public override bool Equals(object? value) => value is ConsoleKeyInfo info && Equals(info);
        public bool Equals(ConsoleKeyInfo obj) => obj._keyChar == _keyChar && obj._key == _key && obj._mods == _mods;
        public static bool operator ==(ConsoleKeyInfo a, ConsoleKeyInfo b) => a.Equals(b);
        public static bool operator !=(ConsoleKeyInfo a, ConsoleKeyInfo b) => !(a == b);
        public override int GetHashCode() => _keyChar | ((int)_key << 16) | ((int)_mods << 24);
    }

    /// <summary>Console.CancelKeyPress's arguments: which key it was, and whether the process goes on (Cancel), as .NET's.</summary>
    public sealed class ConsoleCancelEventArgs : EventArgs
    {
        readonly ConsoleSpecialKey _type;

        internal ConsoleCancelEventArgs(ConsoleSpecialKey type) { _type = type; }

        public bool Cancel { get; set; }

        public ConsoleSpecialKey SpecialKey => _type;
    }

    public delegate void ConsoleCancelEventHandler(object? sender, ConsoleCancelEventArgs e);
}
