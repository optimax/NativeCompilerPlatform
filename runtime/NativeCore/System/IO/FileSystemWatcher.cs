// .NET 10's FileSystemWatcher on Windows (TO-DO "Native C#: DriveInfo and FileSystemWatcher"), ported with .NET's checks in its
// order, its messages and its exceptions, measured on the CLR: a directory opened by CreateFileW (FILE_LIST_DIRECTORY,
// FILE_FLAG_BACKUP_SEMANTICS, overlapped) and read by ReadDirectoryChangesW, one read at a time, its completion on Windows'
// thread pool (CreateThreadpoolIo), which raises the batch's events, filtered by the filters, and only then posts the next
// read, as .NET's IOCP callback does; the first read is posted by the thread that starts the watching, so a change made
// once EnableRaisingEvents is set is seen. Stopping closes the handle (after CancelIoEx), and the read it ends finds its
// session stopped. With them the events' arguments and handlers, WatcherChangeTypes, NotifyFilters, WaitForChangedResult,
// InternalBufferOverflowException, and System.ComponentModel's ISupportInitialize. The watcher is a Component, as .NET's
// (TO-DO "Native C#: FileSystemWatcher's Site and SynchronizingObject"): sited in design mode it is enabled, and its events
// go to a SynchronizingObject's BeginInvoke where the object says InvokeRequired.
#nullable enable

namespace System.ComponentModel
{
    using System;
    /// <summary>.NET's: an object told when a batch of its settings begins and ends.</summary>
    public interface ISupportInitialize
    {
        void BeginInit();
        void EndInit();
    }
}

namespace System.IO
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    [Flags]
    public enum WatcherChangeTypes
    {
        Created = 1,
        Deleted = 2,
        Changed = 4,
        Renamed = 8,
        All = Created | Deleted | Changed | Renamed,
    }

    [Flags]
    public enum NotifyFilters
    {
        FileName = 1,
        DirectoryName = 2,
        Attributes = 4,
        Size = 8,
        LastWrite = 16,
        LastAccess = 32,
        CreationTime = 64,
        Security = 256,
    }

    /// <summary>.NET's: a change, its name relative to the watched directory, and its full path (the directory, a separator unless it ends in one, and the name).</summary>
    public class FileSystemEventArgs : EventArgs
    {
        readonly WatcherChangeTypes _changeType;
        readonly string? _name;
        readonly string _fullPath;

        public FileSystemEventArgs(WatcherChangeTypes changeType, string directory, string? name)
        {
            ArgumentNullException.ThrowIfNull(directory);
            _changeType = changeType;
            _name = name;
            _fullPath = Combine(directory, name);
        }

        /// <summary>.NET's: the directory and the name, with a separator between them unless the directory ends in one, even where the name is empty.</summary>
        internal static string Combine(string directory, string? name)
        {
            bool separator = directory.Length > 0 && (directory[directory.Length - 1] == '\\' || directory[directory.Length - 1] == '/');
#if UNIX
            return separator ? directory + name : directory + "/" + name;
#else
            return separator ? directory + name : directory + "\\" + name;
#endif
        }

        public WatcherChangeTypes ChangeType => _changeType;

        public string FullPath => _fullPath;

        public string? Name => _name;
    }

    /// <summary>.NET's: a renaming, its old name and old full path beside the new ones.</summary>
    public class RenamedEventArgs : FileSystemEventArgs
    {
        readonly string? _oldName;
        readonly string _oldFullPath;

        public RenamedEventArgs(WatcherChangeTypes changeType, string directory, string? name, string? oldName) : base(changeType, directory, name)
        {
            _oldName = oldName;
            _oldFullPath = Combine(directory, oldName);
        }

        public string OldFullPath => _oldFullPath;

        public string? OldName => _oldName;
    }

    /// <summary>.NET's: the exception of a watcher's error.</summary>
    public class ErrorEventArgs : EventArgs
    {
        readonly Exception _exception;

        public ErrorEventArgs(Exception exception) { _exception = exception; }

        public virtual Exception GetException() => _exception;
    }

    public delegate void FileSystemEventHandler(object sender, FileSystemEventArgs e);

    public delegate void RenamedEventHandler(object sender, RenamedEventArgs e);

    public delegate void ErrorEventHandler(object sender, ErrorEventArgs e);

    /// <summary>.NET's: what WaitForChanged saw, or that its time passed.</summary>
    public struct WaitForChangedResult
    {
        internal WaitForChangedResult(WatcherChangeTypes changeType, string? name, string? oldName, bool timedOut)
        {
            ChangeType = changeType;
            Name = name;
            OldName = oldName;
            TimedOut = timedOut;
        }

        /// <summary>.NET's TimedOutResult, made when asked for: a static field's initializer would run at every program's start.</summary>
        internal static WaitForChangedResult TimedOutResult => new WaitForChangedResult(0, null, null, true);

        public WatcherChangeTypes ChangeType { get; set; }

        public string? Name { get; set; }

        public string? OldName { get; set; }

        public bool TimedOut { get; set; }
    }

    /// <summary>.NET's: more changes than a watcher's buffer holds; its default message SystemException's.</summary>
    public class InternalBufferOverflowException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131905);
        public InternalBufferOverflowException() : base() { }
        public InternalBufferOverflowException(string? message) : base(message) { }
        public InternalBufferOverflowException(string? message, Exception? inner) : base(message, inner) { }
    }

    /// <summary>
    /// .NET's FileSystemWatcher on Windows, a Component. Its events' arguments, with an error's exception, are freed when the
    /// handlers return, so a handler that keeps one keeps what it needs of it; those given to a SynchronizingObject's BeginInvoke,
    /// whose handler runs when that object runs it, are not freed by the watcher. Its handlers, filters and synchronizing object
    /// are read and changed under one lock of the core's (Watching), which the reads' completions take too, so that a watcher
    /// disposed (or freed) is never touched by a completion after.
    /// </summary>
    public class FileSystemWatcher : System.ComponentModel.Component, System.ComponentModel.ISupportInitialize
    {
        const NotifyFilters DefaultNotifyFilters = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName;
        const int NotifyFiltersValidMask = (int)(NotifyFilters.Attributes | NotifyFilters.CreationTime | NotifyFilters.DirectoryName | NotifyFilters.FileName
            | NotifyFilters.LastAccess | NotifyFilters.LastWrite | NotifyFilters.Security | NotifyFilters.Size);

        internal string _directory;
        NotifyFilters _notifyFilters = DefaultNotifyFilters;
        bool _includeSubdirectories;
        bool _enabled;
        bool _initializing;
        uint _internalBufferSize = 8192;
        bool _disposed;
        internal FileSystemEventHandler? _onChangedHandler;
        internal FileSystemEventHandler? _onCreatedHandler;
        internal FileSystemEventHandler? _onDeletedHandler;
        internal RenamedEventHandler? _onRenamedHandler;
        internal ErrorEventHandler? _onErrorHandler;
        readonly NormalizedFilterCollection _filters = new NormalizedFilterCollection();
        internal System.ComponentModel.ISynchronizeInvoke? _synchronizingObject;
        int _currentSession;
        // The directory's handle while watching (0 for none), and the session reading it, until the session ends.
        nint _directoryHandle;
        internal NativeCore.WatchSession? _session;

        public FileSystemWatcher()
        {
            _directory = string.Empty;
        }

        public FileSystemWatcher(string path)
        {
            CheckPathValidity(path);
            _directory = path;
        }

        public FileSystemWatcher(string path, string filter)
        {
            CheckPathValidity(path);
            _directory = path;
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            Filter = filter;
        }

        /// <summary>
        /// A watcher freed without Dispose stops watching, as .NET's finalizer (Component's, Dispose(false)) closes the handle; it
        /// frees its filters.
        /// </summary>
        ~FileSystemWatcher()
        {
            Dispose(false);
            Object.Free(_filters);
        }

        public NotifyFilters NotifyFilter
        {
            get => _notifyFilters;
            set
            {
                if (((int)value & ~NotifyFiltersValidMask) != 0)
                    throw new ArgumentException("The value of argument 'value' (" + (int)value + ") is invalid for Enum type 'NotifyFilters'.");
                if (_notifyFilters != value)
                {
                    _notifyFilters = value;
                    Restart();
                }
            }
        }

        public System.Collections.ObjectModel.Collection<string> Filters => _filters;

        public bool EnableRaisingEvents
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                if (IsSuspended()) _enabled = value;
                else if (value) StartRaisingEventsIfNotDisposed();
                else StopRaisingEvents();
            }
        }

        public string Filter
        {
            get => Filters.Count == 0 ? "*" : Filters[0];
            set
            {
                Filters.Clear();
                Filters.Add(value);
            }
        }

        public bool IncludeSubdirectories
        {
            get => _includeSubdirectories;
            set
            {
                if (_includeSubdirectories != value)
                {
                    _includeSubdirectories = value;
                    Restart();
                }
            }
        }

        /// <summary>.NET's: at least 4096 bytes; a change restarts the watching.</summary>
        public int InternalBufferSize
        {
            get => (int)_internalBufferSize;
            set
            {
                if ((long)_internalBufferSize != value)
                {
                    _internalBufferSize = value < 4096 ? 4096 : (uint)value;
                    Restart();
                }
            }
        }

        /// <summary>.NET's: the path as given; one that differs only in case changes nothing (Windows' comparison of paths).</summary>
        public string Path
        {
            get => _directory;
            set
            {
                value = value == null ? string.Empty : value;
                if (!string.Equals(_directory, value, StringComparison.OrdinalIgnoreCase))
                {
                    if (value.Length == 0) throw new ArgumentException("The directory name " + value + " is invalid.", nameof(Path));
                    if (!Directory.Exists(value)) throw new ArgumentException("The directory name '" + value + "' does not exist.", nameof(Path));
                    _directory = value;
                    Restart();
                }
            }
        }

        public event FileSystemEventHandler? Changed
        {
            add { NativeCore.Watching.Enter(); _onChangedHandler += value; NativeCore.Watching.Exit(); }
            remove { NativeCore.Watching.Enter(); _onChangedHandler -= value; NativeCore.Watching.Exit(); }
        }

        public event FileSystemEventHandler? Created
        {
            add { NativeCore.Watching.Enter(); _onCreatedHandler += value; NativeCore.Watching.Exit(); }
            remove { NativeCore.Watching.Enter(); _onCreatedHandler -= value; NativeCore.Watching.Exit(); }
        }

        public event FileSystemEventHandler? Deleted
        {
            add { NativeCore.Watching.Enter(); _onDeletedHandler += value; NativeCore.Watching.Exit(); }
            remove { NativeCore.Watching.Enter(); _onDeletedHandler -= value; NativeCore.Watching.Exit(); }
        }

        public event ErrorEventHandler? Error
        {
            add { NativeCore.Watching.Enter(); _onErrorHandler += value; NativeCore.Watching.Exit(); }
            remove { NativeCore.Watching.Enter(); _onErrorHandler -= value; NativeCore.Watching.Exit(); }
        }

        public event RenamedEventHandler? Renamed
        {
            add { NativeCore.Watching.Enter(); _onRenamedHandler += value; NativeCore.Watching.Exit(); }
            remove { NativeCore.Watching.Enter(); _onRenamedHandler -= value; NativeCore.Watching.Exit(); }
        }

        /// <summary>
        /// .NET's: an object whose BeginInvoke gets each event's handler, with the watcher and the arguments, where its InvokeRequired
        /// says so, instead of the handler running on the thread that raises it. Read and set under the watchers' lock.
        /// </summary>
        public System.ComponentModel.ISynchronizeInvoke? SynchronizingObject
        {
            get
            {
                NativeCore.Watching.Enter();
                var synchronizingObject = _synchronizingObject;
                NativeCore.Watching.Exit();
                return synchronizingObject;
            }
            set
            {
                NativeCore.Watching.Enter();
                _synchronizingObject = value;
                NativeCore.Watching.Exit();
            }
        }

        /// <summary>.NET's: sited in design mode, the watcher is enabled, so that its user need not enable it; in design mode it does not watch (IsSuspended).</summary>
        public override System.ComponentModel.ISite? Site
        {
            get => base.Site;
            set
            {
                base.Site = value;
                if (Site != null && Site.DesignMode) EnableRaisingEvents = true;
            }
        }

        /// <summary>.NET's: disposing stops the watching and lets the handlers go; freed without it (the destructor), the handle is closed; then Component's.</summary>
        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing)
                {
                    StopRaisingEvents();
                    NativeCore.Watching.Enter();
                    _onChangedHandler = null;
                    _onCreatedHandler = null;
                    _onDeletedHandler = null;
                    _onRenamedHandler = null;
                    _onErrorHandler = null;
                    NativeCore.Watching.Exit();
                }
                else if (_directoryHandle != 0 || _session != null)
                {
                    NativeCore.Watching.Enter();
                    CloseLocked();
                    NativeCore.Watching.Exit();
                }
            }
            finally
            {
                _disposed = true;
                base.Dispose(disposing);
            }
        }

        static void CheckPathValidity(string path)
        {
            ArgumentNullException.ThrowIfNull(path);
            if (path.Length == 0) throw new ArgumentException("The directory name " + path + " is invalid.", nameof(path));
            if (!Directory.Exists(path)) throw new ArgumentException("The directory name '" + path + "' does not exist.", nameof(path));
        }

        /// <summary>
        /// .NET's MatchPattern: the name of the path's last part against each filter as FileSystemName.MatchesSimpleExpression
        /// matches it, ignoring case; no filters, or "*" among them, matches every name. Under the lock.
        /// </summary>
        internal bool Matches(string relativePath)
        {
            string name = System.IO.Path.GetFileName(relativePath);
            if (name.Length == 0) return false;
            int count = _filters.Count;
            if (count == 0) return true;
            for (int i = 0; i < count; i++)
                if (_filters[i] == "*") return true;
            for (int i = 0; i < count; i++)
                if (NativeCore.FileSystemEnumeration.MatchPattern(_filters[i], name, true, false)) return true;
            return false;
        }

        /// <summary>The handler of a change that is not a renaming. Under the lock.</summary>
        internal FileSystemEventHandler? HandlerOf(WatcherChangeTypes changeType) =>
            changeType == WatcherChangeTypes.Created ? _onCreatedHandler : changeType == WatcherChangeTypes.Deleted ? _onDeletedHandler
            : changeType == WatcherChangeTypes.Changed ? _onChangedHandler : null;

        protected void OnChanged(FileSystemEventArgs e) => Raise(e, WatcherChangeTypes.Changed);

        protected void OnCreated(FileSystemEventArgs e) => Raise(e, WatcherChangeTypes.Created);

        protected void OnDeleted(FileSystemEventArgs e) => Raise(e, WatcherChangeTypes.Deleted);

        protected void OnError(ErrorEventArgs e)
        {
            NativeCore.Watching.Enter();
            var handler = _onErrorHandler;
            var synchronizingObject = _synchronizingObject;
            NativeCore.Watching.Exit();
            InvokeOn(this, e, handler, synchronizingObject);
        }

        protected void OnRenamed(RenamedEventArgs e)
        {
            NativeCore.Watching.Enter();
            var handler = _onRenamedHandler;
            var synchronizingObject = _synchronizingObject;
            NativeCore.Watching.Exit();
            InvokeOn(this, e, handler, synchronizingObject);
        }

        void Raise(FileSystemEventArgs e, WatcherChangeTypes changeType)
        {
            NativeCore.Watching.Enter();
            var handler = HandlerOf(changeType);
            var synchronizingObject = _synchronizingObject;
            NativeCore.Watching.Exit();
            InvokeOn(this, e, handler, synchronizingObject);
        }

        /// <summary>
        /// .NET's InvokeOn: the handler given to the synchronizing object's BeginInvoke, with the watcher and the arguments, where
        /// the object says InvokeRequired, else run here; whether it ran here (so that the caller may free what it made for it).
        /// </summary>
        internal static bool InvokeOn(FileSystemWatcher watcher, FileSystemEventArgs e, FileSystemEventHandler? handler, System.ComponentModel.ISynchronizeInvoke? synchronizingObject)
        {
            if (handler == null) return false;
            if (synchronizingObject != null && synchronizingObject.InvokeRequired)
            {
                synchronizingObject.BeginInvoke(handler, new object[] { watcher, e });
                return false;
            }
            handler(watcher, e);
            return true;
        }

        internal static bool InvokeOn(FileSystemWatcher watcher, RenamedEventArgs e, RenamedEventHandler? handler, System.ComponentModel.ISynchronizeInvoke? synchronizingObject)
        {
            if (handler == null) return false;
            if (synchronizingObject != null && synchronizingObject.InvokeRequired)
            {
                synchronizingObject.BeginInvoke(handler, new object[] { watcher, e });
                return false;
            }
            handler(watcher, e);
            return true;
        }

        internal static bool InvokeOn(FileSystemWatcher watcher, ErrorEventArgs e, ErrorEventHandler? handler, System.ComponentModel.ISynchronizeInvoke? synchronizingObject)
        {
            if (handler == null) return false;
            if (synchronizingObject != null && synchronizingObject.InvokeRequired)
            {
                synchronizingObject.BeginInvoke(handler, new object[] { watcher, e });
                return false;
            }
            handler(watcher, e);
            return true;
        }

        public WaitForChangedResult WaitForChanged(WatcherChangeTypes changeType) => WaitForChanged(changeType, Timeout.Infinite);

        /// <summary>
        /// .NET's: handlers of the changes asked for (not of errors, and no checks, as .NET's), the watching started where it was
        /// not and set back afterwards, and the first matching change, or TimedOutResult when the time passes. The change comes
        /// through a promise, counted and held by the handlers, which may still be running on the pool when this returns, so
        /// freed with its last reference (TO-DO "Native C#: The Leaked Tasks of Synchronous Handles' Async Paths": .NET's
        /// TaskCompletionSource, a class object, was never freed, and its task with it). Once the handlers are removed, a promise
        /// no change completed is canceled, so that the timed-out wait's continuation runs and lets go of its waiter, which a task
        /// that never completes would keep (as .NET's wait takes its continuation back).
        /// </summary>
        public WaitForChangedResult WaitForChanged(WatcherChangeTypes changeType, int timeout)
        {
            var changed = new Task<WaitForChangedResult>(Task.WaitingForActivation, TaskCreationOptions.None, null);
            FileSystemEventHandler? fseh = null;
            RenamedEventHandler? reh = null;
            if ((changeType & (WatcherChangeTypes.Created | WatcherChangeTypes.Deleted | WatcherChangeTypes.Changed)) != 0)
            {
                fseh = (s, e) =>
                {
                    if ((e.ChangeType & changeType) != 0) changed.TrySetResult(new WaitForChangedResult(e.ChangeType, e.Name, null, false));
                };
                if ((changeType & WatcherChangeTypes.Created) != 0) Created += fseh;
                if ((changeType & WatcherChangeTypes.Deleted) != 0) Deleted += fseh;
                if ((changeType & WatcherChangeTypes.Changed) != 0) Changed += fseh;
            }
            if ((changeType & WatcherChangeTypes.Renamed) != 0)
            {
                reh = (s, e) =>
                {
                    if ((e.ChangeType & changeType) != 0) changed.TrySetResult(new WaitForChangedResult(e.ChangeType, e.Name, e.OldName, false));
                };
                Renamed += reh;
            }
            try
            {
                bool wasEnabled = EnableRaisingEvents;
                if (!wasEnabled) EnableRaisingEvents = true;
                changed.Wait(timeout);
                EnableRaisingEvents = wasEnabled;
            }
            finally
            {
                if (reh != null) Renamed -= reh;
                if (fseh != null)
                {
                    if ((changeType & WatcherChangeTypes.Changed) != 0) Changed -= fseh;
                    if ((changeType & WatcherChangeTypes.Deleted) != 0) Deleted -= fseh;
                    if ((changeType & WatcherChangeTypes.Created) != 0) Created -= fseh;
                }
                changed.TrySetCanceled();
            }
            return changed.IsCompletedSuccessfully ? changed.Result : WaitForChangedResult.TimedOutResult;
        }

        public WaitForChangedResult WaitForChanged(WatcherChangeTypes changeType, TimeSpan timeout) => WaitForChanged(changeType, ToTimeoutMilliseconds(timeout));

        static int ToTimeoutMilliseconds(TimeSpan timeout)
        {
            long totalMilliseconds = (long)timeout.TotalMilliseconds;
            ArgumentOutOfRangeException.ThrowIfLessThan(totalMilliseconds, -1L, nameof(timeout));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(totalMilliseconds, (long)int.MaxValue, nameof(timeout));
            return (int)totalMilliseconds;
        }

        void Restart()
        {
            if (!IsSuspended() && _enabled)
            {
                StopRaisingEvents();
                StartRaisingEventsIfNotDisposed();
            }
        }

        void StartRaisingEventsIfNotDisposed()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            StartRaisingEvents();
        }

        public void BeginInit()
        {
            bool oldEnabled = _enabled;
            StopRaisingEvents();
            _enabled = oldEnabled;
            _initializing = true;
        }

        public void EndInit()
        {
            _initializing = false;
            if (_directory.Length != 0 && _enabled) StartRaisingEvents();
        }

        // .NET's: initializing, or sited in design mode.
        bool IsSuspended() => _initializing || DesignMode;

        /// <summary>
        /// Whether a read may be posted: raising events, as .NET's Monitor asks (a watcher suspended by BeginInit has stopped
        /// first; one sited in design mode while watching goes on). Under the lock, so it asks no site.
        /// </summary>
        internal bool Raising => _enabled;

        /// <summary>
        /// .NET's StartRaisingEvents: the directory opened (.NET's FileNotFoundException where it cannot be), a new session, the
        /// watcher enabled, and the session's first read posted on this thread, a failure of which raises Error here.
        /// </summary>
        void StartRaisingEvents()
        {
            if (IsSuspended())
            {
                _enabled = true;
                return;
            }
            if (_directoryHandle != 0) return;
            nint handle = NativeCore.WatchSession.Open(_directory);
            if (handle == 0) throw new FileNotFoundException("Error reading the " + _directory + " directory.");
            Interlocked.Increment(ref _currentSession);
            var session = NativeCore.WatchSession.Make(this, handle, _internalBufferSize, _includeSubdirectories, (uint)_notifyFilters);
            NativeCore.Watching.Enter();
            _directoryHandle = handle;
            _session = session;
            _enabled = true;
            NativeCore.Watching.Exit();
            session.MonitorFirst();
        }

        /// <summary>.NET's StopRaisingEvents: the session detached and the handle closed, which ends its read.</summary>
        void StopRaisingEvents()
        {
            if (IsSuspended())
            {
                _enabled = false;
                return;
            }
            if (_directoryHandle == 0) return;
            Interlocked.Increment(ref _currentSession);
            NativeCore.Watching.Enter();
            CloseLocked();
            _enabled = false;
            NativeCore.Watching.Exit();
        }

        /// <summary>EnableRaisingEvents = false, as a read's failure sets it before raising Error. Under the lock.</summary>
        internal void DisableLocked()
        {
            if (!_enabled) return;
            if (IsSuspended())
            {
                _enabled = false;
                return;
            }
            if (_directoryHandle == 0) return;
            Interlocked.Increment(ref _currentSession);
            CloseLocked();
            _enabled = false;
        }

        /// <summary>The session detached, so that it touches the watcher no more, and the handle's read canceled and the handle closed. Under the lock.</summary>
        void CloseLocked()
        {
            var session = _session;
            if (session != null)
            {
                session.Detach();
                _session = null;
            }
            if (_directoryHandle != 0)
            {
                NativeCore.WatchSession.Close(_directoryHandle);
                _directoryHandle = 0;
            }
        }

        /// <summary>.NET's: the filters normalized as they are set ("" and "*.*" are "*"), each change under the watchers' lock.</summary>
        sealed class NormalizedFilterCollection : System.Collections.ObjectModel.Collection<string>
        {
            protected override void InsertItem(int index, string item)
            {
                NativeCore.Watching.Enter();
                try { base.InsertItem(index, string.IsNullOrEmpty(item) || item == "*.*" ? "*" : item); }
                finally { NativeCore.Watching.Exit(); }
            }

            protected override void SetItem(int index, string item)
            {
                NativeCore.Watching.Enter();
                try { base.SetItem(index, string.IsNullOrEmpty(item) || item == "*.*" ? "*" : item); }
                finally { NativeCore.Watching.Exit(); }
            }

            protected override void RemoveItem(int index)
            {
                NativeCore.Watching.Enter();
                try { base.RemoveItem(index); }
                finally { NativeCore.Watching.Exit(); }
            }

            protected override void ClearItems()
            {
                NativeCore.Watching.Enter();
                try { base.ClearItems(); }
                finally { NativeCore.Watching.Exit(); }
            }
        }
    }
}

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Threading;
    /// <summary>
    /// The watchers' one lock, under which their handlers, filters, handles and sessions change and the reads' completions read
    /// them, and the sessions reading, by the number Windows' pool gives their completions (a table freed once empty, so that
    /// it holds no counted object while nothing is watched).
    /// </summary>
    static class Watching
    {
        static SystemLock? s_lock;
        static Dictionary<int, WatchSession>? s_sessions;
        static int s_lastKey;

        static SystemLock Lock()
        {
            var made = Volatile.Read(ref s_lock);
            if (made != null) return made;
            long outside = NativeCore.Lasting.Begin();
            var gate = new SystemLock();
            NativeCore.Lasting.End(outside);
            made = Interlocked.CompareExchange(ref s_lock, gate, null);
            if (made == null) return gate;
            Object.Free(gate);
            return made;
        }

        public static void Enter() => Lock().Enter();

        public static void Exit() => s_lock!.Exit();

        public static int Register(WatchSession session)
        {
            int key = Interlocked.Increment(ref s_lastKey);
            Enter();
            if (s_sessions == null) { long outside = NativeCore.Lasting.Begin(); s_sessions = new Dictionary<int, WatchSession>(); NativeCore.Lasting.End(outside); }
            s_sessions.Add(key, session);
            Exit();
            return key;
        }

        public static WatchSession Find(int key)
        {
            Enter();
            var session = s_sessions![key];
            Exit();
            return session;
        }

        public static void Unregister(int key)
        {
            Enter();
            var sessions = s_sessions!;
            sessions.Remove(key);
            if (sessions.Count == 0)
            {
                s_sessions = null;
                Object.Free(sessions);
            }
            Exit();
        }
    }

    /// <summary>
    /// One watching of a directory, .NET's AsyncReadState: the buffer and the OVERLAPPED of its one read at a time, the
    /// pool's I/O object whose callback the read's completion runs, and the region current where it began, which it holds
    /// and raises the events in until it ends. Its watcher and handle are cleared (Detach) when the watcher stops; the read
    /// the closed handle ends then finds the session stopped, and the session ends, freeing itself.
    /// </summary>
    sealed unsafe class WatchSession
    {
        internal FileSystemWatcher? Watcher;
        internal nint Handle;
        readonly byte* _buffer;
        readonly uint _size;
        readonly byte* _overlapped;
        readonly int _subtree;
        readonly uint _filters;
        readonly long _region;
        int _key;
        nint _io;

        WatchSession(FileSystemWatcher watcher, nint handle, byte* buffer, uint size, byte* overlapped, bool subtree, uint filters, long region)
        {
            Watcher = watcher;
            Handle = handle;
            _buffer = buffer;
            _size = size;
            _overlapped = overlapped;
            _subtree = subtree ? 1 : 0;
            _filters = filters;
            _region = region;
        }

#if MACOS
        public static nint Open(string directory)
        {
            var utf8 = LibSystem.ToUtf8(directory);
            fixed (byte* p = utf8)
            {
                int fd = LibSystem.Open(p, LibSystem.O_EVTONLY | LibSystem.O_CLOEXEC, 0);
                return fd < 0 ? 0 : fd + 1; // offset by +1 so fd 0 is distinguishable from 0 (none)
            }
        }

        public static void Close(nint handle)
        {
            if (handle > 0) LibSystem.Close((int)(handle - 1));
        }

        public static WatchSession Make(FileSystemWatcher watcher, nint handle, uint size, bool subtree, uint filters) =>
            new WatchSession(watcher, handle, null, size, null, subtree, filters, NativeRegions.Current());

        internal void Detach()
        {
            Watcher = null;
            Handle = 0;
        }

        internal void MonitorFirst()
        {
            var dirFd = (int)(Handle - 1);
            int kq = LibSystem.KQueue();
            if (kq < 0) return;
            NativeRegions.Hold(_region);
            Pool.Queue(() =>
            {
                long region = _region;
                NativeRegions.Use(region);
                try
                {
                    DarwinKEvent ev = new DarwinKEvent
                    {
                        Ident = (nuint)dirFd,
                        Filter = LibSystem.EVFILT_VNODE,
                        Flags = LibSystem.EV_ADD | LibSystem.EV_CLEAR,
                        FFlags = LibSystem.NOTE_DELETE | LibSystem.NOTE_WRITE | LibSystem.NOTE_EXTEND | LibSystem.NOTE_ATTRIB | LibSystem.NOTE_LINK | LibSystem.NOTE_RENAME | LibSystem.NOTE_REVOKE,
                    };
                    DarwinKEvent outEv = default;
                    DarwinTimeSpec ts = new DarwinTimeSpec { TvSec = 0, TvNSec = 250_000_000 };
                    while (true)
                    {
                        Watching.Enter();
                        bool active = Handle != 0 && Watcher != null && Watcher.Raising;
                        Watching.Exit();
                        if (!active) break;
                        int n = LibSystem.KEvent(kq, &ev, 1, &outEv, 1, &ts);
                        ev.Flags = 0;
                        if (n > 0) Notify(WatcherChangeTypes.Changed, "");
                    }
                }
                finally
                {
                    LibSystem.Close(kq);
                    NativeRegions.Use(0);
                    NativeRegions.Release(region);
                }
            });
        }
#elif LINUX
        public static nint Open(string directory)
        {
            var utf8 = LibSystem.ToUtf8(directory);
            DarwinStat st = default;
            fixed (byte* p = utf8)
                if (LibSystem.Stat(p, &st) != 0 || (st.Mode & LibSystem.S_IFMT) != LibSystem.S_IFDIR) return 0;
            int ifd = LibSystem.InotifyInit1(LibSystem.IN_NONBLOCK | LibSystem.IN_CLOEXEC);
            if (ifd < 0) return 0;
            const uint mask = LibSystem.IN_CREATE | LibSystem.IN_DELETE | LibSystem.IN_MODIFY | LibSystem.IN_ATTRIB
                | LibSystem.IN_CLOSE_WRITE | LibSystem.IN_MOVED_FROM | LibSystem.IN_MOVED_TO | LibSystem.IN_DELETE_SELF | LibSystem.IN_MOVE_SELF;
            int wd;
            fixed (byte* p = utf8) wd = LibSystem.InotifyAddWatch(ifd, p, mask);
            if (wd < 0)
            {
                LibSystem.Close(ifd);
                return 0;
            }
            return ifd + 1;
        }

        public static void Close(nint handle)
        {
            if (handle > 0) LibSystem.Close((int)(handle - 1));
        }

        public static WatchSession Make(FileSystemWatcher watcher, nint handle, uint size, bool subtree, uint filters) =>
            new WatchSession(watcher, handle, null, size, null, subtree, filters, NativeRegions.Current());

        internal void Detach()
        {
            Watcher = null;
            Handle = 0;
        }

        static void AddWatchRecursive(int ifd, string baseDir, string relDir, Dictionary<int, string> wdToRel)
        {
            const uint mask = LibSystem.IN_CREATE | LibSystem.IN_DELETE | LibSystem.IN_MODIFY | LibSystem.IN_ATTRIB
                | LibSystem.IN_CLOSE_WRITE | LibSystem.IN_MOVED_FROM | LibSystem.IN_MOVED_TO | LibSystem.IN_DELETE_SELF | LibSystem.IN_MOVE_SELF;
            string fullDir = relDir.Length == 0 ? baseDir : StaticPathMembers.Combine(baseDir, relDir);
            var utf8 = LibSystem.ToUtf8(fullDir);
            int wd;
            fixed (byte* p = utf8) wd = LibSystem.InotifyAddWatch(ifd, p, mask);
            if (wd >= 0) wdToRel[wd] = relDir;
            nint dirp;
            fixed (byte* p = utf8) dirp = LibSystem.OpenDir(p);
            if (dirp == 0) return;
            try
            {
                while (true)
                {
                    byte* dent = LibSystem.ReadDir(dirp);
                    if (dent == null) break;
                    var name = LibSystem.ReadDirEntryName(dent);
                    if (name == "." || name == "..") continue;
                    string childFull = StaticPathMembers.Combine(fullDir, name);
                    var childUtf8 = LibSystem.ToUtf8(childFull);
                    DarwinStat st = default;
                    fixed (byte* cp = childUtf8)
                        if (LibSystem.LStat(cp, &st) == 0 && (st.Mode & LibSystem.S_IFMT) == LibSystem.S_IFDIR)
                        {
                            string childRel = relDir.Length == 0 ? name : relDir + "/" + name;
                            AddWatchRecursive(ifd, baseDir, childRel, wdToRel);
                        }
                }
            }
            finally { LibSystem.CloseDir(dirp); }
        }

        internal void MonitorFirst()
        {
            int ifd = (int)(Handle - 1);
            string baseDir = Watcher != null ? Watcher._directory : "";
            bool subtree = _subtree != 0;
            NativeRegions.Hold(_region);
            Pool.Queue(() =>
            {
                long region = _region;
                NativeRegions.Use(region);
                var wdToRel = new Dictionary<int, string>();
                var pendingMoves = new Dictionary<uint, string>();
                var readBuf = new byte[8192];
                try
                {
                    if (subtree && baseDir.Length > 0) AddWatchRecursive(ifd, baseDir, "", wdToRel);
                    else wdToRel[1] = "";
                    while (true)
                    {
                        Watching.Enter();
                        bool active = Handle != 0 && Watcher != null && Watcher.Raising;
                        Watching.Exit();
                        if (!active) break;
                        // struct pollfd { int fd; short events; short revents; } = 8 bytes
                        int* pfd = stackalloc int[2];
                        pfd[0] = ifd;
                        pfd[1] = LibSystem.POLLIN;
                        int ready = LibSystem.Poll(pfd, 1, 50);
                        if (ready <= 0) continue;
                        short revents = (short)(pfd[1] >> 16);
                        if ((revents & (LibSystem.POLLERR | LibSystem.POLLHUP | LibSystem.POLLNVAL)) != 0) break;
                        if ((revents & LibSystem.POLLIN) == 0) continue;
                        nint n;
                        fixed (byte* bp = readBuf) n = LibSystem.Read(ifd, bp, (nuint)readBuf.Length);
                        if (n <= 0) continue;
                        pendingMoves.Clear();
                        fixed (byte* bp = readBuf)
                        {
                            int off = 0;
                            while (off + 16 <= (int)n)
                            {
                                int wd = *(int*)(bp + off);
                                uint mask = *(uint*)(bp + off + 4);
                                uint cookie = *(uint*)(bp + off + 8);
                                uint nameLen = *(uint*)(bp + off + 12);
                                int next = off + 16 + (int)nameLen;
                                if (next > (int)n) break;
                                string entryName = nameLen > 0 ? LibSystem.FromUtf8(bp + off + 16) : "";
                                off = next;
                                if ((mask & LibSystem.IN_Q_OVERFLOW) != 0)
                                {
                                    Watching.Enter();
                                    var w = Watcher;
                                    var errHandler = w?._onErrorHandler;
                                    var syncObj = w?._synchronizingObject;
                                    string dir = w != null ? w._directory : "";
                                    Watching.Exit();
                                    if (w != null && errHandler != null)
                                        RaiseError(w, errHandler, syncObj, new InternalBufferOverflowException("Too many changes at once in directory:" + dir + "."));
                                    continue;
                                }
                                string relPath = entryName;
                                if (wdToRel.TryGetValue(wd, out var prefix) && prefix.Length > 0)
                                    relPath = entryName.Length > 0 ? prefix + "/" + entryName : prefix;
                                if ((mask & LibSystem.IN_MOVED_FROM) != 0)
                                {
                                    if (cookie != 0) pendingMoves[cookie] = relPath;
                                    else Notify(WatcherChangeTypes.Deleted, relPath);
                                }
                                else if ((mask & LibSystem.IN_MOVED_TO) != 0)
                                {
                                    if (cookie != 0 && pendingMoves.TryGetValue(cookie, out var oldPath))
                                    {
                                        pendingMoves.Remove(cookie);
                                        Renamed(relPath, oldPath);
                                    }
                                    else Notify(WatcherChangeTypes.Created, relPath);
                                }
                                else
                                {
                                    if ((mask & LibSystem.IN_CREATE) != 0)
                                    {
                                        if (subtree && (mask & LibSystem.IN_ISDIR) != 0 && baseDir.Length > 0)
                                            AddWatchRecursive(ifd, baseDir, relPath, wdToRel);
                                        Notify(WatcherChangeTypes.Created, relPath);
                                    }
                                    if ((mask & LibSystem.IN_DELETE) != 0)
                                        Notify(WatcherChangeTypes.Deleted, relPath);
                                    if ((mask & (LibSystem.IN_MODIFY | LibSystem.IN_ATTRIB | LibSystem.IN_CLOSE_WRITE)) != 0)
                                        Notify(WatcherChangeTypes.Changed, relPath);
                                }
                            }
                        }
                        if (pendingMoves.Count > 0)
                        {
                            foreach (var orphan in pendingMoves.Values) Notify(WatcherChangeTypes.Deleted, orphan);
                            pendingMoves.Clear();
                        }
                    }
                }
                finally
                {
                    Object.Free(pendingMoves);
                    Object.Free(wdToRel);
                    NativeRegions.Use(0);
                    NativeRegions.Release(region);
                }
            });
        }
#else
        /// <summary>The directory opened for watching as .NET opens it (shared for reading, writing and deleting), or 0.</summary>
        public static nint Open(string directory)
        {
            var text = Kernel32.Text(directory);
            nint handle;
            // FILE_LIST_DIRECTORY, OPEN_EXISTING, FILE_FLAG_BACKUP_SEMANTICS | FILE_FLAG_OVERLAPPED.
            fixed (char* name = text) handle = Kernel32.CreateFileW(name, 1, 7, 0, 3, 0x42000000, 0);
            return handle == -1 ? 0 : handle;
        }

        /// <summary>The directory's handle closed, its read canceled first (CancelIoEx), which the read's completion then finds.</summary>
        public static void Close(nint handle)
        {
            Kernel32.CancelIoEx(handle, null);
            Kernel32.CloseHandle(handle);
        }

        /// <summary>
        /// A session of the handle: its buffer of the watcher's size and its OVERLAPPED, registered by a number and bound to the
        /// pool by an I/O object whose completions carry that number, the region current now held. A failure lets go of it all,
        /// the handle closed, and throws: OutOfMemoryException for the buffer, Windows' error for the binding.
        /// </summary>
        public static WatchSession Make(FileSystemWatcher watcher, nint handle, uint size, bool subtree, uint filters)
        {
            var buffer = (byte*)Kernel32.LocalAlloc(0x40, size);
            var overlapped = (byte*)Kernel32.LocalAlloc(0x40, 32);
            if (buffer == null || overlapped == null)
            {
                if (buffer != null) Kernel32.LocalFree((nint)buffer);
                if (overlapped != null) Kernel32.LocalFree((nint)overlapped);
                Kernel32.CloseHandle(handle);
                throw new OutOfMemoryException();
            }
            var session = new WatchSession(watcher, handle, buffer, size, overlapped, subtree, filters, NativeRegions.Current());
            session._key = Watching.Register(session);
            delegate* unmanaged<void*, void*, void*, uint, nuint, void*, void> callback = &Completed;
            session._io = Kernel32.CreateThreadpoolIo(handle, callback, (void*)(nint)session._key, 0);
            if (session._io == 0)
            {
                int error = (int)Kernel32.GetLastError();
                Watching.Unregister(session._key);
                Kernel32.LocalFree((nint)buffer);
                Kernel32.LocalFree((nint)overlapped);
                Kernel32.CloseHandle(handle);
                Object.Free(session);
                throw Kernel32.Win32Failure(error);
            }
            NativeRegions.Hold(session._region);
            return session;
        }

        /// <summary>The watcher stopped: the session touches it and the handle no more. Under the lock.</summary>
        internal void Detach()
        {
            Watcher = null;
            Handle = 0;
        }

        /// <summary>The first read, posted by the thread that started the watching; where the session ends at once, its region is let go here.</summary>
        internal void MonitorFirst()
        {
            long region = _region;
            if (Monitor()) NativeRegions.Release(region);
        }

        /// <summary>
        /// .NET's Monitor: the next read posted while the watcher raises events; else, or where it fails, the session ends (true),
        /// and a failure on a handle still open raises Error with Windows' error, the handle left open, as .NET's.
        /// </summary>
        bool Monitor()
        {
            bool posted = false, failed = false;
            int error = 0;
            ErrorEventHandler? onError = null;
            System.ComponentModel.ISynchronizeInvoke? synchronizingObject = null;
            Watching.Enter();
            var watcher = Watcher;
            if (watcher != null && Handle != 0 && watcher.Raising)
            {
                Kernel32.StartThreadpoolIo(_io);
                for (int i = 0; i < 32; i++) _overlapped[i] = 0;
                if (Kernel32.ReadDirectoryChangesW(Handle, _buffer, _size, _subtree, _filters, null, _overlapped, 0) != 0) posted = true;
                else
                {
                    error = (int)Kernel32.GetLastError();
                    Kernel32.CancelThreadpoolIo(_io);
                    failed = true;
                    onError = watcher._onErrorHandler;
                    synchronizingObject = watcher._synchronizingObject;
                }
            }
            if (!posted && watcher != null && watcher._session == this) watcher._session = null;
            Watching.Exit();
            if (posted) return false;
            End();
            if (failed && onError != null) RaiseError(watcher!, onError, synchronizingObject, new System.ComponentModel.Win32Exception(error, Kernel32.ErrorText(error)));
            return true;
        }

        /// <summary>The session's resources let go and the session freed; its region the caller lets go.</summary>
        void End()
        {
            Kernel32.CloseThreadpoolIo(_io);
            Kernel32.LocalFree((nint)_buffer);
            Kernel32.LocalFree((nint)_overlapped);
            Watching.Unregister(_key);
            Object.Free(this);
        }

        /// <summary>
        /// A read's completion on a thread of the pool, .NET's ReadDirectoryChangesCallback, in the session's region: its events
        /// raised, then the next read posted; an exception escaping a handler is unhandled, as on .NET's pool.
        /// </summary>
        [UnmanagedCallersOnly]
        static void Completed(void* instance, void* context, void* overlapped, uint result, nuint transferred, void* io)
        {
            var session = Watching.Find((int)(nint)context);
            long region = session._region;
            NativeRegions.Use(region);
            bool ended = false;
            try
            {
                ended = session.Complete(result, (uint)transferred);
            }
            catch (Exception e)
            {
                Kernel32.ExitProcess(unchecked((uint)Startup.Unhandled(e)));
            }
            NativeRegions.Use(0);
            if (ended) NativeRegions.Release(region);
        }

        /// <summary>
        /// Nothing where the watcher stopped; an error other than a canceled read (995) stops the watcher, then raises Error; no
        /// bytes is an overflow of the system's buffer; else the batch's events. Then the next read, or the end (true). The
        /// pool gives an overflow, STATUS_NOTIFY_ENUM_DIR (a success with no bytes, which .NET's completion sees as no error), as
        /// its Windows error, ERROR_NOTIFY_ENUM_DIR (1022).
        /// </summary>
        bool Complete(uint error, uint count)
        {
            Watching.Enter();
            bool stopped = Handle == 0 || Watcher == null;
            Watching.Exit();
            if (error == 1022) error = 0;
            if (!stopped)
            {
                if (error != 0)
                {
                    if (error != 995) Failed((int)error);
                }
                else if (count == 0) Overflowed();
                else Raise(count);
            }
            return Monitor();
        }

        void Failed(int error)
        {
            Watching.Enter();
            var watcher = Watcher;
            ErrorEventHandler? handler = null;
            System.ComponentModel.ISynchronizeInvoke? synchronizingObject = null;
            if (watcher != null)
            {
                watcher.DisableLocked();
                handler = watcher._onErrorHandler;
                synchronizingObject = watcher._synchronizingObject;
            }
            Watching.Exit();
            if (watcher != null && handler != null) RaiseError(watcher, handler, synchronizingObject, new System.ComponentModel.Win32Exception(error, Kernel32.ErrorText(error)));
        }

        void Overflowed()
        {
            Watching.Enter();
            var watcher = Watcher;
            var handler = watcher?._onErrorHandler;
            var synchronizingObject = watcher?._synchronizingObject;
            string directory = watcher != null ? watcher._directory : "";
            Watching.Exit();
            if (watcher != null && handler != null) RaiseError(watcher, handler, synchronizingObject, new InternalBufferOverflowException("Too many changes at once in directory:" + directory + "."));
        }
#endif

        /// <summary>
        /// Error's handler with the exception, or the synchronizing object's BeginInvoke of it; the arguments and the exception
        /// freed after a handler that ran here.
        /// </summary>
        static void RaiseError(FileSystemWatcher watcher, ErrorEventHandler handler, System.ComponentModel.ISynchronizeInvoke? synchronizingObject, Exception exception)
        {
            var args = new ErrorEventArgs(exception);
            if (FileSystemWatcher.InvokeOn(watcher, args, handler, synchronizingObject))
            {
                Object.Free(args);
                Object.Free(exception);
            }
        }

        /// <summary>
        /// .NET's ParseEventBufferAndNotifyForEach: each FILE_NOTIFY_INFORMATION of the batch, a renaming's old name kept for the
        /// new name that follows it (an old name alone, or a new name alone, raised with the other null); it stops where the
        /// watcher stopped.
        /// </summary>
        void Raise(uint count)
        {
            string oldName = "";
            uint offset = 0;
            while (offset + 12 <= count)
            {
                byte* entry = _buffer + offset;
                uint next = *(uint*)entry;
                uint action = *(uint*)(entry + 4);
                uint bytes = *(uint*)(entry + 8);
                if (offset + 12 + bytes > count) break;
                string name = NameOf((char*)(entry + 12), (int)(bytes / 2));
                bool going = true;
                if (action == 4) oldName = name;
                else if (action == 5)
                {
                    going = Renamed(name, oldName);
                    oldName = "";
                }
                else
                {
                    if (oldName.Length != 0)
                    {
                        going = Renamed("", oldName);
                        oldName = "";
                    }
                    if (going)
                    {
                        if (action == 1) going = Notify(WatcherChangeTypes.Created, name);
                        else if (action == 2) going = Notify(WatcherChangeTypes.Deleted, name);
                        else if (action == 3) going = Notify(WatcherChangeTypes.Changed, name);
                    }
                }
                if (!going) return;
                if (next == 0) break;
                offset += next;
            }
            if (oldName.Length != 0) Renamed("", oldName);
        }

        static string NameOf(char* chars, int length)
        {
            var copy = new char[length];
            for (int i = 0; i < length; i++) copy[i] = chars[i];
            return new string(copy);
        }

        /// <summary>.NET's NotifyFileSystemEventArgs: the change's handler where the name (or, for none, the directory) matches; false where the watcher stopped.</summary>
        bool Notify(WatcherChangeTypes changeType, string name)
        {
            FileSystemWatcher? watcher;
            FileSystemEventHandler? handler = null;
            FileSystemEventArgs? args = null;
            System.ComponentModel.ISynchronizeInvoke? synchronizingObject = null;
            Watching.Enter();
            try
            {
                watcher = Watcher;
                if (watcher == null) return false;
                handler = watcher.HandlerOf(changeType);
                if (handler != null && watcher.Matches(name.Length == 0 ? watcher._directory : name))
                {
                    args = new FileSystemEventArgs(changeType, watcher._directory, name.Length == 0 ? null : name);
                    synchronizingObject = watcher._synchronizingObject;
                }
            }
            finally
            {
                Watching.Exit();
            }
            if (args != null && FileSystemWatcher.InvokeOn(watcher!, args, handler, synchronizingObject)) Object.Free(args);
            return true;
        }

        /// <summary>.NET's NotifyRenameEventArgs: Renamed's handler where the new name or the old one matches; false where the watcher stopped.</summary>
        bool Renamed(string name, string oldName)
        {
            FileSystemWatcher? watcher;
            RenamedEventHandler? handler = null;
            RenamedEventArgs? args = null;
            System.ComponentModel.ISynchronizeInvoke? synchronizingObject = null;
            Watching.Enter();
            try
            {
                watcher = Watcher;
                if (watcher == null) return false;
                handler = watcher._onRenamedHandler;
                if (handler != null && (watcher.Matches(name) || watcher.Matches(oldName)))
                {
                    args = new RenamedEventArgs(WatcherChangeTypes.Renamed, watcher._directory, name.Length == 0 ? null : name, oldName.Length == 0 ? null : oldName);
                    synchronizingObject = watcher._synchronizingObject;
                }
            }
            finally
            {
                Watching.Exit();
            }
            if (args != null && FileSystemWatcher.InvokeOn(watcher!, args, handler, synchronizingObject)) Object.Free(args);
            return true;
        }
    }
}
