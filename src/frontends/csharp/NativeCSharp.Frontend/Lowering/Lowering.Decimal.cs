// The lowering's decimals (Lowering.cs).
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
    static bool IsDecimal(ITypeSymbol? t) => t?.SpecialType == SpecialType.System_Decimal;

    /// <summary>A constant's value as a decimal, as C# converts it; null for a constant of another kind.</summary>
    static decimal? DecimalOf(object? constant) => constant switch
    {
        decimal d => d,
        char c => c,
        int or long or sbyte or byte or short or ushort or uint or ulong => System.Convert.ToDecimal(constant),
        _ => null,
    };

    /// <summary>A decimal constant: the core's DecimalValue of its four words, as decimal.GetBits gives them.</summary>
    Expr DecimalConstant(decimal value, SyntaxNode at)
    {
        var bits = decimal.GetBits(value);
        return CoreCall(NativeCore.DecimalName, "FromBits", at, [],
            new Const(bits[0], HType.I32), new Const(bits[1], HType.I32), new Const(bits[2], HType.I32), new Const(bits[3], HType.I32));
    }

    /// <summary>
    /// A numeric conversion to or from decimal: a call of the core's (an integer out of range of the result throws
    /// OverflowException, as decimal's conversions always do); null when neither side is a decimal. A floating-point
    /// value is rounded to its type's significant digits, as .NET's (TO-DO "M6: Binder: Refusals V").
    /// </summary>
    Expr? DecimalConversion(Expr value, ITypeSymbol? from, ITypeSymbol? to, SyntaxNode at)
    {
        if (from is null || to is null || IsDecimal(from) == IsDecimal(to)) return null;
        if (from is INamedTypeSymbol { EnumUnderlyingType: { } fromUnderlying }) from = fromUnderlying;
        if (to is INamedTypeSymbol { EnumUnderlyingType: { } toUnderlying }) to = toUnderlying;
        if (IsDecimal(to))
            return from.SpecialType switch
            {
                SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_Int32 or SpecialType.System_Int64 =>
                    CoreCall(NativeCore.DecimalName, "FromInt64", at, [], new H.Convert(value, HType.I64) { Span = At(at) }),
                SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_Char =>
                    CoreCall(NativeCore.DecimalName, "FromUInt64", at, [], new H.Convert(value, HType.U64) { Span = At(at) }),
                SpecialType.System_Double => CoreCall(NativeCore.DecimalName, "FromDouble", at, [], value),
                SpecialType.System_Single => CoreCall(NativeCore.DecimalName, "FromSingle", at, [], value),
                _ => Fail<Expr>(at, "this conversion to decimal", new Default(DecimalType)),
            };
        var method = to.SpecialType switch
        {
            SpecialType.System_SByte => "ToSByte", SpecialType.System_Byte => "ToByte", SpecialType.System_Int16 => "ToInt16",
            SpecialType.System_UInt16 => "ToUInt16", SpecialType.System_Int32 => "ToInt32", SpecialType.System_UInt32 => "ToUInt32",
            SpecialType.System_Int64 => "ToInt64", SpecialType.System_UInt64 => "ToUInt64", SpecialType.System_Char => "ToChar",
            SpecialType.System_Double => "ToDouble", SpecialType.System_Single => "ToSingle",
            _ => null,
        };
        return method is null ? Fail<Expr>(at, "this decimal conversion", value) : CoreCall(NativeCore.DecimalName, method, at, [], value);
    }

    /// <summary>
    /// decimal?'s lifted operators as C# lifts them (TO-DO "Native C#: Lifted decimal Operators"): == and != with null test for a
    /// value; == is true where both have none or both have equal values; the relations are false where either has none; the
    /// arithmetic is none where either has none, else the core's on the two values, wrapped. Both operands are evaluated, left first.
    /// </summary>
    Expr LiftedDecimal(BinaryOp op, BinaryExpressionSyntax b)
    {
        if (op is BinaryOp.Eq or BinaryOp.Ne && (IsNullLiteral(b.Left) || IsNullLiteral(b.Right)))
        {
            var present = new HasValue(Expr(IsNullLiteral(b.Left) ? b.Right : b.Left)) { Span = At(b) };
            return op == BinaryOp.Ne ? present : new Unary(UnaryOp.Not, present) { Span = At(b) };
        }
        var nullableDecimal = model.Compilation.GetSpecialType(SpecialType.System_Nullable_T).Construct(model.Compilation.GetSpecialType(SpecialType.System_Decimal));
        // An operand C# did not convert to decimal? (a decimal beside a decimal?) is wrapped here.
        Expr Operand(ExpressionSyntax e) => NullableOf(model.GetTypeInfo(e).ConvertedType) is null ? new MakeNullable(Expr(e)) { Span = At(e) } : Expr(e);
        var left = new LocalRef(Temporary(nullableDecimal, b.Left)) { Span = At(b) };
        var right = new LocalRef(Temporary(nullableDecimal, b.Right)) { Span = At(b) };
        Expr hasLeft = new HasValue(left) { Span = At(b) }, hasRight = new HasValue(right) { Span = At(b) };
        Expr valueLeft = new ValueOf(left, false) { Span = At(b) }, valueRight = new ValueOf(right, false) { Span = At(b) };
        Expr result = op switch
        {
            BinaryOp.Eq or BinaryOp.Ne => new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Eq, hasLeft, hasRight) { Span = At(b) },
                new Binary(BinaryOp.LogicalOr, new Unary(UnaryOp.Not, hasLeft) { Span = At(b) }, DecimalBinary(BinaryOp.Eq, valueLeft, valueRight, b)) { Span = At(b) }) { Span = At(b) },
            BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge => new Binary(BinaryOp.LogicalAnd,
                new Binary(BinaryOp.LogicalAnd, hasLeft, hasRight) { Span = At(b) }, DecimalBinary(op, valueLeft, valueRight, b)) { Span = At(b) },
            _ => new Conditional(new Binary(BinaryOp.LogicalAnd, hasLeft, hasRight) { Span = At(b) },
                new MakeNullable(DecimalBinary(op, valueLeft, valueRight, b)) { Span = At(b) }, new Default(Type(nullableDecimal, b)) { Span = At(b) }) { Span = At(b) },
        };
        if (op == BinaryOp.Ne) result = new Unary(UnaryOp.Not, result) { Span = At(b) };
        return new Sequence([new Assign(left, Operand(b.Left)) { Span = At(b) }, new Assign(right, Operand(b.Right)) { Span = At(b) }], result) { Span = At(b) };
    }

    /// <summary>A decimal operator: the core's arithmetic, or its comparison of the two against 0.</summary>
    Expr DecimalBinary(BinaryOp op, Expr left, Expr right, SyntaxNode at) => op switch
    {
        BinaryOp.Add => CoreCall(NativeCore.DecimalName, "Add", at, [], left, right),
        BinaryOp.Sub => CoreCall(NativeCore.DecimalName, "Subtract", at, [], left, right),
        BinaryOp.Mul => CoreCall(NativeCore.DecimalName, "Multiply", at, [], left, right),
        BinaryOp.Div => CoreCall(NativeCore.DecimalName, "Divide", at, [], left, right),
        BinaryOp.Rem => CoreCall(NativeCore.DecimalName, "Remainder", at, [], left, right),
        BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge =>
            new Binary(op, CoreCall(NativeCore.DecimalName, "Compare", at, [], left, right), new Const(0, HType.I32)) { Span = At(at) },
        _ => Fail<Expr>(at, "this operator on decimals", left),
    };
}
