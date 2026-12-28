// C#'s namespaces as units (TO-DO-PAS "Native Pascal: C#'s Namespaces as Units"; Documents/architecture/pascal-csharp-across-
// draft.md, section 8.3), against declarations made by hand as ncs writes a C# library's and the core's (Nlib.Write with
// NlibDeclarations): Pascal's units first; a namespace no Pascal unit has a unit of its name (uses System.IO); a qualified name
// going on into C#'s namespace where Pascal's unit has no member of the name (System.Console.WriteLine), and reaching a
// namespace without a uses clause; a module's name in front reaching a C# name a Pascal one hides (NativeCore.System.Math.Sqrt,
// uses NativeCore.System.Threading), that module's namespace alone; as giving one a short name; one namespace of several
// libraries one unit of all their types; and a name two modules declare in one namespace NP0004 where a source names it alone,
// naming both modules.
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster;
using NativePascal.Aster.Text;
using NativePascal.Frontend;
using NativePascal.Frontend.Binding;

namespace PascalSemantics;

static class CSharpNamespaceChecks
{
    const string CSharp = "native-csharp";
    const NlibModifiers None = NlibModifiers.None, Static = NlibModifiers.Static, Virtual = NlibModifiers.Virtual,
        StaticClassModifiers = NlibModifiers.Static | NlibModifiers.Abstract | NlibModifiers.Sealed;

    static NlibParameter P(string name, HType type) => new(name, type, NlibPassing.Value);

    static NlibMember Method(string type, string name, HType result, NlibModifiers modifiers, params NlibParameter[] parameters) =>
        new(NlibMemberKind.Method, name, $"{type}.{name}({string.Join(",", parameters.Select(p => p.Type.ToString()))})", modifiers, result) { Parameters = [.. parameters] };

    static NlibMember Constructor(string type, params NlibParameter[] parameters) =>
        new(NlibMemberKind.Constructor, ".ctor", $"{type}..ctor({string.Join(",", parameters.Select(p => p.Type.ToString()))})", None, HType.Void) { Parameters = [.. parameters] };

    static NlibType StaticClass(string space, string name, params NlibMember[] members) =>
        new(NlibTypeKind.Class, space, name, space + "." + name, StaticClassModifiers) { Members = [.. members] };

    public static void Run(Checks c)
    {
        var folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "csharp-namespaces")).FullName;
        DeclaredLibrary Library(string name, string module, ImmutableArray<NlibType> types)
        {
            var manifest = new NlibManifest { Name = name, Version = "1.0", LanguageId = CSharp, Dependencies = [new("compiler", new string('a', 64))] };
            NlibSection[] sections =
            [
                new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(types)),
                new(Nlib.View, CSharp, [0xFF, 0xFE, 0xFD]),
                new("lowering", CSharp, [0xFF, 0xFE, 0xFD]),
                new(Nlib.Code, Nlib.Platform, HnirBinary.Write(new Module(name, CSharp, Verifier.PlatformContract, [], [], [], [], []))),
            ];
            var path = Path.Combine(folder, name + ".nlib");
            File.WriteAllBytes(path, Nlib.Write(manifest, sections).Bytes);
            var declared = UnitLibrary.Read(path).Declared!;
            declared.Module = module;
            return declared;
        }
        var text = HType.String;

        // The core: System's root, String and Int32 by the HNIR types of their values, Console and Math (a name Pascal's
        // System.Math unit has, as a namespace and a unit's name), a type in System.IO, which no Pascal unit has, in
        // System.Threading, which Pascal's run-time library has, and in a namespace of two names, Microsoft.Win32, of no type in
        // Microsoft.
        var core = Library("NativeCore", "NativeCore",
        [
            new(NlibTypeKind.Class, "System", "Object", "object", None) { Members = [Constructor("System.Object"), Method("System.Object", "ToString", text, Virtual)] },
            new(NlibTypeKind.Class, "System", "String", "System.String", NlibModifiers.Sealed) { Underlying = text },
            new(NlibTypeKind.Struct, "System", "Int32", "System.Int32", NlibModifiers.ReadOnly) { Underlying = HType.I32 },
            StaticClass("System", "Console", Method("System.Console", "WriteLine", HType.Void, Static, P("value", text))),
            StaticClass("System", "Math", Method("System.Math", "Sqrt", HType.F64, Static, P("d", HType.F64))),
            StaticClass("System.IO", "File", Method("System.IO.File", "Exists", HType.Bool, Static, P("path", text))),
            StaticClass("System.Threading", "Thread", Method("System.Threading.Thread", "Sleep", HType.Void, Static, P("millisecondsTimeout", HType.I32))),
            StaticClass("Microsoft.Win32", "Registry", Method("Microsoft.Win32.Registry", "GetValue", text, Static, P("name", text))),
        ]);
        // A C# library of its own namespace, and one of the module Extra whose type is in the core's System.
        var shapes = Library("Shapes", "Shapes",
        [
            new(NlibTypeKind.Class, "Shapes", "Circle", "Shapes.Circle", None)
                { Members = [Constructor("Shapes.Circle", P("radius", HType.F64)), Method("Shapes.Circle", "Area", HType.F64, Virtual)] },
        ]);
        var extra = Library("ExtraLib", "Extra", [StaticClass("System", "Gadget", Method("System.Gadget", "Make", HType.I32, Static))]);
        // Two modules' libraries of one namespace, each declaring Shape (of one HNIR name) and a type of its own.
        var vendorA = Library("SharedA", "VendorA",
        [
            new(NlibTypeKind.Class, "Shared", "Shape", "Shared.Shape", None) { Members = [Constructor("Shared.Shape"), Method("Shared.Shape", "Area", HType.F64, Virtual)] },
            StaticClass("Shared", "OnlyA", Method("Shared.OnlyA", "Value", HType.I32, Static)),
        ]);
        var vendorB = Library("SharedB", "VendorB",
        [
            new(NlibTypeKind.Class, "Shared", "Shape", "Shared.Shape", None) { Members = [Constructor("Shared.Shape"), Method("Shared.Shape", "Side", HType.F64, Virtual)] },
            StaticClass("Shared", "OnlyB", Method("Shared.OnlyB", "Value", HType.I32, Static)),
        ]);
        var options = new CompilationOptions { DeclaredLibraries = [core, shapes, extra, vendorA, vendorB] };
        PascalCompilation Compiled(string name, string source) => PascalCompilation.Create(SourceText.From(source, Path.Combine(folder, name + ".dpr")), options);
        static string Errors(PascalCompilation compilation) => string.Join("\n", compilation.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error)
            .Select(d => $"{d.Id} {d.Source.GetLinePosition(d.Span.Start).Line + 1}: {d.Message}"));
        void Expect(string what, string name, string source, params string[] expected) => c.Equal(string.Join("\n", expected), Errors(Compiled(name, source)), what);

        // A namespace no Pascal unit has is a unit of its name; as gives one a short name; and names are found in it as in a
        // Pascal unit's interface, its types' members through them.
        var usesNamespaces = Compiled("UsesNamespaces", """
            program UsesNamespaces;
            uses System.IO, Shapes, Microsoft.Win32 as Reg;
            var C: Circle; B: Boolean; S: string; D: Double;
            begin
              B := &File.Exists('x');
              C := Circle.Create(1.0);
              D := C.Area;
              S := Reg.Registry.GetValue('k') + Microsoft.Win32.Registry.GetValue('k');
            end.
            """);
        c.Equal("", Errors(usesNamespaces), "a uses clause names a C# namespace no Pascal unit has, and gives one a short name with as");
        var ioView = usesNamespaces.ViewOf("System.IO");
        var file = ioView?.Unit.Interface.Find("File")?.OfType<NativePascal.Frontend.Symbols.TypeSymbol>().FirstOrDefault();
        c.Equal("System.IO.File.Exists(string)", file?.Members?.Find("Exists")?.Select(ioView!.HnirName).FirstOrDefault(),
            "the namespace's unit is its view, whose routine is named by its HNIR name");

        // A qualified name reaches a namespace without a uses clause, and goes on from Pascal's System into C#'s where Pascal's
        // System has no member of the name (Console, Object); a module's name in front reaches its namespace (Extra.System).
        Expect("qualified names reach C#'s namespaces without a uses clause, and go on from Pascal's System into C#'s", "Qualified", """
            program Qualified;
            var B: Boolean; D: Double; I: Integer; O: System.&Object; C: Shapes.Circle;
            begin
              System.Console.WriteLine('Hi');
              B := System.IO.&File.Exists('x');
              D := NativeCore.System.Math.Sqrt(2.0);
              C := Shapes.Circle.Create(2.0);
              I := System.Gadget.Make + Extra.System.Gadget.Make;
              Microsoft.Win32.Registry.GetValue('k');
              O := C;
            end.
            """);

        // Pascal's own names win: a uses clause of System.Math and System.Threading takes Pascal's units, a module's name in
        // front takes C#'s namespace, with as its short name, and C#'s Math through its module beside Pascal's System.Math.
        Expect("Pascal's units first; C#'s with its module's name in front, with as", "PascalFirst", """
            program PascalFirst;
            uses System.Math, System.Threading, NativeCore.System.Threading as Tasks;
            var D: Double;
            begin
              D := Max(1.0, 2.0) + NativeCore.System.Math.Sqrt(2.0);
              Tasks.Thread.Sleep(1);
              NativeCore.System.Threading.Thread.Sleep(1);
              Thread.Sleep(1);
            end.
            """);
        Expect("a uses clause of System.Threading is Pascal's unit, whose missing names a qualified name finds in C#'s namespace", "PascalWins", """
            program PascalWins;
            uses System.Threading;
            begin
              System.Threading.Thread.Sleep(1);
              Thread.Sleep(1);
            end.
            """, "E2003 5: Undeclared identifier: 'Thread'");
        Expect("a namespace a Pascal unit of the build is named as is not C#'s by that name, used or not", "PascalNamed", """
            program PascalNamed;
            begin
              System.Threading.Thread.Sleep(1);
            end.
            """, "E2003 3: Undeclared identifier: 'Threading'");

        // A module's name in front names that module's namespace alone; a namespace is a unit by its own name, not after a unit
        // scope name; a namespace and its module's form are one unit in a uses clause.
        Expect("a module's name in front names that module's namespace alone", "ModuleAlone", """
            program ModuleAlone;
            var I: Integer;
            begin
              I := Extra.System.Gadget.Make;
              Extra.System.Console.WriteLine('x');
              I := NativeCore.System.Gadget.Make;
            end.
            """, "E2003 5: Undeclared identifier: 'Console'", "E2003 6: Undeclared identifier: 'Gadget'");
        // The core's String and Int32, Pascal's own types (TO-DO-PAS "Native Pascal: The Core's Int32 and String Named in a Pascal
        // Program"), through the unit of a module's types alone, System being of two modules' (PascalCompilation.Reaching), and
        // through Pascal's System going on into C#'s: each by its name in the view, not by its type's own.
        var moduleAliases = Compiled("ModuleAliases", """
            program ModuleAliases;
            var N: NativeCore.System.Int32; T: NativeCore.System.&String; S: System.&String; I: Integer;
            begin
              N := Extra.System.Gadget.Make;
              T := 'a';
              S := T;
              I := N;
            end.
            """);
        c.Equal("", Errors(moduleAliases), "the core's Int32 and String with its module's name in front, of a namespace of two modules");
        NativePascal.Frontend.Symbols.TypeSymbol? AliasedType(string name) =>
            ((moduleAliases.MainUnit?.Implementation.Find(name) ?? moduleAliases.MainUnit?.Interface.Find(name))?.FirstOrDefault() as NativePascal.Frontend.Symbols.VariableSymbol)?.Type;
        NativePascal.Frontend.Symbols.TypeSymbol? PascalType(string name) => moduleAliases.System.Interface.Find(name)?.OfType<NativePascal.Frontend.Symbols.TypeSymbol>().FirstOrDefault();
        c.Check(AliasedType("N") is { } integer && integer == PascalType("Integer") && AliasedType("T") is { } unicode && unicode == PascalType("string")
            && AliasedType("S") == unicode, "NativeCore.System.Int32 is Pascal's Integer, NativeCore.System.&String and System.&String Pascal's string");
        Expect("a name of Pascal's type in a module's unit is the view's name alone", "ModuleAliasName", """
            program ModuleAliasName;
            var I: NativeCore.System.Integer;
            begin
            end.
            """, "E2003 2: Undeclared identifier: 'Integer'");
        Expect("a namespace is not found after a unit scope name", "ScopeName", "program ScopeName;\nuses IO;\nbegin\nend.", "F2613 2: Unit 'IO' not found.");
        Expect("a namespace and its module's form are one unit", "Twice", "program Twice;\nuses System.IO, NativeCore.System.IO;\nbegin\nend.",
            "E2004 2: Identifier redeclared: 'NativeCore.System.IO'");

        // One namespace of two modules' libraries: one unit of all their types; a name both declare is NP0004 named alone,
        // naming both modules, each module's reached with its name in front (the second's not usable yet: one HNIR name).
        Expect("a name two modules declare in one namespace, named alone, is NP0004 naming both", "TwoModules", """
            program TwoModules;
            uses Shared;
            var S: Shape; A: VendorA.Shared.Shape; B: VendorB.Shared.Shape; I: Integer; D: Double;
            begin
              I := OnlyA.Value + OnlyB.Value;
              D := A.Area;
              I := VendorA.Shared.OnlyB.Value;
            end.
            """,
            "NP0004 3: 'Shared.Shape' is in more than one module (VendorA, VendorB): name it with its module in front",
            "NP0007 3: 'VendorB.Shared.Shape' is not usable in Native Pascal yet: a type that VendorA declares in Shared too, of one HNIR name, and the view declares VendorA's",
            "E2003 7: Undeclared identifier: 'OnlyB'");
        // A module's namespace in a uses clause with a short name: its own types, the name both declare its own module's, which
        // the uses clause's last unit gives a bare name.
        Expect("a module's namespace named in a uses clause with as", "TwoModulesAs", """
            program TwoModulesAs;
            uses Shared, VendorA.Shared as SA;
            var S: Shape; X: SA.Shape; I: Integer; D: Double;
            begin
              I := OnlyA.Value + OnlyB.Value + SA.OnlyA.Value;
              D := S.Area + X.Area;
              I := SA.OnlyB.Value;
            end.
            """, "E2003 7: Undeclared identifier: 'OnlyB'");
        Expect("a name two modules declare, named through its namespace, is NP0004", "TwoModulesQualified", """
            program TwoModulesQualified;
            var P: Shared.Shape;
            begin
              if Shared.Shape.Create = nil then ;
            end.
            """,
            "NP0004 2: 'Shared.Shape' is in more than one module (VendorA, VendorB): name it with its module in front",
            "NP0004 4: 'Shared.Shape' is in more than one module (VendorA, VendorB): name it with its module in front");
    }
}
