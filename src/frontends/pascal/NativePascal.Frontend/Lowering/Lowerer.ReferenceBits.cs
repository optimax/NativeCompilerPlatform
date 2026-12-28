// A long string, a dynamic array or a procedural value cast to or from an ordinal (TO-DO-PAS "Native Pascal: Long Strings,
// Dynamic Arrays and Procedural Values Cast To and From Ordinals"), which dcc64 37.0 takes as the reference's bits, the
// binder's Conversions.ReferenceOrdinalCast saying which. A string's or a dynamic array's bits are Delphi's data pointer,
// its first character's or element's address, nil for an empty one; the platform's reference is the object's start, the
// data 16 bytes after it (the object ABI, Documents/architecture/object-abi-v1-draft.md, section 3), so the ordinal is
// the data's address (Pointer(S) and Pointer(A), Coerce) and a reference made of an ordinal the object 16 bytes before
// it, nil for 0, read without counting it, as Delphi's cast reads it; an assignment of it counts it as any. A method
// reference (reference to) is the platform's counted delegate, one pointer as Delphi's interface is, so its bits are the
// ordinal's or a pointer's as they are. A plain procedural value is Delphi's code pointer: an ordinal cast to one is the
// delegate that calls the code at its address (Lowerer.NativeDelegates.cs), as a Pointer cast to one is, and one written
// where an ordinal is is a routine's code (Lowerer.CodePointers.cs' CodeValue); npas's own procedural value, a counted
// delegate, cast to an ordinal is the code it holds, as @P gives it (Lowerer.Procedural.cs' PlainCode). As a place, an
// ordinal written where a string or an array is (NativeInt(S) := N) stores its bits there without counting, as Delphi's
// does, and a string, an array or a method reference written where an ordinal is (string(N) := S, TRef(N) := R) is
// counted, the reference it replaces released, as Delphi counts it; a method reference's is the ordinal's or the
// pointer's place seen as the reference, a var argument too, while the others, whose bits are not the ordinal's, are
// refused where a place is passed by reference or changed otherwise.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The bytes from a string's or an array's reference to its data, its first character or element (the object ABI's section 3).</summary>
    const long DataOffset = 16;

    static readonly PointerType DataPointer = new(HType.Void);

    /// <summary>The kinds of typecasts between a reference and an ordinal that this file lowers (ReferenceOrdinalKind).</summary>
    enum ReferenceKind { None, Data, Reference, Code }

    /// <summary>
    /// The kind of a typecast between a reference and an ordinal that this file lowers, as the binder's
    /// Conversions.ReferenceOrdinalCast takes them: a long string and an 8-byte ordinal, or a dynamic array and any ordinal
    /// (Data, its data's address); a method reference and an 8-byte ordinal or a pointer (Reference, its bits: TRef0(Code),
    /// Pointer(PR^), as dcc64 37.0 casts them; TO-DO-PAS "Native Pascal: A Pointer Cast to a Reference-to Type"); a plain
    /// procedural type and any ordinal (Code, its code). None for any other pair, string(C) of a character among them,
    /// which converts it.
    /// </summary>
    ReferenceKind ReferenceOrdinalKind(TypeSymbol? reference, TypeSymbol? ordinal)
    {
        if (reference is null || ordinal is null) return ReferenceKind.None;
        if (TypeRelations.Root(ordinal).TypeKind == TypeKind.Pointer)
            return TypeRelations.Root(reference) is { TypeKind: TypeKind.Procedural, IsReference: true } ? ReferenceKind.Reference : ReferenceKind.None;
        if (TypeRelations.Root(ordinal).TypeKind is not (TypeKind.Integer or TypeKind.Char or TypeKind.Enumeration or TypeKind.Boolean or TypeKind.Subrange))
            return ReferenceKind.None;
        bool pointerSized = TypeLayout.Of(ordinal).Size == pointerSize;
        return TypeRelations.Root(reference) switch
        {
            { TypeKind: TypeKind.String, MaxLength: null } when pointerSized => ReferenceKind.Data,
            { TypeKind: TypeKind.DynamicArray } => ReferenceKind.Data,
            { TypeKind: TypeKind.Procedural, IsReference: true } when pointerSized => ReferenceKind.Reference,
            { TypeKind: TypeKind.Procedural, IsMethodPointer: false, IsReference: false } => ReferenceKind.Code,
            _ => ReferenceKind.None,
        };
    }

    /// <summary>
    /// ReferenceOrdinalKind, with a record or a static array of 8 bytes holding no counted value taken as an 8-byte ordinal
    /// beside a long string or a dynamic array (Data): TPtrRec(S), TArr8(A), string(R8) read and write Delphi's data pointer,
    /// as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A String's Bits Read as a Record"); but an array of characters
    /// beside a string, whose characters AnsiString(W4) converts (Lowerer.CharArrays.cs). Such a record or static array, or
    /// a short string type of 8 bytes (string[7]), is taken so beside a plain procedural type too (Code): TBytes8(F), TS7(F),
    /// TFunc(B8) read Delphi's code pointer, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Casts of Equal Size the
    /// Lowering Refuses, as dcc64 Compiles Them").
    /// </summary>
    ReferenceKind ReferenceBitsKind(TypeSymbol? reference, TypeSymbol? ordinal) =>
        reference is not null && IsPointerBits(ordinal) && TypeRelations.Root(reference) is { TypeKind: TypeKind.String, MaxLength: null } or { TypeKind: TypeKind.DynamicArray }
            && !(TypeRelations.Root(reference).TypeKind == TypeKind.String && TypeRelations.CharArrayElement(ordinal!) is not null)
            ? ReferenceKind.Data
            : IsPlainProcedural(reference) && (IsPointerBits(ordinal) || ordinal is not null && TypeRelations.Root(ordinal) is { TypeKind: TypeKind.String, MaxLength: var len } && len == pointerSize - 1)
                ? ReferenceKind.Code : ReferenceOrdinalKind(reference, ordinal);

    /// <summary>Whether a type is a record or a static array of pointer width holding no counted value, whose bits a pointer's are.</summary>
    bool IsPointerBits(TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type).TypeKind is TypeKind.Record or TypeKind.Array && TypeLayout.Of(type).Size == pointerSize && !HoldsCounted(Lower(type, null));

    /// <summary>A pointer's bits as a value of a type: an ordinal's widened or cut, a record's, a static array's or a short string's of 8 bytes as they are (ReferenceBitsKind).</summary>
    Expr FromPointerBits(Expr pointer, HType to, SyntaxNode at) => to is StructType ? Reinterpret(pointer, DataPointer, to) : Coerce(pointer, DataPointer, to, at);

    /// <summary>A value's bits as a pointer: an ordinal's widened or cut, a record's, a static array's or a short string's of 8 bytes as they are (ReferenceBitsKind).</summary>
    Expr ToPointerBits(Expr value, HType from, SyntaxNode at) => from is StructType ? Reinterpret(value, from, DataPointer) : Coerce(value, from, DataPointer, at);

    /// <summary>
    /// The temporaries that hold the data pointer's bits of a long string's or a dynamic array's typecast to a record or a
    /// static array whose field or element an assignment writes (TPtrRec(S).P := nil; ReferenceBitsWrite), by the typecast:
    /// its place while that assignment is lowered.
    /// </summary>
    readonly Dictionary<InvocationExpressionSyntax, LocalRef> bitsPlaces = [];

    /// <summary>
    /// The typecast of a long string or a dynamic array to a record or a static array of 8 bytes (ReferenceBitsKind's Data)
    /// that an assignment's target writes a part of, through fields and elements (TPtrRec(S).P, TArr8(A)[0]); null for any
    /// other target, and for one whose typecast holds its bits already.
    /// </summary>
    InvocationExpressionSyntax? PartOfDataBits(ExpressionSyntax target)
    {
        var node = WithoutParentheses(target);
        if (node is not (MemberAccessExpressionSyntax or IndexExpressionSyntax)) return null;
        while (true)
        {
            switch (node)
            {
                case MemberAccessExpressionSyntax member when SymbolOf(member) is FieldSymbol && TypeOf(member.Expression) is { } owner && TypeRelations.Root(owner).TypeKind == TypeKind.Record:
                    node = WithoutParentheses(member.Expression);
                    continue;
                case IndexExpressionSyntax index when TypeOf(index.Expression) is { } indexed && TypeRelations.Root(indexed).TypeKind == TypeKind.Array:
                    node = WithoutParentheses(index.Expression);
                    continue;
                case InvocationExpressionSyntax cast when !bitsPlaces.ContainsKey(cast) && TypecastOf(cast) is var (argument, type) && IsPointerBits(type)
                    && ReferenceBitsKind(TypeOf(argument), type) == ReferenceKind.Data:
                    return cast;
                default:
                    return null;
            }
        }
    }

    /// <summary>T(X) of one argument, a type's typecast or string(X): X and T; null for any other expression.</summary>
    (ExpressionSyntax Argument, TypeSymbol Type)? TypecastOf(ExpressionSyntax expression)
    {
        if (WithoutParentheses(expression) is not InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast) return null;
        if (SymbolOf(cast.Expression) is TypeSymbol type) return (only.Expression, type);
        return cast.Expression is StringTypeSyntax && TypeOf(cast) is { } stringType ? (only.Expression, stringType) : null;
    }

    /// <summary>
    /// T(X) of a long string, a dynamic array or a procedural value and an ordinal: the data's address as the ordinal, cut
    /// to its size (a Boolean's byte true where it is not 0), and the ordinal widened by its sign as the data's address, a
    /// record's or a static array's of 8 bytes as they are (ReferenceBitsKind); a method reference's bits and an 8-byte
    /// ordinal's or a pointer's; an ordinal as the code of a plain procedural type, and a plain procedural value as an
    /// ordinal the code it holds, cut to the ordinal's size. Null for any other typecast.
    /// </summary>
    Expr? ReferenceOrdinalTypecast(ExpressionSyntax argument, TypeSymbol target, SyntaxNode at)
    {
        if (TypeOf(argument) is not { } from) return null;
        var (source, wanted) = (ReferenceBitsKind(from, target), ReferenceBitsKind(target, from));
        if (source != ReferenceKind.None)
        {
            var (fromType, to) = (Lower(from, at), Lower(target, at));
            var value = LowerExpression(argument);
            // NativeInt(GetProc) of a plain procedural value: the code it holds, Delphi's address of its routine, as @P gives
            // it (Lowerer.Procedural.cs' PlainCode), as dcc64 37.0 casts it (TO-DO-PAS "Native Pascal: A Plain Procedural
            // Value Cast to an Ordinal as Its Code"), as a record's, a static array's or a short string's of 8 bytes its bits.
            if (source == ReferenceKind.Code) return FromPointerBits(PlainCode(value, fromType, at), to, at);
            // TPtrRec(S) of a record of 8 bytes: the data's address read as the record.
            if (source == ReferenceKind.Data && IsPointerBits(target)) return Reinterpret(Coerce(value, fromType, DataPointer, at), DataPointer, to);
            if (source == ReferenceKind.Data) return Coerce(Coerce(value, fromType, DataPointer, at), DataPointer, to, at);
            // A method reference's bits, where it is or through a temporary, which holds a call's result until the routine ends, as Delphi holds it.
            return IsHnirPlace(value) ? new Deref(new H.Convert(new AddressOf(value), new PointerType(to))) { Span = SpanOf(at) } : Reinterpret(value, fromType, to);
        }
        if (wanted == ReferenceKind.None) return null;
        var (ordinalType, reference) = (Lower(from, at), Lower(target, at));
        var ordinal = LowerExpression(argument);
        switch (wanted)
        {
            case ReferenceKind.Data:
                // The reference's bits in a temporary read as the reference, as Reinterpret reads them, which Once reads again;
                // string(R) of a pointer-sized record its bits as the data's address.
                var bits = new LocalRef(Temporary("bits", NativeUnsigned));
                var address = IsPointerBits(from) ? Reinterpret(ordinal, ordinalType, NativeUnsigned) : Coerce(Coerce(ordinal, ordinalType, DataPointer, at), DataPointer, NativeUnsigned, at);
                return new Sequence([new Assign(bits, address), new Assign(bits, ReferenceOfData(bits))],
                    new Deref(new H.Convert(new AddressOf(bits), new PointerType(reference)))) { Span = SpanOf(at) };
            case ReferenceKind.Reference:
                return Reinterpret(ordinal, ordinalType, reference);
            default:
                return NativeDelegate(ToPointerBits(ordinal, ordinalType, at), target, at);
        }
    }

    /// <summary>The bits of a string's or an array's reference whose data is at an address (a NativeUnsigned): 0 for 0.</summary>
    Expr ReferenceOfData(Expr address) =>
        new Conditional(new Binary(BinaryOp.Eq, address, NativeUConst(0)), NativeUConst(0), new Binary(BinaryOp.Sub, address, NativeUConst((ulong)DataOffset)));

    /// <summary>
    /// The address of the data of a string or an array whose reference's bits a local holds (a NativeUnsigned): 0 for nil and for an
    /// empty one (a literal ''), as Pointer(S) gives it.
    /// </summary>
    Expr DataOfReference(LocalRef bits, HType reference)
    {
        var held = new Deref(new H.Convert(new AddressOf(bits), new PointerType(reference)));
        Expr length = reference is StringType ? new StringLength(held) : new ArrayLength(held);
        var empty = new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Eq, bits, NativeUConst(0)), new Binary(BinaryOp.Eq, length, Int(0)));
        return new Conditional(empty, NativeUConst(0), new Binary(BinaryOp.Add, bits, NativeUConst((ulong)DataOffset)));
    }

    /// <summary>
    /// NativeInt(S) := N, TPtrRec(S) := R of a long string or a dynamic array S: N's or R's bits stored as the reference
    /// whose data they address, nothing counted; TPtrRec(S).P := X, a field's or an element's write: the data's address
    /// read into a temporary as the record (PartOfDataBits), the part written there, the temporary's bits stored back so;
    /// string(N) := S, TArr(N) := A of a pointer-sized ordinal or record N: S counted where the reference N holds the data of is,
    /// which it releases, and N given S's data's address; TProc(N) := Routine of a plain procedural type: the routine's
    /// code, and TProc(N) := F of a value made at run time the code it holds (Lowerer.CodePointers.cs' CodeValue);
    /// TBytes(F) := B and TRec(F) := R of a plain procedural variable F: the delegate that calls the code at the bits
    /// written (NativeDelegate). Null for any other assignment; a method reference's typecast is a place (ReferenceBitsPlace).
    /// </summary>
    Stmt? ReferenceBitsWrite(AssignmentStatementSyntax assignment)
    {
        var span = SpanOf(assignment);
        if (PartOfDataBits(assignment.Target) is { } part && TypecastOf(part) is var (stringOrArray, _))
        {
            // The reference's bits as the data's address, 16 bytes on, nil as 0, never read through: a part written before
            // (TBytes(S)[0] := 0) may have left them addressing no string, as Delphi's bits may.
            var placeOf = Temporary("place", new PointerType(NativeUnsigned));
            var held = new Deref(new LocalRef(placeOf));
            var partBits = new LocalRef(Temporary("bits", NativeUnsigned));
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            statements.Add(new Assign(new LocalRef(placeOf), new H.Convert(new AddressOf(Place(stringOrArray)), new PointerType(NativeUnsigned))) { Span = span });
            var data = new Conditional(new Binary(BinaryOp.Eq, held, NativeUConst(0)), NativeUConst(0),
                new Binary(BinaryOp.Add, held, NativeUConst((ulong)DataOffset)));
            statements.Add(new Assign(partBits, data) { Span = span });
            bitsPlaces[part] = partBits;
            try
            {
                LowerAssignment(assignment, statements);
            }
            finally
            {
                bitsPlaces.Remove(part);
            }
            statements.Add(new Assign(held, ReferenceOfData(partBits)) { Span = span });
            return new H.Block(statements.ToImmutable());
        }
        if (TypecastOf(assignment.Target) is not var (argument, type) || TypeOf(argument) is not { } heldType) return null;
        var (source, wanted) = (ReferenceBitsKind(heldType, type), ReferenceBitsKind(type, heldType));
        if (source == ReferenceKind.Data)
        {
            var given = LowerTo(assignment.Value, type);
            var asBits = IsPointerBits(type) ? Reinterpret(given, Lower(type, assignment), NativeUnsigned) : Coerce(given, Lower(type, assignment), NativeUnsigned, assignment);
            var stored = Once(asBits, NativeUnsigned, ReferenceOfData);
            return new Assign(new Deref(new H.Convert(new AddressOf(Place(argument)), new PointerType(NativeUnsigned))), stored) { Span = span };
        }
        // TBytes(F) := B, TRec(F) := R of a plain procedural variable: the bits written the code it calls (NativeDelegate), as
        // dcc64 37.0 writes them (TO-DO-PAS "Native Pascal: Casts of Equal Size the Lowering Refuses, as dcc64 Compiles Them");
        // NativeInt(F) of a function's variable is its call, no place (E2064).
        if (source == ReferenceKind.Code)
        {
            var codeBits = ToPointerBits(LowerTo(assignment.Value, type), Lower(type, assignment), assignment);
            return new Assign(Place(argument), NativeDelegate(codeBits, heldType, assignment)) { Span = span };
        }
        if (wanted == ReferenceKind.Code)
        {
            var code = CodeValue(assignment.Value, type) ?? Refused(assignment.Value, "a procedural value made at run time written where an ordinal is");
            return new Assign(Place(argument), FromPointerBits(code, Lower(heldType, assignment), assignment)) { Span = span };
        }
        if (wanted != ReferenceKind.Data) return null;
        // The ordinal's place, the reference's bits beside it, the value written as the reference there, counted (nil for
        // '' or nil, not the literal ''), then its data's address written back.
        var place = Temporary("place", new PointerType(NativeUnsigned));
        var bits = new LocalRef(Temporary("bits", NativeUnsigned));
        var ordinal = new Deref(new LocalRef(place));
        var referenceType = Lower(type, assignment);
        var value = compilation.GetConstantValue(assignment.Value) is NilValue or "" ? NullConstant : LowerAssigned(assignment.Value, type);
        return new H.Block([
            new Assign(new LocalRef(place), new H.Convert(new AddressOf(Place(argument)), new PointerType(NativeUnsigned))) { Span = span },
            new Assign(bits, ReferenceOfData(ordinal)) { Span = span },
            new Assign(new Deref(new H.Convert(new AddressOf(bits), new PointerType(referenceType))), value) { Span = span },
            new Assign(ordinal, DataOfReference(bits, referenceType)) { Span = span },
        ]);
    }

    /// <summary>
    /// TRef(N) of a method reference type and an 8-byte ordinal or a pointer N as a place: N's place seen as the reference,
    /// whose writes the platform counts; a long string's, a dynamic array's or a plain procedural value's typecast with an
    /// ordinal, whose bits are not the other's, refused (an assignment is ReferenceBitsWrite's). Null for any other
    /// expression.
    /// </summary>
    Expr? ReferenceBitsPlace(InvocationExpressionSyntax cast)
    {
        if (TypecastOf(cast) is not var (argument, type) || TypeOf(argument) is not { } held) return null;
        // TPtrRec(S) whose field an assignment writes: the temporary that holds its bits (ReferenceBitsWrite).
        if (bitsPlaces.TryGetValue(cast, out var bits)) return new Deref(new H.Convert(new AddressOf(bits), new PointerType(Lower(type, cast)))) { Span = SpanOf(cast) };
        var (source, wanted) = (ReferenceBitsKind(held, type), ReferenceBitsKind(type, held));
        if (wanted == ReferenceKind.Reference)
            return new Deref(new H.Convert(new AddressOf(Place(argument)), new PointerType(Lower(type, cast)))) { Span = SpanOf(cast) };
        if (source != ReferenceKind.None || wanted != ReferenceKind.None)
            return Refused(cast, "a long string, a dynamic array or a plain procedural value cast to or from an ordinal, passed by reference or changed but by an assignment");
        return null;
    }
}
