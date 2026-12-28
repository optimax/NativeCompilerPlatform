// Helpers (TO-DO-PAS "Native Pascal: Helpers"): a helper is in scope where its unit is (SysUtils' helpers of string and
// Integer only where a program uses SysUtils); of the helpers in scope that extend a type the nearest alone applies, with
// the helpers it descends from, as dcc64 37.0 applies them (TO-DO-PAS "Native Pascal: Two Class Helpers of One Class in
// Scope"); a helper's member is found before its type's own of that name and a class's helper before its ancestor's, and a
// member only a farther helper of the type gives is E2003. Programs compiled from memory, checked against dcc64 37.0's
// probes; the corpus's HelperScope has a helper out of scope, in a unit only a used unit uses.
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class HelperChecks
{
    const string Program = """
        program Helped;
        uses SysUtils;
        type
          TBase = class function Name: string; end;
          TDerived = class(TBase) end;
          TBaseHelper = class helper for TBase function Name: string; function Kind: string; end;
          TDerivedHelper = class helper for TDerived function Kind: string; end;
          TLaterHelper = class helper(TDerivedHelper) for TDerived function Kind: string; end;
          TOne = class helper for TDerived procedure Pick(I: Integer); overload; end;
          TTwo = class helper for TDerived procedure Pick(const S: string); overload; end;
          TThree = class helper(TDerivedHelper) for TDerived procedure Other; end;
        function TBase.Name: string; begin Result := ''; end;
        function TBaseHelper.Name: string; begin Result := ''; end;
        function TBaseHelper.Kind: string; begin Result := ''; end;
        function TDerivedHelper.Kind: string; begin Result := ''; end;
        function TLaterHelper.Kind: string; begin Result := ''; end;
        procedure TOne.Pick(I: Integer); begin end;
        procedure TTwo.Pick(const S: string); begin end;
        procedure TThree.Other; begin end;
        var B: TBase; D: TDerived; S: string; N: Integer;
        begin
          B.Name; B.Kind; D.Kind; D.Name; D.Other;
          S.ToUpper; N.ToString; Integer.Parse('1');
        end.
        """;

    const string Errors = """
        program Unhelped;
        type
          TFoo = class end;
          TFirst = class helper for TFoo procedure Go; function GetP: Integer; property P: Integer read GetP; procedure Extra; procedure Pick(I: Integer); overload; end;
          TSecond = class helper for TFoo procedure Go; function GetP: Integer; property P: Integer read GetP; procedure Pick(const S: string); overload; end;
        procedure TFirst.Go; begin end;
        procedure TSecond.Go; begin end;
        function TFirst.GetP: Integer; begin Result := 1; end;
        function TSecond.GetP: Integer; begin Result := 2; end;
        procedure TFirst.Extra; begin end;
        procedure TFirst.Pick(I: Integer); begin end;
        procedure TSecond.Pick(const S: string); begin end;
        var F: TFoo; S: string; N: Integer;
        begin
          F.Go;
          N := F.P;
          F.Extra;
          F.Pick(1);
          F.Pick('a');
          S.ToUpper;
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Helped.dpr"), new CompilationOptions());
        c.Check(compilation.Diagnostics.All(d => Checks.OfValueFlow(d.Id)), "Helped.dpr: no diagnostics but the data flow's: " + string.Join("; ", compilation.Diagnostics));
        var tree = compilation.Trees.First(t => t.Root == compilation.MainUnit!.Syntax);
        var accesses = tree.Root.DescendantNodes<MemberAccessExpressionSyntax>().ToList();
        string? OwnerAt(int index) => index < accesses.Count && compilation.GetSymbol(accesses[index].Name) is { Container: TypeSymbol owner } ? owner.Name : null;
        // TThree, the nearest helper of TDerived, gives Other and, through TDerivedHelper it descends from, Kind (not TLaterHelper's,
        // a farther helper's); it has no Name, which is TBase's nearest helper's, as dcc64 37.0 calls them.
        string[] owners = ["TBaseHelper", "TBaseHelper", "TDerivedHelper", "TBaseHelper", "TThree", "TStringHelper", "TIntegerHelper", "TIntegerHelper"];
        c.Equal(owners.Length, accesses.Count, "the member accesses");
        for (int i = 0; i < owners.Length; i++) c.Equal(owners[i], OwnerAt(i), "the member " + (i < accesses.Count ? accesses[i].ToString() : i.ToString()) + " is its helper's");

        var errors = PascalCompilation.Create(SourceText.From(Errors, @"C:\PascalSemantics\Unhelped.dpr"), new CompilationOptions());
        // F.Go, F.P and F.Pick('a'): the nearer helper's, TSecond's, as dcc64 37.0 takes them; F.Extra, which TFirst alone has,
        // E2003, and F.Pick(1), which only TFirst's Pick takes, E2250 (TO-DO-PAS "Native Pascal: Two Class Helpers of One Class
        // in Scope"); S.ToUpper: SysUtils, whose helper it is, is not used (E2671, as dcc64 37.0 reports it;
        // Binder.MemberlessValue).
        c.Equal("E2003 E2250 E2671", string.Join(" ", errors.Diagnostics.Select(d => d.Id)), "the helpers' errors, in order: " + string.Join("; ", errors.Diagnostics));
        var errorTree = errors.Trees.First(t => t.Root == errors.MainUnit!.Syntax);
        var errorAccesses = errorTree.Root.DescendantNodes<MemberAccessExpressionSyntax>().ToList();
        string? ErrorOwnerAt(int index) => index < errorAccesses.Count && errors.GetSymbol(errorAccesses[index].Name) is { Container: TypeSymbol owner } ? owner.Name : null;
        c.Equal("TSecond", ErrorOwnerAt(0), "F.Go is the nearer helper's");
        c.Equal("TSecond", ErrorOwnerAt(1), "F.P is the nearer helper's");
        c.Equal("TSecond", ErrorOwnerAt(4), "F.Pick('a') is the nearer helper's");
    }
}
