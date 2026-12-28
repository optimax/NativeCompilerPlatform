// Byte strings and short strings (TO-DO-PAS "Native Pascal: AnsiString, RawByteString and ShortString"). AnsiString,
// UTF8String, RawByteString and AnsiString(N) are HNIR's counted array of bytes, nil the empty string: the characters, a
// #0 after them, and the string's code page in the last two bytes, where Delphi keeps it in the string's header, so that
// a RawByteString keeps the code page of the string it is given and PAnsiChar(S) is the bytes' address. Assignment shares
// the array, as Delphi's does, a constant's too, made once, which no count changes (ConstantBytes); what changes a string
// (S[I] := C, SetLength, Delete, Insert) makes a new one, by the System
// unit's routines. A ShortString or a string[N] is a struct of N + 1 bytes, its length and its characters, as Delphi lays
// it out: a value whose characters are written in place, an assignment writing its length and its characters alone
// (ShortStringWrite), a record holding one copied whole. Conversions between them and string are
// the System unit's routines, which call kernel32's WideCharToMultiByte and MultiByteToWideChar; they are compared and
// joined as bytes where both sides are in one code page, and as strings otherwise.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The kinds of strings, characters and character pointers a conversion tells apart.</summary>
    enum Text { None, Unicode, WideChar, AnsiChar, Bytes, Short, PChar, PAnsiChar }

    static readonly ArrayType BytesType = new(HType.U8);
    static readonly PointerType BytePointer = new(HType.U8);

    static Text TextOf(TypeSymbol? type)
    {
        if (type is null) return Text.None;
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.String when root.MaxLength is not null => Text.Short,
            TypeKind.String when TypeRelations.IsByteString(root) => Text.Bytes,
            TypeKind.String => Text.Unicode,
            TypeKind.Char => root.Size == 1 ? Text.AnsiChar : Text.WideChar,
            TypeKind.Pointer when root.ElementType is { } element && TypeRelations.Root(element) is { TypeKind: TypeKind.Char } character
                => character.Size == 1 ? Text.PAnsiChar : Text.PChar,
            _ => Text.None,
        };
    }

    /// <summary>A byte string or a short string, whose values the System unit's routines convert.</summary>
    static bool IsNarrowString(TypeSymbol? type) => TextOf(type) is Text.Bytes or Text.Short;

    H.Call SystemCall(string routine, params Expr[] arguments) => new(SystemFunction(routine), [.. arguments]);

    /// <summary>The globals holding the PAnsiChar literals' bytes, by their text.</summary>
    readonly Dictionary<string, string> ansiLiterals = new(StringComparer.Ordinal);

    /// <summary>
    /// A string literal as a PChar or a PWideChar, as Delphi's a pointer to a constant's characters ending with #0: the
    /// string constant's characters, which live as long as the program; as a PAnsiChar, its bytes in the default code page,
    /// held by a global of their own that $init makes, one for each text (TO-DO-PAS "Native Pascal: A Dynamic Array
    /// Type's Create and String Literals as PChar").
    /// </summary>
    Expr LiteralChars(string text, PointerType type, SyntaxNode? at)
    {
        usesStrings = true;
        if (type.Element == HType.Char)
        {
            Expr chars = SystemCall("_PCharOf", new Const(text, HType.String));
            return type == new PointerType(HType.Char) ? chars : new H.Convert(chars, type);
        }
        if (!ansiLiterals.TryGetValue(text, out var global))
        {
            global = "$ansi" + ansiLiterals.Count;
            ansiLiterals[text] = global;
            usesArrays = true;
            globals.Add(new Global(global, BytesType));
            initContext ??= new FunctionContext(null);
            initStatements.Add(new Assign(new GlobalRef(global), SystemCall("_LStrFromUStr", new Const(text, HType.String), CodePage(0, at!))));
        }
        Expr bytes = SystemCall("_LStrPChar", new GlobalRef(global));
        return type == BytePointer ? bytes : new H.Convert(bytes, type);
    }

    /// <summary>The globals holding byte string constants' strings (ConstantBytes), by what makes them: their kind, code pages and text.</summary>
    readonly Dictionary<string, string> constantBytes = new(StringComparer.Ordinal);

    /// <summary>
    /// A byte string constant's string, as dcc64 37.0's: the constant's own, which no count changes (-1 to StringRefCount),
    /// shared by every variable given it, a RawByteString's too (TO-DO-PAS "Native Pascal: String Reference Counts Where
    /// Section 16, Item 155 Lists Them, as dcc64", its probes; a place that copies it, CopiedConstant). Its bytes are made
    /// once, by the call given, in a global of their own named after the key's hash, so that a unit's .nlib and the program
    /// using it name one global, which each module's $init makes where none did yet and System's _LStrLiteral makes a
    /// constant's.
    /// </summary>
    Expr ConstantBytes(string key, Expr made)
    {
        if (!constantBytes.TryGetValue(key, out var global))
        {
            global = "$bytes$" + UnitLibrary.TextHash(key)[..24];
            constantBytes[key] = global;
            usesArrays = true;
            globals.Add(new Global(global, BytesType));
            initContext ??= new FunctionContext(null);
            initStatements.Add(new If(new Binary(BinaryOp.Eq, new GlobalRef(global), NullConstant),
                H.Block.Of(new Assign(new GlobalRef(global), made), new ExprStmt(SystemCall("_LStrLiteral", new GlobalRef(global)))), null));
        }
        return new GlobalRef(global);
    }

    Expr CodePage(int codePage, SyntaxNode at) => Integral(codePage, HType.U16, at);

    /// <summary>A short string type's struct: its length byte and its characters, <c>string[N]</c> with the field <c>bytes</c>.</summary>
    StructType ShortStringType(int maxLength)
    {
        var name = $"string[{maxLength}]";
        if (!structs.ContainsKey(name)) structs[name] = new StructDef(name, [new Field("bytes", new FixedBufferType(HType.U8, maxLength + 1))]);
        return new StructType(name);
    }

    /// <summary>A byte string's count of characters, 0 for nil.</summary>
    Expr ByteStringLength(Expr bytes) =>
        Once(bytes, BytesType, value => new Conditional(new Binary(BinaryOp.Eq, value, NullConstant), Int(0),
            new Binary(BinaryOp.Sub, new ArrayLength(value), Int(3))));

    /// <summary>
    /// The address of a short string's length byte, its characters after it: a place's, or a temporary's holding the value; a
    /// typecast's of a short string variable to a short string type, its variable's (ShortTypecastArgument), and a Copy's of
    /// one a ShortString's (OverlongCopy), but where the value is cut to its type's length (a for-in loop's, as dcc64 37.0
    /// reads it: 5 characters of TS5(SS)).
    /// </summary>
    Expr ShortAddress(ExpressionSyntax expression, bool cut = false)
    {
        if (!cut && ShortTypecastArgument(expression) is { } argument) return ShortAddress(argument);
        if (!cut && OverlongCopy(expression) is { } copied) return copied;
        if (Lower(TypeOf(expression), expression) is not StructType type) return Refused(expression, "this short string");
        if (IsPlace(expression)) return FirstElement(Place(expression), type);
        var kept = Temporary("short", type);
        return new Sequence([new Assign(new LocalRef(kept), LowerExpression(expression))], FirstElement(new LocalRef(kept), type));
    }

    /// <summary>
    /// The variable of a typecast of a short string variable (a place: a field, P^, a parameter) to a short string type
    /// (TS5(SS)), whose length byte and characters dcc64 37.0 reads as they are, all of them where the type is shorter
    /// (TO-DO-PAS "Native Pascal: A Short String Typecast to a Shorter Type Keeping Its Characters, as dcc64", its probes:
    /// TS5(SS) of a ShortString holding 7 characters is 7 long, written, compared, joined, converted and given to a ShortString
    /// with all 7); null for any other expression. Given to a variable or a parameter of its own type it is cut to the type's
    /// length, as dcc64's (ToShort), and so is a typecast of a join or a constant (TS5(SS + 'x'), TS5('abcdefgh')). Concat of
    /// one such typecast is the typecast, as dcc64's Concat(X) is X.
    /// </summary>
    ExpressionSyntax? ShortTypecastArgument(ExpressionSyntax expression)
    {
        if (expression is ParenthesizedExpressionSyntax parenthesized) return ShortTypecastArgument(parenthesized.Expression);
        if (expression is not InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } cast) return null;
        var argument = cast.Arguments.Arguments[0].Expression;
        if (SymbolOf(cast.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Concat }) return ShortTypecastArgument(argument) is null ? null : argument;
        if (SymbolOf(cast.Expression) is not TypeSymbol type) return null;
        return TextOf(type) == Text.Short && TextOf(TypeOf(argument)) == Text.Short && IsPlace(argument) ? argument : null;
    }

    /// <summary>
    /// Copy of a typecast of a short string variable to a short string type (Copy(TS5(SS), 1, 10); ShortTypecastArgument): the
    /// address of a ShortString holding the characters copied, all of them where the type is shorter, as dcc64 37.0 copies
    /// them (TO-DO-PAS "Native Pascal: A Short String Typecast to a Shorter Type Keeping Its Characters, as dcc64", its probes);
    /// null for any other expression. Given to a variable or a parameter of its type it is cut, as dcc64's (NarrowIntrinsic).
    /// </summary>
    Expr? OverlongCopy(ExpressionSyntax expression)
    {
        if (expression is ParenthesizedExpressionSyntax parenthesized) return OverlongCopy(parenthesized.Expression);
        if (expression is not InvocationExpressionSyntax { Arguments.Arguments: { Count: > 0 } arguments } copy
            || SymbolOf(copy.Expression) is not RoutineSymbol { Intrinsic: Intrinsic.Copy } || ShortTypecastArgument(arguments[0].Expression) is null)
            return null;
        var type = ShortStringType(255);
        var kept = Temporary("short", type);
        Expr Integer(int index, int fallback) => index < arguments.Count ? LowerTo(arguments[index].Expression, IntegerType) : Int(fallback);
        var copied = InOrder(IntrinsicOperands(Intrinsic.Copy, arguments),
            () => SystemCall("_LStrCopy", ToBytes(arguments[0].Expression, 0), Integer(1, 1), Integer(2, int.MaxValue)));
        return new Sequence([new ExprStmt(SystemCall("_SStrFromLStr", FirstElement(new LocalRef(kept), type), Int(255), copied))],
            FirstElement(new LocalRef(kept), type));
    }

    /// <summary>
    /// An expression as a string or character type where the expression or the type is a byte string or a short string,
    /// converted by the System unit's routines; null where neither is.
    /// </summary>
    Expr? NarrowConversion(ExpressionSyntax expression, TypeSymbol? target)
    {
        if (target is null) return null;
        var to = TextOf(target);
        var from = TextOf(TypeOf(expression));
        if (to is not (Text.Bytes or Text.Short) && from is not (Text.Bytes or Text.Short)) return null;
        // A byte string or a short string as a variant: its characters in a varString, in an OleVariant a varOleStr, as dcc64
        // 37.0 stores them (Lowerer.Variants.cs).
        if (IsVariant(target)) return VariantCall("_VarFromStr", expression, NarrowToUnicode(expression), Int(IsOleVariant(target) ? 0x08 : 0x100));
        switch (to)
        {
            case Text.Bytes:
                return ToBytes(expression, TypeRelations.CodePageOf(target));
            case Text.Short:
                return ToShort(expression, target);
            case Text.Unicode:
                return NarrowToUnicode(expression);
            case Text.PAnsiChar when from == Text.Bytes:
                return Coerce(SystemCall("_LStrPChar", LowerExpression(expression)), BytePointer, Lower(target, expression), expression);
        }
        if (from == Text.Bytes && Lower(target, expression) is PointerType { Element: VoidType } pointer)
            // Pointer(S): nil for '', else its first byte's address.
            return Once(LowerExpression(expression), BytesType, bytes => new Conditional(new Binary(BinaryOp.Eq, bytes, NullConstant),
                new H.Convert(NullConstant, pointer), new H.Convert(new H.AddressOf(new ArrayElement(bytes, Int(0))), pointer)));
        return Refused(expression, "a conversion of this string to " + TypeRelations.DisplayName(target));
    }

    /// <summary>
    /// A typecast of a byte string that is no constant to a byte string type (UTF8String(A), AnsiString(U)): the very string,
    /// its bytes and its code page kept, as dcc64 37.0 casts it (TO-DO-PAS "Native Pascal: StringCodePage of a UTF8String as
    /// dcc64's", its probes: StringCodePage(UTF8String(A)) the AnsiString's code page); null for any other.
    /// </summary>
    Expr? ByteStringTypecast(ExpressionSyntax expression, TypeSymbol target) =>
        TextOf(target) == Text.Bytes && TextOf(TypeOf(expression)) == Text.Bytes && compilation.GetConstantValue(expression) is null
            ? LowerExpression(expression) : null;

    /// <summary>
    /// An expression as a byte string in a code page; $FFFF (RawByteString) takes a byte string as it is, a byte string
    /// constant in its type's code page (UTF8String('q') 65001, as dcc64 37.0's; TO-DO-PAS "Native Pascal: StringCodePage of
    /// a UTF8String as dcc64's"). A RawByteString, a constant too, is taken as it is by any code page, its bytes and its code
    /// page kept (A51 := R, A51 := RawByteString('x') + #200 the ANSI code page's bytes), and a byte string constant of
    /// another code page is its type's bytes converted (A51 := AnsiString(#$0418) '?', the ANSI code page's), as dcc64 37.0
    /// gives and compares them (TO-DO-PAS "Native Pascal: An AnsiChar Constant From #128 Given to a Byte String of Another
    /// Code Page", its probes). A constant's string is one no count changes, made once (ConstantBytes).
    /// </summary>
    Expr ToBytes(ExpressionSyntax expression, int codePage)
    {
        // A record's value its class operator Implicit converts to text, the AnsiString the binder converts it to (RecordText).
        if (RecordText(expression) is var (recordText, _))
            return codePage is 0 or 0xFFFF ? recordText : SystemCall("_LStrConvert", recordText, CodePage(codePage, expression));
        var from = TypeOf(expression);
        bool bytes = TextOf(from) == Text.Bytes;
        int own = bytes ? TypeRelations.CodePageOf(from!) : codePage;
        if (bytes && own == 0xFFFF) codePage = 0xFFFF;
        int constantPage = codePage == 0xFFFF && bytes ? own : codePage;
        switch (compilation.GetConstantValue(expression))
        {
            case NilValue or "":
                return NullConstant;
            case string text when bytes && own != codePage && constantPage != own:
                return ConstantBytes($"text {own} {codePage} {text}", SystemCall("_LStrConvert",
                    SystemCall("_LStrFromUStr", new Const(text, HType.String), CodePage(own, expression)), CodePage(codePage, expression)));
            case string text:
                return ConstantBytes($"text {constantPage} {text}", SystemCall("_LStrFromUStr", new Const(text, HType.String), CodePage(constantPage, expression)));
            // A byte string constant of an AnsiChar's byte (UTF8String(#233); Binder.FoldTypecast): the byte as it is, in the
            // constant's code page, converted to the one given (TO-DO-PAS "Native Pascal: An Indexed Byte String Constant").
            case char character when bytes:
            {
                var raw = SystemCall("_LStrOfChar", Integral(character, HType.U8, expression), CodePage(own, expression));
                return codePage == 0xFFFF || own == codePage ? ConstantBytes($"byte {own} {(int)character}", raw)
                    : ConstantBytes($"byte {own} {codePage} {(int)character}", SystemCall("_LStrConvert", raw, CodePage(codePage, expression)));
            }
            case char character when character < 0x80 || TextOf(from) == Text.AnsiChar:
                return ConstantBytes($"byte {constantPage} {(int)character}",
                    SystemCall("_LStrOfChar", Integral(character, HType.U8, expression), CodePage(constantPage, expression)));
            case char character:
                return ConstantBytes($"text {constantPage} {character}",
                    SystemCall("_LStrFromUStr", new Const(character.ToString(), HType.String), CodePage(constantPage, expression)));
        }
        // A variant's text (Lowerer.Variants.cs), Null's error naming String.
        if (IsVariant(from)) return SystemCall("_LStrFromUStr", VariantByteText(expression), CodePage(codePage, expression));
        // An array of characters' characters, an open one's too (Lowerer.CharArrays.cs), an array of AnsiChar's in the
        // system's code page; RawByteString's ($FFFF) the system's.
        if (from is not null && TypeRelations.TextArrayElement(from) is { } element)
        {
            var text = CharArrayText(expression, element);
            if (element.Size != 1) return SystemCall("_LStrFromUStr", text, CodePage(codePage == 0xFFFF ? 0 : codePage, expression));
            return codePage is 0 or 0xFFFF ? text : SystemCall("_LStrConvert", text, CodePage(codePage, expression));
        }
        switch (TextOf(from))
        {
            case Text.Bytes:
                var value = LowerExpression(expression);
                return codePage == 0xFFFF || own == codePage ? value : SystemCall("_LStrConvert", value, CodePage(codePage, expression));
            case Text.Short:
                return SystemCall("_LStrFromSStr", ShortAddress(expression), CodePage(codePage, expression));
            case Text.AnsiChar:
                return SystemCall("_LStrOfChar", LowerExpression(expression), CodePage(codePage, expression));
            case Text.PAnsiChar:
                return SystemCall("_LStrFromPChar", Coerce(LowerExpression(expression), from, BytePointer, expression), CodePage(codePage, expression));
            case Text.Unicode or Text.WideChar or Text.PChar:
                return SystemCall("_LStrFromUStr", AsString(expression), CodePage(codePage, expression));
            default:
                return Refused(expression, "a conversion of this value to a byte string");
        }
    }

    /// <summary>
    /// An operand of a join of bytes (+ or Concat the binder types a byte string) as the joined type's bytes: a RawByteString
    /// that is no constant as it is, its bytes in its code page, as dcc64 37.0 joins it (A + R the AnsiString's bytes and
    /// R's unconverted, in the AnsiString's code page, R + A both in R's; System's _LStrCat keeps the left one's code page,
    /// or the other's where it is empty; TO-DO-PAS "Native Pascal: Byte String Joins Typed as dcc64 Types Them", its
    /// probes); a record's value its class operator Implicit converts to text the AnsiString the binder converts it to
    /// (RecordText; RB + R the AnsiString's bytes joined on as they are); any other converted to the type.
    /// </summary>
    Expr JoinedBytes(ExpressionSyntax operand, TypeSymbol joinedType) =>
        RecordText(operand) is var (text, _) ? text
        : TypeOf(operand) is { } type && TextOf(type) == Text.Bytes && TypeRelations.CodePageOf(type) == 0xFFFF && compilation.GetConstantValue(operand) is null
            ? LowerExpression(operand)
            : LowerTo(operand, joinedType);

    /// <summary>
    /// A byte string's or a short string's characters as a string; a byte string constant's (AnsiString('a'), given to a
    /// string, a WideString or a Variant) through its bytes in its code page, as dcc64 37.0 converts it (ToBytes; TO-DO-PAS
    /// "Native Pascal: An AnsiString Constant Given to a Variant Parameter").
    /// </summary>
    Expr NarrowToUnicode(ExpressionSyntax expression)
    {
        var from = TypeOf(expression);
        if (TextOf(from) == Text.Short) return SystemCall("_UStrFromSStr", ShortAddress(expression));
        if (from is not null && compilation.GetConstantValue(expression) is not null)
            return SystemCall("_UStrFromLStr", ToBytes(expression, TypeRelations.CodePageOf(from)));
        return SystemCall("_UStrFromLStr", LowerExpression(expression));
    }

    /// <summary>
    /// An expression as a short string type's value: a short string of the type as it is (but a ShortString parameter that
    /// may be a shorter variable, HoldsShorter, copied by its length), else a temporary the System unit's routines set. A
    /// byte string's bytes are copied as they are, of any code page, a constant's its type's (SS := U the UTF-8 bytes, SS :=
    /// TA1251(#$0418) $C8; TO-DO-PAS "Native Pascal: ShortString Bytes Into Another Code Page"). An
    /// array of AnsiChar is its characters (Lowerer.CharArrays.cs); ShortString(F) of an array of Char, which dcc64 37.0 gives
    /// to no short string but by a typecast, its first bytes, as many as it has characters (TO-DO-PAS "Native Pascal:
    /// Character Arrays Assigned to a String as dcc64").
    /// </summary>
    Expr ToShort(ExpressionSyntax expression, TypeSymbol target)
    {
        if (Lower(target, expression) is not StructType type) return Refused(expression, "this short string");
        var from = TypeOf(expression);
        bool constant = compilation.GetConstantValue(expression) is not null;
        if (!constant && TextOf(from) == Text.Short && Lower(from, expression) == type && !(expression is IdentifierNameSyntax && HoldsShorter(SymbolAt(expression))))
            return LowerExpression(expression);
        var kept = Temporary("short", type);
        return new Sequence([new ExprStmt(ShortConversion(expression, target, FirstElement(new LocalRef(kept), type)))], new LocalRef(kept));
    }

    /// <summary>
    /// The System unit's call that writes an expression's value as a short string type's at an address, its length and its
    /// characters alone, no more than the type's length (ToShort's temporary, or ShortStringWrite's place). A byte string's
    /// constant is its type's bytes (SS := TA1251(#$0418) the byte $C8), as a variable's.
    /// </summary>
    Expr ShortConversion(ExpressionSyntax expression, TypeSymbol target, Expr address)
    {
        var from = TypeOf(expression);
        var characters = from is null ? null : TypeRelations.TextArrayElement(from);
        bool constant = compilation.GetConstantValue(expression) is not null;
        var maxLength = Int(TypeRelations.Root(target).MaxLength ?? 255);
        if (constant && TextOf(from) == Text.Bytes) return SystemCall("_SStrFromLStr", address, maxLength, ToBytes(expression, TypeRelations.CodePageOf(from!)));
        return constant ? SystemCall("_SStrFromUStr", address, maxLength, AsString(expression)) : TextOf(from) switch
        {
            _ when characters is not null => SystemCall("_SStrFromLStr", address, maxLength, CharArrayText(expression, characters, asBytes: true)),
            Text.Short => SystemCall("_SStrAssign", address, maxLength, ShortAddress(expression)),
            // A byte string's bytes as they are, of any code page (SS := U the UTF-8 bytes), as dcc64 37.0 copies them
            // (TO-DO-PAS "Native Pascal: ShortString Bytes Into Another Code Page").
            Text.Bytes => SystemCall("_SStrFromLStr", address, maxLength, LowerExpression(expression)),
            Text.AnsiChar or Text.PAnsiChar => SystemCall("_SStrFromLStr", address, maxLength, ToBytes(expression, 0)),
            _ when IsVariant(from) => SystemCall("_SStrFromUStr", address, maxLength, VariantByteText(expression)),
            _ => SystemCall("_SStrFromUStr", address, maxLength, AsString(expression)),
        };
    }

    /// <summary>
    /// A short string place assigned a value (S7 := 'ab', S7 := T7, R.S := U, Result := T, S7 := TS7(I64), a property's
    /// field): its length and its characters alone written to the place, no more than the type's length, the bytes after
    /// them left as they were, as dcc64 37.0 copies them (TO-DO-PAS "Native Pascal: A Short String's Bytes Past Its Length
    /// After an Assignment, as dcc64", its probes: S7[4] after S7 := 'abcdefg' and S7 := 'ab' is 'd'): a short string's from
    /// where it is by the System unit's _SStrAssign (ShortAddress: a place's own, a typecast's of its variable's bits, a
    /// temporary's of another value), a string's, a byte string's, a character's or a character array's converted straight
    /// into the place (ShortConversion), a string's typecast to a short string type too (ShortString(S), no longer than the
    /// shorter type), any other value (a variant, a class operator's) as the place's type, then copied so
    /// (ShortStringCopy). A record holding one is copied whole, as dcc64 copies it.
    /// </summary>
    Stmt ShortStringWrite(Expr place, TypeSymbol type, ExpressionSyntax value, SyntaxNode at)
    {
        if (Lower(type, at) is not StructType lowered) return new ExprStmt(Refused(at, "this short string"));
        var from = TypeOf(value);
        if (value is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } cast && SymbolOf(cast.Expression) is TypeSymbol castType && TextOf(castType) == Text.Short
            && compilation.GetConstantValue(value) is null && cast.Arguments.Arguments[0].Expression is var operand && TextOf(TypeOf(operand)) is Text.Unicode or Text.Bytes)
        {
            var shorter = (TypeRelations.Root(castType).MaxLength ?? 255) < (TypeRelations.Root(type).MaxLength ?? 255) ? castType : type;
            return new ExprStmt(ShortConversion(operand, shorter, FirstElement(place, lowered))) { Span = SpanOf(at) };
        }
        if (TextOf(from) == Text.Short)
            return new ExprStmt(SystemCall("_SStrAssign", FirstElement(place, lowered), Int(TypeRelations.Root(type).MaxLength ?? 255), ShortAddress(value))) { Span = SpanOf(at) };
        if (TextOf(from) != Text.None || from is not null && TypeRelations.TextArrayElement(from) is not null)
            return new ExprStmt(ShortConversion(value, type, FirstElement(place, lowered))) { Span = SpanOf(at) };
        return ShortStringCopy(place, LowerAssigned(value, type), type, at);
    }

    /// <summary>
    /// A short string place given a value of its type already lowered (ShortStringWrite, a for-in loop's variable each
    /// element): its length and its characters alone written to the place from where the value is (a temporary's where
    /// it is no place), as dcc64 37.0 copies them.
    /// </summary>
    Stmt ShortStringCopy(Expr place, Expr value, TypeSymbol type, SyntaxNode at)
    {
        if (Lower(type, at) is not StructType lowered) return new ExprStmt(Refused(at, "this short string"));
        var copied = ImmutableArray.CreateBuilder<Stmt>();
        var source = AsPlace(value, lowered, copied);
        copied.Add(new ExprStmt(SystemCall("_SStrAssign", FirstElement(place, lowered), Int(TypeRelations.Root(type).MaxLength ?? 255), FirstElement(source, lowered))) { Span = SpanOf(at) });
        return new H.Block(copied.ToImmutable());
    }

    /// <summary>
    /// A value of a string, a WideString or a byte string (a class operator's result) given to another string type where a
    /// side is a byte string or a short string, converted as an expression of its type is (ToBytes, ToShort, NarrowToUnicode;
    /// TO-DO-PAS "Native Pascal: A Record's Implicit String Result Given to a Byte String or a Short String Lowered"): UTF-16
    /// text in the byte string's code page, or the ANSI code page's in a short string; a byte string's bytes converted to
    /// another code page, as they are to a short string, or as UTF-16 text. A short string's, held in a temporary, to a long
    /// string as an expression of its type is (S := RS, S + RS, A + RS of a record's Implicit to ShortString), and a Char's
    /// to a byte string as a string of it (A := RC, A + RC), as dcc64 37.0 converts them (TO-DO-PAS "Native Pascal: A Long
    /// String Joined With a Record That Converts to Text by Implicit, as dcc64", its probes). Null for other types.
    /// </summary>
    Expr? NarrowValue(Expr value, TypeSymbol from, TypeSymbol target, SyntaxNode at)
    {
        var (source, to) = (TextOf(from), TextOf(target));
        if (source == Text.Short && to is Text.Unicode or Text.Bytes && Lower(from, at) is StructType shortType)
        {
            var held = new LocalRef(Temporary("short", shortType));
            var address = FirstElement(held, shortType);
            var made = to == Text.Unicode ? Coerce(SystemCall("_UStrFromSStr", address), HType.String, Lower(target, at), at)
                : SystemCall("_LStrFromSStr", address, CodePage(TypeRelations.CodePageOf(target), at));
            return new Sequence([new Assign(held, value)], made);
        }
        if (source == Text.WideChar && to == Text.Bytes)
            return SystemCall("_LStrFromUStr", CharToString(value, HType.Char), CodePage(TypeRelations.CodePageOf(target), at));
        if (source is not (Text.Unicode or Text.Bytes) || to is not (Text.Unicode or Text.Bytes or Text.Short) || source == Text.Unicode && to == Text.Unicode)
            return null;
        if (source == Text.Bytes && to == Text.Unicode) return Coerce(SystemCall("_UStrFromLStr", value), HType.String, Lower(target, at), at);
        var text = source == Text.Bytes ? value : Coerce(value, Lower(from, at), HType.String, at);
        if (to == Text.Bytes)
        {
            int codePage = TypeRelations.CodePageOf(target);
            if (source == Text.Unicode) return SystemCall("_LStrFromUStr", text, CodePage(codePage, at));
            return codePage == 0xFFFF || TypeRelations.CodePageOf(from) == codePage ? text : SystemCall("_LStrConvert", text, CodePage(codePage, at));
        }
        if (Lower(target, at) is not StructType type) return null;
        var kept = Temporary("short", type);
        var call = SystemCall(source == Text.Bytes ? "_SStrFromLStr" : "_SStrFromUStr", FirstElement(new LocalRef(kept), type),
            Int(TypeRelations.Root(target).MaxLength ?? 255), text);
        return new Sequence([new ExprStmt(call)], new LocalRef(kept));
    }

    /// <summary>
    /// S[I] of a byte string (its byte I - 1, checked under {$R+} only against its count, CountedElement) or of a short string
    /// (its byte I, the length at 0, checked under {$R+} only against its declared length, 0..N of a string[N]), as dcc64
    /// 37.0's (TO-DO-PAS "Native Pascal: String and Dynamic Array Indexes Checked Only Under {$R+}, as dcc64").
    /// </summary>
    Expr NarrowIndex(IndexExpressionSyntax index)
    {
        var position = index.Indexes[0];
        if (TextOf(TypeOf(index.Expression)) == Text.Bytes)
        {
            var bytes = LowerExpression(index.Expression);
            return CountedElement(bytes, BytesType, new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), Int(1)),
                HType.U8, 3, index);
        }
        var address = ShortAddress(index.Expression);
        Expr at = Coerce(LowerExpression(position), TypeOf(position), HType.I64, position);
        if (RangeChecks(index) && TypeRelations.Root(TypeOf(index.Expression)!).MaxLength is { } maxLength)
        {
            var kept = new LocalRef(Temporary("index", HType.I64));
            at = new Sequence([new Assign(kept, at)],
                new Conditional(new Binary(BinaryOp.Gt, new H.Convert(kept, HType.U64), new Const((ulong)maxLength, HType.U64)), RangeFailing(HType.I64), kept));
        }
        return new Deref(new Binary(BinaryOp.Add, address, at)) { Span = SpanOf(index) };
    }

    /// <summary>
    /// S[I] := C of a byte string: S made a new string with C at I, by the System unit's _LStrSetChar with S's place, I checked
    /// under {$R+} only (WrittenIndex).
    /// </summary>
    Stmt SetByteStringChar(IndexExpressionSyntax target, ExpressionSyntax value)
    {
        var position = target.Indexes[0];
        // Its count where it is, read again (a temporary would share the string that _LStrSetChar is to change).
        Expr Count() => OnceOrRead(Place(target.Expression), BytesType, bytes => new Conditional(new Binary(BinaryOp.Eq, bytes, NullConstant), Int(0),
            new Binary(BinaryOp.Sub, new ArrayLength(bytes), Int(3))));
        var index = WrittenIndex(Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), Count, target);
        return new ExprStmt(SystemCall("_LStrSetChar", Place(target.Expression), index, LowerTo(value, SystemType("AnsiChar")))) { Span = SpanOf(target) };
    }

    /// <summary>
    /// A comparison where a side is a byte string or a short string: byte by byte where neither side is UTF-16 and both are
    /// in one code page (a constant in the other side's), as Delphi compares AnsiStrings; as strings otherwise. Null where
    /// neither side is one.
    /// </summary>
    Expr? NarrowComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        if (!IsNarrowString(TypeOf(binary.Left)) && !IsNarrowString(TypeOf(binary.Right))) return null;
        // A side's code page: none for a constant, -1 for UTF-16; a record's its text's (Lowerer.Strings.cs' RecordText).
        TypeSymbol? SideType(ExpressionSyntax side) => compilation.GetRecordText(side) ?? TypeOf(side);
        int? PageOf(ExpressionSyntax side) => compilation.GetConstantValue(side) is not null ? null : TextOf(SideType(side)) switch
        {
            Text.Bytes => TypeRelations.CodePageOf(SideType(side)!),
            Text.Short or Text.AnsiChar or Text.PAnsiChar => 0,
            _ => -1,
        };
        var left = PageOf(binary.Left);
        var right = PageOf(binary.Right);
        bool asBytes = left != -1 && right != -1 && (left is null || right is null || left == right || left == 0xFFFF || right == 0xFFFF);
        if (!asBytes) return CompareStrings(kind, AsString(binary.Left), AsString(binary.Right));
        int page = left is { } l && l != 0xFFFF ? l : right ?? 0xFFFF;
        return new Binary(kind, SystemCall("_LStrCompare", ToBytes(binary.Left, page), ToBytes(binary.Right, page)), Int(0));
    }

    /// <summary>The System routines of byte strings and short strings; null where the string a routine works on is neither.</summary>
    Expr? NarrowIntrinsic(Intrinsic intrinsic, SyntaxNode call, IReadOnlyList<ArgumentSyntax> arguments, TypeSymbol? resultType)
    {
        if (intrinsic == Intrinsic.Concat)
        {
            // Of the byte string or the short string the binder types it (Binder.ConcatJoined), its arguments joined as
            // bytes: a byte string's as + joins them (JoinedBytes), a short string's in the system's code page, made one.
            if (TextOf(resultType) == Text.Bytes)
            {
                Expr joined = JoinedBytes(arguments[0].Expression, resultType!);
                for (int i = 1; i < arguments.Count; i++) joined = SystemCall("_LStrCat", joined, JoinedBytes(arguments[i].Expression, resultType!));
                return joined;
            }
            if (TextOf(resultType) == Text.Short && Lower(resultType, call) is StructType joinedShort)
            {
                Expr joined = ToBytes(arguments[0].Expression, 0);
                for (int i = 1; i < arguments.Count; i++) joined = SystemCall("_LStrCat", joined, ToBytes(arguments[i].Expression, 0));
                var kept = Temporary("short", joinedShort);
                int greatest = TypeRelations.Root(resultType!).MaxLength ?? 255;
                return new Sequence([new ExprStmt(SystemCall("_SStrFromLStr", FirstElement(new LocalRef(kept), joinedShort), Int(greatest), joined))],
                    new LocalRef(kept));
            }
            return arguments.Any(argument => IsNarrowString(TypeOf(argument.Expression))) ? StringIntrinsic(intrinsic, call, arguments) : null;
        }
        // The string a routine works on: Insert's and Pos's second argument, the others' first.
        var subject = intrinsic is Intrinsic.Insert or Intrinsic.Pos && arguments.Count > 1 ? arguments[1].Expression : arguments[0].Expression;
        var subjectType = TypeOf(subject);
        var text = TextOf(subjectType);
        // Copy of an AnsiChar or a PAnsiChar too, an AnsiString (Binder.IntrinsicResult).
        if (text is not (Text.Bytes or Text.Short) && !(intrinsic == Intrinsic.Copy && text is Text.AnsiChar or Text.PAnsiChar)) return null;
        bool bytes = text == Text.Bytes;
        int codePage = bytes ? TypeRelations.CodePageOf(subjectType!) : 0;
        Expr Integer(int index, int fallback) => index < arguments.Count ? LowerTo(arguments[index].Expression, IntegerType) : Int(fallback);
        // Insert's and Pos's first argument beside a short string: a byte string's bytes as they are, of any code page
        // (Insert(U, SS, 2) the UTF-8 bytes), as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: ShortString Bytes Into
        // Another Code Page"); any other in the system's code page.
        Expr ShortSource(ExpressionSyntax source) => ToBytes(source, TextOf(TypeOf(source)) == Text.Bytes ? 0xFFFF : 0);
        switch (intrinsic)
        {
            case Intrinsic.Length or Intrinsic.High:
            {
                Expr length = !bytes && intrinsic == Intrinsic.High ? ShortMaxLength(subject)
                    : bytes ? ByteStringLength(LowerExpression(subject)) : new H.Convert(new Deref(ShortAddress(subject)), HType.I32);
                return Coerce(length, HType.I32, Lower(resultType, call), call);
            }
            case Intrinsic.Low:
                return Coerce(Int(bytes ? 1 : 0), HType.I32, Lower(resultType, call), call);
            case Intrinsic.Copy:
            {
                var copied = SystemCall("_LStrCopy", bytes ? LowerExpression(subject) : ToBytes(subject, 0), Integer(1, 1), Integer(2, int.MaxValue));
                // Of a short string a short string of its type, as the binder types it (TO-DO-PAS "Native Pascal: Copy's
                // Result Type of Other Arguments"), in a temporary the bytes copied set.
                if (TextOf(resultType) == Text.Short && Lower(resultType, call) is StructType shortType)
                {
                    var kept = Temporary("short", shortType);
                    var maxLength = Int(TypeRelations.Root(resultType!).MaxLength ?? 255);
                    return new Sequence([new ExprStmt(SystemCall("_SStrFromLStr", FirstElement(new LocalRef(kept), shortType), maxLength, copied))], new LocalRef(kept));
                }
                return TextOf(resultType) == Text.Bytes ? copied : SystemCall("_UStrFromLStr", copied);
            }
            case Intrinsic.Delete:
                return bytes ? SystemCall("_LStrDelete", Place(subject), Integer(1, 1), Integer(2, 0))
                    : SystemCall("_SStrDelete", ShortAddress(subject), Integer(1, 1), Integer(2, 0));
            case Intrinsic.Insert:
                return bytes ? SystemCall("_LStrInsert", ToBytes(arguments[0].Expression, codePage), Place(subject), Integer(2, 1))
                    : SystemCall("_SStrInsert", ShortSource(arguments[0].Expression), ShortAddress(subject), ShortMaxLength(subject), Integer(2, 1));
            case Intrinsic.Pos:
                return SystemCall("_LStrPos", bytes ? ToBytes(arguments[0].Expression, codePage) : ShortSource(arguments[0].Expression),
                    bytes ? LowerExpression(subject) : ToBytes(subject, 0), Integer(2, 1));
            case Intrinsic.SetLength:
                if (bytes) return SystemCall("_LStrSetLength", Place(subject), Integer(1, 0), CodePage(codePage, call));
                // A short string's length byte; its characters are as they were.
                return new Sequence([new Assign(new Deref(ShortAddress(subject)), new H.Convert(Integer(1, 0), HType.U8))], Int(0));
            case Intrinsic.SetString when arguments.Count == 3:
            {
                var (pointer, wide) = SetStringBuffer(arguments[1].Expression);
                var count = new LocalRef(Temporary("len", HType.I32));
                var page = CodePage(codePage == 0xFFFF ? 0 : codePage, call);
                Expr made;
                if (pointer is null)
                {
                    var allocated = new LocalRef(Temporary("bytes", BytesType));
                    made = new Sequence([
                        new Assign(count, Integer(2, 0)),
                        new Assign(allocated, new H.Convert(NullConstant, BytesType)),
                        new ExprStmt(SystemCall("_LStrSetLength", allocated, count, page)),
                    ], allocated);
                }
                else
                {
                    var ptrType = wide ? new PointerType(HType.Char) : BytePointer;
                    var held = new LocalRef(Temporary("buf", ptrType));
                    var allocated = new LocalRef(Temporary("bytes", BytesType));
                    Expr makeNil = new Sequence([
                        new Assign(allocated, new H.Convert(NullConstant, BytesType)),
                        new ExprStmt(SystemCall("_LStrSetLength", allocated, count, page)),
                    ], allocated);
                    Expr fromChars = wide
                        ? SystemCall("_LStrFromUStr", new H.Call(SystemFunction("_StrOfChars"), [held, count]), page)
                        : SystemCall("_LStrFromChars", held, count, page);
                    made = new Sequence([
                        new Assign(held, pointer),
                        new Assign(count, Integer(2, 0)),
                    ], new Conditional(new Binary(BinaryOp.Eq, held, new H.Convert(NullConstant, ptrType)), makeNil, fromChars));
                }
                if (bytes) return new Sequence([new Assign(Place(subject), made)], Int(0));
                return new Sequence([new ExprStmt(SystemCall("_SStrFromLStr", ShortAddress(subject), ShortMaxLength(subject), made))], Int(0));
            }
            case Intrinsic.UniqueString:
            {
                // A short string is a value of its own. A byte string made its own where it is shared or a constant's
                // (OwnBytes), as dcc64 37.0 makes it, so that a write through PAnsiChar(S) changes no other string.
                if (!bytes) return Int(0);
                var statements = ImmutableArray.CreateBuilder<Stmt>();
                var held = new LocalRef(Temporary("text", new PointerType(BytesType)));
                statements.Add(new Assign(held, new H.AddressOf(Place(subject))));
                OwnBytes(held, statements);
                return new Sequence(statements.ToImmutable(), Int(0));
            }
            default:
                return Refused(call, $"the System routine {intrinsic} of this string");
        }
    }

    /// <summary>
    /// The address of an untyped argument (Move's, FillChar's): a place's; an untyped parameter's own, which is one; a long
    /// string's or a byte string's character's, the string made its own first where the argument is written (TO-DO-PAS
    /// "Native Pascal: Finalization Sections, ParamStr and Untyped Places").
    /// </summary>
    Expr UntypedAddress(ExpressionSyntax argument, bool written = true)
    {
        if (UntypedHeld(argument) is { } held) return new H.Convert(held, BytePointer);
        // P^: P, its address, which an untyped Pointer's P^ has no type to read through (Move(Input^, …) of System.NetEncoding).
        if (argument is DereferenceExpressionSyntax dereference && TypeOf(dereference.Expression) is { } pointer && TypeRelations.Root(pointer).TypeKind == TypeKind.Pointer)
            return new H.Convert(LowerExpression(dereference.Expression), BytePointer);
        if (argument is IndexExpressionSyntax { Indexes.Count: 1 } text && TypeOf(text.Expression) is { } indexed
            && TypeRelations.Root(indexed).TypeKind == TypeKind.String && Lower(indexed, text) is StringType)
        {
            if (!written) return new H.Convert(new H.AddressOf(Index(text)), BytePointer);
            // S[I] written: the character read first, which fails an index outside S, then S made its own and the
            // character's address in it.
            var position = text.Indexes[0];
            var offset = Temporary("index", HType.I32);
            return new Sequence([
                new Assign(new LocalRef(offset), new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), Int(1))),
                new ExprStmt(new StringChar(LowerExpression(text.Expression), new LocalRef(offset)))],
                new H.Convert(new Binary(BinaryOp.Add, new UniqueString(Place(text.Expression), null) { Span = SpanOf(text) }, new H.Convert(new LocalRef(offset), HType.I64)), BytePointer));
        }
        // A[I] of a byte string: its byte where it is, read; written, the string made its own first, as dcc64 37.0 makes it
        // (OwnCharacter; TO-DO-PAS "Native Pascal: Inc(Byte(S[2])) and a Typecast Character Given to a var Parameter, as dcc64").
        var address = argument is IndexExpressionSyntax index && TextOf(TypeOf(index.Expression)) == Text.Bytes
            ? new H.AddressOf(written && OwnCharacter(index) is { } own ? own : NarrowIndex(index))
            : new H.AddressOf(Place(argument));
        return new H.Convert(address, BytePointer);
    }
}
