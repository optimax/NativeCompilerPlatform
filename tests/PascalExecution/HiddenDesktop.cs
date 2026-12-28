using System.Collections;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

// Launches PascalExecution's child programs on an isolated Win32 desktop (CreateDesktopW + CreateProcessW lpDesktop),
// following the OnDesk pattern (tests\NativeUiWindowsWin32\OnDesk.cs; AGENTS.md section 11), so no test window or
// message box can ever appear on or steal focus from the user's desktop.
internal sealed class HiddenProcess : IDisposable
{
    private readonly nint _processHandle;
    private readonly DateTime _startTime;
    private bool _disposed;

    internal HiddenProcess(nint processHandle, DateTime startTime, Task<string> output, Task<string> error)
    {
        _processHandle = processHandle;
        _startTime = startTime;
        Output = output;
        Error = error;
    }

    internal Task<string> Output { get; }
    internal Task<string> Error { get; }
    internal DateTime StartTime => _startTime;

    internal bool WaitForExit(int milliseconds) =>
        HiddenDesktop.WaitForSingleObject(_processHandle, (uint)milliseconds) == HiddenDesktop.WAIT_OBJECT_0;

    internal TimeSpan TotalProcessorTime
    {
        get
        {
            if (!HiddenDesktop.GetProcessTimes(_processHandle, out _, out _, out long kernel, out long user))
                throw new InvalidOperationException("GetProcessTimes failed.");
            return TimeSpan.FromTicks(kernel + user);
        }
    }

    internal int ExitCode
    {
        get
        {
            if (!HiddenDesktop.GetExitCodeProcess(_processHandle, out uint code))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            return unchecked((int)code);
        }
    }

    internal void Kill() => HiddenDesktop.TerminateProcess(_processHandle, 1);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        HiddenDesktop.CloseHandle(_processHandle);
    }
}

internal static class HiddenDesktop
{
    internal const uint WAIT_OBJECT_0 = 0x00000000;
    private const uint DESKTOP_ALL_ACCESS = 0x000F01FF;
    private const uint HANDLE_FLAG_INHERIT = 0x00000001;
    private const uint STARTF_USESTDHANDLES = 0x00000100;
    private const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
    private const uint GENERIC_READ = 0x80000000;
    private const uint FILE_SHARE_READ = 0x00000001;
    private const uint FILE_SHARE_WRITE = 0x00000002;
    private const uint OPEN_EXISTING = 3;

    private static readonly object s_spawnLock = new();
    private static readonly string s_desktopName;
    private static readonly nint s_desktopHandle;

    static HiddenDesktop()
    {
        s_desktopName = $"PascalExecution_{Environment.ProcessId}_{Environment.TickCount64:x}";
        s_desktopHandle = CreateDesktopW(s_desktopName, null, nint.Zero, 0, DESKTOP_ALL_ACCESS, nint.Zero);
        if (s_desktopHandle == nint.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"CreateDesktopW({s_desktopName}) failed.");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => CloseDesktop(s_desktopHandle);
    }

    internal static HiddenProcess Start(
        string executable,
        string arguments,
        string? input,
        IReadOnlyDictionary<string, string?>? envOverrides = null,
        bool captureError = false)
    {
        var commandLine = string.IsNullOrEmpty(arguments)
            ? $"\"{executable}\""
            : $"\"{executable}\" {arguments}";
        var cmdBuffer = new char[commandLine.Length + 1];
        commandLine.CopyTo(0, cmdBuffer, 0, commandLine.Length);

        byte[]? envBytes = envOverrides is not null ? BuildEnvironmentBlock(envOverrides) : null;

        nint outRead = nint.Zero, outWrite = nint.Zero;
        nint errRead = nint.Zero, errWrite = nint.Zero;
        nint inRead = nint.Zero, inWrite = nint.Zero;
        nint processHandle = nint.Zero;
        DateTime startTime;

        // Serialize pipe creation + CreateProcessW + closing child pipe ends so no parallel worker thread can
        // accidentally inherit another thread's pipe handles (which would delay EOF or deadlock ReadToEndAsync).
        lock (s_spawnLock)
        {
            try
            {
                var sa = new SECURITY_ATTRIBUTES
                {
                    nLength = Marshal.SizeOf<SECURITY_ATTRIBUTES>(),
                    lpSecurityDescriptor = nint.Zero,
                    bInheritHandle = 1,
                };

                if (!CreatePipe(out outRead, out outWrite, ref sa, 0))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "CreatePipe(stdout) failed.");
                SetHandleInformation(outRead, HANDLE_FLAG_INHERIT, 0);

                if (!CreatePipe(out errRead, out errWrite, ref sa, 0))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "CreatePipe(stderr) failed.");
                SetHandleInformation(errRead, HANDLE_FLAG_INHERIT, 0);

                if (input is not null)
                {
                    if (!CreatePipe(out inRead, out inWrite, ref sa, 0))
                        throw new Win32Exception(Marshal.GetLastWin32Error(), "CreatePipe(stdin) failed.");
                    SetHandleInformation(inWrite, HANDLE_FLAG_INHERIT, 0);
                }
                else
                {
                    inRead = CreateFileW("NUL", GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, ref sa, OPEN_EXISTING, 0, nint.Zero);
                    if (inRead == new nint(-1))
                        throw new Win32Exception(Marshal.GetLastWin32Error(), "CreateFileW(NUL) failed.");
                }

                var si = new STARTUPINFOW
                {
                    cb = (uint)Marshal.SizeOf<STARTUPINFOW>(),
                    lpDesktop = s_desktopName,
                    dwFlags = STARTF_USESTDHANDLES,
                    hStdInput = inRead,
                    hStdOutput = outWrite,
                    hStdError = errWrite,
                };

                var envPin = envBytes is not null ? GCHandle.Alloc(envBytes, GCHandleType.Pinned) : default;
                try
                {
                    nint envPtr = envPin.IsAllocated ? envPin.AddrOfPinnedObject() : nint.Zero;
                    uint flags = envPin.IsAllocated ? CREATE_UNICODE_ENVIRONMENT : 0;
                    startTime = DateTime.Now;
                    if (!CreateProcessW(executable, cmdBuffer, nint.Zero, nint.Zero, true, flags, envPtr, null, ref si, out var pi))
                        throw new Win32Exception(Marshal.GetLastWin32Error(), $"CreateProcessW({executable}) failed.");
                    processHandle = pi.hProcess;
                    CloseHandle(pi.hThread);
                }
                finally
                {
                    if (envPin.IsAllocated) envPin.Free();
                }
            }
            catch
            {
                if (outRead != nint.Zero) CloseHandle(outRead);
                if (errRead != nint.Zero) CloseHandle(errRead);
                if (inWrite != nint.Zero) CloseHandle(inWrite);
                throw;
            }
            finally
            {
                if (outWrite != nint.Zero) CloseHandle(outWrite);
                if (errWrite != nint.Zero) CloseHandle(errWrite);
                if (inRead != nint.Zero && inRead != new nint(-1)) CloseHandle(inRead);
            }
        }

        var outputTask = ReadAllAsync(outRead);
        var errorTask = captureError ? ReadAllAsync(errRead) : DrainAsync(errRead);

        if (input is not null)
        {
            using var inStream = new FileStream(new SafeFileHandle(inWrite, ownsHandle: true), FileAccess.Write);
            using var writer = new StreamWriter(inStream, new UTF8Encoding(false));
            writer.Write(input);
        }

        return new HiddenProcess(processHandle, startTime, outputTask, errorTask);
    }

    private static Task<string> ReadAllAsync(nint handle) => Task.Run(() =>
    {
        using var stream = new FileStream(new SafeFileHandle(handle, ownsHandle: true), FileAccess.Read);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    });

    private static Task<string> DrainAsync(nint handle) => Task.Run(() =>
    {
        using var stream = new FileStream(new SafeFileHandle(handle, ownsHandle: true), FileAccess.Read);
        var buffer = new byte[4096];
        while (stream.Read(buffer, 0, buffer.Length) > 0) { }
        return "";
    });

    private static byte[] BuildEnvironmentBlock(IReadOnlyDictionary<string, string?> overrides)
    {
        var env = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string key && entry.Value is string val)
                env[key] = val;
        }
        foreach (var (key, val) in overrides)
        {
            if (val is null) env.Remove(key);
            else env[key] = val;
        }
        var sb = new StringBuilder();
        foreach (var (key, val) in env)
            sb.Append(key).Append('=').Append(val).Append('\0');
        sb.Append('\0');
        return Encoding.Unicode.GetBytes(sb.ToString());
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SECURITY_ATTRIBUTES
    {
        public int nLength;
        public nint lpSecurityDescriptor;
        public int bInheritHandle;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct STARTUPINFOW
    {
        public uint cb;
        public string? lpReserved;
        public string? lpDesktop;
        public string? lpTitle;
        public uint dwX, dwY, dwXSize, dwYSize;
        public uint dwXCountChars, dwYCountChars;
        public uint dwFillAttribute;
        public uint dwFlags;
        public ushort wShowWindow;
        public ushort cbReserved2;
        public nint lpReserved2;
        public nint hStdInput;
        public nint hStdOutput;
        public nint hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_INFORMATION
    {
        public nint hProcess;
        public nint hThread;
        public uint dwProcessId;
        public uint dwThreadId;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateDesktopW(
        string lpszDesktop, string? lpszDevice, nint pDevmode, uint dwFlags, uint dwDesiredAccess, nint lpsa);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseDesktop(nint hDesktop);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreatePipe(
        out nint hReadPipe, out nint hWritePipe, ref SECURITY_ATTRIBUTES lpPipeAttributes, uint nSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetHandleInformation(nint hObject, uint dwMask, uint dwFlags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateFileW(
        string lpFileName, uint dwDesiredAccess, uint dwShareMode,
        ref SECURITY_ATTRIBUTES lpSecurityAttributes, uint dwCreationDisposition,
        uint dwFlagsAndAttributes, nint hTemplateFile);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessW(
        string? lpApplicationName,
        [In, Out] char[] lpCommandLine,
        nint lpProcessAttributes,
        nint lpThreadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool bInheritHandles,
        uint dwCreationFlags,
        nint lpEnvironment,
        string? lpCurrentDirectory,
        ref STARTUPINFOW lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern uint WaitForSingleObject(nint hHandle, uint dwMilliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetProcessTimes(
        nint hProcess, out long lpCreationTime, out long lpExitTime, out long lpKernelTime, out long lpUserTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetExitCodeProcess(nint hProcess, out uint lpExitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool TerminateProcess(nint hProcess, uint uExitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(nint hObject);
}
