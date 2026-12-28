// System.Threading.Timer, TimerCallback and Timeout in the native core, built over NativeCore.Timers (Pool.cs):
// one-shot and periodic callbacks dispatched on the thread pool, cancelable via Change or Dispose.
#nullable enable

namespace System.Threading
{
    public delegate void TimerCallback(object? state);

    public static class Timeout
    {
        public const int Infinite = -1;
        public static readonly TimeSpan InfiniteTimeSpan = new TimeSpan(0, 0, 0, 0, -1);
    }

    public sealed class Timer : IDisposable
    {
        sealed class State
        {
            public readonly NativeCore.SystemLock Gate = new NativeCore.SystemLock();
            public readonly TimerCallback Callback;
            public readonly object? UserState;
            public long ScheduledId;
            public int PeriodMs = Timeout.Infinite;
            public bool Disposed;
            public int Generation;

            public State(TimerCallback callback, object? userState)
            {
                Callback = callback;
                UserState = userState;
            }

            ~State()
            {
                Object.Free(Gate);
            }
        }

        readonly State _state;

        public Timer(TimerCallback callback, object? state, int dueTime, int period)
        {
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            CheckMs(dueTime, nameof(dueTime));
            CheckMs(period, nameof(period));
            _state = new State(callback, state);
            ChangeCore(dueTime, period);
        }

        public Timer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
            : this(callback, state, ToMs(dueTime, nameof(dueTime)), ToMs(period, nameof(period))) { }

        public Timer(TimerCallback callback, object? state, long dueTime, long period)
            : this(callback, state, ToMs(dueTime, nameof(dueTime)), ToMs(period, nameof(period))) { }

        ~Timer()
        {
            Dispose();
            Object.Free(_state);
        }

        public bool Change(int dueTime, int period)
        {
            CheckMs(dueTime, nameof(dueTime));
            CheckMs(period, nameof(period));
            return ChangeCore(dueTime, period);
        }

        public bool Change(TimeSpan dueTime, TimeSpan period) =>
            ChangeCore(ToMs(dueTime, nameof(dueTime)), ToMs(period, nameof(period)));

        public bool Change(long dueTime, long period) =>
            ChangeCore(ToMs(dueTime, nameof(dueTime)), ToMs(period, nameof(period)));

        bool ChangeCore(int dueTime, int period)
        {
            var s = _state;
            s.Gate.Enter();
            try
            {
                if (s.Disposed) return false;
                if (s.ScheduledId != 0)
                {
                    NativeCore.Timers.Cancel(s.ScheduledId);
                    s.ScheduledId = 0;
                }
                s.PeriodMs = period;
                int gen = ++s.Generation;
                if (dueTime != Timeout.Infinite)
                    ScheduleLocked(s, dueTime, gen);
                return true;
            }
            finally
            {
                s.Gate.Exit();
            }
        }

        static void ScheduleLocked(State s, int delayMs, int gen)
        {
            s.ScheduledId = NativeCore.Timers.After(delayMs, () =>
            {
                bool shouldRun = false;
                s.Gate.Enter();
                try
                {
                    if (!s.Disposed && s.Generation == gen)
                    {
                        s.ScheduledId = 0;
                        shouldRun = true;
                        if (s.PeriodMs != Timeout.Infinite)
                            ScheduleLocked(s, s.PeriodMs, gen);
                    }
                }
                finally
                {
                    s.Gate.Exit();
                }
                if (shouldRun)
                {
                    NativeCore.Pool.Queue(() => s.Callback(s.UserState));
                }
            });
        }

        public void Dispose()
        {
            var s = _state;
            s.Gate.Enter();
            try
            {
                if (s.Disposed) return;
                s.Disposed = true;
                s.Generation++;
                if (s.ScheduledId != 0)
                {
                    NativeCore.Timers.Cancel(s.ScheduledId);
                    s.ScheduledId = 0;
                }
            }
            finally
            {
                s.Gate.Exit();
            }
        }

        static void CheckMs(int value, string paramName)
        {
            if (value < -1) throw new ArgumentOutOfRangeException(paramName, "Number must be either non-negative and less than or equal to Int32.MaxValue or -1.");
        }

        static int ToMs(long value, string paramName)
        {
            if (value < -1 || value > int.MaxValue) throw new ArgumentOutOfRangeException(paramName, "Number must be either non-negative and less than or equal to Int32.MaxValue or -1.");
            return (int)value;
        }

        static int ToMs(TimeSpan value, string paramName)
        {
            long ms = (long)value.TotalMilliseconds;
            if (ms < -1 || ms > int.MaxValue) throw new ArgumentOutOfRangeException(paramName, "Number must be either non-negative and less than or equal to Int32.MaxValue or -1.");
            return (int)ms;
        }
    }
}
