// The lowering's parameters, arguments and locals (Lowering.cs).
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
    ImmutableArray<Parameter> Parameters(IMethodSymbol symbol, SyntaxNode at)
    {
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        // An instance extension member's receiver is the extension block's parameter (TO-DO "M6: Binder: Refusals V").
        if (ExtensionReceiver(symbol) is { } receiver)
            parameters.Add(new Parameter(ParameterName(receiver), Type(receiver.Type, at)) { ByRef = receiver.RefKind != RefKind.None, Debug = ParameterDebug(receiver) });
        // A struct's methods work on the struct's place, so their receiver is by reference.
        else if (!symbol.IsStatic)
            parameters.Add(IsProgramStruct(symbol.ContainingType)
                ? new Parameter(This, Type(symbol.ContainingType, at)) { ByRef = true, Debug = ThisDebug }
                : new Parameter(This, Type(symbol.ContainingType, at)) { Debug = ThisDebug });
        foreach (var p in symbol.Parameters)
        {
            parameters.Add(new Parameter(ParameterName(p), Type(p.Type, at)) { ByRef = p.RefKind != RefKind.None, Debug = ParameterDebug(p) });
        }
        return parameters.ToImmutable();
    }

    /// <summary>
    /// A call's arguments in parameter order, as C# passes them: a named argument to its parameter, Roslyn's default
    /// value for an omitted optional parameter (DefaultArgument), and the arguments of a params parameter in its
    /// expanded form in a new array. C# evaluates the written arguments in source order; when that is not parameter
    /// order, each is evaluated into a temporary first, in source order, ahead of the first argument passed by value.
    /// </summary>
    ImmutableArray<Expr> Arguments(BaseArgumentListSyntax? list, IMethodSymbol target)
    {
        var written = list?.Arguments ?? default;
        var parameters = target.Parameters;
        // The common case: each parameter's argument written in its place.
        if (written.Count == parameters.Length && written.All(a => a.NameColon is null) && !parameters.Any(p => p.IsParams))
            return [.. written.Select((a, i) => Pass(a, parameters[i]))];
        if (list is null || ArgumentOperations(list) is not { } operations)
            return Fail<ImmutableArray<Expr>>((SyntaxNode?)list ?? model.SyntaxTree.GetRoot(), "this call's arguments", []);
        var passed = new Expr[parameters.Length];
        var order = new List<(int Position, int Ordinal)>();
        var explicitArguments = new HashSet<ArgumentSyntax>();
        // Written and default arguments first: a params array or span takes the written arguments no parameter took.
        foreach (var argument in operations.OrderBy(o => o.ArgumentKind is ArgumentKind.ParamArray or ArgumentKind.ParamCollection))
        {
            // x.M(a) with an extension method: Roslyn's arguments are the static method's, x first, which the caller passes.
            var extended = target.ReducedFrom is not null && argument.Parameter?.ContainingSymbol is IMethodSymbol { ReducedFrom: null, IsExtensionMethod: true };
            if (extended && argument.Parameter!.Ordinal == 0) continue;
            // An indexer's arguments name the indexer's parameters, which its accessor has in the same places.
            var ordinal = argument.Parameter is not { } p ? -1
                : extended ? p.Ordinal - 1
                : parameters.IndexOf(p, SymbolEqualityComparer.Default) is var index and >= 0 ? index
                : p.ContainingSymbol is IPropertySymbol && p.Ordinal < parameters.Length ? p.Ordinal : -1;
            if (ordinal < 0) return Fail<ImmutableArray<Expr>>(list, "this call's arguments", []);
            var parameter = parameters[ordinal];
            switch (argument.ArgumentKind)
            {
                // Roslyn gives an argument's operation its ArgumentSyntax, or for null! the literal inside it.
                case ArgumentKind.Explicit when argument.Syntax.AncestorsAndSelf().OfType<ArgumentSyntax>().FirstOrDefault() is { } a:
                    passed[ordinal] = Pass(a, parameter);
                    order.Add((a.SpanStart, ordinal));
                    explicitArguments.Add(a);
                    break;
                case ArgumentKind.DefaultValue:
                    passed[ordinal] = DefaultArgument(argument, parameter, list);
                    // An omitted `in` parameter takes a place, a temporary holding its default, as C# makes (TO-DO "M6: Binder: the Platform's Stages").
                    if (parameter.RefKind is RefKind.In or RefKind.RefReadOnlyParameter)
                    {
                        var defaulted = new LocalRef(StatementTemporary(parameter.Type, list)) { Span = At(list) };
                        passed[ordinal] = new Sequence([new Assign(defaulted, passed[ordinal]) { Span = At(list) }], defaulted) { Span = At(list) };
                    }
                    break;
                case ArgumentKind.ParamArray when parameter.Type is IArrayTypeSymbol arrayType:
                    var elements = written.Where(a => !explicitArguments.Contains(a)).ToList();
                    passed[ordinal] = ArrayOf(arrayType, [.. elements.Select(a => a.Expression)], list);
                    if (elements.Count > 0) order.Add((elements[0].SpanStart, ordinal));
                    break;
                // A params span (Console.Write(string, params ReadOnlySpan<object?>); TO-DO "Native C#: Console's Terminal Members"):
                // the written arguments as an array, as for a params array, viewed as the span (C# stacks them; the array is a temporary).
                case ArgumentKind.ParamCollection when parameter.Type is INamedTypeSymbol { Name: "ReadOnlySpan" or "Span", TypeArguments: [var spanned] } spanType:
                {
                    var collected = written.Where(a => !explicitArguments.Contains(a)).ToList();
                    var viewed = model.Compilation.CreateArrayTypeSymbol(spanned);
                    passed[ordinal] = SpanConversion(ArrayOf(viewed, [.. collected.Select(a => a.Expression)], list), viewed, spanType, list);
                    if (collected.Count > 0) order.Add((collected[0].SpanStart, ordinal));
                    break;
                }
                default:
                    return Fail<ImmutableArray<Expr>>(list, "a params collection that is not an array or a span", []);
            }
        }
        order.Sort((x, y) => x.Position.CompareTo(y.Position));
        if (order.Zip(order.Skip(1)).All(pair => pair.First.Ordinal < pair.Second.Ordinal))
            return [.. passed];
        // Named arguments out of parameter order: evaluated into temporaries in source order, which let go of what they hold as
        // their statement ends (StatementTemporary). A constant needs none, and a variable passed by reference is a place that
        // evaluating cannot change.
        var evaluations = new List<Stmt>();
        foreach (var (_, ordinal) in order)
        {
            if (parameters[ordinal].RefKind != RefKind.None)
            {
                if (passed[ordinal] is not (LocalRef or ParamRef))
                    return Fail<ImmutableArray<Expr>>(list, "a reordered argument passed by reference that is not a local or a parameter", []);
                continue;
            }
            if (passed[ordinal] is Const) continue;
            var held = StatementTemporary(parameters[ordinal].Type, list);
            evaluations.Add(new Assign(new LocalRef(held), passed[ordinal]) { Span = At(list) });
            passed[ordinal] = new LocalRef(held) { Span = At(list) };
        }
        if (evaluations.Count > 0)
        {
            var first = parameters.IndexOf(parameters.First(p => p.RefKind == RefKind.None));
            passed[first] = new Sequence([.. evaluations], passed[first]) { Span = At(list) };
        }
        return [.. passed];
    }

    /// <summary>
    /// The index arguments of an indexer's use, in its parameters' order: as a call's to its get accessor; a set-only
    /// indexer takes them positionally. x[^n] on a type with an int indexer and a Count or Length is x[x.Count - n], as
    /// C# makes it (its implicit Index support), on an x that can be evaluated twice.
    /// </summary>
    ImmutableArray<Expr> IndexArguments(BracketedArgumentListSyntax list, IPropertySymbol indexer) =>
        list.Arguments is [{ Expression: PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } hat }] && list.Parent is ElementAccessExpressionSyntax element
            && model.GetOperation(element) is IImplicitIndexerReferenceOperation { LengthSymbol: IPropertySymbol length }
            ? SingleEvaluation(element.Expression) && Getter(length) is { } lengthGetter
                ? [new Binary(BinaryOp.Sub, CallOf(lengthGetter, element.Expression, [], element), Expr(hat.Operand)) { Span = At(hat) }]
                : Fail<ImmutableArray<Expr>>(element, "x[^n] on an x that is not a variable", [])
        : Getter(indexer) is { } getter ? Arguments(list, getter)
        : list.Arguments.Count == indexer.Parameters.Length && list.Arguments.All(a => a.NameColon is null) && Setter(indexer) is { } setter
            ? [.. list.Arguments.Select((a, i) => Pass(a, setter.Parameters[i]))]
            : Fail<ImmutableArray<Expr>>(list, "this indexer's arguments", []);

    /// <summary>An argument as its parameter takes it: a value, or a place for ref, out and in.</summary>
    Expr Pass(ArgumentSyntax a, IParameterSymbol parameter)
    {
        if (parameter.RefKind != RefKind.None) return Place(a, parameter);
        // An array passed where .NET takes any System.Array, to a member the core implements with T[]: the array itself.
        if (parameter.Type.SpecialType == SpecialType.System_Array && model.GetTypeInfo(a.Expression).Type is IArrayTypeSymbol { Rank: 1 }
            && parameter.ContainingSymbol is IMethodSymbol method && !InProgram(method) && NativeCore.Implements(method, model.Compilation))
            return Unconverted(a.Expression);
        return Expr(a.Expression);
    }

    /// <summary>Roslyn's arguments of the call, object creation or constructor initializer a list belongs to, in evaluation order.</summary>
    ImmutableArray<IArgumentOperation>? ArgumentOperations(BaseArgumentListSyntax list) => model.GetOperation(list.Parent!) switch
    {
        IPropertyReferenceOperation indexer => indexer.Arguments,
        IInvocationOperation invocation => invocation.Arguments,
        IObjectCreationOperation creation => creation.Arguments,
        IExpressionStatementOperation { Operation: IInvocationOperation initializer } => initializer.Arguments,
        _ => null,
    };

    /// <summary>
    /// The value Roslyn supplies for an omitted optional parameter: its constant (caller information included), null,
    /// or the type's zero (`= default`). A T? holds a constant default as a value.
    /// </summary>
    Expr DefaultArgument(IArgumentOperation argument, IParameterSymbol parameter, SyntaxNode at)
    {
        var type = parameter.Type;
        var value = argument.Value;
        while (!value.ConstantValue.HasValue && value is IConversionOperation { Operand: var operand }) value = operand;
        if (!value.ConstantValue.HasValue)
            // `= default` of a value type, or of a type parameter, which the specialization pass closes (TO-DO "M6: Binder: Expressions II").
            return value is IDefaultValueOperation && (type.IsValueType || type is ITypeParameterSymbol) ? new Default(Type(type, at)) { Span = At(at) } : Fail(at, "this default argument", new Const(null, HType.Null));
        if (value.ConstantValue.Value is not { } constant)
            return type.IsValueType ? new Default(Type(type, at)) { Span = At(at) }
                : type.TypeKind == TypeKind.Interface ? new H.Convert(new Const(null, HType.Null), Type(type, at)) { Span = At(at) }
                : new Const(null, HType.Null) { Span = At(at) };
        if (NullableOf(type) is { } held)
            return new MakeNullable(new Const(ConstantOf(constant, Type(held, at)), Type(held, at))) { Span = At(at) };
        if (type.SpecialType == SpecialType.System_Object && value.Type is { SpecialType: not SpecialType.System_Object } own)
            return ToObject(new Const(constant is string ? constant : ConstantOf(constant, Type(own, at)), Type(own, at)) { Span = At(at) }, own, at);
        var hType = Type(type, at);
        if (constant is string && hType != HType.String) return Fail(at, "this default argument", new Const(null, HType.Null));
        return new Const(constant is string ? constant : ConstantOf(constant, hType), hType) { Span = At(at) };
    }

    /// <summary>A parameter's default value, as C# passes it where the argument is left out: a constant, null or default.</summary>
    Expr ParameterDefault(IParameterSymbol parameter, SyntaxNode at)
    {
        var type = parameter.Type;
        if (parameter.ExplicitDefaultValue is not { } constant)
            return type.IsValueType ? new Default(Type(type, at)) { Span = At(at) }
                : type.TypeKind == TypeKind.Interface ? new H.Convert(new Const(null, HType.Null), Type(type, at)) { Span = At(at) }
                : new Const(null, HType.Null) { Span = At(at) };
        if (NullableOf(type) is { } held) return new MakeNullable(new Const(ConstantOf(constant, Type(held, at)), Type(held, at))) { Span = At(at) };
        var hType = Type(type, at);
        if (constant is string ? hType != HType.String : hType is not (PrimitiveType or EnumType)) return Fail(at, "this default argument", new Const(null, HType.Null));
        return new Const(constant is string ? constant : ConstantOf(constant, hType), hType) { Span = At(at) };
    }

    /// <summary>
    /// An argument passed by reference (ref, out, in): a place, as HNIR requires: a variable, a field or an array
    /// element. `out var x` declares x, and `out _` a temporary. An `in` argument that is a value goes in the temporary
    /// C# makes for it: a sequence that assigns it, whose value is that place.
    /// </summary>
    Expr Place(ArgumentSyntax a, IParameterSymbol parameter)
    {
        switch (a.Expression)
        {
            case DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax designation }
                when model.GetDeclaredSymbol(designation) is ILocalSymbol local:
                return _closureOf.ContainsKey(local) ? Variable(local, a) : new LocalRef(DeclareLocal(local, Type(local.Type, a))) { Span = At(a) };
            // The temporary of `out _` lets go of what the call gave it as its statement ends (StatementTemporary).
            case DeclarationExpressionSyntax { Designation: DiscardDesignationSyntax }:
            case IdentifierNameSyntax discard when model.GetSymbolInfo(discard).Symbol is IDiscardSymbol:
                return new LocalRef(StatementTemporary(parameter.Type, a)) { Span = At(a) };
            case var e when model.GetSymbolInfo(e).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol || IsArrayElement(e, out _, out _):
                return Target(e);
            // A call that returns a reference, a span's element among them (`out span[i]`; TO-DO "M6: Binder: Span
            // Element References"): the place it refers to; a read-only one only for an `in` parameter.
            case var e when ReturnsReference(e) || parameter.RefKind is RefKind.In or RefKind.RefReadOnlyParameter
                && model.GetSymbolInfo(e).Symbol is IMethodSymbol { ReturnsByRefReadonly: true } or IPropertySymbol { ReturnsByRefReadonly: true }:
                return Target(e);
            // ref c ? ref x : ref y: a reference bound to the place the condition chooses (TO-DO "M6: Binder: Expressions III").
            case ConditionalExpressionSyntax { WhenTrue: RefExpressionSyntax, WhenFalse: RefExpressionSyntax } chosen:
                return ChosenPlace(chosen);
            case var value when parameter.RefKind is RefKind.In or RefKind.RefReadOnlyParameter && a.RefKindKeyword.RawKind == 0:
            {
                var held = new LocalRef(StatementTemporary(parameter.Type, a)) { Span = At(a) };
                return new Sequence([new Assign(held, Expr(value)) { Span = At(a) }], held) { Span = At(a) };
            }
            default:
                return Fail<Expr>(a, "an argument passed by reference that is not a variable, a field or an array element", new Const(0, HType.I32));
        }
    }

    /// <summary>
    /// An operand of a user-defined operator: one its parameter takes by reference (`in`) is a place, as an argument is
    /// (Place): a variable, a field or an array element of the parameter's type itself, any other value in a temporary
    /// C# makes for it.
    /// </summary>
    Expr Operand(ExpressionSyntax operand, IParameterSymbol parameter)
    {
        if (parameter.RefKind is not (RefKind.In or RefKind.RefReadOnlyParameter)) return Expr(operand);
        if (SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(operand).Type, parameter.Type)
            && (model.GetSymbolInfo(operand).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol { IsConst: false } || IsArrayElement(operand, out _, out _)))
            return Target(operand);
        var held = new LocalRef(StatementTemporary(parameter.Type, operand)) { Span = At(operand) };
        return new Sequence([new Assign(held, Expr(operand)) { Span = At(operand) }], held) { Span = At(operand) };
    }

    /// <summary>
    /// Declares a C# local as an HNIR local. HNIR locals are function-wide, so a name a sibling scope already used gets
    /// a suffix ($ cannot occur in a C# identifier); its debug data keeps the source's name and its scope (LocalDebug).
    /// </summary>
    string DeclareLocal(ILocalSymbol symbol, HType type)
    {
        var name = symbol.Name;
        for (int n = 2; !_localNames.Add(name); n++) name = $"{symbol.Name}${n}";
        _localSymbols[symbol] = name;
        _locals.Add(new Local(name, type) { ByRef = symbol.IsRef, Debug = LocalDebug(symbol) });
        return name;
    }

    string LocalName(ILocalSymbol symbol) => _localSymbols.TryGetValue(symbol, out var name) ? name : symbol.Name;

    /// <summary>
    /// A local or a parameter; in a lifted local function, one it captured is its by-reference parameter; in an
    /// iterator's MoveNext, a parameter of the iterator method is a local.
    /// </summary>
    Expr Variable(ISymbol symbol, SyntaxNode at) => _captured.TryGetValue(symbol, out var captured) ? new ParamRef(captured) { Span = At(at) }
        : _closureOf.TryGetValue(symbol, out var closure) ? ClosureVariable(closure, symbol, at)
        // A class's primary constructor's parameter that its members use: the field it is captured in (TO-DO "M6: Binder: Refusals IV").
        : symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol { ContainingType: { TypeKind: TypeKind.Class, IsRecord: false } capturing } captor } capturedPrimary
            && IsPrimaryConstructor(captor) && !InInitializerOrBase(at)
            ? new FieldRef(ThisRef(at), ClassName(capturing), PrimaryField(capturedPrimary)) { Span = At(at) }
        : symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol primary } && IsPrimaryConstructor(primary) && !InInitializerOrBase(at)
            ? Fail<Expr>(at, "a primary constructor's parameter outside the initializers", new Const(0, HType.I32))
        : symbol is ILocalSymbol local ? new LocalRef(LocalName(local)) { Span = At(at) }
        : _iterator is not null ? new LocalRef(symbol.Name) { Span = At(at) }
        : new ParamRef(symbol is IParameterSymbol parameter ? ParameterName(parameter) : symbol.Name) { Span = At(at) };

    /// <summary>
    /// A C# 14 instance extension member's receiver, its extension block's parameter: the member is a static function
    /// that takes it first (TO-DO "M6: Binder: Refusals V"). Null for another member.
    /// </summary>
    static IParameterSymbol? ExtensionReceiver(IMethodSymbol m) =>
        !m.IsStatic && m.ContainingType is { IsExtension: true, ExtensionParameter: { } receiver } ? receiver : null;

    /// <summary>A parameter's HNIR name: its own, or for one named @this, which the receiver's name would take, $this.</summary>
    static string ParameterName(IParameterSymbol p) => p.Name == This ? "$this" : p.Name;
}
