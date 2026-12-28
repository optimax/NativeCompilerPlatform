// The System routines the compiler implements (TO-DO-PAS "Native Pascal: The First Programs"): as HNIR operations (Ord, Chr,
// Succ, Pred, Odd, Abs, Sqr, Sqrt, Trunc, Int, Frac, Length and High of a string, Assigned, Inc, Dec), as statements (Exit,
// Break, Continue), or as calls of the System unit's routines (Round, Halt, Write and WriteLn, Move and FillChar with their
// untyped arguments' addresses) and of the correctly rounded math library's (Sin, Cos, ArcTan, Ln, Exp). The others are
// refused.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    Expr LowerIntrinsic(Intrinsic intrinsic, SyntaxNode call, IReadOnlyList<ArgumentSyntax> arguments)
    {
        var resultType = call is ExpressionSyntax expression ? TypeOf(expression) : null;
        // Eof, Eoln, SeekEof and SeekEoln, of the console's Input or of a file (Lowerer.Files.cs).
        if (intrinsic is Intrinsic.Eof or Intrinsic.Eoln or Intrinsic.SeekEof or Intrinsic.SeekEoln && arguments.Count <= 1)
            return LowerEndOf(intrinsic, call, arguments);
        // FilePos and FileSize of a file (Lowerer.Files.cs).
        if (intrinsic is Intrinsic.FilePos or Intrinsic.FileSize && arguments.Count == 1) return LowerFilePosition(intrinsic, call, arguments[0].Expression);
        if (arguments.Count == 0)
            return Refused(call, "the System routine " + intrinsic + (intrinsic is Intrinsic.Exit or Intrinsic.Break or Intrinsic.Continue ? " in an expression" : ""));
        var argument = arguments[0].Expression;
        // Round(R) and Trunc(R) of a record: its own class operator's call, as the binder chose it (Binder.RoundingOperator),
        // its result kept as a call's is (Lowerer.DiscardedResults.cs' IsCallResult).
        if (intrinsic is Intrinsic.Round or Intrinsic.Trunc && OperatorAt(call) is { } rounding) return CallOperator(rounding, [argument], call);
        // Assigned(R.Hook) of a field of a procedural type of native code: whether it holds code (Lowerer.CodePointers.cs).
        if (intrinsic == Intrinsic.Assigned && arguments.Count == 1 && CodeOf(argument) is { } code) return new Binary(BinaryOp.Ne, code, new Const(null, HType.Null));
        // Addr(X), @X's (TO-DO-PAS "Native Pascal: A Routine's Address as a Pointer").
        if (intrinsic == Intrinsic.Addr && arguments.Count == 1) return AddressOf(argument, call, resultType);
        // AtomicIncrement, AtomicDecrement, AtomicExchange and AtomicCmpExchange (Lowerer.Atomics.cs).
        if (AtomicIntrinsic(intrinsic, call, arguments) is { } atomic) return atomic;
        // Lo and Hi of an integer that is no constant: its low byte, and the byte above it, a Byte, as the binder folds a
        // constant's (Binder.FoldIntrinsic) and dcc64 37.0 gives them (Lo(K + 256) 4 and Hi(K * 256) 4 of a K of SizeOf(T) 4;
        // TO-DO-PAS "Native Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as dcc64").
        if (intrinsic is Intrinsic.Lo or Intrinsic.Hi && arguments.Count == 1 && IsIntegerType(TypeOf(argument)))
        {
            var bits = Coerce(LowerExpression(argument), TypeOf(argument), HType.U64, call);
            if (intrinsic == Intrinsic.Hi) bits = new Binary(BinaryOp.Shr, bits, Int(8));
            return new H.Convert(bits, Lower(resultType, call)) { Span = SpanOf(call) };
        }
        // SizeOf of an object type's value with a table, its object's own type's (Lowerer.Objects.cs).
        if (intrinsic == Intrinsic.SizeOf && arguments.Count == 1 && ObjectSize(argument, call) is { } objectSize) return objectSize;
        // SizeOf of an open string, its variable's (Lowerer.OpenStrings.cs).
        if (intrinsic == Intrinsic.SizeOf && arguments.Count == 1 && OpenStringSize(argument, call) is { } openSize) return openSize;
        // SizeOf of an open array parameter, its elements' (Lowerer.OpenArrays.cs).
        if (intrinsic == Intrinsic.SizeOf && arguments.Count == 1 && OpenArraySize(argument, call) is { } openArraySize) return openArraySize;
        // SizeOf and Default of a type parameter's argument (Lowerer.Generics.cs), SizeOf's HNIR i32 of the Int64 the binder
        // types it (Binder.IntrinsicResult).
        if (GenericIntrinsic(intrinsic, call, argument) is { } ofGeneric)
            return intrinsic == Intrinsic.SizeOf ? Coerce(ofGeneric, HType.I32, Lower(resultType, call), call) : ofGeneric;
        // TypeInfo of a type (Lowerer.TypeInfo.cs).
        if (intrinsic == Intrinsic.TypeInfo) return TypeInfoOf(call, argument);
        // TypeOf of an object type or its value, and New(PT, Init(…)) of a pointer to one (Lowerer.Objects.cs).
        if (intrinsic == Intrinsic.TypeOf && arguments.Count == 1) return ObjectTableAddress(argument, call);
        if (intrinsic == Intrinsic.New && arguments.Count == 2) return NewObjectValue(argument, arguments[1].Expression, call);
        // GetTypeKind, IsManagedType and HasWeakRef of a type, constants (Lowerer.TypeInfo.cs).
        if (intrinsic is Intrinsic.GetTypeKind or Intrinsic.IsManagedType or Intrinsic.HasWeakRef) return TypeConstant(intrinsic, call, argument);
        // Concat of dynamic arrays, of the type the binder gives it (Binder.ConcatArrayType; Lowerer.Arrays.cs' ArrayConcat).
        if (intrinsic == Intrinsic.Concat && resultType is { } joined && TypeRelations.Root(joined).TypeKind == TypeKind.DynamicArray)
            return ArrayConcat(arguments, joined, call);
        // Concat of bracketed lists alone given to a set, their union (Binder.ListConcatSet; Lowerer.Sets.cs' LowerSet); one
        // of no set type where the binder typed none, as it types no list of values that are no constants.
        if (intrinsic == Intrinsic.Concat && call is InvocationExpressionSyntax listed && IsListConcat(listed))
            return IsSet(resultType) ? LowerSet(listed, resultType!) : Refused(call, "Concat of bracketed lists of no set type");
        // Concat of a character pointer and integers, or of a Variant and other values, of the type the binder gives it
        // (Binder.JoinedConcatType), a string where a string follows (Concat(PC, 2, 'x')): its arguments joined as + joins two
        // operands (JoinedConcat).
        if (intrinsic == Intrinsic.Concat && arguments.Count > 1 && !(resultType is { } joinedType && TypeRelations.Root(joinedType).TypeKind == TypeKind.DynamicArray)
            && arguments.Any(joinedArgument => TypeOf(joinedArgument.Expression) is { } joinedArgumentType
                && TypeRelations.Root(joinedArgumentType).TypeKind is TypeKind.Integer or TypeKind.Variant))
            return JoinedConcat(call, arguments);
        // Concat of one argument that is no string nor character, or of its own type, the argument itself, as the binder types
        // it (Binder.IntrinsicResult: Writeln(Concat(5)), Concat(AC) an AnsiChar, Concat(S5) a TS5).
        if (intrinsic == Intrinsic.Concat && arguments.Count == 1 && resultType is { } same && (!TypeRelations.IsTextual(same) || TypeOf(argument) == same))
            return LowerTo(argument, same);
        // [A, B] given to Insert is an array, whose type its target gives.
        var argumentType = argument is SetConstructorSyntax ? HType.Void : Lower(TypeOf(argument), argument);
        // Copy of an array of characters, of its characters as a string (Lowerer.CharArrays.cs).
        if (intrinsic == Intrinsic.Copy && CharArrayCopy(arguments) is { } ofChars) return ofChars;
        if (NarrowIntrinsic(intrinsic, call, arguments, resultType) is { } ofNarrow) return ofNarrow;
        if (IsOpenArray(TypeOf(argument)) && OpenArrayIntrinsic(intrinsic, call, argument) is { } ofOpen) return ofOpen;
        // A record's value of Abs, Sqr and the real functions through its class operator Implicit: to the Integer Abs and Sqr
        // of it give, else to a Double, as the binder typed it (Binder.RecordNumberType; TO-DO-PAS "Native Pascal: Abs, Sqr
        // and the Real Functions of a Record Through Its Implicit Operator"), the operator called once; of Ord to the type the
        // binder gave it (Binder.OrdRecordType: a ShortInt, or the operator's result of one byte).
        bool ofRecord = TypeOf(argument) is { } argumentSymbol && TypeRelations.Root(argumentSymbol).TypeKind == TypeKind.Record;
        TypeSymbol? through = ofRecord && intrinsic == Intrinsic.Ord ? resultType
            : ofRecord && (intrinsic is Intrinsic.Abs or Intrinsic.Sqr || Binder.IsRealFunction(intrinsic))
            ? (intrinsic is Intrinsic.Abs or Intrinsic.Sqr && IsIntegerType(resultType) ? IntegerType : SystemType("Double")) : null;
        // A Variant's value of Sqrt, Sin, Cos, ArcTan, Ln, Exp, Int, Frac, Round and Trunc as a Double, as dcc64 37.0 converts it
        // (FromVariant: EVariantTypeCastError for Null, 0 for Unassigned; TO-DO-PAS "Native Pascal: System's Real Functions of
        // a Variant"), and of Abs and Sqr, which give an Extended of it (TO-DO-PAS "Native Pascal: Abs and Sqr of a Variant as
        // Variants").
        Expr Value(HType to) => through is not null ? Coerce(LowerTo(argument, through), through, to, argument)
            : to.IsFloating && IsVariant(TypeOf(argument))
            ? FromVariant(LowerExpression(argument), to, null, argument)
            : Coerce(LowerExpression(argument), argumentType, to, argument);
        bool ofStrings = intrinsic is Intrinsic.Pos or Intrinsic.UpCase or Intrinsic.SetString or Intrinsic.UniqueString
            || intrinsic is Intrinsic.Copy or Intrinsic.Delete or Intrinsic.SetLength or Intrinsic.Concat && argumentType is StringType or PrimitiveType
            // Concat of strings whose first argument is a character pointer or an array of characters (Concat(PC, S)), Copy of
            // a PChar or a Variant, a string (Binder.IntrinsicResult: Copy(PC, 2, 3)).
            || intrinsic is Intrinsic.Concat or Intrinsic.Copy && TextOf(resultType) == Text.Unicode
            || intrinsic == Intrinsic.Insert && arguments.Count > 1 && Lower(TypeOf(arguments[1].Expression), arguments[1].Expression) is StringType;
        if (ofStrings && StringIntrinsic(intrinsic, call, arguments) is { } ofString) return ofString;
        if (argumentType is ArrayType && ArrayIntrinsic(intrinsic, call, arguments) is { } ofArray) return ofArray;
        // Trunc, Round, Abs and Sqr of a Currency or a Comp (Lowerer.Currency.cs).
        if (ScaledIntrinsic(intrinsic, argument, argumentType, resultType, call) is { } ofScaled) return ofScaled;
        if (intrinsic == Intrinsic.Insert && arguments.Count > 1 && Lower(TypeOf(arguments[1].Expression), arguments[1].Expression) is ArrayType)
            return ArrayInsert(arguments);
        switch (intrinsic)
        {
            case Intrinsic.Ord or Intrinsic.Chr:
                return Value(Lower(resultType, call));
            case Intrinsic.Succ or Intrinsic.Pred when argumentType != HType.Bool:
            {
                // Of an integer in its result's type, an Integer of a type narrower than a Cardinal as the binder types it
                // (TO-DO-PAS "Native Pascal: The Types of Integer Operations as dcc64's"), checked under {$Q+} (Lowerer.Checks.cs).
                bool integer = IsIntegerType(TypeOf(argument));
                var stepped = integer ? Lower(resultType, call) : argumentType;
                var value = stepped == argumentType ? LowerExpression(argument) : Value(stepped);
                if (OverflowChecks(call) && integer && Checkable(stepped))
                    return Arithmetic(intrinsic == Intrinsic.Succ ? BinaryOp.Add : BinaryOp.Sub, value, ConstantValue(1L, stepped, call), stepped, call);
                return Step(value, stepped, intrinsic == Intrinsic.Succ ? 1 : -1);
            }
            case Intrinsic.Odd:
                return new Binary(BinaryOp.Ne, new Binary(BinaryOp.And, Value(HType.I64), new Const(1L, HType.I64)), new Const(0L, HType.I64));
            case Intrinsic.Abs or Intrinsic.Sqr:
            {
                // Sqr's product wrapped in its type under {$Q+} too, as dcc64 37.0 does not check it (TO-DO-PAS "Native Pascal:
                // OverflowChecks' Inc and Sqr as dcc64's").
                var type = Lower(resultType, call);
                // A real's Abs is its value with its sign bit cleared, as dcc64 37.0's (and C#'s Math.Abs): Abs(-0.0) is 0, and
                // of a NaN whose sign is set that NaN made positive (TO-DO-PAS "Native Pascal: System.Math's NaN Arguments and
                // ArcTanh(-0), as dcc64").
                if (intrinsic == Intrinsic.Abs && type.IsFloating) return AbsoluteReal(Value(type), type);
                var kept = Temporary("value", type);
                Expr value = new LocalRef(kept);
                Expr result = intrinsic == Intrinsic.Abs
                    ? new Conditional(new Binary(BinaryOp.Lt, value, ConstantValue(0L, type, call)), Negated(value, type, call), value)
                    : new Binary(BinaryOp.Mul, value, value);
                return new Sequence([new Assign(new LocalRef(kept), Value(type))], result);
            }
            case Intrinsic.Int or Intrinsic.Frac:
                return WholeOrFraction(Value(HType.F64), intrinsic == Intrinsic.Frac);
            case Intrinsic.Sqrt:
                return new SquareRoot(Value(HType.F64));
            // Sin, Cos, ArcTan, Ln and Exp: the correctly rounded math library's functions (Lowerer.CoreMath.cs).
            case Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan or Intrinsic.Ln or Intrinsic.Exp:
                return CoreMathIntrinsic(intrinsic, call, Value(HType.F64))!;
            case Intrinsic.Trunc:
                return Truncated(Value(HType.F64));
            case Intrinsic.Round:
                return new H.Call(SystemFunction("_Round"), [Value(HType.F64)]);
            case Intrinsic.Length or Intrinsic.High when argumentType is StringType:
                return Coerce(StringLengthOf(LowerExpression(argument)), HType.I32, Lower(resultType, call), call);
            case Intrinsic.Assigned when argumentType is InterfaceType:
                // An interface read borrowed, uncounted, as dcc64 37.0 reads it (Lowerer.InterfaceParameters.cs' BorrowedRead).
                return new Binary(BinaryOp.Ne, BorrowedRead(LowerExpression(argument), argument), new Const(null, HType.Null));
            // C#'s System.Object, HNIR's object slot, beside nil as a class's object (TO-DO-PAS "Native Pascal: A System.&Object
            // Compared With nil"); a class reference (class of T); a template's value of a type parameter beside nil (Lowerer.Templates.cs' TemplateValue).
            case Intrinsic.Assigned when argumentType is PointerType or ArrayType or ClassType or ClassHandleType or DelegateType or H.ObjectType or TypeParameterType:
                return new Binary(BinaryOp.Ne, LowerExpression(argument), new Const(null, HType.Null));
            case Intrinsic.Assigned when argumentType is NullType:
                return new Const(false, HType.Bool);
            default:
                return Refused(call, "the System routine " + intrinsic);
        }
    }

    /// <summary>
    /// Concat of a character pointer and integers, or of a Variant and other values (Binder.JoinedConcatType), its arguments
    /// joined left to right as + joins two operands, as dcc64 37.0 joins them (TO-DO-PAS "Native Pascal: Concat of a PChar or
    /// a Variant With an Integer Lowered", its probes): a character pointer and an integer, either first, the pointer moved on
    /// (Concat(PC, 2) and Concat(2, PC) PC + 2); a Variant beside any value System.Variants' _VarOp + of both as variants, a
    /// variable on the left copied first as VariantBinary copies it (Concat(V, 5) the Variants' sum, Concat(S, V) of S = '7'
    /// and V = 3 10), but beside a character pointer or an array of AnsiChar, an open one too, the AnsiString of both, the
    /// Variant's text and the PAnsiChar's or the array's characters each cut to a short string's 255 bytes (Concat(PC, V)
    /// 'Hello3'; TO-DO-PAS "Native Pascal: A Variant Beside a Character Pointer Lowered, as dcc64"; "Native Pascal: What Section 16,
    /// Item 6 Still Lists of Open Arrays of Characters, as dcc64", its probes); an array of characters from 0, or an open one,
    /// and an integer its PChar or PAnsiChar moved on (Concat(A0, 2); TO-DO-PAS "Native Pascal: Concat of Character Pointers
    /// and Character Arrays Checked and Lowered as dcc64"); any other two text joined, of the type the binder gives the join
    /// (PascalCompilation.GetConcatStep): bytes into an AnsiString (Concat(PA, I, 'z'), Concat(V, PA, 'qr')), else the
    /// string of both (Concat(PC, 2, 'x') 'llox'). The first argument is lowered as the first join takes it.
    /// </summary>
    Expr JoinedConcat(SyntaxNode call, IReadOnlyList<ArgumentSyntax> arguments)
    {
        var variant = SystemTypeSymbol("Variant");
        // A join's value as a string: an AnsiString's (Concat(PC, V, S)) through its bytes, another's as Coerce converts it.
        Expr Joined(Expr joined, TypeSymbol joinedType) =>
            TextOf(joinedType) == Text.Bytes ? SystemCall("_UStrFromLStr", joined) : Coerce(joined, joinedType, HType.String, call);
        // A Variant's bytes beside characters: its text as a short string's, its first 255 bytes.
        Expr Short(Expr bytes) => SystemCall("_LStrCopy", bytes, Int(1), Int(255));
        // An array of characters from 0, or an open one, as a pointer to its first character.
        Expr Pointer(ExpressionSyntax array, TypeSymbol element, TypeSymbol pointer) =>
            new H.Convert(CharArrayAddress(array, element), Lower(pointer, array)) { Span = SpanOf(array) };
        // The arguments joined so far: the first one alone, not yet lowered, then the joins' value and its type.
        ExpressionSyntax? first = arguments[0].Expression;
        Expr? value = null;
        var type = TypeOf(first)!;
        for (int i = 1; i < arguments.Count; i++)
        {
            var argument = arguments[i].Expression;
            var given = TypeOf(argument)!;
            var a = TypeRelations.Root(type);
            var b = TypeRelations.Root(given);
            var beside = a.TypeKind == TypeKind.Variant ? b : a;
            if ((a.TypeKind == TypeKind.Variant || b.TypeKind == TypeKind.Variant)
                && (TypeRelations.CharPointerElement(beside) is not null || TypeRelations.TextArrayElement(beside) is not null))
            {
                // A character pointer or an array of AnsiChar beside a Variant: both as AnsiStrings, joined, of the binder's
                // AnsiString (Binder.JoinedStringType), each as a short string's but a PChar's, which is all its characters
                // (TO-DO-PAS "Native Pascal: A Variant Beside a Character Pointer Lowered, as dcc64", its probes: Concat(V,
                // PA) of a longer PA, Concat(PA, I, V)); a join before as a string's characters, a Variant's its text.
                Expr left;
                if (first is not null) left = ToBytes(first, 0);
                else
                {
                    var text = a.TypeKind == TypeKind.Variant ? VariantCall("_VarToLStr", call, value!) : Coerce(value!, type, HType.String, call);
                    left = SystemCall("_LStrFromUStr", text, CodePage(0, call));
                }
                if (TypeRelations.CharPointerElement(a) is not { Size: not 1 }) left = Short(left);
                var right = ToBytes(argument, 0);
                value = SystemCall("_LStrCat", left, TypeRelations.CharPointerElement(b) is { Size: not 1 } ? right : Short(right));
                type = SystemTypeSymbol("AnsiString");
            }
            else if (a.TypeKind == TypeKind.Variant || b.TypeKind == TypeKind.Variant)
            {
                // A join of bytes a variant of its AnsiString (varString), as dcc64 37.0 converts it (Concat(V, PA, 'q', V);
                // Lowerer.AnsiStrings.cs' NarrowConversion).
                Expr left = first is null ? (a.TypeKind == TypeKind.Variant ? value!
                        : TextOf(type) == Text.Bytes ? VariantCall("_VarFromStr", call, Joined(value!, type), Int(0x100))
                        : ToVariant(Joined(value!, type), SystemTypeSymbol("string"), call))
                    : IsVariant(type) ? LowerExpression(first) : KeptVariant(LowerTo(first, variant), variant, first);
                if (first is not null && IsHnirPlace(left))
                {
                    var copy = new LocalRef(StatementTemporary("left", Lower(variant, call)));
                    left = new Sequence([new Assign(copy, left) { Span = SpanOf(call) }], copy);
                }
                var right = IsVariant(given) ? LowerExpression(argument) : KeptVariant(LowerTo(argument, variant), variant, argument);
                value = VariantCall("_VarOp", call, left, right, Int(VariantOperator("+")));
                type = variant;
            }
            else if (a.TypeKind == TypeKind.Pointer && b.TypeKind == TypeKind.Integer)
                value = new Binary(BinaryOp.Add, first is null ? value! : LowerExpression(first), Coerce(LowerExpression(argument), given, HType.I64, argument));
            else if (a.TypeKind == TypeKind.Integer && b.TypeKind == TypeKind.Pointer)
            {
                var count = first is null ? value! : LowerExpression(first);
                value = new Binary(BinaryOp.Add, LowerExpression(argument), Coerce(count, type, HType.I64, call));
                type = given;
            }
            else if (TypeRelations.TextArrayElement(a) is { } leftElement && b.TypeKind == TypeKind.Integer)
            {
                // An array of characters from 0, or an open one, beside an integer: its PChar or PAnsiChar moved on
                // (Binder.JoinedStringType).
                var pointer = SystemTypeSymbol(leftElement.Size == 1 ? "PAnsiChar" : "PChar");
                value = new Binary(BinaryOp.Add, Pointer(first!, leftElement, pointer), Coerce(LowerExpression(argument), given, HType.I64, argument));
                type = pointer;
            }
            else if (TypeRelations.TextArrayElement(b) is { } rightElement && a.TypeKind == TypeKind.Integer)
            {
                var pointer = SystemTypeSymbol(rightElement.Size == 1 ? "PAnsiChar" : "PChar");
                var count = first is null ? value! : LowerExpression(first);
                value = new Binary(BinaryOp.Add, Pointer(argument, rightElement, pointer), Coerce(count, type, HType.I64, call));
                type = pointer;
            }
            else
            {
                // Text joined, of the type the binder gives the join (PascalCompilation.GetConcatStep, Binder.ConcatJoined;
                // where it gives none, a Variant's AnsiString joined on with AnsiChars an AnsiString, Binder.JoinedConcatType):
                // of bytes, the joins' bytes and the argument's in its code page (Concat(V, PA, PA), Concat(PA, I, 'z'),
                // Concat(V, PA, 'qr') AnsiStrings; TO-DO-PAS "Native Pascal: Concat's Type After a Moved Pointer or a Variant's
                // AnsiString, as dcc64"); any other the string of both (Concat(PC, 2, 'x'), Concat(PA, I, 'xy')).
                var step = compilation.GetConcatStep(argument)
                    ?? (first is null && TypeRelations.JoinsAnsiBytes(type, given) ? SystemTypeSymbol("AnsiString") : null);
                if (step is not null && TextOf(step) == Text.Bytes)
                {
                    int page = TypeRelations.CodePageOf(step) is var own && own == 0xFFFF ? 0 : own;
                    Expr left = first is not null ? JoinedBytes(first, step)
                        : TextOf(type) == Text.Bytes ? value!
                        : TextOf(type) == Text.PAnsiChar ? SystemCall("_LStrFromPChar", Coerce(value!, type, BytePointer, call), CodePage(page, call))
                        : SystemCall("_LStrFromUStr", Joined(value!, type), CodePage(page, call));
                    value = SystemCall("_LStrCat", left, JoinedBytes(argument, step));
                    type = step;
                }
                else
                {
                    value = new Binary(BinaryOp.Add, first is null ? Joined(value!, type) : AsString(first), AsString(argument));
                    type = TextOf(step) == Text.Unicode ? step! : SystemTypeSymbol("string");
                }
            }
            first = null;
        }
        return value!;
    }

    /// <summary>
    /// Trunc of a Double: its whole part as an Int64, and Low(Int64) for a real beyond Int64's range, NaN or an infinity, as
    /// dcc64 37.0 gives it (the processor's conversion's "integer indefinite", whatever the real's sign; TO-DO-PAS "Native
    /// Pascal: Trunc and Round of a Real Beyond Int64, NaN or Infinity"), where the platform's conversion saturates (High(Int64)
    /// above, 0 for NaN). The real is evaluated once; System's _Round truncates through it.
    /// </summary>
    Expr Truncated(Expr value)
    {
        var kept = Temporary("real", HType.F64);
        Expr real = new LocalRef(kept);
        var within = new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ge, real, new Const(-9223372036854775808.0, HType.F64)),
            new Binary(BinaryOp.Lt, real, new Const(9223372036854775808.0, HType.F64)));
        return new Sequence([new Assign(new LocalRef(kept), value)], new Conditional(within, new H.Convert(real, HType.I64), new Const(long.MinValue, HType.I64)));
    }

    /// <summary>
    /// Int and Frac of a Double as dcc64 37.0 computes them (TO-DO-PAS "Native Pascal: Int and Frac of a Real Beyond Int64"):
    /// within Int64's range its whole part through an Int64 (so Int(-0.5) is +0) and the real less that; beyond it, NaN and
    /// an infinity, Int the real itself and Frac 0 (Frac(NaN) and Frac(Infinity) too). The real is evaluated once.
    /// </summary>
    Expr WholeOrFraction(Expr value, bool fraction)
    {
        var kept = Temporary("real", HType.F64);
        Expr real = new LocalRef(kept);
        var within = new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ge, real, new Const(-9223372036854775808.0, HType.F64)),
            new Binary(BinaryOp.Lt, real, new Const(9223372036854775808.0, HType.F64)));
        Expr whole = new H.Convert(new H.Convert(real, HType.I64), HType.F64);
        Expr result = fraction
            ? new Conditional(within, new Binary(BinaryOp.Sub, real, whole), new Const(0.0, HType.F64))
            : new Conditional(within, whole, real);
        return new Sequence([new Assign(new LocalRef(kept), value)], result);
    }

    /// <summary>
    /// Abs of a Single or a Double: its bits with the sign bit cleared, as dcc64 37.0 computes it, so that Abs(-0.0) is 0 and
    /// a NaN whose sign is set comes back positive, its payload kept (TO-DO-PAS "Native Pascal: System.Math's NaN Arguments
    /// and ArcTanh(-0), as dcc64"), where a comparison with 0 kept -0 and a negative NaN.
    /// </summary>
    static Expr AbsoluteReal(Expr value, HType type)
    {
        bool single = type == HType.F32;
        var bits = single ? HType.U32 : HType.U64;
        var mask = single ? new Const(0x7FFFFFFFu, HType.U32) : new Const(0x7FFFFFFFFFFFFFFFUL, HType.U64);
        return new BitCast(new Binary(BinaryOp.And, new BitCast(value, bits), mask), type);
    }

    /// <summary>Inc's and Dec's, Include's and Exclude's operands: the place, read and written, then the value.</summary>
    static Operand[] PlaceAndValue(IReadOnlyList<ArgumentSyntax> arguments) => arguments.Count > 1
        ? [new Operand(arguments[0].Expression, OperandKind.ReadPlace), new Operand(arguments[1].Expression, OperandKind.Value)]
        : [new Operand(arguments[0].Expression, OperandKind.ReadPlace)];

    /// <summary>Inc and Dec of a place: an integer's or a pointer's, by 1 or the amount given; a variant's as V := V + N (Lowerer.Variants.cs).</summary>
    void LowerIncrement(Intrinsic intrinsic, ExpressionSyntax call, IReadOnlyList<ArgumentSyntax> arguments, ImmutableArray<Stmt>.Builder into)
    {
        var place = Place(arguments[0].Expression);
        if (IsVariant(TypeOf(arguments[0].Expression)))
        {
            into.Add(new Assign(place, VariantIncrement(intrinsic, call, arguments, place)) { Span = SpanOf(call) });
            return;
        }
        var type = Lower(TypeOf(arguments[0].Expression), call);
        var op = intrinsic == Intrinsic.Inc ? BinaryOp.Add : BinaryOp.Sub;
        // An amount dcc64 computes unsigned widened with zeros, Inc(N, W * W) of a Word W, as dcc64 37.0 widens it (UnsignedOperand).
        var amountType = arguments.Count > 1 ? Lower(TypeOf(arguments[1].Expression), arguments[1].Expression) : HType.I64;
        // Ord of an enumeration, a ByteBool or a WordBool as the amount of a place of 4 bytes or fewer: widened to an Integer by
        // its argument's sign first, Inc(I, Ord(BB)) -1 of True, as dcc64 37.0 adds it (Lowerer.Expressions' OrdWidening).
        bool ordWidened = arguments.Count > 1 && type is PrimitiveType { IsInteger: true } && ByteSize(type) <= 4
            && OrdOwnType(arguments[1].Expression, amountType) is not null;
        Expr amount = arguments.Count > 1
            ? ComputedUnsigned(arguments[1].Expression, amountType) ? UnsignedOperand(arguments[1].Expression, amountType, HType.I64)
                : ordWidened ? Coerce(Coerce(LowerExpression(arguments[1].Expression), amountType, HType.I32, arguments[1].Expression), HType.I32, HType.I64, arguments[1].Expression)
                : Coerce(LowerExpression(arguments[1].Expression), TypeOf(arguments[1].Expression), HType.I64, arguments[1].Expression)
            : new Const(1L, HType.I64);
        // An integer's, checked under {$Q+} in its type's range, the place set to the result wrapped before the overflow fails,
        // as dcc64 37.0 sets it (CheckedStep, Lowerer.Checks.cs); a NativeInt's and a NativeUInt's as an Int64's and a
        // UInt64's, in their own type.
        if (OverflowChecks(call) && IsIntegerType(TypeOf(arguments[0].Expression)) && Checkable(type))
        {
            var step = CheckedStep(place, op, amount, type, call);
            into.Add(SpanOf(call) is { } span ? SpannedBlock(step, span) : step);
            return;
        }
        Expr changed = type switch
        {
            PointerType => new Binary(op, place, amount),
            _ when type == HType.I64 => new Binary(op, place, amount),
            _ when type == HType.U64 => new Binary(op, place, new H.Convert(amount, HType.U64)),
            _ when Sized(type) != type => new Binary(op, place, new H.Convert(amount, type)),
            PrimitiveType { IsInteger: true } => new H.Convert(new Binary(op, new H.Convert(place, HType.I64), amount), type),
            _ => Refused(call, intrinsic + " of this type"),
        };
        into.Add(new Assign(place, changed) { Span = SpanOf(call) });
    }

    void LowerIntrinsicStatement(Intrinsic intrinsic, ExpressionSyntax call, IReadOnlyList<ArgumentSyntax> arguments, ImmutableArray<Stmt>.Builder into)
    {
        // A System procedure dcc64 calls (Delete, Insert, Move…): its arguments in dcc64's order, as a call's are (Lowerer.Order.cs).
        if (ProcedureOperands(intrinsic, arguments) is { } operands) InOrder(operands, lowered => LowerIntrinsicStatementItself(intrinsic, call, arguments, lowered), into);
        else LowerIntrinsicStatementItself(intrinsic, call, arguments, into);
    }

    void LowerIntrinsicStatementItself(Intrinsic intrinsic, ExpressionSyntax call, IReadOnlyList<ArgumentSyntax> arguments, ImmutableArray<Stmt>.Builder into)
    {
        var span = SpanOf(call);
        switch (intrinsic)
        {
            case Intrinsic.Write or Intrinsic.WriteLn:
                LowerWrite(intrinsic == Intrinsic.WriteLn, call, arguments, into);
                break;
            // Files and Read (Lowerer.Files.cs).
            case Intrinsic.AssignFile or Intrinsic.Assign or Intrinsic.Reset or Intrinsic.Rewrite or Intrinsic.Append or Intrinsic.CloseFile
                or Intrinsic.Close or Intrinsic.Erase or Intrinsic.Rename or Intrinsic.Seek or Intrinsic.BlockRead or Intrinsic.BlockWrite
                or Intrinsic.Read or Intrinsic.ReadLn or Intrinsic.Truncate or Intrinsic.SetTextBuf or Intrinsic.GetDir
                when LowerFileStatement(intrinsic, call, arguments, into):
                break;
            case Intrinsic.Inc or Intrinsic.Dec:
                // The place's calls, then the amount's, as dcc64 evaluates them, each once; the place read after them (Lowerer.Order.cs).
                InOrder(PlaceAndValue(arguments), lowered => LowerIncrement(intrinsic, call, arguments, lowered), into, placeCalls: true);
                break;
            case Intrinsic.Include or Intrinsic.Exclude when arguments.Count == 2:
                InOrder(PlaceAndValue(arguments), lowered => lowered.Add(IncludeOrExclude(intrinsic == Intrinsic.Include, arguments)), into, placeCalls: true);
                break;
            // GetMem, FreeMem and ReallocMem: the System unit's routines of the process's heap, the pointer set to what they give
            // (TO-DO-PAS "Native Pascal: The Run-Time Library").
            case Intrinsic.GetMem when arguments.Count == 2:
            {
                var pointer = arguments[0].Expression;
                into.Add(new Assign(Place(pointer), new H.Convert(SystemCall("_GetMem", LowerTo(arguments[1].Expression, SystemType("NativeInt"))),
                    Lower(TypeOf(pointer), call))) { Span = span });
                break;
            }
            case Intrinsic.FreeMem when arguments.Count is 1 or 2:
            // Dispose of an untyped pointer frees its memory alone, as Delphi's.
            case Intrinsic.Dispose when arguments.Count == 1 && TypeOf(arguments[0].Expression) is { } untyped
                && TypeRelations.Root(untyped) is { TypeKind: TypeKind.Pointer, ElementType: null }:
                into.Add(new ExprStmt(SystemCall("_FreeMem", new H.Convert(LowerExpression(arguments[0].Expression), new PointerType(HType.Void)))) { Span = span });
                break;
            // New(P, Init(…)) and Dispose(P, Done) of a pointer to an object type, New(P, Create(…)) to a record type
            // (Lowerer.Objects.cs).
            case Intrinsic.New or Intrinsic.Dispose when arguments.Count == 2 && PointedType(arguments[0].Expression) is { } objectPointed
                && (TypeRelations.Root(objectPointed).IsObject || intrinsic == Intrinsic.New):
                LowerObjectNewOrDispose(intrinsic, arguments[0].Expression, objectPointed, arguments[1].Expression, call, into);
                break;
            // New and Dispose of a typed pointer, Initialize and Finalize of a value (Lowerer.NewAndDispose.cs).
            case Intrinsic.New when arguments.Count == 1 && PointedType(arguments[0].Expression) is { } made:
                LowerNew(arguments[0].Expression, made, call, into);
                break;
            case Intrinsic.Dispose when arguments.Count == 1 && PointedType(arguments[0].Expression) is { } disposed:
                LowerDispose(arguments[0].Expression, disposed, call, into);
                break;
            case Intrinsic.Initialize or Intrinsic.Finalize when arguments.Count is 1 or 2:
                LowerInitializeOrFinalize(arguments[0].Expression, arguments.Count == 2 ? arguments[1].Expression : null, intrinsic == Intrinsic.Finalize, call, into);
                break;
            case Intrinsic.ReallocMem when arguments.Count == 2:
            {
                var pointer = arguments[0].Expression;
                into.Add(new Assign(Place(pointer), new H.Convert(SystemCall("_ReallocMem", new H.Convert(LowerExpression(pointer), new PointerType(HType.Void)),
                    LowerTo(arguments[1].Expression, SystemType("NativeInt"))), Lower(TypeOf(pointer), call))) { Span = span });
                break;
            }
            case Intrinsic.Move when arguments.Count == 3:
                into.Add(new ExprStmt(SystemCall("_Move", UntypedAddress(arguments[0].Expression, written: false), UntypedAddress(arguments[1].Expression),
                    LowerTo(arguments[2].Expression, SystemType("NativeInt")))) { Span = span });
                break;
            case Intrinsic.FillChar when arguments.Count == 3:
            {
                var value = arguments[2].Expression;
                into.Add(new ExprStmt(SystemCall("_FillChar", UntypedAddress(arguments[0].Expression), LowerTo(arguments[1].Expression, SystemType("NativeInt")),
                    Coerce(LowerExpression(value), TypeOf(value), HType.U8, value))) { Span = span });
                break;
            }
            case Intrinsic.Exit when LeavesFinally(true):
            case Intrinsic.Break or Intrinsic.Continue when LeavesFinally(false):
                Refuse(call, "Break, Continue or Exit out of a finally clause");
                break;
            case Intrinsic.Fail when LeavesFinally(true):
                Refuse(call, "Fail out of a finally clause");
                break;
            case Intrinsic.Fail:
                // An old-style object type's constructor's result nil, then left as Exit leaves it: the finally blocks it leaves
                // run and its locals finalized, where dcc64 37.0 skips both (the Language Reference, section 16; Lowerer.Objects.cs).
                into.Add(new Assign(ResultRef(call), new H.Convert(NullConstant, new PointerType(HType.Void))) { Span = span });
                into.Add(Leave(call));
                break;
            case Intrinsic.Exit:
                // Exit(V) of a managed record: Result assigned V as an assignment does (Lowerer.ManagedRecords.cs); Exit(Default(T))
                // finalizes Result, makes it zero and initializes it, whatever its record declares, as dcc64 37.0 does (TO-DO-PAS
                // "Native Pascal: Default(T) of a Managed Record Given to a Variable, as dcc64"; Lowerer.Statements.cs' AssignDefault). A
                // template's of a type parameter of values by the argument's kind, its function's return noted (Lowerer.Templates.cs).
                if (current.ResultLocal is not null && ValuedParameter(current.Routine?.ReturnType) is { } valuedResult)
                {
                    if (arguments.Count == 1)
                        AssignTemplateValue(ResultRef(call), arguments[0].Expression, valuedResult, current.Routine!.ReturnType!, call, variantCopy: false, into, itself: false);
                    if (!current.ResultGiven) into.Add(TemplateReturned(valuedResult, call));
                }
                else if (arguments.Count == 1 && current.ResultLocal is not null && current.Routine?.ReturnType is { } managedType && IsManaged(managedType))
                {
                    // A call's result through a temporary and Assign, which dcc64 37.0 makes for Exit(F(…)) where it gives Result := F(…)
                    // the function's storage itself.
                    if (IsDefaultOf(arguments[0].Expression, managedType)) AssignDefault(ResultRef(call), managedType, call, into);
                    else AssignManagedFrom(ResultRef(call), arguments[0].Expression, managedType, call, into, itself: false);
                }
                else if (arguments.Count == 1 && current.ResultLocal is not null && current.Routine?.ReturnType is { } returnType)
                    // A call's result Result takes as it is (Lowerer.DiscardedResults.cs); a string constant a copy (Lowerer.Strings.cs).
                    WithDirectResult(TakenAsItIs(arguments[0].Expression, returnType), () => into.Add(AssignValue(ResultRef(call),
                        CopiedConstant(arguments[0].Expression, returnType, LowerAssigned(arguments[0].Expression, returnType)), call)));
                into.Add(Leave(call));
                break;
            case Intrinsic.Break:
                // The discarded results of the blocks it leaves released first (Lowerer.DiscardedResults.cs).
                ReleaseLeftBlocks(call, into);
                // Out of a case statement in the loop, a goto past the loop (Lowerer.Loops.cs' BreakOut).
                into.Add(BreakOut(span));
                break;
            case Intrinsic.Continue:
                ReleaseLeftBlocks(call, into);
                into.Add(current.ContinueLabels.Count > 0 && current.ContinueLabels[^1] is { } label ? new Goto(label) { Span = span } : new Continue { Span = span });
                break;
            case Intrinsic.Str when arguments.Count == 2:
                // Str and Val (Lowerer.StrVal.cs).
                LowerStr(arguments, span, into);
                break;
            case Intrinsic.Val when arguments.Count == 3:
                LowerVal(arguments, span, into);
                break;
            case Intrinsic.Halt:
                var code = arguments.Count == 1 ? LowerTo(arguments[0].Expression, SystemType("Integer")) : new Const(0, HType.I32);
                into.Add(new ExprStmt(new H.Call(SystemFunction("_Halt"), [code])) { Span = span });
                break;
            case Intrinsic.RunError:
                // System's _RunError of the code cut to a Byte, 0 without one, with SysUtils too, as dcc64 37.0's (TO-DO-PAS
                // "Native Pascal: RunError Without an Argument").
                var byteType = SystemType("Byte");
                var error = arguments.Count == 1 ? Coerce(LowerTo(arguments[0].Expression, byteType), byteType, HType.I32, arguments[0].Expression) : new Const(0, HType.I32);
                into.Add(new ExprStmt(new H.Call(SystemFunction("_RunError"), [error])) { Span = span });
                break;
            default:
                into.Add(new ExprStmt(LowerIntrinsic(intrinsic, call, arguments)) { Span = span });
                break;
        }
    }

    /// <summary>
    /// Exit: the routine's return, with its Result (in a try, at the function's end, after the finally blocks); a unit's
    /// section's and the program's main block's, to the end of their statements (EndLabel), after which the section's function
    /// runs what follows it and the main block halts; a library's block's, with ExitCode. A function's whose Result's release
    /// may run code (ResultReturnedAtEnd) goes to its end too, where the return is its last statement, and a template's whose
    /// Result is of a type parameter of values (ReturnedFlag), so that its Result is returned once, at the end, where the
    /// platform moves a counted one and keeps a large struct in place (Lowerer.Declarations.cs' ReturnedResult).
    /// </summary>
    Stmt Leave(SyntaxNode at)
    {
        if (current.ResultLocal is not null && (current.TryDepth > 0 || ResultReturnedAtEnd() || current.ReturnedFlag is not null || TemplateResultGiven())
            || current.Routine is null && current.ExitsToEnd)
        {
            if (current.ExitLabel is null) current.ExitLabel = current.NewLabel("exit");
            return new Goto(current.ExitLabel) { Span = SpanOf(at) };
        }
        // A given result's function returns without a value, its Result the storage its caller gave (Lowerer.Declarations.cs' LowerBody).
        if (current.ResultLocal is not null) return new Return(current.ResultGiven ? null : ReturnedResult(at)) { Span = SpanOf(at) };
        if (current.Routine is not null) return new Return(null) { Span = SpanOf(at) };
        return new Return(ExitCodeValue(at)) { Span = SpanOf(at) };
    }

    /// <summary>
    /// Whether Exit leaves a function by its end, where Result is returned by the function's last statement: a result whose
    /// release may run code (a variant, a record holding an interface, ReleaseRunsCode), which the platform hands to the
    /// caller as it is only from that return, where a return before it retains it and the function's end releases it, an
    /// _AddRef and a _Release that dcc64 37.0's Exit(V) does not make (TO-DO-PAS "Native Pascal: A Record Result Over 256
    /// Bytes and a COM Result of Exit(V) Counted Once, as dcc64"; tests\PascalExecution' ExitResultCounts). Not an
    /// interface's, a Native Pascal or a COM interface's, which ReturnedResult takes out of Result wherever it is returned
    /// (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"), nor a function's of another
    /// result, whose return the platform moves at Result's last use or which counts nothing.
    /// </summary>
    bool ResultReturnedAtEnd()
    {
        if (current.ResultGiven || current.Routine?.ReturnType is not { } type || !ReleaseRunsCode(type)) return false;
        var result = current.Locals.FirstOrDefault(local => local.Name == current.ResultLocal)?.Type;
        return result is not InterfaceType;
    }

    /// <summary>
    /// Whether the function is a template whose Result of a type parameter of values is ResultPlace (ResultGiven): Exit goes to its
    /// end, where its one return is, so that at an instance whose result is not given the platform returns the local it makes
    /// for ResultPlace from there alone, moving a counted value as it moved Result before (LNIR's FinalReturn).
    /// </summary>
    bool TemplateResultGiven() => current.ResultGiven && ValuedParameter(current.Routine?.ReturnType) is not null;

    TypeSymbol? SystemType(string name)
    {
        foreach (var symbol in compilation.System.Interface.Find(name) ?? [])
            if (symbol is TypeSymbol type) return type;
        return null;
    }
}
