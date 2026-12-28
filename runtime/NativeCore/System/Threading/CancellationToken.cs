// System.Threading's cancellation in the native core, .NET's since TO-DO "Async and Await", step 3: a CancellationTokenSource
// whose tokens observe it, and its registrations, which Cancel runs once, the last registered first, as .NET's, after
// taking them out under its lock, so that it touches the source no more while they run (one may free it, as a method
// that awaited on it goes on). CancelAfter's timer holds a link to the source that the source cuts when it is freed; the
// last of the two to let go of the link frees it.
// A CancellationTokenSource is a class object: the program frees it once nothing can cancel or observe it.
#nullable enable

namespace System.Threading
{
    using System.Collections.Generic;
    public readonly struct CancellationToken
    {
        readonly CancellationTokenSource? _source;

        internal CancellationToken(CancellationTokenSource source) { _source = source; }

        /// <summary>A token that is canceled, or that never is.</summary>
        public CancellationToken(bool canceled) { _source = canceled ? CancellationTokenSource.Canceled : null; }

        /// <summary>The token that is never canceled, as default is.</summary>
        public static CancellationToken None => default;

        public bool IsCancellationRequested => _source != null && _source.IsCancellationRequested;

        public bool CanBeCanceled => _source != null;

        public WaitHandle WaitHandle => (_source ?? CancellationTokenSource.NeverCanceled).WaitHandle;

        public void ThrowIfCancellationRequested()
        {
            if (IsCancellationRequested) throw new OperationCanceledException("The operation was canceled.", this);
        }

        public CancellationTokenRegistration Register(Action callback)
        {
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            return _source == null ? default : _source.Register(_ => callback(), null);
        }

        public CancellationTokenRegistration Register(Action<object?> callback, object? state)
        {
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            return _source == null ? default : _source.Register(callback, state);
        }

        public CancellationTokenRegistration UnsafeRegister(Action<object?> callback, object? state) => Register(callback, state);

        // Two tokens are equal as .NET's are when they have the same source.
        public bool Equals(CancellationToken other) => _source == other._source;

        public override bool Equals(object? other) => other is CancellationToken token && Equals(token);

        public override int GetHashCode() => _source == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(_source);

        public static bool operator ==(CancellationToken left, CancellationToken right) => left.Equals(right);

        public static bool operator !=(CancellationToken left, CancellationToken right) => !left.Equals(right);
    }

    /// <summary>A callback registered with a source, which Dispose takes back unless it ran.</summary>
    public readonly struct CancellationTokenRegistration : IDisposable
    {
        readonly CancellationTokenSource? _source;
        readonly long _id;

        internal CancellationTokenRegistration(CancellationTokenSource source, long id)
        {
            _source = source;
            _id = id;
        }

        public CancellationToken Token => _source == null ? default : _source.Token;

        public void Dispose() => _source?.Unregister(_id);

        /// <summary>Whether it was taken back before it ran.</summary>
        public bool Unregister() => _source != null && _source.Unregister(_id);
    }

    public class CancellationTokenSource : IDisposable
    {
        sealed class Registration
        {
            public readonly long Id;
            public readonly Action<object?> Callback;
            public readonly object? State;

            public Registration(long id, Action<object?> callback, object? state)
            {
                Id = id;
                Callback = callback;
                State = state;
            }
        }

        /// <summary>CancelAfter's link to its source, which the timer follows and the source cuts when it is freed, under its lock.</summary>
        sealed class TimerLink
        {
            public readonly NativeCore.SystemLock Gate = new NativeCore.SystemLock();
            public CancellationTokenSource? Source;
            // The source and the timer each hold it (TO-DO "Async and Await II").
            int _holders = 2;

            /// <summary>The source's or the timer's hold let go of: the last frees the link and its lock.</summary>
            public void Release()
            {
                if (Interlocked.Decrement(ref _holders) != 0) return;
                Object.Free(Gate);
                Object.Free(this);
            }
        }

        static CancellationTokenSource? s_canceled;
        static CancellationTokenSource? s_neverCanceled;

        readonly NativeCore.SystemLock _gate = new NativeCore.SystemLock();
        List<Registration>? _registrations;
        ManualResetEvent? _waitHandle;
        long _lastId;
        int _canceled;
        TimerLink? _timer;
        // A linked source's registrations with the tokens it was made of, taken back when it is disposed or freed (Unlink).
        CancellationTokenRegistration[]? _links;

        public CancellationTokenSource() { }

        public CancellationTokenSource(int millisecondsDelay) => CancelAfter(millisecondsDelay);

        public CancellationTokenSource(TimeSpan delay) => CancelAfter(delay);

        ~CancellationTokenSource()
        {
            Unlink();
            if (_timer is { } timer)
            {
                // Cut the timer's link: it waits while the timer cancels through it.
                timer.Gate.Enter();
                timer.Source = null;
                timer.Gate.Exit();
                timer.Release();
            }
            if (_registrations != null)
            {
                foreach (var registration in _registrations) Object.Free(registration);
                Object.Free(_registrations);
            }
            if (_waitHandle != null) Object.Free(_waitHandle);
            Object.Free(_gate);
        }

        /// <summary>The source that is never canceled, for CancellationToken.None.WaitHandle: made once, never freed.</summary>
        internal static CancellationTokenSource NeverCanceled
        {
            get
            {
                var source = Volatile.Read(ref s_neverCanceled);
                if (source != null) return source;
                long outside = NativeCore.Lasting.Begin();
                var made = new CancellationTokenSource();
                NativeCore.Lasting.End(outside);
                source = Interlocked.CompareExchange(ref s_neverCanceled, made, null);
                if (source == null) return made;
                Object.Free(made);
                return source;
            }
        }

        internal WaitHandle WaitHandle
        {
            get
            {
                var handle = Volatile.Read(ref _waitHandle);
                if (handle != null) return handle;
                _gate.Enter();
                try
                {
                    if (_waitHandle == null)
                    {
                        bool lasting = ReferenceEquals(this, s_canceled) || ReferenceEquals(this, s_neverCanceled);
                        long outside = lasting ? NativeCore.Lasting.Begin() : 0;
                        try
                        {
                            _waitHandle = new ManualResetEvent(IsCancellationRequested);
                        }
                        finally
                        {
                            if (lasting) NativeCore.Lasting.End(outside);
                        }
                    }
                    return _waitHandle;
                }
                finally
                {
                    _gate.Exit();
                }
            }
        }

        /// <summary>The source that is canceled, for new CancellationToken(true): made once, never freed.</summary>
        internal static CancellationTokenSource Canceled
        {
            get
            {
                var source = Volatile.Read(ref s_canceled);
                if (source != null) return source;
                long outside = NativeCore.Lasting.Begin();
                var made = new CancellationTokenSource();
                NativeCore.Lasting.End(outside);
                made._canceled = 1;
                source = Interlocked.CompareExchange(ref s_canceled, made, null);
                if (source == null) return made;
                Object.Free(made);
                return source;
            }
        }

        public bool IsCancellationRequested => Volatile.Read(ref _canceled) != 0;

        public CancellationToken Token => new CancellationToken(this);

        public void Cancel() => Cancel(false);

        public System.Threading.Tasks.Task CancelAsync()
        {
            if (IsCancellationRequested) return System.Threading.Tasks.Task.CompletedTask;
            return System.Threading.Tasks.Task.Run(() => Cancel(false));
        }

        /// <summary>
        /// Cancels once: takes the registrations out under the lock, then runs them, the last registered first, touching the
        /// source no more; their exceptions in one AggregateException after all ran, or the first at once where asked.
        /// </summary>
        public void Cancel(bool throwOnFirstException)
        {
            if (Interlocked.CompareExchange(ref _canceled, 1, 0) != 0) return;
            List<Registration>? registrations;
            _gate.Enter();
            registrations = _registrations;
            _registrations = null;
            _waitHandle?.Set();
            _gate.Exit();
            if (registrations == null) return;
            List<Exception>? failed = null;
            try
            {
                for (int i = registrations.Count - 1; i >= 0; i--)
                {
                    var registration = registrations[i];
                    try
                    {
                        registration.Callback(registration.State);
                    }
                    catch (Exception e) when (!throwOnFirstException)
                    {
                        (failed ??= new List<Exception>()).Add(Object.AcquireException(e));
                    }
                }
            }
            finally
            {
                foreach (var registration in registrations) Object.Free(registration);
                Object.Free(registrations);
            }
            if (failed != null) throw new AggregateException(failed.ToArray());
        }

        public void CancelAfter(TimeSpan delay) => CancelAfter(NativeCore.SystemLock.Milliseconds(delay));

        public void CancelAfter(int millisecondsDelay)
        {
            if (millisecondsDelay < -1) throw new ArgumentOutOfRangeException(nameof(millisecondsDelay));
            if (millisecondsDelay == -1 || IsCancellationRequested) return;
            var link = new TimerLink { Source = this };
            _gate.Enter();
            var previous = _timer;
            _timer = link;
            _gate.Exit();
            if (previous != null)
            {
                previous.Gate.Enter();
                previous.Source = null;
                previous.Gate.Exit();
                previous.Release();
            }
            NativeCore.Timers.After(millisecondsDelay, () =>
            {
                link.Gate.Enter();
                try
                {
                    link.Source?.Cancel();
                }
                finally
                {
                    link.Gate.Exit();
                    link.Release();
                }
            });
        }

        internal CancellationTokenRegistration Register(Action<object?> callback, object? state)
        {
            if (!IsCancellationRequested)
            {
                _gate.Enter();
                try
                {
                    if (!IsCancellationRequested)
                    {
                        var id = ++_lastId;
                        (_registrations ??= new List<Registration>()).Add(new Registration(id, callback, state));
                        return new CancellationTokenRegistration(this, id);
                    }
                }
                finally
                {
                    _gate.Exit();
                }
            }
            // Canceled already: the callback runs at once, on this thread, as .NET's.
            callback(state);
            return default;
        }

        internal bool Unregister(long id)
        {
            _gate.Enter();
            try
            {
                if (_registrations == null) return false;
                for (int i = 0; i < _registrations.Count; i++)
                    if (_registrations[i].Id == id)
                    {
                        Object.Free(_registrations[i]);
                        _registrations.RemoveAt(i);
                        return true;
                    }
                return false;
            }
            finally
            {
                _gate.Exit();
            }
        }

        /// <summary>
        /// A source canceled when any of the tokens is, by a registration with each, which it takes back when it is disposed or
        /// freed, as .NET's linked sources do in Dispose (TO-DO "Native C#: Task.WaitAsync's Crash and Leak": a linked source
        /// freed before a token's source was canceled was canceled through its freed memory). So the tokens' sources outlive it.
        /// </summary>
        public static CancellationTokenSource CreateLinkedTokenSource(params CancellationToken[] tokens)
        {
            if (tokens == null) throw new ArgumentNullException(nameof(tokens));
            var linked = new CancellationTokenSource();
            var links = new CancellationTokenRegistration[tokens.Length];
            for (int i = 0; i < tokens.Length; i++) links[i] = tokens[i].Register(_ => linked.Cancel(), null);
            linked._links = links;
            return linked;
        }

        public static CancellationTokenSource CreateLinkedTokenSource(CancellationToken token1, CancellationToken token2) => CreateLinkedTokenSource(new[] { token1, token2 });

        /// <summary>A linked source's registrations with its tokens taken back, once.</summary>
        void Unlink()
        {
            var links = Interlocked.Exchange(ref _links, null);
            if (links == null) return;
            for (int i = 0; i < links.Length; i++) links[i].Dispose();
        }

        /// <summary>.NET's Dispose of a linked source: its tokens no longer cancel it. Natively nothing else: the source is freed by the program.</summary>
        public void Dispose() => Unlink();
    }
}
