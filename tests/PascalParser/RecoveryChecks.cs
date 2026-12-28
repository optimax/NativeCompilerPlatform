// The checks of broken sources (TO-DO-PAS "Aster: Error Recovery"): for each, its diagnostics exactly (one per error, at
// DCC's place and in DCC's words), its tree printing the source back, and the tree around the error and after it, which
// shows where the parser picked up again.
using NativePascal.Aster;
using NativePascal.Aster.Syntax;

namespace PascalParser;

static class RecoveryChecks
{
    const string CrLf = "\r\n";

    /// <summary>Parses a broken source; checks it prints back and has exactly the diagnostics given as "line,column ID: message".</summary>
    static SyntaxTree Broken(Checks c, string what, string source, params string[] expected)
    {
        var tree = SyntaxTree.Parse(source, "broken.pas");
        c.Equal(source, tree.Root.ToFullString(), $"{what}: the tree prints the source back");
        var found = tree.GetDiagnostics()
            .Select(d => $"{d.Location.Line + 1},{d.Location.Character + 1} {d.Id}: {d.Message}")
            .ToList();
        c.Equal(string.Join(" | ", expected), string.Join(" | ", found), $"{what}: the diagnostics");
        return tree;
    }

    /// <summary>Broken, with an error forced at the token that starts the first occurrence of <paramref name="at"/> (ParseOptions.ForcedErrors).</summary>
    static SyntaxTree Forced(Checks c, string what, string source, string at, string expectedThere, params string[] expected)
    {
        var options = new ParseOptions { ForcedErrors = new Dictionary<int, string> { [source.IndexOf(at, StringComparison.Ordinal)] = expectedThere } };
        var tree = SyntaxTree.Parse(source, "broken.pas", options);
        c.Equal(source, tree.Root.ToFullString(), $"{what}: the tree prints the source back");
        var found = tree.GetDiagnostics().Select(d => $"{d.Location.Line + 1},{d.Location.Character + 1} {d.Id}: {d.Message}").ToList();
        c.Equal(string.Join(" | ", expected), string.Join(" | ", found), $"{what}: the diagnostics");
        return tree;
    }

    static string Lines(params string[] lines) => string.Join(CrLf, lines);

    static ProgramSyntax Program(SyntaxTree tree) => (ProgramSyntax)tree.Root;

    static UnitSyntax Unit(SyntaxTree tree) => (UnitSyntax)tree.Root;

    static void Shape(Checks c, string what, SyntaxNode? node, string expected) =>
        c.Equal(expected, node is null ? "(none)" : TreePrinter.Line(node), what);

    public static void Run(Checks c)
    {
        Statements(c);
        Declarations(c);
        Types(c);
        Lexical(c);
        EndOfFile(c);
    }

    /// <summary>
    /// Errors at the end of file where dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: The End of File Read More Than Once
    /// and Its Messages", its probes): a line further down each time it reads the end of file again, after an identifier the
    /// file ends with on its line, and its messages there.
    /// </summary>
    static void EndOfFile(Checks c)
    {
        Broken(c, "a program's heading alone", "program P;", "4,1 E2029: Declaration expected but end of file found");
        Broken(c, "a program's uses cut short", Lines("program P;", "uses"),
            "3,1 E2029: Identifier expected but end of file found", "4,1 E2029: Declaration expected but end of file found");
        Broken(c, "a unit's heading alone", "unit U;",
            "3,1 E2029: 'INTERFACE' expected but end of file found", "4,1 E2029: Declaration expected but end of file found",
            "5,1 E2029: Declaration expected but end of file found");
        Broken(c, "a unit's interface alone", Lines("unit U;", "interface"),
            "4,1 E2029: Declaration expected but end of file found", "5,1 E2029: Declaration expected but end of file found");
        Broken(c, "a unit's empty type section in its interface", Lines("unit U;", "interface", "type"),
            "4,1 E2029: Identifier expected but end of file found", "5,1 E2029: Declaration expected but end of file found");
        Broken(c, "a unit's implementation alone", Lines("unit U;", "interface", "implementation"),
            "5,1 E2029: Declaration expected but end of file found");
        Broken(c, "a unit's end without its dot", Lines("unit U;", "interface", "implementation", "end"),
            "5,1 E2029: '.' expected but end of file found");
        Broken(c, "a statement after begin", Lines("program P;", "begin"), "3,1 E2029: Statement expected but end of file found");
        Broken(c, "a statement after then", Lines("program P;", "begin", "  if True then"), "4,1 E2029: Statement expected but end of file found");
        Broken(c, "a statement after try", Lines("program P;", "begin", "  try"), "4,1 E2029: Statement expected but end of file found");
        Broken(c, "a case label", Lines("program P;", "begin", "  case 1 of"), "4,1 E2029: Expression expected but end of file found");
        Broken(c, "a for statement's variable", Lines("program P;", "begin", "  for"), "4,1 E2029: Expression expected but end of file found");
        Broken(c, "a routine's declarations", Lines("program P;", "procedure X;"),
            "3,1 E2029: Declaration expected but end of file found", "3,1 E2029: ';' expected but end of file found");
        Broken(c, "a routine's statement", Lines("program P;", "procedure X;", "begin"),
            "4,1 E2029: Statement expected but end of file found", "4,1 E2029: ';' expected but end of file found");
        Broken(c, "after a type's name", Lines("program P;", "var", "  I: Integer", "", ""), "3,13 E2029: ';' expected but end of file found");
        Broken(c, "after a variable's name", Lines("program P;", "var", "  I"), "4,1 E2029: ',' or ':' expected but end of file found");
        Broken(c, "after an argument's name", Lines("program P;", "begin", "  WriteLn(X"), "3,12 E2029: ',' or ')' expected but end of file found");
        Broken(c, "after an argument", Lines("program P;", "begin", "  WriteLn(1, 2"), "4,1 E2029: ',' or ')' expected but end of file found");
        Broken(c, "after a goto's label", Lines("program P;", "label L;", "begin", "  goto L"), "5,1 E2029: 'END' expected but end of file found");
        Broken(c, "after an enumeration's member", Lines("program P;", "type", "  T = (A, B"), "4,1 E2029: ',' or ')' expected but end of file found");
        Broken(c, "after a uses clause's unit", Lines("program P;", "uses", "  A"),
            "4,1 E2029: ',' or ';' expected but end of file found", "5,1 E2029: Declaration expected but end of file found");
        Broken(c, "a comment the file ends in", Lines("program P;", "begin", "{ open"),
            "3,7 E2057: Unexpected end of file in comment started on line 3", "4,1 E2029: Statement expected but end of file found");
        Broken(c, "a comment the file ends in before a missing end", Lines("program P;", "begin", "  WriteLn(1)", "{ open"),
            "4,7 E2057: Unexpected end of file in comment started on line 4", "5,1 E2029: 'END' expected but end of file found");
        Broken(c, "a string the file ends in", Lines("program P;", "begin", "  X := 'abc"),
            "3,8 E2052: Unterminated string", "5,1 E2029: 'END' expected but end of file found");
        Broken(c, "a string its last line ends in", Lines("program P;", "begin", "  X := 'abc", ""),
            "3,8 E2052: Unterminated string", "5,1 E2029: 'END' expected but end of file found");
        Broken(c, "a conditional directive the file ends in", Lines("program P;", "begin", "{$IFDEF X"),
            "3,1 E2280: Unterminated conditional directive");
        Broken(c, "an empty var section", "program P; var begin end.", "1,16 E2029: Identifier expected but 'BEGIN' found");
        Broken(c, "an empty label section", "program P; label begin end.", "1,18 E2029: Identifier or number expected but 'BEGIN' found");
        Broken(c, "a program without its name", "program; begin end.");
        Broken(c, "a parameter at begin", Lines("program P;", "procedure X(A: Integer", "begin", "end;", "begin", "end."),
            "3,1 E2029: ';', ')' or '=' expected but 'BEGIN' found");
    }

    static void Statements(Checks c)
    {
        var tree = Broken(c, "a missing semicolon", "program P; begin A B end.", "1,20 E2066: Missing operator or semicolon");
        Shape(c, "the statements on both sides of it", Program(tree).Body, "Compound(begin Expression(A) ?; Expression(B) end)");

        tree = Broken(c, "a missing then", "program P; begin if X Y := 1 end.", "1,23 E2029: 'THEN' expected but identifier 'Y' found");
        Shape(c, "the if statement with its statement", Program(tree).Body!.Statements[0], "If(if X ?then Assignment(Y := 1))");

        tree = Broken(c, "a missing do", "program P; begin while X Inc(I) end.", "1,26 E2029: 'DO' expected but identifier 'Inc' found");
        Shape(c, "the while statement with its statement", Program(tree).Body!.Statements[0],
            "While(while X ?do Expression(Invocation(Inc ArgumentList(( I )))))");

        tree = Broken(c, "a missing parenthesis", "program P; begin X := (1 + 2; end.", "1,29 E2029: ')' expected but ';' found");
        Shape(c, "the parenthesized expression", Program(tree).Body!.Statements[0], "Assignment(X := Parenthesized(( Binary(1 + 2) ?)))");

        // dcc64 37.0's "'END' expected" at a token after a statement that ends none, skipped from as from until.
        tree = Broken(c, "a parenthesis too many", "program P; begin X := 1 + 2); end.", "1,28 E2029: 'END' expected but ')' found");
        Shape(c, "the statement before it, the parenthesis and the semicolon skipped", Program(tree).Body,
            "Compound(begin Assignment(X := Binary(1 + 2)) end)");
        c.Check(Program(tree).Body!.EndKeyword.LeadingTrivia.Any(t => t.Kind == SyntaxKind.SkippedTokensTrivia && t.Text == ")"),
            "the skipped parenthesis is trivia of the end after it");

        tree = Broken(c, "a missing expression", "program P; begin X := ; Y := 2 end.", "1,23 E2029: Expression expected but ';' found");
        Shape(c, "the statement after it", Program(tree).Body, "Compound(begin Assignment(X := ?Identifier) ; Assignment(Y := 2) end)");

        tree = Broken(c, "a missing operand", "program P; begin X := 1 + * 2; end.", "1,27 E2029: Expression expected but '*' found");
        Shape(c, "the operation goes on, * binding the missing operand", Program(tree).Body!.Statements[0],
            "Assignment(X := Binary(1 + Binary(?Identifier * 2)))");

        // dcc64 37.0 skips from then as after a cut, an if's skip past end, to the end of file here.
        tree = Broken(c, "a missing condition", "program P; begin if then X; end.", "1,21 E2029: Expression expected but 'THEN' found",
            "2,1 E2029: Statement expected but end of file found");
        Shape(c, "the if statement", Program(tree).Body!.Statements[0], "If(if ?Identifier ?then Empty)");

        tree = Broken(c, "a semicolon before else", "program P; begin if A then B; else C; end.", "1,31 E2153: ';' not allowed before 'ELSE'");
        Shape(c, "the else skipped, its statement the next", Program(tree).Body,
            "Compound(begin If(if A then Expression(B)) ; Expression(C) ; Empty end)");

        tree = Broken(c, "two errors", "program P; begin X := ; Y := ; end.",
            "1,23 E2029: Expression expected but ';' found", "1,30 E2029: Expression expected but ';' found");

        // A case statement's labels as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 After a
        // Missing begin, in case Labels and After a Routine's Heading"): a number after an operand E2066, an operation whose
        // operator is missing; a statement's word where a label should be "Expression expected", the label missing, the
        // statement read; another token there "Expression expected", and a token after a label "',' or ':' expected", skipped
        // with the tokens after them up to the next colon or comma, a statement's word, or end; E2066 between two items without a
        // semicolon, the statement after it the item's; "';' expected" after an item skipped up to the semicolon.
        tree = Broken(c, "a number after the selector", "program P; begin case X 1: A; end; end.", "1,25 E2066: Missing operator or semicolon");
        Shape(c, "the case statement, its item skipped up to end", Program(tree).Body!.Statements[0],
            "Case(case Binary(X ?None 1) ?of CaseItem(?Identifier ?: Empty) end)");

        tree = Broken(c, "a stray token among case items", "program P; begin case X of 1: A; ) 2: B; end; end.",
            "1,34 E2029: Expression expected but ')' found");
        Shape(c, "the token skipped with the label after it up to its colon", Program(tree).Body!.Statements[0],
            "Case(case X of CaseItem(1 : Expression(A) ;) CaseItem(?Identifier : Expression(B) ;) end)");
        tree = Broken(c, "a statement where a label should be", Lines("program P;", "begin", "  case X of", "    1: A;", "    begin B; end;",
            "    : C;", "    2 3: D;", "    4 E;", "    5: F", "    6: G;", "  end;", "end."), "5,5 E2029: Expression expected but 'BEGIN' found",
            "6,5 E2029: Expression expected but ':' found", "8,7 E2029: ',' or ':' expected but identifier 'E' found",
            "10,5 E2066: Missing operator or semicolon");
        Shape(c, "the items, the tokens after an error skipped up to a colon", Program(tree).Body!.Statements[0],
            "Case(case X of CaseItem(1 : Expression(A) ;) CaseItem(?Identifier ?: Compound(begin Expression(B) ; Empty end) ;) "
            + "CaseItem(?Identifier : Expression(D) ;) CaseItem(4 : Expression(Binary(F ?None 6)) ;) end)");
        tree = Broken(c, "the statements of a case item", Lines("program P;", "begin", "  case X of", "    1: A := 1", "    B := 2;",
            "    2 3: C := 1 + 1 4;", "    5 6: E;", "  else", "    F := 1 7;", "  end;", "end."), "5,5 E2066: Missing operator or semicolon",
            "6,7 E2066: Missing operator or semicolon", "6,21 E2066: Missing operator or semicolon", "7,7 E2066: Missing operator or semicolon",
            "9,12 E2066: Missing operator or semicolon");
        Shape(c, "a statement after the item's its", Program(tree).Body!.Statements[0],
            "Case(case X of CaseItem(1 : Compound(?begin Assignment(A := 1) ?; Assignment(B := 2) ?end) ;) "
            + "CaseItem(Binary(2 ?None 3) : Assignment(C := Binary(Binary(1 + 1) ?None 4)) ;) CaseItem(Binary(5 ?None 6) : Expression(E) ;) else "
            + "Assignment(F := Binary(1 ?None 7)) ; Empty end)");

        tree = Broken(c, "a missing until", "program P; begin repeat A; end.", "1,28 E2029: 'UNTIL' expected but 'END' found");
        Shape(c, "the repeat statement", Program(tree).Body!.Statements[0], "Repeat(repeat Expression(A) ; Empty ?until ?Identifier)");

        tree = Broken(c, "a missing end at the end of the file", "program P; begin X := 1", "2,1 E2029: 'END' expected but end of file found");
        tree = Broken(c, "a missing statement at the end of the file", "program P; begin X := 1;", "2,1 E2029: Statement expected but end of file found");

        // finalization; and initialization; among a routine's statements, as dcc64 37.0 reads on after them (TO-DO-PAS "Native
        // Pascal: The Parser's Recovery After finalization; Inside a Routine"): the routine's semicolon missing there too, the
        // program's block from the statements after the keyword, its end; the routine's, "'.' expected"; then the declarations
        // and a block once more, the program's rest (which the binder binds, as dcc64 does), a second missing dot W1011, the
        // text after it ignored.
        tree = Broken(c, "finalization; among a routine's statements",
            "program P; procedure Q; begin A; finalization; B; end; procedure R; begin end; begin R; end.",
            "1,34 E2029: 'END' expected but 'FINALIZATION' found", "1,34 E2029: ';' expected but 'FINALIZATION' found",
            "1,54 E2029: '.' expected but ';' found");
        Shape(c, "the routine's block up to the keyword", ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Body!.Block,
            "Compound(begin Expression(A) ; Empty ?end)");
        Shape(c, "the program's block from the keyword, its begin missing, up to the routine's end", Program(tree).Body,
            "Compound(?begin Empty ; Expression(B) ; Empty end)");
        c.Check(Program(tree).Rest is { Declarations.Count: 1, Body: not null, Dot: { IsMissing: false } }
            && Program(tree).EndOfFile.LeadingTrivia.All(t => t.Kind != SyntaxKind.SkippedTokensTrivia),
            "the declarations and the block after the missing dot are the program's rest");
        Broken(c, "initialization; among a routine's statements, and a second missing dot",
            "program P; procedure Q; begin A; initialization; B; end; begin C; end; D;",
            "1,34 E2029: Statement expected but 'INITIALIZATION' found", "1,34 E2029: ';' expected but 'INITIALIZATION' found",
            "1,56 E2029: '.' expected but ';' found", "1,70 W1011: Text after final 'END.' - ignored by compiler");
        // A unit's finalization without initialization, as dcc64 37.0 refuses it and reads on (TO-DO-PAS "Native Pascal:
        // finalization Without initialization Refused as dcc64"): after the implementation's declarations "Declaration
        // expected", after begin "'END' expected", the section read all the same.
        tree = Broken(c, "a unit's finalization without initialization", "unit U; interface implementation finalization A; B; end.",
            "1,34 E2029: Declaration expected but 'FINALIZATION' found");
        Shape(c, "its finalization section read on", Unit(tree).Finalization,
            "FinalizationSection(finalization Expression(A) ; Expression(B) ; Empty)");
        tree = Broken(c, "a unit's finalization after begin", "unit U; interface implementation begin A; finalization B; end.",
            "1,43 E2029: 'END' expected but 'FINALIZATION' found");
        Shape(c, "its finalization section after begin read on", Unit(tree).Finalization,
            "FinalizationSection(finalization Expression(B) ; Empty)");
        Broken(c, "a unit's finalization after initialization", "unit U; interface implementation initialization A; finalization B; end.");
        Broken(c, "a program's end; among its declarations, its block's", "program P; var I: Integer; end; begin end.",
            "1,31 E2029: '.' expected but ';' found");
        Broken(c, "the end of file among the declarations after a missing dot", "program P; begin end; procedure Q; begin end;",
            "1,21 E2029: '.' expected but ';' found", "2,1 E2029: Declaration expected but end of file found");

        // until, except and finally among a block's statements, as dcc64 37.0 reads on after them (TO-DO-PAS "Native Pascal: The
        // Parser's Recovery as dcc64's"): "'END' expected", the tokens skipped up to end, which a block takes as its own, or a
        // word that starts a statement or a declaration, the next error reported there; a compound statement leaves the end to
        // the one around it. A statement after another without a semicolon is E2066; a try without except or finally E2125; a
        // repeat's except "'UNTIL' expected", its condition read after it.
        tree = Broken(c, "until among a routine's statements", "program P; procedure Q; begin A; until; B; end; begin Q; end.",
            "1,34 E2029: 'END' expected but 'UNTIL' found");
        Shape(c, "the routine's block up to the word, its end after the skipped tokens",
            ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Body!.Block, "Compound(begin Expression(A) ; Empty end)");
        Shape(c, "the program's block after it", Program(tree).Body, "Compound(begin Expression(Q) ; Empty end)");
        Broken(c, "except among a routine's statements, the skip stopped at if",
            "program P; procedure Q; begin A; except B; if X then C; end; begin end.",
            "1,34 E2029: 'END' expected but 'EXCEPT' found", "1,44 E2029: ';' expected but 'IF' found", "1,60 E2029: '.' expected but ';' found");
        tree = Broken(c, "until among a compound statement's statements", "program P; procedure Q; begin begin A; until; B; end; C; end; begin end.",
            "1,40 E2029: 'END' expected but 'UNTIL' found", "1,55 E2029: Declaration expected but identifier 'C' found",
            "1,61 E2029: '.' expected but ';' found");
        Shape(c, "the compound statement, its end left to the routine's block",
            ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Body!.Block, "Compound(begin Compound(begin Expression(A) ; Empty ?end) end)");
        Broken(c, "until among an anonymous method's statements, its end left to the block around it",
            "program P; var F: TProc; begin F := procedure begin A; until; B; end; F; end.",
            "1,56 E2029: 'END' expected but 'UNTIL' found", "1,69 E2029: '.' expected but ';' found");
        Broken(c, "a statement after a compound statement", "program P; begin begin A end B end.", "1,30 E2066: Missing operator or semicolon");
        Broken(c, "a try without except or finally", "program P; begin try A; end; end.", "1,25 E2125: EXCEPT or FINALLY expected");
        tree = Broken(c, "except among a repeat's statements", "program P; begin repeat A; except B; until C; end.",
            "1,28 E2029: 'UNTIL' expected but 'EXCEPT' found", "1,38 E2029: 'END' expected but 'UNTIL' found");
        Shape(c, "the repeat's condition after the word", Program(tree).Body!.Statements[0], "Repeat(repeat Expression(A) ; Empty ?until B)");

        // Errors that dcc64 37.0's parser finds by the types, which the binder finds and forces (ParseOptions.ForcedErrors;
        // TO-DO-PAS "Native Pascal: Ranges in an Open Array's Bracketed List", "Native Pascal: Write(), WriteLn(), Read() and
        // ReadLn() With Empty Parentheses", "Native Pascal: A Second E2029 After Include() and Exclude()"): E2029 at the token,
        // the tokens skipped up to end, which the block takes as its own, or a word that stops the skip, as after until.
        tree = Forced(c, "a range forced in a routine's block", "program P; procedure Q; begin W(S([1..10])); A; end; begin end.", "..", "']'",
            "1,37 E2029: ']' expected but '..' found");
        Shape(c, "the call up to the range, its end the block's", ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Body!.Block,
            "Compound(begin Expression(Invocation(W ArgumentList(( Invocation(S ArgumentList(( SetConstructor([ 1 ?]) ?))) ?)))) end)");
        Shape(c, "the program's block after it", Program(tree).Body, "Compound(begin Empty end)");
        tree = Forced(c, "WriteLn()'s parenthesis forced in a compound statement of the program's block",
            "program P; begin if X then begin WriteLn(); A; end; end.", "); A", "'END'",
            "1,42 E2029: 'END' expected but ')' found", "1,51 E2029: '.' expected but ';' found");
        Shape(c, "the compound statement's end the program's", Program(tree).Body,
            "Compound(begin If(if X then Compound(begin Expression(Invocation(WriteLn ArgumentList(( ?)))) ?end)) end)");
        Forced(c, "a comma forced", "program P; procedure Q; begin Include(S, A, B); C; end; begin D; end.", ", B", "')'",
            "1,43 E2029: ')' expected but ',' found");
        Forced(c, "a skip forced, stopped at if, the diagnostics in the source's order",
            "program P; procedure Q; begin W([1..2]); if X then A; end; begin end.", "..", "']'",
            "1,35 E2029: ']' expected but '..' found", "1,42 E2029: ';' expected but 'IF' found", "1,58 E2029: '.' expected but ';' found");

        // A dot forced in a class reference's class (TO-DO-PAS "Native Pascal: A Qualified Name After class of"): the name ends
        // there, E2029, the dot taken for the declaration's semicolon, the name after it the next declaration's, whose '=' is
        // wanted at the token after it by the rule for errors close together, the rest skipped up to the semicolon.
        tree = Forced(c, "a dot forced after class of", "program P; type TC = class of TOuter.TInner.TDeep; TD = Integer; begin end.", ".TInner", "';'",
            "1,37 E2029: ';' expected but '.' found");
        Shape(c, "the declaration up to the dot, the next one after its semicolon", Program(tree).Declarations[0],
            "TypeSection(type TypeDeclaration(TC = ClassOfType(class of TOuter) ;) TypeDeclaration(TD = Integer ;))");
        Forced(c, "a dot forced after class of, the semicolon on the next line", Lines("program P; type TC = class of TOuter.TInner", ";", "begin end."),
            ".TInner", "';'", "1,37 E2029: ';' expected but '.' found", "2,1 E2029: '=' expected but ';' found");
    }

    static void Declarations(Checks c)
    {
        // A routine after a routine's statements whose end is missing is read as dcc64 37.0 reads it, as an anonymous method
        // (TO-DO-PAS "Native Pascal: A Unit's Sections After initialization and finalization Read as dcc64", its probes):
        // its name E2070, then the program's block a compound statement of the routine's, its dot E2671.
        var tree = Broken(c, "a routine's missing end",
            Lines("program P;", "procedure A;", "begin", "  X := 1;", "procedure B;", "begin", "end;", "begin", "end."),
            "5,11 E2070: Unknown directive: 'B'", "9,4 E2671: Record, object, class type, or type helper required",
            "10,1 E2029: 'END' expected but end of file found", "10,1 E2029: ';' expected but end of file found");
        var declarations = Program(tree).Declarations;
        c.Equal(1, declarations.Count, "the first routine alone");
        Shape(c, "the routine after the error a statement", declarations[^1],
            "RoutineDeclaration(RoutineHeading(procedure A ;) RoutineBody(Compound(begin Assignment(X := 1) ; "
            + "Expression(AnonymousMethod(procedure Compound(begin Empty end))) ; Compound(begin Empty end) ?end) ?;))");

        // A begin missing at a statement is dcc64 37.0's "Declaration expected" (TO-DO-PAS "Native Pascal: The Parser's Recovery
        // as dcc64's"), and an identifier right after a routine's heading its E2070, a directive; the tokens from there are
        // skipped up to begin, end, or a declaration's word, as dcc64 skips them (TO-DO-PAS "Native Pascal: The Parser Reading On
        // as dcc64 After a Missing begin, in case Labels and After a Routine's Heading"): a case or a try statement there ends
        // the block at its own end, the statements after it the declarations around's.
        tree = Broken(c, "a routine's missing begin", Lines("program P;", "procedure A;", "  X := 1;", "end;", "begin", "end."),
            "3,3 E2070: Unknown directive: 'X'");
        Shape(c, "its statements skipped", ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Body, "RoutineBody(Compound(?begin Empty end) ;)");

        tree = Broken(c, "a program's missing begin", "program P; X := 1; end.", "1,12 E2029: Declaration expected but identifier 'X' found");
        c.Check(Program(tree).Body is null && Program(tree).EndKeyword is { IsMissing: false }, "its statements skipped up to its end");
        Broken(c, "a program's missing begin at if", "program P; procedure Q; begin end; if X then Y; end.",
            "1,36 E2029: Declaration expected but 'IF' found");
        tree = Broken(c, "a routine's missing begin at case", Lines("program P;", "procedure Q;", "var", "  I: Integer;", "  case I of",
            "    1: A;", "  end;", "  B;", "end;", "begin", "end."), "5,3 E2029: Declaration expected but 'CASE' found",
            "8,3 E2029: Declaration expected but identifier 'B' found", "9,4 E2029: '.' expected but ';' found");
        Shape(c, "the routine's block ended at the case's end", ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Body!.Block,
            "Compound(?begin Empty end)");
        Broken(c, "a routine's missing begin at if, its block from the begin after it", Lines("program P;", "procedure Q;", "  if X then begin",
            "    A;", "  end;", "  B;", "end;", "begin", "end."), "3,3 E2029: Declaration expected but 'IF' found",
            "6,3 E2029: Declaration expected but identifier 'B' found", "7,4 E2029: '.' expected but ';' found");
        Broken(c, "an identifier after a routine's heading, its statements up to the block's begin",
            Lines("program P;", "procedure Q; Foo; overload;", "begin", "end;", "procedure R; forward; Bar;", "procedure R; begin end;", "begin", "end."),
            "2,14 E2070: Unknown directive: 'Foo'", "5,23 E2070: Unknown directive: 'Bar'");
        tree = Broken(c, "a variable's declaration skipped up to its semicolon", Lines("program P;", "var", "  X: Integer := 1;", "  Y: Integer;",
            "  Z(1);", "begin", "end."), "3,14 E2029: ';' expected but ':=' found", "5,4 E2029: ',' or ':' expected but '(' found");
        Shape(c, "the variables after it", Program(tree).Declarations[0],
            "VarSection(var VarDeclaration(X : Integer ;) VarDeclaration(Y : Integer ;) VarDeclaration(Z ?: EnumType(( EnumMember(?Identifier) ?)) ;))");
        Broken(c, "a statement after a stop, a declaration section's", Lines("program P;", "procedure Q;", "begin", "  until;", "  var J: Integer := 1;",
            "  A(J);", "end;", "begin", "end."), "4,3 E2029: 'END' expected but 'UNTIL' found", "5,3 E2029: ';' expected but 'VAR' found",
            "5,18 E2029: ';' expected but ':=' found", "6,4 E2029: ',' or ':' expected but '(' found", "7,4 E2029: '.' expected but ';' found");

        // The end of file among a unit's implementation or a program's declarations, "Declaration expected", after a routine
        // whose semicolon is missing at the unit's dot too, as dcc64 37.0 reports it.
        Broken(c, "the end of file among a program's declarations", "program P; var I: Integer;", "2,1 E2029: Declaration expected but end of file found");
        Broken(c, "the end of file among a unit's declarations", "unit U; interface implementation procedure Q; begin end;",
            "2,1 E2029: Declaration expected but end of file found");
        tree = Broken(c, "a unit's routine whose semicolon is missing at the dot", "unit U; interface implementation procedure Q; begin end.",
            "1,56 E2029: ';' expected but '.' found", "2,1 E2029: Declaration expected but end of file found");
        c.Equal(1, Unit(tree).Implementation.Declarations.Count, "the routine before the dot");
        // The end of file found on the line after the text's last, a final line end's empty line, CRLF or a lone CR, included,
        // as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: The End of File's Line and Lone CR Line Ends").
        Broken(c, "the end of file after a final CRLF", "program P;\r\nvar I: Integer;\r\n",
            "4,1 E2029: Declaration expected but end of file found");
        Broken(c, "the end of file after lone CRs", "program P;\rvar I: Integer;\r", "4,1 E2029: Declaration expected but end of file found");
        Broken(c, "an error after lone CRs", "program P;\rbegin\r  X := 1 +;\rend.", "3,11 E2029: Expression expected but ';' found");

        // absolute on a field, and names without their colon, read on as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: The
        // Second Error After absolute on a Field"): absolute the next field's name, each identifier after it another, the
        // other tokens skipped, a field after a semicolon joining the names; "Type expected" at end or begin; an error on the
        // line of the one before, up to 10 columns after it, left out.
        tree = Broken(c, "absolute on a field before another", Lines("program P;", "type", "  R = record", "    Y: Integer absolute X;",
            "    Z: Byte;", "  end;", "begin end."), "4,16 E2029: ';' expected but identifier 'absolute' found");
        Shape(c, "the names joined", Program(tree).Declarations[0],
            "TypeSection(type TypeDeclaration(R = RecordType(record VarDeclaration(Y : Integer ?;) VarDeclaration(absolute ?, X ?, Z : Byte ;) end) ;))");
        Broken(c, "absolute on a field before end", Lines("program P;", "type", "  R = record", "    Y: Integer absolute X;", "  end;",
            "begin end."), "4,16 E2029: ';' expected but identifier 'absolute' found", "5,3 E2029: Type expected but 'END' found");
        Broken(c, "absolute on a field, a name 11 columns after", Lines("program P;", "type", "  R = record", "    Y: Integer absolute X Q;",
            "  end;", "begin end."), "4,16 E2029: ';' expected but identifier 'absolute' found",
            "4,27 E2029: ',' or ':' expected but identifier 'Q' found", "5,3 E2029: Type expected but 'END' found");
        Broken(c, "a variable without its colon", Lines("program P;", "var", "  V Integer;", "begin end."),
            "3,5 E2029: ',' or ':' expected but identifier 'Integer' found", "4,1 E2029: Type expected but 'BEGIN' found");

        // dcc64 37.0's E1030 naming the identifier after the type (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50
        // Still List After an Error, as dcc64", its probe of this source).
        tree = Broken(c, "a missing semicolon between variables", "var X: Integer Y: string; begin end.",
            "1,16 E1030: Invalid compiler directive: 'Y'");
        Shape(c, "both variables", Program(tree).Declarations[0],
            "VarSection(var VarDeclaration(X : Integer ?;) VarDeclaration(Y : StringType(string) ;))");

        tree = Broken(c, "a missing type", "var X: ; Y: Integer; begin end.", "1,8 E2029: Type expected but ';' found");
        Shape(c, "the variable after it", Program(tree).Declarations[0],
            "VarSection(var VarDeclaration(X : ?Identifier ;) VarDeclaration(Y : Integer ;))");

        tree = Broken(c, "stray tokens among declarations", "program P; ) ) begin end.", "1,12 E2029: Declaration expected but ')' found");
        c.Check(Program(tree).Declarations.Count == 0 && Program(tree).Body is not null, "the main block after them");

        // A unit's implementation ends at end, which dcc64 37.0 takes for the unit's (TO-DO-PAS "Native Pascal: The End of File
        // Read More Than Once and Its Messages", its probes): end; there is "'.' expected but ';' found", the rest skipped.
        tree = Broken(c, "an end among a unit's routines",
            Lines("unit U;", "interface", "implementation", "procedure A;", "begin", "end;", "end;", "procedure B;", "begin", "end;", "end."),
            "7,4 E2029: '.' expected but ';' found");
        c.Equal(1, Unit(tree).Implementation.Declarations.Count, "the routine before it");

        tree = Broken(c, "a missing implementation", "unit U; interface procedure P; end.",
            "1,32 E2029: 'IMPLEMENTATION' expected but 'END' found");
        c.Check(Unit(tree).Interface.Declarations.Count == 1 && !Unit(tree).EndKeyword.IsMissing, "the interface, and the unit's end");

        tree = Broken(c, "a heading's missing semicolon", "unit U; interface procedure P procedure Q; implementation end.",
            "1,31 E2029: ';' expected but 'PROCEDURE' found");
        Shape(c, "the routine after it", Unit(tree).Interface.Declarations[^1], "RoutineDeclaration(RoutineHeading(procedure Q ;))");

        tree = Broken(c, "a parameter list's missing parenthesis", Lines("procedure P(A: Integer;", "begin", "end;", "begin", "end."),
            "2,1 E2029: Identifier expected but 'BEGIN' found");
        c.Check(((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Body is { Block: CompoundStatementSyntax }, "the routine's body");

        // string[N] as a parameter's or a result's type, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: string[N] in a
        // Parameter List"): the parameter list's rest skipped to its end, the result's brackets to the heading's semicolon.
        tree = Broken(c, "string[N] as a parameter's type", Lines("procedure P(S: string[5]; T: string[6]);", "begin", "end;", "begin", "end."),
            "1,22 E2029: ';', ')' or '=' expected but '[' found");
        Shape(c, "the routine, the rest of its parameters skipped", ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Heading,
            "RoutineHeading(procedure P ParameterList(( Parameter(S : StringType(string)) )) ;)");
        Broken(c, "string[N] as a parameter's and a result's type", Lines("function F(S: string[5]): string[5];", "begin", "end;", "begin", "end."),
            "1,21 E2029: ';', ')' or '=' expected but '[' found", "1,33 E2029: ';' expected but '[' found");
        Broken(c, "a parameter followed by more", Lines("type", "  TP = procedure(S: AnsiString[5]);", "  TQ = procedure(var X Y);",
            "  TR = procedure(S: Integer = 5 X);", "begin", "end."), "2,31 E2029: ';', ')' or '=' expected but '[' found",
            "3,24 E2029: ';', ')' or '=' expected but identifier 'Y' found", "4,33 E2029: ';', ')' or '=' expected but identifier 'X' found");
        Broken(c, "string[N] before a var parameter", Lines("procedure P(S: string[5]; var T: Integer);", "begin", "end;", "begin", "end."),
            "1,22 E2029: ';', ')' or '=' expected but '[' found", "1,41 E2029: ';' expected but ')' found");
        Broken(c, "string[N] as a procedural type's", Lines("type", "  TP = procedure(S: string[5]);", "  TF = function: string[5];", "begin", "end."),
            "2,27 E2029: ';', ')' or '=' expected but '[' found", "3,24 E2029: ';' expected but '[' found");

        // A value parameter without its type, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: E2067 for a Value Parameter
        // Without a Type"): E2067 at the token after its names, each identifier after it another name, the rest skipped up to a
        // semicolon or the list's end; one for two on a line up to 10 columns apart.
        tree = Broken(c, "a value parameter without its type", "program P; procedure Q(X Y 5; Z: Integer); begin end; begin end.",
            "1,26 E2067: Missing parameter type");
        Shape(c, "its names, the rest skipped", ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Heading,
            "RoutineHeading(procedure Q ParameterList(( Parameter(X ?, Y) ; Parameter(Z : Integer) )) ;)");
        Broken(c, "a value parameter without its type at the list's end", "program P; procedure Q(X); begin end; begin end.",
            "1,25 E2067: Missing parameter type");
        Broken(c, "two value parameters without their type on a line", "program P; procedure Q(X; Y); begin end; begin end.",
            "1,25 E2067: Missing parameter type");

        // A class reference or a pointer type as a parameter's or a result's type, and a hint after a class reference's class,
        // as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: class of Where dcc64 Refuses It or Binds Its Name").
        tree = Broken(c, "class of as a parameter's type", "program P; procedure Q(X: class of TObject; Y: Integer); begin end; begin end.",
            "1,27 E2029: Identifier expected but 'CLASS' found");
        Shape(c, "the type missing, the parameter after it read", ((RoutineDeclarationSyntax)Program(tree).Declarations[0]).Heading,
            "RoutineHeading(procedure Q ParameterList(( Parameter(X : ?Identifier) ; Parameter(Y : Integer) )) ;)");
        // A directive right after a routine's heading, its semicolon left out, as dcc64 37.0 reads it (TO-DO-PAS "Native
        // Pascal: A forward Routine's E2067 and the Declarations dcc64 Reads as Its Body"): forward E2070, not applied, the
        // declarations after it the routine's body; inline E1030; a calling convention taken.
        tree = Broken(c, "forward without the heading's semicolon", Lines("program P;", "procedure Q(X: Integer) forward;", "var", "  I: Integer;",
            "begin", "end."), "2,25 E2070: Unknown directive: 'forward'", "6,4 E2029: ';' expected but '.' found",
            "7,1 E2029: Declaration expected but end of file found");
        c.Check(Program(tree).Declarations.Count == 1 && Program(tree).Declarations[0] is RoutineDeclarationSyntax { Body: not null, Directives.Count: 0 },
            "the routine's body, the declarations after it");
        Broken(c, "inline without the heading's semicolon", "program P; procedure Q inline; begin end; begin end.",
            "1,24 E1030: Invalid compiler directive: 'INLINE'");
        Broken(c, "a calling convention without the heading's semicolon", "program P; procedure Q stdcall; begin end; begin end.");
        Broken(c, "a pointer type as a result's type", "program P; function F: ^Integer; begin end; begin end.",
            "1,24 E2029: Identifier expected but '^' found");
        tree = Broken(c, "a hint after a class reference's class", "program P; type TC = class of TObject deprecated; TD = Integer; begin end.",
            "1,39 E2029: ';' expected but identifier 'deprecated' found");
        c.Equal(2, ((TypeSectionSyntax)Program(tree).Declarations[0]).Declarations.Count, "the class reference and the type after it");
    }

    static void Types(Checks c)
    {
        // A type's declaration among a class's members, its end missing: the type's name a field's, its colon missing at =, the
        // name after it another field's, "Type expected" at begin, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The
        // Declarations dcc64 Reads After E2379 With Another Directive, a class operator or a class var Section", its probes).
        var tree = Broken(c, "a class's missing end before a type", "type TFoo = class X: Integer; TBar = Integer; begin end.",
            "1,36 E2029: ',' or ':' expected but '=' found", "1,47 E2029: Type expected but 'BEGIN' found");
        var section = (TypeSectionSyntax)Program(tree).Declarations[0];
        c.Equal(1, section.Declarations.Count, "the class alone");
        c.Check(section.Declarations[0] is { Type: ClassTypeSyntax { Members.Count: 2 } }, "the type's name a field's of the class");

        tree = Broken(c, "a class's missing end before implementation",
            Lines("unit U;", "interface", "type", "  TFoo = class", "    procedure A;", "implementation", "procedure TFoo.A;", "begin", "end;", "end."),
            "6,1 E2029: 'END' expected but 'IMPLEMENTATION' found");
        Shape(c, "the method's implementation", Unit(tree).Implementation.Declarations[0],
            "RoutineDeclaration(RoutineHeading(procedure QualifiedName(TFoo . A) ;) RoutineBody(Compound(begin Empty end) ;))");

        // Before a method's implementation: its heading a member (the binder's E2003 for TFoo), its begin ending the class and
        // its block the program's, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Qualified Method Heading Among a Type's
        // Members, as dcc64", its probes).
        tree = Broken(c, "a class's missing end before a method's implementation",
            Lines("type", "  TFoo = class", "    procedure A;", "procedure TFoo.A;", "begin", "end;", "begin", "end."),
            "5,1 E2029: 'END' expected but 'BEGIN' found", "6,4 E2029: '.' expected but ';' found");
        c.Check(Program(tree).Declarations.Count == 1 && Program(tree).Declarations[0] is TypeSectionSyntax { Declarations: [{ Type: ClassTypeSyntax { Members.Count: 2 } }] },
            "the method's implementation's heading a member of the class");

        // A var section is a record's member too (Delphi 2006), so the record takes it, as DCC does, and ends at begin.
        tree = Broken(c, "a record's missing end before a var section",
            Lines("type", "  TRec = record", "    X: Integer;", "var", "  R: TRec;", "begin", "end."),
            "6,1 E2029: 'END' expected but 'BEGIN' found");
        c.Check(Program(tree).Declarations.Count == 1 && Program(tree).Body is { BeginKeyword.IsMissing: false },
            "the type section, and the main block after it");

        // A field's names that end at procedure, function or property, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: A
        // Field's or a Variable's Names Ending Without Their Colon as dcc64 Reads On"): a procedural type, the method's name
        // after it E2070, left out by the rule for errors close together; property, its name and colon skipped.
        tree = Broken(c, "a field's names before a method", "program P; type TA = class A procedure M; end; begin end.",
            "1,30 E2029: ',' or ':' expected but 'PROCEDURE' found");
        Shape(c, "the field of a procedural type", Program(tree).Declarations[0],
            "TypeSection(type TypeDeclaration(TA = ClassType(class VarDeclaration(A ?: ProceduralType(procedure) ;) end) ;))");
        Broken(c, "a field's names before a method far apart", Lines("type", "  TA = class", "    A", "    procedure            M;", "  end;", "begin", "end."),
            "4,5 E2029: ',' or ':' expected but 'PROCEDURE' found", "4,26 E2070: Unknown directive: 'M'");
        Broken(c, "a field's names before a property", Lines("type", "  TA = class", "    A", "    property P: Integer;", "  end;", "begin", "end."),
            "4,5 E2029: ',' or ':' expected but 'PROPERTY' found", "4,24 E2029: ',' or ':' expected but ';' found", "5,3 E2029: Type expected but 'END' found");
    }

    static void Lexical(Checks c)
    {
        var tree = Broken(c, "an illegal character", "program P; begin X := 1 ? 2; end.", "1,25 E2038: Illegal character in input file: '?' (#$3F)");
        Shape(c, "the statements around it", Program(tree).Body, "Compound(begin Assignment(X := 1) ?; Expression(2) ; Empty end)");

        tree = Broken(c, "an illegal character among declarations", "program P; ? begin end.",
            "1,12 E2038: Illegal character in input file: '?' (#$3F)");

        // dcc64 37.0 reports the E2066 after the string, which the lexer's error does not leave out (MissingNear).
        tree = Broken(c, "an unterminated string", Lines("program P;", "begin", "  X := 'abc;", "  Y := 2;", "end."),
            "3,8 E2052: Unterminated string", "4,3 E2066: Missing operator or semicolon");
        Shape(c, "the statement after it", Program(tree).Body, "Compound(begin Assignment(X := 'abc;) ?; Assignment(Y := 2) ; Empty end)");

        // An invalid directive's E1030 comes before the parser's E2066 after it, which dcc64 37.0's rule for errors close
        // together then leaves out (TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 After a Missing begin, in case
        // Labels and After a Routine's Heading").
        Broken(c, "an invalid directive before a statement", "program P; begin WriteLn(1) {$} WriteLn(2); end.",
            "1,29 E1030: Invalid compiler directive: '$}'");
    }
}
