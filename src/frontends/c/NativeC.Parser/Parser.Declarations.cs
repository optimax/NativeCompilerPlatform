// Declarations (6.7) and external definitions (6.9).
using NativeC.Caesar.Syntax;

namespace NativeC.Caesar;

internal sealed partial class Parser
{
    static readonly SyntaxList<VariableDeclarationSyntax> noDeclarations = new([]);

    public TranslationUnitSyntax ParseTranslationUnit()
    {
        var members = new List<BlockItemSyntax>();
        while (!Is(SyntaxKind.EndOfFileToken))
        {
            int before = taken;
            if (StartsDeclaration() || Is(SyntaxKind.SemicolonToken) || Is(SyntaxKind.IdentifierToken) || Is(SyntaxKind.AsteriskToken)) members.Add(ParseDeclaration(external: true));
            else
            {
                Error(DiagnosticIds.Expected, $"a declaration expected but {Described(Peek())} found");
                Skip();
                continue;
            }
            if (taken == before) Skip();
        }
        return new TranslationUnitSyntax(new SyntaxList<BlockItemSyntax>(members), Take());
    }

    /// <summary>Whether a declaration starts here: with a specifier, a typedef name, or a name before another as an unknown type's.</summary>
    bool StartsDeclaration()
    {
        var token = Peek();
        if (IsSpecifierWord(token.Kind) || token.Kind == SyntaxKind.StaticAssertKeyword) return true;
        if (token.Kind == SyntaxKind.OpenBracketToken) return Peek(1).Kind == SyntaxKind.OpenBracketToken;
        if (token.Kind != SyntaxKind.IdentifierToken) return false;
        if (IsAttributeWord(token) || IsConvention(token) || IsInlineWord(token)) return true;
        if (IsTypedefName(token)) return Peek(1).Kind != SyntaxKind.ColonToken;
        return Peek(1).Kind == SyntaxKind.IdentifierToken && !IsConvention(Peek(1));
    }

    static bool IsSpecifierWord(SyntaxKind kind) => IsTypeWord(kind) || kind is SyntaxKind.TypedefKeyword or SyntaxKind.ExternKeyword or SyntaxKind.StaticKeyword
        or SyntaxKind.AutoKeyword or SyntaxKind.RegisterKeyword or SyntaxKind.ThreadLocalKeyword or SyntaxKind.InlineKeyword or SyntaxKind.NoreturnKeyword
        or SyntaxKind.AlignasKeyword || IsQualifier(kind);

    static bool IsQualifier(SyntaxKind kind) => kind is SyntaxKind.ConstKeyword or SyntaxKind.VolatileKeyword or SyntaxKind.RestrictKeyword or SyntaxKind.AtomicKeyword;

    static bool IsTypeWord(SyntaxKind kind) => kind is SyntaxKind.VoidKeyword or SyntaxKind.CharKeyword or SyntaxKind.ShortKeyword or SyntaxKind.IntKeyword
        or SyntaxKind.LongKeyword or SyntaxKind.FloatKeyword or SyntaxKind.DoubleKeyword or SyntaxKind.SignedKeyword or SyntaxKind.UnsignedKeyword
        or SyntaxKind.BoolKeyword or SyntaxKind.ComplexKeyword or SyntaxKind.ImaginaryKeyword or SyntaxKind.StructKeyword or SyntaxKind.UnionKeyword or SyntaxKind.EnumKeyword;

    // The words of other compilers that system headers and programs for them use.
    static bool IsAttributeWord(SyntaxToken token) => token.ValueText is "__declspec" or "__attribute__";
    static bool IsConvention(SyntaxToken token) => token.Kind == SyntaxKind.IdentifierToken && token.ValueText is "__cdecl" or "__stdcall" or "__fastcall";
    static bool IsInlineWord(SyntaxToken token) => token.ValueText is "__inline" or "__forceinline" or "__inline__";

    // Declaration specifiers (6.7), or a member's specifiers and qualifiers. A typedef name is one only where no type was named before
    // it: in `typedef int T; { unsigned T; }` the second T is what is declared.
    SyntaxList<SpecifierSyntax> ParseSpecifiers(out bool isTypedef, out bool hasType)
    {
        var specifiers = new List<SpecifierSyntax>();
        isTypedef = hasType = false;
        while (true)
        {
            var token = Peek();
            switch (token.Kind)
            {
                case SyntaxKind.StructKeyword or SyntaxKind.UnionKeyword: specifiers.Add(ParseStruct()); hasType = true; continue;
                case SyntaxKind.EnumKeyword: specifiers.Add(ParseEnum()); hasType = true; continue;
                case SyntaxKind.AlignasKeyword: specifiers.Add(ParseAlignas()); continue;
                case SyntaxKind.AtomicKeyword when Peek(1).Kind == SyntaxKind.OpenParenToken:
                    specifiers.Add(new AtomicSpecifierSyntax(Take(), Take(), ParseTypeName(), Expect(SyntaxKind.CloseParenToken, "')'")));
                    hasType = true;
                    continue;
                case SyntaxKind.OpenBracketToken when Peek(1).Kind == SyntaxKind.OpenBracketToken: specifiers.Add(ParseAttribute()); continue;
                case SyntaxKind.IdentifierToken:
                    if (IsAttributeWord(token)) { specifiers.Add(ParseAttribute()); continue; }
                    if (IsConvention(token) || IsInlineWord(token)) { specifiers.Add(new KeywordSpecifierSyntax(Take())); continue; }
                    if (hasType) break;
                    if (IsTypedefName(token)) { specifiers.Add(new TypeNameSpecifierSyntax(Take())); hasType = true; continue; }
                    // A name where a type belongs, and what it would declare after it.
                    if (Peek(1).Kind == SyntaxKind.IdentifierToken || Peek(1).Kind == SyntaxKind.AsteriskToken && Peek(2).Kind == SyntaxKind.IdentifierToken)
                    {
                        Error(DiagnosticIds.UnknownType, $"unknown type name '{token.ValueText}'");
                        specifiers.Add(new TypeNameSpecifierSyntax(Take()));
                        hasType = true;
                        continue;
                    }
                    break;
                default:
                    if (!IsSpecifierWord(token.Kind)) break;
                    isTypedef |= token.Kind == SyntaxKind.TypedefKeyword;
                    hasType |= IsTypeWord(token.Kind);
                    specifiers.Add(new KeywordSpecifierSyntax(Take()));
                    continue;
            }
            return new SyntaxList<SpecifierSyntax>(specifiers);
        }
    }

    DeclarationSyntax ParseDeclaration(bool external)
    {
        if (Is(SyntaxKind.SemicolonToken)) return new EmptyDeclarationSyntax(Take());
        if (Is(SyntaxKind.StaticAssertKeyword)) return ParseStaticAssert();
        var start = Peek();
        var specifiers = ParseSpecifiers(out bool isTypedef, out bool hasType);
        if (!hasType) Error(DiagnosticIds.TypeMissing, "a declaration needs a type", start);
        var declarators = new List<object>();
        if (!Is(SyntaxKind.SemicolonToken))
        {
            while (true)
            {
                parameterScope = null;
                var declarator = ParseDeclarator(DeclaratorUse.Named);
                var name = NameOf(declarator);
                Declare(name, isTypedef);
                if (external && declarators.Count == 0 && declarator is not NameDeclaratorSyntax && FunctionBodyFollows(declarator)) return ParseFunction(specifiers, declarator);
                SyntaxToken? equals = TakeIf(SyntaxKind.EqualsToken);
                declarators.Add(new InitDeclaratorSyntax(declarator, equals, equals is null ? null : ParseInitializer()));
                if (!Is(SyntaxKind.CommaToken)) break;
                declarators.Add(Take());
            }
        }
        return new VariableDeclarationSyntax(specifiers, new SeparatedSyntaxList<InitDeclaratorSyntax>(declarators), EndOfStatement("a declaration"));
    }

    // Whether a declarator is a function's whose body comes next, declarations of its old-style parameters before it or none.
    bool FunctionBodyFollows(DeclaratorSyntax declarator)
    {
        if (parameterScope is null) return false;
        if (Is(SyntaxKind.OpenBraceToken)) return true;
        while (true)
        {
            if (declarator is ParenthesizedDeclaratorSyntax parenthesized) declarator = parenthesized.Declarator;
            else if (declarator is PointerDeclaratorSyntax pointer) declarator = pointer.Declarator;
            else if (declarator is AttributedDeclaratorSyntax attributed) declarator = attributed.Declarator;
            else break;
        }
        return declarator is FunctionDeclaratorSyntax { Parameters: { Count: > 0 } parameters } && parameters[0] is IdentifierParameterSyntax && StartsDeclaration();
    }

    FunctionDefinitionSyntax ParseFunction(SyntaxList<SpecifierSyntax> specifiers, DeclaratorSyntax declarator)
    {
        PushScope(parameterScope);
        var declarations = new List<VariableDeclarationSyntax>();
        while (!Is(SyntaxKind.OpenBraceToken) && StartsDeclaration())
            if (ParseDeclaration(external: false) is VariableDeclarationSyntax declaration) declarations.Add(declaration);
        var body = ParseBlock(ownScope: false);
        PopScope();
        return new FunctionDefinitionSyntax(specifiers, declarator, declarations.Count == 0 ? noDeclarations : new(declarations), body);
    }

    StaticAssertSyntax ParseStaticAssert()
    {
        var keyword = Take();
        var open = Expect(SyntaxKind.OpenParenToken, "'('");
        var condition = ParseConditional();
        var comma = TakeIf(SyntaxKind.CommaToken);
        return new StaticAssertSyntax(keyword, open, condition, comma, comma is null ? null : ParseConditional(), Expect(SyntaxKind.CloseParenToken, "')'"), EndOfStatement("a static assertion"));
    }

    enum DeclaratorUse { Named, Abstract, Parameter }

    // The scope of the parameters of the function a declarator declares: those nearest to its name.
    Dictionary<string, bool>? parameterScope;

    /// <summary>The name a declarator declares; null for an abstract one.</summary>
    internal static SyntaxToken? NameOf(DeclaratorSyntax? declarator)
    {
        while (true)
            switch (declarator)
            {
                case NameDeclaratorSyntax name: return name.Identifier;
                case PointerDeclaratorSyntax pointer: declarator = pointer.Declarator; break;
                case ParenthesizedDeclaratorSyntax parenthesized: declarator = parenthesized.Declarator; break;
                case ArrayDeclaratorSyntax array: declarator = array.Declarator; break;
                case FunctionDeclaratorSyntax function: declarator = function.Declarator; break;
                case AttributedDeclaratorSyntax attributed: declarator = attributed.Declarator; break;
                default: return null;
            }
    }

    DeclaratorSyntax ParseDeclarator(DeclaratorUse use)
    {
        if (Is(SyntaxKind.AsteriskToken))
        {
            var asterisk = Take();
            var qualifiers = new List<SpecifierSyntax>();
            while (IsQualifier(Kind) || IsConvention(Peek())) qualifiers.Add(new KeywordSpecifierSyntax(Take()));
            return new PointerDeclaratorSyntax(asterisk, new(qualifiers), ParseDeclarator(use));
        }
        DeclaratorSyntax declarator;
        if (Is(SyntaxKind.OpenParenToken) && ParenthesisNests(use))
        {
            var open = Take();
            var conventions = new List<SpecifierSyntax>();
            while (IsConvention(Peek())) conventions.Add(new KeywordSpecifierSyntax(Take()));
            declarator = new ParenthesizedDeclaratorSyntax(open, new(conventions), ParseDeclarator(use), Expect(SyntaxKind.CloseParenToken, "')'"));
        }
        else if (use != DeclaratorUse.Abstract && Is(SyntaxKind.IdentifierToken)) declarator = new NameDeclaratorSyntax(Take());
        else
        {
            if (use == DeclaratorUse.Named) Error(DiagnosticIds.DeclaratorExpected, $"a name expected but {Described(Peek())} found");
            declarator = new NameDeclaratorSyntax(null);
        }
        while (true)
        {
            if (Is(SyntaxKind.OpenBracketToken) && Peek(1).Kind != SyntaxKind.OpenBracketToken) declarator = ParseArray(declarator);
            else if (Is(SyntaxKind.OpenParenToken)) declarator = ParseParameters(declarator);
            else if (Is(SyntaxKind.OpenBracketToken) || Is(SyntaxKind.IdentifierToken) && IsAttributeWord(Peek())) declarator = new AttributedDeclaratorSyntax(declarator, ParseAttribute());
            else return declarator;
        }
    }

    // Whether a ( starts a declarator in parentheses, not a function's parameters without a name before them (6.7.6.3, 11).
    bool ParenthesisNests(DeclaratorUse use)
    {
        if (use == DeclaratorUse.Named) return true;
        var next = Peek(1);
        if (next.Kind is SyntaxKind.AsteriskToken or SyntaxKind.OpenParenToken or SyntaxKind.OpenBracketToken || IsConvention(next)) return true;
        return use == DeclaratorUse.Parameter && next.Kind == SyntaxKind.IdentifierToken && !IsTypedefName(next);
    }

    ArrayDeclaratorSyntax ParseArray(DeclaratorSyntax declarator)
    {
        var open = Take();
        var qualifiers = new List<SpecifierSyntax>();
        while (IsQualifier(Kind) || Is(SyntaxKind.StaticKeyword)) qualifiers.Add(new KeywordSpecifierSyntax(Take()));
        var asterisk = Is(SyntaxKind.AsteriskToken) && Peek(1).Kind == SyntaxKind.CloseBracketToken ? Take() : null;
        var size = asterisk is not null || Is(SyntaxKind.CloseBracketToken) ? null : ParseAssignment();
        return new ArrayDeclaratorSyntax(declarator, open, new(qualifiers), size, asterisk, Expect(SyntaxKind.CloseBracketToken, "']'"));
    }

    FunctionDeclaratorSyntax ParseParameters(DeclaratorSyntax declarator)
    {
        var open = Take();
        var parameters = new List<object>();
        SyntaxToken? ellipsis = null;
        PushScope();
        if (Is(SyntaxKind.IdentifierToken) && !StartsDeclaration() && Peek(1).Kind is SyntaxKind.CommaToken or SyntaxKind.CloseParenToken)
            while (true)
            {
                var name = Expect(SyntaxKind.IdentifierToken, "a parameter's name");
                Declare(name, false);
                parameters.Add(new IdentifierParameterSyntax(name));
                if (!Is(SyntaxKind.CommaToken)) break;
                parameters.Add(Take());
            }
        else
            while (!Is(SyntaxKind.CloseParenToken) && !Is(SyntaxKind.EndOfFileToken))
            {
                if ((ellipsis = TakeIf(SyntaxKind.DotDotDotToken)) is not null) break;
                var start = Peek();
                var specifiers = ParseSpecifiers(out _, out bool hasType);
                if (!hasType) Error(DiagnosticIds.TypeMissing, "a parameter needs a type", start);
                var outer = parameterScope;
                var parameter = ParseDeclarator(DeclaratorUse.Parameter);
                parameterScope = outer;
                Declare(NameOf(parameter), false);
                parameters.Add(new ParameterSyntax(specifiers, parameter));
                if (!Is(SyntaxKind.CommaToken)) break;
                parameters.Add(Take());
            }
        var names = PopScope();
        parameterScope ??= names;
        return new FunctionDeclaratorSyntax(declarator, open, new(parameters), ellipsis, Expect(SyntaxKind.CloseParenToken, "')'"));
    }

    TypeNameSyntax ParseTypeName()
    {
        var start = Peek();
        var specifiers = ParseSpecifiers(out _, out bool hasType);
        if (!hasType) Error(DiagnosticIds.TypeMissing, "a type expected", start);
        var outer = parameterScope;
        var declarator = ParseDeclarator(DeclaratorUse.Abstract);
        parameterScope = outer;
        return new TypeNameSyntax(specifiers, declarator);
    }

    /// <summary>Whether a type's name starts at a token ahead.</summary>
    bool StartsTypeName(int distance)
    {
        var token = Peek(distance);
        return IsTypeWord(token.Kind) || IsQualifier(token.Kind) || token.Kind == SyntaxKind.AlignasKeyword || IsTypedefName(token);
    }

    StructSpecifierSyntax ParseStruct()
    {
        var keyword = Take();
        var attributes = new List<SpecifierSyntax>();
        while (IsAttributeWord(Peek()) || Is(SyntaxKind.OpenBracketToken) && Peek(1).Kind == SyntaxKind.OpenBracketToken) attributes.Add(ParseAttribute());
        if (Is(SyntaxKind.AlignasKeyword)) attributes.Add(ParseAlignas());
        var name = TakeIf(SyntaxKind.IdentifierToken);
        var open = TakeIf(SyntaxKind.OpenBraceToken);
        if (open is null && name is null) Error(DiagnosticIds.Expected, $"a tag or '{{' expected but {Described(Peek())} found");
        var members = new List<DeclarationSyntax>();
        while (open is not null && !Is(SyntaxKind.CloseBraceToken) && !Is(SyntaxKind.EndOfFileToken))
        {
            int before = taken;
            members.Add(ParseField());
            if (taken == before) Skip();
        }
        return new StructSpecifierSyntax(keyword, new(attributes), name, open, new(members), open is null ? null : Expect(SyntaxKind.CloseBraceToken, "'}'"));
    }

    DeclarationSyntax ParseField()
    {
        if (Is(SyntaxKind.SemicolonToken)) return new EmptyDeclarationSyntax(Take());
        if (Is(SyntaxKind.StaticAssertKeyword)) return ParseStaticAssert();
        var start = Peek();
        var specifiers = ParseSpecifiers(out _, out bool hasType);
        if (!hasType) Error(DiagnosticIds.TypeMissing, "a member needs a type", start);
        var declarators = new List<object>();
        if (!Is(SyntaxKind.SemicolonToken))
            while (true)
            {
                var outer = parameterScope;
                var declarator = Is(SyntaxKind.ColonToken) ? null : ParseDeclarator(DeclaratorUse.Named);
                parameterScope = outer;
                var colon = TakeIf(SyntaxKind.ColonToken);
                declarators.Add(new FieldDeclaratorSyntax(declarator, colon, colon is null ? null : ParseConditional()));
                if (!Is(SyntaxKind.CommaToken)) break;
                declarators.Add(Take());
            }
        return new FieldDeclarationSyntax(specifiers, new(declarators), EndOfStatement("a member"));
    }

    EnumSpecifierSyntax ParseEnum()
    {
        var keyword = Take();
        var name = TakeIf(SyntaxKind.IdentifierToken);
        var open = TakeIf(SyntaxKind.OpenBraceToken);
        if (open is null && name is null) Error(DiagnosticIds.Expected, $"a tag or '{{' expected but {Described(Peek())} found");
        var enumerators = new List<object>();
        while (open is not null && !Is(SyntaxKind.CloseBraceToken))
        {
            var constant = Expect(SyntaxKind.IdentifierToken, "a constant's name");
            if (constant.IsMissing) break;
            var equals = TakeIf(SyntaxKind.EqualsToken);
            enumerators.Add(new EnumeratorSyntax(constant, equals, equals is null ? null : ParseConditional()));
            Declare(constant, false);
            if (!Is(SyntaxKind.CommaToken)) break;
            enumerators.Add(Take());
        }
        return new EnumSpecifierSyntax(keyword, name, open, new(enumerators), open is null ? null : Expect(SyntaxKind.CloseBraceToken, "'}'"));
    }

    AlignasSpecifierSyntax ParseAlignas()
    {
        var keyword = Take();
        var open = Expect(SyntaxKind.OpenParenToken, "'('");
        bool isType = StartsTypeName(0);
        return new AlignasSpecifierSyntax(keyword, open, isType ? ParseTypeName() : null, isType ? null : ParseConditional(), Expect(SyntaxKind.CloseParenToken, "')'"));
    }

    // [[...]], __declspec(...) or __attribute__((...)): its tokens up to the bracket that closes it.
    AttributeSpecifierSyntax ParseAttribute()
    {
        var start = Take();
        bool word = start.Kind == SyntaxKind.IdentifierToken;
        var tokens = new List<SyntaxToken>();
        int depth = word ? 0 : 1;
        while (!Is(SyntaxKind.EndOfFileToken))
        {
            if (Kind is SyntaxKind.OpenParenToken or SyntaxKind.OpenBracketToken) depth++;
            else if (Kind is SyntaxKind.CloseParenToken or SyntaxKind.CloseBracketToken && --depth <= 0) break;
            else if (depth == 0) break;
            tokens.Add(Take());
        }
        return new AttributeSpecifierSyntax(start, new(tokens), Expect(word ? SyntaxKind.CloseParenToken : SyntaxKind.CloseBracketToken, word ? "')'" : "']'"));
    }

    ExpressionSyntax ParseInitializer() => Is(SyntaxKind.OpenBraceToken) ? ParseInitializerList() : ParseAssignment();

    InitializerListSyntax ParseInitializerList()
    {
        var open = Expect(SyntaxKind.OpenBraceToken, "'{'");
        var elements = new List<object>();
        while (!Is(SyntaxKind.CloseBraceToken) && !Is(SyntaxKind.EndOfFileToken))
        {
            var designators = new List<DesignatorSyntax>();
            while (Kind is SyntaxKind.DotToken or SyntaxKind.OpenBracketToken) designators.Add(ParseDesignator());
            var equals = designators.Count == 0 ? null : Expect(SyntaxKind.EqualsToken, "'='");
            elements.Add(new InitializerElementSyntax(new(designators), equals, ParseInitializer()));
            if (!Is(SyntaxKind.CommaToken)) break;
            elements.Add(Take());
        }
        return new InitializerListSyntax(open, new(elements), Expect(SyntaxKind.CloseBraceToken, "'}'"));
    }

    DesignatorSyntax ParseDesignator()
    {
        if (Is(SyntaxKind.DotToken)) return new MemberDesignatorSyntax(Take(), Expect(SyntaxKind.IdentifierToken, "a member's name"));
        return new IndexDesignatorSyntax(Take(), ParseConditional(), Expect(SyntaxKind.CloseBracketToken, "']'"));
    }
}
