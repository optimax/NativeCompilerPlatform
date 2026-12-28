// .NET's Stopwatch in the native core (TO-DO "Self-Hosting: Processes and Threads"): elapsed time by kernel32's
// performance counter (QueryPerformanceCounter and QueryPerformanceFrequency), as .NET's on Windows.
#nullable enable

namespace System.Diagnostics
{
    public class Stopwatch
    {
        /// <summary>The counter's ticks per second; a property, where .NET's is a field, so that no program reads the counter at its start.</summary>
#if UNIX
        public static long Frequency => NativeCore.LibSystem.PerformanceFrequency();
#else
        public static long Frequency => NativeCore.Kernel32.PerformanceFrequency();
#endif
        public static readonly bool IsHighResolution = true;

        long _elapsed;   // the counter's ticks while stopped
        long _started;   // the counter where it last started
        bool _running;

        public static Stopwatch StartNew()
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();
            return stopwatch;
        }

#if UNIX
        public static long GetTimestamp() => NativeCore.LibSystem.PerformanceCounter();
#else
        public static long GetTimestamp() => NativeCore.Kernel32.PerformanceCounter();
#endif

        public static TimeSpan GetElapsedTime(long startingTimestamp) => GetElapsedTime(startingTimestamp, GetTimestamp());

        public static TimeSpan GetElapsedTime(long startingTimestamp, long endingTimestamp) => TimeSpan.FromTicks(TimeSpanTicks(endingTimestamp - startingTimestamp));

        public bool IsRunning => _running;

        public void Start()
        {
            if (_running) return;
            _started = GetTimestamp();
            _running = true;
        }

        public void Stop()
        {
            if (!_running) return;
            _elapsed += GetTimestamp() - _started;
            _running = false;
            if (_elapsed < 0) _elapsed = 0;
        }

        public void Reset()
        {
            _elapsed = 0;
            _running = false;
        }

        public void Restart()
        {
            _elapsed = 0;
            _started = GetTimestamp();
            _running = true;
        }

        public TimeSpan Elapsed => TimeSpan.FromTicks(TimeSpanTicks(ElapsedTicks));

        public long ElapsedMilliseconds => TimeSpanTicks(ElapsedTicks) / TimeSpan.TicksPerMillisecond;

        /// <summary>The counter's ticks.</summary>
        public long ElapsedTicks => _running ? _elapsed + GetTimestamp() - _started : _elapsed;

        /// <summary>The counter's ticks as TimeSpan's, of 100 ns.</summary>
        static long TimeSpanTicks(long counterTicks) => (long)(counterTicks * (10_000_000.0 / Frequency));
    }
}
