// Str and Val (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"), as Delphi's. Str(X[:Width[:Decimals]], S) puts in S
// what Write(X:Width:Decimals) would write, an integer's or a real's, a variant's as a Double's (VariantStr): Write's routine of its type (Lowerer.Write.cs) between
// the System unit's _StrStart and _StrEnd, which collect Write's characters. Val(S, V, Code) sets V to S's integer or real
// and Code to 0, or V to the value read before the error and Code to the position of S's character in error: the System
// unit's _ValInteger (in Integer's range, or Int64's for an 8-byte integer and a Cardinal, as dcc64 37.0 reads them:
// TO-DO-PAS "Native Pascal: Val's Value After an Error"; a narrower type's value truncated, as Delphi's), _ValUnsigned (a
// UInt64's), _ValReal and _ValCurrency (a Currency's, of _ValReal's double). S and the string Str sets may be of any string type.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Str(X[:Width[:Decimals]], S).</summary>
    void LowerStr(IReadOnlyList<ArgumentSyntax> arguments, SourceSpan? span, ImmutableArray<Stmt>.Builder into)
    {
        var value = arguments[0];
        var root = TypeOf(value.Expression) is { } type ? TypeRelations.Root(type) : null;
        if (root?.TypeKind is not (TypeKind.Integer or TypeKind.Subrange or TypeKind.Real or TypeKind.Variant))
        {
            Refuse(value.Expression, "Str of this type");
            return;
        }
        Expr text = root.TypeKind == TypeKind.Variant ? VariantStr(value)
            : new Sequence([new ExprStmt(SystemCall("_StrStart")), new ExprStmt(WriteCall(value, null))], SystemCall("_StrEnd"));
        if (StoreText(arguments[1].Expression, text, span) is { } store) into.Add(store);
    }

    /// <summary>
    /// Str's text of a variant: the variant as a Double, written as a real is, 23 characters wide without a width
    /// (EVariantTypeCastError for a text that is no number and for Null, 0 for Unassigned), as dcc64 37.0's Str converts it
    /// (TO-DO-PAS "Native Pascal: Str of a Variant Lowered", its probes); converted before _StrStart, so that its error leaves
    /// Write's text going where it went.
    /// </summary>
    Expr VariantStr(ArgumentSyntax value)
    {
        var integer = SystemType("Integer");
        Expr width = value.Width is { } given ? LowerTo(given, integer) : new Const(23, HType.I32);
        Expr decimals = value.Precision is { } precision ? LowerTo(precision, integer) : new Const(-1, HType.I32);
        var real = new LocalRef(Temporary("str", HType.F64));
        return new Sequence([new Assign(real, VariantCall("_VarToReal", value.Expression, LowerExpression(value.Expression))),
            new ExprStmt(SystemCall("_StrStart")), new ExprStmt(SystemCall("_WriteReal", real, width, decimals))], SystemCall("_StrEnd"));
    }

    /// <summary>Val(S, V, Code).</summary>
    void LowerVal(IReadOnlyList<ArgumentSyntax> arguments, SourceSpan? span, ImmutableArray<Stmt>.Builder into)
    {
        var target = arguments[1].Expression;
        var type = TypeOf(target);
        var lowered = Lower(type, target);
        var text = AsString(arguments[0].Expression);
        var code = Place(arguments[2].Expression);
        Expr value = (type is null ? TypeKind.Error : TypeRelations.Root(type).TypeKind) switch
        {
            TypeKind.Integer or TypeKind.Subrange when Sized(lowered) == HType.U64 => Coerce(SystemCall("_ValUnsigned", text, code), HType.U64, lowered, target),
            // An 8-byte integer's and a Cardinal's in Int64's range (Wide), as dcc64 37.0 reads them.
            TypeKind.Integer or TypeKind.Subrange => Coerce(SystemCall("_ValInteger", text, code, new Const(type!.Size == 8 || lowered == HType.U32, HType.Bool)),
                HType.I64, lowered, target),
            // A Currency's in ten-thousandths (Lowerer.Currency.cs); a Comp's through a real's.
            TypeKind.Real when IsCurrency(lowered) => OfBits(SystemCall("_ValCurrency", text, code), lowered),
            TypeKind.Real => Coerce(SystemCall("_ValReal", text, code), HType.F64, lowered, target),
            _ => Refused(target, "Val of this type"),
        };
        into.Add(new Assign(Place(target), value) { Span = span });
    }

    /// <summary>A string's assignment to a variable of any string type (a byte string's in its code page, a short string's truncated); null where refused.</summary>
    Stmt? StoreText(ExpressionSyntax target, Expr text, SourceSpan? span)
    {
        var type = TypeOf(target);
        switch (TextOf(type))
        {
            case Text.Unicode:
                return new Assign(Place(target), text) { Span = span };
            case Text.Bytes:
                return new Assign(Place(target), SystemCall("_LStrFromUStr", text, CodePage(TypeRelations.CodePageOf(type!), target))) { Span = span };
            case Text.Short:
                return new ExprStmt(SystemCall("_SStrFromUStr", ShortAddress(target), ShortMaxLength(target), text)) { Span = span };
            default:
                Refuse(target, "a string of this type");
                return null;
        }
    }
}
