// Query expressions and anonymous types (TO-DO "M6: Binder: Query Expressions").
//
// A query expression is lowered as C# translates it, from Roslyn's translation (ITranslatedQueryOperation): the calls
// of Select, Where, SelectMany, OrderBy and the rest, whose lambdas have no syntax of their own. Each lambda is lifted
// as a lambda is (Lambda's rules), its parameters the range variables, or a transparent identifier: an anonymous
// object holding the range variables in scope, which a later clause reaches through its properties. A clause's
// expression is lowered as any expression is, a range variable in it being what Roslyn's translation makes of it there
// (RangeVariable): the lambda's parameter, or a property of a transparent identifier. A query that captures variables
// of its method takes the method's closure, as a capturing lambda does, all its lambdas the delegates' target.
//
// An anonymous type is a struct natively (the user's answer (b)): a value, freed with what holds it, generic in its
// properties' types, one per sequence of property names, as C#'s compiler makes one generic class per such sequence.
// It has C#'s Equals (each property by EqualityComparer<T>.Default), GetHashCode (the compiler's: a seed of the names,
// then each property's hash, mixed by -1521134295) and ToString ("{ x = 1, y = 2 }"). It differs from .NET's where a
// program compares two by reference, or assigns one null.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    /// <summary>The name of an anonymous type's struct starts so; the frontend makes the struct of each one its lowerings name (AnonymousStruct).</summary>
    internal const string AnonymousPrefix = "$Anonymous(";

    /// <summary>The query expression whose lambdas are lowered, and how many of them so far.</summary>
    QueryExpressionSyntax? _query;
    int _queryLambdas;

    /// <summary>The query's lambda whose body is lowered: its parameters are the range variables a clause can reach.</summary>
    IMethodSymbol? _queryFunction;

    /// <summary>Whether a type is C#'s anonymous type, a struct natively.</summary>
    static bool IsAnonymous(ITypeSymbol? t) => t is INamedTypeSymbol { IsAnonymousType: true };

    /// <summary>An anonymous type's properties, in declaration order.</summary>
    static ImmutableArray<IPropertySymbol> AnonymousProperties(INamedTypeSymbol type) => [.. type.GetMembers().OfType<IPropertySymbol>()];

    /// <summary>An anonymous type as a struct: the struct of its property names, its type arguments the properties' types.</summary>
    HType AnonymousType(INamedTypeSymbol type, SyntaxNode at)
    {
        var properties = AnonymousProperties(type);
        var name = AnonymousPrefix + string.Join(", ", properties.Select(p => p.Name)) + ")";
        core.Add(name);
        return new StructType(name) { TypeArguments = [.. properties.Select(p => TypeArgument(p.Type, at))] };
    }

    /// <summary>`new { x, y = e }`, or a transparent identifier: the struct, its fields set in order, in a temporary.</summary>
    Expr AnonymousObject(IAnonymousObjectCreationOperation creation, SyntaxNode at)
    {
        if (creation.Type is not INamedTypeSymbol type) return Fail<Expr>(at, "this anonymous object", new Const(null, HType.Null));
        var structType = (StructType)Type(type, at);
        var held = new LocalRef(Temporary(type, at)) { Span = At(at) };
        var stores = new List<Stmt> { new Assign(held, new Default(structType) { Span = At(at) }) { Span = At(at) } };
        foreach (var initializer in creation.Initializers)
        {
            if (initializer is not ISimpleAssignmentOperation { Target: IPropertyReferenceOperation { Property: var property }, Value: var value })
                return Fail<Expr>(at, "this anonymous object's member", new Const(null, HType.Null));
            stores.Add(new Assign(new FieldRef(held, structType.Name, property.Name) { Span = At(at) }, QueryValue(value, at)) { Span = At(at) });
        }
        return new Sequence([.. stores], held) { Span = At(at) };
    }

    /// <summary>`new { … }` written in the program.</summary>
    Expr AnonymousObject(AnonymousObjectCreationExpressionSyntax creation) =>
        model.GetOperation(creation) is IAnonymousObjectCreationOperation operation ? AnonymousObject(operation, creation)
            : Fail<Expr>(creation, "this anonymous object", new Const(null, HType.Null));

    /// <summary>An anonymous object's property: its struct's field.</summary>
    Expr AnonymousMember(Expr instance, IPropertySymbol property, SyntaxNode at) =>
        new FieldRef(instance, ((StructType)Type(property.ContainingType, at)).Name, property.Name) { Span = At(at) };

    /// <summary>A query expression: the calls C# translates it to.</summary>
    Expr Query(QueryExpressionSyntax query)
    {
        if (model.GetOperation(query) is not ITranslatedQueryOperation translated) return Fail<Expr>(query, "this query expression", new Const(null, HType.Null));
        var around = _query;
        var counted = _queryLambdas;
        _query = query;
        _queryLambdas = 0;
        try { return QueryValue(translated.Operation, query); }
        finally
        {
            _query = around;
            _queryLambdas = counted;
        }
    }

    /// <summary>A range variable where a clause's expression names it: what the query's translation makes of it there.</summary>
    Expr RangeVariable(IdentifierNameSyntax name) =>
        model.GetOperation(name) is { } operation ? QueryValue(operation, name) : Fail<Expr>(name, "this range variable", new Const(0, HType.I32));

    /// <summary>A lambda's parameter as its lifted function names it: a transparent identifier's spelled as HNIR's other names are.</summary>
    static string QueryParameterName(IParameterSymbol parameter) =>
        parameter.Name.StartsWith("<>h__TransparentIdentifier", StringComparison.Ordinal) ? "$transparent" + parameter.Name["<>h__TransparentIdentifier".Length..]
            : ParameterName(parameter);

    /// <summary>
    /// An operation of a query's translation: a call of a query method, a lambda, an anonymous object, a conversion
    /// Roslyn adds, a lambda's parameter or a transparent identifier's property; any other operation is a clause's
    /// own expression, lowered as written.
    /// </summary>
    Expr QueryValue(IOperation operation, SyntaxNode at) => operation switch
    {
        IParameterReferenceOperation { Parameter: { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } function } parameter }
            when operation.IsImplicit || model.GetSymbolInfo(operation.Syntax).Symbol is IRangeVariableSymbol =>
            SymbolEqualityComparer.Default.Equals(function, _queryFunction) ? new ParamRef(QueryParameterName(parameter)) { Span = At(operation.Syntax) }
                : Fail<Expr>(operation.Syntax, "a range variable of a query around this one", new Const(null, HType.Null)),
        IPropertyReferenceOperation { Property: { ContainingType.IsAnonymousType: true } property, Instance: { } instance } =>
            AnonymousMember(QueryValue(instance, at), property, operation.Syntax),
        IInvocationOperation { IsImplicit: true } invocation => QueryCall(invocation, at),
        IConversionOperation { IsImplicit: true } conversion => QueryConversion(conversion, at),
        IDelegateCreationOperation { Target: IAnonymousFunctionOperation lambda, Type: { } delegateType } => QueryLambda(lambda, delegateType, at),
        IAnonymousObjectCreationOperation creation => AnonymousObject(creation, operation.Syntax),
        _ when !operation.IsImplicit && operation.Syntax is ExpressionSyntax written =>
            SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(written).ConvertedType, operation.Type) ? Expr(written) : Unconverted(written),
        _ => Fail<Expr>(operation.Syntax, $"this part of a query expression ({operation.Kind})", new Const(null, HType.Null)),
    };

    /// <summary>A query method's call, which the translation makes (a clause's own calls are its expression's): a static method (an extension method, the source first) or an instance one, its arguments in its parameters' order.</summary>
    Expr QueryCall(IInvocationOperation invocation, SyntaxNode at)
    {
        ImmutableArray<Expr> arguments = [.. invocation.Arguments.OrderBy(a => a.Parameter?.Ordinal ?? 0).Select(a => QueryValue(a.Value, at))];
        return invocation.Instance is { } instance
            ? CallOn(invocation.TargetMethod, QueryValue(instance, at), false, arguments, invocation.Syntax)
            : CallOf(invocation.TargetMethod, null, arguments, invocation.Syntax);
    }

    /// <summary>A conversion Roslyn's translation adds (a source to the IEnumerable&lt;T&gt; a method takes, a rectangular array to IEnumerable): as C# converts.</summary>
    Expr QueryConversion(IConversionOperation conversion, SyntaxNode at)
    {
        var value = QueryValue(conversion.Operand, at);
        if (conversion.Operand.Type is not { } from || conversion.Type is not { } to || SymbolEqualityComparer.Default.Equals(from, to)) return value;
        if (to.SpecialType == SpecialType.System_Object) return ToObject(value, from, conversion.Syntax);
        // A rectangular array (`from int x in grid`, whose Cast takes the non-generic IEnumerable): its object, as RectangularAs converts it.
        if (from is IArrayTypeSymbol { Rank: > 1 } rectangular && RectangularAs(value, rectangular, to, conversion.Syntax) is { } converted) return converted;
        return conversion.Conversion is { IsReference: true } or { IsNumeric: true } or { IsIdentity: true }
            ? new H.Convert(value, Type(to, conversion.Syntax)) { Span = At(conversion.Syntax) }
            : Fail<Expr>(conversion.Syntax, "this conversion in a query expression", value);
    }

    /// <summary>
    /// A query's lambda as a delegate, lifted as a lambda is (Lambda): a function of the range variables or the transparent
    /// identifier, which returns the clause's value; one of a query that captures variables takes the method's closure.
    /// </summary>
    Expr QueryLambda(IAnonymousFunctionOperation lambda, ITypeSymbol delegateType, SyntaxNode at)
    {
        var query = _query!;
        var function = lambda.Symbol;
        var (captured, usesThis) = FunctionCaptures(query);
        var closed = _takesClosure.Contains(query);
        var around = closed ? ClosureAt(query.Parent!) : null;
        if (captured.Any(s => !_closureOf.ContainsKey(s)) || closed && around is null)
            return Fail<Expr>(query, "a query expression that captures variables", new Const(null, HType.Null));
        if (lambda.Body.Operations is not [IReturnOperation { ReturnedValue: { } returned }])
            return Fail<Expr>(lambda.Syntax, "this query clause", new Const(null, HType.Null));
        var outer = OutermostOf(function);
        var receiver = !outer.IsStatic && usesThis;
        if (receiver && IsProgramStruct(outer.ContainingType)) return Fail<Expr>(query, "a query expression that uses this in a struct", new Const(null, HType.Null));
        var name = $"{CSharpFrontend.NameOf(outer)}.query@{query.SpanStart}.{_queryLambdas++}";
        var lifted = Lifted(query, around);
        lifted._query = query;
        lifted._queryLambdas = _queryLambdas;
        lifted._queryFunction = function;
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        if (receiver && !closed) parameters.Add(new Parameter(This, Type(outer.ContainingType, query)));
        if (around is not null) parameters.Add(new Parameter(ClosureName, new ArrayType(around.Type)));
        foreach (var p in function.Parameters) parameters.Add(new Parameter(QueryParameterName(p), Type(p.Type, query)));
        var body = H.Block.Of(new H.Return(lifted.QueryValue(returned, lambda.Syntax)) { Span = At(lambda.Syntax) });
        var f = new Function(name, receiver && !closed ? FunctionKind.Instance : FunctionKind.Static, receiver && !closed ? ClassName(outer.ContainingType) : null,
            parameters.ToImmutable(), Type(function.ReturnType, query), [.. lifted._locals], body)
        {
            Span = At(lambda.Syntax),
            TypeParameters = TypeParametersOf([.. receiver && !closed ? [] : AllTypeParameters(outer.ContainingType), .. EnclosingTypeParameters(function)], query),
        };
        _queryLambdas = lifted._queryLambdas;
        if (lifted._failed) _failed = true;
        else LiftedFunctions.Add(f);
        LiftedFunctions.AddRange(lifted.LiftedFunctions);
        var target = closed ? ClosureFrom(around, around!, query) : receiver ? ThisRef(query) : null;
        return new MakeDelegate(name, target, Type(delegateType, at))
            { Span = At(lambda.Syntax), TypeArguments = [.. TypeArgumentsOf(outer.ContainingType, query), .. EnclosingTypeParameters(function).Select(p => (HType)new TypeParameterType(p.Name))] };
    }

    /// <summary>The variables of the methods around a query that its clauses use, in declaration order, and whether they use `this`.</summary>
    (List<ISymbol> Captured, bool UsesThis) QueryCaptures(QueryExpressionSyntax query)
    {
        var read = ReadOrWritten(query);
        var captured = read.Where(s => s is ILocalSymbol or IParameterSymbol { IsThis: false } && !s.Locations.Any(l => query.Span.Contains(l.SourceSpan)) && !ThroughThis(s, query))
            .Distinct(SymbolEqualityComparer.Default).OrderBy(s => s.Locations.FirstOrDefault()?.SourceSpan.Start ?? 0).ToList();
        var usesThis = read.Any(s => s is IParameterSymbol { IsThis: true } || ThroughThis(s, query)) || query.DescendantNodes().Any(n => n is ThisExpressionSyntax or BaseExpressionSyntax)
            || CallsWithReceiver(query);
        return (captured, usesThis);
    }

    /// <summary>
    /// The struct of an anonymous type, by its name (AnonymousPrefix and its property names): its fields, of its type
    /// parameters, and C#'s Equals, GetHashCode and ToString as the overrides of object's methods its boxes' VMT calls.
    /// </summary>
    internal static (StructDef Struct, ImmutableArray<Function> Functions) AnonymousStruct(string name, Compilation compilation)
    {
        var names = name[AnonymousPrefix.Length..^1] is { Length: > 0 } list ? list.Split(", ") : [];
        var typeParameters = names.Select((_, i) => new TypeParameterDef($"$T{i}")).ToImmutableArray();
        var self = new StructType(name) { TypeArguments = [.. typeParameters.Select(p => (HType)new TypeParameterType(p.Name))] };
        var fields = names.Select((n, i) => new Field(n, new TypeParameterType($"$T{i}"))).ToImmutableArray();
        var receiver = new Parameter(This, self) { ByRef = true };
        Expr Of(Expr instance, Field f) => new FieldRef(instance, name, f.Name);
        var root = compilation.GetSpecialType(SpecialType.System_Object).GetMembers().OfType<IMethodSymbol>().Where(NativeCore.IsObjectMethod).ToList();
        var equality = compilation.GetTypeByMetadataName("NativeCore.Equality")!;
        var same = CSharpFrontend.NameOf(equality.GetMembers("Same").OfType<IMethodSymbol>().First());
        var hash = CSharpFrontend.NameOf(equality.GetMembers("Hash").OfType<IMethodSymbol>().First());
        var hole = CSharpFrontend.NameOf(compilation.GetTypeByMetadataName("NativeCore.Formatting")!.GetMembers("Hole").OfType<IMethodSymbol>().First());

        // Equals: a box of the same struct whose properties equal these, each by EqualityComparer<T>.Default.
        var other = new LocalRef("$other");
        var obj = new ParamRef("obj");
        Expr equal = new Const(true, HType.Bool);
        foreach (var f in fields)
            equal = new Binary(BinaryOp.LogicalAnd, equal, new Call(same, [Of(new ParamRef(This), f), Of(other, f)]) { TypeArguments = [f.Type] });
        var equals = new Function($"{name}.Equals(object)", FunctionKind.Instance, name, [receiver, new Parameter("obj", HType.Object)], HType.Bool,
            [new Local(other.Name, self)], H.Block.Of(
                new If(new Unary(UnaryOp.Not, new TypeTest(obj, self)), H.Block.Of(new H.Return(new Const(false, HType.Bool))), null),
                new Assign(other, new Unbox(obj, self)),
                new H.Return(equal)));

        // GetHashCode: the compiler's seed of the names' backing fields (FNV hashes, mixed), then each property's hash.
        const int factor = -1521134295;
        int seed = 0;
        foreach (var n in names) seed = unchecked(seed * factor + Fnv("<" + n + ">i__Field"));
        Expr hashed = new Const(seed, HType.I32);
        foreach (var f in fields)
            hashed = new Binary(BinaryOp.Add, new Binary(BinaryOp.Mul, hashed, new Const(factor, HType.I32)), new Call(hash, [Of(new ParamRef(This), f)]) { TypeArguments = [f.Type] });
        var hashCode = new Function($"{name}.GetHashCode()", FunctionKind.Instance, name, [receiver], HType.I32, [], H.Block.Of(new H.Return(hashed)));

        // ToString: "{ x = 1, y = 2 }", each value as string.Format writes it (null as nothing).
        Expr text = new Const(names.Length == 0 ? "{ }" : "{ ", HType.String);
        for (int i = 0; i < fields.Length; i++)
        {
            text = new Binary(BinaryOp.Add, text, new Const((i == 0 ? "" : ", ") + fields[i].Name + " = ", HType.String));
            text = new Binary(BinaryOp.Add, text, new Call(hole, [new H.Convert(Of(new ParamRef(This), fields[i]), HType.Object), new Const(0, HType.I32), new Const(null, HType.Null)]));
        }
        if (fields.Length > 0) text = new Binary(BinaryOp.Add, text, new Const(" }", HType.String));
        var toString = new Function($"{name}.ToString()", FunctionKind.Instance, name, [receiver], HType.String, [], H.Block.Of(new H.Return(text)));

        var definition = new StructDef(name, fields)
        {
            TypeParameters = typeParameters,
            RuntimeName = "<>f__AnonymousType`" + names.Length,
            Implementations = [new Implementation(CSharpFrontend.NameOf(root.First(m => m.Name == "Equals")), equals.Name),
                new Implementation(CSharpFrontend.NameOf(root.First(m => m.Name == "GetHashCode")), hashCode.Name),
                new Implementation(CSharpFrontend.NameOf(root.First(m => m.Name == "ToString")), toString.Name)],
        };
        return (definition, [equals, hashCode, toString]);
    }

    /// <summary>Roslyn's FNV-1a hash of a string (Hash.GetFNVHashCode), which C#'s compiler seeds an anonymous type's GetHashCode with.</summary>
    static int Fnv(string text)
    {
        int hash = unchecked((int)2166136261);
        foreach (var c in text) hash = unchecked((hash ^ c) * 16777619);
        return hash;
    }
}
