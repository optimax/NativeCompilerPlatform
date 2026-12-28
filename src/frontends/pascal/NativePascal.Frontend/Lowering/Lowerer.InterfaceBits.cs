// An interface cast to or from an 8-byte integer or a pointer (TO-DO-PAS "Native Pascal: An Interface Cast to or From an
// 8-Byte Integer"): NativeInt(I), Pointer(I), IFoo(N), IFoo(P), and IFoo(N) := I, which dcc64 37.0 takes as the interface's
// pointer, a cast without a reference of its own and a place that counts the interface it holds. A COM reference is one
// pointer, Delphi's, so the integer is its bits: read where it is, and written as a COM reference where the integer is,
// which the platform counts as it counts any place of it. A Native Pascal interface is its object and its table, which no
// 8 bytes hold: the integer is its object's address, a cast back the object converted to the interface (HNIR's checked
// conversion, borrowed as Delphi's cast is), and a write System's _IntfToBits, which counts the new reference and releases
// the old one, so that a round trip keeps the count Delphi keeps.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether an HNIR type is one an interface's typecast takes, a pointer-sized integer (NativeInt/NativeUInt) or a pointer.</summary>
    bool IsPointerSized(HType type) => type is PointerType || Sized(type) == NativeSigned || Sized(type) == NativeUnsigned;

    /// <summary>Whether an HNIR type is a real of 8 bytes: a Double's (an Extended's), Currency's or Comp's struct.</summary>
    static bool IsEightByteReal(HType type) => type == HType.F64 || type is StructType { Name: CurrencyName or CompName };

    /// <summary>
    /// An interface's value as an 8-byte integer or a pointer, or such a value as an interface: a COM reference's bits, a
    /// Native Pascal interface's object's address and that object converted back; null for any other conversion.
    /// </summary>
    Expr? InterfaceBits(Expr value, HType from, HType to, SyntaxNode at)
    {
        // A real of 8 bytes, Double(I) and IFoo(D): the 8-byte integer's bits as the real's and back (on 64-bit targets).
        if (pointerSize == 8 && from is InterfaceType && IsEightByteReal(to) && InterfaceBits(value, from, HType.I64, at) is { } bits) return Reinterpret(bits, HType.I64, to);
        if (pointerSize == 8 && IsEightByteReal(from) && to is InterfaceType) return InterfaceBits(Reinterpret(value, from, HType.I64), HType.I64, to, at);
        if (from is InterfaceType source && IsPointerSized(to))
        {
            if (comNames.Contains(source.Name)) return IsHnirPlace(value) ? new Deref(new H.Convert(new AddressOf(value), new PointerType(to))) : Reinterpret(value, from, to);
            var objectType = Lower(ObjectType, at);
            return Coerce(new H.Convert(value, objectType), objectType, to, at);
        }
        if (IsPointerSized(from) && to is InterfaceType target)
        {
            if (comNames.Contains(target.Name)) return Reinterpret(value, from, to);
            var objectType = Lower(ObjectType, at);
            return new H.Convert(Coerce(value, from, objectType, at), to);
        }
        return null;
    }

    /// <summary>Whether an HNIR expression is a place whose address the verifier takes (Verifier.IsPlace's, without calls).</summary>
    static bool IsHnirPlace(Expr value) => value switch
    {
        LocalRef or ParamRef or GlobalRef or ArrayElement or Deref => true,
        FieldRef field => IsHnirPlace(field.Instance),
        _ => false,
    };

    /// <summary>IFoo(N) of an 8-byte integer or a pointer N, a typecast of an interface type: N and the interface type; null for any other expression.</summary>
    (ExpressionSyntax Argument, TypeSymbol Interface)? InterfaceBitsCast(ExpressionSyntax target)
    {
        while (target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        if (target is not InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast || SymbolOf(cast.Expression) is not TypeSymbol type || !IsInterfaceType(type))
            return null;
        if (TypeOf(only.Expression) is not { } held || IsInterfaceType(held) || !IsPointerSized(Lower(held, only.Expression))) return null;
        return (only.Expression, type);
    }

    /// <summary>Pointer(I), NativeInt(I), Double(I) of an interface variable I: I, its interface type and the cast's type; null for any other expression.</summary>
    (ExpressionSyntax Argument, TypeSymbol Interface, TypeSymbol Target)? InterfaceToBitsCast(ExpressionSyntax target)
    {
        while (target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        if (target is not InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast || SymbolOf(cast.Expression) is not TypeSymbol to || IsInterfaceType(to))
            return null;
        if (TypeOf(only.Expression) is not { } held || !IsInterfaceType(held)) return null;
        var lowered = Lower(to, cast);
        return IsPointerSized(lowered) || (pointerSize == 8 && IsEightByteReal(lowered)) ? (only.Expression, held, to) : null;
    }

    /// <summary>
    /// IComFoo(N) := C and Pointer(C) := P (NativeInt(C) := N) as places: a COM reference where N is (counted), or C's own
    /// 8-byte slot seen as a pointer/integer/real (uncounted, as Delphi's Pointer(C) := nil clears a reference without releasing).
    /// </summary>
    Expr? ComBitsPlace(InvocationExpressionSyntax cast)
    {
        if (InterfaceBitsCast(cast) is var (argument, type) && IsComInterface(type))
            return new Deref(new H.Convert(new AddressOf(Place(argument)), new PointerType(Lower(type, cast)))) { Span = SpanOf(cast) };
        if (InterfaceToBitsCast(cast) is var (comArgument, comType, target) && IsComInterface(comType))
            return new Deref(new H.Convert(new AddressOf(Place(comArgument)), new PointerType(Lower(target, cast)))) { Span = SpanOf(cast) };
        return null;
    }

    /// <summary>
    /// IFoo(N) := I of a Native Pascal interface: System's _IntfToBits of N's address and I as IInterface; Pointer(I) := P
    /// (NativeInt(I) := N) of a Native Pascal interface: stored uncounted (StoreUncounted) without releasing the previous
    /// reference or retaining the new one, as Delphi's Pointer(I) := nil does; null for any other assignment.
    /// </summary>
    Stmt? InterfaceBitsWrite(AssignmentStatementSyntax assignment)
    {
        if (InterfaceBitsCast(assignment.Target) is var (argument, type) && !IsComInterface(type))
        {
            var place = new H.Convert(new AddressOf(Place(argument)), new PointerType(HType.Void));
            return new ExprStmt(SystemCall("_IntfToBits", place, LowerTo(assignment.Value, IInterfaceType))) { Span = SpanOf(assignment) };
        }
        if (InterfaceToBitsCast(assignment.Target) is var (ifaceArgument, iface, target) && !IsComInterface(iface))
        {
            usesUncountedStore = true;
            var ifaceType = Lower(iface, assignment);
            var place = new AddressOf(Place(ifaceArgument));
            if (compilation.GetConstantValue(assignment.Value) is NilValue or 0L or 0UL or 0.0)
                return new StoreUncounted(place, NullConstant) { Span = SpanOf(assignment) };
            var loweredTarget = Lower(target, assignment);
            var given = LowerTo(assignment.Value, target);
            Expr bits = IsEightByteReal(loweredTarget) ? Reinterpret(given, loweredTarget, VoidPointer)
                : Coerce(given, loweredTarget, VoidPointer, assignment.Value);
            Expr value = Once(bits, VoidPointer, pointer => new Conditional(
                new Binary(BinaryOp.Eq, pointer, new H.Convert(NullConstant, VoidPointer)),
                new H.Convert(NullConstant, ifaceType),
                InterfaceBits(pointer, VoidPointer, ifaceType, assignment)!));
            return new StoreUncounted(place, value) { Span = SpanOf(assignment) };
        }
        return null;
    }
}
