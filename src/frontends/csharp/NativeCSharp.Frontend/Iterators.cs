// Iterators (TO-DO "M7: Iterators"): a method or an accessor with `yield return` or `yield break` becomes a class of the program that
// implements IEnumerator<T>, and IEnumerable<T> when the method returns one. The method makes an object of the class,
// which holds `this` and the arguments; the class's MoveNext runs the method's body as a state machine.
//
// MoveNext is the body as C# wrote it, lowered as any body is, with the method's parameters and `this` as locals.
// Each local is also a field: MoveNext copies the fields into the locals on entry and the locals into the fields at
// each `yield return`, so no expression of the body changes. MoveNext resumes structurally, since HNIR's goto only
// leaves blocks: each block, loop, if and try on the way to a `yield return` tests the state at its start and goes
// on toward the place to resume (Resumable). A `yield return` leaves through the finally blocks around it without
// running them (`$suspending`); Dispose resumes there with `$disposing` set, and MoveNext then returns at once,
// running them.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    const string StateField = "$state", CurrentField = "$current", DisposingField = "$disposing", IteratorThis = "$this";
    // MoveNext's own local, set when a yield return leaves: the finally blocks it leaves do not run.
    const string Suspending = "$suspending";
    // The state: 0 before the first MoveNext, -1 running (or failed), -2 finished, -3 an IEnumerable<T> that is not
    // enumerated itself, and k > 0 suspended at the k-th yield return.
    const int Running = -1, Finished = -2, EnumerableOnly = -3;
    const string YieldMarker = "$yield", ResumeLabel = "$resume", EnterLabel = "$enter";

    /// <summary>The iterator class whose MoveNext is lowered, and the yield returns and entry labels so far.</summary>
    sealed class IteratorInfo(string name, ClassType type)
    {
        public string Name { get; } = name;
        public ClassType Type { get; } = type;
        public int Yields { get; set; }
        public int Entries { get; set; }
        // An async method's class (Async.cs): its awaits are numbered as yield returns are, each with its awaiter's field and
        // the statement that gives the awaiter Step's delegate when it suspends; its result's type, or none.
        public bool Async { get; init; }
        // An async iterator's (Async.cs's AsyncIterator): MoveNext gives Yielded at a yield return, and Ended where it is disposed of.
        public bool Enumerates { get; init; }
        public HType? Returns { get; init; }
        public bool IsVoid { get; init; }
        public List<(string Name, HType Type)> Awaiters { get; } = [];
        public Dictionary<int, Stmt> Suspensions { get; } = [];
        // An async method's temporaries of a statement's awaits (Async.cs's SpillTemporary), and its struct awaitables': all of
        // them; those of the statement being spilled so far, null outside one; and by await, those its statement may read
        // after it, which alone of them its suspension saves (TO-DO "Native C#: An Async Method's Values Let Go After Their
        // Last Use").
        public HashSet<string> Spilled { get; } = new(StringComparer.Ordinal);
        public List<Local>? Spilling { get; set; }
        public Dictionary<int, HashSet<string>> HeldAcross { get; } = [];
        // By yield return or await, the other locals its suspension saves: those the body may read after it (Keep).
        public Dictionary<int, HashSet<string>> Kept { get; } = [];
        // An async method's syntax and symbol (AsyncMoveNext), whose variables nothing writes need not be held across an
        // await (Async.cs's Unchanging; TO-DO "Native C#: Operands Evaluated Before an Await Stay Evaluated Before It").
        public SyntaxNode? Body { get; set; }
        public IMethodSymbol? Function { get; set; }
    }

    IteratorInfo? _iterator;

    /// <summary>The classes of the iterators the function lowered makes.</summary>
    public List<ClassDef> IteratorClasses { get; } = [];

    /// <summary>
    /// An iterator method's body: a new object of its iterator class, holding `this` and the arguments, its state 0
    /// for an IEnumerator&lt;T&gt;, and -3 for an IEnumerable&lt;T&gt;, whose GetEnumerator makes a new object each time
    /// (the enumerables draft, section 2: `foreach` frees what it gets). The class and its functions are lowered too.
    /// </summary>
    H.Block Iterator(SyntaxNode m, BlockSyntax? block, IMethodSymbol symbol)
    {
        // An iterator of the non-generic IEnumerable or IEnumerator is one of object, as C#'s compiler makes it: its class
        // implements IEnumerable<object> and IEnumerator<object> too (TO-DO "Native C#: Non-Generic Iterators").
        ITypeSymbol element;
        bool enumerable;
        if (symbol.ReturnType.SpecialType is SpecialType.System_Collections_IEnumerable or SpecialType.System_Collections_IEnumerator)
        {
            element = model.Compilation.GetSpecialType(SpecialType.System_Object);
            enumerable = symbol.ReturnType.SpecialType == SpecialType.System_Collections_IEnumerable;
        }
        else if (symbol.ReturnType is INamedTypeSymbol { TypeArguments: [var generic] } returned
            && returned.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T or SpecialType.System_Collections_Generic_IEnumerator_T)
        {
            element = generic;
            enumerable = returned.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T;
        }
        else return Fail(m, "an iterator that returns none of IEnumerable<T>, IEnumerator<T>, IEnumerable and IEnumerator", H.Block.Of());
        var name = $"{CSharpFrontend.NameOf(symbol)}$iterator";
        // A local function's iterator (TO-DO "M6: Binder: Local Function Iterators") has its enclosing methods' type parameters too.
        var typeParameters = (ImmutableArray<ITypeParameterSymbol>)[.. AllTypeParameters(symbol.ContainingType), .. EnclosingTypeParameters(symbol), .. symbol.TypeParameters];
        var type = new ClassType(name) { TypeArguments = [.. typeParameters.Select(p => (HType)new TypeParameterType(p.Name))] };
        var compilation = model.Compilation;
        var enumeratorSymbol = compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerator_T).Construct(element);
        var enumerableSymbol = compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T).Construct(element);

        // MoveNext, lowered apart, so that its locals are its own.
        var inner = new Lowering(model, diagnostics, core) { _iterator = new IteratorInfo(name, type) };
        var moveNext = inner.MoveNext(m, block, symbol);
        LiftedFunctions.AddRange(inner.LiftedFunctions);
        ClosureStructs.AddRange(inner.ClosureStructs);
        if (moveNext is null) { _failed = true; return H.Block.Of(); }

        var self = new ParamRef(This) { Span = At(m) };
        Expr Member(Expr instance, string field) => new FieldRef(instance, name, field) { Span = At(m) };
        Expr I32(int value) => new Const(value, HType.I32);
        var receiver = new Parameter(This, type);
        var held = moveNext.Locals.Where(l => l.Name != Suspending).ToList();
        // What an object is made with: the arguments, `this`, and a local function's variables, given by value (TO-DO "M6: Binder: Refusals V").
        var captured = symbol.MethodKind == MethodKind.LocalFunction ? Captures(symbol).Select(c => c.Name).ToHashSet() : [];
        var given = held.Where(l => l.Name == IteratorThis || symbol.Parameters.Any(p => p.Name == l.Name) || captured.Contains(l.Name)).Select(l => l.Name).ToList();

        var functions = new List<Function> { moveNext };
        var constructor = new Function($"{name}..ctor()", FunctionKind.Constructor, name, [receiver], HType.Void, [], H.Block.Of()) { Span = At(m) };
        functions.Add(constructor);
        var created = new New(name, constructor.Name, []) { Span = At(m), TypeArguments = type.TypeArguments };
        var enumeratorType = Type(enumeratorSymbol, m);
        var current = new Function($"{name}.get_Current()", FunctionKind.Instance, name, [receiver], Type(element, m), [],
            H.Block.Of(new H.Return(Member(self, CurrentField)))) { Span = At(m) };
        // Dispose resumes a suspended iterator to leave through its finally blocks.
        var dispose = new Function($"{name}.Dispose()", FunctionKind.Instance, name, [receiver], HType.Void, [], H.Block.Of(
            new If(new Binary(BinaryOp.Gt, Member(self, StateField), I32(0)), H.Block.Of(
                new Assign(Member(self, DisposingField), new Const(true, HType.Bool)),
                new ExprStmt(new Call(moveNext.Name, [self]) { TypeArguments = type.TypeArguments })), null),
            new Assign(Member(self, StateField), I32(Finished)))) { Span = At(m) };
        functions.AddRange([current, dispose]);
        // The non-generic IEnumerator's members, which IEnumerator<T> extends (TO-DO "M6: Binder: Non-Generic Interfaces"): Current as an object
        // (NativeCore.Boxing.Of boxes it by its type), MoveNext, and Reset, which C#'s iterators do not support.
        var nonGenericEnumeratorSymbol = compilation.GetSpecialType(SpecialType.System_Collections_IEnumerator);
        var nonGenericEnumeratorType = Type(nonGenericEnumeratorSymbol, m);
        var currentObject = new Function($"{name}.System.Collections.IEnumerator.get_Current()", FunctionKind.Instance, name, [receiver], HType.Object, [],
            H.Block.Of(new H.Return(CoreCall("NativeCore.Boxing", "Of", m, [Type(element, m)], Member(self, CurrentField))))) { Span = At(m) };
        var reset = new Function($"{name}.System.Collections.IEnumerator.Reset()", FunctionKind.Instance, name, [receiver], HType.Void, [],
            H.Block.Of(new ExprStmt(CoreCall("NativeCore.IteratorMembers", "Reset", m, [])) { Span = At(m) })) { Span = At(m) };
        functions.AddRange([currentObject, reset]);
        var implementations = new List<(INamedTypeSymbol Interface, string Method, string Function)>
        {
            (enumeratorSymbol, "get_Current", current.Name), (enumeratorSymbol, "MoveNext", moveNext.Name), (enumeratorSymbol, "Dispose", dispose.Name),
            (nonGenericEnumeratorSymbol, "get_Current", currentObject.Name), (nonGenericEnumeratorSymbol, "MoveNext", moveNext.Name), (nonGenericEnumeratorSymbol, "Reset", reset.Name),
        };
        if (enumerable)
        {
            // GetEnumerator: a new object with this one's arguments and `this`, its state 0.
            var made = new LocalRef("$enumerator") { Span = At(m) };
            var getEnumerator = new Function($"{name}.GetEnumerator()", FunctionKind.Instance, name, [receiver], enumeratorType,
                [new Local(made.Name, type)], new H.Block([
                    new Assign(made, created),
                    .. given.Select(g => new Assign(Member(made, g), Member(self, g))),
                    new H.Return(new H.Convert(made, enumeratorType))])) { Span = At(m) };
            functions.Add(getEnumerator);
            implementations.Add((enumerableSymbol, "GetEnumerator", getEnumerator.Name));
            // IEnumerable.GetEnumerator: the same new object, as an IEnumerator.
            var nonGenericGetEnumerator = new Function($"{name}.System.Collections.IEnumerable.GetEnumerator()", FunctionKind.Instance, name, [receiver], nonGenericEnumeratorType, [],
                H.Block.Of(new H.Return(new H.Convert(new Call(getEnumerator.Name, [self]) { TypeArguments = type.TypeArguments }, nonGenericEnumeratorType) { Span = At(m) }))) { Span = At(m) };
            functions.Add(nonGenericGetEnumerator);
            implementations.Add((compilation.GetSpecialType(SpecialType.System_Collections_IEnumerable), "GetEnumerator", nonGenericGetEnumerator.Name));
        }
        // IDisposable, which IEnumerator<T> extends in .NET but natively has its Dispose flattened into it: the class implements it
        // too, so that a foreach over the non-generic IEnumerable, which disposes an enumerator that is IDisposable, and a
        // conversion to it find Dispose (TO-DO "Native C#: Non-Generic Iterators").
        var disposableSymbol = compilation.GetSpecialType(SpecialType.System_IDisposable);
        var disposable = IsNativeInterface(disposableSymbol) && Type(disposableSymbol, m) is InterfaceType disposableType ? disposableType : null;
        if (disposable is not null) implementations.Add((disposableSymbol, "Dispose", dispose.Name));
        LiftedFunctions.AddRange(functions);
        IteratorClasses.Add(new ClassDef(name, NativeCore.ObjectName,
            [new Field(StateField, HType.I32), new Field(CurrentField, Type(element, m)), new Field(DisposingField, HType.Bool), .. held.Select(l => new Field(l.Name, l.Type))],
            disposable is not null ? [disposable.Name] : [])
        {
            Span = At(m),
            ConstructedInterfaces = [(InterfaceType)enumeratorType, .. enumerable ? [(InterfaceType)Type(enumerableSymbol, m)] : Array.Empty<InterfaceType>()],
            Implementations = [.. implementations.Select(i => new Implementation(SlotName(i.Interface, InterfaceMethods(i.Interface).Single(x => x.Name == i.Method)), i.Function)
                { InterfaceTypeArguments = TypeArgumentsOf(i.Interface, m) })],
            TypeParameters = TypeParametersOf(typeParameters, m),
            // The core's LINQ stages (TO-DO "Native C#: LINQ's Other Stages Freed"): counted, freed with their last reference.
            Counted = IsCountedIterator(symbol),
        });

        // The method itself: the new object, with `this` and the arguments.
        var iterator = new LocalRef("$iterator") { Span = At(m) };
        _locals.Add(new Local(iterator.Name, type));
        var body = new List<Stmt> { new Assign(iterator, created) { Span = At(m) } };
        if (enumerable) body.Add(new Assign(Member(iterator, StateField), I32(EnumerableOnly)) { Span = At(m) });
        foreach (var g in given)
            body.Add(new Assign(Member(iterator, g), g == IteratorThis ? self : new ParamRef(g)) { Span = At(m) });
        body.Add(new H.Return(new H.Convert(iterator, Type(symbol.ReturnType, m))) { Span = At(m) });
        return new H.Block([.. body]);
    }

    /// <summary>Whether an iterator holds `this`: a method's that is not static, a local function's that takes it as its receiver.</summary>
    bool HoldsThis(IMethodSymbol symbol) => symbol.MethodKind == MethodKind.LocalFunction ? HasReceiver(symbol) : !symbol.IsStatic;

    /// <summary>
    /// The iterator class's MoveNext: on entry, the state says whether to start, resume or return false; the locals
    /// are restored from their fields; then the body, made resumable, and at its end the iterator is finished.
    /// </summary>
    Function? MoveNext(SyntaxNode m, BlockSyntax? block, IMethodSymbol symbol)
    {
        var iterator = _iterator!;
        // Its closures (TO-DO "M6: Closures II"): MoveNext makes the method's at the body's start, which a resumption skips.
        var closure = Closure(m, symbol);
        // The method's parameters and `this` are locals of MoveNext, as its own locals are, described as the method's (DebugData.cs).
        if (HoldsThis(symbol)) { _localNames.Add(IteratorThis); _locals.Add(new Local(IteratorThis, Type(symbol.ContainingType, m)) { Debug = ThisDebug }); }
        foreach (var p in symbol.Parameters)
        {
            _localNames.Add(p.Name);
            _locals.Add(new Local(p.Name, Type(p.Type, m)) { Debug = ParameterDebug(p) });
        }
        // So are a local function's variables, which it is given by value (TO-DO "M6: Binder: Refusals V").
        foreach (var c in symbol.MethodKind == MethodKind.LocalFunction ? Captures(symbol) : [])
        {
            _localNames.Add(c.Name);
            _locals.Add(new Local(c.Name, Type(c is ILocalSymbol local ? local.Type : ((IParameterSymbol)c).Type, m)) { Debug = CapturedDebug(c) });
        }
        var entering = _locals.Select(l => l.Name).ToList();
        var body = block is { } b ? Block(b) : Fail(m, "an iterator without a block body", H.Block.Of());
        if (!closure.IsEmpty) body = new H.Block([.. closure, .. body.Statements]);
        _locals.Add(new Local(Suspending, HType.Bool));
        var self = new ParamRef(This) { Span = At(m) };
        Expr Member(string field) => new FieldRef(self, iterator.Name, field) { Span = At(m) };
        Expr I32(int value) => new Const(value, HType.I32);
        var saved = _locals.Where(l => l.Name != Suspending).ToList();
        var yields = Enumerable.Range(1, iterator.Yields).ToList();
        var statements = new List<Stmt>
        {
            // Started once; resumed only where it was suspended.
            new If(new Binary(BinaryOp.Eq, Member(StateField), I32(0)), H.Block.Of(new Assign(Member(StateField), I32(Running))),
                H.Block.Of(new If(new Unary(UnaryOp.Not, InStates(yields, m)), H.Block.Of(new H.Return(new Const(false, HType.Bool))), null))) { Span = At(m) },
        };
        statements.AddRange(saved.Select(l => new Assign(new LocalRef(l.Name), Member(l.Name)) { Span = At(m) }));
        Keep(body, entering);
        var (resumable, _) = ResumableBlock(body, saved, m);
        statements.AddRange(resumable.Statements);
        statements.Add(new Assign(Member(StateField), I32(Finished)) { Span = At(m) });
        statements.Add(new H.Return(new Const(false, HType.Bool)) { Span = At(m) });
        var f = new Function($"{iterator.Name}.MoveNext()", FunctionKind.Instance, iterator.Name, [new Parameter(This, iterator.Type)], HType.Bool,
            [.. _locals], new H.Block([.. statements])) { Span = At(m) };
        return _failed ? null : f;
    }

    /// <summary>
    /// yield return x: x is the current value, and a marker that ResumableBlock replaces with the suspension. yield
    /// break: the iterator is finished, and MoveNext returns false through the finally blocks around it.
    /// </summary>
    IEnumerable<Stmt> Yield(YieldStatementSyntax y)
    {
        if (_iterator is not { } iterator)
        {
            yield return Fail<Stmt>(y, "an iterator that is a local function or a lambda", H.Block.Of());
            yield break;
        }
        var self = new ParamRef(This) { Span = At(y) };
        // An async iterator's yield break ends MoveNext as a return does (Returned); a yield return in a try whose finally awaits is not lowered yet.
        if (iterator.Enumerates && y.IsKind(SyntaxKind.YieldBreakStatement))
        {
            foreach (var s in Returned(y)) yield return s;
            yield break;
        }
        if (iterator.Enumerates && _awaitingFinally.Count > 0)
        {
            yield return Fail<Stmt>(y, "a yield return in a try whose finally awaits", H.Block.Of());
            yield break;
        }
        if (y.IsKind(SyntaxKind.YieldBreakStatement))
        {
            yield return new Assign(new FieldRef(self, iterator.Name, StateField), new Const(Finished, HType.I32)) { Span = At(y) };
            yield return new H.Return(new Const(false, HType.Bool)) { Span = At(y) };
            yield break;
        }
        yield return new Assign(new FieldRef(self, iterator.Name, CurrentField), Expr(y.Expression!)) { Span = At(y) };
        yield return new H.Label($"{YieldMarker}{++iterator.Yields}") { Span = At(y) };
    }

    /// <summary>Whether the iterator's state is one of these.</summary>
    Expr InStates(IEnumerable<int> states, SyntaxNode at)
    {
        Expr? test = null;
        foreach (var state in states)
        {
            Expr one = new Binary(BinaryOp.Eq, new FieldRef(new ParamRef(This), _iterator!.Name, StateField), new Const(state, HType.I32)) { Span = At(at) };
            test = test is null ? one : new Binary(BinaryOp.LogicalOr, test, one) { Span = At(at) };
        }
        return test ?? new Const(false, HType.Bool);
    }

    /// <summary>
    /// Which locals each yield return's and await's suspension in MoveNext's body saves, besides its statement's spilled
    /// temporaries (IteratorInfo.Kept): those the body refers to both before and after it, or anywhere in a loop around it
    /// (a while, or a goto back and its label), whose value of one iteration the next may read. Another local is not read
    /// after the suspension before it is written (C#'s definite assignment; a temporary's statement writes it first), or
    /// is never read after it, so MoveNext, which restores every local from its field, needs it not. Saving every local
    /// at every suspension made MoveNext grow as its suspensions times its locals (TO-DO "Backend: A Large Async Method's
    /// Code Generation Time"). The positions are the body's nodes in order, MoveNext's dispatch not yet there. The locals
    /// MoveNext is entered with (<paramref name="entering"/>: the parameters, `this`, a lambda's closure, a local function's
    /// variables, which the method gives the object) count as referred to before the body, where their values come from.
    /// </summary>
    void Keep(H.Block body, List<string> entering)
    {
        var iterator = _iterator!;
        var uses = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        var markers = new List<(int Number, int At)>();
        var labels = new Dictionary<string, int>(StringComparer.Ordinal);
        var loops = new List<(int From, int To)>();
        // One list of the nodes still to visit, each node's children appended and dropped once visited: a list for each
        // node would be an object each, which natively the compiler frees only when its stage ends.
        var pending = new List<object>();
        var position = 0;
        void Use(string name)
        {
            if (!uses.TryGetValue(name, out var at))
            {
                at = [];
                uses[name] = at;
            }
            at.Add(position);
        }
        void Visit(object node)
        {
            var start = ++position;
            switch (node)
            {
                case LocalRef l: Use(l.Name); break;
                case H.BindRef b: Use(b.Local); break;
                case H.Catch { Local: { } local }: Use(local); break;
                case H.Label { Name: var name }:
                    labels[name] = start;
                    if (MarkerNumber(name) is { } number) markers.Add((number, start));
                    break;
                case Goto g when labels.TryGetValue(g.Label, out var target): loops.Add((target, start)); break;
            }
            var first = pending.Count;
            Nodes.AddChildren(node, pending);
            var end = pending.Count;
            for (var i = first; i < end; i++) Visit(pending[i]);
            pending.RemoveRange(first, pending.Count - first);
            if (node is H.While) loops.Add((start, position));
        }
        foreach (var name in entering) Use(name);
        Visit(body);
        foreach (var (number, at) in markers)
        {
            // The loops around the suspension, which may overlap: their union, since each holds it.
            int from = at, to = at;
            foreach (var (loopFrom, loopTo) in loops)
                if (loopFrom <= at && at <= loopTo)
                {
                    from = Math.Min(from, loopFrom);
                    to = Math.Max(to, loopTo);
                }
            var kept = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (name, positions) in uses)
                if (positions[0] < at && positions[^1] > at || from < to && positions.Any(p => from <= p && p <= to)) kept.Add(name);
            iterator.Kept[number] = kept;
        }
    }

    /// <summary>The number of a yield return's or an await's marker (Yield, AwaitStatements); null for another label.</summary>
    static int? MarkerNumber(string label)
    {
        var prefix = label.StartsWith(AwaitMarker, StringComparison.Ordinal) ? AwaitMarker : label.StartsWith(YieldMarker, StringComparison.Ordinal) ? YieldMarker : null;
        return prefix is not null && int.TryParse(label[prefix.Length..], out var number) ? number : null;
    }

    /// <summary>
    /// A block of MoveNext's body that MoveNext can resume in: each yield marker becomes the suspension (the locals
    /// saved, the state, `$suspending`, return true) and the place to resume after it; and at the block's start, for
    /// each statement with yields in it, a goto to it when the state is one of them. Returns the yields in the block.
    /// </summary>
    (H.Block Block, List<int> Yields) ResumableBlock(H.Block block, List<Local> saved, SyntaxNode at)
    {
        var iterator = _iterator!;
        var self = new ParamRef(This);
        Expr Member(string field) => new FieldRef(self, iterator.Name, field);
        var dispatch = new List<Stmt>();
        var statements = new List<Stmt>();
        var all = new List<int>();
        foreach (var statement in block.Statements)
        {
            // An await that suspends (Async.cs): the locals saved, the state, `$suspending`, the awaiter given Step's delegate,
            // and MoveNext gives 0; then the place to resume, which nothing of this run reaches. Of a statement's spilled
            // temporaries, only those it reads after this await are saved (Async.cs's SpillTemporary).
            if (statement is H.Label { Name: var awaitMarker } && awaitMarker.StartsWith(AwaitMarker, StringComparison.Ordinal)
                && int.TryParse(awaitMarker[AwaitMarker.Length..], out var a))
            {
                var resume = $"{ResumeLabel}{a}";
                var across = iterator.HeldAcross.GetValueOrDefault(a) ?? [];
                var kept = iterator.Kept.GetValueOrDefault(a) ?? [];
                statements.AddRange(saved.Where(l => iterator.Spilled.Contains(l.Name) ? across.Contains(l.Name) : kept.Contains(l.Name))
                    .Select(l => new Assign(Member(l.Name), new LocalRef(l.Name)) { Span = statement.Span }));
                statements.Add(new Assign(Member(StateField), new Const(a, HType.I32)) { Span = statement.Span });
                statements.Add(new Assign(new LocalRef(Suspending), new Const(true, HType.Bool)) { Span = statement.Span });
                statements.Add(iterator.Suspensions[a]);
                statements.Add(new H.Return(new Const(Suspended, HType.I32)) { Span = statement.Span });
                statements.Add(new H.Label(resume) { Span = statement.Span });
                statements.Add(new Assign(Member(StateField), new Const(Running, HType.I32)) { Span = statement.Span });
                dispatch.Add(new If(InStates([a], at), H.Block.Of(new Goto(resume)), null));
                all.Add(a);
                continue;
            }
            if (statement is H.Label { Name: var marker } && marker.StartsWith(YieldMarker, StringComparison.Ordinal) && int.TryParse(marker[YieldMarker.Length..], out var k))
            {
                var resume = $"{ResumeLabel}{k}";
                // A yield return is no statement's spilling: no spilled temporary is read after it.
                var kept = iterator.Kept.GetValueOrDefault(k) ?? [];
                statements.AddRange(saved.Where(l => !iterator.Spilled.Contains(l.Name) && kept.Contains(l.Name)).Select(l => new Assign(Member(l.Name), new LocalRef(l.Name)) { Span = statement.Span }));
                statements.Add(new Assign(Member(StateField), new Const(k, HType.I32)) { Span = statement.Span });
                statements.Add(new Assign(new LocalRef(Suspending), new Const(true, HType.Bool)) { Span = statement.Span });
                statements.Add(new H.Return(iterator.Enumerates ? new Const(Yielded, HType.I32) : new Const(true, HType.Bool)) { Span = statement.Span });
                statements.Add(new H.Label(resume) { Span = statement.Span });
                statements.Add(new Assign(Member(StateField), new Const(Running, HType.I32)) { Span = statement.Span });
                statements.Add(new If(Member(DisposingField), H.Block.Of(new H.Return(iterator.Enumerates ? new Const(Ended, HType.I32) : new Const(false, HType.Bool))), null) { Span = statement.Span });
                dispatch.Add(new If(InStates([k], at), H.Block.Of(new Goto(resume)), null));
                all.Add(k);
                continue;
            }
            var (resumable, yields) = Resumable(statement, saved, at);
            if (yields.Count > 0)
            {
                var enter = $"{EnterLabel}{++iterator.Entries}";
                statements.Add(new H.Label(enter));
                dispatch.Add(new If(InStates(yields, at), H.Block.Of(new Goto(enter)), null));
                all.AddRange(yields);
            }
            statements.Add(resumable);
        }
        return (new H.Block([.. dispatch, .. statements]) { Span = block.Span }, all);
    }

    /// <summary>
    /// A statement MoveNext can resume in: a loop is entered without testing its condition, an if takes the branch to
    /// resume in, and a try's finally does not run when a yield return leaves it.
    /// </summary>
    (Stmt Statement, List<int> Yields) Resumable(Stmt statement, List<Local> saved, SyntaxNode at)
    {
        switch (statement)
        {
            case H.Block b:
                return ResumableBlock(b, saved, at);
            case If i:
            {
                var (then, inThen) = ResumableBlock(i.Then, saved, at);
                var (otherwise, inElse) = i.Else is { } e ? ResumableBlock(e, saved, at) : (null, []);
                var condition = i.Condition;
                if (inElse.Count > 0) condition = new Binary(BinaryOp.LogicalAnd, new Unary(UnaryOp.Not, InStates(inElse, at)), condition) { Span = i.Span };
                if (inThen.Count > 0) condition = new Binary(BinaryOp.LogicalOr, InStates(inThen, at), condition) { Span = i.Span };
                return (i with { Condition = condition, Then = then, Else = otherwise }, [.. inThen, .. inElse]);
            }
            case While w:
            {
                var (body, yields) = ResumableBlock(w.Body, saved, at);
                return (w with { Condition = yields.Count > 0 ? new Binary(BinaryOp.LogicalOr, InStates(yields, at), w.Condition) { Span = w.Span } : w.Condition, Body = body }, yields);
            }
            case BreakableBlock bb:
            {
                var (body, yields) = ResumableBlock(bb.Body, saved, at);
                return (bb with { Body = body }, yields);
            }
            case H.Try t:
            {
                var (body, yields) = ResumableBlock(t.Body, saved, at);
                if (yields.Count == 0) return (t, []);
                // An await may be in a try with a catch: resumed there, its exceptions are caught as before (Async.cs).
                if (!t.Catches.IsEmpty && !_iterator!.Async) return (Fail<Stmt>(at, "a yield return in a try with a catch", t), []);
                var after = t.Finally is { } f ? H.Block.Of(new If(new Unary(UnaryOp.Not, new LocalRef(Suspending)), f, null) { Span = f.Span }) : null;
                return (t with { Body = body, Finally = after }, yields);
            }
            default:
                return (statement, []);
        }
    }
}
