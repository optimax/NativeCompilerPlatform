// A C# library bound by its declarations (TO-DO-PAS "Native Pascal: A C# Library Bound by Its Declarations"; Documents/
// architecture/pascal-csharp-across-draft.md, sections 8.5 and 8.11, item 2), against .nlib files made by hand from declarations
// (Nlib.Write with NlibDeclarations), as ncs writes a C# library's and the native core's: each read for its declarations alone,
// its C# view and lowering never read (their bytes here are neither), and a program given them built; one without declarations,
// one whose declarations cannot be read and one built as a DLL refused with F2048 before anything is compiled; one a uses
// clause names by its file refused with F2048, since a C# library is no unit; and a program that reaches a C# namespace lowered
// against the C# libraries' code (TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code"), a unit built as a .nlib
// and a library that reach one built (TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a Pascal Build"), NP0007
// where npas does not build the case yet; a Pascal class implementing a C# interface (TO-DO-PAS "Native Pascal: A Pascal Class
// Implementing a C# Interface"), E2291 for a method it lacks and NP0007 for one Pascal cannot use.
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster.Text;
using NativePascal.Frontend;
using NativePascal.Frontend.Binding;

namespace PascalSemantics;

static class CSharpLibraryChecks
{
    const string CSharp = "native-csharp";

    public static void Run(Checks c)
    {
        var folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "csharp-libraries")).FullName;
        string Written(string name, NlibManifest manifest, IEnumerable<NlibSection> sections)
        {
            var path = Path.Combine(folder, name);
            File.WriteAllBytes(path, Nlib.Write(manifest, sections).Bytes);
            return path;
        }
        // What ncs writes besides the declarations: its view and lowering, bytes no reader of them would take, and its code.
        NlibSection[] Rest(string name) =>
        [
            new(Nlib.View, CSharp, [0xFF, 0xFE, 0xFD]),
            new("lowering", CSharp, [0xFF, 0xFE, 0xFD]),
            new(Nlib.Code, Nlib.Platform, HnirBinary.Write(new Module(name, CSharp, Verifier.PlatformContract, [], [], [], [], []))),
        ];

        // The core: System.Object, the root, and System.Console's WriteLine; its dependencies the compiler, the references and
        // the source it was made of, by hashes its producer defines.
        ImmutableArray<NlibType> coreTypes =
        [
            new(NlibTypeKind.Class, "System", "Object", "object", NlibModifiers.None)
            {
                Members =
                [
                    new(NlibMemberKind.Constructor, ".ctor", "System.Object..ctor()", NlibModifiers.None, HType.Void),
                    new(NlibMemberKind.Method, "ToString", "System.Object.ToString()", NlibModifiers.Virtual, HType.String),
                ],
            },
            new(NlibTypeKind.Class, "System", "Console", "System.Console", NlibModifiers.Static)
            {
                Members =
                [
                    new(NlibMemberKind.Method, "WriteLine", "System.Console.WriteLine(string)", NlibModifiers.Static, HType.Void)
                        { Parameters = [new NlibParameter("value", HType.String, NlibPassing.Value)] },
                ],
            },
        ];
        var coreManifest = new NlibManifest
        {
            Name = "NativeCore", Version = "1.0", LanguageId = CSharp,
            Dependencies = [new("compiler", new string('a', 64)), new("references", new string('b', 64)), new("source", new string('c', 64))],
        };
        var coreWritten = Nlib.Write(coreManifest, [new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(coreTypes)), .. Rest("NativeCore")]);
        var core = Path.Combine(folder, "NativeCore.nlib");
        File.WriteAllBytes(core, coreWritten.Bytes);

        // A C# library built against the core: an enumeration and a class with a constructor, a virtual method and a property.
        var color = new EnumType("Shapes.Color", (PrimitiveType)HType.I32);
        ImmutableArray<NlibType> shapesTypes =
        [
            new(NlibTypeKind.Enum, "Shapes", "Color", "Shapes.Color", NlibModifiers.None)
            {
                Underlying = HType.I32,
                Members =
                [
                    new(NlibMemberKind.Constant, "Red", "", NlibModifiers.Static, color) { Value = 0 },
                    new(NlibMemberKind.Constant, "Green", "", NlibModifiers.Static, color) { Value = 1 },
                ],
            },
            new(NlibTypeKind.Class, "Shapes", "Circle", "Shapes.Circle", NlibModifiers.None)
            {
                Members =
                [
                    new(NlibMemberKind.Constructor, ".ctor", "Shapes.Circle..ctor(double)", NlibModifiers.None, HType.Void)
                        { Parameters = [new NlibParameter("radius", HType.F64, NlibPassing.Value)] },
                    new(NlibMemberKind.Method, "Area", "Shapes.Circle.Area()", NlibModifiers.Virtual, HType.F64),
                    new(NlibMemberKind.Property, "Radius", "", NlibModifiers.None, HType.F64) { Accessors = ["Shapes.Circle.get_Radius()", ""] },
                ],
            },
            // Classes a Pascal class overrides the methods of (TO-DO-PAS "Native Pascal: Overrides of C# Virtual Methods"): an abstract
            // class of an abstract method, and a class whose override of Circle's Area is sealed, with a method that is not virtual
            // and a virtual one.
            new(NlibTypeKind.Class, "Shapes", "Shape", "Shapes.Shape", NlibModifiers.Abstract)
            {
                Members =
                [
                    new(NlibMemberKind.Constructor, ".ctor", "Shapes.Shape..ctor()", NlibModifiers.Protected, HType.Void),
                    new(NlibMemberKind.Method, "Area", "Shapes.Shape.Area()", NlibModifiers.Abstract, HType.F64),
                ],
            },
            new(NlibTypeKind.Class, "Shapes", "Ring", "Shapes.Ring", NlibModifiers.None)
            {
                Base = new ClassType("Shapes.Circle"),
                Members =
                [
                    new(NlibMemberKind.Constructor, ".ctor", "Shapes.Ring..ctor(double)", NlibModifiers.None, HType.Void)
                        { Parameters = [new NlibParameter("radius", HType.F64, NlibPassing.Value)] },
                    new(NlibMemberKind.Method, "Area", "Shapes.Ring.Area()", NlibModifiers.Override | NlibModifiers.Sealed, HType.F64),
                    new(NlibMemberKind.Method, "Plain", "Shapes.Ring.Plain()", NlibModifiers.None, HType.Void),
                    new(NlibMemberKind.Method, "Scale", "Shapes.Ring.Scale(double)", NlibModifiers.Virtual, HType.Void)
                        { Parameters = [new NlibParameter("by", HType.F64, NlibPassing.Value)] },
                    // A generic virtual method, whose override is NP0007 (TO-DO-PAS "Native Pascal: NP0007's Cases for Classes Derived From C#").
                    new(NlibMemberKind.Method, "Fit", "Shapes.Ring.Fit<T>()", NlibModifiers.Virtual, HType.Void) { TypeParameters = [new NlibTypeParameter("T", [])] },
                    // A virtual method of a parameter Pascal has no type of, which the view declares with its stand-in __Unusable,
                    // an override of which has one NP0007 (TO-DO-PAS "Native Pascal: One NP0007 for an Override Written With a
                    // View's Unusable Parameter Type").
                    new(NlibMemberKind.Method, "Hold", "Shapes.Ring.Hold(int?)", NlibModifiers.Virtual, HType.Void)
                        { Parameters = [new NlibParameter("value", new NullableType(HType.I32), NlibPassing.Value)] },
                ],
            },
            // Interfaces a Pascal class lists (TO-DO-PAS "Native Pascal: A Pascal Class Implementing a C# Interface"): one of a method
            // and a property, and one of a generic method, which Pascal cannot use yet.
            new(NlibTypeKind.Interface, "Shapes", "INamed", "Shapes.INamed", NlibModifiers.None)
            {
                Members =
                [
                    new(NlibMemberKind.Method, "Code", "Shapes.INamed.Code()", NlibModifiers.Abstract, HType.I32),
                    new(NlibMemberKind.Property, "Name", "", NlibModifiers.Abstract, HType.String) { Accessors = ["Shapes.INamed.get_Name()", ""] },
                ],
            },
            new(NlibTypeKind.Interface, "Shapes", "IMaking", "Shapes.IMaking", NlibModifiers.None)
            {
                Members =
                [
                    new(NlibMemberKind.Method, "Make", "Shapes.IMaking.Make<T>()", NlibModifiers.Abstract, HType.Void) { TypeParameters = [new NlibTypeParameter("T", [])] },
                ],
            },
        ];
        var shapesManifest = new NlibManifest
        {
            Name = "Shapes", Version = "1.0", LanguageId = CSharp, Dependencies = [new("NativeCore", coreWritten.Manifest.DeclarationsHash)],
        };
        var shapesDeclarations = new NlibSection(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(shapesTypes));
        var shapes = Written("Shapes.nlib", shapesManifest, [shapesDeclarations, .. Rest("Shapes")]);

        // Each read for its declarations alone: as written, its module not set until a build names it.
        foreach (var (path, name, types) in new[] { (core, "NativeCore", coreTypes), (shapes, "Shapes", shapesTypes) })
        {
            var (library, declared, refused) = UnitLibrary.Read(path);
            c.Check(library is null && refused is null && declared is not null && declared.Name == name && declared.Manifest.LanguageId == CSharp
                && NlibDeclarations.Write(declared.Declarations).AsSpan().SequenceEqual(NlibDeclarations.Write(types)),
                $"{name}'s .nlib, of C#, is read for its declarations alone, as written: {refused}");
        }

        // A program given the core and the library is built, nothing of their views or lowerings read.
        var frontend = new PascalFrontend();
        FrontendResult Built(string name, params string[] libraries) => frontend.Compile(
            new SourceModule(name, [new SourceDocument(Path.Combine(folder, name + ".dpr"), $"program {name}; begin WriteLn(42); end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [.. libraries] });
        var built = Built("GivenCSharp", core, shapes);
        c.Check(built.Succeeded && built.Diagnostics.IsEmpty, "a program given the core's and a C# library's .nlib is built: " + string.Join("; ", built.Diagnostics));

        // A program that reaches a C# namespace (TO-DO-PAS "Native Pascal: C#'s Namespaces as Units") is lowered against the C#
        // libraries' code (TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code"): its module names what it uses of them
        // by their HNIR names and defines none of it, and the build hands the platform's join their code, the core's first.
        foreach (var (name, source, expected) in new[]
        {
            ("UsesShapes", "program UsesShapes; uses Shapes; var C: Circle; begin C := Circle.Create(1.0); WriteLn(C.Area:0:1, C.Radius:0:1); end.",
                new[] { "new Shapes.Circle \"Shapes.Circle..ctor(double)\"(1.0)", "virtual \"Shapes.Circle.Area()\"(", "call \"Shapes.Circle.get_Radius()\"(" }),
            ("ConsoleHi", "program ConsoleHi; begin System.Console.WriteLine('Hi'); end.", new[] { "call \"System.Console.WriteLine(string)\"(\"Hi\")" }),
        })
        {
            var reached = frontend.Compile(new SourceModule(name, [new SourceDocument(Path.Combine(folder, name + ".dpr"), source)]),
                new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
            var listing = reached.Module is { } lowered ? HnirText.Write(lowered, new HnirTextOptions { Spans = false }) : "";
            c.Check(reached.Module is { } module && reached.Diagnostics.IsEmpty && expected.All(text => listing.Contains(text, StringComparison.Ordinal))
                && !module.Classes.Any(d => d.Name.StartsWith("Shapes.", StringComparison.Ordinal) || d.Name == "System.Console")
                && !module.Functions.Any(f => f.Name.StartsWith("Shapes.", StringComparison.Ordinal) || f.Name.StartsWith("System.Console.", StringComparison.Ordinal)),
                $"a program that reaches a C# namespace is lowered against the C# libraries' code by its HNIR names, defining none of it ({name}): "
                + string.Join("; ", reached.Diagnostics.Select(d => $"{d.Id}: {d.Message}")) + "\n" + listing);
            c.Equal("NativeCore, Shapes", string.Join(", ", reached.Join.Take(2).Select(part => part.Name)),
                $"the build hands the join the core's code, then the C# library's ({name})");
        }

        // A Pascal class that lists a C# interface (TO-DO-PAS "Native Pascal: A Pascal Class Implementing a C# Interface"; the across
        // draft's sections 8.6 and 8.11, item 7) implements it by Pascal's rules: its HNIR class lists the library's interface and
        // implements its methods, a property's accessor among them, by the class's methods, a static one through a $intf. thunk
        // and a virtual one itself, none of IInterface's, which the class does not list; the module defines nothing of the
        // interface, its library's code does.
        var implementing = frontend.Compile(new SourceModule("Implementing", [new SourceDocument(Path.Combine(folder, "Implementing.dpr"),
            "program Implementing; uses Shapes; type TNamed = class(TObject, INamed) function Code: Integer; function get_Name: string; virtual; end;"
            + " function TNamed.Code: Integer; begin Result := 7; end; function TNamed.get_Name: string; begin Result := 'n'; end;"
            + " var T: TNamed; N: INamed; begin T := TNamed.Create; N := T; WriteLn(N.Code, N.Name, T is INamed); T.Free; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        var named = implementing.Module?.Classes.FirstOrDefault(d => d.Name == "Implementing.TNamed");
        var namedImplementations = named is null ? "" : string.Join("; ", named.Implementations.Select(i => i.InterfaceMethod + " -> " + i.Function));
        c.Check(implementing.Diagnostics.IsEmpty && named is not null && named.Interfaces.SequenceEqual(["Shapes.INamed"])
            && namedImplementations == "Shapes.INamed.Code() -> $intf.Implementing.TNamed.Code.Shapes.INamed.Code(); Shapes.INamed.get_Name() -> Implementing.TNamed.get_Name"
            && implementing.Module!.Functions.Any(f => f.Name == "$intf.Implementing.TNamed.Code.Shapes.INamed.Code()")
            && !implementing.Module.Interfaces.Any(i => i.Name.StartsWith("Shapes.", StringComparison.Ordinal))
            && !implementing.Module.Functions.Any(f => f.Name.StartsWith("Shapes.", StringComparison.Ordinal)),
            "a Pascal class that lists a C# interface implements its methods by Pascal's rules, none of IInterface's: "
            + string.Join("; ", implementing.Diagnostics.Select(d => $"{d.Id}: {d.Message}")) + " " + namedImplementations);

        // A unit built as a .nlib and a library (a DLL) that reach a C# namespace are built (TO-DO-PAS "Native Pascal: C# Libraries'
        // Parts and Their Order in a Pascal Build"; CSharpPartsChecks has the rest): the unit's manifest names the C# library by its
        // declarations' hash, and its code starts after it; the library joins the core's code and the C# library's.
        var unitNlib = Path.Combine(folder, "ShapesUnit.nlib");
        if (File.Exists(unitNlib)) File.Delete(unitNlib);
        var unitBuilt = frontend.Compile(new SourceModule("ShapesUnit", [new SourceDocument(Path.Combine(folder, "ShapesUnit.pas"),
            "unit ShapesUnit; interface uses Shapes; function Made: Circle; implementation function Made: Circle; begin Result := nil; end; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes], EmitNlib = unitNlib });
        var unitRead = File.Exists(unitNlib) ? UnitLibrary.Read(unitNlib).Library : null;
        c.Check(unitBuilt.Diagnostics.IsEmpty && unitRead is not null
            && unitRead.Manifest.Dependencies.Any(d => d.Name == "Shapes" && d.Hash == NlibLibrary.Read(shapes).Manifest.DeclarationsHash)
            && string.Join(", ", unitRead.Code.InitializeAfter) == "System, Shapes",
            "a unit built as a .nlib that uses a C# namespace names the C# library in its manifest and starts after it: "
            + string.Join("; ", unitBuilt.Diagnostics.Select(d => $"{d.Id}: {d.Message}")) + " " + string.Join(", ", unitRead?.Code.InitializeAfter ?? []));
        var dllBuilt = frontend.Compile(new SourceModule("ShapesDll", [new SourceDocument(Path.Combine(folder, "ShapesDll.dpr"), "library ShapesDll; uses Shapes; var C: Circle; begin C := nil; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        c.Check(dllBuilt.Module is not null && dllBuilt.Diagnostics.All(d => Checks.OfValueFlow(d.Id)) && string.Join(", ", dllBuilt.Join.Select(p => p.Name)) == "NativeCore, Shapes",
            "a library (a DLL) that uses a C# namespace joins the core's code and the C# library's: " + string.Join("; ", dllBuilt.Diagnostics.Select(d => $"{d.Id}: {d.Message}")));

        // A C# class as a Pascal class's ancestor (TO-DO-PAS "Native Pascal: A Pascal Class Derived From a C# Class"; the across
        // draft's sections 8.6 and 8.11, item 13): the HNIR class's base is the C# class's HNIR name, which the module does not
        // define, its library's code does; made by the C# class's constructor, HNIR's New of a base's constructor.
        var derived = frontend.Compile(new SourceModule("Derived", [new SourceDocument(Path.Combine(folder, "Derived.dpr"),
            "program Derived; uses Shapes; type TBig = class(Circle) Extra: Integer; function Area: Double; override; end;"
            + " function TBig.Area: Double; begin Result := Extra; end; var B: TBig; begin B := TBig.Create(2.0); WriteLn(B.Area:0:1); B.Free; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        var big = derived.Module?.Classes.FirstOrDefault(d => d.Name == "Derived.TBig");
        var derivedListing = derived.Module is { } derivedModule ? HnirText.Write(derivedModule) : "";
        c.Check(derived.Diagnostics.IsEmpty && big is { Base: "Shapes.Circle" } && big.Fields.Select(f => f.Name).SequenceEqual(["Extra"])
            && derivedListing.Contains("new Derived.TBig \"Shapes.Circle..ctor(double)\"(2.0)", StringComparison.Ordinal)
            && derived.Module!.Functions.Any(f => f.Name == "Derived.TBig.Area" && f.Overrides == "Shapes.Circle.Area()")
            && !derived.Module.Classes.Any(d => d.Name == "Shapes.Circle"),
            "a Pascal class derived from a C# class is lowered with the C# class as its HNIR class's base, made by its constructor, its override of its"
            + " virtual method: " + string.Join("; ", derived.Diagnostics.Select(d => $"{d.Id}: {d.Message}")) + "\n" + derivedListing);

        // Its constructors (TO-DO-PAS "Native Pascal: Constructors of a Class Derived From C# as HNIR Constructors"; the across
        // draft's sections 8.6 and 8.11, item 15): each an HNIR constructor of its class, no $ctor. function beside it, its
        // inherited call the C# constructor called on Self; made by New of it. NP0007 for a call of the parent's constructor
        // off the body's top level or a second one, for none where the parent has no constructor of no parameters, and for a
        // constructor called on an existing object or by inherited in a method.
        var constructed = frontend.Compile(new SourceModule("Constructed", [new SourceDocument(Path.Combine(folder, "Constructed.dpr"),
            "program Constructed; uses Shapes; type TBig = class(Circle) Extra: Integer; constructor Create(R: Double); end;"
            + " constructor TBig.Create(R: Double); begin Extra := 1; inherited Create(R); end;"
            + " var B: TBig; begin B := TBig.Create(2.0); B.Free; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        var constructedListing = constructed.Module is { } constructedModule ? HnirText.Write(constructedModule) : "";
        var bigCreate = constructed.Module?.Functions.FirstOrDefault(f => f.Name.StartsWith("Constructed.TBig.Create", StringComparison.Ordinal));
        c.Check(constructed.Diagnostics.IsEmpty && bigCreate is { Kind: FunctionKind.Constructor, Owner: "Constructed.TBig" }
            && !constructed.Module!.Functions.Any(f => f.Name.StartsWith("$ctor.Constructed.", StringComparison.Ordinal))
            && constructedListing.Contains($"new Constructed.TBig {bigCreate.Name}(2.0)", StringComparison.Ordinal)
            && constructedListing.Contains("call \"Shapes.Circle..ctor(double)\"(Self, R)", StringComparison.Ordinal),
            "a constructor of a Pascal class derived from a C# class is an HNIR constructor, its inherited call the C# constructor on Self: "
            + string.Join("; ", constructed.Diagnostics.Select(d => $"{d.Id}: {d.Message}")) + "\n" + constructedListing);
        const string oneCall = "a constructor of a class with a C# ancestor calls its parent's constructor once, at its body's top level";
        foreach (var (name, source, expected) in new[]
        {
            ("Twice", "program Twice; uses Shapes; type TBig = class(Circle) constructor Create; end;"
                + " constructor TBig.Create; begin inherited Create(1.0); inherited Create(2.0); end; begin end.",
                $"NP0007: 'Shapes.Circle.Circle(Double)' is not usable in Native Pascal: {oneCall}"),
            ("InIf", "program InIf; uses Shapes; type TBig = class(Circle) constructor Create(B: Boolean); end;"
                + " constructor TBig.Create(B: Boolean); begin if B then inherited Create(1.0); end; begin end.",
                $"NP0007: 'Shapes.Circle.Circle(Double)' is not usable in Native Pascal: {oneCall}"),
            ("None", "program None; uses Shapes; type TBig = class(Circle) constructor Make; end;"
                + " constructor TBig.Make; begin end; begin end.",
                $"NP0007: 'TBig.Make' is not usable in Native Pascal: {oneCall}, and 'Shapes.Circle' has no constructor of no parameters for it to call where it calls none"),
            ("OnObject", "program OnObject; uses Shapes; type TBig = class(Circle) constructor Make; end;"
                + " constructor TBig.Make; begin inherited Create(1.0); end; var B: TBig; begin B := TBig.Make; B.Make; end.",
                "NP0007: 'TBig.Make' is not usable in Native Pascal yet: a constructor of a class with a C# ancestor called on an existing object"),
            ("WithObject", "program WithObject; uses Shapes; type TBig = class(Circle) constructor Make; end;"
                + " constructor TBig.Make; begin inherited Create(1.0); end; var B: TBig; begin B := TBig.Make; with B do Make; end.",
                "NP0007: 'TBig.Make' is not usable in Native Pascal yet: a constructor of a class with a C# ancestor called on an existing object"),
            ("InMethod", "program InMethod; uses Shapes; type TBig = class(Circle) procedure Again; end;"
                + " procedure TBig.Again; begin inherited Create(1.0); end; begin end.",
                "NP0007: 'Shapes.Circle.Circle(Double)' is not usable in Native Pascal yet: a constructor of a class with a C# ancestor called on an existing object"),
        })
        {
            var refused = frontend.Compile(new SourceModule(name, [new SourceDocument(Path.Combine(folder, name + ".dpr"), source)]),
                new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
            c.Equal(expected, string.Join("; ", refused.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), $"NP0007 for a constructor of a class derived from C# ({name})");
        }

        // Its overrides (TO-DO-PAS "Native Pascal: Overrides of C# Virtual Methods"; the across draft's sections 8.6 and 8.11, item
        // 16): an override of a C# virtual method overrides its function; the first Pascal class under a C# class overrides each
        // C# abstract method nothing overrides with a function raising EAbstractError. E2352 for an override of a sealed override
        // (the view's override; final), E2170 of a method that is not virtual, E2037 of one whose parameters differ, E2137 of none.
        var overriding = frontend.Compile(new SourceModule("Overriding", [new SourceDocument(Path.Combine(folder, "Overriding.dpr"),
            "program Overriding; uses Shapes; type TRound = class(Ring) procedure Scale(By: Double); override; end;"
            + " TBlank = class(Shape) constructor Make; end;"
            + " procedure TRound.Scale(By: Double); begin inherited Scale(By); end; constructor TBlank.Make; begin end;"
            + " var R: TRound; B: TBlank; begin R := TRound.Create(1.0); R.Scale(2.0); R.Free; B := TBlank.Make; B.Free; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        var overridingFunctions = overriding.Module?.Functions.Where(f => f.Name.StartsWith("Overriding.", StringComparison.Ordinal)
            || f.Name.StartsWith("$abstract.", StringComparison.Ordinal)).Select(f => $"{f.Name} {f.Kind} {f.Owner} {f.Overrides}") ?? [];
        c.Check(overriding.Diagnostics.IsEmpty && overriding.Module is { } overridingModule
            && overridingModule.Functions.Any(f => f.Name == "Overriding.TRound.Scale" && f.Overrides == "Shapes.Ring.Scale(double)")
            && overridingModule.Functions.Any(f => f.Name == "$abstract.Overriding.TBlank.Shapes.Shape.Area()" && f.Overrides == "Shapes.Shape.Area()"
                && f.Kind == FunctionKind.Virtual && f.Owner == "Overriding.TBlank")
            && !overridingModule.Functions.Any(f => f.Name.StartsWith("$abstract.Overriding.TRound", StringComparison.Ordinal)),
            "a Pascal override of a C# virtual method overrides its function, and the first Pascal class under an abstract C# class fills its abstract method: "
            + string.Join("; ", overriding.Diagnostics.Select(d => $"{d.Id}: {d.Message}")) + "\n" + string.Join("\n", overridingFunctions));
        foreach (var (name, source, expected) in new[]
        {
            ("Final", "program Final; uses Shapes; type TRound = class(Ring) function Area: Double; override; end;"
                + " function TRound.Area: Double; begin Result := 1; end; begin end.", "E2352: Cannot override a final method"),
            ("NotVirtual", "program NotVirtual; uses Shapes; type TRound = class(Ring) procedure Plain; override; end;"
                + " procedure TRound.Plain; begin end; begin end.", "E2170: Cannot override a non-virtual method"),
            ("Differs", "program Differs; uses Shapes; type TRound = class(Ring) procedure Scale(const By: Double); override; end;"
                + " procedure TRound.Scale(const By: Double); begin end; begin end.", "E2037: Declaration of 'Scale' differs from previous declaration"),
            ("NotFound", "program NotFound; uses Shapes; type TRound = class(Ring) procedure Grow; override; end;"
                + " procedure TRound.Grow; begin end; begin end.", "E2137: Method 'Grow' not found in base class"),
        })
        {
            var refused = frontend.Compile(new SourceModule(name, [new SourceDocument(Path.Combine(folder, name + ".dpr"), source)]),
                new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
            c.Equal(expected, string.Join("; ", refused.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), $"an override of a C# method refused ({name})");
        }

        // Its class side (TO-DO-PAS "Native Pascal: The Class Side of a Class Derived From C#"; the across draft's sections 8.6 and
        // 8.11, item 17): through a class reference of a Pascal class that declares no constructor, the C# parent's constructor its
        // lookup finds is HNIR's NewThrough of it, which the platform runs on an object of the class the reference holds; through a
        // class reference of the C# class, R.Create and with R do Create are NP0007, not yet.
        var throughReference = frontend.Compile(new SourceModule("ThroughReference", [new SourceDocument(Path.Combine(folder, "ThroughReference.dpr"),
            "program ThroughReference; uses Shapes; type TBig = class(Circle) end; TBigClass = class of TBig;"
            + " var K: TBigClass; B: TBig; begin K := TBig; B := K.Create(2.0); B.Free; with K do B := Create(3.0); B.Free; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        var throughListing = throughReference.Module is { } throughModule ? HnirText.Write(throughModule) : "";
        c.Check(throughReference.Diagnostics.IsEmpty && throughListing.Contains("\"Shapes.Circle..ctor(double)\", 2.0)", StringComparison.Ordinal)
            && throughListing.Contains("\"Shapes.Circle..ctor(double)\", 3.0)", StringComparison.Ordinal) && throughListing.Contains("new-through(", StringComparison.Ordinal),
            "a C# parent's constructor through a class reference of a Pascal class derived from C# is NewThrough of it: "
            + string.Join("; ", throughReference.Diagnostics.Select(d => $"{d.Id}: {d.Message}")) + "\n" + throughListing);
        var throughCSharp = frontend.Compile(new SourceModule("ThroughCSharp", [new SourceDocument(Path.Combine(folder, "ThroughCSharp.dpr"),
            "program ThroughCSharp; uses Shapes; type CircleClass = class of Circle; var R: CircleClass; C: Circle;"
            + " begin R := Circle; C := R.Create(2.0); with R do C := Create(3.0); end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        c.Equal(string.Join("; ", Enumerable.Repeat("NP0007: 'Shapes.Circle' is not usable in Native Pascal yet: a constructor called through a class reference of a C# class", 2)),
            string.Join("; ", throughCSharp.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), "NP0007 for a constructor through a class reference of a C# class, with R do Create among them");

        // System.Object's services on it (TO-DO-PAS "Native Pascal: System.Object's Services on a Class Derived From C#"; the across
        // draft's sections 8.6 and 8.11, item 18): SysUtils' Supports takes its object for its TObject, as a C# object's, and no other
        // routine does, FreeAndNil and a TObject parameter refusing it as dcc64 37.0 refuses an object of an unrelated class (E2010).
        var notTObject = frontend.Compile(new SourceModule("NotTObject", [new SourceDocument(Path.Combine(folder, "NotTObject.dpr"),
            "program NotTObject; uses System.SysUtils, Shapes; type TBig = class(Circle) end; procedure Take(O: TObject); begin end;"
            + " var B: TBig; begin B := TBig.Create(1.0); if Supports(B, IInterface) then Take(B); FreeAndNil(B); end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        c.Equal(string.Join("; ", Enumerable.Repeat("E2010: Incompatible types: 'TObject' and 'TBig'", 2)),
            string.Join("; ", notTObject.Diagnostics.Where(d => d.Severity == Severity.Error).Select(d => $"{d.Id}: {d.Message}")),
            "Supports takes an object of a Pascal class derived from C# for its TObject, FreeAndNil and a TObject parameter do not");

        // Its destructor (TO-DO-PAS "Native Pascal: The Destructor of a Class Derived From C#"; the across draft's sections 8.6 and 8.11,
        // item 19): destructor Destroy; override; is its class's HNIR destructor, its inherited call at its end nothing, Obj.Destroy
        // HNIR's Free without the test for nil ($destroy.<class>). NP0007 for a destructor of another name or of parameters, one
        // that does not override System.Object's Destroy, and inherited elsewhere than at a destructor's end.
        var destroyed = frontend.Compile(new SourceModule("Destroyed", [new SourceDocument(Path.Combine(folder, "Destroyed.dpr"),
            "program Destroyed; uses Shapes; type TBig = class(Circle) Extra: string; destructor Destroy; override; end;"
            + " destructor TBig.Destroy; begin Extra := ''; inherited; end; var B: TBig; begin B := TBig.Create(2.0); B.Destroy; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        var destroyedListing = destroyed.Module is { } destroyedModule ? HnirText.Write(destroyedModule) : "";
        c.Check(destroyed.Diagnostics.IsEmpty && destroyed.Module!.Functions.Any(f => f.Name == "Destroyed.TBig.Destroy" && f.Kind == FunctionKind.Destructor
                && f.Owner == "Destroyed.TBig" && f.Overrides is null)
            && destroyed.Module.Functions.Any(f => f.Name == "$destroy.Destroyed.TBig" && f.Kind == FunctionKind.Static),
            "a destructor of a Pascal class derived from C# is its HNIR destructor, Destroy on an object HNIR's Free without the test for nil: "
            + string.Join("; ", destroyed.Diagnostics.Select(d => $"{d.Id}: {d.Message}")) + "\n" + destroyedListing);
        const string oneDestructor = "is not usable in Native Pascal: a class with a C# ancestor has one destructor, Destroy; override; without parameters, which runs as its object is freed";
        const string atEnd = "NP0007: 'System.Object.Destroy()' is not usable in Native Pascal: a destructor of a class with a C# ancestor calls its parent's only at its end,"
            + " as its last statement or the last of a finally that ends its body";
        foreach (var (name, source, expected) in new[]
        {
            ("OtherName", "program OtherName; uses Shapes; type TBig = class(Circle) destructor Done; end; destructor TBig.Done; begin end; begin end.",
                $"NP0007: 'TBig.Done' {oneDestructor}"),
            ("Hiding", "program Hiding; uses Shapes; type TBig = class(Circle) destructor Destroy; end; destructor TBig.Destroy; begin end; begin end.",
                $"W1010: Method 'Destroy' hides virtual method of base type 'Object'; NP0007: 'TBig.Destroy' {oneDestructor}"),
            ("Early", "program Early; uses Shapes; type TBig = class(Circle) destructor Destroy; override; end;"
                + " destructor TBig.Destroy; begin inherited; WriteLn('x'); end; begin end.", atEnd),
            ("InMethod", "program InMethod; uses Shapes; type TBig = class(Circle) procedure Again; end;"
                + " procedure TBig.Again; begin inherited Destroy; end; begin end.", atEnd),
        })
        {
            var refused = frontend.Compile(new SourceModule(name, [new SourceDocument(Path.Combine(folder, name + ".dpr"), source)]),
                new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
            c.Equal(expected, string.Join("; ", refused.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), $"NP0007 for a destructor of a class derived from C# ({name})");
        }

        // Its interfaces (TO-DO-PAS "Native Pascal: The Interfaces of a Class Derived From C#"; the across draft's sections 8.6 and
        // 8.11, item 20): an interface it lists is implemented by Pascal's rules, E2291 for a C# interface's method it lacks and for
        // IInterface's methods of a Pascal interface, which its C# base has not.
        foreach (var (name, source, expected) in new[]
        {
            ("DerivedUnnamed", "program DerivedUnnamed; uses Shapes; type TBig = class(Circle, INamed) function Code: Integer; end;"
                + " function TBig.Code: Integer; begin Result := 7; end; begin end.",
                "E2291: Missing implementation of interface method INamed.get_Name"),
            ("DerivedUncounted", "program DerivedUncounted; uses Shapes; type IMine = interface ['{5B0A7E21-3C4D-4E5F-8A9B-0C1D2E3F4A5B}'] procedure Go; end;"
                + " TBig = class(Circle, IMine) procedure Go; end; procedure TBig.Go; begin end; begin end.",
                string.Join("; ", new[] { "QueryInterface", "_AddRef", "_Release" }.Select(method => $"E2291: Missing implementation of interface method IInterface.{method}"))),
        })
        {
            var refused = frontend.Compile(new SourceModule(name, [new SourceDocument(Path.Combine(folder, name + ".dpr"), source)]),
                new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
            c.Equal(expected, string.Join("; ", refused.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), $"E2291 for a listed interface of a class derived from C# ({name})");
        }

        // NP0007's cases for it (TO-DO-PAS "Native Pascal: NP0007's Cases for Classes Derived From C#"; the across draft's sections
        // 8.9 and 8.11, item 21): an override of a generic virtual method, a generic Pascal method's of its name, and raise and an
        // on clause of such a class, until the draft's slices 7 and 8.
        foreach (var (name, source, expected) in new[]
        {
            ("GenericOverride", "program GenericOverride; uses Shapes; type TBig = class(Ring) procedure Fit<T>; override; end;"
                + " procedure TBig.Fit<T>; begin end; begin end.",
                "NP0007: 'Shapes.Ring.Fit<T>()' is not usable in Native Pascal yet: an override of a C# generic virtual method"),
            // An override written with the view's stand-in for a parameter Pascal has no type of: NP0007 at the stand-in, none of
            // its own, its name and the stand-in on lines of their own, where each got one (TO-DO-PAS "Native Pascal: One NP0007
            // for an Override Written With a View's Unusable Parameter Type").
            ("UnusableOverride", "program UnusableOverride; uses Shapes; type TBig = class(Ring) procedure Hold(\n  value: __Unusable); override; end;"
                + "\nprocedure TBig.Hold; begin end; begin end.",
                "NP0007: 'Shapes.__Unusable' is not usable in Native Pascal: the view's stand-in for what Pascal has no type of"),
        })
        {
            var refused = frontend.Compile(new SourceModule(name, [new SourceDocument(Path.Combine(folder, name + ".dpr"), source)]),
                new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
            c.Equal(expected, string.Join("; ", refused.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), $"NP0007 for a class derived from C# ({name})");
        }
        // Slice 8: raise and on clauses of a class derived from a C# class now bind and lower without NP0007.
        var derivedRaised = frontend.Compile(new SourceModule("DerivedRaised", [new SourceDocument(Path.Combine(folder, "DerivedRaised.dpr"),
            "program DerivedRaised; uses Shapes; type TBig = class(Circle) end; begin try raise TBig.Create(1.0); except on E: TBig do; end; end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
        c.Equal("", string.Join("; ", derivedRaised.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), "raise and on of a class derived from C# bind without NP0007 (Slice 8)");

        // A C# interface a Pascal class lists gives E2291 for a method of it the class lacks, not for IInterface's, and NP0007 at
        // the listing for one Pascal cannot use, which the class cannot implement (TO-DO-PAS "Native Pascal: A Pascal Class
        // Implementing a C# Interface").
        foreach (var (name, source, expected) in new[]
        {
            ("Unnamed", "program Unnamed; uses Shapes; type TNamed = class(TObject, INamed) function Code: Integer; end;"
                + " function TNamed.Code: Integer; begin Result := 7; end; begin end.",
                "E2291: Missing implementation of interface method INamed.get_Name"),
            ("Making", "program Making; uses Shapes; type TMaker = class(TObject, IMaking) end; begin end.",
                "NP0007: 'Shapes.IMaking.Make<T>()' is not usable in Native Pascal yet: a generic method of a C# interface, which a Pascal class cannot implement"),
        })
        {
            var refused = frontend.Compile(new SourceModule(name, [new SourceDocument(Path.Combine(folder, name + ".dpr"), source)]),
                new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, shapes] });
            c.Equal(expected, string.Join("; ", refused.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), $"NP0007 where npas does not build the case yet ({name})");
        }

        // Refused with F2048 before anything is compiled: a C# library without declarations, and one whose declarations cannot be read.
        var undeclared = Written("Undeclared.nlib", shapesManifest with { Name = "Undeclared" }, Rest("Undeclared"));
        var damaged = Written("Damaged.nlib", shapesManifest with { Name = "Damaged" }, [new(Nlib.Declarations, Nlib.Platform, [1, 2, 3]), .. Rest("Damaged")]);
        (string What, string Path, string Expected)[] refusals =
        [
            ("a C# library without declarations", undeclared, $"F2048: Bad unit format: '{undeclared}' is a library of native-csharp with no declarations for Native Pascal to bind"),
            ("a C# library whose declarations cannot be read", damaged, $"F2048: Bad unit format: '{damaged}' cannot be read: "),
        ];
        foreach (var (what, path, expected) in refusals)
        {
            var result = Built("Refused", core, path);
            var said = string.Join("; ", result.Diagnostics.Select(d => $"{d.Id}: {d.Message}"));
            c.Check(result.Module is null && result.Diagnostics.Length == 1 && result.Diagnostics[0].Severity == Severity.Error
                && (expected.EndsWith(": ", StringComparison.Ordinal) ? said.StartsWith(expected, StringComparison.Ordinal) : said == expected),
                $"{what} is refused with F2048 before anything is compiled: {said}");
        }
        // A C# library built as a DLL (ncs --target library) is accepted by PascalFrontend and surfaced in FrontendResult.Images.
        var dll = Written("ShapesDll.nlib", shapesManifest with { Name = "ShapesDll", Image = "ShapesDll.dll", LayoutHash = new string('d', 64) },
            [shapesDeclarations, .. Rest("ShapesDll")]);
        var dllResult = frontend.Compile(
            new SourceModule("UsesDll", [new SourceDocument(Path.Combine(folder, "UsesDll.dpr"), "program UsesDll; uses Shapes; begin end.")]),
            new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [core, dll] });
        c.Check(dllResult.Succeeded && dllResult.Images.Any(img => img.Image == "ShapesDll.dll"),
            $"a C# library built as a DLL is accepted by PascalFrontend and listed in Images: {string.Join("; ", dllResult.Diagnostics.Select(d => $"{d.Id}: {d.Message}"))}");

        // A uses clause that names a C# library by its file: F2048, fatal, since it is no unit (its namespaces are).
        var byFile = PascalCompilation.Create(SourceText.From("program ByFile; uses Shapes in 'Shapes.nlib'; begin end.", Path.Combine(folder, "ByFile.dpr")),
            new CompilationOptions());
        c.Equal($"F2048: Bad unit format: '{shapes}' is a library of native-csharp, not a Pascal unit",
            string.Join("; ", byFile.Diagnostics.Select(d => $"{d.Id}: {d.Message}")), "a uses clause naming a C# library by its file");
    }
}
