// Views generated from a library's neutral declarations ("Across" slice 4, Documents/architecture/pascal-csharp-across-draft.md,
// section 6; Documents/architecture/nlib-v1-draft.md, sections 4 and 5): a library of another language, a Pascal unit's .nlib,
// which Native C# binds through C# declarations it writes from the library's declarations section, never from the other language's
// view or lowering: its code's struct definitions are read only for a struct a record's field names that the declarations do not
// declare (a static array's elements), to know whether it holds a custom managed record (Holders). A unit A.B is the namespace
// A.B of its types and the static class A.B.Unit of its routines,
// variables and constants (rule 3), under the root namespace of the module the build names it from (--reference NAME=file.nlib),
// where it names one. Each declaration keeps the HNIR name the declarations give it (CSharpFrontend.t_declaredNames, which
// NameOf, ClassName and the static fields' globals take first), and what C# cannot use (what only the other language can, and
// procedural types and a class's properties until a later slice) is declared too and refused at each use with NCP1010. A
// unit's classes and interfaces are C# classes and interfaces ("Across" slice 5, the draft's section 7.3): a constructor with
// its maker (MakerAttribute), which `new` calls, a destructor marked as one (DestructorAttribute), which a C# class's ~C()
// overrides, and the interfaces a class lists implemented explicitly, its code's implementations standing. A distinct type (the
// draft's section 6.14: Pascal's ByteBool, WordBool and LongBool) is a struct with its declared conversions, which the lowering
// takes as its integer where it is a value and as the EnumType of its HNIR name elsewhere (t_declaredDistinct).
// Bodies are `throw null`: the view is bound for its declarations, never lowered.
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend
{
    /// <summary>
    /// A library of another language, bound by a view generated from its declarations: its file, manifest and declarations;
    /// the root namespace its view is under, the module the build names it from ("" for none); the prefix of its own HNIR
    /// names where the build has two units of its name ("" for none), as Native Pascal renames such a unit's code; and the
    /// library as the platform read it, whose code a program joins (DeclaredViews.Codes).
    /// </summary>
    sealed record Declared(string Path, NlibManifest Manifest, ImmutableArray<NlibType> Types, string Root, string Prefix, NlibLibrary Library)
    {
        /// <summary>
        /// Where it has a prefix, the platform's rule for its own names under it (NlibOwnNames): its unit's name and a dot, but
        /// within another unit's name of the build (Awesome.Text.Sub, MyApp.Awesome.Text); null otherwise (DeclaredViews.Prefixed).
        /// </summary>
        public NlibOwnNames? Names { get; init; }
    }

    /// <summary>
    /// The HNIR names of the generated views' declarations, by their definitions, while Compile runs a build that binds such a
    /// view; null at other times. NameOf, Lowering.ClassName and the static fields' globals take a name here first.
    /// </summary>
    [ThreadStatic] internal static Dictionary<ISymbol, string>? t_declaredNames;

    /// <summary>
    /// The structs of the generated views' distinct types (NlibTypeKind.Distinct; the across draft's section 6.14), by their
    /// definitions, with the integers their values are, while Compile runs a build that binds such a view; null at other times.
    /// The lowering takes such a struct as its integer where it is a value and as the EnumType of its HNIR name elsewhere
    /// (Lowering.Distinct).
    /// </summary>
    [ThreadStatic] internal static Dictionary<ISymbol, PrimitiveType>? t_declaredDistinct;

    /// <summary>
    /// The makers of the generated views' constructors, by the constructors' definitions, while Compile runs a build that binds
    /// such a view ("Across" slice 5, the draft's section 7.4): `new` of one calls its maker. Null at other times.
    /// </summary>
    [ThreadStatic] internal static Dictionary<ISymbol, string>? t_declaredMakers;

    /// <summary>The generated views' destructors, which a C# class's ~C() overrides (the draft's section 7.7); null at other times.</summary>
    [ThreadStatic] internal static HashSet<ISymbol>? t_declaredDestructors;

    /// <summary>
    /// A virtual constructor of a class of another language's unit (Documents/architecture/object-model-v1-draft.md, section 4.5;
    /// the object model's part 3): its slot, by the function that introduced it; the function nearest the class in that slot, which
    /// the override of a C# class derived from the class overrides; its name and the class that declares that function, as its
    /// language names them; and its parameters after the object, of their HNIR types as the build names them.
    /// </summary>
    internal sealed record VirtualConstructor(string Slot, string Function, string Name, string Owner, ImmutableArray<Parameter> Parameters);

    /// <summary>
    /// The virtual constructors of the generated views' classes, each class's own and those it inherits, by the class's HNIR name,
    /// while Compile runs a build that binds such a view (DeclaredViews.VirtualConstructors): every C# class derived from such a
    /// class overrides each (Lowering.VirtualConstructors). Null at other times.
    /// </summary>
    [ThreadStatic] internal static Dictionary<string, ImmutableArray<VirtualConstructor>>? t_declaredVirtualConstructors;

    /// <summary>The generated views' trees, whose members the lowering never names as a class's own (the draft's section 7.8); null at other times.</summary>
    [ThreadStatic] internal static HashSet<SyntaxTree>? t_declaredTrees;

    /// <summary>Whether a symbol is declared in a generated view (t_declaredTrees).</summary>
    internal static bool InDeclaredView(ISymbol symbol) =>
        t_declaredTrees is { } trees && symbol.Locations.Any(l => l.SourceTree is { } tree && trees.Contains(tree));

    /// <summary>Whether a declaration of a generated view is one C# cannot use (DeclaredViews.IsUnusable).</summary>
    internal static bool UnusableInView(ISymbol symbol) => DeclaredViews.IsUnusable(symbol);

    /// <summary>
    /// The program's documents rewritten for extern aliases of named modules (DeclaredViews.Aliased), each with its edits: the
    /// place and length of each edit in the rewritten text, and the length it replaced, for Span to give the source's places.
    /// Null where no document was rewritten.
    /// </summary>
    [ThreadStatic] static Dictionary<SyntaxTree, ImmutableArray<(int Start, int Length, int Replaced)>>? t_aliasEdits;

    /// <summary>A place in a document as its source has it, where the document was rewritten for an extern alias (t_aliasEdits).</summary>
    static int SourcePlace(SyntaxTree tree, int place)
    {
        if (t_aliasEdits is not { } all || !all.TryGetValue(tree, out var edits)) return place;
        int shift = 0;
        foreach (var (start, length, replaced) in edits)
        {
            if (place < start) break;
            // Within an edit: its start in the source.
            if (place < start + length) return start - shift;
            shift += length - replaced;
        }
        return place - shift;
    }

    static class DeclaredViews
    {
        /// <summary>A use of a declaration that C# cannot use ("Across" slice 4, section 6.5).</summary>
        public const string Unusable = "NCP1010";

        /// <summary>The namespace of the attributes that mark the views' declarations, and of the stand-in for a type C# cannot use.</summary>
        const string Marks = "NativeCompiler.Views";
        const string NameMark = "HnirAttribute", UnusableMark = "UnusableAttribute", MakerMark = "MakerAttribute", DestructorMark = "DestructorAttribute";

        /// <summary>The marks' document, bound with the views: the attributes that carry a declaration's HNIR name and why C# cannot use it.</summary>
        const string MarksPath = "NativeCompiler.Views.cs";

        /// <summary>
        /// A library of another language as a build binds it: its declarations, its view's root the module the build names it
        /// from; null, with NC0003, where it has none or they cannot be read.
        /// </summary>
        public static Declared? Read(NlibLibrary read, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
        {
            try
            {
                if (read.Section(Nlib.Declarations) is not { } bytes)
                {
                    diagnostics.Add(new FrontendDiagnostic("NC0003", Severity.Error, $"the library '{read.Path}' ('{read.Manifest.Name}', {read.Manifest.LanguageId}) has no declarations", null));
                    return null;
                }
                return new Declared(read.Path, read.Manifest, NlibDeclarations.Read(bytes), read.Module ?? "", "", read);
            }
            catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException or NlibException)
            {
                diagnostics.Add(new FrontendDiagnostic("NC0003", Severity.Error, $"the library '{read.Path}' cannot be read: {e.Message}", null));
                return null;
            }
        }

        /// <summary>
        /// The libraries, each where the build has two units of its name (from two modules) or where a C# library of the build
        /// records it under its module's prefix (Prefix::Name) with its module's name as the prefix of its own HNIR names
        /// (section 6.3), as Native Pascal's UnitLibrary.OwnNames renames them, and the platform's rule for them (Declared.Names).
        /// </summary>
        public static List<Declared> Prefixed(List<Declared> libraries, IReadOnlySet<string>? recorded = null)
        {
            var result = new List<Declared>();
            foreach (var library in libraries)
            {
                bool twin = libraries.Count(other => string.Equals(other.Manifest.Name, library.Manifest.Name, StringComparison.OrdinalIgnoreCase)) > 1
                    || library.Root.Length > 0 && recorded is not null && recorded.Contains(library.Root + "::" + library.Manifest.Name);
                var prefix = library.Root.Length > 0 ? library.Root : library.Manifest.Name;
                result.Add(twin ? library with { Prefix = prefix, Names = NlibOwnNames.ForUnit(prefix, library.Manifest.Name, libraries.Select(o => o.Manifest.Name)) } : library);
            }
            return result;
        }

        /// <summary>
        /// The name a C# library's manifest records a library it binds to by (section 6.3): its module's name, and, for a unit of one
        /// name from two modules, that name under its prefix, as its code names the unit's own names, since a manifest names each
        /// dependency once.
        /// </summary>
        public static string DependencyName(List<Declared> libraries, NlibManifest manifest)
        {
            foreach (var library in libraries)
                if (ReferenceEquals(library.Manifest, manifest) && library.Prefix.Length > 0) return library.Prefix + "::" + manifest.Name;
            return manifest.Name;
        }

        /// <summary>Whether a library is the one a dependency names: its name (after Prefix::, ignoring case) and its declarations' hash or source hash.</summary>
        static bool Satisfies(NlibManifest library, NlibDependency dependency)
        {
            var separator = dependency.Name.IndexOf("::", StringComparison.Ordinal);
            var name = separator < 0 ? dependency.Name : dependency.Name.Substring(separator + 2);
            return string.Equals(library.Name, name, StringComparison.OrdinalIgnoreCase) && (library.DeclarationsHash == dependency.Hash || library.Source == dependency.Hash);
        }

        /// <summary>
        /// NC0003 for each library of another language that a program's build, or a DLL's, cannot join (section 6.6):
        /// one whose manifest records no source hash, an old .nlib whose code is not platform code (question 6); and each library
        /// one depends on that the build neither names nor found (section 6.4), by its name and the hash recorded, or that it has
        /// with another hash. The build's libraries (all) are those it names and found, of every language.
        /// </summary>
        public static List<FrontendDiagnostic> Unjoinable(List<Declared> libraries, IReadOnlyList<(string Path, string Module, NlibManifest Manifest)> all, string coreDeclarations, bool sharedCore)
        {
            _ = sharedCore;
            var refused = new List<FrontendDiagnostic>();
            void Refuse(string message) => refused.Add(new FrontendDiagnostic("NC0003", Severity.Error, message, null));
            foreach (var library in libraries)
            {
                var named = $"the library '{library.Path}' ('{library.Manifest.Name}', {library.Manifest.LanguageId})";
                if (library.Manifest.Source.Length == 0 || !library.Library.Has(Nlib.Code))
                {
                    Refuse($"{named} has code no C# program can join: a C# library builds against it (--emit-nlib), and a program needs it built again by a compiler that makes its code joinable");
                    continue;
                }
                foreach (var dependency in library.Manifest.Dependencies)
                {
                    if (string.Equals(dependency.Name, NativeLibraries.Core, StringComparison.OrdinalIgnoreCase))
                    {
                        if (dependency.Hash != coreDeclarations)
                            Refuse($"{named} was built against the declarations {dependency.Hash} of '{NativeLibraries.Core}', and this build's '{NativeLibraries.Core}' has {coreDeclarations}: build '{library.Manifest.Name}' again");
                        continue;
                    }
                    if (all.Any(l => Satisfies(l.Manifest, dependency))) continue;
                    var separator = dependency.Name.IndexOf("::", StringComparison.Ordinal);
                    var name = separator < 0 ? dependency.Name : dependency.Name.Substring(separator + 2);
                    var other = all.FirstOrDefault(l => string.Equals(l.Manifest.Name, name, StringComparison.OrdinalIgnoreCase));
                    Refuse(other.Manifest is not null
                        ? $"{named} was built against the library '{dependency.Name}' {dependency.Hash}, and the build's '{other.Manifest.Name}' ('{other.Path}') has {other.Manifest.DeclarationsHash}: build '{library.Manifest.Name}' again against it"
                        : $"{named} needs the library '{dependency.Name}' {dependency.Hash}, which the build neither names nor finds: name it (-l), or its folder (--library-path, NATIVE_COMPILER_LIBRARIES); the run-time library's are built by npas --build-rtl");
                }
            }
            return refused;
        }

        /// <summary>
        /// The code of each library of another language, which a program joins (section 6.6), in the order given: each library's
        /// code section read, and where the build has two units of one name (Prefixed), each one's own names renamed under its
        /// prefix by the platform's rule for them (OwnNames, NlibOwnNames), as Native Pascal's UnitLibrary.OwnNames and Renamed
        /// rename them (section 6.3): what its code defines with the unit's name in it, however derived (a maker, an interface's
        /// thunk), in its code and in the code of the libraries built against it, what those define of it too (a maker of its
        /// class they made); none of them a constant's value (HnirRenaming.Constants).
        /// </summary>
        public static List<Module> Codes(List<Declared> libraries)
        {
            var codes = new List<Module>();
            foreach (var library in libraries)
                codes.Add(library.Library.Section(Nlib.Code) is { } bytes ? HnirBinary.ReadModule(bytes)
                    : throw new NlibException(NlibProblem.Damaged, $"the library '{library.Path}' has no code"));
            for (int t = 0; t < libraries.Count; t++)
            {
                if (OwnNames(libraries[t]) is not { } rule) continue;
                var defined = NlibOwnNames.Defined(codes[t]).ToList();
                for (int i = 0; i < libraries.Count; i++)
                {
                    if (i != t && !libraries[i].Manifest.Dependencies.Any(d => Satisfies(libraries[t].Manifest, d))) continue;
                    codes[i] = HnirRenaming.Rename(codes[i], rule.Map(codes[i], i == t ? defined : defined.Concat(NlibOwnNames.Defined(codes[i]))));
                }
            }
            return codes;
        }

        /// <summary>The platform's rule for a library's own names under its prefix, where it has one (Declared.Names); null otherwise.</summary>
        static NlibOwnNames? OwnNames(Declared library) => library.Names;

        /// <summary>
        /// A name of a library's code as the build names it: under its prefix where it has the unit's name in it (OwnNames), as a
        /// Pascal client of the renamed unit names it, so that a view's constructor calls each twin's own maker
        /// (`$make.VendorB::Awesome.Text.TGreeter.VendorB::Awesome.Text.TGreeter.Create`), where the join would otherwise keep the
        /// first twin's under the name both makers have and put the other's apart (NlibJoin's Apart), out of the views' reach.
        /// </summary>
        static string Own(Declared library, string name) => OwnNames(library)?.Renamed(name) ?? name;

        /// <summary>
        /// A name a library's declarations give, as the build names it: its unit's own under its prefix (Own), and one of a unit of one
        /// name from two modules that the library was built against (by the unit's name and hash, Satisfies) under that unit's prefix,
        /// as Codes renames the library's code with that unit's (section 6.3).
        /// </summary>
        static string BuildName(IReadOnlyList<Declared> libraries, Declared library, string name)
        {
            if (Own(library, name) is var own && own != name) return own;
            foreach (var twin in libraries)
                if (twin.Prefix.Length > 0 && !ReferenceEquals(twin, library) && library.Manifest.Dependencies.Any(d => Satisfies(twin.Manifest, d))
                    && Own(twin, name) is var renamed && renamed != name)
                    return renamed;
            return name;
        }

        /// <summary>The words for a library's language in messages.</summary>
        static string LanguageName(string language) => language == "native-pascal" ? "Pascal" : language;

        /// <summary>
        /// A declared type as the views have it: its declaration, its library, its C# name (global::, its namespace and its outer
        /// types), and why C# cannot use it (null where it can): what only its language can use, or what C# does not use yet.
        /// </summary>
        sealed record ViewType(NlibType Type, Declared? Library, string FullName, string? Why, string Noun, bool IsCSharp = false);

        /// <summary>
        /// The views' documents: the marks', then each library's view, with the library each view is of (null for the marks'), so
        /// that the build knows which library a tree of them is. C# libraries' and the native core's declared types are indexed so
        /// that another language's class derived from a C# class, or a member naming a C# type, binds to them directly.
        /// </summary>
        public static ImmutableArray<(SourceDocument Document, Declared? Library)> Views(IReadOnlyList<Declared> libraries,
            IReadOnlyList<Library>? csharpLibraries = null, ImmutableArray<NlibType> coreTypes = default)
        {
            var types = ViewTypes(libraries, csharpLibraries, coreTypes);
            Holders(libraries, types);
            var documents = ImmutableArray.CreateBuilder<(SourceDocument, Declared?)>();
            documents.Add((new SourceDocument(MarksPath, MarksText()), null));
            foreach (var library in libraries)
                documents.Add((new SourceDocument((library.Root.Length > 0 ? library.Root + "." : "") + library.Manifest.Name + ".view.cs", new Writer(libraries, library, types).Text()), library));
            return documents.ToImmutable();
        }

        /// <summary>The declared types of the libraries, by their HNIR names as the build names them, each with its place in the views and why C# cannot use it.</summary>
        static Dictionary<string, ViewType> ViewTypes(IReadOnlyList<Declared> libraries, IReadOnlyList<Library>? csharpLibraries = null, ImmutableArray<NlibType> coreTypes = default)
        {
            var types = new Dictionary<string, ViewType>(StringComparer.Ordinal);
            if (!coreTypes.IsDefaultOrEmpty)
                foreach (var type in coreTypes)
                {
                    if (type.Kind == NlibTypeKind.Unit || type.HnirName.Length == 0 || !type.TypeParameters.IsEmpty) continue;
                    var full = type.HnirName == "object" ? "global::System.Object"
                        : "global::" + (type.Container.Length > 0 ? type.Container + "." : "") + string.Join(".", type.Name.Split('.').Select(Id));
                    types[type.HnirName] = new ViewType(type, null, full, null, "", IsCSharp: true);
                }
            if (csharpLibraries is not null)
                foreach (var lib in csharpLibraries)
                {
                    if (lib.DeclarationBytes is not { } bytes) continue;
                    foreach (var type in NlibDeclarations.Read(bytes))
                    {
                        if (type.Kind == NlibTypeKind.Unit || type.HnirName.Length == 0 || !type.TypeParameters.IsEmpty) continue;
                        var ns = (lib.Root.Length > 0 ? lib.Root + "." : "") + type.Container;
                        var full = "global::" + (ns.Length > 0 ? ns + "." : "") + string.Join(".", type.Name.Split('.').Select(Id));
                        var view = new ViewType(type, null, full, null, "", IsCSharp: true);
                        types[lib.Prefix.Length > 0 ? lib.Prefix + "::" + type.HnirName : type.HnirName] = view;
                        if (lib.Prefix.Length > 0) types.TryAdd(type.HnirName, view);
                    }
                }
            foreach (var library in libraries)
                foreach (var type in library.Types)
                {
                    if (type.Kind == NlibTypeKind.Unit || type.HnirName.Length == 0) continue;
                    types[Own(library, type.HnirName)] = Typed(library, type);
                }
            Derived(libraries, types);
            return types;
        }

        /// <summary>
        /// The virtual constructors of each class of the libraries (Documents/architecture/object-model-v1-draft.md, section 4.5; the
        /// object model's part 3), found in the declarations alone, by the class's HNIR name as the build names it: its ancestor's
        /// first, then its own, each a Constructor member with Virtual or Override. One with Override takes the place of the nearest
        /// before it of its name (ignoring case, as Pascal names it) and parameters, as the function nearest the class in that slot;
        /// one with Virtual, or an override of none the build declares, is a slot of its own; and one the class lists again from an
        /// ancestor (an inherited constructor, the across draft's section 7.11, item 1) is the ancestor's already. Its parameters'
        /// types are its function's: an enumeration's the integer its code passes, and the names as the build names them (BuildName).
        /// </summary>
        public static Dictionary<string, ImmutableArray<VirtualConstructor>> VirtualConstructors(IReadOnlyList<Declared> libraries)
        {
            var types = ViewTypes(libraries);
            var all = new Dictionary<string, ImmutableArray<VirtualConstructor>>(StringComparer.Ordinal);
            ImmutableArray<VirtualConstructor> Of(string key, ViewType view)
            {
                if (all.TryGetValue(key, out var known)) return known;
                // A class met again while its own are found (an ancestry that loops) adds none.
                all[key] = [];
                var slots = new List<VirtualConstructor>();
                if (view.Type.Base is ClassType { Name: var baseName })
                {
                    var baseKey = BuildName(libraries, view.Library!, baseName);
                    if (!types.TryGetValue(baseKey, out var baseView) && types.TryGetValue(baseName, out baseView)) baseKey = baseName;
                    if (baseView is { Type.Kind: NlibTypeKind.Class, IsCSharp: false }) slots.AddRange(Of(baseKey, baseView));
                }
                var owner = (view.Type.Container.Length > 0 ? view.Type.Container + "." : "") + view.Type.Name;
                foreach (var member in view.Type.Members)
                {
                    if (member.Kind != NlibMemberKind.Constructor || (member.Modifiers & (NlibModifiers.Virtual | NlibModifiers.Override)) == 0
                        || (member.Modifiers & NlibModifiers.Static) != 0)
                        continue;
                    var function = BuildName(libraries, view.Library!, member.HnirName);
                    if (slots.Any(s => s.Function == function)) continue;
                    ImmutableArray<Parameter> parameters = [.. member.Parameters.Select(p => new Parameter(p.Name, Built(p.Type, view.Library!, value: true)) { ByRef = p.Passing != NlibPassing.Value })];
                    var overridden = (member.Modifiers & NlibModifiers.Override) == 0 ? -1
                        : slots.FindLastIndex(s => string.Equals(s.Name, member.Name, StringComparison.OrdinalIgnoreCase) && s.Parameters.Length == parameters.Length
                            && s.Parameters.Zip(parameters).All(p => p.First.Type == p.Second.Type && p.First.ByRef == p.Second.ByRef));
                    if (overridden >= 0) slots[overridden] = slots[overridden] with { Function = function, Owner = owner };
                    else slots.Add(new VirtualConstructor(function, function, member.Name, owner, parameters));
                }
                return all[key] = [.. slots];
            }
            HType Built(HType type, Declared library, bool value) => type switch
            {
                EnumType e when value => e.Underlying,
                EnumType e => e with { Name = BuildName(libraries, library, e.Name) },
                ClassType c => c with { Name = BuildName(libraries, library, c.Name), TypeArguments = [.. c.TypeArguments.Select(a => Built(a, library, false))] },
                InterfaceType i => i with { Name = BuildName(libraries, library, i.Name), TypeArguments = [.. i.TypeArguments.Select(a => Built(a, library, false))] },
                StructType s => s with { Name = BuildName(libraries, library, s.Name), TypeArguments = [.. s.TypeArguments.Select(a => Built(a, library, false))] },
                ClassHandleType h => h with { Class = BuildName(libraries, library, h.Class), TypeArguments = [.. h.TypeArguments.Select(a => Built(a, library, false))] },
                PointerType p => p with { Element = Built(p.Element, library, false) },
                ArrayType a => a with { Element = Built(a.Element, library, false) },
                NullableType n => n with { Value = Built(n.Value, library, false) },
                FixedBufferType f => f with { Element = Built(f.Element, library, false) },
                DelegateType d => d with { Parameters = [.. d.Parameters.Select(p => Built(p, library, true))], Return = Built(d.Return, library, true) },
                _ => type,
            };
            foreach (var (key, view) in types)
                if (view.Type.Kind == NlibTypeKind.Class) Of(key, view);
            return all;
        }

        /// <summary>Whether a declaration of a generated view is one C# cannot use (its Unusable mark), as NCP1010 refuses at a use.</summary>
        public static bool IsUnusable(ISymbol symbol) =>
            symbol.GetAttributes().Any(a => a.AttributeClass is { Name: UnusableMark } mark && mark.ContainingNamespace?.ToDisplayString() == Marks);

        /// <summary>A declared type's place in the views and why C# cannot use it.</summary>
        static ViewType Typed(Declared library, NlibType type)
        {
            var language = LanguageName(library.Manifest.LanguageId);
            var full = "global::" + Namespace(library, type.Container) + "." + string.Join(".", type.Name.Split('.').Select(Id));
            string? why = null;
            string noun = "the " + language + " type";
            if (type.Only is { } only)
            {
                why = $"is a {LanguageName(only.Language)} declaration only {LanguageName(only.Language)} can use: {only.What}";
                noun = $"'{type.Container}.{type.Name}', which only {LanguageName(only.Language)} can use ({only.What})";
                return new ViewType(type, library, full, why, noun);
            }
            switch (type.Kind)
            {
                case NlibTypeKind.Delegate:
                    why = $"is a {language} procedural type, which Native C# does not use yet";
                    noun = $"the {language} procedural type '{type.Container}.{type.Name}', which Native C# does not use yet";
                    break;
                case NlibTypeKind.Struct when IsCustomManaged(type):
                    // A custom managed record: Pascal runs its operators where it copies and ends a value, which C# would not.
                    why = $"is a {language} declaration only {language} can use: a custom managed record";
                    noun = $"'{type.Container}.{type.Name}', which only {language} can use (a custom managed record)";
                    break;
                case NlibTypeKind.Enum when type.Underlying is not PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.I16 or PrimitiveKind.U16
                    or PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.I64 or PrimitiveKind.U64 }:
                    why = $"is a {language} enumeration of an underlying type C# enumerations do not have";
                    noun = $"'{type.Container}.{type.Name}', an enumeration C# cannot declare";
                    break;
                case NlibTypeKind.Distinct when type.Underlying is not PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.I16 or PrimitiveKind.U16
                    or PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.I64 or PrimitiveKind.U64 }:
                    why = $"is a {language} type of its own over a type that is not an integer, which Native C# does not use";
                    noun = $"'{type.Container}.{type.Name}', a type of its own C# cannot declare";
                    break;
            }
            return new ViewType(type, library, full, why, noun);
        }

        /// <summary>
        /// A class whose ancestor, or an interface one of whose bases, the build has no declaration of, or one C# cannot use, cannot be
        /// used either ("Across" slice 5, the draft's section 7.3): marked so, until no more are.
        /// </summary>
        static void Derived(IReadOnlyList<Declared> libraries, Dictionary<string, ViewType> types)
        {
            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var (key, t) in types.ToList())
                {
                    if (t.IsCSharp || t.Why is not null || t.Type.Kind is not (NlibTypeKind.Class or NlibTypeKind.Interface)) continue;
                    var kind = t.Type.Kind == NlibTypeKind.Class ? "class" : "interface";
                    var language = LanguageName(t.Library!.Manifest.LanguageId);
                    var bases = t.Type.Kind == NlibTypeKind.Class
                        ? (t.Type.HnirName == "System.SysUtils.Exception" && types.TryGetValue("System.Exception", out var csEx) && csEx.IsCSharp
                            ? [new ClassType("System.Exception")]
                            : t.Type.Base is { } parent ? [parent] : new List<HType>())
                        : [.. t.Type.Interfaces];
                    foreach (var b in bases)
                    {
                        string? why = CheckBase(b, t.Library!);
                        if (why is null) continue;
                        types[key] = t with { Why = $"is a {language} {kind} that {why}", Noun = $"the {language} {kind} '{t.Type.Container}.{t.Type.Name}', which Native C# cannot use (it {why})" };
                        changed = true;
                        break;
                    }
                }
            }

            string? CheckBase(HType b, Declared library)
            {
                if (b is not (ClassType or InterfaceType)) return $"derives from {b}, which Native C# does not use yet";
                var name = b is ClassType c ? c.Name : ((InterfaceType)b).Name;
                var args = b is ClassType ct ? ct.TypeArguments : ((InterfaceType)b).TypeArguments;
                if (!types.TryGetValue(BuildName(libraries, library, name), out var found) && !types.TryGetValue(name, out found))
                    return $"derives from '{name}', which is in a unit the build does not have";
                if (found.Why is not null) return $"derives from {found.Noun}";
                foreach (var arg in args)
                    if (CheckTypeArg(arg, library) is { } argWhy) return argWhy;
                return null;
            }

            string? CheckTypeArg(HType arg, Declared library)
            {
                switch (arg)
                {
                    case ClassType c:
                        if (!types.TryGetValue(BuildName(libraries, library, c.Name), out var cf) && !types.TryGetValue(c.Name, out cf))
                            return $"names '{c.Name}', which is in a unit the build does not have";
                        if (cf.Why is not null) return $"names {cf.Noun}";
                        foreach (var a in c.TypeArguments) if (CheckTypeArg(a, library) is { } w) return w;
                        return null;
                    case StructType s:
                        if (!types.TryGetValue(BuildName(libraries, library, s.Name), out var sf) && !types.TryGetValue(s.Name, out sf))
                            return $"names '{s.Name}', which is in a unit the build does not have";
                        if (sf.Why is not null) return $"names {sf.Noun}";
                        foreach (var a in s.TypeArguments) if (CheckTypeArg(a, library) is { } w) return w;
                        return null;
                    case InterfaceType i:
                        if (!types.TryGetValue(BuildName(libraries, library, i.Name), out var inf) && !types.TryGetValue(i.Name, out inf))
                            return $"names '{i.Name}', which is in a unit the build does not have";
                        if (inf.Why is not null) return $"names {inf.Noun}";
                        foreach (var a in i.TypeArguments) if (CheckTypeArg(a, library) is { } w) return w;
                        return null;
                    case ArrayType a:
                        return CheckTypeArg(a.Element, library);
                    default:
                        return null;
                }
            }
        }

        /// <summary>A custom managed record: a record with an Initialize, Finalize or Assign operator, whose values Pascal begins, copies and ends by them.</summary>
        static bool IsCustomManaged(NlibType type) =>
            type.Kind == NlibTypeKind.Struct && type.Members.Any(m => m.Kind == NlibMemberKind.Operator && m.Name is "Initialize" or "Finalize" or "Assign");

        /// <summary>
        /// A record without the operators that holds a custom managed record cannot be used either (section 6.5): in a field, a nested
        /// record's, a private field (one without a name, which the declarations give with its type) or a static array's elements,
        /// Pascal begins, copies and ends it through the operators it holds, which C#'s copies and ends of it would not run. Each is
        /// marked so, naming the custom managed record it holds (Held). The views' alone (Views): ViewTypes' other callers ask only of
        /// classes and distinct types.
        /// </summary>
        static void Holders(IReadOnlyList<Declared> libraries, Dictionary<string, ViewType> types)
        {
            var structs = new Dictionary<string, StructDef>?[libraries.Count];
            var read = new bool[libraries.Count];
            foreach (var (key, t) in types.ToList())
            {
                if (t.IsCSharp || t.Why is not null || t.Type.Kind != NlibTypeKind.Struct) continue;
                var seen = new HashSet<string>(StringComparer.Ordinal) { t.FullName };
                if (HeldInFields(t.Type, IndexOf(t.Library!), seen) is not { } held) continue;
                var language = LanguageName(t.Library!.Manifest.LanguageId);
                var what = "a record holding the custom managed record " + held;
                types[key] = t with { Why = $"is a {language} declaration only {language} can use: {what}", Noun = $"'{t.Type.Container}.{t.Type.Name}', which only {language} can use ({what})" };
            }

            int IndexOf(Declared library)
            {
                for (int i = 0; i < libraries.Count; i++)
                    if (ReferenceEquals(libraries[i], library)) return i;
                throw new InvalidOperationException($"the library '{library.Path}' is not the build's");
            }

            // The custom managed record a declared struct's fields hold (not its static ones, globals of its own), as Held names it; null for none.
            string? HeldInFields(NlibType type, int library, HashSet<string> seen)
            {
                foreach (var member in type.Members)
                    if (member.Kind == NlibMemberKind.Field && (member.Modifiers & NlibModifiers.Static) == 0 && Held(member.Type, library, seen) is { } held) return held;
                return null;
            }

            // The custom managed record a field's type of a library holds, quoted by its unit's name and its own, null for none: a struct
            // the build declares, by its declaration; one the library's declarations name without declaring it (a static array's
            // elements, a private type), by its definition in the code, the library's first, then the others' (a static array's struct is
            // defined by the code that uses it): its fields' types, as HNIR's rule of value hooks walks them
            // (InPlaceParameters.HasValueHooks), or itself where none holds a declared one but it names a value hook. Each struct is
            // walked once (seen).
            string? Held(HType type, int library, HashSet<string> seen)
            {
                if (type is FixedBufferType buffer) return Held(buffer.Element, library, seen);
                if (type is not StructType { Name: var name, TypeArguments.IsEmpty: true }) return null;
                if (types.TryGetValue(BuildName(libraries, libraries[library], name), out var view) || types.TryGetValue(name, out view))
                {
                    if (view.IsCSharp || view.Type.Kind != NlibTypeKind.Struct || !seen.Add(view.FullName)) return null;
                    return IsCustomManaged(view.Type) ? $"'{view.Type.Container}.{view.Type.Name}'" : HeldInFields(view.Type, IndexOf(view.Library!), seen);
                }
                for (int i = -1; i < libraries.Count; i++)
                {
                    var at = i < 0 ? library : i;
                    if (i == library || Structs(at) is not { } definitions || !definitions.TryGetValue(name, out var definition)) continue;
                    if (!seen.Add(at.ToString(CultureInfo.InvariantCulture) + ":" + name)) return null;
                    foreach (var field in definition.Fields)
                        if (Held(field.Type, at, seen) is { } held) return held;
                    return definition.ValueInitializer is not null || definition.Assigner is not null || definition.Finalizer is not null ? $"'{name}'" : null;
                }
                return null;
            }

            // A library's structs by their names in its code, read once; null for none: no code, code that is not platform code (Unjoinable),
            // or code that cannot be read, which Codes refuses where a program joins it.
            Dictionary<string, StructDef>? Structs(int library)
            {
                if (read[library]) return structs[library];
                read[library] = true;
                var declared = libraries[library];
                if (declared.Manifest.Source.Length == 0) return null;
                try
                {
                    if (declared.Library.Section(Nlib.Code) is not { } bytes) return null;
                    var definitions = new Dictionary<string, StructDef>(StringComparer.Ordinal);
                    foreach (var definition in HnirBinary.ReadModule(bytes).Structs) definitions.TryAdd(definition.Name, definition);
                    return structs[library] = definitions;
                }
                catch (Exception e) when (e is InvalidDataException or IOException or NlibException)
                {
                    return null;
                }
            }
        }

        /// <summary>A container's namespace in the views: under the library's root where it has one, each part a C# identifier.</summary>
        static string Namespace(Declared library, string container)
        {
            var name = library.Root.Length > 0 ? library.Root + (container.Length > 0 ? "." + container : "") : container;
            return string.Join(".", name.Split('.').Select(Id));
        }

        static string MarksText()
        {
            var text = new StringBuilder();
            text.AppendLine("namespace " + Marks);
            text.AppendLine("{");
            text.AppendLine("    public sealed class " + NameMark + " : global::System.Attribute { public " + NameMark + "(string name) { } }");
            text.AppendLine("    public sealed class " + UnusableMark + " : global::System.Attribute { public " + UnusableMark + "(string why) { } }");
            text.AppendLine("    public sealed class " + MakerMark + " : global::System.Attribute { public " + MakerMark + "(string maker) { } }");
            text.AppendLine("    public sealed class " + DestructorMark + " : global::System.Attribute { public " + DestructorMark + "(string name) { } }");
            text.AppendLine("    public struct Unusable { }");
            text.AppendLine("}");
            return text.ToString();
        }

        /// <summary>
        /// The tables of the views' trees, once bound: each declaration's HNIR name (a type's, a method's or accessor's function's, a
        /// static field's global's), why C# cannot use one, a constructor's maker and the destructors, by the declarations' symbols.
        /// </summary>
        public sealed record ViewTables(Dictionary<ISymbol, string> Names, Dictionary<ISymbol, string> Unusable, Dictionary<ISymbol, string> Makers, HashSet<ISymbol> Destructors);

        public static ViewTables Tables(Compilation compilation, IEnumerable<SyntaxTree> trees)
        {
            var names = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
            var unusable = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
            var makers = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
            var destructors = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (var tree in trees)
            {
                var model = compilation.GetSemanticModel(tree);
                foreach (var node in tree.GetRoot().DescendantNodes())
                {
                    if (node is not (BaseTypeDeclarationSyntax or MethodDeclarationSyntax or ConstructorDeclarationSyntax or OperatorDeclarationSyntax
                        or ConversionOperatorDeclarationSyntax or PropertyDeclarationSyntax or IndexerDeclarationSyntax or AccessorDeclarationSyntax or VariableDeclaratorSyntax))
                        continue;
                    if (model.GetDeclaredSymbol(node) is not { } symbol) continue;
                    foreach (var attribute in symbol.GetAttributes())
                    {
                        if (attribute.AttributeClass is not { } mark || mark.ContainingNamespace?.ToDisplayString() != Marks || attribute.ConstructorArguments.Length != 1
                            || attribute.ConstructorArguments[0].Value is not string value)
                            continue;
                        if (mark.Name == NameMark) names[symbol] = value;
                        else if (mark.Name == UnusableMark) unusable[symbol] = value;
                        else if (mark.Name == MakerMark) makers[symbol] = value;
                        else if (mark.Name == DestructorMark) destructors.Add(symbol);
                    }
                }
            }
            return new ViewTables(names, unusable, makers, destructors);
        }

        /// <summary>
        /// The structs of the libraries' distinct types that C# uses (the across draft's section 6.14), by their symbols in the bound views
        /// (tables), with the integers their values are: each a struct whose HNIR name is a distinct type's of an integer.
        /// </summary>
        public static Dictionary<ISymbol, PrimitiveType> Distinct(IReadOnlyList<Declared> libraries, ViewTables tables)
        {
            var types = ViewTypes(libraries);
            var distinct = new Dictionary<ISymbol, PrimitiveType>(SymbolEqualityComparer.Default);
            foreach (var (symbol, name) in tables.Names)
                if (symbol is INamedTypeSymbol { TypeKind: TypeKind.Struct } && types.TryGetValue(name, out var view)
                    && view is { Why: null, Type: { Kind: NlibTypeKind.Distinct, Underlying: PrimitiveType underlying } })
                    distinct[symbol] = underlying;
            return distinct;
        }

        /// <summary>
        /// NCP1010 at each use, in a program's tree, of a declaration of a generated view that C# cannot use (Tables), naming it and
        /// why, as NativeLibraries.CheckUses reports a use of what a library keeps to itself; and ("Across" slice 5, the draft's section
        /// 7.9) at `new` of a class's constructor that has no maker, and at a method of the program that overrides, or implements, a
        /// declaration C# cannot use.
        /// </summary>
        public static void CheckUses(SemanticModel model, ViewTables tables, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
        {
            var unusable = tables.Unusable;
            var reported = new HashSet<(ISymbol, int)>();
            foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes())
            {
                if (node is TypeDeclarationSyntax declaration && model.GetDeclaredSymbol(declaration) is INamedTypeSymbol { TypeKind: TypeKind.Class } declared)
                    CheckMembers(declared, declaration);
                // Free and FreeAndNil of an interface of another language's unit, whose object its count frees (the draft's section 7.6).
                if (node is InvocationExpressionSyntax invocation && model.GetSymbolInfo(invocation).Symbol is IMethodSymbol { Name: "Free" or "FreeAndNil" } freeing
                    && freeing.ContainingAssembly?.Name == "NativeCSharp.Helpers"
                    && (invocation.ArgumentList.Arguments.Count == 1 ? invocation.ArgumentList.Arguments[0].Expression : (invocation.Expression as MemberAccessExpressionSyntax)?.Expression) is { } freed
                    && model.GetTypeInfo(freed).Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } freedInterface && tables.Names.ContainsKey(freedInterface.OriginalDefinition))
                    diagnostics.Add(new FrontendDiagnostic(Unusable, Severity.Error,
                        $"'{freedInterface.ToDisplayString()}' is an interface of another language's unit, whose object is freed by its count, not by {freeing.Name}", Span(freed.GetLocation())));
                // A qualified name's, a member access's or a call's symbol is its name's, checked there.
                if (node is MemberAccessExpressionSyntax or QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberBindingExpressionSyntax or InvocationExpressionSyntax) continue;
                if (node is not (ExpressionSyntax or ConstructorInitializerSyntax or AttributeSyntax)) continue;
                Check(model.GetSymbolInfo(node).Symbol, node);
                if (node is ExpressionSyntax expression && model.GetConversion(expression).MethodSymbol is { } conversion) Check(conversion, node);
                // A class's constructor made by `new` without a maker: one it inherits, whose maker its unit's .nlib does not have.
                if (node is BaseObjectCreationExpressionSyntax && model.GetSymbolInfo(node).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
                    && tables.Names.ContainsKey(constructor.OriginalDefinition) && constructor.ContainingType.TypeKind == TypeKind.Class
                    && !unusable.ContainsKey(constructor.OriginalDefinition) && !tables.Makers.ContainsKey(constructor.OriginalDefinition) && reported.Add((constructor.OriginalDefinition, node.SpanStart)))
                    diagnostics.Add(new FrontendDiagnostic(Unusable, Severity.Error,
                        $"'{constructor.OriginalDefinition.ToDisplayString()}' has no maker in its unit's .nlib, which makes the objects of the class: a constructor the class inherits has one once the unit is built by an npas that makes inherited constructors' makers",
                        Span(node.GetLocation())));
            }

            // A method of a class of the program that overrides or implements what C# cannot use (a destructor called by its name,
            // a method of an untyped parameter): its language would call it otherwise than C#'s code.
            void CheckMembers(INamedTypeSymbol type, TypeDeclarationSyntax at)
            {
                foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
                {
                    if (method.IsImplicitlyDeclared || !method.Locations.Any(l => l.SourceTree == model.SyntaxTree)) continue;
                    if (method.OverriddenMethod?.OriginalDefinition is { } overridden && unusable.TryGetValue(overridden, out var why) && reported.Add((overridden, method.Locations[0].SourceSpan.Start)))
                        diagnostics.Add(new FrontendDiagnostic(Unusable, Severity.Error, $"'{method.ToDisplayString()}' overrides '{overridden.ToDisplayString()}', which {why}", Span(method.Locations[0])));
                }
                foreach (var i in type.AllInterfaces)
                    foreach (var member in i.GetMembers().OfType<IMethodSymbol>())
                        if (unusable.TryGetValue(member.OriginalDefinition, out var why) && type.FindImplementationForInterfaceMember(member) is IMethodSymbol implementation
                            && implementation.Locations.Any(l => l.SourceTree == model.SyntaxTree) && SymbolEqualityComparer.Default.Equals(implementation.ContainingType, type)
                            && reported.Add((member.OriginalDefinition, implementation.Locations[0].SourceSpan.Start)))
                            diagnostics.Add(new FrontendDiagnostic(Unusable, Severity.Error, $"'{implementation.ToDisplayString()}' implements '{member.OriginalDefinition.ToDisplayString()}', which {why}", Span(implementation.Locations[0])));
            }

            void Check(ISymbol? symbol, SyntaxNode node)
            {
                if (symbol is null) return;
                var definition = symbol.OriginalDefinition;
                if (!unusable.TryGetValue(definition, out var why) || !reported.Add((definition, node.SpanStart))) return;
                diagnostics.Add(new FrontendDiagnostic(Unusable, Severity.Error, $"'{definition.ToDisplayString()}' {why}", Span(node.GetLocation())));
            }
        }

        /// <summary>A unit's name used alone where the build has the unit only under its modules' root namespaces (section 6.3; nlib-v1-draft.md, section 4, rule 4).</summary>
        public const string UnrootedId = "NC0006";

        /// <summary>
        /// A name the build has only under the root namespace of a module it names (section 6.3): a unit of another language's
        /// library (RootedUnits), or a namespace or a type of a C# library's own (TO-DO "Native C#: Two C# Libraries of One Name,
        /// Told Apart by NAME= and extern alias"; NamedLibraries.Declared); its module; what it is ("unit", "namespace" or "type");
        /// and whether it declares a name, which the name after it may be.
        /// </summary>
        public sealed record RootedName(string Name, string Root, string Noun, Func<string, bool> Declares);

        /// <summary>The units of other languages' libraries the build has only under the root namespaces of the modules it names: those it has from no module too excepted.</summary>
        public static List<RootedName> RootedUnits(IReadOnlyList<Declared> libraries) =>
            [.. libraries.Where(l => l.Root.Length > 0 && !libraries.Any(o => o.Root.Length == 0 && string.Equals(o.Manifest.Name, l.Manifest.Name, StringComparison.OrdinalIgnoreCase)))
                .Select(l => new RootedName(l.Manifest.Name, l.Root, "unit", name => Declares(l, name)))];

        /// <summary>
        /// NC0006 beside each of C#'s errors of a name not found (errors, Roslyn's, of a program's tree) at a name the build has only
        /// under the root namespaces of the modules it names (rootedNames; section 6.3), a unit's, or a C# library's namespace or type: a
        /// source that names a unit or namespace of two modules without telling them apart, or one of one named module without its
        /// module, as Native Pascal's NP0004 names the modules. The error is at a part of the name, or at the name after it where that
        /// is one it declares (Unit, one of its types), as in `Awesome.Text.Unit` where the program's own class is `Awesome.Text`.
        /// Roslyn's error stays.
        /// </summary>
        public static void Unrooted(SemanticModel model, IEnumerable<Diagnostic> errors, IReadOnlyList<RootedName> rootedNames, ImmutableArray<FrontendDiagnostic>.Builder diagnostics)
        {
            var rooted = rootedNames.GroupBy(n => n.Name, StringComparer.Ordinal).ToList();
            if (rooted.Count == 0) return;
            var reported = new HashSet<int>();
            foreach (var error in errors)
            {
                if (error.Severity != DiagnosticSeverity.Error || error.Id is not ("CS0103" or "CS0117" or "CS0234" or "CS0246" or "CS0400" or "CS0426")
                    || error.Location.SourceTree != model.SyntaxTree)
                    continue;
                var node = model.SyntaxTree.GetRoot().FindNode(error.Location.SourceSpan, getInnermostNodeForTie: true);
                SimpleNameSyntax? failing = node switch
                {
                    QualifiedNameSyntax q => q.Right,
                    MemberAccessExpressionSyntax m => m.Name,
                    AliasQualifiedNameSyntax a => a.Name,
                    SimpleNameSyntax s => s,
                    _ => null,
                };
                if (failing is null) continue;
                // The whole dotted name the error is in, as its simple names.
                SyntaxNode whole = failing;
                while (whole.Parent is QualifiedNameSyntax or AliasQualifiedNameSyntax || whole.Parent is MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression })
                    whole = whole.Parent;
                if (Parts(whole) is not { } parts) continue;
                var at = parts.IndexOf(failing);
                if (at < 0) continue;
                var names = parts.Select(p => p.Identifier.ValueText).ToList();
                var unit = rooted.Where(g => g.Key.Split('.') is var u && names.Count >= u.Length && names.Take(u.Length).SequenceEqual(u, StringComparer.Ordinal)
                    && (at < u.Length || at == u.Length && g.Any(n => n.Declares(names[at])))).MaxBy(g => g.Key.Length);
                if (unit is null || !reported.Add(failing.SpanStart)) continue;
                var modules = unit.Select(n => n.Root).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
                // A unit, a namespace or a type, or more than one of these where modules of two languages give the name.
                var noun = "a " + string.Join(" or ", unit.Select(n => n.Noun).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
                var first = modules[0];
                diagnostics.Add(new FrontendDiagnostic(UnrootedId, Severity.Error, modules.Count == 1
                    ? $"'{unit.Key}' is {noun} of the module {first}, which C# sees under its root namespace only: name it with its module in front, {first}.{unit.Key}, or {first}::{unit.Key} after extern alias {first};"
                    : $"'{unit.Key}' is {noun} of more than one module ({string.Join(", ", modules)}), which C# sees under each one's root namespace only: name it with its module in front, {first}.{unit.Key}, or {first}::{unit.Key} after extern alias {first};",
                    Span(failing.GetLocation())));
            }

            // A dotted name's simple names, global:: left out; null for another expression.
            static List<SimpleNameSyntax>? Parts(SyntaxNode name) => name switch
            {
                SimpleNameSyntax simple => [simple],
                QualifiedNameSyntax q => Parts(q.Left) is { } left ? [.. left, q.Right] : null,
                AliasQualifiedNameSyntax { Alias.Identifier.ValueText: "global" } a => [a.Name],
                MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } m => Parts(m.Expression) is { } left ? [.. left, m.Name] : null,
                _ => null,
            };
        }

        /// <summary>Whether a unit declares a name in its container: Unit (its free members), or a type's.</summary>
        static bool Declares(Declared library, string name) =>
            name == "Unit" && library.Types.Any(t => t.Kind == NlibTypeKind.Unit && t.Container == library.Manifest.Name)
            || library.Types.Any(t => t.Kind != NlibTypeKind.Unit && t.Container == library.Manifest.Name && t.Name.Split('.')[0] == name);

        /// <summary>
        /// A program's document with each extern alias of a module the build names (roots) taken as that module's root namespace
        /// (section 6.3): the directive replaced by spaces, and each `NAME::X` written `global::NAME.X`; with the edits, each its
        /// place and length in the new text and the length it replaced. The document as it is, and no edits, where it has none.
        /// </summary>
        public static (string Text, ImmutableArray<(int Start, int Length, int Replaced)> Edits) Aliased(SyntaxTree tree, string text, HashSet<string> roots)
        {
            var root = tree.GetRoot();
            var aliases = new HashSet<string>(StringComparer.Ordinal);
            var replacements = new List<(int Start, int Length, string With)>();
            foreach (var directive in root.DescendantNodes().OfType<ExternAliasDirectiveSyntax>())
            {
                var name = directive.Identifier.ValueText;
                if (!roots.Contains(name)) continue;
                aliases.Add(name);
                replacements.Add((directive.SpanStart, directive.Span.Length, new string(' ', directive.Span.Length)));
            }
            if (aliases.Count == 0) return (text, []);
            foreach (var qualified in root.DescendantNodes().OfType<AliasQualifiedNameSyntax>())
            {
                var alias = qualified.Alias.Identifier.ValueText;
                if (!aliases.Contains(alias)) continue;
                // NAME:: up to the name after it.
                replacements.Add((qualified.SpanStart, qualified.Name.SpanStart - qualified.SpanStart, "global::" + alias + "."));
            }
            replacements.Sort((a, b) => a.Start.CompareTo(b.Start));
            var rewritten = new StringBuilder();
            var edits = ImmutableArray.CreateBuilder<(int, int, int)>();
            int from = 0;
            foreach (var (start, length, with) in replacements)
            {
                rewritten.Append(text.Substring(from, start - from));
                edits.Add((rewritten.Length, with.Length, length));
                rewritten.Append(with);
                from = start + length;
            }
            rewritten.Append(text.Substring(from));
            return (rewritten.ToString(), edits.ToImmutable());
        }

        /// <summary>C#'s reserved keywords, which a name of another language is escaped from (@string).</summary>
        static readonly HashSet<string> Keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue", "decimal", "default",
            "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto",
            "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
            "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc",
            "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using",
            "virtual", "void", "volatile", "while",
        };

        /// <summary>A name as a C# identifier: a keyword escaped.</summary>
        static string Id(string name) => Keywords.Contains(name) ? "@" + name : name;

        /// <summary>Whether a name is a C# identifier's: a letter or _ first, then letters, digits and _.</summary>
        static bool IsIdentifier(string name) => name.Length > 0 && (char.IsLetter(name[0]) || name[0] == '_') && name.All(c => char.IsLetterOrDigit(c) || c == '_');

        /// <summary>A parameter's name as a C# identifier: each char no identifier has written _ (Native Pascal's Values$high), which only a named argument would use.</summary>
        static string ParameterId(string name)
        {
            var written = new string(name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());
            return Id(written.Length == 0 || char.IsDigit(written[0]) ? "_" + written : written);
        }

        /// <summary>A string as a C# literal, each char outside printable ASCII escaped by its code.</summary>
        static string Quoted(string value)
        {
            var text = new StringBuilder("\"");
            foreach (var c in value)
            {
                if (c == '"' || c == (char)92) text.Append((char)92).Append(c);
                else if (c < (char)32 || c > (char)126) text.Append((char)92).Append('u').Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
                else text.Append(c);
            }
            return text.Append('"').ToString();
        }

        /// <summary>A primitive type's C# keyword; null for none.</summary>
        static string? Primitive(PrimitiveKind kind) => kind switch
        {
            PrimitiveKind.Bool => "bool",
            PrimitiveKind.Char => "char",
            PrimitiveKind.I8 => "sbyte",
            PrimitiveKind.I16 => "short",
            PrimitiveKind.I32 => "int",
            PrimitiveKind.I64 => "long",
            PrimitiveKind.U8 => "byte",
            PrimitiveKind.U16 => "ushort",
            PrimitiveKind.U32 => "uint",
            PrimitiveKind.U64 => "ulong",
            PrimitiveKind.F32 => "float",
            PrimitiveKind.F64 => "double",
            PrimitiveKind.NInt => "nint",
            PrimitiveKind.NUInt => "nuint",
            _ => null,
        };

        /// <summary>
        /// A constant as a C# constant of its type (a primitive's cast to it, an enumeration's a cast of its integer, a string's
        /// literal, null the type's default); null where C# has no constant of it.
        /// </summary>
        static string? Constant(object? value, HType type, string? enumeration)
        {
            if (type is EnumType e)
                return enumeration is not null && Constant(value, e.Underlying, null) is { } integer ? "(" + enumeration + ")(" + integer + ")" : null;
            if (value is null) return "default";
            if (type is StringType) return value is string s ? Quoted(s) : null;
            if (type is not PrimitiveType { Kind: var kind } || Primitive(kind) is not { } keyword) return null;
            var invariant = CultureInfo.InvariantCulture;
            string? literal = value switch
            {
                bool b => b ? "true" : "false",
                char c => ((int)c).ToString(invariant),
                sbyte n => n.ToString(invariant),
                byte n => n.ToString(invariant),
                short n => n.ToString(invariant),
                ushort n => n.ToString(invariant),
                int n => n.ToString(invariant),
                uint n => n.ToString(invariant) + "U",
                long n => n.ToString(invariant) + "L",
                ulong n => n.ToString(invariant) + "UL",
                float f => float.IsNaN(f) ? "float.NaN" : float.IsPositiveInfinity(f) ? "float.PositiveInfinity" : float.IsNegativeInfinity(f) ? "float.NegativeInfinity" : f.ToString(invariant) + "F",
                double d => double.IsNaN(d) ? "double.NaN" : double.IsPositiveInfinity(d) ? "double.PositiveInfinity" : double.IsNegativeInfinity(d) ? "double.NegativeInfinity" : d.ToString(invariant) + "D",
                _ => null,
            };
            if (literal is null) return null;
            if (kind == PrimitiveKind.Bool) return value is bool ? literal : null;
            if (value is bool) return null;
            return "(" + keyword + ")(" + literal + ")";
        }

        /// <summary>C#'s operator of a neutral role, with how many parameters it takes; null for a role C# has no operator of.</summary>
        static (string Token, int Arity)? Operator(string role) => role switch
        {
            "op_Addition" => ("+", 2),
            "op_Subtraction" => ("-", 2),
            "op_Multiply" => ("*", 2),
            "op_Division" => ("/", 2),
            "op_Modulus" => ("%", 2),
            "op_Equality" => ("==", 2),
            "op_Inequality" => ("!=", 2),
            "op_LessThan" => ("<", 2),
            "op_GreaterThan" => (">", 2),
            "op_LessThanOrEqual" => ("<=", 2),
            "op_GreaterThanOrEqual" => (">=", 2),
            "op_BitwiseAnd" => ("&", 2),
            "op_BitwiseOr" => ("|", 2),
            "op_ExclusiveOr" => ("^", 2),
            "op_LeftShift" => ("<<", 2),
            "op_RightShift" => (">>", 2),
            "op_UnaryNegation" => ("-", 1),
            "op_UnaryPlus" => ("+", 1),
            "op_LogicalNot" => ("!", 1),
            "op_Increment" => ("++", 1),
            "op_Decrement" => ("--", 1),
            _ => null,
        };

        /// <summary>The comparison an operator must be declared with in C# (== with !=, &lt; with &gt;, &lt;= with &gt;=); null for one that needs none.</summary>
        static string? Partner(string role) => role switch
        {
            "op_Equality" => "op_Inequality",
            "op_Inequality" => "op_Equality",
            "op_LessThan" => "op_GreaterThan",
            "op_GreaterThan" => "op_LessThan",
            "op_LessThanOrEqual" => "op_GreaterThanOrEqual",
            "op_GreaterThanOrEqual" => "op_LessThanOrEqual",
            _ => null,
        };

        /// <summary>One library's view as C# source, among the build's libraries (libraries).</summary>
        sealed class Writer(IReadOnlyList<Declared> libraries, Declared library, Dictionary<string, ViewType> types)
        {
            readonly StringBuilder _text = new StringBuilder();
            readonly string _language = LanguageName(library.Manifest.LanguageId);

            /// <summary>A member's type in C#, and why C# cannot use a member of it (null where it can); null where the build has no declaration of it.</summary>
            sealed record TypeText(string Text, string? Why, bool Unsafe);

            public string Text()
            {
                _text.AppendLine("#nullable enable");
                foreach (var container in library.Types.Select(t => t.Container).Distinct(StringComparer.Ordinal))
                {
                    _text.AppendLine("namespace " + Namespace(library, container));
                    _text.AppendLine("{");
                    var inContainer = library.Types.Where(t => t.Container == container).ToList();
                    var unit = inContainer.FirstOrDefault(t => t.Kind == NlibTypeKind.Unit);
                    // A type C# would take for the static class Unit, or for a type it is in, is left out.
                    var named = inContainer.Where(t => t.Kind != NlibTypeKind.Unit && !(unit is not null && t.Name.Split('.')[0] == "Unit")).ToList();
                    // A type declared twice (a forward declaration's and its own) is written once; generic overloads by arity are distinct.
                    var written = new HashSet<(string Name, int Arity)>();
                    foreach (var type in named.Where(t => !t.Name.Contains('.')))
                        if (written.Add((type.Name, type.TypeParameters.Length))) TypeDeclaration(type, named, "    ");
                    if (unit is not null) UnitDeclaration(unit, "    ");
                    _text.AppendLine("}");
                }
                return _text.ToString();
            }

            /// <summary>The C# of a member's type (6.2).</summary>
            TypeText? Of(HType type)
            {
                switch (type)
                {
                    case VoidType:
                        return new TypeText("void", null, false);
                    case PrimitiveType { Kind: var kind } when Primitive(kind) is { } keyword:
                        return new TypeText(keyword, null, false);
                    case StringType:
                        return new TypeText("string?", null, false);
                    case ObjectType:
                        return new TypeText("object?", null, false);
                    case TypeParameterType { Name: var tp }:
                        return new TypeText(Id(tp), null, false);
                    case ArrayType { Element: var element }:
                        if (Of(element) is not { } inner) return null;
                        // An array of arrays: C#'s jagged array, the inner ones without their own annotation.
                        var elementText = inner.Text.EndsWith("[]?", StringComparison.Ordinal) ? inner.Text.Substring(0, inner.Text.Length - 1) : inner.Text;
                        return new TypeText(elementText + "[]?", inner.Why, inner.Unsafe);
                    case EnumType { Name: var name }:
                        return Named(name, []);
                    case StructType { Name: var name, TypeArguments: var sArgs }:
                        return Named(name, sArgs);
                    case ClassType { Name: var name, TypeArguments: var cArgs }:
                        return Named(name, cArgs) ?? new TypeText("global::" + Marks + ".Unusable", $"uses the class '{name}', which is in a unit the build does not have", false);
                    case InterfaceType { Name: var name, TypeArguments: var iArgs }:
                        return Named(name, iArgs) ?? new TypeText("global::" + Marks + ".Unusable", $"uses the interface '{name}', which is in a unit the build does not have", false);
                    // A class reference, HNIR's class(C): C#'s ClassRef<C>, the helper library's (the object model's part 4, Documents/
                    // architecture/object-model-v1-draft.md, section 4.6; Documents/csharp-virtual-constructors.md, section 5).
                    case ClassHandleType { Class: var name, TypeArguments: var hArgs }:
                        if (Named(name, hArgs) is not { } referenced)
                            return new TypeText("global::" + Marks + ".Unusable", $"uses a reference of the class '{name}', which is in a unit the build does not have", false);
                        return new TypeText("global::System.ClassRef<" + referenced.Text.TrimEnd('?') + ">", referenced.Why, false);
                    case DelegateType:
                        return new TypeText("global::" + Marks + ".Unusable", $"uses a {_language} procedural type, which Native C# does not use yet", false);
                    case PointerType { Element: var element }:
                        if (element is VoidType) return new TypeText("void*", null, true);
                        if (element is not (PrimitiveType or PointerType or StructType or EnumType) || Of(element) is not { } pointed) return null;
                        return new TypeText(pointed.Text + "*", pointed.Why, true);
                    default:
                        return new TypeText("global::" + Marks + ".Unusable", $"uses the type {type}, which Native C# cannot declare", false);
                }
            }

            /// <summary>
            /// A named type of the build's views, with optional generic type arguments, and why a member of it is refused; null
            /// where the build has none of the name. A class or an interface C# uses is a reference, which may be null.
            /// </summary>
            TypeText? Named(string name, ImmutableArray<HType> typeArgs)
            {
                if (Find(name) is not { } found) return null;
                var reference = found.Why is null && found.Type.Kind is NlibTypeKind.Class or NlibTypeKind.Interface;
                if (typeArgs.IsEmpty)
                    return new TypeText(found.FullName + (reference ? "?" : ""), found.Why is null ? null : "uses " + found.Noun, false);
                var argTexts = new List<string>(typeArgs.Length);
                string? why = found.Why is null ? null : "uses " + found.Noun;
                bool isUnsafe = false;
                foreach (var arg in typeArgs)
                {
                    if (Of(arg) is not { } argText) return null;
                    argTexts.Add(argText.Text);
                    why ??= argText.Why;
                    isUnsafe |= argText.Unsafe;
                }
                var full = FormatGenericName(found, argTexts);
                return new TypeText(full + (reference ? "?" : ""), why, isUnsafe);
            }

            /// <summary>Formats a generic type reference with type arguments distributed across outer and inner nesting levels.</summary>
            string FormatGenericName(ViewType found, List<string> argTexts)
            {
                if (argTexts.Count == 0) return found.FullName;
                var parts = found.Type.Name.Split('.');
                if (parts.Length == 1 || found.Library is null)
                    return found.FullName + "<" + string.Join(", ", argTexts) + ">";
                var ns = "global::" + Namespace(found.Library, found.Type.Container);
                var arities = new int[parts.Length];
                int total = 0;
                for (int i = 0; i < parts.Length; i++)
                {
                    var prefix = string.Join(".", parts.Take(i + 1));
                    var match = i == parts.Length - 1 ? found.Type
                        : found.Library.Types.FirstOrDefault(t => t.Container == found.Type.Container && t.Name == prefix && !t.TypeParameters.IsEmpty)
                            ?? found.Library.Types.FirstOrDefault(t => t.Container == found.Type.Container && t.Name == prefix);
                    arities[i] = match?.TypeParameters.Length ?? 0;
                    total += arities[i];
                }
                if (total != argTexts.Count) return found.FullName + "<" + string.Join(", ", argTexts) + ">";
                var text = new StringBuilder(ns);
                int pos = 0;
                for (int i = 0; i < parts.Length; i++)
                {
                    text.Append('.').Append(Id(parts[i]));
                    if (arities[i] > 0)
                    {
                        text.Append('<').Append(string.Join(", ", argTexts.Skip(pos).Take(arities[i]))).Append('>');
                        pos += arities[i];
                    }
                }
                return text.ToString();
            }

            /// <summary>C# type parameter list `&lt;T, U&gt;`, or empty for a non-generic declaration.</summary>
            static string TypeParameterList(ImmutableArray<NlibTypeParameter> parameters) =>
                parameters.IsEmpty ? "" : "<" + string.Join(", ", parameters.Select(p => Id(p.Name))) + ">";

            /// <summary>C# `where` constraint clauses for generic type parameters.</summary>
            string ConstraintClauses(ImmutableArray<NlibTypeParameter> parameters)
            {
                if (parameters.IsEmpty) return "";
                var sb = new StringBuilder();
                foreach (var p in parameters)
                {
                    if (p.Constraints.IsEmpty) continue;
                    bool isClass = false, isStruct = false, isUnmanaged = false, isNotNull = false, hasNew = false;
                    var typeConstraints = new List<string>();
                    bool hasClassType = false;
                    foreach (var c in p.Constraints)
                    {
                        switch (c)
                        {
                            case "class": isClass = true; break;
                            case "struct": isStruct = true; break;
                            case "unmanaged": isUnmanaged = true; break;
                            case "notnull": isNotNull = true; break;
                            case "new()": hasNew = true; break;
                            default:
                                if (Find(c) is { Why: null } resolved)
                                {
                                    if (resolved.Type.Kind == NlibTypeKind.Class) hasClassType = true;
                                    typeConstraints.Add(resolved.FullName);
                                }
                                break;
                        }
                    }
                    var parts = new List<string>();
                    if (isUnmanaged) parts.Add("unmanaged");
                    else if (isStruct) parts.Add("struct");
                    else if (isClass && !hasClassType) parts.Add("class");
                    else if (isNotNull && !hasClassType) parts.Add("notnull");
                    parts.AddRange(typeConstraints);
                    if (hasNew && !isStruct && !isUnmanaged) parts.Add("new()");
                    if (parts.Count > 0) sb.Append(" where ").Append(Id(p.Name)).Append(" : ").Append(string.Join(", ", parts));
                }
                return sb.ToString();
            }

            /// <summary>Formats a base class or interface reference (without nullable `?`).</summary>
            string? TypeRefOf(ViewType found, ImmutableArray<HType> typeArgs)
            {
                if (typeArgs.IsEmpty) return found.FullName;
                var argTexts = new List<string>(typeArgs.Length);
                foreach (var arg in typeArgs)
                {
                    if (Of(arg) is not { Why: null } argText) return null;
                    argTexts.Add(argText.Text);
                }
                return FormatGenericName(found, argTexts);
            }

            /// <summary>
            /// The build's view type of an HNIR name: this library's, under its prefix where it has one, or a unit's of one name from two
            /// modules that this library was built against, under that one's prefix (BuildName), else any library's; null for none.
            /// </summary>
            ViewType? Find(string name) => types.TryGetValue(BuildName(libraries, library, name), out var found) || types.TryGetValue(name, out found) ? found : null;

            /// <summary>Whether a member's type is a distinct type of the build's views (section 6.14), a struct in C#.</summary>
            bool IsDistinct(HType type) => type is EnumType { Name: var name } && Find(name) is { Type.Kind: NlibTypeKind.Distinct };

            /// <summary>Whether a constant is 0, or null, the type's default.</summary>
            static bool IsZero(object? value) => value switch
            {
                null => true,
                sbyte n => n == 0, byte n => n == 0, short n => n == 0, ushort n => n == 0, int n => n == 0, uint n => n == 0, long n => n == 0, ulong n => n == 0,
                bool b => !b,
                _ => false,
            };

            /// <summary>The attributes of a declaration: its HNIR name where it has one, and why C# cannot use it where it cannot.</summary>
            string Marked(string hnirName, string? why)
            {
                var text = new StringBuilder();
                if (hnirName.Length > 0) text.Append("[global::").Append(Marks).Append(".Hnir(").Append(Quoted(Own(library, hnirName))).Append(")] ");
                if (why is not null) text.Append("[global::").Append(Marks).Append(".Unusable(").Append(Quoted(why)).Append(")] ");
                return text.ToString();
            }

            static string Simple(NlibType type) => type.Name.Substring(type.Name.LastIndexOf('.') + 1);

            /// <summary>A type of the library, and the types nested in it.</summary>
            void TypeDeclaration(NlibType type, List<NlibType> all, string indent)
            {
                var viewType = types.TryGetValue(Own(library, type.HnirName), out var known) ? known : Typed(library, type);
                var nested = all.Where(t => t.Name.StartsWith(type.Name + ".", StringComparison.Ordinal) && !t.Name[(type.Name.Length + 1)..].Contains('.')).ToList();
                var name = Id(Simple(type));
                if (type.Kind == NlibTypeKind.Class && viewType.Why is null)
                {
                    ClassDeclaration(type, nested, all, indent);
                    return;
                }
                if (type.Kind == NlibTypeKind.Interface && viewType.Why is null)
                {
                    InterfaceDeclaration(type, nested, all, indent);
                    return;
                }
                if (type.Kind == NlibTypeKind.Enum && viewType.Why is null)
                {
                    var underlying = Primitive(((PrimitiveType)type.Underlying!).Kind);
                    _text.Append(indent).Append(Marked(type.HnirName, null)).Append("public enum ").Append(name).Append(" : ").AppendLine(underlying);
                    _text.Append(indent).AppendLine("{");
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var member in type.Members.Where(m => m.Kind == NlibMemberKind.Constant))
                        if (seen.Add(member.Name) && Constant(member.Value, type.Underlying!, null) is { } value)
                            _text.Append(indent).Append("    ").Append(Id(member.Name)).Append(" = ").Append(value).AppendLine(",");
                    _text.Append(indent).AppendLine("}");
                    return;
                }
                // A distinct type (section 6.14): a struct of its HNIR name with its members, its conversions among them, which the
                // lowering takes as its integer where it is a value and as its EnumType elsewhere (Lowering.Distinct).
                if (type.Kind == NlibTypeKind.Distinct && viewType.Why is null)
                {
                    _text.Append(indent).Append(Marked(type.HnirName, null)).Append("public readonly struct ").Append(name).AppendLine();
                    _text.Append(indent).AppendLine("{");
                    Members(type, Simple(type), indent + "    ", isUnit: false);
                    foreach (var inner in nested) TypeDeclaration(inner, all, indent + "    ");
                    _text.Append(indent).AppendLine("}");
                    return;
                }
                // A type C# cannot use: an empty struct of its name, which a use binds to and NCP1010 refuses (section 6.5).
                if (type.Kind != NlibTypeKind.Struct || viewType.Why is not null)
                {
                    _text.Append(indent).Append(Marked("", viewType.Why ?? $"is a {_language} declaration Native C# cannot use")).Append("public struct ").Append(name).Append(TypeParameterList(type.TypeParameters)).AppendLine();
                    _text.Append(indent).AppendLine("{");
                    foreach (var inner in nested) TypeDeclaration(inner, all, indent + "    ");
                    _text.Append(indent).AppendLine("}");
                    return;
                }
                _text.Append(indent).Append(Marked(type.HnirName, null)).Append("public struct ").Append(name).Append(TypeParameterList(type.TypeParameters)).Append(ConstraintClauses(type.TypeParameters)).AppendLine();
                _text.Append(indent).AppendLine("{");
                Members(type, Simple(type), indent + "    ", isUnit: false);
                foreach (var inner in nested) TypeDeclaration(inner, all, indent + "    ");
                _text.Append(indent).AppendLine("}");
            }

            /// <summary>
            /// A class C# uses ("Across" slice 5, the draft's section 7.3): a C# class of its HNIR name derived from its ancestor's view
            /// (TObject's from System.Object), sealed where its declaration is Sealed, listing the interfaces it lists that C# uses; a
            /// hidden constructor that the view's own chain to, so that it compiles whatever its base declares; its members, its
            /// constructors those it inherits too (Members); and each method of each interface it lists, their bases' too, implemented
            /// explicitly, its code's implementations standing.
            /// </summary>
            /// <summary>
            /// Whether <paramref name="type"/> is Pascal's System.SysUtils.Exception being viewed alongside NativeCore's
            /// System.Exception ("Across" slice 8): in the C# view it derives from global::System.Exception so Pascal
            /// exceptions are catchable and throwable in C# without CS0155 and inherit System.Exception's members.
            /// </summary>
            bool IsUnifiedBaseException(NlibType type) =>
                type.HnirName == "System.SysUtils.Exception" && Find("System.Exception") is { IsCSharp: true };

            void ClassDeclaration(NlibType type, List<NlibType> nested, List<NlibType> all, string indent)
            {
                var name = Id(Simple(type));
                var baseView = IsUnifiedBaseException(type) ? Find("System.Exception")
                    : type.Base is ClassType { Name: var baseName } ? Find(baseName) : null;
                var listed = new List<string>();
                if (baseView is not null)
                {
                    var baseArgs = IsUnifiedBaseException(type) ? ImmutableArray<HType>.Empty : ((ClassType)type.Base!).TypeArguments;
                    if (TypeRefOf(baseView, baseArgs) is { } baseRef) listed.Add(baseRef);
                }
                var interfaces = new List<(ViewType View, ImmutableArray<HType> Args, string Ref)>();
                foreach (var i in type.Interfaces)
                    if (i is InterfaceType { Name: var interfaceName, TypeArguments: var ifaceArgs } && Find(interfaceName) is { Why: null, Type.Kind: NlibTypeKind.Interface } found
                        && TypeRefOf(found, ifaceArgs) is { } ifaceRef && !interfaces.Any(known => known.Ref == ifaceRef))
                    {
                        interfaces.Add((found, ifaceArgs, ifaceRef));
                        listed.Add(ifaceRef);
                    }
                // One the declarations mark Sealed (Pascal's class sealed) is sealed, so that a C# class derived from it is CS0509 where
                // it is bound (TO-DO-PAS "Native Pascal: A Sealed Class Marked So in the Declarations, Both Ways").
                var sealedClass = (type.Modifiers & NlibModifiers.Sealed) != 0 ? "public sealed class " : "public class ";
                _text.Append(indent).Append(Marked(type.HnirName, null));
                if ((type.Modifiers & NlibModifiers.Counted) != 0) _text.Append("[global::System.NativeCounted] ");
                _text.Append(sealedClass).Append(name).Append(TypeParameterList(type.TypeParameters));
                if (listed.Count > 0) _text.Append(" : ").Append(string.Join(", ", listed));
                _text.Append(ConstraintClauses(type.TypeParameters));
                _text.AppendLine();
                _text.Append(indent).AppendLine("{");
                var inner = indent + "    ";
                var chain = baseView is null ? "" : baseView.IsCSharp ? CSharpBaseChain(baseView.Type) : " : base(default(global::" + Marks + ".Unusable))";
                _text.Append(inner).Append(Marked("", "is the view's own constructor, which the view's constructors chain to")).Append("protected ").Append(name)
                    .Append("(global::" + Marks + ".Unusable _)").Append(chain).AppendLine(" { }");
                Members(type, Simple(type), inner, isUnit: false, chain);
                var implemented = new HashSet<string>(StringComparer.Ordinal);
                foreach (var (view, args, ifaceRef) in interfaces) ExplicitImplementations(view, args, ifaceRef, inner, implemented);
                foreach (var t in nested) TypeDeclaration(t, all, inner);
                _text.Append(indent).AppendLine("}");
            }

            /// <summary>An interface C# uses: its bases that C# uses, its GUID as an attribute (decision 3), and its methods (InterfaceMethods).</summary>
            void InterfaceDeclaration(NlibType type, List<NlibType> nested, List<NlibType> all, string indent)
            {
                var bases = new List<string>();
                foreach (var b in type.Interfaces)
                    if (b is InterfaceType { Name: var baseName, TypeArguments: var baseArgs } && Find(baseName) is { Why: null, Type.Kind: NlibTypeKind.Interface } found
                        && TypeRefOf(found, baseArgs) is { } baseRef && !bases.Contains(baseRef))
                        bases.Add(baseRef);
                _text.Append(indent).Append(Marked(type.HnirName, null));
                if (type.Guid is { } guid) _text.Append("[global::System.Runtime.InteropServices.Guid(").Append(Quoted(guid)).Append(")] ");
                _text.Append("public interface ").Append(Id(Simple(type))).Append(TypeParameterList(type.TypeParameters));
                if (bases.Count > 0) _text.Append(" : ").Append(string.Join(", ", bases));
                _text.Append(ConstraintClauses(type.TypeParameters));
                _text.AppendLine();
                _text.Append(indent).AppendLine("{");
                foreach (var (member, result, parameters, isUnsafe, why) in InterfaceMethods(type))
                    _text.Append(indent).Append("    ").Append(Marked(member.HnirName, why)).Append(isUnsafe ? "unsafe " : "").Append(result).Append(' ').Append(Id(member.Name))
                        .Append(TypeParameterList(member.TypeParameters)).Append('(').Append(parameters).Append(')').Append(ConstraintClauses(member.TypeParameters)).AppendLine(";");
                foreach (var t in nested) TypeDeclaration(t, all, indent + "    ");
                _text.Append(indent).AppendLine("}");
            }

            /// <summary>The methods an interface's view declares: those of a name C# has an identifier of and types it can write, each once by its C# signature.</summary>
            List<(NlibMember Member, string Result, string Parameters, bool Unsafe, string? Why)> InterfaceMethods(NlibType type, Dictionary<string, HType>? substitution = null)
            {
                var methods = new List<(NlibMember, string, string, bool, string?)>();
                var signatures = new HashSet<string>(StringComparer.Ordinal);
                HType Sub(HType t) => substitution is { Count: > 0 } ? Generic.Substitute(t, substitution) : t;
                foreach (var member in type.Members)
                {
                    if (member.Kind != NlibMemberKind.Method || !IsIdentifier(member.Name) || (member.Modifiers & NlibModifiers.Static) != 0 || Of(Sub(member.Type)) is not { } result) continue;
                    var subParams = substitution is { Count: > 0 } ? [.. member.Parameters.Select(p => p with { Type = Sub(p.Type) })] : member.Parameters;
                    if (Parameters(subParams, out var parametersWhy, out var parametersUnsafe, out var key) is not { } parameters
                        || !signatures.Add(member.Name + (member.TypeParameters.IsEmpty ? "" : "`" + member.TypeParameters.Length) + "(" + key + ")")) continue;
                    var only = member.Only is { } o ? $"is a {LanguageName(o.Language)} declaration only {LanguageName(o.Language)} can use: {o.What}" : null;
                    methods.Add((member, result.Text, parameters, result.Unsafe || parametersUnsafe, only ?? result.Why ?? parametersWhy));
                }
                return methods;
            }

            /// <summary>The explicit implementations of an interface's methods and its bases', each once (implemented), which a class's view declares.</summary>
            void ExplicitImplementations(ViewType implementedInterface, ImmutableArray<HType> typeArgs, string ifaceRef, string indent, HashSet<string> implemented)
            {
                if (!implemented.Add(ifaceRef)) return;
                Dictionary<string, HType>? map = null;
                if (!typeArgs.IsEmpty && !implementedInterface.Type.TypeParameters.IsEmpty)
                {
                    map = new Dictionary<string, HType>(StringComparer.Ordinal);
                    int offset = typeArgs.Length - implementedInterface.Type.TypeParameters.Length;
                    for (int i = 0; i < implementedInterface.Type.TypeParameters.Length && offset + i < typeArgs.Length; i++)
                        if (offset + i >= 0) map[implementedInterface.Type.TypeParameters[i].Name] = typeArgs[offset + i];
                }
                foreach (var (member, result, parameters, isUnsafe, _) in InterfaceMethods(implementedInterface.Type, map))
                    _text.Append(indent).Append(isUnsafe ? "unsafe " : "").Append(result).Append(' ').Append(ifaceRef).Append('.').Append(Id(member.Name))
                        .Append(TypeParameterList(member.TypeParameters)).Append('(').Append(parameters).AppendLine(") => throw null;");
                foreach (var b in implementedInterface.Type.Interfaces)
                    if (b is InterfaceType { Name: var baseName, TypeArguments: var baseArgs } && Find(baseName) is { Why: null, Type.Kind: NlibTypeKind.Interface } found)
                    {
                        var subArgs = map is { Count: > 0 } ? [.. baseArgs.Select(a => Generic.Substitute(a, map))] : baseArgs;
                        if (TypeRefOf(found, subArgs) is { } baseRef) ExplicitImplementations(found, subArgs, baseRef, indent, implemented);
                    }
            }

            /// <summary>The `: base(...)` chain for a view class derived from a C# class, which has no hidden Unusable constructor.</summary>
            string CSharpBaseChain(NlibType csharpBase)
            {
                if (csharpBase.HnirName == "object") return "";
                var ctors = csharpBase.Members.Where(m => m.Kind == NlibMemberKind.Constructor && (m.Modifiers & NlibModifiers.Static) == 0).ToList();
                if (ctors.Count == 0 || ctors.Any(c => c.Parameters.IsEmpty)) return " : base()";
                foreach (var ctor in ctors)
                {
                    var args = new List<string>();
                    bool ok = true;
                    foreach (var p in ctor.Parameters)
                    {
                        if (p.Passing == NlibPassing.Ref || Of(p.Type) is not { Why: null } type)
                        {
                            ok = false;
                            break;
                        }
                        args.Add(p.Passing == NlibPassing.Out ? "out _" : "default(" + type.Text + ")");
                    }
                    if (ok) return " : base(" + string.Join(", ", args) + ")";
                }
                return " : base()";
            }

            /// <summary>
            /// The constructors a class inherits that its view declares besides those the declarations list: its base's view's, its own
            /// and those it inherits, of a name the class lists none of (Pascal's names, ignoring case), each with its function and no
            /// maker, so that a C# constructor can chain to one; which adds nothing to declarations that list the overload set
            /// Pascal's lookup gives (the draft's section 7.11, item 1).
            /// </summary>
            List<NlibMember> InheritedConstructors(NlibType type)
            {
                var inherited = new List<NlibMember>();
                if (IsUnifiedBaseException(type)) return inherited;
                if (type.Base is not ClassType { Name: var baseName } || Find(baseName) is not { Why: null, IsCSharp: false } baseView) return inherited;
                var own = new HashSet<string>(type.Members.Where(m => m.Kind == NlibMemberKind.Constructor).Select(m => m.Name), StringComparer.OrdinalIgnoreCase);
                foreach (var m in baseView.Type.Members.Where(m => m.Kind == NlibMemberKind.Constructor).Select(m => m with { HnirName = Own(baseView.Library!, m.HnirName) }).Concat(InheritedConstructors(baseView.Type)))
                    if (!own.Contains(m.Name)) inherited.Add(m with { Maker = "" });
                return inherited;
            }

            /// <summary>
            /// A class's method's access and dispatch in C#: protected or public; static; for a virtual one, override where an ancestor's
            /// view declares the method it overrides, of the access of the one that introduced it, System.Object's ToString and
            /// GetHashCode overridden by the root's of their signatures (the draft's section 7.2), else virtual, an abstract one too,
            /// which a Pascal class's object may have.
            /// </summary>
            (string Access, string Dispatch) MethodModifiers(NlibType owner, NlibMember member, string key, string result)
            {
                var access = (member.Modifiers & NlibModifiers.Protected) != 0 ? "protected " : "public ";
                if ((member.Modifiers & NlibModifiers.Static) != 0) return (access, "static ");
                if ((member.Modifiers & (NlibModifiers.Virtual | NlibModifiers.Abstract | NlibModifiers.Override)) == 0) return (access, "");
                if (owner.Base is null && member.Parameters.IsEmpty && (member.Name == "ToString" && result == "string?" || member.Name == "GetHashCode" && result == "int"))
                    return ("public ", "override ");
                if (Introduced(owner, member, key) is { } introduced)
                    return ((introduced.Modifiers & NlibModifiers.Protected) != 0 ? "protected " : "public ", "override ");
                return (access, (member.Modifiers & NlibModifiers.Override) != 0 ? "new virtual " : "virtual ");
            }

            /// <summary>The virtual method of an ancestor's view that a class's method overrides, the one that introduced it: of its kind, name and C# signature; null for none.</summary>
            NlibMember? Introduced(NlibType owner, NlibMember member, string key)
            {
                NlibMember? introduced = null;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                bool reachedCSharp = false;
                var b = IsUnifiedBaseException(owner) ? new ClassType("System.Exception") : owner.Base;
                Dictionary<string, HType>? currentMap = null;
                for (; b is ClassType { Name: var name, TypeArguments: var baseArgs } && seen.Add(name) && Find(name) is { Why: null } view; )
                {
                    if (view.IsCSharp) reachedCSharp = true;
                    Dictionary<string, HType>? nextMap = null;
                    if (!baseArgs.IsEmpty && !view.Type.TypeParameters.IsEmpty)
                    {
                        nextMap = new Dictionary<string, HType>(StringComparer.Ordinal);
                        var subBaseArgs = currentMap is { Count: > 0 } ? [.. baseArgs.Select(a => Generic.Substitute(a, currentMap))] : baseArgs;
                        int offset = subBaseArgs.Length - view.Type.TypeParameters.Length;
                        for (int i = 0; i < view.Type.TypeParameters.Length && offset + i < subBaseArgs.Length; i++)
                            if (offset + i >= 0) nextMap[view.Type.TypeParameters[i].Name] = subBaseArgs[offset + i];
                    }
                    foreach (var m in view.Type.Members)
                    {
                        if (m.Kind != member.Kind || m.Name != member.Name || m.TypeParameters.Length != member.TypeParameters.Length
                            || (m.Modifiers & (NlibModifiers.Virtual | NlibModifiers.Abstract | NlibModifiers.Override)) == 0
                            || (m.Modifiers & NlibModifiers.Static) != 0)
                            continue;
                        var subParams = nextMap is { Count: > 0 } ? [.. m.Parameters.Select(p => p with { Type = Generic.Substitute(p.Type, nextMap) })] : m.Parameters;
                        if (Parameters(subParams, out _, out _, out var otherKey) is not null && otherKey == key)
                            introduced = m;
                    }
                    currentMap = nextMap;
                    b = IsUnifiedBaseException(view.Type) ? new ClassType("System.Exception") : view.Type.Base;
                }
                if (reachedCSharp && Find("object") is { Why: null } rootView)
                    foreach (var m in rootView.Type.Members)
                        if (m.Kind == member.Kind && m.Name == member.Name && m.TypeParameters.Length == member.TypeParameters.Length
                            && (m.Modifiers & (NlibModifiers.Virtual | NlibModifiers.Abstract | NlibModifiers.Override)) != 0
                            && (m.Modifiers & NlibModifiers.Static) == 0 && Parameters(m.Parameters, out _, out _, out var otherKey) is not null && otherKey == key)
                            introduced = m;
                return introduced;
            }

            /// <summary>The unit's free members: the static class Unit (rule 3).</summary>
            void UnitDeclaration(NlibType unit, string indent)
            {
                _text.Append(indent).AppendLine("public static class Unit");
                _text.Append(indent).AppendLine("{");
                Members(unit, "Unit", indent + "    ", isUnit: true);
                _text.Append(indent).AppendLine("}");
            }

            /// <summary>
            /// A record's, a class's or the unit's members: fields, constants, methods, constructors, operators, conversions and
            /// properties; a member C# cannot declare under its name (its type's name, a second of one name or of one C# signature) left
            /// out (section 6.2). A class's (classChain, what its constructors chain to; the draft's section 7.3) keep their access, its
            /// methods their dispatch (MethodModifiers), its constructors a parameterless one too, with their makers, and those it
            /// inherits (InheritedConstructors), its destructors are marked and refused at a use, and its properties are refused.
            /// </summary>
            void Members(NlibType owner, string ownerName, string indent, bool isUnit, string? classChain = null)
            {
                var isClass = classChain is not null;
                var names = new HashSet<string>(StringComparer.Ordinal) { ownerName };
                var signatures = new HashSet<string>(StringComparer.Ordinal);
                // A class's hidden constructor's signature, which no other of its constructors takes.
                if (isClass) signatures.Add(".ctor(global::" + Marks + ".Unusable)");
                var roles = owner.Members.Where(m => m.Kind == NlibMemberKind.Operator).Select(m => m.Name).ToHashSet(StringComparer.Ordinal);
                var unifiedException = isClass && IsUnifiedBaseException(owner);
                foreach (var member in isClass ? [.. owner.Members, .. InheritedConstructors(owner)] : owner.Members)
                {
                    // A member without a name, or of a name C# has no identifier of (an operator's role is a name C# writes otherwise).
                    if (!IsIdentifier(member.Name)) continue;
                    // On System.SysUtils.Exception unified onto global::System.Exception, let C# inherit System.Exception's
                    // Message, InnerException, StackTrace, ToString, and GetBaseException without shadowing or NCP1010.
                    if (unifiedException && (member.Kind == NlibMemberKind.Property && member.Name is "Message" or "InnerException" or "StackTrace"
                        || member.Kind == NlibMemberKind.Method && member.Parameters.IsEmpty && member.Name is "ToString" or "GetBaseException"))
                        continue;
                    var only = member.Only is { } o ? $"is a {LanguageName(o.Language)} declaration only {LanguageName(o.Language)} can use: {o.What}" : null;
                    var isStatic = isUnit || (member.Modifiers & NlibModifiers.Static) != 0;
                    switch (member.Kind)
                    {
                        case NlibMemberKind.Field:
                        {
                            if (!names.Add(member.Name) || Of(member.Type) is not { } type) break;
                            // A record's field is its own name in the code, which C#'s field access names it by.
                            if (!isStatic && member.HnirName != owner.HnirName + "." + member.Name) only ??= "is a field Native C# names otherwise than its code";
                            var readOnly = (member.Modifiers & NlibModifiers.ReadOnly) != 0 ? "readonly " : "";
                            var fieldAccess = isClass && (member.Modifiers & NlibModifiers.Protected) != 0 ? "protected " : "public ";
                            _text.Append(indent).Append(Marked(isStatic ? member.HnirName : "", only ?? type.Why)).Append(fieldAccess).Append(isStatic ? "static " : "").Append(readOnly)
                                .Append(type.Unsafe ? "unsafe " : "").Append(type.Text).Append(' ').Append(Id(member.Name)).AppendLine(";");
                            break;
                        }
                        case NlibMemberKind.Constant:
                        {
                            if (!names.Add(member.Name) || Of(member.Type) is not { } type) break;
                            var enumeration = member.Type is EnumType && type.Why is null ? type.Text : null;
                            var why = only ?? type.Why;
                            // A constant of a distinct type (section 6.14): C# has no constant of a struct, so a static field, which the
                            // lowering reads as 0 where it is 0 (Lowering.FieldOf), and one C# has no constant of otherwise.
                            if (IsDistinct(member.Type))
                            {
                                _text.Append(indent).Append(Marked("", why ?? (IsZero(member.Value) ? null : "is a constant C# has no constant of"))).Append("public static readonly ")
                                    .Append(type.Text).Append(' ').Append(Id(member.Name)).AppendLine(";");
                                break;
                            }
                            if (why is null && Constant(member.Value, member.Type, enumeration) is { } value && !type.Unsafe)
                                _text.Append(indent).Append("public const ").Append(type.Text.TrimEnd('?')).Append(' ').Append(Id(member.Name)).Append(" = ").Append(value).AppendLine(";");
                            else
                                _text.Append(indent).Append(Marked("", why ?? "is a constant C# has no constant of")).Append("public static readonly ").Append(type.Unsafe ? "unsafe " : "")
                                    .Append(type.Text).Append(' ').Append(Id(member.Name)).AppendLine(";");
                            break;
                        }
                        case NlibMemberKind.Method:
                        case NlibMemberKind.Constructor:
                        case NlibMemberKind.Operator:
                        case NlibMemberKind.Conversion:
                        {
                            if (Of(member.Type) is not { } result) break;
                            var parameters = Parameters(member.Parameters, out var parametersWhy, out var parametersUnsafe, out var key);
                            if (parameters is null) break;
                            var why = only ?? result.Why ?? parametersWhy;
                            var unsafeText = result.Unsafe || parametersUnsafe ? "unsafe " : "";
                            string head;
                            var tail = "";
                            var maker = "";
                            if (member.Kind == NlibMemberKind.Constructor)
                            {
                                if (isUnit || member.Parameters.IsEmpty && !isClass || !signatures.Add(".ctor(" + key + ")")) break;
                                head = (isClass && (member.Modifiers & NlibModifiers.Protected) != 0 ? "protected " : "public ") + unsafeText + Id(ownerName);
                                tail = classChain ?? "";
                                if (member.Maker.Length > 0) maker = "[global::" + Marks + "." + MakerMark.Replace("Attribute", "") + "(" + Quoted(Own(library, member.Maker)) + ")] ";
                            }
                            else if (member.Kind == NlibMemberKind.Conversion)
                            {
                                if (member.Parameters.Length != 1 || member.Name is not ("op_Implicit" or "op_Explicit") || !signatures.Add(member.Name + "(" + key + ")" + result.Text)) break;
                                head = "public static " + unsafeText + (member.Name == "op_Implicit" ? "implicit" : "explicit") + " operator " + result.Text;
                            }
                            else if (member.Kind == NlibMemberKind.Operator)
                            {
                                if (isUnit || Operator(member.Name) is not { } op || member.Parameters.Length != op.Arity
                                    || Partner(member.Name) is { } partner && !roles.Contains(partner) || !signatures.Add(member.Name + "(" + key + ")"))
                                    break;
                                head = "public static " + unsafeText + result.Text + " operator " + op.Token;
                            }
                            else
                            {
                                var sigKey = member.Name + (member.TypeParameters.IsEmpty ? "" : "`" + member.TypeParameters.Length) + "(" + key + ")";
                                if (names.Contains(member.Name) && !signatures.Any(s => s.StartsWith(member.Name + "(", StringComparison.Ordinal) || s.StartsWith(member.Name + "`", StringComparison.Ordinal)) || !signatures.Add(sigKey))
                                    break;
                                var (access, dispatch) = isClass ? MethodModifiers(owner, member, key, result.Text) : ("public ", isStatic ? "static " : "");
                                head = access + dispatch + unsafeText + result.Text + " " + Id(member.Name) + TypeParameterList(member.TypeParameters);
                                if (!dispatch.Contains("override ", StringComparison.Ordinal)) tail = ConstraintClauses(member.TypeParameters);
                            }
                            if (member.Kind == NlibMemberKind.Method) names.Add(member.Name);
                            _text.Append(indent).Append(Marked(member.HnirName, why)).Append(maker).Append(head).Append('(').Append(parameters).Append(')').Append(tail).AppendLine(" => throw null;");
                            break;
                        }
                        case NlibMemberKind.Destructor when isClass:
                        {
                            // A destructor: called on an object, it destroys and frees it, which a call of the method would not (the draft's section 7.5).
                            if (!member.Parameters.IsEmpty || !names.Add(member.Name) || !signatures.Add(member.Name + "()")) break;
                            var (access, dispatch) = MethodModifiers(owner, member, "", "void");
                            _text.Append(indent).Append(Marked(member.HnirName, only ?? $"is a {_language} destructor: an object is freed by Free, and a C# class's destructor (~C()) overrides it"))
                                .Append("[global::").Append(Marks).Append('.').Append(DestructorMark.Replace("Attribute", "")).Append('(').Append(Quoted(Own(library, member.HnirName))).Append(")] ")
                                .Append(access).Append(dispatch).Append("void ").Append(Id(member.Name)).AppendLine("() => throw null;");
                            break;
                        }
                        case NlibMemberKind.Property:
                        {
                            if (Of(member.Type) is not { } type) break;
                            var parameters = Parameters(member.Parameters, out var parametersWhy, out var parametersUnsafe, out var key);
                            if (parameters is null) break;
                            bool indexer = !member.Parameters.IsEmpty;
                            // A property with parameters is C#'s only where it is its type's default (an indexer).
                            if (indexer && ((member.Modifiers & NlibModifiers.Default) == 0 || isUnit || !signatures.Add("this[" + key + "]"))) break;
                            if (!indexer && !names.Add(member.Name)) break;
                            var get = member.Accessors.Length > 0 ? member.Accessors[0] : "";
                            var set = member.Accessors.Length > 1 ? member.Accessors[1] : "";
                            if (get.Length == 0 && set.Length == 0) break;
                            var why = only ?? type.Why ?? parametersWhy;
                            // A class's property: its accessor may be virtual or private, which the declarations do not say (the draft's section 7.15, question 1).
                            if (isClass) why ??= $"is a property of a {_language} class, which Native C# does not use yet";
                            if (member.FieldAccessors != NlibFieldAccessors.None) why ??= $"is a {_language} property read or written through a field, which Native C# does not use yet";
                            if (member.Index is not null) why ??= $"is a {_language} property with an index specifier, which Native C# does not use yet";
                            var unsafeText = type.Unsafe || parametersUnsafe ? "unsafe " : "";
                            _text.Append(indent).Append(Marked("", why)).Append(isClass && (member.Modifiers & NlibModifiers.Protected) != 0 ? "protected " : "public ").Append(isStatic ? "static " : "")
                                .Append(unsafeText).Append(type.Text).Append(' ')
                                .Append(indexer ? "this[" + parameters + "]" : Id(member.Name)).Append(" { ");
                            if (get.Length > 0) _text.Append((member.FieldAccessors & NlibFieldAccessors.Get) != 0 ? "" : Marked(get, null)).Append("get => throw null; ");
                            if (set.Length > 0) _text.Append((member.FieldAccessors & NlibFieldAccessors.Set) != 0 ? "" : Marked(set, null)).Append("set => throw null; ");
                            _text.AppendLine("}");
                            break;
                        }
                    }
                }
            }

            /// <summary>
            /// A member's parameters in C#, their passing and defaults kept; why C# cannot use the member for one of them, whether one is a
            /// pointer, and their C# signature for overloads (ref, out and in alike, as C# tells them); null where the build has no
            /// declaration of a parameter's type.
            /// </summary>
            string? Parameters(ImmutableArray<NlibParameter> parameters, out string? why, out bool isUnsafe, out string key)
            {
                why = null;
                isUnsafe = false;
                var text = new List<string>();
                var keys = new List<string>();
                foreach (var parameter in parameters)
                {
                    if (Of(parameter.Type) is not { } type)
                    {
                        key = "";
                        return null;
                    }
                    why ??= type.Why;
                    isUnsafe |= type.Unsafe;
                    var passing = parameter.Passing switch { NlibPassing.Ref => "ref ", NlibPassing.Out => "out ", NlibPassing.In => "in ", _ => "" };
                    var written = (parameter.Params ? "params " : "") + passing + type.Text + " " + ParameterId(parameter.Name);
                    // A distinct type's default is `default` where it is 0; of another value, the parameter has none in C# (section 6.14).
                    if (parameter.HasDefault && parameter.Passing != NlibPassing.Out && type.Why is null
                        && (IsDistinct(parameter.Type) ? IsZero(parameter.Default) ? "default" : null : Constant(parameter.Default, parameter.Type, parameter.Type is EnumType ? type.Text : null)) is { } value)
                        written += " = " + value;
                    text.Add(written);
                    keys.Add((parameter.Passing == NlibPassing.Value ? "" : "ref ") + type.Text.TrimEnd('?'));
                }
                key = string.Join(",", keys);
                return string.Join(", ", text);
            }
        }
    }
}
