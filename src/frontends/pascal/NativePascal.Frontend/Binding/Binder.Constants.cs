// Constant expressions (TO-DO-PAS "Native Pascal: Types and Constant Expressions"). DCC folds every expression whose
// operands are constants, wherever it is, and reports a division by zero or an overflow in one where it finds it; the
// binder does the same as it binds: an expression's ExpressionInfo carries its value where it is a constant's.
//   Values: an integer is a long (a ulong beyond Int64), computed exactly in decimal and checked to stay within 64 bits
//   (E2099); a real a double (Extended is Double on Win64), an infinity or NaN beyond its range (RealResult); a Boolean a bool; a character a char; a string a string; an
//   enumeration's member its ordinal as a long; a set a SetValue; nil NilValue.
//   Types: an integer literal is Integer, Cardinal, Int64 or UInt64, the first that holds it; an arithmetic result is
//   computed in the type the operation of its operands has, E2099 beyond it (FoldArithmetic), and is Integer, or Int64
//   where it does not fit, of an 8-byte operation that operation's type; not keeps its operand's type,
//   and, or and xor take the smallest integer type that holds both operands' types, and the shifts work on 32 bits, or
//   64 for an 8-byte operand (the Language Guide's rules); a real is Extended; a string literal of one character a Char.
//   The functions DCC evaluates in constant expressions: Abs, Chr, Hi, High, Length, Lo, Low, Odd, Ord, Pi, Pred, Round,
//   SizeOf, Sqr, Succ, Swap, Trunc; and value typecasts, which wrap an ordinal to the type's size and sign.
// A typed constant is a variable to a program, and no constant expression's operand (E2026 where one must be).
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>
/// The class of a real value by which dcc64 37.0 names the operations it is an operand of in E2010 and E2014
/// (Binder.RealClass): a Currency value, a Comp value carrying a Currency's scale (Scaled), a Comp value, an integer, an
/// untyped real constant dcc64 holds as a Comp (Constant), a currency literal (Literal), any other real (Double).
/// </summary>
internal enum RealOperand { Currency, Scaled, Comp, Integer, Constant, Literal, Double }

/// <summary>How dcc64 37.0 computes a real product or quotient (Binder.ScaledCallOf).</summary>
internal enum ScaledCall { None, CurrencyProduct, Quotient, IntegerByScaled, IntegerByComp }

internal sealed partial class Binder
{
    readonly Dictionary<TypeSymbol, TypeSymbol> setTypes = [];
    TypeSymbol[]? integerTypes;

    // ----- Values -----

    /// <summary>An integer constant's value as <see cref="ConstantSymbol.Value"/> holds it: a long, or a ulong beyond Int64.</summary>
    static object IntegerValue(decimal value) => value > long.MaxValue ? (ulong)value : (long)value;

    /// <summary>An integer value cut to an integer type of 1, 2 or 4 bytes, by its size and sign (Ord's, OrdResult); another's as it is.</summary>
    internal static decimal CutToSize(decimal value, TypeSymbol type)
    {
        int bits = (TypeLayout.Of(type).Size ?? 8) * 8;
        if (bits >= 64) return value;
        ulong raw = value < 0 ? unchecked((ulong)(long)value) : (ulong)value;
        ulong cut = raw & ((1UL << bits) - 1);
        bool signed = (type.Low ?? 0) < 0;
        return signed && cut >= 1UL << (bits - 1) ? (decimal)cut - (decimal)(1UL << bits) : cut;
    }

    /// <summary>An ordinal constant's ordinal: an integer's value, a Boolean's 0 or 1, a character's code, an enumeration member's.</summary>
    internal static decimal? OrdinalOf(object? value) => value switch
    {
        long l => l,
        ulong u => u,
        bool b => b ? 1 : 0,
        char c => c,
        _ => null,
    };

    /// <summary>A constant's ordinal as its type stores it: OrdinalOf, but a ByteBool's, a WordBool's or a LongBool's True -1, all ones.</summary>
    static decimal? OrdinalOf(object? value, TypeSymbol? type) => value is bool flag && TypeRelations.IsWideBoolean(type) ? (flag ? -1 : 0) : OrdinalOf(value);

    static double? RealOf(object? value) => value switch
    {
        double d => d,
        long l => l,
        ulong u => u,
        _ => null,
    };

    /// <summary>The constant of an ordinal type with an ordinal: a bool for a Boolean type, a char for a character type, else an integer.</summary>
    static object OrdinalValue(TypeSymbol type, decimal ordinal) => TypeRelations.Root(type).TypeKind switch
    {
        TypeKind.Boolean => ordinal != 0,
        TypeKind.Char => (char)ordinal,
        _ => IntegerValue(ordinal),
    };

    static bool IsIntegerType(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Integer;

    static bool IsOrdinalType(TypeSymbol? type) => type is not null && TypeRelations.Root(type) is { IsOrdinal: true } root
        && root.TypeKind is TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration;

    /// <summary>An 8-byte integer type (Int64, UInt64, NativeInt…), whose operations work on 64 bits.</summary>
    static bool IsWide(TypeSymbol? type) => type is not null && TypeLayout.Of(TypeRelations.Root(type)).Size == 8;

    /// <summary>An integer literal's type: Integer, Cardinal, Int64 or UInt64, the first that holds it.</summary>
    TypeSymbol LiteralIntegerType(decimal value) =>
        value >= int.MinValue && value <= int.MaxValue ? Types.Integer
        : value >= 0 && value <= uint.MaxValue ? Types.Cardinal
        : value >= long.MinValue && value <= long.MaxValue ? Types.Int64 : Types.UInt64;

    /// <summary>An arithmetic result's type: Integer, else Int64, else UInt64; Int64 at least where an operand is 8 bytes.</summary>
    TypeSymbol ArithmeticType(decimal value, bool wide) =>
        !wide && value >= int.MinValue && value <= int.MaxValue ? Types.Integer
        : value >= long.MinValue && value <= long.MaxValue ? Types.Int64 : Types.UInt64;

    /// <summary>The predefined integer types, System's ShortInt, Byte, SmallInt, Word, Integer, Cardinal, Int64 and UInt64.</summary>
    TypeSymbol[] IntegerTypes
    {
        get
        {
            if (integerTypes is null)
            {
                string[] names = ["ShortInt", "Byte", "SmallInt", "Word", "Integer", "Cardinal", "Int64", "UInt64"];
                integerTypes = new TypeSymbol[names.Length];
                for (int i = 0; i < names.Length; i++) integerTypes[i] = SystemType(names[i]);
            }
            return integerTypes;
        }
    }

    /// <summary>The smallest of the predefined integer types that holds the values from low to high (and, or and xor's result).</summary>
    TypeSymbol SmallestIntegerType(decimal low, decimal high)
    {
        foreach (var type in IntegerTypes)
            if (type.Low is { } typeLow && type.High is { } typeHigh && typeLow <= low && typeHigh >= high) return type;
        return low < 0 ? Types.Int64 : Types.UInt64;
    }

    /// <summary>The size of the least integer type that holds an integer constant's value, an unsigned one for a value from 0 (SizeOf's of an untyped constant).</summary>
    static long LeastIntegerSize(object value) => value switch
    {
        ulong unsigned when unsigned > long.MaxValue => 8,
        _ => Convert.ToInt64(value) switch
        {
            >= sbyte.MinValue and <= byte.MaxValue => 1,
            >= short.MinValue and <= ushort.MaxValue => 2,
            >= int.MinValue and <= uint.MaxValue => 4,
            _ => 8,
        },
    };

    /// <summary>An integer's 64 bits, two's complement.</summary>
    static ulong BitsOf(decimal value) => value < 0 ? unchecked((ulong)(long)value) : (ulong)value;

    /// <summary>An integer wrapped to an ordinal type's size and sign, as a value typecast takes it.</summary>
    static decimal Wrap(decimal value, TypeSymbol type)
    {
        // A subrange's own size and sign, as the lowering holds it, TSS(CBig) of a TSS = -5..5 a signed byte (dcc64 37.0's
        // -112 for $1234567890), not its host type's.
        var root = TypeRelations.Root(type);
        int size = type.Size ?? TypeLayout.Of(root).Size ?? 8;
        ulong bits = BitsOf(value);
        bool signed = (type.Low ?? root.Low ?? 0) < 0;
        if (size >= 8) return signed ? unchecked((long)bits) : bits;
        int width = size * 8;
        bits &= (1UL << width) - 1;
        if (signed && (bits >> (width - 1)) != 0) return (decimal)bits - (decimal)(1UL << width);
        return bits;
    }

    /// <summary>An integer result: E2099 where it is beyond Int64, or UInt64 where an operand is <paramref name="unsigned"/> 64 bits.</summary>
    ExpressionInfo IntegerResult(SyntaxToken at, decimal value, TypeSymbol type, bool unsigned = false)
    {
        if (value < long.MinValue || value > (unsigned ? ulong.MaxValue : long.MaxValue))
        {
            Report(at, BindingErrors.Overflow);
            return Failed;
        }
        return ExpressionInfo.Constant(IntegerValue(value), type);
    }

    /// <summary>
    /// An integer result in an operation's type (TO-DO-PAS "Native Pascal: E2099 for Integer Constant Expressions That
    /// Overflow"): E2099 where it is beyond the type's bounds, as dcc64 37.0 folds MaxInt + 1 and High(Cardinal) + 1, and
    /// then its bits in the type (Overflowed); of the operation's type (OperationResultType).
    /// </summary>
    ExpressionInfo CheckedIntegerResult(SyntaxToken at, decimal value, TypeSymbol operation)
    {
        if (value < long.MinValue || value > ulong.MaxValue || operation.Low is { } low && operation.High is { } high && (value < low || value > high))
        {
            Report(at, BindingErrors.Overflow);
            value = Overflowed(value, operation);
        }
        return ExpressionInfo.Constant(IntegerValue(value), OperationResultType(value, operation));
    }

    /// <summary>
    /// The type of a folded operation's integer result: the operation's where that is 8 bytes, which keeps it
    /// (PascalCompilation.IsUntypedConstant), or a Cardinal's beyond an Integer's values (3000000000 + 1, a variant's
    /// varLongWord by its value, as a shift's of a Cardinal is a Cardinal); else Integer, an untyped constant of its value
    /// (FoldOperandOf).
    /// </summary>
    TypeSymbol OperationResultType(decimal value, TypeSymbol operation) =>
        IsWide(operation) || operation == Types.Cardinal && value > int.MaxValue ? operation : ArithmeticType(value, false);

    /// <summary>
    /// An integer constant's value after its E2099: its low 64 bits in the operation's type, as dcc64 37.0 keeps the constant,
    /// so that a constant declared with it is a constant of that value later (TO-DO-PAS "Native Pascal: A Constant Whose
    /// Declaration Overflowed, Used Later": MaxInt + 1 -2147483648, High(Int64) + 1 Low(Int64), High(Cardinal) + 1 0,
    /// Cardinal(0) - 1 4294967295, Word(65535) * Word(65535) -131071, Pred(Low(Integer)) MaxInt).
    /// </summary>
    static decimal Overflowed(decimal value, TypeSymbol operation)
    {
        var low = value % 18446744073709551616m;
        if (low < 0) low += 18446744073709551616m;
        return Wrap(low, operation);
    }

    /// <summary>
    /// + - * div mod of integer constants as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: E2099 for Integer Constant
    /// Expressions That Overflow", its probes): in the type the operation of its operands has, as a variable's operation
    /// has it (IntegerOperation, of FoldOperandOf), E2099 where the result, or div's and mod's quotient, is beyond it
    /// (MaxInt + 1, 2147483647 + 1, High(Cardinal) + 1, Cardinal(0) - 1, Word(65535) * Word(65535), Low(Integer) div -1
    /// and mod -1); a UInt64 beside a signed operand computed as an Int64 of its bits, signed, E2099 beyond Int64, with
    /// dcc64's W1073 before it (SignedBesideUInt64: High(UInt64) + Int64(0) is -1, High(UInt64) div Int64(2) 0,
    /// UInt64(High(Int64)) + Int64(1) E2099), and so is an operation on such a constant (computed unsigned,
    /// IntegerOperand.ComputedUnsigned, which a variant holds as a varUInt64), without W1073; Low(Int64) * -1 of an Int64
    /// operation is Low(Int64) where -1 * Low(Int64) is E2099, as dcc64 37.0 folds them (UInt64(9223372036854775808) *
    /// Int64(-1) Low(Int64) with W1073; TO-DO-PAS "Native Pascal: UInt64(9223372036854775808) * Int64(-1) as Low(Int64) With
    /// W1073"). An Int64 of operands narrower than 8 bytes, beside a Cardinal-sized one, is dcc64's W1024
    /// (Cardinal(MaxInt) + MaxInt; TO-DO-PAS "Native Pascal: Warnings W1024 and W1021"), at the right operand's last token.
    /// </summary>
    ExpressionInfo FoldArithmetic(BinaryExpressionSyntax binary, SyntaxKind kind, IntegerOperand a, decimal m, IntegerOperand b, decimal n)
    {
        var op = binary.OperatorToken;
        // A UInt64 operand's value its bits: Low(Int64)'s 2^63 where -9223372036854775808 is the left operand itself (FoldOperandOf).
        if (a.IsUInt64 && m < 0) m += 18446744073709551616m;
        if (b.IsUInt64 && n < 0) n += 18446744073709551616m;
        bool mixed = a.IsUInt64 && !b.Unsigned || b.IsUInt64 && !a.Unsigned;
        if (mixed) (m, n) = (AsSigned64(m), AsSigned64(n));
        var operation = mixed ? Types.Int64 : IntegerOperation(kind, a, b, null).Type!;
        if (operation == Types.Int64 && !a.IsWide && !b.IsWide) Report(binary.Right.LastToken()!, BindingErrors.CombiningSignedAndUnsigned);
        SignedBesideUInt64(binary, a, b);
        if (operation == Types.Int64 && (mixed || a.ComputedUnsigned || b.ComputedUnsigned)) compilation.MarkComputedUnsigned(binary);
        decimal result;
        switch (kind)
        {
            case SyntaxKind.PlusToken:
                result = m + n;
                break;
            case SyntaxKind.MinusToken:
                result = m - n;
                break;
            case SyntaxKind.AsteriskToken:
                // Low(Int64) * -1 Low(Int64), as dcc64 37.0 folds it: it checks a product by dividing it by the right operand,
                // which gives Low(Int64) back there.
                result = operation == Types.Int64 && m == long.MinValue && n == -1 ? long.MinValue : m * n;
                break;
            default:
                var remainder = m % n;
                var quotient = (m - remainder) / n;
                result = kind == SyntaxKind.DivKeyword ? quotient : remainder;
                // Compared unlifted, as Stage 0 compiles no lifted decimal operator. The quotient's bits, or the remainder,
                // after the E2099, as dcc64 37.0 keeps the constant (Overflowed).
                if (operation.Low is { } low && operation.High is { } high && (quotient < low || quotient > high))
                {
                    Report(op, BindingErrors.Overflow);
                    result = Overflowed(result, operation);
                    return ExpressionInfo.Constant(IntegerValue(result), OperationResultType(result, operation));
                }
                break;
        }
        return CheckedIntegerResult(op, result, operation);
    }

    /// <summary>A 64-bit integer's value as an Int64 reads its bits: a UInt64's beyond Int64 less 2^64.</summary>
    static decimal AsSigned64(decimal value) => value > long.MaxValue ? value - 18446744073709551616m : value;

    /// <summary>
    /// dcc64's W1073 of a constant's + - * div mod of a UInt64 beside a signed operand, before its E2099 or its E2098, where
    /// its reading has got to, the token after the right operand; none beside a constant computed unsigned (K + UInt64(0)
    /// of K = High(UInt64) + Int64(0)), as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: UInt64(9223372036854775808) *
    /// Int64(-1) as Low(Int64) With W1073").
    /// </summary>
    void SignedBesideUInt64(BinaryExpressionSyntax binary, IntegerOperand a, IntegerOperand b)
    {
        if ((a.IsUInt64 && !b.Unsigned || b.IsUInt64 && !a.Unsigned) && !a.ComputedUnsigned && !b.ComputedUnsigned)
            Report(binary, BindingErrors.SignedBesideUInt64);
    }

    /// <summary>
    /// An integer constant operand of a folded operation as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2099 for Integer
    /// Constant Expressions That Overflow"): an operation's result of 8 bytes keeps its type (Int64(5) - 3 + MaxInt + MaxInt,
    /// parenthesized or a constant declared as one too), a sign's in its type only where it is the <paramref name="left"/>
    /// operand itself (-2147483648 - 1 an Int64's), a UInt64's sign there a UInt64 of its bits (-9223372036854775808 + 0 the
    /// UInt64 9223372036854775808, FoldArithmetic), and by its value as the right operand, as a sign's operand, parenthesized
    /// or a constant declared so ((-2147483648) - 1, K - 1 of K = -2147483648, 1 - -2147483648 and - -2147483648 an Integer's,
    /// E2099; 1 + -9223372036854775808 an Int64's; TO-DO-PAS "Native Pascal: A C# Constant of long.MinValue in the Pascal
    /// View"); another as a variable's operation takes it
    /// (IntegerOperandOf: an untyped constant, a 4-byte operation's result too, by its value, so that High(Cardinal) -
    /// High(Cardinal) - 1 is -1; a typecast's, a typed function's, MaxInt its type). An 8-byte operation's computed unsigned
    /// (PascalCompilation.IsComputedUnsignedConstant) is marked so.
    /// </summary>
    IntegerOperand FoldOperandOf(ExpressionSyntax syntax, ExpressionInfo info, bool left)
    {
        var operand = WideOperandOf(syntax, info, left);
        return operand.IsWide && operand.Signed && compilation.IsComputedUnsignedConstant(syntax) ? operand with { ComputedUnsigned = true } : operand;
    }

    /// <summary>A folded operation's integer operand as dcc64 37.0 takes it (FoldOperandOf), but whether it is computed unsigned.</summary>
    IntegerOperand WideOperandOf(ExpressionSyntax syntax, ExpressionInfo info, bool left)
    {
        var expression = syntax;
        bool closed = false;
        for (int depth = 0; depth < 32; depth++)
        {
            if (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            else if (compilation.GetSymbol(expression is MemberAccessExpressionSyntax access ? access.Name : expression) is ConstantSymbol { IsTyped: false, ValueSyntax: { } declared })
                expression = declared;
            else break;
            closed = true;
        }
        bool sign = expression is UnaryExpressionSyntax && !closed && left;
        if (sign && expression is UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.MinusToken } negation && compilation.GetType(negation.Operand) is { } negated
            && IsWide(negated) && TypeRelations.Root(negated).Low is { } least && least >= 0)
            return OperandOfType(Types.UInt64, false, null);
        if (info.Type is { } type && IsWide(type) && (expression is BinaryExpressionSyntax || sign))
            return OperandOfType(TypeRelations.Root(type), false, null);
        return IntegerOperandOf(syntax, info, info.Type!);
    }

    /// <summary>
    /// A real result, computed as a Double: beyond a Double's range an infinity, and NaN of an infinity less itself or times
    /// 0, with no error, as dcc64 37.0 folds 1e300 * 1e300 to +Inf, 1e308 * 10 / 100 to +Inf and K - K of such a K to NaN
    /// (TO-DO-PAS "Native Pascal: A Real Constant Beyond Double's Range Folded to an Infinity").
    /// </summary>
    ExpressionInfo RealResult(double value) => ExpressionInfo.Constant(value, Types.Extended);

    /// <summary>The type of a set of an ordinal type's values, which a set constructor's constant is of.</summary>
    TypeSymbol SetTypeOf(TypeSymbol? element)
    {
        if (element is null) return emptySetType;
        var root = TypeRelations.Root(element);
        if (!setTypes.TryGetValue(root, out var type))
        {
            type = new TypeSymbol("", TypeKind.Set, null) { ElementType = root };
            setTypes[root] = type;
        }
        return type;
    }

    static readonly TypeSymbol emptySetType = new("", TypeKind.Set, null);

    readonly Dictionary<TypeSymbol, TypeSymbol> classReferences = [];

    /// <summary>The type <c>class of</c> a class: Self's in a class method, a class name's as a value.</summary>
    TypeSymbol ClassReferenceTo(TypeSymbol type)
    {
        if (!classReferences.TryGetValue(type, out var reference))
        {
            reference = new TypeSymbol("", TypeKind.ClassReference, null) { ElementType = type };
            classReferences[type] = reference;
        }
        return reference;
    }

    // ----- Expressions that must be constants -----

    /// <summary>An expression where a constant must be (a constant's value, a bound, a label): E2026 where it is not one.</summary>
    ExpressionInfo BindConstantExpression(ExpressionSyntax expression, Scope scope)
    {
        var info = BindWantedConstant(expression, scope);
        if (info.IsConstant || info.IsError) return info;
        Report(expression, BindingErrors.ConstantExpressionExpected);
        return Failed;
    }

    /// <summary>Above 0 while an expression where a constant must be is bound (BindWantedConstant): an operand in error leaves its operator in error, no E2026 after it (Binder.Operators.cs, ErrorOperand).</summary>
    int constantWanted;

    /// <summary>An expression where a constant must be, bound (constantWanted).</summary>
    ExpressionInfo BindWantedConstant(ExpressionSyntax expression, Scope scope)
    {
        constantWanted++;
        var info = BindExpression(expression, scope);
        constantWanted--;
        return info;
    }

    /// <summary>
    /// Whether an ordinal constant is within an ordinal type's bounds; E1012 where it is not. A typecast's constant of the type
    /// itself is taken whatever its value, cut to the type's size as FoldTypecast cuts it, as dcc64 37.0 takes B := TSS(66),
    /// C := TColor(3) and a constant declared so (PascalCompilation.IsTypecastConstant). An integer constant beyond an integer
    /// type's bounds is warned of (W1012) and taken, cut to the type (CutToType); <paramref name="warned"/> says so.
    /// </summary>
    bool CheckRange(SyntaxNode at, TypeSymbol type, ExpressionInfo value, out bool warned)
    {
        warned = false;
        if (type.Low is not { } low || type.High is not { } high || OrdinalOf(value.Value) is not { } ordinal) return true;
        if (ordinal >= low && ordinal <= high) return true;
        if (value.Type is { } own && (own == type || TypeRelations.SameType(type, own)))
        {
            if (at is ExpressionSyntax given && compilation.IsTypecastConstant(given, value.Symbol)) return true;
            // Another constant of the type itself beyond its bounds (Succ(High(TSS)), Succ(Blue), a constant declared so): an
            // enumeration's is taken, an integer subrange's warned of (W1012) and taken, an enumeration subrange's is E1012, as
            // dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Succ and Pred Beyond a Type's Bounds as dcc64 Reports Them").
            if (type.TypeKind == TypeKind.Enumeration) return true;
            if (TypeRelations.Root(type).TypeKind == TypeKind.Integer)
            {
                Report(at, BindingErrors.OwnConstantViolatesSubrange);
                warned = true;
                return true;
            }
        }
        // An integer constant beyond an integer type's bounds, a subrange's too (B := 300, Result := 10000000000, a typed
        // constant's, an initialized variable's, a default parameter's, a for loop's bound): warned of (W1012) and assigned cut
        // to the type's size and sign, as dcc64 37.0 assigns it (TO-DO-PAS "Native Pascal: W1012 for an Integer Constant
        // Assigned Beyond Its Type"); a character's or an enumeration's beyond its subrange stays E1012.
        if (TypeRelations.Root(type).TypeKind == TypeKind.Integer && IsIntegerType(value.Type))
        {
            Report(at, BindingErrors.AssignedViolatesSubrange);
            warned = true;
            return true;
        }
        Report(at, BindingErrors.ConstantViolatesSubrange);
        return false;
    }

    /// <summary>
    /// An integer constant as an integer type holds it: within its bounds as it is, beyond them cut to the type's size and
    /// sign as dcc64 37.0 assigns it with W1012 (B := 300 is 44, a 0..70000's -1 stays -1; Conversions.IntegerSizeAndSign).
    /// </summary>
    static object CutToType(object value, TypeSymbol type)
    {
        if (OrdinalOf(value) is not { } ordinal || type.Low is not { } low || type.High is not { } high || ordinal >= low && ordinal <= high) return value;
        var (size, signed) = Conversions.IntegerSizeAndSign(type);
        ulong bits = BitsOf(ordinal);
        if (size >= 8) return signed ? unchecked((long)bits) : IntegerValue(bits);
        int width = size * 8;
        bits &= (1UL << width) - 1;
        if (signed && (bits >> (width - 1)) != 0) return (long)bits - (long)(1UL << width);
        return (long)bits;
    }

    /// <summary>
    /// A constant given to a type (a typed constant's value, a default parameter's): E2010 where the type does not take
    /// it, E1012 where it is beyond the type's bounds. The value as the type holds it (a real for a real type, a string for
    /// a string type), or null where it is wrong. Where it is <paramref name="stored"/> (a typed constant's, an initialized
    /// variable's, a default parameter's), an integer constant beyond its type under {$R+} is no constant, since dcc64 37.0
    /// converts it when the program runs, checked: W1012, then E2026 (TO-DO-PAS "Native Pascal: W1012 for an Integer
    /// Constant Assigned Beyond Its Type").
    /// </summary>
    object? ConstantFor(TypeSymbol target, ExpressionInfo value, SyntaxNode at, bool stored = false)
    {
        if (value.IsError || value.Type is null || target.TypeKind == TypeKind.Error) return null;
        var root = TypeRelations.Root(target);
        // A string constant given to a TGUID, as Delphi converts it ('{…}'), which the lowering makes with System's _MakeGUID;
        // E2204 where it is no GUID (TO-DO-PAS "Native Pascal: GUID Constants from Strings").
        if (value.Value is string guidText && IsGuidType(target))
        {
            if (IsGuidText(guidText)) return guidText;
            Report(at, BindingErrors.ImproperGuidSyntax);
            return null;
        }
        // A character constant given to a TGUID is no GUID's text (E2204); a constant of no string type E2010 naming its type and
        // 'AnsiString', as dcc64 37.0 reports them (G: TGUID = 5 'Integer' and 'AnsiString', = nil 'Pointer'; TO-DO-PAS "Native
        // Pascal: The Diagnostics dcc64 Gives Around a Generic Instance's SizeOf, absolute and Hint Directives, as dcc64", its
        // probes).
        if (IsGuidType(target) && value.IsConstant && !TypeRelations.IsAssignable(target, value.Type))
        {
            if (value.Value is char) Report(at, BindingErrors.ImproperGuidSyntax);
            else Report(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, ValueTypeName(at, value), "AnsiString"));
            return null;
        }
        bool assignable = value.Value switch
        {
            string or char when root is { TypeKind: TypeKind.Pointer, ElementType.TypeKind: TypeKind.Char } => true,
            string or char when FitsCharArray(target, value) => true,
            _ => TypeRelations.IsAssignable(target, value.Type),
        };
        if (!assignable)
        {
            ReportIncompatible(at, target, TypeRelations.MessageName(target), ValueTypeName(at, value), value.Type);
            return null;
        }
        if (NarrowToAnsiChar(at, target, value) is { } narrowed) value = narrowed;
        if (WidenToChar(at, target, value) is { } widened) value = widened;
        WarnNarrowedString(at, target, value);
        if (!CheckRange(at, target, value, out bool warned)) return null;
        if (warned && stored && at.FirstToken()?.Settings.IsOn('R') == true)
        {
            Report(at, BindingErrors.ConstantExpressionExpected);
            return null;
        }
        if (value.Value is SetValue set && root.ElementType is { Low: { } low, High: { } high })
        {
            foreach (var ordinal in set.Ordinals)
            {
                if (ordinal >= low && ordinal <= high) continue;
                Report(at, BindingErrors.ConstantViolatesSubrange);
                return null;
            }
        }
        return root.TypeKind switch
        {
            TypeKind.Real => RealOf(value.Value),
            TypeKind.Integer when value.Value is not null && IsIntegerType(value.Type) => CutToType(value.Value, target),
            TypeKind.String when value.Value is char c
                => TypeRelations.IsByteString(root) || root.MaxLength is not null ? c.ToString() : TextOf(value),
            TypeKind.String when root.MaxLength is { } length && value.Value is string s && s.Length > length => s[..length],
            _ => value.Value,
        };
    }

    /// <summary>
    /// A WideChar constant above #$FF given to an AnsiChar (a type whose root is AnsiChar) as dcc64 37.0 narrows it (TO-DO-PAS
    /// "Native Pascal: Character Constants Beyond Their Type as dcc64 Reports Them"): Windows' ANSI code page's byte for it, or
    /// the byte that fits it best (#300 'I', #$20AC 128, #$FFFF '?'; AnsiCodePage), <paramref name="lost"/> where that byte
    /// is another character; but a constant's name (KC, (KC), Unit.KC) its low byte (KC = #300 44, KE = #$20AC 172),
    /// <paramref name="named"/>. Null for another value or another type.
    /// </summary>
    char? NarrowedWideChar(SyntaxNode at, TypeSymbol target, ExpressionInfo value, out bool lost, out bool named)
    {
        lost = named = false;
        if (value.Value is not char wide || wide <= 0xFF || TypeRelations.Root(target) is not { TypeKind: TypeKind.Char, Size: 1 }) return null;
        var narrowed = (char)AnsiCodePage.Narrow(wide, out lost);
        named = at is ExpressionSyntax given && NamesConstant(given);
        return named ? (char)(wide & 0xFF) : narrowed;
    }

    /// <summary>
    /// A WideChar constant above #$FF given to an AnsiChar (an assignment's, a typed constant's, an argument's, a typecast's,
    /// a case label's, a set's element, Include's): the AnsiChar it narrows to (NarrowedWideChar), recorded for its expression
    /// so that the lowering gives it, with W1061 where it lost information, but a constant's name without, as dcc64 37.0
    /// narrows them (A := #300 'I' with W1061, A := KC of KC = #300 ',', A := #$20AC 128). Null for another value or type.
    /// </summary>
    ExpressionInfo? NarrowToAnsiChar(SyntaxNode at, TypeSymbol target, ExpressionInfo value)
    {
        if (NarrowedWideChar(at, target, value, out bool lost, out bool named) is not { } narrowed) return null;
        int code = (char)value.Value!;
        if (lost && !named) Report(at, (s, t) => BindingErrors.NarrowedWideChar(s, t, code));
        if (at is ExpressionSyntax given) compilation.Record(given, value.Type, narrowed);
        return ExpressionInfo.Constant(narrowed, value.Type!);
    }

    /// <summary>
    /// An AnsiChar constant of #128 to #255 given to a WideChar (an assignment's, a typed constant's, an argument's, a
    /// typecast's, a case label's, a comparison's operand): the Char the ANSI code page makes of its byte, recorded for its
    /// expression so that the lowering gives it, as dcc64 37.0 converts it (C := #128 and Char(#128) '€', 8364, of code page
    /// 1252; DecodedAsChar), but a constant's name its byte's code (C := K of K = #128 128). Null for another value or type,
    /// and for a name. (TO-DO-PAS "Native Pascal: Character Literals #128 to #255 as AnsiChar Values".)
    /// </summary>
    ExpressionInfo? WidenToChar(SyntaxNode at, TypeSymbol target, ExpressionInfo value)
    {
        if (value.Value is not char narrow || narrow < 0x80 || narrow > 0xFF || value.Type is null || !IsAnsiChar(value.Type)
            || TypeRelations.Root(target) is not { TypeKind: TypeKind.Char } wide || wide.Size == 1
            || at is not ExpressionSyntax given || !DecodedAsChar(given))
            return null;
        var widened = AnsiCodePage.Widen((byte)narrow);
        compilation.Record(given, Types.Char, widened);
        return ExpressionInfo.Constant(widened, Types.Char);
    }

    /// <summary>Whether a type is AnsiChar or one declared as it, or a subrange of it.</summary>
    static bool IsAnsiChar(TypeSymbol type) => TypeRelations.Root(type) is { TypeKind: TypeKind.Char, Size: 1 };

    /// <summary>
    /// Whether a string or a character constant is a value of an array of characters of one index (assigned, an argument, a
    /// typed constant's value), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A String Constant Assigned to an Array of
    /// Char"): of an array whose index starts at 0 one of no more characters than its elements, the rest #0 ('abc' and 'a'
    /// of an array[0..4] of Char, of an array[TE] of an enumeration from 0 too), of another one of as many characters as its
    /// elements ('abcde' of an array[1..5] of AnsiChar); E2010 for any other.
    /// </summary>
    static bool FitsCharArray(TypeSymbol target, ExpressionInfo value)
    {
        if (!value.IsConstant || value.Value is not (string or char) || value.Type is not { } type
            || TypeRelations.Root(type).TypeKind is not (TypeKind.String or TypeKind.Char)
            || TypeRelations.Root(target) is not { TypeKind: TypeKind.Array, IndexTypes.Count: 1 } array
            || array.ElementType is not { } element || TypeRelations.Root(element).TypeKind != TypeKind.Char
            || array.IndexTypes[0] is not { Low: { } low, High: { } high }) return false;
        var count = high - low + 1;
        int length = TextOf(value.Value).Length;
        return low == 0 ? length <= count : length == count;
    }

    /// <summary>
    /// Whether an AnsiChar constant given to a WideChar is the character the ANSI code page makes of its byte, as dcc64 37.0
    /// converts it (WidenToChar): a literal ((#128) too), a typecast (AnsiChar(128), AnsiChar(K) of K = #128), Succ and Pred
    /// of one; not a constant's name (K, KA of KA = AnsiChar(128)), which is its byte's code, nor a typecast to AnsiChar of a
    /// name of an AnsiChar constant no literal declares (AnsiChar(KA)), which is the name itself.
    /// </summary>
    bool DecodedAsChar(ExpressionSyntax syntax)
    {
        var bare = WithoutParentheses(syntax);
        if (NamesConstant(bare)) return false;
        return !(bare is InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast
            && compilation.GetSymbol(cast.Expression) is TypeSymbol castType && IsAnsiChar(castType) && NamesConstant(only.Expression)
            && compilation.GetType(only.Expression) is { } named && IsAnsiChar(named) && !DeclaredByLiteral(only.Expression));
    }

    /// <summary>
    /// Whether an expression is a character literal, in parentheses or not, or the name of an untyped constant declared as
    /// one (K = #200, KK = K), following the constants' declarations.
    /// </summary>
    bool DeclaredByLiteral(ExpressionSyntax syntax)
    {
        for (int depth = 0; depth < 8; depth++)
        {
            var expression = WithoutParentheses(syntax);
            if (expression is LiteralExpressionSyntax { Token.Kind: SyntaxKind.StringLiteralToken }) return true;
            var named = expression is MemberAccessExpressionSyntax access ? access.Name : expression;
            if (compilation.GetSymbol(named) is not ConstantSymbol { IsTyped: false, ValueSyntax: { } declared }) return false;
            syntax = declared;
        }
        return false;
    }

    /// <summary>
    /// A character's or a string's constant value as UTF-16 text: an AnsiChar's of #128 to #255 the character the ANSI code
    /// page makes of its byte (#128 '€' of code page 1252), as dcc64 37.0 joins it and gives it to a string; a byte string's
    /// of such a byte (FoldTypecast) the character its code page makes of it (UTF8String(#233) #$FFFD, TA1251(#233) 'й').
    /// </summary>
    static string TextOf(ExpressionInfo info) =>
        info.Value is char narrow && narrow is >= (char)0x80 and <= (char)0xFF && info.Type is { } type
        && (IsAnsiChar(type) || TypeRelations.IsByteString(TypeRelations.Root(type)))
            ? AnsiCodePage.Widen((byte)narrow, IsAnsiChar(type) ? 0 : ByteCodePage(type)).ToString() : TextOf(info.Value);

    /// <summary>A byte string type's code page, a RawByteString's ($FFFF) the ANSI code page's (0).</summary>
    internal static int ByteCodePage(TypeSymbol type) => TypeRelations.CodePageOf(type) is var page and not 0xFFFF ? page : 0;

    /// <summary>How a UTF-16 constant narrowed to a string of bytes loses information (WideStringLoss).</summary>
    enum WideStringNarrowing { None, ByteString, ShortString, RawBytes }

    /// <summary>
    /// How a UTF-16 constant (a Char's, a string's, a WideString's) narrowed to a string of bytes loses information, as dcc64
    /// 37.0 tells it (TO-DO-PAS "Native Pascal: W1058 and W1062 for a Wide Character Constant Given to an AnsiString or a
    /// ShortString"): ByteString for an AnsiString, a RawByteString or an AnsiString(N), and the types declared as them,
    /// where a character above #$FF has no byte in its code page, the ANSI code page for the first two (AnsiCodePage: #300;
    /// #$20AC of AnsiString(437)), and where a character of #$80 to #$FF has none in a code page other than the ANSI code
    /// page (#200 + 'x' 'Èx' of AnsiString(1251) and AnsiString(1250); TO-DO-PAS "Native Pascal: An AnsiChar Constant From
    /// #128 Given to a Byte String of Another Code Page", its probes); RawBytes for a RawByteString where no character is
    /// lost but one is from #$80 (#$20AC, #200 + 'x'), which dcc64 warns of with W1058 alone; ShortString for a short string
    /// so; ByteString for a UTF8String where a surrogate is not one of a pair (#$D800), which UTF-8 holds no bytes for
    /// (TO-DO-PAS "Native Pascal: W1057 for an Implicit String Cast"); None for another type, and for characters of #$FF or
    /// below in the ANSI code page or that the code page holds (#$20AC of the ANSI code page 1252, #$0410 of
    /// AnsiString(1251), #$2591 of AnsiString(437), any character but a lone surrogate of UTF-8).
    /// </summary>
    static WideStringNarrowing WideStringLoss(TypeSymbol target, ExpressionInfo value)
    {
        if (value.Value is not (string or char) || value.Type is null) return WideStringNarrowing.None;
        var source = TypeRelations.Root(value.Type);
        bool wide = source is { TypeKind: TypeKind.Char, Size: not 1 }
            || source.TypeKind == TypeKind.String && !TypeRelations.IsByteString(source) && !TypeRelations.IsShortString(source);
        bool shortString = TypeRelations.IsShortString(target);
        if (!wide || !shortString && !TypeRelations.IsByteString(target)) return WideStringNarrowing.None;
        int codePage = shortString ? 0 : TypeRelations.CodePageOf(target);
        var text = value.Value is char single ? single.ToString() : (string)value.Value;
        if (codePage == 65001) return LoneSurrogate(text) ? WideStringNarrowing.ByteString : WideStringNarrowing.None;
        bool raw = codePage == 0xFFFF;
        if (raw || codePage == AnsiCodePage.Number) codePage = 0;
        bool high = false;
        foreach (var character in text)
        {
            if (character < 0x80) continue;
            high = true;
            if (character <= 0xFF && codePage == 0) continue;
            AnsiCodePage.Narrow(character, out bool lost, codePage);
            if (lost) return shortString ? WideStringNarrowing.ShortString : WideStringNarrowing.ByteString;
        }
        return raw && high ? WideStringNarrowing.RawBytes : WideStringNarrowing.None;
    }

    /// <summary>
    /// A byte string constant (AnsiString(#200), UTF8String(#200), TA1251('x' + #$0418), a constant of their joins) given to
    /// a string of bytes, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: An AnsiChar Constant From #128 Given to a Byte
    /// String of Another Code Page", its probes of each such constant given to each byte and short string type): W1062 where
    /// its type's code page lost one of its characters (AnsiString(#$0418), RawByteString(#$0418), whatever it is given to);
    /// given to a byte string of another code page than its own that loses a character it holds (TA1251(#200) 'И' to an
    /// AnsiString, AnsiString(#200) 'È' to an AnsiString(1251)), W1058 'string' to the string's type, then W1062, after W1057
    /// 'UTF8String' to 'string' for a UTF8String of a byte that is no UTF-8 (UTF8String(#200)); nothing more given to a short
    /// string, a UTF8String or a RawByteString, nor for a RawByteString constant, which goes to any as it is. False where the
    /// value is no byte string constant.
    /// </summary>
    bool WarnByteStringConstant(SyntaxNode at, TypeSymbol target, ExpressionInfo value)
    {
        if (value.Value is not (string or char) || value.Type is null || !TypeRelations.IsByteString(value.Type)) return false;
        bool shortString = TypeRelations.IsShortString(target);
        if (!shortString && !TypeRelations.IsByteString(target)) return true;
        int own = TypeRelations.CodePageOf(value.Type);
        int ownPage = own is 0 or 0xFFFF ? AnsiCodePage.Number : own;
        var text = TextOf(value);
        // Its characters as its code page holds them, each lost one as the byte that fits it best ('?' for #$0418 of 1252).
        var kept = new System.Text.StringBuilder(text.Length);
        bool ownLost = false;
        foreach (var character in text)
        {
            if (character < 0x80 || ownPage == 65001)
            {
                kept.Append(character);
                continue;
            }
            byte narrow = AnsiCodePage.Narrow(character, out bool lost, ownPage);
            ownLost |= lost;
            kept.Append(lost ? AnsiCodePage.Widen(narrow, ownPage) : character);
        }
        if (ownLost) Report(at, BindingErrors.NarrowedWideString);
        if (shortString || own == 0xFFFF) return true;
        int targetPage = TypeRelations.CodePageOf(target) is 0 ? AnsiCodePage.Number : TypeRelations.CodePageOf(target);
        if (targetPage is 0xFFFF or 65001 || targetPage == ownPage) return true;
        foreach (var character in kept.ToString())
        {
            if (character < 0x80) continue;
            AnsiCodePage.Narrow(character, out bool lost, targetPage);
            if (!lost) continue;
            string to = TypeRelations.DisplayName(target);
            if (ownPage == 65001 && value.Value is char invalid && invalid >= 0x80)
                Report(at, (s, t) => BindingErrors.ImplicitStringCast(s, t, "UTF8String", "string"));
            Report(at, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "string", to));
            Report(at, BindingErrors.NarrowedWideString);
            break;
        }
        return true;
    }

    /// <summary>Whether a text holds a surrogate that is not one of a pair (#$D800 alone), which UTF-8 holds no bytes for.</summary>
    static bool LoneSurrogate(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            int code = text[i];
            if (code >= 0xD800 && code <= 0xDBFF && i + 1 < text.Length && text[i + 1] >= 0xDC00 && text[i + 1] <= 0xDFFF) i++;
            else if (code >= 0xD800 && code <= 0xDFFF) return true;
        }
        return false;
    }

    /// <summary>
    /// A UTF-16 constant given to a string of bytes (an assignment's, a typed constant's, an initialized variable's, a
    /// default parameter's, Result's, Exit's, an argument's) that loses information narrowed (WideStringLoss), as dcc64 37.0
    /// warns of it: W1058 naming the constant's type and the string's, then W1062, for a byte string (S := #300 'Char' to
    /// 'AnsiString', S := 'a' + #300 'string'), W1058 alone for a RawByteString given a character from #$80 that is not
    /// lost (R := #$20AC 'Char' to 'RawByteString'), W1057 then W1062 for a UTF8String (U8 := #$D800 'Char' to 'UTF8String');
    /// W1062 twice for a short string (SS := #300); a byte string constant's as WarnByteStringConstant warns of it. Then
    /// W1014 for a string constant longer than the short string type (string[N]) it is given to, which dcc64 cuts to its
    /// length (S5 := 'abcdefgh' STRING[5]; TO-DO-PAS "Native Pascal: W1014 for a String Constant Cut to a Short String", its
    /// probes). Then W1062 for one given to a PAnsiChar that loses information (AnsiPointerLoss).
    /// </summary>
    void WarnNarrowedString(SyntaxNode at, TypeSymbol target, ExpressionInfo value)
    {
        var loss = WarnByteStringConstant(at, target, value) ? WideStringNarrowing.None : WideStringLoss(target, value);
        switch (loss)
        {
            case WideStringNarrowing.ByteString or WideStringNarrowing.RawBytes:
                string from = TypeRelations.DisplayName(value.Type!), to = TypeRelations.DisplayName(target);
                if (TypeRelations.CodePageOf(target) == 65001) Report(at, (s, t) => BindingErrors.ImplicitStringCast(s, t, from, to));
                else Report(at, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, from, to));
                if (loss == WideStringNarrowing.ByteString) Report(at, BindingErrors.NarrowedWideString);
                break;
            case WideStringNarrowing.ShortString:
                Report(at, BindingErrors.NarrowedWideString);
                Report(at, BindingErrors.NarrowedWideString);
                break;
        }
        if (TypeRelations.Root(target) is { TypeKind: TypeKind.String, MaxLength: { } length } && value.Value is string text
            && text.Length > length)
            Report(at, (s, t) => BindingErrors.StringConstantTruncated(s, t, length));
        if (AnsiPointerLoss(target, value)) Report(at, BindingErrors.NarrowedWideString);
    }

    /// <summary>
    /// Whether a UTF-16 constant (a Char's, a string's) given to a PAnsiChar (assigned, a typed constant's value, an argument)
    /// has a character the ANSI code page holds no byte for, which is W1062 there, as dcc64 37.0 warns of it, the character
    /// then '?' or the code page's nearest (PA := #$0080, Chr($80), 'a'#$0100; TO-DO-PAS "Native Pascal: #$80 Given to a
    /// PAnsiChar as dcc64's Byte", its probes); an AnsiChar constant (#$80) is its own byte, no loss.
    /// </summary>
    static bool AnsiPointerLoss(TypeSymbol target, ExpressionInfo value)
    {
        if (value.Value is not (string or char) || value.Type is null
            || TypeRelations.Root(target) is not { TypeKind: TypeKind.Pointer, ElementType: { } element }
            || TypeRelations.Root(element) is not { TypeKind: TypeKind.Char, Size: 1 })
            return false;
        var source = TypeRelations.Root(value.Type);
        bool wide = source is { TypeKind: TypeKind.Char, Size: not 1 }
            || source.TypeKind == TypeKind.String && !TypeRelations.IsByteString(source) && !TypeRelations.IsShortString(source);
        if (!wide) return false;
        foreach (var character in value.Value is char single ? single.ToString() : (string)value.Value)
            if (character >= 0x80)
            {
                AnsiCodePage.Narrow(character, out bool lost);
                if (lost) return true;
            }
        return false;
    }

    /// <summary>
    /// An array of characters (TypeRelations.CharArrayElement) given to a string of characters of the other size (an
    /// assignment's, Result's, Exit's, an argument's; not a typecast's), as dcc64 37.0 warns of it, naming the array's element
    /// type and the string's (TO-DO-PAS "Native Pascal: Character Arrays Assigned to a String as dcc64"): an array of Char to
    /// a byte string W1058 ('Char' to 'AnsiString', 'RawByteString', a type of AnsiString(1251)'s name), W1057 to a UTF8String;
    /// an array of AnsiChar to a string or a WideString W1057 ('AnsiChar' to 'string'); an open array of characters too
    /// (TO-DO-PAS "Native Pascal: An Open Array of Characters Given to a String, as dcc64": S := AA, AnS := A). Nothing for
    /// another value or type.
    /// </summary>
    void WarnCharArrayString(SyntaxNode at, TypeSymbol target, TypeSymbol valueType)
    {
        if (TypeRelations.TextArrayElement(valueType) is not { } element || TypeRelations.Root(target) is not { TypeKind: TypeKind.String } root
            || root.MaxLength is not null || TypeRelations.Root(valueType).ElementType is not { } named)
            return;
        string from = TypeRelations.DisplayName(named), to = TypeRelations.DisplayName(target);
        if (element.Size == 1)
        {
            if (!TypeRelations.IsByteString(root)) Report(at, (s, t) => BindingErrors.ImplicitStringCast(s, t, from, to));
        }
        else if (TypeRelations.IsByteString(root))
        {
            if (TypeRelations.CodePageOf(target) == 65001) Report(at, (s, t) => BindingErrors.ImplicitStringCast(s, t, from, to));
            else Report(at, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, from, to));
        }
    }

    /// <summary>
    /// A value that is no constant given to a string parameter (Binder.Calls.cs' ArgumentRange), as dcc64 37.0 warns of its
    /// conversion (TO-DO-PAS "Native Pascal: E2494 Lines and W1057 or W1058 Beside E2251", its probes of each text type given
    /// to each string type): UTF-16 text (a string, a WideString, a PChar named 'PWideChar', a Char) or a Variant to a byte
    /// string W1058, to a UTF8String W1057, and to a short string W1058 naming 'ShortString' (a Char's as 'string', a PChar's
    /// nothing); bytes (a byte string, a short string, a PAnsiChar, an AnsiChar) to a string or a WideString W1057; a byte
    /// string to another of another code page, the ANSI code page AnsiString's, the two steps it converts through: W1057 to
    /// 'string', then from 'string' to the string as UTF-16 text would be ('AnsiString' to 'string' and 'string' to
    /// 'UTF8String' for a UTF8String), nothing to or from a RawByteString. Nothing for another value or type. So TA(PC) of an
    /// AnsiString parameter is W1058 'PWideChar' to 'AnsiString', and UR(A) of overloads of a UTF8String and a RawByteString
    /// W1057 'AnsiString' to 'string' after its E2251, as for the first of them, its second step's W1057 left out by the
    /// warnings' flood control after an error (Binder.cs' Flood). A join is warned of by its type, as dcc64 types it
    /// (Binder.Operators.cs' JoinedType: A := SS + SS nothing, S := SS + SS 'AnsiString' to 'string').
    /// </summary>
    void WarnStringArgument(SyntaxNode at, TypeSymbol target, ExpressionInfo value)
    {
        if (value.IsConstant || value.IsError || value.Type is not { } type
            || TypeRelations.Root(target) is not { TypeKind: TypeKind.String } to) return;
        var from = TypeRelations.Root(type);
        bool wide = from.TypeKind == TypeKind.Variant || from is { TypeKind: TypeKind.Char, Size: not 1 }
            || from.TypeKind == TypeKind.String && from.MaxLength is null && !TypeRelations.IsByteString(from)
            || TypeRelations.CharPointerElement(from) is { Size: not 1 };
        bool bytes = from is { TypeKind: TypeKind.Char, Size: 1 } || from.TypeKind == TypeKind.String && !wide
            || TypeRelations.CharPointerElement(from) is { Size: 1 };
        string source = TypeRelations.MessageName(type), named = TypeRelations.MessageName(target);
        if (wide)
        {
            if (to.MaxLength is not null)
            {
                if (from.TypeKind == TypeKind.Pointer) return;
                string shortSource = from.TypeKind == TypeKind.Char ? "string" : source;
                Report(at, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, shortSource, "ShortString"));
            }
            else if (TypeRelations.IsByteString(to))
            {
                if (TypeRelations.CodePageOf(target) == 65001) Report(at, (s, t) => BindingErrors.ImplicitStringCast(s, t, source, named));
                else Report(at, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, source, named));
            }
            return;
        }
        if (!bytes || to.MaxLength is not null) return;
        if (!TypeRelations.IsByteString(to))
        {
            Report(at, (s, t) => BindingErrors.ImplicitStringCast(s, t, source, named));
            return;
        }
        if (from.TypeKind != TypeKind.String || from.MaxLength is not null) return;
        int sourcePage = TypeRelations.CodePageOf(type), targetPage = TypeRelations.CodePageOf(target);
        if (sourcePage == 0xFFFF || targetPage == 0xFFFF
            || (sourcePage == 0 ? AnsiCodePage.Number : sourcePage) == (targetPage == 0 ? AnsiCodePage.Number : targetPage)) return;
        Report(at, (s, t) => BindingErrors.ImplicitStringCast(s, t, source, "string"));
        if (targetPage == 65001) Report(at, (s, t) => BindingErrors.ImplicitStringCast(s, t, "string", named));
        else Report(at, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "string", named));
    }

    /// <summary>
    /// A UTF-16 constant beside a string of bytes in + or a comparison that loses information narrowed to it (WideStringLoss):
    /// W1062, twice beside a short string, without W1058, as dcc64 37.0 warns of it (S + #300, #300 + S, S = #300, SS + #300,
    /// A51 + ('a' + #200) of an AnsiString(1251)); nothing beside a RawByteString that loses none (R + ('a' + #200)).
    /// </summary>
    void WarnNarrowedOperand(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right, TypeSymbol leftType, TypeSymbol rightType)
    {
        if (left.IsConstant == right.IsConstant) return;
        var (syntax, constant, other) = right.IsConstant ? (binary.Right, right, leftType) : (binary.Left, left, rightType);
        var loss = WideStringLoss(other, constant);
        if (loss is WideStringNarrowing.None or WideStringNarrowing.RawBytes) return;
        Report(syntax, BindingErrors.NarrowedWideString);
        if (loss == WideStringNarrowing.ShortString) Report(syntax, BindingErrors.NarrowedWideString);
    }

    /// <summary>Whether an expression is an untyped constant's name, in parentheses or not (KC, (KC), Unit.KC).</summary>
    bool NamesConstant(ExpressionSyntax expression)
    {
        var bare = WithoutParentheses(expression);
        return bare is IdentifierNameSyntax or MemberAccessExpressionSyntax
            && compilation.GetSymbol(bare is MemberAccessExpressionSyntax access ? access.Name : bare) is ConstantSymbol { IsTyped: false };
    }

    /// <summary>Whether a type is System's TGUID, which a string constant converts to.</summary>
    bool IsGuidType(TypeSymbol type) => TypeRelations.Root(type) is { TypeKind: TypeKind.Record } root && root == TypeRelations.Root(SystemType("TGUID"));

    /// <summary>Whether a string is a GUID as Delphi writes one: 32 hexadecimal digits grouped 8-4-4-4-12, in braces.</summary>
    internal static bool IsGuidText(string text) =>
        text.Length == 38 && text[0] == '{' && text[37] == '}' && text[9] == '-' && text[14] == '-' && text[19] == '-' && text[24] == '-' && Guid.TryParse(text, out _);

    // ----- Folding -----

    ExpressionInfo BindLiteral(LiteralExpressionSyntax literal)
    {
        var token = literal.Token;
        switch (token.Kind)
        {
            case SyntaxKind.IntegerLiteralToken:
                return token.Value is ulong integer ? ExpressionInfo.Constant(IntegerValue(integer), LiteralIntegerType(integer)) : Failed;
            case SyntaxKind.RealLiteralToken:
                return token.Value is double real ? ExpressionInfo.Constant(real, Types.Extended) : Failed;
            case SyntaxKind.StringLiteralToken:
                var text = LiteralText(token, out var ansiChar);
                if (ansiChar is { } single) return ExpressionInfo.Constant(single, Types.AnsiChar);
                return text.Length == 1 ? ExpressionInfo.Constant(text[0], Types.Char) : ExpressionInfo.Constant(text, Types.String);
            case SyntaxKind.NilKeyword:
                return ExpressionInfo.Constant(NilValue.Instance, Types.Nil);
            default:
                return ExpressionInfo.Unknown;
        }
    }

    /// <summary>
    /// A character string's value as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Character Literals #128 to #255 as AnsiChar
    /// Values"): under {$HIGHCHARUNICODE OFF}, Delphi's default, a control string of #128 to #255 written in decimal or in one
    /// or two hexadecimal digits (#128, #0233, #$C8, not #$0080) is an AnsiChar, so that one alone is the AnsiChar of that
    /// byte (<paramref name="ansiChar"/>) and one among other characters the character the ANSI code page makes of it
    /// ('a'#128 'a€' of code page 1252); and a quoted character the ANSI code page holds as a byte of #128 or above ('é',
    /// '€'), written alone, is the AnsiChar of that byte under either setting, others a Char ('Ā', 'й'). The lexer's value
    /// where its text holds no control string, or a multiline string.
    /// </summary>
    static string LiteralText(SyntaxToken token, out char? ansiChar)
    {
        ansiChar = null;
        var value = token.Value as string ?? token.ValueText;
        var text = token.Text;
        if (!text.Contains('#')) return Quoted(value, ref ansiChar);
        bool highCharUnicode = token.Settings.Option("HIGHCHARUNICODE") == "ON";
        var builder = new System.Text.StringBuilder();
        int quoted = 0;
        char? lastAnsi = null;
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '\'')
            {
                int quotes = 0;
                while (i + quotes < text.Length && text[i + quotes] == '\'') quotes++;
                if (quotes >= 3 && quotes % 2 == 1) return value;
                for (i++; i < text.Length; i++)
                {
                    if (text[i] != '\'') builder.Append(text[i]);
                    else if (i + 1 < text.Length && text[i + 1] == '\'') builder.Append(text[++i]);
                    else break;
                    quoted++;
                }
                i++;
                continue;
            }
            if (text[i] != '#') return value;
            int radix = i + 1 < text.Length && text[i + 1] == '$' ? 16 : 10;
            int start = i + (radix == 16 ? 2 : 1), end = start;
            while (end < text.Length && (radix == 16 ? char.IsAsciiHexDigit(text[end]) : char.IsAsciiDigit(text[end]))) end++;
            uint code = 0;
            for (int d = start; d < end; d++)
                code = unchecked(code * (uint)radix + (uint)(text[d] <= '9' ? text[d] - '0' : (text[d] | 0x20) - 'a' + 10));
            i = end;
            if (!highCharUnicode && code is >= 0x80 and <= 0xFF && (radix == 10 || end - start <= 2))
            {
                builder.Append(AnsiCodePage.Widen((byte)code));
                lastAnsi = (char)code;
            }
            else if (code > 0x10FFFF || end == start) continue;
            else if (code > 0xFFFF) builder.Append((char)(0xD800 + ((code - 0x10000) >> 10))).Append((char)(0xDC00 + (code & 0x3FF)));
            else builder.Append((char)code);
        }
        value = builder.ToString();
        if (value.Length != 1) return value;
        if (quoted == 1) return Quoted(value, ref ansiChar);
        ansiChar = lastAnsi;
        return value;

        // A quoted character alone that the ANSI code page holds as a byte of #128 or above: that byte's AnsiChar.
        static string Quoted(string value, ref char? ansiChar)
        {
            if (value.Length == 1 && value[0] >= 0x80 && AnsiCodePage.Narrow(value[0], out bool lost) is var narrow && !lost && narrow >= 0x80)
                ansiChar = (char)narrow;
            return value;
        }
    }

    /// <summary>A unary operator on a constant: - and + on numbers, not on Booleans and integers (E2015 on others).</summary>
    ExpressionInfo FoldUnary(UnaryExpressionSyntax unary, ExpressionInfo operand)
    {
        var type = operand.Type!;
        switch (unary.OperatorToken.Kind)
        {
            case SyntaxKind.MinusToken or SyntaxKind.PlusToken:
                bool negate = unary.OperatorToken.Kind == SyntaxKind.MinusToken;
                if (IsIntegerType(type) && OrdinalOf(operand.Value) is { } integer)
                {
                    // In the operation's type as dcc64 37.0 gives it (IntegerUnary), E2099 beyond it: -Low(Integer), -Low(Int64)
                    // (TO-DO-PAS "Native Pascal: E2099 for Integer Constant Expressions That Overflow"); -C of a Cardinal an Int64;
                    // its operand by its value where that is a sign itself (- -2147483648 E2099, FoldOperandOf). A UInt64's sign
                    // E2099 but of 0 and of 2^63, whose sign is Low(Int64), an Int64, as dcc64 37.0 folds -9223372036854775808,
                    // -$8000000000000000 and -UInt64(9223372036854775808) (TO-DO-PAS "Native Pascal: A C# Constant of
                    // long.MinValue in the Pascal View").
                    var result = negate ? -integer : integer;
                    var unaryOperation = IntegerUnary(unary.OperatorToken.Kind, type, FoldOperandOf(unary.Operand, operand, false));
                    var operation = unaryOperation.Type!;
                    if (negate && operation == Types.UInt64 && result == long.MinValue) return ExpressionInfo.Constant(long.MinValue, Types.Int64);
                    if (negate) return CheckedIntegerResult(unary.OperatorToken, result, operation);
                    // + keeps its operation's type, an Integer taken as unsigned of an unsigned operand (+5 and +Byte(5) a
                    // variant's varLongWord, +Integer(5) a varInteger, PascalCompilation.IsUntypedConstant), as dcc64 37.0 takes
                    // it (TO-DO-PAS "Native Pascal: A Variant Given an 8-Byte Operation's Constant, as dcc64's").
                    MarkComputedUnsignedOf(unary, operation);
                    return ExpressionInfo.Constant(IntegerValue(integer), operation) with { TakenUnsigned = unaryOperation.TakenUnsigned };
                }
                if (operand.Value is double real) return ExpressionInfo.Constant(negate ? -real : real, Types.Extended);
                break;
            case SyntaxKind.NotKeyword:
                // Of a Boolean typecast's constant, by the ordinal it keeps, not Boolean(256) False, as dcc64 37.0 folds it (BooleanCastOrdinal).
                if (operand.Value is bool && BooleanCastOrdinal(unary) is { } kept) return ExpressionInfo.Constant(KeptTruth(kept), type);
                if (operand.Value is bool b) return ExpressionInfo.Constant(!b, type);
                if (IsIntegerType(type) && OrdinalOf(operand.Value) is { } bits)
                {
                    // not of a constant narrower than a Cardinal in an Integer's 32 bits, by its value (not Byte(5) -6, where a
                    // variable's not B is a Byte's 250), as dcc64 37.0 folds it (TO-DO-PAS "Native Pascal: A Variant Given an
                    // 8-Byte Operation's Constant, as dcc64's").
                    if (TypeLayout.Of(TypeRelations.Root(type)).Size < 4) return ExpressionInfo.Constant(IntegerValue(-1 - bits), Types.Integer);
                    MarkComputedUnsignedOf(unary, type);
                    return ExpressionInfo.Constant(IntegerValue(Wrap(~BitsOf(bits), type)), type);
                }
                break;
        }
        Report(unary.OperatorToken, BindingErrors.OperatorNotApplicable);
        return Failed;
    }

    /// <summary>+ or not of an Int64 constant computed unsigned, one again (not (High(UInt64) + Int64(0)) a variant's varUInt64), as dcc64 37.0 keeps it.</summary>
    void MarkComputedUnsignedOf(UnaryExpressionSyntax unary, TypeSymbol operation)
    {
        if (TypeRelations.Root(operation) == Types.Int64 && compilation.IsComputedUnsignedConstant(unary.Operand)) compilation.MarkComputedUnsigned(unary);
    }

    /// <summary>
    /// A binary operator on constants: arithmetic, logic and shifts, comparisons, set operations, membership,
    /// concatenation. E2010 where the operands are of incompatible types, E2015 where the operator does not take them.
    /// </summary>
    ExpressionInfo FoldBinary(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right)
    {
        var op = binary.OperatorToken;
        var kind = op.Kind;
        bool negated = false;
        if (kind == SyntaxKind.NotKeyword && binary.SecondOperatorToken is { Kind: SyntaxKind.InKeyword })
        {
            kind = SyntaxKind.InKeyword;
            negated = true;
        }
        var leftType = left.Type!;
        var rightType = right.Type!;
        var a = TypeRelations.Root(leftType);
        var b = TypeRelations.Root(rightType);

        if (kind == SyntaxKind.InKeyword)
        {
            if (right.Value is not SetValue members || OrdinalOf(left.Value) is not { } element) return OperatorNotApplicable(op);
            if (rightType.ElementType is { } elementType && !TypeRelations.AreCompatible(leftType, elementType))
            {
                var memberName = MemberName(binary.Left, left);
                Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, memberName, SetElementName(elementType)));
                return Failed;
            }
            WarnWideCharIn(op, leftType);
            return ExpressionInfo.Constant(element >= 0 && element <= 255 && members.Contains((int)element) != negated, Types.Boolean);
        }
        if (kind is SyntaxKind.IsKeyword or SyntaxKind.AsKeyword) return OperatorNotApplicable(op);
        // Constant pointers ordered where dcc64 37.0 orders their types (TypeComparison, OrderedReferences), by their
        // addresses (Compare): PChar(1) < PChar(2) True, PChar(5) < nil False, Pointer(1) < Pointer(2) E2015 (TO-DO-PAS
        // "Native Pascal: Pointers Ordered as dcc64 Refuses Them").
        if (IsComparison(kind) && kind is not (SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken)
            && left.Value is PointerValue or NilValue && right.Value is PointerValue or NilValue)
        {
            var ordered = TypeComparison(op, kind, leftType, rightType, a, b);
            return ordered.IsError ? ordered : Compare(op, kind, left, right);
        }
        // Operands of different kinds, and + of two Booleans or enumerations, as dcc64 37.0 reports them (MismatchedOperands:
        // 'a' + 1 E2008, 'a' * 2 E2015, 'abc' - 1 E2010 'string' and 'Integer'), the operands named as values ('abc' = KU of
        // KU = High(UInt64) 'string' and 'Int64').
        var operands = new Operands(binary, left, right);
        // A constant beside nil as a value is (NilOperand: 'a' = nil, nil + 'a', 1.5 = nil, Red + nil E2008; 1 = nil, 'a' - nil
        // E2015), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: W1058 Before E2008 of a Char Beside nil"); a string's E2010.
        if ((a.TypeKind == TypeKind.Nil) != (b.TypeKind == TypeKind.Nil) && NilOperand(op, kind, a.TypeKind == TypeKind.Nil ? b : a, null) is { } refused)
            return refused;
        if (!TypeRelations.AreCompatible(leftType, rightType))
        {
            var mismatched = MismatchedOperands(op, kind, leftType, rightType, false, operands) ?? Incompatible(op, leftType, rightType, operands);
            // Sets of element types that differ, in a true constant's value: their error, and a set all the same, of the left
            // one's type, holding what the operator gives, which its uses check, as dcc64 37.0 takes it (SR = ['a'] + [1.5]:
            // S := SR E2010 'string' and 'Set', 1 in SR E2010 'Integer' and 'AnsiChar'; [1] * ['a'] holds nothing, as a for-in
            // loop over it shows; TO-DO-PAS "Native Pascal: A Set Constant Without a Declared Type, as dcc64", its probes).
            if (trueConstantValue > 0 && mismatched.IsError && left.Value is SetValue leftSet && right.Value is SetValue rightSet
                && FoldedSets(kind, leftSet, rightSet, leftType) is { } joined)
                return joined;
            return mismatched;
        }
        if (kind == SyntaxKind.PlusToken && a.TypeKind == b.TypeKind && a.TypeKind is TypeKind.Boolean or TypeKind.Enumeration)
            return MismatchedOperands(op, kind, leftType, rightType) ?? OperatorNotApplicable(op);

        switch (kind)
        {
            // A Boolean typecast's constant by the ordinal it keeps, Boolean(5) = True False, as dcc64 37.0 compares it (KeptBoolean).
            case SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken or SyntaxKind.LessThanToken or SyntaxKind.GreaterThanToken
                or SyntaxKind.LessThanEqualsToken or SyntaxKind.GreaterThanEqualsToken:
                // Two integer constants compared: W1021, W1022 and W1023 as for a value (Binder.Operators.cs' WarnIntegerComparison).
                if (a.TypeKind == TypeKind.Integer && b.TypeKind == TypeKind.Integer) WarnIntegerComparison(binary, left, right, leftType, rightType);
                return Compare(op, kind, KeptBoolean(binary.Left, BesideUnsigned64(binary.Left, left, binary.Right, right)),
                    KeptBoolean(binary.Right, BesideUnsigned64(binary.Right, right, binary.Left, left)));
        }

        // Sets: union, difference, intersection (FoldedSets).
        if (left.Value is SetValue x && right.Value is SetValue y)
            return FoldedSets(kind, x, y, leftType.ElementType is not null ? leftType : rightType) ?? OperatorNotApplicable(op);

        // Strings and characters: concatenation.
        if (TypeRelations.IsTextual(a) && TypeRelations.IsTextual(b))
        {
            if (kind != SyntaxKind.PlusToken) return OperatorNotApplicable(op);
            // An AnsiChar of #128 to #255 the character the ANSI code page makes of it ('a' + #128 'a€'), of the type dcc64
            // 37.0 gives the join (ConstantJoinType: 'a' + #128 a string, #128 + #129 an AnsiString).
            return ExpressionInfo.Constant(TextOf(left) + TextOf(right), ConstantJoinType(leftType, rightType));
        }

        // Booleans: logic; of a Boolean typecast's constant by the ordinal it keeps, Boolean(256) and True True, Boolean(256) or
        // False False, as dcc64 37.0 folds it (BooleanCastOrdinal).
        if (left.Value is bool p && right.Value is bool q)
        {
            if (kind is SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword && BooleanCastOrdinal(binary) is { } kept)
                return ExpressionInfo.Constant(KeptTruth(kept), leftType);
            return kind switch
            {
                SyntaxKind.AndKeyword => ExpressionInfo.Constant(p && q, leftType),
                SyntaxKind.OrKeyword => ExpressionInfo.Constant(p || q, leftType),
                SyntaxKind.XorKeyword => ExpressionInfo.Constant(p ^ q, leftType),
                _ => OperatorNotApplicable(op),
            };
        }

        // Integers: exact arithmetic, logic on their bits, shifts.
        if (a.TypeKind == TypeKind.Integer && b.TypeKind == TypeKind.Integer && OrdinalOf(left.Value) is { } m && OrdinalOf(right.Value) is { } n)
        {
            try
            {
                switch (kind)
                {
                    case SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken or SyntaxKind.DivKeyword or SyntaxKind.ModKeyword:
                        // div and mod by 0: E2098, then 0 in the operation's type, as dcc64 37.0 keeps the constant (TO-DO-PAS
                        // "Native Pascal: A Constant Whose Declaration Overflowed, Used Later": KD = 1 div 0 an Integer 0).
                        if (kind is SyntaxKind.DivKeyword or SyntaxKind.ModKeyword && n == 0)
                        {
                            var (dividend, divisor) = (FoldOperandOf(binary.Left, left, true), FoldOperandOf(binary.Right, right, false));
                            SignedBesideUInt64(binary, dividend, divisor);
                            DivisionByZero(op);
                            return ExpressionInfo.Constant(IntegerValue(0), IntegerOperation(kind, dividend, divisor, null).Type!);
                        }
                        return FoldArithmetic(binary, kind, FoldOperandOf(binary.Left, left, true), m, FoldOperandOf(binary.Right, right, false), n);
                    case SyntaxKind.SlashToken:
                        if (n == 0) return DivisionByZero(op);
                        return RealResult((double)m / (double)n);
                    case SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword:
                    {
                        // Beside an 8-byte operand in the type a variable's operation has (IntegerOperation, marked computed unsigned
                        // where dcc64 computes it so: UInt64(5) or Int64(-1) an Int64 -1, a varUInt64; High(UInt64) and Int64(-1) a
                        // UInt64), as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: UInt64(9223372036854775808) * Int64(-1) as
                        // Low(Int64) With W1073").
                        var (first, second) = (FoldOperandOf(binary.Left, left, true), FoldOperandOf(binary.Right, right, false));
                        var type = first.IsWide || second.IsWide ? IntegerOperation(kind, first, second, binary).Type!
                            : SmallestIntegerType(Math.Min(a.Low ?? 0, b.Low ?? 0), Math.Max(a.High ?? 0, b.High ?? 0));
                        ulong u = BitsOf(m), v = BitsOf(n);
                        ulong bits = kind == SyntaxKind.AndKeyword ? u & v : kind == SyntaxKind.OrKeyword ? u | v : u ^ v;
                        return ExpressionInfo.Constant(IntegerValue(Wrap(bits, type)), type);
                    }
                    case SyntaxKind.ShlKeyword or SyntaxKind.ShrKeyword:
                        var shifted = IsWide(leftType) ? leftType : (a.Low ?? 0) < 0 || TypeLayout.Of(a).Size < 4 ? Types.Integer : Types.Cardinal;
                        int width = IsWide(leftType) ? 64 : 32;
                        int count = (int)(BitsOf(n) & (ulong)(width - 1));
                        ulong word = width == 64 ? BitsOf(m) : BitsOf(m) & uint.MaxValue;
                        ulong moved = kind == SyntaxKind.ShlKeyword ? word << count : word >> count;
                        // A shift of a constant computed unsigned is one again ((High(UInt64) + Int64(0)) shr 60 a varUInt64).
                        if (IsWide(leftType) && compilation.IsComputedUnsignedConstant(binary.Left)) compilation.MarkComputedUnsigned(binary);
                        return ExpressionInfo.Constant(IntegerValue(Wrap(moved, shifted)), shifted);
                }
            }
            catch (OverflowException)
            {
                Report(op, BindingErrors.Overflow);
                return Failed;
            }
            return OperatorNotApplicable(op);
        }

        // Reals, and an integer with a real.
        if (TypeRelations.IsNumeric(a) && TypeRelations.IsNumeric(b) && RealOf(left.Value) is { } r && RealOf(right.Value) is { } s)
        {
            switch (kind)
            {
                case SyntaxKind.PlusToken: return RealResult(r + s);
                case SyntaxKind.MinusToken: return RealResult(r - s);
                case SyntaxKind.AsteriskToken: return RealResult(r * s);
                case SyntaxKind.SlashToken:
                    // A real divided by a real 0 is IEEE's NaN or infinity, as DCC folds Math's NaN = 0.0 / 0.0 and
                    // Infinity = 1.0 / 0.0 (TO-DO-PAS "Native Pascal: The Run-Time Library"); an integer's by an integer 0 is E2098.
                    if (s == 0 && (a.TypeKind == TypeKind.Real || b.TypeKind == TypeKind.Real)) return ExpressionInfo.Constant(r / s, Types.Extended);
                    if (s == 0) return DivisionByZero(op);
                    return RealResult(r / s);
            }
        }
        return OperatorNotApplicable(op);
    }

    static string TextOf(object? value) => value is char c ? c.ToString() : value as string ?? "";

    /// <summary>
    /// A comparison's negative integer constant of a signed 8-byte type (PascalCompilation.ComparedShape) beside a UInt64's or a
    /// NativeUInt's or beside one dcc64 37.0 computes unsigned (PascalCompilation.IsComputedUnsignedConstant), not one itself:
    /// its bits as a UInt64, as dcc64 folds the two (TO-DO-PAS "Native Pascal: A Constant Computed Unsigned Compared With a
    /// Typed Constant, as dcc64's"): High(UInt64) = Int64(-1) True and UInt64(5) &gt; Int64(-1) False; K = Int64(-1) of K =
    /// High(UInt64) + Int64(0) False, the computed one its Int64, K &lt; Low(Int64), K &lt; NativeInt(-1) and K &lt; -3000000000
    /// True; beside a narrower constant (K = -1, K = Integer(-1) and K = -Int64(1) True, High(UInt64) = -1 False), its value.
    /// </summary>
    ExpressionInfo BesideUnsigned64(ExpressionSyntax syntax, ExpressionInfo operand, ExpressionSyntax otherSyntax, ExpressionInfo other) =>
        operand.Value is long value && value < 0 && operand.Type is { } type && other.Type is { } otherType
        && TypeRelations.Root(type).TypeKind == TypeKind.Integer && TypeRelations.Root(otherType).TypeKind == TypeKind.Integer
        && compilation.ComparedShape(syntax, type) is (8, true) && !compilation.IsComputedUnsignedConstant(syntax)
        && (compilation.IsComputedUnsignedConstant(otherSyntax) || compilation.ComparedShape(otherSyntax, otherType) is (8, false))
            ? operand with { Value = unchecked((ulong)value) } : operand;

    /// <summary>A comparison of constants: numbers, strings and characters, ordinals, sets (=, &lt;&gt;, &lt;= and &gt;=), nil, pointers (ordered by their addresses, unsigned, where FoldBinary lets them be).</summary>
    ExpressionInfo Compare(SyntaxToken op, SyntaxKind kind, ExpressionInfo left, ExpressionInfo right)
    {
        int? order = null;
        bool? equal = null;
        if (left.Value is SetValue x && right.Value is SetValue y)
        {
            switch (kind)
            {
                case SyntaxKind.EqualsToken: return ExpressionInfo.Constant(x.Equals(y), Types.Boolean);
                case SyntaxKind.LessThanGreaterThanToken: return ExpressionInfo.Constant(!x.Equals(y), Types.Boolean);
                case SyntaxKind.LessThanEqualsToken: return ExpressionInfo.Constant(x.IsSubsetOf(y), Types.Boolean);
                case SyntaxKind.GreaterThanEqualsToken: return ExpressionInfo.Constant(y.IsSubsetOf(x), Types.Boolean);
                default: return OperatorNotApplicable(op);
            }
        }
        static ulong Address(object? value) => value is PointerValue pointer ? pointer.Address : 0;
        bool pointers = left.Value is PointerValue or NilValue && right.Value is PointerValue or NilValue;
        if (pointers && kind is not (SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken)) order = Address(left.Value).CompareTo(Address(right.Value));
        else if (left.Value is NilValue && right.Value is NilValue) equal = true;
        else if (pointers) equal = Equals(left.Value, right.Value);
        // Two AnsiChars by their bytes; an AnsiChar beside a string or a Char as the character the ANSI code page makes of it.
        else if (left.Value is string or char && right.Value is string or char)
            order = left.Type is { } lt && IsAnsiChar(lt) && right.Type is { } rt && IsAnsiChar(rt)
                ? string.CompareOrdinal(TextOf(left.Value), TextOf(right.Value)) : string.CompareOrdinal(TextOf(left), TextOf(right));
        else if (OrdinalOf(left.Value) is { } m && OrdinalOf(right.Value) is { } n) order = m.CompareTo(n);
        // Reals as IEEE compares them, NaN unordered, = false and <> true beside anything, as dcc64 37.0 folds K - K of an
        // infinite K (TO-DO-PAS "Native Pascal: A Real Constant Beyond Double's Range Folded to an Infinity").
        else if (RealOf(left.Value) is { } r && RealOf(right.Value) is { } s)
            return ExpressionInfo.Constant(kind switch
            {
                SyntaxKind.EqualsToken => r == s,
                SyntaxKind.LessThanGreaterThanToken => r != s,
                SyntaxKind.LessThanToken => r < s,
                SyntaxKind.GreaterThanToken => r > s,
                SyntaxKind.LessThanEqualsToken => r <= s,
                _ => r >= s,
            }, Types.Boolean);
        if (equal is { } same)
        {
            if (kind == SyntaxKind.EqualsToken) return ExpressionInfo.Constant(same, Types.Boolean);
            if (kind == SyntaxKind.LessThanGreaterThanToken) return ExpressionInfo.Constant(!same, Types.Boolean);
            return OperatorNotApplicable(op);
        }
        if (order is not { } c) return OperatorNotApplicable(op);
        bool result = kind switch
        {
            SyntaxKind.EqualsToken => c == 0,
            SyntaxKind.LessThanGreaterThanToken => c != 0,
            SyntaxKind.LessThanToken => c < 0,
            SyntaxKind.GreaterThanToken => c > 0,
            SyntaxKind.LessThanEqualsToken => c <= 0,
            _ => c >= 0,
        };
        return ExpressionInfo.Constant(result, Types.Boolean);
    }

    ExpressionInfo OperatorNotApplicable(SyntaxToken op)
    {
        Report(op, BindingErrors.OperatorNotApplicable);
        return Failed;
    }

    /// <summary>
    /// E2010 of a binary operator's operands of the types given (in the order the message names them), as dcc64 37.0 names
    /// them (TO-DO-PAS "Native Pascal: Operator Operands Named in E2010 as Values"): two sets by their element types
    /// (SetElementName: CS + BS of a set of AnsiChar and a set of Byte 'AnsiChar' and 'Byte'); an operand of the operator
    /// being bound (operands) as a value (ValueTypeName: C + 0 = S 'string' and 'Integer', NU div 2 'Int64', 1.5 'Double');
    /// another type by its name. Two dynamic arrays of one name are E2008, as an assignment's are (Binder.Calls.cs,
    /// PlainIncompatible: AN = AN2 and AN + AN2 of two arrays of Integer declared apart; TO-DO-PAS "Native Pascal: Dynamic
    /// Arrays Compared With Another Dynamic Array Type and a Typed Pointer").
    /// </summary>
    ExpressionInfo Incompatible(SyntaxToken op, TypeSymbol left, TypeSymbol right, Operands? operands = null)
    {
        string leftName, rightName;
        if (TypeRelations.Root(left) is { TypeKind: TypeKind.Set, ElementType: { } leftElement }
            && TypeRelations.Root(right) is { TypeKind: TypeKind.Set, ElementType: { } rightElement })
        {
            leftName = SetElementName(leftElement);
            rightName = SetElementName(rightElement);
        }
        else
        {
            leftName = OperandName(left, operands);
            rightName = OperandName(right, operands);
        }
        if (leftName == rightName && TypeRelations.Root(left).TypeKind == TypeKind.DynamicArray && TypeRelations.Root(right).TypeKind == TypeKind.DynamicArray)
            Report(op, BindingErrors.IncompatibleTypesPlain);
        else Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, leftName, rightName));
        return Failed;
    }

    /// <summary>
    /// An operand's type in E2010 of its operator: the type of an operand of operands named as that value (ValueTypeName),
    /// whichever side it is; another type (a class's name compared, as a class reference) by its name.
    /// </summary>
    string OperandName(TypeSymbol type, Operands? operands)
    {
        if (operands is { } given)
        {
            if (ReferenceEquals(type, given.Left.Type)) return ValueTypeName(given.Binary.Left, given.Left);
            if (ReferenceEquals(type, given.Right.Type)) return ValueTypeName(given.Binary.Right, given.Right);
        }
        return TypeRelations.MessageName(type);
    }

    /// <summary>
    /// in's left operand as dcc64 37.0 names it in E2010 beside a set's element type (TO-DO-PAS "Native Pascal: Operator
    /// Operands Named in E2010 as Values"): an integer of 8 bytes 'Integer' (I64 in CS, NI, Int64(5), KU, NU div 2), another
    /// as a value (ValueTypeName: C + 0, KB of KB = High(Byte) and Length(SS) 'Integer', W of a Word 'Word').
    /// </summary>
    string MemberName(ExpressionSyntax operand, ExpressionInfo value) =>
        value.Type is { } type && IsIntegerType(type) && Conversions.IntegerSizeAndSign(type).Size == 8 ? "Integer" : ValueTypeName(operand, value);

    /// <summary>
    /// A set's element type as dcc64 37.0 names it in E2010: a character type's, a subrange's of one too, AnsiChar, as a set
    /// holds AnsiChars (1 in ['a'], I in a set of 'a'..'z', [1, 'a']); another's its own name (TO-DO-PAS "Native Pascal:
    /// AnsiChar Named in E2010 of a Set's Element").
    /// </summary>
    static string SetElementName(TypeSymbol element) =>
        TypeRelations.Root(element).TypeKind == TypeKind.Char ? "AnsiChar" : TypeRelations.DisplayName(element);

    /// <summary>A bracketed list's element type as dcc64 37.0 names it in E2010 at a later element it does not take: an integer type's of 4 bytes or fewer 'Integer', another as a set's element (SetElementName).</summary>
    static string ListTypeName(TypeSymbol element) =>
        IsIntegerType(element) && Conversions.IntegerSizeAndSign(element).Size != 8 ? "Integer" : SetElementName(element);

    /// <summary>Above 0 while the set after a Variant's in is bound, whose elements dcc64 37.0 does not check (ListBoundFits; Binder.Bodies.cs, BindBinary).</summary>
    int variantBeforeIn;

    /// <summary>
    /// Above 0 while a bracketed list given to a set of integers among overloads is checked (Binder.Calls.cs' ArgumentCost),
    /// where a Variant or an integer of 8 bytes fits (IsWideSetElement), as dcc64 37.0 takes such a set (its E2001 or E2010
    /// reported where it is chosen, ArgumentsCalled).
    /// </summary>
    int wideElementsFit;

    /// <summary>Whether a set's element is of a Variant or of an integer of 8 bytes (wideElementsFit).</summary>
    static bool IsWideSetElement(TypeSymbol? type) =>
        type is not null && (TypeRelations.Root(type).TypeKind == TypeKind.Variant || IsIntegerType(type) && Conversions.IntegerSizeAndSign(type).Size == 8);

    /// <summary>
    /// A bound of a bracketed list's element checked against the elements before it, as dcc64 37.0 checks a set's (TO-DO-PAS
    /// "Native Pascal: A Variant as a Set Element"): the first of an ordinal type gives the list its element type
    /// (<paramref name="elementType"/>); a first of another type (a Variant, a real, a string, a pointer, nil: I in [V], S :=
    /// [V], [V..5], [1.5]) is E2001; a later one that is no ordinal, or of an ordinal type the first's is not compatible with,
    /// E2010 naming the first's type as a list's (an integer type's 'Integer': [Bt, R], [W, E], [TSub, C]) and its own, an
    /// ordinal's as a set's element (SetElementName: [C, Bt] 'AnsiChar' and 'Byte', [I, C] 'Integer' and 'AnsiChar'), another
    /// as a value (ValueTypeName: [I, V] 'Integer' and 'Variant', [1, 1.5] 'Double', [1, 'abc'] 'string', [1, nil]
    /// 'Pointer'); each at its element; a function's procedural value its call's result (CallableResult: V in [PR^] of a
    /// reference to function: Integer). False where it found one, which it reports but in the set after a Variant's in
    /// (variantBeforeIn), where its caller types the set as not known. An integer of 8 bytes is no ordinal there, as dcc64
    /// 37.0 takes it ([L] of an Int64 or a NativeInt, [5000000000], [Int64(5)] E2001, [1, L] E2010 'Integer' and 'Int64';
    /// TO-DO-PAS "Native Pascal: Bracketed Lists Among Overloads of Sets and Arrays Where dcc64 Ranks Them Otherwise"); a Variant
    /// or such an integer fits where a set of integers among overloads asks whether it takes the list (wideElementsFit).
    /// </summary>
    bool ListBoundFits(ref TypeSymbol? elementType, ExpressionInfo bound, ExpressionSyntax boundSyntax, ExpressionSyntax element)
    {
        if (CallableResult(boundSyntax, bound) is { } result) bound = ExpressionInfo.OfValue(result);
        if (wideElementsFit > 0 && IsWideSetElement(bound.Type)) return true;
        bool ordinal = IsOrdinalType(bound.Type) && !(IsIntegerType(bound.Type) && Conversions.IntegerSizeAndSign(bound.Type!).Size == 8);
        if (elementType is null && ordinal)
        {
            elementType = bound.Type;
            return true;
        }
        // Each where dcc64's reading has got to, the token after the element, for its flood control (Binder.cs, Flood).
        if (elementType is null)
        {
            if (variantBeforeIn == 0) Reading(element, () => Report(element, BindingErrors.OrdinalTypeRequired));
            return false;
        }
        if (ordinal && TypeRelations.AreCompatible(elementType, bound.Type!)) return true;
        string first = ListTypeName(elementType);
        string later = ordinal ? SetElementName(bound.Type!) : ValueTypeName(boundSyntax, bound);
        if (variantBeforeIn == 0) Reading(element, () => Report(element, (s, t) => BindingErrors.IncompatibleTypes(s, t, first, later)));
        return false;
    }

    /// <summary>
    /// A bracketed list's element in error (ListBoundFits), after which its later elements are checked on, as dcc64 37.0
    /// checks them (TO-DO-PAS "Native Pascal: A List's Elements Checked After Its First E2010" and "Native Pascal: E2010 After
    /// E2001 for Exit of a List of Lists", their probes): after an E2010 at a later element, each later one it does not take
    /// is E2010 too, through its flood control (Binder.cs, Flood: ['a', V, 1, 2, 3, 4] E2010 for V and for 4, the others
    /// within 10 columns of the error before them), and the list is of the first's type, which its context checks (S := ['a',
    /// I, 'b', 'c', 'd', 'e'] then E2010 'string' and 'Set'); after E2001 at the first, which is no ordinal, the later ones
    /// are checked as Integers (<paramref name="elementType"/>), and the list is a set of Integer (Exit([[9], [10, 11]]) of
    /// an array of arrays E2001, then E2010 'TM' and 'Set'; [V, 'b', 'c', 'd', 'e', 'f'] E2001, E2010 'Integer' and
    /// 'AnsiChar', then E2010 'TCharSet' and 'Set'). True for the latter.
    /// </summary>
    bool ListMisfit(ref TypeSymbol? elementType)
    {
        if (elementType is not null) return false;
        elementType = Types.Integer;
        return true;
    }

    /// <summary>The type of a bracketed list whose first element is E2001's, a set of Integer (ListMisfit), which a value's context reports as dcc64 37.0's 'Set' (CheckValueFor).</summary>
    TypeSymbol UntypedListType => untypedListType ??= new("", TypeKind.Set, null) { ElementType = TypeRelations.Root(Types.Integer) };

    TypeSymbol? untypedListType;

    /// <summary>
    /// A value's type as dcc64 37.0 names it in E2010 where the value is given to a type and in E2014 (TO-DO-PAS "Native
    /// Pascal: Real Types Named as dcc64 Names Them in E2010", "Native Pascal: A Parenthesized Call as a Statement"): a real
    /// value the binder types Extended, Currency or Comp that no declaration gives its type, a literal, a constant or an
    /// operation's, by RealKindOf (Double, Comp or Currency: Cu + Cu and -Cu 'Comp', though the binder types them Currency;
    /// TO-DO-PAS "Native Pascal: Currency and Comp Operations Named as dcc64 in E2010"); Ord, Hi and Lo of any argument and
    /// Length of a short string Integer (IntegerNamedIntrinsic), whose types the
    /// binder keeps for overloads (OrdResult); an integer constant that is no typecast's Integer or Int64 by its size
    /// (UntypedIntegerName); an operation's value of a Cardinal or a UInt64 the signed type of its size
    /// (OperationSignedName); any other value its type's name as dcc64 gives it (TypeRelations.MessageName: a NativeInt
    /// 'Int64'), in E2014 (statement) a local type's after its routine's path (TypeRelations.StatementName: 'P4.Local.TLR').
    /// </summary>
    string ValueTypeName(SyntaxNode at, ExpressionInfo value, bool statement = false) =>
        at is ExpressionSyntax named && IntegerNamedIntrinsic(named) ? "Integer"
        : at is ExpressionSyntax bound && BoundName(bound, value) is { } bounds ? bounds
        : at is ExpressionSyntax constant && UntypedIntegerName(constant, value) is { } sized ? sized
        : at is ExpressionSyntax operation && value.Type is { } unsigned && OperationSignedName(operation, unsigned) is { } signed ? signed
        : value.Type is { } type && TypeRelations.Root(type) is var real && (real == Types.Extended || real is { TypeKind: TypeKind.Real, Name: "Currency" or "Comp" })
        && at is ExpressionSyntax expression && RealKindOf(expression, 0) is { } kind and not "Integer" ? kind
        : statement ? TypeRelations.StatementName(value.Type!) : TypeRelations.MessageName(value.Type!);

    /// <summary>
    /// What dcc64 37.0 names Low's and High's integer value of an integer type or value, or of a static array of an integer
    /// index type (TO-DO-PAS "Native Pascal: Low and High Typed and Checked as dcc64's"): of an 8-byte integer 'Int64'
    /// (High(I64), Low(TBig) of a 0..5000000000), else 'Integer' (High(B) of a Byte, High(TSmall), High(SA) of an
    /// array[5000000000..5000000001], whose bounds dcc64 holds in 32 bits); null for another, an open array's, a dynamic
    /// array's and a string's named by their types (Int64 and Integer constants, NativeInt's 'Int64').
    /// </summary>
    string? BoundName(ExpressionSyntax expression, ExpressionInfo value)
    {
        if (WithoutParentheses(expression) is not InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } call
            || NamedSymbol(call.Expression) is not RoutineSymbol { Intrinsic: Intrinsic.Low or Intrinsic.High }
            || !IsIntegerType(value.Type)
            || (compilation.GetType(call.Arguments.Arguments[0].Expression) ?? NamedSymbol(call.Arguments.Arguments[0].Expression) as TypeSymbol) is not { } argument)
            return null;
        var root = TypeRelations.Root(argument);
        if (root.TypeKind == TypeKind.Integer) return Conversions.IntegerSizeAndSign(argument).Size == 8 ? "Int64" : "Integer";
        return root.TypeKind == TypeKind.Array ? "Integer" : null;
    }

    /// <summary>
    /// What dcc64 37.0 names an integer constant that is no typecast's (PascalCompilation.IsTypecastConstant: a literal, a
    /// constant declared without one, an operation on constants, a sign before a typecast's): Integer where its size is 4
    /// bytes or fewer, Int64 where it is 8 (UntypedIntegerSize: KB = High(Byte), 4294967295, K + 0 of a K = High(Cardinal),
    /// -2147483648 and 3000000000 + 1 'Integer'; 18446744073709551615, KU = High(UInt64) and High(Int64) - High(Int64)
    /// 'Int64'; TO-DO-PAS "Native Pascal: Integer Constants Named as dcc64 Names Them"), though its type stays the binder's,
    /// which overloads rank; null for another value, a typecast's (Byte(5), KBT = Byte(5)) named by its type.
    /// </summary>
    string? UntypedIntegerName(ExpressionSyntax expression, ExpressionInfo value) =>
        value.IsConstant && IsIntegerType(value.Type) && !compilation.IsTypecastConstant(expression, value.Symbol)
            ? UntypedIntegerSize(expression, value.Symbol, 0) == 8 ? "Int64" : "Integer" : null;

    /// <summary>
    /// The size dcc64 37.0 gives an integer constant's value (UntypedIntegerName): a binary operation's (+ - * div mod and or
    /// xor shl shr) its operation's, as the fold computes it (FoldOperandOf, IntegerOperation: a Cardinal's 4 where the binder
    /// types the result an Int64 by its value, K + 0 and 3000000000 + 1; an 8-byte one's 8, High(Int64) - High(Int64), and a
    /// signed operand's beside a Cardinal-sized one, widened with W1024, -1 + KC2); a sign's, not's, Succ's and Pred's the
    /// greater of its operand's and its value's (4 from -2147483648 to 4294967295, else 8: -2147483648 4, -4294967295 8); a
    /// constant declared without a typecast its value's; Low's and High's of an integer type 8 for an 8-byte one, else 4
    /// (BoundName); a typecast's its type's; another value's (a literal: 4 for an Integer or a Cardinal, 8 for an Int64 or a
    /// UInt64) its type's.
    /// </summary>
    int UntypedIntegerSize(ExpressionSyntax expression, Symbol? symbol, int depth)
    {
        var inner = WithoutParentheses(expression);
        int valueSize = OrdinalOf(compilation.GetConstantValue(inner)) is { } ordinal && (ordinal < int.MinValue || ordinal > uint.MaxValue) ? 8 : 4;
        if (depth < 32)
        {
            switch (inner)
            {
                case BinaryExpressionSyntax binary when !IsComparison(binary.OperatorToken.Kind) && FoldedSide(binary.Left) is { } left && FoldedSide(binary.Right) is { } right:
                    return IntegerOperation(binary.OperatorToken.Kind, FoldOperandOf(binary.Left, left, true), FoldOperandOf(binary.Right, right, false), null).Type is { } operation
                        && IsWide(operation) ? 8 : 4;
                case UnaryExpressionSyntax unary:
                    return Math.Max(valueSize, UntypedIntegerSize(unary.Operand, null, depth + 1));
                case InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } call
                    when NamedSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Succ or Intrinsic.Pred }:
                    return Math.Max(valueSize, UntypedIntegerSize(call.Arguments.Arguments[0].Expression, null, depth + 1));
                case InvocationExpressionSyntax call when compilation.GetType(call) is { } bounded && BoundName(call, ExpressionInfo.OfValue(bounded)) is { } bounds:
                    return bounds == "Int64" ? 8 : 4;
                case IdentifierNameSyntax or MemberAccessExpressionSyntax
                    when (symbol ?? NamedSymbol(inner)) is ConstantSymbol { IsTyped: false, ValueSyntax: { } declared }:
                    return UntypedIntegerSize(declared, null, depth + 1);
            }
        }
        return compilation.GetType(inner) is { } type && IsIntegerType(type) && Conversions.IntegerSizeAndSign(type).Size == 8 ? 8 : 4;
    }

    /// <summary>An integer constant operand of a folded operation as the binder recorded it, its value and type (UntypedIntegerSize); null for another.</summary>
    ExpressionInfo? FoldedSide(ExpressionSyntax side) =>
        compilation.GetConstantValue(side) is { } value && compilation.GetType(side) is { } type && IsIntegerType(type) ? ExpressionInfo.Constant(value, type) : null;

    /// <summary>
    /// What dcc64 37.0 names an operation's value of a Cardinal or a UInt64 (a NativeUInt's, a subrange's of them), and Succ's
    /// and Pred's of one: the signed type of its size, Integer or Int64 (C + 1, C shl 1, Succ(C) 'Integer'; NU div 2, NU and
    /// 1, Pred(U64) 'Int64'), though its type stays unsigned for overloads and its value, as dcc64's does (TO-DO-PAS "Native
    /// Pascal: NativeInt and NativeUInt Typed as dcc64 Types Them"); null for another value, a variable's, a typecast's, a
    /// sign's, not's, Abs's and Sqr's among them.
    /// </summary>
    string? OperationSignedName(ExpressionSyntax expression, TypeSymbol type)
    {
        if (!IsIntegerType(type)) return null;
        var (size, signed) = Conversions.IntegerSizeAndSign(type);
        if (signed || size < 4) return null;
        var operation = WithoutParentheses(expression);
        bool computed = operation is BinaryExpressionSyntax
            || operation is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } call && NamedSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Succ or Intrinsic.Pred };
        return !computed ? null : size == 8 ? "Int64" : "Integer";
    }

    /// <summary>Whether an expression is a call of Ord, Hi or Lo, or Length's of a short string, which dcc64 37.0 names Integer (ValueTypeName).</summary>
    bool IntegerNamedIntrinsic(ExpressionSyntax expression) =>
        WithoutParentheses(expression) is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } call
        && NamedSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Ord or Intrinsic.Hi or Intrinsic.Lo or Intrinsic.Length } routine
        && (routine.Intrinsic != Intrinsic.Length
            || compilation.GetType(call.Arguments.Arguments[0].Expression) is { } argument && TypeRelations.IsShortString(TypeRelations.Root(argument)));

    /// <summary>
    /// What dcc64 37.0 names an expression's type when it is a real computed or written, rather than a declared one's, by its
    /// RealClass (TO-DO-PAS "Native Pascal: Real Types Named as dcc64 Names Them in E2010", "Native Pascal: Currency and Comp
    /// Operations Named as dcc64 in E2010"): Currency for a Currency product (Cu * Cu, Cu * 1.5, Cu * (Cu + Cu)) and Abs of
    /// one; Comp for an untyped constant declared Comp (DeclaredRealKind) or a Currency typecast's (KCuT = Currency(5)), + and
    /// - of Comp, Currency and integer values and such constants (Cu + Cu, Co + 1, KR + I), a sign before one (-Cu), the
    /// products Comp's class takes (Co * Co, Co * Cu, Co * 2), and an integer's quotient by a Comp (I / Co, 2 / KR); Double
    /// for a real literal in a statement, an operation with a
    /// real literal beside + or -, with a Double's, a Single's or an Extended's value, a Comp typecast's (KCo = Comp(5)) or a
    /// real constant that no currency literal declares, a Currency product with an integer (Cu * 2) or of constants
    /// (Currency(2.5) * Currency(1.5)), another /, and System's real
    /// functions but Abs (Sqr, Int, Frac, Sqrt, Pi, Exp, Ln, Sin, Cos, ArcTan); Integer for an integer; null for a value of a
    /// declared type (a variable, a field, a typed constant, a function's result, a typecast, +E and (E) of one).
    /// </summary>
    string? RealKindOf(ExpressionSyntax expression, int depth)
    {
        var inner = expression;
        while (inner is ParenthesizedExpressionSyntax or UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken })
            inner = inner is ParenthesizedExpressionSyntax parenthesized ? parenthesized.Expression : ((UnaryExpressionSyntax)inner).Operand;
        if (IsIntegerType(compilation.GetType(inner))) return "Integer";
        bool computed = inner switch
        {
            LiteralExpressionSyntax { Token.Kind: SyntaxKind.RealLiteralToken } => true,
            UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.MinusToken } => true,
            BinaryExpressionSyntax { SecondOperatorToken: null } binary => binary.OperatorToken.Text is "+" or "-" or "*" or "/",
            InvocationExpressionSyntax invocation => compilation.GetSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: var intrinsic } && RealFunction(intrinsic),
            IdentifierNameSyntax or MemberAccessExpressionSyntax =>
                (NamedSymbol(inner) ?? compilation.GetSymbol(inner)) is ConstantSymbol { IsTyped: false } or RoutineSymbol { Intrinsic: Intrinsic.Pi },
            ConditionalExpressionSyntax conditional => SummedConditional(conditional),
            _ => false,
        };
        // A declared value's sign or parentheses keep its type's name (+Co 'Comp', though the binder types it Extended).
        if (!computed)
            return inner != expression && compilation.GetType(inner) is { } declared && TypeRelations.Root(declared).TypeKind == TypeKind.Real
                ? TypeRelations.MessageName(declared) : null;
        return RealClass(inner, depth) switch
        {
            RealOperand.Currency => "Currency",
            RealOperand.Scaled or RealOperand.Comp or RealOperand.Constant => "Comp",
            RealOperand.Integer => "Integer",
            _ => "Double",
        };
    }

    /// <summary>System's real functions whose values dcc64 37.0 names by their arguments (Abs) or Double (RealKindOf, RealClass).</summary>
    static bool RealFunction(Intrinsic intrinsic) => intrinsic is Intrinsic.Abs or Intrinsic.Sqr or Intrinsic.Int or Intrinsic.Frac or Intrinsic.Sqrt
        or Intrinsic.Pi or Intrinsic.Exp or Intrinsic.Ln or Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan;

    /// <summary>
    /// The class of a real value by which dcc64 37.0 names the operations it is an operand of (RealKindOf), from black-box
    /// probes of its E2010 (TO-DO-PAS "Native Pascal: Currency and Comp Operations Named as dcc64 in E2010"): a Currency
    /// value (a variable, a typed constant, a function's result) and a Currency product Currency; + and - of a Currency or
    /// a Scaled value and a Comp, a Currency, an integer or a Comp constant, a sign before one, and a product of a Comp and
    /// a Currency, Scaled (named Comp, but times an integer Double where a Comp is Comp: (Cu + Cu) * 2 Double, Co * 2 Comp);
    /// a Comp value, + and - of Comps, integers and Comp constants, and a sign before one, Comp; an untyped real constant
    /// declared Comp (DeclaredRealKind) and a Currency typecast's (KCuT = Currency(5)) Constant (named Comp); a currency
    /// literal (four decimals or fewer, no exponent: 1.5) Literal (named Double, Double beside + and -, a Constant beside *);
    /// any other real Double (a Double's, a Single's, an Extended's value, a Comp typecast's (KCo = Comp(5)), another
    /// literal, 1e3, 1.23456), and so + and - beside one or a literal, / (but QuotientClass's Comp), a constant product of
    /// Currency's class or Scaled (Currency(2.5) * Currency(1.5)), Sqr and the other real functions but Abs.
    /// </summary>
    RealOperand RealClass(ExpressionSyntax expression, int depth)
    {
        var recorded = compilation.GetType(expression);
        if (IsIntegerType(recorded)) return RealOperand.Integer;
        if (depth < 64)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    return RealClass(parenthesized.Expression, depth + 1);
                case LiteralExpressionSyntax { Token: { Kind: SyntaxKind.RealLiteralToken } token }:
                    return IsCurrencyLiteral(token.Text) ? RealOperand.Literal : RealOperand.Double;
                case UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken } signed:
                    return RealClass(signed.Operand, depth + 1);
                case UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.MinusToken } negated:
                    var operand = RealClass(negated.Operand, depth + 1);
                    return operand == RealOperand.Currency ? RealOperand.Scaled : operand;
                case BinaryExpressionSyntax { SecondOperatorToken: null } binary when binary.OperatorToken.Text is "+" or "-" or "*" or "/":
                    var left = RealClass(binary.Left, depth + 1);
                    var right = RealClass(binary.Right, depth + 1);
                    if (binary.OperatorToken.Text == "/") return QuotientClass(left, right);
                    if (binary.OperatorToken.Text != "*") return SumClass(left, right);
                    // A constant product of a Currency's class or Scaled Double (Currency(2.5) * Currency(1.5), 2.5 * Currency(2)).
                    var product = ProductClass(left, right);
                    return product is RealOperand.Currency or RealOperand.Scaled && compilation.GetConstantValue(binary) is not null ? RealOperand.Double : product;
                // A conditional expression typed as the sum of its values (Binder.Bodies.cs' ConditionalType) as that sum: Cu else
                // 1 Comp, Sg else 1 Double.
                case ConditionalExpressionSyntax conditional when SummedConditional(conditional):
                    return SumClass(RealClass(conditional.WhenTrue, depth + 1), RealClass(conditional.WhenFalse, depth + 1));
                case InvocationExpressionSyntax invocation when compilation.GetSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: var intrinsic } && RealFunction(intrinsic):
                    if (intrinsic != Intrinsic.Abs || invocation.Arguments.Arguments.Count != 1) return RealOperand.Double;
                    var argument = RealClass(invocation.Arguments.Arguments[0].Expression, depth + 1);
                    return argument == RealOperand.Literal ? RealOperand.Double : argument;
                case IdentifierNameSyntax or MemberAccessExpressionSyntax:
                    switch (NamedSymbol(expression) ?? compilation.GetSymbol(expression))
                    {
                        case ConstantSymbol { IsTyped: false } when recorded is not null && TypeRelations.Root(recorded) is { TypeKind: TypeKind.Real, Name: "Currency" or "Comp" } fixedType:
                            return fixedType.Name == "Currency" ? RealOperand.Constant : RealOperand.Double;
                        case ConstantSymbol { IsTyped: false, Value: double } constant:
                            return DeclaredRealKind(constant, depth + 1) == "Comp" ? RealOperand.Constant : RealOperand.Double;
                        case RoutineSymbol { Intrinsic: Intrinsic.Pi }:
                            return RealOperand.Double;
                    }
                    break;
            }
        }
        return recorded is not null && TypeRelations.Root(recorded) is { TypeKind: TypeKind.Real } real
            ? real.Name == "Currency" ? RealOperand.Currency : real.Name == "Comp" ? RealOperand.Comp : RealOperand.Double
            : RealOperand.Double;
    }

    /// <summary>
    /// The class of a product (RealClass), the left operand's first, as dcc64 37.0's probes name them: of a Currency, Currency
    /// beside a Currency, a Scaled value, a Comp constant or a currency literal (Cu * Cu, Cu * (Cu + Cu), Cu * 1.5), Scaled
    /// beside a Comp (Cu * Co), Double beside an integer (Cu * 2); of a Scaled value Double beside an integer, else Scaled;
    /// of a Comp Comp beside a Comp or an integer (Co * Co, Co * 2), else Scaled; of an integer Comp beside a Comp (2 * Co),
    /// else Double (2 * Cu); of a Comp constant or a currency literal Scaled beside a Currency, a Scaled value or a Comp
    /// (1.5 * Cu, KR * Co), else Double (KR * 2, 1.5 * KR); Double beside a Double.
    /// </summary>
    static RealOperand ProductClass(RealOperand left, RealOperand right)
    {
        if (left == RealOperand.Double || right == RealOperand.Double) return RealOperand.Double;
        return left switch
        {
            RealOperand.Currency => right == RealOperand.Comp ? RealOperand.Scaled : right == RealOperand.Integer ? RealOperand.Double : RealOperand.Currency,
            RealOperand.Scaled => right == RealOperand.Integer ? RealOperand.Double : RealOperand.Scaled,
            RealOperand.Comp => right is RealOperand.Comp or RealOperand.Integer ? RealOperand.Comp : RealOperand.Scaled,
            RealOperand.Integer => right == RealOperand.Comp ? RealOperand.Comp : right == RealOperand.Integer ? RealOperand.Integer : RealOperand.Double,
            _ => right is RealOperand.Currency or RealOperand.Scaled or RealOperand.Comp ? RealOperand.Scaled : RealOperand.Double,
        };
    }

    /// <summary>
    /// The class of a quotient (RealClass), as dcc64 37.0's probes name it (TO-DO-PAS "Native Pascal: A Currency Product as a
    /// Statement"): Comp of an integer by a Comp value or a Comp constant (I / Co, 2 / KR), else Double (Cu / Cv, Co / 2).
    /// </summary>
    static RealOperand QuotientClass(RealOperand left, RealOperand right) =>
        left == RealOperand.Integer && right is RealOperand.Comp or RealOperand.Constant ? RealOperand.Comp : RealOperand.Double;

    /// <summary>
    /// The class of a sum or a difference (RealClass): Double beside a Double or a real literal (Cu + 1.5), Scaled beside a
    /// Currency, a Scaled value or a Comp constant (Cu + Cu, Co + KR, KR + 1), Comp of Comps and integers (Co + 1).
    /// </summary>
    static RealOperand SumClass(RealOperand left, RealOperand right)
    {
        if (left is RealOperand.Double or RealOperand.Literal || right is RealOperand.Double or RealOperand.Literal) return RealOperand.Double;
        if (left == RealOperand.Integer && right == RealOperand.Integer) return RealOperand.Integer;
        return left is RealOperand.Currency or RealOperand.Scaled or RealOperand.Constant || right is RealOperand.Currency or RealOperand.Scaled or RealOperand.Constant
            ? RealOperand.Scaled : RealOperand.Comp;
    }

    /// <summary>
    /// What dcc64 37.0 names an untyped real constant's type: Comp where it is declared as a currency literal (four decimals
    /// or fewer, no exponent, within a Currency's range: 2.5, 100.0, 12.3456), signed, parenthesized, or a sum or a
    /// difference of two such or of Comp constants (1.5 + 2.5, 10.0 - KR), or as an expression RealKindOf names Comp (KR + 1,
    /// Abs(KR)); Double for any other (1e10, 0.12345, 2.5 + 1, KR * 2, Pi).
    /// </summary>
    string DeclaredRealKind(ConstantSymbol constant, int depth)
    {
        if (depth > 8 || constant.ValueSyntax is not { } declared) return "Double";
        return CurrencyWritten(declared, depth + 1) || RealKindOf(declared, depth + 1) is "Comp" ? "Comp" : "Double";
    }

    /// <summary>Whether a constant's declared expression is a currency literal, signed or parenthesized, a Comp constant, or a sum or a difference of two such (DeclaredRealKind).</summary>
    bool CurrencyWritten(ExpressionSyntax expression, int depth) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => CurrencyWritten(parenthesized.Expression, depth),
        LiteralExpressionSyntax { Token: { Kind: SyntaxKind.RealLiteralToken } token } => IsCurrencyLiteral(token.Text),
        UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken or SyntaxKind.MinusToken } signed => CurrencyWritten(signed.Operand, depth),
        BinaryExpressionSyntax { SecondOperatorToken: null } binary when binary.OperatorToken.Text is "+" or "-" =>
            CurrencyWritten(binary.Left, depth) && CurrencyWritten(binary.Right, depth),
        IdentifierNameSyntax or MemberAccessExpressionSyntax => RealKindOf(expression, depth) is "Comp",
        _ => false,
    };

    /// <summary>Whether a real literal's text has four decimals or fewer, no exponent, and a value within a Currency's range.</summary>
    static bool IsCurrencyLiteral(string text)
    {
        if (text.IndexOf('e') >= 0 || text.IndexOf('E') >= 0) return false;
        int point = text.IndexOf('.');
        if (point >= 0 && text.Length - point - 1 > 4) return false;
        return decimal.TryParse(text, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var value)
            && value <= 922337203685477.5807m;
    }

    ExpressionInfo DivisionByZero(SyntaxToken op)
    {
        Report(op, BindingErrors.DivisionByZero);
        return Failed;
    }

    /// <summary>
    /// A set constructor of constants: its elements' ordinals, of compatible types (E2001, E2010; ListBoundFits), each from 0
    /// to 255 as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: A for-in Set's Inline Variable and Its Elements Beyond 255"):
    /// a value or a range's low bound outside them, or a high bound below 0 or above 256, warned of and refused, each such
    /// element (W1012 and E1012); a high bound of 256 warned of (W1012) and taken as 255. A range whose low bound exceeds its
    /// high bound within them adds nothing. After an element in error the later ones are checked on (ListMisfit), the set
    /// the others', or after E2001 at the first a set of Integer that is no constant; failed there where the list's checks
    /// stop at it (<paramref name="stopAtMisfit"/>; BindRangedList). In a true constant's value such a list, and one with an
    /// element refused beyond 0 to 255, is a constant of its set type all the same (trueConstantValue). Its type spans the
    /// bytes ListBytes gives, which SizeOf of it gives.
    /// </summary>
    ExpressionInfo FoldSet(List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements, bool stopAtMisfit = false)
    {
        var value = new SetValue { Bytes = ListBytes(elements) };
        TypeSymbol? elementType = null;
        bool outside = false, untyped = false;
        foreach (var (low, high, syntax) in elements)
        {
            var (lowSyntax, highSyntax) = syntax is RangeExpressionSyntax range ? (range.Low, range.High) : (syntax, syntax);
            // An element in error: the later ones checked on, the list of its first's type or a set of Integer (ListMisfit).
            if (!ListBoundFits(ref elementType, low, lowSyntax, syntax) || !ListBoundFits(ref elementType, high, highSyntax, syntax))
            {
                if (variantBeforeIn > 0) return ExpressionInfo.Unknown;
                // Where the checks stop at it, in a true constant's value a constant all the same (SR = [1] + [1.5]: 'Set').
                if (stopAtMisfit)
                    return trueConstantValue > 0 ? ExpressionInfo.Constant(value, elementType is null ? UntypedListType : SetTypeOf(elementType)) : Failed;
                untyped |= ListMisfit(ref elementType);
                // An integer constant beyond them after its own E2001 or E2010 (S := [5000000000], of an Int64) warned of and
                // refused all the same, as dcc64 37.0 reports it.
                if (IsIntegerType(low.Type) && IsIntegerType(high.Type) && OrdinalOf(low.Value) is { } lowest && OrdinalOf(high.Value) is { } highest
                    && (lowest < 0 || lowest > 255 || highest < 0 || highest > 256))
                {
                    Report(syntax, BindingErrors.SetElementViolatesSubrange);
                    Report(syntax, BindingErrors.ConstantViolatesSubrange);
                    outside = true;
                }
                continue;
            }
            // A WideChar element above #$FF is the AnsiChar it narrows to, as dcc64 37.0 takes it in any set (S := [#$100] holds
            // 'A' with W1061, [KC] of KC = #300 ','; NarrowToAnsiChar).
            var lowValue = NarrowToAnsiChar(lowSyntax, Types.AnsiChar, low) ?? low;
            var highValue = syntax is RangeExpressionSyntax ? NarrowToAnsiChar(highSyntax, Types.AnsiChar, high) ?? high : lowValue;
            decimal first = OrdinalOf(lowValue.Value)!.Value, last = OrdinalOf(highValue.Value)!.Value;
            if (first < 0 || first > 255 || last < 0 || last > 256)
            {
                Report(syntax, BindingErrors.SetElementViolatesSubrange);
                Report(syntax, BindingErrors.ConstantViolatesSubrange);
                outside = true;
                continue;
            }
            if (last == 256)
            {
                Report(syntax, BindingErrors.SetElementViolatesSubrange);
                last = 255;
            }
            for (int ordinal = (int)first; ordinal <= (int)last; ordinal++) value.Add(ordinal);
        }
        // In a true constant's value (trueConstantValue) a list in error is a constant all the same, holding the elements
        // taken, of a set of Integer after E2001 at its first, else of its first's type, as dcc64 37.0 types it: 'Set' where a
        // value of another type is wanted (SR = [1.5]; S := SR E2010 'string' and 'Set', a set of AnsiChar given it E2008;
        // TO-DO-PAS "Native Pascal: A Failed Set Constant's Type After Its Error, as dcc64", its probes).
        if (trueConstantValue > 0 && (outside || untyped)) return ExpressionInfo.Constant(value, untyped ? UntypedListType : SetTypeOf(elementType));
        if (outside) return Failed;
        return untyped ? ExpressionInfo.OfValue(UntypedListType) : ExpressionInfo.Constant(value, SetTypeOf(elementType));
    }

    /// <summary>Above 0 while a true constant's value is bound (BindConstant), where a set's list in error is a constant all the same (FoldSet).</summary>
    int trueConstantValue;

    /// <summary>
    /// The bytes the type dcc64 37.0 gives a bracketed list of constants spans (SetValue.Bytes), which SizeOf of it gives
    /// (TO-DO-PAS "Native Pascal: A Set Constant Without a Declared Type, as dcc64", its probes: [1, 2] 1, [0, 200] 26,
    /// ['a'..'z'] 4, [0..23] 4, [0..39] 8, [0..71] 9, [8..15, 40] 8, [B0, B39] of an enumeration 8, ['a', 1] 13 after its
    /// E2010, [1.5] and [300] 1, [] 32): from its least element's byte to its greatest's, of each element of an ordinal
    /// constant from 0 to 255 whatever its type, 3 of them held in 4 and 5 to 7 in 8 as a declared set's (TypeLayout); the
    /// first byte where it takes none; null for [].
    /// </summary>
    static (int First, int Count)? ListBytes(List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements)
    {
        if (elements.Count == 0) return null;
        static decimal? Ordinal(object? value) => value is string { Length: 1 } character ? character[0] : OrdinalOf(value);
        int least = 256, greatest = -1;
        foreach (var (low, high, _) in elements)
        {
            if (low.IsType || high.IsType || Ordinal(low.Value) is not { } first || Ordinal(high.Value) is not { } last
                || first < 0 || first > last || last > 256)
                continue;
            least = Math.Min(least, (int)first);
            greatest = Math.Max(greatest, (int)Math.Min(last, 255));
        }
        if (greatest < 0) return (0, 1);
        int count = greatest / 8 - least / 8 + 1;
        return (least / 8, count switch { 3 => 4, 5 or 6 or 7 => 8, _ => count });
    }

    /// <summary>
    /// + - or * of two set constants: their union, difference or intersection, of the set type given, its type spanning the
    /// bytes dcc64 37.0's spans (its probes: [0..200] - [8..200] 26, [1..10] + [5..20] 4, [0..23] + [24..31] 4, [0..15] +
    /// [8..23] 32, [1] * [200] 32, [B0] + [B39] of an enumeration of 40 values 5, [] + [100] 1, [] + [] 32): the operand's
    /// whose bytes hold the other's, else all of the element type's (WholeSetBytes); beside [] the other's. Null for
    /// another operator.
    /// </summary>
    static ExpressionInfo? FoldedSets(SyntaxKind kind, SetValue x, SetValue y, TypeSymbol setType)
    {
        var result = kind switch
        {
            SyntaxKind.PlusToken => x.Union(y),
            SyntaxKind.MinusToken => x.Difference(y),
            SyntaxKind.AsteriskToken => x.Intersection(y),
            _ => null,
        };
        if (result is null) return null;
        static bool Holds((int First, int Count) outer, (int First, int Count) inner) =>
            outer.First <= inner.First && inner.First + inner.Count <= outer.First + outer.Count;
        var left = x.Bytes;
        var right = y.Bytes;
        if (left is null) result.Bytes = right;
        else if (right is null) result.Bytes = left;
        else if (Holds(left.Value, right.Value)) result.Bytes = left;
        else if (Holds(right.Value, left.Value)) result.Bytes = right;
        else result.Bytes = WholeSetBytes(TypeRelations.Root(setType).ElementType);
        return ExpressionInfo.Constant(result, setType);
    }

    /// <summary>
    /// The bytes of a set of all of an element type's values as dcc64 37.0 makes it for set constants (FoldedSets): 32 of
    /// integers and characters, an enumeration's or a Boolean's own, not rounded up as a declared set's (5 of 40 values).
    /// </summary>
    static (int First, int Count) WholeSetBytes(TypeSymbol? element)
    {
        if (element is not null && TypeRelations.Root(element) is { TypeKind: TypeKind.Enumeration or TypeKind.Boolean, Low: { } low, High: { } high }
            && low >= 0 && high <= 255)
            return ((int)low / 8, (int)high / 8 - (int)low / 8 + 1);
        return (0, 32);
    }

    /// <summary>
    /// The bytes dcc64 37.0 gives a bracketed list's set that holds a variable, which SizeOf of it gives (FoldIntrinsic; TO-DO-PAS
    /// "Native Pascal: SizeOf of a Bracketed List Holding a Variable, and a for-in Over Lists Joined by +, as dcc64", its
    /// probes): of an enumeration, a Boolean or a subrange of them, from its least value's byte to its greatest's, not rounded
    /// up as a declared set's; 32 of any other element type.
    /// </summary>
    static int ListSetBytes(TypeSymbol? element)
    {
        if (element is not null && TypeRelations.Root(element).TypeKind is TypeKind.Enumeration or TypeKind.Boolean
            && element.Low is { } low && element.High is { } high && low >= 0 && high <= 255)
            return (int)high / 8 - (int)low / 8 + 1;
        return 32;
    }

    /// <summary>
    /// A call of a System function DCC evaluates where its arguments are constants (or types, for SizeOf, Low and High):
    /// its value; null where it is not a constant expression's (the call is then an ordinary one).
    /// </summary>
    ExpressionInfo? FoldIntrinsic(Intrinsic intrinsic, InvocationExpressionSyntax invocation, List<ExpressionInfo> arguments)
    {
        foreach (var argument in arguments)
            if (argument.IsError) return Failed;
        var name = invocation.Expression.FirstToken()!;
        if (intrinsic == Intrinsic.Pi) return arguments.Count == 0 ? ExpressionInfo.Constant(Math.PI, Types.Extended) : null;
        if (arguments.Count != 1) return null;
        var only = arguments[0];
        var at = invocation.Arguments.Arguments[0].Expression;
        var type = only.Type;
        var value = only.Value;
        switch (intrinsic)
        {
            // Their argument a type's name or a factor, which dcc64 37.0 parses up to its first binary operator, E2029
            // there (Default(I + 1), IsManagedType(I * 2 + 1) at the *), after which it reads none of the block, as after
            // a System routine's extra argument (ForceError: the parser's ForceSkip; TO-DO-PAS "Native Pascal: Default of
            // a Value and IsManagedType of a Variable, as dcc64", its probes); a parenthesized operation is a factor.
            case Intrinsic.Default or Intrinsic.IsManagedType or Intrinsic.HasWeakRef or Intrinsic.GetTypeKind
                when at is BinaryExpressionSyntax operation:
            {
                while (operation.Left is BinaryExpressionSyntax left) operation = left;
                var op = operation.OperatorToken;
                if (op.IsMissing) return null;
                string written = SyntaxFacts.IsReservedWord(op.Kind) ? op.Text.ToUpperInvariant() : op.Text;
                if (!compilation.ForceError(op, "')'"))
                    Report(op, (s, t) => AsterErrors.Expected(s, t, "')'", "'" + written + "'"));
                return Failed;
            }
            case Intrinsic.SizeOf:
                // Its argument is a factor, which dcc64 37.0 parses up to its first binary operator: SizeOf(2 + 3) and
                // SizeOf(V * 2) its E2029 there, SizeOf((2 + 3)) taken (TO-DO-PAS "Native Pascal: SizeOf of an Untyped Integer
                // Constant as dcc64's").
                if (at is BinaryExpressionSyntax binary)
                {
                    var found = binary.OperatorToken;
                    string spelled = SyntaxFacts.IsReservedWord(found.Kind) ? found.Text.ToUpperInvariant() : found.Text;
                    Report(found, (s, t) => AsterErrors.Expected(s, t, "')'", "'" + spelled + "'"));
                    return Failed;
                }
                // A procedural value, which dcc64 37.0 reads as its call wherever ProceduralValueSignature finds one (a variable's,
                // a parameter's, a field's, a property's, an element's, a typecast's, a method's result named through a value; a
                // reference to a routine's where a name reads it), and a routine's name: its call's result's size (CalledSize;
                // TO-DO-PAS "Native Pascal: SizeOf of a Procedural Variable Read as a Call, as dcc64", its probes).
                if (!only.IsType && (ProceduralValueSignature(at, only) is not null || only.Candidates is not null && only.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None }))
                    return CalledSize(at, only);
                // A procedure's name, of a routine that is no method: 0, as dcc64 37.0 gives it (SizeOf(Q), SizeOf(U.finalization);
                // TO-DO-PAS "Native Pascal: A Unit's Finalization and Initialization Called as Procedures", its probes).
                if (type is null && !only.IsType && only.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None, ReturnType: null, Container: not TypeSymbol }
                    && only.Candidates is not { Count: > 1 })
                    return ExpressionInfo.Constant(0L, Types.Integer);
                // An untyped parameter's value so too, in parentheses too (SizeOf(X), SizeOf((X)); TO-DO-PAS "Native Pascal: An
                // Untyped Parameter's Other Uses Refused by the Binder, as dcc64", its probes, which write 0).
                if (IsUntypedValueIn(at, only)) return ExpressionInfo.Constant(0L, Types.Integer);
                // A bracketed list that holds a variable (SizeOf([V]), SizeOf([1, V]), SizeOf([V..200])), in parentheses too, which
                // its context types (SetOf): the bytes of a set of all of its first element's type's values, as dcc64 37.0 gives
                // them, 32 of an integer or a character whatever its range, an enumeration's or a Boolean's own, a subrange's of
                // them its own (TO-DO-PAS "Native Pascal: SizeOf of a Bracketed List Holding a Variable, and a for-in Over Lists
                // Joined by +, as dcc64", its probes: [B] 1 of a Boolean, [E] 1 of an enumeration of 3 values, 5 of 40, 2 of a
                // subrange B5..B10 of it, [SB] 32 of a Byte).
                if (value is null && !only.IsType && WithoutParentheses(at) is SetConstructorSyntax { Elements: [var firstElement, ..] }
                    && compilation.GetType(firstElement is RangeExpressionSyntax range ? range.Low : firstElement) is { } listElement)
                    return ExpressionInfo.Constant((long)ListSetBytes(listElement), Types.Integer);
                // A generic type's instance in a type section that no declaration of the unit named before the section
                // (IncompleteInstance: const K = SizeOf(TDuo<Integer>) in a class there, an array type's bound, a parameter's
                // default, SizeOf(TDuo<T>) in TBox<T>'s declaration): dcc64 37.0's E2086 naming the generic type with its type
                // parameters ('TDuo<T>', 'TPair<K,V>', 'TArray<T>'), once for each SizeOf (TO-DO-PAS "Native Pascal: The
                // Diagnostics dcc64 Gives Around a Generic Instance's SizeOf, absolute and Hint Directives, as dcc64", its probes).
                if (only.IsType && type is { GenericDefinition: { Arity: > 0 } generic } && IncompleteInstance(type))
                {
                    var named = generic.Name + "<" + string.Join(",", generic.TypeParameters.Select(parameter => parameter.Name)) + ">";
                    Report(at, (s, t) => BindingErrors.TypeNotCompletelyDefined(s, t, named));
                    return Failed;
                }
                if (type is null || type.TypeKind is TypeKind.TypeParameter or TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.Nil) return null;
                // An open string's, its argument's size at run time (TO-DO-PAS "Native Pascal: A var ShortString Parameter as an Open String").
                if (!only.IsType && type.IsOpenString) return null;
                // An old-style object type's value with a table of virtual methods: the size of its object's own type, which its
                // table gives at run time, as dcc64 37.0's SizeOf reads it (Lowerer.Objects.cs).
                if (!only.IsType && TypeRelations.Root(type).IsObject && TypeLayout.TableOf(type) is not null) return null;
                // An untyped integer constant, or Ord of one (PascalCompilation.IsSizedByValue): the size of the least integer type
                // that holds its value, an unsigned one for a value from 0, as dcc64 37.0 gives it (SizeOf(200) 1, SizeOf(-129) 2,
                // SizeOf(3000000000) 4, SizeOf(5000000000) 8).
                if (value is long or ulong && TypeRelations.Root(type).TypeKind == TypeKind.Integer && compilation.IsSizedByValue(at))
                    return ExpressionInfo.Constant(LeastIntegerSize(value), Types.Integer);
                // A type made of a type parameter in a generic body, a value's too (SizedByInstance: TDuo<T>, the definition itself as
                // Self's type in its methods, TDuo<TDuo<T>>, P^ of a ^TDuo<T>): each instance's size, as dcc64 37.0 gives it, which is
                // no constant (const N = SizeOf(TDuo<T>) its E2026), the lowering's SizeOf of the instance's type (Lowerer.Generics.cs'
                // GenericIntrinsic; TO-DO-PAS "Native Pascal: SizeOf of a Generic Record's Instance at a Type Parameter in a Generic
                // Body, as dcc64", its probes: 8 for TDuo<Integer>, 2 for TDuo<Byte>, 16 for TDuo<string>).
                if (SizedByInstance(type)) return null;
                // A type made of a type parameter whose size the binder knows (TArray<T>, TProc<T>, a value of one), no constant
                // either, as dcc64 37.0 takes it (const A = SizeOf(TArray<T>) E2026, SizeOf(A) an Int64; TO-DO-PAS "Native
                // Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as dcc64", its probes). So is a type of its own name
                // made of one (OwnNameMadeOfParameters: PT = ^T declared in the body), as dcc64 37.0 takes it (const P = SizeOf(PT)
                // E2026, SizeOf(PT) an Int64 of 8; TO-DO-PAS "Native Pascal: A Generic Body's SizeOf(T) Constant in a Typed
                // Constant and Through a Closed Instance, as dcc64", its probes).
                if (NamesParameters(type, 0) || OwnNameMadeOfParameters(type)) return null;
                // A set constant, which no declaration types (a typed constant has no value here): the bytes its type spans
                // (SetValue.Bytes: FoldSet's ListBytes, FoldedSets), 32 for [], whatever the set type of its element type
                // holds, as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: A Set Constant Without a Declared Type, as dcc64",
                // its probes: SizeOf([1, 2]) 1, SizeOf(SR) of SR = [0, 200] 26, of SR = [] 32, of SR = [B39] of an enumeration
                // of 40 values 1).
                if (value is SetValue constantSet && TypeRelations.Root(type).TypeKind == TypeKind.Set)
                    return ExpressionInfo.Constant((long)(constantSet.Bytes?.Count ?? type.Size ?? 32), Types.Integer);
                if (type.Size is not { } size)
                {
                    Report(at, (s, t) => BindingErrors.SizeNotKnown(s, t, TypeRelations.DisplayName(type)));
                    return Failed;
                }
                return ExpressionInfo.Constant((long)size, Types.Integer);
            case Intrinsic.Low or Intrinsic.High:
            {
                if (type is null) return null;
                bool high = intrinsic == Intrinsic.High;
                // Low of an open array, an array of const, a dynamic array and a long string, and High of a dynamic array type,
                // constants, as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: Low and High Typed and Checked as dcc64's"): an
                // open array's 0 an Int64, a dynamic array's 0 and its type's -1 Integers, a long string's 1 an Integer.
                var bounded = TypeRelations.Root(type);
                if (!high && bounded.TypeKind is TypeKind.OpenArray or TypeKind.ArrayOfConst) return ExpressionInfo.Constant(0L, Types.Int64);
                if (bounded.TypeKind == TypeKind.DynamicArray && (!high || only.IsType)) return ExpressionInfo.Constant(high ? -1L : 0L, Types.Integer);
                if (!high && bounded is { TypeKind: TypeKind.String, MaxLength: null }) return ExpressionInfo.Constant(1L, Types.Integer);
                if (type.TypeKind == TypeKind.Array && type.IndexTypes.Count > 0) type = type.IndexTypes[0];
                // High of an open string, its argument's greatest length at run time (TO-DO-PAS "Native Pascal: A var ShortString
                // Parameter as an Open String").
                if (high && !only.IsType && type.IsOpenString) return null;
                if (TypeRelations.Root(type) is { MaxLength: { } length }) return ExpressionInfo.Constant(high ? (long)length : 0L, Types.Integer);
                if (!IsOrdinalType(type) || type.Low is not { } low || type.High is not { } top) return null;
                return ExpressionInfo.Constant(OrdinalValue(type, high ? top : low), type);
            }
            case Intrinsic.Length:
                // Of a constant of a string[N] type, TS5('ab') or K of K = TS5('ab'), and of a string or a character cast to
                // ShortString, a value but no constant (FoldTypecast): the type's greatest length whatever the text's, as dcc64
                // 37.0 folds Length(TS5('ab')) 5 and Length(ShortString('abc')) 255, where a join's is its text's, Length(K + K)
                // 4 (TO-DO-PAS "Native Pascal: An AnsiChar Constant From #128 Given to a Byte String of Another Code Page", its
                // probes).
                if (type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.String, MaxLength: { } greatest } shortType
                    && !type.IsOpenString && (shortType == TypeRelations.Root(SystemType("ShortString"))
                        ? WithoutParentheses(at) is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } cast
                            && compilation.GetSymbol(cast.Expression) is TypeSymbol
                            && compilation.GetConstantValue(cast.Arguments.Arguments[0].Expression) is string or char
                        : value is string or char))
                    return ExpressionInfo.Constant((long)greatest, Types.Integer);
                if (value is string text) return ExpressionInfo.Constant((long)text.Length, Types.Integer);
                if (value is char) return ExpressionInfo.Constant(1L, Types.Integer);
                if (type is { TypeKind: TypeKind.Array } && type.IndexTypes.Count > 0 && type.IndexTypes[0] is { Low: { } first, High: { } last })
                    return ExpressionInfo.Constant(IntegerValue(last - first + 1), last - first + 1 > int.MaxValue ? Types.Int64 : Types.Integer);
                return null;
        }
        if (!only.IsConstant || type is null) return null;
        // A Boolean typecast's constant by the ordinal it keeps, Ord(Boolean(5)) 5, as dcc64 37.0 folds it (KeptBoolean).
        var ordinal = OrdinalOf(intrinsic == Intrinsic.Ord ? KeptBoolean(at, only).Value : value, type);
        bool integer = IsIntegerType(type);
        switch (intrinsic)
        {
            case Intrinsic.Ord when ordinal is { } o && IsOrdinalType(type):
            {
                // Of its argument's size (OrdResult), its value cut to it, Ord(5000000000) 705032704, as dcc64 37.0 folds it
                // (TO-DO-PAS "Native Pascal: Ord's Result of Its Argument's Size"); overloads rank it by its value
                // (PascalCompilation.IsUntypedInteger).
                var result = OrdResult(type);
                return ExpressionInfo.Constant(IntegerValue(CutToSize(o, result)), result);
            }
            // Chr of a constant beyond a Char's codes wrapped to 16 bits, Chr(70000) #$1170 and Chr(-1) #$FFFF, as dcc64 37.0 folds
            // it, silently (TO-DO-PAS "Native Pascal: Character Constants Beyond Their Type as dcc64 Reports Them").
            case Intrinsic.Chr when integer && ordinal is { } code:
                return ExpressionInfo.Constant((char)(BitsOf(code) & 0xFFFF), Types.Char);
            // Of a Boolean typecast's constant, the ordinal it keeps one more or less, no E1012, Succ(Boolean(1)) 2 and
            // Succ(Boolean(255)) False, as dcc64 37.0 folds it (BooleanCastOrdinal).
            case Intrinsic.Succ or Intrinsic.Pred when value is bool && BooleanCastOrdinal(invocation) is { } kept:
                return ExpressionInfo.Constant(KeptTruth(kept), type);
            case Intrinsic.Succ or Intrinsic.Pred when ordinal is { } o && IsOrdinalType(type):
            {
                var next = intrinsic == Intrinsic.Succ ? o + 1 : o - 1;
                var root = TypeRelations.Root(type);
                // An integer's in the type Succ gives (IntegerIntrinsicResult: an Integer for a type narrower than a Cardinal), a
                // typecast's too, E2099 beyond it, an untyped constant of its value (PascalCompilation.IsUntypedConstant), as
                // dcc64 37.0 folds Succ(Byte(255)) 256, Pred(Word(0)) -1 and Succ(TR(10)) 11 of a subrange 1..10 (TO-DO-PAS
                // "Native Pascal: Succ and Pred of Typed Constants Folded as dcc64").
                if (root.TypeKind == TypeKind.Integer)
                    return CheckedIntegerResult(at.FirstToken()!, next, IntegerIntrinsicResult(intrinsic, IntegerOperandOf(at, only, type)));
                // An enumeration's beyond its values is folded, as dcc64 37.0 folds Succ(Blue) and Pred(Red), and CheckRange takes
                // it as the type's own constant (TO-DO-PAS "Native Pascal: Succ and Pred Beyond a Type's Bounds as dcc64 Reports Them").
                if (root.TypeKind != TypeKind.Enumeration && (next < (root.Low ?? long.MinValue) || next > (root.High ?? ulong.MaxValue)))
                {
                    Report(at, BindingErrors.ConstantViolatesSubrange);
                    return Failed;
                }
                return ExpressionInfo.Constant(OrdinalValue(type, next), type);
            }
            case Intrinsic.Odd when integer && ordinal is { } o:
                return ExpressionInfo.Constant(o % 2 != 0, Types.Boolean);
            case Intrinsic.Abs when integer && ordinal is { } o:
            {
                // In the type Abs gives (IntegerIntrinsicResult: an Integer, an Int64 of an 8-byte argument), the argument cut
                // to it and the result wrapped in it, as dcc64 37.0 folds Abs(Low(Integer)) -2147483648, Abs(Cardinal(4000000000))
                // 294967296 and Abs(High(UInt64)) 1 (TO-DO-PAS "Native Pascal: Abs and Sqr of Constants Folded Wrapped").
                var result = IntegerIntrinsicResult(intrinsic, IntegerOperandOf(at, only, type));
                var absolute = Math.Abs(OrdinalOf(CutToType(IntegerValue(o), result))!.Value);
                return ExpressionInfo.Constant(CutToType(IntegerValue(absolute), result), result);
            }
            // A real's as dcc64 37.0 folds it, the real where it is not below 0 and else its negation, so that Abs(-0.0) is
            // -0.0 and Abs of a NaN its NaN with the sign flipped (Abs(NaN) of System.Math's NaN, whose sign is set, a positive
            // NaN), where its code at run time clears the sign bit (Lowerer.AbsoluteReal; TO-DO-PAS "Native Pascal: System.Math's
            // NaN Arguments and ArcTanh(-0), as dcc64").
            case Intrinsic.Abs when value is double real:
                return ExpressionInfo.Constant(real >= 0 ? real : -real, Types.Extended);
            case Intrinsic.Sqr when integer && ordinal is { } o:
            {
                // Its 64 bits, wrapped (Sqr(High(Int64)) 1); within an Integer's or a Cardinal's values an untyped constant of
                // them (PascalCompilation.IsUntypedConstant), beyond them its low 32 bits as an Integer, of an Int64's type, as
                // dcc64 37.0 folds Sqr(46341) 2147488281, Sqr(MaxInt) 1 (an Int64's size and variant) and Sqr(Cardinal(70000))
                // 605032704 (TO-DO-PAS "Native Pascal: Abs and Sqr of Constants Folded Wrapped").
                ulong bits = BitsOf(o);
                long square = unchecked((long)(bits * bits));
                decimal folded = square >= int.MinValue && square <= uint.MaxValue ? square : unchecked((int)(uint)square);
                return ExpressionInfo.Constant(IntegerValue(folded), LiteralIntegerType(square));
            }
            // Sqr of a real constant is no constant, as dcc64 37.0 takes it: E2026 where one is wanted, a value elsewhere
            // (TO-DO-PAS "Native Pascal: E2026 for Sqr of a Real Constant in a Const Declaration").
            // Of an integer of 4 bytes at most; of a wider one (Round(5000000000), Trunc(High(Int64))) E2008, as dcc64 37.0
            // reports it (Binder.NumberArgumentRefused).
            case Intrinsic.Round or Intrinsic.Trunc when integer && ordinal is { } o && !IntegerOperandOf(at, only, type).IsWide:
                return IntegerResult(name, o, Types.Int64);
            case Intrinsic.Round or Intrinsic.Trunc when value is double real:
            {
                // Round as the processor does by default: a half to the even neighbour. Beyond Int64's range, NaN and an
                // infinity Low(Int64), as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: Trunc and Round of a Real Beyond
                // Int64, NaN or Infinity"; Lowerer.Truncated), W1012 where an Integer takes it.
                var whole = intrinsic == Intrinsic.Round ? Math.Round(real, MidpointRounding.ToEven) : Math.Truncate(real);
                if (!(whole >= -9223372036854775808.0 && whole < 9223372036854775808.0)) return ExpressionInfo.Constant(long.MinValue, Types.Int64);
                return ExpressionInfo.Constant((long)whole, Types.Int64);
            }
            case Intrinsic.Hi or Intrinsic.Lo when integer && ordinal is { } o:
            {
                ulong bits = BitsOf(o);
                return ExpressionInfo.Constant((long)(intrinsic == Intrinsic.Hi ? (bits >> 8) & 0xFF : bits & 0xFF), SystemType("Byte"));
            }
            case Intrinsic.Swap when integer && ordinal is { } o:
            {
                ulong bits = BitsOf(o);
                ulong swapped = (bits & ~0xFFFFUL) | ((bits & 0xFF) << 8) | ((bits >> 8) & 0xFF);
                return ExpressionInfo.Constant(IntegerValue(Wrap(swapped, type)), type);
            }
        }
        return null;
    }

    /// <summary>
    /// SizeOf of a procedural value or a routine's name, which dcc64 37.0 reads as its call (FoldIntrinsic; TO-DO-PAS "Native
    /// Pascal: SizeOf of a Procedural Variable Read as a Call, as dcc64", its probes): its result's size, 0 for a procedure's
    /// (SizeOf(P) of a P: procedure, of a method pointer's, of a reference's, SizeOf(Q), SizeOf(O.M)), 1 for a function: Byte's;
    /// E2035 where the call needs arguments (a default parameter's does not: 1 of a function(X: Integer = 1): Byte), E2250 for
    /// overloads none of which is called without them (NotEnoughError), and for a routine's name the errors Called reports
    /// (E2251 for two overloads called without arguments, E2076 for an instance method named through its type). A procedural
    /// value's result of a type parameter's (F: TFunc&lt;T&gt; in a generic body), its call marked and its result's type
    /// recorded, which the lowering's SizeOf takes in a template (Lowerer.Generics.cs, GenericIntrinsic), and a routine's
    /// result of one, are no constant: null. So too a result of a type made of one whose size each instance gives
    /// (SizedByInstance: F: TFunc&lt;TDuo&lt;T&gt;&gt;, a method's TDuo&lt;T&gt;; TO-DO-PAS "Native Pascal: SizeOf of a Generic
    /// Record's Instance at a Type Parameter in a Generic Body, as dcc64", its probes: 2 for TDuo&lt;Byte&gt;).
    /// </summary>
    ExpressionInfo? CalledSize(ExpressionSyntax at, ExpressionInfo only)
    {
        TypeSymbol? result;
        if (ProceduralValueSignature(at, only) is { } signature)
        {
            if (RequiredParameters(signature) > 0)
            {
                Report(at, BindingErrors.NotEnoughParameters);
                return Failed;
            }
            if (signature.ReturnType is not { } returned) return ExpressionInfo.Constant(0L, Types.Integer);
            if (returned.TypeKind == TypeKind.TypeParameter || SizedByInstance(returned))
            {
                compilation.MarkImplicitCall(at, only.Type!);
                compilation.Record(at, returned, null);
                return null;
            }
            result = returned;
        }
        else
        {
            var called = Called(at, only);
            if (called.IsError) return Failed;
            switch (ProcedureValueOf(at, called, variables: false))
            {
                case ProcedureValue.NotEnough:
                    Report(at, NotEnoughError(at, called));
                    return Failed;
                case ProcedureValue.NoValue:
                    return ExpressionInfo.Constant(0L, Types.Integer);
            }
            if (called.Type is not { TypeKind: not TypeKind.TypeParameter } named || SizedByInstance(named)) return null;
            result = named;
        }
        if (result.Size is not { } size)
        {
            Report(at, (s, t) => BindingErrors.SizeNotKnown(s, t, TypeRelations.DisplayName(result)));
            return Failed;
        }
        return ExpressionInfo.Constant((long)size, Types.Integer);
    }

    /// <summary>
    /// Whether a type of no size the binder knows is made of a type parameter, so that each of a generic body's instances gives
    /// its size (FoldIntrinsic's SizeOf, CalledSize): a generic type's definition (named in its methods, Self's type there), an
    /// instance of one at a type parameter or a type made of one (TDuo&lt;T&gt;, TDuo&lt;TDuo&lt;T&gt;&gt;), an anonymous type made
    /// of one (NamesParameters), a type nested in a generic type's definition. A closed type of no size (a file type, a C#
    /// struct) is none: NP0002 still.
    /// </summary>
    static bool SizedByInstance(TypeSymbol type) =>
        type.Size is null && type.TypeKind is not (TypeKind.TypeParameter or TypeKind.Error)
        && (type is { TypeParameters.Count: > 0, GenericDefinition: null, TypeArguments.Count: 0 } || NamesParameters(type, 0)
            || type.Container is TypeSymbol { TypeParameters.Count: > 0, GenericDefinition: null });

    /// <summary>
    /// Whether a type of its own name is made of a type parameter (PT = ^T, TF = function: T, AT = array[0..1] of T, a record of
    /// a field of T, an array of such a record, declared in a generic body): its target's, its elements', its index's, its
    /// signature's or its record's fields' types name one (NamesParameters) or are such types of their own names, a pointer's
    /// size the binder knows, an array's or a record's each instance's (Binder.Generics.cs' SizeAt; TO-DO-PAS "Native Pascal: A
    /// Generic Body's Typed Constants Per Instance, as dcc64", its probes: SizeOf(RT) of RT = record A: T; B: Byte end 8 in
    /// TBox&lt;Integer&gt;, 2 in TBox&lt;Byte&gt;, an Int64).
    /// </summary>
    static bool OwnNameMadeOfParameters(TypeSymbol type) => OwnNameMadeOfParameters(type, 0);

    static bool OwnNameMadeOfParameters(TypeSymbol type, int depth)
    {
        if (depth > 16 || type.Name.Length == 0 || type.TypeKind == TypeKind.TypeParameter || type.GenericDefinition is not null) return false;
        bool MadeOf(TypeSymbol? part) => part is not null && (NamesParameters(part, 0) || OwnNameMadeOfParameters(part, depth + 1));
        return MadeOf(type.ElementType) && type.TypeKind != TypeKind.Pointer || NamesParameters(type.ElementType, 0)
            || type.IndexTypes.Any(index => NamesParameters(index, 0))
            || type.Signature is { } signature && (NamesParameters(signature.ReturnType, 0) || signature.Parameters.Any(parameter => NamesParameters(parameter.Type, 0)))
            || type.TypeKind == TypeKind.Record && type.Fields.Any(field => MadeOf(field.Type));
    }

    /// <summary>
    /// Whether a true constant's value, bound and no constant, is one each instance of a generic body gives, as dcc64 37.0
    /// takes it (BindConstant; TO-DO-PAS "Native Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as dcc64", its
    /// probes: 8, 2 and 16 for M = SizeOf(T) * 2 in TBox&lt;Integer&gt;, TBox&lt;Byte&gt; and TBox&lt;string&gt;): made of SizeOf of a
    /// type parameter or of a value of one (SizeOf(T), SizeOf(V)), of constants and of true constants such as these, by
    /// operators and parentheses, by Chr, Ord, Abs, Odd, Lo, Hi, Round, Trunc, Succ and Pred, and by typecasts to ordinal and
    /// real types. Not SizeOf of a type made of a type parameter (SizeOf(TDuo&lt;T&gt;), SizeOf(Self), SizeOf(TArray&lt;T&gt;)),
    /// an element (S[K]) nor a set ([K]): E2026 still, as in dcc64, which takes none of these as a constant where its value
    /// must be the generic body's own (a case label, a bound, a set's element type), as the binder takes none (E2026). At
    /// least one of its parts is SizeOf of a type parameter or such a constant (MadeByInstance's named): a value made of
    /// constants alone that is no constant is one the binder refused.
    /// </summary>
    bool ByInstance(ExpressionSyntax expression)
    {
        bool named = false;
        return MadeByInstance(expression, ref named) && named;
    }

    /// <summary>
    /// Whether a true constant is a set of an element made as ByInstance takes it (SS = [K], [1, K], [0..K] of K = SizeOf(T)), which
    /// is in error (E2001, E2010), as in dcc64 37.0, whose X in SS is E2015 then (Binder.Operators.cs' ErrorOperand).
    /// </summary>
    bool ByInstanceSet(ConstantSymbol constant)
    {
        if (constant.ValueSyntax is null || WithoutParentheses(constant.ValueSyntax) is not SetConstructorSyntax list) return false;
        foreach (var element in list.Elements)
            if (element is RangeExpressionSyntax range ? ByInstance(range.Low) || ByInstance(range.High) : ByInstance(element)) return true;
        return false;
    }

    /// <summary>Whether an expression is made as ByInstance takes it; named is set where one of its parts is SizeOf of a type parameter or such a constant.</summary>
    bool MadeByInstance(ExpressionSyntax expression, ref bool named)
    {
        if (compilation.GetConstantValue(expression) is not null) return true;
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return MadeByInstance(parenthesized.Expression, ref named);
            case UnaryExpressionSyntax unary:
                return MadeByInstance(unary.Operand, ref named);
            case BinaryExpressionSyntax binary:
                return MadeByInstance(binary.Left, ref named) && MadeByInstance(binary.Right, ref named);
            case IdentifierNameSyntax or MemberAccessExpressionSyntax:
                if (compilation.GetSymbol(expression is MemberAccessExpressionSyntax access ? access.Name : expression) is not ConstantSymbol { IsByInstance: true }) return false;
                named = true;
                return true;
            case InvocationExpressionSyntax { Arguments.Arguments: [var only] } call:
                var argument = only.Expression;
                switch (compilation.GetSymbol(call.Expression))
                {
                    case RoutineSymbol { Intrinsic: Intrinsic.SizeOf }:
                        var sized = compilation.GetSymbol(argument) as TypeSymbol ?? compilation.GetType(argument);
                        if (sized is not { TypeKind: TypeKind.TypeParameter }) return false;
                        named = true;
                        return true;
                    case RoutineSymbol { Intrinsic: Intrinsic.Chr or Intrinsic.Ord or Intrinsic.Abs or Intrinsic.Odd or Intrinsic.Lo or Intrinsic.Hi
                        or Intrinsic.Round or Intrinsic.Trunc or Intrinsic.Succ or Intrinsic.Pred }:
                        return MadeByInstance(argument, ref named);
                    case TypeSymbol cast when TypeRelations.Root(cast) is { } castRoot && (castRoot.IsOrdinal || castRoot.TypeKind == TypeKind.Real):
                        return MadeByInstance(argument, ref named);
                }
                return false;
        }
        return false;
    }

    /// <summary>
    /// A true constant each instance of a generic type gives (ByInstance), named through a closed instance of the type
    /// (TBox&lt;Integer&gt;.RC, B.RS of a B: TBox&lt;Integer&gt;), as dcc64 37.0 takes it: that instance's constant, its expression
    /// folded with the instance's type arguments in place of the type's parameters (InstanceFolded), of the constant's type
    /// where the value is of its kind (an Int64 of SizeOf(T) * 10), a constant wherever one is wanted: an array's bound, a case
    /// label, a typed constant's value, K = TBox&lt;Integer&gt;.RC * 2 (TO-DO-PAS "Native Pascal: A Generic Body's SizeOf(T)
    /// Constant in a Typed Constant and Through a Closed Instance, as dcc64", its probes: 80, 10 for TBox&lt;Byte&gt;.RC, 24 for
    /// RS of a TBox of a record of three Int64s, 0 for RD = 10 div (SizeOf(T) - SizeOf(T))). Null where the type is no closed
    /// instance of the constant's (TBox&lt;U&gt; in a generic body, whose value the lowering's InstanceConstant gives) or where a
    /// part of its expression has no value the binder knows (an argument of no size known).
    /// </summary>
    ExpressionInfo? ClosedInstanceConstant(ConstantSymbol constant, TypeSymbol? through)
    {
        if (!constant.IsByInstance || constant.ValueSyntax is not { } value || constant.Type is not { } type || through is null
            || constant.Container is not TypeSymbol { TypeParameters.Count: > 0 } definition)
            return null;
        var instance = TypeRelations.Root(through);
        if (instance.GenericDefinition != definition) return null;
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < instance.TypeArguments.Count && i < definition.TypeParameters.Count; i++) map[definition.TypeParameters[i]] = instance.TypeArguments[i];
        quiet++;
        try
        {
            if (InstanceFolded(value, map, definition) is not { Value: { } folded, Type: { } foldedType }) return null;
            return ExpressionInfo.Constant(folded, TypeRelations.Root(type).TypeKind == TypeRelations.Root(foldedType).TypeKind ? type : foldedType);
        }
        finally
        {
            quiet--;
        }
    }

    /// <summary>
    /// An expression of a by-instance constant of a generic type (MadeByInstance's forms) folded with type arguments in place of
    /// the type's parameters (ClosedInstanceConstant's map): SizeOf of a parameter or of a value of one its argument's size, a
    /// by-instance constant of the type its own expression's, operators, intrinsics and typecasts folded as the binder folds
    /// constants. An integer div or mod by 0 gives 0 (FoldBinary, its E2098 left out) and an integer divided by 0 by / an
    /// infinity or NaN, as dcc64 37.0 folds them in an instance (its probes: 10 div Z, 10 mod Z and -7 div Z 0, K / Z +Inf and
    /// Z / Z NaN of Z = K - K). Null where a part is none of these or has no value known.
    /// </summary>
    ExpressionInfo? InstanceFolded(ExpressionSyntax expression, Dictionary<TypeSymbol, TypeSymbol> map, TypeSymbol definition)
    {
        if (compilation.GetConstantValue(expression) is { } known)
            return compilation.GetType(expression) is { } knownType ? ExpressionInfo.Constant(known, knownType) : null;
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return InstanceFolded(parenthesized.Expression, map, definition);
            case UnaryExpressionSyntax unary:
                return InstanceFolded(unary.Operand, map, definition) is { } operand ? FoldedOrNull(FoldUnary(unary, operand)) : null;
            case BinaryExpressionSyntax binary:
            {
                if (InstanceFolded(binary.Left, map, definition) is not { } left || InstanceFolded(binary.Right, map, definition) is not { } right) return null;
                if (binary.OperatorToken.Kind == SyntaxKind.SlashToken && IsIntegerType(left.Type) && IsIntegerType(right.Type)
                    && OrdinalOf(left.Value) is { } dividend && OrdinalOf(right.Value) == 0)
                    return ExpressionInfo.Constant((double)dividend / 0.0, Types.Extended);
                return FoldedOrNull(FoldBinary(binary, left, right));
            }
            case IdentifierNameSyntax or MemberAccessExpressionSyntax:
            {
                var named = compilation.GetSymbol(expression is MemberAccessExpressionSyntax access ? access.Name : expression);
                return named is ConstantSymbol { IsByInstance: true, ValueSyntax: { } namedValue } && named.Container == definition
                    ? InstanceFolded(namedValue, map, definition) : null;
            }
            case InvocationExpressionSyntax { Arguments.Arguments: [var only] } call:
            {
                var argument = only.Expression;
                switch (compilation.GetSymbol(call.Expression))
                {
                    case RoutineSymbol { Intrinsic: Intrinsic.SizeOf }:
                        var sized = compilation.GetSymbol(argument) as TypeSymbol ?? compilation.GetType(argument);
                        return sized is not null && map.TryGetValue(sized, out var given) && given.Size is { } size ? ExpressionInfo.Constant((long)size, Types.Integer) : null;
                    case RoutineSymbol { Intrinsic: not Intrinsic.None } intrinsic:
                        return InstanceFolded(argument, map, definition) is { } folded ? FoldedOrNull(FoldIntrinsic(intrinsic.Intrinsic, call, [folded])) : null;
                    case TypeSymbol cast:
                        return InstanceFolded(argument, map, definition) is { } castValue ? FoldedOrNull(FoldTypecast(cast, castValue)) : null;
                }
                return null;
            }
        }
        return null;
    }

    /// <summary>A folding's result where it is a constant; null where it is none or an error.</summary>
    static ExpressionInfo? FoldedOrNull(ExpressionInfo? info) => info is { IsConstant: true, IsError: false } ? info : null;

    /// <summary>
    /// A value typecast of a constant, T(X): an ordinal wrapped to an ordinal type's size and sign, a number to a real
    /// type, a string or character to a string type, a set to a set type, nil to a reference type; null for the others,
    /// which are no constants.
    /// </summary>
    ExpressionInfo? FoldTypecast(TypeSymbol type, ExpressionInfo argument)
    {
        if (argument.IsError) return Failed;
        if (!argument.IsConstant) return null;
        var root = TypeRelations.Root(type);
        var value = argument.Value;
        switch (root.TypeKind)
        {
            // A constant pointer's address as an integer, NativeUInt(RT_RCDATA); nil's is 0. As a character or an enumeration
            // too, cut to its size, Char(nil) #0 (TO-DO-PAS "Native Pascal: E2089 for Integers Cast to Strings and Procedural
            // Values").
            case TypeKind.Integer or TypeKind.Char or TypeKind.Enumeration when value is PointerValue or NilValue:
                return ExpressionInfo.Constant(OrdinalValue(type, Wrap(value is PointerValue pointer ? pointer.Address : 0, type)), type);
            // A constant object or pointer as a Boolean: True where it is not nil, whatever its bytes (a ByteBool's, a
            // WordBool's or a LongBool's all ones), as dcc64 37.0 folds Boolean(TObject($100)) and Boolean(Pointer($100)),
            // where a variable's is its low byte's (TO-DO-PAS "Native Pascal: Typecasts Between Ordinals and Objects" and
            // "Native Pascal: E2089 for Integers Cast to Strings and Procedural Values"); Boolean(nil) is False.
            case TypeKind.Boolean when value is PointerValue or NilValue && argument.Type is { } constantObject
                && TypeRelations.Root(constantObject).TypeKind is TypeKind.Class or TypeKind.Pointer or TypeKind.Nil:
                return ExpressionInfo.Constant(value is PointerValue, type);
            // An integer or a character as a Boolean: the low byte of the ordinal dcc64 37.0 keeps (KeptBooleanOrdinal), False
            // or True as it is zero or not, Boolean(256) False and Boolean(4294967296) True, as dcc64 stores it (TO-DO-PAS
            // "Native Pascal: A Boolean Typecast of a Constant Keeping Its Value, as dcc64").
            case TypeKind.Boolean when !TypeRelations.IsWideBoolean(type) && argument.Type is { } from
                && TypeRelations.Root(from).TypeKind is TypeKind.Integer or TypeKind.Char && OrdinalOf(value) is { } kept:
                return ExpressionInfo.Constant(Wrap(KeptBooleanOrdinal(kept, from), type) != 0, type);
            // A ByteBool's, a WordBool's or a LongBool's True as all ones, Byte(ByteBool(True)) 255, as dcc64 37.0 casts it.
            case TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration when OrdinalOf(value, argument.Type) is { } ordinal:
                return ExpressionInfo.Constant(OrdinalValue(type, Wrap(ordinal, type)), type);
            // An ordinal as a constant pointer, PChar(10), Delphi's MakeIntResource(1); 0 is nil (TO-DO-PAS "Native Pascal:
            // Delphi's Windows Units' Smaller Constructs").
            // And as an object, a sentinel no object is: Vcl.Controls' NullDockSite = TWinControl($FFFFFFFF).
            case TypeKind.Pointer or TypeKind.Class when IsIntegerType(argument.Type) && OrdinalOf(value) is { } address:
                ulong bits = address < 0 ? (ulong)(long)address : (ulong)address;
                return ExpressionInfo.Constant(bits == 0 ? NilValue.Instance : new PointerValue(bits), type);
            case TypeKind.Pointer when value is PointerValue:
                return ExpressionInfo.Constant(value, type);
            case TypeKind.Real when RealOf(value) is { } real:
                return ExpressionInfo.Constant(real, type);
            // An AnsiChar of #128 to #255 as a byte string its byte as it is, in the string's code page (UTF8String(#233) the one
            // byte $E9, TA1251(#233) 'й'; the lowering's ToBytes), as a short string or a UTF-16 string the character the ANSI code
            // page makes of it (string(#128) '€'), as dcc64 37.0 casts it (TO-DO-PAS "Native Pascal: An Indexed Byte String Constant").
            case TypeKind.String when value is char ansi && ansi >= 0x80 && TypeRelations.IsByteString(root)
                && argument.Type is { } from && IsAnsiChar(from):
                return ExpressionInfo.Constant(ansi, type);
            // A string or a character cast to ShortString is a value of that type, no constant (ShortString('x') + #200 an
            // AnsiString's value, const K = ShortString('x') E2026), but its Length one (FoldIntrinsic), where a cast to a
            // string[N] type, and one of a short string constant to ShortString, are constants (TS5('ab'), ShortString(K) of
            // K = TS5('ab')), as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: An AnsiChar Constant From #128 Given to a
            // Byte String of Another Code Page", its probes).
            case TypeKind.String when root == TypeRelations.Root(SystemType("ShortString"))
                && !(argument.Type is { } shortFrom && TypeRelations.Root(shortFrom).MaxLength is not null):
                return null;
            // Cast to a string[N] type its text cut to N characters, TS5('abcdefgh') 'abcde', as dcc64 37.0 casts it, where it
            // keeps a short string variable's characters (TO-DO-PAS "Native Pascal: A Short String Typecast to a Shorter Type
            // Keeping Its Characters, as dcc64", its probes; the lowering's ShortTypecastArgument).
            case TypeKind.String when value is string or char:
                var castText = TypeRelations.IsByteString(root) ? TextOf(value) : TextOf(argument);
                return ExpressionInfo.Constant(root.MaxLength is { } castLength && castText.Length > castLength ? castText.Substring(0, castLength) : castText, type);
            case TypeKind.Set when value is SetValue:
                return ExpressionInfo.Constant(value, type);
            case TypeKind.Pointer or TypeKind.Class or TypeKind.ClassReference or TypeKind.Interface or TypeKind.Procedural
                or TypeKind.DynamicArray when value is NilValue:
                return ExpressionInfo.Constant(value, type);
        }
        return null;
    }
}
