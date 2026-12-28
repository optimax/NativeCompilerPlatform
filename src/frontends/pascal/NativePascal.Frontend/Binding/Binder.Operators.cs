// Operators on values that are not constants (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"): each
// operator's result type by Delphi's rules, E2010 where its operands are of incompatible types and E2015 where it does
// not take them. Integer operations take dcc64 37.0's types (IntegerOperation, IntegerUnary; TO-DO-PAS "Native Pascal:
// The Types of Integer Operations as dcc64's"); real arithmetic and / give Extended; + joins
// strings and characters into a string, and a PChar or an array of characters beside one is compared and joined as a
// string; sets combine; a PChar or a typed pointer under {$POINTERMATH ON} moves by an
// integer; Variant takes every operator; a record's class operators (Add, Equal, LogicalNot…) are chosen as overloads are.
// Where an operand's type is not known (a type parameter's), nothing is reported.
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>A binary operator's operands as bound, which its E2010 names as values (Binder.Incompatible, Binder.OperandName).</summary>
internal readonly record struct Operands(BinaryExpressionSyntax Binary, ExpressionInfo Left, ExpressionInfo Right);

internal sealed partial class Binder
{
    /// <summary>A binary operator's class operator names, Delphi's: and, or and xor have a logical and a bitwise one.</summary>
    static string[] OperatorNames(SyntaxKind kind) => kind switch
    {
        SyntaxKind.PlusToken => ["Add"],
        SyntaxKind.MinusToken => ["Subtract"],
        SyntaxKind.AsteriskToken => ["Multiply"],
        SyntaxKind.SlashToken => ["Divide"],
        SyntaxKind.DivKeyword => ["IntDivide"],
        SyntaxKind.ModKeyword => ["Modulus"],
        SyntaxKind.ShlKeyword => ["LeftShift"],
        SyntaxKind.ShrKeyword => ["RightShift"],
        SyntaxKind.AndKeyword => ["LogicalAnd", "BitwiseAnd"],
        SyntaxKind.OrKeyword => ["LogicalOr", "BitwiseOr"],
        SyntaxKind.XorKeyword => ["LogicalXor", "BitwiseXor"],
        SyntaxKind.EqualsToken => ["Equal"],
        SyntaxKind.LessThanGreaterThanToken => ["NotEqual"],
        SyntaxKind.LessThanToken => ["LessThan"],
        SyntaxKind.GreaterThanToken => ["GreaterThan"],
        SyntaxKind.LessThanEqualsToken => ["LessThanOrEqual"],
        SyntaxKind.GreaterThanEqualsToken => ["GreaterThanOrEqual"],
        SyntaxKind.InKeyword => ["In"],
        _ => [],
    };

    static bool IsComparison(SyntaxKind kind) => kind is SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken or SyntaxKind.LessThanToken
        or SyntaxKind.GreaterThanToken or SyntaxKind.LessThanEqualsToken or SyntaxKind.GreaterThanEqualsToken;

    static bool IsUnknownType(TypeSymbol? type) => type is null || type.TypeKind is TypeKind.TypeParameter or TypeKind.Error;

    /// <summary>
    /// Whether dcc64 37.0 refuses a comparison of a value of the generic body's own type parameter (IsOwnTypeParameter), E2015
    /// (TO-DO-PAS "Native Pascal: Values Given to a Type Parameter in a Generic Body, as dcc64", its probes): any comparison
    /// but = and &lt;&gt; of two of its values, and of one of the class constraint, a class's or interfaces'
    /// (IsReferenceConstrained) with nil (L = nil of an unconstrained, a record's or a constructor's T, L = 0, L = O, L &lt;
    /// L2). Not beside a value whose type npas does not know (another type parameter's, an open generic type's).
    /// </summary>
    bool TypeParameterComparisonRefused(SyntaxKind kind, TypeSymbol? left, TypeSymbol? right)
    {
        var parameter = IsOwnTypeParameter(left) ? left! : IsOwnTypeParameter(right) ? right! : null;
        var other = ReferenceEquals(parameter, left) ? right : left;
        if (parameter is null || other is null) return false;
        bool equality = kind is SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken;
        if (ReferenceEquals(other, parameter)) return !equality;
        if (TypeRelations.Root(other).TypeKind == TypeKind.Nil) return !(equality && IsReferenceConstrained(parameter));
        return !IsOpenType(other);
    }

    /// <summary>
    /// An integer operand as dcc64 37.0 takes it in an operation (TO-DO-PAS "Native Pascal: The Types of Integer Operations
    /// as dcc64's"): its type (a subrange's the integer type of its size and sign, Conversions.IntegerSizeAndSign; another's
    /// its root; an untyped constant's Integer, Cardinal, Int64 or UInt64 by its value), that type's size and sign, whether
    /// dcc64 takes it as unsigned (an unsigned type's value; an Integer of values from 0: a subrange's, SizeOf's, an untyped
    /// constant's from 0, an operation's that ExpressionInfo.TakenUnsigned marks, a constant declared as + of an unsigned
    /// operand, PascalCompilation.IsTakenUnsignedConstant), and an untyped constant's value.
    /// </summary>
    readonly record struct IntegerOperand(TypeSymbol Type, int Size, bool Signed, bool Unsigned, decimal? Constant)
    {
        public bool IsCardinal => Size == 4 && !Signed;
        public bool IsWide => Size == 8;
        public bool IsUInt64 => Size == 8 && !Signed;
        /// <summary>An Int64 operation dcc64 computes unsigned (PascalCompilation.IsComputedUnsigned), which an operation on it is again.</summary>
        public bool ComputedUnsigned { get; init; }
    }

    /// <summary>An integer operand's type as dcc64 takes it (IntegerOperand), of its syntax, what the binder knows of it and its type.</summary>
    IntegerOperand IntegerOperandOf(ExpressionSyntax syntax, ExpressionInfo info, TypeSymbol type)
    {
        if (info.Value is long or ulong && compilation.IsUntypedConstant(syntax))
        {
            decimal value = info.Value is ulong big ? big : (long)info.Value;
            return OperandOfType(LiteralIntegerType(value), value >= 0, value);
        }
        if (type.TypeKind == TypeKind.Subrange)
        {
            var (size, signed) = Conversions.IntegerSizeAndSign(type);
            return OperandOfType(IntegerTypeOf(size, signed), type.Low is { } low && low >= 0, null);
        }
        var operand = OperandOfType(TypeRelations.Root(type), info.TakenUnsigned
            || info.IsConstant && (compilation.IsSizeOfConstant(syntax) || compilation.IsTakenUnsignedConstant(syntax)), null);
        return operand.IsWide && operand.Signed && compilation.IsComputedUnsignedConstant(syntax) ? operand with { ComputedUnsigned = true } : operand;
    }

    /// <summary>An operand of an integer type: taken as unsigned where the type is, or where its values are all 0 or more and it is an Integer or a constant.</summary>
    static IntegerOperand OperandOfType(TypeSymbol type, bool fromZero, decimal? constant)
    {
        int size = TypeLayout.Of(type).Size ?? 4;
        bool signed = type.Low is not { } low || low < 0;
        return new IntegerOperand(type, size, signed, !signed || fromZero && (size == 4 || constant is not null), constant);
    }

    /// <summary>The built-in integer type of a size and sign.</summary>
    TypeSymbol IntegerTypeOf(int size, bool signed) => IntegerTypes[2 * (size switch { 1 => 0, 2 => 1, 4 => 2, _ => 3 }) + (signed ? 0 : 1)];

    /// <summary>
    /// An untyped constant beside a partner in and, or or xor, as dcc64 37.0 takes it: of its partner's type where that
    /// holds it (B and 2 a Byte), else of the least of ShortInt, Byte, SmallInt, Word, Integer, Cardinal, Int64 and UInt64
    /// that holds it (B and 300 a SmallInt, B and 40000 a Word, S and 3000000000 a Cardinal); another operand as it is.
    /// </summary>
    IntegerOperand MaskOperand(IntegerOperand operand, IntegerOperand partner)
    {
        if (operand.Constant is not { } value || partner.Constant is not null) return operand;
        bool holds = partner.Type.Low is { } least && partner.Type.High is { } greatest && least <= value && value <= greatest;
        var type = holds ? partner.Type : SmallestIntegerType(value, value);
        return OperandOfType(type, value >= 0, value);
    }

    /// <summary>
    /// An integer operation's type as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: The Types of Integer Operations as
    /// dcc64's"), learnt from its probes, of its operands as it takes them (IntegerOperandOf): + - * div mod an Integer;
    /// beside a Cardinal a Cardinal where the other operand is unsigned ((W + 1) + C, C - W), else an Int64; beside an
    /// 8-byte operand an Int64, a UInt64 where one is a UInt64 and both are unsigned (B + U); and, or and xor of the
    /// operands an untyped constant takes its type beside (MaskOperand) the least of ShortInt, Byte, SmallInt, Word and
    /// Integer that holds both; beside a Cardinal a Cardinal for and and where the other operand is unsigned, else an
    /// Int64 (C and I a Cardinal, C or I an Int64); beside an 8-byte operand an Int64, a UInt64 where one is a UInt64, for
    /// and or where both are unsigned (U and S); shl and shr the left operand's, an Integer for one narrower than a
    /// Cardinal. An Integer of unsigned operands, but of -, is taken as unsigned (TakenUnsigned), as dcc64 takes W + 1.
    /// Computed unsigned (PascalCompilation.IsComputedUnsigned; TO-DO-PAS "Native Pascal: A UInt64 Beside a Signed Operand as
    /// dcc64", "Native Pascal: An Unsigned Integer Operation Widened, Divided and Compared as dcc64"), as dcc64 computes them:
    /// + - * div mod of a UInt64 beside a signed operand, an Int64, with dcc64's W1073, or and xor of them without it, and
    /// of such an Int64 again, beside a UInt64 too without W1073 ((S + U) + U2, U + K of K = High(UInt64) + Int64(0); TO-DO-PAS
    /// "Native Pascal: UInt64(9223372036854775808) * Int64(-1) as Low(Int64) With W1073"); + * div mod of an Integer of two
    /// unsigned operands. Reported and marked at the binary expression <paramref name="at"/>; neither where it is null, as
    /// a constant's fold asks for its type (FoldArithmetic).
    /// An Int64 beside a Cardinal-sized operand is dcc64's W1024 (TO-DO-PAS "Native Pascal: Warnings W1024 and W1021"),
    /// at the right operand's last token, the line dcc64 gives.
    /// </summary>
    ExpressionInfo IntegerOperation(SyntaxKind kind, IntegerOperand a, IntegerOperand b, BinaryExpressionSyntax? at)
    {
        if (kind is SyntaxKind.ShlKeyword or SyntaxKind.ShrKeyword)
            return a.IsWide || a.IsCardinal ? OperationResult(a.Type, false) : OperationResult(Types.Integer, a.Unsigned);
        bool bitwise = kind is SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword;
        if (bitwise)
        {
            var masked = MaskOperand(a, b);
            b = MaskOperand(b, a);
            a = masked;
        }
        bool unsigned = bitwise && kind == SyntaxKind.AndKeyword || a.Unsigned && b.Unsigned;
        if (a.IsWide || b.IsWide)
        {
            var wide = (a.IsUInt64 || b.IsUInt64) && unsigned ? Types.UInt64 : Types.Int64;
            if (wide == Types.Int64 && at is not null)
            {
                bool besideSigned = a.IsUInt64 && !b.Unsigned || b.IsUInt64 && !a.Unsigned;
                if (besideSigned && !bitwise && !a.ComputedUnsigned && !b.ComputedUnsigned) Report(at, BindingErrors.SignedBesideUInt64);
                if (besideSigned || a.ComputedUnsigned || b.ComputedUnsigned) compilation.MarkComputedUnsigned(at);
            }
            return OperationResult(wide, false);
        }
        if (a.IsCardinal || b.IsCardinal)
        {
            if (!unsigned && at is not null) Report(at.Right.LastToken()!, BindingErrors.CombiningSignedAndUnsigned);
            return OperationResult(unsigned ? Types.Cardinal : Types.Int64, false);
        }
        if (bitwise)
        {
            var common = SmallestIntegerType(Math.Min(a.Type.Low ?? 0, b.Type.Low ?? 0), Math.Max(a.Type.High ?? 0, b.Type.High ?? 0));
            return OperationResult(common, a.Unsigned && b.Unsigned);
        }
        bool taken = kind != SyntaxKind.MinusToken && a.Unsigned && b.Unsigned;
        if (taken && at is not null) compilation.MarkComputedUnsigned(at);
        return OperationResult(Types.Integer, taken);
    }

    /// <summary>An integer operation's result of a type, an Integer taken as unsigned where it is one of unsigned operands.</summary>
    ExpressionInfo OperationResult(TypeSymbol type, bool unsigned) => ExpressionInfo.OfValue(type) with { TakenUnsigned = unsigned && type == Types.Integer };

    /// <summary>
    /// A class operator of a record for an operator, chosen among the operand types' as an overload is, of a unary operator or
    /// beside a value of a generic body's type (RecordOperator chooses the others); an operand converted by a record's class
    /// operator Implicit after the conversions of the language (Self + X of a TBox&lt;T&gt;'s Add(const A, B: TBox&lt;T&gt;) through
    /// its Implicit(const X: T), as dcc64 37.0 calls it in the generic body: TO-DO-PAS "Native Pascal: An Operand Converted
    /// by a Class Operator Implicit, as dcc64"); null where neither declares one that applies.
    /// </summary>
    RoutineSymbol? FindOperator(string[] names, params TypeSymbol[] operands)
    {
        RoutineSymbol? best = null;
        long bestCost = long.MaxValue;
        foreach (var operand in operands)
        {
            if (TypeRelations.Root(operand) is not { TypeKind: TypeKind.Record } record) continue;
            foreach (var name in names)
            {
                if (Members.Find(record, name) is not { } found) continue;
                foreach (var symbol in found)
                {
                    if (symbol is not RoutineSymbol { RoutineKind: RoutineKind.Operator } candidate || candidate.Parameters.Count != operands.Length) continue;
                    long cost = 0;
                    for (int i = 0; i < operands.Length && cost != long.MaxValue; i++)
                    {
                        if (candidate.Parameters[i].Type is not { } parameterType) continue;
                        var conversion = Conversions.Classify(parameterType, operands[i]);
                        if (conversion.IsImplicit) cost += conversion.Cost;
                        else if (Conversions.Operator(operands[i], parameterType, typecast: false) is { } implicitOperator)
                            cost += 60 + Conversions.OperatorSideCost(implicitOperator, operands[i], parameterType);
                        else cost = long.MaxValue;
                    }
                    if (cost < bestCost)
                    {
                        best = candidate;
                        bestCost = cost;
                    }
                }
            }
        }
        return best;
    }

    /// <summary>
    /// The class operator of a binary operator beside a record's value, as dcc64 37.0 chooses it (TO-DO-PAS "Native Pascal:
    /// An Operand Converted by a Class Operator Implicit, as dcc64", its probes): of the operators of the operator's names
    /// that each operand's record declares, those whose parameters take the operands as a call's parameters take its
    /// arguments, an operand converted by a record's class operator Implicit among them (ArgumentCost: D + 'w', 'w' + D,
    /// D + S and D + F('f') of Add(const A, B: TDuo) and Implicit(const S: string): TDuo, D - T through TDuo's Implicit
    /// from T's record or T's own to TDuo, D + 'w' of Add(const A: TDuo; const B: TTrio) through TTrio's from a string),
    /// ranked as overloads are (BeatsBeside: a conversion of the language's before one by an operator, D + 5 of
    /// Add(const A: TDuo; B: Double) before Add(const A, B: TDuo) through Implicit(I: Integer); of two records that each
    /// take an operand by an operator, the one that converts to the other, OperatorOrder). Where none ranks before the
    /// others, E2251 naming the operator with its related methods' lines (D + 'w' of Add(TDuo, TDuo) and Add(TDuo, TTrio),
    /// each record taking a string), the first of them then the operator's. Null where none takes the operands: no
    /// operator of another record, nor the language's own operator of a type a record converts to (S + R of a string S
    /// and a record R with an Implicit to string, the Language Reference's section 16). In a generic body, beside a value
    /// of a type the binder cannot know (IsOpenType), FindOperator's choice, which a call's ranking does not make there.
    /// </summary>
    RoutineSymbol? RecordOperator(BinaryExpressionSyntax binary, SyntaxKind kind, ExpressionInfo left, ExpressionInfo right, TypeSymbol leftType, TypeSymbol rightType)
    {
        if (IsOpenType(leftType) || IsOpenType(rightType)) return FindOperator(OperatorNames(kind), leftType, rightType);
        var candidates = new List<RoutineSymbol>();
        foreach (var operand in (TypeSymbol[])[leftType, rightType])
        {
            if (TypeRelations.Root(operand) is not { TypeKind: TypeKind.Record } record) continue;
            foreach (var name in OperatorNames(kind))
                foreach (var symbol in Members.Find(record, name) ?? [])
                    if (symbol is RoutineSymbol { RoutineKind: RoutineKind.Operator, Parameters.Count: 2 } candidate && !candidates.Contains(candidate))
                        candidates.Add(candidate);
        }
        var arguments = new List<Argument> { new(binary.Left, left, null), new(binary.Right, right, null) };
        var applicable = new List<(RoutineSymbol Routine, long[] Costs)>();
        foreach (var candidate in candidates)
        {
            var costs = new long[2];
            for (int i = 0; i < 2; i++)
                costs[i] = candidate.Parameters[i].Type is null ? -1 : ArgumentCost(candidate.Parameters[i], arguments[i], out _, candidates.Count > 1);
            if (costs[0] >= 0 && costs[1] >= 0) applicable.Add((candidate, costs));
        }
        if (applicable.Count == 0) return null;
        var undominated = applicable.Where(candidate => !applicable.Exists(other => other.Routine != candidate.Routine && BeatsBeside(other, candidate, arguments))).ToList();
        if (undominated.Count > 1)
        {
            relatedMethods = [.. undominated.Select(candidate => RelatedMethodLine(candidate.Routine)).OfType<NativePascal.Aster.AsterDiagnostic>()];
            var shown = "operator " + undominated[0].Routine.Name;
            Report(binary.OperatorToken, (s, t) => BindingErrors.AmbiguousOverload(s, t, shown));
            relatedMethods = null;
        }
        // The operands' warnings as a call's arguments' (W1057, W1058, W1012), as dcc64 37.0 warns of D - A of an AnsiString
        // A given to Subtract(const A: TDuo; const B: string).
        ArgumentRanges(undominated[0].Routine, arguments);
        return undominated[0].Routine;
    }

    /// <summary>
    /// A record's value beside a long string (a string, a byte string or a WideString, a string constant too) that the
    /// record's class operator Implicit converts to text, where no operator of the record takes the two (RecordOperator), as
    /// dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Long String Joined With a Record That Converts to Text by Implicit,
    /// as dcc64", its probes): the record converted to the string's kind, a string, an AnsiString beside any byte string
    /// (U + R of a UTF8String U the UTF8String and an AnsiString joined as a string) or a WideString, by the operator an
    /// assignment to that type takes (S + R5 of operators to WideString and to string the string's, W + R5 the WideString's),
    /// warned of as such an assignment (S + RA W1057 'AnsiString' to 'string', A + R W1058 'string' to 'AnsiString', A + R1
    /// of a TA1251 W1057 to 'string' and W1058 to 'AnsiString') and recorded for the lowering (PascalCompilation.GetRecordText);
    /// the two then a string's operands for the rules after it (JoinedStringType, WarnJoined: S + R, R + S, A + R an
    /// AnsiString, S = R, A &lt; R; S - R, S * R and S shl R E2015). The operands: the record's an operand of the type it
    /// converts to, the other as it was; a generic record's own value in its body too (S + Self of a TBox&lt;T&gt;'s Implicit
    /// to string). Null beside anything else (R + 'x', SS + R, C + R, V + R, R + R2: E2015) and where the record converts
    /// to no text (S + RD of an operator to Double: E2010).
    /// </summary>
    (ExpressionInfo Left, TypeSymbol LeftType, ExpressionInfo Right, TypeSymbol RightType)? RecordAsText(BinaryExpressionSyntax binary,
        ExpressionInfo left, ExpressionInfo right, TypeSymbol leftType, TypeSymbol rightType)
    {
        bool recordLeft = TypeRelations.Root(leftType).TypeKind == TypeKind.Record;
        var record = recordLeft ? leftType : rightType;
        var other = recordLeft ? rightType : leftType;
        var operand = recordLeft ? binary.Left : binary.Right;
        var text = TypeRelations.Root(other);
        if (TypeRelations.Root(record).TypeKind != TypeKind.Record || !IsLongString(text)) return null;
        var target = IsWideString(text) ? text : TypeRelations.IsByteString(text) ? SystemType("AnsiString") : Types.String;
        if (Conversions.Operator(record, target, typecast: false) is not { ReturnType: { } converted }) return null;
        WarnStringArgument(operand, target, ExpressionInfo.OfValue(converted));
        compilation.RecordText(operand, target);
        var value = ExpressionInfo.OfValue(target);
        if (recordLeft) return (value, target, right, rightType);
        return (left, leftType, value, target);
    }

    /// <summary>
    /// The type + gives two strings or characters (a character pointer or an array of characters beside one is
    /// CharsJoinType's, and short strings, AnsiChars and character constants ShortJoined's first), as dcc64 37.0 types it,
    /// as its probes of each string and character type beside each, variables and constants, show (TO-DO-PAS "Native
    /// Pascal: Byte String Joins Typed as dcc64 Types Them", "Native Pascal: The Types of RawByteString's and WideString's
    /// Joins", "Native Pascal: WideString Joins Typed WideString as dcc64 Types Them"): a WideString beside a string or a
    /// Char that is no constant a string, beside any other a WideString (W + A, W + SS, W + AC, W + 'x'); other UTF-16 text
    /// that is no constant beside any a string; two byte strings the left one's type where either is a RawByteString or
    /// both are of one code page (A52 + A a TA1252, A + A52 an AnsiString, R + A a RawByteString, A + R an AnsiString), a
    /// string where their code pages differ, beside a constant the other's (A51 + 'x', AnsiString('xy') + A51 a TA1251,
    /// but RawByteString('xy') + A51 a RawByteString); a byte string beside a short string or an AnsiChar, where it is a
    /// RawByteString or of the ANSI code page, its own type where it is the left operand and an AnsiString where it is the
    /// right one (A52 + SS a TA1252, SS + A52 an AnsiString), else a string (A51 + SS, AC + U); a string for any other
    /// (AC + 'x'). The lowering converts the operands to it, a RawByteString's bytes taken as they are.
    /// </summary>
    TypeSymbol JoinedStringType(TypeSymbol leftType, TypeSymbol rightType, ExpressionInfo left, ExpressionInfo right)
    {
        static bool Utf16(TypeSymbol type) =>
            TypeRelations.Root(type) is { TypeKind: TypeKind.Char, Size: not 1 } or { TypeKind: TypeKind.String, MaxLength: null } && !TypeRelations.IsByteString(type);
        bool leftWide = IsWideString(leftType), rightWide = IsWideString(rightType);
        if (leftWide || rightWide)
        {
            bool text = leftWide ? !rightWide && Utf16(rightType) && !right.IsConstant : Utf16(leftType) && !left.IsConstant;
            return text ? Types.String : leftWide ? leftType : rightType;
        }
        if (Utf16(leftType) && !left.IsConstant || Utf16(rightType) && !right.IsConstant) return Types.String;
        bool leftBytes = TypeRelations.IsByteString(leftType), rightBytes = TypeRelations.IsByteString(rightType);
        if (leftBytes && rightBytes)
        {
            if (left.IsConstant != right.IsConstant && !(left.IsConstant && IsRawByteString(leftType))) return left.IsConstant ? rightType : leftType;
            return IsRawByteString(leftType) || IsRawByteString(rightType) || JoinCodePage(leftType) == JoinCodePage(rightType) ? leftType : Types.String;
        }
        if (leftBytes) return right.IsConstant || IsRawByteString(leftType) || JoinCodePage(leftType) == AnsiCodePage.Number ? leftType : Types.String;
        if (rightBytes)
            return left.IsConstant ? rightType
                : IsRawByteString(rightType) || JoinCodePage(rightType) == AnsiCodePage.Number ? SystemType("AnsiString") : Types.String;
        return Types.String;
    }

    /// <summary>A WideString, or a type declared as one.</summary>
    static bool IsWideString(TypeSymbol type) =>
        TypeRelations.Root(type) is { TypeKind: TypeKind.String, MaxLength: null } root && root.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase);

    /// <summary>A RawByteString, or a type declared as one: a byte string of no code page of its own ($FFFF).</summary>
    static bool IsRawByteString(TypeSymbol type) => TypeRelations.IsByteString(type) && TypeRelations.CodePageOf(type) == 0xFFFF;

    /// <summary>A byte string type's code page, an AnsiString's the ANSI code page's number.</summary>
    static int JoinCodePage(TypeSymbol type) => TypeRelations.CodePageOf(type) is 0 ? AnsiCodePage.Number : TypeRelations.CodePageOf(type);

    /// <summary>
    /// The type + gives a character pointer or an array of characters beside a string or a character (TypeChars), as dcc64
    /// 37.0 types it (TO-DO-PAS "Native Pascal: Strings Compared With PChars and Character Arrays", "Native Pascal: The Types
    /// of RawByteString's and WideString's Joins", their probes): beside a WideString a WideString, a PChar's a string;
    /// beside a byte string that is a RawByteString or of the ANSI code page, a PAnsiChar's and an array's, its own type
    /// where it is the left operand (<paramref name="otherLeft"/>: A52 + PA a TA1252, R + AA a RawByteString), an AnsiString
    /// where it is the right one (PA + A52, AA + R, CA + A, an array of Char converted to an AnsiString first), a string
    /// beside one of another code page and a PChar's; a PAnsiChar's and an array of AnsiChar's beside a short string or a
    /// character an AnsiString (PA + SS, PA + 'x', A1 + C), an open array of AnsiChar's too (OA + SS, OA + 'x',
    /// TypeRelations.TextArrayElement); a string otherwise.
    /// </summary>
    TypeSymbol CharsJoinType(TypeSymbol chars, TypeSymbol other, bool otherLeft)
    {
        var element = (TypeRelations.CharPointerElement(chars) ?? TypeRelations.TextArrayElement(chars))!;
        bool pchar = element.Size != 1 && TypeRelations.CharPointerElement(chars) is not null;
        if (IsWideString(other)) return pchar ? Types.String : other;
        if (TypeRelations.IsByteString(other))
        {
            if (pchar || !IsRawByteString(other) && JoinCodePage(other) != AnsiCodePage.Number) return Types.String;
            return otherLeft ? other : SystemType("AnsiString");
        }
        bool shortOrChar = TypeRelations.IsShortString(other) || TypeRelations.Root(other).TypeKind == TypeKind.Char;
        return element.Size == 1 && shortOrChar ? SystemType("AnsiString") : Types.String;
    }

    /// <summary>
    /// Whether + joins an array of AnsiChar whose index does not start at 0 and a PAnsiChar, either first, which dcc64 37.0
    /// types an AnsiString (A1 + PA, PA + A1), its bytes and the pointer's joined; a zero-based array beside a pointer it
    /// refuses (E2015).
    /// </summary>
    static bool AnsiArrayBesidePAnsiChar(TypeSymbol leftType, TypeSymbol rightType)
    {
        static bool Array(TypeSymbol type) => TypeRelations.CharArrayElement(type) is { Size: 1 } && TypeRelations.ZeroBasedCharElement(type) is null;
        static bool Pointer(TypeSymbol type) => TypeRelations.CharPointerElement(type) is { Size: 1 };
        return Array(leftType) && Pointer(rightType) || Pointer(leftType) && Array(rightType);
    }

    /// <summary>
    /// An operand of + or Concat as JoinedType takes it: its value, its type, and the characters it may hold where dcc64
    /// 37.0 joins it as a short string's operand (ShortHeld).
    /// </summary>
    readonly record struct JoinOperand(ExpressionInfo Info, TypeSymbol Type, long? Held);

    /// <summary>An operand of + or Concat, of its syntax where it has one (a short join's characters: shortJoins).</summary>
    JoinOperand JoinOperandOf(ExpressionSyntax? syntax, ExpressionInfo info, TypeSymbol type) => new(info, type, ShortHeld(syntax, type));

    /// <summary>
    /// The characters an operand of + or Concat may hold where dcc64 37.0 joins it as a short string's (ShortJoined): an
    /// array of AnsiChar its count, a short join its own (shortJoins), a short string its greatest length (a ShortString
    /// 255), an AnsiChar, a constant too (#200), 1; null for any other.
    /// </summary>
    long? ShortHeld(ExpressionSyntax? syntax, TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (TypeRelations.CharArrayElement(root) is { Size: 1 } && root.IndexTypes[0] is { Low: { } low, High: { } high }) return (long)(high - low) + 1;
        if (syntax is not null && shortJoins.TryGetValue(WithoutParentheses(syntax), out var held)) return held;
        if (root is { TypeKind: TypeKind.String, MaxLength: { } length }) return length;
        return root is { TypeKind: TypeKind.Char, Size: 1 } ? 1 : null;
    }

    /// <summary>
    /// The characters + or Concat of two operands joins as a short string may hold, as dcc64 37.0 joins them (TO-DO-PAS
    /// "Native Pascal: An Array of AnsiChar Joined as a Short String", its probes): of two operands ShortHeld counts (S5 +
    /// AA, AC + AC, AA + A1, S5 + S5, a join again) their sum; of one and a character constant, but a UTF-16 one beside an
    /// AnsiChar (AC + 'x', a string), its count and 1 (S5 + 'x', AA + #300); of a short string or a short join and a string
    /// constant, its count and the constant's length (S5 + 'xy', (AC + AC) + 'xy'), beside an array or an AnsiChar none (AA
    /// + 'xy', a string); null for any other operands. JoinedType makes it a ShortString where it is 254 or fewer, an
    /// AnsiString beyond (S250 + S4 a short string, S250 + S5 and SS + 'x' AnsiStrings).
    /// </summary>
    static long? ShortJoined(JoinOperand left, JoinOperand right)
    {
        if (left.Held is { } leftHeld && right.Held is { } rightHeld) return leftHeld + rightHeld;
        if ((left.Held is null) == (right.Held is null)) return null;
        var (counted, other) = left.Held is not null ? (left, right) : (right, left);
        if (!other.Info.IsConstant) return null;
        var root = TypeRelations.Root(counted.Type);
        var otherRoot = TypeRelations.Root(other.Type);
        if (other.Info.Value is char && otherRoot.TypeKind == TypeKind.Char)
            return root.TypeKind == TypeKind.Char && otherRoot.Size != 1 ? null : counted.Held + 1;
        bool wideText = otherRoot is { TypeKind: TypeKind.String, MaxLength: null } && !TypeRelations.IsByteString(otherRoot);
        return other.Info.Value is string text && wideText && root.TypeKind == TypeKind.String ? counted.Held + text.Length : null;
    }

    /// <summary>
    /// The type + or Concat of two operands joins them into, as dcc64 37.0 types it, and the characters a short join holds
    /// (ShortJoined, CharsJoinType, JoinedStringType); null for operands it refuses or takes otherwise (a Variant, a
    /// pointer moved, an array of Char beside a short string or a character, two character pointers), which the
    /// operator's and Concat's checks report.
    /// </summary>
    (TypeSymbol Type, long? Held)? JoinedType(JoinOperand left, JoinOperand right)
    {
        if (ShortJoined(left, right) is { } held)
            return held > 254 ? (SystemType("AnsiString"), null) : (ShortJoinType(held), held);
        static TypeSymbol? CharsElement(TypeSymbol type) => TypeRelations.CharPointerElement(type) ?? TypeRelations.TextArrayElement(type);
        var leftElement = CharsElement(left.Type);
        var rightElement = CharsElement(right.Type);
        // An open array of AnsiChar beside another array of AnsiChar an AnsiString, as + joins them (OpenCharsBeside), in
        // Concat too (Concat(AA, AA2), Concat(AA, NA); TO-DO-PAS "Native Pascal: What Section 16, Item 6 Still Lists of Open
        // Arrays of Characters, as dcc64", its probes).
        bool openAnsi = leftElement is { Size: 1 } && rightElement is { Size: 1 }
            && (TypeRelations.OpenCharElement(left.Type) is not null || TypeRelations.OpenCharElement(right.Type) is not null)
            && TypeRelations.TextArrayElement(left.Type) is not null && TypeRelations.TextArrayElement(right.Type) is not null;
        if (leftElement is not null && rightElement is not null)
            return AnsiArrayBesidePAnsiChar(left.Type, right.Type) || openAnsi ? (SystemType("AnsiString"), null) : null;
        if (leftElement is not null || rightElement is not null)
        {
            var (chars, other, element) = leftElement is not null ? (left.Type, right.Type, leftElement) : (right.Type, left.Type, rightElement!);
            if (!TypeRelations.IsTextual(other)) return null;
            bool shortOrChar = TypeRelations.IsShortString(other) || TypeRelations.Root(other).TypeKind == TypeKind.Char;
            if (TypeRelations.TextArrayElement(chars) is not null && element.Size != 1 && shortOrChar) return null;
            return (CharsJoinType(chars, other, otherLeft: leftElement is null), null);
        }
        if (!TypeRelations.IsTextual(left.Type) || !TypeRelations.IsTextual(right.Type)) return null;
        return (JoinedStringType(left.Type, right.Type, left.Info, right.Info), null);
    }

    /// <summary>
    /// The type of two constant strings or characters joined (FoldBinary, Concat), as dcc64 37.0 types it (TO-DO-PAS "Native
    /// Pascal: Byte String Joins Typed as dcc64 Types Them", its probes of constants): two AnsiChars or short strings an
    /// AnsiString (#200 + #200, KAC + KAC, K + K and K + #200 of K = TS5('ab'), where variables make a short string; TO-DO-PAS
    /// "Native Pascal: A Short Join Typed as an Anonymous string[N], as dcc64", its probes); any other two JoinedType's of two
    /// values of their types (KA + KA, KA + #200 and ShortString('x') + #200 an AnsiString, KA + 'x', K + 'xy' and
    /// UTF8String('x') + #200 a string, TA1251('x') + TA1251('y') a TA1251, WideString('x') + #200 a WideString), a string
    /// where it types none.
    /// </summary>
    TypeSymbol ConstantJoinType(TypeSymbol leftType, TypeSymbol rightType)
    {
        static bool ShortOrAnsiChar(TypeSymbol type) => TypeRelations.Root(type) is { TypeKind: TypeKind.Char, Size: 1 } || TypeRelations.IsShortString(type);
        if (ShortOrAnsiChar(leftType) && ShortOrAnsiChar(rightType)) return SystemType("AnsiString");
        var joined = JoinedType(new JoinOperand(ExpressionInfo.OfValue(leftType), leftType, ShortHeld(null, leftType)),
            new JoinOperand(ExpressionInfo.OfValue(rightType), rightType, ShortHeld(null, rightType)));
        return joined?.Type ?? Types.String;
    }

    /// <summary>JoinPage's page of a constant, which takes the other operand's.</summary>
    const int AnyPage = -1;

    /// <summary>
    /// How dcc64 37.0 joins an operand of + or Concat beside the other, as its probes of each text type beside each show
    /// (TO-DO-PAS "Native Pascal: W1057 for an Implicit String Cast"): as bytes of a code page, the ANSI code page's number
    /// for a short string, an AnsiChar, an array of AnsiChar, a PAnsiChar and an AnsiString, and for an array of Char beside
    /// a byte string and a Char that is no constant beside an array of AnsiChar or a PAnsiChar, which it converts to an
    /// AnsiString or a short string first; 0xFFFF for a RawByteString; AnyPage for a constant, but for a UTF-16 one beside
    /// an AnsiChar, and a UTF-16 string constant beside an array of AnsiChar or a PAnsiChar, which dcc64 joins as a string
    /// (AC + 'c', AC + #300, AA + 'xy', P + 'xy'; AC + #200 and AA + 'c' bytes); a join by its type (JoinedType: a short
    /// join's the ANSI code page's). Null for UTF-16 text (a string, a WideString, a Char, a PChar, an array of Char beside
    /// other text) and any other value.
    /// </summary>
    static int? JoinPage(ExpressionInfo info, TypeSymbol type, TypeSymbol otherType)
    {
        var root = TypeRelations.Root(type);
        var other = TypeRelations.Root(otherType);
        bool besideAnsiChars = (TypeRelations.TextArrayElement(other) ?? TypeRelations.CharPointerElement(other)) is { Size: 1 };
        if (info.IsConstant)
        {
            bool wideChar = root is { TypeKind: TypeKind.Char, Size: not 1 };
            bool wideText = root is { TypeKind: TypeKind.String, MaxLength: null } && !TypeRelations.IsByteString(root);
            bool besideAnsiChar = other is { TypeKind: TypeKind.Char, Size: 1 };
            return wideChar && besideAnsiChar || wideText && (besideAnsiChar || besideAnsiChars) ? null : AnyPage;
        }
        if (TypeRelations.IsByteString(root))
            return TypeRelations.CodePageOf(type) is 0 ? AnsiCodePage.Number : TypeRelations.CodePageOf(type);
        bool ansiChars = (TypeRelations.TextArrayElement(root) ?? TypeRelations.CharPointerElement(root)) is { Size: 1 };
        if (TypeRelations.IsShortString(root) || root is { TypeKind: TypeKind.Char, Size: 1 } || ansiChars) return AnsiCodePage.Number;
        if (TypeRelations.TextArrayElement(root) is not null && TypeRelations.IsByteString(other)) return AnsiCodePage.Number;
        if (root.TypeKind == TypeKind.Char && besideAnsiChars) return AnsiCodePage.Number;
        return null;
    }

    /// <summary>
    /// The code page dcc64 37.0 joins two operands' bytes in (JoinPage): a constant's and a RawByteString's the other's, two
    /// others' where they are one; null where either is UTF-16 text or they are of two code pages, which it joins as a string.
    /// </summary>
    static int? JoinedPage(int? page, int? otherPage)
    {
        if (page is null || otherPage is null) return null;
        if (page is AnyPage or 0xFFFF) return otherPage == AnyPage ? page : otherPage;
        if (otherPage is AnyPage or 0xFFFF) return page;
        return page == otherPage ? page : null;
    }

    /// <summary>
    /// The operands of + (or, as + would join them, of a comparison) that JoinedType types, as dcc64 37.0 warns of their
    /// conversions: an array of Char beside a byte string W1058 'Char' to 'AnsiString' first, which it converts so (A + CA);
    /// then, where the join is UTF-16 text (a string or a WideString), each operand's W1057 (WarnJoinedAsString). Nothing
    /// more of a join of bytes, a short string's or a byte string's.
    /// </summary>
    void WarnJoined(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right, TypeSymbol leftType, TypeSymbol rightType, TypeSymbol joinedType)
    {
        WarnCharArrayJoined(binary.Left, leftType, rightType);
        WarnCharArrayJoined(binary.Right, rightType, leftType);
        if (TypeRelations.Root(joinedType) is not { TypeKind: TypeKind.String, MaxLength: null } || TypeRelations.IsByteString(joinedType)) return;
        int? leftPage = JoinPage(left, leftType, rightType), rightPage = JoinPage(right, rightType, leftType);
        if (JoinedPage(leftPage, rightPage) is not null) return;
        WarnJoinedAsString(binary.Left, left, leftType, leftPage, right, rightType, rightPage);
        WarnJoinedAsString(binary.Right, right, rightType, rightPage, left, leftType, leftPage);
    }

    /// <summary>An array of Char beside a byte string in +: W1058 'Char' to 'AnsiString', the AnsiString dcc64 37.0 converts it to.</summary>
    void WarnCharArrayJoined(ExpressionSyntax operand, TypeSymbol type, TypeSymbol otherType)
    {
        if (TypeRelations.TextArrayElement(type) is { Size: not 1 } && TypeRelations.IsByteString(otherType))
            Report(operand, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "Char", "AnsiString"));
    }

    /// <summary>
    /// An operand of + or Concat that is joined as a string, of the code page JoinPage gives it beside the other, as dcc64
    /// 37.0 warns of its conversion (TO-DO-PAS "Native Pascal: W1057 for an AnsiString Joined With a UTF8String", its probes:
    /// A + U and U + A two, the left's first, A + U + A three, S + A one, A + W 'AnsiString' to 'WideString'; TO-DO-PAS
    /// "Native Pascal: W1057 for an Implicit String Cast", its probes of each text type beside each): W1057 where it is bytes
    /// that are no constant beside UTF-16 text that is no constant (a long string, a Char, a PChar), naming its type, an
    /// AnsiChar's and an array of AnsiChar's 'AnsiChar', and 'string' ('WideString' beside a WideString): S + SS 'ShortString',
    /// A + C 'AnsiString', S + AA 'AnsiChar', S + PA 'PAnsiChar'; where it is bytes of another code page than the other
    /// operand's, neither a RawByteString, to 'string', a byte string by its type's name, other bytes as the 'AnsiString'
    /// dcc64 converts them to first (A + U8; A51 + PA 'TA1251' and 'AnsiString'). Nothing beside a constant.
    /// </summary>
    void WarnJoinedAsString(ExpressionSyntax operand, ExpressionInfo info, TypeSymbol type, int? page,
        ExpressionInfo otherInfo, TypeSymbol otherType, int? otherPage)
    {
        if (info.IsConstant || otherInfo.IsConstant || page is null) return;
        var root = TypeRelations.Root(type);
        if (root is { TypeKind: TypeKind.String, MaxLength: null } && !TypeRelations.IsByteString(root)) return;
        string from, to;
        if (otherPage is null)
        {
            var other = TypeRelations.Root(otherType);
            bool text = other is { TypeKind: TypeKind.Char, Size: not 1 } || TypeRelations.CharPointerElement(other) is { Size: not 1 }
                || other is { TypeKind: TypeKind.String, MaxLength: null } && !TypeRelations.IsByteString(other);
            if (!text) return;
            bool wideString = other.TypeKind == TypeKind.String && other.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase);
            to = wideString ? "WideString" : "string";
            bool ansiChar = root.TypeKind == TypeKind.Char || TypeRelations.TextArrayElement(root) is not null;
            from = ansiChar ? "AnsiChar" : TypeRelations.MessageName(type);
        }
        else
        {
            if (page is 0xFFFF || otherPage is 0xFFFF or AnyPage || page == otherPage) return;
            to = "string";
            from = TypeRelations.IsByteString(root) ? TypeRelations.MessageName(type) : "AnsiString";
        }
        Report(operand, (s, t) => BindingErrors.ImplicitStringCast(s, t, from, to));
    }

    /// <summary>
    /// A comparison or + of a PChar, a PAnsiChar or an array of characters and a string, a character or a string constant,
    /// which dcc64 37.0 takes as strings (TO-DO-PAS "Native Pascal: Strings Compared With PChars and Character Arrays"): a
    /// comparison's Boolean; for +, the type CharsJoinType gives (an AnsiString for an array of AnsiChar and a Char, A1 + C,
    /// the Char converted to a short string with CastWarnedBeside's W1058; TO-DO-PAS "Native Pascal: W1058 Alone for a Char
    /// Joined With an Array of AnsiChar"), and an AnsiString for an array of AnsiChar whose index does not start at 0 beside
    /// a PAnsiChar (AnsiArrayBesidePAnsiChar); E2008 for an array of Char, or of more than 255 AnsiChars, beside a short
    /// string or a character, as dcc64's. An open array of characters is such an array from 0 (TypeRelations.TextArrayElement:
    /// A = S, S + A, AA + SS, A = C E2008), but its + beside a short string or an AnsiChar an AnsiString, never a short join,
    /// as dcc64 37.0 joins it (TO-DO-PAS "Native Pascal: An Open Array of Characters Beside a String or a Character, as
    /// dcc64", its probes: AA + SS, AA + AC).
    /// Null where neither side is such a pointer or array or both are, or the other side is no string or character (P =
    /// nil, P = Q), which the other rules take; and for + of a static array of AnsiChar and a short string or an AnsiChar,
    /// which dcc64 types as a short string (ShortJoin's).
    /// </summary>
    ExpressionInfo? TypeChars(SyntaxToken op, TypeSymbol leftType, TypeSymbol rightType)
    {
        static TypeSymbol? CharsElement(TypeSymbol type) => TypeRelations.CharPointerElement(type) ?? TypeRelations.TextArrayElement(type);
        var leftElement = CharsElement(leftType);
        var rightElement = CharsElement(rightType);
        if (leftElement is not null && rightElement is not null)
            return op.Kind == SyntaxKind.PlusToken && AnsiArrayBesidePAnsiChar(leftType, rightType) ? ExpressionInfo.OfValue(SystemType("AnsiString")) : null;
        if (leftElement is null && rightElement is null) return null;
        var chars = leftElement is null ? rightType : leftType;
        var other = leftElement is null ? leftType : rightType;
        if (!TypeRelations.IsTextual(other)) return null;
        bool ansi = (leftElement ?? rightElement)!.Size == 1;
        bool array = TypeRelations.TextArrayElement(chars) is not null;
        bool shortOrChar = TypeRelations.IsShortString(other) || TypeRelations.Root(other).TypeKind == TypeKind.Char;
        // An array of more than 255 AnsiChars beside a character or a short string (Big = 'x', Big = SS, Big + C) is E2008
        // too, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: Character Arrays Among Operators").
        if (array && (!ansi || BeyondShortChars(chars)) && shortOrChar)
        {
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        if (op.Kind != SyntaxKind.PlusToken) return ExpressionInfo.OfValue(Types.Boolean);
        if (array && ansi && shortOrChar && TypeRelations.OpenCharElement(chars) is null
            && TypeRelations.Root(other) is not { TypeKind: TypeKind.Char, Size: not 1 }) return null;
        return ExpressionInfo.OfValue(CharsJoinType(chars, other, otherLeft: leftElement is null));
    }

    /// <summary>
    /// An array of more than 255 AnsiChars, which no short string holds: E2008 beside a character or a short string
    /// (TypeChars), nothing warned of before it (CastWarnedBeside, WarnNarrowedBesideChars), as dcc64 37.0 refuses it alone
    /// (TO-DO-PAS "Native Pascal: Character Arrays Among Operators", its probes: Big = WC, Big = #300, Big + WC).
    /// </summary>
    static bool BeyondShortChars(TypeSymbol type) => TypeRelations.CharArrayElement(type) is { Size: 1 }
        && TypeRelations.Root(type).IndexTypes[0] is { Low: { } low, High: { } high } && high - low + 1 > 255;

    /// <summary>
    /// Whether an array of characters (TypeRelations.CharArrayElement) is an operand of an arithmetic or a logical operator
    /// other than +, which dcc64 37.0 refuses with E2015 whatever the other operand (TO-DO-PAS "Native Pascal: Character
    /// Arrays Among Operators", its probes: A1 - 'x', 'x' - A1, A1 * 'x', A1 - A1, A1 - V, A1 div 2, A1 shl 1). Not - of an
    /// array from 0 and an integer, a pointer or nil, or of a pointer or nil and one, which dcc64 takes as a pointer's
    /// (PointerArithmetic: A0 - 1, PA - A0, A0 - P, PI - A0, nil - A0; TO-DO-PAS "Native Pascal: Pointer Arithmetic as dcc64
    /// Allows It").
    /// </summary>
    static bool CharArrayOperatorRefused(SyntaxKind kind, TypeSymbol a, TypeSymbol b)
    {
        if (kind is not (SyntaxKind.MinusToken or SyntaxKind.AsteriskToken or SyntaxKind.SlashToken or SyntaxKind.DivKeyword
            or SyntaxKind.ModKeyword or SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword or SyntaxKind.ShlKeyword
            or SyntaxKind.ShrKeyword)) return false;
        if (TypeRelations.CharArrayElement(a) is null && TypeRelations.CharArrayElement(b) is null) return false;
        static bool PointerOrNil(TypeSymbol type) => type.TypeKind is TypeKind.Pointer or TypeKind.Nil;
        bool zeroA = TypeRelations.ZeroBasedCharElement(a) is not null, zeroB = TypeRelations.ZeroBasedCharElement(b) is not null;
        return kind != SyntaxKind.MinusToken || !(zeroA && (b.TypeKind == TypeKind.Integer || PointerOrNil(b)) || zeroB && PointerOrNil(a));
    }

    /// <summary>
    /// An open array of characters an operand (TypeRelations.OpenCharElement), which dcc64 37.0 takes as a pointer to its
    /// first character, as an array of characters from 0 (TO-DO-PAS "Native Pascal: A + 1 of an Open Array of Char as a
    /// Pointer, as dcc64", its probes): plus or minus an integer of 4 bytes or fewer a PChar or a PAnsiChar (A + 1, 1 + A, A
    /// - I), and minus a pointer or nil, or a pointer or nil minus it, their distance (A - PC, PI - A, A - nil), as
    /// PointerArithmetic moves them; compared with a pointer or nil by its address (A = PC, A &lt; P, nil = A; the
    /// lowering's CharArrayComparison). Beside other values, + E2008 but beside a pointer or nil E2015 (A + B, A + A0, A +
    /// I64, A + 1.5, A + E; A + PC, A + nil), - E2015 (A - B, A - A0, A - I64), compared with an integer, a static array, an
    /// open array of other elements, an array of const or an object E2015 and with other values E2008 (A = 1, A = A0; A =
    /// 1.5, A = E), and another operator E2015 (A * 2, A div 2, A shl 1). Two open arrays of characters compared (A = A2, A
    /// &lt; A2, AA &gt;= AA2, of two sizes too, A = AA, AA &lt; A), and an open array of AnsiChar joined with another or with
    /// a static array of AnsiChar (AA + AA2, AA + ACA, ACA0 + AA), an AnsiString, as dcc64 37.0 takes them (TO-DO-PAS "Native
    /// Pascal: An Open Array of Characters Beside a String or a Character, as dcc64", "Native Pascal: What Section 16, Item 6
    /// Still Lists of Open Arrays of Characters, as dcc64", their probes; the lowering's CharArrayComparison and ToBytes);
    /// one of AnsiChar beside a Variant, either first, compared a Boolean and joined an AnsiString after W1058 naming the
    /// variant's type and 'ShortString' (V = AA, AA + V; the lowering's VariantBesideAnsiChars); one of Char beside a
    /// Variant, + and a comparison E2008, after that W1058 where the variant is the left operand (V = A, V + A), as an
    /// array from 0 (StaticArrayBeside). Null beside a string or a character (the string operators' checks: TypeChars,
    /// TypeRelations.TextArrayElement), a record or a type parameter's value, for in and for other operands.
    /// </summary>
    ExpressionInfo? OpenCharsBeside(BinaryExpressionSyntax binary, SyntaxKind kind, TypeSymbol a, TypeSymbol b, TypeSymbol leftType, TypeSymbol rightType)
    {
        var elementA = TypeRelations.OpenCharElement(a);
        var elementB = TypeRelations.OpenCharElement(b);
        if (elementA is null && elementB is null || kind == SyntaxKind.InKeyword) return null;
        var other = elementA is not null ? b : a;
        var op = binary.OperatorToken;
        bool comparison = IsComparison(kind);
        if (other.TypeKind == TypeKind.Variant)
        {
            if (!comparison && kind != SyntaxKind.PlusToken) return null;
            // An open array of AnsiChar beside a Variant, either first: W1058 naming the variant's type and 'ShortString', the
            // variant converted to a short string, compared as text or joined into an AnsiString (V = AA, AA + V), as dcc64
            // 37.0 takes it (TO-DO-PAS "Native Pascal: What Section 16, Item 6 Still Lists of Open Arrays of Characters, as
            // dcc64", its probes; the lowering's VariantBesideAnsiChars).
            if ((elementA ?? elementB)!.Size == 1)
            {
                var variantType = elementA is null ? leftType : rightType;
                Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(variantType), "ShortString"));
                return ExpressionInfo.OfValue(comparison ? Types.Boolean : SystemType("AnsiString"));
            }
            if (elementA is null)
                Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(leftType), "ShortString"));
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        if (TypeRelations.IsTextual(other) || other.TypeKind is TypeKind.Record or TypeKind.TypeParameter or TypeKind.Error) return null;
        if (kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken && PointerArithmetic(binary, a, b, leftType, rightType) is { } pointer) return pointer;
        // Two open arrays of characters compared, of one size or not (A = AA, AA < A; the lowering's CharArrayComparison).
        if (comparison && elementA is not null && elementB is not null) return ExpressionInfo.OfValue(Types.Boolean);
        if (kind == SyntaxKind.PlusToken && (elementA ?? elementB)!.Size == 1
            && (TypeRelations.OpenCharElement(other) ?? TypeRelations.CharArrayElement(other)) is { Size: 1 })
            return ExpressionInfo.OfValue(SystemType("AnsiString"));
        bool pointerOrNil = other.TypeKind is TypeKind.Pointer or TypeKind.Nil;
        if (comparison)
        {
            if (pointerOrNil) return ExpressionInfo.OfValue(Types.Boolean);
            if (other.TypeKind is TypeKind.Integer or TypeKind.Array or TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.Class) return OperatorNotApplicable(op);
        }
        else if (kind != SyntaxKind.PlusToken || pointerOrNil) return OperatorNotApplicable(op);
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    /// <summary>
    /// An array of characters (TypeRelations.CharArrayElement) beside another static array, a pointer or nil in + or a
    /// comparison, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: Arrays of Characters Beside Arrays or Pointers in +,
    /// Concat and Comparisons, as dcc64", its probes): + of two static arrays E2008 (CA + CA, CA + C1, CA + AA, CA + B0, B0
    /// + CA), but of two arrays of AnsiChar, a short join (ShortJoin); two arrays of other sizes compared E2015 (CA = C1, AA
    /// <> A1, CA < B0); an array from 0 beside a pointer or nil in + E2015 (CA + PC, P + AA, CA + nil, CA + PI), one from
    /// another index E2008, in + and compared (C1 + PC, C1 = PA, A1 + P, A1 = nil, nil + A1), but an array of AnsiChar beside
    /// a character pointer, which + joins or refuses otherwise (AnsiArrayBesidePAnsiChar) and dcc64 compares. Compared, as
    /// dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: Character Arrays Compared With Pointers and Each Other", its
    /// probes; the lowering's CharArrayComparison): an array of characters on the left beside a static array of its size
    /// (CA = CA2, CA &lt; CA2, AA = B0, CA = CC of an array [0..1, 0..1] of Char), element by element of the left one's
    /// characters, and an array from 0 beside a pointer or nil (P = CA, CA = PA, CA = nil, CA &lt; P), by its address; a static
    /// array on the left that is no array of characters beside one E2015 (B0 = AA), as any two such arrays (TypeComparison).
    /// Null for any other operands.
    /// </summary>
    ExpressionInfo? CharArrayBeside(SyntaxToken op, SyntaxKind kind, TypeSymbol a, TypeSymbol b)
    {
        bool comparison = IsComparison(kind);
        if (!comparison && kind != SyntaxKind.PlusToken) return null;
        var elementA = TypeRelations.CharArrayElement(a);
        var elementB = TypeRelations.CharArrayElement(b);
        if (elementA is null && elementB is null) return null;
        var (array, element, other) = elementA is not null ? (a, elementA, b) : (b, elementB!, a);
        if (other.TypeKind == TypeKind.Array)
        {
            if (comparison) return a.Size != b.Size || elementA is null ? OperatorNotApplicable(op) : ExpressionInfo.OfValue(Types.Boolean);
            if (elementA is { Size: 1 } && elementB is { Size: 1 }) return null;
        }
        else if (other.TypeKind is TypeKind.Pointer or TypeKind.Nil)
        {
            if (TypeRelations.ZeroBasedCharElement(array) is not null) return comparison ? ExpressionInfo.OfValue(Types.Boolean) : OperatorNotApplicable(op);
            if (element.Size == 1 && TypeRelations.CharPointerElement(other) is not null) return null;
        }
        else return null;
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    /// <summary>
    /// A static array an operand of + or a comparison, or of another operator, as dcc64 37.0 refuses it (TO-DO-PAS "Native
    /// Pascal: Two Static Arrays Compared and Added, E2015 and E2008 as dcc64", its probes): beside another static array, an
    /// open array or an array of const, compared E2015 and joined with + E2008, of one type or not (A = B, A &lt; C, NA = NB,
    /// A + B, A + A2, A = OA, A + AC); beside an object, and beside any operand with another operator, E2015 (A = O, A - C,
    /// A * 1, A div C, L - V, A xor 1); beside any other value, + and the comparisons E2008 (A = 1, 1 + A, A = nil, A = P, A
    /// = 1.5, A = SS, A = St, A = V, A + E, A = Intf, A = F of a file), a Variant or an OleVariant on the left after W1058
    /// naming its type and 'ShortString' (V = A, OV + A), as NilOperand's. An array of characters from 0 compared with an
    /// integer is compared as a character pointer, E2015 (Ch = 1, I &lt; AA); one from another index E2008 (C1 = I). Null
    /// for a long string (MismatchedOperands' E2010, the string named first), a record (its operators' checks), a type
    /// parameter's value, in, an array of characters beside a string, a character, a pointer, nil or another static array
    /// (TypeChars', CharArrayBeside's), an array of AnsiChar joined with an open array of AnsiChar (ShortJoin's: AA + OA),
    /// and one from 0 beside an integer with another operator (A0 + I, which dcc64 takes as a character pointer's
    /// arithmetic; the Language Reference's section 16, item 6). An open array of elements other than characters is such
    /// an array (OB + 1, OB = nil, OB = P E2008; OB - 1, OB * 2, OB - P, OB = OB E2015), as dcc64 37.0 refuses it (TO-DO-PAS
    /// "Native Pascal: A + 1 of an Open Array of Char as a Pointer, as dcc64", its probes); one of characters is
    /// OpenCharsBeside's.
    /// </summary>
    ExpressionInfo? StaticArrayBeside(SyntaxToken op, SyntaxKind kind, TypeSymbol leftType, TypeSymbol a, TypeSymbol b)
    {
        static bool Arrayed(TypeSymbol type) => type.TypeKind == TypeKind.Array || type.TypeKind == TypeKind.OpenArray && TypeRelations.OpenCharElement(type) is null;
        bool left = Arrayed(a);
        if (!left && !Arrayed(b) || kind == SyntaxKind.InKeyword) return null;
        var (array, other) = left ? (a, b) : (b, a);
        if (IsLongString(other) || other.TypeKind is TypeKind.Record or TypeKind.TypeParameter or TypeKind.Error) return null;
        bool comparison = IsComparison(kind);
        if (TypeRelations.CharArrayElement(array) is not null || other.TypeKind == TypeKind.Array && TypeRelations.CharArrayElement(other) is not null)
        {
            // A Variant beside an array of characters is VariantBesideChars' (W1058, and E2008 beside an array of Char).
            if (TypeRelations.IsTextual(other) || other.TypeKind is TypeKind.Pointer or TypeKind.Nil or TypeKind.Array or TypeKind.Variant) return null;
            // An array of AnsiChar joined with an open array of AnsiChar: a short join (ShortJoin), as dcc64 joins them (AA + OA).
            if (kind == SyntaxKind.PlusToken && TypeRelations.CharArrayElement(array) is { Size: 1 }
                && other is { TypeKind: TypeKind.OpenArray, ElementType: { } openElement } && TypeRelations.Root(openElement) is { TypeKind: TypeKind.Char, Size: 1 })
                return null;
            if (other.TypeKind == TypeKind.Integer && TypeRelations.ZeroBasedCharElement(array) is not null) return comparison ? OperatorNotApplicable(op) : null;
        }
        if (other.TypeKind is TypeKind.Array or TypeKind.OpenArray or TypeKind.ArrayOfConst && kind != SyntaxKind.PlusToken
            || other.TypeKind == TypeKind.Class || kind != SyntaxKind.PlusToken && !comparison)
            return OperatorNotApplicable(op);
        if (!left && other.TypeKind == TypeKind.Variant)
            Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(leftType), "ShortString"));
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    /// <summary>
    /// Two typed pointers of two types compared for equality (PC = PA, PB &lt;&gt; PA, PI = P2 of P2: PInt2, PI = Q of Q:
    /// ^Integer): E2010 naming both, one of no name of its own 'Pointer', two of no name E2008 (Q = Q2 of Q, Q2: ^Integer), as
    /// dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: Arrays of Characters Beside Arrays or Pointers in +, Concat and
    /// Comparisons, as dcc64", its probes): those neither of which goes to the other (TypeRelations.IsAssignable), so that
    /// under {$T+} pointers of one target are compared (X = PI of PA = ^Integer, Q = Q2), {$T+}'s @X too (@I = PI, @I =
    /// Q), and of another target are not (@I = PB E2010 'Pointer' and 'PByte', @I = @R.D E2008), and a generic instance's
    /// pointer to its type parameter is refused beside a declared one under {$T-} (B1.P = PI E2010 '^T' and 'PInteger'), as
    /// dcc64 compares them (TO-DO-PAS "Native Pascal: Typed Pointers of Different Types Compared", its probes). Null for one
    /// type by two names (PIntA = PInteger, PChar and PWideChar), an untyped Pointer, nil and a generic body's pointers to
    /// its type parameters, which are compared, as typed pointers of two types are ordered (PC &lt; PI; OrderedReferences).
    /// </summary>
    ExpressionInfo? OtherTypedPointers(SyntaxToken op, TypeSymbol leftType, TypeSymbol rightType)
    {
        static bool Typed(TypeSymbol type) => type is { TypeKind: TypeKind.Pointer, ElementType: { } element } && element.TypeKind != TypeKind.TypeParameter;
        if (!Typed(leftType) || !Typed(rightType) || leftType == rightType) return null;
        if (TypeRelations.IsAssignable(leftType, rightType) || TypeRelations.IsAssignable(rightType, leftType)) return null;
        if (leftType.Name.Length > 0 || rightType.Name.Length > 0) return Incompatible(op, leftType, rightType);
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    /// <summary>The characters each + that ShortJoin typed a short string may hold, by its expression.</summary>
    readonly Dictionary<SyntaxNode, long> shortJoins = [];

    /// <summary>The string[N] types of no name of their own that short joins are, by N (ShortJoinType).</summary>
    readonly Dictionary<long, TypeSymbol> shortJoinTypes = [];

    /// <summary>
    /// The type of a short join that may hold N characters (ShortJoin, JoinedType): a string[N] of no name of its own, of N
    /// + 1 bytes, as dcc64 37.0 types it (S5 + S5 a string[10], SizeOf 11; TO-DO-PAS "Native Pascal: A Short Join Typed as
    /// an Anonymous string[N], as dcc64", its probes), one for each N, which its type information names 'string[N]', where
    /// dcc64 numbers its anonymous types (':5'), and messages 'ShortString', as dcc64 names it.
    /// </summary>
    TypeSymbol ShortJoinType(long held)
    {
        if (!shortJoinTypes.TryGetValue(held, out var type))
            shortJoinTypes[held] = type = new TypeSymbol("", TypeKind.String, null) { MaxLength = (int)held, Container = compilation.System };
        return type;
    }

    /// <summary>
    /// + of short strings, AnsiChars, arrays of AnsiChar (TypeRelations.CharArrayElement) and character constants, or of
    /// such a join again and one of those or a string constant, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: An Array
    /// of AnsiChar Joined to a Constant as a ShortString", "Native Pascal: An Array of AnsiChar Joined as a Short String";
    /// ShortJoined): a string[N] of the characters it may hold (each array's count, each short string's greatest length,
    /// each AnsiChar and character constant 1, each string constant's length) where they are at most 254 (S5 + S5 a
    /// string[10], AC + AC, AA + S5, S5 + 'x'; ShortJoinType), an AnsiString beyond (SS + 'x', SS + AA, S250 + S5). E2008
    /// where an array holds more than 255. A character constant above #$7F is the AnsiChar it narrows to, recorded so that
    /// the lowering joins its byte, with W1062 twice beside an array where that loses information (NarrowJoined). Null for
    /// any other operands, which the other rules take (A1 + 'xy', AC + 'x' and A1 + S a string, A1 + AStr an AnsiString).
    /// </summary>
    ExpressionInfo? ShortJoin(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right, TypeSymbol leftType, TypeSymbol rightType)
    {
        static long? ArrayCount(TypeSymbol type) => TypeRelations.CharArrayElement(type) is { Size: 1 }
            && TypeRelations.Root(type).IndexTypes[0] is { Low: { } low, High: { } high } ? (long)(high - low) + 1 : null;
        if (ShortJoined(JoinOperandOf(binary.Left, left, leftType), JoinOperandOf(binary.Right, right, rightType)) is not { } total) return null;
        if (ArrayCount(leftType) > 255 || ArrayCount(rightType) > 255)
        {
            Report(binary.OperatorToken, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        NarrowJoined(binary.Left, left, rightType);
        NarrowJoined(binary.Right, right, leftType);
        if (total > 254) return ExpressionInfo.OfValue(SystemType("AnsiString"));
        shortJoins[binary] = total;
        return ExpressionInfo.OfValue(ShortJoinType(total));
    }

    /// <summary>
    /// A character constant above #$7F joined by ShortJoin: recorded as the AnsiChar it narrows to, #$FF and below itself,
    /// above it the ANSI code page's byte or the one that fits it best (AnsiCodePage: #300 'I', #$20AC 128), a constant's
    /// name too (KW = #300 'I'), with W1062 twice where that loses information beside an array, as dcc64 37.0 joins and warns
    /// (beside a join, which is textual, WarnNarrowedOperand has warned).
    /// </summary>
    void NarrowJoined(ExpressionSyntax side, ExpressionInfo info, TypeSymbol other)
    {
        if (info.Value is not char wide || wide < 0x80 || SystemType("AnsiChar") is not { } ansiChar) return;
        bool lost = false;
        var narrowed = wide <= 0xFF ? wide : (char)AnsiCodePage.Narrow(wide, out lost);
        compilation.Record(side, ansiChar, narrowed);
        if (!lost || TypeRelations.IsTextual(other)) return;
        Report(side, BindingErrors.NarrowedWideString);
        Report(side, BindingErrors.NarrowedWideString);
    }

    /// <summary>
    /// A character constant of a UTF-16 character type that the ANSI code page holds no byte for (AnsiCodePage.Narrow), beside
    /// an array of AnsiChar or a PAnsiChar in a comparison or + (KW = A1, A1 < #300, KW = P, P + KW of a KW = #300): W1062
    /// twice at it, as dcc64 37.0 warns of the AnsiChar it narrows it to (TO-DO-PAS "Native Pascal: W1062 for a Wide Constant
    /// Beside an Array of AnsiChar or a PAnsiChar" and "Native Pascal: W1062 for an Array of AnsiChar Beside a Character the
    /// Code Page Has Not", their probes); + beside an array is ShortJoin's (NarrowJoined), beside an open array of AnsiChar
    /// narrowed so here, as dcc64 37.0 warns of it (AA + KW; TO-DO-PAS "Native Pascal: An Open Array of Characters Beside a
    /// String or a Character, as dcc64", its probes). Nothing for a string constant ('b'#300 = A1), which dcc64 takes as
    /// UTF-16 text, nor for a character the code page holds (#$20AC).
    /// </summary>
    void WarnNarrowedBesideChars(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right, TypeSymbol leftType, TypeSymbol rightType)
    {
        if (left.IsConstant == right.IsConstant) return;
        var (side, constant, other) = right.IsConstant ? (binary.Right, right, leftType) : (binary.Left, left, rightType);
        if (constant.Value is not char wide || wide <= 0xFF || constant.Type is not { } type
            || TypeRelations.Root(type) is not { TypeKind: TypeKind.Char, Size: not 1 }) return;
        bool array = TypeRelations.TextArrayElement(other) is { Size: 1 };
        if (array && binary.OperatorToken.Kind == SyntaxKind.PlusToken && TypeRelations.OpenCharElement(other) is not null)
        {
            NarrowJoined(side, constant, other);
            return;
        }
        // An array no short string holds is E2008 alone (BeyondShortChars: Big = #300).
        if (array ? binary.OperatorToken.Kind == SyntaxKind.PlusToken || BeyondShortChars(other) : TypeRelations.CharPointerElement(other) is not { Size: 1 }) return;
        AnsiCodePage.Narrow(wide, out bool lost);
        if (!lost) return;
        Report(side, BindingErrors.NarrowedWideString);
        Report(side, BindingErrors.NarrowedWideString);
    }

    /// <summary>
    /// Length's call of an argument it refuses (Binder.Intrinsics.cs' LengthRefused) beside a binary operator, on either side,
    /// the other operand not in error or such a call too, as dcc64 37.0 reports it where its reading has got to, the token
    /// after the right operand (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as dcc64" and
    /// "Native Pascal: Length of an Argument in Error and Its Refused Call Elsewhere, as dcc64", their probes): of + and the
    /// comparisons beside a long string E2010 naming the string's type and 'Length' (S + Length(J), Length(J) + S, S =
    /// Length(J)), beside any other E2008 (1 + Length(Foo), Length(J) = 0, 'a' + Length(J), D + Length(J)); of the other
    /// operators E2015 (Length(J) div 2, 2 * Length(J), D / Length(J), Length(J) in [1], B and Length(J)). True where one was
    /// reported; is and as are ErrorOperand's.
    /// </summary>
    bool LengthRefusedOperand(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right)
    {
        bool onLeft = left.Type == lengthRefusedType;
        var other = onLeft ? right : left;
        if (!onLeft && right.Type != lengthRefusedType || other.IsType || other.IsError && other.Type != lengthRefusedType) return false;
        var op = binary.OperatorToken;
        var kind = op.Kind;
        if (kind is SyntaxKind.IsKeyword or SyntaxKind.AsKeyword) return false;
        bool joinedOrCompared = kind == SyntaxKind.PlusToken || IsComparison(kind);
        if (joinedOrCompared && !other.IsError && other.Type is { } otherType && TypeRelations.Root(otherType).TypeKind == TypeKind.String)
            Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(otherType), lengthRefusedType.Name));
        else Report(op, joinedOrCompared ? BindingErrors.IncompatibleTypesPlain : BindingErrors.OperatorNotApplicable);
        return true;
    }

    /// <summary>
    /// A binary operator with an operand in error, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Diagnostics After an
    /// Error as dcc64 Gives Them"): is and as E2015, whatever the other operand is; a comparison and in a Boolean; and, or
    /// and xor E2015 beside a Boolean; beside an integer or another operand in error, and + - * / beside a real, the
    /// operator on the operand in error taken as an Integer (S := Missing and 1, S := Missing + Gone and S := Missing / 2
    /// are E2010 'string' and 'Integer', 'Integer' and 'Double'), returned for BindBinary to type; anything else in error,
    /// nothing reported (null). A result returned (Left null) is the operator's.
    /// </summary>
    (ExpressionInfo? Left, ExpressionInfo? Right, ExpressionInfo Result)? ErrorOperand(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right)
    {
        var op = binary.OperatorToken;
        var kind = op.Kind;
        if (kind == SyntaxKind.NotKeyword && binary.SecondOperatorToken is { Kind: SyntaxKind.InKeyword }) kind = SyntaxKind.InKeyword;
        if (kind is SyntaxKind.IsKeyword or SyntaxKind.AsKeyword)
            return (null, null, right.IsType && right.Type is { } named && TypeRelations.Root(named).TypeKind == TypeKind.Interface ? NotApplicableAt(binary.Right) : OperatorNotApplicable(op));
        // C in ['a', V], C in ['a', 1], C in ['a', Missing], C in ['a', V] + [I]: a bracketed list in error whose first element
        // is of an ordinal type compatible with the value is still a set of it, W1050 after its error, as dcc64 37.0 warns (TO-DO-PAS
        // "Native Pascal: A Variant as a Set Element"); C in [1, V] and C in [V] nothing more.
        if (kind == SyntaxKind.InKeyword && !left.IsError && right.IsError && !left.IsType && IsOrdinalType(left.Type)
            && FirstListElementType(binary.Right) is { } first && IsOrdinalType(first) && TypeRelations.AreCompatible(left.Type!, first))
            WarnWideCharIn(op, left.Type!);
        // A name dcc64 37.0 reported undeclared (Undeclared: its call, its index, it in parentheses too; a refused atomic
        // call), beside an operand not in error, on either side: taken as an Integer there, the operator's E2015 reported
        // where an Integer's would be (Foo = nil, Foo <> O of a class, Foo = P of a pointer or a record, Foo - nil, Foo in
        // nil, nil = Foo, O = Foo), its other errors left out (Foo = S, no E2010) (TO-DO-PAS "Native Pascal: dcc64's Further
        // Errors After an Undeclared Name in an Expression", "Native Pascal: What dcc64 Reports After a Refused Atomic Call on
        // an Object", their probes); on the right, E2015 beside a string and E2008 beside other kinds too (UndeclaredRight).
        if (left.Type == undeclaredType && !right.IsError && !right.IsType
            && Holding(() => TypeBinary(binary, ExpressionInfo.OfValue(Types.Integer), right)) is [{ Diagnostic.Id: "E2015" }, ..])
            return (null, null, OperatorNotApplicable(op));
        if (right.Type == undeclaredType && !left.IsError && !left.IsType && UndeclaredRight(binary, kind, left) is { } beside)
            return (null, null, beside);
        // X in SS of a set constant in error of a true constant each instance of a generic body gives (SS = [K], [1, K] of K =
        // SizeOf(T): E2001, E2010 'Integer' and 'Int64'): E2015, the constant's other uses taken, as dcc64 37.0 reports them
        // (ByInstanceSet; TO-DO-PAS "Native Pascal: A Generic Body's SizeOf(T) Constant in a Typed Constant and Through a Closed
        // Instance, as dcc64", its probes).
        if (kind == SyntaxKind.InKeyword && !left.IsError && !left.IsType && right.Symbol is ConstantSymbol { IsTyped: false } failedSet && ByInstanceSet(failedSet))
            return (null, null, OperatorNotApplicable(op));
        if (IsComparison(kind) || kind == SyntaxKind.InKeyword) return (null, null, ExpressionInfo.OfValue(Types.Boolean));
        var other = left.IsError ? right : left;
        if (!other.IsError && (other.IsType || other.Type is null)) return null;
        var otherKind = other.IsError ? TypeKind.Integer : TypeRelations.Root(other.Type!).TypeKind;
        bool logical = kind is SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword;
        if (logical && otherKind == TypeKind.Boolean) return (null, null, OperatorNotApplicable(op));
        bool arithmetic = kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken or SyntaxKind.SlashToken;
        if (!(otherKind == TypeKind.Integer || arithmetic && otherKind == TypeKind.Real)) return null;
        var asInteger = ExpressionInfo.OfValue(Types.Integer);
        return (left.IsError ? asInteger : left, right.IsError ? asInteger : right, default);
    }

    /// <summary>
    /// A name dcc64 37.0 reported undeclared (Undeclared) as an operator's right operand beside a left operand not in error,
    /// as it reports it (TO-DO-PAS "Native Pascal: A Second Error Beside an Undeclared Name's Uses, as dcc64", its probes of
    /// each kind beside each operator): E2015 where an Integer's would be (ErrorOperand); beside a string of any kind by an
    /// operator that is neither + nor a comparison nor in, E2015 (S - Foo, WS * Foo, S xor Foo; S + Foo and S = Foo W1058
    /// alone, CastWarnedBeside's); beside an enumeration, a Boolean, a set, a class reference, a procedural value, an
    /// interface or an array, by + or a comparison E2008 (E = Foo, E = (Foo), E = not Foo, Es + Foo, B &lt;&gt; Foo, K &gt;=
    /// Foo, A = Foo), the other operators' E2015 an Integer's. Null where nothing more is reported (I + Foo, D = Foo, V =
    /// Foo, C + Foo).
    /// </summary>
    ExpressionInfo? UndeclaredRight(BinaryExpressionSyntax binary, SyntaxKind kind, ExpressionInfo left)
    {
        var op = binary.OperatorToken;
        if (Holding(() => TypeBinary(binary, left, ExpressionInfo.OfValue(Types.Integer))) is [{ Diagnostic.Id: "E2015" }, ..])
            return OperatorNotApplicable(op);
        if (left.Type is null) return null;
        var root = TypeRelations.Root(left.Type);
        bool joinedOrCompared = kind == SyntaxKind.PlusToken || IsComparison(kind);
        if (!joinedOrCompared && kind != SyntaxKind.InKeyword && root.TypeKind == TypeKind.String) return OperatorNotApplicable(op);
        if (!joinedOrCompared || root.TypeKind is not (TypeKind.Enumeration or TypeKind.Boolean or TypeKind.Set or TypeKind.ClassReference
            or TypeKind.Procedural or TypeKind.Interface or TypeKind.Array or TypeKind.DynamicArray))
            return null;
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    /// <summary>A binary operator on values that are not both constants: its result type, or E2010 and E2015.</summary>
    /// <summary>
    /// nil beside a value of a type that takes no nil, a constant too (FoldBinary), as dcc64 37.0 reports it (TO-DO-PAS
    /// "Native Pascal: Operators With nil as dcc64 Reports Them", "Native Pascal: W1058 Before E2008 of a Char Beside nil"):
    /// E2015 for an integer, and for a real, a character, a Boolean or an enumeration beside an operator that is neither +
    /// nor a comparison (C - nil, 'a' * nil); E2008 for those beside + or compared (C + nil, nil + W, 'a' = nil, 1.5 = nil,
    /// Red + nil, after CastWarnedBeside's W1058 or W1062); null where nil is the other's (a pointer, a reference, a
    /// procedural value, a dynamic array) or where the other checks report it (a string's E2010). A Variant or an OleVariant
    /// beside + or a comparison is E2008, after W1058 naming its type (DisplayName: 'Variant', 'OleVariant', a distinct type's
    /// name) and 'ShortString' where it is the left operand (otherLeft, its declared type): V = nil, V + nil, OV &lt; nil; nil
    /// = V E2008 alone; beside another operator E2015 (V * nil, nil and V), as dcc64 37.0 reports it (TO-DO-PAS "Native
    /// Pascal: W1058 Before E2008 of a Variant Compared With nil").
    /// </summary>
    ExpressionInfo? NilOperand(SyntaxToken op, SyntaxKind kind, TypeSymbol other, TypeSymbol? otherLeft)
    {
        if (kind == SyntaxKind.InKeyword) return null;
        switch (other.TypeKind)
        {
            case TypeKind.Integer or TypeKind.Real or TypeKind.Char or TypeKind.Boolean or TypeKind.Enumeration
                when other.TypeKind == TypeKind.Integer || kind != SyntaxKind.PlusToken && !IsComparison(kind):
                return OperatorNotApplicable(op);
            case TypeKind.Variant when kind != SyntaxKind.PlusToken && !IsComparison(kind):
                return OperatorNotApplicable(op);
            case TypeKind.Variant:
                if (otherLeft is not null)
                    Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(otherLeft), "ShortString"));
                Report(op, BindingErrors.IncompatibleTypesPlain);
                return Failed;
            case TypeKind.Real or TypeKind.Char or TypeKind.Boolean or TypeKind.Enumeration:
                Report(op, BindingErrors.IncompatibleTypesPlain);
                return Failed;
            default:
                return null;
        }
    }

    /// <summary>
    /// A Variant (or an OleVariant) beside a character pointer or an array of characters in + or a comparison, which dcc64
    /// 37.0 takes by the Variant converted to a short string, with W1058 naming the Variant's type (DisplayName) and
    /// 'ShortString', and for + of a PChar W1058 'string' to 'AnsiString' after it (TO-DO-PAS "Native Pascal: Warnings W1057
    /// and W1058": V = PC, PA &lt; V, V + PC, V = A of an array of AnsiChar); beside an array of Char E2008, after that W1058
    /// where the Variant is the left operand (V = CA; CA = V E2008 alone), and so beside an array of more than 255 AnsiChars,
    /// which no short string holds (BeyondShortChars: V + Big, Big = V). Beside an array of AnsiChar or a character
    /// pointer, compared a Boolean and joined an AnsiString (V = NA, N1 + V, V = PA, PC + V; the lowering's
    /// VariantBesideAnsiChars), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: What Section 16, Item 6 Still Lists of
    /// Open Arrays of Characters, as dcc64", "Native Pascal: A Variant Beside a Character Pointer Lowered, as dcc64", their
    /// probes). Null where it does not apply.
    /// </summary>
    ExpressionInfo? VariantBesideChars(SyntaxToken op, SyntaxKind kind, TypeSymbol leftType, TypeSymbol rightType)
    {
        if (kind != SyntaxKind.PlusToken && !IsComparison(kind)) return null;
        bool variantLeft = TypeRelations.Root(leftType).TypeKind == TypeKind.Variant;
        var (variant, other) = variantLeft ? (leftType, rightType) : (rightType, leftType);
        if (TypeRelations.Root(variant).TypeKind != TypeKind.Variant) return null;
        var pointed = TypeRelations.CharPointerElement(other);
        var element = pointed is null ? TypeRelations.CharArrayElement(other) : null;
        if (pointed is null && element is null) return null;
        if (element is { Size: not 1 } || BeyondShortChars(other))
        {
            if (variantLeft) Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(variant), "ShortString"));
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(variant), "ShortString"));
        if (kind == SyntaxKind.PlusToken && pointed is { Size: not 1 })
            Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "string", "AnsiString"));
        return ExpressionInfo.OfValue(kind == SyntaxKind.PlusToken ? SystemType("AnsiString") : Types.Boolean);
    }

    /// <summary>
    /// A Variant (or an OleVariant) beside a value that dcc64 37.0 converts no Variant to in an operation (TO-DO-PAS "Aster: is
    /// Beside and as dcc64 Reads It", its probes of each kind beside each operator): an object of a class E2015 whatever the
    /// operator (V + O, O = V); a pointer, a class reference (a class's name among them, TFoo + V), a set or a static array,
    /// in + or a comparison, E2008 after W1058 naming the Variant's type and 'ShortString' where the Variant is the left
    /// operand (V = P, V + S, V &lt;&gt; TFoo; P = V, TFoo &lt;&gt; V E2008 alone), and E2015 beside any other operator (V - P,
    /// S * V, V xor TFoo); a character pointer E2015 beside an operator but + and the comparisons (V - PC), which
    /// VariantBesideChars takes. Null where it does not apply: a dynamic array, an interface, an ordinal, a real or a string
    /// is a Variant's operand, an array of characters CharArrayOperatorRefused's and VariantBesideChars'.
    /// </summary>
    ExpressionInfo? VariantBesideOthers(SyntaxToken op, SyntaxKind kind, TypeSymbol leftType, TypeSymbol rightType)
    {
        bool variantLeft = TypeRelations.Root(leftType).TypeKind == TypeKind.Variant;
        var (variant, other) = variantLeft ? (leftType, rightType) : (rightType, leftType);
        var root = TypeRelations.Root(other);
        if (TypeRelations.Root(variant).TypeKind != TypeKind.Variant || root.TypeKind == TypeKind.Variant || TypeRelations.CharArrayElement(other) is not null)
            return null;
        bool joined = kind == SyntaxKind.PlusToken || IsComparison(kind);
        if (TypeRelations.CharPointerElement(other) is not null) return joined ? null : OperatorNotApplicable(op);
        if (root.TypeKind == TypeKind.Class) return OperatorNotApplicable(op);
        if (root.TypeKind is not (TypeKind.Pointer or TypeKind.ClassReference or TypeKind.Set or TypeKind.Array)) return null;
        if (!joined) return OperatorNotApplicable(op);
        if (variantLeft) Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(variant), "ShortString"));
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    ExpressionInfo TypeBinary(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right)
    {
        var op = binary.OperatorToken;
        var kind = op.Kind;
        if (kind == SyntaxKind.NotKeyword && binary.SecondOperatorToken is { Kind: SyntaxKind.InKeyword }) kind = SyntaxKind.InKeyword;
        if (kind == SyntaxKind.AsKeyword) return TypeAs(binary, left, right);
        if (kind == SyntaxKind.IsKeyword) return TypeIs(binary, left, right);
        var leftProcedure = ProcedureValueOf(binary.Left, left);
        var rightProcedure = ProcedureValueOf(binary.Right, right);
        if (leftProcedure != ProcedureValue.None || rightProcedure != ProcedureValue.None)
            return ProcedureOperand(binary, kind, left, right, leftProcedure, rightProcedure);
        if (GuidOperand(binary.Left, left) is { } leftGuid)
        {
            if (leftGuid.IsError) return leftGuid;
            left = leftGuid;
        }
        if (GuidOperand(binary.Right, right) is { } rightGuid)
        {
            if (rightGuid.IsError) return rightGuid;
            right = rightGuid;
        }
        if (ProceduralResultOperand(binary, kind, left, right) is { } result) return result;
        // A class's name is a value of class of the class (ClassNameReference) beside any of these operators, as dcc64 37.0
        // takes it (TFoo = nil; TFoo and B and not TFoo E2015, TFoo + 1 E2008: TO-DO-PAS "Aster: is Beside and as dcc64 Reads
        // It", which made Aster read Control is TToolButton and B as dcc64 does, (Control is TToolButton) and B); another
        // type's name is not known here.
        var leftType = left.IsType ? ClassNameReference(left) : left.Type;
        var rightType = right.IsType ? ClassNameReference(right) : right.Type;
        // A Variant or an OleVariant in a set, a bracketed list or a set's value (V in [1, 2], V in [PR^], V in S, not (V in
        // [])): E2015, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: in of a Variant as dcc64's E2015").
        if (kind == SyntaxKind.InKeyword && !right.IsError && leftType is not null && TypeRelations.Root(leftType).TypeKind == TypeKind.Variant)
            return OperatorNotApplicable(op);
        // I in [C], E in [C, 'a'], C in [I]: a bracketed list of values that are not all constants, which the binder does not
        // type (SetOf), of an element type the value is not compatible with is E2010, a character type named AnsiChar, as
        // dcc64 37.0 names it (ListElementType; TO-DO-PAS "Native Pascal: AnsiChar Named in E2010 of in of Non-Constant
        // Characters"); the value named as in's operand (MemberName: I64 in [Ch] 'Integer').
        if (kind == SyntaxKind.InKeyword && rightType is null && !right.IsError && leftType is not null && IsOrdinalType(leftType)
            && ListElementType(binary.Right) is { } listElement)
        {
            if (!TypeRelations.AreCompatible(leftType, listElement))
            {
                var memberName = MemberName(binary.Left, left);
                Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, memberName, SetElementName(listElement)));
                return Failed;
            }
            WarnWideCharIn(op, leftType);
        }
        if ((leftType is null || rightType is null) && !left.IsError && !right.IsError && !left.IsType && !right.IsType
            && (kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken || IsComparison(kind))
            && SetBesideList(binary, kind, leftType, rightType) is { } listed)
            return listed;
        // A value of the generic body's own type parameter compared (L = nil, L = 0, L < L2): E2015 (TypeParameterComparisonRefused).
        if (IsComparison(kind) && !left.IsError && !right.IsError && TypeParameterComparisonRefused(kind, leftType, rightType))
            return OperatorNotApplicable(op);
        // A record's value beside a value of a type parameter (Result * B in TDuo<T>'s method, of Multiply(const D: TDuo<T>;
        // const K: T)): the record's class operator that takes it, as dcc64 37.0 calls it in the generic body (TO-DO-PAS
        // "Native Pascal: Generic Records' Own Type's Values, Other Operators and Other Kinds as Templates").
        bool leftParameter = leftType is { TypeKind: TypeKind.TypeParameter }, rightParameter = rightType is { TypeKind: TypeKind.TypeParameter };
        if (leftParameter != rightParameter && !left.IsError && !right.IsError && leftType is not null && rightType is not null
            && TypeRelations.Root(leftParameter ? rightType : leftType).TypeKind == TypeKind.Record
            && FindOperator(OperatorNames(kind), leftType, rightType) is { } typeParameterOverload)
        {
            compilation.Operator(binary, typeParameterOverload);
            return ExpressionInfo.OfValue(typeParameterOverload.ReturnType);
        }
        if (IsUnknownType(leftType) || IsUnknownType(rightType))
            return IsComparison(kind) || kind == SyntaxKind.InKeyword ? ExpressionInfo.OfValue(Types.Boolean) : ExpressionInfo.Unknown;
        var a = TypeRelations.Root(leftType!);
        var b = TypeRelations.Root(rightType!);
        var operands = new Operands(binary, left, right);

        if (a.TypeKind == TypeKind.Record || b.TypeKind == TypeKind.Record)
        {
            if (RecordOperator(binary, kind, left, right, leftType!, rightType!) is { } overload)
            {
                compilation.Operator(binary, overload);
                return ExpressionInfo.OfValue(overload.ReturnType);
            }
            // An old-style object type's value beside an operator (O = P, O + 1, O = nil) is E2008, as dcc64 37.0 reports it,
            // after W1058 where a Variant is the left operand of + or a comparison (V = O), as beside a pointer (VariantBesideOthers).
            if (a.IsObject || b.IsObject)
            {
                if (a.TypeKind == TypeKind.Variant && (kind == SyntaxKind.PlusToken || IsComparison(kind)))
                    Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(leftType!), "ShortString"));
                Report(op, BindingErrors.IncompatibleTypesPlain);
                return Failed;
            }
            // A record that its class operator Implicit converts to the long string beside it: the string's kind, the
            // operands then taken as strings below (RecordAsText: S + R, A = R; S - R E2015).
            if (kind != SyntaxKind.InKeyword && RecordAsText(binary, left, right, leftType!, rightType!) is { } text)
            {
                left = text.Left;
                leftType = text.LeftType;
                right = text.Right;
                rightType = text.RightType;
                a = TypeRelations.Root(leftType);
                b = TypeRelations.Root(rightType);
            }
            else
            {
                // A long string beside a record (a TGUID, an interface type's GUID, a record with operators or without) is
                // dcc64 37.0's E2010, the string's type named first, whatever the operator but in (TO-DO-PAS "Native Pascal:
                // E2010 for a String Beside a Record's Operator"): S = G, G = S, S + RD of an Implicit to Double; a short
                // string or a character E2015.
                if (kind != SyntaxKind.InKeyword && (IsLongString(a) || IsLongString(b))
                    && MismatchedOperands(op, kind, leftType!, rightType!, !left.IsConstant, operands) is { } stringBeside)
                    return stringBeside;
                return OperatorNotApplicable(op);
            }
        }
        if ((a.TypeKind == TypeKind.Nil) != (b.TypeKind == TypeKind.Nil)
            && NilOperand(op, kind, a.TypeKind == TypeKind.Nil ? b : a, a.TypeKind == TypeKind.Nil ? null : leftType) is { } refused)
            return refused;
        if (OpenCharsBeside(binary, kind, a, b, leftType!, rightType!) is { } openChars) return openChars;
        if (CharArrayOperatorRefused(kind, a, b)) return OperatorNotApplicable(op);
        if (CharArrayBeside(op, kind, a, b) is { } besideArray) return besideArray;
        if (VariantBesideChars(op, kind, leftType!, rightType!) is { } besideChars) return besideChars;
        if (VariantBesideOthers(op, kind, leftType!, rightType!) is { } besideOther) return besideOther;
        if (StaticArrayBeside(op, kind, leftType!, a, b) is { } staticArray) return staticArray;
        // An operation on a variant is of its first variant operand's type, an OleVariant's where the left one is an OleVariant
        // or the right one is and the left one is no variant, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: Operators on
        // OleVariants as dcc64's"); the lowering converts the other operand to it (Lowerer.Variants.cs, VariantBinary).
        if (a.TypeKind == TypeKind.Variant || b.TypeKind == TypeKind.Variant)
            return ExpressionInfo.OfValue(IsComparison(kind) || kind == SyntaxKind.InKeyword ? Types.Boolean : a.TypeKind == TypeKind.Variant ? a : b);

        if (kind == SyntaxKind.InKeyword)
        {
            if (b.TypeKind != TypeKind.Set || !IsOrdinalType(leftType)) return OperatorNotApplicable(op);
            if (b.ElementType is { } element && !TypeRelations.AreCompatible(leftType!, element))
            {
                var memberName = MemberName(binary.Left, left);
                Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, memberName, SetElementName(element)));
                return Failed;
            }
            WarnWideCharIn(op, leftType!);
            return ExpressionInfo.OfValue(Types.Boolean);
        }
        if (IsComparison(kind) && a.TypeKind == TypeKind.Integer && b.TypeKind == TypeKind.Integer) WarnIntegerComparison(binary, left, right, leftType!, rightType!);
        // A WideChar constant above #$FF beside an AnsiChar: compared as the AnsiChar it narrows to (A = #$20AC as A = #128,
        // A = KE of KE = #$20AC as A = #172), E2015 where it loses information (A = #300, A = KC), as dcc64 37.0 compares it
        // (NarrowedWideChar; TO-DO-PAS "Native Pascal: Character Constants Beyond Their Type as dcc64 Reports Them").
        if (IsComparison(kind) && (WideCharBeyondAnsi(binary.Right, right, leftType!) || WideCharBeyondAnsi(binary.Left, left, rightType!)))
            return OperatorNotApplicable(op);
        // An AnsiChar and a Char compared, neither a constant (A = C, A < KW of KW: Char = 'w'): E2015, as dcc64 37.0 refuses
        // them; a constant beside the other converts (A = 'x', C = AnsiChar('x')) (OtherCharacterSize; TO-DO-PAS "Native
        // Pascal: E2010 for a Char Variable Given to an AnsiChar").
        if (IsComparison(kind) && a.TypeKind == TypeKind.Char && b.TypeKind == TypeKind.Char && !left.IsConstant && OtherCharacterSize(leftType!, right, rightType!))
            return OperatorNotApplicable(op);
        // An AnsiChar constant of #128 to #255 beside a WideChar: compared as the Char the ANSI code page makes of it (C = #128
        // as C = '€'), a constant's name as its byte's code (C = K of K = #128 as C = #$80), as dcc64 37.0 compares it (WidenToChar).
        if (IsComparison(kind) && a.TypeKind == TypeKind.Char && b.TypeKind == TypeKind.Char)
        {
            WidenToChar(binary.Right, leftType!, right);
            WidenToChar(binary.Left, rightType!, left);
        }
        // S + #300, S = #300 of an AnsiString: W1062 (WarnNarrowedOperand).
        if ((IsComparison(kind) || kind == SyntaxKind.PlusToken) && TypeRelations.IsTextual(a) && TypeRelations.IsTextual(b))
            WarnNarrowedOperand(binary, left, right, leftType!, rightType!);
        // KW = A1, KW = P, KW + P of a KW = #300: W1062 twice (WarnNarrowedBesideChars).
        if (IsComparison(kind) || kind == SyntaxKind.PlusToken) WarnNarrowedBesideChars(binary, left, right, leftType!, rightType!);
        // S = A, A = U, W = A, A = CA: the operands' W1057 and W1058 as + would join them (JoinedType, WarnJoined), as dcc64
        // 37.0 warns of a comparison's (TO-DO-PAS "Native Pascal: W1057 for a Comparison of Strings of Two Kinds", its probes
        // of each string, character, character array and character pointer type compared with each by =, <> and <).
        if (IsComparison(kind) && JoinedType(JoinOperandOf(binary.Left, left, leftType!), JoinOperandOf(binary.Right, right, rightType!)) is { } compared)
            WarnJoined(binary, left, right, leftType!, rightType!, compared.Type);
        if (IsComparison(kind)) return TypeComparison(op, kind, leftType!, rightType!, a, b, !left.IsConstant, operands);

        bool integers = a.TypeKind == TypeKind.Integer && b.TypeKind == TypeKind.Integer;
        bool numbers = TypeRelations.IsNumeric(a) && TypeRelations.IsNumeric(b);
        if (integers && kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken or SyntaxKind.DivKeyword or SyntaxKind.ModKeyword
            or SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword or SyntaxKind.ShlKeyword or SyntaxKind.ShrKeyword)
            return IntegerOperation(kind, IntegerOperandOf(binary.Left, left, leftType!), IntegerOperandOf(binary.Right, right, rightType!), binary);
        switch (kind)
        {
            case SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken:
                if (numbers) return ExpressionInfo.OfValue(a.Name == "Currency" && b.Name == "Currency" ? a : Types.Extended);
                if (a.TypeKind == TypeKind.Set && b.TypeKind == TypeKind.Set)
                    return TypeRelations.AreCompatible(a, b) ? ExpressionInfo.OfValue(a.ElementType is null ? rightType : leftType) : IncompatibleSets(binary, right, leftType!, rightType!, a, b);
                if (kind == SyntaxKind.PlusToken && ShortJoin(binary, left, right, leftType!, rightType!) is { } shortJoin) return shortJoin;
                // Of a PChar, a PAnsiChar or an array of characters, and of strings and characters: their operands' W1057 and
                // W1058, a join of bytes typed a string recorded (WarnJoined).
                if (kind == SyntaxKind.PlusToken && TypeChars(op, leftType!, rightType!) is { } joined)
                {
                    if (!joined.IsError && joined.Type is { } charsType) WarnJoined(binary, left, right, leftType!, rightType!, charsType);
                    return joined;
                }
                if (kind == SyntaxKind.PlusToken && TypeRelations.IsTextual(a) && TypeRelations.IsTextual(b))
                {
                    var joinedType = JoinedStringType(leftType!, rightType!, left, right);
                    WarnJoined(binary, left, right, leftType!, rightType!, joinedType);
                    return ExpressionInfo.OfValue(joinedType);
                }
                if (kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken && PointerArithmetic(binary, a, b, leftType!, rightType!) is { } pointer) return pointer;
                if (StaticArrayBesideScalar(op, kind, a, b) is { } besideScalar) return besideScalar;
                // Two dynamic arrays of one type joined, or one and the elements of [A, B] (Delphi XE7's +); two of other types
                // E2010 (OneDynamicArrayType).
                if (kind == SyntaxKind.PlusToken && a.TypeKind == TypeKind.DynamicArray && b.TypeKind == TypeKind.DynamicArray)
                    return OneDynamicArrayType(leftType!, rightType!) ? ExpressionInfo.OfValue(leftType) : Incompatible(op, leftType!, rightType!);
                if (kind == SyntaxKind.PlusToken && a.TypeKind == TypeKind.DynamicArray && binary.Right is SetConstructorSyntax)
                    return ExpressionInfo.OfValue(leftType);
                if (kind == SyntaxKind.PlusToken && b.TypeKind == TypeKind.DynamicArray && binary.Left is SetConstructorSyntax)
                    return ExpressionInfo.OfValue(rightType);
                break;
            case SyntaxKind.SlashToken:
                if (numbers) return ExpressionInfo.OfValue(Types.Extended);
                break;
            case SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword:
                if (a.TypeKind == TypeKind.Boolean && b.TypeKind == TypeKind.Boolean) return ExpressionInfo.OfValue(Types.Boolean);
                break;
        }
        bool textual = TypeRelations.IsTextual(a) && TypeRelations.IsTextual(b);
        if (!(numbers || textual) && MismatchedOperands(op, kind, leftType!, rightType!, !left.IsConstant, operands) is { } mismatched) return mismatched;
        if (a.TypeKind != b.TypeKind && !(numbers || textual)) return Incompatible(op, leftType!, rightType!, operands);
        return OperatorNotApplicable(op);
    }

    /// <summary>
    /// An interface type's name as an operand of a binary operator (not is or as): its GUID, a value of System's TGUID, whose
    /// operators = and <> compare it (the lowering's InterfaceGuid), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A TGUID
    /// Compared With an Interface Type": IID = IFoo, IFoo = IBar); E2232 at one without a GUID, where dcc64 reports it, and
    /// any other operand beside it E2015, as a record's; null for an operand that is not an interface type's name.
    /// </summary>
    ExpressionInfo? GuidOperand(ExpressionSyntax syntax, ExpressionInfo operand)
    {
        if (!operand.IsType || IsUnknownType(operand.Type) || TypeRelations.Root(operand.Type!) is not { TypeKind: TypeKind.Interface } root) return null;
        if (!HasGuid(root))
        {
            Report(syntax, (s, t) => BindingErrors.NoInterfaceIdentification(s, t, root.Name));
            return Failed;
        }
        return ExpressionInfo.OfValue(SystemType("TGUID"));
    }

    /// <summary>
    /// A Char's value before in that the in takes, a constant's too ('a' in S, C in AS of a set of AnsiChar, C in ['a'], C in
    /// [C]): W1050, as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: W1050 as dcc64 Gives It"); an AnsiChar's nothing.
    /// </summary>
    void WarnWideCharIn(SyntaxToken op, TypeSymbol leftType)
    {
        if (TypeRelations.Root(leftType) is { TypeKind: TypeKind.Char, Size: not 1 }) Report(op, BindingErrors.WideCharReducedInSet);
    }

    /// <summary>
    /// + - * or a comparison of a set and a bracketed list whose elements are not all constants, which the binder does not
    /// type (SetOf), or of two such lists, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: A Set Beside a Bracketed List
    /// of Incompatible Elements", its probes): E2010 where their element types are incompatible (ListElementType), naming
    /// the left operand's and the right's, a set's by its element type (SetElementName), a list's of an integer type
    /// 'Integer' (CS + [I] and CS + [W] 'AnsiChar' and 'Integer', [I] + CS 'Integer' and 'AnsiChar', BS + [C] 'Byte' and
    /// 'AnsiChar', [Red] + [I] 'TColor' and 'Integer', ES >= [I], ES - [SE] + [I]), a comparison then failed, an operation
    /// of the operand whose element type holds more values, the left's where they hold as many (SetElementCount), which its
    /// context checks, its errors then left out within 10 columns and counted (TO-DO-PAS "Native Pascal: Errors Counted
    /// Toward the Limit Beside a Set's Bracketed List, as dcc64", its probes of each repeated 60 times: Es := Es + [J], Es :=
    /// [J] + Es and TakeSet(Es + [J]) of a set of an enumeration two errors toward the limit, BS := Es + [J] of a set of Byte
    /// one, Es := Es + [C] two, CS := Es + [C] one, Es := Es + [B] one); of compatible ones a comparison's Boolean, an
    /// operation's the set's type. Null for two compatible lists, and where neither side is such a list or an element type
    /// is not known.
    /// </summary>
    ExpressionInfo? SetBesideList(BinaryExpressionSyntax binary, SyntaxKind kind, TypeSymbol? leftType, TypeSymbol? rightType)
    {
        TypeSymbol? Element(ExpressionSyntax side, TypeSymbol? type) =>
            type is null ? ListElementType(side) : TypeRelations.Root(type) is { TypeKind: TypeKind.Set, ElementType: { } element } ? element : null;
        var leftElement = Element(binary.Left, leftType);
        var rightElement = Element(binary.Right, rightType);
        if (leftElement is null || rightElement is null) return null;
        // A list of 8-byte integers is dcc64's E2001, which npas does not report (TO-DO-PAS "Native Pascal: An 8-Byte Integer
        // in a Set Constructor").
        static bool Wide(TypeSymbol element) => IsIntegerType(element) && Conversions.IntegerSizeAndSign(element).Size == 8;
        if (leftType is null && Wide(leftElement) || rightType is null && Wide(rightElement)) return null;
        if (!TypeRelations.AreCompatible(leftElement, rightElement))
        {
            string Name(TypeSymbol element, bool list) => list && IsIntegerType(element) ? "Integer" : SetElementName(element);
            string leftName = Name(leftElement, leftType is null), rightName = Name(rightElement, rightType is null);
            Report(binary.OperatorToken, (s, t) => BindingErrors.IncompatibleTypes(s, t, leftName, rightName));
            if (IsComparison(kind)) return Failed;
            return ExpressionInfo.OfValue(SetElementCount(rightElement) > SetElementCount(leftElement)
                ? rightType ?? SetTypeOf(rightElement) : leftType ?? SetTypeOf(leftElement));
        }
        if (IsComparison(kind)) return ExpressionInfo.OfValue(Types.Boolean);
        return leftType is not null ? ExpressionInfo.OfValue(leftType) : rightType is not null ? ExpressionInfo.OfValue(rightType) : null;
    }

    /// <summary>How many values a set's element type holds, as many as a set holds at most for a type of 256 or more (SetBesideList, IncompatibleSets).</summary>
    static int SetElementCount(TypeSymbol element)
    {
        var root = TypeRelations.Root(element);
        return root.TypeKind switch
        {
            TypeKind.Boolean => 2,
            TypeKind.Enumeration => Math.Min(256, root.EnumMembers.Count),
            _ => 256,
        };
    }

    /// <summary>
    /// + - * of two sets whose element types are incompatible: E2010 (Incompatible), then of the set whose element type holds
    /// more values, the left's where they hold as many or the right is a bracketed list of character constants
    /// (SetElementCount), which its context checks, its errors then left out within 10 columns and counted (TO-DO-PAS "Native
    /// Pascal: Errors Counted Toward the Limit Beside a Set's Bracketed List, as dcc64", its probes of each repeated 60 times:
    /// Es := Es + CS of a set of an enumeration and one of AnsiChar two errors toward the limit, CS := Es + CS one; Es := Es +
    /// [1] two, BS := Es + [1] of a set of Byte one; Es := Es + ['a'] one, BS := Es + ['a'] two; Es := [ea, eb] + [J, ea],
    /// Es := Es + [C, ea] and Es := Es + [ea] + [J] + [eb] three, BS := [ea, eb] + [J, ea] two).
    /// </summary>
    ExpressionInfo IncompatibleSets(BinaryExpressionSyntax binary, ExpressionInfo right, TypeSymbol leftType, TypeSymbol rightType, TypeSymbol a, TypeSymbol b)
    {
        Incompatible(binary.OperatorToken, leftType, rightType);
        bool charConstants = right.IsConstant && WithoutParentheses(binary.Right) is SetConstructorSyntax
            && b.ElementType is { } listed && TypeRelations.Root(listed).TypeKind == TypeKind.Char;
        bool rightHoldsMore = a.ElementType is { } leftElement && b.ElementType is { } rightElement
            && SetElementCount(rightElement) > SetElementCount(leftElement);
        return ExpressionInfo.OfValue(rightHoldsMore && !charConstants ? rightType : leftType);
    }

    /// <summary>
    /// The element type of a bracketed list whose elements are not all constants (SetOf types none): its elements' type where
    /// all are of ordinal types compatible with each other, the first's ([C, 'a'] Char, [I] Integer); of + - * of sets one
    /// of which is such a list, its own or the other set's ([C] + ['a']); else null.
    /// </summary>
    TypeSymbol? ListElementType(ExpressionSyntax syntax)
    {
        if (WithoutParentheses(syntax) is BinaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken } joined)
        {
            TypeSymbol? SideElement(ExpressionSyntax side) =>
                compilation.GetType(side) is { } sideType ? TypeRelations.Root(sideType) is { TypeKind: TypeKind.Set, ElementType: { } held } ? held : null : ListElementType(side);
            return SideElement(joined.Left) ?? SideElement(joined.Right);
        }
        if (WithoutParentheses(syntax) is not SetConstructorSyntax list || list.Elements.Count == 0) return null;
        TypeSymbol? element = null;
        foreach (var item in list.Elements)
            foreach (var bound in item is RangeExpressionSyntax range ? new[] { range.Low, range.High } : new[] { item })
            {
                if (compilation.GetType(bound) is not { } type || !IsOrdinalType(type)) return null;
                if (element is null) element = type;
                else if (!TypeRelations.AreCompatible(element, type)) return null;
            }
        return element;
    }

    /// <summary>
    /// The type of a bracketed list's first element (a range's low bound), or of the list leftmost in + - * of lists ([C, V] +
    /// [I]), as its binding recorded it; null for another expression and an empty list.
    /// </summary>
    TypeSymbol? FirstListElementType(ExpressionSyntax syntax)
    {
        var inner = WithoutParentheses(syntax);
        if (inner is BinaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken } joined)
            return FirstListElementType(joined.Left);
        if (inner is not SetConstructorSyntax list || list.Elements.Count == 0) return null;
        var first = list.Elements[0];
        return compilation.GetType(first is RangeExpressionSyntax range ? range.Low : first);
    }

    /// <summary>
    /// Whether a WideChar constant above #$FF compared with a value of an AnsiChar type loses information narrowed to an
    /// AnsiChar (NarrowedWideChar), which dcc64 37.0 refuses (E2015); one that does not is recorded as the AnsiChar it narrows
    /// to, so that the lowering compares it.
    /// </summary>
    bool WideCharBeyondAnsi(ExpressionSyntax syntax, ExpressionInfo operand, TypeSymbol other)
    {
        if (NarrowedWideChar(syntax, other, operand, out bool lost, out _) is not { } narrowed) return false;
        if (!lost) compilation.Record(syntax, operand.Type, narrowed);
        return lost;
    }

    /// <summary>
    /// dcc64 37.0's error for a binary operator's operands of different kinds (TO-DO-PAS "Native Pascal: E2008 for a
    /// Character Plus an Integer", its probes; the corpus's OperandKindErrors): a long string beside a value that is no
    /// string or character E2010, naming the string's type first (I + S, S - I and I = S 'string' and 'Integer'); an object
    /// beside a value of the kinds below E2015; of those kinds (integers, reals, characters, Booleans, enumerations, sets,
    /// pointers, interfaces, class references, short strings), + and the comparisons E2008 ('a' + 1, Red + 1, C = 1, I +
    /// ST, C + P), an integer beside a pointer E2015 (I = P), another operator E2015 (C - 1, E and 1, ST * I); + of two
    /// Booleans or two enumerations E2008 too (B + B, Red + Red). Null for other operands, which E2010 or E2015 reports.
    /// The long string's E2010 is followed by W1058 where it is the left operand and no constant (leftVariable), as dcc64
    /// warns (StringCastWarned). The other operand is named as a value (Incompatible's operands: C + 0 = S 'string' and
    /// 'Integer'). A dynamic array beside a value of another kind is DynamicArrayBeside's.
    /// </summary>
    ExpressionInfo? MismatchedOperands(SyntaxToken op, SyntaxKind kind, TypeSymbol leftType, TypeSymbol rightType, bool leftVariable = false, Operands? operands = null)
    {
        var a = TypeRelations.Root(leftType);
        var b = TypeRelations.Root(rightType);
        if (IsLongString(a) && !TypeRelations.IsTextual(b))
        {
            var refused = Incompatible(op, leftType, rightType, operands);
            if (leftVariable) StringCastWarned(op, kind, leftType);
            return refused;
        }
        if (IsLongString(b) && !TypeRelations.IsTextual(a)) return Incompatible(op, rightType, leftType, operands);
        if (DynamicArrayBeside(op, kind, a, b) is { } beside) return beside;
        if (a.TypeKind == b.TypeKind)
        {
            if (kind != SyntaxKind.PlusToken || a.TypeKind is not (TypeKind.Boolean or TypeKind.Enumeration)) return null;
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        if (a.TypeKind == TypeKind.Class && IsSimpleOperand(b) || b.TypeKind == TypeKind.Class && IsSimpleOperand(a)) return OperatorNotApplicable(op);
        if (!IsSimpleOperand(a) || !IsSimpleOperand(b)) return null;
        if (kind != SyntaxKind.PlusToken && !IsComparison(kind)) return OperatorNotApplicable(op);
        if (a.TypeKind == TypeKind.Pointer && b.TypeKind == TypeKind.Integer || b.TypeKind == TypeKind.Pointer && a.TypeKind == TypeKind.Integer) return OperatorNotApplicable(op);
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    /// <summary>A type's root of the kinds dcc64 37.0 refuses beside another of them with E2008 or E2015 (MismatchedOperands).</summary>
    static bool IsSimpleOperand(TypeSymbol root) => root.TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Char or TypeKind.Boolean
        or TypeKind.Enumeration or TypeKind.Set or TypeKind.Pointer or TypeKind.Interface or TypeKind.ClassReference || TypeRelations.IsShortString(root);

    /// <summary>
    /// A dynamic array beside a value of another kind, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Dynamic Array
    /// Beside a Value of Another Kind", its probes): + and the comparisons E2008 beside an integer, a real, a character, a
    /// Boolean, an enumeration, a set, a static array, an open array, an array of const, an interface, a pointer, a class
    /// reference, a short string, nil (DA + nil) and the constants of those (DA + 1, Red = DA), E2015 beside an object;
    /// every other operator E2015 (DA - I, DA and B, DA * ST). Null where neither or both operands are dynamic arrays, for
    /// the comparisons beside a pointer or nil (TypeComparison's: DA = P, DA = nil; OrderedReferences' DA &lt; P), and beside
    /// any other kind (a long string's E2010, a record's, a variant's and a procedure's checks).
    /// </summary>
    ExpressionInfo? DynamicArrayBeside(SyntaxToken op, SyntaxKind kind, TypeSymbol a, TypeSymbol b)
    {
        bool left = a.TypeKind == TypeKind.DynamicArray;
        if (left == (b.TypeKind == TypeKind.DynamicArray)) return null;
        var other = left ? b : a;
        bool comparison = IsComparison(kind);
        if (comparison && other.TypeKind is TypeKind.Pointer or TypeKind.Nil) return null;
        if (!IsSimpleOperand(other) && other.TypeKind is not (TypeKind.Array or TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.Class or TypeKind.Nil))
            return null;
        if (other.TypeKind == TypeKind.Class || kind != SyntaxKind.PlusToken && !comparison) return OperatorNotApplicable(op);
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    /// <summary>
    /// Whether two dynamic arrays are of one type, as dcc64 37.0 compares and joins them (TO-DO-PAS "Native Pascal: Dynamic
    /// Arrays Compared With Another Dynamic Array Type and a Typed Pointer", its probes): one type, an alias's too (DA = DM),
    /// two declared together, or a generic type's and an anonymous one or another generic type's of the same element type
    /// (G = AN; TypeRelations.SameDynamicArray), as an assignment takes them; not two declared types (TArr and TArr2, a
    /// distinct copy) nor two anonymous ones declared apart, whatever their element types.
    /// </summary>
    static bool OneDynamicArrayType(TypeSymbol leftType, TypeSymbol rightType) => leftType == rightType || TypeRelations.SameDynamicArray(leftType, rightType);

    /// <summary>
    /// Whether = or &lt;&gt; compares a dynamic array with another dynamic array type's (OneDynamicArrayType) or with a typed
    /// pointer (DA = PI, PC = DA, DA = PB), which dcc64 37.0 refuses with E2010 naming the left operand's type and the
    /// right's, E2008 for two of one name (Incompatible: AN = AN2); an untyped pointer and nil it compares (DA = P, DA = @I).
    /// </summary>
    static bool OtherDynamicArray(TypeSymbol leftType, TypeSymbol rightType)
    {
        var a = TypeRelations.Root(leftType);
        var b = TypeRelations.Root(rightType);
        if (a.TypeKind == TypeKind.DynamicArray && b.TypeKind == TypeKind.DynamicArray) return !OneDynamicArrayType(leftType, rightType);
        return a.TypeKind == TypeKind.DynamicArray && b is { TypeKind: TypeKind.Pointer, ElementType: not null }
            || b.TypeKind == TypeKind.DynamicArray && a is { TypeKind: TypeKind.Pointer, ElementType: not null };
    }

    /// <summary>A long string (string, UnicodeString, WideString, AnsiString and its kin), no short string.</summary>
    static bool IsLongString(TypeSymbol root) => root is { TypeKind: TypeKind.String, MaxLength: null };

    /// <summary>
    /// W1058 after a long string's E2010 beside a value that is no string or character (MismatchedOperands), as dcc64 37.0
    /// warns (TO-DO-PAS "Native Pascal: E2010 for a String Beside a Record's Operator", its probes): where the string is
    /// the left operand of + or a comparison, of a UTF-16 string type (string, UnicodeString, WideString; not AnsiString),
    /// and no constant (a typed constant is none): S = I, S + O, S < G, TS = I; not S - I, S * I, KS = I, 'ab' = I, I = S.
    /// </summary>
    void StringCastWarned(SyntaxToken op, SyntaxKind kind, TypeSymbol leftType)
    {
        if (!(kind == SyntaxKind.PlusToken || IsComparison(kind))) return;
        if (TypeRelations.Root(leftType) is not { TypeKind: TypeKind.String, MaxLength: null, CodePage: null }) return;
        Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, TypeRelations.DisplayName(leftType), "ShortString"));
    }

    /// <summary>
    /// W1058 ('string' to 'ShortString') where dcc64 37.0 converts the left operand of + or a comparison to a short string,
    /// as its probes show (TO-DO-PAS "Native Pascal: W1058 Before E2008 of a Char Compared With a Number"), before the
    /// operator's own diagnostics: a character of a UTF-16 character type (Char, WideChar, a subrange of one) that is no
    /// constant (a typed constant is none) beside a value that is no string, character, PChar, variant, object or record,
    /// or beside an operand in error (Ch = C + 0, Ch = 1.5, Ch + E, Ch = P, Ch = DA, Ch = nil, Ch = PR and Ch = Missing,
    /// E2008 or E2003 beside it; Ch = PA and Ch = AA of an array of AnsiChar legal; not Ch - I, Ch = O and Ch = RC, E2015,
    /// nor Ch = SS, Ch = PC, AC = I, KC = I, I = Ch); a long string beside an operand in error as StringCastWarned warns
    /// beside a value (S = I + Ch: E2008, then W1058). A constant of a UTF-16 character type that the ANSI code page does
    /// not hold (AnsiCodePage.Narrow) is W1062 at the constant instead, as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: W1058
    /// Before E2008 of a Char Beside nil": KW = nil, #300 + nil, KW = 1, KW + 1 of a KW = #300; not #200, #$20AC, nil = KW).
    /// Such a character as the right operand beside an array of AnsiChar or a PAnsiChar is W1058 at it too (A1 + C, P = C,
    /// A1 + KTW of a typed constant), as dcc64 37.0 converts it (TO-DO-PAS "Native Pascal: W1058 Alone for a Char Joined
    /// With an Array of AnsiChar", its probes: on the line of the Char).
    /// </summary>
    void CastWarnedBeside(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right)
    {
        var op = binary.OperatorToken;
        var kind = op.Kind;
        if (kind != SyntaxKind.PlusToken && !IsComparison(kind) || left.IsError || left.IsType || left.Type is not { } leftType) return;
        if (TypeRelations.Root(leftType) is not { TypeKind: TypeKind.Char, Size: not 1 })
        {
            if (right.IsError && !left.IsConstant) StringCastWarned(op, kind, leftType);
            else if (!right.IsConstant && !right.IsType && right.Type is { } besideType
                && TypeRelations.Root(besideType) is { TypeKind: TypeKind.Char, Size: not 1 }
                && (TypeRelations.TextArrayElement(leftType) ?? TypeRelations.CharPointerElement(leftType)) is { Size: 1 } && !BeyondShortChars(leftType))
                Report(binary.Right, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "string", "ShortString"));
            return;
        }
        bool lost = false;
        if (left.Value is char wide && wide > 0xFF) AnsiCodePage.Narrow(wide, out lost);
        if (left.IsConstant && !lost) return;
        bool converted;
        if (right.IsError) converted = true;
        else if (right.IsType) converted = false;
        else if (right.Type is { } rightType)
        {
            var other = TypeRelations.Root(rightType);
            converted = other.TypeKind is not (TypeKind.String or TypeKind.Char or TypeKind.Variant or TypeKind.Class or TypeKind.Record
                or TypeKind.TypeParameter or TypeKind.Error) && TypeRelations.CharPointerElement(other) is not { Size: not 1 };
        }
        // A procedure's name or call, no value, as a value of another kind (Ch = Q, E2008 after it; ProcedureValueOf).
        else converted = ProcedureValueOf(binary.Right, right) == ProcedureValue.NoValue;
        if (!converted) return;
        // A constant beside a static array of characters or a character pointer is left to their own checks (NarrowJoined).
        if (left.IsConstant && right.Type is { } beside && (TypeRelations.TextArrayElement(beside) is not null || TypeRelations.CharPointerElement(beside) is not null)) return;
        if (left.IsConstant) Report(binary.Left, BindingErrors.NarrowedWideString);
        else Report(op, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "string", "ShortString"));
    }

    /// <summary>
    /// A comparison: of compatible operands (E2010, naming operands as values), ordered where the type is (sets compare by
    /// inclusion, others only for equality).
    /// </summary>
    ExpressionInfo TypeComparison(SyntaxToken op, SyntaxKind kind, TypeSymbol leftType, TypeSymbol rightType, TypeSymbol a, TypeSymbol b, bool leftVariable = false, Operands? operands = null)
    {
        if (TypeChars(op, leftType, rightType) is { } chars) return chars;
        bool equality = kind is SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken;
        // A long string beside a class reference is E2010 as beside other values (MismatchedOperands), before a class
        // reference's own checks: S = C and S < C 'string' and 'TCls', with W1058 (dcc64 37.0's probes).
        if (a.TypeKind == TypeKind.ClassReference && IsLongString(b) || b.TypeKind == TypeKind.ClassReference && IsLongString(a))
            return MismatchedOperands(op, kind, leftType, rightType, leftVariable, operands) ?? Incompatible(op, leftType, rightType, operands);
        // A class reference, a class's name too, as dcc64 37.0 compares one (TO-DO-PAS "Native Pascal: A Class Reference of
        // a Descendant's Class Reference Type"): for equality with another of a class one descends from the other's, with
        // nil and with an untyped Pointer; E2010 for another class reference and a typed pointer, E2015 for an object,
        // E2008 for any other value and for an order, of those two too (C < C3, C < PI; TO-DO-PAS "Native Pascal: Pointers
        // Ordered as dcc64 Refuses Them").
        if (a.TypeKind == TypeKind.ClassReference || b.TypeKind == TypeKind.ClassReference)
        {
            var other = a.TypeKind == TypeKind.ClassReference ? b : a;
            if (other.TypeKind == TypeKind.Class) return OperatorNotApplicable(op);
            if (equality && (other.TypeKind == TypeKind.ClassReference && !TypeRelations.AreCompatible(leftType, rightType) || other is { TypeKind: TypeKind.Pointer, ElementType: not null }))
                return Incompatible(op, leftType, rightType);
            if (equality && other.TypeKind is TypeKind.ClassReference or TypeKind.Pointer or TypeKind.Nil) return ExpressionInfo.OfValue(Types.Boolean);
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        // An interface compared for equality with an object, of a class that implements it or not (I = O, O <> I, U = TFoo.Create):
        // E2015, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2015 for an Interface Compared With an Object"); either
        // beside nil is compared, and an order of them is OrderedReferences' E2015.
        if (equality && (a.TypeKind == TypeKind.Interface && b.TypeKind == TypeKind.Class || a.TypeKind == TypeKind.Class && b.TypeKind == TypeKind.Interface))
            return OperatorNotApplicable(op);
        // An interface compared for equality with a pointer, typed or not, either way round (I = P, P <> I, I = PI, I = @X,
        // I = PC): E2010 naming both ('IFoo' and 'Pointer', 'IFoo' and 'PWideChar'), as dcc64 37.0 reports it (TO-DO-PAS
        // "Native Pascal: E2010 for an Interface Compared With a Pointer"); an untyped Pointer's constant nil (Pointer(nil),
        // Pointer(0)) is compared as nil, and an order of them is OrderedReferences' E2008.
        if (equality && (a.TypeKind == TypeKind.Interface && b.TypeKind == TypeKind.Pointer || a.TypeKind == TypeKind.Pointer && b.TypeKind == TypeKind.Interface)
            && !(operands is { } given && IsUntypedNilConstant(a.TypeKind == TypeKind.Pointer ? given.Left : given.Right)))
            return Incompatible(op, leftType, rightType);
        bool references = TypeRelations.AcceptsNil(a) && TypeRelations.AcceptsNil(b);
        // A dynamic array compared for equality with an interface (E2008) or an object (E2015) (DynamicArrayBeside), with
        // another dynamic array type's or a typed pointer E2010 (OtherDynamicArray).
        if (references && equality && DynamicArrayBeside(op, kind, a, b) is { } beside) return beside;
        if (references && equality && OtherDynamicArray(leftType, rightType)) return Incompatible(op, leftType, rightType);
        if (references && equality && OtherTypedPointers(op, leftType, rightType) is { } pointers) return pointers;
        if (references && equality && UnrelatedReferences(a, b)) return Incompatible(op, leftType, rightType);
        if (references && !equality) return OrderedReferences(op, a, b);
        // Two files compared, of one type or not (F = G of file, F < T of file and Text): E2008, as dcc64 37.0 reports it
        // (TO-DO-PAS "Native Pascal: System.file as the Untyped File Type", its probes).
        if (a.TypeKind == TypeKind.File && b.TypeKind == TypeKind.File)
        {
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        // Two static arrays, the left one no array of characters of its size's (CharArrayBeside): E2015 whatever their types
        // (B8 = W4, I2 = I3, CC = CC), as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: Character Arrays Compared With
        // Pointers and Each Other", its probes).
        if (a.TypeKind == TypeKind.Array && b.TypeKind == TypeKind.Array) return OperatorNotApplicable(op);
        if (!TypeRelations.AreCompatible(leftType, rightType) && !references)
            return MismatchedOperands(op, kind, leftType, rightType, leftVariable, operands) ?? Incompatible(op, leftType, rightType, operands);
        bool ordered = a.IsOrdinal || TypeRelations.IsNumeric(a) || TypeRelations.IsTextual(a);
        if (a.TypeKind == TypeKind.Set && kind is SyntaxKind.LessThanToken or SyntaxKind.GreaterThanToken) return OperatorNotApplicable(op);
        if (!equality && !ordered && a.TypeKind != TypeKind.Set) return OperatorNotApplicable(op);
        if (a.TypeKind is TypeKind.Array or TypeKind.Record) return OperatorNotApplicable(op);
        return ExpressionInfo.OfValue(Types.Boolean);
    }

    /// <summary>
    /// Whether two objects' classes, or two interfaces, compared for equality are unrelated: neither is the other nor descends
    /// from it, a distinct type (TDistinct = type TA, IADist = type IA) not descending from its original (InReferenceLine),
    /// which dcc64 37.0 refuses with E2010 naming both (Child = Other, IA = IB, IA = IDispatch, TA = TDistinct, two
    /// dispinterfaces; TO-DO-PAS "Native Pascal: Objects of Unrelated Classes Compared" and "Native Pascal: Two Dispinterfaces
    /// Compared and a Variant Assigned to a Dispinterface, E2010 as dcc64", their probes), and so is an object beside a typed
    /// pointer (O = PI). A dispinterface beside IInterface (IUnknown) or IDispatch, its reference an IDispatch's, is compared,
    /// as dcc64 compares it; so is C#'s System.Object.
    /// </summary>
    static bool UnrelatedReferences(TypeSymbol a, TypeSymbol b)
    {
        // An object beside a typed pointer (O = PI, PC = O): E2010 too; beside an untyped Pointer compared.
        if (a.TypeKind == TypeKind.Class && b is { TypeKind: TypeKind.Pointer, ElementType: not null, IsTypedAddress: false }
            || b.TypeKind == TypeKind.Class && a is { TypeKind: TypeKind.Pointer, ElementType: not null, IsTypedAddress: false })
            return true;
        if (a.TypeKind != b.TypeKind || a.TypeKind is not (TypeKind.Class or TypeKind.Interface) || a.IsValuesRoot || b.IsValuesRoot) return false;
        if (InReferenceLine(a, b) || InReferenceLine(b, a)) return false;
        return !(TypeLayout.IsDispinterface(a) && (TypeRelations.IsSystemIInterface(b) || TypeLayout.IsDispatch(b))
            || TypeLayout.IsDispinterface(b) && (TypeRelations.IsSystemIInterface(a) || TypeLayout.IsDispatch(a)));
    }

    /// <summary>
    /// Whether a class or an interface is another or descends from it as dcc64 37.0 compares them (UnrelatedReferences): as
    /// InClassLine takes a class, a distinct class's or a distinct interface's (IADist = type IA) parent its original's parent.
    /// </summary>
    static bool InReferenceLine(TypeSymbol type, TypeSymbol ancestor)
    {
        static bool Distinct(TypeSymbol current) => current.BaseType is not null && current.Declaration is TypeDeclarationSyntax { TypeKeyword: not null, Type: NameSyntax };
        int guard = 0;
        for (TypeSymbol? current = type; current is not null && guard < 256; guard++)
        {
            if (current == ancestor) return true;
            while (guard++ < 256 && Distinct(current)) current = current.BaseType!;
            current = current.BaseType;
        }
        return false;
    }

    /// <summary>Whether an operand is an untyped Pointer's constant nil (Pointer(nil), Pointer(0)), which dcc64 37.0 compares as nil.</summary>
    static bool IsUntypedNilConstant(ExpressionInfo operand) =>
        operand.IsConstant && operand.Value is NilValue && operand.Type is { } type && TypeRelations.Root(type) is { TypeKind: TypeKind.Pointer, ElementType: null };

    /// <summary>
    /// A comparison of integers not both constants, warned of as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: Warnings W1024
    /// and W1021"), learnt from its probes, at the right operand's last token, the line dcc64 gives; nothing beside an
    /// 8-byte operand; an operand of a subrange of its host type, the least of ShortInt, Byte, SmallInt, Word, Integer and
    /// Cardinal that holds its bounds (ComparedOperand). A value against a constant: W1021 where the comparison is false
    /// over the value's range, W1022 where it is true; the range of its type, from 0 where dcc64 takes it as unsigned (an
    /// Integer taken as unsigned, of unsigned operands or a subrange from 0: B + 1 < 0 is W1021, R > 70000 of a subrange
    /// 0..70000 none) and for a subrange from 0 of 2 bytes (0..300 < 0 and > 32767 W1021), not of 1 byte (0..10 < 0 none,
    /// > 127 W1021). Then W1023 where one operand is of an unsigned type and the other may be negative (of a signed type,
    /// neither taken as unsigned nor of a subrange from 0), of the unsigned one's size or less, or of any size beside a
    /// Cardinal-sized one (S > B, M > W, C > I, C > MaxInt; not M > B, C > B + 1, nor a subrange 0..10 beside a Byte); an
    /// untyped constant of its partner's type where that holds it (MaskOperand: C > -1 is of a ShortInt, I = 2147483648 of
    /// a Cardinal). A constant after a sign on the left, not in parentheses as a whole (-1 > Sm, -K > Sm, -(1) > Sh,
    /// -Byte(1) > Sm; not (-1) > Sm, 0 - 1 > Sm, Sm &lt; -1), as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: W1021 and
    /// W1022 for Comparisons With -2147483648", its probes): from -32768 to 0 beside a value of 2 bytes or fewer, W1023
    /// whatever their signs (-1 > Sm, -32768 > By, -K0 > Sh; -32769 > Sm, -1 > I none); -2147483648, the sign of a
    /// Cardinal's constant (-2147483648, -K2 of a K2 = 2147483648), nothing in an order and W1023 for = and &lt;&gt;, after
    /// the range's warnings (-2147483648 = I W1023 alone, -2147483648 = Sm W1021 and W1023; -2147483648 > I nothing, where
    /// (-2147483648) > I and I &lt; -2147483648 are W1021). Two constants each as a value of its type against the other,
    /// both warned of where both are (TO-DO-PAS "Native Pascal: W1022 for a Comparison of Constants, as dcc64", its probes):
    /// an untyped one of the least of ShortInt, Byte, SmallInt, Word, Integer and Cardinal that holds it, from 0 where it is
    /// 0 or more and of 2 bytes or more (5 > 200 W1021, 5 of a ShortInt; Low(Integer) &lt; 0 and MaxInt > 0 W1022; -1 &lt;
    /// 100 none; -1 &lt; 300 two W1022s and W1023; High(Byte) > 300 and KB = 300 of a Byte KB W1021; 1 > 2 none), W1023 as
    /// beside a value, a constant of 0 or more never negative (-1 &lt; 200, -1 &lt; 3000000000; not 3000000000 > 5).
    /// </summary>
    void WarnIntegerComparison(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right, TypeSymbol leftType, TypeSymbol rightType)
    {
        bool leftConstant = left.Value is long or ulong, rightConstant = right.Value is long or ulong;
        bool both = leftConstant && rightConstant;
        decimal? untypedLeft = both && compilation.IsUntypedConstant(binary.Left) ? OrdinalOf(left.Value) : null;
        decimal? untypedRight = both && compilation.IsUntypedConstant(binary.Right) ? OrdinalOf(right.Value) : null;
        var a = untypedLeft is { } lv ? OperandOfType(SmallestIntegerType(lv, lv), lv >= 0, lv) : ComparedOperand(binary.Left, left, leftType);
        var b = untypedRight is { } rv ? OperandOfType(SmallestIntegerType(rv, rv), rv >= 0, rv) : ComparedOperand(binary.Right, right, rightType);
        if (a.IsWide || b.IsWide) return;
        var at = binary.Right.LastToken()!;
        bool signedLeft = leftConstant && binary.Left is UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.MinusToken };
        decimal leftValue = signedLeft ? OrdinalOf(left.Value) ?? 0 : 0;
        bool cardinalSign = signedLeft && leftValue == int.MinValue;
        if (cardinalSign && binary.OperatorToken.Kind is not (SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken)) return;
        bool signWidened = cardinalSign || signedLeft && leftValue >= short.MinValue && leftValue <= 0 && b.Size <= 2;
        if (leftConstant != rightConstant)
            WarnRange(binary, leftConstant ? b : a, leftConstant ? rightType : leftType, null, OrdinalOf(leftConstant ? left.Value : right.Value)!.Value,
                leftConstant, at);
        else if (both)
        {
            WarnRange(binary, a, leftType, untypedLeft, OrdinalOf(right.Value)!.Value, false, at);
            WarnRange(binary, b, rightType, untypedRight, OrdinalOf(left.Value)!.Value, true, at);
        }
        var x = MaskOperand(a, b);
        var y = MaskOperand(b, a);
        bool MayBeNegative(IntegerOperand operand, TypeSymbol type) =>
            operand.Signed && !operand.Unsigned && !(type.TypeKind == TypeKind.Subrange && type.Low is { } least && least >= 0);
        bool Widened(IntegerOperand unsigned, IntegerOperand other, TypeSymbol otherType) =>
            !unsigned.Signed && MayBeNegative(other, otherType) && (unsigned.IsCardinal || other.Size <= unsigned.Size);
        if (signWidened || Widened(x, y, rightType) || Widened(y, x, leftType)) Report(at, BindingErrors.ComparingSignedAndUnsigned);
    }

    /// <summary>
    /// W1021 where a comparison of a value with a constant <paramref name="k"/> is false over the value's range, W1022 where
    /// it is true (WarnIntegerComparison); the value on the right where <paramref name="constantOnLeft"/>. An untyped
    /// constant's value (<paramref name="untyped"/>) has its type's range, from 0 where it is 0 or more and of 2 bytes or more.
    /// </summary>
    void WarnRange(BinaryExpressionSyntax binary, IntegerOperand value, TypeSymbol valueType, decimal? untyped, decimal k, bool constantOnLeft, SyntaxToken at)
    {
        decimal low = value.Type.Low is { } least ? least : 0;
        decimal high = value.Type.High is { } greatest ? greatest : 0;
        bool fromZero = untyped is { } own ? own >= 0 && value.Size >= 2
            : valueType.TypeKind == TypeKind.Subrange && valueType.Low is { } first && first >= 0 && value.Size >= 2;
        if ((untyped is null && value.Unsigned || !value.Signed || fromZero) && low < 0) low = 0;
        var kind = binary.OperatorToken.Kind;
        // The value on the left: 5 > B is B < 5.
        if (constantOnLeft)
            kind = kind switch
            {
                SyntaxKind.LessThanToken => SyntaxKind.GreaterThanToken,
                SyntaxKind.GreaterThanToken => SyntaxKind.LessThanToken,
                SyntaxKind.LessThanEqualsToken => SyntaxKind.GreaterThanEqualsToken,
                SyntaxKind.GreaterThanEqualsToken => SyntaxKind.LessThanEqualsToken,
                _ => kind,
            };
        bool outside = k < low || k > high;
        bool never = kind switch
        {
            SyntaxKind.EqualsToken => outside,
            SyntaxKind.LessThanGreaterThanToken => false,
            SyntaxKind.LessThanToken => k <= low,
            SyntaxKind.LessThanEqualsToken => k < low,
            SyntaxKind.GreaterThanToken => k >= high,
            _ => k > high,
        };
        bool always = kind switch
        {
            SyntaxKind.EqualsToken => false,
            SyntaxKind.LessThanGreaterThanToken => outside,
            SyntaxKind.LessThanToken => k > high,
            SyntaxKind.LessThanEqualsToken => k >= high,
            SyntaxKind.GreaterThanToken => k < low,
            _ => k <= low,
        };
        if (never) Report(at, BindingErrors.ComparisonAlwaysFalse);
        else if (always) Report(at, BindingErrors.ComparisonAlwaysTrue);
    }

    /// <summary>
    /// An integer comparison's operand as dcc64 37.0 takes it (WarnIntegerComparison): IntegerOperandOf's, but a subrange's
    /// of its host type, the least of ShortInt, Byte, SmallInt, Word, Integer and Cardinal that holds its bounds (0..10 and
    /// 100..127 a ShortInt, 0..200 a Byte, 0..300 a SmallInt, 0..70000 an Integer, 0..4000000000 a Cardinal).
    /// </summary>
    IntegerOperand ComparedOperand(ExpressionSyntax syntax, ExpressionInfo info, TypeSymbol type) =>
        type.TypeKind == TypeKind.Subrange && type.Low is { } low && type.High is { } high
            ? OperandOfType(SmallestIntegerType(low, high), low >= 0, null) : IntegerOperandOf(syntax, info, type);

    /// <summary>
    /// An order (&lt; &gt; &lt;= &gt;=) of two values of types that take nil, but a class reference's (TypeComparison's E2008),
    /// as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Pointers Ordered as dcc64 Refuses Them", its probes): pointers and
    /// nil ordered by their addresses where either is a char pointer (IsCharPointer) beside any pointer or nil (PC &lt; PI,
    /// Ptr &lt; PC, nil &lt; PC, PA &lt; PC), or where both move by an integer as PointerArithmetic moves them (a pointer type
    /// declared under {$POINTERMATH ON}, PByte, any typed pointer where {$POINTERMATH ON} is in force: PM &lt; PM2, PM &lt;
    /// PB), else E2015 (Ptr &lt; Ptr2, PI &lt; PI2, @P &lt;= @Q, PM &lt; PI, PM &lt; Ptr, Ptr &lt; nil, nil &lt; nil); an object
    /// beside any of them E2015 (O &lt; Ptr, PC &lt; O, O &lt; nil); an interface E2008 (I &lt; J, I &lt; nil, PI &lt; I, PC &lt;
    /// I); two dynamic arrays E2015, one beside a pointer or nil E2008 (A &lt; nil, PC &lt; A).
    /// </summary>
    ExpressionInfo OrderedReferences(SyntaxToken op, TypeSymbol a, TypeSymbol b)
    {
        if (a.TypeKind == TypeKind.Class || b.TypeKind == TypeKind.Class) return OperatorNotApplicable(op);
        bool arrays = a.TypeKind == TypeKind.DynamicArray || b.TypeKind == TypeKind.DynamicArray;
        if (a.TypeKind == TypeKind.Interface || b.TypeKind == TypeKind.Interface || arrays && a.TypeKind != b.TypeKind)
        {
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        bool pointerMath = op.Settings.Option("POINTERMATH") is "ON";
        bool Moves(TypeSymbol pointer) => pointer is { TypeKind: TypeKind.Pointer, ElementType: not null } && (pointerMath || pointer.PointerMath);
        if (a.TypeKind is TypeKind.Pointer or TypeKind.Nil && b.TypeKind is TypeKind.Pointer or TypeKind.Nil
            && (IsCharPointer(a) || IsCharPointer(b) || Moves(a) && Moves(b)))
            return ExpressionInfo.OfValue(Types.Boolean);
        return OperatorNotApplicable(op);
    }

    /// <summary>
    /// A static array beside a number, a Boolean or an enumeration in +, - or * that is no pointer arithmetic
    /// (PointerArithmetic): + E2008, - and * E2015, as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: Pointer Arithmetic
    /// as dcc64 Allows It", its probes: I0 + 1, 1 + A1, A0 + 1.5, A0 + I64 of an Int64, I0 + B; I0 - 1, A0 - I64, I0 * 2).
    /// Null for any other operands.
    /// </summary>
    ExpressionInfo? StaticArrayBesideScalar(SyntaxToken op, SyntaxKind kind, TypeSymbol a, TypeSymbol b)
    {
        static bool Scalar(TypeSymbol type) => type.TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Enumeration;
        if (!(a.TypeKind == TypeKind.Array && Scalar(b) || b.TypeKind == TypeKind.Array && Scalar(a))) return null;
        if (kind != SyntaxKind.PlusToken) return OperatorNotApplicable(op);
        Report(op, BindingErrors.IncompatibleTypesPlain);
        return Failed;
    }

    /// <summary>
    /// Whether a type's root is System's PChar (PWideChar) or PAnsiChar, which dcc64 37.0 orders beside any pointer: an
    /// alias or a distinct copy of one too (MarshaledString, type PChar), not a pointer to a character type a program
    /// declares, under {$POINTERMATH ON} too (OrderedReferences).
    /// </summary>
    bool IsCharPointer(TypeSymbol root) => root.TypeKind == TypeKind.Pointer && (root == SystemType("PChar") || root == SystemType("PAnsiChar"));

    /// <summary>
    /// Pointer arithmetic, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Pointer Arithmetic as dcc64 Allows It", its
    /// probes): a pointer type declared under <c>{$POINTERMATH ON}</c> (System's PChar, PAnsiChar, PByte, their aliases and
    /// distinct copies), any typed pointer where <c>{$POINTERMATH ON}</c> is in force, plus or minus an integer is the
    /// pointer, of its own type (DP + 1 of a type PChar a TDistinctPChar); an array of characters from 0 plus or minus an
    /// integer of 4 bytes or fewer is a PChar or a PAnsiChar (A0 + I, I + A0, A0 - 1), an Int64 beside it E2008 or E2015
    /// (StaticArrayBesideScalar). One minus another is their distance, a NativeInt, where either is a char pointer
    /// (IsCharPointer) or an array of characters from 0 and the other any pointer, nil or such an array (PC - PA, P - PC, PI
    /// - PC, nil - PC, PA - A0, A0 - P), or where both move (PB - PM, PM - PB), as OrderedReferences orders them; else E2015
    /// (P - P, PI - PI2, PM - PI, PB - P, PB - nil, A0 - A0). An open array of characters is such an array (A + 1, A - PC,
    /// OpenCharsBeside; TO-DO-PAS "Native Pascal: A + 1 of an Open Array of Char as a Pointer, as dcc64"), but beside one from
    /// 0 (A - A0, E2015). A pointer to a character type that a program declares (^Char, ^AnsiChar, ^WideChar, a pointer to a
    /// subrange of Char or to a character type of its own) moves only where <c>{$POINTERMATH ON}</c> is in force, E2015
    /// elsewhere. Null where it is not pointer arithmetic.
    /// </summary>
    ExpressionInfo? PointerArithmetic(BinaryExpressionSyntax binary, TypeSymbol a, TypeSymbol b, TypeSymbol leftType, TypeSymbol rightType)
    {
        bool pointerMath = binary.OperatorToken.Settings.Option("POINTERMATH") is "ON";
        bool minus = binary.OperatorToken.Kind == SyntaxKind.MinusToken;
        bool Movable(TypeSymbol pointer) => pointer.TypeKind == TypeKind.Pointer && pointer.ElementType is not null && (pointerMath || pointer.PointerMath);
        TypeSymbol? ArrayPointer(TypeSymbol array) => (TypeRelations.ZeroBasedCharElement(array) ?? TypeRelations.OpenCharElement(array)) is { } element
            ? SystemType(element.Size == 1 ? "PAnsiChar" : "PChar") : null;
        static bool SmallInteger(TypeSymbol type) => type.TypeKind == TypeKind.Integer && TypeLayout.Of(type).Size is <= 4;
        if (ArrayPointer(a) is { } arrayA && SmallInteger(b)) return ExpressionInfo.OfValue(arrayA);
        if (!minus && ArrayPointer(b) is { } arrayB && SmallInteger(a)) return ExpressionInfo.OfValue(arrayB);
        if (Movable(a) && b.TypeKind == TypeKind.Integer) return ExpressionInfo.OfValue(leftType);
        if (!minus && Movable(b) && a.TypeKind == TypeKind.Integer) return ExpressionInfo.OfValue(rightType);
        bool zeroA = ArrayPointer(a) is not null, zeroB = ArrayPointer(b) is not null;
        bool Measured(TypeSymbol type, bool array) => array || type.TypeKind is TypeKind.Pointer or TypeKind.Nil;
        if (minus && Measured(a, zeroA) && Measured(b, zeroB) && !(zeroA && zeroB) && (zeroA || zeroB || IsCharPointer(a) || IsCharPointer(b))
            || minus && Movable(a) && Movable(b))
            return ExpressionInfo.OfValue(SystemType("NativeInt"));
        // A pointer that does not move, and an integer: E2015, as Delphi's (TO-DO-PAS "Native Pascal: Delphi's Windows Units'
        // Assignments, Pointers and Lookups").
        if (a.TypeKind == TypeKind.Pointer && b.TypeKind == TypeKind.Integer
            || binary.OperatorToken.Kind == SyntaxKind.PlusToken && b.TypeKind == TypeKind.Pointer && a.TypeKind == TypeKind.Integer)
            return OperatorNotApplicable(binary.OperatorToken);
        // A pointer minus anything else, and beside nil in + (P - nil, PB - I0, S - PC, PC + nil): E2015, as dcc64 37.0 refuses it.
        if (minus ? a.TypeKind == TypeKind.Pointer || b.TypeKind == TypeKind.Pointer
            : a.TypeKind == TypeKind.Pointer && b.TypeKind == TypeKind.Nil || a.TypeKind == TypeKind.Nil && b.TypeKind == TypeKind.Pointer)
            return OperatorNotApplicable(binary.OperatorToken);
        return null;
    }

    /// <summary>
    /// X is T, X is not T: an object or interface and a class type, or an object and a class reference's value (E2015); nil
    /// and a class type E2015 too, an object and a class neither of whose classes descends from the other E2010 naming them
    /// (UnrelatedClasses). An interface type is E2015 at it whatever X is, a type parameter's value or one in error too, as
    /// dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: is and as With Interfaces Refused as dcc64 Refuses Them"): Supports
    /// asks an object or an interface for one. A class reference type's name is its class's (ReferencedClass).
    /// </summary>
    ExpressionInfo TypeIs(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right)
    {
        right = ReferencedClass(right);
        if (UntypedTypeTest(binary, left) is { } untyped) return untyped;
        // An object or interface is a C# interface by HNIR's type test, as C# answers it (TO-DO-PAS "Native Pascal: Lowering Against
        // a C# Library's Code"; Documents/architecture/pascal-csharp-across-draft.md, section 8.6).
        if (right.IsType && !IsUnknownType(right.Type) && TypeRelations.Root(right.Type!) is { TypeKind: TypeKind.Interface, Unit.View: not null }
            && !IsUnknownType(left.Type) && TypeRelations.Root(left.Type!).TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.Nil)
            return ExpressionInfo.OfValue(Types.Boolean);
        if (right.IsType && !IsUnknownType(right.Type) && TypeRelations.Root(right.Type!).TypeKind == TypeKind.Interface) return NotApplicableAt(binary.Right);
        if (IsUnknownType(left.Type) || IsUnknownType(right.Type)) return ExpressionInfo.OfValue(Types.Boolean);
        var value = TypeRelations.Root(left.Type!);
        // X is C, C a class reference's value (a variable, a field, a property, a call's result): whether X's class descends
        // from the class C holds at run time (TO-DO-PAS "Native Pascal: is and as With a Class Reference's Value").
        if (!right.IsType && TypeRelations.Root(right.Type!).TypeKind == TypeKind.ClassReference && value.TypeKind is TypeKind.Class or TypeKind.Nil)
            return ExpressionInfo.OfValue(Types.Boolean);
        if (!right.IsType || value.TypeKind is not (TypeKind.Class or TypeKind.Interface)
            || right.Type!.TypeKind is not (TypeKind.Class or TypeKind.Interface))
            return OperatorNotApplicable(binary.OperatorToken);
        ReportUnrelatedClasses(binary, left.Type!, right.Type!);
        return ExpressionInfo.OfValue(Types.Boolean);
    }

    /// <summary>
    /// D is TA, D as TA of an object and a class neither of whose classes descends from the other (two classes of no common
    /// line, two instances of a generic class of other arguments): E2010 naming the object's type and the class, as dcc64 37.0
    /// reports it at the token after the class (TO-DO-PAS "Native Pascal: E2010 for is of Unrelated Classes", its probes),
    /// the operator's value still its own. Their lines are as dcc64 takes them here (InClassLine): a distinct class type
    /// (TDistinct = type TA) a class beside its original, so that Di is TA and A is TDistinct are E2010 too. Nothing where
    /// either is no Pascal class whose line is known (a C# view's, one declared forward, one of an ancestor in error).
    /// </summary>
    void ReportUnrelatedClasses(BinaryExpressionSyntax binary, TypeSymbol valueType, TypeSymbol classType)
    {
        var (value, target) = (TypeRelations.Root(valueType), TypeRelations.Root(classType));
        if (value.TypeKind != TypeKind.Class || target.TypeKind != TypeKind.Class || value.Unit?.View is not null || target.Unit?.View is not null
            || HasUnknownAncestor(value) || HasUnknownAncestor(target) || InClassLine(value, target) || InClassLine(target, value))
            return;
        Report(binary.OperatorToken, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(valueType), TypeRelations.MessageName(classType)));
    }

    /// <summary>
    /// After is and as, a class reference type's name (A is TAK, A as TBK of TAK = class of TA), an alias's too, is its class's,
    /// as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: is and as With a Class Reference Type's Name, as dcc64", its probes):
    /// E2010 naming the class where it is unrelated to the object's (A is TUK: 'TA' and 'TU'), as's value of the class.
    /// </summary>
    static ExpressionInfo ReferencedClass(ExpressionInfo right) =>
        right.IsType && right.Type is { } named
        && TypeRelations.Root(named) is { TypeKind: TypeKind.ClassReference, ElementType: { TypeKind: TypeKind.Class } referenced }
            ? right with { Type = referenced } : right;

    /// <summary>
    /// Whether a class is an ancestor's or the ancestor itself as dcc64 37.0 takes it for is and as (TO-DO-PAS "Native Pascal: is
    /// and as With a Class Reference Type's Name, as dcc64", its probes): a distinct class type's (TDistinct = type TA,
    /// TypeSymbol.IsDistinctClass) parent is its original's parent (TX of TA = class(TX)), so that TDistinct and TA are
    /// unrelated, and a class of TDistinct's line descends from TX, not from TA.
    /// </summary>
    static bool InClassLine(TypeSymbol type, TypeSymbol ancestor)
    {
        int guard = 0;
        for (TypeSymbol? current = type; current is not null && guard < 256; guard++)
        {
            if (current == ancestor) return true;
            while (guard++ < 256 && current.IsDistinctClass) current = current.BaseType!;
            current = current.BaseType;
        }
        return false;
    }

    /// <summary>
    /// X as T: an object or interface as a class or interface type (E2015), the value of T, nil as a class type E2015, an
    /// object as a class neither of whose classes descends from the other E2010 naming them (ReportUnrelatedClasses); an
    /// object as a class reference's value C, a value of the class C's type refers to. A class reference type's name is its
    /// class's (ReferencedClass).
    /// </summary>
    /// <summary>
    /// X is TObject, X as TObject of an untyped parameter's value (IsUntypedValue): E2015 where dcc64 37.0's reading has got
    /// to, the token after the class (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses Refused by the Binder, as
    /// dcc64", its probes); null for another value.
    /// </summary>
    ExpressionInfo? UntypedTypeTest(BinaryExpressionSyntax binary, ExpressionInfo left)
    {
        if (!IsUntypedValue(left)) return null;
        Reading(binary.Right, () => Report(binary.Right, BindingErrors.OperatorNotApplicable));
        return Failed;
    }

    ExpressionInfo TypeAs(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right)
    {
        right = ReferencedClass(right);
        if (UntypedTypeTest(binary, left) is { } untyped) return untyped;
        if (!right.IsType)
        {
            if (IsUnknownType(right.Type)) return ExpressionInfo.Unknown;
            // X as C, C a class reference's value: X as an object of the class C holds at run time, a value of the class the
            // reference's type refers to (TO-DO-PAS "Native Pascal: is and as With a Class Reference's Value").
            if (TypeRelations.Root(right.Type!) is { TypeKind: TypeKind.ClassReference, ElementType: { } referenced }
                && (IsUnknownType(left.Type) || TypeRelations.Root(left.Type!).TypeKind is TypeKind.Class or TypeKind.Nil))
                return ExpressionInfo.OfValue(referenced);
            return OperatorNotApplicable(binary.OperatorToken);
        }
        // X as I, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: is and as With Interfaces Refused as dcc64 Refuses Them"):
        // an interface asked for one without a GUID is E2232; an object is asked through its IInterface for one with a GUID,
        // E2015 where its class lists no IInterface, its ancestors included, and converted to one without where its class
        // lists it, E2015 where not; nil and a type parameter's value, whatever its constraint, are E2015. Each at the
        // interface's name, on dcc64's line.
        if (left.Type is { TypeKind: TypeKind.TypeParameter } && !IsUnknownType(right.Type) && TypeRelations.Root(right.Type!).TypeKind == TypeKind.Interface)
            return NotApplicableAt(binary.Right);
        if (IsUnknownType(left.Type) || IsUnknownType(right.Type)) return ExpressionInfo.OfValue(right.Type);
        var value = TypeRelations.Root(left.Type!);
        if (value.TypeKind is not (TypeKind.Class or TypeKind.Interface or TypeKind.Nil) || right.Type!.TypeKind is not (TypeKind.Class or TypeKind.Interface))
            return OperatorNotApplicable(binary.OperatorToken);
        var target = TypeRelations.Root(right.Type!);
        // An object or interface as a C# interface: HNIR's checked conversion, as C#'s cast, without a GUID (TO-DO-PAS "Native
        // Pascal: Lowering Against a C# Library's Code"; the across draft's section 8.6); nil as nil.
        if (target is { TypeKind: TypeKind.Interface, Unit.View: not null }) return ExpressionInfo.OfValue(right.Type);
        // nil as TA: E2015, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2010 for is of Unrelated Classes", its probes).
        if (target.TypeKind == TypeKind.Class && value.TypeKind == TypeKind.Nil) return OperatorNotApplicable(binary.OperatorToken);
        ReportUnrelatedClasses(binary, left.Type!, right.Type!);
        if (target.TypeKind == TypeKind.Interface)
        {
            bool identified = HasGuid(target);
            if (value.TypeKind == TypeKind.Interface && !identified)
            {
                Report(binary.Right, (s, t) => BindingErrors.NoInterfaceIdentification(s, t, target.Name));
                return Failed;
            }
            if (value.TypeKind == TypeKind.Nil || value.TypeKind == TypeKind.Class && !ListsInterface(value, identified ? SystemType("IInterface") : target))
                return NotApplicableAt(binary.Right);
        }
        return ExpressionInfo.OfValue(right.Type);
    }

    /// <summary>E2015 at an operand, where dcc64 37.0 reports it: the line of the operator's right operand.</summary>
    ExpressionInfo NotApplicableAt(SyntaxNode at)
    {
        Report(at, BindingErrors.OperatorNotApplicable);
        return Failed;
    }

    /// <summary>The interface an expression's name names as a type (Supports(O, IFoo), G := IFoo, [IFoo]), its root; null for any other expression.</summary>
    static TypeSymbol? InterfaceNamed(ExpressionInfo info) =>
        info.IsType && !info.IsError && !IsUnknownType(info.Type) && TypeRelations.Root(info.Type!) is { TypeKind: TypeKind.Interface } root ? root : null;

    /// <summary>
    /// An interface type's name given where a TGUID is taken (a TGUID's argument, a var or out one's too, an untyped
    /// parameter's, an element of an open or a dynamic array of TGUID, an assignment's value, a constant's): E2232 where its
    /// interface has no GUID, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2232 for an Interface Without a GUID Given
    /// as a TGUID"), naming the interface (an alias's, IAlias = INoGuid, as 'INoGuid'); whether it reported it.
    /// </summary>
    bool ReportedWithoutGuid(SyntaxNode at, ExpressionInfo info) => ReportedWithoutGuid(at, InterfaceNamed(info));

    /// <summary>ReportedWithoutGuid of the interface named, its root; false for null.</summary>
    bool ReportedWithoutGuid(SyntaxNode at, TypeSymbol? named)
    {
        if (named is null || !LacksGuid(named)) return false;
        Report(at, (s, t) => BindingErrors.NoInterfaceIdentification(s, t, named.Name));
        return true;
    }

    /// <summary>The interface an element of a bracketed list names as a type ([IFoo] given to an array of TGUID), its root; null for any other element.</summary>
    TypeSymbol? InterfaceNamedBy(ExpressionSyntax item)
    {
        var name = WithoutParentheses(item);
        return compilation.GetSymbol(name is MemberAccessExpressionSyntax access ? access.Name : name) is TypeSymbol type && !IsUnknownType(type)
            && TypeRelations.Root(type) is { TypeKind: TypeKind.Interface } root ? root : null;
    }

    /// <summary>Whether an interface's Pascal declaration (a generic instance's definition's) gives it no GUID; false for one another language declares.</summary>
    static bool LacksGuid(TypeSymbol root)
    {
        var declared = root.GenericDefinition is { } generic ? TypeRelations.Root(generic) : root;
        return (declared.Definition ?? declared.Declaration) is TypeDeclarationSyntax { Type: InterfaceTypeSyntax { Guid: null } };
    }

    /// <summary>Whether an interface's declaration (a generic instance's definition's) gives it a GUID, which as and Supports ask an object for it by.</summary>
    static bool HasGuid(TypeSymbol root)
    {
        var declared = root.GenericDefinition is { } generic ? TypeRelations.Root(generic) : root;
        return (declared.Definition ?? declared.Declaration) is TypeDeclarationSyntax { Type: InterfaceTypeSyntax { Guid: not null } };
    }

    /// <summary>Whether a class or one of its ancestors lists an interface itself (not one descending from it).</summary>
    static bool ListsInterface(TypeSymbol type, TypeSymbol interfaceType)
    {
        var wanted = TypeRelations.Root(interfaceType);
        for (var current = TypeRelations.Root(type); current is not null; current = current.BaseType is { } parent ? TypeRelations.Root(parent) : null)
            if (current.Interfaces.Any(listed => TypeRelations.Root(listed) == wanted)) return true;
        return false;
    }

    /// <summary>
    /// A binary operator beside a procedure's call, a routine's name or a procedural value, which dcc64 37.0 calls there
    /// (Binder.ProcedureValueOf; TO-DO-PAS "Native Pascal: E2010 for a Procedure's Call Used as a Value", "Native Pascal: A
    /// Procedural Variable Beside an Operator as dcc64"): E2035 for a call without its arguments (PA = nil, M = N of
    /// procedures of parameters); else, as no value, E2010 naming the set's element type after it for in (E2015 for in of
    /// another), E2010 naming a string beside it before it, E2008 for + and for a comparison with any other value (P = nil),
    /// E2015 for two compared (P = Q), for one compared with a dynamic array (DA = P, DA &lt; M; TO-DO-PAS "Native Pascal: A
    /// Dynamic Array Beside a Value of Another Kind") and for every other operator.
    /// </summary>
    ExpressionInfo ProcedureOperand(BinaryExpressionSyntax binary, SyntaxKind kind, ExpressionInfo left, ExpressionInfo right, ProcedureValue leftProcedure, ProcedureValue rightProcedure)
    {
        var op = binary.OperatorToken;
        if (leftProcedure == ProcedureValue.NotEnough || rightProcedure == ProcedureValue.NotEnough)
        {
            bool leftNotEnough = leftProcedure == ProcedureValue.NotEnough;
            Report(leftNotEnough ? binary.Left : binary.Right, NotEnoughError(leftNotEnough ? binary.Left : binary.Right, leftNotEnough ? left : right));
            return Failed;
        }
        // A procedure's call before the = of a statement the parser read on as a comparison after "':=' expected"
        // (EqualsForAssign): dcc64 37.0 reads the value after the = as a statement of its own, E2015 at it and E2014 naming its
        // type at the token after it, each where its reading is then, each two errors toward the limit (TO-DO-PAS "Native
        // Pascal: A Statement Word After a Bracket in Its Last Places, as dcc64", its probes: WriteLn(1) =   2; E2015,
        // WriteLn(1) = 2   ; E2014 'Integer'; WriteLn(1) = 2; in each of 60 lines, E2226 on the 20th).
        if (leftProcedure == ProcedureValue.NoValue && rightProcedure == ProcedureValue.None && kind == SyntaxKind.EqualsToken
            && binary.Parent is ExpressionStatementSyntax && EqualsForAssign(binary) && !right.IsError && !right.IsType
            && binary.Right.FirstToken() is { } rightStart)
        {
            Reading(At(rightStart), () => Report(binary.Right, (s, t) =>
            {
                moreErrors[(s, t.Start, "E2015")] = 1;
                return BindingErrors.OperatorNotApplicable(s, t);
            }));
            if (right.Type is not null && NextToken(binary) is { } next)
            {
                string typeName = ValueTypeName(binary.Right, right, statement: true);
                Reading(At(next), () => Report(next, (s, t) =>
                {
                    moreErrors[(s, t.Start, "E2014")] = 1;
                    return BindingErrors.StatementExpected(s, t, typeName);
                }));
            }
            return Failed;
        }
        bool both = leftProcedure != ProcedureValue.None && rightProcedure != ProcedureValue.None;
        var other = leftProcedure != ProcedureValue.None ? right : left;
        var otherType = both || other.IsType ? null : other.Type;
        if (kind == SyntaxKind.InKeyword)
        {
            if (leftProcedure != ProcedureValue.None && otherType is not null && TypeRelations.Root(otherType) is { TypeKind: TypeKind.Set, ElementType: { } element })
            {
                Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, ProcedureValueName, SetElementName(element)));
                return Failed;
            }
            // 1 in [P]: a bracketed list whose first element is a procedure's call (Binder.Bodies.cs, SetOf), E2010 naming the
            // value as in's operand and the procedure's call, as dcc64 37.0 reports it after its E2251 (TO-DO-PAS "Native
            // Pascal: E2010 After E2251 of a Procedure's Name in a Bracketed List").
            if (leftProcedure == ProcedureValue.None && WithoutParentheses(binary.Right) is SetConstructorSyntax list && otherType is not null && IsOrdinalType(otherType))
            {
                // 1 in [P0]: a procedure's name that is not overloaded, which dcc64 37.0 takes for no ordinal there, E2001 (TO-DO-PAS
                // "Native Pascal: A Plain Procedure's Name Alone in a Bracketed List").
                if (list.Elements is [var first, ..] && (first is RangeExpressionSyntax range ? range.Low : first) is var firstBound
                    && firstBound is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax
                    && NamedSymbol(firstBound) is RoutineSymbol named && IsPlainProcedure(named))
                {
                    Report(firstBound, BindingErrors.OrdinalTypeRequired);
                    return Failed;
                }
                var memberName = MemberName(binary.Left, left);
                Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, memberName, ProcedureValueName));
                return Failed;
            }
            return OperatorNotApplicable(op);
        }
        // A bracketed list whose first element is a procedure's call, no value (Binder.Bodies.cs' SetOf), beside + - * or a
        // comparison with a set or another list: E2010 naming the other's element type (a list's as ListTypeName, a set's as
        // SetElementName) and the call, in the operands' order, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Procedure in
        // a Bracketed List Beside Another List's Operator", its probes: [1] = [P0()] 'Integer' and 'procedure, untyped pointer or
        // untyped parameter', [P0] - [1], [P0] + S 'procedure, untyped pointer or untyped parameter' and 'Byte', S + [P0()]).
        if (!both && (kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken || IsComparison(kind))
            && (leftProcedure != ProcedureValue.None ? binary.Left : binary.Right) is SetConstructorSyntax
            && OtherElementName(leftProcedure != ProcedureValue.None ? binary.Right : binary.Left, other) is { } otherName)
        {
            var (leftName, rightName) = leftProcedure != ProcedureValue.None ? (ProcedureValueName, otherName) : (otherName, ProcedureValueName);
            Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, leftName, rightName));
            return Failed;
        }
        if (otherType is not null && TypeRelations.Root(otherType).TypeKind == TypeKind.String)
        {
            Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(otherType), ProcedureValueName));
            return Failed;
        }
        bool besideArray = otherType is not null && TypeRelations.Root(otherType).TypeKind == TypeKind.DynamicArray;
        if (kind == SyntaxKind.PlusToken || IsComparison(kind) && !both && !besideArray)
        {
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        return OperatorNotApplicable(op);
    }

    /// <summary>
    /// The element type of a set operator's operand beside a bracketed list that is no value (ProcedureOperand), as dcc64 37.0
    /// names it: a bracketed list's, its constant's or its elements', as ListTypeName ([1] 'Integer', [Red] 'TColor'), a set's as
    /// SetElementName (S of a set of Byte 'Byte'); null for any other operand, an empty list's among them.
    /// </summary>
    string? OtherElementName(ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (info.IsError || info.IsType) return null;
        var element = info.Type is { } type && TypeRelations.Root(type) is { TypeKind: TypeKind.Set, ElementType: { } held } ? held
            : syntax is SetConstructorSyntax ? ListElementType(syntax) : null;
        if (element is null) return null;
        return syntax is SetConstructorSyntax ? ListTypeName(element) : SetElementName(element);
    }

    /// <summary>
    /// The procedural type of a call's result that dcc64 37.0 does not call beside an operator: a function's name or call of
    /// a procedural type (GetP, GetP(), TFoo.CGetP, a method's bare name), a function's procedural value's result (FPr of
    /// a function: TProc0); null for any other expression, a procedural value it calls among them (ProceduralValueSignature).
    /// </summary>
    TypeSymbol? ProceduralResult(ExpressionSyntax syntax, ExpressionInfo info) =>
        !info.IsError && !info.IsType && info.Type is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Procedural
        && WithoutParentheses(syntax) is not AddressOfExpressionSyntax && ProceduralValueSignature(syntax, info) is null ? type : null;

    /// <summary>
    /// A binary operator beside a call's result of a procedural type (ProceduralResult), as dcc64 37.0 reports it (TO-DO-PAS
    /// "Native Pascal: A Procedural Variable Beside an Operator as dcc64"): E2015 for in; E2010 naming a string beside it and
    /// then the result's type; E2008 for + and for a comparison, with nil and with another such result too (GetP = nil,
    /// GetP = GetP); E2015 for every other operator. = and &lt;&gt; of a reference to a routine's result and nil or another
    /// such result compare them, as Delphi compares interfaces (GetR = nil). Null where neither operand is such a result.
    /// </summary>
    ExpressionInfo? ProceduralResultOperand(BinaryExpressionSyntax binary, SyntaxKind kind, ExpressionInfo left, ExpressionInfo right)
    {
        var leftResult = ProceduralResult(binary.Left, left);
        var rightResult = ProceduralResult(binary.Right, right);
        if (leftResult is null && rightResult is null) return null;
        var op = binary.OperatorToken;
        if (kind == SyntaxKind.InKeyword) return OperatorNotApplicable(op);
        var result = (leftResult ?? rightResult)!;
        var other = leftResult is not null ? right : left;
        var otherType = leftResult is not null && rightResult is not null || other.IsType ? null : other.Type;
        if (otherType is not null && TypeRelations.Root(otherType).TypeKind == TypeKind.String)
        {
            Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(otherType), TypeRelations.MessageName(result)));
            return Failed;
        }
        if (otherType is not null && TypeRelations.Root(result).IsReference && ReferenceBeside(op, kind, left, right, otherType) is { } beside) return beside;
        static bool Identity(TypeSymbol? result, ExpressionInfo info) =>
            result is not null ? TypeRelations.Root(result).IsReference : !info.IsType && info.Type is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Nil;
        // Two results of two reference to types are E2010 naming them, as dcc64 37.0 compares only one type's interfaces (GetRI =
        // GetRN of a TRI and a TRN, of NativeInt's other type, GetRI = GetRI2 of one signature; TO-DO-PAS "Native Pascal: A
        // Procedural Value Assigned to a Variable of NativeInt's Other Type", its probes).
        if (kind is SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken && Identity(leftResult, left) && Identity(rightResult, right))
        {
            if (leftResult is null || rightResult is null || TypeRelations.Root(leftResult) == TypeRelations.Root(rightResult)) return null;
            Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(leftResult), TypeRelations.MessageName(rightResult)));
            return Failed;
        }
        if (kind == SyntaxKind.PlusToken || IsComparison(kind))
        {
            Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        return OperatorNotApplicable(op);
    }

    /// <summary>
    /// A binary operator beside a method reference no name reads (PR^, GetRI, GetRI(), TRI(P), a reference to procedure's or
    /// one of parameters too) and a value of another type, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Variant
    /// Compared With a Reference-to Value"): beside a variant any operator but in is the variant's (V = PR^, V + GetRI,
    /// O * PR^), a comparison a Boolean, the lowering converting the reference to a variant, a varUnknown, whose operations
    /// raise EVariantInvalidOpError; = and &lt;&gt; beside an IInterface compare the interfaces, Delphi's reference being one
    /// (I = PR^), and beside another interface or an untyped pointer are E2010 naming the left operand's type and the right's
    /// (PR^ = F: 'TRI' and 'IFoo'; P = PR^: 'Pointer' and 'TRI'); a comparison beside an object is E2015. Null for any other
    /// operand, which ProceduralResultOperand reports.
    /// </summary>
    ExpressionInfo? ReferenceBeside(SyntaxToken op, SyntaxKind kind, ExpressionInfo left, ExpressionInfo right, TypeSymbol otherType)
    {
        var other = TypeRelations.Root(otherType);
        if (other.TypeKind == TypeKind.Variant) return ExpressionInfo.OfValue(IsComparison(kind) ? Types.Boolean : other);
        if (kind is SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken)
        {
            if (TypeRelations.IsSystemIInterface(otherType)) return ExpressionInfo.OfValue(Types.Boolean);
            if (other.TypeKind == TypeKind.Interface || other is { TypeKind: TypeKind.Pointer, ElementType: null })
            {
                Report(op, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(left.Type!), TypeRelations.MessageName(right.Type!)));
                return Failed;
            }
        }
        return other.TypeKind == TypeKind.Class && IsComparison(kind) ? OperatorNotApplicable(op) : null;
    }

    /// <summary>A unary operator on a value that is not a constant: - and + on numbers, not on Booleans and integers, a record's operators.</summary>
    ExpressionInfo TypeUnary(UnaryExpressionSyntax unary, ExpressionInfo operand)
    {
        // A procedure's call, a routine's name or a procedural value (Binder.ProcedureValueOf): E2015 as no value, E2035 for a
        // call without its arguments, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2010 for a Procedure's Call Used
        // as a Value", "Native Pascal: A Procedural Variable Beside an Operator as dcc64").
        switch (ProcedureValueOf(unary.Operand, operand))
        {
            case ProcedureValue.NoValue:
                return OperatorNotApplicable(unary.OperatorToken);
            case ProcedureValue.NotEnough:
                Report(unary.Operand, NotEnoughError(unary.Operand, operand));
                return Failed;
        }
        // A class's name a value of class of the class (ClassNameReference), not TFoo and -TFoo E2015, as dcc64 37.0 reports them.
        var type = operand.IsType ? ClassNameReference(operand) : operand.Type;
        if (IsUnknownType(type)) return ExpressionInfo.Unknown;
        var root = TypeRelations.Root(type!);
        bool not = unary.OperatorToken.Kind == SyntaxKind.NotKeyword;
        if (root.TypeKind == TypeKind.Record)
        {
            string[] names = not ? ["LogicalNot", "BitwiseNot"] : unary.OperatorToken.Kind == SyntaxKind.MinusToken ? ["Negative"] : ["Positive"];
            if (FindOperator(names, type!) is not { } overload) return OperatorNotApplicable(unary.OperatorToken);
            compilation.Operator(unary, overload);
            return ExpressionInfo.OfValue(overload.ReturnType);
        }
        if (root.TypeKind == TypeKind.Variant) return ExpressionInfo.OfValue(type);
        if (root.TypeKind == TypeKind.Integer) return IntegerUnary(unary.OperatorToken.Kind, type!, IntegerOperandOf(unary.Operand, operand, type!));
        if (not)
        {
            if (root.TypeKind == TypeKind.Boolean) return ExpressionInfo.OfValue(Types.Boolean);
        }
        else
        {
            if (root.TypeKind == TypeKind.Real) return ExpressionInfo.OfValue(root.Name == "Currency" ? root : Types.Extended);
        }
        return OperatorNotApplicable(unary.OperatorToken);
    }

    /// <summary>
    /// A unary operator's type on an integer as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: The Types of Integer
    /// Operations as dcc64's"), of its operand as it takes it (IntegerOperandOf): not its operand's type, an Integer taken
    /// as unsigned kept so (not (W + 1)); - an Integer, an Int64 of a Cardinal or an Int64, a UInt64 of a UInt64; + an
    /// Integer taken as unsigned where its operand is unsigned (+W), a Cardinal, an Int64 or a UInt64 of one.
    /// </summary>
    ExpressionInfo IntegerUnary(SyntaxKind kind, TypeSymbol type, IntegerOperand operand)
    {
        if (kind == SyntaxKind.NotKeyword) return OperationResult(type, operand.Unsigned);
        if (operand.IsWide) return OperationResult(operand.IsUInt64 ? Types.UInt64 : Types.Int64, false);
        if (operand.IsCardinal) return OperationResult(kind == SyntaxKind.MinusToken ? Types.Int64 : Types.Cardinal, false);
        return OperationResult(Types.Integer, kind == SyntaxKind.PlusToken && operand.Unsigned);
    }
}
