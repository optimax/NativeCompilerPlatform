// .NET's Thread in the native core (TO-DO "Self-Hosting: Processes and Threads"), a system thread since TO-DO "Async and
// Await" (NativeCore.Threads): Start makes one with the stack size asked for (0 for the program's own), Join waits for
// it, and an exception escaping its delegate is unhandled, ending the process as .NET's does. CurrentThread is each
// thread's own, made on its first use on a thread the program did not start; ManagedThreadId counts from 1, the main
// thread's. A foreground thread keeps the program when Main returns (NativeCore.ForegroundThreads). A Thread is a class
// object, which the program frees only after it ends.
#nullable enable

namespace System.Threading
{
    public delegate void ThreadStart();

    public delegate void ParameterizedThreadStart(object? obj);

    public enum ApartmentState
    {
        STA = 0,
        MTA = 1,
        Unknown = 2,
    }

    public sealed class Thread
    {
        [ThreadStatic] static Thread? t_current;

        /// <summary>
        /// The system's id of the main thread, which Main runs on: set by the program's entry where the program starts threads
        /// (Startup.Entered), else the first thread to ask for its Thread (a static initializer of the core runs at every
        /// program's start).
        /// </summary>
        internal static uint s_main;

        static int s_lastId = 1;

        readonly ThreadStart? _start;
        readonly ParameterizedThreadStart? _parameterized;
        readonly int _maxStackSize;
        readonly int _managedId;
        object? _parameter;
        // 0 not started, 1 running, 2 ended.
        int _state;
        nint _handle;
#if UNIX
        NativeCore.SystemLock? _doneGate;
#endif
        bool _background;
        ApartmentState _apartment = ApartmentState.Unknown;
        // The region current where the thread was started, which it holds until it ends and makes its objects in (NativeRegions.Hold).
        long _region;

        /// <summary>A thread the program did not start, as CurrentThread first sees it: running, and the main thread's id 1.</summary>
        Thread(uint systemId)
        {
            _state = 1;
            _managedId = systemId == s_main ? 1 : Interlocked.Increment(ref s_lastId);
            _background = systemId != s_main;
        }

        public Thread(ThreadStart start) : this(start, 0) { }

        public Thread(ThreadStart start, int maxStackSize)
        {
            if (start == null) throw new ArgumentNullException(nameof(start));
            _start = start;
            _maxStackSize = Checked(maxStackSize);
            _managedId = Interlocked.Increment(ref s_lastId);
        }

        public Thread(ParameterizedThreadStart start) : this(start, 0) { }

        public Thread(ParameterizedThreadStart start, int maxStackSize)
        {
            if (start == null) throw new ArgumentNullException(nameof(start));
            _parameterized = start;
            _maxStackSize = Checked(maxStackSize);
            _managedId = Interlocked.Increment(ref s_lastId);
        }

        static int Checked(int maxStackSize) =>
            maxStackSize >= 0 ? maxStackSize : throw new ArgumentOutOfRangeException(nameof(maxStackSize), "Non-negative number required.");

        ~Thread()
        {
#if UNIX
            var h = Interlocked.Exchange(ref _handle, 0);
            if (h != 0) NativeCore.LibSystem.PthreadDetach(h);
            if (_doneGate != null) Object.Free(_doneGate);
#else
            if (_handle != 0) NativeCore.Kernel32.CloseHandle(_handle);
#endif
        }

        public static Thread CurrentThread
        {
            get
            {
                if (t_current != null) return t_current;
#if UNIX
                var me = NativeCore.LibSystem.CurrentThreadId();
#else
                var me = NativeCore.Kernel32.GetCurrentThreadId();
#endif
                Interlocked.CompareExchange(ref s_main, me, 0u);
                return t_current = new Thread(me);
            }
        }

        public int ManagedThreadId => _managedId;

        public bool IsAlive => Volatile.Read(ref _state) == 1;

        public bool IsBackground
        {
            get => _background;
            set
            {
                if (_background == value) return;
                _background = value;
                // A running thread started by the program counts as a foreground one, or stops counting.
                if (_handle != 0 && Volatile.Read(ref _state) == 1) NativeCore.ForegroundThreads.Change(value ? -1 : 1);
            }
        }

        public string? Name { get; set; }

        public ApartmentState GetApartmentState() => _apartment;

        public void SetApartmentState(ApartmentState state)
        {
            if (!TrySetApartmentStateCore(state, throwOnError: true))
                throw new InvalidOperationException("Failed to set the specified COM apartment state.");
        }

        public bool TrySetApartmentState(ApartmentState state) => TrySetApartmentStateCore(state, throwOnError: false);

        unsafe bool TrySetApartmentStateCore(ApartmentState state, bool throwOnError)
        {
#if UNIX
            if (throwOnError) throw new PlatformNotSupportedException("COM apartment state is not supported on this platform.");
            return false;
#else
            if (state != ApartmentState.STA && state != ApartmentState.MTA && state != ApartmentState.Unknown)
                throw new ArgumentOutOfRangeException(nameof(state), "Enum value was out of legal range.");
            var current = Volatile.Read(ref _state);
            if (current == 0)
            {
                if (_apartment == ApartmentState.Unknown || _apartment == state)
                {
                    _apartment = state;
                    return true;
                }
                return false;
            }
            if (current != 1 || this != t_current)
            {
                if (throwOnError) throw new ThreadStateException("Thread is running or terminated; it cannot restart.");
                return false;
            }
            if (state == ApartmentState.Unknown) return _apartment == ApartmentState.Unknown;
            if (_apartment == state) return true;
            if (_apartment != ApartmentState.Unknown) return false;
            int hr = NativeCore.Ole32.CoInitializeEx(null, state == ApartmentState.STA ? 2u : 0u);
            if (hr == 0 || hr == 1)
            {
                _apartment = state;
                return true;
            }
            return false;
#endif
        }

        public void Start()
        {
            if (_parameterized != null) _parameter = null;
            Launch();
        }

        public void Start(object? parameter)
        {
            if (_start != null) throw new InvalidOperationException("The thread was created with a ThreadStart delegate that does not accept a parameter.");
            _parameter = parameter;
            Launch();
        }

        public void UnsafeStart() => Start();

        public void UnsafeStart(object? parameter) => Start(parameter);

        void Launch()
        {
            if (Interlocked.CompareExchange(ref _state, 1, 0) != 0) throw new ThreadStateException("Thread is running or terminated; it cannot restart.");
            if (!_background) NativeCore.ForegroundThreads.Change(1);
            // The thread makes its objects in the region current here, whose free waits for it (TO-DO "Runtime: Regions Across Threads").
            _region = NativeRegions.Current();
            NativeRegions.Hold(_region);
            try
            {
                _handle = NativeCore.Threads.Start(this, _maxStackSize, out _);
            }
            catch
            {
                NativeRegions.Release(_region);
                if (!_background) NativeCore.ForegroundThreads.Change(-1);
                Volatile.Write(ref _state, 2);
                throw;
            }
        }

        /// <summary>
        /// On the started thread: its delegate, in the region current where it was started, then the thread has ended and lets
        /// the region go; an exception escapes to the thread's entry.
        /// </summary>
        internal unsafe void Run()
        {
            t_current = this;
            var region = _region;
            NativeRegions.Use(region);
#if UNIX
            if (_start != null) _start();
            else _parameterized!(_parameter);
            var background = _background;
            var gate = Volatile.Read(ref _doneGate);
            if (gate != null)
            {
                gate.Enter();
                Volatile.Write(ref _state, 2);
                gate.WakeAll();
                gate.Exit();
            }
            else Volatile.Write(ref _state, 2);
            if (!background) NativeCore.ForegroundThreads.Change(-1);
            NativeRegions.Use(0);
            NativeRegions.Release(region);
#else
            bool comInit = false;
            if (_apartment == ApartmentState.STA || _apartment == ApartmentState.MTA)
            {
                int hr = NativeCore.Ole32.CoInitializeEx(null, _apartment == ApartmentState.STA ? 2u : 0u);
                comInit = hr == 0 || hr == 1;
            }
            try
            {
                if (_start != null) _start();
                else _parameterized!(_parameter);
            }
            finally
            {
                if (comInit) NativeCore.Ole32.CoUninitialize();
            }
            var background = _background;
            Volatile.Write(ref _state, 2);
            if (!background) NativeCore.ForegroundThreads.Change(-1);
            NativeRegions.Use(0);
            NativeRegions.Release(region);
#endif
        }

        public void Join() => Join(-1);

        public unsafe bool Join(int millisecondsTimeout)
        {
            if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout), "Number must be either non-negative and less than or equal to Int32.MaxValue or -1.");
            if (Volatile.Read(ref _state) == 0) throw new ThreadStateException("Thread has not been started.");
#if UNIX
            if (Volatile.Read(ref _state) == 2)
            {
                var h = Interlocked.Exchange(ref _handle, 0);
                if (h != 0) NativeCore.LibSystem.PthreadJoin(h, null);
                return true;
            }
            if (millisecondsTimeout == -1)
            {
                var h = Interlocked.Exchange(ref _handle, 0);
                if (h != 0) NativeCore.LibSystem.PthreadJoin(h, null);
                return true;
            }
            var gate = Volatile.Read(ref _doneGate);
            if (gate == null)
            {
                long outside = NativeCore.Lasting.Begin();
                var made = new NativeCore.SystemLock();
                NativeCore.Lasting.End(outside);
                var existing = Interlocked.CompareExchange(ref _doneGate, made, null);
                if (existing != null) { Object.Free(made); gate = existing; }
                else gate = made;
            }
            var deadline = NativeCore.SystemLock.Deadline(millisecondsTimeout);
            gate.Enter();
            try
            {
                while (Volatile.Read(ref _state) != 2)
                    if (!gate.WaitUntil(deadline)) return false;
            }
            finally
            {
                gate.Exit();
            }
            var doneHandle = Interlocked.Exchange(ref _handle, 0);
            if (doneHandle != 0) NativeCore.LibSystem.PthreadJoin(doneHandle, null);
            return true;
#else
            if (_handle == 0) return Volatile.Read(ref _state) == 2;
            return NativeCore.Kernel32.WaitForSingleObject(_handle, unchecked((uint)millisecondsTimeout)) == NativeCore.Kernel32.WaitObject0;
#endif
        }

        public bool Join(TimeSpan timeout) => Join(NativeCore.SystemLock.Milliseconds(timeout));

        public static void Sleep(int millisecondsTimeout)
        {
            if (millisecondsTimeout < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout), "Number must be either non-negative and less than or equal to Int32.MaxValue or -1.");
#if UNIX
            NativeCore.LibSystem.SleepMs(unchecked((uint)millisecondsTimeout));
#else
            NativeCore.Kernel32.Sleep(unchecked((uint)millisecondsTimeout));
#endif
        }

        public static void Sleep(TimeSpan timeout) => Sleep(NativeCore.SystemLock.Milliseconds(timeout));

        /// <summary>Lets another thread ready to run on this processor run; whether one did.</summary>
#if UNIX
        public static bool Yield() => NativeCore.LibSystem.SchedYield() == 0;
#else
        public static bool Yield() => NativeCore.Kernel32.SwitchToThread() != 0;
#endif

        public static void SpinWait(int iterations)
        {
            for (int i = 0; i < iterations; i++) Interlocked.MemoryBarrier();
        }

        public static void MemoryBarrier() => Interlocked.MemoryBarrier();
    }

    public class ThreadStateException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131520);
        public ThreadStateException() : base("Thread was in an invalid state for the operation being executed.") { }
        public ThreadStateException(string? message) : base(message) { }
        public ThreadStateException(string? message, Exception? innerException) : base(message, innerException) { }
    }
}
