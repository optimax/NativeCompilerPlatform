// System.AppDomain: CurrentDomain, BaseDirectory, and ProcessExit.
#nullable enable

namespace System
{
    using System.Threading;

    public sealed class AppDomain
    {
        static AppDomain? s_current;

        AppDomain() { }

        public static AppDomain CurrentDomain
        {
            get
            {
                var current = Volatile.Read(ref s_current);
                if (current != null) return current;
                long outside = NativeCore.Lasting.Begin();
                var made = new AppDomain();
                NativeCore.Lasting.End(outside);
                current = Interlocked.CompareExchange(ref s_current, made, null);
                if (current == null) return made;
                Object.Free(made);
                return current;
            }
        }

        public string BaseDirectory => AppContext.BaseDirectory;

        public event EventHandler? ProcessExit;

        internal void RaiseProcessExit() => ProcessExit?.Invoke(this, EventArgs.Empty);
    }
}
