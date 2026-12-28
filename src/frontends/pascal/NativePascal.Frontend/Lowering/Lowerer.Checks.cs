// Range and overflow checks (TO-DO-PAS "Native Pascal: Range and Overflow Checks"), as Delphi's {$R+} and {$Q+} make them,
// both off by default. Under {$R+}, a static array's index outside its bounds, and an ordinal value assigned or passed to
// a variable, a value parameter or a function's result of a type whose range does not hold the value's type's, fail as an
// index out of range: ERangeError where the program uses SysUtils, runtime error 201 without it. Under {$Q+}, +, - and *
// of integers, their unary -, Inc, Dec, Succ, Pred and Abs fail as an overflow where the result does not fit its type:
// EIntOverflow, runtime error 215; Inc and Dec store the result wrapped first, and Sqr is not checked, as dcc64 37.0's
// (TO-DO-PAS "Native Pascal: OverflowChecks' Inc and Sqr as dcc64's"; CheckedStep). A failure is the platform's own
// (Module.Failures, Lowerer.Exceptions.cs): an object of its class, made and raised where the check fails (FailureObject).
// Strings' and dynamic arrays' indexes are checked under {$R+} only, as dcc64 37.0 checks them, a nil one's as an empty one's; under {$R-} the element is read and
// written through its address, unchecked, as dcc64's, but for nil, which fails as an access through nil (TO-DO-PAS
// "Native Pascal: String and Dynamic Array Indexes Checked Only Under {$R+}, as dcc64"; CountedElement). A short string's
// index is checked under {$R+} against its declared length. The settings are those at the operation's first token.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether {$R+} (RANGECHECKS ON) is set at a node.</summary>
    static bool RangeChecks(SyntaxNode at) => at.FirstToken()?.Settings.IsOn('R') == true;

    /// <summary>Whether {$Q+} (OVERFLOWCHECKS ON) is set at a node.</summary>
    static bool OverflowChecks(SyntaxNode at) => at.FirstToken()?.Settings.IsOn('Q') == true;

    /// <summary>The integer types whose arithmetic and values are checked (Sized).</summary>
    bool Checkable(HType type) => Sized(type) is PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.I16 or PrimitiveKind.U16
        or PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.I64 or PrimitiveKind.U64 };

    /// <summary>Whether a type is an integer type or a subrange of one (not an enumeration's, a character's or a Boolean's).</summary>
    static bool IsIntegerType(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Integer;

    /// <summary>The platform's failure raised where a value of a type is expected: an object of its class, made by the module's constructor for it.</summary>
    Expr Failing(Failure failure, HType type) => new ThrowExpression(FailureObject(failure), type);

    /// <summary>The platform's failure raised as a statement: an object of its class, made by the module's constructor for it.</summary>
    Stmt Fails(Failure failure, SyntaxNode at) => new Throw(FailureObject(failure)) { Span = SpanOf(at) };

    /// <summary>
    /// The platform's own failure for an index out of range, raised as a statement where a unit's code, which knows no
    /// failure classes (they are the program's: Module.Failures, joined with it), raises one too: HNIR's StringChar of a
    /// string of one code unit at -1, which the platform fails as it fails any index outside a string, raising the class
    /// the program's module gives that failure (runtime error 201, ERangeError with SysUtils).
    /// </summary>
    static Stmt IndexFails() => new ExprStmt(new StringChar(new Const("?", HType.String), Int(-1)));

    /// <summary>
    /// A failure's object, made by HNIR's New with InstanceOnly, as the backend makes those of its own failures: a
    /// constructor alone, running no construction role of TObject's ("Across" slice 5,
    /// Documents/architecture/pascal-csharp-across-draft.md, section 7.11, item 4), so that it starts no AfterConstruction.
    /// Without SysUtils, the runtime error's constructor, which halts. With it, Exception.Create with Delphi's message, then
    /// given to System's _Raising with Skip 1 by the failing routine itself, as a raise statement gives its exception, which
    /// gives it back: the class's own constructor, which calls _Raising with Skip 2 for the backend's call from its failure
    /// helper, runs here under New's wrapper of the constructor (the backend's $new), whose frame would stand where the
    /// failing routine's does, and the exception's frames and its address, which ExceptAddr gives, would be the wrapper's
    /// (TO-DO-PAS "Native Pascal: ExceptAddr as the Raise's Address").
    /// </summary>
    Expr FailureObject(Failure failure)
    {
        if (SysUtils is null)
        {
            if (runErrors.IsEmpty) DefineFailures();
            var error = runErrors[failure];
            return new New(error.Class, error.Constructor, []) { InstanceOnly = true };
        }
        var entry = FailureClasses.First(known => known.Failure == failure);
        var className = failures.TryGetValue(failure, out var thrown) ? thrown.Class : ClassOf(SysUtilsSymbol<TypeSymbol>(entry.Class), null);
        var message = new Const(entry.Message, HType.String);
        var made = new New(className, ConstructorFunction(ExceptionCreate), [message]) { InstanceOnly = true };
        var rootType = new ClassType(ClassOf(ObjectType, null));
        usesStrings = true;
        return SystemCall("_Raising", new H.Convert(made, rootType), Int(1), new Const(false, HType.Bool), new H.Convert(NullConstant, new PointerType(HType.Void)));
    }

    /// <summary>The least and the greatest value of an integer type narrower than 64 bits.</summary>
    static (long Low, long High) RangeOf(HType type) => ((PrimitiveType)type).Kind switch
    {
        PrimitiveKind.I8 => (sbyte.MinValue, sbyte.MaxValue),
        PrimitiveKind.U8 => (0, byte.MaxValue),
        PrimitiveKind.I16 => (short.MinValue, short.MaxValue),
        PrimitiveKind.U16 => (0, ushort.MaxValue),
        PrimitiveKind.I32 => (int.MinValue, int.MaxValue),
        _ => (0, uint.MaxValue),
    };

    /// <summary>A value of Int64 (or UInt64) as an integer type narrower than 64 bits, failing where it is outside the type's range.</summary>
    Expr Narrowed(Expr value, HType wide, HType type, Failure failure)
    {
        var (low, high) = RangeOf(type);
        var kept = new LocalRef(Temporary("checked", wide));
        Expr outside = wide == HType.U64
            ? new Binary(BinaryOp.Gt, kept, new Const((ulong)high, HType.U64))
            : new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Lt, kept, new Const(low, HType.I64)), new Binary(BinaryOp.Gt, kept, new Const(high, HType.I64)));
        return new Sequence([new Assign(kept, value)], new Conditional(outside, Failing(failure, type), new H.Convert(kept, type)));
    }

    /// <summary>
    /// Left op right (+, - or *) in an integer type, failing as an overflow under {$Q+} where the result does not fit it: a
    /// type narrower than 64 bits computed in Int64, which holds any sum, difference or product of two (UInt64 for two
    /// Cardinals' product), and its range checked; Int64's and UInt64's by their results' bits, and NativeInt's and NativeUInt's
    /// as theirs (Sized).
    /// </summary>
    Expr Arithmetic(BinaryOp op, Expr left, Expr right, HType type, SyntaxNode at)
    {
        if (op is not (BinaryOp.Add or BinaryOp.Sub or BinaryOp.Mul) || !Checkable(type) || !OverflowChecks(at)) return new Binary(op, left, right);
        if (Sized(type) is var sized && sized != type)
            return new H.Convert(Arithmetic(op, new H.Convert(left, sized), new H.Convert(right, sized), sized, at), type);
        if (type != HType.I64 && type != HType.U64)
        {
            var wide = type == HType.U32 && op == BinaryOp.Mul ? HType.U64 : HType.I64;
            return Narrowed(new Binary(op, new H.Convert(left, wide), new H.Convert(right, wide)), wide, type, Failure.Overflow);
        }
        var a = new LocalRef(Temporary("left", type));
        var b = new LocalRef(Temporary("right", type));
        var r = new LocalRef(Temporary("result", type));
        return new Sequence([new Assign(a, left), new Assign(b, right), new Assign(r, new Binary(op, a, b))],
            new Conditional(Overflows(op, a, b, r, type), Failing(Failure.Overflow, type), r));
    }

    /// <summary>Whether R, A op B (+, - or *) of Int64 or UInt64 computed in its bits, overflowed its type: the condition, of locals read again.</summary>
    static Expr Overflows(BinaryOp op, Expr a, Expr b, Expr r, HType type)
    {
        if (type == HType.I64)
        {
            var zero = new Const(0L, HType.I64);
            return op switch
            {
                // The sum's sign differs from both operands'; the difference's from the left's where the operands' differ.
                BinaryOp.Add => new Binary(BinaryOp.Lt, new Binary(BinaryOp.And, new Binary(BinaryOp.Xor, a, r), new Binary(BinaryOp.Xor, b, r)), zero),
                BinaryOp.Sub => new Binary(BinaryOp.Lt, new Binary(BinaryOp.And, new Binary(BinaryOp.Xor, a, b), new Binary(BinaryOp.Xor, a, r)), zero),
                // The product divided by the left operand is not the right one; -1 times the least Int64 is the one the division cannot tell.
                _ => new Conditional(new Binary(BinaryOp.Eq, a, new Const(-1L, HType.I64)), new Binary(BinaryOp.Eq, b, new Const(long.MinValue, HType.I64)),
                    new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, a, zero), new Binary(BinaryOp.Ne, new Binary(BinaryOp.Div, r, a), b))),
            };
        }
        return op switch
        {
            BinaryOp.Add => new Binary(BinaryOp.Lt, r, a),
            BinaryOp.Sub => new Binary(BinaryOp.Lt, a, b),
            _ => new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, a, new Const(0UL, HType.U64)), new Binary(BinaryOp.Ne, new Binary(BinaryOp.Div, r, a), b)),
        };
    }

    /// <summary>
    /// Inc's and Dec's step of an integer place under {$Q+}, as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: OverflowChecks'
    /// Inc and Sqr as dcc64's"; tests\PascalExecution' OverflowChecks and OverflowStepStored): the place set to the result
    /// wrapped in its type, then the overflow failing where the result does not fit it, so that a handler of the failure finds
    /// the place wrapped. A type narrower than 64 bits computed in Int64 and its range checked, as Narrowed checks it, the
    /// amount an Int64; Int64's, UInt64's, NativeInt's and NativeUInt's by the results' bits, as Arithmetic checks them. An
    /// operation in another type of the place's size (an Integer's of a subrange 0..N lowered a Cardinal, SteppedInPlace)
    /// reads the place as that type and checks that type's range.
    /// </summary>
    H.Block CheckedStep(Expr place, BinaryOp op, Expr amount, HType type, SyntaxNode at, HType? operation = null)
    {
        var sized = Sized(operation ?? type);
        if (sized != HType.I64 && sized != HType.U64)
        {
            var (low, high) = RangeOf(sized);
            var wide = new LocalRef(Temporary("stepped", HType.I64));
            var read = Sized(type) == sized ? place : new H.Convert(place, sized);
            var outside = new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Lt, wide, new Const(low, HType.I64)), new Binary(BinaryOp.Gt, wide, new Const(high, HType.I64)));
            return H.Block.Of(new Assign(wide, new Binary(op, new H.Convert(read, HType.I64), amount)), new Assign(place, new H.Convert(wide, type)),
                new If(outside, H.Block.Of(Fails(Failure.Overflow, at)), null));
        }
        var a = new LocalRef(Temporary("left", sized));
        var b = new LocalRef(Temporary("right", sized));
        var r = new LocalRef(Temporary("result", sized));
        return H.Block.Of(new Assign(a, sized == type ? place : new H.Convert(place, sized)), new Assign(b, sized == HType.I64 ? amount : new H.Convert(amount, sized)),
            new Assign(r, new Binary(op, a, b)), new Assign(place, sized == type ? r : new H.Convert(r, type)),
            new If(Overflows(op, a, b, r, sized), H.Block.Of(Fails(Failure.Overflow, at)), null));
    }

    /// <summary>
    /// An assignment dcc64 37.0 makes a step of its place under {$Q+}, the place set to the result wrapped before the overflow
    /// fails, as Inc's (CheckedStep; its probes, TO-DO-PAS "Native Pascal: I := I + N and Succ Stored Wrapped Before the
    /// Overflow Under {$Q+}, as dcc64"; tests\PascalExecution' OverflowAssignStored and its kin): a place of a 4- or 8-byte integer type
    /// given + or - of itself and any operand (I := I + N, I := N + I, I := I - F, I := I + I), a typecast to its type around
    /// it too (I := Integer(I + N)), or Succ or Pred of itself, the operation in a type of the place's size (an Integer's of
    /// a subrange 0..N, which is lowered a Cardinal): its operator, the other operand (null for Succ and Pred's 1), the
    /// operation's type and the operation. Not I := N - I, I := I + N + 1 (whose first operation fails before the place is
    /// written), L := L * 2, a place an operand names otherwise (R.A[J] := R.A[2] + N), a narrower type's (B := Succ(B) of
    /// a Byte is not checked), nor under {$R+} a place whose type does not hold every value of the operation's (a
    /// subrange's), whose value is checked before it is written (LowerAssigned).
    /// </summary>
    (BinaryOp Op, ExpressionSyntax? Amount, TypeSymbol Operation, ExpressionSyntax At)? SteppedInPlace(AssignmentStatementSyntax assignment, TypeSymbol targetType)
    {
        if (!IsIntegerType(targetType)) return null;
        var type = Lower(targetType, assignment);
        var sized = Sized(type);
        if (sized != HType.I32 && sized != HType.U32 && sized != HType.I64 && sized != HType.U64) return null;
        bool OfPlaceSize(TypeSymbol? operation) =>
            operation is not null && Lower(operation, assignment) is var lowered && (Sized(lowered) == sized || IsSubrangeAsInteger(targetType, type) && lowered == HType.I32);
        if (RangeChecks(assignment.Value) && (TypeOf(assignment.Value) is not { Low: { } fromLow, High: { } fromHigh }
            || targetType.Low is not { } low || targetType.High is not { } high || fromLow < low || fromHigh > high))
            return null;
        var value = WithoutParentheses(assignment.Value);
        while (value is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } cast && SymbolOf(cast.Expression) is TypeSymbol && OfPlaceSize(TypeOf(cast)))
            value = WithoutParentheses(cast.Arguments.Arguments[0].Expression);
        if (!OverflowChecks(value) || TypeOf(value) is not { } valueType || !OfPlaceSize(valueType)) return null;
        if (value is BinaryExpressionSyntax { SecondOperatorToken: null } binary && binary.OperatorToken.Text is "+" or "-")
        {
            var op = binary.OperatorToken.Text == "+" ? BinaryOp.Add : BinaryOp.Sub;
            if (SamePlace(binary.Left, assignment.Target)) return (op, binary.Right, valueType, binary);
            if (op == BinaryOp.Add && SamePlace(binary.Right, assignment.Target)) return (op, binary.Left, valueType, binary);
            return null;
        }
        if (value is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } call && SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Succ or Intrinsic.Pred } step
            && SamePlace(call.Arguments.Arguments[0].Expression, assignment.Target))
            return (step.Intrinsic == Intrinsic.Succ ? BinaryOp.Add : BinaryOp.Sub, null, valueType, call);
        return null;
    }

    /// <summary>
    /// Whether two expressions name one place the same way, without a call (SteppedInPlace; a dynamic array's join assigned to
    /// it and Insert, Lowerer.Arrays.cs): a variable, a parameter, a field (of the same place), an element by the same
    /// constants or variables, a dereference of the same pointer.
    /// </summary>
    bool SamePlace(ExpressionSyntax a, ExpressionSyntax b)
    {
        a = WithoutParentheses(a);
        b = WithoutParentheses(b);
        return (a, b) switch
        {
            (IdentifierNameSyntax x, IdentifierNameSyntax y) => SymbolOf(x) is VariableSymbol or ParameterSymbol or FieldSymbol or ConstantSymbol && ReferenceEquals(SymbolOf(x), SymbolOf(y)),
            (MemberAccessExpressionSyntax x, MemberAccessExpressionSyntax y) => SymbolOf(x) is FieldSymbol && ReferenceEquals(SymbolOf(x), SymbolOf(y)) && SamePlace(x.Expression, y.Expression),
            (IndexExpressionSyntax x, IndexExpressionSyntax y) => x.Indexes.Count == y.Indexes.Count && SamePlace(x.Expression, y.Expression)
                && x.Indexes.Zip(y.Indexes).All(pair => SamePlace(pair.First, pair.Second)),
            (DereferenceExpressionSyntax x, DereferenceExpressionSyntax y) => SamePlace(x.Expression, y.Expression),
            (LiteralExpressionSyntax x, LiteralExpressionSyntax y) => x.Token.Text == y.Token.Text,
            _ => false,
        };
    }

    /// <summary>
    /// -value in an integer type, failing as an overflow under {$Q+} where the result does not fit it (the least Integer's, an
    /// unsigned value's but 0); a NativeInt's and a NativeUInt's as an Int64's and a UInt64's (Sized).
    /// </summary>
    Expr Negated(Expr value, HType type, SyntaxNode at)
    {
        if (!Checkable(type) || !OverflowChecks(at)) return new H.Unary(UnaryOp.Neg, value);
        if (Sized(type) is var sized && sized != type) return new H.Convert(Negated(new H.Convert(value, sized), sized, at), type);
        if (type != HType.I64 && type != HType.U64) return Narrowed(new H.Unary(UnaryOp.Neg, new H.Convert(value, HType.I64)), HType.I64, type, Failure.Overflow);
        var kept = new LocalRef(Temporary("negated", type));
        Expr overflow = type == HType.I64
            ? new Binary(BinaryOp.Eq, kept, new Const(long.MinValue, HType.I64))
            : new Binary(BinaryOp.Ne, kept, new Const(0UL, HType.U64));
        return new Sequence([new Assign(kept, value)], new Conditional(overflow, Failing(Failure.Overflow, type), new H.Unary(UnaryOp.Neg, kept)));
    }

    /// <summary>
    /// An expression assigned or passed to a place of a type, converted to it; under {$R+} an ordinal value whose type's
    /// range the target type's does not hold is checked against the target's, and fails as an index out of range where it
    /// is outside. A constant is not, the binder checks it, but for an integer constant beyond an integer target's bounds,
    /// which the binder warns of (W1012) and which fails when it is reached, as dcc64 37.0's does (IntegerConstantBeyond).
    /// </summary>
    Expr LowerAssigned(ExpressionSyntax expression, TypeSymbol? target)
    {
        if (target is not null && RangeChecks(expression) && IntegerConstantBeyond(expression, target)) return Failing(Failure.IndexOutOfRange, Lower(target, expression));
        if (target is null || !RangeChecks(expression) || TypeOf(expression) is not { } from || compilation.GetConstantValue(expression) is not null
            || from.Low is not { } fromLow || from.High is not { } fromHigh || target.Low is not { } low || target.High is not { } high
            || fromLow >= low && fromHigh <= high)
            return LowerTo(expression, target);
        var fromType = Lower(from, expression);
        var toType = Lower(target, expression);
        if (!Checkable(fromType) && fromType != HType.Char || !Checkable(toType) && toType != HType.Char) return LowerTo(expression, target);
        var wide = Sized(fromType) == HType.U64 ? HType.U64 : HType.I64;
        var kept = new LocalRef(Temporary("ranged", fromType));
        var value = Coerce(kept, fromType, wide, expression);
        Expr? outside = null;
        if (fromLow < low) outside = Below(value, low, wide);
        if (fromHigh > high) outside = outside is null ? Above(value, high, wide) : new Binary(BinaryOp.LogicalOr, outside, Above(value, high, wide));
        return new Sequence([new Assign(kept, LowerExpression(expression))],
            new Conditional(outside!, Failing(Failure.IndexOutOfRange, toType), Coerce(kept, from, toType, expression)));
    }

    /// <summary>
    /// Whether an expression is an integer constant beyond an integer type's bounds, which the binder warned of (W1012) and
    /// which is converted cut to the type, failing under {$R+} as dcc64 37.0's does (TO-DO-PAS "Native Pascal: W1012 for an
    /// Integer Constant Assigned Beyond Its Type"): an untyped constant, a constant expression, another type's typecast; not
    /// a typecast's constant of the type itself (TSmall(20)), which is taken as it is.
    /// </summary>
    bool IntegerConstantBeyond(ExpressionSyntax expression, TypeSymbol target)
    {
        if (!IsIntegerType(target) || target.Low is not { } low || target.High is not { } high || TypeOf(expression) is not { } type || !IsIntegerType(type)) return false;
        decimal? ordinal = compilation.GetConstantValue(expression) switch { long signed => signed, ulong unsigned => unsigned, _ => null };
        if (ordinal is not { } given || given >= low && given <= high) return false;
        return !((type == target || TypeRelations.SameType(target, type)) && compilation.IsTypecastConstant(expression, null));
    }

    /// <summary>Value below a bound, in Int64 or UInt64; true where the bound is above all of the type's values.</summary>
    static Expr Below(Expr value, decimal bound, HType wide)
    {
        if (wide == HType.U64) return bound > ulong.MaxValue ? new Const(true, HType.Bool) : new Binary(BinaryOp.Lt, value, new Const((ulong)bound, HType.U64));
        return bound > long.MaxValue ? new Const(true, HType.Bool) : new Binary(BinaryOp.Lt, value, new Const((long)bound, HType.I64));
    }

    /// <summary>Value above a bound, in Int64 or UInt64; true where the bound is below all of the type's values.</summary>
    static Expr Above(Expr value, decimal bound, HType wide)
    {
        if (wide == HType.U64) return bound < 0 ? new Const(true, HType.Bool) : new Binary(BinaryOp.Gt, value, new Const((ulong)bound, HType.U64));
        return bound < long.MinValue ? new Const(true, HType.Bool) : new Binary(BinaryOp.Gt, value, new Const((long)bound, HType.I64));
    }

    /// <summary>
    /// A static array's index less its low bound (in Int64), failing as an index out of range under {$R+} where it is not
    /// below the count. A constant index within the bounds is not checked; one beyond them, which the binder warns of
    /// (W1012), fails when it is reached, as dcc64 37.0's does.
    /// </summary>
    Expr IndexChecked(Expr offset, long low, long count, ExpressionSyntax position)
    {
        if (!RangeChecks(position)) return offset;
        if (Ordinal(compilation.GetConstantValue(position)) is { } ordinal && ordinal - low >= 0 && ordinal - low < count) return offset;
        var kept = new LocalRef(Temporary("index", HType.I64));
        return new Sequence([new Assign(kept, offset)], new Conditional(new Binary(BinaryOp.Ge, new H.Convert(kept, HType.U64), new Const((ulong)count, HType.U64)),
            Failing(Failure.IndexOutOfRange, HType.I64), kept));
    }

    /// <summary>
    /// The index out of range's failure where a value of a type is expected: the module's (Failing), or in a unit's code,
    /// which knows no failure classes, the platform's own (IndexFails).
    /// </summary>
    Expr RangeFailing(HType type) => unitMode ? new Sequence([IndexFails()], new Default(type)) : Failing(Failure.IndexOutOfRange, type);

    /// <summary>
    /// The element at a zero-based index of a long string, a byte string or a dynamic array (<paramref name="reference"/>, of
    /// HNIR's <paramref name="referenceType"/>), a place to read and write, as dcc64 37.0 reaches it (TO-DO-PAS "Native
    /// Pascal: String and Dynamic Array Indexes Checked Only Under {$R+}, as dcc64", its probes): the index evaluated, then
    /// the reference's bits read where it is (a value that is no place kept in a temporary first, counted), and the element
    /// reached through its data's address (the object ABI's DataOffset). Under {$R+} an index outside the count (the
    /// reference's length less <paramref name="lengthLess"/>, a byte string's #0 and code page; 0 for nil) fails as an index
    /// out of range, nil's too, as dcc64's range check; under {$R-} the element is unchecked, read or written past the end
    /// as dcc64's is, but nil fails as an access through nil (HNIR's length of it), as dcc64's read through nil does.
    /// </summary>
    Expr CountedElement(Expr reference, HType referenceType, Expr index, HType element, int lengthLess, SyntaxNode at)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var at32 = new LocalRef(Temporary("index", HType.I32));
        Expr place = reference;
        if (!IsHnirPlace(reference))
        {
            var kept = new LocalRef(Temporary("indexed", referenceType));
            statements.Add(new Assign(kept, reference));
            place = kept;
        }
        statements.Add(new Assign(at32, index));
        var bits = new LocalRef(Temporary("bits", NativeUnsigned));
        statements.Add(new Assign(bits, new Deref(new H.Convert(new AddressOf(place), new PointerType(NativeUnsigned)))));
        Expr held = new Deref(new H.Convert(new AddressOf(bits), new PointerType(referenceType)));
        Expr length = referenceType is StringType ? new StringLength(held) : new ArrayLength(held);
        if (RangeChecks(at))
        {
            if (lengthLess != 0) length = new Binary(BinaryOp.Sub, length, Int(lengthLess));
            Expr count = new Conditional(new Binary(BinaryOp.Eq, bits, NativeUConst(0)), Int(0), length);
            var outside = new Binary(BinaryOp.Ge, new H.Convert(at32, HType.U32), new H.Convert(count, HType.U32));
            statements.Add(new ExprStmt(new Conditional(outside, RangeFailing(HType.I32), at32)));
        }
        else statements.Add(new ExprStmt(length));
        var data = new H.Convert(new Binary(BinaryOp.Add, bits, NativeUConst((ulong)DataOffset)), new PointerType(element));
        return new Deref(new Sequence(statements.ToImmutable(), new Binary(BinaryOp.Add, data, new H.Convert(at32, NativeSigned)))) { Span = SpanOf(at) };
    }

    /// <summary>
    /// A one-based index of a long string or a byte string written (S[I] := C, by System's _StrSetChar or _LStrSetChar): under
    /// {$R+} checked against the string's count where the string is (<paramref name="place"/>, read again, its length
    /// <paramref name="lengthOf"/> 0 for nil), failing as an index out of range outside 1..Length, as dcc64 37.0's; under
    /// {$R-} as it is, the System routine writing it unchecked (TO-DO-PAS "Native Pascal: String and Dynamic Array Indexes
    /// Checked Only Under {$R+}, as dcc64").
    /// </summary>
    Expr WrittenIndex(Expr index, Func<Expr> lengthOf, SyntaxNode at)
    {
        if (!RangeChecks(at)) return index;
        var kept = new LocalRef(Temporary("index", HType.I32));
        var outside = new Binary(BinaryOp.Ge, new H.Convert(new Binary(BinaryOp.Sub, kept, Int(1)), HType.U32), new H.Convert(lengthOf(), HType.U32));
        return new Sequence([new Assign(kept, index)], new Conditional(outside, RangeFailing(HType.I32), kept));
    }
}
