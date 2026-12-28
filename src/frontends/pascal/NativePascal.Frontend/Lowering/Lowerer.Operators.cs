// Operators (TO-DO-PAS "Native Pascal: The First Programs"), by Delphi's rules: arithmetic in the result type the binder
// gave (Integer, Cardinal, Int64, UInt64, the reals), wrapping as {$Q-} has it, checked under {$Q+} (Lowerer.Checks.cs); / on reals; div and mod truncating; shr a
// logical shift, also of a signed value; and, or and xor of Booleans evaluated as {$B-} has it, and short-circuits; a
// comparison in a type both operands convert to (Int64 for integers of different signs, a real beside a real). Strings'
// operators, sets' and in, is and as come with their tasks.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>A binary operator; one dcc64 evaluates as a call with its operands in a call's order (Lowerer.Order.cs).</summary>
    Expr LowerBinary(BinaryExpressionSyntax binary) =>
        OperatorOperands(binary) is { } operands ? InOrder(operands, () => LowerBinaryItself(binary)) : LowerBinaryItself(binary);

    Expr LowerBinaryItself(BinaryExpressionSyntax binary)
    {
        // A record's class operator (Lowerer.Methods.cs).
        if (OperatorAt(binary) is { } overload) return CallOperator(overload, [binary.Left, binary.Right], binary);
        var op = binary.OperatorToken.Text.ToLowerInvariant();
        if (op == "not" && binary.SecondOperatorToken?.Text.ToLowerInvariant() == "in") return new H.Unary(UnaryOp.Not, LowerIn(binary));
        if (op == "in") return LowerIn(binary);
        // An object's class tested and converted (Lowerer.Classes.cs).
        if (op == "is" && binary.SecondOperatorToken is null) return IsObject(binary);
        // X is not T: not X is T, as dcc64 37.0 tests it (TO-DO-PAS "Aster: is Beside and as dcc64 Reads It").
        if (op == "is" && binary.SecondOperatorToken?.Text.ToLowerInvariant() == "not") return new H.Unary(UnaryOp.Not, IsObject(binary)) { Span = SpanOf(binary) };
        if (op == "as" && binary.SecondOperatorToken is null) return AsObject(binary);
        if (binary.SecondOperatorToken is not null || op is "is" or "as") return Refused(binary, "the operator " + op);
        // A Variant beside an array of AnsiChar or a character pointer: as a short string's bytes beside the array's or the
        // pointer's (Lowerer.CharArrays.cs).
        if (VariantBesideAnsiChars(op, binary) is { } besideChars) return besideChars;
        // An operand a variant: System.Variants' _VarOp or _VarCmp (Lowerer.Variants.cs).
        if (VariantBinary(op, binary) is { } variant) return variant;
        if (op is "=" or "<>" or "<" or ">" or "<=" or ">=") return Comparison(op, binary);
        var resultType = TypeOf(binary);
        if (resultType is not null && TypeRelations.Root(resultType).TypeKind == TypeKind.Set && op is "+" or "-" or "*")
            return SetOperation(op, binary, resultType);
        var result = Lower(resultType, binary);
        if (result == HType.Bool && op is "and" or "or" or "xor")
        {
            var kind = op switch { "and" => BinaryOp.LogicalAnd, "or" => BinaryOp.LogicalOr, _ => BinaryOp.Ne };
            return new Binary(kind, Condition(binary.Left), Condition(binary.Right));
        }
        if (op is "shl" or "shr") return Shift(op == "shl", binary, resultType, result);
        // + of short strings, AnsiChars, arrays of AnsiChar and constants, a ShortString (Lowerer.CharArrays.cs).
        if (op == "+" && TextOf(resultType) == Text.Short) return ShortJoin(binary, resultType!);
        if (op == "+" && TextOf(resultType) == Text.Bytes)
            return SystemCall("_LStrCat", JoinedBytes(binary.Left, resultType!), JoinedBytes(binary.Right, resultType!));
        // + of dynamic arrays, the operands of a chain of them and of Concat in it joined in one, as dcc64 37.0 joins them
        // (Lowerer.Arrays.cs' JoinedArrayOperands and ArrayJoinOf: A + E is A itself).
        if (result is ArrayType && op == "+")
        {
            var operands = new List<ExpressionSyntax>();
            JoinedArrayOperands(binary, operands);
            return ArrayJoinOf(operands, resultType!, binary);
        }
        // A PChar's, a PAnsiChar's or an array of characters' too (Lowerer.CharArrays.cs).
        if (result is StringType)
            return op == "+" ? new Binary(BinaryOp.Add, CharsText(binary.Left, binary.Right), CharsText(binary.Right, binary.Left))
                : Refused(binary, "the operator " + op + " on strings");
        // A pointer plus or minus an integer; an array of characters from 0 as its first character's address (Binder.PointerArithmetic:
        // A0 + I, I + A0, A0 - 1).
        if (result is PointerType && op is "+" or "-")
        {
            bool pointerLeft = Lower(TypeOf(binary.Left), binary.Left) is PointerType || TypeOf(binary.Left) is { } leftOperand && TypeRelations.ZeroBasedCharElement(leftOperand) is not null;
            var pointerOperand = pointerLeft ? binary.Left : binary.Right;
            var pointer = CharArrayConversion(pointerOperand, resultType!) ?? LowerExpression(pointerOperand);
            var count = pointerLeft ? binary.Right : binary.Left;
            return new Binary(op == "+" ? BinaryOp.Add : BinaryOp.Sub, pointer, Coerce(LowerExpression(count), TypeOf(count), HType.I64, count));
        }
        // P - Q of two pointers, nil or an array of characters from 0 among them: their distance in elements of the left one's
        // target, of the right one's where the left one has none, not in bytes, as dcc64 37.0 gives it (PC - PA, PA - PC, P - PC,
        // PI - PC, PA - A0; TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps", "Native Pascal: Pointer Arithmetic as dcc64
        // Allows It"). An array's distance is from its first character's address.
        if (op == "-" && result is PrimitiveType && TypeOf(binary.Left) is { } minuend && TypeOf(binary.Right) is { } subtrahend
            && DistanceTarget(minuend, out var leftTarget) && DistanceTarget(subtrahend, out var rightTarget))
        {
            var difference = Arithmetic(BinaryOp.Sub, DistanceOperand(binary.Left, resultType!), DistanceOperand(binary.Right, resultType!), result, binary);
            return (leftTarget ?? rightTarget) is { } target && TypeLayout.Of(target).Size is { } size && size > 1
                ? Arithmetic(BinaryOp.Div, difference, Integral(size, result, binary), result, binary) : difference;
        }
        // A product or a quotient dcc64 computes by a call of its own, checked as it checks it (Lowerer.Currency.cs).
        if (op is "*" or "/" && ScaledCallValue(binary, result) is { } scaledCall) return scaledCall;
        // Currency's +, - and * (Lowerer.Currency.cs).
        if (IsCurrency(result) && op is "+" or "-" or "*") return CurrencyArithmetic(op, LowerTo(binary.Left, resultType), LowerTo(binary.Right, resultType), result);
        // A real's + and - beside a constant 0, and its * by one, as dcc64 37.0 simplifies them (ZeroSimplified).
        if (result.IsFloating && op is "+" or "-" or "*" && ZeroSimplified(op, binary, resultType!) is { } simplified) return simplified;
        if (result is not PrimitiveType || result == HType.Char || result == HType.Bool) return Refused(binary, "the operator " + op + " on these operands");
        var arithmetic = op switch
        {
            "+" => BinaryOp.Add,
            "-" => BinaryOp.Sub,
            "*" => BinaryOp.Mul,
            "/" or "div" => BinaryOp.Div,
            "mod" => BinaryOp.Rem,
            "and" => BinaryOp.And,
            "or" => BinaryOp.Or,
            _ => BinaryOp.Xor,
        };
        // div and mod in a true constant each instance of a generic body gives (Lowerer.Generics.cs' ByInstanceValue): 0 by a
        // divisor of 0, as dcc64 37.0 folds 10 div Z and 10 mod Z of Z = K - K, K = SizeOf(T), without a diagnostic (TO-DO-PAS
        // "Native Pascal: A Generic Body's SizeOf(T) Constant in a Typed Constant and Through a Closed Instance, as dcc64", its
        // probes); the divisor, of sizes and constants, lowered twice.
        if (byInstanceValues > 0 && arithmetic is BinaryOp.Div or BinaryOp.Rem && IsIntegerType(resultType))
        {
            var divided = Arithmetic(arithmetic, LowerTo(binary.Left, resultType), LowerTo(binary.Right, resultType), result, binary);
            return new Conditional(new Binary(BinaryOp.Eq, LowerTo(binary.Right, resultType), Integral(0, result, binary)), Integral(0, result, binary), divided);
        }
        // div and mod of an operation dcc64 computes unsigned (PascalCompilation.IsComputedUnsigned): in the unsigned type of
        // its size, (W * W) div 2 of a Word W 2147418112, (S + U) div 2 of an Int64 S and a UInt64 U unsigned, as dcc64's.
        if (arithmetic is BinaryOp.Div or BinaryOp.Rem && (result == HType.I32 || Sized(result) == HType.I64) && compilation.IsComputedUnsigned(binary))
        {
            var unsigned = result == HType.I32 ? HType.U32 : HType.U64;
            return new H.Convert(Arithmetic(arithmetic, new H.Convert(LowerTo(binary.Left, resultType), unsigned),
                new H.Convert(LowerTo(binary.Right, resultType), unsigned), unsigned, binary), result);
        }
        return Arithmetic(arithmetic, LowerTo(binary.Left, resultType), LowerTo(binary.Right, resultType), result, binary);
    }

    /// <summary>
    /// A real's operation beside a numeric constant 0 (0, 0.0, -0.0) whose other operand is no constant, as dcc64 37.0
    /// simplifies it (TO-DO-PAS "Native Pascal: A Single's -0 and a Product With a Constant 0 Given to a Real48, as dcc64", its
    /// probes): X + 0 and 0 + X are X itself (-0 + 0 -0, where IEEE's sum is +0), X - 0 is X, 0 - X is -X, X converted first
    /// (0 - 0 -0, 0.0 - I of an Integer I of 0 -0, 0 - NaN its NaN of the other sign), X * 0 and 0 * X are the constant, X
    /// evaluated for what it does (-1 * 0, Inf * 0 and NaN * 0 +0, X * -0.0 -0, where IEEE's products are -0, NaN and NaN);
    /// so a Real48 given such a product of -1 is 000000000000, not -0's 000000000080. Null where neither operand or both are
    /// such a constant.
    /// </summary>
    Expr? ZeroSimplified(string op, BinaryExpressionSyntax binary, TypeSymbol resultType)
    {
        bool leftZero = IsConstantZero(binary.Left);
        if (leftZero == IsConstantZero(binary.Right)) return null;
        var zero = leftZero ? binary.Left : binary.Right;
        var other = leftZero ? binary.Right : binary.Left;
        if (op == "+" || op == "-" && !leftZero) return LowerTo(other, resultType);
        if (op == "-") return new H.Unary(UnaryOp.Neg, LowerTo(other, resultType)) { Span = SpanOf(binary) };
        var constant = LowerTo(zero, resultType);
        var evaluated = LowerTo(other, resultType);
        return evaluated is Const or LocalRef or ParamRef or GlobalRef ? constant : new Sequence([new ExprStmt(evaluated)], constant);
    }

    /// <summary>Whether an operand is a numeric constant of the value 0: 0, 0.0 or -0.0.</summary>
    bool IsConstantZero(ExpressionSyntax operand) => compilation.GetConstantValue(operand) switch
    {
        long integer => integer == 0,
        ulong unsigned => unsigned == 0,
        double real => real == 0,
        _ => false,
    };

    /// <summary>
    /// Whether an operand of P - Q measures a distance (Binder.PointerArithmetic): a pointer, its target or null for an untyped
    /// one, nil, of no target, or an array of characters from 0 or an open array of characters, its character.
    /// </summary>
    static bool DistanceTarget(TypeSymbol type, out TypeSymbol? target)
    {
        target = TypeRelations.ZeroBasedCharElement(type) ?? TypeRelations.OpenCharElement(type);
        if (target is not null) return true;
        var root = TypeRelations.Root(type);
        target = root.TypeKind == TypeKind.Pointer ? root.ElementType : null;
        return root.TypeKind is TypeKind.Pointer or TypeKind.Nil;
    }

    /// <summary>
    /// An operand of P - Q as an address of the distance's integer type: an array of characters' first character's, an open
    /// array of characters' elements' (nil for none), nil's 0.
    /// </summary>
    Expr DistanceOperand(ExpressionSyntax operand, TypeSymbol resultType)
    {
        var type = TypeOf(operand)!;
        if (TypeRelations.ZeroBasedCharElement(type) is { } element) return new H.Convert(CharArrayAddress(operand, element), Lower(resultType, operand));
        if (TypeRelations.OpenCharElement(type) is not null) return new H.Convert(LowerExpression(operand), Lower(resultType, operand));
        if (TypeRelations.Root(type).TypeKind == TypeKind.Nil) return Integral(0, Lower(resultType, operand), operand);
        return LowerTo(operand, resultType);
    }

    /// <summary>Whether an integer operand of a signed HNIR type is an operation dcc64 37.0 computes unsigned (PascalCompilation.IsComputedUnsigned).</summary>
    bool ComputedUnsigned(ExpressionSyntax operand, HType type) => (type == HType.I32 || Sized(type) == HType.I64) && compilation.IsComputedUnsigned(operand);

    /// <summary>Whether an integer operand counts as unsigned in a comparison, as dcc64 37.0 compares it: an unsigned type's, such an operation's, a constant of 0 or more.</summary>
    bool CountsUnsigned(ExpressionSyntax operand, HType type) => type.IsUnsigned || NonNegative(operand) || ComputedUnsigned(operand, type);

    /// <summary>An integer operand as an unsigned type: an operation dcc64 computes unsigned read as the unsigned type of its size first, so that it widens with zeros.</summary>
    Expr UnsignedOperand(ExpressionSyntax operand, HType type, HType to)
    {
        if (compilation.GetConstantValue(operand) is { } value) return ConstantValue(value, to, operand);
        if (!ComputedUnsigned(operand, type)) return Coerce(LowerExpression(operand), type, to, operand);
        var unsigned = type == HType.I32 ? HType.U32 : HType.U64;
        return Coerce(new H.Convert(LowerExpression(operand), unsigned), unsigned, to, operand);
    }

    /// <summary>
    /// shl and shr of an Integer, Cardinal, Int64 or UInt64 by an Integer count; shr shifts in zeros, as Delphi's does. A
    /// NativeInt and a NativeUInt shift as an Int64 and a UInt64 (Sized), which HNIR shifts, converted back.
    /// </summary>
    Expr Shift(bool left, BinaryExpressionSyntax binary, TypeSymbol? resultType, HType result)
    {
        var sized = Sized(result);
        if (sized != HType.I32 && sized != HType.U32 && sized != HType.I64 && sized != HType.U64)
            return Refused(binary, "a shift of this type");
        var value = LowerTo(binary.Left, resultType);
        if (sized != result) value = new H.Convert(value, sized);
        var count = Coerce(LowerExpression(binary.Right), TypeOf(binary.Right), HType.I32, binary.Right);
        Expr shifted;
        if (left) shifted = new Binary(BinaryOp.Shl, value, count);
        else if (sized.IsUnsigned) shifted = new Binary(BinaryOp.Shr, value, count);
        else
        {
            var unsigned = sized == HType.I32 ? HType.U32 : HType.U64;
            shifted = new H.Convert(new Binary(BinaryOp.Shr, new H.Convert(value, unsigned), count), sized);
        }
        return sized == result ? shifted : new H.Convert(shifted, result);
    }

    Expr Comparison(string op, BinaryExpressionSyntax binary)
    {
        if (IsSet(TypeOf(binary.Left)) || IsSet(TypeOf(binary.Right)) || binary.Left is SetConstructorSyntax || binary.Right is SetConstructorSyntax)
            return SetComparison(op switch { "=" => BinaryOp.Eq, "<>" => BinaryOp.Ne, "<=" => BinaryOp.Le, ">=" => BinaryOp.Ge, "<" => BinaryOp.Lt, _ => BinaryOp.Gt }, binary);
        // Class references compare by identity, a class type named as its reference (Lowerer.ClassReferences.cs); beside an
        // untyped pointer as its bits, P = TFoo, as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: A Class Reference of
        // a Descendant's Class Reference Type").
        if ((ClassTypeName(binary.Left) is not null || ClassTypeName(binary.Right) is not null) && op is "=" or "<>")
        {
            var identity = op == "=" ? BinaryOp.Eq : BinaryOp.Ne;
            if (TypeOf(binary.Left) is { } leftPointer && TypeRelations.Root(leftPointer).TypeKind == TypeKind.Pointer)
                return new Binary(identity, LowerExpression(binary.Left), LowerTo(binary.Right, leftPointer));
            if (TypeOf(binary.Right) is { } rightPointer && TypeRelations.Root(rightPointer).TypeKind == TypeKind.Pointer)
                return new Binary(identity, LowerTo(binary.Left, rightPointer), LowerExpression(binary.Right));
            return HandleComparison(identity, binary);
        }
        // A procedural value against nil (Lowerer.Procedural.cs).
        if (op is "=" or "<>" && ProceduralComparison(op == "=" ? BinaryOp.Eq : BinaryOp.Ne, binary) is { } procedural) return procedural;
        var leftType = Lower(TypeOf(binary.Left), binary.Left);
        var rightType = Lower(TypeOf(binary.Right), binary.Right);
        var kind = op switch
        {
            "=" => BinaryOp.Eq,
            "<>" => BinaryOp.Ne,
            "<" => BinaryOp.Lt,
            ">" => BinaryOp.Gt,
            "<=" => BinaryOp.Le,
            _ => BinaryOp.Ge,
        };
        // A template's value of a type parameter beside nil, or of the class constraint beside another of its type: by identity,
        // HNIR's comparison of them, which the platform's pass makes the argument's (Lowerer.Templates.cs' TemplateConstrained).
        if ((leftType is TypeParameterType || rightType is TypeParameterType) && kind is BinaryOp.Eq or BinaryOp.Ne)
            return new Binary(kind, LowerExpression(binary.Left), LowerExpression(binary.Right));
        // A PChar, a PAnsiChar or an array of characters against a string or a character (Lowerer.CharArrays.cs).
        if (CharsComparison(kind, binary) is { } chars) return chars;
        // An array of characters beside a static array of its size, or a zero-based one beside a pointer (Lowerer.CharArrays.cs).
        if (CharArrayComparison(kind, binary) is { } charArray) return charArray;
        if (NarrowComparison(kind, binary) is { } narrow) return narrow;
        // A Real48 compares as a Double (Lowerer.Real48.cs).
        if (IsReal48(leftType) || IsReal48(rightType))
            return new Binary(kind, Coerce(LowerExpression(binary.Left), leftType, HType.F64, binary.Left),
                Coerce(LowerExpression(binary.Right), rightType, HType.F64, binary.Right));
        if (ScaledComparison(kind, binary, leftType, rightType) is { } scaled) return scaled;
        if (leftType is StringType || rightType is StringType) return CompareStrings(kind, AsString(binary.Left), AsString(binary.Right));
        // A dynamic array and an untyped pointer compare the array's data pointer, its first element's address, nil for an
        // empty one (Lowerer.ReferenceBits.cs), with the pointer, as dcc64 37.0 compares them (DA = Pointer(DA) True; TO-DO-PAS
        // "Native Pascal: Dynamic Arrays Compared With Another Dynamic Array Type and a Typed Pointer").
        if ((leftType is ArrayType && rightType is PointerType || leftType is PointerType && rightType is ArrayType) && kind is BinaryOp.Eq or BinaryOp.Ne)
            return new Binary(kind, Coerce(LowerExpression(binary.Left), leftType, DataPointer, binary.Left), Coerce(LowerExpression(binary.Right), rightType, DataPointer, binary.Right));
        // Two dynamic arrays by identity, a TArray<NativeInt> against a TArray<Int64> as the same array, the right one converted to
        // the left's type first (ElementsAlike; TO-DO-PAS "Native Pascal: TArray<NativeInt> as TArray<Int64>, as dcc64's").
        if ((leftType is ArrayType || rightType is ArrayType) && kind is BinaryOp.Eq or BinaryOp.Ne)
        {
            var left = LowerExpression(binary.Left);
            var right = LowerExpression(binary.Right);
            bool converted = leftType is ArrayType l && rightType is ArrayType r && l != r && ElementsAlike(r.Element, l.Element);
            return new Binary(kind, left, converted ? Coerce(right, rightType, leftType, binary.Right) : right);
        }
        // Objects compare by identity, nil being no object; objects of two classes as HNIR's objects (Lowerer.Classes.cs).
        // Two interfaces, COM references among them, compare as dcc64 37.0's pointers into the object: by HNIR's comparison of
        // interfaces, the object and the slot of its class's table the reference holds (ListedSlots; TO-DO-PAS "Native Pascal: A
        // COM Reference Compared With Its IInterface as dcc64's"), a Native Pascal interface read without a count (ComparedObject).
        // COM references beside nil compare as their pointers, as Delphi's (Lowerer.Com.cs); other interfaces by their objects,
        // nil being none (Lowerer.Interfaces.cs).
        if (leftType is InterfaceType && rightType is InterfaceType && kind is BinaryOp.Eq or BinaryOp.Ne)
            return new Binary(kind, ComparedObject(binary.Left, leftType, compared: true), ComparedObject(binary.Right, rightType, compared: true));
        if ((IsComInterface(TypeOf(binary.Left)) || IsComInterface(TypeOf(binary.Right))) && kind is BinaryOp.Eq or BinaryOp.Ne)
            return new Binary(kind, LowerExpression(binary.Left), LowerExpression(binary.Right));
        if ((leftType is InterfaceType || rightType is InterfaceType) && kind is BinaryOp.Eq or BinaryOp.Ne)
            return new Binary(kind, ComparedObject(binary.Left, leftType), ComparedObject(binary.Right, rightType));
        // Class references compare by identity, as their classes' handles (Lowerer.ClassReferences.cs).
        if ((leftType is ClassHandleType || rightType is ClassHandleType) && kind is BinaryOp.Eq or BinaryOp.Ne) return HandleComparison(kind, binary);
        // An object and a pointer compare as addresses, the object read as a pointer, as Delphi compares them (TList's and
        // TBucketList's items against an object, TO-DO-PAS "Native Pascal: System.Contnrs and System.AnsiStrings").
        if ((leftType is ClassType && rightType is PointerType || leftType is PointerType && rightType is ClassType) && kind is BinaryOp.Eq or BinaryOp.Ne)
            return new Binary(kind, Coerce(LowerExpression(binary.Left), leftType, new PointerType(HType.Void), binary.Left),
                Coerce(LowerExpression(binary.Right), rightType, new PointerType(HType.Void), binary.Right));
        // C#'s System.Object, HNIR's object slot, beside nil: by identity, nil being no value, as C#'s == of object and null
        // compares (TO-DO-PAS "Native Pascal: A System.&Object Compared With nil"); beside an object, by the objects below, and
        // beside another System.Object, by CommonType.
        if ((leftType is ClassType || rightType is ClassType || leftType is H.ObjectType && rightType is NullType
            || leftType is NullType && rightType is H.ObjectType) && kind is BinaryOp.Eq or BinaryOp.Ne)
            return leftType != rightType && leftType is ClassType && rightType is ClassType
                ? new Binary(kind, new H.Convert(LowerExpression(binary.Left), HType.Object), new H.Convert(LowerExpression(binary.Right), HType.Object))
                : new Binary(kind, LowerExpression(binary.Left), LowerExpression(binary.Right));
        // A ByteBool, a WordBool or a LongBool against a Boolean: as truths (Lowerer.WideBooleans.cs).
        if (BooleanComparison(kind, binary, leftType, rightType) is { } truths) return truths;
        // Integers of 8 bytes that dcc64 37.0 compares as numbers of different signs, or as unsigned (WideSigns).
        if (leftType.IsInteger && rightType.IsInteger && WideSigns(binary, leftType, rightType) is { } signs)
            return signs.LeftSigned == signs.RightSigned
                ? new Binary(kind, WideOperand(binary.Left, signed: false), WideOperand(binary.Right, signed: false))
                : MixedComparison(kind, WideOperand(binary.Left, signs.LeftSigned), WideOperand(binary.Right, signs.RightSigned), signs.LeftSigned);
        // An operation dcc64 computes unsigned beside an operand that counts as unsigned: compared unsigned, W * W > 0 of a
        // Word W and (S + U) > 0 of an Int64 S and a UInt64 U true, as dcc64's (TO-DO-PAS "Native Pascal: An Unsigned Integer
        // Operation Widened, Divided and Compared as dcc64"); beside a signed operand as its signed type, as before.
        if (leftType.IsInteger && rightType.IsInteger && (ComputedUnsigned(binary.Left, leftType) || ComputedUnsigned(binary.Right, rightType))
            && CountsUnsigned(binary.Left, leftType) && CountsUnsigned(binary.Right, rightType))
        {
            bool wide = Sized(leftType) == HType.I64 || Sized(leftType) == HType.U64 || Sized(rightType) == HType.I64 || Sized(rightType) == HType.U64;
            var unsignedCommon = wide ? HType.U64 : HType.U32;
            return new Binary(kind, UnsignedOperand(binary.Left, leftType, unsignedCommon), UnsignedOperand(binary.Right, rightType, unsignedCommon));
        }
        if (OrdComparison(kind, binary, leftType, rightType) is { } ordCompared) return ordCompared;
        // A 4-byte subrange from 0 within an Integer's bounds beside a signed operand of 4 bytes or fewer, or beside a negative
        // constant: compared as an Integer, its bits as they are (R > I False and R = -1 True of a 0..70000 holding -1), as
        // dcc64 37.0 compares it (TO-DO-PAS "Native Pascal: A 4-Byte Subrange From 0 Signed as dcc64"); beside an unsigned or
        // an 8-byte operand unsigned, as before.
        var leftAs = IsSubrangeAsInteger(TypeOf(binary.Left), leftType) && IsSignedBeside(binary.Right, rightType) ? HType.I32 : leftType;
        var rightAs = IsSubrangeAsInteger(TypeOf(binary.Right), rightType) && IsSignedBeside(binary.Left, leftType) ? HType.I32 : rightType;
        var common = CommonType(leftAs, rightAs, ordered: op is not ("=" or "<>"),
            NonNegative(binary.Left) && rightAs.IsUnsigned, NonNegative(binary.Right) && leftAs.IsUnsigned);
        if (common is null) return Refused(binary, $"comparing {leftType} and {rightType}");
        return new Binary(kind, Compared(binary.Left, leftType, leftAs, common, binary.Right), Compared(binary.Right, rightType, rightAs, common, binary.Left));
    }

    /// <summary>
    /// Ord of an enumeration, a ByteBool or a WordBool of its argument's size (Lowerer.Expressions' OrdOwnType) beside an
    /// operand of 4 bytes that is no constant, or beside a constant of 32 bits beyond its type's range: compared in 32 bits,
    /// unsigned of a Byte or a Word, it widened by its argument's sign (OrdWidening), as dcc64 37.0 compares it: Ord(BB) = I of
    /// True and an Integer -1 True, Ord(BB) = -1 True, Ord(BB) &lt; 256 False, Ord(E) = 144 of a three values' ShortInt holding
    /// 144 True (TO-DO-PAS "Native Pascal: Ord of an Enumeration and of a ByteBool or WordBool as dcc64's"); beside a constant
    /// within its type's range, an operand of its size or fewer bytes or one of 8, as its type, null.
    /// </summary>
    Expr? OrdComparison(BinaryOp kind, BinaryExpressionSyntax binary, HType leftType, HType rightType)
    {
        bool leftOrd = OrdOwnType(binary.Left, leftType) is not null;
        if (!leftOrd && OrdOwnType(binary.Right, rightType) is null) return null;
        var (other, ordType, otherType) = leftOrd ? (binary.Right, leftType, rightType) : (binary.Left, rightType, leftType);
        if (otherType is not PrimitiveType { IsInteger: true }) return null;
        if (compilation.GetConstantValue(other) is { } constant)
        {
            if (constant is not long value || value < int.MinValue || value > uint.MaxValue) return null;
            var (low, high) = RangeOf(ordType);
            if (value >= low && value <= high) return null;
        }
        else if (ByteSize(otherType) != 4) return null;
        var common = ordType.IsUnsigned ? HType.U32 : HType.I32;
        return new Binary(kind, Coerce(LowerExpression(binary.Left), leftType, common, binary.Left), Coerce(LowerExpression(binary.Right), rightType, common, binary.Right));
    }

    /// <summary>
    /// A comparison's operand in the type the two are compared in: an Integer operation dcc64 37.0 computes unsigned beside an
    /// operand of 8 bytes widened with zeros (W * W &gt; I of a Word W 65535 and an Int64 or a NativeInt I 1 True, as dcc64
    /// compares them; TO-DO-PAS "Native Pascal: A Constant Computed Unsigned Compared With a Typed Constant, as dcc64's", its
    /// probes), as a typed value as its type.
    /// </summary>
    Expr Compared(ExpressionSyntax operand, HType type, HType taken, HType common, ExpressionSyntax other) =>
        taken == HType.I32 && Sized(common) is var wide && (wide == HType.I64 || wide == HType.U64) && ComputedUnsigned(operand, taken)
        && TypeOf(other) is { } otherType && Conversions.IntegerSizeAndSign(otherType).Size == 8
            ? UnsignedOperand(operand, type, common)
            : Coerce(Coerce(LowerExpression(operand), type, taken, operand), taken, common, operand);

    /// <summary>
    /// The signs two integer operands are compared by where dcc64 37.0 compares them as numbers of 8 bytes, as its probes found
    /// (TO-DO-PAS "Native Pascal: A Constant Computed Unsigned Compared With a Typed Constant, as dcc64's"); null where they
    /// compare as before. An 8-byte operation dcc64 computes unsigned (PascalCompilation.IsComputedUnsignedConstant, a constant
    /// of one too) beside another: both unsigned ((S + U2) &lt; K of a K = High(UInt64) + Int64(0) True); beside a UInt64 or a
    /// NativeUInt (a constant of one too) signed, that one unsigned ((S + U) &lt; U True of an Int64 -7 and a UInt64 5); beside
    /// a signed operand of 8 bytes (an Int64, a NativeInt, an 8-byte subrange, a constant of one by its type, -Int64(1) too,
    /// which a comparison of constants takes by its value, PascalCompilation.ComparedShape) the left one signed and the right
    /// one unsigned, whichever is which ((S + U) &gt; S and S &gt; (S + U) both False, K = V False and K &lt; V and V &lt; K True of
    /// an Int64 V -1). A UInt64 beside a signed operand that is none of these: the UInt64 unsigned, the other signed (U &gt; S
    /// True of a UInt64 High(UInt64) and an Int64 or an Integer -1). Narrower operands beside an operation computed unsigned
    /// compare as before (CountsUnsigned).
    /// </summary>
    (bool LeftSigned, bool RightSigned)? WideSigns(BinaryExpressionSyntax binary, HType leftType, HType rightType)
    {
        var (leftSize, leftSigned) = TypeOf(binary.Left) is { } leftSymbol ? Conversions.IntegerSizeAndSign(leftSymbol) : (0, true);
        var (rightSize, rightSigned) = TypeOf(binary.Right) is { } rightSymbol ? Conversions.IntegerSizeAndSign(rightSymbol) : (0, true);
        bool leftComputed = leftSize == 8 && compilation.IsComputedUnsignedConstant(binary.Left);
        bool rightComputed = rightSize == 8 && compilation.IsComputedUnsignedConstant(binary.Right);
        if (leftComputed && rightComputed) return (false, false);
        if (leftComputed || rightComputed)
        {
            var (otherSize, otherSigned) = leftComputed ? (rightSize, rightSigned) : (leftSize, leftSigned);
            if (otherSize != 8) return null;
            return otherSigned || leftComputed ? (true, false) : (false, true);
        }
        if (leftSize == 8 && !leftSigned && !CountsUnsigned(binary.Right, rightType)) return (false, true);
        if (rightSize == 8 && !rightSigned && !CountsUnsigned(binary.Left, leftType)) return (true, false);
        return null;
    }

    /// <summary>A comparison's integer operand of WideSigns as an Int64 or as a UInt64 of its bits.</summary>
    Expr WideOperand(ExpressionSyntax operand, bool signed)
    {
        var type = signed ? HType.I64 : HType.U64;
        return compilation.GetConstantValue(operand) is { } value ? ConstantValue(value, type, operand) : Coerce(LowerExpression(operand), TypeOf(operand), type, operand);
    }

    /// <summary>
    /// An Int64 and a UInt64 compared as numbers (WideSigns): the signed one the lesser where it is negative, their bits compared
    /// unsigned otherwise; each operand evaluated once, the left one first.
    /// </summary>
    Expr MixedComparison(BinaryOp kind, Expr left, Expr right, bool leftSigned) =>
        Once(left, leftSigned ? HType.I64 : HType.U64, a => Once(right, leftSigned ? HType.U64 : HType.I64, b =>
        {
            var signed = leftSigned ? a : b;
            Expr bits = leftSigned ? new Binary(kind, new H.Convert(a, HType.U64), b) : new Binary(kind, a, new H.Convert(b, HType.U64));
            // A negative signed operand is below the unsigned one: left < right where it is the left one, left > right otherwise.
            bool whenNegative = kind == BinaryOp.Ne || (leftSigned ? kind is BinaryOp.Lt or BinaryOp.Le : kind is BinaryOp.Gt or BinaryOp.Ge);
            return whenNegative
                ? new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Lt, signed, new Const(0L, HType.I64)), bits)
                : new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ge, signed, new Const(0L, HType.I64)), bits);
        }));

    /// <summary>
    /// Whether a type is a 4-byte subrange from 0 within an Integer's bounds (0..70000, 0..2147483647), which the lowering
    /// holds as a Cardinal, so that it widens with zeros as dcc64 37.0 widens it, but which dcc64 writes and compares beside
    /// a signed operand as an Integer (Conversions.IntegerSizeAndSign; TO-DO-PAS "Native Pascal: A 4-Byte Subrange From 0
    /// Signed as dcc64").
    /// </summary>
    static bool IsSubrangeAsInteger(TypeSymbol? type, HType lowered) =>
        lowered == HType.U32 && type is { TypeKind: TypeKind.Subrange } && Conversions.IntegerSizeAndSign(type) is (4, true);

    /// <summary>Whether a comparison's operand is a signed integer of 4 bytes or fewer, or a negative constant, beside which such a subrange compares as an Integer.</summary>
    bool IsSignedBeside(ExpressionSyntax operand, HType type) => compilation.GetConstantValue(operand) switch
    {
        long value => value < 0,
        ulong => false,
        _ => type == HType.I8 || type == HType.I16 || type == HType.I32,
    };

    /// <summary>An integer constant of 0 or more, which compares with an unsigned value unsigned, as the binder types it beside one.</summary>
    bool NonNegative(ExpressionSyntax operand) => compilation.GetConstantValue(operand) switch
    {
        long value => value >= 0,
        ulong => true,
        _ => false,
    };

    /// <summary>
    /// The type two operands are compared in (a non-negative constant beside an unsigned operand counting as unsigned);
    /// null where they are not compared yet (strings).
    /// </summary>
    static HType? CommonType(HType left, HType right, bool ordered, bool leftUnsigned, bool rightUnsigned)
    {
        if (left is StringType || right is StringType) return null;
        if (left is PointerType or NullType && right is PointerType or NullType)
            return left == right && left is PointerType ? left : left is PointerType && right is NullType ? left
                : right is PointerType && left is NullType ? right : new PointerType(HType.Void);
        if (left == HType.Bool && right == HType.Bool) return ordered ? HType.U8 : HType.Bool;
        if (left == right) return left;
        if (left.IsFloating || right.IsFloating) return left == HType.F32 && right == HType.F32 ? HType.F32 : HType.F64;
        if (left.IsInteger && right.IsInteger) return (left.IsUnsigned || leftUnsigned) && (right.IsUnsigned || rightUnsigned) ? HType.U64 : HType.I64;
        return null;
    }

    Expr LowerUnary(UnaryExpressionSyntax unary)
    {
        if (OperatorAt(unary) is { } overload) return CallOperator(overload, [unary.Operand], unary);
        var op = unary.OperatorToken.Text.ToLowerInvariant();
        if (VariantUnary(op, unary) is { } variant) return variant;
        var resultType = TypeOf(unary);
        var result = Lower(resultType, unary);
        if (op == "not")
            return result == HType.Bool ? new H.Unary(UnaryOp.Not, Condition(unary.Operand)) : new H.Unary(UnaryOp.BitNot, LowerTo(unary.Operand, resultType));
        if (op == "-") return IsCurrency(result) ? CurrencyNegated(LowerTo(unary.Operand, resultType), result) : Negated(LowerTo(unary.Operand, resultType), result, unary);
        return LowerTo(unary.Operand, resultType);
    }
}
