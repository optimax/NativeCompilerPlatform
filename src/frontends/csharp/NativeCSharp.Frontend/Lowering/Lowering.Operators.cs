// The lowering's operators (Lowering.cs): compound operands, concatenation, shifts, coalescing, lifted and binary operators.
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
    /// <summary>A lowering for a function lifted from this one: the member's closures, its node, and the closure it takes.</summary>
    Lowering Lifted(SyntaxNode function, ScopeClosure? around) => new(model, diagnostics, core)
    {
        _scopes = _scopes,
        _closureOf = _closureOf,
        _takesClosure = _takesClosure,
        _memberClosure = _memberClosure,
        _frame = function,
        _base = around,
    };

    /// <summary>
    /// The value a compound assignment or an increment stores: target op operand. On the narrow kinds (char, sbyte,
    /// byte, short, ushort), C# computes in int and narrows the result back, which the conversions make explicit.
    /// </summary>
    /// <summary>The right operand of a compound assignment: for s += v on a string, the text of v as C# concatenates it.</summary>
    Expr CompoundOperand(AssignmentExpressionSyntax a, BinaryOp op) =>
        op == BinaryOp.Add && IsString(model.GetTypeInfo(a.Left).Type) ? ConcatenationText(a.Right) : Expr(a.Right);

    /// <summary>
    /// An operand of a string concatenation as C# concatenates it: a string as it is (null as nothing), any other value
    /// as its text (TextOf), from its value at its own type, before Roslyn's conversion to object.
    /// </summary>
    Expr ConcatenationText(ExpressionSyntax operand)
    {
        var info = model.GetTypeInfo(operand);
        if (IsString(info.ConvertedType ?? info.Type)) return Expr(operand);
        if (info.Type is not { } type) return new Const("", HType.String) { Span = At(operand) };
        // A double's and a float's text is the core's (TO-DO "M6: Binder: .NET Members III"), and so is a decimal's (TO-DO "M6: Binder: Refusals V").
        if (type.SpecialType is SpecialType.System_Decimal) return DecimalText(Unconverted(operand), operand);
        Expr value = model.GetConstantValue(operand) is { HasValue: true, Value: { } constant }
            ? new Const(constant is string ? constant : ConstantOf(constant, Type(type, operand)), Type(type, operand)) { Span = At(operand) }
            : Unconverted(operand);
        return TextOf(value, type, operand);
    }

    /// <summary>
    /// a &gt;&gt;&gt; n: the bits shifted right with zeros coming in; for a signed type, its unsigned counterpart's shift,
    /// converted back.
    /// </summary>
    Expr UnsignedShift(Expr left, Expr count, PrimitiveType type, SyntaxNode at)
    {
        if (type.IsUnsigned) return new Binary(BinaryOp.Shr, left, count) { Span = At(at) };
        HType unsigned = type.Kind == PrimitiveKind.I64 ? HType.U64 : HType.U32;
        return new H.Convert(new Binary(BinaryOp.Shr, new H.Convert(left, unsigned) { Span = At(at) }, count) { Span = At(at) }, type) { Span = At(at) };
    }

    /// <summary>
    /// a ?? b for references: a in a temporary, then a when it is not null, else b, which may be a throw expression; on a
    /// T?, its value or b. A temporary of a reference lets go of a as its statement has used the value (StatementTemporary).
    /// </summary>
    Expr Coalesce(BinaryExpressionSyntax coalesce)
    {
        var resultType = model.GetTypeInfo(coalesce).Type;
        var leftType = model.GetTypeInfo(coalesce.Left).Type;
        if (NullableOf(leftType) is not null)
        {
            // x ?? y on a T?: its value, or y; or, when y is a T? too, x itself, or y.
            var heldValue = Temporary(leftType, coalesce.Left);
            Expr present = NullableOf(resultType) is not null ? new LocalRef(heldValue) : new ValueOf(new LocalRef(heldValue), false);
            return new Sequence([new Assign(new LocalRef(heldValue), Expr(coalesce.Left)) { Span = At(coalesce) }],
                new Conditional(new HasValue(new LocalRef(heldValue)), present, Expr(coalesce.Right))) { Span = At(coalesce) };
        }
        // A reference made a value by a user-defined conversion when it is not null (SyntaxNode to SyntaxNodeOrToken; TO-DO "M6: Binder: the Rest").
        if (leftType is { IsReferenceType: true } && resultType is { IsValueType: true }
            && model.GetOperation(coalesce) is ICoalesceOperation { ValueConversion: { IsUserDefined: true, MethodSymbol: { } converter } })
        {
            var heldReference = StatementTemporary(leftType, coalesce.Left);
            return new Sequence([new Assign(new LocalRef(heldReference), Expr(coalesce.Left)) { Span = At(coalesce) }],
                new Conditional(new Binary(BinaryOp.Ne, NullComparable(new LocalRef(heldReference), leftType), new Const(null, HType.Null)) { Span = At(coalesce) },
                    UserConversion(converter, new LocalRef(heldReference), leftType, resultType, coalesce), Expr(coalesce.Right)) { Span = At(coalesce) }) { Span = At(coalesce) };
        }
        if (resultType is not { IsReferenceType: true } || leftType is not { IsReferenceType: true })
            return Fail<Expr>(coalesce, "?? on these types", new Const(null, HType.Null));
        // The left, the value where it is not null, held until its statement has used it, either way (StatementTemporary).
        var held = StatementTemporary(leftType, coalesce.Left);
        Expr kept = SymbolEqualityComparer.Default.Equals(leftType, resultType) ? new LocalRef(held) : new H.Convert(new LocalRef(held), Type(resultType, coalesce));
        return new Sequence([new Assign(new LocalRef(held), Expr(coalesce.Left)) { Span = At(coalesce) }],
            new Conditional(new Binary(BinaryOp.Ne, new LocalRef(held), new Const(null, HType.Null)), kept, Expr(coalesce.Right))) { Span = At(coalesce) };
    }

    /// <summary>A pair's operator on its two operands: a user-defined one called (decimal's by the core's arithmetic), string's and the built-in ones as HNIR's.</summary>
    Expr? OperatorOn(IMethodSymbol op, BinaryOp kind, Expr left, Expr right, SyntaxNode at)
    {
        // decimal's operators, which Roslyn reports as built-in.
        if (IsDecimal(op.ContainingType) || IsDecimal(op.Parameters[0].Type)) return DecimalBinary(kind, left, right, at);
        if (op.MethodKind == MethodKind.UserDefinedOperator && !IsString(op.ContainingType))
            return op.ReturnType.SpecialType == SpecialType.System_Boolean ? CallOn(op, null, false, [left, right], at) : null;
        return new Binary(kind, left, right) { Span = At(at) };
    }

    Expr? Lifted(BinaryExpressionSyntax b, BinaryOp op)
    {
        var leftType = model.GetTypeInfo(b.Left).ConvertedType;
        var rightType = model.GetTypeInfo(b.Right).ConvertedType;
        if (NullableOf(leftType) is null && NullableOf(rightType) is null) return null;
        // A user-defined operator of nullable operands (ImmutableArray<T>'s == of two ImmutableArray<T>?) is not lifted:
        // the user-defined case calls it (TO-DO "M6: Binder: ImmutableArray").
        var userOperator = model.GetSymbolInfo(b).Symbol as IMethodSymbol is { MethodKind: MethodKind.UserDefinedOperator } u ? u : null;
        if (userOperator is not null && userOperator.Parameters.Any(p => NullableOf(p.Type) is not null)) return null;
        static bool IsNull(ExpressionSyntax e) => e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.NullLiteralExpression);
        if (op is BinaryOp.Eq or BinaryOp.Ne && (IsNull(b.Left) || IsNull(b.Right)))
        {
            var present = new HasValue(Expr(IsNull(b.Left) ? b.Right : b.Left)) { Span = At(b) };
            return op == BinaryOp.Ne ? present : new Unary(UnaryOp.Not, present) { Span = At(b) };
        }
        // A user-defined == or != lifted over two values (TO-DO "Self-Hosting: Constructs the Compiler Uses"), as C# lifts it:
        // equal when neither has a value, unequal when one has, else the operator on the values.
        if (userOperator is not null)
        {
            if (op is not (BinaryOp.Eq or BinaryOp.Ne) || NullableOf(leftType) is null || !SymbolEqualityComparer.Default.Equals(leftType, rightType))
                return Fail<Expr>(b, "a lifted user-defined operator", new Const(false, HType.Bool));
            var heldLeft = new LocalRef(Temporary(leftType, b.Left)) { Span = At(b) };
            var heldRight = new LocalRef(Temporary(rightType, b.Right)) { Span = At(b) };
            Expr leftHas = new HasValue(heldLeft) { Span = At(b) };
            var called = CallOn(userOperator, null, false, [new ValueOf(heldLeft, false) { Span = At(b) }, new ValueOf(heldRight, false) { Span = At(b) }], b);
            var equalNone = op == BinaryOp.Eq;
            Expr lifted = new Conditional(new Binary(BinaryOp.Eq, leftHas, new HasValue(heldRight) { Span = At(b) }) { Span = At(b) },
                new Conditional(leftHas, called, new Const(equalNone, HType.Bool)) { Span = At(b) }, new Const(!equalNone, HType.Bool)) { Span = At(b) };
            return new Sequence([new Assign(heldLeft, Expr(b.Left)) { Span = At(b) }, new Assign(heldRight, Expr(b.Right)) { Span = At(b) }], lifted) { Span = At(b) };
        }
        if (NullableOf(leftType) is not { } value || !SymbolEqualityComparer.Default.Equals(leftType, rightType)) return null;
        if (value.SpecialType == SpecialType.System_Boolean && op is BinaryOp.And or BinaryOp.Or or BinaryOp.Xor)
        {
            // bool?'s &, | and ^, both operands evaluated, left first (TO-DO "Native C#: bool?'s Three-Valued Logic").
            var heldLeft = new LocalRef(Temporary(leftType, b.Left)) { Span = At(b) };
            var heldRight = new LocalRef(Temporary(rightType, b.Right)) { Span = At(b) };
            return new Sequence([new Assign(heldLeft, Expr(b.Left)) { Span = At(b) }, new Assign(heldRight, Expr(b.Right)) { Span = At(b) }],
                ThreeValued(op, heldLeft, heldRight, (NullableType)Type(leftType, b), b)) { Span = At(b) };
        }
        var nullable = (NullableType)Type(leftType, b);
        var left = Temporary(leftType, b.Left);
        var right = Temporary(rightType, b.Right);
        Expr l = new LocalRef(left), r = new LocalRef(right);
        Expr hasLeft = new HasValue(l), hasRight = new HasValue(r), valueLeft = new ValueOf(l, false), valueRight = new ValueOf(r, false);
        Expr result = op switch
        {
            BinaryOp.Eq or BinaryOp.Ne => new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Eq, hasLeft, hasRight),
                new Binary(BinaryOp.LogicalOr, new Unary(UnaryOp.Not, hasLeft), new Binary(BinaryOp.Eq, valueLeft, valueRight))),
            BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge => new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.LogicalAnd, hasLeft, hasRight), new Binary(op, valueLeft, valueRight)),
            _ => LiftedArithmetic(op, l, r, nullable, b),
        };
        if (op == BinaryOp.Ne) result = new Unary(UnaryOp.Not, result);
        return new Sequence([new Assign(l, Expr(b.Left)) { Span = At(b) }, new Assign(r, Expr(b.Right)) { Span = At(b) }], result) { Span = At(b) };
    }

    /// <summary>
    /// bool?'s &amp; and | on two held bool? as C#'s three-valued logic (TO-DO "Native C#: bool?'s Three-Valued Logic"): false &amp; anything
    /// is false and true | anything is true, else none where an operand has none; ^ is none where either has none.
    /// </summary>
    static Expr ThreeValued(BinaryOp op, Expr left, Expr right, NullableType type, SyntaxNode at)
    {
        Expr Is(Expr x, bool v) => new Binary(BinaryOp.LogicalAnd, new HasValue(x), v ? new ValueOf(x, false) : new Unary(UnaryOp.Not, new ValueOf(x, false)));
        Expr both = new Binary(BinaryOp.LogicalAnd, new HasValue(left), new HasValue(right));
        if (op == BinaryOp.Xor)
            return new Conditional(both, new MakeNullable(new Binary(BinaryOp.Ne, new ValueOf(left, false), new ValueOf(right, false))), new Default(type)) { Span = At(at) };
        // The value that decides alone: false for &, true for |.
        var decisive = op == BinaryOp.Or;
        return new Conditional(new Binary(BinaryOp.LogicalOr, Is(left, decisive), Is(right, decisive)), new MakeNullable(new Const(decisive, HType.Bool)),
            new Conditional(both, new MakeNullable(new Const(!decisive, HType.Bool)), new Default(type))) { Span = At(at) };
    }

    /// <summary>left op right on two T? held in variables: none when either has none, else the result wrapped.</summary>
    static Expr LiftedArithmetic(BinaryOp op, Expr left, Expr right, NullableType type, SyntaxNode at)
    {
        // A shift's count is an int? whatever the type it shifts.
        var both = new Binary(BinaryOp.LogicalAnd, new HasValue(left), new HasValue(right));
        return new Conditional(both, new MakeNullable(new Binary(op, new ValueOf(left, false), new ValueOf(right, false))), new Default(type)) { Span = At(at) };
    }

    /// <summary>A constant's value in a primitive type's representation, as HNIR's Const holds it.</summary>
    static object ConstantOf(object value, HType type) => type switch
    {
        PrimitiveType { Kind: PrimitiveKind.I8 } => System.Convert.ToSByte(value),
        PrimitiveType { Kind: PrimitiveKind.U8 } => System.Convert.ToByte(value),
        PrimitiveType { Kind: PrimitiveKind.I16 } => System.Convert.ToInt16(value),
        PrimitiveType { Kind: PrimitiveKind.U16 } => System.Convert.ToUInt16(value),
        PrimitiveType { Kind: PrimitiveKind.I32 } => System.Convert.ToInt32(value),
        PrimitiveType { Kind: PrimitiveKind.U32 } => System.Convert.ToUInt32(value),
        PrimitiveType { Kind: PrimitiveKind.I64 } => System.Convert.ToInt64(value),
        PrimitiveType { Kind: PrimitiveKind.U64 } => System.Convert.ToUInt64(value),
        // nint and nuint constants are 64-bit here, the one target's size.
        PrimitiveType { Kind: PrimitiveKind.NInt } => System.Convert.ToInt64(value),
        PrimitiveType { Kind: PrimitiveKind.NUInt } => System.Convert.ToUInt64(value),
        PrimitiveType { Kind: PrimitiveKind.F32 } => System.Convert.ToSingle(value),
        PrimitiveType { Kind: PrimitiveKind.F64 } => System.Convert.ToDouble(value),
        PrimitiveType { Kind: PrimitiveKind.Char } => System.Convert.ToChar(value),
        _ => value,
    };

    static BinaryOp? BinaryOperator(SyntaxKind k) => k switch
    {
        SyntaxKind.AddExpression => BinaryOp.Add, SyntaxKind.SubtractExpression => BinaryOp.Sub,
        SyntaxKind.MultiplyExpression => BinaryOp.Mul, SyntaxKind.DivideExpression => BinaryOp.Div,
        SyntaxKind.ModuloExpression => BinaryOp.Rem,
        SyntaxKind.EqualsExpression => BinaryOp.Eq, SyntaxKind.NotEqualsExpression => BinaryOp.Ne,
        SyntaxKind.LessThanExpression => BinaryOp.Lt, SyntaxKind.LessThanOrEqualExpression => BinaryOp.Le,
        SyntaxKind.GreaterThanExpression => BinaryOp.Gt, SyntaxKind.GreaterThanOrEqualExpression => BinaryOp.Ge,
        SyntaxKind.LogicalAndExpression => BinaryOp.LogicalAnd, SyntaxKind.LogicalOrExpression => BinaryOp.LogicalOr,
        SyntaxKind.BitwiseAndExpression => BinaryOp.And, SyntaxKind.BitwiseOrExpression => BinaryOp.Or,
        SyntaxKind.ExclusiveOrExpression => BinaryOp.Xor,
        SyntaxKind.LeftShiftExpression => BinaryOp.Shl, SyntaxKind.RightShiftExpression => BinaryOp.Shr,
        _ => null,
    };
}
