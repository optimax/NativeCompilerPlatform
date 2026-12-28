// The parser's checks (TO-DO-PAS "Aster: The Parser"): the shapes of expressions, statements and types (precedence, the
// ambiguities the parser resolves by looking ahead), and whole files: what the preprocessor learns from the declarations,
// the text after end., and the first errors. Each check also prints the source back from its tree. The corpus
// (CorpusChecks) covers every construct in whole files.
using NativePascal.Aster;
using NativePascal.Aster.Syntax;

namespace PascalParser;

static class ParserChecks
{
    const string CrLf = "\r\n";

    static void Shape(Checks c, string text, SyntaxNode node, string expected)
    {
        c.Equal(expected, TreePrinter.Line(node), $"the tree of [{text}]");
        c.Equal(text, node.ToFullString(), $"[{text}] prints back");
        var diagnostics = node.GetDiagnostics();
        c.Check(diagnostics.Count == 0, $"[{text}] has no diagnostics: " + string.Join("; ", diagnostics));
    }

    static void Expression(Checks c, string text, string expected) => Shape(c, text, SyntaxTree.ParseExpression(text), expected);

    static void Statement(Checks c, string text, string expected) => Shape(c, text, SyntaxTree.ParseStatement(text), expected);

    static void Type(Checks c, string text, string expected) => Shape(c, text, SyntaxTree.ParseType(text), expected);

    static SyntaxTree File(Checks c, string text, int diagnostics = 0)
    {
        var tree = SyntaxTree.Parse(text, "check.pas");
        c.Equal(text, tree.Root.ToFullString(), $"the file prints back: {Start(text)}");
        var found = tree.GetDiagnostics();
        c.Check(found.Count == diagnostics, $"{diagnostics} diagnostics in {Start(text)}: " + string.Join("; ", found));
        return tree;
    }

    static string Start(string text) => text.Length <= 50 ? text : text[..50] + "…";

    public static void Run(Checks c)
    {
        Expressions(c);
        Statements(c);
        Types(c);
        Files(c);
    }

    static void Expressions(Checks c)
    {
        Expression(c, "1 + 2 * 3", "Binary(1 + Binary(2 * 3))");
        Expression(c, "A - B - C", "Binary(Binary(A - B) - C)");
        Expression(c, "A or B and C", "Binary(A or Binary(B and C))");
        Expression(c, "not A = B", "Binary(Unary(not A) = B)");
        Expression(c, "-X * Y", "Binary(Unary(- X) * Y)");
        Expression(c, "A = B + C", "Binary(A = Binary(B + C))");
        Expression(c, "A div B mod C", "Binary(Binary(A div B) mod C)");
        Expression(c, "(A + B) * C", "Binary(Parenthesized(( Binary(A + B) )) * C)");
        Expression(c, "X as TFoo", "Binary(X as TFoo)");
        Expression(c, "X is not TFoo", "Binary(X is not TFoo)");
        // is takes the type after it alone, as dcc64 37.0 reads it (TO-DO-PAS "Aster: is Beside and as dcc64 Reads It"); as
        // is multiplicative.
        Expression(c, "X is TFoo and B", "Binary(Binary(X is TFoo) and B)");
        Expression(c, "X is TFoo or B", "Binary(Binary(X is TFoo) or B)");
        Expression(c, "X is TFoo xor B", "Binary(Binary(X is TFoo) xor B)");
        Expression(c, "B and X is TFoo", "Binary(Binary(B and X) is TFoo)");
        Expression(c, "not X is TFoo", "Binary(Unary(not X) is TFoo)");
        Expression(c, "X is TFoo = B", "Binary(Binary(X is TFoo) = B)");
        Expression(c, "B = X is TFoo", "Binary(Binary(B = X) is TFoo)");
        Expression(c, "X is TFoo and not B", "Binary(Binary(X is TFoo) and Unary(not B))");
        Expression(c, "X is not TFoo and B", "Binary(Binary(X is not TFoo) and B)");
        Expression(c, "X is TFoo and Y is TBar", "Binary(Binary(Binary(X is TFoo) and Y) is TBar)");
        Expression(c, "X as TFoo = Y", "Binary(Binary(X as TFoo) = Y)");
        Expression(c, "Y = X as TFoo", "Binary(Y = Binary(X as TFoo))");
        Expression(c, "B and X as TFoo", "Binary(Binary(B and X) as TFoo)");
        Expression(c, "B or X as TFoo", "Binary(B or Binary(X as TFoo))");
        Expression(c, "X as TFoo is TBar", "Binary(Binary(X as TFoo) is TBar)");
        Expression(c, "X not in [1, 2..3]", "Binary(X not in SetConstructor([ 1 , Range(2 .. 3) ]))");
        Expression(c, "not (A in B)", "Unary(not Parenthesized(( Binary(A in B) )))");
        Expression(c, "[]", "SetConstructor([ ])");
        Expression(c, "nil", "nil");
        Expression(c, "'a'#13#10", "'a'#13#10");
        Expression(c, "X.&Begin", "MemberAccess(X . &Begin)");
        // A reserved word after a dot is a member's name, as Delphi reads it (TParallel.For, declared &For).
        Expression(c, "TParallel.For(1, 2, P)", "Invocation(MemberAccess(TParallel . For) ArgumentList(( 1 , 2 , P )))");
        Expression(c, "X.Type.Begin", "MemberAccess(MemberAccess(X . Type) . Begin)");

        // Generic arguments or comparisons: what follows the > decides.
        Expression(c, "A < B", "Binary(A < B)");
        Expression(c, "TList<Integer>.Create", "MemberAccess(GenericName(TList TypeArgumentList(< Integer >)) . Create)");
        Expression(c, "F(A < B, C > D)", "Invocation(F ArgumentList(( Binary(A < B) , Binary(C > D) )))");
        Expression(c, "X is TList<Integer>", "Binary(X is GenericName(TList TypeArgumentList(< Integer >)))");
        Expression(c, "Default(TList<Integer>)", "Invocation(Default ArgumentList(( GenericName(TList TypeArgumentList(< Integer >)) )))");
        Expression(c, "TArray<string>(P)", "Invocation(GenericName(TArray TypeArgumentList(< StringType(string) >)) ArgumentList(( P )))");
        Expression(c, "TFoo<Integer, string>.Bar<Byte>(1)",
            "Invocation(MemberAccess(GenericName(TFoo TypeArgumentList(< Integer , StringType(string) >)) . " +
            "GenericName(Bar TypeArgumentList(< Byte >))) ArgumentList(( 1 )))");
        Expression(c, "TDictionary<string, TList<Integer>>.Create",
            "MemberAccess(GenericName(TDictionary TypeArgumentList(< StringType(string) , GenericName(TList TypeArgumentList(< Integer >)) >)) . Create)");
        // An anonymous dynamic array as a type argument, as dcc64 37.0 takes it in an expression.
        Expression(c, "TBox<array of Integer>.Count", "MemberAccess(GenericName(TBox TypeArgumentList(< ArrayType(array of Integer) >)) . Count)");
        Expression(c, "Make<array of array of string, TArray<Byte>>(A)",
            "Invocation(GenericName(Make TypeArgumentList(< ArrayType(array of ArrayType(array of StringType(string))) , " +
            "GenericName(TArray TypeArgumentList(< Byte >)) >)) ArgumentList(( A )))");

        // Postfix chains, casts, address-of.
        Expression(c, "X.Y[1]^.Z(2)", "Invocation(MemberAccess(Dereference(Index(MemberAccess(X . Y) [ 1 ]) ^) . Z) ArgumentList(( 2 )))");
        Expression(c, "@P^", "AddressOf(@ Dereference(P ^))");
        Expression(c, "@@P", "AddressOf(@@ P)");
        Expression(c, "string(P)", "Invocation(StringType(string) ArgumentList(( P )))");
        Expression(c, "inherited Create(X)", "Invocation(Inherited(inherited Create) ArgumentList(( X )))");
        Expression(c, "Write(X:10:2)", "Invocation(Write ArgumentList(( Argument(X : 10 : 2) )))");
        Expression(c, "Format('%d', [X])", "Invocation(Format ArgumentList(( '%d' , SetConstructor([ X ]) )))");

        // Delphi 13's conditional expression takes the whole expression after its else.
        Expression(c, "if A then 1 else 2 + 3", "Conditional(if A then 1 else Binary(2 + 3))");
        Expression(c, "function(X: Integer): Integer begin Result := X * 2 end",
            "AnonymousMethod(function ParameterList(( Parameter(X : Integer) )) : Integer Compound(begin Assignment(Result := Binary(X * 2)) end))");
    }

    static void Statements(Checks c)
    {
        Statement(c, "X := 1", "Assignment(X := 1)");
        Statement(c, "Foo", "Expression(Foo)");
        Statement(c, "P^ := @X", "Assignment(Dereference(P ^) := AddressOf(@ X))");
        Statement(c, "L1: X := 2", "Labeled(L1 : Assignment(X := 2))");
        Statement(c, "begin end", "Compound(begin Empty end)");
        Statement(c, "begin A; end", "Compound(begin Expression(A) ; Empty end)");
        Statement(c, "inherited", "Expression(Inherited(inherited))");
        Statement(c, "if A then if B then C else D", "If(if A then If(if B then Expression(C) else Expression(D)))");
        Statement(c, "case X of 1, 2: A; 3..5: B else C; D end",
            "Case(case X of CaseItem(1 , 2 : Expression(A) ;) CaseItem(Range(3 .. 5) : Expression(B)) else Expression(C) ; Expression(D) end)");
        Statement(c, "case S of 'a': X; end", "Case(case S of CaseItem('a' : Expression(X) ;) end)");
        Statement(c, "for I := 0 to 9 do X", "For(for I := 0 to 9 do Expression(X))");
        Statement(c, "for var I: Integer := 9 downto 0 do X", "For(for var I : Integer := 9 downto 0 do Expression(X))");
        Statement(c, "for var X in C do Y", "ForIn(for var X in C do Expression(Y))");
        // A variable that is no name alone is the statement's VariableExpression, its Variable missing (TO-DO-PAS "Native
        // Pascal: E1019 for a Qualified For-Loop Variable").
        Statement(c, "for R.X := 0 to 9 do X", "For(for ?Identifier MemberAccess(R . X) := 0 to 9 do Expression(X))");
        Statement(c, "for A[0] in C do Y", "ForIn(for ?Identifier Index(A [ 0 ]) in C do Expression(Y))");
        Statement(c, "for (I) := 0 to 9 do X", "For(for ?Identifier Parenthesized(( I )) := 0 to 9 do Expression(X))");
        Statement(c, "while A do B", "While(while A do Expression(B))");
        Statement(c, "repeat A; B until C", "Repeat(repeat Expression(A) ; Expression(B) until C)");
        Statement(c, "with A, B do C", "With(with A , B do Expression(C))");
        Statement(c, "try A finally B end", "Try(try Expression(A) FinallyClause(finally Expression(B)) end)");
        Statement(c, "try A except B end", "Try(try Expression(A) ExceptClause(except Expression(B)) end)");
        Statement(c, "try A except on E: Exception do B; on EAbort do ; else C end",
            "Try(try Expression(A) ExceptClause(except ExceptionHandler(on E : Exception do Expression(B) ;) " +
            "ExceptionHandler(on EAbort do Empty ;) else Expression(C)) end)");
        Statement(c, "try A except on E: EFoo when E.Code = 1 do B; finally C end",
            "Try(try Expression(A) ExceptClause(except ExceptionHandler(on E : EFoo when Binary(MemberAccess(E . Code) = 1) do Expression(B) ;)) " +
            "FinallyClause(finally Expression(C)) end)");
        Statement(c, "raise", "Raise(raise)");
        Statement(c, "raise E.Create('x') at Addr", "Raise(raise Invocation(MemberAccess(E . Create) ArgumentList(( 'x' ))) at Addr)");
        Statement(c, "goto 10", "Goto(goto 10)");
        Statement(c, "var X: Integer := 5", "InlineVar(var X : Integer := 5)");
        Statement(c, "var X := 5", "InlineVar(var X := 5)");
        Statement(c, "var A, B: string", "InlineVar(var A , B : StringType(string))");
        Statement(c, "const C = 5", "InlineConst(const C = 5)");
        Statement(c, "X := procedure begin end", "Assignment(X := AnonymousMethod(procedure Compound(begin Empty end)))");
        Statement(c, "On := 1", "Assignment(On := 1)");
    }

    static void Types(Checks c)
    {
        Type(c, "Integer", "Integer");
        Type(c, "System.Integer", "QualifiedName(System . Integer)");
        // A reserved word after a dot in a type's name is a name of its text, as dcc64 37.0 reads it (System.string, TBox.string
        // of a nested &string; TO-DO-PAS "Native Pascal: System.String Read as string, as dcc64's").
        Type(c, "System.string", "QualifiedName(System . string)");
        Type(c, "NativeCore.System.String", "QualifiedName(QualifiedName(NativeCore . System) . String)");
        Type(c, "TBox.file", "QualifiedName(TBox . file)");
        Type(c, "TList<T>.TEnumerator", "QualifiedName(GenericName(TList TypeArgumentList(< T >)) . TEnumerator)");
        Type(c, "TDictionary<string, TList<Integer>>",
            "GenericName(TDictionary TypeArgumentList(< StringType(string) , GenericName(TList TypeArgumentList(< Integer >)) >))");
        Type(c, "string[20]", "StringType(string [ 20 ])");
        Type(c, "AnsiString(1252)", "CodePageType(AnsiString ( 1252 ))");
        Type(c, "1..10", "SubrangeType(1 .. 10)");
        Type(c, "-5..5", "SubrangeType(Unary(- 5) .. 5)");
        Type(c, "'a'..'z'", "SubrangeType('a' .. 'z')");
        Type(c, "Low(Integer)..High(Integer)",
            "SubrangeType(Invocation(Low ArgumentList(( Integer ))) .. Invocation(High ArgumentList(( Integer ))))");
        Type(c, "Max - 1..Max", "SubrangeType(Binary(Max - 1) .. Max)");
        Type(c, "(Red, Green = 5, Blue)", "EnumType(( EnumMember(Red) , EnumMember(Green = 5) , EnumMember(Blue) ))");
        Type(c, "set of TEnum", "SetType(set of TEnum)");
        Type(c, "array[0..9, Boolean] of Integer", "ArrayType(array [ SubrangeType(0 .. 9) , Boolean ] of Integer)");
        Type(c, "array of const", "ArrayType(array of ConstType(const))");
        Type(c, "packed array[1..2] of Byte", "ArrayType(packed array [ SubrangeType(1 .. 2) ] of Byte)");
        Type(c, "^Integer", "PointerType(^ Integer)");
        Type(c, "file of Integer", "FileType(file of Integer)");
        Type(c, "procedure(X: Integer) of object", "ProceduralType(procedure ParameterList(( Parameter(X : Integer) )) of object)");
        Type(c, "reference to function(const S: string): Boolean",
            "ProceduralType(reference to function ParameterList(( Parameter(const S : StringType(string)) )) : Boolean)");
        Type(c, "function: Integer stdcall", "ProceduralType(function : Integer RoutineDirective(stdcall))");
        Type(c, "class of TObject", "ClassOfType(class of TObject)");
        Type(c, "record X, Y: Integer; end", "RecordType(record VarDeclaration(X , Y : Integer ;) end)");
        Type(c, "record case Tag: Byte of 0: (A: Integer); 1: (B, C: Word) end",
            "RecordType(record VariantPart(case Tag : Byte of Variant(0 : ( VarDeclaration(A : Integer) ) ;) " +
            "Variant(1 : ( VarDeclaration(B , C : Word) ))) end)");
        Type(c, "class(TObject, IFoo) private FX: Integer; public constructor Create; property X: Integer read FX write FX; end",
            "ClassType(class Heritage(( TObject , IFoo )) Visibility(private) VarDeclaration(FX : Integer ;) Visibility(public) " +
            "RoutineDeclaration(RoutineHeading(constructor Create ;)) " +
            "PropertyDeclaration(property X : Integer DirectiveSpecifier(read FX) DirectiveSpecifier(write FX) ;) end)");
        Type(c, "class abstract(TBase) end", "ClassType(class abstract Heritage(( TBase )) end)");
        Type(c, "class sealed end", "ClassType(class sealed end)");
        Type(c, "class strict private X: Integer; end", "ClassType(class Visibility(strict private) VarDeclaration(X : Integer ;) end)");
        Type(c, "class(TInterfacedObject, IFoo) procedure IFoo.Bar = MyBar; procedure MyBar; end",
            "ClassType(class Heritage(( TInterfacedObject , IFoo )) MethodResolution(procedure QualifiedName(IFoo . Bar) = MyBar ;) " +
            "RoutineDeclaration(RoutineHeading(procedure MyBar ;)) end)");
        Type(c, "class helper for TFoo procedure X; end", "HelperType(class helper for TFoo RoutineDeclaration(RoutineHeading(procedure X ;)) end)");
        Type(c, "record helper for Integer function ToString: string; end",
            "HelperType(record helper for Integer RoutineDeclaration(RoutineHeading(function ToString : StringType(string) ;)) end)");
        Type(c, "interface(IInterface) ['{00000000-0000-0000-0000-000000000001}'] procedure X; end",
            "InterfaceType(interface Heritage(( IInterface )) Guid([ '{00000000-0000-0000-0000-000000000001}' ]) " +
            "RoutineDeclaration(RoutineHeading(procedure X ;)) end)");
        Type(c, "interface [SIFoo] end", "InterfaceType(interface Guid([ SIFoo ]) end)");
        Type(c, "interface [Attr(1)] procedure X; end",
            "InterfaceType(interface RoutineDeclaration(AttributeList([ Attribute(Attr ArgumentList(( 1 ))) ]) RoutineHeading(procedure X ;)) end)");
        Type(c, "dispinterface ['{00000000-0000-0000-0000-000000000002}'] property X: Integer readonly dispid 1; end",
            "InterfaceType(dispinterface Guid([ '{00000000-0000-0000-0000-000000000002}' ]) " +
            "PropertyDeclaration(property X : Integer DirectiveSpecifier(readonly) DirectiveSpecifier(dispid 1) ;) end)");
        Type(c, "object(TBase) X: Integer; procedure Foo; end",
            "ClassType(object Heritage(( TBase )) VarDeclaration(X : Integer ;) RoutineDeclaration(RoutineHeading(procedure Foo ;)) end)");
        // abstract and sealed after object, as dcc64 37.0 takes them; a field of either name is one.
        Type(c, "object abstract(TBase) X: Integer; end", "ClassType(object abstract Heritage(( TBase )) VarDeclaration(X : Integer ;) end)");
        Type(c, "object sealed end", "ClassType(object sealed end)");
        Type(c, "object sealed: Integer; end", "ClassType(object VarDeclaration(sealed : Integer ;) end)");
        // An object type's method takes an index after virtual, as dcc64 37.0 does (a class's does not: Files).
        Type(c, "object procedure V; virtual 5; procedure W; virtual; abstract; end",
            "ClassType(object RoutineDeclaration(RoutineHeading(procedure V ;) RoutineDirective(virtual 5 ;)) " +
            "RoutineDeclaration(RoutineHeading(procedure W ;) RoutineDirective(virtual ;) RoutineDirective(abstract ;)) end)");
        // A field after a const section needs a visibility section or var before it: X: T; there is a constant, as dcc64 37.0
        // reads it (E2029 "'=' expected but ';' found"; the semantic corpus's FieldAfterSection).
        Type(c, "class const C = 1; X: Integer = 2; public FY: Integer; end",
            "ClassType(class ConstSection(const ConstDeclaration(C = 1 ;) ConstDeclaration(X : Integer = 2 ;)) Visibility(public) VarDeclaration(FY : Integer ;) end)");
        Type(c, "class type TInner = class end; var FX: TInner; end",
            "ClassType(class TypeSection(type TypeDeclaration(TInner = ClassType(class end) ;)) VarSection(var VarDeclaration(FX : TInner ;)) end)");
        Type(c, "class property Items[I: Integer]: string read Get; default; end",
            "ClassType(class PropertyDeclaration(property Items ParameterList([ Parameter(I : Integer) ]) : StringType(string) " +
            "DirectiveSpecifier(read Get) ; RoutineDirective(default ;)) end)");
        Type(c, "record class operator Add(const A, B: TVec): TVec; end",
            "RecordType(record RoutineDeclaration(RoutineHeading(class operator Add ParameterList(( Parameter(const A , B : TVec) )) : TVec ;)) end)");
        Type(c, "class procedure Foo; virtual; abstract; function Bar<T: class, constructor>(X: T): T; overload; end",
            "ClassType(class RoutineDeclaration(RoutineHeading(procedure Foo ;) RoutineDirective(virtual ;) RoutineDirective(abstract ;)) " +
            "RoutineDeclaration(RoutineHeading(function Bar TypeParameterList(< TypeParameter(T : Constraint(class) , Constraint(constructor)) >) " +
            "ParameterList(( Parameter(X : T) )) : T ;) RoutineDirective(overload ;)) end)");
    }

    static void Files(Checks c)
    {
        // The constants and declarations before a conditional are the preprocessor's to test.
        var tree = File(c, string.Join(CrLf,
            "program P;",
            "const X = 5; Y = X * 2;",
            "{$IF Y > 9} type TBig = Integer; {$ELSE} oops {$IFEND}",
            "{$IF Declared(TBig) and (X = 5)} var V: TBig; {$ELSE} oops {$IFEND}",
            "begin",
            "end.",
            ""));
        var program = (ProgramSyntax)tree.Root;
        c.Equal(3, program.Declarations.Count, "the constant sections' conditionals took their branches");

        // Delphi reads nothing after the final end., and warns of it, W1011 at its first word (TO-DO-PAS "Native Pascal: W1011
        // for a Comment After end.").
        string after = CrLf + "'not a string {$I missing.inc} {$IFDEF" + CrLf + "#$%" + CrLf;
        tree = File(c, "program P;" + CrLf + "begin" + CrLf + "end." + after, 1);
        var endOfFile = ((ProgramSyntax)tree.Root).EndOfFile;
        c.Check(endOfFile.LeadingTrivia.Length == 1 && endOfFile.LeadingTrivia[0].Kind == SyntaxKind.IgnoredTextTrivia
            && endOfFile.LeadingTrivia[0].Text == after.Substring(2), "the text after end. is ignored text");
        c.Equal("W1011: Text after final 'END.' - ignored by compiler", Message(tree), "the text after end. warned of");
        c.Equal(3, tree.GetDiagnostics()[0].Location.Line, "W1011 on the ignored text's first line");
        // A // comment after it is nothing, a brace comment W1011 at its end.
        File(c, "program P; begin end." + CrLf + "// nothing" + CrLf, 0);
        tree = File(c, "program P; begin end." + CrLf + "{ a comment" + CrLf + "  over lines }" + CrLf, 1);
        c.Equal(2, tree.GetDiagnostics()[0].Location.Line, "W1011 on a comment's last line");
        // Its conditional directives are read as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Compiler Directives After the
        // Final end."): an {$IFDEF} left open is E2280, after W1011, the others ignored text, comments and strings passed over.
        after = CrLf + "text {$I missing.inc}{$MESSAGE ERROR 'no'} '{$IFDEF A}' { {$IFDEF B} } // {$IFDEF C}" + CrLf + "{$IFDEF D}" + CrLf;
        tree = File(c, "program P;" + CrLf + "begin" + CrLf + "end." + after, 2);
        var diagnostics = tree.GetDiagnostics();
        c.Equal("W1011 E2280", string.Join(" ", diagnostics.Select(d => d.Id)), "W1011, then E2280 for the IFDEF left open");
        c.Check(diagnostics[1].Location.Line == 4 && diagnostics[1].Severity == DiagnosticSeverity.Fatal, "E2280 at the IFDEF, fatal");
        endOfFile = ((ProgramSyntax)tree.Root).EndOfFile;
        c.Equal("IgnoredTextTrivia DirectiveTrivia IgnoredTextTrivia", string.Join(" ", endOfFile.LeadingTrivia.Select(t => t.Kind)),
            "the text after end.: ignored text, the conditional directive, ignored text");
        c.Equal(after.Substring(2), string.Concat(endOfFile.LeadingTrivia.Select(t => t.Text)), "and every character of it");
        // A conditional opened before end. ends after it; one there without its IF is E1030; an {$IF}'s expression is left to
        // the binder (Preprocessor.AfterEnd; TO-DO-PAS "Native Pascal: Directives After the Final end. That Need the Binder").
        File(c, "program P;" + CrLf + "{$IFDEF MSWINDOWS}" + CrLf + "begin end." + CrLf + "{$ENDIF}" + CrLf, 1);
        File(c, "program P;" + CrLf + "{$IFNDEF NOPE}" + CrLf + "begin end." + CrLf + "{$ELSE} oops {$ENDIF}" + CrLf, 1);
        tree = File(c, "program P; begin end." + CrLf + "{$ENDIF}{$IFDEF X}{$IF 1}{$ENDIF}{$ENDIF" + CrLf, 2);
        c.Equal("E1030 W1011", string.Join(" ", tree.GetDiagnostics().Select(d => d.Id)),
            "an ENDIF without IF, W1011 after it, an IF in a region left out not evaluated by the parser; one the file ends in closes, unreported");
        tree = File(c, "program P; begin end. { c }" + CrLf + "{$ENDIF}" + CrLf, 2);
        c.Equal("W1011 E1030", string.Join(" ", tree.GetDiagnostics().Select(d => d.Id)), "W1011 of a comment on the dot's line first");
        tree = File(c, "unit U; interface implementation end." + CrLf + "{$IFDEF X}" + CrLf + "{$IFDEF Y}" + CrLf, 3);
        c.Equal("2 1", string.Join(" ", tree.GetDiagnostics().Where(d => d.Id == "E2280").Select(d => d.Location.Line)),
            "after a unit's end. too, the inner conditional first");

        // A unit, a library, a package, a program without its heading.
        tree = File(c, string.Join(CrLf,
            "unit A.B platform;",
            "interface",
            "uses System.SysUtils;",
            "procedure P; overload;",
            "implementation",
            "procedure P; begin end;",
            "initialization",
            "  P;",
            "finalization",
            "end."));
        c.Check(tree.Root is UnitSyntax { Initialization: not null, Finalization: not null, Hints.Count: 1 }, "a unit's sections");
        tree = File(c, "library L; exports P name 'Q' index 2, R resident; begin end.");
        c.Check(tree.Root is ProgramSyntax { Keyword.Kind: SyntaxKind.LibraryKeyword, Declarations.Count: 1 }, "a library");
        tree = File(c, "package Pkg; requires rtl, vcl; contains U1 in 'U1.pas', U2; end.");
        c.Check(tree.Root is PackageSyntax { Requires.Units.Count: 2, Contains.Units.Count: 2 }, "a package");
        tree = File(c, "uses A; begin end.");
        c.Check(tree.Root is ProgramSyntax { Keyword: null, Uses: not null }, "a program without its heading");
        tree = File(c, "library L; end.");
        c.Check(tree.Root is ProgramSyntax { Body: null, EndKeyword: not null }, "a library without a main block");

        // A procedural type's calling convention after a semicolon, and the declaration after it.
        tree = File(c, "type TProc = procedure of object; stdcall; Register = Integer; TNext = Integer; begin end.");
        var section = (TypeSectionSyntax)((ProgramSyntax)tree.Root).Declarations[0];
        c.Equal(3, section.Declarations.Count, "the procedural type, Register and TNext");
        c.Check(section.Declarations[0].Type is ProceduralTypeSyntax { Directives: [{ LeadingSemicolon: not null }] },
            "stdcall after the semicolon is the procedural type's");

        // An index after virtual is an object type's (Types), not a class's nor a record's nested in an object type, as dcc64 37.0 reads them.
        File(c, "type TC = class procedure V; virtual 5; end; begin end.", 1);
        File(c, "type TObj = object type TR = record procedure V; virtual 5; end; end; begin end.", 1);

        // Routines: forward, external, nested, generic, methods' implementations.
        tree = File(c, string.Join(CrLf,
            "program P;",
            "procedure Later; forward;",
            "function Tick: Cardinal; stdcall; external 'kernel32.dll' name 'GetTickCount' delayed;",
            "function Max<T>(const A, B: T): T; begin Result := A end;",
            "procedure Outer; var X: Integer; procedure Inner; begin end; begin Inner end;",
            "class operator TVec.Add(const A, B: TVec): TVec; begin end;",
            "constructor TFoo<T>.Create; begin inherited; end;",
            "procedure Later; begin end;",
            "begin",
            "end."));
        var routines = ((ProgramSyntax)tree.Root).Declarations.OfType<RoutineDeclarationSyntax>().ToList();
        c.Check(routines.Count == 7 && routines[0].Body is null && routines[1].Body is null && routines[2].Body is not null,
            "forward and external routines have no bodies");
        c.Check(routines[2].Heading.TypeParameters is { Parameters.Count: 1 }, "a generic routine's type parameters");
        c.Check(routines[3].Body!.Declarations.Count == 2, "a nested routine among the local declarations");
        c.Check(routines[5].Heading.Name is QualifiedNameSyntax { Left: GenericNameSyntax }, "TFoo<T>.Create's qualifier has type arguments");

        // The first errors (the Error Recovery task checks more): one diagnostic each, the tree still the whole source.
        tree = File(c, "program P; begin A B end.", 1);
        c.Equal("E2066: Missing operator or semicolon", Message(tree), "a missing semicolon");
        tree = File(c, "program P; ) begin end.", 1);
        c.Equal("E2029: Declaration expected but ')' found", Message(tree), "a skipped token");
        tree = File(c, "program P; begin end", 1);
        c.Equal("E2029: '.' expected but end of file found", Message(tree), "a missing dot");
        tree = File(c, "program P; begin X := 1", 1);
        c.Equal("E2029: 'END' expected but end of file found", Message(tree), "a missing end, and no error for the dot after it");
        tree = File(c, "program P; begin X := 1;", 1);
        c.Equal("E2029: Statement expected but end of file found", Message(tree), "a missing statement at the end of file, and no error for the end and the dot after it");
        tree = File(c, "program P; begin X := ; end.", 1);
        c.Equal("E2029: Expression expected but ';' found", Message(tree), "a missing expression");
        tree = File(c, "program P; begin end. trailing", 1);
        c.Equal("W1011: Text after final 'END.' - ignored by compiler", Message(tree), "text after the end.");

        // Contextual `partial`: still a valid identifier everywhere, plus partial units, classes, and methods.
        tree = File(c, string.Join(CrLf,
            "unit Partial;",
            "interface",
            "type",
            "  TPartialHolder = class",
            "  private",
            "    Partial: Integer;",
            "    procedure DoPartial(Partial: Integer);",
            "  public",
            "    property Value: Integer read Partial;",
            "  end;",
            "implementation",
            "procedure TPartialHolder.DoPartial(Partial: Integer); begin Self.Partial := Partial; end;",
            "end."));
        c.Check(tree.Root is UnitSyntax { PartialKeyword: null }, "unit named Partial has no PartialKeyword");

        tree = File(c, string.Join(CrLf,
            "partial unit MainForm;",
            "interface",
            "type",
            "  TForward = partial class;",
            "  TMainForm = partial class(TObject)",
            "  private",
            "    partial procedure OnCreated(X: Integer);",
            "    partial class procedure OnTypeReady;",
            "  end;",
            "  TSealed = partial class sealed(TObject) end;",
            "  TAbstract = partial class abstract end;",
            "  TPacked = packed partial class end;",
            "  TBox<T: class> = partial class(TObject) end;",
            "implementation",
            "partial procedure TMainForm.OnCreated(X: Integer); begin end;",
            "end."));
        var partialUnit = (UnitSyntax)tree.Root;
        c.Check(partialUnit.PartialKeyword is not null, "partial unit has PartialKeyword");
        var partialTypes = ((TypeSectionSyntax)partialUnit.Interface.Declarations[0]).Declarations;
        c.Equal(6, partialTypes.Count, "six partial class declarations");
        c.Check(partialTypes[0].Type is ClassTypeSyntax { PartialKeyword: not null, EndKeyword: null }, "forward partial class");
        var mainFormCls = (ClassTypeSyntax)partialTypes[1].Type;
        c.Check(mainFormCls.PartialKeyword is not null, "partial class has PartialKeyword");
        var partialMethods = mainFormCls.Members.OfType<RoutineDeclarationSyntax>().ToList();
        c.Equal(2, partialMethods.Count, "two partial methods");
        c.Check(partialMethods[0].Heading.PartialKeyword is not null && partialMethods[0].Heading.ClassKeyword is null, "instance partial procedure");
        c.Check(partialMethods[1].Heading.PartialKeyword is not null && partialMethods[1].Heading.ClassKeyword is not null, "class partial procedure");
        c.Check(partialTypes[2].Type is ClassTypeSyntax { PartialKeyword: not null, Modifiers.Count: 1 }, "partial class sealed");
        c.Check(partialTypes[3].Type is ClassTypeSyntax { PartialKeyword: not null, Modifiers.Count: 1 }, "partial class abstract");
        c.Check(partialTypes[4].Type is ClassTypeSyntax { PackedKeyword: not null, PartialKeyword: not null }, "packed partial class");
        c.Check(partialTypes[5].TypeParameters is { Parameters.Count: 1 } && partialTypes[5].Type is ClassTypeSyntax { PartialKeyword: not null }, "generic partial class");
        var implMethod = (RoutineDeclarationSyntax)partialUnit.Implementation.Declarations[0];
        c.Check(implMethod.Heading.PartialKeyword is not null, "partial procedure implementation");
    }

    static string Message(SyntaxTree tree)
    {
        var diagnostics = tree.GetDiagnostics();
        return diagnostics.Count == 0 ? "" : diagnostics[0].Id + ": " + diagnostics[0].Message;
    }
}
