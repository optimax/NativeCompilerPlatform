// Statements (6.8) as one list with labels and jumps. HNIR's locals are the function's, as C's jumps into a block need.
using NativeC.Caesar.Syntax;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    sealed class Switch(CType type)
    {
        public readonly CType Type = type;
        public readonly List<(long Value, string Label)> Cases = new();
        public string? Default;
    }

    sealed class NamedLabel(string label)
    {
        public readonly string Label = label;
        public bool IsDefined;
        public SyntaxToken? Used;
    }

    // Where break and continue go, and the innermost switch, whose labels are read.
    string? breakTo, continueTo;
    Switch? switching;
    readonly Dictionary<string, NamedLabel> namedLabels = new(StringComparer.Ordinal);

    void LowerBlock(BlockSyntax block, bool ownScope = true)
    {
        if (ownScope) PushScope();
        for (int i = 0; i < block.Items.Count; i++)
            if (block.Items[i] is StatementSyntax statement) Lower(statement);
            else Declare(block.Items[i]);
        if (ownScope) PopScope();
    }

    void Lower(StatementSyntax syntax)
    {
        switch (syntax)
        {
            case BlockSyntax b: LowerBlock(b); break;
            case ExpressionStatementSyntax e: if (e.Expression is not null) Discarded(e.Expression); break;
            case IfStatementSyntax i: LowerIf(i); break;
            case WhileStatementSyntax w:
            {
                string top = NewLabel(), end = NewLabel();
                Mark(top);
                JumpWhere(w.Condition, holds: false, end);
                Loop(w.Body, end, top);
                Jump(top);
                Mark(end);
                break;
            }
            case DoStatementSyntax d:
            {
                string top = NewLabel(), again = NewLabel(), end = NewLabel();
                Mark(top);
                Loop(d.Body, end, again);
                Mark(again);
                JumpWhere(d.Condition, holds: true, top);
                Mark(end);
                break;
            }
            case ForStatementSyntax f:
            {
                string top = NewLabel(), again = NewLabel(), end = NewLabel();
                PushScope();
                if (f.Initialization is StatementSyntax first) Lower(first);
                else Declare(f.Initialization);
                Mark(top);
                if (f.Condition is not null) JumpWhere(f.Condition, holds: false, end);
                Loop(f.Body, end, again);
                Mark(again);
                if (f.Step is not null) Discarded(f.Step);
                Jump(top);
                Mark(end);
                PopScope();
                break;
            }
            case SwitchStatementSyntax s: LowerSwitch(s); break;
            case CaseStatementSyntax c:
            {
                var value = IntegerConstant(c.Value, "a case's value");
                if (switching is null) Error(DiagnosticIds.BadStatement, "'case' outside a switch", c);
                else if (value is { } known)
                {
                    long fitted = Constants.Fit(known, switching.Type, layout);
                    bool twice = false;
                    for (int i = 0; i < switching.Cases.Count; i++) twice |= switching.Cases[i].Value == fitted;
                    if (twice) Error(DiagnosticIds.BadStatement, $"the case {fitted} is there twice", c);
                    var label = NewLabel();
                    switching.Cases.Add((fitted, label));
                    Mark(label);
                }
                Lower(c.Statement);
                break;
            }
            case DefaultStatementSyntax d:
                if (switching is null) Error(DiagnosticIds.BadStatement, "'default' outside a switch", d);
                else if (switching.Default is not null) Error(DiagnosticIds.BadStatement, "a switch has one 'default'", d);
                else
                {
                    var label = NewLabel();
                    switching.Default = label;
                    Mark(label);
                }
                Lower(d.Statement);
                break;
            case LabeledStatementSyntax l:
                var named = Labeled(l.Identifier);
                if (named.IsDefined) Error(DiagnosticIds.Redefined, $"the label '{l.Identifier.ValueText}' is there twice", l);
                named.IsDefined = true;
                Mark(named.Label);
                Lower(l.Statement);
                break;
            case GotoStatementSyntax g:
                var target = Labeled(g.Identifier);
                target.Used ??= g.Identifier;
                Jump(target.Label, g);
                break;
            case JumpStatementSyntax j:
                bool isBreak = j.Keyword.Kind == SyntaxKind.BreakKeyword;
                if ((isBreak ? breakTo : continueTo) is { } to) Jump(to, j);
                else Error(DiagnosticIds.BadStatement, isBreak ? "'break' outside a loop or a switch" : "'continue' outside a loop", j);
                break;
            case ReturnStatementSyntax r: LowerReturn(r); break;
        }
    }

    // An expression for what it does alone; a volatile place is read even so.
    void Discarded(ExpressionSyntax expression)
    {
        var operand = Expression(expression, used: false);
        if (operand.IsPlace && (operand.Type.Qualifiers & Qualifiers.Volatile) != 0) Rvalue(operand, expression);
    }

    NamedLabel Labeled(SyntaxToken name)
    {
        if (!namedLabels.TryGetValue(name.ValueText, out var label)) namedLabels[name.ValueText] = label = new NamedLabel(name.ValueText + "." + ++labels);
        return label;
    }

    void Loop(StatementSyntax body, string end, string again)
    {
        var (outerBreak, outerContinue) = (breakTo, continueTo);
        (breakTo, continueTo) = (end, again);
        Lower(body);
        (breakTo, continueTo) = (outerBreak, outerContinue);
    }

    // Jumps where a condition holds, or where it does not; one known as the program is compiled jumps always or never.
    void JumpWhere(ExpressionSyntax condition, bool holds, string label)
    {
        var truth = Truth(Expression(condition), condition);
        if (truth is Const { Value: bool known }) { if (known == holds) Jump(label, condition); }
        else if (holds) JumpIf(truth, label, condition);
        else JumpUnless(truth, label, condition);
    }

    void LowerIf(IfStatementSyntax syntax)
    {
        string otherwise = NewLabel();
        // An else if goes on in the same list, as deep as the chain is long only in the source.
        JumpWhere(syntax.Condition, holds: false, otherwise);
        Lower(syntax.Then);
        if (syntax.Else is null) { Mark(otherwise); return; }
        string end = NewLabel();
        Jump(end);
        Mark(otherwise);
        Lower(syntax.Else);
        Mark(end);
    }

    void LowerSwitch(SwitchStatementSyntax syntax)
    {
        var value = Rvalue(Expression(syntax.Value), syntax.Value);
        if (!IsWrong(value) && !value.Type.IsInteger) { Error(DiagnosticIds.BadStatement, $"a switch is of an integer, not '{value.Type}'", syntax.Value); value = Wrong; }
        if (IsWrong(value)) value = Number(0, CType.Int);
        value = Promoted(value, syntax.Value);
        var (outer, outerBreak, live) = (switching, breakTo, reachable);
        var own = switching = new Switch(value.Type);
        string end = NewLabel();
        breakTo = end;
        var kept = Kept(value.Node!, layout.Scalar(value.Type));
        // The body is lowered first, for its cases; what is before the first of them never runs.
        reachable = false;
        bool falls = false;
        var body = Apart(() => { Lower(syntax.Body); falls = reachable; }, out _);
        (switching, breakTo, reachable) = (outer, outerBreak, live);
        var cases = own.Cases;
        cases.Sort((a, b) => value.Type.IsUnsigned ? ((ulong)a.Value).CompareTo((ulong)b.Value) : a.Value.CompareTo(b.Value));
        Expr Constant(long number) => Constants.Node(NativeC.Frontend.Constant.Of(number), value.Type, layout);
        // Halves until few are left, which are tested one by one.
        void Choose(int from, int to)
        {
            if (to - from <= 4)
            {
                for (int i = from; i < to; i++) JumpIf(new Binary(BinaryOp.Eq, kept, Constant(cases[i].Value)), cases[i].Label, syntax);
                Jump(own.Default ?? end, syntax);
                return;
            }
            int middle = (from + to) / 2;
            string upper = NewLabel();
            JumpUnless(new Binary(BinaryOp.Lt, kept, Constant(cases[middle].Value)), upper, syntax);
            Choose(from, middle);
            if (live) Mark(upper);
            Choose(middle, to);
        }
        Choose(0, cases.Count);
        code.AddRange(body);
        reachable = falls;
        Mark(end);
    }

    void LowerReturn(ReturnStatementSyntax syntax)
    {
        var returns = function!.Type.Element!;
        if (syntax.Value is null)
        {
            if (returns.Kind != CKind.Void) Error(DiagnosticIds.BadStatement, $"'{function.Name}' returns '{returns}': a value is missing", syntax);
            Emit(new Return(null), syntax);
        }
        else if (returns.Kind == CKind.Void)
        {
            var value = Expression(syntax.Value, used: false);
            if (!IsWrong(value) && value.Type.Kind != CKind.Void) Error(DiagnosticIds.BadStatement, $"'{function.Name}' returns no value", syntax);
            Emit(new Return(null), syntax);
        }
        else
        {
            var value = Assigned(Expression(syntax.Value), returns, syntax.Value, "the returned value");
            if (!IsWrong(value)) Emit(new Return(value.Node), syntax);
        }
        reachable = false;
    }
}
