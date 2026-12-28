// Moves at a last use, for the lifetime lowering (TO-DO "Native C#: A Last Use Moved, Not Retained and Released"; the LNIR
// implementation.md, "Moves at a last use" and "Parameters handed over"). Where an owned variable's value goes into something that takes
// ownership (a store, a return, a box, an argument its callee takes over) and the variable is never read again before it is
// written, the lowering hands the value over and clears the variable, where it retained the copy and released the original
// when the function ended. LastUses finds those reads; HandedOver finds the parameters whose callers hand their arguments over.
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCompiler.Lnir;

/// <summary>
/// Which reads of a function's candidate variables (owned, of a type whose end runs no code, never exposed to a call by reference)
/// are last, each in a use that takes ownership: after the read no path of the function reads the variable before it is written
/// again, through a loop's next round, a finally block, a catch clause or a filter an exception may reach, or as an operand still in
/// use by an operation around the read (an argument the call borrows until it returns, an operand of the operator, a store's place
/// read at the store). Live sets are bits, one per candidate, at most 64; others are never moved. A read that occurs more than once
/// in the tree (a node shared) is last only where it is last at each occurrence. A function with a goto is not analyzed.
/// </summary>
sealed class LastUses
{
    /// <summary>Where control goes from inside a statement other than to the next one: the live sets there.</summary>
    readonly record struct Exits(ulong Break, ulong Continue, ulong Return, ulong Throw);

    readonly ModuleContext _module;
    readonly Typing _types;
    readonly Function _function;
    readonly Dictionary<string, int> _bits = new(StringComparer.Ordinal);
    readonly Dictionary<Expr, bool> _reads = new(ReferenceEqualityComparer.Instance);
    // Each loop's live set at its head when last walked: a later walk of the loop, the one around it gone round again, starts there.
    Dictionary<While, ulong>? _heads;
    bool _abandoned;

    public LastUses(ModuleContext module, Typing types, Function function, IEnumerable<string> candidates)
    {
        _module = module;
        _types = types;
        _function = function;
        foreach (var name in candidates)
            if (_bits.Count < 64 && !_bits.ContainsKey(name)) _bits[name] = _bits.Count;
        if (_bits.Count > 0) Statement(function.Body, 0, new Exits(0, 0, 0, 0));
    }

    /// <summary>Whether a read (a LocalRef or ParamRef node of the function's body) is a last use in a use that takes ownership.</summary>
    public bool IsLast(Expr read) => !_abandoned && _reads.TryGetValue(read, out var last) && last;

    /// <summary>
    /// The variable a use that takes ownership of an expression reads, where the expression only passes a variable's value on as the
    /// lowering lowers it (FunctionLowering.Lower): a conversion that keeps the value, a nullable made or its value taken, a
    /// sequence's value; null for any other expression.
    /// </summary>
    public static Expr? MovedRead(ModuleContext module, Typing types, Expr e) => e switch
    {
        LocalRef or ParamRef => e,
        Hnir.Convert cv when Passes(module, types, cv) => MovedRead(module, types, cv.Value),
        MakeNullable mn when module.IsCounted(types.TypeOf(mn)) => MovedRead(module, types, mn.Value),
        ValueOf vo when module.IsCounted(types.TypeOf(vo)) => MovedRead(module, types, vo.Nullable),
        Sequence sq => MovedRead(module, types, sq.Value),
        _ => null,
    };

    /// <summary>Whether a conversion passes its operand's ownership on, as the lowering's last case of Convert does.</summary>
    static bool Passes(ModuleContext module, Typing types, Hnir.Convert cv)
    {
        var from = types.TypeOf(cv.Value);
        if (from is StructType or PrimitiveType && cv.To is InterfaceType) return false;
        if (module.IsQuery(from, cv.To)) return false;
        return module.IsCounted(cv.To) || !module.IsCounted(from);
    }

    bool Counted(Expr e) => _module.IsCounted(_types.TypeOf(e));

    ulong Bit(Expr e) => _bits.TryGetValue(e is LocalRef l ? l.Name : ((ParamRef)e).Name, out var index) ? 1UL << index : 0;

    void Record(Expr read, bool dead) => _reads[read] = _reads.TryGetValue(read, out var was) ? was && dead : dead;

    // ----- Statements: each walked backwards from what is live after it to what is live before it -----

    ulong Statement(Stmt s, ulong after, Exits x)
    {
        switch (s)
        {
            case Block b:
                for (int i = b.Statements.Length - 1; i >= 0; i--) after = Statement(b.Statements[i], after, x);
                return after;
            case Assign a:
            {
                var live = after;
                var whole = a.Target is LocalRef or ParamRef ? Bit(a.Target) : 0;
                // A variable written whole is dead before the store; any other place's variables (its object, its array and index,
                // the struct it is a field of) are read at the store, after the value.
                if (a.Target is LocalRef or ParamRef) live &= ~whole;
                else live |= Mentioned(a.Target);
                live = Expression(a.Value, live | x.Throw, Counted(a.Target), x);
                if (a.Target is not (LocalRef or ParamRef)) live = Expression(a.Target, live, false, x);
                return live | x.Throw;
            }
            case StoreUncounted su:
            {
                // Pointer is evaluated before Value; Value is read uncounted, never moved.
                var live = Expression(su.Value, after | x.Throw, false, x);
                return Expression(su.Pointer, live | x.Throw, false, x) | x.Throw;
            }
            case ExprStmt e:
                return Expression(e.Expression, after | x.Throw, Counted(e.Expression), x) | x.Throw;
            case If i:
            {
                var then = Statement(i.Then, after, x);
                var otherwise = i.Else is null ? after : Statement(i.Else, after, x);
                return Expression(i.Condition, then | otherwise | x.Throw, false, x) | x.Throw;
            }
            case While w:
                return Loop(w, after, x);
            case BreakableBlock bb:
                return Statement(bb.Body, after, x with { Break = after });
            case Return { Value: null }:
                return x.Return;
            case Return r:
                return Expression(r.Value!, x.Return | x.Throw, !_function.ReturnsByRef && Counted(r.Value!), x) | x.Throw;
            case Throw t:
                return Expression(t.Exception, x.Throw, false, x) | x.Throw;
            case Rethrow:
                return x.Throw;
            case FailFast ff:
                return ff.Message is null ? 0 : Expression(ff.Message, 0, false, x);
            case Free f:
                // A Free of an object slot takes its operand over (ModuleContext.TakesFreed); another reads it.
                return Expression(f.Instance, after | x.Throw, _module.TakesFreed(f, _types), x) | x.Throw;
            case EndInstance ei:
                return Expression(ei.Instance, after | x.Throw, false, x) | x.Throw;
            case BindRef b:
                return Expression(b.Place, after | x.Throw, false, x) | x.Throw;
            case EnsureInitialized:
                return after | x.Throw;
            case Break:
                return x.Break;
            case Continue:
                return x.Continue;
            case Try t:
                return Protected(t, after, x);
            default:
                // A goto or a label (or what a lowered module holds): its paths are not followed, so nothing is last.
                _abandoned = true;
                return ulong.MaxValue;
        }
    }

    /// <summary>
    /// A loop, to the least live set at its head: the condition, then the body and the step, then the head again. Each walk marks its
    /// reads; a read is last only where it is in every walk, so the last walk, with the most live, decides.
    /// </summary>
    ulong Loop(While w, ulong after, Exits x)
    {
        _heads ??= new(ReferenceEqualityComparer.Instance);
        var head = _heads.TryGetValue(w, out var known) ? known : 0;
        while (true)
        {
            var step = w.Step is null ? head : Statement(w.Step, head, x);
            var body = Statement(w.Body, step, x with { Break = after, Continue = step });
            var test = Expression(w.Condition, body | after | x.Throw, false, x) | x.Throw;
            if ((test | head) == head) break;
            head |= test;
        }
        _heads[w] = head;
        return head;
    }

    /// <summary>
    /// A try: an exception in its body may reach any clause's filter and body, the finally block and what is further out; the body's
    /// and the clauses' exits, an exception's from a clause too, go through the finally block, walked once for everything it may go
    /// on to.
    /// </summary>
    ulong Protected(Try t, ulong after, Exits x)
    {
        var through = x;
        var normal = after;
        if (t.Finally is { } final)
        {
            var entered = Statement(final, after | x.Throw | x.Return | x.Break | x.Continue, x);
            through = new Exits(entered, entered, entered, entered);
            normal = entered;
        }
        ulong reached = through.Throw;
        foreach (var c in t.Catches)
        {
            var body = Statement(c.Body, normal, through);
            if (c.Local is { } local && _bits.TryGetValue(local, out var index)) body &= ~(1UL << index);
            reached |= body;
        }
        foreach (var c in t.Catches) if (c.Filter is { } filter) reached |= Mentioned(filter);
        foreach (var c in t.Catches) if (c.Filter is { } filter) reached |= Expression(filter, reached, false, x with { Throw = reached });
        return Statement(t.Body, normal, through with { Throw = reached }) | reached;
    }

    // ----- Expressions: each walked backwards, its operands from the right -----

    /// <summary>
    /// What is live before an expression is evaluated, given what is live after; <paramref name="own"/> where it is in a use that takes
    /// ownership of its value. An operation's borrowed operands are in use until it runs, so their variables (Roots) are live while the
    /// operands to their right are evaluated.
    /// </summary>
    ulong Expression(Expr e, ulong live, bool own, Exits x)
    {
        switch (e)
        {
            case LocalRef or ParamRef:
            {
                var bit = Bit(e);
                if (bit == 0) return live;
                if (own) Record(e, (live & bit) == 0);
                return live | bit;
            }
            case Const or Default or GlobalRef or LiveObjects or FunctionAddress or FunctionCode or NewOf or TypeName or SizeOf or FieldOffset
                or SystemValue or ContainsReferences or IsValueType or ClassHandle:
                return live;
            case Sequence sq:
                live = Expression(sq.Value, live, own, x);
                for (int i = sq.Statements.Length - 1; i >= 0; i--) live = Statement(sq.Statements[i], live, x);
                return live;
            case Conditional cd:
            {
                // A counted ?: owns its result whichever branch runs: each branch is a use that takes ownership.
                var owning = Counted(cd);
                var then = Expression(cd.Then, live, owning, x);
                var otherwise = Expression(cd.Else, live, owning, x);
                return Expression(cd.Condition, then | otherwise, false, x);
            }
            case Binary { Op: BinaryOp.LogicalAnd or BinaryOp.LogicalOr } b:
                return Expression(b.Left, live | Expression(b.Right, live, false, x), false, x);
            case Hnir.Convert cv:
            {
                var from = _types.TypeOf(cv.Value);
                var owning = from is StructType or PrimitiveType && cv.To is InterfaceType ? _module.IsCounted(from) : Passes(_module, _types, cv) && own;
                return Expression(cv.Value, live, owning, x);
            }
            case MakeNullable mn:
                return Expression(mn.Value, live, own && Counted(mn), x);
            case ValueOf vo:
                return Expression(vo.Nullable, live, own && Counted(vo), x);
            case Box bx:
                return Expression(bx.Value, live, Counted(bx.Value), x);
            case Call c:
                return Arguments(c.Arguments, _module.Consumed(c.Function), 0, live, x);
            case New n:
                return Arguments(n.Arguments, _module.Consumed(n.Constructor), 1, live, x);
            case NewThrough nt:
                return Expression(nt.Handle, Arguments(nt.Arguments, 0, 1, live, x), false, x);
            case BeginInstance bi:
                return bi.Memory is null ? Expression(bi.Handle, live, false, x) : Operands(bi.Handle, bi.Memory, live, x);
            case ClassHandleCall hc:
                return Arguments(hc.Arguments, 0, 0, live, x);
            case VirtualCall vc:
                return Arguments(vc.Arguments, 0, 0, live, x);
            case ConstrainedCall cc:
                return Arguments(cc.Arguments, 0, 0, live, x);
            case RegionCall rc:
                return Arguments(rc.Arguments, 0, 0, live, x);
            case ElementTypeCall et:
                return Arguments(et.Arguments, 0, 0, live, x);
            case MakeVector mv:
                return Arguments(mv.Elements, 0, 0, live, x);
            case Invoke iv:
                return Expression(iv.Delegate, Arguments(iv.Arguments, 0, 0, live | Roots(iv.Delegate), x), false, x);
            case FieldRef f:
                return Expression(f.Instance, live, false, x);
            case ArrayElement ae:
                return Operands(ae.Array, ae.Index, live, x);
            case Binary b:
                return Operands(b.Left, b.Right, live, x);
            case StringChar sc:
                return Operands(sc.String, sc.Index, live, x);
            case MultiplyHigh mh:
                return Operands(mh.Left, mh.Right, live, x);
            case VectorElement ve:
                return Operands(ve.Vector, ve.Index, live, x);
            case CombineDelegates cb:
                return Operands(cb.Left, cb.Right, live, x);
            case DelegatesEqual de:
                return Operands(de.Left, de.Right, live, x);
            case DelegateOf dof:
                return Operands(dof.Code, dof.Target, live, x);
            case RemoveDelegate rd:
                return Operands(rd.Source, rd.Value, live, x);
            case ResizeArray ra:
                return Operands(ra.Array, ra.Length, live, x);
            case UniqueString us:
                return us.Length is null ? Expression(us.Place, live, false, x) : Operands(us.Place, us.Length, live, x);
            // A take reads its place and writes it (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a
            // Template"): a variable taken is live before it, and its read is no use a move hands on, the take being one itself.
            case Take tk:
                return Expression(tk.Place, live, false, x);
            case StringOf so:
                live |= Roots(so.Source);
                return Expression(so.Source, Expression(so.Start, Expression(so.Length, live, false, x), false, x), false, x);
            case FusedMultiplyAdd fma:
                return Expression(fma.X, Expression(fma.Y, Expression(fma.Z, live, false, x), false, x), false, x);
            case Atomic at:
            {
                live |= (at.Place is null ? 0 : Roots(at.Place)) | (at.Value is null ? 0 : Roots(at.Value));
                if (at.Comparand is not null) live = Expression(at.Comparand, live, false, x);
                if (at.Value is not null) live = Expression(at.Value, live, false, x);
                return at.Place is null ? live : Expression(at.Place, live, false, x);
            }
            case Unary u: return Expression(u.Operand, live, false, x);
            case ArrayLength al: return Expression(al.Array, live, false, x);
            case ArrayIsUnique au: return Expression(au.Array, live, false, x);
            case NewArray na: return Expression(na.Length, live, false, x);
            case CopyOf co: return Expression(co.Object, live, false, x);
            case ClassOf cof: return Expression(cof.Instance, live, false, x);
            case MakeDelegate md: return md.Target is null ? live : Expression(md.Target, live, false, x);
            case DelegateCode dc: return Expression(dc.Delegate, live, false, x);
            case DelegateTarget dt: return Expression(dt.Delegate, live, false, x);
            case IsInstance ii: return Expression(ii.Value, live, false, x);
            case ThrowExpression te: return Expression(te.Exception, live, false, x);
            case HasValue hv: return Expression(hv.Nullable, live, false, x);
            case StringLength sl: return Expression(sl.String, live, false, x);
            case TypeNameOf tn: return Expression(tn.Instance, live, false, x);
            case Unbox ub: return Expression(ub.Object, live, false, x);
            case TypeTest tt: return Expression(tt.Value, live, false, x);
            case IdentityHash ih: return Expression(ih.Instance, live, false, x);
            case BitCast bc: return Expression(bc.Value, live, false, x);
            case SquareRoot sr: return Expression(sr.Value, live, false, x);
            case LeadingZeroCount lz: return Expression(lz.Value, live, false, x);
            case AddressOf ao: return Expression(ao.Place, live, false, x);
            case Deref d: return Expression(d.Pointer, live, false, x);
            case StackAlloc sa: return Expression(sa.Count, live, false, x);
            default:
            {
                // A node this walk does not know: each operand in use until it runs.
                var children = Nodes.Children(e).OfType<Expr>().ToList();
                foreach (var child in children) live |= Roots(child);
                for (int i = children.Count - 1; i >= 0; i--) live = Expression(children[i], live, false, x);
                return live;
            }
        }
    }

    /// <summary>Two operands, the left one in use while the right one is evaluated.</summary>
    ulong Operands(Expr left, Expr right, ulong live, Exits x) => Expression(left, Expression(right, live | Roots(left), false, x), false, x);

    /// <summary>
    /// A call's arguments: those its callee takes over (a bit each in <paramref name="consumed"/>, by parameter, the first argument
    /// the parameter at <paramref name="first"/>) are uses that take ownership; the others the call borrows until it returns, so their
    /// variables are live while every argument is evaluated, and after.
    /// </summary>
    ulong Arguments(ImmutableArray<Expr> arguments, ulong consumed, int first, ulong live, Exits x)
    {
        for (int i = 0; i < arguments.Length; i++)
            if (!Takes(consumed, first + i)) live |= Roots(arguments[i]);
        for (int i = arguments.Length - 1; i >= 0; i--) live = Expression(arguments[i], live, Takes(consumed, first + i), x);
        return live;
    }

    public static bool Takes(ulong consumed, int parameter) => parameter < 63 && (consumed & (1UL << parameter)) != 0;

    /// <summary>
    /// The candidates an expression's value may be, or be read through without a retain: a variable, the variable a field, an element
    /// or a place is read through, what a conversion or a sequence passes on. A new value (a call's result, an operator's) has none.
    /// </summary>
    ulong Roots(Expr e) => e switch
    {
        LocalRef or ParamRef => Bit(e),
        FieldRef f => Roots(f.Instance),
        ArrayElement ae => Roots(ae.Array),
        Hnir.Convert cv => Roots(cv.Value),
        MakeNullable mn => Roots(mn.Value),
        ValueOf vo => Roots(vo.Nullable),
        Unbox ub => Roots(ub.Object),
        BitCast bc => Roots(bc.Value),
        Sequence sq => Roots(sq.Value),
        Conditional cd => Roots(cd.Then) | Roots(cd.Else),
        AddressOf ao => Roots(ao.Place),
        Deref d => Roots(d.Pointer),
        UniqueString us => Roots(us.Place),
        Call c when _module.Functions.TryGetValue(c.Function, out var f) && f.ReturnsByRef => RootsOf(c.Arguments),
        Call or VirtualCall or New or NewOf or ConstrainedCall or Invoke or Binary or Unary or NewArray or StringOf or Box or MakeDelegate
            or CombineDelegates or RemoveDelegate or DelegateOf or DelegatesEqual or DelegateCode or DelegateTarget or Atomic or StringChar
            or StringLength or ArrayLength or ArrayIsUnique or ResizeArray or IsInstance or TypeTest or HasValue or TypeNameOf or TypeName
            or IdentityHash or SquareRoot or FusedMultiplyAdd or MultiplyHigh or LeadingZeroCount or SystemValue or SizeOf or FieldOffset or ContainsReferences
            or IsValueType or LiveObjects or Const or Default or GlobalRef or FunctionAddress or FunctionCode or StackAlloc or MakeVector
            or VectorElement or ThrowExpression or CopyOf or RegionCall or ElementTypeCall or ClassHandle or ClassOf or NewThrough or BeginInstance
            or ClassHandleCall or Take => 0,
        _ => RootsOf([.. Nodes.Children(e).OfType<Expr>()]),
    };

    ulong RootsOf(ImmutableArray<Expr> expressions)
    {
        ulong roots = 0;
        foreach (var e in expressions) roots |= Roots(e);
        return roots;
    }

    /// <summary>Every candidate an expression mentions anywhere: a store's place mostly, a field's object or an element's array and index.</summary>
    ulong Mentioned(Expr e) => e switch
    {
        LocalRef or ParamRef => Bit(e),
        Const or Default or GlobalRef => 0,
        FieldRef f => Mentioned(f.Instance),
        ArrayElement ae => Mentioned(ae.Array) | Mentioned(ae.Index),
        _ => MentionedAnywhere(e),
    };

    ulong MentionedAnywhere(Expr e)
    {
        ulong mentioned = 0;
        var stack = new List<object> { e };
        var children = new List<object>();
        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            if (node is LocalRef or ParamRef) mentioned |= Bit((Expr)node);
            children.Clear();
            Nodes.AddChildren(node, children);
            stack.AddRange(children);
        }
        return mentioned;
    }
}

/// <summary>
/// The parameters a module's functions take over from their callers (TO-DO "Native C#: A Last Use Moved, Not Retained and Released";
/// the LNIR implementation.md, "Parameters handed over"): where every call of a function is a direct call in the module, and the
/// function moves a by-value parameter into a store or its return on every path that goes on, the caller hands the argument over,
/// owned, and the function owns the parameter, which it moves there, releasing it on any other way out, as it releases its locals.
/// A constructor's or a setter's parameter stored into a field then costs neither a retain in the callee nor a release in the caller.
/// </summary>
static class HandedOver
{
    /// <summary>For each function some of whose parameters its callers hand over, those parameters, a bit each.</summary>
    public static Dictionary<string, ulong> Parameters(ModuleContext module, Module whole)
    {
        var handed = new Dictionary<string, ulong>(StringComparer.Ordinal);
        // Functions something calls other than by a direct call of the module: the platform (the entry point, initializers, exports,
        // failures' constructors), dispatch (interfaces' and value types' tables, overrides, virtual calls), delegates and native code.
        var elsewhere = new HashSet<string>(module.Borrowing.Indirect, StringComparer.Ordinal);
        void Add(string? name)
        {
            if (name is not null) elsewhere.Add(name);
        }
        Add(whole.EntryPoint);
        Add(whole.UnhandledHandler);
        Add(whole.LibraryNotification);
        foreach (var name in whole.Initializers) Add(name);
        foreach (var name in whole.FirstUseInitializers) Add(name);
        foreach (var name in whole.Finalizers) Add(name);
        foreach (var e in whole.Exports) Add(e.Function);
        foreach (var v in whole.ValueMethods) Add(v.Function);
        foreach (var a in whole.ArrayInterfaces) foreach (var i in a.Implementations) Add(i.Function);
        foreach (var v in whole.ValueInterfaces) foreach (var i in v.Implementations) Add(i.Function);
        foreach (var c in whole.Classes)
        {
            foreach (var i in c.Implementations) Add(i.Function);
            Add(c.Initializer);
            // Called through the class's message and interface tables (Documents/architecture/object-model-v1-draft.md, section 4.3).
            foreach (var m in c.Messages) Add(m.Function);
            foreach (var d in c.Delegations) Add(d.Getter);
        }
        foreach (var s in whole.Structs)
        {
            foreach (var i in s.Implementations) Add(i.Function);
            Add(s.Initializer);
            Add(s.Finalizer);
            // Called on a class's field when its object is made (the object model draft, section 4.4, "Fields").
            Add(s.ValueInitializer);
            Add(s.ObjectCast);
            Add(s.ObjectTest);
        }
        foreach (var g in whole.Globals) Add(g.Initializer);
        foreach (var i in whole.Interfaces)
        {
            foreach (var m in i.Methods) Add(m);
            Add(i.Retain);
            Add(i.Release);
        }
        foreach (var f in whole.Failures.Values)
        {
            Add(f.Constructor);
            Add(f.Detailed);
            Add(f.FaultConstructor);
        }
        foreach (var f in whole.Functions) Add(f.Overrides);
        foreach (var f in whole.Functions)
            if (f.Kind is FunctionKind.Static or FunctionKind.Instance or FunctionKind.Constructor && !f.IsAbstract && f.ImportLibrary is null
                && !f.ReturnsByRef && !elsewhere.Contains(f.Name) && Moved(module, f) is var moved && moved != 0)
                handed[f.Name] = moved;
        return handed;
    }

    /// <summary>
    /// A function's by-value parameters of a type whose end runs no code (ModuleContext.Movable), after its receiver and after its last
    /// by-reference parameter (so that the arguments evaluated after one handed over are values: FunctionLowering.CallArguments), that a
    /// statement of its body's top level moves into a store or its return: before it no statement returns, breaks or jumps, the
    /// statement reads the parameter only there, no statement after it mentions it, and nowhere is it a place (stored into, passed by
    /// reference, its address taken).
    /// </summary>
    static ulong Moved(ModuleContext module, Function f)
    {
        ulong candidates = 0;
        var start = f.Kind == FunctionKind.Static ? 0 : 1;
        var count = Math.Min(f.Parameters.Length, 63);
        for (int i = start; i < count; i++)
            if (f.Parameters[i].ByRef) candidates = 0;
            else if (module.Movable(f.Parameters[i].Type)) candidates |= 1UL << i;
        if (candidates == 0) return 0;
        var statements = new List<Stmt>();
        Flatten(f.Body, statements);
        // At once, only where a top-level statement moves one of them.
        Typing? types = null;
        var moves = new List<(int Statement, int Parameter)>();
        for (int k = 0; k < statements.Count; k++)
        {
            var value = statements[k] switch
            {
                Assign a => a.Value,
                Return { Value: { } returned } => returned,
                _ => null,
            };
            if (value is null || Peeled(value) is not ParamRef) continue;
            types ??= new Typing(module, Borrowing.VariablesOf(f), f.Return);
            if (LastUses.MovedRead(module, types, value) is not ParamRef p) continue;
            if (statements[k] is Assign assign && !module.IsCounted(types.TypeOf(assign.Target))) continue;
            if (statements[k] is Return && !module.IsCounted(types.TypeOf(value))) continue;
            var index = IndexOf(f, p.Name);
            if (index >= 0 && LastUses.Takes(candidates, index)) moves.Add((k, index));
        }
        if (moves.Count == 0) return 0;
        // What each statement mentions of the parameters, how often (statement k's of parameter i at k * count + i), and whether it
        // leaves otherwise than by its end or an exception.
        var mentions = new int[statements.Count * count];
        var leaves = new bool[statements.Count];
        ulong places = 0;
        var stack = new List<object>();
        var children = new List<object>();
        for (int k = 0; k < statements.Count; k++)
        {
            stack.Add(statements[k]);
            while (stack.Count > 0)
            {
                var node = stack[^1];
                stack.RemoveAt(stack.Count - 1);
                switch (node)
                {
                    case ParamRef p when IndexOf(f, p.Name) is var index and >= 0 && index < count:
                        mentions[k * count + index]++;
                        break;
                    case Return or Break or Continue or Goto or Label:
                        leaves[k] = true;
                        break;
                    case Assign a: places |= PlaceOf(f, a.Target); break;
                    case BindRef b: places |= PlaceOf(f, b.Place); break;
                    case AddressOf ao: places |= PlaceOf(f, ao.Place); break;
                    case UniqueString us: places |= PlaceOf(f, us.Place); break;
                    case Take tk: places |= PlaceOf(f, tk.Place); break;
                    case Atomic { Place: { } atomic }: places |= PlaceOf(f, atomic); break;
                    case ArrayIsUnique au: places |= PlaceOf(f, au.Array); break;
                    case ResizeArray ra: places |= PlaceOf(f, ra.Array); break;
                    case Call c: places |= ByReference(f, module, c.Function, c.Arguments, 0); break;
                    case VirtualCall vc: places |= ByReference(f, module, vc.Function, vc.Arguments, 0); break;
                    case ConstrainedCall cc: places |= ByReference(f, module, cc.Function, cc.Arguments, 0); break;
                    case New n: places |= ByReference(f, module, n.Constructor, n.Arguments, 1); break;
                    case NewThrough nt: places |= ByReference(f, module, nt.Constructor, nt.Arguments, 1); break;
                    case Invoke iv when types!.TypeOf(iv.Delegate) is DelegateType d:
                        for (int i = 0; i < iv.Arguments.Length; i++) if (d.IsByRef(i)) places |= PlaceOf(f, iv.Arguments[i]);
                        break;
                }
                children.Clear();
                Nodes.AddChildren(node, children);
                stack.AddRange(children);
            }
        }
        ulong moved = 0;
        foreach (var (k, index) in moves)
        {
            if ((places & (1UL << index)) != 0 || mentions[k * count + index] != 1) continue;
            var ok = true;
            for (int j = 0; j < k && ok; j++) ok = !leaves[j];
            for (int j = k + 1; j < statements.Count && ok; j++) ok = mentions[j * count + index] == 0;
            if (ok) moved |= 1UL << index;
        }
        return moved;
    }

    /// <summary>What a value is under the conversions, nullables and sequences that may pass it on (LastUses.MovedRead decides).</summary>
    static Expr Peeled(Expr e) => e switch
    {
        Hnir.Convert cv => Peeled(cv.Value),
        MakeNullable mn => Peeled(mn.Value),
        ValueOf vo => Peeled(vo.Nullable),
        Sequence sq => Peeled(sq.Value),
        _ => e,
    };

    /// <summary>A body's statements, the blocks at its top level opened.</summary>
    static void Flatten(Block block, List<Stmt> statements)
    {
        foreach (var s in block.Statements)
            if (s is Block inner) Flatten(inner, statements);
            else statements.Add(s);
    }

    static int IndexOf(Function f, string name)
    {
        for (int i = 0; i < f.Parameters.Length; i++) if (f.Parameters[i].Name == name) return i;
        return -1;
    }

    /// <summary>The parameter a place is, or is a field of through structs' fields, as a bit; 0 for another place.</summary>
    static ulong PlaceOf(Function f, Expr place) => place switch
    {
        ParamRef p when IndexOf(f, p.Name) is var index and >= 0 and < 63 => 1UL << index,
        FieldRef fr => PlaceOf(f, fr.Instance),
        Sequence sq => PlaceOf(f, sq.Value),
        _ => 0,
    };

    /// <summary>The parameters passed by reference to a call.</summary>
    static ulong ByReference(Function f, ModuleContext module, string callee, ImmutableArray<Expr> arguments, int first)
    {
        if (!module.Functions.TryGetValue(callee, out var called)) return 0;
        ulong places = 0;
        for (int i = 0; i < arguments.Length; i++)
            if (first + i < called.Parameters.Length && called.Parameters[first + i].ByRef) places |= PlaceOf(f, arguments[i]);
        return places;
    }
}
