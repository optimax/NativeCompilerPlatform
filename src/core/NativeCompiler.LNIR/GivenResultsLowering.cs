// The platform's lowering of given results (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9.3; TO-DO "Platform:
// Results With Value Hooks Given by the Caller (HNIR Format 37, Object ABI 9)"): a pass after specialization and before the lifetime
// lowering, so that it sees every instance closed and every language's code passes through it. A function whose result is given
// (GivenResults) has its caller give the storage of its result, begun, and end it; this pass gives each call of one its storage and
// makes the function's own code write its result there, and marks the module ResultsGiven.
//
// - A call's storage is the target itself where a statement assigns the call to a local or a parameter by value of the result's type
//   that the call's arguments do not name, or to ResultPlace in a function whose own result is given, which its arguments do not name:
//   the local is begun already, as every local of the type is; the parameter is the function's own copy, begun and ended as a local is,
//   since after the specialization pass none is passed in place and the caller passes a copy of its argument; and the storage given is
//   begun by its own caller. A fixed-length array's result (StructDef.FixedArray) is never given its target itself, as dcc64 37.0
//   makes a static array's. Every other call's is a temporary of the statement, $given<n>, begun (zeroed, then its struct's
//   ValueInitializer) when the statement starts, in the order its calls are evaluated, before anything of it, and ended (its struct's
//   Finalizer, else its zero where it holds counted parts) when the statement ends, the last begun first, on every exit: each in a try
//   whose finally ends it. A call that a short-circuit skips, or that an exception keeps from running, still has its temporary begun
//   and ended (the draft's item 419).
// - A statement's extent: an expression statement, an assignment (a local's initialization among them), a return and the other simple
//   statements are their own; an if's and a loop's condition each evaluation of it, ended before a branch or the body runs (a sequence
//   of the condition, its value a flag); a switch's selector, a breakable block's first statement assigning a local, the whole switch.
//   A sequence's statements are their expression's statement's.
// - A target other than such a variable (a field, a global, an element, a pointer's target, a parameter by reference, a variable the
//   arguments name) gets a temporary and the type's assignment: its struct's Assigner where it names one, else a copy. An assignment
//   in a sequence (the specialization pass's temporary for an argument passed in place) copies the temporary its call is given, as a
//   sequence's assignment copies any value.
// - In a function whose result is given, a return of a call of a function whose result is given gives that call ResultPlace, where its
//   arguments do not name it and its result is not a fixed-length array; a return of any other value stores it into ResultPlace as
//   the type's assignment (a value that is not a place as a copy, since an Assigner takes a place); either then returns without a
//   value. In any other function, ResultPlace is a local the pass makes, $result, of the result's zero, and a return without a value
//   returns it.
//
// Nothing else changes: a module in which no function's result is given, no call has one and no function names ResultPlace comes back
// as it is, every C# module among them.
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCompiler.Lnir;

public static class GivenResultsLowering
{
    /// <summary>
    /// The module with its given results' storage explicit (Module.ResultsGiven); one that has it, or whose lifetimes are explicit already,
    /// is returned unchanged, and so is one with nothing to lower.
    /// </summary>
    public static Module Lower(Module module)
    {
        if (module.ResultsGiven || module.LifetimesExplicit) return module;
        var rule = new GivenResults(module);
        // Without a struct with value hooks, no result is given anywhere: only the functions that name ResultPlace are lowered.
        var hooked = false;
        foreach (var s in module.Structs)
            if (s.TypeParameters.IsEmpty && rule.HasValueHooks(new StructType(s.Name)))
            {
                hooked = true;
                break;
            }
        ModuleContext? context = null;
        Function[]? lowered = null;
        var anyGiven = false;
        for (var i = 0; i < module.Functions.Length; i++)
        {
            var f = module.Functions[i];
            if (hooked && rule.IsGiven(f)) anyGiven = true;
            if (!hooked && !NamesResultPlace(f)) continue;
            context ??= new ModuleContext(module);
            var made = new GivenFunction(context, rule, f).Lower();
            if (ReferenceEquals(made, f)) continue;
            lowered ??= [.. module.Functions];
            lowered[i] = made;
        }
        if (lowered is null && !anyGiven) return module;
        return module with { Functions = lowered is null ? module.Functions : [.. lowered], ResultsGiven = true };
    }

    /// <summary>Whether a function names ResultPlace, or returns without a value where its result is neither void nor a reference.</summary>
    static bool NamesResultPlace(Function f)
    {
        if (f.Return is VoidType || f.ReturnsByRef || f.IsAbstract || f.ImportLibrary is not null) return false;
        var pending = new List<object> { f.Body };
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            if (node is ResultPlace or Return { Value: null }) return true;
            Nodes.AddChildren(node, pending);
        }
        return false;
    }
}

/// <summary>One function's code with its given results' storage explicit (GivenResultsLowering).</summary>
sealed class GivenFunction
{
    readonly ModuleContext _module;
    readonly GivenResults _rule;
    readonly Function _f;
    // Whether the function's own result is given; its variables by name (its own and the pass's), for the types of its expressions.
    readonly bool _given;
    readonly Dictionary<string, HType> _variables;
    readonly Typing _types;
    // The variables a statement may give a call itself: the locals not by reference, and the parameters by value.
    readonly HashSet<string> _plainVariables = new(StringComparer.Ordinal);
    readonly List<Local> _added = [];
    // The temporaries free for another statement, by their type, once the statement that took them has ended; the local standing for
    // ResultPlace in a function whose result is not given; and the lists of temporaries of the statements done, for the next.
    readonly Dictionary<string, Stack<string>> _free = new(StringComparer.Ordinal);
    readonly Stack<List<(string Name, HType Type)>> _spare = new();
    string? _resultLocal;
    int _next;
    bool _changed;

    public GivenFunction(ModuleContext module, GivenResults rule, Function f)
    {
        _module = module;
        _rule = rule;
        _f = f;
        _given = rule.IsGiven(f);
        _variables = Borrowing.VariablesOf(f);
        _types = new Typing(module, _variables, f.Return);
        foreach (var l in f.Locals) if (!l.ByRef) _plainVariables.Add(l.Name);
        foreach (var p in f.Parameters) if (!p.ByRef && !p.InPlaceWhereInMemory) _plainVariables.Add(p.Name);
    }

    public Function Lower()
    {
        if (_f.IsAbstract || _f.ImportLibrary is not null) return _f;
        var body = Block(_f.Body);
        if (!_changed) return _f;
        return _f with { Body = body, Locals = _added.Count == 0 ? _f.Locals : _f.Locals.AddRange(_added) };
    }

    // ----- Statements -----

    Block Block(Block b)
    {
        Stmt[]? made = null;
        for (var i = 0; i < b.Statements.Length; i++)
        {
            var s = b.Statements[i];
            var lowered = Statement(s);
            if (ReferenceEquals(lowered, s)) continue;
            made ??= [.. b.Statements];
            made[i] = lowered;
        }
        return made is null ? b : b with { Statements = [.. made] };
    }

    Stmt Statement(Stmt s)
    {
        switch (s)
        {
            case Block b:
                return Block(b);
            case If i:
            {
                var condition = Condition(i.Condition, i.Span);
                var then = Block(i.Then);
                var otherwise = i.Else is null ? null : Block(i.Else);
                return ReferenceEquals(condition, i.Condition) && ReferenceEquals(then, i.Then) && ReferenceEquals(otherwise, i.Else) ? i
                    : i with { Condition = condition, Then = then, Else = otherwise };
            }
            case While w:
            {
                var condition = Condition(w.Condition, w.Span);
                var body = Block(w.Body);
                var step = w.Step is null ? null : Block(w.Step);
                return ReferenceEquals(condition, w.Condition) && ReferenceEquals(body, w.Body) && ReferenceEquals(step, w.Step) ? w
                    : w with { Condition = condition, Body = body, Step = step };
            }
            case BreakableBlock bb:
                return Switch(bb);
            case Try t:
            {
                var body = Block(t.Body);
                Catch[]? catches = null;
                for (var k = 0; k < t.Catches.Length; k++)
                {
                    var c = t.Catches[k];
                    var filter = c.Filter is null ? null : Condition(c.Filter, t.Span);
                    var handler = Block(c.Body);
                    if (ReferenceEquals(filter, c.Filter) && ReferenceEquals(handler, c.Body)) continue;
                    catches ??= [.. t.Catches];
                    catches[k] = c with { Filter = filter, Body = handler };
                }
                var final = t.Finally is null ? null : Block(t.Finally);
                return ReferenceEquals(body, t.Body) && catches is null && ReferenceEquals(final, t.Finally) ? t
                    : t with { Body = body, Catches = catches is null ? t.Catches : [.. catches], Finally = final };
            }
            case Return r:
                return Returned(r);
            case Assign a:
            {
                var temps = Temps();
                return Wrapped(Assigned(a, temps, statement: true), temps, a.Span);
            }
            case StoreUncounted su:
            {
                var temps = Temps();
                var pointer = X(su.Pointer, temps);
                var value = X(su.Value, temps);
                return Wrapped(ReferenceEquals(pointer, su.Pointer) && ReferenceEquals(value, su.Value) ? su : su with { Pointer = pointer, Value = value }, temps, su.Span);
            }
            case ExprStmt e:
            {
                var temps = Temps();
                return Wrapped(Expressed(e, temps), temps, e.Span);
            }
            case BindRef br:
            {
                var temps = Temps();
                var place = X(br.Place, temps);
                return Wrapped(ReferenceEquals(place, br.Place) ? br : br with { Place = place }, temps, br.Span);
            }
            case Free fr:
            {
                var temps = Temps();
                var instance = X(fr.Instance, temps);
                return Wrapped(ReferenceEquals(instance, fr.Instance) ? fr : fr with { Instance = instance }, temps, fr.Span);
            }
            case EndInstance ei:
            {
                var temps = Temps();
                var instance = X(ei.Instance, temps);
                return Wrapped(ReferenceEquals(instance, ei.Instance) ? ei : ei with { Instance = instance }, temps, ei.Span);
            }
            case Throw th:
            {
                var temps = Temps();
                var exception = X(th.Exception, temps);
                return Wrapped(ReferenceEquals(exception, th.Exception) ? th : th with { Exception = exception }, temps, th.Span);
            }
            case FailFast ff when ff.Message is { } message:
            {
                var temps = Temps();
                var lowered = X(message, temps);
                return Wrapped(ReferenceEquals(lowered, message) ? ff : ff with { Message = lowered }, temps, ff.Span);
            }
            default:
                // A label, a goto, a break, a continue, a rethrow, the finalizers run, an initializer ensured: no expression.
                return s;
        }
    }

    /// <summary>
    /// A switch (a breakable block whose first statement assigns its selector to a local, as the frontends lower one): the selector's
    /// temporaries are the whole switch's, ended after it, as dcc64 37.0 ends a case selector's; any other breakable block as a block.
    /// </summary>
    Stmt Switch(BreakableBlock bb)
    {
        if (bb.Body.Statements is not [Assign { Target: LocalRef } selector, ..])
        {
            var body = Block(bb.Body);
            return ReferenceEquals(body, bb.Body) ? bb : bb with { Body = body };
        }
        var temps = Temps();
        var value = X(selector.Value, temps);
        // The rest lowered while the selector's temporaries are taken, so that none of its statements shares one.
        var rest = new Stmt[bb.Body.Statements.Length];
        var changed = !ReferenceEquals(value, selector.Value);
        rest[0] = changed ? selector with { Value = value } : selector;
        for (var i = 1; i < rest.Length; i++)
        {
            rest[i] = Statement(bb.Body.Statements[i]);
            changed |= !ReferenceEquals(rest[i], bb.Body.Statements[i]);
        }
        var made = changed ? bb with { Body = bb.Body with { Statements = [.. rest] } } : bb;
        return Wrapped(made, temps, bb.Span);
    }

    /// <summary>
    /// A condition, an if's, a loop's or a filter's, its temporaries begun and ended at each evaluation, before the branch or the body
    /// runs: a sequence whose cleanups end them and whose value is a flag holding the condition.
    /// </summary>
    Expr Condition(Expr condition, SourceSpan? span)
    {
        var temps = Temps();
        var value = X(condition, temps);
        if (temps.Count == 0)
        {
            Done(temps);
            return value;
        }
        var flag = Taken(HType.Bool);
        var statements = Nested(new Assign(new LocalRef(flag), value) { Span = condition.Span ?? span }, temps, span);
        Done(temps);
        Free(flag, HType.Bool);
        return new Sequence(statements, new LocalRef(flag)) { Span = condition.Span ?? span };
    }

    /// <summary>
    /// A return. In a function whose result is given: a call whose result is given given ResultPlace where its arguments do not name it
    /// and its result is not a fixed-length array, any other value stored into ResultPlace as the type's assignment (such a call's
    /// through a temporary), then a return without a value. In any other function: a return without a value returns the local standing
    /// for ResultPlace.
    /// </summary>
    Stmt Returned(Return r)
    {
        if (r.Value is not { } returned)
        {
            if (_given || _f.Return is VoidType || _f.ReturnsByRef) return r;
            _changed = true;
            return new Return(new LocalRef(ResultLocal())) { Span = r.Span };
        }
        var temps = Temps();
        if (!_given)
        {
            var value = X(returned, temps);
            return Wrapped(ReferenceEquals(value, returned) ? r : r with { Value = value }, temps, r.Span);
        }
        _changed = true;
        Stmt stored;
        if (GivenResult(returned) is { } result && !_rule.IsFixedArray(result) && !Names(returned, null))
            stored = new ExprStmt(new GivenCall(Called(returned, temps), new ResultPlace { Span = r.Span }) { Span = r.Span }) { Span = r.Span };
        else
        {
            var value = X(returned, temps);
            stored = value is ResultPlace ? new Block(Empty<Stmt>.Array) : Assignment(new ResultPlace { Span = r.Span }, value, _f.Return, r.Span);
        }
        return Wrapped(new Block([stored, new Return(null) { Span = r.Span }]) { Span = r.Span }, temps, r.Span);
    }

    /// <summary>
    /// An assignment. Of a call whose result is given: as a statement (not a sequence's), to a local or a parameter by value of its type
    /// that its arguments do not name, or to ResultPlace in a function whose result is given that they do not name, the call given the
    /// target itself, unless its result is a fixed-length array; to any other target, and of a fixed-length array's result, the call
    /// given a temporary and the type's assignment of it to the target. Any other assignment with its parts lowered.
    /// </summary>
    Stmt Assigned(Assign a, List<(string Name, HType Type)> temps, bool statement)
    {
        // In a sequence, an assignment of such a call (the specialization pass's temporary for an argument passed in place) copies the
        // temporary the call is given, as any value of the sequence is assigned.
        if (statement && GivenResult(a.Value) is { } result)
        {
            _changed = true;
            // A fixed-length array's result is never given its target itself (StructDef.FixedArray), as dcc64 37.0 makes a static array's.
            var itself = !_rule.IsFixedArray(result);
            var variable = a.Target switch { LocalRef l => l.Name, ParamRef p => p.Name, _ => null };
            if (itself && variable is not null && _plainVariables.Contains(variable) && _variables[variable] == result && !Names(a.Value, variable))
                return new ExprStmt(new GivenCall(Called(a.Value, temps), a.Target) { Span = a.Span }) { Span = a.Span };
            if (itself && a.Target is ResultPlace && _given && !Names(a.Value, null))
                return new ExprStmt(new GivenCall(Called(a.Value, temps), a.Target) { Span = a.Span }) { Span = a.Span };
            var call = Called(a.Value, temps);
            var storage = Temporary(result, temps);
            var target = X(a.Target, temps);
            return new Block([new ExprStmt(new GivenCall(call, storage) { Span = a.Span }) { Span = a.Span }, Assignment(target, storage, result, a.Span)]) { Span = a.Span };
        }
        var to = X(a.Target, temps);
        var value = X(a.Value, temps);
        return ReferenceEquals(to, a.Target) && ReferenceEquals(value, a.Value) ? a : a with { Target = to, Value = value };
    }

    /// <summary>An expression statement: a call whose result is given given a temporary, its result left there to end; any other lowered.</summary>
    Stmt Expressed(ExprStmt e, List<(string Name, HType Type)> temps)
    {
        if (GivenResult(e.Expression) is { } result)
        {
            _changed = true;
            var call = Called(e.Expression, temps);
            return new ExprStmt(new GivenCall(call, Temporary(result, temps)) { Span = e.Span }) { Span = e.Span };
        }
        var lowered = X(e.Expression, temps);
        return ReferenceEquals(lowered, e.Expression) ? e : e with { Expression = lowered };
    }

    /// <summary>The type's assignment of a place's value to a target: its struct's Assigner where it names one and the value is a place, else a copy.</summary>
    Stmt Assignment(Expr target, Expr value, HType type, SourceSpan? span) =>
        type is StructType s && _module.Structs.TryGetValue(s.Name, out var definition) && definition.Assigner is { } assigner && IsPlace(value)
            ? new ExprStmt(new Call(assigner, [target, value]) { Span = span }) { Span = span }
            : new Assign(target, value) { Span = span };

    /// <summary>A place, as the verifier takes one (its IsPlace): what a parameter by reference, an Assigner's among them, takes.</summary>
    bool IsPlace(Expr e) => e switch
    {
        LocalRef or ParamRef or GlobalRef or ArrayElement or Deref or ResultPlace => true,
        Call c => _module.Functions.TryGetValue(c.Function, out var callee) && callee.ReturnsByRef,
        FieldRef f => !_module.Structs.ContainsKey(f.Class) || IsPlace(f.Instance),
        Sequence s => IsPlace(s.Value),
        _ => false,
    };

    // ----- The statement's temporaries -----

    /// <summary>A list for a statement's temporaries, a spare one where there is one.</summary>
    List<(string Name, HType Type)> Temps() => _spare.Count > 0 ? _spare.Pop() : [];

    /// <summary>A statement's temporaries free for the statements after it, and their list spare.</summary>
    void Done(List<(string Name, HType Type)> temps)
    {
        foreach (var (name, type) in temps) Free(name, type);
        temps.Clear();
        _spare.Push(temps);
    }

    /// <summary>A temporary of a given result's type for the statement being lowered, begun when it starts and ended when it ends.</summary>
    LocalRef Temporary(HType type, List<(string Name, HType Type)> temps)
    {
        var name = Taken(type);
        temps.Add((name, type));
        return new LocalRef(name);
    }

    /// <summary>A local of a type for the pass's use, one free since its statement ended or a new one.</summary>
    string Taken(HType type)
    {
        var key = Key(type);
        if (_free.TryGetValue(key, out var free) && free.Count > 0) return free.Pop();
        string name;
        do name = "$given" + _next++; while (_variables.ContainsKey(name));
        _variables[name] = type;
        _added.Add(new Local(name, type));
        return name;
    }

    void Free(string name, HType type)
    {
        var key = Key(type);
        if (!_free.TryGetValue(key, out var free)) _free[key] = free = new Stack<string>();
        free.Push(name);
    }

    static string Key(HType type) => type is StructType s ? s.Name : type.ToString();

    /// <summary>The local standing for ResultPlace in a function whose result is not given: of the result's zero, made when first asked.</summary>
    string ResultLocal()
    {
        if (_resultLocal is { } known) return known;
        var name = "$result";
        for (var n = 1; _variables.ContainsKey(name); n++) name = "$result" + n;
        _variables[name] = _f.Return;
        _added.Add(new Local(name, _f.Return));
        return _resultLocal = name;
    }

    /// <summary>
    /// A statement with its temporaries: each begun before it, the first first, and ended by a finally around what follows its beginning,
    /// so that the last begun is ended first, on every exit, and one whose beginning raises ends those begun before it.
    /// </summary>
    Stmt Wrapped(Stmt made, List<(string Name, HType Type)> temps, SourceSpan? span)
    {
        if (temps.Count == 0)
        {
            Done(temps);
            return made;
        }
        var statements = Nested(made, temps, span);
        Done(temps);
        return new Block(statements) { Span = span };
    }

    /// <summary>The statements that begin each temporary, then the statement, each temporary's end in a finally around what follows its beginning.</summary>
    ImmutableArray<Stmt> Nested(Stmt made, List<(string Name, HType Type)> temps, SourceSpan? span)
    {
        ImmutableArray<Stmt> inner = made is Block b ? b.Statements : [made];
        for (var k = temps.Count - 1; k >= 0; k--)
        {
            var (name, type) = temps[k];
            var begin = Begin(name, type, span);
            var end = End(name, type, span);
            inner = end.IsEmpty ? [.. begin, .. inner] : [.. begin, new Try(new Block(inner) { Span = span }, Empty<Catch>.Array, new Block(end) { Span = span }) { Span = span }];
        }
        return inner;
    }

    /// <summary>A temporary begun: its zero, then its struct's ValueInitializer where it names one (ValueHook's Initialize).</summary>
    ImmutableArray<Stmt> Begin(string name, HType type, SourceSpan? span)
    {
        Stmt zero = new Assign(new LocalRef(name), new Default(type) { Span = span }) { Span = span };
        return type is StructType s && _module.Structs.TryGetValue(s.Name, out var definition) && definition.ValueInitializer is { } initializer
            ? [zero, new ExprStmt(new Call(initializer, [new LocalRef(name)]) { Span = span }) { Span = span }]
            : [zero];
    }

    /// <summary>A temporary ended: its struct's Finalizer where it names one, else its zero where it holds counted parts (ValueHook's Finalize).</summary>
    ImmutableArray<Stmt> End(string name, HType type, SourceSpan? span)
    {
        if (type is StructType s && _module.Structs.TryGetValue(s.Name, out var definition) && definition.Finalizer is { } finalizer)
            return [new ExprStmt(new Call(finalizer, [new LocalRef(name)]) { Span = span }) { Span = span }];
        return _module.IsCounted(type) ? [new Assign(new LocalRef(name), new Default(type) { Span = span }) { Span = span }] : Empty<Stmt>.Array;
    }

    // ----- Calls -----

    /// <summary>The result type of a call (a Call, a VirtualCall or an Invoke) whose result is given; null for anything else.</summary>
    HType? GivenResult(Expr e)
    {
        switch (e)
        {
            case Call c:
                return _module.Functions.TryGetValue(c.Function, out var callee) && _rule.IsGiven(callee) ? callee.Return : null;
            case VirtualCall vc:
                return _module.Functions.TryGetValue(vc.Function, out var target) && _rule.IsGiven(target) ? target.Return : null;
            case Invoke iv:
                return _types.TypeOf(iv.Delegate) is DelegateType d && _rule.IsGiven(d) ? d.Return : null;
            default:
                return null;
        }
    }

    /// <summary>A call whose result is given, its delegate and arguments lowered.</summary>
    Expr Called(Expr call, List<(string Name, HType Type)> temps) => call switch
    {
        Call c => Arguments(c.Arguments, temps) is var arguments && arguments == c.Arguments ? c : c with { Arguments = arguments },
        VirtualCall vc => Arguments(vc.Arguments, temps) is var arguments && arguments == vc.Arguments ? vc : vc with { Arguments = arguments },
        Invoke iv => X(iv.Delegate, temps) is var invoked && Arguments(iv.Arguments, temps) is var arguments
            && ReferenceEquals(invoked, iv.Delegate) && arguments == iv.Arguments ? iv : iv with { Delegate = invoked, Arguments = arguments },
        _ => throw new InvalidOperationException("a given result's call that is not a call"),
    };

    /// <summary>
    /// Whether a call's delegate or arguments name a variable, a local or a parameter (variable), or ResultPlace (null): a read of it, its
    /// address taken, or a part of it, anywhere in them.
    /// </summary>
    static bool Names(Expr call, string? variable)
    {
        var pending = new List<object>();
        switch (call)
        {
            case Call c: foreach (var a in c.Arguments) pending.Add(a); break;
            case VirtualCall vc: foreach (var a in vc.Arguments) pending.Add(a); break;
            case Invoke iv:
                pending.Add(iv.Delegate);
                foreach (var a in iv.Arguments) pending.Add(a);
                break;
        }
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            if (variable is null ? node is ResultPlace : node is LocalRef l && l.Name == variable || node is ParamRef p && p.Name == variable) return true;
            Nodes.AddChildren(node, pending);
        }
        return false;
    }

    // ----- Expressions -----

    ImmutableArray<Expr> Arguments(ImmutableArray<Expr> arguments, List<(string Name, HType Type)> temps)
    {
        Expr[]? made = null;
        for (var i = 0; i < arguments.Length; i++)
        {
            var lowered = X(arguments[i], temps);
            if (ReferenceEquals(lowered, arguments[i])) continue;
            made ??= [.. arguments];
            made[i] = lowered;
        }
        return made is null ? arguments : [.. made];
    }

    Expr? Maybe(Expr? e, List<(string Name, HType Type)> temps) => e is null ? null : X(e, temps);

    ImmutableArray<Stmt> Sequenced(ImmutableArray<Stmt> statements, List<(string Name, HType Type)> temps)
    {
        Stmt[]? made = null;
        for (var i = 0; i < statements.Length; i++)
        {
            var lowered = InSequence(statements[i], temps);
            if (ReferenceEquals(lowered, statements[i])) continue;
            made ??= [.. statements];
            made[i] = lowered;
        }
        return made is null ? statements : [.. made];
    }

    /// <summary>A sequence's statement, whose temporaries are its expression's statement's: no target is given itself there.</summary>
    Stmt InSequence(Stmt s, List<(string Name, HType Type)> temps)
    {
        switch (s)
        {
            case Assign a: return Assigned(a, temps, statement: false);
            case StoreUncounted su:
            {
                var pointer = X(su.Pointer, temps);
                var value = X(su.Value, temps);
                return ReferenceEquals(pointer, su.Pointer) && ReferenceEquals(value, su.Value) ? su : su with { Pointer = pointer, Value = value };
            }
            case ExprStmt e: return Expressed(e, temps);
            case BindRef br: return X(br.Place, temps) is var place && ReferenceEquals(place, br.Place) ? br : br with { Place = place };
            case Free fr: return X(fr.Instance, temps) is var instance && ReferenceEquals(instance, fr.Instance) ? fr : fr with { Instance = instance };
            case Try { Catches.IsEmpty: true, Finally: { } cleanup } t:
            {
                var body = Sequenced(t.Body.Statements, temps);
                var final = Sequenced(cleanup.Statements, temps);
                return body == t.Body.Statements && final == cleanup.Statements ? t
                    : t with { Body = t.Body with { Statements = body }, Finally = cleanup with { Statements = final } };
            }
            default:
                return s;
        }
    }

    /// <summary>
    /// An expression with its calls whose results are given each given a temporary of the statement, as a sequence of the given call
    /// whose value is the temporary, in the order the expression evaluates them, and ResultPlace a local where the function's result is
    /// not given; an expression without either as it is.
    /// </summary>
    Expr X(Expr e, List<(string Name, HType Type)> temps)
    {
        switch (e)
        {
            case LocalRef or ParamRef or Const or Default or GlobalRef or LiveObjects or SystemValue or ClassHandle or TypeName or SizeOf
                or FieldOffset or ContainsReferences or IsValueType or FunctionAddress or FunctionCode or NewOf or TypeFact:
                return e;
            case ResultPlace:
                if (_given) return e;
                _changed = true;
                return new LocalRef(ResultLocal()) { Span = e.Span };
            case Call or VirtualCall or Invoke when GivenResult(e) is { } result:
            {
                _changed = true;
                var call = Called(e, temps);
                var storage = Temporary(result, temps);
                return new Sequence([new ExprStmt(new GivenCall(call, storage) { Span = e.Span }) { Span = e.Span }], storage) { Span = e.Span };
            }
            case Call c: return Arguments(c.Arguments, temps) is var ca && ca == c.Arguments ? c : c with { Arguments = ca };
            case VirtualCall vc: return Arguments(vc.Arguments, temps) is var va && va == vc.Arguments ? vc : vc with { Arguments = va };
            case Invoke iv:
            {
                var invoked = X(iv.Delegate, temps);
                var arguments = Arguments(iv.Arguments, temps);
                return ReferenceEquals(invoked, iv.Delegate) && arguments == iv.Arguments ? iv : iv with { Delegate = invoked, Arguments = arguments };
            }
            case FieldRef f: return X(f.Instance, temps) is var fi && ReferenceEquals(fi, f.Instance) ? f : f with { Instance = fi };
            case Binary b:
            {
                var left = X(b.Left, temps);
                var right = X(b.Right, temps);
                return ReferenceEquals(left, b.Left) && ReferenceEquals(right, b.Right) ? b : b with { Left = left, Right = right };
            }
            case Unary u: return X(u.Operand, temps) is var operand && ReferenceEquals(operand, u.Operand) ? u : u with { Operand = operand };
            case Hnir.Convert cv: return X(cv.Value, temps) is var converted && ReferenceEquals(converted, cv.Value) ? cv : cv with { Value = converted };
            case Conditional cd:
            {
                var condition = X(cd.Condition, temps);
                var then = X(cd.Then, temps);
                var otherwise = X(cd.Else, temps);
                return ReferenceEquals(condition, cd.Condition) && ReferenceEquals(then, cd.Then) && ReferenceEquals(otherwise, cd.Else) ? cd
                    : cd with { Condition = condition, Then = then, Else = otherwise };
            }
            case Sequence sq:
            {
                var statements = Sequenced(sq.Statements, temps);
                var value = X(sq.Value, temps);
                return statements == sq.Statements && ReferenceEquals(value, sq.Value) ? sq : sq with { Statements = statements, Value = value };
            }
            case ArrayElement ae:
            {
                var array = X(ae.Array, temps);
                var index = X(ae.Index, temps);
                return ReferenceEquals(array, ae.Array) && ReferenceEquals(index, ae.Index) ? ae : ae with { Array = array, Index = index };
            }
            case ArrayLength al: return X(al.Array, temps) is var la && ReferenceEquals(la, al.Array) ? al : al with { Array = la };
            case ArrayIsUnique au: return X(au.Array, temps) is var ua && ReferenceEquals(ua, au.Array) ? au : au with { Array = ua };
            case ResizeArray ra:
            {
                var array = X(ra.Array, temps);
                var length = X(ra.Length, temps);
                return ReferenceEquals(array, ra.Array) && ReferenceEquals(length, ra.Length) ? ra : ra with { Array = array, Length = length };
            }
            case NewArray na: return X(na.Length, temps) is var nl && ReferenceEquals(nl, na.Length) ? na : na with { Length = nl };
            case New n: return Arguments(n.Arguments, temps) is var na2 && na2 == n.Arguments ? n : n with { Arguments = na2 };
            case NewThrough nt:
            {
                var handle = X(nt.Handle, temps);
                var arguments = Arguments(nt.Arguments, temps);
                return ReferenceEquals(handle, nt.Handle) && arguments == nt.Arguments ? nt : nt with { Handle = handle, Arguments = arguments };
            }
            case BeginInstance bi:
            {
                var handle = X(bi.Handle, temps);
                var memory = Maybe(bi.Memory, temps);
                return ReferenceEquals(handle, bi.Handle) && ReferenceEquals(memory, bi.Memory) ? bi : bi with { Handle = handle, Memory = memory };
            }
            case ClassOf cof: return X(cof.Instance, temps) is var ci && ReferenceEquals(ci, cof.Instance) ? cof : cof with { Instance = ci };
            case ClassHandleCall hc: return Arguments(hc.Arguments, temps) is var ha && ha == hc.Arguments ? hc : hc with { Arguments = ha };
            case CopyOf co: return X(co.Object, temps) is var co2 && ReferenceEquals(co2, co.Object) ? co : co with { Object = co2 };
            case MakeDelegate md: return Maybe(md.Target, temps) is var mt && ReferenceEquals(mt, md.Target) ? md : md with { Target = mt };
            case CombineDelegates cd:
            {
                var left = X(cd.Left, temps);
                var right = X(cd.Right, temps);
                return ReferenceEquals(left, cd.Left) && ReferenceEquals(right, cd.Right) ? cd : cd with { Left = left, Right = right };
            }
            case RemoveDelegate rd:
            {
                var source = X(rd.Source, temps);
                var value = X(rd.Value, temps);
                return ReferenceEquals(source, rd.Source) && ReferenceEquals(value, rd.Value) ? rd : rd with { Source = source, Value = value };
            }
            case DelegatesEqual de:
            {
                var left = X(de.Left, temps);
                var right = X(de.Right, temps);
                return ReferenceEquals(left, de.Left) && ReferenceEquals(right, de.Right) ? de : de with { Left = left, Right = right };
            }
            case DelegateCode dc: return X(dc.Delegate, temps) is var dd && ReferenceEquals(dd, dc.Delegate) ? dc : dc with { Delegate = dd };
            case DelegateTarget dt: return X(dt.Delegate, temps) is var td && ReferenceEquals(td, dt.Delegate) ? dt : dt with { Delegate = td };
            case DelegateOf dof:
            {
                var code = X(dof.Code, temps);
                var target = X(dof.Target, temps);
                return ReferenceEquals(code, dof.Code) && ReferenceEquals(target, dof.Target) ? dof : dof with { Code = code, Target = target };
            }
            case IsInstance ii: return X(ii.Value, temps) is var iv2 && ReferenceEquals(iv2, ii.Value) ? ii : ii with { Value = iv2 };
            case ThrowExpression te: return X(te.Exception, temps) is var tx && ReferenceEquals(tx, te.Exception) ? te : te with { Exception = tx };
            case MakeNullable mn: return X(mn.Value, temps) is var mv && ReferenceEquals(mv, mn.Value) ? mn : mn with { Value = mv };
            case HasValue hv: return X(hv.Nullable, temps) is var hn && ReferenceEquals(hn, hv.Nullable) ? hv : hv with { Nullable = hn };
            case ValueOf vo: return X(vo.Nullable, temps) is var vn && ReferenceEquals(vn, vo.Nullable) ? vo : vo with { Nullable = vn };
            case StringLength sl: return X(sl.String, temps) is var ss && ReferenceEquals(ss, sl.String) ? sl : sl with { String = ss };
            case StringChar sc:
            {
                var text = X(sc.String, temps);
                var index = X(sc.Index, temps);
                return ReferenceEquals(text, sc.String) && ReferenceEquals(index, sc.Index) ? sc : sc with { String = text, Index = index };
            }
            case StringOf so:
            {
                var source = X(so.Source, temps);
                var start = X(so.Start, temps);
                var length = X(so.Length, temps);
                return ReferenceEquals(source, so.Source) && ReferenceEquals(start, so.Start) && ReferenceEquals(length, so.Length) ? so
                    : so with { Source = source, Start = start, Length = length };
            }
            case UniqueString us:
            {
                var place = X(us.Place, temps);
                var length = Maybe(us.Length, temps);
                return ReferenceEquals(place, us.Place) && ReferenceEquals(length, us.Length) ? us : us with { Place = place, Length = length };
            }
            case Take tk: return X(tk.Place, temps) is var tp && ReferenceEquals(tp, tk.Place) ? tk : tk with { Place = tp };
            case TypeNameOf tn: return X(tn.Instance, temps) is var ti && ReferenceEquals(ti, tn.Instance) ? tn : tn with { Instance = ti };
            case Box bx: return X(bx.Value, temps) is var bv && ReferenceEquals(bv, bx.Value) ? bx : bx with { Value = bv };
            case Unbox ub: return X(ub.Object, temps) is var uo && ReferenceEquals(uo, ub.Object) ? ub : ub with { Object = uo };
            case TypeTest tt: return X(tt.Value, temps) is var tv && ReferenceEquals(tv, tt.Value) ? tt : tt with { Value = tv };
            case IdentityHash ih: return X(ih.Instance, temps) is var hi && ReferenceEquals(hi, ih.Instance) ? ih : ih with { Instance = hi };
            case BitCast bc: return X(bc.Value, temps) is var bcv && ReferenceEquals(bcv, bc.Value) ? bc : bc with { Value = bcv };
            case SquareRoot sr: return X(sr.Value, temps) is var srv && ReferenceEquals(srv, sr.Value) ? sr : sr with { Value = srv };
            case FusedMultiplyAdd fma:
            {
                var x = X(fma.X, temps);
                var y = X(fma.Y, temps);
                var z = X(fma.Z, temps);
                return ReferenceEquals(x, fma.X) && ReferenceEquals(y, fma.Y) && ReferenceEquals(z, fma.Z) ? fma : fma with { X = x, Y = y, Z = z };
            }
            case MultiplyHigh mh:
            {
                var left = X(mh.Left, temps);
                var right = X(mh.Right, temps);
                return ReferenceEquals(left, mh.Left) && ReferenceEquals(right, mh.Right) ? mh : mh with { Left = left, Right = right };
            }
            case LeadingZeroCount lz: return X(lz.Value, temps) is var lzv && ReferenceEquals(lzv, lz.Value) ? lz : lz with { Value = lzv };
            case MakeVector mv2: return Arguments(mv2.Elements, temps) is var me && me == mv2.Elements ? mv2 : mv2 with { Elements = me };
            case VectorElement ve:
            {
                var vector = X(ve.Vector, temps);
                var index = X(ve.Index, temps);
                return ReferenceEquals(vector, ve.Vector) && ReferenceEquals(index, ve.Index) ? ve : ve with { Vector = vector, Index = index };
            }
            case AddressOf ao: return X(ao.Place, temps) is var ap && ReferenceEquals(ap, ao.Place) ? ao : ao with { Place = ap };
            case Deref d: return X(d.Pointer, temps) is var dp && ReferenceEquals(dp, d.Pointer) ? d : d with { Pointer = dp };
            case StackAlloc sa: return X(sa.Count, temps) is var sc2 && ReferenceEquals(sc2, sa.Count) ? sa : sa with { Count = sc2 };
            case RegionCall rc: return Arguments(rc.Arguments, temps) is var ra2 && ra2 == rc.Arguments ? rc : rc with { Arguments = ra2 };
            case ElementTypeCall et: return Arguments(et.Arguments, temps) is var ea && ea == et.Arguments ? et : et with { Arguments = ea };
            case Atomic at:
            {
                var place = Maybe(at.Place, temps);
                var value = Maybe(at.Value, temps);
                var comparand = Maybe(at.Comparand, temps);
                return ReferenceEquals(place, at.Place) && ReferenceEquals(value, at.Value) && ReferenceEquals(comparand, at.Comparand) ? at
                    : at with { Place = place, Value = value, Comparand = comparand };
            }
            default:
                // What the pass meets only before specialization (a constrained call, a value hook) or after the lifetime lowering (a
                // retain), or a given call: left as it is, the verifier refusing it after the pass where it holds what needed lowering.
                return e;
        }
    }
}
