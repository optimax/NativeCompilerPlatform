// The system's functions of user32 the core calls (TO-DO "Native C#: Console's Terminal Members"): the keyboard's state,
// which Console.CapsLock and Console.NumberLock read as .NET's do. The frontend lowers them to functions of user32
// (NativeCore.SystemLibraryOf), as Kernel32's are kernel32's.
#nullable enable

namespace NativeCore
{
    static unsafe class User32
    {
        public const int CapitalKey = 0x14, NumLockKey = 0x90;

        [NeverCallsBack] public static extern short GetKeyState(int virtualKey);

        // A time zone's MUI string, a string resource of tzres.dll's MUI file (TO-DO "Native C#: TimeZoneInfo").
        [NeverCallsBack] public static extern int LoadStringW(nint instance, uint id, char* buffer, int bufferMax);

        // The window station, whose visibility is Environment.UserInteractive (TO-DO "Native C#: Environment's Members").
        [NeverCallsBack] public static extern nint GetProcessWindowStation();
        [NeverCallsBack] public static extern int GetUserObjectInformationW(nint handle, int index, void* information, uint length, uint* lengthNeeded);

        // WM_SETTINGCHANGE broadcast after a variable of the user or the machine changes (TO-DO "Native C#: Environment's
        // Variables of the User and the Machine").
        public static extern nint SendMessageTimeoutW(nint window, uint message, nint wParam, nint lParam, uint flags, uint timeout, nint* result);
    }
}
