// System.ComponentModel's component model as .NET 10's (TO-DO "Native C#: FileSystemWatcher's Site and SynchronizingObject"),
// measured on the CLR: IComponent, ISite, IContainer, Component (its site, container, design mode, services, events and
// Disposed, raised by each Dispose(true) unless CanRaiseEvents is false; ToString its site's name and its type's full name),
// Container (Add with .NET's names checked ignoring case, a component moved from another container, CreateSite, Remove,
// RemoveWithoutUnsiting, Components, ContainerFilterService, Dispose of the components last added first) and its sites,
// ComponentCollection, EventHandlerList, ContainerFilterService and ISynchronizeInvoke; with them System.IServiceProvider.
// Natively Component has no finalizer that calls Dispose(false): a base's destructor runs after the derived class's counted
// fields are released, so a derived class that needs Dispose(false) when freed calls it in its own destructor (FileSystemWatcher).
#nullable enable

namespace System
{
    /// <summary>.NET's: an object that gives services by their type.</summary>
    public interface IServiceProvider
    {
        object? GetService(Type serviceType);
    }
}

namespace System.ComponentModel
{
    using System;
    using System.Collections;
    using System.Threading;

    /// <summary>.NET's: a component, which a site may give a name, a container and services.</summary>
    public interface IComponent : IDisposable
    {
        ISite? Site { get; set; }

        event EventHandler? Disposed;
    }

    /// <summary>.NET's: what binds a component to its container.</summary>
    public interface ISite : IServiceProvider
    {
        IComponent Component { get; }

        IContainer? Container { get; }

        bool DesignMode { get; }

        string? Name { get; set; }
    }

    /// <summary>.NET's: an object that holds components.</summary>
    public interface IContainer : IDisposable
    {
        ComponentCollection Components { get; }

        void Add(IComponent? component);

        void Add(IComponent? component, string? name);

        void Remove(IComponent? component);
    }

    /// <summary>
    /// .NET's: an object whose thread runs delegates for others. The method is a delegate of any type (System.Delegate, which
    /// natively is an object that is a delegate); a cast of it to its own delegate type invokes it.
    /// </summary>
    public interface ISynchronizeInvoke
    {
        bool InvokeRequired { get; }

        IAsyncResult BeginInvoke(Delegate method, object?[]? args);

        object? EndInvoke(IAsyncResult result);

        object? Invoke(Delegate method, object?[]? args);
    }

    /// <summary>
    /// .NET's Component. Natively it is not a MarshalByRefObject (nor are the core's streams), and it has no finalizer: a
    /// derived class that must run Dispose(false) when freed calls it in its own destructor. Its events' list it frees with itself.
    /// </summary>
    public class Component : IComponent
    {
        // Disposed's key in Events, made when first needed: a static field's initializer would run at every program's start.
        static Key? s_eventDisposed;
        ISite? _site;
        EventHandlerList? _events;

        public Component() { }

        ~Component() { Object.Free(_events); }

        static Key EventDisposed
        {
            get
            {
                var made = Volatile.Read(ref s_eventDisposed);
                if (made != null) return made;
                long outside = NativeCore.Lasting.Begin();
                var key = new Key();
                NativeCore.Lasting.End(outside);
                made = Interlocked.CompareExchange(ref s_eventDisposed, key, null);
                if (made == null) return key;
                Object.Free(key);
                return made;
            }
        }

        protected virtual bool CanRaiseEvents => true;

        internal bool CanRaiseEventsInternal => CanRaiseEvents;

        /// <summary>.NET's, its handlers in Events under a key of Component's own, combined as EventHandlers.</summary>
        public event EventHandler? Disposed
        {
            add => Events.AddEventHandler(EventDisposed, value);
            remove => Events.RemoveEventHandler(EventDisposed, value);
        }

        protected EventHandlerList Events => _events ??= new EventHandlerList(this);

        public virtual ISite? Site
        {
            get => _site;
            set => _site = value;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>.NET's: disposing removes the component from its container and raises Disposed, under the component's lock.</summary>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (this)
                {
                    _site?.Container?.Remove(this);
                    if (_events != null)
                    {
                        ((EventHandler?)_events[EventDisposed])?.Invoke(this, EventArgs.Empty);
                    }
                }
            }
        }

        public IContainer? Container => _site?.Container;

        protected virtual object? GetService(Type service) => _site?.GetService(service);

        protected bool DesignMode => _site?.DesignMode ?? false;

        /// <summary>.NET's: the site's name and the type's full name in brackets, or the full name alone where there is no site.</summary>
        public override string ToString()
        {
            ISite? s = _site;
            if (s != null) return s.Name + " [" + GetType().FullName + "]";
            return GetType().FullName!;
        }

        sealed class Key { }
    }

    /// <summary>
    /// .NET's EventHandlerList: delegates by key, its entries freed with it and by Dispose. Natively AddHandler, AddHandlers and
    /// RemoveHandler are not implemented (a program's call of one is refused): they combine and remove delegates as System.Delegate,
    /// whose type, which a combined delegate needs, a delegate does not carry natively. A key's delegate is set by the indexer,
    /// combined first with + of its own type. A key, held in an object slot, must outlive the list.
    /// </summary>
    public sealed class EventHandlerList : IDisposable
    {
        ListEntry? _head;
        readonly Component? _parent;

        public EventHandlerList() { }

        internal EventHandlerList(Component parent) { _parent = parent; }

        ~EventHandlerList() { FreeEntries(); }

        /// <summary>.NET's: the key's delegate, or null where there is none or the list's component cannot raise events; setting it replaces it.</summary>
        public Delegate? this[object key]
        {
            get
            {
                ListEntry? e = null;
                if (_parent == null || _parent.CanRaiseEventsInternal) e = Find(key);
                return e?._handler;
            }
            set
            {
                ListEntry? e = Find(key);
                if (e != null) e._handler = value;
                else _head = new ListEntry(key, value, _head);
            }
        }

        public extern void AddHandler(object key, Delegate? value);

        public extern void AddHandlers(EventHandlerList listToAddFrom);

        public extern void RemoveHandler(object key, Delegate? value);

        /// <summary>AddHandler of an EventHandler, combined as one (Component's Disposed).</summary>
        internal void AddEventHandler(object key, EventHandler? value)
        {
            ListEntry? e = Find(key);
            if (e != null) e._handler = (EventHandler?)e._handler + value;
            else _head = new ListEntry(key, value, _head);
        }

        /// <summary>RemoveHandler of an EventHandler, removed as one (Component's Disposed).</summary>
        internal void RemoveEventHandler(object key, EventHandler? value)
        {
            ListEntry? e = Find(key);
            if (e != null) e._handler = (EventHandler?)e._handler - value;
        }

        /// <summary>.NET's: the list emptied, its entries freed natively.</summary>
        public void Dispose() => FreeEntries();

        void FreeEntries()
        {
            ListEntry? e = _head;
            _head = null;
            while (e != null)
            {
                ListEntry? next = e._next;
                Object.Free(e);
                e = next;
            }
        }

        ListEntry? Find(object key)
        {
            ListEntry? found = _head;
            while (found != null)
            {
                if (found._key == key) break;
                found = found._next;
            }
            return found;
        }

        sealed class ListEntry
        {
            internal readonly ListEntry? _next;
            internal readonly object _key;
            internal Delegate? _handler;

            public ListEntry(object key, Delegate? handler, ListEntry? next)
            {
                _next = next;
                _key = key;
                _handler = handler;
            }
        }
    }

    /// <summary>.NET's: a container's way of choosing which of its components Components gives.</summary>
    public abstract class ContainerFilterService
    {
        protected ContainerFilterService() { }

        public abstract ComponentCollection FilterComponents(ComponentCollection components);
    }

    /// <summary>
    /// .NET's ComponentCollection, a read-only list of components that finds one by its site's name, ignoring case. Natively it
    /// is not a ReadOnlyCollectionBase, which the core does not have (its InnerList is an ArrayList): it implements ICollection
    /// itself, with Count and GetEnumerator virtual as ReadOnlyCollectionBase's are.
    /// </summary>
    public class ComponentCollection : ICollection
    {
        readonly IComponent?[] _components;
        // The collection a container made before this one, which it frees with itself (Container.Components).
        internal ComponentCollection? _older;

        public ComponentCollection(IComponent[] components)
        {
            // .NET's InnerList.AddRange(components), whose parameter is c.
            ArgumentNullException.ThrowIfNull(components, "c");
            _components = new IComponent?[components.Length];
            for (int i = 0; i < components.Length; i++) _components[i] = components[i];
        }

        public virtual int Count => _components.Length;

        public virtual IComponent? this[string? name]
        {
            get
            {
                if (name != null)
                {
                    for (int i = 0; i < _components.Length; i++)
                    {
                        IComponent? comp = _components[i];
                        if (comp != null && comp.Site != null && comp.Site.Name != null && string.Equals(comp.Site.Name, name, StringComparison.OrdinalIgnoreCase))
                            return comp;
                    }
                }
                return null;
            }
        }

        /// <summary>.NET's: ArrayList's indexer's ArgumentOutOfRangeException for an index outside the list.</summary>
        public virtual IComponent? this[int index]
        {
            get
            {
                if ((uint)index >= (uint)_components.Length)
                    throw new ArgumentOutOfRangeException(nameof(index), "Index was out of range. Must be non-negative and less than the size of the collection.");
                return _components[index];
            }
        }

        public void CopyTo(IComponent[] array, int index) => Array.Copy(_components, 0, array, index, _components.Length);

        /// <summary>ReadOnlyCollectionBase's: its list's enumerator, with ArrayList's messages.</summary>
        public virtual IEnumerator GetEnumerator() => new Enumerator(_components);

        bool ICollection.IsSynchronized => false;

        object ICollection.SyncRoot => this;

        void ICollection.CopyTo(Array array, int index)
        {
            var items = new object?[_components.Length];
            for (int i = 0; i < items.Length; i++) items[i] = _components[i];
            Array.Copy(items, 0, array, index, items.Length);
        }

        sealed class Enumerator : IEnumerator
        {
            readonly IComponent?[] _components;
            int _index = -1;

            internal Enumerator(IComponent?[] components) { _components = components; }

            public bool MoveNext()
            {
                if (_index < _components.Length - 1)
                {
                    _index++;
                    return true;
                }
                _index = _components.Length;
                return false;
            }

            public object? Current
            {
                get
                {
                    if (_index < 0) throw new InvalidOperationException("Enumeration has not started. Call MoveNext.");
                    if (_index >= _components.Length) throw new InvalidOperationException("Enumeration already finished.");
                    return _components[_index];
                }
            }

            public void Reset() => _index = -1;
        }
    }

    /// <summary>
    /// .NET's Container. Natively the sites its own CreateSite makes and the collections Components makes are kept until the
    /// container is freed (a component removed, or a collection given before a change, may still be used), and a name another
    /// component's site has, ignoring case, is always refused: .NET lets a component whose InheritanceAttribute (read by
    /// TypeDescriptor, which the core does not have) is InheritedReadOnly keep it. It has no finalizer that calls Dispose(false).
    /// </summary>
    public class Container : IContainer
    {
        ISite?[]? _sites;
        int _siteCount;
        ComponentCollection? _components;
        ContainerFilterService? _filter;
        bool _checkedFilter;
        readonly Gate _syncObj = new Gate();
        // What the container made and keeps until it is freed: the sites of its own CreateSite and the collections of Components.
        Site? _madeSites;
        ComponentCollection? _madeCollections;

        public Container() { }

        ~Container()
        {
            for (Site? site = _madeSites; site != null;)
            {
                Site? older = site._older;
                Object.Free(site);
                site = older;
            }
            for (ComponentCollection? collection = _madeCollections; collection != null;)
            {
                ComponentCollection? older = collection._older;
                Object.Free(collection);
                collection = older;
            }
            Object.Free(_syncObj);
        }

        public virtual void Add(IComponent? component) => Add(component, null);

        /// <summary>.NET's: a component sited here already is left; else its name checked, its other container's site taken away, and a new site of this container's given it.</summary>
        public virtual void Add(IComponent? component, string? name)
        {
            lock (_syncObj)
            {
                if (component == null) return;
                ISite? site = component.Site;
                if (site != null && site.Container == this) return;
                if (_sites == null)
                {
                    _sites = new ISite?[4];
                }
                else
                {
                    ValidateName(component, name);
                    if (_sites.Length == _siteCount)
                    {
                        ISite?[] newSites = new ISite?[_siteCount * 2];
                        Array.Copy(_sites, newSites, _siteCount);
                        _sites = newSites;
                    }
                }
                site?.Container!.Remove(component);
                ISite newSite = CreateSite(component, name);
                _sites[_siteCount++] = newSite;
                component.Site = newSite;
                _components = null;
            }
        }

        protected virtual ISite CreateSite(IComponent component, string? name)
        {
            var site = new Site(component, this, name);
            site._older = _madeSites;
            _madeSites = site;
            return site;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>.NET's: each component, the last added first, unsited and disposed.</summary>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (_syncObj)
                {
                    while (_siteCount > 0)
                    {
                        ISite? site = _sites![--_siteCount];
                        site!.Component.Site = null;
                        site.Component.Dispose();
                    }
                    _sites = null;
                    _components = null;
                }
            }
        }

        protected virtual object? GetService(Type service) => service == typeof(IContainer) ? this : null;

        /// <summary>.NET's: the components in the order they were added, the same collection until a change, as a ContainerFilterService the container's GetService gives filters it.</summary>
        public virtual ComponentCollection Components
        {
            get
            {
                lock (_syncObj)
                {
                    if (_components == null)
                    {
                        IComponent[] result = new IComponent[_siteCount];
                        for (int i = 0; i < _siteCount; i++) result[i] = _sites![i]!.Component;
                        var made = new ComponentCollection(result);
                        made._older = _madeCollections;
                        _madeCollections = made;
                        _components = made;
                        if (_filter == null && _checkedFilter) _checkedFilter = false;
                    }
                    if (!_checkedFilter)
                    {
                        _filter = GetService(typeof(ContainerFilterService)) as ContainerFilterService;
                        _checkedFilter = true;
                    }
                    if (_filter != null)
                    {
                        ComponentCollection filteredComponents = _filter.FilterComponents(_components);
                        if (filteredComponents != null) _components = filteredComponents;
                    }
                    return _components;
                }
            }
        }

        public virtual void Remove(IComponent? component) => Remove(component, false);

        void Remove(IComponent? component, bool preserveSite)
        {
            lock (_syncObj)
            {
                ISite? site = component?.Site;
                if (site == null || site.Container != this) return;
                if (!preserveSite) component!.Site = null;
                for (int i = 0; i < _siteCount; i++)
                {
                    if (_sites![i] == site)
                    {
                        _siteCount--;
                        Array.Copy(_sites, i + 1, _sites, i, _siteCount - i);
                        _sites[_siteCount] = null;
                        _components = null;
                        break;
                    }
                }
            }
        }

        protected void RemoveWithoutUnsiting(IComponent? component) => Remove(component, true);

        /// <summary>.NET's: a name another component's site has, ignoring case, is refused (ArgumentException).</summary>
        protected virtual void ValidateName(IComponent component, string? name)
        {
            ArgumentNullException.ThrowIfNull(component);
            if (name != null)
            {
                for (int i = 0; i < Math.Min(_siteCount, _sites!.Length); i++)
                {
                    ISite? s = _sites[i];
                    if (s?.Name != null && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase) && s.Component != component)
                        throw new ArgumentException("Duplicate component name '" + name + "'. Component names must be unique and case-insensitive.");
                }
            }
        }

        sealed class Gate { }

        /// <summary>.NET's Container.Site: never in design mode; its name checked by the container as it changes.</summary>
        sealed class Site : ISite
        {
            string? _name;
            internal Site? _older;

            internal Site(IComponent component, Container container, string? name)
            {
                Component = component;
                Container = container;
                _name = name;
            }

            public IComponent Component { get; }

            public IContainer Container { get; }

            public object? GetService(Type service) => service == typeof(ISite) ? this : ((Container)Container).GetService(service);

            public bool DesignMode => false;

            public string? Name
            {
                get => _name;
                set
                {
                    if (value == null || _name == null || !value.Equals(_name))
                    {
                        ((Container)Container).ValidateName(Component, value);
                        _name = value;
                    }
                }
            }
        }
    }
}
