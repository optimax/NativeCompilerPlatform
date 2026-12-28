// Where the addresses of a module's parameters may be written through, for the lifetime lowering's parameters (TO-DO "Platform: A
// Parameter's Address Taken Without Holding It"; the LNIR implementation.md, "A parameter's address"). A counted parameter is
// borrowed from its caller, and a store into it releases what it holds; one whose address is taken is held (retained on entry,
// released on exit) only where something may store through that address. An address goes where its value is stored or passed,
// and the module's pointer slots carry it: a by-value pointer parameter or local of a function, and a pointer field, by the type
// that declares it. A slot loses the addresses it holds where one of its values may be written through or go where the walk cannot
// follow it; a store into another slot or an argument of a direct call passes them on to that slot.
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCompiler.Lnir;

/// <summary>
/// The module's addresses of counted by-value parameters, each function's of each parameter as one site, and the pointer slots they
/// may be stored in, with what flows between them; built once, when the lowering first asks (ModuleContext.Addresses). A value is
/// used without losing it where it is read through (a Deref read, or the place of a store of a value that is not counted, which
/// releases nothing), compared, converted to another pointer, offset (a number added or subtracted: the result's uses are the
/// address's), the result of a ?: or a sequence, stored into a slot or passed to a direct callee's pointer parameter (which then
/// holds it), passed by reference as a place through it to a callee whose summary neither writes a counted part through that
/// parameter nor lets it go (Borrowing), or discarded. It is lost anywhere else: a store of a counted value through it, or one into
/// a place no slot names (a global, an element, a place through a pointer or a reference), returned, converted to a number, passed
/// to a virtual or imported function, a delegate or a constrained or platform's call, bound to a reference, or kept by an operation
/// that may write through it (an atomic exchange, UniqueString, ResizeArray). A slot whose own place is taken or passed by reference
/// loses what it holds; so do a struct's pointer fields where the struct's address is taken, where it goes to code the walk cannot
/// see and where it is stored through a pointer (its bytes may be read as another type there). A pointer field is a slot only in a
/// closed module (LifetimeLowering.Lower), whose code is all the code that may read the field; in another, a field loses what is
/// stored in it.
/// </summary>
sealed class Addresses
{
    const int Ignored = -1, Lost = -2;
    enum Use { Read, Store, CountedStore, Reference, Address }

    readonly ModuleContext _module;
    readonly bool _closed;
    readonly Dictionary<(char Kind, string Function, string Name), int> _slots = [];
    readonly Dictionary<int, int> _fields = [];
    readonly Dictionary<string, List<int>> _pointerFields = new(StringComparer.Ordinal);
    // Each node's sources (the nodes whose values flow into it), and whether it is lost.
    readonly List<List<int>?> _sources = [];
    readonly List<bool> _lost = [];
    // What the walks share, one function at a time: the function's pointer slots and counted parameters (Walk), and the lists of a
    // node's parts, one a depth (Walk.Children), since natively the compiler never frees them.
    readonly HashSet<string> _pointers = new(StringComparer.Ordinal);
    readonly HashSet<string> _counted = new(StringComparer.Ordinal);
    readonly List<List<object>> _lists = [];
    int _depth;

    public Addresses(ModuleContext module, Module whole, bool closed)
    {
        _module = module;
        _closed = closed;
        foreach (var f in whole.Functions)
            if (!f.IsAbstract && f.ImportLibrary is null) new Walk(this, f).Statement(f.Body);
        Solve();
    }

    /// <summary>
    /// Whether an address a function takes of its parameter (of the parameter, or of a field of it as a struct) may be written through
    /// or go where the walk cannot follow it; true for one the walk did not find.
    /// </summary>
    public bool WrittenThrough(string function, string parameter) =>
        !_slots.TryGetValue(('&', function, parameter), out var node) || _lost[node];

    int Node(char kind, string function, string name)
    {
        if (!_slots.TryGetValue((kind, function, name), out var node)) _slots[(kind, function, name)] = node = NewNode();
        return node;
    }

    int FieldNode(int key)
    {
        if (!_fields.TryGetValue(key, out var node))
        {
            _fields[key] = node = NewNode();
            if (!_closed) _lost[node] = true;
        }
        return node;
    }

    int NewNode()
    {
        _sources.Add(null);
        _lost.Add(false);
        return _lost.Count - 1;
    }

    /// <summary>A node's values used by a sink: lost, held by another node, or neither.</summary>
    void Flow(int node, int sink)
    {
        if (sink == Lost) _lost[node] = true;
        else if (sink >= 0 && sink != node)
        {
            var sources = _sources[sink];
            if (sources is null)
            {
                sources = [];
                _sources[sink] = sources;
            }
            sources.Add(node);
        }
    }

    /// <summary>Every node whose values may reach a lost one is lost.</summary>
    void Solve()
    {
        var stack = new List<int>();
        for (int n = 0; n < _lost.Count; n++) if (_lost[n]) stack.Add(n);
        while (stack.Count > 0)
        {
            var n = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            if (_sources[n] is not { } sources) continue;
            foreach (var source in sources)
                if (!_lost[source])
                {
                    _lost[source] = true;
                    stack.Add(source);
                }
        }
    }

    /// <summary>The pointer fields of a struct, and of its structs' fields, by the keys of the types that declare them.</summary>
    List<int> PointerFields(HType type)
    {
        var name = type switch { StructType s => s.Name, NullableType { Value: StructType v } => v.Name, _ => null };
        if (name is null || !_module.Structs.TryGetValue(name, out var definition)) return [];
        if (_pointerFields.TryGetValue(name, out var known)) return known;
        var fields = new List<int>();
        _pointerFields[name] = fields;
        foreach (var f in definition.Fields)
        {
            if (f.Type is PointerType) fields.Add(_module.Borrowing.Keys.Field(name, f.Name).Key);
            fields.AddRange(PointerFields(f.Type));
        }
        return fields;
    }

    /// <summary>One function's body: its values' uses, each where it is, as nodes' flows.</summary>
    sealed class Walk
    {
        readonly Addresses _addresses;
        readonly Function _function;
        readonly Typing _types;
        // The by-value pointer parameters and locals that are slots, and the counted by-value parameters whose addresses are sites.
        readonly HashSet<string> _pointers;
        readonly HashSet<string> _counted;

        public Walk(Addresses addresses, Function function)
        {
            _addresses = addresses;
            _function = function;
            _types = new Typing(addresses._module, Borrowing.VariablesOf(function), function.Return);
            _pointers = addresses._pointers;
            _counted = addresses._counted;
            _pointers.Clear();
            _counted.Clear();
            foreach (var p in function.Parameters)
                if (!p.ByRef)
                {
                    if (p.Type is PointerType) _pointers.Add(p.Name);
                    else if (Module.IsCounted(p.Type)) _counted.Add(p.Name);
                }
            foreach (var l in function.Locals) if (!l.ByRef && l.Type is PointerType) _pointers.Add(l.Name);
        }

        ModuleContext Module => _addresses._module;

        /// <summary>The node of a pointer slot: a by-value pointer parameter or local of the function, or a pointer field; -1 for anything else.</summary>
        int Slot(Expr e) => e switch
        {
            ParamRef p when _pointers.Contains(p.Name) => _addresses.Node('v', _function.Name, p.Name),
            LocalRef l when _pointers.Contains(l.Name) => _addresses.Node('v', _function.Name, l.Name),
            FieldRef f when Module.FieldType(f.Class, f.Field) is PointerType => _addresses.FieldNode(Module.Borrowing.Keys.Field(f.Class, f.Field).Key),
            _ => -1,
        };

        /// <summary>The node of the function's addresses of a counted by-value parameter, where a place is it or a field of it as a struct; -1 for another.</summary>
        int Site(Expr place) => ParameterOf(place) is { } parameter && _counted.Contains(parameter) ? _addresses.Node('&', _function.Name, parameter) : -1;

        /// <summary>As FunctionLowering.ParameterOf: the parameter a place is, or is a field of through struct fields.</summary>
        string? ParameterOf(Expr place) => place switch
        {
            ParamRef p => p.Name,
            FieldRef f when _types.TypeOf(f.Instance) is StructType => ParameterOf(f.Instance),
            _ => null,
        };

        public void Statement(Stmt s)
        {
            switch (s)
            {
                case Block b:
                    foreach (var inner in b.Statements) Statement(inner);
                    return;
                case Assign a:
                {
                    var slot = Slot(a.Target);
                    Value(a.Value, slot >= 0 ? slot : Lost);
                    if (slot >= 0)
                    {
                        Place(a.Target, Use.Store, Lost);
                        return;
                    }
                    var type = _types.TypeOf(a.Target);
                    // A struct stored through a pointer is in memory the walk cannot follow, which native code may read.
                    if (ThroughPointer(a.Target)) Reinterpreted(type);
                    Place(a.Target, Module.IsCounted(type) ? Use.CountedStore : Use.Store, Lost);
                    return;
                }
                case StoreUncounted su:
                {
                    Value(su.Value, Lost);
                    if (_types.TypeOf(su.Pointer) is PointerType target)
                    {
                        Reinterpreted(target.Element);
                        Value(su.Pointer, Module.IsCounted(target.Element) ? Lost : Ignored);
                    }
                    else Value(su.Pointer, Lost);
                    return;
                }
                case ExprStmt e:
                    Value(e.Expression, Ignored);
                    return;
                case If i:
                    Value(i.Condition, Ignored);
                    Statement(i.Then);
                    if (i.Else is not null) Statement(i.Else);
                    return;
                case While w:
                    Value(w.Condition, Ignored);
                    Statement(w.Body);
                    if (w.Step is not null) Statement(w.Step);
                    return;
                case BreakableBlock bb:
                    Statement(bb.Body);
                    return;
                case Return { Value: { } returned }:
                    if (_function.ReturnsByRef) Place(returned, Use.Reference, Lost);
                    else Value(returned, Lost);
                    return;
                case BindRef b:
                    Place(b.Place, Use.Reference, Lost);
                    return;
                case Try t:
                    Statement(t.Body);
                    foreach (var c in t.Catches)
                    {
                        if (c.Filter is not null) Value(c.Filter, Ignored);
                        Statement(c.Body);
                    }
                    if (t.Finally is not null) Statement(t.Finally);
                    return;
                default:
                    Children(s);
                    return;
            }
        }

        /// <summary>An expression evaluated for its value, which the sink uses (Ignored, Lost, or a node that holds it).</summary>
        void Value(Expr e, int sink)
        {
            switch (e)
            {
                case Const or Default or GlobalRef or FunctionAddress or FunctionCode or ClassHandle or SizeOf or FieldOffset or ContainsReferences or IsValueType or SystemValue:
                    return;
                case ParamRef or LocalRef:
                    if (Slot(e) is var slot and >= 0) _addresses.Flow(slot, sink);
                    return;
                case FieldRef f:
                    if (Slot(f) is var field and >= 0) _addresses.Flow(field, sink);
                    Value(f.Instance, Ignored);
                    return;
                case AddressOf ao:
                    if (Site(ao.Place) is var site and >= 0) _addresses.Flow(site, sink);
                    Place(ao.Place, Use.Address, sink);
                    return;
                case Deref d:
                    Value(d.Pointer, Ignored);
                    return;
                case Hnir.Convert cv:
                    Value(cv.Value, cv.To is PointerType ? sink : Lost);
                    return;
                case Binary { Op: BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge } b:
                    Value(b.Left, Ignored);
                    Value(b.Right, Ignored);
                    return;
                // An address offset: the result's uses are the address's. A difference of two addresses goes where the result goes, so
                // an address rebuilt from it is followed too.
                case Binary { Op: BinaryOp.Add or BinaryOp.Sub } b:
                    Value(b.Left, sink);
                    Value(b.Right, sink);
                    return;
                case Sequence sq:
                    foreach (var s in sq.Statements) Statement(s);
                    Value(sq.Value, sink);
                    return;
                case Conditional cd:
                    Value(cd.Condition, Ignored);
                    Value(cd.Then, sink);
                    Value(cd.Else, sink);
                    return;
                case Call c:
                    Arguments(c.Function, c.Arguments, 0, Module.Borrowing.FunctionNode(c.Function), direct: true);
                    return;
                case VirtualCall vc:
                    Arguments(vc.Function, vc.Arguments, 0, Module.Borrowing.VirtualNode(vc.Function), direct: false);
                    return;
                case New n:
                    Arguments(n.Constructor, n.Arguments, 1, Module.Borrowing.FunctionNode(n.Constructor), direct: true);
                    return;
                case NewThrough nt:
                    Value(nt.Handle, Ignored);
                    Arguments(nt.Constructor, nt.Arguments, 1, Module.Borrowing.VirtualNode(nt.Constructor), direct: false);
                    return;
                case Invoke iv:
                {
                    Value(iv.Delegate, Ignored);
                    var type = (DelegateType)_types.TypeOf(iv.Delegate);
                    for (int i = 0; i < iv.Arguments.Length; i++)
                        if (type.IsByRef(i)) Unknown(iv.Arguments[i]);
                        else Value(iv.Arguments[i], Lost);
                    return;
                }
                case ConstrainedCall or RegionCall or ElementTypeCall or ClassHandleCall:
                {
                    var arguments = e switch
                    {
                        ConstrainedCall cc => cc.Arguments,
                        RegionCall rc => rc.Arguments,
                        ElementTypeCall et => et.Arguments,
                        _ => ((ClassHandleCall)e).Arguments,
                    };
                    foreach (var argument in arguments) Unknown(argument);
                    return;
                }
                case Atomic at:
                    if (at.Place is { } place)
                    {
                        if (Slot(place) is var exchanged and >= 0) _addresses.Flow(exchanged, Lost);
                        Place(place, at.Op is AtomicOp.Read or AtomicOp.Fence ? Use.Read : Module.IsCounted(_types.TypeOf(place)) ? Use.CountedStore : Use.Store, Lost);
                    }
                    if (at.Value is not null) Value(at.Value, Lost);
                    if (at.Comparand is not null) Value(at.Comparand, Ignored);
                    return;
                case UniqueString us:
                    Place(us.Place, Use.CountedStore, Lost);
                    if (us.Length is not null) Value(us.Length, Ignored);
                    return;
                // A take gives its place's value where it goes, and stores its type's zero there (TO-DO-PAS "Platform: Telling a Native
                // Pascal Interface From a COM One in a Template"): through an address, a store of a counted value.
                case Take tk:
                    if (Slot(tk.Place) is var taken and >= 0) _addresses.Flow(taken, sink);
                    Place(tk.Place, Module.IsCounted(_types.TypeOf(tk.Place)) ? Use.CountedStore : Use.Store, Lost);
                    return;
                case ResizeArray ra:
                    Place(ra.Array, Use.CountedStore, Lost);
                    Value(ra.Length, Ignored);
                    return;
                case ArrayIsUnique au:
                    Place(au.Array, Use.Read, Lost);
                    return;
                default:
                    Children(e);
                    return;
            }
        }

        /// <summary>
        /// A place, used as a store's target (a counted value's or not), read where it is, passed by reference (it may be written or
        /// kept), or whose address is taken for the sink.
        /// </summary>
        void Place(Expr e, Use use, int sink)
        {
            switch (e)
            {
                case ParamRef or LocalRef or GlobalRef:
                    // A pointer variable's place taken or referenced: its value may be read and written there.
                    if (use is Use.Address or Use.Reference && Slot(e) is var slot and >= 0) _addresses.Flow(slot, Lost);
                    if (use == Use.Address) Reinterpreted(_types.TypeOf(e));
                    return;
                case FieldRef f:
                    if (use is Use.Address or Use.Reference && Slot(f) is var field and >= 0) _addresses.Flow(field, Lost);
                    if (use == Use.Address) Reinterpreted(Module.FieldType(f.Class, f.Field));
                    if (Module.Structs.ContainsKey(f.Class)) Place(f.Instance, use, sink);
                    else Value(f.Instance, Ignored);
                    return;
                case ArrayElement ae:
                    if (use == Use.Address) Reinterpreted(_types.TypeOf(ae));
                    Value(ae.Array, Ignored);
                    Value(ae.Index, Ignored);
                    return;
                case Deref d:
                    // The place a pointer points to: read or stored into where it is (only a counted store releases), referenced, or its
                    // address, which is the pointer's.
                    Value(d.Pointer, use switch { Use.Read or Use.Store => Ignored, Use.Address => sink, _ => Lost });
                    return;
                case Sequence sq:
                    foreach (var s in sq.Statements) Statement(s);
                    Place(sq.Value, use, sink);
                    return;
                case StringChar sc:
                    Value(sc.String, Ignored);
                    Value(sc.Index, Ignored);
                    return;
                default:
                    // A call that returns a reference, or anything else: its parts as values.
                    Value(e, Lost);
                    return;
            }
        }

        /// <summary>
        /// A call's arguments: by reference, a place, written through where the callee's summary may write a counted part through that
        /// parameter, let it go or return a reference, and a pointer slot's value given away besides; by value, a pointer given to a
        /// direct callee's parameter, which then holds it; anything else lost.
        /// </summary>
        void Arguments(string name, ImmutableArray<Expr> arguments, int first, int node, bool direct)
        {
            var callee = Module.Functions[name];
            if (callee.ImportLibrary is not null)
            {
                foreach (var argument in arguments) Unknown(argument);
                return;
            }
            var summary = Module.Borrowing.Of(node);
            var body = direct && !callee.IsAbstract;
            for (int i = 0; i < arguments.Length; i++)
            {
                var j = first + i;
                var parameter = j < callee.Parameters.Length ? callee.Parameters[j] : null;
                if (parameter is { ByRef: true })
                {
                    if (Slot(arguments[i]) is var passed and >= 0) _addresses.Flow(passed, Lost);
                    var through = callee.ReturnsByRef || j >= 63 || ((summary.Through | summary.Escapes) & Writes.Bit(j)) != 0;
                    Place(arguments[i], through ? Use.Reference : Use.Read, Lost);
                }
                else if (body && parameter is { Type: PointerType }) Value(arguments[i], _addresses.Node('v', name, parameter.Name));
                else Value(arguments[i], Lost);
            }
        }

        /// <summary>
        /// An argument of code the walk cannot see (an import, a delegate, a constrained or a platform's call), by reference or not: a
        /// place it may write through or keep, or a value it may keep; a struct's pointer fields may be read there.
        /// </summary>
        void Unknown(Expr argument)
        {
            Reinterpreted(_types.TypeOf(argument));
            if (argument is ParamRef or LocalRef or GlobalRef or FieldRef or ArrayElement or Deref or Sequence or StringChar) Place(argument, Use.Reference, Lost);
            else Value(argument, Lost);
        }

        /// <summary>Whether a place is in memory a pointer points to: the place a Deref names, or a field of it as a struct.</summary>
        static bool ThroughPointer(Expr place) => place switch
        {
            Deref => true,
            FieldRef f => f.Instance is Deref || f.Instance is FieldRef inner && ThroughPointer(inner),
            Sequence sq => ThroughPointer(sq.Value),
            _ => false,
        };

        /// <summary>A struct's address taken: its pointer fields may be read as other types there, so they lose what they hold.</summary>
        void Reinterpreted(HType type)
        {
            foreach (var key in _addresses.PointerFields(type)) _addresses.Flow(_addresses.FieldNode(key), Lost);
        }

        /// <summary>Any other node's parts: its expressions as values that are lost, its statements and clauses walked.</summary>
        void Children(object node)
        {
            var lists = _addresses._lists;
            if (_addresses._depth == lists.Count) lists.Add([]);
            var children = lists[_addresses._depth++];
            children.Clear();
            Nodes.AddChildren(node, children);
            for (int i = 0; i < children.Count; i++)
                switch (children[i])
                {
                    case Expr e: Value(e, Lost); break;
                    case Stmt s: Statement(s); break;
                    case Catch c:
                        if (c.Filter is not null) Value(c.Filter, Ignored);
                        Statement(c.Body);
                        break;
                }
            children.Clear();
            _addresses._depth--;
        }
    }
}
