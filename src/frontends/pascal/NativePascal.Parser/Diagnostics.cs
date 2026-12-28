// Aster's diagnostics (TO-DO-PAS "Aster: Text, Tokens and the Lexer"). Their identifiers are DCC's where Delphi reports the
// same error (E2029, E2052, …), so that Delphi's users know them, and Native Pascal's NP codes otherwise; Delphi's severities
// are hints, warnings, errors and fatal errors. Each diagnostic belongs to the token or trivia it was found in, so that a
// tree carries its own and the parser's backtracking cannot duplicate or lose one.
using NativePascal.Aster.Text;

namespace NativePascal.Aster;

public enum DiagnosticSeverity { Hint, Warning, Error, Fatal }

/// <summary>A diagnostic: its identifier, severity and message, and where it is.</summary>
public sealed record AsterDiagnostic(string Id, DiagnosticSeverity Severity, string Message, SourceText Source, TextSpan Span)
{
    public LinePosition Location => Source.GetLinePosition(Span.Start);

    /// <summary>DCC's form: <c>file(line,column): error E2029: message</c>.</summary>
    public override string ToString()
    {
        var at = Location;
        string severity = Severity switch
        {
            DiagnosticSeverity.Hint => "hint",
            DiagnosticSeverity.Warning => "warning",
            DiagnosticSeverity.Fatal => "fatal",
            _ => "error",
        };
        return $"{Source.Path}({at.Line + 1},{at.Character + 1}): {severity} {Id}: {Message}";
    }
}

/// <summary>The diagnostics Aster reports, each made by a method of its own so that its identifier and text are in one place.</summary>
public static class AsterErrors
{
    static AsterDiagnostic Error(string id, string message, SourceText source, TextSpan span) =>
        new(id, DiagnosticSeverity.Error, message, source, span);

    /// <summary>E2038, a character that is no part of Delphi's syntax, or a character code (<c>#</c>) beyond U+10FFFF (DCC's text).</summary>
    public static AsterDiagnostic IllegalCharacter(SourceText source, TextSpan span, int code) =>
        Error("E2038", $"Illegal character in input file: '{Printable(code)}' (#${code:X2})", source, span);

    /// <summary>E2052, a quoted string that the line ends before it is closed.</summary>
    public static AsterDiagnostic UnterminatedString(SourceText source, TextSpan span) =>
        Error("E2052", "Unterminated string", source, span);

    /// <summary>
    /// E2057, a comment or directive that the file ends inside (DCC's text), at the file's end, naming the line the comment
    /// starts on (TO-DO-PAS "Native Pascal: The End of File Read More Than Once and Its Messages").
    /// </summary>
    public static AsterDiagnostic UnterminatedComment(SourceText source, TextSpan span, int startLine) =>
        Error("E2057", $"Unexpected end of file in comment started on line {startLine}", source, span);

    /// <summary>NP1002, a <c>$</c>, <c>%</c> or <c>#</c> without the digits it needs, or a real number whose exponent has none.</summary>
    public static AsterDiagnostic InvalidNumber(SourceText source, TextSpan span) =>
        Error("NP1002", "Invalid numeric literal", source, span);

    /// <summary>NP1004, an integer constant beyond UInt64's range.</summary>
    public static AsterDiagnostic IntegerTooLarge(SourceText source, TextSpan span) =>
        Error("NP1004", "Integer constant too large", source, span);

    /// <summary>NP1005, a line of a multiline string that does not start with the closing quotes' indentation.</summary>
    public static AsterDiagnostic MultilineIndentation(SourceText source, TextSpan span) =>
        Error("NP1005", "A line of a multiline string is indented less than its closing quotes", source, span);

    /// <summary>
    /// E2280, a conditional directive (<c>{$IF…}</c>) that the file ends before its <c>{$ENDIF}</c> (DCC's text); fatal for the
    /// outermost of those the file ends in, as dcc64 37.0 reports it.
    /// </summary>
    public static AsterDiagnostic UnterminatedConditional(SourceText source, TextSpan span, bool fatal = false) =>
        new("E2280", fatal ? DiagnosticSeverity.Fatal : DiagnosticSeverity.Error, "Unterminated conditional directive", source, span);

    /// <summary>E2003, an identifier a <c>{$IF}</c> expression names that is no constant known there (DCC's text).</summary>
    public static AsterDiagnostic UndeclaredIdentifier(SourceText source, TextSpan span, string name) =>
        Error("E2003", $"Undeclared identifier: '{name}'", source, span);

    /// <summary>E2012, a <c>{$IF}</c> expression that is not Boolean (DCC's text).</summary>
    public static AsterDiagnostic ExpressionMustBeBoolean(SourceText source, TextSpan span) =>
        Error("E2012", "Type of expression must be BOOLEAN", source, span);

    /// <summary>F1026, an include file that is not found (DCC's text).</summary>
    public static AsterDiagnostic FileNotFound(SourceText source, TextSpan span, string file) =>
        new("F1026", DiagnosticSeverity.Fatal, $"File not found: '{file}'", source, span);

    /// <summary>E2173, an <c>{$IFDEF}</c> or <c>{$IFNDEF}</c> without its symbol (DCC's text).</summary>
    public static AsterDiagnostic MissingConditionalSymbol(SourceText source, TextSpan span, string name) =>
        Error("E2173", $"Missing or invalid conditional symbol in '${name}' directive", source, span);

    /// <summary>NP1011, an include file that includes itself, or includes nested deeper than <see cref="Lexer.MaxIncludeDepth"/>.</summary>
    public static AsterDiagnostic IncludeTooDeep(SourceText source, TextSpan span, string file) =>
        Error("NP1011", $"Include file '{file}' includes itself, or includes nest too deeply", source, span);

    /// <summary>NP1012, a <c>{$IF}</c> expression Aster cannot read.</summary>
    public static AsterDiagnostic InvalidConditionalExpression(SourceText source, TextSpan span, string expression) =>
        Error("NP1012", $"Invalid conditional expression: '{expression}'", source, span);

    /// <summary>NP1013, the program's own message (<c>{$MESSAGE WARN 'text'}</c>), at the severity it asks for.</summary>
    public static AsterDiagnostic UserMessage(SourceText source, TextSpan span, DiagnosticSeverity severity, string text) =>
        new("NP1013", severity, text, source, span);

    /// <summary>
    /// E1030, a compiler directive without a name, named by its text from the <c>$</c> on (<c>'$}'</c>), or one dcc64 37.0
    /// calls invalid: <c>{$ENDIF}</c>, <c>{$IFEND}</c>, <c>{$ELSE}</c> or <c>{$ELSEIF}</c> without its <c>{$IF…}</c>, named
    /// <c>'$ENDIF'</c> (DCC's text).
    /// </summary>
    public static AsterDiagnostic InvalidDirective(SourceText source, TextSpan span, string text) =>
        Error("E1030", $"Invalid compiler directive: '{text}'", source, span);

    /// <summary>
    /// E2574, a generic type's instance after type in a type's declaration (<c>TA = type TArray&lt;Integer&gt;;</c>), at the
    /// token after it (DCC's text; TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as dcc64").
    /// </summary>
    public static AsterDiagnostic InstantiatedTypeForTypedType(SourceText source, TextSpan span) =>
        Error("E2574", "Instantiated type can not be used for TYPE'd type declaration", source, span);

    /// <summary>
    /// E2508, a generic type's declaration of a type that takes no type parameters (<c>TA&lt;T&gt; = Integer;</c>, a pointer, a
    /// set, a string, a type after type), at the type's first token (DCC's text; TO-DO-PAS "Native Pascal: A Type Declaration's
    /// Last Errors, as dcc64").
    /// </summary>
    public static AsterDiagnostic TypeParametersNotAllowed(SourceText source, TextSpan span) =>
        Error("E2508", "Type parameters not allowed on this type", source, span);

    /// <summary>
    /// E1025, an asm statement where a statement starts, which dcc64 37.0 for Win64 refuses (DCC's text; TO-DO-PAS "Native
    /// Pascal: E1025 for an asm Statement, as dcc64"); a routine's body of asm it takes.
    /// </summary>
    public static AsterDiagnostic AsmStatement(SourceText source, TextSpan span) =>
        Error("E1025", "Unsupported language feature: 'ASM'", source, span);

    /// <summary>
    /// E2226, fatal, where dcc64 37.0 for Win64 stops at a syntax error it reads no further after: an anonymous method's body
    /// of asm, after its "Declaration expected" (DCC's text; TO-DO-PAS "Native Pascal: An Anonymous Method's asm Body Read as
    /// dcc64"). The frontend's binder ends the compilation there (Binder.ReportSyntaxErrors).
    /// </summary>
    public static AsterDiagnostic CompilationTerminated(SourceText source, TextSpan span) =>
        new("E2226", DiagnosticSeverity.Fatal, "Compilation terminated; too many errors", source, span);

    /// <summary>
    /// E2029, what the parser expected where it found something else (DCC's text: <c>';' expected but 'END' found</c>), for a
    /// missing token and for a skipped one (TO-DO-PAS "Aster: The Parser").
    /// </summary>
    public static AsterDiagnostic Expected(SourceText source, TextSpan span, string expected, string found) =>
        Error("E2029", $"{expected} expected but {found} found", source, span);

    /// <summary>
    /// E2029 at the token after a routine's block's end where its begin is missing (<c>procedure B; end;</c>), in dcc64 37.0's
    /// text, which names the two words unquoted (TO-DO-PAS "Native Pascal: A Record Helper's Missing end Before a Type, and an
    /// Enumeration Among a Field's Names, as dcc64", its probes).
    /// </summary>
    public static AsterDiagnostic BeginMissingAtEnd(SourceText source, TextSpan span) =>
        Error("E2029", BeginMissingAtEndText, source, span);

    const string BeginMissingAtEndText = "BEGIN expected but END found";

    /// <summary>
    /// Whether a diagnostic is <see cref="BeginMissingAtEnd"/>'s, which dcc64 37.0 gives only where no error came before it in
    /// its unit (the parser's ParseCompound, the frontend's Binder.ReportSyntaxErrors).
    /// </summary>
    public static bool IsBeginMissingAtEnd(AsterDiagnostic diagnostic) =>
        diagnostic.Id == "E2029" && diagnostic.Message == BeginMissingAtEndText;

    /// <summary>
    /// E2067, a value parameter's names that no colon follows (DCC's text; TO-DO-PAS "Native Pascal: E2067 for a Value Parameter
    /// Without a Type"), after which dcc64 37.0 binds on.
    /// </summary>
    public static AsterDiagnostic MissingParameterType(SourceText source, TextSpan span) => Error("E2067", "Missing parameter type", source, span);

    /// <summary>
    /// E2128, a property's token where its reader or writer is wanted (DCC's text, <paramref name="found"/> as E2029 names it):
    /// "INDEX, READ or WRITE clause expected" at a reserved word, "READ or WRITE clause expected" at an identifier, as dcc64
    /// 37.0 words them after a property's index list read on (TO-DO-PAS "Native Pascal: A Property's Index Parameter of
    /// string[N] Read On as dcc64", its probes).
    /// </summary>
    public static AsterDiagnostic AccessorClauseExpected(SourceText source, TextSpan span, bool index, string found) =>
        Error("E2128", $"{(index ? "INDEX, " : "")}READ or WRITE clause expected, but {found} found", source, span);

    /// <summary>
    /// E2026, at the token after an inline declaration dcc64 37.0 reads for a constant's value after its = is missing (DCC's
    /// text; the parser's InlineDeclarationValue; TO-DO-PAS "Native Pascal: A Constant's Missing = Read On Where dcc64 Reads It
    /// Otherwise"); the binder's for a value that is no constant expression.
    /// </summary>
    public static AsterDiagnostic ConstantExpressionExpected(SourceText source, TextSpan span) =>
        Error("E2026", "Constant expression expected", source, span);

    /// <summary>
    /// W1011, a warning: the text after a program's second block whose dot is missing, which is ignored (DCC's text; TO-DO-PAS
    /// "Native Pascal: The Parser's Recovery After finalization; Inside a Routine").
    /// </summary>
    public static AsterDiagnostic TextAfterFinalEnd(SourceText source, TextSpan span) =>
        new("W1011", DiagnosticSeverity.Warning, "Text after final 'END.' - ignored by compiler", source, span);

    /// <summary>
    /// E2066, a statement after another without the semicolon between them, an operand after a statement's expression among
    /// them (DCC's text; dcc64 37.0 gives it after any statement, TO-DO-PAS "Native Pascal: The Parser's Recovery as dcc64's").
    /// </summary>
    public static AsterDiagnostic MissingOperatorOrSemicolon(SourceText source, TextSpan span) =>
        Error("E2066", "Missing operator or semicolon", source, span);

    /// <summary>
    /// E2070, an identifier where a routine's directive is that is none there (DCC's text; TO-DO-PAS "Native Pascal: The Parser
    /// Reading On as dcc64 After a Missing begin, in case Labels and After a Routine's Heading").
    /// </summary>
    public static AsterDiagnostic UnknownDirective(SourceText source, TextSpan span, string name) =>
        Error("E2070", $"Unknown directive: '{name}'", source, span);

    /// <summary>
    /// E2123, operator after class in a class, a class helper or an old-style object type, where class takes a procedure, a
    /// function, a property or var (DCC's text; TO-DO-PAS "Native Pascal: E2123 for a Class's class operator, as dcc64").
    /// </summary>
    public static AsterDiagnostic ClassMemberExpected(SourceText source, TextSpan span) =>
        Error("E2123", "PROCEDURE, FUNCTION, PROPERTY, or VAR expected", source, span);

    /// <summary>
    /// E2023, a function's name where its procedural type's colon is, in the type dcc64 37.0 reads after a field's names, and
    /// a routine read as an anonymous function among statements without its result type (DCC's text; TO-DO-PAS "Native
    /// Pascal: Type Expected After a Directive dcc64 Reads as a Field's Name, and a Message Method's Constants Read On",
    /// "Native Pascal: A Unit's Sections After initialization and finalization Read as dcc64").
    /// </summary>
    public static AsterDiagnostic FunctionNeedsResultType(SourceText source, TextSpan span) =>
        Error("E2023", "Function needs result type", source, span);

    /// <summary>
    /// E2230, a directive of a dispinterface's method other than dispid (DCC's text; TO-DO-PAS "Native Pascal: Interface Method
    /// Directives Ranked, H2219 and E2228, as dcc64").
    /// </summary>
    public static AsterDiagnostic DispinterfaceDirective(SourceText source, TextSpan span) =>
        Error("E2230", "Methods of dispinterface types cannot specify directives", source, span);

    /// <summary>
    /// E2050, initialization among a unit's interface declarations (DCC's text; TO-DO-PAS "Native Pascal: A Unit's Sections
    /// After initialization and finalization Read as dcc64").
    /// </summary>
    public static AsterDiagnostic StatementsInInterface(SourceText source, TextSpan span) =>
        Error("E2050", "Statements not allowed in interface part", source, span);

    /// <summary>
    /// E2671, a dot after a statement, which dcc64 37.0 reads as a member's of the statement (DCC's text; TO-DO-PAS "Native
    /// Pascal: A Unit's Sections After initialization and finalization Read as dcc64").
    /// </summary>
    public static AsterDiagnostic RecordTypeRequired(SourceText source, TextSpan span) =>
        Error("E2671", "Record, object, class type, or type helper required", source, span);

    /// <summary>
    /// E2357, class among declarations outside types before no routine's word (class var X: Integer;), at the token after it
    /// (DCC's text; TO-DO-PAS "Native Pascal: E2003 for a Class Method's Implementation Outside a Class in a Program").
    /// </summary>
    public static AsterDiagnostic RoutineKeywordExpected(SourceText source, TextSpan span) =>
        Error("E2357", "PROCEDURE, FUNCTION, or CONSTRUCTOR expected", source, span);

    /// <summary>E2125, a try statement whose statements end at neither except nor finally (DCC's text).</summary>
    public static AsterDiagnostic ExceptOrFinallyExpected(SourceText source, TextSpan span) =>
        Error("E2125", "EXCEPT or FINALLY expected", source, span);

    /// <summary>E2153, else after a semicolon, which ended the if statement before it (DCC's text).</summary>
    public static AsterDiagnostic SemicolonBeforeElse(SourceText source, TextSpan span) =>
        Error("E2153", "';' not allowed before 'ELSE'", source, span);

    /// <summary>
    /// NP1014, a source nested deeper than the parser's thread has stack for, at the token where the parser stopped; the
    /// file is then not parsed (TO-DO-PAS "Aster: The Parser Corpus and Checks").
    /// </summary>
    public static AsterDiagnostic NestedTooDeeply(SourceText source, TextSpan span) =>
        Error("NP1014", "Nested too deeply for the parser's stack: the file is not parsed", source, span);

    static string Printable(int code) => code is >= 0x20 and < 0xD800 or > 0xDFFF and <= 0xFFFF ? ((char)code).ToString() : "?";
}
