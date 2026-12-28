// The lowering's lambdas and closures (Lowering.cs): captures, scopes, closures' frames and allocation, and `this`.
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
    /// <summary>The closure a local function that takes one takes, where it is called or made: the closure around its declaration; null for another.</summary>
    Expr? TakenClosure(IMethodSymbol definition, SyntaxNode at) =>
        definition.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is LocalFunctionStatementSyntax declaration && _takesClosure.Contains(declaration)
            && ClosureAt(declaration.Parent!) is { } around ? ClosureExpr(around, at) : null;

    /// <summary>
    /// A lambda as a delegate: lifted to a function of its own beside its method (`Lift`'s rules), named by its method
    /// and its position. One that captures variables of its method is a static function that takes a closure of the
    /// method first (TakenClosure), the delegate's target (Closure), and reaches them, and `this`, through it; another is an
    /// instance function bound to this when it uses this, else a static one. A lambda that captures what is not in a closure
    /// (inside another lambda or a local function, or declared in a loop) is refused. An async one's function makes its
    /// state machine's object (Async; TO-DO "Async and Await II").
    /// </summary>
    Expr Lambda(AnonymousFunctionExpressionSyntax lambda, ITypeSymbol delegateType)
    {
        if (model.GetSymbolInfo(lambda).Symbol is not IMethodSymbol function)
            return Fail<Expr>(lambda, "this lambda", new Const(null, HType.Null));
        var (captured, usesThis) = FunctionCaptures(lambda);
        var closed = _takesClosure.Contains(lambda);
        var around = closed ? TakenClosure(lambda, captured) : null;
        if (captured.Any(s => !_closureOf.ContainsKey(s)) || closed && around is null)
            return Fail<Expr>(lambda, "a lambda that captures variables", new Const(null, HType.Null));
        var outer = OutermostOf(function);
        var receiver = !outer.IsStatic && usesThis;
        if (receiver && IsProgramStruct(outer.ContainingType)) return Fail<Expr>(lambda, "a lambda that uses this in a struct", new Const(null, HType.Null));
        var name = $"{CSharpFrontend.NameOf(outer)}.lambda@{lambda.SpanStart}";
        var lifted = Lifted(lambda, around);
        if (lifted.LambdaFunction(lambda, function, receiver && !closed, name) is { } f) LiftedFunctions.Add(f);
        else _failed = true;
        LiftedFunctions.AddRange(lifted.LiftedFunctions);
        // An async lambda's class (TO-DO "Async and Await II").
        IteratorClasses.AddRange(lifted.IteratorClasses);
        var target = closed ? ClosureFrom(ClosureAt(lambda.Parent!), around!, lambda) : receiver ? ThisRef(lambda) : null;
        return new MakeDelegate(name, target, Type(delegateType, lambda))
            { Span = At(lambda), TypeArguments = [.. TypeArgumentsOf(outer.ContainingType, lambda), .. EnclosingTypeParameters(function).Select(p => (HType)new TypeParameterType(p.Name))] };
    }

    /// <summary>
    /// The closure a capturing lambda takes, its delegate's target: of the closures around it, from the innermost out, the
    /// first it needs, as C# puts a lambda in the closure of the innermost scope whose variables it captures, so that its
    /// delegates made in a scope inside that one (a loop's body with a closure of its own) have one target and are equal (TO-DO
    /// "Native C#: Delegates Equal by Method and Target"). It needs one that holds a variable it captures, and one it must reach
    /// from its own: a closure in it holds one outside it ($outer), a function in it takes one outside it, or it calls or makes
    /// a local function outside it that takes one. The innermost where it needs none.
    /// </summary>
    ScopeClosure? TakenClosure(AnonymousFunctionExpressionSyntax lambda, List<ISymbol> captured)
    {
        var innermost = ClosureAt(lambda.Parent!);
        // One closure around it, the most common: nothing to choose.
        if (innermost?.Outer is null) return innermost;
        bool Inside(SyntaxNode node) => node == lambda || node.Ancestors().Contains(lambda);
        var needed = new HashSet<ScopeClosure>();
        foreach (var variable in captured)
            if (_closureOf.TryGetValue(variable, out var holding)) needed.Add(holding);
        foreach (var closure in _scopes.Values)
            if (!needed.Contains(innermost) && Inside(closure.Scope) && closure.Outer is { } outer && !Inside(outer.Scope)) needed.Add(outer);
        foreach (var function in _takesClosure)
            if (!needed.Contains(innermost) && function != lambda && Inside(function)
                && (function is AnonymousFunctionExpressionSyntax inner ? TakenClosure(inner, FunctionCaptures(inner).Variables) : ClosureAt(function.Parent!)) is { } taken
                && !Inside(taken.Scope))
                needed.Add(taken);
        // A local function outside it that takes a closure, called or made in it (binding its names only where there is one).
        if (!needed.Contains(innermost) && _takesClosure.Any(f => f is LocalFunctionStatementSyntax && !Inside(f)))
            foreach (var name in lambda.DescendantNodes().OfType<IdentifierNameSyntax>())
                if (model.GetSymbolInfo(name).Symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } called
                    && called.OriginalDefinition.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is LocalFunctionStatementSyntax declaration
                    && _takesClosure.Contains(declaration) && !Inside(declaration) && ClosureAt(declaration.Parent!) is { } its && !Inside(its.Scope))
                    needed.Add(its);
        for (var closure = innermost; closure is not null; closure = closure.Outer)
            if (needed.Contains(closure)) return closure;
        return innermost;
    }

    /// <summary>
    /// The variables of the methods around a lambda that it uses, directly or through the local functions it calls, in
    /// declaration order, and whether it uses `this`.
    /// </summary>
    (List<ISymbol> Captured, bool UsesThis) LambdaCaptures(AnonymousFunctionExpressionSyntax lambda, IMethodSymbol function)
    {
        var read = ReadOrWritten(lambda.Body);
        var called = lambda.DescendantNodes().OfType<InvocationExpressionSyntax>().Select(c => model.GetSymbolInfo(c).Symbol)
            .OfType<IMethodSymbol>().Where(m => m.MethodKind == MethodKind.LocalFunction).SelectMany(m => Captures(m));
        var captured = read.Concat(called).Where(s => s is ILocalSymbol or IParameterSymbol { IsThis: false } && !IsInside(s, function) && !ThroughThis(s, lambda))
            .Distinct(SymbolEqualityComparer.Default).OrderBy(s => s.Locations.FirstOrDefault()?.SourceSpan.Start ?? 0).ToList();
        // A local function with a receiver that it calls takes `this` from it (TO-DO "M6: Binder: the Platform's Stages").
        var usesThis = read.Any(s => s is IParameterSymbol { IsThis: true } || ThroughThis(s, lambda)) || lambda.DescendantNodes().Any(n => n is ThisExpressionSyntax or BaseExpressionSyntax)
            || CallsWithReceiver(lambda);
        return (captured, usesThis);
    }

    /// <summary>
    /// Whether a variable a function uses is a class's primary constructor's parameter that its members read through
    /// `this`, from the field it is captured in (Variable), outside the initializers and the base's arguments: a use of
    /// `this`, not a variable captured (TO-DO "Self-Hosting: The Gaps").
    /// </summary>
    static bool ThroughThis(ISymbol variable, SyntaxNode function) =>
        variable is IParameterSymbol { ContainingSymbol: IMethodSymbol { ContainingType: { TypeKind: TypeKind.Class, IsRecord: false } } captor }
        && IsPrimaryConstructor(captor) && !InInitializerOrBase(function);

    /// <summary>Whether a lambda or a query calls a local function that takes its method's `this` (HasReceiver).</summary>
    bool CallsWithReceiver(SyntaxNode function) => function.DescendantNodes().OfType<InvocationExpressionSyntax>()
        .Any(c => model.GetSymbolInfo(c).Symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } called && HasReceiver(called.OriginalDefinition));

    /// <summary>
    /// The closures of a member (TO-DO "M7: Closures", "M6: Closures II"). Each variable that a capturing lambda, or a
    /// local function that takes a closure, captures, at any depth, is a field of the closure of the scope it is
    /// declared in (ScopeOf): the member's, a block's, a for statement's, a foreach's iteration's, a catch clause's, a
    /// switch's, a lambda's or a local function's. A closure is a one-element array of a struct, counted, so that the
    /// functions and delegates that share it keep it alive; it is made each time its scope is entered, as C# makes one
    /// per entry of a variable's scope, and it holds the closure around it ($outer), through which a function reaches
    /// the variables of the scopes around. The member's closure holds `this` too when such a function uses it. A
    /// capturing lambda takes the closure around it first, as its delegate's target; so does a local function used as
    /// a delegate that captures, and a lambda or local function with a closure inside it that reaches outside it
    /// (ReachesOutside). The statements that make the member's closure at its start; none when nothing captures.
    /// </summary>
    ImmutableArray<Stmt> Closure(SyntaxNode member, IMethodSymbol method)
    {
        _frame = member;
        // A query expression captures as its lambdas do (TO-DO "M6: Binder: Query Expressions"). The functions in an async or
        // iterator local function are its MoveNext's, which makes their closures with the local function as its member
        // (TO-DO "Native C#: A Closure in an Async Local Function"); the local function's own captures are the member's.
        var functions = member.DescendantNodes(n => n == member || !ResumableLocal(n)).Where(n => n is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax
            && FunctionOf(n) is not null || n is QueryExpressionSyntax).ToList();
        if (functions.Count == 0) return [];
        var captures = functions.ToDictionary(f => f, FunctionCaptures);
        var takes = new HashSet<SyntaxNode>(functions.Where(f => captures[f].Variables.Count > 0
            && (f is AnonymousFunctionExpressionSyntax or QueryExpressionSyntax || f is LocalFunctionStatementSyntax local && UsedAsDelegate(local, member))));
        for (int round = 0; round < 32; round++)
        {
            BuildClosures(member, method, functions, captures, takes, final: false);
            var more = functions.Where(f => !takes.Contains(f) && ReachesOutside(f, takes)).ToList();
            if (more.Count == 0) break;
            takes.UnionWith(more);
        }
        BuildClosures(member, method, functions, captures, takes, final: true);
        _takesClosure = takes;
        return _scopes.TryGetValue(member, out var own) ? [.. Allocation(own, member)] : [];
    }

    /// <summary>The closures of the scopes whose variables the functions that take a closure capture; their structs when final.</summary>
    void BuildClosures(SyntaxNode member, IMethodSymbol method, List<SyntaxNode> functions, Dictionary<SyntaxNode, (List<ISymbol> Variables, bool UsesThis)> captures,
        HashSet<SyntaxNode> takes, bool final)
    {
        _scopes = [];
        _closureOf = new(SymbolEqualityComparer.Default);
        var placed = new Dictionary<ISymbol, SyntaxNode>(SymbolEqualityComparer.Default);
        var usesThis = false;
        foreach (var f in functions.Where(takes.Contains))
        {
            foreach (var variable in captures[f].Variables)
                if (!placed.ContainsKey(variable) && ScopeOf(variable, member) is { } scope) placed[variable] = scope;
            usesThis |= captures[f].UsesThis && !method.IsStatic;
        }
        var scopes = placed.Values.Distinct().ToList();
        if (usesThis && !scopes.Contains(member)) scopes.Add(member);
        // The outer scopes first, so that each finds the closure around it made already.
        var typeParameters = (ImmutableArray<ITypeParameterSymbol>)[.. AllTypeParameters(method.ContainingType), .. method.TypeParameters];
        int index = 0;
        foreach (var scope in scopes.OrderBy(s => s.SpanStart).ThenByDescending(s => s.Span.Length))
        {
            var suffix = scope == member ? "" : $"{++index}";
            var type = new StructType($"{CSharpFrontend.NameOf(method)}$closure{suffix}") { TypeArguments = [.. typeParameters.Select(p => (HType)new TypeParameterType(p.Name))] };
            _scopes[scope] = new ScopeClosure(scope, ClosureName + suffix, type, Around(scope)) { HasThis = scope == member && usesThis };
        }
        var names = new Dictionary<ScopeClosure, HashSet<string>>();
        foreach (var (variable, scope) in placed.OrderBy(p => p.Key.Locations.FirstOrDefault()?.SourceSpan.Start ?? 0))
        {
            var closure = _scopes[scope];
            if (!names.TryGetValue(closure, out var used)) names[closure] = used = new HashSet<string>(StringComparer.Ordinal) { ClosureOuter, ClosureThis };
            var field = variable.Name;
            for (int n = 2; !used.Add(field); n++) field = $"{variable.Name}${n}";
            closure.Fields[variable] = field;
            _closureOf[variable] = closure;
        }
        _memberClosure = _scopes.GetValueOrDefault(member);
        if (!final) return;
        foreach (var closure in _scopes.Values)
        {
            var fields = ImmutableArray.CreateBuilder<Field>();
            foreach (var (variable, field) in closure.Fields)
                fields.Add(new Field(field, Type(variable is ILocalSymbol l ? l.Type : ((IParameterSymbol)variable).Type, closure.Scope)));
            if (closure.Outer is { } around) fields.Add(new Field(ClosureOuter, new ArrayType(around.Type)));
            if (closure.HasThis) fields.Add(new Field(ClosureThis, Type(method.ContainingType, member)));
            ClosureStructs.Add(new StructDef(closure.Type.Name, fields.ToImmutable()) { Span = At(closure.Scope), TypeParameters = TypeParametersOf(typeParameters, member) });
        }
    }

    /// <summary>Whether a node is an async or iterator local function, whose MoveNext, lowered apart, makes the closures in it.</summary>
    bool ResumableLocal(SyntaxNode node) => node is LocalFunctionStatementSyntax local && FunctionOf(local) is { IsAsync: true } or { IsIterator: true };

    /// <summary>A lambda's or local function's symbol.</summary>
    IMethodSymbol? FunctionOf(SyntaxNode function) => function switch
    {
        AnonymousFunctionExpressionSyntax lambda => model.GetSymbolInfo(lambda).Symbol as IMethodSymbol,
        LocalFunctionStatementSyntax local => model.GetDeclaredSymbol(local) as IMethodSymbol,
        _ => null,
    };

    /// <summary>
    /// The variables of the functions around a lambda, local function or query that it captures, and whether it uses
    /// `this`; found once with each model while a build's program is lowered (t_closures), each caller given a list of its own.
    /// </summary>
    (List<ISymbol> Variables, bool UsesThis) FunctionCaptures(SyntaxNode function)
    {
        if (Analyses() is not { } analyses) return FindCaptures(function);
        if (!analyses.Functions.TryGetValue(function, out var captures)) analyses.Functions[function] = captures = FindCaptures(function);
        return ([.. captures.Variables], captures.UsesThis);
    }

    (List<ISymbol> Variables, bool UsesThis) FindCaptures(SyntaxNode function)
    {
        if (function is AnonymousFunctionExpressionSyntax lambda) return LambdaCaptures(lambda, FunctionOf(lambda)!);
        if (function is QueryExpressionSyntax query) return QueryCaptures(query);
        var local = (LocalFunctionStatementSyntax)function;
        // As a lambda's, a call of a local function that takes `this` uses it (TO-DO "M6: Binder: the Platform's Stages").
        var usesThis = ReadOrWritten(local.Body ?? (SyntaxNode?)local.ExpressionBody?.Expression).Any(s => s is IParameterSymbol { IsThis: true } || ThroughThis(s, local))
            || local.DescendantNodes().Any(n => n is ThisExpressionSyntax or BaseExpressionSyntax) || CallsWithReceiver(local);
        return ([.. Captures(FunctionOf(local)!)], usesThis);
    }

    /// <summary>Whether a local function is used as a value, not only called.</summary>
    bool UsedAsDelegate(LocalFunctionStatementSyntax syntax, SyntaxNode member)
    {
        var symbol = FunctionOf(syntax)!;
        return member.DescendantNodes().OfType<IdentifierNameSyntax>().Any(n => n.Identifier.ValueText == symbol.Name
            && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(n).Symbol?.OriginalDefinition, symbol)
            && !(n.Parent is InvocationExpressionSyntax call && call.Expression == n));
    }

    /// <summary>
    /// Whether a lambda or local function must take the closure around it: a closure inside it holds one outside it,
    /// or a function inside it that takes a closure takes one outside it, or it calls or makes a local function
    /// declared outside it that takes a closure outside it.
    /// </summary>
    bool ReachesOutside(SyntaxNode function, HashSet<SyntaxNode> takes)
    {
        bool Inside(SyntaxNode node) => node == function || node.Ancestors().Contains(function);
        if (_scopes.Values.Any(c => Inside(c.Scope) && c.Outer is { } outer && !Inside(outer.Scope))) return true;
        if (takes.Any(g => g != function && Inside(g) && ClosureAt(g.Parent!) is { } around && !Inside(around.Scope))) return true;
        foreach (var name in function.DescendantNodes().OfType<IdentifierNameSyntax>())
            if (model.GetSymbolInfo(name).Symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } called
                && called.OriginalDefinition.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is LocalFunctionStatementSyntax declaration
                && takes.Contains(declaration) && !Inside(declaration) && ClosureAt(declaration.Parent!) is { } its && !Inside(its.Scope))
                return true;
        return false;
    }

    /// <summary>
    /// The scope whose closure holds a captured variable: a parameter's function (the member, a lambda, a local
    /// function); a local's block (its function for the function's body), its for statement, its foreach (one per
    /// iteration, a deconstruction's variables too), its catch clause (without a filter), or its switch; one declared in
    /// a loop's statement that is not a block, that statement, entered each time round (TO-DO "Self-Hosting: Constructs the
    /// Compiler Uses"); a using's, as a local declared where its using statement or declaration is, the resource acquired into
    /// the closure (Using; TO-DO "Native C#: using Variables in Lambdas, break in await foreach, and WithCancellation"). Null
    /// for a variable a closure cannot hold: a reference or a ref struct, one a loop's condition or step declares, or one in a
    /// generic local function. In an async or iterator local function's MoveNext, whose member the local function is, a
    /// variable of a function around it, which it is given by value (LocalFunction), is the local function's own
    /// (TO-DO "Native C#: A Closure in an Async Local Function").
    /// </summary>
    static SyntaxNode? ScopeOf(ISymbol variable, SyntaxNode member)
    {
        var scope = DeclaredScopeOf(variable, member);
        if (member is not LocalFunctionStatementSyntax || scope is null || scope == member || scope.Ancestors().Contains(member)) return scope;
        return member.AncestorsAndSelf().OfType<LocalFunctionStatementSyntax>().Any(l => l.TypeParameterList is not null) ? null : member;
    }

    /// <summary>The scope a captured variable is declared in, as ScopeOf describes.</summary>
    static SyntaxNode? DeclaredScopeOf(ISymbol variable, SyntaxNode member)
    {
        if (variable is IParameterSymbol parameter)
        {
            if (parameter.RefKind != RefKind.None || parameter.Type.IsRefLikeType) return null;
            return parameter.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.AnonymousFunction or MethodKind.LocalFunction } owner
                ? Generic(owner.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax()) : member;
        }
        if (variable is not ILocalSymbol { IsRef: false } local || local.Type.IsRefLikeType) return null;
        var declaration = local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax();
        SyntaxNode? usingStatement = null;
        switch (declaration)
        {
            case ForEachStatementSyntax each:
                return Generic(each);
            case CatchDeclarationSyntax { Parent: CatchClauseSyntax { Filter: null } clause }:
                return Generic(clause);
            case VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Parent: ForStatementSyntax loop } }:
                return Generic(loop);
            case VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Parent: UsingStatementSyntax declaring } }:
                usingStatement = declaring;
                break;
            case VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Parent: LocalDeclarationStatementSyntax } }:
            case SingleVariableDesignationSyntax:
                break;
            default:
                return null;
        }
        // The nearest block, switch or function around it; a loop on the way makes a new variable each time round: in its
        // statement, that statement's, and in a foreach's deconstruction, each iteration's.
        for (var node = declaration.Parent; node is not null; node = node.Parent)
        {
            if (node == member || node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) return Generic(node);
            if (node is BlockSyntax block)
                return Generic(block.Parent is { } parent && (parent == member || parent is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) ? parent : block);
            if (node is SwitchSectionSyntax { Parent: SwitchStatementSyntax switchStatement }) return Generic(switchStatement);
            if (IsLoopStatement(node)) return Generic(node);
            if (node is VariableDesignationSyntax or DeclarationExpressionSyntax && node.Parent is ForEachVariableStatementSyntax deconstructing && node == deconstructing.Variable)
                return Generic(deconstructing);
            if (node is WhileStatementSyntax whileLoop && whileLoop.Condition.Span.Contains(declaration.Span)) return Generic(whileLoop);
            if (node is WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax or CommonForEachStatementSyntax or UsingStatementSyntax && node != usingStatement) return null;
        }
        return null;

        // A scope in a generic local function would need its type parameters: refused.
        static SyntaxNode? Generic(SyntaxNode? scope) =>
            scope is null || scope.AncestorsAndSelf().OfType<LocalFunctionStatementSyntax>().Any(l => l.TypeParameterList is not null) ? null : scope;
    }

    /// <summary>
    /// A loop's statement that is not a block, nor a loop or a switch, which make their closures themselves: a scope of
    /// its own, entered each time round (TO-DO "Self-Hosting: Constructs the Compiler Uses").
    /// </summary>
    static bool IsLoopStatement(SyntaxNode node) =>
        node is StatementSyntax and not (BlockSyntax or WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax or CommonForEachStatementSyntax or SwitchStatementSyntax)
        && node.Parent switch
        {
            WhileStatementSyntax loop => loop.Statement == node,
            DoStatementSyntax loop => loop.Statement == node,
            ForStatementSyntax loop => loop.Statement == node,
            CommonForEachStatementSyntax loop => loop.Statement == node,
            _ => false,
        };

    /// <summary>The closure around a scope: of the nearest scope around it that has one and covers it.</summary>
    ScopeClosure? Around(SyntaxNode scope)
    {
        for (var node = scope.Parent; node is not null; node = node.Parent)
            if (_scopes.TryGetValue(node, out var closure) && Covers(node, scope)) return closure;
        return null;
    }

    /// <summary>The innermost closure where the code at a node is.</summary>
    ScopeClosure? ClosureAt(SyntaxNode at)
    {
        for (SyntaxNode? node = at; node is not null; node = node.Parent)
            if (_scopes.TryGetValue(node, out var closure) && Covers(node, at)) return closure;
        return null;
    }

    /// <summary>
    /// Whether a scope's closure is there for code in it: a foreach's only in its body and its deconstruction, which each
    /// iteration enters.
    /// </summary>
    static bool Covers(SyntaxNode scope, SyntaxNode at) =>
        scope is not CommonForEachStatementSyntax each
        || (each.Statement.Span.Contains(at.Span) || each is ForEachVariableStatementSyntax deconstructing && deconstructing.Variable.Span.Contains(at.Span)) && at != each;

    /// <summary>Whether a closure is made by the function lowered (its own, or a scope's in it), not taken.</summary>
    bool InFrame(ScopeClosure closure) => _frame is not null && (closure.Scope == _frame || closure.Scope.Ancestors().Contains(_frame));

    /// <summary>
    /// A closure where the code at a node is: the local of one this function makes, or from the closure it takes,
    /// through the closures around (each one's $outer).
    /// </summary>
    Expr ClosureExpr(ScopeClosure target, SyntaxNode at) => ClosureFrom(ClosureAt(at), target, at);

    /// <summary>A closure reached from another where the code is: that one's local if this function makes it, else the closure it takes.</summary>
    Expr ClosureFrom(ScopeClosure? closure, ScopeClosure target, SyntaxNode at)
    {
        Expr reached;
        if (closure is not null && InFrame(closure)) reached = new LocalRef(closure.Local) { Span = At(at) };
        else if (_base is not null)
        {
            // The closure the function takes: its parameter, or in an async lambda's MoveNext, the local restored from its object.
            closure = _base;
            reached = _iterator is { Async: true } ? new LocalRef(ClosureName) { Span = At(at) } : new ParamRef(ClosureName) { Span = At(at) };
        }
        else return Fail<Expr>(at, "a closure out of reach", new Const(null, HType.Null));
        while (closure != target)
        {
            if (closure?.Outer is null) return Fail<Expr>(at, "a closure out of reach", new Const(null, HType.Null));
            reached = new FieldRef(new ArrayElement(reached, new Const(0, HType.I32)) { Span = At(at) }, closure.Type.Name, ClosureOuter) { Span = At(at) };
            closure = closure.Outer;
        }
        return reached;
    }

    /// <summary>A captured variable's place: its field of its closure's one element.</summary>
    Expr ClosureVariable(ScopeClosure closure, ISymbol variable, SyntaxNode at) =>
        new FieldRef(new ArrayElement(ClosureExpr(closure, at), new Const(0, HType.I32)) { Span = At(at) }, closure.Type.Name, closure.Fields[variable]) { Span = At(at) };

    /// <summary>
    /// The statements that make a closure where its scope is entered: the array, the closure around it, and the
    /// captured parameters and `this` of a function's own closure.
    /// </summary>
    IEnumerable<Stmt> Allocation(ScopeClosure closure, SyntaxNode at)
    {
        if (_closureLocals.Add(closure.Local)) _locals.Add(new Local(closure.Local, new ArrayType(closure.Type)) { Debug = ClosureDebug(closure.Local, closure.Scope, HeldBy(closure, given: false, withThis: false)) });
        var made = new LocalRef(closure.Local) { Span = At(at) };
        Expr Field(string name) => new FieldRef(new ArrayElement(made, new Const(0, HType.I32)) { Span = At(at) }, closure.Type.Name, name) { Span = At(at) };
        yield return new Assign(made, new NewArray(closure.Type, new Const(1, HType.I32))) { Span = At(at) };
        if (closure.Outer is { } outer) yield return new Assign(Field(ClosureOuter), ClosureFrom(outer, outer, closure.Scope)) { Span = At(at) };
        foreach (var (variable, field) in closure.Fields)
            if (variable is IParameterSymbol parameter)
                yield return new Assign(Field(field), _iterator is not null ? new LocalRef(parameter.Name) : new ParamRef(ParameterName(parameter))) { Span = At(at) };
            // A local of a function around an async or iterator local function, which its MoveNext holds by value (ScopeOf).
            else if (_iterator is not null && closure.Scope is LocalFunctionStatementSyntax && !variable.DeclaringSyntaxReferences.Any(r => closure.Scope.Span.Contains(r.Span)))
                yield return new Assign(Field(field), new LocalRef(variable.Name)) { Span = At(at) };
        if (closure.HasThis) yield return new Assign(Field(ClosureThis), _iterator is not null ? new LocalRef(IteratorThis) : new ParamRef(This)) { Span = At(at) };
    }

    /// <summary>The statements that make a closure of a scope entered here, if it has one.</summary>
    IEnumerable<Stmt> Entered(SyntaxNode scope) => _scopes.TryGetValue(scope, out var closure) ? Allocation(closure, scope) : [];

    /// <summary>`this`: the receiver, or in a function that takes a closure the member's closure's field that holds it.</summary>
    Expr ThisRef(SyntaxNode at) => _base is not null && _memberClosure is { HasThis: true } member
        ? new FieldRef(new ArrayElement(ClosureExpr(member, at), new Const(0, HType.I32)) { Span = At(at) }, member.Type.Name, ClosureThis) { Span = At(at) }
        : _iterator is not null ? new LocalRef(IteratorThis) { Span = At(at) }
        : new ParamRef(This) { Span = At(at) };

    Function? LambdaFunction(AnonymousFunctionExpressionSyntax lambda, IMethodSymbol function, bool receiver, string name)
    {
        var outer = OutermostOf(function);
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        if (receiver) parameters.Add(new Parameter(This, Type(outer.ContainingType, lambda)) { Debug = ThisDebug });
        // A lambda that takes a closure takes it first: the delegate's target.
        if (_base is not null) parameters.Add(new Parameter(ClosureName, new ArrayType(_base.Type)) { Debug = ClosureDebug(ClosureName, null, HeldBy(_base, given: true, withThis: !receiver)) });
        // Discards (`(_, _) => …`) get names of their own.
        foreach (var p in function.Parameters)
            parameters.Add(new Parameter(p.IsDiscard ? $"$discard{p.Ordinal}" : ParameterName(p), Type(p.Type, lambda)) { ByRef = p.RefKind != RefKind.None, Debug = ParameterDebug(p) });
        // An async lambda: its object, which holds the closure it takes and `this`, made and started (TO-DO "Async and Await II").
        var body = function.IsAsync ? Async(lambda, lambda.Body as BlockSyntax, lambda.Body as ExpressionSyntax, function, name, receiver)
            : lambda.Body is BlockSyntax block ? Block(block)
            : function.ReturnsVoid ? H.Block.Of(ExpressionStatement((ExpressionSyntax)lambda.Body))
            : H.Block.Of(new H.Return(Expr((ExpressionSyntax)lambda.Body)) { Span = At(lambda.Body) });
        if (!function.IsAsync) body = new H.Block([.. Entered(lambda), .. body.Statements]);
        var f = new Function(name, receiver ? FunctionKind.Instance : FunctionKind.Static, receiver ? ClassName(outer.ContainingType) : null,
            parameters.ToImmutable(), Type(function.ReturnType, lambda), [.. _locals], body)
        {
            Span = At(lambda),
            TypeParameters = TypeParametersOf([.. receiver ? [] : AllTypeParameters(outer.ContainingType), .. EnclosingTypeParameters(function)], lambda),
        };
        return _failed ? null : f;
    }
}
