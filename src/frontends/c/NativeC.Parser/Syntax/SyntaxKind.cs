// The kinds of tokens and trivia; the nodes' are added between the markers by tools\AsterSyntax from Syntax.txt.
namespace NativeC.Caesar.Syntax;

public enum SyntaxKind
{
    None,
    EndOfFileToken,
    IdentifierToken,
    /// <summary>A preprocessing number, which becomes one of the next two once the preprocessor is done with it.</summary>
    NumberToken,
    IntegerLiteralToken,
    FloatingLiteralToken,
    CharacterLiteralToken,
    StringLiteralToken,
    /// <summary>A header's name between angle brackets, only in an #include directive.</summary>
    HeaderNameToken,
    /// <summary>A character no token starts with.</summary>
    BadToken,

    // Punctuation
    OpenBracketToken, CloseBracketToken, OpenParenToken, CloseParenToken, OpenBraceToken, CloseBraceToken,
    DotToken, ArrowToken, PlusPlusToken, MinusMinusToken, AmpersandToken, AsteriskToken, PlusToken, MinusToken, TildeToken,
    ExclamationToken, SlashToken, PercentToken, LessLessToken, GreaterGreaterToken, LessToken, GreaterToken, LessEqualsToken,
    GreaterEqualsToken, EqualsEqualsToken, ExclamationEqualsToken, CaretToken, BarToken, AmpersandAmpersandToken, BarBarToken,
    QuestionToken, ColonToken, ColonColonToken, SemicolonToken, DotDotDotToken, EqualsToken, AsteriskEqualsToken, SlashEqualsToken,
    PercentEqualsToken, PlusEqualsToken, MinusEqualsToken, LessLessEqualsToken, GreaterGreaterEqualsToken, AmpersandEqualsToken,
    CaretEqualsToken, BarEqualsToken, CommaToken, HashToken, HashHashToken,

    // Keywords, in the standard's order (6.4.1)
    AutoKeyword, BreakKeyword, CaseKeyword, CharKeyword, ConstKeyword, ContinueKeyword, DefaultKeyword, DoKeyword, DoubleKeyword,
    ElseKeyword, EnumKeyword, ExternKeyword, FloatKeyword, ForKeyword, GotoKeyword, IfKeyword, InlineKeyword, IntKeyword, LongKeyword,
    RegisterKeyword, RestrictKeyword, ReturnKeyword, ShortKeyword, SignedKeyword, SizeofKeyword, StaticKeyword, StructKeyword,
    SwitchKeyword, TypedefKeyword, UnionKeyword, UnsignedKeyword, VoidKeyword, VolatileKeyword, WhileKeyword, AlignasKeyword,
    AlignofKeyword, AtomicKeyword, BoolKeyword, ComplexKeyword, GenericKeyword, ImaginaryKeyword, NoreturnKeyword,
    StaticAssertKeyword, ThreadLocalKeyword,

    // Trivia
    WhitespaceTrivia,
    EndOfLineTrivia,
    /// <summary>A comment of either form, or one the file ends in.</summary>
    CommentTrivia,
    /// <summary>A preprocessing directive, from its # to its line's end, the line end left out.</summary>
    DirectiveTrivia,
    /// <summary>Source that a conditional directive leaves out.</summary>
    DisabledTextTrivia,
    /// <summary>A token of a macro's use, its name or a part of its arguments, which the tokens after it replace.</summary>
    MacroUseTrivia,
    /// <summary>A token the parser skips.</summary>
    SkippedTokensTrivia,

    // Lists
    List, SeparatedList, TokenList,

    // Nodes, written by tools\AsterSyntax\generate.py from Syntax.txt
    // <nodes>
    TranslationUnit,
    FunctionDefinition,
    VariableDeclaration,
    StaticAssert,
    EmptyDeclaration,
    InitDeclarator,
    KeywordSpecifier,
    TypeNameSpecifier,
    StructSpecifier,
    FieldDeclaration,
    FieldDeclarator,
    EnumSpecifier,
    Enumerator,
    AtomicSpecifier,
    AlignasSpecifier,
    AttributeSpecifier,
    NameDeclarator,
    PointerDeclarator,
    ParenthesizedDeclarator,
    ArrayDeclarator,
    FunctionDeclarator,
    AttributedDeclarator,
    Parameter,
    IdentifierParameter,
    TypeName,
    InitializerList,
    InitializerElement,
    MemberDesignator,
    IndexDesignator,
    NameExpression,
    LiteralExpression,
    StringExpression,
    ParenthesizedExpression,
    GenericSelection,
    GenericAssociation,
    IndexExpression,
    CallExpression,
    MemberExpression,
    PostfixExpression,
    CompoundLiteral,
    PrefixExpression,
    SizeofExpression,
    SizeofType,
    CastExpression,
    BinaryExpression,
    AssignmentExpression,
    ConditionalExpression,
    VaArgExpression,
    OffsetofExpression,
    Block,
    ExpressionStatement,
    LabeledStatement,
    CaseStatement,
    DefaultStatement,
    IfStatement,
    SwitchStatement,
    WhileStatement,
    DoStatement,
    ForStatement,
    GotoStatement,
    JumpStatement,
    ReturnStatement,
    // </nodes>
}
