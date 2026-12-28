// P[I, J…] of a typed pointer that moves by an index ({$POINTERMATH ON}, a PChar, a PByte), its further indexes taking the
// element I after P's own (TO-DO-PAS "Native Pascal: A Pointer Indexed by Pointer Math With Further Indexes"): P[I, J] is
// P[I][J], as the binder types it (Binder.Bodies.cs' IndexedElement) and dcc64 37.0 reads and writes it, of an element that
// is a pointer that moves, a pointer to a static array, a static array, a dynamic array or a string, read, written, given
// as a var argument and addressed (@P[I, J]).
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// The levels of P[I, J…] of a typed pointer that moves by an index, from its first index up to a string's, whose
    /// character the caller reads or writes, or to its last: the place reached, its type and the position of the first index
    /// not taken (a string's, or the count). Null where P is no such pointer, or one that points to a static array, whose
    /// indexes StaticIndex takes.
    /// </summary>
    (Expr Place, TypeSymbol Type, int Next)? MovedLevels(IndexExpressionSyntax index)
    {
        if (index.Indexes.Count < 2 || TypeOf(index.Expression) is not { } pointerType || TypeRelations.IndexedArray(pointerType) is not null
            || TypeRelations.Root(pointerType) is not { TypeKind: TypeKind.Pointer, ElementType: { } element })
            return null;
        Expr place = new Deref(new Binary(BinaryOp.Add, LowerExpression(index.Expression), PointerOffset(index.Indexes[0]))) { Span = SpanOf(index) };
        TypeSymbol type = element;
        int next = 1;
        while (next < index.Indexes.Count)
        {
            // A pointer to a static array gives the index to the array, P[I] being P^[I].
            if (TypeRelations.IndexedArray(type) is { } pointed)
            {
                place = new Deref(place) { Span = SpanOf(index) };
                type = pointed;
            }
            var root = TypeRelations.Root(type);
            switch (root.TypeKind)
            {
                case TypeKind.Array:
                    if (StaticLevel(place, type, index, next) is not var (row, rowType, after)) return null;
                    (place, type, next) = (row, rowType, after);
                    continue;
                case TypeKind.Pointer when root.ElementType is { } target:
                    place = new Deref(new Binary(BinaryOp.Add, place, PointerOffset(index.Indexes[next]))) { Span = SpanOf(index) };
                    type = target;
                    next++;
                    continue;
                case TypeKind.DynamicArray when Lower(type, index) is ArrayType dynamic && root.ElementType is { } item:
                    var position = index.Indexes[next];
                    place = CountedElement(place, dynamic, Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), dynamic.Value, 0, index);
                    type = item;
                    next++;
                    continue;
                case TypeKind.String:
                    return (place, type, next);
                default:
                    return null;
            }
        }
        return (place, type, next);
    }

    /// <summary>
    /// The long string or byte string whose character P[I, J…] of a typed pointer that moves by an index reaches at its last
    /// index, by the types MovedLevels follows; null for any other index. Such a character is read, written by System's
    /// routines (MovedCharacterWrite) and addressed, and passed by reference in the string made its own first, as S[J] is
    /// (Place, Lowerer.Strings.cs' OwnCharacter).
    /// </summary>
    TypeSymbol? MovedCountedText(IndexExpressionSyntax index)
    {
        if (index.Indexes.Count < 2 || TypeOf(index.Expression) is not { } pointerType || TypeRelations.IndexedArray(pointerType) is not null
            || TypeRelations.Root(pointerType) is not { TypeKind: TypeKind.Pointer, ElementType: { } type })
            return null;
        for (int next = 1; next < index.Indexes.Count;)
        {
            if (TypeRelations.IndexedArray(type) is { } pointed) type = pointed;
            var root = TypeRelations.Root(type);
            switch (root.TypeKind)
            {
                case TypeKind.Array when root.ElementType is { } element:
                    next += Math.Min(Shape(type).Dimensions.Count, index.Indexes.Count - next);
                    type = element;
                    continue;
                case TypeKind.Pointer or TypeKind.DynamicArray when root.ElementType is { } element:
                    next++;
                    type = element;
                    continue;
                case TypeKind.String:
                    return next == index.Indexes.Count - 1 && (Lower(type, index) is StringType || TextOf(type) == Text.Bytes) ? type : null;
                default:
                    return null;
            }
        }
        return null;
    }

    /// <summary>A pointer's index as the elements it moves by (an Int64).</summary>
    Expr PointerOffset(ExpressionSyntax position) => Coerce(LowerExpression(position), TypeOf(position), HType.I64, position);

    /// <summary>
    /// A static array's level of P[I, J…] at a place: its element, or the row that fewer indexes leave (the whole
    /// expression's type), through its first element's address, each index checked under {$R+}, as StaticIndex reaches one.
    /// </summary>
    (Expr Place, TypeSymbol Type, int Next)? StaticLevel(Expr place, TypeSymbol arrayType, IndexExpressionSyntax index, int next)
    {
        var (dimensions, element) = Shape(arrayType);
        if (Lower(arrayType, index) is not StructType structType || element is null) return null;
        int taken = Math.Min(dimensions.Count, index.Indexes.Count - next);
        long stride = 1;
        foreach (var (_, count) in dimensions) stride *= count;
        Expr? offset = null;
        for (int i = 0; i < taken; i++)
        {
            var position = index.Indexes[next + i];
            stride /= dimensions[i].Count;
            Expr term = IndexChecked(new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I64, position), new Const(dimensions[i].Low, HType.I64)),
                dimensions[i].Low, dimensions[i].Count, position);
            if (stride != 1) term = new Binary(BinaryOp.Mul, term, new Const(stride, HType.I64));
            offset = offset is null ? term : new Binary(BinaryOp.Add, offset, term);
        }
        Expr address = new Binary(BinaryOp.Add, FirstElement(place, structType), offset!);
        if (taken == dimensions.Count) return (new Deref(address) { Span = SpanOf(index) }, element, next + taken);
        var row = TypeOf(index)!;
        return (new Deref(new H.Convert(address, new PointerType(Lower(row, index)))) { Span = SpanOf(index) }, row, next + taken);
    }

    /// <summary>
    /// P[I, J…] of a typed pointer that moves by an index, read or as a place: its element (MovedLevels), or a string's
    /// character at the last index, a long string's or a byte string's from 1 through its data (CountedElement), a short
    /// string's from 0 where it is. Null for any other index.
    /// </summary>
    Expr? MovedIndex(IndexExpressionSyntax index)
    {
        if (MovedLevels(index) is not var (place, type, next)) return null;
        if (next == index.Indexes.Count) return place;
        if (next != index.Indexes.Count - 1) return null;
        var position = index.Indexes[next];
        if (Lower(type, index) is StringType)
            return CountedElement(place, HType.String, new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), Int(1)), HType.Char, 0, index);
        if (TextOf(type) == Text.Bytes)
            return CountedElement(place, BytesType, new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), Int(1)), HType.U8, 3, index);
        if (TextOf(type) == Text.Short && Lower(type, index) is StructType shortType)
            return new Deref(new Binary(BinaryOp.Add, FirstElement(place, shortType), Coerce(LowerExpression(position), TypeOf(position), HType.I64, position))) { Span = SpanOf(index) };
        return null;
    }

    /// <summary>
    /// P[I, J] := C of a long string's or a byte string's character reached through a typed pointer that moves by an index
    /// (MovedLevels): System's _StrSetChar or _LStrSetChar of the string where it is, as S[J] := C writes one (SetStringChar),
    /// which makes it the string's own first. Null for any other assignment; a short string's character is a place.
    /// </summary>
    Stmt? MovedCharacterWrite(AssignmentStatementSyntax assignment)
    {
        if (assignment.Target is not IndexExpressionSyntax { Indexes.Count: > 1 } target || TypeOf(target.Expression) is not { } pointerType
            || TypeRelations.Root(pointerType).TypeKind != TypeKind.Pointer || TypeRelations.IndexedArray(pointerType) is not null)
            return null;
        if (MovedLevels(target) is not var (place, type, next) || next != target.Indexes.Count - 1) return null;
        var position = target.Indexes[next];
        if (Lower(type, target) is StringType)
        {
            var at = WrittenIndex(Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), () => StringLengthOf(place), target);
            return new ExprStmt(new H.Call(SystemFunction("_StrSetChar"), [place, at, LowerTo(assignment.Value, CharType)])) { Span = SpanOf(target) };
        }
        if (TextOf(type) == Text.Bytes)
        {
            Expr Count() => OnceOrRead(place, BytesType, bytes => new Conditional(new Binary(BinaryOp.Eq, bytes, NullConstant), Int(0),
                new Binary(BinaryOp.Sub, new ArrayLength(bytes), Int(3))));
            var at = WrittenIndex(Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), Count, target);
            return new ExprStmt(SystemCall("_LStrSetChar", place, at, LowerTo(assignment.Value, SystemType("AnsiChar")))) { Span = SpanOf(target) };
        }
        return null;
    }
}
