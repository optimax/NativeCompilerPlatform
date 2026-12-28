// NP0009 (TO-DO-PAS "Native Pascal: A Warning Where a Class Lists Again an Interface Its Ancestor Implements"): a warning of
// Native Pascal's own where a class lists a COM interface that an ancestor lists, whose pointer the class shares where
// Delphi gives it one of its own (the Language Reference's section 3.5, item 5). dcc64 37.0 gives no diagnostic there, so
// the corpus, which holds dcc64's lines, has none of it: this program, compiled from memory, holds dcc64 37.0's two lines
// (its E2003s, probed) and NP0009 at each COM interface listed again, at the interface, naming the nearest ancestor that
// lists it; none for a Native Pascal interface listed again, for one only an ancestor's interface descends from, for a
// generic class's instance, or under {$WARNINGS OFF}. NP0009 leaves dcc64's flood control as it was (Binder's Flood).
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;

namespace PascalSemantics;

static class ComListedAgainChecks
{
    const string Program = """
        program Relisted;
        type
          IOCom = interface(IUnknown)
            ['{6B1C2C41-9E0B-4D0C-9A57-1F7B7E2A4C21}']
            function Value: Integer; stdcall;
          end;
          IOCom2 = interface(IOCom)
            ['{6B1C2C41-9E0B-4D0C-9A57-1F7B7E2A4C22}']
            function Other: Integer; stdcall;
          end;
          IPas = interface
            ['{6B1C2C41-9E0B-4D0C-9A57-1F7B7E2A4C23}']
            function Name: string;
          end;
          TBase = class(TInterfacedObject, IOCom, IPas)
            function Value: Integer; stdcall;
            function Name: string;
          end;
          TDerived = class(TBase, IOCom)
          end;
          TDerivedPas = class(TBase, IPas)
          end;
          TDerivedBoth = class(TBase, IPas, IOCom)
          end;
          TDeeper = class(TDerived)
          end;
          TDeepest = class(TDeeper, IOCom)
          end;
          TBase2 = class(TInterfacedObject, IOCom2)
            function Value: Integer; stdcall;
            function Other: Integer; stdcall;
          end;
          TDerived2 = class(TBase2, IOCom)
          end;
          TGen<T> = class(TBase, IOCom)
          end;
          TAfter = class(TBase, IOCom, IMissing)
          end;
          TBefore = class(TBase, IGone, IOCom)
          end;
        {$WARNINGS OFF}
          TQuiet = class(TBase, IOCom)
          end;
        {$WARNINGS ON}
        function TBase.Value: Integer; begin Result := 1; end;
        function TBase.Name: string; begin Result := ''; end;
        function TBase2.Value: Integer; begin Result := 2; end;
        function TBase2.Other: Integer; begin Result := 3; end;
        var
          G: TGen<Integer>;
        begin
          G := nil;
          WriteLn(G = nil);
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Relisted.dpr"), new CompilationOptions());
        var found = compilation.Diagnostics.Where(d => !Checks.OfValueFlow(d.Id)).ToList();
        string Place(int line, int column, string id) => $"({line},{column}) {id}";
        var actual = string.Join(" ", found.Select(d => Place(d.Location.Line + 1, d.Location.Character + 1, d.Id)));
        // TDerived, TDerivedBoth (at IOCom, not IPas), TDeepest (naming TDerived), TGen<T> once; TAfter's NP0009 before
        // dcc64's E2003 for IMissing and TBefore's after its E2003 for IGone, dcc64's two lines (37 and 39) both there.
        string[] expected =
        [
            Place(19, 27, "NP0009"), Place(23, 37, "NP0009"), Place(27, 29, "NP0009"), Place(35, 26, "NP0009"),
            Place(37, 25, "NP0009"), Place(37, 32, "E2003"), Place(39, 26, "E2003"), Place(39, 33, "NP0009"),
        ];
        c.Equal(string.Join(" ", expected), actual, "Relisted.dpr's diagnostics: " + string.Join("; ", found));
        c.Check(found.All(d => d.Id != "NP0009" || d.Severity == NativePascal.Aster.DiagnosticSeverity.Warning), "NP0009 is a warning");
        c.Equal("Interface 'IOCom' already implemented by 'TDerived': 'TDeepest' shares its COM pointer, where Delphi gives it one of its own",
            found.Count > 2 ? found[2].Message : "", "NP0009's message names the interface, the nearest ancestor that lists it and the class");
    }
}
