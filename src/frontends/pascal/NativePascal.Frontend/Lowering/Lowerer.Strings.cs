// Strings (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets"): Delphi's string is HNIR's counted UTF-16 string, nil its
// null, which every operation here takes as the empty string, as Delphi does: Length is 0 for it, and = finds it equal to
// ''. A character where a string is expected is a string of it. + joins strings (HNIR's concatenation, which takes null as
// empty); = and <> compare the characters (HNIR's equality, each side joined with '' first, which makes nil '' and leaves
// any other string as it is), <, <=, > and >= them in order (the System unit's _StrCompare). HNIR's strings never change, so
// what changes a string makes a new one, as copy-on-write does with a string that is shared: S[I] := C, SetLength, Delete
// and Insert call the System unit's routines with S's place.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    static readonly Const NullConstant = new(null, HType.Null);
    static readonly Const EmptyString = new("", HType.String);

    static Const Int(int value) => new(value, HType.I32);

    /// <summary>
    /// A value used more than once: a local, a parameter or a constant as it is, a value's bits read as another type's
    /// (Reinterpret: a temporary's address read after the statement that sets it) read again at each use, so that no
    /// temporary of the routine's holds a string read from an ordinal's bits (Lowerer.ReferenceBits.cs), a call's result kept
    /// in its hidden local read there (Lowerer.DiscardedResults.cs' AsKeptResult), so that no temporary holds it once more,
    /// anything else kept in a temporary first.
    /// </summary>
    Expr Once(Expr value, HType type, Func<Expr, Expr> use)
    {
        if (value is LocalRef or ParamRef or Const) return use(value);
        if (AsKeptResult(value) is var (keeping, local)) return new Sequence(keeping, use(local));
        if (value is Sequence { Value: Deref { Pointer: H.Convert { Value: AddressOf { Place: LocalRef } } } read } bits) return new Sequence(bits.Statements, use(read));
        var kept = Temporary("value", type);
        return new Sequence([new Assign(new LocalRef(kept), value)], use(new LocalRef(kept)));
    }

    /// <summary>A string's length, 0 for nil.</summary>
    Expr StringLengthOf(Expr text)
    {
        if (text is Const { Value: string constant }) return Int(constant.Length);
        if (text is Const) return Int(0);
        return OnceOrRead(text, value => new Conditional(new Binary(BinaryOp.Eq, value, NullConstant), Int(0), new StringLength(value)));
    }

    /// <summary>
    /// A string used more than once where nothing between its uses can change it: a global or a field reached through
    /// places read again at each use, so that no temporary holds it after the expression, which would make it shared
    /// and copy the next write of its characters (TO-DO-PAS "Platform: A String's Characters Written in Place"); another
    /// value kept once.
    /// </summary>
    Expr OnceOrRead(Expr text, Func<Expr, Expr> use) => OnceOrRead(text, HType.String, use);

    /// <summary>A value of a type used more than once: a plain place read again at each use, another value kept once.</summary>
    Expr OnceOrRead(Expr value, HType type, Func<Expr, Expr> use) => IsPlainPlace(value) ? use(value) : Once(value, type, use);

    /// <summary>A variable, or a field of one reached through fields: read again, the same value, with nothing run.</summary>
    static bool IsPlainPlace(Expr place) => place is LocalRef or ParamRef or GlobalRef || place is FieldRef field && IsPlainPlace(field.Instance);

    /// <summary>
    /// An expression as a string: a character a string of it, a byte string or a short string its characters, an array of
    /// characters, an open one too, its characters (Lowerer.CharArrays.cs).
    /// </summary>
    Expr AsString(ExpressionSyntax expression)
    {
        if (compilation.GetConstantValue(expression) is { } value) return ConstantValue(value, HType.String, expression);
        // A record's value its class operator Implicit converts to text beside a string, an AnsiString's bytes as UTF-16.
        if (RecordText(expression) is var (text, textType)) return TypeRelations.IsByteString(textType) ? SystemCall("_UStrFromLStr", text) : text;
        if (IsNarrowString(TypeOf(expression))) return NarrowToUnicode(expression);
        if (TypeOf(expression) is { } type && TypeRelations.TextArrayElement(type) is { } element)
            return element.Size == 1 ? SystemCall("_UStrFromLStr", CharArrayText(expression, element)) : CharArrayText(expression, element);
        return Coerce(LowerExpression(expression), TypeOf(expression), HType.String, expression);
    }

    /// <summary>
    /// A record's value beside a long string in + or a comparison that its class operator Implicit converts to text, as the
    /// binder chose it (PascalCompilation.GetRecordText; Binder.RecordAsText: a string, an AnsiString or a WideString): the
    /// operator's result converted to that type, and the type; one evaluated before the expression's reads is a call's
    /// (Lowerer.Order.cs), already that text. Null for any other operand.
    /// </summary>
    (Expr Text, TypeSymbol Type)? RecordText(ExpressionSyntax operand) =>
        compilation.GetRecordText(operand) is { } type ? (EvaluatedValue(operand) ?? LowerTo(operand, type), type) : null;

    /// <summary>A character as a string of one.</summary>
    Expr CharToString(Expr character, HType from) =>
        character is Const { Value: char constant } ? new Const(constant.ToString(), HType.String)
            : new H.Call(SystemFunction("_StrOfChar"), [from == HType.Char ? character : new H.Convert(character, HType.Char)]);

    /// <summary>
    /// PChar(C), PWideChar(C) or PAnsiChar(C) of a character that is no constant, as dcc64 37.0 casts one (TO-DO-PAS "Native
    /// Pascal: PChar of a Character Variable"): the characters of a string made of the character, a PAnsiChar's an AnsiString
    /// in the system's code page (a WideChar converted to it), a PChar's of an AnsiChar the character that code page gives,
    /// kept in a temporary of the routine's, which holds it until the routine ends or the cast is evaluated again, as Delphi
    /// keeps the string it makes.
    /// </summary>
    Expr CharPointer(ExpressionSyntax character, TypeSymbol target, SyntaxNode at)
    {
        var to = Lower(target, at);
        if (TextOf(target) == Text.PAnsiChar)
            return Once(ToBytes(character, 0), BytesType, bytes => Coerce(SystemCall("_LStrPChar", bytes), BytePointer, to, at));
        var text = TextOf(TypeOf(character)) == Text.AnsiChar ? SystemCall("_UStrFromLStr", ToBytes(character, 0)) : AsString(character);
        return Once(text, HType.String, chars => Coerce(SystemCall("_PCharOf", chars), new PointerType(HType.Char), to, at));
    }

    /// <summary>Strings compared: = and <> by HNIR's equality, with nil as '', the others by _StrCompare.</summary>
    Expr CompareStrings(BinaryOp kind, Expr left, Expr right)
    {
        if (kind is BinaryOp.Eq or BinaryOp.Ne)
        {
            if (left is Const { Value: "" or null }) return new Binary(kind, StringLengthOf(right), Int(0));
            if (right is Const { Value: "" or null }) return new Binary(kind, StringLengthOf(left), Int(0));
            if (left is not Const && right is not Const)
            {
                left = new Binary(BinaryOp.Add, left, EmptyString);
                right = new Binary(BinaryOp.Add, right, EmptyString);
            }
            return new Binary(kind, left, right);
        }
        return new Binary(kind, new H.Call(SystemFunction("_StrCompare"), [left, right]), Int(0));
    }

    /// <summary>
    /// S[I] := C: S made a new string with C at I, by the System unit's _StrSetChar with S's place, I checked under {$R+} only
    /// (WrittenIndex).
    /// </summary>
    Stmt SetStringChar(IndexExpressionSyntax target, ExpressionSyntax value)
    {
        var position = target.Indexes[0];
        var index = WrittenIndex(Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), () => StringLengthOf(Place(target.Expression)), target);
        return new ExprStmt(new H.Call(SystemFunction("_StrSetChar"), [Place(target.Expression), index, LowerTo(value, CharType)])) { Span = SpanOf(target) };
    }

    /// <summary>
    /// S[I] of a long string's or a byte string's character, or PS[I, J] of one reached through a typed pointer that moves by
    /// an index (Lowerer.MovedIndexes.cs), as a place passed by reference (a var or an out argument, typed or untyped),
    /// changed by Inc or Dec, or a typecast of it of one size so used or addressed (Lowerer.RecordTypecasts.cs'
    /// RecordOrdinalPlace), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Inc(Byte(S[2])) and a Typecast Character Given
    /// to a var Parameter, as dcc64"): the string's place taken once, the string made the variable's own there first (a long
    /// string by UniqueString, which copies a shared one or a literal; a byte string copied by _LStrCopy where its count, at
    /// 8 in the object, is not 1), then the character where it is, its index checked under {$R+} as a read checks it
    /// (CountedElement), so that another variable holding the string does not see the write. Null for any other expression;
    /// a short string's character is a place as it is (NarrowIndex).
    /// </summary>
    Expr? OwnCharacter(ExpressionSyntax expression)
    {
        if (WithoutParentheses(expression) is not IndexExpressionSyntax index
            || (index.Indexes.Count == 1 ? IsPlace(index.Expression) ? TypeOf(index.Expression) : null : MovedCountedText(index)) is not { } indexed)
            return null;
        bool bytes = TextOf(indexed) == Text.Bytes;
        var textType = bytes ? BytesType : Lower(indexed, index);
        if (!bytes && !(TypeRelations.Root(indexed).TypeKind == TypeKind.String && textType is StringType)) return null;
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var held = new LocalRef(Temporary("text", new PointerType(textType)));
        var textPlace = index.Indexes.Count == 1 ? Place(index.Expression) : MovedLevels(index)!.Value.Place;
        statements.Add(new Assign(held, new H.AddressOf(textPlace)));
        var text = new Deref(held);
        if (bytes) OwnBytes(held, statements);
        else statements.Add(new ExprStmt(new UniqueString(text, null) { Span = SpanOf(index) }));
        var position = index.Indexes[index.Indexes.Count - 1];
        var offset = new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), Int(1));
        var character = (Deref)CountedElement(text, textType, offset, bytes ? HType.U8 : HType.Char, bytes ? 3 : 0, index);
        return new Deref(new Sequence(statements.ToImmutable(), character.Pointer)) { Span = SpanOf(index) };
    }

    /// <summary>
    /// @S[I] of a long string's or a byte string's character, or @PS[I, J] of one through a pointer that moves by an index
    /// (Lowerer.MovedIndexes.cs), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: @S[I] of a String Made Its Own First, as
    /// dcc64", its probes): the string's place taken once, the string made the variable's own there first where it is not
    /// empty (a long string by UniqueString, which copies a shared one or a literal; a byte string by OwnBytes), so that a
    /// write through the address changes no other variable; then, under {$R+}, the index checked against its count (0 for
    /// nil), and the character's address, an empty string's the index's offset from nil (@S[1] nil), as dcc64's. A const
    /// parameter's string, or one in a const parameter's record, is no variable's own (dcc64 makes it no one's): null for it,
    /// and for any expression that is not a variable's long or byte string's character, which @ reads where it is.
    /// </summary>
    Expr? OwnCharacterAddress(IndexExpressionSyntax index)
    {
        if ((index.Indexes.Count == 1 ? IsPlace(index.Expression) ? TypeOf(index.Expression) : null : MovedCountedText(index)) is not { } indexed
            || index.Indexes.Count == 1 && InConstParameter(index.Expression))
            return null;
        bool bytes = TextOf(indexed) == Text.Bytes;
        var textType = bytes ? BytesType : Lower(indexed, index);
        if (!bytes && !(TypeRelations.Root(indexed).TypeKind == TypeKind.String && textType is StringType)) return null;
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var held = new LocalRef(Temporary("text", new PointerType(textType)));
        statements.Add(new Assign(held, new H.AddressOf(index.Indexes.Count == 1 ? Place(index.Expression) : MovedLevels(index)!.Value.Place)));
        var zero = NativeUConst(0);
        if (bytes) OwnBytes(held, statements);
        else
        {
            // An empty string, nil or a literal '', is left as it is (DataOfReference 0).
            var before = new LocalRef(Temporary("bits", NativeUnsigned));
            statements.Add(new Assign(before, new Deref(new H.Convert(held, new PointerType(NativeUnsigned)))));
            var made = new Sequence([new ExprStmt(new UniqueString(new Deref(held), null) { Span = SpanOf(index) })], Int(0));
            statements.Add(new ExprStmt(new Conditional(new Binary(BinaryOp.Ne, DataOfReference(before, textType), zero), made, Int(0))));
        }
        var position = index.Indexes[^1];
        var offset = new LocalRef(Temporary("index", HType.I32));
        statements.Add(new Assign(offset, new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), Int(1))));
        var bits = new LocalRef(Temporary("bits", NativeUnsigned));
        statements.Add(new Assign(bits, new Deref(new H.Convert(held, new PointerType(NativeUnsigned)))));
        if (RangeChecks(index))
        {
            Expr text = new Deref(new H.Convert(new H.AddressOf(bits), new PointerType(textType)));
            Expr length = bytes ? new Binary(BinaryOp.Sub, new ArrayLength(text), Int(3)) : new StringLength(text);
            Expr count = new Conditional(new Binary(BinaryOp.Eq, bits, zero), Int(0), length);
            statements.Add(new ExprStmt(new Conditional(new Binary(BinaryOp.Ge, new H.Convert(offset, HType.U32), new H.Convert(count, HType.U32)),
                RangeFailing(HType.I32), offset)));
        }
        Expr data = bytes ? new Conditional(new Binary(BinaryOp.Eq, bits, zero), zero, new Binary(BinaryOp.Add, bits, NativeUConst((ulong)DataOffset)))
            : DataOfReference(bits, textType);
        Expr scaled = new Binary(BinaryOp.Mul, new H.Convert(new H.Convert(offset, NativeSigned), NativeUnsigned), NativeUConst(bytes ? 1UL : 2UL));
        return new Sequence(statements.ToImmutable(), new H.Convert(new Binary(BinaryOp.Add, data, scaled), new PointerType(bytes ? HType.U8 : HType.Char)))
            { Span = SpanOf(index) };
    }

    /// <summary>Whether a place is a const parameter, or a field of a record or an element of a static array in one, at any depth.</summary>
    bool InConstParameter(ExpressionSyntax place) => WithoutParentheses(place) switch
    {
        MemberAccessExpressionSyntax member when SymbolOf(member) is FieldSymbol && TypeOf(member.Expression) is { } owner
            && TypeRelations.Root(owner).TypeKind == TypeKind.Record => InConstParameter(member.Expression),
        IndexExpressionSyntax element when TypeOf(element.Expression) is { } array && TypeRelations.Root(array).TypeKind == TypeKind.Array
            => InConstParameter(element.Expression),
        var name => SymbolOf(name) is ParameterSymbol { Modifier: ParameterModifier.Const or ParameterModifier.ConstRef },
    };

    /// <summary>
    /// The statements that make the byte string at a place's address (held) the variable's own, as dcc64 37.0 makes it
    /// unique: copied by _LStrCopy where its count, at pointerSize in the object (8 on 64-bit, 4 on Win32), is not 1
    /// (shared, or a constant's, negative), read through the address, which no count changes.
    /// </summary>
    void OwnBytes(LocalRef held, ImmutableArray<Stmt>.Builder statements)
    {
        var text = new Deref(held);
        var bits = new LocalRef(Temporary("bits", NativeUnsigned));
        statements.Add(new Assign(bits, new Deref(new H.Convert(held, new PointerType(NativeUnsigned)))));
        var count = new Deref(new H.Convert(new Binary(BinaryOp.Add, bits, NativeUConst((ulong)pointerSize)), new PointerType(HType.I32)));
        var copied = new Sequence([new Assign(text, SystemCall("_LStrCopy", text, Int(1), Int(int.MaxValue)))], Int(0));
        statements.Add(new ExprStmt(new Conditional(new Binary(BinaryOp.Ne, bits, NativeUConst(0)),
            new Conditional(new Binary(BinaryOp.Ne, count, Int(1)), copied, Int(0)), Int(0))));
    }

    /// <summary>
    /// Whether a type is a long string or a byte string, whose count a program sees (StringRefCount): string, UnicodeString,
    /// AnsiString, UTF8String, RawByteString, AnsiString(N) and the types declared as them; not a WideString, which Delphi
    /// does not count (COM's BSTR, copied where it is given), nor a short string.
    /// </summary>
    static bool IsCountedText(TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.String, MaxLength: null } root
        && !root.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether a routine holds a value parameter of a long string or a byte string for its call (LowerBody), as an
    /// interface's (Lowerer.InterfaceParameters.cs' HeldParameter): one not taken by reference that its body or a routine
    /// nested in it names, which dcc64 37.0's routine holds while it runs, one count more, and none it never names (TO-DO-PAS
    /// "Native Pascal: String Reference Counts Where Section 16, Item 155 Lists Them, as dcc64", its probes); its caller
    /// gives it the argument borrowed (BorrowedArgument).
    /// </summary>
    bool HoldsStringParameter(ParameterSymbol parameter, SyntaxNode body) =>
        parameter.Modifier == ParameterModifier.Value && !referencedParameters.Contains(parameter) && IsCountedText(parameter.Type) && NamesParameter(body, parameter);

    /// <summary>
    /// Whether an assignment's place shares a string constant it is given, as dcc64 37.0's: a local variable or a value
    /// parameter of the routine's own (OwnPlaceForResult), a field of a record or an element of a static array in one, at
    /// any depth. A global, a class's field, a dynamic array's element, a pointer's target, a var or an out parameter, Result
    /// and the function's name are given a copy (CopiedConstant).
    /// </summary>
    bool SharesConstant(ExpressionSyntax target) => WithoutParentheses(target) switch
    {
        IdentifierNameSyntax name when IsResultName(name) => false,
        IdentifierNameSyntax name => Storage(SymbolOf(name)) switch
        {
            VariableSymbol { VariableKind: VariableKind.Local } local => OwnPlaceForResult(local),
            ParameterSymbol { Modifier: ParameterModifier.Value } parameter => !referencedParameters.Contains(parameter) && OwnPlaceForResult(parameter),
            _ => false,
        },
        MemberAccessExpressionSyntax member => SymbolOf(member) is FieldSymbol { IsClassVar: false } && TypeOf(member.Expression) is { } owner
            && TypeRelations.Root(owner).TypeKind == TypeKind.Record && SharesConstant(member.Expression),
        IndexExpressionSyntax index => TypeOf(index.Expression) is { } indexed && TypeRelations.Root(indexed).TypeKind == TypeKind.Array
            && SharesConstant(index.Expression),
        _ => false,
    };

    /// <summary>
    /// A string constant's value given to a place that does not share it (SharesConstant): a copy of its own, count 1, as
    /// dcc64 37.0 copies a constant's string into a global, a class's field, a dynamic array's element, a pointer's target, a
    /// var or an out parameter, Result and Exit's value (TO-DO-PAS "Native Pascal: String Reference Counts Where Section 16,
    /// Item 155 Lists Them, as dcc64", its probes): a long string's by _StrOfChars, a byte string's by _LStrCopy. Any other
    /// value as it was lowered, '' among them.
    /// </summary>
    Expr CopiedConstant(ExpressionSyntax value, TypeSymbol? type, Expr lowered)
    {
        if (IsCountedText(type) && compilation.GetConstantValue(value) is not (string or char)) return OwnedCopy(value, type, lowered);
        if (!IsCountedText(type) || compilation.GetConstantValue(value) is not (string or char) || lowered is Const { Value: null or "" }) return lowered;
        if (TextOf(type) == Text.Bytes) return SystemCall("_LStrCopy", lowered, Int(1), Int(int.MaxValue));
        if (lowered is not Const { Value: string text }) return lowered;
        return Coerce(SystemCall("_StrOfChars", SystemCall("_PCharOf", lowered), Int(text.Length)), HType.String, Lower(type, value), value);
    }

    /// <summary>
    /// A string read from a place (a variable, a parameter, a field, an element, a pointer's target) given to a place that
    /// does not share a constant's string (SharesConstant): copied where it holds a constant's, count -1, as dcc64 37.0's
    /// assignment there copies it, which a local's shares (TO-DO-PAS "Native Pascal: What Section 16, Item 155 Still Lists of
    /// String Counts, as dcc64", its probes: G := S after S := 'abc', FText := Value of a property's writer given 'xyz', count
    /// 1); System's _StrOwnedCopy and _LStrOwnedCopy, which give any other string as it is, their const parameter given the
    /// place borrowed (BorrowedRead), as a const parameter of a string is given its argument, so that the place is retained
    /// once, by the assignment, as before. Not a place of System's own, whose routines are those helpers; any other value as
    /// it was lowered.
    /// </summary>
    Expr OwnedCopy(ExpressionSyntax value, TypeSymbol? type, Expr lowered)
    {
        if (lowered is not (LocalRef or ParamRef or GlobalRef or FieldRef or ArrayElement or Deref) || TypeOf(value) is not { } given
            || !IsCountedText(given) || TextOf(given) != TextOf(type) || SymbolAt(value) is { Unit.Name: "System" })
            return lowered;
        var read = BorrowedRead(lowered, value);
        if (TextOf(type) == Text.Bytes) return SystemCall("_LStrOwnedCopy", read);
        return Coerce(SystemCall("_StrOwnedCopy", read), HType.String, Lower(type, value), value);
    }

    TypeSymbol? CharType => SystemType("Char");

    TypeSymbol? IntegerType => SystemType("Integer");

    /// <summary>The System routines of strings: Copy, Delete, Insert, Pos, SetLength, Concat, SetString, UniqueString, UpCase.</summary>
    Expr? StringIntrinsic(Intrinsic intrinsic, SyntaxNode call, IReadOnlyList<ArgumentSyntax> arguments)
    {
        Expr Integer(int index, int fallback) =>
            index < arguments.Count ? LowerTo(arguments[index].Expression, IntegerType) : Int(fallback);
        switch (intrinsic)
        {
            case Intrinsic.Copy:
                return new H.Call(SystemFunction("_StrCopy"), [AsString(arguments[0].Expression), Integer(1, 1), Integer(2, int.MaxValue)]);
            case Intrinsic.Delete:
                return new H.Call(SystemFunction("_StrDelete"), [Place(arguments[0].Expression), Integer(1, 1), Integer(2, 0)]);
            case Intrinsic.Insert:
                return new H.Call(SystemFunction("_StrInsert"), [AsString(arguments[0].Expression), Place(arguments[1].Expression), Integer(2, 1)]);
            case Intrinsic.Pos:
                return new H.Call(SystemFunction("_StrPos"), [AsString(arguments[0].Expression), AsString(arguments[1].Expression), Integer(2, 1)]);
            case Intrinsic.SetLength:
                return new H.Call(SystemFunction("_StrSetLength"), [Place(arguments[0].Expression), Integer(1, 0)]);
            case Intrinsic.Concat:
            {
                Expr joined = AsString(arguments[0].Expression);
                for (int i = 1; i < arguments.Count; i++) joined = new Binary(BinaryOp.Add, joined, AsString(arguments[i].Expression));
                return arguments.Count == 1 ? new Binary(BinaryOp.Add, joined, EmptyString) : joined;
            }
            case Intrinsic.SetString:
            {
                var (pointer, wide) = SetStringBuffer(arguments[1].Expression);
                var count = new LocalRef(Temporary("len", HType.I32));
                var target = Place(arguments[0].Expression);
                if (pointer is null)
                {
                    var allocated = new LocalRef(Temporary("str", HType.String));
                    return new Sequence([
                        new Assign(count, Integer(2, 0)),
                        new Assign(allocated, EmptyString),
                        new ExprStmt(new H.Call(SystemFunction("_StrSetLength"), [allocated, count])),
                        new Assign(target, allocated),
                    ], Int(0));
                }
                var ptrType = wide ? new PointerType(HType.Char) : BytePointer;
                var held = new LocalRef(Temporary("buf", ptrType));
                var allocatedStr = new LocalRef(Temporary("str", HType.String));
                Expr makeNil = new Sequence([
                    new Assign(allocatedStr, EmptyString),
                    new ExprStmt(new H.Call(SystemFunction("_StrSetLength"), [allocatedStr, count])),
                ], allocatedStr);
                Expr fromChars = wide
                    ? new H.Call(SystemFunction("_StrOfChars"), [held, count])
                    : SystemCall("_UStrFromLStr", SystemCall("_LStrFromChars", held, count, CodePage(0, call)));
                var made = new Conditional(new Binary(BinaryOp.Eq, held, new H.Convert(NullConstant, ptrType)), makeNil, fromChars);
                return new Sequence([
                    new Assign(held, pointer),
                    new Assign(count, Integer(2, 0)),
                    new Assign(target, made),
                ], Int(0));
            }
            case Intrinsic.UniqueString:
                // S made its own (TO-DO-PAS "Platform: A String's Characters Written in Place"), so that writing through
                // PChar(S) changes no other string.
                return new Sequence([new ExprStmt(new UniqueString(Place(arguments[0].Expression), null) { Span = SpanOf(call) })], Int(0));
            case Intrinsic.UpCase:
            {
                var type = Lower(TypeOf(arguments[0].Expression), arguments[0].Expression);
                var lower = ConstantValue('a', type, call);
                var upper = ConstantValue('z', type, call);
                return Once(LowerExpression(arguments[0].Expression), type, c => new Conditional(
                    new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ge, c, lower), new Binary(BinaryOp.Le, c, upper)),
                    new H.Convert(new Binary(BinaryOp.Sub, new H.Convert(c, HType.I32), Int(32)), type), c));
            }
            default:
                return null;
        }
    }
}
