// for loops and case statements (TO-DO-PAS "Native Pascal: The First Programs").
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// for V := A to B do S: A and B evaluated once, in that order; nothing where A is past B; else V := A, and a loop of S,
    /// the label Continue goes to, an end where V is B, and V stepped (to its successor, or with downto its predecessor).
    /// </summary>
    void LowerFor(ForStatementSyntax forStatement, ImmutableArray<Stmt>.Builder into)
    {
        var counterSymbol = SymbolAt(forStatement);
        var (counter, counterType) = counterSymbol switch
        {
            VariableSymbol variable => (Variable(variable, forStatement), variable.Type),
            ParameterSymbol parameter => (ParameterRef(parameter, forStatement), parameter.Type),
            _ => (Refused(forStatement, "this for loop's variable"), null),
        };
        if (counterType is null) return;
        var type = Lower(counterType, forStatement);
        // A Boolean counter goes through its ordinal, a byte, and steps by not (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps").
        bool boolean = type == HType.Bool;
        var ordinal = boolean ? HType.U8 : type;
        var first = Temporary("first", ordinal);
        var last = Temporary("last", ordinal);
        // The bounds converted to the variable's type as an assignment converts them, range-checked under {$R+}, an integer
        // constant beyond its type too, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: W1012 for an Integer Constant
        // Assigned Beyond Its Type").
        into.Add(new Assign(new LocalRef(first), Coerce(LowerAssigned(forStatement.Start, counterType), type, ordinal, forStatement.Start)) { Span = SpanOf(forStatement.Start) });
        into.Add(new Assign(new LocalRef(last), Coerce(LowerAssigned(forStatement.Finish, counterType), type, ordinal, forStatement.Finish)) { Span = SpanOf(forStatement.Finish) });
        bool down = forStatement.Direction.Text.Equals("downto", StringComparison.OrdinalIgnoreCase);
        var label = current.NewLabel("continue");
        EnterLoop(label);
        var body = ImmutableArray.CreateBuilder<Stmt>();
        body.Add(new Assign(counter, Coerce(new LocalRef(first), ordinal, type, forStatement)));
        var loop = ImmutableArray.CreateBuilder<Stmt>();
        InScope(forStatement.Statement, lowered => LowerStatement(forStatement.Statement, lowered), loop);
        var broken = LeaveLoop();
        loop.Add(new H.Label(label));
        loop.Add(new If(new Binary(BinaryOp.Eq, Coerce(counter, type, ordinal, forStatement), new LocalRef(last)), H.Block.Of(new Break()), null));
        loop.Add(new Assign(counter, boolean ? new H.Unary(UnaryOp.Not, counter) : Step(counter, type, down ? -1 : 1)));
        body.Add(new While(new Const(true, HType.Bool), new H.Block(loop.ToImmutable())));
        if (broken is not null) body.Add(new H.Label(broken));
        var enters = new Binary(down ? BinaryOp.Ge : BinaryOp.Le, new LocalRef(first), new LocalRef(last));
        into.Add(new If(enters, new H.Block(body.ToImmutable()), null) { Span = SpanOf(forStatement) });
    }

    /// <summary>A loop's body begun: the label its Continue goes to (null for HNIR's Continue), and the case statements around it counted (LoopBreaks).</summary>
    void EnterLoop(string? continueLabel)
    {
        current.ContinueLabels.Add(continueLabel);
        current.LoopBreaks.Add((current.Cases, null));
    }

    /// <summary>A loop's body ended: the label after the loop that Break goes to from a case statement in it, where one does, which the loop's lowering puts right after its HNIR loop.</summary>
    string? LeaveLoop()
    {
        current.ContinueLabels.RemoveAt(current.ContinueLabels.Count - 1);
        var label = current.LoopBreaks[^1].Label;
        current.LoopBreaks.RemoveAt(current.LoopBreaks.Count - 1);
        return label;
    }

    /// <summary>
    /// Break: HNIR's, which leaves the innermost loop, but inside a case statement in that loop, whose breakable block HNIR's Break
    /// would leave (LowerCase), a goto to the label right after the loop (LeaveLoop).
    /// </summary>
    Stmt BreakOut(H.SourceSpan? span)
    {
        int innermost = current.LoopBreaks.Count - 1;
        if (innermost < 0 || current.Cases <= current.LoopBreaks[innermost].Cases) return new Break { Span = span };
        var (cases, label) = current.LoopBreaks[innermost];
        label ??= current.NewLabel("break");
        current.LoopBreaks[innermost] = (cases, label);
        return new Goto(label) { Span = span };
    }

    /// <summary>An ordinal value (an integer, a character, an enumeration's) plus a count, in its own type.</summary>
    Expr Step(Expr value, HType type, long count)
    {
        if (Sized(type) == HType.I64) return new Binary(BinaryOp.Add, value, new Const(count, type));
        if (Sized(type) == HType.U64) return new Binary(BinaryOp.Add, value, new Const(unchecked((ulong)count), type));
        return new H.Convert(new Binary(BinaryOp.Add, new H.Convert(value, HType.I64), new Const(count, HType.I64)), type);
    }

    /// <summary>
    /// case X of …: the selector kept in a local, each item an if on its labels (values and ranges), else the else part. An
    /// 8-byte integer selector is cut to an Integer, its labels cut so by the binder, and a Variant converted to an Integer
    /// as one assigned to an Integer is, as dcc64 37.0 compares them (PascalCompilation.CaseSelectorType; TO-DO-PAS "Native
    /// Pascal: A Variant Case Selector").
    /// </summary>
    void LowerCase(CaseStatementSyntax caseStatement, ImmutableArray<Stmt>.Builder into)
    {
        var selectorType = TypeOf(caseStatement.Selector);
        var compared = selectorType is null ? null : compilation.CaseSelectorType(selectorType);
        // A byte string or a short string is compared with the labels as its characters.
        bool narrow = IsNarrowString(selectorType);
        bool variant = selectorType is not null && TypeRelations.Root(selectorType).TypeKind == TypeKind.Variant;
        var type = narrow ? HType.String : Lower(compared, caseStatement.Selector);
        var selector = Temporary("case", type);
        var value = narrow ? AsString(caseStatement.Selector) : variant ? LowerTo(caseStatement.Selector, compared) : LowerExpression(caseStatement.Selector);
        if (compared != selectorType && !variant) value = new H.Convert(value, type);
        // A switch to the platform (Documents/architecture/strings-and-lifetime-v1-draft.md, sections 9.3 and 9.7): a breakable
        // block whose first statement assigns the selector to its local, so that the temporaries of the selector's calls whose
        // results the platform gives are the whole statement's, ended after it, as dcc64 37.0 ends a case selector's.
        var block = ImmutableArray.CreateBuilder<Stmt>();
        block.Add(new Assign(new LocalRef(selector), value) { Span = SpanOf(caseStatement.Selector) });
        current.Cases++;
        H.Block? otherwise = null;
        if (caseStatement.ElseKeyword is not null)
        {
            // A block of its own, which releases the inline variables and discarded results it keeps when it ends, as dcc64
            // 37.0 does (Lowerer.DiscardedResults.cs).
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            InScope(caseStatement, lowered => LowerStatements(caseStatement.ElseStatements, 0, lowered), statements);
            otherwise = new H.Block(statements.ToImmutable());
        }
        for (int i = caseStatement.Items.Count - 1; i >= 0; i--)
        {
            var item = caseStatement.Items[i];
            Expr? test = null;
            foreach (var label in item.Labels)
            {
                // A string's labels compare it as = and the ordering operators do (Lowerer.Strings.cs).
                Expr matches = type is StringType
                    ? label is RangeExpressionSyntax textRange
                        ? new Binary(BinaryOp.LogicalAnd, CompareStrings(BinaryOp.Ge, new LocalRef(selector), AsString(textRange.Low)),
                            CompareStrings(BinaryOp.Le, new LocalRef(selector), AsString(textRange.High)))
                        : CompareStrings(BinaryOp.Eq, new LocalRef(selector), AsString(label))
                    : label is RangeExpressionSyntax range
                    ? new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ge, new LocalRef(selector), LabelValue(range.Low, type)),
                        new Binary(BinaryOp.Le, new LocalRef(selector), LabelValue(range.High, type)))
                    // A Boolean typecast's label by the low byte of the ordinal dcc64 37.0 keeps, Boolean(5) neither False nor True,
                    // Boolean(256) False (TO-DO-PAS "Native Pascal: A Boolean Typecast of a Constant Keeping Its Value, as dcc64").
                    : type == HType.Bool && compilation.GetBooleanLabel(label) is { } kept
                    ? (kept % 256) is var low && low > 1 ? new Const(false, HType.Bool) : new Binary(BinaryOp.Eq, new LocalRef(selector), new Const(low == 1, HType.Bool))
                    : new Binary(BinaryOp.Eq, new LocalRef(selector), LabelValue(label, type));
                test = test is null ? matches : new Binary(BinaryOp.LogicalOr, test, matches);
            }
            otherwise = H.Block.Of(new If(test ?? new Const(false, HType.Bool), BlockOf(item.Statement), otherwise) { Span = SpanOf(item) });
        }
        current.Cases--;
        if (otherwise is not null) block.AddRange(otherwise.Statements);
        into.Add(new BreakableBlock(new H.Block(block.ToImmutable())) { Span = SpanOf(caseStatement) });
    }

    Expr LabelValue(ExpressionSyntax label, HType type) =>
        compilation.GetConstantValue(label) is { } value ? ConstantValue(value, type, label) : Refused(label, "a case label that is not a constant");
}
