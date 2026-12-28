// POSIX Environment, OperatingSystem, RuntimeInformation, and Assertions (macOS and Linux).
// Compiled only under #if UNIX.
#nullable enable
#if UNIX

namespace NativeCore
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Text;

    static unsafe partial class StaticEnvironmentMembers
    {
        static int s_exitCode;

        public static int get_ExitCode() => s_exitCode;
        public static void set_ExitCode(int value) => s_exitCode = value;
        public static int get_ProcessId() => LibSystem.GetPid();

        public static string get_MachineName()
        {
            byte* buf = stackalloc byte[256];
            if (LibSystem.GetHostName(buf, 256) != 0) throw new InvalidOperationException("Computer name could not be obtained.");
            buf[255] = 0;
            var name = LibSystem.FromUtf8(buf);
            int dot = name.IndexOf('.');
            return dot > 0 ? name.Substring(0, dot) : name;
        }

        public static int get_SystemPageSize()
        {
            long page = LibSystem.SysConf(LibSystem._SC_PAGESIZE);
#if MACOS
            return page > 0 ? (int)page : 16384;
#else
            return page > 0 ? (int)page : 4096;
#endif
        }

        public static string? get_ProcessPath()
        {
#if MACOS
            uint size = 1024;
            var raw = new byte[size];
            fixed (byte* p = raw)
            {
                if (LibSystem.NSGetExecutablePath(p, &size) != 0)
                {
                    raw = new byte[size + 1];
                    fixed (byte* p2 = raw)
                        if (LibSystem.NSGetExecutablePath(p2, &size) != 0) return null;
                }
            }
            byte* resolved = stackalloc byte[4096];
            fixed (byte* p = raw)
            {
                byte* rp = LibSystem.RealPath(p, resolved);
                return rp != null ? LibSystem.FromUtf8(rp) : LibSystem.FromUtf8(p);
            }
#else
            byte* procExe = stackalloc byte[15];
            procExe[0] = (byte)'/'; procExe[1] = (byte)'p'; procExe[2] = (byte)'r'; procExe[3] = (byte)'o';
            procExe[4] = (byte)'c'; procExe[5] = (byte)'/'; procExe[6] = (byte)'s'; procExe[7] = (byte)'e';
            procExe[8] = (byte)'l'; procExe[9] = (byte)'f'; procExe[10] = (byte)'/'; procExe[11] = (byte)'e';
            procExe[12] = (byte)'x'; procExe[13] = (byte)'e'; procExe[14] = 0;
            byte* buf = stackalloc byte[4096];
            nint len = LibSystem.ReadLink(procExe, buf, 4095);
            if (len <= 0) return null;
            return LibSystem.FromUtf8(buf, (int)len);
#endif
        }

        public static string get_CurrentDirectory()
        {
            int cap = 1024;
            while (true)
            {
                var buf = new byte[cap];
                fixed (byte* p = buf)
                {
                    if (LibSystem.GetCwd(p, (nuint)cap) != null) return LibSystem.FromUtf8(p);
                    int err = LibSystem.Errno;
                    if (err == LibSystem.ERANGE && cap < 65536) { cap *= 2; continue; }
                    throw LibSystem.PosixFailure(err);
                }
            }
        }

        public static void set_CurrentDirectory(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (value.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(value));
            var bytes = LibSystem.ToUtf8(value);
            fixed (byte* p = bytes)
            {
                if (LibSystem.ChDir(p) == 0) return;
                throw LibSystem.PosixFailure(LibSystem.Errno, value, isDirectory: true);
            }
        }

        public static string[] GetCommandLineArgs()
        {
#if MACOS
            int argc = *LibSystem.NSGetArgc();
            byte** argv = *LibSystem.NSGetArgv();
            if (argc <= 0 || argv == null) return new string[0];
            var args = new string[argc];
            for (int i = 0; i < argc; i++) args[i] = LibSystem.FromUtf8(argv[i]);
            return args;
#else
            var path = LibSystem.ToUtf8("/proc/self/cmdline");
            int fd;
            fixed (byte* p = path) fd = LibSystem.Open(p, LibSystem.O_RDONLY | LibSystem.O_CLOEXEC, 0);
            if (fd < 0) return new string[0];
            var buffer = new byte[1024];
            int total = 0;
            try
            {
                while (true)
                {
                    if (total == buffer.Length)
                    {
                        var grown = new byte[buffer.Length * 2];
                        Array.Copy(buffer, grown, total);
                        buffer = grown;
                    }
                    nint n;
                    fixed (byte* p = buffer) n = LibSystem.Read(fd, p + total, (nuint)(buffer.Length - total));
                    if (n < 0)
                    {
                        if (LibSystem.Errno == LibSystem.EINTR) continue;
                        break;
                    }
                    if (n == 0) break;
                    total += (int)n;
                }
            }
            finally { LibSystem.Close(fd); }
            if (total == 0) return new string[0];
            var list = new System.Collections.Generic.List<string>();
            int start = 0;
            for (int i = 0; i < total; i++)
            {
                if (buffer[i] == 0)
                {
                    list.Add(Encoding.UTF8.GetString(buffer, start, i - start));
                    start = i + 1;
                }
            }
            if (start < total) list.Add(Encoding.UTF8.GetString(buffer, start, total - start));
            var result = list.ToArray();
            Object.Free(list);
            return result;
#endif
        }

        public static string get_CommandLine()
        {
            var arguments = GetCommandLineArgs();
            var line = new StringBuilder();
            for (int i = 0; i < arguments.Length; i++) CommandLineArguments.Append(line, arguments[i]);
            var text = line.ToString();
            Object.Free(line);
            return text;
        }

        static void CheckVariable(string variable)
        {
            if (variable == null) throw new ArgumentNullException(nameof(variable));
            if (variable.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(variable));
            if (variable[0] == '\0') throw new ArgumentException("The first char in the string is the null character.", nameof(variable));
            if (variable.Contains('=')) throw new ArgumentException("Environment variable name cannot contain equal character.", nameof(variable));
        }

        public static void SetEnvironmentVariable(string variable, string? value)
        {
            CheckVariable(variable);
            var name = LibSystem.ToUtf8(variable);
            int rc;
            fixed (byte* n = name)
            {
                if (value == null) rc = LibSystem.UnsetEnv(n);
                else
                {
                    var val = LibSystem.ToUtf8(value);
                    fixed (byte* v = val) rc = LibSystem.SetEnv(n, v, 1);
                }
            }
            if (rc != 0) throw new ArgumentException(LibSystem.ErrorText(LibSystem.Errno));
        }

        public static string? GetEnvironmentVariable(string variable, EnvironmentVariableTarget target)
        {
            if (target == EnvironmentVariableTarget.Process) return GetEnvironmentVariable(variable);
            if (target != EnvironmentVariableTarget.User && target != EnvironmentVariableTarget.Machine)
                throw new ArgumentOutOfRangeException(nameof(target), target, "Illegal enum value: " + ((int)target).ToString() + ".");
            if (variable == null) throw new ArgumentNullException(nameof(variable));
            return null;
        }

        public static System.Collections.IDictionary GetEnvironmentVariables(EnvironmentVariableTarget target)
        {
            if (target == EnvironmentVariableTarget.Process) return GetEnvironmentVariables();
            if (target != EnvironmentVariableTarget.User && target != EnvironmentVariableTarget.Machine)
                throw new ArgumentOutOfRangeException(nameof(target), target, "Illegal enum value: " + ((int)target).ToString() + ".");
            return new NativeHashtable();
        }

        public static void SetEnvironmentVariable(string variable, string? value, EnvironmentVariableTarget target)
        {
            if (target == EnvironmentVariableTarget.Process)
            {
                SetEnvironmentVariable(variable, value);
                return;
            }
            if (target != EnvironmentVariableTarget.User && target != EnvironmentVariableTarget.Machine)
                throw new ArgumentOutOfRangeException(nameof(target), target, "Illegal enum value: " + ((int)target).ToString() + ".");
            CheckVariable(variable);
        }

        public static string ExpandEnvironmentVariables(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (name.Length == 0) return name;
            var sb = new StringBuilder();
            int i = 0;
            while (i < name.Length)
            {
                if (name[i] == '%')
                {
                    int end = name.IndexOf('%', i + 1);
                    if (end > i + 1)
                    {
                        var key = name.Substring(i + 1, end - i - 1);
                        var val = GetEnvironmentVariable(key);
                        if (val != null)
                        {
                            sb.Append(val);
                            i = end + 1;
                            continue;
                        }
                    }
                }
                sb.Append(name[i++]);
            }
            var result = sb.ToString();
            Object.Free(sb);
            return result;
        }

        public static string[] GetLogicalDrives() => DriveInfo.GetDrives().Length is var n && n > 0 ? DriveNames() : new string[] { "/" };

        static string[] DriveNames()
        {
            var drives = DriveInfo.GetDrives();
            var names = new string[drives.Length];
            for (int i = 0; i < drives.Length; i++) names[i] = drives[i].Name;
            return names;
        }

        public static string get_SystemDirectory() => "";

        public static long get_WorkingSet() => NativeDiagnostics.CommittedBytes();

        public static System.Version get_Version() => StaticVersionMembers.New(10, 0, 12);
        public static bool get_HasShutdownStarted() => false;

        public static string get_StackTrace()
        {
            nint* frames = stackalloc nint[StackTraces.Most];
            int count = LibSystem.Backtrace(frames, StackTraces.Most);
            var kept = StackTraces.Keep(frames, count);
            if (kept == 0) return "";
            var text = StackTraces.Format(kept);
            StackTraces.Release(kept);
            return text;
        }

        public static string get_UserName() => GetEnvironmentVariable("USER") ?? GetEnvironmentVariable("LOGNAME") ?? "";
        public static string get_UserDomainName() => get_MachineName();
        public static bool get_IsPrivilegedProcess() => LibSystem.GetEUid() == 0;
        public static bool get_UserInteractive() => true;

        public static NativeProcessCpuUsage get_CpuUsage() =>
            new NativeProcessCpuUsage(new NativeTimeSpan(0), new NativeTimeSpan(0));

        static System.OperatingSystem? s_osVersion;

        static int ParseLeadingInt(string s)
        {
            int n = 0;
            for (int i = 0; i < s.Length && s[i] >= '0' && s[i] <= '9'; i++) n = n * 10 + (s[i] - '0');
            return n;
        }

        public static System.OperatingSystem get_OSVersion()
        {
            if (s_osVersion != null) return s_osVersion;
#if MACOS
            int major = 22, minor = 0, build = 0;
            byte* uts = stackalloc byte[1280];
            if (LibSystem.Uname(uts) == 0)
            {
                var rel = LibSystem.FromUtf8(uts + 512);
                var parts = rel.Split('.');
                if (parts.Length >= 1) major = ParseLeadingInt(parts[0]);
                if (parts.Length >= 2) minor = ParseLeadingInt(parts[1]);
                if (parts.Length >= 3) build = ParseLeadingInt(parts[2]);
            }
#else
            int major = 6, minor = 0, build = 0;
            byte* uts = stackalloc byte[512];
            if (LibSystem.Uname(uts) == 0)
            {
                // Linux struct utsname: 65-byte fields (sysname @ 0, nodename @ 65, release @ 130, version @ 195).
                var rel = LibSystem.FromUtf8(uts + 130);
                var parts = rel.Split('.');
                if (parts.Length >= 1) major = ParseLeadingInt(parts[0]);
                if (parts.Length >= 2) minor = ParseLeadingInt(parts[1]);
                if (parts.Length >= 3) build = ParseLeadingInt(parts[2]);
            }
#endif
            long outside = Lasting.Begin();
            var version = StaticVersionMembers.New(major, minor, build, 0);
            var made = new NativeOperatingSystem(PlatformID.Unix, version, "");
            Lasting.End(outside);
            var result = (System.OperatingSystem)(object)made;
            if (System.Threading.Interlocked.CompareExchange(ref s_osVersion, result, null) is { } earlier)
            {
                Object.Free(made);
                return earlier;
            }
            return result;
        }

        public static string GetFolderPath(Environment.SpecialFolder folder) => FolderPath(folder, Environment.SpecialFolderOption.None);

        public static string GetFolderPath(Environment.SpecialFolder folder, Environment.SpecialFolderOption option)
        {
            if (option != Environment.SpecialFolderOption.None && option != Environment.SpecialFolderOption.Create && option != Environment.SpecialFolderOption.DoNotVerify)
                throw new ArgumentOutOfRangeException(nameof(option), option, "Illegal enum value: " + ((int)option).ToString() + ".");
            return FolderPath(folder, option);
        }

        static string FolderPath(Environment.SpecialFolder folder, Environment.SpecialFolderOption option)
        {
            var home = GetEnvironmentVariable("HOME") ?? "";
#if MACOS
            string path = folder switch
            {
                Environment.SpecialFolder.UserProfile => home,
                Environment.SpecialFolder.Desktop or Environment.SpecialFolder.DesktopDirectory => home.Length > 0 ? home + "/Desktop" : "",
                Environment.SpecialFolder.Personal => home.Length > 0 ? home + "/Documents" : "",
                Environment.SpecialFolder.Favorites => home.Length > 0 ? home + "/Library/Favorites" : "",
                Environment.SpecialFolder.MyMusic => home.Length > 0 ? home + "/Music" : "",
                Environment.SpecialFolder.MyPictures => home.Length > 0 ? home + "/Pictures" : "",
                Environment.SpecialFolder.MyVideos => home.Length > 0 ? home + "/Movies" : "",
                Environment.SpecialFolder.ApplicationData => home.Length > 0 ? home + "/Library/Application Support" : "",
                Environment.SpecialFolder.LocalApplicationData => home.Length > 0 ? home + "/Library/Application Support" : "",
                Environment.SpecialFolder.CommonApplicationData => "/usr/share",
                Environment.SpecialFolder.ProgramFiles => "/Applications",
                Environment.SpecialFolder.Fonts => home.Length > 0 ? home + "/Library/Fonts" : "",
                Environment.SpecialFolder.Templates => home.Length > 0 ? home + "/Templates" : "",
                Environment.SpecialFolder.InternetCache => home.Length > 0 ? home + "/Library/Caches" : "",
                _ => "",
            };
#else
            string? xdgConfig = GetEnvironmentVariable("XDG_CONFIG_HOME");
            string? xdgData = GetEnvironmentVariable("XDG_DATA_HOME");
            string? xdgCache = GetEnvironmentVariable("XDG_CACHE_HOME");
            string path = folder switch
            {
                Environment.SpecialFolder.UserProfile => home,
                Environment.SpecialFolder.Desktop or Environment.SpecialFolder.DesktopDirectory => home.Length > 0 ? home + "/Desktop" : "",
                Environment.SpecialFolder.Personal => home.Length > 0 ? home + "/Documents" : "",
                Environment.SpecialFolder.MyMusic => home.Length > 0 ? home + "/Music" : "",
                Environment.SpecialFolder.MyPictures => home.Length > 0 ? home + "/Pictures" : "",
                Environment.SpecialFolder.MyVideos => home.Length > 0 ? home + "/Videos" : "",
                Environment.SpecialFolder.ApplicationData => !string.IsNullOrEmpty(xdgConfig) ? xdgConfig : (home.Length > 0 ? home + "/.config" : ""),
                Environment.SpecialFolder.LocalApplicationData => !string.IsNullOrEmpty(xdgData) ? xdgData : (home.Length > 0 ? home + "/.local/share" : ""),
                Environment.SpecialFolder.CommonApplicationData => "/usr/share",
                Environment.SpecialFolder.Fonts => home.Length > 0 ? home + "/.fonts" : "",
                Environment.SpecialFolder.Templates => home.Length > 0 ? home + "/Templates" : "",
                Environment.SpecialFolder.CommonTemplates => "/usr/share/templates",
                Environment.SpecialFolder.InternetCache => !string.IsNullOrEmpty(xdgCache) ? xdgCache : (home.Length > 0 ? home + "/.cache" : ""),
                _ => "",
            };
#endif
            if (path.Length > 0 && option == Environment.SpecialFolderOption.Create && !Directory.Exists(path))
                Directory.CreateDirectory(path);
            return path;
        }

        public static void FailFast(string? message) => FailFast(message, null);

        public static void FailFast(string? message, Exception? exception)
        {
            nint* frames = stackalloc nint[StackTraces.Most];
            var kept = StackTraces.Keep(frames, LibSystem.Backtrace(frames, StackTraces.Most));
            var text = new StringBuilder("Process terminated.\n");
            text.Append(message ?? "Runtime operation halted by call to System.Environment.FailFast(). (0x80131623)").Append('\n');
            if (kept != 0) text.Append(StackTraces.Format(kept)).Append('\n');
            if (exception != null) text.Append(exception.ToString());
            EndFailingFast(text.ToString());
        }

        internal static void EndFailingFast(string text)
        {
            Console.Error.Write(text);
            Console.Error.Flush();
            LibSystem.ExitProcess(134);
        }
    }

    static unsafe class Assertions
    {
        public static void Failed(string? message, string? detail)
        {
            nint* frames = stackalloc nint[StackTraces.Most];
            var kept = StackTraces.Keep(frames, LibSystem.Backtrace(frames, StackTraces.Most));
            var text = new StringBuilder("Process terminated.\nAssertion failed.\n");
            Line(text, message);
            Line(text, detail);
            if (kept != 0) text.Append(StackTraces.Format(kept));
            StaticEnvironmentMembers.EndFailingFast(text.Append('\n').ToString());
        }

        static void Line(StringBuilder text, string? part)
        {
            if (part == null) return;
            part = part.Trim();
            if (part.Length > 0) text.Append(part).Append('\n');
        }
    }

    static class StaticOperatingSystemMembers
    {
        public static bool IsWindows() => false;
#if LINUX
        public static bool IsLinux() => true;
        public static bool IsMacOS() => false;
#else
        public static bool IsLinux() => false;
        public static bool IsMacOS() => true;
#endif
        public static bool IsFreeBSD() => false;
        public static bool IsAndroid() => false;
        public static bool IsIOS() => false;
        public static bool IsBrowser() => false;
        public static bool IsWasi() => false;
        public static bool IsOSPlatform(string platform)
        {
            if (platform == null) throw new ArgumentNullException(nameof(platform));
#if LINUX
            return string.Equals(platform, "LINUX", StringComparison.OrdinalIgnoreCase);
#else
            return string.Equals(platform, "OSX", StringComparison.OrdinalIgnoreCase)
                || string.Equals(platform, "MACOS", StringComparison.OrdinalIgnoreCase);
#endif
        }
    }

    static unsafe class StaticRuntimeInformationMembers
    {
#if ARM64
        public static Architecture get_OSArchitecture() => Architecture.Arm64;
        public static Architecture get_ProcessArchitecture() => Architecture.Arm64;
#else
        public static Architecture get_OSArchitecture() => Architecture.X64;
        public static Architecture get_ProcessArchitecture() => Architecture.X64;
#endif
        public static string get_OSDescription()
        {
#if MACOS
            byte* uts = stackalloc byte[1280];
            if (LibSystem.Uname(uts) == 0)
                return LibSystem.FromUtf8(uts) + " " + LibSystem.FromUtf8(uts + 512) + " " + LibSystem.FromUtf8(uts + 768);
            return "Darwin";
#else
            byte* uts = stackalloc byte[512];
            if (LibSystem.Uname(uts) == 0)
                return LibSystem.FromUtf8(uts) + " " + LibSystem.FromUtf8(uts + 130) + " " + LibSystem.FromUtf8(uts + 195);
            return "Linux";
#endif
        }
        public static string get_FrameworkDescription() => "Native C#";
    }
}

#endif
