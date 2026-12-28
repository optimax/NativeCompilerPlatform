// The binder's statements and expressions (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): each name bound to its
// symbol by Delphi's lookup rules, or E2003. An expression's type is known here only as far as names make it known (a
// variable's declared type, a function's result, a field of a record, an element of an array, a typecast, a constructor's
// class): enough to find the members of X.Y and the scopes of with statements. Where an expression's type is not known
// (an operator's result, a type parameter's), the members after it are not checked, and a with statement over it hides
// nothing it could declare: the binder reports nothing it is not sure of. Types, conversions and overloads of every
// expression come with TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions".
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>What an expression is as far as the binder knows: a symbol, a value of a type, a type, or a unit.</summary>
internal readonly record struct ExpressionInfo(Symbol? Symbol, TypeSymbol? Type, bool IsType, UnitSymbol? Unit)
{
    /// <summary>A constant expression's value, as <see cref="ConstantSymbol.Value"/> holds it; null for any other expression.</summary>
    public object? Value { get; init; }
    public bool IsConstant => Value is not null;
    /// <summary>The routines a routine's name names, its overloads: those a call chooses among.</summary>
    public IReadOnlyList<RoutineSymbol>? Candidates { get; init; }
    /// <summary>An expression with an error reported in it, or one the binder cannot know (a name in a with statement over an unknown type): nothing more is reported on it.</summary>
    public bool IsError => Type?.TypeKind == TypeKind.Error;
    /// <summary>A dynamic array type's Create (TIntegers.Create), which a call gives an array of its arguments.</summary>
    public bool IsArrayCreate { get; init; }
    /// <summary>A procedure's call (Q(), F.M(1), PV() of a procedural value of a procedure), which is no value (Binder.ProcedureValueOf).</summary>
    public bool IsProcedureCall { get; init; }
    /// <summary>
    /// An Integer that dcc64 37.0 takes as unsigned, an operation's of unsigned operands (W + 1, B shl 2, not (W + 1),
    /// Sqr(W + 1)), which a Cardinal or a UInt64 beside it keeps (Binder.Operators.cs, IntegerOperandOf).
    /// </summary>
    public bool TakenUnsigned { get; init; }
    /// <summary>The routines a routine's name in parentheses names ((Q), (O.M)), which the parentheses call, as dcc64 37.0 reads them after @ (Binder.ParenthesizedRoutineError).</summary>
    public IReadOnlyList<RoutineSymbol>? ParenthesizedRoutines { get; init; }
    /// <summary>
    /// The result of a function's procedural value that its context calls (Binder.Called), which dcc64 37.0 does not call
    /// again where it is of a procedural type itself (FPr of a function: TProc0; Binder.ProceduralValueSignature).
    /// </summary>
    public bool IsCallResult { get; init; }
    /// <summary>
    /// A name reported undeclared, its call or it in parentheses, given to a System routine, which dcc64 37.0 checks as an
    /// Integer's variable, in parentheses as an Integer's value (Binder.Intrinsics.cs' UndeclaredTaken).
    /// </summary>
    public bool IsUndeclaredTaken { get; init; }

    public static ExpressionInfo Unknown => default;
    public static ExpressionInfo OfValue(TypeSymbol? type) => new(null, type, false, null);
    public static ExpressionInfo Constant(object value, TypeSymbol type) => new(null, type, false, null) { Value = value };
}

internal sealed partial class Binder
{
    // ----- Statements -----

    void BindStatements(IReadOnlyList<StatementSyntax> statements, Scope scope)
    {
        for (int i = 0; i < statements.Count; i++)
        {
            // A statement read from the token after a := after an assignment's value (ReportSecondAssignment), bound only where
            // it is an assignment, as dcc64 37.0 binds it; a literal the parser skipped nothing after so E2014 at the token after
            // it, its reading there, two errors toward the limit (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket in
            // Its Last Places, as dcc64", its probes: I := if B then I else J := 2 and its semicolon on the next line E2014 there;
            // J := J := 2; in each of 60 lines, E2226 on the 25th; Take2(1, J := 'x'); none, the routine's rest skipped).
            if (i > 0 && SecondAssignment(statements[i - 1]) is not null && statements[i] is not AssignmentStatementSyntax)
            {
                if (statements[i] is ExpressionStatementSyntax { Expression: LiteralExpressionSyntax literal } && NextToken(statements[i]) is { } next
                    && next.Position == PositionAfter(literal))
                {
                    string typeName = ValueTypeName(literal, BindLiteral(literal), statement: true);
                    Reading(At(next), () => Report(next, (s, t) =>
                    {
                        moreErrors[(s, t.Start, "E2014")] = 1;
                        return BindingErrors.StatementExpected(s, t, typeName);
                    }));
                }
                continue;
            }
            // A value read as a statement after the word a call's arguments ended at, which the parser skipped (WriteLn(1 then
            // J;), is E2014 at the token after it as any is, counted where the rule for errors close together leaves it out
            // after the E2066 (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What Else a System Routine's
            // Extra Argument Leaves, as dcc64", its probes: WriteLn(1 then J; in each of many routines, E2226 in the 33rd).
            BindStatement(statements[i], scope);
            // A statement dcc64 37.0 reads as a System routine's argument (StatementTakenAsArgument): its E2008 at the token after
            // it, its reading there once it has read the statement.
            if (i > 0 && StatementTakenAsArgument(statements[i - 1], statements[i]) && NextToken(statements[i]) is { } after)
                Reading(At(after), () => Report(after, BindingErrors.IncompatibleTypesPlain));
        }
    }

    /// <summary>
    /// Whether a statement that starts with a word is one dcc64 37.0 reads as the next argument of the System routine's call
    /// before it, after a semicolon taken as the call's comma (Parser.ParseArgumentList: the call's last argument missing, its
    /// parenthesis missing; Binder.Cuts.cs' SeparatorsTaken), and checks as one once it has read it (SetLength(S; then while J
    /// = 1 do J := 2;: E2008 after it; TO-DO-PAS "Native Pascal: Item 38's Older Cases and the Arguments Checked Before E2035,
    /// as dcc64", its probes).
    /// </summary>
    bool StatementTakenAsArgument(StatementSyntax before, StatementSyntax statement)
    {
        var call = before switch
        {
            ExpressionStatementSyntax expression => expression.Expression,
            AssignmentStatementSyntax assignment => assignment.Value,
            _ => null,
        };
        return call is InvocationExpressionSyntax { Arguments: { CloseParen.IsMissing: true, Arguments: { Count: > 1 } arguments } } invocation
            && arguments[^1].Expression is IdentifierNameSyntax { Identifier.IsMissing: true }
            && SeparatorsTaken(invocation) is [.., var (last, _)] && last == arguments.Count - 2
            && statement.FirstToken() is { IsMissing: false } first && first.Kind is not (SyntaxKind.IfKeyword or SyntaxKind.InheritedKeyword)
            && SyntaxFacts.IsReservedWord(first.Kind);
    }

    /// <summary>
    /// A := after an assignment's value, which the parser skipped, the next statement read from the token after it
    /// (Parser.ParseStatement): dcc64 37.0 reads the assignment as the left side of another, E2064 at the :=, then E2015 at
    /// the token after it, after the assignment's own errors, and binds the statement read from there only where it is an
    /// assignment (BindStatements), as its probes show (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List
    /// After an Error, as dcc64": J := J :=   'x' E2064 and E2015, S := J :=   'x' E2010 first, J := J + 1 :=   Missing no
    /// E2003, J := J := J :=   'x' E2064, then J := 'x' E2010; J := if J = 1 then 2; read on to a later J := 'b' as its else's
    /// value). A := after a repeat's condition, the last statement's too, alike: the condition the left side, E2064 at the :=
    /// (where the condition's E2012 came before it there, left out), E2015 at the token after it (TO-DO-PAS "Native Pascal:
    /// Statement Words Read as Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as dcc64", its probes:
    /// until B :=   True; then I := 'c'; E2064, E2015, and I := 'c' bound).
    /// </summary>
    void ReportSecondAssignment(StatementSyntax statement)
    {
        if (SecondAssignment(statement) is not var (colonEquals, next)) return;
        var source = colonEquals.Source;
        int at = colonEquals.Position;
        if (statement is AssignmentStatementSyntax { Value: var value } && value.LastToken() is { IsMissing: false } || TrailingRepeat(statement) is not null)
            Reading(new ReadingPosition(source, at), () => Report(BindingErrors.LeftSideCannotBeAssigned(source, new TextSpan(at, 2))));
        Reading(At(next), () => Report(next, BindingErrors.OperatorNotApplicable));
    }

    /// <summary>
    /// The := right after an assignment's value that the parser skipped (Parser.ParseStatement), and the token after it, where
    /// the next statement starts; null where none is, and after a value whose last token is missing (S := Copy(S; then J :=
    /// 'c';, "')' expected" at that :=). But where an ordinary call's arguments end at it, its parenthesis missing, an error
    /// forced there as ParseOptions.CallEndsStatement (Binder.Cuts.cs' ForceCallClose), the statement's call (Take2(1, J :=
    /// 'x')) or an assignment's value's (J := Two(1, J := 'x')): dcc64 37.0's E2015 at the token after it, its call's errors
    /// at the := (E2035, "')' expected") before, and the statement read from there bound only where it is an assignment
    /// (Take1(1 := J := 'x' its E2010), as its probes show (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List
    /// After an Error, Further, as dcc64").
    /// </summary>
    (SyntaxTrivia ColonEquals, SyntaxToken Next)? SecondAssignment(StatementSyntax statement)
    {
        bool afterCondition = TrailingRepeat(statement) is not null;
        if (statement is not (AssignmentStatementSyntax or ExpressionStatementSyntax) && !afterCondition || statement.Source is not { } source) return null;
        int at = PositionAfter(statement);
        bool endedCall = compilation.ForcedExpectation(source, at) == ParseOptions.CallEndsStatement;
        if (!endedCall && !afterCondition && (statement is not AssignmentStatementSyntax assignment || assignment.Value.LastToken() is not { IsMissing: false }))
            return null;
        if (at + 1 >= source.Length || source.Text[at] != ':' || source.Text[at + 1] != '=' || TokensAfter(statement, 1) is not [var next])
            return null;
        foreach (var trivia in next.LeadingTrivia)
            if (trivia.Kind == SyntaxKind.SkippedTokensTrivia)
                return trivia.Text == ":=" && trivia.Position == at && trivia.Source == source ? (trivia, next) : null;
        return null;
    }

    /// <summary>The repeat a statement ends with, its condition's last token in the source (ReportSecondAssignment): the statement itself, an if's, a loop's, a with's or a labeled statement's last.</summary>
    static RepeatStatementSyntax? TrailingRepeat(StatementSyntax? statement) => statement switch
    {
        RepeatStatementSyntax repeat => repeat.Condition.LastToken() is { IsMissing: false } ? repeat : null,
        IfStatementSyntax ifStatement => TrailingRepeat(ifStatement.ElseStatement ?? ifStatement.Statement),
        WhileStatementSyntax whileStatement => TrailingRepeat(whileStatement.Statement),
        ForStatementSyntax forStatement => TrailingRepeat(forStatement.Statement),
        ForInStatementSyntax forIn => TrailingRepeat(forIn.Statement),
        WithStatementSyntax with => TrailingRepeat(with.Statement),
        LabeledStatementSyntax labeled => TrailingRepeat(labeled.Statement),
        _ => null,
    };

    /// <summary>
    /// A statement, its errors through dcc64's flood control (Binder.cs, Flood); a compound statement's each its own. Its values
    /// are taken under the {$T} in force at the token after it (TypeRelations.TypedPointers, SettingsAfter).
    /// </summary>
    void BindStatement(StatementSyntax statement, Scope scope)
    {
        if (statement is CompoundStatementSyntax)
        {
            BindStatementItself(statement, scope);
            return;
        }
        UnderTypedPointers(SettingsAfter(statement), () => Flooded(new Flood(this), () =>
        {
            BindStatementItself(statement, scope);
            // What holds a forced comma's call checked at the name after it (Binder.Intrinsics.cs' EnclosingAtName): its
            // statement's binding has ended.
            if (checkedApart == statement) checkedApart = null;
        }));
    }

    /// <summary>An action that binds values under the {$T} of the settings given (TypeRelations.TypedPointers), the one before restored after it.</summary>
    static void UnderTypedPointers(CompilerSettings settings, Action action)
    {
        bool outer = TypeRelations.TypedPointers;
        TypeRelations.TypedPointers = settings.IsOn('T');
        try
        {
            action();
        }
        finally
        {
            TypeRelations.TypedPointers = outer;
        }
    }

    /// <summary>
    /// Whether a block whose begin is missing starts at initialization or finalization, which the parser skipped before the
    /// missing begin (Parser.ParseCompound): a routine's or a program's whose declarations end there ("'BEGIN' expected but
    /// 'INITIALIZATION' found", "Declaration expected but 'FINALIZATION' found"), whose statements dcc64 37.0 binds as the
    /// block's (TO-DO-PAS "Native Pascal: A Unit's Routine Whose Block Begins at initialization, and a Type's Name After a
    /// Forced Dot, as dcc64", its probes: J := 'e' E2010 there).
    /// </summary>
    static bool StartsAtSection(CompoundStatementSyntax compound)
    {
        foreach (var trivia in compound.BeginKeyword.LeadingTrivia)
            if (trivia.Kind == SyntaxKind.SkippedTokensTrivia
                && (trivia.Text.Equals("initialization", StringComparison.OrdinalIgnoreCase) || trivia.Text.Equals("finalization", StringComparison.OrdinalIgnoreCase)))
                return true;
        return false;
    }

    void BindStatementItself(StatementSyntax statement, Scope scope)
    {
        // A statement read as a System procedure's arguments, after its name without parentheses (Binder.Calls.cs' ReadAsArguments).
        if (readAsArguments.Contains(statement)) return;
        switch (statement)
        {
            // A block whose begin is missing (its declarations ended at a statement) dcc64 37.0 skips up to its first end,
            // binding none of it (TO-DO-PAS "Native Pascal: Binding Errors After a Syntax Error in the Same Routine"), but one
            // that starts at initialization or finalization it binds (StartsAtSection).
            case CompoundStatementSyntax compound:
                if (!compound.BeginKeyword.IsMissing || StartsAtSection(compound)) BindStatements(compound.Statements, new Scope(new SymbolTable(), scope));
                break;
            case AssignmentStatementSyntax assignment:
                BindAssignment(assignment, scope);
                ReportSecondAssignment(assignment);
                break;
            case ExpressionStatementSyntax expression:
                BindExpressionStatement(expression.Expression, scope);
                ReportSecondAssignment(expression);
                break;
            case LabeledStatementSyntax labeled:
                if (BindLabel(labeled.Label, scope) is { } set)
                {
                    compilation.SetLabelStatement(set, labeled);
                    CheckGotosAhead(set, labeled);
                }
                BindStatement(labeled.Statement, scope);
                break;
            // A cut in a statement's header (if Lost.Y then) is dcc64 37.0's E2029, forced there, after the header's own errors
            // (Binder.Cuts.cs' ForceHeaderCut), after a value of a type without members E2671 alone (ReportMemberlessHeader).
            case IfStatementSyntax ifStatement:
                if (!ReportMemberlessHeader(ifStatement.Condition, scope)) BindCondition(ifStatement.Condition, scope);
                ForceHeaderCut(ifStatement.Condition, "'THEN'", scope);
                BindStatement(ifStatement.Statement, scope);
                if (ifStatement.ElseStatement is not null) BindStatement(ifStatement.ElseStatement, scope);
                break;
            case CaseStatementSyntax caseStatement:
                ReportMemberlessHeader(caseStatement.Selector, scope);
                var selector = Called(caseStatement.Selector, BindExpression(caseStatement.Selector, scope));
                ForceHeaderCut(caseStatement.Selector, "'OF'", scope);
                // A procedure's call is no ordinal value (E2001), one without its arguments E2035, as dcc64 37.0 reports them (ProcedureValueOf).
                // The selector's errors where dcc64 37.0's reading has got to, the token after it (TO-DO-PAS "Native Pascal: An
                // Expression's Error on the Line of the Token After It").
                // A selector reported E2001 has its labels checked as an Integer's, as dcc64 37.0 checks them (TO-DO-PAS "Native
                // Pascal: A Case Statement With a String Selector": E2010 'Integer' and 'Char', W1012, E2030).
                bool ordinalRequired = false;
                if (ProcedureValueOf(caseStatement.Selector, selector) is not ProcedureValue.None and var procedure)
                {
                    var bound = selector;
                    Reading(caseStatement.Selector, () => Report(caseStatement.Selector, procedure == ProcedureValue.NotEnough ? NotEnoughError(caseStatement.Selector, bound) : BindingErrors.OrdinalTypeRequired));
                    ordinalRequired = procedure != ProcedureValue.NotEnough;
                    selector = Failed;
                }
                var selectorType = selector.IsError || selector.IsType || IsOpenType(selector.Type) ? null : selector.Type;
                // A case's selector is ordinal, a Variant, taken as an Integer (PascalCompilation.CaseSelectorType), or a string
                // (Native Pascal's extension, the dialect document section 3) whose labels are no ordinal constants: a string's
                // case with one is dcc64 37.0's E2001 (OrdinalCaseLabel).
                if (selectorType is not null && !IsOrdinalType(selectorType) && TypeRelations.Root(selectorType).TypeKind != TypeKind.Variant
                    && (!TypeRelations.IsTextual(selectorType) || caseStatement.Items.Any(item => item.Labels.Any(label => OrdinalCaseLabel(label, scope)))))
                {
                    Reading(caseStatement.Selector, () => Report(caseStatement.Selector, BindingErrors.OrdinalTypeRequired));
                    selectorType = null;
                    ordinalRequired = true;
                }
                // An 8-byte integer selector is compared as an Integer, named so in E2010 and its labels cut to it, as dcc64 37.0
                // takes it (PascalCompilation.CaseSelectorType); another is named as a value given to a type is (ValueTypeName:
                // C + 1 of a Cardinal 'Integer').
                var labelType = ordinalRequired ? Types.Integer : selectorType is null ? null : compilation.CaseSelectorType(selectorType);
                var selectorName = ordinalRequired ? "Integer" : selectorType is null ? null : labelType != selectorType ? "Integer" : ValueTypeName(caseStatement.Selector, selector);
                // The values its labels hold, of an ordinal selector, for E2030 (HoldCaseLabel).
                var held = labelType is not null && IsOrdinalType(labelType) ? new List<(decimal Low, decimal High, CaseItemSyntax? Item)>() : null;
                foreach (var item in caseStatement.Items)
                {
                    foreach (var label in item.Labels) BindCaseLabel(label, scope, labelType, held, selectorName);
                    BindStatement(item.Statement, scope);
                }
                BindStatements(caseStatement.ElseStatements, scope);
                break;
            case ForStatementSyntax forStatement:
            {
                // A variable that is no identifier alone (the parser's VariableExpression): a unit-qualified variable is
                // the variable (QualifiedLoopVariable), any other designator E1019 (BindDesignatorFor).
                Symbol? qualified = null;
                if (IsCutFor(forStatement))
                {
                    BindCutFor(forStatement, scope);
                    break;
                }
                if (forStatement.VariableExpression is { } designator)
                {
                    var designated = BindExpression(designator, scope);
                    ForceVariableCut(designator, scope);
                    qualified = QualifiedLoopVariable(designator, designated);
                    if (qualified is null)
                    {
                        BindDesignatorFor(forStatement, designated, scope);
                        break;
                    }
                }
                var loopUse = forStatement.VarKeyword is not null ? LoopVariableUse.Simple
                    : qualified is not null ? CheckLoopVariable(qualified, forStatement.ColonEquals, false, scope)
                    : CheckLoopVariable(forStatement.Variable, forStatement.ColonEquals, false, scope);
                int errorsBefore = errorsReported;
                var first = Called(forStatement.Start, BindExpression(forStatement.Start, scope));
                bool startCut = ForceHeaderCut(forStatement.Start, "'TO'", scope);
                var last = startCut && BoundIsStatement(forStatement) ? ExpressionInfo.Unknown
                    : ReportMemberlessHeader(forStatement.Finish, scope) ? ExpressionInfo.Unknown
                    : Called(forStatement.Finish, BindExpression(forStatement.Finish, scope));
                ForceHeaderCut(forStatement.Finish, "'DO'", scope);
                var loopScope = qualified is not null ? scope
                    : LoopVariable(forStatement.VarKeyword, forStatement.Variable, forStatement.Type, forStatement.Type is null ? first.Type : null, scope);
                // The variable is of an ordinal type (E2032) that its bounds convert to; one that is no simple local
                // (CheckLoopVariable) only takes its bounds as an assignment does, as dcc64 37.0 checks it, E2032 where
                // they are of its type and the variable warned of (W1019), whose loop dcc64 ends in its internal error.
                // The lowering finds the variable by the statement (TO-DO-PAS "Native Pascal: The First Programs").
                var counter = qualified ?? (loopScope.Lookup(forStatement.Variable.ValueText) is [{ } found, ..] ? found : null);
                if (counter is not null) compilation.Reference(forStatement, counter);
                if (counter is not null && TypeOf(counter) is { } counterType && !IsOpenType(counterType))
                {
                    if (!IsOrdinalType(counterType) && loopUse == LoopVariableUse.Simple) ReportNotOrdinal(forStatement);
                    else
                    {
                        int before = reportedCount;
                        // A bound of Length's call of an argument it refuses: E2010 naming 'Length', as assigned (TO-DO-PAS
                        // "Native Pascal: Length of an Argument in Error and Its Refused Call Elsewhere, as dcc64", its probes).
                        Reading(forStatement.Start, () => CheckValueFor(counterType, first, forStatement.Start, assigned: first.Type == lengthRefusedType));
                        Reading(forStatement.Finish, () => CheckValueFor(counterType, last, forStatement.Finish, assigned: last.Type == lengthRefusedType));
                        if (!IsOrdinalType(counterType) && loopUse == LoopVariableUse.Warned && reportedCount == before) ReportNotOrdinal(forStatement);
                    }
                }
                if (errorsReported == errorsBefore) HintZeroTimes(forStatement, first, last, counter is not null ? TypeOf(counter) : null);
                BindLoopBody(forStatement.Statement, counter, loopScope);
                if (startCut && BoundIsStatement(forStatement)) ReportDoAfterStatement(forStatement.Statement);
                break;
            }
            case ForInStatementSyntax forIn:
            {
                // for var M: string[3] in A do: dcc64 37.0 reads string as the variable's type, no ordinal one (E2032), and
                // the [3] in A after it as a for loop's start value, skipping from the do up to the to it wants: where the
                // block's end or a begin comes first, E2029 "Expression expected" there, the statements before it not read,
                // a begin's block the loop's statement (ForceError; the parser's ForceSkipToStop; TO-DO-PAS "Native Pascal:
                // string[N] in an Anonymous Method's Result, a Property's Index and a for-in Variable", its probes). Where a
                // word that starts a statement but no expression comes first (case, for, while, repeat, with, try, raise, goto,
                // inherited), dcc64 reads that word's statement in the last bound's place, and wants the do after it ("'DO'
                // expected" at the token after it; ReportDoAfterStatement), as after a cut in a for loop's first bound (an error
                // forced at the do with no expectation of the parser's, which skips to the word; TO-DO-PAS "Native Pascal: A
                // Property's Index Parameter of string[N] Read On as dcc64", its probes). Where the to or the downto it skips to
                // comes before any of those (for var M: string[3] in A do X := X to 3 do X := 4;), it reads the loop on from
                // there, the [3] in A a start value of the variable's type string (E2010 'string' and 'Boolean' at the to, the
                // last bound's after it), and where an if comes first, a conditional expression in the last bound's place, its
                // own errors reported and no bound's (the parser's ParseForInBoundRead, a for loop's statement whose for is
                // missing; TO-DO-PAS "Native Pascal: What dcc64 Reads After a Broken Property Index List", its probes).
                if (forIn is { VarKeyword: not null, Type: StringTypeSyntax { Length: not null } })
                {
                    Report(forIn.Variable, BindingErrors.ForVariableOrdinal);
                    if (forIn is { DoKeyword.IsMissing: true, Statement: ForStatementSyntax { ForKeyword.IsMissing: true } read })
                    {
                        var readScope = LoopVariable(forIn.VarKeyword, forIn.Variable, null, Types.String, scope);
                        bool toRead = !read.Direction.IsMissing;
                        if (toRead) Report(read.Direction, (s, t) => BindingErrors.IncompatibleTypes(s, t, "string", "Boolean"));
                        var last = Called(read.Finish, BindExpression(read.Finish, scope));
                        if (toRead) Reading(read.Finish, () => CheckValueFor(Types.String, last, read.Finish));
                        BindLoopBody(read.Statement, null, readScope);
                    }
                    else if (forIn.DoKeyword.IsMissing)
                    {
                        BindLoopBody(forIn.Statement, null, LoopVariable(forIn.VarKeyword, forIn.Variable, null, Types.String, scope));
                        if (forIn.Statement is not (CompoundStatementSyntax or EmptyStatementSyntax)) ReportDoAfterStatement(forIn.Statement);
                    }
                    else if (DirectionBeforeStop(forIn.DoKeyword)) compilation.ForceError(forIn.DoKeyword, ParseOptions.ForInToStart);
                    else if (SkipStop(forIn.DoKeyword) is { Kind: SyntaxKind.IfKeyword }) compilation.ForceError(forIn.DoKeyword, ParseOptions.ForInIfStart);
                    else if (SkipStop(forIn.DoKeyword) is { Kind: SyntaxKind.EndKeyword or SyntaxKind.BeginKeyword } stop
                        && !compilation.ForceError(forIn.DoKeyword, "Expression"))
                        Report(stop, (s, t) => AsterErrors.Expected(s, t, "Expression", DescribeToken(stop)));
                    else if (SkipStop(forIn.DoKeyword) is { Kind: SyntaxKind.CaseKeyword or SyntaxKind.ForKeyword or SyntaxKind.WhileKeyword
                        or SyntaxKind.RepeatKeyword or SyntaxKind.WithKeyword or SyntaxKind.TryKeyword or SyntaxKind.RaiseKeyword
                        or SyntaxKind.GotoKeyword or SyntaxKind.InheritedKeyword })
                        compilation.ForceError(forIn.DoKeyword, "");
                    break;
                }
                int errorsBefore = errorsReported;
                Symbol? qualified = null;
                if (forIn.VariableExpression is { } designator)
                {
                    var designated = BindExpression(designator, scope);
                    ForceVariableCut(designator, scope);
                    qualified = QualifiedLoopVariable(designator, designated);
                    if (qualified is null)
                    {
                        BindDesignatorForIn(forIn, designated, scope);
                        break;
                    }
                    CheckLoopVariable(qualified, forIn.InKeyword, true, scope);
                }
                else if (forIn.VarKeyword is null) CheckLoopVariable(forIn.Variable, forIn.InKeyword, true, scope);
                var counted = forIn.VarKeyword is null && (qualified is not null ? [qualified] : scope.Lookup(forIn.Variable.ValueText)) is [{ } named, ..]
                    ? named switch { VariableSymbol v => v.Type, ParameterSymbol p => p.Type, _ => null } : null;
                // An inline variable without its type takes the type of its collection's elements (E2624 where dcc64 37.0 infers none,
                // BindForInElements); a set of integers or characters of no type a set of Byte or AnsiChar (ForInSetOf).
                bool inferred = forIn.VarKeyword is not null && forIn.Type is null;
                var collection = forIn.Collection switch
                {
                    SetConstructorSyntax list => BindForInList(list, counted, scope, inferred),
                    BinaryExpressionSyntax join when IsListJoin(join) => BindForInJoin(join, counted, scope, inferred),
                    _ => ForInSetOf(forIn.Collection, BindExpression(forIn.Collection, scope)),
                };
                var element = ForInElementType(forIn, collection, scope);
                if (errorsReported == errorsBefore) HintZeroTimes(forIn);
                var forInScope = qualified is not null ? scope : LoopVariable(forIn.VarKeyword, forIn.Variable, forIn.Type, element, scope);
                var loopVariable = qualified ?? (forInScope.Lookup(forIn.Variable.ValueText) is [{ } declared, ..] ? declared : null);
                if (loopVariable is not null) compilation.Reference(forIn, loopVariable);
                BindLoopBody(forIn.Statement, loopVariable, forInScope);
                break;
            }
            case WhileStatementSyntax whileStatement:
                if (!ReportMemberlessHeader(whileStatement.Condition, scope)) BindCondition(whileStatement.Condition, scope);
                if (compilation.ConditionConstant(whileStatement.Condition) is false) zeroTimeWhiles.Add(whileStatement);
                ForceHeaderCut(whileStatement.Condition, "'DO'", scope);
                loopDepth++;
                BindStatement(whileStatement.Statement, scope);
                loopDepth--;
                break;
            case RepeatStatementSyntax repeat:
                var body = new Scope(new SymbolTable(), scope);
                loopDepth++;
                BindStatements(repeat.Statements, body);
                loopDepth--;
                BindUntil(repeat.Condition, body);
                ReportSecondAssignment(repeat);
                break;
            case WithStatementSyntax with:
                // Each object is looked up in the scopes of those before it (with FImage, FDIB.dsbmih do), its cut too.
                var inner = scope;
                var outerScopes = new List<Scope>();
                foreach (var target in with.Objects)
                {
                    outerScopes.Add(inner);
                    inner = WithScope(target, inner);
                }
                for (int i = 0; i < outerScopes.Count; i++)
                    if (ForceHeaderCut(with.Objects[i], "'DO'", outerScopes[i])) break;
                BindStatement(with.Statement, inner);
                break;
            case TryStatementSyntax tryStatement:
                BindStatements(tryStatement.Statements, new Scope(new SymbolTable(), scope));
                if (tryStatement.Except is { } except)
                {
                    BindStatements(except.Statements, new Scope(new SymbolTable(), scope));
                    foreach (var handler in except.Handlers) BindHandler(handler, scope);
                    BindStatements(except.ElseStatements, new Scope(new SymbolTable(), scope));
                }
                if (tryStatement.Finally is { } finallyClause) BindStatements(finallyClause.Statements, new Scope(new SymbolTable(), scope));
                TryAsRepeatCondition(tryStatement);
                break;
            case RaiseStatementSyntax raise:
                if (raise.Exception is not null) BindRaised(raise.Exception, scope);
                if (raise.Address is not null) BindExpression(raise.Address, scope);
                break;
            case GotoStatementSyntax gotoStatement:
                if (BindLabel(gotoStatement.Label, scope) is { } aimedAt)
                {
                    if (compilation.GetLabelStatement(aimedAt) is { } setAt) CheckGoto(gotoStatement, aimedAt, setAt);
                    else CheckGotoAhead(gotoStatement, aimedAt);
                }
                break;
            case InlineVarStatementSyntax inlineVar:
                BindInlineVariable(inlineVar, scope);
                break;
            case InlineConstStatementSyntax inlineConst:
                BindInlineConstant(inlineConst, scope);
                break;
        }
    }

    /// <summary>
    /// An inline variable's or constant's type: a name no scope declares E2622 "Type identifier expected" at the token after
    /// it, after its E2003, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: An Inline Declaration Where a Constant's Value
    /// Is Wanted After Its Missing =, as dcc64", its probes: var V: TMissing; among statements and where a constant's value is
    /// read after its = is missing, const K: TMissing = 5 too).
    /// </summary>
    TypeSymbol ResolveInlineType(TypeSyntax type, Scope scope)
    {
        bool undeclared = type is IdentifierNameSyntax { Identifier: { IsMissing: false } name } && scope.Lookup(name.ValueText) is null
            && scope.LookupUnit(name.ValueText) is null && !scope.InOpaqueScope() && !IsFinalization(name) && !IsUndeclared(name.ValueText, scope);
        var resolved = ResolveType(type, scope);
        if (undeclared && NextToken(type) is { } after) Report(after, BindingErrors.TypeIdentifierExpected);
        return resolved;
    }

    /// <summary>
    /// Delphi 10.3's <c>const X[: T] = V;</c> among statements, declared from the next statement to its block's end; and where
    /// a constant's value is read after its = is missing (Binder.cs' BindInlineDeclarationValue), in the constant's section.
    /// </summary>
    void BindInlineConstant(InlineConstStatementSyntax inlineConst, Scope scope)
    {
        var constType = inlineConst.Type is null ? null : ResolveInlineType(inlineConst.Type, scope);
        // An inline constant may be any expression's value; one of a constant expression is a constant itself.
        var value = BindExpression(inlineConst.Value, scope);
        object? constantValue = null;
        if (value.IsConstant) constantValue = constType is null ? value.Value : ConstantFor(constType, value, inlineConst.Value);
        var constant = new ConstantSymbol(inlineConst.Identifier.ValueText, inlineConst)
        {
            Container = scope.Routine,
            Type = constType ?? (value.IsType ? null : value.Type),
            IsTyped = constType is not null,
            Value = constantValue,
            ValueSyntax = inlineConst.Value,
        };
        CheckInlineName(inlineConst.Identifier, scope);
        Declare(scope.Table!, constant, inlineConst.Identifier);
        // The lowering finds the constant by the statement, to check a typed one's value under {$R+} (Lowerer.Statements.cs).
        compilation.Reference(inlineConst, constant);
        // A value a dot after a name no scope declares ends, the statements read on after it (Binder.Cuts.cs).
        InlineValueCut(inlineConst, inlineConst.Value, scope);
    }

    /// <summary>
    /// A try statement that a bare New's argument ended a repeat's statements at (Binder.Calls.cs' ReadAsArguments, the
    /// parser's ParseRepeat), which dcc64 37.0 reads as the repeat's condition: bound as a statement, then E2012 at the token
    /// after it, as for a condition that is no Boolean (TO-DO-PAS "Native Pascal: A Bare New Before a Statement Starting With
    /// a Parenthesis, inherited, try or goto, as dcc64", its probes: repeat New; try I := 'x'; finally end; until True; the
    /// try's E2010, E2012 at the semicolon after its end, "'END' expected" at the until), before a syntax error there (until
    /// right after the try's end, the parser's "'END' expected" left out after it; endedCalls).
    /// </summary>
    void TryAsRepeatCondition(TryStatementSyntax tryStatement)
    {
        var end = tryStatement.EndKeyword;
        if (compilation.ForcedExpectation(tryStatement.TryKeyword.Source, tryStatement.TryKeyword.Position) != ParseOptions.IdentifierEndsStatements
            || end.IsMissing || NextToken(tryStatement) is not { } next)
            return;
        var span = TokenSpanAfter(end, next);
        endedCalls.Add((end.Source, span.Start));
        Report(BindingErrors.BooleanRequired(end.Source, span));
    }

    static string LabelName(SyntaxToken token) => token.Kind == SyntaxKind.IdentifierToken ? token.ValueText : token.Text;

    LabelSymbol? BindLabel(SyntaxToken label, Scope scope)
    {
        var name = LabelName(label);
        var found = scope.Lookup(name);
        if (found?[0] is LabelSymbol symbol)
        {
            if (label.Parent is { } parent) compilation.Reference(parent, symbol);
            return symbol;
        }
        Report(label, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, name));
        return null;
    }

    /// <summary>The gotos bound before their labels' statements, checked when those are bound (TO-DO-PAS "Native Pascal: goto and Labels").</summary>
    readonly List<(GotoStatementSyntax Goto, LabelSymbol Label)> gotosAhead = [];

    /// <summary>
    /// E2074 at the end of a routine or of a program's main block, for each label it declares that a goto names and no
    /// statement of it sets, at the label's declaration, in their declarations' order, as dcc64 37.0 reports it (TO-DO-PAS
    /// "Native Pascal: Binding Errors After a Declaration's Syntax Errors as dcc64's", its probes).
    /// </summary>
    void ReportLabelsNotSet(Symbol owner)
    {
        var labels = gotosAhead.Select(ahead => ahead.Label).Where(label => label.Container == owner).Distinct()
            .OrderBy(label => label.Declaration?.Span.Start ?? 0).ToList();
        if (labels.Count == 0) return;
        gotosAhead.RemoveAll(ahead => labels.Contains(ahead.Label));
        foreach (var label in labels)
            if (label.Declaration?.FirstToken() is { } name) Report(name, (s, t) => BindingErrors.LabelNotSet(s, t, label.Name));
    }

    /// <summary>The labels E2127 was reported at, which dcc64 37.0 reports no goto back to again.</summary>
    readonly HashSet<LabelSymbol> labelsLeadingOut = [];

    /// <summary>
    /// E2127 for a goto back to a label whose statement is bound, at the goto, where the frames around it and around the
    /// label's statement differ (FramesAround), as dcc64 37.0 reports it, unless E2127 was reported at the label already.
    /// </summary>
    void CheckGoto(GotoStatementSyntax gotoStatement, LabelSymbol label, LabeledStatementSyntax target)
    {
        if (!labelsLeadingOut.Contains(label) && !FramesAround(gotoStatement).SequenceEqual(FramesAround(target)))
            Report(gotoStatement, (s, t) => BindingErrors.GotoIntoOrOutOfTry(s, t, LabelName(gotoStatement.Label)));
    }

    /// <summary>
    /// A goto to a label whose statement is still to come, kept for it (CheckGotosAhead); E2127 at the goto where an earlier
    /// such goto to the label is in frames of other kinds (FrameKind), as dcc64 37.0 reports it (a goto out of a block with
    /// an inline string after one out of a try statement, not after one out of another such block).
    /// </summary>
    void CheckGotoAhead(GotoStatementSyntax gotoStatement, LabelSymbol label)
    {
        foreach (var (earlier, aimedAt) in gotosAhead)
            if (aimedAt == label)
            {
                if (!FramesAround(earlier).Select(FrameKind).SequenceEqual(FramesAround(gotoStatement).Select(FrameKind)))
                    Report(gotoStatement, (s, t) => BindingErrors.GotoIntoOrOutOfTry(s, t, LabelName(gotoStatement.Label)));
                break;
            }
        gotosAhead.Add((gotoStatement, label));
    }

    /// <summary>
    /// A label's statement bound: E2127 once, at the label, where the frames around the first goto bound before it and around
    /// it differ (FramesAround), as dcc64 37.0 reports it; the gotos it waited for then dropped.
    /// </summary>
    void CheckGotosAhead(LabelSymbol label, LabeledStatementSyntax target)
    {
        int first = gotosAhead.FindIndex(ahead => ahead.Label == label);
        if (first < 0) return;
        if (!FramesAround(gotosAhead[first].Goto).SequenceEqual(FramesAround(target)))
        {
            Report(target.Label, (s, t) => BindingErrors.GotoIntoOrOutOfTry(s, t, LabelName(target.Label)));
            labelsLeadingOut.Add(label);
        }
        gotosAhead.RemoveAll(ahead => ahead.Label == label);
    }

    /// <summary>
    /// The frames a statement is in that a goto may neither leave nor enter, the innermost first, as dcc64 37.0 takes them
    /// (TO-DO-PAS "Native Pascal: goto and Labels" and "Native Pascal: E2127 for a goto Out of a Block With Inline
    /// Variables"): a try statement for its body, an except or a finally clause for itself, a for-in statement for its body
    /// where its enumerator is freed or finalized (EnumeratorFinalized), and a statement list where an inline variable whose
    /// type needs finalization (NeedsFinalization) is declared before the statement; not a for-in loop over an array, nor an
    /// inline variable of a type that needs none.
    /// </summary>
    List<SyntaxNode> FramesAround(SyntaxNode statement)
    {
        var parts = new List<SyntaxNode>();
        for (SyntaxNode? child = statement, parent = statement.Parent; parent is not null; child = parent, parent = parent.Parent)
        {
            if (parent is ExceptClauseSyntax or FinallyClauseSyntax) parts.Add(parent);
            else if (parent is TryStatementSyntax && child is not (ExceptClauseSyntax or FinallyClauseSyntax)) parts.Add(parent);
            else if (parent is ForInStatementSyntax forIn && child == forIn.Statement && EnumeratorFinalized(forIn)) parts.Add(parent);
            else if (parent is SeparatedSyntaxList<StatementSyntax> statements && FinalizedBefore(statements, child)) parts.Add(parent);
        }
        return parts;
    }

    /// <summary>A frame's kind (FramesAround): a try statement's body, an except clause, a finally clause, a for-in statement's body or a statement list.</summary>
    static SyntaxKind FrameKind(SyntaxNode frame) => frame is SeparatedSyntaxList<StatementSyntax> ? SyntaxKind.InlineVarStatement : frame.Kind;

    /// <summary>Whether an inline variable whose type needs finalization is declared in a statement list before one of its statements.</summary>
    bool FinalizedBefore(SeparatedSyntaxList<StatementSyntax> statements, SyntaxNode statement)
    {
        foreach (var before in statements)
        {
            if (before == statement) return false;
            if (before is InlineVarStatementSyntax inlineVar
                && inlineVar.Names.Any(name => compilation.GetSymbol(name) is VariableSymbol { Type: var type } && NeedsFinalization(type)))
                return true;
        }
        return false;
    }

    /// <summary>Whether a for-in statement's enumerator is freed or finalized after the loop: a class's, an interface's, or one whose type needs finalization.</summary>
    bool EnumeratorFinalized(ForInStatementSyntax forIn) =>
        compilation.GetEnumerator(forIn)?.GetEnumerator.ReturnType is { } type && TypeRelations.Root(type) is var root
        && (root.TypeKind is TypeKind.Class or TypeKind.Interface || NeedsFinalization(root));

    /// <summary>
    /// Whether a value of a type needs finalization, as Delphi finalizes it: a long string, a dynamic array, an interface, a
    /// variant, an anonymous method, a record (an object type among them) with a field of one or with the class operator
    /// Initialize, Finalize or Assign, or a static array of one; not a short string, a method pointer or a procedure's address.
    /// </summary>
    internal static bool NeedsFinalization(TypeSymbol? type, int depth = 0)
    {
        if (type is null || depth > 64) return false;
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.String => !TypeRelations.IsShortString(root),
            TypeKind.DynamicArray or TypeKind.Interface or TypeKind.Variant => true,
            TypeKind.Procedural => root.IsReference,
            TypeKind.Record => root.Fields.Any(field => NeedsFinalization(field.Type, depth + 1))
                || new[] { "Initialize", "Finalize", "Assign" }.Any(name => root.Members?.Find(name)?.Any(symbol => symbol is RoutineSymbol { RoutineKind: RoutineKind.Operator }) == true),
            TypeKind.Array => NeedsFinalization(root.ElementType, depth + 1),
            _ => false,
        };
    }

    /// <summary>A for loop's variable: one in scope (E2003), or Delphi 10.3's <c>for var I</c>, declared for the loop alone.</summary>
    Scope LoopVariable(SyntaxToken? varKeyword, SyntaxToken variable, TypeSyntax? typeSyntax, TypeSymbol? element, Scope scope)
    {
        if (varKeyword is null)
        {
            var found = scope.Lookup(variable.ValueText);
            if (found is null && !scope.InOpaqueScope() && !IsUndeclared(variable.ValueText, scope))
            {
                Report(variable, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, variable.ValueText));
                DeclareUndeclared(variable.ValueText, scope);
            }
            return scope;
        }
        var type = typeSyntax is null ? element : ResolveType(typeSyntax, scope);
        CheckInlineName(variable, scope);
        var table = new SymbolTable();
        table.Add(new VariableSymbol(variable.ValueText, VariableKind.Local, variable.Parent) { Container = scope.Routine, Type = type, IsInline = true });
        return new Scope(table, scope);
    }

    /// <summary>
    /// The type of a for-in loop's elements: an array's or a set's elements, a string's characters (AnsiChar of an AnsiString
    /// or a short string), an enumerator's Current (Binder.Enumerators.cs, which reports a collection it cannot go over).
    /// </summary>
    TypeSymbol? ForInElementType(ForInStatementSyntax forIn, ExpressionInfo collection, Scope scope) =>
        collection.IsType || collection.Type is null ? null : TypeRelations.Root(collection.Type) switch
        {
            { TypeKind: TypeKind.Array or TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.Set } c => c.ElementType,
            { TypeKind: TypeKind.String } text => TypeRelations.IsByteString(text) || text.MaxLength is not null ? Types.AnsiChar : Types.Char,
            _ => EnumeratedType(forIn, collection, scope),
        };

    /// <summary>
    /// A for or a for-in loop's variable (the parser's VariableExpression) that is a variable's name after its unit's
    /// (U.V, P.I of the program's own global): the variable, checked as its name alone is (CheckLoopVariable), as dcc64
    /// 37.0 takes it (TO-DO-PAS "Native Pascal: E1019 for a Qualified For-Loop Variable", its probes: the program's global
    /// so in its main block a loop's variable, W1019 in a routine; another unit's E1019); null for any other designator.
    /// </summary>
    Symbol? QualifiedLoopVariable(ExpressionSyntax variable, ExpressionInfo bound) =>
        variable is MemberAccessExpressionSyntax { Name: IdentifierNameSyntax } member && compilation.GetSymbol(member.Expression) is UnitSymbol
            && bound.Symbol is VariableSymbol or ParameterSymbol ? bound.Symbol : null;

    /// <summary>E2032 for a for loop's variable of a type that is not ordinal: at its name, or at a unit-qualified one (QualifiedLoopVariable).</summary>
    /// <summary>
    /// Where dcc64 37.0's skip after an error among statements from a token on stops, for a unit's source, where the parser's
    /// skip is not forced (ForceError): the first token from it that is end or that starts a statement but no expression, a
    /// declaration section or a routine, as the parser's StopsSkip; null at the end of the source.
    /// </summary>
    static SyntaxToken? SkipStop(SyntaxToken from)
    {
        if (from.IsMissing || from.Parent is null) return null;
        SyntaxNode root = from.Parent;
        while (root.Parent is { } parent) root = parent;
        foreach (var token in root.DescendantTokens())
            if (!token.IsMissing && token.Source == from.Source && token.Position >= from.Position
                && token.Kind is SyntaxKind.EndKeyword or SyntaxKind.BeginKeyword or SyntaxKind.IfKeyword or SyntaxKind.CaseKeyword
                    or SyntaxKind.ForKeyword or SyntaxKind.WhileKeyword or SyntaxKind.RepeatKeyword or SyntaxKind.WithKeyword
                    or SyntaxKind.TryKeyword or SyntaxKind.RaiseKeyword or SyntaxKind.GotoKeyword or SyntaxKind.AsmKeyword
                    or SyntaxKind.InheritedKeyword or SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword
                    or SyntaxKind.ConstructorKeyword or SyntaxKind.DestructorKeyword or SyntaxKind.TypeKeyword or SyntaxKind.VarKeyword
                    or SyntaxKind.ConstKeyword or SyntaxKind.LabelKeyword or SyntaxKind.ResourceStringKeyword
                    or SyntaxKind.ThreadVarKeyword or SyntaxKind.ExportsKeyword or SyntaxKind.ImplementationKeyword
                    or SyntaxKind.InitializationKeyword or SyntaxKind.FinalizationKeyword)
                return token;
        return null;
    }

    /// <summary>
    /// Whether a to or a downto comes after a token before where dcc64 37.0's skip from it stops (SkipStop), among the tokens
    /// or the tokens the parser skipped: where dcc64, wanting the to, takes it (a for-in loop's variable of string[N]; TO-DO-PAS
    /// "Native Pascal: What dcc64 Reads After a Broken Property Index List", its probes).
    /// </summary>
    static bool DirectionBeforeStop(SyntaxToken from)
    {
        if (from.IsMissing || from.Parent is null) return false;
        var stop = SkipStop(from);
        static bool Direction(string text) => text.Equals("to", StringComparison.OrdinalIgnoreCase) || text.Equals("downto", StringComparison.OrdinalIgnoreCase);
        bool Before(int position) => position > from.Position && (stop is null || position < stop.Position);
        SyntaxNode root = from.Parent;
        while (root.Parent is { } parent) root = parent;
        foreach (var token in root.DescendantTokens())
        {
            if (token.Source != from.Source) continue;
            foreach (var trivia in token.LeadingTrivia)
                if (trivia.Kind == SyntaxKind.SkippedTokensTrivia && Before(trivia.Position) && Direction(trivia.Text)) return true;
            if (!token.IsMissing && Before(token.Position) && token.Kind is SyntaxKind.ToKeyword or SyntaxKind.DownToKeyword) return true;
        }
        return false;
    }

    void ReportNotOrdinal(ForStatementSyntax forStatement)
    {
        if (forStatement.VariableExpression is { } qualified) Report(qualified, BindingErrors.ForVariableOrdinal);
        else Report(forStatement.Variable, BindingErrors.ForVariableOrdinal);
    }

    /// <summary>
    /// A for loop whose variable is no identifier alone nor a unit-qualified variable (the parser's VariableExpression: R.X,
    /// U.V of another unit's variable, A[0], P^, F(), Byte(I), (I), @I), bound (<paramref name="designated"/>), as dcc64 37.0
    /// reads it (TO-DO-PAS "Native Pascal: E1019 for a Qualified For-Loop Variable", its probes): E1019 at its :=, where
    /// dcc64's reading is, its bounds given to its type as an assignment's values (E2010 for one it does not take), its body
    /// bound without a counter. One in error that no cut ends (ForceVariableCut: R.Missing, Gone[0], E2003; an error in an
    /// index is not one) dcc64 reads as a variable of no type (TO-DO-PAS "Native Pascal: The Statements After an Undeclared
    /// for-in Variable Skipped, as dcc64", its probes): no E1019, W1019 in a routine or a finalization section as for a
    /// global (WarnsErrorVariable), its bounds not checked against it, its body bound.
    /// </summary>
    void BindDesignatorFor(ForStatementSyntax forStatement, ExpressionInfo designated, Scope scope)
    {
        var assign = forStatement.ColonEquals;
        if (!designated.IsError) Report(assign, BindingErrors.ForVariableNotLocal);
        else if (WarnsErrorVariable(scope)) Report(assign, BindingErrors.ForVariableGlobal);
        int errorsBefore = errorsReported;
        var first = Called(forStatement.Start, BindExpression(forStatement.Start, scope));
        var last = Called(forStatement.Finish, BindExpression(forStatement.Finish, scope));
        if (!designated.IsError && designated.Type is { } type && !IsOpenType(type))
        {
            Reading(forStatement.Start, () => CheckValueFor(type, first, forStatement.Start));
            Reading(forStatement.Finish, () => CheckValueFor(type, last, forStatement.Finish));
        }
        if (errorsReported == errorsBefore) HintZeroTimes(forStatement, first, last, designated.IsError ? null : designated.Type);
        BindLoopBody(forStatement.Statement, null, scope);
    }

    // ----- Loops that run zero times (H2135) -----

    /// <summary>
    /// H2135 for a for loop whose bounds are constants it runs zero times between (2 to 1, 'z' to 'a', 1 downto 2; for
    /// R.Missing := 'a' to 2 of a variable in error too, by their ordinals), as dcc64 37.0 hints it when it has read the loop's
    /// last bound, at the token after it, whatever errors came before, where the header has none of its own and {$HINTS} is
    /// on (TO-DO-PAS "Native Pascal: H2135 as dcc64 Gives It", its probes); the loop is then deleted (zeroTimeFors), a while
    /// loop in it hinted no more (HintZeroTimeWhiles). The bounds are cut to the loop variable's size first, as dcc64 cuts them
    /// (for B := 1 to 256 of a Byte runs zero times), but a loop whose bounds that would cut under {$R+} is no such loop (for
    /// B := 300 to 1 there), as the data flow's ValueFlow.Deleted has it.
    /// </summary>
    void HintZeroTimes(ForStatementSyntax forStatement, ExpressionInfo first, ExpressionInfo last, TypeSymbol? counterType)
    {
        static decimal? Ordinal(object? value) => value is string { Length: 1 } character ? character[0] : OrdinalOf(value);
        if (Ordinal(first.Value) is not { } from || Ordinal(last.Value) is not { } to || first.IsType || last.IsType) return;
        if (counterType is not null && IsOrdinalType(counterType))
        {
            decimal cutFrom = CutToSize(from, counterType), cutTo = CutToSize(to, counterType);
            if ((cutFrom != from || cutTo != to) && forStatement.ForKeyword.Settings?.IsOn('R') == true) return;
            (from, to) = (cutFrom, cutTo);
        }
        if (forStatement.Direction.Kind == SyntaxKind.DownToKeyword ? from >= to : from <= to) return;
        zeroTimeFors.Add(forStatement);
        if (forStatement.DoKeyword.Settings.Option("HINTS") == "OFF") return;
        Reading(forStatement.Finish, () => Report(forStatement.ForKeyword, BindingErrors.LoopExecutesZeroTimes));
    }

    /// <summary>
    /// H2135 for a for-in loop over a set constant that holds no element (DeletedForIn: SE of SE = [], [1, 2] - [1, 2] or
    /// [1] * ['a'], SR = [1.5] after its E2001; named, qualified, in parentheses or joined with a list, SE + []), as dcc64
    /// 37.0 hints it when it has read the collection, at for, whatever errors came before, where its header has none of its
    /// own and {$HINTS} is on; the loop is then deleted (zeroTimeFors), as a for loop's (TO-DO-PAS "Native Pascal: A Set
    /// Constant Without a Declared Type, as dcc64", its probes).
    /// </summary>
    void HintZeroTimes(ForInStatementSyntax forIn)
    {
        if (!DeletedForIn(forIn, compilation.GetConstantValue(forIn.Collection))) return;
        zeroTimeFors.Add(forIn);
        if (forIn.DoKeyword.Settings.Option("HINTS") == "OFF") return;
        Reading(forIn.Collection, () => Report(forIn.ForKeyword, BindingErrors.LoopExecutesZeroTimes));
    }

    /// <summary>
    /// Whether a for-in loop goes over a set constant that holds no element, which dcc64 37.0 deletes (HintZeroTimes,
    /// ValueFlow.Deleted); not over a bracketed list or a join of lists alone ([], [] + []), which dcc64 goes over as a
    /// dynamic array's elements, nor over a typed constant.
    /// </summary>
    internal static bool DeletedForIn(ForInStatementSyntax forIn, object? collection) =>
        collection is SetValue { IsEmpty: true } && !IsListJoin(forIn.Collection);

    /// <summary>The for and for-in loops that run zero times (HintZeroTimes), and the while loops whose condition is the constant False, waiting for their routine's end (HintZeroTimeWhiles).</summary>
    readonly HashSet<StatementSyntax> zeroTimeFors = [];
    readonly List<WhileStatementSyntax> zeroTimeWhiles = [];

    /// <summary>
    /// H2135 at a routine's or a program's main block's end for each while loop of it whose condition is the constant False
    /// (while False, while 1 > 2), at the condition, in their order, as dcc64 37.0 hints them there (its probes: after the
    /// block's for loops' hints, HintZeroTimes): where no error has been reported before, the condition is under {$HINTS ON},
    /// and the loop is in no for loop that runs zero times nor in an anonymous method.
    /// </summary>
    void HintZeroTimeWhiles(SyntaxNode block)
    {
        var whiles = zeroTimeWhiles.FindAll(loop => loop.Span.Start >= block.Span.Start && loop.Span.End <= block.Span.End);
        zeroTimeWhiles.RemoveAll(whiles.Contains);
        if (compilation.Diagnostics.Any(d => d.Severity >= DiagnosticSeverity.Error)) return;
        foreach (var loop in whiles)
        {
            if (loop.Condition.FirstToken()?.Settings.Option("HINTS") == "OFF" || loop.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>() is not null
                || InZeroTimeFor(loop))
                continue;
            Report(loop.Condition, BindingErrors.LoopExecutesZeroTimes);
        }
    }

    /// <summary>Whether a statement is in a for or for-in loop that runs zero times (HintZeroTimes).</summary>
    bool InZeroTimeFor(SyntaxNode statement)
    {
        for (var node = statement.Parent; node is not null; node = node.Parent)
            if (node is ForStatementSyntax or ForInStatementSyntax && zeroTimeFors.Contains((StatementSyntax)node)) return true;
        return false;
    }

    /// <summary>
    /// Whether a for loop is one whose variable was a cut (for Gone.X in A do, for Gone.X := 1 to 2 do), as the main source's
    /// second parse reads it (Parser's ParseCutFor): its := missing, the error forced at the name after the dot, which starts
    /// its first bound.
    /// </summary>
    bool IsCutFor(ForStatementSyntax forStatement) => forStatement.VariableExpression is not null && forStatement.ColonEquals.IsMissing
        && forStatement.Start.FirstToken() is { IsMissing: false } name && compilation.WasForced(name.Source, name.Position);

    /// <summary>
    /// A cut in a for or a for-in loop's variable, bound (designated), where dcc64 37.0 ends the variable at the dot and
    /// reports E2029 "':=' expected" at the name after it (TO-DO-PAS "Native Pascal: The Statements After an Undeclared for-in
    /// Variable Skipped, as dcc64", its probes): after a name no scope declares (FindCut: Gone.X, ForceHeaderCut) or a value
    /// of a type without members (I.Y, its E2671; memberless); the error forced there (BindCutFor in the second parse).
    /// Whether there is one.
    /// </summary>
    bool ForceVariableCut(ExpressionSyntax variable, Scope scope)
    {
        if (ForceHeaderCut(variable, "':='", scope)) return true;
        if (variable is not MemberAccessExpressionSyntax access || !memberless.Contains(access)) return false;
        var name = access.Name.FirstToken()!;
        if (!compilation.ForceError(name, "':='"))
            Reading(At(name), () => Report(name, (s, t) => AsterErrors.Expected(s, t, "':='", DescribeToken(name))));
        return true;
    }

    /// <summary>The member accesses of a value of a type without members that BindMemberAccess reported E2671 for (I.Y), which end a loop's variable (ForceVariableCut).</summary>
    readonly HashSet<MemberAccessExpressionSyntax> memberless = [];

    /// <summary>Whether a loop's variable in error (BindDesignatorFor, BindDesignatorForIn, BindCutFor) is W1019 where it is: in a routine or a finalization section, as dcc64 37.0 warns of a global's there.</summary>
    bool WarnsErrorVariable(Scope scope) => !scope.InOpaqueScope() && (scope.Routine is not null || inFinalization);

    /// <summary>
    /// A for loop whose variable was a cut (IsCutFor, ForceVariableCut), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The
    /// Statements After an Undeclared for-in Variable Skipped, as dcc64", its probes): the value before the dot is its
    /// variable, a name no scope declares E2003, a value of a type without members E2671 at the name after the dot (dcc64's
    /// reading at the dot), then W1019 in a routine or a finalization section, as for a global (WarnsErrorVariable; the
    /// parser's E2029 "':=' expected" at the name after the dot follows); its first bound is read from that name on (X in A,
    /// X), and at the token after it, where no to or downto is, an in whose collection is no set is E2015, any other bound
    /// "'TO' expected" (the collection in error, nothing); the rest as the parser read it, without a counter.
    /// </summary>
    void BindCutFor(ForStatementSyntax forStatement, Scope scope)
    {
        var variable = forStatement.VariableExpression!;
        var value = BindExpression(variable, scope);
        if (!value.IsError && value.Unit is null && value.Type is { } valueType && MemberlessValue(valueType, value.IsType)
            && forStatement.ColonEquals.LeadingTrivia.FirstOrDefault(t => t.Kind == SyntaxKind.SkippedTokensTrivia) is { } dot)
        {
            var name = forStatement.Start.FirstToken()!;
            Reading(new ReadingPosition(dot.Source, dot.Position), () => Report(name, BindingErrors.HelperTypeQualifier));
        }
        if (WarnsErrorVariable(scope)) Report(variable, BindingErrors.ForVariableGlobal);
        var start = forStatement.Start;
        ExpressionInfo? collected = null;
        if (start is BinaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.InKeyword } membership)
        {
            BindExpression(membership.Left, scope);
            collected = BindExpression(membership.Right, scope);
        }
        else BindExpression(start, scope);
        var skipped = forStatement.Direction.LeadingTrivia;
        if (skipped.FirstOrDefault(t => t.Kind == SyntaxKind.SkippedTokensTrivia && t.Text.Length > 0) is { } after)
        {
            var wantsTo = AsterErrors.Expected(after.Source, after.Span, "'TO'", DescribeText(after.Text));
            if (collected is not { } c) Report(wantsTo);
            else if (!c.IsError && !c.IsType && c.Type is { } type)
                Report(TypeRelations.Root(type).TypeKind == TypeKind.Set ? wantsTo : BindingErrors.OperatorNotApplicable(after.Source, after.Span));
        }
        bool bound = BoundIsStatement(forStatement);
        if (!bound) Called(forStatement.Finish, BindExpression(forStatement.Finish, scope));
        BindLoopBody(forStatement.Statement, null, scope);
        if (bound) ReportDoAfterStatement(forStatement.Statement);
    }

    /// <summary>
    /// Whether a for loop's last bound is the statement of a word that dcc64 37.0 read in its place, after a cut (Parser's
    /// ParseForEnd): the bound, the do and the to missing without a diagnostic, before a statement that starts with while,
    /// case, try, raise and the like; the bound then not bound, its name made up by the parser.
    /// </summary>
    static bool BoundIsStatement(ForStatementSyntax forStatement) =>
        forStatement.Finish is IdentifierNameSyntax { Identifier: { IsMissing: true, Diagnostics.IsEmpty: true } }
        && forStatement.DoKeyword is { IsMissing: true, Diagnostics.IsEmpty: true } && forStatement.Direction.IsMissing
        && forStatement.Statement.FirstToken() is { Kind: SyntaxKind.WhileKeyword or SyntaxKind.RepeatKeyword or SyntaxKind.CaseKeyword
            or SyntaxKind.WithKeyword or SyntaxKind.TryKeyword or SyntaxKind.RaiseKeyword or SyntaxKind.ForKeyword or SyntaxKind.GotoKeyword
            or SyntaxKind.AsmKeyword or SyntaxKind.InheritedKeyword };

    /// <summary>
    /// A for loop after a cut (BindCutFor, or one in its first bound) whose last bound is a statement (BoundIsStatement):
    /// "'DO' expected" at the token after that statement, after the statement's own errors, by the flood control (while B do
    /// I := 'c'; is E2010 alone), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: The Statements After an Undeclared for-in
    /// Variable Skipped, as dcc64", its probes); the parser skipped the tokens from there (SkipAfterBoundStatement). So too
    /// after a for-in loop's variable of string[N] whose statement dcc64 reads in its last bound's place.
    /// </summary>
    void ReportDoAfterStatement(StatementSyntax statement)
    {
        if (statement.Source is not { } source) return;
        int at = PositionAfter(statement);
        var text = source.Text;
        if (at >= text.Length)
        {
            Report(AsterErrors.Expected(source, new TextSpan(at, 0), "'DO'", "end of file"));
            return;
        }
        int end = at + 1;
        if (char.IsLetterOrDigit(text[at]) || text[at] == '_')
            while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        else if (text[at] is ':' or '<' or '>' or '.' && end < text.Length && text[end] is '=' or '>' or '.') end++;
        Report(AsterErrors.Expected(source, new TextSpan(at, end - at), "'DO'", DescribeText(text.Substring(at, end - at))));
    }

    /// <summary>A token's text as dcc64 37.0 names the token in E2029 (DescribeToken): a skipped token's, whose kind the tree no longer has.</summary>
    static string DescribeText(string text)
    {
        if (SyntaxFacts.GetReservedWordKind(text) != SyntaxKind.None) return $"'{text.ToUpperInvariant()}'";
        if (char.IsLetter(text[0]) || text[0] is '_' or '&') return $"identifier '{text}'";
        if (char.IsDigit(text[0]) || text[0] == '$') return "number";
        if (text[0] is '\'' or '#') return "string constant";
        return $"'{text}'";
    }

    /// <summary>
    /// A for-in loop whose variable is a designator (BindDesignatorFor), as dcc64 37.0 reads it: E1019 at its in, its elements
    /// given to its type as an assignment's value (E2010 at the collection for elements it does not take, a bracketed list's
    /// each, BindForInList), its body bound without a variable of its own. One in error that no cut ends (BindDesignatorFor)
    /// dcc64 reads as a variable of no type: no E1019, W1019 in a routine or a finalization section, its collection and its
    /// body bound (TO-DO-PAS "Native Pascal: The Statements After an Undeclared for-in Variable Skipped, as dcc64", its probes).
    /// </summary>
    void BindDesignatorForIn(ForInStatementSyntax forIn, ExpressionInfo designated, Scope scope)
    {
        if (designated.IsError)
        {
            if (WarnsErrorVariable(scope)) Report(forIn.InKeyword, BindingErrors.ForVariableGlobal);
            if (forIn.Collection is SetConstructorSyntax elements) BindForInList(elements, null, scope);
            else if (forIn.Collection is BinaryExpressionSyntax joined && IsListJoin(joined)) BindForInJoin(joined, null, scope);
            else BindExpression(forIn.Collection, scope);
            BindLoopBody(forIn.Statement, null, scope);
            return;
        }
        Report(forIn.InKeyword, BindingErrors.ForVariableNotLocal);
        var type = designated.Type;
        if (forIn.Collection is SetConstructorSyntax list) BindForInList(list, type, scope);
        else if (forIn.Collection is BinaryExpressionSyntax join && IsListJoin(join) && !JoinedLists(join).Exists(HasRange)) BindForInJoin(join, type, scope);
        else if (ForInElementType(forIn, BindExpression(forIn.Collection, scope), scope) is { } element && type is not null && !IsOpenType(type))
            Reading(forIn.Collection, () => CheckValueFor(type, ExpressionInfo.OfValue(element), forIn.Collection));
        BindLoopBody(forIn.Statement, null, scope);
    }

    // ----- What dcc64 hints and warns of a block's variables: H2077, H2164, W1036, W1037 (ValueFlow.cs) -----

    /// <summary>
    /// The hints and warnings of a routine's body's data flow at its end (ValueFlow.OfRoutine; TO-DO-PAS "Native Pascal: H2077,
    /// H2164 and W1037 for Every Variable, as dcc64" and "Native Pascal: W1036 for a Variable That Might Not Have Been
    /// Initialized"), where no error has been reported before it, as dcc64 37.0 gives none after one; none where the block's
    /// begin is missing, its error at the token after its end (Parser.EndWithoutBegin), which dcc64 gives before them (TO-DO-PAS
    /// "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its
    /// probes: a local nothing uses no H2164 there); none where its end is missing at an error (ReadAtMissingEnd).
    /// </summary>
    void HintValueFlow(RoutineBodySyntax body, RoutineSymbol routine)
    {
        if (body.Block is not CompoundStatementSyntax block || block.BeginKeyword.IsMissing) return;
        ReadAtMissingEnd(block.EndKeyword);
        if (!FlowReported()) return;
        ReportFlow(ValueFlow.OfRoutine(compilation, body, routine), block.EndKeyword);
    }

    /// <summary>
    /// The first syntax error at the token a block's missing end is made up before (an asm statement's E1025, finalization's
    /// "'END' expected"), which dcc64 37.0 finds before it ends the block, so that it gives the block no hints or warnings
    /// of its data flow (HintValueFlow, HintMainValueFlow; TO-DO-PAS "Native Pascal: E1025 for an asm Statement, as dcc64",
    /// its probes).
    /// </summary>
    void ReadAtMissingEnd(SyntaxToken end)
    {
        if (end is not { IsMissing: true, Source: { } source }) return;
        int at = PositionAfter(source, end.Position);
        ReadTo(source, at - 1);
        ReportSyntaxErrors(source, at, 1);
    }

    /// <summary>
    /// The hints and warnings of a program's main block's data flow, at its end (ValueFlow.OfProgram; HintValueFlow); of a
    /// program's or a library's block that is end. without its begin the globals' H2164 at that end.
    /// </summary>
    void HintMainValueFlow(ProgramSyntax program, UnitSymbol unit)
    {
        if ((program.Body?.EndKeyword ?? program.EndKeyword) is not { } end) return;
        if (end.Source is { } source) ReadTo(source, end.Span.End - 1);
        ReadAtMissingEnd(end);
        if (!FlowReported()) return;
        ReportFlow(ValueFlow.OfProgram(compilation, program, unit), end);
    }

    /// <summary>
    /// The hints and warnings of a program's main block whose statements ended at a token that ends none (StatementsCut):
    /// dcc64 37.0 ends the block there and gives them before its "'END' expected" at that token, where no error came before
    /// it, under the switches in force at it, an inline variable's H2164 and a W1036 placed at the block's end there; not in
    /// a routine's block (TO-DO-PAS "Native Pascal: H2077 for a Function's Call as a Statement Before a Parenthesis, as
    /// dcc64", its probes: I := 1; F then ) H2077 of I). The block's "'END' expected" then leaves HintMainValueFlow none.
    /// </summary>
    void HintValueFlowAtCut(ProgramSyntax program, UnitSymbol unit)
    {
        if (program.Body is not { } block || StatementsCut(block.EndKeyword) is not { } cut) return;
        ReadTo(cut.Source, cut.Position - 1);
        if (!FlowReported()) return;
        var at = new SyntaxToken(SyntaxKind.EndKeyword, SyntaxKind.None, cut.Text, null, cut.Text, cut.Position, [], [], cut.Source,
            settings: cut.Settings);
        // Those at the token itself (an inline variable's H2164) before its "'END' expected".
        beforeSyntaxErrorHere = true;
        try
        {
            ReportFlow(ValueFlow.OfProgram(compilation, program, unit, at), at);
        }
        finally
        {
            beforeSyntaxErrorHere = false;
        }
    }

    /// <summary>
    /// The token a block's statements ended at, skipped, where it ends none (the parser's ParseCompound: a closing parenthesis
    /// or bracket, a comma, '..', then, do, of, to, until, except, finally or else right after its statements, "'END'
    /// expected" there), before the block's <paramref name="end"/>, or a unit's section's before the unit's end (the parser's
    /// ParseSectionStatements); null where they ended at that end.
    /// </summary>
    static SyntaxTrivia? StatementsCut(SyntaxToken end)
    {
        foreach (var trivia in end.LeadingTrivia)
        {
            if (trivia.Kind != SyntaxKind.SkippedTokensTrivia || trivia.Text.Length == 0) continue;
            if (trivia.Settings is null) return null;
            return trivia.Text.ToUpperInvariant() is ")" or "]" or "," or ".." or "THEN" or "DO" or "OF" or "TO" or "UNTIL" or "EXCEPT"
                or "FINALLY" or "ELSE" ? trivia : null;
        }
        return null;
    }

    /// <summary>
    /// The hints and warnings of a unit's implementation's globals where its initialization's (or begin section's) statements
    /// ended at a token that ends none (StatementsCut, before the unit's end): dcc64 37.0 ends the section there and gives
    /// them before its "'END' expected" at that token, where no error came before it, H2164 of the globals nothing names
    /// before it too, what follows unread (TO-DO-PAS "Native Pascal: A Unit's Initialization and a try Statement Ended at a
    /// Token That Ends None, as dcc64", its probes: I := 1; I := 2 ) H2077 of both, an unnamed K's H2164; the finalization's
    /// none). The section's "'END' expected" then leaves HintUnitValueFlow none.
    /// </summary>
    void HintUnitValueFlowAtCut(UnitSyntax syntax, UnitSymbol unit)
    {
        if (unit.Library is not null || syntax.Initialization is null || syntax.Finalization is not null
            || StatementsCut(syntax.EndKeyword) is not { } cut) return;
        ReadTo(cut.Source, cut.Position - 1);
        if (!FlowReported()) return;
        var at = new SyntaxToken(SyntaxKind.EndKeyword, SyntaxKind.None, cut.Text, null, cut.Text, cut.Position, [], [], cut.Source,
            settings: cut.Settings);
        beforeSyntaxErrorHere = true;
        try
        {
            ReportFlow(ValueFlow.OfUnit(compilation, syntax, unit, at), at);
        }
        finally
        {
            beforeSyntaxErrorHere = false;
        }
    }

    /// <summary>
    /// The hints and warnings of a unit's implementation's globals, at the unit's end (ValueFlow.OfUnit; HintValueFlow):
    /// its initialization's data flow and its globals that nothing names; none of a unit given as a .nlib, whose bodies are
    /// in its code, not bound.
    /// </summary>
    void HintUnitValueFlow(UnitSyntax syntax, UnitSymbol unit)
    {
        if (unit.Library is not null) return;
        if (syntax.EndKeyword.Source is { } source) ReadTo(source, syntax.EndKeyword.Span.Start);
        if (!FlowReported()) return;
        ReportFlow(ValueFlow.OfUnit(compilation, syntax, unit), syntax.EndKeyword);
    }

    bool FlowReported() => !compilation.Diagnostics.Any(d => d.Severity >= DiagnosticSeverity.Error);

    /// <summary>
    /// What ValueFlow found, in its order, under the switches in force at the block's end (end), as dcc64 37.0 takes them
    /// (its probes: {$WARNINGS OFF} around a read leaves its W1036 in, before the end out): {$HINTS} for its hints,
    /// {$WARNINGS} and {$WARN} for its warnings.
    /// </summary>
    void ReportFlow(List<ValueFlow.Finding> findings, SyntaxToken end)
    {
        var settings = end.Settings;
        bool hints = settings?.Option("HINTS") != "OFF";
        foreach (var finding in findings)
        {
            var (source, span) = (finding.At.Source, finding.At.Span);
            var diagnostic = finding.Id switch
            {
                "H2077" => BindingErrors.ValueNeverUsed(source, span, finding.Name),
                "H2164" => BindingErrors.VariableNeverUsed(source, span, finding.Name, finding.Where!),
                "W1036" => BindingErrors.MightNotBeInitialized(source, span, finding.Name),
                _ => BindingErrors.LoopVariableUndefined(source, span, finding.Name),
            };
            if (diagnostic.Severity == DiagnosticSeverity.Hint && !hints) continue;
            if (Switched(diagnostic, settings) is { } switched) Report(switched);
        }
    }

    /// <summary>What a for or a for-in loop's variable is to dcc64 37.0 (CheckLoopVariable).</summary>
    enum LoopVariableUse { Simple, Warned, Refused }

    /// <summary>
    /// A for or a for-in loop's variable (not a for var one) checked as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: E1019
    /// for a For-Loop Variable Another Unit Declares"), at the token after it (after), where dcc64's reading is, before the
    /// loop's bounds or collection: a local variable or a value parameter of the routine the loop is in, a function's own
    /// Result, a global of the unit or program in its main block or initialization section, and a main block's inline
    /// variable there are simple; a global of the loop's own unit or program in a routine, an anonymous method or a
    /// finalization section, and a main block's inline variable in an anonymous method, W1019; a const parameter of the
    /// routine E2064 (E2032 alone for a for loop's of a type that is not ordinal); anything else E1019: another unit's
    /// variable, a thread variable, an absolute variable, a typed or a true constant, a field, a class var or a property
    /// (named alone in a method or in a with statement), a local or a parameter of a routine around it (an anonymous
    /// method's too), a var, an out or a const [Ref] parameter, a function's name. A const parameter so reported is written
    /// from then on (loopWritten).
    /// </summary>
    LoopVariableUse CheckLoopVariable(SyntaxToken variable, SyntaxToken after, bool forIn, Scope scope) =>
        scope.InOpaqueScope() || scope.Lookup(variable.ValueText) is not [{ } symbol, ..] ? LoopVariableUse.Simple : CheckLoopVariable(symbol, after, forIn, scope);

    /// <summary>CheckLoopVariable of the symbol a loop's variable names, its name alone or a unit-qualified one (QualifiedLoopVariable).</summary>
    LoopVariableUse CheckLoopVariable(Symbol symbol, SyntaxToken after, bool forIn, Scope scope)
    {
        if (scope.InOpaqueScope()) return LoopVariableUse.Simple;
        var routine = scope.Routine;
        if (symbol is ParameterSymbol constant && PlainConst(constant))
        {
            if (constant.Container != routine) return RefuseLoopVariable(constant, after);
            if (loopWritten.Contains(constant) || !forIn && constant.Type is { } constantType && !IsOrdinalType(constantType)) return LoopVariableUse.Simple;
            Report(after, BindingErrors.LeftSideCannotBeAssigned);
            loopWritten.Add(constant);
            return LoopVariableUse.Refused;
        }
        Scope? unitScope = scope;
        while (unitScope is not null && unitScope.Owner is not UnitSymbol) unitScope = unitScope.Parent;
        var use = symbol switch
        {
            VariableSymbol { VariableKind: VariableKind.Local } local when !IsAbsolute(local)
                => local.Container == routine ? LoopVariableUse.Simple : local.Container is null ? LoopVariableUse.Warned : LoopVariableUse.Refused,
            VariableSymbol { VariableKind: VariableKind.Result } result => result.Container == routine ? LoopVariableUse.Simple : LoopVariableUse.Refused,
            VariableSymbol { VariableKind: VariableKind.Global } global when !IsAbsolute(global) && unitScope is not null && global.Container == unitScope.Owner
                => routine is null && !inFinalization ? LoopVariableUse.Simple : LoopVariableUse.Warned,
            ParameterSymbol { Modifier: ParameterModifier.Value } parameter when parameter.Container == routine => LoopVariableUse.Simple,
            _ => LoopVariableUse.Refused,
        };
        if (use == LoopVariableUse.Warned) Report(after, BindingErrors.ForVariableGlobal);
        else if (use == LoopVariableUse.Refused) RefuseLoopVariable(symbol, after);
        return use;
    }

    /// <summary>E1019 for a loop's variable (CheckLoopVariable), a const parameter written from then on (loopWritten).</summary>
    LoopVariableUse RefuseLoopVariable(Symbol refused, SyntaxToken after)
    {
        if (refused is ParameterSymbol parameter && PlainConst(parameter)) loopWritten.Add(parameter);
        Report(after, BindingErrors.ForVariableNotLocal);
        return LoopVariableUse.Refused;
    }

    /// <summary>A const parameter, [Ref] const among them, which dcc64 37.0 takes as one (BindAnonymousMethod); not const [Ref].</summary>
    static bool PlainConst(ParameterSymbol parameter) => parameter.Modifier == ParameterModifier.Const
        || parameter.Modifier == ParameterModifier.ConstRef && (parameter.Declaration is not ParameterSyntax syntax || !DeclaresRef(syntax.ModifierAttributes));

    /// <summary>
    /// The const parameters a for or a for-in loop has reported (E2064, E1019 in a routine inside theirs), which dcc64 37.0
    /// takes as written from then on, as value parameters: another loop over one, an assignment to one (IsVariable).
    /// </summary>
    readonly HashSet<ParameterSymbol> loopWritten = [];

    /// <summary>
    /// Whether a variable is declared absolute, over another variable or an address: the first name of its declaration, the
    /// others being variables of their own, as dcc64 37.0 declares them (Binder.cs' BindVariable).
    /// </summary>
    static bool IsAbsolute(VariableSymbol variable) =>
        variable.Declaration is VarDeclarationSyntax { InitializerToken: { } token, Names: [var first, ..] } && (token.Kind == SyntaxKind.AbsoluteKeyword || token.ContextualKind == SyntaxKind.AbsoluteKeyword)
        && first.Identifier.ValueText.Equals(variable.Name, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Delphi 10.3's <c>var X: T := V;</c> among statements: declared from the next statement to its block's end. Its value is
    /// checked against its type as an assignment's (CheckValueFor), where dcc64's reading has got to, the token after it:
    /// E2008, E2010, W1012, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Inline Variables' Initial Values Checked");
    /// a bracketed list, or a join of lists, given to a dynamic array is its elements, as an assignment's (BindJoinedElements).
    /// Where a constant's value is read after its = is missing (Binder.cs' BindInlineDeclarationValue), its variables are of
    /// <paramref name="container"/>, of the <paramref name="kind"/> its section's are, and a value after = (var V: T = 5) is
    /// bound for its own errors, E2008 at the token after it whatever its type, as dcc64 37.0 reports it (TO-DO-PAS "Native
    /// Pascal: An Inline Declaration Where a Constant's Value Is Wanted After Its Missing =, as dcc64", its probes).
    /// </summary>
    void BindInlineVariable(InlineVarStatementSyntax inlineVar, Scope scope, Symbol? container = null, VariableKind kind = VariableKind.Local)
    {
        TypeSymbol? type;
        // string[N] as an inline variable's type: dcc64 37.0 reads string indexed, E2016 at the ], after the length's own
        // errors, the variable a string (TO-DO-PAS "Native Pascal: E2016 for an Inline string[N] Variable"), the long
        // string under {$H-} too (TO-DO-PAS "Native Pascal: {$H-} and string, as dcc64 Gives Them").
        if (inlineVar.Type is StringTypeSyntax { Length: { } length, CloseBracket: { } close })
        {
            BindExpression(length, scope);
            Report(close, BindingErrors.ArrayTypeRequired);
            type = Types.String;
        }
        // A type missing where the names end without their colon (var V = 5, var V;) is Integer, as dcc64 37.0 types them
        // (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its probes).
        else if (inlineVar.Type is IdentifierNameSyntax { Identifier.IsMissing: true }) type = Types.Integer;
        else type = inlineVar.Type is null ? null : ResolveInlineType(inlineVar.Type, scope);
        if (inlineVar.Value is { } given && inlineVar.ColonEquals?.Kind == SyntaxKind.EqualsToken)
        {
            BindExpression(given, scope);
            if (NextToken(given) is { } after) Report(after, BindingErrors.IncompatibleTypesPlain);
        }
        else if (inlineVar.Value is { } statementValue && inlineVar.ColonEquals is { IsMissing: true })
        {
            // An = after the type among statements (var V: Integer = 5;), the parser's "':=' expected" at it: dcc64 37.0 reads
            // the value as an expression statement whose operator has no left operand, E2015 at its first token, then its
            // errors (an undeclared name's E2003 there left out) and E2014 after it, the variables of their type, two of them
            // without E2196 (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its
            // probes).
            var first = statementValue.FirstToken()!;
            Reading(At(first), () => Report(first, BindingErrors.OperatorNotApplicable));
            BindExpressionStatement(statementValue, scope);
        }
        else if (inlineVar.Value is { } initializer)
        {
            // Two or more given one value (var A, B := V, var A, B: T := V): dcc64 37.0's E2196 at the :=, the value bound for
            // its type alone, its own errors dropped, as dcc64 types the variables by it (TO-DO-PAS "Native Pascal: E2196 for
            // Inline Variables Initialized Together").
            bool together = inlineVar.Names.Count > 1;
            if (together)
            {
                if (inlineVar.ColonEquals is { } colonEquals) Report(colonEquals, BindingErrors.MultipleVariablesInitialized);
                else Report(initializer, BindingErrors.MultipleVariablesInitialized);
                quiet++;
            }
            var value = IsListJoin(initializer) && type is not null && TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray
                ? BindJoinedElements(initializer, type, scope) : BindGiven(initializer, type, scope);
            if (type is not null && !together) Reading(After(initializer), () => CheckValueFor(type, value, initializer, assigned: true));
            if (together) quiet--;
            // A value in error (a name no scope declares, an operation on one) gives an Integer, as dcc64 37.0 types it (var V
            // := Lost; then V := 'a' E2010 'Integer' and 'Char'; TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing
            // = and a Bare New, as dcc64", its probes).
            type ??= value.IsType ? null : value.IsError ? Types.Integer : value.Type;
        }
        foreach (var name in inlineVar.Names)
        {
            CheckInlineName(name.Identifier, scope);
            var symbol = new VariableSymbol(name.Identifier.ValueText, kind, inlineVar) { Container = container ?? scope.Routine, Type = type, IsInline = true };
            if (Declare(scope.Table!, symbol, name.Identifier)) compilation.Reference(name, symbol);
        }
        // A value a dot after a name no scope declares ends, the statements read on after it (Binder.Cuts.cs).
        if (inlineVar.Value is { } cutValue && inlineVar.ColonEquals is { IsMissing: false, Kind: SyntaxKind.ColonEqualsToken }) InlineValueCut(inlineVar, cutValue, scope);
    }

    /// <summary>
    /// A with statement's object as a scope: its type's members (a record's, an object's, a class's or an interface's) are
    /// searched before the names around it. E2018 where its type is known and none of these, or where it is a procedure's call
    /// (ProcedureValueOf); where it is not known, a name found nowhere in the statement is not reported.
    /// </summary>
    Scope WithScope(ExpressionSyntax target, Scope scope)
    {
        var info = BindExpression(target, scope);
        // A procedure's call or name, and a procedural value of a procedure, are no record's (E2018), one without its
        // arguments E2035, as dcc64 37.0 reports them (ProcedureValueOf).
        if (ProcedureValueOf(target, info) is not ProcedureValue.None and var procedure)
        {
            Reading(target, () => Report(target, procedure == ProcedureValue.NotEnough ? NotEnoughError(target, info) : BindingErrors.RecordObjectOrClassRequired));
            return new Scope(null, scope) { Opaque = true };
        }
        var type = info.Type;
        bool classOnly = info.IsType;
        if (type is { TypeKind: TypeKind.Pointer, ElementType: { } pointed }) type = pointed;
        if (type is { TypeKind: TypeKind.ClassReference, ElementType: { } classType }) (type, classOnly) = (classType, true);
        if (info.Unit is not null || type is null || type.TypeKind is TypeKind.Error or TypeKind.TypeParameter || HasUnknownAncestor(type))
            return new Scope(null, scope) { Opaque = true };
        if (type.TypeKind is TypeKind.Record or TypeKind.Class or TypeKind.Interface)
            return new MemberScope(type, scope) { With = target, WithClass = classOnly, HelperMembers = HelperMembersOf(type, scope) };
        // E2018 where dcc64 37.0's reading has got to, the token after the object.
        Reading(target, () => Report(target, BindingErrors.RecordObjectOrClassRequired));
        return new Scope(null, scope) { Opaque = true };
    }

    /// <summary>
    /// raise's exception: an object, a function's procedural value its call's; any other value is E2021, a class's name, a
    /// class reference, nil and an interface among them, a procedure's call too, and one without its arguments E2035, as dcc64
    /// 37.0 reports them (ProcedureValueOf; TO-DO-PAS "Native Pascal: A Procedure's Call in Assigned, High, with, raise, a
    /// Typecast and Exit"). Where its type is not known nothing is reported.
    /// </summary>
    void BindRaised(ExpressionSyntax exception, Scope scope)
    {
        var info = Called(exception, BindExpression(exception, scope));
        // Its errors where dcc64 37.0's reading has got to, the token after the exception.
        if (ProcedureValueOf(exception, info) is not ProcedureValue.None and var procedure)
            Reading(exception, () => Report(exception, procedure == ProcedureValue.NotEnough ? NotEnoughError(exception, info) : BindingErrors.ClassTypeRequired));
        else if (!info.IsError && info.Unit is null && (info.IsType || !IsOpenType(info.Type) && TypeRelations.Root(info.Type!).TypeKind != TypeKind.Class))
            Reading(exception, () => Report(exception, BindingErrors.ClassTypeRequired));
    }

    /// <summary>An exception handler, <c>on E: T do</c>: its type, and E declared for its filter and statement.</summary>
    void BindHandler(ExceptionHandlerSyntax handler, Scope scope)
    {
        // Its class's name warns of its hints twice, as a declaration's (Binder.Hints.cs).
        TypeSymbol type = null!;
        BindingTypeNames(TypeNames.Handler, () => type = ResolveType(handler.Type, scope));
        var inner = new Scope(new SymbolTable(), scope);
        if (handler.Identifier is { } name)
        {
            // The handler's variable, which the lowering finds through the handler (Lowerer.Exceptions.cs).
            var variable = new VariableSymbol(name.ValueText, VariableKind.Local, handler) { Container = scope.Routine, Type = type };
            inner.Table!.Add(variable);
            compilation.Reference(handler, variable);
        }
        // An exception filter (the dialect's when) is a condition, its handler's variable in scope.
        if (handler.Filter is not null) BindCondition(handler.Filter, inner);
        BindStatement(handler.Statement, inner);
    }

    // ----- Expressions -----

    /// <summary>An expression bound, its type and constant value recorded in the compilation (<see cref="PascalCompilation.GetType"/>).</summary>
    ExpressionInfo BindExpression(ExpressionSyntax expression, Scope scope) =>
        Recorded(expression, expression == cutName ? BindExpression(cutName.Name, scope) : BindExpressionCore(expression, scope));

    /// <summary>An expression's info as bound, recorded in the compilation (BindExpression; BindBinary's chains).</summary>
    ExpressionInfo Recorded(ExpressionSyntax expression, ExpressionInfo info)
    {
        // A unit's name where no dot follows it (U;, I := U + 1, @U, U.U): E2029 "'.' expected" at the token after it, as dcc64
        // 37.0 reads on for a member of the unit (TO-DO-PAS "Native Pascal: A Unit's Finalization and Initialization Called as
        // Procedures", its probes).
        if (info.Unit is not null && !(expression.Parent is MemberAccessExpressionSyntax access && access.Expression == expression))
        {
            if (TokensAfter(expression, 1) is [var next]) Report(next, (s, t) => AsterErrors.Expected(s, t, "'.'", DescribeToken(next)));
            return Failed;
        }
        if (!info.IsType && info.Unit is null) compilation.Record(expression, info.IsError ? null : info.Type, info.Value);
        return info;
    }

    /// <summary>
    /// A bracketed list's elements, each bound, a routine's name called (ElementCalled): its low and its high, the same for
    /// a single value, and its syntax. With <paramref name="uncalled"/>, a procedure's name that is not overloaded as an element
    /// or a range's low bound is left as it is written (PlainProcedureNamed), for UncalledProcedureInList.
    /// </summary>
    List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> BindSetElements(SetConstructorSyntax set, Scope scope, bool uncalled = false)
    {
        ExpressionInfo Bound(ExpressionSyntax bound)
        {
            var info = BindExpression(bound, scope);
            return uncalled && PlainProcedureNamed(bound, info) is not null ? info : ElementCalled(bound, info);
        }
        var elements = new List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)>();
        foreach (var element in set.Elements)
        {
            var (low, high) = element is RangeExpressionSyntax elementRange
                ? (Bound(elementRange.Low), ElementCalled(elementRange.High, BindExpression(elementRange.High, scope)))
                : (Bound(element), default);
            if (element is not RangeExpressionSyntax) high = low;
            elements.Add((low, high, element));
        }
        return elements;
    }

    /// <summary>
    /// Where a bracketed list stands, for what dcc64 37.0 makes of a procedure's name in it (UncalledProcedureInList; TO-DO-PAS
    /// "Native Pascal: A Procedure in a Bracketed List Beside Another List's Operator", its probes).
    /// </summary>
    enum ListPlace
    {
        /// <summary>Anywhere else: a procedure's name is its call, no value (ElementCalled, ProcedureCallInSet).</summary>
        Plain,
        /// <summary>The right operand of + - * of sets, not in parentheses (S := [1] + [P0], S - [P0], TakeS([1] + [P0])).</summary>
        Joined,
        /// <summary>in's right operand, or one of the lists of a join of lists by + alone that is (1 in [2, P0], 1 in [1] + [P0]).</summary>
        InList,
        /// <summary>The right operand of - or * of a list that is itself the right operand of in or of + - * (1 in [1] - [P0], [1] + [2] * [P0]).</summary>
        Untyped,
    }

    /// <summary>Whether a binary operator is in, or not in.</summary>
    static bool IsInOperator(BinaryExpressionSyntax binary) =>
        binary.OperatorToken.Kind == SyntaxKind.InKeyword || binary.SecondOperatorToken is { Kind: SyntaxKind.InKeyword };

    /// <summary>Whether a binary operator is + - or * (of sets, of numbers or of strings alike).</summary>
    static bool IsJoinOperator(BinaryExpressionSyntax binary) =>
        binary.SecondOperatorToken is null && binary.OperatorToken.Kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken;

    /// <summary>Whether an expression is a bracketed list, or + of such lists without parentheses ([1] + [2] + [P0]).</summary>
    static bool IsListSum(ExpressionSyntax expression) => expression switch
    {
        SetConstructorSyntax => true,
        BinaryExpressionSyntax { SecondOperatorToken: null, OperatorToken.Kind: SyntaxKind.PlusToken } sum => IsListSum(sum.Left) && IsListSum(sum.Right),
        _ => false,
    };

    /// <summary>
    /// Where a bracketed list stands (ListPlace), and for one of the lists of a sum of lists that is in's right operand, the
    /// leftmost list of that sum where it is not that one (<paramref name="first"/>), whose first element's type the list's
    /// elements are checked against, as dcc64 37.0 checks the sum as one list (1 in [1] + [P0] 'Integer' and 'Procedure').
    /// </summary>
    static ListPlace PlaceOf(SetConstructorSyntax list, out SetConstructorSyntax? first)
    {
        first = null;
        ExpressionSyntax top = list;
        while (top.Parent is BinaryExpressionSyntax { SecondOperatorToken: null, OperatorToken.Kind: SyntaxKind.PlusToken } sum && (sum.Left == top || sum.Right == top))
            top = sum;
        if (top.Parent is BinaryExpressionSyntax inside && IsInOperator(inside) && inside.Right == top && IsListSum(top))
        {
            var leftmost = JoinedLists(top)[0];
            if (leftmost != list) first = leftmost;
            return ListPlace.InList;
        }
        if (list.Parent is not BinaryExpressionSyntax joined || !IsJoinOperator(joined) || joined.Right != list) return ListPlace.Plain;
        if (joined.OperatorToken.Kind != SyntaxKind.PlusToken && joined.Left is SetConstructorSyntax && joined.Parent is BinaryExpressionSyntax outer
            && outer.Right == joined && (IsInOperator(outer) || IsJoinOperator(outer)))
            return ListPlace.Untyped;
        return ListPlace.Joined;
    }

    /// <summary>
    /// A procedure's name that is not overloaded, uncalled, in a bracketed list beside a set operator or in's (PlaceOf;
    /// BindSetElements with uncalled), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Procedure in a Bracketed List
    /// Beside Another List's Operator", its probes): as the first element or a range's low bound, E2001 at it (S := [1] + [P0],
    /// S := [1] + [P1], 1 in [P0, 2], 1 in [P0] + [1]); later, E2010 naming the first's type (ListTypeName) and the procedure
    /// as 'Procedure', a method too, the run-time library's by its name (PrecompiledName), at the element (S := [1] + [2,
    /// C.M0], 1 in [2, P0] 'Integer' and 'Procedure', CS := [Red] + [Green, P0] 'TColor', [1] + [2, Randomize] 'Randomize');
    /// in a list after the first of a sum that is in's right operand, the first list's first element's type is the first's
    /// (1 in [1] + [P0] 'Integer' and 'Procedure'), and a procedure's call there E2010 naming it as ProcedureCallInSet does
    /// (1 in [1] + [P0(), 2]). In a list of no type (ListPlace.Untyped) E2015 at its operator ([1] + [2] * [P0], 1 in [1] -
    /// [P0]). True where it reported one; where an element before the name has its own error, the names are called as
    /// elsewhere (ElementCalled), in <paramref name="elements"/>, and false.
    /// </summary>
    bool UncalledProcedureInList(SetConstructorSyntax list, List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements, ListPlace place,
        SetConstructorSyntax? firstList)
    {
        static ExpressionSyntax LowOf(ExpressionSyntax element) => element is RangeExpressionSyntax range ? range.Low : element;
        if (!elements.Exists(element => PlainProcedureNamed(LowOf(element.Syntax), element.Low) is not null || firstList is not null && element.Low.IsProcedureCall))
            return false;
        if (place == ListPlace.Untyped && list.Parent is BinaryExpressionSyntax untyped)
        {
            Reading(list, () => Report(untyped.OperatorToken, BindingErrors.OperatorNotApplicable));
            return true;
        }
        var first = firstList is null ? null : FirstListElementType(firstList);
        foreach (var (low, high, syntax) in elements)
        {
            var lowSyntax = LowOf(syntax);
            if (PlainProcedureNamed(lowSyntax, low) is { } procedure)
            {
                if (first is null) Report(lowSyntax, BindingErrors.OrdinalTypeRequired);
                else
                {
                    var (listType, named) = (ListTypeName(first), PrecompiledName(procedure) ?? "Procedure");
                    Report(syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, listType, named));
                }
                return true;
            }
            if (first is not null && firstList is not null && !low.IsError && low.IsProcedureCall)
            {
                var listType = ListTypeName(first);
                Report(syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, listType, ProcedureValueName));
                return true;
            }
            if (low.IsError || low.IsType || !IsOrdinalType(low.Type) || high.IsError) break;
            first ??= low.Type;
        }
        for (int i = 0; i < elements.Count; i++)
            if (LowOf(elements[i].Syntax) is var bound && PlainProcedureNamed(bound, elements[i].Low) is not null)
            {
                var called = ElementCalled(bound, elements[i].Low);
                elements[i] = (called, elements[i].Syntax is RangeExpressionSyntax ? elements[i].High : called, elements[i].Syntax);
            }
        return false;
    }

    /// <summary>
    /// The set of a bracketed list's bound elements: its constant where they all are constants, failed where one failed (a name
    /// reported undeclared taken as a value, UndeclaredBoundsTaken), or where one is in error and the list's checks stop there
    /// (<paramref name="stopAtMisfit"/>; BindRangedList).
    /// </summary>
    ExpressionInfo SetOf(List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements, bool stopAtMisfit = false)
    {
        elements = UndeclaredBoundsTaken(elements);
        bool constant = true, failed = false;
        foreach (var (low, high, _) in elements)
        {
            failed |= low.IsError || high.IsError;
            constant &= low.IsConstant && high.IsConstant;
        }
        if (failed) return Failed;
        if (constant) return FoldSet(elements, stopAtMisfit);
        // A procedure's call among them (ProcedureCallInSet): after an element of an ordinal type its E2010, failed; as the
        // first, a list of no type that is no value (IsProcedureCall), which its context reports: S := [P] E2010 the set's
        // type and 'Set' (CheckValueFor), 1 in [P] the value's type and the procedure's (Binder.Operators.cs, ProcedureOperand).
        switch (ProcedureCallInSet(elements.SelectMany(element => element.Syntax is RangeExpressionSyntax range
            ? new[] { (element.Low, range.Low, element.Syntax), (element.High, range.High, element.Syntax) } : new[] { (element.Low, element.Syntax, element.Syntax) })))
        {
            case true:
                return Failed;
            case false:
                return ExpressionInfo.OfValue(null) with { IsProcedureCall = true };
        }
        // [C, I], [J, C]: elements of ordinal types not compatible with the first's, E2010 at the element, a character type
        // named AnsiChar, as FoldSet reports constants' and dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: AnsiChar Named
        // in E2010 of in of Non-Constant Characters"); [V], [1, V]: a first element of another type E2001, a later one E2010
        // (ListBoundFits; TO-DO-PAS "Native Pascal: A Variant as a Set Element"). Nothing where a bound is a type's name or of
        // a type not known. After an element in error the later ones are checked too, and the list is what its context takes,
        // as dcc64 37.0 checks them (ListMisfit): after E2001 at the first a set of Integer, else a set of the first's type.
        TypeSymbol? elementType = null;
        bool untyped = false, misfit = false;
        foreach (var (low, high, syntax) in elements)
        {
            var (lowSyntax, highSyntax) = syntax is RangeExpressionSyntax range ? (range.Low, range.High) : (syntax, syntax);
            if (low.IsType || high.IsType || IsUnknownType(low.Type) || IsUnknownType(high.Type)) return untyped ? Failed : ExpressionInfo.Unknown;
            // A function's procedural value, which ListBoundFits checks as its call's result, marked as its call for the lowering
            // (Called), as dcc64 37.0 calls it (TO-DO-PAS "Native Pascal: A Function's Procedural Value in a Set Parameter's
            // List", its probes: S := [FV], 5 in [FV]).
            if (CallableResult(lowSyntax, low) is not null) Called(lowSyntax, low);
            if (highSyntax != lowSyntax && CallableResult(highSyntax, high) is not null) Called(highSyntax, high);
            if (ListBoundFits(ref elementType, low, lowSyntax, syntax) && ListBoundFits(ref elementType, high, highSyntax, syntax)) continue;
            if (variantBeforeIn > 0) return ExpressionInfo.Unknown;
            if (stopAtMisfit) return Failed;
            misfit = true;
            untyped |= ListMisfit(ref elementType);
        }
        return untyped ? ExpressionInfo.OfValue(UntypedListType) : misfit ? ExpressionInfo.OfValue(SetTypeOf(elementType)) : ExpressionInfo.Unknown;
    }

    /// <summary>
    /// A bracketed list's bound elements as a set's (SetOf), a name reported undeclared among them (Undeclared: its call, its
    /// index, it in parentheses too) taken as a value (UndeclaredBoundTaken), recorded so for the checks of the list's context
    /// (Binder.Operators.cs' ListElementType and FirstListElementType, CheckValueFor); the list itself where none is.
    /// </summary>
    List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> UndeclaredBoundsTaken(List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements)
    {
        if (!elements.Exists(element => element.Low.Type == undeclaredType || element.High.Type == undeclaredType)) return elements;
        TypeSymbol? listType = null;
        var taken = new List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)>(elements.Count);
        foreach (var (low, high, syntax) in elements)
        {
            var (lowSyntax, highSyntax) = syntax is RangeExpressionSyntax range ? (range.Low, range.High) : (syntax, syntax);
            var lowTaken = UndeclaredBoundTaken(lowSyntax, low, ref listType, record: true);
            taken.Add((lowTaken, highSyntax == lowSyntax ? lowTaken : UndeclaredBoundTaken(highSyntax, high, ref listType, record: true), syntax));
        }
        return taken;
    }

    /// <summary>
    /// A bound of a set's bracketed list, a name reported undeclared (Undeclared) taken as a value, as dcc64 37.0 takes it
    /// (TO-DO-PAS "Native Pascal: A Second Error Beside an Undeclared Name's Uses, as dcc64", its probes): as the list's first
    /// bound an Integer, which gives the list its type (Es := [Foo, ea] E2010 'Integer' and 'TE', E in [Foo] 'TE' and
    /// 'Integer', Es := [Foo] and TakeSet([Foo]) 'TS' and 'Set', CS := [Foo] 'TCs' and 'Set', CS := [Foo, 'a'] 'Integer' and
    /// 'AnsiChar', BS := [Foo] nothing), as a later bound of the type the first gives the list, which takes it ([ea, Foo],
    /// [ea..Foo], [Foo, Bar] a set of Integer): an ordinal's of 4 bytes or fewer, else Integer (ListBoundFits, ListMisfit).
    /// <paramref name="listType"/> is the list's type after the bounds before it; with <paramref name="record"/> the value
    /// taken is recorded at the bound.
    /// </summary>
    ExpressionInfo UndeclaredBoundTaken(ExpressionSyntax syntax, ExpressionInfo bound, ref TypeSymbol? listType, bool record)
    {
        if (bound.Type != undeclaredType)
        {
            listType ??= !bound.IsType && IsOrdinalType(bound.Type) && !(IsIntegerType(bound.Type) && Conversions.IntegerSizeAndSign(bound.Type!).Size == 8)
                ? bound.Type! : Types.Integer;
            return bound;
        }
        listType ??= Types.Integer;
        if (record) compilation.Record(syntax, listType, null);
        return ExpressionInfo.OfValue(listType);
    }

    /// <summary>
    /// The set a bracketed list is of where its checks stopped at an element in error (StopsAtMisfit), as dcc64 37.0 takes it
    /// for the operation it is the right operand of, whose error is then left out within 10 columns and counted (TO-DO-PAS
    /// "Native Pascal: Errors Counted Toward the Limit Beside a Set's Bracketed List, as dcc64", its probes: B := E in [J, ea],
    /// Es := Es + [J..ec] and Es := Es + [S] two errors or three toward the limit, B := E in [ea, J] one): a set of its first
    /// element's type, a name reported undeclared there an Integer; of Integer after E2001 at the first (UntypedListType).
    /// Null where an element is in error, a type's name, of a type not known or a procedure's call.
    /// </summary>
    TypeSymbol? MisfitListType(List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements)
    {
        static bool Unusable(ExpressionInfo bound) =>
            bound.Type != undeclaredType && (bound.IsError || bound.IsType || bound.IsProcedureCall || IsUnknownType(bound.Type));
        if (elements.Count == 0 || elements.Exists(element => Unusable(element.Low) || Unusable(element.High))) return null;
        var first = elements[0].Low;
        if (first.Type == undeclaredType) return SetTypeOf(Types.Integer);
        bool ordinal = IsOrdinalType(first.Type) && !(IsIntegerType(first.Type) && Conversions.IntegerSizeAndSign(first.Type!).Size == 8);
        return ordinal ? SetTypeOf(first.Type) : UntypedListType;
    }

    /// <summary>
    /// Whether dcc64 37.0 stops checking a bracketed list at its first element in error (SetOf), as it does for one that is
    /// the right operand of +, -, * or in, or -'s operand, not in parentheses (TO-DO-PAS "Native Pascal: A List's Elements
    /// Checked After Its First E2010", its probes: CS + ['a', 1, 2, 3, 4, 5, 6, 7] and C in [...] one E2010, CS = [...],
    /// CS + ([...]) and [...] + CS two, through its flood control).
    /// </summary>
    static bool StopsAtMisfit(SetConstructorSyntax list) => list.Parent switch
    {
        BinaryExpressionSyntax binary => binary.Right == list
            && binary.OperatorToken.Kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken or SyntaxKind.InKeyword,
        UnaryExpressionSyntax unary => unary.OperatorToken.Kind == SyntaxKind.MinusToken,
        _ => false,
    };

    ExpressionInfo BindExpressionCore(ExpressionSyntax expression, Scope scope)
    {
        switch (expression)
        {
            case LiteralExpressionSyntax literal:
                return BindLiteral(literal);
            case ControlCharacterSyntax control:
            {
                // ^H: the letter's upper case with bit 6 flipped, #8 (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Smaller Constructs").
                char letter = control.Letter.Text.Length == 1 ? control.Letter.Text[0] : 'A';
                if (letter >= 'a' && letter <= 'z') letter = (char)(letter - 32);
                return ExpressionInfo.Constant((char)(letter ^ 0x40), Types.Char);
            }
            case IdentifierNameSyntax identifier:
                var named = BindIdentifier(identifier, identifier.Identifier, scope, 0);
                // Pi, without parentheses, is a constant.
                if (named.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Pi }) return named with { Type = Types.Extended, Value = Math.PI };
                // Eof, Eoln, SeekEof and SeekEoln, without parentheses, are their calls of the console's Input, Booleans.
                if (named.Symbol is RoutineSymbol
                    { Intrinsic: Intrinsic.Eof or Intrinsic.Eoln or Intrinsic.SeekEof or Intrinsic.SeekEoln })
                    return named with { Type = Types.Boolean };
                if (named.Symbol is RoutineSymbol { Intrinsic: not (Intrinsic.None or Intrinsic.Fail) and var procedure } && SystemUnit.IsProcedure(procedure)
                    && IntrinsicArity(procedure).Min == 0)
                    return IntrinsicProcedureNamed(identifier, named, procedure);
                // SetLength, Insert and the other System procedures that need arguments, named without parentheses (Move is an
                // ordinary routine to dcc64 37.0: E2035, E2010 'TRec' and 'Move').
                if (named.Symbol is RoutineSymbol { Intrinsic: not (Intrinsic.None or Intrinsic.Fail or Intrinsic.Move) and var needing } && SystemUnit.IsProcedure(needing)
                    && !(identifier.Parent is InvocationExpressionSyntax call && call.Expression == identifier))
                    return IntrinsicProcedureWithoutArguments(identifier, named, needing, scope);
                // Length, SizeOf, Ord and the other System functions dcc64 37.0 compiles itself, named without the parentheses
                // they want (P := @Length, I := Ord, WriteLn(Chr); Binder.Calls.cs' FunctionWithoutArguments).
                if (named.Symbol is RoutineSymbol { Intrinsic: var function } && WithoutParentheses(function) is not null && NamedAlone(identifier))
                    return FunctionWithoutArguments(identifier, function);
                // Slice named without parentheses as a value (Take(Slice), I := Slice; Binder.Intrinsics.cs' SliceNamed).
                if (named.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Slice } && !CalledOrStatement(identifier)) return SliceNamed(identifier);
                if (named.Symbol is PropertySymbol { Parameters.Count: 0 } namedProperty) CheckPropertyRead(identifier, namedProperty);
                return named;
            case GenericNameSyntax generic:
                var genericInfo = BindIdentifier(generic, generic.Identifier, scope, generic.TypeArguments.Arguments.Count);
                return WithTypeArguments(genericInfo, [.. generic.TypeArguments.Arguments.Select(argument => ResolveType(argument, scope))], [.. generic.TypeArguments.Arguments], generic);
            case QualifiedNameSyntax qualified:
                return LookupName(qualified, scope) is { } qualifiedFound ? InfoOf(qualifiedFound, null) : Failed;
            case StringTypeSyntax or CodePageTypeSyntax or FileTypeSyntax { OfKeyword: null }:
                return new ExpressionInfo(null, ResolveType((TypeSyntax)expression, scope), true, null);
            case MemberAccessExpressionSyntax access:
                var member = BindMemberAccess(access, scope);
                // System.Length and the others so too (P := @System.Length).
                if (member.Symbol is RoutineSymbol { Intrinsic: var memberFunction } && WithoutParentheses(memberFunction) is not null && NamedAlone(access))
                    return FunctionWithoutArguments(access, memberFunction);
                if (member.Symbol is PropertySymbol { Parameters.Count: 0 } memberProperty) CheckPropertyRead(access, memberProperty);
                return member;
            case ParenthesizedExpressionSyntax parenthesized:
                var inside = BindExpression(parenthesized.Expression, scope);
                // A cut in it is dcc64 37.0's "')' expected" (Binder.Cuts.cs' ForceParenthesizedCut).
                ForceParenthesizedCut(parenthesized, scope);
                if (inside.IsType || inside.Unit is not null) return ExpressionInfo.OfValue(null);
                // (H) of a routine's name none of whose overloads is called without arguments: its call without them, E2250 for
                // overloads, E2035 for a routine that is not overloaded (NotEnoughError), wherever it is, as dcc64 37.0 calls
                // it, after @ and given to a procedural type too (TO-DO-PAS "Native Pascal: A Routine's Name in Parentheses
                // That Needs Arguments": I := (H), (H) + 1, TakeF((H)), @(H), (H)(5), (H).ToString).
                if (!inside.IsError && inside is { Candidates: { } calledRoutines, Symbol: RoutineSymbol { Intrinsic: Intrinsic.None } }
                    && parenthesized.Expression is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax
                    && calledRoutines.All(routine => RequiredParameters(routine) > 0))
                {
                    Reading(parenthesized, () => Report(parenthesized, NotEnoughError(parenthesized.Expression, inside)));
                    return Failed;
                }
                if (compilation.IsComputedUnsigned(parenthesized.Expression)) compilation.MarkComputedUnsigned(parenthesized);
                // (Q) of a procedure Q is its call, no value (ProcedureValueOf); (X) of an untyped parameter's value too, as dcc64
                // 37.0 takes it (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses Refused by the Binder, as dcc64", its
                // probes: TakeUntyped((X)) E2197, Integer((X)) E2089, SizeOf((X)) taken).
                return ExpressionInfo.OfValue(inside.Type) with
                {
                    Value = inside.Value,
                    TakenUnsigned = inside.TakenUnsigned,
                    IsProcedureCall = inside.IsProcedureCall || IsUntypedValue(inside)
                        || inside.Candidates is not null && ProcedureValueOf(parenthesized.Expression, inside, false) == ProcedureValue.NoValue,
                    ParenthesizedRoutines = inside.ParenthesizedRoutines
                        ?? (inside.Candidates is { } routineNames && WithoutParentheses(parenthesized.Expression) is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax ? routineNames : null),
                    // A conditional of the routine being bound named twice not called in parentheses either (ConditionalOfProcedures).
                    IsCallResult = inside.IsCallResult && WithoutParentheses(parenthesized.Expression) is ConditionalExpressionSyntax,
                };
            case InvocationExpressionSyntax invocation:
            {
                // A call dcc64 reads none of after a type's name in parentheses (Binder.Cuts.cs' ForcedTypeParenthesis).
                if (ForcedTypeParenthesis(invocation))
                {
                    quiet++;
                    BindInvocation(invocation, scope);
                    quiet--;
                    return Failed;
                }
                // A cut in an argument ends the call, its error after the call's own (Binder.Cuts.cs' ForceArgumentCut); so
                // does a token after its arguments that is no closing parenthesis, its errors there before its syntax
                // error (ForceCallClose, EndedCallAt).
                // A System routine's arguments read on past a semicolon taken as their comma (Binder.Cuts.cs' ForceCallClose):
                // its E2035 there after the checks of the arguments before it (Binder.Intrinsics.cs' ReportSeparatorsThrough);
                // where they end, still too few, the E2035 there before the syntax error (EndedCallAt).
                if (EndedCallAt(invocation) is { } ended) endedCalls.Add((invocation.Source!, ended));
                int reportedBefore = reportedCount;
                var called = BindInvocation(invocation, scope);
                if (ExtraArgumentAt(invocation) is { } extra) endedCalls.Add((invocation.Source!, extra));
                CountExtraArgument(invocation);
                ForceArgumentCut(invocation, scope);
                ForceCallClose(invocation, scope, reportedCount == reportedBefore);
                return called;
            }
            case IndexExpressionSyntax index:
                return BindIndex(index, scope);
            case DereferenceExpressionSyntax dereference:
                return Dereferenced(dereference, BindExpression(dereference.Expression, scope));
            case AddressOfExpressionSyntax address:
                return BindAddressOf(address, scope);
            case UnaryExpressionSyntax unary:
                return BoundUnary(unary, unary.Operand, BindExpression(unary.Operand, scope), After(unary.Operand), scope);
            case BinaryExpressionSyntax binary:
                return BindBinary(binary, scope);
            case SetConstructorSyntax set:
            {
                // A procedure's name beside a set operator or in's, uncalled (PlaceOf, UncalledProcedureInList); not after a
                // Variant's in, whose set's elements are not checked (variantBeforeIn).
                var place = PlaceOf(set, out var firstList);
                if (variantBeforeIn > 0) place = ListPlace.Plain;
                var elements = BindSetElements(set, scope, uncalled: place != ListPlace.Plain);
                if (place != ListPlace.Plain && UncalledProcedureInList(set, elements, place, firstList)) return Failed;
                var listed = SetOf(elements, StopsAtMisfit(set));
                // The right operand of +, -, * or in whose checks stopped at an element in error: of the set its first element
                // gives it, which the operation checks (MisfitListType); in error still beside a constant, where the two are
                // folded (S := ['a', 1] + ['b', 1] of a string the elements' E2010s alone).
                if (listed.IsError && set.Parent is BinaryExpressionSyntax operation && StopsAtMisfit(set) && MisfitListType(elements) is { } misfitType
                    && !(elements.TrueForAll(element => element.Low.IsConstant && element.High.IsConstant) && compilation.GetConstantValue(operation.Left) is not null))
                    return ExpressionInfo.OfValue(misfitType);
                return listed;
            }
            case RangeExpressionSyntax range:
                BindExpression(range.Low, scope);
                BindExpression(range.High, scope);
                return ExpressionInfo.Unknown;
            case InheritedExpressionSyntax inherited:
                return BindInherited(inherited, scope);
            case ConditionalExpressionSyntax conditional:
                return BindConditional(conditional, scope);
            case InlineDeclarationExpressionSyntax inline:
                // An inline var or const where an operand should be: dcc64 37.0 declares it as among statements (E2004 for a
                // local's name, the name taken after it) and gives no value, as a procedure's call (E2010 'procedure, untyped
                // pointer or untyped parameter', E2008, E2012, E2054); in a declaration's value it declares nothing here (TO-DO-PAS
                // "Native Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index List", its probes).
                // A statement read as an operand in a call's arguments after a bracket a System routine's arguments took (the
                // parser's ParseArgumentList): its errors at the token after it, and the call's there, before the parser's "','
                // or ')' expected" there, which dcc64 37.0 then leaves out (WriteLn(Abs(Length(S, 1] case I of 1: ; end;: E2054
                // alone; TO-DO-PAS "Native Pascal: The Parser's Last Forms After a Bracket, as dcc64", its probes; endedCalls).
                if (inline.Declaration is not (InlineVarStatementSyntax or InlineConstStatementSyntax) && inline.Parent is ArgumentSyntax
                    or BinaryExpressionSyntax { Parent: ArgumentSyntax } && inline.LastToken() is { IsMissing: false })
                    endedCalls.Add((inline.Source!, PositionAfter(inline)));
                if (inline.FirstAncestorOrSelf<StatementSyntax>() is not null) BindStatementItself(inline.Declaration, scope);
                else if (inline.Declaration is InlineVarStatementSyntax { } inlineVar)
                {
                    if (inlineVar.Type is not null) ResolveType(inlineVar.Type, scope);
                    if (inlineVar.Value is not null) BindExpression(inlineVar.Value, scope);
                }
                else if (inline.Declaration is InlineConstStatementSyntax { } inlineConst)
                {
                    if (inlineConst.Type is not null) ResolveType(inlineConst.Type, scope);
                    BindExpression(inlineConst.Value, scope);
                }
                return ExpressionInfo.OfValue(null) with { IsProcedureCall = true };
            case AnonymousMethodExpressionSyntax anonymous:
                BindAnonymousMethod(anonymous, scope);
                // One of a file result (E2024) is in error, so that nothing follows where it is given (no E2010), as dcc64 37.0
                // reports it (TO-DO-PAS "Native Pascal: E2002 and E2024 for a File Value Parameter and a File Result"); so is
                // one whose heading has a syntax error, its block bound all the same (TO-DO-PAS "Native Pascal: Binding Errors
                // After a Syntax Error in the Same Routine").
                return compilation.GetSymbol(anonymous) is RoutineSymbol { ReturnType: { } result } && TypeRelations.Root(result).TypeKind == TypeKind.File
                    || HeadingHasSyntaxError(anonymous) ? Failed : ExpressionInfo.Unknown;
            case ArrayConstantSyntax or RecordConstantSyntax:
                BindTypedValue(expression, scope, null);
                return ExpressionInfo.Unknown;
            case TypeSyntax type:
                return new ExpressionInfo(null, ResolveType(type, scope), true, null);
            default:
                return ExpressionInfo.Unknown;
        }
    }

    /// <summary>
    /// Delphi 13's if C then A else B, of the type ConditionalType gives it; never a constant, a constant condition's too, as
    /// dcc64 37.0 takes it (E2026 where a constant must be, no W1012 for W := if False then 1 else 300; TO-DO-PAS "Native
    /// Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes). A false value dcc64 does
    /// not take beside the true one (ConditionalMisfit) is E2010 naming both where its reading is at the token after it, the
    /// expression in error (TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a Semicolon, and Item 38's Older
    /// Cases, as dcc64", its probes: J := if B then 1 else 'a' E2010 'Integer' and 'Char' alone), before a syntax error there,
    /// counted as two errors.
    /// </summary>
    ExpressionInfo BindConditional(ConditionalExpressionSyntax conditional, Scope scope)
    {
        var condition = BindExpression(conditional.Condition, scope);
        var whenTrue = BindExpression(conditional.WhenTrue, scope);
        var whenFalse = BindExpression(conditional.WhenFalse, scope);
        if (ConditionalMisfit(conditional, whenTrue, whenFalse) is var (trueName, falseName))
        {
            // Before a syntax error at the token after the false value (WriteLn(if J = 1 then 2); then if B then J := 3;: the
            // value B after the skipped if, E2010, the call's "',' or ')' expected" at then left out; endedCalls).
            if (conditional.WhenFalse.LastToken() is { IsMissing: false }) endedCalls.Add((conditional.Source!, PositionAfter(conditional.WhenFalse)));
            // Two errors toward the limit of 100 (E2226; Binder.FoundMore), as dcc64 37.0 counts it (its probes: J := if B
            // then 1 else 'a' in each of many routines).
            Reading(conditional.WhenFalse, () => Report(conditional.WhenFalse, (s, t) =>
            {
                moreErrors[(s, t.Start, "E2010")] = 1;
                return BindingErrors.IncompatibleTypes(s, t, trueName, falseName);
            }));
            return Failed;
        }
        if (ConditionalOfProcedures(conditional, whenTrue, whenFalse, scope) is { } procedures) return procedures;
        if (condition.IsError) return Failed;
        // Both values a procedure's call: a procedure's call, which its context names (I := if B then P() else P() E2010
        // 'Integer' and 'procedure, untyped pointer or untyped parameter').
        if (whenTrue.IsProcedureCall && whenFalse.IsProcedureCall) return ExpressionInfo.OfValue(null) with { IsProcedureCall = true };
        return ConditionalType(conditional, whenTrue, whenFalse);
    }

    /// <summary>
    /// A conditional expression whose values are both a procedure's name alone (ProcedureNamedAlone), as dcc64 37.0 takes it
    /// (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket in Its Last Places, as dcc64", its probes): of one procedure
    /// that is not the routine being bound, E2008 where its reading is at the token after the false value, three errors toward
    /// the limit, the expression in error wherever it stands (I := if B then P else P, TakeI(if B then P else P), if (if B
    /// then P else P) then; I := if B then P else P in each of 60 lines, E2226 on the 34th); of two
    /// procedures, a pointer (I := if B then P else R E2010 'Integer' and 'Pointer'); of the routine being bound named twice,
    /// or a routine around it (BeingBound), a value of its procedural type, not called, which no other type takes (I := if
    /// B then R else R in R E2010 'Integer' and 'Procedure', in parentheses too, P := of a Pointer 'Pointer' and
    /// 'Procedure', a method's 'Procedure of object', if (…) then E2012, WriteLn(…) E2054), a nested routine's E2094
    /// (TO-DO-PAS "Native Pascal: What Follows a System Routine's Extra Argument Ended at a Bracket, Read as dcc64", its
    /// probes). Null for other values.
    /// </summary>
    ExpressionInfo? ConditionalOfProcedures(ConditionalExpressionSyntax conditional, ExpressionInfo whenTrue, ExpressionInfo whenFalse, Scope scope)
    {
        if (whenTrue.IsError || whenFalse.IsError || ProcedureNamedAlone(conditional.WhenTrue, whenTrue) is null
            || ProcedureNamedAlone(conditional.WhenFalse, whenFalse) is null
            || whenTrue.Symbol is not RoutineSymbol trueRoutine || whenFalse.Symbol is not RoutineSymbol falseRoutine)
            return null;
        if (trueRoutine != falseRoutine) return ExpressionInfo.OfValue(Types.Pointer);
        if (BeingBound(trueRoutine))
        {
            if (trueRoutine.Container is RoutineSymbol)
            {
                var name = trueRoutine.Name;
                Reading(conditional.WhenFalse, () => Report(conditional.WhenFalse, (s, t) => BindingErrors.LocalRoutineAssigned(s, t, name)));
                return Failed;
            }
            return ExpressionInfo.OfValue(new TypeSymbol("", TypeKind.Procedural, trueRoutine.Declaration)
            {
                Container = InCode(scope) ? CodeOwner(scope) : scope.Owner, Signature = trueRoutine, IsMethodPointer = IsMethodValue(trueRoutine),
            }) with { IsCallResult = true };
        }
        Reading(conditional.WhenFalse, () => Report(conditional.WhenFalse, (s, t) =>
        {
            moreErrors[(s, t.Start, "E2008")] = 2;
            return BindingErrors.IncompatibleTypesPlain(s, t);
        }));
        return Failed;
    }

    /// <summary>Whether a routine is the routine being bound or one its body is nested in (ConditionalOfProcedures).</summary>
    bool BeingBound(RoutineSymbol routine)
    {
        for (var around = routineBeingBound; around is not null; around = around.Container as RoutineSymbol)
            if (around == routine) return true;
        return false;
    }

    /// <summary>
    /// A conditional expression's value, as dcc64 37.0 types it (its probes, by E2010 naming it; TO-DO-PAS "Native Pascal: What
    /// Section 16, Items 38 and 50 Still List After an Error, as dcc64"): of two numbers of other types, or one of them an
    /// untyped constant (SummedConditional), their sum's, as + types it, with its warnings at the false value (J := if B then
    /// 1 else 2.5 'Double', W else J an Integer, J else Ca an Int64 after W1024, U64 else J after W1073, Sg else 1 'Double',
    /// Cu else 1 'Comp', named by RealKindOf); of a character constant before a string the string's ('a' else 'bc'); else the
    /// true value's (W else W a Byte, E else E an Extended, Ti else Ti of a TInt = type Integer).
    /// </summary>
    ExpressionInfo ConditionalType(ConditionalExpressionSyntax conditional, ExpressionInfo whenTrue, ExpressionInfo whenFalse)
    {
        if (whenTrue.Type is not { } trueType || whenFalse.Type is not { } falseType) return ExpressionInfo.OfValue(whenTrue.Type);
        var (a, b) = (TypeRelations.Root(trueType), TypeRelations.Root(falseType));
        if (a.TypeKind == TypeKind.Char && b.TypeKind == TypeKind.String && whenTrue.Value is not null) return ExpressionInfo.OfValue(falseType);
        if (!SummedConditional(conditional.WhenTrue, trueType, whenTrue.Value, conditional.WhenFalse, falseType, whenFalse.Value))
            return ExpressionInfo.OfValue(trueType);
        if (a.TypeKind != TypeKind.Integer || b.TypeKind != TypeKind.Integer)
            return ExpressionInfo.OfValue(a.Name == "Currency" && b.Name == "Currency" ? a : Types.Extended);
        var left = IntegerOperandOf(conditional.WhenTrue, whenTrue, trueType);
        var right = IntegerOperandOf(conditional.WhenFalse, whenFalse, falseType);
        var sum = IntegerOperation(SyntaxKind.PlusToken, left, right, null);
        bool besideSigned = left.IsUInt64 && !right.Unsigned || right.IsUInt64 && !left.Unsigned;
        if (sum.Type == Types.Int64 && besideSigned && !left.ComputedUnsigned && !right.ComputedUnsigned)
            Report(conditional.WhenFalse.LastToken()!, BindingErrors.SignedBesideUInt64);
        else if (sum.Type == Types.Int64 && !left.IsWide && !right.IsWide && (left.IsCardinal || right.IsCardinal))
            Report(conditional.WhenFalse.LastToken()!, BindingErrors.CombiningSignedAndUnsigned);
        return sum;
    }

    /// <summary>
    /// Whether dcc64 37.0 types a conditional expression as the sum of its values (ConditionalType, RealKindOf): two numbers
    /// of other types (an alias the type it names), or of one type where either is an untyped constant (if B then 1 else 2
    /// an Integer, 2.5 else 1.5 a Double).
    /// </summary>
    bool SummedConditional(ExpressionSyntax whenTrue, TypeSymbol? trueType, object? trueValue, ExpressionSyntax whenFalse,
        TypeSymbol? falseType, object? falseValue) =>
        trueType is not null && falseType is not null && TypeRelations.IsNumeric(trueType) && TypeRelations.IsNumeric(falseType)
        && (trueType != falseType || trueValue is not null && compilation.IsUntypedConstant(whenTrue)
            || falseValue is not null && compilation.IsUntypedConstant(whenFalse));

    /// <summary>SummedConditional of a bound conditional expression, its values' types and constants as the binder recorded them.</summary>
    bool SummedConditional(ConditionalExpressionSyntax conditional) =>
        SummedConditional(conditional.WhenTrue, compilation.GetType(conditional.WhenTrue), compilation.GetConstantValue(conditional.WhenTrue),
            conditional.WhenFalse, compilation.GetType(conditional.WhenFalse), compilation.GetConstantValue(conditional.WhenFalse));

    /// <summary>
    /// The names of a conditional expression's true and false values where dcc64 37.0 takes the false one not beside the true
    /// one (its probes, each pair both ways): a procedure's call beside a value ('procedure, untyped pointer or untyped
    /// parameter'), a Variant beside another type, a pointer beside a class, either beside a number, a character, a Boolean, an
    /// enumeration or a string (raise's object read as the false value: 'Integer' and 'TObject'), a number, a character, a
    /// Boolean and an enumeration beside another of these (two enumerations of different types too), a character variable
    /// before a string;
    /// null where it takes them (two numbers, an integer and a real too, a string before a character, a character constant
    /// before a string, nil beside a reference) or a value is in error, or a pair its probes have not shown.
    /// </summary>
    (string True, string False)? ConditionalMisfit(ConditionalExpressionSyntax conditional, ExpressionInfo whenTrue,
        ExpressionInfo whenFalse)
    {
        if (whenTrue.IsError || whenFalse.IsError || whenTrue.IsType || whenFalse.IsType) return null;
        // A procedure's name alone as one of the values, as ProcedureNamedAlone names it ('Procedure'), beside a value or a
        // procedure's call, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What Else
        // a System Routine's Extra Argument Leaves, as dcc64", its probes: J := if B then 1 else P 'Integer' and 'Procedure',
        // if B then P else WriteLn(1) 'Procedure' and 'procedure, untyped pointer or untyped parameter').
        string? trueProcedure = ProcedureNamedAlone(conditional.WhenTrue, whenTrue);
        string? falseProcedure = ProcedureNamedAlone(conditional.WhenFalse, whenFalse);
        if ((trueProcedure is null) != (falseProcedure is null))
        {
            string? trueName = trueProcedure ?? (whenTrue.IsProcedureCall ? ProcedureValueName
                : whenTrue.Type is null ? null : ValueTypeName(conditional.WhenTrue, whenTrue));
            string? falseName = falseProcedure ?? (whenFalse.IsProcedureCall ? ProcedureValueName
                : whenFalse.Type is null ? null : ValueTypeName(conditional.WhenFalse, whenFalse));
            return trueName is not null && falseName is not null ? (trueName, falseName) : null;
        }
        if (whenTrue.IsProcedureCall || whenFalse.IsProcedureCall)
        {
            if (whenTrue.IsProcedureCall && whenFalse.IsProcedureCall) return null;
            if (!whenTrue.IsProcedureCall && whenTrue.Type is null || !whenFalse.IsProcedureCall && whenFalse.Type is null)
                return null;
            return (whenTrue.IsProcedureCall ? ProcedureValueName : ValueTypeName(conditional.WhenTrue, whenTrue),
                whenFalse.IsProcedureCall ? ProcedureValueName : ValueTypeName(conditional.WhenFalse, whenFalse));
        }
        if (whenTrue.Type is not { } trueType || whenFalse.Type is not { } falseType) return null;
        char a = ConditionalKind(trueType), b = ConditionalKind(falseType);
        bool misfit = (a == 'V') != (b == 'V') && a != '?' && b != '?'
            || a == 'P' && b == 'C' || a == 'C' && b == 'P'
            || a is 'P' or 'C' && b is 'N' or 'H' or 'B' or 'E' or 'S' || a is 'N' or 'H' or 'B' or 'E' or 'S' && b is 'P' or 'C'
            || a is 'N' or 'H' or 'B' or 'E' && b is 'N' or 'H' or 'B' or 'E'
                && (a != b || a == 'E' && TypeRelations.Root(trueType) != TypeRelations.Root(falseType))
            || a is 'N' or 'B' or 'E' && b == 'S' || a == 'S' && b is 'N' or 'B' or 'E'
            || a == 'H' && b == 'S' && whenTrue.Value is null;
        return misfit ? (ValueTypeName(conditional.WhenTrue, whenTrue), ValueTypeName(conditional.WhenFalse, whenFalse)) : null;
    }

    /// <summary>
    /// A type's kind beside another in a conditional expression (ConditionalMisfit): 'N' a number (an integer, a real, a
    /// subrange of integers), 'H' a character, 'B' a Boolean, 'E' an enumeration, 'S' a string, 'V' a Variant, 'P' a
    /// pointer, 'C' a class, '?' another.
    /// </summary>
    static char ConditionalKind(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Subrange && root.BaseType is { } host) root = TypeRelations.Root(host);
        return root.TypeKind switch
        {
            TypeKind.Integer or TypeKind.Real => 'N',
            TypeKind.Char => 'H',
            TypeKind.Boolean => 'B',
            TypeKind.Enumeration => 'E',
            TypeKind.String => 'S',
            TypeKind.Variant => 'V',
            TypeKind.Pointer => 'P',
            TypeKind.Class => 'C',
            _ => '?',
        };
    }

    /// <summary>
    /// @X: a variable's address, a typed constant's, a parameter's (a const one's too, as Delphi's), a routine's (E2036 for
    /// others), of the type AddressType gives it. A method of its own, not a case of BindExpressionCore, so that its locals
    /// do not enlarge BindExpressionCore's frame, which each nested expression takes again.
    /// </summary>
    ExpressionInfo BindAddressOf(AddressOfExpressionSyntax address, Scope scope)
    {
        var addressed = BindExpression(address.Operand, scope);
        // @S of a resource string: its TResStringRec's address, a Pointer as any address is under {$T-}, which LoadResString
        // reads as a PResStringRec (Vcl.Buttons' BitBtnCaptions; TO-DO-PAS "Native Pascal: Delphi's Windows Units'
        // Assignments, Pointers and Lookups").
        if (addressed.Symbol is ConstantSymbol { IsResourceString: true }) return ExpressionInfo.OfValue(Types.Pointer);
        // @Length, @@Length: in error, its E2029 alone (Binder.Calls.cs' FunctionWithoutArguments).
        if (addressed.IsError && namedWithoutArguments.Contains(address.Operand)) return Failed;
        // @Eof, @WriteLn, @Pi and the other System routines whose address dcc64 37.0 takes not: E2036, @Fail E2078
        // (SystemRoutineAddressError).
        if (address.OperatorToken.Kind == SyntaxKind.AtToken && SystemRoutineAddressError(address.Operand, addressed) is { } systemError)
        {
            Reading(address.Operand, () => Report(address.Operand, systemError));
            return Failed;
        }
        // @M0 of an instance method where no object is: E2124 (MethodValueWithoutObject).
        if (address.Operand is not ParenthesizedExpressionSyntax && MethodValueWithoutObject(address.Operand, addressed) is { } withoutObject)
        {
            Report(address.Operand, withoutObject);
            return Failed;
        }
        // @(Q) of a routine's name in parentheses: its call, E2035, E2076 or E2036 (ParenthesizedRoutineError).
        if (ParenthesizedRoutineError(address.Operand, addressed) is { } called)
        {
            Report(address.Operand, called);
            return Failed;
        }
        // @O.Method: E2036 wherever it goes (MethodNamedThroughValue).
        if (MethodNamedThroughValue(address.Operand, addressed))
        {
            Report(address.Operand, BindingErrors.VariableRequired);
            return Failed;
        }
        // @@X: the address of a procedural variable's own place, which dcc64 37.0 takes of a place of a procedural type that is
        // no method reference (a variable, a parameter, a typed constant, a field, an element, P^, a property, Result); of a
        // routine's name (@@F0, SizeOf(@@F0), a constant's value), of another variable or value and of a method reference's
        // variable it is E2036, as below (TO-DO-PAS "Native Pascal: @@ of a Routine's Name, as dcc64", its probes).
        if (address.OperatorToken.Kind == SyntaxKind.AtAtToken && !addressed.IsError
            && !(addressed.Candidates is null && addressed.Type is { } held && TypeRelations.Root(held) is { TypeKind: TypeKind.Procedural, IsReference: false }))
        {
            Reading(address.Operand, () => Report(address.Operand, BindingErrors.VariableRequired));
            return Failed;
        }
        // @(GetP) of a function's procedural result in parentheses: the code it holds (ProceduralResultInParentheses).
        // E2036 where dcc64 37.0's reading has got to, the token after the operand.
        if (!addressed.IsError && addressed.Candidates is null && addressed.Symbol is not (ConstantSymbol { IsTyped: true } or ParameterSymbol or VariableSymbol { Overlays: not null })
            && !IsVariable(address.Operand, addressed) && !AddressableProperty(addressed) && !AddressableElement(address.Operand)
            && !ProceduralResultInParentheses(address.Operand, addressed))
            Reading(address.Operand, () => Report(address.Operand, BindingErrors.VariableRequired));
        // @Routine is a Pointer that converts to a procedural type as the routine's name does (P := @Show), under {$T-};
        // under {$T+} @X is a typed pointer, a routine's too, which no procedural type takes (AddressType).
        if (!addressed.IsError && addressed.Candidates is [var firstCandidate, ..])
            NotePartialAddressUse(firstCandidate, address);
        var addressType = AddressType(address, addressed, scope);
        return ExpressionInfo.OfValue(addressType) with { Candidates = addressed.IsError || addressType.IsTypedAddress ? null : addressed.Candidates };
    }

    /// <summary>
    /// @X's type, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: {$T+} and the Type of @X", its probes): under {$T-}
    /// ({$TYPEDADDRESS OFF}), Delphi's default, the untyped Pointer; under {$T+} a pointer of no name to X's type
    /// (TypeSymbol.IsTypedAddress), a procedural variable's code too (@F, as @@F), and a routine's code a pointer to a
    /// procedural type of the routine's own signature (@Proc, @TFoo.M, an overloaded routine's first), so that it is no
    /// Pointer that converts to a procedural type or to another typed pointer (PB := @I E2010 'PByte' and 'Pointer', F := @Proc
    /// E2010 'TF' and 'Pointer'), Take(@I) of overloads of Pointer and PInteger takes PInteger's (Conversions.Cost), and
    /// Infer(@I) twice makes two instances (InferredPointer). An untyped parameter's address and X in error are Pointer under
    /// both. The switch is the one in force where dcc64's reading has got to when it has read @X (SettingsAfter), whose
    /// {$POINTERMATH} the pointer takes too.
    /// </summary>
    TypeSymbol AddressType(AddressOfExpressionSyntax address, ExpressionInfo addressed, Scope scope)
    {
        var settings = SettingsAfter(address);
        if (!settings.IsOn('T') || addressed.IsError || addressed.IsType) return Types.Pointer;
        var container = InCode(scope) ? CodeOwner(scope) : scope.Owner;
        var target = addressed.Candidates is [var routine, ..]
            ? new TypeSymbol("", TypeKind.Procedural, routine.Declaration) { Container = container, Signature = routine }
            : addressed.Symbol is ParameterSymbol { Type: null } ? null : addressed.Type;
        if (target is null) return Types.Pointer;
        return new TypeSymbol("", TypeKind.Pointer, address)
        {
            Container = container, ElementType = target, PointerMath = settings.Option("POINTERMATH") is "ON", IsTypedAddress = true,
        };
    }

    /// <summary>
    /// X^: a pointer's element; E2017 for a value of another type, and for a name no scope declares (Undeclared: Missing^,
    /// Missing(1)^, (Missing)^), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2066, E2017 and E2014 After a Name
    /// Reported Undeclared"), where its reading has got to, the token after the ^ (TO-DO-PAS "Native Pascal: An Expression's
    /// Error on the Line of the Token After It").
    /// </summary>
    ExpressionInfo Dereferenced(DereferenceExpressionSyntax dereference, ExpressionInfo pointer)
    {
        if (pointer.IsError)
        {
            if (pointer.Type == undeclaredType) Reading(dereference, () => Report(dereference, BindingErrors.PointerTypeRequired));
            return Failed;
        }
        // X^ of an untyped parameter's value (IsUntypedValue) so too, as dcc64 37.0 reports it.
        if (IsUntypedValue(pointer))
        {
            Reading(dereference, () => Report(dereference, BindingErrors.PointerTypeRequired));
            return Failed;
        }
        if (pointer.IsType || IsUnknownType(pointer.Type)) return ExpressionInfo.Unknown;
        var pointerRoot = TypeRelations.Root(pointer.Type!);
        if (pointerRoot.TypeKind is TypeKind.Pointer) return ExpressionInfo.OfValue(pointerRoot.ElementType);
        if (pointerRoot.TypeKind is TypeKind.Variant) return ExpressionInfo.Unknown;
        Reading(dereference, () => Report(dereference, BindingErrors.PointerTypeRequired));
        return Failed;
    }

    /// <summary>
    /// A unary operator of its operand as bound (operandSyntax its syntax), its errors where dcc64's reading has got to, the
    /// token after its operand (end; Binder.cs, Flood). - and + of an operand in error an Integer, as dcc64 37.0 takes them
    /// (S := -Missing is E2010 'string' and 'Integer'); not of one nothing more.
    /// </summary>
    ExpressionInfo BoundUnary(UnaryExpressionSyntax unary, ExpressionSyntax operandSyntax, ExpressionInfo bound, ReadingPosition end, Scope scope)
    {
        var operand = Called(operandSyntax, bound);
        // Length's call of an argument it refuses (Binder.Intrinsics.cs' LengthRefused): E2015, as dcc64 37.0 reports it
        // (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as dcc64", its probes: -Length(Foo), not
        // Length(J)).
        if (operand.Type == lengthRefusedType)
        {
            Reading(end, () => Report(unary.OperatorToken, BindingErrors.OperatorNotApplicable));
            return Failed;
        }
        // A bracketed list in error is no Integer's (CS := -['a', 1, 2, 3, 4, 5, 6, 7] its element's E2010 alone; StopsAtMisfit).
        // not of a name reported undeclared is as the name is (Undeclared: not Foo = nil E2015, B := not Foo nothing; TO-DO-PAS
        // "Native Pascal: dcc64's Further Errors After an Undeclared Name in an Expression", its probes).
        if (operand.IsError)
            return unary.OperatorToken.Kind is SyntaxKind.MinusToken or SyntaxKind.PlusToken && constantWanted == 0 && !scope.InOpaqueScope()
                && operandSyntax is not SetConstructorSyntax ? ExpressionInfo.OfValue(Types.Integer)
                : unary.OperatorToken.Kind == SyntaxKind.NotKeyword && operand.Type == undeclaredType ? Undeclared : Failed;
        ExpressionInfo result = default;
        Reading(end, () => { result = operand.IsConstant ? FoldUnary(unary, operand) : TypeUnary(unary, operand); });
        return result;
    }

    /// <summary>
    /// A name a bare name finds, as dcc64 37.0 finds it after the code of its unit named it before (TO-DO-PAS "Compile VCL: The
    /// VCL's Errors in npas's Binding", its probes): a used unit's symbols, which the unit then knows the name for
    /// (UnitSymbol.NamesFromUsedUnits); and in a nested type's method, for an enclosing type's instance member it has no object
    /// for (E2124 otherwise, BareInstanceMember), the used units' symbols of a name the unit knows so (StyleServices in a method
    /// of Vcl.StdCtrls' TScrollBarStyleHook.TScrollWindow, Vcl.Themes' function, which the unit's code named before, not
    /// TStyleHook's instance method). Otherwise the symbols found.
    /// </summary>
    List<Symbol> NamedFromUsedUnit(SyntaxNode node, string name, List<Symbol> found, Scope scope)
    {
        if (UnitOf(scope) is not { } unit) return found;
        if (found[0].Container is UnitSymbol from && from != unit)
        {
            unit.NamesFromUsedUnits.Add(name);
            return found;
        }
        if (!unit.NamesFromUsedUnits.Contains(name) || !found.TrueForAll(symbol => BareInstanceMember(node, symbol) == NoObject.Enclosing)) return found;
        for (Scope? current = scope; current is not null; current = current.Parent)
            if (current is UsesScope uses) return uses.Lookup(name) ?? found;
        return found;
    }

    /// <summary>A name in an expression: the innermost scope's symbols by it, or a unit by it, or E2003 (Undeclared).</summary>
    ExpressionInfo BindIdentifier(SyntaxNode node, SyntaxToken identifier, Scope scope, int arity)
    {
        // A name the parser made up, without a diagnostic of its own where a statement ended a System routine's arguments
        // (Parser.ParseArgumentList): in error, nothing reported.
        if (identifier.IsMissing) return Failed;
        var name = identifier.ValueText;
        var found = scope.Lookup(name);
        // A generic type's name past nearer types of the name with other numbers of type parameters, and a name without
        // type arguments past nearer generic types of the name, as in LookupName.
        if (found is not null && found.Any(symbol => symbol is TypeSymbol) && !found.Any(symbol => symbol is TypeSymbol type && type.Arity == arity))
            found = scope.LookupArity(name, arity) ?? found;
        if (found is not null && scope.WithOf(name) is null) found = NamedFromUsedUnit(node, name, found, scope);
        if (found is not null)
        {
            var info = InfoOf(found, arity);
            // A with statement's object's member, which the lowering finds the object of (TO-DO-PAS "Native Pascal: with Statements").
            if (scope.WithOf(name) is { With: { } with } withScope)
            {
                compilation.ReferenceWith(node, with);
                // A constructor named bare in a with over a class or a class reference gives an object of the class, as C.Create does;
                // over a class reference of a C# class, NP0007 not yet, as R.Create (Binder.Views.cs).
                if (withScope.WithClass && info.Symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor } made)
                {
                    if (compilation.GetSymbol(with) is not TypeSymbol) CheckViewConstructor(node, made, withScope.Type);
                    info = new ExpressionInfo(info.Symbol, withScope.Type, false, null) { Candidates = info.Candidates };
                }
                // Over an object, a C# class's constructor or one of a class with a C# ancestor is called on an existing
                // object (with Obj do Create(…)), as Obj.Create: NP0007 not yet (Binder.Views.cs); a class's gives the object,
                // of the with's type, as Obj.Create does (OnObjectType).
                else if (info.Symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor } onObject)
                {
                    CheckViewConstructor(node, onObject, null);
                    if (OnObjectType(withScope.Type) is { } receiver) info = new ExpressionInfo(info.Symbol, receiver, false, null) { Candidates = info.Candidates };
                }
            }
            // A class's constructor named bare where Self is a class reference (a class method's, a routine's nested in one)
            // gives an object of Self's class, as Self.Create does: Result := Create, Create(N), with Create do, Create.Free
            // (TO-DO-PAS "Native Pascal: A Constructor Named Bare in a Class Method").
            else if (info.Symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor, Container: TypeSymbol declaring } && ClassOfSelf(scope) is { } selfClass
                && TypeRelations.DescendsFrom(selfClass, TypeRelations.Root(declaring)))
                info = new ExpressionInfo(info.Symbol, selfClass, false, null) { Candidates = info.Candidates };
            if (info.Symbol is not null)
            {
                compilation.Reference(node, info.Symbol);
                ReferenceOverloads(node, info);
                // A with statement's object's member is reached through its type (with THack(B) do FProtected).
                CheckVisibility(info.Symbol, scope.WithOf(name)?.Type, identifier, scope);
                // What an anonymous method cannot capture, as dcc64 reads the name (E2555).
                CheckCapture(node, info.Symbol);
                // Its hints; of overloads, the one a call chooses (ResolveAmong; Binder.Hints.cs). A variable's, a typed constant's
                // or a function's name before a dot (V.A, O.Free, P.A through a pointer, S.Length, G.A) twice, as dcc64 37.0 warns
                // of them; parenthesized or after its unit's name once (TO-DO-PAS "Native Pascal: The Diagnostics dcc64 Gives
                // Around a Generic Instance's SizeOf, absolute and Hint Directives, as dcc64", its probes).
                int times = node.Parent is MemberAccessExpressionSyntax dotted && dotted.Expression == node
                    && info.Symbol is VariableSymbol or ConstantSymbol or RoutineSymbol ? 2 : 1;
                if (info.Candidates is not { Count: > 1 }) WarnHints(found, info.Symbol, identifier, times, call: true);
            }
            // An instance field or property named bare where no object is, E2124 or E2233 in a class method, E2124 in a nested
            // type's method, where an instance method is E2124 too, called or not (BareInstanceMember; a class method's
            // instance method is E2076 called, InstanceMethodCalledThroughType, and E2124 as a value, MethodValueWithoutObject).
            var noObject = info.Symbol is { } member ? BareInstanceMember(node, member) : NoObject.None;
            if (noObject == NoObject.Enclosing || noObject == NoObject.ClassMethod && info.Symbol is FieldSymbol or PropertySymbol)
            {
                var memberName = info.Symbol!.Name;
                if (noObject == NoObject.ClassMethod && info.Symbol is PropertySymbol)
                    Report(identifier, (s, t) => BindingErrors.PropertyInaccessible(s, t, memberName));
                else Report(identifier, (s, t) => BindingErrors.InstanceMemberInaccessible(s, t, memberName));
                return Failed;
            }
            // A class property whose instance field is read or written where no object is: E2124 naming the field, where
            // dcc64's reading has got to, the token after the name.
            if (info.Symbol is PropertySymbol { IsClassProperty: true } classProperty
                && ClassPropertyFieldWithoutObject(node, classProperty, scope, null) is { } instanceField)
            {
                Reading(After(identifier), () => Report(identifier, (s, t) => BindingErrors.InstanceMemberInaccessible(s, t, instanceField.Name)));
                return Failed;
            }
            return info;
        }
        var unit = scope.LookupUnit(name);
        if (unit is not null)
        {
            compilation.Reference(node, unit);
            return new ExpressionInfo(unit, null, false, unit);
        }
        // &finalization: the finalization of a unit in scope, as dcc64 37.0 finds it (FinalizationIn).
        if (IsFinalization(identifier) && FinalizationIn(scope) is { } finalization)
        {
            compilation.Reference(node, finalization);
            return InfoOf([finalization], arity);
        }
        // A name reported undeclared once is not reported again where dcc64 knows it (Binder.cs, "Names no scope declares").
        if (scope.InOpaqueScope()) return Failed;
        // In an {$IF} after the final end., a name no scope declares is reported neither (BindConditionsAfterEnd).
        if (!IsUndeclared(name, scope) && !inConditionAfterEnd)
        {
            Report(identifier, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, name));
            DeclareUndeclared(name, scope);
        }
        if (!(node.Parent is MemberAccessExpressionSyntax access && access.Expression == node)) undeclaredNames++;
        return Undeclared;
    }

    /// <summary>What symbols found by a name are: the type of the arity asked (a type), a unit, routines (their common result), or a value's type.</summary>
    ExpressionInfo InfoOf(List<Symbol>? found, int? arity)
    {
        if (found is null || found.Count == 0) return ExpressionInfo.Unknown;
        if (found[0] is TypeSymbol)
        {
            TypeSymbol? type = null;
            foreach (var symbol in found)
                if (symbol is TypeSymbol t && (arity is null || t.Arity == arity)) { type = t; break; }
            type ??= (TypeSymbol)found[0];
            return new ExpressionInfo(type, type, true, null);
        }
        if (found[0] is UnitSymbol unit) return new ExpressionInfo(unit, null, false, unit);
        if (found[0] is RoutineSymbol first)
        {
            // A routine's name alone calls the overload without required parameters; its result is the name's type.
            var candidates = new List<RoutineSymbol>();
            foreach (var symbol in found)
                if (symbol is RoutineSymbol routine) candidates.Add(routine);
            // A C# class's view declares its own constructors, which C# does not inherit: the nearest class's alone, where the
            // first routine found is a view class's, a constructor or a method named Create beside its hidden one (File.Create;
            // CSharpViews.WriteMembers; the across draft's section 8.6, "Construction").
            if (first is { Container: TypeSymbol { Unit.View: not null } nearest })
                candidates.RemoveAll(routine => routine.RoutineKind == RoutineKind.Constructor && routine.Container != nearest);
            var result = ResultOf(first);
            foreach (var routine in candidates)
                if (ResultOf(routine) != result) result = null;
            foreach (var routine in candidates)
                if (RequiredParameters(routine) == 0) { result = ResultOf(routine); break; }
            return new ExpressionInfo(first, result, false, null) { Candidates = candidates };
        }
        // A true constant is a constant expression; a typed constant is a variable to the program.
        if (found[0] is ConstantSymbol { IsTyped: false, Value: { } value } constant)
            return new ExpressionInfo(constant, constant.Type, false, null) { Value = value };
        return new ExpressionInfo(found[0], TypeOf(found[0]), false, null);
    }

    /// <summary>
    /// A routine's name of several overloads: its group recorded for the lowering (PascalCompilation.GetOverloads), which
    /// chooses the name's call without parentheses and its procedural value among them, an ancestor's, a used unit's and a
    /// helper's too, where the name's symbol is the first overload found (TO-DO-PAS "Native Pascal: An Overloaded Routine
    /// Named Without Parentheses Where Its First Overload Takes Parameters").
    /// </summary>
    void ReferenceOverloads(SyntaxNode name, ExpressionInfo info)
    {
        if (info.Candidates is { Count: > 1 } overloads && info.Symbol is RoutineSymbol) compilation.ReferenceOverloads(name, overloads);
    }

    /// <summary>
    /// The type of a routine's call: its result's; an old-style object type's constructor's a Pointer, the object's address,
    /// nil where it fails (Fail), as dcc64 37.0 gives it (B := O.Init its E2010 naming 'Pointer').
    /// </summary>
    TypeSymbol? ResultOf(RoutineSymbol routine) =>
        routine.ReturnType ?? (routine is { RoutineKind: RoutineKind.Constructor, Container: TypeSymbol { IsObject: true } } ? Types.Pointer : null);

    static TypeSymbol? TypeOf(Symbol symbol) => symbol switch
    {
        VariableSymbol variable => variable.Type,
        FieldSymbol field => field.Type,
        ParameterSymbol parameter => parameter.Type,
        ConstantSymbol constant => constant.Type,
        PropertySymbol property => property.Type,
        RoutineSymbol routine => routine.ReturnType,
        _ => null,
    };

    /// <summary>
    /// Whether a value's type, or a type, has no members to name after it, which dcc64 37.0 reports as E2671 where no helper
    /// in scope extends the type and as E2003 where one does (its probes; TO-DO-PAS "Native Pascal: E2671 for a Member of an
    /// Untyped Pointer"): an integer, a character, a Boolean, a real, a string, a set, an array, a pointer (an untyped one's,
    /// P.X, B.F.X of a function's Pointer result, O.Init.X of an object constructor's call, nil.X; a typed one's to what is no
    /// record nor class, PI.X), a procedural value, a file, and an enumeration's value (E.X, E.eA; its type's name, TE.X, is
    /// E2003). Not a record, a class, an interface, a variant's, whose members are its dispatch's, nor a type parameter.
    /// </summary>
    static bool MemberlessValue(TypeSymbol type, bool isType) => TypeRelations.Root(type).TypeKind switch
    {
        TypeKind.Integer or TypeKind.Char or TypeKind.Boolean or TypeKind.Real or TypeKind.String or TypeKind.Set or TypeKind.Array
            or TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.Pointer or TypeKind.Procedural
            or TypeKind.File or TypeKind.Nil => true,
        TypeKind.Enumeration => !isType,
        _ => false,
    };

    /// <summary>
    /// X.Name: a unit-qualified name (<c>SysUtils.IntToStr</c>, <c>System.SysUtils.IntToStr</c>, where X's first name is
    /// declared nowhere else; a C# namespace's, <c>System.IO.&amp;File</c>, UnitMembers), a type's member (a class method, a
    /// nested type, an enumeration's member), or the member of a
    /// value of a record, class or interface (through a pointer or a class reference too). E2003 where the unit or type
    /// does not declare it; nothing where X's type is not known.
    /// </summary>
    ExpressionInfo BindMemberAccess(MemberAccessExpressionSyntax access, Scope scope)
    {
        var nameToken = IdentifierOf(access.Name);
        var name = nameToken.ValueText;
        int arity = access.Name is GenericNameSyntax generic ? generic.TypeArguments.Arguments.Count : 0;
        List<TypeSymbol> typeArguments = [];
        if (access.Name is GenericNameSyntax withArguments)
            foreach (var argument in withArguments.TypeArguments.Arguments) typeArguments.Add(ResolveType(argument, scope));

        ExpressionInfo left;
        if (DottedName(access.Expression) is { } dotted && scope.Lookup(dotted.First) is null && scope.LookupUnit(dotted.Name) is { } qualifier)
        {
            compilation.Reference(access.Expression, qualifier);
            left = new ExpressionInfo(qualifier, null, false, qualifier);
        }
        // A function's procedural value before a member's name: its result's member.
        else left = Called(access.Expression, BindExpression(access.Expression, scope));
        // A class reference type before a member's name (TFooClass.CM0) is its class, as dcc64 37.0 takes it (TO-DO-PAS
        // "Native Pascal: A Class-Reference Type Before a Member's Name", its probes): the class's members, a class method
        // called on the class, an instance method E2076 (InstanceMethodCalledThroughType), a constructor an object of the
        // class. Its name is bound to the class, which NamedThroughType and the lowering take as TFoo.CM0's.
        if (left.IsType && left.Type is { } namedType && TypeRelations.Root(namedType) is { TypeKind: TypeKind.ClassReference, ElementType: { } classOfReference }
            && TypeRelations.Root(classOfReference).TypeKind == TypeKind.Class)
        {
            compilation.Reference(access.Expression is MemberAccessExpressionSyntax qualified ? qualified.Name : access.Expression, classOfReference);
            left = new ExpressionInfo(classOfReference, classOfReference, true, null);
        }

        List<Symbol>? found;
        bool report;
        TypeSymbol? through = null;
        if (left.Unit is not null)
        {
            found = UnitMembers(left.Unit, name, scope);
            report = true;
            // U.finalization, the unit's finalization (FinalizationOf); U.U, a unit's name after its own, the unit again, as
            // dcc64 37.0 reads it (its '.' expected after it).
            if (found is null && IsFinalization(nameToken) && FinalizationOf(left.Unit, scope) is { } finalization) found = [finalization];
            else if (found is null && left.Unit.UnitKind == UnitKind.Unit && string.Equals(name, left.Unit.Name, StringComparison.OrdinalIgnoreCase))
            {
                compilation.Reference(access.Name, left.Unit);
                return new ExpressionInfo(left.Unit, null, false, left.Unit);
            }
        }
        else
        {
            var type = left.Type;
            if (!left.IsType)
            {
                if (type is { TypeKind: TypeKind.Pointer, ElementType: { TypeKind: TypeKind.Record or TypeKind.Class } pointed }) type = pointed;
                if (type is { TypeKind: TypeKind.ClassReference, ElementType: { } classType }) type = classType;
            }
            // P^.X of an untyped pointer's target, which has no type: E2671, as dcc64 37.0 reports it (MemberlessValue).
            if (type is null && !left.IsError && WithoutParentheses(access.Expression) is DereferenceExpressionSyntax dereference
                && compilation.GetType(dereference.Expression) is { } dereferenced && TypeRelations.Root(dereferenced) is { TypeKind: TypeKind.Pointer, ElementType: null })
            {
                Report(nameToken, BindingErrors.HelperTypeQualifier);
                return Failed;
            }
            // Pair(1, 2).F of a procedure's call, which gives no value: E2671 at the dot, as dcc64 37.0 reports it; as the target
            // of an assignment read from a cut on (Lost.Pair(1, 2).F := 3, Binder.Cuts.cs' cutName), E2066 at its := too (TO-DO-PAS
            // "Native Pascal: A Call or a Member After a Name Reported Undeclared", its probes).
            if (type is null && left.IsProcedureCall && !left.IsError)
            {
                Report(access.Dot, BindingErrors.HelperTypeQualifier);
                if (cutName is not null && access.Parent is AssignmentStatementSyntax assignment && assignment.Target == access)
                    Report(assignment.ColonEquals, BindingErrors.MissingOperatorOrSemicolon);
                return Failed;
            }
            // X.F of an untyped parameter's value (IsUntypedValue): E2671 at the dot, then E2066 at the name after it, as dcc64
            // 37.0 reports them (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses Refused by the Binder, as dcc64").
            if (IsUntypedValue(left))
            {
                Report(access.Dot, BindingErrors.HelperTypeQualifier);
                Report(nameToken, BindingErrors.MissingOperatorOrSemicolon);
                return Failed;
            }
            if (type is null) return ExpressionInfo.Unknown;
            if (type.TypeKind is TypeKind.Error) return Failed;
            // THelp.M of a helper's type, and IFoo.M of an interface's, which name no member: dcc64 37.0's E2671, whatever the
            // member (a helper's methods are named through the type it extends, TFoo.HM; TO-DO-PAS "Native Pascal: @ of a
            // Parenthesized Method and of a Helper's Method", "Native Pascal: A Helper's Method's Address as a Pointer").
            if (left.IsType && TypeRelations.Root(type).TypeKind is TypeKind.Helper or TypeKind.Interface)
            {
                Report(access.Expression, BindingErrors.HelperTypeQualifier);
                return Failed;
            }
            // string.X of the keyword string: dcc64 37.0's parser takes it only where a helper in scope extends string, as the
            // helper's member; else it is E2029 at the dot, '(' expected, as for a typecast, the statement's other errors left
            // out (TO-DO-PAS "Native Pascal: string.X Refused by the Parser as dcc64's"; a helper of AnsiString does not count).
            // So is file.X of the keyword file, a helper of file its member (TO-DO-PAS "Native Pascal: The file Keyword in an
            // Expression").
            if (left.IsType && access.Expression is StringTypeSyntax or FileTypeSyntax && !HelpersInScope(scope).Exists(helper => Extends(helper, type)))
            {
                Report(access.Dot, (s, t) => AsterErrors.Expected(s, t, "'('", "'.'"));
                return Failed;
            }
            // A dynamic array type's Create (TIntegers.Create(1, 2, 3)), as Delphi's: an array of the call's arguments
            // (TO-DO-PAS "Native Pascal: A Dynamic Array Type's Create and String Literals as PChar"); without a call, an
            // empty one.
            if (left.IsType && TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray && string.Equals(name, "Create", StringComparison.OrdinalIgnoreCase)
                && FindMember(type, name, scope) is null)
            {
                compilation.MarkArrayCreation(access);
                return new ExpressionInfo(null, type, false, null) { IsArrayCreate = true };
            }
            if (type.TypeKind == TypeKind.TypeParameter)
            {
                // A type parameter's members: its class constraint's (TObject's for class and constructor), then its
                // interfaces' (Binder.Generics.cs). Of the constructor constraint without a class one, only Create named on
                // the type, TObject's: T.ClassName and a value's X.Free are E2003, as dcc64 37.0 finds them (TO-DO-PAS
                // "Native Pascal: T.Create of a Type Parameter With the constructor Constraint Given Integer", its probes).
                var constraint = type.BaseType ?? ((type.Constraints & (TypeConstraints.Class | TypeConstraints.Constructor)) != 0
                    && SystemType("TObject") is { TypeKind: TypeKind.Class } root ? root : null);
                if (type.BaseType is null && (type.Constraints & (TypeConstraints.Class | TypeConstraints.Constructor)) == TypeConstraints.Constructor
                    && !(left.IsType && string.Equals(name, "Create", StringComparison.OrdinalIgnoreCase)))
                    constraint = null;
                found = (constraint is not null ? FindMember(constraint, name, scope) : null)
                    ?? type.Interfaces.Select(listed => FindMember(listed, name, scope)).FirstOrDefault(members => members is not null);
                through = constraint;
                report = true;
            }
            else
            {
                found = FindMember(type, name, scope);
                through = type;
                // E.eA of an enumeration's value names no element of it, as dcc64 37.0 takes it (MemberlessValue); its
                // type's name does (TE.eA).
                if (!left.IsType && found is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Enumeration } enumeration
                    && found.TrueForAll(symbol => symbol is ConstantSymbol constant && enumeration.EnumMembers.Contains(constant)))
                    found = null;
                report = (type.TypeKind is TypeKind.Record or TypeKind.Class or TypeKind.Interface || type.TypeKind == TypeKind.Enumeration && left.IsType)
                    && type.Members is not null && !HasUnknownAncestor(type);
            }
        }
        if (found is null)
        {
            if (report) Report(nameToken, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, name));
            // A member of a value or a type that has none (MemberlessValue): a value's E2003 where a helper in scope extends its
            // type, else E2671; a type's E2671 whatever its helpers (Integer.Gone, string.Gone beside SysUtils' TStringHelper),
            // as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: string.X Refused by the Parser as dcc64's").
            else if (left.Unit is null && left.Type is { } plain && MemberlessValue(plain, left.IsType))
            {
                if (!left.IsType && HelpersInScope(scope).Exists(helper => Extends(helper, plain))) Report(nameToken, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, name));
                else
                {
                    Report(nameToken, BindingErrors.HelperTypeQualifier);
                    // A value's, which ends a loop's variable (ForceVariableCut).
                    if (!left.IsType) memberless.Add(access);
                }
            }
            return Failed;
        }
        found = Reachable(found, through, scope, !left.IsType);
        var info = InfoOf(found, arity);
        if (access.Name is GenericNameSyntax genericName) info = WithTypeArguments(info, typeArguments, [.. genericName.TypeArguments.Arguments], access.Name);
        if (info.Symbol is not null)
        {
            compilation.Reference(access.Name, info.Symbol);
            ReferenceOverloads(access.Name, info);
            CheckVisibility(info.Symbol, through, nameToken, scope, !left.IsType);
            // Its hints; of overloads, the one a call chooses (ResolveAmong; Binder.Hints.cs).
            if (info.Candidates is not { Count: > 1 }) WarnHints(found, info.Symbol, nameToken, MemberWarnings(left, info.Symbol), call: true);
            // What Pascal cannot use of a C# library's view: NP0007 where it is referenced, and nothing more of it; a routine's
            // name without parentheses calls its overload without required parameters (InfoOf).
            if (info.Symbol is not RoutineSymbol && compilation.NotUsableIn(nameToken.Source, info.Symbol) is not null) return Failed;
            if (info.Candidates is { } named && access.Parent is not InvocationExpressionSyntax) CheckParameterless(named, access.Name);
        }
        // A true constant each instance of a generic type gives, named through a closed instance (TBox<Integer>.RC, B.RS of a
        // TBox<Integer>): that instance's constant (ClosedInstanceConstant).
        if (info.Symbol is ConstantSymbol { IsByInstance: true } byInstance && left.Unit is null && ClosedInstanceConstant(byInstance, through) is { } closed)
            info = info with { Type = closed.Type, Value = closed.Value };
        // An instance field or property named through a class reference's value (C.X, Self.X in a class method: E2124 and
        // E2233) or through its type (TFoo.X, TFooClass.X, TRec.X, SizeOf(TRec.X): E2096 and E2233), as dcc64 37.0 reports
        // them (TO-DO-PAS "Native Pascal: E2124 and E2233 for Instance Members Where No Object Is" and "Native Pascal: E2096
        // and E2233 for Instance Fields and Properties Named Through Their Class"). A method's are E2076 called
        // (InstanceMethodCalledThroughType) and E2124 or E2010 as a value (MethodValueWithoutObject, ProceduralValueError).
        if (info.Symbol is FieldSymbol or PropertySymbol && IsInstanceMember(info.Symbol) && left.Unit is null
            && (left.IsType || left.Type is { } namedThrough && TypeRelations.Root(namedThrough).TypeKind == TypeKind.ClassReference))
        {
            var memberName = info.Symbol.Name;
            if (info.Symbol is PropertySymbol) Report(nameToken, (s, t) => BindingErrors.PropertyInaccessible(s, t, memberName));
            else if (left.IsType) Report(nameToken, BindingErrors.MethodIdentifierExpected);
            else Report(nameToken, (s, t) => BindingErrors.InstanceMemberInaccessible(s, t, memberName));
            return Failed;
        }
        // A class property whose instance field is read or written through a type or a class reference's value (TA.C1,
        // Self.C1 in a class method): E2124 naming the field, where dcc64's reading has got to, the token after the name
        // (ClassPropertyFieldWithoutObject).
        if (info.Symbol is PropertySymbol { IsClassProperty: true } classProperty && left.Unit is null
            && ClassPropertyFieldWithoutObject(access, classProperty, scope,
                !left.IsType && !(left.Type is { } throughType && TypeRelations.Root(throughType).TypeKind == TypeKind.ClassReference)) is { } instanceField)
        {
            Reading(After(nameToken), () => Report(nameToken, (s, t) => BindingErrors.InstanceMemberInaccessible(s, t, instanceField.Name)));
            return Failed;
        }
        // A constructor called through its class (TFoo.Create) gives an object of the class; of a C# abstract class, NP0007.
        if (left.IsType && info.Symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor })
        {
            // Through a type parameter without the constructor constraint (T.Create, T.Make(1) of T: class or T: TFoo): E2568,
            // as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: T.Create of a Type Parameter With the constructor Constraint
            // Given Integer", its probes).
            if (left.Type is { TypeKind: TypeKind.TypeParameter } parameter && !parameter.Constraints.HasFlag(TypeConstraints.Constructor))
            {
                Report(nameToken, BindingErrors.NewInstanceWithoutConstructor);
                return Failed;
            }
            if (left.Type is { } made) CheckAbstractConstruction(access.Name, made);
            return new ExpressionInfo(info.Symbol, left.Type, false, null) { Candidates = info.Candidates };
        }
        // Through a class reference (C.Create), an object of the class it refers to; of a C# class, NP0007 not yet.
        if (!left.IsType && left.Type is { } referenceType && TypeRelations.Root(referenceType) is { TypeKind: TypeKind.ClassReference, ElementType: { } referenced }
            && info.Symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor } throughReference)
        {
            CheckViewConstructor(access.Name, throughReference, referenced);
            return new ExpressionInfo(info.Symbol, referenced, false, null) { Candidates = info.Candidates };
        }
        if (!left.IsType && left.Unit is null && info.Symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor } onObject)
        {
            // A C# class's constructor, or one of a class with a C# ancestor, called on an existing object (Obj.Create): NP0007 not
            // yet; on Self (Self.Create), the constructor's call of it where its class has a C# ancestor (Binder.Views.cs' CheckConstruction).
            if (compilation.GetSymbol(access.Expression) is not VariableSymbol { VariableKind: VariableKind.Self })
                CheckViewConstructor(access.Name, onObject, null);
            // A class's constructor called on an object (O.Create, TC(O).Create, F.Create) gives the object, of the type of what it
            // is called on (D.Create of a TDerived D whose Create TBase declares is a TDerived), as dcc64 37.0 gives it (TO-DO-PAS
            // "Native Pascal: A Constructor Called on an Object as a Value, as dcc64").
            if (OnObjectType(left.Type) is { } receiver) return new ExpressionInfo(info.Symbol, receiver, false, null) { Candidates = info.Candidates };
        }
        return info;
    }

    /// <summary>
    /// The type of a class's constructor called on an object whose type is <paramref name="receiver"/> (Obj.Create, with Obj do
    /// Create): that class type, the object being its value; null for any other (an old-style object type's), which gives none.
    /// </summary>
    static TypeSymbol? OnObjectType(TypeSymbol? receiver) =>
        receiver is not null && TypeRelations.Root(receiver) is { TypeKind: TypeKind.Class, IsObject: false } ? receiver : null;

    /// <summary>A chain of identifiers (<c>System.SysUtils</c>) as one dotted name with its first identifier; null for anything else.</summary>
    static (string Name, string First)? DottedName(ExpressionSyntax expression)
    {
        switch (expression)
        {
            case IdentifierNameSyntax identifier:
                return (identifier.Identifier.ValueText, identifier.Identifier.ValueText);
            case MemberAccessExpressionSyntax { Name: IdentifierNameSyntax right } access when DottedName(access.Expression) is { } left:
                return (left.Name + "." + right.Identifier.ValueText, left.First);
            default:
                return null;
        }
    }

    /// <summary>
    /// A type's members by a name as a value or a type names them (TO-DO-PAS "Native Pascal: Helpers"): from the type up its
    /// ancestors, at each the members of the nearest helper in scope that extends it (HelpersInScope's order), with those
    /// of the helpers it descends from, before its own; so a helper's member is found before its type's own of that name,
    /// and a class's helper before its ancestor's, and a member only a farther helper of the type gives is not found
    /// (E2003), as dcc64 37.0 applies one helper to a type (TO-DO-PAS "Native Pascal: Two Class Helpers of One Class in
    /// Scope"). Methods all declared
    /// overload do not hide their ancestors' methods of the name, as in Delphi (TStrings.Equals(TStrings) beside
    /// TObject.Equals, TO-DO-PAS "Native Pascal: The Run-Time Library"): those join them as overloads, but for the ones of
    /// a signature a nearer method has, which that one overrides or hides, until a type's are not all overload. Without a
    /// scope (a declaration's own lookups), the type's members, then any helper's.
    /// </summary>
    List<Symbol>? FindMember(TypeSymbol type, string name, Scope? scope = null)
    {
        if (scope is not null) return FindMemberAmong(type, name, HelpersInScope(scope));
        var found = Members.Find(type, name);
        if (found is not null) return found;
        foreach (var helper in compilation.Helpers)
        {
            for (var extended = type; extended is not null; extended = extended.TypeKind == TypeKind.Class ? extended.BaseType : null)
            {
                if (helper.ElementType != extended) continue;
                found = Members.Find(helper, name);
                if (found is not null) return found;
            }
        }
        return null;
    }

    /// <summary>FindMember of a scope's helpers, HelpersInScope's, the nearest first: at each type the nearest that extends it.</summary>
    List<Symbol>? FindMemberAmong(TypeSymbol type, string name, List<TypeSymbol> helpers)
    {
        List<Symbol>? overloads = null;
        int guard = 0;
        for (TypeSymbol? current = type; current is not null && guard < 256; guard++)
        {
            var extending = current;
            var fromHelpers = helpers.Find(helper => Extends(helper, extending)) is { } nearest ? Members.Find(nearest, name) : null;
            if ((fromHelpers ?? current.Members?.Find(name)) is { } named)
            {
                bool overloaded = named.TrueForAll(member => member is RoutineSymbol { IsOverload: true });
                if (overloads is null)
                {
                    if (!overloaded) return named;
                    overloads = [.. named];
                }
                else
                {
                    foreach (var member in named)
                        if (member is RoutineSymbol routine
                            && !overloads.Any(nearer => nearer is RoutineSymbol near && TypeRelations.SameSignature(near, routine)))
                            overloads.Add(member);
                    if (!overloaded) return overloads;
                }
            }
            if (current.TypeKind is not (TypeKind.Class or TypeKind.Interface) && !current.IsObject) break;
            current = current.BaseType;
        }
        return overloads;
    }

    /// <summary>Whether a class's or interface's ancestry has a type that could not be bound, whose members are then not known.</summary>
    static bool HasUnknownAncestor(TypeSymbol type)
    {
        int guard = 0;
        for (var current = type; current is not null && guard < 256; current = current.BaseType, guard++)
            if (current.TypeKind == TypeKind.Error || current.IsForward) return true;
        return false;
    }

    /// <summary>
    /// A call or a typecast: a type's typecast (E2089), a System routine's call (folded where it is a constant's), a
    /// routine's call with its overload chosen (Binder.Calls.cs), a procedural value's call.
    /// </summary>
    ExpressionInfo BindInvocation(InvocationExpressionSyntax invocation, Scope scope)
    {
        var callee = BindExpression(invocation.Expression, scope);
        // K(Z) of a true or a typed constant that is no procedural value: dcc64 37.0's E2066 at the parenthesis, which it reads
        // as an operand after the name, its operator missing (TO-DO-PAS "Native Pascal: A True Constant's Name Called in a
        // Statement, E2066 as dcc64", its probes: K(Z); then E2014 'Integer', S(1) of a string, T(1) of a typed constant):
        // forced there (ParseOptions.OperandAfterOperand), the second parse's operation bound as one after a literal's
        // (Parser.ParseBinaryRest, BoundBinary).
        if (callee.Symbol is ConstantSymbol && !callee.IsType && !callee.IsError && callee.Type is { } constantType
            && TypeRelations.Root(constantType).TypeKind is not (TypeKind.Procedural or TypeKind.ClassReference or TypeKind.Error))
        {
            compilation.ForceError(invocation.Arguments.OpenParen, ParseOptions.OperandAfterOperand);
            return Failed;
        }
        // X() of an untyped parameter's value: dcc64 37.0's E2066 at the parentheses, which it reads as an operand after X, as
        // after Fail (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses Refused by the Binder, as dcc64", its probes).
        if (IsUntypedValue(callee))
        {
            Report(invocation.Arguments, AsterErrors.MissingOperatorOrSemicolon);
            return Failed;
        }
        // New and Dispose of a pointer to an object type with a constructor's or a destructor's call (Binder.Objects.cs).
        if (callee.Symbol is RoutineSymbol { Intrinsic: var newOrDispose } && newOrDispose is Intrinsic.New or Intrinsic.Dispose
            && invocation.Arguments.Arguments.Count == 2 && BindObjectNewOrDispose(invocation, newOrDispose, scope) is { } made)
            return made;
        // Length, High and Low of a bracketed list or a join of lists, a constant of its elements' count (Binder.Intrinsics.cs).
        if (callee.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Length or Intrinsic.High or Intrinsic.Low } counting && !callee.IsType
            && invocation.Arguments.Arguments.Count == 1 && invocation.Arguments.Arguments[0] is { Width: null, Expression: var counted }
            && ListCount(counting.Intrinsic, counted, scope) is { } count)
            return count;
        // Concat of bracketed lists alone given to no dynamic array, a set of their elements (Binder.Intrinsics.cs).
        if (callee.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Concat } && !callee.IsType && !listConcats.ContainsKey(invocation)
            && ListConcatSet(invocation, scope) is { } concatenated)
            return concatenated;
        bool routine = callee.Symbol is RoutineSymbol { Intrinsic: Intrinsic.None } && callee.Candidates is not null;
        bool procedural = !callee.IsType && !routine && callee.Type is { TypeKind: TypeKind.Procedural };
        // The arguments beyond the most parameters the routines have are bound without their diagnostics (E2034, ResolveCall).
        int reported = routine ? CalleeName(invocation.Expression) is null ? int.MaxValue : MostParameters(callee.Candidates!) : procedural && callee.Type!.Signature is { } called ? called.Parameters.Count : int.MaxValue;
        // Concat's bracketed list too, an array's elements where it joins dynamic arrays (Binder.Intrinsics.cs' ConcatArrayType),
        // and Insert's, the elements it inserts in a dynamic array, not a set (Insert([V], DA, 0), Insert(['ab'], SA, 0)).
        bool concat = callee.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Concat or Intrinsic.Insert };
        // A join of bracketed lists given to a dynamic array by each routine, its elements ([1] + [2]; DynamicArrayAt).
        Func<int, TypeSymbol?>? arrayAt = routine ? index => DynamicArrayAt(callee.Candidates!, index)
            : procedural && callee.Type!.Signature is { } taking ? index => DynamicArrayAt([taking], index) : null;
        // A call given to an open array parameter by each routine, where Slice is taken (Binder.Intrinsics.cs' BindSlice).
        if (routine) MarkOpenArrayArguments(invocation, callee.Candidates!);
        else if (procedural && callee.Type!.Signature is { } opened) MarkOpenArrayArguments(invocation, [opened]);
        // Insert's list of lists given to an array of dynamic arrays, each the element array's elements (InsertListInto).
        var listInto = callee.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Insert } && !callee.IsType ? InsertListInto(invocation, scope) : null;
        var arguments = BindArguments(invocation, scope, routine || procedural || concat, reported, arrayAt,
            joinsAsLists: callee.Symbol is RoutineSymbol { Intrinsic: Intrinsic.Concat }, listInto: listInto);
        // The arguments' own diagnostics, held (BindArguments): a routine's or a procedural value's call reports them with its
        // checks (ResolveCall), a System routine's with its own (BindIntrinsicCall), anything else now.
        bool intrinsicCall = callee.Symbol is RoutineSymbol { Intrinsic: not Intrinsic.None } && !callee.IsType;
        if (callee.IsError || !(routine && CalleeName(invocation.Expression) is not null || procedural && callee.Type!.Signature is not null || intrinsicCall)) Release(arguments);
        // A name no scope declares called is one too (Undeclared: Missing(1).Y, Missing(1)^).
        if (callee.IsError) return callee.Type == undeclaredType ? Undeclared : Failed;
        // A dynamic array type's Create: an array of its arguments, each a value of its element type.
        if (callee.IsArrayCreate && callee.Type is { } arrayCreated)
        {
            if (TypeRelations.Root(arrayCreated).ElementType is { } element)
                foreach (var argument in arguments) CheckArgumentValue(element, argument.Info, argument.Syntax);
            compilation.MarkArrayCreation(invocation);
            return ExpressionInfo.OfValue(arrayCreated);
        }
        if (callee.IsType) return BindTypecast(invocation, callee.Type, arguments);
        if (callee.Symbol is RoutineSymbol { Intrinsic: not Intrinsic.None and var intrinsic })
        {
            for (int i = 0; i < arguments.Count; i++)
                if (CallsArgument(intrinsic, i)) arguments[i] = arguments[i] with { Info = Called(arguments[i].Syntax, arguments[i].Info) };
            var infos = new List<ExpressionInfo>();
            foreach (var argument in arguments) infos.Add(argument.Info);
            int intrinsicReported = reportedCount, intrinsicErrors = errorsReported;
            // A call folded (FoldIntrinsic) reports its arguments' own diagnostics, then the folding's; one with an argument
            // in error is checked past it (BindIntrinsicCall).
            if (!infos.Any(info => info.IsError))
            {
                ExpressionInfo? folded = null;
                var folding = Holding(() => folded = FoldIntrinsic(intrinsic, invocation, infos));
                if (folded is not null) Release(arguments);
                foreach (var diagnostic in folding) Pass(diagnostic, null);
                if (folded is { } value) return AfterForcedComma(invocation, value, intrinsicReported, intrinsicErrors, scope);
            }
            var bound = BindIntrinsicCall(intrinsic, invocation, invocation.Expression, arguments, scope);
            return AfterForcedComma(invocation, bound, intrinsicReported, intrinsicErrors, scope);
        }
        if (routine && CalleeName(invocation.Expression) is { } name)
        {
            int reportedBefore = reportedCount;
            var chosen = ResolveCall(callee.Candidates!, arguments, name.Token, name.Node);
            // A call no overload takes (E2250): of the first overload's result type, as dcc64 37.0 types it (its probes:
            // I := StringOfChar(1, 2) E2010 'Integer' and 'string' where its flood control lets that through; S + F(1.5)
            // no W1058 beside it), else in error (Binder.Calls.cs' noOverloadFirst).
            if (chosen is null)
                return noOverloadFirst is { ReturnType: { } firstResult, TypeParameters.Count: 0 } ? ExpressionInfo.OfValue(firstResult) : Failed;
            // TFoo.M0(), TFoo.F1(2): an instance method called through its type, E2076 (InstanceMethodCalledThroughType),
            // after its arguments' errors, as dcc64 37.0 reports them (TFoo.M1() is E2035 alone).
            if (reportedCount == reportedBefore && InstanceMethodCalledThroughType(invocation.Expression, chosen))
            {
                Report(invocation.Expression, BindingErrors.InstanceMethodThroughType);
                return Failed;
            }
            // An object type's method through its type outside its methods and its descendants' (E2075), its constructor on Self
            // in a method (E2382), as dcc64 37.0 reports them (Binder.Objects.cs).
            if (reportedCount == reportedBefore && ObjectCallError(invocation.Expression, chosen, scope) is { } objectError)
            {
                Report(invocation.Expression, objectError);
                return Failed;
            }
            // TakeMeth(M0) of an instance method's value where no object is: E2124 (MethodValueWithoutObject).
            for (int i = 0; i < arguments.Count && i < chosen.Parameters.Count; i++)
                if (chosen.Parameters[i].Type is { } parameterType && TypeRelations.Root(parameterType).TypeKind == TypeKind.Procedural
                    && MethodValueWithoutObject(arguments[i].Syntax, arguments[i].Info) is { } noObject)
                {
                    Report(arguments[i].Syntax, noObject);
                    return Failed;
                }
            // An old-style object type's constructor called on an object (O.Init, P^.Init, inherited Init, TObj.Init in a
            // descendant's method) gives a Pointer: the object's address, nil where the constructor fails (Fail; ResultOf).
            if (chosen.RoutineKind == RoutineKind.Constructor && chosen.Container is TypeSymbol { IsObject: true })
                return ExpressionInfo.OfValue(ResultOf(chosen));
            // A constructor called through its class gives an object of the class; through a record type, a record; through a
            // type parameter (T.Create()), a T, as T.Create without parentheses gives (TO-DO-PAS "Native Pascal: T.Create of a
            // Type Parameter With the constructor Constraint Given Integer").
            if (chosen.RoutineKind == RoutineKind.Constructor && callee.Type is { } created
                && TypeRelations.Root(created).TypeKind is TypeKind.Class or TypeKind.Record or TypeKind.TypeParameter)
                return ExpressionInfo.OfValue(created);
            // A generic routine whose type arguments are not known gives nothing known; its instance, its result's type. A
            // procedure's call gives no value (ProcedureValueOf).
            return ExpressionInfo.OfValue(chosen.TypeParameters.Count > 0 && chosen.TypeArguments.Count == 0 ? null : chosen.ReturnType)
                with { IsProcedureCall = chosen.ReturnType is null && chosen.RoutineKind != RoutineKind.Constructor };
        }
        if (procedural && callee.Type!.Signature is { } signature)
        {
            ResolveCall([signature], arguments, invocation.Expression.LastToken()!, null);
            return ExpressionInfo.OfValue(signature.ReturnType) with { IsProcedureCall = signature.ReturnType is null };
        }
        return ExpressionInfo.Unknown;
    }

    /// <summary>
    /// T(X): a constant's typecast folded; otherwise X's type must convert to T (E2089), by a typecast or by a record's
    /// class operator Explicit or Implicit, which dcc64 chooses before the typecast where one ranks first (Conversions.Operator).
    /// A constant is no record's value but by an operator (TRec(5) is E2089, as dcc64 reports it). A procedural value cast
    /// to a type that is no procedural type, record, static array or short string type (TS7(F) the variable seen as the
    /// string, TS5(F) E2089 for its size) is read as its call, as dcc64 37.0 reads it (Pointer(F)
    /// and NativeUInt(F) of a function: Pointer are its result's; TMethod(M) and TRec8(E) are the variable seen as the
    /// record): E2035 for a procedural value of parameters, E2089 for a procedure's (TO-DO-PAS "Native Pascal: A Function's
    /// Procedural Variable Read as Its Result"), each Failed, so that a place written through it (Integer(P) := 5, a var
    /// argument) reports nothing more, as dcc64 does. A routine's name not called, cast to a record, a static array or a set,
    /// is the routine (RoutineNameTypecast). A constant is no static array's or set's value either (TArr4(5), TSet4(5): E2089),
    /// nor a long string's, an interface's or a method reference's as an 8-byte ordinal or the reverse (string(NativeInt(0)),
    /// NativeInt('abc'): E2089, Conversions.IsPointerSizedCast; TO-DO-PAS "Native Pascal: E2089 for Integers Cast to Strings
    /// and Procedural Values"). A routine's name not called, or a procedure's call, is no procedural type's value but by @
    /// (TProc(Q), TFunc(F): E2089; TO-DO-PAS "Native Pascal: A Procedure's Call in Assigned, High, with, raise, a Typecast and Exit").
    /// </summary>
    ExpressionInfo BindTypecast(InvocationExpressionSyntax invocation, TypeSymbol? type, List<Argument> arguments)
    {
        if (type is null || arguments.Count != 1) return ExpressionInfo.OfValue(type);
        var argument = arguments[0].Info;
        // A value in error cast is of the type, as dcc64 37.0 takes it (S := TObject(Missing) is E2010 'string' and 'TObject';
        // TO-DO-PAS "Native Pascal: Diagnostics After an Error as dcc64 Gives Them"), but where a constant must be.
        if (argument.IsError && constantWanted == 0) return ExpressionInfo.OfValue(type);
        // AnsiChar(#300): the AnsiChar the WideChar narrows to, 'I' with W1061, as dcc64 37.0 casts it (NarrowToAnsiChar).
        if (NarrowToAnsiChar(arguments[0].Syntax, type, argument) is { } narrowed) argument = narrowed;
        // Char(#128): the Char the ANSI code page makes of the AnsiChar, '€', but Char(K) of K = #128 #128 (WidenToChar).
        if (WidenToChar(arguments[0].Syntax, type, argument) is { } widened) argument = widened;
        // A set constant or a bracketed list cast to a set type (TSet([1]), TSet([]), TSet(KSet), TSet([B]) of a variable B):
        // E2089, as dcc64 37.0 reports it, which casts a set's variable or typed constant (TO-DO-PAS "Native Pascal: E2089 for
        // a Set Typecast of a Bracketed List"); to an ordinal, E2089 below.
        if (TypeRelations.Root(type).TypeKind == TypeKind.Set
            && (argument.Value is SetValue || WithoutParentheses(arguments[0].Syntax) is SetConstructorSyntax))
        {
            ReportCall(invocation, BindingErrors.InvalidTypecast);
            return Failed;
        }
        // Byte(Boolean(5)) 5, ByteBool(Boolean(256)) True: the ordinal a Boolean typecast's constant keeps (KeptBooleanCast).
        if (KeptBooleanCast(type, arguments[0].Syntax, argument) is { } keptCast) return keptCast;
        if (FoldTypecast(type, argument) is { } cast) return cast;
        if (argument.IsError || argument.IsType || IsOpenType(type)) return ExpressionInfo.OfValue(type);
        if (RoutineNameTypecast(invocation, type, arguments[0]) is { } routineCast) return routineCast;
        bool toProcedural = TypeRelations.Root(type).TypeKind == TypeKind.Procedural;
        // A routine's name or a procedure's call cast to a procedural type (TProc(Q), TFunc(F), TProc(QA), TProc(Q())): E2089,
        // as dcc64 37.0 reports it (IsRoutineName); @Q and a procedural value are cast.
        if (toProcedural && (argument.IsProcedureCall || IsRoutineName(arguments[0].Syntax, argument)))
        {
            ReportCall(invocation, BindingErrors.InvalidTypecast);
            return Failed;
        }
        // Pointer(PR^), NativeInt(PR^) of a pointer's target of a reference to type: the reference, not its call, as dcc64
        // 37.0 casts it, which calls a variable, a field or an element of the type there (TO-DO-PAS "Native Pascal: A Pointer
        // Cast to a Reference-to Type").
        bool referenceTarget = !toProcedural && arguments[0].Syntax is DereferenceExpressionSyntax
            && argument.Type is { } targetType && TypeRelations.Root(targetType) is { TypeKind: TypeKind.Procedural, IsReference: true };
        // Integer(G), Pointer(G) of a function's name: its call, E2251 where two of its overloads take it without arguments,
        // as dcc64 37.0 reports it (OverloadCalled), Integer(P) of a procedure's before its E2089.
        if (!toProcedural && !referenceTarget)
        {
            argument = OverloadCalled(arguments[0].Syntax, argument);
            if (argument.IsError) return Failed;
        }
        // A procedure's call or name cast to a type that is no procedural type (Integer(Q), Pointer(Q())): E2089, E2035 for a
        // call without its arguments, as dcc64 37.0 reports them (ProcedureValueOf; a procedural value's below).
        if (!toProcedural && !referenceTarget && ProcedureValueOf(arguments[0].Syntax, argument, false) is not ProcedureValue.None and var procedure)
        {
            ReportCall(invocation, procedure == ProcedureValue.NotEnough ? NotEnoughError(arguments[0].Syntax, argument) : BindingErrors.InvalidTypecast);
            return Failed;
        }
        if (IsOpenType(argument.Type)) return ExpressionInfo.OfValue(type);
        if (!referenceTarget && TypeRelations.Root(type).TypeKind is not (TypeKind.Procedural or TypeKind.Record or TypeKind.Array)
            && !TypeRelations.IsShortString(type) && ProceduralValueSignature(arguments[0].Syntax, argument) is { } signature)
        {
            if (signature.Parameters.Count > 0 || signature.ReturnType is null)
            {
                ReportCall(invocation, signature.Parameters.Count > 0 ? BindingErrors.NotEnoughParameters : BindingErrors.InvalidTypecast);
                return Failed;
            }
            argument = Called(arguments[0].Syntax, argument);
        }
        // A method pointer cast to a reference to type or the reverse (TRI(M), TMeth(R)), and a variant to a procedural type
        // (TRI(V), TMeth(V), TProc(V)): E2089, as dcc64 37.0 reports them, which casts a plain procedural value to a reference
        // to type and back, and a reference to a Variant (TO-DO-PAS "Native Pascal: Typecasts to and From a Reference-to Type");
        // a variant to a character, a class, a set, a pointer and the like too (VariantTypecastRefused: Char(V) E2089).
        if (ProceduralTypecastRefused(type, argument.Type!) || VariantTypecastRefused(type, argument.Type!))
        {
            ReportCall(invocation, BindingErrors.InvalidTypecast);
            return Failed;
        }
        // A typecast between Text and another file type (file(T), TIntFile(T) of a Text, Text(F) of an untyped or a typed file),
        // of a variable or a parameter: E2089, as dcc64 37.0 reports it, which casts an untyped file and a typed one, or two
        // typed files, either way (TO-DO-PAS "Native Pascal: E2089 for a Typecast Between Text and Another File Type").
        if (TextFileTypecast(type, argument.Type!))
        {
            ReportCall(invocation, BindingErrors.InvalidTypecast);
            return Failed;
        }
        // An open array cast to a pointer (PChar(A), PAnsiChar(AA)): E2089, as dcc64 37.0 reports it, which gives an open
        // array of characters to a pointer to them (PC := A) but casts one to a string alone (TO-DO-PAS "Native Pascal: An
        // Open Array of Characters Given to a String, as dcc64", its probes).
        if (TypeRelations.Root(type).TypeKind == TypeKind.Pointer && TypeRelations.Root(argument.Type!).TypeKind == TypeKind.OpenArray)
        {
            ReportCall(invocation, BindingErrors.InvalidTypecast);
            return Failed;
        }
        // An object cast to a reference to type or an interface its class does not implement (TRI(O), IInterface(O) of a class
        // that lists only a descendant of IInterface): E2010 naming both, as dcc64 37.0 reports it, where no error came before
        // it in its unit; after one, nothing, as dcc64 reports nothing of it then (nor of an operator beside it, TRI(O) + 1,
        // but for its E2015 of TRI(O) = nil). In error either way.
        if (Unimplemented(type, argument.Type) && TypeRelations.Root(type) is not { TypeKind: TypeKind.Interface, Unit.View: not null })
        {
            if (!compilation.HasErrorIn(invocation.Source!))
                ReportCall(invocation, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(type), TypeRelations.MessageName(argument.Type!)));
            return Failed;
        }
        bool typecast = Conversions.Classify(type, argument.Type!).Exists
            && !(argument.IsConstant && (TypeRelations.Root(type).TypeKind is TypeKind.Record or TypeKind.Array or TypeKind.Set
                || Conversions.IsPointerSizedCast(type, argument.Type!)));
        if (typecast) return ExpressionInfo.OfValue(type);
        if (Conversions.Operator(argument.Type!, type, typecast: true, UntypedConstant(arguments[0].Syntax, argument)) is { } conversion)
        {
            // A record's class operator whose string is cast to another string type (AnsiString(R) of an Implicit to string,
            // UTF8String(RA) of one to AnsiString): warned of as that string given to the type, as dcc64 37.0 warns of it
            // (WarnStringArgument; TO-DO-PAS "Native Pascal: A Record's Implicit String Result Given to a Byte String or a Short
            // String Lowered", its probes); cast to a short string type, a string or a byte string it gives is a ShortString, all
            // of its text (TS5(R) of 'abcdefg' its 7 characters, cut where it is given to a string[5]), as dcc64 37.0 types it.
            if (conversion.ReturnType is { } made)
            {
                WarnStringArgument(invocation, type, ExpressionInfo.OfValue(made));
                if (TypeRelations.IsShortString(type) && !TypeRelations.IsShortString(made) && TypeRelations.Root(made).TypeKind == TypeKind.String)
                    return ExpressionInfo.OfValue(SystemType("ShortString"));
            }
            return ExpressionInfo.OfValue(type);
        }
        ReportCall(invocation, BindingErrors.InvalidTypecast);
        return Failed;
    }

    /// <summary>
    /// Whether dcc64 37.0 refuses a typecast to <paramref name="type"/> of a value of <paramref name="source"/> that
    /// Conversions.IsExplicit takes as two references or a Variant's (E2089; BindTypecast): a method pointer to a reference
    /// to type and the reverse, and a Variant or an OleVariant to any procedural type.
    /// </summary>
    static bool ProceduralTypecastRefused(TypeSymbol type, TypeSymbol source)
    {
        var x = TypeRelations.Root(type);
        var y = TypeRelations.Root(source);
        if (x.TypeKind != TypeKind.Procedural) return false;
        if (y.TypeKind == TypeKind.Variant) return true;
        return y.TypeKind == TypeKind.Procedural && (x.IsReference && y.IsMethodPointer || x.IsMethodPointer && y.IsReference);
    }

    /// <summary>
    /// Whether dcc64 37.0 refuses a typecast to <paramref name="type"/> of a Variant or an OleVariant (E2089; BindTypecast),
    /// as its probes found (TO-DO-PAS "Native Pascal: E2089 for Char of a Variant"): to a character type, a subrange or a
    /// distinct type of one too, a class, a class reference, a set, a pointer, an untyped one too, or an interface other
    /// than IInterface and IDispatch; an integer, a real, a Boolean, an enumeration, a string and a dynamic array take it,
    /// a procedural type refusing it with ProceduralTypecastRefused.
    /// </summary>
    static bool VariantTypecastRefused(TypeSymbol type, TypeSymbol source)
    {
        if (TypeRelations.Root(source).TypeKind != TypeKind.Variant) return false;
        var x = TypeRelations.Root(type);
        return x.TypeKind is TypeKind.Char or TypeKind.Class or TypeKind.ClassReference or TypeKind.Set or TypeKind.Pointer
            || x.TypeKind == TypeKind.Interface && !TypeRelations.IsSystemIInterface(x) && !(x.Name == "IDispatch" && x.Unit?.Name == "System");
    }

    /// <summary>Whether two types are files, one of them Text and the other not (BindTypecast's E2089).</summary>
    bool TextFileTypecast(TypeSymbol type, TypeSymbol source)
    {
        var x = TypeRelations.Root(type);
        var y = TypeRelations.Root(source);
        if (x.TypeKind != TypeKind.File || y.TypeKind != TypeKind.File) return false;
        var text = TypeRelations.Root(SystemType("Text"));
        return x == text != (y == text);
    }

    /// <summary>
    /// T(F) of a routine's name not called (F, Obj.Method, TFoo.Create, a procedure's too; not F() or (F), which are calls),
    /// T a record, a static array or a set: the routine itself, no variable whose bits a typecast reads, as dcc64 37.0 takes
    /// it (TO-DO-PAS "Native Pascal: A Typecast of a Function's Result to a Record"); T a short string type too (TS5(GetSS),
    /// ShortString(GetSS) of a function's short string result, TS7(GetI64) of one of T's size: E2089; TO-DO-PAS "Native
    /// Pascal: E2089 for a Typecast of a Function's Short String Result, as dcc64", its probes). Of T's own class operators Explicit and
    /// Implicit, not F's result's record's: one that takes F's result is E2010 for the routine, which dcc64 names 'Procedure'
    /// (TEI(F) of an operator from Integer, F: Integer); else one from a procedural type that takes the routine converts it
    /// (TFn(F)), kept for the lowering (PascalCompilation.GetOperator); else E2089. Null for any other typecast.
    /// </summary>
    ExpressionInfo? RoutineNameTypecast(InvocationExpressionSyntax invocation, TypeSymbol type, Argument argument)
    {
        var root = TypeRelations.Root(type);
        if (argument.Info.Candidates is null || argument.Info.Symbol is not RoutineSymbol { Intrinsic: Intrinsic.None }
            || argument.Syntax is not (IdentifierNameSyntax or MemberAccessExpressionSyntax or GenericNameSyntax)
            || root.TypeKind is not (TypeKind.Record or TypeKind.Array or TypeKind.Set) && !TypeRelations.IsShortString(root)) return null;
        if (argument.Info.Type is { } result && !IsOpenType(result)
            && Conversions.Operator(result, type, typecast: true, targetOnly: true) is { Parameters: [{ Type: { } taken }] })
            ReportArgument(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(taken), "Procedure"));
        else if (RoutineOperator(root, argument) is { } conversion)
        {
            compilation.Operator(invocation, conversion);
            return ExpressionInfo.OfValue(type);
        }
        else ReportCall(invocation, BindingErrors.InvalidTypecast);
        return Failed;
    }

    /// <summary>A record's class operator Explicit, else Implicit, to the record from a procedural type that takes a routine's name; null for none.</summary>
    RoutineSymbol? RoutineOperator(TypeSymbol record, Argument routine)
    {
        if (record.Members is not { } members) return null;
        foreach (var name in (string[])["Explicit", "Implicit"])
            foreach (var symbol in members.Find(name) ?? [])
                if (symbol is RoutineSymbol { RoutineKind: RoutineKind.Operator, Parameters: [{ Type: { } parameterType } parameter], ReturnType: { } made } conversion
                    && TypeRelations.Root(made) == record && TypeRelations.Root(parameterType).TypeKind == TypeKind.Procedural
                    && ArgumentCost(parameter, routine, out _) >= 0)
                    return conversion;
        return null;
    }

    /// <summary>
    /// X[I]: an array's element (the index of its index type, E2010, W1012 for a constant beyond it), a string's
    /// character (its index an integer, CheckIntegerIndex), a pointer's element (IndexedElement), an array property's value (its parameters checked as a call's), an
    /// object's default array property's (E2149 where its class has none); E2016 for a value that cannot be indexed. An
    /// array property's value indexed again is its value's element, L[0][0] of a TList&lt;TArray&lt;Integer&gt;&gt; an
    /// Integer, as dcc64 37.0 takes it (IndexesProperty; TO-DO-PAS "Native Pascal: An Element of a TList&lt;TArray&lt;Integer&gt;&gt;
    /// Indexed Twice").
    /// </summary>
    ExpressionInfo BindIndex(IndexExpressionSyntax index, Scope scope)
    {
        // An array property of a procedural type is indexed, not called first (O.Items[0], Items[0] of a TFuncW's, its value
        // called where its context calls one), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: SizeOf of a Procedural
        // Variable Read as a Call, as dcc64", its probes).
        var bound = BindExpression(index.Expression, scope);
        var indexed = bound.Symbol is PropertySymbol { Parameters.Count: > 0 } && IndexesProperty(index) ? bound : Called(index.Expression, bound);
        var indexes = new List<ExpressionInfo>();
        foreach (var expression in index.Indexes) indexes.Add(BindExpression(expression, scope));
        // An index holding a System routine's call whose forced comma dcc64 37.0's reading has read on from, its errors given
        // there (Binder.Intrinsics.cs' CommaReadOn: A[Length(S, 1)]): of no value, nothing more reported on it.
        if (commaRead.Count > 0 && HoldsCommaRead(index.Indexes)) return ExpressionInfo.Unknown;
        // A name no scope declares indexed is one too (Undeclared: Missing[1].Y, Missing[1]^).
        if (indexed.IsError) return indexed.Type == undeclaredType ? Undeclared : Failed;
        if (indexed.Symbol is PropertySymbol { Parameters.Count: > 0 } arrayProperty && IndexesProperty(index)) return PropertyIndex(arrayProperty, index, indexes);
        var type = indexed.Type;
        // X[0] of an untyped parameter's value (IsUntypedValue): E2016 where dcc64 37.0's reading has got to, the closing
        // bracket (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses Refused by the Binder, as dcc64", its probes).
        if (IsUntypedValue(indexed))
        {
            Reading(At(index.CloseBracket), () => Report(index.Expression, BindingErrors.ArrayTypeRequired));
            return Failed;
        }
        if (indexed.IsType || IsUnknownType(type)) return ExpressionInfo.Unknown;
        var root = TypeRelations.Root(type!);
        switch (root.TypeKind)
        {
            case TypeKind.Array or TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.Pointer:
                return IndexedElement(index, type!, indexes);
            case TypeKind.String:
                if (indexes.Count > 0) Reading(index.Indexes[0], () => CheckIntegerIndex(root, indexes[0], index.Indexes[0]));
                return ExpressionInfo.OfValue(TypeRelations.IsByteString(root) || root.MaxLength is not null ? Types.AnsiChar : Types.Char);
            case TypeKind.Variant:
                // An element of a variant array is a Variant, an OleVariant's too, as dcc64 37.0 types it (TO-DO-PAS "Native
                // Pascal: Operators on OleVariants as dcc64's"): one stored into an OleVariant takes OLE's kinds.
                return ExpressionInfo.OfValue(SystemType("Variant"));
            case TypeKind.Record when root.IsObject:
                // An old-style object type's default property is not taken by an index, as dcc64 37.0 refuses it (Binder.Objects.cs).
                Report(index.Expression, BindingErrors.ArrayTypeRequired);
                return Failed;
            case TypeKind.Class or TypeKind.Interface or TypeKind.Record:
                if (DefaultProperty(root) is { } defaultProperty) return PropertyIndex(defaultProperty, index, indexes);
                if (root.TypeKind == TypeKind.Record || HasUnknownAncestor(root)) return ExpressionInfo.Unknown;
                Reading(index.Expression, () => Report(index.Expression, BindingErrors.NoDefaultProperty));
                return Failed;
            default:
                Reading(index.Expression, () => Report(index.Expression, BindingErrors.ArrayTypeRequired));
                return Failed;
        }
    }

    /// <summary>
    /// An index of a static array's dimension, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: W1012 for a Constant Index
    /// Outside an Array's Bounds"). A constant beyond the index type's bounds is, for an integer index type, warned of
    /// (W1012) and compiled, the element as far from the first as the index says, read or written as it is under {$R-} and
    /// failing under {$R+} (Lowerer.IndexChecked); for an enumeration's, a character's or a Boolean's, an error (E1012); and
    /// nothing where the constant is of the index type itself (TSmall(5), TColor(-1)). Each index is checked as a value given
    /// to its index type besides (E2010), a variant too, which dcc64 takes for no index (IndexOfVariant); a later dimension's
    /// as the first's (M[1, 'x'], N[1, 'x'] of an array of arrays), and E2010 of a constant of a character, a Boolean or an
    /// enumeration type beyond the index type's bounds counted as two errors toward the limit of 100 (ConstantBeyondIndex),
    /// as dcc64 37.0 checks and counts them (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip Inside a
    /// repeat, and an Index's E2010 Counted Twice, as dcc64", its probes). A WideChar
    /// constant above #$FF as an AnsiChar index is the AnsiChar it narrows to (NarrowedWideChar: Arr[#$20AC] Arr[#128], Arr[KE]
    /// of KE = #$20AC Arr[#172]), and E2010 where it loses information (Arr[#300], Arr[KC]), as dcc64 37.0 indexes (TO-DO-PAS
    /// "Native Pascal: Character Constants Beyond Their Type as dcc64 Reports Them").
    /// </summary>
    void CheckIndex(TypeSymbol indexType, ExpressionInfo value, ExpressionSyntax at)
    {
        // Length's call of an argument it refuses: E2010 naming 'Length' (CheckValueFor), as dcc64 37.0 reports it (TO-DO-PAS
        // "Native Pascal: Length of an Argument in Error and Its Refused Call Elsewhere, as dcc64", its probes: A[Length(J)]).
        if (value.Type == lengthRefusedType) CheckValueFor(indexType, value, at, assigned: true);
        if (value.IsError) return;
        if (NarrowedWideChar(at, indexType, value, out bool lost, out _) is { } narrowed)
        {
            if (lost) Report(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(indexType), TypeRelations.MessageName(value.Type!)));
            else compilation.Record(at, value.Type, narrowed);
            return;
        }
        if (value.IsConstant && value.Type is { } given && TypeRelations.IsAssignable(indexType, given) && indexType.Low is { } low
            && indexType.High is { } high && OrdinalOf(value.Value) is { } ordinal && (ordinal < low || ordinal > high))
        {
            // Compared unlifted, as Stage 0 compiles no lifted decimal operator.
            if (given.Low is { } givenLow && givenLow == low && given.High is { } givenHigh && givenHigh == high) return;
            Report(at, IsIntegerType(indexType) ? BindingErrors.ConstantIndexViolatesSubrange : BindingErrors.ConstantViolatesSubrange);
            return;
        }
        // An AnsiChar that is no constant indexes an array of a Char index (ArrC[A]); a Char one of an AnsiChar index is E2010
        // (ArrA[C]: 'AnsiChar' and 'Char'), as dcc64 37.0 takes them (OtherCharacterSize).
        if (value.Type is { } character && TypeRelations.Root(character) is { TypeKind: TypeKind.Char, Size: 1 } && TypeRelations.Root(indexType) is { TypeKind: TypeKind.Char, Size: not 1 })
            return;
        if (IndexOfVariant(indexType, value, at)) return;
        if (ConstantBeyondIndex(indexType, value)) moreErrors[(at.Source!, at.Span.Start, "E2010")] = 1;
        CheckValueFor(indexType, value, at);
    }

    /// <summary>
    /// Whether an index is a constant of a character, a Boolean or an enumeration type that its index type does not take,
    /// whose ordinal is beyond the index type's bounds: its E2010 counts as two errors toward the limit of 100 (E2226;
    /// FoundMore), as dcc64 37.0 counts it (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip Inside a
    /// repeat, and an Index's E2010 Counted Twice, as dcc64", its probes: A['x'] of an array[0..9], A[#200], J[True] and
    /// J[EB] of an array[5..9], E['x'] of an enumeration's index, in each of many routines, E2226 in the 51st; A[#5],
    /// A[True], K['x'] of an array[0..200], an integer's E[5], a real's and a string's in the 101st).
    /// </summary>
    static bool ConstantBeyondIndex(TypeSymbol indexType, ExpressionInfo value)
    {
        if (!value.IsConstant || value.Type is not { } given || TypeRelations.Root(given).TypeKind is not (TypeKind.Char or TypeKind.Boolean or TypeKind.Enumeration))
            return false;
        if (TypeRelations.IsAssignable(indexType, given) || indexType.Low is not { } low || indexType.High is not { } high) return false;
        return OrdinalOf(value.Value) is { } ordinal && (ordinal < low || ordinal > high);
    }

    /// <summary>
    /// An index of a dynamic array, of an open array or an array of const, of a typed pointer that moves by it (MovesByIndex)
    /// or of a string, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2010 for an Index of Another Type Into a Dynamic
    /// Array or a String", "Native Pascal: E2010 for an Open Array's Index"): a value of any integer type; any other, a
    /// variant's among them, E2010 naming the index type dcc64 names (IndexTypeOf), a procedure's call as CheckValueFor names
    /// it (E2035 for a call without its arguments), a function's procedural value its call's. An integer constant: a dynamic
    /// array's, an open array's and an array of const's below 0 or beyond an Int64 E1012; a long string's 0 E2157, below it
    /// or beyond an Int64 E1012; a short string's beyond 0 to its length, and a pointer's beyond an Int64, W1012 (compiled as
    /// it is).
    /// </summary>
    void CheckIntegerIndex(TypeSymbol indexed, ExpressionInfo value, ExpressionSyntax at)
    {
        if (value.IsError || value.IsType) return;
        value = Called(at, value);
        if (IsIntegerType(value.Type))
        {
            if (!value.IsConstant || OrdinalOf(value.Value) is not { } ordinal) return;
            bool beyondInt64 = ordinal < long.MinValue || ordinal > long.MaxValue;
            if (indexed.TypeKind is TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.ArrayOfConst || indexed is { TypeKind: TypeKind.String, MaxLength: null })
            {
                if (ordinal == 0 && indexed.TypeKind == TypeKind.String) Report(at, BindingErrors.ElementZeroInaccessible);
                else if (ordinal < 0 || beyondInt64) Report(at, BindingErrors.ConstantViolatesSubrange);
            }
            else if (indexed.MaxLength is { } length ? ordinal < 0 || ordinal > length : beyondInt64)
                Report(at, BindingErrors.ConstantIndexViolatesSubrange);
            return;
        }
        var indexType = IndexTypeOf(indexed);
        if (!IndexOfVariant(indexType, value, at)) CheckValueFor(indexType, value, at);
    }

    /// <summary>An index checked as an integer (CheckIntegerIndex), its errors where dcc64 37.0's reading has got to, the token after it.</summary>
    void CheckIntegerIndexRead(TypeSymbol indexed, ExpressionInfo value, ExpressionSyntax at) => Reading(at, () => CheckIntegerIndex(indexed, value, at));

    /// <summary>
    /// The index type dcc64 37.0 names in E2010 for an index of a dynamic array or a typed pointer (Int64), of an open array
    /// or an array of const ('.', OpenArrayIndex), of a long string or a string[N] (Integer) and of ShortString itself (Byte).
    /// </summary>
    TypeSymbol IndexTypeOf(TypeSymbol indexed) => indexed.TypeKind switch
    {
        TypeKind.OpenArray or TypeKind.ArrayOfConst => OpenArrayIndex,
        TypeKind.String => indexed == SystemType("ShortString") ? SystemType("Byte") : Types.Integer,
        _ => Types.Int64,
    };

    /// <summary>
    /// The index type of an open array and an array of const: any integer's values, as an Int64's, under the name dcc64 37.0
    /// gives it in E2010, '.' (A['a'] is "'.' and 'Char'"; TO-DO-PAS "Native Pascal: E2010 for an Open Array's Index").
    /// </summary>
    static readonly TypeSymbol OpenArrayIndex = new TypeSymbol(".", TypeKind.Integer, null) { Layout = (8, 8), Low = long.MinValue, High = long.MaxValue };

    /// <summary>An index that is a variant, which dcc64 37.0 takes for no array's or string's index: E2010 naming the index type; true where reported.</summary>
    bool IndexOfVariant(TypeSymbol indexType, ExpressionInfo value, ExpressionSyntax at)
    {
        if (value.IsType || value.Type is not { } given || TypeRelations.Root(given).TypeKind != TypeKind.Variant) return false;
        Report(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(indexType), TypeRelations.MessageName(given)));
        return true;
    }

    /// <summary>
    /// X[I, J…] of an array or a pointer, as dcc64 37.0 indexes them (TO-DO-PAS "Native Pascal: A Pointer to an Array
    /// Indexed as the Array"): each index takes a dimension, a multi-dimensional array's in turn, then its element's (A[I, J]
    /// is A[I][J]); a pointer to a static array gives the index to the array, P[I] being P^[I] whatever {$POINTERMATH} says
    /// (PByteArray(P)[I]); another typed pointer that moves by an index (MovesByIndex) is the element I after it, (P + I)^.
    /// Fewer indexes than an array's dimensions leave its row, an array of the dimensions left (A[I] of array[0..1, 0..2]).
    /// The first index is checked against the first dimension's type; a dynamic array's, an open array's, an array of
    /// const's, a pointer's and a string's, each, as an integer (CheckIntegerIndex). E2016 where a level cannot be indexed: an untyped
    /// pointer, a typed one that does not move (a pointer to a dynamic array or a string among them), an ordinal, a real or
    /// a set; a level of another kind (a variant, an object, a record) is not followed.
    /// </summary>
    ExpressionInfo IndexedElement(IndexExpressionSyntax index, TypeSymbol type, List<ExpressionInfo> indexes)
    {
        TypeSymbol? element = type;
        int taken = 0;
        for (int i = 0; i < index.Indexes.Count; i++)
        {
            if (element is null || IsUnknownType(element)) return ExpressionInfo.Unknown;
            var level = TypeRelations.Root(element);
            if (TypeRelations.IndexedArray(level) is { } array)
            {
                element = array;
                level = TypeRelations.Root(array);
            }
            if (level.TypeKind == TypeKind.Array)
            {
                if (taken < level.IndexTypes.Count && !IsOpenType(level.IndexTypes[taken]))
                {
                    var (indexType, value, at) = (level.IndexTypes[taken], indexes[i], index.Indexes[i]);
                    Reading(at, () => CheckIndex(indexType, value, at));
                }
                if (taken + 1 < level.IndexTypes.Count)
                {
                    taken++;
                    continue;
                }
                element = level.ElementType;
                taken = 0;
                continue;
            }
            switch (level.TypeKind)
            {
                case TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.ArrayOfConst:
                    CheckIntegerIndexRead(level, indexes[i], index.Indexes[i]);
                    element = level.ElementType;
                    break;
                case TypeKind.Pointer when MovesByIndex(level, index.OpenBracket):
                    CheckIntegerIndexRead(level, indexes[i], index.Indexes[i]);
                    element = level.ElementType;
                    break;
                case TypeKind.String:
                    CheckIntegerIndexRead(level, indexes[i], index.Indexes[i]);
                    element = TypeRelations.IsByteString(level) || level.MaxLength is not null ? Types.AnsiChar : Types.Char;
                    break;
                case TypeKind.Pointer or TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration or TypeKind.Set:
                    Reading(index.Expression, () => Report(index.Expression, BindingErrors.ArrayTypeRequired));
                    return Failed;
                default:
                    return ExpressionInfo.Unknown;
            }
        }
        return ExpressionInfo.OfValue(taken > 0 && element is not null ? RowOf(TypeRelations.Root(element), taken) : element);
    }

    /// <summary>
    /// Whether P[I] of a typed pointer that points to no static array is the element I after P, as dcc64 37.0 takes it: a
    /// PChar, a PAnsiChar, PByte or a pointer type declared under {$POINTERMATH ON} (TypeSymbol.PointerMath), anywhere, and
    /// any typed pointer where {$POINTERMATH ON} is in force; never an untyped Pointer.
    /// </summary>
    static bool MovesByIndex(TypeSymbol pointer, SyntaxToken bracket) =>
        pointer.ElementType is not null && (pointer.PointerMath || bracket.Settings.Option("POINTERMATH") is "ON");

    readonly Dictionary<(TypeSymbol, int), TypeSymbol> rows = [];

    /// <summary>A multi-dimensional array's row after its first dimensions: an array of the others, one type for each.</summary>
    TypeSymbol RowOf(TypeSymbol array, int taken)
    {
        if (rows.TryGetValue((array, taken), out var row)) return row;
        row = new TypeSymbol("", TypeKind.Array, null) { ElementType = array.ElementType, Container = array.Container, IsPacked = array.IsPacked };
        row.IndexTypes.AddRange(array.IndexTypes.Skip(taken));
        return rows[(array, taken)] = row;
    }

    /// <summary>An array property's value: its index arguments checked against its parameters as a call's are.</summary>
    ExpressionInfo PropertyIndex(PropertySymbol property, IndexExpressionSyntax index, List<ExpressionInfo> indexes)
    {
        var arguments = new List<Argument>();
        for (int i = 0; i < indexes.Count; i++) arguments.Add(new Argument(index.Indexes[i], indexes[i], null));
        var signature = new RoutineSymbol(property.Name, RoutineKind.Function, null) { ReturnType = property.Type };
        signature.Parameters.AddRange(property.Parameters);
        ResolveCall([signature], arguments, index.Expression.LastToken()!, null);
        CheckPropertyRead(index.Expression, property);
        return new ExpressionInfo(property, property.Type, false, null);
    }

    /// <summary>
    /// Whether an index whose indexed expression is bound to an array property gives the property its indexes: where the
    /// expression names it (C.Items[0], Items[0]), not where it is the property's value already (L[0][0], C.Items[0][1]: the
    /// value's element, as dcc64 37.0 takes it; TO-DO-PAS "Native Pascal: An Element of a TList&lt;TArray&lt;Integer&gt;&gt;
    /// Indexed Twice"). The lowering asks it too (Lowerer.Methods.cs' PropertyOf), as IsVariable does.
    /// </summary>
    internal static bool IndexesProperty(IndexExpressionSyntax index) => WithoutParentheses(index.Expression) is not IndexExpressionSyntax;

    /// <summary>
    /// E2130 where a property without a reader is read: anywhere but as the target of an assignment; one that has neither
    /// where its declaration named one, refused (E2168, NamesAccessor), or where the parser ended it before its specifiers
    /// after its index list read on (property P[S: string[5]]: Integer read GetP;, ParseProperty), as dcc64 37.0 takes it
    /// (TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On as dcc64", its probes).
    /// </summary>
    void CheckPropertyRead(SyntaxNode node, PropertySymbol property)
    {
        bool endedEarly = property.Declaration is PropertyDeclarationSyntax { Parameters: not null, Type: IdentifierNameSyntax { Identifier.IsMissing: true } };
        if (property.Reader is not null || property.Writer is null && !NamesAccessor(property) && !endedEarly) return;
        if (node == assignmentTarget || assignmentTarget is IndexExpressionSyntax target && target.Expression == node) return;
        Report(node, BindingErrors.WriteOnlyProperty);
    }

    /// <summary>A type's default array property, its ancestors' included.</summary>
    static PropertySymbol? DefaultProperty(TypeSymbol type)
    {
        int guard = 0;
        for (var current = type; current is not null && guard < 256; current = current.BaseType, guard++)
            if (current.Members is not null)
                foreach (var symbol in current.Members.Symbols)
                    if (symbol is PropertySymbol { IsDefault: true } property) return property;
        return null;
    }

    ExpressionInfo BindBinary(BinaryExpressionSyntax binary, Scope scope)
    {
        if (JoinsList(binary)) return BindListJoin(binary, scope);
        // A chain of operators nested on the left (A + B + C ..., System.Character's Categories joins 409 strings) bound from
        // its innermost left operand outwards, one link at a time, each link recorded as BindExpression records an operand, so
        // that the chain's length costs no stack (a frame of BindExpressionCore per operator overflowed the stack).
        var chain = new List<BinaryExpressionSyntax> { binary };
        while (chain[^1].Left is BinaryExpressionSyntax inner && !JoinsList(inner)) chain.Add(inner);
        var left = BindExpression(chain[^1].Left, scope);
        for (int i = chain.Count - 1; i > 0; i--) left = Recorded(chain[i], BindBinaryRight(chain[i], left, scope));
        return BindBinaryRight(binary, left, scope);
    }

    /// <summary>
    /// A + with a bracketed list or a join of lists (IsListJoin) on one side alone, which may join a dynamic array and the
    /// lists' elements (BindListJoin): A + [1], [1] + [2] + A.
    /// </summary>
    static bool JoinsList(BinaryExpressionSyntax binary)
        => binary.OperatorToken.Kind == SyntaxKind.PlusToken && IsListJoin(binary.Left) != IsListJoin(binary.Right);

    /// <summary>
    /// A bracketed list, or + - * of such lists without parentheses ([1, 2] + [3], [1] - [2] + [3]): what dcc64 37.0 takes as
    /// a dynamic array's elements where a dynamic array is expected or beside one (BindJoinedElements, BindListJoin), a set
    /// elsewhere; a join in parentheses is a set, ([1] + [2]) given to a dynamic array E2010 'TInts' and 'Set'.
    /// </summary>
    internal static bool IsListJoin(ExpressionSyntax expression) => expression switch
    {
        SetConstructorSyntax => true,
        BinaryExpressionSyntax { SecondOperatorToken: null, OperatorToken.Kind: SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken } binary
            => IsListJoin(binary.Right) && IsListJoin(binary.Left),
        _ => false,
    };

    /// <summary>The bracketed lists of a join of lists (IsListJoin), in their order.</summary>
    internal static List<SetConstructorSyntax> JoinedLists(ExpressionSyntax join)
    {
        var lists = new List<SetConstructorSyntax>();
        var pending = new Stack<ExpressionSyntax>();
        pending.Push(join);
        while (pending.TryPop(out var node))
        {
            if (node is BinaryExpressionSyntax binary)
            {
                pending.Push(binary.Right);
                pending.Push(binary.Left);
            }
            else if (node is SetConstructorSyntax list) lists.Add(list);
        }
        return lists;
    }

    /// <summary>The first - or * of a join of bracketed lists (IsListJoin), the leftmost; null for a join of + alone.</summary>
    static BinaryExpressionSyntax? ListSetOperation(ExpressionSyntax join)
    {
        BinaryExpressionSyntax? first = null;
        var pending = new Stack<ExpressionSyntax>();
        pending.Push(join);
        while (pending.TryPop(out var node))
        {
            if (node is not BinaryExpressionSyntax binary) continue;
            if (binary.OperatorToken.Kind != SyntaxKind.PlusToken && (first is null || binary.OperatorToken.Span.Start < first.OperatorToken.Span.Start))
                first = binary;
            pending.Push(binary.Left);
            pending.Push(binary.Right);
        }
        return first;
    }

    /// <summary>
    /// E2015 at the first - or * of a join of bracketed lists that a dynamic array takes as its elements (ListSetOperation),
    /// as dcc64 37.0 refuses [1, 2] - [2], [1] + [2] * [3] and [1] - [2] + A, where its reading has got to after the
    /// operator's right operand; whether there was one.
    /// </summary>
    bool ListSetOperationRefused(ExpressionSyntax join)
    {
        if (ListSetOperation(join) is not { } operation) return false;
        Reading(operation.Right, () => Report(operation.OperatorToken, BindingErrors.OperatorNotApplicable));
        return true;
    }

    /// <summary>A binary operator whose left operand is bound: its right operand bound, then the operator (BoundBinary).</summary>
    ExpressionInfo BindBinaryRight(BinaryExpressionSyntax binary, ExpressionInfo left, Scope scope)
    {
        // A Variant before in: its set's elements not checked (variantBeforeIn), E2015 at the in alone, as dcc64 37.0
        // reports V in [V], V in [1, V] and V in ['a', 1] (TO-DO-PAS "Native Pascal: A Variant as a Set Element").
        bool variantIn = (binary.OperatorToken.Kind == SyntaxKind.InKeyword || binary.SecondOperatorToken is { Kind: SyntaxKind.InKeyword })
            && !left.IsError && !left.IsType && left.Type is { } leftType && TypeRelations.Root(leftType).TypeKind == TypeKind.Variant;
        // A list in the parenthesis after an operand whose operator is missing (the parser's E2066: 5 (Z, I), K(Z, I) of a
        // constant): each element bound as dcc64 37.0 binds it (E2003, E2008 in it), the operation the first operand's
        // (BoundBinary; TO-DO-PAS "Native Pascal: A True Constant's Name Called in a Statement, E2066 as dcc64").
        if (binary.OperatorToken is { IsMissing: true, Kind: SyntaxKind.None } && binary.Right is ArrayConstantSyntax list)
        {
            foreach (var element in list.Elements) BindExpression(element, scope);
            return Reading(binary.Right, () => BoundBinary(binary, left, ExpressionInfo.Unknown, scope));
        }
        if (variantIn) variantBeforeIn++;
        var right = BindExpression(binary.Right, scope);
        if (variantIn) variantBeforeIn--;
        // The operator's errors where dcc64's reading has got to, the token after its right operand (Binder.cs, Flood).
        return Reading(binary.Right, () => BoundBinary(binary, left, right, scope));
    }

    /// <summary>
    /// A dynamic array joined with a bracketed list or a join of lists (Delphi XE7's +; IsListJoin): the lists are the
    /// array's elements, bound one by one as an assignment's are (BindElements, CheckValueFor), not a set, so that objects,
    /// class references, routines and nil are elements too (TO-DO-PAS "Native Pascal: + of Dynamic Arrays of Classes and
    /// Procedural Types"), [1] + [2] + A too (TO-DO-PAS "Native Pascal: Two Bracketed Lists Joined Into a Dynamic Array"),
    /// - or * among the lists E2015 (ListSetOperationRefused: [1] - [2] + A); beside what is no dynamic array, the lists a set
    /// and the operator's.
    /// </summary>
    ExpressionInfo BindListJoin(BinaryExpressionSyntax binary, Scope scope)
    {
        bool listLeft = IsListJoin(binary.Left);
        var list = listLeft ? binary.Left : binary.Right;
        var other = BindExpression(listLeft ? binary.Right : binary.Left, scope);
        if (!other.IsError && !other.IsType && other.Type is { } arrayType && TypeRelations.Root(arrayType).TypeKind == TypeKind.DynamicArray)
        {
            // One with a range is a set (BindRangedList): E2008 where dcc64 37.0's reading has got to after the right operand.
            var lists = JoinedLists(list);
            if (lists.Exists(HasRange))
            {
                var set = list is SetConstructorSyntax ranged ? BindRangedList(ranged, scope) : BindExpression(list, scope);
                if (!set.IsError) Reading(binary.Right, () => Report(binary.OperatorToken, BindingErrors.IncompatibleTypesPlain));
                return Failed;
            }
            foreach (var each in lists) BindElements(each, arrayType, scope);
            if (ListSetOperationRefused(list)) return Failed;
            if (list is not SetConstructorSyntax) elementJoins.Add(list);
            CheckValueFor(arrayType, ExpressionInfo.Unknown, list);
            return ExpressionInfo.OfValue(arrayType);
        }
        var bound = BindExpression(list, scope);
        var (left, right) = listLeft ? (bound, other) : (other, bound);
        // The operator's errors where dcc64's reading has got to, the token after its right operand (Binder.cs, Flood).
        return Reading(binary.Right, () => BoundBinary(binary, left, right, scope));
    }

    /// <summary>A binary operator of its operands as bound: its result, folded where both are constants.</summary>
    ExpressionInfo BoundBinary(BinaryExpressionSyntax binary, ExpressionInfo left, ExpressionInfo right, Scope scope)
    {
        // A parenthesis after an operand, its operator missing (the parser's E2066: 5 (Z), K(Z) of a constant): of the first
        // operand's type, nothing more, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A True Constant's Name Called in a
        // Statement, E2066 as dcc64", its probes: K(Z); its E2014 'Integer', WriteLn(5 (Z)) no E2015), a list in it too; a
        // constant's value so the first operand's (C = 7 (1, 2) of 7, as an array of C elements shows it).
        if (binary.OperatorToken is { IsMissing: true, Kind: SyntaxKind.None } && binary.Right is ParenthesizedExpressionSyntax or ArrayConstantSyntax)
            return left.IsError || left.IsType || left.Type is null ? Failed
                : left.Value is { } value ? ExpressionInfo.Constant(value, left.Type) : ExpressionInfo.OfValue(left.Type);
        // A statement after an assignment's value, its operator missing (the parser's E2066 and ParseAssignedValue: I := 1 then
        // while B do I := 2;): the statement's value, of no type as a procedure's call, an if's conditional expression's, as
        // dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip Inside a repeat, and an Index's
        // E2010 Counted Twice, as dcc64", its probes: the assignment's E2010 'procedure, untyped pointer or untyped parameter').
        if (binary.OperatorToken is { IsMissing: true, Kind: SyntaxKind.None } && binary.Right is InlineDeclarationExpressionSyntax or ConditionalExpressionSyntax)
            return right;
        // A type's name that is no class's as the left operand of an assignment's value or an if's or a while's condition ends
        // the expression at it in the second parse; as the right one of an assignment's value it is a value of the type,
        // checked where dcc64 37.0's reading is (Binder.Cuts.cs' TypecastWithoutParenthesis); not beside is or as, which take
        // a type.
        bool typeOperator = binary.OperatorToken.Kind is SyntaxKind.IsKeyword or SyntaxKind.AsKeyword;
        if (!typeOperator && binary.Parent is AssignmentStatementSyntax or IfStatementSyntax or WhileStatementSyntax
            && TypecastWithoutParenthesis(binary.Left, left) is not null)
            return Failed;
        if (!typeOperator && binary.Parent is AssignmentStatementSyntax && TypecastWithoutParenthesis(binary.Right, right) is { } read)
        {
            var typed = ExpressionInfo.OfValue(right.Type!);
            ExpressionInfo result = default;
            Reading(read, () => { result = BoundBinary(binary, left, typed, scope); });
            return result;
        }
        bool erroneous = left.IsError || right.IsError;
        if (erroneous)
        {
            // An operand in error, as dcc64 37.0 takes it (Binder.Operators.cs, ErrorOperand), a long string or a character
            // beside it warned of first (CastWarnedBeside); nothing where the binder cannot know, nor where a constant must
            // be (constantWanted).
            if (scope.InOpaqueScope() || constantWanted > 0) return Failed;
            // Length's call of an argument it refuses beside the operator (LengthRefusedOperand): its error before the long
            // string's W1058 beside it, as dcc64 37.0 reports them (S + Length(J) E2010, then W1058).
            if (LengthRefusedOperand(binary, left, right))
            {
                CastWarnedBeside(binary, left, right);
                return Failed;
            }
            CastWarnedBeside(binary, left, right);
            if (ErrorOperand(binary, left, right) is not { } substituted) return Failed;
            if (substituted.Left is null) return substituted.Result;
            (left, right) = (substituted.Left.Value, substituted.Right!.Value);
        }
        // A function's procedural value is called beside every operator, = and <> too, as dcc64 37.0 calls it (F = G compares
        // their results; @F = @G the routines; TO-DO-PAS "Native Pascal: Procedural Values Compared Without @ as dcc64
        // Refuses Them").
        left = Called(binary.Left, left);
        right = Called(binary.Right, right);
        // A character converted to a short string beside a value of another kind: W1058 before the operator's own diagnostics
        // (Binder.Operators.cs, CastWarnedBeside).
        if (!erroneous) CastWarnedBeside(binary, left, right);
        if (left.IsConstant && right.IsConstant) return FoldBinary(binary, left, right);
        return TypeBinary(binary, left, right);
    }

    /// <summary>
    /// <c>inherited Name</c>: Name among the members of the method's class's ancestors (E2003 where none has it), in a with
    /// statement too, whose object's class is not the method's, as dcc64 37.0 finds it (TO-DO-PAS "Compile VCL: The Run-Time
    /// Library's Names the VCL Uses That npas's Units Lack", its probes: inherited SetHintSize(HintWindow) in with HintWindow do).
    /// </summary>
    ExpressionInfo BindInherited(InheritedExpressionSyntax inherited, Scope scope)
    {
        if (inherited.Name is null) return BindBareInherited(inherited, scope);
        if (inherited.Name is GenericNameSyntax generic)
            foreach (var argument in generic.TypeArguments.Arguments) ResolveType(argument, scope);
        var nameToken = IdentifierOf(inherited.Name);
        TypeSymbol? owner = null;
        for (Scope? current = scope; current is not null && owner is null; current = current.Parent)
            if (current is MemberScope { With: null } member && member.Type.TypeKind is TypeKind.Class or TypeKind.Record or TypeKind.Helper) owner = member.Type;
        // inherited M outside methods is E2075, as dcc64 37.0 reports it.
        if (owner is null && EnclosingMethodType() is null)
        {
            Report(inherited, BindingErrors.ObjectMethodThroughType);
            return Failed;
        }
        var ancestor = owner?.TypeKind == TypeKind.Helper ? owner.ElementType : owner?.BaseType;
        if (ancestor is null || HasUnknownAncestor(ancestor)) return ExpressionInfo.Unknown;
        var found = FindMember(ancestor, nameToken.ValueText);
        if (found is null)
        {
            Report(nameToken, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, nameToken.ValueText));
            return ExpressionInfo.Unknown;
        }
        var info = InfoOf(found, null);
        if (info.Symbol is not null)
        {
            compilation.Reference(inherited.Name, info.Symbol);
            ReferenceOverloads(inherited.Name, info);
            CheckVisibility(info.Symbol, null, nameToken, scope);
            if (info.Candidates is not { Count: > 1 }) WarnHints(found, info.Symbol, nameToken);
        }
        // inherited X of a field, an instance field's or a class var's, in any method: dcc64 37.0's E2096, as TFoo.X is
        // (TO-DO-PAS "Native Pascal: E2124 and E2233 for Instance Members Where No Object Is" and "Native Pascal: Method
        // Pointers of an Object's Methods"); a property's is read.
        if (info.Symbol is FieldSymbol)
        {
            Report(nameToken, BindingErrors.MethodIdentifierExpected);
            return Failed;
        }
        // inherited M of a method used as a value, neither called with arguments nor a statement: its call, as dcc64 37.0 takes it
        // in a class's method and an object type's (TO-DO-PAS "Native Pascal: inherited M of a Procedure as Its Call Without a
        // Value"), not the method's value, as its bare name is: a procedure's no value (P := inherited M, Take(inherited M) and
        // (inherited M) E2010 'procedure, untyped pointer or untyped parameter', @inherited M E2036), a function's its result
        // (P := inherited GetHandler of a function of TProc0; FP := inherited F E2010 'TFunc0' and 'Integer'), E2035 where no
        // overload is called without arguments, E2076 for an instance method in a class method. A constructor's as before.
        if (info.Candidates is { } routines && inherited.Name is not GenericNameSyntax && InheritedValue(inherited)
            && !routines.Any(routine => routine.RoutineKind == RoutineKind.Constructor))
        {
            var chosen = ResolveCall(routines, [], nameToken, inherited.Name);
            if (chosen is null) return Failed;
            if (InstanceMethodCalledThroughType(inherited, chosen))
            {
                Report(inherited, BindingErrors.InstanceMethodThroughType);
                return Failed;
            }
            return ExpressionInfo.OfValue(chosen.ReturnType) with { IsProcedureCall = chosen.ReturnType is null, IsCallResult = chosen.ReturnType is not null };
        }
        return info;
    }

    /// <summary>
    /// Whether an inherited name is used as a value (BindInherited): not as a call's routine (inherited M(X)) nor as a statement
    /// (inherited M;, (inherited M);), which call it as any method's name.
    /// </summary>
    static bool InheritedValue(InheritedExpressionSyntax inherited)
    {
        SyntaxNode node = inherited;
        while (node.Parent is ParenthesizedExpressionSyntax parenthesized) node = parenthesized;
        return node.Parent switch
        {
            InvocationExpressionSyntax invocation => invocation.Expression != node,
            ExpressionStatementSyntax => false,
            _ => true,
        };
    }

    /// <summary>
    /// E2361 or E2362 where a member of a class or record is used where Delphi does not let it be seen (TO-DO-PAS "Native
    /// Pascal: Classes"): a private member outside its type's unit, a strict private one outside its type's methods and
    /// declaration; a protected one outside its type's unit, its descendants' methods and a class declared in the unit
    /// where it is used through which it is reached (Delphi's protected hack), a strict protected one outside its type's
    /// and its descendants' methods. Named after a value (<paramref name="value"/>: Other.FProtected, Self.ClassStrict), a
    /// protected member of another unit's type is seen through a class of the unit alone, a descendant's method's own
    /// class included, and a strict protected one outside its type's methods through the method's own class alone, as
    /// dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: E2003 and E2362 for Private and Protected Members Used From
    /// Outside": Other.FProtected of a TBase of another unit in a descendant's method is E2362, D.FStrictProtected of the
    /// method's own class not).
    /// </summary>
    void CheckVisibility(Symbol member, TypeSymbol? through, SyntaxToken nameToken, Scope scope, bool value = false)
    {
        if (Visible(member, through, scope, value) || member.Container is not TypeSymbol owner) return;
        if (member.Visibility is Visibility.Private or Visibility.StrictPrivate)
            Report(nameToken, (s, t) => BindingErrors.CannotAccessPrivate(s, t, owner.Name, member.Name));
        else Report(nameToken, (s, t) => BindingErrors.CannotAccessProtected(s, t, owner.Name, member.Name));
    }

    /// <summary>
    /// Of overloads a member access finds, those the code here can reach, where some can and some not: Delphi chooses among
    /// those (TBitmap's Equals(Glyph) is TObject's, not TGraphic's protected one; TThread.Synchronize(nil, …) the public
    /// class method; TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and Lookups").
    /// </summary>
    List<Symbol> Reachable(List<Symbol> found, TypeSymbol? through, Scope scope, bool value)
    {
        if (found.Count < 2 || !found.TrueForAll(symbol => symbol is RoutineSymbol)) return found;
        var reachable = found.FindAll(symbol => Visible(symbol, through, scope, value));
        return reachable.Count > 0 ? reachable : found;
    }

    /// <summary>Whether the code of a scope sees a member (CheckVisibility's rules).</summary>
    bool Visible(Symbol member, TypeSymbol? through, Scope scope, bool value)
    {
        if (member.Visibility is Visibility.Public or Visibility.Published or Visibility.Automated) return true;
        if (member.Container is not TypeSymbol owner || owner.TypeKind is TypeKind.Helper) return true;
        UnitSymbol? unit = null;
        TypeSymbol? inside = null;
        for (Scope? current = scope; current is not null; current = current.Parent)
        {
            // The method's class, not a with statement's object's (TO-DO-PAS "Native Pascal: Delphi's Windows Units'
            // Assignments, Pointers and Lookups": a thread's Terminated in a with of a window in its Execute).
            if (inside is null && current is MemberScope { With: null } memberScope) inside = memberScope.Type;
            // A type's declaration sees its strict members too (a strict private nested type as a field's type).
            if (inside is null && current is DeclarationScope { Owner: TypeSymbol declared }) inside = declared;
            if (current.Owner is UnitSymbol owningUnit)
            {
                unit = owningUnit;
                break;
            }
        }
        // A method of the type, of a descendant, or of a type nested in one, which sees its strict members too (Members.Encloses).
        bool InMethodOf(bool descendants) => Members.Encloses(inside, owner, descendants);
        bool ThroughUnit() => Members.ThroughUnit(through, owner, unit);
        // The method's own class, a generic's instance of it too (no enclosing type: a nested class's method reaching its
        // host's inherited strict protected member through a host is E2362).
        bool ThroughOwnClass() => inside is not null && through is not null
            && (inside.GenericDefinition ?? inside) == (TypeRelations.Root(through).GenericDefinition ?? TypeRelations.Root(through));
        return member.Visibility switch
        {
            Visibility.StrictPrivate => InMethodOf(false),
            Visibility.Private => owner.Unit == unit || InMethodOf(false),
            Visibility.StrictProtected => InMethodOf(!value) || value && ThroughOwnClass(),
            Visibility.Protected => owner.Unit == unit || !value && InMethodOf(true) || ThroughUnit(),
            _ => true,
        };
    }

    /// <summary>
    /// A bare inherited (<c>inherited;</c>): the ancestor's method of the enclosing method's name and parameters, which the
    /// method's own arguments are given (TO-DO-PAS "Native Pascal: Classes"); nothing where no ancestor has one, as in Delphi.
    /// The method's class's ancestor, in a with statement too (BindInherited).
    /// </summary>
    ExpressionInfo BindBareInherited(InheritedExpressionSyntax inherited, Scope scope)
    {
        TypeSymbol? owner = null;
        for (Scope? current = scope; current is not null && owner is null; current = current.Parent)
            if (current is MemberScope { With: null } member && member.Type.TypeKind is TypeKind.Class or TypeKind.Record or TypeKind.Helper) owner = member.Type;
        // inherited; outside methods is E2075, as inherited M is, where dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2075
        // for inherited in a Routine Outside a Method", its probes: in a routine, a function and the main block; none in a
        // routine nested in a method).
        if (owner is null && EnclosingMethodType() is null)
        {
            Report(inherited, BindingErrors.ObjectMethodThroughType);
            return Failed;
        }
        var ancestor = owner?.TypeKind == TypeKind.Helper ? owner.ElementType : owner?.BaseType;
        if (ancestor is null || scope.Routine is not { } method || HasUnknownAncestor(ancestor)) return ExpressionInfo.Unknown;
        // A message method's: the ancestors' method of its message, whatever its name, else DefaultHandler, which the
        // method's message is given, as Delphi's (TO-DO-PAS "Native Pascal: Message Methods and TObject.Dispatch").
        if (MessageOf(owner!, method) is { } message)
        {
            var handler = MessageHandler(ancestor, message) ?? FindMember(ancestor, "DefaultHandler")?.OfType<RoutineSymbol>().FirstOrDefault();
            if (handler is null) return ExpressionInfo.Unknown;
            compilation.Reference(inherited, handler);
            return ExpressionInfo.OfValue(handler.ReturnType);
        }
        foreach (var symbol in FindMember(ancestor, method.Name) ?? [])
            if (symbol is RoutineSymbol candidate && TypeRelations.SameSignature(candidate, method))
            {
                compilation.Reference(inherited, candidate);
                WarnHints(null, candidate, inherited.InheritedKeyword);
                return ExpressionInfo.OfValue(candidate.ReturnType);
            }
        return ExpressionInfo.Unknown;
    }

    /// <summary>A method's message where it is a message method, as its declaration in its class gives it; null otherwise.</summary>
    internal static long? MessageOf(TypeSymbol owner, RoutineSymbol method) =>
        method.MessageId ?? owner.Members?.Find(method.Name)?.OfType<RoutineSymbol>().FirstOrDefault(routine => routine == method || routine.BodyRoutine == method)?.MessageId;

    /// <summary>A class's message method of a message, its own or its nearest ancestor's; null where none has one.</summary>
    internal static RoutineSymbol? MessageHandler(TypeSymbol type, long message)
    {
        int guard = 0;
        for (TypeSymbol? current = type; current is not null && guard < 256; current = current.BaseType, guard++)
            foreach (var symbol in current.Members?.Symbols ?? [])
                if (symbol is RoutineSymbol { MessageId: { } id } handler && id == message) return handler;
        return null;
    }

    /// <summary>
    /// An anonymous method: its parameters and Result, its declarations and block, the names around it in scope (its
    /// captures), its routine the expression's symbol, which the lowering makes a function of (Lowerer.Closures.cs). The
    /// var, out and const [Ref] parameters and the Result of the routines around it cannot be captured (E2555), as in Delphi, nor a
    /// record's Self, which its method takes by reference too, named or used by a member named without it (TO-DO-PAS
    /// "Native Pascal: Fields of a Record in Nested Routines"). Each name is checked as it is bound (CheckCapture), so that
    /// E2555 comes among the body's other errors in the order dcc64 37.0 reads them; whether it is reported is decided when the
    /// anonymous method begins and when it ends (captureErrors).
    /// </summary>
    void BindAnonymousMethod(AnonymousMethodExpressionSyntax anonymous, Scope scope)
    {
        var recordSelf = RecordSelf(scope);
        var kind = anonymous.Keyword.Kind == SyntaxKind.FunctionKeyword ? RoutineKind.Function : RoutineKind.Procedure;
        var routine = new RoutineSymbol("", kind, anonymous) { Container = scope.Routine ?? scope.Owner };
        compilation.Reference(anonymous, routine);
        BindParameters(anonymous.Parameters, routine, scope);
        // A file result's E2024 at the token after it, the declarations' first or begin, where dcc64 37.0 reports it. A result
        // of string[N] is dcc64's string, its [N] an attribute it does not know (W1074), not bound (TO-DO-PAS "Native Pascal:
        // string[N] in an Anonymous Method's Result, a Property's Index and a for-in Variable", its probes).
        if (anonymous.ReturnType is StringTypeSyntax { Length: { } attribute })
        {
            Report(attribute, BindingErrors.UnknownCustomAttribute);
            routine.ReturnType = Types.String;
        }
        else if (anonymous.ReturnType is not null)
        {
            var afterResult = (anonymous.Declarations.Count > 0 ? anonymous.Declarations[0].FirstToken() : null) ?? anonymous.Block.FirstToken();
            routine.ReturnType = ResolveResultType(anonymous.ReturnType, scope, afterResult);
        }
        var locals = new SymbolTable();
        routine.Locals = locals;
        foreach (var parameter in routine.Parameters) locals.Add(parameter);
        if (routine.ReturnType is not null) locals.Add(new VariableSymbol("Result", VariableKind.Result, null) { Container = routine, Type = routine.ReturnType });
        // A function the parser read among statements without its result (Parser.ParseRoutineStatement): its Result of no
        // type, whose uses nothing reports, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A Unit's Sections After
        // initialization and finalization Read as dcc64", its probes).
        else if (kind == RoutineKind.Function && anonymous.Colon is null)
            locals.Add(new VariableSymbol("Result", VariableKind.Result, null) { Container = routine, Type = undeclaredType });
        var inner = new Scope(locals, scope, routine);
        BindDeclarations(anonymous.Declarations, inner, routine, Section.Local);
        int outerLoops = loopDepth;
        loopDepth = 0;
        anonymousDepth++;
        var outerAnonymous = anonymousBeingBound;
        anonymousBeingBound = new AnonymousBeingBound(anonymous, routine, recordSelf);
        captureErrors = !ErrorReported();
        BindStatement(anonymous.Block, new Scope(new SymbolTable(), inner));
        captureErrors = !ErrorReported();
        anonymousBeingBound = outerAnonymous;
        anonymousDepth--;
        loopDepth = outerLoops;
    }

    /// <summary>
    /// Whether an anonymous method's parameters or result have a syntax error of the main source's
    /// (PascalCompilation.HasSyntaxErrors): dcc64 37.0 takes it in error then, R := procedure(S: string[5]) begin end no
    /// E2010 whatever R's type.
    /// </summary>
    bool HeadingHasSyntaxError(AnonymousMethodExpressionSyntax anonymous) =>
        compilation.HasSyntaxErrors(anonymous.Keyword.Source)
        && (anonymous.Parameters?.GetDiagnostics().Count > 0 || anonymous.ReturnType?.GetDiagnostics().Count > 0 || anonymous.Colon?.IsMissing == true);

    /// <summary>An anonymous method whose block is being bound: its syntax, its routine and the record's Self around it (RecordSelf).</summary>
    sealed record AnonymousBeingBound(AnonymousMethodExpressionSyntax Syntax, RoutineSymbol Routine, VariableSymbol? RecordSelf);

    /// <summary>The innermost anonymous method whose block is being bound (BindAnonymousMethod); null outside any.</summary>
    AnonymousBeingBound? anonymousBeingBound;

    /// <summary>
    /// Whether E2555 is reported at the names read now: no error had been reported when the anonymous method being bound began,
    /// or when the last anonymous method nested in it ended, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2555 Only in
    /// the First Anonymous Method That Has One"): an anonymous method begun after an error reports none, nor the rest of one
    /// after a nested anonymous method ended with an error reported, but one begun before any error reports each of its own,
    /// however many errors come in between.
    /// </summary>
    bool captureErrors;

    /// <summary>The names checked for E2555 (CheckCapture), each once however often it is bound.</summary>
    readonly HashSet<SyntaxNode> capturesChecked = [];

    /// <summary>The routines an anonymous method captured from what dcc64 37.0 reports at their end, the first name it captured of each (CheckCapture, EndOfRoutine).</summary>
    readonly Dictionary<RoutineSymbol, string> capturedAtEnd = [];

    /// <summary>Whether an error has been reported, or is held to be (Holding).</summary>
    bool ErrorReported()
    {
        if (compilation.HasErrors) return true;
        foreach (var list in holdings)
            if (list.Exists(diagnostic => diagnostic.Diagnostic.Severity >= DiagnosticSeverity.Error)) return true;
        return false;
    }

    /// <summary>
    /// A name bound in the block of the anonymous method being bound (not a nested one's, not its declarations'): E2555 where it
    /// uses what the anonymous method cannot capture, a var, out or const [Ref] parameter, an open array parameter, the Result
    /// or the name of a function around it assigned, a nested routine of a routine around it, or a record's Self named,
    /// reported where captureErrors says; a record's member named without Self, and the name of a function that is no method
    /// assigned, leave the routine to report E2555 for Self or Result at its end (EndOfRoutine), as dcc64 37.0 reports them
    /// there.
    /// </summary>
    void CheckCapture(SyntaxNode node, Symbol symbol)
    {
        if (anonymousBeingBound is not { } anonymous || node is not IdentifierNameSyntax name || name.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>() != anonymous.Syntax
            || name.Span.Start < anonymous.Syntax.Block.Span.Start || name.Span.End > anonymous.Syntax.Block.Span.End || !capturesChecked.Add(name))
            return;
        var routine = anonymous.Routine;
        var recordSelf = anonymous.RecordSelf;
        var (captured, owner, atEnd) = symbol switch
        {
            ParameterSymbol parameter when ParameterNotCaptured(parameter) => (parameter.Name, parameter.Container, false),
            VariableSymbol { VariableKind: VariableKind.Result } result => ("Result", result.Container, false),
            // The name of a function around it assigned, its Result (TO-DO-PAS "Native Pascal: A Method's Name Assigned as Its
            // Result"): a method's at the name, another function's at its end.
            RoutineSymbol when name.Parent is AssignmentStatementSyntax assignment && assignment.Target == name
                && FunctionNamed(name, routine.Container) is { } function => ("Result", function, function.Container is not TypeSymbol),
            VariableSymbol self when self == recordSelf => ("Self", self.Container, false),
            // A member of the record's Self named without it: Self at its method's end.
            { } member when recordSelf is not null && MemberOfSelf(name, member, recordSelf) => ("Self", recordSelf.Container, true),
            // A nested routine of a routine around it (Inner, X := Value, @Inner, the nested routine it is in), called,
            // read or its address taken, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: E2555 for an Anonymous Method
            // Naming a Nested Routine"); a global routine or a method it may name.
            RoutineSymbol { Container: RoutineSymbol around } nested => (nested.Name, around, false),
            _ => ((string?)null, (Symbol?)null, false),
        };
        if (captured is null || owner == routine) return;
        if (atEnd)
        {
            if (owner is RoutineSymbol around) capturedAtEnd.TryAdd(around, captured);
        }
        else if (captureErrors) Report(name, (s, t) => BindingErrors.CannotCapture(s, t, captured));
    }

    /// <summary>
    /// Whether a parameter is one no anonymous method captures (E2555; a nested routine uses each): a var or out one; an open
    /// array one, an array of const too, of a value, const or var one alike (TO-DO-PAS "Native Pascal: An Outer Routine's Open
    /// Array Parameter in a Nested Routine", its probes); a const [Ref] one, the caller's variable ([Ref] const and [Ref] alone
    /// are captured); an untyped one (const X), read, cast, passed on or its address taken (TO-DO-PAS "Native Pascal: E2555 for
    /// an Untyped const Parameter in an Anonymous Method", its probes); as dcc64 37.0 refuses them.
    /// </summary>
    static bool ParameterNotCaptured(ParameterSymbol parameter) => parameter switch
    {
        { Modifier: ParameterModifier.Var or ParameterModifier.Out } => true,
        { Type: { } opened } when TypeRelations.Root(opened).TypeKind is TypeKind.OpenArray or TypeKind.ArrayOfConst => true,
        { Modifier: ParameterModifier.ConstRef, Declaration: ParameterSyntax syntax } when DeclaresRef(syntax.ModifierAttributes) => true,
        { Type: null } => true,
        _ => false,
    };

    /// <summary>
    /// A method of a record, an old-style object or a helper of a type that is no class given to a reference to type (RF :=
    /// Show, Self.Show, R.Show, Inner.Show, PR^.Show, L[0].Show, TRec(X).Show, Me.Show, TakeRF(Show), [Show], a with
    /// statement's record's Show), a method that takes the place it is named on by reference: dcc64 37.0 refuses it where that
    /// place starts with a variable no anonymous method captures (PlaceNotCaptured), E2555 for that variable at the end of the
    /// outermost routine around, the first so once, where no error has been reported then (EndOfRoutine), as it reports a
    /// nested routine given to one (TO-DO-PAS "Native Pascal: E2555 for a Record's Own Method Given to a Reference to Function
    /// in Its Methods", its probes). A class's method, a static one, and one named on a local, a value or const parameter, a
    /// global, a class var or a call's result are taken; a method pointer of object takes each. Outside any routine, in an
    /// anonymous method of a program's block or of a unit's initialization or finalization, E2555 at their end (EndOfBlock).
    /// </summary>
    void RecordMethodCaptured(ExpressionSyntax syntax, RoutineSymbol method)
    {
        if (method.IsStatic || method.IsClassMethod || method.RoutineKind == RoutineKind.Operator || method.Container is not TypeSymbol owner
            || !SelfByReference(owner))
            return;
        var captured = syntax switch
        {
            IdentifierNameSyntax bare => PlaceNotCaptured(bare),
            MemberAccessExpressionSyntax access => PlaceNotCaptured(access.Expression),
            _ => null,
        };
        if (captured is null) return;
        if (routineBeingBound is not { } around)
        {
            capturedAtBlockEnd ??= captured;
            return;
        }
        while (around.Container is RoutineSymbol outer) around = outer;
        capturedAtEnd.TryAdd(around, captured);
    }

    /// <summary>The first name an anonymous method in a program's block or a unit's initialization or finalization captured that dcc64 37.0 reports at their end (RecordMethodCaptured, EndOfBlock).</summary>
    string? capturedAtBlockEnd;

    /// <summary>
    /// A program's block, or a unit's initialization and finalization, bound: E2555 for what an anonymous method in them
    /// captured that dcc64 37.0 reports at their end (RecordMethodCaptured: a record's method named on the anonymous method's
    /// own var, out, const [Ref], open array or untyped parameter or on its Result, given to a reference to type), the first
    /// once, where no error has been reported by then, at the token given: the block's end, a unit's finalization, else the
    /// unit's end, whichever section the anonymous method is in (TO-DO-PAS "Native Pascal: E2555 for an Anonymous Method's
    /// Own Parameter in a Program's Block or a Unit's Initialization, as dcc64", its probes).
    /// </summary>
    void EndOfBlock(SyntaxToken? end)
    {
        var captured = capturedAtBlockEnd;
        capturedAtBlockEnd = null;
        if (captured is null || end is null || end.IsMissing || ErrorReported()) return;
        Report(end, (s, t) => BindingErrors.CannotCapture(s, t, captured));
    }

    /// <summary>Whether a type's instance members take Self by reference: a record's, an old-style object's, a helper's of a type that is no class.</summary>
    static bool SelfByReference(TypeSymbol type) => TypeRelations.Root(type) switch
    {
        { TypeKind: TypeKind.Helper, ElementType: { } extended } => TypeRelations.Root(extended).TypeKind is not (TypeKind.Class or TypeKind.ClassReference),
        { TypeKind: TypeKind.Record } => true,
        _ => false,
    };

    /// <summary>
    /// The variable no anonymous method captures that a place starts with, through fields, elements, dereferences, calls and
    /// typecasts (R of R.Inner, PR^, L[0], R.Me, TRec(R)), a with statement's object for a member it names: a parameter
    /// ParameterNotCaptured takes, Result, or a record's Self, named or a member of it named without it ("Self"), as dcc64 37.0
    /// names it in E2555 for a record's method given to a reference to type (RecordMethodCaptured); null for any other.
    /// </summary>
    string? PlaceNotCaptured(ExpressionSyntax place)
    {
        switch (place)
        {
            case ParenthesizedExpressionSyntax parenthesized: return PlaceNotCaptured(parenthesized.Expression);
            case MemberAccessExpressionSyntax access: return PlaceNotCaptured(access.Expression);
            case IndexExpressionSyntax index: return PlaceNotCaptured(index.Expression);
            case DereferenceExpressionSyntax dereference: return PlaceNotCaptured(dereference.Expression);
            // A typecast's value (TRec(X)), else the routine called (R.Me(1), Make(R) of a global Make, which captures nothing).
            case InvocationExpressionSyntax { Arguments.Arguments: [var value] } cast when compilation.GetSymbol(cast.Expression) is TypeSymbol:
                return PlaceNotCaptured(value.Expression);
            case InvocationExpressionSyntax call: return PlaceNotCaptured(call.Expression);
            case IdentifierNameSyntax name:
                if (compilation.GetWith(name) is { } with) return PlaceNotCaptured(with);
                return compilation.GetSymbol(name) switch
                {
                    ParameterSymbol parameter when ParameterNotCaptured(parameter) => parameter.Name,
                    VariableSymbol { VariableKind: VariableKind.Result } => "Result",
                    VariableSymbol { VariableKind: VariableKind.Self, Type: { } type } when TypeRelations.Root(type).TypeKind is not (TypeKind.Class or TypeKind.ClassReference) => "Self",
                    // A member of the record's Self named without it.
                    FieldSymbol { IsClassVar: false, Container: TypeSymbol owner } when SelfByReference(owner) => "Self",
                    PropertySymbol { IsClassProperty: false, Container: TypeSymbol owner } when SelfByReference(owner) => "Self",
                    RoutineSymbol { IsClassMethod: false, IsStatic: false, Container: TypeSymbol owner } member when member.RoutineKind != RoutineKind.Operator
                        && SelfByReference(owner) => "Self",
                    _ => null,
                };
            default: return null;
        }
    }

    /// <summary>
    /// A routine's body bound: E2555 at its block's end for what an anonymous method in it captured that dcc64 37.0 reports
    /// there (CheckCapture: a record's Self used through a member named without it, a function's name assigned), the first
    /// once, where no error has been reported, as dcc64 reports it.
    /// </summary>
    void EndOfRoutine(RoutineBodySyntax body, RoutineSymbol routine)
    {
        if (!capturedAtEnd.Remove(routine, out var captured) || ErrorReported()) return;
        var end = body.Block is CompoundStatementSyntax compound ? compound.EndKeyword : body.Block.LastToken();
        if (end is not null) Report(end, (s, t) => BindingErrors.CannotCapture(s, t, captured));
    }

    /// <summary>
    /// The Self of the method around a place where it is a record's, or the value of a type that is not a class that a
    /// helper's method extends, which the method takes by reference; null where it is an object or a class reference, or
    /// where there is no method around.
    /// </summary>
    static VariableSymbol? RecordSelf(Scope scope) =>
        scope.Lookup("Self")?.OfType<VariableSymbol>().FirstOrDefault(self => self.VariableKind == VariableKind.Self) is { Type: { } type } self
        && TypeRelations.Root(type).TypeKind is not (TypeKind.Class or TypeKind.ClassReference) ? self : null;

    /// <summary>The class Self refers to where it is a class reference (a class method's that is not static, a routine's nested in one); null elsewhere.</summary>
    static TypeSymbol? ClassOfSelf(Scope scope) =>
        scope.Lookup("Self")?.OfType<VariableSymbol>().FirstOrDefault(self => self.VariableKind == VariableKind.Self) is { Type: { } type }
        && TypeRelations.Root(type) is { TypeKind: TypeKind.ClassReference, ElementType: { } referenced } ? TypeRelations.Root(referenced) : null;

    /// <summary>
    /// Whether a name is a member of a record's Self named without it: a field, a property or a method, not a class var,
    /// a class property or a static method, of the record or of the helper whose method it is; not a name after a dot
    /// or a with statement's object's member.
    /// </summary>
    bool MemberOfSelf(IdentifierNameSyntax name, Symbol member, VariableSymbol self)
    {
        if (name.Parent is MemberAccessExpressionSyntax access && access.Name == name || compilation.GetWith(name) is not null) return false;
        if (member.Container is not TypeSymbol owner || owner != self.Type && owner != self.Container?.Container) return false;
        return member switch
        {
            FieldSymbol field => !field.IsClassVar,
            PropertySymbol property => !property.IsClassProperty,
            RoutineSymbol method => !method.IsClassMethod && !method.IsStatic && method.RoutineKind != RoutineKind.Operator,
            _ => false,
        };
    }

    /// <summary>
    /// Whether an anonymous method converts to a type: a <c>reference to</c> type of its signature (TO-DO-PAS "Native
    /// Pascal: Anonymous Methods and Method Pointers"), as Delphi takes it, NativeInt as Int64 (TypeRelations.SameOverload;
    /// TO-DO-PAS "Native Pascal: NativeInt as Int64 in Signatures"); not a plain procedural type or a method pointer.
    /// </summary>
    bool AnonymousFits(AnonymousMethodExpressionSyntax anonymous, TypeSymbol target) =>
        TypeRelations.Root(target) is { TypeKind: TypeKind.Procedural, IsReference: true, Signature: { } signature }
        && compilation.GetSymbol(anonymous) is RoutineSymbol routine && TypeRelations.SameOverload(signature, routine);

    /// <summary>An expression without the parentheses around it.</summary>
    static ExpressionSyntax WithoutParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
        return expression;
    }

    // ----- Names in declarations -----

    /// <summary>
    /// A name where a declaration needs one (a type's, an export's): an identifier by the lookup rules, a dotted one by
    /// its longest unit prefix or through types' members (<c>TOuter.TInner</c>). E2003 where it names nothing; for a name
    /// reported undeclared before, nothing, or as a type (<paramref name="asType"/>) E2007, E2005 in a routine's heading and as a
    /// heritage's type (heritageName), nothing as a pending target (Binder.cs, "Names no scope declares"); a unit's finalization
    /// as a type, its own errors (ReportFinalizationAsType).
    /// </summary>
    List<Symbol>? LookupName(NameSyntax name, Scope scope, bool asType = false)
    {
        switch (name)
        {
            case IdentifierNameSyntax or GenericNameSyntax:
                var identifier = name.FirstToken()!;
                var found = scope.Lookup(identifier.ValueText);
                // A generic type's name past nearer types of the name with other numbers of type parameters, as Delphi's; a
                // name without type arguments past nearer generic types of the name, to a type without type parameters
                // where one is further out (System.Classes' TList past System.Generics.Collections' TList<T>, TO-DO-PAS
                // "Native Pascal: A Type's Name Without Type Arguments Past Generic Types of the Name").
                int arity = name is GenericNameSyntax generic ? generic.TypeArguments.Arguments.Count : 0;
                if (found is not null && found.Any(symbol => symbol is TypeSymbol) && !found.Any(symbol => symbol is TypeSymbol type && type.Arity == arity))
                    found = scope.LookupArity(identifier.ValueText, arity) ?? found;
                if (found is not null) return found;
                var unit = scope.LookupUnit(identifier.ValueText);
                if (unit is not null) return [unit];
                if (scope.InOpaqueScope()) return null;
                // &finalization: the finalization of a unit in scope (FinalizationIn), reported as a routine's name (ResolveTypeName).
                if (asType && name is IdentifierNameSyntax && IsFinalization(identifier) && FinalizationIn(scope) is { } finalization) return [finalization];
                if (!IsUndeclared(identifier.ValueText, scope))
                {
                    // A generic type's name is named with its arity, as dcc64 37.0 names it ('Foo<>' of Foo<Integer>, 'Foo<,>';
                    // TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as dcc64", its probes).
                    var shown = name is GenericNameSyntax ? $"{identifier.ValueText}<{new string(',', arity - 1)}>" : identifier.ValueText;
                    Report(identifier, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, shown));
                    DeclareUndeclared(identifier.ValueText, scope);
                }
                else if (asType && (inHeading > 0 || name == heritageName)) Report(identifier, (s, t) => BindingErrors.NotATypeIdentifier(s, t, identifier.ValueText));
                // A pointer's target or a class reference's class bound at its type section's end (^TMissing, class of TMissing)
                // nothing, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2005 for an Undeclared Identifier Named Again
                // in a Class's Heritage, as dcc64", its probes).
                else if (asType && typeNames != TypeNames.PendingTargets) Report(identifier, BindingErrors.ConstantOrTypeExpected);
                return null;
            case QualifiedNameSyntax qualified:
                var right = IdentifierOf(qualified.Right);
                var first = qualified.FirstToken()!.ValueText;
                List<Symbol>? container = null;
                if (qualified.Left is not GenericNameSyntax && !ContainsGeneric(qualified.Left) && scope.Lookup(first) is null
                    && scope.LookupUnit(NameOf(qualified.Left)) is { } qualifier)
                {
                    compilation.Reference(qualified.Left, qualifier);
                    container = [qualifier];
                }
                else container = LookupName(qualified.Left, scope);
                if (container is null) return null;
                // A generic type with its type arguments (TList<Integer>.TEnumerator): its instance, whose nested types are its
                // own (TO-DO-PAS "Native Pascal: Generic Types Declared Forward and Nested Types").
                if (qualified.Left is GenericNameSyntax or QualifiedNameSyntax { Right: GenericNameSyntax } && container.Any(s => s is TypeSymbol { Arity: > 0 })
                    && ResolveTypeName(qualified.Left, scope) is { TypeKind: not TypeKind.Error, GenericDefinition: not null } instance)
                    container = [instance];
                List<Symbol>? member = null;
                bool report = false;
                // A name without type arguments before the dot is the type of none where the name has one beside generic types
                // (G.Inner beside G<T>, the core's ConfiguredTaskAwaitable.ConfiguredTaskAwaiter), as dcc64 37.0 finds it.
                var outer = qualified.Left is GenericNameSyntax or QualifiedNameSyntax { Right: GenericNameSyntax } ? container[0]
                    : container.FirstOrDefault(s => s is not TypeSymbol { Arity: > 0 }) ?? container[0];
                switch (outer)
                {
                    case UnitSymbol owner:
                        member = UnitMembers(owner, right.ValueText, scope);
                        report = true;
                        break;
                    case TypeSymbol type when type.TypeKind is not (TypeKind.Error or TypeKind.TypeParameter):
                        member = FindMember(type, right.ValueText);
                        report = type.Members is not null && !HasUnknownAncestor(type);
                        break;
                }
                // System.finalization, U.finalization: the unit's finalization (FinalizationOf); U.U, its initialization procedure,
                // named after it (dcc64 37.0's E2007, E2005 'U'); each reported as a routine's name (ResolveTypeName).
                if (member is null && asType && outer is UnitSymbol owning)
                {
                    if (IsFinalization(right) && FinalizationOf(owning, scope) is { } unitFinalization) return [unitFinalization];
                    if (owning.UnitKind == UnitKind.Unit && string.Equals(right.ValueText, owning.Name, StringComparison.OrdinalIgnoreCase))
                        return [owning.InitializationRoutine ??= new RoutineSymbol(owning.Name, RoutineKind.Procedure, null) { Container = owning }];
                }
                if (member is null && report) Report(right, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, right.ValueText));
                return member;
            default:
                return null;
        }
    }

    /// <summary>Whether a name is finalization, the reserved word read as a name (System.finalization, &amp;finalization).</summary>
    static bool IsFinalization(SyntaxToken name) => string.Equals(name.ValueText, "finalization", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A unit's finalization as a procedure, Finalization, which dcc64 37.0 gives every unit (TO-DO-PAS "Native Pascal: A Unit's
    /// Finalization and Initialization Called as Procedures", its probes): <c>U.finalization;</c> runs the unit's finalization
    /// section and finalizes its globals, once (its finalization at the program's end then does nothing; Lowerer.ClassConstructors.cs'
    /// UnitParts), and a procedural variable takes it; where a type should be it is a routine's name (E2007, E2005
    /// 'Finalization', E2622; ReportNotAType). A program and a library have none, nor a C# namespace's view or a C# library;
    /// a unit's own is named in its finalization section alone, as dcc64's (in its routines E2003). Null where there is none.
    /// </summary>
    RoutineSymbol? FinalizationOf(UnitSymbol unit, Scope scope)
    {
        if (unit is not { UnitKind: UnitKind.Unit, View: null, CSharpLibrary: null }) return null;
        if (!inFinalization && UnitOf(scope) == unit) return null;
        return unit.FinalizationRoutine ??= new RoutineSymbol("Finalization", RoutineKind.Procedure, null) { Container = unit };
    }

    /// <summary>
    /// &amp;finalization named alone: the finalization of the unit dcc64 37.0 finds it in, the unit's own in its finalization
    /// section, else the last unit used, its implementation's then its interface's, System's where it uses none
    /// (FinalizationOf; its probes: a program's of `uses UA, UB` is UB's). Null where none is.
    /// </summary>
    RoutineSymbol? FinalizationIn(Scope scope)
    {
        if (UnitOf(scope) is not { } unit) return null;
        if (FinalizationOf(unit, scope) is { } own) return own;
        foreach (var used in Enumerable.Reverse(unit.ImplementationUses).Concat(Enumerable.Reverse(unit.InterfaceUses)))
            if (FinalizationOf(used, scope) is { } found) return found;
        return null;
    }

    /// <summary>The unit or program whose code a scope is in.</summary>
    static UnitSymbol? UnitOf(Scope scope)
    {
        for (Scope? current = scope; current is not null; current = current.Parent)
            if (current.Owner is UnitSymbol unit) return unit;
        return null;
    }

    /// <summary>
    /// A name of no type where a type should be, of <paramref name="symbol"/>, as dcc64 37.0
    /// reports it (TO-DO-PAS "Native Pascal: A Variable, Routine or Constant Used as a Type, as dcc64 Reports It", its probes):
    /// E2005 naming it as it is declared ('Count' of count, dcc64's 'Writeln' and 'Readln' of System's) where only a type's
    /// name stands (TypeNameOnly), E2622 as an inline variable's type; elsewhere, where dcc64 reads a subrange's low bound, a
    /// constant's (an enumeration's value, Pi) E2029 "'..' expected" at the token after it (after a typed constant's or an
    /// initialized variable's value, which dcc64 reads on), E2026 for a System routine called without parentheses (WriteLn,
    /// Halt, Exit, Eof), E2097 for Break and Continue, E2078 for Fail, E2029 "'(' expected" at the token after another routine
    /// dcc64 compiles itself (Length, SizeOf, Inc), and E2007 for a variable's, a typed constant's, a parameter's and any
    /// other routine's (Sin, Move, ParamStr, a program's own). A unit's name is E2029 "'.' expected" anywhere.
    /// </summary>
    void ReportNotAType(NameSyntax name, SyntaxToken at, Symbol? symbol)
    {
        // A unit's name alone: E2029 "'.' expected" at the token after it, wherever it stands, as dcc64 37.0 reads on for a
        // member of the unit (the errors of its reading after that left out).
        if (symbol is UnitSymbol)
        {
            if (TokensAfter(name, 1) is [var dot]) Report(dot, (s, t) => AsterErrors.Expected(s, t, "'.'", DescribeToken(dot)));
            return;
        }
        if (TypeNameOnly(name))
        {
            var shown = symbol switch
            {
                RoutineSymbol { Intrinsic: Intrinsic.WriteLn } => "Writeln",
                RoutineSymbol { Intrinsic: Intrinsic.ReadLn } => "Readln",
                _ => symbol?.Name ?? at.ValueText,
            };
            Report(at, (s, t) => BindingErrors.NotATypeIdentifier(s, t, shown));
            return;
        }
        if (name.Parent is InlineVarStatementSyntax)
        {
            Report(at, BindingErrors.TypeIdentifierExpected);
            return;
        }
        switch (symbol)
        {
            case ConstantSymbol { IsTyped: false } or RoutineSymbol { Intrinsic: Intrinsic.Pi }:
                SyntaxNode bound = name.Parent switch
                {
                    ConstDeclarationSyntax { Value: var value } => value,
                    VarDeclarationSyntax { Initializer: { } initializer } => initializer,
                    _ => name,
                };
                if (TokensAfter(bound, 1) is [var found]) Report(found, (s, t) => AsterErrors.Expected(s, t, "'..'", DescribeToken(found)));
                break;
            case RoutineSymbol { Intrinsic: Intrinsic.Eof or Intrinsic.Eoln or Intrinsic.Exit or Intrinsic.Halt or Intrinsic.Read
                or Intrinsic.ReadLn or Intrinsic.RunError or Intrinsic.Write or Intrinsic.WriteLn }:
                Report(at, BindingErrors.ConstantExpressionExpected);
                break;
            case RoutineSymbol { Intrinsic: Intrinsic.Break or Intrinsic.Continue }:
                Report(at, BindingErrors.BreakOutsideLoop);
                break;
            case RoutineSymbol { Intrinsic: Intrinsic.Fail }:
                Report(at, BindingErrors.FailOutsideObjectConstructor);
                break;
            case RoutineSymbol { Intrinsic: not (Intrinsic.None or Intrinsic.Move) and var intrinsic } when EmptyParenthesesOverloads(intrinsic) != true:
                // dcc64 reads the token after it as its '(' and goes on to its arguments: of a routine of two arguments or more
                // (ArgumentsBeforeEnd's, Copy's, the Atomic exchanges'), E2029 at a begin or an end after the semicolon, as after
                // one named as a statement (what it reads in another token's place left out).
                var after = TokensAfter(name, 2);
                if (after.Count == 0) break;
                var next = after[0];
                Report(next, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(next)));
                var wanted = ArgumentsBeforeEnd(intrinsic)
                    ?? (intrinsic is Intrinsic.Copy or Intrinsic.AtomicCmpExchange or Intrinsic.AtomicExchange ? "Expression" : null);
                if (wanted is not null && next.Kind == SyntaxKind.SemicolonToken && after.Count > 1 && after[1].Kind is SyntaxKind.BeginKeyword or SyntaxKind.EndKeyword)
                    Report(after[1], (s, t) => AsterErrors.Expected(s, t, wanted, DescribeToken(after[1])));
                break;
            default:
                Report(at, BindingErrors.ConstantOrTypeExpected);
                break;
        }
    }

    /// <summary>
    /// Whether a type's name stands where dcc64 37.0 takes only a type's name, no subrange's constant: a parameter's type (an
    /// open array's element too), a routine's or a procedural type's result, a property's type, a pointer's target and a class
    /// reference's class; not a type declaration's, a variable's, a typed constant's, a field's, an array's or a set's element,
    /// a file's or a type argument (its probes of System.finalization and System.RandSeed). A type declaration's after type
    /// is a type's name only (TA = type Low;, type N; of a constant or a variable: E2005; TO-DO-PAS "Native Pascal: A Type
    /// Declaration's Last Errors, as dcc64", its probes).
    /// </summary>
    static bool TypeNameOnly(NameSyntax name) => name.Parent switch
    {
        ParameterSyntax or RoutineHeadingSyntax or ProceduralTypeSyntax or PropertyDeclarationSyntax or PointerTypeSyntax or ClassOfTypeSyntax => true,
        TypeDeclarationSyntax { TypeKeyword: not null } => true,
        ArrayTypeSyntax { Indexes.Count: 0, Parent: ParameterSyntax } => true,
        _ => false,
    };

    static bool ContainsGeneric(NameSyntax name) => name switch
    {
        GenericNameSyntax => true,
        QualifiedNameSyntax qualified => ContainsGeneric(qualified.Left) || qualified.Right is GenericNameSyntax,
        _ => false,
    };

    /// <summary>
    /// A variable's, a field's, a parameter's or a type declaration's type named past a first name no scope declares, nor a
    /// unit (V: Unit1.TMissing): dcc64 37.0's parser ends the type at the first dot, "';' expected but '.' found" there (a
    /// parameter's "';', ')' or '='"), and reads the name after it as the next declaration's, after the E2003 of the first
    /// (TO-DO-PAS "Native Pascal: The Parser Reading On After (X).Y, a Deprecated Enumeration and a Qualified Undeclared
    /// Type, as dcc64", its probes): forced for the main source's second parse (Parser.ForceQualifiedTypeEnd).
    /// </summary>
    void ForceQualifiedTypeEnd(NameSyntax name, Scope scope)
    {
        if (name is not QualifiedNameSyntax qualified || StartsWithUnit(qualified, scope) || scope.Lookup(name.FirstToken()!.ValueText) is not null) return;
        string? expected = name.Parent switch
        {
            ParameterSyntax parameter when parameter.Type == name => "';', ')' or '='",
            VarDeclarationSyntax variable when variable.Type == name => "';'",
            TypeDeclarationSyntax type when type.Type == name => "';'",
            _ => null,
        };
        if (expected is null) return;
        var dot = qualified.Dot;
        for (var left = qualified.Left; left is QualifiedNameSyntax inner; left = inner.Left) dot = inner.Dot;
        compilation.ForceError(dot, expected);
    }

    /// <summary>
    /// The type of an ordinal true constant's name where a type is (J: C;, J: E of an enumeration's E, J: True), after its
    /// "'..' expected" (ReportNotAType): the subrange of the constant alone, of its type, as dcc64 37.0 takes it, so that a
    /// value of another type is E2010 'Integer', 'Char', 'Boolean' or 'Enumeration' (BindSubrange; TO-DO-PAS "Native Pascal: A
    /// Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes); null for
    /// any other name.
    /// </summary>
    TypeSymbol? ConstantAloneSubrange(NameSyntax name, Symbol? symbol, Scope scope)
    {
        // Not where an initializer or a typed constant's value follows (K: C = 0;), which dcc64 reads into the low bound
        // (ReportNotAType: its "'..' expected" after the value).
        if (symbol is not ConstantSymbol { IsTyped: false } constant || TypeNameOnly(name)
            || name.Parent is InlineVarStatementSyntax or ConstDeclarationSyntax or VarDeclarationSyntax { Initializer: not null }
            || OrdinalOf(constant.Value) is not { } value)
            return null;
        var host = constant.Type is { } typed ? TypeRelations.Root(typed) : constant.Value switch
        {
            bool => Types.Boolean,
            char => Types.Char,
            _ => Types.Integer,
        };
        if (host.TypeKind == TypeKind.Integer)
            host = value >= int.MinValue && value <= int.MaxValue ? Types.Integer
                : value >= long.MinValue && value <= long.MaxValue ? Types.Int64 : Types.UInt64;
        if (!IsOrdinalType(host)) return null;
        var alone = new TypeSymbol("", TypeKind.Subrange, name)
        {
            Container = InCode(scope) ? CodeOwner(scope) : scope.Owner, BaseType = host, Low = value, High = value,
        };
        NumberAnonymous(alone, scope.Owner);
        return alone;
    }

    /// <summary>The record, class or object type whose members' declarations a scope is in: the innermost scope's owner, where no routine's or unit's is nearer; null for none (ResolveTypeName).</summary>
    static TypeSymbol? DeclaringType(Scope scope)
    {
        for (Scope? current = scope; current is not null; current = current.Parent)
        {
            if (current.Owner is TypeSymbol { TypeKind: TypeKind.Record or TypeKind.Class } type) return type;
            if (current.Owner is not null) return null;
        }
        return null;
    }

    /// <summary>A type's name: the type of the arity its type arguments give (E2003 where there is none, E2005 where the name is no type's).</summary>
    TypeSymbol ResolveTypeName(NameSyntax name, Scope scope)
    {
        ForceQualifiedTypeEnd(name, scope);
        var last = name is QualifiedNameSyntax qualified ? qualified.Right : (SimpleNameSyntax)name;
        int arity = last is GenericNameSyntax generic ? generic.TypeArguments.Arguments.Count : 0;
        List<TypeSymbol> typeArguments = [];
        if (last is GenericNameSyntax withArguments)
            foreach (var argument in withArguments.TypeArguments.Arguments) typeArguments.Add(ResolveType(argument, scope));
        var found = LookupName(name, scope, asType: true);
        if (found is null) return errorType;
        // A field or a property is never a type: a type's name past a nearer field of the name (a record's hIconSm: HICON after
        // its field hIcon, Delphi's WNDCLASSEX), as Delphi finds it (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Smaller
        // Constructs").
        if (name is not QualifiedNameSyntax && found.TrueForAll(symbol => symbol is FieldSymbol or PropertySymbol)
            && scope.LookupArity(IdentifierOf(last).ValueText, arity) is { } further)
            found = further;
        TypeSymbol? type = null;
        foreach (var symbol in found)
            if (symbol is TypeSymbol t && t.Arity == arity) { type = t; break; }
        if (type is null && arity == 0)
            foreach (var symbol in found)
                if (symbol is TypeSymbol t) { type = t; break; }
        var token = IdentifierOf(last);
        if (type is null)
        {
            if (found.Any(s => s is TypeSymbol)) Report(token, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, token.ValueText));
            // A field where a type of the declaration of a record, a class or an object type should be: the type's own (K: N
            // after N: Integer, a class var's too) dcc64 37.0's E2003, the name then reported undeclared (a method's implementation's
            // heading after its declaration's E2003 E2005 as before); one of a type around a record type declared in it (TFoo:
            // record M: N; end, array of record, ^N, function: N there too) E2124 (TO-DO-PAS "Native Pascal: An Extra
            // Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its
            // probes).
            else if (name is IdentifierNameSyntax && found is [FieldSymbol { Container: TypeSymbol owner } field] && DeclaringType(scope) is { } declared
                && (declared == owner ? !IsUndeclared(token.ValueText, scope) : !field.IsClassVar))
            {
                if (declared == owner)
                {
                    Report(token, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, token.ValueText));
                    DeclareUndeclared(token.ValueText, scope);
                }
                else Report(token, (s, t) => BindingErrors.InstanceMemberInaccessible(s, t, token.ValueText));
            }
            else
            {
                ReportNotAType(name, token, found.FirstOrDefault());
                if (ConstantAloneSubrange(name, found.FirstOrDefault(), scope) is { } alone) return alone;
            }
            return errorType;
        }
        // A record's, an old-style object's, an array's or a set's own name inside its declaration (NeededComplete): dcc64
        // 37.0's E2086 (T = record X: T; end;, T = array of T;, T = set of T;; TO-DO-PAS "Native Pascal: A Type Declaration's
        // Last Errors, as dcc64", its probes).
        if (arity == 0 && NeededComplete(name, type)) Report(token, (s, t) => BindingErrors.TypeNotCompletelyDefined(s, t, type.Name));
        // A generic type with its type arguments: its instance (Binder.Generics.cs).
        // Its hints, of a generic type's definition, as many times as dcc64 37.0 warns of them (Binder.Hints.cs).
        WarnHints(found, type, token, TypeNameWarnings(name, scope, arity));
        if (arity > 0 && type.Arity == arity && last is GenericNameSyntax named) type = Construct(type, typeArguments, [.. named.TypeArguments.Arguments]);
        if (type.GenericDefinition is not null) NoteNamedInstance(type);
        compilation.Reference(name, type);
        return type;
    }

    /// <summary>
    /// Whether <paramref name="name"/> names <paramref name="type"/> inside the type's own declaration where dcc64 37.0 needs
    /// it complete (ResolveTypeName's E2086): a field's type, an array's element, a set's base, not through a pointer, a type
    /// argument (TArray&lt;T&gt;), a class (a class's field of its own type), an interface, a routine's heading, a property, a
    /// constant or a class var.
    /// </summary>
    static bool NeededComplete(NameSyntax name, TypeSymbol type)
    {
        if (type.Declaration is not TypeDeclarationSyntax { TypeParameters: null } declaration) return false;
        for (var node = name.Parent; node is not null; node = node.Parent)
        {
            if (node == declaration) return true;
            if (node is PointerTypeSyntax or TypeArgumentListSyntax or ProceduralTypeSyntax or ParameterSyntax or RoutineDeclarationSyntax
                or RoutineHeadingSyntax or PropertyDeclarationSyntax or InterfaceTypeSyntax or ConstDeclarationSyntax or ClassOfTypeSyntax
                or HelperTypeSyntax or ClassTypeSyntax { Keyword.Kind: SyntaxKind.ClassKeyword } or VarSectionSyntax { ClassKeyword: not null })
                return false;
        }
        return false;
    }

    /// <summary>
    /// A name given type arguments (Binder.Generics.cs): a generic type's instance, or the instances of the generic
    /// routines of that arity among the routines it names.
    /// </summary>
    ExpressionInfo WithTypeArguments(ExpressionInfo info, List<TypeSymbol> arguments, List<TypeSyntax> syntax, SyntaxNode node)
    {
        var at = syntax.Cast<SyntaxNode>().ToList();
        if (info.IsType && info.Type is { Arity: > 0 } definition && definition.Arity == arguments.Count)
        {
            var instance = Construct(definition, arguments, at);
            NoteNamedInstance(instance);
            compilation.Reference(node, instance);
            return new ExpressionInfo(instance, instance, true, null);
        }
        if (info.Candidates is not { } candidates) return info;
        // Each overload of as many type parameters, their constraints' errors reported once, the first one's, as DCC's
        // (TInterlocked.CompareExchange<Integer> is one E2511 of its two generic overloads).
        var instances = new List<RoutineSymbol>();
        foreach (var candidate in candidates)
            if (candidate.Arity == arguments.Count) instances.Add(Instantiate(candidate, arguments, instances.Count == 0 ? at : null));
        if (instances.Count == 0) return info;
        // The one instance, for a call without parentheses (Named<Double>), which no call's resolution references.
        if (instances.Count == 1) compilation.Reference(node, instances[0]);
        var result = instances.All(i => i.ReturnType == instances[0].ReturnType) ? instances[0].ReturnType : null;
        return new ExpressionInfo(instances[0], result, false, null) { Candidates = instances };
    }
}
