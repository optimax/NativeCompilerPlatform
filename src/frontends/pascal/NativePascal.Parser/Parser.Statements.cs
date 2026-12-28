// Statements (TO-DO-PAS "Aster: The Parser"). Statements are separated by semicolons, so a list of them holds an empty
// statement after a last semicolon (begin A; end) and before end without one (begin end). An expression followed by := is an
// assignment's target, else the expression is the statement (a call, or a routine named alone). Delphi 10.3's inline var and
// const are statements; try … except … finally … end and exception filters (on E: T when C do) are Native Pascal's.
using System.Collections.Immutable;
using NativePascal.Aster.Syntax;

namespace NativePascal.Aster;

internal sealed partial class Parser
{
    /// <summary>
    /// Whether a token starts a statement; the parser takes at least that token when it parses one. Not asm, which ends the
    /// statements (IsStatementListEnd), its statement refused where one starts (ParseStatement).
    /// </summary>
    static bool CanStartStatement(SyntaxKind kind) => kind is SyntaxKind.BeginKeyword or SyntaxKind.IfKeyword or SyntaxKind.CaseKeyword
        or SyntaxKind.ForKeyword or SyntaxKind.WhileKeyword or SyntaxKind.RepeatKeyword or SyntaxKind.WithKeyword or SyntaxKind.TryKeyword
        or SyntaxKind.RaiseKeyword or SyntaxKind.GotoKeyword or SyntaxKind.VarKeyword or SyntaxKind.ConstKeyword
        || CanStartExpression(kind) && kind is not (SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword);

    /// <summary>
    /// What ends a list of statements: its closing word, or a declaration's (the closing word is missing), or asm, which
    /// dcc64 37.0 for Win64 takes no statement at (ParseStatement): after a statement without a semicolon "'END' expected".
    /// </summary>
    static bool IsStatementListEnd(SyntaxKind kind) => kind is SyntaxKind.EndKeyword or SyntaxKind.UntilKeyword or SyntaxKind.ExceptKeyword
        or SyntaxKind.FinallyKeyword or SyntaxKind.FinalizationKeyword or SyntaxKind.InitializationKeyword
        or SyntaxKind.ImplementationKeyword or SyntaxKind.EndOfFileToken or SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword
        or SyntaxKind.ConstructorKeyword or SyntaxKind.DestructorKeyword or SyntaxKind.ClassKeyword or SyntaxKind.TypeKeyword
        or SyntaxKind.LabelKeyword or SyntaxKind.ResourceStringKeyword or SyntaxKind.ThreadVarKeyword or SyntaxKind.ExportsKeyword
        or SyntaxKind.AsmKeyword;

    /// <summary>
    /// A statement; an empty one where none starts, and at the end of file there dcc64 37.0's "Statement expected" (after
    /// begin, a semicolon, then, do, else, try, except, finally, repeat; TO-DO-PAS "Native Pascal: The End of File Read More
    /// Than Once and Its Messages", its probes), the closing word missing after it without an error of its own.
    /// </summary>
    public StatementSyntax ParseStatement()
    {
        statementDepth++;
        // A case's or a try's statements are no repeat's (inRepeatList), a compound statement's neither (ParseCompound).
        bool outerRepeat = inRepeatList;
        if (Current.Kind is SyntaxKind.CaseKeyword or SyntaxKind.TryKeyword) inRepeatList = false;
        try
        {
            return ParseStatementItself();
        }
        finally
        {
            statementDepth--;
            inRepeatList = outerRepeat;
        }
    }

    /// <summary>How deep the parser is in statements (ParseStatement): a try where an operand should be is a value there (ParsePrimary).</summary>
    int statementDepth;

    /// <summary>A statement (ParseStatement).</summary>
    StatementSyntax ParseStatementItself()
    {
        if (AtStatementsEnd()) return StatementsEndAfterNew();
        switch (Current.Kind)
        {
            case SyntaxKind.BeginKeyword: return ParseCompound();
            case SyntaxKind.IfKeyword: return ParseIf();
            case SyntaxKind.CaseKeyword: return ParseCase();
            case SyntaxKind.ForKeyword: return ParseFor();
            case SyntaxKind.WhileKeyword: return ParseWhile();
            case SyntaxKind.RepeatKeyword: return ParseRepeat();
            case SyntaxKind.WithKeyword: return ParseWith();
            case SyntaxKind.TryKeyword: return ParseTry();
            case SyntaxKind.RaiseKeyword: return ParseRaise();
            case SyntaxKind.GotoKeyword: return ParseGoto();
            case SyntaxKind.VarKeyword: return ParseInlineVar();
            case SyntaxKind.ConstKeyword: return ParseInlineConst();
            case SyntaxKind.AsmKeyword: return RefusedAsm();
            case SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword: return ParseRoutineStatement();
            case SyntaxKind.IdentifierToken or SyntaxKind.IntegerLiteralToken when Peek(1).Kind == SyntaxKind.ColonToken:
            {
                var label = Eat();
                var colon = Eat();
                return new LabeledStatementSyntax(label, colon, ParseStatement());
            }
        }
        if (!CanStartStatement(Current.Kind))
        {
            if (AtEnd) ReportAtEndOfFile("Statement");
            return new EmptyStatementSyntax();
        }
        // A statement's value that an = follows (B = B;, I + 1 = 2;) is dcc64 37.0's "':=' expected but '=' found" there, on
        // an empty skipped trivia before the =, the comparison read on as the statement, which the binder then reports no E2014
        // for (its CheckStatementExpression), the rule for errors close together the binder's, which counts it where it leaves
        // it out (WriteLn(1 then B = B;); not after <, <>, in or is, a value's E2014 (TO-DO-PAS "Native Pascal: A Statement
        // Word After a Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64", its probes).
        var left = ParseBinary(Additive);
        if (At(SyntaxKind.EqualsToken) && left.LastToken() is { IsMissing: false } && !skipPending && index != cutEnd
            && !AtForcedError(out _))
        {
            bool outerFlood = floodByBinder;
            floodByBinder = true;
            var wanted = ReportNear(AsterErrors.Expected(Current.Source, Current.Span, "':='", Describe(Current)));
            floodByBinder = outerFlood;
            tokens[index] = Current.WithLeadingTrivia(Current.LeadingTrivia.Add(
                new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, "", Current.Position, Current.Source, diagnostics: wanted)));
        }
        var expression = ParseBinaryRest(left, Relational);
        StatementSyntax statement = At(SyntaxKind.ColonEqualsToken) && index != argumentsEnd && index != assignAfterArguments
            ? new AssignmentStatementSyntax(expression, Eat(), ParseAssignedValue()) : new ExpressionStatementSyntax(expression);
        // A := that a call's arguments ended at, their parenthesis missing (ParseArgumentList: Take2(1, J := 'x'), J := Two(1, J
        // := 'x'), WriteLn(1 := J := 'x')): skipped without a diagnostic, the next statement read from the token after it, as
        // dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List After an Error, Further, as
        // dcc64", its probes): after an ordinary call's (ParseOptions.CallEndsStatement) as after a := right after an
        // assignment's value (statementAfterAssignment: the binder's E2015 at that token, the statement bound only where it is
        // an assignment), after a System routine's as after its arguments read on past a semicolon (valueAfterArguments: E2066
        // at that token left to the binder's rule for errors close together).
        if (At(SyntaxKind.ColonEqualsToken) && index == assignAfterArguments && index != argumentsEnd)
        {
            assignAfterArguments = -1;
            var skippedAssign = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skippedAssign, _ => []);
            AttachSkipped(skippedAssign);
            if (assignEndsStatement) statementAfterAssignment = index;
            else valueAfterArguments = index;
            return statement;
        }
        // A := after an assignment's value (J := J := 2; J := if B then 1; read on to a later statement's value as its else's):
        // dcc64 37.0 reads the assignment as the left side of another, its E2064 and E2015 the binder's (Binder.Bodies.cs'
        // ReportSecondAssignment), and a statement from the token after it, as its probes show (TO-DO-PAS "Native Pascal: What
        // Section 16, Items 38 and 50 Still List After an Error, as dcc64"): the := skipped without a diagnostic, the next
        // statement read from there without its semicolon's (statementAfterAssignment; J := J := J := 'x' the second J := 'x').
        if (statement is AssignmentStatementSyntax && At(SyntaxKind.ColonEqualsToken) && index != argumentsEnd)
        {
            var skippedAssign = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skippedAssign, _ => []);
            AttachSkipped(skippedAssign);
            statementAfterAssignment = index;
            return statement;
        }
        // A System routine's call whose arguments read on past a token taken as their comma ends the statement where they end
        // (ParseArgumentList), the tokens up to its semicolon skipped without a diagnostic, as dcc64 37.0 reads on (SetLength(S;
        // then J := 'a';, "')' expected" at :=; TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 After a Call Ended
        // Early, and Item 38's Older Cases", its probes); at := the := alone, the value after it the next statement, E2066 at
        // it left to the binder's rule for errors close together (Str(J; then S := 'f';: E2066 at 'f' after Str's W1057;
        // TO-DO-PAS "Native Pascal: Item 38's Older Cases and the Arguments Checked Before E2035, as dcc64", its probes).
        if (index == argumentsEnd)
        {
            argumentsEnd = -1;
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            if (At(SyntaxKind.ColonEqualsToken))
            {
                SkipInto(skipped, _ => []);
                AttachSkipped(skipped);
                valueAfterArguments = index;
                return statement;
            }
            while (!AtEnd && !At(SyntaxKind.SemicolonToken) && !IsStatementListEnd(Current.Kind)) SkipInto(skipped, _ => []);
            AttachSkipped(skipped);
        }
        return statement;
    }

    /// <summary>
    /// An assignment's value. A while, a case, a repeat, a with, a raise, a for or a goto statement right after it, its semicolon
    /// missing, is dcc64 37.0's E2066 there and an operand of the value, its operator missing: a value of no type, as a
    /// procedure's call, the statement read within it (an InlineDeclarationExpressionSyntax, as a try where an operand should
    /// be, ParsePrimary; the binder's E2010 'procedure, untyped pointer or untyped parameter' after it); an if the
    /// conditional expression ("'ELSE' expected" at its statement's :=), as its probes show (TO-DO-PAS "Native Pascal:
    /// Statement Words Read as Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as dcc64": I := 1 then
    /// while B do I := 2;). Where the value ended otherwise (a cut, a call's arguments ended early, a forced error), the
    /// statement list reads on as before; begin, try and inherited are read there too (ParseStatementList). After a
    /// System routine's call in the value whose arguments ended at a word that ends no statement or a ] (wordAfterArguments;
    /// not Write's, nor one a comma follows), those words and the closing parentheses after them skipped as the statement
    /// list skips them, and after one whose extra argument's value dcc64 reads on from such a word (AtReadOn: the binder's
    /// CommaValue, I := Abs(Length(S, 1] if B then), the word is read so too, its E2066 left to the binder's rule for errors
    /// close together (I := Abs(1 ] ) ) if B then I := 'd';: "'ELSE' expected" at the :=; TO-DO-PAS "Native Pascal: A
    /// Statement Word After a Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64", its probes).
    /// </summary>
    ExpressionSyntax ParseAssignedValue()
    {
        var value = ParseExpression();
        while (true)
        {
            // The call's parenthesis after those words, an operator after it: the value goes on there, as dcc64 37.0 reads it
            // (I := Abs(1 ] ) + 2;, no error at the +).
            if (OperatorAfterCall(out int closing))
            {
                var skippedClosing = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                for (int k = 0; k < closing; k++) SkipInto(skippedClosing, _ => []);
                AttachSkipped(skippedClosing);
                wordAfterArguments = -1;
                value = ParseBinaryRest(value, Relational);
                continue;
            }
            bool afterCall = index == cutEnd && AtReadOn() && OperandWord(Current.Kind) || WordsBeforeOperand(out _);
            if (!afterCall && !(value.LastToken() is { IsMissing: false } && OperandWord(Current.Kind)
                && !skipPending && index != cutEnd && index != argumentsEnd && index != statementAfterArguments && index != valueAfterArguments
                && index != wordAfterArguments && index != statementAfterAssignment && !AtStatementsEnd() && !AtForcedError(out _)))
                break;
            if (afterCall && WordsBeforeOperand(out int words))
            {
                var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                for (int k = 0; k < words; k++) SkipInto(skipped, _ => []);
                AttachSkipped(skipped);
                wordAfterArguments = -1;
            }
            bool outerFlood = floodByBinder;
            floodByBinder |= afterCall;
            var missing = MissingNear(SyntaxKind.None, AsterErrors.MissingOperatorOrSemicolon(Current.Source, Current.Span));
            floodByBinder = outerFlood;
            recovering = false;
            ExpressionSyntax operand = At(SyntaxKind.IfKeyword) ? ParseConditionalExpression() : new InlineDeclarationExpressionSyntax(ParseStatement());
            value = ParseBinaryRest(new BinaryExpressionSyntax(value, missing, null, operand), Relational);
        }
        return value;
    }

    /// <summary>
    /// The statements' words that dcc64 37.0 reads as an operand after an assignment's value, its operator missing
    /// (ParseAssignedValue); goto among them (I := 1 goto L1;: E2010 'procedure, untyped pointer or untyped parameter' at the
    /// token after its label; TO-DO-PAS "Native Pascal: What the Parser Reads On After a Bracket, as dcc64", its probes).
    /// </summary>
    static bool OperandWord(SyntaxKind kind) => kind is SyntaxKind.WhileKeyword or SyntaxKind.CaseKeyword or SyntaxKind.RepeatKeyword
        or SyntaxKind.WithKeyword or SyntaxKind.RaiseKeyword or SyntaxKind.ForKeyword or SyntaxKind.IfKeyword or SyntaxKind.GotoKeyword;

    /// <summary>
    /// Whether the value being read ended at a word that ends no statement or a ] that a System routine's arguments ended at
    /// (wordAfterArguments), not Write's (wordAfterWrite) nor one a comma follows (commaAfterWords), and how many tokens the
    /// statement list would skip from it, those words and the closing parentheses and words after them
    /// (ParseStatementList), before a word that ParseAssignedValue reads as an operand (OperandWord).
    /// </summary>
    bool WordsBeforeOperand(out int words)
    {
        words = 0;
        if (index != wordAfterArguments || wordAfterWrite || index == commaAfterWords || skipPending) return false;
        while (SkippedAfterArguments(Peek(words).Kind)) words++;
        if (Peek(words).Kind == SyntaxKind.CloseParenToken)
            while (Peek(words).Kind == SyntaxKind.CloseParenToken || SkippedAfterArguments(Peek(words).Kind)) words++;
        return words > 0 && OperandWord(Peek(words).Kind);
    }

    /// <summary>
    /// Whether the value being read ended at such words (WordsBeforeOperand) that the call's closing parenthesis follows and
    /// then a binary operator, and how many tokens up to that operator (ParseAssignedValue).
    /// </summary>
    bool OperatorAfterCall(out int closing)
    {
        closing = 0;
        if (index != wordAfterArguments || wordAfterWrite || index == commaAfterWords || skipPending) return false;
        while (SkippedAfterArguments(Peek(closing).Kind)) closing++;
        if (closing == 0 || Peek(closing).Kind != SyntaxKind.CloseParenToken) return false;
        closing++;
        return OperatorAfterCut(Peek(closing).Kind) || Peek(closing).Kind == SyntaxKind.EqualsToken;
    }

    /// <summary>
    /// A procedure or a function where a statement starts, which dcc64 37.0 reads as an anonymous method (TO-DO-PAS "Native
    /// Pascal: A Unit's Sections After initialization and finalization Read as dcc64", its probes: a routine after a unit's
    /// initialization or finalization, or after a routine's statements whose end is missing): its parameters and result where
    /// they follow the keyword; a name after it read as a directive, E2070 (a function's E2023 there where it has no result,
    /// the E2070 then left out); at the token after the name, unless it starts the declarations or the block, "Declaration
    /// expected" by dcc64's rule for errors close together (procedure LongerNames; at the semicolon, procedure P(A: Integer)
    /// at the parenthesis, function LongerFunction: Integer at the colon; procedure Short; left out), the tokens from there
    /// skipped up to one that does (procedure P; stdcall; its directive with them; TO-DO-PAS "Native Pascal: An Extra
    /// Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its probes); a
    /// semicolon among them (so procedure P(A: Integer); declares no A) ends the recovery, the next error reported (TO-DO-PAS
    /// "Native Pascal: E2029 and the Statements dcc64 Skips After a Name Reported Undeclared", its probes: case Lost.Y of in
    /// such a routine, E2029); then its declarations and block as an anonymous method's (procedure; is "Declaration
    /// expected" at the semicolon), bound as one, the statement nothing more (Binder.BindExpressionStatement).
    /// </summary>
    StatementSyntax ParseRoutineStatement()
    {
        var keyword = Eat();
        var parameters = At(SyntaxKind.OpenParenToken) ? ParseParameterList() : null;
        SyntaxToken? colon = null;
        TypeSyntax? returnType = null;
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            returnType = ParseType();
        }
        if (At(SyntaxKind.IdentifierToken))
        {
            var name = Current;
            var wanted = Report(keyword.Kind == SyntaxKind.FunctionKeyword && colon is null
                ? AsterErrors.FunctionNeedsResultType(name.Source, name.Span) : AsterErrors.UnknownDirective(name.Source, name.Span, name.Text));
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, _ => wanted);
            bool semicolon = false;
            if (!AtEnd && !StartsRoutineValueBody())
            {
                var declaration = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Declaration", Describe(Current)));
                semicolon = At(SyntaxKind.SemicolonToken);
                SkipInto(skipped, _ => declaration);
                while (!AtEnd && !StartsRoutineValueBody())
                {
                    semicolon |= At(SyntaxKind.SemicolonToken);
                    SkipInto(skipped, _ => []);
                }
            }
            // A semicolon skipped ends the recovery from the directive's error, as one taken does (Eat): the next is reported.
            if (semicolon) recovering = false;
            tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        }
        depth++;
        var declarations = ParseDeclarations(DeclarationContext.Local);
        var block = ParseCompound(anonymous: true);
        depth--;
        return new ExpressionStatementSyntax(new AnonymousMethodExpressionSyntax(keyword, parameters, colon, returnType, declarations, block));
    }

    /// <summary>
    /// A procedure or a function where a constant's value is read after its = is missing (Parser.Declarations.cs'
    /// ConstValueAfterMissingEquals), which dcc64 37.0 reads as an anonymous method (TO-DO-PAS "Native Pascal: A Routine's
    /// Word After a Constant's Missing =, as dcc64", its probes): its parameters and result where they follow the keyword; a
    /// name after them read as a directive, E2070 (a function's E2023 there where it has no result), by its rule for errors
    /// close together (ReportNear); at a token then that starts no declaration nor the block, "Declaration expected" by that
    /// rule (procedure P             ; and procedure; at the semicolon, procedure P(A: Integer) at the parenthesis, left out),
    /// the tokens from there skipped up to one that does; at end, in a type's members, "Declaration expected" and E2226,
    /// where dcc64 stops. Its declarations and block are then an anonymous method's, the routine named nowhere (P undeclared
    /// at its call).
    /// </summary>
    AnonymousMethodExpressionSyntax ParseRoutineValue()
    {
        var keyword = Eat();
        var parameters = At(SyntaxKind.OpenParenToken) ? ParseParameterList() : null;
        SyntaxToken? colon = null;
        TypeSyntax? returnType = null;
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            returnType = ParseType();
        }
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        if (At(SyntaxKind.IdentifierToken))
        {
            var name = Current;
            var wanted = ReportNear(keyword.Kind == SyntaxKind.FunctionKeyword && colon is null
                ? AsterErrors.FunctionNeedsResultType(name.Source, name.Span) : AsterErrors.UnknownDirective(name.Source, name.Span, name.Text));
            SkipInto(skipped, _ => wanted);
        }
        if (!AtEnd && !At(SyntaxKind.EndKeyword) && !StartsRoutineValueBody())
        {
            var wanted = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Declaration", Describe(Current)));
            SkipInto(skipped, _ => wanted);
            while (!AtEnd && !StartsRoutineValueBody() && !At(SyntaxKind.EndKeyword)) SkipInto(skipped, _ => []);
        }
        if (At(SyntaxKind.EndKeyword))
        {
            // The end of the type around it, which dcc64 does not read on from: the block missing, the tokens skipped before its
            // begin, the errors at its end, so that they come after theirs, the end left to the type.
            var at = Current;
            var fatal = ReportNear(AsterErrors.Expected(at.Source, at.Span, "Declaration", Describe(at))).Add(AsterErrors.CompilationTerminated(at.Source, at.Span));
            var missing = new CompoundStatementSyntax(MissingAfterSkipped(SyntaxKind.BeginKeyword, skipped), SeparatedSyntaxList<StatementSyntax>.Empty(),
                MissingToken(SyntaxKind.EndKeyword, fatal));
            return new AnonymousMethodExpressionSyntax(keyword, parameters, colon, returnType, SyntaxList<DeclarationSyntax>.Empty(), missing);
        }
        if (skipped.Count > 0) tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        depth++;
        bool header = inHeader;
        inHeader = false;
        var declarations = ParseDeclarations(DeclarationContext.Local);
        if (At(SyntaxKind.AsmKeyword)) RefusedAsmBody();
        var block = ParseCompound(anonymous: true);
        inHeader = header;
        depth--;
        return new AnonymousMethodExpressionSyntax(keyword, parameters, colon, returnType, declarations, block);
    }

    /// <summary>Whether a token starts an anonymous method's declarations or its block after its heading (ParseRoutineValue): begin, asm, or a declaration section's or a routine's word.</summary>
    bool StartsRoutineValueBody() => Current.Kind is SyntaxKind.BeginKeyword or SyntaxKind.AsmKeyword
        || Current.Kind != SyntaxKind.SemicolonToken && IsSynchronizing(Current.Kind);

    /// <summary>
    /// Statements separated by semicolons, up to what ends the list. A statement after another without a semicolon gets a
    /// missing one, E2066, which dcc64 37.0 gives after any statement (A B, end if, until X begin; TO-DO-PAS "Native Pascal:
    /// The Parser's Recovery as dcc64's", its probes). A token that can neither go on nor end the list is skipped (E2153 for
    /// an else after a semicolon), up to the next statement: where no statement is before it (after a semicolon, begin)
    /// dcc64 37.0's "Statement expected", a colon after one "':=' expected", else "';' expected". In a compound statement's or
    /// a block's list (<paramref name="compound"/>), a token after a statement that ends none (EndsCompoundAfterStatement:
    /// WriteLn(1)); I := X ]; I := ); after the value's "Expression expected") ends the list, which ParseCompound skips from as
    /// from until (TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 Where the Language Reference's Section 16, Item
    /// 38 Leaves It", its probes). After a System routine's arguments that ended at := or at a statement's word
    /// (valueAfterArguments, statementAfterArguments; ParseStatement, ParseArgumentList), the next statement starts there,
    /// E2066 at the value after the := left to the binder's rule for errors close together, none at the word. After a call's
    /// arguments that ended at a word that ends no statement or a ] (wordAfterArguments), that word is skipped.
    /// </summary>
    SeparatedSyntaxList<StatementSyntax> ParseStatementList(bool compound = false)
    {
        var items = new List<object>();
        bool readOnAfterCall = false;
        while (true)
        {
            var statement = ParseStatement();
            items.Add(statement);
            // A statement read on after a System routine's arguments that ended without their parenthesis (E2066 before it),
            // a closing parenthesis after it: "'END' expected" there by the binder's rule for errors close together, which
            // counts it where it leaves it out (WriteLn(1 ] J := 2 ), I := Abs(1 ] J := 'x'), WriteLn(1, J := 'x'); TO-DO-PAS
            // "Native Pascal: Errors Counted Toward the Limit Around a System Routine's Extra Argument, as dcc64", its probes).
            if (readOnAfterCall && compound && At(SyntaxKind.CloseParenToken)) recovering = false;
            readOnAfterCall = false;
            // After a cut that ended the statement (CutEnd), E2066 at a name or a word after it is left to the binder's rule
            // for errors close together, as the cut's errors are; none at the cut's name itself, which an operator follows.
            // At the name after a dot that ended an inline declaration's value (AtValueCut), the binder reports E2066 (its
            // InlineValueCut), the statement read from that name.
            bool afterCut = index == cutEnd || index == valueAfterArguments;
            bool atCutName = afterCut && Current.Kind == SyntaxKind.IdentifierToken && ForcedAt(Current, out _) || index == statementAfterArguments
                || index == statementAfterAssignment || AtValueCut;
            bool atSkippedWord = index == wordAfterArguments && SkippedAfterArguments(Current.Kind);
            bool commaSkipped = atSkippedWord && index == commaAfterWords;
            (cutEnd, cutSkipped, valueAfterArguments, statementAfterArguments, statementAfterAssignment) = (-1, null, -1, -1, -1);
            (wordAfterArguments, assignAfterArguments, commaAfterWords) = (-1, -1, -1);
            // A word that ends no statement, or a ], that a call's arguments ended at (ParseArgumentList), skipped without a
            // diagnostic with each such token after it, the list reading on after them, as dcc64 37.0 reads on (TO-DO-PAS
            // "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes: WriteLn(1
            // then J := 'x'; E2066 at J by the binder's rule for errors close together, counted where left out, then J := 'x'
            // read). A closing parenthesis after them is the call's, skipped too, after which no word is (WriteLn(1 ] ) J :=
            // 'x', I := Abs(1 ] );; TO-DO-PAS "Native Pascal: What Is Left of an Extra Argument in Brackets and a Variant's
            // Field Type, as dcc64", its probes); after Write's (wordAfterWrite), a closing token after that parenthesis ends
            // a compound statement's or a block's list as after a statement, its "'END' expected" there by the rule for errors
            // close together (WriteLn(1 ] ) ), WriteLn(1 ] ) ]), after another System routine's skipped with each such token
            // after it as dcc64 37.0 skips them (I := Abs(1 ] ) ) ];, the next statement read after them); a comma after the words a System routine's arguments end at, as many as it takes, is
            // skipped with them (ParseOptions.CommaAfterWords: I := Abs(1 ] , J := 'x';, E2066 at J) (TO-DO-PAS "Native
            // Pascal: A System Routine's Extra Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes).
            if (atSkippedWord)
            {
                var words = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                while (SkippedAfterArguments(Current.Kind)) SkipInto(words, _ => []);
                if (At(SyntaxKind.CloseParenToken))
                {
                    SkipInto(words, _ => []);
                    if (compound && wordAfterWrite && EndsCompoundAfterStatement(Current.Kind)) recovering = false;
                    while (!wordAfterWrite && (At(SyntaxKind.CloseParenToken) || SkippedAfterArguments(Current.Kind))) SkipInto(words, _ => []);
                }
                else if (commaSkipped && At(SyntaxKind.CommaToken)) SkipInto(words, _ => []);
                AttachSkipped(words);
            }
            // A forced error's skip (ForceSkip) ends the list where it stopped, its closing word left to the statement around
            // (EndAfterSkip). After the innermost compound statement, case or try around the skip left its end missing
            // (skipLeft), a compound statement's or a block's list reads on from a word that starts a statement the skip
            // stopped at, as after a statement without its semicolon (E2066), as dcc64 37.0 reads it (TO-DO-PAS "Native
            // Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as
            // dcc64", its probes: begin begin I := Length(S, 1); I := 'a'; if B then … in a routine, E2066 at the if).
            if (skipPending)
            {
                if (!skipLeft || !compound || !StartsStatementWord(Current.Kind)) return Separated<StatementSyntax>(items);
                skipPending = false;
                recovering = false;
            }
            // After a for loop whose last bound was a statement (ParseForEnd), its do's skip, the list going on at a word.
            if (doSkipPending)
            {
                doSkipPending = false;
                if (SkipAfterBoundStatement() is not { } semicolon) return Separated<StatementSyntax>(items);
                items.Add(semicolon);
                continue;
            }
            bool skipped = false;
            while (true)
            {
                if (At(SyntaxKind.SemicolonToken))
                {
                    items.Add(Eat());
                    break;
                }
                if (IsStatementListEnd(Current.Kind) || AtStatementsEnd()) return Separated<StatementSyntax>(items);
                if (CanStartStatement(Current.Kind))
                {
                    // After skipped tokens, the empty statement before them goes: the statement after them takes its place.
                    if (statement is EmptyStatementSyntax)
                    {
                        items.RemoveAt(items.Count - 1);
                        break;
                    }
                    // A try or an inherited right after a statement of a compound statement's, a block's or a try's list ends
                    // the statements around (statementsEndAt), its "'END' expected" the list's closing word's; not one read
                    // on from as the next statement (atCutName: after a System routine's arguments or a repeat a bare New's
                    // try ended).
                    if (compound && !skipped && !atCutName && Current.Kind is SyntaxKind.TryKeyword or SyntaxKind.InheritedKeyword)
                    {
                        statementsEndAt = index;
                        // After the words a System routine's arguments ended at, or where dcc64 reads on after its extra
                        // argument's value (AtReadOn), that "'END' expected" is reported too (I := Abs(1 ] try; TO-DO-PAS
                        // "Native Pascal: A Statement Word After a Bracket and What Else a System Routine's Extra Argument
                        // Leaves, as dcc64", its probes).
                        if (atSkippedWord || afterCut && AtReadOn()) recovering = false;
                        return Separated<StatementSyntax>(items);
                    }
                    // A try there in a repeat's list (inRepeatList) ends it too, the repeat's "'UNTIL' expected" at it and the
                    // try its condition, a value of no type (ParsePrimary), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal:
                    // Statement Words Read as Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as dcc64").
                    if (inRepeatList && !skipped && !atCutName && At(SyntaxKind.TryKeyword)) return Separated<StatementSyntax>(items);
                    // E2066 even while the parser is recovering, as dcc64 37.0 reports it, but not after skipped tokens.
                    var missing = AsterErrors.MissingOperatorOrSemicolon(Current.Source, Current.Span);
                    bool outerFlood = floodByBinder;
                    floodByBinder |= afterCut || atSkippedWord;
                    items.Add(atCutName ? MissingToken(SyntaxKind.SemicolonToken, [])
                        : skipped ? Missing(SyntaxKind.SemicolonToken, missing) : MissingNear(SyntaxKind.SemicolonToken, missing));
                    floodByBinder = outerFlood;
                    readOnAfterCall = (afterCut || atSkippedWord) && !skipped && !atCutName;
                    break;
                }
                bool afterStatement = !skipped && statement is not EmptyStatementSyntax;
                // An else right after a statement of a compound statement's or a block's list ends it as a parenthesis does
                // ("'END' expected", ParseCompound), as dcc64 37.0 reads it; after a semicolon it is E2153 (TO-DO-PAS "Native
                // Pascal: H2077 for a Function's Call as a Statement Before a Parenthesis, as dcc64", its probes).
                if (compound && afterStatement && (EndsCompoundAfterStatement(Current.Kind) || At(SyntaxKind.ElseKeyword)))
                    return Separated<StatementSyntax>(items);
                if (At(SyntaxKind.ElseKeyword)) Skip(AsterErrors.SemicolonBeforeElse(Current.Source, Current.Span));
                // A dot after a statement (a compound statement's end. among statements) is dcc64 37.0's E2671, as for a
                // member of the statement (TO-DO-PAS "Native Pascal: A Unit's Sections After initialization and
                // finalization Read as dcc64", its probes).
                else if (At(SyntaxKind.DotToken))
                {
                    Skip(AsterErrors.RecordTypeRequired(Current.Source, Current.Span));
                    recovering = false;
                }
                else Skip(!skipped && statement is EmptyStatementSyntax ? "Statement"
                    : afterStatement && At(SyntaxKind.ColonToken) ? "':='" : "';'");
                skipped = true;
            }
        }
    }

    /// <summary>
    /// A block (<paramref name="block"/>: a routine's, a program's; an anonymous method's is read as a compound statement, as
    /// dcc64 37.0 reads it) or a compound statement, as dcc64 37.0 reads them (its probes). A block that starts at
    /// initialization or finalization, its begin missing ("'BEGIN' expected" or "Declaration expected", or nothing after
    /// another error), takes the keyword as its begin, its statements after it (TO-DO-PAS "Native Pascal: The Parser's
    /// Recovery After finalization; Inside a Routine"): the keyword skipped before the missing begin, which the binder binds
    /// as dcc64 binds it (TO-DO-PAS "Native Pascal: A Unit's Routine Whose Block Begins at initialization, and a Type's Name
    /// After a Forced Dot, as dcc64"; the frontend's Binder.Bodies.cs, StartsAtSection); a block whose declarations skipped
    /// statements up to an end takes that end, its begin missing without a diagnostic (SkipStatementsAmongDeclarations).
    /// Statements that end at until, except or finally, which close no statement of it, or at a token after a statement that
    /// ends none (EndsCompoundAfterStatement; ParseStatementList), are "'END' expected", the word and the tokens after it
    /// skipped up to end or a word that stops the skip (StopsSkip): a block takes that end as its own, a compound statement
    /// leaves it to the one around it; after a word, its end is missing; the next error is reported either way (TO-DO-PAS
    /// "Native Pascal: The Parser's Recovery as dcc64's"). A routine's block that its declarations end at end (procedure B;
    /// end;) takes that end, its begin missing, with "BEGIN expected but END found" at the token after it where no error came
    /// before it (EndWithoutBegin). An anonymous method's (<paramref name="anonymous"/>) statements ended at an asm statement
    /// are "'END' expected" after its E1025, which dcc64 37.0 reports there alone (RefusedAsm). Its statements are no
    /// repeat's (inRepeatList).
    /// </summary>
    CompoundStatementSyntax ParseCompound(bool block = false, bool anonymous = false)
    {
        bool outerRepeat = inRepeatList;
        inRepeatList = false;
        var compound = ParseCompoundItself(block, anonymous);
        inRepeatList = outerRepeat;
        return compound;
    }

    /// <summary>A block or a compound statement (ParseCompound).</summary>
    CompoundStatementSyntax ParseCompoundItself(bool block, bool anonymous)
    {
        // The end of a type that ended before it (interfaceEndPending: an interface at library or inline, a helper at var;
        // ParseMembers) is the next block's, its begin missing without a diagnostic, as dcc64 37.0 reads it.
        bool endPending = block && interfaceEndPending;
        if (block) interfaceEndPending = false;
        SyntaxToken begin;
        bool beginMissingAtEnd = false;
        if (block && At(SyntaxKind.EndKeyword) && (HasSkippedTokens(Current) || endPending))
            begin = MissingAfterSkipped(SyntaxKind.BeginKeyword, ImmutableArray.CreateBuilder<SyntaxTrivia>());
        else if (block && At(SyntaxKind.EndKeyword))
        {
            begin = MissingAfterSkipped(SyntaxKind.BeginKeyword, ImmutableArray.CreateBuilder<SyntaxTrivia>());
            beginMissingAtEnd = true;
        }
        else if (block && Current.Kind is SyntaxKind.InitializationKeyword or SyntaxKind.FinalizationKeyword)
        {
            var section = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(section, At(SyntaxKind.InitializationKeyword) ? "'BEGIN'" : "Declaration");
            begin = MissingAfterSkipped(SyntaxKind.BeginKeyword, section);
        }
        else
        {
            begin = Expect(SyntaxKind.BeginKeyword);
            if (begin.IsMissing && At(SyntaxKind.InitializationKeyword)) Skip("'BEGIN'");
        }
        var statements = ParseStatementList(compound: true);
        // After a forced error's skip (ForceSkip), a block takes the end it stopped at as its own; at a word its end is
        // missing; the next error is reported either way, as after until. A compound statement leaves the end to the block.
        if (skipPending && block)
        {
            skipPending = false;
            var taken = At(SyntaxKind.EndKeyword) ? Eat() : MissingAfterSkip(SyntaxKind.EndKeyword);
            if (!AtEnd) recovering = false;
            return new CompoundStatementSyntax(begin, statements, taken);
        }
        if (beginMissingAtEnd && At(SyntaxKind.EndKeyword))
            return new CompoundStatementSyntax(begin, statements, EndWithoutBegin());
        // A token after a statement that ends none (ParseStatementList), an else too, is skipped from as until is.
        if (Current.Kind is not (SyntaxKind.UntilKeyword or SyntaxKind.ExceptKeyword or SyntaxKind.FinallyKeyword or SyntaxKind.ElseKeyword)
            && !EndsCompoundAfterStatement(Current.Kind) || skipPending)
        {
            if (anonymous && (At(SyntaxKind.AsmKeyword) || AtStatementsEnd())) recovering = false;
            var closing = skipPending ? EndAfterSkip() : ExpectAfterStatements(SyntaxKind.EndKeyword);
            // After a try or an inherited that ended an anonymous method's statements after a statement (statementsEndAt),
            // the block around reports its "'END' expected" there too, as dcc64 37.0 does.
            if (anonymous && index == statementsEndAt && index != statementsEndTaken) recovering = false;
            return new CompoundStatementSyntax(begin, statements, closing);
        }
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        do SkipInto(skipped, "'END'");
        while (!AtEnd && !At(SyntaxKind.EndKeyword) && !StopsSkip(Current.Kind));
        var end = block && At(SyntaxKind.EndKeyword) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.EndKeyword, skipped);
        if (!AtEnd) recovering = false;
        return new CompoundStatementSyntax(begin, statements, end);
    }

    /// <summary>
    /// The end of a routine's block that its declarations end at, its begin missing (procedure B; end;): dcc64 37.0 takes it as
    /// the block's end and reports "BEGIN expected but END found" at the token after it (AsterErrors.BeginMissingAtEnd), but
    /// only where no error came before it in its unit, the parser's (lastReported) or the binding's (the frontend's
    /// Binder.ReportSyntaxErrors), and the next error, as at a semicolon missing there, is reported all the same (TO-DO-PAS
    /// "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its
    /// probes: procedure B; end then var, the two errors at var; after an E2010, an E2003 in another routine or a helper's
    /// E2599, nothing; after a hint, the error). The diagnostic goes on the end's trailing trivia, before the next token's.
    /// </summary>
    SyntaxToken EndWithoutBegin()
    {
        var end = Eat();
        if (lastReported is not null || EndsFatally) return end;
        var noBegin = AsterErrors.BeginMissingAtEnd(Current.Source, ErrorSpan(Current));
        lastReported = noBegin;
        return end.WithTrailingTrivia(end.TrailingTrivia.Add(
            new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, "", end.FullEnd, end.Source, diagnostics: [noBegin])));
    }

    /// <summary>
    /// The tokens after a statement of a compound statement's or a block's list that dcc64 37.0 reports "'END' expected" at,
    /// skipping from there as from until (ParseStatementList, ParseCompound): a closing parenthesis or bracket, a comma, then,
    /// do, of, to and '..', as its probes show them.
    /// </summary>
    static bool EndsCompoundAfterStatement(SyntaxKind kind) => kind is SyntaxKind.CloseParenToken or SyntaxKind.CloseBracketToken
        or SyntaxKind.CommaToken or SyntaxKind.ThenKeyword or SyntaxKind.DoKeyword or SyntaxKind.OfKeyword or SyntaxKind.ToKeyword
        or SyntaxKind.DotDotToken;

    /// <summary>
    /// Whether a compound statement's kind of list (ParseStatementList's compound) ended at a token after a statement that ends
    /// none, or at an else, where dcc64 37.0 wants the word that ends the list (ParseTry, the units' ParseSectionStatements).
    /// </summary>
    bool AtStatementsCut => !skipPending && (EndsCompoundAfterStatement(Current.Kind) || At(SyntaxKind.ElseKeyword));

    /// <summary>
    /// The tokens from a cut (AtStatementsCut) skipped, the first with the diagnostics <paramref name="report"/> gives it, up to
    /// end or a word that stops the skip (StopsSkip), as ParseCompound skips them; the next error is reported.
    /// </summary>
    ImmutableArray<SyntaxTrivia>.Builder SkipCut(Func<SyntaxToken, ImmutableArray<AsterDiagnostic>> report)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, report);
        while (!AtEnd && !At(SyntaxKind.EndKeyword) && !StopsSkip(Current.Kind)) SkipInto(skipped, _ => []);
        if (!AtEnd) recovering = false;
        return skipped;
    }

    /// <summary>Whether tokens skipped before <paramref name="token"/> are in its leading trivia.</summary>
    static bool HasSkippedTokens(SyntaxToken token)
    {
        foreach (var trivia in token.LeadingTrivia)
            if (trivia.Kind == SyntaxKind.SkippedTokensTrivia && trivia.Text.Length > 0) return true;
        return false;
    }

    /// <summary>
    /// The words that stop dcc64 37.0's skip after an error among statements (ParseCompound, ParseRepeat): those that start a
    /// statement but no expression, inherited, and those that start a declaration section or a routine, besides end
    /// (TO-DO-PAS "Native Pascal: The Parser's Recovery as dcc64's", its probes; class, uses and an identifier do not).
    /// </summary>
    static bool StopsSkip(SyntaxKind kind) => kind is SyntaxKind.BeginKeyword or SyntaxKind.IfKeyword or SyntaxKind.CaseKeyword
        or SyntaxKind.ForKeyword or SyntaxKind.WhileKeyword or SyntaxKind.RepeatKeyword or SyntaxKind.WithKeyword or SyntaxKind.TryKeyword
        or SyntaxKind.RaiseKeyword or SyntaxKind.GotoKeyword or SyntaxKind.AsmKeyword or SyntaxKind.InheritedKeyword
        || kind != SyntaxKind.SemicolonToken && IsSynchronizing(kind);

    /// <summary>
    /// The word that closes a list of statements: where the list ends at initialization, dcc64 37.0's "Statement expected but
    /// 'INITIALIZATION' found", since its statements do not end there, as they do at finalization ("'END' expected"; TO-DO-PAS
    /// "Native Pascal: The Parser's Recovery After finalization; Inside a Routine", its probes). After a forced error's skip
    /// (ForceSkip), missing, without a diagnostic: the word the skip stopped at is the block's.
    /// </summary>
    SyntaxToken ExpectAfterStatements(SyntaxKind kind) => skipPending ? MissingAfterSkip(kind)
        : At(SyntaxKind.InitializationKeyword) ? Missing(kind, "Statement") : Expect(kind);

    /// <summary>
    /// The end of a compound statement, a case or a try whose statements a forced error's skip (ForceSkip) ended, as dcc64
    /// 37.0 reads it (TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a
    /// Parenthesis, and E2005 or E2124, as dcc64", its probes: I := Length(S, 1) in three or four begins, in a case or a try
    /// in a begin, and a repeat's condition in a begin two if conditions' skips took as their statements, in a routine): the
    /// innermost's missing without a diagnostic (skipLeft), the skip going on to the statement around it, which takes the
    /// end the skip stopped at, the next error reported; at a word, its end missing too, the skip going on (a compound
    /// statement's or a block's list reads on from a word that starts a statement, ParseStatementList), a block taking it
    /// (ParseCompound).
    /// </summary>
    SyntaxToken EndAfterSkip()
    {
        if (!skipLeft || !At(SyntaxKind.EndKeyword))
        {
            skipLeft = true;
            return MissingAfterSkip(SyntaxKind.EndKeyword);
        }
        skipPending = false;
        var end = Eat();
        if (!AtEnd) recovering = false;
        return end;
    }

    /// <summary>
    /// The words that start a statement but no expression, and inherited: those of StopsSkip that start no declaration
    /// section and no routine, where a cut's skip stops (CutSkip).
    /// </summary>
    static bool StartsStatementWord(SyntaxKind kind) => StopsSkip(kind) && !IsSynchronizing(kind);

    /// <summary>
    /// A cut (AtCut) after a statement's header, where dcc64 37.0 wants the word after it (TO-DO-PAS "Native Pascal: E2029
    /// and the Statements dcc64 Skips After a Name Reported Undeclared", its probes): the dot skipped without a diagnostic,
    /// E2029 at the name after it unless the parser is recovering, and the tokens from there skipped up to a word that starts
    /// a statement (StartsStatementWord), for a loop's or a with's header (<paramref name="atEnd"/>) also end, or the end of
    /// file; the word missing after them without a diagnostic of its own, the next error reported. The statement there is
    /// the header's: if Lost.Y then A; B; begin … end else C takes begin … end and else C as its own. An if's skip goes past
    /// end, else, until, except, finally and the headings and declarations of routines, whose statements dcc64 then reads
    /// as the routine's around the if, the routines' as statements (ParseRoutineStatement).
    /// </summary>
    SyntaxToken CutSkip(SyntaxKind word, bool atEnd)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        var expected = SkipCutDot(skipped);
        SkipInto(skipped, expected);
        while (!AtEnd && !(atEnd && At(SyntaxKind.EndKeyword)) && !StartsStatementWord(Current.Kind)) SkipInto(skipped, _ => []);
        recovering = false;
        return MissingAfterSkipped(word, skipped);
    }

    /// <summary>
    /// Whether a statement's header ended at its word with its last operand missing (if then, if (J = 1) and then, while do,
    /// with do, for I := 1 to do): dcc64 37.0's "Expression expected" at the word, after which it skips as after a cut
    /// (MissingOperandSkip; TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 Where the Language Reference's Section
    /// 16, Item 38 Leaves It", its probes). Not where the parser was recovering from an error before it (for X := 1 10 do),
    /// the operand missing without a diagnostic of its own.
    /// </summary>
    bool AtMissingOperand(ExpressionSyntax header, SyntaxKind word) =>
        At(word) && header.LastToken() is { IsMissing: true, Kind: SyntaxKind.IdentifierToken, Diagnostics.IsEmpty: false };

    /// <summary>
    /// The word after a header whose last operand is missing (AtMissingOperand), skipped as CutSkip skips after a cut: the
    /// word and the tokens after it without a diagnostic up to a word that starts a statement (StartsStatementWord), for a
    /// loop's or a with's header (<paramref name="atEnd"/>) also end, or the end of file; the word missing, the next error
    /// reported. An if's skip goes past end and the headings and declarations of routines, as after a cut.
    /// </summary>
    SyntaxToken MissingOperandSkip(SyntaxKind word, bool atEnd)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        do SkipInto(skipped, _ => []);
        while (!AtEnd && !(atEnd && At(SyntaxKind.EndKeyword)) && !StartsStatementWord(Current.Kind));
        recovering = false;
        return MissingAfterSkipped(word, skipped);
    }

    /// <summary>
    /// The rest of an if's or a while's header that a type's name read as a value ended (TypecastSkip: if TRec = R then),
    /// skipped as CutSkip skips after a cut, as dcc64 37.0 reads on there (TO-DO-PAS "Native Pascal: A Type's Name as a Value
    /// Read as dcc64 Reads a Typecast Missing Its Parenthesis", its probes): without a diagnostic up to a word that starts a
    /// statement (StartsStatementWord), for a while's (<paramref name="atEnd"/>) also end, or the end of file; the word
    /// missing, the next error reported. An if's skip goes past end and the headings and declarations of routines.
    /// </summary>
    SyntaxToken CastSkip(SyntaxKind word, bool atEnd)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        while (!AtEnd && !(atEnd && At(SyntaxKind.EndKeyword)) && !StartsStatementWord(Current.Kind)) SkipInto(skipped, _ => []);
        recovering = false;
        return MissingAfterSkipped(word, skipped);
    }

    /// <summary>
    /// A cut (AtCut) after for's first bound or case's selector, where dcc64 37.0 wants to or of (TO-DO-PAS "Native Pascal:
    /// E2029 and the Statements dcc64 Skips After a Name Reported Undeclared", its probes): the dot skipped without a
    /// diagnostic, E2029 at the name after it unless the parser is recovering, and the tokens from there skipped up to that
    /// word, which is taken (downto for to too), or up to end, a word that starts a statement or the end of file, where it is
    /// missing without a diagnostic; the next error reported (for J := Lost.Y do A; end: "Expression expected but 'END'
    /// found" for the last bound; at another word, its statement in the bound's place, ParseForEnd).
    /// </summary>
    SyntaxToken CutSkipTo(SyntaxKind word)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        var expected = SkipCutDot(skipped);
        SkipInto(skipped, expected);
        bool AtWord() => At(word) || word == SyntaxKind.ToKeyword && At(SyntaxKind.DownToKeyword);
        while (!AtEnd && !AtWord() && !At(SyntaxKind.EndKeyword) && !StartsStatementWord(Current.Kind)) SkipInto(skipped, _ => []);
        recovering = false;
        return AtWord() ? TakeAfterSkipped(skipped) : MissingAfterSkipped(word, skipped);
    }

    /// <summary>
    /// A forced comma that ended an if's or a while's condition (AtHeaderComma), skipped from as from a cut (CutSkip): E2029
    /// there unless the parser is recovering, and the tokens from there skipped up to a word that starts a statement
    /// (StartsStatementWord), for a while's condition (<paramref name="atEnd"/>) also end, or the end of file; the word
    /// missing after them without a diagnostic of its own, the next error reported, as dcc64 37.0 reads on (TO-DO-PAS
    /// "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes: if Length(S, 1) = 0 then
    /// I := 2; takes the routine's end and reads on to the next begin, if Length(S, 1) = 0 then begin … end else … takes the
    /// begin's block and the else). The binder reports what follows the comma (Binder.Intrinsics.cs' AfterForcedComma).
    /// </summary>
    SyntaxToken CommaSkip(SyntaxKind word, bool atEnd)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, "')'");
        while (!AtEnd && !(atEnd && At(SyntaxKind.EndKeyword)) && !StartsStatementWord(Current.Kind)) SkipInto(skipped, _ => []);
        recovering = false;
        return MissingAfterSkipped(word, skipped);
    }

    /// <summary>
    /// A forced comma that ended a for loop's first bound or a case's selector (AtHeaderComma), skipped from as from a cut
    /// there (CutSkipTo): E2029 there unless the parser is recovering, and the tokens from there skipped up to the to (or
    /// downto) or the of, which is taken, or up to end, a word that starts a statement or the end of file, where it is
    /// missing without a diagnostic, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: A System Routine's Extra Argument in
    /// an Expression, a for Bound or a case Selector, as dcc64", its probes: for J := Length(S, 1) to 2 do reads the loop on
    /// from the to, case Length(S, 1) of its items). The binder reports what follows the comma (Binder.Intrinsics.cs'
    /// CommaReadOn).
    /// </summary>
    SyntaxToken CommaSkipTo(SyntaxKind word)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, "')'");
        bool AtWord() => At(word) || word == SyntaxKind.ToKeyword && At(SyntaxKind.DownToKeyword);
        while (!AtEnd && !AtWord() && !At(SyntaxKind.EndKeyword) && !StartsStatementWord(Current.Kind)) SkipInto(skipped, _ => []);
        recovering = false;
        return AtWord() ? TakeAfterSkipped(skipped) : MissingAfterSkipped(word, skipped);
    }

    IfStatementSyntax ParseIf()
    {
        var ifKeyword = Eat();
        var condition = ParseHeader(ParseExpression, commaEnds: true, inBrackets: true);
        var thenKeyword = AtCut() ? CutSkip(SyntaxKind.ThenKeyword, atEnd: false)
            : AtForcedComma() ? CommaSkip(SyntaxKind.ThenKeyword, atEnd: false)
            : index == castEnd ? CastSkip(SyntaxKind.ThenKeyword, atEnd: false)
            : AtMissingOperand(condition, SyntaxKind.ThenKeyword) ? MissingOperandSkip(SyntaxKind.ThenKeyword, atEnd: false)
            : Expect(SyntaxKind.ThenKeyword);
        var statement = ParseStatement();
        if (!At(SyntaxKind.ElseKeyword)) return new IfStatementSyntax(ifKeyword, condition, thenKeyword, statement, null, null);
        var elseKeyword = Eat();
        return new IfStatementSyntax(ifKeyword, condition, thenKeyword, statement, elseKeyword, ParseStatement());
    }

    /// <summary>
    /// case X of …, its items as dcc64 37.0 reads them (ParseCaseItem); the end of file where an item's label should be is
    /// "Expression expected" (TO-DO-PAS "Native Pascal: The End of File Read More Than Once and Its Messages", its probes).
    /// </summary>
    CaseStatementSyntax ParseCase()
    {
        var caseKeyword = Eat();
        var selector = ParseHeader(ParseExpression, commaEnds: true, inBrackets: true);
        var of = AtCut() ? CutSkipTo(SyntaxKind.OfKeyword) : AtForcedComma() ? CommaSkipTo(SyntaxKind.OfKeyword) : Expect(SyntaxKind.OfKeyword);
        var items = new List<CaseItemSyntax>();
        while (!skipPending && !At(SyntaxKind.ElseKeyword) && !IsStatementListEnd(Current.Kind))
            items.Add(ParseCaseItem());
        if (AtEnd && (items.Count == 0 || items[^1].Semicolon is not null)) ReportAtEndOfFile("Expression");
        SyntaxToken? elseKeyword = null;
        var elseStatements = SeparatedSyntaxList<StatementSyntax>.Empty();
        if (!skipPending && At(SyntaxKind.ElseKeyword))
        {
            elseKeyword = Eat();
            elseStatements = ParseStatementList();
        }
        // After a forced error's skip (ForceSkip), the end it stopped at is the statement's around (EndAfterSkip).
        var end = skipPending ? EndAfterSkip() : Expect(SyntaxKind.EndKeyword);
        return new CaseStatementSyntax(caseKeyword, selector, of, List(items), elseKeyword, elseStatements, end);
    }

    /// <summary>
    /// 1, 3..5: statement; the last item's semicolon may be left out before else or end. As dcc64 37.0 reads them (TO-DO-PAS
    /// "Native Pascal: The Parser Reading On as dcc64 After a Missing begin, in case Labels and After a Routine's Heading", its
    /// probes): a statement's word where a label should be is "Expression expected", the label and the colon missing, the
    /// statement read; another token that starts no expression there is "Expression expected", and a token other than a comma
    /// or a colon after a label "',' or ':' expected", both skipped with the tokens after them, the else part's included, up to
    /// the next colon or comma, which ends the recovery from them, a statement's word, which starts the item's statement, or
    /// end; E2066 where the next item or a statement follows the statement without a semicolon.
    /// </summary>
    CaseItemSyntax ParseCaseItem()
    {
        var labels = new List<object>();
        SyntaxToken colon;
        while (true)
        {
            if (!StartsExpression() && CanStartStatement(Current.Kind))
            {
                labels.Add(MissingName("Expression"));
                colon = Missing(SyntaxKind.ColonToken, "',' or ':'");
                break;
            }
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            if (StartsExpression())
            {
                labels.Add(ParseRangeOrExpression());
                if (At(SyntaxKind.CommaToken))
                {
                    labels.Add(Eat());
                    continue;
                }
                if (At(SyntaxKind.ColonToken))
                {
                    colon = Eat();
                    recovering = false;
                    break;
                }
                if (AtEnd || IsStatementListEnd(Current.Kind) || At(SyntaxKind.ElseKeyword) || !StartsExpression() && CanStartStatement(Current.Kind))
                {
                    colon = Missing(SyntaxKind.ColonToken, "',' or ':'");
                    if (CanStartStatement(Current.Kind)) break;
                    return new CaseItemSyntax(Separated<ExpressionSyntax>(labels), colon, new EmptyStatementSyntax(), null);
                }
                SkipInto(skipped, "',' or ':'");
            }
            else
            {
                labels.Add(new IdentifierNameSyntax(MissingAfterSkipped(SyntaxKind.IdentifierToken, skipped)));
                SkipInto(skipped, "Expression");
            }
            while (!AtEnd && !At(SyntaxKind.ColonToken) && !At(SyntaxKind.CommaToken) && !IsStatementListEnd(Current.Kind)
                && !(!StartsExpression() && CanStartStatement(Current.Kind)))
                SkipInto(skipped, _ => []);
            if (At(SyntaxKind.CommaToken))
            {
                labels.Add(TakeAfterSkipped(skipped));
                recovering = false;
                continue;
            }
            if (At(SyntaxKind.ColonToken))
            {
                colon = TakeAfterSkipped(skipped);
                recovering = false;
                break;
            }
            colon = MissingAfterSkipped(SyntaxKind.ColonToken, skipped);
            if (IsStatementListEnd(Current.Kind) || AtEnd)
                return new CaseItemSyntax(Separated<ExpressionSyntax>(labels), colon, new EmptyStatementSyntax(), null);
            recovering = false;
            break;
        }
        var statement = ParseStatement();
        // A statement after the item's without the semicolon between them (E2066) is the item's too, as dcc64 reads it; they
        // are a compound statement whose begin and end are missing.
        List<object>? statements = null;
        while (!skipPending && CanStartStatement(Current.Kind))
        {
            (statements ??= [statement]).Add(MissingNear(SyntaxKind.SemicolonToken, AsterErrors.MissingOperatorOrSemicolon(Current.Source, Current.Span)));
            statements.Add(ParseStatement());
        }
        if (statements is not null)
        {
            var none = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            statement = new CompoundStatementSyntax(MissingAfterSkipped(SyntaxKind.BeginKeyword, none), Separated<StatementSyntax>(statements),
                MissingAfterSkipped(SyntaxKind.EndKeyword, none));
        }
        SyntaxToken? semicolon;
        if (At(SyntaxKind.SemicolonToken)) semicolon = Eat();
        else if (skipPending || At(SyntaxKind.ElseKeyword) || IsStatementListEnd(Current.Kind)) semicolon = null;
        else
        {
            // "';' expected", skipped with the tokens after it up to the semicolon, as dcc64 skips them.
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, "';'");
            while (!AtEnd && !At(SyntaxKind.SemicolonToken) && !At(SyntaxKind.ElseKeyword) && !IsStatementListEnd(Current.Kind))
                SkipInto(skipped, _ => []);
            semicolon = At(SyntaxKind.SemicolonToken) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
        }
        return new CaseItemSyntax(Separated<ExpressionSyntax>(labels), colon, statement, semicolon);
    }

    /// <summary>
    /// for [var] I[: T] := A to|downto B do …, or for [var] X[: T] in C do …. A token that starts no expression where the
    /// variable should be is "Expression expected", as dcc64 37.0 reports it (for begin, for at the end of file; TO-DO-PAS
    /// "Native Pascal: The End of File Read More Than Once and Its Messages").
    /// </summary>
    /// <summary>
    /// A for or a for-in loop. Its variable that is no identifier alone, a designator (R.X, U.V, A[0], P^, F(), Byte(I)),
    /// one in parentheses ((I)) or an address (@I), is read as dcc64 37.0 reads it, its VariableExpression, the binder
    /// reporting its E1019 (TO-DO-PAS "Native Pascal: E1019 for a Qualified For-Loop Variable", its probes); the Variable
    /// token is then missing, without a diagnostic. After for var, a name alone.
    /// </summary>
    StatementSyntax ParseFor()
    {
        var forKeyword = Eat();
        var varKeyword = EatIf(SyntaxKind.VarKeyword);
        ExpressionSyntax? variableExpression = null;
        SyntaxToken variable;
        if (varKeyword is null && StartsDesignatorVariable())
        {
            variable = MissingToken(SyntaxKind.IdentifierToken, []);
            variableExpression = At(SyntaxKind.AtToken) || At(SyntaxKind.AtAtToken) ? ParseUnary() : ParsePostfix(ParsePrimary());
            if (AtCut()) return ParseCutFor(forKeyword, variable, variableExpression);
        }
        else variable = At(SyntaxKind.IdentifierToken) || CanStartExpression(Current.Kind) ? ExpectIdentifier()
            : Missing(SyntaxKind.IdentifierToken, "Expression");
        SyntaxToken? colon = null;
        TypeSyntax? type = null;
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            type = ParseType();
        }
        if (At(SyntaxKind.InKeyword))
        {
            var inKeyword = Eat();
            var collection = ParseExpression();
            // for var M: string[3] in A do: read on as dcc64 37.0 reads it, an error forced at the do (ForceSkipToStop). One
            // forced with no expectation (the binder's, where a word that starts a statement but no expression comes first):
            // the do and the tokens after it skipped without a diagnostic up to that word, whose statement is the loop's, read
            // in its last bound's place, the do wanted after it (doSkipPending; TO-DO-PAS "Native Pascal: A Property's Index
            // Parameter of string[N] Read On as dcc64", its probes).
            if (At(SyntaxKind.DoKeyword) && AtForcedError(out var wanted))
            {
                if (wanted is ParseOptions.ForInToStart or ParseOptions.ForInIfStart)
                    return new ForInStatementSyntax(forKeyword, varKeyword, variable, variableExpression, colon, type, inKeyword, collection,
                        MissingToken(SyntaxKind.DoKeyword, []), ParseForInBoundRead(wanted == ParseOptions.ForInIfStart));
                if (wanted.Length == 0)
                {
                    var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                    while (!AtEnd && !StartsStatementWord(Current.Kind)) SkipInto(skipped, _ => []);
                    AttachSkipped(skipped);
                    var statement = ParseStatement();
                    doSkipPending = true;
                    return new ForInStatementSyntax(forKeyword, varKeyword, variable, variableExpression, colon, type, inKeyword, collection,
                        MissingToken(SyntaxKind.DoKeyword, []), statement);
                }
                bool body = ForceSkipToStop(wanted);
                return new ForInStatementSyntax(forKeyword, varKeyword, variable, variableExpression, colon, type, inKeyword, collection,
                    MissingToken(SyntaxKind.DoKeyword, []), body ? ParseStatement() : new EmptyStatementSyntax());
            }
            var doIn = Expect(SyntaxKind.DoKeyword);
            return new ForInStatementSyntax(forKeyword, varKeyword, variable, variableExpression, colon, type, inKeyword, collection, doIn,
                ParseStatement());
        }
        var assign = Expect(SyntaxKind.ColonEqualsToken);
        var start = ParseHeader(ParseExpression, commaEnds: true, inBrackets: true);
        bool cut = AtCut() || AtForcedComma();
        var direction = cut ? AtCut() ? CutSkipTo(SyntaxKind.ToKeyword) : CommaSkipTo(SyntaxKind.ToKeyword)
            : At(SyntaxKind.ToKeyword) || At(SyntaxKind.DownToKeyword) ? Eat() : Missing(SyntaxKind.ToKeyword, "'TO' or 'DOWNTO'");
        return new ForStatementSyntax(forKeyword, varKeyword, variable, variableExpression, colon, type, assign, start, direction,
            ParseForEnd(direction, cut, out var doKeyword), doKeyword, ParseForStatement());
    }

    /// <summary>
    /// What dcc64 37.0 reads after a for-in loop's variable of string[N] where the binder forced an error at the do (the [N] in
    /// A read as a for loop's start value; TO-DO-PAS "Native Pascal: What dcc64 Reads After a Broken Property Index List", its
    /// probes): the do and the tokens after it skipped without a diagnostic up to the to or the downto it wants
    /// (ParseOptions.ForInToStart), the loop's last bound, do and statement read after it; or up to an if
    /// (<paramref name="conditional"/>, ParseOptions.ForInIfStart), read as a conditional expression in the last bound's
    /// place (ParseConditionalExpression: "'ELSE' expected" at the token after its true value, the false value read after
    /// the next word that starts a statement), the do wanted after it by dcc64's rule for errors close together, where it is
    /// missing the tokens skipped up to end, the statement missing. A for loop whose for, variable, := and start value are
    /// missing, its to too after an if, which the binder binds as the for-in loop's (Binder.Bodies.cs).
    /// </summary>
    ForStatementSyntax ParseForInBoundRead(bool conditional)
    {
        var none = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        var (forKeyword, variable, colonEquals) = (MissingAfterSkipped(SyntaxKind.ForKeyword, none), MissingAfterSkipped(SyntaxKind.IdentifierToken, none),
            MissingAfterSkipped(SyntaxKind.ColonEqualsToken, none));
        var start = new IdentifierNameSyntax(MissingAfterSkipped(SyntaxKind.IdentifierToken, none));
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        while (!AtEnd && !(conditional ? At(SyntaxKind.IfKeyword) : At(SyntaxKind.ToKeyword) || At(SyntaxKind.DownToKeyword)))
            SkipInto(skipped, _ => []);
        SyntaxToken direction;
        ExpressionSyntax finish;
        if (conditional)
        {
            AttachSkipped(skipped);
            direction = MissingToken(SyntaxKind.ToKeyword, []);
            finish = AtEnd ? MissingName("Expression") : ParseConditionalExpression();
        }
        else
        {
            direction = AtEnd ? MissingAfterSkipped(SyntaxKind.ToKeyword, skipped) : TakeAfterSkipped(skipped);
            finish = ParseHeader(ParseExpression);
        }
        StatementSyntax statement;
        SyntaxToken doKeyword;
        if (At(SyntaxKind.DoKeyword))
        {
            doKeyword = Eat();
            statement = ParseStatement();
        }
        else
        {
            var wanted = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "'DO'", Describe(Current)));
            var rest = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            if (!AtEnd && !At(SyntaxKind.EndKeyword)) SkipInto(rest, _ => wanted);
            else ReportAtCurrent(wanted);
            while (!AtEnd && !At(SyntaxKind.EndKeyword)) SkipInto(rest, _ => []);
            doKeyword = MissingAfterSkipped(SyntaxKind.DoKeyword, rest);
            statement = new EmptyStatementSyntax();
        }
        return new ForStatementSyntax(forKeyword, null, variable, null, null, null, colonEquals, start, direction, finish, doKeyword, statement);
    }

    /// <summary>
    /// A for or a for-in loop whose variable is a cut (AtCut: for Gone.X in A do, for Gone.X := 1 to 2 do), as dcc64 37.0 reads
    /// it (TO-DO-PAS "Native Pascal: The Statements After an Undeclared for-in Variable Skipped, as dcc64", its probes): the name
    /// before the dot is its variable; the dot is skipped without a diagnostic, and its := is missing, with E2029 at the name
    /// after the dot ("':=' expected but identifier 'X' found") unless the parser is recovering; from that name on the first
    /// bound is read (X in A, X); then the tokens up to to or downto, which is taken, are skipped, or up to end, a word that
    /// starts a statement or the end of file, where the last bound is read as after a cut in the first (ParseForEnd). The
    /// binder reports the errors at the token after the first bound (Binder.Bodies.cs' BindCutFor).
    /// </summary>
    ForStatementSyntax ParseCutFor(SyntaxToken forKeyword, SyntaxToken variable, ExpressionSyntax variableExpression)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        var name = Peek(1);
        var expected = forcedErrors![name.Position];
        SkipInto(skipped, _ => Report(AsterErrors.Expected(name.Source, name.Span, expected, Describe(name))));
        var assign = MissingAfterSkipped(SyntaxKind.ColonEqualsToken, skipped);
        var start = ParseHeader(ParseExpression);
        var toSkipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        bool AtDirection() => At(SyntaxKind.ToKeyword) || At(SyntaxKind.DownToKeyword);
        while (!AtEnd && !AtDirection() && !At(SyntaxKind.EndKeyword) && !StartsStatementWord(Current.Kind))
            SkipInto(toSkipped, _ => []);
        recovering = false;
        var direction = AtDirection() ? TakeAfterSkipped(toSkipped) : MissingAfterSkipped(SyntaxKind.ToKeyword, toSkipped);
        return new ForStatementSyntax(forKeyword, null, variable, variableExpression, null, null, assign, start, direction,
            ParseForEnd(direction, afterSkip: true, out var doKeyword), doKeyword, ParseForStatement());
    }

    /// <summary>
    /// A for loop's last bound and its do. After a skip that stopped short of to or downto (<paramref name="afterSkip"/>: a cut
    /// in the first bound, CutSkipTo, or in the variable, ParseCutFor), at a word that starts a statement but no expression
    /// (StartsStatementWord: while, case, try, raise, inherited …; not begin, nor if, which dcc64 reads as a conditional
    /// expression), dcc64 37.0 reads that word's statement in the bound's place (TO-DO-PAS "Native Pascal: The Statements
    /// After an Undeclared for-in Variable Skipped, as dcc64", its probes): the bound and the do are then missing without a
    /// diagnostic, the statement is the loop's (ParseForStatement), and the do is wanted after it (doSkipPending).
    /// </summary>
    ExpressionSyntax ParseForEnd(SyntaxToken direction, bool afterSkip, out SyntaxToken doKeyword)
    {
        if (afterSkip && direction.IsMissing && StartsStatementWord(Current.Kind)
            && Current.Kind is not (SyntaxKind.BeginKeyword or SyntaxKind.IfKeyword))
        {
            doKeyword = MissingToken(SyntaxKind.DoKeyword, []);
            boundStatement = true;
            return new IdentifierNameSyntax(MissingToken(SyntaxKind.IdentifierToken, []));
        }
        var finish = ParseHeader(ParseExpression, commaEnds: true);
        doKeyword = AtCut() ? CutSkip(SyntaxKind.DoKeyword, atEnd: true)
            : AtForcedComma() ? CommaSkip(SyntaxKind.DoKeyword, atEnd: true)
            : AtMissingOperand(finish, SyntaxKind.DoKeyword) ? MissingOperandSkip(SyntaxKind.DoKeyword, atEnd: true)
            : Expect(SyntaxKind.DoKeyword);
        return finish;
    }

    /// <summary>Whether the for loop being read has a statement in its last bound's place (ParseForEnd), which ParseForStatement reads.</summary>
    bool boundStatement;

    /// <summary>A for loop's statement; after one read in its last bound's place (boundStatement), that one, its do wanted after it (doSkipPending).</summary>
    StatementSyntax ParseForStatement()
    {
        bool bound = boundStatement;
        boundStatement = false;
        var statement = ParseStatement();
        if (bound) doSkipPending = true;
        return statement;
    }

    /// <summary>
    /// After a for loop whose last bound dcc64 37.0 read as a statement (ParseForEnd), where it wants the do at the token after
    /// that statement (the binder's E2029 there, after the statement's own errors: Binder.Bodies.cs' ReportDoAfterStatement),
    /// the tokens from there skipped without a diagnostic up to a word that starts a statement or what ends a list of
    /// statements, as after a missing do (TO-DO-PAS "Native Pascal: The Statements After an Undeclared for-in Variable
    /// Skipped, as dcc64", its probes); the next error reported. A semicolon missing without a diagnostic before the word, the
    /// skipped tokens before it; null where the list ends, the skipped tokens then before its closing word (ParseStatementList).
    /// </summary>
    SyntaxToken? SkipAfterBoundStatement()
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        while (!StartsStatementWord(Current.Kind) && !IsStatementListEnd(Current.Kind)) SkipInto(skipped, _ => []);
        recovering = false;
        if (StartsStatementWord(Current.Kind)) return MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        return null;
    }

    /// <summary>
    /// Whether a loop's variable (ParseFor) is a designator: a name a dot, a bracket, a caret or a parenthesis follows,
    /// a parenthesis or an @.
    /// </summary>
    bool StartsDesignatorVariable() => Current.Kind switch
    {
        SyntaxKind.IdentifierToken => Peek(1).Kind is SyntaxKind.DotToken or SyntaxKind.OpenBracketToken or SyntaxKind.CaretToken
            or SyntaxKind.OpenParenToken,
        SyntaxKind.OpenParenToken or SyntaxKind.AtToken or SyntaxKind.AtAtToken => true,
        _ => false,
    };

    WhileStatementSyntax ParseWhile()
    {
        var whileKeyword = Eat();
        var condition = ParseHeader(ParseExpression, commaEnds: true, inBrackets: true);
        var doKeyword = AtCut() ? CutSkip(SyntaxKind.DoKeyword, atEnd: true)
            : AtForcedComma() ? CommaSkip(SyntaxKind.DoKeyword, atEnd: true)
            : index == castEnd ? CastSkip(SyntaxKind.DoKeyword, atEnd: true)
            : AtMissingOperand(condition, SyntaxKind.DoKeyword) ? MissingOperandSkip(SyntaxKind.DoKeyword, atEnd: true)
            : Expect(SyntaxKind.DoKeyword);
        return new WhileStatementSyntax(whileKeyword, condition, doKeyword, ParseStatement());
    }

    /// <summary>
    /// repeat … until X. Statements that end at except or finally are "'UNTIL' expected", as dcc64 37.0 reads them (TO-DO-PAS
    /// "Native Pascal: The Parser's Recovery as dcc64's", its probes): the word and the tokens after it are skipped up to until,
    /// which is taken, an operand, or a word that stops the skip (StopsSkip), and the condition is read from there, the next
    /// error reported. Statements that end at a try after a bare New (AtStatementsEnd) end the repeat there, its until and
    /// its condition missing without an error, and the try is the next statement of the statements around, without a
    /// semicolon before it (statementAfterArguments), as dcc64 37.0 reads it as the condition (TO-DO-PAS "Native Pascal: A
    /// Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as dcc64", its probes; the binder's
    /// E2012 after it, Binder.Bodies.cs' TryAsRepeatCondition); at an inherited the condition is read from it. After a forced
    /// error's skip in its statements (ForceSkip, repeatSkip), until is taken where the skip stopped at it, and otherwise is
    /// missing without a diagnostic, the condition read from the token the skip stopped at, its errors reported (I :=
    /// Length(S, 1); then I := 'a'; the condition I, E2012); one that an inner compound statement, case or try left to it at
    /// end (skipLeft) is "'UNTIL' expected" there; a := after the condition skipped without a diagnostic, the statement read
    /// on from the token after it (statementAfterAssignment; the binder's E2064 and E2015, Binder.Bodies.cs'
    /// ReportSecondAssignment), as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip
    /// Inside a repeat, and an Index's E2010 Counted Twice, as dcc64", its probes: until B := True; E2064 and E2015).
    /// </summary>
    RepeatStatementSyntax ParseRepeat()
    {
        var repeatKeyword = Eat();
        bool outerRepeat = inRepeatList;
        inRepeatList = true;
        var statements = ParseStatementList();
        inRepeatList = outerRepeat;
        if (At(SyntaxKind.TryKeyword) && AtStatementsEnd())
        {
            statementsEndTaken = statementAfterArguments = index;
            return new RepeatStatementSyntax(repeatKeyword, statements, MissingToken(SyntaxKind.UntilKeyword, []),
                new IdentifierNameSyntax(MissingToken(SyntaxKind.IdentifierToken, [])));
        }
        SyntaxToken untilKeyword;
        if (skipPending && repeatSkip)
        {
            (skipPending, repeatSkip) = (false, false);
            untilKeyword = At(SyntaxKind.UntilKeyword) ? Eat() : MissingAfterSkip(SyntaxKind.UntilKeyword);
            recovering = false;
        }
        else if (skipPending && skipLeft && At(SyntaxKind.EndKeyword))
        {
            skipPending = false;
            recovering = false;
            untilKeyword = Missing(SyntaxKind.UntilKeyword, Describe(SyntaxKind.UntilKeyword));
        }
        else if (Current.Kind is SyntaxKind.ExceptKeyword or SyntaxKind.FinallyKeyword)
        {
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            do SkipInto(skipped, "'UNTIL'");
            while (!AtEnd && !At(SyntaxKind.UntilKeyword) && !CanStartExpression(Current.Kind) && !StopsSkip(Current.Kind));
            untilKeyword = At(SyntaxKind.UntilKeyword) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.UntilKeyword, skipped);
            if (!AtEnd) recovering = false;
        }
        else untilKeyword = ExpectAfterStatements(SyntaxKind.UntilKeyword);
        var condition = ParseExpression();
        if (At(SyntaxKind.ColonEqualsToken) && condition.LastToken() is { IsMissing: false } && index != argumentsEnd && index != assignAfterArguments)
        {
            var skippedAssign = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skippedAssign, _ => []);
            AttachSkipped(skippedAssign);
            statementAfterAssignment = index;
        }
        return new RepeatStatementSyntax(repeatKeyword, statements, untilKeyword, condition);
    }

    WithStatementSyntax ParseWith()
    {
        var withKeyword = Eat();
        var objects = ParseHeader(() => ParseCommaList(ParseExpression));
        var doKeyword = AtCut() ? CutSkip(SyntaxKind.DoKeyword, atEnd: true)
            : objects.Count > 0 && AtMissingOperand(objects[objects.Count - 1], SyntaxKind.DoKeyword)
            ? MissingOperandSkip(SyntaxKind.DoKeyword, atEnd: true) : Expect(SyntaxKind.DoKeyword);
        return new WithStatementSyntax(withKeyword, objects, doKeyword, ParseStatement());
    }

    /// <summary>
    /// try … except … end, try … finally … end, or Native Pascal's try … except … finally … end. Statements that end at neither
    /// except nor finally are dcc64 37.0's E2125 (TO-DO-PAS "Native Pascal: The Parser's Recovery as dcc64's"), the try's end
    /// missing where they end at another word, which the statements around it then meet (ParseCompound). Its statements, its
    /// except's (not its handlers') or its finally's, that end at a token after a statement that ends none (AtStatementsCut:
    /// I := 2 ) or an else) are E2125 there, or "'END' expected" after except or finally, the tokens from there skipped up to end or a word that stops the skip
    /// (SkipCut), the try's end missing after them, an end there left to the statements around it, as dcc64 37.0 reads it
    /// (TO-DO-PAS "Native Pascal: A Unit's Initialization and a try Statement Ended at a Token That Ends None, as dcc64", its
    /// probes: at if, E2066 there, the if read as the next statement).
    /// </summary>
    TryStatementSyntax ParseTry()
    {
        var tryKeyword = Eat();
        var statements = ParseStatementList(compound: true);
        if (AtStatementsCut)
        {
            var noFinally = new FinallyClauseSyntax(MissingToken(SyntaxKind.FinallyKeyword, []), SeparatedSyntaxList<StatementSyntax>.Empty());
            return new TryStatementSyntax(tryKeyword, statements, null, noFinally, MissingAfterSkipped(SyntaxKind.EndKeyword,
                SkipCut(token => Report(AsterErrors.ExceptOrFinallyExpected(token.Source, token.Span)))));
        }
        var exceptClause = At(SyntaxKind.ExceptKeyword) ? ParseExceptClause() : null;
        if (exceptClause is { Handlers.Count: 0 } && AtStatementsCut)
            return new TryStatementSyntax(tryKeyword, statements, exceptClause, null, MissingAfterSkipped(SyntaxKind.EndKeyword,
                SkipCut(token => Report(AsterErrors.Expected(token.Source, token.Span, "'END'", Describe(token))))));
        FinallyClauseSyntax? finallyClause = null;
        if (At(SyntaxKind.FinallyKeyword))
        {
            var finallyKeyword = Eat();
            finallyClause = new FinallyClauseSyntax(finallyKeyword, ParseStatementList(compound: true));
            if (AtStatementsCut)
                return new TryStatementSyntax(tryKeyword, statements, exceptClause, finallyClause, MissingAfterSkipped(SyntaxKind.EndKeyword,
                    SkipCut(token => Report(AsterErrors.Expected(token.Source, token.Span, "'END'", Describe(token))))));
        }
        else if (exceptClause is null)
            finallyClause = new FinallyClauseSyntax(At(SyntaxKind.InitializationKeyword) ? ExpectAfterStatements(SyntaxKind.FinallyKeyword)
                : Missing(SyntaxKind.FinallyKeyword, AsterErrors.ExceptOrFinallyExpected(Current.Source, ErrorSpan(Current))),
                SeparatedSyntaxList<StatementSyntax>.Empty());
        return new TryStatementSyntax(tryKeyword, statements, exceptClause, finallyClause,
            skipPending ? EndAfterSkip() : ExpectAfterStatements(SyntaxKind.EndKeyword));
    }

    /// <summary>Whether an exception handler starts: on followed by a name (On := 1 is a statement).</summary>
    bool AtHandler => AtWord(SyntaxKind.OnKeyword) && Peek(1).Kind == SyntaxKind.IdentifierToken;

    /// <summary>except and its statements, a compound statement's list (ParseTry's cut after them), or its handlers and their else.</summary>
    ExceptClauseSyntax ParseExceptClause()
    {
        var exceptKeyword = Eat();
        if (!AtHandler)
            return new ExceptClauseSyntax(exceptKeyword, ParseStatementList(compound: true), SyntaxList<ExceptionHandlerSyntax>.Empty(), null,
                SeparatedSyntaxList<StatementSyntax>.Empty());
        var handlers = new List<ExceptionHandlerSyntax>();
        while (AtHandler) handlers.Add(ParseHandler());
        SyntaxToken? elseKeyword = null;
        var elseStatements = SeparatedSyntaxList<StatementSyntax>.Empty();
        if (At(SyntaxKind.ElseKeyword))
        {
            elseKeyword = Eat();
            elseStatements = ParseStatementList();
        }
        return new ExceptClauseSyntax(exceptKeyword, SeparatedSyntaxList<StatementSyntax>.Empty(), List(handlers), elseKeyword,
            elseStatements);
    }

    /// <summary>on [E:] T [when Filter] do statement[;]</summary>
    ExceptionHandlerSyntax ParseHandler()
    {
        var onKeyword = Eat();
        SyntaxToken? identifier = null, colon = null;
        if (Peek(1).Kind == SyntaxKind.ColonToken)
        {
            identifier = Eat();
            colon = Eat();
        }
        var type = ParseType();
        SyntaxToken? whenKeyword = null;
        ExpressionSyntax? filter = null;
        if (AtWord(SyntaxKind.WhenKeyword))
        {
            whenKeyword = Eat();
            filter = ParseExpression();
        }
        var doKeyword = Expect(SyntaxKind.DoKeyword);
        var statement = ParseStatement();
        var semicolon = At(SyntaxKind.SemicolonToken) ? Eat() : AtHandler ? Missing(SyntaxKind.SemicolonToken, "';'") : null;
        return new ExceptionHandlerSyntax(onKeyword, identifier, colon, type, whenKeyword, filter, doKeyword, statement, semicolon);
    }

    /// <summary>raise, raise E, raise E at Address.</summary>
    RaiseStatementSyntax ParseRaise()
    {
        var raiseKeyword = Eat();
        bool exceptionFollows = CanStartExpression(Current.Kind) && Current.Kind is not (SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword);
        if (!exceptionFollows) return new RaiseStatementSyntax(raiseKeyword, null, null, null);
        var exception = ParseExpression();
        if (!AtWord(SyntaxKind.AtKeyword)) return new RaiseStatementSyntax(raiseKeyword, exception, null, null);
        var atKeyword = Eat();
        return new RaiseStatementSyntax(raiseKeyword, exception, atKeyword, ParseExpression());
    }

    GotoStatementSyntax ParseGoto()
    {
        var gotoKeyword = Eat();
        return new GotoStatementSyntax(gotoKeyword, plainName = At(SyntaxKind.IntegerLiteralToken) ? Eat() : ExpectIdentifier());
    }

    /// <summary>
    /// var A, B: T; var X: T := V; var X := V; among statements (Delphi 10.3). Where a constant's value is read after its = is
    /// missing (<paramref name="inConstant"/>, Parser.Declarations.cs' InlineDeclarationValue), an = after the type gives the
    /// value too (var V: Integer = 5), as dcc64 37.0 reads it, the binder's E2008 after it; among statements "':=' expected"
    /// at it, the value after it then the declaration's, its := missing. An = right after the names, before a token that is
    /// no name (var V = 5), is dcc64's "',' or ':' expected", the = skipped as their comma, and "Identifier expected" at that
    /// token, by its rule for errors close together, the names ending there without their colon and type, without an error
    /// (the binder's Integer; TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its
    /// probes), the token the next statement's.
    /// </summary>
    InlineVarStatementSyntax ParseInlineVar(bool inConstant = false)
    {
        var varKeyword = Eat();
        SkipSemicolonForName(inConstant);
        var names = ParseCommaList(ParseIdentifierName);
        SyntaxToken? colon = null, assign = null;
        TypeSyntax? type = null;
        ExpressionSyntax? value = null;
        if (At(SyntaxKind.EqualsToken) && Peek(1).Kind != SyntaxKind.IdentifierToken && !names[names.Count - 1].Identifier.IsMissing)
        {
            Skip(NoCommaOrColon(Current), near: true);
            ReportAtCurrent(ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Identifier", Describe(Current))));
            return new InlineVarStatementSyntax(varKeyword, names, MissingToken(SyntaxKind.ColonToken, []),
                new IdentifierNameSyntax(MissingToken(SyntaxKind.IdentifierToken, [])), null, null);
        }
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            // var CK: class of TObject: a class of no name, as dcc64 37.0 reads it (classOfAsClass).
            classOfAsClass = true;
            type = ParseType();
        }
        if (At(SyntaxKind.ColonEqualsToken) || inConstant && type is not null && At(SyntaxKind.EqualsToken))
        {
            assign = Eat();
            value = ParseExpression();
        }
        else if (type is not null && At(SyntaxKind.EqualsToken))
        {
            // Among statements an = after the type is dcc64 37.0's "':=' expected", skipped, and the value after it read as
            // an expression statement's, the := missing (the binder's E2015 at its first token and E2014 after it; TO-DO-PAS
            // "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its probes).
            Skip("':='");
            assign = MissingToken(SyntaxKind.ColonEqualsToken, []);
            value = ParseExpression();
        }
        else if (type is null)
        {
            colon = Missing(SyntaxKind.ColonToken, "':'");
            type = MissingName("Type");
            // A semicolon there is skipped without a diagnostic, as dcc64 37.0 reads it for the type it wants, so that the
            // token after it wants an operator or a semicolon (var V; then V := 'a': E2066 at V; a constant's value: "';'
            // expected" there; TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its
            // probes).
            if (At(SyntaxKind.SemicolonToken) && !names[names.Count - 1].Identifier.IsMissing)
            {
                var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                SkipInto(skipped, _ => []);
                AttachSkipped(skipped);
                inlineSemicolonSkipped = true;
            }
        }
        return new InlineVarStatementSyntax(varKeyword, names, colon, type, assign, value);
    }

    /// <summary>
    /// Where a constant's value is wanted (<paramref name="inConstant"/>, Parser.Declarations.cs' InlineDeclarationValue), a
    /// semicolon right after var or const before a name (var ; then A = 1;) is "Identifier expected", skipped, and the name
    /// after it the declaration's, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing =
    /// and a Bare New, as dcc64", its probes: "',' or ':' expected" at A's =, a constant's E2026 after it).
    /// </summary>
    void SkipSemicolonForName(bool inConstant)
    {
        if (inConstant && At(SyntaxKind.SemicolonToken) && Peek(1).Kind == SyntaxKind.IdentifierToken) Skip("Identifier");
    }

    /// <summary>const X[: T] = V; among statements (Delphi 10.3); where a constant's value is wanted (<paramref name="inConstant"/>) after a semicolon too (SkipSemicolonForName).</summary>
    InlineConstStatementSyntax ParseInlineConst(bool inConstant = false)
    {
        var constKeyword = Eat();
        SkipSemicolonForName(inConstant);
        var identifier = ExpectIdentifier();
        SyntaxToken? colon = null;
        TypeSyntax? type = null;
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            type = ParseType();
        }
        var equals = Expect(SyntaxKind.EqualsToken);
        return new InlineConstStatementSyntax(constKeyword, identifier, colon, type, equals, ParseConstantValue());
    }

    /// <summary>
    /// An asm statement where a statement starts, as dcc64 37.0 for Win64 reads it (TO-DO-PAS "Native Pascal: E1025 for an
    /// asm Statement, as dcc64", its probes): E1025 at it, on the empty statement it is, so that it comes before the errors
    /// at it after it; the word is not taken, and ends the statements around (IsStatementListEnd), whose end is then missing
    /// without an error where it follows E1025 but for an anonymous method's ("'END' expected"; ParseCompound), and the
    /// routine's semicolon is missing there too (ParseRoutineBody); a program's declarations then skip the asm block to its
    /// end, the program's ("'.' expected" after it, the rest read once more: ParseProgramRest), and a unit ends at that end
    /// (AsmEndsUnit; after a routine's, its rest read once more: ParseUnitRest). So nothing after it up to that end is bound.
    /// </summary>
    EmptyStatementSyntax RefusedAsm()
    {
        var refused = new EmptyStatementSyntax();
        foreach (var diagnostic in Report(AsterErrors.AsmStatement(Current.Source, Current.Span))) refused.AddDiagnostic(diagnostic);
        return refused;
    }

    /// <summary>
    /// Whether an error is forced at the current token that ends the statements there (ParseOptions.IdentifierEndsStatements),
    /// or it is a try or an inherited that ended a list after a statement without its semicolon (statementsEndAt), but at a
    /// try a repeat ended at (ParseRepeat).
    /// </summary>
    bool AtStatementsEnd() => index != statementsEndTaken
        && (index == statementsEndAt || AtForcedError(out var expected) && expected == ParseOptions.IdentifierEndsStatements);

    /// <summary>
    /// The index of a try or an inherited right after a statement of a compound statement's, a block's or a try's list, its
    /// semicolon missing (ParseStatementList), which ends the statements around as a bare New's statement's try does
    /// (AtStatementsEnd), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement Words After a Statement Missing Its
    /// Semicolon, as dcc64", its probes: I := 1 then try ... end; in a routine, "'END' expected" there, then "';' expected",
    /// "'.' expected" after the try's end and W1011 after the next end; in a try's statements E2125 there); -1 where none is.
    /// </summary>
    int statementsEndAt = -1;

    /// <summary>The index of a try that ended a repeat's statements after a bare New (ParseRepeat), read on from as a statement; -1 where none is.</summary>
    int statementsEndTaken = -1;

    /// <summary>
    /// The word that starts the statement after a bare New's semicolon, try or inherited, where the binder forced an error
    /// (ParseOptions.IdentifierEndsStatements), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Bare New Before a
    /// Statement Starting With a Parenthesis, inherited, try or goto, as dcc64", its probes): "Identifier expected" at it, on
    /// the empty statement it is, and the word ends the statements around as asm does (RefusedAsm), their end missing
    /// without an error, the routine's semicolon missing there ("';' expected"; ParseRoutineBody), and a program's
    /// declarations then skip from the word to an end, which ends the program's block ("'.' expected" after it, the rest
    /// read once more: ParseProgramRest). So nothing from the word up to that end is bound.
    /// </summary>
    EmptyStatementSyntax StatementsEndAfterNew()
    {
        var ended = new EmptyStatementSyntax();
        foreach (var diagnostic in Report(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Identifier", Describe(Current))))
            ended.AddDiagnostic(diagnostic);
        return ended;
    }

    /// <summary>
    /// An anonymous method's body of asm (procedure asm nop end), which dcc64 37.0 for Win64 reads as no declaration and
    /// stops at (TO-DO-PAS "Native Pascal: An Anonymous Method's asm Body Read as dcc64", its probes): "Declaration expected"
    /// at the word, then its fatal E2226, which ends the compilation there (the frontend's Binder.ReportSyntaxErrors), so
    /// that nothing after it is reported. The asm block's tokens are skipped up to its end, which the method's block takes,
    /// its begin missing without an error (ParseAnonymousMethod).
    /// </summary>
    void RefusedAsmBody()
    {
        var at = Current;
        var wanted = Report(AsterErrors.Expected(at.Source, at.Span, "Declaration", Describe(at)))
            .Add(AsterErrors.CompilationTerminated(at.Source, at.Span));
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, _ => wanted);
        while (!AtEnd && !At(SyntaxKind.EndKeyword)) SkipInto(skipped, _ => []);
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        recovering = true;
    }

    /// <summary>A routine's asm block: its tokens up to end, kept as they are (Native Pascal refuses assembler; the dialect document, section 2).</summary>
    AsmStatementSyntax ParseAsmStatement()
    {
        var asmKeyword = Eat();
        var body = new List<SyntaxToken>();
        while (!At(SyntaxKind.EndKeyword) && !AtEnd) body.Add(Eat());
        return new AsmStatementSyntax(asmKeyword, new SyntaxTokenList(body), Expect(SyntaxKind.EndKeyword));
    }
}
