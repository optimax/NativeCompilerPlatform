// The System routines the compiler implements itself (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"):
// their arguments' counts (E2034, E2035) and kinds (E2008, E2064, E2054), and their results' types. A call whose
// arguments are constants is folded first (Binder.Constants.cs); this file types the others.
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

internal sealed partial class Binder
{
    /// <summary>The least and greatest number of arguments a System routine takes; -1 for any number.</summary>
    static (int Min, int Max) IntrinsicArity(Intrinsic intrinsic) => intrinsic switch
    {
        Intrinsic.Break or Intrinsic.Continue or Intrinsic.Fail or Intrinsic.Pi => (0, 0),
        Intrinsic.Eof or Intrinsic.Eoln or Intrinsic.Exit or Intrinsic.Halt or Intrinsic.RunError or Intrinsic.SeekEof
            or Intrinsic.SeekEoln => (0, 1),
        Intrinsic.Assert or Intrinsic.AtomicDecrement or Intrinsic.AtomicIncrement or Intrinsic.Dec or Intrinsic.Dispose
            or Intrinsic.Finalize or Intrinsic.FreeMem or Intrinsic.Inc or Intrinsic.Initialize or Intrinsic.New => (1, 2),
        Intrinsic.Copy or Intrinsic.Reset or Intrinsic.Rewrite => (1, 3),
        Intrinsic.Pos or Intrinsic.AssignFile or Intrinsic.Assign => (2, 3),
        Intrinsic.AtomicExchange or Intrinsic.Exclude or Intrinsic.GetMem or Intrinsic.Include
            or Intrinsic.ReallocMem or Intrinsic.Rename or Intrinsic.Seek or Intrinsic.Slice or Intrinsic.Str
            or Intrinsic.GetDir => (2, 2),
        Intrinsic.SetTextBuf => (2, 3),
        Intrinsic.SetLength => (2, -1),
        Intrinsic.AtomicCmpExchange => (3, 4),
        Intrinsic.BlockRead or Intrinsic.BlockWrite => (3, 4),
        Intrinsic.Delete or Intrinsic.FillChar or Intrinsic.Insert or Intrinsic.Move or Intrinsic.SetString or Intrinsic.Val => (3, 3),
        Intrinsic.Concat => (1, -1),
        Intrinsic.Read or Intrinsic.ReadLn or Intrinsic.Write or Intrinsic.WriteLn => (0, -1),
        _ => (1, 1),
    };

    /// <summary>
    /// The index of the last argument of a System routine that dcc64 37.0 compiles itself, one beyond which is its parser's
    /// E2029 (BindIntrinsicCall; TO-DO-PAS "Native Pascal: A System Routine's Extra Argument as dcc64 Reports It", its
    /// probes): its arity's greatest, SetLength's its array's dimensions (a string's one); -1 for those whose extra argument
    /// is E2034 (the overloads of its System's source, EmptyParenthesesOverloads; Move, Reset, Rewrite), those of any number,
    /// and those taken otherwise (New's and Dispose's constructor or destructor, Ptr's E2091, Slice, Fail, Break, Continue).
    /// Reset's and Rewrite's of an untyped file its third (Reset(F, 1, 2, 3) "')' expected" at the third comma, the rest of
    /// the block not read; TO-DO-PAS "Native Pascal: FilePos's and FileSize's Type and Reset's Extra Arguments, as dcc64",
    /// its probes).
    /// </summary>
    int LastArgument(Intrinsic intrinsic, List<Argument> arguments)
    {
        if (intrinsic is Intrinsic.Reset or Intrinsic.Rewrite && arguments.Count > 0 && arguments[0].Info.Type is { } opened
            && TypeRelations.Root(opened) is { TypeKind: TypeKind.File, ElementType: null } file && !IsTextFile(file))
            return 3;
        if (EmptyParenthesesOverloads(intrinsic) is true || intrinsic is Intrinsic.Move or Intrinsic.Reset or Intrinsic.Rewrite or Intrinsic.New
            or Intrinsic.Dispose or Intrinsic.Ptr or Intrinsic.Slice or Intrinsic.Fail or Intrinsic.Break or Intrinsic.Continue)
            return -1;
        if (intrinsic != Intrinsic.SetLength) return IntrinsicArity(intrinsic).Max;
        if (arguments.Count == 0 || arguments[0].Info.Type is not { } type) return -1;
        int dimensions = 0;
        for (var root = TypeRelations.Root(type); root is { TypeKind: TypeKind.DynamicArray }; root = root.ElementType is { } element ? TypeRelations.Root(element) : null)
            dimensions++;
        return dimensions > 0 ? dimensions + 1 : TypeRelations.Root(type).TypeKind == TypeKind.String ? 2 : -1;
    }

    /// <summary>
    /// A System routine's call, bound (<paramref name="info"/>), in the main source's second parse, whose arguments end at a
    /// comma an error was forced at, before an argument beyond its last (LastArgument: Str(I, S, 1), Length(S, 1)): after
    /// its E2029 there and the call's own diagnostics, dcc64 37.0's E2066 "Missing operator or semicolon" at the token after
    /// the comma, which its flood control leaves out within 10 columns of the E2029, but after a warning between them
    /// (Str(I, S, 1) of a string S, its W1057, among the diagnostics the call's binding reported after
    /// <paramref name="reportedBefore"/> and <paramref name="errorsBefore"/>; TO-DO-PAS "Native Pascal: Str's E2066 and
    /// New's or Dispose's Second Argument, as dcc64", its probes). That rule is the E2066's own, at its own place, for the
    /// call's errors dcc64 gives where its reading is after it (Slice(A, 2, 3)'s E2193 on the next line). Then what dcc64
    /// reports of the argument after the comma, by where the call stands (CommaReading): a name or a word after it read as a
    /// statement (StatementAfterForcedComma), but in another call's arguments "',' or ')' expected" at it in place of the
    /// E2066, and in a condition the condition's end there (ConditionEndAt); a literal or a parenthesis after it, which
    /// dcc64 reads as the operand after an operator missing, the value going on (ValueAfterForcedComma; TO-DO-PAS "Native
    /// Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes). An @ before a name is read as if it
    /// were not there (Length(S, @I): E2066 at I, E2014 'Integer'). An operator after the comma (-, +, not, a bracket), a
    /// call within a larger value or condition, and a call in a for loop's bound or a case's selector are read on as dcc64
    /// reads them (CommaReadOn; TO-DO-PAS "Native Pascal: A System Routine's Extra Argument in an Expression, a for Bound or
    /// a case Selector, as dcc64", its probes). The value as bound; there, the value dcc64 reads in a case's selector, else
    /// none, the errors around the call left to CommaReadOn.
    /// </summary>
    ExpressionInfo AfterForcedComma(InvocationExpressionSyntax call, ExpressionInfo info, int reportedBefore, int errorsBefore,
        Scope scope)
    {
        if (ForcedCommaAfter(call) is not { } comma) return info;
        var source = call.Source!;
        var text = source.Text;
        int start = PositionAfter(source, comma + 1), end = start;
        if (start >= text.Length) return info;
        bool warned = reportedCount - reportedBefore > errorsReported - errorsBefore;
        if (text[start] == '@' && PositionAfter(source, start + 1) is var named && named < text.Length
            && (char.IsLetter(text[named]) || text[named] == '_'))
            start = end = named;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        var span = new TextSpan(start, Math.Max(end - start, 1));
        var (reading, around) = CommaReadingOf(call);
        bool operand = text[start] is '\'' or '#' or '$' or '(' || char.IsDigit(text[start])
            || string.Equals(text.Substring(start, end - start), "nil", StringComparison.OrdinalIgnoreCase);
        bool inverted = end > start && string.Equals(text.Substring(start, end - start), "not", StringComparison.OrdinalIgnoreCase);
        bool name = end > start && !operand && !inverted;
        bool operation = inverted || end == start && text[start] is '-' or '+' or '[';
        // A name after the comma where the call is an argument of a System routine that wants more arguments than those up to
        // it, in a statement or an assignment's value (NextArgumentWanted: S := Copy(Length(S, I), 2), Insert(Length(S, I),
        // S, 1)): read as that routine's next argument (NextArgumentRead; TO-DO-PAS "Native Pascal: A System Routine's Extra
        // Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes).
        if (name)
        {
            var (nextReading, nextAround, nextTop) = CommaTopOf(call);
            if (nextReading is CommaReading.Statement or CommaReading.Assignment && nextTop is not null
                && InnermostOpener(call, nextTop) is { } nextOpener && NextArgumentWanted(call, nextOpener)
                && NextArgumentRead(call, comma, span, nextReading, nextAround!, nextTop, warned, scope) is { } nextRead)
                return nextRead;
        }
        // A statement's call's argument whose tokens after the comma close a bracket first (WriteLn(Length(S, 1]);) is read
        // on as in another opener (CommaReadOn), Write's "',' or ')' expected" at the bracket (TO-DO-PAS "Native Pascal: What
        // Is Left of an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes), as are those where a
        // word that ends no statement is first (Inc(I, Length(S, 1 then J := 'd';: "')' expected but 'THEN' found"; TO-DO-PAS
        // "Native Pascal: What the Parser Reads On After a Bracket, as dcc64", its probes).
        bool bracketFirst = operand && reading == CommaReading.Argument
            && (FirstCloserAfterComma(call, comma) == "]" || SkippedAfterComma(call, comma) is [_, var word, ..] && EndsNoStatement(word.Text));
        if (operation || reading == CommaReading.Other || bracketFirst)
        {
            var (atTop, aroundTop, top) = CommaTopOf(call);
            // A name after the comma ends an if's or a while's condition, and a statement's call's argument (WriteLn(1 +
            // Length(S, I)): "',' or ')' expected"); in a repeat's condition it starts a statement, as after the call alone.
            // In an opener, an index's brackets among them, it is what the opener wants (CloserWanted: A[Length(S, I)], "']'").
            bool condition = atTop == CommaReading.Condition;
            bool ending = condition && aroundTop is IfStatementSyntax or WhileStatementSyntax
                || top is not null && atTop != CommaReading.Other && InnermostOpener(call, top) is not null;
            bool takes = atTop is CommaReading.ForStart or CommaReading.ForEnd or CommaReading.Selector ? name || operand || operation
                : operation ? atTop is CommaReading.Statement or CommaReading.Assignment || condition
                : top != call && (operand && (atTop is CommaReading.Statement or CommaReading.Assignment || condition) || name && ending);
            if (takes)
            {
                var first = inverted ? CommaStart.Not : operation ? CommaStart.Operator : operand ? CommaStart.Operand : CommaStart.Name;
                return CommaReadOn(call, info, comma, span, first, atTop, aroundTop!, top!, warned, scope);
            }
        }
        bool sameLine = source.GetLinePosition(start).Line == source.GetLinePosition(comma).Line;
        // A repeat's condition ends there too, but the name starts a statement after it, as after a statement's call.
        if (name && reading == CommaReading.Condition && around is not RepeatStatementSyntax)
        {
            ConditionEndAt(info, around!, source, span, near: sameLine && start - comma <= 10);
            return info;
        }
        // In a statement's call's arguments, what they want at a name, after what that call's routine reports there
        // (NameInArguments: E2035 where it takes more parameters than those up to the call, P(Length(S, I), 2) of a P of two).
        bool counted = name && reading == CommaReading.Argument;
        int last = warned ? -1 : comma;
        StatementSyntax? enclosingStatement = null;
        if (counted)
        {
            var listed = NameInArguments(call, call.Parent!.Parent!.Parent!, comma, span, scope);
            foreach (var (error, count) in listed) last = ReportAtName(error, count, comma, last);
            // A name in a statement's call's arguments counts as in another call's (CommaReadOn): the call's parenthesis, the
            // statement read from it and its end, none at the comma (Q(Length(S, I)) of a Q of one in each of many routines,
            // E2226 in the 21st; P(Length(S, I), 2) of a P of two in the 17th, its E2035 counted besides; TO-DO-PAS "Native
            // Pascal: What Is Left of an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes).
            extraArgumentsShown.Add((source, comma));
            CountAt(listed[^1].Error, 1);
            // Then what holds the call checked as closed there, the statement's call's own check where NameInArguments gives
            // none (EnclosingAtName: Q(Length(S, I)) of a Q of a string E2010), nothing more reported in the statement's
            // binding after it (checkedApart: Inc(Length(S, I)) Inc's E2064 at the name alone).
            if (CommaTopOf(call) is (CommaReading.Statement, { } statement, { } statementTop)
                && EnclosingAtName(call, call.Parent!.Parent!.Parent!, comma, span, statementTop, statement, scope) is { } enclosing)
            {
                foreach (var (error, count) in enclosing) last = ReportAtName(error, count, comma, last);
                enclosingStatement = (StatementSyntax)statement;
            }
        }
        else
        {
            var missing = AsterErrors.MissingOperatorOrSemicolon(source, span);
            // Left out, it is counted toward E2226 all the same (CountAt), as dcc64 37.0 counts it (TO-DO-PAS "Native Pascal:
            // What Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes: J := Length(S, 1) near or far).
            if (!warned && sameLine && start - comma <= 10) CountAt(missing, 1);
            else
            {
                Reading(new ReadingPosition(source, start), () => Report(missing));
                last = start;
            }
        }
        if (operand && reading is CommaReading.Assignment or CommaReading.Condition or CommaReading.Argument)
            ValueAfterForcedComma(call, comma, last, scope, reading, around!);
        // In an assignment's value, the statement read from a name counts one more after its E2014, as in a call's arguments
        // (I := Length(S, I) in each of many routines, near or far: E2226 in the 26th; TO-DO-PAS "Native Pascal: Errors
        // Counted Toward the Limit Around a System Routine's Extra Argument, as dcc64", its probes).
        else StatementAfterForcedComma(call, comma, last, scope, start, counted || name && reading == CommaReading.Assignment ? 1 : 0);
        if (enclosingStatement is not null) checkedApart = enclosingStatement;
        return info;
    }

    /// <summary>
    /// Where a System routine's call whose arguments end at a forced comma stands (CommaReadingOf), or the expression around
    /// it (CommaTopOf): a statement, an assignment's value, a condition, a statement's call's argument, a for loop's first or
    /// last bound, a case's selector.
    /// </summary>
    enum CommaReading { Statement, Assignment, Condition, Argument, ForStart, ForEnd, Selector, Other }

    /// <summary>
    /// What comes after a forced comma that CommaReadOn reads: a name, an operand (a literal, a parenthesis, nil), an operator
    /// (-, +, a bracket), not; a name read as the next argument of the System routine around the call (NextArgumentRead).
    /// </summary>
    enum CommaStart { Name, Operand, Operator, Not, Argument }

    /// <summary>
    /// The expression a System routine's call whose arguments end at a forced comma is in, through calls' arguments,
    /// parentheses, an index's or a set's brackets and operators (CommaReadOn), what holds it and where it stands: a
    /// statement's call (WriteLn(1 + Length(S, 1))), an assignment's value, an if's or a while's or a repeat's condition, a
    /// for loop's first or last bound, a case's selector; else Other.
    /// </summary>
    static (CommaReading Reading, SyntaxNode? Around, ExpressionSyntax? Top) CommaTopOf(InvocationExpressionSyntax call)
    {
        SyntaxNode node = call;
        while (node.Parent is ArgumentSyntax or SeparatedSyntaxList<ArgumentSyntax> or ArgumentListSyntax or InvocationExpressionSyntax
            or BinaryExpressionSyntax or UnaryExpressionSyntax or ParenthesizedExpressionSyntax or IndexExpressionSyntax or SetConstructorSyntax
            || node.Parent is SeparatedSyntaxList<ExpressionSyntax> { Parent: IndexExpressionSyntax or SetConstructorSyntax })
            node = node.Parent;
        if (node is not ExpressionSyntax top) return (CommaReading.Other, null, null);
        return top.Parent switch
        {
            ExpressionStatementSyntax statement => (CommaReading.Statement, statement, top),
            AssignmentStatementSyntax assignment when assignment.Value == top => (CommaReading.Assignment, assignment, top),
            IfStatementSyntax ifStatement when ifStatement.Condition == top => (CommaReading.Condition, ifStatement, top),
            WhileStatementSyntax whileStatement when whileStatement.Condition == top => (CommaReading.Condition, whileStatement, top),
            RepeatStatementSyntax repeat when repeat.Condition == top => (CommaReading.Condition, repeat, top),
            ForStatementSyntax loop when loop.Start == top => (CommaReading.ForStart, loop, top),
            ForStatementSyntax loop when loop.Finish == top => (CommaReading.ForEnd, loop, top),
            CaseStatementSyntax caseStatement when caseStatement.Selector == top => (CommaReading.Selector, caseStatement, top),
            _ => (CommaReading.Other, null, null),
        };
    }

    /// <summary>
    /// A System routine's call whose arguments end at a forced comma, read on as dcc64 37.0 reads it where an operator follows
    /// the comma, where the call is within a larger value or condition, and where it is a for loop's bound or a case's
    /// selector (AfterForcedComma; TO-DO-PAS "Native Pascal: A System Routine's Extra Argument in an Expression, a for Bound
    /// or a case Selector, as dcc64", its probes). A name after the comma ends the bound or the selector there, "'TO'
    /// expected", "'DO'" or "'OF'" at it in place of the E2066 (a case then reads the name as its first label, E2026 at the
    /// token after a name of no constant), and ends a condition the call is within (ConditionEndAt, of the condition up to
    /// the call). After an operand, E2066 at it, the operand in the call's place; after - or +, a bracket or not, no E2066,
    /// the call's value going on with them, not wanting in ("'IN' expected" at the token after it) and read as in: the value
    /// so read up to the token that ends it (CommaValue), its first error where dcc64's reading has got to (a bracket's E2016
    /// at its closing bracket); then at that token an assignment's value given to its target (E2010, else "'END'
    /// expected"), a statement's E2014 or "'END' expected", a condition's E2012 or "'THEN'" or "'DO' expected", a for loop's
    /// bound given to its variable (E2010, else "'TO'" or "'DO' expected"), a case's "'OF' expected"; each by dcc64's rule
    /// for errors close together (ReportAfterForcedComma). A case's selector is the value so read, its labels checked
    /// against it; the parser reads the loop or the case on from its to, downto or of, or skips the condition's and the
    /// last bound's statement as after a cut (CommaSkip, CommaSkipTo). Nothing for the call's own value (Failed), so that
    /// what holds it reports nothing more.
    /// </summary>
    ExpressionInfo CommaReadOn(InvocationExpressionSyntax call, ExpressionInfo info, int comma, TextSpan span, CommaStart first,
        CommaReading reading, SyntaxNode around, ExpressionSyntax top, bool warned, Scope scope)
    {
        var source = call.Source!;
        string at = source.Text.Substring(span.Start, span.Length);
        bool near = !warned && source.GetLinePosition(span.Start).Line == source.GetLinePosition(comma).Line && span.Start - comma <= 10;
        // What the expression around the call takes of it: nothing it reports more on, an operand in error not (Binder.Operators.cs'
        // ErrorOperand: B and an error E2015).
        var none = top == call ? Failed : ExpressionInfo.Unknown;
        string? word = reading switch
        {
            CommaReading.ForStart => "'TO'",
            CommaReading.ForEnd => "'DO'",
            CommaReading.Selector => "'OF'",
            _ => null,
        };
        // After a warning between the comma's error and the next, dcc64 leaves none out (Str(I, S, -1): W1057, E2015 near).
        int last = warned ? -1 : comma;
        // An index around the call is of no value, so that its statement reports nothing more on it (BindIndex).
        commaRead.Add(call);
        if (first == CommaStart.Name)
        {
            if (InnermostOpener(call, top) is { } opener)
            {
                // In an opener (a statement's call's arguments among them): what it wants at the name (CloserWanted: "',' or ')'"
                // in WriteLn's, "')'" in F's or in parentheses, "']'" in an index's brackets), then a statement read from it
                // where the call is in a statement, an assignment or a repeat's condition (E2014 'Integer'), the name a case's
                // first label after its selector, nothing more in an if's or a while's condition or a for loop's bound, which
                // the parser reads on from its to (TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant Part's
                // Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its probes). Before it, what the routine of
                // those arguments reports there (NameInArguments): E2035 where it takes more parameters than those up to the
                // call (ParametersWantedAround: I := G(Length(S, I), 2) of a G of two; TO-DO-PAS "Native Pascal: What Is Left of
                // an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes), a System routine's or an
                // overloaded routine's check of them (CheckedAtName: I := Pos(Length(S, I), S) E2250).
                bool nextInCondition = reading == CommaReading.Condition && around is IfStatementSyntax or WhileStatementSyntax
                    && Openers(call, top).Count == 1 && NextArgumentWanted(call, opener);
                if (nextInCondition && NextArgumentInCondition(call, opener, comma, span, around!, scope, last)) return none;
                var listed = NameInArguments(call, opener, comma, span, scope);
                foreach (var (atName, count) in listed) last = ReportAtName(atName, count, comma, last);
                // What holds the call ends at the name too: the other openers' closers and the statement's end, the
                // condition's then or the bound's to wanted there, and the statement read from the name its end wanted after
                // its E2014, each left out and counted toward E2226 where dcc64 finds it, none at the comma (I := A[Length(S,
                // I)] in each of many routines, E2226 in the 21st; WriteLn((Length(S, I))) at the 17th's parenthesis; if
                // (Length(S, I)) = 0 then at the 34th's name). An E2035 there is counted besides (I := G(Length(S, I), 2) in
                // each, E2226 in the 17th; I := A[G(Length(S, I), 2)] in the 15th).
                extraArgumentsShown.Add((source, comma));
                CountAt(listed[^1].Error, Openers(call, top).Count);
                // Then what holds that routine's call checked as closed there, up to the statement or an if's or a while's
                // condition (EnclosingAtName), nothing more reported in a statement's binding after it (checkedApart; a
                // condition's own check leaves it out, Binder.Calls.cs' CheckCondition). Not where the name is the next
                // argument of the routine around in a condition, below.
                bool enclosingChecked = false;
                if ((reading is CommaReading.Statement or CommaReading.Assignment || reading == CommaReading.Condition && !nextInCondition)
                    && EnclosingAtName(call, opener, comma, span, top, around!, scope) is { } enclosing)
                {
                    foreach (var (atName, count) in enclosing) last = ReportAtName(atName, count, comma, last);
                    enclosingChecked = reading != CommaReading.Condition;
                }
                // The statement read from the name ends at the opener's closing token, a bracket too (I := A[Length(S, I];:
                // E2014 at the bracket).
                if (reading is CommaReading.Statement or CommaReading.Assignment || around is RepeatStatementSyntax)
                    StatementAfterForcedComma(call, comma, last, scope, span.Start, reading == CommaReading.Condition ? 0 : 1, bracketEnds: true);
                else if (reading == CommaReading.Selector) LabelAfterForcedComma(source, span, comma, last, scope);
                // In an if's or a while's condition, the name the next argument of a System routine that wants more (NextArgumentWanted):
                // its parenthesis after the name closes it, and a comma after that ends the condition, "'THEN'" or "'DO' expected"
                // there (if Copy(Length(S, I), 2) = '' then; TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What
                // Else a System Routine's Extra Argument Leaves, as dcc64", its probes).
                else if (reading == CommaReading.Condition && around is IfStatementSyntax or WhileStatementSyntax
                    && Openers(call, top).Count == 1 && NextArgumentWanted(call, opener)
                    && SkippedAfterComma(call, comma) is [_, { Text: ")" }, { Text: "," } after, ..])
                {
                    string conditionEnd = around is IfStatementSyntax ? "'THEN'" : "'DO'";
                    ReportAfterForcedComma(AsterErrors.Expected(source, new TextSpan(after.Position, 1), conditionEnd, "','"), comma, last, ending: false);
                }
                if (enclosingChecked) checkedApart = (StatementSyntax)around!;
                return none;
            }
            if (word is null)
            {
                if (!near && CommaValue(call, comma, top, null, scope) is { } ended && !ended.Bound.IsError
                    && !ended.Binding.Any(h => h.Diagnostic.Severity == DiagnosticSeverity.Error))
                    ConditionEndAt(ended.Bound, around, source, span);
                return none;
            }
            var wanted = AsterErrors.Expected(source, span, word, "identifier '" + at + "'");
            if (near) CountAt(wanted, 1);
            else
            {
                Reading(new ReadingPosition(source, span.Start), () => Report(wanted));
                last = span.Start;
            }
            if (reading != CommaReading.Selector) return none;
            LabelAfterForcedComma(source, span, comma, last, scope);
            return info;
        }
        if (first == CommaStart.Operand)
        {
            var missing = AsterErrors.MissingOperatorOrSemicolon(source, span);
            if (near) CountAt(missing, 1);
            else
            {
                Reading(new ReadingPosition(source, span.Start), () => Report(missing));
                last = span.Start;
            }
        }
        if (CommaValue(call, comma, top, first, scope) is not { Stop: { } ending } read) return none;
        // The errors before the token that ends the value, in the order dcc64 reads them: not's, the binding's first where
        // dcc64's reading has got to (an index's E2016 where its brackets close), an opener's where a token does not close it
        // (CommaValue: "']' expected but ')' found"), the binding's at the closer put in there before it (an index's E2010:
        // A[Length(S, 'x')]), those at the token after it (Write's E2054: WriteLn([Length(S, 1)])) after it. Keyed by their
        // places in the value's source, twice over, an opener's error between.
        int from = top.Span.Start;
        var errors = new List<(int Key, int Position, AsterDiagnostic Error)>();
        if (first == CommaStart.Not && read.AfterNot is { } afterNot)
            errors.Add((2 * read.Placed(from, afterNot.Position, false), afterNot.Position, AsterErrors.Expected(source,
                new TextSpan(afterNot.Position, afterNot.Text.Length), "'IN'", DescribeSkipped(afterNot.Text))));
        bool failed = read.Bound.IsError;
        if (read.Binding.FirstOrDefault(h => h.Diagnostic.Severity == DiagnosticSeverity.Error) is { Diagnostic: not null } error)
        {
            // A value of a type after it is checked all the same (if Abs(Length(S, 'x')) then: E2008, then E2012).
            failed = read.Bound.IsError || read.Bound.IsType || read.Bound.Type is null;
            int place, key;
            if (error.Diagnostic.Id == "E2016" && read.Closer >= 0) (place, key) = (read.Closer, 2 * read.Placed(from, read.Closer, false));
            else if (error.Diagnostic.Id == "E2016" && read.IndexClose >= 0) (place, key) = (read.IndexClose, 2 * read.Placed(from, read.IndexClose, true));
            else
            {
                key = Math.Min(error.Position, read.Placed(from, ending.Position, false));
                place = from + read.Original(from, key);
                key *= 2;
            }
            errors.Add((key, place, error.Diagnostic with { Source = source, Span = TokenSpanAt(source, place) }));
        }
        // A procedure's call before - or + (Str(I, S, -1)), no value: E2015 at the token that ends the value.
        else if (first == CommaStart.Operator && (info.IsProcedureCall || !info.IsError && !info.IsType && info.Type is null))
        {
            failed = true;
            errors.Add((2 * read.Placed(from, ending.Position, false), ending.Position,
                BindingErrors.OperatorNotApplicable(source, TokenSpanAt(source, ending.Position))));
        }
        foreach (var (position, wrong, closed) in read.Wrong)
            errors.Add((closed ? 2 * read.Placed(from, position, true) + 1 : 2 * read.Placed(from, position, false), position, wrong));
        // The closer wanted at a name after a bracket taken goes before the parser's E2066 there (CommaRead.WantedAt).
        if (read.WantedAt is { } wantedName) endedCalls.Add((source, wantedName));
        foreach (var (_, place, before) in errors.OrderBy(e => e.Key))
            if (ReportAfterForcedComma(before, comma, last, ending: false)) last = place;
        var stop = new TextSpan(ending.Position, ending.Text.Length);
        var found = "'" + ending.Text + "'";
        AsterDiagnostic? given = null;
        bool selectorFailed = false;
        if (!failed)
        {
            TypeSymbol? target = reading switch
            {
                CommaReading.Assignment => compilation.GetType(((AssignmentStatementSyntax)around).Target),
                CommaReading.ForStart or CommaReading.ForEnd => LoopVariableType((ForStatementSyntax)around, scope),
                _ => null,
            };
            var checking = target is not null ? Holding(() => CheckValueFor(target, read.Bound, read.Expression, assigned: true))
                : reading == CommaReading.Statement ? Holding(() => CheckExpressionStatement(read.Expression, read.Bound, scope)) : [];
            if (checking.FirstOrDefault(h => h.Diagnostic.Severity == DiagnosticSeverity.Error) is { Diagnostic: { } checkedError })
                given = checkedError with { Source = source, Span = stop };
            else if (reading == CommaReading.Condition && read.Bound.Type is { } type
                && TypeRelations.Root(type).TypeKind is not (TypeKind.Boolean or TypeKind.Variant))
                given = BindingErrors.BooleanRequired(source, stop);
            // A selector of no ordinal type: E2001 there, the case's own check left out (case [Length(S, 1)] of).
            else if (reading == CommaReading.Selector && read.Bound.Type is { } selected && !IsOrdinalType(selected)
                && TypeRelations.Root(selected).TypeKind != TypeKind.Variant && !TypeRelations.IsTextual(selected))
                (given, selectorFailed) = (BindingErrors.OrdinalTypeRequired(source, stop), true);
        }
        // A repeat's condition wants no word after it; a statement or an assignment ends at a semicolon, end, else or until
        // as any does, dcc64 reading on there, and at a name after a System routine's arguments ended without their
        // parenthesis (CommaRead.ReadOn), dcc64's E2066 there the parser's.
        given ??= reading switch
        {
            CommaReading.Statement or CommaReading.Assignment when read.ReadOn || ending.Text is ";"
                || ending.Text.ToLowerInvariant() is "end" or "else" or "until" => null,
            CommaReading.Statement or CommaReading.Assignment => AsterErrors.Expected(source, stop, "'END'", found),
            CommaReading.Condition when around is RepeatStatementSyntax => null,
            CommaReading.Condition => AsterErrors.Expected(source, stop, around is IfStatementSyntax ? "'THEN'" : "'DO'", found),
            _ => AsterErrors.Expected(source, stop, word!, found),
        };
        if (given is not null) ReportAfterForcedComma(given, comma, last);
        // After an if's or a while's E2012 its then or do wanted there too, left out and counted toward E2226 (if A[Length(S,
        // 1)] = 0 then in each of many routines, E2226 in the 21st).
        if (given is { Id: "E2012" } && around is IfStatementSyntax or WhileStatementSyntax) CountAt(given, 1);
        // Where dcc64 reads on after a statement's or an assignment's value so read (CommaRead.ReadOn: I := A[Length(S, 1];,
        // WriteLn((Length(S, 1));, I := Abs(Length(S, 1]);), the parser's skip from the comma stops at the token it ends at,
        // the statements read on from there (ParseOptions.ReadOnAt; TO-DO-PAS "Native Pascal: What Is Left of an Extra
        // Argument in Brackets and a Variant's Field Type, as dcc64", its probes).
        if (read.ReadOn && reading is CommaReading.Statement or CommaReading.Assignment)
        {
            compilation.ForceError(source, ending.Position, ParseOptions.ReadOnAt);
            // The arguments that read an if there on (CommaRead.ConditionalAt), marked at their parenthesis for the parser.
            if (read.ConditionalAt is { } parenthesis && read.Conditional is { } conditional) compilation.ForceError(parenthesis, conditional);
            extraArgumentsReadOn.Add((source, comma));
        }
        return reading == CommaReading.Selector && !failed && !selectorFailed ? read.Bound : none;
    }

    /// <summary>
    /// A name after a forced comma in a case's selector read as the case's first label (CommaReadOn): at the token after it,
    /// E2026 where it names no constant, else "',' or ':' expected" (case Length(S, K) of, case (Length(S, I)) of), by
    /// dcc64 37.0's rule for errors close together from <paramref name="last"/> (ReportAfterForcedComma).
    /// </summary>
    void LabelAfterForcedComma(SourceText source, TextSpan name, int comma, int last, Scope scope)
    {
        var label = SyntaxTree.ParseExpression(source.Text.Substring(name.Start, name.Length));
        ExpressionInfo labelled = default;
        int after = PositionAfter(source, name.End);
        if (Holding(() => labelled = BindExpression(label, scope)).Count == 0 && !labelled.IsError && !labelled.IsType
            && after < source.Text.Length)
        {
            var next = TokenSpanAt(source, after);
            ReportAfterForcedComma(labelled.IsConstant
                ? AsterErrors.Expected(source, next, "',' or ':'", DescribeSkipped(source.Text.Substring(next.Start, next.Length)))
                : BindingErrors.ConstantExpressionExpected(source, next), comma, last);
        }
    }

    /// <summary>The System routines' calls whose forced comma CommaReadOn has read, so that an index around one is of no value (BindIndex, HoldsCommaRead).</summary>
    readonly HashSet<InvocationExpressionSyntax> commaRead = [];

    /// <summary>
    /// The statement whose forced comma's call CommaReadOn has read with what holds it checked at the name after the comma
    /// (EnclosingAtName), while its binding goes on: nothing more is reported or counted in it (Report, CountAt), as dcc64
    /// 37.0 has checked it there (Inc(Length(S, I)): Inc's E2064 at the name alone); BindStatement ends it.
    /// </summary>
    StatementSyntax? checkedApart;

    /// <summary>Whether an expression holds a call whose forced comma CommaReadOn has read (BindIndex: A[Length(S, 1)]).</summary>
    bool HoldsCommaRead(SyntaxNode node)
    {
        foreach (var call in commaRead)
            if (call.Source == node.Source && node.Span.Start <= call.Span.Start && call.Span.End <= node.Span.End) return true;
        return false;
    }

    /// <summary>
    /// The nearest call's arguments, parentheses, or index's or set's brackets the call is in (its indexes or elements) around
    /// a call within an expression up to <paramref name="top"/> (AfterForcedComma); null for none.
    /// </summary>
    static SyntaxNode? InnermostOpener(SyntaxNode call, SyntaxNode top) => Openers(call, top) is [var innermost, ..] ? innermost : null;

    /// <summary>The call's arguments, parentheses, and index's or set's brackets around a call up to <paramref name="top"/>, the innermost first (InnermostOpener, CommaValue).</summary>
    static List<SyntaxNode> Openers(SyntaxNode call, SyntaxNode top)
    {
        var openers = new List<SyntaxNode>();
        for (var node = call.Parent; node is not null && node != top.Parent; node = node.Parent)
        {
            if (node is ArgumentListSyntax or ParenthesizedExpressionSyntax) openers.Add(node);
            else if (node is SeparatedSyntaxList<ExpressionSyntax> { Parent: IndexExpressionSyntax or SetConstructorSyntax } list) openers.Add(list.Parent!);
        }
        return openers;
    }

    /// <summary>
    /// What dcc64 37.0 wants where an opener around a System routine's call whose arguments end at a forced comma meets a
    /// token that does not close it (CommaReadOn, CommaValue; TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a
    /// Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its probes): an index's or a set's
    /// brackets "']'", Write's, WriteLn's, Read's or ReadLn's arguments "',' or ')'", any other call's arguments and
    /// parentheses "')'" (I := F(Length(S, I)), P(Length(S, I))).
    /// </summary>
    string CloserWanted(SyntaxNode opener) => opener switch
    {
        IndexExpressionSyntax or SetConstructorSyntax => "']'",
        ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation } when WritesOrReads(invocation) => "',' or ')'",
        _ => "')'",
    };

    /// <summary>Whether a call is one of Write, WriteLn, Read or ReadLn (CloserWanted).</summary>
    bool WritesOrReads(InvocationExpressionSyntax invocation) =>
        compilation.GetSymbol(invocation.Expression is MemberAccessExpressionSyntax member ? member.Name : invocation.Expression)
            is RoutineSymbol { Intrinsic: Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn };

    /// <summary>The type of a for loop's variable, a name alone (CommaReadOn); null for another or one no scope declares.</summary>
    TypeSymbol? LoopVariableType(ForStatementSyntax loop, Scope scope) =>
        loop is { VarKeyword: null, VariableExpression: null } && scope.Lookup(loop.Variable.ValueText) is [{ } variable, ..] ? TypeOf(variable) : null;

    /// <summary>The span of the token that starts at a position of a source: a name or a number, a two-character operator, or one character.</summary>
    static TextSpan TokenSpanAt(SourceText source, int at)
    {
        var text = source.Text;
        if (at >= text.Length) return new TextSpan(at, 0);
        int end = at + 1;
        if (char.IsLetterOrDigit(text[at]) || text[at] == '_')
            while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        else if (text[at] is ':' or '<' or '>' or '.' && end < text.Length && text[end] is '=' or '>' or '.') end++;
        return new TextSpan(at, end - at);
    }

    /// <summary>A skipped token as dcc64 37.0 names it where it expects another: an identifier, a number, a string constant, a reserved word in capitals, else itself.</summary>
    static string DescribeSkipped(string text)
    {
        if (text.Length == 0) return "end of file";
        if (char.IsDigit(text[0]) || text[0] == '$') return "number";
        if (text[0] is '\'' or '#') return "string constant";
        if (char.IsLetter(text[0]) || text[0] == '_')
            return SyntaxFacts.IsReservedWord(SyntaxFacts.GetReservedWordKind(text)) ? "'" + text.ToUpperInvariant() + "'" : "identifier '" + text + "'";
        return "'" + text + "'";
    }

    /// <summary>
    /// The value dcc64 37.0 reads where a System routine's call's arguments end at a forced comma (CommaReadOn): the source of
    /// the expression around the call (<paramref name="top"/>) up to the token that ends it among the tokens the parser
    /// skipped after the comma (a closing parenthesis or bracket more than the expression opened, a comma, a semicolon, or a
    /// word that ends an expression: then, do, of, to, downto, else, end, until, begin), with the operand after the comma in
    /// the call's place (CommaStart.Operand), the call closed at the comma before an operator (CommaStart.Operator), and not
    /// read as in (CommaStart.Not); the call closed and the source cut at the comma for a name (<paramref name="first"/>
    /// null: the condition up to the call, in no opener). The openers around the call (Openers) are closed where dcc64 reads
    /// them closed: a token that closes none of them is, where the innermost wants another, CloserWanted's error there, and
    /// the innermost closed before it (A[Length(S, 1)]: "']' expected but ')' found", the parenthesis then the next opener's
    /// or the token that ends the value), but in Write's, WriteLn's, Read's or ReadLn's arguments that token skipped, the
    /// arguments open (WriteLn((A[Length(S, 1)]))); TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant
    /// Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its probes). A System routine's arguments, or
    /// those of a call in one's in its statement, take a bracket so too (I := Abs(Length(S, 1]);: "')' expected but ']'
    /// found"), and after a bracket taken go on at a comma, end at their parenthesis and take another bracket without a
    /// diagnostic; at another token they end without one, and a name there ends the value, dcc64 reading on from it as
    /// from the next statement (I := Abs(Length(S, 1] J := 2;: E2066 at J; CommaRead.ReadOn), as does a semicolon, end,
    /// else or until where the value ends (TO-DO-PAS "Native Pascal: What Is Left of an Extra Argument in Brackets and a
    /// Variant's Field Type, as dcc64", its probes). Parsed and bound apart, the binding's diagnostics held, at the places
    /// they have in that source, which the source's own have from the expression's start but for the closers put in it
    /// (CommaRead.Original); null where no token ends it, where an opener of its own meets another closing token, or where
    /// it does not parse.
    /// </summary>
    CommaRead? CommaValue(InvocationExpressionSyntax call, int comma, ExpressionSyntax top, CommaStart? first, Scope scope)
    {
        var source = call.Source!;
        int from = top.Span.Start;
        var skipped = SkippedAfterComma(call, comma, stopWord: true);
        // The statement's word the parser's skip stopped at (begin, if, while), which dcc64 reads on from after the value
        // where a bracket taken or the closing tokens before it end it (I := Abs(Length(S, 1] begin), else nothing.
        int stopWord = skipped.Count > 0 && StatementWord(skipped[^1].Text)
            && compilation.ForcedExpectation(source, skipped[^1].Position) != ParseOptions.ReadOnAt ? skipped.Count - 1 : -1;
        // Whether a System routine's parenthesis after a bracket it took closed the openers (I := Abs(Length(S, 1] ) ) if),
        // after which dcc64 skips the closing tokens and the words that end no statement, as after its arguments ended at
        // such a token (the parser's ParseStatementList).
        bool closersSkipped = false;
        SyntaxTrivia? stop = null, afterNot = null;
        int closer = -1, indexClose = -1;
        bool readOn = false;
        // Where an if after a bracket taken is read in the arguments of the opener that took it or of the call around it.
        SyntaxToken? conditionalAt = null;
        string? conditional = null;
        // The calls an operand after a bracket taken replaced, from their start to the operand; whether one was read so; the
        // name the opener around the one that took it wants its closer at (CommaRead.WantedAt).
        var replaced = new List<(int Start, int End)>();
        bool operandAfterBracket = false;
        int? wantedAt = null;
        if (first is null)
        {
            // The condition up to the call, its parentheses closed: none may be open around the call.
            if (InnermostOpener(call, top) is not null) return null;
            var cut = source.Text.Substring(from, comma - from) + ")";
            var condition = SyntaxTree.ParseExpression(cut);
            if (condition.GetDiagnostics().Count > 0) return null;
            ExpressionInfo conditionValue = default;
            var conditionBinding = Holding(() => conditionValue = BindExpression(condition, scope));
            return new CommaRead(condition, conditionValue, conditionBinding, null, -1, null, [], [], -1, false);
        }
        // The openers, the outermost first: the expression's own (Around), those opened after the comma.
        var open = new List<CommaOpener>();
        var around = Openers(call, top);
        for (int i = around.Count - 1; i >= 0; i--)
        {
            var opener = around[i];
            bool brackets = opener is IndexExpressionSyntax or SetConstructorSyntax;
            bool takes = opener is ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation }
                && (CloserWanted(opener) != "')'" || InSystemCall(invocation));
            open.Add(new CommaOpener(brackets ? ']' : ')', CloserWanted(opener), takes, opener, -1));
        }
        var wrong = new List<(int Position, AsterDiagnostic Error, bool Closed)>();
        var inserted = new List<int>();
        var insertedClosers = new List<char>();
        var taken = new List<int>();
        int bracketLevel = -1;
        for (int i = 0; i < skipped.Count && stop is null; i++)
        {
            var token = skipped[i];
            var text = token.Text;
            bool name = text.Length > 0 && (char.IsLetter(text[0]) || text[0] == '_') && !SyntaxFacts.IsReservedWord(SyntaxFacts.GetReservedWordKind(text));
            bool word = StatementWord(text);
            // A second name right after the name read as the routine's next argument (S := Copy(Length(S, I J), 2)) ends the
            // value there, the openers closed before it, where dcc64 wants the innermost's closer (NextArgumentRead).
            if (first == CommaStart.Argument && i == 1 && name && open.Count > 0)
            {
                for (int k = open.Count - 1; k >= 0; k--)
                {
                    inserted.Add(token.Position);
                    insertedClosers.Add(open[k].Closer);
                }
                open.Clear();
                stop = token;
                break;
            }
            // A name, or a statement's word, after the openers closed by their tokens ends the value, dcc64 reading on from it
            // as from the next statement (I := Abs(Length(S, 1] ) J := 2;, I := Abs(Length(S, 1] ) ) if B then), as after a
            // literal read after a bracket taken (I := Abs(Length(S, 1] 1 J := 'd';: E2066 at J).
            if ((name || word) && open.Count == 0 && i > 0 && (skipped[i - 1].Text is ")" or "]" || operandAfterBracket && LiteralToken(skipped[i - 1].Text)))
            {
                (stop, readOn) = (token, true);
                break;
            }
            if (closersSkipped && open.Count == 0
                && (text is ")" or "]" || text.ToLowerInvariant() is "then" or "do" or "of" or "to" or "until"))
            {
                taken.Add(token.Position);
                continue;
            }
            // The word the skip stopped at is read so only after a bracket taken or the closing tokens that end the value.
            if (i == stopWord && !(open.Count > 0 && open[^1].TakenAt >= 0)) break;
            if (open.Count > 0 && open[^1].TakenAt >= 0)
            {
                // After a bracket taken: another taken without a diagnostic, a comma the next argument's, the parenthesis
                // theirs; a name ends them there without a diagnostic, and the value where none is open. A statement's word
                // ends them all at the bracket, and the value, dcc64 reading on from it as after a value (I := Abs(Length(S, 1] if B
                // then: E2066 at the if, the conditional expression it starts the operand after the operator missing; WriteLn(
                // Length(S, 1] while B do: E2066, the statement read; TO-DO-PAS "Native Pascal: A Statement Word After a Bracket
                // and What Else a System Routine's Extra Argument Leaves, as dcc64", its probes). At another token Write's stay
                // open and another System routine's end at that bracket, as before the bracket was taken.
                // A word that ends no statement taken so too (I := Abs(Length(S, 1] then if, I := Abs(Length(S, 1 then else J;
                // TO-DO-PAS "Native Pascal: What the Parser Reads On After a Bracket, as dcc64", its probes).
                if (text == "]" || EndsNoStatement(text))
                {
                    taken.Add(token.Position);
                    continue;
                }
                if (word)
                {
                    // Closed at the bracket, where dcc64 checks the call (I := Length(Length(S, 1] if: E2008 there).
                    int at = skipped[open[^1].TakenAt].Position;
                    // An if read in the arguments of the opener that took it where they want more (S := Copy(Length(S, 1] if
                    // B then 2 else 3;: the conditional expression their next argument), else in those of the call around
                    // it (WriteLn(Abs(Length(S, 1] if B then 2 else 3;, Inc(I, Abs(Length(S, 1] if: an operand of its
                    // argument, its operator missing), each where dcc64 37.0 reads it (ParseOptions.ConditionalArgument,
                    // ConditionalInArguments, ConditionalInLastArgument; TO-DO-PAS "Native Pascal: What the Parser Reads On
                    // After a Bracket, as dcc64", its probes); a statement dcc64 reads as an operand so too, a value of no
                    // type (while, case, repeat, with, raise, for, goto: WriteLn(Abs(Length(S, 1] case I of 1: ; end;, its
                    // E2054 at the semicolon; S := Copy(Length(S, 1] while B do, no E2066; TO-DO-PAS "Native Pascal: The
                    // Parser's Last Forms After a Bracket, as dcc64", its probes).
                    if (ReadAsOperand(text) && open[^1].Around is ArgumentListSyntax taker)
                    {
                        if (NextArgumentWanted(call, taker)) (conditionalAt, conditional) = (taker.OpenParen, ParseOptions.ConditionalArgument);
                        else if (open.Count > 1 && open[^2].Around is ArgumentListSyntax { Parent: InvocationExpressionSyntax holder } enclosing)
                            (conditionalAt, conditional) = (enclosing.OpenParen,
                                WritesOrReads(holder) ? ParseOptions.ConditionalInArguments : ParseOptions.ConditionalInLastArgument);
                    }
                    for (int k = open.Count - 1; k >= 0; k--)
                    {
                        inserted.Add(at);
                        insertedClosers.Add(open[k].Closer);
                    }
                    open.Clear();
                    (stop, readOn) = (token, true);
                    break;
                }
                // A semicolon or end ends the opener that took it there, the one around wanting its closer at it
                // (WriteLn(Abs(Length(S, 1] ;: "',' or ')' expected but ';' found"), and the value, dcc64 reading on from it.
                if (text == ";" || string.Equals(text, "end", StringComparison.OrdinalIgnoreCase))
                {
                    inserted.Add(skipped[open[^1].TakenAt].Position);
                    insertedClosers.Add(open[^1].Closer);
                    open.RemoveAt(open.Count - 1);
                    if (open.Count > 0 && open[^1].Around is not null)
                        wrong.Add((token.Position, AsterErrors.Expected(source, new TextSpan(token.Position, text.Length), open[^1].Wanted, DescribeSkipped(text)), true));
                    for (int k = open.Count - 1; k >= 0; k--)
                    {
                        inserted.Add(token.Position);
                        insertedClosers.Add(open[k].Closer);
                    }
                    open.Clear();
                    (stop, readOn) = (token, true);
                    break;
                }
                // A comma after it where the opener's arguments are as many as their System routine takes is taken too
                // (I := Abs(Length(S, 1] , if B then: E2066 at the if), else it starts their next argument.
                if (text == "," && ArgumentsTaken(call, open[^1].Around))
                {
                    taken.Add(token.Position);
                    continue;
                }
                // A literal, nil or a parenthesis after it ends the arguments that took it, their call replaced by it, the
                // operand after an operator missing (E2066 at it), the value going on (I := Abs(Length(S, 1] 1;, I :=
                // Abs(Length(S, 1] , 2);: "'END' expected" at the parenthesis; WriteLn(Abs(Length(S, 1] 1);; TO-DO-PAS
                // "Native Pascal: The Parser's Last Forms After a Bracket, as dcc64", its probes).
                if (OperandStart(text) && open[^1].Around is ArgumentListSyntax { Parent: InvocationExpressionSyntax replacedCall })
                {
                    replaced.Add((replacedCall.Span.Start, token.Position));
                    wrong.Add((token.Position, AsterErrors.MissingOperatorOrSemicolon(source, TokenSpanAt(source, token.Position)), false));
                    open.RemoveAt(open.Count - 1);
                    operandAfterBracket = true;
                }
                // A comma that starts the next argument of a System routine that wants more (S := Copy(Length(S, 1] , 2, 3);)
                // is read at the bracket, dcc64's E2008 there for the argument before it alone.
                else if (text == ",")
                {
                    if (NextArgumentWanted(call, open[^1].Around!))
                    {
                        inserted.Add(skipped[open[^1].TakenAt].Position);
                        insertedClosers.Add(',');
                        taken.Add(token.Position);
                    }
                    open[^1] = open[^1] with { TakenAt = -1 };
                }
                else if (text != ")" && name)
                {
                    inserted.Add(token.Position);
                    insertedClosers.Add(open[^1].Closer);
                    open.RemoveAt(open.Count - 1);
                    // The opener around wants its closer at the name, before the parser's E2066 there, the others closed
                    // there too, dcc64 reading on from the name (WriteLn(Abs(Length(S, 1] J := 'd';: "',' or ')' expected but
                    // identifier 'J' found"; I := A[Abs(Length(S, 1] J: "']'"; TO-DO-PAS "Native Pascal: The Parser's Last
                    // Forms After a Bracket, as dcc64", its probes).
                    if (open.Count > 0 && open[^1].Around is not null)
                    {
                        wrong.Add((token.Position, AsterErrors.Expected(source, new TextSpan(token.Position, text.Length), open[^1].Wanted, DescribeSkipped(text)), true));
                        for (int k = open.Count - 1; k >= 0; k--)
                        {
                            inserted.Add(token.Position);
                            insertedClosers.Add(open[k].Closer);
                        }
                        open.Clear();
                        wantedAt = token.Position;
                    }
                    if (open.Count == 0)
                    {
                        (stop, readOn) = (token, true);
                        break;
                    }
                }
                else if (text != ")" && open[^1].Wanted != "')'") open[^1] = open[^1] with { TakenAt = -1 };
                else if (text != ")")
                {
                    int back = open[^1].TakenAt;
                    taken.RemoveAll(position => position >= skipped[back].Position);
                    wrong.RemoveAt(wrong.Count - 1);
                    open[^1] = open[^1] with { Takes = false, TakenAt = -1 };
                    i = back - 1;
                    continue;
                }
            }
            if (text is "(" or "[")
            {
                open.Add(new CommaOpener(text == "(" ? ')' : ']', "", false, null, -1));
                if (i == 0 && text == "[") bracketLevel = open.Count;
            }
            else if (text is ")" or "]")
            {
                while (true)
                {
                    if (open.Count == 0)
                    {
                        stop = token;
                        break;
                    }
                    var innermost = open[^1];
                    if (innermost.Closer == text[0])
                    {
                        if (open.Count == bracketLevel && closer < 0) closer = token.Position;
                        if (innermost.Around is IndexExpressionSyntax && indexClose < 0) indexClose = token.Position;
                        open.RemoveAt(open.Count - 1);
                        closersSkipped = open.Count == 0 && innermost.TakenAt >= 0 && innermost.Wanted == "')'";
                        break;
                    }
                    if (innermost.Around is null) return null;
                    wrong.Add((token.Position, AsterErrors.Expected(source, new TextSpan(token.Position, text.Length), innermost.Wanted, "'" + text + "'"),
                        !innermost.Takes));
                    if (innermost.Takes)
                    {
                        taken.Add(token.Position);
                        open[^1] = innermost with { TakenAt = i };
                        break;
                    }
                    inserted.Add(token.Position);
                    insertedClosers.Add(innermost.Closer);
                    if (innermost.Around is IndexExpressionSyntax && indexClose < 0) indexClose = token.Position;
                    open.RemoveAt(open.Count - 1);
                }
            }
            else if (text is ",")
            {
                // Another index, element or argument; a parenthesis holds one value.
                if (open.Count == 0) stop = token;
                else if (open[^1].Around is ParenthesizedExpressionSyntax) return null;
            }
            // A word that ends no statement where a System routine's arguments are innermost is taken as a bracket is there
            // ("')' expected but 'THEN' found": I := Abs(Length(S, 1 then if B then; TO-DO-PAS "Native Pascal: What the
            // Parser Reads On After a Bracket, as dcc64", its probes).
            else if (EndsNoStatement(text) && open.Count > 0 && open[^1] is { Takes: true, Around: not null } taking)
            {
                wrong.Add((token.Position, AsterErrors.Expected(source, new TextSpan(token.Position, text.Length), taking.Wanted, DescribeSkipped(text)), false));
                taken.Add(token.Position);
                open[^1] = taking with { TakenAt = i };
            }
            else if (text is ";" || text.ToLowerInvariant() is "then" or "do" or "of" or "to" or "downto" or "else" or "end" or "until" or "begin")
            {
                // After an operand read after a bracket taken, a semicolon or end ends the expression's openers, the innermost
                // wanting its closer there (WriteLn(Abs(Length(S, 1] 1;: "',' or ')' expected but ';' found").
                bool closes = operandAfterBracket && (text == ";" || string.Equals(text, "end", StringComparison.OrdinalIgnoreCase))
                    && open.TrueForAll(opener => opener.Around is not null);
                if (open.Count > 0 && !closes) return null;
                if (open.Count > 0)
                {
                    wrong.Add((token.Position, AsterErrors.Expected(source, new TextSpan(token.Position, text.Length), open[^1].Wanted, DescribeSkipped(text)), true));
                    for (int k = open.Count - 1; k >= 0; k--)
                    {
                        inserted.Add(token.Position);
                        insertedClosers.Add(open[k].Closer);
                    }
                    open.Clear();
                }
                stop = token;
                readOn = text is ";" || text.ToLowerInvariant() is "else" or "end" or "until";
            }
        }
        if (stop is not { } ending) return null;
        if (first == CommaStart.Not && skipped.Count > 1) afterNot = skipped[1];
        // The name after the comma the routine's next argument, after a comma put in before it (NextArgumentRead).
        if (first == CommaStart.Argument)
        {
            inserted.Insert(0, skipped[0].Position);
            insertedClosers.Insert(0, ',');
        }
        var chars = source.Text.Substring(from, ending.Position - from).ToCharArray();
        if (first == CommaStart.Operand)
        {
            for (int i = call.Span.Start - from; i <= comma - from; i++)
                if (chars[i] is not ('\r' or '\n')) chars[i] = ' ';
        }
        else chars[comma - from] = ')';
        if (first == CommaStart.Not)
        {
            int not = PositionAfter(source, comma + 1) - from;
            (chars[not], chars[not + 1], chars[not + 2]) = ('i', 'n', ' ');
        }
        foreach (int position in taken)
            for (int c = 0; c < TokenSpanAt(source, position).Length; c++) chars[position - from + c] = ' ';
        // A call an operand after a bracket taken replaced: its source up to the operand blank, the closers put in there gone.
        foreach (var (start, end) in replaced)
        {
            for (int c = start - from; c < end - from; c++)
                if (chars[c] is not ('\r' or '\n')) chars[c] = ' ';
            for (int k = inserted.Count - 1; k >= 0; k--)
                if (inserted[k] >= start && inserted[k] < end)
                {
                    inserted.RemoveAt(k);
                    insertedClosers.RemoveAt(k);
                }
        }
        var value = new System.Text.StringBuilder();
        int next = 0;
        for (int i = 0; i <= chars.Length; i++)
        {
            while (next < inserted.Count && inserted[next] - from == i) value.Append(insertedClosers[next++]);
            if (i < chars.Length) value.Append(chars[i]);
        }
        var expression = SyntaxTree.ParseExpression(value.ToString());
        if (expression.GetDiagnostics().Count > 0) return null;
        ExpressionInfo bound = default;
        var binding = Holding(() => bound = BindExpression(expression, scope));
        return new CommaRead(expression, bound, binding, ending, closer, afterNot, wrong, inserted, indexClose, readOn)
        {
            ConditionalAt = conditionalAt,
            Conditional = conditional,
            WantedAt = wantedAt,
        };
    }

    /// <summary>
    /// A statement's word that dcc64 37.0 reads as an operand after a bracket a System routine's arguments took, in the
    /// arguments around them or as their next argument (CommaValue): if, a conditional expression; while, case, repeat,
    /// with, raise, for and goto, a statement of no value (the parser's ParseArgumentList).
    /// </summary>
    static bool ReadAsOperand(string text) => text.Length > 1 && char.IsLetter(text[0]) && SyntaxFacts.GetReservedWordKind(text) is
        SyntaxKind.IfKeyword or SyntaxKind.WhileKeyword or SyntaxKind.CaseKeyword or SyntaxKind.RepeatKeyword or SyntaxKind.WithKeyword
        or SyntaxKind.RaiseKeyword or SyntaxKind.ForKeyword or SyntaxKind.GotoKeyword;

    /// <summary>A token that starts an operand after a bracket taken (CommaValue): a literal (LiteralToken) or a parenthesis.</summary>
    static bool OperandStart(string text) => text == "(" || LiteralToken(text);

    /// <summary>A number, a string or character constant, or nil.</summary>
    static bool LiteralToken(string text) => text.Length > 0 && (text[0] is '\'' or '#' or '$' || char.IsDigit(text[0])
        || string.Equals(text, "nil", StringComparison.OrdinalIgnoreCase));

    /// <summary>A word that ends no statement, which a System routine's arguments take where they want their parenthesis after an extra argument's value (CommaValue): then, do, of, to, downto, else, until.</summary>
    static bool EndsNoStatement(string text) => text.Length > 1 && char.IsLetter(text[0])
        && SyntaxFacts.GetReservedWordKind(text) is SyntaxKind.ThenKeyword or SyntaxKind.DoKeyword or SyntaxKind.OfKeyword or SyntaxKind.ToKeyword
            or SyntaxKind.DownToKeyword or SyntaxKind.ElseKeyword or SyntaxKind.UntilKeyword;

    /// <summary>
    /// Whether an opener a forced comma's call is in (CommaValue) is the arguments of a System routine that takes no more than
    /// those up to the one holding the call (Abs's one), but Write's, WriteLn's, Read's and ReadLn's.
    /// </summary>
    bool ArgumentsTaken(InvocationExpressionSyntax call, SyntaxNode? opener) =>
        opener is ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation } arguments
        && compilation.GetSymbol(invocation.Expression is MemberAccessExpressionSyntax access ? access.Name : invocation.Expression)
            is RoutineSymbol { Intrinsic: var intrinsic }
        && intrinsic is not (Intrinsic.None or Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn)
        && ArgumentsUpTo(call, arguments) >= IntrinsicArity(intrinsic).Max;

    /// <summary>
    /// Whether a token's text is a word that starts a statement, which dcc64 37.0 reads on from after a value that a System
    /// routine's arguments ended (CommaValue): begin, if, case, for, while, repeat, with, try, raise, goto, asm, inherited.
    /// </summary>
    static bool StatementWord(string text) => text.Length > 1 && char.IsLetter(text[0]) && SyntaxFacts.GetReservedWordKind(text) is
        SyntaxKind.BeginKeyword or SyntaxKind.IfKeyword or SyntaxKind.CaseKeyword or SyntaxKind.ForKeyword or SyntaxKind.WhileKeyword
        or SyntaxKind.RepeatKeyword or SyntaxKind.WithKeyword or SyntaxKind.TryKeyword or SyntaxKind.RaiseKeyword
        or SyntaxKind.GotoKeyword or SyntaxKind.AsmKeyword or SyntaxKind.InheritedKeyword;

    /// <summary>
    /// An opener a forced comma's value is read in (CommaValue): the character that closes it, what dcc64 37.0 wants where
    /// another closing token comes (CloserWanted), whether it skips that token and stays open (Write's arguments, a System
    /// routine's), the opener around the call in the expression it is (Openers; null for one opened after the comma), and
    /// where among the skipped tokens it took the last one so, while it reads on after it (-1 for none).
    /// </summary>
    readonly record struct CommaOpener(char Closer, string Wanted, bool Takes, SyntaxNode? Around, int TakenAt);

    /// <summary>
    /// The value dcc64 37.0 reads after a forced comma (CommaValue): the expression parsed and bound apart, its value and its
    /// binding's diagnostics held; the token that ends it (none for a name's condition); the closing bracket of a bracket
    /// after the comma (-1 for none); the token after not; the errors where an opener around the call meets a token that
    /// does not close it, at their places, and whether the opener was closed before that token (else the token skipped);
    /// where closers were put in the source (Inserted, positions in it, in their order); the place an index's brackets
    /// around the call closed at, by their bracket or a token they were closed before (-1 for none); whether dcc64 reads on
    /// from the token that ends it as after a statement (a semicolon, end, else or until, or a name after a System routine's
    /// arguments ended without their parenthesis).
    /// </summary>
    sealed record CommaRead(ExpressionSyntax Expression, ExpressionInfo Bound, List<HeldDiagnostic> Binding, SyntaxTrivia? Stop, int Closer,
        SyntaxTrivia? AfterNot, List<(int Position, AsterDiagnostic Error, bool Closed)> Wrong, List<int> Inserted, int IndexClose, bool ReadOn)
    {
        /// <summary>
        /// The opening parenthesis of the arguments that read the if the value ends at on (null for none), after a bracket or a
        /// word taken, and how (Conditional: ParseOptions.ConditionalArgument, ConditionalInArguments, ConditionalInLastArgument).
        /// </summary>
        public SyntaxToken? ConditionalAt { get; init; }

        public string? Conditional { get; init; }

        /// <summary>
        /// The name after a bracket taken where the opener around the arguments that took it wants its closer (null for none),
        /// whose error goes before the parser's E2066 there (CommaReadOn; Binder.Cuts.cs' endedCalls).
        /// </summary>
        public int? WantedAt { get; init; }

        /// <summary>
        /// Where a token of the source at <paramref name="position"/> is in the expression's source, from the expression's
        /// start (<paramref name="from"/>): after the closers put in before it, or, <paramref name="first"/>, at the first of
        /// them where one was put in there.
        /// </summary>
        public int Placed(int from, int position, bool first)
        {
            int before = 0;
            foreach (int at in Inserted)
                if (at < position || at == position && !first) before++;
            return position - from + before;
        }

        /// <summary>A position in the value's own source as the expression's source has it from the expression's start (<paramref name="from"/>): a closer put in at the token it was put before.</summary>
        public int Original(int from, int position)
        {
            int shift = 0;
            foreach (int at in Inserted)
            {
                int placed = at - from + shift;
                if (position < placed) break;
                if (position == placed) return at - from;
                shift++;
            }
            return position - shift;
        }
    }

    /// <summary>
    /// Where a System routine's call whose arguments end at a forced comma stands (AfterForcedComma), and the node around it
    /// that tells: the statement itself; an assignment's whole value (I := Length(S, 1)); an if's, a while's or a repeat's
    /// whole condition; an argument of a call that is the statement (WriteLn(Length(S, 1))), that call; else Other.
    /// </summary>
    static (CommaReading, SyntaxNode?) CommaReadingOf(InvocationExpressionSyntax call) => call.Parent switch
    {
        ExpressionStatementSyntax => (CommaReading.Statement, null),
        AssignmentStatementSyntax assignment when assignment.Value == call => (CommaReading.Assignment, assignment),
        IfStatementSyntax or WhileStatementSyntax or RepeatStatementSyntax => (CommaReading.Condition, call.Parent),
        ArgumentSyntax { Parent: SeparatedSyntaxList<ArgumentSyntax>
            { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax { Parent: ExpressionStatementSyntax } outer } } }
            => (CommaReading.Argument, outer),
        _ => (CommaReading.Other, null),
    };

    /// <summary>
    /// A name after a forced comma that ends an if's or a while's condition, the whole of which is the call
    /// (AfterForcedComma): dcc64 37.0's condition ends before it, no E2066 there; E2012 at it where the call's value is no
    /// Boolean, else "'THEN' expected" at it after an if's, "'DO' expected" after a while's (TO-DO-PAS "Native Pascal: What
    /// dcc64 Reads After a System Routine's Extra Argument", its probes: if Length(S, I) = 0, if Odd(I, True)), each where
    /// its flood control does not leave it out after the comma's error (AfterForcedComma), else an E2012 counted toward
    /// E2226 all the same, the then or do wanted not (<paramref name="near"/>; TO-DO-PAS "Native Pascal: Errors Counted
    /// Toward the Limit Where a System Routine Checks a Name or a Statement Word Follows a Bracket, as dcc64", its probes, in
    /// each of many routines: if Length(S, I) = 0 then E2226 in the 34th, if Odd(I, True) then in the 51st); the condition's
    /// own check left out (Binder.Calls.cs' CheckCondition). A repeat's condition is
    /// read so too, but a name after it starts a statement (until Odd(I, I): E2066, then E2014 at the parenthesis).
    /// </summary>
    void ConditionEndAt(ExpressionInfo info, SyntaxNode statement, SourceText source, TextSpan name, bool near = false)
    {
        if (info.IsError || info.IsType || info.Type is not { } type) return;
        AsterDiagnostic found;
        if (TypeRelations.Root(type).TypeKind is not (TypeKind.Boolean or TypeKind.Variant)) found = BindingErrors.BooleanRequired(source, name);
        else if (statement is IfStatementSyntax or WhileStatementSyntax)
            found = AsterErrors.Expected(source, name, statement is IfStatementSyntax ? "'THEN'" : "'DO'",
                "identifier '" + source.Text.Substring(name.Start, name.Length) + "'");
        else return;
        if (!near) Reading(new ReadingPosition(source, name.Start), () => Report(found));
        else if (found.Id == "E2012") CountAt(found, 1);
    }

    /// <summary>
    /// Where a System routine's call's arguments end at a comma an error was forced at, before an argument beyond its last
    /// (AfterForcedComma): that comma's place; null for another call, and for a call whose last argument ends there unclosed,
    /// the comma a call's in it (Odd(Length(S, 1)): Length's alone; TO-DO-PAS "Native Pascal: A System Routine's Extra
    /// Argument in an Expression, a for Bound or a case Selector, as dcc64").
    /// </summary>
    int? ForcedCommaAfter(SyntaxNode call)
    {
        if (call is not InvocationExpressionSyntax { Arguments: { CloseParen.IsMissing: true, Arguments: [.., var last] } }
            || last.Source is not { } source || last.LastToken() is not { IsMissing: false })
            return null;
        int comma = PositionAfter(last);
        bool forced = comma < source.Text.Length && source.Text[comma] == ','
            && compilation.ForcedExpectation(source, comma) == "')'";
        return forced ? comma : null;
    }

    /// <summary>
    /// dcc64 37.0's reading once it has read a System routine's call (After), but where its arguments end at a comma an
    /// error was forced at (ForcedCommaAfter), at the token after that comma, which it reads next (TO-DO-PAS "Native
    /// Pascal: W1057 and E2014 for a Three-Argument Str Over Lines, as dcc64", its probes: Str(I, S, S) over lines, its
    /// W1057 on the third argument's line).
    /// </summary>
    ReadingPosition AfterCall(SyntaxNode call) => ForcedCommaAfter(call) is { } comma
        ? new ReadingPosition(call.Source!, PositionAfter(call.Source!, comma + 1)) : After(call);

    /// <summary>
    /// The argument after a comma an error was forced at, beyond a System routine's last (AfterForcedComma), which dcc64
    /// 37.0 reads as a statement after its E2066 (TO-DO-PAS "Native Pascal: W1057 and E2014 for a Three-Argument Str Over
    /// Lines, as dcc64", its probes: Str(I, S, S), Str(I, S, 1), Str(I, S, S + S), Length(S, 'abc') over lines): E2014
    /// naming its type at the token after it, a closing parenthesis or a comma, where it is a value (as
    /// CheckExpressionStatement finds it), "'END' expected" there where it is a call (Str(I, S, F) of a function F), after
    /// which dcc64 reads none of the block, as the parser skips it (ForceSkip); by its rule for errors close together from
    /// <paramref name="last"/>, the place of its error before (ReportAfterForcedComma). Read from the tokens the parser
    /// skipped after the comma (ArgumentAfterForcedComma), from <paramref name="at"/> (a name after an @); nothing for an
    /// argument that does not parse or bind without an error, or that ends at another token (a bracket too where <paramref
    /// name="bracketEnds"/>: CommaReadOn's name in an opener). Where it is reported, <paramref name="countAfter"/> errors
    /// more counted toward E2226 there (CommaReadOn: the statement's end wanted after it).
    /// </summary>
    void StatementAfterForcedComma(InvocationExpressionSyntax call, int comma, int last, Scope scope, int at = 0, int countAfter = 0,
        bool bracketEnds = false)
    {
        if (ArgumentAfterForcedComma(call, comma, scope, at, bracketEnds) is not { } argument) return;
        var (expression, bound, stop, _, target) = argument;
        var source = call.Source!;
        // Where the comma counts none of it (extraArgumentsShown before it: a name in an opener), it counts left out too (I :=
        // A[Length(S, I)] on one line in each of many routines, E2226 in the 21st, as over lines).
        bool countedHere = extraArgumentsShown.Contains((source, comma));
        var checking = target is null ? Holding(() => CheckExpressionStatement(expression, bound, scope))
            : Holding(() => CheckValueFor(target, bound, expression, assigned: true));
        var span = new TextSpan(stop.Position, stop.Text.Length);
        AsterDiagnostic found;
        if (checking.Count == 0) found = AsterErrors.Expected(source, span, "'END'", "'" + stop.Text + "'");
        else if (target is null && checking is [{ Diagnostic: { Id: "E2014" } statement }])
            found = statement with { Source = source, Span = span };
        else if (target is not null && checking[0].Diagnostic is { Severity: DiagnosticSeverity.Error } given)
            found = given with { Source = source, Span = span };
        else return;
        if (!ReportAfterForcedComma(found, comma, last) && countedHere) CountAt(found, 1);
        if (found.Id == "E2014") CountAt(found, countAfter);
    }

    /// <summary>
    /// A literal or a parenthesis after a forced comma (AfterForcedComma), which dcc64 37.0 reads as the operand after an
    /// operator missing, the value before it going on with its type, up to the token that ends it, a closing parenthesis or
    /// a comma (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes): an
    /// assignment's value given to its target there, E2010 where the target's type does not take it (I := Length(S, 1.5),
    /// S := Copy(S, 1, 2, 3)), else "'END' expected" (I := Length(S, 1)); a condition E2012 there where it is no Boolean, else
    /// "'THEN' expected" or "'DO' expected"; another call's argument that call's last at a closing parenthesis, "'END'
    /// expected" at a closing parenthesis, a bracket or a comma after it (WriteLn(Length(S, 1))). Each by dcc64's rule for
    /// errors close together from <paramref name="last"/> (ReportAfterForcedComma); nothing for a value read otherwise.
    /// </summary>
    void ValueAfterForcedComma(InvocationExpressionSyntax call, int comma, int last, Scope scope, CommaReading reading, SyntaxNode around)
    {
        if (ArgumentAfterForcedComma(call, comma, scope) is not { } argument) return;
        var (expression, bound, stop, next, assigned) = argument;
        if (bound.IsType || assigned is not null) return;
        var source = call.Source!;
        var span = new TextSpan(stop.Position, stop.Text.Length);
        AsterDiagnostic found;
        switch (reading)
        {
            case CommaReading.Assignment when compilation.GetType(((AssignmentStatementSyntax)around).Target) is { } target:
            {
                var checking = Holding(() => CheckValueFor(target, bound, expression, assigned: true));
                if (checking.Count == 0) found = AsterErrors.Expected(source, span, "'END'", "'" + stop.Text + "'");
                else if (checking[0].Diagnostic is { Severity: DiagnosticSeverity.Error } given) found = given with { Source = source, Span = span };
                else return;
                break;
            }
            case CommaReading.Condition when bound.Type is { } type:
                if (TypeRelations.Root(type).TypeKind is not (TypeKind.Boolean or TypeKind.Variant)) found = BindingErrors.BooleanRequired(source, span);
                else if (around is IfStatementSyntax or WhileStatementSyntax)
                    found = AsterErrors.Expected(source, span, around is IfStatementSyntax ? "'THEN'" : "'DO'", "'" + stop.Text + "'");
                else return;
                break;
            case CommaReading.Argument when stop.Text == ")" && next is { Text: ")" or "]" or "," } after:
                span = new TextSpan(after.Position, after.Text.Length);
                found = AsterErrors.Expected(source, span, "'END'", "'" + after.Text + "'");
                break;
            default:
                return;
        }
        ReportAfterForcedComma(found, comma, last);
    }

    /// <summary>
    /// What dcc64 37.0 reports after a forced comma's argument (StatementAfterForcedComma, ValueAfterForcedComma), at its own
    /// place, by its rule for errors close together from <paramref name="last"/>, the place of its error before, left out
    /// within 10 columns of it on its line, counted toward E2226 at the comma (Binder.Cuts.cs' CountExtraArgument), one
    /// fewer there where shown (extraArgumentsShown); none left out for a <paramref name="last"/> below 0 (after a warning).
    /// An error before the one where the value ends (not <paramref name="ending"/>: CommaReadOn's binding's, an opener's) is
    /// counted toward E2226 where it is left out, and leaves that count at the comma as it is (TO-DO-PAS "Native Pascal: An
    /// Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its
    /// probes: I := A[Length(S, 1)] in each of many routines, E2226 in the 26th). Whether it is reported.
    /// </summary>
    bool ReportAfterForcedComma(AsterDiagnostic found, int comma, int last, bool ending = true)
    {
        var source = found.Source;
        int at = found.Span.Start;
        if (last >= 0 && source.GetLinePosition(at).Line == source.GetLinePosition(last).Line && at - last <= 10)
        {
            if (!ending) CountAt(found, 1);
            return false;
        }
        Reading(new ReadingPosition(source, at), () => Report(found));
        if (ending) extraArgumentsShown.Add((source, comma));
        return true;
    }

    /// <summary>
    /// The tokens the parser skipped after a forced comma that ends a System routine's call's arguments (ArgumentAfterForcedComma,
    /// CommaValue), from the token after the comma, or from <paramref name="at"/> where that is later. Where the skip stopped
    /// where dcc64 37.0 reads on (ParseOptions.ReadOnAt, CommaReadOn), the call's own parenthesis, missing, takes them, and
    /// the token it stopped at, which the parser took, ends them (TO-DO-PAS "Native Pascal: What Is Left of an Extra
    /// Argument in Brackets and a Variant's Field Type, as dcc64"). With <paramref name="stopWord"/>, a statement's word the
    /// skip stopped at ends them too (CommaValue: I := Abs(Length(S, 1] begin; TO-DO-PAS "Native Pascal: A Statement Word
    /// After a Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64").
    /// </summary>
    List<SyntaxTrivia> SkippedAfterComma(InvocationExpressionSyntax call, int comma, int at = 0, bool stopWord = false)
    {
        var source = call.Source!;
        var skipped = new List<SyntaxTrivia>();
        SyntaxNode root = call;
        while (root.Parent is { } parent) root = parent;
        var lastToken = call.LastToken();
        bool past = false;
        foreach (var token in root.DescendantTokens())
        {
            if (!past)
            {
                if (token != lastToken) continue;
                past = true;
                if (!token.IsMissing) continue;
            }
            foreach (var trivia in token.LeadingTrivia)
                if (trivia.Kind == SyntaxKind.SkippedTokensTrivia && trivia.Source == source && trivia.Position > comma && trivia.Position >= at
                    && (token != lastToken || trivia.Text.Length > 0))
                    skipped.Add(trivia);
            if (token.IsMissing) continue;
            // The end the skip stopped at, or the token where it stopped for dcc64's reading on, ends them.
            if (token.Source == source && (token.Kind == SyntaxKind.EndKeyword
                || compilation.ForcedExpectation(source, token.Position) == ParseOptions.ReadOnAt
                || stopWord && skipped.Count > 0 && StatementWord(token.Text)))
                skipped.Add(new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, token.Text, token.Position, source));
            break;
        }
        return skipped;
    }

    /// <summary>
    /// The first closing parenthesis or bracket, comma or semicolon outside parentheses and brackets among the tokens the
    /// parser skipped after a forced comma (AfterForcedComma: WriteLn(Length(S, 1]), a bracket); null for none.
    /// </summary>
    string? FirstCloserAfterComma(InvocationExpressionSyntax call, int comma)
    {
        int depth = 0;
        foreach (var token in SkippedAfterComma(call, comma))
        {
            if (depth == 0 && token.Text is ")" or "]" or "," or ";") return token.Text;
            depth += token.Text switch { "(" or "[" => 1, ")" or "]" => -1, _ => 0 };
        }
        return null;
    }

    /// <summary>
    /// Whether the call's arguments a forced comma's call is in (<paramref name="opener"/>) are a routine's that is neither a
    /// System routine nor overloaded nor generic and takes more parameters, defaults counted, than the arguments up to the
    /// one holding the call (CommaReadOn): dcc64 37.0's E2035 at a name after the comma in place of its "')' expected" (I :=
    /// G(Length(S, I), 2) of G(X, Y: Integer) and of G(X: Integer; Y: Integer = 0), K3(1, Length(S, I), 2) of three; I :=
    /// F(Length(S, I)) of one, G(1, Length(S, I)) and an overloaded H(X) "')' expected"; TO-DO-PAS "Native Pascal: What Is
    /// Left of an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes).
    /// </summary>
    bool ParametersWantedAround(InvocationExpressionSyntax call, SyntaxNode opener)
    {
        if (opener is not ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation } arguments) return false;
        if (compilation.GetSymbol(invocation.Expression is MemberAccessExpressionSyntax access ? access.Name : invocation.Expression)
            is not RoutineSymbol { Intrinsic: Intrinsic.None, IsOverload: false, TypeParameters.Count: 0 } routine)
            return false;
        int given = ArgumentsUpTo(call, arguments);
        return given > 0 && routine.Parameters.Count > given;
    }

    /// <summary>The number of a call's arguments up to the one that holds <paramref name="call"/>, that one counted (ParametersWantedAround, NextArgumentWanted); 0 for none.</summary>
    static int ArgumentsUpTo(SyntaxNode call, ArgumentListSyntax arguments)
    {
        ArgumentSyntax? holding = null;
        for (SyntaxNode? node = call; node is not null && node != arguments; node = node.Parent)
            if (node is ArgumentSyntax argument && node.Parent?.Parent == arguments) holding = argument;
        for (int given = 0; holding is not null && given < arguments.Arguments.Count; given++)
            if (arguments.Arguments[given] == holding) return given + 1;
        return 0;
    }

    /// <summary>
    /// What dcc64 37.0 reports at a name after a forced comma where the call is in another call's arguments (<paramref
    /// name="opener"/>), there its arguments' end (AfterForcedComma, CommaReadOn): the routine's errors for the arguments up
    /// to the call, E2035 where it takes more parameters than they are (ParametersWantedAround), a System routine's or an
    /// overloaded routine's check of them (CheckedAtName); then what those arguments want there (CloserWanted). Each with the
    /// errors it counts toward E2226 where it only counts them (a count above 0), in the order dcc64 gives them, all at the name.
    /// </summary>
    List<(AsterDiagnostic Error, int Count)> NameInArguments(InvocationExpressionSyntax call, SyntaxNode opener, int comma, TextSpan span,
        Scope scope)
    {
        var source = call.Source!;
        var closer = AsterErrors.Expected(source, span, CloserWanted(opener), "identifier '" + source.Text.Substring(span.Start, span.Length) + "'");
        if (ParametersWantedAround(call, opener)) return [(BindingErrors.NotEnoughParameters(source, span), 0), (closer, 0)];
        var listed = CheckedAtName(call, opener, comma, span, scope);
        listed.Add((closer, 0));
        return listed;
    }

    /// <summary>
    /// The errors a System routine (but Write, WriteLn, Read and ReadLn) or an overloaded routine that is not generic reports
    /// for its arguments up to a forced comma's call where they end at the name after that comma (NameInArguments), as dcc64
    /// 37.0 checks them there (TO-DO-PAS "Native Pascal: A System Routine's Extra Argument Inside Another's and a Call Ended
    /// at a Bracket, as dcc64", its probes: I := Pos(Length(S, I), S) E2250, then its check against the first overload left
    /// out, Pos(S, Length(S, I), S) its W1058 and E2008 shown after the warning; Inc(Length(S, I)) E2064, I :=
    /// Length(Length(S, I)) E2008, S := StringOfChar(Length(S, I), 2) E2250; I := Abs(Length(S, I)) none): the call read up to
    /// the comma, the call and the arguments closed there, parsed and bound apart, its diagnostics from there on at the name.
    /// None for another routine's arguments, nor where that does not parse.
    /// </summary>
    List<(AsterDiagnostic Error, int Count)> CheckedAtName(InvocationExpressionSyntax call, SyntaxNode opener, int comma, TextSpan span,
        Scope scope)
    {
        var found = new List<(AsterDiagnostic Error, int Count)>();
        if (opener is not ArgumentListSyntax { Parent: InvocationExpressionSyntax outer }
            || compilation.GetSymbol(outer.Expression is MemberAccessExpressionSyntax access ? access.Name : outer.Expression) is not RoutineSymbol routine
            || routine.Intrinsic is Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn
            || routine.Intrinsic == Intrinsic.None && (!routine.IsOverload || routine.TypeParameters.Count > 0))
            return found;
        var source = call.Source!;
        int start = outer.Span.Start;
        var expression = SyntaxTree.ParseExpression(source.Text.Substring(start, comma - start) + "))");
        if (expression.GetDiagnostics().Count > 0) return found;
        foreach (var held in Holding(() => BindExpression(expression, scope)))
            if (held.Position >= comma - start && held.Diagnostic.Severity >= DiagnosticSeverity.Warning)
                found.Add((Moved(held.Diagnostic, source, span), held.CountOnly));
        return found;
    }

    /// <summary>
    /// What a statement or an assignment holding a forced comma's call within a call's arguments, parentheses or an index's
    /// brackets reports at the name after that comma beyond what NameInArguments gives there, as dcc64 37.0 checks it there:
    /// each opener closed at the name, the call or the index around the forced comma's call typed, and the statement checked
    /// (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Where a System Routine Checks a Name or a Statement Word
    /// Follows a Bracket, as dcc64", its probes, each in many routines: I := Length(Length(S, I)) E2010 'Integer' and
    /// 'Length', S := Abs(Length(S, I)), S := Abs((Length(S, I))) and S := A[Length(S, I)] E2010 'string' and 'Integer',
    /// WriteLn(Length(Length(S, I))) E2054, Copy(S, 1, Length(Length(S, I))) E2008, an ordinary routine's check of its
    /// argument, I := FQ(Length(S, I)) E2010 'string' and 'Integer' too, Inc(Length(S, I)) nothing more, each left out and
    /// counted). The statement up to the comma, the closers put in, parsed and bound apart; those of its diagnostics after
    /// the comma that the innermost opener's call or index alone does not give before them, where NameInArguments gives
    /// that call's check (ChecksAtName), else all. Where the assignment's value or the statement is a parenthesis that holds
    /// the call, the parenthesis alone in the statement's place (S := (Length(Length(S, I))): Length's E2008 alone, no E2010
    /// of the assignment). None where a set's brackets hold the call, or where the innermost opener is the arguments of
    /// Write, WriteLn, Read, ReadLn or a generic routine; nor where either does not parse.
    /// </summary>
    List<(AsterDiagnostic Error, int Count)>? EnclosingAtName(InvocationExpressionSyntax call, SyntaxNode opener, int comma, TextSpan span,
        ExpressionSyntax top, SyntaxNode around, Scope scope)
    {
        var openers = Openers(call, top);
        bool condition = around is IfStatementSyntax or WhileStatementSyntax;
        if (around is not (AssignmentStatementSyntax or ExpressionStatementSyntax) && !condition || openers.Any(o => o is SetConstructorSyntax)
            || opener is ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation }
            && compilation.GetSymbol(invocation.Expression is MemberAccessExpressionSyntax access ? access.Name : invocation.Expression) is RoutineSymbol routine
            && (routine.Intrinsic is Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn || routine.TypeParameters.Count > 0))
            return null;
        var source = call.Source!;
        string closers = ")" + string.Concat(openers.Select(o => o is IndexExpressionSyntax ? "]" : ")"));
        var alone = BoundAtComma(source, opener is ArgumentListSyntax ? opener.Parent!.Span.Start : opener.Span.Start, comma, closers[..2], scope, false);
        var whole = top is ParenthesizedExpressionSyntax ? BoundAtComma(source, top.Span.Start, comma, closers, scope, false)
            : condition ? BoundAtComma(source, top.Span.Start, comma, closers, scope, false, condition: true)
            : BoundAtComma(source, around.Span.Start, comma, closers, scope, true);
        if (alone is null || whole is null) return null;
        if (!ChecksAtName(call, opener)) return whole.Select(held => (Moved(held.Diagnostic, source, span), held.CountOnly)).ToList();
        if (whole.Count < alone.Count) return null;
        for (int i = 0; i < alone.Count; i++)
            if (alone[i].Diagnostic.Id != whole[i].Diagnostic.Id || alone[i].CountOnly != whole[i].CountOnly) return null;
        return whole.Skip(alone.Count).Select(held => (Moved(held.Diagnostic, source, span), held.CountOnly)).ToList();
    }

    /// <summary>
    /// A name after a forced comma read as the next argument of the System routine around the call in an if's or a while's
    /// condition (NextArgumentWanted: if Copy(Length(S, I), 2) = '' then), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal:
    /// Errors Counted Toward the Limit Where a System Routine Checks a Name or a Statement Word Follows a Bracket, as dcc64",
    /// its probes, each in many routines and over lines): that routine's check of its arguments with the name its next, then
    /// E2035 at the name, and one more there for the comma, as NextArgumentRead reports them; its parenthesis after the name
    /// closes it, and the comma or the parenthesis after that ends the condition, "'THEN'" or "'DO' expected" there. False
    /// where the tokens after the comma are not a name and those two, or where the call so read does not parse.
    /// </summary>
    bool NextArgumentInCondition(InvocationExpressionSyntax call, SyntaxNode opener, int comma, TextSpan span, SyntaxNode around, Scope scope, int last)
    {
        if (opener.Parent is not InvocationExpressionSyntax outer || SkippedAfterComma(call, comma) is not [var named, { Text: ")" }, { Text: "," or ")" } after, ..])
            return false;
        var source = call.Source!;
        int start = outer.Span.Start;
        var expression = SyntaxTree.ParseExpression(source.Text.Substring(start, comma - start) + "), " + named.Text + ")");
        if (expression.GetDiagnostics().Count > 0) return false;
        var listed = new List<(AsterDiagnostic Error, int Count)>();
        foreach (var held in Holding(() => BindExpression(expression, scope)))
            if (held.Position >= comma - start && held.Diagnostic.Severity >= DiagnosticSeverity.Warning)
                listed.Add((Moved(held.Diagnostic, source, span), held.CountOnly));
        listed.Add((BindingErrors.NotEnoughParameters(source, span), 0));
        foreach (var (error, count) in listed) last = ReportAtName(error, count, comma, last);
        extraArgumentsShown.Add((source, comma));
        CountAt(listed[^1].Error, 1);
        string conditionEnd = around is IfStatementSyntax ? "'THEN'" : "'DO'";
        ReportAfterForcedComma(AsterErrors.Expected(source, new TextSpan(after.Position, 1), conditionEnd, "'" + after.Text + "'"), comma, last, ending: false);
        return true;
    }

    /// <summary>
    /// Whether NameInArguments gives the check of the call whose arguments are an opener at the name after a forced comma:
    /// E2035 where it wants more (ParametersWantedAround), a System routine's or an overloaded routine's check of them
    /// (CheckedAtName).
    /// </summary>
    bool ChecksAtName(InvocationExpressionSyntax call, SyntaxNode opener) =>
        opener is ArgumentListSyntax { Parent: InvocationExpressionSyntax outer }
        && (ParametersWantedAround(call, opener)
            || compilation.GetSymbol(outer.Expression is MemberAccessExpressionSyntax access ? access.Name : outer.Expression) is RoutineSymbol routine
            && routine.Intrinsic is not (Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn)
            && !(routine.Intrinsic == Intrinsic.None && (!routine.IsOverload || routine.TypeParameters.Count > 0)));

    /// <summary>
    /// The diagnostics after a forced comma of a source's text from a start to that comma, closers put in after it, parsed as
    /// an expression or a statement and bound apart (EnclosingAtName), warnings and errors; an if's or a while's condition
    /// (<paramref name="condition"/>) E2012 after them where it is no Boolean, as CheckCondition reports it. Null where it
    /// does not parse.
    /// </summary>
    List<HeldDiagnostic>? BoundAtComma(SourceText source, int start, int comma, string closers, Scope scope, bool statement, bool condition = false)
    {
        var text = source.Text.Substring(start, comma - start) + closers;
        SyntaxNode node = statement ? SyntaxTree.ParseStatement(text) : SyntaxTree.ParseExpression(text);
        if (node.GetDiagnostics().Count > 0 || node.Source is not { } apart) return null;
        var bound = Holding(() =>
        {
            if (node is StatementSyntax parsed) BindStatementItself(parsed, scope);
            else
            {
                var expression = (ExpressionSyntax)node;
                var info = BindExpression(expression, scope);
                if (condition && (ProcedureValueOf(expression, info) != ProcedureValue.None || info.Type == lengthRefusedType
                    || !info.IsError && !info.IsType && !IsOpenType(info.Type) && info.Type is { } type
                    && TypeRelations.Root(type).TypeKind is not (TypeKind.Boolean or TypeKind.Variant)))
                    Report(BindingErrors.BooleanRequired(apart, new TextSpan(text.Length - 1, 1)));
            }
        });
        return bound.Where(held => held.Position >= comma - start && held.Diagnostic.Severity >= DiagnosticSeverity.Warning).ToList();
    }

    /// <summary>
    /// A diagnostic of a value parsed and bound apart (CheckedAtName, NextArgumentRead) at its place in the source, with the
    /// errors more than one it counts toward E2226 (moreErrors: a System routine's E2035) kept for that place.
    /// </summary>
    AsterDiagnostic Moved(AsterDiagnostic diagnostic, SourceText source, TextSpan span)
    {
        var moved = diagnostic with { Source = source, Span = span };
        if (moreErrors.TryGetValue((diagnostic.Source, diagnostic.Span.Start, diagnostic.Id), out int more)) moreErrors[(source, span.Start, diagnostic.Id)] = more;
        return moved;
    }

    /// <summary>
    /// One of the errors at a name after a forced comma (NameInArguments, NextArgumentRead): counted toward E2226 where it only
    /// counts (<paramref name="count"/> above 0), a warning reported, after which none is left out, an error by dcc64 37.0's
    /// rule for errors close together from <paramref name="last"/> (ReportAfterForcedComma, counted where left out). The
    /// place of the last one reported after it.
    /// </summary>
    int ReportAtName(AsterDiagnostic error, int count, int comma, int last)
    {
        if (count > 0)
        {
            CountAt(error, count);
            return last;
        }
        if (error.Severity < DiagnosticSeverity.Error)
        {
            Reading(new ReadingPosition(error.Source, error.Span.Start), () => Report(error));
            return -1;
        }
        if (ReportAfterForcedComma(error, comma, last, ending: false)) return error.Span.Start;
        // Left out, with the errors more than one it counts (moreErrors), which a reported one's Found counts.
        if (moreErrors.TryGetValue((error.Source, error.Span.Start, error.Id), out int more)) CountAt(error, more);
        return last;
    }

    /// <summary>
    /// Whether the call's arguments a forced comma's call is in (<paramref name="opener"/>) are a System routine's that dcc64
    /// 37.0 reads on after the name after the comma, as its next argument (NextArgumentRead): one that wants more arguments
    /// than those up to the one holding the call (its arity's least, Copy's two), but Pos, an overloaded routine in dcc64's
    /// System, and Write, WriteLn, Read and ReadLn, whose arguments end at the name.
    /// </summary>
    bool NextArgumentWanted(InvocationExpressionSyntax call, SyntaxNode opener)
    {
        if (opener is not ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation } arguments
            || compilation.GetSymbol(invocation.Expression is MemberAccessExpressionSyntax access ? access.Name : invocation.Expression)
                is not RoutineSymbol { Intrinsic: var intrinsic }
            || intrinsic is Intrinsic.None or Intrinsic.Pos or Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn)
            return false;
        int given = ArgumentsUpTo(call, arguments);
        return given > 0 && given < (intrinsic == Intrinsic.Copy ? 2 : IntrinsicArity(intrinsic).Min);
    }

    /// <summary>
    /// A name after a forced comma where the call is an argument of a System routine that wants more arguments than those up
    /// to it (NextArgumentWanted), in a statement or an assignment's value, which dcc64 37.0 reads as that routine's next
    /// argument, its comma missing, and reads on (TO-DO-PAS "Native Pascal: A System Routine's Extra Argument Inside
    /// Another's and a Call Ended at a Bracket, as dcc64", its probes: S := Copy(Length(S, I), 2) E2008 at I, then "'END'
    /// expected" at the comma after the parenthesis; Insert(Length(S, I), S, 1) E2035 at I, E2008 at the parenthesis, "'END'
    /// expected"; Delete(S, Length(S, I), 2) E2035 at I; S := Copy(Length(S, I)) + S; read on). The statement's value read up
    /// to the token that ends it with a comma put in before the name (CommaValue), parsed and bound apart, its diagnostics
    /// from the name on at their places, E2035 at the name after those there, each by dcc64's rule for errors close together
    /// (ReportAtName); then at that token an assignment's E2010, "'END' expected", or, at a semicolon, end, else or until,
    /// the statements read on from it (ParseOptions.ReadOnAt), as CommaReadOn reads them. Nothing for the call's own value;
    /// null where that value does not parse or no token ends it.
    /// </summary>
    ExpressionInfo? NextArgumentRead(InvocationExpressionSyntax call, int comma, TextSpan span, CommaReading reading, SyntaxNode around,
        ExpressionSyntax top, bool warned, Scope scope)
    {
        if (CommaValue(call, comma, top, CommaStart.Argument, scope) is not { Stop: { } ending } read) return null;
        var source = call.Source!;
        int from = top.Span.Start, last = warned ? -1 : comma;
        commaRead.Add(call);
        var found = new List<(int Place, AsterDiagnostic Error, int Count)>();
        foreach (var held in read.Binding)
        {
            if (held.Diagnostic.Severity < DiagnosticSeverity.Warning) continue;
            int place = from + read.Original(from, held.Position);
            if (place >= span.Start) found.Add((place, Moved(held.Diagnostic, source, TokenSpanAt(source, place)), held.CountOnly));
        }
        var ordered = found.OrderBy(f => f.Place).ToList();
        int atName = 0;
        while (atName < ordered.Count && ordered[atName].Place == span.Start) atName++;
        ordered.Insert(atName, (span.Start, BindingErrors.NotEnoughParameters(source, span), 0));
        foreach (var (_, error, count) in ordered) last = ReportAtName(error, count, comma, last);
        var stop = new TextSpan(ending.Position, ending.Text.Length);
        // A second name where the value ends (S := Copy(Length(S, I J), 2)): what the innermost opener wants at it, then a
        // statement read from it, E2014 at the token after it for a value, the routine's rest skipped (TO-DO-PAS "Native
        // Pascal: A Statement Word After a Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64", its probes).
        // Each counts one more toward E2226, as at a name in a call's arguments (AfterForcedComma: S := Copy(Length(S, I J),
        // 2) in each of many routines over lines, E2226 in the 13th; TO-DO-PAS "Native Pascal: Errors Counted Toward the
        // Limit Around a System Routine's Extra Argument, as dcc64", its probes).
        if (ending.Text is [var initial, ..] && (char.IsLetter(initial) || initial == '_')
            && !SyntaxFacts.IsReservedWord(SyntaxFacts.GetReservedWordKind(ending.Text)) && InnermostOpener(call, top) is { } opener)
        {
            var closer = AsterErrors.Expected(source, stop, CloserWanted(opener), DescribeSkipped(ending.Text));
            last = ReportAtName(closer, 0, comma, last);
            CountAt(closer, 1);
            var skipped = SkippedAfterComma(call, comma);
            int after = skipped.FindIndex(token => token.Position == ending.Position) + 1;
            var named = SyntaxTree.ParseExpression(ending.Text);
            if (after > 0 && after < skipped.Count && named.GetDiagnostics().Count == 0)
            {
                ExpressionInfo value = default;
                if (Holding(() => value = BindExpression(named, scope)).Count == 0
                    && Holding(() => CheckExpressionStatement(named, value, scope)) is [{ Diagnostic: { Id: "E2014" } statement }])
                {
                    var statementError = statement with { Source = source, Span = TokenSpanAt(source, skipped[after].Position) };
                    ReportAfterForcedComma(statementError, comma, last, ending: false);
                    CountAt(statementError, 1);
                }
            }
            return ExpressionInfo.Unknown;
        }
        bool failed = read.Bound.IsError || read.Bound.IsType || read.Binding.Any(h => h.Diagnostic.Severity == DiagnosticSeverity.Error);
        AsterDiagnostic? given = null;
        if (!failed)
        {
            var checking = reading == CommaReading.Assignment && compilation.GetType(((AssignmentStatementSyntax)around).Target) is { } target
                ? Holding(() => CheckValueFor(target, read.Bound, read.Expression, assigned: true))
                : reading == CommaReading.Statement ? Holding(() => CheckExpressionStatement(read.Expression, read.Bound, scope)) : [];
            if (checking.FirstOrDefault(h => h.Diagnostic.Severity == DiagnosticSeverity.Error) is { Diagnostic: { } checkedError })
                given = checkedError with { Source = source, Span = stop };
        }
        if (given is null && !read.ReadOn) given = AsterErrors.Expected(source, stop, "'END'", "'" + ending.Text + "'");
        // Left out, it counts toward E2226 all the same (S := Copy(Length(S, I), 2), Delete(S, Length(S, I), 2) and Insert(S,
        // Length(S, I), 1) in each of many routines: E2226 in the 21st, 26th and 21st; TO-DO-PAS "Native Pascal: Errors Counted
        // Toward the Limit Around a System Routine's Extra Argument, as dcc64", its probes).
        if (given is not null && !ReportAfterForcedComma(given, comma, last)) CountAt(given, 1);
        if (read.ReadOn)
        {
            compilation.ForceError(source, ending.Position, ParseOptions.ReadOnAt);
            extraArgumentsReadOn.Add((source, comma));
        }
        return ExpressionInfo.Unknown;
    }

    /// <summary>
    /// The argument after a forced comma (AfterForcedComma), read from the tokens the parser skipped after it up to the first
    /// closing parenthesis or comma outside parentheses and brackets, parsed and bound apart, its diagnostics dropped: the
    /// expression, its value, that token and the skipped token after it (null at the end of the skipped tokens), and for an
    /// assignment (I := 2) its value and its target's type; null for an argument that ends at another token (but a bracket
    /// where <paramref name="bracketEnds"/>), or that does not parse or bind without an error. From <paramref name="at"/>
    /// where that is after the comma (a name after an @).
    /// </summary>
    (ExpressionSyntax Expression, ExpressionInfo Bound, SyntaxTrivia Stop, SyntaxTrivia? Next, TypeSymbol? Target)? ArgumentAfterForcedComma(
        InvocationExpressionSyntax call, int comma, Scope scope, int at = 0, bool bracketEnds = false)
    {
        var source = call.Source!;
        var skipped = SkippedAfterComma(call, comma, at);
        int depth = 0, count = 0;
        for (; count < skipped.Count && !(depth == 0 && skipped[count].Text is ")" or "]" or "," or ";"); count++)
            depth += skipped[count].Text switch { "(" or "[" => 1, ")" or "]" => -1, _ => 0 };
        if (count == 0 || count == skipped.Count) return null;
        var stop = skipped[count];
        if (stop.Text is not (")" or ",") && !(bracketEnds && stop.Text == "]")) return null;
        int from = skipped[0].Position, to = skipped[count - 1].Position + skipped[count - 1].Text.Length;
        // An assignment (Str(I, S, I := 2)): its value, given to its target's type (Target).
        int assign = skipped.FindIndex(0, count, trivia => trivia.Text == ":=");
        TypeSymbol? target = null;
        if (assign >= 0)
        {
            var assigned = SyntaxTree.ParseExpression(source.Text.Substring(from, skipped[assign].Position - from));
            ExpressionInfo place = default;
            if (assign == 0 || assign == count - 1 || assigned.GetDiagnostics().Count > 0
                || Holding(() => place = BindExpression(assigned, scope)).Any(h => h.Diagnostic.Severity == DiagnosticSeverity.Error)
                || place.IsError || place.Type is not { } placeType)
                return null;
            target = placeType;
            from = skipped[assign + 1].Position;
        }
        var expression = SyntaxTree.ParseExpression(source.Text.Substring(from, to - from));
        if (expression.GetDiagnostics().Count > 0) return null;
        ExpressionInfo bound = default;
        var binding = Holding(() => bound = BindExpression(expression, scope));
        if (bound.IsError || binding.Any(h => h.Diagnostic.Severity == DiagnosticSeverity.Error)) return null;
        return (expression, bound, stop, count + 1 < skipped.Count ? skipped[count + 1] : null, target);
    }

    /// <summary>
    /// How dcc64 37.0 takes a System routine called with empty parentheses (BindIntrinsicCall): false for E2029 "Expression
    /// expected but ')' found", as for the routines it compiles itself; true for E2250, of the overloads of its System's
    /// source (Sin(), UniqueString()); null for a call as npas binds it: one without arguments (Exit(), Pi()), E2066 (Break(),
    /// Continue()), E2035 of an ordinary procedure (Move()), and Write(), Read() and their kin, after which dcc64 wants an
    /// end. Slice() is BindSlice's.
    /// </summary>
    static bool? EmptyParenthesesOverloads(Intrinsic intrinsic) => intrinsic switch
    {
        Intrinsic.Exit or Intrinsic.Pi or Intrinsic.Fail or Intrinsic.Break or Intrinsic.Continue or Intrinsic.Write
            or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn or Intrinsic.Move => null,
        Intrinsic.UniqueString or Intrinsic.Pos or Intrinsic.UpCase or Intrinsic.Frac or Intrinsic.Int or Intrinsic.Exp or Intrinsic.Ln
            or Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan or Intrinsic.Sqrt => true,
        _ => false,
    };

    /// <summary>
    /// Whether Pos's first three arguments fit one of its System's overloads: SubStr and Str strings, characters, PChars or
    /// Variants, Offset an integer or a Variant, as dcc64 37.0 takes them (Pos(S, S, V) nothing reported); an argument in
    /// error takes anything, but a name reported undeclared, its call, index or dereference as SubStr or Str, which dcc64
    /// takes as an Integer or in error there (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as
    /// dcc64", its probes: Pos(Foo, S), Pos(S, Foo), Pos(Foo[1], S) E2250, then the check against the first overload, which
    /// passes it over). Length's call of an argument it refuses (LengthRefused) fits none of them (TO-DO-PAS "Native Pascal:
    /// Length of an Argument in Error and Its Refused Call Elsewhere, as dcc64", its probes: Pos(Length(J), S), Pos(S,
    /// Length(J)) and Pos(S, S, Length(J)) E2250).
    /// </summary>
    static bool PosFits(List<Argument> arguments)
    {
        bool Refused(int index) => index < arguments.Count && arguments[index].Info.Type == lengthRefusedType;
        bool Text(int index) => !(index < arguments.Count && arguments[index].Info.Type == undeclaredType) && !Refused(index)
            && (KnownType(arguments, index) is not { } t
                || TypeRelations.Root(t) is { TypeKind: TypeKind.String or TypeKind.Char or TypeKind.Variant } or { TypeKind: TypeKind.Pointer, ElementType.TypeKind: TypeKind.Char });
        bool Offset(int index) => !Refused(index) && (KnownType(arguments, index) is not { } t || TypeRelations.Root(t).TypeKind is TypeKind.Integer or TypeKind.Variant);
        return Text(0) && Text(1) && (arguments.Count < 3 || Offset(2));
    }

    /// <summary>
    /// Pos's arguments checked again after its E2250, or its E2034 where its first three fit no overload (PosFits), against
    /// the first of its System's overloads, Pos(const SubStr, Str: ShortString; Offset: Integer), as dcc64 37.0 checks a call
    /// that no overload takes against the first of them (its probes; a program's own overloads too, Native Pascal Language
    /// Reference, section 16): SubStr and Str warned of as given to a short string (WarnNarrowedString, WarnStringArgument:
    /// W1058 'string' to 'ShortString' for a string or a Char, 'Variant' for a Variant), E2008 where no short string takes
    /// them, an array of Char among them; Offset's E2010 where no Integer takes it; E2035 for Str missing. Each where dcc64's
    /// reading has got to, at the call's closing parenthesis, so that the flood control (Binder.cs' Flood) leaves out the
    /// errors before the first warning, each warning after the first and each error after the first after it, as dcc64's:
    /// Pos(1, S) W1058, Pos(S, 1) W1058 then E2008, Pos(1, 2) and Pos(SS, SS, 'a') nothing more.
    /// </summary>
    void PosAgainstShortString(List<Argument> arguments, SyntaxToken name)
    {
        if (CallClose(name) is not { } close || close.IsMissing) return;
        var shortString = SystemType("ShortString");
        Reading(At(close), () =>
        {
            for (int i = 0; i < 3; i++)
            {
                if (i == arguments.Count)
                {
                    if (i < 2) ReportCall(name, BindingErrors.NotEnoughParameters);
                    return;
                }
                var argument = arguments[i];
                // Length's call of an argument it refuses (LengthRefused): E2035, as dcc64 37.0 reports it of each of the three
                // (its probes: Pos(S, Length(J)) and Pos(S, S, Length(J)) W1058, then E2035).
                if (argument.Info.Type == lengthRefusedType)
                {
                    Report(argument.Syntax, BindingErrors.NotEnoughParameters);
                    continue;
                }
                // An untyped parameter's value: no short string's, E2008 (ProcedureArgument; Pos(S, X)).
                if (i < 2 && IsUntypedValue(argument.Info))
                {
                    Report(argument.Syntax, BindingErrors.IncompatibleTypesPlain);
                    continue;
                }
                if (argument.Elements is not null || argument.Info.IsError || KnownType(arguments, i) is not { } type) continue;
                var root = TypeRelations.Root(type);
                if (i == 2)
                {
                    if (root.TypeKind is not (TypeKind.Integer or TypeKind.Variant))
                        Report(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, "Integer", ValueTypeName(argument.Syntax, argument.Info)));
                    continue;
                }
                WarnNarrowedString(argument.Syntax, shortString, argument.Info);
                WarnStringArgument(argument.Syntax, shortString, argument.Info);
                if (root.TypeKind is not (TypeKind.String or TypeKind.Char or TypeKind.Variant) && TypeRelations.CharPointerElement(root) is null
                    && TypeRelations.CharArrayElement(root) is not { Size: 1 })
                    Report(argument.Syntax, BindingErrors.IncompatibleTypesPlain);
            }
        });
    }

    /// <summary>
    /// Pos's SubStr and Str as dcc64 37.0 converts them to the overload it chooses among its System's four (UnicodeString,
    /// WideString, RawByteString, ShortString; its probes of each pair of text types), warned of as given to that string
    /// (WarnStringArgument): beside a UTF-16 string, Char or PChar the UnicodeString one (Pos(S, A) W1057 'AnsiString' to
    /// 'string'), but a UTF-16 string beside a WideString E2251; else beside a WideString the WideString one (W1057
    /// 'AnsiString' to 'WideString'); else a Variant beside a short string or an AnsiChar the ShortString one, beside a byte
    /// string or a PAnsiChar the RawByteString one (W1058 'Variant' to 'RawByteString'), beside a Variant nothing to warn of;
    /// byte strings, AnsiChars and short strings among themselves nothing either.
    /// </summary>
    void PosConversions(List<Argument> arguments, SyntaxToken name)
    {
        if (KnownType(arguments, 0) is not { } first || KnownType(arguments, 1) is not { } second) return;
        char a = PosTextKind(first), b = PosTextKind(second);
        if (a == 'S' && b == 'W' || a == 'W' && b == 'S')
        {
            ReportCall(name, (s, t) => BindingErrors.AmbiguousOverload(s, t, name.ValueText));
            return;
        }
        bool utf16 = a == 'S' || a == 'C' || b == 'S' || b == 'C', shortOrChar = a == 'H' || a == 'A' || b == 'H' || b == 'A';
        string? target = utf16 ? "string"
            : a == 'W' || b == 'W' ? "WideString"
            : a == 'V' && b == 'V' ? null
            : a == 'V' || b == 'V' ? (shortOrChar ? "ShortString" : "RawByteString")
            : null;
        if (target is null || SystemType(target) is not { } type) return;
        for (int i = 0; i < 2; i++)
        {
            var argument = arguments[i];
            Reading(argument.Syntax, () => WarnStringArgument(argument.Syntax, type, argument.Info));
        }
    }

    /// <summary>
    /// A text type's kind among Pos's overloads (PosConversions): 'S' a UTF-16 string, 'C' a Char or a PChar, 'W' a
    /// WideString, 'B' a byte string or a PAnsiChar, 'A' an AnsiChar, 'H' a short string, 'V' a Variant, '?' another.
    /// </summary>
    static char PosTextKind(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Variant) return 'V';
        if (root.TypeKind == TypeKind.Char) return root.Size == 1 ? 'A' : 'C';
        if (TypeRelations.CharPointerElement(root) is { } element) return element.Size == 1 ? 'B' : 'C';
        if (root.TypeKind != TypeKind.String) return '?';
        if (root.MaxLength is not null) return 'H';
        if (TypeRelations.IsByteString(root)) return 'B';
        return root.Name == "WideString" ? 'W' : 'S';
    }

    /// <summary>
    /// A System routine's call that is no constant's: its arguments' count and kinds checked, its result typed. Where an
    /// argument's type is not known nothing is reported on it. dcc64 37.0 checks the arguments one by one as it reads them,
    /// an argument in error passed over (TO-DO-PAS "Native Pascal: A System Routine's Arguments Checked Past One in Error":
    /// Copy('abc', 'x', Missing) is E2008, then E2003): each argument's own diagnostics, held while it was bound
    /// (BindArguments), are reported before its check (ReleaseThrough), and those of the arguments after it after. A
    /// procedure's call checked without an error is no value (IsProcedureCall; ProcedureValueOf): I := Halt(1), R := Inc(I),
    /// I := WriteLn('x') E2010 naming it 'procedure, untyped pointer or untyped parameter', as dcc64 37.0 reports them
    /// (TO-DO-PAS "Native Pascal: System Procedures Given to a Record as Values"); one in error, Exit's value in a procedure
    /// (E2025), nothing more.
    /// </summary>
    ExpressionInfo BindIntrinsicCall(Intrinsic intrinsic, SyntaxNode call, ExpressionSyntax callee, List<Argument> arguments, Scope scope)
    {
        int reportedBefore = reportedCount;
        var (outerSeparators, outerMissing) = (separatorsPending, separatorsWanted);
        var (min, max) = IntrinsicArity(intrinsic);
        // Semicolons taken as its commas (Binder.Cuts.cs' SeparatorsTaken): each one's E2035 after the checks of the arguments
        // before it (ReportSeparatorsThrough).
        separatorsPending = call is InvocationExpressionSyntax separated && SeparatorsTaken(separated) is { Count: > 0 } taken ? taken : null;
        separatorsWanted = intrinsic == Intrinsic.Copy ? 2 : min;
        try
        {
            var name = callee.LastToken()!;
            // Fail with arguments: dcc64 37.0's E2066 at them, which it parses as an operand after Fail's statement.
            if (intrinsic == Intrinsic.Fail && arguments.Count > 0 && call is InvocationExpressionSyntax failed)
            {
                Report(failed.Arguments, AsterErrors.MissingOperatorOrSemicolon);
                return ExpressionInfo.OfValue(null) with { IsProcedureCall = true };
            }
            // Break and Continue with parentheses, empty too (Break();, I := Break(), Continue(2)): dcc64 37.0's E2097 outside a
            // loop, else its E2066 at them, nothing more.
            if (intrinsic is Intrinsic.Break or Intrinsic.Continue && call is InvocationExpressionSyntax broken)
            {
                if (loopDepth == 0) Report(call, BindingErrors.BreakOutsideLoop);
                else Report(broken.Arguments, AsterErrors.MissingOperatorOrSemicolon);
                return Failed;
            }
            if (intrinsic == Intrinsic.Slice) return BindSlice(call, callee, arguments);
            // A name reported undeclared, its call or it in parentheses, checked as an Integer's variable or value, as dcc64 37.0
            // checks it (UndeclaredTaken); the arguments as bound kept for what follows from the name itself.
            var bound = arguments;
            arguments = UndeclaredTaken(intrinsic, arguments);
            // Halt(), Length() and the other routines dcc64 37.0 compiles itself, with empty parentheses: its parser wants an
            // expression at the ')', E2029 (TO-DO-PAS "Native Pascal: Halt() and RunError() With Empty Parentheses"), H2243 after
            // Initialize and Finalize where its reading has got to after them; Sin() and the others of overloads in its System
            // E2250 there (EmptyParenthesesOverloads).
            // Write(), WriteLn(), Read() and ReadLn(): dcc64 37.0's E2029 "'END' expected" at the ')', after which it reads on
            // as after until among statements (ForceError; TO-DO-PAS "Native Pascal: Write(), WriteLn(), Read() and ReadLn()
            // With Empty Parentheses").
            if (arguments.Count == 0 && intrinsic is Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn
                && call is InvocationExpressionSyntax { Arguments.CloseParen: { IsMissing: false } emptyClose })
            {
                if (!compilation.ForceError(emptyClose, "'END'")) Report(emptyClose, (s, t) => AsterErrors.Expected(s, t, "'END'", "')'"));
                return Failed;
            }
            if (arguments.Count == 0 && call is InvocationExpressionSyntax { Arguments: { } empty } && EmptyParenthesesOverloads(intrinsic) is { } overloads)
            {
                var close = empty.CloseParen;
                if (overloads) Reading(After(close), () => Report(callee, (s, t) => BindingErrors.NoOverload(s, t, intrinsic.ToString())));
                else
                {
                    // Include() and Exclude(): read on after it as dcc64 reads on, as after until (ForceError; TO-DO-PAS "Native
                    // Pascal: A Second E2029 After Include() and Exclude()"); the others not.
                    if (intrinsic is not (Intrinsic.Include or Intrinsic.Exclude) || !compilation.ForceError(close, "Expression"))
                        Report(close, (s, t) => AsterErrors.Expected(s, t, "Expression", "')'"));
                    if (intrinsic is Intrinsic.Initialize or Intrinsic.Finalize) Reading(After(close), () => Report(close, BindingErrors.NeedsNoInitialize));
                }
                return Failed;
            }
            // New's or Dispose's second argument where it calls no constructor or destructor (NewOrDisposeSecond).
            if (intrinsic is Intrinsic.New or Intrinsic.Dispose && call is InvocationExpressionSyntax newOrDispose
                && NewOrDisposeSecond(intrinsic, newOrDispose, arguments) is { } secondTaken)
                return secondTaken;
            // New's one argument before a semicolon that a statement follows (NewBeforeStatement); that is no pointer
            // (NewOfNoPointer).
            if (intrinsic == Intrinsic.New && arguments.Count == 1 && call is InvocationExpressionSyntax newOne
                && (NewBeforeStatement(newOne, arguments) ?? NewOfNoPointer(newOne, arguments)) is { } refusedNew)
                return refusedNew;
            // A System routine dcc64 37.0 compiles itself given an argument beyond its last (LastArgument; Include's third,
            // RunError's second, Length's second, Pi's first...): its parser wants their ')' at the comma before it, or at the
            // argument where it takes none, E2029, and reads on after it as after until, the rest of the block skipped
            // (ForceError; TO-DO-PAS "Native Pascal: RunError Without an Argument" for RunError's, "Native Pascal: System
            // Routines npas Lacks" for GetDir's to SeekEoln's, "Native Pascal: Inc and Dec of a Variant" for Inc's and Dec's,
            // "Native Pascal: A System Routine's Extra Argument as dcc64 Reports It" for the others').
            int last = LastArgument(intrinsic, arguments);
            if (last >= 0 && arguments.Count > last && call is InvocationExpressionSyntax { Arguments.Arguments: var listed } && listed.SeparatorCount >= last)
            {
                // Str(X:5:2, S, S) of an untyped parameter's value or a type parameter's: read as Str(X:5:2, S), its E2014 at
                // the comma after S, nothing more in the routine, as dcc64 37.0 reads it (StrPrecisionText).
                if (intrinsic == Intrinsic.Str && arguments.Count > 2 && StrOfNoValue(arguments[0])
                    && arguments[0].Syntax.Parent is ArgumentSyntax { Precision: not null })
                {
                    CheckIntrinsicArguments(intrinsic, call, arguments.GetRange(0, 2), scope);
                    return Failed;
                }
                var at = last > 0 ? listed.GetSeparator(last - 1) : listed[0].FirstToken()!;
                if (!compilation.ForceError(at, "')'")) Report(at, (s, t) => AsterErrors.Expected(s, t, "')'", DescribeToken(at)));
                return Failed;
            }
            // Ptr(S, O): dcc64 37.0's E2091 at the call, after which it reads on (its probes).
            if (intrinsic == Intrinsic.Ptr && arguments.Count == 2)
            {
                Release(arguments);
                Report(call, BindingErrors.SegmentOffsetPairs);
                return Failed;
            }
            // Pos of too many arguments or too few: E2034 at its fourth argument, then where its first three fit no overload
            // E2250, or E2250 for SubStr alone, each followed by the check against its first overload (PosAgainstShortString),
            // its value an Integer, as dcc64 37.0 reports it (its probes: S := Pos(1, S, 2, 3) W1058, then the assignment's
            // E2010 'string' and 'Integer').
            if (max >= 0 && arguments.Count > max)
            {
                // Move's three arguments checked before its E2034, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: What
                // Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes: Move(B, 'x', 1, 2) E2197,
                // Move('x', B, 1, 2) E2036, E2034 then where it is more than 10 columns after them).
                if (intrinsic == Intrinsic.Move) CheckIntrinsicArguments(intrinsic, call, arguments.GetRange(0, max), scope, partial: true);
                ReleaseThrough(arguments, max - 1);
                Report(arguments[max].Syntax, BindingErrors.TooManyParameters);
                if (intrinsic != Intrinsic.Pos) return ExpressionInfo.OfValue(null);
                if (!PosFits(arguments))
                {
                    ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                    PosAgainstShortString(arguments, name);
                }
                return ExpressionInfo.OfValue(Types.Integer);
            }
            if (arguments.Count < min)
            {
                if (intrinsic != Intrinsic.Pos)
                {
                    // The arguments given checked first, one by one as dcc64 37.0 reads them, then E2035 where they end, which
                    // the flood control leaves out within 10 columns of their errors (TO-DO-PAS "Native Pascal: Item 38's Older
                    // Cases and the Arguments Checked Before E2035, as dcc64", its probes: Val(1) and Delete(1, 2) E2008,
                    // Move(B, 1) E2197, Include(J) E2008 and the routine's statements after it skipped; Insert(1), Str(J)
                    // and GetMem(P) E2035).
                    if (arguments.Count > 0) CheckIntrinsicArguments(intrinsic, call, arguments, scope, partial: true);
                    Release(arguments);
                    // Include's or Exclude's of no set ends at its E2008, no E2035 found (its probes: Include(J; in each of many
                    // routines, E2226 in the 51st).
                    var given = KnownType(arguments);
                    // Insert's errors dcc64 finds after its E2035, counted with it: of a Source alone that is no text (Insert(J)),
                    // of a Dest that is no variable (Insert(S, 'abc'), E2197; its probes, E2226 in the 15th and the 26th).
                    int extra = intrinsic != Intrinsic.Insert ? 0
                        : arguments.Count == 1 ? (given is not null && arguments[0].Elements is null && !TypeRelations.IsTextual(given) ? 1 : 0)
                        : !arguments[1].Info.IsError && !IsWritable(arguments[1].Syntax, arguments[1].Info) ? 1 : 0;
                    // Str(X), Str(X:5) and Str(X:5:2) of an untyped parameter's value or a type parameter's (StrNoText).
                    if (intrinsic == Intrinsic.Str && arguments.Count == 1 && StrOfNoValue(arguments[0]))
                        StrNoText(call, arguments[0], name, min - arguments.Count);
                    else if (!(intrinsic is Intrinsic.Include or Intrinsic.Exclude
                        && (given is not null && TypeRelations.Root(given).TypeKind != TypeKind.Set || arguments.Count > 0 && IsUntypedValue(arguments[0].Info))))
                        ReportNotEnough(intrinsic, name, min - arguments.Count, extra);
                    return ExpressionInfo.OfValue(null);
                }
                Release(arguments);
                ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                PosAgainstShortString(arguments, name);
                return ExpressionInfo.OfValue(Types.Integer);
            }
            if (UntypedArgument(intrinsic, call, arguments, name) || ProcedureArgument(intrinsic, arguments, name))
            {
                // Finalize(I, X): the hint of its first argument after the second's E2008, as dcc64 37.0 reports them.
                if (intrinsic is Intrinsic.Initialize or Intrinsic.Finalize) HintNoInitialize(call, arguments);
                return ExpressionInfo.OfValue(IntrinsicResult(intrinsic, call, arguments, quiet: true));
            }
            CheckIntrinsicArguments(intrinsic, call, arguments, scope);
            if (intrinsic is Intrinsic.Initialize or Intrinsic.Finalize) HintNoInitialize(call, arguments);
            // A function of a name reported undeclared alone (Undeclared) of the type dcc64 37.0 gives it (UndeclaredArgumentResult);
            // not where a constant must be (Binder.cs' UndeclaredIn), nor in a call its parenthesis does not close, a dot
            // after the name ending it (Binder.Cuts.cs: while Abs(Lost.Y) = 0 do its "')' expected" alone).
            if (arguments.Count == 1 && arguments[0].Info.Type == undeclaredType && constantWanted == 0
                && call is InvocationExpressionSyntax { Arguments.CloseParen.IsMissing: false } && UndeclaredArgumentResult(intrinsic) is { } undeclaredResult)
                return ExpressionInfo.OfValue(undeclaredResult);
            // Length's call whose argument it refuses (E2008) or that is in error: of no type but the one dcc64 37.0 names
            // 'Length' (LengthRefused).
            if (intrinsic == Intrinsic.Length && LengthRefused(call, arguments)) return ExpressionInfo.OfValue(lengthRefusedType);
            // Of a name reported undeclared that is in error (its index, its dereference): Pos's, UpCase's and the file
            // functions' results, as dcc64 37.0 types them (UndeclaredInError).
            if (UndeclaredInError(intrinsic, call, bound, name) is { } inError) return inError;
            // Concat's call of such a name taken as an Integer, of dynamic arrays, in error after its checks below (S :=
            // Concat(A, Foo) E2008 alone), of strings as they join (S := Concat(PA, Foo) W1057 'PAnsiChar' to 'string').
            bool undeclaredTaken = arguments.Exists(argument => argument.Info.IsUndeclaredTaken);
            // Length's call of an argument it refuses (LengthRefused) given to a System function of an ordinal or a number
            // (LengthRefusedBy): E2008 at the token after it, the real functions' and UpCase's E2250 at the call's closing
            // parenthesis, the call then of the type dcc64 37.0 gives it (I := Low(Length(Foo)) E2008 twice; TO-DO-PAS "Native
            // Pascal: Length of an Argument in Error and Its Refused Call Elsewhere, as dcc64", its probes: B := Ord(Length(J))
            // E2008 twice, then E2010 'Boolean' and 'Integer').
            if (arguments.Count == 1 && arguments[0].Info.Type == lengthRefusedType && LengthRefusedBy(intrinsic) is { } lengthRefusal)
            {
                ReleaseThrough(arguments, 0);
                if (lengthRefusal.Overloads) ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                else if (!lengthRefusal.Silent) ReportArgument(arguments[0].Syntax, BindingErrors.IncompatibleTypesPlain);
                return lengthRefusal.Result is { } refusedType ? ExpressionInfo.OfValue(refusedType) : Failed;
            }
            // A call with an argument in error is in error itself, nothing more reported on it.
            if (arguments.Any(argument => argument.Info.IsError)) return Failed;
            // Concat of strings refused (StringConcatRefused): in error, no E2010 of its string after it (I := Concat(S, A)).
            if (intrinsic == Intrinsic.Concat && ConcatArrayType(arguments, call) is null && StringConcatRefused(arguments)) return Failed;
            if (intrinsic == Intrinsic.Concat && ConcatArrayType(arguments, call) is null) ConcatJoined(call, arguments);
            if (intrinsic == Intrinsic.Concat && undeclaredTaken && ConcatArrayType(arguments, call) is not null) return Failed;
            // Abs, Round and Trunc of a value they refuse with E2008 an Integer and an Int64 all the same, checked as such after
            // it where not within 10 columns of it (B := Abs('x') E2010 'Boolean' and 'Integer', if Abs('x') then E2012,
            // Abs('x'); E2014, B := Round(S) E2010 'Boolean' and 'Int64'), Sqr and the real functions in error, nothing more
            // reported on them, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant
            // Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its probes).
            if (NumberArgumentRefused(intrinsic, arguments, name, out var refusedResult))
                return refusedResult is null ? Failed : ExpressionInfo.OfValue(refusedResult);
            if (BoundsArgumentRefused(intrinsic, arguments)) return Failed;
            // An atomic call whose target is refused: a value dcc64 37.0 reads as a name no scope declares (Undeclared): E2015
            // beside nil, an object or a pointer, E2008 given to Assigned, E2017 dereferenced, a dot after it ending the
            // statement's part (Binder.Cuts.cs' RefusedAtomicCall), nothing else (TO-DO-PAS "Native Pascal: What dcc64 Reports
            // After a Refused Atomic Call on an Object", its probes).
            if (AtomicArgumentRefused(intrinsic, arguments, out bool targetRefused)) return targetRefused ? Undeclared : Failed;
            // UpCase of a value that is no character (a string, a number, a Variant, a PChar): E2250 at its closing
            // parenthesis, as dcc64 37.0 reports it of its System's overloads (TO-DO-PAS "Native Pascal: A Call Checked Again
            // Against the First Overload After E2250, as dcc64", its probes), the call then of its first overload's result, an
            // AnsiChar, as dcc64 types it (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as
            // dcc64", its probes: S := UpCase(I) W1057 'AnsiChar' to 'string', I := UpCase(I) E2010 'Integer' and 'AnsiChar'),
            // its E2250 counting two errors toward the limit of 100 (E2226; C := UpCase(J) in each of 60 lines, E2226 in the
            // 34th), one of a name reported undeclared (UndeclaredInError).
            if (intrinsic == Intrinsic.UpCase && arguments.Count == 1 && !arguments[0].Info.IsType && KnownType(arguments) is { } upCased
                && TypeRelations.Root(upCased).TypeKind != TypeKind.Char)
            {
                ReleaseThrough(arguments, 0);
                ReportCall(name, (s, t) =>
                {
                    moreErrors[(s, t.Start, "E2250")] = 1;
                    return BindingErrors.NoOverload(s, t, name.ValueText);
                });
                return ExpressionInfo.OfValue(Types.AnsiChar);
            }
            // Round(R) and Trunc(R) of a record: its own class operator's call, for the lowering (RoundingOperator).
            if (RoundingOperator(intrinsic, arguments) is { } rounding) compilation.Operator(call, rounding);
            // Fail's call no value, a procedure's (if Fail then its E2012, as dcc64 37.0 reports it; ProcedureValueOf), nor
            // another procedure's checked without an error.
            bool procedureCall = intrinsic == Intrinsic.Fail || SystemUnit.IsProcedure(intrinsic) && reportedCount == reportedBefore;
            return ExpressionInfo.OfValue(IntrinsicResult(intrinsic, call, arguments, quiet: false))
                with { TakenUnsigned = IntrinsicTakenUnsigned(intrinsic, arguments), IsProcedureCall = procedureCall };
        }
        finally
        {
            Release(arguments);
            ReportSeparatorsThrough(int.MaxValue);
            // A missing argument after a semicolon taken as a comma: its errors counted where the arguments end, the E2035
            // there, still too few, left out after the syntax error there (MissingAfterSeparator).
            if (call is InvocationExpressionSyntax endedEarly && MissingAfterSeparator(endedEarly) is { } at)
                CountAt(BindingErrors.NotEnoughParameters(endedEarly.Source!, new TextSpan(at, 0)),
                    1 + 3 * Math.Max(separatorsWanted - arguments.Count, 0));
            (separatorsPending, separatorsWanted) = (outerSeparators, outerMissing);
        }
    }

    /// <summary>
    /// Where a System routine's last argument, after a semicolon taken as its comma, is missing, its syntax error there (Delete(S;
    /// then end: "Expression expected" at end): that token's position, where dcc64 37.0 counts one error more for the argument
    /// toward its limit of 100 (E2226) after that error, and the E2035 it leaves out there where the arguments are still too
    /// few, three for each argument missing (BindIntrinsicCall; TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a
    /// Semicolon, and Item 38's Older Cases, as dcc64", its probes, each shape after 90 to 100 errors: SetLength(S; then end
    /// one, Delete(S; and Delete(1; then end four, FillChar(B; J; then end one, after the "Expression expected"); null for
    /// another call, and for a statement read as the argument (Binder.Bodies.cs' StatementTakenAsArgument).
    /// </summary>
    int? MissingAfterSeparator(InvocationExpressionSyntax invocation)
    {
        if (invocation.Arguments is not { CloseParen.IsMissing: true, Arguments: { Count: > 1 } arguments }
            || arguments[^1].Expression is not IdentifierNameSyntax { Identifier: { IsMissing: true } missing }
            || !missing.Diagnostics.Any() || invocation.Source is not { } source
            || SeparatorsTaken(invocation) is not [.., var (last, _)] || last != arguments.Count - 2)
            return null;
        return PositionAfter(source, missing.Position);
    }

    /// <summary>
    /// The semicolons taken as the commas of the System routine's call BindIntrinsicCall checks (Binder.Cuts.cs'
    /// SeparatorsTaken), each after the argument of its index, whose E2035 have not been reported yet, and the arguments the
    /// routine wants (Copy's of a string two); null outside such a call.
    /// </summary>
    List<(int Index, SyntaxTrivia Separator)>? separatorsPending;
    int separatorsWanted;

    /// <summary>
    /// The E2035 of each semicolon taken as a comma (separatorsPending) before the argument of an index, dcc64 37.0's reading
    /// at the semicolon once it has read and checked the arguments before it (Delete(1; then J := 1;: E2008 for the 1 at the
    /// semicolon, its E2035 there left out by the flood control; TO-DO-PAS "Native Pascal: Item 38's Older Cases and the
    /// Arguments Checked Before E2035, as dcc64", its probes). dcc64 counts two errors for it toward its limit of 100 (E2226;
    /// TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a Semicolon, and Item 38's Older Cases, as dcc64", its
    /// probes, each shape after 90 to 100 errors: SetLength(S; then end two at the semicolon, "Expression expected" at end,
    /// then one there; Delete(S; then J := 'x'; two at the semicolon, three for the E2035 at :=; FillChar(B; J; then end two
    /// at each semicolon); a missing argument after it, where the arguments end, more (MissingAfterSeparator).
    /// </summary>
    void ReportSeparatorsThrough(int index)
    {
        while (separatorsPending is { Count: > 0 } pending && pending[0].Index < index)
        {
            var (_, separator) = pending[0];
            pending.RemoveAt(0);
            moreErrors[(separator.Source, separator.Span.Start, "E2035")] = 1;
            Reading(new ReadingPosition(separator.Source, separator.Position),
                () => Report(BindingErrors.NotEnoughParameters(separator.Source, separator.Span)));
        }
    }

    /// <summary>
    /// A System routine's E2035 for its call given fewer arguments than it takes, at its name (ReportCall). dcc64 37.0 counts
    /// three errors for each argument missing toward its limit of 100 (E2226), Str's one more, but for the routines its System
    /// declares (Move, Reset, Rewrite and the others LastArgument names), one (Found; TO-DO-PAS "Native Pascal: Item 38's
    /// Older Cases and the Arguments Checked Before E2035, as dcc64", its probes: SetLength(S) and Copy(S) in each of many
    /// routines, E2226 in the 34th, Val(S) and FillChar(B) in the 17th, Str(J) in the 26th, Move(B) in the 101st), and the
    /// errors it finds after it, left out, one more each (<paramref name="extra"/>: Insert(J) and Insert(1) E2226 in the 15th,
    /// Insert('a') in the 17th).
    /// </summary>
    void ReportNotEnough(Intrinsic intrinsic, SyntaxToken name, int missing, int extra = 0)
    {
        if (intrinsic != Intrinsic.SetLength && intrinsic != Intrinsic.Copy && LastArgument(intrinsic, []) == -1)
        {
            ReportCall(name, BindingErrors.NotEnoughParameters);
            return;
        }
        int more = 3 * Math.Max(missing, 1) - 1 + (intrinsic == Intrinsic.Str ? 1 : 0) + extra;
        ReportCall(name, (s, t) =>
        {
            moreErrors[(s, t.Start, "E2035")] = more;
            return BindingErrors.NotEnoughParameters(s, t);
        });
    }

    /// <summary>
    /// E2197 for a constant given to a System routine's untyped var parameter (FillChar's, BlockRead's buffer, Move's Dest) or
    /// to SetString's string, at the argument: dcc64 37.0 counts two errors for it toward its limit (Found; TO-DO-PAS "Native
    /// Pascal: Item 38's Older Cases and the Arguments Checked Before E2035, as dcc64", its probes: FillChar(1, 1, 0),
    /// BlockRead(F, 1, 1), Move(B, 1, 1) and SetString(C, P, 1) in each of many routines, E2226 in the 51st); one for a
    /// variable or a name reported undeclared in parentheses (TO-DO-PAS "Native Pascal: System Routines' Errors After an
    /// Undeclared Name, as dcc64", its probes: FillChar((J), 2, 0), FillChar((Foo), 2, 0) and Move(B, (J), 1) in 60 lines,
    /// no E2226).
    /// </summary>
    void ConstantAsUntypedVar(SyntaxNode argument) =>
        ReportArgument(argument, (s, t) =>
        {
            if (argument is not ParenthesizedExpressionSyntax) moreErrors[(s, t.Start, "E2197")] = 1;
            return BindingErrors.ConstantObjectAsVar(s, t);
        });

    /// <summary>
    /// Initialize or Finalize of a value whose type needs neither (NeedsNoInitialize): H2243 at the call's closing
    /// parenthesis, where dcc64 37.0's reading has got to, after its argument's own errors (Initialize((I)) E2197, then
    /// H2243; Initialize(Missing) E2003, then H2243), of a pointer or nil H2244, under {$HINTS ON}, as dcc64 hints them
    /// (TO-DO-PAS "Native Pascal: H2243 for Initialize(I) Named With Its Parentheses, as dcc64", its probes: an Integer, a
    /// record or a static array of no managed field or element, a short string, an object, a class reference, a method
    /// pointer, a file, Initialize(I, 2) too; nothing for a string, a Variant, an interface, a dynamic array, a reference to
    /// value, a record with the class operator Initialize, nor a generic body's value of its type parameter).
    /// </summary>
    void HintNoInitialize(SyntaxNode call, List<Argument> arguments)
    {
        if (arguments.Count == 0 || call is not InvocationExpressionSyntax { Arguments.CloseParen: { IsMissing: false } close }) return;
        Release(arguments);
        var info = arguments[0].Info;
        if (close.Settings.Option("HINTS") == "OFF" || info.IsType) return;
        // An untyped parameter's value needs neither, as dcc64 37.0 hints it (Finalize(X), Initialize(X, 1)).
        if (!info.IsError && !IsUntypedValue(info) && !NeedsNoInitialize(info.Type)) return;
        bool pointer = !info.IsError && info.Type is { } type && TypeRelations.Root(type).TypeKind is TypeKind.Pointer or TypeKind.Nil;
        Reading(After(close), () => Report(close, pointer ? BindingErrors.PointerNeedsNoInitialize : BindingErrors.NeedsNoInitialize));
    }

    /// <summary>
    /// Whether a value's type needs no Initialize nor Finalize, whose call dcc64 37.0 drops (HintNoInitialize; the data
    /// flow's ValueFlow.NoUse): a known type that is not finalized (NeedsFinalization), an open array's of such elements;
    /// not a type parameter's.
    /// </summary>
    internal static bool NeedsNoInitialize(TypeSymbol? type)
    {
        if (type is null || type.TypeKind is TypeKind.TypeParameter or TypeKind.Error) return false;
        var root = TypeRelations.Root(type);
        if (root.TypeKind is TypeKind.TypeParameter or TypeKind.Error) return false;
        return root.TypeKind == TypeKind.OpenArray ? root.ElementType is { } element && NeedsNoInitialize(element) : !NeedsFinalization(root);
    }

    /// <summary>
    /// A System routine's arguments up to an index, their own diagnostics reported (each once, Release), before that argument's
    /// check; the E2035 of a semicolon taken as a comma before one of them first (ReportSeparatorsThrough).
    /// </summary>
    void ReleaseThrough(List<Argument> arguments, int index)
    {
        for (int i = 0; i <= index && i < arguments.Count; i++)
        {
            ReportSeparatorsThrough(i);
            Release(arguments[i]);
        }
    }

    /// <summary>The calls and names given as arguments to an open array parameter of each routine a call may choose (MarkOpenArrayArguments), where Slice is taken (BindSlice, SliceNamed).</summary>
    readonly HashSet<ExpressionSyntax> openArrayArguments = [];

    /// <summary>
    /// A call's arguments that are calls or names, given to an open array parameter (an array of const's too) by every
    /// routine of the call that has a parameter there, recorded before they are bound (openArrayArguments).
    /// </summary>
    void MarkOpenArrayArguments(InvocationExpressionSyntax invocation, IReadOnlyList<RoutineSymbol> routines)
    {
        var listed = invocation.Arguments.Arguments;
        for (int i = 0; i < listed.Count; i++)
        {
            var given = listed[i].Expression;
            if (given is not (InvocationExpressionSyntax or IdentifierNameSyntax)) continue;
            bool open = false;
            foreach (var routine in routines)
            {
                if (i >= routine.Parameters.Count) continue;
                open = routine.Parameters[i].Type is { } type && TypeRelations.Root(type).TypeKind is TypeKind.OpenArray or TypeKind.ArrayOfConst;
                if (!open) break;
            }
            if (open) openArrayArguments.Add(given);
        }
    }

    /// <summary>
    /// Slice(A, Count), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2193 for Slice()", its probes; the corpus's
    /// SliceErrors): only named bare as an argument given to an open array parameter (MarkOpenArrayArguments), anywhere else
    /// E2193 at its name, its arguments not read (Slice(Missing, 2) E2193 alone; Slice(), I := Slice(A, 2), WriteLn(Slice(A,
    /// 2)), a static array's parameter, System.Slice(A, 2) too). There, Slice() is E2029 "Expression expected but ')'
    /// found", Slice(A) E2035, A of no static array nor open array E2016 (a dynamic array's too), Count of a value an Int64
    /// does not take E2010 'Int64' and its type; the call is of A's type, which the parameter takes as it takes A (E2010
    /// 'array of Integer' and 'array[1..3] of Byte'), a var one where A is written (IsWritable). A third argument is E2029
    /// "')' expected but ',' found" at the comma before it, after which dcc64 reads on as after until (ForceError), as after
    /// Include's, beside the E2193 too, which the flood control leaves out within 10 columns of it. The lowering passes A's
    /// elements with High Count - 1 (Lowerer.OpenArrays.cs).
    /// </summary>
    ExpressionInfo BindSlice(SyntaxNode call, ExpressionSyntax callee, List<Argument> arguments)
    {
        var name = callee.LastToken()!;
        var invocation = call as InvocationExpressionSyntax;
        bool given = invocation is { Expression: IdentifierNameSyntax } && openArrayArguments.Contains(invocation);
        if (!given)
        {
            foreach (var argument in arguments) argument.Held?.Clear();
            // Where dcc64 37.0's reading has got to, the token after the name (TO-DO-PAS "Native Pascal: Length of an Argument
            // in Error and Its Refused Call Elsewhere, as dcc64", its probes: I := Length(Slice(A, 2)) its E2010 left out
            // within 10 columns of it, I := Length(Slice(          A, 2)) not).
            Reading(After(name), () => Report(name, BindingErrors.SliceOutsideOpenArray));
        }
        if (arguments.Count > 2 && invocation is { Arguments.Arguments: { SeparatorCount: > 1 } listed })
        {
            var comma = listed.GetSeparator(1);
            if (!compilation.ForceError(comma, "')'")) Report(comma, (s, t) => AsterErrors.Expected(s, t, "')'", "','"));
            return Failed;
        }
        if (!given) return Failed;
        if (arguments.Count == 0)
        {
            if (invocation is { Arguments.CloseParen: { IsMissing: false } close }) Report(close, (s, t) => AsterErrors.Expected(s, t, "Expression", "')'"));
            else ReportCall(name, BindingErrors.NotEnoughParameters);
            return Failed;
        }
        ReleaseThrough(arguments, 0);
        bool failed = arguments[0].Info.IsError;
        if (!failed && KnownType(arguments) is { } array && TypeRelations.Root(array).TypeKind is not (TypeKind.Array or TypeKind.OpenArray or TypeKind.ArrayOfConst))
        {
            ReportArgument(arguments[0].Syntax, BindingErrors.ArrayTypeRequired);
            failed = true;
        }
        if (arguments.Count == 1)
        {
            if (!failed) ReportCall(name, BindingErrors.NotEnoughParameters);
            return Failed;
        }
        ReleaseThrough(arguments, 1);
        int reportedBefore = reportedCount;
        CheckValueFor(Types.Int64, arguments[1].Info, arguments[1].Syntax);
        return failed || arguments[1].Info.IsError || reportedCount != reportedBefore ? Failed : ExpressionInfo.OfValue(arguments[0].Info.Type);
    }

    /// <summary>
    /// Slice named without parentheses as a value, as dcc64 37.0 takes it (BindSlice): given to an open array parameter, its
    /// parser wants a '(' at the token after it (Take(Slice): E2029 "'(' expected but ')' found"); anywhere else E2193 at
    /// it (I := Slice). As a statement it is BindSlice's.
    /// </summary>
    ExpressionInfo SliceNamed(IdentifierNameSyntax identifier)
    {
        if (!openArrayArguments.Contains(identifier)) Report(identifier, BindingErrors.SliceOutsideOpenArray);
        else if (TokensAfter(identifier, 1) is [var found]) Report(found, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(found)));
        return Failed;
    }

    /// <summary>
    /// A procedure's call or a routine's name where a System routine takes a value (CallsArgument; Binder.ProcedureValueOf), as
    /// dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2010 for a Procedure's Call Used as a Value"): E2054 written, E2250
    /// given to Pos, UpCase and the real functions, which dcc64's System declares overloaded, E2008 to the others, High and
    /// Low among them, which take a function's procedural value as it is (TO-DO-PAS "Native Pascal: A Procedure's Call in
    /// Assigned, High, with, raise, a Typecast and Exit"), E2035 for a call without its arguments; Exit's value is its
    /// function's result's (CheckValueFor). ParamStr's E2010 to its Integer is an ordinary function's. True where one was
    /// reported. An untyped parameter's value (Binder.IsUntypedValue) so too, but where Write, WriteLn and Str take it to
    /// report their own errors (CheckIntrinsicArguments), and given to the others' arguments (UntypedArgument).
    /// </summary>
    bool ProcedureArgument(Intrinsic intrinsic, List<Argument> arguments, SyntaxToken name)
    {
        for (int i = 0; i < arguments.Count; i++)
        {
            if (intrinsic == Intrinsic.Exit || !(CallsArgument(intrinsic, i) || intrinsic is Intrinsic.High or Intrinsic.Low) || arguments[i].Elements is not null) continue;
            if (intrinsic is Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Str && IsUntypedValue(arguments[i].Info)) continue;
            var procedure = ProcedureValueOf(arguments[i].Syntax, arguments[i].Info);
            if (procedure == ProcedureValue.None) continue;
            ReleaseThrough(arguments, i);
            var at = arguments[i].Syntax;
            bool untyped = IsUntypedValue(arguments[i].Info);
            if (procedure == ProcedureValue.NotEnough) ReportArgument(at, NotEnoughError(at, arguments[i].Info));
            else if (intrinsic is Intrinsic.Write or Intrinsic.WriteLn) ReportArgument(at, BindingErrors.IllegalWriteType);
            else if (intrinsic is Intrinsic.Pos or Intrinsic.UpCase or Intrinsic.Sqrt or Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan
                or Intrinsic.Ln or Intrinsic.Exp or Intrinsic.Frac or Intrinsic.Int)
            {
                ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                // Pos of an untyped parameter's value: then checked against its first overload, as after its other E2250
                // (Pos(S, X): W1058, then E2008), as dcc64 37.0 reports it.
                if (intrinsic == Intrinsic.Pos && untyped) PosAgainstShortString(arguments, name);
            }
            // Concat(X, S) of an untyped parameter's value: E2010 naming 'string' once dcc64 37.0 has read the call, as it reports it.
            else if (intrinsic == Intrinsic.Concat && untyped) ReportCall(name, (s, t) => BindingErrors.IncompatibleTypes(s, t, "string", ProcedureValueName));
            else ReportArgument(at, BindingErrors.IncompatibleTypesPlain);
            return true;
        }
        return false;
    }

    /// <summary>
    /// An untyped parameter's value (Binder.IsUntypedValue) given to a System routine's argument that takes a value of a type,
    /// where ProcedureArgument does not check it, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: An Untyped Parameter's
    /// Other Uses Refused by the Binder, as dcc64", its probes of each routine's arguments): E2008 at it (Inc(X), SetLength(X,
    /// 1), Insert('a', X, 1), Assigned(X), New(X), Reset(X), Include(S, X), GetMem(P, X), FillChar(B, X, 0)), E2250 for
    /// UniqueString's, which dcc64's System declares overloaded, E2010 'Int64' for Move's count. SizeOf, Addr, Move's two
    /// places, FillChar's, BlockRead's, BlockWrite's and SetTextBuf's buffers take it; Initialize's and Finalize's first
    /// argument is their H2243 (HintNoInitialize); Read, ReadLn, Write, WriteLn, Str, Val, Exit and the routines of a type's
    /// name check it themselves (CheckIntrinsicArguments). Include's or Exclude's set so is no set, after which dcc64 reads
    /// none of the routine (IncludeOfNoSet). True where one was reported.
    /// </summary>
    bool UntypedArgument(Intrinsic intrinsic, SyntaxNode call, List<Argument> arguments, SyntaxToken name)
    {
        if (intrinsic is Intrinsic.SizeOf or Intrinsic.Addr or Intrinsic.Read or Intrinsic.ReadLn or Intrinsic.Write or Intrinsic.WriteLn
            or Intrinsic.Str or Intrinsic.Val or Intrinsic.Exit or Intrinsic.TypeInfo or Intrinsic.TypeOf or Intrinsic.Default
            or Intrinsic.GetTypeKind or Intrinsic.IsManagedType or Intrinsic.HasWeakRef)
            return false;
        for (int i = 0; i < arguments.Count; i++)
        {
            // One in parentheses too, which is no variable (Inc((X)) E2008, not E2064).
            if (!IsUntypedValueIn(arguments[i].Syntax, arguments[i].Info) || CallsArgument(intrinsic, i) || intrinsic is Intrinsic.High or Intrinsic.Low) continue;
            bool taken = intrinsic switch
            {
                Intrinsic.Move => i < 2,
                Intrinsic.FillChar or Intrinsic.Initialize or Intrinsic.Finalize => i == 0,
                Intrinsic.BlockRead or Intrinsic.BlockWrite or Intrinsic.SetTextBuf => i == 1,
                _ => false,
            };
            if (taken) continue;
            ReleaseThrough(arguments, i);
            var at = arguments[i].Syntax;
            if (intrinsic == Intrinsic.UniqueString) ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
            else if (intrinsic == Intrinsic.Move) ReportArgument(at, (s, t) => BindingErrors.IncompatibleTypes(s, t, "Int64", ProcedureValueName));
            else ReportArgument(at, BindingErrors.IncompatibleTypesPlain);
            if (intrinsic is Intrinsic.Include or Intrinsic.Exclude && i == 0) IncludeOfNoSet(call);
            return true;
        }
        return false;
    }

    /// <summary>
    /// The first argument's type where it is known and is a value's (or a type's, for SizeOf, High, Low, Default and
    /// TypeInfo); a type made of a type parameter is (array of T), the type parameter itself is not.
    /// </summary>
    static TypeSymbol? KnownType(List<Argument> arguments, int index = 0) =>
        index < arguments.Count && !IsUnknownType(arguments[index].Info.Type) ? arguments[index].Info.Type : null;

    /// <summary>
    /// Whether Read and ReadLn of a text file or of none read no variable of an argument's type (E2055): one that is no
    /// integer, real, character or string type, nor an array of characters from 0 or an open one, as dcc64 37.0 reads them
    /// (TO-DO-PAS "Native Pascal: E2055 for Read and ReadLn of a Pointer or a Record, as dcc64", its probes); a type
    /// parameter's value is left as it is.
    /// </summary>
    static bool UnreadType(List<Argument> arguments, int index)
    {
        if (arguments[index].Info.IsType || KnownType(arguments, index) is not { } read) return false;
        var kind = TypeRelations.Root(read);
        if (kind.TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Char or TypeKind.String or TypeKind.TypeParameter or TypeKind.Error) return false;
        return (TypeRelations.ZeroBasedCharElement(kind) ?? TypeRelations.OpenCharElement(kind)) is null;
    }

    /// <summary>Whether Str's value is one it makes no text of: an untyped parameter's (IsUntypedParameterValue) or a type parameter's.</summary>
    static bool StrOfNoValue(Argument value) =>
        IsUntypedParameterValue(value) || value.Info is { IsType: false, IsError: false, Type.TypeKind: TypeKind.TypeParameter };

    /// <summary>
    /// Str(X:5:2, S) of a value it makes no text of (StrOfNoValue), after the value's E2008, as dcc64 37.0 reads on (TO-DO-PAS
    /// "Native Pascal: What dcc64 Reports After a Str of an Untyped Parameter Spread Over Lines", its probes, each token on a
    /// line of its own): the precision an argument too many, E2034 at its colon; E2008 at the comma before the string
    /// variable and at the variable; E2014 naming the variable's type at the token after it (the closing parenthesis, a third
    /// argument's comma). Each where it is, so that the flood control leaves out those within 10 columns of the one reported
    /// before them on a line (Str(X:5:2, S) the value's E2008 alone, Str(X:5:2, LongStringVariableName) its E2014 too).
    /// </summary>
    void StrPrecisionText(SyntaxNode call, ArgumentSyntax precise, Argument text)
    {
        if (precise.PrecisionColon is { IsMissing: false } colon) Reading(At(colon), () => Report(colon, BindingErrors.TooManyParameters));
        if (call is InvocationExpressionSyntax { Arguments.Arguments: { SeparatorCount: > 0 } listed } && listed.GetSeparator(0) is { IsMissing: false } comma)
            Reading(At(comma), () => Report(comma, BindingErrors.IncompatibleTypesPlain));
        if (text.Syntax.FirstToken() is { } first) Reading(At(first), () => Report(text.Syntax, BindingErrors.IncompatibleTypesPlain));
        if (text.Info.IsError || text.Info.IsType || text.Info.Type is null || TokensAfter(text.Syntax, 1) is not [var after]) return;
        var name = ValueTypeName(text.Syntax, text.Info, statement: true);
        Reading(At(after), () => Report(after, (s, t) => BindingErrors.StatementExpected(s, t, name)));
    }

    /// <summary>
    /// Str of a value it makes no text of (StrOfNoValue) without a string variable (Str(X), Str(X:5), Str(X:5:2)), after the
    /// value's E2008, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: What dcc64 Reports After a Str of an Untyped
    /// Parameter Spread Over Lines", its probes): its E2035, but with a precision E2034 at the precision's colon and E2008 at
    /// the closing parenthesis; then E2008 at the token after the call, the routine read on. Each where it is, as the flood
    /// control takes them (StrPrecisionText).
    /// </summary>
    void StrNoText(SyntaxNode call, Argument value, SyntaxToken name, int missing)
    {
        if (value.Syntax.Parent is ArgumentSyntax { Precision: not null, PrecisionColon: { IsMissing: false } colon })
        {
            Reading(At(colon), () => Report(colon, BindingErrors.TooManyParameters));
            if (CallClose(name) is { IsMissing: false } close) Reading(At(close), () => Report(close, BindingErrors.IncompatibleTypesPlain));
        }
        else ReportNotEnough(Intrinsic.Str, name, missing);
        if (call is InvocationExpressionSyntax { Arguments.CloseParen.IsMissing: false } && TokensAfter(call, 1) is [var after])
            Reading(At(after), () => Report(after, BindingErrors.IncompatibleTypesPlain));
    }

    /// <summary>Whether an argument is an untyped parameter's value (X of procedure P(var X)), in its routine or one nested in it; not a typecast of it nor its address.</summary>
    static bool IsUntypedParameterValue(Argument argument) =>
        argument.Info is { IsType: false, IsError: false, Type: null, Symbol: ParameterSymbol { Type: null } };

    /// <summary>
    /// An untyped parameter's value read from or written to a typed file (Read(FI, X), Write(FI, X)): E2010 naming the file's
    /// element type and 'procedure, untyped pointer or untyped parameter', at the token after it, as dcc64 37.0 reports it
    /// (TO-DO-PAS "Native Pascal: E2055 and E2008 for ReadLn and Str of an Untyped Parameter, as dcc64", its probes).
    /// </summary>
    void UntypedElement(TypeSymbol element, ExpressionSyntax argument)
    {
        var name = TypeRelations.MessageName(element);
        ReportArgument(argument, (s, t) => BindingErrors.IncompatibleTypes(s, t, name, "procedure, untyped pointer or untyped parameter"));
    }

    /// <summary>
    /// Of Insert's bracketed list with an element that is itself a list or a join of lists (Insert([[3], [4, 4]], N, 0)), given
    /// to a dynamic array of dynamic arrays: the destination's type, which BindArguments binds such an element to the element
    /// array of, unchecked (InsertedList checks it), the destination bound with its diagnostics held, as it is bound again in
    /// its place; null for another call.
    /// </summary>
    Func<int, TypeSymbol?>? InsertListInto(InvocationExpressionSyntax invocation, Scope scope)
    {
        var given = invocation.Arguments.Arguments;
        if (given.Count < 2 || given[0].Expression is not SetConstructorSyntax list || HasRange(list) || !list.Elements.Any(IsListJoin)) return null;
        ExpressionInfo? destination = null;
        Holding(() => destination = BindExpression(given[1].Expression, scope));
        if (destination?.Type is not { } type || TypeRelations.Root(type) is not { TypeKind: TypeKind.DynamicArray, ElementType: { } element }
            || TypeRelations.Root(element).TypeKind != TypeKind.DynamicArray) return null;
        return index => index == 0 ? type : null;
    }

    /// <summary>
    /// Insert's bracketed list given to a dynamic array, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Insert of One Array
    /// Into an Array of Arrays", its probes): one with a range a set, E2010 'Set' (Insert([1..2], A, 0)); of values the
    /// element type takes, an element that is a list the element array's elements, an array of them (Insert([Row, [3]], N, 0),
    /// Insert([], N, 0)); else, of an array of dynamic arrays, of values the element array's element type takes, one element
    /// (Insert([5, 6], N, 0), Insert([[4], [5]], C, 0) of an array of arrays of arrays), marked for the lowering; else E2010
    /// 'Literal list' (Insert([5, Row], N, 0), Insert([[1..2]], N, 0)). Each at the destination, as dcc64's.
    /// </summary>
    void InsertedList(List<Argument> arguments, SetConstructorSyntax list, TypeSymbol destination, TypeSymbol element)
    {
        string to = TypeRelations.MessageName(destination);
        if (HasRange(list)) ReportArgument(arguments[1].Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, "Set", to));
        else if (ListFits(list, element))
        {
            CheckListElementRanges(arguments[0], element);
            // An element that is a list, bound as the element array's elements (BindArguments' listInto): checked as given to
            // that array, its constants' W1012 among them (Insert([[300]], NB, 0) of an array of arrays of Byte), as dcc64's.
            foreach (var item in list.Elements)
                if (nestedLists.TryGetValue(item, out var nested)) CheckValueFor(nested.Array, nested.Info, item);
        }
        else if (TypeRelations.Root(element) is { TypeKind: TypeKind.DynamicArray, ElementType: { } inner } && ListFits(list, inner))
        {
            compilation.MarkInsertedElement(arguments[0].Syntax);
            CheckListElementRanges(arguments[0], inner);
        }
        else ReportArgument(arguments[1].Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, "Literal list", to));
    }

    /// <summary>
    /// Whether a bracketed list without a range has only elements a type takes (InsertedList): a value converting to it, an
    /// element that is a list or a join of lists the elements of it as a dynamic array, in turn; an element of no known type
    /// (in error) taken.
    /// </summary>
    bool ListFits(SetConstructorSyntax list, TypeSymbol element) =>
        !HasRange(list) && list.Elements.All(item => IsListJoin(item)
            ? TypeRelations.Root(element) is { TypeKind: TypeKind.DynamicArray, ElementType: { } inner } && JoinedLists(item).All(joined => ListFits(joined, inner))
            : ElementTypeOf(item) is not { } itemType || IsOpenType(itemType) || Conversions.Classify(element, itemType).IsImplicit);

    /// <summary>
    /// The type dcc64 37.0 gives a System function's call whose argument is a name it reported undeclared, nothing more
    /// reported on it (TO-DO-PAS "Native Pascal: A Second Error Beside an Undeclared Name's Uses, as dcc64", its probes: E :=
    /// Abs(Foo), E := Succ(Foo), E := Hi(Foo) and S := High(Foo) E2010 'TE' or 'string' and 'Integer', E := Chr(Foo) 'TE'
    /// and 'Char', E := Odd(Foo) 'TE' and 'Boolean', E := Round(Foo) 'TE' and 'Int64', E := Sqrt(Foo) 'TE' and 'Double'):
    /// Abs, Ord, SizeOf, Hi, Lo, Low, High, Succ and Pred an Integer, Chr a Char, Odd a Boolean, Round and Trunc an Int64,
    /// the real functions a Double; null for the others, whose checks take the name as UndeclaredTaken gives it, or as in
    /// error (Sqr, Swap).
    /// </summary>
    TypeSymbol? UndeclaredArgumentResult(Intrinsic intrinsic) => intrinsic switch
    {
        Intrinsic.Abs or Intrinsic.Ord or Intrinsic.SizeOf or Intrinsic.Hi or Intrinsic.Lo or Intrinsic.Low or Intrinsic.High
            or Intrinsic.Succ or Intrinsic.Pred => Types.Integer,
        Intrinsic.Chr => Types.Char,
        Intrinsic.Odd => Types.Boolean,
        Intrinsic.Round or Intrinsic.Trunc => Types.Int64,
        Intrinsic.Int or Intrinsic.Frac or Intrinsic.Sqrt or Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan or Intrinsic.Ln
            or Intrinsic.Exp => SystemType("Double"),
        _ => null,
    };

    /// <summary>
    /// A System routine's arguments with each name reported undeclared (Undeclared), alone, called or in parentheses (Foo,
    /// Foo(1), (Foo)), taken as an Integer's value, which IsWritable takes as a variable where it is not in parentheses
    /// (ExpressionInfo.IsUndeclaredTaken), as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: System Routines' Errors After
    /// an Undeclared Name, as dcc64", its probes of each routine with the name in each argument's place, against an Integer
    /// variable's: Length(Foo), Copy(Foo, 1, 2), Delete(Foo, 1, 1), Eof(Foo), Reset(Foo), Assert(Foo), GetMem(Foo, 2) and
    /// Str(I, Foo) E2008, UpCase(Foo) and UniqueString(Foo) E2250, TypeInfo(Foo) E2133, Include(Foo, E) E2008 and the
    /// routine's statements skipped, Inc((Foo)) E2064; Copy(S, Foo, 2), Inc(Foo) and Val(S, Foo, Foo) nothing). Not where a
    /// constant must be, nor for the routines whose result of such a name UndeclaredArgumentResult gives, nor where dcc64
    /// takes the name as in error: Sqr's, Swap's and the atomic routines' argument (their call in error, nothing reported),
    /// Pos's (PosFits; its check against its first overload passing it over), Include's and Exclude's element (no E2010),
    /// Exit's value, Concat's one argument; Concat's errors at it are left out, its warnings not (StringConcatRefused). An index or a dereference
    /// of the name is in error to dcc64 (UndeclaredInError).
    /// </summary>
    List<Argument> UndeclaredTaken(Intrinsic intrinsic, List<Argument> arguments)
    {
        if (constantWanted != 0 || UndeclaredArgumentResult(intrinsic) is not null
            || intrinsic is Intrinsic.Sqr or Intrinsic.Swap or Intrinsic.AtomicIncrement or Intrinsic.AtomicDecrement or Intrinsic.AtomicExchange
                or Intrinsic.AtomicCmpExchange or Intrinsic.Pos or Intrinsic.Exit
            || intrinsic == Intrinsic.Concat && arguments.Count == 1 || !arguments.Exists(TakenAsInteger))
            return arguments;
        var taken = new List<Argument>(arguments.Count);
        for (int i = 0; i < arguments.Count; i++)
            taken.Add(TakenAsInteger(arguments[i]) && !(intrinsic is Intrinsic.Include or Intrinsic.Exclude && i > 0)
                ? arguments[i] with { Info = ExpressionInfo.OfValue(Types.Integer) with { IsUndeclaredTaken = true } } : arguments[i]);
        return taken;
    }

    /// <summary>
    /// Whether an argument is a name reported undeclared, its call, not before either (Binder.Bodies.cs' BoundUnary), or one
    /// of them in parentheses, which UndeclaredTaken takes as an Integer (Length(not Foo) E2008).
    /// </summary>
    static bool TakenAsInteger(Argument argument) =>
        argument.Info.Type == undeclaredType && argument.Elements is null
        && WithoutParentheses(argument.Syntax) is IdentifierNameSyntax or InvocationExpressionSyntax or UnaryExpressionSyntax;

    /// <summary>
    /// TypeInfo's E2133 for no type's name, TypeOf's E2019 for no object type's value or name: at the argument, as an
    /// argument's error (ReportArgument), but dcc64 37.0's reading after the call where that is on the argument's line, so
    /// that an error on the call's pointer after it is left out within 10 columns, counted (TO-DO-PAS "Native Pascal: System
    /// Routines' Errors After an Undeclared Name, as dcc64", its probes: E := TypeInfo(J), WriteLn(TypeInfo(J)), if
    /// TypeInfo(J) then, TypeInfo(J); and I := 1 + TypeInfo(J) the error alone, two errors toward the limit, E2226 on the
    /// 51st of 60 such lines; of Foo, a name reported undeclared, so).
    /// </summary>
    void TypeInfoRefused(SyntaxNode call, SyntaxNode argument, Func<SourceText, TextSpan, AsterDiagnostic> make)
    {
        var after = After(call);
        if (ArgumentEnd(argument) is null && TakenSeparator(TokenAfter(argument)) is null && argument.FirstToken() is { } first
            && after.Source.GetLinePosition(after.Position).Line == LineOf(first))
            Reading(after, () => Report(argument, make));
        else ReportArgument(argument, make);
    }

    /// <summary>The type of Length's call whose argument it refuses, which dcc64 37.0 names 'Length' (LengthRefused).</summary>
    static readonly TypeSymbol lengthRefusedType = new("Length", TypeKind.Error, null);

    /// <summary>
    /// Whether Length's call, its parenthesis read, is of an argument it refuses (E2008, LengthTakes) or of a name reported
    /// undeclared's index or dereference: dcc64 37.0 types the call 'Length' then (lengthRefusedType), a type nothing takes,
    /// of which it reports nothing more but where it is assigned, an index or a for loop's bound, E2010 naming it
    /// (Binder.Calls.cs' CheckValueFor), given to a routine's parameter (Binder.Calls.cs' LengthRefusedArgument), as a
    /// statement, E2014 naming it (CheckStatementExpression), beside an operator E2008, E2010 or E2015
    /// (Binder.Operators.cs' LengthRefusedOperand), after - or not E2015 (Binder.Bodies.cs' BoundUnary), given to an integer
    /// argument E2008 (CheckIntrinsicArguments), to a System function of an ordinal or a number (LengthRefusedBy) and to Pos
    /// (PosFits) (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as dcc64", its
    /// probes: I := Length(Foo), I := Length(J), I := Length(Foo[1]), D := Length(J) E2010 'Double' and 'Length', Length(J);
    /// E2014; I := Length(J) + 1 and if Length(J) = 0 then E2008 within 10 columns, left out), of a dereference in error and of
    /// such a call too (I := Length(Foo^) E2017, I := Length(Length(Foo)) E2008, then E2010 'Integer' and 'Length'), and of
    /// any other argument in error (I := Length(J[1]) after its E2016, Length(I + 'a') after its E2008, Length(Slice(A, 2))
    /// after its E2193; TO-DO-PAS "Native Pascal: Length of an Argument in Error and Its Refused Call Elsewhere, as dcc64",
    /// its probes).
    /// </summary>
    bool LengthRefused(SyntaxNode call, List<Argument> arguments) =>
        arguments.Count == 1 && call is InvocationExpressionSyntax { Arguments.CloseParen.IsMissing: false } && !arguments[0].Info.IsType
        && arguments[0].Elements is null
        && (arguments[0].Info.Type == undeclaredType || arguments[0].Info.Type == lengthRefusedType || arguments[0].Info.IsError
            || KnownType(arguments) is { } given && !LengthTakes(TypeRelations.Root(given)));

    /// <summary>
    /// How a System function of an ordinal or a number refuses Length's call of an argument it refuses (LengthRefused), as
    /// dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: Length of an Argument in Error and Its Refused Call Elsewhere, as
    /// dcc64", its probes of each with its call assigned to a Boolean): E2250 of the real functions and UpCase
    /// (<c>Overloads</c>), E2008 of the others, already reported by CheckIntrinsicArguments for Chr and Odd and none for SizeOf
    /// (<c>Silent</c>); the call then of the type dcc64 gives it (<c>Result</c>): an Integer of Abs, Ord, Succ, Pred, Hi, Lo and
    /// SizeOf, an Int64 of Round and Trunc, a Char of Chr, a Boolean of Odd, a Pointer of Ptr, a Double of the real
    /// functions, an AnsiChar of UpCase, none of Low, High, Swap and Sqr. Null for the other routines.
    /// </summary>
    (bool Overloads, bool Silent, TypeSymbol? Result)? LengthRefusedBy(Intrinsic intrinsic) => intrinsic switch
    {
        Intrinsic.Low or Intrinsic.High or Intrinsic.Swap or Intrinsic.Sqr => (false, false, null),
        Intrinsic.Abs or Intrinsic.Ord or Intrinsic.Succ or Intrinsic.Pred or Intrinsic.Hi or Intrinsic.Lo or Intrinsic.Round
            or Intrinsic.Trunc => (false, false, UndeclaredArgumentResult(intrinsic)),
        Intrinsic.Ptr => (false, false, Types.Pointer),
        Intrinsic.Chr or Intrinsic.Odd or Intrinsic.SizeOf => (false, true, UndeclaredArgumentResult(intrinsic)),
        Intrinsic.UpCase => (true, false, Types.AnsiChar),
        _ when IsRealFunction(intrinsic) => (true, false, SystemType("Double")),
        _ => null,
    };

    /// <summary>Whether Length takes a value of a type: a string, a character, an array of any kind, a Variant or a PChar, else E2008.</summary>
    static bool LengthTakes(TypeSymbol root) =>
        root.TypeKind is TypeKind.String or TypeKind.Char or TypeKind.Array or TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.ArrayOfConst
            or TypeKind.Variant
        || root is { TypeKind: TypeKind.Pointer, ElementType.TypeKind: TypeKind.Char };

    /// <summary>
    /// A System function's call of a name reported undeclared that dcc64 37.0 takes as in error, its index or its dereference
    /// (Foo[1], Foo^), or of the name itself where UndeclaredTaken does not take it, as dcc64 types it (TO-DO-PAS "Native
    /// Pascal: System Routines' Errors After an Undeclared Name, as dcc64", its probes): Pos of any such argument an Integer,
    /// its E2250 reported (PosFits); UpCase's E2250 and an AnsiChar; Eof, Eoln, SeekEof and SeekEoln a Boolean, FilePos and
    /// FileSize their result, nothing reported (E := Eof(Foo[1]) E2010 'TE' and 'Boolean'); Assigned's a Boolean after its
    /// E2008, as of an Integer (E := Assigned(Foo[1]) E2008, its E2010 left out within 10 columns, counted); null for any
    /// other call.
    /// </summary>
    ExpressionInfo? UndeclaredInError(Intrinsic intrinsic, SyntaxNode call, List<Argument> given, SyntaxToken name)
    {
        if (call is not InvocationExpressionSyntax { Arguments.CloseParen.IsMissing: false } || !given.Exists(argument => argument.Info.Type == undeclaredType))
            return null;
        switch (intrinsic)
        {
            case Intrinsic.Pos:
                return ExpressionInfo.OfValue(Types.Integer);
            case Intrinsic.UpCase when given.Count == 1:
                ReleaseThrough(given, 0);
                ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                return ExpressionInfo.OfValue(Types.AnsiChar);
            case Intrinsic.Eof or Intrinsic.Eoln or Intrinsic.SeekEof or Intrinsic.SeekEoln or Intrinsic.FilePos or Intrinsic.FileSize when given.Count == 1:
                return ExpressionInfo.OfValue(IntrinsicResult(intrinsic, call, given, quiet: true));
            case Intrinsic.Assigned when given.Count == 1 && !TakenAsInteger(given[0]):
                return ExpressionInfo.OfValue(Types.Boolean);
            default:
                return null;
        }
    }

    /// <summary>A System function's result type from its arguments; null for a procedure and where an argument's type is not known.</summary>
    TypeSymbol? IntrinsicResult(Intrinsic intrinsic, SyntaxNode call, List<Argument> arguments, bool quiet)
    {
        var type = KnownType(arguments);
        var root = type is null ? null : TypeRelations.Root(type);
        switch (intrinsic)
        {
            case Intrinsic.Abs or Intrinsic.Sqr:
                if (root is null) return null;
                if (root.TypeKind == TypeKind.Integer) return IntegerIntrinsicResult(intrinsic, IntegerOperandOf(arguments[0].Syntax, arguments[0].Info, type!));
                // Of a record, the Integer or the Extended its class operator Implicit converts it to (RecordNumberType).
                if (root.TypeKind == TypeKind.Record) return RecordNumberType(intrinsic, type!) is { } converted ? (converted == Types.Integer ? converted : Types.Extended) : null;
                return root.TypeKind is TypeKind.Real or TypeKind.Variant ? (root.Name == "Currency" ? root : Types.Extended) : null;
            case Intrinsic.Succ or Intrinsic.Pred when root?.TypeKind == TypeKind.Integer:
                return IntegerIntrinsicResult(intrinsic, IntegerOperandOf(arguments[0].Syntax, arguments[0].Info, type!));
            case Intrinsic.Succ or Intrinsic.Pred or Intrinsic.Swap or Intrinsic.AtomicIncrement or Intrinsic.AtomicDecrement
                or Intrinsic.AtomicExchange or Intrinsic.AtomicCmpExchange or Intrinsic.Slice:
                return type;
            case Intrinsic.Chr: return Types.Char;
            case Intrinsic.UpCase: return root?.Size == 1 ? Types.AnsiChar : Types.Char;
            case Intrinsic.Ord: return OrdResult(type);
            case Intrinsic.Odd or Intrinsic.Assigned or Intrinsic.Eof or Intrinsic.Eoln or Intrinsic.IsManagedType or Intrinsic.HasWeakRef
                or Intrinsic.SeekEof or Intrinsic.SeekEoln:
                return Types.Boolean;
            case Intrinsic.Hi or Intrinsic.Lo: return SystemType("Byte");
            // Length and High of a dynamic array or an open array NativeInts, Length of a short string a Byte, as dcc64 37.0
            // types them (TO-DO-PAS "Native Pascal: A Dynamic Array's Length and High as NativeInt"); the lowering converts the
            // length it reads to the type.
            case Intrinsic.Length or Intrinsic.High when root?.TypeKind is TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.ArrayOfConst:
                return SystemType("NativeInt");
            case Intrinsic.Length when root is not null && TypeRelations.IsShortString(root):
                return SystemType("Byte");
            // SizeOf no constant gives an Int64, as dcc64 37.0 types it (Show(SizeOf(T)) its Int64 overload, a Variant of it
            // varInt64): of a type parameter or a type made of one, an open array, an array of const, an open string, a
            // TFunc<T>'s call; but an old-style object's value with a table, its object's own type's size, an Integer
            // (TO-DO-PAS "Native Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as dcc64", its probes).
            case Intrinsic.SizeOf:
                return root is { IsObject: true } && TypeLayout.TableOf(type!) is not null ? Types.Integer : Types.Int64;
            case Intrinsic.Length or Intrinsic.Pos: return Types.Integer;
            case Intrinsic.High or Intrinsic.Low:
                if (root is null) return null;
                if (root.TypeKind == TypeKind.Array && root.IndexTypes.Count > 0) return root.IndexTypes[0];
                return root.IsOrdinal ? type : Types.Integer;
            // Of a record its own class operator's result, whatever its type (RoundingOperator), as dcc64 37.0 types it.
            case Intrinsic.Round or Intrinsic.Trunc: return RoundingOperator(intrinsic, arguments) is { } rounding ? rounding.ReturnType : Types.Int64;
            // The real functions dcc64 37.0 calls give a Double, whatever their argument's type, as it types them: an overload of
            // Double is chosen for Sqrt(E), Double(Sqrt(D)); as a statement is their call (TO-DO-PAS "Native Pascal: Sqrt of a
            // Double as a Double"). Pi, which it makes inline, is an Extended for overloads, as a real literal is.
            case Intrinsic.Int or Intrinsic.Frac or Intrinsic.Sqrt or Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan or Intrinsic.Ln
                or Intrinsic.Exp:
                return SystemType("Double");
            case Intrinsic.Pi:
                return Types.Extended;
            case Intrinsic.Copy:
                if (root is null) return null;
                // Of a value Copy does not take (E2008, CopiedKind) nothing. Of an array of characters its characters' string,
                // an AnsiString of AnsiChars, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: Copy of an Array of Characters").
                if (!CopiedKind(root)) return null;
                if (TypeRelations.CharArrayElement(root) is { } element) return element.Size == 1 ? SystemType("AnsiString") : Types.String;
                // A string's its own type, a short string's too (Copy(S10) of a string[10] 'TS10'); an AnsiChar's and a
                // PAnsiChar's an AnsiString, a Char's, a PChar's and a Variant's a string, as dcc64 37.0 types them (TO-DO-PAS
                // "Native Pascal: Copy's Result Type of Other Arguments", its probes).
                if (root.TypeKind == TypeKind.String) return type;
                if ((root.TypeKind == TypeKind.Char ? root : TypeRelations.CharPointerElement(root)) is { } character)
                    return character.Size == 1 ? SystemType("AnsiString") : Types.String;
                return root.TypeKind == TypeKind.Variant ? Types.String : type;
            // Concat of one argument is the argument, of its type, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: Concat of
            // Strings Checked as dcc64's": I := Concat(5), S := Concat(I) E2010 'string' and 'Integer'; TO-DO-PAS "Native
            // Pascal: Byte String Joins Typed as dcc64 Types Them": Concat(AC) an AnsiChar, Concat(S5) a TS5, Concat(R) a
            // RawByteString), a string's constant a string; of strings, + of each argument after the one before's (ConcatJoined:
            // Concat(A, 'x') an AnsiString).
            case Intrinsic.Concat when arguments.Count == 1 && arguments[0].Elements is null && root is not null
                && !(TypeRelations.IsTextual(root) && arguments[0].Info.IsConstant):
                return ConcatArrayType(arguments, call) ?? type;
            case Intrinsic.Concat:
                return ConcatArrayType(arguments, call) ?? (concatJoins.TryGetValue(call, out var joinedText) ? joinedText : null) ?? JoinedConcatType(arguments) ?? Types.String;
            case Intrinsic.Ptr or Intrinsic.Addr or Intrinsic.TypeInfo or Intrinsic.TypeOf: return Types.Pointer;
            // FilePos and FileSize Integers, as dcc64 37.0 types them (E := FilePos(F) E2010 'TE' and 'Integer'), a size of
            // 2 GB or more cut to 32 bits (Lowerer.Files.cs' LowerFilePosition; TO-DO-PAS "Native Pascal: FilePos's and
            // FileSize's Type and Reset's Extra Arguments, as dcc64", its probes: FileSize of a 3 GB file -1073741824).
            case Intrinsic.FilePos or Intrinsic.FileSize: return Types.Integer;
            case Intrinsic.GetTypeKind: return SystemType("TTypeKind");
            case Intrinsic.Default: return arguments.Count == 1 && arguments[0].Info.IsType ? arguments[0].Info.Type : null;
            default: return null;
        }
    }

    /// <summary>
    /// The dynamic array type Concat joins its arguments into, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: Concat of
    /// Dynamic Arrays"): the first argument's where it is a dynamic array, or, where it is a bracketed list, the first later
    /// argument's that is one (Concat([7], A)); of bracketed lists alone, the dynamic array's the call is given to
    /// (listConcats: A := Concat([1], [2]); TO-DO-PAS "Native Pascal: Concat of Bracketed Lists Alone Given to a Dynamic
    /// Array"); null where Concat joins strings, or bracketed lists alone given to no dynamic array.
    /// </summary>
    TypeSymbol? ConcatArrayType(List<Argument> arguments, SyntaxNode call)
    {
        foreach (var argument in arguments)
        {
            if (argument.Elements is not null) continue;
            var type = argument.Info.Type;
            return !IsUnknownType(type) && TypeRelations.Root(type!).TypeKind == TypeKind.DynamicArray ? type : null;
        }
        return arguments.Count > 0 && call is InvocationExpressionSyntax given && listConcats.TryGetValue(given, out var wanted) ? wanted : null;
    }

    /// <summary>
    /// The type Concat of two or more arguments that are no strings joins them into, + joining them one after another
    /// (JoinedStringType), as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: Concat of a PChar or a Variant With an Integer
    /// Lowered", its probes): a Variant where one is beside any value (Concat(V, 5), Concat(S, V), Concat(PC, 2, 'x', V)), a
    /// character pointer moved on by integers (Concat(PC, 2), Concat(2, PC)), an array of characters from 0 too (Concat(A0,
    /// 2) a PChar), and any type where a Variant is among them (Concat(PC, V) an AnsiString; TO-DO-PAS "Native Pascal: Concat
    /// of Character Pointers and Character Arrays Checked and Lowered as dcc64"), that AnsiString joined on with AnsiChars
    /// as bytes (Concat(V, PA, PA) an AnsiString; TypeRelations.JoinsAnsiBytes); null where the join is a string or
    /// another type, an argument is a bracketed list or of a type not known, or + refuses two of them (StringConcatRefused).
    /// ConcatJoined types a Concat of strings, characters, character pointers, arrays of characters, Variants and integers
    /// before it; this one types the others (Concat(V, 1.5), Concat(V, True)).
    /// </summary>
    TypeSymbol? JoinedConcatType(List<Argument> arguments)
    {
        if (arguments.Count < 2) return null;
        static bool IsVariant(TypeSymbol type) => TypeRelations.Root(type).TypeKind == TypeKind.Variant;
        TypeSymbol? joined = null;
        bool variant = false;
        foreach (var argument in arguments)
        {
            if (argument.Elements is not null || argument.Info.IsType || IsUnknownType(argument.Info.Type)) return null;
            var given = argument.Info.Type!;
            if (joined is null)
            {
                joined = given;
                variant = IsVariant(given);
                continue;
            }
            // A join beside a Variant or of a pointer is of its type, another a string, as Lowerer.JoinedConcat joins it.
            bool beside = IsVariant(joined) || IsVariant(given);
            variant |= beside;
            var next = JoinedStringType(joined, given);
            if (next is null) return null;
            // After a Variant's AnsiString, an AnsiChar, a PAnsiChar, an array of AnsiChar, a short string or an AnsiString
            // joined on as bytes, an AnsiString (Concat(V, PA, PA)), as dcc64 37.0 joins them (TypeRelations.JoinsAnsiBytes).
            if (!beside && variant && TypeRelations.JoinsAnsiBytes(joined, given)) continue;
            joined = beside || TypeRelations.Root(next).TypeKind == TypeKind.Pointer ? next : Types.String;
        }
        return variant || TypeRelations.Root(joined!).TypeKind == TypeKind.Pointer ? joined : null;
    }

    /// <summary>The calls given to a dynamic array (BindGiven), with its type, of which Concat of bracketed lists alone is of that type (ConcatArrayType).</summary>
    readonly Dictionary<InvocationExpressionSyntax, TypeSymbol> listConcats = [];

    /// <summary>
    /// A value given to a type (an assignment's, an inline variable's, an argument's), bound: a call given to a dynamic array
    /// is recorded (listConcats), so that Concat of bracketed lists alone there is of that array's type, as dcc64 37.0 types
    /// it (ConcatArrayType).
    /// </summary>
    ExpressionInfo BindGiven(ExpressionSyntax value, TypeSymbol? type, Scope scope)
    {
        if (value is InvocationExpressionSyntax call && type is not null && TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray) listConcats[call] = type;
        return BindExpression(value, scope);
    }

    /// <summary>
    /// Length, High or Low of a bracketed list without a range or of a join of such lists without parentheses ([1, 2] + [3]):
    /// a constant Int64 of the lists' elements' count, High's one less and Low's 0, ranked among overloads by its value
    /// (PascalCompilation.IsUntypedInteger), each element bound (CountedElement) but neither checked nor computed, as dcc64
    /// 37.0 folds it (TO-DO-PAS "Native Pascal: Length of a Bracketed List or a List Join"): Length([1, 'a']) 2, Length([1] +
    /// [2, 3]) 3, High([]) -1. High or Low of a join is E2029 at its first operator, where dcc64's reading stops; Length of a
    /// join with - or * E2015 (ListSetOperationRefused). Null for another argument, a list in parentheses or with a range in
    /// any of its lists among them, which are sets (E2008, BindIntrinsicCall).
    /// </summary>
    ExpressionInfo? ListCount(Intrinsic intrinsic, ExpressionSyntax argument, Scope scope)
    {
        if (argument is InvocationExpressionSyntax concat) return ConcatCount(intrinsic, concat, scope);
        if (!IsListJoin(argument)) return null;
        var lists = JoinedLists(argument);
        if (lists.Exists(HasRange)) return null;
        long count = 0;
        foreach (var list in lists)
            foreach (var element in list.Elements)
            {
                CountedElement(element, scope);
                count++;
            }
        if (argument is BinaryExpressionSyntax join)
        {
            if (intrinsic != Intrinsic.Length)
            {
                var first = join;
                while (first.Left is BinaryExpressionSyntax left) first = left;
                Report(first.OperatorToken, (s, t) => AsterErrors.Expected(s, t, "')'", "'" + first.OperatorToken.Text + "'"));
                return Failed;
            }
            if (ListSetOperationRefused(join)) return Failed;
        }
        return ExpressionInfo.Constant(intrinsic == Intrinsic.Length ? count : intrinsic == Intrinsic.High ? count - 1 : 0L, Types.Int64);
    }

    /// <summary>
    /// Length, High or Low of Concat of bracketed lists alone, joins of lists among them: a constant Int64 of all the lists'
    /// elements' count, as ListCount gives a list's, as dcc64 37.0 folds it (TO-DO-PAS "Native Pascal: Concat of Bracketed
    /// Lists Given to Other Than a Dynamic Array as a Set": Length(Concat([1], [2, 3], [1])) 4, High(Concat([1] + [2], [3])) 2);
    /// a join with - or * among them E2015 (ListSetOperationRefused). Null for another call, and where a list has a range,
    /// which makes Concat the set it is elsewhere (ListConcatSet: E2008).
    /// </summary>
    ExpressionInfo? ConcatCount(Intrinsic intrinsic, InvocationExpressionSyntax concat, Scope scope)
    {
        var arguments = concat.Arguments.Arguments;
        if (arguments.Count == 0) return null;
        foreach (var argument in arguments)
            if (argument.Width is not null || !IsListJoin(argument.Expression) || JoinedLists(argument.Expression).Exists(HasRange)) return null;
        // The callee bound without its diagnostics, which the call reports where it is no Concat.
        ExpressionInfo? callee = null;
        Holding(() => callee = BindExpression(concat.Expression, scope));
        if (callee is not { IsType: false, Symbol: RoutineSymbol { Intrinsic: Intrinsic.Concat } }) return null;
        long count = 0;
        foreach (var argument in arguments)
            foreach (var list in JoinedLists(argument.Expression))
                foreach (var element in list.Elements)
                {
                    CountedElement(element, scope);
                    count++;
                }
        foreach (var argument in arguments)
            if (argument.Expression is BinaryExpressionSyntax join && ListSetOperationRefused(join)) return Failed;
        return ExpressionInfo.Constant(intrinsic == Intrinsic.Length ? count : intrinsic == Intrinsic.High ? count - 1 : 0L, Types.Int64);
    }

    /// <summary>
    /// Concat of bracketed lists alone, joins of lists among them, given to no dynamic array (listConcats): a set, the lists'
    /// union, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Concat of Bracketed Lists Given to Other Than a Dynamic Array
    /// as a Set", its probes): BS := Concat([1], [2]) [1, 2], 1 in Concat([1], [2]); S := Concat([1], [2]) E2010 'string' and
    /// 'Set', TakeOpen(Concat([1], [2])) E2192, as of ([1] + [2]). Each list is bound as a set; a join with - or * among them
    /// is E2015 (ListSetOperationRefused), a list with a range E2008 at the first argument, lists of incompatible elements
    /// E2010 naming them as lists name them (Concat(['a'], [1]) 'AnsiChar' and 'Integer'). The union is a constant where each
    /// list is one, of the first typed one's type, as + gives two (FoldBinary); else of the first typed list's type, or of
    /// none, as a list of values that are no constants is (SetOf). Null where an argument is no bracketed list nor a join of
    /// them, or none is given.
    /// </summary>
    ExpressionInfo? ListConcatSet(InvocationExpressionSyntax call, Scope scope)
    {
        var arguments = call.Arguments.Arguments;
        if (arguments.Count == 0) return null;
        foreach (var argument in arguments)
            if (argument.Width is not null || !IsListJoin(argument.Expression)) return null;
        var sets = new List<ExpressionInfo>();
        foreach (var argument in arguments) sets.Add(BindExpression(argument.Expression, scope));
        if (sets.Exists(set => set.IsError)) return Failed;
        foreach (var argument in arguments)
            if (argument.Expression is BinaryExpressionSyntax join && ListSetOperationRefused(join)) return Failed;
        foreach (var argument in arguments)
            if (JoinedLists(argument.Expression).Exists(HasRange))
            {
                ReportArgument(arguments[0].Expression, BindingErrors.IncompatibleTypesPlain);
                return Failed;
            }
        TypeSymbol? element = null, type = null;
        SetValue? union = null;
        for (int i = 0; i < sets.Count; i++)
        {
            var set = sets[i];
            var given = set.Type is { } setType && TypeRelations.Root(setType) is { TypeKind: TypeKind.Set, ElementType: { } held }
                ? held : ListElementType(arguments[i].Expression);
            if (element is not null && given is not null && !TypeRelations.AreCompatible(element, given))
            {
                string Name(TypeSymbol listed) => IsIntegerType(listed) ? "Integer" : SetElementName(listed);
                string first = Name(element), later = Name(given);
                ReportArgument(arguments[i].Expression, (s, t) => BindingErrors.IncompatibleTypes(s, t, first, later));
                return Failed;
            }
            element ??= given;
            if (type is null && set.Type is { } typed && TypeRelations.Root(typed).ElementType is not null) type = typed;
            union = set.Value is SetValue value && (i == 0 || union is not null) ? union is null ? value : union.Union(value) : null;
        }
        if (union is not null) return ExpressionInfo.Constant(union, type ?? sets[^1].Type!);
        return type is null ? ExpressionInfo.Unknown : ExpressionInfo.OfValue(type);
    }

    /// <summary>
    /// An element of a bracketed list Length, High or Low counts (ListCount), bound without a check of its type, a list that
    /// is one its own elements alike (Length([[1], ['a', 'bc']]) 2, as dcc64 37.0 counts it).
    /// </summary>
    void CountedElement(ExpressionSyntax element, Scope scope)
    {
        if (!IsListJoin(element) || JoinedLists(element).Exists(HasRange))
        {
            BindExpression(element, scope);
            return;
        }
        foreach (var list in JoinedLists(element))
            foreach (var item in list.Elements) CountedElement(item, scope);
    }

    /// <summary>
    /// Concat of strings refused as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: Concat of Strings Checked as dcc64's",
    /// its probes; the corpus's ConcatStringErrors), its arguments joined one after another as + joins two operands
    /// (MismatchedOperands): a long string beside a value that is no string, character, array of characters, character
    /// pointer or Variant E2010 naming the string's type first (Concat(S, A) 'string' and 'TInts', Concat(I, S) 'string' and
    /// 'Integer'), a bracketed list 'procedure, untyped pointer or untyped parameter' (Concat(S, ['a'])), then W1058 to
    /// 'ShortString' where the string is the earlier operand, of a UTF-16 string type and no constant (StringCastWarned's);
    /// a UTF-16 character that is no constant beside such a value W1058 ('string' to 'ShortString'), then E2008
    /// (CastWarnedBeside's: Concat(C, I)); an object beside a number, a character, a pointer or a dynamic array E2015, an
    /// integer beside another pointer too (Concat(C, O), Concat(P, 5)), and character pointers and arrays as CharsRefused
    /// refuses them (Concat(PC, PC) E2015, Concat(A0, B0) E2008), a Variant before an array of Char or of more than 255
    /// AnsiChars W1058 ('Variant' to 'ShortString') first (Concat(V, A1), Concat(V, Big)); any other E2008 (Concat('x', 5), Concat(SS, A),
    /// Concat(I, 5), Concat(B, B)). The operands joined so far are a string of the type + gives them (JoinedStringType), a
    /// constant where each is (Concat('a', 'b', 5): no W1058). Each error is reported at the later of the two arguments;
    /// true where one was, the call in error then. Concat of bracketed lists alone is a set (ListConcatSet) or a dynamic
    /// array (ConcatArrayType) before it is checked here.
    /// </summary>
    bool StringConcatRefused(List<Argument> arguments)
    {
        if (arguments.TrueForAll(argument => argument.Elements is not null))
        {
            ReleaseThrough(arguments, 0);
            ReportArgument(arguments[0].Syntax, BindingErrors.IncompatibleTypesPlain);
            return true;
        }
        // The operands joined so far: their type (null for a bracketed list), named as dcc64 names it, and whether a constant.
        var first = arguments[0];
        TypeSymbol? joined = first.Elements is null ? first.Info.Type : null;
        if (first.Elements is null && (first.Info.IsType || IsUnknownType(joined))) return false;
        string joinedName = first.Elements is null ? ValueTypeName(first.Syntax, first.Info) : ProcedureValueName;
        bool constant = first.Info.IsConstant;
        // A Variant's join with a character pointer or an array of AnsiChar: its W1058 'Variant' to 'ShortString', which
        // ConcatJoined reports where the call is not refused, reported before the error after it, as dcc64 37.0 reports it
        // (Concat(V, PA, I): W1058, then E2010 'AnsiString' and 'Integer'; TO-DO-PAS "Native Pascal: W1058 Before Concat's
        // E2010 With a Variant, and SysUtils' StrLen of a PAnsiChar", its probes).
        static bool VariantBesideChars(TypeSymbol variant, TypeSymbol other) => variant.TypeKind == TypeKind.Variant
            && (TypeRelations.CharPointerElement(other) is not null || TypeRelations.TextArrayElement(other) is { Size: 1 });
        var variantJoins = new List<SyntaxNode>();
        for (int i = 1; i < arguments.Count; i++)
        {
            ReleaseThrough(arguments, i);
            var argument = arguments[i];
            var given = argument.Elements is null ? argument.Info.Type : null;
            if (argument.Elements is null && (argument.Info.IsType || IsUnknownType(given))) return false;
            var a = joined is null ? null : TypeRelations.Root(joined);
            var b = given is null ? null : TypeRelations.Root(given);
            if (a is not null && b is not null && JoinedStringType(joined!, given!) is { } next)
            {
                if (VariantBesideChars(a, b) || VariantBesideChars(b, a)) variantJoins.Add(argument.Syntax);
                joined = next;
                joinedName = TypeRelations.MessageName(next);
                constant = constant && argument.Info.IsConstant;
                continue;
            }
            foreach (var variantJoin in variantJoins) Report(variantJoin, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "Variant", "ShortString"));
            string givenName = given is null ? ProcedureValueName : ValueTypeName(argument.Syntax, argument.Info);
            // A name reported undeclared, first or here, taken as an Integer (UndeclaredTaken): the errors left out, the
            // warnings given, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: System Routines' Errors After an
            // Undeclared Name, as dcc64", its probes: Concat(S, Foo) and Concat(C, Foo) W1058 'string' to 'ShortString' alone,
            // Concat(Foo, S) and Concat(SS, Foo) nothing).
            bool quiet = first.Info.IsUndeclaredTaken || argument.Info.IsUndeclaredTaken;
            if (a is not null && IsLongString(a))
            {
                if (!quiet) ReportArgument(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, joinedName, givenName));
                var from = TypeRelations.DisplayName(joined!);
                if (!constant && a.CodePage is null) ReportArgument(argument.Syntax, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, from, "ShortString"));
                return true;
            }
            if (b is not null && IsLongString(b))
            {
                if (!quiet) ReportArgument(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, givenName, joinedName));
                return true;
            }
            if (a is { TypeKind: TypeKind.Char, Size: not 1 } && !constant && b?.TypeKind is not (TypeKind.Class or TypeKind.Record or TypeKind.TypeParameter))
                ReportArgument(argument.Syntax, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "string", "ShortString"));
            // A Variant before an array of Char or of more than 255 AnsiChars: W1058 to 'ShortString', then E2008 (Concat(V,
            // A1), Concat(V, Big)), as dcc64 37.0 warns.
            if (a?.TypeKind == TypeKind.Variant && b is not null && (TypeRelations.TextArrayElement(b) is { Size: not 1 } || BeyondShortChars(b)))
                ReportArgument(argument.Syntax, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, joinedName, "ShortString"));
            bool notApplicable = a is not null && b is not null && (CharsRefused(a, b)
                ?? (a.TypeKind == TypeKind.Class && (IsSimpleOperand(b) || b.TypeKind == TypeKind.DynamicArray)
                    || b.TypeKind == TypeKind.Class && (IsSimpleOperand(a) || a.TypeKind == TypeKind.DynamicArray)
                    || a.TypeKind == TypeKind.Pointer && b.TypeKind == TypeKind.Integer || b.TypeKind == TypeKind.Pointer && a.TypeKind == TypeKind.Integer));
            if (!quiet) ReportArgument(argument.Syntax, notApplicable ? BindingErrors.OperatorNotApplicable : BindingErrors.IncompatibleTypesPlain);
            return true;
        }
        return false;
    }

    /// <summary>The types of Concat's joins of strings (ConcatJoined), by the call, which IntrinsicResult gives it.</summary>
    readonly Dictionary<SyntaxNode, TypeSymbol> concatJoins = [];

    /// <summary>
    /// Concat of strings, characters, character pointers and arrays of characters, its arguments joined one after another
    /// as + joins two operands (Binder.Operators.cs' JoinedType), as dcc64 37.0 types and warns of them (TO-DO-PAS "Native
    /// Pascal: Byte String Joins Typed as dcc64 Types Them", "Native Pascal: W1057 for an AnsiString Joined With a
    /// UTF8String", their probes): its type the last join's (Concat(A, 'x') an AnsiString, Concat(AC, AC, AC) a short
    /// string, Concat(W, A, U) a WideString; concatJoins); each step's W1058 for an array of Char beside a byte string and,
    /// where the step's join is UTF-16 text, W1057 for each operand of bytes (WarnJoinedAsString), the operands so far at
    /// the argument before (Concat(A, U, A) three, Concat(S, A) one, Concat(SS, S) 'ShortString', Concat(S, AA) 'AnsiChar').
    /// Two constants joined are their text. A Variant's step is a Variant (as JoinedConcatType types it), beside a character pointer
    /// or an array of AnsiChar an AnsiString, the Variant converted to a short string first, W1058 'Variant' to
    /// 'ShortString', then a PChar to an AnsiString, W1058 'string' to 'AnsiString' (Concat(PA, V), Concat(V, PC); TO-DO-PAS
    /// "Native Pascal: UTF8String Joins, Concat of a Variant and AnsiChars Beside UTF-16 Strings, Checked After the Join
    /// Tasks", its probes), the steps before and after it warned of as any (Concat(S, PA, V) W1057 'PAnsiChar' to 'string',
    /// Concat(PA, V, S) 'AnsiString' to 'string'). A character pointer, an array of characters from 0 or an open one moved
    /// on by an integer, either first, is its PChar or PAnsiChar (JoinedStringType), and the joins after it and after a
    /// Variant's AnsiString are + of that type's value and the next argument (Concat(PA, I, 'z') and Concat(V, PA, 'qr')
    /// AnsiStrings, Concat(PA, I, 'xy') and Concat(V, PA, S) strings), with +'s warnings, as dcc64 37.0 types and warns of
    /// them (TO-DO-PAS "Native Pascal: Concat's Type After a Moved Pointer or a Variant's AnsiString, as dcc64", its probes).
    /// A UTF-16 character constant beside bytes that the ANSI code page holds no byte for is W1062 as beside + (WarnNarrowed:
    /// Concat(A, #$0101) once, Concat(PA, #$0101), Concat(PA, I, #$0101) and Concat(AA0, #$0101) twice). Each step's type
    /// is recorded at its argument, which the lowering joins it as (PascalCompilation.GetConcatStep). Nothing where an
    /// argument is no string, character, character pointer, array of characters, Variant or integer, or a step is one
    /// JoinedType does not type (StringConcatRefused's and the other checks'), which JoinedConcatType types.
    /// </summary>
    void ConcatJoined(SyntaxNode call, List<Argument> arguments)
    {
        static bool IsVariant(TypeSymbol type) => TypeRelations.Root(type).TypeKind == TypeKind.Variant;
        static bool IsInteger(TypeSymbol type) => TypeRelations.Root(type).TypeKind == TypeKind.Integer;
        static bool Joinable(Argument argument) => argument.Elements is null && argument.Info.Type is { } type && (TypeRelations.IsTextual(type)
            || TypeRelations.CharPointerElement(type) is not null || TypeRelations.TextArrayElement(type) is not null || IsVariant(type) || IsInteger(type));
        // What an earlier binding of the call recorded (a generic body's) is not this one's.
        concatJoins.Remove(call);
        foreach (var argument in arguments) compilation.ForgetConcatStep(argument.Syntax);
        if (!arguments.TrueForAll(Joinable)) return;
        var joined = arguments[0].Info;
        var joinedType = joined.Type!;
        long? held = ShortHeld(arguments[0].Syntax, joinedType);
        for (int i = 1; i < arguments.Count; i++)
        {
            ReleaseThrough(arguments, i);
            var given = arguments[i].Info;
            var givenType = given.Type!;
            if (IsVariant(joinedType) || IsVariant(givenType))
            {
                var beside = IsVariant(joinedType) ? givenType : joinedType;
                bool chars = TypeRelations.CharPointerElement(beside) is not null || TypeRelations.TextArrayElement(beside) is { Size: 1 };
                if (chars)
                {
                    Report(arguments[i].Syntax, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "Variant", "ShortString"));
                    if (TypeRelations.CharPointerElement(beside) is { Size: not 1 })
                        Report(arguments[i].Syntax, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "string", "AnsiString"));
                }
                joinedType = chars ? SystemType("AnsiString") : IsVariant(joinedType) ? joinedType : givenType;
                joined = ExpressionInfo.OfValue(joinedType);
                held = null;
            }
            else if (IsInteger(joinedType) || IsInteger(givenType))
            {
                if (JoinedStringType(joinedType, givenType) is not { } moved || TypeRelations.Root(moved).TypeKind != TypeKind.Pointer) return;
                joinedType = moved;
                joined = ExpressionInfo.OfValue(moved);
                held = null;
            }
            else
            {
                if (JoinedType(new JoinOperand(joined, joinedType, held), JoinOperandOf(arguments[i].Syntax, given, givenType)) is not { } next) return;
                WarnCharArrayJoined(arguments[i - 1].Syntax, joinedType, givenType);
                WarnCharArrayJoined(arguments[i].Syntax, givenType, joinedType);
                // A Char that is no constant beside an array of AnsiChar or a PAnsiChar, either first: W1058 'string' to
                // 'ShortString', the short string dcc64 converts it to, as for + (CastWarnedBeside: Concat(C, AA), Concat(PA, C)).
                static bool AnsiChars(TypeSymbol type) => (TypeRelations.TextArrayElement(type) ?? TypeRelations.CharPointerElement(type)) is { Size: 1 };
                static bool WideChar(ExpressionInfo info, TypeSymbol type) => !info.IsConstant && TypeRelations.Root(type) is { TypeKind: TypeKind.Char, Size: not 1 };
                if (WideChar(joined, joinedType) && AnsiChars(givenType) || AnsiChars(joinedType) && WideChar(given, givenType))
                    Report(arguments[i].Syntax, (s, t) => BindingErrors.ImplicitStringCastLoss(s, t, "string", "ShortString"));
                if (TypeRelations.Root(next.Type) is { TypeKind: TypeKind.String, MaxLength: null } && !TypeRelations.IsByteString(next.Type))
                {
                    int? leftPage = JoinPage(joined, joinedType, givenType), rightPage = JoinPage(given, givenType, joinedType);
                    if (JoinedPage(leftPage, rightPage) is null)
                    {
                        WarnJoinedAsString(arguments[i - 1].Syntax, joined, joinedType, leftPage, given, givenType, rightPage);
                        WarnJoinedAsString(arguments[i].Syntax, given, givenType, rightPage, joined, joinedType, leftPage);
                    }
                }
                if (joined.IsConstant != given.IsConstant)
                {
                    if (given.IsConstant) WarnNarrowed(arguments[i].Syntax, given, joinedType);
                    else WarnNarrowed(arguments[i - 1].Syntax, joined, givenType);
                }
                joined = joined.IsConstant && given.IsConstant && joined.Value is char or string && given.Value is char or string
                    ? ExpressionInfo.Constant(string.Concat(joined.Value, given.Value), ConstantJoinType(joinedType, givenType)) : ExpressionInfo.OfValue(next.Type);
                joinedType = joined.IsConstant ? joined.Type! : next.Type;
                held = joined.IsConstant ? null : next.Held;
            }
            compilation.RecordConcatStep(arguments[i].Syntax, joinedType);
        }
        if (arguments.Count > 1) concatJoins[call] = joinedType;
    }

    /// <summary>
    /// A constant of Concat beside the joins before it or the next argument that loses information narrowed to it, as dcc64
    /// 37.0 warns of it as + does: beside a byte string or a short string as WarnNarrowedOperand (W1062, twice beside a short
    /// string; Concat(A, #$0101), Concat(V, PA, 'q'#$0101)); a UTF-16 character above #$FF beside a PAnsiChar or an array
    /// of AnsiChar W1062 twice, as WarnNarrowedBesideChars and NarrowJoined (Concat(PA, #$0101), Concat(PA, I, #$0101),
    /// Concat(AA0, #$0101)), but a string constant, which dcc64 joins as UTF-16 text (Concat(PA, I, 'q'#$0101) a string).
    /// </summary>
    void WarnNarrowed(SyntaxNode at, ExpressionInfo constant, TypeSymbol other)
    {
        if (TypeRelations.IsTextual(other))
        {
            var loss = WideStringLoss(other, constant);
            if (loss is WideStringNarrowing.None or WideStringNarrowing.RawBytes) return;
            Report(at, BindingErrors.NarrowedWideString);
            if (loss == WideStringNarrowing.ShortString) Report(at, BindingErrors.NarrowedWideString);
            return;
        }
        if (constant.Value is not char wide || wide <= 0xFF || constant.Type is not { } type || TypeRelations.Root(type) is not { TypeKind: TypeKind.Char, Size: not 1 }
            || (TypeRelations.TextArrayElement(other) ?? TypeRelations.CharPointerElement(other)) is not { Size: 1 })
            return;
        AnsiCodePage.Narrow(wide, out bool lost);
        if (!lost) return;
        Report(at, BindingErrors.NarrowedWideString);
        Report(at, BindingErrors.NarrowedWideString);
    }

    /// <summary>
    /// The text Str makes given to its string variable (a value's of any type Str takes, a width or a precision written or
    /// not), as dcc64 37.0 warns of its conversion (TO-DO-PAS "Native Pascal: W1057 for Str Into a string or a WideString,
    /// and the Errors After Str of a Width and Precision", its probes of each value type into each string type): a short
    /// string given to a string, a WideString or a short string (W1057 'ShortString' to 'string' or 'WideString'), an
    /// AnsiString to a byte string (to one of another code page W1057 'AnsiString' to 'string', then W1058 'string' to
    /// 'TA1251' or W1057 'string' to 'UTF8String'; WarnStringArgument); at the token after the call, where dcc64 reports it
    /// once it has read the call, on a later line, after an extra argument's comma at the token after it (AfterCall).
    /// </summary>
    void WarnStrText(SyntaxNode call, Argument text)
    {
        if (text.Info is not { IsError: false, Type: { } type } || TypeRelations.Root(type).TypeKind != TypeKind.String) return;
        var made = ExpressionInfo.OfValue(SystemType(TypeRelations.IsByteString(type) ? "AnsiString" : "ShortString"));
        Reading(AfterCall(call), () => WarnStringArgument(text.Syntax, type, made));
    }

    /// <summary>
    /// Str's string variable (Str(X, S)), as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: Item 38's Older Cases and the
    /// Arguments Checked Before E2035, as dcc64", its probes of each kind of value): a string's, the text given to it warned
    /// of (WarnStrText); an array of characters nothing; a string's constant (its warning WarnStrText's), a character, a
    /// character pointer or a Variant W1057 'ShortString' to 'string', then E2064, where dcc64 reports them once it has read
    /// the call; another value E2008. An untyped parameter's value or another value E2008, at the token after it and again
    /// at the token after the call, where dcc64 reports it once it has read the call, on a later line (TO-DO-PAS "Native
    /// Pascal: E2055 and E2008 for ReadLn and Str of an Untyped Parameter, as dcc64", its probes: Str(1, X); TO-DO-PAS
    /// "Native Pascal: A System Routine's Extra Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its
    /// probes: Str(1, I) of an Integer, a Double, a Boolean, a record, a pointer, Str(1, 5)).
    /// </summary>
    void StrText(SyntaxNode call, Argument text)
    {
        void Refused()
        {
            ReportArgument(text.Syntax, BindingErrors.IncompatibleTypesPlain);
            Reading(call, () => Report(text.Syntax, BindingErrors.IncompatibleTypesPlain));
        }
        if (IsUntypedParameterValue(text))
        {
            Refused();
            return;
        }
        // A name reported undeclared's index or dereference, in error to dcc64 37.0: its E2008 once it has read the call alone
        // (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as dcc64", its probes: Str(I, Foo[1])).
        if (text.Info.Type == undeclaredType)
        {
            Reading(call, () => Report(text.Syntax, BindingErrors.IncompatibleTypesPlain));
            return;
        }
        if (text.Info.IsError || text.Info.Type is not { } type || IsUnknownType(type)) return;
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.String)
        {
            WarnStrText(call, text);
            if (text.Info.IsConstant || !IsWritable(text.Syntax, text.Info))
                Reading(call, () => Report(text.Syntax, BindingErrors.LeftSideCannotBeAssigned));
        }
        else if (TypeRelations.CharArrayElement(root) is not null) return;
        else if (root.TypeKind is TypeKind.Char or TypeKind.Variant || TypeRelations.CharPointerElement(root) is not null)
            Reading(call, () =>
            {
                Report(text.Syntax, (s, t) => BindingErrors.ImplicitStringCast(s, t, "ShortString", "string"));
                Report(text.Syntax, BindingErrors.LeftSideCannotBeAssigned);
            });
        else Refused();
    }

    /// <summary>
    /// Include or Exclude of a value of no set (its E2008) in a statement, whose comma or closing parenthesis comes after that
    /// value: dcc64 37.0 reads none of the routine's statements after it, skipping up to the routine's end or to a word that
    /// stops its skip, as from an error forced at that token (ForceError, empty: the parser's ForceSkip), and at that word
    /// wants the routine's semicolon (TO-DO-PAS "Native Pascal: Item 38's Older Cases and the Arguments Checked Before
    /// E2035, as dcc64", its probes: Include(J); then J := 'a'; nothing more, then if after it "';' expected but 'IF'
    /// found"). Where a semicolon comes after the value (Include(J;), the call ends there (Binder.Cuts.cs' ForceCallClose).
    /// </summary>
    void IncludeOfNoSet(SyntaxNode call)
    {
        if (call is not InvocationExpressionSyntax { Arguments.Arguments: { Count: > 0 } listed } invocation
            || invocation.FirstAncestorOrSelf<StatementSyntax>() is null)
            return;
        var after = listed.SeparatorCount > 0 ? listed.GetSeparator(0) : invocation.Arguments.CloseParen;
        if (!after.IsMissing) compilation.ForceError(after, "");
    }

    /// <summary>
    /// The type + gives two operands of Concat of strings, as dcc64 37.0 joins them (StringConcatRefused): of two strings,
    /// characters, arrays of characters or character pointers a string, the long string's type beside a character, an
    /// array or a pointer of characters, a short string's an AnsiString (Concat(SS, SS, 5) 'AnsiString' and 'Integer'), two
    /// of one type that type, others a string; a Variant beside any value the Variant, but beside a character pointer or
    /// an array of AnsiChar an AnsiString (Concat(PC, V)), beside one of more than 255 AnsiChars, which no short string holds,
    /// none (Concat(V, Big) E2008, as dcc64 37.0 refuses it: TO-DO-PAS "Native Pascal: A Variant Beside a Character Pointer
    /// Lowered, as dcc64", its probes); a character pointer beside an integer the pointer moved on
    /// (Concat(PC, 5)), an array of characters from 0 its PChar or PAnsiChar moved on (Concat(A0, 2), TO-DO-PAS "Native
    /// Pascal: Concat of Character Pointers and Character Arrays Checked and Lowered as dcc64"); null for any other
    /// operands, which it refuses, those CharsRefused names among them. An open array of characters is such an array from 0
    /// (TO-DO-PAS "Native Pascal: What Section 16, Item 6 Still Lists of Open Arrays of Characters, as dcc64", its probes:
    /// Concat(A, S) a string, Concat(AA, V) an AnsiString, Concat(A, 2) a PChar).
    /// </summary>
    TypeSymbol? JoinedStringType(TypeSymbol left, TypeSymbol right)
    {
        var a = TypeRelations.Root(left);
        var b = TypeRelations.Root(right);
        if (a.TypeKind == TypeKind.Variant || b.TypeKind == TypeKind.Variant)
        {
            var other = a.TypeKind == TypeKind.Variant ? b : a;
            if (TypeRelations.TextArrayElement(other) is { } element) return element.Size == 1 && !BeyondShortChars(other) ? SystemType("AnsiString") : null;
            if (TypeRelations.CharPointerElement(other) is not null) return SystemType("AnsiString");
            return a.TypeKind == TypeKind.Variant ? left : right;
        }
        if (CharsRefused(a, b) is not null) return null;
        TypeSymbol? Moved(TypeSymbol type, TypeSymbol root) => TypeRelations.CharPointerElement(root) is not null ? type
            : (TypeRelations.ZeroBasedCharElement(root) ?? TypeRelations.OpenCharElement(root)) is { } element
            ? SystemType(element.Size == 1 ? "PAnsiChar" : "PChar") : null;
        if (b.TypeKind == TypeKind.Integer && Moved(left, a) is { } movedLeft) return movedLeft;
        if (a.TypeKind == TypeKind.Integer && Moved(right, b) is { } movedRight) return movedRight;
        bool CharsOf(TypeSymbol root) => root.TypeKind == TypeKind.Char || TypeRelations.TextArrayElement(root) is not null || TypeRelations.CharPointerElement(root) is not null;
        if (!(CharsOf(a) || a.TypeKind == TypeKind.String) || !(CharsOf(b) || b.TypeKind == TypeKind.String)) return null;
        TypeSymbol? StringOf(TypeSymbol type, TypeSymbol root) =>
            root.TypeKind != TypeKind.String ? null : TypeRelations.IsShortString(root) ? SystemType("AnsiString") : type;
        var leftString = StringOf(left, a);
        var rightString = StringOf(right, b);
        if (leftString is null) return rightString ?? Types.String;
        if (rightString is null) return leftString;
        return TypeRelations.Root(leftString) == TypeRelations.Root(rightString) ? leftString : Types.String;
    }

    /// <summary>
    /// Two operands of Concat of character pointers or arrays of characters that dcc64 37.0 refuses, as + refuses them
    /// (TO-DO-PAS "Native Pascal: Concat of Character Pointers and Character Arrays Checked and Lowered as dcc64", its
    /// probes; JoinedStringType, StringConcatRefused): true for E2015, two character pointers or one and an array of
    /// characters from 0, which + takes as a pointer (Concat(PC, PA), Concat(PC, A0)), and such an array beside any other
    /// pointer or nil (Concat(A0, P), Concat(nil, A0)); false for E2008, an array of Char
    /// beside a character pointer, another array of characters, a character or a short string, two arrays of characters
    /// of which one is of Char, and an array of characters that does not start at 0 beside an integer (Concat(PC, A1) of
    /// an array [1..5] of Char, Concat(A0, B0), Concat(A0, 'x'), Concat(B1, 2)); null for any other two. Of a character
    /// pointer and an array of AnsiChar from another index the join is a string, where dcc64 makes a short string of the
    /// pointer's bytes (a PChar's not its characters). An open array of characters is such an array from 0, as dcc64 37.0
    /// takes it (TO-DO-PAS "Native Pascal: What Section 16, Item 6 Still Lists of Open Arrays of Characters, as dcc64", its
    /// probes: Concat(PC, A) and Concat(A, nil) E2015, Concat(A, A2), Concat(A, AA), Concat(A, SS) and Concat(A, C) E2008).
    /// </summary>
    static bool? CharsRefused(TypeSymbol a, TypeSymbol b)
    {
        bool pointerA = TypeRelations.CharPointerElement(a) is not null, pointerB = TypeRelations.CharPointerElement(b) is not null;
        bool zeroA = (TypeRelations.ZeroBasedCharElement(a) ?? TypeRelations.OpenCharElement(a)) is not null;
        bool zeroB = (TypeRelations.ZeroBasedCharElement(b) ?? TypeRelations.OpenCharElement(b)) is not null;
        if (pointerA && (pointerB || zeroB) || pointerB && zeroA) return true;
        var arrayA = TypeRelations.TextArrayElement(a);
        var arrayB = TypeRelations.TextArrayElement(b);
        if (arrayA is not null && arrayB is not null) return arrayA.Size == 1 && arrayB.Size == 1 ? null : false;
        if (arrayA is null && arrayB is null) return null;
        var (element, zero, other, otherPointer) = arrayA is not null ? (arrayA, zeroA, b, pointerB) : (arrayB!, zeroB, a, pointerA);
        if (other.TypeKind == TypeKind.Integer) return zero ? null : false;
        // An array from 0 beside another pointer or nil, Concat(CA, P), Concat(nil, AA), Concat(CA, PI): E2015, as + (TO-DO-PAS
        // "Native Pascal: Arrays of Characters Beside Arrays or Pointers in +, Concat and Comparisons, as dcc64", its probes).
        if (zero && other.TypeKind is TypeKind.Pointer or TypeKind.Nil) return true;
        return element.Size != 1 && (otherPointer || other.TypeKind == TypeKind.Char || TypeRelations.IsShortString(other)) ? false : null;
    }

    /// <summary>
    /// Ord's type, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: Ord's Result of Its Argument's Size"): the integer type of
    /// its argument's size and sign, an integer's own (a subrange's by Conversions.IntegerSizeAndSign), a Char's a Word, an
    /// AnsiChar's a Byte, a Boolean's a ShortInt; of an 8-byte integer an Integer, its low 32 bits (Ord(L) of 5000000000
    /// 705032704). Of an enumeration the least integer type that holds its values, a signed one first, whatever its size
    /// ({$Z4} too: three values a ShortInt, (A = 1, B = 200) a Byte, (A = 1, B = 40000) a Word, (A = -300, B = 5) and 0..256
    /// SmallInts), of a ByteBool a Byte, of a WordBool a Word and of a LongBool an Integer, as dcc64 37.0 types it among
    /// overloads, in SizeOf, in a variant (but 0..256's a Word, Lowerer.Variants' OrdOfEnumerationAsWord) and in a typecast to
    /// a record, while it widens it to 2 or 4 bytes by its argument's own sign where the two are of one size (Write(Ord(BB))
    /// -1 of True, Ord(E) 144 of three values' 144; Lowerer.Expressions' OrdWidening; TO-DO-PAS "Native Pascal: Ord of an
    /// Enumeration and of a ByteBool or WordBool as dcc64's"). Of another ordinal, a pointer, an Integer, an Int64 of 8 bytes.
    /// </summary>
    TypeSymbol OrdResult(TypeSymbol? type)
    {
        if (type is null) return Types.Integer;
        var root = TypeRelations.Root(type);
        switch (root.TypeKind)
        {
            case TypeKind.Integer:
                var (size, signed) = Conversions.IntegerSizeAndSign(type);
                return size switch
                {
                    1 => SystemType(signed ? "ShortInt" : "Byte"),
                    2 => SystemType(signed ? "SmallInt" : "Word"),
                    4 => signed ? Types.Integer : Types.Cardinal,
                    _ => Types.Integer,
                };
            case TypeKind.Char:
                return SystemType(root.Size == 1 ? "Byte" : "Word");
            case TypeKind.Enumeration:
            {
                decimal low = type.Low ?? root.Low ?? 0, high = type.High ?? root.High ?? 0;
                return low >= sbyte.MinValue && high <= sbyte.MaxValue ? SystemType("ShortInt")
                    : low >= 0 && high <= byte.MaxValue ? SystemType("Byte")
                    : low >= short.MinValue && high <= short.MaxValue ? SystemType("SmallInt")
                    : low >= 0 && high <= ushort.MaxValue ? SystemType("Word") : Types.Integer;
            }
            case TypeKind.Boolean:
                if (root.Name.Equals("Boolean", StringComparison.OrdinalIgnoreCase)) return SystemType("ShortInt");
                return root.Size switch { 1 => SystemType("Byte"), 2 => SystemType("Word"), _ => Types.Integer };
            case TypeKind.Record when OrdRecordType(type) is { } converted:
                return converted;
            default:
                return IsWide(type) ? Types.Int64 : Types.Integer;
        }
    }

    /// <summary>
    /// The type Ord gives of a record through its class operator Implicit, as dcc64 37.0 converts it (TO-DO-PAS "Native
    /// Pascal: Operators Ranked Beside Standard Conversions"): by the operator Conversions.Operator ranks first for a
    /// ShortInt (of operators to Integer and to Int64 the second, to Word and to ShortInt the second), the operator's
    /// result's own where it has one byte (200 of an operator to Byte that gives 200), else a ShortInt, the result's low
    /// byte (-24 of one to Integer that gives 1000); the lowering converts it so (Lowerer.Intrinsics.cs). Null for another
    /// type, and where no operator converts the record to a ShortInt (one to Char, Boolean, Double or string: E2008).
    /// </summary>
    TypeSymbol? OrdRecordType(TypeSymbol? type)
    {
        var shortInt = SystemType("ShortInt");
        if (type is null || TypeRelations.Root(type).TypeKind != TypeKind.Record
            || Conversions.Operator(type, shortInt, typecast: false) is not { ReturnType: { } result }) return null;
        return IsIntegerType(result) && Conversions.IntegerSizeAndSign(result).Size == 1 ? OrdResult(result) : shortInt;
    }

    /// <summary>
    /// Succ, Pred, Abs and Sqr of an integer as dcc64 37.0 types them (TO-DO-PAS "Native Pascal: The Types of Integer
    /// Operations as dcc64's"), of the argument as it takes it (IntegerOperandOf): an Integer of a type narrower than a
    /// Cardinal (Succ(W), Sqr(B)); Succ and Pred of a Cardinal or an 8-byte type its type, Sqr a Cardinal, an Int64 or a
    /// UInt64; Abs of a Cardinal an Integer, of an 8-byte type an Int64. Sqr of an Integer taken as unsigned is one too
    /// (IntrinsicTakenUnsigned).
    /// </summary>
    TypeSymbol IntegerIntrinsicResult(Intrinsic intrinsic, IntegerOperand argument)
    {
        if (intrinsic == Intrinsic.Abs) return argument.IsWide ? Types.Int64 : Types.Integer;
        if (!argument.IsWide && !argument.IsCardinal) return Types.Integer;
        if (intrinsic is Intrinsic.Succ or Intrinsic.Pred) return argument.Type;
        return argument.IsCardinal ? Types.Cardinal : argument.IsUInt64 ? Types.UInt64 : Types.Int64;
    }

    /// <summary>Whether a System function's integer result is an Integer dcc64 37.0 takes as unsigned: Sqr's of one (Sqr(W + 1), Sqr(X) of a subrange 1..70000).</summary>
    bool IntrinsicTakenUnsigned(Intrinsic intrinsic, List<Argument> arguments) =>
        intrinsic == Intrinsic.Sqr && arguments.Count == 1 && KnownType(arguments) is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Integer
        && IntegerOperandOf(arguments[0].Syntax, arguments[0].Info, type) is { Size: 4, Signed: true, Unsigned: true };

    /// <summary>
    /// Abs, Sqr, Round, Trunc and the real functions (Sqrt, Int, Frac, Sin, Cos, ArcTan, Ln, Exp) of a value they do not take,
    /// as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Abs, Sqr, Round, Trunc, Sqrt, Int and Frac Arguments Checked as
    /// dcc64's" and "Native Pascal: Abs, Sqr and the Real Functions of a Record Through Its Implicit Operator"): each takes an
    /// integer, a real and a Variant; Round and Trunc an integer of 4 bytes at most as dcc64 takes it (IntegerOperandOf:
    /// Round(L) of an Int64, Round(5000000000) and Round(U + 1) of a UInt64 are E2008), and a record of its own class operator
    /// Round or Trunc (RoundingOperator); Abs, Sqr and the real functions a record that a class operator
    /// Implicit converts to the number they take (RecordNumberType). Else the real functions' E2250 at the call's closing
    /// parenthesis, as dcc64 reports it of its System's overloads (Sqrt(R) of a record of operators to Byte and to Word too,
    /// which rank alike); Round's and Trunc's E2015 for a record, an object or an interface (a reference to type's value that
    /// no name reads, PR^, among them), their E2008 for any other, Abs's and Sqr's for all, at the token after the argument.
    /// True where one was reported, with the type dcc64 gives the call after its E2008 (<paramref name="result"/>): Abs's an
    /// Integer, Round's and Trunc's an Int64; null for the others, in error.
    /// </summary>
    bool NumberArgumentRefused(Intrinsic intrinsic, List<Argument> arguments, SyntaxToken name, out TypeSymbol? result)
    {
        result = null;
        bool real = IsRealFunction(intrinsic);
        if (!(real || intrinsic is Intrinsic.Abs or Intrinsic.Sqr or Intrinsic.Round or Intrinsic.Trunc)
            || arguments.Count != 1 || arguments[0].Info.IsType || KnownType(arguments) is not { } type) return false;
        var root = TypeRelations.Root(type);
        bool rounded = intrinsic is Intrinsic.Round or Intrinsic.Trunc;
        if (root.TypeKind is TypeKind.Real or TypeKind.Variant) return false;
        if (root.TypeKind == TypeKind.Integer && !(rounded && IntegerOperandOf(arguments[0].Syntax, arguments[0].Info, type).IsWide)) return false;
        if (root.TypeKind == TypeKind.Record && (rounded ? RoundingOperator(intrinsic, arguments) is not null : RecordNumberType(intrinsic, type) is not null))
            return false;
        ReleaseThrough(arguments, 0);
        if (real) ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
        else if (rounded && (root.TypeKind is TypeKind.Record or TypeKind.Class or TypeKind.Interface || root is { TypeKind: TypeKind.Procedural, IsReference: true }))
            ReportArgument(arguments[0].Syntax, BindingErrors.OperatorNotApplicable);
        else
        {
            ReportArgument(arguments[0].Syntax, BindingErrors.IncompatibleTypesPlain);
            result = intrinsic == Intrinsic.Abs ? Types.Integer : rounded ? Types.Int64 : null;
        }
        return true;
    }

    /// <summary>
    /// The atomic routines' arguments of a type they do not take, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal:
    /// AtomicCmpExchange of a Type Parameter and of 8- and 16-bit Integers", "Native Pascal: E2008 for AtomicExchange and
    /// AtomicCmpExchange of an Object, as dcc64", their probes): a target of an integer type, of any size, and, for
    /// AtomicExchange and AtomicCmpExchange, of a pointer, typed too, and the values and AtomicIncrement's and
    /// AtomicDecrement's amount integers, or for a pointer's target of the target's type; any other (an object, a class
    /// reference, an interface, a type parameter's, a Boolean, a character, an enumeration, a real, a pointer's target
    /// incremented) E2008, at the token after each such argument, which dcc64's flood control thins on a line (Exchange(Bo,
    /// True) one). A value that is an object, a class reference (a class's name too) or an interface is E2008 whatever the
    /// target; given a target refused, a pointer or nil is taken (AtomicExchange(O, nil) one E2008), another value as an
    /// integer target's. An integer target's value of a pointer or nil is E2010 naming the two types (AtomicExchange(N, nil)
    /// of a NativeInt "'Int64' and 'Pointer'"; TO-DO-PAS "Native Pascal: What dcc64 Reports After a Refused Atomic Call on
    /// an Object", its probes). True where one was reported; <paramref name="targetRefused"/> where the target was.
    /// </summary>
    bool AtomicArgumentRefused(Intrinsic intrinsic, List<Argument> arguments, out bool targetRefused)
    {
        targetRefused = false;
        if (intrinsic is not (Intrinsic.AtomicIncrement or Intrinsic.AtomicDecrement or Intrinsic.AtomicExchange or Intrinsic.AtomicCmpExchange)) return false;
        bool exchange = intrinsic is Intrinsic.AtomicExchange or Intrinsic.AtomicCmpExchange;
        var target = arguments[0].Info.Type is { } given ? TypeRelations.Root(given) : null;
        bool reference = exchange && target?.TypeKind == TypeKind.Pointer;
        bool targetTaken = target is null || arguments[0].Info.IsError || arguments[0].Info.IsType || target.TypeKind == TypeKind.Integer || reference;
        bool Takes(int index)
        {
            if (arguments[index].Info.IsError || arguments[index].Info.Type is not { } type) return true;
            var root = TypeRelations.Root(type);
            if (index > 0 && root.TypeKind is TypeKind.Class or TypeKind.ClassReference or TypeKind.Interface) return false;
            if (arguments[index].Info.IsType) return true;
            if (index == 0) return targetTaken;
            if (root.TypeKind == TypeKind.Integer) return true;
            if (!targetTaken) return root.TypeKind is TypeKind.Pointer or TypeKind.Nil;
            return reference && Conversions.Classify(arguments[0].Info.Type!, type).IsImplicit;
        }
        bool refused = false;
        int checkedCount = intrinsic == Intrinsic.AtomicCmpExchange ? Math.Min(arguments.Count, 3) : arguments.Count;
        for (int i = 0; i < checkedCount; i++)
        {
            if (Takes(i)) continue;
            ReleaseThrough(arguments, i);
            var value = arguments[i];
            if (i > 0 && target?.TypeKind == TypeKind.Integer && TypeRelations.Root(value.Info.Type!).TypeKind is TypeKind.Pointer or TypeKind.Nil)
            {
                var targetName = TypeRelations.MessageName(arguments[0].Info.Type!);
                ReportArgument(value.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, targetName, ValueTypeName(value.Syntax, value.Info)));
            }
            else ReportArgument(value.Syntax, BindingErrors.IncompatibleTypesPlain);
            if (i == 0) targetRefused = true;
            refused = true;
        }
        return refused;
    }

    /// <summary>
    /// Low and High of a value or a type they do not take, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Low and High
    /// Typed and Checked as dcc64's"): they take an ordinal type or value, an array (a static, a dynamic or an open one, an
    /// array of const) and a string, else E2008 (a Variant, a pointer, a PChar, an object, a class, a class reference, an
    /// interface, a procedural type, a set, a real, a record, nil); High of a long string's type is E2198 (High(string),
    /// High(TStr) of a TStr = string, where High(S) of a variable is its length), at the token after the argument. True
    /// where one was reported.
    /// </summary>
    bool BoundsArgumentRefused(Intrinsic intrinsic, List<Argument> arguments)
    {
        if (intrinsic is not (Intrinsic.Low or Intrinsic.High) || arguments.Count != 1 || KnownType(arguments) is not { } type) return false;
        // A function's procedural value is its result's (High(FV) of a function of an Integer), as dcc64 37.0 takes it.
        if (ProceduralValueSignature(arguments[0].Syntax, arguments[0].Info) is { ReturnType: { } result }) type = result;
        var root = TypeRelations.Root(type);
        bool longStringType = arguments[0].Info.IsType && root is { TypeKind: TypeKind.String, MaxLength: null };
        if (!(intrinsic == Intrinsic.High && longStringType)
            && (IsOrdinalType(type) || root.TypeKind is TypeKind.Array or TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.String))
            return false;
        ReleaseThrough(arguments, 0);
        ReportArgument(arguments[0].Syntax, longStringType ? BindingErrors.HighOfLongString : BindingErrors.IncompatibleTypesPlain);
        return true;
    }

    /// <summary>
    /// Round's or Trunc's class operator of its record argument (FindOperator), which dcc64 37.0 calls for Round(R) and
    /// Trunc(R), typing the call as its result, whatever its type (an Integer, a Double, the record, a string), and taking
    /// the call as a statement (TO-DO-PAS "Native Pascal: Round and Trunc of a Record's Own Operator, and of a Variant"); null
    /// for another routine, argument or record, a record of Trunc's operator alone for Round too (E2015).
    /// </summary>
    RoutineSymbol? RoundingOperator(Intrinsic intrinsic, List<Argument> arguments) =>
        intrinsic is Intrinsic.Round or Intrinsic.Trunc && arguments.Count == 1 && !arguments[0].Info.IsType && KnownType(arguments) is { } type
            && TypeRelations.Root(type).TypeKind == TypeKind.Record ? FindOperator([intrinsic == Intrinsic.Round ? "Round" : "Trunc"], type) : null;

    /// <summary>The System functions dcc64 37.0 declares of a Double (overloaded, E2250 for an argument none takes): Sqrt, Int, Frac, Sin, Cos, ArcTan, Ln and Exp.</summary>
    internal static bool IsRealFunction(Intrinsic intrinsic) =>
        intrinsic is Intrinsic.Sqrt or Intrinsic.Int or Intrinsic.Frac or Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan or Intrinsic.Ln or Intrinsic.Exp;

    /// <summary>
    /// The number a record's class operator Implicit converts it to for Abs, Sqr and the real functions, as dcc64 37.0
    /// converts it (TO-DO-PAS "Native Pascal: Abs, Sqr and the Real Functions of a Record Through Its Implicit Operator"):
    /// Abs and Sqr an Integer where an operator's result converts to one (an Int64's, a UInt64's and a Variant's too, cut or
    /// converted as an assignment's, so Abs of one to Int64 is an Integer of its low 32 bits), else, and the real functions,
    /// a Double; by the operator Conversions.Operator ranks first for the type (of operators to Integer and to Double, Abs
    /// the first and Sqrt the second). The lowering converts it so (Lowerer.Intrinsics.cs). Null where no operator converts
    /// it, or where two rank alike (Sqrt(R) of operators to Byte and to Word, which dcc64 reports as E2250).
    /// </summary>
    TypeSymbol? RecordNumberType(Intrinsic intrinsic, TypeSymbol record)
    {
        if (intrinsic is Intrinsic.Abs or Intrinsic.Sqr && Conversions.Operator(record, Types.Integer, typecast: false) is not null) return Types.Integer;
        var real = SystemType("Double");
        return Conversions.Operator(record, real, typecast: false) is not null ? real : null;
    }

    /// <summary>Whether a file type is Text's (TextFile's).</summary>
    bool IsTextFile(TypeSymbol root) => SystemType("Text") is { } text && ReferenceEquals(TypeRelations.Root(text), root);

    /// <summary>Whether Copy takes a value of a type: a string's, a character's, a dynamic array's, a variant's, a PChar's, an array of characters' (TypeRelations.CharArrayElement).</summary>
    static bool CopiedKind(TypeSymbol root) =>
        root.TypeKind is TypeKind.String or TypeKind.Char or TypeKind.DynamicArray or TypeKind.Variant || root is { TypeKind: TypeKind.Pointer, ElementType.TypeKind: TypeKind.Char }
        || TypeRelations.CharArrayElement(root) is not null;

    /// <summary>
    /// The kinds of a System routine's arguments: E2064 for a variable's place, E2008 for a type it does not take, E2054 for
    /// Write's; each argument checked after its own diagnostics and those of the arguments before it (ReleaseThrough), one
    /// in error passed over. Where the call is given fewer arguments than the routine takes (<paramref name="partial"/>),
    /// those given, as dcc64 37.0 checks them before its E2035, but none of the checks it makes once it has read the call
    /// (Writable, Str's text given to its string variable; TO-DO-PAS "Native Pascal: Item 38's Older Cases and the Arguments
    /// Checked Before E2035, as dcc64").
    /// </summary>
    void CheckIntrinsicArguments(Intrinsic intrinsic, SyntaxNode call, List<Argument> arguments, Scope scope, bool partial = false)
    {
        var type = KnownType(arguments);
        var root = type is null ? null : TypeRelations.Root(type);
        var name = call is InvocationExpressionSyntax invocation ? invocation.Expression.LastToken()! : call.LastToken()!;
        void Wrong(int index)
        {
            ReleaseThrough(arguments, index);
            ReportArgument(arguments[index].Syntax, BindingErrors.IncompatibleTypesPlain);
        }
        // Str's value of a type it does not take: E2008 where dcc64 37.0 has read the value, at its width's colon where it has
        // one (Str(T:5, S) with the colon on a later line, its probes), else as Wrong.
        void WrongStrValue()
        {
            if (arguments[0].Syntax.Parent is not ArgumentSyntax { WidthColon: { IsMissing: false } colon })
            {
                Wrong(0);
                return;
            }
            ReleaseThrough(arguments, 0);
            Reading(At(colon), () => Report(arguments[0].Syntax, BindingErrors.IncompatibleTypesPlain));
        }
        // Assigned's argument refused: where dcc64 37.0 has read the call, at the token after it, but where the parser made
        // up its closing parenthesis, as ReportArgument places it.
        void AssignedRefuses(Func<SourceText, TextSpan, AsterDiagnostic> make)
        {
            if (call is InvocationExpressionSyntax { Arguments.CloseParen.IsMissing: false }) Reading(call, () => Report(arguments[0].Syntax, make));
            else ReportArgument(arguments[0].Syntax, make);
        }
        bool Variable(int index)
        {
            ReleaseThrough(arguments, index);
            if (arguments[index].Info.IsError || IsWritable(arguments[index].Syntax, arguments[index].Info)) return true;
            ReportArgument(arguments[index].Syntax, BindingErrors.LeftSideCannotBeAssigned);
            return false;
        }
        // An integer argument: a Variant is none, E2008 for Halt(V), Chr(V), Odd(V), Copy(S, V), SetLength(S, V), Inc(I, V)
        // and the others, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2008 for Ord of a Variant", its probes). Length's
        // call of an argument it refuses is none either (LengthRefused; Copy(S, Length(Foo), 2) E2008).
        bool Integer(int index)
        {
            ReleaseThrough(arguments, index);
            if (index < arguments.Count && arguments[index].Info.Type == lengthRefusedType) return false;
            return KnownType(arguments, index) is not { } t || TypeRelations.Root(t).TypeKind is TypeKind.Integer;
        }
        // A var parameter's argument of Delete and Insert that is no variable (a constant, a typed constant): E2197, at the
        // call's closing parenthesis, where dcc64 37.0 reports it once it has read the call.
        void Writable(int index)
        {
            if (partial || index >= arguments.Count) return;
            ReleaseThrough(arguments, arguments.Count - 1);
            if (!arguments[index].Info.IsError && !IsWritable(arguments[index].Syntax, arguments[index].Info)) ReportCall(name, BindingErrors.ConstantObjectAsVar);
        }
        // The argument of an untyped var parameter (FillChar's, BlockRead's buffer, Move's Dest) that is no variable that may
        // be written: E2197 at it; of an untyped const one (Move's Source, BlockWrite's buffer) that holds no place,
        // UntypedConstTakes, E2036 (a number's or a character's constant, nil; a string constant is one).
        void UntypedVar(int index)
        {
            if (index >= arguments.Count) return;
            ReleaseThrough(arguments, index);
            if (!arguments[index].Info.IsError && !IsWritable(arguments[index].Syntax, arguments[index].Info))
                ConstantAsUntypedVar(arguments[index].Syntax);
        }
        void UntypedConst(int index)
        {
            if (index >= arguments.Count) return;
            ReleaseThrough(arguments, index);
            if (!UntypedConstTakes(arguments[index].Syntax, arguments[index].Info))
                ReportArgument(arguments[index].Syntax, BindingErrors.VariableRequired);
        }
        // An integer argument where one is given (IntegerGiven), and an Integer's variable (Val's Code, BlockRead's count read):
        // an Integer itself, not a constant, else E2008.
        void IntegerGiven(int index)
        {
            if (index < arguments.Count && !Integer(index)) Wrong(index);
        }
        void IntegerVariable(int index)
        {
            if (index >= arguments.Count) return;
            ReleaseThrough(arguments, index);
            // An untyped parameter's value: E2008, as dcc64 37.0 reports it (Val(S, V, X), BlockRead(F, B, 1, X)).
            if (IsUntypedParameterValue(arguments[index]))
            {
                Wrong(index);
                return;
            }
            if (arguments[index].Info.IsError || KnownType(arguments, index) is not { } t) return;
            if (arguments[index].Info.IsConstant || !ReferenceEquals(TypeRelations.Root(t), TypeRelations.Root(Types.Integer))) Wrong(index);
        }
        // A file's argument (AssignFile's, Rename's, Seek's, BlockRead's), of any file type or of a typed or an untyped one
        // (<paramref name="text"/> false), else E2008.
        void FileArgument(int index, bool text)
        {
            if (index >= arguments.Count) return;
            ReleaseThrough(arguments, index);
            if (KnownType(arguments, index) is { } t && TypeRelations.Root(t) is var file
                && (file.TypeKind != TypeKind.File || !text && IsTextFile(file)))
                Wrong(index);
        }
        // Reset's and Rewrite's arguments after a file's, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: FilePos's and
        // FileSize's Type and Reset's Extra Arguments, as dcc64", its probes): a file's name first, of a string, a character, a
        // PChar or a Variant, for a file of any kind (Reset(T, S), Rewrite(F, 'a', 2)); an integer an untyped file's record
        // size, a file of another kind's E2034 at it (Reset(T, 1)); any other value E2008 (Reset(F, 1.5), Reset(T, nil)).
        // After either an untyped file's integer, which dcc64 does not read (Reset(F, 1, 2)), E2008 for any other value
        // (Reset(F, 'a', 'b')), a file of another kind's E2034 at it alone (Reset(T, S, I), Reset(FI, 1, 2)).
        void FileOpenArguments(TypeSymbol file)
        {
            bool untyped = file.ElementType is null && !IsTextFile(file);
            ReleaseThrough(arguments, 1);
            bool named = !arguments[1].Info.IsError && KnownType(arguments, 1) is { } given && TypeRelations.Root(given) is var text
                && (text.TypeKind is TypeKind.String or TypeKind.Char or TypeKind.Variant || TypeRelations.CharPointerElement(text) is not null
                    || TypeRelations.CharArrayElement(text) is not null);
            if (!named && !Integer(1)) Wrong(1);
            else if (!named && !untyped && arguments.Count == 2)
            {
                Report(arguments[1].Syntax, BindingErrors.TooManyParameters);
                return;
            }
            if (arguments.Count < 3) return;
            ReleaseThrough(arguments, 2);
            if (!untyped) Report(arguments[2].Syntax, BindingErrors.TooManyParameters);
            else if (!Integer(2)) Wrong(2);
        }
        // A text's argument (Val's text, AssignFile's and Rename's name): a string, a character, a character pointer or array,
        // a Variant, else E2008; a short string or a byte string W1057 to 'string' where it is converted (<paramref
        // name="warned"/>: Val's, AssignFile's), a short string's named 'AnsiString', as dcc64 37.0 warns of them.
        void TextArgument(int index, bool warned)
        {
            if (index >= arguments.Count) return;
            ReleaseThrough(arguments, index);
            var argument = arguments[index];
            if (argument.Info.IsError || KnownType(arguments, index) is not { } t) return;
            var text = TypeRelations.Root(t);
            if (text.TypeKind is not (TypeKind.String or TypeKind.Char or TypeKind.Variant) && TypeRelations.CharPointerElement(text) is null
                && TypeRelations.CharArrayElement(text) is null)
                Wrong(index);
            else if (warned && !argument.Info.IsConstant && text.TypeKind == TypeKind.String
                && (text.MaxLength is not null || TypeRelations.IsByteString(text)))
            {
                string from = text.MaxLength is not null ? "AnsiString" : TypeRelations.MessageName(t);
                ReportArgument(argument.Syntax, (s, span) => BindingErrors.ImplicitStringCast(s, span, from, "string"));
            }
        }
        // A pointer's variable (GetMem's, ReallocMem's): of a pointer type, else E2008; nil GetMem's E2064, ReallocMem's E2197.
        void PointerVariable(int index, bool reallocated)
        {
            if (index >= arguments.Count) return;
            ReleaseThrough(arguments, index);
            if (arguments[index].Info.IsError || KnownType(arguments, index) is not { } t) return;
            var pointer = TypeRelations.Root(t);
            if (pointer.TypeKind == TypeKind.Nil)
                ReportArgument(arguments[index].Syntax, reallocated ? BindingErrors.ConstantObjectAsVar : BindingErrors.LeftSideCannotBeAssigned);
            else if (pointer.TypeKind != TypeKind.Pointer) Wrong(index);
        }

        switch (intrinsic)
        {
            // Concat of dynamic arrays (ConcatArrayType), each argument checked as dcc64 37.0 checks it (TO-DO-PAS "Native
            // Pascal: Concat of Dynamic Arrays"): one of the joined type, or a bracketed list of its elements (E2010 'Integer'
            // and 'Char' for another element; a list with a range E2008, Concat([1..2], [3]), Concat(A, [1..2])); another named
            // type's array E2010 'TInts' and 'TArray<Integer>', a string E2010 'string' and 'TInts', anything else E2008,
            // another array beside an array type of no name too. An array dcc64 takes as the joined type's, as + takes it
            // (OneDynamicArrayType), is one: a TArray<Int64> beside a TArray<NativeInt>, an array of Int64 or a TMy<Int64>
            // (TypeRelations.SameDynamicArray; TO-DO-PAS "Native Pascal: Concat of a TArray<NativeInt> and a TArray<Int64>").
            case Intrinsic.Concat when ConcatArrayType(arguments, call) is { } joined:
                for (int i = 0; i < arguments.Count; i++)
                {
                    ReleaseThrough(arguments, i);
                    var argument = arguments[i];
                    if (argument.Info.IsError) continue;
                    if (argument.Elements is not null)
                    {
                        if (argument.Syntax is SetConstructorSyntax ranged && HasRange(ranged)) Wrong(i);
                        else if (WrongListElement(joined, argument) is { } wrong)
                            ReportArgument(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(wrong.Element), WrongListItemName(joined, argument, wrong.Item)));
                        else if (TypeRelations.Root(joined).ElementType is { } joinedElement) CheckListElementRanges(argument, joinedElement);
                        continue;
                    }
                    if (IsUnknownType(argument.Info.Type) || OneDynamicArrayType(joined, argument.Info.Type!)) continue;
                    var given = argument.Info.Type!;
                    var kind = TypeRelations.Root(given).TypeKind;
                    if (kind == TypeKind.String)
                        ReportArgument(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, ValueTypeName(argument.Syntax, argument.Info), TypeRelations.MessageName(joined)));
                    else if (kind == TypeKind.DynamicArray && joined.Name.Length > 0)
                        ReportArgument(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(joined), TypeRelations.MessageName(given)));
                    else Wrong(i);
                }
                break;
            // Addr((Q)) of a routine's name in parentheses, its call as @(Q) is (ParenthesizedRoutineError).
            case Intrinsic.Addr when arguments.Count == 1 && ParenthesizedRoutineError(arguments[0].Syntax, arguments[0].Info) is { } called:
                Report(arguments[0].Syntax, called);
                break;
            // Addr(O.Method), E2036 as @O.Method is (MethodNamedThroughValue).
            case Intrinsic.Addr when arguments.Count == 1 && MethodNamedThroughValue(arguments[0].Syntax, arguments[0].Info):
                ReportArgument(arguments[0].Syntax, BindingErrors.VariableRequired);
                break;
            // Addr(Eof), Addr(Pi), Addr(Fail), as @Eof is (SystemRoutineAddressError).
            case Intrinsic.Addr when arguments.Count == 1 && SystemRoutineAddressError(arguments[0].Syntax, arguments[0].Info) is { } systemError:
                ReportArgument(arguments[0].Syntax, systemError);
                break;
            // TypeOf of an object type with a table of virtual methods or of its value (Binder.Objects.cs): E2082 for one without,
            // E2019 for another type, as dcc64 37.0 reports them.
            // TypeOf(X) of an untyped parameter's value E2019 too (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses
            // Refused by the Binder, as dcc64", its probes).
            // E2019 at the argument, dcc64's reading after the call, where an error on the call's pointer is then left out within
            // 10 columns, counted (TypeInfoRefused).
            case Intrinsic.TypeOf when arguments.Count == 1 && IsUntypedValue(arguments[0].Info):
                TypeInfoRefused(call, arguments[0].Syntax, BindingErrors.ObjectTypeRequired);
                break;
            case Intrinsic.TypeOf when root is not null:
                if (!root.IsObject) TypeInfoRefused(call, arguments[0].Syntax, BindingErrors.ObjectTypeRequired);
                else if (TypeLayout.TableOf(root) is null) Report(arguments[0].Syntax, BindingErrors.TypeOfWithoutTable);
                break;
            // Inc and Dec of a variable of an ordinal type or a typed pointer, as dcc64 37.0 reports others (TO-DO-PAS "Native
            // Pascal: A System Routine's Arguments Checked Past One in Error", its probes): a real's or a string's E2064, an
            // object's or a record's E2015, an untyped pointer's E2001, any other's E2008. Of a variant, V := V + N (TO-DO-PAS
            // "Native Pascal: Inc and Dec of a Variant"): an amount of any type a variant takes, E2008 for another (nil, a
            // pointer, a record, an object), as dcc64 37.0 reports it.
            case Intrinsic.Inc or Intrinsic.Dec:
                if (!Variable(0)) return;
                // Of the variable of a for or a for-in loop around it: E2081, as an assignment's (LoopVariableNamed).
                if (LoopVariableNamed(arguments[0].Syntax, out bool captured) is { } loopName)
                {
                    if (captured) ReportArgument(arguments[0].Syntax, BindingErrors.LeftSideCannotBeAssigned);
                    else ReportArgument(arguments[0].Syntax, (s, t) => BindingErrors.ForVariableAssigned(s, t, loopName));
                    return;
                }
                if (root is { TypeKind: TypeKind.Variant })
                {
                    ReleaseThrough(arguments, arguments.Count - 1);
                    if (arguments.Count == 2 && KnownType(arguments, 1) is { } amount && !TypeRelations.IsAssignable(type!, amount)) Wrong(1);
                }
                else if (root is not null && !IsOrdinalType(type) && root is not { TypeKind: TypeKind.Pointer, ElementType: not null })
                {
                    if (root.TypeKind is TypeKind.Real or TypeKind.String) ReportArgument(arguments[0].Syntax, BindingErrors.LeftSideCannotBeAssigned);
                    else if (root.TypeKind is TypeKind.Class or TypeKind.Record) ReportArgument(arguments[0].Syntax, BindingErrors.OperatorNotApplicable);
                    else if (root.TypeKind == TypeKind.Pointer) ReportArgument(arguments[0].Syntax, BindingErrors.OrdinalTypeRequired);
                    else Wrong(0);
                }
                else if (arguments.Count == 2 && !Integer(1)) Wrong(1);
                break;
            // Copy of a string, a character, a dynamic array, an array of characters (E2008 for others), from an index, of a
            // count, integers (E2008); a string's, a character's or an array of characters' of both (E2035 for Copy(S) alone),
            // a dynamic array's of either or neither, as dcc64 37.0 reports them.
            case Intrinsic.Copy:
                ReleaseThrough(arguments, 0);
                if (root is not null && !CopiedKind(root)) Wrong(0);
                for (int i = 1; i < arguments.Count; i++)
                    if (!Integer(i)) Wrong(i);
                // Copy(1) of no value Copy takes E2035 too, left out after its E2008 but counted (ReportNotEnough).
                if (root is not null && arguments.Count == 1
                    && (root.TypeKind is TypeKind.String or TypeKind.Char || TypeRelations.CharArrayElement(root) is not null || !CopiedKind(root)))
                    ReportNotEnough(intrinsic, name, 1);
                break;
            // Pos(SubStr, S, Offset) of strings or characters and an integer or a Variant (PosFits), else E2250 at its closing
            // parenthesis, as dcc64 37.0 reports it of its System's overloaded Pos, then its arguments checked against the
            // first overload (PosAgainstShortString); an argument in error takes anything.
            case Intrinsic.Pos:
                ReleaseThrough(arguments, arguments.Count - 1);
                if (!PosFits(arguments))
                {
                    ReportCall(name, (s, t) => BindingErrors.NoOverload(s, t, name.ValueText));
                    PosAgainstShortString(arguments, name);
                }
                else PosConversions(arguments, name);
                break;
            // Delete(S, Index, Count) of a string or a dynamic array (E2008 for others), integers (E2008), S a variable (E2197).
            case Intrinsic.Delete:
            {
                ReleaseThrough(arguments, 0);
                // A variable of a type Delete does not take: its E2008 alone, no E2197 for it (Delete(5, 1, 1); TO-DO-PAS "Native
                // Pascal: A System Routine's Extra Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes).
                bool refusedText = root is not null && root.TypeKind is not (TypeKind.String or TypeKind.DynamicArray)
                    && !(root.TypeKind == TypeKind.Char && arguments[0].Info.IsConstant);
                if (refusedText) Wrong(0);
                for (int i = 1; i < arguments.Count; i++)
                    if (!Integer(i)) Wrong(i);
                if (!refusedText) Writable(0);
                break;
            }
            // Initialize(V), Finalize(V, Count): V a variable (E2197), as dcc64 37.0 reports it once it has read V, at the call's
            // closing parenthesis or at the comma before the count (the name, or that token where it is on a later line), then
            // the count an integer (E2008), before the hint of a type that needs neither (HintNoInitialize; TO-DO-PAS "Native
            // Pascal: H2243 for Initialize(I) Named With Its Parentheses, as dcc64", its probes: Initialize((I)), a variable in
            // parentheses too, Initialize(I + 1), Initialize(nil), Finalize(S) of a const parameter, Initialize(OA) of a const
            // open array; TO-DO-PAS "Native Pascal: Initialize and Finalize With a Count, as dcc64", its probes: a count's
            // character, real, Boolean, enumeration, pointer, Variant or nil, its E2008 left out within 10 columns of the comma's
            // E2197, as dcc64's flood control does).
            case Intrinsic.Initialize or Intrinsic.Finalize:
                ReleaseThrough(arguments, 0);
                if (!arguments[0].Info.IsError && (arguments[0].Syntax is ParenthesizedExpressionSyntax || !partial && !IsWritable(arguments[0].Syntax, arguments[0].Info)))
                {
                    if (arguments.Count == 1 || TokenAfter(arguments[0].Syntax) is not { } comma) ReportCall(name, BindingErrors.ConstantObjectAsVar);
                    else
                    {
                        var saved = reading;
                        reading = At(comma);
                        if (LineOf(comma) > LineOf(name)) Report(comma, BindingErrors.ConstantObjectAsVar);
                        else Report(name, BindingErrors.ConstantObjectAsVar);
                        reading = saved;
                    }
                }
                if (arguments.Count > 1 && !Integer(1)) Wrong(1);
                break;
            // Insert(Source, Dest, Index): Dest a string, of a string's or a character's Source (E2008 for others, at Dest), or a
            // dynamic array, of a dynamic array of its own type, of a value of its element type (one element, marked for the
            // lowering) or of a bracketed list (InsertedList), E2010 for another; Index an integer (E2008); Dest a variable
            // (E2197).
            case Intrinsic.Insert:
            {
                ReleaseThrough(arguments, 1);
                // A Dest of a type Insert does not take: its E2008 alone, no E2197 for it (Insert(S, 5, 1), Insert(S, Length(S),
                // 1); TO-DO-PAS "Native Pascal: A System Routine's Extra Argument Inside Another's and a Call Ended at a Bracket,
                // as dcc64", its probes).
                bool refusedDest = false;
                if (KnownType(arguments, 1) is { } destination)
                {
                    var dest = TypeRelations.Root(destination);
                    var source = KnownType(arguments, 0);
                    // A character's constant ('b') is a string's to dcc64 here: E2197 alone. A bracketed list (bound element by
                    // element, BindInvocation) is no text.
                    if (dest.TypeKind == TypeKind.String || dest.TypeKind == TypeKind.Char && arguments[1].Info.IsConstant)
                    {
                        if (arguments[0].Elements is not null || source is not null && !TypeRelations.IsTextual(source)) Wrong(1);
                    }
                    else if (dest.TypeKind == TypeKind.DynamicArray)
                    {
                        if (WithoutParentheses(arguments[0].Syntax) is SetConstructorSyntax list)
                        {
                            if (dest.ElementType is { } element) InsertedList(arguments, list, destination, element);
                        }
                        // A dynamic array of Dest's type: its elements; else a value of the element type, nil too: one element, an
                        // array of an array of arrays (Insert(Row, N, 0)), a Variant of an array of Variants, as dcc64 37.0
                        // inserts them (TO-DO-PAS "Native Pascal: Insert of One Array Into an Array of Arrays", its probes:
                        // Insert(VA, V, 0) of two arrays of Variants their elements, Insert(nil, A, 0) of an array of Integer
                        // E2010 'Pointer').
                        else if (source is not null && dest.ElementType is { } elementType
                            && !(TypeRelations.Root(source).TypeKind == TypeKind.DynamicArray && TypeRelations.IsAssignable(destination, source)))
                        {
                            if (TypeRelations.IsAssignable(elementType, source)) compilation.MarkInsertedElement(arguments[0].Syntax);
                            else
                            {
                                // The two named as dcc64 37.0 names them: a value's by ValueTypeName ('Double' of 1.5, 'Int64' of a
                                // NativeInt), an array of no name by MessageName ('array[0..1] of Integer', 'array of Int64' of an
                                // array of NativeInt; TO-DO-PAS "Native Pascal: Insert's E2010 for a Real List and a Static Array").
                                // Two types of one name (two anonymous arrays of Integer declared apart, an array[-3..-2] of Integer
                                // and an array of Integer): E2008, as dcc64's.
                                string from = ValueTypeName(arguments[0].Syntax, arguments[0].Info), to = TypeRelations.MessageName(destination);
                                ReportArgument(arguments[1].Syntax, (s, t) => from == to ? BindingErrors.IncompatibleTypesPlain(s, t) : BindingErrors.IncompatibleTypes(s, t, from, to));
                            }
                        }
                    }
                    else
                    {
                        // Source then checked as a string's, as dcc64 37.0 checks it: one that is no text a second E2008, left
                        // out there and counted, a short or a byte string W1057 to 'string' after it (TO-DO-PAS "Native Pascal:
                        // Errors Counted Toward the Limit Where a System Routine Checks a Name or a Statement Word Follows a
                        // Bracket, as dcc64", its probes: Insert(J, I, 1) and Insert(Length(S, I), S, 1) in each of many
                        // routines, Insert(AStr, I, 1)).
                        bool noText = arguments[0].Elements is not null || source is not null && !TypeRelations.IsTextual(source);
                        ReportArgument(arguments[1].Syntax, (s, t) =>
                        {
                            if (noText) moreErrors[(s, t.Start, "E2008")] = 1;
                            return BindingErrors.IncompatibleTypesPlain(s, t);
                        });
                        if (!noText && source is not null && !arguments[0].Info.IsConstant && TypeRelations.Root(source) is { TypeKind: TypeKind.String } text
                            && (text.MaxLength is not null || TypeRelations.IsByteString(text)))
                        {
                            string from = text.MaxLength is not null ? "AnsiString" : TypeRelations.MessageName(source);
                            ReportArgument(arguments[1].Syntax, (s, span) => BindingErrors.ImplicitStringCast(s, span, from, "string"));
                        }
                        refusedDest = true;
                    }
                }
                if (arguments.Count > 2 && !Integer(2)) Wrong(2);
                if (!refusedDest) Writable(1);
                break;
            }
            // SetLength of a string or a dynamic array (E2008 for another value, first), a variable (E2197 for a constant, E2064
            // for another value), and integers (E2008), as dcc64 37.0 checks them (its probes: SetLength(1, 2) E2008,
            // SetLength('abc', 2) E2197).
            case Intrinsic.SetLength:
                ReleaseThrough(arguments, 0);
                if (root is not null && root.TypeKind is not (TypeKind.String or TypeKind.DynamicArray)) Wrong(0);
                else if (arguments[0].Info.IsConstant) ReportArgument(arguments[0].Syntax, BindingErrors.ConstantObjectAsVar);
                else if (!Variable(0)) return;
                for (int i = 1; i < arguments.Count; i++)
                    if (!Integer(i)) { Wrong(i); break; }
                break;
            // Include and Exclude of a set's variable (E2008 for another value, first; IncludeOfNoSet) and an element of the set's
            // element type (E2010).
            case Intrinsic.Include or Intrinsic.Exclude:
                ReleaseThrough(arguments, 0);
                // An untyped parameter's value is no set either, as the call ended at its comma reads it (UntypedArgument).
                if (root is not null && root.TypeKind != TypeKind.Set || IsUntypedValue(arguments[0].Info))
                {
                    Wrong(0);
                    IncludeOfNoSet(call);
                }
                else if (!Variable(0)) return;
                else if (root?.ElementType is { } element && KnownType(arguments, 1) is { } item && !TypeRelations.AreCompatible(element, item))
                    ReportArgument(arguments[1].Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(element), TypeRelations.MessageName(item)));
                // Include(S, #300) of a set of AnsiChar: the AnsiChar the WideChar narrows to, 'I' with W1061 (NarrowToAnsiChar).
                else if (root?.ElementType is { } narrowedTo && arguments.Count > 1) NarrowToAnsiChar(arguments[1].Syntax, narrowedTo, arguments[1].Info);
                break;
            // Ord, Succ and Pred of an ordinal, Succ and Pred of a pointer too, Ord of a record its class operator Implicit
            // converts (OrdRecordType); of anything else E2008, a Variant's too, as dcc64 37.0 reports it (TO-DO-PAS "Native
            // Pascal: E2008 for Ord of a Variant").
            case Intrinsic.Ord or Intrinsic.Succ or Intrinsic.Pred:
                if (root is not null && !IsOrdinalType(type) && !(intrinsic != Intrinsic.Ord && root is { TypeKind: TypeKind.Pointer })
                    && !(intrinsic == Intrinsic.Ord && OrdRecordType(type) is not null)) Wrong(0);
                break;
            case Intrinsic.Chr or Intrinsic.Odd or Intrinsic.Halt:
                if (arguments.Count == 1 && !Integer(0)) Wrong(0);
                break;
            // RunError(Code) of an integer (E2008 for another value), a Byte's to dcc64 37.0: a constant beyond it W1012, as
            // the argument of a Byte parameter (TO-DO-PAS "Native Pascal: RunError Without an Argument"; ArgumentRange); the
            // lowering cuts it to a Byte.
            case Intrinsic.RunError when arguments.Count == 1:
                if (!Integer(0)) Wrong(0);
                else if (arguments[0].Info is { IsConstant: true } code && OrdinalOf(code.Value) is { } ordinal && (ordinal < 0 || ordinal > 255))
                    ReportArgument(arguments[0].Syntax, BindingErrors.ArgumentViolatesSubrange);
                break;
            // GetDir(D, S) of an integer drive and a variable of any string type, as dcc64 37.0 checks them (TO-DO-PAS "Native
            // Pascal: System Routines npas Lacks"): another drive E2008; a string constant or an array of characters given for
            // the folder E2197, at the call's end, any other value E2008.
            case Intrinsic.GetDir:
            {
                if (!Integer(0)) Wrong(0);
                if (arguments.Count < 2) break;
                ReleaseThrough(arguments, 1);
                if (arguments[1].Info.IsError || KnownType(arguments, 1) is not { } folder) break;
                var folderRoot = TypeRelations.Root(folder);
                if (folderRoot.TypeKind != TypeKind.String && TypeRelations.CharArrayElement(folderRoot) is null) Wrong(1);
                else if (folderRoot.TypeKind != TypeKind.String || !IsWritable(arguments[1].Syntax, arguments[1].Info))
                    ReportCall(name, BindingErrors.ConstantObjectAsVar);
                break;
            }
            // Truncate of a typed or an untyped file, SeekEof and SeekEoln of a text file, SetTextBuf(F, Buf, Size) of a text
            // file, any variable and an integer, each other value E2008, a buffer that is no variable E2036, as dcc64 37.0
            // reports them (TO-DO-PAS "Native Pascal: System Routines npas Lacks").
            case Intrinsic.Truncate:
                if (root is not null && (root.TypeKind != TypeKind.File || IsTextFile(root))) Wrong(0);
                break;
            case Intrinsic.SeekEof or Intrinsic.SeekEoln when arguments.Count == 1:
                if (root is not null && !IsTextFile(root)) Wrong(0);
                break;
            case Intrinsic.SetTextBuf:
                if (root is not null && !IsTextFile(root)) Wrong(0);
                if (arguments.Count < 2) break;
                ReleaseThrough(arguments, 1);
                if (!arguments[1].Info.IsError && !IsWritable(arguments[1].Syntax, arguments[1].Info))
                    ReportArgument(arguments[1].Syntax, BindingErrors.VariableRequired);
                if (arguments.Count == 3 && !Integer(2)) Wrong(2);
                break;
            // FilePos and FileSize of a file of any kind, a const parameter's too (no variable is wanted), else E2008, as dcc64
            // 37.0 reports it (TO-DO-PAS "Native Pascal: FilePos and FileSize of a const File Parameter").
            case Intrinsic.FilePos or Intrinsic.FileSize:
                if (root is not null && root.TypeKind != TypeKind.File) Wrong(0);
                break;
            // Length of its own call of an argument it refuses (LengthRefused) E2008 too, as dcc64 37.0 reports it (TO-DO-PAS
            // "Native Pascal: Errors Counted Toward the Limit Where a System Routine Checks a Name or a Statement Word Follows a
            // Bracket, as dcc64", its probes: I := Length(Length(J)) and I := Length(Length(Foo)) E2008 at each parenthesis).
            case Intrinsic.Length:
                if (root is not null && !LengthTakes(root) || arguments.Count == 1 && arguments[0].Info.Type == lengthRefusedType) Wrong(0);
                break;
            // Eof of a file of any kind, Eoln of a text file (as SeekEof and SeekEoln above), each other value E2008 (an untyped
            // file's to Eoln too), as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: System Routines npas Lacks"; TO-DO-PAS "Native
            // Pascal: System Routines' Errors After an Undeclared Name, as dcc64", its probes: Eof(J), Eof(S), Eof(V), Eoln(F)).
            case Intrinsic.Eof when arguments.Count == 1:
                if (root is not null && root.TypeKind != TypeKind.File) Wrong(0);
                break;
            case Intrinsic.Eoln when arguments.Count == 1:
                if (root is not null && !IsTextFile(root)) Wrong(0);
                break;
            // Reset, Rewrite, Close, CloseFile and Erase of a file of any kind, Append of a text file, each other value E2008;
            // Assert of a Boolean and a text (TextArgument); FreeMem and Dispose of a pointer or nil, E2008 for a value of a
            // type that is none (a number, a character, an enumeration, a string, a set, a record, an array, a Variant, a file);
            // UniqueString of a long string's variable, of another value E2250, which dcc64's System declares overloaded; as
            // dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as dcc64",
            // its probes: Reset(J), Close(V), Erase(S), Append(F), Assert(S), Assert(B, 5), FreeMem(S), FreeMem(A), Dispose(S),
            // UniqueString(SS), UniqueString(PC), UniqueString(V); Dispose(P) of an untyped pointer, FreeMem(nil), Assert(B, C)
            // nothing).
            case Intrinsic.Reset or Intrinsic.Rewrite or Intrinsic.Close or Intrinsic.CloseFile or Intrinsic.Erase:
                FileArgument(0, text: true);
                if (intrinsic is Intrinsic.Reset or Intrinsic.Rewrite && arguments.Count > 1 && root is { TypeKind: TypeKind.File }) FileOpenArguments(root);
                break;
            case Intrinsic.Append:
                if (root is not null && !IsTextFile(root)) Wrong(0);
                break;
            case Intrinsic.Assert:
                if (root is not null && root.TypeKind != TypeKind.Boolean) Wrong(0);
                TextArgument(1, warned: false);
                break;
            // Toward its limit of 100 errors (E2226), dcc64 counts Dispose's E2008 as two, UniqueString's E2250 as two, three
            // of a value in parentheses (its probes: Dispose(S), Dispose(J), UniqueString(SS), UniqueString(J) in each of 60
            // lines, E2226 in the 50th; UniqueString((J)) in the 34th).
            case Intrinsic.FreeMem or Intrinsic.Dispose when arguments.Count == 1 || intrinsic == Intrinsic.FreeMem:
                if (root is not null && root.TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Char
                    or TypeKind.Enumeration or TypeKind.String or TypeKind.Set or TypeKind.Record or TypeKind.Array or TypeKind.DynamicArray
                    or TypeKind.Variant or TypeKind.File)
                {
                    ReleaseThrough(arguments, 0);
                    ReportArgument(arguments[0].Syntax, (s, t) =>
                    {
                        if (intrinsic == Intrinsic.Dispose) moreErrors[(s, t.Start, "E2008")] = 1;
                        return BindingErrors.IncompatibleTypesPlain(s, t);
                    });
                }
                break;
            case Intrinsic.UniqueString when root is not null:
                if (root is not { TypeKind: TypeKind.String, MaxLength: null })
                {
                    ReleaseThrough(arguments, 0);
                    int more = arguments[0].Syntax is ParenthesizedExpressionSyntax ? 2 : 1;
                    ReportCall(name, (s, t) =>
                    {
                        moreErrors[(s, t.Start, "E2250")] = more;
                        return BindingErrors.NoOverload(s, t, name.ValueText);
                    });
                }
                break;
            case Intrinsic.Assigned:
                // A routine's name is no variable (E2036), a procedure's call no value (E2008), as dcc64 37.0 reports them
                // (IsRoutineName); @Q and a procedural variable are pointers. A name no scope declares (Undeclared), a refused
                // atomic call too, is E2008 (TO-DO-PAS "Native Pascal: What dcc64 Reports After a Refused Atomic Call on an
                // Object", its probes). dcc64 reads the whole call before it checks the argument: either error where its
                // reading is then, at the token after the call, on that token's line where it is on a later line, wherever
                // the call stands (B := Assigned(1); I := 'a': E2008 alone, the E2010 within 10 columns of the semicolon; a
                // refused atomic call's own E2008 first; TO-DO-PAS "Native Pascal: E2008's Place for Assigned Given a Value
                // It Refuses, as dcc64", its probes).
                if (IsRoutineName(arguments[0].Syntax, arguments[0].Info)) AssignedRefuses(BindingErrors.VariableRequired);
                else if (arguments[0].Info.IsProcedureCall || arguments[0].Info.Type == undeclaredType
                    || root is not null && !TypeRelations.AcceptsNil(root) && root.TypeKind != TypeKind.Variant)
                {
                    ReleaseThrough(arguments, 0);
                    AssignedRefuses(BindingErrors.IncompatibleTypesPlain);
                }
                break;
            case Intrinsic.TypeInfo when !arguments[0].Info.IsError:
                // A type's name (E2133), of a type that has type information (E2134): not a file's, nor an enumeration's
                // whose values are given, as Delphi's. E2134 names the type by the name written (TypeInfoName). E2133 so
                // (TypeInfoRefused).
                if (!arguments[0].Info.IsType) TypeInfoRefused(call, arguments[0].Syntax, BindingErrors.TypeInfoExpectsType);
                // The type, for the lowerer, also where no name refers to it (TypeInfo(string)).
                else if (type is not null && compilation.GetSymbol(arguments[0].Syntax) is null) compilation.Reference(arguments[0].Syntax, type);
                if (arguments[0].Info.IsType && type is not null && (root!.TypeKind == TypeKind.File || root.EnumMembers.Any(member => member.ValueSyntax is not null)))
                    ReportArgument(arguments[0].Syntax, (s, t) => BindingErrors.NoTypeInfo(s, t, TypeInfoName(arguments[0].Syntax, type)));
                break;
            case Intrinsic.GetTypeKind or Intrinsic.IsManagedType or Intrinsic.HasWeakRef when !arguments[0].Info.IsError:
                // A type's name, kept for the lowerer also where no name refers to it (TO-DO-PAS "Native Pascal: The
                // Run-Time Library"), or a value, of its type, an untyped parameter's of none, as dcc64 37.0 takes it
                // (IsManagedType(S), IsManagedType(5); Lowerer.TypeInfo.cs' TypeConstant; TO-DO-PAS "Native Pascal:
                // Default of a Value and IsManagedType of a Variable, as dcc64", its probes); a binary operation there
                // FoldIntrinsic's E2029.
                if (arguments[0].Info.IsType && type is not null && compilation.GetSymbol(arguments[0].Syntax) is null)
                    compilation.Reference(arguments[0].Syntax, type);
                break;
            case Intrinsic.Default when !arguments[0].Info.IsError && !arguments[0].Info.IsType:
                // A value, not a type's name (Default(I), Default(5), Default(X) of an untyped parameter's): E2537 at
                // it, as dcc64 37.0 reports it, but where its parenthesis is missing, the parser's error, a binary
                // operation's forced there too (FoldIntrinsic; TO-DO-PAS "Native Pascal: Default of a Value and
                // IsManagedType of a Variable, as dcc64", its probes).
                // Toward the limit of 100 errors (E2226), dcc64 counts it as two (TO-DO-PAS "Native Pascal: System Routines'
                // Errors After an Undeclared Name, as dcc64", its probes: I := Default(J), I := Default((J)) and I :=
                // Default(Foo) in each of 60 lines, E2226 in the 50th).
                if (call is not InvocationExpressionSyntax { Arguments.CloseParen.IsMissing: true })
                    ReportArgument(arguments[0].Syntax, (s, t) =>
                    {
                        moreErrors[(s, t.Start, "E2537")] = 1;
                        return BindingErrors.DefaultExpectsType(s, t);
                    });
                break;
            case Intrinsic.Write or Intrinsic.WriteLn:
                // To a typed file, each value is one of the file's element type (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn").
                if (root is { TypeKind: TypeKind.File, ElementType: { } recordType })
                {
                    for (int i = 1; i < arguments.Count; i++)
                    {
                        ReleaseThrough(arguments, i);
                        // An untyped parameter's value: E2010 naming the element type, as Read's (UntypedElement).
                        if (IsUntypedParameterValue(arguments[i])) UntypedElement(recordType, arguments[i].Syntax);
                        else if (!arguments[i].Info.IsError) CheckValueFor(recordType, arguments[i].Info, arguments[i].Syntax);
                    }
                    break;
                }
                for (int i = 0; i < arguments.Count; i++)
                {
                    ReleaseThrough(arguments, i);
                    bool illegal;
                    // A value of a type parameter, of any constraints: E2054, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal:
                    // E2054 for Writeln of a Value of an Unconstrained Type Parameter", its probes: Write(X), Write(X:5)).
                    if (arguments[i].Info is { IsType: false, IsError: false, Type.TypeKind: TypeKind.TypeParameter }) illegal = true;
                    // An untyped parameter's value, in its routine or a routine nested in it: E2054, as dcc64 37.0 reports it
                    // (TO-DO-PAS "Native Pascal: E2054 for Write of an Untyped Parameter, as dcc64", its probes: Write(X),
                    // WriteLn(X), WriteLn(F, X), Write(X:5), WriteLn('a', X, 'b') of a var, const or out one).
                    else if (arguments[i].Info is { IsType: false, IsError: false, Type: null, Symbol: ParameterSymbol { Type: null } }) illegal = true;
                    // Length's call of an argument it refuses (LengthRefused): E2054, as dcc64 37.0 reports it (TO-DO-PAS "Native
                    // Pascal: Errors Counted Toward the Limit Where a System Routine Checks a Name or a Statement Word Follows a
                    // Bracket, as dcc64", its probes: WriteLn(Length(I)), Write(S, Length(I)) E2054 at the token after it).
                    else if (arguments[i].Info.Type == lengthRefusedType) illegal = true;
                    else if (KnownType(arguments, i) is not { } written || arguments[i].Info.IsType) illegal = false;
                    else
                    {
                        var kind = TypeRelations.Root(written);
                        // An array of characters from 0, an open one too (TO-DO-PAS "Native Pascal: An Open Array of Characters
                        // Given to a String, as dcc64": WriteLn(A)). A precision specifier (X:0:1) is only for a real type, as
                        // dcc64 37.0 checks it (E2054 for an integer, string, Char, Boolean or Variant).
                        bool hasPrecision = arguments[i].Syntax.Parent is ArgumentSyntax { Precision: not null };
                        bool writable = hasPrecision ? kind.TypeKind == TypeKind.Real
                            : kind.TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Char or TypeKind.String
                                or TypeKind.Variant || kind is { TypeKind: TypeKind.Pointer, ElementType.TypeKind: TypeKind.Char }
                                || (TypeRelations.ZeroBasedCharElement(kind) ?? TypeRelations.OpenCharElement(kind)) is not null;
                        illegal = !writable && !(i == 0 && !hasPrecision && kind.TypeKind == TypeKind.File);
                    }
                    if (!illegal) continue;
                    // The last argument where the call's parenthesis is missing: E2054 alone, the parser's error there not
                    // reported (QuietCallClose), which dcc64 37.0 counts all the same (its probes: WriteLn(P, R; two E2054,
                    // WriteLn(P,   1; E2054, then "',' or ')' expected").
                    var quietAt = i == arguments.Count - 1 ? QuietCallClose(call) : null;
                    ReportArgument(arguments[i].Syntax, BindingErrors.IllegalWriteType);
                    if (quietAt is not null) CountAt(AsterErrors.Expected(quietAt.Source, quietAt.Span, "',' or ')'", DescribeToken(quietAt)), 1);
                }
                break;
            case Intrinsic.Str when arguments.Count == 2 && (arguments[0].Info is { IsType: false, IsError: false, Type.TypeKind: TypeKind.TypeParameter }
                || IsUntypedParameterValue(arguments[0])):
                // A value of a type parameter: E2008, then the text Str makes given to its string variable (WarnStrText), as
                // dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2054 for Writeln of a Value of an Unconstrained Type
                // Parameter", its probes: Str(X, S), Str(X:5, S); Str(X, SS) of a short string); Str(X:5:2, S) of a precision
                // E2008 alone, after which dcc64 reports nothing more in the routine (silentToRoutineEnd; TO-DO-PAS "Native
                // Pascal: W1057 for Str Into a string or a WideString, and the Errors After Str of a Width and Precision").
                // An untyped parameter's value so too (TO-DO-PAS "Native Pascal: E2055 and E2008 for ReadLn and Str of an
                // Untyped Parameter, as dcc64", its probes of each form). At the width's colon where it has one (WrongStrValue).
                WrongStrValue();
                ReleaseThrough(arguments, 1);
                if (arguments[0].Syntax.Parent is ArgumentSyntax { Precision: not null } precise)
                {
                    StrPrecisionText(call, precise, arguments[1]);
                    silentToRoutineEnd = true;
                }
                else WarnStrText(call, arguments[1]);
                break;
            // Str(X, S) of a number's or a Variant's value (E2008 for another), into a string's variable (StrText), as dcc64 37.0
            // checks them (TO-DO-PAS "Native Pascal: Item 38's Older Cases and the Arguments Checked Before E2035, as dcc64", its
            // probes of each kind of value in each place); S not checked before an E2035 (Str(J)); an untyped parameter's value
            // or a type parameter's E2008 (Str(X) before its E2035, which dcc64 leaves out there), Length's call of an argument
            // it refuses too (LengthRefused; Str(Length(Foo), S) E2008 twice).
            case Intrinsic.Str:
                ReleaseThrough(arguments, 0);
                if (!arguments[0].Info.IsError && KnownType(arguments) is { } strValue
                    && TypeRelations.Root(strValue).TypeKind is not (TypeKind.Integer or TypeKind.Real or TypeKind.Variant)
                    || IsUntypedParameterValue(arguments[0]) || arguments[0].Info is { IsType: false, IsError: false, Type.TypeKind: TypeKind.TypeParameter }
                    || arguments[0].Info.Type == lengthRefusedType)
                    WrongStrValue();
                if (partial || arguments.Count < 2) break;
                ReleaseThrough(arguments, 1);
                StrText(call, arguments[1]);
                break;
            // Val(S, V, Code): S a text (TextArgument, warned of), V an integer's or a real's variable (E2064 for a constant, E2008
            // for another value), Code an Integer's variable (IntegerVariable), as dcc64 37.0 checks them (TO-DO-PAS "Native
            // Pascal: Item 38's Older Cases and the Arguments Checked Before E2035, as dcc64", its probes of each kind of value
            // in each place: Val(1, J, C) and Val(S, S, C) E2008, Val(S, 1, C) E2064, Val(S, J, B) of a Byte E2008); an untyped
            // parameter's value as V or Code E2008 (Val(S, X) before its E2035).
            case Intrinsic.Val:
                TextArgument(0, warned: true);
                if (arguments.Count > 1)
                {
                    ReleaseThrough(arguments, 1);
                    if (IsUntypedParameterValue(arguments[1])) Wrong(1);
                    else if (!arguments[1].Info.IsError && KnownType(arguments, 1) is { } number)
                    {
                        if (TypeRelations.Root(number).TypeKind is not (TypeKind.Integer or TypeKind.Real)) Wrong(1);
                        else if (!IsWritable(arguments[1].Syntax, arguments[1].Info))
                            ReportArgument(arguments[1].Syntax, BindingErrors.LeftSideCannotBeAssigned);
                    }
                }
                IntegerVariable(2);
                break;
            // SetString(S, Buffer, Len): S a long string's variable (E2197 for a string constant, a character, a character pointer
            // or array, a Variant; E2008 for a short string or another value), Buffer a character pointer or array or nil, Len an
            // integer (E2008 for another), as dcc64 37.0 checks them (its probes).
            case Intrinsic.SetString:
                ReleaseThrough(arguments, 0);
                if (!arguments[0].Info.IsError && root is not null)
                {
                    bool longString = root is { TypeKind: TypeKind.String, MaxLength: null };
                    if (!longString && root.TypeKind is not (TypeKind.Char or TypeKind.Variant) && TypeRelations.CharPointerElement(root) is null
                        && TypeRelations.CharArrayElement(root) is null)
                        Wrong(0);
                    else if (!longString || arguments[0].Info.IsConstant || !IsWritable(arguments[0].Syntax, arguments[0].Info))
                        ConstantAsUntypedVar(arguments[0].Syntax);
                }
                if (arguments.Count > 1)
                {
                    ReleaseThrough(arguments, 1);
                    if (!arguments[1].Info.IsError && KnownType(arguments, 1) is { } buffer && TypeRelations.Root(buffer) is var bufferRoot
                        && bufferRoot.TypeKind != TypeKind.Nil && TypeRelations.CharPointerElement(bufferRoot) is null
                        && TypeRelations.TextArrayElement(bufferRoot) is null)
                        Wrong(1);
                }
                IntegerGiven(2);
                break;
            // AssignFile(F, Name) and Rename(F, Name) of a file of any type (E2008 for another value) and a text (TextArgument;
            // AssignFile's warned of, Rename's not), as dcc64 37.0 checks them (its probes).
            case Intrinsic.AssignFile or Intrinsic.Assign or Intrinsic.Rename:
                FileArgument(0, text: true);
                TextArgument(1, warned: intrinsic != Intrinsic.Rename);
                break;
            // Seek(F, N) of a typed or an untyped file (E2008 for a text file or another value) and an integer (E2008).
            case Intrinsic.Seek:
                FileArgument(0, text: false);
                IntegerGiven(1);
                break;
            // BlockRead(F, Buf, Count, Result) and BlockWrite of a typed or an untyped file (E2008 for a text file or another
            // value), a buffer BlockRead writes (UntypedVar: E2197) or BlockWrite reads (UntypedConst: E2036), an integer count
            // (E2008) and an Integer's variable for the count read (IntegerVariable), as dcc64 37.0 checks them (its probes).
            case Intrinsic.BlockRead or Intrinsic.BlockWrite:
                FileArgument(0, text: false);
                if (intrinsic == Intrinsic.BlockRead) UntypedVar(1);
                else UntypedConst(1);
                IntegerGiven(2);
                IntegerVariable(3);
                break;
            // GetMem(P, Size) and ReallocMem(P, Size) of a pointer's variable (PointerVariable) and an integer (E2008).
            case Intrinsic.GetMem or Intrinsic.ReallocMem:
                PointerVariable(0, reallocated: intrinsic == Intrinsic.ReallocMem);
                IntegerGiven(1);
                break;
            // FillChar(X, Count, Value) of a variable (UntypedVar), an integer (E2008) and an ordinal value (E2008 for another:
            // a string, a real, a pointer, a Variant), as dcc64 37.0 checks them (its probes).
            case Intrinsic.FillChar:
                UntypedVar(0);
                IntegerGiven(1);
                if (arguments.Count > 2)
                {
                    ReleaseThrough(arguments, 2);
                    if (!arguments[2].Info.IsError && KnownType(arguments, 2) is { } filler && !IsOrdinalType(filler)) Wrong(2);
                }
                break;
            // Move(Source, Dest, Count): Source a place or a string constant (UntypedConst: E2036), Dest a variable (UntypedVar:
            // E2197), Count an Int64's value, as an ordinary parameter of that type takes it (E2010 'Int64' and the value's type),
            // as dcc64 37.0 checks them (its probes).
            case Intrinsic.Move:
                UntypedConst(0);
                UntypedVar(1);
                if (arguments.Count > 2)
                {
                    ReleaseThrough(arguments, 2);
                    if (!arguments[2].Info.IsError) CheckArgumentValue(Types.Int64, arguments[2].Info, arguments[2].Syntax);
                }
                break;
            case Intrinsic.Read or Intrinsic.ReadLn:
                // Each argument after a file a variable's place (E2064). An untyped parameter's value, after a text file or
                // none, E2055 at the token after it once it is known a variable, each one (a const one E2064, as before); after
                // a typed file E2010 naming the file's element type, before E2064, as dcc64 37.0 reports them (TO-DO-PAS
                // "Native Pascal: E2055 and E2008 for ReadLn and Str of an Untyped Parameter, as dcc64", its probes: ReadLn(X),
                // Read(X), ReadLn(F, X), ReadLn(N, X, S), ReadLn(X, Y) over two lines two errors, Read(FI, X)). A variable of a
                // type they do not read after a text file or none, E2055 so: of a type that is no integer, real, character or
                // string type, nor an array of characters from 0 or an open one (a pointer, PChar too, a record, an object, a
                // class, an interface, a class reference, another array, a set, an enumeration, a Boolean, a Variant); a
                // procedural variable, which they call, E2064; the last where the call's parenthesis is missing E2055 alone,
                // the parser's error there not reported, as Write's E2054 (QuietCallClose), as dcc64 37.0 reports them
                // (TO-DO-PAS "Native Pascal: E2055 for Read and ReadLn of a Pointer or a Record, as dcc64", its probes:
                // ReadLn(P), Read(R), ReadLn(F, P), ReadLn(P;, ReadLn(P, R) one, over two lines two). After a typed file, a
                // variable of another type than its element's E2010 naming both (Read(FI, B) of a file of Integer and a Byte:
                // 'Integer' and 'Byte'), alone where the parenthesis is missing so too.
                bool readsText = root is not { TypeKind: TypeKind.File, ElementType: not null };
                for (int i = root?.TypeKind == TypeKind.File ? 1 : 0; i < arguments.Count; i++)
                {
                    if (root is { TypeKind: TypeKind.File, ElementType: { } element } && IsUntypedParameterValue(arguments[i]))
                    {
                        ReleaseThrough(arguments, i);
                        UntypedElement(element, arguments[i].Syntax);
                        continue;
                    }
                    if (readsText && !arguments[i].Info.IsType && KnownType(arguments, i) is { } called && TypeRelations.Root(called).TypeKind == TypeKind.Procedural)
                    {
                        ReportArgument(arguments[i].Syntax, BindingErrors.LeftSideCannotBeAssigned);
                        return;
                    }
                    if (!Variable(i)) return;
                    var read = arguments[i].Info.IsType ? null : KnownType(arguments, i);
                    var fileElement = readsText ? null : root!.ElementType;
                    bool otherElement = fileElement is not null && read is not null && !TypeRelations.SameType(fileElement, read) && !TypeRelations.IsWin64Identical(fileElement, read);
                    if (!IsUntypedParameterValue(arguments[i]) && !(readsText && UnreadType(arguments, i)) && !otherElement) continue;
                    var quietAt = i == arguments.Count - 1 ? QuietCallClose(call) : null;
                    if (otherElement)
                    {
                        var (elementName, readName) = (TypeRelations.MessageName(fileElement!), TypeRelations.MessageName(read!));
                        ReportArgument(arguments[i].Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, elementName, readName));
                    }
                    else ReportArgument(arguments[i].Syntax, BindingErrors.IllegalReadType);
                    if (quietAt is not null) CountAt(AsterErrors.Expected(quietAt.Source, quietAt.Span, "',' or ')'", DescribeToken(quietAt)), 1);
                }
                break;
            case Intrinsic.Exit when arguments.Count == 1:
                // A value where no function's result takes it, in a procedure, a constructor, a destructor or a program's main
                // block: E2025, as dcc64 37.0 reports it, which reads no value there, the value's own errors left out
                // (Exit(Missing), Exit((H)) of a function H of a parameter: E2025 alone).
                if (scope.Routine is not RoutineSymbol { ReturnType: { } result })
                {
                    arguments[0].Held?.Clear();
                    Report(arguments[0].Syntax, BindingErrors.ProcedureCannotHaveResult);
                }
                else if (!arguments[0].Info.IsError)
                {
                    // The value's own diagnostics before the check's, as dcc64 37.0 reads them (Exit([V, 1, 2, 3]) E2001 alone).
                    Release(arguments[0]);
                    CheckArgumentValue(result, arguments[0].Info, arguments[0].Syntax, called: true);
                }
                break;
            case Intrinsic.Break or Intrinsic.Continue:
                if (loopDepth == 0) Report(call, BindingErrors.BreakOutsideLoop);
                break;
            case Intrinsic.Fail:
                // Only in an old-style object type's constructor's own block, not in a routine nested in it, as dcc64 37.0 has it
                // (E2078); there it leaves the constructor, whose call's value is then nil (Lowerer.Objects.cs).
                if (scope.Routine is not RoutineSymbol { RoutineKind: RoutineKind.Constructor, Container: TypeSymbol { IsObject: true } })
                    Report(call, BindingErrors.FailOutsideObjectConstructor);
                break;
        }
    }

    /// <summary>
    /// A type TypeInfo has no type information for, as E2134 names it: by the name written, as dcc64 37.0 names it ('TE2' of
    /// TE2 = TE, 'TextFile' of System.TextFile, 'file' of System.file and &amp;file, 'TF' of TF = file; TO-DO-PAS "Native
    /// Pascal: System.file as the Untyped File Type", its probes), in the case of the type's own name where it is that name,
    /// and as DisplayName names it where no name is written.
    /// </summary>
    static string TypeInfoName(ExpressionSyntax argument, TypeSymbol type)
    {
        var name = TypeRelations.DisplayName(type);
        var written = WithoutParentheses(argument) switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            MemberAccessExpressionSyntax { Name: IdentifierNameSyntax member } => member.Identifier.ValueText,
            QualifiedNameSyntax { Right: IdentifierNameSyntax right } => right.Identifier.ValueText,
            _ => null,
        };
        return written is null || string.Equals(written, name, StringComparison.OrdinalIgnoreCase) ? name : written;
    }
}
