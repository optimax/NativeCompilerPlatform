// The lowering's indexers, ranges, indices and spans (Lowering.cs).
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
    /// C#'s implicit Index indexer of a string or an array (x[^1]) and Range indexer of a string (s[a..b]): the receiver
    /// in a temporary, then its element at the index's offset in its length, or the core's slice of it, a new string
    /// (NativeCore.Slicing). C# evaluates the receiver, the argument, then the length. An array's slice is the core's
    /// NativeCore.Slicing.SubArray, as .NET's RuntimeHelpers.GetSubArray (IsArraySlice; TO-DO "Native C#: Slicing Arrays").
    /// </summary>
    Expr ImplicitIndexer(ElementAccessExpressionSyntax element, IImplicitIndexerReferenceOperation indexer)
    {
        var receiverType = model.GetTypeInfo(element.Expression).Type;
        var isString = IsString(receiverType);
        if (element.ArgumentList.Arguments is not [{ NameColon: null } argument])
            return Fail<Expr>(element, "this implicit indexer", new Const(0, HType.I32));
        var held = new LocalRef(Temporary(receiverType, element.Expression)) { Span = At(element) };
        var hold = new Assign(held, Expr(element.Expression)) { Span = At(element) };
        // A span or another type with a Length and Slice: its Range indexer is Slice of the range's start and length in its
        // length, the range and the length each read once.
        if (!isString && receiverType is not IArrayTypeSymbol { Rank: 1 } && indexer.IndexerSymbol is IMethodSymbol { Name: "Slice", Parameters.Length: 2 } slice
            && indexer.LengthSymbol is IPropertySymbol { IsStatic: false } sliceLength && Getter(sliceLength) is { } lengthGetter)
        {
            var range = new LocalRef(Temporary(indexer.Argument.Type, argument.Expression)) { Span = At(element) };
            var length = new LocalRef(Temporary(model.Compilation.GetSpecialType(SpecialType.System_Int32), element)) { Span = At(element) };
            return new Sequence([hold, new Assign(range, Expr(argument.Expression)) { Span = At(element) }, new Assign(length, CallOn(lengthGetter, held, false, [], element)) { Span = At(element) }],
                CallOn(slice, held, false, [CoreCall("NativeCore.Slicing", "RangeStart", element, [], range, length), CoreCall("NativeCore.Slicing", "RangeLength", element, [], range, length)], element))
                { Span = At(element) };
        }
        // Another type with a Count or Length and an int indexer: its Index indexer reads both through their accessors.
        if (!isString && receiverType is not IArrayTypeSymbol { Rank: 1 })
            return indexer.LengthSymbol is IPropertySymbol { IsStatic: false } countProperty && Getter(countProperty) is { } count
                && indexer.IndexerSymbol is IPropertySymbol { IsIndexer: true } itemProperty && Getter(itemProperty) is { } item && IsIndex(argument.Expression)
                ? new Sequence([hold], CallOn(item, held, false, [CoreCall("NativeCore.Slicing", "Offset", element, [], Expr(argument.Expression), CallOn(count, held, false, [], element))], element)) { Span = At(element) }
                : Fail<Expr>(element, "this implicit indexer", new Const(0, HType.I32));
        Expr value;
        if (SymbolEqualityComparer.Default.Equals(indexer.Argument.Type, model.Compilation.GetTypeByMetadataName("System.Range")))
        {
            value = isString ? CoreCall("NativeCore.Slicing", "Slice", element, [], held, Expr(argument.Expression))
                : CoreCall("NativeCore.Slicing", "SubArray", element, [Type(((IArrayTypeSymbol)receiverType!).ElementType, element)], held, Expr(argument.Expression));
        }
        else
        {
            var offset = CoreCall("NativeCore.Slicing", "Offset", element, [], Expr(argument.Expression), isString ? new StringLength(held) : new ArrayLength(held));
            value = isString ? new StringChar(held, offset) { Span = At(element) } : new ArrayElement(held, offset) { Span = At(element) };
        }
        return new Sequence([hold], value) { Span = At(element) };
    }

    /// <summary>Whether an index expression is a System.Range (a..b, or a Range value), which slices an array.</summary>
    bool IsRange(ExpressionSyntax index) =>
        SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(index).Type, model.Compilation.GetTypeByMetadataName("System.Range"));

    /// <summary>Whether an index expression is a System.Index (^n, or an Index value), which C# allows on arrays.</summary>
    bool IsIndex(ExpressionSyntax index) =>
        SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(index).Type, model.Compilation.GetTypeByMetadataName("System.Index"));

    /// <summary>
    /// arr[^1] as an assignment's target: the element at the index's offset in the array's length, which reads the array
    /// twice, so the array must be a variable or a field, which the index cannot change.
    /// </summary>
    Expr IndexedTarget(ElementAccessExpressionSyntax element, ExpressionSyntax index) =>
        element.Expression is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax }
            ? new ArrayElement(Expr(element.Expression), CoreCall("NativeCore.Slicing", "Offset", element, [], Expr(index), new ArrayLength(Expr(element.Expression)))) { Span = At(element) }
            : Fail<Expr>(element, "an assignment to an element of a computed array at an index from the end", new Const(0, HType.I32));

    /// <summary>
    /// A new array of constants made a read-only span (`ReadOnlySpan&lt;byte&gt; Table => new byte[] { ... }`): a span over
    /// their bytes (NativeCore.Pointers.ReadOnlySpan), held in an immortal literal two to a char, where C# reads them from
    /// the image's data and nothing is allocated either. A new array at each evaluation made Roslyn's lexer build its
    /// 384-byte CharProperties twice a char natively, about a seventh of reading the core's .nlib (TO-DO "Self-Hosting: The
    /// C# Frontend's Lowering and the Core Natively at Speed"). Null for an array of other elements, of an element that is
    /// not a constant, or a span that is not read-only, which the program may write through.
    /// </summary>
    Expr? ConstantSpan(ExpressionSyntax e, ITypeSymbol from, INamedTypeSymbol to)
    {
        if (to is not { Name: "ReadOnlySpan", TypeArguments: [var element] } || to.ContainingNamespace.ToDisplayString() != "System"
            || from is not IArrayTypeSymbol { Rank: 1 } array || !SymbolEqualityComparer.Default.Equals(array.ElementType, element))
            return null;
        var initializer = e switch
        {
            ArrayCreationExpressionSyntax { Initializer: { } given } => given,
            ImplicitArrayCreationExpressionSyntax implicitly => implicitly.Initializer,
            _ => null,
        };
        var underlying = element is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } enumUnderlying } ? enumUnderlying : element;
        int size = underlying.SpecialType switch
        {
            SpecialType.System_Boolean or SpecialType.System_Byte or SpecialType.System_SByte => 1,
            SpecialType.System_Char or SpecialType.System_Int16 or SpecialType.System_UInt16 => 2,
            SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Single => 4,
            SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Double => 8,
            _ => 0,
        };
        if (initializer is null || size == 0 || initializer.Expressions.Count == 0) return null;
        var items = initializer.Expressions;
        var bytes = new byte[(items.Count * size + 1) & ~1];
        for (int i = 0; i < items.Count; i++)
        {
            if (model.GetConstantValue(items[i]) is not { HasValue: true, Value: { } value }) return null;
            ulong bits = ConstantBits(value, underlying.SpecialType);
            for (int k = 0; k < size; k++) bytes[i * size + k] = (byte)(bits >> (8 * k));
        }
        var units = new char[bytes.Length / 2];
        for (int u = 0; u < units.Length; u++) units[u] = (char)(bytes[2 * u] | bytes[2 * u + 1] << 8);
        var data = new Const(new string(units), HType.String) { Span = At(e) };
        var first = new H.Convert(new AddressOf(new StringChar(data, new Const(0, HType.I32)) { Span = At(e) }) { Span = At(e) }, new PointerType(HType.Void)) { Span = At(e) };
        return CoreCall("NativeCore.Pointers", "ReadOnlySpan", e, [TypeArgument(element, e)], first, new Const(items.Count, HType.I32) { Span = At(e) });
    }

    /// <summary>A constant's bits as an element of the primitive type given holds them, little end first.</summary>
    static ulong ConstantBits(object value, SpecialType type) => type switch
    {
        SpecialType.System_Boolean => (bool)value ? 1UL : 0UL,
        SpecialType.System_Single => (uint)BitConverter.SingleToInt32Bits(System.Convert.ToSingle(value, System.Globalization.CultureInfo.InvariantCulture)),
        SpecialType.System_Double => (ulong)BitConverter.DoubleToInt64Bits(System.Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture)),
        _ => value is sbyte or short or int or long
            ? unchecked((ulong)System.Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture))
            : System.Convert.ToUInt64(value, System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>
    /// C#'s implicit span conversions to the core's spans: an array to Span&lt;T&gt; or ReadOnlySpan&lt;T&gt;, and a
    /// Span&lt;T&gt; to ReadOnlySpan&lt;T&gt;, through the core's implicit operators, and a string to ReadOnlySpan&lt;char&gt;
    /// through MemoryExtensions.AsSpan, as C# calls .NET's. A covariant span conversion has no operator and is refused.
    /// </summary>
    Expr SpanConversion(Expr value, ITypeSymbol from, INamedTypeSymbol to, SyntaxNode at)
    {
        // .NET's span in a .NET signature (string.Format's params ReadOnlySpan<object?>): the core's of its name.
        if (!NativeCore.IsCore(to.OriginalDefinition) && to.ContainingNamespace.ToDisplayString() == "System"
            && model.Compilation.Assembly.GetTypeByMetadataName("System." + to.MetadataName) is { } coreSpan && NativeCore.IsCore(coreSpan))
            to = coreSpan.Construct([.. to.TypeArguments]);
        // The core's span itself (an AsSpan's, for string.Concat or string.GetHashCode of a span): nothing to convert.
        if (SymbolEqualityComparer.Default.Equals(from, to)) return value;
        // An array of a derived element type: first the same array as one of the span's element type (covariance).
        if (from is IArrayTypeSymbol { Rank: 1, ElementType: var derived } && to is { Name: "ReadOnlySpan", TypeArguments: [var spanned] }
            && !SymbolEqualityComparer.Default.Equals(derived, spanned) && Covariant(derived, spanned))
        {
            var viewed = model.Compilation.CreateArrayTypeSymbol(spanned);
            return SpanConversion(new H.Convert(value, Type(viewed, at)) { Span = At(at) }, viewed, to, at);
        }
        var candidates = IsString(from) ? model.Compilation.GetTypeByMetadataName("System.MemoryExtensions")?.GetMembers("AsSpan") ?? []
            : from is INamedTypeSymbol { Name: "Span" } fromSpan ? fromSpan.GetMembers("op_Implicit") : to.GetMembers("op_Implicit");
        return candidates.OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters is [var p] && SymbolEqualityComparer.Default.Equals(p.Type, from)
                && SymbolEqualityComparer.Default.Equals(m.ReturnType, to)) is { } method
            ? CallOn(method, null, false, [value], at)
            : Fail(at, "this span conversion", value);
    }
}
