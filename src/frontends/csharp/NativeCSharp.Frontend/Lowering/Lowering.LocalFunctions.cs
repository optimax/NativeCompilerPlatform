// The lowering's local functions (Lowering.cs): lifting, captures and the analyses of closures.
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
    /// <summary>
    /// A local function, lifted to a function of its own beside the method it is in: an instance function of the
    /// method's class when the method has a receiver and the local function is not static, else a static one. Its
    /// parameters are its own, then each variable it captures (Captures), by reference, so that it shares them with
    /// the method, as C#'s compiler shares a struct closure by reference. Its type parameters are those of the methods
    /// around it, then its own. One used as a value, not called, waits for delegates.
    /// </summary>
    void Lift(LocalFunctionStatementSyntax syntax)
    {
        if (model.GetDeclaredSymbol(syntax) is not IMethodSymbol symbol) return;
        // One that takes a closure reaches the variables it captures through it (Closure); it can only if a closure holds them.
        var takes = _takesClosure.Contains(syntax);
        var around = takes ? ClosureAt(syntax.Parent!) : null;
        if (takes && (around is null || Captures(symbol).Any(c => !_closureOf.ContainsKey(c))))
        {
            Fail<object?>(syntax, "a local function that captures variables, used as a delegate", null);
            return;
        }
        var lifted = Lifted(syntax, around);
        if (lifted.LocalFunction(syntax, symbol) is { } function) LiftedFunctions.Add(function);
        else _failed = true;
        LiftedFunctions.AddRange(lifted.LiftedFunctions);
        // An iterator's class, where the local function is one (TO-DO "M6: Binder: Local Function Iterators"), and the
        // closures its MoveNext makes for the lambdas in it (TO-DO "Native C#: A Closure in an Async Local Function").
        IteratorClasses.AddRange(lifted.IteratorClasses);
        ClosureStructs.AddRange(lifted.ClosureStructs);
    }

    Function? LocalFunction(LocalFunctionStatementSyntax syntax, IMethodSymbol symbol)
    {
        var outer = OutermostOf(symbol);
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        // One that takes a closure is static: `this` and the variables it captures are the closure's.
        var receiver = HasReceiver(symbol) && _base is null;
        if (receiver)
            parameters.Add(new Parameter(This, Type(outer.ContainingType, syntax)) { ByRef = IsProgramStruct(outer.ContainingType), Debug = ThisDebug });
        if (_base is not null) parameters.Add(new Parameter(ClosureName, new ArrayType(_base.Type)) { Debug = ClosureDebug(ClosureName, null, HeldBy(_base, given: true, withThis: true)) });
        foreach (var p in symbol.Parameters) parameters.Add(new Parameter(ParameterName(p), Type(p.Type, syntax)) { ByRef = p.RefKind != RefKind.None, Debug = ParameterDebug(p) });
        // An iterator's variables, which nothing changes once they are declared or given, are given to it by value: its
        // object holds them, as it holds its arguments (TO-DO "M6: Binder: Refusals V"); an async local function's too (TO-DO "Async and Await II").
        var resumable = symbol.IsIterator || symbol.IsAsync;
        var copied = resumable && _base is null && Captures(symbol).All(c => Unchanging(c, outer));
        foreach (var captured in _base is null ? Captures(symbol) : [])
        {
            if (copied)
            {
                parameters.Add(new Parameter(captured.Name, Type(captured is ILocalSymbol copiedLocal ? copiedLocal.Type : ((IParameterSymbol)captured).Type, syntax))
                    { Debug = CapturedDebug(captured) });
                continue;
            }
            var name = $"{captured.Name}$captured";
            _captured[captured] = name;
            parameters.Add(new Parameter(name, Type(captured is ILocalSymbol l ? l.Type : ((IParameterSymbol)captured).Type, syntax)) { ByRef = true, Debug = CapturedDebug(captured) });
        }
        // An iterator: its object of an iterator class, as a method's (TO-DO "M6: Binder: Local Function Iterators").
        if (resumable && (_base is not null || !copied && Captures(symbol).Any()))
            return Fail<Function?>(syntax, $"an {(symbol.IsAsync ? "async local function" : "iterator that is a local function")} capturing variables that change", null);
        var body = symbol.IsIterator && symbol.IsAsync ? AsyncIterator(syntax, syntax.Body, symbol)
            : symbol.IsIterator ? Iterator(syntax, syntax.Body, symbol)
            : symbol.IsAsync ? Async(syntax, syntax.Body, syntax.ExpressionBody?.Expression, symbol)
            : syntax.Body is { } b ? Block(b)
            : syntax.ExpressionBody is { } e ? H.Block.Of(symbol.ReturnsVoid ? ExpressionStatement(e.Expression) : new H.Return(Expr(e.Expression)) { Span = At(e.Expression) })
            : Fail(syntax, "a local function without a body", H.Block.Of());
        if (!resumable) body = new H.Block([.. Entered(syntax), .. body.Statements]);
        var f = new Function(CSharpFrontend.NameOf(symbol), receiver ? FunctionKind.Instance : FunctionKind.Static,
            receiver ? ClassName(outer.ContainingType) : null, parameters.ToImmutable(), Type(symbol.ReturnType, syntax), [.. _locals], body)
        {
            Span = At(syntax),
            TypeParameters = TypeParametersOf([.. receiver ? [] : AllTypeParameters(outer.ContainingType), .. EnclosingTypeParameters(symbol), .. symbol.TypeParameters], syntax),
        };
        return _failed ? null : f;
    }

    /// <summary>
    /// Whether a variable keeps the value it is declared with, or a parameter the one it is given: nothing in its method
    /// assigns it, increments it, or passes it by reference, and it is of a type whose value only that changes (a
    /// reference, a primitive, an enum, a readonly struct).
    /// </summary>
    bool Unchanging(ISymbol variable, IMethodSymbol method)
    {
        var type = variable is ILocalSymbol local ? local.Type : ((IParameterSymbol)variable).Type;
        if (type.IsValueType && type.SpecialType == SpecialType.None && type.TypeKind != TypeKind.Enum && !type.IsReadOnly) return false;
        return method.DeclaringSyntaxReferences.All(r => r.GetSyntax().DescendantNodes().OfType<IdentifierNameSyntax>()
            .All(id => id.Identifier.ValueText != variable.Name || !Written(id) || !SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id).Symbol, variable)));
    }

    /// <summary>Whether an expression is written where it stands: assigned, incremented, passed by reference or out, its address or a reference taken, or a deconstruction's target.</summary>
    static bool Written(ExpressionSyntax e) => e.Parent switch
    {
        ParenthesizedExpressionSyntax p => Written(p),
        AssignmentExpressionSyntax a => a.Left == e,
        PrefixUnaryExpressionSyntax u => u.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.AddressOfExpression,
        PostfixUnaryExpressionSyntax u => u.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression,
        ArgumentSyntax argument => argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword || argument.Parent is TupleExpressionSyntax tuple && Written(tuple),
        RefExpressionSyntax => true,
        _ => false,
    };

    /// <summary>The method, accessor or constructor a local function is in, through the local functions around it.</summary>
    static IMethodSymbol OutermostOf(IMethodSymbol local)
    {
        var m = local;
        while (m.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction && m.ContainingSymbol is IMethodSymbol container) m = container;
        return m;
    }

    /// <summary>Whether a lifted local function takes the method's receiver: a method that has one, and a local function that is not static.</summary>
    static bool HasReceiver(IMethodSymbol local) => !OutermostOf(local).IsStatic && !local.IsStatic;

    /// <summary>The type parameters of the methods around a local function, outermost first: in scope in it, so its lifted function has them too.</summary>
    static List<ITypeParameterSymbol> EnclosingTypeParameters(IMethodSymbol local)
    {
        var around = new List<ITypeParameterSymbol>();
        for (var m = local.ContainingSymbol as IMethodSymbol; m is not null; m = m.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction ? m.ContainingSymbol as IMethodSymbol : null)
            around.InsertRange(0, m.TypeParameters);
        return around;
    }

    /// <summary>
    /// The locals and parameters of the methods around a local function that it reads or writes, directly or through
    /// the local functions it calls, in declaration order: Roslyn's data flow of its body. `this` is its receiver.
    /// </summary>
    ImmutableArray<ISymbol> Captures(IMethodSymbol local)
    {
        var definition = local.OriginalDefinition;
        if (Analyses() is not { } analyses) return CapturesOf(definition, new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default));
        if (!analyses.Captures.TryGetValue(definition, out var captures))
            analyses.Captures[definition] = captures = CapturesOf(definition, new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default));
        return captures;
    }

    ImmutableArray<ISymbol> CapturesOf(IMethodSymbol local, HashSet<IMethodSymbol> visiting)
    {
        if (!visiting.Add(local) || local.IsStatic || local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not LocalFunctionStatementSyntax syntax) return [];
        var found = new List<ISymbol>();
        found.AddRange(ReadOrWritten(syntax.Body ?? (SyntaxNode?)syntax.ExpressionBody?.Expression)
            .Where(s => s is ILocalSymbol or IParameterSymbol { IsThis: false } && !IsInside(s, local) && !ThroughThis(s, syntax)));
        foreach (var call in syntax.DescendantNodes().OfType<InvocationExpressionSyntax>())
            if (model.GetSymbolInfo(call).Symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } callee)
                found.AddRange(CapturesOf(callee.OriginalDefinition, visiting).Where(s => !IsInside(s, local)));
        return [.. found.Distinct(SymbolEqualityComparer.Default).OrderBy(s => s.Locations.FirstOrDefault()?.SourceSpan.Start ?? 0).ThenBy(s => s.Name, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The variables a function's body (a block or an expression) reads, then those it writes, by Roslyn's data flow of
    /// it; none where the analysis fails or there is no body.
    /// </summary>
    ImmutableArray<ISymbol> ReadOrWritten(SyntaxNode? body)
    {
        if (body is null) return [];
        if (Analyses() is not { } analyses) return Flow(body);
        if (!analyses.Flows.TryGetValue(body, out var used)) analyses.Flows[body] = used = Flow(body);
        return used;
    }

    ImmutableArray<ISymbol> Flow(SyntaxNode body) => model.AnalyzeDataFlow(body) is { Succeeded: true } flow ? [.. flow.ReadInside, .. flow.WrittenInside] : [];

    /// <summary>One semantic model's closure analyses (t_closures).</summary>
    internal sealed class ClosureAnalyses
    {
        public readonly Dictionary<SyntaxNode, ImmutableArray<ISymbol>> Flows = new();
        public readonly Dictionary<IMethodSymbol, ImmutableArray<ISymbol>> Captures = new(SymbolEqualityComparer.Default);
        public readonly Dictionary<SyntaxNode, (List<ISymbol> Variables, bool UsesThis)> Functions = new();
    }

    /// <summary>The closure analyses of the model the lowering uses now; null while no build's program is being lowered.</summary>
    ClosureAnalyses? Analyses()
    {
        if (t_closures is not { } all) return null;
        if (!all.TryGetValue(model, out var analyses)) all[model] = analyses = new ClosureAnalyses();
        return analyses;
    }

    /// <summary>Whether a symbol is declared in a method or in the local functions inside it.</summary>
    static bool IsInside(ISymbol s, IMethodSymbol method)
    {
        for (var c = s.ContainingSymbol; c is not null; c = c.ContainingSymbol)
            if (SymbolEqualityComparer.Default.Equals(c, method)) return true;
        return false;
    }

    /// <summary>
    /// A call of a local function: its lifted function, on the receiver if it takes one, with the arguments and then the
    /// variables it captures, by reference; its type arguments are the enclosing type's, the enclosing methods' type
    /// parameters (in scope where it is called), then its own.
    /// </summary>
    Expr LocalCall(IMethodSymbol target, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        var definition = target.OriginalDefinition;
        if (TakenClosure(definition, at) is { } closure)
            return new Call(CSharpFrontend.NameOf(definition), [closure, .. arguments]) { Span = At(at), TypeArguments = LocalTypeArguments(target, at) };
        ImmutableArray<Expr> all = [.. HasReceiver(definition) ? [ThisRef(at)] : Array.Empty<Expr>(), .. arguments,
            .. Captures(definition).Select(c => Variable(c, at))];
        return new Call(CSharpFrontend.NameOf(definition), all) { Span = At(at), TypeArguments = LocalTypeArguments(target, at) };
    }

    /// <summary>A lifted function's instantiation where it is used: the enclosing type's, the enclosing methods' type parameters, then its own.</summary>
    ImmutableArray<HType> LocalTypeArguments(IMethodSymbol target, SyntaxNode at) =>
        [.. TypeArgumentsOf(OutermostOf(target.OriginalDefinition).ContainingType, at),
         .. EnclosingTypeParameters(target.OriginalDefinition).Select(p => (HType)new TypeParameterType(p.Name)),
         .. target.IsGenericMethod ? target.TypeArguments.Select(a => TypeArgument(a, at)) : []];
}
