// What a death of the process that names no exception leaves behind (TO-DO "Platform: NativeExecution Died Once in LNIR's FinalReturn,
// With No Exception Named"; the root implementation.md's trap "Process terminated."), for the harnesses that build programs in this process
// several at a time: NativeExecution, and PascalExecution, which links this file. .NET 10 ends the process at once where its walk of the
// stack for an exception's catch runs out before it comes to a catch or to where managed code was entered from the runtime or through a
// reverse P/Invoke ("Process terminated.", "UnhandledException" and the frames down to where the walk ended, exit 0x80131623), and no
// catch, finally or AppDomain.UnhandledException handler runs then. A first-chance handler runs before that walk goes past the frame that
// threw, but cannot tell such an exception from one a catch takes: what ends the walk early (native code that called managed code
// directly, a corrupt return address) is not visible from managed code. So this judges nothing: it writes every exception thrown in the
// process as it is thrown, and each test as it begins and ends, to a log written through line by line, which a normal end of the process
// deletes. A log left behind is of a process that died: its last exception thrown in the method the runtime's stack ends at is the one,
// and the tests begun and not ended were running. And a dump the DOTNET_DbgEnableMiniDump variables ask for is the harness's own: the
// runtime reads them as it starts, and they are then removed from the environment, which the programs the harness starts would inherit.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using NativeCompiler.Platform;

public static class ExceptionsSeen
{
    [ThreadStatic] static bool t_writing;
    static readonly object s_gate = new();
    static StreamWriter? s_log;
    static string? s_path;

    /// <summary>
    /// Starts the log at the path given, or, where another process holds that file, at the path with this process's id; deleted at
    /// the process's normal end (ProcessExit, which a fail-fast skips). Also removes from the environment the variables that ask the
    /// runtime for a dump, so that they arm this process's dump and not those of the programs it starts.
    /// </summary>
    public static void Install(string path)
    {
        foreach (var prefix in new[] { "DOTNET_", "COMPlus_" })
            foreach (var name in new[] { "DbgEnableMiniDump", "DbgMiniDumpType", "DbgMiniDumpName", "CreateDumpDiagnostics", "CreateDumpVerboseDiagnostics", "EnableCrashReport" })
                Environment.SetEnvironmentVariable(prefix + name, null);
        FileStream file;
        try { file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read | FileShare.Delete); }
        catch (IOException)
        {
            path = Path.ChangeExtension(path, $"{Environment.ProcessId}.log");
            file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read | FileShare.Delete);
        }
        s_path = path;
        s_log = new StreamWriter(file, new System.Text.UTF8Encoding(false)) { AutoFlush = true };
        s_log.WriteLine($"{Path.GetFileNameWithoutExtension(Environment.ProcessPath)} at {DateTime.Now:yyyy-MM-dd HH:mm:ss}, process {Environment.ProcessId}: the exceptions "
            + "thrown and the tests begun and ended, as they came (ExceptionsSeen); deleted at the process's normal end, so left behind by one that died");
        AppDomain.CurrentDomain.FirstChanceException += (_, e) => Append(() => Described(e.Exception));
        AppDomain.CurrentDomain.ProcessExit += (_, _) => End();
    }

    /// <summary>A line that the test or program named begins, and, disposed, that it ends.</summary>
    public static IDisposable Running(string name)
    {
        Append(() => "begin " + name);
        return new Ending(name);
    }

    sealed class Ending(string name) : IDisposable
    {
        public void Dispose() => Append(() => "end " + name);
    }

    /// <summary>
    /// An exception as the log names it: its type, HResult and code (Marshal.GetExceptionCode: 0xE0434352 thrown, 0xC0000005 a hardware
    /// fault), the method that threw it, and its message where its type is not a program's compiled in this process (no file), whose
    /// Message may print or count, nor an AggregateException, whose Message reads those of the exceptions in it.
    /// </summary>
    static string Described(Exception exception)
    {
        var type = exception.GetType();
#pragma warning disable CS0618 // obsolete, and the one way to the code of the exception being dispatched, which tells a throw from a fault
        var code = Marshal.GetExceptionCode();
#pragma warning restore CS0618
        var method = new StackTrace(exception, false).GetFrame(0)?.GetMethod();
        var thrower = method is null ? "no method" : $"{method.DeclaringType?.FullName}.{method.Name}";
        var text = $"{type.FullName} (HResult 0x{exception.HResult:X8}, code 0x{code:X8}) thrown in {thrower}";
        if (type.Assembly.Location.Length == 0 || exception is AggregateException) return text;
        var message = exception.Message.ReplaceLineEndings(" ");
        return text + ": " + (message.Length > 300 ? message[..300] + "…" : message);
    }

    /// <summary>A line of the log, with the time and the managed thread; none from a line's own writing, nor once the log is ended.</summary>
    static void Append(Func<string> text)
    {
        if (t_writing || s_log is null) return;
        t_writing = true;
        try
        {
            var line = $"{DateTime.Now:HH:mm:ss.fff} thread {Environment.CurrentManagedThreadId}: {text()}";
            lock (s_gate) s_log?.WriteLine(line);
        }
        catch
        {
            // A line that cannot be made or written is left out.
        }
        finally { t_writing = false; }
    }

    static void End()
    {
        lock (s_gate)
        {
            s_log?.Dispose();
            s_log = null;
        }
        try { if (s_path is not null) File.Delete(s_path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>
    /// Such a death, as a harness's --walk-cut makes it (NativeExecution's exceptions-seen-left-behind): an exception caught on a thread
    /// with the driver's stack (Driver.OnLargeStack) and one caught from a pool thread, then, on the driver's stack, one thrown where the
    /// walk runs out: in a method that ntdll's qsort calls by its managed entry point, as native code the runtime is not told of (no reverse
    /// P/Invoke), itself called without a GC transition (no frame of the call), so that no frame of the runtime's leads the walk on.
    /// </summary>
    public static int WalkCut()
    {
        using var running = Running("walk-cut");
        try { Driver.OnLargeStack<int>(() => throw new InvalidOperationException("caught on the driver's stack")); }
        catch (InvalidOperationException) { }
        try { Task.Run(() => throw new InvalidOperationException("caught from a pool thread")).Wait(); }
        catch (AggregateException) { }
        return Driver.OnLargeStack(() =>
        {
            var values = Marshal.AllocHGlobal(8);
            Marshal.WriteInt64(values, 1);
            QSort(values, 2, 4, typeof(ExceptionsSeen).GetMethod(nameof(Compare), BindingFlags.NonPublic | BindingFlags.Static)!.MethodHandle.GetFunctionPointer());
            return 0;
        });
    }

    [DllImport("ntdll", EntryPoint = "qsort", ExactSpelling = true), SuppressGCTransition]
    static extern void QSort(IntPtr values, nuint count, nuint size, IntPtr compare);

    static int Compare(IntPtr left, IntPtr right) => throw new InvalidOperationException("thrown where the walk of the stack runs out");
}
