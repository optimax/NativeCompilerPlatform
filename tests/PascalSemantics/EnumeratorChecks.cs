// for-in over enumerators (TO-DO-PAS "Native Pascal: Enumerators"): the loop's element is its enumerator's Current's type,
// GetEnumerator found among the collection's members, its ancestors' and its helpers' (a helper's before an ancestor's
// own, as members are found); the members kept for the lowerer
// (GetEnumerator). E2430 for a collection without GetEnumerator, E2431 for an enumerator without MoveNext or Current.
// A bracketed list (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"): a set of ordinals, an array of anything else,
// of the loop variable's string type for strings, E2010 for an element the array does not take. Programs compiled from memory.
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class EnumeratorChecks
{
    const string Program = """
        program Enumerated;
        type
          TWords = class;
          TWordsEnumerator = class
            function GetCurrent: string;
            function MoveNext: Boolean;
            property Current: string read GetCurrent;
          end;
          TWords = class
            function GetEnumerator: TWordsEnumerator;
          end;
          TMoreWords = class(TWords) end;
          TPlain = class end;
          TPlainHelper = class helper for TPlain
            function GetEnumerator: TWordsEnumerator;
          end;
          TMoreWordsHelper = class helper for TMoreWords
            function GetEnumerator: TWordsEnumerator;
          end;
        function TWordsEnumerator.GetCurrent: string; begin Result := ''; end;
        function TWordsEnumerator.MoveNext: Boolean; begin Result := False; end;
        function TWords.GetEnumerator: TWordsEnumerator; begin Result := nil; end;
        function TPlainHelper.GetEnumerator: TWordsEnumerator; begin Result := nil; end;
        function TMoreWordsHelper.GetEnumerator: TWordsEnumerator; begin Result := nil; end;
        var W: TWords; M: TMoreWords; P: TPlain; S: string;
        begin
          for S in W do ;
          for S in M do ;
          for S in P do ;
          for var T in W do S := T;
        end.
        """;

    const string Errors = """
        program Unenumerated;
        type
          TNone = class end;
          TNoCurrent = class function MoveNext: Boolean; end;
          TNoCurrentList = class function GetEnumerator: TNoCurrent; end;
          TNoMove = class function GetCurrent: Integer; property Current: Integer read GetCurrent; end;
          TNoMoveList = class function GetEnumerator: TNoMove; end;
          TIntMove = class function MoveNext: Integer; function GetCurrent: Integer; property Current: Integer read GetCurrent; end;
          TIntMoveList = class function GetEnumerator: TIntMove; end;
        function TNoCurrent.MoveNext: Boolean; begin Result := False; end;
        function TNoCurrentList.GetEnumerator: TNoCurrent; begin Result := nil; end;
        function TNoMove.GetCurrent: Integer; begin Result := 0; end;
        function TNoMoveList.GetEnumerator: TNoMove; begin Result := nil; end;
        function TIntMove.MoveNext: Integer; begin Result := 0; end;
        function TIntMove.GetCurrent: Integer; begin Result := 0; end;
        function TIntMoveList.GetEnumerator: TIntMove; begin Result := nil; end;
        var N: TNone; C: TNoCurrentList; M: TNoMoveList; T: TIntMoveList; I: Integer;
        begin
          for I in N do ;
          for I in C do ;
          for I in M do ;
          for I in T do ;
          for I in I do ;
        end.
        """;

    const string Lists = """
        program Lists;
        var S: string; A: AnsiString; C: Char; I: Integer; R: Double;
        begin
          for S in ['one', 'two'] do ;
          for C in ['a', 'b'] do ;
          for A in ['x', 'yz'] do ;
          for I in [1, 3..5] do ;
          for R in [1.5, 2] do ;
          for var T in ['one', S] do ;
          for S in ['one', 1.5] do ;
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Enumerated.dpr"), new CompilationOptions());
        c.Check(compilation.Diagnostics.All(d => Checks.OfValueFlow(d.Id)), "Enumerated.dpr: no diagnostics but the data flow's: " + string.Join("; ", compilation.Diagnostics));
        var tree = compilation.Trees.First(t => t.Root == compilation.MainUnit!.Syntax);
        var loops = tree.Root.DescendantNodes<ForInStatementSyntax>().ToList();
        c.Equal(4, loops.Count, "the for-in loops");
        // W's own GetEnumerator, M's helper's before its ancestor's own, P's helper's; each enumerator's MoveNext and Current.
        string[] owners = ["TWords", "TMoreWordsHelper", "TPlainHelper", "TWords"];
        for (int i = 0; i < owners.Length && i < loops.Count; i++)
        {
            var found = compilation.GetEnumerator(loops[i]);
            c.Equal(owners[i], (found?.GetEnumerator.Container as TypeSymbol)?.Name, "loop " + i + "'s GetEnumerator");
            c.Equal("TWordsEnumerator.MoveNext TWordsEnumerator.Current", found is null ? "-"
                : (found.MoveNext.Container as TypeSymbol)?.Name + ".MoveNext " + (found.Current.Container as TypeSymbol)?.Name + ".Current", "loop " + i + "'s enumerator");
        }
        // The inline variable's type is Current's.
        c.Equal("string", compilation.GetSymbol(loops[3]) is VariableSymbol { Type: { } inline } ? inline.Name : "-", "the inline loop variable's type");

        var errors = PascalCompilation.Create(SourceText.From(Errors, @"C:\PascalSemantics\Unenumerated.dpr"), new CompilationOptions());
        // TNone: no GetEnumerator (E2430); TNoCurrentList: its enumerator has no Current, TNoMoveList's no MoveNext,
        // TIntMoveList's a MoveNext that is no Boolean's (E2431); an Integer is no collection (E2430).
        c.Equal("E2430 E2431 E2431 E2431 E2430", string.Join(" ", errors.Diagnostics.Select(d => d.Id)), "the for-in loops' errors, in order: " + string.Join("; ", errors.Diagnostics));
        c.Check(errors.Diagnostics.Count > 1 && errors.Diagnostics[1].Message.Contains("'TNoCurrent' does not contain a member for 'Current'"), "E2431 names the enumerator and Current: " + string.Join("; ", errors.Diagnostics));

        // Bracketed lists: an array of strings, an array of characters (no range: dcc64 37.0 goes over its elements in their
        // order), an array of the variable's AnsiString, a set of integers (a range), an array of reals (Extended, the
        // literals'), of strings for an inline variable; a real is no string (E2010), the list then of no type.
        var lists = PascalCompilation.Create(SourceText.From(Lists, @"C:\PascalSemantics\Lists.dpr"), new CompilationOptions());
        c.Equal("E2010", string.Join(" ", lists.Diagnostics.Select(d => d.Id)), "the bracketed lists' errors: " + string.Join("; ", lists.Diagnostics));
        var listTree = lists.Trees.First(t => t.Root == lists.MainUnit!.Syntax);
        var shapes = listTree.Root.DescendantNodes<ForInStatementSyntax>().Select(loop => lists.GetType(loop.Collection) is { } type
            ? type.TypeKind + (type.TypeKind == TypeKind.DynamicArray ? " of " + type.ElementType?.Name : "") : "-");
        c.Equal("DynamicArray of string, DynamicArray of Char, DynamicArray of AnsiString, Set, DynamicArray of Extended, DynamicArray of string, -",
            string.Join(", ", shapes), "the bracketed lists' types");
    }
}
