// Variables declared absolute (TO-DO-PAS "Native Pascal: absolute Over a Variable of Another Type or a Local", its probes of
// dcc64 37.0): X: T absolute Y is Y's storage seen as a T, read and written through it, as dcc64 overlays them, Y a global, a
// local (of the routine, or of one around it, whose frame then holds Y: Lowerer.Closures.cs captures Y for X), a parameter (a
// var, const or out one's the caller's variable, an untyped or an open array one's what it is given) or a typed constant, of
// any type and size (Binder.BindAbsolute). X has no storage of its own, no first value and no finalization: a string over a
// Pointer is the Pointer's bits seen as a string, which an assignment to X releases and holds as it does any string's place,
// and which nothing releases when X's routine ends. A T larger than Y reads and writes the bytes after Y, as Delphi's does,
// which is undefined (the Language Reference's section 15, point 3).
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// The place of a variable declared absolute over a variable, a parameter or a typed constant (VariableSymbol.Overlays):
    /// that one's place where it is of the variable's HNIR type, else the variable's type where that place's address points.
    /// </summary>
    Expr Overlay(VariableSymbol variable, Symbol overlaid, SyntaxNode at)
    {
        var type = SlotType(variable, variable.Type, at);
        // An untyped or an open array parameter: what it is given, where the address it holds points.
        if (overlaid is ParameterSymbol given && (given.Type is null || IsOpenArray(given.Type)))
            return given.Container == current.Routine && current.TryGetName(given, out var name)
                ? new Deref(new H.Convert(new ParamRef(name), new PointerType(type))) { Span = SpanOf(at) }
                : Refused(at, "a nested routine's use of its outer routine's parameters");
        var (place, placeType) = overlaid switch
        {
            VariableSymbol other => (Variable(other, at), SlotType(other, other.Type, at)),
            ParameterSymbol parameter => (ParameterRef(parameter, at), Lower(parameter.Type, at)),
            ConstantSymbol constant => (TypedConstantRef(constant, at), SlotType(constant, constant.Type, at)),
            _ => (Refused(at, "this absolute variable"), type),
        };
        if (placeType.Equals(type)) return place;
        return new Deref(new H.Convert(new H.AddressOf(place), new PointerType(type))) { Span = SpanOf(at) };
    }

    /// <summary>
    /// What holds a variable's storage: for one declared absolute, the variable, parameter or typed constant it overlays, through
    /// the absolute ones it overlays in turn; any other symbol itself. A routine's frame captures that one for an absolute variable
    /// (Lowerer.Closures.cs), and the order of operands reads it (Lowerer.Order.cs).
    /// </summary>
    static Symbol? Storage(Symbol? symbol)
    {
        while (symbol is VariableSymbol { Overlays: { } overlaid }) symbol = overlaid;
        return symbol;
    }
}
