// An inline constant whose value is no constant expression (const L: TR = Default(TR);, const S = IntToStr(N);, const P = Q;
// among statements), as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: What dcc64 Compiles of a Custom Managed Record's
// Declarations, Compiled", its probes): a local of its routine, as an inline variable of its type given its value where it is
// declared is (var L: TR := Default(TR);), a managed record initialized there, given its value and finalized when its block
// ends (Lowerer.Statements.cs' LowerStatements), a counted value released then (KeepInlineVariable), one an anonymous method
// names held in its frame (Lowerer.Closures.cs), and read where it is named; the binder lets nothing write it (E2064). An inline
// constant of a constant expression's value stays a constant, and one of a record's or an array's constant ((A: 1; B: 2)) is
// refused (NP0001), as before.
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The local of each inline constant whose value is no constant expression, by its statement (InlineConstantLocal).</summary>
    readonly Dictionary<InlineConstStatementSyntax, VariableSymbol> inlineConstantLocals = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// The local variable an inline constant whose value is no constant expression is, made once for its statement: of its
    /// type, its routine's (none for a program's block or a unit's section, as an inline variable's there), in an instance's
    /// body the instance's copy (Specialize). Null for any other symbol: a constant of a constant expression's value, of a
    /// type's name, or of a record's or an array's constant.
    /// </summary>
    VariableSymbol? InlineConstantLocal(Symbol? symbol)
    {
        if (symbol is not ConstantSymbol { Declaration: InlineConstStatementSyntax declaration }
            || compilation.GetSymbol(declaration) is not ConstantSymbol { Type: { } type } constant || compilation.GetConstantValue(declaration.Value) is not null
            || declaration.Value is RecordConstantSyntax || compilation.GetType(declaration.Value) is null)
            return null;
        if (!inlineConstantLocals.TryGetValue(declaration, out var local))
        {
            local = new VariableSymbol(constant.Name, VariableKind.Local, declaration) { Container = constant.Container, Type = type, IsInline = true };
            inlineConstantLocals[declaration] = local;
        }
        return Specialize(local) as VariableSymbol;
    }
}
