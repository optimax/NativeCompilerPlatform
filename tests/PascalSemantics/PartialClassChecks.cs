// Multi-file partial units, partial classes, and partial methods (Documents\pascal\partial-classes-v1-draft.md):
// companion discovery, deterministic ordering, per-file uses scoping, strict private cross-part visibility,
// heritage/modifier/generic conflict diagnostics (NP0010..NP0013), and partial method rules (NP0014).
using NativePascal.Aster;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class PartialClassChecks
{
    public static void Run(Checks c)
    {
        CheckMultiFileDiscoveryAndOrdering(c);
        CheckPerFileUsesIsolation(c);
        CheckStandaloneAndSameFilePartial(c);
        CheckConflictDiagnostics(c);
        CheckPartialMethods(c);
    }

    static PascalCompilation CompileVirtual(string mainName, string mainText, Dictionary<string, string> files,
        IReadOnlyList<(string Path, string Text)>? additional = null, bool reverseEnum = false)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in files) map[Path.GetFullPath(k)] = v;
        var mainPath = Path.GetFullPath(mainName);
        map[mainPath] = mainText;
        var extraSources = new List<SourceText>();
        if (additional is not null)
        {
            foreach (var (p, t) in additional)
            {
                var full = Path.GetFullPath(p);
                map[full] = t;
                extraSources.Add(SourceText.From(t, full));
            }
        }
        return PascalCompilation.Create(SourceText.From(mainText, mainPath), new CompilationOptions
        {
            ReadFile = path => map.TryGetValue(Path.GetFullPath(path), out var text)
                ? SourceText.From(text, Path.GetFullPath(path))
                : File.Exists(path) ? SourceEncoding.Read(path) : null,
            EnumerateFiles = (folder, pattern) =>
            {
                var prefix = pattern.Replace("*.pas", "");
                var matches = map.Keys
                    .Where(k => string.Equals(Path.GetDirectoryName(k), Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase)
                        && Path.GetFileName(k).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                        && k.EndsWith(".pas", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (reverseEnum) matches.Reverse();
                return matches;
            },
            AdditionalSources = extraSources,
        });
    }

    static IReadOnlyList<AsterDiagnostic> Errors(PascalCompilation compilation) =>
        compilation.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error).ToList();

    static void CheckMultiFileDiscoveryAndOrdering(Checks c)
    {
        var dir = @"C:\PartialTest";
        var files = new Dictionary<string, string>
        {
            [Path.Combine(dir, "MainForm.pas")] = """
                partial unit MainForm;
                interface
                type
                  TBase = class
                  public
                    function Kind: Integer; virtual;
                  end;
                  TMainForm = partial class(TBase)
                  private
                    FUser: Integer;
                  public
                    function GetTotal: Integer;
                    function Kind: Integer; override;
                  end;
                implementation
                function TBase.Kind: Integer; begin Result := 1; end;
                function TMainForm.GetTotal: Integer;
                begin
                  Result := FUser + FDesigner + FExtra;
                end;
                function TMainForm.Kind: Integer; begin Result := 2; end;
                end.
                """,
            [Path.Combine(dir, "MainForm.Designer.pas")] = """
                partial unit MainForm;
                interface
                type
                  TMainForm = partial class
                  strict private
                    FDesigner: Integer;
                  public
                    procedure InitDesigner;
                  end;
                implementation
                procedure TMainForm.InitDesigner;
                begin
                  FDesigner := 10;
                end;
                end.
                """,
        };
        var extra = new (string, string)[]
        {
            // Explicit CLI companion from another folder, plus a duplicate of MainForm.Designer.pas to test deduplication.
            (Path.Combine(dir, "Extra", "MainForm.Events.pas"), """
                partial unit MainForm;
                interface
                type
                  TMainForm = partial class
                  strict private
                    FExtra: Integer;
                  public
                    procedure InitExtra;
                  end;
                implementation
                procedure TMainForm.InitExtra;
                begin
                  FExtra := 20;
                end;
                end.
                """),
            (Path.Combine(dir, "MainForm.Designer.pas"), files[Path.Combine(dir, "MainForm.Designer.pas")]),
        };
        var prog = """
            program App;
            uses MainForm;
            var F: TMainForm;
            begin
              F := TMainForm.Create;
              F.InitDesigner;
              F.InitExtra;
              WriteLn(F.GetTotal);
            end.
            """;

        var comp1 = CompileVirtual(Path.Combine(dir, "App.dpr"), prog, files, extra, reverseEnum: false);
        var comp2 = CompileVirtual(Path.Combine(dir, "App.dpr"), prog, files, extra, reverseEnum: true);
        c.Equal("", string.Join("; ", Errors(comp1)), "multi-file partial unit compiles with no errors (forward enum)");
        c.Equal("", string.Join("; ", Errors(comp2)), "multi-file partial unit compiles with no errors (reverse enum)");

        var unit1 = comp1.Units.First(u => u.Name == "MainForm");
        var unit2 = comp2.Units.First(u => u.Name == "MainForm");
        c.Equal(3, unit1.Parts.Count, "3 deduplicated parts discovered");
        c.Equal("MainForm.pas|MainForm.Designer.pas|MainForm.Events.pas",
            string.Join("|", unit1.Parts.Select(p => Path.GetFileName(p.Path))), "deterministic part order");
        c.Equal(string.Join("|", unit1.Parts.Select(p => Path.GetFileName(p.Path))),
            string.Join("|", unit2.Parts.Select(p => Path.GetFileName(p.Path))), "order independent of filesystem enumeration");

        var form1 = (TypeSymbol)unit1.Interface.Find("TMainForm")![0];
        var form2 = (TypeSymbol)unit2.Interface.Find("TMainForm")![0];
        c.Equal("FUser,FDesigner,FExtra", string.Join(",", form1.Fields.Select(f => f.Name)), "deterministic field order across parts");
        c.Equal(string.Join(",", form1.Fields.Select(f => f.Name)), string.Join(",", form2.Fields.Select(f => f.Name)), "identical field order regardless of enum order");
    }

    static void CheckPerFileUsesIsolation(Checks c)
    {
        var dir = @"C:\PartialUses";
        var files = new Dictionary<string, string>
        {
            [Path.Combine(dir, "UnitA.pas")] = "unit UnitA; interface type TA = Integer; implementation end.",
            [Path.Combine(dir, "UnitB.pas")] = "unit UnitB; interface type TB = Integer; implementation end.",
            [Path.Combine(dir, "FormU.pas")] = """
                partial unit FormU;
                interface
                uses UnitA;
                type
                  TFormU = partial class
                  public
                    FA: TA;
                  end;
                implementation
                end.
                """,
            [Path.Combine(dir, "FormU.Designer.pas")] = """
                partial unit FormU;
                interface
                uses UnitB;
                type
                  TFormU = partial class
                  public
                    FB: TB;
                    FBad: TA;
                  end;
                implementation
                end.
                """,
        };
        var comp = CompileVirtual(Path.Combine(dir, "App.dpr"), "program App; uses FormU; begin end.", files);
        var errs = Errors(comp);
        c.Check(errs.Any(d => d.Id == "E2003" && d.Message.Contains("'TA'")),
            "per-file uses isolation: Designer part does not see UnitA's TA (" + string.Join("; ", errs) + ")");
    }

    static void CheckStandaloneAndSameFilePartial(Checks c)
    {
        var dir = @"C:\PartialSolo";
        var solo = CompileVirtual(Path.Combine(dir, "Solo.pas"), """
            partial unit Solo;
            interface
            type
              TSolo = partial class
                X: Integer;
              end;
            implementation
            end.
            """, []);
        c.Equal("", string.Join("; ", Errors(solo)), "standalone partial unit with no companions is valid");

        var sameFile = CompileVirtual(Path.Combine(dir, "SameFile.dpr"), """
            program SameFile;
            type
              TPair = partial class
                A: Integer;
              end;
              TPair = partial class
                B: Integer;
                function Sum: Integer;
              end;
            function TPair.Sum: Integer; begin Result := A + B; end;
            var P: TPair;
            begin
              P := TPair.Create;
              P.A := 1; P.B := 2;
              WriteLn(P.Sum);
            end.
            """, []);
        c.Equal("", string.Join("; ", Errors(sameFile)), "same-file partial class across two declarations is valid");
    }

    static void CheckConflictDiagnostics(Checks c)
    {
        var dir = @"C:\PartialErr";

        // NP0010: mixing unit and partial unit
        var mixUnit = CompileVirtual(Path.Combine(dir, "App.dpr"), "program App; uses MixU; begin end.", new()
        {
            [Path.Combine(dir, "MixU.pas")] = "unit MixU; interface implementation end.",
            [Path.Combine(dir, "MixU.Extra.pas")] = "partial unit MixU; interface implementation end.",
        });
        c.Check(Errors(mixUnit).Any(d => d.Id == "NP0010"), "NP0010 when mixing unit and partial unit");

        // NP0010: mixing partial class and non-partial class
        var mixClass = CompileVirtual(Path.Combine(dir, "App.dpr"), "program App; uses MixC; begin end.", new()
        {
            [Path.Combine(dir, "MixC.pas")] = "partial unit MixC; interface type TBad = partial class X: Integer; end; implementation end.",
            [Path.Combine(dir, "MixC.Part2.pas")] = "partial unit MixC; interface type TBad = class Y: Integer; end; implementation end.",
        });
        c.Check(Errors(mixClass).Any(d => d.Id == "NP0010"), "NP0010 when mixing partial class and non-partial class");

        // NP0011: conflicting explicit base classes
        var baseConflict = CompileVirtual(Path.Combine(dir, "App.dpr"), "program App; uses BaseU; begin end.", new()
        {
            [Path.Combine(dir, "BaseU.pas")] = """
                partial unit BaseU;
                interface
                type
                  TBaseA = class end;
                  TBaseB = class end;
                  TSub = partial class(TBaseA) end;
                implementation
                end.
                """,
            [Path.Combine(dir, "BaseU.Part2.pas")] = """
                partial unit BaseU;
                interface
                type
                  TSub = partial class(TBaseB) end;
                implementation
                end.
                """,
        });
        c.Check(Errors(baseConflict).Any(d => d.Id == "NP0011"), "NP0011 on conflicting base classes");

        // NP0012: sealed on one part + abstract on another part
        var sealedAbstract = CompileVirtual(Path.Combine(dir, "App.dpr"), "program App; uses ModU; begin end.", new()
        {
            [Path.Combine(dir, "ModU.pas")] = "partial unit ModU; interface type TM = partial class sealed end; implementation end.",
            [Path.Combine(dir, "ModU.Part2.pas")] = "partial unit ModU; interface type TM = partial class abstract end; implementation end.",
        });
        c.Check(Errors(sealedAbstract).Any(d => d.Id == "NP0012"), "NP0012 on cross-part sealed + abstract");

        // NP0013: mismatched generic parameter names and constraints
        var genName = CompileVirtual(Path.Combine(dir, "App.dpr"), "program App; uses GenU; begin end.", new()
        {
            [Path.Combine(dir, "GenU.pas")] = "partial unit GenU; interface type TBox<T: class> = partial class end; implementation end.",
            [Path.Combine(dir, "GenU.Part2.pas")] = "partial unit GenU; interface type TBox<U> = partial class end; implementation end.",
        });
        c.Check(Errors(genName).Any(d => d.Id == "NP0013"), "NP0013 on mismatched generic parameter name");

        var genConstraint = CompileVirtual(Path.Combine(dir, "App.dpr"), "program App; uses GenC; begin end.", new()
        {
            [Path.Combine(dir, "GenC.pas")] = "partial unit GenC; interface type TBox<T: class> = partial class end; implementation end.",
            [Path.Combine(dir, "GenC.Part2.pas")] = "partial unit GenC; interface type TBox<T: record> = partial class end; implementation end.",
        });
        c.Check(Errors(genConstraint).Any(d => d.Id == "NP0013"), "NP0013 on conflicting generic constraints");

        // Duplicate field (E2004), duplicate class constructor (E2004), cross-part E2065
        var dupAndMissing = CompileVirtual(Path.Combine(dir, "App.dpr"), "program App; uses DupU; begin end.", new()
        {
            [Path.Combine(dir, "DupU.pas")] = """
                partial unit DupU;
                interface
                type
                  TDup = partial class
                    FVal: Integer;
                    class constructor Create;
                    procedure MissingBody;
                  end;
                implementation
                class constructor TDup.Create; begin end;
                end.
                """,
            [Path.Combine(dir, "DupU.Part2.pas")] = """
                partial unit DupU;
                interface
                type
                  TDup = partial class
                    FVal: Integer;
                    class constructor Create;
                  end;
                implementation
                end.
                """,
        });
        var dupErrs = Errors(dupAndMissing);
        c.Check(dupErrs.Count(d => d.Id == "E2004") >= 2, "E2004 for duplicate field and class constructor across parts");
        c.Check(dupErrs.Any(d => d.Id == "E2065" && d.Message.Contains("TDup.MissingBody")), "E2065 for unsatisfied method across parts");
    }

    static void CheckPartialMethods(Checks c)
    {
        var dir = @"C:\PartialMethod";

        // Valid: unimplemented partial method (no E2065), implemented partial method (with duplicate declaration), @Implemented OK.
        var ok = CompileVirtual(Path.Combine(dir, "App.dpr"), """
            program App;
            uses Hooks;
            type TNotify = procedure of object;
            var H: THooks; P: TNotify;
            begin
              H := THooks.Create;
              H.OnCreated;
              H.OnOptional(123);
              P := H.OnCreated;
              P();
            end.
            """, new()
        {
            [Path.Combine(dir, "Hooks.pas")] = """
                partial unit Hooks;
                interface
                type
                  THooks = partial class
                  public
                    partial procedure OnCreated;
                  end;
                implementation
                partial procedure THooks.OnCreated;
                begin
                  WriteLn('created');
                end;
                end.
                """,
            [Path.Combine(dir, "Hooks.Designer.pas")] = """
                partial unit Hooks;
                interface
                type
                  THooks = partial class
                  public
                    partial procedure OnCreated;
                    partial procedure OnOptional(X: Integer);
                  end;
                implementation
                end.
                """,
        });
        c.Equal("", string.Join("; ", Errors(ok)), "valid partial methods compile without E2065 or NP0014");

        // Invalid partial methods: function, out param, virtual, outside partial class, @Unimplemented
        var bad = CompileVirtual(Path.Combine(dir, "Bad.dpr"), """
            program Bad;
            type
              TProc = procedure of object;
              TRegular = class
                partial procedure InRegular;
              end;
              TBadPartial = partial class
                partial function BadFunc: Integer;
                partial procedure BadOut(out X: Integer);
                partial procedure BadVirt; virtual;
                partial procedure NeverImpl;
                procedure NotPartial;
              end;
            partial procedure BadTopLevel; begin end;
            partial procedure TBadPartial.NotPartial; begin end;
            var B: TBadPartial; P: TProc; Ptr: Pointer;
            begin
              B := TBadPartial.Create;
              P := B.NeverImpl;
              Ptr := @TBadPartial.NeverImpl;
            end.
            """, []);
        var np14 = Errors(bad).Where(d => d.Id == "NP0014").ToList();
        c.Check(np14.Count >= 7, $"expected at least 7 NP0014 diagnostics, got {np14.Count}: " + string.Join("; ", np14));
    }
}
