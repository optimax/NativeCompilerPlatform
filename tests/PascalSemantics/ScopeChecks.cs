// What names bind to (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): Delphi's lookup rules checked on the symbols
// the binder gives names, in programs compiled from memory: a local before a global, a with statement's fields before
// both, a method's class's members before the unit's, a unit-qualified name past a name of the program, the last unit of
// a uses clause before the first, an enumeration's member by itself and by its type; and the units' initialization order.
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class ScopeChecks
{
    const string Folder = @"C:\PascalSemantics\";

    public static void Run(Checks c)
    {
        InitializationOrder(c);
        Shadowing(c);
        WithBeforeGlobals(c);
        MembersBeforeGlobals(c);
        QualifiedNames(c);
        UsesOrder(c);
        ShortNames(c);
        WindowsNames(c);
        Enumerations(c);
    }

    static PascalCompilation Compile(Checks c, string what, params (string Name, string Text)[] files)
    {
        var sources = files.ToDictionary(f => Path.GetFullPath(Folder + f.Name), f => f.Text, StringComparer.OrdinalIgnoreCase);
        var compilation = PascalCompilation.Create(SourceText.From(files[0].Text, Folder + files[0].Name), new CompilationOptions
        {
            ReadFile = path => sources.TryGetValue(Path.GetFullPath(path), out var text) ? SourceText.From(text, path)
                : File.Exists(path) ? SourceText.From(File.ReadAllText(path), path) : null,
        });
        c.Check(compilation.Diagnostics.All(d => Checks.OfValueFlow(d.Id)), $"{what}: no diagnostics but the data flow's: " + string.Join("; ", compilation.Diagnostics));
        return compilation;
    }

    /// <summary>The symbols the identifiers named <paramref name="name"/> in statements are bound to, in source order, in the main file.</summary>
    static List<Symbol?> Bound(PascalCompilation compilation, string name)
    {
        var tree = compilation.Trees.First(t => t.Root == compilation.MainUnit!.Syntax);
        return tree.Root.DescendantNodes<IdentifierNameSyntax>()
            .Where(n => string.Equals(n.Identifier.ValueText, name, StringComparison.OrdinalIgnoreCase) && InStatement(n))
            .Select(compilation.GetSymbol).ToList();
    }

    static bool InStatement(SyntaxNode node)
    {
        for (var parent = node.Parent; parent is not null; parent = parent.Parent)
            if (parent is StatementSyntax) return true;
        return false;
    }

    static void InitializationOrder(Checks c)
    {
        var corpus = CorpusChecks.FindCorpus();
        if (corpus is null) return;
        var main = Path.Combine(corpus, "Correct", "Correct.dpr");
        var compilation = PascalCompilation.Create(SourceText.From(File.ReadAllText(main), main));
        c.Equal("System, Registry, Geometry, Correct", string.Join(", ", compilation.InitializationOrder.Select(u => u.Name)),
            "Correct's units initialize after the units their interfaces use (Geometry's uses Registry), System first");

        var order = Compile(c, "a program whose units use others",
            ("Main.dpr", "program Main; uses A, D; begin end."),
            ("A.pas", "unit A; interface uses B; implementation uses C; end."),
            ("B.pas", "unit B; interface implementation end."),
            ("C.pas", "unit C; interface uses B; implementation end."),
            ("D.pas", "unit D; interface uses C; implementation end."));
        c.Equal("System, B, C, A, D, Main", string.Join(", ", order.InitializationOrder.Select(u => u.Name)),
            "each unit initializes after those its interface and implementation use, in their order, each once");
    }

    static void Shadowing(Checks c)
    {
        var compilation = Compile(c, "a local and a global X",
            ("Main.dpr", """
                program Main;
                var X: Integer;
                procedure P;
                var X: string;
                begin
                  X := 'local';
                end;
                begin
                  X := 1;
                end.
                """));
        var bound = Bound(compilation, "X");
        c.Equal(2, bound.Count, "X is used twice");
        c.Check(bound[0] is VariableSymbol { VariableKind: VariableKind.Local, Type.Name: "string" }, "in P, X is P's local: " + bound[0]);
        c.Check(bound[1] is VariableSymbol { VariableKind: VariableKind.Global }, "in the main block, X is the global: " + bound[1]);
    }

    static void WithBeforeGlobals(Checks c)
    {
        var compilation = Compile(c, "a with statement over a record with a field X",
            ("Main.dpr", """
                program Main;
                type TPoint = record X: Integer; end;
                var P: TPoint; X: Integer;
                begin
                  with P do X := 1;
                  X := 2;
                end.
                """));
        var bound = Bound(compilation, "X");
        c.Check(bound.Count == 2 && bound[0] is FieldSymbol, "in the with statement, X is P's field: " + string.Join(", ", bound));
        c.Check(bound.Count == 2 && bound[1] is VariableSymbol, "after it, X is the global");
    }

    static void MembersBeforeGlobals(Checks c)
    {
        var compilation = Compile(c, "a class's field and a global of one name",
            ("Main.dpr", """
                program Main;
                type
                  TBase = class
                    Count: Integer;
                  end;
                  TCounter = class(TBase)
                    procedure Add;
                  end;
                var Count: Integer;
                procedure TCounter.Add;
                begin
                  Count := Count + 1;
                end;
                begin
                  Count := 0;
                end.
                """));
        var bound = Bound(compilation, "Count");
        c.Check(bound.Count == 3 && bound[0] is FieldSymbol && bound[1] is FieldSymbol, "in a method, Count is the inherited field: " + string.Join(", ", bound));
        c.Check(bound.Count == 3 && bound[2] is VariableSymbol, "in the main block, Count is the global");
    }

    static void QualifiedNames(Checks c)
    {
        var compilation = Compile(c, "a unit-qualified name",
            ("Main.dpr", """
                program Main;
                uses Shapes;
                var Origin: Integer;
                begin
                  Origin := 1;
                  Shapes.Origin := 2;
                end.
                """),
            ("Shapes.pas", "unit Shapes; interface var Origin: Integer; implementation end."));
        var bound = Bound(compilation, "Origin");
        c.Check(bound.Count == 2 && bound[0] is VariableSymbol { Container: UnitSymbol { Name: "Main" } }, "Origin alone is the program's: " + string.Join(", ", bound));
        c.Check(bound.Count == 2 && bound[1] is VariableSymbol { Container: UnitSymbol { Name: "Shapes" } }, "Shapes.Origin is the unit's");
        c.Check(Bound(compilation, "Shapes").LastOrDefault() is UnitSymbol { Name: "Shapes" }, "Shapes in Shapes.Origin is the unit");
    }

    static void UsesOrder(Checks c)
    {
        var compilation = Compile(c, "two units declaring one name",
            ("Main.dpr", "program Main; uses First, Second; begin Value := 1; end."),
            ("First.pas", "unit First; interface var Value: Integer; implementation end."),
            ("Second.pas", "unit Second; interface var Value: Integer; implementation end."));
        var bound = Bound(compilation, "Value");
        c.Check(bound.Count == 1 && bound[0] is VariableSymbol { Container: UnitSymbol { Name: "Second" } },
            "of two units declaring Value, the last in the uses clause wins: " + string.Join(", ", bound));
    }

    /// <summary>
    /// A uses clause's short names (TO-DO-PAS "Native Pascal: Units of One Name From Two Modules"): with uses First as F, F.Value
    /// is First's Value in that source and First.Value is no name (E2003); an unqualified name still follows the clause's
    /// order. A short name given twice is E2004, as is one that another unit of the clause is known by.
    /// </summary>
    static void ShortNames(Checks c)
    {
        (string, string) first = ("First.pas", "unit First; interface var Value: Integer; implementation end.");
        (string, string) second = ("Second.pas", "unit Second; interface var Value: Integer; implementation end.");
        var compilation = Compile(c, "two units given short names",
            ("Main.dpr", "program Main; uses First as F, Second as S; begin F.Value := 1; S.Value := 2; Value := 3; end."), first, second);
        var bound = Bound(compilation, "Value");
        c.Check(bound.Count == 3 && bound[0] is VariableSymbol { Container: UnitSymbol { Name: "First" } }, "F.Value is First's: " + string.Join(", ", bound));
        c.Check(bound.Count == 3 && bound[1] is VariableSymbol { Container: UnitSymbol { Name: "Second" } }, "S.Value is Second's");
        c.Check(bound.Count == 3 && bound[2] is VariableSymbol { Container: UnitSymbol { Name: "Second" } }, "Value alone is the last unit's, Second's");
        c.Check(Bound(compilation, "F").LastOrDefault() is UnitSymbol { Name: "First" }, "F in F.Value is the unit First");
        var sources = new[] { first, second }.ToDictionary(f => Path.GetFullPath(Folder + f.Item1), f => f.Item2, StringComparer.OrdinalIgnoreCase);
        foreach (var (what, main, error) in new[]
        {
            ("a short name given twice", "program Main; uses First as F, Second as F; begin end.", "E2004"),
            ("a short name that another unit of the clause is known by", "program Main; uses First, Second as First; begin end.", "E2004"),
            ("a unit's own name beside its short name", "program Main; uses First as F; begin First.Value := 1; end.", "E2003"),
        })
        {
            var refused = PascalCompilation.Create(SourceText.From(main, Folder + "Main.dpr"), new CompilationOptions
            {
                ReadFile = path => sources.TryGetValue(Path.GetFullPath(path), out var text) ? SourceText.From(text, path) : File.Exists(path) ? SourceText.From(File.ReadAllText(path), path) : null,
            });
            c.Check(refused.Diagnostics.Any(d => d.Id == error), $"{what}: {error}: " + string.Join("; ", refused.Diagnostics.Select(d => d.Id + " " + d.Message)));
        }
    }

    /// <summary>
    /// Winapi.Windows' names (TO-DO-PAS "Native Pascal: Winapi.Windows"), as in Delphi: of Windows and SysUtils, which both
    /// declare DeleteFile, the unit named last gives it; and System.Win.Registry's interface uses Windows, which does not make
    /// Windows' names a program's, so HKEY_CURRENT_USER without Windows in the uses clause is E2003.
    /// </summary>
    static void WindowsNames(Checks c)
    {
        var sysUtilsLast = Compile(c, "Windows, then SysUtils", ("Main.dpr", "program Main; uses Windows, SysUtils; begin DeleteFile('x'); end."));
        var bound = Bound(sysUtilsLast, "DeleteFile");
        c.Check(bound.Count == 1 && bound[0] is RoutineSymbol { Unit.Name: "System.SysUtils" }, "after Windows, SysUtils' DeleteFile: " + string.Join(", ", bound));
        var windowsLast = Compile(c, "SysUtils, then Windows", ("Main.dpr", "program Main; uses SysUtils, Windows; begin DeleteFile('x'); end."));
        bound = Bound(windowsLast, "DeleteFile");
        c.Check(bound.Count == 1 && bound[0] is RoutineSymbol { Unit.Name: "Winapi.Windows" }, "after SysUtils, Windows' DeleteFile: " + string.Join(", ", bound));
        var registryOnly = PascalCompilation.Create(SourceText.From("program Main; uses System.Win.Registry; var Key: NativeUInt; begin Key := HKEY_CURRENT_USER; end.",
            Folder + "Main.dpr"));
        c.Check(registryOnly.Diagnostics.Count == 1 && registryOnly.Diagnostics[0] is { Id: "E2003" } error && error.Message.Contains("HKEY_CURRENT_USER"),
            "HKEY_CURRENT_USER is Windows', not Registry's: " + string.Join("; ", registryOnly.Diagnostics));
    }

    static void Enumerations(Checks c)
    {
        var compilation = Compile(c, "an enumeration's member by itself and by its type",
            ("Main.dpr", """
                program Main;
                type TColor = (Red, Green);
                var C: TColor;
                begin
                  C := Red;
                  C := TColor.Green;
                end.
                """));
        c.Check(Bound(compilation, "Red").FirstOrDefault() is ConstantSymbol { Type.Name: "TColor", Value: 0L }, "Red is TColor's first member");
        c.Check(Bound(compilation, "Green").FirstOrDefault() is ConstantSymbol { Value: 1L }, "TColor.Green is its second");
    }
}
