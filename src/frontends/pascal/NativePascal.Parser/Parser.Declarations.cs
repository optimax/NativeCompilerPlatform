// Declarations (TO-DO-PAS "Aster: The Parser"): the sections of a program, unit or routine (label, const, resourcestring,
// type, var, threadvar, exports), routines with their headings, directives and bodies, parameters, attributes and type
// parameters. The declarations outside routines and types are declared to the preprocessor as the parser reads them, a
// true constant with its value, so that {$IF Declared(X)} and {$IF X > 1} after them see them.
using System.Collections.Immutable;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace NativePascal.Aster;

/// <summary>Where declarations are: which routines have bodies, and what ends them.</summary>
internal enum DeclarationContext
{
    /// <summary>A unit's interface section: routines are headings only.</summary>
    Interface,
    /// <summary>A unit's implementation section.</summary>
    Implementation,
    /// <summary>A program's or library's declarations, before its main block.</summary>
    Program,
    /// <summary>A routine's or an anonymous method's local declarations.</summary>
    Local,
    /// <summary>The members of a class, record, interface or helper: methods are headings only.</summary>
    Member,
}

internal sealed partial class Parser
{
    /// <summary>
    /// The declaration sections and routines up to what ends them: begin, asm (a routine's), end, implementation,
    /// initialization, finalization. The end of file among declarations is "Declaration expected", as dcc64 37.0 reports it
    /// (a routine's and a unit's interface's too; TO-DO-PAS "Native Pascal: The End of File Read More Than Once and Its
    /// Messages"), also after tokens skipped since the last declaration, which end a recovery there (a unit's routine whose
    /// semicolon is missing at its final dot; TO-DO-PAS "Native Pascal: The Parser's Recovery as dcc64's"). A unit's
    /// implementation ends at end, which dcc64 takes for the unit's (end; there is "'.' expected but ';' found"). A statement
    /// among a routine's or a program's declarations is skipped as dcc64 skips it (SkipStatementsAmongDeclarations). In the
    /// <paramref name="rest"/> of a program or a unit after its end (ParseProgramRest, ParseUnitRest), tokens skipped before
    /// the end of file end no recovery there but after a routine whose semicolon is missing, as dcc64 37.0 reads them
    /// (TO-DO-PAS "Native Pascal: W1011 After a Unit's Final Dot Written as a Semicolon, as dcc64", its probes: end; ; and
    /// end; X, nothing at the end of file; end; procedure Q; begin end., "Declaration expected" there). After a token they
    /// report "Declaration expected" at, outside a rest, the tokens skipped after it (strayAt): the word that ends them ends
    /// the recovery, its errors reported (; then begin X := ; end.: "Expression expected"); at the end of file nothing is
    /// reported here, the block after them missing without a diagnostic, and what follows it is the next error there, "'.'
    /// expected", "';' expected" or "'IMPLEMENTATION' expected" (strayAtEndOfFile), past the text's end (plainName), as dcc64
    /// 37.0 reads them (TO-DO-PAS "Native Pascal: A Stray Token at a File's End Read as dcc64", its probes).
    /// </summary>
    SyntaxList<DeclarationSyntax> ParseDeclarations(DeclarationContext context, bool rest = false)
    {
        var declarations = new List<DeclarationSyntax>();
        int skippedAt = -1, strayAt = -1;
        while (true)
        {
            switch (Current.Kind)
            {
                case SyntaxKind.LabelKeyword:
                    declarations.Add(ParseLabelSection());
                    continue;
                case SyntaxKind.ConstKeyword:
                case SyntaxKind.ResourceStringKeyword:
                    declarations.Add(ParseConstSection(member: false));
                    continue;
                case SyntaxKind.TypeKeyword:
                    declarations.Add(ParseTypeSection(member: false));
                    continue;
                case SyntaxKind.VarKeyword:
                case SyntaxKind.ThreadVarKeyword:
                    declarations.Add(ParseVarSection(null, member: false));
                    continue;
                case SyntaxKind.ExportsKeyword:
                    declarations.Add(ParseExportsSection());
                    continue;
                case SyntaxKind.IdentifierToken when AtWord(SyntaxKind.PartialKeyword):
                case SyntaxKind.OpenBracketToken:
                case SyntaxKind.ProcedureKeyword:
                case SyntaxKind.FunctionKeyword:
                case SyntaxKind.ConstructorKeyword:
                case SyntaxKind.DestructorKeyword:
                case SyntaxKind.ClassKeyword:
                    int offset = SkipAttributeLists(0);
                    if (Peek(offset).Is(SyntaxKind.PartialKeyword)) offset++;
                    var next = Peek(offset);
                    if (IsRoutineKeyword(next.Kind)
                        || next.Kind == SyntaxKind.ClassKeyword && Peek(offset + 1) is var after
                            && (IsRoutineKeyword(after.Kind) || after.Is(SyntaxKind.OperatorKeyword)))
                    {
                        declarations.Add(ParseRoutine(ParseAttributeLists(), context));
                        continue;
                    }
                    break;
            }
            // A routine's or a program's declarations end at finalization, which starts the block, its begin missing ("Declaration
            // expected" at it; ParseCompound), its statements the block's, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal:
            // The Parser's Recovery After finalization; Inside a Routine", "Native Pascal: A Unit's Routine Whose Block Begins at
            // initialization, and a Type's Name After a Forced Dot, as dcc64"); a program's do not end at asm, which is skipped
            // as no declaration, the asm block's tokens after it as statements up to its end, the program's (after an asm
            // statement that ended a routine's block, as dcc64 37.0 for Win64 reads it; TO-DO-PAS "Native Pascal: E1025 for an
            // asm Statement, as dcc64"); a unit's implementation's end there (ParseUnit's AsmEndsUnit), and so at a try or an
            // inherited that ended a bare New's statements (AtStatementsEnd).
            bool stray = !rest && context != DeclarationContext.Member && strayAt == declarations.Count;
            strayAtEndOfFile = false;
            if (Current.Kind is SyntaxKind.EndOfFileToken or SyntaxKind.BeginKeyword or SyntaxKind.ImplementationKeyword
                    or SyntaxKind.InitializationKeyword or SyntaxKind.FinalizationKeyword
                || At(SyntaxKind.AsmKeyword) && context != DeclarationContext.Program
                || AtStatementsEnd() && context == DeclarationContext.Implementation)
            {
                if (AtEnd && stray)
                {
                    strayAtEndOfFile = true;
                    if (lastLexed is { Kind: SyntaxKind.IdentifierToken } skippedName) plainName = skippedName;
                }
                else if (AtEnd && context != DeclarationContext.Member)
                {
                    if (skippedAt == declarations.Count && (!rest || declarations.Count > 0
                            && declarations[^1] is RoutineDeclarationSyntax { Body.Semicolon.IsMissing: true }))
                        recovering = false;
                    ReportAtEndOfFile("Declaration");
                }
                // Not at an interface's begin, which npas reads otherwise than dcc64 (its E2050 there).
                else if (stray && !(context == DeclarationContext.Interface && At(SyntaxKind.BeginKeyword))) recovering = false;
                return List(declarations);
            }
            // end. ends them, and a routine's or a program's end means its begin is missing (a program's end; is its block's,
            // as dcc64 37.0 reads it, its dot missing); a unit's implementation ends at end, the unit's; a stray end in its
            // interface (end; among its routines) is skipped.
            if (At(SyntaxKind.EndKeyword))
            {
                if (context is DeclarationContext.Local or DeclarationContext.Program or DeclarationContext.Implementation
                    || Peek(1).Kind == SyntaxKind.DotToken)
                {
                    if (stray) recovering = false;
                    return List(declarations);
                }
                Skip("Declaration");
                skippedAt = declarations.Count;
                continue;
            }
            // class before no routine's word (class var X: Integer;, class property): dcc64 37.0's E2357 at the token after it,
            // class skipped silently, the declarations read on from that token, a var section there the program's (TO-DO-PAS
            // "Native Pascal: E2003 for a Class Method's Implementation Outside a Class in a Program", its probes).
            if (At(SyntaxKind.ClassKeyword))
            {
                var taken = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                SkipInto(taken, _ => []);
                AttachSkipped(taken);
                ReportAtCurrent(Report(AsterErrors.RoutineKeywordExpected(Current.Source, ErrorSpan(Current))));
                skippedAt = declarations.Count;
                continue;
            }
            // Statements where a routine's or a program's declarations are: skipped up to the block's begin or end, as dcc64
            // 37.0 skips them.
            var reportedBefore = lastReported;
            if (context is DeclarationContext.Local or DeclarationContext.Program && CanStartStatement(Current.Kind))
                SkipStatementsAmongDeclarations(AsterErrors.Expected(Current.Source, Current.Span, "Declaration", Describe(Current)), near: false);
            else Skip("Declaration");
            skippedAt = declarations.Count;
            if (!ReferenceEquals(lastReported, reportedBefore)) strayAt = declarations.Count;
        }
    }

    /// <summary>
    /// Whether the declarations last read ended at the end of file after a token they reported "Declaration expected" at
    /// (ParseDeclarations' strayAt), nothing reported there: the block after them is then missing without a diagnostic, and
    /// what follows it reported at the end of file, a program's dot (ParseProgram), a unit's (ParseUnit), the implementation
    /// after an interface's declarations; a routine's semicolon is so already (ParseRoutineBody).
    /// </summary>
    bool strayAtEndOfFile;

    /// <summary>
    /// The tokens from a statement among a routine's or a program's declarations (its begin missing before it; the token where
    /// a directive is after a routine's heading, E2070), skipped as dcc64 37.0 skips them (TO-DO-PAS "Native Pascal: The
    /// Parser Reading On as dcc64 After a Missing begin, in case Labels and After a Routine's Heading", its probes): with
    /// <paramref name="first"/> at the first of them (by dcc64's rule for errors close together where <paramref name="near"/>,
    /// else unless the parser is recovering), up to begin, which starts the block, end, which ends it, its begin missing
    /// without a diagnostic (ParseCompound), a declaration section's or a routine's word, or the end of file; the next error is
    /// reported there. So a case or a try statement there is skipped up to its own end, which ends the block, and the
    /// statements after it are the declarations around's.
    /// </summary>
    void SkipStatementsAmongDeclarations(AsterDiagnostic first, bool near)
    {
        Skip(first, near);
        while (!AtEnd && !At(SyntaxKind.BeginKeyword) && !At(SyntaxKind.EndKeyword) && !(IsSynchronizing(Current.Kind) && !At(SyntaxKind.SemicolonToken)))
            Skip("Declaration");
        if (At(SyntaxKind.BeginKeyword) || At(SyntaxKind.EndKeyword)) recovering = false;
    }

    LabelSectionSyntax ParseLabelSection()
    {
        var keyword = Eat();
        var labels = ParseCommaList(ParseLabel);
        return new LabelSectionSyntax(keyword, labels, Expect(SyntaxKind.SemicolonToken));
    }

    /// <summary>A label: a number or an identifier; "Identifier or number expected" where neither is, as dcc64 37.0 reports it.</summary>
    ExpressionSyntax ParseLabel() => At(SyntaxKind.IntegerLiteralToken) ? new LiteralExpressionSyntax(Eat())
        : At(SyntaxKind.IdentifierToken) ? ParseIdentifierName() : MissingName("Identifier or number");

    // ----- const, type, var -----

    ConstSectionSyntax ParseConstSection(bool member)
    {
        var keyword = Eat();
        var declarations = new List<ConstDeclarationSyntax>();
        while (StartsConstDeclaration(member)) declarations.Add(ParseConstDeclaration(ParseAttributeLists()));
        if (declarations.Count == 0 && !member) ReportEmptySection();
        return new ConstSectionSyntax(keyword, List(declarations));
    }

    /// <summary>
    /// A const, type, var or threadvar section without a declaration outside a type, dcc64 37.0's "Identifier expected" at
    /// the token after its word (var begin, var at the end of file; TO-DO-PAS "Native Pascal: The End of File Read More Than
    /// Once and Its Messages", its probes).
    /// </summary>
    void ReportEmptySection() =>
        ReportAtCurrent(Report(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Identifier", Describe(Current))));

    /// <summary>
    /// Whether a constant follows. In a class, a record, an old-style object type or a helper, after a const section, a name
    /// followed by =, : or a comma is a constant, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Field After a const or
    /// type Section in a Class"): X: T; is a typed constant without its value, E2029 "'=' expected but ';' found" at the
    /// token after its type (ParseConstDeclaration), and X, Y: T; "'=' expected but ',' found"; a field after the section
    /// needs var or a visibility section before it. A visibility's word, which no colon follows, ends the section (strict
    /// before private or protected too); a name followed by another token is a constant whose = is missing, as dcc64 reads
    /// it (X ) var V: Integer;, X;, X end; TO-DO-PAS "Native Pascal: A Constant's Missing = Read On Where dcc64 Reads It
    /// Otherwise", its probes; ConstValueAfterMissingEquals).
    /// </summary>
    bool StartsConstDeclaration(bool member)
    {
        int i = SkipAttributeLists(0);
        bool afterSkip = constNameAfterSkip;
        constNameAfterSkip = false;
        if (Peek(i).Kind != SyntaxKind.IdentifierToken) return false;
        if (!member || afterSkip || Peek(i + 1).Kind is SyntaxKind.EqualsToken or SyntaxKind.ColonToken or SyntaxKind.CommaToken) return true;
        var (name, next) = (Peek(i), Peek(i + 1));
        return !IsVisibility(name) && !(name.Is(SyntaxKind.StrictKeyword) && (next.Is(SyntaxKind.PrivateKeyword) || next.Is(SyntaxKind.ProtectedKeyword)));
    }

    /// <summary>
    /// Whether the tokens skipped after a constant's value, its semicolon missing, stopped at an identifier, which dcc64 37.0
    /// reads as the next constant's name whatever follows it (ConstSemicolonMissing, StartsConstDeclaration).
    /// </summary>
    bool constNameAfterSkip;

    /// <summary>
    /// A constant: Name [: Type] = Value hints;. Where its = or its semicolon is missing, dcc64 37.0 reads on as its probes show
    /// (TO-DO-PAS "Native Pascal: A class operator's const Read as a const Section, as dcc64": a const in a class operator's
    /// parameters, which it reads as a section of constants), its errors by its rule for errors close together (ReportNear):
    /// the value read after the = missing (ConstValueAfterMissingEquals), then the semicolon (ConstSemicolonMissing).
    /// </summary>
    ConstDeclarationSyntax ParseConstDeclaration(SyntaxList<AttributeListSyntax> attributes)
    {
        var identifier = ExpectIdentifier();
        SyntaxToken? colon = null;
        TypeSyntax? type = null;
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            classOfAsClass = true;
            type = ParseType();
        }
        SyntaxToken equals;
        ExpressionSyntax value;
        bool valueEnded = false;
        if (At(SyntaxKind.EqualsToken))
        {
            equals = Eat();
            if (ValueStartsDeclaration())
            {
                Declare(identifier);
                return new ConstDeclarationSyntax(attributes, identifier, colon, type, equals, MissingValue(),
                    SyntaxList<HintDirectiveSyntax>.Empty(), MissingToken(SyntaxKind.SemicolonToken, []));
            }
            // An untyped constant's value is an expression, its parentheses no array's or record's (N = (1, 2); "')' expected
            // but ',' found", as dcc64 37.0 reads it; TO-DO-PAS "Native Pascal: What dcc64 Reads After E2071 of a Variant's
            // Constant", its probes). An untyped constant's name that a semicolon follows reads its value after the semicolon
            // (ConstValueAfterMissingEquals: X; then Y: Integer = 5; "'=' expected but ';' found", Y undeclared).
            value = type is null ? ParseExpression() : ParseConstantValue();
            // An array constant's element that starts the next declaration (ParseConstantValue): the semicolon missing too.
            valueEnded = constantEnded && ValueStartsDeclaration();
        }
        else (equals, value, valueEnded) = ConstValueAfterMissingEquals(typed: type is not null);
        (constantEnded, recordValueSkipped) = (false, false);
        // A value ended at a dot (valueCut): the name after it the next constant's, whatever follows it, a hint's word too, its
        // "';' expected" the innermost's there (MissingAtValueCut).
        bool cut = AtValueCut;
        var hints = cut ? SyntaxList<HintDirectiveSyntax>.Empty() : ParseHints();
        var semicolon = At(SyntaxKind.SemicolonToken) ? Eat() : valueEnded ? MissingToken(SyntaxKind.SemicolonToken, [])
            : cut ? MissingAtValueCut(SyntaxKind.SemicolonToken) : equals.IsMissing ? ConstSemicolonMissingByBinder() : ConstSemicolonMissing();
        if (cut) constNameAfterSkip = At(SyntaxKind.IdentifierToken);
        if (type is null) DeclareConstant(identifier, value);
        else Declare(identifier);
        return new ConstDeclarationSyntax(attributes, identifier, colon, type, equals, value, hints, semicolon);
    }

    /// <summary>
    /// A constant's value after its = is missing, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A class operator's const
    /// Read as a const Section, as dcc64", its probes): "'=' expected" at the token there, by its rule for errors close
    /// together; a token that starts a value is the value; a typed constant's semicolon ends it, its value missing without
    /// an error (dcc64's at the same token left out); any other token is skipped with those after it up to one that starts a
    /// value, which is read as the value (L, R: TX) is L of the value R, after its comma), or to begin, end, or a typed
    /// constant's semicolon, "Expression expected" there, the value missing (an untyped constant's semicolon is skipped:
    /// X ) ; begin, "Expression expected but 'BEGIN' found"). There, or at once, var or const is read as dcc64 reads an
    /// inline declaration for the value (InlineDeclarationValue), and procedure or function as it reads an anonymous method
    /// (RoutineValueRead, Parser.Statements.cs' ParseRoutineValue: X; then procedure P;, E2070 for P; TO-DO-PAS "Native Pascal: A Routine's
    /// Word After a Constant's Missing =, as dcc64", its probes); a member's word (property, class) is skipped, as dcc64
    /// skips it (X; then property P: Integer read F; P the value, Integer and F the next constants' names); another word
    /// that starts a declaration section or a routine (type, threadvar, label, resourcestring, exports, constructor,
    /// destructor) is "Expression expected" too, the value missing, as dcc64 reports it (TO-DO-PAS "Native Pascal: A
    /// Constant's Missing = Read On Where dcc64 Reads It Otherwise", its probes). Whether the value is missing at a token that
    /// ends it, its semicolon then missing without an error, dcc64's there left out. An untyped constant's value is an
    /// expression, as after its = (ParseConstDeclaration): Copy('a', 1); read as a constant after a variant's E2071 takes
    /// ('a', 1) as no array's constant (TO-DO-PAS "Native Pascal: What dcc64 Reads After E2071 of a Variant's Constant", its
    /// probes).
    /// </summary>
    (SyntaxToken EqualsToken, ExpressionSyntax Value, bool Ended) ConstValueAfterMissingEquals(bool typed)
    {
        var wanted = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "'='", Describe(Current)));
        // A record's typed constant's semicolon right after its type (K: TP;): dcc64 37.0's "'(' expected" there too, within
        // 10 columns of the "'=' expected", the semicolon skipped as the value, the declaration's then wanted
        // (RecordValueSkipped; TO-DO-PAS "Native Pascal: A Record's Value Without Its Parenthesis and a Hint Directive Before
        // a Variable's =, Read as dcc64", its probes).
        if (typed && AtRecordValueStart())
        {
            var missingEquals = MissingToken(SyntaxKind.EqualsToken, wanted);
            return (missingEquals, RecordValueSkipped(), false);
        }
        if (StartsConstValue()) return (MissingToken(SyntaxKind.EqualsToken, wanted), ParseConstantValueNear(typed), false);
        if (Current.Kind is SyntaxKind.VarKeyword or SyntaxKind.ConstKeyword)
        {
            var missingEquals = MissingToken(SyntaxKind.EqualsToken, wanted);
            var (inlineValue, inlineEnded) = InlineDeclarationValue();
            return (missingEquals, inlineValue, inlineEnded);
        }
        if (Current.Kind is SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword)
        {
            var missingEquals = MissingToken(SyntaxKind.EqualsToken, wanted);
            var (routineValue, routineEnded) = RoutineValueRead();
            return (missingEquals, routineValue, routineEnded);
        }
        if (AtEnd || typed && At(SyntaxKind.SemicolonToken) || EndsConstValueSearch(typed))
            return (MissingToken(SyntaxKind.EqualsToken, wanted), new IdentifierNameSyntax(MissingToken(SyntaxKind.IdentifierToken, [])), true);
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, _ => wanted);
        while (!AtEnd && !StartsConstValue() && !EndsConstValueSearch(typed)) SkipInto(skipped, _ => []);
        var equals = MissingAfterSkipped(SyntaxKind.EqualsToken, skipped);
        if (StartsConstValue()) return (equals, ParseConstantValueNear(typed), false);
        if (Current.Kind is SyntaxKind.VarKeyword or SyntaxKind.ConstKeyword)
        {
            var (inlineValue, inlineEnded) = InlineDeclarationValue();
            return (equals, inlineValue, inlineEnded);
        }
        if (Current.Kind is SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword)
        {
            var (routineValue, routineEnded) = RoutineValueRead();
            return (equals, routineValue, routineEnded);
        }
        var expected =At(SyntaxKind.BeginKeyword) || At(SyntaxKind.EndKeyword) || At(SyntaxKind.SemicolonToken) || IsSynchronizing(Current.Kind)
            ? ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Expression", Describe(Current))) : [];
        return (equals, new IdentifierNameSyntax(MissingToken(SyntaxKind.IdentifierToken, expected)), true);
    }

    /// <summary>
    /// A procedure or a function read for a constant's value after its = is missing (ConstValueAfterMissingEquals), as dcc64
    /// 37.0 reads it (TO-DO-PAS "Native Pascal: An Inline Declaration Where a Constant's Value Is Wanted After Its Missing =,
    /// as dcc64", its probes): an anonymous method (ParseRoutineValue); each begin after its block E2066 "Missing operator or
    /// semicolon" by its rule for errors close together, a block of its own after a missing operator, an anonymous method's
    /// without a heading, whose statements the binder binds (N procedure; begin end begin Lost := 1; end;); a dot after
    /// them skipped without an error, the binder's E2671 at it (the program's end., "';' expected but end of file found"
    /// then). A file's
    /// or a variant's typed constant ends before the word instead, the binder's forced error there (ValueStartsDeclaration),
    /// the value missing without an error and the word the routine's declaration after the section (X: Variant procedure P;).
    /// </summary>
    (ExpressionSyntax Value, bool Ended) RoutineValueRead()
    {
        if (AtForcedError(out var forced) && forced == ParseOptions.NextDeclarationStarts) return (MissingValue(), true);
        ExpressionSyntax value = ParseRoutineValue();
        while (At(SyntaxKind.BeginKeyword))
        {
            var missing = MissingNear(SyntaxKind.None, AsterErrors.MissingOperatorOrSemicolon(Current.Source, Current.Span));
            depth++;
            bool header = inHeader;
            inHeader = false;
            var block = ParseCompound(anonymous: true);
            inHeader = header;
            depth--;
            var routine = new AnonymousMethodExpressionSyntax(MissingToken(SyntaxKind.ProcedureKeyword, []), null, null, null,
                SyntaxList<DeclarationSyntax>.Empty(), block);
            value = new BinaryExpressionSyntax(value, missing, null, routine);
        }
        if (At(SyntaxKind.DotToken))
        {
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, _ => []);
            AttachSkipped(skipped);
        }
        return (value, false);
    }

    /// <summary>
    /// Whether a token ends the search for a constant's value after its = is missing (ConstValueAfterMissingEquals): as it
    /// ends the tokens skipped after the value (EndsConstValueSkip), but a member's word (property, class), which dcc64 37.0
    /// skips there (TO-DO-PAS "Native Pascal: A Routine's Word After a Constant's Missing =, as dcc64", its probes).
    /// </summary>
    bool EndsConstValueSearch(bool typed) => Current.Kind is not (SyntaxKind.PropertyKeyword or SyntaxKind.ClassKeyword) && EndsConstValueSkip(typed);

    /// <summary>
    /// A constant's value read after its = is missing (ConstValueAfterMissingEquals), its errors by dcc64 37.0's rule for errors
    /// close together (ReportNear), not left out by the recovery from the = (X ( ; on two lines, "Expression expected but ';'
    /// found" after "'=' expected but '(' found"; TO-DO-PAS "Native Pascal: A Constant's Missing = Read On Where dcc64 Reads It
    /// Otherwise", its probes); an untyped constant's an expression, as after its = (N ( 1 , 2 ) on lines of their own,
    /// "')' expected but ',' found", as its probes show), a typed constant's a constant value.
    /// </summary>
    ExpressionSyntax ParseConstantValueNear(bool typed)
    {
        bool outer = reportNear;
        reportNear = true;
        var value = typed ? ParseConstantValue() : ParseExpression();
        reportNear = outer;
        return value;
    }

    /// <summary>
    /// var or const where a constant's value is wanted after its = is missing, which dcc64 37.0 reads as an inline variable's
    /// or constant's declaration for the value (var V: T, var V, W: T, var V := 1, var V: T = 1, const K = 1, const K: T = 1),
    /// no constant expression: the declaration read as among statements, its errors by dcc64's rule for errors close together
    /// (ParseInlineVar, ParseInlineConst), the binder declaring its names and reporting E2026 after it (TO-DO-PAS "Native
    /// Pascal: An Inline Declaration Where a Constant's Value Is Wanted After Its Missing =, as dcc64", its probes); the tokens
    /// after it skipped up to its semicolon, the constant's, or to begin, end or a declaration's or a routine's word; whether
    /// it ended at a token other than its semicolon, the semicolon then missing without an error. A record's, a file's or a
    /// variant's typed constant ends before the word instead, the binder's forced error there, as before a routine's word
    /// (RoutineValueRead): the word then starts a section of its own after the constant's.
    /// </summary>
    (ExpressionSyntax Value, bool Ended) InlineDeclarationValue()
    {
        if (AtForcedError(out var forced) && forced == ParseOptions.NextDeclarationStarts) return (MissingValue(), true);
        bool outer = reportNear;
        reportNear = true;
        inlineSemicolonSkipped = false;
        StatementSyntax declaration = At(SyntaxKind.VarKeyword) ? ParseInlineVar(inConstant: true) : ParseInlineConst(inConstant: true);
        reportNear = outer;
        // A variable's names whose colon a semicolon stood in for (ParseInlineVar: var V; then A = 1;) end the declaration
        // there, the constant's semicolon then missing at the token after it ("';' expected", A the next constant's name), as
        // dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as dcc64", its
        // probes).
        if (inlineSemicolonSkipped) return (new InlineDeclarationExpressionSyntax(declaration), false);
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        while (!AtEnd && !EndsConstValueSkip(typed: true)) SkipInto(skipped, _ => []);
        AttachSkipped(skipped);
        return (new InlineDeclarationExpressionSyntax(declaration), !At(SyntaxKind.SemicolonToken));
    }

    // Whether an inline variable's declaration read for a constant's value skipped the semicolon that stood in for its colon
    // (ParseInlineVar), so that the constant's semicolon is missing after it (InlineDeclarationValue).
    bool inlineSemicolonSkipped;

    /// <summary>Whether the current token starts a constant's value after its = is missing (ConstValueAfterMissingEquals): an expression's first token, but a routine's word, if and inherited.</summary>
    bool StartsConstValue() => StartsExpression()
        && Current.Kind is not (SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword or SyntaxKind.IfKeyword or SyntaxKind.InheritedKeyword);

    /// <summary>
    /// Whether a token ends the tokens skipped after a constant's missing = (ConstValueAfterMissingEquals): begin, end, a
    /// declaration's or a routine's word, a member's (property, class), and a typed constant's semicolon (an untyped
    /// constant's is skipped).
    /// </summary>
    bool EndsConstValueSkip(bool typed) => Current.Kind is SyntaxKind.BeginKeyword or SyntaxKind.EndKeyword or SyntaxKind.AsmKeyword
        or SyntaxKind.PropertyKeyword or SyntaxKind.ClassKeyword
        || IsSynchronizing(Current.Kind) && (typed || !At(SyntaxKind.SemicolonToken));

    /// <summary>
    /// A constant's semicolon missing after its value, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: A class operator's
    /// const Read as a const Section, as dcc64", its probes): "';' expected" at the token there, by its rule for errors close
    /// together, which is skipped with those after it up to an identifier, the next constant's name whatever follows it
    /// (constNameAfterSkip: L, R: TX) has R the value of L, then TX the next constant), a semicolon, the declaration's,
    /// or begin, end, a declaration's or a routine's word or a member's, where the semicolon is missing; at an identifier or
    /// such a word itself nothing is skipped.
    /// </summary>
    SyntaxToken ConstSemicolonMissing()
    {
        var wanted = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "';'", Describe(Current)));
        if (AtEnd || EndsConstValueSkip(typed: true) || At(SyntaxKind.IdentifierToken))
        {
            constNameAfterSkip = At(SyntaxKind.IdentifierToken);
            return MissingToken(SyntaxKind.SemicolonToken, wanted);
        }
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, _ => wanted);
        while (!AtEnd && !At(SyntaxKind.IdentifierToken) && !EndsConstValueSkip(typed: true)) SkipInto(skipped, _ => []);
        if (At(SyntaxKind.SemicolonToken)) return TakeAfterSkipped(skipped);
        constNameAfterSkip = At(SyntaxKind.IdentifierToken);
        return MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
    }

    /// <summary>
    /// A constant's semicolon missing after a value read after its = is missing (ConstSemicolonMissing), dcc64 37.0's rule
    /// for errors close together left to the binder (floodByBinder) for its error and the next declaration's, the parser's
    /// last error kept from before it: the binder's errors in the value, which the parser does not see, decide what dcc64
    /// leaves out after them (TO-DO-PAS "Native Pascal: An Untyped Constant's Name Followed by a Comma or a Word, and E2004's
    /// Place, as dcc64", its probes: X, YY: Integer; "';' expected" at the colon left out 1 column after YY's E2003, and the
    /// "'=' expected" of the constant Integer then 11 columns after the E2003 given). At the token of the parser's last error
    /// the parser leaves it out itself (N ( 1 , 2 ) on lines of their own, "')' expected but ',' found" alone).
    /// </summary>
    SyntaxToken ConstSemicolonMissingByBinder()
    {
        if (lastReported is { } last && last.Source == Current.Source && last.Span.Start == ErrorSpan(Current).Start) return ConstSemicolonMissing();
        var (outerFlood, before) = (floodByBinder, lastReported);
        floodByBinder = true;
        var semicolon = ConstSemicolonMissing();
        (floodByBinder, lastReported) = (outerFlood, before);
        return semicolon;
    }

    TypeSectionSyntax ParseTypeSection(bool member)
    {
        var keyword = Eat();
        var declarations = new List<TypeDeclarationSyntax>();
        var (outerNear, outerCut) = (reportNear, typeSectionCut);
        typeSectionCut = false;
        while (afterStrayName || StartsTypeDeclaration(member)) declarations.Add(ParseTypeDeclaration(ParseAttributeLists()));
        (reportNear, typeSectionCut, afterStrayName) = (outerNear, outerCut, false);
        if (declarations.Count == 0 && !member) ReportEmptySection();
        return new TypeSectionSyntax(keyword, List(declarations));
    }

    /// <summary>
    /// Whether the name the parser is at starts the type section's next declaration after an error that ended the one before
    /// at it (TypeDeclarationSemicolon, EndDeclarationAfter), in a type's members too, where = need not follow it: dcc64 37.0
    /// reads it so, its = wanted after it and its type read, by its rule for errors close together (ParseTypeDeclaration).
    /// </summary>
    bool afterStrayName;

    /// <summary>
    /// Whether a record's end in the type section being read was missing after its variant part's cut (ParseTypeDeclaration,
    /// recordEndCutAt), the declarations after it read by dcc64 37.0's rule for errors close together (reportNear), their
    /// semicolons missing as its (TypeSemicolonNear).
    /// </summary>
    bool typeSectionCut;

    /// <summary>
    /// A type's declaration's semicolon where dcc64 37.0 reads its type section by its rule for errors close together
    /// (typeSectionCut; TO-DO-PAS "Native Pascal: What Is Left of an Extra Argument in Brackets and a Variant's Field Type,
    /// as dcc64", its probes): "';' expected" at another token, which is skipped with those after it up to the semicolon,
    /// which the declaration takes, or up to a name, end, begin, a section's or a routine's word or the end of file, the
    /// semicolon missing there; at a name or such a word itself nothing is skipped. After the skipped tokens of
    /// <paramref name="skipped"/>.
    /// </summary>
    SyntaxToken TypeSemicolonNear(ImmutableArray<SyntaxTrivia>.Builder skipped)
    {
        if (At(SyntaxKind.SemicolonToken)) return TakeAfterSkipped(skipped);
        var wanted = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "';'", Describe(Current)));
        if (!EndsTypeSemicolonSkip())
        {
            SkipInto(skipped, _ => wanted);
            while (!EndsTypeSemicolonSkip() && !At(SyntaxKind.SemicolonToken)) SkipInto(skipped, _ => []);
            if (At(SyntaxKind.SemicolonToken)) return TakeAfterSkipped(skipped);
            return MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
        }
        AttachSkipped(skipped);
        return MissingToken(SyntaxKind.SemicolonToken, wanted);
    }

    /// <summary>Whether the current token stops the skip after a type's declaration's missing semicolon (TypeSemicolonNear): a name, end, begin, a section's or a routine's word, the end of file.</summary>
    bool EndsTypeSemicolonSkip() => AtEnd || At(SyntaxKind.IdentifierToken) || At(SyntaxKind.EndKeyword) || At(SyntaxKind.BeginKeyword)
        || IsSynchronizing(Current.Kind) && !At(SyntaxKind.SemicolonToken);

    /// <summary>
    /// Whether a type's declaration follows. In a class, a record, an old-style object type or a helper, after a type section,
    /// a name followed by =, &lt;, : or a comma is a type's declaration, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Field
    /// After a const or type Section in a Class"): X: T; is E2029 "'=' expected but ':' found", X declared as a name of T
    /// (ParseTypeDeclaration), and X, Y: T; "'=' expected but ',' found".
    /// </summary>
    bool StartsTypeDeclaration(bool member)
    {
        int i = SkipAttributeLists(0);
        if (Peek(i).Kind != SyntaxKind.IdentifierToken) return false;
        return !member || Peek(i + 1).Kind is SyntaxKind.EqualsToken or SyntaxKind.LessThanToken or SyntaxKind.ColonToken or SyntaxKind.CommaToken;
    }

    /// <summary>
    /// A type's declaration: Name[&lt;T&gt;] = [type] T hints;. Where its = is missing before a colon (X: T; in a class's type
    /// section, StartsTypeDeclaration), the colon is skipped after the error there and the type read, as dcc64 37.0 reads on.
    /// After a record whose end was missing after its variant part's cut (recordEndCutAt), a name there is skipped, as dcc64
    /// reads one in the hints' place, the semicolon read as dcc64 reads it (TypeSemicolonNear), and the declarations after it
    /// in the section are read by dcc64's rule for errors close together, their semicolons so too (typeSectionCut; TO-DO-PAS
    /// "Native Pascal: What Is Left of an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes: 0:
    /// (F: Integer (5)); a parenthesis more, then 1: (H: Byte); "';' expected" at H's colon, Byte the next declaration's name).
    /// A declaration whose name follows an error that ended the one before (afterStrayName) is read by that rule, its = too
    /// (ParseTypeEquals), and so is one from its missing = on (TA of Integer          Bar;: E1030 at Bar) and the next where
    /// it ends so in turn; one whose type's reading ended at the next declaration's name (EndAtOf) ends there. A pointer type, an array type, a class reference type and a type after type take no hints,
    /// as dcc64 37.0 takes none there (TA = ^Integer platform;: "';' expected but identifier 'platform' found", platform the
    /// next declaration's name), and a record's end takes any name besides its hints, as dcc64 takes it (ParseHints; TO-DO-PAS
    /// "Native Pascal: A Type Declaration's Stray Tokens and a Procedural Type's Last Directives, as dcc64", its probes). After
    /// type only a type's name is read (ParseTypeAfterType); a token that starts no type after the = is skipped after "Type
    /// expected" (StartsNoType); a generic type's declaration of a type that takes no type parameters is E2508, the section
    /// skipped after it (RefusesTypeParameters; TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as dcc64").
    /// </summary>
    TypeDeclarationSyntax ParseTypeDeclaration(SyntaxList<AttributeListSyntax> attributes)
    {
        if (typeSectionCut) reportNear = true;
        bool outerNear = reportNear;
        if (afterStrayName) (afterStrayName, reportNear) = (false, true);
        var identifier = ExpectIdentifier();
        var typeParameters = At(SyntaxKind.LessThanToken) ? ParseTypeParameterList() : null;
        var equals = ParseTypeEquals(out bool typeMissing);
        if (equals.IsMissing) reportNear = true;
        bool refusedGeneric = typeParameters is not null && !equals.IsMissing && RefusesTypeParameters();
        bool refusedClassOf = refusedGeneric && At(SyntaxKind.ClassKeyword);
        if (refusedGeneric && !refusedClassOf)
            ReportAtCurrent(ReportReadingOn(AsterErrors.TypeParametersNotAllowed(Current.Source, ErrorSpan(Current))));
        var typeKeyword = EatIf(SyntaxKind.TypeKeyword);
        if (typeKeyword is null && !typeMissing && StartsNoType(Current.Kind))
        {
            // A token dcc64 37.0 starts no type at after the = (TA = = Byte          Bar;, .., :, [, := or a real constant):
            // "Type expected" there, read on as if there were none, the token skipped with any such after it and the type
            // after them read, a name after it E1030, a semicolon there the type missing without an error (TA = =, then ; on
            // the next line; TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as dcc64", its probes).
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, token => ReportReadingOn(AsterErrors.Expected(token.Source, token.Span, "Type", Describe(token))));
            while (StartsNoType(Current.Kind)) SkipInto(skipped, _ => []);
            AttachSkipped(skipped);
            typeMissing = At(SyntaxKind.SemicolonToken);
        }
        typeNameSeparator = "'='";
        declaredType = directiveNames = true;
        var type = typeKeyword is not null ? ParseTypeAfterType(refusedGeneric)
            : typeMissing ? new IdentifierNameSyntax(MissingToken(SyntaxKind.IdentifierToken, [])) : ParseType();
        if (typeMissing) (typeNameSeparator, declaredType, directiveNames) = (null, false, false);
        SyntaxList<HintDirectiveSyntax> hints;
        SyntaxToken semicolon;
        if (refusedGeneric)
        {
            // After E2508 dcc64 37.0 reads on to the semicolon, which is "Declaration expected" by its rule for errors close
            // together, the declarations after it in the section skipped up to a word that ends declarations (TO-DO-PAS
            // "Native Pascal: A Type Declaration's Last Errors, as dcc64", its probes: TA<T> = Integer (5); then TB = Foo;
            // silent, TA<T> = Integer Foo; the same); a class reference type's E2508 is at its class's name.
            if (refusedClassOf && type is ClassOfTypeSyntax reference)
                ReportAtCurrent(ReportReadingOn(AsterErrors.TypeParametersNotAllowed(Current.Source, reference.Type.Span)));
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            while (!At(SyntaxKind.SemicolonToken) && !StopsDeclarationSkip(Current.Kind)) SkipInto(skipped, _ => []);
            if (At(SyntaxKind.SemicolonToken))
            {
                var wanted = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Declaration", Describe(Current)));
                SkipInto(skipped, _ => wanted);
                while (!StopsDeclarationSkip(Current.Kind)) SkipInto(skipped, _ => []);
            }
            AttachSkipped(skipped);
            hints = SyntaxList<HintDirectiveSyntax>.Empty();
            semicolon = MissingToken(SyntaxKind.SemicolonToken, []);
        }
        else if (recordEndCutAt == index)
        {
            recordEndCutAt = -1;
            typeSectionCut = reportNear = true;
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            if (At(SyntaxKind.IdentifierToken)) SkipInto(skipped, _ => []);
            hints = SyntaxList<HintDirectiveSyntax>.Empty();
            semicolon = TypeSemicolonNear(skipped);
        }
        else if (afterStrayName)
        {
            hints = SyntaxList<HintDirectiveSyntax>.Empty();
            semicolon = MissingToken(SyntaxKind.SemicolonToken, []);
        }
        else
        {
            bool hintless = typeKeyword is not null || type is PointerTypeSyntax or ArrayTypeSyntax or ClassOfTypeSyntax;
            hints = hintless ? SyntaxList<HintDirectiveSyntax>.Empty()
                : ParseHints(refuseDeprecated: MembersDeprecated(type), takeNames: type is RecordTypeSyntax { EndKeyword.IsMissing: false });
            semicolon = typeSectionCut ? TypeSemicolonNear(ImmutableArray.CreateBuilder<SyntaxTrivia>()) : TypeDeclarationSemicolon(hintless);
        }
        Declare(identifier);
        reportNear = outerNear || typeSectionCut;
        return new TypeDeclarationSyntax(attributes, identifier, typeParameters, equals, typeKeyword, type, hints, semicolon);
    }

    /// <summary>
    /// Whether the type after a generic type's declaration's = takes no type parameters in dcc64 37.0, its E2508 at its first
    /// token (ParseTypeDeclaration): a type's name, a type after type, string, file, a pointer, a set, an enumeration, a
    /// subrange, a class reference type; not a record, a class, an old-style object (the binder's E2508), an interface, a
    /// procedural type or an array.
    /// </summary>
    bool RefusesTypeParameters() => Current.Kind switch
    {
        SyntaxKind.IdentifierToken => !((AtWord(SyntaxKind.ReferenceKeyword) && Peek(1).Kind == SyntaxKind.ToKeyword)
            || (AtWord(SyntaxKind.PartialKeyword) && Peek(1).Kind == SyntaxKind.ClassKeyword)),
        SyntaxKind.TypeKeyword or SyntaxKind.StringKeyword or SyntaxKind.FileKeyword or SyntaxKind.CaretToken or SyntaxKind.SetKeyword
            or SyntaxKind.OpenParenToken or SyntaxKind.IntegerLiteralToken or SyntaxKind.StringLiteralToken or SyntaxKind.MinusToken
            or SyntaxKind.PlusToken => true,
        SyntaxKind.ClassKeyword => Peek(1).Kind == SyntaxKind.OfKeyword,
        _ => false,
    };

    /// <summary>The tokens after a type's declaration's = that dcc64 37.0 skips after "Type expected" there (ParseTypeDeclaration).</summary>
    static bool StartsNoType(SyntaxKind kind) => kind is SyntaxKind.EqualsToken or SyntaxKind.DotDotToken or SyntaxKind.ColonToken
        or SyntaxKind.OpenBracketToken or SyntaxKind.ColonEqualsToken or SyntaxKind.RealLiteralToken;

    /// <summary>
    /// A type's declaration's =, as dcc64 37.0 reads on where another token is there (TO-DO-PAS "Native Pascal: A Type
    /// Declaration's Stray Tokens and a Procedural Type's Last Directives, as dcc64", its probes): "'=' expected" at it, and a
    /// token dcc64 starts no type at there (TakesEqualsPlace: of, :, :=, +, -, a string, set, interface, a statement's word)
    /// skipped with those after it up to one it does, an = there the declaration's (TA of = Byte;, and T &gt; = class end; in
    /// procedure Foo&lt;T&gt; = class end;, after the E2070 at Foo, T the next declaration's name, EndDeclarationAfter). At a
    /// name, a number, (, ^, a type's word, a semicolon or a word that ends declarations the type is read, the = missing; at a
    /// semicolon after the tokens skipped the type is missing without an error (<paramref name="typeMissing"/>: TA ) ;, TA : ;,
    /// TA .. ;, a stray name's TB ) ;; TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as dcc64", its probes).
    /// </summary>
    SyntaxToken ParseTypeEquals(out bool typeMissing)
    {
        typeMissing = false;
        if (At(SyntaxKind.EqualsToken) || !TakesEqualsPlace(Current.Kind)) return Expect(SyntaxKind.EqualsToken);
        var wanted = Report(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "'='", Describe(Current)));
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, _ => wanted);
        while (TakesEqualsPlace(Current.Kind)) SkipInto(skipped, _ => []);
        typeMissing = At(SyntaxKind.SemicolonToken);
        return At(SyntaxKind.EqualsToken) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.EqualsToken, skipped);
    }

    /// <summary>
    /// Whether dcc64 37.0 skips a token where a type's declaration's = is missing (ParseTypeEquals): any token but a name, a
    /// number, (, ^, =, a semicolon, type, string, file, array, record, object, class, procedure, function, packed,
    /// dispinterface, const, asm and a word that ends declarations, as its probes show (set and interface among those it skips).
    /// </summary>
    static bool TakesEqualsPlace(SyntaxKind kind) => kind is not (SyntaxKind.IdentifierToken or SyntaxKind.IntegerLiteralToken
        or SyntaxKind.OpenParenToken or SyntaxKind.CaretToken or SyntaxKind.EqualsToken or SyntaxKind.SemicolonToken or SyntaxKind.TypeKeyword
        or SyntaxKind.StringKeyword or SyntaxKind.FileKeyword or SyntaxKind.ArrayKeyword or SyntaxKind.RecordKeyword or SyntaxKind.ObjectKeyword
        or SyntaxKind.ClassKeyword or SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword or SyntaxKind.PackedKeyword
        or SyntaxKind.DispInterfaceKeyword or SyntaxKind.ConstKeyword or SyntaxKind.AsmKeyword) && !StopsDeclarationSkip(kind);

    /// <summary>
    /// A type's declaration's semicolon, as dcc64 37.0 reads on where another token is there (TO-DO-PAS "Native Pascal: A
    /// Procedural Type's Other Directives, as dcc64", "Native Pascal: A Type Declaration's Stray Tokens and a Procedural Type's
    /// Last Directives, as dcc64", their probes, of every kind of type): a name is E1030 naming it as written, as after a
    /// variable's type (TA = Integer Foo;, Integer platform Foo;, procedure library Foo;), or "';' expected" after a type that
    /// takes no hints (<paramref name="hintless"/>: TA = ^Integer Foo;), by dcc64's rule for errors close together unless the
    /// parser is recovering, the semicolon missing and the name the next declaration's (afterStrayName), whatever follows it.
    /// Another token that is no word that ends declarations (TA = Integer 5;, TA = Integer (5);, procedure of 5;) is "';'
    /// expected" so, skipped with the tokens after it up to the declaration's end (EndDeclarationAfter).
    /// </summary>
    SyntaxToken TypeDeclarationSemicolon(bool hintless)
    {
        if (At(SyntaxKind.SemicolonToken)) return Eat();
        if (!At(SyntaxKind.IdentifierToken) && StopsDeclarationSkip(Current.Kind)) return Expect(SyntaxKind.SemicolonToken);
        bool named = At(SyntaxKind.IdentifierToken);
        var wanted = recovering && !reportNear ? ImmutableArray<AsterDiagnostic>.Empty
            : ReportNear(named && !hintless ? AsterErrors.InvalidDirective(Current.Source, Current.Span, Current.Text)
                : AsterErrors.Expected(Current.Source, ErrorSpan(Current), "';'", Describe(Current)));
        if (named)
        {
            afterStrayName = true;
            return MissingToken(SyntaxKind.SemicolonToken, wanted);
        }
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, _ => wanted);
        EndDeclarationAfter(skipped);
        return At(SyntaxKind.SemicolonToken) ? Eat() : MissingToken(SyntaxKind.SemicolonToken, []);
    }

    /// <summary>
    /// Whether a class, an old-style object type or an interface has a member declared deprecated (a method, a field, a class
    /// var, a constant; not a nested type nor a property, which takes no hint), after which dcc64 37.0 refuses deprecated at
    /// the type's end (E1030 'DEPRECATED', ParseHints), as its probes show (TO-DO-PAS "Native Pascal: Hint Directives Where
    /// dcc64 Refuses Them"); a record's end takes it.
    /// </summary>
    static bool MembersDeprecated(TypeSyntax type)
    {
        static bool Deprecated(SyntaxList<HintDirectiveSyntax> hints) => hints.Any(hint => hint.Keyword.Is(SyntaxKind.DeprecatedKeyword));
        var members = type switch
        {
            ClassTypeSyntax syntax => syntax.Members,
            InterfaceTypeSyntax syntax => syntax.Members,
            _ => SyntaxList<DeclarationSyntax>.Empty(),
        };
        foreach (var member in members)
            if (member switch
            {
                RoutineDeclarationSyntax routine => routine.Directives.Any(directive => directive.Keyword.Is(SyntaxKind.DeprecatedKeyword)),
                VarDeclarationSyntax field => Deprecated(field.Hints),
                VarSectionSyntax section => section.Declarations.Any(field => Deprecated(field.Hints)),
                ConstSectionSyntax constants => constants.Declarations.Any(constant => Deprecated(constant.Hints)),
                _ => false,
            })
                return true;
        return false;
    }

    /// <summary>
    /// A var or threadvar section, or a type's. One outside a type that a routine's heading follows at once (var procedure B;)
    /// is "Identifier expected" at its word, the heading skipped up to its semicolon and the section read on after it, a name
    /// there a variable's, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Record Helper's Missing end Before a Type, and an
    /// Enumeration Among a Field's Names, as dcc64", its probes: the routine undeclared, its begin and end the program's
    /// block, "'.' expected" at the semicolon after them; procedure B; forward; "',' or ':' expected" at forward's semicolon).
    /// </summary>
    VarSectionSyntax ParseVarSection(SyntaxToken? classKeyword, bool member)
    {
        var keyword = Eat();
        var declarations = new List<VarDeclarationSyntax>();
        typeEndSkipped = false;
        while (StartsVarDeclaration(member))
        {
            declarations.Add(ParseVarDeclaration(ParseAttributeLists(), field: member));
            // A class var section ends after a field's type ended at a parenthesis, the next field an instance's, as dcc64 37.0
            // reads on (class var F: Integer (5); G: Integer;, TC.G E2096; TO-DO-PAS "Native Pascal: A Variable's or a Field's
            // Type Followed by a Parenthesis, as dcc64", its probes).
            if (classKeyword is not null && typeEndSkipped) break;
        }
        typeEndSkipped = false;
        if (declarations.Count == 0 && !member)
        {
            ReportEmptySection();
            if (keyword.Kind == SyntaxKind.VarKeyword
                && Current.Kind is SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword)
            {
                var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                do SkipInto(skipped, _ => []);
                while (!AtEnd && !At(SyntaxKind.SemicolonToken) && !StopsDeclarationSkip(Current.Kind));
                if (At(SyntaxKind.SemicolonToken)) SkipInto(skipped, _ => []);
                tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
                recovering = false;
                while (StartsVarDeclaration(member)) declarations.Add(ParseVarDeclaration(ParseAttributeLists(), field: member));
            }
        }
        return new VarSectionSyntax(classKeyword, keyword, List(declarations));
    }

    /// <summary>Whether variables follow; in a class, fields (X: T or X, Y: T), not a visibility or a method.</summary>
    bool StartsVarDeclaration(bool member)
    {
        int i = SkipAttributeLists(0);
        if (Peek(i).Kind != SyntaxKind.IdentifierToken) return false;
        return !member || Peek(i + 1).Kind is SyntaxKind.ColonToken or SyntaxKind.CommaToken;
    }

    /// <summary>
    /// Variables or fields: A, B: T = V; X: T absolute Y;. A record's or variant's last field may leave out its semicolon
    /// before end or the variant's closing parenthesis. A field is not absolute: absolute after its type is E2029 "';'
    /// expected", as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: absolute Over a Variable of Another Type or a Local"),
    /// and absolute is then the next field's name (ParseVarNames). Where the names end without a colon, the type is read
    /// at a token that starts one; at a token that ends the declarations (end, a variant's closing parenthesis, a section's
    /// reserved word, begin, property) it is "Type expected", as dcc64 reports it, and missing. A variant's field
    /// (<paramref name="variant"/>) whose type a parenthesis ends is skipped up to the closing parenthesis after it, which
    /// ends the variant's fields (ParseVariant).
    /// </summary>
    VarDeclarationSyntax ParseVarDeclaration(SyntaxList<AttributeListSyntax> attributes, bool field, bool helperField = false, bool variant = false)
    {
        bool outerFlood = floodByBinder, afterProperty = field && namesAfterProperty;
        if (afterProperty) floodByBinder = true;
        var (names, colon) = ParseVarNames(helperField, field, out bool helperEnded);
        floodByBinder = outerFlood;
        // A helper's field its names' rule ended (ParseVarNames): no type, its semicolon the one there, if any, the next error
        // reported by dcc64's rule for errors close together alone.
        if (helperEnded)
        {
            var ended = EatIf(SyntaxKind.SemicolonToken);
            recovering = false;
            foreach (var name in names) Declare(name.Identifier);
            var noType = new IdentifierNameSyntax(
                MissingAfterSkipped(SyntaxKind.IdentifierToken, ImmutableArray.CreateBuilder<SyntaxTrivia>()));
            return new VarDeclarationSyntax(attributes, names, colon, noType, null, null, SyntaxList<HintDirectiveSyntax>.Empty(),
                ended);
        }
        TypeSyntax type;
        if (!colon.IsMissing || StartsTypeAfterNames(Current.Kind))
        {
            // var CK: class of TObject: a class of no name, as dcc64 37.0 reads it (classOfAsClass). A type after names
            // without their colon goes by dcc64's rule for errors close together, as its probes show (TO-DO-PAS "Native
            // Pascal: class of as a Typed Constant's Type, ^class of, and an Anonymous Class Body to the Program's End, as
            // dcc64": TObject = nil; Z = 6; in a class of no name, "'..' expected" at the semicolon after 6, read as a range).
            // After the colon a procedural type's directives take any name as an unknown directive, as dcc64 37.0 reads them
            // (directiveNames; TO-DO-PAS "Native Pascal: A Procedural Type's Other Directives, as dcc64", its probes: var A:
            // procedure absolute B;, E2070 'absolute').
            classOfAsClass = true;
            directiveNames = !colon.IsMissing;
            typeNameSeparator = "',' or ':'";
            bool outer = reportNear;
            if (colon.IsMissing) reportNear = true;
            type = ParseType();
            reportNear = outer;
        }
        else if (!names[0].Identifier.IsMissing && (At(SyntaxKind.ProcedureKeyword) || At(SyntaxKind.FunctionKeyword)))
        {
            // procedure or function after the names is their type, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Field's
            // or a Variable's Names Ending Without Their Colon as dcc64 Reads On"): a procedural type, the routine's name after
            // it E2070, a directive, by dcc64's rule for errors close together, skipped with what follows up to the semicolon; a
            // function's colon missing before its name (E2023, ParseProceduralType), its name its result type, by that rule too.
            // Among a type's fields, the routine's parameter list after its name (procedure Foo(S: Integer);, function
            // GetP(S: ShortString): Integer;) is read as dcc64 reads it (TO-DO-PAS "Native Pascal: What dcc64 Reads After a Broken
            // Property Index List", its probes): "';' expected" at its parenthesis by that rule, the parenthesis skipped, the
            // parameters read as the type's fields (S a field of the type), the closing parenthesis "'END' expected" by that rule
            // too (fieldsInParentheses, ParseMembers). After a property, the function's E2023 goes by the binder's flood control,
            // as its names' errors do (floodByBinder), and where it is within 10 columns of the last error, which the binder
            // then leaves it out after, it is no last one here (var X function GetP(...) after "Type expected but 'VAR'", E2023
            // at GetP; X function GetP(...), "';' expected" at its parenthesis after it; TO-DO-PAS "Native Pascal: What dcc64
            // Still Reads Otherwise After a Broken Property Index List", its probes).
            bool outer = reportNear;
            var lastBefore = lastReported;
            reportNear = true;
            if (afterProperty) floodByBinder = true;
            type = ParseType();
            floodByBinder = outerFlood;
            reportNear = outer;
            if (afterProperty && lastBefore is { } before && lastReported is { } latest && latest != before && latest.Source == before.Source
                && latest.Location.Line == before.Location.Line && latest.Location.Character >= before.Location.Character
                && latest.Location.Character - before.Location.Character <= 10)
                lastReported = before;
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            if (At(SyntaxKind.IdentifierToken))
            {
                SkipInto(skipped, token => ReportNear(AsterErrors.UnknownDirective(token.Source, token.Span, token.Text)));
                if (!field || !At(SyntaxKind.OpenParenToken))
                {
                    while (!AtEnd && !At(SyntaxKind.SemicolonToken) && !StopsDeclarationSkip(Current.Kind)) SkipInto(skipped, _ => []);
                    tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
                    skipped.Clear();
                }
            }
            if (field && At(SyntaxKind.OpenParenToken))
            {
                SkipInto(skipped, token => ReportNear(AsterErrors.Expected(token.Source, token.Span, "';'", Describe(token))));
                fieldsInParentheses = true;
                foreach (var name in names) Declare(name.Identifier);
                return new VarDeclarationSyntax(attributes, names, colon, type, null, null, SyntaxList<HintDirectiveSyntax>.Empty(),
                    MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped));
            }
        }
        else
        {
            // Elsewhere (a routine's or a class's word, the end of file) nothing: dcc64 reads a type there, which the parser
            // leaves to what the word starts.
            if (!names[0].Identifier.IsMissing && WantsTypeAfterNames(Current.Kind))
                ReportAtCurrent(ReportNear(AsterErrors.Expected(Current.Source, Current.Span, "Type", Describe(Current))));
            else recovering = true;
            type = MissingName("Type");
        }
        SyntaxToken? initializerToken = null;
        ExpressionSyntax? initializer = null;
        // A field's initializer, which dcc64 37.0 refuses, its error at = the binder's ("';' expected", "'END' expected" in a
        // helper; BindMembers): skipped up to the semicolon, which ends the field, an identifier, the next field's name, or a
        // word that stops a declaration's skip, as dcc64 reads on (TO-DO-PAS "Native Pascal: A Helper's Field Left Undeclared
        // and Field Initializers Refused, as dcc64", its probes); an interface's as before.
        if (field && interfaceMembers == SyntaxKind.None && At(SyntaxKind.EqualsToken))
        {
            initializerToken = Eat();
            var refused = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            while (!AtEnd && !At(SyntaxKind.SemicolonToken) && !At(SyntaxKind.IdentifierToken) && !At(SyntaxKind.CloseParenToken)
                && !StopsDeclarationSkip(Current.Kind))
                SkipInto(refused, _ => []);
            SyntaxToken? ended = null;
            if (At(SyntaxKind.SemicolonToken)) ended = TakeAfterSkipped(refused);
            else AttachSkipped(refused);
            foreach (var name in names) Declare(name.Identifier);
            return new VarDeclarationSyntax(attributes, names, colon, type, initializerToken, null,
                SyntaxList<HintDirectiveSyntax>.Empty(), ended);
        }
        // A variable's hints before its = (V: TP platform = (A: 1);, V: Integer deprecated 'old' = 1 library;), which dcc64
        // 37.0 takes, with those after its value (TO-DO-PAS "Native Pascal: A Record's Value Without Its Parenthesis and a Hint
        // Directive Before a Variable's =, Read as dcc64", its probes); before absolute it does not (E1030 at absolute).
        var hintsBefore = !field && HintsBeforeEquals() ? ParseHints() : SyntaxList<HintDirectiveSyntax>.Empty();
        if (At(SyntaxKind.EqualsToken))
        {
            initializerToken = Eat();
            if (ValueStartsDeclaration())
            {
                foreach (var name in names) Declare(name.Identifier);
                return new VarDeclarationSyntax(attributes, names, colon, type, initializerToken, MissingValue(),
                    hintsBefore, MissingToken(SyntaxKind.SemicolonToken, []));
            }
            initializer = ParseConstantValue();
            constantEnded = false;
        }
        else if (!field && AtWord(SyntaxKind.AbsoluteKeyword))
        {
            initializerToken = Eat();
            initializer = ParseExpression();
        }
        var hints = AtValueCut ? SyntaxList<HintDirectiveSyntax>.Empty() : ParseHints();
        // absolute after a variable's hints (V: Integer platform absolute J;): dcc64 37.0's E1030 at absolute, its target read
        // as an expression by its rule for errors close together (absolute J + ; "Expression expected" too) and not bound, the
        // binder leaving out an absolute after hints (TO-DO-PAS "Native Pascal: The Diagnostics dcc64 Gives Around a Generic
        // Instance's SizeOf, absolute and Hint Directives, as dcc64", its probes).
        if (!field && initializerToken is null && hints.Count > 0 && AtWord(SyntaxKind.AbsoluteKeyword))
        {
            ReportAtCurrent(ReportNear(AsterErrors.InvalidDirective(Current.Source, Current.Span, Current.Text)));
            initializerToken = Eat();
            initializer = ParseConstantValueNear(typed: false);
        }
        if (hintsBefore.Count > 0)
        {
            var all = new List<HintDirectiveSyntax>(hintsBefore);
            all.AddRange(hints);
            hints = List(all);
        }
        // After a record's value skipped at its first token (RecordValueSkipped: V: TP = ;, V: TP = [1];), the semicolon's
        // error goes by dcc64 37.0's rule for errors close together, as its probes show ("';' expected but identifier 'J'
        // found" on the next line, none within 10 columns of the "'(' expected").
        bool afterRecordValue = recordValueSkipped;
        recordValueSkipped = false;
        // After a type read after names without their colon, the semicolon's error goes by dcc64 37.0's rule for errors close
        // together (ReportNear), not by the parser's recovery from the names' error, as its probes show (TO-DO-PAS "Native
        // Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64": V W (E, Integer): TF; in a record,
        // "';' expected but ':' found" more than 10 columns after the names' error, left out within 10); at the end of file
        // by the recovery (var I at the end: "',' or ':' expected" alone), and after a type missing. So too after a field a
        // property ended at (afterProperty; TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On as
        // dcc64", its probes: property P[S: string[5]; N: Integer]: ..., N: Integer a field, "';' expected but ']' found").
        // So too after a procedural type the parser is not recovering after, its directives' errors read on (ReportReadingOn;
        // TO-DO-PAS "Native Pascal: A Procedural Type's Other Directives, as dcc64", its probes: A: procedure virtual 5;,
        // "';' expected" at 5 more than 10 columns after the E2070, procedure platform 'x'; its E1030 alone).
        bool readOn = type is ProceduralTypeSyntax && !recovering;
        bool near = (colon.IsMissing || afterProperty || readOn || afterRecordValue) && !AtEnd && type is not IdentifierNameSyntax { Identifier.IsMissing: true };
        SyntaxToken? semicolon;
        if (field && (At(SyntaxKind.EndKeyword) || At(SyntaxKind.CloseParenToken))) semicolon = null;
        // An initializer ended at a dot (valueCut): "';' expected" at the name after it by dcc64 37.0's rule for errors close
        // together, the name the next variable's (TO-DO-PAS "Native Pascal: A Dot After an Undeclared Name in a Constant's
        // Value, as dcc64", its probes).
        else if (AtValueCut) semicolon = MissingAtValueCut(SyntaxKind.SemicolonToken);
        else if ((!field || AtTypeEndParenthesis()) && !At(SyntaxKind.SemicolonToken) && !At(SyntaxKind.IdentifierToken)
            && !StopsDeclarationSkip(Current.Kind))
        {
            // A variable's declaration is skipped up to its semicolon after an error in it, as dcc64 37.0 skips it (var X: Integer
            // := 1;), so that its section goes on after it (TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 After a
            // Missing begin, in case Labels and After a Routine's Heading"); an identifier there, the first or one after the
            // skipped tokens (:= 5 Foo;), is the next variable's name. So is a field's after its type ended at a parenthesis
            // (AtTypeEndParenthesis: F: Integer (5);, its "';' expected" there; TO-DO-PAS "Native Pascal: A Variable's or a
            // Field's Type Followed by a Parenthesis, as dcc64"), the next declaration's errors reported (X: Integer (5, Y:
            // Integer); "';' expected" at its parenthesis). So is a variable's after a routine's name its names' type took, its
            // parameters (var X function GetP(S: ShortString): Integer;: S a variable, "';' expected but ')' found" at the
            // closing parenthesis; TO-DO-PAS "Native Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index
            // List", its probes).
            bool typeEnd = AtTypeEndParenthesis();
            bool parameters = !field && colon.IsMissing && type is ProceduralTypeSyntax && At(SyntaxKind.OpenParenToken);
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            if (near) SkipInto(skipped, token => ReportNear(AsterErrors.Expected(token.Source, token.Span, "';'", Describe(token))));
            else SkipInto(skipped, "';'");
            // A variant's field's (0: (F: Integer (5); G: Integer);): up to the closing parenthesis after it, which ends the
            // variant's fields, the names after it the next variant's labels, as dcc64 37.0 reads them (TO-DO-PAS "Native
            // Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as
            // dcc64", its probes: E2003 for G, E2027, "'(' expected" at Integer, "',' or ':' expected" at the parenthesis).
            bool toClose = variant && typeEnd;
            variantFieldsCut |= toClose;
            while (!AtEnd && !(toClose ? At(SyntaxKind.CloseParenToken) : At(SyntaxKind.SemicolonToken) || At(SyntaxKind.IdentifierToken))
                && !StopsDeclarationSkip(Current.Kind))
                SkipInto(skipped, _ => []);
            if ((typeEnd || parameters) && At(SyntaxKind.IdentifierToken)) recovering = false;
            typeEndSkipped |= typeEnd;
            semicolon = At(SyntaxKind.SemicolonToken) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
        }
        else if (At(SyntaxKind.IdentifierToken) && initializerToken is null && !(field && AtWord(SyntaxKind.AbsoluteKeyword)))
        {
            // An identifier after a variable's or a field's type and hints, on the next line too: dcc64 37.0's E1030 naming it
            // as written, read as a hint directive it does not know, the identifier then read on as before, the next name
            // (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes: X:
            // Integer Foo;, cdecl, external, public); a field's absolute "';' expected", an initializer's "';' expected".
            var invalid = AsterErrors.InvalidDirective(Current.Source, Current.Span, Current.Text);
            semicolon = near ? MissingNear(SyntaxKind.SemicolonToken, invalid) : Missing(SyntaxKind.SemicolonToken, invalid);
        }
        else if (near && !At(SyntaxKind.SemicolonToken))
        {
            // Its error after the errors in the trivia before the token (a procedural type's directive skipped there, E1030,
            // ParseProceduralDirectives), as dcc64 37.0 reports them, the semicolon missing before that token.
            ReportAtCurrent(ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "';'", Describe(Current))));
            semicolon = MissingToken(SyntaxKind.SemicolonToken, []);
        }
        else semicolon = Expect(SyntaxKind.SemicolonToken);
        foreach (var name in names) Declare(name.Identifier);
        return new VarDeclarationSyntax(attributes, names, colon, type, initializerToken, initializer, hints, semicolon);
    }

    /// <summary>
    /// Whether hints start at the current token and an = follows them (platform deprecated 'old' =), a variable's value after
    /// them (ParseVarDeclaration).
    /// </summary>
    bool HintsBeforeEquals()
    {
        int ahead = 0;
        while (IsHint(Peek(ahead)))
            ahead += Peek(ahead).Is(SyntaxKind.DeprecatedKeyword) && Peek(ahead + 1).Kind == SyntaxKind.StringLiteralToken ? 2 : 1;
        return ahead > 0 && Peek(ahead).Kind == SyntaxKind.EqualsToken;
    }

    /// <summary>
    /// Whether the current token is a parenthesis after a variable's or a field's type's last name where the binder forced the
    /// type's end (ParseOptions.TypeEndsBeforeValue, ParseNamedType): dcc64 37.0's "';' expected" there (ParseVarDeclaration).
    /// </summary>
    bool AtTypeEndParenthesis() => At(SyntaxKind.OpenParenToken) && AtForcedError(out var expected) && expected == ParseOptions.TypeEndsBeforeValue;

    /// <summary>Whether a declaration of the var section being read was skipped from a parenthesis its type ended at (AtTypeEndParenthesis, ParseVarSection).</summary>
    bool typeEndSkipped;

    /// <summary>The tokens that stop the skip of a declaration up to its semicolon: begin, end, the end of file, and a declaration section's or a routine's word.</summary>
    static bool StopsDeclarationSkip(SyntaxKind kind) => kind is SyntaxKind.BeginKeyword or SyntaxKind.EndKeyword or SyntaxKind.EndOfFileToken
        || kind != SyntaxKind.SemicolonToken && IsSynchronizing(kind);

    /// <summary>
    /// Whether the binder forced a typed constant's or an initialized variable's declaration to end before its value, at the
    /// name the value starts with (ParseOptions.NextDeclarationStarts: a file's or a variant's, E2071), the value and the
    /// semicolon then missing without an error and that name the section's next declaration, as dcc64 37.0 reads on (TO-DO-PAS
    /// "Native Pascal: What dcc64 Reads After E2071 of a Variant's Constant", its probes: V: Variant = N = 3; declares N, V:
    /// Variant = K; then X: Integer = 5; "'=' expected but ';' found" and X undeclared, as after K; alone).
    /// </summary>
    bool ValueStartsDeclaration() =>
        At(SyntaxKind.IdentifierToken) && AtForcedError(out var expected) && expected == ParseOptions.NextDeclarationStarts;

    /// <summary>A declaration's value that is missing without an error (ValueStartsDeclaration).</summary>
    IdentifierNameSyntax MissingValue() => new(MissingToken(SyntaxKind.IdentifierToken, []));

    /// <summary>
    /// A variable's or field's names and its colon. Where a name is followed by neither a comma nor a colon, the names read on
    /// as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: The Second Error After absolute on a Field"): E2029 "',' or ':'
    /// expected" at the token after the name, each identifier then another name (after a missing comma, a visibility's word
    /// too), each other token skipped (a semicolon among them), up to the colon, a token that starts a type or one that ends
    /// the names (EndsVarNames), the colon then missing. Those errors go by dcc64's rule for errors close together
    /// (ReportNear), not by the parser's recovery, so that a second one on another line is reported. A closing parenthesis
    /// ends a field's names (a variant's), and is skipped among a variable's (W); X: Integer; W of Integer; TO-DO-PAS "Native
    /// Pascal: A Variable's or a Field's Type Followed by a Parenthesis, as dcc64", its probes).
    /// </summary>
    (SeparatedSyntaxList<IdentifierNameSyntax> Names, SyntaxToken Colon) ParseVarNames(bool helperField, bool field, out bool helperEnded)
    {
        helperEnded = false;
        var first = ParseIdentifierName();
        var items = new List<object> { first };
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        bool afterName = !first.Identifier.IsMissing, afterSemicolon = false;
        while (!At(SyntaxKind.ColonToken))
        {
            bool skippedSemicolon = afterSemicolon;
            afterSemicolon = false;
            if (At(SyntaxKind.CommaToken) && !(helperField && afterName))
            {
                items.Add(skipped.Count > 0 ? TakeAfterSkipped(skipped) : Eat());
                skipped.Clear();
                var name = ParseIdentifierName();
                items.Add(name);
                afterName = !name.Identifier.IsMissing;
                continue;
            }
            // A helper's field's name that a semicolon, an identifier or another token follows, a comma too, but one that ends
            // the skip below (helperField, ParseMember's): the field ends there (helperEnded), its semicolon's "'END' expected"
            // the binder's (BindMembers), the identifier the next field's name, another token "'END' expected" and skipped with
            // the tokens after it (SkipToHelperMember), the members after it read on, a method a method, as dcc64 37.0 reads
            // them (class operator Add(A, B: TR): TR; after a field, its class taken away; TO-DO-PAS "Native Pascal: A Helper's
            // Field Left Undeclared and Field Initializers Refused, as dcc64", its probes; a type's declaration where the
            // helper's end is missing, TBar = Integer;, its name a field's, Integer the next field's name, TBar = 5;, TO-DO-PAS
            // "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64",
            // its probes; A, B: Integer; over several lines, "'END' expected" at the comma and B a field of its own, TO-DO-PAS
            // "Native Pascal: E2123 for a Class's class operator, as dcc64", its probes). A colon is the loop's end, below.
            if (helperField && afterName && (Current.Kind is SyntaxKind.SemicolonToken or SyntaxKind.IdentifierToken
                || !EndsHelperMemberSkip(Current.Kind)))
            {
                if (Current.Kind is not (SyntaxKind.SemicolonToken or SyntaxKind.IdentifierToken)) SkipToHelperMember(skipped);
                helperEnded = true;
                break;
            }
            // property P: after names, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Field's or a Variable's Names Ending
            // Without Their Colon as dcc64 Reads On"): property, the property's name and its colon skipped, the type's name after
            // them another name without an error of its own (property P: Integer; gives "',' or ':' expected" at the semicolon).
            // After a semicolon skipped, property is "Type expected" (a property's hint after its semicolon read as a field's
            // name; TO-DO-PAS "Native Pascal: Hint Directives Where dcc64 Refuses Them", its probes), the property's name the
            // type dcc64 reads, its colon "';' expected" (TO-DO-PAS "Native Pascal: The Parser Out of Step After E2356 and
            // E2008 in a Property's Reader, as dcc64", its probes), both by its rule for errors close together.
            if (At(SyntaxKind.PropertyKeyword) && Peek(1).Kind == SyntaxKind.IdentifierToken)
            {
                bool reportAt = afterName, typeWanted = skippedSemicolon;
                SkipInto(skipped, token => reportAt ? ReportNear(NoCommaOrColon(token))
                    : typeWanted ? ReportNear(AsterErrors.Expected(token.Source, token.Span, "Type", Describe(token))) : []);
                SkipInto(skipped, _ => []);
                if (At(SyntaxKind.ColonToken))
                    SkipInto(skipped, token => typeWanted ? ReportNear(AsterErrors.Expected(token.Source, token.Span, "';'", Describe(token))) : []);
                afterName = false;
                continue;
            }
            if (EndsVarNames(Current.Kind) && (field || !At(SyntaxKind.CloseParenToken)) || StartsTypeAfterNames(Current.Kind))
            {
                if (afterName) ReportAtCurrent(ReportNear(NoCommaOrColon(Current)));
                break;
            }
            if (At(SyntaxKind.IdentifierToken))
            {
                var at = Current;
                var problems = afterName ? ReportNear(NoCommaOrColon(at)) : [];
                items.Add(new SyntaxToken(SyntaxKind.CommaToken, SyntaxKind.None, "", null, "", at.FullStart, skipped.ToImmutable(), [], at.Source,
                    problems, isMissing: true, settings: at.Settings));
                skipped.Clear();
                items.Add(new IdentifierNameSyntax(Eat()));
                afterName = true;
                continue;
            }
            bool report = afterName, semicolon = At(SyntaxKind.SemicolonToken);
            SkipInto(skipped, token => report ? ReportNear(NoCommaOrColon(token)) : []);
            // A semicolon skipped ends a recovery, as one taken does (Eat), so that an error after the names, the next
            // absolute after a field's type among them, is reported.
            if (semicolon) recovering = false;
            afterName = false;
            afterSemicolon = semicolon;
        }
        // A helper's field's name that a colon follows: "'END' expected" there too, as dcc64 37.0 reads it (TO-DO-PAS "Native
        // Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes:
        // K: Integer;, Integer a field, its semicolon "'END' expected"; LongFieldNameX: Integer; that error at the colon; K:
        // array[0..1] of Integer;, E2599 at Integer; K: record, the record's fields the helper's and its end the helper's).
        if (helperField && afterName && At(SyntaxKind.ColonToken))
        {
            SkipToHelperMember(skipped);
            helperEnded = true;
        }
        var colon = At(SyntaxKind.ColonToken) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.ColonToken, skipped);
        return (Separated<IdentifierNameSyntax>(items), colon);
    }

    /// <summary>
    /// The token after a helper's field's name that is none of its names' (ParseVarNames): "'END' expected" there, by dcc64
    /// 37.0's rule for errors close together, and it and the tokens after it skipped without a diagnostic up to an identifier,
    /// the next field's name, or a token that ends the skip (EndsHelperMemberSkip), as dcc64 reads them.
    /// </summary>
    void SkipToHelperMember(ImmutableArray<SyntaxTrivia>.Builder skipped)
    {
        var notEnd = ReportNear(AsterErrors.Expected(Current.Source, Current.Span, "'END'", Describe(Current)));
        SkipInto(skipped, _ => notEnd);
        while (!At(SyntaxKind.IdentifierToken) && !EndsHelperMemberSkip(Current.Kind)) SkipInto(skipped, _ => []);
    }

    /// <summary>
    /// The tokens that end the skip after a helper's field (SkipToHelperMember): a member's or a section's word, begin, end and
    /// the end of file.
    /// </summary>
    static bool EndsHelperMemberSkip(SyntaxKind kind) =>
        StopsDeclarationSkip(kind) || kind is SyntaxKind.PropertyKeyword or SyntaxKind.ClassKeyword;

    /// <summary>
    /// "',' or ':' expected" after a variable's or field's names; at the end of file past the text's end, not after the last
    /// name (ErrorSpan), as dcc64 37.0 reports it.
    /// </summary>
    AsterDiagnostic NoCommaOrColon(SyntaxToken token)
    {
        var span = token.Kind == SyntaxKind.EndOfFileToken ? EndOfFileSpan(token) : token.Span;
        return AsterErrors.Expected(token.Source, span, "',' or ':'", Describe(token));
    }

    /// <summary>
    /// Whether a token ends a variable's or field's names without a colon (ParseVarNames): the end of file, a routine's
    /// reserved word (where dcc64 37.0 reads a type, which the parser leaves to the member or declaration they start), or one
    /// where dcc64 wants the type (WantsTypeAfterNames).
    /// </summary>
    static bool EndsVarNames(SyntaxKind kind) => WantsTypeAfterNames(kind) || kind is SyntaxKind.EndOfFileToken
        or SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword or SyntaxKind.ConstructorKeyword or SyntaxKind.DestructorKeyword;

    /// <summary>
    /// Whether dcc64 37.0 reports "Type expected" at a token after a variable's or field's names without a colon: end, a
    /// variant's closing parenthesis, property, begin, asm, uses, and a declaration section's reserved word.
    /// </summary>
    static bool WantsTypeAfterNames(SyntaxKind kind) => kind is SyntaxKind.EndKeyword or SyntaxKind.CloseParenToken
        or SyntaxKind.PropertyKeyword or SyntaxKind.BeginKeyword or SyntaxKind.AsmKeyword or SyntaxKind.UsesKeyword
        or SyntaxKind.TypeKeyword or SyntaxKind.VarKeyword or SyntaxKind.ConstKeyword or SyntaxKind.LabelKeyword
        or SyntaxKind.ResourceStringKeyword or SyntaxKind.ThreadVarKeyword or SyntaxKind.ExportsKeyword
        or SyntaxKind.ImplementationKeyword or SyntaxKind.InitializationKeyword or SyntaxKind.FinalizationKeyword;

    /// <summary>
    /// Whether a token other than an identifier starts a type that dcc64 37.0 reads after a variable's or field's names
    /// without a colon (Integer 5..9 is the type 5..9); a string none, skipped as other tokens, "Type expected" at end after
    /// it (TO-DO-PAS "Native Pascal: Type Expected After a Directive dcc64 Reads as a Field's Name, and a Message Method's
    /// Constants Read On", its probes). class starts a class of no name, the member after it its first (X; class procedure
    /// C; procedure D; end; in a record: E2058, the class taking the end, the record's members read on after it; class of a
    /// class of no name too), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The Declarations dcc64 Reads After E2379
    /// With Another Directive, a class operator or a class var Section", its probes).
    /// </summary>
    static bool StartsTypeAfterNames(SyntaxKind kind) => kind is SyntaxKind.CaretToken or SyntaxKind.PackedKeyword
        or SyntaxKind.ArrayKeyword or SyntaxKind.SetKeyword or SyntaxKind.FileKeyword or SyntaxKind.RecordKeyword
        or SyntaxKind.ObjectKeyword or SyntaxKind.InterfaceKeyword or SyntaxKind.DispInterfaceKeyword or SyntaxKind.StringKeyword
        or SyntaxKind.ClassKeyword
        or SyntaxKind.OpenParenToken or SyntaxKind.IntegerLiteralToken or SyntaxKind.RealLiteralToken
        or SyntaxKind.MinusToken or SyntaxKind.PlusToken or SyntaxKind.NotKeyword;

    /// <summary>
    /// A declaration's hints: platform, library, experimental, deprecated ['message']; deprecated refused where
    /// <paramref name="refuseDeprecated"/> (E1030 'DEPRECATED' at it, MembersDeprecated), taken all the same. A deprecated's
    /// message is one string token, as dcc64 37.0 reads it ('x'#65 one; 'x' 'y', 'x' + 'y': "';' expected" at the second
    /// string, at +, the message 'x'), and where <paramref name="takeNames"/> (a record's end) any other name among the hints
    /// is skipped without an error, as dcc64 skips it (record end Foo platform;; TO-DO-PAS "Native Pascal: A Type
    /// Declaration's Stray Tokens and a Procedural Type's Last Directives, as dcc64", its probes).
    /// </summary>
    SyntaxList<HintDirectiveSyntax> ParseHints(bool refuseDeprecated = false, bool takeNames = false)
    {
        List<HintDirectiveSyntax>? hints = null;
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        while (IsHint(Current) || takeNames && At(SyntaxKind.IdentifierToken))
        {
            if (!IsHint(Current))
            {
                SkipInto(skipped, _ => []);
                continue;
            }
            if (refuseDeprecated && Current.Is(SyntaxKind.DeprecatedKeyword))
                ReportAtCurrent(ReportNear(AsterErrors.InvalidDirective(Current.Source, Current.Span, "DEPRECATED")));
            var keyword = TakeAfterSkipped(skipped);
            skipped.Clear();
            var message = keyword.Is(SyntaxKind.DeprecatedKeyword) && At(SyntaxKind.StringLiteralToken) ? new LiteralExpressionSyntax(Eat()) : null;
            (hints ??= []).Add(new HintDirectiveSyntax(keyword, message));
        }
        AttachSkipped(skipped);
        return hints is null ? SyntaxList<HintDirectiveSyntax>.Empty() : List(hints);
    }

    // ----- Routines -----

    /// <summary>
    /// A routine: its heading, its directives and, where the context has bodies and it is neither forward nor external, its
    /// local declarations and block.
    /// </summary>
    RoutineDeclarationSyntax ParseRoutine(SyntaxList<AttributeListSyntax> attributes, DeclarationContext context)
    {
        var heading = ParseRoutineHeading();
        // A routine whose name and semicolon are missing (ParseRoutineHeading) has no directives nor body.
        if (routineDropped)
        {
            routineDropped = false;
            return new RoutineDeclarationSyntax(attributes, heading, SyntaxList<RoutineDirectiveSyntax>.Empty(), null);
        }
        // After a heading cut at a forced dot (ParseRoutineHeading), forward right after it is skipped without a diagnostic,
        // the declarations after it the routine's body, as dcc64 37.0 reads them (procedure TNope.Q; forward; then the main
        // block's end. "';' expected but '.' found").
        if (headingCut && context != DeclarationContext.Member && AtWord(SyntaxKind.ForwardKeyword))
        {
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, _ => []);
            if (At(SyntaxKind.SemicolonToken)) SkipInto(skipped, _ => []);
            tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        }
        var directives = context == DeclarationContext.Member && interfaceMembers != SyntaxKind.None
            ? ParseInterfaceMethodDirectives()
            : ParseRoutineDirectives(outsideTypes: context != DeclarationContext.Member);
        // An identifier where a directive is, outside a type's members, is dcc64 37.0's E2070 "Unknown directive", by its rule
        // for errors close together, and the tokens from it are skipped as a statement's among declarations (TO-DO-PAS "Native
        // Pascal: The Parser Reading On as dcc64 After a Missing begin, in case Labels and After a Routine's Heading").
        if (context != DeclarationContext.Member && At(SyntaxKind.IdentifierToken))
            SkipStatementsAmongDeclarations(AsterErrors.UnknownDirective(Current.Source, Current.Span, Current.Text), near: true);
        RoutineBodySyntax? body = null;
        if (context is DeclarationContext.Implementation or DeclarationContext.Program or DeclarationContext.Local
            && !directives.Any(d => d.Keyword.Is(SyntaxKind.ForwardKeyword) || d.Keyword.Is(SyntaxKind.ExternalKeyword)))
            body = ParseRoutineBody();
        if (heading.Name is IdentifierNameSyntax simple) Declare(simple.Identifier);
        return new RoutineDeclarationSyntax(attributes, heading, directives, body);
    }

    /// <summary>
    /// [class] procedure|function|constructor|destructor|operator Name[&lt;T&gt;][(…)][: T];. At a dot the binder forced an
    /// error at, after a name no scope declares (procedure TNope.M; Binder.ResolveMethodOwner), the heading is the routine
    /// TNope's: E2029 "';' expected but '.' found" there, the rest skipped to the heading's semicolon, its parameters and
    /// result type with it, as dcc64 37.0 reads it (a function's E2023 at the dot first, which leaves the E2029 out;
    /// headingCut, ParseRoutine; TO-DO-PAS "Native Pascal: A Method's Implementation of a Class No Scope Declares, as
    /// dcc64", its probes).
    /// </summary>
    RoutineHeadingSyntax ParseRoutineHeading()
    {
        var partialKeyword = AtWord(SyntaxKind.PartialKeyword) ? Eat() : null;
        var classKeyword = EatIf(SyntaxKind.ClassKeyword);
        var keyword = Eat();
        headingCut = false;
        NameSyntax name;
        TypeParameterListSyntax? typeParameters = null;
        // A name missing before the heading's semicolon (procedure;, as after var R: reference to procedure): "Identifier
        // expected but ';' found", the semicolon skipped; an identifier after it is the routine's name, its heading read on
        // (procedure; I: Integer;), else the routine is none (routineDropped), the declarations after it read as those
        // around it (procedure; begin end; the main block), as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: A Variable of
        // an Unnamed reference to Type, E2003 as dcc64", its probes). A name on a later line than the semicolon ends the
        // recovery from its error, so that the heading's next error is reported (procedure; then Y = 1; on the next line,
        // "';' expected but '=' found"; TO-DO-PAS "Native Pascal: An Inline Declaration Where a Constant's Value Is Wanted
        // After Its Missing =, as dcc64", its probes).
        if (At(SyntaxKind.SemicolonToken) && !keyword.Is(SyntaxKind.OperatorKeyword))
        {
            var nameless = Current;
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, "Identifier");
            if (!At(SyntaxKind.IdentifierToken))
            {
                routineDropped = true;
                return new RoutineHeadingSyntax(partialKeyword, classKeyword, keyword, new IdentifierNameSyntax(MissingAfterSkipped(SyntaxKind.IdentifierToken, skipped)),
                    null, null, null, SyntaxList<AttributeListSyntax>.Empty(), null, null);
            }
            if (Current.Source == nameless.Source && Current.Source.GetLinePosition(Current.Position).Line > nameless.Source.GetLinePosition(nameless.Position).Line)
                recovering = false;
            name = new IdentifierNameSyntax(TakeAfterSkipped(skipped));
        }
        else (name, typeParameters) = ParseRoutineName(keyword.Is(SyntaxKind.OperatorKeyword));
        if (At(SyntaxKind.DotToken) && AtForcedError(out var expected))
        {
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, expected);
            for (int depth = 0; !AtEnd && !(depth == 0 && (At(SyntaxKind.SemicolonToken) || At(SyntaxKind.BeginKeyword)));)
            {
                if (At(SyntaxKind.OpenParenToken)) depth++;
                else if (At(SyntaxKind.CloseParenToken) && depth > 0) depth--;
                SkipInto(skipped, _ => []);
            }
            headingCut = true;
            var end = At(SyntaxKind.SemicolonToken) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
            return new RoutineHeadingSyntax(partialKeyword, classKeyword, keyword, name, typeParameters, null, null, SyntaxList<AttributeListSyntax>.Empty(), null, end);
        }
        // The parameter list of a method's implementation whose name its type does not declare, at whose parenthesis the
        // binder forced an error (Binder.BindMethodImplementation): E2029 there, the heading ending without parameters or a
        // result type, the tokens skipped up to its semicolon, begin, or a section's word, which a const or a var among the
        // parameters is, the routine's local declarations then read from it (procedure TX.Foo(const L, R: TX);, a section
        // of constants), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A class operator's const Read as a const Section,
        // as dcc64", its probes). The binder's E2003 before it, which the parser does not see, decides whether dcc64 leaves it
        // out, and so the errors after it by its rule for errors close together: the parser's ReportNear counts from before it.
        if (At(SyntaxKind.OpenParenToken) && AtForcedError(out var notParameters))
        {
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            var before = lastReported;
            SkipInto(skipped, notParameters);
            lastReported = before;
            while (!AtEnd && !At(SyntaxKind.SemicolonToken) && !At(SyntaxKind.BeginKeyword) && Current.Kind is not (SyntaxKind.ConstKeyword
                or SyntaxKind.VarKeyword or SyntaxKind.TypeKeyword or SyntaxKind.LabelKeyword or SyntaxKind.ThreadVarKeyword or SyntaxKind.ResourceStringKeyword))
                SkipInto(skipped, _ => []);
            var end = At(SyntaxKind.SemicolonToken) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
            return new RoutineHeadingSyntax(partialKeyword, classKeyword, keyword, name, typeParameters, null, null, SyntaxList<AttributeListSyntax>.Empty(), null, end);
        }
        var parameters = At(SyntaxKind.OpenParenToken) ? ParseParameterList() : null;
        SyntaxToken? colon = null;
        var returnAttributes = SyntaxList<AttributeListSyntax>.Empty();
        TypeSyntax? returnType = null;
        // An implementation may leave out a method's parameters and result type, given where it is declared.
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            returnAttributes = ParseAttributeLists();
            returnType = ParseParameterType(null);
            SkipAfterResultType();
        }
        SyntaxToken? semicolon;
        if (At(SyntaxKind.SemicolonToken)) semicolon = Eat();
        else if (RefusedAfterHeading(Current) is { } refused)
        {
            // A directive dcc64 37.0 refuses right after the heading, without the heading's semicolon (procedure P(X: Integer)
            // forward;): E2070 or E1030 by its rule for errors close together, the directive skipped and not applied, so that
            // a forward routine's declarations after it are its body, as dcc64 reads them (TO-DO-PAS "Native Pascal: A forward
            // Routine's E2067 and the Declarations dcc64 Reads as Its Body").
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, _ => ReportNear(refused));
            semicolon = At(SyntaxKind.SemicolonToken) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
        }
        else semicolon = IsRoutineDirective(Current) && !At(SyntaxKind.LibraryKeyword) ? null : Expect(SyntaxKind.SemicolonToken);
        return new RoutineHeadingSyntax(partialKeyword, classKeyword, keyword, name, typeParameters, parameters, colon, returnAttributes, returnType,
            semicolon);
    }

    /// <summary>
    /// The error of a directive that dcc64 37.0 refuses right after a routine's heading, its semicolon left out: E2070 for
    /// one that changes how the routine is bound or called by its class (forward, external, virtual, override, abstract,
    /// …), E1030 for a hint and inline, local, unsafe and noreturn ('INLINE'); null for one it takes there (the calling
    /// conventions, overload, varargs, assembler, export, far, near).
    /// </summary>
    static AsterDiagnostic? RefusedAfterHeading(SyntaxToken token)
    {
        if (token.Is(SyntaxKind.StaticKeyword) || token.Is(SyntaxKind.OverrideKeyword) || token.Is(SyntaxKind.AbstractKeyword)
            || token.Is(SyntaxKind.ReintroduceKeyword) || token.Is(SyntaxKind.DynamicKeyword) || token.Is(SyntaxKind.FinalKeyword)
            || token.Is(SyntaxKind.MessageKeyword) || token.Is(SyntaxKind.DelayedKeyword) || token.Is(SyntaxKind.ForwardKeyword)
            || token.Is(SyntaxKind.VirtualKeyword) || token.Is(SyntaxKind.ExternalKeyword))
            return AsterErrors.UnknownDirective(token.Source, token.Span, token.Text);
        if (token.Is(SyntaxKind.DeprecatedKeyword) || token.Is(SyntaxKind.PlatformKeyword) || token.Is(SyntaxKind.ExperimentalKeyword)
            || token.Is(SyntaxKind.UnsafeKeyword) || token.Is(SyntaxKind.LocalKeyword) || token.Is(SyntaxKind.NoReturnKeyword)
            || token.Is(SyntaxKind.InlineKeyword))
            return AsterErrors.InvalidDirective(token.Source, token.Span, token.Text.ToUpperInvariant());
        return null;
    }

    /// <summary>
    /// A routine's name: Foo, TFoo.Bar, TFoo&lt;T&gt;.Bar&lt;U: class&gt;. A qualifier's &lt;…&gt; (one a dot follows) are its type
    /// arguments, the last part's the routine's type parameters. An operator may be named in (class operator In).
    /// </summary>
    (NameSyntax Name, TypeParameterListSyntax? TypeParameters) ParseRoutineName(bool isOperator)
    {
        NameSyntax? name = null;
        SyntaxToken? dot = null;
        while (true)
        {
            var identifier = isOperator && At(SyntaxKind.InKeyword) ? Eat() : ExpectIdentifier();
            SimpleNameSyntax part;
            TypeParameterListSyntax? typeParameters = null;
            if (At(SyntaxKind.LessThanToken) && TryScanTypeArguments(0, out int after) && Peek(after).Kind == SyntaxKind.DotToken)
                part = new GenericNameSyntax(identifier, ParseTypeArgumentList());
            else
            {
                part = new IdentifierNameSyntax(identifier);
                if (At(SyntaxKind.LessThanToken)) typeParameters = ParseTypeParameterList();
            }
            name = name is null ? part : new QualifiedNameSyntax(name, dot!, part);
            // A dot the binder forced an error at ends the name (ParseRoutineHeading).
            if (typeParameters is not null || !At(SyntaxKind.DotToken) || AtForcedError(out _)) return (name, typeParameters);
            dot = Eat();
        }
    }

    static bool IsRoutineDirective(SyntaxToken token)
    {
        if (token.Kind is SyntaxKind.InlineKeyword or SyntaxKind.LibraryKeyword) return true;
        return token.Kind == SyntaxKind.IdentifierToken && token.ContextualKind is SyntaxKind.AbstractKeyword or SyntaxKind.AssemblerKeyword
            or SyntaxKind.CdeclKeyword or SyntaxKind.DeprecatedKeyword or SyntaxKind.DispIdKeyword or SyntaxKind.DynamicKeyword
            or SyntaxKind.ExperimentalKeyword or SyntaxKind.ExportKeyword or SyntaxKind.ExternalKeyword or SyntaxKind.FarKeyword
            or SyntaxKind.FinalKeyword or SyntaxKind.ForwardKeyword or SyntaxKind.LocalKeyword or SyntaxKind.MessageKeyword
            or SyntaxKind.NearKeyword or SyntaxKind.NoReturnKeyword or SyntaxKind.OverloadKeyword or SyntaxKind.OverrideKeyword or SyntaxKind.PascalKeyword
            or SyntaxKind.PlatformKeyword or SyntaxKind.RegisterKeyword or SyntaxKind.ReintroduceKeyword or SyntaxKind.SafeCallKeyword
            or SyntaxKind.StaticKeyword or SyntaxKind.StdCallKeyword or SyntaxKind.UnsafeKeyword or SyntaxKind.VarArgsKeyword
            or SyntaxKind.VirtualKeyword or SyntaxKind.WinApiKeyword;
    }

    /// <summary>A directive only a type's method takes, which dcc64 37.0 refuses on a routine outside types (ParseRoutineDirectives).</summary>
    static bool IsMethodDirective(SyntaxToken token) =>
        token.Kind == SyntaxKind.IdentifierToken && token.ContextualKind is SyntaxKind.VirtualKeyword or SyntaxKind.DynamicKeyword
            or SyntaxKind.OverrideKeyword or SyntaxKind.AbstractKeyword or SyntaxKind.MessageKeyword or SyntaxKind.ReintroduceKeyword
            or SyntaxKind.FinalKeyword or SyntaxKind.StaticKeyword or SyntaxKind.DispIdKeyword;

    static bool IsExternalSpecifier(SyntaxToken token) =>
        token.Is(SyntaxKind.NameKeyword) || token.Is(SyntaxKind.IndexKeyword) || token.Is(SyntaxKind.DelayedKeyword);

    /// <summary>
    /// A routine's directives: overload; virtual; message WM_X; external 'lib' name 'X' delayed; deprecated 'm'; an object
    /// type's virtual 5; and message 5; 6;. Outside types, library right after the heading is no directive, as dcc64 37.0
    /// reads it (TO-DO-PAS "Native Pascal: Hint Directives Where dcc64 Refuses Them"): "Declaration expected but 'LIBRARY'
    /// found", skipped with its semicolon, the directives after it read on. A second deprecated among them, and unsafe
    /// outside types, are E1030 at it, taken all the same; external's library is any expression (external stdcall, E2003 to
    /// the binder), and an identifier right after its arguments, without the semicolon between, E2070 at it, the tokens up
    /// to the semicolon skipped, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Hint Directives Read as dcc64 Reads
    /// Them: a Second deprecated, unsafe, After external, W1010", its probes).
    /// </summary>
    SyntaxList<RoutineDirectiveSyntax> ParseRoutineDirectives(bool outsideTypes = false)
    {
        List<RoutineDirectiveSyntax>? directives = null;
        if (outsideTypes && At(SyntaxKind.LibraryKeyword))
        {
            Skip(AsterErrors.Expected(Current.Source, Current.Span, "Declaration", Describe(Current)), near: true);
            if (At(SyntaxKind.SemicolonToken)) Skip("';'");
            recovering = false;
        }
        bool deprecatedBefore = false;
        while (IsRoutineDirective(Current))
        {
            // A method's directive the binder forced an error at, one dcc64 37.0 does not take there (the binder's
            // ReportNotTakenDirective): the directives end before it, which the members then read as a field's name (TO-DO-PAS
            // "Native Pascal: Type Expected After a Directive dcc64 Reads as a Field's Name, and a Message Method's Constants Read
            // On").
            if (AtForcedError(out _)) break;
            // A method's directive on a routine outside types (procedure P; virtual;): E2070 "Unknown directive" at it, by
            // dcc64 37.0's rule for errors close together, skipped with its semicolon, not its argument (dispid 1, message 5),
            // which the declarations then read, as dcc64 reads it (TO-DO-PAS "Native Pascal: E2070 for dispid or virtual After
            // a Program's Routine, as dcc64", its probes).
            if (outsideTypes && IsMethodDirective(Current))
            {
                var refused = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                SkipInto(refused, token => ReportNear(AsterErrors.UnknownDirective(token.Source, token.Span, token.Text)));
                if (At(SyntaxKind.SemicolonToken)) SkipInto(refused, _ => []);
                AttachSkipped(refused);
                recovering = false;
                continue;
            }
            if (Current.Is(SyntaxKind.DeprecatedKeyword) && deprecatedBefore || outsideTypes && Current.Is(SyntaxKind.UnsafeKeyword))
                ReportAtCurrent(ReportNear(AsterErrors.InvalidDirective(Current.Source, Current.Span, Current.Text.ToUpperInvariant())));
            var keyword = Eat();
            deprecatedBefore |= keyword.Is(SyntaxKind.DeprecatedKeyword);
            ExpressionSyntax? argument = null;
            List<DirectiveSpecifierSyntax>? specifiers = null;
            if (keyword.Is(SyntaxKind.ExternalKeyword))
            {
                // The library is read unless name follows external (index and delayed are then its library's names, E2003 to
                // the binder); a specifier given again is E1030 'EXTERNAL' at the token that ends the directive, after its
                // other errors, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: W1002 for external's index and delayed,
                // H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It", its probes).
                if (!At(SyntaxKind.SemicolonToken) && !Current.Is(SyntaxKind.NameKeyword)) argument = ParseExpression();
                bool repeated = false;
                while (IsExternalSpecifier(Current))
                {
                    var specifier = Eat();
                    repeated |= specifiers?.Any(given => given.Keyword.ContextualKind == specifier.ContextualKind) == true;
                    var values = specifier.Is(SyntaxKind.DelayedKeyword)
                        ? SeparatedSyntaxList<ExpressionSyntax>.Empty()
                        : Separated<ExpressionSyntax>([ParseExpression()]);
                    (specifiers ??= []).Add(new DirectiveSpecifierSyntax(specifier, values));
                }
                if (At(SyntaxKind.IdentifierToken) || IsRoutineDirective(Current))
                {
                    var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                    SkipInto(skipped, token => ReportNear(AsterErrors.UnknownDirective(token.Source, token.Span, token.Text)));
                    while (!At(SyntaxKind.SemicolonToken) && !StopsDeclarationSkip(Current.Kind)) SkipInto(skipped, _ => []);
                    AttachSkipped(skipped);
                }
                if (repeated) ReportAtCurrent(ReportNear(AsterErrors.InvalidDirective(Current.Source, ErrorSpan(Current), "EXTERNAL")));
            }
            else if (keyword.Is(SyntaxKind.MessageKeyword) || keyword.Is(SyntaxKind.DispIdKeyword)
                || keyword.Is(SyntaxKind.DeprecatedKeyword) && At(SyntaxKind.StringLiteralToken))
                argument = ParseExpression();
            // An old-style object type's method takes an index after virtual (virtual 5), as dcc64 37.0 does.
            else if (objectMembers && keyword.Is(SyntaxKind.VirtualKeyword) && !At(SyntaxKind.SemicolonToken) && !At(SyntaxKind.EndKeyword)
                && !IsRoutineDirective(Current))
                argument = ParseExpression();
            var list = specifiers is null ? SyntaxList<DirectiveSpecifierSyntax>.Empty() : List(specifiers);
            // A type's method's last directive before the type's end without its semicolon: "';' expected but 'END' found", as
            // dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Type Expected After a Directive dcc64 Reads as a Field's Name, and
            // a Message Method's Constants Read On", its probes), after the directive on its line where dcc64 reads it to the
            // token after it (ReadToTokenAfter); not after an object type's message, which it reads on otherwise. At an end
            // the binder forced an error at, a dispid's value read as a subrange's first bound, that error in its place
            // ("'..' expected", none in a helper; the binder's ReportNotTakenDirective; TO-DO-PAS "Native Pascal: A dispid's
            // Value Before end and an Object's message Without Its Semicolon, as dcc64").
            SyntaxToken? semicolon;
            if (!outsideTypes && At(SyntaxKind.EndKeyword) && !(objectMembers && keyword.Is(SyntaxKind.MessageKeyword)))
            {
                var last = argument?.LastToken() ?? keyword;
                var after = new TextSpan(last.Span.End, 0);
                semicolon = AtForcedError(out var forced)
                    ? MissingToken(SyntaxKind.SemicolonToken, forced.Length == 0 ? ImmutableArray<AsterDiagnostic>.Empty
                        : Report(AsterErrors.Expected(Current.Source, ErrorSpan(Current), forced, Describe(Current))))
                    : ReadToTokenAfter(keyword)
                    ? MissingToken(SyntaxKind.SemicolonToken, Report(AsterErrors.Expected(Current.Source, after, "';'", Describe(Current))))
                    : Expect(SyntaxKind.SemicolonToken);
            }
            else semicolon = EatIf(SyntaxKind.SemicolonToken);
            // An old-style object type's message, where dcc64 37.0 takes it, before end without its semicolon: dcc64 takes
            // that end and the semicolon after it silently and reads on in the type's members, so that what follows is read
            // as them (var Z: Integer; a field, a routine a method), the type ending at begin ("'END' expected but 'BEGIN'
            // found"); skipped without a diagnostic (TO-DO-PAS "Native Pascal: A dispid's Value Before end and an Object's
            // message Without Its Semicolon, as dcc64", its probes).
            if (objectMembers && keyword.Is(SyntaxKind.MessageKeyword) && semicolon is null && At(SyntaxKind.EndKeyword)
                && TakesMessageAfter(directives))
            {
                var taken = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                SkipInto(taken, _ => []);
                if (At(SyntaxKind.SemicolonToken)) SkipInto(taken, _ => []);
                AttachSkipped(taken);
            }
            // An old-style object type's message method takes a second constant (message 5; 6;), as dcc64 37.0 reads it where
            // it takes message (TO-DO-PAS "Native Pascal: An Object Message Method's Second Constant"): "Expression expected"
            // where none is, "';' expected" after it.
            ExpressionSyntax? second = null;
            SyntaxToken? secondSemicolon = null;
            if (objectMembers && keyword.Is(SyntaxKind.MessageKeyword) && semicolon is not null && TakesMessageAfter(directives))
            {
                second = ParseExpression();
                secondSemicolon = Expect(SyntaxKind.SemicolonToken);
            }
            (directives ??= []).Add(new RoutineDirectiveSyntax(null, keyword, argument, list, semicolon, second, secondSemicolon));
        }
        return directives is null ? SyntaxList<RoutineDirectiveSyntax>.Empty() : List(directives);
    }

    /// <summary>
    /// An interface's or a dispinterface's method's directives (interfaceMembers), as dcc64 37.0 reads them (TO-DO-PAS "Native
    /// Pascal: Interface Method Directives Ranked, H2219 and E2228, as dcc64", its probes): each identifier after the heading
    /// is a directive, never a field's name, in any order. An interface takes overload, the calling conventions, the hints,
    /// dispid and noreturn, library right after the heading (after a directive the interface's end, ParseMembers), any other
    /// (virtual, abstract, message, external, static, a name no directive has) E2070 "Unknown directive" at it; a
    /// dispinterface takes dispid alone, any other E2230. Only dispid's value and deprecated's
    /// message are read after a directive: where no semicolon follows, "';' expected" at the token there, and the tokens up to
    /// the semicolon or the next identifier, the next directive, skipped. Each error by dcc64's rule for errors close together
    /// (ReportNear). A directive refused is skipped with its semicolon, so that the binder sees those taken alone. inline,
    /// right after the heading or after another directive, ends the interface or the dispinterface ("'END' expected but
    /// 'INLINE' found", ParseMembers), as dcc64 reads it (TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as dcc64", its probes).
    /// </summary>
    SyntaxList<RoutineDirectiveSyntax> ParseInterfaceMethodDirectives()
    {
        List<RoutineDirectiveSyntax>? directives = null;
        bool dispinterface = interfaceMembers == SyntaxKind.DispInterfaceKeyword, first = true, deprecatedBefore = false;
        while (At(SyntaxKind.IdentifierToken) || At(SyntaxKind.LibraryKeyword) && first)
        {
            first = false;
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SyntaxToken? keyword = null;
            ExpressionSyntax? argument = null;
            if (TakenInInterface(Current, dispinterface))
            {
                // A second deprecated, E1030 as among a class's directives (ParseRoutineDirectives).
                if (Current.Is(SyntaxKind.DeprecatedKeyword) && deprecatedBefore)
                    ReportAtCurrent(ReportNear(AsterErrors.InvalidDirective(Current.Source, Current.Span, "DEPRECATED")));
                keyword = Eat();
                deprecatedBefore |= keyword.Is(SyntaxKind.DeprecatedKeyword);
                if (keyword.Is(SyntaxKind.DispIdKeyword) || keyword.Is(SyntaxKind.DeprecatedKeyword) && At(SyntaxKind.StringLiteralToken))
                    argument = ParseExpression();
            }
            else
            {
                bool hint = Current.Is(SyntaxKind.DeprecatedKeyword);
                SkipInto(skipped, token => ReportNear(dispinterface ? AsterErrors.DispinterfaceDirective(token.Source, token.Span)
                    : AsterErrors.UnknownDirective(token.Source, token.Span, token.Text)));
                if (hint && At(SyntaxKind.StringLiteralToken)) SkipInto(skipped, _ => []);
            }
            var expected = ImmutableArray<AsterDiagnostic>.Empty;
            if (!At(SyntaxKind.SemicolonToken))
            {
                expected = ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "';'", Describe(Current)));
                if (!EndsInterfaceDirectiveSkip(Current))
                {
                    var atSkipped = expected;
                    SkipInto(skipped, _ => atSkipped);
                    expected = [];
                    while (!EndsInterfaceDirectiveSkip(Current)) SkipInto(skipped, _ => []);
                }
            }
            SyntaxToken? semicolon = null;
            if (At(SyntaxKind.SemicolonToken))
            {
                if (keyword is null) SkipInto(skipped, _ => []);
                else semicolon = TakeAfterSkipped(skipped);
            }
            else
            {
                AttachSkipped(skipped);
                ReportAtCurrent(expected);
            }
            if (keyword is null) AttachSkipped(skipped);
            else
                (directives ??= []).Add(new RoutineDirectiveSyntax(null, keyword, argument, SyntaxList<DirectiveSpecifierSyntax>.Empty(), semicolon,
                    null, null));
        }
        return directives is null ? SyntaxList<RoutineDirectiveSyntax>.Empty() : List(directives);
    }

    /// <summary>Whether dcc64 37.0 takes a directive of an interface's method (<paramref name="dispinterface"/>: a dispinterface's) there (ParseInterfaceMethodDirectives).</summary>
    static bool TakenInInterface(SyntaxToken token, bool dispinterface) =>
        token.Is(SyntaxKind.DispIdKeyword)
        || !dispinterface && (token.Is(SyntaxKind.OverloadKeyword) || token.Is(SyntaxKind.StdCallKeyword) || token.Is(SyntaxKind.SafeCallKeyword)
            || token.Is(SyntaxKind.CdeclKeyword) || token.Is(SyntaxKind.PascalKeyword) || token.Is(SyntaxKind.RegisterKeyword)
            || token.Is(SyntaxKind.WinApiKeyword) || token.Is(SyntaxKind.DeprecatedKeyword) || token.Is(SyntaxKind.PlatformKeyword)
            || token.Is(SyntaxKind.ExperimentalKeyword) || token.Is(SyntaxKind.LibraryKeyword) || token.Is(SyntaxKind.NoReturnKeyword));

    /// <summary>Whether a token ends the tokens skipped after an interface's method's directive (ParseInterfaceMethodDirectives): a semicolon, the next directive, a member's or the type's end, library.</summary>
    bool EndsInterfaceDirectiveSkip(SyntaxToken token) =>
        AtEnd || token.Kind is SyntaxKind.SemicolonToken or SyntaxKind.IdentifierToken or SyntaxKind.LibraryKeyword or SyntaxKind.InlineKeyword
            or SyntaxKind.EndKeyword or SyntaxKind.PropertyKeyword or SyntaxKind.ClassKeyword or SyntaxKind.BeginKeyword
        || IsSynchronizing(token.Kind);

    /// <summary>The skipped tokens (SkipInto) put before the current token's own leading trivia, and emptied.</summary>
    void AttachSkipped(ImmutableArray<SyntaxTrivia>.Builder skipped)
    {
        if (skipped.Count == 0) return;
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        skipped.Clear();
    }

    /// <summary>
    /// Whether dcc64 37.0 reads a method's directive to the token after it, reporting a semicolon missing there on the
    /// directive's line (ParseRoutineDirectives): a calling convention, a hint, static, unsafe, inline, export and noreturn, as
    /// its probes show; the others at that token.
    /// </summary>
    static bool ReadToTokenAfter(SyntaxToken keyword) =>
        keyword.Is(SyntaxKind.CdeclKeyword) || keyword.Is(SyntaxKind.StdCallKeyword) || keyword.Is(SyntaxKind.SafeCallKeyword)
        || keyword.Is(SyntaxKind.RegisterKeyword) || keyword.Is(SyntaxKind.PascalKeyword) || keyword.Is(SyntaxKind.WinApiKeyword)
        || keyword.Is(SyntaxKind.DeprecatedKeyword) || keyword.Is(SyntaxKind.PlatformKeyword) || keyword.Is(SyntaxKind.ExperimentalKeyword)
        || keyword.Is(SyntaxKind.StaticKeyword) || keyword.Is(SyntaxKind.UnsafeKeyword) || keyword.Is(SyntaxKind.InlineKeyword)
        || keyword.Is(SyntaxKind.ExportKeyword) || keyword.Is(SyntaxKind.NoReturnKeyword);

    /// <summary>
    /// Whether dcc64 37.0 takes an object type's message after a method's directives before it: reintroduce and overload
    /// only, each once and in that order (the binder's TakenMethodDirectives, which ranks them all). Where it does not, the
    /// message begins a field in its reading, and what follows it is no second constant: a number "'END' expected", an
    /// identifier another field's name.
    /// </summary>
    static bool TakesMessageAfter(List<RoutineDirectiveSyntax>? before)
    {
        int rank = 0;
        foreach (var directive in before ?? [])
        {
            int next = directive.Keyword.Is(SyntaxKind.ReintroduceKeyword) ? 1 : directive.Keyword.Is(SyntaxKind.OverloadKeyword) ? 2 : 0;
            if (next <= rank) return false;
            rank = next;
        }
        return true;
    }

    /// <summary>
    /// A routine's local declarations and block, and its semicolon. Where the block's end is missing at finalization or
    /// initialization (finalization; among its statements), the semicolon missing there is reported too, as dcc64 37.0 reports
    /// it after its "'END' expected" or "Statement expected" (TO-DO-PAS "Native Pascal: The Parser's Recovery After finalization;
    /// Inside a Routine", its probes); the declarations around then read on from there (ParseDeclarations, ParseCompound). So
    /// is it at an asm statement that ended the block (after its E1025 or "'END' expected"; RefusedAsm), as dcc64 37.0 for
    /// Win64 reports it (TO-DO-PAS "Native Pascal: E1025 for an asm Statement, as dcc64", its probes), and at a try or an
    /// inherited that ended a bare New's statements (AtStatementsEnd; Parser.Statements.cs' StatementsEndAfterNew). So is
    /// the first routine's semicolon missing at the end of file, after the error there ("Declaration expected", "Statement
    /// expected", "'END' expected"), and nothing after it (TO-DO-PAS "Native Pascal: The End of File Read More Than Once and
    /// Its Messages", its probes).
    /// </summary>
    RoutineBodySyntax ParseRoutineBody()
    {
        depth++;
        var declarations = ParseDeclarations(DeclarationContext.Local);
        StatementSyntax block = At(SyntaxKind.AsmKeyword) ? ParseAsmStatement() : ParseCompound(block: true);
        depth--;
        if (block is CompoundStatementSyntax { BeginKeyword.IsMissing: false, EndKeyword.IsMissing: true }
            && (Current.Kind is SyntaxKind.FinalizationKeyword or SyntaxKind.InitializationKeyword or SyntaxKind.AsmKeyword || AtStatementsEnd()))
            recovering = false;
        if (AtEnd && !routineEndAtEndOfFile)
        {
            routineEndAtEndOfFile = true;
            recovering = false;
        }
        return new RoutineBodySyntax(declarations, block, Expect(SyntaxKind.SemicolonToken));
    }

    /// <summary>Whether a routine's semicolon has been reported missing at the end of file, dcc64 37.0's last error there.</summary>
    bool routineEndAtEndOfFile;

    /// <summary>
    /// (const A, B: T; var C; out D: T = V) or a property's [I: Integer]. A parameter with a type, a modifier or a default
    /// value that something else follows than a semicolon or the list's end (S: string[5], S: AnsiString[5], S: Integer X,
    /// var X Y) is dcc64 37.0's E2029 "';', ')' or '=' expected but '[' found", the rest of the list skipped
    /// (SkipParameterRest; TO-DO-PAS "Native Pascal: string[N] in a Parameter List"); where nothing is skipped, at begin, a
    /// declaration's word or the end of file, that E2029 is the list's end's (TO-DO-PAS "Native Pascal: The End of File Read
    /// More Than Once and Its Messages"). A value parameter without its type is E2067 (ParseParameterNames). A property's
    /// index list reads on otherwise after that E2029 (ReadIndexParametersOn).
    /// </summary>
    ParameterListSyntax ParseParameterList()
    {
        var open = Eat();
        var closeKind = open.Kind == SyntaxKind.OpenParenToken ? SyntaxKind.CloseParenToken : SyntaxKind.CloseBracketToken;
        var items = new List<object>();
        bool skipped = false, afterParameter = false;
        indexListReadOn = false;
        if (!At(closeKind))
            while (true)
            {
                var parameter = ParseParameter(closeKind);
                items.Add(parameter);
                if (!At(SyntaxKind.SemicolonToken) && !At(closeKind)
                    && (parameter.Type is not null || parameter.Modifier is not null || parameter.Default is not null))
                {
                    if (AtEnd || At(SyntaxKind.BeginKeyword) || IsSynchronizing(Current.Kind)) afterParameter = true;
                    else if (closeKind == SyntaxKind.CloseBracketToken)
                    {
                        ReadIndexParametersOn(items);
                        skipped = indexListReadOn = true;
                    }
                    else
                    {
                        SkipParameterRest(closeKind);
                        skipped = true;
                    }
                    break;
                }
                if (!At(SyntaxKind.SemicolonToken)) break;
                items.Add(Eat());
            }
        bool closed = At(closeKind);
        var close = afterParameter ? Missing(closeKind, closeKind == SyntaxKind.CloseParenToken ? "';', ')' or '='" : "';', ']' or '='")
            : Expect(closeKind);
        // After the skipped rest, the list's end, or begin where it lacks one, reads on as dcc64 does: what follows is
        // reported again (function F(S: string[5]): string[5]; is two E2029s, procedure A(S: string[5] begin E2029 for its
        // ';'); a declaration's keyword reads on as its section (procedure A(S: string[5]; var T: Integer); E2029 at its ')').
        if (skipped && (closed || At(SyntaxKind.BeginKeyword))) recovering = false;
        return new ParameterListSyntax(open, Separated<ParameterSyntax>(items), close);
    }

    /// <summary>
    /// Whether the last parameter list was a property's index list read on after its E2029 (ReadIndexParametersOn), after which
    /// the property reads on as dcc64 37.0 reads it (ParseProperty).
    /// </summary>
    bool indexListReadOn;

    /// <summary>
    /// Whether a property of the type's members being read ended at an identifier after its index list read on (ParseProperty),
    /// the next field's name: the names of the fields after it go by the binder's rule for errors close together, and their
    /// semicolon's error by dcc64's (ParseVarDeclaration), to the type's end (ParseMembers).
    /// </summary>
    bool namesAfterProperty;

    /// <summary>
    /// Whether a routine's parameter list read as a type's fields has begun (ParseVarDeclaration: procedure Foo(S: Integer);
    /// after a field's names), whose closing parenthesis, the first token the members do not take, is "'END' expected" by
    /// dcc64 37.0's rule for errors close together (ParseMembers).
    /// </summary>
    bool fieldsInParentheses;

    /// <summary>
    /// What follows a property's index parameter where a semicolon or the list's end should (property P[S: string[5]]): E2029
    /// at its first token unless the parser is recovering, that token skipped, and the parameters read on as dcc64 37.0 reads
    /// them (TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On as dcc64", its probes): an identifier
    /// starts another parameter (ParseParameter; string[N: Integer] a parameter N, string[N] a parameter without its type,
    /// E2067 at the bracket after it by dcc64's rule for errors close together), a semicolon after one the next, any other token
    /// skipped without a diagnostic, up to the first ], the bracket after N in string[N] too, which ends the list, begin, or a
    /// declaration section's or a routine's keyword (ParseParameterList).
    /// </summary>
    void ReadIndexParametersOn(List<object> items)
    {
        Skip("';', ')' or '='");
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        while (!AtEnd && !At(SyntaxKind.CloseBracketToken) && !At(SyntaxKind.BeginKeyword)
            && !(IsSynchronizing(Current.Kind) && !At(SyntaxKind.SemicolonToken)))
        {
            if (!At(SyntaxKind.IdentifierToken))
            {
                SkipInto(skipped, _ => []);
                continue;
            }
            if (items[items.Count - 1] is ParameterSyntax)
            {
                items.Add(MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped));
                skipped.Clear();
            }
            else AttachSkipped(skipped);
            items.Add(ParseParameter(SyntaxKind.CloseBracketToken));
            if (At(SyntaxKind.SemicolonToken) && Peek(1).Kind == SyntaxKind.IdentifierToken) items.Add(Eat());
        }
        AttachSkipped(skipped);
    }

    /// <summary>
    /// What follows a parameter where a semicolon or the list's end should: E2029 at its first token unless the parser is
    /// recovering, and the tokens skipped up to the list's end (brackets and parentheses in it nested), begin, or a
    /// declaration section's or a routine's keyword, as dcc64 37.0 reads on after its error (ParseParameterList).
    /// </summary>
    void SkipParameterRest(SyntaxKind closeKind)
    {
        int nesting = 0;
        while (!AtEnd && !(nesting == 0 && At(closeKind)) && !At(SyntaxKind.BeginKeyword) && !(IsSynchronizing(Current.Kind) && !At(SyntaxKind.SemicolonToken)))
        {
            if (At(SyntaxKind.OpenParenToken) || At(SyntaxKind.OpenBracketToken)) nesting++;
            else if ((At(SyntaxKind.CloseParenToken) || At(SyntaxKind.CloseBracketToken)) && nesting > 0) nesting--;
            Skip("';', ')' or '='");
        }
    }

    /// <summary>
    /// A parameter's type, or a routine's or a procedural type's result type (<paramref name="closeKind"/> null). dcc64 37.0
    /// wants a type's name there: a class reference (X: class of TObject) is "Identifier expected but 'CLASS' found", the type
    /// missing, its tokens skipped up to the semicolon, the list's end or a declaration's word (TO-DO-PAS "Native Pascal: class
    /// of Where dcc64 Refuses It or Binds Its Name"); a pointer type (function Get: ^T of a generic class, procedure Put(P: ^Integer))
    /// is "Identifier expected but '^' found" at the caret, which is skipped, the type read on from T, whose Result is then
    /// a T (TO-DO-PAS "Native Pascal: E2029 for a Generic Class's Method Result Written ^T"). So is any other type that does
    /// not start with a name, string, array of, file or const, skipped as a class reference is (X: 1..2, X: set of Byte, X:
    /// (A, B), X: procedure, X: packed array of Byte, a type missing before the semicolon or the list's end: "Identifier
    /// expected"), and array with its bounds ("'OF' expected but '[' found"), as dcc64 37.0 reads them (TO-DO-PAS "Native
    /// Pascal: The Parser Reading On as dcc64 in Statements, Arguments and Headings", its probes).
    /// </summary>
    TypeSyntax ParseParameterType(SyntaxKind? closeKind)
    {
        if (At(SyntaxKind.CaretToken))
        {
            Skip("Identifier");
            return ParseTypeWithoutStringLength();
        }
        bool bounded = At(SyntaxKind.ArrayKeyword) && Peek(1).Kind == SyntaxKind.OpenBracketToken;
        if (!At(SyntaxKind.ClassKeyword) && !bounded && (Current.Kind is SyntaxKind.IdentifierToken or SyntaxKind.StringKeyword
            or SyntaxKind.ArrayKeyword or SyntaxKind.FileKeyword or SyntaxKind.ConstKeyword))
            return ParseTypeWithoutStringLength();
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        if (bounded)
        {
            SkipInto(skipped, _ => []);
            SkipInto(skipped, "'OF'");
        }
        else if (Current.Kind == SyntaxKind.SemicolonToken || closeKind is { } end && At(end) || AtEnd) return MissingName("Identifier");
        else SkipInto(skipped, "Identifier");
        int nesting = 0;
        while (!AtEnd && !At(SyntaxKind.SemicolonToken) && !(nesting == 0 && closeKind is { } close && At(close)) && !At(SyntaxKind.BeginKeyword)
            && !IsSynchronizing(Current.Kind))
        {
            if (At(SyntaxKind.OpenParenToken) || At(SyntaxKind.OpenBracketToken)) nesting++;
            else if ((At(SyntaxKind.CloseParenToken) || At(SyntaxKind.CloseBracketToken)) && nesting > 0) nesting--;
            SkipInto(skipped, _ => []);
        }
        return new IdentifierNameSyntax(MissingAfterSkipped(SyntaxKind.IdentifierToken, skipped));
    }

    ParameterSyntax ParseParameter(SyntaxKind closeKind)
    {
        var attributes = ParseAttributeLists();
        SyntaxToken? modifier = null;
        if (At(SyntaxKind.VarKeyword) || At(SyntaxKind.ConstKeyword)
            || AtWord(SyntaxKind.OutKeyword) && Peek(1).Kind is SyntaxKind.IdentifierToken or SyntaxKind.OpenBracketToken)
            modifier = Eat();
        var modifierAttributes = modifier is null ? SyntaxList<AttributeListSyntax>.Empty() : ParseAttributeLists();
        var names = modifier is null ? ParseParameterNames(closeKind) : ParseCommaList(ParseIdentifierName);
        SyntaxToken? colon = null, equals = null;
        TypeSyntax? type = null;
        ExpressionSyntax? defaultValue = null;
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            type = ParseParameterType(closeKind);
        }
        if (At(SyntaxKind.EqualsToken))
        {
            equals = Eat();
            defaultValue = ParseExpression();
        }
        return new ParameterSyntax(attributes, modifier, modifierAttributes, names, colon, type, equals, defaultValue);
    }

    /// <summary>
    /// A value parameter's names (no var, const or out before them). Where they are followed by none of a comma, a colon, an
    /// equals sign, a semicolon and the list's end, dcc64 37.0 reports E2067 "Missing parameter type" there and reads on
    /// (TO-DO-PAS "Native Pascal: E2067 for a Value Parameter Without a Type"): each identifier another name after a missing
    /// comma, the other tokens skipped (parentheses and brackets nested), up to a colon, an equals sign, a semicolon, the
    /// list's end, begin, or a declaration section's or a routine's reserved word; so P(X Y) has two parameters, and
    /// P(X Y: Integer) is E2067 too. Names that an equals sign, a semicolon or the list's end follows are E2067 there (P(X),
    /// P(X = 5)). E2067 goes by dcc64's rule for errors close together (ReportNear): P(X; Y) gives one.
    /// </summary>
    SeparatedSyntaxList<IdentifierNameSyntax> ParseParameterNames(SyntaxKind closeKind)
    {
        var first = ParseIdentifierName();
        var items = new List<object> { first };
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        bool reported = first.Identifier.IsMissing;
        ImmutableArray<AsterDiagnostic> MissingType(SyntaxToken at)
        {
            if (reported) return [];
            reported = true;
            return ReportNear(AsterErrors.MissingParameterType(at.Source, ErrorSpan(at)));
        }
        int nesting = 0;
        while (true)
        {
            if (nesting == 0 && At(SyntaxKind.CommaToken))
            {
                items.Add(skipped.Count > 0 ? TakeAfterSkipped(skipped) : Eat());
                skipped.Clear();
                items.Add(ParseIdentifierName());
                continue;
            }
            if (nesting == 0 && (At(SyntaxKind.ColonToken) || At(SyntaxKind.EqualsToken) || At(SyntaxKind.SemicolonToken) || At(closeKind)))
            {
                if (!At(SyntaxKind.ColonToken)) ReportAtCurrent(MissingType(Current));
                break;
            }
            if (AtEnd || At(SyntaxKind.BeginKeyword) || IsSynchronizing(Current.Kind) && !At(SyntaxKind.SemicolonToken)) break;
            if (nesting == 0 && At(SyntaxKind.IdentifierToken))
            {
                var at = Current;
                items.Add(new SyntaxToken(SyntaxKind.CommaToken, SyntaxKind.None, "", null, "", at.FullStart, skipped.ToImmutable(), [], at.Source,
                    MissingType(at), isMissing: true, settings: at.Settings));
                skipped.Clear();
                items.Add(new IdentifierNameSyntax(Eat()));
                continue;
            }
            if (At(SyntaxKind.OpenParenToken) || At(SyntaxKind.OpenBracketToken)) nesting++;
            else if ((At(SyntaxKind.CloseParenToken) || At(SyntaxKind.CloseBracketToken)) && nesting > 0) nesting--;
            SkipInto(skipped, MissingType);
        }
        if (skipped.Count > 0) tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        return Separated<IdentifierNameSyntax>(items);
    }

    /// <summary>Attribute lists: [A, B(1, 'x')] [Result: Unsafe]; none where there is no [.</summary>
    SyntaxList<AttributeListSyntax> ParseAttributeLists()
    {
        if (!At(SyntaxKind.OpenBracketToken)) return SyntaxList<AttributeListSyntax>.Empty();
        var lists = new List<AttributeListSyntax>();
        while (At(SyntaxKind.OpenBracketToken))
        {
            var open = Eat();
            var attributes = ParseCommaList(ParseAttribute);
            lists.Add(new AttributeListSyntax(open, attributes, Expect(SyntaxKind.CloseBracketToken)));
        }
        return List(lists);
    }

    AttributeSyntax ParseAttribute()
    {
        SyntaxToken? target = null, targetColon = null;
        if (At(SyntaxKind.IdentifierToken) && Peek(1).Kind == SyntaxKind.ColonToken)
        {
            target = Eat();
            targetColon = Eat();
        }
        var name = ParseName(typeContext: true);
        var arguments = At(SyntaxKind.OpenParenToken) ? ParseArgumentList() : null;
        return new AttributeSyntax(target, targetColon, name, arguments);
    }

    /// <summary>&lt;K, V: class; T: IComparable&lt;T&gt;, constructor&gt;: a constraint list ends at ; or &gt;.</summary>
    TypeParameterListSyntax ParseTypeParameterList()
    {
        var open = Eat();
        var items = new List<object>();
        while (true)
        {
            var attributes = ParseAttributeLists();
            var identifier = ExpectIdentifier();
            SyntaxToken? colon = null;
            var constraints = SeparatedSyntaxList<ConstraintSyntax>.Empty();
            if (At(SyntaxKind.ColonToken))
            {
                colon = Eat();
                constraints = ParseCommaList(ParseConstraint);
            }
            items.Add(new TypeParameterSyntax(attributes, identifier, colon, constraints));
            if (!At(SyntaxKind.CommaToken) && !At(SyntaxKind.SemicolonToken)) break;
            items.Add(Eat());
        }
        return new TypeParameterListSyntax(open, Separated<TypeParameterSyntax>(items), Expect(SyntaxKind.GreaterThanToken));
    }

    ConstraintSyntax ParseConstraint() =>
        Current.Kind is SyntaxKind.ClassKeyword or SyntaxKind.RecordKeyword or SyntaxKind.ConstructorKeyword
            ? new ConstraintSyntax(Eat(), null)
            : new ConstraintSyntax(null, ParseType());

    ExportsSectionSyntax ParseExportsSection()
    {
        var keyword = Eat();
        var items = ParseCommaList(ParseExportItem);
        return new ExportsSectionSyntax(keyword, items, Expect(SyntaxKind.SemicolonToken));
    }

    ExportItemSyntax ParseExportItem()
    {
        var name = ParseName(typeContext: false);
        var parameters = At(SyntaxKind.OpenParenToken) ? ParseParameterList() : null;
        var specifiers = new List<DirectiveSpecifierSyntax>();
        while (AtWord(SyntaxKind.NameKeyword) || AtWord(SyntaxKind.IndexKeyword) || AtWord(SyntaxKind.ResidentKeyword))
        {
            var keyword = Eat();
            var values = keyword.Is(SyntaxKind.ResidentKeyword)
                ? SeparatedSyntaxList<ExpressionSyntax>.Empty()
                : Separated<ExpressionSyntax>([ParseExpression()]);
            specifiers.Add(new DirectiveSpecifierSyntax(keyword, values));
        }
        return new ExportItemSyntax(name, parameters, List(specifiers));
    }
}
