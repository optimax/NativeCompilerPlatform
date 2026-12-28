// Async methods (TO-DO "Async and Await", step 4; Documents/architecture/threads-and-async-v1-draft.md, section 5): a method
// with `async` becomes a class of the program, as an iterator does (Iterators.cs), whose MoveNext runs the body as a state
// machine: the method's locals, parameters and `this` are fields, saved at each await that suspends and restored when
// MoveNext is entered again, and MoveNext resumes structurally (ResumableBlock), through a try's catches too.
//
// The method makes the object and its task (NativeCore.AsyncMethods), and calls Step, which calls MoveNext. MoveNext gives
// 0 where it suspended, 1 where the body ended (its result in $result), 2 where an exception escaped it, which the task
// keeps. An await whose awaiter has not completed saves the locals, sets the state, gives the awaiter Step's delegate
// ($continue) as its continuation, and returns 0 through the finally blocks around it without running them ($suspending);
// once the continuation is given, another thread may run MoveNext, so nothing of the object is touched after it. Step,
// when the body ended, frees the object before it completes the task, whose continuations may free the task.
//
// An await inside an expression is spilled first (Spill): what the statement evaluates before it goes to temporaries,
// in C#'s order, then the await's statements, so that the statement then reads the awaits' results and those values
// from the temporaries (Unconverted takes them from _spilled). A while loop whose condition awaits tests it inside the
// loop. An async local function is lowered as a method is, the variables it captures given by value, as an iterator's; an
// async lambda's object holds the closure the lambda takes, which MoveNext restores as it restores the locals (TO-DO "Async
// and Await II"). A try whose catch or finally clause awaits is lowered as C#'s compiler lowers it (AwaitingTry); a for or do
// loop whose condition or step awaits becomes a while (true) loop that runs them after its first pass (AwaitingLoop). An
// async iterator is an iterator's class whose MoveNext is an async method's, and await foreach awaits its MoveNextAsync
// and, in a finally that awaits, its DisposeAsync (AsyncIterator, AwaitForEach).
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    const string TaskField = "$task", ResultField = "$result", ContinueField = "$continue", AwaitMarker = "$await";
    // MoveNext's outcomes; an async iterator's MoveNext also gives Yielded at a yield return.
    const int Suspended = 0, Ended = 1, Failed = 2, Yielded = 3;

    /// <summary>The values an awaiting statement evaluated before its awaits, and the awaits' results, by their syntax (Spill).</summary>
    Dictionary<ExpressionSyntax, Expr>? _spilled;

    /// <summary>
    /// The value of a compound assignment's target that awaits in its operand, read before the await (Spill), which the
    /// assignment computes with (Compute), while it stores into the target's place, by the target's syntax.
    /// </summary>
    Dictionary<ExpressionSyntax, Expr>? _spilledReads;

    /// <summary>Where an object initializer that awaits, being spilled, puts its statements (Spill, ObjectInitializer); null otherwise.</summary>
    List<Stmt>? _initializingInto;

    /// <summary>Whether nothing in the async method writes a variable (NeverWritten), by the variable.</summary>
    readonly Dictionary<ISymbol, bool> _neverWritten = new(SymbolEqualityComparer.Default);

    /// <summary>The statements whose awaits are spilled, which Statement then lowers as any statement is.</summary>
    readonly HashSet<StatementSyntax> _awaitsSpilled = [];

    /// <summary>
    /// A temporary of the statement whose awaits are being spilled (BeginSpill): an operand held, an await's result, the
    /// value of a ?:, &amp;&amp; or || that awaits. The statement reads it only while it runs, so an await's suspension
    /// saves it only where the statement reads it after that await (IteratorInfo.HeldAcross, taken as the await is made;
    /// ResumableBlock), MoveNext lets go of its field as it restores it (AsyncMoveNext), and once the statement has read
    /// it, its local is let go of too (Released): the state machine does not keep a value past its last use, which .NET's
    /// collector would take (TO-DO "Native C#: An Async Method's Values Let Go After Their Last Use"). Outside a
    /// spilling, a temporary as any.
    /// </summary>
    string SpillTemporary(ITypeSymbol? type, SyntaxNode at)
    {
        var name = Temporary(type, at);
        KeepSpilled(_locals[^1]);
        return name;
    }

    /// <summary>A temporary the statement being spilled made, kept as SpillTemporary keeps its own (an object an initializer that awaits builds).</summary>
    void KeepSpilled(Local made)
    {
        if (_iterator!.Spilling is not { } spilling) return;
        _iterator.Spilled.Add(made.Name);
        spilling.Add(made);
    }

    /// <summary>A statement's awaits begin to be spilled; null where an outer statement's spilling goes on, whose temporaries they are.</summary>
    List<Local>? BeginSpill()
    {
        // Not `Spilling is null ? _iterator.Spilling = [] : null`: natively an assignment whose value is used, to a member of a
        // computed object, is refused (NC0001), and the compiler builds itself natively (tests\SelfHost).
        var iterator = _iterator!;
        if (iterator.Spilling is not null) return null;
        List<Local> spilling = [];
        iterator.Spilling = spilling;
        return spilling;
    }

    /// <summary>The spilling BeginSpill began ends: its temporaries, which Released lets go of.</summary>
    List<Local> EndSpill(List<Local>? spilling)
    {
        if (spilling is null) return [];
        _iterator!.Spilling = null;
        return spilling;
    }

    /// <summary>A spilling's temporaries that may hold counted values set to their default, after the code that last reads them.</summary>
    List<Stmt> Released(List<Local> spilled, SyntaxNode at) =>
        [.. spilled.Where(l => !l.ByRef && MayHoldCounted(l.Type)).Select(l => (Stmt)new Assign(new LocalRef(l.Name), new Default(l.Type)) { Span = At(at) })];

    /// <summary>Whether a value of a type may hold a counted object, which its release lets go of.</summary>
    static bool MayHoldCounted(HType type) => type is not (PrimitiveType or EnumType or PointerType or VectorType or FixedBufferType);

    /// <summary>Whether a node awaits, outside the lambdas and local functions in it: an await, an await foreach or an await using.</summary>
    static bool HasAwait(SyntaxNode node) =>
        node.DescendantNodesAndSelf(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).Any(n => n is AwaitExpressionSyntax
            || n is CommonForEachStatementSyntax { AwaitKeyword.RawKind: (int)SyntaxKind.AwaitKeyword } || n is UsingStatementSyntax { AwaitKeyword.RawKind: (int)SyntaxKind.AwaitKeyword }
            || n is LocalDeclarationStatementSyntax { AwaitKeyword.RawKind: (int)SyntaxKind.AwaitKeyword });

    /// <summary>
    /// The task type an async method gives: Task, Task&lt;T&gt;, ValueTask or ValueTask&lt;T&gt; (Valued: its task as a ValueTask;
    /// TO-DO "Async and Await II"), or none; not supported for any other type.
    /// </summary>
    static (bool Supported, ITypeSymbol? Result, bool Valued) AsyncResult(IMethodSymbol symbol) =>
        symbol.ReturnsVoid ? (true, null, false)
        : symbol.ReturnType is INamedTypeSymbol { ContainingNamespace: { Name: "Tasks", ContainingNamespace: { Name: "Threading", ContainingNamespace.Name: "System" } } } task
            && task.Name is "Task" or "ValueTask" ? (true, task.TypeArguments.FirstOrDefault(), task.Name == "ValueTask")
        : (false, null, false);

    /// <summary>
    /// An async method's body: a new object of its class, holding `this` and the arguments, its task, and Step's delegate;
    /// Step run once; the task returned. The class and its functions are lowered too. An async lambda's is named after its
    /// lifted function (`lifted`), holds `this` where the lambda has a receiver, and holds the closure the lambda takes.
    /// </summary>
    H.Block Async(SyntaxNode m, BlockSyntax? block, ExpressionSyntax? expressionBody, IMethodSymbol symbol, string? lifted = null, bool lambdaReceiver = false)
    {
        var (supported, result, valued) = AsyncResult(symbol);
        if (!supported) return Fail(m, $"an async method returning '{symbol.ReturnType.ToDisplayString()}'", H.Block.Of());
        var isLambda = symbol.MethodKind == MethodKind.AnonymousFunction;
        var name = $"{lifted ?? CSharpFrontend.NameOf(symbol)}$async";
        var typeParameters = (ImmutableArray<ITypeParameterSymbol>)[.. AllTypeParameters(symbol.ContainingType), .. EnclosingTypeParameters(symbol), .. symbol.TypeParameters];
        var type = new ClassType(name) { TypeArguments = [.. typeParameters.Select(p => (HType)new TypeParameterType(p.Name))] };
        var isVoid = symbol.ReturnsVoid;
        // A ValueTask's method makes a task as a Task's does, and gives it as a ValueTask.
        var taskSymbol = !valued ? symbol.ReturnType : result is null ? model.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task")!
            : model.Compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1")!.Construct(result);
        var taskType = isVoid ? null : Type(taskSymbol, m);
        var resultType = result is null ? null : Type(result, m);
        var actionType = Type(model.Compilation.GetTypeByMetadataName("System.Action"), m);

        // MoveNext, lowered apart, so that its locals are its own; a lambda's with the closures around it, as a lambda's function is (Lifted).
        var inner = isLambda ? Lifted(m, _base) : new Lowering(model, diagnostics, core);
        inner._iterator = new IteratorInfo(name, type) { Async = true, Returns = resultType, IsVoid = isVoid };
        var moveNext = inner.AsyncMoveNext(m, block, expressionBody, symbol, isLambda ? lambdaReceiver : HoldsThis(symbol));
        LiftedFunctions.AddRange(inner.LiftedFunctions);
        ClosureStructs.AddRange(inner.ClosureStructs);
        IteratorClasses.AddRange(inner.IteratorClasses);
        if (moveNext is null) { _failed = true; return H.Block.Of(); }

        var self = new ParamRef(This) { Span = At(m) };
        Expr Member(Expr instance, string field) => new FieldRef(instance, name, field) { Span = At(m) };
        Expr I32(int value) => new Const(value, HType.I32);
        var receiver = new Parameter(This, type);
        var held = moveNext.Locals.Where(l => l.Name != Suspending).ToList();
        var captured = symbol.MethodKind == MethodKind.LocalFunction ? Captures(symbol).Select(c => c.Name).ToHashSet() : [];
        var given = held.Where(l => l.Name == IteratorThis || l.Name == ClosureName && isLambda || symbol.Parameters.Any(p => !p.IsDiscard && p.Name == l.Name)
            || captured.Contains(l.Name)).Select(l => l.Name).ToList();

        var constructor = new Function($"{name}..ctor()", FunctionKind.Constructor, name, [receiver], HType.Void, [], H.Block.Of()) { Span = At(m) };
        // Step: MoveNext; where the body ended, the object is freed, then its task completed, with its result.
        const string outcome = "$outcome", task = "$completed", value = "$value";
        var stepLocals = new List<Local> { new(outcome, HType.I32) };
        var step = new List<Stmt>
        {
            new Assign(new LocalRef(outcome), new Call(moveNext.Name, [self]) { TypeArguments = type.TypeArguments }) { Span = At(m) },
            new If(new Binary(BinaryOp.Eq, new LocalRef(outcome), I32(Suspended)), H.Block.Of(new H.Return(null)), null) { Span = At(m) },
        };
        if (taskType is not null)
        {
            stepLocals.Add(new Local(task, taskType));
            step.Add(new Assign(new LocalRef(task), Member(self, TaskField)) { Span = At(m) });
            if (resultType is not null)
            {
                stepLocals.Add(new Local(value, resultType));
                step.Add(new Assign(new LocalRef(value), Member(self, ResultField)) { Span = At(m) });
            }
        }
        step.Add(new H.Free(self) { Span = At(m) });
        if (taskType is not null)
            step.Add(new If(new Binary(BinaryOp.Eq, new LocalRef(outcome), I32(Ended)), H.Block.Of(new ExprStmt(resultType is null
                ? CoreCall(AsyncCore, "Completed", m, [], new LocalRef(task))
                : CoreCall(AsyncCore, "CompletedWith", m, [Type(result!, m)], new LocalRef(task), new LocalRef(value))) { Span = At(m) }), null) { Span = At(m) });
        step.Add(new H.Return(null) { Span = At(m) });
        var stepFunction = new Function($"{name}.Step()", FunctionKind.Instance, name, [receiver], HType.Void, [.. stepLocals], new H.Block([.. step])) { Span = At(m) };
        LiftedFunctions.AddRange([moveNext, constructor, stepFunction]);
        var fields = new List<Field> { new(StateField, HType.I32), new(ContinueField, actionType) };
        if (taskType is not null) fields.Add(new Field(TaskField, taskType));
        if (resultType is not null) fields.Add(new Field(ResultField, resultType));
        fields.AddRange(inner._iterator!.Awaiters.Select(a => new Field(a.Name, a.Type)));
        fields.AddRange(held.Select(l => new Field(l.Name, l.Type)));
        IteratorClasses.Add(new ClassDef(name, NativeCore.ObjectName, [.. fields], [])
        {
            Span = At(m),
            TypeParameters = TypeParametersOf(typeParameters, m),
        });

        // The method itself: the object, its task and Step's delegate, `this` and the arguments; Step; the task, read first,
        // since Step frees the object where the body ends at once.
        var machine = new LocalRef("$machine") { Span = At(m) };
        _locals.Add(new Local(machine.Name, type));
        var body = new List<Stmt> { new Assign(machine, new New(name, constructor.Name, []) { Span = At(m), TypeArguments = type.TypeArguments }) { Span = At(m) } };
        if (taskType is not null)
            body.Add(new Assign(Member(machine, TaskField), resultType is null ? CoreCall(AsyncCore, "Started", m, [])
                : CoreCall(AsyncCore, "StartedOf", m, [Type(result!, m)])) { Span = At(m) });
        foreach (var g in given)
            body.Add(new Assign(Member(machine, g), g == IteratorThis ? self : new ParamRef(g)) { Span = At(m) });
        body.Add(new Assign(Member(machine, ContinueField), new MakeDelegate(stepFunction.Name, machine, actionType) { Span = At(m), TypeArguments = type.TypeArguments }) { Span = At(m) });
        LocalRef? started = null;
        if (taskType is not null)
        {
            started = new LocalRef("$started") { Span = At(m) };
            _locals.Add(new Local(started.Name, taskType));
            body.Add(new Assign(started, Member(machine, TaskField)) { Span = At(m) });
        }
        body.Add(new ExprStmt(new Call(stepFunction.Name, [machine]) { Span = At(m), TypeArguments = type.TypeArguments }) { Span = At(m) });
        body.Add(new H.Return(!valued ? started : result is null ? CoreCall(AsyncCore, "Valued", m, [], started!)
            : CoreCall(AsyncCore, "ValuedOf", m, [Type(result, m)], started!)) { Span = At(m) });
        return new H.Block([.. body]);
    }

    const string AsyncCore = "NativeCore.AsyncMethods";

    /// <summary>
    /// An async iterator (TO-DO "Async and Await II"): a method giving IAsyncEnumerable&lt;T&gt; or IAsyncEnumerator&lt;T&gt; with
    /// `yield return` and `await`, as an iterator is (Iterators.cs), but whose class's MoveNext is an async method's
    /// (AsyncMoveNext): it gives Yielded at a yield return (Current in $current), Ended at the end or a yield break, and
    /// Suspended at an await, whose continuation runs Step again. MoveNextAsync makes a task (`$task`, a Task&lt;bool&gt;),
    /// runs Step and gives the task as a ValueTask&lt;bool&gt;; Step completes it with true where MoveNext yielded, with false
    /// where it ended, and MoveNext faults it with the exception that escaped. DisposeAsync resumes one suspended at a
    /// yield return with $disposing set, so that it leaves through its finally blocks, as an iterator's Dispose does.
    /// GetAsyncEnumerator makes a new object, as GetEnumerator does, its CancellationToken given to the [EnumeratorCancellation]
    /// parameter as C# gives it.
    /// </summary>
    H.Block AsyncIterator(SyntaxNode m, BlockSyntax? block, IMethodSymbol symbol)
    {
        var compilation = model.Compilation;
        var asyncEnumerable = compilation.GetTypeByMetadataName("System.Collections.Generic.IAsyncEnumerable`1");
        var asyncEnumerator = compilation.GetTypeByMetadataName("System.Collections.Generic.IAsyncEnumerator`1");
        var asyncDisposable = compilation.GetTypeByMetadataName("System.IAsyncDisposable");
        if (asyncEnumerable is null || asyncEnumerator is null || asyncDisposable is null || symbol.ReturnType is not INamedTypeSymbol { TypeArguments: [var element] } returned
            || !SymbolEqualityComparer.Default.Equals(returned.OriginalDefinition, asyncEnumerable) && !SymbolEqualityComparer.Default.Equals(returned.OriginalDefinition, asyncEnumerator))
            return Fail(m, "an async iterator that returns neither IAsyncEnumerable<T> nor IAsyncEnumerator<T>", H.Block.Of());
        if (block is null) return Fail(m, "an async iterator without a block body", H.Block.Of());
        var enumerable = SymbolEqualityComparer.Default.Equals(returned.OriginalDefinition, asyncEnumerable);
        var name = $"{CSharpFrontend.NameOf(symbol)}$asyncIterator";
        var typeParameters = (ImmutableArray<ITypeParameterSymbol>)[.. AllTypeParameters(symbol.ContainingType), .. EnclosingTypeParameters(symbol), .. symbol.TypeParameters];
        var type = new ClassType(name) { TypeArguments = [.. typeParameters.Select(p => (HType)new TypeParameterType(p.Name))] };
        var enumeratorSymbol = asyncEnumerator.Construct(element);
        var enumerableSymbol = asyncEnumerable.Construct(element);
        var boolean = compilation.GetSpecialType(SpecialType.System_Boolean);
        var taskType = Type(compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1")!.Construct(boolean), m);
        var actionType = Type(compilation.GetTypeByMetadataName("System.Action"), m);

        // MoveNext, lowered apart, so that its locals are its own.
        var inner = new Lowering(model, diagnostics, core) { _iterator = new IteratorInfo(name, type) { Async = true, Enumerates = true } };
        var moveNext = inner.AsyncMoveNext(m, block, null, symbol, HoldsThis(symbol));
        LiftedFunctions.AddRange(inner.LiftedFunctions);
        ClosureStructs.AddRange(inner.ClosureStructs);
        IteratorClasses.AddRange(inner.IteratorClasses);
        if (moveNext is null) { _failed = true; return H.Block.Of(); }

        var self = new ParamRef(This) { Span = At(m) };
        Expr Member(Expr instance, string field) => new FieldRef(instance, name, field) { Span = At(m) };
        Expr I32(int value) => new Const(value, HType.I32);
        Stmt Set(string field, Expr value) => new Assign(Member(self, field), value) { Span = At(m) };
        var receiver = new Parameter(This, type);
        var held = moveNext.Locals.Where(l => l.Name != Suspending).ToList();
        var captured = symbol.MethodKind == MethodKind.LocalFunction ? Captures(symbol).Select(c => c.Name).ToHashSet() : [];
        var given = held.Where(l => l.Name == IteratorThis || symbol.Parameters.Any(p => p.Name == l.Name) || captured.Contains(l.Name)).Select(l => l.Name).ToList();
        var constructor = new Function($"{name}..ctor()", FunctionKind.Constructor, name, [receiver], HType.Void, [], H.Block.Of()) { Span = At(m) };
        var created = new New(name, constructor.Name, []) { Span = At(m), TypeArguments = type.TypeArguments };

        // Step: MoveNext; the task completed with true where it yielded, else the iterator finished and the task completed
        // with false where it ended (MoveNext faulted it where it failed). Nothing of the object is touched after.
        const string outcome = "$outcome", completed = "$completed";
        var outcomeRef = new LocalRef(outcome) { Span = At(m) };
        var completedRef = new LocalRef(completed) { Span = At(m) };
        Expr Is(int value) => new Binary(BinaryOp.Eq, outcomeRef, I32(value)) { Span = At(m) };
        var stepFunction = new Function($"{name}.Step()", FunctionKind.Instance, name, [receiver], HType.Void,
            [new Local(outcome, HType.I32), new Local(completed, taskType)], H.Block.Of(
                new Assign(outcomeRef, new Call(moveNext.Name, [self]) { TypeArguments = type.TypeArguments }) { Span = At(m) },
                new If(Is(Suspended), H.Block.Of(new H.Return(null)), null) { Span = At(m) },
                new Assign(completedRef, Member(self, TaskField)) { Span = At(m) },
                new If(Is(Yielded), H.Block.Of(
                    new ExprStmt(CoreCall(AsyncCore, "CompletedWith", m, [Type(boolean, m)], completedRef, new Const(true, HType.Bool))) { Span = At(m) },
                    new H.Return(null)), null) { Span = At(m) },
                Set(StateField, I32(Finished)),
                new If(Is(Ended), H.Block.Of(new ExprStmt(CoreCall(AsyncCore, "CompletedWith", m, [Type(boolean, m)], completedRef, new Const(false, HType.Bool))) { Span = At(m) }), null) { Span = At(m) },
                new H.Return(null))) { Span = At(m) };
        Stmt Started() => Set(TaskField, CoreCall(AsyncCore, "StartedOf", m, [Type(boolean, m)]));
        Stmt Stepped() => new ExprStmt(new Call(stepFunction.Name, [self]) { Span = At(m), TypeArguments = type.TypeArguments }) { Span = At(m) };
        // MoveNextAsync: false once finished, or for the enumerable that is not enumerated itself; else the task, run.
        var finished = new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Eq, Member(self, StateField), I32(Finished)),
            new Binary(BinaryOp.Eq, Member(self, StateField), I32(EnumerableOnly))) { Span = At(m) };
        var moveNextAsync = new Function($"{name}.MoveNextAsync()", FunctionKind.Instance, name, [receiver], Type(compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask`1")!.Construct(boolean), m),
            [new Local(completed, taskType)], H.Block.Of(
                new If(finished, H.Block.Of(new H.Return(CoreCall(AsyncCore, "NoMore", m, []))), null) { Span = At(m) },
                Started(),
                new Assign(completedRef, Member(self, TaskField)) { Span = At(m) },
                Stepped(),
                new H.Return(CoreCall(AsyncCore, "ValuedOf", m, [Type(boolean, m)], completedRef)))) { Span = At(m) };
        // The [EnumeratorCancellation] parameter the body uses, which GetAsyncEnumerator's token is given to, as C# gives it: the
        // token where the argument was none, the argument where the token is none or the same, else a source linking both, which
        // DisposeAsync disposes (TO-DO "Native C#: using Variables in Lambdas, break in await foreach, and WithCancellation").
        var tokenParameter = symbol.Parameters.FirstOrDefault(p => given.Contains(p.Name)
            && p.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.EnumeratorCancellationAttribute"));
        var sourceType = compilation.GetTypeByMetadataName("System.Threading.CancellationTokenSource");
        const string combined = "$combinedTokens";
        var linked = enumerable && tokenParameter is not null && sourceType is not null;
        var unlinking = new List<Stmt>();
        if (linked)
        {
            var dispose = sourceType!.GetMembers("Dispose").OfType<IMethodSymbol>().Single(d => d.Parameters.IsEmpty);
            unlinking.Add(new If(new Binary(BinaryOp.Ne, Member(self, combined), new Const(null, HType.Null)) { Span = At(m) }, H.Block.Of(
                new ExprStmt(CallOn(dispose, Member(self, combined), false, [], m)) { Span = At(m) },
                Set(combined, new Const(null, HType.Null))), null) { Span = At(m) });
        }
        // DisposeAsync: one suspended at a yield return resumed with $disposing, to leave through its finally blocks.
        var disposeAsync = new Function($"{name}.DisposeAsync()", FunctionKind.Instance, name, [receiver], Type(compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask")!, m),
            [new Local(completed, taskType)], new H.Block([
                .. unlinking,
                new If(new Binary(BinaryOp.Gt, Member(self, StateField), I32(0)) { Span = At(m) }, H.Block.Of(
                    Set(DisposingField, new Const(true, HType.Bool)),
                    Started(),
                    new Assign(completedRef, Member(self, TaskField)) { Span = At(m) },
                    Stepped(),
                    new H.Return(CoreCall(AsyncCore, "Valued", m, [], completedRef))), null) { Span = At(m) },
                Set(StateField, I32(Finished)),
                new H.Return(CoreCall(AsyncCore, "Done", m, []))])) { Span = At(m) };
        var current = new Function($"{name}.get_Current()", FunctionKind.Instance, name, [receiver], Type(element, m), [],
            H.Block.Of(new H.Return(Member(self, CurrentField)))) { Span = At(m) };
        var functions = new List<Function> { moveNext, constructor, stepFunction, moveNextAsync, disposeAsync, current };
        var implementations = new List<(INamedTypeSymbol Interface, string Method, string Function)>
        {
            (enumeratorSymbol, "get_Current", current.Name), (enumeratorSymbol, "MoveNextAsync", moveNextAsync.Name), (asyncDisposable, "DisposeAsync", disposeAsync.Name),
        };
        var enumeratorType = Type(enumeratorSymbol, m);
        if (enumerable)
        {
            // GetAsyncEnumerator: a new object with this one's arguments and `this`, its state 0.
            var made = new LocalRef("$enumerator") { Span = At(m) };
            var getEnumerator = asyncEnumerable.GetMembers("GetAsyncEnumerator").OfType<IMethodSymbol>().Single();
            var linking = new List<Stmt>();
            if (linked && getEnumerator.Parameters is [var tokenArgument])
            {
                var tokenType = tokenParameter!.Type;
                var equal = tokenType.GetMembers("op_Equality").OfType<IMethodSymbol>().Single();
                var link = sourceType!.GetMembers("CreateLinkedTokenSource").OfType<IMethodSymbol>().Single(c => c.Parameters.Length == 2);
                var tokenOf = sourceType.GetMembers("Token").OfType<IPropertySymbol>().Single().GetMethod!;
                Expr Same(Expr a, Expr b) => CallOn(equal, null, false, [a, b], m);
                Expr None() => new Default(Type(tokenType, m)) { Span = At(m) };
                Expr Argument() => new ParamRef(ParameterName(tokenArgument)) { Span = At(m) };
                var parameter = tokenParameter.Name;
                linking.Add(new If(Same(Member(self, parameter), None()), H.Block.Of(new Assign(Member(made, parameter), Argument()) { Span = At(m) }), H.Block.Of(
                    new If(new Binary(BinaryOp.LogicalAnd, new Unary(UnaryOp.Not, Same(Argument(), Member(self, parameter))), new Unary(UnaryOp.Not, Same(Argument(), None()))) { Span = At(m) }, H.Block.Of(
                        new Assign(Member(made, combined), CallOn(link, null, false, [Member(self, parameter), Argument()], m)) { Span = At(m) },
                        new Assign(Member(made, parameter), CallOn(tokenOf, Member(made, combined), false, [], m)) { Span = At(m) }), null) { Span = At(m) })) { Span = At(m) });
            }
            var getAsyncEnumerator = new Function($"{name}.GetAsyncEnumerator()", FunctionKind.Instance, name,
                [receiver, .. getEnumerator.Parameters.Select(p => new Parameter(ParameterName(p), Type(p.Type, m)))], enumeratorType,
                [new Local(made.Name, type)], new H.Block([
                    new Assign(made, created),
                    .. given.Select(g => new Assign(Member(made, g), Member(self, g))),
                    .. linking,
                    new Assign(Member(made, ContinueField), new MakeDelegate(stepFunction.Name, made, actionType) { Span = At(m), TypeArguments = type.TypeArguments }),
                    new H.Return(new H.Convert(made, enumeratorType))])) { Span = At(m) };
            functions.Add(getAsyncEnumerator);
            implementations.Add((enumerableSymbol, "GetAsyncEnumerator", getAsyncEnumerator.Name));
        }
        LiftedFunctions.AddRange(functions);
        var fields = new List<Field> { new(StateField, HType.I32), new(CurrentField, Type(element, m)), new(DisposingField, HType.Bool), new(ContinueField, actionType), new(TaskField, taskType) };
        if (linked) fields.Add(new Field(combined, Type(sourceType!, m)));
        fields.AddRange(inner._iterator!.Awaiters.Select(a => new Field(a.Name, a.Type)));
        fields.AddRange(held.Select(l => new Field(l.Name, l.Type)));
        IteratorClasses.Add(new ClassDef(name, NativeCore.ObjectName, [.. fields], [])
        {
            Span = At(m),
            ConstructedInterfaces = [(InterfaceType)enumeratorType, .. enumerable ? [(InterfaceType)Type(enumerableSymbol, m)] : Array.Empty<InterfaceType>()],
            Implementations = [.. implementations.Select(i => new Implementation(SlotName(i.Interface, InterfaceMethods(i.Interface).Single(x => x.Name == i.Method)), i.Function)
                { InterfaceTypeArguments = TypeArgumentsOf(i.Interface, m) })],
            TypeParameters = TypeParametersOf(typeParameters, m),
        });

        // The method itself: the new object, with `this`, the arguments, and Step's delegate for its awaits.
        var iterator = new LocalRef("$asyncIterator") { Span = At(m) };
        _locals.Add(new Local(iterator.Name, type));
        var body = new List<Stmt> { new Assign(iterator, created) { Span = At(m) } };
        if (enumerable) body.Add(new Assign(Member(iterator, StateField), I32(EnumerableOnly)) { Span = At(m) });
        foreach (var g in given)
            body.Add(new Assign(Member(iterator, g), g == IteratorThis ? self : new ParamRef(g)) { Span = At(m) });
        body.Add(new Assign(Member(iterator, ContinueField), new MakeDelegate(stepFunction.Name, iterator, actionType) { Span = At(m), TypeArguments = type.TypeArguments }) { Span = At(m) });
        body.Add(new H.Return(new H.Convert(iterator, Type(symbol.ReturnType, m))) { Span = At(m) });
        return new H.Block([.. body]);
    }

    /// <summary>
    /// await foreach (TO-DO "Async and Await II"), as C# lowers it: the enumerator GetAsyncEnumerator gives (its parameters,
    /// a CancellationToken, at their defaults), then <c>while (true) { await MoveNextAsync(), and break where it gives
    /// false; item = Current; body }</c> in a finally that awaits DisposeAsync (LeaveAwaitingFinally). An async iterator's
    /// object that the statement makes, and the enumerator it gives, are freed after, as foreach frees an iterator's.
    /// </summary>
    IEnumerable<Stmt> AwaitForEach(CommonForEachStatementSyntax each)
    {
        if (_iterator is not { Async: true }) return [Fail<Stmt>(each, "await foreach outside an async method", H.Block.Of())];
        var info = model.GetForEachStatementInfo(each);
        if (TargetOf(each, info) is not { } target || info.GetEnumeratorMethod is not { IsExtensionMethod: false } getEnumerator || info.MoveNextMethod is not { } moveNext
            || info.CurrentProperty?.GetMethod is not { } current || !ElementConvertible(info.ElementConversion, target.Type))
            return [Fail<Stmt>(each, "await foreach over this type", H.Block.Of())];
        if (JumpsOut([each.Statement], each).FirstOrDefault() is { } jump) return [Fail<Stmt>(jump, "a jump out of an await foreach", H.Block.Of())];
        var statements = new List<Stmt>();
        var cleanup = new List<Stmt>();
        Expr collection = Expr(each.Expression);
        var madeHere = (each.Expression is InvocationExpressionSyntax call ? model.GetSymbolInfo(call).Symbol as IMethodSymbol : null)
            is { IsIterator: true, IsAsync: true, IsVirtual: false, IsAbstract: false, IsOverride: false } iterator && InProgram(iterator);
        if (madeHere && model.GetTypeInfo(each.Expression).Type is { } madeType)
        {
            var made = new LocalRef(Temporary(madeType, each)) { Span = At(each) };
            statements.Add(new Assign(made, collection) { Span = At(each) });
            collection = made;
            cleanup.Add(new H.Free(made) { Span = At(each) });
        }
        else if (model.GetTypeInfo(each.Expression).Type is { IsValueType: true } valueType && collection is not LocalRef)
        {
            // A struct (ConfiguredCancelableAsyncEnumerable<T>, WithCancellation's) is a place for its GetAsyncEnumerator to be called on.
            var held = new LocalRef(Temporary(valueType, each)) { Span = At(each) };
            statements.Add(new Assign(held, collection) { Span = At(each) });
            collection = held;
        }
        var enumerator = new LocalRef(Temporary(getEnumerator.ReturnType, each)) { Span = At(each) };
        var defaults = getEnumerator.Parameters.Select(p => (Expr)new Default(Type(p.Type, each)) { Span = At(each) }).ToImmutableArray();
        statements.Add(new Assign(enumerator, CallOn(getEnumerator, collection, false, defaults, each)) { Span = At(each) });
        if (madeHere) cleanup.Insert(0, new H.Free(enumerator) { Span = At(each) });
        var region = EnterAwaitingFinally();
        var body = AwaitStatements(info.MoveNextAwaitableInfo, CallOn(moveNext, enumerator, false, [], each), moveNext.ReturnType, each, out var more);
        if (more is null) return [Fail<Stmt>(each, "this MoveNextAsync", H.Block.Of())];
        body.Add(new If(new Unary(UnaryOp.Not, more) { Span = At(each) }, H.Block.Of(new Break { Span = At(each) }), null) { Span = At(each) });
        body.AddRange(target.Bind(Element(CallOn(current, enumerator, false, [], each), info.ElementConversion, target.Type, each, info.ElementType)));
        body.AddRange(AsBlock(each.Statement).Statements);
        var disposal = AwaitedDisposal(getEnumerator.ReturnType, enumerator, info.DisposeAwaitableInfo, each) ?? [];
        var loop = LeaveAwaitingFinally(region, [new While(new Const(true, HType.Bool), new H.Block([.. body])) { Span = At(each) }], () => disposal, each);
        statements.Add(cleanup.Count > 0 ? new H.Try(loop, [], new H.Block([.. cleanup])) { Span = At(each) } : loop);
        return statements;
    }

    /// <summary>
    /// The async class's MoveNext: started once, else resumed where it suspended; the locals restored from their fields;
    /// the body, made resumable; 1 at its end. An exception escaping the body faults the task (an async void method's is
    /// unhandled), and MoveNext gives 2.
    /// </summary>
    Function? AsyncMoveNext(SyntaxNode m, BlockSyntax? block, ExpressionSyntax? expressionBody, IMethodSymbol symbol, bool holdsThis)
    {
        var info = _iterator!;
        _spilled = new Dictionary<ExpressionSyntax, Expr>();
        _spilledReads = new Dictionary<ExpressionSyntax, Expr>();
        info.Body = m;
        info.Function = symbol;
        // A lambda's own closure is made where its body is entered, as its function makes it; a method's and a local function's by Closure.
        var isLambda = symbol.MethodKind == MethodKind.AnonymousFunction;
        ImmutableArray<Stmt> closure = isLambda ? [.. Entered(m)] : Closure(m, symbol);
        // The method's `this`, parameters and given variables are locals of MoveNext, described as the method's (DebugData.cs).
        if (holdsThis) { _localNames.Add(IteratorThis); _locals.Add(new Local(IteratorThis, Type(OutermostOf(symbol).ContainingType, m)) { Debug = ThisDebug }); }
        // The closure a lambda takes: a local restored from its field, which ClosureFrom reads.
        if (isLambda && _base is not null) { _localNames.Add(ClosureName); _locals.Add(new Local(ClosureName, new ArrayType(_base.Type)) { Debug = ClosureDebug(ClosureName, null, HeldBy(_base, given: true, withThis: !holdsThis)) }); }
        foreach (var p in symbol.Parameters.Where(p => !p.IsDiscard))
        {
            _localNames.Add(p.Name);
            _locals.Add(new Local(p.Name, Type(p.Type, m)) { Debug = ParameterDebug(p) });
        }
        foreach (var c in symbol.MethodKind == MethodKind.LocalFunction ? Captures(symbol) : [])
        {
            _localNames.Add(c.Name);
            _locals.Add(new Local(c.Name, Type(c is ILocalSymbol local ? local.Type : ((IParameterSymbol)c).Type, m)) { Debug = CapturedDebug(c) });
        }
        // What MoveNext is entered with, which the method gives the object (Keep).
        var entering = _locals.Select(l => l.Name).ToList();
        H.Block body;
        if (block is not null) body = Block(block);
        else if (expressionBody is not null)
        {
            // An expression body: `return e;`, or an expression statement where there is no result.
            // Its spilled temporaries are let go of as MoveNext's run ends with it.
            var e = expressionBody;
            var pre = new List<Stmt>();
            var spilling = BeginSpill();
            if (info.Returns is null && Unparenthesized(e) is AwaitExpressionSyntax alone)
            {
                Spill(pre, alone.Expression);
                pre.AddRange(AwaitStatements(alone, out _));
                EndSpill(spilling);
            }
            else
            {
                Spill(pre, e);
                EndSpill(spilling);
                if (info.Returns is not null)
                {
                    pre.Add(new Assign(new FieldRef(new ParamRef(This), info.Name, ResultField), Expr(e)) { Span = At(e) });
                    pre.Add(new H.Return(new Const(Ended, HType.I32)) { Span = At(e) });
                }
                else pre.Add(ExpressionStatement(e));
            }
            body = new H.Block([.. pre]);
        }
        else body = Fail(m, "an async method without a body", H.Block.Of());
        if (!closure.IsEmpty) body = new H.Block([.. closure, .. body.Statements]);
        _locals.Add(new Local(Suspending, HType.Bool));
        var self = new ParamRef(This) { Span = At(m) };
        Expr Member(string field) => new FieldRef(self, info.Name, field) { Span = At(m) };
        Expr I32(int value) => new Const(value, HType.I32);
        var saved = _locals.Where(l => l.Name != Suspending).ToList();
        var awaits = Enumerable.Range(1, info.Yields).ToList();
        var statements = new List<Stmt>
        {
            new If(new Binary(BinaryOp.Eq, Member(StateField), I32(0)), H.Block.Of(new Assign(Member(StateField), I32(Running))), null) { Span = At(m) },
        };
        statements.AddRange(saved.Select(l => new Assign(new LocalRef(l.Name), Member(l.Name)) { Span = At(m) }));
        // The fields let go of once restored: a field holds a value only while the method is suspended, so that a local
        // assigned after, or a temporary let go of (SpillTemporary), leaves nothing behind in the object, as .NET's state
        // machine, whose variables are its fields, leaves nothing (TO-DO "Native C#: An Async Method's Values Let Go After
        // Their Last Use"). Only the method's MoveNext reads them: an async iterator's GetAsyncEnumerator copies those of
        // the enumerable, which is never enumerated itself.
        statements.AddRange(saved.Where(l => !l.ByRef && MayHoldCounted(l.Type)).Select(l => new Assign(Member(l.Name), new Default(l.Type) { Span = At(m) }) { Span = At(m) }));
        Keep(body, entering);
        var (resumable, _) = ResumableBlock(body, saved, m);
        statements.AddRange(resumable.Statements);
        statements.Add(new H.Return(I32(Ended)) { Span = At(m) });
        // An exception escaping the body: the task keeps it, or, for an async void method, it is unhandled.
        var exceptionClass = ClassName(model.Compilation.GetTypeByMetadataName("System.Exception")!);
        const string failure = "$failure";
        _locals.Add(new Local(failure, new ClassType(exceptionClass)));
        var caught = new LocalRef(failure);
        var faulted = new List<Stmt> { Catching(failure, failure, new ClassType(exceptionClass), m) };
        faulted.Add(new ExprStmt(info.IsVoid ? CoreCall(AsyncCore, "Unhandled", m, [], caught)
            : CoreCall(AsyncCore, "Faulted", m, [], Member(TaskField), caught)) { Span = At(m) });
        faulted.Add(new ExprStmt(CoreCall(Lifetime, "Released", m, [], caught)) { Span = At(m) });
        faulted.Add(new H.Return(I32(Failed)) { Span = At(m) });
        var guarded = new H.Try(new H.Block([.. statements]), [new Catch(exceptionClass, failure, Accepting(failure, null, m), new H.Block([.. faulted]))], null) { Span = At(m) };
        var f = new Function($"{info.Name}.MoveNext()", FunctionKind.Instance, info.Name, [new Parameter(This, info.Type)], HType.I32,
            [.. _locals], H.Block.Of(guarded)) { Span = At(m) };
        return _failed ? null : f;
    }

    /// <summary>
    /// `return e;` in an async method: its result kept, and MoveNext gives 1 through the finally blocks around it; inside a
    /// try whose finally awaits, it goes to that finally first (AwaitingTry).
    /// </summary>
    IEnumerable<Stmt> AsyncReturn(ReturnStatementSyntax r)
    {
        var info = _iterator!;
        if (r.Expression is { } value && info.Returns is not null)
            yield return new Assign(new FieldRef(new ParamRef(This), info.Name, ResultField), Expr(value)) { Span = At(r) };
        else if (r.Expression is { } discarded)
            yield return ExpressionStatement(discarded);
        foreach (var s in Returned(r)) yield return s;
    }

    /// <summary>MoveNext's end where the body returns: 1, or inside a try whose finally awaits, its flag set and a goto to its finally.</summary>
    IEnumerable<Stmt> Returned(SyntaxNode at)
    {
        if (_awaitingFinally.TryPeek(out var region))
        {
            yield return new Assign(new LocalRef(region.Returning), new Const(true, HType.Bool)) { Span = At(at) };
            yield return new Goto(region.Label) { Span = At(at) };
        }
        else yield return new H.Return(new Const(Ended, HType.I32)) { Span = At(at) };
    }

    /// <summary>The tries around the code being lowered whose finally awaits: the label before each finally's body, and its flag for a return.</summary>
    readonly Stack<(string Label, string Returning)> _awaitingFinally = new();

    /// <summary>What the catch clauses that await have caught, whose bodies run after their try: `throw;` in one throws it again.</summary>
    readonly HashSet<string> _movedCatches = new(StringComparer.Ordinal);

    /// <summary>
    /// A try of an async method whose catch or finally clause awaits (TO-DO "Async and Await II"), as C#'s compiler lowers it.
    /// A catch clause that awaits keeps what it caught (ExceptionLifetime.Keep) and notes its number; after the try, the
    /// clause's body runs with the exception in its variable, `throw;` throwing it again, and lets it go when it is left
    /// (Unkept). A finally clause that awaits runs after a try that catches any exception and keeps it, which is thrown
    /// again after the finally's body; a return inside goes to the finally first, its flag set, and returns after it. A
    /// break, continue or goto that would leave such a try is refused.
    /// </summary>
    Stmt AwaitingTry(TryStatementSyntax t)
    {
        var k = _temporaries++;
        var exceptionType = model.Compilation.GetTypeByMetadataName("System.Exception")!;
        var exceptionClass = new ClassType(ClassName(exceptionType));
        Expr I32(int value) => new Const(value, HType.I32);
        var awaitingFinally = t.Finally is { } final && HasAwait(final.Block);
        if (awaitingFinally && JumpsOut([t.Block, .. t.Catches.Select(c => c.Block)], t).FirstOrDefault() is { } jump)
            return Fail<Stmt>(jump, "a jump out of a try whose finally awaits", H.Block.Of());
        var region = awaitingFinally ? EnterAwaitingFinally() : default;
        // The try and its catches; a catch clause that awaits keeps the exception and its number, and its body runs after.
        var guarded = new List<Stmt>();
        var catches = ImmutableArray.CreateBuilder<Catch>();
        var moved = new List<(int Index, CatchClauseSyntax Clause, string? Local, ITypeSymbol Type)>();
        string pending = $"$pending{k}", caughtAt = $"$caughtAt{k}";
        if (t.Catches.Any(c => HasAwait(c.Block)))
        {
            _locals.Add(new Local(pending, HType.I32));
            _locals.Add(new Local(caughtAt, exceptionClass));
            guarded.Add(new Assign(new LocalRef(pending), I32(0)) { Span = At(t) });
            guarded.Add(new Assign(new LocalRef(caughtAt), new Const(null, HType.Null)) { Span = At(t) });
        }
        foreach (var clause in t.Catches)
        {
            if (!HasAwait(clause.Block))
            {
                if (CatchClause(clause) is { } kept) catches.Add(kept);
                continue;
            }
            var type = clause.Declaration is { } declaration ? model.GetTypeInfo(declaration.Type).Type : exceptionType;
            if (!IsNativeClass(type)) { Fail<object?>(clause, $"catching '{type?.ToDisplayString()}'", null); continue; }
            string? local = clause.Declaration is { } d && model.GetDeclaredSymbol(d) is ILocalSymbol variable ? DeclareLocal(variable, Type(type, d)) : null;
            var held = $"$caught{_temporaries++}";
            _locals.Add(new Local(held, Type(type, clause)));
            var filter = Accepting(local ?? held, clause.Filter is { } when ? FilterOf(when) : null, clause);
            var index = moved.Count + 1;
            var body = new List<Stmt> { Catching(held, local ?? held, Type(type, clause), clause) };
            body.Add(new Assign(new LocalRef(caughtAt), CoreCall(Lifetime, "Keep", clause, [Type(type!, clause)], new LocalRef(held))) { Span = At(clause) });
            body.Add(new Assign(new LocalRef(pending), I32(index)) { Span = At(clause) });
            body.Add(new ExprStmt(CoreCall(Lifetime, "Released", clause, [], new LocalRef(held))) { Span = At(clause) });
            catches.Add(new Catch(ClassName(type!), local ?? held, filter, new H.Block([.. body])));
            moved.Add((index, clause, local, type!));
        }
        // Without catches (a finally alone that awaits), the try's block as it is; with them, the block's temporaries
        // cleared as each begins (Clearing).
        var (locals, awaiters) = (_locals.Count, _iterator?.Awaiters.Count ?? 0);
        var tryBlock = Block(t.Block);
        Stmt tried = catches.Count > 0 ? new H.Try(tryBlock, Clearing(catches.ToImmutable(), locals, awaiters, t), null) { Span = At(t) } : tryBlock;
        guarded.Add(tried);
        foreach (var (index, clause, local, type) in moved)
        {
            var handled = new List<Stmt>();
            if (local is not null)
                handled.Add(new Assign(new LocalRef(local), new H.Convert(new LocalRef(caughtAt), Type(type, clause)) { Span = At(clause) }) { Span = At(clause) });
            // A captured exception variable: as Try's clause makes it.
            if (clause.Declaration is { } declared && model.GetDeclaredSymbol(declared) is ILocalSymbol captured && local is not null
                && _scopes.TryGetValue(clause, out var clauseClosure) && _closureOf.ContainsKey(captured))
            {
                handled.AddRange(Allocation(clauseClosure, clause.Block));
                handled.Add(new Assign(ClosureVariable(clauseClosure, captured, clause.Block),
                    CoreCall(Lifetime, "Acquire", clause, [Type(captured.Type, clause)], new LocalRef(local))) { Span = At(clause) });
            }
            _caught.Push(caughtAt);
            _movedCatches.Add(caughtAt);
            var block = Block(clause.Block);
            _caught.Pop();
            handled.Add(new H.Try(block, [], H.Block.Of(new ExprStmt(CoreCall(Lifetime, "Unkept", clause, [], new LocalRef(caughtAt), new Const(true, HType.Bool))) { Span = At(clause) })) { Span = At(clause) });
            guarded.Add(new If(new Binary(BinaryOp.Eq, new LocalRef(pending), I32(index)), new H.Block([.. handled]), null) { Span = At(clause) });
        }
        // Only catches await: the finally, if any, around them all.
        if (!awaitingFinally)
            return t.Finally is { } plain ? new H.Try(new H.Block([.. guarded]), [], Block(plain.Block)) { Span = At(t) } : new H.Block([.. guarded]);
        return LeaveAwaitingFinally(region, guarded, () => Block(t.Finally!.Block).Statements, t);
    }

    /// <summary>
    /// A finally that awaits begins (AwaitingTry, await using): its exception's and flag's locals, and its label, which the
    /// returns inside go to (Returned) until LeaveAwaitingFinally.
    /// </summary>
    (string Label, string Returning, string Thrown) EnterAwaitingFinally()
    {
        var k = _temporaries++;
        var region = ($"$finally{k}", $"$returning{k}", $"$thrown{k}");
        _locals.Add(new Local(region.Item3, new ClassType(ClassName(model.Compilation.GetTypeByMetadataName("System.Exception")!))));
        _locals.Add(new Local(region.Item2, HType.Bool));
        _awaitingFinally.Push((region.Item1, region.Item2));
        return region;
    }

    /// <summary>
    /// A finally that awaits ends: the code it guards, lowered since EnterAwaitingFinally, inside a try that catches any
    /// exception and keeps it; the label; the finally's statements, lowered now; the exception thrown again; and where a
    /// return went there, the return, or the next finally around that awaits.
    /// </summary>
    H.Block LeaveAwaitingFinally((string Label, string Returning, string Thrown) region, List<Stmt> guarded, Func<IEnumerable<Stmt>> final, SyntaxNode at)
    {
        _awaitingFinally.Pop();
        var exceptionClass = new ClassType(ClassName(model.Compilation.GetTypeByMetadataName("System.Exception")!));
        var thrown = new LocalRef(region.Thrown) { Span = At(at) };
        var any = $"$any{_temporaries++}";
        _locals.Add(new Local(any, exceptionClass));
        var keepAny = H.Block.Of(
            Catching(any, any, exceptionClass, at),
            new Assign(thrown, CoreCall(Lifetime, "Keep", at, [exceptionClass], new LocalRef(any))) { Span = At(at) },
            new ExprStmt(CoreCall(Lifetime, "Released", at, [], new LocalRef(any))) { Span = At(at) });
        var block = new List<Stmt>
        {
            new Assign(thrown, new Const(null, HType.Null)) { Span = At(at) },
            new Assign(new LocalRef(region.Returning), new Const(false, HType.Bool)) { Span = At(at) },
            new H.Try(new H.Block([.. guarded]), [new Catch(exceptionClass.Name, any, Accepting(any, null, at), keepAny)], null) { Span = At(at) },
            new Label(region.Label) { Span = At(at) },
        };
        block.AddRange(final());
        block.Add(new If(new Binary(BinaryOp.Ne, thrown, new Const(null, HType.Null)), H.Block.Of(
            new ExprStmt(CoreCall(Lifetime, "Unkept", at, [], thrown, new Const(false, HType.Bool))) { Span = At(at) },
            new H.Throw(Thrown(thrown, at)) { Span = At(at) }), null) { Span = At(at) });
        block.Add(new If(new LocalRef(region.Returning), new H.Block([.. Returned(at)]), null) { Span = At(at) });
        return new H.Block([.. block]);
    }

    /// <summary>
    /// await using's disposal of a resource (TO-DO "Async and Await II"): its DisposeAsync awaited, where it is not null
    /// (a struct's always), as the statement's await info says; null where the type has no DisposeAsync.
    /// </summary>
    List<Stmt>? AwaitedDisposal(ITypeSymbol type, Expr resource, AwaitExpressionInfo awaiting, SyntaxNode at)
    {
        var asyncDisposable = model.Compilation.GetTypeByMetadataName("System.IAsyncDisposable");
        var disposeAsync = asyncDisposable?.GetMembers("DisposeAsync").OfType<IMethodSymbol>().FirstOrDefault();
        IMethodSymbol? method;
        Expr call;
        if (disposeAsync is not null && type is INamedTypeSymbol { TypeKind: TypeKind.Interface } typed
            && (SymbolEqualityComparer.Default.Equals(typed, asyncDisposable) || typed.AllInterfaces.Contains(asyncDisposable!, SymbolEqualityComparer.Default)))
        {
            // Through the interface's table, or its base's.
            method = disposeAsync;
            call = SymbolEqualityComparer.Default.Equals(typed, asyncDisposable) ? new VirtualCall(CSharpFrontend.NameOf(disposeAsync), [resource]) { Span = At(at) }
                : MemberSlotCall(typed, disposeAsync, resource, at);
        }
        else
        {
            method = (disposeAsync is null ? null : type.FindImplementationForInterfaceMember(disposeAsync) as IMethodSymbol)
                ?? type.GetMembers("DisposeAsync").OfType<IMethodSymbol>().FirstOrDefault(m => !m.IsStatic && m.Parameters.IsEmpty);
            if (method is null) return null;
            call = CallOn(method, resource, false, [], at);
        }
        var awaited = AwaitStatements(awaiting, call, method.ReturnType, at, out _);
        return type.IsValueType ? awaited
            : [new If(new Binary(BinaryOp.Ne, new H.Convert(resource, HType.Object), new Const(null, HType.Null)), new H.Block([.. awaited]), null) { Span = At(at) }];
    }

    /// <summary>The break, continue and goto statements in some code (a try and its catches, an await using's scope) that would leave a statement.</summary>
    static IEnumerable<StatementSyntax> JumpsOut(IEnumerable<SyntaxNode> code, SyntaxNode within) =>
        code.SelectMany(b => b.DescendantNodesAndSelf(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)))
            .OfType<StatementSyntax>()
            .Where(s => s is GotoStatementSyntax || s is BreakStatementSyntax or ContinueStatementSyntax && !TargetInside(s, within));

    /// <summary>Whether a break's or continue's loop (or a break's switch) is inside a statement.</summary>
    static bool TargetInside(StatementSyntax jump, SyntaxNode within)
    {
        // `within` itself counts: a break in an await foreach's body leaves its loop, not the statement.
        for (var n = jump.Parent; n is not null; n = n.Parent)
        {
            if (n is WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax or CommonForEachStatementSyntax || jump is BreakStatementSyntax && n is SwitchStatementSyntax)
                return true;
            if (n == within) break;
        }
        return false;
    }

    /// <summary>The expressions a statement evaluates itself, not in the statements it holds.</summary>
    static IEnumerable<ExpressionSyntax> OwnExpressions(StatementSyntax s) => s switch
    {
        ExpressionStatementSyntax e => [e.Expression],
        LocalDeclarationStatementSyntax d => d.Declaration.Variables.Select(v => v.Initializer?.Value).OfType<ExpressionSyntax>(),
        ReturnStatementSyntax { Expression: { } returned } => [returned],
        ThrowStatementSyntax { Expression: { } thrown } => [thrown],
        IfStatementSyntax i => [i.Condition],
        WhileStatementSyntax w => [w.Condition],
        DoStatementSyntax d => [d.Condition],
        ForStatementSyntax f => [.. f.Declaration?.Variables.Select(v => v.Initializer?.Value).OfType<ExpressionSyntax>() ?? [], .. f.Initializers,
            .. f.Condition is { } condition ? [condition] : Array.Empty<ExpressionSyntax>(), .. f.Incrementors],
        CommonForEachStatementSyntax each => [each.Expression],
        SwitchStatementSyntax sw => [sw.Expression],
        UsingStatementSyntax u => [.. u.Declaration?.Variables.Select(v => v.Initializer?.Value).OfType<ExpressionSyntax>() ?? [],
            .. u.Expression is { } resource ? [resource] : Array.Empty<ExpressionSyntax>()],
        LockStatementSyntax l => [l.Expression],
        // An async iterator's yield return whose value awaits (TO-DO "Native C#: Operands Evaluated Before an Await Stay Evaluated Before It").
        YieldStatementSyntax { Expression: { } yielded } => [yielded],
        _ => [],
    };

    /// <summary>Whether a statement of an async method awaits in its own expressions and has not been spilled yet.</summary>
    bool Awaits(StatementSyntax s) => _iterator is { Async: true } && !_awaitsSpilled.Contains(s) && OwnExpressions(s).Any(HasAwait);

    /// <summary>A statement that awaits in its own expressions: its awaits spilled before it, then the statement as any is.</summary>
    IEnumerable<Stmt> Awaiting(StatementSyntax s)
    {
        switch (s)
        {
            case ForStatementSyntax or DoStatementSyntax:
                return AwaitingLoop(s);
            case LocalDeclarationStatementSyntax d when d.Declaration.Variables.Skip(1).Any(v => v.Initializer is { } later && HasAwait(later)):
                return [Fail<Stmt>(s, "an await in a declaration's later variable", H.Block.Of())];
            case WhileStatementSyntax w:
            {
                // while (c) S, where c awaits: while (true) { c's awaits; if (!c) break; S }, so that c is tested each time;
                // c's temporaries let go of once it is tested, either way.
                var test = new List<Stmt>();
                var spilling = BeginSpill();
                Spill(test, w.Condition);
                var spilled = EndSpill(spilling);
                _awaitsSpilled.Add(s);
                return [new While(new Const(true, HType.Bool), new H.Block([.. test,
                    new If(new Unary(UnaryOp.Not, Expr(w.Condition)) { Span = At(w.Condition) }, new H.Block([.. Released(spilled, w), new Break { Span = At(w) }]), null) { Span = At(w) },
                    .. Released(spilled, w),
                    .. Statement(w.Statement)])) { Span = At(w) }];
            }
            default:
                return AsyncStatement(s);
        }
    }

    /// <summary>
    /// A for or do loop whose own expressions await (TO-DO "Async and Await II"): its declaration and initializers, then
    /// <c>first = true; while (true) { if (!first) { step; [a do loop's test] } first = false; [a for loop's test] body }</c>,
    /// each test <c>c's awaits; if (!c) break;</c>, so that a continue in the body runs the step and the test, as C#'s does.
    /// </summary>
    IEnumerable<Stmt> AwaitingLoop(StatementSyntax s)
    {
        var statements = new List<Stmt>(Entered(s));
        var first = new LocalRef($"$first{_temporaries++}") { Span = At(s) };
        _locals.Add(new Local(first.Name, HType.Bool));
        List<Stmt> Test(ExpressionSyntax condition)
        {
            var test = new List<Stmt>();
            var spilling = BeginSpill();
            Spill(test, condition);
            var spilled = EndSpill(spilling);
            test.Add(new If(new Unary(UnaryOp.Not, Expr(condition)) { Span = At(condition) }, new H.Block([.. Released(spilled, condition), new Break { Span = At(condition) }]), null) { Span = At(condition) });
            test.AddRange(Released(spilled, condition));
            return test;
        }
        var again = new List<Stmt>();
        var before = new List<Stmt>();
        if (s is ForStatementSyntax f)
        {
            if (f.Declaration is { } declaration)
            {
                var spilling = BeginSpill();
                foreach (var v in declaration.Variables) if (v.Initializer is { } initial) Spill(statements, initial.Value);
                var spilled = EndSpill(spilling);
                statements.AddRange(Declaration(declaration));
                statements.AddRange(Released(spilled, declaration));
            }
            foreach (var initializer in f.Initializers) statements.AddRange(ExpressionAwaiting(initializer));
            foreach (var step in f.Incrementors) again.AddRange(ExpressionAwaiting(step));
            if (f.Condition is { } condition) before.AddRange(Test(condition));
        }
        else again.AddRange(Test(((DoStatementSyntax)s).Condition));
        _awaitsSpilled.Add(s);
        var body = s is ForStatementSyntax loop ? loop.Statement : ((DoStatementSyntax)s).Statement;
        statements.Add(new Assign(first, new Const(true, HType.Bool)) { Span = At(s) });
        statements.Add(new While(new Const(true, HType.Bool), new H.Block([
            new If(new Unary(UnaryOp.Not, first) { Span = At(s) }, new H.Block([.. again]), null) { Span = At(s) },
            new Assign(first, new Const(false, HType.Bool)) { Span = At(s) },
            .. before,
            .. Statement(body)])) { Span = At(s) });
        return [new H.Block([.. statements])];
    }

    /// <summary>
    /// An expression evaluated for its effect in an async method: its awaits spilled first; one that is an await, its
    /// statements alone; its spilled temporaries let go of after it.
    /// </summary>
    List<Stmt> ExpressionAwaiting(ExpressionSyntax expression)
    {
        var pre = new List<Stmt>();
        var spilling = BeginSpill();
        if (Unparenthesized(expression) is AwaitExpressionSyntax alone)
        {
            Spill(pre, alone.Expression);
            pre.AddRange(AwaitStatements(alone, out _));
            pre.AddRange(Released(EndSpill(spilling), expression));
            return pre;
        }
        Spill(pre, expression);
        var spilled = EndSpill(spilling);
        pre.Add(ExpressionStatement(expression));
        pre.AddRange(Released(spilled, expression));
        return pre;
    }

    /// <summary>
    /// A statement with its awaits spilled first; an expression statement that is one await, its statements alone. Its
    /// spilled temporaries are let go of after it, or where it is an if, as either branch begins; a return or a throw ends
    /// MoveNext's run or goes to a catch, which let go of them.
    /// </summary>
    IEnumerable<Stmt> AsyncStatement(StatementSyntax s)
    {
        var pre = new List<Stmt>();
        var spilling = BeginSpill();
        if (s is ExpressionStatementSyntax { Expression: var expression } && Unparenthesized(expression) is AwaitExpressionSyntax alone)
        {
            Spill(pre, alone.Expression);
            pre.AddRange(AwaitStatements(alone, out _));
            pre.AddRange(Released(EndSpill(spilling), s));
            return pre;
        }
        foreach (var own in OwnExpressions(s)) Spill(pre, own);
        var spilled = EndSpill(spilling);
        _awaitsSpilled.Add(s);
        var lowered = Statement(s).ToList();
        if (s is ReturnStatementSyntax or ThrowStatementSyntax || Released(spilled, s) is not { Count: > 0 } released) return [.. pre, .. lowered];
        if (s is IfStatementSyntax && lowered is [.., If branching])
            return [.. pre, .. lowered.Take(lowered.Count - 1), branching with
            {
                Then = new H.Block([.. released, .. branching.Then.Statements]) { Span = branching.Then.Span },
                Else = new H.Block([.. Released(spilled, s), .. branching.Else?.Statements ?? []]) { Span = branching.Else?.Span ?? branching.Span },
            }];
        return [.. pre, .. lowered, .. released];
    }

    /// <summary>
    /// The statements that evaluate an expression's awaits in C#'s order: each await's operand, then the await, its result
    /// in a temporary; before an operand that awaits, its siblings evaluated before it into temporaries (Stabilize); for
    /// &amp;&amp;, || and ?:, the operand that awaits only where C# evaluates it. The expression then reads them (_spilled).
    /// </summary>
    void Spill(List<Stmt> pre, ExpressionSyntax e)
    {
        if (!HasAwait(e)) return;
        switch (e)
        {
            case AwaitExpressionSyntax a:
            {
                Spill(pre, a.Expression);
                pre.AddRange(AwaitStatements(a, out var result));
                _spilled![a] = result ?? new Const(0, HType.I32);
                return;
            }
            case ParenthesizedExpressionSyntax p:
                Spill(pre, p.Expression);
                return;
            case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalAndExpression or (int)SyntaxKind.LogicalOrExpression } logical when HasAwait(logical.Right):
            {
                // a && b: a's value; b and its awaits only where it is true (|| where it is false).
                Spill(pre, logical.Left);
                var held = new LocalRef(SpillTemporary(model.Compilation.GetSpecialType(SpecialType.System_Boolean), e)) { Span = At(e) };
                pre.Add(new Assign(held, Expr(logical.Left)) { Span = At(e) });
                var right = new List<Stmt>();
                Spill(right, logical.Right);
                right.Add(new Assign(held, Expr(logical.Right)) { Span = At(e) });
                Expr test = logical.IsKind(SyntaxKind.LogicalAndExpression) ? held : new Unary(UnaryOp.Not, held) { Span = At(e) };
                pre.Add(new If(test, new H.Block([.. right]), null) { Span = At(e) });
                _spilled![e] = held;
                return;
            }
            case ConditionalExpressionSyntax conditional when HasAwait(conditional.WhenTrue) || HasAwait(conditional.WhenFalse):
            {
                Spill(pre, conditional.Condition);
                var type = model.GetTypeInfo(e).Type;
                if (type is null) { Fail<object?>(e, "an await in a ?: without a type", null); return; }
                var held = new LocalRef(SpillTemporary(type, e)) { Span = At(e) };
                List<Stmt> Branch(ExpressionSyntax branch)
                {
                    var statements = new List<Stmt>();
                    Spill(statements, branch);
                    statements.Add(new Assign(held, Expr(branch)) { Span = At(branch) });
                    return statements;
                }
                pre.Add(new If(Expr(conditional.Condition), new H.Block([.. Branch(conditional.WhenTrue)]), new H.Block([.. Branch(conditional.WhenFalse)])) { Span = At(e) });
                _spilled![e] = held;
                return;
            }
            case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression } coalesce when HasAwait(coalesce.Right):
            {
                // a ?? b (TO-DO "Async and Await II"): a held; b and its awaits only where it is null, b's value held, which the
                // ?? then reads only there.
                Spill(pre, coalesce.Left);
                Stabilize(pre, coalesce.Left);
                var right = new List<Stmt>();
                Spill(right, coalesce.Right);
                Stabilize(right, coalesce.Right);
                pre.Add(new If(IsNull(coalesce.Left), new H.Block([.. right]), null) { Span = At(e) });
                return;
            }
            case ConditionalAccessExpressionSyntax access when HasAwait(access.WhenNotNull):
            {
                // a?.M(await x): a held; what follows ?. and its awaits only where it is not null, as the access then evaluates it,
                // on a (a T?'s value), as ConditionalAccess does, so that a chain's .b held before the await reads it.
                Spill(pre, access.Expression);
                Stabilize(pre, access.Expression);
                var notNull = new List<Stmt>();
                var receiver = Unconverted(access.Expression);
                if (NullableOf(model.GetTypeInfo(access.Expression).Type) is not null) receiver = new ValueOf(receiver, false) { Span = At(access) };
                _receivers.Push(receiver);
                try { Spill(notNull, access.WhenNotNull); }
                finally { _receivers.Pop(); }
                pre.Add(new If(new Unary(UnaryOp.Not, IsNull(access.Expression)) { Span = At(e) }, new H.Block([.. notNull]), null) { Span = At(e) });
                return;
            }
            case AssignmentExpressionSyntax compound when CompoundOperator(compound.Kind()) is not null && HasAwait(compound.Right)
                && model.GetSymbolInfo(compound.Left).Symbol is not IEventSymbol && !ReturnsReference(compound.Left):
            {
                // x op= y where y awaits: x's place held, and its value read before the await, as C# reads it; the assignment
                // computes with that value (Compute, _spilledReads) and stores into the place.
                Spill(pre, compound.Left);
                Stabilize(pre, compound.Left);
                var current = new LocalRef(SpillTemporary(model.GetTypeInfo(compound.Left).Type, compound.Left)) { Span = At(compound.Left) };
                pre.Add(new Assign(current, Expr(compound.Left)) { Span = At(compound.Left) });
                _spilledReads![compound.Left] = current;
                Spill(pre, compound.Right);
                return;
            }
            case AssignmentExpressionSyntax coalescing when coalescing.IsKind(SyntaxKind.CoalesceAssignmentExpression) && HasAwait(coalescing.Right):
            {
                // a ??= b where b awaits: a's place held and its value read; b, its awaits and the store only where that value
                // is null, as C# evaluates them; the value after is the statement's or the expression's (_spilled), whose own
                // lowering stores nothing more (ExpressionStatement).
                Spill(pre, coalescing.Left);
                Stabilize(pre, coalescing.Left);
                var leftType = model.GetTypeInfo(coalescing.Left).Type;
                var current = new LocalRef(SpillTemporary(leftType, coalescing.Left)) { Span = At(coalescing.Left) };
                pre.Add(new Assign(current, Expr(coalescing.Left)) { Span = At(coalescing.Left) });
                var nullable = NullableOf(leftType) is not null;
                var stored = new List<Stmt>();
                Spill(stored, coalescing.Right);
                var rightType = model.GetTypeInfo(coalescing.Right).ConvertedType ?? model.GetTypeInfo(coalescing.Right).Type;
                stored.Add(new Assign(current, nullable && NullableOf(rightType) is null ? new MakeNullable(Expr(coalescing.Right)) { Span = At(coalescing.Right) }
                    : Expr(coalescing.Right)) { Span = At(coalescing) });
                stored.Add(Store(coalescing.Left, current, coalescing));
                Expr missing = nullable ? new Unary(UnaryOp.Not, new HasValue(current) { Span = At(coalescing) }) { Span = At(coalescing) }
                    : new Binary(BinaryOp.Eq, NullComparable(current, leftType!), new Const(null, HType.Null)) { Span = At(coalescing) };
                pre.Add(new If(missing, new H.Block([.. stored]), null) { Span = At(coalescing) });
                _spilled![coalescing] = nullable && NullableOf(model.GetTypeInfo(coalescing).Type) is null ? new ValueOf(current, false) { Span = At(coalescing) } : current;
                return;
            }
            case BaseObjectCreationExpressionSyntax { Initializer: { } initializer } creation when HasAwait(initializer):
            {
                // new C(...) { ... } whose initializer awaits: the arguments held, then the object made and its members set
                // in order, each member's awaits before its store, as C# makes the object before the awaits
                // (ObjectInitializer, _initializingInto); the expression then reads the object (_spilled).
                if (creation.ArgumentList is { } arguments)
                    foreach (var argument in arguments.Arguments)
                    {
                        Spill(pre, argument.Expression);
                        Stabilize(pre, argument.Expression);
                    }
                var outer = _initializingInto;
                _initializingInto = pre;
                var made = Unconverted(creation);
                _initializingInto = outer;
                _spilled![creation] = made;
                return;
            }
        }
        SpillOperands(pre, [.. ValueChildren(e)]);
    }

    /// <summary>
    /// An expression's operands that C# evaluates in order: each before the last that awaits spilled, then held (Stabilize),
    /// since the await may change what it reads; the last that awaits spilled.
    /// </summary>
    void SpillOperands(List<Stmt> pre, List<ExpressionSyntax> operands)
    {
        var last = operands.FindLastIndex(HasAwait);
        for (int i = 0; i < last; i++)
        {
            Spill(pre, operands[i]);
            Stabilize(pre, operands[i]);
        }
        if (last >= 0) Spill(pre, operands[last]);
    }

    /// <summary>Whether an operand held by Stabilize is null: a reference that is, or a T? without a value.</summary>
    Expr IsNull(ExpressionSyntax held)
    {
        var type = model.GetTypeInfo(held).Type;
        var value = Unconverted(held);
        return NullableOf(type) is not null ? new Unary(UnaryOp.Not, new HasValue(value) { Span = At(held) }) { Span = At(held) }
            : new Binary(BinaryOp.Eq, NullComparable(value, type!), new Const(null, HType.Null)) { Span = At(held) };
    }

    /// <summary>The expressions an expression evaluates, in C#'s order: its operands, a call's receiver and arguments, an initializer's values.</summary>
    static IEnumerable<ExpressionSyntax> ValueChildren(ExpressionSyntax e)
    {
        switch (e)
        {
            case MemberAccessExpressionSyntax member:
                yield return member.Expression;
                yield break;
            case AnonymousFunctionExpressionSyntax:
                yield break;
            // A collection expression's elements and spreads, in order (TO-DO "Native C#: Operands Evaluated Before an Await Stay Evaluated Before It").
            case CollectionExpressionSyntax collection:
                foreach (var element in collection.Elements)
                    if (element is ExpressionElementSyntax { Expression: var item }) yield return item;
                    else if (element is SpreadElementSyntax { Expression: var spread }) yield return spread;
                yield break;
        }
        foreach (var node in e.ChildNodes())
            switch (node)
            {
                case TypeSyntax when e is CastExpressionSyntax or ObjectCreationExpressionSyntax or ArrayCreationExpressionSyntax or DefaultExpressionSyntax
                    or TypeOfExpressionSyntax or SizeOfExpressionSyntax or IsPatternExpressionSyntax:
                    break;
                case InitializerExpressionSyntax initializer:
                    foreach (var item in initializer.Expressions)
                        yield return item is AssignmentExpressionSyntax { Left: IdentifierNameSyntax } assigned ? assigned.Right : item;
                    break;
                case ExpressionSyntax x:
                    yield return x;
                    break;
                case BaseArgumentListSyntax arguments:
                    foreach (var argument in arguments.Arguments) yield return argument.Expression;
                    break;
                case ArgumentSyntax argument:
                    yield return argument.Expression;
                    break;
                case InterpolationSyntax interpolation:
                    yield return interpolation.Expression;
                    break;
                case ArrayRankSpecifierSyntax rank:
                    foreach (var size in rank.Sizes) yield return size;
                    break;
            }
    }

    /// <summary>
    /// An operand evaluated before an await, held (TO-DO "Native C#: Operands Evaluated Before an Await Stay Evaluated
    /// Before It"): its value in a temporary, whatever it is (a call's, an operator's or a conversion's result, user-defined
    /// or not, an increment's or an assignment's, an object or an array made, a field's, an element's or a property's
    /// value), as C# evaluates it before the await; a place (a variable passed by reference or assigned, a struct variable
    /// whose member is called) keeps being the place, its own operands held; a method group, its receiver held; a value the
    /// await cannot change (Unchanging), a type, or a value already held (an await's result) needs nothing.
    /// </summary>
    void Stabilize(List<Stmt> pre, ExpressionSyntax e)
    {
        if (e is ParenthesizedExpressionSyntax p) { Stabilize(pre, p.Expression); return; }
        if (_spilled!.TryGetValue(e, out var already) && already is LocalRef { Name: var heldName } && _iterator!.Spilled.Contains(heldName)) return;
        if (Unchanging(e)) return;
        var symbol = model.GetSymbolInfo(e).Symbol;
        if (symbol is ITypeSymbol or INamespaceSymbol) return;
        if (symbol is IMethodSymbol && e is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax or MemberBindingExpressionSyntax)
        {
            if (e is MemberAccessExpressionSyntax receiverOfMethod) Stabilize(pre, receiverOfMethod.Expression);
            return;
        }
        var place = e.Parent is ArgumentSyntax { RefKindKeyword.RawKind: not 0 } || e.Parent is AssignmentExpressionSyntax assignment && assignment.Left == e
            || model.GetTypeInfo(e).Type is { IsValueType: true } && e.Parent is MemberAccessExpressionSyntax
                && (symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol || e is ElementAccessExpressionSyntax && symbol is null);
        if (place)
        {
            switch (e)
            {
                case MemberAccessExpressionSyntax member:
                    Stabilize(pre, member.Expression);
                    break;
                case ElementAccessExpressionSyntax element:
                    Stabilize(pre, element.Expression);
                    foreach (var index in element.ArgumentList.Arguments) Stabilize(pre, index.Expression);
                    break;
            }
            return;
        }
        if (symbol is ILocalSymbol { IsRef: true } or IParameterSymbol { RefKind: not RefKind.None }) return;
        if (model.GetTypeInfo(e).Type is not { IsRefLikeType: false, SpecialType: not SpecialType.System_Void } type) return;
        var held = new LocalRef(SpillTemporary(type, e)) { Span = At(e) };
        pre.Add(new Assign(held, Unconverted(e)) { Span = At(e) });
        _spilled![e] = held;
    }

    /// <summary>
    /// Whether an operand's value cannot change between its evaluation and an await's end, so that it needs no holding: a
    /// constant, `this`, `base`, a lambda, default, typeof or sizeof; a local or a parameter of the async method that
    /// nothing writes (NeverWritten); a const or static readonly field, or a readonly field of `this` or of an object that
    /// cannot change.
    /// </summary>
    bool Unchanging(ExpressionSyntax e)
    {
        if (e is LiteralExpressionSyntax or ThisExpressionSyntax or BaseExpressionSyntax or AnonymousFunctionExpressionSyntax or DefaultExpressionSyntax
            or TypeOfExpressionSyntax or SizeOfExpressionSyntax || model.GetConstantValue(e).HasValue) return true;
        if (e is ParenthesizedExpressionSyntax p) return Unchanging(p.Expression);
        return model.GetSymbolInfo(e).Symbol switch
        {
            ILocalSymbol { IsRef: false } local when e is IdentifierNameSyntax => NeverWritten(local, local.Type),
            IParameterSymbol { RefKind: RefKind.None } parameter when e is IdentifierNameSyntax => NeverWritten(parameter, parameter.Type),
            IFieldSymbol { IsConst: true } or IFieldSymbol { IsReadOnly: true, IsStatic: true } => true,
            IFieldSymbol { IsReadOnly: true } readOnly => e is IdentifierNameSyntax ? readOnly.ContainingType.IsReferenceType
                : e is MemberAccessExpressionSyntax { Expression: var owner } && Unchanging(owner),
            _ => false,
        };
    }

    /// <summary>
    /// Whether nothing writes a local or a parameter of the async method being lowered, there or in its lambdas and local
    /// functions: not an assignment after its declaration, an increment, a ref or out argument, a ref or an address taken
    /// of it, nor a deconstruction into it (Written); and only an assignment can change a value of its type (a reference,
    /// a number, an enum, a readonly struct, their nullables), where a struct's member could change a variable. A
    /// variable of an enclosing method, which another may write, is never so.
    /// </summary>
    bool NeverWritten(ISymbol variable, ITypeSymbol type)
    {
        if (_neverWritten.TryGetValue(variable, out var known)) return known;
        var body = _iterator?.Body;
        var own = body is not null && variable switch
        {
            IParameterSymbol parameter => SymbolEqualityComparer.Default.Equals(parameter.ContainingSymbol, _iterator!.Function),
            _ => variable.DeclaringSyntaxReferences.Any(r => r.SyntaxTree == body.SyntaxTree && body.Span.Contains(r.Span)),
        };
        var result = own && ChangedOnlyByAssignment(type) && !body!.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Any(n => n.Identifier.ValueText == variable.Name && Written(n) && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(n).Symbol, variable));
        _neverWritten[variable] = result;
        return result;
    }

    /// <summary>Whether only an assignment changes a variable of a type: a reference, a number, an enum, a pointer, a readonly struct, or their nullable.</summary>
    static bool ChangedOnlyByAssignment(ITypeSymbol type) =>
        type.IsReferenceType || type.TypeKind is TypeKind.Enum or TypeKind.Pointer
        || type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_SByte or SpecialType.System_Byte
            or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64
            or SpecialType.System_UInt64 or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal or SpecialType.System_IntPtr
            or SpecialType.System_UIntPtr
        || type is INamedTypeSymbol { IsValueType: true, IsReadOnly: true }
        || type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var value] } && ChangedOnlyByAssignment(value);

    /// <summary>
    /// Whether a name is written where it stands: the target of an assignment of any kind (also inside a deconstruction's
    /// tuple or a foreach's), an increment or a decrement, a ref or out argument, a ref taken of it, or its address.
    /// </summary>
    static bool Written(IdentifierNameSyntax name)
    {
        SyntaxNode node = name;
        while (true)
        {
            switch (node.Parent)
            {
                case ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression }:
                    node = node.Parent;
                    continue;
                case ArgumentSyntax { Parent: TupleExpressionSyntax tuple }:
                    node = tuple;
                    continue;
                case AssignmentExpressionSyntax assignment:
                    return assignment.Left == node;
                case ForEachVariableStatementSyntax each:
                    return each.Variable == node;
                case PrefixUnaryExpressionSyntax unary:
                    return unary.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.AddressOfExpression;
                case PostfixUnaryExpressionSyntax unary:
                    return unary.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression;
                case ArgumentSyntax argument:
                    return argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword;
                case RefExpressionSyntax:
                    return true;
                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// An await's statements: the awaiter in a field of its own, and where it has not completed, the suspension (the marker
    /// that ResumableBlock makes it, with the awaiter's OnCompleted given Step's delegate); then GetResult, into a temporary
    /// where it gives a value, which <paramref name="result"/> reads.
    /// </summary>
    List<Stmt> AwaitStatements(AwaitExpressionSyntax a, out Expr? result) =>
        AwaitStatements(model.GetAwaitExpressionInfo(a), Expr(a.Expression), model.GetTypeInfo(a.Expression).Type, a, out result);

    /// <summary>An await of a lowered awaitable, by the await info Roslyn gives its syntax (an await expression's, await using's).</summary>
    List<Stmt> AwaitStatements(AwaitExpressionInfo awaiting, Expr awaitable, ITypeSymbol? awaitableType, SyntaxNode a, out Expr? result)
    {
        var info = _iterator!;
        result = null;
        if (awaiting.IsDynamic || awaiting.GetAwaiterMethod is not { } getAwaiter || awaiting.IsCompletedProperty?.GetMethod is not { } isCompleted || awaiting.GetResultMethod is not { } getResult)
            return [Fail<Stmt>(a, "this await", H.Block.Of())];
        var awaiterType = getAwaiter.ReturnType;
        var onCompleted = awaiterType.GetMembers("UnsafeOnCompleted").Concat(awaiterType.GetMembers("OnCompleted")).OfType<IMethodSymbol>()
            .FirstOrDefault(method => method.Parameters.Length == 1 && !method.IsStatic);
        if (onCompleted is null) return [Fail<Stmt>(a, $"an awaiter without OnCompleted, '{awaiterType.ToDisplayString()}'", H.Block.Of())];
        var k = ++info.Yields;
        var field = $"$awaiter{k}";
        info.Awaiters.Add((field, Type(awaiterType, a)));
        // What the statement being spilled holds so far, which it reads after this await (SpillTemporary).
        info.HeldAcross[k] = info.Spilling is { } spilling ? [.. spilling.Select(l => l.Name)] : [];
        var self = new ParamRef(This) { Span = At(a) };
        Expr Awaiter() => new FieldRef(self, info.Name, field) { Span = At(a) };
        var statements = new List<Stmt>();
        Local? awaitableHeld = null;
        // A struct awaitable (Task.Yield's, ConfigureAwait's, a ValueTask) is held in a temporary: its GetAwaiter takes it by
        // reference. Its awaiter holds what it holds, so it is let go of once the awaiter is made, and no suspension saves it.
        if (!getAwaiter.IsStatic && awaitableType is { IsValueType: true })
        {
            var name = Temporary(awaitableType, a);
            awaitableHeld = _locals[^1];
            info.Spilled.Add(name);
            statements.Add(new Assign(new LocalRef(name) { Span = At(a) }, awaitable) { Span = At(a) });
            awaitable = new LocalRef(name) { Span = At(a) };
        }
        statements.Add(new Assign(Awaiter(), CallOn(getAwaiter, awaitable, false, [], a)) { Span = At(a) });
        if (awaitableHeld is not null && MayHoldCounted(awaitableHeld.Type))
            statements.Add(new Assign(new LocalRef(awaitableHeld.Name) { Span = At(a) }, new Default(awaitableHeld.Type) { Span = At(a) }) { Span = At(a) });
        statements.Add(new If(new Unary(UnaryOp.Not, CallOn(isCompleted, Awaiter(), false, [], a)) { Span = At(a) }, H.Block.Of(new H.Label($"{AwaitMarker}{k}") { Span = At(a) }), null) { Span = At(a) });
        info.Suspensions[k] = new ExprStmt(CallOn(onCompleted, Awaiter(), false, [new FieldRef(self, info.Name, ContinueField) { Span = At(a) }], a)) { Span = At(a) };
        var got = CallOn(getResult, Awaiter(), false, [], a);
        if (getResult.ReturnsVoid) statements.Add(new ExprStmt(got) { Span = At(a) });
        else
        {
            var held = new LocalRef(SpillTemporary(getResult.ReturnType, a)) { Span = At(a) };
            statements.Add(new Assign(held, got) { Span = At(a) });
            result = held;
        }
        // The awaiter let go of: what it holds (a task) is not kept by the object.
        statements.Add(new Assign(Awaiter(), new Default(Type(awaiterType, a)) { Span = At(a) }) { Span = At(a) });
        return statements;
    }
}
