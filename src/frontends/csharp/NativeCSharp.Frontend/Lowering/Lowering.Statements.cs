// The lowering's statements (Lowering.cs): blocks, statements, lock, declarations and expression statements.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    // ----- Statements -----

    H.Block Block(BlockSyntax b)
    {
        var lowered = Statements(b.Statements, 0);
        return _scopes.ContainsKey(b) ? new H.Block([.. Entered(b), .. lowered.Statements]) : lowered;
    }

    /// <summary>The statements of a block from <paramref name="start"/>; a `using var` declaration scopes the rest.</summary>
    H.Block Statements(IReadOnlyList<StatementSyntax> list, int start)
    {
        var lowered = new List<Stmt>();
        for (int i = start; i < list.Count; i++)
        {
            if (list[i] is LocalDeclarationStatementSyntax d && d.UsingKeyword.IsKind(SyntaxKind.UsingKeyword))
            {
                var rest = i + 1;
                lowered.Add(Using(d.Declaration, null, () => Statements(list, rest), d));
                break;
            }
            lowered.AddRange(Statement(list[i]));
        }
        return new H.Block([.. lowered]);
    }

    IEnumerable<Stmt> Statement(StatementSyntax s)
    {
        // A statement of an async method that awaits in its own expressions: its awaits first (Async.cs).
        if (Awaits(s))
        {
            foreach (var st in Awaiting(s)) yield return st;
            yield break;
        }
        // A loop's statement that is not a block, whose variables a closure holds: the closure made each time it is entered.
        if (IsLoopStatement(s)) foreach (var st in Entered(s)) yield return st;
        switch (s)
        {
            case BlockSyntax b:
                yield return Block(b);
                break;
            case LocalDeclarationStatementSyntax d:
            {
                int held = _statementTemporaries.Count;
                foreach (var st in Declaration(d.Declaration)) yield return st;
                foreach (var st in LettingGoOf(Decided(held))) yield return st;
                break;
            }
            case ExpressionStatementSyntax e:
            {
                // The core's Intrinsics.RunFinalizers(), HNIR's statement ("Across" slice 4, Documents/architecture/pascal-csharp-across-draft.md, section 6.8).
                if (model.GetSymbolInfo(e.Expression).Symbol is IMethodSymbol { Name: "RunFinalizers", IsExtern: true } finalizing && NativeCore.IsCore(finalizing)
                    && finalizing.ContainingType.ToDisplayString() == "NativeCore.Intrinsics")
                {
                    yield return new H.RunFinalizers { Span = At(e) };
                    break;
                }
                int held = _statementTemporaries.Count;
                yield return ExpressionStatement(e.Expression);
                foreach (var st in LettingGoOf(Decided(held))) yield return st;
                break;
            }
            // A condition's statement temporaries let go as it is decided, as each branch begins, before code that may free what
            // they hold (_statementTemporaries).
            case IfStatementSyntax i:
            {
                int held = _statementTemporaries.Count;
                var condition = Expr(i.Condition);
                var decided = Decided(held);
                var then = Preceded(decided, AsBlock(i.Statement));
                var otherwise = i.Else is { } el ? AsBlock(el.Statement) : null;
                yield return new If(condition, then, decided.Count > 0 ? Preceded(decided, otherwise ?? H.Block.Of()) : otherwise) { Span = At(i) };
                break;
            }
            case WhileStatementSyntax w:
            {
                var entered = Entered(w).ToList();
                int held = _statementTemporaries.Count;
                var condition = Expr(w.Condition);
                var decided = Decided(held);
                if (entered.Count > 0)
                {
                    // A closure for a variable declared in the while condition is made fresh on each iteration, before the condition.
                    var body = new List<Stmt>(entered);
                    body.Add(new If(new Unary(UnaryOp.Not, condition) { Span = At(w.Condition) },
                        new H.Block([.. LettingGoOf(decided), new Break { Span = At(w.Condition) }]), null) { Span = At(w.Condition) });
                    body.AddRange(LettingGoOf(decided));
                    body.AddRange(AsBlock(w.Statement).Statements);
                    yield return new While(new Const(true, HType.Bool), new H.Block([.. body])) { Span = At(w) };
                    break;
                }
                yield return new While(condition, Preceded(decided, AsBlock(w.Statement))) { Span = At(w) };
                foreach (var st in LettingGoOf(decided)) yield return st;
                break;
            }
            case ForStatementSyntax f:
            {
                // for (init; cond; inc) body  =>  init; while (cond) body, with inc as the loop's step, which continue runs too.
                // Its variables' closure is made once, before them, as C# makes them once.
                foreach (var st in Entered(f)) yield return st;
                int held = _statementTemporaries.Count;
                if (f.Declaration is { } decl)
                    foreach (var st in Declaration(decl)) yield return st;
                foreach (var init in f.Initializers) yield return ExpressionStatement(init);
                foreach (var st in LettingGoOf(Decided(held))) yield return st;
                var condition = f.Condition is { } c ? Expr(c) : new Const(true, HType.Bool);
                var decided = Decided(held);
                var body = Preceded(decided, AsBlock(f.Statement));
                int stepping = _statementTemporaries.Count;
                var steps = f.Incrementors.Select(ExpressionStatement).ToList();
                steps.AddRange(LettingGoOf(Decided(stepping)));
                yield return new While(condition, body) { Span = At(f), Step = steps.Count == 0 ? null : new H.Block([.. steps]) };
                foreach (var st in LettingGoOf(decided)) yield return st;
                break;
            }
            case DoStatementSyntax d:
            {
                // do body while (cond)  =>  while (true) body, with `if (!cond) break` as its step, which continue reaches; the
                // condition's statement temporaries let go either way. The step is at the condition's line.
                var body = AsBlock(d.Statement);
                int held = _statementTemporaries.Count;
                var condition = Expr(d.Condition);
                var decided = Decided(held);
                yield return new While(new Const(true, HType.Bool), body)
                {
                    Span = At(d),
                    Step = new H.Block([new If(new Unary(UnaryOp.Not, condition), new H.Block([.. LettingGoOf(decided), new Break { Span = At(d.Condition) }]), null) { Span = At(d.Condition) },
                        .. LettingGoOf(decided)]),
                };
                break;
            }
            case BreakStatementSyntax b:
                yield return new Break { Span = At(b) };
                break;
            case LocalFunctionStatementSyntax local:
                Lift(local);
                break;
            case LabeledStatementSyntax labeled when model.GetDeclaredSymbol(labeled) is ILabelSymbol label:
                // The label stays in its block, so a goto from the blocks around it, or from inside, reaches it.
                yield return new H.Label(LabelName(label)) { Span = At(labeled) };
                foreach (var st in Statement(labeled.Statement)) yield return st;
                break;
            case GotoStatementSyntax g when g.IsKind(SyntaxKind.GotoStatement) && g.Expression is { } target
                && model.GetSymbolInfo(target).Symbol is ILabelSymbol targetLabel:
                yield return new Goto(LabelName(targetLabel)) { Span = At(g) };
                break;
            case GotoStatementSyntax g when g.Kind() is SyntaxKind.GotoCaseStatement or SyntaxKind.GotoDefaultStatement:
                yield return SwitchJump(g);
                break;
            case EmptyStatementSyntax:
                break;
            case FixedStatementSyntax fixedStatement:
            {
                // Each pointer is declared and set, then the body runs; nothing needs pinning.
                var statements = new List<Stmt>();
                foreach (var v in fixedStatement.Declaration.Variables)
                {
                    var local = (ILocalSymbol)model.GetDeclaredSymbol(v)!;
                    var pointerType = Type(local.Type, v);
                    statements.Add(new Assign(new LocalRef(DeclareLocal(local, pointerType)), Pinned(v.Initializer!.Value, pointerType, v)) { Span = At(v) });
                }
                statements.AddRange(Statement(fixedStatement.Statement));
                yield return new H.Block([.. statements]);
                break;
            }
            case LockStatementSyntax locked:
                foreach (var st in Lock(locked)) yield return st;
                break;
            case UnsafeStatementSyntax unsafeStatement:
                yield return Block(unsafeStatement.Block);
                break;
            case CheckedStatementSyntax checkedStatement:
                // unchecked is C#'s default, and this platform's; Roslyn marks each operation in a checked block as checked.
                yield return Block(checkedStatement.Block);
                break;
            case ContinueStatementSyntax k:
                yield return new Continue { Span = At(k) };
                break;
            case SwitchStatementSyntax sw:
                foreach (var st in Entered(sw)) yield return st;
                yield return Switch(sw);
                break;
            case CommonForEachStatementSyntax each:
                foreach (var st in ForEach(each)) yield return st;
                break;
            case ReturnStatementSyntax r when _iterator is { Async: true }:
                foreach (var st in AsyncReturn(r)) yield return st;
                break;
            case ReturnStatementSyntax r:
                yield return r.Expression is { } rv ? Returning(rv, r) : new H.Return(null) { Span = At(r) };
                break;
            case ThrowStatementSyntax t:
                // throw; raises the exception being handled again, keeping its identity (NC-006); either is in flight.
                if (t.Expression is { } thrown) yield return new H.Throw(Thrown(Expr(thrown), t)) { Span = At(t) };
                // In the body of a catch clause that awaits, which runs after its try (AwaitingTry): the exception it kept, thrown again.
                else if (_caught.TryPeek(out var kept) && _movedCatches.Contains(kept))
                    yield return new H.Throw(Thrown(new LocalRef(kept), t)) { Span = At(t) };
                // In a bare `catch { }`, mark the object as rethrown so its exit finally does not free a non-Exception object.
                else if (_caught.TryPeek(out var bareCaught) && _bareCatchRethrown.TryGetValue(bareCaught, out var rethrownFlag))
                {
                    yield return new Assign(new LocalRef(rethrownFlag) { Span = At(t) }, new Const(true, HType.Bool)) { Span = At(t) };
                    yield return new H.Throw(new H.Convert(CoreCall(Lifetime, "ThrownObject", t, [], new LocalRef(bareCaught), StackRoom(t)),
                        new ClassType(NativeCore.ObjectName)) { Span = At(t) }) { Span = At(t) };
                }
                // The exception the clause holds (Catching), rather than the platform's own of the clause, which a filter
                // binds in the first pass and an exception raised while unwinding to the clause may bind again.
                else if (_caught.TryPeek(out var caught)) yield return new H.Throw(Thrown(new LocalRef(caught), t)) { Span = At(t) };
                else yield return new H.Rethrow { Span = At(t) };
                break;
            case TryStatementSyntax t:
                yield return Try(t);
                break;
            case UsingStatementSyntax u:
                yield return Using(u.Declaration, u.Expression, () => AsBlock(u.Statement), u);
                break;
            case YieldStatementSyntax y:
                foreach (var st in Yield(y)) yield return st;
                break;
            default:
                yield return Fail<Stmt>(s, "this statement", H.Block.Of());
                break;
        }
    }

    /// <summary>
    /// lock (o) S, as C# lowers it (TO-DO "Async and Await"): o once, then Monitor.Enter(o, ref taken) in a try whose
    /// finally exits when taken (the core's NativeCore.Locks); on a System.Threading.Lock (C# 13), its Enter before the
    /// try and its Exit in the finally.
    /// </summary>
    IEnumerable<Stmt> Lock(LockStatementSyntax locked)
    {
        var lockType = model.GetTypeInfo(locked.Expression).Type;
        var isLock = lockType is { Name: "Lock", ContainingNamespace: { Name: "Threading", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };
        var held = new LocalRef(Temporary(isLock ? lockType : model.Compilation.GetSpecialType(SpecialType.System_Object), locked)) { Span = At(locked.Expression) };
        // The object, which the statement holds for Exit, let go of once it is left (LetGo; TO-DO "Native C#: The Other
        // Temporaries Let Go After Their Use").
        var letGo = LetGoOfLast(locked);
        Expr value = Expr(locked.Expression);
        if (!isLock) value = new H.Convert(value, HType.Object) { Span = At(locked.Expression) };
        yield return new Assign(held, value) { Span = At(locked.Expression) };
        var body = Statement(locked.Statement).ToList();
        if (isLock)
        {
            yield return new ExprStmt(CoreCall("NativeCore.Locks", "EnterLock", locked, [], held)) { Span = At(locked) };
            yield return new H.Try(new H.Block([.. body]), [], H.Block.Of(new ExprStmt(CoreCall("NativeCore.Locks", "ExitLock", locked, [], held)) { Span = At(locked) })) { Span = At(locked) };
            yield break;
        }
        var taken = new LocalRef(Temporary(model.Compilation.GetSpecialType(SpecialType.System_Boolean), locked)) { Span = At(locked) };
        yield return new Assign(taken, new Const(false, HType.Bool)) { Span = At(locked) };
        yield return new H.Try(new H.Block([new ExprStmt(CoreCall("NativeCore.Locks", "Enter", locked, [], held, taken)) { Span = At(locked) }, .. body]), [],
            H.Block.Of(new If(taken, H.Block.Of(new ExprStmt(CoreCall("NativeCore.Locks", "Exit", locked, [], held)) { Span = At(locked) }), null) { Span = At(locked) })) { Span = At(locked) };
        if (letGo is not null) yield return letGo;
    }

    /// <summary>The locals of a declaration (a statement's or a for loop's) and the assignments of their initializers.</summary>
    IEnumerable<Stmt> Declaration(VariableDeclarationSyntax d)
    {
        foreach (var v in d.Variables)
        {
            var local = (ILocalSymbol)model.GetDeclaredSymbol(v)!;
            // A local a lambda captures is the closure's field, which the declaration only assigns.
            // ref var x = ref place: a reference bound to the place (TO-DO "M6: Ref Locals and Returns").
            if (local.IsRef && v.Initializer is { Value: RefExpressionSyntax bound })
            {
                yield return new BindRef(DeclareLocal(local, Type(local.Type, v)), Target(bound.Expression)) { Span = At(v) };
                continue;
            }
            var target = _closureOf.ContainsKey(local) ? Variable(local, v) : new LocalRef(DeclareLocal(local, Type(local.Type, v)));
            if (v.Initializer is { } init) yield return new Assign(target, Expr(init.Value)) { Span = At(v) };
        }
    }

    H.Block AsBlock(StatementSyntax s) => s is BlockSyntax b ? Block(b) : new H.Block([.. Statement(s)]);

    Stmt ExpressionStatement(ExpressionSyntax e)
    {
        // VectorN.Store(vector, pointer) and vector.Store(pointer): a store of the vector through the pointer.
        if (e is InvocationExpressionSyntax store && model.GetSymbolInfo(store).Symbol is IMethodSymbol { Name: "Store" } storing
            && IsVectorClass(storing.ContainingType) && !storing.ContainingType.IsGenericType)
        {
            var (method, stored) = VectorArguments(storing, store);
            if (method.Parameters is [{ Type: var vectorType }, { Type: IPointerTypeSymbol }])
                return new Assign(new Deref(new H.Convert(stored[1], new PointerType(Type(vectorType, store))) { Span = At(store) }) { Span = At(store) }, stored[0]) { Span = At(store) };
        }
        // Unsafe.Write and WriteUnaligned through a reference (TO-DO "M6: Binder: .NET Members III"): a store of a T at the place's address.
        if (e is InvocationExpressionSyntax { ArgumentList.Arguments: [var unsafeDestination, var unsafeValue] } unsafeWrite
            && model.GetSymbolInfo(unsafeWrite).Symbol is IMethodSymbol { Name: "Write" or "WriteUnaligned", TypeArguments: [var storedType], Parameters: [{ RefKind: RefKind.Ref } byReference, _] } unsafeWriter
            && unsafeWriter.ContainingType.ToDisplayString() == "System.Runtime.CompilerServices.Unsafe")
            return new Assign(new Deref(new H.Convert(new AddressOf(Place(unsafeDestination, byReference)) { Span = At(unsafeWrite) }, new PointerType(TypeArgument(storedType, unsafeWrite)))
                { Span = At(unsafeWrite) }) { Span = At(unsafeWrite) }, Expr(unsafeValue.Expression)) { Span = At(unsafeWrite) };
        // The core's WriteElement<T>(pointer, index, value): a store through the pointer.
        if (e is InvocationExpressionSyntax { ArgumentList.Arguments: [var p, var i, var v] } write
            && model.GetSymbolInfo(write).Symbol is IMethodSymbol { Name: "WriteElement", IsExtern: true, TypeArguments: [var written] } writer && NativeCore.IsCore(writer))
            return new Assign(PointerElement(new H.Convert(Expr(p.Expression), new PointerType(TypeArgument(written, write))) { Span = At(write) }, Expr(i.Expression), write),
                Expr(v.Expression)) { Span = At(write) };
        switch (e)
        {
            // a ??= b whose b awaits, made whole by its spilling (Async.cs's Spill).
            case AssignmentExpressionSyntax spilledCoalescing when spilledCoalescing.IsKind(SyntaxKind.CoalesceAssignmentExpression) && _spilled is not null && _spilled.ContainsKey(spilledCoalescing):
                return H.Block.Of();
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.SimpleAssignmentExpression) && model.GetSymbolInfo(a.Left).Symbol is IDiscardSymbol:
                // _ = value: the value, evaluated and dropped.
                return new ExprStmt(Expr(a.Right)) { Span = At(a) };
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.SimpleAssignmentExpression) && a.Left is TupleExpressionSyntax or DeclarationExpressionSyntax:
                return Deconstruction(a);
            // r = ref place: the reference local bound again, to the place (TO-DO "M6: Binder: Expressions III").
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.SimpleAssignmentExpression) && a.Right is RefExpressionSyntax rebound
                && model.GetSymbolInfo(a.Left).Symbol is ILocalSymbol { IsRef: true } rebinding && !_closureOf.ContainsKey(rebinding):
                return new BindRef(LocalName(rebinding), Target(rebound.Expression)) { Span = At(a) };
            // x = v where x is a reference a call returns, but for a local's or a parameter's span element (a span's element
            // through a call, Trim, Slice, or a field's span): the reference bound once, then v stored through it, as compound
            // assignments do (TO-DO "Native C#: Stackalloc With an Initializer, and a Span's Element Through a Field or a Call").
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.SimpleAssignmentExpression) && ReturnsReference(a.Left)
                && !(a.Left is ElementAccessExpressionSyntax { Expression: IdentifierNameSyntax spanVariable } && model.GetSymbolInfo(spanVariable).Symbol is ILocalSymbol or IParameterSymbol):
                return ByReference(a.Left, _ => Expr(a.Right), a);
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.SimpleAssignmentExpression):
                return Store(a.Left, Expr(a.Right), a);
            // += and -= on a field-like event of the program: its delegate field combined with the handler, or the handler
            // removed from it, as its add and remove accessors do (TO-DO "M6: Combined Delegates and Events"); a static
            // event's global so (TO-DO "Native C#: Gaps in Everyday C#", item 4).
            case AssignmentExpressionSyntax a when a.Kind() is SyntaxKind.AddAssignmentExpression or SyntaxKind.SubtractAssignmentExpression
                && model.GetSymbolInfo(a.Left).Symbol is IEventSymbol subscribed && IsFieldLike(subscribed) && IsProgramType(subscribed.ContainingType)
                && subscribed is { IsAbstract: false, IsVirtual: false, IsOverride: false, ContainingType.TypeKind: not TypeKind.Interface }
                && a.Left is IdentifierNameSyntax or MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression }:
            {
                var statements = new List<Stmt>();
                Expr field;
                if (subscribed.IsStatic) field = EventField(subscribed, null, a.Left);
                else
                {
                    var owner = a.Left is MemberAccessExpressionSyntax { Expression: var receiver } ? Expr(receiver) : ThisRef(a.Left);
                    if (owner is not (LocalRef or ParamRef))
                    {
                        var held = Temporary(subscribed.ContainingType, a.Left);
                        statements.Add(new Assign(new LocalRef(held), owner) { Span = At(a.Left) });
                        owner = new LocalRef(held);
                    }
                    field = new FieldRef(owner, ClassName(subscribed.ContainingType), subscribed.Name) { Span = At(a.Left) };
                }
                var handler = Expr(a.Right);
                statements.Add(new Assign(field, a.IsKind(SyntaxKind.AddAssignmentExpression) ? new CombineDelegates(field, handler) { Span = At(a) }
                    : new RemoveDelegate(field, handler) { Span = At(a) }) { Span = At(a) });
                return new H.Block([.. statements]) { Span = At(a) };
            }
            // += and -= on another event of the program, one with its own accessors, an interface's, or a virtual one: a call
            // of its add or remove accessor, through the object's tables where the event is virtual or an interface's
            // (TO-DO "Native C#: Events With Their Own Accessors"). A .NET event's are not lowered.
            case AssignmentExpressionSyntax a when a.Kind() is SyntaxKind.AddAssignmentExpression or SyntaxKind.SubtractAssignmentExpression
                && model.GetSymbolInfo(a.Left).Symbol is IEventSymbol accessed
                && (a.IsKind(SyntaxKind.AddAssignmentExpression) ? accessed.AddMethod : accessed.RemoveMethod) is { } eventAccessor && InProgram(eventAccessor)
                && a.Left is IdentifierNameSyntax or MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression }:
            {
                var owner = accessed.IsStatic ? null : a.Left is MemberAccessExpressionSyntax { Expression: not BaseExpressionSyntax and var eventOwner } ? Expr(eventOwner) : ThisRef(a.Left);
                var direct = a.Left is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax };
                return new ExprStmt(CallOn(eventAccessor, owner, direct, [Expr(a.Right)], a)) { Span = At(a) };
            }
            case AssignmentExpressionSyntax a when model.GetSymbolInfo(a.Left).Symbol is IEventSymbol:
                return Fail<Stmt>(a, "an event subscription", H.Block.Of());
            case AssignmentExpressionSyntax a when CompoundOperator(a.Kind()) is { } op && ReturnsReference(a.Left):
                return ThroughReference(a.Left, op, () => CompoundOperand(a, op), a);
            case PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax when IncrementOf(e) is var (counted, step) && counted is not null && ReturnsReference(counted):
                return ThroughReference(counted, step, () => One(counted), e);
            // x[i] op= y and x[i]++ on an array a variable or a field holds, the index a constant, a variable or their operators: the element read
            // for the operator and stored, the array and the index read twice, which C#'s once agrees with, since the store's array and index are
            // evaluated before the value, and the value reads the element before its operand runs; the lifetime lowering holds the array where
            // the operand may call (TO-DO "Native C#: A Store Into a Field's Array at Speed": holding it in a local retained it for each store).
            // An operand that awaits is held as before: the array and the element are read before the await.
            case AssignmentExpressionSyntax a when CompoundOperator(a.Kind()) is { } op && PlainElement(a.Left) && !HasAwait(a):
                return Store(a.Left, Compute(op, a.Left, CompoundOperand(a, op), a), a);
            case PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax when IncrementOf(e) is var (plainStepped, plainStep) && plainStepped is not null && PlainElement(plainStepped):
                return Store(plainStepped, Compute(plainStep, plainStepped, One(plainStepped), e), e);
            // x[i] op= y and x[i]++ on an array that is not a variable (a field's): the array and the index held, once, as C# evaluates them (TO-DO "M6: Binder: Expressions II").
            case AssignmentExpressionSyntax a when CompoundOperator(a.Kind()) is { } op && !SingleEvaluation(a.Left) && IsArrayElement(a.Left, out var compoundElement, out var compoundIndex):
                return HeldElement(compoundElement, compoundIndex, place => new Assign(place, Compute(op, a.Left, CompoundOperand(a, op), a, place)) { Span = At(a) });
            case PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax when IncrementOf(e) is var (stepped, step) && stepped is not null && !SingleEvaluation(stepped)
                && IsArrayElement(stepped, out var steppedElement, out var steppedIndex):
                return HeldElement(steppedElement, steppedIndex, place => new Assign(place, Compute(step, stepped, One(stepped), e, place)) { Span = At(e) });
            // x.P op= y and x.P++ on an object that is not a variable (a field's): the object held, once, then its
            // property's get and set accessors or its field (TO-DO "M6: Binder: the Rest").
            case AssignmentExpressionSyntax a when CompoundOperator(a.Kind()) is { } op && !SingleEvaluation(a.Left)
                && HeldMember(a.Left, current => Compute(op, a.Left, CompoundOperand(a, op), a, current), a) is { } heldCompound:
                return heldCompound;
            case PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax when IncrementOf(e) is var (memberStepped, memberStep) && memberStepped is not null
                && !SingleEvaluation(memberStepped) && HeldMember(memberStepped, current => Compute(memberStep, memberStepped, One(memberStepped), e, current), e) is { } heldIncrement:
                return heldIncrement;
            // x op= y and x++ on another variable (a pointer's element, a field of a struct that is an array's element): its
            // place bound by reference once, as C# takes its address once (TO-DO "M6: Binder: Refusals V").
            case AssignmentExpressionSyntax a when CompoundOperator(a.Kind()) is { } op && !SingleEvaluation(a.Left) && IsVariable(a.Left):
                return ThroughReference(a.Left, op, () => CompoundOperand(a, op), a);
            case PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax when IncrementOf(e) is var (variable, variableStep) && variable is not null
                && !SingleEvaluation(variable) && IsVariable(variable):
                return ThroughReference(variable, variableStep, () => One(variable), e);
            case AssignmentExpressionSyntax a when CompoundOperator(a.Kind()) is { } op:
                return SingleEvaluation(a.Left) ? Store(a.Left, Compute(op, a.Left, CompoundOperand(a, op), a), a)
                    : Fail<Stmt>(a, "a compound assignment to a member of a computed object", H.Block.Of());
            case PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax when IncrementOf(e) is var (operand, op) && operand is not null:
                return SingleEvaluation(operand) ? Store(operand, Compute(op, operand, One(operand), e), e)
                    : Fail<Stmt>(e, "an increment of a member of a computed object", H.Block.Of());
            case InvocationExpressionSyntax inv when model.GetSymbolInfo(inv).Symbol is IMethodSymbol omitted && Omitted(omitted, inv):
                // C# removes the call, its arguments too.
                return H.Block.Of();
            case InvocationExpressionSyntax inv when model.GetSymbolInfo(inv).Symbol is IMethodSymbol debug && IsDebugCheck(debug):
                return DebugCheck(inv, debug);
            case InvocationExpressionSyntax inv when model.GetSymbolInfo(inv).Symbol is IMethodSymbol m && IsHelper(m):
                return Helper(inv, m);
            case InvocationExpressionSyntax:
                return new ExprStmt(Expr(e)) { Span = At(e) };
            // `new T(...);`: the value made for its constructor's effects (its exceptions), then dropped.
            case BaseObjectCreationExpressionSyntax:
                return new ExprStmt(Expr(e)) { Span = At(e) };
            case ThrowExpressionSyntax t:
                // A void method's `=> throw x` body: a throw statement.
                return new H.Throw(Thrown(Expr(t.Expression), t)) { Span = At(t) };
            case ConditionalAccessExpressionSyntax access:
            {
                // a?.M(); runs M when a is not null; on a T?, on its value when it has one, as ConditionalAccess does. a is lowered
                // before its receiver is pushed: in a chain, a?.b?.M(), .b is on the receiver of the ?. around it (TO-DO "M6: Binder: the Platform's Stages").
                // A temporary of object, an interface or a type parameter lets go of a after the if, either way (LetGo).
                var accessed = model.GetTypeInfo(access.Expression).Type;
                var held = Temporary(accessed, access.Expression);
                var letGo = LetGoOfLast(e);
                var acquire = new Assign(new LocalRef(held), Expr(access.Expression)) { Span = At(e) };
                Expr present = new Binary(BinaryOp.Ne, new LocalRef(held), new Const(null, HType.Null));
                Expr receiver = new LocalRef(held);
                var prepare = new List<Stmt>();
                if (NullableOf(accessed) is { } accessedValue)
                {
                    var value = Temporary(accessedValue, access.Expression);
                    present = new HasValue(new LocalRef(held)) { Span = At(e) };
                    prepare.Add(new Assign(new LocalRef(value), new ValueOf(new LocalRef(held), false) { Span = At(e) }) { Span = At(e) });
                    receiver = new LocalRef(value);
                }
                _receivers.Push(receiver);
                try
                {
                    var accessing = new If(present, new H.Block([.. prepare, ExpressionStatement(access.WhenNotNull)]), null) { Span = At(e) };
                    return letGo is null ? new H.Block([acquire, accessing]) : new H.Block([acquire, accessing, letGo]);
                }
                finally { _receivers.Pop(); }
            }
            // a ??= b on a T?: b stored, as a T?, when a has no value (TO-DO "M6: Binder: the Platform's Stages").
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.CoalesceAssignmentExpression) && SingleEvaluation(a.Left)
                && NullableOf(model.GetTypeInfo(a.Left).Type) is not null:
            {
                var stored = NullableOf(model.GetTypeInfo(a.Right).ConvertedType ?? model.GetTypeInfo(a.Right).Type) is null ? new MakeNullable(Expr(a.Right)) { Span = At(a.Right) } : Expr(a.Right);
                return new If(new Unary(UnaryOp.Not, new HasValue(Expr(a.Left)) { Span = At(a) }) { Span = At(a) }, H.Block.Of(Store(a.Left, stored, a)), null) { Span = At(a) };
            }
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.CoalesceAssignmentExpression) && !SingleEvaluation(a.Left)
                && IsArrayElement(a.Left, out var coalesced, out var coalescedIndex) && NullableOf(model.GetTypeInfo(a.Left).Type) is null:
                // On an element of an array that is not a variable: the array and the index held, once (TO-DO "Self-Hosting: Constructs the Compiler Uses").
                return HeldElement(coalesced, coalescedIndex, place => new If(new Binary(BinaryOp.Eq, place, new Const(null, HType.Null)) { Span = At(a) },
                    H.Block.Of(new Assign(place, Expr(a.Right)) { Span = At(a) }), null) { Span = At(a) });
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.CoalesceAssignmentExpression):
                // a ??= b stores b when a is null; a is read and written, so it must not change when evaluated twice.
                return SingleEvaluation(a.Left)
                    ? new If(new Binary(BinaryOp.Eq, Expr(a.Left), new Const(null, HType.Null)), H.Block.Of(Store(a.Left, Expr(a.Right), a)), null) { Span = At(a) }
                    : Fail<Stmt>(a, "??= on a member of a computed object", H.Block.Of());
            default:
                return Fail<Stmt>(e, "this expression statement", H.Block.Of());
        }
    }
}
