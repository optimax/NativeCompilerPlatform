// Generics (TO-DO-PAS "Native Pascal: Generics"): a generic type named with type arguments is an instance of its own, one
// for each list of arguments, its members' types substituted; a generic routine's call gives its type arguments or has
// them inferred from its arguments; the arguments are checked against the constraints with DCC's errors (E2511 to
// E2515); a routine outside a type may be generic too (Native Pascal's extension, Native-Pascal-Dialect.md); in a body,
// a value of a type parameter has it as its type, and its members are its constraints'. Programs compiled from memory. Use's parameter is untyped, so that any expression
// can be its argument.
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class GenericChecks
{
    const string Program = """
        program Generics;
        type
          TBase = class end;
          TDerived = class(TBase) end;
          IShow = interface function Show: string; end;
          TShown = class(TInterfacedObject, IShow) function Show: string; end;
          TPair<K, V> = record Key: K; Value: V; end;
          TList<T> = class
          private
            FItems: array of T;
            FCount: Integer;
            function GetItem(Index: Integer): T;
          public
            procedure Add(const Item: T);
            function First: T;
            property Items[Index: Integer]: T read GetItem; default;
            property Count: Integer read FCount;
          end;
          TNode<T> = class Value: T; Next: TNode<T>; end;
          TIntList = class(TList<Integer>) end;
          TObjects<T: class> = class Item: T; end;
          TValues<T: record> = class Item: T; end;
          TMade<T: class, constructor> = class function Make: T; end;
          TShows<T: IShow> = class Item: T; end;
          TBases<T: TBase> = class Item: T; end;
          TUtil = class class function Max<T>(const A, B: T): T; end;
        function TShown.Show: string; begin Result := ''; end;
        function TList<T>.GetItem(Index: Integer): T; begin Result := FItems[Index]; end;
        procedure TList<T>.Add(const Item: T); begin end;
        function TList<T>.First: T; begin Result := FItems[0]; end;
        function TMade<T>.Make: T; begin Result := T.Create; end;
        class function TUtil.Max<T>(const A, B: T): T; begin Result := A; end;
        procedure Use(const X); begin end;
        var
          L: TList<Integer>; L2: TList<Integer>; S: TList<string>; P: TPair<string, Double>; N: TNode<Char>;
          IL: TIntList; O: TObjects<TDerived>; V: TValues<Integer>; M: TMade<TBase>; Sh: TShows<TShown>; B: TBases<TDerived>;
        begin
          L := TList<Integer>.Create; L2 := L; L.Add(1); IL := TIntList.Create; IL.Add(2);
          Use(L.First); Use(L[0]); Use(L.Items[1]); Use(S.First); Use(P.Key); Use(P.Value); Use(N.Next.Value); Use(IL.First);
          Use(TUtil.Max<Integer>(1, 2)); Use(TUtil.Max(S.First, 'xy')); Use(O.Item); Use(M.Make); Use(L.Count);
        end.
        """;

    const string Errors = """
        program GenericErrors;
        type
          TBase = class end;
          TSpot = record X: Integer; end;
          IShow = interface function Show: string; end;
          TObjects<T: class> = class end;
          TValues<T: record> = class end;
          TMade<T: constructor> = class end;
          TShows<T: IShow> = class end;
          TBases<T: TBase> = class end;
          TAny<T> = class Item: T; function Name: string; end;
        var
          A: TObjects<Integer>; B: TValues<string>; C: TMade<TSpot>; D: TShows<TBase>; E: TBases<TObject>;
        function TAny<T>.Name: string; begin Result := Item.ClassName; end;
        function Global<T>(const X: T): T; begin Result := X; end;
        begin
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Generics.dpr"), new CompilationOptions());
        // Each Use of a value that is no variable dcc64 37.0's E2036, as an untyped const parameter takes it (TO-DO-PAS "Native
        // Pascal: E2036 for an Expression Given to an Untyped Const Parameter"), the argument typed all the same; nothing else.
        c.Check(compilation.Diagnostics.All(d => d.Id == "E2036"), "Generics.dpr: no diagnostics but E2036: " + string.Join("; ", compilation.Diagnostics));
        var main = compilation.MainUnit!;
        TypeSymbol? VariableType(string name) => (main.Implementation.Find(name)?[0] ?? main.Interface.Find(name)?[0]) is VariableSymbol v ? v.Type : null;

        var list = VariableType("L");
        c.Equal("TList<Integer>", list?.Name, "TList<Integer>'s instance");
        c.Check(list is not null && ReferenceEquals(list, VariableType("L2")), "one instance for TList<Integer>, however often it is named");
        c.Check(list?.GenericDefinition is { Arity: 1, Name: "TList" }, "the instance's generic definition");
        c.Check(!ReferenceEquals(list, VariableType("S")), "TList<string> is another instance");
        var items = list?.Fields.FirstOrDefault(f => f.Name == "FItems");
        c.Equal("Integer", items?.Type?.ElementType?.Name, "the instance's array of T is an array of Integer");
        c.Check(items?.Original is FieldSymbol { Type.ElementType.TypeKind: TypeKind.TypeParameter }, "the instance's field stands for the definition's");
        c.Equal("TList<Integer>", VariableType("IL")?.BaseType?.Name, "a class descending from an instance");
        c.Equal(16, VariableType("P")?.Size, "TPair<string, Double> laid out as a record of a string and a Double");

        string[] types = ["Integer", "Integer", "Integer", "string", "string", "Double", "Char", "Integer", "Integer", "string", "TDerived", "TBase", "Integer"];
        var tree = compilation.Trees.First(t => t.Root == main.Syntax);
        var uses = tree.Root.DescendantNodes<InvocationExpressionSyntax>().Where(call => call.Expression is IdentifierNameSyntax { Identifier.ValueText: "Use" }).ToList();
        c.Equal(types.Length, uses.Count, "the calls of Use");
        for (int i = 0; i < Math.Min(types.Length, uses.Count); i++)
        {
            var argument = uses[i].Arguments.Arguments[0].Expression;
            c.Equal(types[i], compilation.GetType(argument)?.Name, "the type of " + argument);
        }
        var inferred = tree.Root.DescendantNodes<InvocationExpressionSyntax>().FirstOrDefault(call => call.Expression is MemberAccessExpressionSyntax { Name: IdentifierNameSyntax { Identifier.ValueText: "Max" } });
        c.Check(inferred?.Expression is MemberAccessExpressionSyntax maxName && compilation.GetSymbol(maxName.Name) is RoutineSymbol { Original: RoutineSymbol { Arity: 1 }, TypeArguments: [{ Name: "string" }] },
            "TUtil.Max(S.First, 'xy') is Max<string>, its type argument inferred (a string constant's, as dcc64 37.0's; 'x', a Char, is E2532)");

        // In the bodies: FItems[Index] is a T, T.Create TObject's constructor giving a T (class, constructor).
        var element = tree.Root.DescendantNodes<IndexExpressionSyntax>().FirstOrDefault(index => index.Expression is IdentifierNameSyntax { Identifier.ValueText: "FItems" });
        c.Check(element is not null && compilation.GetType(element) is { TypeKind: TypeKind.TypeParameter, Name: "T" }, "FItems[Index] in TList<T>'s body is a T");
        var made = tree.Root.DescendantNodes<MemberAccessExpressionSyntax>().FirstOrDefault(access => access.Name is IdentifierNameSyntax { Identifier.ValueText: "Create" } && access.Expression is IdentifierNameSyntax { Identifier.ValueText: "T" });
        c.Check(made is not null && compilation.GetSymbol(made.Name) is RoutineSymbol { RoutineKind: RoutineKind.Constructor, Container.Name: "TObject" },
            "T.Create of a class, constructor parameter is TObject's constructor");

        var errors = PascalCompilation.Create(SourceText.From(Errors, @"C:\PascalSemantics\GenericErrors.dpr"), new CompilationOptions());
        // The constraints' errors; an unconstrained T has no members (E2003); Global<T> is no error.
        c.Equal("E2511 E2512 E2513 E2514 E2515 E2003", string.Join(" ", errors.Diagnostics.Select(d => d.Id)), "the errors, in order: " + string.Join("; ", errors.Diagnostics));

        // An instance for each distinct type argument (TO-DO-PAS "Native Pascal: Generic Instances of Distinct Types"), as
        // Delphi's: TBox<TCount> and TBox<TShade> are their own, incompatible with TBox<Integer> and TBox<TColor> (E2010);
        // TBox<TMyInt> is TBox<Integer>, an alias being its type; inference gives a distinct type's instance.
        const string Distinct = """
            program Distinct;
            type
              TCount = type Integer;
              TMyInt = Integer;
              TColor = (Red, Green, Blue);
              TShade = Green..Blue;
              TBox<T> = class end;
            function Same<T>(const A: T): T; begin Result := A; end;
            var
              BI: TBox<Integer>; BC: TBox<TCount>; BM: TBox<TMyInt>; BS: TBox<TShade>; BE: TBox<TColor>; C: TCount;
            begin
              BM := BI;
              BC := BI;
              BS := BE;
              C := Same(C);
            end.
            """;
        var distinct = PascalCompilation.Create(SourceText.From(Distinct, @"C:\PascalSemantics\Distinct.dpr"), new CompilationOptions());
        c.Equal("E2010 E2010", string.Join(" ", distinct.Diagnostics.Select(d => d.Id)), "distinct type arguments' instances: " + string.Join("; ", distinct.Diagnostics));
        var sameCall = distinct.Trees.First(t => t.Root == distinct.MainUnit!.Syntax).Root.DescendantNodes<InvocationExpressionSyntax>().FirstOrDefault();
        c.Check(sameCall?.Expression is { } sameName && distinct.GetSymbol(sameName) is RoutineSymbol { TypeArguments: [{ Name: "TCount" }] },
            "Same(C) is Same<TCount>, its type argument the distinct type");

        // Generic types declared forward, completed later in their type section, and types nested in a generic type, each
        // instance with its own (TO-DO-PAS "Native Pascal: Generic Types Declared Forward and Nested Types"), as Delphi's:
        // an instance made while its type is forward takes its members when the type is completed; THolder<Integer>.TInner
        // is THolder<Integer>'s, its T Integer, and not THolder<string>'s.
        const string Nested = """
            program Nested;
            type
              TNode<T> = class;
              IShape<T> = interface;
              THolder<T> = class
              public
                type
                  TInner = class Item: T; Owner: THolder<T>; end;
                  TPairOf = record A, B: T; end;
                  TItems = array of T;
              public
                Head: TNode<T>;
                Inner: TInner;
                Shape: IShape<T>;
                function MakeInner: TInner;
              end;
              TNode<T> = class Value: T; Next: TNode<T>; end;
              IShape<T> = interface function Area: T; end;
            function THolder<T>.MakeInner: TInner; begin Result := TInner.Create; end;
            procedure Use(const X); begin end;
            var
              H: THolder<Integer>; HS: THolder<string>; I: THolder<Integer>.TInner; IS2: THolder<string>.TInner;
              P: THolder<Double>.TPairOf; A: THolder<Char>.TItems;
            begin
              Use(H.Head.Value); Use(H.Inner.Item); Use(I.Item); Use(IS2.Item); Use(P.A); Use(A[0]); Use(H.MakeInner.Item);
              Use(H.Shape.Area); Use(I.Owner.Head.Next.Value); Use(HS.Head.Value);
            end.
            """;
        var nested = PascalCompilation.Create(SourceText.From(Nested, @"C:\PascalSemantics\Nested.dpr"), new CompilationOptions());
        c.Check(nested.Diagnostics.All(d => d.Id == "E2036"), "Nested.dpr: no diagnostics but Use's E2036: " + string.Join("; ", nested.Diagnostics));
        var nestedMain = nested.MainUnit!;
        TypeSymbol? NestedType(string name) => (nestedMain.Implementation.Find(name)?[0] ?? nestedMain.Interface.Find(name)?[0]) is VariableSymbol v ? v.Type : null;
        var inner = NestedType("I");
        c.Equal("THolder<Integer>.TInner", inner?.Name, "THolder<Integer>.TInner's instance");
        c.Check(inner is not null && ReferenceEquals(inner, NestedType("H")?.Fields.FirstOrDefault(f => f.Name == "Inner")?.Type), "THolder<Integer>'s Inner is of THolder<Integer>.TInner, one instance");
        c.Check(inner is not null && ReferenceEquals(inner.Container, NestedType("H")), "THolder<Integer>.TInner is THolder<Integer>'s member");
        c.Check(inner is not null && !ReferenceEquals(inner, NestedType("IS2")), "THolder<string>.TInner is another instance");
        c.Equal("Integer", NestedType("H")?.Fields.FirstOrDefault(f => f.Name == "Head")?.Type?.Fields.FirstOrDefault(f => f.Name == "Value")?.Type?.Name,
            "TNode<Integer>, made while TNode was forward, has its members");
        string[] nestedTypes = ["Integer", "Integer", "Integer", "string", "Double", "Char", "Integer", "Integer", "Integer", "string"];
        var nestedTree = nested.Trees.First(t => t.Root == nestedMain.Syntax);
        var nestedUses = nestedTree.Root.DescendantNodes<InvocationExpressionSyntax>().Where(call => call.Expression is IdentifierNameSyntax { Identifier.ValueText: "Use" }).ToList();
        c.Equal(nestedTypes.Length, nestedUses.Count, "the calls of Use in Nested.dpr");
        for (int i = 0; i < Math.Min(nestedTypes.Length, nestedUses.Count); i++)
        {
            var argument = nestedUses[i].Arguments.Arguments[0].Expression;
            c.Equal(nestedTypes[i], nested.GetType(argument)?.Name, "the type of " + argument);
        }

        // A generic type declared forward and not completed (E2086), and one completed with other names for its
        // parameters (E2037).
        const string ForwardErrors = """
            program ForwardErrors;
            type
              TBox<T> = class;
              TOther<T> = class;
              TOther<U> = class end;
            begin
            end.
            """;
        var forwardErrors = PascalCompilation.Create(SourceText.From(ForwardErrors, @"C:\PascalSemantics\ForwardErrors.dpr"), new CompilationOptions());
        c.Equal("E2037 E2086", string.Join(" ", forwardErrors.Diagnostics.Select(d => d.Id)), "the forward generic types' errors: " + string.Join("; ", forwardErrors.Diagnostics));
    }
}
