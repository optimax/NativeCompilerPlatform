// The runtime services the native core implements (TO-DO "M8: Runtime Services"), as .NET's members by the usual
// convention (NativeCore.Implementation): Environment's processor count, tick count and new line from the system
// (HNIR SystemValue), Volatile's reads and writes (atomic since TO-DO "Async and Await"),
// LazyInitializer, and RuntimeHelpers' stack check and IsReferenceOrContainsReferences (HNIR ContainsReferences).
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>The static members of Environment that the core implements; the others on Windows' API are EnvironmentMembers.cs's.</summary>
    static partial class StaticEnvironmentMembers
    {
        public static int get_ProcessorCount() => Intrinsics.ProcessorCount();

        /// <summary>
        /// Ends the process with the exit code at once, as .NET's does, whatever threads still run (TO-DO "Native C#: What the
        /// Manuals Found"), once the program's modules' finalizers that have not begun have run, as Pascal's Halt runs them
        /// ("Across" slice 4, Documents/architecture/pascal-csharp-across-draft.md, section 6.8): none in a program of C# alone.
        /// </summary>
        public static void Exit(int exitCode)
        {
            Intrinsics.RunFinalizers();
#if UNIX
            LibSystem.ExitProcess(exitCode);
#else
            Kernel32.ExitProcess(unchecked((uint)exitCode));
#endif
        }

        /// <summary>Milliseconds since the system started, wrapping as .NET's int does after 24.9 days.</summary>
        public static int get_TickCount() => unchecked((int)Intrinsics.TickCount());

        public static long get_TickCount64() => Intrinsics.TickCount();

#if UNIX
        public static string get_NewLine() => "\n";

        /// <summary>The variable's value from the process's environment; null where it has none.</summary>
        public static unsafe string? GetEnvironmentVariable(string variable)
        {
            if (variable == null) throw new ArgumentNullException(nameof(variable));
            if (variable.Length == 0 || variable[0] == '\0') return null;
            var name = LibSystem.ToUtf8(variable);
            fixed (byte* n = name)
            {
                byte* val = LibSystem.GetEnv(n);
                return val == null ? null : LibSystem.FromUtf8(val);
            }
        }
#else
        public static string get_NewLine() => "\r\n";

        /// <summary>The variable's value from the process's environment; null where it has none (TO-DO "Self-Hosting: Processes and Threads").</summary>
        public static unsafe string? GetEnvironmentVariable(string variable)
        {
            if (variable == null) throw new ArgumentNullException(nameof(variable));
            var name = Kernel32.Text(variable);
            var value = new char[128];
            while (true)
            {
                uint length;
                // The last error cleared first, as .NET's import does: a variable whose value is empty gives 0 without setting it.
                Kernel32.SetLastError(0);
                fixed (char* n = name)
                fixed (char* v = value)
                    length = Kernel32.GetEnvironmentVariableW(n, v, (uint)value.Length);
                if (length == 0) return Kernel32.GetLastError() == 203 ? null : "";
                if (length < value.Length) return new string(value, 0, (int)length);
                value = new char[length];
            }
        }
#endif

#if X86
        public static bool get_Is64BitProcess() => false;

        public static unsafe bool get_Is64BitOperatingSystem()
        {
            int wow64 = 0;
            return Kernel32.IsWow64Process(Kernel32.GetCurrentProcess(), &wow64) != 0 && wow64 != 0;
        }
#else
        public static bool get_Is64BitProcess() => true;

        public static bool get_Is64BitOperatingSystem() => true;
#endif

        /// <summary>The one thread's identifier.</summary>
        public static int get_CurrentManagedThreadId() => System.Threading.Thread.CurrentThread.ManagedThreadId;
    }

    /// <summary>
    /// The static members of Volatile (TO-DO "Async and Await"): a read as an acquire and a write as a release, atomic for
    /// 32- and 64-bit values and references (HNIR Atomic); a smaller value is read or written plainly, with a full
    /// fence after a read and before a write.
    /// </summary>
    static class StaticVolatileMembers
    {
        public static bool Read(ref readonly bool location)
        {
            var value = location;
            Intrinsics.AtomicFence();
            return value;
        }

        public static void Write(ref bool location, bool value)
        {
            Intrinsics.AtomicFence();
            location = value;
        }

        public static byte Read(ref readonly byte location)
        {
            var value = location;
            Intrinsics.AtomicFence();
            return value;
        }

        public static void Write(ref byte location, byte value)
        {
            Intrinsics.AtomicFence();
            location = value;
        }

        public static short Read(ref readonly short location)
        {
            var value = location;
            Intrinsics.AtomicFence();
            return value;
        }

        public static void Write(ref short location, short value)
        {
            Intrinsics.AtomicFence();
            location = value;
        }

        public static sbyte Read(ref readonly sbyte location)
        {
            var value = location;
            Intrinsics.AtomicFence();
            return value;
        }

        public static void Write(ref sbyte location, sbyte value)
        {
            Intrinsics.AtomicFence();
            location = value;
        }

        public static ushort Read(ref readonly ushort location)
        {
            var value = location;
            Intrinsics.AtomicFence();
            return value;
        }

        public static void Write(ref ushort location, ushort value)
        {
            Intrinsics.AtomicFence();
            location = value;
        }

        public static double Read(ref readonly double location) => Intrinsics.AtomicRead(in location);
        public static void Write(ref double location, double value) => Intrinsics.AtomicWrite(ref location, value);
        public static int Read(ref readonly int location) => Intrinsics.AtomicRead(in location);
        public static void Write(ref int location, int value) => Intrinsics.AtomicWrite(ref location, value);
        public static long Read(ref readonly long location) => Intrinsics.AtomicRead(in location);
        public static void Write(ref long location, long value) => Intrinsics.AtomicWrite(ref location, value);
        public static float Read(ref readonly float location) => Intrinsics.AtomicRead(in location);
        public static void Write(ref float location, float value) => Intrinsics.AtomicWrite(ref location, value);
        public static uint Read(ref readonly uint location) => Intrinsics.AtomicRead(in location);
        public static void Write(ref uint location, uint value) => Intrinsics.AtomicWrite(ref location, value);
        public static ulong Read(ref readonly ulong location) => Intrinsics.AtomicRead(in location);
        public static void Write(ref ulong location, ulong value) => Intrinsics.AtomicWrite(ref location, value);
        public static T Read<T>(ref readonly T location) where T : class? => Intrinsics.AtomicRead(in location);
        public static void Write<T>(ref T location, T value) where T : class? => Intrinsics.AtomicWrite(ref location, value);
        public static void ReadBarrier() => Intrinsics.AtomicFence();
        public static void WriteBarrier() => Intrinsics.AtomicFence();
    }

    /// <summary>The static members of LazyInitializer that the core implements: the value made once, without locks.</summary>
    static class StaticLazyInitializerMembers
    {
        /// <summary>
        /// The target made with its parameterless constructor when null (TO-DO "M6: Binder: Tasks and Locks"); as .NET's, for any
        /// class, so that a generic method of the program calls it with its own T (TO-DO "M6: Binder: the Platform's Stages").
        /// </summary>
        public static T EnsureInitialized<T>(ref T? target) where T : class
        {
            if (target == null) target = Intrinsics.Created<T>();
            return target;
        }

        public static T EnsureInitialized<T>(ref T? target, Func<T> valueFactory) where T : class
        {
            if (target == null)
            {
                var value = valueFactory();
                if (value == null) throw new InvalidOperationException("The lazily-initialized type does not have a public, parameterless constructor.");
                target = value;
            }
            return target;
        }
    }

    /// <summary>The static members of RuntimeHelpers beyond GetHashCode.</summary>
    static partial class StaticRuntimeHelpersMembers
    {
#if X86
        /// <summary>.NET's threshold on 32-bit systems: what is left on the stack must be at least 64 KB.</summary>
        const long SufficientStack = 64 * 1024;
#else
        /// <summary>.NET's threshold on 64-bit systems: what is left on the stack must be at least 128 KB.</summary>
        const long SufficientStack = 128 * 1024;
#endif

        public static void EnsureSufficientExecutionStack()
        {
            if (Intrinsics.StackAvailable() < SufficientStack) throw new InsufficientExecutionStackException();
        }

        public static bool TryEnsureSufficientExecutionStack() => Intrinsics.StackAvailable() >= SufficientStack;

        public static bool IsReferenceOrContainsReferences<T>() => Intrinsics.ContainsReferences<T>();
    }

    /// <summary>
    /// The static members of RuntimeFeature that the core implements (TO-DO "Self-Hosting: A Roslyn Upgrade Rehearsal (M14)": Roslyn
    /// 5.13's CommonCompiler asks it before reading an assembly's location): a native program compiles and runs no code at run time,
    /// as NativeAOT's do not.
    /// </summary>
    static class StaticRuntimeFeatureMembers
    {
        public static bool get_IsDynamicCodeSupported() => false;

        public static bool get_IsDynamicCodeCompiled() => false;
    }

    /// <summary>The static members of Timeout that the core implements: its static field, by the convention of properties (TO-DO "M6: Binder: Regular Expressions").</summary>
    static class StaticTimeoutMembers
    {
        public static NativeTimeSpan get_InfiniteTimeSpan() => new NativeTimeSpan(-10000);
    }

    /// <summary>The static members of System.Text.Ascii that the core implements.</summary>
    static class StaticAsciiMembers
    {
        public static bool IsValid(ReadOnlySpan<char> value)
        {
            for (int i = 0; i < value.Length; i++)
                if (value[i] > 127) return false;
            return true;
        }

        public static bool IsValid(char value) => value <= 127;
    }

    /// <summary>
    /// The static members of GC that the core implements (TO-DO "M6: Binder: .NET Members III"): a native program has no collector, so
    /// what keeps an object alive is its owner, and it has no finalizers to suppress.
    /// </summary>
    static class StaticGCMembers
    {
        public static void KeepAlive(object? obj) { }

        public static void SuppressFinalize(object obj)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
        }

        public static void ReRegisterForFinalize(object obj)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
        }
    }

    /// <summary>
    /// The static members of AppContext that the core implements (TO-DO "M6: Binder: .NET Members III"): a native program has no
    /// configuration that sets switches, so none is found, as .NET finds none that a program's configuration does not set.
    /// </summary>
    static class StaticAppContextMembers
    {
        /// <summary>No data is set (TO-DO "M6: Binder: Regular Expressions"): null for any name, as .NET's for one its configuration does not set.</summary>
        public static object? GetData(string name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            return null;
        }

        public static bool TryGetSwitch(string switchName, out bool isEnabled)
        {
            if (switchName == null) throw new ArgumentNullException(nameof(switchName));
            if (switchName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(switchName));
            isEnabled = false;
            return false;
        }

        /// <summary>The program's folder, ended by a separator, as .NET's (TO-DO "Self-Hosting: The Core's Source in ncs").</summary>
        public static string get_BaseDirectory()
        {
#if UNIX
            var module = StaticEnvironmentMembers.get_ProcessPath() ?? Intrinsics.ModulePath();
#else
            var module = Intrinsics.ModulePath();
#endif
            int sep = Math.Max(module.LastIndexOf('\\'), module.LastIndexOf('/'));
            return module.Substring(0, sep + 1);
        }
    }
}
