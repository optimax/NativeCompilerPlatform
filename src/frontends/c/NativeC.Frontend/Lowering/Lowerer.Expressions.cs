// Expressions (6.5) but for the operators of two operands and calls (Lowerer.Operators.cs, Lowerer.Calls.cs).
using NativeC.Caesar;
using NativeC.Caesar.Syntax;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    /// <summary>What an expression gives, its side effects written; used says whether its value is asked for.</summary>
    Operand Expression(ExpressionSyntax syntax, bool used = true)
    {
        switch (syntax)
        {
            case ParenthesizedExpressionSyntax p: return Expression(p.Expression, used);
            case NameExpressionSyntax n: return Name(n);
            case LiteralExpressionSyntax l: return Literal(l);
            case StringExpressionSyntax s: return StringLiteral(s);
            case BinaryExpressionSyntax b: return Binary(b, used);
            case AssignmentExpressionSyntax a: return Assignment(a, used);
            case ConditionalExpressionSyntax c: return Conditional(c, used);
            case PrefixExpressionSyntax p: return Prefix(p, used);
            case PostfixExpressionSyntax p: return Step(p.Operand, p.OperatorToken.Kind == SyntaxKind.PlusPlusToken ? 1 : -1, after: true, used, p);
            case CallExpressionSyntax c: return Call(c);
            case CastExpressionSyntax c: return Cast(c, used);
            case MemberExpressionSyntax m: return MemberOf(m);
            case IndexExpressionSyntax i:
                var element = Sum(Rvalue(Expression(i.Expression), i.Expression), Rvalue(Expression(i.Index), i.Index), subtract: false, i);
                return Indirect(element, i);
            case SizeofExpressionSyntax s: return SizeOf(Unevaluated(s.Operand), s.Keyword.Kind == SyntaxKind.AlignofKeyword, s);
            case SizeofTypeSyntax s: return SizeOf(new Operand { Type = TypeOf(s.Type) }, s.Keyword.Kind == SyntaxKind.AlignofKeyword, s);
            case CompoundLiteralSyntax c: return CompoundLiteral(c);
            case GenericSelectionSyntax g: return Generic(g, used);
            case VaArgExpressionSyntax v: return VaArg(v);
            case OffsetofExpressionSyntax o: return OffsetOf(o);
            case InitializerListSyntax l: Error(DiagnosticIds.BadInitializer, "braces initialize an array or a struct, and are no value", l); return Wrong;
        }
        throw new InvalidOperationException($"an expression of kind {syntax.Kind}");
    }

    // A function or an object the program needs, unless only its type is asked for.
    void Use(Linked entity, SyntaxNode at)
    {
        if (unevaluated == 0 && entity.Used is null) entity.Used = SpanOf(at);
    }

    Operand Name(NameExpressionSyntax syntax)
    {
        // Caesar has reported a name that is missing.
        if (syntax.Identifier.IsMissing) return Wrong;
        var name = syntax.Identifier.ValueText;
        if (Find(name) is not { } symbol)
        {
            if (name is "__func__" or "__FUNCTION__" && function is not null) return StringOf(System.Text.Encoding.UTF8.GetBytes(function.Name), CType.Char, 1);
            Error(DiagnosticIds.Undeclared, $"'{name}' is not declared", syntax);
            // Once in a function is enough.
            scopes[^1].Names[name] = new Symbol(name, SymbolKind.Object, unknown);
            return Wrong;
        }
        if (IsWrong(symbol.Type)) return Wrong;
        switch (symbol.Kind)
        {
            case SymbolKind.EnumConstant: return Number(symbol.Value, CType.Int);
            case SymbolKind.Typedef: Error(DiagnosticIds.BadOperand, $"'{name}' is a type, not a value", syntax); return Wrong;
            case SymbolKind.Function:
                Use(symbol.Linked!, syntax);
                return new Operand { Type = symbol.Type, Function = symbol.Linked };
        }
        if (symbol.Local is { } local) return new Operand { Type = symbol.Type, Node = local, IsPlace = true };
        Use(symbol.Linked!, syntax);
        return PlaceOf(symbol.Linked!, symbol.Type.Kind == CKind.Array ? symbol.Linked!.Type : symbol.Type);
    }

    Operand Literal(LiteralExpressionSyntax syntax)
    {
        switch (syntax.Literal.Value)
        {
            case FloatingValue real: return ConstantOf(Constant.Of(real.Value), real.Suffix == 'f' ? CType.Float : real.Suffix == 'l' ? CType.LongDouble : CType.Double);
            case IntegerValue integer:
                // The first type of its list that holds it (6.4.4.1, 5): unsigned ones only with a u, or for one not decimal.
                CType[] types = [CType.Int, CType.UnsignedInt, CType.Long, CType.UnsignedLong, CType.LongLong, CType.UnsignedLongLong];
                foreach (var type in types)
                {
                    int longs = type.Kind is CKind.Int or CKind.UnsignedInt ? 0 : type.Kind is CKind.Long or CKind.UnsignedLong ? 1 : 2;
                    if (longs < integer.Longs || integer.Unsigned && !type.IsUnsigned || type.IsUnsigned && !integer.Unsigned && integer.IsDecimal) continue;
                    int bits = (int)layout.SizeOf(type) * 8 - (type.IsUnsigned ? 0 : 1);
                    if (bits == 64 || integer.Value >> bits == 0) return Number(unchecked((long)integer.Value), type);
                }
                return Number(unchecked((long)integer.Value), CType.UnsignedLongLong);
            case LiteralText text:
                // A character constant: an int of its char, or of several, the last lowest; with a prefix, of the wide type.
                if (text.Encoding != LiteralEncoding.Plain)
                {
                    var wide = WideType(text.Encoding);
                    var units = text.Units((int)layout.SizeOf(wide));
                    return Number(units.Count == 0 ? 0 : units[^1], wide);
                }
                long value = 0;
                var bytes = text.Units(1);
                foreach (uint unit in bytes) value = value << 8 | unit;
                if (bytes.Count > 4) Error(DiagnosticIds.BadOperand, "a character constant has four characters at most", syntax);
                return Number(bytes.Count == 1 ? (sbyte)value : value, CType.Int);
        }
        return Wrong;
    }

    CType WideType(LiteralEncoding encoding) => encoding switch
    {
        LiteralEncoding.Utf16 => CType.UnsignedShort,
        LiteralEncoding.Utf32 => CType.UnsignedInt,
        LiteralEncoding.Wide => layout.WideCharacterType,
        _ => CType.Char,
    };

    // Adjacent strings are one, of the encoding that any of them has.
    (List<uint> Units, CType Type) Text(StringExpressionSyntax syntax)
    {
        var encoding = LiteralEncoding.Plain;
        for (int i = 0; i < syntax.Literals.Count; i++)
        {
            var own = ((LiteralText)syntax.Literals[i].Value!).Encoding;
            if (own == LiteralEncoding.Plain || own == encoding) continue;
            if (encoding != LiteralEncoding.Plain) Error(DiagnosticIds.BadOperand, "adjacent strings have different prefixes", syntax.Literals[i]);
            encoding = own;
        }
        var type = WideType(encoding);
        var units = new List<uint>();
        for (int i = 0; i < syntax.Literals.Count; i++) units.AddRange(((LiteralText)syntax.Literals[i].Value!).Units((int)layout.SizeOf(type)));
        return (units, type);
    }

    Operand StringLiteral(StringExpressionSyntax syntax)
    {
        var (units, type) = Text(syntax);
        int size = (int)layout.SizeOf(type);
        var bytes = new byte[units.Count * size];
        for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)(units[i / size] >> 8 * (i % size));
        return StringOf(bytes, type, size);
    }

    Operand StringOf(byte[] text, CType type, int size)
    {
        var array = CType.Array(type, text.Length / size + 1);
        return PlaceOf(program.String(text, array, size), array);
    }

    Operand Indirect(Operand pointer, SyntaxNode at)
    {
        if (IsWrong(pointer)) return pointer;
        if (!pointer.Type.IsPointer) { Error(DiagnosticIds.BadOperand, $"'*' needs a pointer, not '{pointer.Type}'", at); return Wrong; }
        var type = pointer.Type.Element!;
        if (type.Kind == CKind.Function) return pointer.Constant is { Target: { } named } ? new Operand { Type = type, Function = named } : new Operand { Type = type, IsPlace = true, Node = Nodes.At(pointer.Node!, HType.U8) };
        if (type.Kind == CKind.Void) return new Operand { Type = type, IsPlace = true, Node = Nodes.At(pointer.Node!, HType.U8) };
        return Place(type, pointer.Node!, pointer.Constant is { Target: { } target } constant ? (target, constant.Bits) : null);
    }

    Operand Prefix(PrefixExpressionSyntax syntax, bool used)
    {
        var kind = syntax.OperatorToken.Kind;
        if (kind is SyntaxKind.PlusPlusToken or SyntaxKind.MinusMinusToken) return Step(syntax.Operand, kind == SyntaxKind.PlusPlusToken ? 1 : -1, after: false, used, syntax);
        var operand = Expression(syntax.Operand);
        if (IsWrong(operand)) return operand;
        if (kind == SyntaxKind.AmpersandToken)
        {
            if (operand.Function is not null) return Rvalue(operand, syntax);
            if (!operand.IsPlace) { Error(DiagnosticIds.BadOperand, "'&' needs a place in memory: a variable, a member, an element", syntax); return Wrong; }
            if (operand.BitField is not null) { Error(DiagnosticIds.BadOperand, "a bit-field has no address", syntax); return Wrong; }
            return AddressOf(operand);
        }
        operand = Rvalue(operand, syntax.Operand);
        if (IsWrong(operand)) return operand;
        if (kind == SyntaxKind.AsteriskToken) return Indirect(operand, syntax);
        if (kind == SyntaxKind.ExclamationToken) return OfTruth(Truth(operand, syntax.Operand) is Const { Value: bool known } ? new Const(!known, HType.Bool) : Not(Truth(operand, syntax.Operand)));
        if (!(kind == SyntaxKind.TildeToken ? operand.Type.IsInteger : operand.Type.IsArithmetic))
        {
            Error(DiagnosticIds.BadOperand, $"'{syntax.OperatorToken.ValueText}' does not apply to '{operand.Type}'", syntax);
            return Wrong;
        }
        operand = Promoted(operand, syntax);
        if (kind == SyntaxKind.PlusToken) return Value(operand.Type, operand.Node!, operand.Constant);
        if (operand.Constant is { Target: null } constant)
            return operand.Type.IsFloating ? ConstantOf(Constant.Of(-constant.Real), operand.Type) : Number(kind == SyntaxKind.TildeToken ? ~constant.Bits : unchecked(-constant.Bits), operand.Type);
        return Value(operand.Type, new Unary(kind == SyntaxKind.TildeToken ? UnaryOp.BitNot : UnaryOp.Neg, operand.Node!));
    }

    // Whether an expression is a place that can be assigned to (6.3.2.1, 1); reported where it is not.
    bool Modifiable(Operand place, SyntaxNode at)
    {
        if (IsWrong(place)) return false;
        string? why = !place.IsPlace ? "a value is not a place that can be assigned to" : place.Type.Kind == CKind.Array ? "an array cannot be assigned to"
            : (place.Type.Qualifiers & Qualifiers.Const) != 0 ? $"a place of the type '{place.Type}' cannot be assigned to" : !place.Type.IsComplete ? $"a place of the incomplete type '{place.Type}' cannot be assigned to" : null;
        if (why is not null) Error(DiagnosticIds.BadOperand, why, at);
        return why is null;
    }

    // A place that is read and then written: its address is computed once.
    Operand Once(Operand place)
    {
        if (place.Node is not Deref || place.Static is not null) return place;
        var address = Nodes.AddressOf(place.Node);
        return address is LocalRef ? place
            : new Operand { Type = place.Type, IsPlace = true, BitField = place.BitField, Node = Nodes.At(Kept(address, Nodes.VoidPointer), StorageOf(place.Type)) };
    }

    // ++ and --, before or after.
    Operand Step(ExpressionSyntax operand, int step, bool after, bool used, SyntaxNode at)
    {
        var place = Expression(operand);
        if (!Modifiable(place, operand)) return Wrong;
        if (!place.Type.IsScalar) { Error(DiagnosticIds.BadOperand, $"'{(step > 0 ? "++" : "--")}' does not apply to '{place.Type}'", at); return Wrong; }
        place = Once(place);
        if ((place.Type.Qualifiers & Qualifiers.Atomic) != 0 && place.Type.IsInteger && place.BitField is null && Watched(place, at))
        {
            var type = place.Type.Unqualified;
            var before = Value(type, Kept(new Atomic(AtomicOp.Add, place.Node, Constants.Node(Constant.Of(step), type, layout), null), layout.Scalar(type)));
            return after ? before : Converted(Arithmetic(SyntaxKind.PlusToken, before, Number(step, CType.Int), at), type, at);
        }
        var old = Rvalue(place, operand);
        if (IsWrong(old)) return old;
        if (after && used) old = Value(old.Type, Kept(old.Node!, layout.Scalar(old.Type)));
        var next = old.Type.IsPointer ? Sum(old, Number(step, CType.Int), subtract: false, at) : Arithmetic(SyntaxKind.PlusToken, old, Number(step, CType.Int), at);
        if (IsWrong(next)) return next;
        var stored = Store(place, Converted(next, place.Type, at), at, used && !after);
        return after ? old : stored;
    }

    Operand Cast(CastExpressionSyntax syntax, bool used)
    {
        var type = TypeOf(syntax.Type);
        var operand = Expression(syntax.Operand, used && type.Kind != CKind.Void);
        if (type.Kind == CKind.Void) return new Operand { Type = CType.Void };
        operand = Rvalue(operand, syntax.Operand);
        if (IsWrong(operand) || IsWrong(type)) return Wrong;
        var from = operand.Type;
        if (!type.IsScalar || !from.IsScalar || type.IsPointer && from.IsFloating || type.IsFloating && from.IsPointer)
        {
            Error(DiagnosticIds.Conversion, from.Kind == CKind.Void ? $"a cast to '{type}' of an expression without a value" : $"no cast from '{from}' to '{type}'", syntax);
            return Wrong;
        }
        return Converted(operand, type, syntax);
    }

    Operand MemberOf(MemberExpressionSyntax syntax)
    {
        var value = Expression(syntax.Expression);
        if (IsWrong(value) || syntax.Identifier.IsMissing) return Wrong;
        if (syntax.OperatorToken.Kind == SyntaxKind.ArrowToken)
        {
            value = Rvalue(value, syntax.Expression);
            if (IsWrong(value)) return value;
            if (!value.Type.IsPointer) { Error(DiagnosticIds.BadOperand, $"'->' needs a pointer, not '{value.Type}'", syntax); return Wrong; }
            value = Indirect(value, syntax);
        }
        if (value.Type.Kind != CKind.Struct) { Error(DiagnosticIds.BadOperand, $"'{value.Type}' has no members", syntax); return Wrong; }
        if (!value.Type.IsComplete) { Error(DiagnosticIds.Incomplete, $"'{value.Type}' is incomplete here", syntax); return Wrong; }
        if (value.Type.Tag!.Find(syntax.Identifier.ValueText) is not { } member) { Error(DiagnosticIds.Undeclared, $"'{value.Type.Unqualified}' has no member '{syntax.Identifier.ValueText}'", syntax.Identifier); return Wrong; }
        return Within(value, member.Offset, member.Type.With(value.Type.Qualifiers), member.Width is null ? null : member);
    }

    Operand SizeOf(Operand operand, bool alignment, SyntaxNode at)
    {
        if (IsWrong(operand)) return operand;
        if (operand.BitField is not null) { Error(DiagnosticIds.BadOperand, "a bit-field has no size", at); return Wrong; }
        var type = operand.Type;
        if (alignment && type is { Kind: CKind.Array, Length: null }) type = type.Element!;
        if (!type.IsComplete) { Error(DiagnosticIds.Incomplete, $"'{type}' has no {(alignment ? "alignment" : "size")}", at); return Wrong; }
        return Number(alignment ? layout.AlignmentOf(type) : layout.SizeOf(type), layout.SizeType);
    }

    // _Generic (6.5.1.1): the value whose type is the expression's, as a value has it; the others are not even checked.
    Operand Generic(GenericSelectionSyntax syntax, bool used)
    {
        var (outer, live) = (code, reachable);
        code = new();
        unevaluated++;
        var type = Rvalue(Expression(syntax.Expression), syntax.Expression).Type;
        unevaluated--;
        (code, reachable) = (outer, live);
        if (IsWrong(type)) return Wrong;
        ExpressionSyntax? chosen = null, otherwise = null;
        for (int i = 0; i < syntax.Associations.Count; i++)
        {
            var association = syntax.Associations[i];
            if (association.Type is null) otherwise = association.Value;
            else if (TypeOf(association.Type) is var named && !IsWrong(named) && CType.Compatible(named, type.Unqualified))
            {
                if (chosen is not null) Error(DiagnosticIds.BadOperand, $"two of _Generic's types are '{type}'", association);
                chosen ??= association.Value;
            }
        }
        if ((chosen ?? otherwise) is { } value) return Expression(value, used);
        Error(DiagnosticIds.BadOperand, $"none of _Generic's types is '{type}'", syntax);
        return Wrong;
    }

    Operand OffsetOf(OffsetofExpressionSyntax syntax)
    {
        var type = TypeOf(syntax.Type);
        long offset = 0;
        bool Member(SyntaxToken name)
        {
            if (IsWrong(type)) return false;
            if (type.Kind == CKind.Struct && type.IsComplete && type.Tag!.Find(name.ValueText) is { Width: null } member) { offset += member.Offset; type = member.Type; return true; }
            Error(DiagnosticIds.Undeclared, $"'{type}' has no member '{name.ValueText}' with an offset", name);
            return false;
        }
        if (!Member(syntax.Identifier)) return Wrong;
        for (int i = 0; i < syntax.Designators.Count; i++)
        {
            if (syntax.Designators[i] is MemberDesignatorSyntax member) { if (!Member(member.Identifier)) return Wrong; continue; }
            var index = (IndexDesignatorSyntax)syntax.Designators[i];
            if (type.Kind != CKind.Array) { Error(DiagnosticIds.BadOperand, $"'{type}' has no elements", index); return Wrong; }
            if (IntegerConstant(index.Index, "an element's index") is not { } at) return Wrong;
            type = type.Element!;
            offset += at * layout.SizeOf(type);
        }
        return Number(offset, layout.SizeType);
    }
}
