// Environment's members on Windows' API (TO-DO "Native C#: Environment's Members"), as .NET 10's on Windows: the same
// system functions, buffers grown as .NET grows them, and .NET's checks, exceptions and messages (measured on the CLR).
#nullable enable

namespace NativeCore
{
    using System;
    using System.IO;
#if !UNIX
    static unsafe partial class StaticEnvironmentMembers
    {
        /// <summary>The exit code .NET latches: what a void Main ends the process with (the frontend's entry reads it), and Main's result once it returns.</summary>
        static int s_exitCode;

        public static int get_ExitCode() => s_exitCode;

        public static void set_ExitCode(int value) => s_exitCode = value;

        public static int get_ProcessId() => (int)Kernel32.GetCurrentProcessId();

        /// <summary>The computer's NetBIOS name, at most 15 chars (MAX_COMPUTERNAME_LENGTH + 1 in the buffer), as .NET's GetComputerName.</summary>
        public static string get_MachineName()
        {
            char* buffer = stackalloc char[16];
            uint length = 16;
            if (Kernel32.GetComputerNameW(buffer, &length) == 0) throw new InvalidOperationException("Computer name could not be obtained.");
            return EnvironmentText.Of(buffer, (int)length);
        }

        /// <summary>The page size, from GetSystemInfo's SYSTEM_INFO (dwPageSize at offset 4).</summary>
        public static int get_SystemPageSize()
        {
            byte* info = stackalloc byte[48];
            Kernel32.GetSystemInfo(info);
            return *(int*)(info + 4);
        }

        /// <summary>The executable's path, GetModuleFileNameW of the process's module, its buffer grown from MAX_PATH as .NET's.</summary>
        public static string? get_ProcessPath()
        {
            int capacity = 260;
            while (true)
            {
                var buffer = new char[capacity];
                uint length;
                fixed (char* chars = buffer) length = Kernel32.GetModuleFileNameW(0, chars, (uint)capacity);
                if (length == 0) throw EnvironmentErrors.ForWin32Error((int)Kernel32.GetLastError(), "");
                if (length < capacity) return new string(buffer, 0, (int)length);
                capacity = Math.Max((int)length + 1, capacity * 2);
            }
        }

        /// <summary>
        /// GetCurrentDirectoryW, its buffer grown to what it asks for, and a path with a '~' expanded from short names as .NET's
        /// PathHelper.TryExpandShortFileName expands it.
        /// </summary>
        public static string get_CurrentDirectory()
        {
            var buffer = new char[260];
            uint length;
            while (true)
            {
                fixed (char* chars = buffer) length = Kernel32.GetCurrentDirectoryW((uint)buffer.Length, chars);
                if (length == 0) throw EnvironmentErrors.ForWin32Error((int)Kernel32.GetLastError(), "");
                if (length <= buffer.Length) break;
                buffer = new char[length];
            }
            var path = new string(buffer, 0, (int)length);
            return path.Contains('~') ? EnvironmentText.ExpandShortFileName(path) : path;
        }

        /// <summary>SetCurrentDirectoryW, with .NET's exceptions: a file not found is a directory not found.</summary>
        public static void set_CurrentDirectory(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (value.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(value));
            int result;
            fixed (char* path = Kernel32.Text(value)) result = Kernel32.SetCurrentDirectoryW(path);
            if (result != 0) return;
            int error = (int)Kernel32.GetLastError();
            throw EnvironmentErrors.ForWin32Error(error == 2 ? 3 : error, value);
        }

        /// <summary>
        /// The program's command line split as .NET's host gives it (the C runtime's rules, .NET's Environment.SegmentCommandLine),
        /// the program's name first: a new array each time, as .NET's copy.
        /// </summary>
        public static string[] GetCommandLineArgs() => CommandLineArguments.Segment(Kernel32.GetCommandLineW());

        /// <summary>.NET's on Windows: the arguments pasted back together (PasteArguments.Paste), the program's name by argv[0]'s rules.</summary>
        public static string get_CommandLine()
        {
            var arguments = GetCommandLineArgs();
            var line = new System.Text.StringBuilder();
            for (int i = 0; i < arguments.Length; i++)
            {
                if (i > 0)
                {
                    CommandLineArguments.Append(line, arguments[i]);
                    continue;
                }
                // .NET's ApplicationException for a quote in it cannot arise: segmenting removes the program name's quotes.
                var program = arguments[0];
                bool whiteSpace = false;
                foreach (var c in program)
                    if (char.IsWhiteSpace(c)) whiteSpace = true;
                if (program.Length == 0 || whiteSpace) line.Append('"').Append(program).Append('"');
                else line.Append(program);
            }
            var text = line.ToString();
            Object.Free(line);
            return text;
        }

        /// <summary>A variable's name as .NET's ValidateVariableAndValue checks it: not null, not empty, not starting with '\0', without '='.</summary>
        static void CheckVariable(string variable)
        {
            if (variable == null) throw new ArgumentNullException(nameof(variable));
            if (variable.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(variable));
            if (variable[0] == '\0') throw new ArgumentException("The first char in the string is the null character.", nameof(variable));
            if (variable.Contains('=')) throw new ArgumentException("Environment variable name cannot contain equal character.", nameof(variable));
        }

        /// <summary>SetEnvironmentVariableW, a null value removing the variable, with .NET's checks and exceptions.</summary>
        public static void SetEnvironmentVariable(string variable, string? value)
        {
            CheckVariable(variable);
            int result;
            fixed (char* name = Kernel32.Text(variable))
                if (value == null) result = Kernel32.SetEnvironmentVariableW(name, null);
                else
                    fixed (char* text = Kernel32.Text(value)) result = Kernel32.SetEnvironmentVariableW(name, text);
            if (result != 0) return;
            int error = (int)Kernel32.GetLastError();
            switch (error)
            {
                case 203: return;
                case 206: throw new ArgumentException("Environment variable name or value is too long.");
                case 8:
                case 1450: throw new OutOfMemoryException(Kernel32.ErrorText(error));
                default: throw new ArgumentException(Kernel32.ErrorText(error));
            }
        }

        /// <summary>
        /// A variable of the process (GetEnvironmentVariable), or of the user or the machine, as .NET's GetEnvironmentVariableFromRegistry:
        /// its value in the registry's environment key if that is a string (REG_EXPAND_SZ's expanded), else null.
        /// </summary>
        public static string? GetEnvironmentVariable(string variable, EnvironmentVariableTarget target)
        {
            if (target == EnvironmentVariableTarget.Process) return GetEnvironmentVariable(variable);
            if (variable == null) throw new ArgumentNullException(nameof(variable));
            nint key = EnvironmentRegistry.Open(EnvironmentRegistry.IsMachine(target), false);
            if (key == 0) return null;
            try
            {
                return EnvironmentRegistry.Value(key, variable, false);
            }
            finally
            {
                Advapi32.RegCloseKey(key);
            }
        }

        /// <summary>
        /// The variables of the process (GetEnvironmentVariables), or of the user or the machine, as .NET's GetEnvironmentVariablesFromRegistry:
        /// a new table of the names of the environment key's values, each with its value's text (a string's value, a number's
        /// digits, an array's type, or empty).
        /// </summary>
        public static System.Collections.IDictionary GetEnvironmentVariables(EnvironmentVariableTarget target)
        {
            if (target == EnvironmentVariableTarget.Process) return GetEnvironmentVariables();
            nint key = EnvironmentRegistry.Open(EnvironmentRegistry.IsMachine(target), false);
            if (key == 0) return new NativeHashtable();
            try
            {
                var names = EnvironmentRegistry.Names(key);
                var results = new NativeHashtable();
                for (int i = 0; i < names.Count; i++)
                    if (!results.Contains(names[i])) results.Add(names[i], EnvironmentRegistry.Value(key, names[i], true));
                Object.Free(names);
                return results;
            }
            finally
            {
                Advapi32.RegCloseKey(key);
            }
        }

        /// <summary>
        /// A variable of the process (SetEnvironmentVariable), or of the user or the machine, as .NET's SetEnvironmentVariableFromRegistry:
        /// a user's name of 255 chars or more refused (a machine's not); the value written to the environment's key as REG_SZ,
        /// or a null value's deleted (no error reported); then WM_SETTINGCHANGE of "Environment" sent to every top-level window,
        /// each given 1000 ms.
        /// </summary>
        public static void SetEnvironmentVariable(string variable, string? value, EnvironmentVariableTarget target)
        {
            if (target == EnvironmentVariableTarget.Process)
            {
                SetEnvironmentVariable(variable, value);
                return;
            }
            CheckVariable(variable);
            bool machine = EnvironmentRegistry.IsMachine(target);
            if (!machine && variable.Length >= 255) throw new ArgumentException("Environment variable name or value is too long.", nameof(variable));
            nint key = EnvironmentRegistry.Open(machine, true);
            if (key != 0)
            {
                try
                {
                    int result = 0;
                    fixed (char* name = Kernel32.Text(variable))
                        if (value == null) Advapi32.RegDeleteValueW(key, name);
                        else
                            fixed (char* text = Kernel32.Text(value)) result = Advapi32.RegSetValueExW(key, name, 0, 1, (byte*)text, (uint)(value.Length * 2 + 2));
                    if (result != 0) throw EnvironmentRegistry.Error(result);
                }
                finally
                {
                    Advapi32.RegCloseKey(key);
                }
            }
            // HWND_BROADCAST, WM_SETTINGCHANGE, and no flags, as .NET's.
            nint unused;
            fixed (char* environment = Kernel32.Text("Environment")) User32.SendMessageTimeoutW(0xFFFF, 0x1A, 0, (nint)environment, 0, 1000, &unused);
        }

        /// <summary>ExpandEnvironmentStringsW, its buffer grown from 128 chars to what it asks for, as .NET's.</summary>
        public static string ExpandEnvironmentVariables(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (name.Length == 0) return name;
            var source = Kernel32.Text(name);
            var buffer = new char[128];
            uint length;
            while (true)
            {
                fixed (char* from = source)
                fixed (char* to = buffer)
                    length = Kernel32.ExpandEnvironmentStringsW(from, to, (uint)buffer.Length);
                if (length <= buffer.Length) break;
                buffer = new char[Math.Max((int)length, buffer.Length * 2)];
            }
            if (length == 0) throw EnvironmentErrors.ForWin32Error((int)Kernel32.GetLastError(), "");
            return new string(buffer, 0, (int)length - 1);
        }

        /// <summary>The drives' roots ("C:\"), from GetLogicalDrives' mask, as .NET's DriveInfoInternal.</summary>
        public static string[] GetLogicalDrives()
        {
            uint drives = Kernel32.GetLogicalDrives();
            if (drives == 0) throw EnvironmentErrors.ForWin32Error((int)Kernel32.GetLastError(), "");
            int count = 0;
            for (uint d = drives; d != 0; d >>= 1) count += (int)(d & 1);
            var result = new string[count];
            var root = new char[] { 'A', ':', '\\' };
            count = 0;
            for (uint d = drives; d != 0; d >>= 1)
            {
                if ((d & 1) != 0) result[count++] = new string(root);
                root[0]++;
            }
            return result;
        }

        /// <summary>GetSystemDirectoryW, its buffer grown from 32 chars to what it asks for, as .NET's.</summary>
        public static string get_SystemDirectory()
        {
            var buffer = new char[32];
            uint length;
            while (true)
            {
                fixed (char* chars = buffer) length = Kernel32.GetSystemDirectoryW(chars, (uint)buffer.Length);
                if (length <= buffer.Length) break;
                buffer = new char[Math.Max((int)length, buffer.Length * 2)];
            }
            if (length == 0) throw EnvironmentErrors.ForWin32Error((int)Kernel32.GetLastError(), "");
            return new string(buffer, 0, (int)length);
        }

        /// <summary>The working set's size, PROCESS_MEMORY_COUNTERS' WorkingSetSize (offset 12 on Win32, 16 on Win64) from K32GetProcessMemoryInfo; 0 where it fails, as .NET's.</summary>
        public static long get_WorkingSet()
        {
#if X86
            byte* counters = stackalloc byte[40];
            for (int i = 0; i < 40; i++) counters[i] = 0;
            *(uint*)counters = 40;
            return Kernel32.K32GetProcessMemoryInfo(Kernel32.GetCurrentProcess(), counters, 40) != 0 ? (long)*(uint*)(counters + 12) : 0;
#else
            byte* counters = stackalloc byte[72];
            for (int i = 0; i < 72; i++) counters[i] = 0;
            *(uint*)counters = 72;
            return Kernel32.K32GetProcessMemoryInfo(Kernel32.GetCurrentProcess(), counters, 72) != 0 ? (long)*(ulong*)(counters + 16) : 0;
#endif
        }

        /// <summary>
        /// The version of the .NET runtime whose library the core reproduces, as .NET's is its runtime's: 10.0.12, the reference pack
        /// tools\CoreSurfaceReport measures the core against. A new object each time, as .NET's.
        /// </summary>
        public static System.Version get_Version() => StaticVersionMembers.New(10, 0, 12);

        /// <summary>Always false on .NET Core and later, where nothing finalizes at shutdown.</summary>
        public static bool get_HasShutdownStarted() => false;

        /// <summary>
        /// The frames of the stack here, from this member's own, as Exception.StackTrace writes them (StackTraces): one
        /// "   at module+0xoffset" line each, without a line break after the last, as .NET's TraceFormat.Normal.
        /// </summary>
        public static string get_StackTrace()
        {
            nint* frames = stackalloc nint[StackTraces.Most];
            var kept = StackTraces.Keep(frames, Kernel32.RtlCaptureStackBackTrace(0, StackTraces.Most, frames, null));
            if (kept == 0) return "";
            var text = StackTraces.Format(kept);
            StackTraces.Release(kept);
            return text;
        }

        /// <summary>The user's name as secur32's GetUserNameExW gives it (NameSamCompatible, DOMAIN\user), empty where it fails, as .NET's GetUserName.</summary>
        static string SamCompatibleName()
        {
            var buffer = new char[40];
            uint size = 0;
            while (true)
            {
                byte done;
                fixed (char* chars = buffer) done = Secur32.GetUserNameExW(2, chars, &size);
                if (done != 0) return new string(buffer, 0, (int)size);
                if (Kernel32.GetLastError() != 234) return "";
                if (size > buffer.Length) buffer = new char[Math.Max((int)size, buffer.Length * 2)];
            }
        }

        /// <summary>The user's name without its domain, as .NET's.</summary>
        public static string get_UserName()
        {
            var name = SamCompatibleName();
            int index = name.IndexOf('\\');
            return index != -1 ? name.Substring(index + 1) : name;
        }

        /// <summary>The user's domain: what comes before the name's '\', else the domain advapi32's LookupAccountNameW finds for the name, as .NET's.</summary>
        public static string get_UserDomainName()
        {
            var name = SamCompatibleName();
            int index = name.IndexOf('\\');
            if (index != -1) return name.Substring(0, index);
            var account = Kernel32.Text(name);
            var domain = new char[64];
            uint length = (uint)domain.Length;
            byte* sid = stackalloc byte[68];
            uint sidLength = 68;
            uint use;
            while (true)
            {
                int found;
                fixed (char* accountName = account)
                fixed (char* domainName = domain)
                    found = Advapi32.LookupAccountNameW(null, accountName, sid, &sidLength, domainName, &length, &use);
                if (found != 0) break;
                int error = (int)Kernel32.GetLastError();
                if (error != 122) throw new InvalidOperationException(Kernel32.ErrorText(error));
                if (length > domain.Length) domain = new char[Math.Max((int)length, domain.Length * 2)];
            }
            return new string(domain, 0, (int)length);
        }

        /// <summary>Whether the process's token is elevated (TokenElevation), as .NET's, which asks once and keeps the answer.</summary>
        static int s_privileged;

        public static bool get_IsPrivilegedProcess()
        {
            if (s_privileged != 0) return s_privileged == 1;
            nint token;
            // TOKEN_READ
            if (Advapi32.OpenProcessToken(Kernel32.GetCurrentProcess(), 0x20008, &token) == 0) throw EnvironmentErrors.ForWin32Error((int)Kernel32.GetLastError(), "");
            uint elevated = 0, length = 0;
            int got = Advapi32.GetTokenInformation(token, 20, &elevated, 4, &length);
            int error = (int)Kernel32.GetLastError();
            Kernel32.CloseHandle(token);
            if (got == 0) throw EnvironmentErrors.ForWin32Error(error, "");
            s_privileged = elevated != 0 ? 1 : -1;
            return elevated != 0;
        }

        /// <summary>Whether the process's window station is visible (WSF_VISIBLE in its UOI_FLAGS); true where that cannot be told, as .NET's.</summary>
        public static bool get_UserInteractive()
        {
            nint station = User32.GetProcessWindowStation();
            if (station != 0)
            {
                // USEROBJECTFLAGS: fInherit, fReserved, dwFlags.
                uint* flags = stackalloc uint[3];
                for (int i = 0; i < 3; i++) flags[i] = 0;
                uint needed = 0;
                if (User32.GetUserObjectInformationW(station, 1, flags, 12, &needed) != 0) return (flags[2] & 1) != 0;
            }
            return true;
        }

        /// <summary>The process's user and kernel times, from GetProcessTimes; zero where it fails, as .NET's.</summary>
        public static NativeProcessCpuUsage get_CpuUsage()
        {
            long creation, exit, kernel, user;
            if (Kernel32.GetProcessTimes(Kernel32.GetCurrentProcess(), &creation, &exit, &kernel, &user) == 0)
                return new NativeProcessCpuUsage(new NativeTimeSpan(0), new NativeTimeSpan(0));
            return new NativeProcessCpuUsage(new NativeTimeSpan(user), new NativeTimeSpan(kernel));
        }

        /// <summary>Windows' version from ntdll's RtlGetVersion, as .NET's: one object, made when first asked for and kept for the process.</summary>
        static System.OperatingSystem? s_osVersion;

        public static System.OperatingSystem get_OSVersion()
        {
            if (s_osVersion != null) return s_osVersion;
            // RTL_OSVERSIONINFOEXW as .NET declares it: its size, the major and minor versions, the build, the platform, 128 chars of service pack.
            byte* info = stackalloc byte[276];
            for (int i = 0; i < 276; i++) info[i] = 0;
            *(uint*)info = 276;
            if (NtDll.RtlGetVersion(info) != 0) throw new InvalidOperationException("OSVersion's call to GetVersionEx failed.");
            long outside = Lasting.Begin();
            var version = StaticVersionMembers.New(*(int*)(info + 4), *(int*)(info + 8), *(int*)(info + 12), 0);
            char* servicePack = (char*)(info + 20);
            var made = new NativeOperatingSystem(PlatformID.Win32NT, version, servicePack[0] != '\0' ? Kernel32.FromZeroTerminated(servicePack) : "");
            Lasting.End(outside);
            var result = (System.OperatingSystem)(object)made;
            if (System.Threading.Interlocked.CompareExchange(ref s_osVersion, result, null) is { } earlier)
            {
                Object.Free(made);
                return earlier;
            }
            return result;
        }

        /// <summary>
        /// A special folder's path: SHGetKnownFolderPath of its known folder with the option's flags, else the variable .NET falls
        /// back to where it has one, else empty; System is SystemDirectory. A value of no folder is .NET's ArgumentOutOfRangeException.
        /// </summary>
        public static string GetFolderPath(Environment.SpecialFolder folder) => FolderPath(folder, Environment.SpecialFolderOption.None);

        public static string GetFolderPath(Environment.SpecialFolder folder, Environment.SpecialFolderOption option)
        {
            if (option != Environment.SpecialFolderOption.None && option != Environment.SpecialFolderOption.Create && option != Environment.SpecialFolderOption.DoNotVerify)
                throw new ArgumentOutOfRangeException(nameof(option), option, "Illegal enum value: " + ((int)option).ToString() + ".");
            return FolderPath(folder, option);
        }

        static string FolderPath(Environment.SpecialFolder folder, Environment.SpecialFolderOption option)
        {
            if (folder == Environment.SpecialFolder.System) return get_SystemDirectory();
            string? fallback = null;
            string guid = KnownFolders.Of((int)folder, ref fallback);
            if (guid.Length == 0) throw new ArgumentOutOfRangeException(nameof(folder), folder, "Illegal enum value: " + ((int)folder).ToString() + ".");
            byte* id = stackalloc byte[16];
            KnownFolders.Bytes(guid, id);
            char* path = null;
            int result = Shell32.SHGetKnownFolderPath(id, (uint)option, 0, &path);
            string? found = result == 0 && path != null ? Kernel32.FromZeroTerminated(path) : null;
            Ole32.CoTaskMemFree(path);
            if (found != null) return found;
            return fallback != null ? GetEnvironmentVariable(fallback) ?? "" : "";
        }

        public static void FailFast(string? message) => FailFast(message, null);

        /// <summary>
        /// Ends the process at once as .NET's does: "Process terminated." and the message (or .NET's default) to the standard error,
        /// the stack's frames as StackTrace writes them, each with a line break, and the exception's text; then RaiseFailFastException
        /// with .NET's COR_E_FAILFAST, which no handler sees and which the process ends with.
        /// </summary>
        public static void FailFast(string? message, Exception? exception)
        {
            nint* frames = stackalloc nint[StackTraces.Most];
            var kept = StackTraces.Keep(frames, Kernel32.RtlCaptureStackBackTrace(0, StackTraces.Most, frames, null));
            var text = new System.Text.StringBuilder("Process terminated.\r\n");
            text.Append(message ?? "Runtime operation halted by call to System.Environment.FailFast(). (0x80131623)").Append("\r\n");
            if (kept != 0) text.Append(StackTraces.Format(kept)).Append("\r\n");
            if (exception != null) text.Append(exception.ToString());
            EndFailingFast(text.ToString());
        }

        /// <summary>
        /// Ends the process failing fast: the text to the standard error, then RaiseFailFastException with .NET's COR_E_FAILFAST,
        /// which goes to no handler, so that no filter, catch or finally runs, and which the process ends with.
        /// </summary>
        internal static void EndFailingFast(string text)
        {
            Console.Error.Write(text);
            Console.Error.Flush();
            // An EXCEPTION_RECORD: ExceptionCode, ExceptionFlags (EXCEPTION_NONCONTINUABLE), the rest 0.
#if X86
            const int recordSize = 80;
#else
            const int recordSize = 152;
#endif
            byte* record = stackalloc byte[recordSize];
            for (int i = 0; i < recordSize; i++) record[i] = 0;
            *(uint*)record = 0x80131623;
            *(uint*)(record + 4) = 1;
            Kernel32.RaiseFailFastException(record, 0, 0);
        }
    }

    /// <summary>
    /// A failed Debug.Assert or Debug.Fail, which the C# frontend calls Failed for where DEBUG keeps them (its DebugCheck; TO-DO
    /// "Native C#: Debug.Fail and Debug.Assert Run finally Blocks Natively"): the process ends as .NET's DebugProvider ends it with
    /// the default listener (measured on .NET 10), "Process terminated." and "Assertion failed.", the message and the detail, each
    /// trimmed and on a line of its own where something is left, and the stack's frames on the standard error, then as
    /// Environment.FailFast ends it, with .NET's 0x80131623, no filter, catch or finally running.
    /// </summary>
    static unsafe class Assertions
    {
        public static void Failed(string? message, string? detail)
        {
            nint* frames = stackalloc nint[StackTraces.Most];
            var kept = StackTraces.Keep(frames, Kernel32.RtlCaptureStackBackTrace(0, StackTraces.Most, frames, null));
            var text = new System.Text.StringBuilder("Process terminated.\r\nAssertion failed.\r\n");
            Line(text, message);
            Line(text, detail);
            if (kept != 0) text.Append(StackTraces.Format(kept));
            StaticEnvironmentMembers.EndFailingFast(text.Append("\r\n").ToString());
        }

        /// <summary>A part of the text as .NET's DebugAssertException makes it (its Terminate): trimmed, then a line's end where something is left; nothing for null.</summary>
        static void Line(System.Text.StringBuilder text, string? part)
        {
            if (part == null) return;
            part = part.Trim();
            if (part.Length > 0) text.Append(part).Append("\r\n");
        }
    }

    /// <summary>.NET's map of each Environment.SpecialFolder to its known folder (Interop.Shell32.KnownFolders), and the variable it falls back to.</summary>
    static unsafe class KnownFolders
    {
        /// <summary>The known folder's GUID of a special folder, as GetFolderPathCore maps it, with its fallback variable; empty for a value of none.</summary>
        public static string Of(int folder, ref string? fallback)
        {
            switch (folder)
            {
                case 0: return "B4BFCC3A-DB2C-424C-B029-7FE99A87C641";
                case 2: return "A77F5D77-2E2B-44C3-A6A2-ABA601054A51";
                case 5: return "FDD39AD0-238F-46AF-ADB4-6C85480369C7";
                case 6: return "1777F761-68AD-4D8A-87BD-30B759FA33DD";
                case 7: return "B97D20BB-F46A-4C97-BA10-5E3608430854";
                case 8: return "AE50C081-EBD2-438A-8655-8A092E34987A";
                case 9: return "8983036C-27C0-404B-8F08-102D10DCFD74";
                case 11: return "625B53C3-AB48-4EC1-BA1F-A1EF4146FC19";
                case 13: return "4BD8D571-6D19-48D3-BE97-422220080E43";
                case 14: return "18989B1D-99B5-455B-841C-AB7C74E4DDFC";
                case 16: return "B4BFCC3A-DB2C-424C-B029-7FE99A87C641";
                case 17: return "0AC0837C-BBF8-452A-850D-79D08E667CA7";
                case 19: return "C5ABBF53-E17F-4121-8900-86626FC2C973";
                case 20: return "FD228CB7-AE11-4AE3-864C-16F3910AB8FE";
                case 21: return "A63293E8-664E-48DB-A079-DF759E0509F7";
                case 22: return "A4115719-D62E-491D-AA7C-E74B8BE3B067";
                case 23: return "0139D44E-6AFE-49F2-8690-3DAFCAE6FFB8";
                case 24: return "82A5EA35-D9CD-47C5-9629-E15D2F714E6E";
                case 25: return "C4AA340D-F20F-4863-AFEF-F87EF2E6BA25";
                case 26: fallback = "APPDATA"; return "3EB685DB-65F9-4CF6-A03A-E3EF65729F3D";
                case 27: return "76FC4E2D-D6AD-4519-A663-37BD56068185";
                case 28: fallback = "LOCALAPPDATA"; return "F1B32785-6FBA-4FCF-9D55-7B8E7F157091";
                case 32: return "352481E8-33BE-4251-BA85-6007CAEDCF9D";
                case 33: return "2B0F765D-C0E9-4171-908E-08A611B84FF6";
                case 34: return "D9DC8A3B-B784-432E-A781-5A1130A75963";
                case 35: fallback = "ProgramData"; return "62AB5D82-FDC1-4DC3-A9DD-070D1D495D97";
                case 36: fallback = "windir"; return "F38BF404-1D43-42F2-9305-67DE0B28FC23";
                case 38: fallback = "ProgramFiles"; return "905E63B6-C1BF-494E-B29C-65B732D3D21A";
                case 39: return "33E28130-4E1E-4676-835A-98395C3BC3BB";
                case 40: fallback = "USERPROFILE"; return "5E6C858F-0E22-4760-9AFE-EA3317B67173";
                case 41: return "D65231B0-B2F1-4857-A4CE-A8E7C6EA7D27";
                case 42: fallback = "ProgramFiles(x86)"; return "7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E";
                case 43: fallback = "CommonProgramFiles"; return "F7F1ED05-9F6D-47A2-AAAE-29D317C6F066";
                case 44: fallback = "CommonProgramFiles(x86)"; return "DE974D24-D9C6-4D3E-BF91-F4455120B917";
                case 45: return "B94237E7-57AC-4347-9151-B08C6C32D1F7";
                case 46: return "ED4824AF-DCE4-45A8-81E2-FC7965083634";
                case 47: return "D0384E7D-BAC3-4797-8F14-CBA229B392B5";
                case 48: return "724EF170-A42D-4FEF-9F26-B60E846FBA4F";
                case 53: return "3214FAB5-9757-4298-BB61-92A9DEAA44FF";
                case 54: return "B6EBFB86-6907-413C-9AF7-4FC2ABF07CC5";
                case 55: return "2400183A-6185-49FB-A2D8-4A392A602BA3";
                case 56: return "8AD10C31-2ADB-4296-A8F7-E4701232C972";
                case 57: return "2A00375E-224C-49DE-B8D1-440DF7EF3DDC";
                case 58: return "C1BAE2D0-10DF-4334-BEDD-7AA20B227A9D";
                case 59: return "9E52AB10-F80D-49DF-ACB8-4330F5687855";
                default: return "";
            }
        }

        /// <summary>A GUID's 16 bytes, as a GUID lies in memory: its first three fields little-endian, the rest in order.</summary>
        public static void Bytes(string guid, byte* bytes)
        {
            // The hexadecimal digits without the dashes: 8, 4, 4, then 16.
            var digits = guid.Replace("-", "");
            bytes[0] = At(digits, 3); bytes[1] = At(digits, 2); bytes[2] = At(digits, 1); bytes[3] = At(digits, 0);
            bytes[4] = At(digits, 5); bytes[5] = At(digits, 4);
            bytes[6] = At(digits, 7); bytes[7] = At(digits, 6);
            for (int i = 8; i < 16; i++) bytes[i] = At(digits, i);
        }

        static byte At(string digits, int i) => (byte)(Digit(digits[2 * i]) * 16 + Digit(digits[2 * i + 1]));

        static int Digit(char c) => c <= '9' ? c - '0' : c - 'A' + 10;
    }
#endif

    /// <summary>The stand-in for .NET's Environment.ProcessCpuUsage (NativeCore.StandInStructName): the user and kernel times.</summary>
    struct NativeProcessCpuUsage
    {
        internal NativeTimeSpan UserTime;
        internal NativeTimeSpan PrivilegedTime;

        internal NativeProcessCpuUsage(NativeTimeSpan userTime, NativeTimeSpan privilegedTime)
        {
            UserTime = userTime;
            PrivilegedTime = privilegedTime;
        }

        /// <summary>.NET's ValueType.ToString: the type's name.</summary>
        public override string ToString() => "System.Environment+ProcessCpuUsage";

        /// <summary>.NET's ValueType.Equals of its fields.</summary>
        public override bool Equals(object? obj) => obj is NativeProcessCpuUsage other && UserTime.Ticks == other.UserTime.Ticks && PrivilegedTime.Ticks == other.PrivilegedTime.Ticks;

        public override int GetHashCode() => UserTime.Ticks.GetHashCode() ^ PrivilegedTime.Ticks.GetHashCode();
    }

    static class ProcessCpuUsageMembers
    {
        public static NativeTimeSpan get_UserTime(this NativeProcessCpuUsage usage) => usage.UserTime;

        public static NativeTimeSpan get_PrivilegedTime(this NativeProcessCpuUsage usage) => usage.PrivilegedTime;

        /// <summary>The sum, with TimeSpan's addition's OverflowException.</summary>
        public static NativeTimeSpan get_TotalTime(this NativeProcessCpuUsage usage)
        {
            long a = usage.UserTime.Ticks, b = usage.PrivilegedTime.Ticks, sum = unchecked(a + b);
            if ((a >> 63) == (b >> 63) && (a >> 63) != (sum >> 63)) throw new OverflowException(NativeTimeSpan.TooLong);
            return new NativeTimeSpan(sum);
        }
    }

    /// <summary>
    /// The stand-in for .NET's OperatingSystem (NativeCore.StandInName), as Environment.OSVersion makes it: the platform, the
    /// version, which it owns, and the service pack; its text as .NET's VersionString writes it.
    /// </summary>
    sealed class NativeOperatingSystem : ICloneable
    {
        /// <summary>ICloneable's Clone, as .NET's OperatingSystem's: a new one of the same platform, version and service pack (TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => new NativeOperatingSystem(Platform, Version, ServicePack);

        internal readonly PlatformID Platform;
        internal readonly System.Version Version;
        internal readonly string ServicePack;

        internal NativeOperatingSystem(PlatformID platform, System.Version version, string servicePack)
        {
            Platform = platform;
            Version = version;
            ServicePack = servicePack;
        }

        ~NativeOperatingSystem() => Object.Free(NativeVersion.Of(Version));

        internal string VersionString
        {
            get
            {
                string os = Platform switch
                {
                    PlatformID.Win32S => "Microsoft Win32S ",
                    PlatformID.Win32Windows => Version.Major > 4 || Version.Major == 4 && Version.Minor > 0 ? "Microsoft Windows 98 " : "Microsoft Windows 95 ",
                    PlatformID.Win32NT => "Microsoft Windows NT ",
                    PlatformID.WinCE => "Microsoft Windows CE ",
                    PlatformID.Unix => "Unix ",
                    PlatformID.Xbox => "Xbox ",
                    PlatformID.MacOSX => "Mac OS X ",
                    PlatformID.Other => "Other ",
                    _ => "<unknown> ",
                };
                return ServicePack.Length == 0 ? os + Version.ToString() : os + Version.ToString(3) + " " + ServicePack;
            }
        }

        public override string ToString() => VersionString;
    }

    static class OperatingSystemMembers
    {
        static NativeOperatingSystem Of(System.OperatingSystem os) => (NativeOperatingSystem)(object)os;

        public static PlatformID get_Platform(this System.OperatingSystem os) => Of(os).Platform;

        public static System.Version get_Version(this System.OperatingSystem os) => Of(os).Version;

        public static string get_ServicePack(this System.OperatingSystem os) => Of(os).ServicePack;

        public static string get_VersionString(this System.OperatingSystem os) => Of(os).VersionString;
    }

#if !UNIX
    static class StaticOperatingSystemMembers
    {
        public static bool IsWindows() => true;
        public static bool IsLinux() => false;
        public static bool IsMacOS() => false;
        public static bool IsFreeBSD() => false;
        public static bool IsAndroid() => false;
        public static bool IsIOS() => false;
        public static bool IsBrowser() => false;
        public static bool IsWasi() => false;
        public static bool IsOSPlatform(string platform)
        {
            if (platform == null) throw new ArgumentNullException(nameof(platform));
            return string.Equals(platform, "WINDOWS", StringComparison.OrdinalIgnoreCase);
        }
    }

    static unsafe class StaticRuntimeInformationMembers
    {
#if ARM64
        public static System.Runtime.InteropServices.Architecture get_OSArchitecture() => System.Runtime.InteropServices.Architecture.Arm64;
        public static System.Runtime.InteropServices.Architecture get_ProcessArchitecture() => System.Runtime.InteropServices.Architecture.Arm64;
#elif X86
        public static System.Runtime.InteropServices.Architecture get_OSArchitecture()
        {
            byte* info = stackalloc byte[48];
            for (int i = 0; i < 48; i++) info[i] = 0;
            Kernel32.GetNativeSystemInfo(info);
            return *(ushort*)info switch
            {
                9 => System.Runtime.InteropServices.Architecture.X64,
                12 => System.Runtime.InteropServices.Architecture.Arm64,
                _ => System.Runtime.InteropServices.Architecture.X86,
            };
        }
        public static System.Runtime.InteropServices.Architecture get_ProcessArchitecture() => System.Runtime.InteropServices.Architecture.X86;
#else
        public static System.Runtime.InteropServices.Architecture get_OSArchitecture() => System.Runtime.InteropServices.Architecture.X64;
        public static System.Runtime.InteropServices.Architecture get_ProcessArchitecture() => System.Runtime.InteropServices.Architecture.X64;
#endif
        public static string get_OSDescription() => Environment.OSVersion.VersionString;
        public static string get_FrameworkDescription() => "Native C#";
    }
#endif

    /// <summary>The command line's arguments, as .NET's Environment.SegmentCommandLine splits them, and pasted back as .NET's PasteArguments.</summary>
    static unsafe class CommandLineArguments
    {
        /// <summary>
        /// The program's name, up to the first white space outside quotes, quotes removed and backslashes as they are; then each
        /// argument: white space between them, quotes around parts with it, 2n backslashes before a quote n and the quote's
        /// effect, 2n + 1 n and a quote, "" inside quotes a quote.
        /// </summary>
        public static string[] Segment(char* p)
        {
            var arguments = new global::System.Collections.Generic.List<string>();
            var text = new System.Text.StringBuilder();
            bool inQuote = false;
            char c;
            do
            {
                if (*p == '"')
                {
                    inQuote = !inQuote;
                    c = *p++;
                    continue;
                }
                c = *p++;
                text.Append(c);
            }
            while (c != '\0' && (inQuote || (c != ' ' && c != '\t')));
            if (c == '\0') p--;
            text.Length = text.Length - 1;
            arguments.Add(text.ToString());
            inQuote = false;
            while (true)
            {
                while (*p == ' ' || *p == '\t') p++;
                if (*p == '\0') break;
                text.Length = 0;
                while (true)
                {
                    bool copy = true;
                    int slashes = 0;
                    while (*p == '\\')
                    {
                        p++;
                        slashes++;
                    }
                    if (*p == '"')
                    {
                        if (slashes % 2 == 0)
                        {
                            if (inQuote && p[1] == '"') p++;
                            else
                            {
                                copy = false;
                                inQuote = !inQuote;
                            }
                        }
                        slashes /= 2;
                    }
                    while (slashes-- > 0) text.Append('\\');
                    if (*p == '\0' || (!inQuote && (*p == ' ' || *p == '\t'))) break;
                    if (copy) text.Append(*p);
                    p++;
                }
                arguments.Add(text.ToString());
            }
            Object.Free(text);
            var result = arguments.ToArray();
            Object.Free(arguments);
            return result;
        }

        /// <summary>An argument after a space, as .NET's PasteArguments.AppendArgument: as it is without white space or quotes, else quoted, backslashes before a quote doubled.</summary>
        public static void Append(System.Text.StringBuilder line, string argument)
        {
            if (line.Length != 0) line.Append(' ');
            bool plain = argument.Length > 0;
            foreach (var c in argument)
                if (char.IsWhiteSpace(c) || c == '"') plain = false;
            if (plain)
            {
                line.Append(argument);
                return;
            }
            line.Append('"');
            int i = 0;
            while (i < argument.Length)
            {
                var c = argument[i++];
                if (c == '\\')
                {
                    int backslashes = 1;
                    while (i < argument.Length && argument[i] == '\\')
                    {
                        i++;
                        backslashes++;
                    }
                    if (i == argument.Length) line.Append('\\', backslashes * 2);
                    else if (argument[i] == '"')
                    {
                        line.Append('\\', backslashes * 2 + 1);
                        line.Append('"');
                        i++;
                    }
                    else line.Append('\\', backslashes);
                    continue;
                }
                if (c == '"')
                {
                    line.Append('\\');
                    line.Append('"');
                    continue;
                }
                line.Append(c);
            }
            line.Append('"');
        }
    }

    /// <summary>Strings of the system's chars for Environment's members.</summary>
    static unsafe class EnvironmentText
    {
        /// <summary>A string of the chars at a pointer.</summary>
        public static string Of(char* chars, int length)
        {
            var copy = new char[length];
            for (int i = 0; i < length; i++) copy[i] = chars[i];
            return new string(copy);
        }

        /// <summary>
        /// A full path with its short names expanded, as .NET's PathHelper.TryExpandShortFileName: GetLongPathNameW of the path with
        /// the extended prefix (\\?\, \\?\UNC\ for a UNC path), and where a part does not exist, of what exists before it, the rest
        /// put back as it was; the path itself where nothing can be expanded.
        /// </summary>
        public static string ExpandShortFileName(string path)
        {
#if UNIX
            return path;
#else
            bool device = path.Length >= 4 && (path[0] == '\\' || path[0] == '/') && (path[1] == '\\' || path[1] == '/') && (path[2] == '?' || path[2] == '.') && (path[3] == '\\' || path[3] == '/');
            bool unc = !device && path.Length > 1 && path[0] == '\\' && path[1] == '\\';
            int rootDifference = device ? 0 : unc ? 6 : 4;
            var input = device ? path.ToCharArray() : (unc ? "\\\\?\\UNC\\" + path.Substring(2) : "\\\\?\\" + path).ToCharArray();
            bool dotDevice = device && path[2] == '.';
            if (dotDevice) input[2] = '?';
            int rootLength = RootLength(input);
            int inputLength = input.Length;
            var text = new char[inputLength + 1];
            for (int i = 0; i < inputLength; i++) text[i] = input[i];
            var output = new char[Math.Max(260, inputLength + 1)];
            int found = inputLength - 1;
            string? expanded = null;
            while (expanded == null)
            {
                uint result;
                fixed (char* from = text)
                fixed (char* to = output)
                    result = Kernel32.GetLongPathNameW(from, to, (uint)output.Length);
                if (text[found] == '\0') text[found] = '\\';
                if (result == 0)
                {
                    uint error = Kernel32.GetLastError();
                    if (error != 2 && error != 3) break;
                    found--;
                    while (found > rootLength && text[found] != '\\') found--;
                    if (found == rootLength) break;
                    text[found] = '\0';
                }
                else if (result > output.Length) output = new char[result];
                else
                {
                    var found_ = new string(output, 0, (int)result);
                    expanded = found < inputLength - 1 ? found_ + new string(text, found, inputLength - found) : found_;
                }
            }
            var chosen = (expanded ?? new string(text, 0, inputLength)).ToCharArray();
            if (dotDevice) chosen[2] = '.';
            if (unc) chosen[6] = '\\';
            var final = new string(chosen, rootDifference, chosen.Length - rootDifference);
            return final == path ? path : final;
#endif
        }

        /// <summary>The root's length of a path with the extended prefix: \\?\C:\ and \\?\UNC\server\share, as .NET's PathInternal.GetRootLength.</summary>
        static int RootLength(char[] path)
        {
            if (path.Length >= 8 && (path[4] == 'U' || path[4] == 'u') && (path[5] == 'N' || path[5] == 'n') && (path[6] == 'C' || path[6] == 'c') && path[7] == '\\')
            {
                // \\?\UNC\server\share: past the server and the share.
                int i = 8, separators = 0;
                while (i < path.Length && (path[i] != '\\' || ++separators < 2)) i++;
                return i;
            }
            // \\?\C:\ and other device paths: past the device's first segment and its separator.
            int at = 4;
            while (at < path.Length && path[at] != '\\') at++;
            return Math.Min(at + 1, path.Length);
        }
    }

#if !UNIX
    /// <summary>
    /// .NET's Internal.Win32.RegistryKey as Environment's variables of the user and the machine use it (TO-DO "Native C#:
    /// Environment's Variables of the User and the Machine"): the environment's key opened, the names of its values
    /// enumerated, and a value read as GetValue reads it, with .NET's exceptions.
    /// </summary>
    static unsafe class EnvironmentRegistry
    {
        /// <summary>Whether a target other than Process is the machine's, as .NET's ValidateAndConvertRegistryTarget: User the user's, another value .NET's ArgumentOutOfRangeException.</summary>
        public static bool IsMachine(EnvironmentVariableTarget target)
        {
            if (target == EnvironmentVariableTarget.Machine) return true;
            if (target == EnvironmentVariableTarget.User) return false;
            throw new ArgumentOutOfRangeException(nameof(target), target, "Illegal enum value: " + ((int)target).ToString() + ".");
        }

        /// <summary>
        /// The environment's key, HKEY_LOCAL_MACHINE's System\CurrentControlSet\Control\Session Manager\Environment or
        /// HKEY_CURRENT_USER's Environment, opened with KEY_READ (and KEY_WRITE for writing), as .NET's OpenSubKey: 0 where it
        /// cannot be opened, and .NET's SecurityException where access is denied.
        /// </summary>
        public static nint Open(bool machine, bool writable)
        {
            // The predefined keys' handles, sign-extended as .NET's are.
            nint root = machine ? unchecked((int)0x80000002) : unchecked((int)0x80000001);
            var path = Kernel32.Text(machine ? "System\\CurrentControlSet\\Control\\Session Manager\\Environment" : "Environment");
            nint key = 0;
            int result;
            fixed (char* subKey = path) result = Advapi32.RegOpenKeyExW(root, subKey, 0, writable ? 0x2001Fu : 0x20019u, &key);
            if (result == 0 && key != 0 && key != -1) return key;
            // ERROR_ACCESS_DENIED and ERROR_BAD_IMPERSONATION_LEVEL.
            if (result == 5 || result == 1346) throw new System.Security.SecurityException("Requested registry access is not allowed.");
            return 0;
        }

        /// <summary>The names of the key's values, RegEnumValueW's from index 0, its buffer doubled while too small, as .NET's GetValueNames.</summary>
        public static global::System.Collections.Generic.List<string> Names(nint key)
        {
            var names = new global::System.Collections.Generic.List<string>();
            var name = new char[128];
            while (true)
            {
                uint length = (uint)name.Length;
                int result;
                fixed (char* chars = name) result = Advapi32.RegEnumValueW(key, (uint)names.Count, chars, &length, null, null, null, null);
                // ERROR_NO_MORE_ITEMS, and ERROR_MORE_DATA.
                if (result == 259) return names;
                if (result == 0) names.Add(new string(name, 0, (int)length));
                else if (result == 234) name = new char[name.Length * 2];
                else
                {
                    Object.Free(names);
                    throw Error(result);
                }
            }
        }

        /// <summary>
        /// A value of the key as .NET's GetValue reads it: REG_SZ's and REG_EXPAND_SZ's string, without its last char where that
        /// is '\0', REG_EXPAND_SZ's expanded by ExpandEnvironmentVariables. Of another kind, null; or where its text is asked
        /// for, as GetEnvironmentVariables gives it, its object's ToString(): REG_DWORD's and REG_QWORD's number, "System.Byte[]"
        /// for REG_BINARY, REG_NONE, REG_DWORD_BIG_ENDIAN and a number longer than its kind's, "System.String[]" for REG_MULTI_SZ,
        /// and "" for another kind or none.
        /// </summary>
        public static string? Value(nint key, string name, bool text)
        {
            var valueName = Kernel32.Text(name);
            uint type = 0, size = 0;
            int result;
            fixed (char* n = valueName) result = Advapi32.RegQueryValueExW(key, n, null, &type, null, &size);
            if (result != 0 && result != 234) return text ? "" : null;
            uint kind = type;
            if (kind == 1 || kind == 2)
            {
                // An odd size rounded up, as .NET's.
                if (size % 2 == 1) size++;
                var blob = new char[size / 2];
                fixed (char* n = valueName)
                fixed (char* chars = blob)
                    Advapi32.RegQueryValueExW(key, n, null, &type, (byte*)chars, &size);
                var value = blob.Length > 0 && blob[blob.Length - 1] == '\0' ? new string(blob, 0, blob.Length - 1) : new string(blob);
                return kind == 2 ? StaticEnvironmentMembers.ExpandEnvironmentVariables(value) : value;
            }
            if (!text) return null;
            // REG_DWORD longer than 4 bytes as REG_QWORD, REG_QWORD longer than 8 as REG_BINARY.
            if (kind == 4 && size > 4) kind = 11;
            if (kind == 11 && size > 8) kind = 3;
            if (kind == 4 || kind == 11)
            {
                long number = 0;
                fixed (char* n = valueName) Advapi32.RegQueryValueExW(key, n, null, &type, (byte*)&number, &size);
                return kind == 4 ? ((int)number).ToString() : number.ToString();
            }
            if (kind == 0 || kind == 3 || kind == 5) return "System.Byte[]";
            if (kind == 7) return "System.String[]";
            return "";
        }

        /// <summary>.NET's RegistryKey.Win32Error without a key's name: access denied, a key not found, or the error's text, the HResult the error itself.</summary>
        public static Exception Error(int error)
        {
            if (error == 5) return new UnauthorizedAccessException();
            if (error == 2) return new IOException("The specified registry key does not exist.", error);
            return new IOException(Kernel32.ErrorText(error), error);
        }
    }
#endif

    /// <summary>.NET's Win32Marshal.GetExceptionForWin32Error: the exception of a Windows error on a path, with .NET's messages.</summary>
    static class EnvironmentErrors
    {
        public static Exception ForWin32Error(int error, string? path)
        {
            bool none = string.IsNullOrEmpty(path);
            switch (error)
            {
                case 2: return new FileNotFoundException(none ? "Unable to find the specified file." : "Could not find file '" + path + "'.", path);
                case 3: return new DirectoryNotFoundException(none ? "Could not find a part of the path." : "Could not find a part of the path '" + path + "'.");
                case 5: return new UnauthorizedAccessException(none ? "Access to the path is denied." : "Access to the path '" + path + "' is denied.");
                case 183 when !none: return new IOException("Cannot create '" + path + "' because a file or directory with the same name already exists.", HResultOf(error));
                case 206:
                    return new PathTooLongException(none ? "The specified file name or path is too long, or a component of the specified path is too long."
                        : "The path '" + path + "' is too long, or a component of the specified path is too long.");
                case 32:
                    return new IOException(none ? "The process cannot access the file because it is being used by another process."
                        : "The process cannot access the file '" + path + "' because it is being used by another process.", HResultOf(error));
                case 80 when !none: return new IOException("The file '" + path + "' already exists.", HResultOf(error));
                case 995: return new OperationCanceledException();
                default:
                    var message = Kernel32.ErrorText(error);
                    if (!none) message += " : '" + path + "'.";
                    return new IOException(message, HResultOf(error));
            }
        }

        /// <summary>The HRESULT of a Windows error, as .NET's MakeHRFromErrorCode.</summary>
        public static int HResultOf(int error) => (error & unchecked((int)0xFFFF0000)) != 0 ? error : unchecked((int)0x80070000) | error;
    }
}

/// <summary>
/// Environment.FailFast with a program's exception (TO-DO "Native C#: Environment.FailFast With an Exception"): .NET's takes
/// .NET's Exception, which the program's, the core's, does not convert to, so C# binds such a call here, as it tries extension
/// members when no member of the type applies (string.Create's in NativeCoreMemoryExtensions likewise). .NET's with null is
/// the convention's, StaticEnvironmentMembers.FailFast, as this is.
/// </summary>
public static class NativeCoreEnvironmentExtensions
{
    extension(global::System.Environment)
    {
        public static void FailFast(string? message, global::System.Exception? exception) => global::NativeCore.StaticEnvironmentMembers.FailFast(message, exception);
    }
}
