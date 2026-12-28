// A Boolean holding a byte other than 0 or 1 (TO-DO-PAS "Native Pascal: A Boolean Holding a Byte Other Than 0 or 1", the
// user's answer (a); the Language Reference's section 16, item 17): a Boolean holds False or True only, and one whose byte a
// pointer, an absolute variable, Move or FillChar set to another value reads as True wherever it is read (Ord 1, = True,
// if, not, and, a case), the same at -O0 and -O2, where dcc64 37.0 keeps the byte. HNIR's Bool is LLVM's i1, whose load
// from a byte other than 0 or 1 is undefined (its low bit at -O0, the byte itself at -O2), so a Boolean read from memory
// another byte may be in is read as its byte, tested for not 0 (BooleanRead): a pointer's target (P^, P[I]), a var, out or
// const [ref] parameter's variable, a global or a typed constant, an object's field, a frame's (a captured variable), an
// absolute variable's, an element of an array of any kind and a field of a record, which a copy of the whole, a variant
// part's other fields or a pointer may have set, and a Boolean local or value parameter whose storage the routine exposes
// (BytesExposed: @, Addr, a by-reference argument, a typecast, a with statement, an absolute variable over it). Any other
// Boolean local or value parameter is written only by assignments of False or True and read as it is, so that LLVM keeps
// it in a register at -O2: the test costs nothing where the byte is read from memory anyway (a byte compared with 0 where
// an i1 was loaded). Which way a read is made is decided by its syntax, as the binder bound it.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// A Boolean's value read from a place another byte may be in (ByteMayDiffer): the place's byte, True where it is not 0;
    /// any other value as it is.
    /// </summary>
    Expr BooleanRead(ExpressionSyntax expression, TypeSymbol? type, Expr lowered)
    {
        if (type is null || TypeRelations.Root(type) is not { TypeKind: TypeKind.Boolean } root || !root.Name.Equals("Boolean", StringComparison.OrdinalIgnoreCase)
            || lowered is not (LocalRef or ParamRef or GlobalRef or FieldRef or ArrayElement or Deref) || !ByteMayDiffer(expression))
            return lowered;
        var address = lowered is Deref through ? through.Pointer : new H.AddressOf(lowered);
        var bytes = new Deref(new H.Convert(address, new PointerType(HType.U8)));
        return new Binary(BinaryOp.Ne, bytes, new Const((byte)0, HType.U8)) { Span = lowered.Span };
    }

    /// <summary>
    /// Whether a place of a Boolean may hold a byte other than 0 or 1: anything but a local, a value parameter or Result of the
    /// routine lowered that it does not expose (BytesExposed), and a field or an element of a call's result, which is no place.
    /// </summary>
    bool ByteMayDiffer(ExpressionSyntax place)
    {
        place = WithoutParentheses(place);
        switch (place)
        {
            // A static array's element where the array is a place (not a call's result), whose bytes a copy of the whole may
            // have brought; a dynamic array's, a pointer's and an open array's in memory.
            case IndexExpressionSyntax index:
                if (TypeOf(index.Expression) is not { } indexed) return false;
                return TypeRelations.Root(indexed).TypeKind is not TypeKind.Array || IsPlace(index.Expression);
            case IdentifierNameSyntax or MemberAccessExpressionSyntax:
                switch (SymbolOf(place))
                {
                    case VariableSymbol { Overlays: null, VariableKind: VariableKind.Local or VariableKind.Result } local when local.Container == current.Routine:
                        return BytesExposed(local);
                    case ParameterSymbol { Modifier: ParameterModifier.Value or ParameterModifier.Const } parameter when parameter.Container == current.Routine:
                        return BytesExposed(parameter);
                    // A record's field (an old-style object's) where the record is a place (not a call's result), whose bytes a
                    // copy of the whole record, a variant part's other fields or a pointer may have set; a class's, a pointer's,
                    // a with statement's or Self's object's (a bare name) in memory.
                    case FieldSymbol { IsClassVar: false } or PropertySymbol when place is MemberAccessExpressionSyntax { Expression: var instance }
                        && TypeOf(instance) is { } instanceType && TypeRelations.Root(instanceType).TypeKind is TypeKind.Record:
                        return IsPlace(instance);
                    default:
                        return true;
                }
            default:
                return true;
        }
    }

    /// <summary>
    /// Whether the routine lowered exposes a local's or a parameter's storage to writes of other types: its address taken (@,
    /// Addr), given by reference (a var, out, const [ref] or untyped parameter, Move, FillChar, BlockRead and the System
    /// routines that write their argument), cast (T(X), which may be written), a with statement's object, or overlaid by an
    /// absolute variable, its fields or elements taken so included; all are where the routine's declaration cannot be read.
    /// Unlike Lowerer.Order.cs' Exposed, an argument given by value does not expose it, so that WriteLn(B) and Ord(B) leave B
    /// where LLVM keeps it.
    /// </summary>
    bool BytesExposed(Symbol storage)
    {
        if (current.ExposedStorage is null)
        {
            var exposed = new HashSet<Symbol>();
            var routine = current.Routine?.BodyRoutine;
            var declaration = routine?.Implementation ?? routine?.Declaration;
            if (routine is null || declaration is null) return true;
            foreach (var symbol in routine.Locals?.Symbols ?? [])
                if (symbol is VariableSymbol { Overlays: { } overlaid })
                {
                    exposed.Add(overlaid);
                    if (Storage(overlaid) is { } held) exposed.Add(held);
                }
            foreach (var name in declaration.DescendantNodes<IdentifierNameSyntax>())
                if (SymbolOf(name) is { } symbol && symbol is VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result } or ParameterSymbol
                    && ExposesStorage(name))
                {
                    exposed.Add(symbol);
                    if (Storage(symbol) is { } held) exposed.Add(held);
                }
            current.ExposedStorage = exposed;
        }
        return current.ExposedStorage.Contains(storage);
    }

    /// <summary>Whether a variable's name starts a place (through fields and elements) that is exposed (BytesExposed).</summary>
    bool ExposesStorage(IdentifierNameSyntax name)
    {
        SyntaxNode node = name;
        while (node.Parent is MemberAccessExpressionSyntax member && member.Expression == node || node.Parent is IndexExpressionSyntax index && index.Expression == node
            || node.Parent is ParenthesizedExpressionSyntax)
            node = node.Parent;
        switch (node.Parent)
        {
            case AddressOfExpressionSyntax or WithStatementSyntax:
                return true;
            case ArgumentSyntax argument when argument.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                int at = 0;
                foreach (var each in invocation.Arguments.Arguments)
                {
                    if (each == argument) break;
                    at++;
                }
                return SymbolOf(invocation.Expression) switch
                {
                    RoutineSymbol { Intrinsic: not Intrinsic.None } intrinsic => intrinsic.Intrinsic is Intrinsic.Addr or Intrinsic.Move or Intrinsic.FillChar
                        or Intrinsic.BlockRead or Intrinsic.BlockWrite or Intrinsic.Read or Intrinsic.ReadLn or Intrinsic.Initialize or Intrinsic.Finalize
                        or Intrinsic.AtomicCmpExchange or Intrinsic.AtomicExchange or Intrinsic.AtomicIncrement or Intrinsic.AtomicDecrement
                        or Intrinsic.Str or Intrinsic.Val or Intrinsic.Inc or Intrinsic.Dec,
                    RoutineSymbol routine => at >= routine.Parameters.Count || ByReference(routine.Parameters[at]),
                    TypeSymbol => true,
                    _ => TypeOf(invocation.Expression) is not { } called || TypeRelations.Root(called).Signature is not { } signature
                        || at >= signature.Parameters.Count || ByReference(signature.Parameters[at]),
                };
            default:
                return false;
        }
    }

    /// <summary>
    /// Boolean(X) of an integer, a character or an enumeration wider than a byte that is no constant: its low byte, True where
    /// it is not 0, as dcc64 37.0 casts it (Boolean(I) of an Integer $100 False, $101 True; TO-DO-PAS "Native Pascal:
    /// Boolean(I) of a Wider Integer"), where its whole value was tested; null for any other typecast. A ByteBool's, a
    /// WordBool's and a LongBool's cast keeps the low bits as any integer's (Lowerer.WideBooleans.cs), and one of these to a
    /// Boolean tests the whole value, as dcc64 does.
    /// </summary>
    Expr? LowByteBoolean(ExpressionSyntax argument, TypeSymbol type, SyntaxNode at)
    {
        if (Lower(type, at) != HType.Bool || TypeOf(argument) is not { } from
            || TypeRelations.Root(from).TypeKind is not (TypeKind.Integer or TypeKind.Char or TypeKind.Enumeration or TypeKind.Subrange)
            || Lower(from, at) is not PrimitiveType wide || wide == HType.U8 || wide == HType.I8 || wide == HType.Bool)
            return null;
        return Coerce(Coerce(LowerExpression(argument), wide, HType.U8, at), HType.U8, HType.Bool, at);
    }

    /// <summary>Whether a parameter takes its argument's place: a var, out, const [ref] or untyped one.</summary>
    static bool ByReference(ParameterSymbol parameter) =>
        parameter.Type is null || parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out or ParameterModifier.ConstRef;
}
