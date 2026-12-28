// Building only what a program uses (TO-DO "Build Less of the Core per Program"): a frontend's module holds the
// whole native core, thousands of functions, of which a program reaches few. Prune keeps the functions reachable
// from the program's roots (its entry point, its initializers, its handler of unhandled exceptions, and the
// constructors of the classes the platform throws), through calls, delegates, the constructors of the classes a kept
// function makes, and the virtual and interface slots: a class's override or implementation is reachable when an
// object of the class is made and its slot is called somewhere reachable. A function that a table names (an
// override, an implementation, a value method) or a struct names (its finalizer, value hooks, object cast and object test) and
// that is not reachable keeps its signature, so that the tables and the structs stay whole, and a body that fails
// fast; any other function that is not reachable is dropped. Classes, structs,
// interfaces and globals are kept: they cost little until a kept function uses them; a global of constant bytes (Global.Data),
// a table of the image, goes where no kept function names it. The specialization pass then
// makes only what the kept functions instantiate. A template's fact of an open type's information (TypeInfo(T)) keeps every
// type entry's information, since only the pass knows which entries the template's instances take: Run says so
// (Pruning.Result.AskedOpenTypeInfo), so that the driver prunes the specialized module again, where each fact is closed (TO-DO-PAS
// "Platform: Type Information Pruned Again After Specialization"). There each fact is its entry's global's address, whose
// initializer the pass listed among the data initializers: PruneSpecialized reaches such an initializer with its global, not
// as a root, so that the entries no instance took go, with the information their own facts reached.
using System.Collections.Immutable;

namespace NativeCompiler.Hnir;

public static class Pruning
{
    /// <summary>
    /// A prune's module, and whether a reached fact asked an open type's information (AskedOpenTypeInfo): a template's TypeInfo(T),
    /// whose entry only the specialization pass knows, which kept every entry's initializer (Run; TO-DO-PAS "Platform: Type
    /// Information Pruned Again After Specialization"). Nested here, since it is no node of HNIR's (Nodes).
    /// </summary>
    public sealed record Result(Module Module, bool AskedOpenTypeInfo);

    /// <summary>
    /// The module with only what its roots reach (and stubs of the unreachable functions its tables name): its entry point,
    /// handler, initializers and failures' constructors, and the functions given (a program's own that another image calls).
    /// With everyEnum (a library's image), every enum's value methods and value interface implementations too.
    /// </summary>
    public static Module Prune(Module module, ImmutableArray<string> roots = default, bool everyEnum = false) => new Pass(module, roots, everyEnum).Run();

    /// <summary>
    /// Prune's module, and whether it met a fact of an open type's information, which kept every entry's information until the
    /// specialization pass tells which entries the instances take: the driver then prunes the specialized module again.
    /// </summary>
    public static Result Run(Module module, ImmutableArray<string> roots = default, bool everyEnum = false,
        ImmutableArray<string> ownFunctions = default, IReadOnlySet<string>? importedFunctions = null, IReadOnlySet<string>? externalInitializers = null)
    {
        var pass = new Pass(module, roots, everyEnum, ownFunctions: ownFunctions, importedFunctions: importedFunctions, externalInitializers: externalInitializers);
        var pruned = pass.Run();
        return new(pruned, pass.AskedOpenTypeInfo);
    }

    /// <summary>
    /// A specialized module pruned again, where Run met a fact of an open type's information: from the same roots, each fact now
    /// its entry's global's address or null. A data initializer the specialization pass listed because a fact reached its global
    /// (reached: each with its global, SpecializationResult.ReachedInformation; a generic entry's instantiated global names no
    /// initializer) is reached only with its global, as the fact that asks for it is, not as a root, and one that nothing kept
    /// reaches goes from the data initializers with its function. So the entries no instance took go, with what only they kept: the
    /// functions their initializers reach, published methods' code among them, and the information their own facts reached. A
    /// library's image keeps every enum's value methods and implementations here too (everyEnum), as in the first prune.
    /// </summary>
    public static Module PruneSpecialized(Module specialized, ImmutableArray<string> roots, ImmutableArray<(string Initializer, string Global)> reached,
        bool everyEnum = false, ImmutableArray<string> ownFunctions = default, IReadOnlySet<string>? importedFunctions = null, IReadOnlySet<string>? externalInitializers = null) =>
        new Pass(specialized, roots, everyEnum, reached, ownFunctions, importedFunctions, externalInitializers).Run();

    sealed class Pass(Module m, ImmutableArray<string> roots, bool everyEnum, ImmutableArray<(string Initializer, string Global)> reached = default,
        ImmutableArray<string> ownFunctions = default, IReadOnlySet<string>? importedFunctions = null, IReadOnlySet<string>? externalInitializers = null)
    {
        readonly Dictionary<string, Function> _functions = Index(m.Functions, f => f.Name);
        readonly Dictionary<string, ClassDef> _classes = Index(m.Classes, c => c.Name);
        readonly Dictionary<string, StructDef> _structs = Index(m.Structs, s => s.Name);
        readonly Dictionary<string, Global> _globals = Index(m.Globals, g => g.Name);
        // For a program linked against shared DLLs, its own functions: overrides of imported virtuals and implementations of
        // imported interfaces on made classes / mentioned structs stay reachable because external or dynamically loaded DLLs
        // may invoke them through the imported vtables/interface maps.
        readonly HashSet<string>? _ownFunctions = ownFunctions.IsDefaultOrEmpty ? null : new(ownFunctions, StringComparer.Ordinal);
        // Functions already exported by imported DLLs (NativeCore.dll, library DLLs): reached for their signatures and
        // replaced by stubs so clients do not traverse or compile another image's private implementation.
        readonly IReadOnlySet<string>? _importedFunctions = importedFunctions;
        // Initializers owned by imported DLLs, which those DLLs run themselves at start or on first use.
        readonly IReadOnlySet<string>? _externalInitializers = externalInitializers;
        // The globals the reached functions name (GlobalRef): a global of constant bytes that none names goes (KeptGlobals).
        readonly HashSet<string> _namedGlobals = new(StringComparer.Ordinal);
        readonly HashSet<string> _reached = new(StringComparer.Ordinal);
        readonly Queue<Function> _work = new();
        // The slots called: each virtual function's root (the one it overrides, at the bottom of the chain), each interface method.
        readonly HashSet<string> _called = new(StringComparer.Ordinal);
        // The classes whose objects are made, and the classes, structs and enums a type names.
        readonly HashSet<string> _made = new(StringComparer.Ordinal);
        readonly HashSet<string> _mentioned = new(StringComparer.Ordinal);
        bool _madeOfParameter;
        // A NewThrough, a BeginInstance, a search of the descriptors' interface tables and a dispatch of a message reached (ApplyTables).
        bool _madeThroughHandles, _begunThroughHandles, _findsInterfaces, _dispatches;
        // A NewThrough without InstanceOnly of a constructor that is not virtual reached, which a class's own constructors may refuse (ApplyTables).
        bool _refusedThroughHandles;
        // The function each class's NewInstance slot holds, where a root names the role (RootRoles.InSlots), made when a New first asks.
        Dictionary<string, string>? _newInstanceSlots;
        // In a second prune (PruneSpecialized), the initializers of the information facts reached, by their globals and as a set: each
        // reached with its global (ReachInformation), not as a data initializer; null in a first prune.
        Dictionary<string, string>? _informationOf;
        HashSet<string>? _informing;

        static Dictionary<string, T> Index<T>(ImmutableArray<T> items, Func<T, string> name)
        {
            var index = new Dictionary<string, T>(StringComparer.Ordinal);
            foreach (var item in items) index.TryAdd(name(item), item);
            return index;
        }

        public Module Run()
        {
            if (m.EntryPoint is { } entry) Reach(entry);
            if (m.UnhandledHandler is { } handler) Reach(handler);
            if (!reached.IsDefaultOrEmpty)
            {
                _informationOf = new(StringComparer.Ordinal);
                _informing = new(StringComparer.Ordinal);
                foreach (var (initializer, global) in reached)
                {
                    _informationOf.TryAdd(global, initializer);
                    _informing.Add(initializer);
                }
            }
            foreach (var initializer in m.DataInitializers.Concat(m.Initializers).Concat(m.FirstUseInitializers))
                if ((_informing is null || !_informing.Contains(initializer)) && (_externalInitializers is null || !_externalInitializers.Contains(initializer)))
                    Reach(initializer);
            // An interface whose objects count themselves: its retain and release are called wherever its references are (TO-DO-PAS "Native
            // Pascal: Interfaces"); its query, by the QueryInterface of the COM tables of the classes that implement it (InterfaceDef.Query).
            foreach (var i in m.Interfaces)
                foreach (var counting in (string?[])[i.Retain, i.Release, i.Query])
                    if (counting is not null) CallSlot(counting);
            // A COM interface's methods: Windows calls any of them through the tables of a made object's class that implements
            // it, which no call of the module shows (TO-DO-PAS "Platform: COM Tables of Self-Counting Classes").
            foreach (var i in m.Interfaces)
                if (i.ComId is not null)
                    foreach (var method in i.Methods) CallSlot(method);
            // What a DLL exports and runs at its unloading and its threads' starts and ends (TO-DO "Platform: DLLs Loaded by Any Program").
            foreach (var root in m.Exports.Select(e => e.Function).Concat(m.Finalizers)) Reach(root);
            if (m.LibraryNotification is { } notification) Reach(notification);
            // A root's Free and construction roles, which Free and New of its classes' objects call ("Across" slice 5, the draft's
            // section 7.2); System.Object's three are virtual functions, reached as their slots are. The Caught role is reached by a
            // catch of any object (Catch.AnyObject), which calls it. NewInstance and FreeInstance are virtual functions too, reached as
            // their slots are, by what calls them (the object model draft, section 6.5, "Pruning"): New, CopyOf and NewThrough (Scan),
            // the refusal of NewThrough (ApplyTables), and the language's own calls.
            foreach (var r in m.RootMethods)
                if (!RootRoles.IsVirtual(r.Role) && r.Role is not (RootRoles.Caught or RootRoles.NewInstance or RootRoles.FreeInstance)) Reach(r.Function);
            if (!roots.IsDefault) foreach (var root in roots) Reach(root);
            // A library's image: its clients box its enums, with the descriptor and tables they make, and call the enums' value methods
            // and implementations, which the library exports, whatever it names or calls itself (ValueTyped; TO-DO "Backend: Every
            // Enum's Box Tables at -O0 Once a Program Tests Against IComparable").
            if (everyEnum)
            {
                foreach (var v in m.ValueMethods) if (v.Type is EnumType) Reach(v.Function);
                foreach (var v in m.ValueInterfaces)
                    if (v.Type is EnumType)
                        foreach (var i in v.Implementations) Reach(i.Function);
            }
            foreach (var failure in m.Failures.Values)
            {
                Make(failure.Class);
                Reach(failure.Constructor);
                if (failure.Detailed is { } detailed) Reach(detailed);
                // A fault's constructor, which the image's conversion of a fault calls (access-violation-v1-draft.md, section 6.1).
                if (failure.FaultConstructor is { } fault) Reach(fault);
            }
            // The tables' rules depend on what is made and called; they run again until nothing more is reached.
            while (true)
            {
                while (_work.TryDequeue(out var f)) Scan(f);
                int before = _reached.Count;
                ApplyTables();
                if (_reached.Count == before && _work.Count == 0) break;
            }
            // The functions in their order: the reached ones whole (stubbed where exported by an imported DLL), the unreachable ones a table names as stubs, the rest dropped.
            var named = TableFunctions();
            var functions = ImmutableArray.CreateBuilder<Function>();
            foreach (var f in m.Functions)
                if (_reached.Contains(f.Name)) functions.Add(!f.IsAbstract && _importedFunctions is not null && _importedFunctions.Contains(f.Name) ? Stub(f) : f);
                else if (f.IsAbstract) functions.Add(f);
                else if (named.Contains(f.Name)) functions.Add(Stub(f));
            var informing = _informing;
            var filterInits = _externalInitializers is not null;
            // An implementation of an interface's static member that nothing calls goes with its entry: no table has it (TO-DO "Native C#: Generic Math").
            return m with
            {
                Functions = functions.ToImmutable(),
                // A whole-program function nothing reaches goes with its name ("Across" slice 3).
                WholeProgram = m.WholeProgram.IsEmpty ? m.WholeProgram : [.. m.WholeProgram.Where(_reached.Contains)],
                // A root method whose function went goes with it: a virtual one no slot of a made class has.
                RootMethods = m.RootMethods.IsEmpty ? m.RootMethods : [.. m.RootMethods.Where(r => _reached.Contains(r.Function) || named.Contains(r.Function))],
                Classes = [.. m.Classes.Select(c => c.Implementations.Any(Unreached) ? c with { Implementations = [.. c.Implementations.Where(i => !Unreached(i))] } : c)],
                Structs = [.. m.Structs.Select(s => s.Implementations.Any(Unreached) ? s with { Implementations = [.. s.Implementations.Where(i => !Unreached(i))] } : s)],
                ValueInterfaces = [.. m.ValueInterfaces.Select(v => v.Implementations.Any(Unreached) ? v with { Implementations = [.. v.Implementations.Where(i => !Unreached(i))] } : v)],
                Globals = KeptGlobals(),
                // In a second prune or against imported DLLs, initializers nothing reached go with their functions.
                DataInitializers = informing is null && !filterInits ? m.DataInitializers : [.. m.DataInitializers.Where(d => (informing is null || !informing.Contains(d) || _reached.Contains(d)) && (!filterInits || _reached.Contains(d)))],
                Initializers = !filterInits ? m.Initializers : [.. m.Initializers.Where(_reached.Contains)],
                FirstUseInitializers = !filterInits ? m.FirstUseInitializers : [.. m.FirstUseInitializers.Where(_reached.Contains)],
                // Cross-language exception unification metadata is consumed by NlibJoin before pruning; drop it so dropped functions are not left referenced.
                ExceptionModel = null,
                ExceptionHooks = null,
            };
        }

        /// <summary>In a second prune, the initializer of the information a fact reached at a global, reached with the global.</summary>
        void ReachInformation(string global)
        {
            if (_informationOf is not null && _informationOf.TryGetValue(global, out var initializer)) Reach(initializer);
        }

        /// <summary>Whether a global that is not generic names an initializer that nothing reached.</summary>
        bool UnreachedInitializer(Global g) => g.TypeParameters.IsEmpty && g.Initializer is { } initializer && !_reached.Contains(initializer);

        /// <summary>Whether a global is of constant bytes (Global.Data) that no reached function names.</summary>
        bool UnnamedData(Global g) => g.HasData && !_namedGlobals.Contains(g.Name);

        /// <summary>
        /// The module's globals but those of constant bytes that no kept function names (Documents/architecture/core-math-library-v1-draft.md,
        /// section 5.4): a program that never reaches a table carries none of its bytes, at -O0 too, where LLVM's passes that drop an
        /// unused global do not run. A global's initializer that nothing reached goes with its function: the information of a type
        /// that no fact asks for (generics' section 12.5), which the specialization pass then never lists. The module's own array
        /// where neither changes anything.
        /// </summary>
        ImmutableArray<Global> KeptGlobals()
        {
            var globals = m.Globals;
            var changed = false;
            foreach (var g in globals)
                if (UnnamedData(g) || UnreachedInitializer(g))
                {
                    changed = true;
                    break;
                }
            if (!changed) return globals;
            var kept = ImmutableArray.CreateBuilder<Global>(globals.Length);
            foreach (var g in globals)
                if (!UnnamedData(g)) kept.Add(UnreachedInitializer(g) ? g with { Initializer = null } : g);
            return kept.ToImmutable();
        }

        /// <summary>Whether a function is an interface's static member, which a static constrained call calls, never a table.</summary>
        bool IsStaticMember(string name) => _functions.TryGetValue(name, out var f) && f.Kind == FunctionKind.Static;

        bool Unreached(Implementation i) => !_reached.Contains(i.Function) && IsStaticMember(i.InterfaceMethod);

        void Reach(string name)
        {
            if (!_reached.Add(name)) return;
            if (!_functions.TryGetValue(name, out var f)) return;
            if (_importedFunctions is not null && _importedFunctions.Contains(name) && !f.ReturnsByRef)
            {
                Mention(f.Return);
                foreach (var p in f.Parameters) Mention(p.Type);
                return;
            }
            _work.Enqueue(f);
        }

        readonly Dictionary<string, string> _roots = new(StringComparer.Ordinal);

        /// <summary>A virtual function's root: the one at the bottom of its chain of overrides, whose slot it fills.</summary>
        string Root(string name)
        {
            if (_roots.TryGetValue(name, out var known)) return known;
            var root = name;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            while (_functions.TryGetValue(root, out var f) && f.Overrides is { } overridden && seen.Add(root)) root = overridden;
            return _roots[name] = root;
        }

        void CallSlot(string name) => _called.Add(Root(name));

        /// <summary>
        /// The override a class's NewInstance slot holds, which New and CopyOf of the class call (the object model draft, section 6.5):
        /// reached; nothing where the slot holds the root's own function or no root of the class names the role.
        /// </summary>
        void ReachNewInstance(string className)
        {
            if (m.RootMethods.IsEmpty) return;
            _newInstanceSlots ??= RootRoles.InSlots(m, RootRoles.NewInstance);
            if (_newInstanceSlots.TryGetValue(className, out var held) && !m.RootMethods.Any(r => r.Function == held && r.Role == RootRoles.NewInstance)) Reach(held);
        }

        /// <summary>Whether New or NewThrough runs the function through the class's slot: a Constructs function (the object model draft, section 4.2).</summary>
        bool IsConstructing(string name) => _functions.TryGetValue(name, out var f) && f.Kind == FunctionKind.Virtual && f.Constructs;

        void Make(string name)
        {
            if (!_made.Add(name)) return;
            Mention(name);
            if (_classes.TryGetValue(name, out var c))
                foreach (var field in c.Fields) Mention(field.Type);
        }

        void Mention(string name)
        {
            if (!_mentioned.Add(name)) return;
            if (_structs.TryGetValue(name, out var s))
            {
                foreach (var field in s.Fields) Mention(field.Type);
                if (s.Initializer is { } structInitializer) Reach(structInitializer);
                if (s.Finalizer is { } structFinalizer) Reach(structFinalizer);
                // Its value hooks, which ValueHook calls once the specialization pass knows the type (generics' section 12.3).
                if (s.ValueInitializer is { } valueInitializer) Reach(valueInitializer);
                if (s.Assigner is { } assigner) Reach(assigner);
                // The specialization pass, after pruning, calls these where a type argument's value is the struct (TO-DO "Native C#:
                // Rectangular Arrays as Values of Type Parameters").
                if (s.ObjectCast is { } objectCast) Reach(objectCast);
                if (s.ObjectTest is { } objectTest) Reach(objectTest);
            }
            else if (_classes.TryGetValue(name, out var c))
            {
                if (c.Initializer is { } classInitializer) Reach(classInitializer);
                if (c.Base is { } baseName) Mention(baseName);
                // Its type information, whose address its descriptor holds (Documents/architecture/object-model-v1-draft.md, 4.1).
                if (c.TypeInfo is { } typeInfo)
                {
                    if (_globals.TryGetValue(typeInfo, out var info) && info.Initializer is { } infoInitializer) Reach(infoInitializer);
                    ReachInformation(typeInfo);
                }
            }
        }

        void Mention(HType? type)
        {
            switch (type)
            {
                // The commonest type, which mentions nothing, first (as in Scan).
                case PrimitiveType: return;
                case ClassType c: Mention(c.Name); foreach (var a in c.TypeArguments) Mention(a); break;
                case ClassHandleType h: Mention(h.Class); foreach (var a in h.TypeArguments) Mention(a); break;
                case StructType s: Mention(s.Name); foreach (var a in s.TypeArguments) Mention(a); break;
                case InterfaceType i: foreach (var a in i.TypeArguments) Mention(a); break;
                case ArrayType a: Mention(a.Element); break;
                case NullableType n: Mention(n.Value); break;
                case PointerType p: Mention(p.Element); break;
                case FixedBufferType b: Mention(b.Element); break;
                case VectorType v: Mention(v.Element); break;
                case DelegateType d: foreach (var p in d.Parameters) Mention(p); Mention(d.Return); break;
                case DistinctType d: Mention(d.Underlying); foreach (var a in d.TypeArguments) Mention(a); break;
                // An enum where its identity matters: a box of it, a type test or an unbox, a type argument, an array's element (ValueTyped).
                case EnumType e: Mention(e.Name); break;
            }
        }

        // The type information's entries by their keys (TypeInfoEntry.Key), made when a fact first asks; and whether an open fact
        // has reached every entry's initializer.
        Dictionary<string, TypeInfoEntry>? _entries;
        bool _everyEntryAsked;

        /// <summary>Whether a reached fact asked an open type's information, which reached every entry's initializer (AskTypeInfo).</summary>
        public bool AskedOpenTypeInfo => _everyEntryAsked;

        /// <summary>
        /// A TypeFact of a type's information (generics' section 12.5; TO-DO-PAS "Platform: A Type Information Fact Keeps Only Its
        /// Matched Entry in Pruning"): a closed type's reaches the initializer of the global of the entry the specialization pass
        /// will take for it, as the pass matches it (Specializer's Match): the type's own entry, else the generic entry of its
        /// definition, an array's the arrays' entry, else the catch-all; an open type's, a template's of its type parameters, whose
        /// entry is known only once the pass closes it, reaches every entry's (AskedOpenTypeInfo). Match has one path more,
        /// Constructed's _origins for an instance's mangled name; it holds only the pass's own requests, none before specialization,
        /// so a closed fact of the neutral module takes the same entry here. The second prune (PruneSpecialized) meets no fact: the
        /// pass makes each a constant or its entry's global's address, drops the entries, and its result is refused if one is left
        /// (NCP0042), so that path is never needed here.
        /// </summary>
        void AskTypeInfo(HType type)
        {
            if (_everyEntryAsked || m.TypeInfos.IsEmpty) return;
            if (Open(type))
            {
                _everyEntryAsked = true;
                foreach (var e in m.TypeInfos) ReachEntry(e);
                return;
            }
            if (_entries is null)
            {
                _entries = new(StringComparer.Ordinal);
                foreach (var e in m.TypeInfos) _entries.TryAdd(e.Key, e);
            }
            if (_entries.TryGetValue(TypeInfoEntry.ExactKey(type), out var exact) && exact.TypeParameters.IsEmpty) ReachEntry(exact);
            else if (TypeInfoEntry.GenericKey(type) is { } key && _entries.TryGetValue(key, out var generic)) ReachEntry(generic);
            else if (_entries.TryGetValue(TypeInfoEntry.CatchAll, out var all)) ReachEntry(all);
        }

        /// <summary>An entry's global's initializer, which fills its information, reached (none for an entry without information).</summary>
        void ReachEntry(TypeInfoEntry e)
        {
            if (e.Global is { } name && _globals.TryGetValue(name, out var global) && global.Initializer is { } initializer) Reach(initializer);
        }

        /// <summary>Whether a type names a type parameter anywhere in it: a template's, which only the specialization pass closes.</summary>
        static bool Open(HType? type)
        {
            switch (type)
            {
                // The commonest type, which names none, first (as in Mention).
                case PrimitiveType: return false;
                case TypeParameterType: return true;
                case ClassType c: return Open(c.TypeArguments);
                case ClassHandleType h: return Open(h.TypeArguments);
                case StructType s: return Open(s.TypeArguments);
                case InterfaceType i: return Open(i.TypeArguments);
                case ArrayType a: return Open(a.Element);
                case NullableType n: return Open(n.Value);
                case PointerType p: return Open(p.Element);
                case FixedBufferType b: return Open(b.Element);
                case VectorType v: return Open(v.Element);
                case DelegateType d: return Open(d.Parameters) || Open(d.Return);
                case DistinctType d: return Open(d.Underlying) || Open(d.TypeArguments);
                default: return false;
            }
        }

        static bool Open(ImmutableArray<HType> types)
        {
            foreach (var t in types) if (Open(t)) return true;
            return false;
        }

        void Mention(ImmutableArray<HType> types)
        {
            foreach (var t in types) Mention(t);
        }

        /// <summary>A reached function: its signature's types, and its body's calls, makes, slots and types.</summary>
        void Scan(Function f)
        {
            foreach (var p in f.Parameters) Mention(p.Type);
            Mention(f.Return);
            foreach (var l in f.Locals) Mention(l.Type);
            if (f.Owner is { } owner) Mention(owner);
            Scan(f.Body);
        }

        void Scan(Stmt? s)
        {
            switch (s)
            {
                case Block b: foreach (var inner in b.Statements) Scan(inner); break;
                case ExprStmt e: Scan(e.Expression); break;
                case Assign a: Scan(a.Target); Scan(a.Value); break;
                case StoreUncounted su: Scan(su.Pointer); Scan(su.Value); break;
                case If i: Scan(i.Condition); Scan(i.Then); Scan(i.Else); break;
                case While w: Scan(w.Condition); Scan(w.Body); Scan(w.Step); break;
                case BreakableBlock bb: Scan(bb.Body); break;
                case Return r: Scan(r.Value); break;
                case BindRef br: Scan(br.Place); break;
                case Free fr: Scan(fr.Instance); break;
                // The destructors of the made classes' lineage, which ApplyTables reaches for any Free.
                case EndInstance ei: Scan(ei.Instance); break;
                case Release rl: Scan(rl.Value); break;
                case Throw t: Scan(t.Exception); break;
                case FailFast ff: Scan(ff.Message); break;
                case EnsureInitialized ei: Reach(ei.Initializer); Mention(ei.TypeArguments); break;
                case Try t:
                    Scan(t.Body);
                    foreach (var c in t.Catches)
                    {
                        Mention(c.ExceptionClass);
                        if (c.AnyObject && m.RootClass is { } root)
                            foreach (var r in m.RootMethods) if (r.Class == root && r.Role == RootRoles.Caught) Reach(r.Function);
                        Scan(c.Filter);
                        Scan(c.Body);
                    }
                    Scan(t.Finally);
                    break;
            }
        }

        // The commonest expressions, which mention nothing, here, the others by ScanNode, kept out of line: natively each was
        // tested against every case, each test a walk of the class's bases (TO-DO "Self-Hosting: Specialization and HNIR's Forms
        // Natively at Speed").
        void Scan(Expr? e)
        {
            if (e is null or LocalRef or ParamRef) return;
            ScanNode(e);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        void ScanNode(Expr e)
        {
            switch (e)
            {
                case Call c: Reach(c.Function); Mention(c.TypeArguments); Scan(c.Arguments); break;
                case VirtualCall vc: CallSlot(vc.Function); Mention(vc.TypeArguments); Scan(vc.Arguments); break;
                case ConstrainedCall cc:
                    CallSlot(cc.Function);
                    // On a type argument whose method is not virtual, the specialization pass calls the method itself.
                    if (_functions.TryGetValue(cc.Function, out var constrained) && constrained.Kind != FunctionKind.Virtual && !constrained.IsAbstract) Reach(cc.Function);
                    Mention(cc.Constrained);
                    Mention(cc.TypeArguments);
                    Scan(cc.Arguments);
                    break;
                case New n:
                    Make(n.Class);
                    Reach(n.Constructor);
                    // A Constructs function: the class's slot is called, which its override fills (the object model draft, section 4.2).
                    if (IsConstructing(n.Constructor)) CallSlot(n.Constructor);
                    // The override in the class's NewInstance slot, which New calls for its object; nothing where the slot holds the
                    // root's own function, which the backend does not call (the object model draft, section 6.5).
                    if (!n.InstanceOnly) ReachNewInstance(n.Class);
                    Mention(n.TypeArguments);
                    Scan(n.Arguments);
                    break;
                case CopyOf co: Make(co.Class); ReachNewInstance(co.Class); Mention(co.TypeArguments); Scan(co.Object); break;
                // A class's handle: its class side's functions are called through it, and NewThrough may make an object of it,
                // so it counts as made, whose overrides of called slots are reached (Documents/architecture/object-model-v1-draft.md,
                // section 4.2).
                case ClassHandle ch: Make(ch.Class); Mention(ch.TypeArguments); break;
                case ClassOf cof: Scan(cof.Instance); break;
                case NewThrough nt:
                    // Its constructor: a Constructs function through the new object's slot, which each made class's override fills, a
                    // constructor that is not virtual itself; and an object of any class a handle may name, a base of a made class too
                    // (Parent), made (ApplyTables).
                    if (IsConstructing(nt.Constructor)) CallSlot(nt.Constructor);
                    else Reach(nt.Constructor);
                    _madeThroughHandles = true;
                    // Without InstanceOnly, under a root that names NewInstance, its object is the slot's function's, called through the
                    // handle as a VirtualCall of it is: the root's own function and each made class's override reached (the object model
                    // draft, section 6.5). Of a constructor that is not virtual, a class's own constructors may refuse it (ApplyTables).
                    if (!nt.InstanceOnly)
                    {
                        foreach (var r in m.RootMethods) if (r.Role == RootRoles.NewInstance) CallSlot(r.Function);
                        if (!IsConstructing(nt.Constructor)) _refusedThroughHandles = true;
                    }
                    Scan(nt.Handle);
                    Scan(nt.Arguments);
                    break;
                case BeginInstance bi:
                    // An object of any class a handle may name begun, as NewThrough makes one, without a constructor (the object model
                    // draft, section 6.5): each made class's lineage made (ApplyTables).
                    _begunThroughHandles = true;
                    Scan(bi.Handle);
                    Scan(bi.Memory);
                    break;
                case ClassHandleCall hc:
                    // The descriptor's tables: the getters of delegated interfaces where interfaces are found, the message methods
                    // where messages are dispatched, of each made class and its bases (ApplyTables).
                    if (hc.Op is ClassHandleOp.GetInterface or ClassHandleOp.ClassGetInterface or ClassHandleOp.FirstComInterface) _findsInterfaces = true;
                    else if (hc.Op == ClassHandleOp.Dispatch) _dispatches = true;
                    Scan(hc.Arguments);
                    break;
                case NewOf no:
                    Mention(no.Type);
                    if (no.Type is ClassType made) MakeWithoutArguments(made.Name);
                    else if (no.Type is TypeParameterType) _madeOfParameter = true;
                    break;
                case MakeDelegate md:
                    // A virtual function bound to its target is resolved through the target's VMT, unless through base (Direct).
                    if (_functions.TryGetValue(md.Function, out var bound) && bound.Kind == FunctionKind.Virtual && md.Target is not null && !md.Direct) CallSlot(md.Function);
                    else Reach(md.Function);
                    Mention(md.Type);
                    Mention(md.TypeArguments);
                    Scan(md.Target);
                    break;
                case GlobalRef g:
                    _namedGlobals.Add(g.Name);
                    if (_globals.TryGetValue(g.Name, out var global))
                    {
                        Mention(global.Type);
                        if (global.Initializer is { } initializer) Reach(initializer);
                        // In a second prune, a resolved fact's global: the information its initializer fills (PruneSpecialized).
                        ReachInformation(g.Name);
                    }
                    Mention(g.TypeArguments);
                    break;
                case Const k: Mention(k.Type); break;
                case Default d: Mention(d.Type); break;
                case FieldRef fr: Mention(fr.Class); Scan(fr.Instance); break;
                case ArrayElement ae: Scan(ae.Array); Scan(ae.Index); break;
                case ArrayLength al: Scan(al.Array); break;
                case NewArray na: Mention(na.Element); Scan(na.Length); break;
                case ArrayIsUnique au: Scan(au.Array); break;
                case ResizeArray ra: Scan(ra.Array); Scan(ra.Length); break;
                case Invoke iv: Scan(iv.Delegate); Scan(iv.Arguments); break;
                case CombineDelegates cd: Scan(cd.Left); Scan(cd.Right); break;
                case DelegatesEqual de: Scan(de.Left); Scan(de.Right); break;
                case DelegateCode dc: Scan(dc.Delegate); break;
                case DelegateTarget dt: Scan(dt.Delegate); break;
                case DelegateOf dof: Mention(dof.Type); Scan(dof.Code); Scan(dof.Target); break;
                case RemoveDelegate rd: Scan(rd.Source); Scan(rd.Value); break;
                case Binary b: Scan(b.Left); Scan(b.Right); break;
                case Unary u: Scan(u.Operand); break;
                case Convert cv: Mention(cv.To); Scan(cv.Value); break;
                case IsInstance ii: Mention(ii.Class); Scan(ii.Value); break;
                case Conditional cd: Scan(cd.Condition); Scan(cd.Then); Scan(cd.Else); break;
                case Sequence sq: foreach (var s in sq.Statements) Scan(s); Scan(sq.Value); break;
                case ThrowExpression te: Mention(te.Type); Scan(te.Exception); break;
                case MakeNullable mn: Scan(mn.Value); break;
                case HasValue hv: Scan(hv.Nullable); break;
                case ValueOf vo: Scan(vo.Nullable); break;
                case StringLength sl: Scan(sl.String); break;
                case StringChar sc: Scan(sc.String); Scan(sc.Index); break;
                case StringOf so: Scan(so.Source); Scan(so.Start); Scan(so.Length); break;
                case UniqueString us: Scan(us.Place); if (us.Length is not null) Scan(us.Length); break;
                case Take tk: Scan(tk.Place); break;
                case RegionCall rc: Scan(rc.Arguments); break;
                case ElementTypeCall et: Scan(et.Arguments); break;
                case Retain r: Scan(r.Value); break;
                case TypeNameOf tn: Scan(tn.Instance); break;
                case TypeName tn: Mention(tn.Type); break;
                case Box bx: Mention(bx.Enum); Scan(bx.Value); break;
                case Unbox ub: Mention(ub.Type); Scan(ub.Object); break;
                case TypeTest tt: Mention(tt.Type); Scan(tt.Value); break;
                case IdentityHash ih: Scan(ih.Instance); break;
                case BitCast bc: Mention(bc.To); Scan(bc.Value); break;
                case SquareRoot sr: Scan(sr.Value); break;
                case FusedMultiplyAdd fma: Scan(fma.X); Scan(fma.Y); Scan(fma.Z); break;
                case MultiplyHigh mh: Scan(mh.Left); Scan(mh.Right); break;
                case LeadingZeroCount lz: Scan(lz.Value); break;
                case MakeVector mv: Mention(mv.Type); Scan(mv.Elements); break;
                case VectorElement ve: Scan(ve.Vector); Scan(ve.Index); break;
                case AddressOf ao: Scan(ao.Place); break;
                case Deref d: Scan(d.Pointer); break;
                case StackAlloc sa: Mention(sa.Element); Scan(sa.Count); break;
                case SizeOf so: Mention(so.Type); break;
                case FieldOffset fo: Mention(fo.Type); break;
                case ContainsReferences cr: Mention(cr.Type); break;
                case IsValueType iv: Mention(iv.Type); break;
                case Atomic at: Scan(at.Place); Scan(at.Value); Scan(at.Comparand); break;
                case FunctionAddress fa: Reach(fa.Function); Mention(fa.TypeArguments); break;
                case FunctionCode fc: Reach(fc.Function); Mention(fc.TypeArguments); break;
                // The generics' neutral forms (section 12): a hook's place and source; a fact's type, and for a type's information
                // the initializer of the global of the entry it takes, or every entry's for an open type.
                case ValueHook vh: Scan(vh.Place); Scan(vh.Source); break;
                case TypeFact tf:
                    Mention(tf.Type);
                    if (tf.Kind == TypeFactKind.TypeInfo) AskTypeInfo(tf.Type);
                    break;
            }
        }

        void Scan(ImmutableArray<Expr> expressions)
        {
            foreach (var e in expressions) Scan(e);
        }

        // Each class's constructors without arguments, in the module's order, found once: `new T()` of a type argument makes
        // every mentioned class at each application of the tables (TO-DO "Self-Hosting: Specialization and HNIR's Forms
        // Natively at Speed").
        Dictionary<string, List<string>>? _constructorsWithoutArguments;

        /// <summary>A class made with its constructor without arguments (`new T()` of a type argument).</summary>
        void MakeWithoutArguments(string name)
        {
            Make(name);
            if (_constructorsWithoutArguments is null)
            {
                _constructorsWithoutArguments = new(StringComparer.Ordinal);
                foreach (var f in m.Functions)
                    if (f.Kind == FunctionKind.Constructor && f.Owner is { } owner && f.Parameters.Length == 1)
                    {
                        if (!_constructorsWithoutArguments.TryGetValue(owner, out var constructors)) _constructorsWithoutArguments[owner] = constructors = [];
                        constructors.Add(f.Name);
                    }
            }
            if (_constructorsWithoutArguments.TryGetValue(name, out var found))
                foreach (var constructor in found) Reach(constructor);
        }

        /// <summary>
        /// The tables' functions that what is made and called reaches: each made class's overrides and implementations of
        /// called slots, and its and its bases' destructors; each mentioned struct's implementations of called slots, and each
        /// mentioned class's of called static members (TO-DO "Native C#: Generic Math"); the value methods
        /// and the primitive types', mentioned enums' and arrays' implementations of called slots (ValueTyped); and for `new T()` of a type argument, each
        /// mentioned class's constructor without arguments.
        /// </summary>
        void ApplyTables()
        {
            // Reaching a function changes neither what is made nor what is called until it is scanned.
            var lineage = Lineage();
            // A library's image exports its descriptors, tables (everyTable) and functions to unknown clients: any virtual
            // override or interface implementation of a made class or mentioned generic class (and its bases), or of a mentioned
            // struct or array interface, may be called by a client even when the library itself never calls that slot, and must
            // never be exported as a pruned FailFast stub.
            var libraryLineage = everyEnum ? LibraryLineage(lineage) : lineage;
            // A handle NewThrough or BeginInstance is given may name a base of a made class (Parent): each is made too, before the tables
            // below. NewThrough's constructor that is not virtual may run as one of a class's own constructors instead (ClassDef.OwnConstructors).
            if (_madeThroughHandles || _begunThroughHandles)
                foreach (var name in lineage)
                {
                    Make(name);
                    if (_madeThroughHandles && _classes.TryGetValue(name, out var owned) && owned.OwnConstructors is { } own)
                    {
                        foreach (var k in own.Constructors) Reach(k);
                        // Its refusal frees the object, which the root's NewInstance made, through the root's FreeInstance (the object
                        // model draft, section 6.5): the slot called.
                        if (_refusedThroughHandles) foreach (var r in m.RootMethods) if (r.Role == RootRoles.FreeInstance) CallSlot(r.Function);
                    }
                }
            foreach (var f in m.Functions)
                if (f.Kind == FunctionKind.Virtual && !f.IsAbstract && f.Owner is { } owner && !_reached.Contains(f.Name)
                    && ((everyEnum && libraryLineage.Contains(owner))
                        || ((_called.Contains(Root(f.Name)) || (f.Overrides is not null && ExternalSlotCompiledHere(f.Name, f.Name)))
                            && lineage.Contains(owner))))
                    Reach(f.Name);
                // Free runs the destructors of the object's class and its bases, derived to base.
                else if (f.Kind == FunctionKind.Destructor && f.Owner is { } destroyed && !_reached.Contains(f.Name) && libraryLineage.Contains(destroyed))
                    Reach(f.Name);
            foreach (var name in (everyEnum ? libraryLineage : _made).ToList())
                if (_classes.TryGetValue(name, out var c))
                    foreach (var i in c.Implementations)
                        if (everyEnum || _called.Contains(Root(i.InterfaceMethod)) || ExternalSlotCompiledHere(i.Function, i.InterfaceMethod))
                            Implement(i.Function);
            foreach (var name in _mentioned.ToList())
                if (_structs.TryGetValue(name, out var s))
                {
                    foreach (var i in s.Implementations)
                        if (everyEnum || _called.Contains(Root(i.InterfaceMethod)) || ExternalSlotCompiledHere(i.Function, i.InterfaceMethod))
                            Reach(i.Function);
                }
                // A class's implementation of an interface's static member, which needs no object of it, once a type
                // names the class (TO-DO "Native C#: Generic Math").
                else if (_classes.TryGetValue(name, out var named))
                    foreach (var i in named.Implementations)
                        if ((everyEnum || _called.Contains(i.InterfaceMethod)) && _functions.TryGetValue(i.InterfaceMethod, out var member) && member.Kind == FunctionKind.Static)
                            Reach(i.Function);
            foreach (var v in m.ValueMethods)
                if ((_called.Contains(Root(v.Method)) || ExternalSlotCompiledHere(v.Function, v.Method)) && ValueTyped(v.Type)) Reach(v.Function);
            foreach (var v in m.ValueInterfaces)
                if (ValueTyped(v.Type))
                    foreach (var i in v.Implementations)
                        if (_called.Contains(Root(i.InterfaceMethod)) || ExternalSlotCompiledHere(i.Function, i.InterfaceMethod)) Reach(i.Function);
            foreach (var a in m.ArrayInterfaces)
                foreach (var i in a.Implementations)
                    if (everyEnum || _called.Contains(Root(i.InterfaceMethod)) || ExternalSlotCompiledHere(i.Function, i.InterfaceMethod)) Reach(i.Function);
            if (_madeOfParameter)
                foreach (var name in _mentioned.Where(_classes.ContainsKey).ToList()) MakeWithoutArguments(name);
            // A class's descriptor finds a delegated interface by its getter, a message by its method, its bases' too.
            if (_findsInterfaces || _dispatches)
                foreach (var name in lineage)
                    if (_classes.TryGetValue(name, out var described))
                    {
                        if (_findsInterfaces) foreach (var d in described.Delegations) Reach(d.Getter);
                        if (_dispatches) foreach (var message in described.Messages) Implement(message.Function);
                    }
        }

        /// <summary>
        /// Whether a function is compiled into this client image (rather than exported by an imported DLL) and overrides or
        /// implements an imported dynamic slot: external or dynamically loaded DLLs may call it through the imported vtable
        /// or interface map even when this image never calls the slot itself. Covers both the client's own functions and
        /// generic templates or specializations compiled into the client from imported libraries (such as List&lt;T&gt;).
        /// </summary>
        bool ExternalSlotCompiledHere(string function, string slot) =>
            _ownFunctions is not null
            && (_ownFunctions.Contains(function) || (_importedFunctions is not null && !_importedFunctions.Contains(function)))
            && !_ownFunctions.Contains(Root(slot))
            && !IsStaticMember(slot);

        /// <summary>For a library's image: <paramref name="lineage"/> plus every mentioned generic class and its bases.</summary>
        HashSet<string> LibraryLineage(HashSet<string> lineage)
        {
            var result = new HashSet<string>(lineage, StringComparer.Ordinal);
            foreach (var name in _mentioned)
                if (_classes.TryGetValue(name, out var cls) && !cls.TypeParameters.IsEmpty)
                    for (var c = name; c is not null && result.Add(c); c = _classes.TryGetValue(c, out var def) ? def.Base : null) { }
            return result;
        }

        /// <summary>
        /// Whether a value method's or a value interface's type may have values that reach its table: a primitive's, a string's or
        /// decimal's always; an enum's only once a type names it (Mention: a box of it, a type test or an unbox, a type argument,
        /// an array's element), as a struct's implementations are reached only once a type names the struct (TO-DO "Backend: Every
        /// Enum's Box Tables at -O0 Once a Program Tests Against IComparable"). An enum nothing names has no boxes; its
        /// implementations, reached for every enum of the module once their slot is called anywhere, would make the descriptor of
        /// its boxes, which they test against, and that descriptor's interface maps and VMT hold them, which -O0 keeps whole. A
        /// library's image keeps every enum's (everyEnum, Run): its clients box its enums and call its functions.
        /// </summary>
        bool ValueTyped(HType type) => type is not EnumType e || _mentioned.Contains(e.Name);

        /// <summary>
        /// A class's implementation of an interface's method that is reached: a virtual one (a base's, which an override
        /// may fill) is called through the object's VMT, so its slot is called.
        /// </summary>
        void Implement(string function)
        {
            Reach(function);
            if (_functions.TryGetValue(function, out var f) && f.Kind == FunctionKind.Virtual) CallSlot(function);
        }

        /// <summary>
        /// The made classes and their bases: the classes one of whose objects is made, of the class or derived from it. A set
        /// of them, instead of each made class's bases walked for each function (TO-DO "Self-Hosting: Specialization and
        /// HNIR's Forms Natively at Speed").
        /// </summary>
        HashSet<string> Lineage()
        {
            var lineage = new HashSet<string>(StringComparer.Ordinal);
            // A class already in the set has its bases there too.
            foreach (var name in _made)
                for (var c = name; c is not null && lineage.Add(c); c = _classes.TryGetValue(c, out var def) ? def.Base : null) { }
            return lineage;
        }

        /// <summary>The functions a table or another function's declaration names: overrides, implementations, value methods; and
        /// the finalizer, object cast and object test a struct names, which the struct, kept whether or not anything names it,
        /// must find (NCP0031, NCP0033) where nothing reaches them (TO-DO "Native C#: The Compiler's Gap Report Refuses ArrayND's
        /// Object Cast (NCP0033)").</summary>
        HashSet<string> TableFunctions()
        {
            var named = new HashSet<string>(StringComparer.Ordinal);
            foreach (var f in m.Functions)
            {
                if (f.Kind == FunctionKind.Virtual) named.Add(f.Name);
                if (f.Overrides is { } overridden) named.Add(overridden);
            }
            foreach (var c in m.Classes)
            {
                foreach (var i in c.Implementations) if (!IsStaticMember(i.InterfaceMethod)) named.Add(i.Function);
                // The descriptor's message and interface tables (NCP0039).
                foreach (var message in c.Messages) named.Add(message.Function);
                foreach (var d in c.Delegations) named.Add(d.Getter);
                // The descriptor's table of the constructors a handle makes the class's objects by (the draft's section 4.5).
                if (c.OwnConstructors is { } own) foreach (var k in own.Constructors) named.Add(k);
            }
            foreach (var s in m.Structs)
            {
                foreach (var i in s.Implementations) if (!IsStaticMember(i.InterfaceMethod)) named.Add(i.Function);
                foreach (var function in new[] { s.Finalizer, s.ValueInitializer, s.Assigner, s.ObjectCast, s.ObjectTest }) if (function is not null) named.Add(function);
            }
            foreach (var v in m.ValueMethods) named.Add(v.Function);
            foreach (var v in m.ValueInterfaces) foreach (var i in v.Implementations) if (!IsStaticMember(i.InterfaceMethod)) named.Add(i.Function);
            foreach (var a in m.ArrayInterfaces) foreach (var i in a.Implementations) named.Add(i.Function);
            return named;
        }

        /// <summary>An unreachable function a table names: its signature, and a body that fails fast, which nothing calls, naming
        /// it where the module has strings (a module without them would fail NCP0002).</summary>
        Function Stub(Function f)
        {
            if (f.ReturnsByRef) return f;
            var message = m.Capabilities.Contains(Capabilities.Strings) ? new Const("A function pruned as unreachable was called: " + f.Name, HType.String) : null;
            var failure = new FailFast(message);
            Stmt[] body = f.Return is VoidType ? [failure] : [failure, new Return(new Default(f.Return))];
            return f with { Locals = [], Body = new Block([.. body]) };
        }
    }
}
