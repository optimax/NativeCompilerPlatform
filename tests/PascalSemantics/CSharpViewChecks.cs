// The Pascal view of a C# library (TO-DO-PAS "Native Pascal: The Pascal View of a C# Library"; Documents/architecture/
// pascal-csharp-across-draft.md, sections 8.2 and 8.9), against declarations made by hand as ncs writes a C# library's and the
// core's (Nlib.Write with NlibDeclarations, read back by UnitLibrary.Read): each namespace's generated unit, its text, its
// symbols' HNIR names and its bases, and NP0007 at each use of what Pascal cannot use, through small programs whose uses
// clause names the namespace, found by the binder's lookup (TO-DO-PAS "Native Pascal: C#'s Namespaces as Units"), and, for
// the core's System, which Pascal's System hides, through the view's symbols and through Pascal source that names it with
// its module's name in front (NativeCore.System).
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster;
using NativePascal.Aster.Text;
using NativePascal.Frontend;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class CSharpViewChecks
{
    const string CSharp = "native-csharp";
    const NlibModifiers None = NlibModifiers.None, Static = NlibModifiers.Static, Abstract = NlibModifiers.Abstract, Virtual = NlibModifiers.Virtual,
        Override = NlibModifiers.Override, Sealed = NlibModifiers.Sealed, ReadOnly = NlibModifiers.ReadOnly;

    static NlibParameter P(string name, HType type, NlibPassing passing = NlibPassing.Value) => new(name, type, passing);

    static string Signature(NlibParameter[] parameters) => string.Join(",", parameters.Select(p => p.Type.ToString()));

    static NlibMember Method(string type, string name, HType result, NlibModifiers modifiers, params NlibParameter[] parameters) =>
        new(NlibMemberKind.Method, name, $"{type}.{name}({Signature(parameters)})", modifiers, result) { Parameters = [.. parameters] };

    static NlibMember Constructor(string type, params NlibParameter[] parameters) =>
        new(NlibMemberKind.Constructor, ".ctor", $"{type}..ctor({Signature(parameters)})", None, HType.Void) { Parameters = [.. parameters] };

    static NlibMember Field(string name, HType type, NlibModifiers modifiers = NlibModifiers.None, string? hnir = null) =>
        new(NlibMemberKind.Field, name, hnir ?? name, modifiers, type);

    static NlibMember Property(string type, string name, HType propertyType, bool set, NlibModifiers modifiers = NlibModifiers.None) =>
        new(NlibMemberKind.Property, name, "", modifiers, propertyType) { Accessors = [$"{type}.get_{name}()", set ? $"{type}.set_{name}({propertyType})" : ""] };

    static NlibMember Constant(string name, HType type, object value) => new(NlibMemberKind.Constant, name, "", Static, type) { Value = value };

    public static void Run(Checks c)
    {
        var folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "csharp-views")).FullName;
        NlibSection[] Rest(string name) =>
        [
            new(Nlib.View, CSharp, [0xFF, 0xFE, 0xFD]),
            new("lowering", CSharp, [0xFF, 0xFE, 0xFD]),
            new(Nlib.Code, Nlib.Platform, HnirBinary.Write(new Module(name, CSharp, Verifier.PlatformContract, [], [], [], [], []))),
        ];
        var i32 = HType.I32;
        var f64 = HType.F64;
        var text = HType.String;
        var enumerableOfT = new InterfaceType("System.Collections.Generic.IEnumerable`1") { TypeArguments = [text] };

        // String and the primitive types as the core's declarations give them, each with the HNIR type of its values as its
        // Underlying (the across draft's section 8.10, the block after its list, point 3).
        (string Name, HType Values)[] valueTypes =
        [
            ("String", text), ("Boolean", HType.Bool), ("Char", HType.Char), ("SByte", HType.I8), ("Byte", HType.U8), ("Int16", HType.I16), ("UInt16", HType.U16),
            ("Int32", i32), ("UInt32", HType.U32), ("Int64", HType.I64), ("UInt64", HType.U64), ("Single", HType.F32), ("Double", f64),
            ("IntPtr", new PrimitiveType(PrimitiveKind.NInt)), ("UIntPtr", new PrimitiveType(PrimitiveKind.NUInt)),
        ];

        // The core: the root; String and the primitive types, String, Int32 and Double with members as the core's members to come
        // (one whose name, Double, hides Pascal's); a ref struct, a delegate, an exception, a static class of a method taking each
        // of String and the primitive types, and interfaces of two other namespaces, one generic.
        ImmutableArray<NlibType> coreTypes =
        [
            new(NlibTypeKind.Class, "System", "Object", "object", None)
            {
                Members =
                [
                    Constructor("System.Object"), Method("System.Object", "ToString", text, Virtual), Method("System.Object", "Equals", HType.Bool, Virtual, P("obj", HType.Object)),
                    Method("System.Object", "GetHashCode", i32, Virtual), Method("System.Object", "ReferenceEquals", HType.Bool, Static, P("objA", HType.Object), P("objB", HType.Object)),
                ],
            },
            new(NlibTypeKind.Class, "System", "String", "System.String", Sealed)
            {
                Underlying = text,
                Members =
                [
                    Method("System.String", "Join", text, Static, P("separator", text), P("values", new ArrayType(text))),
                    Method("System.String", "Join", text, Static, P("separator", text), P("values", enumerableOfT)),
                    Method("System.String", "Substring", text, None, P("startIndex", i32)),
                    Field("Empty", text, Static | ReadOnly, "System.String.Empty"),
                    Property("System.String", "Length", i32, set: false),
                ],
            },
            new(NlibTypeKind.Struct, "System", "Int32", "System.Int32", ReadOnly)
            {
                Underlying = i32,
                Members = [Constant("MaxValue", i32, int.MaxValue), Method("System.Int32", "CompareTo", i32, None, P("value", i32)), Method("System.Int32", "Parse", i32, Static, P("s", text))],
            },
            new(NlibTypeKind.Struct, "System", "Double", "System.Double", ReadOnly)
            {
                Underlying = f64, Members = [Constant("MaxValue", f64, double.MaxValue), Method("System.Double", "Parse", f64, Static, P("s", text))],
            },
            .. valueTypes.Where(v => v.Name is not ("String" or "Int32" or "Double"))
                .Select(v => new NlibType(NlibTypeKind.Struct, "System", v.Name, "System." + v.Name, ReadOnly) { Underlying = v.Values }),
            new(NlibTypeKind.Struct, "System", "Span", "System.Span`1", None)
            {
                TypeParameters = [new NlibTypeParameter("T", [])], Only = new NlibLanguageOnly(CSharp, "a ref struct"),
                Members = [Property("System.Span`1", "Length", i32, set: false)],
            },
            new(NlibTypeKind.Delegate, "System", "Action", "System.Action", Sealed) { Members = [Method("System.Action", "Invoke", HType.Void, Virtual)] },
            new(NlibTypeKind.Class, "System", "Exception", "System.Exception", None)
            {
                Members = [Constructor("System.Exception", P("message", text)), Property("System.Exception", "Message", text, set: false, Virtual)],
            },
            new(NlibTypeKind.Class, "System", "Console", "System.Console", Static | Abstract | Sealed)
            {
                Members = [.. valueTypes.Select(v => Method("System.Console", "WriteLine", HType.Void, Static, P("value", v.Values)))],
            },
            new(NlibTypeKind.Interface, "System.Collections", "IEnumerator", "System.Collections.IEnumerator", None)
            {
                Members = [Method("System.Collections.IEnumerator", "MoveNext", HType.Bool, Abstract), Property("System.Collections.IEnumerator", "Current", HType.Object, set: false, Abstract)],
            },
            new(NlibTypeKind.Interface, "System.Collections", "IEnumerable", "System.Collections.IEnumerable", None)
            {
                Members = [Method("System.Collections.IEnumerable", "GetEnumerator", new InterfaceType("System.Collections.IEnumerator"), Abstract)],
            },
            new(NlibTypeKind.Interface, "System.Collections.Generic", "IEnumerable", "System.Collections.Generic.IEnumerable`1", None)
            {
                TypeParameters = [new NlibTypeParameter("T", [])], Interfaces = [new InterfaceType("System.Collections.IEnumerable")],
            },
        ];
        var coreManifest = new NlibManifest
        {
            Name = "NativeCore", Version = "1.0", LanguageId = CSharp,
            Dependencies = [new("compiler", new string('a', 64)), new("references", new string('b', 64)), new("source", new string('c', 64))],
        };
        var coreWritten = Nlib.Write(coreManifest, [new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(coreTypes)), .. Rest("NativeCore")]);
        var corePath = Path.Combine(folder, "NativeCore.nlib");
        File.WriteAllBytes(corePath, coreWritten.Bytes);

        // A C# library of the namespace Shapes: what 8.2 maps and what 8.9 refuses.
        var color = new EnumType("Shapes.Color", (PrimitiveType)HType.I32);
        var point = new StructType("Shapes.Point");
        var shape = new ClassType("Shapes.Shape");
        var circle = new ClassType("Shapes.Circle");
        var action = new DelegateType([], HType.Void);
        ImmutableArray<NlibType> shapesTypes =
        [
            new(NlibTypeKind.Enum, "Shapes", "Color", "Shapes.Color", None)
            {
                Underlying = i32, Members = [Constant("Red", color, 0), Constant("Green", color, 1), Constant("Blue", color, 2)],
            },
            new(NlibTypeKind.Enum, "Shapes", "Small", "Shapes.Small", None)
            {
                Underlying = HType.U8, Members = [Constant("A", new EnumType("Shapes.Small", (PrimitiveType)HType.U8), (byte)1), Constant("B", new EnumType("Shapes.Small", (PrimitiveType)HType.U8), (byte)200)],
            },
            new(NlibTypeKind.Enum, "Shapes", "Big", "Shapes.Big", None)
            {
                Underlying = HType.I64, Members = [Constant("X", new EnumType("Shapes.Big", (PrimitiveType)HType.I64), 1L)],
            },
            new(NlibTypeKind.Class, "Shapes", "Shape", "Shapes.Shape", Abstract)
            {
                Members = [Constructor("Shapes.Shape"), Method("Shapes.Shape", "Area", f64, Abstract), Method("Shapes.Shape", "Scale", HType.Void, Virtual, P("factor", f64))],
            },
            new(NlibTypeKind.Class, "Shapes", "Circle", "Shapes.Circle", None)
            {
                Base = shape,
                Members =
                [
                    Constructor("Shapes.Circle", P("radius", f64)),
                    Method("Shapes.Circle", "Area", f64, Override | Sealed),
                    Method("Shapes.Circle", "Scale", HType.Void, None, P("x", f64), P("y", f64)),
                    Property("Shapes.Circle", "Radius", f64, set: true),
                    new(NlibMemberKind.Property, "this[]", "", NlibModifiers.Default, f64)
                        { Parameters = [P("index", i32)], Accessors = ["Shapes.Circle.get_Item(i32)", "Shapes.Circle.set_Item(i32,f64)"] },
                    Method("Shapes.Circle", "Grow", HType.Void, None, P("by", f64, NlibPassing.Ref)),
                    Method("Shapes.Circle", "Measure", HType.Void, None, P("found", i32, NlibPassing.Out)),
                    Method("Shapes.Circle", "Weigh", HType.Void, None, P("x", f64, NlibPassing.In)),
                    Method("Shapes.Circle", "Paint", HType.Void, None, new NlibParameter("color", color, NlibPassing.Value) { HasDefault = true, Default = 1 }),
                    Method("Shapes.Circle", "Label", HType.Void, None, new NlibParameter("text", text, NlibPassing.Value) { HasDefault = true, Default = null }),
                    Method("Shapes.Circle", "Place", HType.Void, None, new NlibParameter("p", point, NlibPassing.Value) { HasDefault = true, Default = null }),
                    Method("Shapes.Circle", "Unit", circle, Static),
                    Field("Count", i32, Static, "Shapes.Circle.Count"),
                    Field("Id", i32, ReadOnly),
                    Field("Tag", text),
                    Constant("Pi", f64, 3.14), Constant("Max", i32, 10), Constant("Huge", HType.I64, 5L),
                    Method("Shapes.Circle", "Each", HType.Void, None, P("action", action)),
                    Method("Shapes.Circle", "TryGet", HType.Bool, None, P("x", new NullableType(i32))),
                    Method("Shapes.Circle", "Slice", HType.Void, None, P("span", new StructType("System.Span`1") { TypeArguments = [i32] })),
                    Method("Shapes.Circle", "Generic", HType.Void, None, P("x", new TypeParameterType("T"))) with { TypeParameters = [new NlibTypeParameter("T", [])] },
                    Field("value", i32),
                    Property("Shapes.Circle", "Value", i32, set: false),
                    new(NlibMemberKind.Event, "Changed", "Changed", None, action),
                    Method("Shapes.Circle", "Lost", HType.Void, None, P("thing", new ClassType("Missing.Thing"))),
                    Method("Shapes.Circle", "Create", circle, Static, P("radius", f64)),
                    Method("Shapes.Circle", "Create", circle, Static, P("name", text)),
                    Method("Shapes.Circle", "Begin", HType.Void, None),
                    Method("Shapes.Circle", "Type", i32, None),
                    Method("Shapes.Circle", "Join", text, None, P("values", enumerableOfT)),
                ],
            },
            new(NlibTypeKind.Class, "Shapes", "Square", "Shapes.Square", Sealed)
            {
                Base = shape, Members = [Constructor("Shapes.Square", P("side", f64)), Method("Shapes.Square", "Area", f64, Override)],
            },
            new(NlibTypeKind.Class, "Shapes", "Hidden", "Shapes.Hidden", Abstract | Sealed)
            {
                Members = [Constructor("Shapes.Hidden"), Method("Shapes.Hidden", "Run", HType.Void, Abstract)],
            },
            new(NlibTypeKind.Class, "Shapes", "Tools", "Shapes.Tools", Static | Abstract | Sealed)
            {
                Members = [Method("Shapes.Tools", "Twice", i32, Static, P("n", i32))],
            },
            new(NlibTypeKind.Class, "Shapes", "Failure", "Shapes.Failure", None)
            {
                Base = new ClassType("System.Exception"), Members = [Constructor("Shapes.Failure", P("message", text))],
            },
            new(NlibTypeKind.Struct, "Shapes", "Point", "Shapes.Point", None)
            {
                Members =
                [
                    Field("X", i32), Field("Y", i32), Field("Id", i32, ReadOnly), Field("Origin", point, Static | ReadOnly, "Shapes.Point.Origin"),
                    Constructor("Shapes.Point"), Constructor("Shapes.Point", P("x", i32), P("y", i32)),
                    Method("Shapes.Point", "Length", f64, None),
                    new(NlibMemberKind.Operator, "op_Addition", "Shapes.Point.op_Addition(Shapes.Point,Shapes.Point)", Static, point) { Parameters = [P("a", point), P("b", point)] },
                    new(NlibMemberKind.Conversion, "op_Implicit", "Shapes.Point.op_Implicit(i32)", Static, point) { Parameters = [P("value", i32)] },
                    Property("Shapes.Point", "Sum", i32, set: false),
                ],
            },
            new(NlibTypeKind.Interface, "Shapes", "IShape", "Shapes.IShape", None)
            {
                Members =
                [
                    Method("Shapes.IShape", "Area", f64, Abstract), Property("Shapes.IShape", "Name", text, set: false, Abstract),
                    Method("Shapes.IShape", "Create", new InterfaceType("Shapes.IShape"), Static | Abstract),
                    new(NlibMemberKind.Operator, "op_Addition", "Shapes.IShape.op_Addition(Shapes.IShape,Shapes.IShape)", Static | Abstract, new InterfaceType("Shapes.IShape"))
                        { Parameters = [P("a", new InterfaceType("Shapes.IShape")), P("b", new InterfaceType("Shapes.IShape"))] },
                    new(NlibMemberKind.Event, "Moved", "", Abstract, action) { Accessors = ["Shapes.IShape.add_Moved(delegate)", "Shapes.IShape.remove_Moved(delegate)"] },
                ],
            },
            new(NlibTypeKind.Interface, "Shapes", "IBig", "Shapes.IBig", None)
            {
                Interfaces = [new InterfaceType("Shapes.IShape")], Members = [Method("Shapes.IBig", "Volume", f64, Abstract)],
            },
            new(NlibTypeKind.Interface, "Shapes", "IGuided", "Shapes.IGuided", None) { Guid = "6B29FC40-CA47-1067-B31D-00DD010662DA" },
            new(NlibTypeKind.Class, "Shapes", "Holder", "Shapes.Holder", None) { Base = new ClassType("Missing.Base") },
            new(NlibTypeKind.Class, "Shapes", "Pair", "Shapes.Pair", None) { Members = [Constructor("Shapes.Pair")] },
            new(NlibTypeKind.Class, "Shapes", "pair", "Shapes.pair", None) { Members = [Constructor("Shapes.pair")] },
            new(NlibTypeKind.Class, "Shapes", "Outer", "Shapes.Outer", None)
            {
                Members =
                [
                    Constructor("Shapes.Outer"), Method("Shapes.Outer", "Make", new ClassType("Shapes.Outer.Inner"), None),
                    Method("Shapes.Outer", "Switch", HType.Void, None, P("mode", new EnumType("Shapes.Outer.Mode", (PrimitiveType)HType.I32))),
                ],
            },
            new(NlibTypeKind.Class, "Shapes", "Outer.Inner", "Shapes.Outer.Inner", None) { Members = [Constructor("Shapes.Outer.Inner")] },
            new(NlibTypeKind.Enum, "Shapes", "Outer.Mode", "Shapes.Outer.Mode", None)
            {
                Underlying = i32, Members = [Constant("Off", new EnumType("Shapes.Outer.Mode", (PrimitiveType)HType.I32), 0), Constant("On", new EnumType("Shapes.Outer.Mode", (PrimitiveType)HType.I32), 1)],
            },
            new(NlibTypeKind.Struct, "Shapes", "Left", "Shapes.Left", None) { Members = [Field("L", i32), Method("Shapes.Left", "ToRight", new StructType("Shapes.Right"), None)] },
            new(NlibTypeKind.Struct, "Shapes", "Right", "Shapes.Right", None) { Members = [Field("R", i32), Method("Shapes.Right", "ToLeft", new StructType("Shapes.Left"), None)] },
        ];
        var shapesManifest = new NlibManifest { Name = "Shapes", Version = "1.0", LanguageId = CSharp, Dependencies = [new("NativeCore", coreWritten.Manifest.DeclarationsHash)] };
        var shapesPath = Path.Combine(folder, "Shapes.nlib");
        File.WriteAllBytes(shapesPath, Nlib.Write(shapesManifest, [new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(shapesTypes)), .. Rest("Shapes")]).Bytes);

        var core = UnitLibrary.Read(corePath).Declared!;
        var shapes = UnitLibrary.Read(shapesPath).Declared!;
        var options = new CompilationOptions { DeclaredLibraries = [core, shapes] };
        PascalCompilation Compiled(string name, string source) => PascalCompilation.Create(SourceText.From(source, Path.Combine(folder, name + ".dpr")), options);
        static string Said(IEnumerable<AsterDiagnostic> diagnostics) => string.Join("; ", diagnostics.Select(d => $"{d.Id} {d.Source.GetLinePosition(d.Span.Start).Line + 1}: {d.Message}"));

        // A program that uses what the view maps: built without an error.
        var used = Compiled("UseShapes", """
            program UseShapes;
            uses Shapes;
            var C: Circle; P, Q: Point; K: Color; S: string; D: Double; I: Integer; T: Tools; O: Outer; M: Small;
            begin
              C := Circle.Create(2.0);
              D := C.Area;
              C.Radius := 3.0;
              D := C.Radius + C[0];
              C[1] := D;
              C.Paint;
              C.Paint(Color.Blue);
              C.&Label;
              C.Grow(D);
              C.Measure(I);
              C.Weigh(D);
              C.Scale(1.0);
              C.Scale(1.0, 2.0);
              C := Circle.Create('name');
              C := Circle.&Unit;
              C.&Begin;
              I := C.&Type + Circle.Count + Circle.Max + C.Id;
              S := C.Tag;
              D := Circle.Pi;
              P := Point.Create(1, 2);
              Q := P + P;
              P := 5;
              I := P.X + P.Sum;
              D := P.Length;
              K := Color.Red;
              M := Small.B;
              I := Tools.Twice(2);
              O := Outer.Create;
              O.Switch(Outer.Mode.On);
              if O.Make = nil then I := 0;
            end.
            """);
        var shapesView = used.ViewOf("Shapes");
        c.Check(shapesView is not null && !used.HasErrors, "a program using what the view of a C# library maps is built: " + Said(used.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error)));
        if (shapesView is null) return;
        var views = new[] { "Shapes", "System", "System.Collections", "System.Collections.Generic" }.Select(used.ViewOf).ToList();
        foreach (var view in views)
        {
            c.Check(view is not null && view.Diagnostics.Count == 0, $"the view of {view?.Name} binds without a diagnostic: {(view is null ? "none" : Said(view.Diagnostics))}");
            if (view is not null && view.Diagnostics.Count > 0) File.WriteAllText(Path.Combine(folder, view.Name + ".view.pas"), view.Text.Text);
        }
        c.Check(used.ViewOf("Missing") is null, "no view of a namespace no library declares");

        // The view's text (the across draft's section 8.2).
        var shapesText = shapesView.Text.Text;
        foreach (var line in new[]
        {
            "unit Shapes;", "{$SCOPEDENUMS ON}", "uses\n  NativeCore.System,\n  NativeCore.System.Collections.Generic;",
            "  {$MINENUMSIZE 4}\n  Color = (Red = 0, Green = 1, Blue = 2);", "  {$MINENUMSIZE 1}\n  Small = (A = 1, B = 200);",
            "  Big = record end;", "  Holder = record end;", "  Pair = record end;",
            "  Circle = class;", "  Shape = class abstract(NativeCore.System.&Object)", "  Circle = class(Shape)", "  Square = class sealed(Shape)",
            "  // sealed: an abstract member of it is internal, which no class of another module can override\n  Hidden = class sealed(NativeCore.System.&Object)",
            "  Tools = class sealed(NativeCore.System.&Object)\n  strict private\n    constructor Create; reintroduce;\n  public\n",
            "    constructor Create(radius: Double); reintroduce; overload;",
            "    class function Create(name: string): Circle; overload; static;",
            "    function Area: Double; virtual; abstract;", "    function Area: Double; overload; override; final;", "    function Area: Double; overload; override;",
            "    procedure Scale(factor: Double); virtual;", "    procedure Scale(x: Double; y: Double); reintroduce; overload;",
            "    function get_Radius: Double;", "    procedure set_Radius(Value: Double);", "    property Radius: Double read get_Radius write set_Radius;",
            "    property Item[index: Integer]: Double read get_Item write set_Item; default;",
            "    procedure Grow(var by: Double);", "    procedure Measure(out found: Integer);", "    procedure Weigh(const [ref] x: Double);",
            "    procedure Paint(color: Color = Color.Green);", "    procedure &Label(text: string = '');", "    class function &Unit: Circle; static;",
            "    procedure &Begin;", "    function &Type: Integer;",
            "    const\n      Pi = 3.14;\n      Max = 10;\n      Huge = Int64(5);",
            "    var\n      Id: Integer;\n      Tag: string;", "    class var\n      value: __Unusable;\n      Count: Integer;",
            "  Point = record\n    var\n      X: Integer;\n      Y: Integer;\n      Id: Integer;\n    class var\n      Origin: Point;",
            "    constructor Create(x: Integer; y: Integer); overload;", "    class function Create: Point; overload; static;",
            "    class operator Add(a: Point; b: Point): Point;", "    class operator Implicit(value: Integer): Point;",
            "  IShape = interface\n", "    function op_Addition(a: IShape; b: IShape): IShape;", "    procedure AddMoved(Value: NativeCore.System.Action);", "    procedure RemoveMoved(Value: NativeCore.System.Action);", "    function get_Name: string;", "    property Name: string read get_Name;",
            "  IBig = interface(IShape)", "  IGuided = interface\n    ['{6B29FC40-CA47-1067-B31D-00DD010662DA}']",
            "  Outer = class(NativeCore.System.&Object)\n  public\n    type\n      Inner = class(NativeCore.System.&Object)",
            "      {$MINENUMSIZE 4}\n      Mode = (Off = 0, On = 1);", "    function Make: Outer.Inner;", "    procedure Switch(mode: Outer.Mode);",
            "    function ToRight: __Unusable;",
        })
            c.Check(shapesText.Contains(line, StringComparison.Ordinal), $"the view of Shapes declares [{line}]");
        foreach (var absent in new[] { "Lost", "Missing", "Create(radius: Double): Circle", "pair" })
            c.Check(!shapesText.Contains(absent, StringComparison.Ordinal), $"the view of Shapes leaves out [{absent}]");
        var systemText = views[1]?.Text.Text ?? "";
        // String and the primitive types, each a name of Pascal's own type of its values, whatever members the declarations give
        // it (TO-DO-PAS "Native Pascal: The Core's Int32 and String Named in a Pascal Program").
        foreach (var line in new[]
        {
            "unit System;", "  &Object = class\n", "  Span<T> = record end;", "  Action = procedure of object;",
            "  &String = string;", "  Boolean = Pascal.Boolean;", "  Char = Pascal.Char;", "  SByte = ShortInt;", "  Byte = Pascal.Byte;", "  Int16 = SmallInt;",
            "  UInt16 = Word;", "  Int32 = Integer;", "  UInt32 = Cardinal;", "  Int64 = Pascal.Int64;", "  UInt64 = Pascal.UInt64;", "  Single = Pascal.Single;",
            "  Double = Pascal.Double;", "  IntPtr = NativeInt;", "  UIntPtr = NativeUInt;",
            "  Console = class sealed(&Object)\n  strict private\n    constructor Create; reintroduce;",
            "    class procedure WriteLine(value: ShortInt); overload; static;", "    class procedure WriteLine(value: Pascal.Double); overload; static;",
        })
            c.Check(systemText.Contains(line, StringComparison.Ordinal), $"the view of System declares [{line}]");
        foreach (var absent in new[] { "Join", "Substring", "Empty", "Length", "MaxValue", "CompareTo", "Parse" })
            c.Check(!systemText.Contains(absent, StringComparison.Ordinal), $"the view of System declares none of String's and the primitive types' members [{absent}]");

        // Its symbols: the declarations' HNIR names, its bases (System.Object the root, an interface without IInterface).
        TypeSymbol? TypeOf(NamespaceView? view, string name) => view?.Unit.Interface.Find(name)?.OfType<TypeSymbol>().FirstOrDefault(t => t.Arity == 0);
        IEnumerable<Symbol> MembersOf(TypeSymbol? type, string name) => type?.Members?.Find(name) ?? [];
        var circleType = TypeOf(shapesView, "Circle");
        var shapeType = TypeOf(shapesView, "Shape");
        var objectType = TypeOf(views[1], "Object");
        var circleDeclared = shapesTypes.First(t => t.Name == "Circle");
        c.Equal("Shapes.Circle", circleType is null ? null : shapesView.HnirName(circleType), "a C# class's view is named by its HNIR name");
        c.Check(circleType is not null && shapesView.DeclarationOf(circleType) is { } declaration && declaration.HnirName == circleDeclared.HnirName
            && declaration.Members.Length == circleDeclared.Members.Length, "a C# class's view gives its declaration");
        foreach (var (member, hnir) in new[]
        {
            ("Area", "Shapes.Circle.Area()"), ("Create", "Shapes.Circle..ctor(f64)"), ("get_Radius", "Shapes.Circle.get_Radius()"), ("set_Radius", "Shapes.Circle.set_Radius(f64)"),
            ("Count", "Shapes.Circle.Count"), ("Tag", "Tag"), ("get_Item", "Shapes.Circle.get_Item(i32)"),
        })
            c.Equal(hnir, MembersOf(circleType, member).Select(shapesView.HnirName).FirstOrDefault(n => n is not null), $"the view's Circle.{member} is named by its HNIR name");
        c.Equal("Shapes.Point.op_Addition(Shapes.Point,Shapes.Point)", MembersOf(TypeOf(shapesView, "Point"), "Add").Select(shapesView.HnirName).FirstOrDefault(),
            "a C# struct's operator is named by its HNIR name");
        c.Check(MembersOf(circleType, "Pi").All(s => shapesView.HnirName(s) is null), "a constant has no HNIR name: Pascal folds it");
        c.Check(circleType?.BaseType == shapeType && shapeType?.BaseType == objectType && objectType is { BaseType: null }, "the view's classes are under System.Object, the root, not TObject");
        var shapeInterface = TypeOf(shapesView, "IShape");
        c.Check(shapeInterface is { BaseType: null } && TypeOf(shapesView, "IBig")?.BaseType == shapeInterface, "a C# interface is seen without IInterface, its base its own");
        c.Check(TypeOf(shapesView, "Point") is { Size: null }, "a C# struct's view has no size Pascal decides");

        // String and the primitive types through the view's symbols: Pascal's own types themselves, neither refused nor named by
        // the declarations, whatever members the core gives them (TO-DO-PAS "Native Pascal: The Core's Int32 and String Named in
        // a Pascal Program").
        string[] pascalTypes = ["string", "Boolean", "Char", "ShortInt", "Byte", "SmallInt", "Word", "Integer", "Cardinal", "Int64", "UInt64", "Single", "Double", "NativeInt", "NativeUInt"];
        for (int i = 0; i < valueTypes.Length; i++)
        {
            var viewType = TypeOf(views[1], valueTypes[i].Name);
            var pascalType = used.System.Interface.Find(pascalTypes[i])?.OfType<TypeSymbol>().FirstOrDefault();
            c.Check(viewType is not null && viewType == pascalType && views[1]!.NotUsableOf(viewType) is null && views[1]!.HnirName(viewType) is null,
                $"the view's System.{valueTypes[i].Name} is Pascal's {pascalTypes[i]}: {viewType?.Name ?? "none"}");
        }

        // NP0007 through the view's symbols: the core's System, which Pascal's System unit hides.
        string? Refusal(NamespaceView? view, Symbol? symbol) => view is null || symbol is null ? null : view.NotUsableOf(symbol)?.Message;
        c.Equal("'System.Span<T>' is not usable in Native Pascal: a ref struct, which only C# uses",
            Refusal(views[1], views[1]?.Unit.Interface.Find("Span")?.FirstOrDefault()), "a ref struct");
        c.Equal(null, Refusal(views[1], TypeOf(views[1], "Action")), "a non-generic delegate type is usable (Prereq P4)");
        c.Equal(null, Refusal(views[3], views[3]?.Unit.Interface.Find("IEnumerable")?.FirstOrDefault()), "a generic interface is usable (Slice 7)");

        // NP0007 at each use in a program's own source (the across draft's section 8.9).
        var refused = Compiled("Refused", """
            program Refused;
            uses Shapes;
            type
              CircleClass = class of Circle;
              TRec = record
                P: Point;
              end;
              TArr = array[0..1] of Point;
            var
              C: Circle; P: Point; I: Integer; S: Shape; H: Hidden; R: CircleClass; Sh: IShape; L: Left;
              B: Big;
              Ho: Holder;
              Pa: Pair;
            begin
              C.Each(nil);
              C.TryGet(5);
              C.Slice(nil);
              C.Generic(5);
              I := C.Value;
              S := Shape.Create;
              H := Hidden.Create;
              C.Id := 5;
              C := R.Create(1.0);
              C.Create(1.0);
              raise Failure.Create('x');
              try
              except
                on E: Failure do ;
              end;
              P := Point.Create;
              Sh.Create;
              C.Place(P);
              L.ToRight;
              C.Join(nil);
              Sh.AddMoved(nil);
              Sh.RemoveMoved(nil);
            end.
            """);
        string[] expected =
        [
            "NP0007 6: 'Shapes.Point' is not usable in Native Pascal yet: a C# struct as a field of a Pascal record or object type, until the declarations give a struct's size and alignment",
            "NP0007 8: 'Shapes.Point' is not usable in Native Pascal yet: a C# struct as a static array's element, until the declarations give a struct's size and alignment",
            "NP0007 11: 'Shapes.Big' is not usable in Native Pascal: an enumeration of Int64, an underlying type Pascal's enumerations have not",
            "NP0007 12: 'Shapes.Holder' is not usable in Native Pascal: a class whose base 'Missing.Base' is in a library the build does not have",
            "NP0007 13: 'Shapes.Pair' is not usable in Native Pascal: one of two types, 'Shapes.Pair' and 'Shapes.pair', whose names differ only in case, which Pascal's names do not",
            "NP0007 16: 'Shapes.Circle.TryGet(Int32?)' is not usable in Native Pascal: it takes a nullable value (Int32?), which Pascal has no type of",
            "NP0007 17: 'Shapes.Circle.Slice(Span<Int32>)' is not usable in Native Pascal: it takes 'System.Span<T>', a ref struct, which only C# uses",
            "NP0007 19: 'Shapes.Circle.value' is not usable in Native Pascal: one of two members, 'value' and 'Value', whose names differ only in case, which Pascal's names do not",
            "NP0007 20: 'Shapes.Shape' is not usable in Native Pascal: an abstract class, whose objects C# does not make either",
            "NP0007 21: 'Shapes.Hidden' is not usable in Native Pascal: an abstract class, whose objects C# does not make either",
            "NP0007 22: 'Shapes.Circle.Id' is not usable in Native Pascal yet: a write of a readonly field",
            "NP0007 23: 'Shapes.Circle' is not usable in Native Pascal yet: a constructor called through a class reference of a C# class",
            "NP0007 24: 'Shapes.Circle' is not usable in Native Pascal yet: a C# constructor called on an existing object",
            "NP0007 30: 'Shapes.Point.Point()' is not usable in Native Pascal: a struct's parameterless constructor, which Pascal's records have not (Default(Point) gives its zero)",
            "NP0007 31: 'Shapes.IShape.Create()' is not usable in Native Pascal: an interface's static abstract member, which Pascal's interfaces have not",
            "NP0007 32: 'Shapes.Circle.Place(Point)' is not usable in Native Pascal: its parameter 'p' has a default Pascal has no constant of",
            "NP0007 33: 'Shapes.Left.ToRight()' is not usable in Native Pascal yet: it gives 'Shapes.Right', declared after it in its view",
        ];
        var errors = refused.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error).Select(d => $"{d.Id} {d.Source.GetLinePosition(d.Span.Start).Line + 1}: {d.Message}").ToList();
        c.Equal(string.Join("\n", expected), string.Join("\n", errors), "NP0007 at each use of what Pascal cannot use of a C# library's view");

        // The core's System through Pascal source, named with its module's name in front since Pascal's System unit hides it,
        // or going on from Pascal's System into C#'s namespace (System.Console; TO-DO-PAS "Native Pascal: C#'s Namespaces as
        // Units"): NP0007 at each use of what the view's symbols showed above, nothing where Pascal may use it.
        var coreUsed = Compiled("CoreUsed", """
            program CoreUsed;
            var
              S: string; I: Integer;
              Sp: NativeCore.System.Span<Integer>;
              A: NativeCore.System.Action;
              E: NativeCore.System.Collections.Generic.IEnumerable<string>;
            begin
              System.Console.WriteLine(S);
              NativeCore.System.Console.WriteLine(I);
            end.
            """);
        string[] coreExpected =
        [
            "NP0007 4: 'System.Span<T>' is not usable in Native Pascal: a ref struct, which only C# uses",
        ];
        var coreErrors = coreUsed.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error).Select(d => $"{d.Id} {d.Source.GetLinePosition(d.Span.Start).Line + 1}: {d.Message}");
        c.Equal(string.Join("\n", coreExpected), string.Join("\n", coreErrors), "NP0007 at each use of the core's System in Pascal source, none at its usable members (Console.WriteLine)");

        // String and the primitive types named in Pascal source (TO-DO-PAS "Native Pascal: The Core's Int32 and String Named in a
        // Pascal Program"; the across draft's section 8.10, the block after its list, point 3): a variable and a parameter of each
        // are of Pascal's own type, given Pascal's values, and each is a C# method's argument, choosing the overload of its type,
        // NativeInt's and NativeUInt's those of Int64 and UInt64, which the view keeps of one Pascal signature (KeyOf). What
        // the core declares of String, Int32 and Double is never the view's: N.ToString, S.Substring, Int32.Parse, Int32.MaxValue
        // and Double.Parse are SysUtils' helpers', as of Integer, string and Double.
        var primitives = Compiled("CorePrimitives", """
            program CorePrimitives;
            uses System.SysUtils;
            var
              S: NativeCore.System.&String; Bo: NativeCore.System.Boolean; Ch: NativeCore.System.Char; SB: NativeCore.System.SByte;
              By: NativeCore.System.Byte; I16: NativeCore.System.Int16; U16: NativeCore.System.UInt16; N: NativeCore.System.Int32;
              U32: NativeCore.System.UInt32; I64: NativeCore.System.Int64; U64: NativeCore.System.UInt64; Si: NativeCore.System.Single;
              D: NativeCore.System.Double; IP: NativeCore.System.IntPtr; UP: NativeCore.System.UIntPtr;
              T: string; I: Integer; R: Double;
            procedure Take(S: NativeCore.System.&String; Bo: NativeCore.System.Boolean; Ch: NativeCore.System.Char; SB: NativeCore.System.SByte;
              By: NativeCore.System.Byte; I16: NativeCore.System.Int16; U16: NativeCore.System.UInt16; N: NativeCore.System.Int32;
              U32: NativeCore.System.UInt32; I64: NativeCore.System.Int64; U64: NativeCore.System.UInt64; Si: NativeCore.System.Single;
              D: NativeCore.System.Double; IP: NativeCore.System.IntPtr; UP: NativeCore.System.UIntPtr);
            begin
            end;
            begin
              S := 'text'; Bo := True; Ch := 'c'; SB := -1; By := 1; I16 := -2; U16 := 2; N := -3; U32 := 3; I64 := -4; U64 := 4; Si := 0.5; D := 1.5; IP := -5; UP := 5;
              Take(T, False, 'd', Low(ShortInt), High(Byte), I, I, I, I, I, I, R, R, I, I);
              Take(S, Bo, Ch, SB, By, I16, U16, N, U32, I64, U64, Si, D, IP, UP);
              System.Console.WriteLine(S); System.Console.WriteLine(Bo); System.Console.WriteLine(Ch); System.Console.WriteLine(SB);
              System.Console.WriteLine(By); System.Console.WriteLine(I16); System.Console.WriteLine(U16); System.Console.WriteLine(N);
              System.Console.WriteLine(U32); System.Console.WriteLine(I64); System.Console.WriteLine(U64); System.Console.WriteLine(Si);
              System.Console.WriteLine(D); System.Console.WriteLine(IP); System.Console.WriteLine(UP);
              T := N.ToString;
              T := S.Substring(1);
              I := NativeCore.System.Int32.Parse('5') + NativeCore.System.Int32.MaxValue;
              R := NativeCore.System.Double.Parse('1.5');
            end.
            """);
        c.Check(!primitives.HasErrors, "a program names String and the primitive types of the core: " + Said(primitives.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error)));
        var primitivesMain = primitives.MainUnit;
        var take = primitivesMain?.Implementation.Find("Take")?.OfType<RoutineSymbol>().FirstOrDefault() ?? primitivesMain?.Interface.Find("Take")?.OfType<RoutineSymbol>().FirstOrDefault();
        string[] variables = ["S", "Bo", "Ch", "SB", "By", "I16", "U16", "N", "U32", "I64", "U64", "Si", "D", "IP", "UP"];
        for (int i = 0; i < variables.Length; i++)
        {
            var pascalType = primitives.System.Interface.Find(pascalTypes[i])?.OfType<TypeSymbol>().FirstOrDefault();
            var variable = (primitivesMain?.Implementation.Find(variables[i]) ?? primitivesMain?.Interface.Find(variables[i]))?.OfType<VariableSymbol>().FirstOrDefault();
            c.Check(pascalType is not null && variable?.Type == pascalType, $"a variable of NativeCore.System.{valueTypes[i].Name} is of Pascal's {pascalTypes[i]}: {variable?.Type?.Name ?? "none"}");
            c.Check(pascalType is not null && take is not null && i < take.Parameters.Count && take.Parameters[i].Type == pascalType,
                $"a parameter of NativeCore.System.{valueTypes[i].Name} is of Pascal's {pascalTypes[i]}");
        }
        var primitivesTree = primitives.Trees.First(t => t.Root == primitivesMain!.Syntax);
        var primitivesAccesses = primitivesTree.Root.DescendantNodes<NativePascal.Aster.Syntax.MemberAccessExpressionSyntax>().ToList();
        var primitivesView = primitives.ViewOf("System");
        var writes = primitivesAccesses.Where(a => a.ToString().Trim() == "System.Console.WriteLine").ToList();
        string[] writeTypes = ["string", "bool", "char", "i8", "u8", "i16", "u16", "i32", "u32", "i64", "u64", "f32", "f64", "i64", "u64"];
        c.Equal(writeTypes.Length, writes.Count, "the calls of the core's Console.WriteLine");
        for (int i = 0; i < writeTypes.Length && i < writes.Count; i++)
            c.Equal($"System.Console.WriteLine({writeTypes[i]})", primitives.GetSymbol(writes[i].Name) is { } chosen ? primitivesView?.HnirName(chosen) : null,
                $"a variable of NativeCore.System.{valueTypes[i].Name} given to a C# method chooses its overload");
        foreach (var (access, helper) in new[]
        {
            ("N.ToString", "TIntegerHelper"), ("S.Substring", "TStringHelper"), ("NativeCore.System.Int32.Parse", "TIntegerHelper"),
            ("NativeCore.System.Int32.MaxValue", "TIntegerHelper"), ("NativeCore.System.Double.Parse", "TDoubleHelper"),
        })
            c.Equal(helper, primitivesAccesses.FirstOrDefault(a => a.ToString().Trim() == access) is { } found && primitives.GetSymbol(found.Name) is { Container: TypeSymbol owner }
                ? owner.Name : null, $"{access} is SysUtils' helper's, not the core's");
        // A C# struct as a field of a Pascal class, which the platform lays out (TO-DO-PAS "Native Pascal: A C# Struct as a Field
        // of a Pascal Class"): no NP0007, the field read, written, a member of it written and the field passed, to a Pascal method and
        // to the struct's C# operator, in the class and in a class derived from it.
        var classField = Compiled("ClassField", """
            program ClassField;
            uses Shapes;
            type
              THolder = class
                P: Point;
                Points: TArray<Point>;
                procedure Move(const By: Point);
                function Moved: Point;
              end;
              TDerived = class(THolder)
                Q: Point;
              end;
            procedure THolder.Move(const By: Point); begin P := P + By; end;
            function THolder.Moved: Point; begin Result := P; end;
            var H: THolder; D: TDerived; R: Point; I: Integer;
            begin
              H := THolder.Create;
              H.P := Point.Create(1, 2);
              H.P.X := 5;
              I := H.P.X + H.P.Sum;
              R := H.P + H.P;
              H.Move(H.P);
              R := H.Moved;
              SetLength(H.Points, 1);
              H.Points[0] := H.P;
              D := TDerived.Create;
              D.Q := D.P;
              with H do P.Y := 3;
            end.
            """);
        c.Check(!classField.HasErrors, "a C# struct as a field of a Pascal class is not refused: " + Said(classField.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error)));
        // A record's, an object type's and a static array's still are, in a class too: npas lays them out.
        var structParts = Compiled("StructParts", """
            program StructParts;
            uses Shapes;
            type
              TObj = object
                P: Point;
              end;
              THolder = class
                A: array[0..1] of Point;
              type
                TInner = record
                  P: Point;
                end;
              end;
            begin
            end.
            """);
        c.Equal(string.Join("\n", new[] {
            "NP0007 5: 'Shapes.Point' is not usable in Native Pascal yet: a C# struct as a field of a Pascal record or object type, until the declarations give a struct's size and alignment",
            "NP0007 8: 'Shapes.Point' is not usable in Native Pascal yet: a C# struct as a static array's element, until the declarations give a struct's size and alignment",
            "NP0007 11: 'Shapes.Point' is not usable in Native Pascal yet: a C# struct as a field of a Pascal record or object type, until the declarations give a struct's size and alignment" }),
            string.Join("\n", structParts.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error).Select(d => $"{d.Id} {d.Source.GetLinePosition(d.Span.Start).Line + 1}: {d.Message}")),
            "NP0007 for a C# struct as a field of an object type, a static array's element in a class and a field of a class's nested record");

        // SizeOf of a C# struct: NP0002, until the declarations give its size.
        var sized = Compiled("Sized", "program Sized; uses Shapes; var I: Integer; begin I := SizeOf(Point); end.");
        c.Equal("NP0002 1: The size of 'Point' is not known to Native Pascal", Said(sized.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error)), "SizeOf of a C# struct");

        // A Pascal class derived from a C# class whose declarations carry Sealed (a sealed class, one no other module can derive
        // from, a static class) is E2353 at the token after its heritage, as from a Delphi sealed class, since the view declares
        // such a class class sealed, and E2353 alone; one derived from a class that is not sealed is not refused (TO-DO-PAS "Native
        // Pascal: A Sealed Class Marked So in the Declarations, Both Ways"; "Native Pascal: A Pascal Class Derived From a C# Class").
        var derived = Compiled("Derived", """
            program Derived;
            uses Shapes;
            type
              TMySquare = class(Square)
              end;
              TMyHidden = class(Hidden)
              end;
              TMyTools = class(Tools)
              end;
              TMyCircle = class(Circle)
              end;
            begin
            end.
            """);
        c.Equal("E2353 5: Cannot extend sealed class 'Square'; E2353 7: Cannot extend sealed class 'Hidden'; E2353 9: Cannot extend sealed class 'Tools'",
            Said(derived.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error)), "E2353 for a Pascal class derived from a C# class whose declarations carry Sealed");
        c.Check(new[] { "Square", "Hidden", "Tools" }.All(name => TypeOf(shapesView, name) is { IsSealed: true })
            && TypeOf(shapesView, "Circle") is { IsSealed: false } && TypeOf(views[1], "Console") is { IsSealed: true },
            "the view's classes whose declarations carry Sealed are sealed, a class whose declarations do not is not");

        // What the views of the real core left out silently, each binding with a diagnostic the views kept (TO-DO-PAS "Native
        // Pascal: The Real Core's Declarations the View Leaves Out Silently"), declared as the real core declares them: classes of
        // no constructor beside their static methods named Create (File.Create, Tuple.Create's generic ones, SHA256.Create of no
        // parameters), a base's constructor not reached through them; classes the library derives from ones its declarations mark
        // Sealed (XNode's XText, XContainer's XElement);
        // a nested struct named through its outer struct beside a generic struct of the outer's name (ConfiguredTaskAwaitable.
        // ConfiguredTaskAwaiter beside ConfiguredTaskAwaitable<TResult>).
        var node = new ClassType("Corners.Node");
        var textNode = new ClassType("Corners.Text");
        var hash = new ClassType("Corners.Hash");
        ImmutableArray<NlibType> cornersTypes =
        [
            new(NlibTypeKind.Class, "Corners", "Files", "Corners.Files", Static | Abstract | Sealed)
            {
                Members = [Method("Corners.Files", "Create", textNode, Static, P("path", text)), Method("Corners.Files", "Create", textNode, Static, P("path", text), P("size", i32))],
            },
            new(NlibTypeKind.Class, "Corners", "Tuples", "Corners.Tuples", Static | Abstract | Sealed)
            {
                Members = [Method("Corners.Tuples", "Create", HType.Void, Static, P("item", new TypeParameterType("T"))) with { TypeParameters = [new NlibTypeParameter("T", [])] }],
            },
            new(NlibTypeKind.Class, "Corners", "Hash", "Corners.Hash", Abstract) { Members = [Method("Corners.Hash", "Create", hash, Static), Property("Corners.Hash", "Size", i32, set: false)] },
            new(NlibTypeKind.Class, "Corners", "Base", "Corners.Base", None) { Members = [Constructor("Corners.Base", P("n", i32))] },
            new(NlibTypeKind.Class, "Corners", "Derived", "Corners.Derived", Abstract)
            {
                Base = new ClassType("Corners.Base"), Members = [Method("Corners.Derived", "Create", new ClassType("Corners.Derived"), Static, P("name", text))],
            },
            new(NlibTypeKind.Class, "Corners", "Node", "Corners.Node", Abstract | Sealed) { Members = [Property("Corners.Node", "Kind", i32, set: false, Virtual)] },
            new(NlibTypeKind.Class, "Corners", "Text", "Corners.Text", None) { Base = node, Members = [Constructor("Corners.Text", P("value", text)), Property("Corners.Text", "Value", text, set: false)] },
            new(NlibTypeKind.Class, "Corners", "Container", "Corners.Container", Abstract | Sealed) { Base = node },
            new(NlibTypeKind.Class, "Corners", "Element", "Corners.Element", None) { Base = new ClassType("Corners.Container"), Members = [Constructor("Corners.Element")] },
            new(NlibTypeKind.Struct, "Corners", "Awaitable", "Corners.Awaitable", ReadOnly) { Members = [Method("Corners.Awaitable", "GetAwaiter", new StructType("Corners.Awaitable.Awaiter"), None)] },
            new(NlibTypeKind.Struct, "Corners", "Awaitable.Awaiter", "Corners.Awaitable.Awaiter", ReadOnly)
            {
                Members = [Property("Corners.Awaitable.Awaiter", "IsCompleted", HType.Bool, set: false)],
            },
            new(NlibTypeKind.Struct, "Corners", "Awaitable", "Corners.Awaitable`1", ReadOnly) { TypeParameters = [new NlibTypeParameter("TResult", [])] },
        ];
        var cornersManifest = new NlibManifest { Name = "Corners", Version = "1.0", LanguageId = CSharp, Dependencies = [new("NativeCore", coreWritten.Manifest.DeclarationsHash)] };
        var cornersPath = Path.Combine(folder, "Corners.nlib");
        File.WriteAllBytes(cornersPath, Nlib.Write(cornersManifest, [new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(cornersTypes)), .. Rest("Corners")]).Bytes);
        var cornersOptions = new CompilationOptions { DeclaredLibraries = [core, UnitLibrary.Read(cornersPath).Declared!] };
        var cornersUsed = PascalCompilation.Create(SourceText.From("""
            program CornersUsed;
            uses Corners;
            var T: Text; H: Hash; A: Awaitable; W: Awaitable.Awaiter; E: Element; N: Node; I: Integer; D: Derived;
            begin
              T := Files.Create('a');
              T := Files.Create('a', 2);
              H := Hash.Create;
              D := Derived.Create('d');
              I := H.Size;
              W := A.GetAwaiter;
              if W.IsCompleted then T := Text.Create('b');
              E := Element.Create;
              N := E;
              N := T;
              I := N.Kind;
            end.
            """, Path.Combine(folder, "CornersUsed.dpr")), cornersOptions);
        var cornersView = cornersUsed.ViewOf("Corners");
        c.Check(cornersView is { Diagnostics.Count: 0 } && cornersUsed.ViewOf("System") is { Diagnostics.Count: 0 },
            "the view of classes of no constructor beside static methods named Create, of classes derived from sealed ones and of a nested struct beside a generic namesake"
            + $" of its outer binds without a diagnostic: {(cornersView is null ? "none" : Said(cornersView.Diagnostics))}");
        c.Check(!cornersUsed.HasErrors, "a program calls the static methods named Create, names the classes derived from sealed ones and the nested struct through its outer: "
            + Said(cornersUsed.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error)));
        var cornersText = cornersView?.Text.Text ?? "";
        foreach (var line in new[]
        {
            "  Files = class sealed(NativeCore.System.&Object)\n  strict private\n    constructor Create; reintroduce; overload;\n  public\n"
                + "    class function Create(path: string): Text; overload; static;\n    class function Create(path: string; size: Integer): Text; overload; static;",
            "  Hash = class abstract(NativeCore.System.&Object)\n  strict private\n    constructor Create; reintroduce; overload;\n  public\n    class function Create: Hash; overload; static;",
            "  Node = class sealed(NativeCore.System.&Object)", "  Text = class(Node)", "  Container = class sealed(Node)", "  Element = class(Container)",
            "    function GetAwaiter: Awaitable.Awaiter;",
        })
            c.Check(cornersText.Contains(line, StringComparison.Ordinal), $"the view of Corners declares [{line}]");
        c.Check(TypeOf(cornersView, "Text") is { IsSealed: false, BaseType: { IsSealed: true } } && TypeOf(cornersView, "Element") is { IsSealed: false },
            "a class the library derives from a sealed one is its own, not sealed where its declarations do not say so");
        var cornersRefused = PascalCompilation.Create(SourceText.From("""
            program CornersRefused;
            uses Corners;
            type
              TMyText = class(Text)
              end;
              TMyElement = class(Element)
              end;
              TMyContainer = class(Container)
              end;
            begin
              Tuples.Create(1);
              Files.Create;
              Derived.Create(5);
            end.
            """, Path.Combine(folder, "CornersRefused.dpr")), cornersOptions);
        c.Equal(string.Join("\n", new[] {
            "E2353 9: Cannot extend sealed class 'Container'",
            "E2250 12: There is no overloaded version of 'Create' that can be called with these arguments",
            "E2250 13: There is no overloaded version of 'Create' that can be called with these arguments" }),
            string.Join("\n", cornersRefused.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error).Select(d => $"{d.Id} {d.Source.GetLinePosition(d.Span.Start).Line + 1}: {d.Message}")),
            "a Pascal class derived from a class the library derives from a sealed one is not refused, from a sealed one E2353; a generic Create binds (Slice 7); the hidden constructor"
            + " unseen, and a base's constructor not reached beside static methods named Create");

        // A C# library's integer constants at their types' edges (TO-DO-PAS "Native Pascal: A C# Constant of long.MinValue in the
        // Pascal View"): each a constant of its value and type, long.MinValue written Int64(-9223372036854775808), which npas folds
        // to Low(Int64) as dcc64 37.0 does, as a constant and as a parameter's default; an enumeration of int.MinValue usable, and
        // one of Int64 of long.MinValue refused with NP0007, not lost.
        var least = new EnumType("Limits.Least", (PrimitiveType)HType.I32);
        var wide = new EnumType("Limits.Wide", (PrimitiveType)HType.I64);
        (string Name, HType Type, object Value, string Pascal, string Text)[] edges =
        [
            ("LongMin", HType.I64, long.MinValue, "Int64", "Int64(-9223372036854775808)"), ("LongMax", HType.I64, long.MaxValue, "Int64", "Int64(9223372036854775807)"),
            ("ULongMax", HType.U64, ulong.MaxValue, "UInt64", "UInt64(18446744073709551615)"), ("IntMin", i32, int.MinValue, "", "-2147483648"),
            ("UIntMax", HType.U32, uint.MaxValue, "Cardinal", "Cardinal(4294967295)"), ("ShortMin", HType.I16, short.MinValue, "SmallInt", "SmallInt(-32768)"),
            ("SByteMin", HType.I8, sbyte.MinValue, "ShortInt", "ShortInt(-128)"), ("UShortMax", HType.U16, ushort.MaxValue, "Word", "Word(65535)"),
            ("ByteMax", HType.U8, byte.MaxValue, "Byte", "Byte(255)"),
        ];
        ImmutableArray<NlibType> limitsTypes =
        [
            new(NlibTypeKind.Class, "Limits", "Bounds", "Limits.Bounds", Static | Abstract | Sealed)
            {
                Members =
                [
                    .. edges.Select(e => Constant(e.Name, e.Type, e.Value)),
                    Method("Limits.Bounds", "Clamp", HType.I64, Static, new NlibParameter("value", HType.I64, NlibPassing.Value) { HasDefault = true, Default = long.MinValue }),
                ],
            },
            new(NlibTypeKind.Enum, "Limits", "Least", "Limits.Least", None) { Underlying = i32, Members = [Constant("Lowest", least, int.MinValue), Constant("Highest", least, int.MaxValue)] },
            new(NlibTypeKind.Enum, "Limits", "Wide", "Limits.Wide", None) { Underlying = HType.I64, Members = [Constant("Lowest", wide, long.MinValue)] },
        ];
        var limitsManifest = new NlibManifest { Name = "Limits", Version = "1.0", LanguageId = CSharp, Dependencies = [new("NativeCore", coreWritten.Manifest.DeclarationsHash)] };
        var limitsPath = Path.Combine(folder, "Limits.nlib");
        File.WriteAllBytes(limitsPath, Nlib.Write(limitsManifest, [new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(limitsTypes)), .. Rest("Limits")]).Bytes);
        var limitsOptions = new CompilationOptions { DeclaredLibraries = [core, UnitLibrary.Read(limitsPath).Declared!] };
        var limitsUsed = PascalCompilation.Create(SourceText.From("""
            program LimitsUsed;
            uses Limits;
            const
              EqLongMin = Bounds.LongMin = Low(Int64);
              EqLongMax = Bounds.LongMax = High(Int64);
              EqULongMax = Bounds.ULongMax = High(UInt64);
              EqIntMin = Bounds.IntMin = Low(Integer);
              EqUIntMax = Bounds.UIntMax = High(Cardinal);
              EqShortMin = Bounds.ShortMin = Low(SmallInt);
              EqSByteMin = Bounds.SByteMin = Low(ShortInt);
              EqUShortMax = Bounds.UShortMax = High(Word);
              EqByteMax = Bounds.ByteMax = High(Byte);
              EqLowest = Ord(Least.Lowest) = Low(Integer);
              EqHighest = Ord(Least.Highest) = High(Integer);
              SizeLongMin = SizeOf(Bounds.LongMin);
              SizeIntMin = SizeOf(Bounds.IntMin);
            var
              I64: Int64; U64: UInt64; I: Integer; C: Cardinal; S: SmallInt; SB: ShortInt; W: Word; B: Byte; L: Least;
            begin
              I64 := Bounds.LongMin;
              I64 := Bounds.LongMax;
              U64 := Bounds.ULongMax;
              I := Bounds.IntMin;
              C := Bounds.UIntMax;
              S := Bounds.ShortMin;
              SB := Bounds.SByteMin;
              W := Bounds.UShortMax;
              B := Bounds.ByteMax;
              I64 := Bounds.Clamp;
              I64 := Bounds.Clamp(Bounds.LongMin);
              L := Least.Lowest;
              if L = Least.Highest then I := 0;
            end.
            """, Path.Combine(folder, "LimitsUsed.dpr")), limitsOptions);
        var limitsView = limitsUsed.ViewOf("Limits");
        c.Check(limitsView is { Diagnostics.Count: 0 } && limitsUsed.ViewOf("System") is { Diagnostics.Count: 0 },
            $"the view of a C# library's integer constants at their types' edges binds without a diagnostic: {(limitsView is null ? "none" : Said(limitsView.Diagnostics))}");
        c.Check(!limitsUsed.Diagnostics.Any(d => d.Severity >= DiagnosticSeverity.Warning),
            "a program uses each constant at its type's edge, the method of a default of long.MinValue and the enumeration of int.MinValue: "
            + Said(limitsUsed.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning)));
        var limitsText = limitsView?.Text.Text ?? "";
        foreach (var line in edges.Select(e => $"      {e.Name} = {e.Text};")
            .Append("  Least = (Lowest = -2147483648, Highest = 2147483647);").Append("  Wide = record end;")
            .Append("    class function Clamp(value: Int64 = Int64(-9223372036854775808)): Int64; static;"))
            c.Check(limitsText.Contains(line, StringComparison.Ordinal), $"the view of Limits declares [{line}]");
        var boundsType = TypeOf(limitsView, "Bounds");
        foreach (var edge in edges)
        {
            var constant = MembersOf(boundsType, edge.Name).OfType<ConstantSymbol>().FirstOrDefault();
            object expectedValue = edge.Value is ulong unsigned ? unsigned : System.Convert.ToInt64(edge.Value);
            c.Check(constant is not null && Equals(constant.Value, expectedValue), $"the view's Bounds.{edge.Name} is {expectedValue}: {constant?.Value ?? "none"}");
            if (edge.Pascal.Length > 0)
                c.Check(constant is not null && constant.Type == limitsUsed.System.Interface.Find(edge.Pascal)?.OfType<TypeSymbol>().FirstOrDefault(),
                    $"the view's Bounds.{edge.Name} is of Pascal's {edge.Pascal}: {constant?.Type?.Name ?? "none"}");
        }
        var limitsMain = limitsUsed.MainUnit;
        object? ProgramConstant(string name) => (limitsMain?.Implementation.Find(name) ?? limitsMain?.Interface.Find(name))?.OfType<ConstantSymbol>().FirstOrDefault()?.Value;
        foreach (var name in new[] { "EqLongMin", "EqLongMax", "EqULongMax", "EqIntMin", "EqUIntMax", "EqShortMin", "EqSByteMin", "EqUShortMax", "EqByteMax", "EqLowest", "EqHighest" })
            c.Equal(true, ProgramConstant(name), $"a program's {name} of the view's constant is True");
        c.Equal(8L, ProgramConstant("SizeLongMin"), "SizeOf the view's long.MinValue is 8, an Int64's");
        c.Equal(4L, ProgramConstant("SizeIntMin"), "SizeOf the view's int.MinValue is 4, an untyped constant of its value's, as dcc64 37.0 sizes -2147483648");
        var limitsRefused = PascalCompilation.Create(SourceText.From("program LimitsRefused; uses Limits; var W: Wide; begin end.", Path.Combine(folder, "LimitsRefused.dpr")), limitsOptions);
        c.Equal("NP0007 1: 'Limits.Wide' is not usable in Native Pascal: an enumeration of Int64, an underlying type Pascal's enumerations have not",
            Said(limitsRefused.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Error)), "an enumeration of Int64 of long.MinValue is refused with NP0007");
    }
}
