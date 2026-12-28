// Expressions (TO-DO-PAS "Aster: The Parser"). Delphi's four precedences, from the lowest: the relational operators (= <> < >
// <= >= in is, and Delphi 13's is not and not in), the additive (+ - or xor), the multiplicative (* / div mod and shl shr as),
// and the unary ones (not, - and + of a sign, @ and @@), which bind to the factor after them; is and as take the type after
// them alone, so that O is TFoo and B is (O is TFoo) and B, as dcc64 37.0 reads it. A factor goes on with member
// accesses, calls, indexes and dereferences. Delphi 13's if C then A else B is a factor whose else part takes the whole
// expression after it.
using System.Collections.Immutable;
using NativePascal.Aster.Syntax;

namespace NativePascal.Aster;

internal sealed partial class Parser
{
    const int Relational = 1, Additive = 2, Multiplicative = 3;

    public ExpressionSyntax ParseExpression() => ParseBinary(Relational);

    ExpressionSyntax ParseBinary(int minimum) => ParseBinaryRest(ParseUnary(), minimum);

    /// <summary>
    /// The binary operations after <paramref name="left"/> whose precedence is at least <paramref name="minimum"/>, left to right.
    /// A number, a string or nil after an operand of a whole expression, or a parenthesis after a literal, is dcc64 37.0's E2066
    /// "Missing operator or semicolon" (case I of 1 2:, case I 1 of, WriteLn(1 2); TO-DO-PAS "Native Pascal: The Parser Reading
    /// On as dcc64 After a Missing begin, in case Labels and After a Routine's Heading", its probes): an operation whose
    /// operator is missing, the operand after it read as a factor. So is a parenthesis after a constant's name, where the
    /// binder forced it (ParseOptions.OperandAfterOperand: K(Z); TO-DO-PAS "Native Pascal: A True Constant's Name Called in a
    /// Statement, E2066 as dcc64", its probes). A parenthesis there holds a list of expressions (operandList).
    /// </summary>
    ExpressionSyntax ParseBinaryRest(ExpressionSyntax left, int minimum)
    {
        while (true)
        {
            if (AtValueCut) return left;
            // An expression that a type's name read as a value ended (TypecastSkip) goes no further.
            if (index == castEnd) return left;
            int precedence = BinaryPrecedence();
            if (precedence == 0 && minimum == Relational && (Current.Kind is SyntaxKind.IntegerLiteralToken or SyntaxKind.RealLiteralToken
                or SyntaxKind.StringLiteralToken or SyntaxKind.NilKeyword || At(SyntaxKind.OpenParenToken) && left is LiteralExpressionSyntax
                || At(SyntaxKind.OpenParenToken) && AtForcedError(out var operand) && operand == ParseOptions.OperandAfterOperand))
            {
                var missing = MissingNear(SyntaxKind.None, AsterErrors.MissingOperatorOrSemicolon(Current.Source, Current.Span));
                operandList = At(SyntaxKind.OpenParenToken);
                left = new BinaryExpressionSyntax(left, missing, null, ParseBinary(Multiplicative + 1));
                continue;
            }
            if (precedence == 0 || precedence < minimum) return left;
            // An error forced at the operator (the binder's, where dcc64 37.0 parses a factor alone: Default(I + 1),
            // IsManagedType(I * 2)): E2029 there and the tokens from it skipped (ForceSkip), as dcc64 reads on.
            if (AtForcedError(out var forced))
            {
                ForceSkip(forced);
                return left;
            }
            var op = Eat();
            SyntaxToken? second = null;
            if (op.Kind == SyntaxKind.NotKeyword) second = Eat();
            else if (op.Kind == SyntaxKind.IsKeyword && At(SyntaxKind.NotKeyword)) second = Eat();
            // is takes the type after it alone, its result the left operand of what follows at any precedence, as dcc64 37.0
            // reads it (TO-DO-PAS "Aster: is Beside and as dcc64 Reads It": O is TFoo and B is (O is TFoo) and B, B and O is
            // TFoo (B and O) is TFoo); as is multiplicative, its type alone after it too.
            var right = op.Kind == SyntaxKind.IsKeyword ? ParseUnary() : ParseBinary(precedence + 1);
            left = new BinaryExpressionSyntax(left, op, second, right);
        }
    }

    /// <summary>
    /// Whether the parenthesis about to be read is the operand after an operand whose operator is missing (ParseBinaryRest's
    /// E2066), which holds a list of expressions, as dcc64 37.0 reads 5 (Z, I) and K(Z, I) of a constant: E2066 alone, each
    /// element bound (TO-DO-PAS "Native Pascal: A True Constant's Name Called in a Statement, E2066 as dcc64", the probes of
    /// Winapi.Windows.ExtTextOut(DC, X, ...) of the run-time library's constant); kept as an ArrayConstantSyntax (ParsePrimary).
    /// A parenthesis in the list holds one expression, as elsewhere ((I, Z) in it "')' expected but ','").
    /// </summary>
    bool operandList;

    /// <summary>Whether the expression being read is an element of an operand list (operandList), whose parenthesis holds one expression.</summary>
    bool inOperandList;

    /// <summary>Whether an element of the operand list being read missed its closing parenthesis (ParsePrimary), the parser recovering since.</summary>
    bool elementClosingMissed;

    int BinaryPrecedence() => Current.Kind switch
    {
        SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken or SyntaxKind.LessThanToken or SyntaxKind.GreaterThanToken
            or SyntaxKind.LessThanEqualsToken or SyntaxKind.GreaterThanEqualsToken or SyntaxKind.InKeyword or SyntaxKind.IsKeyword => Relational,
        SyntaxKind.NotKeyword => Peek(1).Kind == SyntaxKind.InKeyword ? Relational : 0,
        SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword => Additive,
        SyntaxKind.AsteriskToken or SyntaxKind.SlashToken or SyntaxKind.DivKeyword or SyntaxKind.ModKeyword or SyntaxKind.AndKeyword
            or SyntaxKind.ShlKeyword or SyntaxKind.ShrKeyword or SyntaxKind.AsKeyword => Multiplicative,
        _ => 0,
    };

    /// <summary>Whether a token starts an expression; the parser takes at least that token when it parses one.</summary>
    static bool CanStartExpression(SyntaxKind kind) => kind is SyntaxKind.IdentifierToken or SyntaxKind.IntegerLiteralToken
        or SyntaxKind.RealLiteralToken or SyntaxKind.StringLiteralToken or SyntaxKind.NilKeyword or SyntaxKind.OpenParenToken
        or SyntaxKind.OpenBracketToken or SyntaxKind.AtToken or SyntaxKind.AtAtToken or SyntaxKind.MinusToken or SyntaxKind.PlusToken
        or SyntaxKind.NotKeyword or SyntaxKind.InheritedKeyword or SyntaxKind.StringKeyword or SyntaxKind.FileKeyword
        or SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword or SyntaxKind.IfKeyword;

    /// <summary>Whether the current token starts an expression, a control character (^H) among them, as a case label may.</summary>
    bool StartsExpression() => CanStartExpression(Current.Kind) || Current.Kind == SyntaxKind.CaretToken && IsControlCharacter();

    ExpressionSyntax ParseUnary()
    {
        switch (Current.Kind)
        {
            case SyntaxKind.NotKeyword:
            case SyntaxKind.MinusToken:
            case SyntaxKind.PlusToken:
            {
                var op = Eat();
                return new UnaryExpressionSyntax(op, ParseUnary());
            }
            case SyntaxKind.AtToken:
            case SyntaxKind.AtAtToken:
            {
                var op = Eat();
                return new AddressOfExpressionSyntax(op, ParseUnary());
            }
            default:
                return ParsePostfix(ParsePrimary());
        }
    }

    /// <summary>A caret followed at once, without trivia, by a one-letter identifier: Delphi's control character, ^H.</summary>
    bool IsControlCharacter()
    {
        var letter = Peek(1);
        if (letter.Kind != SyntaxKind.IdentifierToken || letter.Text.Length != 1) return false;
        char c = letter.Text[0];
        return (c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z') && Current.TrailingTrivia.Length == 0 && letter.LeadingTrivia.Length == 0;
    }

    ExpressionSyntax ParsePrimary()
    {
        switch (Current.Kind)
        {
            case SyntaxKind.IntegerLiteralToken:
            case SyntaxKind.RealLiteralToken:
            case SyntaxKind.StringLiteralToken:
            case SyntaxKind.NilKeyword:
                return new LiteralExpressionSyntax(Eat());
            case SyntaxKind.CaretToken when IsControlCharacter():
                // ^H where an operand starts: a control character, #8 (a pointer type's ^ is in a type, Parser.Types.cs).
                return new ControlCharacterSyntax(Eat(), Eat());
            case SyntaxKind.IdentifierToken:
                return ParseSimpleName(typeContext: false);
            case SyntaxKind.OpenParenToken:
            {
                var open = Eat();
                bool list = operandList;
                operandList = false;
                // A parenthesis that is an element of an operand list (inOperandList) holds one expression: its closing
                // parenthesis missing is dcc64 37.0's "')' expected" by its rule for errors close together, after the E2066
                // (K((Z), (I, Z)): "')' expected but ',' found"; TO-DO-PAS "Native Pascal: A try Where a Statement or an
                // Argument Is Wanted, and Lists in a Constant's Call, as dcc64", its probes).
                bool element = inOperandList;
                inOperandList = list;
                var expression = ParseExpression();
                if (list && At(SyntaxKind.CommaToken))
                {
                    var items = new List<object> { expression };
                    while (At(SyntaxKind.CommaToken))
                    {
                        items.Add(Eat());
                        items.Add(ParseExpression());
                    }
                    inOperandList = element;
                    var close = ExpectClosing(SyntaxKind.CloseParenToken);
                    // The list read on to its parenthesis after such an error, the reading after it is dcc64's again ("'END'
                    // expected but ')' found" at a parenthesis after it).
                    if (!close.IsMissing && elementClosingMissed) recovering = false;
                    elementClosingMissed = false;
                    return new ArrayConstantSyntax(open, Separated<ExpressionSyntax>(items), close);
                }
                inOperandList = element;
                if (element && !inHeader && !AtValueCut && index != cutEnd && !At(SyntaxKind.CloseParenToken))
                {
                    elementClosingMissed = true;
                    var missing = MissingNear(SyntaxKind.CloseParenToken, AsterErrors.Expected(Current.Source, ErrorSpan(Current), "')'", Describe(Current)));
                    return new ParenthesizedExpressionSyntax(open, expression, missing);
                }
                // A cut in it (AtCut) outside a statement's header ends the statement (CutEnd), and so does an error forced at
                // its parenthesis ((TT).Y of a type's name in a call's argument: "'(' expected", the binder's ForceArgumentCut).
                if (!inHeader && AtCut()) CutEnd();
                else if (!inHeader && At(SyntaxKind.CloseParenToken) && AtForcedError(out var wanted))
                {
                    if (wanted == "'('" && Peek(1).Kind == SyntaxKind.DotToken && Peek(2).Kind == SyntaxKind.IdentifierToken) CutEnd(wanted);
                    else ForceSkip(wanted);
                }
                return new ParenthesizedExpressionSyntax(open, expression, ExpectClosing(SyntaxKind.CloseParenToken));
            }
            case SyntaxKind.OpenBracketToken:
                return ParseSetConstructor();
            case SyntaxKind.InheritedKeyword:
            {
                var inherited = Eat();
                var name = At(SyntaxKind.IdentifierToken) ? ParseSimpleName(typeContext: false) : null;
                return new InheritedExpressionSyntax(inherited, name);
            }
            case SyntaxKind.StringKeyword:
                // A typecast's callee: string(P).
                return new StringTypeSyntax(Eat(), null, null, null);
            case SyntaxKind.FileKeyword:
                // The untyped file type, as string is: SizeOf(file), TypeInfo(file), a typecast's callee file(F); file of T is
                // no expression (SizeOf(file of Integer) is dcc64 37.0's E2029 "')' expected but 'OF' found").
                return new FileTypeSyntax(Eat(), null, null);
            case SyntaxKind.ProcedureKeyword:
            case SyntaxKind.FunctionKeyword:
                return ParseAnonymousMethod();
            case SyntaxKind.IfKeyword:
                return ParseConditionalExpression();
            case SyntaxKind.VarKeyword:
                // An inline var or const where an operand should be, which dcc64 37.0 reads as among statements, a declaration
                // of no value (X := var K: Integer := 1; E2010 'procedure, untyped pointer or untyped parameter', 1 + const
                // K = 2 E2008; TO-DO-PAS "Native Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index List",
                // its probes), in a declaration's value too (E2026 for a parameter's default).
                return new InlineDeclarationExpressionSyntax(ParseInlineVar());
            case SyntaxKind.ConstKeyword:
                return new InlineDeclarationExpressionSyntax(ParseInlineConst());
            case SyntaxKind.TryKeyword when statementDepth > 0:
                // A try statement where an operand should be in a statement, which dcc64 37.0 reads as a value of no type, as a
                // procedure's call (New(try ... end; E2008, F(try ... end) of an Integer parameter E2010 'procedure, untyped
                // pointer or untyped parameter'; TO-DO-PAS "Native Pascal: A try Where a Statement or an Argument Is Wanted, and
                // Lists in a Constant's Call, as dcc64", its probes), its statements bound as an inline declaration's there.
                return new InlineDeclarationExpressionSyntax(ParseTry());
            case SyntaxKind.WhileKeyword or SyntaxKind.CaseKeyword or SyntaxKind.RepeatKeyword or SyntaxKind.WithKeyword or SyntaxKind.RaiseKeyword
                or SyntaxKind.ForKeyword when statementDepth > 0:
                // So is a while, a case, a repeat, a with, a raise or a for statement (a conditional expression's false value
                // after its else's skip, if B then I then repeat … until B;: E2010 naming 'procedure, untyped pointer or untyped
                // parameter'; TO-DO-PAS "Native Pascal: Statement Words Read as Operands, a Skip Inside a repeat, and an Index's
                // E2010 Counted Twice, as dcc64", its probes).
                return new InlineDeclarationExpressionSyntax(ParseStatement());
            default:
                return MissingName("Expression");
        }
    }

    /// <summary>
    /// Member accesses, calls and typecasts, indexes and dereferences after a factor, up to a cut's dot (AtCut), which ends the
    /// expression. A dot, a parenthesis, a bracket or a caret at which the binder forces an error ends them too (a property's
    /// accessor's end, read CV.X, read GetR(1), read CArr[0], read FP^; ParseProperty). A dot after a name no scope declares
    /// in a constant's value (ParseOptions.ValueCut, the binder's) ends the value: skipped without an error, the name after
    /// it where the value ends (valueCut), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Dot After an Undeclared Name
    /// in a Constant's Value, as dcc64", its probes).
    /// </summary>
    ExpressionSyntax ParsePostfix(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (Current.Kind)
            {
                case SyntaxKind.DotToken when AtForcedError(out var cut) && cut == ParseOptions.ValueCut:
                {
                    var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                    SkipInto(skipped, _ => []);
                    AttachSkipped(skipped);
                    valueCut = Current.Position;
                    return expression;
                }
                case SyntaxKind.DotToken when AtCut():
                    return expression;
                case SyntaxKind.DotToken when !AtForcedError(out _):
                {
                    var dot = Eat();
                    // A reserved word after the dot is a member's name (TParallel.For, declared &For), as Delphi reads it.
                    expression = new MemberAccessExpressionSyntax(expression, dot,
                        SyntaxFacts.IsReservedWord(Current.Kind) ? new IdentifierNameSyntax(AsIdentifier(Eat())) : ParseSimpleName(typeContext: false));
                    break;
                }
                // A literal is called by nothing: a parenthesis after it is an operand after an operand (ParseBinaryRest).
                case SyntaxKind.OpenParenToken when expression is not LiteralExpressionSyntax && !AtForcedError(out _):
                    expression = new InvocationExpressionSyntax(expression, ParseArgumentList());
                    break;
                case SyntaxKind.OpenBracketToken when !AtForcedError(out _):
                {
                    var open = Eat();
                    headerNesting++;
                    var indexes = ParseCommaList(ParseExpression);
                    headerNesting--;
                    expression = new IndexExpressionSyntax(expression, open, indexes, ExpectClosing(SyntaxKind.CloseBracketToken));
                    break;
                }
                case SyntaxKind.CaretToken when !AtForcedError(out _):
                    expression = new DereferenceExpressionSyntax(expression, Eat());
                    break;
                default:
                    // An error forced at the token after a type's name read as a value ends the expression (TypecastSkip); not a
                    // parenthesized type's name's parenthesis that a dot follows ((TT).Y; ParsePrimary, CutEnd).
                    if (expression is IdentifierNameSyntax name && AtForcedError(out var wanted) && wanted == "'('"
                        && !(At(SyntaxKind.CloseParenToken) && Peek(1).Kind == SyntaxKind.DotToken))
                        return TypecastSkip(name);
                    return expression;
            }
        }
    }

    /// <summary>
    /// An identifier, or a generic name: always where a type is expected, and in an expression where its &lt; opens type
    /// arguments rather than a comparison (<see cref="LooksLikeTypeArguments"/>).
    /// </summary>
    SimpleNameSyntax ParseSimpleName(bool typeContext)
    {
        var identifier = ExpectIdentifier();
        if (At(SyntaxKind.LessThanToken) && !identifier.IsMissing && (typeContext || LooksLikeTypeArguments(0)))
            return new GenericNameSyntax(identifier, ParseTypeArgumentList());
        return new IdentifierNameSyntax(identifier);
    }

    IdentifierNameSyntax ParseIdentifierName() => new(ExpectIdentifier());

    /// <summary>A reserved word read as an identifier of its text, where only a name can be.</summary>
    static SyntaxToken AsIdentifier(SyntaxToken word) =>
        new(SyntaxKind.IdentifierToken, SyntaxKind.None, word.Text, null, word.Text, word.Position, word.LeadingTrivia, word.TrailingTrivia, word.Source,
            word.Diagnostics, settings: word.Settings);

    /// <summary>
    /// A dotted name: System.SysUtils, TOuter.TInner, TList&lt;T&gt;.TEnumerator. In a type's name a reserved word after a dot is a
    /// name of its text (System.string, U.file, TFoo.string of a nested &amp;string), as dcc64 37.0 reads it, which then finds it by
    /// that text or reports E2003 (System.begin); in a unit's name it is not (uses Dot.string is dcc64's E2029). A dot at which
    /// an error is forced ends the name (class of TOuter.TInner; ParseClassType).
    /// </summary>
    NameSyntax ParseName(bool typeContext)
    {
        NameSyntax name = ParseSimpleName(typeContext);
        while (At(SyntaxKind.DotToken) && (Peek(1).Kind == SyntaxKind.IdentifierToken || typeContext && SyntaxFacts.IsReservedWord(Peek(1).Kind))
            && !AtForcedError(out _))
        {
            var dot = Eat();
            name = new QualifiedNameSyntax(name, dot,
                SyntaxFacts.IsReservedWord(Current.Kind) ? new IdentifierNameSyntax(AsIdentifier(Eat())) : ParseSimpleName(typeContext));
        }
        return name;
    }

    TypeArgumentListSyntax ParseTypeArgumentList()
    {
        var open = Eat();
        var arguments = ParseCommaList(ParseType);
        return new TypeArgumentListSyntax(open, arguments, Expect(SyntaxKind.GreaterThanToken));
    }

    /// <summary>One or more items separated by commas.</summary>
    SeparatedSyntaxList<T> ParseCommaList<T>(Func<T> parseItem) where T : SyntaxNode
    {
        var items = new List<object> { parseItem() };
        // A forced comma that ends a statement's header ends the list (AtHeaderComma: for J := A[Length(S, 1)] to 2).
        while (At(SyntaxKind.CommaToken) && !AtHeaderComma())
        {
            items.Add(Eat());
            items.Add(parseItem());
        }
        return Separated<T>(items);
    }

    /// <summary>
    /// (A, B); an error forced at a comma, at the closing parenthesis or at the first argument (WriteLn(), Include(S, A, B),
    /// Pi(1)) skips from there (ForceSkip), at an argument after the first (New(P, 1)) from the comma before it, which goes
    /// without a diagnostic (ForcedAfterComma). A cut after an argument (AtCut) ends the arguments: in a statement's header
    /// (inHeader) without a diagnostic, the parenthesis missing, for the statement to read on after it (CutSkip,
    /// CutSkipTo); elsewhere ending the statement (CutEnd; TO-DO-PAS "Native Pascal: E2029 and the Statements dcc64 Skips
    /// After a Name Reported Undeclared", "Native Pascal: (X).Y With Y Far Along the Line, as dcc64").
    /// Its closing parenthesis missing after an argument is dcc64 37.0's "',' or ')' expected", by its rule for errors close
    /// together (ReportNear), so also on the line after a string the line ends in (TO-DO-PAS "Native Pascal: The End of File
    /// Read More Than Once and Its Messages", its probes); where an error is forced at the token there, which is no comma or
    /// closing parenthesis, what it says was expected (the binder's ForceCallClose: Take1(1; "')' expected"), the statement
    /// reading on from that token (TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 in What Section 16, Item 38
    /// Still Lists"). A token forced as the comma before a System routine's next argument (ParseOptions.SeparatorTaken; the
    /// binder's ForceCallClose: SetLength(S; of a string, its E2035 there; a ] and a comma right after it, SetLength(S ] ,
    /// 2)) is skipped without a diagnostic, the arguments
    /// read on after it, the next statement's start among them; where they end at no closing parenthesis, "')' expected"
    /// there by the rule for errors close together and the statement ends (argumentsEnd), as dcc64 37.0 reads on (TO-DO-PAS
    /// "Native Pascal: The Parser Reading On as dcc64 After a Call Ended Early, and Item 38's Older Cases", its probes); each
    /// such token so (FillChar(B; J; J := 'x';, the binder forcing the second while the arguments are too few). A statement
    /// that starts with a word after it, but if and inherited (while, repeat, begin, for, case, with, try, raise), ends the
    /// arguments with a missing one, begin's "Expression expected", the parenthesis missing without a diagnostic, the
    /// statement read as the next one, without E2066 (statementAfterArguments; the binder's E2008 after it, its
    /// StatementTakenAsArgument), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Item 38's Older Cases and the Arguments
    /// Checked Before E2035, as dcc64", its probes). Its parenthesis missing at a word that ends no statement or at a ]
    /// (SkippedAfterArguments), the statement list skips that word to read on (wordAfterArguments; ParseStatementList),
    /// but not after an ordinary call's error forced there (ParseOptions.CallEndsStatement: "')' expected", the statement
    /// ending at the word); at a :=, the statement skips it to read the next one after it (assignAfterArguments;
    /// ParseStatement; TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List After an Error, Further, as dcc64").
    /// An error forced at a System routine's comma before an argument beyond its last, in its arguments directly in an if's
    /// or a while's condition, ends them there, the parenthesis missing without a diagnostic, for the statement to skip from
    /// it (AtHeaderComma, CommaSkip). An error forced at the token they end at where the binder reports its own there
    /// (ParseOptions.ArgumentsEndQuietly: WriteLn(P; E2054, New(P; E2035) ends them without a diagnostic, the parser
    /// recovering as after its "',' or ')' expected"; one forced at the word after the comma before New's second argument
    /// (ParseOptions.StatementAfterComma: New(P, begin) is "Identifier expected" there, the arguments ending at it without
    /// their parenthesis, the statements read on from it (TO-DO-PAS "Native Pascal: New(P; and WriteLn(X; Read as dcc64
    /// Reads Them", its probes).
    /// </summary>
    ArgumentListSyntax ParseArgumentList()
    {
        var open = Eat();
        var items = new List<object>();
        bool separatorTaken = false, wentOn = false;
        var conditional = ConditionalAt(open);
        if (!At(SyntaxKind.CloseParenToken) && !AtForcedError(out _))
        {
            items.Add(ParseArgument());
            while (true)
            {
                // An if where a System routine's call in them ended at a bracket or a word after its extra argument's value,
                // the statements read on there (AtReadOn), which dcc64 37.0 reads in them where the binder marks them
                // (ConditionalAt; its CommaValue): the conditional expression the operand of their last argument, its
                // operator missing, its E2066 left to the binder's rule for errors close together, or their next argument,
                // its comma missing without a diagnostic; then the arguments read on, "')'" wanted after it but for Write's
                // (TO-DO-PAS "Native Pascal: What the Parser Reads On After a Bracket, as dcc64", its probes:
                // WriteLn(Abs(Length(S, 1] if B then 2 else 3; "',' or ')' expected" at the semicolon, S := Copy(Length(S,
                // 1] if B then 2 else 3; "')' expected" there). A statement dcc64 reads as an operand (OperandWord: while,
                // case, repeat, with, raise, for, goto) is read there so too, a value of no type (WriteLn(Abs(Length(S, 1]
                // case I of 1: ; end;, the binder's E2054 at the semicolon; TO-DO-PAS "Native Pascal: The Parser's Last Forms
                // After a Bracket, as dcc64", its probes).
                if (conditional is not null && index == cutEnd && AtReadOn() && OperandWord(Current.Kind))
                {
                    recovering = false;
                    if (conditional == ParseOptions.ConditionalArgument)
                    {
                        items.Add(MissingToken(SyntaxKind.CommaToken, []));
                        items.Add(new ArgumentSyntax(ParseArgumentOperand(), null, null, null, null));
                    }
                    else
                    {
                        var last = (ArgumentSyntax)items[^1];
                        bool floodBefore = floodByBinder;
                        floodByBinder = true;
                        var missing = MissingNear(SyntaxKind.None, AsterErrors.MissingOperatorOrSemicolon(Current.Source, Current.Span));
                        floodByBinder = floodBefore;
                        recovering = false;
                        var operand = new BinaryExpressionSyntax(last.Expression, missing, null, ParseArgumentOperand());
                        items[^1] = new ArgumentSyntax(operand, last.WidthColon, last.Width, last.PrecisionColon, last.Precision);
                    }
                    separatorTaken |= conditional != ParseOptions.ConditionalInArguments;
                    conditional = null;
                    continue;
                }
                // New's second argument at a word that starts or ends a statement (ParseOptions.StatementAfterComma).
                if (ForcedAfterComma(out var afterComma) && afterComma == ParseOptions.StatementAfterComma && !AtForcedError(out _))
                {
                    items.Add(Eat());
                    items.Add(new ArgumentSyntax(MissingName("Identifier"), null, null, null, null));
                    return new ArgumentListSyntax(open, Separated<ArgumentSyntax>(items), MissingToken(SyntaxKind.CloseParenToken, []));
                }
                if (At(SyntaxKind.CommaToken) && !AtForcedError(out _) && !ForcedAfterComma(out _))
                {
                    items.Add(Eat());
                    items.Add(ParseArgument());
                    continue;
                }
                // Write's arguments that end at a word that ends no statement or a ], a comma after it and the words after it
                // (ParseOptions.ArgumentsGoOn): "',' or ')' expected" at it, by the rule for errors close together, the words
                // skipped before the comma, the arguments read on after it (TO-DO-PAS "Native Pascal: A System Routine's Extra
                // Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes: WriteLn(1 ] , J := 'x';).
                if (AtForcedError(out var goOn) && goOn == ParseOptions.ArgumentsGoOn && SkippedAfterArguments(Current.Kind))
                {
                    var words = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                    SkipInto(words, token => ReportNear(AsterErrors.Expected(token.Source, ErrorSpan(token), "',' or ')'", Describe(token))));
                    while (SkippedAfterArguments(Current.Kind)) SkipInto(words, _ => []);
                    if (!At(SyntaxKind.CommaToken))
                    {
                        AttachSkipped(words);
                        break;
                    }
                    items.Add(TakeAfterSkipped(words));
                    items.Add(ParseArgument());
                    wentOn = true;
                    continue;
                }
                if (!AtForcedError(out var taken) || taken != ParseOptions.SeparatorTaken) break;
                separatorTaken = true;
                var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                bool bracket = At(SyntaxKind.CloseBracketToken);
                SkipInto(skipped, _ => []);
                // A ] taken so takes a comma right after it too (SetLength(S ] , 2)).
                if (bracket && At(SyntaxKind.CommaToken)) SkipInto(skipped, _ => []);
                items.Add(MissingAfterSkipped(SyntaxKind.CommaToken, skipped));
                if (StartsStatementWord(Current.Kind) && Current.Kind is not (SyntaxKind.IfKeyword or SyntaxKind.InheritedKeyword))
                {
                    var missing = At(SyntaxKind.BeginKeyword) ? MissingName("Expression")
                        : new IdentifierNameSyntax(MissingToken(SyntaxKind.IdentifierToken, []));
                    items.Add(new ArgumentSyntax(missing, null, null, null, null));
                    statementAfterArguments = index;
                    return new ArgumentListSyntax(open, Separated<ArgumentSyntax>(items), MissingToken(SyntaxKind.CloseParenToken, []));
                }
                items.Add(ParseArgument());
            }
        }
        // Not at a comma before an argument beyond the routine's last, the binder's "')' expected" forced there, the rest of the
        // block skipped as after any such comma (SetLength(S; 2, 3) and SetLength(S ] , 2, 3), as dcc64 37.0 reads them; TO-DO-PAS
        // "Native Pascal: What Follows a System Routine's Extra Argument Ended at a Bracket, Read as dcc64", its probes).
        if (separatorTaken && !At(SyntaxKind.CloseParenToken) && !(At(SyntaxKind.CommaToken) && AtForcedError(out _)))
        {
            argumentsEnd = index;
            return new ArgumentListSyntax(open, Separated<ArgumentSyntax>(items), MissingNear(SyntaxKind.CloseParenToken,
                AsterErrors.Expected(Current.Source, ErrorSpan(Current), "')'", Describe(Current))));
        }
        if (AtCut())
        {
            if (inHeader) return new ArgumentListSyntax(open, Separated<ArgumentSyntax>(items), MissingToken(SyntaxKind.CloseParenToken, []));
            CutEnd();
        }
        else if (AtForcedError(out var expected) && !At(SyntaxKind.CloseParenToken) && !At(SyntaxKind.CommaToken))
        {
            // The binder's error in place of the parser's (ParseOptions.ArgumentsEndQuietly): read on as after the parser's,
            // which is not reported.
            if (expected == ParseOptions.ArgumentsEndQuietly)
            {
                if (SkippedAfterArguments(Current.Kind)) (wordAfterArguments, wordAfterWrite) = (index, true);
                if (At(SyntaxKind.ColonEqualsToken)) (assignAfterArguments, assignEndsStatement) = (index, false);
                ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "',' or ')'", Describe(Current)));
                return new ArgumentListSyntax(open, Separated<ArgumentSyntax>(items), MissingToken(SyntaxKind.CloseParenToken, []));
            }
            // An ordinary call's (ParseOptions.CallEndsStatement): the statement ends at that token, a word not skipped. A System
            // routine's at a word that a comma follows (ParseOptions.CommaAfterWords): the comma skipped with the words.
            bool endsStatement = expected == ParseOptions.CallEndsStatement;
            if (expected == ParseOptions.CommaAfterWords)
            {
                expected = "')'";
                commaAfterWords = index;
            }
            if (endsStatement) expected = "')'";
            else if (SkippedAfterArguments(Current.Kind)) (wordAfterArguments, wordAfterWrite) = (index, false);
            if (At(SyntaxKind.ColonEqualsToken)) (assignAfterArguments, assignEndsStatement) = (index, endsStatement);
            return new ArgumentListSyntax(open, Separated<ArgumentSyntax>(items), MissingNear(SyntaxKind.CloseParenToken,
                AsterErrors.Expected(Current.Source, ErrorSpan(Current), expected, Describe(Current))));
        }
        // A forced comma that ends an if's or a while's condition (AtHeaderComma), left to the statement, as a cut is.
        else if (AtHeaderComma()) return new ArgumentListSyntax(open, Separated<ArgumentSyntax>(items), MissingToken(SyntaxKind.CloseParenToken, []));
        else if (AtForcedError(out expected)) ForceSkip(expected);
        else if (ForcedAfterComma(out expected)) ForceSkip(expected, afterComma: true);
        // Where a cut ended the statement (CutEnd), the parenthesis is missing without a diagnostic.
        bool closeMissing = index != cutEnd && !At(SyntaxKind.CloseParenToken) && !skipPending;
        if (closeMissing && SkippedAfterArguments(Current.Kind)) (wordAfterArguments, wordAfterWrite) = (index, true);
        if (closeMissing && At(SyntaxKind.ColonEqualsToken)) (assignAfterArguments, assignEndsStatement) = (index, false);
        // Where a constant's value ended at a dot in them (valueCut), dcc64 37.0's "')' expected" there. After Write's arguments
        // read on past the words (wentOn), "',' or ')' expected" goes by the binder's rule for errors close together, which
        // counts it where it leaves it out (WriteLn(1 ], J := 'x') in each of many routines, E2226 in the 21st; TO-DO-PAS
        // "Native Pascal: Errors Counted Toward the Limit Around a System Routine's Extra Argument, as dcc64", its probes).
        bool outerFlood = floodByBinder;
        floodByBinder |= wentOn;
        var close = index == cutEnd ? MissingAtCutEnd(SyntaxKind.CloseParenToken)
            : AtValueCut ? MissingAtValueCut(SyntaxKind.CloseParenToken)
            : !closeMissing ? Expect(SyntaxKind.CloseParenToken) : MissingNear(SyntaxKind.CloseParenToken,
                AsterErrors.Expected(Current.Source, ErrorSpan(Current), "',' or ')'", Describe(Current)));
        floodByBinder = outerFlood;
        return new ArgumentListSyntax(open, Separated<ArgumentSyntax>(items), close);
    }

    /// <summary>
    /// What ParseArgumentList reads at a statement's word in a call's arguments where the binder marks them (ConditionalAt):
    /// an if's conditional expression, else the statement within an operand of no value (InlineDeclarationExpressionSyntax,
    /// as ParseAssignedValue reads it).
    /// </summary>
    ExpressionSyntax ParseArgumentOperand() =>
        At(SyntaxKind.IfKeyword) ? ParseConditionalExpression() : new InlineDeclarationExpressionSyntax(ParseStatement());

    /// <summary>
    /// The tokens that dcc64 37.0 skips after a call's arguments that ended at one, their parenthesis missing, reading on after
    /// them, each such token after it too (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an
    /// Error, as dcc64", its probes: WriteLn(1 then J := 'x'; WriteLn(1 ] ] J := 'x'; repeat WriteLn(1 until B until B;):
    /// then, do, of, to, until and ]; at else, downto, := or a name it reads on as before.
    /// </summary>
    static bool SkippedAfterArguments(SyntaxKind kind) => kind is SyntaxKind.ThenKeyword or SyntaxKind.DoKeyword or SyntaxKind.OfKeyword
        or SyntaxKind.ToKeyword or SyntaxKind.UntilKeyword or SyntaxKind.CloseBracketToken;

    /// <summary>An argument, with Write's and Str's width and precision: X:10:2.</summary>
    ArgumentSyntax ParseArgument()
    {
        var expression = ParseExpression();
        if (!At(SyntaxKind.ColonToken)) return new ArgumentSyntax(expression, null, null, null, null);
        var widthColon = Eat();
        var width = ParseExpression();
        if (!At(SyntaxKind.ColonToken)) return new ArgumentSyntax(expression, widthColon, width, null, null);
        var precisionColon = Eat();
        return new ArgumentSyntax(expression, widthColon, width, precisionColon, ParseExpression());
    }

    /// <summary>A set or dynamic array constructor: [], [A, B..C].</summary>
    SetConstructorSyntax ParseSetConstructor()
    {
        var open = Eat();
        headerNesting++;
        var elements = At(SyntaxKind.CloseBracketToken) ? SeparatedSyntaxList<ExpressionSyntax>.Empty() : ParseCommaList(ParseRangeOrExpression);
        headerNesting--;
        return new SetConstructorSyntax(open, elements, ExpectClosing(SyntaxKind.CloseBracketToken));
    }

    /// <summary>
    /// An expression, or a range A..B (a set constructor's element, a case label); an error forced at its '..' (a bracketed
    /// list given to an open array) skips from there (ForceSkip), the expression alone.
    /// </summary>
    ExpressionSyntax ParseRangeOrExpression()
    {
        var low = ParseExpression();
        if (!At(SyntaxKind.DotDotToken)) return low;
        if (AtForcedError(out var expected))
        {
            ForceSkip(expected);
            return low;
        }
        var dotDot = Eat();
        return new RangeExpressionSyntax(low, dotDot, ParseExpression());
    }

    /// <summary>An anonymous method; its statements are no statement's header, though it is in one (inHeader); a body of asm refused (RefusedAsmBody).</summary>
    AnonymousMethodExpressionSyntax ParseAnonymousMethod()
    {
        var keyword = Eat();
        var parameters = At(SyntaxKind.OpenParenToken) ? ParseParameterList() : null;
        SyntaxToken? colon = null;
        TypeSyntax? returnType = null;
        if (keyword.Kind == SyntaxKind.FunctionKeyword || At(SyntaxKind.ColonToken))
        {
            colon = Expect(SyntaxKind.ColonToken);
            returnType = ParseType();
        }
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

    /// <summary>
    /// Delphi 13's if C then A else B. Where its else is missing, dcc64 37.0 reports "'ELSE' expected" at the token there and
    /// skips from it up to a word that starts a statement (StartsStatementWord), past end, else, until, the statements of
    /// other routines and their headings and declarations, and that word too, the next error reported, and reads the false
    /// value after it (SetLength(S; then if J = 1 then J := 2;: "'ELSE' expected but ':=' found", the value the name after
    /// the next begin, while's condition, with's object; TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a
    /// Semicolon, and Item 38's Older Cases, as dcc64", its probes); at such a word, that word alone (if J = 1 then begin
    /// J := 2 end: "Expression expected" at begin, the value J); the else missing after the skipped tokens, no word before
    /// the end of file, which dcc64 reads again for the word, its error there a line further down (TO-DO-PAS "Native Pascal:
    /// What dcc64 Still Reads Otherwise After a Broken Property Index List", its probes).
    /// </summary>
    ConditionalExpressionSyntax ParseConditionalExpression()
    {
        var ifKeyword = Eat();
        var condition = ParseExpression();
        var thenKeyword = Expect(SyntaxKind.ThenKeyword);
        var whenTrue = ParseExpression();
        SyntaxToken elseKeyword;
        if (At(SyntaxKind.ElseKeyword) || AtEnd) elseKeyword = Expect(SyntaxKind.ElseKeyword);
        else
        {
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            bool atWord = StartsStatementWord(Current.Kind);
            SkipInto(skipped, "'ELSE'");
            if (!atWord)
            {
                while (!AtEnd && !StartsStatementWord(Current.Kind)) SkipInto(skipped, _ => []);
                if (!AtEnd) SkipInto(skipped, _ => []);
                else ReadEndOfFileAgain();
            }
            recovering = false;
            elseKeyword = MissingAfterSkipped(SyntaxKind.ElseKeyword, skipped);
        }
        return new ConditionalExpressionSyntax(ifKeyword, condition, thenKeyword, whenTrue, elseKeyword, ParseExpression());
    }

    /// <summary>
    /// A constant's or an initialized variable's value: an expression, or a typed constant's array (1, 2, 3) or record
    /// (X: 1; Y: 2), nested as deep as the type. A single value in parentheses is a parenthesized expression, which the
    /// expression may go on from ((1 + 2) * 3); the semantic analysis makes it a one-element array where the type is one.
    /// A record constant's field's semicolon the binder forced the declaration's end at (ParseOptions.DeclarationEnds; after
    /// a file's value, E2071) ends the value there (constantEnded), its closing parentheses missing without an error, the
    /// semicolon left to the declaration, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: FilePos and FileSize of a Text
    /// File, as dcc64", its probes: (A: 1; F: 5; then G: ()) on the next line, "Identifier expected but ')' found"). An
    /// element that is a name the binder forced the section's next declaration to start at (ParseOptions.NextDeclarationStarts:
    /// a variant's or a file's array constant's last element, a name alone, E2071) ends the value there too, missing without
    /// an error (A: array[0..0] of Variant = (K);, K the next constant; TO-DO-PAS "Native Pascal: An Array Constant Ending at
    /// a Name Alone or Missing Its Closing Parenthesis, as dcc64", its probes). An array's or a parenthesis's closing
    /// parenthesis missing is ArrayConstantClose's.
    /// </summary>
    ExpressionSyntax ParseConstantValue()
    {
        if (ValueStartsDeclaration())
        {
            constantEnded = true;
            return MissingValue();
        }
        if (AtRecordValueStart()) return RecordValueSkipped();
        if (!At(SyntaxKind.OpenParenToken)) return ParseExpression();
        var next = Peek(1).Kind;
        if (next == SyntaxKind.CloseParenToken || next == SyntaxKind.IdentifierToken && Peek(2).Kind == SyntaxKind.ColonToken)
            return ParseRecordConstant();
        var open = Eat();
        var first = ParseConstantValue();
        if (At(SyntaxKind.CommaToken) && !constantEnded)
        {
            var items = new List<object> { first };
            while (At(SyntaxKind.CommaToken) && !constantEnded)
            {
                items.Add(Eat());
                items.Add(ParseConstantValue());
            }
            return new ArrayConstantSyntax(open, Separated<ExpressionSyntax>(items), ArrayConstantClose());
        }
        var parenthesized = new ParenthesizedExpressionSyntax(open, first, ArrayConstantClose());
        return constantEnded ? parenthesized : ParseBinaryRest(ParsePostfix(parenthesized), Relational);
    }

    /// <summary>
    /// Whether the binder forced dcc64 37.0's "'(' expected" at the current token, where a record's typed constant's or
    /// initialized variable's whole value starts, or at the declaration's semicolon where the value is missing
    /// (ParseOptions.RecordValueParenthesis).
    /// </summary>
    bool AtRecordValueStart() => AtForcedError(out var expected) && expected == ParseOptions.RecordValueParenthesis;

    /// <summary>
    /// Whether a record's value was skipped at its first token (RecordValueSkipped), the declaration's semicolon then wanted by
    /// dcc64 37.0's rule for errors close together (ParseVarDeclaration).
    /// </summary>
    bool recordValueSkipped;

    /// <summary>
    /// A record's typed constant's or initialized variable's value that does not start with a parenthesis, at a token that is
    /// no name (AtRecordValueStart), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Record's Value Without Its
    /// Parenthesis and a Hint Directive Before a Variable's =, Read as dcc64", its probes: K: TP = 'x'; "'(' expected but
    /// string constant found" alone, K: TP = ; and K: TP; then J: Integer = 1; "';' expected but identifier 'J' found"
    /// after it): "'(' expected" there by its rule for errors close together, the token skipped, the value missing.
    /// </summary>
    ExpressionSyntax RecordValueSkipped()
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, token => ReportNear(AsterErrors.Expected(token.Source, ErrorSpan(token), "'('", Describe(token))));
        recordValueSkipped = true;
        return new IdentifierNameSyntax(MissingAfterSkipped(SyntaxKind.IdentifierToken, skipped));
    }

    /// <summary>
    /// An array constant's or a parenthesis's closing parenthesis in a constant's value (ConstantClose), where it is missing at a
    /// semicolon, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: An Array Constant Ending at a Name Alone or Missing Its
    /// Closing Parenthesis, as dcc64", its probes): "')' expected" there and the semicolon skipped, the parenthesis missing
    /// after it, so that the binder's E2072 goes at the token after the semicolon and the declaration's semicolon is then
    /// missing ((1, 2; then begin, "';' expected but 'BEGIN' found"); at another token "')' expected" alone (at a name, which
    /// starts the next declaration, the binder's E2072 left out: (1 X);).
    /// </summary>
    SyntaxToken ArrayConstantClose()
    {
        if (constantEnded || AtValueCut || !At(SyntaxKind.SemicolonToken)) return ConstantClose();
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, "')'");
        return MissingAfterSkipped(SyntaxKind.CloseParenToken, skipped);
    }

    RecordConstantSyntax ParseRecordConstant()
    {
        var open = Eat();
        var items = new List<object>();
        while (At(SyntaxKind.IdentifierToken))
        {
            var identifier = Eat();
            var colon = Expect(SyntaxKind.ColonToken);
            items.Add(new RecordFieldConstantSyntax(identifier, colon, ParseConstantValue()));
            if (constantEnded || !At(SyntaxKind.SemicolonToken)) break;
            if (AtForcedError(out var expected) && expected == ParseOptions.DeclarationEnds)
            {
                constantEnded = true;
                break;
            }
            items.Add(Eat());
        }
        return new RecordConstantSyntax(open, Separated<RecordFieldConstantSyntax>(items), ConstantClose());
    }

    /// <summary>
    /// A record or an array constant's closing parenthesis: missing without an error where the value ended at a forced
    /// semicolon (constantEnded), with dcc64 37.0's "')' expected" where it ended at a dot (valueCut, MissingAtValueCut).
    /// </summary>
    SyntaxToken ConstantClose() => constantEnded ? MissingToken(SyntaxKind.CloseParenToken, [])
        : AtValueCut ? MissingAtValueCut(SyntaxKind.CloseParenToken) : Expect(SyntaxKind.CloseParenToken);
}
