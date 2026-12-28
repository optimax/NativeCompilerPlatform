// What a parse is given (TO-DO-PAS "Aster: Conditional Compilation and Include Files"): conditional symbols, where include
// files are found, how a file is read, and what the binder knows that {$IF} may ask (constants, declared names).
using NativePascal.Aster.Text;

namespace NativePascal.Aster;

/// <summary>What <c>{$IF}</c> asks of the program around it: its constants and the names it declares.</summary>
public interface IConditionalEnvironment
{
    /// <summary>A constant's value: a <c>long</c>, <c>ulong</c>, <c>double</c>, <c>bool</c> or <c>string</c>; false where none is known.</summary>
    bool TryGetConstant(string name, out object? value);

    /// <summary>Whether a name is declared where the directive is (<c>Declared(X)</c>).</summary>
    bool IsDeclared(string name);
}

public sealed class ParseOptions
{
    public static ParseOptions Default { get; } = new();

    /// <summary>Conditional symbols defined besides Delphi 13's own (npas's -d).</summary>
    public IReadOnlyCollection<string> Defines { get; init; } = [];

    /// <summary>Whether Delphi 13's platform symbols are defined (<see cref="Preprocessor.PredefinedSymbols"/>).</summary>
    public bool PredefinedSymbols { get; init; } = true;

    /// <summary>Optional target-specific predefined symbols (defaults to Win64 <see cref="Preprocessor.PredefinedSymbols"/> when null).</summary>
    public IReadOnlyList<string>? PlatformSymbols { get; init; }

    /// <summary>Folders an include file is looked for in after the including file's own.</summary>
    public IReadOnlyList<string> IncludePaths { get; init; } = [];

    /// <summary>Reads a file by its full path, or gives null where there is none; by default the file system.</summary>
    public Func<string, SourceText?>? ReadFile { get; init; }

    /// <summary>Constants and declarations for <c>{$IF}</c> beyond those the unit declares before it.</summary>
    public IConditionalEnvironment? Environment { get; init; }

    /// <summary>
    /// Errors that dcc64 37.0's parser finds by the types where Aster's grammar has none (a range in a bracketed list given to
    /// an open array, WriteLn(), Include() and Exclude() without their arguments or with a third, class of TOuter.TInner): the
    /// offsets in the source parsed of the tokens they are at, a comma, a closing parenthesis, a range's '..' or a dot, and
    /// what E2029 says was expected there. The binder finds them, and the frontend parses the source again with them
    /// (Parser.ForceSkip, Parser.ForceDeclarationEnd).
    /// </summary>
    public IReadOnlyDictionary<int, string>? ForcedErrors { get; init; }

    /// <summary>
    /// What an error forced at the token a System routine's arguments end at says where that token is taken as their comma,
    /// no error of the parser's (SetLength(S; of a string, the binder's E2035 there): the arguments read on after it
    /// (Parser.ParseArgumentList).
    /// </summary>
    public const string SeparatorTaken = ",";

    /// <summary>
    /// What an error forced at the token an ordinary call's arguments end at says where the call is no System routine's
    /// argument (Take1(1 then, J := One(1 then, Take2(1, J := 'x'), the binder's call check there: the parser's "')'
    /// expected", the statement ending at that token, a word that ends no statement not skipped, and at a := the next
    /// statement read from the token after it as after a := right after an assignment's value (Parser.ParseArgumentList,
    /// ParseStatement), as dcc64 37.0 reads on.
    /// </summary>
    public const string CallEndsStatement = "')' ";

    /// <summary>
    /// What an error forced at the semicolon after a value the binder refused in a typed constant's or an initialized
    /// variable's record or array constant (a file's value, E2071) says: the declaration ends at that semicolon, the
    /// constant's closing parentheses missing without an error, and the section is read on after it, as dcc64 37.0 reads on
    /// (Parser.ParseConstantValue, ParseRecordConstant).
    /// </summary>
    public const string DeclarationEnds = "';' ";

    /// <summary>
    /// What an error forced at the name a file's or a variant's typed constant's or initialized variable's value starts with
    /// says (E2071, the binder's): the declaration ends before that name, its value and semicolon missing without an error,
    /// and the name starts the section's next declaration, as dcc64 37.0 reads on (Parser.ValueStartsDeclaration).
    /// </summary>
    public const string NextDeclarationStarts = "Declaration ";

    /// <summary>
    /// What an error forced at the token a record's typed constant's or initialized variable's whole value starts with says,
    /// where that token is neither a parenthesis nor a name (K: TP = 'x';, V: TP = [1];), or at the declaration's semicolon
    /// where the value is missing there (K: TP = ;, K: TP; without its =; the binder's RecordValueWithoutParenthesis):
    /// dcc64 37.0's "'(' expected" there, by its rule for errors close together, that token skipped, the value missing and
    /// the declaration's semicolon wanted after it by that rule, as dcc64 reads on (Parser.RecordValueSkipped; TO-DO-PAS
    /// "Native Pascal: A Record's Value Without Its Parenthesis and a Hint Directive Before a Variable's =, Read as dcc64",
    /// its probes). A value that starts with a name ends before it instead (NextDeclarationStarts).
    /// </summary>
    public const string RecordValueParenthesis = "Record ";

    /// <summary>
    /// What an error forced at the dot after a name no scope declares in a constant's, a typed constant's or an initialized
    /// variable's value says (the binder's E2003 at the name): the value ends at that dot, which is skipped without an error,
    /// the closing tokens of what the value is in missing at the name after it, the first by dcc64 37.0's rule for errors
    /// close together, and that name starts the section's next declaration, as dcc64 reads on (Parser.ParsePostfix, valueCut).
    /// In an inline variable's or constant's value among statements, the declaration ends at that dot and the statement after
    /// it starts at the name, without a semicolon, the binder's E2066 there (Parser.ParseStatementList).
    /// </summary>
    public const string ValueCut = "Value ";

    /// <summary>
    /// What an error forced at the parenthesis after a typed constant's type's last name says (the binder's
    /// ForceTypedConstantTypeEnd: N: Integer (5);, an array's element type's too): the type ends at that name, and the
    /// parenthesis starts the value after the constant's missing =, "'=' expected" there, as dcc64 37.0 reads on
    /// (Parser.ParseNamedType). After a variable's or a field's type's (V: Integer (5);), "';' expected" there, the
    /// declaration read on from the next name (Parser.ParseVarDeclaration, AtTypeEndParenthesis).
    /// </summary>
    public const string TypeEndsBeforeValue = "Type ";

    /// <summary>
    /// What an error forced at the do of a for-in loop whose variable is of string[N] says where dcc64 37.0, which reads the
    /// [N] in A after it as a for loop's start value, finds the to or the downto it skips to before another stop (for var M:
    /// string[3] in A do X := X to 3 do ...): the loop's to, last bound, do and statement read from there (the binder's;
    /// Parser.ParseForInBoundRead).
    /// </summary>
    public const string ForInToStart = "'TO' ";

    /// <summary>
    /// What an error forced at such a loop's do says where an if comes first, which dcc64 37.0 reads as a conditional
    /// expression in the last bound's place (for var M: string[3] in A do if X = 0 then X := 1;; Parser.ParseForInBoundRead).
    /// </summary>
    public const string ForInIfStart = "'ELSE' ";

    /// <summary>
    /// What an error forced at the word that starts the statement after a bare New's semicolon says (try or inherited there,
    /// the binder's ReadAsArguments): dcc64 37.0's "Identifier expected" at it, and the statements around ending there as at
    /// an asm statement, their block's end missing without an error, the routine's semicolon "';' expected" there, the
    /// declarations around reading on from it as from a statement among them (Parser.ParseStatement, ParseRoutineBody).
    /// </summary>
    public const string IdentifierEndsStatements = "Identifier ";

    /// <summary>
    /// What an error forced at the parenthesis after a constant's name says (K(Z) of a true or a typed constant that is no
    /// procedural value, the binder's BindInvocation): no call, the parenthesis an operand after the name, its operator
    /// missing, dcc64 37.0's E2066 "Missing operator or semicolon" there, as after a literal (Parser.ParseBinaryRest).
    /// </summary>
    public const string OperandAfterOperand = "Operator ";

    /// <summary>
    /// What an error forced at the token a call's arguments end at, their parenthesis missing, says where the binder reports
    /// an error of its own in place of the parser's "',' or ')' expected" (WriteLn(P; of a pointer P, E2054; New(P; before a
    /// statement, E2035 at the semicolon and E2467 at the statement; the binder's QuietCallClose and NewBeforeStatement): the
    /// arguments end there without a diagnostic, the parser reading on as after that error (Parser.ParseArgumentList).
    /// </summary>
    public const string ArgumentsEndQuietly = "Quiet ";

    /// <summary>
    /// What an error forced at the word after the comma before New's second argument says (begin, if or end there, the
    /// binder's NewOrDisposeSecond): dcc64 37.0's "Identifier expected" at it, the arguments ending there, their parenthesis
    /// missing without an error, and the statements read on from the word as from the next one (Parser.ParseArgumentList).
    /// </summary>
    public const string StatementAfterComma = "Statement ";

    /// <summary>
    /// What an error forced at the token where dcc64 37.0's reading of a System routine's call whose arguments end at a forced
    /// comma ends its statement says, where dcc64 reads on from there (the binder's CommaReadOn: I := A[Length(S, 1]; at the
    /// semicolon, I := Abs(Length(S, 1] J := 2; at J): no error of the parser's, the skip from that comma stopping there, the
    /// closing tokens around the call missing without a diagnostic, and the statements read on from that token
    /// (Parser.ForceSkip).
    /// </summary>
    public const string ReadOnAt = "ReadOn ";

    /// <summary>
    /// What an error forced at a word that ends no statement, or a ], that Write's, WriteLn's, Read's or ReadLn's arguments
    /// end at, their parenthesis missing, says where a comma follows it and the other such words after it (the binder's
    /// ForceCallClose: WriteLn(1 ] , J := 'x';): dcc64 37.0's "',' or ')' expected" there, the words skipped, and the
    /// arguments read on after the comma (Parser.ParseArgumentList).
    /// </summary>
    public const string ArgumentsGoOn = "GoOn ";

    /// <summary>
    /// What an error forced at such a word that another System routine's arguments end at, as many as it takes, says where a
    /// comma follows it and the other such words after it (the binder's ForceCallClose: I := Abs(1 ] , J := 'x';): dcc64
    /// 37.0's "')' expected" there, the words and the comma skipped by the statement list, which reads on after them, its
    /// E2066 at the next token left to the binder's rule for errors close together (Parser.ParseArgumentList,
    /// ParseStatementList).
    /// </summary>
    public const string CommaAfterWords = "Comma ";

    /// <summary>
    /// What an error forced at the opening parenthesis of a call's arguments says where a System routine's call in them took
    /// a bracket, or a word that ends no statement, after its extra argument's value and an if follows (the binder's
    /// CommaValue: WriteLn(Abs(Length(S, 1] if B then 2 else 3);): no error of the parser's; dcc64 37.0 reads the if as a
    /// conditional expression, the operand of the argument the call is in after its operator missing ("Missing operator or
    /// semicolon" at the if), and reads those arguments on after it, Write's, WriteLn's, Read's or ReadLn's, which want "','
    /// or ')'" after it (Parser.ParseArgumentList).
    /// </summary>
    public const string ConditionalInArguments = "IfIn ";

    /// <summary>The same for another routine's arguments, which want "')'" after the conditional expression (Inc(I, Abs(Length(S, 1] if B then 2 else 3;).</summary>
    public const string ConditionalInLastArgument = "IfInLast ";

    /// <summary>
    /// The same for a System routine's arguments that took the bracket themselves and want more (S := Copy(Length(S, 1] if
    /// B then 2 else 3;): the conditional expression read as their next argument, its comma missing without a diagnostic,
    /// "')'" wanted after it (Parser.ParseArgumentList).
    /// </summary>
    public const string ConditionalArgument = "IfArgument ";

    internal SourceText? Read(string path)
    {
        if (ReadFile is not null) return ReadFile(path);
        return File.Exists(path) ? SourceEncoding.Read(path) : null;
    }
}
