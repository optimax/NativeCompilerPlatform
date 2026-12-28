// What evaluating code may write of counted slots, for the lifetime lowering's borrowed references (TO-DO "Native C#: A
// Borrowed Reference Neither Retained Nor Released"; the LNIR implementation.md, "Borrowed arguments"). A counted value read
// where it is, without a retain (a field's, a global's, an element's, a variable's), stays alive while it is in use only if
// nothing then writes the slot it was read from, or a slot that holds what it was read from: a store that releases the old
// value, a Free of the object that holds it, a store through a reference passed to a call. Only writes of counted values can
// release anything, so only those count. Each function of the module is summarized once (Summaries: the slots it may write,
// itself and through what it calls), and the lowering asks of each read whether what is evaluated while it is in use may
// write what it depends on (Touches).
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCompiler.Lnir;

/// <summary>
/// What evaluating something may write of counted slots: the fields, globals and kinds of array elements it names (Slots, as
/// SlotKeys numbers them), the variables of the function being lowered (Variables), the by-reference parameters of the function
/// summarized that it writes a counted part of (Through) or whose address it lets go (Escapes: kept, bound to a reference that
/// outlives it, or returned; a write through that address later is a store through a pointer or a reference, anything where it is
/// made), a bit per parameter, the 64th standing for the rest; or anything at all (Any: a call it cannot see, a store through a
/// pointer). Unwinds: a finally block in its extent reads a parameter, which a filter further up the stack may have released before
/// that block runs, after an exception was thrown.
/// </summary>
sealed class Writes
{
    /// <summary>More slots than this is taken as anything, so that summaries stay small.</summary>
    const int Most = 1024;

    public bool Any;
    public bool Unwinds;
    public ulong Through;
    public ulong Escapes;
    public HashSet<int>? Slots;
    public HashSet<string>? Variables;

    public static ulong Bit(int parameter) => 1UL << Math.Min(parameter, 63);

    public void Slot(int key)
    {
        if (Any) return;
        Slots ??= [];
        Slots.Add(key);
        if (Slots.Count > Most) Everything();
    }

    public void Variable(string name)
    {
        Variables ??= new(StringComparer.Ordinal);
        Variables.Add(name);
    }

    /// <summary>Anything: every slot, and through every by-reference parameter. What escapes is still known (Escapes).</summary>
    public void Everything()
    {
        Any = true;
        Through = ulong.MaxValue;
        Slots = null;
    }

    /// <summary>What another may write, but its parameters (Through, Escapes), which a call maps onto its arguments (Borrowing.Merge).</summary>
    public void Add(Writes other)
    {
        if (other.Any) Everything();
        Unwinds |= other.Unwinds;
        if (other.Slots is { } slots && !Any) foreach (var key in slots) Slot(key);
        if (other.Variables is { } variables) foreach (var name in variables) Variable(name);
    }

    public int Size => (Any ? 1 : 0) + (Unwinds ? 1 : 0) + (Slots?.Count ?? 0) + (Variables?.Count ?? 0)
        + System.Numerics.BitOperations.PopCount(Through) + System.Numerics.BitOperations.PopCount(Escapes);
}

/// <summary>
/// What a read without a retain depends on: the slots whose write could release it (its own, the array's it is an element of,
/// the struct's it is a field of), and the variables it is or is a field of.
/// </summary>
sealed class Depends
{
    public readonly List<int> Slots = [];
    public readonly List<string> Variables = [];
}

/// <summary>What a write through a by-reference argument's place reaches: a slot, a variable (the root of a struct's fields), or anything.</summary>
readonly record struct Reach(int Slot, string? Variable, bool Any)
{
    public static readonly Reach Nothing = new(-1, null, false);
    public static readonly Reach Anything = new(-1, null, true);
}

/// <summary>
/// The numbers of the counted slots a write may reach: a field by the type that declares it, a global, and the elements of
/// arrays of a type (one number for all references, which covariance lets one array type stand for another).
/// </summary>
sealed class SlotKeys(ModuleContext module)
{
    readonly Dictionary<(string, string), (int Key, HType Type)> _fields = [];
    readonly Dictionary<string, int> _globals = new(StringComparer.Ordinal);
    readonly Dictionary<HType, int> _elements = [];
    readonly Dictionary<string, List<int>> _structParts = new(StringComparer.Ordinal);
    int _next = 1;
    const int References = 0;

    /// <summary>The field's number and type, by the class or struct that declares it.</summary>
    public (int Key, HType Type) Field(string owner, string field)
    {
        if (_fields.TryGetValue((owner, field), out var known)) return known;
        var declaring = owner;
        if (!module.Structs.ContainsKey(owner))
            for (string? c = owner; c is not null && module.Classes.TryGetValue(c, out var definition); c = definition.Base)
                if (Declares(definition.Fields, field)) { declaring = c; break; }
        var found = declaring == owner ? (_next++, module.FieldType(owner, field)) : Field(declaring, field);
        _fields[(owner, field)] = found;
        return found;
    }

    static bool Declares(ImmutableArray<Field> fields, string name)
    {
        foreach (var f in fields) if (f.Name == name) return true;
        return false;
    }

    public int Global(string name)
    {
        if (!_globals.TryGetValue(name, out var key)) _globals[name] = key = _next++;
        return key;
    }

    public int Element(HType element)
    {
        if (element is not (StructType or NullableType or VectorType or PrimitiveType or EnumType or PointerType)) return References;
        if (!_elements.TryGetValue(element, out var key)) _elements[element] = key = _next++;
        return key;
    }

    /// <summary>The counted fields of a struct, its structs' too: a write of one releases part of a copy of the struct read without a retain.</summary>
    public List<int> StructParts(HType type)
    {
        var name = type switch { StructType s => s.Name, NullableType { Value: StructType v } => v.Name, _ => null };
        if (name is null || !module.Structs.TryGetValue(name, out var definition)) return [];
        if (_structParts.TryGetValue(name, out var known)) return known;
        var parts = new List<int>();
        _structParts[name] = parts;
        foreach (var f in definition.Fields)
            if (module.IsCounted(f.Type))
            {
                parts.Add(Field(name, f.Name).Key);
                parts.AddRange(StructParts(f.Type));
            }
        return parts;
    }
}

/// <summary>
/// The variables of a function as the walk of its writes needs them: their types, which are by reference, the parameters' places,
/// and the places its references are bound to (BindRef).
/// </summary>
sealed class Scope
{
    public readonly Function Function;
    public readonly Typing Typing;
    readonly Dictionary<string, int> _parameters = new(StringComparer.Ordinal);
    readonly HashSet<string> _byRef = new(StringComparer.Ordinal);
    Dictionary<string, List<Expr>>? _bindings;

    public Scope(Function function, Typing typing)
    {
        Function = function;
        Typing = typing;
        for (int i = 0; i < function.Parameters.Length; i++)
        {
            _parameters[function.Parameters[i].Name] = i;
            if (function.Parameters[i].ByRef) _byRef.Add(function.Parameters[i].Name);
        }
        if (HasResultPlace(function))
        {
            _parameters[ResultVariable] = function.Parameters.Length;
            _byRef.Add(ResultVariable);
        }
        var references = false;
        foreach (var l in function.Locals)
            if (l.ByRef)
            {
                _byRef.Add(l.Name);
                references = true;
            }
        if (references) _bindings = Bindings(function.Body);
    }

    public bool IsByRef(string name) => _byRef.Contains(name);

    /// <summary>
    /// The variable a function's ResultPlace is (the lifetime draft's section 9): a by-reference parameter after its others, whose place
    /// is the storage its caller gives (GivenCall), so that what it writes there and lets go its callers map onto that storage as they
    /// map a by-reference argument's place. Its name is no HNIR name a frontend makes, as it has a space.
    /// </summary>
    public const string ResultVariable = "result place";

    /// <summary>Whether a function may name ResultPlace: its result is neither void nor a reference.</summary>
    public static bool HasResultPlace(Function function) => !function.ReturnsByRef && function.Return is not VoidType;

    /// <summary>The index of a parameter, or -1 for a local.</summary>
    public int Parameter(string name) => _parameters.TryGetValue(name, out var index) ? index : -1;

    /// <summary>The places a reference is bound to.</summary>
    public List<Expr>? BoundTo(string reference) => _bindings is { } bindings && bindings.TryGetValue(reference, out var places) ? places : null;

    static Dictionary<string, List<Expr>> Bindings(Block body)
    {
        var bindings = new Dictionary<string, List<Expr>>(StringComparer.Ordinal);
        var stack = new List<object> { body };
        var children = new List<object>();
        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            if (node is BindRef b)
            {
                if (!bindings.TryGetValue(b.Local, out var places)) bindings[b.Local] = places = [];
                places.Add(b.Place);
            }
            children.Clear();
            Nodes.AddChildren(node, children);
            stack.AddRange(children);
        }
        return bindings;
    }
}

/// <summary>
/// The module's functions summarized by what they may write (Writes), themselves and through the functions they call, for the
/// lifetime lowering's reads without a retain. A call is summarized by its callee's summary; a virtual call by the union of every
/// function it may dispatch to (in a program, whose module is the whole program; in a library, whose classes others may derive
/// from, as anything); a call of a delegate or a COM interface's method as anything; an import by what native code may call back
/// (Native), or, where it never calls back (Function.NeverCallsBack), as writing only through what it is given. Besides its code,
/// a function may run code the platform runs for it: where it releases a value whose end may run code, a counted class's
/// destructor, a struct's finalizer or a self-counting interface's release (Implicit); where it catches, a failure's constructor,
/// which ran before its clause, and the destruction of the exception as the clause ends (Caught).
/// </summary>
sealed class Borrowing
{
    sealed class Node
    {
        public readonly Writes Writes = new();
        public List<(int Callee, Reach[]? ByRef)>? Sites;
        // The function's by-reference parameters by index, null for one by value: what its callees write through them it writes through.
        public string?[]? ByRefParameters;
        // A virtual call's node, whose sites are the functions it dispatches to with its own arguments: what they write through their
        // parameters, or let escape, it does.
        public bool Dispatches;
    }

    readonly ModuleContext _module;
    readonly bool _closed;
    bool _solved;
    public readonly SlotKeys Keys;
    /// <summary>
    /// The functions a body names other than as a direct call's callee: virtually or constrained called, made a delegate of, their
    /// addresses or code taken. Their callers are not all known, so none hands them an argument over (HandedOver).
    /// </summary>
    public readonly HashSet<string> Indirect = new(StringComparer.Ordinal);
    readonly List<Node> _nodes = [];
    readonly Dictionary<string, int> _functionNodes = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _virtualNodes = new(StringComparer.Ordinal);
    readonly Dictionary<(string, int), int> _originNodes = [];
    readonly Dictionary<string, int> _freeNodes = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _instanceFreeNodes = new(StringComparer.Ordinal);
    readonly Dictionary<string, List<string>> _overriders = new(StringComparer.Ordinal);
    /// <summary>The classes' own constructors a handle makes their objects by (ClassDef.OwnConstructors), which NewThrough of a constructor that is not virtual may run.</summary>
    readonly List<string> _ownConstructors = [];
    readonly Dictionary<string, List<string>> _implementations = new(StringComparer.Ordinal);
    readonly Dictionary<string, List<string>> _derived = new(StringComparer.Ordinal);
    readonly Dictionary<string, List<InterfaceDef>> _constructions = new(StringComparer.Ordinal);
    readonly Dictionary<string, string> _destructors = new(StringComparer.Ordinal);
    readonly Dictionary<HType, bool> _runsCode = [];
    readonly Dictionary<string, int> _constructionNodes = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _fieldsBegunNodes = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _derivedFieldsBegunNodes = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _makingNodes = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _derivedMakingNodes = new(StringComparer.Ordinal);
    // The function each class's NewInstance slot holds, where a root names the role (RootRoles.InSlots), made when first asked.
    Dictionary<string, string>? _newInstanceSlots;
    readonly Module _whole;
    const int Unknown = 0, Implicit = 1, Caught = 2, Native = 3, NeverCallsBack = 4;

    public Borrowing(ModuleContext module, Module whole)
    {
        _module = module;
        _whole = whole;
        // A program's module is the whole program: every class whose functions a virtual call may reach is in it. A library's
        // classes may be derived from and its interfaces implemented by the programs that use it.
        _closed = whole.EntryPoint is not null;
        Keys = new SlotKeys(module);
        foreach (var f in whole.Functions)
        {
            if (f.Overrides is { } overridden) Listed(_overriders, overridden).Add(f.Name);
            if (f.Kind == FunctionKind.Destructor && f.Owner is { } owner) _destructors[owner] = f.Name;
        }
        foreach (var c in whole.Classes)
        {
            if (c.Base is { } b) Listed(_derived, b).Add(c.Name);
            foreach (var i in c.Implementations) Listed(_implementations, i.InterfaceMethod).Add(i.Function);
            if (c.OwnConstructors is { } own) _ownConstructors.AddRange(own.Constructors);
        }
        foreach (var s in whole.Structs) foreach (var i in s.Implementations) Listed(_implementations, i.InterfaceMethod).Add(i.Function);
        foreach (var a in whole.ArrayInterfaces) foreach (var i in a.Implementations) Listed(_implementations, i.InterfaceMethod).Add(i.Function);
        foreach (var v in whole.ValueInterfaces) foreach (var i in v.Implementations) Listed(_implementations, i.InterfaceMethod).Add(i.Function);
        foreach (var v in whole.ValueMethods) Listed(_implementations, v.Method).Add(v.Function);
        foreach (var i in whole.Interfaces) if (i.Origin is { } origin) Listed(_constructions, origin).Add(i);

        _nodes.Add(new Node());
        _nodes[Unknown].Writes.Everything();
        _nodes[Unknown].Writes.Escapes = ulong.MaxValue;
        _nodes.Add(new Node());
        _nodes.Add(new Node());
        // Native code writes no counted slot (it neither retains nor releases), but through what it is given, and may keep any address.
        // An import that never calls back (Function.NeverCallsBack) writes that alone; any other may run what native code may call
        // back while it runs (its sites, below).
        _nodes.Add(new Node());
        _nodes[Native].Writes.Through = ulong.MaxValue;
        _nodes[Native].Writes.Escapes = ulong.MaxValue;
        _nodes.Add(new Node());
        _nodes[NeverCallsBack].Writes.Through = ulong.MaxValue;
        _nodes[NeverCallsBack].Writes.Escapes = ulong.MaxValue;
        foreach (var f in whole.Functions) if (HasBody(f)) { _functionNodes[f.Name] = _nodes.Count; _nodes.Add(new Node()); }
        // What RunFinalizers runs ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.2): the program's
        // finalizers, each a call; in a library, whose program has others, anything.
        FinalizersNode = _nodes.Count;
        _nodes.Add(new Node());
        if (_closed) foreach (var name in whole.Finalizers) Site(_nodes[FinalizersNode], FunctionNode(name), null);
        else Site(_nodes[FinalizersNode], Unknown, null);

        // What the platform runs where a value's last reference goes: a counted class's destructor, a struct's finalizer where an array
        // or a box of it ends, the release of a self-counting interface's object.
        var implicitSites = new List<string>();
        foreach (var c in whole.Classes) if (c.Counted && _destructors.TryGetValue(c.Name, out var destructor)) implicitSites.Add(destructor);
        foreach (var s in whole.Structs) if (s.Finalizer is { } finalizer) implicitSites.Add(finalizer);
        foreach (var i in whole.Interfaces) if (i.Release is { } release && _implementations.TryGetValue(release, out var releases)) implicitSites.AddRange(releases);
        foreach (var name in implicitSites) Site(_nodes[Implicit], FunctionNode(name), null);
        // What runs before a clause that catches goes on: the constructor of a failure an operation raised, and the free of the
        // exception as a clause ends, a filter's or a finally's own replaced, of the classes caught or failed. Code that does not catch
        // goes no further after a failure, its finally blocks aside (Writes.Unwinds).
        foreach (var failure in whole.Failures.Values)
        {
            Site(_nodes[Caught], FunctionNode(failure.Constructor), null);
            if (failure.Detailed is { } detailed) Site(_nodes[Caught], FunctionNode(detailed), null);
            // A fault's constructor, which the image's conversion of a fault runs (access-violation-v1-draft.md, section 6.1).
            if (failure.FaultConstructor is { } fault) Site(_nodes[Caught], FunctionNode(fault), null);
        }
        // The root's Caught role, which a catch of any object runs before its body (Catch.AnyObject), where the program has it: the
        // pruning keeps it only where such a catch calls it.
        if (whole.RootClass is { } root && RootRoles.Of(whole, _module.Classes, root, RootRoles.Caught) is { } caughtRole
            && _functionNodes.ContainsKey(caughtRole))
            Site(_nodes[Caught], FunctionNode(caughtRole), null);

        var exceptionClasses = new HashSet<string>(StringComparer.Ordinal);
        foreach (var failure in whole.Failures.Values) exceptionClasses.Add(failure.Class);
        var addressed = new HashSet<string>(StringComparer.Ordinal);
        var delegateCode = false;
        foreach (var f in whole.Functions)
        {
            if (!HasBody(f)) continue;
            var node = _nodes[_functionNodes[f.Name]];
            var scope = new Scope(f, new Typing(module, VariablesOf(f), f.Return));
            var walk = new WriteWalk(this, scope, node.Writes, (callee, byRef) => Site(node, callee, byRef));
            walk.Walk(f.Body);
            if (walk.Caught.Count > 0) Site(node, Caught, null);
            foreach (var caught in walk.Caught) exceptionClasses.Add(caught);
            var releasing = walk.Releases;
            if (!releasing) foreach (var v in f.Locals) if (RunsCode(v.Type)) { releasing = true; break; }
            if (!releasing) foreach (var p in f.Parameters) if (RunsCode(p.Type)) { releasing = true; break; }
            if (releasing && _nodes[Implicit].Sites is not null) Site(node, Implicit, null);
            if (walk.Addressed is { } taken) addressed.UnionWith(taken);
            delegateCode |= walk.DelegateCode;
            // Its ResultPlace's variable after them (Scope.ResultVariable), which a call given its storage writes through as through them.
            node.ByRefParameters = new string?[f.Parameters.Length + (Scope.HasResultPlace(f) ? 1 : 0)];
            for (int i = 0; i < f.Parameters.Length; i++) node.ByRefParameters[i] = f.Parameters[i].ByRef ? f.Parameters[i].Name : null;
            if (Scope.HasResultPlace(f)) node.ByRefParameters[f.Parameters.Length] = Scope.ResultVariable;
            Settle(node, scope);
        }
        foreach (var c in exceptionClasses) Site(_nodes[Caught], FreeNode(c), null);
        // Native code may call back, while a call of an import runs (but one that never calls back), the functions whose addresses the
        // program gives it (thread starts and callbacks, Language Reference 13.2), the methods of a COM interface's implementations, the
        // implementations of an interface's query, which COM tables' QueryInterface calls (InterfaceDef.Query), and a delegate's code.
        foreach (var name in addressed) Site(_nodes[Native], FunctionNode(name), null);
        foreach (var i in whole.Interfaces)
        {
            if (i.ComId is not null)
                foreach (var m in i.Methods)
                    if (_implementations.TryGetValue(m, out var implementations)) foreach (var f in implementations) Site(_nodes[Native], Dispatched(f), null);
            if (i.Query is { } query && _implementations.TryGetValue(query, out var queries)) foreach (var f in queries) Site(_nodes[Native], Dispatched(f), null);
        }
        if (delegateCode) Site(_nodes[Native], Unknown, null);
        Solve();
        _solved = true;
    }

    /// <summary>
    /// Whether the end of a value of a type may run code: a counted value's, but a string's and an array's of values that hold no
    /// references, whose free only frees.
    /// </summary>
    public bool RunsCode(HType type)
    {
        if (type is StringType or PrimitiveType or EnumType or PointerType or VoidType) return false;
        if (_runsCode.TryGetValue(type, out var known)) return known;
        var runs = _module.IsCounted(type) && type is not ArrayType { Value: StringType or PrimitiveType or EnumType or PointerType };
        _runsCode[type] = runs;
        return runs;
    }

    static List<string> Listed(Dictionary<string, List<string>> map, string key)
    {
        if (!map.TryGetValue(key, out var list)) map[key] = list = [];
        return list;
    }

    static List<InterfaceDef> Listed(Dictionary<string, List<InterfaceDef>> map, string key)
    {
        if (!map.TryGetValue(key, out var list)) map[key] = list = [];
        return list;
    }

    static bool HasBody(Function f) => !f.IsAbstract && f.ImportLibrary is null;

    public static Dictionary<string, HType> VariablesOf(Function f)
    {
        var variables = new Dictionary<string, HType>(StringComparer.Ordinal);
        foreach (var p in f.Parameters) variables[p.Name] = p.Type;
        foreach (var l in f.Locals) variables[l.Name] = l.Type;
        return variables;
    }

    /// <summary>A function's summary after its walk: the variables it writes kept only as its by-reference parameters, by index.</summary>
    static void Settle(Node node, Scope scope)
    {
        var writes = node.Writes;
        if (writes.Variables is { } variables)
        {
            foreach (var name in variables)
                if (scope.IsByRef(name) && scope.Parameter(name) is var index and >= 0) writes.Through |= Writes.Bit(index);
            writes.Variables = null;
        }
    }

    /// <summary>A node made once the module is solved (a lowering's question about a call nothing else made): joined with its callees, which are.</summary>
    int Ready(int index)
    {
        if (_solved) Join(index);
        return index;
    }

    // ----- Nodes -----

    void Site(Node node, int callee, Reach[]? byRef) => (node.Sites ??= []).Add((callee, byRef));

    /// <summary>
    /// A function's node: its own summary; for an import, native code's, with what it may call back unless the import never calls
    /// back; or anything for another without a body here (an abstract one).
    /// </summary>
    public int FunctionNode(string name) =>
        _functionNodes.TryGetValue(name, out var node) ? node
        : _module.Functions.TryGetValue(name, out var f) && f.ImportLibrary is not null ? (f.NeverCallsBack ? NeverCallsBack : Native)
        : Unknown;

    /// <summary>
    /// The functions a virtual call of a function may dispatch to, as one node: for an interface's method, every implementation of it
    /// and its own body where it has one, and for an interface with a variant type parameter, those of the same method of all its
    /// constructions, to which variance's adapted tables dispatch (one node for them all); for a class's, it and its overrides, and the
    /// structs' and value types' implementations of it (object's methods on a box); for a constructor NewThrough names, it and the
    /// classes' own constructors (ClassDef.OwnConstructors). Anything in a library, and for a COM interface.
    /// </summary>
    public int VirtualNode(string function)
    {
        if (!_closed || !_module.Functions.TryGetValue(function, out var declared)) return Unknown;
        if (_virtualNodes.TryGetValue(function, out var known)) return known;
        var index = _nodes.Count;
        var node = new Node { Dispatches = true };
        _nodes.Add(node);
        _virtualNodes[function] = index;
        if (declared.Owner is { } owner && _module.Interfaces.TryGetValue(owner, out var definition))
        {
            if (definition.ComId is not null)
            {
                Site(node, Unknown, null);
                return Ready(index);
            }
            var position = definition.Methods.IndexOf(function);
            if (definition.Origin is { } origin && position >= 0 && definition.Variances.Any(v => v != TypeParameterVariance.None)
                && _constructions.TryGetValue(origin, out var constructions))
            {
                if (!_originNodes.TryGetValue((origin, position), out var shared))
                {
                    shared = _nodes.Count;
                    var all = new Node { Dispatches = true };
                    _nodes.Add(all);
                    _originNodes[(origin, position)] = shared;
                    foreach (var other in constructions)
                        if (position < other.Methods.Length) Implemented(all, other.Methods[position]);
                    Ready(shared);
                }
                Site(node, shared, null);
            }
            else Implemented(node, function);
            return Ready(index);
        }
        if (HasBody(declared)) Site(node, FunctionNode(function), null);
        // NewThrough of a constructor that is not virtual runs, on an object of a class whose own constructors alone make it, one of
        // them in its place (the object model draft's section 4.5): any of them, of whichever class.
        if (declared.Kind == FunctionKind.Constructor) foreach (var f in _ownConstructors) Site(node, FunctionNode(f), null);
        if (_overriders.TryGetValue(function, out var overriders)) foreach (var f in overriders) Site(node, VirtualNode(f), null);
        if (_implementations.TryGetValue(function, out var boxed)) foreach (var f in boxed) Site(node, Dispatched(f), null);
        return Ready(index);
    }

    /// <summary>An interface's method's own body, where it has one, and its implementations.</summary>
    void Implemented(Node node, string method)
    {
        if (_module.Functions.TryGetValue(method, out var own) && HasBody(own)) Site(node, FunctionNode(method), null);
        if (_implementations.TryGetValue(method, out var implementations)) foreach (var f in implementations) Site(node, Dispatched(f), null);
    }

    /// <summary>An implementation an interface's table or a box dispatches to: through its overrides where it is virtual itself.</summary>
    int Dispatched(string function) =>
        _module.Functions.TryGetValue(function, out var f) && f.Kind == FunctionKind.Virtual ? VirtualNode(function) : FunctionNode(function);

    /// <summary>
    /// What a Free of an object of a class may write: the counted fields of the class and of every class derived from it, their bases'
    /// too, which the free releases, and their destructors; and, but with <paramref name="instanceOnly"/> (Free.InstanceOnly, which runs
    /// no role: the "Across" draft's section 7.5), what a root's Free role runs in their place.
    /// </summary>
    public int FreeNode(string className, bool instanceOnly = false)
    {
        var nodes = instanceOnly ? _instanceFreeNodes : _freeNodes;
        if (nodes.TryGetValue(className, out var known)) return known;
        var index = _nodes.Count;
        var node = new Node();
        _nodes.Add(node);
        nodes[className] = index;
        var classes = new List<string> { className };
        for (int i = 0; i < classes.Count; i++)
            if (_derived.TryGetValue(classes[i], out var derived)) classes.AddRange(derived);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var start in classes)
            for (string? c = start; c is not null && seen.Add(c) && _module.Classes.TryGetValue(c, out var definition); c = definition.Base)
            {
                foreach (var f in definition.Fields)
                    if (_module.IsCounted(f.Type))
                    {
                        node.Writes.Slot(Keys.Field(c, f.Name).Key);
                        foreach (var part in Keys.StructParts(f.Type)) node.Writes.Slot(part);
                    }
                if (_destructors.TryGetValue(c, out var destructor)) Site(node, FunctionNode(destructor), null);
                // A root's Free role, which Free calls in place of the destructors ("Across" slice 5, the draft's section 7.5), but with InstanceOnly.
                if (!instanceOnly) foreach (var r in _whole.RootMethods) if (r.Class == c && r.Role == RootRoles.Free) Site(node, FunctionNode(r.Function), null);
            }
        if (!_module.Classes.ContainsKey(className)) node.Writes.Everything();
        Site(node, Implicit, null);
        return Ready(index);
    }

    /// <summary>
    /// What New of an object of a class runs besides its constructor: the construction roles of its root ("Across" slice 5,
    /// Documents/architecture/pascal-csharp-across-draft.md, section 7.4), and the Free role or the free where they raise; null
    /// where its roots name none.
    /// </summary>
    public int? ConstructionNode(string className)
    {
        if (_whole.RootMethods.IsEmpty) return null;
        if (_constructionNodes.TryGetValue(className, out var known)) return known < 0 ? null : known;
        var roles = new List<string>();
        foreach (var role in (string[])[RootRoles.Constructing, RootRoles.Constructed, RootRoles.Unconstructed])
            if (RootRoles.Of(_whole, _module.Classes, className, role) is { } function) roles.Add(function);
        if (roles.Count == 0)
        {
            _constructionNodes[className] = -1;
            return null;
        }
        var index = _nodes.Count;
        var node = new Node();
        _nodes.Add(node);
        _constructionNodes[className] = index;
        foreach (var function in roles) Site(node, FunctionNode(function), null);
        Site(node, FreeNode(className), null);
        return Ready(index);
    }

    /// <summary>
    /// What the platform runs on a new object of a class before its constructor, New's and NewThrough's alike (the object model
    /// draft, section 4.4, "Fields"): the value initializers of its fields of structs that name one (StructDef.ValueInitializer),
    /// its bases' too, and, for an object made through a handle (<paramref name="derived"/>), those of every class derived from it,
    /// each a call; and where one that raises ends its class's fields before it, one of which runs code as it ends, what that may
    /// run (Implicit); null where there are none.
    /// </summary>
    public int? FieldsBegunNode(string className, bool derived)
    {
        var nodes = derived ? _derivedFieldsBegunNodes : _fieldsBegunNodes;
        if (nodes.TryGetValue(className, out var known)) return known < 0 ? null : known;
        var classes = new List<string> { className };
        if (derived)
            for (int i = 0; i < classes.Count; i++)
                if (_derived.TryGetValue(classes[i], out var under)) classes.AddRange(under);
        var initializers = new SortedSet<string>(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ends = false;
        foreach (var start in classes)
            for (string? c = start; c is not null && seen.Add(c) && _module.Classes.TryGetValue(c, out var definition); c = definition.Base)
            {
                var endsBefore = false;
                foreach (var f in definition.Fields)
                {
                    var fieldStruct = f.Type is StructType s && _module.Structs.TryGetValue(s.Name, out var found) ? found : null;
                    if (fieldStruct?.ValueInitializer is { } initializer)
                    {
                        initializers.Add(initializer);
                        ends |= endsBefore;
                    }
                    endsBefore |= fieldStruct?.Finalizer is not null || RunsCode(f.Type);
                }
            }
        if (initializers.Count == 0)
        {
            nodes[className] = -1;
            return null;
        }
        var index = _nodes.Count;
        var node = new Node();
        _nodes.Add(node);
        nodes[className] = index;
        foreach (var function in initializers) Site(node, FunctionNode(function), null);
        if (ends && _nodes[Implicit].Sites is not null) Site(node, Implicit, null);
        return Ready(index);
    }

    /// <summary>
    /// The override a class's NewInstance slot holds, which New and CopyOf of the class call for their object (the object model draft,
    /// section 6.5, part B): its node, a call of it; null where the slot holds the root's own function, which the backend does not call,
    /// or no root of the class names the role.
    /// </summary>
    public int? NewInstanceNode(string className) => NewInstanceOverride(className) is { } over ? FunctionNode(over) : null;

    /// <summary>The override a class's NewInstance slot holds (NewInstanceNode), or null.</summary>
    public string? NewInstanceOverride(string className)
    {
        if (_whole.RootMethods.IsEmpty) return null;
        _newInstanceSlots ??= RootRoles.InSlots(_whole, RootRoles.NewInstance);
        return _newInstanceSlots.TryGetValue(className, out var held) && held != RootRoles.Of(_whole, _module.Classes, className, RootRoles.NewInstance) ? held : null;
    }

    /// <summary>
    /// What NewThrough without InstanceOnly runs for its object under a root that names NewInstance (the object model draft, section
    /// 6.5, part B): a virtual call of the slot, the root's function and its overrides; null where the handle's class's root names none.
    /// </summary>
    public int? NewInstanceThroughNode(string handleClass) => NewInstanceSlot(handleClass) is { } slot ? VirtualNode(slot) : null;

    /// <summary>The root's NewInstance function whose slot NewThrough of a handle of the class calls (NewInstanceThroughNode), or null.</summary>
    public string? NewInstanceSlot(string handleClass) =>
        _whole.RootMethods.IsEmpty ? null : RootRoles.Of(_whole, _module.Classes, handleClass, RootRoles.NewInstance);

    /// <summary>
    /// What the platform runs on a new object besides its constructor while the constructor's arguments are in use, New's and, through a
    /// handle (<paramref name="through"/>), NewThrough's without InstanceOnly: its fields' value initializers (FieldsBegunNode) and the
    /// NewInstance that makes it (NewInstanceNode, NewInstanceThroughNode), one node; the first alone where no root names the role.
    /// </summary>
    public int? MakingNode(string className, bool through)
    {
        var begun = FieldsBegunNode(className, through);
        var made = through ? NewInstanceThroughNode(className) : NewInstanceNode(className);
        if (made is null) return begun;
        if (begun is null) return made;
        var nodes = through ? _derivedMakingNodes : _makingNodes;
        if (nodes.TryGetValue(className, out var known)) return known;
        var index = _nodes.Count;
        var node = new Node();
        _nodes.Add(node);
        nodes[className] = index;
        Site(node, begun.Value, null);
        Site(node, made.Value, null);
        return Ready(index);
    }

    /// <summary>The summary of a node, once the module is solved.</summary>
    public Writes Of(int node) => _nodes[node].Writes;

    /// <summary>The node of what RunFinalizers runs: the program's finalizers.</summary>
    public int FinalizersNode { get; }

    /// <summary>What the platform may run where a value's end runs code (Implicit), and before and as a clause that catches goes on (Caught).</summary>
    public Writes ImplicitWrites => _nodes[Implicit].Writes;
    public Writes CaughtWrites => _nodes[Caught].Writes;

    /// <summary>The module's root, whose classes' objects a catch of any object takes (Catch.AnyObject).</summary>
    public string? RootClass => _whole.RootClass;

    // ----- Solving -----

    /// <summary>
    /// Each node's summary joined with its callees', in an order where callees come first (Tarjan's strongly connected components,
    /// each found after those it calls), a component of several nodes repeated until none changes.
    /// </summary>
    void Solve()
    {
        var count = _nodes.Count;
        var order = new int[count];
        var low = new int[count];
        var onStack = new bool[count];
        var visited = 0;
        var stack = new List<int>();
        var work = new List<(int Node, int Next)>();
        var component = new List<int>();
        for (int start = 0; start < count; start++)
        {
            if (order[start] != 0) continue;
            work.Add((start, 0));
            visited++;
            order[start] = visited;
            low[start] = visited;
            stack.Add(start);
            onStack[start] = true;
            while (work.Count > 0)
            {
                var (n, next) = work[^1];
                var sites = _nodes[n].Sites;
                if (sites is not null && next < sites.Count)
                {
                    work[^1] = (n, next + 1);
                    var callee = sites[next].Callee;
                    if (order[callee] == 0)
                    {
                        visited++;
                        order[callee] = visited;
                        low[callee] = visited;
                        stack.Add(callee);
                        onStack[callee] = true;
                        work.Add((callee, 0));
                    }
                    else if (onStack[callee]) low[n] = Math.Min(low[n], order[callee]);
                    continue;
                }
                work.RemoveAt(work.Count - 1);
                if (work.Count > 0) low[work[^1].Node] = Math.Min(low[work[^1].Node], low[n]);
                if (low[n] != order[n]) continue;
                component.Clear();
                int member;
                do
                {
                    member = stack[^1];
                    stack.RemoveAt(stack.Count - 1);
                    onStack[member] = false;
                    component.Add(member);
                }
                while (member != n);
                var changed = true;
                while (changed)
                {
                    changed = false;
                    foreach (var m in component) changed |= Join(m);
                    if (component.Count == 1 && !SelfCalling(component[0])) break;
                }
            }
        }
    }

    bool SelfCalling(int n)
    {
        if (_nodes[n].Sites is { } sites) foreach (var (callee, _) in sites) if (callee == n) return true;
        return false;
    }

    /// <summary>
    /// A node's summary joined with its callees': whether it grew. One that writes anything still learns what escapes it; a virtual
    /// call's, what the functions it dispatches to write through their parameters and let escape (its arguments are theirs).
    /// </summary>
    bool Join(int n)
    {
        var node = _nodes[n];
        if (node.Sites is null) return false;
        var before = node.Writes.Size;
        foreach (var (callee, byRef) in node.Sites)
        {
            var writes = _nodes[callee].Writes;
            if (node.Dispatches)
            {
                node.Writes.Through |= writes.Through;
                node.Writes.Escapes |= writes.Escapes;
            }
            if (!node.Writes.Any || byRef is not null) Merge(node.Writes, writes, byRef, node.ByRefParameters);
        }
        return node.Writes.Size != before;
    }

    /// <summary>
    /// What a call writes added to what its caller writes: the callee's slots, and through each by-reference argument the callee writes
    /// through, the argument's place (a slot, the caller's own by-reference parameter, or a variable of the caller's); and for a summary,
    /// the caller's by-reference parameters whose places the callee lets escape.
    /// </summary>
    public static void Merge(Writes into, Writes callee, Reach[]? byRef, string?[]? callerParameters)
    {
        into.Add(callee);
        if (byRef is null) return;
        for (int j = 0; j < byRef.Length; j++)
        {
            var bit = Writes.Bit(j);
            bool writes = (callee.Through & bit) != 0, escapes = (callee.Escapes & bit) != 0;
            if (!writes && !escapes) continue;
            var reach = byRef[j];
            if (writes && reach.Any) into.Everything();
            if (writes && reach.Slot >= 0) into.Slot(reach.Slot);
            if (reach.Variable is not { } variable) continue;
            // For an expression the variable itself, which anything does not name (one that escapes is Exposed); for a summary, the
            // caller's by-reference parameter.
            if (callerParameters is null)
            {
                if (writes) into.Variable(variable);
            }
            else if (Array.IndexOf(callerParameters, variable) is var index and >= 0)
            {
                if (writes) into.Through |= Writes.Bit(index);
                if (escapes) into.Escapes |= Writes.Bit(index);
            }
        }
    }
}

/// <summary>
/// One walk of a function's statements or of an expression, without recursion, adding what it may write to a Writes: stores of
/// counted values, frees, the calls it makes (in a summary, as sites its node joins once the module is solved; for an expression,
/// by their solved summaries), the places of the by-reference arguments it passes, and the finally blocks that read a parameter.
/// For a summary it notes besides whether the function may end a value whose end runs code (Releases), the classes it catches,
/// and the functions whose addresses it gives native code (Addressed, DelegateCode).
/// </summary>
sealed class WriteWalk(Borrowing borrowing, Scope scope, Writes into, Action<int, Reach[]?>? summarizing)
{
    readonly List<object> _stack = [];
    readonly List<object> _children = [];
    public readonly List<string> Caught = [];
    public bool Releases;
    public bool DelegateCode;
    public List<string>? Addressed;
    ModuleContext Module => scope.Typing.Module;

    public void Walk(object root)
    {
        _stack.Add(root);
        while (_stack.Count > 0)
        {
            var node = _stack[^1];
            _stack.RemoveAt(_stack.Count - 1);
            if (Visit(node)) continue;
            _children.Clear();
            Nodes.AddChildren(node, _children);
            for (int i = _children.Count - 1; i >= 0; i--) _stack.Add(_children[i]);
        }
    }

    /// <summary>
    /// Whether a comparison compares an address (of a place, converted or not), which goes nowhere: a place whose address is
    /// only compared with another neither escapes nor is exposed to the calls after it, as the addresses' flow (Addresses)
    /// follows a comparison nowhere either (TO-DO-PAS "Native Pascal: A Variant Field Assigned, the Old Value Released First":
    /// Pascal's variant copy asks whether it is given its own place).
    /// </summary>
    public static bool Compares(Binary b) =>
        b.Op is BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge
        && (Address(b.Left) || Address(b.Right));

    static bool Address(Expr e) => e is AddressOf || e is Hnir.Convert { Value: var converted } && Address(converted);

    /// <summary>
    /// A comparison's operand to walk: an address's place, its address not taken; the operand itself otherwise (Compares).
    /// </summary>
    public static Expr Compared(Expr e) => e switch
    {
        AddressOf ao => ao.Place,
        Hnir.Convert { Value: var converted } when Address(converted) => Compared(converted),
        _ => e,
    };

    /// <summary>What a node writes itself; whether its children are pushed already.</summary>
    bool Visit(object node)
    {
        switch (node)
        {
            case Assign a:
                if (Module.IsCounted(scope.Typing.TypeOf(a.Target))) Store(a.Target);
                return false;
            // Writes raw memory through a pointer without releasing what was there (uncounted-reference-store-v1-draft.md):
            // may alias counted memory when the target element is counted, but runs no release code.
            case StoreUncounted su:
                if (scope.Typing.TypeOf(su.Pointer) is PointerType target && Module.IsCounted(target.Element)) into.Everything();
                return false;
            case Atomic { Op: not (AtomicOp.Read or AtomicOp.Fence), Place: { } place } when Module.IsCounted(scope.Typing.TypeOf(place)):
                Store(place);
                return false;
            case UniqueString us:
                Store(us.Place);
                return false;
            // A take writes its place's zero, as an assignment writes it, and what it held is the taker's, which may end it
            // (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template").
            case Take tk when Module.IsCounted(scope.Typing.TypeOf(tk.Place)):
                Store(tk.Place);
                return false;
            case ResizeArray ra:
                Store(ra.Array);
                if (scope.Typing.TypeOf(ra.Array) is ArrayType resized && Module.IsCounted(resized.Value)) into.Slot(borrowing.Keys.Element(resized.Value));
                return false;
            // A counted value read, made or boxed is released where its use ends.
            case FieldRef or GlobalRef or ArrayElement or Box or NewArray when summarizing is not null && !Releases:
                Releases = borrowing.RunsCode(scope.Typing.TypeOf((Expr)node));
                return false;
            case FunctionAddress fa:
                (Addressed ??= []).Add(fa.Function);
                if (summarizing is not null) borrowing.Indirect.Add(fa.Function);
                return false;
            case FunctionCode fc:
                (Addressed ??= []).Add(fc.Function);
                if (summarizing is not null) borrowing.Indirect.Add(fc.Function);
                return false;
            case MakeDelegate md:
                if (summarizing is not null) borrowing.Indirect.Add(md.Function);
                return false;
            case NativeCompiler.Hnir.DelegateCode:
                DelegateCode = true;
                return false;
            case AddressOf ao:
                Escape(ao.Place);
                return false;
            // Addresses compared go nowhere: their places are walked, not taken (Compared).
            case Binary b when Compares(b):
                _stack.Add(Compared(b.Right));
                _stack.Add(Compared(b.Left));
                return true;
            case BindRef b:
                Escape(b.Place);
                return false;
            case Return { Value: { } returned } when scope.Function.ReturnsByRef:
                Escape(returned);
                return false;
            // A call given its storage (the lifetime draft's section 9.3): the callee writes its result into the storage as through a
            // by-reference parameter after its others (Scope.ResultVariable), and its caller ends the storage, not the result.
            case GivenCall { Call: Call c } given:
                Called(borrowing.FunctionNode(c.Function), c.Function, c.Arguments, 0, given.Storage);
                return true;
            case GivenCall { Call: VirtualCall vc } given:
                if (summarizing is not null) borrowing.Indirect.Add(vc.Function);
                Called(borrowing.VirtualNode(vc.Function), vc.Function, vc.Arguments, 0, given.Storage);
                return true;
            case GivenCall given:
                // A delegate's code, which it cannot see (Invoke): the storage written, and anything.
                Store(given.Storage);
                return false;
            case Call c:
                Returned(c.Function);
                Called(borrowing.FunctionNode(c.Function), c.Function, c.Arguments, 0);
                return true;
            case VirtualCall vc:
                Returned(vc.Function);
                if (summarizing is not null) borrowing.Indirect.Add(vc.Function);
                Called(borrowing.VirtualNode(vc.Function), vc.Function, vc.Arguments, 0);
                return true;
            case New n:
                if (summarizing is not null && !Releases) Releases = borrowing.RunsCode(new ClassType(n.Class));
                Called(borrowing.FunctionNode(n.Constructor), n.Constructor, n.Arguments, 1);
                // The new object's fields begun by their value initializers, InstanceOnly's too, which runs no role.
                if (borrowing.FieldsBegunNode(n.Class, derived: false) is int begun) Called(begun, null, [], 0);
                if (!n.InstanceOnly && borrowing.ConstructionNode(n.Class) is int construction) Called(construction, null, [], 0);
                // The override the class's NewInstance slot holds, which gives the object, but with InstanceOnly (the object model draft, section 6.5).
                if (!n.InstanceOnly && borrowing.NewInstanceOverride(n.Class) is { } newInstance)
                {
                    if (summarizing is not null) borrowing.Indirect.Add(newInstance);
                    Called(borrowing.FunctionNode(newInstance), null, [], 0);
                }
                return true;
            // A copy whose class's NewInstance slot holds an override: the override gives the object, whose fields it began are ended
            // before the source's are copied over them (the object model draft, section 6.5); otherwise a copy writes nothing but itself.
            case CopyOf co when borrowing.NewInstanceOverride(co.Class) is { } copyInstance:
                if (summarizing is not null)
                {
                    borrowing.Indirect.Add(copyInstance);
                    Releases = true;
                }
                Called(borrowing.FunctionNode(copyInstance), null, [], 0);
                Called(borrowing.FreeNode(co.Class, instanceOnly: true), null, [], 0);
                return false;
            // New of the handle's class or of a class derived from it, its constructor called through the class side: the
            // constructor's overrides, and the construction roles of the root, which the derived classes share
            // (Documents/architecture/object-model-v1-draft.md, section 4.4), but with InstanceOnly, which runs no role, as New's.
            case NewThrough nt when scope.Typing.TypeOf(nt.Handle) is ClassHandleType handle:
                if (summarizing is not null)
                {
                    borrowing.Indirect.Add(nt.Constructor);
                    if (!Releases) Releases = borrowing.RunsCode(handle.Instance);
                }
                Called(borrowing.VirtualNode(nt.Constructor), nt.Constructor, nt.Arguments, 1);
                if (borrowing.FieldsBegunNode(handle.Class, derived: true) is int begunThrough) Called(begunThrough, null, [], 0);
                if (!nt.InstanceOnly && borrowing.ConstructionNode(handle.Class) is int handled) Called(handled, null, [], 0);
                // Under a root that names NewInstance, the object the slot's function gives, a virtual call of it (the object model draft, section 6.5).
                if (!nt.InstanceOnly && borrowing.NewInstanceSlot(handle.Class) is { } slotFunction)
                {
                    if (summarizing is not null) borrowing.Indirect.Add(slotFunction);
                    Called(borrowing.VirtualNode(slotFunction), null, [], 0);
                }
                _stack.Add(nt.Handle);
                return true;
            // An object begun by the allocator of the handle's class or of a class derived from it (the object model draft, section 6.5):
            // what their fields' value initializers write, as NewThrough's, and no constructor or role.
            case BeginInstance bi when scope.Typing.TypeOf(bi.Handle) is ClassHandleType begunHandle:
                if (summarizing is not null && !Releases) Releases = borrowing.RunsCode(begunHandle.Instance);
                if (borrowing.FieldsBegunNode(begunHandle.Class, derived: true) is int fieldsBegun) Called(fieldsBegun, null, [], 0);
                return false;
            // A getter of a delegated interface, COM's QueryInterface or a message method called through the class's tables, and
            // a reference stored through an out pointer, the old one released (the draft's section 4.3): code it cannot see.
            case ClassHandleCall { Op: ClassHandleOp.GetInterface or ClassHandleOp.FirstComInterface or ClassHandleOp.Dispatch }:
                if (summarizing is not null) Releases = true;
                into.Everything();
                into.Escapes = ulong.MaxValue;
                return false;
            // A COM reference moved into a counted interface of the platform's, released where its object is not the program's
            // (TO-DO-PAS "Platform: Atomic Exchange of a COM Reference and a COM Reference Moved Into a Counted Interface"): what a
            // release runs, as a store's of such a reference (Store).
            case Hnir.Convert cv when Module.MovesComCount(scope.Typing.TypeOf(cv.Value), cv.To):
                if (summarizing is null) into.Add(borrowing.ImplicitWrites);
                else Releases = true;
                return false;
            case EnsureInitialized e:
                Called(borrowing.FunctionNode(e.Initializer), null, [], 0);
                return false;
            case RunFinalizers:
                Called(borrowing.FinalizersNode, null, [], 0);
                return false;
            case Free f:
                Releases = true;
                // With InstanceOnly, no root's Free role: only the destructors and the releases HNIR's own Free runs (FreeNode).
                Called(scope.Typing.TypeOf(f.Instance) is ClassType freed && !Module.IsCounted(freed) ? borrowing.FreeNode(freed.Name, f.InstanceOnly) : 0, null, [], 0);
                return false;
            // The object's fields ended as Free with InstanceOnly ends them, its memory kept (the object model draft, section 6.5): its
            // destructors and its fields' releases, no root's role.
            case EndInstance e:
                Releases = true;
                Called(scope.Typing.TypeOf(e.Instance) is ClassType ended && !Module.IsCounted(ended) ? borrowing.FreeNode(ended.Name, instanceOnly: true) : 0, null, [], 0);
                return false;
            case Try t:
                // A catch of any object takes an object of any class under the root, which its handling may free.
                foreach (var clause in t.Catches) Caught.Add(clause.AnyObject ? borrowing.RootClass ?? clause.ExceptionClass : clause.ExceptionClass);
                if (t.Finally is { } final && ReadsParameter(final)) into.Unwinds = true;
                if (summarizing is null && !t.Catches.IsEmpty) into.Add(borrowing.CaughtWrites);
                return false;
            // Code it cannot see, which may keep the addresses it is given too.
            case ConstrainedCall cc:
                if (summarizing is not null) borrowing.Indirect.Add(cc.Function);
                into.Everything();
                into.Escapes = ulong.MaxValue;
                return false;
            case Invoke:
            case NewOf:
            case RegionCall { Op: RegionOp.Free }:
                into.Everything();
                into.Escapes = ulong.MaxValue;
                return false;
            default:
                return false;
        }
    }

    /// <summary>A call's result, released where its use ends: whether its end may run code (Releases).</summary>
    void Returned(string function)
    {
        if (summarizing is not null && !Releases && Module.Functions.TryGetValue(function, out var f)) Releases = borrowing.RunsCode(f.Return);
    }

    /// <summary>
    /// A store of a counted value into a place: what it reaches; and what the release of the old value may run where its end may run
    /// code (for a summary, Releases: the function's node joins Implicit).
    /// </summary>
    void Store(Expr place)
    {
        var reach = Reached(place);
        if (reach.Any) into.Everything();
        if (reach.Slot >= 0) into.Slot(reach.Slot);
        if (reach.Variable is { } variable) into.Variable(variable);
        if (summarizing is not null && Releases) return;
        if (!borrowing.RunsCode(scope.Typing.TypeOf(place))) return;
        if (summarizing is null) into.Add(borrowing.ImplicitWrites);
        else Releases = true;
    }

    /// <summary>
    /// A place whose address or reference is taken: for a summary, a by-reference parameter's lets the caller's place escape (a write
    /// through the address is anything where it is made); for an expression, the variable may be written meanwhile.
    /// </summary>
    void Escape(Expr place)
    {
        if (Root(place) is not { } root) return;
        if (summarizing is null) into.Variable(root);
        else if (scope.IsByRef(root) && scope.Parameter(root) is var index and >= 0) into.Escapes |= Writes.Bit(index);
    }

    /// <summary>What a write into a place reaches.</summary>
    public Reach Reached(Expr place)
    {
        switch (place)
        {
            case LocalRef l when scope.IsByRef(l.Name):
                return scope.BoundTo(l.Name) is [var bound] ? Reached(bound) : Reach.Anything;
            case LocalRef l:
                return new(-1, l.Name, false);
            case ParamRef p:
                return new(-1, p.Name, false);
            case ResultPlace:
                return new(-1, Scope.ResultVariable, false);
            case GlobalRef g:
                return new(borrowing.Keys.Global(g.Name), null, false);
            case FieldRef f:
                return new(borrowing.Keys.Field(f.Class, f.Field).Key, Module.Structs.ContainsKey(f.Class) ? Root(f.Instance) : null, false);
            case ArrayElement ae:
                return new(scope.Typing.TypeOf(ae.Array) is ArrayType array ? borrowing.Keys.Element(array.Value) : -1, null, false);
            case Sequence s:
                return Reached(s.Value);
            default:
                return Reach.Anything;
        }
    }

    /// <summary>The variable a place is, or is a field of through structs' fields; null for another place.</summary>
    public string? Root(Expr place) => place switch
    {
        LocalRef l when scope.IsByRef(l.Name) => scope.BoundTo(l.Name) is [var bound] ? Root(bound) : null,
        LocalRef l => l.Name,
        ParamRef p => p.Name,
        ResultPlace => Scope.ResultVariable,
        FieldRef f when Module.Structs.ContainsKey(f.Class) => Root(f.Instance),
        Sequence s => Root(s.Value),
        _ => null,
    };

    /// <summary>
    /// A call of a node: in a summary a site, its by-reference arguments' places with it; for an expression, its summary added, its
    /// writes through those places too, and anything where it unwinds (a filter further up may have run before its finally blocks).
    /// A call given its storage (<paramref name="storage"/>; GivenCall) passes the storage's place as its ResultPlace's, a by-reference
    /// argument after the others (Scope.ResultVariable).
    /// </summary>
    void Called(int callee, string? function, ImmutableArray<Expr> arguments, int first, Expr? storage = null)
    {
        Reach[]? byRef = null;
        if (function is not null && Module.Functions.TryGetValue(function, out var f))
        {
            var count = first + arguments.Length + (storage is null ? 0 : 1);
            for (int i = 0; i < arguments.Length + (storage is null ? 0 : 1); i++)
            {
                var given = i == arguments.Length;
                if (given || first + i < f.Parameters.Length && f.Parameters[first + i].ByRef)
                {
                    var place = given ? storage! : arguments[i];
                    var index = given ? f.Parameters.Length : first + i;
                    if (index >= 64)
                    {
                        into.Everything();
                        if (Root(place) is { } passed) into.Variable(passed);
                        Escape(place);
                        continue;
                    }
                    if (byRef is null)
                    {
                        byRef = new Reach[Math.Min(Math.Max(count, index + 1), 64)];
                        Array.Fill(byRef, Reach.Nothing);
                    }
                    byRef[index] = Reached(place);
                }
            }
        }
        for (int i = arguments.Length - 1; i >= 0; i--) _stack.Add(arguments[i]);
        if (summarizing is not null) summarizing(callee, byRef);
        else
        {
            var writes = borrowing.Of(callee);
            if (writes.Unwinds) into.Everything();
            Borrowing.Merge(into, writes, byRef, null);
        }
    }

    /// <summary>Whether a finally block reads a counted or by-reference parameter, or ResultPlace (Writes.Unwinds).</summary>
    bool ReadsParameter(Block block)
    {
        var stack = new List<object> { block };
        var children = new List<object>();
        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            if (node is ParamRef p && scope.Parameter(p.Name) >= 0 && (scope.IsByRef(p.Name) || Module.IsCounted(scope.Typing.TypeOf(p)))) return true;
            // ResultPlace, its caller's storage, as a by-reference parameter's place (Scope.ResultVariable).
            if (node is ResultPlace) return true;
            children.Clear();
            Nodes.AddChildren(node, children);
            stack.AddRange(children);
        }
        return false;
    }
}
