// Aster's parser (TO-DO-PAS "Aster: The Parser"): recursive descent over Delphi 13 and Native Pascal's extensions, building
// the nodes of Syntax\Syntax.txt. Its parts: this file (the tokens, missing and skipped ones, the preprocessor's constants),
// Parser.Units.cs (programs, libraries, units, packages), Parser.Declarations.cs, Parser.Types.cs, Parser.Statements.cs and
// Parser.Expressions.cs.
//
// The parser reads the lexer's tokens lazily into a buffer: a token is lexed only when the parser looks at it, so that a
// constant is declared to the preprocessor (for {$IF X > 1}) before the token after its declaration is read. Where the
// grammar is ambiguous (generic arguments or a comparison, a GUID or an attribute), the parser looks ahead in the buffer
// at tokens, never building nodes it would throw away. Every token ends up in the tree: one that is not where it should
// be becomes skipped-token trivia of the next, and one the grammar needs that is not there is a missing token (E2029).
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace NativePascal.Aster;

internal sealed partial class Parser
{
    readonly Lexer lexer;
    readonly List<SyntaxToken> tokens = [];
    int index;
    // Whether the parser is recovering from an error (TO-DO-PAS "Aster: Error Recovery"): from an error it reports, or a
    // token the lexer found one in, up to the next semicolon or declaration keyword it takes, it reports no other, so that
    // one error in the source gives one diagnostic.
    bool recovering;
    // The last diagnostic the parser reported, for dcc64 37.0's rule for errors close together (ReportNear).
    AsterDiagnostic? lastReported;
    // How many times dcc64 37.0 has read the end of file again after its first reading, each a line further down, where its
    // errors there go (EndOfFileSpan, ReadEndOfFileAgain); and the last token lexed before the end of file (ErrorSpan).
    int endOfFileReads;
    SyntaxToken? lastLexed;
    // The last name taken that dcc64 37.0 reads no further after, an enumeration's member or a goto's label: the end of file
    // after it is past the text's end (ErrorSpan).
    SyntaxToken? plainName;
    // How deep the parser is in routines and types: the declarations outside them are declared to the preprocessor.
    int depth;
    // Whether the members being read are an old-style object type's, whose methods take an index after virtual (virtual 5),
    // as dcc64 37.0 does (TO-DO-PAS "Native Pascal: Object Type Declarations dcc64 Refuses"); a class's do not.
    bool objectMembers;
    // Whether the members being read are a class's, a class helper's or an old-style object type's, where dcc64 37.0 reads
    // no class operator (ParseRefusedClassOperator); a record's and a record helper's take one.
    bool classOperatorRefused;
    // Whose members are being read, an interface's or a dispinterface's (its keyword's kind), whose methods' directives dcc64
    // 37.0 reads apart from other types' (ParseInterfaceMethodDirectives); None for any other type's.
    SyntaxKind interfaceMembers;

    // Whether the members being read are a helper's (ParseMembers), whose field's names a semicolon ends (ParseVarNames).
    bool helperMembers;
    // Whether the type being read is a parameter's or a routine's result, where dcc64 37.0 takes string without a length:
    // the [ after it is no part of the type (TO-DO-PAS "Native Pascal: string[N] in a Parameter List").
    bool stringWithoutLength;
    // Whether the type ParseType reads next, not the types inside it, is one where dcc64 37.0 reads class of as a class of
    // no name (a variable's, a field's, a typed constant's, an inline variable's or constant's, an array's element), its
    // of skipped (ParseClassType; TO-DO-PAS "Native Pascal: E2058 for a Class Reference as a Variable's Type").
    bool classOfAsClass;
    // Whether the type ParseType reads next, not the types inside it, is a type's declaration's, where dcc64 37.0 reads the
    // name after ^ past semicolons after an error (ParsePointedNameAfterError).
    bool declaredType;

    // Whether a type has ended before its end (an interface at library or inline, a helper at a var section, a record at a
    // class var section whose class dcc64 37.0 takes away), its end missing, which the next block takes without its begin
    // (ParseMembers, TakeClassAfterHelperField, ParseCompound).
    bool interfaceEndPending;

    // How a class member ended the interface being read, not completely defined (TakeInterfaceClass, ParseInterfaceType): at
    // its semicolon (an empty list), or at a word, its end missing after the tokens skipped from class; null where none did.
    ImmutableArray<SyntaxTrivia>.Builder? interfaceClassEnd;

    // Whether the routine heading just read was cut at a dot the binder forced an error at (ParseRoutineHeading, ParseRoutine).
    bool headingCut;

    // Whether the routine heading just read lacks its name and its semicolon, the routine none (ParseRoutineHeading, ParseRoutine).
    bool routineDropped;

    // The errors forced at tokens of the source parsed (ParseOptions.ForcedErrors), whether a skip from one is unwinding the
    // statements around it to their block (ForceSkip), and the word it stopped at with how many trivia before it it skipped,
    // until a closing word made up takes them (MissingAfterSkip).
    readonly SourceText source;
    readonly IReadOnlyDictionary<int, string>? forcedErrors;
    bool skipPending;
    // Whether the innermost compound statement, case or try around a forced error's skip has left its end missing, so that
    // the one around it takes the end the skip stopped at, or reads on from the word it stopped at (EndAfterSkip,
    // ParseStatementList), as dcc64 37.0 reads them.
    bool skipLeft;
    // Whether the innermost list of statements is a repeat's, a compound statement's, a case's or a try's not within it
    // (ParseRepeat, ParseStatement, ParseCompound), and whether a forced error's skip in such a list stopped after a semicolon,
    // at until or at a word, for the repeat to read its condition from there (ForceSkip, ParseRepeat), as dcc64 37.0 reads it.
    bool inRepeatList;
    bool repeatSkip;
    // Whether a for loop whose last bound dcc64 37.0 reads as a statement has just been read, its do wanted after it
    // (ParseForStatement, SkipAfterBoundStatement).
    bool doSkipPending;
    SyntaxToken? forcedSkipBefore;
    int forcedSkipped;
    // The index of the token a cut ended its statement before (CutEnd), while no token after the cut is taken: the closing
    // tokens around the cut missing there without a diagnostic (MissingAtCutEnd); -1 where none is. The tokens the cut
    // skipped, until the first of them takes them.
    int cutEnd = -1;
    ImmutableArray<SyntaxTrivia>.Builder? cutSkipped;
    // The index of the token an expression ended before at a type's name read as a value (TypecastSkip), while no token
    // after it is taken: the operators there no longer the expression's (ParseBinaryRest); -1 where none is.
    int castEnd = -1;
    // The index of the token a System routine's arguments ended at after a token taken as their comma (ParseArgumentList's
    // separator, ParseOptions.SeparatorTaken), where its statement ends (ParseStatement); -1 where none is.
    int argumentsEnd = -1;
    // The index of the token after the := those arguments ended at (ParseStatement), and of the word of a statement that ended
    // them (ParseArgumentList), where the next statement starts: E2066 at that value left to the binder's rule for errors
    // close together, none at that word (ParseStatementList); -1 where none is.
    int valueAfterArguments = -1;
    int statementAfterArguments = -1;
    // The index of the token after a := after an assignment's value (ParseStatement), where the next statement starts without
    // a diagnostic (ParseStatementList); -1 where none is.
    int statementAfterAssignment = -1;
    // The index of a word that ends no statement, or a ], that a call's arguments ended at, their parenthesis missing
    // (ParseArgumentList), which dcc64 37.0 skips to read on (ParseStatementList); -1 where none is.
    int wordAfterArguments = -1;
    // Whether the error at that word was "',' or ')' expected" (Write's arguments), after which a closing token after the
    // call's parenthesis ends the list; not where the binder forced "')' expected" (another System routine's), whose closing
    // tokens dcc64 37.0 skips (ParseStatementList).
    bool wordAfterWrite;
    // The index of such a word where a System routine's arguments end at it, a comma after it and the words after it, which
    // dcc64 37.0 skips too before it reads on (ParseOptions.CommaAfterWords; ParseStatementList); -1 where none is.
    int commaAfterWords = -1;
    // The index of a := that a call's arguments ended at, their parenthesis missing (ParseArgumentList), which the statement
    // skips to read the next one from the token after it (ParseStatement); -1 where none is. Whether the error there was
    // forced as ParseOptions.CallEndsStatement (an ordinary call's: the binder's E2015 after it), else a System routine's
    // (E2066 after it, by the binder's rule for errors close together).
    int assignAfterArguments = -1;
    bool assignEndsStatement;
    // Whether a typed constant's or an initialized variable's value ended at a semicolon the binder forced its declaration's
    // end at (ParseConstantValue, ParseOptions.DeclarationEnds), until its declaration takes that semicolon.
    bool constantEnded;
    // The position of the name after a dot at which a constant's or an initialized variable's value ended (ParseOptions.ValueCut;
    // ParsePostfix): the closing tokens of what the value is in missing there (AtValueCut), the first with dcc64 37.0's error
    // for it (MissingAtValueCut: ExpectClosing, ConstantClose, ParseArgumentList), the declaration's semicolon too, the name
    // starting the next declaration; -1 where none is. The cut whose first closing token was made there, -1 where none was.
    int valueCut = -1;
    int valueCutClosed = -1;

    bool AtValueCut => Current.Position == valueCut && Current.Source == source && !AtEnd;

    public Parser(SourceText source, ParseOptions? options = null)
    {
        lexer = new Lexer(source, options);
        this.source = source;
        forcedErrors = options?.ForcedErrors;
    }

    public Preprocessor Preprocessor => lexer.Preprocessor;

    // ----- Tokens -----

    SyntaxToken Current => Peek(0);

    SyntaxToken Peek(int ahead)
    {
        while (index + ahead >= tokens.Count)
        {
            if (tokens.Count > 0 && tokens[^1].Kind == SyntaxKind.EndOfFileToken) return tokens[^1];
            var next = lexer.Next();
            if (next.Kind != SyntaxKind.EndOfFileToken) lastLexed = next;
            // A string the file ends in, without a line end after it, is the end of file read once (TO-DO-PAS "Native Pascal:
            // The End of File Read More Than Once and Its Messages", its probes: WriteLn('abc at the end, the error two lines
            // after the string's).
            else if (lastLexed is { Kind: SyntaxKind.StringLiteralToken } text && HasError(text.Diagnostics)
                && text.Source == next.Source && text.Span.End == text.Source.Length)
                endOfFileReads++;
            tokens.Add(next);
        }
        return tokens[index + ahead];
    }

    bool At(SyntaxKind kind) => Current.Kind == kind;

    /// <summary>Whether the current token is <paramref name="kind"/>: a reserved word, or an identifier that is that directive.</summary>
    bool AtWord(SyntaxKind kind) => Current.Is(kind);

    bool AtEnd => Current.Kind == SyntaxKind.EndOfFileToken;

    /// <summary>
    /// Takes the current token. Every recursion of the parser takes one, so this is where it stops a source nested deeper
    /// than the thread's stack holds (TO-DO-PAS "Aster: The Parser Corpus and Checks"): with an
    /// <see cref="InsufficientExecutionStackException"/>, which <see cref="ParseCompilationUnit"/> catches (NP1014), before
    /// a stack overflow, which .NET cannot catch and which ends the process.
    /// </summary>
    SyntaxToken Eat()
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();
        var token = Current;
        index++;
        if (HasError(token.Diagnostics)) recovering = true;
        else if (IsSynchronizing(token.Kind)) recovering = false;
        return token;
    }

    static bool HasError(ImmutableArray<AsterDiagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
            if (diagnostic.Severity >= DiagnosticSeverity.Error) return true;
        return false;
    }

    /// <summary>The tokens that end a recovery: a semicolon, and the reserved words that start a declaration section or a routine.</summary>
    static bool IsSynchronizing(SyntaxKind kind) => kind is SyntaxKind.SemicolonToken or SyntaxKind.ProcedureKeyword
        or SyntaxKind.FunctionKeyword or SyntaxKind.ConstructorKeyword or SyntaxKind.DestructorKeyword or SyntaxKind.TypeKeyword
        or SyntaxKind.VarKeyword or SyntaxKind.ConstKeyword or SyntaxKind.LabelKeyword or SyntaxKind.ResourceStringKeyword
        or SyntaxKind.ThreadVarKeyword or SyntaxKind.ExportsKeyword or SyntaxKind.ImplementationKeyword
        or SyntaxKind.InitializationKeyword or SyntaxKind.FinalizationKeyword;

    /// <summary>Whether Report goes by dcc64 37.0's rule for errors close together (ReportNear) instead of the recovery: in a type dcc64 reads after a field's names (ParseVarDeclaration).</summary>
    bool reportNear;

    /// <summary>
    /// Whether ReportNear leaves dcc64 37.0's rule for errors close together to the binder, which applies it to the parser's
    /// errors among its own: in a type's members after a property the binder ended at a forced dot (ParseProperty), where the
    /// binder's errors at the accessor and the dot, which the parser does not see, decide what dcc64 leaves out after them.
    /// </summary>
    bool floodByBinder;

    /// <summary>A diagnostic unless the parser is recovering from an error, which it then starts.</summary>
    ImmutableArray<AsterDiagnostic> Report(AsterDiagnostic diagnostic)
    {
        if (EndsFatally) return [];
        if (reportNear) return ReportNear(diagnostic);
        if (recovering && !AfterLastTokenError(diagnostic)) return [];
        recovering = true;
        lastReported = diagnostic;
        return [diagnostic];
    }

    /// <summary>
    /// Whether <paramref name="diagnostic"/> is the first error at the end of file after the file's last token, in which the
    /// lexer found one (a string its line ends in), on a line after that token's: reported though the parser is recovering
    /// from that token, by dcc64 37.0's rule for errors close together (TO-DO-PAS "Native Pascal: The End of File Read More
    /// Than Once and Its Messages", its probes: X := 'abc at the end, "'END' expected" after its E2052).
    /// </summary>
    bool AfterLastTokenError(AsterDiagnostic diagnostic) =>
        AtEnd && lastLexed is { } last && HasError(last.Diagnostics) && diagnostic.Source == last.Source
        && diagnostic.Location.Line > last.Source.GetLinePosition(last.Span.Start).Line
        && (lastReported is null || lastReported.Source != last.Source || lastReported.Span.Start < last.Span.End);

    /// <summary>
    /// A diagnostic even while the parser is recovering, which it then is, unless it is on the line of the last one the parser
    /// reported, at most 10 columns after it: dcc64 37.0's rule for errors close together, by which the readings that go on
    /// after an error as dcc64's do report theirs (ParseVarNames; TO-DO-PAS "Native Pascal: The Second Error After absolute on
    /// a Field").
    /// </summary>
    ImmutableArray<AsterDiagnostic> ReportNear(AsterDiagnostic diagnostic)
    {
        if (EndsFatally) return [];
        recovering = true;
        // An error the lexer found in the trivia before the current token (an invalid directive, E1030) is reported before
        // the parser's there, as dcc64 reads them (WriteLn(1) {$} WriteLn(2): its E1030 alone).
        foreach (var trivia in Current.LeadingTrivia)
            foreach (var problem in trivia.Diagnostics)
                if (problem.Severity >= DiagnosticSeverity.Error && problem.Source == diagnostic.Source && problem.Span.Start <= diagnostic.Span.Start
                    && (lastReported is null || lastReported.Source != problem.Source || lastReported.Span.Start < problem.Span.Start))
                    lastReported = problem;
        if (!floodByBinder && lastReported is { } last && last.Source == diagnostic.Source)
        {
            var (at, before) = (diagnostic.Location, last.Location);
            if (at.Line == before.Line && at.Character >= before.Character && at.Character - before.Character <= 10) return [];
        }
        lastReported = diagnostic;
        return [diagnostic];
    }

    /// <summary>
    /// ReportNear for an error after which dcc64 37.0 reads on as if there were none, the parser recovering after it only if it
    /// was before: a procedural type's directive it refuses or does not know, of without object (ParseProceduralDirectives,
    /// ParseProceduralType), so that the errors after it, a type's declaration's or a variable's semicolon, go by dcc64's rule
    /// for errors close together (TypeDeclarationSemicolon, ParseVarDeclaration; TO-DO-PAS "Native Pascal: A Procedural Type's
    /// Other Directives, as dcc64", its probes: procedure message 5 + 1;, "';' expected" at 5 more than 10 columns after the
    /// E2070, left out within 10).
    /// </summary>
    ImmutableArray<AsterDiagnostic> ReportReadingOn(AsterDiagnostic diagnostic)
    {
        bool before = recovering;
        var reported = ReportNear(diagnostic);
        recovering = before;
        return reported;
    }

    /// <summary>
    /// Whether the parser is at the end of file and the file ends inside a conditional directive, dcc64 37.0's fatal E2280
    /// (the lexer's, on the end of file), after which dcc64 reports nothing there: no error at the end of file then (TO-DO-PAS
    /// "Native Pascal: The End of File Read More Than Once and Its Messages").
    /// </summary>
    bool EndsFatally
    {
        get
        {
            if (!AtEnd) return false;
            foreach (var diagnostic in Current.Diagnostics)
                if (diagnostic.Severity == DiagnosticSeverity.Fatal) return true;
            return false;
        }
    }

    /// <summary>
    /// Whether an error is forced at the current token, one of the source's own (ParseOptions.ForcedErrors), and what was
    /// expected there; not where a forced comma's skip stops (AtReadOn), which is no error.
    /// </summary>
    bool AtForcedError([NotNullWhen(true)] out string? expected)
    {
        expected = null;
        return ForcedAt(Current, out expected);
    }

    /// <summary>Whether an error is forced at a token of the source's own (ParseOptions.ForcedErrors) other than a forced comma's stop (ParseOptions.ReadOnAt) or a call's arguments that read a conditional expression on (ConditionalAt), and what was expected there.</summary>
    bool ForcedAt(SyntaxToken token, [NotNullWhen(true)] out string? expected)
    {
        expected = null;
        return forcedErrors is not null && token.Source == source && !token.IsMissing && forcedErrors.TryGetValue(token.Position, out expected)
            && expected != ParseOptions.ReadOnAt && !ReadsConditional(expected);
    }

    /// <summary>
    /// How a call's arguments opened at <paramref name="open"/> read on at an if after a System routine's call in them ended
    /// at a bracket or a word (ParseOptions.ConditionalInArguments, ConditionalInLastArgument, ConditionalArgument; the
    /// binder's CommaValue); null where they do not.
    /// </summary>
    string? ConditionalAt(SyntaxToken open) => forcedErrors is not null && open.Source == source && !open.IsMissing
        && forcedErrors.TryGetValue(open.Position, out var marker) && ReadsConditional(marker) ? marker : null;

    static bool ReadsConditional(string expected) => expected is ParseOptions.ConditionalInArguments or ParseOptions.ConditionalInLastArgument
        or ParseOptions.ConditionalArgument;

    /// <summary>
    /// Whether the current token is where dcc64 37.0 reads on after the value it reads after a System routine's forced comma
    /// (ParseOptions.ReadOnAt, the binder's CommaReadOn), at which that comma's skip stops (ForceSkip).
    /// </summary>
    bool AtReadOn() => forcedErrors is not null && Current.Source == source && !Current.IsMissing
        && forcedErrors.TryGetValue(Current.Position, out var expected) && expected == ParseOptions.ReadOnAt;

    /// <summary>
    /// An error forced at the current token (AtForcedError), which dcc64 37.0's parser finds by the types: E2029 there unless the
    /// parser is recovering, and that token and those after it skipped up to end or a word that stops the skip (StopsSkip), as
    /// dcc64 reads on after it, as after until among statements (ParseCompound; TO-DO-PAS "Native Pascal: Ranges in an Open
    /// Array's Bracketed List", "Native Pascal: Write(), WriteLn(), Read() and ReadLn() With Empty Parentheses", "Native
    /// Pascal: A Second E2029 After Include() and Exclude()"). The skipped tokens go before that word, and the statements
    /// around unwind to their block (skipPending), which takes the end as its own; at a word, its end is missing. A cut in a
    /// call's arguments in a statement skips from the token after the name after its dot alike (CutEnd). Where the binder
    /// marks the token where dcc64 reads on after the value it reads after a System routine's forced comma (AtReadOn: I :=
    /// A[Length(S, 1]; at the semicolon, I := Abs(Length(S, 1] J := 2; at J), the skip stops there and the statement ends
    /// there as after a cut read on from (cutEnd): the closing tokens around missing without a diagnostic, the first taking
    /// the skipped tokens, the statements read on from that token (TO-DO-PAS "Native Pascal: What Is Left of an Extra
    /// Argument in Brackets and a Variant's Field Type, as dcc64", its probes). In a repeat's statements (inRepeatList), the
    /// skip stops after a semicolon, which it takes, or at until, as at end or a word, the repeat reading its condition from
    /// there (repeatSkip, ParseRepeat), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a
    /// Skip Inside a repeat, and an Index's E2010 Counted Twice, as dcc64", its probes).
    /// </summary>
    void ForceSkip(string expected, bool afterComma = false)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        // The comma before an argument the error is forced at (ForcedAfterComma) goes without a diagnostic.
        if (afterComma) SkipInto(skipped, _ => []);
        // An empty expectation skips as after an error of the binder's, without one of its own (New(P, I) of a PInteger P,
        // dcc64 37.0's E2467 there).
        if (expected.Length > 0) SkipInto(skipped, expected);
        else
        {
            SkipInto(skipped, _ => []);
            recovering = true;
        }
        // Whether the tokens just skipped are a ] or a word that ends no statement where the binder forced a System routine's
        // arguments' end, "')' expected" (its ForceCallClose), and the closing tokens and such words after it.
        bool wordsEnded = false;
        while (!AtEnd && !AtReadOn() && !At(SyntaxKind.EndKeyword) && !StopsSkip(Current.Kind)
            && !(inRepeatList && Current.Kind is SyntaxKind.SemicolonToken or SyntaxKind.UntilKeyword))
        {
            bool wordEnds = SkippedAfterArguments(Current.Kind) && AtForcedError(out var ends) && ends == "')'";
            wordsEnded = wordEnds || wordsEnded && (At(SyntaxKind.CloseParenToken) || SkippedAfterArguments(Current.Kind));
            SkipInto(skipped, "'END'");
        }
        // A statement's word after them is where dcc64 37.0 reads on, as the binder then finds it (its CommaValue: ParseOptions.
        // ReadOnAt; I := Abs(Length(S, 1] if B then; TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What Else a
        // System Routine's Extra Argument Leaves, as dcc64"), so that a parse before the binder forced it there reads the
        // statements after it as dcc64 does, a later routine's forced comma among them.
        if (wordsEnded && StartsStatementWord(Current.Kind))
        {
            cutEnd = index;
            cutSkipped = skipped;
            return;
        }
        if (AtReadOn())
        {
            cutEnd = index;
            cutSkipped = skipped;
            return;
        }
        if (inRepeatList && At(SyntaxKind.SemicolonToken)) SkipInto(skipped, _ => []);
        tokens[index] = forcedSkipBefore = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        forcedSkipped = skipped.Count;
        (skipPending, skipLeft, repeatSkip) = (true, false, inRepeatList);
    }

    /// <summary>
    /// A cut in a call's arguments or in a parenthesized expression in a statement (AtCut, outside a statement's header), or
    /// an error forced at the parenthesis after a parenthesized type's name that a dot and a name follow ((TT).Y in a call's
    /// arguments; <paramref name="expected"/> "'('", the binder's ForceArgumentCut), as dcc64 37.0 reads on after it (TO-DO-PAS
    /// "Native Pascal: (X).Y With Y Far Along the Line, as dcc64", its probes): the cut's dot skipped without a diagnostic,
    /// E2029 at the name after it unless the parser is recovering ((TT).Y: at the parenthesis, the dot skipped, "')' expected"
    /// at the name), the name skipped, the statement ending there, the closing tokens around it missing without a diagnostic
    /// (cutEnd, MissingAtCutEnd). After the name, a semicolon, a name, a word that starts a statement, := or a word that ends the statements
    /// is read on from (WriteLn(X.   Y; J := 'a' binds J's assignment; ParseStatementList); at a closing parenthesis or
    /// bracket, a comma, then, do, of, to or '..' "'END' expected", at a dot E2066 "Missing operator or semicolon", and the
    /// tokens skipped from there as from a forced error (ForceSkip), as at any other token, without an error there. The errors
    /// after the name's are left to the binder's rule for errors close together (floodByBinder), which leaves them out within
    /// 10 columns of the errors before them, the binder's too (the call's E2035 at the name, its argument's E2671 at the dot).
    /// A name an operator follows, but =, starts the statement read on, the parser no longer recovering (WriteLn(X.   Y   +
    /// 1); E2014 'Integer' at the ')' after its E2029, the name's E2003 left out there, then "'END' expected" left out after
    /// it; WriteLn(X.   Y   + 'a') "'END' expected" there); after the name a colon or
    /// = is "':=' expected" (WriteLn(1, X.   Y   :3)), skipped from as "'END' expected" is, as dcc64 37.0 reads them
    /// (TO-DO-PAS "Native Pascal: (X).Y Far Along the Line Before an Operator or a Colon, and dcc64's Error Count After a
    /// Cut", its probes).
    /// </summary>
    void CutEnd(string? expected = null)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        if (expected is null && OperatorAfterCut(Peek(2).Kind))
        {
            var name = Peek(1);
            var wanted = forcedErrors![name.Position];
            SkipInto(skipped, _ => Report(AsterErrors.Expected(name.Source, name.Span, wanted, Describe(name))));
            recovering = false;
            cutEnd = index;
            cutSkipped = skipped;
            return;
        }
        expected ??= SkipCutDot(skipped);
        bool typeName = expected == "'('";
        SkipInto(skipped, expected);
        bool outerFlood = floodByBinder;
        floodByBinder = true;
        if (typeName)
        {
            SkipInto(skipped, _ => []);
            SkipInto(skipped, token => ReportNear(AsterErrors.Expected(token.Source, token.Span, "')'", Describe(token))));
        }
        var after = ImmutableArray<AsterDiagnostic>.Empty;
        bool readOn = At(SyntaxKind.SemicolonToken) || At(SyntaxKind.IdentifierToken) || At(SyntaxKind.ColonEqualsToken)
            || StartsStatementWord(Current.Kind) || IsStatementListEnd(Current.Kind);
        if (!readOn && EndsCompoundAfterStatement(Current.Kind))
            after = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "'END'", Describe(Current)));
        else if (!readOn && At(SyntaxKind.DotToken)) after = ReportNear(AsterErrors.MissingOperatorOrSemicolon(Current.Source, Current.Span));
        else if (!typeName && (At(SyntaxKind.ColonToken) || At(SyntaxKind.EqualsToken)))
            after = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "':='", Describe(Current)));
        floodByBinder = outerFlood;
        if (readOn)
        {
            cutEnd = index;
            cutSkipped = skipped;
            return;
        }
        if (!after.IsEmpty) SkipInto(skipped, _ => after);
        while (!AtEnd && !At(SyntaxKind.EndKeyword) && !StopsSkip(Current.Kind)) SkipInto(skipped, _ => []);
        tokens[index] = forcedSkipBefore = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        forcedSkipped = skipped.Count;
        (skipPending, skipLeft) = (true, false);
    }

    /// <summary>Whether a token after a cut's name is a binary operator but =, the statement read on from the name (CutEnd).</summary>
    static bool OperatorAfterCut(SyntaxKind kind) => kind is SyntaxKind.LessThanGreaterThanToken or SyntaxKind.LessThanToken
        or SyntaxKind.GreaterThanToken or SyntaxKind.LessThanEqualsToken or SyntaxKind.GreaterThanEqualsToken or SyntaxKind.InKeyword
        or SyntaxKind.IsKeyword or SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword
        or SyntaxKind.AsteriskToken or SyntaxKind.SlashToken or SyntaxKind.DivKeyword or SyntaxKind.ModKeyword or SyntaxKind.AndKeyword
        or SyntaxKind.ShlKeyword or SyntaxKind.ShrKeyword or SyntaxKind.AsKeyword;

    /// <summary>
    /// An error forced at the token after a type's name that is no class's read as a value (the binder's
    /// TypecastWithoutParenthesis: B := TRec; if TRec = R then), which dcc64 37.0 reads as a typecast whose parenthesis is
    /// missing (TO-DO-PAS "Native Pascal: A Type's Name as a Value Read as dcc64 Reads a Typecast Missing Its Parenthesis",
    /// its probes): E2029 "'(' expected" there unless the parser is recovering, that token skipped into the name's trailing
    /// trivia, so that its error comes before those at the next token, a word that ends the statements not skipped (B :=
    /// TRec end), and the expression ending at the name (castEnd): a statement after it E2066 at the next token
    /// (ParseStatementList), an if's or a while's header skipped from there as after a cut (ParseIf, ParseWhile, CastSkip).
    /// </summary>
    IdentifierNameSyntax TypecastSkip(IdentifierNameSyntax name)
    {
        var token = Current;
        var wanted = AsterErrors.Expected(token.Source, ErrorSpan(token), "'('", Describe(token));
        if (IsStatementListEnd(token.Kind))
        {
            ReportAtCurrent(Report(wanted));
            castEnd = index;
            return name;
        }
        var problems = token.Diagnostics;
        if (HasError(problems)) recovering = true;
        else problems = problems.AddRange(Report(wanted));
        var trailing = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        trailing.AddRange(name.Identifier.TrailingTrivia);
        trailing.AddRange(token.LeadingTrivia);
        trailing.Add(new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, token.Text, token.Position, token.Source, diagnostics: problems));
        trailing.AddRange(token.TrailingTrivia);
        tokens.RemoveAt(index);
        castEnd = index;
        return new IdentifierNameSyntax(name.Identifier.WithTrailingTrivia(trailing.ToImmutable()));
    }

    /// <summary>
    /// An error forced at a for-in loop's do whose variable is of a short string type of a length (for var M: string[3] in A
    /// do), which dcc64 37.0 reads as a for loop whose start value is the [3] in A after string: the do and the tokens after
    /// it skipped without a diagnostic, as dcc64 skips to the to it wants, up to end or begin (the binder forces it only
    /// where one of them comes first), where it wants the last bound, E2029 "Expression expected but 'END' found" (TO-DO-PAS
    /// "Native Pascal: string[N] in an Anonymous Method's Result, a Property's Index and a for-in Variable", its probes). The
    /// loop ends there: an end closes the statements around it, the nearest begin's; a begin's block dcc64 reads as the
    /// loop's statement (true).
    /// </summary>
    bool ForceSkipToStop(string expected)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        while (!AtEnd && !At(SyntaxKind.EndKeyword) && !At(SyntaxKind.BeginKeyword)) SkipInto(skipped, _ => []);
        var wanted = Report(AsterErrors.Expected(Current.Source, ErrorSpan(Current), expected, Describe(Current)));
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        ReportAtCurrent(wanted);
        return At(SyntaxKind.BeginKeyword);
    }

    /// <summary>
    /// Whether the current token is the dot of a cut: a dot after a name no scope declares, where the binder forced an error
    /// at the name after it (Binder.Cuts.cs), at which dcc64 37.0 ends what it reads in a statement's header or a call's
    /// arguments, to read on in its own way (TO-DO-PAS "Native Pascal: E2029 and the Statements dcc64 Skips After a Name
    /// Reported Undeclared"): ForceSkip from a call's arguments in a statement, CutSkip or CutSkipTo after a header.
    /// </summary>
    bool AtCut() => At(SyntaxKind.DotToken) && ForcedAt(Peek(1), out _);

    /// <summary>
    /// Whether the current token is a comma between a call's arguments and an error is forced at the token after it, the next
    /// argument's first (New(P, 1), Dispose(P, 1): dcc64 37.0's "Identifier expected" and "')' expected" there; New(P, I) of
    /// a PInteger P, its E2467 the binder's, with an empty expectation; TO-DO-PAS "Native Pascal: Str's E2066 and New's or
    /// Dispose's Second Argument, as dcc64"), and what was expected there.
    /// </summary>
    bool ForcedAfterComma([NotNullWhen(true)] out string? expected)
    {
        expected = null;
        return At(SyntaxKind.CommaToken) && ForcedAt(Peek(1), out expected);
    }

    /// <summary>A cut's dot (AtCut) taken out of the stream into <paramref name="skipped"/> without a diagnostic; what the error forced at the name after it says was expected.</summary>
    string SkipCutDot(ImmutableArray<SyntaxTrivia>.Builder skipped)
    {
        SkipInto(skipped, _ => []);
        return forcedErrors![Current.Position];
    }

    /// <summary>
    /// Whether the expression being read is a statement's header (ParseHeader: if's or while's condition, with's objects, for's
    /// bounds, case's selector), where a cut (AtCut) ends a call's arguments, a parenthesized expression and an index without a
    /// diagnostic, their closing token missing, for the statement to read on after it (CutSkip, CutSkipTo).
    /// </summary>
    bool inHeader;

    /// <summary>
    /// Whether the header being read is an if's or a while's condition (<see cref="ParseHeader"/>'s commaEnds), which an
    /// error forced at a System routine's comma before an argument beyond its last ends (AtHeaderComma), and how deep in
    /// brackets (an index's, a set's) the parser is in it, where such a comma does not end it.
    /// </summary>
    bool commaEndsHeader;
    int headerNesting;

    /// <summary>
    /// Whether the header being read is a for loop's first bound or a case's selector (<see cref="ParseHeader"/>'s
    /// inBrackets), which such a comma ends in brackets too (AtHeaderComma).
    /// </summary>
    bool commaEndsInBrackets;

    /// <summary>
    /// A statement's header read (inHeader); with <paramref name="commaEnds"/>, one a forced comma ends (commaEndsHeader), with
    /// <paramref name="inBrackets"/> in brackets too (commaEndsInBrackets).
    /// </summary>
    T ParseHeader<T>(Func<T> parse, bool commaEnds = false, bool inBrackets = false)
    {
        bool outer = inHeader;
        var (outerEnds, outerNesting, outerBrackets) = (commaEndsHeader, headerNesting, commaEndsInBrackets);
        inHeader = true;
        (commaEndsHeader, headerNesting, commaEndsInBrackets) = (commaEnds, 0, inBrackets);
        var header = parse();
        inHeader = outer;
        (commaEndsHeader, headerNesting, commaEndsInBrackets) = (outerEnds, outerNesting, outerBrackets);
        return header;
    }

    /// <summary>
    /// Whether the current token is a comma an error is forced at, "')' expected", before a System routine's argument beyond
    /// its last (the binder's LastArgument: Length(S, 1)), in an if's or a while's condition (commaEndsHeader), in
    /// parentheses and other calls' arguments too but in no brackets, which dcc64 37.0's error there ends, as a cut ends it
    /// (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes: if (Length(S, 1) =
    /// 0), if Odd(Length(S, 1))): the arguments and the parentheses around end there, missing without a diagnostic, for the
    /// statement to skip from it (CommaSkip). In a for loop's first bound and a case's selector, in an index's or a set's
    /// brackets too (commaEndsInBrackets), which dcc64 reads on from the to or the of after (TO-DO-PAS "Native Pascal: An
    /// Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its
    /// probes: for J := A[Length(S, 1)] to 2 do, case A[Length(S, 1)] of); the list of the brackets ends there too
    /// (ParseCommaList).
    /// </summary>
    bool AtHeaderComma() => commaEndsHeader && inHeader && (headerNesting == 0 || commaEndsInBrackets) && AtForcedComma();

    /// <summary>Whether the current token is a comma an error is forced at, "')' expected" (AtHeaderComma).</summary>
    bool AtForcedComma() => At(SyntaxKind.CommaToken) && AtForcedError(out var expected) && expected == "')'";

    /// <summary>
    /// A closing parenthesis or bracket; at a cut in a statement's header (inHeader) missing without a diagnostic, at a forced
    /// comma that ends an if's or a while's condition too (AtHeaderComma), where a cut ended the statement (MissingAtCutEnd),
    /// and where a cut ended a constant's value (MissingAtValueCut).
    /// </summary>
    SyntaxToken ExpectClosing(SyntaxKind kind) => index == cutEnd ? MissingAtCutEnd(kind)
        : AtValueCut ? MissingAtValueCut(kind) : inHeader && (AtCut() || AtHeaderComma()) ? MissingToken(kind, []) : Expect(kind);

    /// <summary>
    /// A closing token missing at the name a constant's value ended at after a dot (valueCut): the innermost's with dcc64
    /// 37.0's E2029 for it there, the others' without, as within 10 columns of it (TO-DO-PAS "Native Pascal: A Dot After an
    /// Undeclared Name in a Constant's Value, as dcc64", its probes: [Lost.X] "']' expected but identifier 'X' found", (A:
    /// Lost.X; B: 2) and Abs(Lost.X) "')' expected", Lost.X "';' expected"). The binder's E2003 at the name before the dot,
    /// which the parser does not see, decides whether dcc64 leaves that error out, and so the errors after it by its rule for
    /// errors close together: the parser's ReportNear counts from before it (Lost.X + 1: "'=' expected but '+' found" more
    /// than 10 columns after the E2003, the "';' expected" between them left out).
    /// </summary>
    SyntaxToken MissingAtValueCut(SyntaxKind kind)
    {
        if (valueCutClosed == valueCut) return MissingToken(kind, []);
        valueCutClosed = valueCut;
        var before = lastReported;
        var missing = MissingNear(kind, AsterErrors.Expected(Current.Source, ErrorSpan(Current), Describe(kind), Describe(Current)));
        lastReported = before;
        return missing;
    }

    /// <summary>
    /// A closing token missing without a diagnostic where a cut ended the statement (CutEnd): the first one made up takes
    /// the tokens the cut skipped, so that their errors come before those at the token after them (E2066 at a name there).
    /// </summary>
    SyntaxToken MissingAtCutEnd(SyntaxKind kind)
    {
        var skipped = cutSkipped ?? ImmutableArray.CreateBuilder<SyntaxTrivia>();
        cutSkipped = null;
        return MissingAfterSkipped(kind, skipped);
    }

    /// <summary>
    /// An error forced at a dot that ends a type declaration (class of TOuter.TInner; ParseClassType): E2029 there unless the
    /// parser is recovering, the dot skipped, as dcc64 37.0 takes it for the declaration's semicolon; an identifier after it
    /// that no '=' or '&lt;' follows is the next declaration's name, whose '=' dcc64 wants at the token after it ("'=' expected
    /// but ';' found", by its rule for errors close together, ReportNear), the tokens from there skipped up to the semicolon
    /// (TO-DO-PAS "Native Pascal: A Qualified Name After class of"). The skipped tokens go before the semicolon, which the
    /// declaration takes. Where <paramref name="atName"/>, the token the error is at is that name itself (a hint after a class
    /// reference's class: class of TObject deprecated, "';' expected but identifier 'deprecated' found"; TO-DO-PAS "Native
    /// Pascal: class of Where dcc64 Refuses It or Binds Its Name").
    /// </summary>
    void ForceDeclarationEnd(string expected, bool atName = false)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, expected);
        var wanted = ImmutableArray<AsterDiagnostic>.Empty;
        if (atName || At(SyntaxKind.IdentifierToken) && Peek(1).Kind is not (SyntaxKind.EqualsToken or SyntaxKind.LessThanToken))
        {
            if (!atName) SkipInto(skipped, _ => []);
            wanted = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "'='", Describe(Current)));
            if (!AtEnd && !IsSynchronizing(Current.Kind))
            {
                var first = wanted;
                wanted = [];
                SkipInto(skipped, _ => first);
                while (!AtEnd && !IsSynchronizing(Current.Kind)) SkipInto(skipped, _ => []);
            }
        }
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        ReportAtCurrent(wanted);
    }

    /// <summary>
    /// An error forced at the first dot of a declaration's type named past a name no scope declares (V: Unit1.TMissing;
    /// Binder.ForceQualifiedTypeEnd): E2029 there unless the parser is recovering, the type that name, the dot skipped; an
    /// identifier after it the next declaration's name, after which dcc64 37.0 wants <paramref name="separator"/> ('=' in a
    /// type section, ',' or ':' among variables and fields) or, a parameter's (no separator), its type: E2067 "Missing
    /// parameter type", by its rule for errors close together (ReportNear); the tokens from there skipped up to the
    /// semicolon, a parameter's closing parenthesis or a word that ends declarations, which the declaration takes (TO-DO-PAS
    /// "Native Pascal: The Parser Reading On After (X).Y, a Deprecated Enumeration and a Qualified Undeclared Type, as
    /// dcc64", its probes). Among variables and fields the dot alone is skipped, the declaration's semicolon missing without
    /// an error, and the name after it starts the next declaration, its names read on as after any names (ParseVarNames:
    /// W: Nope.TMissing; then I: Integer is TMissing and I of Integer; then const "Type expected but 'CONST' found"), the
    /// first error there left to the binder's rule for errors close together, as the dot's is (TO-DO-PAS "Native Pascal: The
    /// Binder's Forced Parser Errors in a Used Unit, as dcc64", its probes).
    /// </summary>
    void ForceQualifiedTypeEnd(string expected, string? separator)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        if (separator == "',' or ':'")
        {
            var before = lastReported;
            SkipInto(skipped, expected);
            lastReported = before;
            tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
            return;
        }
        SkipInto(skipped, expected);
        bool Ends() => AtEnd || IsSynchronizing(Current.Kind) || separator is null && At(SyntaxKind.CloseParenToken);
        var wanted = ImmutableArray<AsterDiagnostic>.Empty;
        if (At(SyntaxKind.IdentifierToken))
        {
            SkipInto(skipped, _ => []);
            bool separated = separator == "'='" ? At(SyntaxKind.EqualsToken) : At(SyntaxKind.ColonToken) || At(SyntaxKind.CommaToken);
            // The binder's E2003 at the first name, which the parser does not see, decides what dcc64 leaves out after it
            // (floodByBinder): the error at the dot within 10 columns of it, not the one after the next name.
            bool outerFlood = floodByBinder;
            floodByBinder = true;
            if (!separated)
                wanted = ReportNear(separator is null ? AsterErrors.MissingParameterType(Current.Source, ErrorSpan(Current))
                    : AsterErrors.Expected(Current.Source, ErrorSpan(Current), separator, Describe(Current)));
            floodByBinder = outerFlood;
        }
        if (!Ends())
        {
            var first = wanted;
            wanted = [];
            SkipInto(skipped, _ => first);
            while (!Ends()) SkipInto(skipped, _ => []);
        }
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        ReportAtCurrent(wanted);
    }

    /// <summary>
    /// An error forced at the '(' of a typecast that starts a subrange type (AnsiChar(#65)..AnsiChar(#90), set of
    /// Char(65)..Char(70), a variable's or a field's Byte(1)..5; ParseNamedType), which dcc64 37.0 reads as the type's name
    /// followed by a token it does not want: E2029 there unless the parser is recovering, the name the declaration's type.
    /// The tokens after it are skipped up to an identifier, which dcc64 takes for the next declaration's name, wanting
    /// <paramref name="separator"/> after it ('=' in a type section, ',' or ':' among variables and fields), then reading a
    /// type there: a '(' an enumeration's, whose first name a number or a string is not ("Identifier expected"), its tokens
    /// skipped up to a name, after which a semicolon is "',' or ')' expected", each by dcc64's rule for errors close together
    /// (ReportNear); then up to the semicolon or a word that ends declarations (IsSynchronizing), which the declaration takes
    /// (TO-DO-PAS "Native Pascal: E2011 for a Subrange Beyond Int64, and an Anonymous Enumeration's Subrange Named
    /// 'Enumeration'", its probes).
    /// </summary>
    void ForceTypeNameEnd(string expected, string? separator)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, expected);
        bool Ends() => AtEnd || IsSynchronizing(Current.Kind);
        var closing = ImmutableArray<AsterDiagnostic>.Empty;
        while (separator is not null && !Ends() && !At(SyntaxKind.IdentifierToken)) SkipInto(skipped, _ => []);
        if (separator is not null && At(SyntaxKind.IdentifierToken))
        {
            SkipInto(skipped, _ => []);
            bool separated = separator == "'='" ? At(SyntaxKind.EqualsToken) : At(SyntaxKind.ColonToken) || At(SyntaxKind.CommaToken);
            if (!Ends() && !separated)
            {
                bool enumeration = At(SyntaxKind.OpenParenToken);
                var wanted = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), separator, Describe(Current)));
                SkipInto(skipped, _ => wanted);
                if (enumeration && !Ends() && !At(SyntaxKind.IdentifierToken))
                {
                    var name = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Identifier", Describe(Current)));
                    SkipInto(skipped, _ => name);
                    while (!Ends() && !At(SyntaxKind.IdentifierToken)) SkipInto(skipped, _ => []);
                    if (At(SyntaxKind.IdentifierToken))
                    {
                        SkipInto(skipped, _ => []);
                        if (At(SyntaxKind.SemicolonToken))
                            closing = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "',' or ')'", Describe(Current)));
                    }
                }
            }
        }
        while (!Ends()) SkipInto(skipped, _ => []);
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        ReportAtCurrent(closing);
    }

    /// <summary>
    /// A token the source lacks, without a diagnostic, before the current token: a closing word after a forced error's skip
    /// (ForceSkip). The first one made up after the skip takes the skipped tokens from the word the skip stopped at, so that a
    /// diagnostic of a token missing at that word comes after theirs (';' expected but 'IF' found, after the procedure's end).
    /// </summary>
    SyntaxToken MissingAfterSkip(SyntaxKind kind)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        if (forcedSkipped > 0 && ReferenceEquals(Current, forcedSkipBefore))
        {
            var token = Current;
            skipped.AddRange(token.LeadingTrivia.Take(forcedSkipped));
            tokens[index] = token.WithLeadingTrivia(token.LeadingTrivia.RemoveRange(0, forcedSkipped));
        }
        forcedSkipped = 0;
        forcedSkipBefore = null;
        return MissingAfterSkipped(kind, skipped);
    }

    /// <summary>Diagnostics at the current token, which stays where it is: on an empty skipped-token trivia after its leading trivia.</summary>
    void ReportAtCurrent(ImmutableArray<AsterDiagnostic> diagnostics)
    {
        if (diagnostics.IsEmpty) return;
        var token = Current;
        tokens[index] = token.WithLeadingTrivia(token.LeadingTrivia.Add(
            new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, "", token.Position, token.Source, diagnostics: diagnostics)));
    }

    SyntaxToken? EatIf(SyntaxKind kind) => At(kind) ? Eat() : null;

    SyntaxToken Expect(SyntaxKind kind) => At(kind) ? Eat() : Missing(kind, Describe(kind));

    SyntaxToken ExpectIdentifier() => At(SyntaxKind.IdentifierToken) ? Eat() : Missing(SyntaxKind.IdentifierToken, "Identifier");

    /// <summary>A token the source lacks: empty, before the current token, with E2029 unless the parser is recovering.</summary>
    SyntaxToken Missing(SyntaxKind kind, string expected) =>
        Missing(kind, AsterErrors.Expected(Current.Source, ErrorSpan(Current), expected, Describe(Current)));

    /// <summary>
    /// Where an error found at a token is: the token's span, but for the end of file where dcc64 37.0 reports it. That is
    /// after the identifier the file's last token is, on its line, before dcc64 reads the end of file again (var I: Integer,
    /// if True, procedure X, WriteLn(X; TO-DO-PAS "Native Pascal: The End of File Read More Than Once and Its Messages", its
    /// probes), unless dcc64 reads no further after that name (plainName; a variable's or a unit's name has its own
    /// messages there, NoCommaOrColon, ParseUsesClause); else past the text's end (EndOfFileSpan).
    /// </summary>
    TextSpan ErrorSpan(SyntaxToken token)
    {
        if (token.Kind != SyntaxKind.EndOfFileToken) return token.Span;
        if (endOfFileReads == 0 && lastLexed is { Kind: SyntaxKind.IdentifierToken } name && name.Source == token.Source
            && !(plainName is { } plain && plain.Source == name.Source && plain.Position == name.Position))
            return new TextSpan(name.Span.End, 0);
        return EndOfFileSpan(token);
    }

    /// <summary>
    /// Past the text's end, where dcc64 37.0 reports an error at the end of file: on the line after the file's last (TO-DO-PAS
    /// "Native Pascal: The End of File's Line and Lone CR Line Ends"), and a line further down for each time it has read the
    /// end of file again (ReadEndOfFileAgain). SourceText.GetLinePosition and the driver put the offset Length + 1 + k at the
    /// start of the k-th line after that one. The tree's spans are not the diagnostic's, so they stay in the text.
    /// </summary>
    TextSpan EndOfFileSpan(SyntaxToken token) => new(token.Source.Length + 1 + endOfFileReads, 0);

    /// <summary>
    /// dcc64 37.0 reading the end of file again <paramref name="times"/> times, where it looks at the token after another
    /// (a uses clause after a heading) or takes the end of file after an error: its errors there then go that many lines
    /// further down, and the next one is reported, being on another line than the last (TO-DO-PAS "Native Pascal: The End of
    /// File Read More Than Once and Its Messages", its probes: program P; alone, "Declaration expected" three lines after).
    /// </summary>
    void ReadEndOfFileAgain(int times = 1)
    {
        endOfFileReads += times;
        recovering = false;
    }

    /// <summary>A token the source lacks, with <paramref name="diagnostic"/> unless the parser is recovering.</summary>
    SyntaxToken Missing(SyntaxKind kind, AsterDiagnostic diagnostic) => MissingToken(kind, Report(diagnostic));

    /// <summary>
    /// A token the source lacks, before the current token, with <paramref name="diagnostics"/>. Before the end of file whose
    /// trivia hold an error the lexer found (a comment the file ends in, E2057), it takes those trivia, so that their error
    /// comes before its own, as dcc64 37.0 reports them.
    /// </summary>
    SyntaxToken MissingToken(SyntaxKind kind, ImmutableArray<AsterDiagnostic> diagnostics)
    {
        var at = Current;
        var leading = ImmutableArray<SyntaxTrivia>.Empty;
        if (!diagnostics.IsEmpty && at.Kind == SyntaxKind.EndOfFileToken && HasTriviaError(at))
        {
            leading = at.LeadingTrivia;
            tokens[index] = at.WithLeadingTrivia([]);
        }
        return new SyntaxToken(kind, SyntaxKind.None, "", null, "", at.FullStart, leading, [], at.Source, diagnostics, isMissing: true,
            settings: at.Settings);
    }

    /// <summary>Whether an error is in a token's leading trivia.</summary>
    static bool HasTriviaError(SyntaxToken token)
    {
        foreach (var trivia in token.LeadingTrivia)
            if (HasError(trivia.Diagnostics)) return true;
        return false;
    }

    /// <summary>
    /// A token the source lacks, with <paramref name="diagnostic"/> by dcc64 37.0's rule for errors close together (ReportNear),
    /// even while the parser is recovering: E2066, "Missing operator or semicolon", which dcc64 reports so after another error
    /// (TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 After a Missing begin, in case Labels and After a Routine's
    /// Heading", its probes: A := 1, B := 2 and C := 3 on three lines without semicolons, an E2066 on the second and the third).
    /// </summary>
    SyntaxToken MissingNear(SyntaxKind kind, AsterDiagnostic diagnostic) => MissingToken(kind, ReportNear(diagnostic));

    IdentifierNameSyntax MissingName(string expected) => new(Missing(SyntaxKind.IdentifierToken, expected));

    /// <summary>
    /// Skips the current token, which is not the end of file: it becomes skipped-token trivia before the next, with its
    /// trivia, its diagnostics and E2029 for what was expected instead, unless the parser is recovering or the token is
    /// one the lexer already reported (a bad character).
    /// </summary>
    void Skip(string expected) => Skip(AsterErrors.Expected(Current.Source, Current.Span, expected, Describe(Current)));

    /// <summary>Skip with <paramref name="diagnostic"/>, by dcc64 37.0's rule for errors close together where <paramref name="near"/> (ReportNear), else unless the parser is recovering (Report).</summary>
    void Skip(AsterDiagnostic diagnostic, bool near = false)
    {
        var token = Current;
        var problems = token.Diagnostics;
        if (HasError(problems)) recovering = true;
        else problems = problems.AddRange(near ? ReportNear(diagnostic) : Report(diagnostic));
        var trivia = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        trivia.AddRange(token.LeadingTrivia);
        trivia.Add(new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, token.Text, token.Position, token.Source, diagnostics: problems));
        trivia.AddRange(token.TrailingTrivia);
        tokens.RemoveAt(index);
        var next = Current;
        trivia.AddRange(next.LeadingTrivia);
        tokens[index] = next.WithLeadingTrivia(trivia.ToImmutable());
    }

    /// <summary>
    /// Takes the current token, which is not the end of file, out of the stream as skipped-token trivia into
    /// <paramref name="into"/>, with its trivia, its diagnostics and E2029 for what was expected instead, as Skip does, for the
    /// token the caller then puts them before (TakeAfterSkipped, MissingAfterSkipped): so a diagnostic of a token missing
    /// after them comes after theirs (ParseCompound, ParseRepeat).
    /// </summary>
    void SkipInto(ImmutableArray<SyntaxTrivia>.Builder into, string expected) =>
        SkipInto(into, token => Report(AsterErrors.Expected(token.Source, token.Span, expected, Describe(token))));

    /// <summary>SkipInto with the diagnostics <paramref name="report"/> gives the token, where the lexer reported none in it.</summary>
    void SkipInto(ImmutableArray<SyntaxTrivia>.Builder into, Func<SyntaxToken, ImmutableArray<AsterDiagnostic>> report)
    {
        var token = Current;
        var problems = token.Diagnostics;
        if (HasError(problems)) recovering = true;
        else problems = problems.AddRange(report(token));
        into.AddRange(token.LeadingTrivia);
        into.Add(new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, token.Text, token.Position, token.Source, diagnostics: problems, settings: token.Settings));
        into.AddRange(token.TrailingTrivia);
        tokens.RemoveAt(index);
    }

    /// <summary>Takes the current token with the skipped tokens before its own leading trivia (SkipInto).</summary>
    SyntaxToken TakeAfterSkipped(ImmutableArray<SyntaxTrivia>.Builder skipped)
    {
        var token = Eat();
        return token.WithLeadingTrivia(skipped.ToImmutable().AddRange(token.LeadingTrivia));
    }

    /// <summary>A token the source lacks, without a diagnostic of its own, after the skipped tokens (SkipInto), before the current token.</summary>
    SyntaxToken MissingAfterSkipped(SyntaxKind kind, ImmutableArray<SyntaxTrivia>.Builder skipped)
    {
        var at = Current;
        return new SyntaxToken(kind, SyntaxKind.None, "", null, "", at.FullStart, skipped.ToImmutable(), [], at.Source, [], isMissing: true,
            settings: at.Settings);
    }

    /// <summary>
    /// E2029 at the end of file, unless the parser is recovering: for what was expected there, on an empty skipped-token trivia
    /// after the end of file's leading trivia, since the end of file is taken later (ParseDeclarations).
    /// </summary>
    void ReportAtEndOfFile(string expected)
    {
        var end = Current;
        var diagnostics = Report(AsterErrors.Expected(end.Source, ErrorSpan(end), expected, Describe(end)));
        if (diagnostics.IsEmpty) return;
        tokens[index] = end.WithLeadingTrivia(end.LeadingTrivia.Add(
            new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, "", end.Position, end.Source, diagnostics: diagnostics)));
    }

    /// <summary>A token as DCC names it in E2029: <c>'END'</c>, <c>';'</c>, <c>identifier 'X'</c>, <c>number</c>, <c>real constant</c>, <c>end of file</c>.</summary>
    static string Describe(SyntaxToken token) => token.Kind switch
    {
        SyntaxKind.EndOfFileToken => "end of file",
        SyntaxKind.IdentifierToken => $"identifier '{token.Text}'",
        SyntaxKind.IntegerLiteralToken => "number",
        SyntaxKind.RealLiteralToken => "real constant",
        SyntaxKind.StringLiteralToken => "string constant",
        _ when SyntaxFacts.IsReservedWord(token.Kind) => $"'{token.Text.ToUpperInvariant()}'",
        _ => $"'{token.Text}'",
    };

    /// <summary>An expected token as DCC names it: <c>';'</c>, <c>'END'</c>, <c>Identifier</c>.</summary>
    static string Describe(SyntaxKind kind)
    {
        if (kind == SyntaxKind.IdentifierToken) return "Identifier";
        string? text = SyntaxFacts.GetText(kind);
        if (text is null) return kind.ToString();
        return SyntaxFacts.IsPunctuation(kind) ? $"'{text}'" : $"'{text.ToUpperInvariant()}'";
    }

    // ----- Lists -----

    static SyntaxList<T> List<T>(List<T> items) where T : SyntaxNode => items.Count == 0 ? SyntaxList<T>.Empty() : new(items);

    static SeparatedSyntaxList<T> Separated<T>(List<object> items) where T : SyntaxNode =>
        items.Count == 0 ? SeparatedSyntaxList<T>.Empty() : new(items);

    // ----- Look-ahead -----

    /// <summary>
    /// Whether the <c>&lt;</c> at <paramref name="ahead"/> opens type arguments rather than a comparison: it is followed by type
    /// names (string, dotted identifiers, nested type arguments) separated by commas up to its <c>&gt;</c>, and the token
    /// after that cannot start an operand (TList&lt;Integer&gt;.Create, but A &lt; B, C &gt; D in a call's arguments).
    /// </summary>
    bool LooksLikeTypeArguments(int ahead)
    {
        if (!TryScanTypeArguments(ahead, out int after)) return false;
        return Peek(after).Kind switch
        {
            SyntaxKind.IdentifierToken or SyntaxKind.IntegerLiteralToken or SyntaxKind.RealLiteralToken or SyntaxKind.StringLiteralToken
                or SyntaxKind.NilKeyword or SyntaxKind.NotKeyword or SyntaxKind.AtToken or SyntaxKind.AtAtToken
                or SyntaxKind.InheritedKeyword => false,
            _ => true,
        };
    }

    /// <summary>Scans type arguments from the <c>&lt;</c> at <paramref name="ahead"/>; <paramref name="after"/> is the token after their <c>&gt;</c>.</summary>
    bool TryScanTypeArguments(int ahead, out int after)
    {
        int i = ahead + 1;
        int nesting = 1;
        after = 0;
        while (true)
        {
            // A type argument: string, or a dotted name with type arguments of its own, after any array of (TBox<array of
            // Integer>.Count, which dcc64 37.0 takes in an expression).
            while (Peek(i).Kind == SyntaxKind.ArrayKeyword && Peek(i + 1).Kind == SyntaxKind.OfKeyword) i += 2;
            var kind = Peek(i).Kind;
            if (kind == SyntaxKind.StringKeyword) i++;
            else if (kind == SyntaxKind.IdentifierToken)
            {
                i++;
                while (Peek(i).Kind == SyntaxKind.DotToken && Peek(i + 1).Kind == SyntaxKind.IdentifierToken) i += 2;
                if (Peek(i).Kind == SyntaxKind.LessThanToken)
                {
                    nesting++;
                    i++;
                    continue;
                }
            }
            else return false;

            // After it: a comma and the next argument, or the > of one or more lists.
            while (true)
            {
                kind = Peek(i).Kind;
                if (kind == SyntaxKind.CommaToken)
                {
                    i++;
                    break;
                }
                if (kind != SyntaxKind.GreaterThanToken) return false;
                i++;
                if (--nesting == 0)
                {
                    after = i;
                    return true;
                }
                // A nested list closed: its type may go on with a member (TOuter<T>.TInner).
                while (Peek(i).Kind == SyntaxKind.DotToken && Peek(i + 1).Kind == SyntaxKind.IdentifierToken) i += 2;
            }
        }
    }

    /// <summary>The index after the attribute lists (<c>[…] […]</c>) starting at <paramref name="ahead"/>, or it if there are none.</summary>
    int SkipAttributeLists(int ahead)
    {
        int i = ahead;
        while (Peek(i).Kind == SyntaxKind.OpenBracketToken)
        {
            int nesting = 0;
            do
            {
                var kind = Peek(i).Kind;
                if (kind == SyntaxKind.EndOfFileToken) return i;
                if (kind is SyntaxKind.OpenBracketToken or SyntaxKind.OpenParenToken) nesting++;
                else if (kind is SyntaxKind.CloseBracketToken or SyntaxKind.CloseParenToken) nesting--;
                i++;
            }
            while (nesting > 0);
        }
        return i;
    }

    // ----- The preprocessor's constants -----

    /// <summary>Declares a name declared outside routines and types to the preprocessor, for {$IF Declared(X)}.</summary>
    void Declare(SyntaxToken identifier)
    {
        if (depth == 0 && !identifier.IsMissing) Preprocessor.Declare(identifier.ValueText);
    }

    /// <summary>
    /// Declares a true constant to the preprocessor with its value where the parser can work it out from literals and the
    /// constants before it (for {$IF X > 1}), else as a name only. It is called before the token after the declaration is lexed.
    /// </summary>
    void DeclareConstant(SyntaxToken identifier, ExpressionSyntax value)
    {
        if (depth != 0 || identifier.IsMissing) return;
        if (Fold(value, 0) is { } known) Preprocessor.DeclareConstant(identifier.ValueText, known);
        else Preprocessor.Declare(identifier.ValueText);
    }

    /// <summary>A constant expression's value as the preprocessor's evaluator takes it (long, double, string, bool), or null.</summary>
    object? Fold(ExpressionSyntax expression, int level)
    {
        if (level > 64) return null;
        switch (expression)
        {
            case LiteralExpressionSyntax literal:
                return Normalize(literal.Token.Value);
            case IdentifierNameSyntax name:
                string text = name.Identifier.ValueText;
                if (text.Equals("True", StringComparison.OrdinalIgnoreCase)) return true;
                if (text.Equals("False", StringComparison.OrdinalIgnoreCase)) return false;
                return Preprocessor.TryGetConstant(text, out var value) ? Normalize(value) : null;
            case ParenthesizedExpressionSyntax parenthesized:
                return Fold(parenthesized.Expression, level + 1);
            case UnaryExpressionSyntax unary:
                return (unary.OperatorToken.Kind, Fold(unary.Operand, level + 1)) switch
                {
                    (SyntaxKind.MinusToken, long l) => -l,
                    (SyntaxKind.MinusToken, double d) => -d,
                    (SyntaxKind.PlusToken, long l) => l,
                    (SyntaxKind.PlusToken, double d) => d,
                    (SyntaxKind.NotKeyword, bool b) => !b,
                    (SyntaxKind.NotKeyword, long l) => ~l,
                    _ => null,
                };
            case BinaryExpressionSyntax binary when binary.SecondOperatorToken is null:
                var left = Fold(binary.Left, level + 1);
                var right = left is null ? null : Fold(binary.Right, level + 1);
                return right is null ? null : FoldBinary(binary.OperatorToken.Kind, left!, right);
            default:
                return null;
        }
    }

    static object? Normalize(object? value) => value switch
    {
        int i => (long)i,
        long l => l,
        ulong u when u <= long.MaxValue => (long)u,
        ulong u => (double)u,
        float f => (double)f,
        double or string or bool => value,
        _ => null,
    };

    static object? FoldBinary(SyntaxKind op, object left, object right)
    {
        if (left is long a && right is long b)
            return op switch
            {
                SyntaxKind.PlusToken => a + b,
                SyntaxKind.MinusToken => a - b,
                SyntaxKind.AsteriskToken => a * b,
                SyntaxKind.SlashToken => b == 0 ? null : (double)a / b,
                SyntaxKind.DivKeyword => b == 0 ? null : a / b,
                SyntaxKind.ModKeyword => b == 0 ? null : a % b,
                SyntaxKind.AndKeyword => a & b,
                SyntaxKind.OrKeyword => a | b,
                SyntaxKind.XorKeyword => a ^ b,
                SyntaxKind.ShlKeyword => a << (int)(b & 63),
                SyntaxKind.ShrKeyword => (long)((ulong)a >> (int)(b & 63)),
                _ => Compare(op, a.CompareTo(b)),
            };
        if (left is long or double && right is long or double)
        {
            double x = Convert.ToDouble(left), y = Convert.ToDouble(right);
            return op switch
            {
                SyntaxKind.PlusToken => x + y,
                SyntaxKind.MinusToken => x - y,
                SyntaxKind.AsteriskToken => x * y,
                SyntaxKind.SlashToken => y == 0 ? null : x / y,
                _ => Compare(op, x.CompareTo(y)),
            };
        }
        if (left is string s && right is string t)
            return op == SyntaxKind.PlusToken ? s + t : Compare(op, string.CompareOrdinal(s, t));
        if (left is bool p && right is bool q)
            return op switch
            {
                SyntaxKind.AndKeyword => p && q,
                SyntaxKind.OrKeyword => p || q,
                SyntaxKind.XorKeyword => p ^ q,
                _ => Compare(op, p.CompareTo(q)),
            };
        return null;
    }

    static object? Compare(SyntaxKind op, int order) => op switch
    {
        SyntaxKind.EqualsToken => order == 0,
        SyntaxKind.LessThanGreaterThanToken => order != 0,
        SyntaxKind.LessThanToken => order < 0,
        SyntaxKind.GreaterThanToken => order > 0,
        SyntaxKind.LessThanEqualsToken => order <= 0,
        SyntaxKind.GreaterThanEqualsToken => order >= 0,
        _ => null,
    };
}
