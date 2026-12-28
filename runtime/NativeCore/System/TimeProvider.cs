// .NET's TimeProvider and ITimer in the native core (TO-DO "Native C#: The Surface Report's Rest"): what Task.Delay and
// Task.WaitAsync take a time from. The system's provider reads the system's clock and performance counter, and its timers
// are the core's (NativeCore.Timers), each firing on the timers' thread through a link the timer cuts when it is freed; a
// program's provider, deriving from it, is called through its overrides. LocalTimeZone is TimeZoneInfo.Local, and
// GetLocalNow the time in it (TO-DO "Native C#: TimeZoneInfo").
#nullable enable

namespace System
{
    using System.Diagnostics;
    using System.Threading;

    public abstract class TimeProvider
    {
        static TimeProvider? s_system;

        protected TimeProvider() { }

        /// <summary>The system's provider, made when first asked for and kept for the process.</summary>
        public static TimeProvider System
        {
            get
            {
                var provider = Volatile.Read(ref s_system);
                if (provider != null) return provider;
                long outside = NativeCore.Lasting.Begin();
                var made = new NativeCore.SystemTimeProvider();
                NativeCore.Lasting.End(outside);
                provider = Interlocked.CompareExchange(ref s_system, made, null);
                if (provider == null) return made;
                Object.Free(made);
                return provider;
            }
        }

        public virtual DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow;

        /// <summary>GetUtcNow in LocalTimeZone, at its offset then (the UTC time itself where the offset is zero), the clock time clamped to the range, as .NET's.</summary>
        public DateTimeOffset GetLocalNow()
        {
            DateTimeOffset utcDateTime = GetUtcNow();
            TimeZoneInfo zoneInfo = LocalTimeZone;
            if (zoneInfo is null) throw new InvalidOperationException("The operation cannot be performed when TimeProvider.LocalTimeZone is null.");
            TimeSpan offset = zoneInfo.GetUtcOffset(utcDateTime);
            if (offset.Ticks == 0) return utcDateTime;
            long localTicks = utcDateTime.Ticks + offset.Ticks;
            if ((ulong)localTicks > (ulong)DateTime.MaxValue.Ticks) localTicks = localTicks < DateTime.MinValue.Ticks ? DateTime.MinValue.Ticks : DateTime.MaxValue.Ticks;
            return new DateTimeOffset(localTicks, offset);
        }

        /// <summary>The local zone, TimeZoneInfo.Local, which a program's provider may override (TO-DO "Native C#: TimeZoneInfo").</summary>
        public virtual TimeZoneInfo LocalTimeZone => TimeZoneInfo.Local;

        public virtual long TimestampFrequency => Stopwatch.Frequency;

        public virtual long GetTimestamp() => Stopwatch.GetTimestamp();

        public TimeSpan GetElapsedTime(long startingTimestamp, long endingTimestamp)
        {
            long frequency = TimestampFrequency;
            if (frequency <= 0) throw new InvalidOperationException("The operation cannot be performed when TimeProvider.TimestampFrequency is zero or negative.");
            return new TimeSpan((long)((endingTimestamp - startingTimestamp) * ((double)TimeSpan.TicksPerSecond / frequency)));
        }

        public TimeSpan GetElapsedTime(long startingTimestamp) => GetElapsedTime(startingTimestamp, GetTimestamp());

        /// <summary>A timer of the system's: the callback with the state after the due time, then every period (none for 0 or -1).</summary>
        public virtual ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            return new NativeCore.SystemTimer(callback, state, dueTime, period);
        }
    }
}

namespace System.Threading
{
    /// <summary>A timer whose times can be changed: .NET's ITimer, which TimeProvider.CreateTimer gives.</summary>
    public interface ITimer : IDisposable, IAsyncDisposable
    {
        bool Change(TimeSpan dueTime, TimeSpan period);
    }
}

namespace NativeCore
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>TimeProvider.System: the provider's defaults, as .NET's SystemTimeProvider.</summary>
    sealed class SystemTimeProvider : TimeProvider
    {
    }

    /// <summary>
    /// The system provider's timer (.NET's SystemTimeProviderTimer): each due time is an action of the core's timers, which
    /// follows a link to the timer and fires only for the timer's current times, the callback run outside the link's lock, a
    /// period's next time set before it. Change and Dispose make the actions waiting stale and take the one waiting out of the
    /// core's timers, as .NET's take the timer out of their queue (TO-DO "Native C#: A Disposed Timer's Action Let Go": it
    /// stayed until its time came, with what it held, so a program making and disposing long timers grew); the timer, freed,
    /// takes it out too and cuts the link, which the last of it and the actions to let go of it frees.
    /// </summary>
    sealed class SystemTimer : ITimer
    {
        sealed class Link
        {
            public readonly SystemLock Gate = new SystemLock();
            public SystemTimer? Timer;
            int _holders = 1;

            public void Hold() => Interlocked.Increment(ref _holders);

            public void Release()
            {
                if (Interlocked.Decrement(ref _holders) != 0) return;
                Object.Free(Gate);
                Object.Free(this);
            }
        }

        readonly TimerCallback _callback;
        readonly object? _state;
        readonly Link _link;
        int _times;
        uint _period;
        bool _disposed;
        // The number of the action waiting for the current times (Timers.After's), 0 for none; under the link's lock.
        long _scheduled;

        public SystemTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            uint due = Milliseconds(dueTime, nameof(dueTime)), every = Milliseconds(period, nameof(period));
            _callback = callback;
            _state = state;
            _link = new Link { Timer = this };
            Set(due, every);
        }

        // A constructor that threw (its times checked first) leaves no link to cut.
        ~SystemTimer()
        {
            Link? link = _link;
            if (link == null) return;
            link.Gate.Enter();
            link.Timer = null;
            bool taken = TakeBack();
            link.Gate.Exit();
            if (taken) link.Release();
            link.Release();
        }

        /// <summary>
        /// The action waiting taken out of the core's timers where it has not run; whether it was, its hold on the link then the
        /// caller's to let go of (outside the lock). One running or run lets go of its own. Under the link's lock.
        /// </summary>
        bool TakeBack()
        {
            long scheduled = _scheduled;
            _scheduled = 0;
            return scheduled != 0 && Timers.Cancel(scheduled);
        }

        /// <summary>A time in milliseconds, -1 (none) as uint.MaxValue, with .NET's checks of a timer's due time and period.</summary>
        static uint Milliseconds(TimeSpan time, string name)
        {
            long milliseconds = (long)time.TotalMilliseconds;
            if (milliseconds < -1) throw new ArgumentOutOfRangeException(name, milliseconds, name + " ('" + milliseconds + "') must be greater than or equal to '-1'.");
            if (milliseconds > 0xfffffffe) throw new ArgumentOutOfRangeException(name, milliseconds, name + " ('" + milliseconds + "') must be less than or equal to '4294967294'.");
            return unchecked((uint)milliseconds);
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            uint due = Milliseconds(dueTime, nameof(dueTime)), every = Milliseconds(period, nameof(period));
            return Set(due, every);
        }

        /// <summary>New times, the actions waiting made stale and the one waiting taken back; false once disposed.</summary>
        bool Set(uint due, uint period)
        {
            bool taken = false;
            _link.Gate.Enter();
            try
            {
                if (_disposed) return false;
                _times++;
                _period = period;
                taken = TakeBack();
                if (due != uint.MaxValue) Schedule(due, _times);
                return true;
            }
            finally
            {
                _link.Gate.Exit();
                if (taken) _link.Release();
            }
        }

        /// <summary>An action of the core's timers after so many milliseconds (at most int.MaxValue), holding the link; under its lock.</summary>
        void Schedule(uint milliseconds, int times)
        {
            var link = _link;
            link.Hold();
            _scheduled = Timers.After(milliseconds > int.MaxValue ? int.MaxValue : (int)milliseconds, () => Fire(link, times));
        }

        /// <summary>The callback, where the timer is alive, not disposed and still of these times; a period's next time set first.</summary>
        static void Fire(Link link, int times)
        {
            TimerCallback? callback = null;
            object? state = null;
            link.Gate.Enter();
            try
            {
                var timer = link.Timer;
                if (timer != null && !timer._disposed && timer._times == times)
                {
                    callback = timer._callback;
                    state = timer._state;
                    if (timer._period != 0 && timer._period != uint.MaxValue) timer.Schedule(timer._period, times);
                }
            }
            finally
            {
                link.Gate.Exit();
                link.Release();
            }
            callback?.Invoke(state);
        }

        /// <summary>No more callbacks; the action waiting taken back, as .NET's timer leaves its queue.</summary>
        public void Dispose()
        {
            _link.Gate.Enter();
            _disposed = true;
            _times++;
            bool taken = TakeBack();
            _link.Gate.Exit();
            if (taken) _link.Release();
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return default;
        }
    }
}
