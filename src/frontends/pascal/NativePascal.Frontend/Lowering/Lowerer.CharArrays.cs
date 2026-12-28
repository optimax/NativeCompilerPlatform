// Zero-based arrays of characters as null-terminated strings, Delphi's extended syntax (TO-DO-PAS "Native Pascal: Zero-Based
// Character Arrays as Null-Terminated Strings"; TypeRelations.ZeroBasedCharElement). Such an array where a PChar or a
// PAnsiChar is expected is its first element's address, the array's own place (a value that is not one kept in a
// temporary); as a string (an assignment, a typecast, an argument, Write), its characters up to its first #0, or all of
// them where it has none (System's _StrOfCharArray and _LStrOfCharArray), converted to the string's type as a PChar's
// or a PAnsiChar's characters are, but an array of AnsiChar's bytes taken as they are into a byte string. An array of
// characters of other bounds as a string is all its characters, #0 among them (TO-DO-PAS "Native Pascal: Character Arrays
// Assigned to a String as dcc64"); Copy of one copies from that string (TO-DO-PAS "Native Pascal: Copy of an Array of
// Characters").
// A PChar, a PAnsiChar or an array of characters of one index compared with or joined to a string, a character or a
// string constant is a string, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Strings Compared With PChars and Character
// Arrays"; Binder.TypeChars): a PChar's characters up to their #0 ('' for nil), a PAnsiChar's bytes in the system's code
// page, an array's characters up to its first #0 where its index starts at 0 and all of them otherwise
// (TypeRelations.CharArrayElement), an array of Char's converted to the system's code page beside a byte string, and a
// Char to it beside a PAnsiChar or an array of AnsiChar; then compared or joined as byte strings where both sides are in
// one code page, as strings otherwise. An array of AnsiChar joined to a character constant or another such array is a
// short string, its bytes joined (TO-DO-PAS "Native Pascal: An Array of AnsiChar Joined to a Constant as a ShortString").
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// A zero-based array of characters as a pointer to its characters, any array of characters
    /// (TypeRelations.TextArrayElement, an open one too) as a long string; null for any other conversion. An array of
    /// AnsiChar's bytes are a byte string's as they are, in the string type's code page, as dcc64 37.0 gives them to an
    /// AnsiString(1251) or a UTF8String (TO-DO-PAS "Native Pascal: Character Arrays Assigned to a String as dcc64").
    /// </summary>
    Expr? CharArrayConversion(ExpressionSyntax expression, TypeSymbol target)
    {
        if (TypeOf(expression) is not { } from || TypeRelations.TextArrayElement(from) is not { } element) return null;
        var root = TypeRelations.Root(target);
        if (root.TypeKind == TypeKind.Pointer)
            return TypeRelations.ZeroBasedCharElement(from) is null ? null : new H.Convert(CharArrayAddress(expression, element), Lower(target, expression)) { Span = SpanOf(expression) };
        if (root.TypeKind != TypeKind.String || root.MaxLength is not null) return null;
        bool bytes = element.Size == 1;
        var lowered = Lower(target, expression);
        if (lowered is StringType) return bytes ? SystemCall("_UStrFromLStr", CharArrayText(expression, element)) : CharArrayText(expression, element);
        // A byte string in its type's code page; RawByteString's ($FFFF) the system's.
        int codePage = TypeRelations.CodePageOf(target) is var page && page == 0xFFFF ? 0 : page;
        if (bytes) return CharArrayText(expression, element, codePage);
        return SystemCall("_LStrFromUStr", CharArrayText(expression, element), CodePage(codePage, expression));
    }

    /// <summary>
    /// The characters of an array of characters: up to its first #0, or all of them, where its index starts at 0; all of
    /// them where it starts elsewhere, as dcc64 37.0 takes them (TypeRelations.CharArrayElement); an open array's as one
    /// from 0, of High + 1 characters (TO-DO-PAS "Native Pascal: An Open Array of Characters Beside a String or a Character,
    /// as dcc64", its probes). A string for Char's, a byte string in the code page given (the system's by default) for
    /// AnsiChar's; where <paramref name="asBytes"/>, a byte string of an array of Char's first bytes, as many as it has
    /// characters, up to the first 0 where its index starts at 0, as dcc64 37.0 casts it to a short string (ShortString(F)).
    /// </summary>
    Expr CharArrayText(ExpressionSyntax expression, TypeSymbol element, int codePage = 0, bool asBytes = false)
    {
        var address = CharArrayAddress(expression, element);
        var arrayType = TypeOf(expression)!;
        bool open = TypeRelations.OpenCharElement(arrayType) is not null;
        Expr count = open && OpenParameter(expression) is var (_, high) ? new Binary(BinaryOp.Add, high, Int(1))
            : new Const(open ? 0 : (int)CharArrayLength(arrayType), HType.I32);
        bool terminated = open || TypeRelations.ZeroBasedCharElement(arrayType) is not null;
        if (element.Size == 1 || asBytes)
            return SystemCall(terminated ? "_LStrOfCharArray" : "_LStrFromChars", new H.Convert(address, BytePointer), count, CodePage(codePage, expression));
        return SystemCall(terminated ? "_StrOfCharArray" : "_StrOfChars", new H.Convert(address, new PointerType(HType.Char)), count);
    }

    /// <summary>
    /// Copy of an array of characters, as dcc64 37.0 copies it (TO-DO-PAS "Native Pascal: Copy of an Array of Characters"): of
    /// its characters as a string (CharArrayText: from 0 up to the first #0, else all), from the string's index 1 whatever the
    /// array's bounds; an array of AnsiChar's an AnsiString in the system's code page, as the binder types it. Null for
    /// another value.
    /// </summary>
    Expr? CharArrayCopy(IReadOnlyList<ArgumentSyntax> arguments)
    {
        var array = arguments[0].Expression;
        if (TypeOf(array) is not { } type || TypeRelations.CharArrayElement(type) is not { } element) return null;
        Expr Integer(int index, int fallback) => index < arguments.Count ? LowerTo(arguments[index].Expression, IntegerType) : Int(fallback);
        return SystemCall(element.Size == 1 ? "_LStrCopy" : "_StrCopy", CharArrayText(array, element), Integer(1, 1), Integer(2, int.MaxValue));
    }

    /// <summary>
    /// + that the binder types a short string (Binder.ShortJoin: short strings, AnsiChars, arrays of AnsiChar, character
    /// constants and string constants beside a short string or such a join, within 254 characters), as dcc64 37.0 joins it
    /// (TO-DO-PAS "Native Pascal: An Array of AnsiChar Joined to a Constant as a ShortString", "Native Pascal: An Array of
    /// AnsiChar Joined as a Short String"): its sides' bytes in the system's code page joined (ToBytes: a short string's
    /// characters, an AnsiChar's byte, an array's characters as CharArrayText gives them, a character constant's byte as the
    /// binder narrowed it, a join's own), made a short string of the join's type, a string[N] of the characters it may hold
    /// (Binder.ShortJoinType; TO-DO-PAS "Native Pascal: A Short Join Typed as an Anonymous string[N], as dcc64").
    /// </summary>
    Expr ShortJoin(BinaryExpressionSyntax binary, TypeSymbol resultType)
    {
        if (Lower(resultType, binary) is not StructType type) return Refused(binary, "this short string");
        var kept = Temporary("short", type);
        var joined = SystemCall("_LStrCat", ToBytes(binary.Left, 0), ToBytes(binary.Right, 0));
        int greatest = TypeRelations.Root(resultType).MaxLength ?? 255;
        return new Sequence([new ExprStmt(SystemCall("_SStrFromLStr", FirstElement(new LocalRef(kept), type), Int(greatest), joined))], new LocalRef(kept));
    }

    /// <summary>
    /// A comparison of a PChar, a PAnsiChar or an array of characters with a string, a character or a string constant
    /// (Binder.TypeChars): as byte strings where neither side is UTF-16 and both are in one code page (a constant in the
    /// other side's), as Delphi compares AnsiStrings; as strings otherwise. Null for any other comparison.
    /// </summary>
    Expr? CharsComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        if (!IsCharsOperation(binary)) return null;
        int? left = CharsPage(binary.Left, binary.Right), right = CharsPage(binary.Right, binary.Left);
        bool asBytes = left != -1 && right != -1 && (left is null || right is null || left == right || left == 0xFFFF || right == 0xFFFF);
        if (!asBytes) return CompareStrings(kind, CharsText(binary.Left, binary.Right), CharsText(binary.Right, binary.Left));
        int page = left is { } l && l != 0xFFFF ? l : right ?? 0;
        return new Binary(kind, SystemCall("_LStrCompare", ToBytes(binary.Left, page), ToBytes(binary.Right, page)), Int(0));
    }

    /// <summary>Whether one operand is a PChar, a PAnsiChar or an array of characters and the other a string or a character, as Binder.TypeChars takes them.</summary>
    bool IsCharsOperation(BinaryExpressionSyntax binary)
    {
        static bool Chars(TypeSymbol? type) => type is not null && (TypeRelations.CharPointerElement(type) ?? TypeRelations.TextArrayElement(type)) is not null;
        static bool Textual(TypeSymbol? type) => type is not null && TypeRelations.IsTextual(type);
        var leftType = TypeOf(binary.Left);
        var rightType = TypeOf(binary.Right);
        return Chars(leftType) ? Textual(rightType) : Chars(rightType) && Textual(leftType);
    }

    /// <summary>
    /// A compared side's code page: none for a constant, -1 for UTF-16; the system's (0) for a PAnsiChar, an array of
    /// AnsiChar, a short string and an AnsiChar, and for an array of Char beside a byte string and a Char beside a
    /// PAnsiChar or an array of AnsiChar, which dcc64 converts to it.
    /// </summary>
    int? CharsPage(ExpressionSyntax side, ExpressionSyntax other)
    {
        if (compilation.GetConstantValue(side) is not null) return null;
        var type = TypeOf(side);
        var otherType = TypeOf(other);
        if (type is not null && TypeRelations.TextArrayElement(type) is { } element) return element.Size == 1 || TextOf(otherType) == Text.Bytes ? 0 : -1;
        return TextOf(type) switch
        {
            Text.Bytes => TypeRelations.CodePageOf(type!),
            Text.Short or Text.AnsiChar or Text.PAnsiChar => 0,
            Text.WideChar when TextOf(otherType) == Text.PAnsiChar || otherType is not null && TypeRelations.TextArrayElement(otherType) is { Size: 1 } => 0,
            _ => -1,
        };
    }

    /// <summary>
    /// A side of a comparison or a join as a string: an array of Char beside a byte string in the system's code page first,
    /// as dcc64 converts it; any other as AsString makes it.
    /// </summary>
    Expr CharsText(ExpressionSyntax side, ExpressionSyntax other) =>
        TypeOf(side) is { } type && TypeRelations.TextArrayElement(type) is { Size: not 1 } && TextOf(TypeOf(other)) == Text.Bytes
            ? SystemCall("_UStrFromLStr", ToBytes(side, 0))
            : AsString(side);

    /// <summary>
    /// An array of characters' first element's address: in its place, or in a temporary that holds its value; an open
    /// array's its elements' (nil for none).
    /// </summary>
    Expr CharArrayAddress(ExpressionSyntax expression, TypeSymbol element)
    {
        var arrayType = TypeOf(expression)!;
        if (TypeRelations.OpenCharElement(arrayType) is not null)
            return OpenParameter(expression) is var (elements, _) ? elements
                : Refused(expression, "this open array of characters as a string");
        if (Lower(arrayType, expression) is not StructType type) return Refused(expression, "this array of characters as a pointer");
        if (IsPlace(expression)) return FirstElement(Place(expression), type);
        var kept = Temporary("chars", type);
        return new Sequence([new Assign(new LocalRef(kept), LowerExpression(expression))], FirstElement(new LocalRef(kept), type));
    }

    /// <summary>
    /// SetString's buffer argument as a character pointer (Char* where wide, Byte* where narrow) and whether its characters are
    /// wide: a zero-based or open array of Char or AnsiChar via its first element's address, a PChar or PAnsiChar coerced, or
    /// null for literal nil.
    /// </summary>
    (Expr? Pointer, bool IsWide) SetStringBuffer(ExpressionSyntax buffer)
    {
        var type = TypeOf(buffer);
        if (type is null || TypeRelations.Root(type).TypeKind == TypeKind.Nil) return (null, false);
        if (TypeRelations.TextArrayElement(type) is { } element)
        {
            bool wide = element.Size != 1;
            var ptrType = wide ? new PointerType(HType.Char) : BytePointer;
            return (new H.Convert(CharArrayAddress(buffer, element), ptrType) { Span = SpanOf(buffer) }, wide);
        }
        bool widePtr = TypeRelations.CharPointerElement(type) is { Size: not 1 };
        var pointerType = widePtr ? new PointerType(HType.Char) : BytePointer;
        return (Coerce(LowerExpression(buffer), type, pointerType, buffer), widePtr);
    }

    /// <summary>
    /// A comparison of an array of characters that the binder takes as dcc64 37.0 compares it (Binder.CharArrayBeside;
    /// TO-DO-PAS "Native Pascal: Character Arrays Compared With Pointers and Each Other", its probes): on the left beside a
    /// static array of its size, element by element of the left one's characters, unsigned, the right one's bytes read as
    /// such (System's _CharArrayCompare: an array of Char against an array of AnsiChar or of Byte of its size by words); a
    /// zero-based one beside a pointer or nil by its first element's address. Two open arrays of characters of one size
    /// (Binder.OpenCharsBeside), as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: An Open Array of Characters Beside
    /// a String or a Character, as dcc64", its probes): of Char always equal, whatever they hold (A = A2 True, A &lt; A2
    /// False), of AnsiChar as byte strings of all their characters, #0 among them (['c', #0] = ['c'] False, where beside a
    /// string such an array's characters end at its first #0: CharArrayText). Of two sizes (TO-DO-PAS "Native Pascal: What
    /// Section 16, Item 6 Still Lists of Open Arrays of Characters, as dcc64", its probes): of Char on the left always
    /// equal, as two of Char; of AnsiChar on the left by the first four bytes of each, a byte beyond an array 0 (System's
    /// _OpenCharsCompare; dcc64 reads on past it: AA = A of ['a', #0] and ['a'] True, of 'abc' and 'abc' AA &gt; A).
    /// Null for any other comparison.
    /// </summary>
    Expr? CharArrayComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        if (TypeOf(binary.Left) is not { } leftType || TypeOf(binary.Right) is not { } rightType) return null;
        Expr AllBytes(ExpressionSyntax side) => OpenParameter(side) is var (elements, high)
            ? SystemCall("_LStrFromChars", new H.Convert(elements, BytePointer), new Binary(BinaryOp.Add, high, Int(1)),
                CodePage(0, side))
            : Refused(side, "this open array of characters compared");
        // An open array's elements' first byte's address and its count of bytes.
        (Expr Bytes, Expr Count) Bytes(ExpressionSyntax side, int size) => OpenParameter(side) is var (elements, high)
            ? (new H.Convert(elements, BytePointer), new Binary(BinaryOp.Mul, new Binary(BinaryOp.Add, high, Int(1)), Int(size)))
            : (Refused(side, "this open array of characters compared"), Int(0));
        if (TypeRelations.OpenCharElement(leftType) is { } open && TypeRelations.OpenCharElement(rightType) is { } openRight)
        {
            if (open.Size != 1) return new Const(kind is BinaryOp.Eq or BinaryOp.Le or BinaryOp.Ge, HType.Bool);
            if (openRight.Size == 1) return new Binary(kind, SystemCall("_LStrCompare", AllBytes(binary.Left), AllBytes(binary.Right)), Int(0));
            var (leftBytes, leftCount) = Bytes(binary.Left, 1);
            var (rightBytes, rightCount) = Bytes(binary.Right, 2);
            return new Binary(kind, SystemCall("_OpenCharsCompare", leftBytes, leftCount, rightBytes, rightCount), Int(0));
        }
        var voidPointer = new PointerType(HType.Void);
        Expr? Address(ExpressionSyntax array, TypeSymbol arrayType, ExpressionSyntax other, TypeSymbol otherType) =>
            TypeRelations.ZeroBasedCharElement(arrayType) is { } element && TypeRelations.Root(otherType).TypeKind is TypeKind.Pointer or TypeKind.Nil
                ? new H.Convert(CharArrayAddress(array, element), voidPointer) : null;
        Expr Pointer(ExpressionSyntax other, TypeSymbol otherType) => Coerce(LowerExpression(other), Lower(otherType, other), voidPointer, other);
        if (Address(binary.Left, leftType, binary.Right, rightType) is { } leftAddress) return new Binary(kind, leftAddress, Pointer(binary.Right, rightType));
        if (Address(binary.Right, rightType, binary.Left, leftType) is { } rightAddress) return new Binary(kind, Pointer(binary.Left, leftType), rightAddress);
        if (TypeRelations.CharArrayElement(leftType) is not { } characters || TypeRelations.Root(rightType).TypeKind != TypeKind.Array) return null;
        var size = TypeLayout.Of(leftType).Size ?? 0;
        var compared = SystemCall("_CharArrayCompare", StaticArrayBytes(binary.Left), StaticArrayBytes(binary.Right),
            new Const(size / (characters.Size ?? 1), HType.I32), new Const(characters.Size != 1, HType.Bool));
        return new Binary(kind, compared, Int(0));
    }

    /// <summary>
    /// A Variant beside an array of AnsiChar, an open one too, or a character pointer in + or a comparison
    /// (Binder.VariantBesideChars and OpenCharsBeside), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: What Section 16,
    /// Item 6 Still Lists of Open Arrays of Characters, as dcc64", "Native Pascal: A Variant Beside a Character Pointer
    /// Lowered, as dcc64", their probes): both converted to short strings, the variant's text's first 255 bytes in the
    /// system's code page, the array's characters as CharArrayText gives them or a PAnsiChar's bytes, their first 255 too
    /// (an array of more than 255 is E2008, Binder.VariantBesideChars), compared as byte strings, or joined into an
    /// AnsiString, left first; a PChar's characters converted to the system's code page there, all of them (V + PC).
    /// Beside a PChar it is compared as a string of the short string's characters (V = PC), as dcc64 compares a short
    /// string with a PChar, where dcc64's comparison of a variant with a PChar compares other memory (the Language
    /// Reference's section 3.2, item 5, a difference kept). Null for any other operands.
    /// </summary>
    Expr? VariantBesideAnsiChars(string op, BinaryExpressionSyntax binary)
    {
        if (TypeOf(binary.Left) is not { } leftType || TypeOf(binary.Right) is not { } rightType) return null;
        bool leftVariant = IsVariant(leftType);
        var other = leftVariant ? rightType : leftType;
        if (leftVariant == IsVariant(rightType) || TypeRelations.TextArrayElement(other) is not { Size: 1 } && TypeRelations.CharPointerElement(other) is null)
            return null;
        if (op is not ("+" or "=" or "<>" or "<" or ">" or "<=" or ">=")) return null;
        Expr Bytes(ExpressionSyntax side) => TypeOf(side) is { } type && TypeRelations.CharPointerElement(type) is { Size: not 1 }
            ? ToBytes(side, 0) : SystemCall("_LStrCopy", ToBytes(side, 0), Int(1), Int(255));
        if (op == "+") return SystemCall("_LStrCat", Bytes(binary.Left), Bytes(binary.Right));
        var kind = op switch
        {
            "=" => BinaryOp.Eq,
            "<>" => BinaryOp.Ne,
            "<" => BinaryOp.Lt,
            ">" => BinaryOp.Gt,
            "<=" => BinaryOp.Le,
            _ => BinaryOp.Ge,
        };
        if (TypeRelations.CharPointerElement(other) is { Size: not 1 })
        {
            Expr Text(ExpressionSyntax side) => IsVariant(TypeOf(side)) ? SystemCall("_UStrFromLStr", Bytes(side)) : AsString(side);
            return CompareStrings(kind, Text(binary.Left), Text(binary.Right));
        }
        return new Binary(kind, SystemCall("_LStrCompare", Bytes(binary.Left), Bytes(binary.Right)), Int(0));
    }

    /// <summary>A static array's first byte's address: its place's, or a temporary's that holds its value.</summary>
    Expr StaticArrayBytes(ExpressionSyntax array)
    {
        var type = Lower(TypeOf(array), array);
        var address = IsPlace(array) ? new H.AddressOf(InParts(() => Place(array))) : AddressOfValue(LowerExpression(array), type);
        return new H.Convert(address, BytePointer);
    }

    /// <summary>How many characters an array of characters holds.</summary>
    static long CharArrayLength(TypeSymbol arrayType)
    {
        var index = TypeRelations.Root(arrayType).IndexTypes[0];
        return (long)((index.High ?? 0m) - (index.Low ?? 0m)) + 1;
    }
}
