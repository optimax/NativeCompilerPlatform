// C# libraries' parts and their order in a Pascal build (TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a
// Pascal Build"; Documents/architecture/pascal-csharp-across-draft.md, sections 8.4, 8.5 and 8.11, item 9), against .nlib files
// made by hand from declarations, as ncs writes a C# library's and the core's, and a Pascal unit's .nlib that npas writes: a
// program's initializers listing a C# library's where the order of initialization places it, after the Pascal unit it was built
// against, which the build loads from its .nlib where no uses clause names it, and before the unit whose uses clause names its
// namespace; the join given its code there; a unit built as a .nlib naming the C# libraries its code reaches in its manifest
// and starting after them, and a program built against it; F2613 for a C# library's dependency the build has not (the core's
// saying how to write it) and F2051 for one of another hash; and the core beside npas taken for a uses clause that names one
// of its namespaces where no C# library is given (the draft's section 8.4, question 5's answer (a)).
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Frontend;

namespace PascalSemantics;

static class CSharpPartsChecks
{
    const string CSharp = "native-csharp";

    public static void Run(Checks c)
    {
        var folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "csharp-parts")).FullName;
        var frontend = new PascalFrontend();
        string Said(FrontendResult result) => string.Join("; ", result.Diagnostics.Select(d => $"{d.Id}: {d.Message}"));
        string Source(string name, string text)
        {
            var path = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
            return path;
        }
        FrontendResult Compile(string path, string[] libraries, string? emit = null, string? coreBeside = null, string? coreCache = null)
        {
            if (emit is not null && File.Exists(emit)) File.Delete(emit);
            var used = coreBeside is null && coreCache is null ? frontend : new PascalFrontend { CoreLibrary = coreBeside, CoreCache = coreCache };
            return used.Compile(new SourceModule(Path.GetFileNameWithoutExtension(path), [new SourceDocument(path, File.ReadAllText(path))]),
                new FrontendOptions(Verifier.PlatformCapabilities) { Libraries = [.. libraries], EmitNlib = emit });
        }
        string Written(string name, NlibManifest manifest, ImmutableArray<NlibType> types, Module code)
        {
            var path = Path.Combine(folder, name);
            File.WriteAllBytes(path, Nlib.Write(manifest, [new(Nlib.Declarations, Nlib.Platform, NlibDeclarations.Write(types)),
                new(Nlib.View, CSharp, [0xFF, 0xFE, 0xFD]), new("lowering", CSharp, [0xFF, 0xFE, 0xFD]), new(Nlib.Code, Nlib.Platform, HnirBinary.Write(code))]).Bytes);
            return path;
        }
        static Module Code(string name, params string[] initializers) =>
            new(name, CSharp, Verifier.PlatformContract, [], [], [], [], [.. initializers.Select(i => new Function(i, FunctionKind.Static, null, [], HType.Void, [], new Block([])))])
                { Initializers = [.. initializers] };

        // The core: System.Object, System.Console's WriteLine and an enumeration of a namespace no Pascal unit has (Probes);
        // its dependencies its compiler, references and source, which name no library. And another version of it.
        ImmutableArray<NlibType> coreTypes =
        [
            new(NlibTypeKind.Class, "System", "Object", "object", NlibModifiers.None)
            {
                Members = [new(NlibMemberKind.Constructor, ".ctor", "System.Object..ctor()", NlibModifiers.None, HType.Void)],
            },
            new(NlibTypeKind.Class, "System", "Console", "System.Console", NlibModifiers.Static)
            {
                Members =
                [
                    new(NlibMemberKind.Method, "WriteLine", "System.Console.WriteLine(string)", NlibModifiers.Static, HType.Void)
                        { Parameters = [new NlibParameter("value", HType.String, NlibPassing.Value)] },
                ],
            },
            Enumeration("Probes", "Level", "Low", "High"),
        ];
        var coreManifest = new NlibManifest
        {
            Name = "NativeCore", Version = "1.0", LanguageId = CSharp,
            Dependencies = [new("compiler", new string('a', 64)), new("references", new string('b', 64)), new("source", new string('c', 64))],
        };
        var core = Written("NativeCore.nlib", coreManifest, coreTypes, Code("NativeCore", "NativeCore.$start"));
        var coreHash = NlibLibrary.Read(core).Manifest.DeclarationsHash;
        Directory.CreateDirectory(Path.Combine(folder, "other"));
        var otherCore = Written(Path.Combine("other", "NativeCore.nlib"), coreManifest, [.. coreTypes, Enumeration("Probes", "Extra", "One")], Code("NativeCore", "NativeCore.$start"));

        // A Pascal unit npas writes as a .nlib, Greeter, and another version of it; its source is in a folder of its own, which no
        // program's search reaches.
        var greeterSource = Source(Path.Combine("greeter", "Greeter.pas"),
            "unit Greeter; interface var Greeting: string; function Hello: string; implementation function Hello: string; begin Result := Greeting; end;"
            + " initialization Greeting := 'hello'; end.");
        var greeter = Path.Combine(folder, "greeter", "Greeter.nlib");
        var greeterMade = Compile(greeterSource, [], greeter);
        var greeterRead = File.Exists(greeter) ? UnitLibrary.Read(greeter).Library : null;
        c.Check(greeterMade.Diagnostics.IsEmpty && greeterRead is not null, "npas writes the Pascal unit a C# library is built against: " + Said(greeterMade));
        var greeterHash = greeterRead?.Manifest.DeclarationsHash ?? "";
        var changedSource = Source(Path.Combine("changed", "Greeter.pas"),
            "unit Greeter; interface var Greeting: string; function Hello: string; function Again: string; implementation function Hello: string; begin Result := Greeting; end;"
            + " function Again: string; begin Result := Greeting + Greeting; end; end.");
        var changed = Path.Combine(folder, "changed", "Greeter.nlib");
        Compile(changedSource, [], changed);

        // A C# library built against the core and Greeter: an enumeration and a static class of a static method, and a static
        // initializer, which its code lists.
        ImmutableArray<NlibType> partsTypes =
        [
            Enumeration("Parts", "Mode", "Off", "On"),
            new(NlibTypeKind.Class, "Parts", "Starter", "Parts.Starter", NlibModifiers.Static)
            {
                Members = [new(NlibMemberKind.Method, "Value", "Parts.Starter.Value()", NlibModifiers.Static, HType.String)],
            },
        ];
        var partsManifest = new NlibManifest { Name = "Parts", Version = "1.0", LanguageId = CSharp, Dependencies = [new("NativeCore", coreHash), new("Greeter", greeterHash)] };
        var parts = Written("Parts.nlib", partsManifest, partsTypes, Code("Parts", "Parts.Starter..cctor()"));

        // A program whose first unit names no C# namespace and whose second's implementation uses Parts: the program lists Parts'
        // static initializer after Greeter's initializers, Greeter loaded from its .nlib though no uses clause names it, and before
        // the unit that uses Parts; the join is given the core's code, Greeter's and Parts', in that order.
        Source("PartsFirst.pas", "unit PartsFirst; interface implementation initialization WriteLn('first'); end.");
        Source("PartsUser.pas", "unit PartsUser; interface implementation uses Parts; var S: string; initialization S := Starter.Value; end.");
        var orderProgram = Source("PartsOrder.dpr", "program PartsOrder; uses PartsFirst, PartsUser; begin end.");
        var ordered = Compile(orderProgram, [core, parts, greeter]);
        var initializers = ordered.Module?.Initializers ?? [];
        int At(string name) => initializers.IndexOf(name);
        var greeterStart = greeterRead?.Code.Initializers.FirstOrDefault() ?? "?";
        c.Check(ordered.Module is not null && ordered.Diagnostics.IsEmpty && At("PartsFirst.$initialization") >= 0
            && At("PartsFirst.$initialization") < At(greeterStart) && At(greeterStart) < At("Parts.Starter..cctor()") && At("Parts.Starter..cctor()") < At("PartsUser.$initialization")
            && At("NativeCore.$start") >= 0 && At("NativeCore.$start") < At("Parts.Starter..cctor()"),
            $"a program lists a C# library's initializers after the Pascal unit it was built against and before the unit that uses it: {Said(ordered)}: {string.Join(", ", initializers)}");
        c.Equal("NativeCore, Greeter, Parts", string.Join(", ", ordered.Join.Select(p => p.Name)), "the join is given the core's code, Greeter's and the C# library's in the order of initialization");

        // Greeter's .nlib taken by its hash where the program's folder has another version of its source; that source compiled
        // where no .nlib is given, F2051, the C# library built with another version; F2613 where neither is.
        var besideFolder = Path.Combine("beside", "Greeter.pas");
        Source(besideFolder, File.ReadAllText(changedSource));
        Source(Path.Combine("beside", "PartsUser.pas"), File.ReadAllText(Path.Combine(folder, "PartsUser.pas")));
        var besideProgram = Source(Path.Combine("beside", "PartsBeside.dpr"), "program PartsBeside; uses PartsUser; begin end.");
        var taken = Compile(besideProgram, [core, parts, greeter]);
        c.Check(taken.Module is not null && taken.Diagnostics.IsEmpty && taken.Join.Any(p => p.Name == "Greeter"),
            "a unit a C# library was built against is taken from its .nlib, not from another version of its source beside the program: " + Said(taken));
        c.Equal("F2051: Unit Parts was compiled with a different version of Greeter", Said(Compile(besideProgram, [core, parts])),
            "a unit a C# library was built against compiled from another version of its source");
        c.Equal($"F2613: Unit 'Greeter' not found. Parts was built against it (hash {greeterHash}): name it with -l or --reference, or put it in a folder of"
            + " --library-path or NATIVE_COMPILER_LIBRARIES", Said(Compile(orderProgram, [core, parts])), "a Pascal unit a C# library was built against that the build has not");
        c.Equal("F2051: Unit Parts was compiled with a different version of Greeter", Said(Compile(orderProgram, [core, parts, changed])),
            "a Pascal unit a C# library was built against, of another hash");

        // The core: F2613 where the build has none, saying how to write it; F2051 for another version of it.
        var modeProgram = Source("PartsMode.dpr", "program PartsMode; uses Parts; var M: Mode; begin M := Mode.On; WriteLn(Ord(M)); end.");
        c.Equal($"F2613: Unit 'NativeCore' not found. Parts was built against it (hash {coreHash}): name it with -l or --reference, or put it in a folder of"
            + " --library-path or NATIVE_COMPILER_LIBRARIES, or write it with ncs --emit-core", Said(Compile(modeProgram, [parts, greeter])), "a core a C# library was built against that the build has not");
        c.Equal("F2051: Unit Parts was compiled with a different version of NativeCore", Said(Compile(modeProgram, [otherCore, parts, greeter])),
            "a core of another hash than the one a C# library was built against");

        // A unit built as a .nlib that uses Parts and reaches the core's System.Console by a qualified name: its manifest names both
        // by their declarations' hashes, and its code starts after System, Parts and the core; a program built against it lists
        // Parts' initializer before the unit's.
        var unitSource = Source(Path.Combine("unit", "PartsUnit.pas"),
            "unit PartsUnit; interface implementation uses Parts; procedure Hi; begin System.Console.WriteLine(Starter.Value); end; initialization Hi; end.");
        var unit = Path.Combine(folder, "unit", "PartsUnit.nlib");
        var unitMade = Compile(unitSource, [core, parts, greeter], unit);
        var unitRead = File.Exists(unit) ? UnitLibrary.Read(unit).Library : null;
        c.Check(unitMade.Diagnostics.IsEmpty && unitRead is not null && unitRead.Manifest.Dependencies.Any(d => d.Name == "Parts" && d.Hash == NlibLibrary.Read(parts).Manifest.DeclarationsHash)
            && unitRead.Manifest.Dependencies.Any(d => d.Name == "NativeCore" && d.Hash == coreHash) && string.Join(", ", unitRead.Code.InitializeAfter) == "System, Parts, NativeCore",
            $"a unit built as a .nlib names the C# libraries its code reaches by their hashes and starts after them: {Said(unitMade)}: {string.Join(", ", unitRead?.Code.InitializeAfter ?? [])}");
        var unitProgram = Source(Path.Combine("unit", "client", "UsesPartsUnit.dpr"), "program UsesPartsUnit; uses PartsUnit; begin end.");
        var unitClient = Compile(unitProgram, [unit, core, parts, greeter]);
        var unitStart = unitRead?.Code.Initializers.FirstOrDefault() ?? "?";
        var clientInitializers = unitClient.Module?.Initializers ?? [];
        c.Check(unitClient.Module is not null && unitClient.Diagnostics.IsEmpty && clientInitializers.IndexOf("Parts.Starter..cctor()") >= 0
            && clientInitializers.IndexOf("Parts.Starter..cctor()") < clientInitializers.IndexOf(unitStart),
            $"a program built against a unit's .nlib that uses a C# library starts the library first: {Said(unitClient)}: {string.Join(", ", clientInitializers)}");
        // A unit that reaches the core by a qualified name alone, which its view's uses clauses do not show: a program built against
        // it without the core, F2613.
        var consoleSource = Source(Path.Combine("unit", "ConsoleUnit.pas"),
            "unit ConsoleUnit; interface implementation initialization System.Console.WriteLine('console'); end.");
        var consoleUnit = Path.Combine(folder, "unit", "ConsoleUnit.nlib");
        var consoleMade = Compile(consoleSource, [core], consoleUnit);
        var consoleRead = File.Exists(consoleUnit) ? UnitLibrary.Read(consoleUnit).Library : null;
        c.Check(consoleMade.Diagnostics.IsEmpty && consoleRead is not null && string.Join(", ", consoleRead.Code.InitializeAfter) == "System, NativeCore",
            $"a unit that reaches the core by a qualified name alone starts after it: {Said(consoleMade)}: {string.Join(", ", consoleRead?.Code.InitializeAfter ?? [])}");
        var consoleProgram = Source(Path.Combine("unit", "client", "UsesConsoleUnit.dpr"), "program UsesConsoleUnit; uses ConsoleUnit; begin end.");
        c.Equal($"F2613: Unit 'NativeCore' not found. ConsoleUnit was built against it (hash {coreHash}): name it with -l or --reference, or put it in a folder of"
            + " --library-path or NATIVE_COMPILER_LIBRARIES, or write it with ncs --emit-core", Said(Compile(consoleProgram, [consoleUnit])),
            "a unit built as a .nlib whose C# library the program has not");
        var consoleClient = Compile(consoleProgram, [consoleUnit, core]);
        c.Check(consoleClient.Module is not null && consoleClient.Diagnostics.IsEmpty && consoleClient.Join.Any(p => p.Name == "NativeCore"),
            "a program that reaches C# only through a unit's .nlib joins the core's code: " + Said(consoleClient));

        // The core beside npas (PascalFrontend.CoreLibrary): taken for a uses clause that names one of its namespaces where no C#
        // library is given, its code joined; without it, F2613 for the namespace.
        var probes = Source("UsesProbes.dpr", "program UsesProbes; uses Probes; var L: Level; begin L := Level.High; WriteLn(Ord(L)); end.");
        var beside = Compile(probes, [], coreBeside: core);
        c.Check(beside.Module is not null && beside.Diagnostics.IsEmpty && string.Join(", ", beside.Join.Select(p => p.Name)) == "NativeCore",
            "the core beside npas is taken for a uses clause that names its namespace where no C# library is given: " + Said(beside));
        c.Check(Said(Compile(probes, [])).StartsWith("F2613: Unit 'Probes' not found.", StringComparison.Ordinal), "without the core beside npas, the namespace is not found");

        // The core's cache (PascalFrontend.CoreCache; TO-DO-PAS "npas: The Core Looked For in the Core's Cache Too"): where no
        // core is beside npas, its newest core made for no C# symbols, not a newer one made for some, nor an older one, nor a
        // .nlib that is not a core; the core beside npas first.
        var cache = Path.Combine(folder, "cache");
        if (Directory.Exists(cache)) Directory.Delete(cache, recursive: true);
        Directory.CreateDirectory(cache);
        var now = DateTime.UtcNow;
        string Cached(string name, NlibManifest manifest, ImmutableArray<NlibType> types, TimeSpan age)
        {
            var path = Written(Path.Combine("cache", name), manifest, types, Code(manifest.Name, manifest.Name + ".$start"));
            File.SetLastWriteTimeUtc(path, now - age);
            return path;
        }
        Cached("older.nlib", coreManifest, [.. coreTypes, Enumeration("Probes", "Older", "Two")], TimeSpan.FromMinutes(5));
        Cached("current.nlib", coreManifest, coreTypes, TimeSpan.FromMinutes(2));
        Cached("symbols.nlib", coreManifest with { Defines = ["EXTRA"] }, [.. coreTypes, Enumeration("Probes", "Extra", "One")], TimeSpan.FromMinutes(1));
        Cached("parts.nlib", partsManifest, partsTypes, TimeSpan.Zero);
        var cached = Compile(probes, [], coreCache: cache);
        c.Check(cached.Module is not null && cached.Diagnostics.IsEmpty && string.Join(", ", cached.Join.Select(p => p.Name)) == "NativeCore",
            "the core's cache is looked in where no core is beside npas: " + Said(cached));
        var older = Source("UsesOlder.dpr", "program UsesOlder; uses Probes; var O: Older; begin O := Older.Two; WriteLn(Ord(O)); end.");
        c.Check(Said(Compile(older, [], coreCache: cache)).StartsWith("E2003: Undeclared identifier: 'Older'", StringComparison.Ordinal),
            "of the core's cache, an older core is not taken: " + Said(Compile(older, [], coreCache: cache)));
        var extra = Source("UsesExtra.dpr", "program UsesExtra; uses Probes; var E: Extra; begin E := Extra.One; WriteLn(Ord(E)); end.");
        c.Check(Said(Compile(extra, [], coreCache: cache)).StartsWith("E2003: Undeclared identifier: 'Extra'", StringComparison.Ordinal),
            "of the core's cache, a newer core made for C# symbols is not taken: " + Said(Compile(extra, [], coreCache: cache)));
        var besideFirst = Compile(extra, [], coreBeside: otherCore, coreCache: cache);
        c.Check(besideFirst.Module is not null && besideFirst.Diagnostics.IsEmpty, "the core beside npas is taken before the core's cache: " + Said(besideFirst));
    }

    static NlibType Enumeration(string space, string name, params string[] members)
    {
        var type = new EnumType(space + "." + name, (PrimitiveType)HType.I32);
        return new(NlibTypeKind.Enum, space, name, space + "." + name, NlibModifiers.None)
        {
            Underlying = HType.I32,
            Members = [.. members.Select((member, i) => new NlibMember(NlibMemberKind.Constant, member, "", NlibModifiers.Static, type) { Value = i })],
        };
    }
}
