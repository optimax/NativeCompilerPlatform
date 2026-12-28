// Expressions and calls (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"): the overload each call
// chooses by its arguments, and the type of each operator's and System function's result, by Delphi's rules, checked on
// a program compiled from memory. Use's parameter is untyped, so that any expression can be its argument.
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class ExpressionChecks
{
    const string Program = """
        program Expressions;
        type
          TPoint = record X, Y: Integer; class operator Add(const A, B: TPoint): TPoint; end;
          TBase = class end;
          TDerived = class(TBase) end;
        class operator TPoint.Add(const A, B: TPoint): TPoint; begin end;
        procedure P(I: Integer); overload; begin end;
        procedure P(I: Int64); overload; begin end;
        procedure P(D: Double); overload; begin end;
        procedure P(const S: string); overload; begin end;
        procedure P(B: TBase); overload; begin end;
        procedure P(I: Integer; J: Integer; K: Integer = 0); overload; begin end;
        procedure Use(const X); begin end;
        var
          I: Integer; C: Cardinal; L: Int64; U: UInt64; B: Byte; D: Double; Sg: Single; S: string; Ch: Char;
          Pt: TPoint; Obj: TDerived; Bo: Boolean;
        begin
          P(I); P(L); P(B); P(C); P(D); P(Sg); P(Ch); P('abc'); P(Obj); P(nil); P(I, 1);
          Use(I + B); Use(I + L); Use(C + C); Use(I + C); Use(U + U); Use(I / I); Use(D * I); Use(I div B);
          Use(S + Ch); Use(Ch + Ch); Use(Pt + Pt); Use(I = D); Use(not I); Use(not Bo); Use(-B); Use(Obj as TBase);
          Use(I shl 2); Use(C shr 1); Use(B and B); Use(I and C); Use(Length(S)); Use(Copy(S, 1, 2)); Use(Round(D));
          Use(Sqrt(I)); Use(Abs(I)); Use(Chr(I)); Use(High(S)); Use(Obj is TBase); Use(Ord(Ch)); Use(S[1]);
        end.
        """;

    // An array of const's arguments (TO-DO-PAS "Native Pascal: The Run-Time Library"): values of Delphi's kinds, an empty list,
    // an array of TVarRec and another array of const forwarded; E2150 for a record, an enumeration, a set and arrays.
    const string Constants = """
        program Constants;
        type
          TColor = (Red, Green);
          TPoint = record X, Y: Integer; end;
        procedure Show(const Args: array of const); begin end;
        procedure Forward(const Args: array of const); begin Show(Args); end;
        var
          Pt: TPoint; A: array[0..1] of Integer; D: array of Integer; R: array of TVarRec;
        begin
          Show([1, 'a', 'text', 2.5, True, nil, Pt.X, @Pt, TObject]);
          Show([]);
          Show(R);
          Show([Pt]);
          Show([1, Red]);
          Show([[Red]]);
          Show([A]);
          Show([D]);
        end.
        """;

    // What the run-time library's generics need (TO-DO-PAS "Native Pascal: The Run-Time Library"): @ of a const parameter, as
    // Delphi takes it; TArray<T> found past a nearer TArray of no type parameters, in a type and in an expression;
    // GetTypeKind of a type (TTypeKind), and of a value, of its type, reading nothing of it, as dcc64 37.0 takes it (TO-DO-PAS
    // "Native Pascal: Default of a Value and IsManagedType of a Variable, as dcc64"): dcc64's H2077 for each value given.
    const string Generic = """
        program Generic;
        type
          TArray = class end;
        function FirstByte(const X: Integer): Byte; begin Result := PByte(@X)^; end;
        var
          A: TArray<Integer>;
          K: TTypeKind;
          I: Integer;
        begin
          SetLength(A, 1);
          K := GetTypeKind(TArray<string>);
          K := GetTypeKind(I);
          if IsManagedType(TArray<Integer>) then I := FirstByte(1);
        end.
        """;

    // Methods across a class and its ancestor (TO-DO-PAS "Native Pascal: The Run-Time Library"), as Delphi's: methods declared
    // overload beside their ancestor's of the name (TStrings.Equals beside TObject's), which a method without it hides;
    // overrides of overloaded methods overloaded themselves, without the directive (THandleStream's SetSize); a property's
    // writer the overload of its type (TStream.Size's SetSize(Int64)).
    const string Inherited = """
        program Ancestors;
        type
          TBase = class
            procedure M(I: Integer); overload; virtual;
            procedure M(const S: string); overload; virtual;
            procedure N(I: Integer);
            procedure SetSize(NewSize: Longint); overload; virtual;
            procedure SetSize(const NewSize: Int64); overload; virtual;
            function GetSize: Int64;
            property Size: Int64 read GetSize write SetSize;
          end;
          TDerived = class(TBase)
            procedure M(I: Integer); override;
            procedure N(const S: string); overload;
            procedure SetSize(NewSize: Longint); override;
            procedure SetSize(const NewSize: Int64); override;
          end;
          TOther = class(TBase)
            procedure N(const S: string);
          end;
        procedure TBase.M(I: Integer); begin end;
        procedure TBase.M(const S: string); begin end;
        procedure TBase.N(I: Integer); begin end;
        procedure TBase.SetSize(NewSize: Longint); begin end;
        procedure TBase.SetSize(const NewSize: Int64); begin end;
        function TBase.GetSize: Int64; begin Result := 0; end;
        procedure TDerived.M(I: Integer); begin end;
        procedure TDerived.N(const S: string); begin end;
        procedure TDerived.SetSize(NewSize: Longint); begin end;
        procedure TDerived.SetSize(const NewSize: Int64); begin end;
        procedure TOther.N(const S: string); begin end;
        var
          D: TDerived;
          O: TOther;
        begin
          D.M('x'); D.M(1); D.N(1); D.N('x'); D.Size := 5;
          O.N(1);
        end.
        """;

    public static void Run(Checks c)
    {
        var inherited = PascalCompilation.Create(SourceText.From(Inherited, @"C:\PascalSemantics\Ancestors.dpr"), new CompilationOptions());
        c.Equal("E2010 1", string.Join(", ", inherited.Diagnostics.Select(d => d.Id + " " + Inherited.Substring(d.Span!.Start, d.Span.Length))),
            "the methods across a class and its ancestor: " + string.Join("; ", inherited.Diagnostics));
        var inheritedTree = inherited.Trees.First(t => t.Root == inherited.MainUnit!.Syntax);
        string[] methods = ["TBase.M(string)", "TDerived.M(Integer)", "TBase.N(Integer)", "TDerived.N(string)"];
        var methodCalls = inheritedTree.Root.DescendantNodes<InvocationExpressionSyntax>().Where(call => call.Expression is MemberAccessExpressionSyntax
            { Expression: IdentifierNameSyntax { Identifier.ValueText: "D" } }).ToList();
        c.Equal(methods.Length, methodCalls.Count, "the calls of D's methods");
        for (int i = 0; i < Math.Min(methods.Length, methodCalls.Count); i++)
        {
            var routine = inherited.GetSymbol(((MemberAccessExpressionSyntax)methodCalls[i].Expression).Name) as RoutineSymbol;
            var named = routine is null ? "none" : routine.Container?.Name + "." + routine.Name + "(" + string.Join(", ", routine.Parameters.Select(p => p.Type?.Name)) + ")";
            c.Equal(methods[i], named, "the method " + methodCalls[i]);
        }
        var size = inheritedTree.Root.DescendantNodes<MemberAccessExpressionSyntax>().First(m => m.Name.ToString() == "Size");
        var writer = (inherited.GetSymbol(size.Name) as PropertySymbol)?.Writer as RoutineSymbol;
        c.Equal("Int64", writer?.Parameters.LastOrDefault()?.Type?.Name, "Size's writer");
        var generic = PascalCompilation.Create(SourceText.From(Generic, @"C:\PascalSemantics\Generic.dpr"), new CompilationOptions());
        c.Equal("H2077 I, H2077 K, H2077 K", string.Join(", ", generic.Diagnostics.Select(d => d.Id + " " + Generic.Substring(d.Span!.Start, d.Span.Length))),
            "the generics' names and type kinds: " + string.Join("; ", generic.Diagnostics));
        var constants = PascalCompilation.Create(SourceText.From(Constants, @"C:\PascalSemantics\Constants.dpr"), new CompilationOptions());
        c.Equal("E2150 Pt, E2150 Red, E2150 [Red], E2150 A, E2150 D",
            string.Join(", ", constants.Diagnostics.Select(d => d.Id + " " + Constants.Substring(d.Span!.Start, d.Span.Length))),
            "an array of const's errors: " + string.Join("; ", constants.Diagnostics));

        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Expressions.dpr"), new CompilationOptions());
        // I + C is dcc64 37.0's W1024 (TO-DO-PAS "Native Pascal: Warnings W1024 and W1021"); each Use of a value that is no
        // variable its E2036, as an untyped const parameter takes it (TO-DO-PAS "Native Pascal: E2036 for an Expression Given
        // to an Untyped Const Parameter"), the argument typed all the same, which the checks below read.
        c.Equal("W1024 C", string.Join(", ", compilation.Diagnostics.Where(d => d.Id != "E2036").Select(d => d.Id + " " + Program.Substring(d.Span!.Start, d.Span.Length))),
            "Expressions.dpr: dcc64's W1024 alone: " + string.Join("; ", compilation.Diagnostics));
        var tree = compilation.Trees.First(t => t.Root == compilation.MainUnit!.Syntax);
        var calls = tree.Root.DescendantNodes<InvocationExpressionSyntax>().ToList();

        string[] overloads = ["Integer", "Int64", "Integer", "Int64", "Double", "Double", "string", "string", "TBase", "TBase", "Integer, Integer, Integer"];
        var chosen = calls.Where(call => call.Expression is IdentifierNameSyntax { Identifier.ValueText: "P" }).ToList();
        c.Equal(overloads.Length, chosen.Count, "the calls of P");
        for (int i = 0; i < Math.Min(overloads.Length, chosen.Count); i++)
        {
            var routine = compilation.GetSymbol(chosen[i].Expression) as RoutineSymbol;
            var parameters = routine is null ? "none" : string.Join(", ", routine.Parameters.Select(p => p.Type?.Name));
            c.Equal(overloads[i], parameters, "P's overload for " + chosen[i].Arguments);
        }

        string[] types =
        [
            "Integer", "Int64", "Cardinal", "Int64", "UInt64", "Extended", "Extended", "Integer",
            "string", "string", "TPoint", "Boolean", "Integer", "Boolean", "Integer", "TBase",
            "Integer", "Cardinal", "Byte", "Cardinal", "Integer", "string", "Int64",
            "Double", "Integer", "Char", "Integer", "Boolean", "Word", "Char",
        ];
        var uses = calls.Where(call => call.Expression is IdentifierNameSyntax { Identifier.ValueText: "Use" }).ToList();
        c.Equal(types.Length, uses.Count, "the calls of Use");
        for (int i = 0; i < Math.Min(types.Length, uses.Count); i++)
        {
            var argument = uses[i].Arguments.Arguments[0].Expression;
            c.Equal(types[i], compilation.GetType(argument)?.Name, "the type of " + argument);
        }
        if (chosen.Count == overloads.Length)
            c.Equal<object?>(1L, compilation.GetConstantValue(chosen[^1].Arguments.Arguments[1].Expression), "P(I, 1)'s second argument is the constant 1");

        // A dynamic array type's Create (TO-DO-PAS "Native Pascal: A Dynamic Array Type's Create and String Literals as
        // PChar"): an array of its arguments, each a value of its element type (E2010 for one that is not), and a string
        // literal given to a PChar, a PWideChar or a PAnsiChar.
        const string Created = """
            program Created;
            type
              TIntegers = array of Integer;
            var
              A: TIntegers; P: PChar; W: PWideChar; B: PAnsiChar;
            begin
              A := TIntegers.Create(1, 2);
              A := TIntegers.Create;
              P := 'Text'; W := 'Wide'; B := 'Bytes';
              A := TIntegers.Create(1, 'x');
            end.
            """;
        var created = PascalCompilation.Create(SourceText.From(Created, @"C:\PascalSemantics\Created.dpr"), new CompilationOptions());
        c.Equal("E2010", string.Join(" ", created.Diagnostics.Select(d => d.Id)), "Create's arguments of the element type, PChar's literals: " + string.Join("; ", created.Diagnostics));
        var createdCalls = created.Trees.First(t => t.Root == created.MainUnit!.Syntax).Root.DescendantNodes<InvocationExpressionSyntax>().ToList();
        c.Check(createdCalls.Count == 2 && createdCalls.All(call => created.IsArrayCreation(call) && created.GetType(call)?.Name == "TIntegers"),
            "TIntegers.Create(...) is an array creation of type TIntegers");
    }
}
