// The lowering's collection expressions (Lowering.cs).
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
    /// A collection expression (TO-DO "M6: Expressions II"): for an array, the array of its elements; for a span, a span
    /// over that array; for a class with a constructor and Add, the object made by its constructor, then its Add of each
    /// element in order. Spreads and other targets are refused.
    /// </summary>
    Expr CollectionExpression(CollectionExpressionSyntax collection)
    {
        // A cast's operand (`(uint[])[0u, .. path]`) is converted by the cast, which names its target (TO-DO "Self-Hosting: Constructs the Compiler Uses").
        var target = model.GetTypeInfo(collection).ConvertedType is { TypeKind: not TypeKind.Error } converted && collection.Parent is not CastExpressionSyntax ? converted
            : collection.Parent is CastExpressionSyntax cast ? model.GetTypeInfo(cast).Type : model.GetTypeInfo(collection).ConvertedType;
        // One of a T? (`return [];` of an ImmutableArray<T>?): the T's, wrapped (TO-DO "Self-Hosting: The Gaps").
        return NullableOf(target) is { } valueTarget ? new MakeNullable(CollectionOf(collection, valueTarget)) { Span = At(collection) } : CollectionOf(collection, target);
    }

    /// <summary>A collection expression made as its target type.</summary>
    Expr CollectionOf(CollectionExpressionSyntax collection, ITypeSymbol? target)
    {
        if (collection.Elements.Any(x => x is SpreadElementSyntax)) return SpreadCollection(collection, target);
        if (collection.Elements.Any(x => x is not ExpressionElementSyntax)) return Fail(collection, "this collection expression element", new Const(null, HType.Null));
        var values = collection.Elements.Cast<ExpressionElementSyntax>().Select(x => x.Expression).ToList();
        if (Made(collection, target) is { } fromArray) return fromArray.Finish(ArrayOf(fromArray.Items, values, collection));
        switch (target)
        {
            case INamedTypeSymbol { TypeKind: TypeKind.Class } made when model.GetOperation(collection) is ICollectionExpressionOperation
                { ConstructMethod: IMethodSymbol { MethodKind: MethodKind.Constructor, Parameters.IsEmpty: true } constructor }
                && (IsProgramClass(made) || NativeCore.Defines(constructor) && IsNativeClass(made)) && !(constructor.IsExtern && NativeCore.IsCore(constructor)):
            {
                var held = Temporary(made, collection);
                var filling = new List<Stmt>();
                foreach (var value in values)
                {
                    // An element without a type of its own (a lambda, a method group, null) takes the one C# converts it to (TO-DO
                    // "Native C#: A Collection Expression of Lambdas").
                    var valueType = model.GetTypeInfo(value).Type ?? model.GetTypeInfo(value).ConvertedType;
                    if (made.GetMembers("Add").OfType<IMethodSymbol>().FirstOrDefault(m => !m.IsStatic && m.Parameters.Length == 1
                        && valueType is not null && model.Compilation.ClassifyConversion(valueType, m.Parameters[0].Type).IsImplicit) is not { } add)
                        return Fail(value, "this collection expression element", new Const(null, HType.Null));
                    filling.Add(new ExprStmt(CallOn(add, new LocalRef(held), false, [Expr(value)], value)) { Span = At(value) });
                }
                // Freed should an element or an Add throw (Building; TO-DO "Native C#: An Initializer That Throws Frees What It Made").
                var (statements, complete) = Building(held, made, new Assign(new LocalRef(held), new New(ClassName(made), CSharpFrontend.NameOf(constructor), [])
                    { Span = At(collection), TypeArguments = TypeArgumentsOf(made, collection) }) { Span = At(collection) }, filling, collection);
                return new Sequence([.. statements], complete) { Span = At(collection) };
            }
            default:
                return Fail(collection, "a collection expression of this type", new Const(null, HType.Null));
        }
    }

    /// <summary>
    /// How a collection expression's items become its target when they are an array first: the array itself, a span of
    /// it, or the argument of a builder method (C#'s [CollectionBuilder]: ImmutableArray&lt;T&gt;'s Create of a
    /// ReadOnlySpan&lt;T&gt;; TO-DO "M6: Binder: ImmutableArray"). Null for a target made otherwise.
    /// </summary>
    sealed record ArrayMade(IArrayTypeSymbol Items, Func<Expr, Expr> Finish);

    ArrayMade? Made(CollectionExpressionSyntax collection, ITypeSymbol? target)
    {
        switch (target)
        {
            case IArrayTypeSymbol { Rank: 1 } array:
                return new(array, items => items);
            case INamedTypeSymbol { Name: "ReadOnlySpan" or "Span", TypeArguments: [var element] } span when span.ContainingNamespace.ToDisplayString() == "System":
            {
                var spanArray = model.Compilation.CreateArrayTypeSymbol(element);
                return new(spanArray, items => SpanConversion(items, spanArray, span, collection));
            }
            // IEnumerable<T>, IReadOnlyCollection<T> and IReadOnlyList<T>: the array, which implements them natively (C# makes
            // a read-only type of its own); ICollection<T> and IList<T>: a List<T> of the items, as C# makes (TO-DO "M6: Binder: foreach and Collection Expressions II").
            case INamedTypeSymbol { TypeKind: TypeKind.Interface, TypeArguments: [var readElement] } readOnly
                when readOnly.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_IEnumerable_T or SpecialType.System_Collections_Generic_IReadOnlyCollection_T
                    or SpecialType.System_Collections_Generic_IReadOnlyList_T && IsNativeInterface(readOnly):
                return new(model.Compilation.CreateArrayTypeSymbol(readElement), items => new H.Convert(items, Type(readOnly, collection)) { Span = At(collection) });
            case INamedTypeSymbol { TypeKind: TypeKind.Interface, TypeArguments: [var listElement] } mutable
                when mutable.OriginalDefinition.SpecialType is SpecialType.System_Collections_Generic_ICollection_T or SpecialType.System_Collections_Generic_IList_T
                    && IsNativeInterface(mutable) && model.Compilation.Assembly.GetTypeByMetadataName("System.Collections.Generic.List`1") is { } listDefinition:
            {
                var listType = listDefinition.Construct(listElement);
                var fromItems = listType.InstanceConstructors.First(c => c.Parameters is [{ Type.OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T }]);
                var enumerable = model.Compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T).Construct(listElement);
                return new(model.Compilation.CreateArrayTypeSymbol(listElement), items => new H.Convert(
                    new New(ClassName(listType), CSharpFrontend.NameOf(fromItems), [new H.Convert(items, Type(enumerable, collection)) { Span = At(collection) }])
                        { Span = At(collection), TypeArguments = TypeArgumentsOf(listType, collection) }, Type(mutable, collection)) { Span = At(collection) });
            }
            case INamedTypeSymbol when model.GetOperation(collection) is ICollectionExpressionOperation
                { ConstructMethod: IMethodSymbol { IsStatic: true, Parameters: [{ Type: INamedTypeSymbol { Name: "ReadOnlySpan", TypeArguments: [var item] } builderSpan }] } builder }:
            {
                var itemsArray = model.Compilation.CreateArrayTypeSymbol(item);
                return new(itemsArray, items => CallOn(builder, null, false, [SpanConversion(items, itemsArray, builderSpan, collection)], collection));
            }
            default:
                return null;
        }
    }

    /// <summary>
    /// A collection expression with spreads (`[x, .. items]`): its items gathered in order in a list of the core's, a
    /// spread of an array or of an ImmutableArray&lt;T&gt; item by item (NativeCore.CollectionExpressions), one of a class
    /// through the list's AddRange; then the list's array, the list freed, made the target as Made says; or, for a class
    /// made by its constructor without parameters that is an ICollection&lt;T&gt; (a List&lt;T&gt;, a HashSet&lt;T&gt;), a new one with
    /// the items added in order (TO-DO "Self-Hosting: Constructs the Compiler Uses").
    /// </summary>
    Expr SpreadCollection(CollectionExpressionSyntax collection, ITypeSymbol? target)
    {
        var made = Made(collection, target);
        var collected = made is null && target is INamedTypeSymbol { TypeKind: TypeKind.Class } madeClass && model.GetOperation(collection) is ICollectionExpressionOperation
            { ConstructMethod: IMethodSymbol { MethodKind: MethodKind.Constructor, Parameters.IsEmpty: true } classConstructor }
            && (IsProgramClass(madeClass) || NativeCore.Defines(classConstructor) && IsNativeClass(madeClass)) && !(classConstructor.IsExtern && NativeCore.IsCore(classConstructor))
            && madeClass.AllInterfaces.FirstOrDefault(i => i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_ICollection_T) is { } collectionInterface
            && IsNativeInterface(collectionInterface)
            ? (Class: madeClass, Constructor: classConstructor, Interface: collectionInterface) : default;
        if (made is null && collected.Class is null || model.Compilation.Assembly.GetTypeByMetadataName("System.Collections.Generic.List`1") is not { } listDefinition)
            return Fail(collection, "a spread into a collection expression of this type", new Const(null, HType.Null));
        var element = made?.Items.ElementType ?? collected.Interface.TypeArguments[0];
        var listType = listDefinition.Construct(element);
        var constructor = listType.InstanceConstructors.First(c => c.Parameters.IsEmpty);
        IMethodSymbol Method(string name, int parameters) => listType.GetMembers(name).OfType<IMethodSymbol>().First(m => m.Parameters.Length == parameters
            && (name != "AddRange" || m.Parameters[0].Type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T));
        var list = new LocalRef(Temporary(listType, collection)) { Span = At(collection) };
        var gathering = new Assign(list, new New(ClassName(listType), CSharpFrontend.NameOf(constructor), [])
            { Span = At(collection), TypeArguments = TypeArgumentsOf(listType, collection) }) { Span = At(collection) };
        // The items gathered into the list, which is freed should one of them throw (Building; TO-DO "Native C#: An Initializer That Throws Frees What It Made").
        var statements = new List<Stmt>();
        // The helpers' type argument, as an argument: an enum keeps its identity, as the list's does (TO-DO "M6: Binder: the Platform's Stages").
        var elementType = ImmutableArray.Create(TypeArgument(element, collection));
        foreach (var e in collection.Elements)
            switch (e)
            {
                case ExpressionElementSyntax item:
                    statements.Add(new ExprStmt(CallOn(Method("Add", 1), list, false, [Expr(item.Expression)], item)) { Span = At(item) });
                    break;
                case SpreadElementSyntax spread when model.GetTypeInfo(spread.Expression).Type is { } spreadType:
                    var operand = Expr(spread.Expression);
                    // An array of a derived element type: the same array as one of the items' type (covariance).
                    if (spreadType is IArrayTypeSymbol { Rank: 1, ElementType: var derived } && !SymbolEqualityComparer.Default.Equals(derived, element) && Covariant(derived, element))
                    {
                        spreadType = model.Compilation.CreateArrayTypeSymbol(element);
                        operand = new H.Convert(operand, Type(spreadType, spread)) { Span = At(spread) };
                    }
                    if (spreadType is IArrayTypeSymbol { Rank: 1 } spreadArray && SymbolEqualityComparer.Default.Equals(spreadArray.ElementType, element))
                        statements.Add(new ExprStmt(CoreCall("NativeCore.CollectionExpressions", "AddArray", spread, elementType, list, operand)) { Span = At(spread) });
                    else if (spreadType is INamedTypeSymbol { Name: "ImmutableArray", TypeArguments: [var immutableElement] } immutable && NativeCore.IsCore(immutable.OriginalDefinition)
                        && SymbolEqualityComparer.Default.Equals(immutableElement, element))
                        statements.Add(new ExprStmt(CoreCall("NativeCore.CollectionExpressions", "AddImmutableArray", spread, elementType, list, operand)) { Span = At(spread) });
                    else if (spreadType is INamedTypeSymbol { Name: "ReadOnlySpan" or "Span", TypeArguments: [var spanElement] } span && NativeCore.IsCore(span.OriginalDefinition)
                        && SymbolEqualityComparer.Default.Equals(spanElement, element))
                        statements.Add(new ExprStmt(CoreCall("NativeCore.CollectionExpressions", "Add" + span.Name, spread, elementType, list, operand)) { Span = At(spread) });
                    // A class's, an interface's, and a struct's that is an IEnumerable<T> of the items by C#'s implicit conversion (a
                    // SeparatedSyntaxList; TO-DO "Self-Hosting: Constructs the Compiler Uses").
                    else if (spreadType.TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.Struct
                        && model.Compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T).Construct(element) is var sequence
                        && model.Compilation.ClassifyConversion(spreadType, sequence) is { IsImplicit: true, IsReference: true } or { IsImplicit: true, IsBoxing: true } or { IsIdentity: true })
                    {
                        var converted = SymbolEqualityComparer.Default.Equals(spreadType, sequence) ? operand : new H.Convert(operand, Type(sequence, spread)) { Span = At(spread) };
                        statements.Add(new ExprStmt(CallOn(Method("AddRange", 1), list, false, [converted], spread)) { Span = At(spread) });
                    }
                    else return Fail(spread, "a spread of this type", new Const(null, HType.Null));
                    break;
                default:
                    return Fail(e, "this collection expression element", new Const(null, HType.Null));
            }
        var (gathered, items) = Building(list.Name, listType, gathering, statements, collection);
        if (made is not null)
            return new Sequence([.. gathered], made.Finish(CoreCall("NativeCore.CollectionExpressions", "ToArrayFreeing", collection, elementType, items))) { Span = At(collection) };
        // The class made and given the items, freed should an Add throw (AddFreeing frees the list however it ends).
        var result = new LocalRef(Temporary(collected.Class, collection)) { Span = At(collection) };
        var adding = new List<Stmt> { new ExprStmt(CoreCall("NativeCore.CollectionExpressions", "AddFreeing", collection, elementType,
            new H.Convert(result, Type(collected.Interface, collection)) { Span = At(collection) }, items)) { Span = At(collection) } };
        var (filled, complete) = Building(result.Name, collected.Class, new Assign(result, new New(ClassName(collected.Class), CSharpFrontend.NameOf(collected.Constructor), [])
            { Span = At(collection), TypeArguments = TypeArgumentsOf(collected.Class, collection) }) { Span = At(collection) }, adding, collection);
        return new Sequence([.. gathered, .. filled], complete) { Span = At(collection) };
    }
}
