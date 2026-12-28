// Currency and Comp (TO-DO-PAS "Native Pascal: Currency and Comp"), as Delphi's: each an Int64 in a struct of its own
// ($Currency, $Comp, of one field, Value), so that HNIR tells them from Int64 and from each other and no conversion takes
// one for another. A Currency is its value's ten-thousandths: + and - of two are their Int64s', exact; * rounds the
// product to four decimals, a half to the even neighbour (System's _CurrMul, through 128 bits); a real becomes one
// rounded to four decimals, a half to even, as the processor's rounding makes Delphi's (a literal's exact decimal value,
// not its double's); an integer one exactly; it
// becomes a real as its Int64 divided by 10000. A Comp is an Int64 that arithmetic treats as a real (the binder types
// its operations Extended): a real becomes one rounded to an integer, a half to even, an integer one exactly. A Currency
// or a Comp compares with one of its own type or an integer exactly, with a real as a Double. Trunc, Round, Abs and Sqr
// of a Currency are exact; Round rounds a half to even, as Delphi's.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    const string CurrencyName = "$Currency", CompName = "$Comp";

    /// <summary>Currency's or Comp's struct, defined when first used.</summary>
    StructType ScaledType(string name)
    {
        if (!structs.ContainsKey(name)) structs[name] = new StructDef(name, [new Field("Value", HType.I64)]);
        return new StructType(name);
    }

    /// <summary>Whether an HNIR type is Currency's or Comp's.</summary>
    static bool IsScaled(HType type) => type is StructType { Name: CurrencyName or CompName };

    static bool IsCurrency(HType type) => type is StructType { Name: CurrencyName };

    /// <summary>A Currency's or a Comp's Int64.</summary>
    static Expr BitsOf(Expr value, HType type) => new FieldRef(value, ((StructType)type).Name, "Value");

    /// <summary>A Currency or a Comp of an Int64, through a temporary.</summary>
    Expr OfBits(Expr bits, HType type)
    {
        var made = Temporary("scaled", type);
        return new Sequence([new Assign(new FieldRef(new LocalRef(made), ((StructType)type).Name, "Value"), bits)], new LocalRef(made));
    }

    /// <summary>
    /// A constant as a Currency or a Comp, rounded as the conversion at run time rounds, a real literal's (At, signed or
    /// parenthesized) from its exact decimal value; a real beyond Int64's range once scaled (a Currency's scaled as a
    /// Double), NaN or an infinity as dcc64 37.0 folds it (RoundedBits), where the run time's _Round gives Low(Int64);
    /// null for another target.
    /// </summary>
    Expr? ScaledConstant(object value, HType type, SyntaxNode? at)
    {
        if (!IsScaled(type)) return null;
        long scale = IsCurrency(type) ? 10000 : 1;
        long? bits = value switch
        {
            double when LiteralScaled(at, IsCurrency(type) ? 4 : 0, false) is { } exact => exact,
            double real => RoundedBits(real * scale),
            long integer => integer * scale,
            ulong unsigned => (long)unsigned * scale,
            _ => null,
        };
        return bits is { } known ? OfBits(new Const(known, HType.I64), type) : null;
    }

    /// <summary>
    /// A real rounded to an Int64, a half to even (ScaledConstant); beyond Int64's range, NaN or an infinity, its
    /// significand as 64 bits (a Double's 53, its leading 1 included, then 11 zeros), negated where the real's sign is,
    /// as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: NaN or a Real Beyond Int64 Given to a Currency or a Comp"):
    /// 1e19 -8446744073709551616 (its value's low 64 bits), 1e301 -1231068949876566016, NaN of 0.0 / 0.0, whose sign is,
    /// 2^62, an infinity Low(Int64).
    /// </summary>
    static long RoundedBits(double real)
    {
        double whole = Math.Round(real, MidpointRounding.ToEven);
        if (whole >= -9223372036854775808.0 && whole < 9223372036854775808.0) return (long)whole;
        long bits = BitConverter.DoubleToInt64Bits(real);
        long significand = unchecked((long)(((ulong)bits & 0xFFFFFFFFFFFFFUL | 1UL << 52) << 11));
        return bits < 0 ? unchecked(-significand) : significand;
    }

    /// <summary>
    /// A real literal's exact value times 10 to the power Decimals, rounded to an integer, a half to the even one, signed
    /// (Negative, or by a - before it) or parenthesized; null for another expression or a value beyond Int64.
    /// </summary>
    static long? LiteralScaled(SyntaxNode? at, int decimals, bool negative) => at switch
    {
        LiteralExpressionSyntax { Token: { Kind: SyntaxKind.RealLiteralToken } token } => ScaledText(token.Text, decimals, negative),
        ParenthesizedExpressionSyntax parenthesized => LiteralScaled(parenthesized.Expression, decimals, negative),
        UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.MinusToken } negated => LiteralScaled(negated.Operand, decimals, !negative),
        UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken } signed => LiteralScaled(signed.Operand, decimals, negative),
        _ => null,
    };

    /// <summary>
    /// A real literal's text (digits, a point, digits, an exponent) as LiteralScaled gives it: its significant digits, the
    /// first Kept of them the integer, the next one and those after it rounding it, as System's _ValCurrency reads a text.
    /// </summary>
    static long? ScaledText(string text, int decimals, bool negative)
    {
        var digits = new List<int>();
        int i = 0, fraction = 0, power = 0;
        bool point = false;
        for (; i < text.Length && (text[i] is >= '0' and <= '9' || text[i] == '.' && !point); i++)
        {
            if (text[i] == '.') point = true;
            else
            {
                if (digits.Count > 0 || text[i] != '0') digits.Add(text[i] - '0');
                if (point) fraction++;
            }
        }
        if (i < text.Length && text[i] is 'e' or 'E')
        {
            bool below = ++i < text.Length && text[i] == '-';
            if (i < text.Length && text[i] is '+' or '-') i++;
            for (; i < text.Length && text[i] is >= '0' and <= '9'; i++)
                if (power < 100000) power = power * 10 + (text[i] - '0');
            if (below) power = -power;
        }
        if (i < text.Length) return null;
        int kept = digits.Count + power - fraction + decimals;
        if (kept > 19) return null;
        ulong magnitude = 0;
        for (int k = 0; k < kept; k++) magnitude = magnitude * 10 + (ulong)(k < digits.Count ? digits[k] : 0);
        if (kept >= 0 && kept < digits.Count)
        {
            int next = digits[kept];
            bool sticky = false;
            for (int k = kept + 1; k < digits.Count; k++) sticky |= digits[k] != 0;
            if (next > 5 || next == 5 && (sticky || magnitude % 2 == 1)) magnitude++;
        }
        if (magnitude > (negative ? 9223372036854775808UL : 9223372036854775807UL)) return null;
        return negative && magnitude != 0 ? -(long)(magnitude - 1) - 1 : (long)magnitude;
    }

    /// <summary>A conversion to or from a Currency or a Comp; null where neither type is one, or the conversion is not one of theirs.</summary>
    Expr? ScaledConversion(Expr value, HType from, HType to, SyntaxNode at)
    {
        if (IsScaled(from) && IsScaled(to))
            return IsCurrency(from)
                ? OfBits(SystemCall("_CurrRound", BitsOf(value, from)), to)
                : OfBits(new Binary(BinaryOp.Mul, BitsOf(value, from), new Const(10000L, HType.I64)), to);
        if (IsScaled(from))
        {
            if (!to.IsFloating) return null;
            Expr real = new H.Convert(BitsOf(value, from), HType.F64);
            if (IsCurrency(from)) real = new Binary(BinaryOp.Div, real, new Const(10000.0, HType.F64));
            return Coerce(real, HType.F64, to, at);
        }
        if (!IsScaled(to)) return null;
        if (from.IsInteger && from != HType.Bool && from != HType.Char)
        {
            var bits = Coerce(value, from, HType.I64, at);
            return OfBits(IsCurrency(to) ? new Binary(BinaryOp.Mul, bits, new Const(10000L, HType.I64)) : bits, to);
        }
        if (from.IsFloating)
        {
            var real = Coerce(value, from, HType.F64, at);
            if (IsCurrency(to)) real = new Binary(BinaryOp.Mul, real, new Const(10000.0, HType.F64));
            return OfBits(SystemCall("_Round", real), to);
        }
        return null;
    }

    /// <summary>+, - or * of two Currency values, the binder's Currency.</summary>
    Expr CurrencyArithmetic(string op, Expr left, Expr right, HType type)
    {
        Expr a = BitsOf(left, type), b = BitsOf(right, type);
        return OfBits(op switch
        {
            "+" => new Binary(BinaryOp.Add, a, b),
            "-" => new Binary(BinaryOp.Sub, a, b),
            _ => SystemCall("_CurrMul", a, b),
        }, type);
    }

    /// <summary>
    /// A real product or quotient dcc64 37.0 computes by a call of its own, or an integer's quotient by a Comp value, as it
    /// computes and checks them under {$Q-} too (Binder.ScaledCallOf; TO-DO-PAS "Native Pascal: A Currency Product and a Comp
    /// or Currency Quotient Checked as dcc64's"), in the binder's type: a Currency product exactly through System's
    /// _CurrMulChecked, a currency literal at its exact decimal value (Cu * 0.5 of 0.0003 is 0.0002, a half to even),
    /// EIntOverflow beyond an Int64; a quotient of the operands' Int64s (ScaledBits) as reals, scaled to the left operand's
    /// scale (_ScaledDiv: 0.1 / 0.3 of two Currency values is 1 / 3), EZeroDivide by 0; an integer by a Currency, a Scaled
    /// value or a Comp constant a Currency (_IntCurrDiv), EDivByZero by 0; an integer by a Comp value their Int64 quotient
    /// (7 / Co of 2 is 3), EDivByZero by 0. Null for any other.
    /// </summary>
    Expr? ScaledCallValue(BinaryExpressionSyntax binary, HType result)
    {
        if (!result.IsFloating && !IsScaled(result) || compilation.Specializer is not { } binder) return null;
        var (kind, left, right) = binder.ScaledCallOf(binary);
        if (kind == ScaledCall.None) return null;
        var a = ScaledBits(binary.Left, left);
        var b = ScaledBits(binary.Right, right);
        var (value, type) = kind switch
        {
            ScaledCall.CurrencyProduct => (OfBits(SystemCall("_CurrMulChecked", a, b), ScaledType(CurrencyName)), ScaledType(CurrencyName)),
            ScaledCall.Quotient => (SystemCall("_ScaledDiv", a, b, new Const(ScaleOf(right) - ScaleOf(left), HType.I32)), HType.F64),
            ScaledCall.IntegerByScaled => (OfBits(SystemCall("_IntCurrDiv", a, b), ScaledType(CurrencyName)), ScaledType(CurrencyName)),
            _ => (OfBits(new Binary(BinaryOp.Div, a, b), ScaledType(CompName)), (HType)ScaledType(CompName)),
        };
        return Coerce(value, type, result, binary);
    }

    /// <summary>The power of 10 an operand's Int64 is of in a scaled call (ScaledBits): 4 for a Currency's ten-thousandths, 0 for a Comp's or an integer's units.</summary>
    static int ScaleOf(RealOperand operand) => operand is RealOperand.Comp or RealOperand.Integer ? 0 : 4;

    /// <summary>
    /// An operand of a scaled call (ScaledCallValue) as an Int64 of its scale (ScaleOf): an integer as it is, a Comp value's
    /// units, the ten-thousandths of a Currency or a Scaled value and of a currency literal or a Comp constant, a constant's
    /// as the conversion at run time rounds them, a literal's from its exact decimal value (ScaledConstant).
    /// </summary>
    Expr ScaledBits(ExpressionSyntax operand, RealOperand kind)
    {
        var type = Lower(TypeOf(operand), operand);
        if (kind == RealOperand.Integer) return Coerce(LowerExpression(operand), type, HType.I64, operand);
        var scaled = ScaledType(ScaleOf(kind) == 4 ? CurrencyName : CompName);
        if (compilation.GetConstantValue(operand) is { } constant && ScaledConstant(constant, scaled, operand) is { } fixedValue)
            return BitsOf(fixedValue, scaled);
        return BitsOf(Coerce(LowerExpression(operand), type, scaled, operand), scaled);
    }

    /// <summary>-C of a Currency.</summary>
    Expr CurrencyNegated(Expr value, HType type) => OfBits(new H.Unary(UnaryOp.Neg, BitsOf(value, type)), type);

    /// <summary>A comparison where an operand is a Currency or a Comp; null where neither is.</summary>
    Expr? ScaledComparison(BinaryOp kind, BinaryExpressionSyntax binary, HType leftType, HType rightType)
    {
        if (!IsScaled(leftType) && !IsScaled(rightType)) return null;
        var scaled = IsScaled(leftType) ? leftType : rightType;
        var other = IsScaled(leftType) ? rightType : leftType;
        if (other == scaled || other.IsInteger && other != HType.Bool && other != HType.Char)
            return new Binary(kind, BitsOf(Coerce(LowerExpression(binary.Left), leftType, scaled, binary.Left), scaled),
                BitsOf(Coerce(LowerExpression(binary.Right), rightType, scaled, binary.Right), scaled));
        return new Binary(kind, Coerce(LowerExpression(binary.Left), leftType, HType.F64, binary.Left),
            Coerce(LowerExpression(binary.Right), rightType, HType.F64, binary.Right));
    }

    /// <summary>Trunc, Round, Abs and Sqr of a Currency or a Comp, exact; null for the others.</summary>
    Expr? ScaledIntrinsic(Intrinsic intrinsic, ExpressionSyntax argument, HType argumentType, TypeSymbol? resultType, SyntaxNode call)
    {
        if (!IsScaled(argumentType)) return null;
        switch (intrinsic)
        {
            case Intrinsic.Trunc:
                return IsCurrency(argumentType)
                    ? new Binary(BinaryOp.Div, BitsOf(LowerExpression(argument), argumentType), new Const(10000L, HType.I64))
                    : BitsOf(LowerExpression(argument), argumentType);
            case Intrinsic.Round:
                return IsCurrency(argumentType)
                    ? SystemCall("_CurrRound", BitsOf(LowerExpression(argument), argumentType))
                    : BitsOf(LowerExpression(argument), argumentType);
            case Intrinsic.Abs or Intrinsic.Sqr when IsCurrency(Lower(resultType, call)):
            {
                var kept = Temporary("bits", HType.I64);
                Expr bits = new LocalRef(kept);
                Expr result = intrinsic == Intrinsic.Sqr
                    ? SystemCall("_CurrMul", bits, bits)
                    : new Conditional(new Binary(BinaryOp.Lt, bits, new Const(0L, HType.I64)), new H.Unary(UnaryOp.Neg, bits), bits);
                return OfBits(new Sequence([new Assign(new LocalRef(kept), BitsOf(LowerExpression(argument), argumentType))], result), argumentType);
            }
            default:
                return null;
        }
    }
}
