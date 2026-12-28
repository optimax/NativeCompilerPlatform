// Open strings (TO-DO-PAS "Native Pascal: A var ShortString Parameter as an Open String", its probes of dcc64 37.0): a var
// parameter of System's OpenString, which the binder gives one declared OpenString, or ShortString under {$P+}, takes any short
// string variable, as Delphi passes it: two of HNIR's parameters, the variable's address and its greatest length (High), the
// parameter's name with $high as an open array's, in a routine's function, an interface's method, a procedural type's
// delegate and the thunks alike. The routine reads and writes the caller's variable, which it sees as a ShortString of 255,
// reading only its length and characters (HoldsShorter), and writes no more than High: an assignment to it, Insert,
// SetString, Str and Read into it (ShortMaxLength); High and SizeOf of it are its argument's at run time. A routine nested in
// its routine that uses it reaches both through its routine's frame, the variable's address as a var parameter's and its High
// in a field of its own (CapturedHigh; Lowerer.Closures.cs; TO-DO-PAS "Native Pascal: An Open String Parameter Used in a
// Nested Routine"), as dcc64 37.0 compiles it. A COM method's is refused.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether a parameter is an open string: a var one of System's OpenString.</summary>
    static bool IsOpenString(ParameterSymbol parameter) => parameter.Modifier == ParameterModifier.Var && parameter.Type is { IsOpenString: true };

    /// <summary>The key of an open string parameter's High in its routine's frame, where a nested routine uses the parameter.</summary>
    sealed record CapturedHigh(ParameterSymbol Parameter);

    /// <summary>
    /// The High of an open string parameter that an expression names: the routine's own, or, in a routine nested in its
    /// routine, the one its routine's frame holds (CapturedHigh); null for any other expression.
    /// </summary>
    Expr? OpenStringHigh(ExpressionSyntax expression)
    {
        if (SymbolOf(WithoutParentheses(expression)) is not ParameterSymbol parameter || !IsOpenString(parameter)) return null;
        if (parameter.Container == current.Routine && current.TryGetHigh(parameter, out var high)) return new ParamRef(high);
        var key = new CapturedHigh(parameter);
        return CapturedOwner(parameter) is { } owner && owner.Fields.ContainsKey(key) ? CapturedPlace(key, owner, expression) : null;
    }

    /// <summary>The greatest length a short string place takes: an open string's High, else its type's.</summary>
    Expr ShortMaxLength(ExpressionSyntax place) =>
        OpenStringHigh(place) ?? Int(TypeOf(place) is { } type ? TypeRelations.Root(type).MaxLength ?? 255 : 255);

    /// <summary>
    /// An open string parameter's argument: the variable's place seen as a ShortString of 255, and its greatest length; an
    /// open string parameter's own place and High, as the routine was given them.
    /// </summary>
    (Expr Place, Expr High) OpenStringArgument(ExpressionSyntax argument, ParameterSymbol parameter)
    {
        var type = Lower(parameter.Type, argument);
        if (OpenStringHigh(argument) is { } forwarded) return (Place(argument), forwarded);
        var given = TypeOf(argument);
        Expr high = Int(given is not null ? TypeRelations.Root(given).MaxLength ?? 255 : 255);
        if (given is not null && Lower(given, argument) == type) return (Place(argument), high);
        return (new Deref(new H.Convert(new H.AddressOf(Place(argument)), new PointerType(type))), high);
    }

    /// <summary>
    /// A value assigned to an open string parameter (<paramref name="high"/> its High): the value as a ShortString, then no
    /// more of it than High written into the caller's variable, by the System unit's _SStrAssign.
    /// </summary>
    void AssignOpenString(ExpressionSyntax target, Expr high, ExpressionSyntax value, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        if (Lower(TypeOf(target), target) is not StructType type)
        {
            Refuse(at, "this open string");
            return;
        }
        var kept = new LocalRef(Temporary("short", type));
        into.Add(new Assign(kept, LowerAssigned(value, TypeOf(target))) { Span = SpanOf(at) });
        into.Add(new ExprStmt(SystemCall("_SStrAssign", ShortAddress(target), high, FirstElement(kept, type))) { Span = SpanOf(at) });
    }

    /// <summary>SizeOf of an open string parameter, its argument's: High + 1; null for any other argument.</summary>
    Expr? OpenStringSize(ExpressionSyntax argument, SyntaxNode call) =>
        OpenStringHigh(argument) is { } high ? Coerce(new Binary(BinaryOp.Add, high, Int(1)), HType.I32, Lower(TypeOf((ExpressionSyntax)call), call), call) : null;
}
