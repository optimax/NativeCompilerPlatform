// The lowering's conversions (Lowering.cs): casts, checked conversions and operations, and conversions by variance.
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
    /// <summary>A call of a static method of the core's source, by its class and name.</summary>
    /// <summary>
    /// A conversion by variance whose type argument changes its representation natively, a class's reference to an
    /// interface's or the reverse (TO-DO "M6: Variance Across Representations"): a call of the core's adapter of the interface
    /// (NativeCore.Variance), which converts each element as it passes, with the source as its own construction of the
    /// interface; null for an interface the core has no adapter of, or a source without such a construction.
    /// </summary>
    Expr? VariantConversion(Expr lowered, INamedTypeSymbol from, INamedTypeSymbol to, SyntaxNode at)
    {
        string? adapter = to.OriginalDefinition.ToDisplayString() switch
        {
            "System.Collections.Generic.IEnumerable<T>" => "Enumerable",
            "System.Collections.Generic.IReadOnlyCollection<T>" => "ReadOnlyCollection",
            "System.Collections.Generic.IReadOnlyList<T>" => "ReadOnlyList",
            "System.Collections.Generic.IEqualityComparer<T>" => "EqualityComparer",
            "System.Collections.Generic.IComparer<T>" => "Comparer",
            _ => null,
        };
        if (adapter is null) return null;
        IEnumerable<INamedTypeSymbol> constructions = SymbolEqualityComparer.Default.Equals(from.OriginalDefinition, to.OriginalDefinition) ? [from] : from.AllInterfaces;
        var own = constructions.FirstOrDefault(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, to.OriginalDefinition)
            && model.Compilation.ClassifyCommonConversion(i, to).IsImplicit);
        if (own is null) return null;
        var source = SymbolEqualityComparer.Default.Equals(own, from) ? lowered : new H.Convert(lowered, Type(own, at)) { Span = At(at) };
        return CoreCall("NativeCore.Variance", adapter, at, [TypeArgument(own.TypeArguments[0], at), TypeArgument(to.TypeArguments[0], at)], source);
    }

    /// <summary>
    /// A cast's own conversion: Roslyn's GetConversion of a cast whose value is converted again (an int cast passed as an
    /// object) gives that later conversion instead.
    /// </summary>
    Conversion CastConversion(CastExpressionSyntax cast) =>
        model.GetTypeInfo(cast).Type is { } to ? model.ClassifyConversion(cast.Expression, to, isExplicitInSource: true) : default;

    /// <summary>A cast's own conversion operation, inside the implicit conversion of its value that Roslyn puts around it.</summary>
    IConversionOperation? OwnConversion(CastExpressionSyntax cast) => model.GetOperation(cast) switch
    {
        IConversionOperation { IsImplicit: true, Operand: IConversionOperation { IsImplicit: false } own } => own,
        IConversionOperation own => own,
        _ => null,
    };

    /// <summary>Whether an event is field-like (declared without accessors), so that its class holds its delegate.</summary>
    static bool IsFieldLike(IEventSymbol ev) => ev.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is VariableDeclaratorSyntax);

    bool IsImplicitReference(ITypeSymbol from, ITypeSymbol to) =>
        from.IsReferenceType && to.IsReferenceType && model.Compilation.ClassifyConversion(from, to) is { IsImplicit: true, IsReference: true };

    /// <summary>
    /// A checked conversion of a value to an integral type or an enum (TO-DO "Native C#: Checked Conversions"): the core's
    /// To&lt;T&gt;From&lt;Int64|UInt64|Double&gt; (NativeCore.Checked) of the value widened to long, ulong or double, which throws
    /// .NET's OverflowException where it does not fit, converted to an enum or a native integer after. Null where no check
    /// is needed (to a floating-point type) or the decimal conversion does it (from or to decimal, which throws in either
    /// context).
    /// </summary>
    Expr? CheckedConversion(Expr value, ITypeSymbol? from, ITypeSymbol? to, SyntaxNode at)
    {
        if (from is null || to is null) return null;
        var target = to;
        if (from is INamedTypeSymbol { EnumUnderlyingType: { } fromUnderlying }) from = fromUnderlying;
        if (to is INamedTypeSymbol { EnumUnderlyingType: { } toUnderlying }) to = toUnderlying;
        var name = to.SpecialType switch
        {
            SpecialType.System_SByte => "SByte", SpecialType.System_Byte => "Byte", SpecialType.System_Int16 => "Int16",
            SpecialType.System_UInt16 => "UInt16", SpecialType.System_Char => "Char", SpecialType.System_Int32 => "Int32",
            SpecialType.System_UInt32 => "UInt32", SpecialType.System_Int64 or SpecialType.System_IntPtr => "Int64",
            SpecialType.System_UInt64 or SpecialType.System_UIntPtr => "UInt64",
            _ => null,
        };
        (string Kind, HType Wide)? source = from.SpecialType switch
        {
            SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_IntPtr => ("Int64", HType.I64),
            SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_UIntPtr
                or SpecialType.System_Char => ("UInt64", HType.U64),
            SpecialType.System_Single or SpecialType.System_Double => ("Double", HType.F64),
            _ => null,
        };
        if (name is null || source is not { } wide) return null;
        Expr result = CoreCall(NativeCore.CheckedName, $"To{name}From{wide.Kind}", at, [], new H.Convert(value, wide.Wide) { Span = At(at) });
        return SymbolEqualityComparer.Default.Equals(target, to) && to.SpecialType is not (SpecialType.System_IntPtr or SpecialType.System_UIntPtr)
            ? result : new H.Convert(result, Type(target, at)) { Span = At(at) };
    }

    /// <summary>
    /// Whether code is in a checked context: the nearest checked or unchecked expression or block around it decides, and
    /// outside any, the compilation's option.
    /// </summary>
    bool InCheckedContext(SyntaxNode at)
    {
        for (var node = at.Parent; node is not null && node is not MemberDeclarationSyntax; node = node.Parent)
        {
            if (node is CheckedExpressionSyntax expression) return expression.IsKind(SyntaxKind.CheckedExpression);
            if (node is CheckedStatementSyntax block) return block.IsKind(SyntaxKind.CheckedStatement);
        }
        return model.Compilation.Options.CheckOverflow;
    }

    /// <summary>The core's checked +, - or * for a type (NativeCore.Checked): int, uint, long and ulong; null for others.</summary>
    static string? CheckedOperation(BinaryOp op, ITypeSymbol type) =>
        op is BinaryOp.Add or BinaryOp.Sub or BinaryOp.Mul
        && type.SpecialType is SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
            ? (op == BinaryOp.Add ? "Add" : op == BinaryOp.Sub ? "Subtract" : "Multiply") + type.Name
            : null;

    /// <summary>An assignment of a member of an object already evaluated: an object initializer's temporary.</summary>
    Stmt StoreInto(Expr receiver, ISymbol? member, Expr value, SyntaxNode at) => member switch
    {
        // A union's field that shares its first's storage: the value's bits, reinterpreted, stored there.
        IFieldSymbol { IsStatic: false } shared when UnionStorage(shared) is { } storage && IsProgramType(shared.ContainingType) =>
            new Assign(new FieldRef(receiver, ClassName(storage.ContainingType), FieldName(storage)), new BitCast(value, Type(storage.Type, at)) { Span = At(at) }) { Span = At(at) },
        IFieldSymbol { IsStatic: false } f when IsProgramType(f.ContainingType) =>
            new Assign(new FieldRef(receiver, ClassName(f.ContainingType), FieldName(f)), value) { Span = At(at) },
        IPropertySymbol { IsIndexer: false, IsStatic: false } p when Setter(p) is { } setter =>
            new ExprStmt(CallOn(setter, receiver, false, [value], at)) { Span = At(at) },
        _ => Fail<Stmt>(at, "this member initializer", H.Block.Of()),
    };

    /// <summary>
    /// Whether a value of one type is passed as another as it is, the same pointer, as a delegate converted by variance needs
    /// for each of its parameters and its result: the same type, a class's, a string's, an array's or a delegate's reference as
    /// another's, an array as an array only where its elements are so in turn (SameReference: not a Square[] as an IShape[], nor a
    /// rectangular array, the core's struct, as another; TO-DO "Native C#: An Array Whose Elements Change Their Representation
    /// Converted as the Same Array"), or a type parameter's, which the backend checks once it is closed.
    /// </summary>
    bool KeepsRepresentation(ITypeSymbol from, ITypeSymbol to) =>
        Identical(from, to) || from is ITypeParameterSymbol || to is ITypeParameterSymbol || SameReference(from, to);
}
