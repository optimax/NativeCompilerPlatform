// System.Lazy<T> (TO-DO "M9: Core Library II"): the value made once, by the factory, when it is first asked for. Since
// threads (TO-DO "Async and Await"), as .NET's modes: ExecutionAndPublication (the default, and isThreadSafe true) makes
// it under a lock, so the factory runs once; PublicationOnly lets racing threads each run it and keeps the first value
// published; None takes no lock. Not .NET's: a factory's exception is not kept (.NET's throws it again from every later
// Value; here a later Value runs the factory again), and a constructor without a factory makes T's value with its
// constructor without arguments at build time, so a T without one fails to build where .NET's Value throws. A value made while a region was current is made again where it was cleared with the region
// (Documents/architecture/compiler-ownership-v1-draft.md): a Lazy made by a type's initializer outlives every region.
#nullable enable

namespace System
{
    using System.Threading;
    public class Lazy<T>
    {
        // Let go once the value is made, under the lock or where there is no thread safety; in PublicationOnly mode kept
        // until the Lazy is freed, since a thread may be reading it while another publishes the value.
        Func<T>? _factory;
        T _value = default!;
        bool _created;
        // The value was made while a region was current, so it goes if the region is freed while this Lazy outlives it: the
        // factory is kept, and a value that reads null then is made again (Made).
        bool _remake;
        // The system's id of the thread running the factory, which asking for the value again is an error.
        uint _maker;
        int _publishing;
        readonly LazyThreadSafetyMode _mode = LazyThreadSafetyMode.ExecutionAndPublication;
        readonly NativeCore.SystemLock? _lock;

        public Lazy(T value)
        {
            _value = value;
            _created = true;
        }

        // Without a factory: the value made by T's constructor without arguments, as Activator.CreateInstance<T>() makes it (a
        // struct's default; a class without such a constructor fails to build; TO-DO "Native C#: Random, Guid, BitConverter,
        // Nullable and Lazy: the Rest").
        public Lazy() : this(MadeByDefault, LazyThreadSafetyMode.ExecutionAndPublication) { }

        public Lazy(bool isThreadSafe) : this(MadeByDefault, isThreadSafe ? LazyThreadSafetyMode.ExecutionAndPublication : LazyThreadSafetyMode.None) { }

        public Lazy(LazyThreadSafetyMode mode) : this(MadeByDefault, mode) { }

        static T MadeByDefault() => NativeCore.Intrinsics.Created<T>();

        public Lazy(Func<T> valueFactory) : this(valueFactory, LazyThreadSafetyMode.ExecutionAndPublication) { }

        public Lazy(Func<T> valueFactory, bool isThreadSafe) : this(valueFactory, isThreadSafe ? LazyThreadSafetyMode.ExecutionAndPublication : LazyThreadSafetyMode.None) { }

        public Lazy(Func<T> valueFactory, LazyThreadSafetyMode mode)
        {
            if (valueFactory == null) throw new ArgumentNullException(nameof(valueFactory));
            if (mode < LazyThreadSafetyMode.None || mode > LazyThreadSafetyMode.ExecutionAndPublication)
                throw new ArgumentOutOfRangeException(nameof(mode), "The mode argument specifies an invalid value.");
            _factory = valueFactory;
            _mode = mode;
            if (mode == LazyThreadSafetyMode.ExecutionAndPublication) _lock = new NativeCore.SystemLock();
        }

        ~Lazy()
        {
            if (_lock != null) Object.Free(_lock);
        }

        /// <summary>Whether the value is made and still there, not one a region's free cleared (_remake).</summary>
        bool Made => Volatile.Read(ref _created) && !(_remake && _value is null);

        public bool IsValueCreated => Made;

        public T Value
        {
            get
            {
                if (Made) return _value;
                if (_mode == LazyThreadSafetyMode.PublicationOnly)
                {
                    bool inRegion = NativeRegions.Current() != 0;
                    var made = _factory!();
                    if (Volatile.Read(ref _created))
                    {
                        // Made again after a region's free cleared it: the value of whichever thread writes last.
                        _value = made;
                        _remake = inRegion && made is not null;
                        return made;
                    }
                    if (Interlocked.CompareExchange(ref _publishing, 1, 0) == 0)
                    {
                        _value = made;
                        _remake = inRegion && made is not null;
                        Volatile.Write(ref _created, true);
                    }
                    else
                        while (!Volatile.Read(ref _created)) Thread.Yield();
                    return _value;
                }
                if (_lock == null) return Make();
#if UNIX
                if (Volatile.Read(ref _maker) == NativeCore.LibSystem.CurrentThreadId()) Make();
#else
                if (Volatile.Read(ref _maker) == NativeCore.Kernel32.GetCurrentThreadId()) Make();
#endif
                _lock.Enter();
                try
                {
                    return Made ? _value : Make();
                }
                finally
                {
                    _lock.Exit();
                }
            }
        }

        T Make()
        {
            // The factory asking for the value it is making is an error, as in .NET.
#if UNIX
            var me = NativeCore.LibSystem.CurrentThreadId();
#else
            var me = NativeCore.Kernel32.GetCurrentThreadId();
#endif
            if (_maker == me) throw new InvalidOperationException("ValueFactory attempted to access the Value property of this instance.");
            Volatile.Write(ref _maker, me);
            bool inRegion = NativeRegions.Current() != 0;
            try
            {
                _value = _factory!();
            }
            finally
            {
                Volatile.Write(ref _maker, 0u);
            }
            _remake = inRegion && _value is not null;
            if (!_remake) _factory = null;
            Volatile.Write(ref _created, true);
            return _value;
        }
    }
}
