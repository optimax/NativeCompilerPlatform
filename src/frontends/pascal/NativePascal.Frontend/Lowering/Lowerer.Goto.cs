// goto and labels (TO-DO-PAS "Native Pascal: goto and Labels"): a label's statement is HNIR's label followed by the statement, and goto HNIR's
// goto, which leaves the blocks it is in, running the finally blocks it leaves, and never enters one. So a goto reaches a
// label whose statement is lowered into a block around the goto: one of the statement lists around it (a compound
// statement's are lowered into the block around it), up to the nearest statement that makes a block of its own (an if,
// a loop, a case's branch, a with statement, a try statement's part) or the routine's body. A goto into such a statement,
// which would skip its start (a loop's bounds, a with statement's object), and a goto to another routine's label are
// refused; one into or out of a try statement, a for-in statement whose enumerator is freed or finalized, or a block after
// an inline variable that needs finalization is the binder's E2127, as dcc64 37.0's (Binder.Bodies.cs' FramesAround).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>A label's name in HNIR, unique in its routine's function as the label is in its routine.</summary>
    static string LabelName(LabelSymbol label) => "label$" + label.Name.ToLowerInvariant();

    void LowerGoto(GotoStatementSyntax gotoStatement, ImmutableArray<Stmt>.Builder into)
    {
        if (compilation.GetSymbol(gotoStatement) is not LabelSymbol label || compilation.GetLabelStatement(label) is not { } target)
        {
            Refuse(gotoStatement, "a goto to a label set at no statement");
            return;
        }
        if (!Reaches(gotoStatement, target))
        {
            Refuse(gotoStatement, "a goto into a statement around its label (an if, a loop, a case's branch, a with statement) or out of its routine");
            return;
        }
        into.Add(new Goto(LabelName(label)) { Span = SpanOf(gotoStatement) });
    }

    /// <summary>
    /// Whether a goto is in the block its label's statement is lowered into: the nearest statement around the label that
    /// is neither a compound nor a labeled statement holds the goto, with no routine or anonymous method between them.
    /// </summary>
    static bool Reaches(GotoStatementSyntax gotoStatement, LabeledStatementSyntax target)
    {
        var owner = target.Parent;
        while (owner is CompoundStatementSyntax or LabeledStatementSyntax) owner = owner.Parent;
        for (var node = gotoStatement.Parent; node is not null; node = node.Parent)
        {
            if (node == owner) return true;
            if (node is RoutineDeclarationSyntax or AnonymousMethodExpressionSyntax) return false;
        }
        return false;
    }
}
