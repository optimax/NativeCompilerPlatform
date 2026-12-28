// .NET's Process and ProcessStartInfo in the native core (TO-DO "Self-Hosting: Processes and Threads"), as the compiler
// starts lld-link and llvm-dlltool: a program started by kernel32's CreateProcessW with its command line made
// as .NET makes it (the file name quoted, each argument as PasteArguments quotes it), its standard output and error
// redirected to pipes where asked, else the program's own, its exit code. A Native C# program has one thread, so reading
// one pipe to its end while the started program fills the other could wait forever: a process's pipes are read together
// (NativeCore.ProcessOutput), what arrives on either kept until it is read, and waiting for the exit reads them too.
// ArgumentList is the core's List<string>, where .NET's is a Collection<string>; UseShellExecute and a redirected
// standard input are refused.
#nullable enable

namespace System.Diagnostics
{
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    public sealed class ProcessStartInfo
    {
        public ProcessStartInfo() { }

        public ProcessStartInfo(string fileName) { FileName = fileName; }

        public ProcessStartInfo(string fileName, string? arguments)
        {
            FileName = fileName;
            Arguments = arguments ?? "";
        }

        public ProcessStartInfo(string fileName, IEnumerable<string> arguments)
        {
            FileName = fileName;
            if (arguments == null) throw new ArgumentNullException(nameof(arguments));
            foreach (var argument in arguments) ArgumentList.Add(argument);
        }

        ~ProcessStartInfo()
        {
            Object.Free(ArgumentList);
        }

        public string FileName { get; set; } = "";
        public string Arguments { get; set; } = "";
        public List<string> ArgumentList { get; } = new List<string>();
        public bool UseShellExecute { get; set; }
        public bool RedirectStandardInput { get; set; }
        public bool RedirectStandardOutput { get; set; }
        public bool RedirectStandardError { get; set; }
        public bool CreateNoWindow { get; set; }
        public string WorkingDirectory { get; set; } = "";
        public Encoding? StandardOutputEncoding { get; set; }
        public Encoding? StandardErrorEncoding { get; set; }
    }

    public sealed unsafe class Process : IDisposable
    {
        const uint Infinite = 0xFFFFFFFF, WaitObject0 = 0, StartUseStdHandles = 0x100, CreateNoWindowFlag = 0x08000000;

        nint _process, _thread;
        NativeCore.ProcessOutput? _output;
        StreamReader? _standardOutput, _standardError;
        bool _exited;
        int _exitCode;

        Process() { }

        public static Process Start(ProcessStartInfo startInfo)
        {
            if (startInfo == null) throw new ArgumentNullException(nameof(startInfo));
            if (startInfo.FileName.Length == 0) throw new InvalidOperationException("Cannot start process because a file name has not been provided.");
            if (startInfo.UseShellExecute || startInfo.RedirectStandardInput) throw new PlatformNotSupportedException("A native program starts others without the shell, with their standard input its own.");
            var process = new Process();
#if UNIX
            int outRead = -1, outWrite = -1, errRead = -1, errWrite = -1;
            if (startInfo.RedirectStandardOutput)
            {
                int* fds = stackalloc int[2];
                if (NativeCore.LibSystem.Pipe(fds) != 0) throw new System.ComponentModel.Win32Exception(NativeCore.LibSystem.Errno, "A pipe could not be made.");
                outRead = fds[0]; outWrite = fds[1];
                NativeCore.LibSystem.FCntl(outRead, NativeCore.LibSystem.F_SETFD, NativeCore.LibSystem.FD_CLOEXEC);
            }
            if (startInfo.RedirectStandardError)
            {
                int* fds = stackalloc int[2];
                if (NativeCore.LibSystem.Pipe(fds) != 0)
                {
                    if (outRead >= 0) NativeCore.LibSystem.Close(outRead);
                    if (outWrite >= 0) NativeCore.LibSystem.Close(outWrite);
                    throw new System.ComponentModel.Win32Exception(NativeCore.LibSystem.Errno, "A pipe could not be made.");
                }
                errRead = fds[0]; errWrite = fds[1];
                NativeCore.LibSystem.FCntl(errRead, NativeCore.LibSystem.F_SETFD, NativeCore.LibSystem.FD_CLOEXEC);
            }
#if MACOS
            nint actions = 0;
            void* actionsPtr = &actions;
#else
            // Linux glibc posix_spawn_file_actions_t is 80 bytes (10 longs for 8-byte alignment).
            long* actionsBuf = stackalloc long[10];
            for (int i = 0; i < 10; i++) actionsBuf[i] = 0;
            void* actionsPtr = actionsBuf;
#endif
            NativeCore.LibSystem.SpawnFileActionsInit(actionsPtr);
            byte[]? chdirBytes = null;
            try
            {
                if (outWrite >= 0)
                {
                    NativeCore.LibSystem.SpawnFileActionsAddDup2(actionsPtr, outWrite, NativeCore.LibSystem.StdOutput);
                    NativeCore.LibSystem.SpawnFileActionsAddClose(actionsPtr, outWrite);
                }
                if (errWrite >= 0)
                {
                    NativeCore.LibSystem.SpawnFileActionsAddDup2(actionsPtr, errWrite, NativeCore.LibSystem.StdError);
                    NativeCore.LibSystem.SpawnFileActionsAddClose(actionsPtr, errWrite);
                }
                if (startInfo.WorkingDirectory.Length > 0)
                {
                    chdirBytes = NativeCore.LibSystem.ToUtf8(Path.GetFullPath(startInfo.WorkingDirectory));
                    fixed (byte* wd = chdirBytes)
                        NativeCore.LibSystem.SpawnFileActionsAddChDir(actionsPtr, wd);
                }
                var argStrings = BuildArgv(startInfo);
                var utf8Args = new byte[argStrings.Count][];
                for (int i = 0; i < argStrings.Count; i++) utf8Args[i] = NativeCore.LibSystem.ToUtf8(argStrings[i]);
                byte** argv = (byte**)NativeCore.LibSystem.Calloc((nuint)(argStrings.Count + 1), (nuint)sizeof(byte*));
                if (argv == null) throw new OutOfMemoryException();
                int pid = 0;
                int rc;
                try
                {
                    for (int i = 0; i < utf8Args.Length; i++)
                    {
                        var bytes = utf8Args[i];
                        byte* copy = (byte*)NativeCore.LibSystem.Malloc((nuint)bytes.Length);
                        if (copy == null) throw new OutOfMemoryException();
                        for (int j = 0; j < bytes.Length; j++) copy[j] = bytes[j];
                        argv[i] = copy;
                    }
                    argv[utf8Args.Length] = null;
                    var envp = NativeCore.LibSystem.GetEnviron();
                    rc = NativeCore.LibSystem.PosixSpawnP(&pid, argv[0], actionsPtr, null, argv, envp);
                }
                finally
                {
                    for (int i = 0; i < utf8Args.Length; i++) if (argv[i] != null) NativeCore.LibSystem.Free(argv[i]);
                    NativeCore.LibSystem.Free(argv);
                    Object.Free(argStrings);
                }
                if (outWrite >= 0) NativeCore.LibSystem.Close(outWrite);
                if (errWrite >= 0) NativeCore.LibSystem.Close(errWrite);
                if (rc != 0)
                {
                    if (outRead >= 0) NativeCore.LibSystem.Close(outRead);
                    if (errRead >= 0) NativeCore.LibSystem.Close(errRead);
                    throw new System.ComponentModel.Win32Exception(rc, $"An error occurred trying to start process '{startInfo.FileName}' with working directory '{(startInfo.WorkingDirectory.Length == 0 ? Path.GetFullPath(".") : startInfo.WorkingDirectory)}'. " + NativeCore.LibSystem.ErrorText(rc));
                }
                process._process = pid;
                if (outRead >= 0 || errRead >= 0)
                {
                    process._output = new NativeCore.ProcessOutput(outRead, errRead);
                    if (outRead >= 0) process._standardOutput = new StreamReader(new NativeCore.ProcessOutputStream(process._output, 0), startInfo.StandardOutputEncoding ?? new UTF8Encoding(false));
                    if (errRead >= 0) process._standardError = new StreamReader(new NativeCore.ProcessOutputStream(process._output, 1), startInfo.StandardErrorEncoding ?? new UTF8Encoding(false));
                }
                return process;
            }
            finally
            {
                NativeCore.LibSystem.SpawnFileActionsDestroy(actionsPtr);
            }
#else
            nint outputRead = 0, outputWrite = 0, errorRead = 0, errorWrite = 0;
            if (startInfo.RedirectStandardOutput) Pipe(&outputRead, &outputWrite);
            if (startInfo.RedirectStandardError) Pipe(&errorRead, &errorWrite);
#if X86
            var startup = new byte[68];       // STARTUPINFOW (Win32)
            var information = new byte[16];   // PROCESS_INFORMATION (Win32)
#else
            var startup = new byte[104];      // STARTUPINFOW (Win64)
            var information = new byte[24];   // PROCESS_INFORMATION (Win64)
#endif
            int started;
            fixed (byte* s = startup)
            {
#if X86
                *(uint*)s = 68;
                *(uint*)(s + 44) = StartUseStdHandles;
                *(nint*)(s + 56) = NativeCore.Kernel32.GetStdHandle(-10);
                *(nint*)(s + 60) = startInfo.RedirectStandardOutput ? outputWrite : NativeCore.Kernel32.GetStdHandle(NativeCore.Kernel32.StdOutput);
                *(nint*)(s + 64) = startInfo.RedirectStandardError ? errorWrite : NativeCore.Kernel32.GetStdHandle(NativeCore.Kernel32.StdError);
#else
                *(uint*)s = 104;
                *(uint*)(s + 60) = StartUseStdHandles;
                *(nint*)(s + 80) = NativeCore.Kernel32.GetStdHandle(-10);
                *(nint*)(s + 88) = startInfo.RedirectStandardOutput ? outputWrite : NativeCore.Kernel32.GetStdHandle(NativeCore.Kernel32.StdOutput);
                *(nint*)(s + 96) = startInfo.RedirectStandardError ? errorWrite : NativeCore.Kernel32.GetStdHandle(NativeCore.Kernel32.StdError);
#endif
                fixed (char* commandLine = NativeCore.Kernel32.Text(CommandLine(startInfo)))
                fixed (byte* p = information)
                {
                    if (startInfo.WorkingDirectory.Length == 0)
                        started = NativeCore.Kernel32.CreateProcessW(null, commandLine, 0, 0, 1, startInfo.CreateNoWindow ? CreateNoWindowFlag : 0, 0, null, s, p);
                    else
                        fixed (char* directory = NativeCore.Kernel32.Text(Path.GetFullPath(startInfo.WorkingDirectory)))
                            started = NativeCore.Kernel32.CreateProcessW(null, commandLine, 0, 0, 1, startInfo.CreateNoWindow ? CreateNoWindowFlag : 0, 0, directory, s, p);
                    process._process = *(nint*)p;
#if X86
                    process._thread = *(nint*)(p + 4);
#else
                    process._thread = *(nint*)(p + 8);
#endif
                }
            }
            // The child has its ends of the pipes; the parent's copies would keep them open.
            if (outputWrite != 0) NativeCore.Kernel32.CloseHandle(outputWrite);
            if (errorWrite != 0) NativeCore.Kernel32.CloseHandle(errorWrite);
            if (started == 0)
            {
                var error = (int)NativeCore.Kernel32.GetLastError();
                if (outputRead != 0) NativeCore.Kernel32.CloseHandle(outputRead);
                if (errorRead != 0) NativeCore.Kernel32.CloseHandle(errorRead);
                throw new System.ComponentModel.Win32Exception(error, $"An error occurred trying to start process '{startInfo.FileName}' with working directory '{(startInfo.WorkingDirectory.Length == 0 ? Path.GetFullPath(".") : startInfo.WorkingDirectory)}'. "
                    + (error == 2 ? "The system cannot find the file specified." : "The system error code is " + error + "."));
            }
            if (outputRead != 0 || errorRead != 0)
            {
                process._output = new NativeCore.ProcessOutput(outputRead, errorRead);
                if (outputRead != 0) process._standardOutput = new StreamReader(new NativeCore.ProcessOutputStream(process._output, 0), startInfo.StandardOutputEncoding ?? new UTF8Encoding(false));
                if (errorRead != 0) process._standardError = new StreamReader(new NativeCore.ProcessOutputStream(process._output, 1), startInfo.StandardErrorEncoding ?? new UTF8Encoding(false));
            }
            return process;
#endif
        }

#if UNIX
        static List<string> BuildArgv(ProcessStartInfo startInfo)
        {
            var args = new List<string>();
            args.Add(startInfo.FileName);
            if (startInfo.ArgumentList.Count > 0)
            {
                for (int i = 0; i < startInfo.ArgumentList.Count; i++) args.Add(startInfo.ArgumentList[i]);
            }
            else if (startInfo.Arguments.Length > 0)
            {
                var line = startInfo.Arguments;
                int i = 0;
                while (i < line.Length)
                {
                    while (i < line.Length && (line[i] == ' ' || line[i] == '\t')) i++;
                    if (i >= line.Length) break;
                    var sb = new StringBuilder();
                    bool quoted = false;
                    while (i < line.Length && (quoted || (line[i] != ' ' && line[i] != '\t')))
                    {
                        if (line[i] == '"') { quoted = !quoted; i++; }
                        else if (line[i] == '\\' && i + 1 < line.Length && (line[i + 1] == '"' || line[i + 1] == '\\')) { sb.Append(line[i + 1]); i += 2; }
                        else sb.Append(line[i++]);
                    }
                    args.Add(sb.ToString());
                    Object.Free(sb);
                }
            }
            return args;
        }
#endif

#if !UNIX
        /// <summary>An inheritable pipe whose read end is not inherited.</summary>
        static void Pipe(nint* read, nint* write)
        {
#if X86
            var attributes = new byte[12];   // SECURITY_ATTRIBUTES (Win32), inheritable
#else
            var attributes = new byte[24];   // SECURITY_ATTRIBUTES (Win64), inheritable
#endif
            fixed (byte* a = attributes)
            {
#if X86
                *(uint*)a = 12;
                *(int*)(a + 8) = 1;
#else
                *(uint*)a = 24;
                *(int*)(a + 16) = 1;
#endif
                if (NativeCore.Kernel32.CreatePipe(read, write, a, 0) == 0) throw new System.ComponentModel.Win32Exception((int)NativeCore.Kernel32.GetLastError(), "A pipe could not be made.");
            }
            NativeCore.Kernel32.SetHandleInformation(*read, 1, 0);
        }
#endif

        /// <summary>The command line as .NET makes it: the file name quoted, then the argument list's, each quoted as needed, or else Arguments.</summary>
        static string CommandLine(ProcessStartInfo startInfo)
        {
            var line = new StringBuilder();
            var fileName = startInfo.FileName.Trim();
            var quoted = fileName.Length >= 2 && fileName[0] == '"' && fileName[fileName.Length - 1] == '"';
            if (!quoted) line.Append('"');
            line.Append(fileName);
            if (!quoted) line.Append('"');
            if (startInfo.ArgumentList.Count > 0)
                foreach (var argument in startInfo.ArgumentList) AppendArgument(line, argument);
            else if (startInfo.Arguments.Length > 0) line.Append(' ').Append(startInfo.Arguments);
            var text = line.ToString();
            Object.Free(line);
            return text;
        }

        /// <summary>An argument as the C runtime's parser reads it back: as it is without white space or quotes, else quoted, backslashes before a quote doubled.</summary>
        static void AppendArgument(StringBuilder line, string argument)
        {
            line.Append(' ');
            var plain = argument.Length > 0;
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
                if (c == '"') line.Append('\\');
                line.Append(c);
            }
            line.Append('"');
        }

        public StreamReader StandardOutput => _standardOutput ?? throw new InvalidOperationException("StandardOut has not been redirected or the process hasn't started yet.");

        public StreamReader StandardError => _standardError ?? throw new InvalidOperationException("StandardError has not been redirected.");

        public bool HasExited => Wait(0);

        public int ExitCode
        {
            get
            {
                if (!Wait(0)) throw new InvalidOperationException("Process must exit before requested information can be determined.");
                return _exitCode;
            }
        }

        public void WaitForExit() => Wait(Infinite);

        public bool WaitForExit(int milliseconds) => Wait(milliseconds < 0 ? Infinite : (uint)milliseconds);

        /// <summary>Whether the process exited within the time, its pipes read meanwhile.</summary>
        bool Wait(uint milliseconds)
        {
            if (_exited) return true;
#if UNIX
            var started = NativeCore.LibSystem.PerformanceCounter();
            var frequency = NativeCore.LibSystem.PerformanceFrequency();
            while (true)
            {
                _output?.Pump();
                int status = 0;
                int opts = (_output == null && milliseconds == Infinite) ? 0 : NativeCore.LibSystem.WNOHANG;
                int waited = NativeCore.LibSystem.WaitPid((int)_process, &status, opts);
                if (waited == (int)_process || (waited < 0 && NativeCore.LibSystem.Errno == NativeCore.LibSystem.ECHILD))
                {
                    if ((status & 0x7F) == 0) _exitCode = (status >> 8) & 0xFF;
                    else _exitCode = 128 + (status & 0x7F);
                    _exited = true;
                    _output?.Pump();
                    return true;
                }
                if (milliseconds == 0) return false;
                if (milliseconds != Infinite && (NativeCore.LibSystem.PerformanceCounter() - started) * 1000 / frequency >= milliseconds) return false;
                NativeCore.LibSystem.SleepMs(1);
            }
#else
            var started = NativeCore.Kernel32.PerformanceCounter();
            var frequency = NativeCore.Kernel32.PerformanceFrequency();
            while (true)
            {
                _output?.Pump();
                if (NativeCore.Kernel32.WaitForSingleObject(_process, _output == null ? milliseconds : 1) == WaitObject0)
                {
                    uint code;
                    NativeCore.Kernel32.GetExitCodeProcess(_process, &code);
                    _exitCode = (int)code;
                    _exited = true;
                    return true;
                }
                if (_output == null) return false;
                if (milliseconds != Infinite && (NativeCore.Kernel32.PerformanceCounter() - started) * 1000 / frequency >= milliseconds) return false;
            }
#endif
        }

        public void Kill()
        {
#if UNIX
            if (!_exited && _process > 0) NativeCore.LibSystem.Kill((int)_process, NativeCore.LibSystem.SIGKILL);
#else
            if (!_exited) NativeCore.Kernel32.TerminateProcess(_process, 0xFFFFFFFF);
#endif
        }

        public void Dispose()
        {
#if UNIX
            _process = 0;
            _thread = 0;
#else
            if (_process != 0) NativeCore.Kernel32.CloseHandle(_process);
            if (_thread != 0) NativeCore.Kernel32.CloseHandle(_thread);
            _process = 0;
            _thread = 0;
#endif
            _output?.Dispose();
        }
    }
}

namespace System.ComponentModel
{
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    /// <summary>A failure of the system, by its error code (TO-DO "Self-Hosting: Processes and Threads").</summary>
    public class Win32Exception : Exception
    {
        public Win32Exception() : base("The operation completed successfully.") { }
        public Win32Exception(int error) : base("The system error code is " + error + ".") { NativeErrorCode = error; }
        public Win32Exception(int error, string? message) : base(message) { NativeErrorCode = error; }
        public Win32Exception(string? message) : base(message) { }
        public int NativeErrorCode { get; }
    }
}

namespace NativeCore
{
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    /// <summary>
    /// A started process's redirected standard output (0) and error (1), read together: Pump reads what each pipe has into
    /// its bytes, without waiting, and marks a pipe whose writer closed; Read takes a pipe's bytes, pumping until it has
    /// some or is at its end.
    /// </summary>
    sealed unsafe class ProcessOutput : System.IDisposable
    {
        readonly nint[] _pipes = new nint[2];
        readonly bool[] _open = new bool[2];
        readonly byte[][] _bytes = { new byte[0], new byte[0] };
        readonly int[] _start = new int[2], _end = new int[2];

        public ProcessOutput(nint output, nint error)
        {
            _pipes[0] = output;
            _pipes[1] = error;
#if UNIX
            _open[0] = output >= 0;
            _open[1] = error >= 0;
#else
            _open[0] = output != 0;
            _open[1] = error != 0;
#endif
        }

        /// <summary>Reads what the open pipes have; whether anything arrived or a pipe ended.</summary>
        public bool Pump()
        {
            bool changed = false;
            for (int pipe = 0; pipe < 2; pipe++)
            {
                if (!_open[pipe]) continue;
#if UNIX
                // struct pollfd { int fd; short events; short revents; } = 8 bytes
                byte* pfd = stackalloc byte[8];
                *(int*)pfd = (int)_pipes[pipe];
                *(short*)(pfd + 4) = LibSystem.POLLIN;
                *(short*)(pfd + 6) = 0;
                int ready = LibSystem.Poll(pfd, 1, 0);
                if (ready < 0)
                {
                    if (LibSystem.Errno == LibSystem.EINTR) continue;
                    _open[pipe] = false;
                    changed = true;
                    continue;
                }
                if (ready == 0) continue;
                short revents = *(short*)(pfd + 6);
                if ((revents & (LibSystem.POLLIN | LibSystem.POLLHUP)) != 0)
                {
                    Reserve(pipe, 4096);
                    nint n;
                    fixed (byte* target = &_bytes[pipe][_end[pipe]]) n = LibSystem.Read((int)_pipes[pipe], target, 4096);
                    if (n <= 0)
                    {
                        if (n < 0 && LibSystem.Errno == LibSystem.EINTR) continue;
                        _open[pipe] = false;
                        changed = true;
                        continue;
                    }
                    _end[pipe] += (int)n;
                    changed = true;
                }
                else if ((revents & (LibSystem.POLLERR | LibSystem.POLLNVAL)) != 0)
                {
                    _open[pipe] = false;
                    changed = true;
                }
#else
                uint available;
                if (Kernel32.PeekNamedPipe(_pipes[pipe], null, 0, null, &available, null) == 0)
                {
                    _open[pipe] = false;
                    changed = true;
                    continue;
                }
                if (available == 0) continue;
                Reserve(pipe, (int)available);
                uint read;
                int done;
                fixed (byte* target = &_bytes[pipe][_end[pipe]]) done = Kernel32.ReadFile(_pipes[pipe], target, available, &read, 0);
                if (done == 0)
                {
                    _open[pipe] = false;
                    changed = true;
                    continue;
                }
                _end[pipe] += (int)read;
                changed |= read > 0;
#endif
            }
            return changed;
        }

        /// <summary>Room for so many more bytes after a pipe's.</summary>
        void Reserve(int pipe, int more)
        {
            var bytes = _bytes[pipe];
            int held = _end[pipe] - _start[pipe];
            if (_end[pipe] + more <= bytes.Length) return;
            var grown = new byte[System.Math.Max(held + more, bytes.Length * 2)];
            for (int i = 0; i < held; i++) grown[i] = bytes[_start[pipe] + i];
            _bytes[pipe] = grown;
            _start[pipe] = 0;
            _end[pipe] = held;
        }

        /// <summary>Up to count of a pipe's bytes, waiting while it is open and has none; 0 at its end.</summary>
        public int Read(int pipe, byte[] buffer, int offset, int count)
        {
            while (_end[pipe] == _start[pipe])
            {
                if (!_open[pipe]) return 0;
#if UNIX
                if (!Pump()) LibSystem.SleepMs(1);
#else
                if (!Pump()) Kernel32.Sleep(1);
#endif
            }
            int n = System.Math.Min(count, _end[pipe] - _start[pipe]);
            for (int i = 0; i < n; i++) buffer[offset + i] = _bytes[pipe][_start[pipe] + i];
            _start[pipe] += n;
            return n;
        }

        public void Dispose()
        {
            for (int pipe = 0; pipe < 2; pipe++)
            {
#if UNIX
                if (_pipes[pipe] >= 0) LibSystem.Close((int)_pipes[pipe]);
                _pipes[pipe] = -1;
#else
                if (_pipes[pipe] != 0) Kernel32.CloseHandle(_pipes[pipe]);
                _pipes[pipe] = 0;
#endif
                _open[pipe] = false;
            }
        }
    }

    /// <summary>A stream of one of a process's pipes, read through its ProcessOutput.</summary>
    sealed class ProcessOutputStream : System.IO.Stream
    {
        readonly ProcessOutput _output;
        readonly int _pipe;

        public ProcessOutputStream(ProcessOutput output, int pipe)
        {
            _output = output;
            _pipe = pipe;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new System.NotSupportedException("Stream does not support seeking.");
        public override long Position
        {
            get => throw new System.NotSupportedException("Stream does not support seeking.");
            set => throw new System.NotSupportedException("Stream does not support seeking.");
        }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => _output.Read(_pipe, buffer, offset, count);
        public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new System.NotSupportedException("Stream does not support seeking.");
        public override void SetLength(long value) => throw new System.NotSupportedException("Stream does not support seeking.");
        public override void Write(byte[] buffer, int offset, int count) => throw new System.NotSupportedException("Stream does not support writing.");
    }
}
