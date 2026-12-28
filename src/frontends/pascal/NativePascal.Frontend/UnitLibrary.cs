// A unit as a native library, a .nlib (TO-DO-PAS "Native Pascal: Units as .nlib"; Documents/architecture/nlib-v1-draft.md,
// sections 3 to 5). A unit's .nlib holds:
// - the code (platform): the unit's lowering as an HNIR module, closed over what it reaches: its own routines, classes and
//   globals, and the run-time library's routines and the helpers it lowered for them, which a client that lowers them too
//   joins once (Lowering\Lowerer.Libraries.cs); no routine of another unit given as a .nlib, which that one's .nlib holds;
// - the declarations (platform): the unit's interface in the platform's terms, for every language;
// - the symbols (platform): the names its code defines, those of its interface exported;
// - the Pascal view (view, native-pascal): the unit's text up to its implementation section, as written, and its
//   implementation's uses clause, which a client binds as a unit without bodies, so that its declarations keep their places
//   and the units it needs, and their order of initialization, are as from its source; where the unit has generic bodies,
//   its implementation section too, but for the bodies that are not generic (GenericView), so that a client instantiates
//   its generics as from its source (TO-DO-PAS "Native Pascal: Exported Generics as Templates"); and the texts of the files
//   the unit includes ({$I}), each by its path from the unit's folder, which the client reads where the view's {$I} names
//   them, so that the view binds without them beside the .nlib (TO-DO-PAS "Native Pascal: Include Files in a Unit's .nlib");
//   and its routines whose calls dcc64 expands, what the client's calls of them need of their bodies (UnitInline; TO-DO-PAS
//   "Native Pascal: A Unit's Inline Routines Counted as dcc64's Expansion From Its .nlib"), which the declarations' hash
//   covers with the view, so that a client built against an older body is refused (F2051);
// - the Pascal lowering (lowering, native-pascal): what joining its code needs besides HNIR (UnitLowering).
// Its manifest names each unit it was built with: a unit given as a .nlib by that one's declarations' hash, a unit compiled
// from its source (the run-time library's) by its text's SHA-256, its included files' with it (SourceHash); a build refuses
// one whose units are not the build's (F2051). A library of another language, a C# library or the native core, is read for
// its declarations (DeclaredLibrary; TO-DO-PAS "Native Pascal: A C# Library Bound by Its Declarations"), and for its code when
// a program that reaches it is built (DeclaredLibrary.Code; TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code").
using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Lowering;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend;

/// <summary>A global of another unit that a unit's code reaches, which the program finalizes and releases as its own.</summary>
public sealed record UnitGlobal(string Unit, string Name);

/// <summary>
/// A routine of a unit whose calls dcc64 37.0 expands, as the unit's view records it for a client, which sees no body (TO-DO-PAS
/// "Native Pascal: A Unit's Inline Routines Counted as dcc64's Expansion From Its .nlib"; Lowering\Lowerer.InlineCalls.cs'
/// UnitInlineOf): whether the unit's code holds its expanded copy (Routine$inline), which the client's expanded calls call,
/// and each parameter's facts, in the order of its parameters.
/// </summary>
public sealed record UnitInline(bool Copied, ImmutableArray<UnitInlineParameter> Parameters);

/// <summary>An inline routine's parameter (UnitInline): whether its body names it, writes it, and its expanded copy takes it by reference.</summary>
public readonly record struct UnitInlineParameter(bool Named, bool Written, bool ByReference);

/// <summary>
/// What joining a unit's code needs besides HNIR, that only a Pascal build needs ("Across" slice 3, Documents/architecture/
/// pascal-csharp-across-draft.md, section 5.7, item 7): the globals of other units compiled from their source that its code
/// reaches, which the program initializes and finalizes as their units' own. Its start and end are its code's own
/// (Module.DataInitializers, Initializers, Finalizers), and its source's hash its manifest's (NlibManifest.Source).
/// </summary>
public sealed record UnitLowering(ImmutableArray<UnitGlobal> Globals)
{
    public byte[] Write()
    {
        var w = new HnirBinary.Writer();
        w.Int(Globals.Length);
        foreach (var global in Globals)
        {
            w.String(global.Unit);
            w.String(global.Name);
        }
        return w.ToArray();
    }

    public static UnitLowering Read(byte[] bytes)
    {
        var r = new HnirBinary.Reader(bytes);
        var globals = ImmutableArray.CreateBuilder<UnitGlobal>();
        for (int i = r.Int(); i > 0; i--)
        {
            var unit = r.String();
            globals.Add(new UnitGlobal(unit, r.String()));
        }
        if (!r.AtEnd) throw new InvalidDataException("the Pascal lowering has bytes after its end");
        return new UnitLowering(globals.ToImmutable());
    }
}

/// <summary>
/// A library of another language given to a build, a C# library's .nlib or the native core's, read for its declarations alone
/// (TO-DO-PAS "Native Pascal: A C# Library Bound by Its Declarations"; Documents/architecture/pascal-csharp-across-draft.md,
/// section 8.11, item 2), which the Pascal view of its namespaces is made from (the draft's section 8.2). Its own language's
/// view and lowering are never read, and its code is not read here.
/// </summary>
public sealed class DeclaredLibrary
{
    internal DeclaredLibrary(string path, NlibManifest manifest, ImmutableArray<NlibType> declarations)
    {
        Path = path;
        Manifest = manifest;
        Declarations = declarations;
    }

    /// <summary>The .nlib's path, as given.</summary>
    public string Path { get; }
    public NlibManifest Manifest { get; }
    /// <summary>The library's name, its manifest's: NativeCore for the core.</summary>
    public string Name => Manifest.Name;
    /// <summary>The native core's manifest name.</summary>
    public const string CoreName = "NativeCore";
    /// <summary>
    /// The correctly rounded math library's manifest name, as the platform names it (NativeCoreFolders.MathName), and its file
    /// (NativeCoreFolders.MathFile): the library the core and System's and System.Math's transcendental functions call (MathLibrary).
    /// </summary>
    public const string MathName = "CoreMath", MathFile = MathName + ".nlib";
    /// <summary>
    /// Whether it is the native core, whose manifest's dependencies are the compiler, the references and the source it was lowered
    /// from, by their hashes, and the math library it calls (MathName), by its declarations' hash (the C# frontend's NativeCoreLibrary).
    /// </summary>
    public bool IsCore => string.Equals(Name, CoreName, StringComparison.OrdinalIgnoreCase);
    /// <summary>Its public surface in the platform's terms (NlibDeclarations), each declaration's HNIR name its link to the code.</summary>
    public ImmutableArray<NlibType> Declarations { get; }
    /// <summary>
    /// The module it is taken from, which a qualified name may put in front of its namespaces (the draft's section 8.3): npas's
    /// --reference NAME=file.nlib, else the manifest's name.
    /// </summary>
    public string Module { get; set; } = "";

    /// <summary>
    /// Where it is one of two C# libraries of one name from two modules (Twins): its module's name, the prefix its own names are
    /// under (`VendorB::Awesome.Text.Greeter`) and its part keeps what else of its code differs under (NlibJoinPart.Prefix); null
    /// otherwise.
    /// </summary>
    public string? Prefix { get; private set; }

    Module? code;
    bool codeRead;
    /// <summary>Where it is a renamed copy (Twins): what reads its code, renamed; null for its file's.</summary>
    Func<Module?>? reading;

    /// <summary>
    /// Its code, the platform's section, read when a program that reaches it is built, which the platform's join joins after the
    /// program's module (TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code"); null where the .nlib has none or it
    /// cannot be read.
    /// </summary>
    public Module? Code
    {
        get
        {
            if (codeRead) return code;
            codeRead = true;
            if (reading is not null)
            {
                code = reading();
                return code;
            }
            try
            {
                using var reader = NlibReader.Open(Path);
                code = reader.Section(Nlib.Code) is { } section ? HnirBinary.ReadModule(section) : null;
            }
            catch (Exception e) when (e is NlibException or IOException or UnauthorizedAccessException or InvalidDataException or InvalidCastException
                or IndexOutOfRangeException or ArgumentException)
            {
                code = null;
            }
            return code;
        }
    }

    /// <summary>
    /// Its code renamed by a map (HnirRenaming): where it was built against one of two units of one name, by that unit's rule as
    /// a client's (PascalCompilation.PrefixSharedNames). Nothing where it has no code.
    /// </summary>
    internal void RenameCode(IReadOnlyDictionary<string, string> map)
    {
        if (map.Count > 0 && Code is { } read) code = HnirRenaming.Rename(read, map);
    }

    /// <summary>
    /// The build's C# libraries, each of two of one name from two modules (twins; the across draft's section 8.3, "Twins", and
    /// section 8.11, item 8), and each that a library given to the build (a C# library's or a unit's .nlib, <paramref name="units"/>)
    /// records under the module's name it is given (`VendorA::Awesome.Text` for --reference VendorA=), so built against it as one
    /// of two, though the build has it alone, as ncs takes such a library under its module's prefix (TO-DO-PAS "Native Pascal: A
    /// Unit Built Against Both Twins, Given One Twin by Its Module's Name, Accepted as ncs Accepts It?", the user's answer (a)):
    /// renamed under its module's prefix by the platform's rule for one of two libraries of one name, as ncs renames a twin C#
    /// library (NlibOwnNames, whose stems are its declared types' HNIR names and, for its code, their runtime names; the C#
    /// frontend's NamedLibraries.Renamed): its code (Map, but a name the core's code defines too, a whole-program function and a
    /// constant's that is not a runtime name), its declarations' names alike, and its namespaces under its module's name
    /// (`VendorB.Awesome.Text`), so that each twin is a view of its own, reached under its module's name alone. Each library built
    /// against a twin (its manifest's dependency `Prefix::Name` of the twin's declarations' hash, as ncs records one) is renamed by
    /// the twin's rule as a client: its code's names of the twin's and its own that the rule changes, and its declarations' names
    /// of the twin's types. The libraries in their order, each renamed one a copy whose code is renamed as it is read.
    /// </summary>
    internal static List<DeclaredLibrary> Twins(IReadOnlyList<DeclaredLibrary> libraries, IEnumerable<UnitLibrary> units)
    {
        var result = libraries.ToList();
        static string PrefixOf(DeclaredLibrary library) => library.Module.Length > 0 ? library.Module : library.Name;
        var recorded = libraries.Select(l => l.Manifest).Concat(units.Select(u => u.Manifest)).SelectMany(m => m.Dependencies)
            .Select(d => d.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var twins = libraries.Where(l => !l.IsCore && (libraries.Count(o => string.Equals(o.Name, l.Name, StringComparison.OrdinalIgnoreCase)) > 1
            || recorded.Contains(PrefixOf(l) + "::" + l.Name))).ToList();
        if (twins.Count == 0) return result;
        var core = libraries.FirstOrDefault(l => l.IsCore);
        foreach (var twin in twins)
        {
            var prefix = PrefixOf(twin);
            var stems = twin.Declarations.Where(t => t.Kind != NlibTypeKind.Unit && t.HnirName.Length > 0).Select(t => t.HnirName).ToHashSet(StringComparer.Ordinal);
            var declared = new NlibOwnNames(prefix, stems);
            // The rule for its code: its types' runtime names among the stems too, which name them at run time and in its enums' constants.
            HashSet<string> RuntimeNames(Module code) =>
                code.Classes.Where(c => stems.Contains(c.Name)).Select(c => c.RuntimeName ?? c.Name)
                    .Concat(code.Structs.Where(s => stems.Contains(s.Name)).Select(s => s.RuntimeName ?? s.Name))
                    .Concat(code.Interfaces.Where(i => stems.Contains(i.Name)).Select(i => i.RuntimeName ?? i.Name)).ToHashSet(StringComparer.Ordinal);
            for (int i = 0; i < result.Count; i++)
            {
                var library = result[i];
                bool own = ReferenceEquals(libraries[i], twin);
                if (!own && !library.Manifest.Dependencies.Any(d => d.Hash == twin.Manifest.DeclarationsHash
                    && string.Equals(d.Name, prefix + "::" + twin.Name, StringComparison.OrdinalIgnoreCase)))
                    continue;
                var source = library;
                Module? Renamed()
                {
                    if (source.Code is not { } code || twin.Code is not { } twinCode) return source.Code;
                    var runtimeNames = RuntimeNames(twinCode);
                    var rule = new NlibOwnNames(prefix, stems.Concat(runtimeNames));
                    var names = NlibOwnNames.Defined(twinCode).Concat(stems).Concat(runtimeNames);
                    if (!own) names = names.Concat(NlibOwnNames.Defined(code));
                    var shared = core?.Code is { } coreCode ? NlibOwnNames.Defined(coreCode).ToHashSet(StringComparer.Ordinal) : null;
                    return HnirRenaming.Rename(code, rule.Map(code, names, shared, code.WholeProgram.ToHashSet(StringComparer.Ordinal), runtimeNames));
                }
                result[i] = new DeclaredLibrary(library.Path, library.Manifest, RenamedDeclarations(library.Declarations, declared.Renamed, own ? prefix : null))
                {
                    Module = library.Module,
                    Prefix = own ? prefix : library.Prefix,
                    reading = Renamed,
                };
            }
        }
        return result;
    }

    /// <summary>
    /// Declarations with every HNIR name renamed (a type's, a member's, its accessors' and maker's, and those of the types they
    /// name), and, given a module, each type's namespace under it (Twins).
    /// </summary>
    static ImmutableArray<NlibType> RenamedDeclarations(ImmutableArray<NlibType> types, Func<string, string> name, string? module)
    {
        ImmutableArray<HType> Types(ImmutableArray<HType> list) => list.IsDefaultOrEmpty ? list : [.. list.Select(Type)];
        HType Type(HType type) => type switch
        {
            ClassType c => c with { Name = name(c.Name), TypeArguments = Types(c.TypeArguments) },
            ClassHandleType h => h with { Class = name(h.Class), TypeArguments = Types(h.TypeArguments) },
            StructType s => s with { Name = name(s.Name), TypeArguments = Types(s.TypeArguments) },
            InterfaceType i => i with { Name = name(i.Name), TypeArguments = Types(i.TypeArguments) },
            EnumType e => e with { Name = name(e.Name) },
            DistinctType d => d with { Name = name(d.Name), Underlying = Type(d.Underlying), TypeArguments = Types(d.TypeArguments) },
            PointerType p => p with { Element = Type(p.Element) },
            VectorType v => v with { Element = Type(v.Element) },
            FixedBufferType f => f with { Element = Type(f.Element) },
            ArrayType a => a with { Element = Type(a.Element) },
            NullableType n => n with { Value = Type(n.Value) },
            DelegateType d => d with { Parameters = Types(d.Parameters), Return = Type(d.Return) },
            _ => type,
        };
        HType? Optional(HType? type) => type is null ? null : Type(type);
        string Named(string hnir) => hnir.Length == 0 ? hnir : name(hnir);
        NlibMember Member(NlibMember m) => m with
        {
            HnirName = Named(m.HnirName),
            Type = Optional(m.Type)!,
            Parameters = m.Parameters.IsDefaultOrEmpty ? m.Parameters : [.. m.Parameters.Select(p => p with { Type = Type(p.Type) })],
            Accessors = m.Accessors.IsDefaultOrEmpty ? m.Accessors : [.. m.Accessors.Select(Named)],
            Maker = Named(m.Maker),
        };
        return [.. types.Select(t => t with
        {
            Container = module is null || t.Container.Length == 0 ? t.Container : module + "." + t.Container,
            HnirName = Named(t.HnirName),
            Base = Optional(t.Base),
            Interfaces = Types(t.Interfaces),
            Underlying = Optional(t.Underlying),
            Members = t.Members.IsDefaultOrEmpty ? t.Members : [.. t.Members.Select(Member)],
        })];
    }
}

/// <summary>A unit's .nlib, read for a build that binds against it and joins its code.</summary>
public sealed class UnitLibrary
{
    /// <summary>The Pascal frontend's own section: what joining the code needs besides HNIR.</summary>
    public const string LoweringSection = "lowering";

    UnitLibrary(string path, NlibManifest manifest, SourceText view, IReadOnlyList<(string Name, string Text)> includes, IReadOnlyDictionary<string, UnitInline> inlines,
        Module code, UnitLowering lowering, IReadOnlyList<SourceText>? extraParts = null, IReadOnlySet<string>? implementedPartials = null)
    {
        Path = path;
        Manifest = manifest;
        View = view;
        ExtraParts = extraParts ?? [];
        ImplementedPartials = implementedPartials ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Includes = includes;
        Inlines = inlines;
        Code = code;
        Lowering = lowering;
    }

    /// <summary>The .nlib's path, as given.</summary>
    public string Path { get; }
    public NlibManifest Manifest { get; }
    /// <summary>The unit's name, as its uses clauses name it.</summary>
    public string Name => Manifest.Name;
    /// <summary>The unit's interface and its implementation's uses clause, as the client binds them.</summary>
    public SourceText View { get; }
    /// <summary>Additional part views for a multi-file <c>partial unit</c>, in deterministic order after <see cref="View"/>.</summary>
    public IReadOnlyList<SourceText> ExtraParts { get; }
    /// <summary>Keys of <c>partial</c> methods that have an implementation body in this library's code.</summary>
    public IReadOnlySet<string> ImplementedPartials { get; }
    /// <summary>The files the unit includes, each by its path from the unit's folder (inc\Defines.inc), and its text.</summary>
    public IReadOnlyList<(string Name, string Text)> Includes { get; }
    /// <summary>
    /// Its routines whose calls dcc64 37.0 expands (UnitInline), by their path in the unit and their place among the routines of
    /// their name ($2 and on; Lowerer.InlineCalls.cs' InlineKey); empty for a .nlib written before the view recorded them.
    /// </summary>
    public IReadOnlyDictionary<string, UnitInline> Inlines { get; }
    public Module Code { get; }
    public UnitLowering Lowering { get; }
    /// <summary>
    /// The module the unit is taken from, which a uses clause may name in front of the unit's name (TO-DO-PAS "Native Pascal:
    /// Units of One Name From Two Modules"): npas's --reference NAME=file.nlib, else the manifest's name.
    /// </summary>
    public string Module { get; set; } = "";

    /// <summary>
    /// Its unit's names under a prefix (UnitSymbol.CodePrefix), by the platform's rule for one of two libraries of one name
    /// (NlibOwnNames.ForUnit and Own; TO-DO-PAS "Native Pascal: UnitLibrary.OwnNames Through the Shared Renaming of a Twin
    /// Module"): the unit's name and a dot put under the prefix wherever it begins a name within a name (`VendorB::Awesome.Text.DoThis`,
    /// `$make.VendorB::Awesome.Text.TGreeter.System.TObject.Create`, `$ctor.VendorB::Awesome.Text.TGreeter.Create`, inside a
    /// delegate type's parentheses, after a `$`, in generic arguments), but within another unit's name of the build (units), in
    /// each name its code defines and each a client's code defines (the code of a .nlib built against it, which made the
    /// constructors, interface thunks, queries and address thunks of the unit's names it uses itself). So each twin's names,
    /// however derived, are its own, where the join would keep the first twin's under the name both have. What it holds of
    /// other units (the run-time library's, generic instances of theirs) keeps its names, joined by the platform (NlibJoin, its
    /// prefix keeping what differs). The C# frontend renames a twin unit's code by the same rule (DeclaredViews).
    /// </summary>
    public Dictionary<string, string> OwnNames(string prefix, Module? client = null, IEnumerable<string>? units = null) =>
        NlibOwnNames.ForUnit(prefix, Name, units).Own(Code, client);

    /// <summary>
    /// The library with names renamed (OwnNames: its own unit's, or those of a unit it was built with), every definition and
    /// reference in its code (HnirRenaming), its lists of initializers and finalizers with them; none of them may be a
    /// constant's value (HnirRenaming.Constants).
    /// </summary>
    public UnitLibrary Renamed(IReadOnlyDictionary<string, string> map) =>
        new(Path, Manifest, View, Includes, Inlines, HnirRenaming.Rename(Code, map), Lowering, ExtraParts, ImplementedPartials) { Module = Module };

    /// <summary>
    /// The included file that a {$I} of the view asks for by its path (ParseOptions.ReadFile): the one at that path from the
    /// view's folder, else the only one of its file name (one the unit found in an include folder); null for none.
    /// </summary>
    public SourceText? Included(string path)
    {
        var folder = System.IO.Path.GetDirectoryName(View.Path) ?? "";
        var relative = Normalized(System.IO.Path.GetRelativePath(folder, path));
        foreach (var (name, text) in Includes)
            if (string.Equals(Normalized(name), relative, StringComparison.OrdinalIgnoreCase)) return new SourceText(text, path);
        var fileName = System.IO.Path.GetFileName(path);
        var named = Includes.Where(i => string.Equals(System.IO.Path.GetFileName(Normalized(i.Name)), fileName, StringComparison.OrdinalIgnoreCase)).ToList();
        return named.Count == 1 ? new SourceText(named[0].Text, path) : null;
    }

    static string Normalized(string path) => path.Replace('/', '\\');

    /// <summary>The files a unit's text includes, nested ones too, in the order met: the sources of its tokens and their trivia but its own.</summary>
    public static IReadOnlyList<SourceText> IncludedSources(SyntaxNode root)
    {
        var main = root.Source;
        var found = new List<SourceText>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (main is not null) seen.Add(main.Path);
        foreach (var token in root.DescendantTokens())
            foreach (var source in token.LeadingTrivia.Select(t => t.Source).Append(token.Source).Concat(token.TrailingTrivia.Select(t => t.Source)))
                if (seen.Add(source.Path)) found.Add(source);
        return found;
    }

    /// <summary>An included file's name in a unit's .nlib: its path from the unit's folder.</summary>
    public static string IncludeName(SourceText unit, SourceText included) =>
        Normalized(System.IO.Path.GetRelativePath(System.IO.Path.GetDirectoryName(unit.Path) ?? "", included.Path));

    /// <summary>
    /// How a .nlib names a unit it was built with from its source: its text's SHA-256 (TextHash), the texts of the files it
    /// includes hashed with it, each after its name, where it includes any.
    /// </summary>
    public static string SourceHash(SyntaxNode root) => root.Source is { } main
        ? SourceHash(main.Text, [.. IncludedSources(root).Select(source => (IncludeName(main, source), source.Text))])
        : TextHash("");

    /// <summary>
    /// Source hash of a unit, covering all parts of a multi-file <c>partial unit</c> and their included files in deterministic order.
    /// </summary>
    public static string SourceHash(UnitSymbol unit)
    {
        if (unit.Parts.Count > 1)
        {
            var all = new StringBuilder();
            for (int i = 0; i < unit.Parts.Count; i++)
            {
                if (i > 0) all.Append('\0');
                all.Append(SourceHash(unit.Parts[i].Syntax));
            }
            return TextHash(all.ToString());
        }
        return unit.Syntax is { } syntax ? SourceHash(syntax) : TextHash("");
    }

    /// <summary>A unit's source hash (SourceHash) from its text and its included files' names and texts.</summary>
    public static string SourceHash(string text, IReadOnlyList<(string Name, string Text)> includes)
    {
        if (includes.Count == 0) return TextHash(text);
        var all = new StringBuilder(text);
        foreach (var (name, included) in includes.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase))
            all.Append('\0').Append(name).Append('\0').Append(included);
        return TextHash(all.ToString());
    }

    /// <summary>
    /// Whether this .nlib was written from a source as it is now (a run-time library unit's beside its source): its text, and
    /// the files its view includes read again where they were, beside it or from it; false where one of those is gone.
    /// </summary>
    public bool WrittenFrom(SourceText source)
    {
        var folder = System.IO.Path.GetDirectoryName(source.Path) ?? "";
        var now = new List<(string Name, string Text)>();
        foreach (var (name, _) in Includes)
        {
            var path = System.IO.Path.Combine(folder, name);
            if (!File.Exists(path)) return false;
            now.Add((name, SourceEncoding.ReadText(path)));
        }
        return Manifest.Source == SourceHash(source.Text, now);
    }

    /// <summary>
    /// The .nlib at a path: a Pascal unit's (Library); or a library of another language, a C# library or the native core, read
    /// for its declarations alone (Declared; TO-DO-PAS "Native Pascal: A C# Library Bound by Its Declarations"), whose view,
    /// lowering and code are not read; else a reason it is refused (F2048, as DCC reports a unit file it cannot read): not a
    /// .nlib, of another format, HNIR or ABI version, damaged, a Pascal unit's without its sections, or another language's built
    /// as a DLL, whose clients import its code (Documents/architecture/pascal-csharp-across-draft.md, section 8.5), or without
    /// declarations.
    /// </summary>
    public static (UnitLibrary? Library, DeclaredLibrary? Declared, string? Refused) Read(string path)
    {
        try
        {
            using var reader = NlibReader.Open(path);
            var manifest = reader.Manifest;
            if (manifest.LanguageId != PascalFrontend.LanguageId)
            {
                if (reader.Section(Nlib.Declarations) is not { } declarations)
                    return (null, null, $"'{path}' is a library of {manifest.LanguageId} with no declarations for Native Pascal to bind");
                return (null, new DeclaredLibrary(path, manifest, NlibDeclarations.Read(declarations)), null);
            }
            if (reader.Section(Nlib.View, PascalFrontend.LanguageId) is not { } view || reader.Section(LoweringSection, PascalFrontend.LanguageId) is not { } lowering
                || reader.Section(Nlib.Code) is not { } code)
                return (null, null, $"'{path}' has no Pascal view, Pascal lowering or code");
            var documents = new HnirBinary.Reader(view);
            var name = documents.String();
            var text = documents.String();
            // The included files, where the unit includes any.
            var includes = new List<(string Name, string Text)>();
            if (!documents.AtEnd)
                for (int i = documents.Int(); i > 0; i--) includes.Add((documents.String(), documents.String()));
            // Its inline routines, where it has any (WriteView).
            var inlines = new Dictionary<string, UnitInline>(StringComparer.Ordinal);
            if (!documents.AtEnd)
                for (int i = documents.Int(); i > 0; i--)
                {
                    var key = documents.String();
                    bool copied = documents.Bool();
                    var parameters = ImmutableArray.CreateBuilder<UnitInlineParameter>();
                    for (int j = documents.Int(); j > 0; j--)
                    {
                        int flags = documents.Int();
                        parameters.Add(new UnitInlineParameter((flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0));
                    }
                    inlines[key] = new UnitInline(copied, parameters.ToImmutable());
                }
            var viewFolder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)) ?? "";
            var extraParts = new List<SourceText>();
            if (!documents.AtEnd)
                for (int i = documents.Int(); i > 0; i--)
                {
                    var partName = documents.String();
                    var partText = documents.String();
                    extraParts.Add(new SourceText(partText, System.IO.Path.Combine(viewFolder, partName)));
                }
            var implementedPartials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!documents.AtEnd)
                for (int i = documents.Int(); i > 0; i--)
                    implementedPartials.Add(documents.String());
            if (!documents.AtEnd) throw new InvalidDataException("the Pascal view has bytes after its end");
            // The view's place: the unit's file name beside the .nlib, where its source usually is, whose interface it is.
            var viewPath = System.IO.Path.Combine(viewFolder, name);
            return (new UnitLibrary(path, manifest, new SourceText(text, viewPath), includes, inlines, HnirBinary.ReadModule(code), UnitLowering.Read(lowering), extraParts, implementedPartials),
                null, null);
        }
        catch (NlibException e)
        {
            return (null, null, e.Message);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or InvalidCastException or IndexOutOfRangeException
            or ArgumentOutOfRangeException)
        {
            return (null, null, $"'{path}' cannot be read: {e.Message}");
        }
    }

    /// <summary>
    /// The Pascal view's bytes: the unit's file name and the view's text, then the included files' count, names and texts where
    /// there are any or inline routines follow, then the inline routines' count and each one's key, whether it has its copy,
    /// and its parameters' count and facts (1 named, 2 written, 4 by reference), in the order of their keys, where it has any.
    /// </summary>
    public static byte[] WriteView(string fileName, string text, IReadOnlyList<(string Name, string Text)> includes,
        IReadOnlyDictionary<string, UnitInline>? inlines = null, IReadOnlyList<(string FileName, string Text)>? extraParts = null,
        IReadOnlyCollection<string>? implementedPartials = null)
    {
        var w = new HnirBinary.Writer();
        w.String(fileName);
        w.String(text);
        bool hasInlines = inlines is { Count: > 0 };
        bool hasExtraParts = extraParts is { Count: > 0 };
        bool hasImplementedPartials = implementedPartials is { Count: > 0 };
        if (includes.Count > 0 || hasInlines || hasExtraParts || hasImplementedPartials)
        {
            w.Int(includes.Count);
            foreach (var (name, included) in includes)
            {
                w.String(name);
                w.String(included);
            }
        }
        if (hasInlines || hasExtraParts || hasImplementedPartials)
        {
            w.Int(inlines?.Count ?? 0);
            if (inlines is not null)
                foreach (var key in inlines.Keys.OrderBy(key => key, StringComparer.Ordinal))
                {
                    var inline = inlines[key];
                    w.String(key);
                    w.Bool(inline.Copied);
                    w.Int(inline.Parameters.Length);
                    foreach (var parameter in inline.Parameters)
                        w.Int((parameter.Named ? 1 : 0) | (parameter.Written ? 2 : 0) | (parameter.ByReference ? 4 : 0));
                }
        }
        if (hasExtraParts || hasImplementedPartials)
        {
            w.Int(extraParts?.Count ?? 0);
            if (extraParts is not null)
                foreach (var (partFileName, partText) in extraParts)
                {
                    w.String(partFileName);
                    w.String(partText);
                }
        }
        if (hasImplementedPartials)
        {
            var sorted = implementedPartials!.OrderBy(k => k, StringComparer.Ordinal).ToList();
            w.Int(sorted.Count);
            foreach (var key in sorted) w.String(key);
        }
        return w.ToArray();
    }

    /// <summary>Stable key identifying a partial method in a unit's <c>.nlib</c> view.</summary>
    public static string PartialMethodKey(RoutineSymbol routine)
    {
        var sb = new StringBuilder(routine.QualifiedName);
        sb.Append('(');
        for (int i = 0; i < routine.Parameters.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(routine.Parameters[i].Type is { } t ? TypeRelations.MessageName(t) : "");
        }
        sb.Append(')');
        return sb.ToString();
    }

    /// <summary>
    /// The first token of another file in what GenericView blanks of a unit (a body that is not generic, its initialization
    /// and finalization), whose places are not the unit's text's; null where all of it is the unit's own.
    /// </summary>
    public static SyntaxToken? BlankedInclude(UnitSyntax syntax, IReadOnlyDictionary<RoutineDeclarationSyntax, RoutineSymbol> bodies)
    {
        var source = syntax.Source;
        var blanked = new List<SyntaxNode>();
        foreach (var declaration in syntax.Implementation.Declarations)
        {
            if (declaration is not RoutineDeclarationSyntax { Body: { } body } routineSyntax) continue;
            bodies.TryGetValue(routineSyntax, out var routine);
            if (routine is not null && Lowerer.IsGeneric(routine)) continue;
            blanked.Add(routine is not null && routine.Declaration == routineSyntax && routine.Container is UnitSymbol ? body : routineSyntax);
        }
        if (syntax.Initialization is { } initialization) blanked.Add(initialization);
        if (syntax.Finalization is { } finalization) blanked.Add(finalization);
        return blanked.SelectMany(node => node.DescendantTokens()).FirstOrDefault(token => token.Source != source);
    }

    /// <summary>A unit's text's SHA-256, in hexadecimal: how a .nlib names a unit it was built with from its source.</summary>
    public static string TextHash(string text) => Nlib.Hex(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    /// <summary>
    /// The view of a unit without generic bodies: its text up to its implementation section, as written; the section's keyword
    /// and its uses clause each at its place in the text, the clause's keyword, units' names, commas and semicolon as written
    /// and the rest (a unit's file after `in`, its short name after `as`, comments and directives) blanked, its characters but
    /// line breaks made spaces, so that a diagnostic at a name of the clause (NP0008, NP0004, F2613) is placed at its line and
    /// column in the unit's source, whose text the driver reads for them (TO-DO-PAS "Native Pascal: A Diagnostic in a .nlib
    /// View's Uses Clause at Its Source's Line and Column"); then the section's end. Where a token of the clause is an included
    /// file's, the units' names after the keyword on its line, one after another.
    /// </summary>
    public static string PlainView(string text, UnitSyntax syntax)
    {
        var keyword = syntax.Implementation.ImplementationKeyword;
        var end = Environment.NewLine + Environment.NewLine + "end." + Environment.NewLine;
        var kept = new List<SyntaxToken> { keyword };
        if (syntax.Implementation.Uses is { } clause)
        {
            var left = new HashSet<SyntaxToken>(ReferenceEqualityComparer.Instance);
            foreach (var item in clause.Units)
                foreach (var token in new[] { item.InKeyword, item.Path, item.AsKeyword, item.Alias })
                    if (token is not null) left.Add(token);
            kept.AddRange(clause.DescendantTokens().Where(token => !left.Contains(token)));
            if (kept.Any(token => token.Source != syntax.Source))
                return text[..keyword.Position] + "implementation uses " + string.Join(", ", clause.Units.Select(u => Binding.Binder.NameOf(u.Name))) + ";" + end;
        }
        int start = keyword.Position, last = kept.Max(token => token.Position + token.Text.Length);
        var characters = text[start..last].ToCharArray();
        var written = new bool[characters.Length];
        foreach (var token in kept)
            for (int i = token.Position; i < token.Position + token.Text.Length; i++) written[i - start] = true;
        for (int i = 0; i < characters.Length; i++)
            if (!written[i] && characters[i] is not ('\r' or '\n')) characters[i] = ' ';
        return text[..start] + new string(characters) + end;
    }

    /// <summary>
    /// The view of a unit with generic bodies, which its clients instantiate (TO-DO-PAS "Native Pascal: Exported Generics as
    /// Templates"): its text as written, whose implementation section keeps its declarations, its generic routines' and
    /// methods' bodies, and the headings of its own routines, made forward; the other bodies, and the initialization and
    /// finalization sections, are blanked (their characters but line breaks made spaces), so that what stays keeps its
    /// place, and anonymous records their names. The code of what is blanked is the unit's (Lowerer.LowerUnitRoots).
    /// </summary>
    public static string GenericView(string text, UnitSyntax syntax, IReadOnlyDictionary<RoutineDeclarationSyntax, RoutineSymbol> bodies)
    {
        var characters = text.ToCharArray();
        foreach (var declaration in syntax.Implementation.Declarations)
        {
            if (declaration is not RoutineDeclarationSyntax { Body: { } body } routineSyntax) continue;
            bodies.TryGetValue(routineSyntax, out var routine);
            if (routine is not null && Lowerer.IsGeneric(routine)) continue;
            if (routine is not null && routine.Declaration == routineSyntax && routine.Container is UnitSymbol)
            {
                // A routine of the implementation section's own: its heading, then forward in place of its body.
                var (start, end) = Extent(body);
                Blank(characters, start, end);
                "forward;".CopyTo(0, characters, start, 8);
            }
            else
            {
                var (start, end) = Extent(routineSyntax);
                Blank(characters, start, end);
            }
        }
        if (syntax.Initialization is { } initialization) Blank(characters, Extent(initialization).Start, Extent(initialization).End);
        if (syntax.Finalization is { } finalization) Blank(characters, Extent(finalization).Start, Extent(finalization).End);
        return new string(characters);
    }

    /// <summary>Where a node's text starts and ends, from its first token to its last.</summary>
    static (int Start, int End) Extent(SyntaxNode node)
    {
        var first = node.FirstToken()!;
        var last = node.LastToken()!;
        return (first.Position, last.Position + last.Text.Length);
    }

    /// <summary>The characters from one place to another made spaces, but line breaks.</summary>
    static void Blank(char[] characters, int start, int end)
    {
        for (int i = start; i < end; i++)
            if (characters[i] != '\r' && characters[i] != '\n') characters[i] = ' ';
    }
}
