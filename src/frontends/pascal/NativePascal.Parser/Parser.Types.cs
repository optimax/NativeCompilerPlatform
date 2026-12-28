// Types (TO-DO-PAS "Aster: The Parser"): every type form of Delphi 13, and the members of classes, records, interfaces and
// helpers. A type that does not start with a keyword is a name (generic arguments always: there is no comparison in a
// type), a code page string type (AnsiString(1252)), or a subrange whose bounds are constant expressions (1..10,
// Low(T)..High(T), TEnum.A..TEnum.C), as DCC reads it: an expression that is no name must be followed by .. (E2029).
using System.Collections.Immutable;
using NativePascal.Aster.Syntax;

namespace NativePascal.Aster;

internal sealed partial class Parser
{
    /// <summary>
    /// What dcc64 37.0 wants after the next declaration's name where it reads one after an error in the type ParseType reads
    /// next ("'='" in a type section, "',' or ':'" among variables and fields; ForceTypeNameEnd); null elsewhere. ParseType
    /// takes it, for that type and a set's element type.
    /// </summary>
    string? typeNameSeparator;

    /// <summary>
    /// Whether the type ParseType reads next is a type's declaration's or a variable's or a field's after its colon, where a
    /// procedural type's directives take any name as an unknown directive (ParseProceduralDirectives); ParseType takes it.
    /// </summary>
    bool directiveNames;

    /// <summary>A type alone (SyntaxTree.ParseType), read as a type's declaration reads it: reference to … a procedural type.</summary>
    public TypeSyntax ParseDeclaredType()
    {
        declaredType = true;
        return ParseType();
    }

    public TypeSyntax ParseType()
    {
        bool classOfAsClass = this.classOfAsClass, declaredType = this.declaredType, directiveNames = this.directiveNames;
        this.classOfAsClass = this.declaredType = false;
        this.directiveNames = false;
        var separator = typeNameSeparator;
        typeNameSeparator = null;
        switch (Current.Kind)
        {
            case SyntaxKind.CaretToken:
            {
                // ^ takes a type's name alone (^reference to procedure is ^reference, "';' expected" at to), string or file.
                var caret = Eat();
                if (At(SyntaxKind.IdentifierToken)) return new PointerTypeSyntax(caret, ParseNamedType());
                if (At(SyntaxKind.StringKeyword) || At(SyntaxKind.FileKeyword)) return new PointerTypeSyntax(caret, ParseType());
                return new PointerTypeSyntax(caret, ParsePointedNameAfterError(declaredType));
            }
            case SyntaxKind.PackedKeyword:
                return ParsePackedType();
            case SyntaxKind.ArrayKeyword:
                return ParseArrayType(null);
            case SyntaxKind.SetKeyword:
                return ParseSetType(null, separator);
            case SyntaxKind.FileKeyword:
            {
                var file = Eat();
                if (!At(SyntaxKind.OfKeyword)) return new FileTypeSyntax(file, null, null);
                var of = Eat();
                return new FileTypeSyntax(file, of, ParseType());
            }
            case SyntaxKind.RecordKeyword:
                return ParseRecordType(null);
            case SyntaxKind.ClassKeyword:
            case SyntaxKind.ObjectKeyword:
                return ParseClassType(null, classOfAsClass);
            case SyntaxKind.InterfaceKeyword:
            case SyntaxKind.DispInterfaceKeyword:
                return ParseInterfaceType();
            case SyntaxKind.ProcedureKeyword:
            case SyntaxKind.FunctionKeyword:
                return ParseProceduralType(null, null, declaredType, directiveNames);
            case SyntaxKind.StringKeyword:
                return ParseStringType();
            case SyntaxKind.ConstKeyword:
                return new ConstTypeSyntax(Eat());
            case SyntaxKind.OpenParenToken:
                return ParseEnumType();
            case SyntaxKind.IdentifierToken:
                // reference to … is a type only as a type's declaration (TR = reference to procedure), as dcc64 37.0 reads it;
                // elsewhere (a variable's, a field's, a constant's, a parameter's or an element's type) reference is a type's
                // name, which no unit declares, and to the token after it (TO-DO-PAS "Native Pascal: A Variable of an Unnamed
                // reference to Type, E2003 as dcc64", its probes).
                if (declaredType && AtWord(SyntaxKind.ReferenceKeyword) && Peek(1).Kind == SyntaxKind.ToKeyword)
                {
                    var reference = Eat();
                    var to = Eat();
                    return ParseProceduralType(reference, to, declared: true, names: directiveNames);
                }
                if (declaredType && AtWord(SyntaxKind.PartialKeyword) && Peek(1).Kind == SyntaxKind.ClassKeyword)
                    return ParseClassType(null, classOfAsClass, Eat());
                return ParseNamedType(separator);
            case SyntaxKind.RealLiteralToken:
            {
                // A real constant starting a type (1.5..2.5): dcc64 37.0's "Type expected but real constant found", the tokens up
                // to the semicolon skipped, as it reads on (TO-DO-PAS "Native Pascal: TypeErrors' Diagnostics as dcc64 37.0
                // Gives Them", its probes).
                var missing = MissingName("Type");
                var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                while (!AtEnd && !IsSynchronizing(Current.Kind)) SkipInto(skipped, _ => []);
                tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
                return missing;
            }
            case SyntaxKind.IntegerLiteralToken:
            case SyntaxKind.StringLiteralToken:
            case SyntaxKind.MinusToken:
            case SyntaxKind.PlusToken:
            case SyntaxKind.NotKeyword:
                return ParseSubrangeType(ParseBinary(Additive));
            default:
                return MissingName("Type");
        }
    }

    /// <summary>
    /// The type after type in a type's declaration (TA = type Integer;), which dcc64 37.0 reads as a type's name alone (TO-DO-PAS
    /// "Native Pascal: A Type Declaration's Last Errors, as dcc64", its probes): a name, qualified or generic, and its code page
    /// (type AnsiString(1252)), string or file, the token after it the declaration's semicolon's place (type Byte..Word;,
    /// type string[5];, type file of Byte;: "';' expected" there, TypeDeclarationSemicolon); a generic type's instance is
    /// E2574 at the token after it, read on as if there were none (type TArray&lt;Integer&gt; Foo;: E2574 alone), but after
    /// a generic type's E2508 (<paramref name="refusedGeneric"/>: TA&lt;T&gt; = type TArray&lt;T&gt;;). Another
    /// token is "Identifier expected", read on as after ^ (ParsePointedNameAfterError: type (aa, bb);, type 1..5;, type record
    /// end;, type procedure;).
    /// </summary>
    TypeSyntax ParseTypeAfterType(bool refusedGeneric)
    {
        var separator = typeNameSeparator;
        typeNameSeparator = null;
        classOfAsClass = declaredType = directiveNames = false;
        if (At(SyntaxKind.StringKeyword)) return new StringTypeSyntax(Eat(), null, null, null);
        if (At(SyntaxKind.FileKeyword)) return new FileTypeSyntax(Eat(), null, null);
        if (!At(SyntaxKind.IdentifierToken)) return ParsePointedNameAfterError(declaredType: true, semicolonStops: true);
        var type = ParseNamedType(separator, nameOnly: true);
        if (!refusedGeneric && type is GenericNameSyntax or QualifiedNameSyntax { Right: GenericNameSyntax })
            ReportAtCurrent(ReportReadingOn(AsterErrors.InstantiatedTypeForTypedType(Current.Source, ErrorSpan(Current))));
        return type;
    }

    /// <summary>
    /// The name after ^ where another token follows it (^class of TObject, ^array of Integer, ^record, ^(A, B)), as dcc64
    /// 37.0 reads on (TO-DO-PAS "Native Pascal: class of as a Typed Constant's Type, ^class of, and an Anonymous Class Body to
    /// the Program's End, as dcc64", its probes): E2029 "Identifier expected" at the token, which is skipped with the tokens
    /// after it up to an identifier, the pointer's type then; a declaration section's or a routine's word, begin, end and the
    /// end of file stop the skip, the name missing, and so does a semicolon but in a type's declaration
    /// (<paramref name="declaredType"/>: PK = ^class; and TA = Integer; on the next line is ^TA, "';' expected" at its =).
    /// There a token other than a semicolon after the name, or after the tokens skipped, is "';' expected", by dcc64's rule
    /// for errors close together (ReportNear), and it is skipped with the tokens after it up to a semicolon, an identifier or
    /// a word that ends declarations (end among them: PK = ^object end; ends a program's declarations at end). After type
    /// (<paramref name="semicolonStops"/>, ParseTypeAfterType) a semicolon stops the skip in a type's declaration too (TA =
    /// type 1..5; then TB = Integer;: TB declared).
    /// </summary>
    IdentifierNameSyntax ParsePointedNameAfterError(bool declaredType, bool semicolonStops = false)
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        bool Stops() => StopsDeclarationSkip(Current.Kind) || (!declaredType || semicolonStops) && At(SyntaxKind.SemicolonToken);
        bool skips = !Stops();
        if (!skips) ReportAtCurrent(Report(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "Identifier", Describe(Current))));
        else
        {
            SkipInto(skipped, "Identifier");
            while (!At(SyntaxKind.IdentifierToken) && !Stops()) SkipInto(skipped, _ => []);
        }
        bool named = At(SyntaxKind.IdentifierToken);
        var name = new IdentifierNameSyntax(named ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.IdentifierToken, skipped));
        if (!declaredType || At(SyntaxKind.SemicolonToken) || !named && !skips) return name;
        var expected = AsterErrors.Expected(Current.Source, ErrorSpan(Current), "';'", Describe(Current));
        if (StopsDeclarationSkip(Current.Kind))
        {
            ReportAtCurrent(ReportNear(expected));
            return name;
        }
        var after = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(after, _ => ReportNear(expected));
        while (!At(SyntaxKind.SemicolonToken) && !At(SyntaxKind.IdentifierToken) && !StopsDeclarationSkip(Current.Kind)) SkipInto(after, _ => []);
        AttachSkipped(after);
        return name;
    }

    static bool IsArithmetic(SyntaxKind kind) => kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.AsteriskToken
        or SyntaxKind.SlashToken or SyntaxKind.DivKeyword or SyntaxKind.ModKeyword or SyntaxKind.ShlKeyword or SyntaxKind.ShrKeyword;

    /// <summary>
    /// A type name, a code page string type, or a subrange whose low bound starts with a name. A typecast starting a subrange,
    /// at whose '(' the binder forces an error (AnsiChar(#65)..AnsiChar(#90)), is the type's name, the rest skipped as dcc64
    /// 37.0 reads it (ForceTypeNameEnd, by <paramref name="separator"/>). After type (<paramref name="nameOnly"/>,
    /// ParseTypeAfterType) no subrange follows the name or its code page, which ends the type.
    /// </summary>
    TypeSyntax ParseNamedType(string? separator = null, bool nameOnly = false)
    {
        var name = ParseName(typeContext: true);
        // A dot the binder forced an error at after a declaration's type's first name (V: Unit1.TMissing; Binder.
        // ForceQualifiedTypeEnd): a variable's, a field's or a type declaration's (by its separator) or a parameter's (by
        // what it expects there); class of's own is ParseClassType's.
        if (At(SyntaxKind.DotToken) && AtForcedError(out var dotExpected) && (separator is not null || dotExpected == "';', ')' or '='"))
        {
            ForceQualifiedTypeEnd(dotExpected, separator);
            return name;
        }
        ExpressionSyntax low = name;
        if (At(SyntaxKind.OpenParenToken))
        {
            if (AtForcedError(out var expected))
            {
                // A typed constant's type ending at its name (ParseOptions.TypeEndsBeforeValue), the parenthesis its value's.
                if (expected != ParseOptions.TypeEndsBeforeValue) ForceTypeNameEnd(expected, separator);
                return name;
            }
            var arguments = ParseArgumentList();
            if ((nameOnly || !At(SyntaxKind.DotDotToken) && !IsArithmetic(Current.Kind)) && arguments.Arguments.Count == 1
                && arguments.Arguments[0].WidthColon is null)
                return new CodePageTypeSyntax(name, arguments.OpenParen, arguments.Arguments[0].Expression, arguments.CloseParen);
            low = new InvocationExpressionSyntax(name, arguments);
        }
        else if (nameOnly || !At(SyntaxKind.DotDotToken) && !IsArithmetic(Current.Kind))
            return name;
        return ParseSubrangeType(ParseBinaryRest(low, Additive));
    }

    SubrangeTypeSyntax ParseSubrangeType(ExpressionSyntax low)
    {
        var dotDot = Expect(SyntaxKind.DotDotToken);
        return new SubrangeTypeSyntax(low, dotDot, ParseBinary(Additive));
    }

    TypeSyntax ParsePackedType()
    {
        var packed = Eat();
        if (AtWord(SyntaxKind.PartialKeyword) && Peek(1).Kind == SyntaxKind.ClassKeyword)
            return ParseClassType(packed, partial: Eat());
        return Current.Kind switch
        {
            SyntaxKind.SetKeyword => ParseSetType(packed),
            SyntaxKind.RecordKeyword => ParseRecordType(packed),
            SyntaxKind.ClassKeyword or SyntaxKind.ObjectKeyword => ParseClassType(packed),
            _ => ParseArrayType(packed),
        };
    }

    /// <summary>
    /// A parameter's type or a routine's result type, where dcc64 37.0 takes string without a length: string[5] there is
    /// string, its [ what follows the type (E2029 "';', ')' or '=' expected but '[' found" after a parameter's, ParseParameterList;
    /// "';' expected but '[' found" after a result's; TO-DO-PAS "Native Pascal: string[N] in a Parameter List").
    /// </summary>
    TypeSyntax ParseTypeWithoutStringLength()
    {
        bool outer = stringWithoutLength;
        stringWithoutLength = true;
        var type = ParseType();
        stringWithoutLength = outer;
        return type;
    }

    /// <summary>
    /// A [ after a routine's or a procedural type's result type (function F: string[5];): dcc64 37.0's E2029 "';' expected but
    /// '[' found", the brackets skipped up to the semicolon after them, which the heading or the declaration then takes.
    /// </summary>
    void SkipAfterResultType()
    {
        int nesting = 0;
        while (At(SyntaxKind.OpenBracketToken) || nesting > 0 && !AtEnd && !At(SyntaxKind.SemicolonToken))
        {
            if (At(SyntaxKind.OpenBracketToken)) nesting++;
            else if (At(SyntaxKind.CloseBracketToken)) nesting--;
            Skip("';'");
        }
    }

    StringTypeSyntax ParseStringType()
    {
        var keyword = Eat();
        if (!At(SyntaxKind.OpenBracketToken) || stringWithoutLength) return new StringTypeSyntax(keyword, null, null, null);
        var open = Eat();
        var length = ParseExpression();
        return new StringTypeSyntax(keyword, open, length, Expect(SyntaxKind.CloseBracketToken));
    }

    /// <summary>
    /// (A, B, C = 5); its closing parenthesis missing is "',' or ')' expected", as dcc64 37.0 reports it. At a token after an
    /// element that is no comma (T = (A, B: Integer)), that error there, and the tokens from it skipped to a name, a comma, a
    /// semicolon or a word that ends declarations, the closing parenthesis among them, the parser no longer recovering: a name
    /// there the next element, as after a comma (Integer an element, so that TF = Integer after it is a subrange, "'..'
    /// expected"), as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: The Declarations dcc64 Reads After E2379 With Another
    /// Directive, a class operator or a class var Section", its probes).
    /// </summary>
    EnumTypeSyntax ParseEnumType()
    {
        var open = Eat();
        bool outerSkipped = enumMemberSkipped;
        enumMemberSkipped = false;
        var items = new List<object> { ParseEnumMember() };
        SyntaxToken? close = null;
        while (true)
        {
            if (At(SyntaxKind.CommaToken))
            {
                items.Add(Eat());
                items.Add(ParseEnumMember());
                continue;
            }
            if (At(SyntaxKind.CloseParenToken) || AtEnd || IsSynchronizing(Current.Kind) || StopsDeclarationSkip(Current.Kind)) break;
            // After an element skipped to a name, by dcc64's rule for errors close together, as the closing parenthesis below.
            var noComma = AsterErrors.Expected(Current.Source, Current.Span, "',' or ')'", Describe(Current));
            var problems = enumMemberSkipped ? ReportNear(noComma) : Report(noComma);
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            if (At(SyntaxKind.IdentifierToken)) ReportAtCurrent(problems);
            else SkipInto(skipped, _ => problems);
            while (!AtEnd && !At(SyntaxKind.IdentifierToken) && !At(SyntaxKind.CommaToken) && !At(SyntaxKind.CloseParenToken)
                && !IsSynchronizing(Current.Kind) && !StopsDeclarationSkip(Current.Kind))
                SkipInto(skipped, _ => []);
            if (!At(SyntaxKind.IdentifierToken) && !At(SyntaxKind.CommaToken))
            {
                close = At(SyntaxKind.CloseParenToken) ? TakeAfterSkipped(skipped)
                    : MissingAfterSkipped(SyntaxKind.CloseParenToken, skipped);
                break;
            }
            recovering = false;
            if (At(SyntaxKind.CommaToken))
            {
                items.Add(TakeAfterSkipped(skipped));
                items.Add(ParseEnumMember());
                continue;
            }
            var at = Current;
            items.Add(new SyntaxToken(SyntaxKind.CommaToken, SyntaxKind.None, "", null, "", at.FullStart, skipped.ToImmutable(), [],
                at.Source, [], isMissing: true, settings: at.Settings));
            items.Add(ParseEnumMember());
        }
        var members = Separated<EnumMemberSyntax>(items);
        // After an element skipped to a name (ParseEnumMember), "',' or ')' expected" by dcc64 37.0's rule for errors close
        // together (ReportNear), past the parser's recovery.
        close ??= At(SyntaxKind.CloseParenToken) ? Eat()
            : enumMemberSkipped ? MissingToken(SyntaxKind.CloseParenToken, ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "',' or ')'", Describe(Current))))
            : Missing(SyntaxKind.CloseParenToken, "',' or ')'");
        enumMemberSkipped = outerSkipped;
        return new EnumTypeSyntax(open, members, close);
    }

    /// <summary>Whether an element of the enumeration being read was skipped to a name (ParseEnumMember, ParseEnumType).</summary>
    bool enumMemberSkipped;

    /// <summary>
    /// An enumeration's element: Name [= Value]. At a token that is no name (T = (5) deprecated;), "Identifier expected" there,
    /// and the tokens from it skipped to a name, a comma, a semicolon or a word that ends declarations, the closing parenthesis
    /// among them: a name there the element, as dcc64 37.0 reads on (deprecated an element, then "',' or ')' expected but ';'
    /// found"; E2004 where an earlier enumeration has it; TO-DO-PAS "Native Pascal: The Parser Reading On After (X).Y, a
    /// Deprecated Enumeration and a Qualified Undeclared Type, as dcc64", its probes).
    /// </summary>
    EnumMemberSyntax ParseEnumMember()
    {
        var attributes = ParseAttributeLists();
        if (!At(SyntaxKind.IdentifierToken) && !AtEnd && !At(SyntaxKind.CloseParenToken) && !At(SyntaxKind.CommaToken) && !IsSynchronizing(Current.Kind))
        {
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, "Identifier");
            while (!AtEnd && !At(SyntaxKind.IdentifierToken) && !At(SyntaxKind.CommaToken) && !IsSynchronizing(Current.Kind))
                SkipInto(skipped, _ => []);
            enumMemberSkipped = true;
            var found = At(SyntaxKind.IdentifierToken) ? TakeAfterSkipped(skipped) : MissingAfterSkipped(SyntaxKind.IdentifierToken, skipped);
            plainName = found;
            if (found.IsMissing || !At(SyntaxKind.EqualsToken)) return new EnumMemberSyntax(attributes, found, null, null);
            var equalsAfterSkip = Eat();
            return new EnumMemberSyntax(attributes, found, equalsAfterSkip, ParseExpression());
        }
        var identifier = plainName = ExpectIdentifier();
        if (!At(SyntaxKind.EqualsToken)) return new EnumMemberSyntax(attributes, identifier, null, null);
        var equals = Eat();
        return new EnumMemberSyntax(attributes, identifier, equals, ParseExpression());
    }

    SetTypeSyntax ParseSetType(SyntaxToken? packed, string? separator = null)
    {
        var set = Eat();
        var of = Expect(SyntaxKind.OfKeyword);
        typeNameSeparator = separator;
        return new SetTypeSyntax(packed, set, of, ParseType());
    }

    ArrayTypeSyntax ParseArrayType(SyntaxToken? packed)
    {
        var array = Expect(SyntaxKind.ArrayKeyword);
        SyntaxToken? open = null, close = null;
        var indexes = SeparatedSyntaxList<TypeSyntax>.Empty();
        if (At(SyntaxKind.OpenBracketToken))
        {
            open = Eat();
            indexes = ParseCommaList(ParseType);
            close = Expect(SyntaxKind.CloseBracketToken);
        }
        var of = Expect(SyntaxKind.OfKeyword);
        // array of class of TObject: a class of no name (classOfAsClass), as dcc64 37.0 reads it, in a type declaration too.
        classOfAsClass = true;
        return new ArrayTypeSyntax(packed, array, open, indexes, close, of, ParseType());
    }

    /// <summary>
    /// procedure(…) of object, function(…): T, reference to …, with their directives (ParseProceduralDirectives): those before
    /// of object (procedure(X: Integer) cdecl of object) its Conventions, as dcc64 37.0 takes them, the type's convention the
    /// last of them and of those after it (TO-DO-PAS "Native Pascal: A Calling Convention Before of object in a Procedural
    /// Type, as dcc64"). of object is not a reference type's, nor one's after a convention after a semicolon (procedure; cdecl
    /// of object), where dcc64 ends the declaration at of, in a type's declaration (<paramref name="declared"/>; EndAtOf;
    /// TO-DO-PAS "Native Pascal: A Procedural Type's Directives After Its Parameters, as dcc64"). of without object after it
    /// where of object is taken is dcc64's "'OBJECT' expected", by its rule for errors close together, the reading going on
    /// (ReportReadingOn): a name or a semicolon there is skipped in object's place (procedure of TObject stdcall, the
    /// convention taken; procedure of; then TC = Byte; on the next line, TC an unknown directive), another token left to
    /// what reads it next (procedure of 5;, the type's declaration's semicolon, TypeDeclarationSemicolon; TO-DO-PAS "Native
    /// Pascal: A Procedural Type's Other Directives, as dcc64", its probes). Where <paramref name="names"/>, a name among the
    /// directives is an unknown directive (ParseProceduralDirectives).
    /// </summary>
    ProceduralTypeSyntax ParseProceduralType(SyntaxToken? reference, SyntaxToken? to, bool declared = false, bool names = false)
    {
        var keyword = At(SyntaxKind.ProcedureKeyword) || At(SyntaxKind.FunctionKeyword)
            ? Eat()
            : Missing(SyntaxKind.ProcedureKeyword, "'PROCEDURE' or 'FUNCTION'");
        var parameters = At(SyntaxKind.OpenParenToken) ? ParseParameterList() : null;
        SyntaxToken? colon = null;
        TypeSyntax? returnType = null;
        if (keyword.Kind == SyntaxKind.FunctionKeyword || At(SyntaxKind.ColonToken))
        {
            // A function's name where its colon is, in the type dcc64 37.0 reads after a field's names (reportNear,
            // ParseVarDeclaration): E2023, the name then its result type (TO-DO-PAS "Native Pascal: Type Expected After a
            // Directive dcc64 Reads as a Field's Name, and a Message Method's Constants Read On", its probes).
            // A name a parenthesis follows there (function GetP(S: ShortString): Integer; among a type's fields) is the result
            // type alone, the parenthesis then where the fields' semicolon is wanted (ParseVarDeclaration), as dcc64 reads it
            // (TO-DO-PAS "Native Pascal: What dcc64 Reads After a Broken Property Index List", its probes).
            bool named = reportNear && keyword.Kind == SyntaxKind.FunctionKeyword && At(SyntaxKind.IdentifierToken);
            colon = named
                ? Missing(SyntaxKind.ColonToken, AsterErrors.FunctionNeedsResultType(Current.Source, Current.Span))
                : Expect(SyntaxKind.ColonToken);
            returnType = named && Peek(1).Kind == SyntaxKind.OpenParenToken ? new IdentifierNameSyntax(Eat()) : ParseParameterType(null);
            SkipAfterResultType();
        }
        // The directives before of object, then of object and those after it; else the directives alone.
        bool semicolonTaken = false;
        var before = ParseProceduralDirectives(reference is not null, ref semicolonTaken, names);
        var conventions = SyntaxList<RoutineDirectiveSyntax>.Empty();
        var directives = before;
        SyntaxToken? of = null, obj = null;
        if (reference is null && !semicolonTaken && At(SyntaxKind.OfKeyword))
        {
            conventions = before;
            of = Eat();
            if (At(SyntaxKind.ObjectKeyword)) obj = Eat();
            else
            {
                var wanted = ReportReadingOn(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "'OBJECT'", Describe(Current)));
                if (At(SyntaxKind.IdentifierToken) || At(SyntaxKind.SemicolonToken))
                {
                    var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                    SkipInto(skipped, _ => wanted);
                    obj = MissingAfterSkipped(SyntaxKind.ObjectKeyword, skipped);
                }
                else obj = MissingToken(SyntaxKind.ObjectKeyword, wanted);
            }
            directives = ParseProceduralDirectives(false, ref semicolonTaken, names);
        }
        else if (declared && (reference is not null || semicolonTaken) && At(SyntaxKind.OfKeyword))
            EndAtOf();
        return new ProceduralTypeSyntax(reference, to, keyword, parameters, colon, returnType, conventions, of, obj, directives);
    }

    static bool IsCallingConvention(SyntaxToken token) => token.Kind == SyntaxKind.IdentifierToken && token.ContextualKind is
        SyntaxKind.CdeclKeyword or SyntaxKind.StdCallKeyword or SyntaxKind.RegisterKeyword or SyntaxKind.PascalKeyword
        or SyntaxKind.SafeCallKeyword or SyntaxKind.WinApiKeyword or SyntaxKind.VarArgsKeyword;

    /// <summary>
    /// Whether a directive after a procedural type is one dcc64 37.0 refuses there as a compiler directive it does not know
    /// (E1030, ParseProceduralDirectives): a hint (deprecated, platform, experimental, library) and inline, local, unsafe and
    /// noreturn, as after a routine's heading (RefusedAfterHeading).
    /// </summary>
    static bool IsRefusedProceduralDirective(SyntaxToken token) => IsHint(token) || token.Is(SyntaxKind.InlineKeyword) || token.Is(SyntaxKind.LocalKeyword)
        || token.Is(SyntaxKind.UnsafeKeyword) || token.Is(SyntaxKind.NoReturnKeyword);

    /// <summary>
    /// A procedural type's directives, before of object or after it (ParseProceduralType), as dcc64 37.0 reads them (TO-DO-PAS
    /// "Native Pascal: A Procedural Type's Directives After Its Parameters", its probes): calling conventions (procedure stdcall
    /// cdecl), and one after a semicolon (procedure; stdcall, procedure stdcall; cdecl, procedure of object; stdcall), whose
    /// semicolon before is the directive's, the one after the declaration's, once in the type (<paramref name="semicolonTaken"/>:
    /// procedure; cdecl; stdcall; ends at the second semicolon, stdcall the next declaration's name, as varargs after a
    /// semicolon, and one after a semicolon in a <paramref name="reference"/> type), not where a name after it is followed by
    /// =, &lt;, : or a comma (a declaration named Register). A hint and the other directives dcc64 refuses there
    /// (IsRefusedProceduralDirective) are its E1030 'DEPRECATED' at the directive, by its rule for errors close together, the
    /// directive skipped (a deprecated's message with it) and the directives read on (procedure deprecated stdcall, procedure
    /// deprecated of object); but library first, before any other directive, ends them, a hint of the declaration's then
    /// (procedure library, procedure of object library; ParseHints). far, near, export, assembler and overload are taken
    /// wherever a convention is, and far and near after a semicolon too, whatever follows them (procedure; far = Byte: "';'
    /// expected" at =), as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: A Procedural Type's Other Directives, as dcc64",
    /// its probes). Where <paramref name="names"/> (a type's declaration's type, a variable's or a field's after its colon),
    /// any other name there, on the next line too, is dcc64's E2070 "Unknown directive" naming it as written, a routine's
    /// directive (virtual, message, forward) as any, by its rule for errors close together, the name skipped and the
    /// directives read on (procedure virtual stdcall; procedure, then TD = Byte; on the next line: E2070 'TD'); external is
    /// dcc64's fatal E2226 after it, even where that rule leaves the E2070 out, which ends the compilation there. The errors
    /// here leave the parser reading on (ReportReadingOn).
    /// </summary>
    SyntaxList<RoutineDirectiveSyntax> ParseProceduralDirectives(bool reference, ref bool semicolonTaken, bool names = false)
    {
        List<RoutineDirectiveSyntax>? directives = null;
        for (bool started = false; ; started = true)
        {
            if (IsCallingConvention(Current) || IsTakenProceduralDirective(Current))
                (directives ??= []).Add(new RoutineDirectiveSyntax(null, Eat(), null, SyntaxList<DirectiveSpecifierSyntax>.Empty(), null, null, null));
            else if (!reference && !semicolonTaken && At(SyntaxKind.SemicolonToken) && (Peek(1).Is(SyntaxKind.FarKeyword) || Peek(1).Is(SyntaxKind.NearKeyword)
                || IsCallingConvention(Peek(1)) && !Peek(1).Is(SyntaxKind.VarArgsKeyword)
                && Peek(2).Kind is not (SyntaxKind.EqualsToken or SyntaxKind.LessThanToken or SyntaxKind.ColonToken or SyntaxKind.CommaToken)))
            {
                var semicolon = Eat();
                semicolonTaken = true;
                (directives ??= []).Add(new RoutineDirectiveSyntax(semicolon, Eat(), null, SyntaxList<DirectiveSpecifierSyntax>.Empty(), null, null, null));
            }
            else if (IsRefusedProceduralDirective(Current) && (started || Current.Kind != SyntaxKind.LibraryKeyword))
            {
                var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                var refused = Current;
                SkipInto(skipped, token => ReportReadingOn(AsterErrors.InvalidDirective(token.Source, token.Span, token.Text.ToUpperInvariant())));
                if (refused.Is(SyntaxKind.DeprecatedKeyword) && At(SyntaxKind.StringLiteralToken))
                {
                    // dcc64 37.0 counts its errors close together after a reported E1030 from the message on (procedure
                    // deprecated 'x' 'y';: "';' expected" at 'y' left out 15 columns after the E1030, 4 after the message).
                    if (lastReported is { } last && last.Source == refused.Source && last.Span.Start == refused.Span.Start)
                        lastReported = AsterErrors.InvalidDirective(Current.Source, Current.Span, "DEPRECATED");
                    SkipInto(skipped, _ => []);
                }
                tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
            }
            else if (names && At(SyntaxKind.IdentifierToken))
            {
                var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                SkipInto(skipped, token =>
                {
                    var unknown = ReportReadingOn(AsterErrors.UnknownDirective(token.Source, token.Span, token.Text));
                    return token.Is(SyntaxKind.ExternalKeyword) ? unknown.Add(AsterErrors.CompilationTerminated(token.Source, token.Span)) : unknown;
                });
                tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
            }
            else
                return directives is null ? SyntaxList<RoutineDirectiveSyntax>.Empty() : List(directives);
        }
    }

    /// <summary>Whether a directive after a procedural type is one dcc64 37.0 takes there as it takes a calling convention, without a meaning in Win64: far, near, export, assembler, overload (ParseProceduralDirectives).</summary>
    static bool IsTakenProceduralDirective(SyntaxToken token) => token.Kind == SyntaxKind.IdentifierToken && token.ContextualKind is
        SyntaxKind.FarKeyword or SyntaxKind.NearKeyword or SyntaxKind.ExportKeyword or SyntaxKind.AssemblerKeyword or SyntaxKind.OverloadKeyword;

    /// <summary>
    /// of after a procedural type that takes none there, in a type's declaration: a reference type's (reference to procedure
    /// of object), or one's after a convention after a semicolon (procedure; cdecl of object), where dcc64 37.0 ends the
    /// declaration (TO-DO-PAS "Native Pascal: A Procedural Type's Directives After Its Parameters, as dcc64", its probes):
    /// E2029 "';' expected but 'OF' found" there unless the parser is recovering, of and the tokens after it skipped up to the
    /// declaration's end (EndDeclarationAfter: of object deprecated;, deprecated the next declaration's name, its = wanted at
    /// the semicolon, "'=' expected but ';' found", left out after of TObject;; of object, then TC = Byte; on the next line:
    /// TC declared). The declaration ends there, its semicolon missing without a diagnostic where a name is there
    /// (ParseTypeDeclaration).
    /// </summary>
    void EndAtOf()
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, "';'");
        EndDeclarationAfter(skipped);
    }

    /// <summary>
    /// The end of a type's declaration after an error that ends it (EndAtOf, TypeDeclarationSemicolon), as dcc64 37.0 reads on:
    /// the tokens up to a name, a semicolon or a word that ends declarations skipped after those of <paramref name="skipped"/>,
    /// which go before the token the parser is then at; a name there is the next declaration's (afterStrayName), whatever
    /// follows it, its = wanted after it by dcc64's rule for errors close together and its type read (ParseTypeDeclaration;
    /// TO-DO-PAS "Native Pascal: A Type Declaration's Stray Tokens and a Procedural Type's Last Directives, as dcc64", its
    /// probes: TA = Integer 5 Byte;, TA = reference to procedure of Byte;, then B: Byte; B := 'x'; silent, Byte a type of no
    /// kind then).
    /// </summary>
    void EndDeclarationAfter(ImmutableArray<SyntaxTrivia>.Builder skipped)
    {
        while (!At(SyntaxKind.IdentifierToken) && !At(SyntaxKind.SemicolonToken) && !StopsDeclarationSkip(Current.Kind)) SkipInto(skipped, _ => []);
        if (At(SyntaxKind.IdentifierToken)) afterStrayName = true;
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
    }

    static bool IsHint(SyntaxToken token) => token.Kind == SyntaxKind.LibraryKeyword || token.Is(SyntaxKind.PlatformKeyword)
        || token.Is(SyntaxKind.DeprecatedKeyword) || token.Is(SyntaxKind.ExperimentalKeyword);

    /// <summary>
    /// A class or an old-style object, a class reference type (class of T), or a class helper. A class reference's class whose
    /// name has a dot at which an error is forced (class of TOuter.TInner, whose qualifier is no unit) ends there, the
    /// declaration ending as dcc64 37.0 ends it (ForceDeclarationEnd), and so does one a hint follows (class of TObject
    /// deprecated: "';' expected but identifier 'deprecated' found", the hint the next declaration's name). Where dcc64 takes
    /// no class reference (<paramref name="classOfAsClass"/>: a variable's type, a field's, a typed constant's, an array's
    /// element), class of is a class of no name, its of skipped, the name after it its first field's, as dcc64 37.0 reads it
    /// (var CK: class of TObject; I: Integer: E2058 at class, its colon missing, "',' or ':' expected but ';' found", I a
    /// field; TO-DO-PAS "Native Pascal: E2058 for a Class Reference as a Variable's Type").
    /// </summary>
    TypeSyntax ParseClassType(SyntaxToken? packed, bool classOfAsClass = false, SyntaxToken? partial = null)
    {
        var keyword = Eat();
        bool isClass = keyword.Kind == SyntaxKind.ClassKeyword;
        if (isClass && packed is null && partial is null)
        {
            if (At(SyntaxKind.OfKeyword) && classOfAsClass)
            {
                var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                SkipInto(skipped, _ => []);
                tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
            }
            else if (At(SyntaxKind.OfKeyword))
            {
                var of = Eat();
                var referenced = ParseType();
                if (At(SyntaxKind.DotToken) && AtForcedError(out var expected)) ForceDeclarationEnd(expected);
                else if (At(SyntaxKind.IdentifierToken) && IsHint(Current) && Peek(1).Kind is not (SyntaxKind.EqualsToken or SyntaxKind.LessThanToken))
                    ForceDeclarationEnd("';'", atName: true);
                return new ClassOfTypeSyntax(keyword, of, referenced);
            }
            if (AtWord(SyntaxKind.HelperKeyword) && Peek(1).Kind is SyntaxKind.ForKeyword or SyntaxKind.OpenParenToken)
                return ParseHelperType(keyword);
        }
        // abstract and sealed after class, and after object, as dcc64 37.0 takes them, as many as are written (class abstract
        // sealed, whose E2383 and E2540 are the binder's; TO-DO-PAS "Native Pascal: object abstract and object sealed",
        // "Native Pascal: abstract sealed After class and object").
        var modifiers = new List<SyntaxToken>();
        while ((AtWord(SyntaxKind.AbstractKeyword) || AtWord(SyntaxKind.SealedKeyword)) && Peek(1).Kind is not (SyntaxKind.ColonToken or SyntaxKind.CommaToken))
            modifiers.Add(Eat());
        var modifierList = new SyntaxTokenList(modifiers);
        var heritage = At(SyntaxKind.OpenParenToken) ? ParseHeritage() : null;
        // A forward declaration (class;) or a short one (class(Exception);), which may have hints (… deprecated;).
        if (At(SyntaxKind.SemicolonToken) || IsHint(Current) && Peek(1).Kind is SyntaxKind.SemicolonToken or SyntaxKind.StringLiteralToken)
            return new ClassTypeSyntax(packed, partial, keyword, modifierList, heritage, SyntaxList<DeclarationSyntax>.Empty(), null);
        depth++;
        var (outerMembers, outerRefused) = (objectMembers, classOperatorRefused);
        (objectMembers, classOperatorRefused) = (!isClass, true);
        var members = ParseMembers(record: false);
        (objectMembers, classOperatorRefused) = (outerMembers, outerRefused);
        depth--;
        return new ClassTypeSyntax(packed, partial, keyword, modifierList, heritage, members, Expect(SyntaxKind.EndKeyword));
    }

    HeritageSyntax ParseHeritage()
    {
        var open = Eat();
        var types = ParseCommaList(ParseType);
        return new HeritageSyntax(open, types, Expect(SyntaxKind.CloseParenToken));
    }

    HelperTypeSyntax ParseHelperType(SyntaxToken keyword)
    {
        var helper = Eat();
        var heritage = At(SyntaxKind.OpenParenToken) ? ParseHeritage() : null;
        var forKeyword = Expect(SyntaxKind.ForKeyword);
        var extended = ParseType();
        depth++;
        var (outerMembers, outerRefused) = (objectMembers, classOperatorRefused);
        (objectMembers, classOperatorRefused) = (false, keyword.Kind == SyntaxKind.ClassKeyword);
        var members = ParseMembers(record: false, helper: true);
        (objectMembers, classOperatorRefused) = (outerMembers, outerRefused);
        depth--;
        return new HelperTypeSyntax(keyword, helper, heritage, forKeyword, extended, members, Expect(SyntaxKind.EndKeyword));
    }

    TypeSyntax ParseRecordType(SyntaxToken? packed)
    {
        var keyword = Eat();
        if (packed is null && AtWord(SyntaxKind.HelperKeyword) && Peek(1).Kind is SyntaxKind.ForKeyword or SyntaxKind.OpenParenToken)
            return ParseHelperType(keyword);
        depth++;
        var (outerMembers, outerRefused) = (objectMembers, classOperatorRefused);
        (objectMembers, classOperatorRefused) = (false, false);
        var members = ParseMembers(record: true);
        var variantPart = At(SyntaxKind.CaseKeyword) ? ParseVariantPart() : null;
        (objectMembers, classOperatorRefused) = (outerMembers, outerRefused);
        depth--;
        if (variantPart is not null && variantPartCut && At(SyntaxKind.CloseParenToken))
            return new RecordTypeSyntax(packed, keyword, members, variantPart, EndAfterVariantCut(), null);
        var end = Expect(SyntaxKind.EndKeyword);
        // Delphi 13's alignment of a record: end align 16; or end align(16);
        var alignment = AtWord(SyntaxKind.AlignKeyword) ? new RecordAlignmentSyntax(Eat(), ParseExpression()) : null;
        return new RecordTypeSyntax(packed, keyword, members, variantPart, end, alignment);
    }

    /// <summary>
    /// A record's end where its variant part ended at a closing parenthesis after a variant whose fields a field's type ended
    /// at a parenthesis (variantPartCut: 0: (F: Integer (5)); a parenthesis more), as dcc64 37.0 reads it (TO-DO-PAS "Native
    /// Pascal: What Is Left of an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes): "'END'
    /// expected" there by its rule for errors close together, that parenthesis and the tokens after it skipped up to a name,
    /// end, begin, a section's or a routine's word or the end of file, the end missing after them; a type's declaration
    /// reads on from there (recordEndCutAt, ParseTypeDeclaration).
    /// </summary>
    SyntaxToken EndAfterVariantCut()
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, token => ReportNear(AsterErrors.Expected(token.Source, token.Span, "'END'", Describe(token))));
        while (!AtEnd && !At(SyntaxKind.IdentifierToken) && !At(SyntaxKind.EndKeyword) && !At(SyntaxKind.BeginKeyword)
            && !(IsSynchronizing(Current.Kind) && !At(SyntaxKind.SemicolonToken)))
            SkipInto(skipped, _ => []);
        recordEndCutAt = index;
        return MissingAfterSkipped(SyntaxKind.EndKeyword, skipped);
    }

    /// <summary>Whether the variant part just read had a variant whose fields a field's type ended at a parenthesis (ParseVariantPart, ParseRecordType).</summary>
    bool variantPartCut;

    /// <summary>The index of the token at which a record's end was missing after its variant part's cut (EndAfterVariantCut), its type's declaration's tail read as dcc64 37.0 reads it (ParseTypeDeclaration); -1 where none is.</summary>
    int recordEndCutAt = -1;

    /// <summary>case [Tag:] T of 0: (…); 1, 2: (…); at the end of a record or of a variant.</summary>
    VariantPartSyntax ParseVariantPart()
    {
        var caseKeyword = Eat();
        SyntaxToken? tagName = null, colon = null;
        if (At(SyntaxKind.IdentifierToken) && Peek(1).Kind == SyntaxKind.ColonToken)
        {
            tagName = Eat();
            colon = Eat();
        }
        var tagType = ParseType();
        var of = Expect(SyntaxKind.OfKeyword);
        var variants = new List<VariantSyntax>();
        // After a variant's fields a field's type ended at a parenthesis (variantFieldsCut, ParseVarDeclaration), the variants
        // after it reported by dcc64 37.0's rule for errors close together (0: (F: Integer (5); G: Integer); on one line, "','
        // or ':' expected" at the last parenthesis more than 10 columns after the "';' expected", "'(' expected" at Integer
        // between them left out).
        var (outerNear, outerCut) = (reportNear, variantFieldsCut);
        variantFieldsCut = false;
        bool cut = false;
        while (!At(SyntaxKind.EndKeyword) && !At(SyntaxKind.CloseParenToken) && !AtEnd)
        {
            if (!StartsExpression())
            {
                Skip("'END'");
                continue;
            }
            variants.Add(ParseVariant());
            if (variantFieldsCut) reportNear = cut = true;
        }
        (reportNear, variantFieldsCut) = (outerNear, outerCut);
        variantPartCut = cut;
        return new VariantPartSyntax(caseKeyword, tagName, colon, tagType, of, List(variants));
    }

    /// <summary>Whether a variant's field's type ended at a parenthesis, the tokens up to the closing parenthesis skipped (ParseVarDeclaration, ParseVariantPart).</summary>
    bool variantFieldsCut;

    VariantSyntax ParseVariant()
    {
        var labels = ParseCommaList(ParseRangeOrExpression);
        var colon = Expect(SyntaxKind.ColonToken);
        var open = Expect(SyntaxKind.OpenParenToken);
        var fields = new List<VarDeclarationSyntax>();
        while (At(SyntaxKind.IdentifierToken) || At(SyntaxKind.OpenBracketToken))
            fields.Add(ParseVarDeclaration(ParseAttributeLists(), field: true, variant: true));
        var variantPart = At(SyntaxKind.CaseKeyword) ? ParseVariantPart() : null;
        var close = Expect(SyntaxKind.CloseParenToken);
        return new VariantSyntax(labels, colon, open, List(fields), variantPart, close, EatIf(SyntaxKind.SemicolonToken));
    }

    /// <summary>
    /// An interface or dispinterface with its heritage, GUID and members, or a forward one (interface;). One with its heritage
    /// that a semicolon follows (IA = interface(IInterface);) is no forward one: "'END' expected" at the semicolon, its end
    /// missing, the semicolon the declaration's, an interface of no members as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal:
    /// A Forward Class Left Incomplete, Named in a Later Section, as dcc64", its probes).
    /// </summary>
    InterfaceTypeSyntax ParseInterfaceType()
    {
        var keyword = Eat();
        var heritage = At(SyntaxKind.OpenParenToken) ? ParseHeritage() : null;
        if (At(SyntaxKind.SemicolonToken))
            return new InterfaceTypeSyntax(keyword, heritage, null, SyntaxList<DeclarationSyntax>.Empty(),
                heritage is null ? null : Missing(SyntaxKind.EndKeyword, "'END'"));
        // ['{GUID}'] or [SConstant]; an attribute list on the first member has an attribute in it ([Attr(1)], [A, B]).
        GuidSyntax? guid = null;
        if (At(SyntaxKind.OpenBracketToken) && (Peek(1).Kind == SyntaxKind.StringLiteralToken
            || Peek(1).Kind == SyntaxKind.IdentifierToken && Peek(2).Kind == SyntaxKind.CloseBracketToken))
        {
            var open = Eat();
            var value = ParseExpression();
            guid = new GuidSyntax(open, value, Expect(SyntaxKind.CloseBracketToken));
        }
        depth++;
        var (outerMembers, outerRefused) = (objectMembers, classOperatorRefused);
        (objectMembers, classOperatorRefused) = (false, false);
        interfaceClassEnd = null;
        var members = ParseMembers(record: false, interfaceKind: keyword.Kind);
        var classEnd = interfaceClassEnd;
        interfaceClassEnd = null;
        (objectMembers, classOperatorRefused) = (outerMembers, outerRefused);
        depth--;
        // Ended by a class member (TakeInterfaceClass), an interface not completely defined, which the binder takes as one
        // declared forward (E2086 on the line where it ends): at its semicolon of no end, the tokens from class before that
        // semicolon; at a word, its end missing after them without a diagnostic, "';' expected" there by dcc64 37.0's rule
        // for errors close together, the declaration's semicolon missing so.
        if (classEnd is { } skipped)
        {
            if (skipped.Count == 0) return new InterfaceTypeSyntax(keyword, heritage, guid, members, null);
            var end = MissingAfterSkipped(SyntaxKind.EndKeyword, skipped);
            ReportAtCurrent(ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "';'", Describe(Current))));
            return new InterfaceTypeSyntax(keyword, heritage, guid, members, end);
        }
        return new InterfaceTypeSyntax(keyword, heritage, guid, members, Expect(SyntaxKind.EndKeyword));
    }

    /// <summary>
    /// class among an interface's or a dispinterface's members, which dcc64 37.0 does not read there (TO-DO-PAS "Native
    /// Pascal: An Interface's Class Members Refused, as dcc64", its probes): "'END' expected but 'CLASS' found" by its rule
    /// for errors close together, then class and the tokens after it skipped without a diagnostic up to procedure, function
    /// or property, which read on as the interface's member (class procedure B; a method, class property a property; false),
    /// or up to a semicolon or a word that starts a declaration section or a routine or begin, where the interface ends, not
    /// completely defined (interfaceClassEnd: at the semicolon of class operator Add(...): T;, class X;, class end;, the
    /// skipped tokens before it, an empty list; at class var, class const, class constructor, its end missing, the skipped
    /// tokens before that; ParseInterfaceType); after either end the section is the program's, the next end the next block's
    /// (interfaceEndPending; ParseMembers).
    /// </summary>
    bool TakeInterfaceClass()
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, token => ReportNear(AsterErrors.Expected(token.Source, token.Span, "'END'", Describe(token))));
        while (!AtEnd && Current.Kind is not (SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword or SyntaxKind.PropertyKeyword
            or SyntaxKind.BeginKeyword) && !IsSynchronizing(Current.Kind))
            SkipInto(skipped, _ => []);
        if (Current.Kind is SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword or SyntaxKind.PropertyKeyword)
        {
            AttachSkipped(skipped);
            recovering = false;
            return false;
        }
        if (At(SyntaxKind.SemicolonToken)) AttachSkipped(skipped);
        interfaceClassEnd = skipped;
        interfaceEndPending = true;
        return true;
    }

    // ----- Members -----

    static bool IsVisibility(SyntaxToken token) => token.Kind == SyntaxKind.IdentifierToken && token.ContextualKind is
        SyntaxKind.PrivateKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.PublicKeyword or SyntaxKind.PublishedKeyword
        or SyntaxKind.AutomatedKeyword;

    /// <summary>
    /// A class's, record's, interface's or helper's members, up to its end (or a record's variant part). A helper's end where
    /// a var section starts (not a class var one): "'END' expected but 'VAR' found", the type ending there, as dcc64 37.0 reads
    /// it (TO-DO-PAS "Native Pascal: E2599 for a Field in a Helper Type"), as an interface's, there and at library after a
    /// method's directive (TO-DO-PAS "Native Pascal: Interface Method Directives Ranked, H2219 and E2228, as dcc64", its
    /// probes), and any type's at threadvar. An interface's
    /// or a dispinterface's methods read their directives as dcc64 reads them there (<paramref name="interfaceKind"/>, its
    /// keyword's kind; ParseInterfaceMethodDirectives). A class's, a record's or an object type's members read a name followed
    /// by = as a field's, its colon missing, the type after the = read as its type, as dcc64 37.0 reads it (const CK: class of
    /// TObject = nil;, "',' or ':' expected" at its =; TO-DO-PAS "Native Pascal: class of as a Typed Constant's Type, ^class
    /// of, and an Anonymous Class Body to the Program's End, as dcc64", its probes; TS = record after a record whose end is
    /// missing or another type took, TO-DO-PAS "Native Pascal: The Declarations dcc64 Reads After E2379 With Another
    /// Directive, a class operator or a class var Section", its probes); an interface's members end there, a helper's read
    /// the name as a helper's field's, its = "'END' expected" (ParseVarNames; TO-DO-PAS "Native Pascal: A Record Helper's
    /// Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes).
    /// </summary>
    SyntaxList<DeclarationSyntax> ParseMembers(bool record, bool helper = false, SyntaxKind interfaceKind = SyntaxKind.None)
    {
        // A forced property end's leaving the rule for errors close together to the binder lasts to the type's end, and so does
        // a property's end after its index list read on, for the fields' names (namesAfterProperty).
        bool outerFlood = floodByBinder, outerHelper = helperMembers, outerNames = namesAfterProperty, outerParentheses = fieldsInParentheses;
        namesAfterProperty = fieldsInParentheses = false;
        var outerInterface = interfaceMembers;
        interfaceMembers = interfaceKind;
        helperMembers = helper;
        var members = new List<DeclarationSyntax>();
        while (!At(SyntaxKind.EndKeyword) && !AtEnd && !(record && At(SyntaxKind.CaseKeyword)))
        {
            // library after an interface's method's directive, and inline after its heading, end the interface, its end
            // missing; dcc64 37.0 takes the next end for the block of the routine or the program read after it, without its
            // begin (interfaceEndPending; TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as dcc64", its probes).
            if (interfaceKind != SyntaxKind.None && (At(SyntaxKind.LibraryKeyword) || At(SyntaxKind.InlineKeyword)))
            {
                interfaceEndPending = true;
                break;
            }
            // A class member of an interface: refused, read on as dcc64 37.0 reads on (TakeInterfaceClass).
            if (interfaceKind != SyntaxKind.None && At(SyntaxKind.ClassKeyword))
            {
                if (TakeInterfaceClass()) break;
                continue;
            }
            // var, const or type right after a helper's field: "';' expected", the helper's end missing, the section the
            // program's, as after class there (TakeClassAfterHelperField), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A
            // Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes: after
            // X: Integer;, X; and TBar = Integer;, and the end after the section the program block's, "'.' expected" at its
            // semicolon).
            if (helper && members.Count > 0 && members[^1] is VarDeclarationSyntax
                && Current.Kind is SyntaxKind.VarKeyword or SyntaxKind.ConstKeyword or SyntaxKind.TypeKeyword)
            {
                ReportAtCurrent(Report(AsterErrors.Expected(Current.Source, Current.Span, "';'", Describe(Current))));
                interfaceEndPending = true;
                break;
            }
            // A helper's var section ends it ("'END' expected but 'VAR' found", the section the program's), its end the next
            // block's, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Helper's Field Left Undeclared and Field
            // Initializers Refused, as dcc64", its probes: a routine's heading followed by end, nothing reported there).
            if (helper && At(SyntaxKind.VarKeyword))
            {
                interfaceEndPending = true;
                break;
            }
            // What belongs outside a type (a section; a type's declaration in an interface, a field's name and its colon missing
            // elsewhere, ParseVarNames; in a helper, a helper's field's name, its = "'END' expected"): the end is missing. A
            // routine's heading with a qualified name (procedure TO1.B;) is a member, its qualifier E2003 (the binder's), as
            // dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Qualified Method Heading Among a Type's Members, as dcc64", its
            // probes); a body after it is begin's, which ends the type.
            if (Current.Kind is SyntaxKind.BeginKeyword or SyntaxKind.ImplementationKeyword or SyntaxKind.InitializationKeyword
                or SyntaxKind.FinalizationKeyword or SyntaxKind.UsesKeyword or SyntaxKind.ExportsKeyword or SyntaxKind.LabelKeyword
                or SyntaxKind.ResourceStringKeyword or SyntaxKind.ThreadVarKeyword
                || (helper || interfaceKind != SyntaxKind.None) && At(SyntaxKind.VarKeyword)
                || interfaceKind != SyntaxKind.None && At(SyntaxKind.IdentifierToken) && Peek(1).Kind == SyntaxKind.EqualsToken)
                break;
            // The class of the member right after a record's method whose virtual, dynamic or message is E2379, which the
            // binder forces: skipped without a diagnostic, as dcc64 37.0 takes it away; before var the record ends there
            // ("'END' expected"), its end the next block's (interfaceEndPending; TO-DO-PAS "Native Pascal: Constructors and
            // Destructors Implemented as Class Ones, and Methods After E2379, as dcc64", its probes).
            if (record && At(SyntaxKind.ClassKeyword) && AtForcedError(out _))
            {
                var taken = ImmutableArray.CreateBuilder<SyntaxTrivia>();
                SkipInto(taken, _ => []);
                AttachSkipped(taken);
                if (At(SyntaxKind.VarKeyword))
                {
                    interfaceEndPending = true;
                    break;
                }
            }
            // An interface's field, whose E2209 is the binder's at its first name: the rule for errors close together is the
            // binder's from there to the type's end, so that its E2004 among the names joined after it is in step with the
            // parser's errors at their semicolons (TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped
            // Parameter and Two Ancestors, as dcc64", its probes).
            if (interfaceKind != SyntaxKind.None && At(SyntaxKind.IdentifierToken)) floodByBinder = true;
            var member = ParseMember();
            if (member is null)
            {
                Skip(AsterErrors.Expected(Current.Source, Current.Span, "'END'", Describe(Current)), near: fieldsInParentheses);
                fieldsInParentheses = false;
            }
            else members.Add(member);
            if (helper && member is VarDeclarationSyntax && At(SyntaxKind.ClassKeyword) && TakeClassAfterHelperField()) break;
        }
        floodByBinder = outerFlood;
        namesAfterProperty = outerNames;
        fieldsInParentheses = outerParentheses;
        interfaceMembers = outerInterface;
        helperMembers = outerHelper;
        return List(members);
    }

    /// <summary>
    /// class right after a helper's field, which dcc64 37.0 takes away from the member it starts (TO-DO-PAS "Native Pascal: A
    /// Helper's Field Before a Class Method and With an Initializer, as dcc64", its probes): skipped without a diagnostic, so
    /// that a class method is a method, a class property a property; before var, "';' expected but 'VAR' found", the helper's
    /// end missing (true), the var section then the program's as after a helper's var, its end the next block's
    /// (ParseMembers).
    /// </summary>
    bool TakeClassAfterHelperField()
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, _ => []);
        tokens[index] = Current.WithLeadingTrivia(skipped.ToImmutable().AddRange(Current.LeadingTrivia));
        if (!At(SyntaxKind.VarKeyword)) return false;
        ReportAtCurrent(Report(AsterErrors.Expected(Current.Source, Current.Span, "';'", Describe(Current))));
        interfaceEndPending = true;
        return true;
    }

    /// <summary>
    /// class operator in a class, a class helper or an old-style object type (classOperatorRefused), which dcc64 37.0 does
    /// not read there (TO-DO-PAS "Native Pascal: E2123 for a Class's class operator, as dcc64", its probes): E2123 at
    /// operator, by dcc64's rule for errors close together, class skipped without a diagnostic, so that operator is a
    /// field's name (a helper's field's), read on as dcc64 reads names without their colon (ParseVarNames, ParseVarDeclaration:
    /// the operator's name another name, its parameter list an enumeration's, a helper's tokens "'END' expected"); no
    /// operator is declared, its implementation E2003 or E2037 (the binder's BindMethodImplementation, Declare).
    /// </summary>
    void TakeRefusedClassOperator()
    {
        var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
        SkipInto(skipped, _ => []);
        AttachSkipped(skipped);
        ReportAtCurrent(ReportNear(AsterErrors.ClassMemberExpected(Current.Source, Current.Span)));
    }

    DeclarationSyntax? ParseMember()
    {
        var next = Peek(1);
        if (AtWord(SyntaxKind.StrictKeyword) && (next.Is(SyntaxKind.PrivateKeyword) || next.Is(SyntaxKind.ProtectedKeyword)))
        {
            var strict = Eat();
            return new VisibilitySyntax(strict, Eat());
        }
        if (IsVisibility(Current) && next.Kind is not (SyntaxKind.ColonToken or SyntaxKind.CommaToken))
            return new VisibilitySyntax(null, Eat());
        var attributes = ParseAttributeLists();
        switch (Current.Kind)
        {
            case SyntaxKind.ProcedureKeyword:
            case SyntaxKind.FunctionKeyword:
                if (attributes.Count == 0 && IsMethodResolution()) return ParseMethodResolution();
                return ParseRoutine(attributes, DeclarationContext.Member);
            case SyntaxKind.ConstructorKeyword:
            case SyntaxKind.DestructorKeyword:
                return ParseRoutine(attributes, DeclarationContext.Member);
            case SyntaxKind.PropertyKeyword:
                return ParseProperty(attributes, null);
            case SyntaxKind.ClassKeyword:
                next = Peek(1);
                if (classOperatorRefused && next.Is(SyntaxKind.OperatorKeyword))
                {
                    TakeRefusedClassOperator();
                    goto case SyntaxKind.IdentifierToken;
                }
                if (IsRoutineKeyword(next.Kind) || next.Is(SyntaxKind.OperatorKeyword))
                    return ParseRoutine(attributes, DeclarationContext.Member);
                if (next.Kind == SyntaxKind.PropertyKeyword)
                {
                    var classKeyword = Eat();
                    return ParseProperty(attributes, classKeyword);
                }
                if (next.Kind is SyntaxKind.VarKeyword or SyntaxKind.ThreadVarKeyword)
                    return ParseVarSection(Eat(), member: true);
                break;
            case SyntaxKind.VarKeyword:
            case SyntaxKind.ThreadVarKeyword:
                return ParseVarSection(null, member: true);
            case SyntaxKind.ConstKeyword:
                return ParseConstSection(member: true);
            case SyntaxKind.TypeKeyword:
                return ParseTypeSection(member: true);
            case SyntaxKind.IdentifierToken:
                if (AtWord(SyntaxKind.PartialKeyword) && (IsRoutineKeyword(Peek(1).Kind) || Peek(1).Kind == SyntaxKind.ClassKeyword && IsRoutineKeyword(Peek(2).Kind)))
                    return ParseRoutine(attributes, DeclarationContext.Member);
                if (!helperMembers) return ParseVarDeclaration(attributes, field: true);
                // A helper's field, whose E2599 is the binder's at its first name: the rule for errors close together is the
                // binder's in it, so that an error after it on its line is in step with that one (ParseVarNames).
                bool outerFlood = floodByBinder;
                floodByBinder = true;
                var helperField = ParseVarDeclaration(attributes, field: true, helperField: true);
                floodByBinder = outerFlood;
                return helperField;
        }
        // Attributes followed by no member: a field with its name missing holds them.
        return attributes.Count > 0 ? ParseVarDeclaration(attributes, field: true) : null;
    }

    static bool IsRoutineKeyword(SyntaxKind kind) => kind is SyntaxKind.ProcedureKeyword or SyntaxKind.FunctionKeyword
        or SyntaxKind.ConstructorKeyword or SyntaxKind.DestructorKeyword;

    /// <summary>Whether procedure IFoo.Bar = MyBar; follows: a dotted name, possibly with type arguments, and =.</summary>
    bool IsMethodResolution()
    {
        int i = 1;
        while (true)
        {
            if (Peek(i).Kind != SyntaxKind.IdentifierToken) return false;
            i++;
            if (Peek(i).Kind == SyntaxKind.LessThanToken)
            {
                if (!TryScanTypeArguments(i, out int after)) return false;
                i = after;
            }
            if (Peek(i).Kind != SyntaxKind.DotToken) return Peek(i).Kind == SyntaxKind.EqualsToken && i > 2;
            i++;
        }
    }

    MethodResolutionSyntax ParseMethodResolution()
    {
        var keyword = Eat();
        var interfaceMethod = ParseName(typeContext: true);
        var equals = Expect(SyntaxKind.EqualsToken);
        var implementation = ParseName(typeContext: true);
        return new MethodResolutionSyntax(keyword, interfaceMethod, equals, implementation, Expect(SyntaxKind.SemicolonToken));
    }

    static bool IsPropertySpecifier(SyntaxToken token) => token.Kind == SyntaxKind.IdentifierToken && token.ContextualKind is
        SyntaxKind.ReadKeyword or SyntaxKind.WriteKeyword or SyntaxKind.StoredKeyword or SyntaxKind.DefaultKeyword
        or SyntaxKind.NoDefaultKeyword or SyntaxKind.IndexKeyword or SyntaxKind.ImplementsKeyword or SyntaxKind.ReadOnlyKeyword
        or SyntaxKind.WriteOnlyKeyword or SyntaxKind.DispIdKeyword;

    /// <summary>
    /// property Name[Params]: T specifiers; and default; after it for an array property. A hint is no property's, before
    /// its semicolon or after it, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Hint Directives Where dcc64 Refuses
    /// Them"): "';' expected but identifier 'deprecated' found" before, and the hint then, as after the semicolon, a field's
    /// name (the binder's E2169) that the members read on from (ParseVarNames).
    /// </summary>
    PropertyDeclarationSyntax ParseProperty(SyntaxList<AttributeListSyntax> attributes, SyntaxToken? classKeyword)
    {
        var property = Eat();
        var identifier = ExpectIdentifier();
        var parameters = At(SyntaxKind.OpenBracketToken) ? ParseParameterList() : null;
        SyntaxToken? colon = null;
        TypeSyntax? type = null;
        if (At(SyntaxKind.ColonToken))
        {
            colon = Eat();
            type = ParseType();
        }
        else if (parameters is not null && indexListReadOn)
        {
            // After an index list read on from its E2029 (property P[S: string[5]]: Integer read GetP;, its list ended at the
            // bracket after 5; ReadIndexParametersOn), dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: A Property's Index
            // Parameter of string[N] Read On as dcc64", its probes): "':' expected" at the token there, it and the tokens after
            // it skipped up to an identifier, a reserved word or the end of file (the second bracket and the colon), the type
            // missing; then a specifier reads on as the property's (property P[S: string[A]] read GetP;); a reserved word is
            // "INDEX, READ or WRITE clause expected" and skipped (string), the property's specifiers read on after it, but end,
            // which ends the type; any other identifier is "READ or WRITE clause expected" and ends the property there, its
            // semicolon missing, the identifier the next field's name (Integer; ParseMember, ParseVarNames: its read, the
            // getter's name and the semicolon "',' or ':' expected"). Each error by dcc64's rule for errors close together, the
            // binder's in the names of the fields after it (namesAfterProperty), so that its E2004 at a name (Integer, used
            // before in the type) is in step with the parser's errors (a property after them, property Q: Integer read GetQ;,
            // "',' or ':' expected" at GetQ).
            ReportAtCurrent(ReportNear(AsterErrors.Expected(Current.Source, ErrorSpan(Current), "':'", Describe(Current))));
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            while (!AtEnd && !At(SyntaxKind.IdentifierToken) && !SyntaxFacts.IsReservedWord(Current.Kind)) SkipInto(skipped, _ => []);
            colon = MissingAfterSkipped(SyntaxKind.ColonToken, skipped);
            skipped.Clear();
            type = new IdentifierNameSyntax(MissingAfterSkipped(SyntaxKind.IdentifierToken, skipped));
            if (!IsPropertySpecifier(Current))
            {
                bool word = !At(SyntaxKind.IdentifierToken);
                ReportAtCurrent(ReportNear(AsterErrors.AccessorClauseExpected(Current.Source, ErrorSpan(Current), word, Describe(Current))));
                if (!word) namesAfterProperty = true;
                if (!word || AtEnd || At(SyntaxKind.EndKeyword))
                    return new PropertyDeclarationSyntax(attributes, classKeyword, property, identifier, parameters, colon, type,
                        List(new List<DirectiveSpecifierSyntax>()), MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped),
                        List(new List<RoutineDirectiveSyntax>()));
                SkipInto(skipped, _ => []);
                AttachSkipped(skipped);
            }
        }
        var specifiers = new List<DirectiveSpecifierSyntax>();
        while (IsPropertySpecifier(Current)) specifiers.Add(ParsePropertySpecifier());
        SyntaxToken semicolon;
        if (Current.Kind is SyntaxKind.DotToken or SyntaxKind.OpenParenToken or SyntaxKind.OpenBracketToken or SyntaxKind.CaretToken
            && AtForcedError(out var expected))
        {
            // A dot after an accessor that is no instance field (read CV.X of a class var, read GetR.X of a method), a bracket
            // after one (read CArr[0]), a parenthesis or a caret after any (read GetR(1), read FP^), at which the binder forces
            // the property's end: dcc64 37.0 takes it for the property's semicolon and reads what follows as the next member, X
            // a field's name (TO-DO-PAS "Native Pascal: The Parser Out of Step After E2356 and E2008 in a Property's Reader, as
            // dcc64", "Native Pascal: A Property Accessor's Dot in a Used Unit and After a class var Accessor, as dcc64"); its
            // "';' expected" is the binder's, among its errors there (an empty expectation, no diagnostic of the parser's).
            var skipped = ImmutableArray.CreateBuilder<SyntaxTrivia>();
            SkipInto(skipped, token => expected.Length == 0 ? [] : Report(AsterErrors.Expected(token.Source, token.Span, expected, Describe(token))));
            semicolon = MissingAfterSkipped(SyntaxKind.SemicolonToken, skipped);
            floodByBinder = true;
        }
        else semicolon = Expect(SyntaxKind.SemicolonToken);
        var directives = new List<RoutineDirectiveSyntax>();
        while (AtWord(SyntaxKind.DefaultKeyword) && Peek(1).Kind == SyntaxKind.SemicolonToken)
        {
            var keyword = Eat();
            var argument = At(SyntaxKind.StringLiteralToken) ? ParseExpression() : null;
            directives.Add(new RoutineDirectiveSyntax(null, keyword, argument, SyntaxList<DirectiveSpecifierSyntax>.Empty(),
                Expect(SyntaxKind.SemicolonToken), null, null));
        }
        return new PropertyDeclarationSyntax(attributes, classKeyword, property, identifier, parameters, colon, type, List(specifiers),
            semicolon, List(directives));
    }

    DirectiveSpecifierSyntax ParsePropertySpecifier()
    {
        var keyword = Eat();
        SeparatedSyntaxList<ExpressionSyntax> values;
        if (keyword.Is(SyntaxKind.ImplementsKeyword))
            values = ParseCommaList<ExpressionSyntax>(() => ParseName(typeContext: true));
        else if (keyword.ContextualKind is SyntaxKind.NoDefaultKeyword or SyntaxKind.ReadOnlyKeyword or SyntaxKind.WriteOnlyKeyword)
            values = SeparatedSyntaxList<ExpressionSyntax>.Empty();
        else
            values = Separated<ExpressionSyntax>([ParseExpression()]);
        return new DirectiveSpecifierSyntax(keyword, values);
    }
}
