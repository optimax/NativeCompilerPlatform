// The operators of two operands (6.5.5 to 6.5.17), assignments and the conditional.
using NativeC.Caesar.Syntax;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    Operand Binary(BinaryExpressionSyntax syntax, bool used)
    {
        var kind = syntax.OperatorToken.Kind;
        if (kind == SyntaxKind.CommaToken)
        {
            Expression(syntax.Left, used: false);
            var last = Expression(syntax.Right, used);
            return IsWrong(last) || last.Type.Kind == CKind.Void ? last : Rvalue(last, syntax.Right);
        }
        if (kind is SyntaxKind.AmpersandAmpersandToken or SyntaxKind.BarBarToken) return Logical(syntax, kind == SyntaxKind.AmpersandAmpersandToken);
        // A chain of operators is as deep as it is long on its left.
        var chain = new Stack<BinaryExpressionSyntax>();
        ExpressionSyntax first = syntax;
        while (first is BinaryExpressionSyntax { OperatorToken.Kind: not (SyntaxKind.CommaToken or SyntaxKind.AmpersandAmpersandToken or SyntaxKind.BarBarToken) } b) { chain.Push(b); first = b.Left; }
        var left = Rvalue(Expression(first), first);
        while (chain.Count > 0)
        {
            var next = chain.Pop();
            left = Operation(next.OperatorToken.Kind, left, Rvalue(Expression(next.Right), next.Right), next);
        }
        return left;
    }

    /// <summary>An operator on two values.</summary>
    Operand Operation(SyntaxKind kind, Operand left, Operand right, SyntaxNode at)
    {
        if (IsWrong(left) || IsWrong(right)) return Wrong;
        if (kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken && (left.Type.IsPointer || right.Type.IsPointer)) return Sum(left, right, kind == SyntaxKind.MinusToken, at);
        if (kind is SyntaxKind.EqualsEqualsToken or SyntaxKind.ExclamationEqualsToken or SyntaxKind.LessToken or SyntaxKind.GreaterToken or SyntaxKind.LessEqualsToken
            or SyntaxKind.GreaterEqualsToken) return Comparison(kind, left, right, at);
        return Arithmetic(kind, left, right, at);
    }

    static string Written(SyntaxNode at) => at switch
    {
        BinaryExpressionSyntax b => b.OperatorToken.ValueText,
        AssignmentExpressionSyntax a => a.OperatorToken.ValueText,
        IndexExpressionSyntax => "[]",
        PrefixExpressionSyntax p => p.OperatorToken.ValueText,
        PostfixExpressionSyntax p => p.OperatorToken.ValueText,
        _ => at.Kind.ToString(),
    };

    Operand Mismatched(Operand left, Operand right, SyntaxNode at)
    {
        Error(DiagnosticIds.BadOperand, $"'{Written(at)}' does not apply to '{left.Type}' and '{right.Type}'", at);
        return Wrong;
    }

    Operand Arithmetic(SyntaxKind kind, Operand left, Operand right, SyntaxNode at)
    {
        bool shift = kind is SyntaxKind.LessLessToken or SyntaxKind.GreaterGreaterToken;
        bool integers = shift || kind is SyntaxKind.PercentToken or SyntaxKind.AmpersandToken or SyntaxKind.BarToken or SyntaxKind.CaretToken;
        if (!(integers ? left.Type.IsInteger && right.Type.IsInteger : left.Type.IsArithmetic && right.Type.IsArithmetic)) return Mismatched(left, right, at);
        var type = shift ? Promoted(left.Type) : Common(left.Type, right.Type);
        left = Converted(left, type, at);
        right = Converted(right, shift ? CType.Int : type, at);
        if (left.Constant is { Target: null } a && right.Constant is { Target: null } b && Folded(kind, a, b, type) is { } constant) return ConstantOf(constant, type);
        var op = kind switch
        {
            SyntaxKind.PlusToken => BinaryOp.Add,
            SyntaxKind.MinusToken => BinaryOp.Sub,
            SyntaxKind.AsteriskToken => BinaryOp.Mul,
            SyntaxKind.SlashToken => BinaryOp.Div,
            SyntaxKind.PercentToken => BinaryOp.Rem,
            SyntaxKind.AmpersandToken => BinaryOp.And,
            SyntaxKind.BarToken => BinaryOp.Or,
            SyntaxKind.CaretToken => BinaryOp.Xor,
            SyntaxKind.LessLessToken => BinaryOp.Shl,
            _ => BinaryOp.Shr,
        };
        return Value(type, new Binary(op, left.Node!, right.Node!));
    }

    // Two constants computed as the program would compute them; null where it would fail (a division by zero).
    Constant? Folded(SyntaxKind kind, Constant a, Constant b, CType type)
    {
        if (type.IsFloating)
        {
            bool single = type.Kind == CKind.Float;
            double real = kind switch
            {
                SyntaxKind.PlusToken => single ? (float)a.Real + (float)b.Real : a.Real + b.Real,
                SyntaxKind.MinusToken => single ? (float)a.Real - (float)b.Real : a.Real - b.Real,
                SyntaxKind.AsteriskToken => single ? (float)a.Real * (float)b.Real : a.Real * b.Real,
                _ => single ? (float)a.Real / (float)b.Real : a.Real / b.Real,
            };
            return Constant.Of(single ? (float)real : real);
        }
        long x = a.Bits, y = b.Bits;
        bool unsigned = type.IsUnsigned;
        int bits = (int)layout.SizeOf(type) * 8;
        if (kind is SyntaxKind.SlashToken or SyntaxKind.PercentToken && (y == 0 || !unsigned && y == -1 && x == (bits == 64 ? long.MinValue : int.MinValue))) return null;
        if (kind is SyntaxKind.LessLessToken or SyntaxKind.GreaterGreaterToken && (y < 0 || y >= bits)) return null;
        long value = unchecked(kind switch
        {
            SyntaxKind.PlusToken => x + y,
            SyntaxKind.MinusToken => x - y,
            SyntaxKind.AsteriskToken => x * y,
            SyntaxKind.SlashToken => unsigned ? (long)((ulong)x / (ulong)y) : x / y,
            SyntaxKind.PercentToken => unsigned ? (long)((ulong)x % (ulong)y) : x % y,
            SyntaxKind.AmpersandToken => x & y,
            SyntaxKind.BarToken => x | y,
            SyntaxKind.CaretToken => x ^ y,
            SyntaxKind.LessLessToken => x << (int)y,
            _ => unsigned ? (long)((ulong)x >> (int)y) : x >> (int)y,
        });
        return Constant.Of(Constants.Fit(value, type, layout));
    }

    /// <summary>A pointer and an integer added or subtracted, or the elements between two pointers (6.5.6).</summary>
    Operand Sum(Operand left, Operand right, bool subtract, SyntaxNode at)
    {
        if (IsWrong(left) || IsWrong(right)) return Wrong;
        if (!left.Type.IsPointer && right.Type.IsPointer && !subtract) (left, right) = (right, left);
        if (!left.Type.IsPointer || !(right.Type.IsInteger || subtract && right.Type.IsPointer)) return Mismatched(left, right, at);
        var element = left.Type.Element!;
        // void* and a function's pointer step by a byte, as other compilers let them.
        if (!element.IsComplete && element.Kind is not (CKind.Void or CKind.Function)) { Error(DiagnosticIds.Incomplete, $"arithmetic on '{left.Type}', a pointer to an incomplete type", at); return Wrong; }
        long size = element.IsComplete ? layout.SizeOf(element) : 1;
        if (right.Type.IsPointer)
        {
            if (!CType.Compatible(element.Unqualified, right.Type.Element!.Unqualified)) return Mismatched(left, right, at);
            if (left.Constant is { } to && right.Constant is { } from && ReferenceEquals(to.Target, from.Target)) return Number((to.Bits - from.Bits) / size, layout.DifferenceType);
            var distance = Nodes.Distance(right.Node!, left.Node!);
            var difference = Value(CType.LongLong, size == 1 ? distance : new Binary(BinaryOp.Div, distance, new Const(size, HType.I64)));
            return Converted(difference, layout.DifferenceType, at);
        }
        if (right.Constant is { Target: null } count)
        {
            long bytes = unchecked(count.Bits * size * (subtract ? -1 : 1));
            if (left.Constant is { } start) return ConstantOf(start with { Bits = start.Bits + bytes }, left.Type);
            return Value(left.Type, Nodes.Offset(left.Node!, bytes));
        }
        var steps = Converted(right, right.Type.IsUnsigned && layout.SizeOf(right.Type) == 8 ? CType.UnsignedLongLong : CType.LongLong, at);
        var scaled = Nodes.Convert(steps.Node!, layout.Scalar(steps.Type), HType.I64);
        if (size != 1) scaled = new Binary(BinaryOp.Mul, scaled, new Const(size, HType.I64));
        if (subtract) scaled = new Unary(UnaryOp.Neg, scaled);
        return Value(left.Type, Nodes.Offset(left.Node!, scaled));
    }

    Operand Comparison(SyntaxKind kind, Operand left, Operand right, SyntaxNode at)
    {
        bool equality = kind is SyntaxKind.EqualsEqualsToken or SyntaxKind.ExclamationEqualsToken;
        var op = kind switch
        {
            SyntaxKind.EqualsEqualsToken => BinaryOp.Eq,
            SyntaxKind.ExclamationEqualsToken => BinaryOp.Ne,
            SyntaxKind.LessToken => BinaryOp.Lt,
            SyntaxKind.GreaterToken => BinaryOp.Gt,
            SyntaxKind.LessEqualsToken => BinaryOp.Le,
            _ => BinaryOp.Ge,
        };
        if (left.Type.IsArithmetic && right.Type.IsArithmetic)
        {
            var type = Common(left.Type, right.Type);
            left = Converted(left, type, at);
            right = Converted(right, type, at);
            if (left.Constant is { Target: null } a && right.Constant is { Target: null } b) return Number(Holds(op, a, b, type) ? 1 : 0, CType.Int);
            return OfTruth(new Binary(op, left.Node!, right.Node!));
        }
        if (left.Type.IsPointer || right.Type.IsPointer)
        {
            bool both = left.Type.IsPointer && right.Type.IsPointer;
            if (!both && !(left.IsNullConstant || right.IsNullConstant)) { Error(DiagnosticIds.Conversion, $"'{Written(at)}' of '{left.Type}' and '{right.Type}' needs a cast", at); return Wrong; }
            if (both && !left.IsNullConstant && !right.IsNullConstant && !CType.Compatible(left.Type.Element!.Unqualified, right.Type.Element!.Unqualified)
                && !(equality && (left.Type.IsVoidPointer || right.Type.IsVoidPointer)))
                Warning(DiagnosticIds.PointerConversion, $"'{Written(at)}' compares '{left.Type}' with '{right.Type}'", at);
            var pointer = left.Type.IsPointer ? left.Type : right.Type;
            left = Converted(left, pointer, at);
            right = Converted(right, pointer, at);
            if (left.Constant is { } p && right.Constant is { } q && (ReferenceEquals(p.Target, q.Target) || equality && (p is { Target: null, Bits: 0 } || q is { Target: null, Bits: 0 })))
                return Number(ReferenceEquals(p.Target, q.Target) ? Holds(op, Constant.Of(p.Bits), Constant.Of(q.Bits), CType.UnsignedLongLong) ? 1 : 0 : op == BinaryOp.Ne ? 1 : 0, CType.Int);
            return OfTruth(new Binary(op, left.Node!, right.Node!));
        }
        return Mismatched(left, right, at);
    }

    static bool Holds(BinaryOp op, Constant a, Constant b, CType type)
    {
        // A comparison with a NaN is false but for !=.
        if (type.IsFloating) return op switch { BinaryOp.Eq => a.Real == b.Real, BinaryOp.Ne => a.Real != b.Real, BinaryOp.Lt => a.Real < b.Real, BinaryOp.Gt => a.Real > b.Real, BinaryOp.Le => a.Real <= b.Real, _ => a.Real >= b.Real };
        int order = type.IsUnsigned ? ((ulong)a.Bits).CompareTo((ulong)b.Bits) : a.Bits.CompareTo(b.Bits);
        return op switch { BinaryOp.Eq => order == 0, BinaryOp.Ne => order != 0, BinaryOp.Lt => order < 0, BinaryOp.Gt => order > 0, BinaryOp.Le => order <= 0, _ => order >= 0 };
    }

    /// <summary>Lowers a part that may not run, and gives the statements it wrote instead of writing them.</summary>
    List<Stmt> Apart(Action lower, out bool ends)
    {
        var outer = code;
        code = new();
        lower();
        var part = code;
        ends = !reachable;
        code = outer;
        return part;
    }

    // && and ||: the right is computed only where the left does not decide.
    Operand Logical(BinaryExpressionSyntax syntax, bool and)
    {
        var left = Truth(Expression(syntax.Left), syntax.Left);
        bool live = reachable;
        // What a constant left decides is not run, but it is still checked.
        bool decided = left is Const { Value: bool known } && known != and;
        if (decided) reachable = false;
        Expr right = null!;
        var part = Apart(() => right = Truth(Expression(syntax.Right), syntax.Right), out _);
        reachable = live;
        if (decided) return Number(and ? 0 : 1, CType.Int);
        if (part.Count == 0)
        {
            if (left is Const) return OfTruth(right);
            if (right is Const { Value: bool second } && second == and) return OfTruth(left);
            return OfTruth(new Binary(and ? BinaryOp.LogicalAnd : BinaryOp.LogicalOr, left, right));
        }
        var result = NewLocal("$", HType.Bool);
        var end = NewLabel();
        Emit(new Assign(result, left));
        if (and) JumpUnless(result, end);
        else JumpIf(result, end);
        code.AddRange(part);
        Emit(new Assign(result, right));
        Mark(end);
        reachable = live;
        return OfTruth(result);
    }

    Operand Conditional(ConditionalExpressionSyntax syntax, bool used)
    {
        var condition = Truth(Expression(syntax.Condition), syntax.Condition);
        bool live = reachable;
        Operand then = null!, other = null!;
        var known = (condition as Const)?.Value as bool?;
        reachable = live && known != false;
        var thenPart = Apart(() => then = Branch(syntax.WhenTrue), out _);
        reachable = live && known != true;
        var otherPart = Apart(() => other = Branch(syntax.WhenFalse), out _);
        reachable = live;
        Operand Branch(ExpressionSyntax branch)
        {
            var value = Expression(branch, used);
            return value.Type.Kind == CKind.Void ? value : Rvalue(value, branch);
        }
        if (IsWrong(then) || IsWrong(other)) return Wrong;
        if (ConditionalType(then, other, syntax) is not { } type) return Wrong;
        if (type.Kind != CKind.Void && type.IsScalar)
        {
            (thenPart, then) = Convert(thenPart, then);
            (otherPart, other) = Convert(otherPart, other);
            (List<Stmt>, Operand) Convert(List<Stmt> part, Operand value)
            {
                Operand converted = null!;
                part.AddRange(Apart(() => converted = Converted(value, type, syntax), out _));
                return (part, converted);
            }
        }
        if (known is { } taken)
        {
            code.AddRange(taken ? thenPart : otherPart);
            var value = taken ? then : other;
            return new Operand { Type = type, Node = value.Node, Constant = value.Constant, IsPlace = type.Kind == CKind.Struct };
        }
        bool hasValue = type.Kind != CKind.Void && used;
        if (hasValue && thenPart.Count == 0 && otherPart.Count == 0) return new Operand { Type = type, Node = new Conditional(condition, then.Node!, other.Node!) };
        if (!hasValue && thenPart.Count == 0 && otherPart.Count == 0) return new Operand { Type = type.Kind == CKind.Void ? CType.Void : type, Node = then.Node };
        string otherwise = NewLabel(), end = NewLabel();
        var result = hasValue ? NewLocal("$", StorageOf(type)) : null;
        JumpUnless(condition, otherwise, syntax);
        code.AddRange(thenPart);
        if (result is not null) Emit(new Assign(result, then.Node!));
        Emit(new Goto(end));
        if (live) code.Add(new Label(otherwise));
        code.AddRange(otherPart);
        if (result is not null) Emit(new Assign(result, other.Node!));
        if (live) code.Add(new Label(end));
        return new Operand { Type = type, Node = result ?? then.Node, IsPlace = result is not null && type.Kind == CKind.Struct };
    }

    // The type of a conditional's value (6.5.15).
    CType? ConditionalType(Operand a, Operand b, SyntaxNode at)
    {
        if (a.Type.IsArithmetic && b.Type.IsArithmetic) return Common(a.Type, b.Type);
        if (a.Type.Kind == CKind.Void || b.Type.Kind == CKind.Void) return CType.Void;
        if (a.Type.Kind == CKind.Struct && CType.Compatible(a.Type.Unqualified, b.Type.Unqualified)) return a.Type.Unqualified;
        if (b.Type.IsPointer && a.IsNullConstant) return b.Type;
        if (a.Type.IsPointer && b.IsNullConstant) return a.Type;
        if (a.Type.IsPointer && b.Type.IsPointer)
        {
            CType x = a.Type.Element!, y = b.Type.Element!;
            var qualifiers = x.Qualifiers | y.Qualifiers;
            if (x.Kind == CKind.Void || y.Kind == CKind.Void) return CType.Pointer(CType.Void.With(qualifiers));
            if (CType.Compatible(x.Unqualified, y.Unqualified)) return CType.Pointer(CType.Composite(x, y).With(qualifiers));
        }
        Error(DiagnosticIds.BadOperand, $"a conditional's values are of the types '{a.Type}' and '{b.Type}', which have none in common", at);
        return null;
    }

    Operand Assignment(AssignmentExpressionSyntax syntax, bool used)
    {
        var place = Expression(syntax.Left);
        bool right = Modifiable(place, syntax.Left);
        if (syntax.OperatorToken.Kind == SyntaxKind.EqualsToken)
        {
            var value = Assigned(Expression(syntax.Right), right ? place.Type : unknown, syntax.Right, "the assignment");
            return right && !IsWrong(value) ? Store(place, value, syntax, used) : Wrong;
        }
        if (!right) { Expression(syntax.Right); return Wrong; }
        var operation = syntax.OperatorToken.Kind switch
        {
            SyntaxKind.PlusEqualsToken => SyntaxKind.PlusToken,
            SyntaxKind.MinusEqualsToken => SyntaxKind.MinusToken,
            SyntaxKind.AsteriskEqualsToken => SyntaxKind.AsteriskToken,
            SyntaxKind.SlashEqualsToken => SyntaxKind.SlashToken,
            SyntaxKind.PercentEqualsToken => SyntaxKind.PercentToken,
            SyntaxKind.LessLessEqualsToken => SyntaxKind.LessLessToken,
            SyntaxKind.GreaterGreaterEqualsToken => SyntaxKind.GreaterGreaterToken,
            SyntaxKind.AmpersandEqualsToken => SyntaxKind.AmpersandToken,
            SyntaxKind.CaretEqualsToken => SyntaxKind.CaretToken,
            _ => SyntaxKind.BarToken,
        };
        place = Once(place);
        var operand = Rvalue(Expression(syntax.Right), syntax.Right);
        if (IsWrong(operand)) return operand;
        if ((place.Type.Qualifiers & Qualifiers.Atomic) != 0)
        {
            Error(DiagnosticIds.NotSupported, "a compound assignment to an atomic object is not supported yet", syntax);
            return Wrong;
        }
        var result = Operation(operation, Rvalue(place, syntax.Left), operand, syntax);
        if (IsWrong(result)) return result;
        if (place.Type.IsPointer != result.Type.IsPointer) return Mismatched(place, operand, syntax);
        return Store(place, Converted(result, place.Type, syntax), syntax, used);
    }
}
