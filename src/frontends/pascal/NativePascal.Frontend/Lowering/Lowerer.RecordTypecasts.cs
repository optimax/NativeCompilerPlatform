// Typecasts between a record and an ordinal of one size, as Delphi's (TO-DO-PAS "Native Pascal: Typecasts Between Records
// and Ordinals of One Size"): WordRec(W).Lo of a Word, as the VCL's Vcl.ImgList reads one, and Word(R) of a two-byte record
// read the value's bits as the other type's, through a temporary (Reinterpret); as a place, WordRec(W).Hi := 1, TPair(W) :=
// R or a var argument, the typecast is the argument's place seen as the other type, so that a write changes the argument.
// A record and a static array of one size, neither holding a counted value, likewise: PrnRec(UserData) of a TTextRec's 32
// bytes, as Vcl.Printers' AssignPrn reads and writes them (TO-DO-PAS "Native Pascal: Text Files' Device Drivers").
// Two records of one size likewise, neither holding a counted value (TO-DO-PAS "Native Pascal: A Record Cast to Another
// Record of Its Size"): TWMKey(Message) of a TMessage, as the VCL's units read and write their messages; a record cast to a
// type of its own HNIR struct (TPair(P) of a TPair) is its place or its value as it is. A record with a class operator
// Explicit or Implicit to the other converts through it instead, as dcc64 converts it (Invocation, ConversionOperator).
// A record or a static array and a real, a set, a pointer or an object, a static array and an ordinal or a static array,
// a set and a real or an ordinal, a real and a pointer or an object likewise (TO-DO-PAS "Native Pascal: A Typecast of a
// Function's Result to a Record"): TR8(D), TR4(FS()), Single(R) and Single(R) := 1.5, TR4(S) of a set, TArr4(I), TR8(P),
// as dcc64 37.0 reads and writes them. An ordinal and a pointer, an object or a class reference of one size as a place
// (TObject(N) := O, Inc(NativeInt(O)), a var argument; TO-DO-PAS "Native Pascal: Typecasts Between Ordinals and Objects"),
// whose values Coerce converts. A short string type and a record, a static array, a set, a real or an ordinal but a
// character likewise (TS7(I64), Int64(S7), Int64(S7) := N; TO-DO-PAS "Native Pascal: Casts of Equal Size the Lowering
// Refuses, as dcc64 Compiles Them").
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether a typecast is one between a record and an ordinal (an integer, a character, an enumeration, a Boolean) of one size.</summary>
    static bool IsRecordOrdinalTypecast(TypeSymbol? from, TypeSymbol? to)
    {
        if (from is null || to is null) return false;
        var (source, target) = (TypeRelations.Root(from).TypeKind, TypeRelations.Root(to).TypeKind);
        static bool Ordinal(TypeKind kind) => kind is TypeKind.Integer or TypeKind.Char or TypeKind.Enumeration or TypeKind.Boolean or TypeKind.Subrange;
        if (!(source == TypeKind.Record && Ordinal(target) || Ordinal(source) && target == TypeKind.Record)) return false;
        return TypeLayout.Of(from).Size is { } size && TypeLayout.Of(to).Size == size;
    }

    /// <summary>Whether a typecast is one between a record and a static array of one size, neither holding a counted value.</summary>
    bool IsRecordArrayTypecast(TypeSymbol? from, TypeSymbol? to)
    {
        if (from is null || to is null) return false;
        var (source, target) = (TypeRelations.Root(from).TypeKind, TypeRelations.Root(to).TypeKind);
        if (!(source == TypeKind.Record && target == TypeKind.Array || source == TypeKind.Array && target == TypeKind.Record)) return false;
        return TypeLayout.Of(from).Size is { } size && TypeLayout.Of(to).Size == size && !IsCountedType(Lower(from, null)) && !IsCountedType(Lower(to, null));
    }

    /// <summary>
    /// Whether a typecast is one between two records of one size that no class operator converts, either of one HNIR struct
    /// (a record cast to its own type) or neither holding a counted reference (HoldsCounted).
    /// </summary>
    bool IsRecordRecordTypecast(TypeSymbol? from, TypeSymbol? to)
    {
        if (from is null || to is null || TypeRelations.Root(from).TypeKind != TypeKind.Record || TypeRelations.Root(to).TypeKind != TypeKind.Record) return false;
        if (TypeLayout.Of(from).Size is not { } size || TypeLayout.Of(to).Size != size || ConversionOperator(from, to, typecast: true) is not null) return false;
        var (source, target) = (Lower(from, null), Lower(to, null));
        return source.Equals(target) || !HoldsCounted(source) && !HoldsCounted(target);
    }

    /// <summary>
    /// Whether a typecast reads a value as another type of its size, beside a record's and an ordinal's, a record's and a
    /// static array's and two records' typecasts, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Typecast of a
    /// Function's Result to a Record"): a record or a static array and a real (a Currency or a Comp too) or a set (TR8(D),
    /// Single(R), TR4(S) of a set) or a pointer, an object or a class reference (TR8(P), Pointer(R)), a static array and an
    /// ordinal or another static array (TArr4(I), Integer(A)), a set and a real or an ordinal (TSet4(I) := [5] a place too),
    /// a real and a pointer, an object or a class reference (Pointer(D)), an ordinal and a pointer, an object or a class
    /// reference (TObject(N) := O, Inc(NativeInt(O)); TO-DO-PAS "Native Pascal: Typecasts Between Ordinals and Objects"),
    /// whose values convert instead (IsOrdinalReferenceTypecast), a short string type and a record, a static array, a set, a
    /// real or an ordinal but a character, which converts (TS7(I64), Int64(S7), TS7(D), TRec8(S7); TO-DO-PAS "Native Pascal:
    /// Casts of Equal Size the Lowering Refuses, as dcc64 Compiles Them"); neither holding a counted value (a string, a
    /// dynamic array, an interface, a procedural value), nor a Real48, nor a record a class operator converts.
    /// </summary>
    bool IsBitsTypecast(TypeSymbol? from, TypeSymbol? to)
    {
        if (from is null || to is null || TypeLayout.Of(from).Size is not { } size || TypeLayout.Of(to).Size != size) return false;
        var (source, target) = (BitsKind(from), BitsKind(to));
        bool pair = (Math.Min(source, target), Math.Max(source, target)) switch
        {
            (1 or 2, 3 or 4 or 6) or (2, 2 or 5) or (3, 4 or 5) or (4 or 5, 6) or (1 or 2 or 3 or 4 or 5, 7) => true,
            _ => false,
        };
        if (pair && (source == 7 || target == 7) && TypeRelations.Root(source == 7 ? to : from).TypeKind == TypeKind.Char) return false;
        if (!pair || (source == 1 || target == 1) && ConversionOperator(from, to, typecast: true) is not null) return false;
        return !HoldsCounted(Lower(from, null)) && !HoldsCounted(Lower(to, null));
    }

    /// <summary>A type's kind among those whose bits a typecast reads (IsBitsTypecast); 0 for others.</summary>
    static int BitsKind(TypeSymbol type) => TypeRelations.Root(type) switch
    {
        { TypeKind: TypeKind.Record } => 1,
        { TypeKind: TypeKind.Array } => 2,
        { TypeKind: TypeKind.Set } => 3,
        { TypeKind: TypeKind.Real, Name: not "Real48" } => 4,
        { TypeKind: TypeKind.Integer or TypeKind.Char or TypeKind.Enumeration or TypeKind.Boolean } => 5,
        { TypeKind: TypeKind.Pointer or TypeKind.Class or TypeKind.ClassReference } => 6,
        { TypeKind: TypeKind.String, MaxLength: not null } => 7,
        _ => 0,
    };

    /// <summary>
    /// T(X) of a short string type and another type whose bits it reads (IsBitsTypecast): X's bits as a T's, ahead of the
    /// string conversions (NarrowConversion), as dcc64 37.0 reads them; null for any other typecast.
    /// </summary>
    Expr? ShortStringBits(ExpressionSyntax argument, TypeSymbol target, SyntaxNode at) =>
        TypeOf(argument) is { } from && (BitsKind(from) == 7 || BitsKind(target) == 7) ? RecordOrdinalTypecast(argument, target, at) : null;

    /// <summary>
    /// Whether a typecast is one between an ordinal and a pointer, an object or a class reference, whose value converts,
    /// widened or cut (Coerce), as dcc64 37.0 converts it, and whose bits are the other's only as a place of one size.
    /// </summary>
    static bool IsOrdinalReferenceTypecast(TypeSymbol from, TypeSymbol to) => (Math.Min(BitsKind(from), BitsKind(to)), Math.Max(BitsKind(from), BitsKind(to))) == (5, 6);

    /// <summary>
    /// Whether an HNIR type is or holds in its fields a reference the platform counts: a string, an array, a delegate, an
    /// object, or an interface (a variant's VRef among them), whose bits read as another type's would not be counted.
    /// </summary>
    bool HoldsCounted(HType type) => type switch
    {
        StructType s => StructFields(s).Any(field => HoldsCounted(field.Type)),
        InterfaceType => true,
        _ => type.IsCounted,
    };

    /// <summary>
    /// T(X) of a record and an ordinal, of a record and a static array, of two records, or another typecast of X's bits
    /// (IsBitsTypecast), of one size: X's bits as a T's, a Boolean's byte true where it is not 0, as dcc64 reads one; null
    /// for other typecasts, and for a record cast to its own HNIR struct, which converts as it is.
    /// </summary>
    Expr? RecordOrdinalTypecast(ExpressionSyntax argument, TypeSymbol target, SyntaxNode at)
    {
        if (TypeOf(argument) is not { } from || IsOrdinalReferenceTypecast(from, target)
            || !IsRecordOrdinalTypecast(from, target) && !IsRecordArrayTypecast(from, target) && !IsRecordRecordTypecast(from, target) && !IsBitsTypecast(from, target))
            return null;
        var to = Lower(target, at);
        if (Lower(from, at).Equals(to)) return null;
        if (to == HType.Bool) return Coerce(Reinterpret(LowerExpression(argument), Lower(from, at), HType.U8), HType.U8, HType.Bool, at);
        return Reinterpret(LowerExpression(argument), Lower(from, at), to);
    }

    /// <summary>
    /// Whether a typecast is one between two ordinals (an integer, a character, an enumeration, a Boolean) of one size, which
    /// as a place is the argument's place seen as the type, as dcc64 37.0 writes it (Byte(B) := 5 of a Boolean, Integer(C)
    /// given to a var Integer; TO-DO-PAS "Native Pascal: Byte(B) := X of a Boolean Lowered, as dcc64"), and whose value
    /// converts instead (Coerce). A Boolean written so holds that byte, and the routine exposes it (Lowerer.BooleanBytes.cs),
    /// so that it reads as True where the byte is not 0, as the Language Reference's section 16, item 17 has it.
    /// </summary>
    static bool IsOrdinalOrdinalTypecast(TypeSymbol? from, TypeSymbol? to) =>
        from is not null && to is not null && BitsKind(from) == 5 && BitsKind(to) == 5 && TypeLayout.Of(from).Size is { } size && TypeLayout.Of(to).Size == size;

    /// <summary>
    /// Whether a typecast is one between two of a pointer, an object and a class reference, which as a place is the argument's
    /// place seen as the type, as dcc64 37.0 passes and writes it (SetObj(TObject(P)), MakeChild(TChild(B)), Pointer(O) := P,
    /// SetClass(TClass(CR)); TO-DO-PAS "Native Pascal: A Typecast as a var Argument"), and whose value converts instead
    /// (Coerce; a class's checked as section 15, point 4 of the Language Reference has it). Neither is counted (a Pascal
    /// class's objects are not), so the bits written are the variable's.
    /// </summary>
    static bool IsReferenceReferenceTypecast(TypeSymbol? from, TypeSymbol? to) => from is not null && to is not null && BitsKind(from) == 6 && BitsKind(to) == 6;

    /// <summary>
    /// Whether T(X) is a record's and an ordinal's, a record's and a static array's, two records', two ordinals', two
    /// references' or another typecast of the bits (IsBitsTypecast) of one size of a place X, or of a string's character X
    /// that it writes (IsWrittenCharacter), itself a place.
    /// </summary>
    bool IsRecordOrdinalPlace(InvocationExpressionSyntax cast) =>
        SymbolOf(cast.Expression) is TypeSymbol type && cast.Arguments.Arguments.Count == 1 && cast.Arguments.Arguments[0].Expression is var argument
        && (IsPlace(argument) || IsWrittenCharacter(cast, argument))
        && (IsRecordOrdinalTypecast(TypeOf(argument), type) || IsRecordArrayTypecast(TypeOf(argument), type) || IsRecordRecordTypecast(TypeOf(argument), type)
            || IsBitsTypecast(TypeOf(argument), type) || IsOrdinalOrdinalTypecast(TypeOf(argument), type) || IsReferenceReferenceTypecast(TypeOf(argument), type));

    /// <summary>
    /// Whether X of T(X) is a character of a string variable that the typecast writes as dcc64 37.0 writes it (TO-DO-PAS
    /// "Native Pascal: Byte(S[2]) := X of a String's Character Lowered, as dcc64"): a short string's, which is a place, in
    /// any use; a long string's or a byte string's where the typecast begins an assignment's target (Byte(A[2]) := 66,
    /// Word(S[2]) := 65, TPair(S[1]).Lo := 71), the character written where it is, the string not made the variable's own
    /// first, as dcc64's (another variable holding it sees the write: the Language Reference's section 15, point 3), or a
    /// place passed by reference, changed by Inc or Dec or addressed (BeginsReference: SetW(Word(S[2])), Inc(Byte(A[2])),
    /// Inc(TPair(S[1]).Lo), @Word(S[2])), the character in the string made the variable's own first, as dcc64 makes it
    /// (TO-DO-PAS "Native Pascal: Inc(Byte(S[2])) and a Typecast Character Given to a var Parameter, as dcc64"). Read, or
    /// given to a const parameter, it is a value.
    /// </summary>
    bool IsWrittenCharacter(InvocationExpressionSyntax cast, ExpressionSyntax argument) =>
        WithoutParentheses(argument) is IndexExpressionSyntax { Indexes.Count: 1 } index && IsPlace(index.Expression) && TypeOf(index.Expression) is { } text
        && TextOf(text) switch
        {
            Text.Short => true,
            Text.Bytes => BeginsTarget(cast) || BeginsReference(cast),
            Text.Unicode => Lower(text, index) is StringType && (BeginsTarget(cast) || BeginsReference(cast)),
            _ => false,
        };

    /// <summary>
    /// The place T(X) names where it is a record's and an ordinal's, a record's and a static array's, two records' or two
    /// ordinals' typecast of one size: X's place seen as a T, or X's place itself where T is X's HNIR type; a string's
    /// character's (IsWrittenCharacter) seen as a T, its index checked under {$R+} as a read checks it, as dcc64 37.0's:
    /// where it is (a short string's, or one an assignment's target begins), or in the string made the variable's own first
    /// (Lowerer.Strings.cs' OwnCharacter); null for others.
    /// </summary>
    Expr? RecordOrdinalPlace(InvocationExpressionSyntax cast)
    {
        if (!IsRecordOrdinalPlace(cast)) return null;
        var type = (TypeSymbol)SymbolOf(cast.Expression)!;
        var argument = cast.Arguments.Arguments[0].Expression;
        // A string's character (IsWrittenCharacter), or a long string's or a byte string's that a typed pointer that moves by an
        // index reaches (PS[I, J], a place; Lowerer.MovedIndexes.cs).
        if (WithoutParentheses(argument) is IndexExpressionSyntax index && (!IsPlace(argument) || MovedCountedText(index) is not null))
        {
            var character = !BeginsTarget(cast) && OwnCharacter(index) is { } own ? own : Index(index);
            return new Deref(new H.Convert(new H.AddressOf(character), new PointerType(Lower(type, cast)))) { Span = SpanOf(cast) };
        }
        if (Lower(type, cast).Equals(Lower(TypeOf(argument), cast))) return Place(argument);
        return new Deref(new H.Convert(new H.AddressOf(Place(argument)), new PointerType(Lower(type, cast)))) { Span = SpanOf(cast) };
    }
}
