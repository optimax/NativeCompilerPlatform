// Compilation units (TO-DO-PAS "Aster: The Parser"): a program or library (with or without its heading), a unit, or a
// package. A source ends with end. and Delphi reads nothing after it, so neither does the parser: the rest of the file is
// the end-of-file token's ignored-text trivia, with W1011 where it holds a comment or text, as dcc64 37.0 warns of it.
using System.Collections.Immutable;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace NativePascal.Aster;

internal sealed partial class Parser
{
    /// <summary>
    /// The source's program, library, unit or package. A source nested deeper than the thread's stack holds (some
    /// thousand levels on a 1 MB stack) is not parsed: <see cref="Eat"/> stops the parser, and the unit is
    /// <see cref="NestedTooDeeply"/>'s.
    /// </summary>
    public CompilationUnitSyntax ParseCompilationUnit()
    {
        try
        {
            if (At(SyntaxKind.UnitKeyword) || AtWord(SyntaxKind.PartialKeyword) && Peek(1).Kind == SyntaxKind.UnitKeyword) return ParseUnit();
            if (AtWord(SyntaxKind.PackageKeyword) && Peek(1).Kind == SyntaxKind.IdentifierToken) return ParsePackage();
            return ParseProgram();
        }
        catch (InsufficientExecutionStackException)
        {
            return NestedTooDeeply();
        }
    }

    /// <summary>
    /// The unit of a source nested too deeply for the parser: a program of nothing but its missing dot, with NP1014 at the
    /// token where the parser stopped, and its end of file, before which every token of the source is skipped, those the
    /// parser read and the rest, so that the tree still prints the source back. The lexer's diagnostics stay on their tokens.
    /// </summary>
    ProgramSyntax NestedTooDeeply()
    {
        var at = Current;
        while (tokens[^1].Kind != SyntaxKind.EndOfFileToken) tokens.Add(lexer.Next());
        var trivia = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        for (int i = 0; i < tokens.Count - 1; i++)
        {
            var token = tokens[i];
            trivia.AddRange(token.LeadingTrivia);
            trivia.Add(new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, token.Text, token.Position, token.Source, diagnostics: token.Diagnostics));
            trivia.AddRange(token.TrailingTrivia);
        }
        var endOfFile = tokens[^1];
        trivia.AddRange(endOfFile.LeadingTrivia);
        endOfFile = endOfFile.WithLeadingTrivia(trivia.ToImmutable());
        var dot = new SyntaxToken(SyntaxKind.DotToken, SyntaxKind.None, "", null, "", endOfFile.FullStart, [], [], endOfFile.Source,
            [AsterErrors.NestedTooDeeply(at.Source, at.Span)], isMissing: true, settings: endOfFile.Settings);
        return new ProgramSyntax(null, null, null, null, null, SyntaxList<DeclarationSyntax>.Empty(), null, null, dot, null, endOfFile);
    }

    /// <summary>
    /// A program or a library. Its name may be left out after the keyword (program;), as dcc64 37.0 takes it. Where the end of
    /// file follows its heading, dcc64 reads it twice more before "Declaration expected", which it reports three lines after
    /// the file's last; after a uses clause that the end of file cuts short, once more (TO-DO-PAS "Native Pascal: The End of
    /// File Read More Than Once and Its Messages", its probes; ReadEndOfFileAgain).
    /// </summary>
    ProgramSyntax ParseProgram()
    {
        SyntaxToken? keyword = null, semicolon = null;
        NameSyntax? name = null;
        ProgramParameterListSyntax? parameters = null;
        if (At(SyntaxKind.ProgramKeyword) || At(SyntaxKind.LibraryKeyword))
        {
            keyword = Eat();
            name = At(SyntaxKind.IdentifierToken) ? ParseName(typeContext: false) : null;
            if (At(SyntaxKind.OpenParenToken))
            {
                var open = Eat();
                var names = ParseCommaList(ParseIdentifierName);
                parameters = new ProgramParameterListSyntax(open, names, Expect(SyntaxKind.CloseParenToken));
            }
            semicolon = Expect(SyntaxKind.SemicolonToken);
            if (AtEnd) ReadEndOfFileAgain(2);
        }
        var uses = At(SyntaxKind.UsesKeyword) ? ParseUsesClause() : null;
        if (uses is { Semicolon.IsMissing: true } && AtEnd) ReadEndOfFileAgain();
        var declarations = ParseDeclarations(DeclarationContext.Program);
        // After a stray token's error the end of file ends them: the block missing without a diagnostic, "'.' expected" there
        // (strayAtEndOfFile).
        bool strayAtEnd = strayAtEndOfFile;
        CompoundStatementSyntax? body = null;
        SyntaxToken? end = null;
        if (At(SyntaxKind.EndKeyword)) end = Eat();
        else body = ParseCompound(block: true);
        if (strayAtEnd) recovering = false;
        // The dot missing is reported whether the parser is recovering or not, but at the end of file and at the token of the
        // last error reported, dcc64 37.0's rule for errors close together left to the binder (floodByBinder), which applies
        // it among its own errors too: after "'END' expected but 'BEGIN' found" (a class's end missing before the program's
        // block), "'.' expected" at end; on the next line, and after a pointer's target's E2003 at its type section's end, as
        // dcc64's probes show (TO-DO-PAS "Native Pascal: class of as a Typed Constant's Type, ^class of, and an Anonymous
        // Class Body to the Program's End, as dcc64").
        SyntaxToken dot;
        if (At(SyntaxKind.DotToken) || AtEnd
            || lastReported is { } last && last.Source == Current.Source && last.Span.Start == Current.Span.Start)
            dot = Expect(SyntaxKind.DotToken);
        else
        {
            bool outerFlood = floodByBinder;
            floodByBinder = true;
            dot = MissingNear(SyntaxKind.DotToken, AsterErrors.Expected(Current.Source, ErrorSpan(Current), "'.'", Describe(Current)));
            floodByBinder = outerFlood;
        }
        ProgramRestSyntax? rest = null;
        SyntaxToken endOfFile;
        if (dot.IsMissing && !AtEnd) (rest, endOfFile) = ParseProgramRest(dot);
        else endOfFile = ParseEndOfFile(dot);
        return new ProgramSyntax(keyword, name, parameters, semicolon, uses, declarations, body, end, dot, rest, endOfFile);
    }

    /// <summary>
    /// The rest of a program after its block's end where its dot is missing, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal:
    /// The Parser's Recovery After finalization; Inside a Routine", its probes): declarations and a block once more, their
    /// errors reported ("Declaration expected" at the end of file among the declarations), then the dot; where that block's
    /// dot is missing too, W1011 at the token after its end, the text from that token on ignored. The binder binds what this
    /// reads, as dcc64 binds it (TO-DO-PAS "Native Pascal: class of as a Typed Constant's Type, ^class of, and an Anonymous
    /// Class Body to the Program's End, as dcc64", its probes): the declarations the program's, the block after its own. At
    /// the end of file after tokens skipped there, nothing more is reported but after a routine's semicolon missing
    /// (ParseDeclarations' rest), and where the declarations end the recovery from the dot's error is over (EndRestRecovery),
    /// as dcc64 reads them (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64", its
    /// probes: end; then ; alone, nothing; then begin alone, "Statement expected").
    /// </summary>
    (ProgramRestSyntax Syntax, SyntaxToken EndOfFile) ParseProgramRest(SyntaxToken missingDot)
    {
        var dotError = DotError(missingDot);
        var declarations = ParseDeclarations(DeclarationContext.Program, rest: true);
        if (AtEnd)
        {
            var diagnostics = Report(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Declaration", Describe(Current)));
            var atEnd = Eat();
            if (!diagnostics.IsEmpty)
                atEnd = atEnd.WithLeadingTrivia(atEnd.LeadingTrivia.Add(
                    new SyntaxTrivia(SyntaxKind.SkippedTokensTrivia, "", atEnd.Position, atEnd.Source, diagnostics: diagnostics)));
            return (new ProgramRestSyntax(declarations, null, null, null), atEnd);
        }
        SyntaxToken? endKeyword = null;
        CompoundStatementSyntax? block = null;
        EndRestRecovery(dotError);
        if (At(SyntaxKind.EndKeyword)) endKeyword = Eat();
        else block = ParseCompound(block: true);
        SyntaxToken last = endKeyword ?? block!.EndKeyword;
        SyntaxToken? dot = null;
        ImmutableArray<AsterDiagnostic> ignored;
        if (At(SyntaxKind.DotToken))
        {
            last = dot = Eat();
            ignored = TextAfterDot(dot);
        }
        else if (AtEnd) return (new ProgramRestSyntax(declarations, block, endKeyword, null), Eat());
        else ignored = Warned(AsterErrors.TextAfterFinalEnd(Current.Source, Current.Span), last.Settings);
        // The text after the dot, or after the end W1011 is reported after, ignored, as after a program's end (ParseEndOfFile).
        tokens.RemoveRange(index, tokens.Count - index);
        tokens.Add(lexer.EndOfFileAfter(last, ignored));
        return (new ProgramRestSyntax(declarations, block, endKeyword, dot), Eat());
    }

    /// <summary>
    /// W1011 for the text after a source's final dot, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: W1011 for a Comment
    /// After end.", its probes): white space and // comments are nothing; a { } or (* *) comment, a directive's braces too,
    /// is W1011 at its end, the end of the file for one left open; anything else at its first word. One warning, at the first
    /// such text, of a program, a library and a unit alike; none where {$WARNINGS OFF} is in force at the dot.
    /// </summary>
    static ImmutableArray<AsterDiagnostic> TextAfterDot(SyntaxToken dot)
    {
        var text = dot.Source.Text;
        int at = dot.Span.End;
        while (at < text.Length)
        {
            if (text[at] <= ' ') at++;
            else if (string.CompareOrdinal(text, at, "//", 0, 2) == 0)
            {
                int lineEnd = text.IndexOfAny(['\r', '\n'], at);
                at = lineEnd < 0 ? text.Length : lineEnd;
            }
            else break;
        }
        if (at >= text.Length) return [];
        TextSpan span;
        if (text[at] == '{')
        {
            int close = text.IndexOf('}', at + 1);
            span = close < 0 ? new TextSpan(text.Length, 0) : new TextSpan(close, 1);
        }
        else if (string.CompareOrdinal(text, at, "(*", 0, 2) == 0)
        {
            int close = text.IndexOf("*)", at + 2, StringComparison.Ordinal);
            span = close < 0 ? new TextSpan(text.Length, 0) : new TextSpan(close, 2);
        }
        else
        {
            int end = at;
            while (end < text.Length && text[end] > ' ') end++;
            span = TextSpan.FromBounds(at, end);
        }
        return Warned(AsterErrors.TextAfterFinalEnd(dot.Source, span), dot.Settings);
    }

    /// <summary>A warning where the settings in force let it be given: none under {$WARNINGS OFF}, as dcc64 37.0 leaves it out.</summary>
    static ImmutableArray<AsterDiagnostic> Warned(AsterDiagnostic warning, CompilerSettings settings) =>
        settings.Option("WARNINGS") == "OFF" ? [] : [warning];

    /// <summary>
    /// A unit. Where the end of file cuts it short, dcc64 37.0 reads it again at each part (TO-DO-PAS "Native Pascal: The End of
    /// File Read More Than Once and Its Messages", its probes; ReadEndOfFileAgain): once after the heading, before "'INTERFACE'
    /// expected"; once after interface or implementation, looking for uses, and after a uses clause it cuts short; and once
    /// after the interface's declarations, which end there with "Declaration expected", the implementation missing without
    /// an error of its own, its declarations "Declaration expected" a line further down. A section of statements that the end
    /// of file ends after initialization or finalization is "'END' expected" too (after begin, a block, it is not).
    /// finalization follows initialization alone: after the implementation's declarations it is "Declaration expected", after
    /// begin "'END' expected", and its section is read on all the same, its statements bound, as dcc64 37.0 refuses it and
    /// reads on (TO-DO-PAS "Native Pascal: finalization Without initialization Refused as dcc64", its probes). Where a token
    /// other than its dot follows its end, what follows is read once more (ParseUnitRest).
    /// </summary>
    UnitSyntax ParseUnit()
    {
        var partialKeyword = AtWord(SyntaxKind.PartialKeyword) ? Eat() : null;
        var unitKeyword = Eat();
        var name = ParseName(typeContext: false);
        var hints = ParseHints();
        var semicolon = Expect(SyntaxKind.SemicolonToken);

        if (AtEnd) ReadEndOfFileAgain();
        var interfaceKeyword = Expect(SyntaxKind.InterfaceKeyword);
        var interfaceUses = ParseSectionUses();
        var interfaceDeclarations = ParseDeclarations(DeclarationContext.Interface);
        // After a stray token's error the end of file ends them, "'IMPLEMENTATION' expected" there (strayAtEndOfFile).
        bool interfaceStray = strayAtEndOfFile;
        if (At(SyntaxKind.InitializationKeyword) || At(SyntaxKind.FinalizationKeyword))
            interfaceDeclarations = List<DeclarationSyntax>([.. interfaceDeclarations, ParseInterfaceStatements()]);
        var interfaceSection = new InterfaceSectionSyntax(interfaceKeyword, interfaceUses, interfaceDeclarations);

        SyntaxToken implementationKeyword;
        UsesClauseSyntax? implementationUses = null;
        if (AtEnd && interfaceStray)
        {
            recovering = false;
            implementationKeyword = Missing(SyntaxKind.ImplementationKeyword, "'IMPLEMENTATION'");
            ReadEndOfFileAgain();
        }
        else if (AtEnd)
        {
            ReadEndOfFileAgain();
            implementationKeyword = MissingAfterSkipped(SyntaxKind.ImplementationKeyword, ImmutableArray.CreateBuilder<SyntaxTrivia>());
        }
        else
        {
            implementationKeyword = Expect(SyntaxKind.ImplementationKeyword);
            implementationUses = ParseSectionUses();
        }
        var implementationSection = new ImplementationSectionSyntax(implementationKeyword, implementationUses,
            ParseDeclarations(DeclarationContext.Implementation));
        // After a stray token's error the end of file ends them: the unit's end missing without a diagnostic, "'.' expected"
        // there (strayAtEndOfFile).
        bool implementationStray = strayAtEndOfFile;

        var (initialization, finalization) = ParseUnitSections();
        // A section's statements cut, its skip stopped at a word: the unit's end missing there, what follows read once more.
        bool cutAtWord = sectionCut is not null && !At(SyntaxKind.EndKeyword) && !AtEnd;
        SyntaxToken end, dot;
        if (sectionCut is null && (At(SyntaxKind.AsmKeyword) || AtStatementsEnd()))
            (end, dot) = AsmEndsUnit(initialization, finalization, rest: false);
        else
        {
            end = ExpectUnitEnd();
            if (implementationStray) recovering = false;
            dot = Expect(SyntaxKind.DotToken);
        }
        UnitRestSyntax? rest = null;
        SyntaxToken endOfFile;
        if (dot.IsMissing && (!end.IsMissing || cutAtWord) && !AtEnd) (rest, endOfFile) = ParseUnitRest(dot);
        else endOfFile = ParseEndOfFile(dot);
        return new UnitSyntax(partialKeyword, unitKeyword, name, hints, semicolon, interfaceSection, implementationSection, initialization, finalization,
            end, dot, rest, endOfFile);
    }

    /// <summary>
    /// The initialization (or begin) and finalization sections after a unit's implementation's declarations, or after its
    /// rest's (ParseUnitRest); after an initialization's statements cut (sectionCut), a finalization is the rest's.
    /// </summary>
    (InitializationSectionSyntax? Initialization, FinalizationSectionSyntax? Finalization) ParseUnitSections()
    {
        InitializationSectionSyntax? initialization = null;
        FinalizationSectionSyntax? finalization = null;
        if (At(SyntaxKind.InitializationKeyword) || At(SyntaxKind.BeginKeyword))
        {
            var keyword = Eat();
            initialization = new InitializationSectionSyntax(keyword, ParseSectionStatements(finalization: false));
            EndSectionSkip();
            if (AtEnd && keyword.Kind == SyntaxKind.InitializationKeyword) recovering = false;
        }
        if (sectionCut is null && At(SyntaxKind.FinalizationKeyword))
        {
            if (initialization?.Keyword.Kind != SyntaxKind.InitializationKeyword)
                ReportAtCurrent(Report(AsterErrors.Expected(Current.Source, Current.Span, initialization is null ? "Declaration" : "'END'",
                    Describe(Current))));
            var keyword = Eat();
            finalization = new FinalizationSectionSyntax(keyword, ParseSectionStatements(finalization: true));
            EndSectionSkip();
            // The end of file after it is "'END' expected" too after an initialization section's, not after a begin
            // section's or none (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64",
            // its probes).
            if (AtEnd && initialization?.Keyword.Kind == SyntaxKind.InitializationKeyword) recovering = false;
        }
        return (initialization, finalization);
    }

    /// <summary>
    /// Where a rest's declarations end after the dot's error ("'.' expected", <paramref name="dotError"/>), no other error
    /// reported since it, the recovery from it is over, as dcc64 37.0 reads on there (TO-DO-PAS "Native Pascal: W1011 After a
    /// Unit's Final Dot Written as a Semicolon, as dcc64", its probes: end; then begin at the end of file, "Statement
    /// expected"; a unit's finalization "Declaration expected", a program's initialization "'BEGIN' expected"); not where the
    /// dot's error was left out after another (a program's finalization; among its block's statements, its "'END' expected"
    /// alone), nor at a unit's asm, which a routine's error before it ends (AsmEndsUnit), nor at the token the dot's error is
    /// at, where dcc64 reports no second error (a section's statements cut at finalization or begin, ExpectUnitEnd).
    /// </summary>
    void EndRestRecovery(AsterDiagnostic? dotError)
    {
        if (dotError is not null && ReferenceEquals(lastReported, dotError) && !At(SyntaxKind.AsmKeyword) && !AtStatementsEnd()
            && !(dotError.Source == Current.Source && dotError.Span.Start == Current.Span.Start)) recovering = false;
    }

    /// <summary>The error a missing dot reported, the last one reported; null where it was left out (EndRestRecovery).</summary>
    AsterDiagnostic? DotError(SyntaxToken missingDot) => HasError(missingDot.Diagnostics) ? lastReported : null;

    /// <summary>
    /// The rest of a unit after its end where a token other than its dot follows it ("'.' expected but ';' found": an end;
    /// among its implementation's routines, or an asm statement's end in one of them, which dcc64 37.0 for Win64 takes for
    /// the unit's), as dcc64 reads it (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as
    /// dcc64", its probes): its implementation's declarations, its sections and an end once more, their errors reported (where
    /// the declarations end, the recovery from the dot's error over: EndRestRecovery), then the dot; where that end's dot is
    /// missing too, W1011 at the token after it, the text from there ignored, as after a program's rest (ParseProgramRest);
    /// an asm statement that ends a routine there takes its block's end for that end (AsmEndsUnit). The binder binds what
    /// this reads as the implementation's, after the unit's own.
    /// </summary>
    (UnitRestSyntax Syntax, SyntaxToken EndOfFile) ParseUnitRest(SyntaxToken missingDot)
    {
        var dotError = DotError(missingDot);
        var declarations = ParseDeclarations(DeclarationContext.Implementation, rest: true);
        if (AtEnd) return (new UnitRestSyntax(declarations, null, null, null, null), Eat());
        EndRestRecovery(dotError);
        var (initialization, finalization) = ParseUnitSections();
        if (sectionCut is null && (At(SyntaxKind.AsmKeyword) || AtStatementsEnd()))
        {
            var (asmEnd, asmDot) = AsmEndsUnit(initialization, finalization, rest: true);
            return (new UnitRestSyntax(declarations, initialization, finalization, asmEnd, asmDot.IsMissing ? null : asmDot),
                ParseEndOfFile(asmDot));
        }
        var end = ExpectUnitEnd();
        if (end.IsMissing) return (new UnitRestSyntax(declarations, initialization, finalization, end, null), ParseEndOfFile(end));
        if (AtEnd) return (new UnitRestSyntax(declarations, initialization, finalization, end, null), Eat());
        ImmutableArray<AsterDiagnostic> ignored;
        SyntaxToken last = end;
        SyntaxToken? dot = null;
        if (At(SyntaxKind.DotToken))
        {
            last = dot = Eat();
            ignored = TextAfterDot(dot);
        }
        else ignored = Warned(AsterErrors.TextAfterFinalEnd(Current.Source, Current.Span), end.Settings);
        // The text after the dot, or after the end W1011 is reported after, ignored, as after a unit's end (ParseEndOfFile).
        tokens.RemoveRange(index, tokens.Count - index);
        tokens.Add(lexer.EndOfFileAfter(last, ignored));
        return (new UnitRestSyntax(declarations, initialization, finalization, end, dot), Eat());
    }

    /// <summary>
    /// The end of a unit whose section's statements, or whose implementation's last routine's, an asm statement ended
    /// (RefusedAsm), as dcc64 37.0 for Win64 reads it (TO-DO-PAS "Native Pascal: E1025 for an asm Statement, as dcc64", its
    /// probes): after an initialization or a finalization section "'END' expected" at it, which follows its E1025 (after a
    /// begin section nothing), the asm block skipped up to its end, which is the unit's, then its dot, else W1011 at the
    /// token after it, the text from there ignored; after a routine's, "'.' expected" after that end, what follows read
    /// once more (ParseUnitRest), and in that <paramref name="rest"/> its dot, else W1011, as after a section (TO-DO-PAS
    /// "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64", its probes).
    /// </summary>
    (SyntaxToken End, SyntaxToken Dot) AsmEndsUnit(InitializationSectionSyntax? initialization, FinalizationSectionSyntax? finalization,
        bool rest)
    {
        bool statements = initialization is not null || finalization is not null;
        if (finalization is not null || initialization?.Keyword.Kind == SyntaxKind.InitializationKeyword) recovering = false;
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, "'END'");
        while (!AtEnd && !At(SyntaxKind.EndKeyword)) SkipInto(skipped, _ => []);
        if (AtEnd)
        {
            var missing = MissingAfterSkipped(SyntaxKind.EndKeyword, skipped);
            return (missing, rest ? MissingToken(SyntaxKind.DotToken, []) : Expect(SyntaxKind.DotToken));
        }
        var end = TakeAfterSkipped(skipped);
        if (!statements) recovering = false;
        if (At(SyntaxKind.DotToken) || !statements && !rest) return (end, Expect(SyntaxKind.DotToken));
        var ignored = Warned(AsterErrors.TextAfterFinalEnd(Current.Source, Current.Span), end.Settings);
        tokens.RemoveRange(index, tokens.Count - index);
        tokens.Add(lexer.EndOfFileAfter(end, ignored));
        return (end, MissingToken(SyntaxKind.DotToken, []));
    }

    /// <summary>
    /// The uses clause of a unit's section, if one follows its keyword; the end of file right after the keyword, or cutting
    /// the clause short, read again (ParseUnit).
    /// </summary>
    UsesClauseSyntax? ParseSectionUses()
    {
        if (AtEnd) ReadEndOfFileAgain();
        if (!At(SyntaxKind.UsesKeyword)) return null;
        var uses = ParseUsesClause();
        if (uses.Semicolon.IsMissing && AtEnd) ReadEndOfFileAgain();
        return uses;
    }

    /// <summary>
    /// The statements of a unit's initialization (or begin) or finalization section, as dcc64 37.0 reads them (TO-DO-PAS
    /// "Native Pascal: A Unit's Sections After initialization and finalization Read as dcc64", its probes): an initialization
    /// after them, or a finalization after a finalization's, is "'END' expected", an initialization after a semicolon
    /// "Statement expected" before it, and the section goes on after that word, its statements bound. Statements that end at
    /// a token after a statement that ends none (AtStatementsCut: I := 2 ), an else) are "'END' expected" there, the tokens
    /// from there skipped up to end or a word that stops the skip (SkipCut), for the unit's end (sectionCut, ExpectUnitEnd),
    /// as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Unit's Initialization and a try Statement Ended at a Token That
    /// Ends None, as dcc64", its probes).
    /// </summary>
    SeparatedSyntaxList<StatementSyntax> ParseSectionStatements(bool finalization)
    {
        var items = new List<object>();
        while (true)
        {
            var list = ParseStatementList(compound: true);
            for (int i = 0; i < list.Count; i++)
            {
                if (items.Count % 2 == 1) items.Add(MissingToken(SyntaxKind.SemicolonToken, []));
                items.Add(list[i]);
                if (i < list.SeparatorCount) items.Add(list.GetSeparator(i));
            }
            if (AtStatementsCut)
            {
                sectionCut = SkipCut(token => Report(AsterErrors.Expected(token.Source, token.Span, "'END'", Describe(token))));
                break;
            }
            if (skipPending || !(At(SyntaxKind.InitializationKeyword) || finalization && At(SyntaxKind.FinalizationKeyword))) break;
            var wanted = ImmutableArray<AsterDiagnostic>.Empty;
            if (At(SyntaxKind.InitializationKeyword) && tokens[index - 1].Kind == SyntaxKind.SemicolonToken)
                wanted = Report(AsterErrors.Expected(Current.Source, Current.Span, "Statement", Describe(Current)));
            var end = AsterErrors.Expected(Current.Source, Current.Span, "'END'", Describe(Current));
            wanted = wanted.IsEmpty ? Report(end) : wanted.Add(end);
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, _ => wanted);
            tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        }
        return Separated<StatementSyntax>(items);
    }

    /// <summary>The tokens skipped from a cut that ended a unit's section's statements (ParseSectionStatements), for the unit's end (ExpectUnitEnd).</summary>
    ImmutableArray<SyntaxTrivia>.Builder? sectionCut;

    /// <summary>
    /// A unit's end after its sections. After a section's statements cut (sectionCut), the end the skip stopped at, after the
    /// skipped tokens, else missing after them without a diagnostic, so that "'.' expected" is at the word there and what
    /// follows is read once more (ParseUnitRest), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Unit's Initialization
    /// and a try Statement Ended at a Token That Ends None, as dcc64", its probes: at procedure, the routine bound; at
    /// finalization, its section bound; at begin, a begin section and W1011 after its end).
    /// </summary>
    SyntaxToken ExpectUnitEnd()
    {
        if (sectionCut is not { } cut) return Expect(SyntaxKind.EndKeyword);
        sectionCut = null;
        return At(SyntaxKind.EndKeyword) ? TakeAfterSkipped(cut) : MissingAfterSkipped(SyntaxKind.EndKeyword, cut);
    }

    /// <summary>
    /// An initialization or a finalization section among a unit's interface declarations, as dcc64 37.0 reads it (TO-DO-PAS
    /// "Native Pascal: A Unit's Sections After initialization and finalization Read as dcc64", its probes): initialization
    /// E2050, finalization "Declaration expected", the statements after it read and bound in their place, and at the
    /// implementation after a semicolon "Statement expected", "'END' expected" too after initialization; the implementation
    /// is read on from there.
    /// </summary>
    StatementSectionSyntax ParseInterfaceStatements()
    {
        bool initialization = At(SyntaxKind.InitializationKeyword);
        ReportAtCurrent(Report(initialization ? AsterErrors.StatementsInInterface(Current.Source, Current.Span)
            : AsterErrors.Expected(Current.Source, Current.Span, "Declaration", Describe(Current))));
        var keyword = Eat();
        var statements = ParseStatementList();
        if (At(SyntaxKind.ImplementationKeyword) && tokens[index - 1].Kind == SyntaxKind.SemicolonToken)
        {
            var wanted = Report(AsterErrors.Expected(Current.Source, Current.Span, "Statement", Describe(Current)));
            if (initialization && !wanted.IsEmpty) wanted = wanted.Add(AsterErrors.Expected(Current.Source, Current.Span, "'END'", Describe(Current)));
            ReportAtCurrent(wanted);
        }
        return new StatementSectionSyntax(keyword, statements);
    }

    /// <summary>A unit's section's statements after a forced error's skip (ForceSkip): a block's, which takes the word it stopped at, the next error reported.</summary>
    void EndSectionSkip()
    {
        if (!skipPending) return;
        skipPending = false;
        if (!AtEnd) recovering = false;
    }

    PackageSyntax ParsePackage()
    {
        var packageKeyword = Eat();
        var name = ParseName(typeContext: false);
        var semicolon = Expect(SyntaxKind.SemicolonToken);
        var requires = AtWord(SyntaxKind.RequiresKeyword) ? ParseUsesClause() : null;
        var contains = AtWord(SyntaxKind.ContainsKeyword) ? ParseUsesClause() : null;
        var end = Expect(SyntaxKind.EndKeyword);
        var dot = Expect(SyntaxKind.DotToken);
        return new PackageSyntax(packageKeyword, name, semicolon, requires, contains, end, dot, ParseEndOfFile(dot));
    }

    /// <summary>
    /// uses A, B in 'b.pas'; or a package's requires or contains clause. Its semicolon missing is "',' or ';' expected", at the
    /// end of file past the text's end, not after a unit's name there (ErrorSpan), as dcc64 37.0 reports it (TO-DO-PAS "Native
    /// Pascal: The End of File Read More Than Once and Its Messages", its probes).
    /// </summary>
    UsesClauseSyntax ParseUsesClause()
    {
        var keyword = Eat();
        var units = ParseCommaList(ParseUsesItem);
        var semicolon = At(SyntaxKind.SemicolonToken) ? Eat() : Missing(SyntaxKind.SemicolonToken,
            AsterErrors.Expected(Current.Source, AtEnd ? EndOfFileSpan(Current) : Current.Span, "',' or ';'", Describe(Current)));
        return new UsesClauseSyntax(keyword, units, semicolon);
    }

    /// <summary>
    /// A unit in a uses clause: its name, its file (<c>in 'Unit1.pas'</c>, or a .nlib), and Native Pascal's short name for it
    /// (<c>as TextA</c>; TO-DO-PAS "Native Pascal: Units of One Name From Two Modules"), the reserved word as keeping the
    /// clause unambiguous.
    /// </summary>
    UsesItemSyntax ParseUsesItem()
    {
        var name = ParseName(typeContext: false);
        SyntaxToken? inKeyword = null, path = null, asKeyword = null, alias = null;
        if (At(SyntaxKind.InKeyword))
        {
            inKeyword = Eat();
            path = At(SyntaxKind.StringLiteralToken) ? Eat() : Missing(SyntaxKind.StringLiteralToken, "String constant");
        }
        if (At(SyntaxKind.AsKeyword))
        {
            asKeyword = Eat();
            alias = ExpectIdentifier();
        }
        return new UsesItemSyntax(name, inKeyword, path, asKeyword, alias);
    }

    /// <summary>
    /// The end of file after the final dot. After a dot that is there, the rest of the file is ignored text (tokens the
    /// parser looked at past it are dropped, unread), W1011 where it holds more than white space and // comments
    /// (TextAfterDot); where the dot is missing, the tokens left are skipped.
    /// </summary>
    SyntaxToken ParseEndOfFile(SyntaxToken dot)
    {
        if (!dot.IsMissing)
        {
            tokens.RemoveRange(index, tokens.Count - index);
            tokens.Add(lexer.EndOfFileAfter(dot, TextAfterDot(dot)));
            return Eat();
        }
        while (!AtEnd) Skip("end of file");
        return Eat();
    }

    /// <summary>After a part of a text parsed alone (an expression, a statement, a type): E2029 on it if text follows.</summary>
    internal void ReportRest(SyntaxNode node)
    {
        if (!AtEnd && !recovering) node.AddDiagnostic(AsterErrors.Expected(Current.Source, Current.Span, "end of file", Describe(Current)));
    }
}
