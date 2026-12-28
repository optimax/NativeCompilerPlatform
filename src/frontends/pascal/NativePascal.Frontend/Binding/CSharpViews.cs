// The Pascal view of the build's C# libraries (TO-DO-PAS "Native Pascal: The Pascal View of a C# Library"; Documents/
// architecture/pascal-csharp-across-draft.md, sections 8.2 and 8.9): each C# namespace a Pascal unit, generated from the
// declarations of the C# libraries and the core given to the build (DeclaredLibrary) when a source reaches the namespace,
// with the namespaces its declarations name, and bound as a unit given as a .nlib is: interface sections alone, never
// lowered, no E2065 (Binder.BindViews). Its symbols keep the declarations' HNIR names (NamespaceView.HnirName), and what
// Pascal cannot use is declared all the same, a stand-in where Pascal has no type for it, and refused with NP0007 at each
// use in the program's own sources (NamespaceView.NotUsableOf, PascalCompilation.Reference and the binder's checks).
//
// The namespaces a view reaches may name each other in a cycle, which Pascal's uses clauses cannot: they are generated and
// bound together, their declarations in one order across their units (Generation.Order): first each unit's stand-ins, its
// enumerations and its classes and interfaces declared forward, then its records and the classes and interfaces completed,
// each after what it needs (a class after its base and interfaces, a record after the records its members name). A member
// whose type is declared after it in that order is a stand-in, refused with NP0007 "declared after it in its view" where it
// is used. A type of another namespace is named with its module in front (NativeCore.System.Object), which a view's own
// scope finds (ViewUnitsScope); a Pascal type that a name of the view hides is named through Pascal's System unit as
// Pascal.Integer. System.Object, the root, is the core's declaration of HNIR name object, the core code's own root class
// (ObjectName; the across draft's section 8.10, the block after its list), with a Free of the lowering's own (ObjectFree;
// TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code") and the descriptor's services as TObject declares them, of
// a class reference type of its own (ObjectService, ObjectClass; TO-DO-PAS "Native Pascal: System.Object's Services and
// Supports of a C# Object"). What the core's declarations name and do not declare yet
// (IDisposable, IEnumerable<T> and the rest, the block's point 6) is a stand-in of the core's (TO-DO-PAS "Native Pascal: The
// Line Brought to the Core's Declarations"), and String and the primitive types, whose values the declarations give as HNIR's
// string and primitives (the block's point 3), are Pascal's own types, each a name of it (Int32 = Integer, &String = string),
// whatever members the declarations give them (PascalTypeOf; TO-DO-PAS "Native Pascal: The Core's Int32 and String Named in a
// Pascal Program").
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>
/// Why a declaration of a C# library's view is not usable in Native Pascal (NP0007; the across draft's section 8.9): the
/// declaration as C#'s declarations name it, why, and whether a later "Across" slice (the draft's section 4) or task brings
/// it (Yet).
/// </summary>
public sealed record NotUsable(string Declaration, string Why, bool Yet)
{
    /// <summary>
    /// The modules that declare a name of one namespace where a source names it alone (TO-DO-PAS "Native Pascal: C#'s
    /// Namespaces as Units"; the across draft's section 8.3): then the use is NP0004, naming them, not NP0007; null otherwise.
    /// </summary>
    public string? Modules { get; init; }

    /// <summary>
    /// NP0007's message: "'{declaration}' is not usable in Native Pascal: {why}", "… yet: {why}" for what comes later; NP0004's
    /// where two modules declare the name: "'{declaration}' is in more than one module ({modules}): name it with its module in front".
    /// </summary>
    public string Message => Modules is not null ? $"{InModules(Declaration, Modules)}: name it with its module in front"
        : $"'{Declaration}' is not usable in Native Pascal{(Yet ? " yet" : "")}: {Why}";

    /// <summary>
    /// NP0004's words for a name of the modules given (joined by ", "): "'{name}' is in more than one module ({modules})"; where one
    /// module's library alone declares it under its module's name, a C# library the build takes under its module's prefix though it
    /// has it alone, as a library of the build was built against it so (DeclaredLibrary.Twins), or a twin whose namespace the other
    /// twin has not, "'{name}' is in the module {module}, whose library the build takes under its module's name" (TO-DO-PAS "Native
    /// Pascal: A Unit Built Against Both Twins, Given One Twin by Its Module's Name, Accepted as ncs Accepts It?").
    /// </summary>
    public static string InModules(string name, string modules) => modules.Contains(", ", StringComparison.Ordinal)
        ? $"'{name}' is in more than one module ({modules})" : $"'{name}' is in the module {modules}, whose library the build takes under its module's name";
}

/// <summary>
/// What a view's generation knows of a declaration it wrote, at the declaration's first token: its name as C#'s declarations
/// name it, its HNIR name (null for a constant and a stand-in), why it is not usable, its declared type and its library's
/// module (a type's), and whether it is a readonly field.
/// </summary>
internal sealed record ViewMark(string Display, string? Hnir, NotUsable? NotUsable)
{
    public NlibType? Type { get; init; }
    public NlibMember? Member { get; init; }
    public string? Module { get; init; }
    public bool ReadOnly { get; init; }
}

/// <summary>
/// A C# namespace's Pascal unit (the across draft's section 8.2): its generated text, its unit, bound, and what its
/// declarations are in C#'s libraries, read back by their symbols.
/// </summary>
public sealed class NamespaceView
{
    readonly Dictionary<int, ViewMark> marks;
    internal readonly List<AsterDiagnostic> diagnostics = [];
    /// <summary>The stand-ins made for its names after it was bound (PascalCompilation.StandIn), and what each says where a source names it.</summary>
    internal readonly Dictionary<Symbol, ViewMark> standIns = [];

    internal NamespaceView(string name, SourceText text, UnitSymbol unit, Dictionary<int, ViewMark> marks, IReadOnlyList<string> modules,
        IReadOnlyDictionary<string, List<string>> shared)
    {
        Name = name;
        Text = text;
        Unit = unit;
        Reached = unit;
        Modules = modules;
        Shared = shared;
        this.marks = marks;
    }

    /// <summary>The namespace's name, the unit's.</summary>
    public string Name { get; }
    /// <summary>The unit's text, as generated.</summary>
    public SourceText Text { get; }
    /// <summary>The unit, its interface bound.</summary>
    public UnitSymbol Unit { get; }
    /// <summary>The modules of the C# libraries that declare types in the namespace, in the build's order.</summary>
    public IReadOnlyList<string> Modules { get; }
    /// <summary>
    /// The names of types that more than one module declares in the namespace, each with those modules, the first the one whose
    /// type the view declares (TO-DO-PAS "Native Pascal: C#'s Namespaces as Units").
    /// </summary>
    public IReadOnlyDictionary<string, List<string>> Shared { get; }
    /// <summary>
    /// The unit a source reaches by the namespace's name (PascalCompilation.NamespaceUnit): Unit, or, where two modules declare
    /// a name, a unit of Unit's symbols with a stand-in for that name, which NP0004 refuses where a source names it.
    /// </summary>
    public UnitSymbol Reached { get; internal set; }
    /// <summary>What parsing and binding the text reported: nothing, for a view generated as it should be.</summary>
    public IReadOnlyList<AsterDiagnostic> Diagnostics => diagnostics;

    /// <summary>
    /// The HNIR name of what a symbol of the view declares (the across draft's section 8.2, "HNIR names"): a type's, a method's,
    /// an accessor's or a constructor's function's, a static field's global's, a field's own name; null for a constant, a
    /// stand-in and a symbol of another source.
    /// </summary>
    public string? HnirName(Symbol symbol) => MarkOf(symbol)?.Hnir;

    /// <summary>Why a symbol of the view is not usable in Native Pascal (NP0007), or null where it is usable.</summary>
    public NotUsable? NotUsableOf(Symbol symbol) => MarkOf(symbol)?.NotUsable;

    /// <summary>The declaration a type of the view is made from, or null.</summary>
    public NlibType? DeclarationOf(TypeSymbol type) => MarkOf(type)?.Type;

    /// <summary>The member declaration a routine or field of the view is made from, or null.</summary>
    public NlibMember? MemberDeclarationOf(Symbol symbol) => MarkOf(symbol)?.Member;

    /// <summary>A symbol's declaration as C#'s declarations name it (Shapes.Circle.Area()), or null for a symbol of another source.</summary>
    public string? DisplayName(Symbol symbol) => MarkOf(symbol)?.Display;

    internal ViewMark? MarkOf(Symbol symbol) =>
        standIns.TryGetValue(symbol, out var made) ? made
        : symbol.Declaration is { } declaration && declaration.Source == Text && marks.TryGetValue(declaration.Span.Start, out var mark) ? mark : null;
}

/// <summary>
/// The scope a view's units name each other's units in: a namespace with a module of its libraries in front
/// (NativeCore.System), and Pascal's System unit as Pascal (or the name the view gives it), which a view's own names hide.
/// </summary>
internal sealed class ViewUnitsScope : Scope
{
    readonly Dictionary<string, UnitSymbol> units = new(StringComparer.OrdinalIgnoreCase);

    public ViewUnitsScope() : base(null, null) { }

    public void Add(string name, UnitSymbol unit) => units.TryAdd(name, unit);

    public override UnitSymbol? FindUnitHere(string name) => units.TryGetValue(name, out var unit) ? unit : null;
}

/// <summary>
/// The scope at the root of each source's chain, under its uses clauses, whose units are C#'s namespaces (TO-DO-PAS "Native
/// Pascal: C#'s Namespaces as Units"; the across draft's section 8.3; PascalCompilation.NamespaceUnit): a dotted name that no
/// uses clause names reaches a namespace no Pascal unit of the build has (System.IO.&amp;File), or a module's namespace with
/// the module's name in front (NativeCore.System.Math), without a uses clause, as Pascal's unit-qualified names do with one.
/// </summary>
internal sealed class NamespacesScope(PascalCompilation compilation) : Scope(null, null)
{
    public override UnitSymbol? FindUnitHere(string name) => compilation.NamespaceUnit(name);
}

/// <summary>
/// A view's group generated: each namespace's text, its marks, its modules and the names more than one module declares in it,
/// and the order the group's declarations bind in.
/// </summary>
internal sealed record GeneratedViews(
    IReadOnlyList<(string Namespace, string Text, Dictionary<int, ViewMark> Marks, IReadOnlyList<string> Modules, IReadOnlyDictionary<string, List<string>> Shared)> Views,
    IReadOnlyList<(int View, int Declaration)> Order, IReadOnlyDictionary<string, string> Aliases);

/// <summary>The build's C# libraries' declarations by namespace, and their Pascal views generated on demand.</summary>
internal sealed class CSharpViews
{
    /// <summary>The stand-in type of what Pascal has no type of, declared in each view.</summary>
    public const string StandIn = "__Unusable";

    /// <summary>The words a name is escaped from (&amp;File) besides the reserved words: those a class's declaration reads otherwise.</summary>
    static readonly HashSet<string> contextualWords = new(StringComparer.OrdinalIgnoreCase) { "private", "protected", "public", "published", "strict", "automated", "out" };

    /// <summary>
    /// The types whose instance members Pascal's helpers name otherwise (the across draft's section 8.9, "Not yet"): System.Array;
    /// String and the primitive types are Pascal's own types, whose members are never the view's (PascalTypeOf).
    /// </summary>
    static readonly HashSet<string> helpedTypes = new(StringComparer.Ordinal) { "System.Array" };

    sealed class Space(string name)
    {
        public readonly string Name = name;
        public readonly List<Entry> Types = [];
        public readonly List<string> Modules = [];
        /// <summary>A name of a type without type parameters that more than one module declares here, and those modules, the view's first.</summary>
        public readonly Dictionary<string, List<string>> Shared = new(StringComparer.OrdinalIgnoreCase);
        public bool Bound;
    }

    sealed class Entry(NlibType type, string module, Space space)
    {
        public readonly NlibType Type = type;
        public readonly string Module = module;
        public readonly Space Space = space;
        public Entry? Outer;
        public readonly List<Entry> Nested = [];
        /// <summary>The other of two types of one scope whose names differ only in case: the first is their stand-in, the second left out.</summary>
        public Entry? Twin;
        public bool Dropped;
        public NotUsable? Unusable;
        public bool Resolved;
        /// <summary>Whether another module declares its name in its namespace too (Space.Shared): it is named with its module in front.</summary>
        public bool Shared;
        /// <summary>The Pascal names of its own type parameters in the view, chosen to avoid case collisions with outer type parameters or members.</summary>
        public readonly List<string> ViewTypeParameters = [];

        public string SimpleName => Type.Name[(Type.Name.LastIndexOf('.') + 1)..];
        public string Display => (Shared ? Module + "." : "") + (Type.Container.Length > 0 ? Type.Container + "." : "") + Type.Name + TypeParameterList(Type.TypeParameters);
        public Entry Top => Outer is null ? this : Outer.Top;
        public int TotalArity => (Outer?.TotalArity ?? 0) + Type.TypeParameters.Length;
        /// <summary>Whether it is a record, class, interface or non-generic delegate of the view: not a name of Pascal's own type (PascalTypeOf).</summary>
        public bool IsAggregate => Type.Kind is NlibTypeKind.Class or NlibTypeKind.Struct or NlibTypeKind.Interface or NlibTypeKind.Delegate && PascalTypeOf(Type) is null;
    }

    readonly Dictionary<string, Entry> byHnir = new(StringComparer.Ordinal);
    readonly Dictionary<string, Space> spaces = new(StringComparer.OrdinalIgnoreCase);
    readonly int pointerSize;

    /// <summary>
    /// The values' root's HNIR name in the declarations: the core code's own root class (Module.RootClass), which the core's
    /// declarations declare as C#'s System.Object (TypeSymbol.IsValuesRoot; the across draft's section 8.10, the block after its list).
    /// </summary>
    public const string ObjectName = "object";

    /// <summary>Whether a declaration is C#'s System.Object, the values' root, which its code names HNIR's object (TypeSymbol.IsValuesRoot).</summary>
    public static bool IsValuesRoot(NlibType type) => type is { Kind: NlibTypeKind.Class, Container: "System", Name: "Object", Base: null };

    /// <summary>
    /// The marks of System.Object's Free and of the descriptor's services its view declares as TObject declares them (ClassType,
    /// ClassName, ClassParent, InstanceSize, InheritsFrom, ClassInfo, UnitName, GetInterface; the across draft's sections 8.6 and
    /// 8.11, item 6; Dispatch, MethodAddress, MethodName and FieldAddress, for a Pascal class derived from a C# class, item 18),
    /// which no library's code has: the prefix and the service's name, which the lowering makes of the descriptor as TObject's
    /// reads it (Lowering\Lowerer.CSharp.cs' ObjectServiceCall).
    /// </summary>
    public const string ObjectService = "$System.Object.";

    /// <summary>
    /// The mark of System.Object's Free: the lowering makes it, HNIR's Free where the object is not nil (the across draft's
    /// section 8.6, "Destruction: Free"; Lowering\Lowerer.CSharp.cs).
    /// </summary>
    public const string ObjectFree = ObjectService + "Free";

    /// <summary>
    /// The mark of System.Object's virtual destructor Destroy, which stands for HNIR's destructors (the across draft's section 8.6,
    /// "Destruction"; TO-DO-PAS "Native Pascal: The Destructor of a Class Derived From C#"): Obj.Destroy is HNIR's Free without the
    /// test for nil, an override of it a Pascal class's HNIR destructor, and its inherited call at a destructor's end nothing
    /// (Lowering\Lowerer.CSharp.cs' DestroyCall).
    /// </summary>
    public const string ObjectDestroy = ObjectService + "Destroy";

    /// <summary>
    /// The class reference type of System.Object that the view of the namespace System declares after the class (class of
    /// &amp;Object), the type of its ClassType and ClassParent and of InheritsFrom's parameter, as TClass is TObject's.
    /// </summary>
    public const string ObjectClass = "__ObjectClass";

    /// <summary>The names of the descriptor's services System.Object's view declares besides Free (ObjectService).</summary>
    static readonly string[] ObjectServices = ["ClassType", "ClassName", "ClassParent", "InstanceSize", "InheritsFrom", "ClassInfo", "UnitName", "GetInterface",
        "Dispatch", "MethodAddress", "MethodName", "FieldAddress"];

    /// <summary>Why a stand-in for a type the core's declarations name and do not declare is not usable (AddUndeclared).</summary>
    const string UndeclaredByCore = "a type the core's declarations do not declare yet";

    public CSharpViews(IReadOnlyList<DeclaredLibrary> libraries, int pointerSize = 8)
    {
        this.pointerSize = pointerSize;
        var byName = new Dictionary<string, Entry>(StringComparer.Ordinal);
        var all = new List<Entry>();
        foreach (var library in libraries)
        {
            var module = library.Module.Length > 0 ? library.Module : library.Name;
            foreach (var type in library.Declarations)
            {
                // A unit's free members are Pascal's own; a type of the global namespace has no unit to be in.
                if (type.Kind == NlibTypeKind.Unit || type.Container.Length == 0) continue;
                // A name two modules declare in one namespace, of one HNIR name, since C#'s are the namespace's and the type's: the
                // view declares the first module's, a source names each with its module's name in front, and the name alone is
                // NP0004, naming the modules (TO-DO-PAS "Native Pascal: C#'s Namespaces as Units"; the across draft's section 8.3).
                var key = type.Container + "." + type.Name + "`" + type.TypeParameters.Length;
                if (byName.TryGetValue(key, out var first) || byHnir.TryGetValue(type.HnirName, out first))
                {
                    if (!string.Equals(first.Module, module, StringComparison.OrdinalIgnoreCase) && first.Type.Container == type.Container)
                    {
                        if (!first.Space.Modules.Contains(module, StringComparer.OrdinalIgnoreCase)) first.Space.Modules.Add(module);
                        if (type.TypeParameters.IsEmpty && type.Name.IndexOf('.') < 0 && first.Type.Name == type.Name)
                        {
                            if (!first.Space.Shared.TryGetValue(type.Name, out var modules)) first.Space.Shared[type.Name] = modules = [first.Module];
                            if (!modules.Contains(module, StringComparer.OrdinalIgnoreCase)) modules.Add(module);
                            first.Shared = true;
                        }
                    }
                    continue;
                }
                if (!spaces.TryGetValue(type.Container, out var space)) spaces[type.Container] = space = new Space(type.Container);
                if (!space.Modules.Contains(module, StringComparer.OrdinalIgnoreCase)) space.Modules.Add(module);
                var entry = new Entry(type, module, space);
                byName[key] = entry;
                byHnir[type.HnirName] = entry;
                all.Add(entry);
            }
        }
        // What the core's declarations name and do not declare: the core, the library that depends on no other of the build and
        // declares the namespace System.
        var given = libraries.Select(l => l.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (libraries.FirstOrDefault(l => !l.Manifest.Dependencies.Any(d => given.Contains(d.Name)) && l.Declarations.Any(t => t.Container == "System")) is { } core)
            AddUndeclared(core, byName, all);
        // Nested types in their types, each type's in its declarations' order. Match by outer HNIR name first so a type nested
        // in a generic type (ImmutableArray<T>.Builder) attaches to ImmutableArray<T> rather than non-generic ImmutableArray.
        var outers = new Dictionary<string, Entry>(StringComparer.Ordinal);
        foreach (var entry in all) outers.TryAdd(entry.Type.Container + "." + entry.Type.Name, entry);
        foreach (var entry in all)
        {
            int dot = entry.Type.Name.LastIndexOf('.');
            if (dot < 0) entry.Space.Types.Add(entry);
            else
            {
                Entry? outer = null;
                var outerHnir = OuterHnirName(entry.Type.HnirName);
                if (outerHnir is not null && byHnir.TryGetValue(outerHnir, out var byHnirOuter) && byHnirOuter != entry) outer = byHnirOuter;
                else if (outers.TryGetValue(entry.Type.Container + "." + entry.Type.Name[..dot], out var byNameOuter) && byNameOuter != entry) outer = byNameOuter;
                if (outer is not null)
                {
                    entry.Outer = outer;
                    outer.Nested.Add(entry);
                }
            }
        }
        foreach (var space in spaces.Values) FindTwins(space.Types);
        foreach (var entry in all) FindTwins(entry.Nested);
    }

    /// <summary>The prefix of a nested type's HNIR name before its last dot outside angle brackets; null if none.</summary>
    static string? OuterHnirName(string hnir)
    {
        int depth = 0;
        for (int i = hnir.Length - 1; i >= 0; i--)
        {
            char c = hnir[i];
            if (c == '>') depth++;
            else if (c == '<') depth--;
            else if (c == '.' && depth == 0) return hnir[..i];
        }
        return null;
    }

    /// <summary>
    /// A stand-in, not usable yet, for each type the core's declarations name and do not declare (.NET's types its code takes
    /// from .NET's assemblies: IDisposable, IEnumerable&lt;T&gt; and the rest; the across draft's section 8.10, the block after its
    /// list, point 6), in a namespace of the core's declarations, of the core's module: a use of it, or of a member that names
    /// it, is NP0007 saying so, where the view would leave the member out as of a library the build does not have.
    /// </summary>
    void AddUndeclared(DeclaredLibrary core, Dictionary<string, Entry> byName, List<Entry> all)
    {
        var module = core.Module.Length > 0 ? core.Module : core.Name;
        void Named(HType? type)
        {
            switch (type)
            {
                case ArrayType array: Named(array.Element); break;
                case PointerType pointer: Named(pointer.Element); break;
                case FixedBufferType buffer: Named(buffer.Element); break;
                case NullableType nullable: Named(nullable.Value); break;
                case ClassType named: Add(named.Name, NlibTypeKind.Class, named.TypeArguments); break;
                case StructType named: Add(named.Name, NlibTypeKind.Struct, named.TypeArguments); break;
                case InterfaceType named: Add(named.Name, NlibTypeKind.Interface, named.TypeArguments); break;
                case EnumType named: Add(named.Name, NlibTypeKind.Enum, []); break;
            }
        }
        void Add(string hnir, NlibTypeKind kind, ImmutableArray<HType> arguments)
        {
            if (!arguments.IsDefault)
                foreach (var argument in arguments) Named(argument);
            if (byHnir.ContainsKey(hnir)) return;
            int tick = hnir.LastIndexOf('`');
            int arity = tick > 0 && int.TryParse(hnir.AsSpan(tick + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var count) ? count : 0;
            var full = arity > 0 ? hnir[..tick] : hnir;
            int dot = full.LastIndexOf('.');
            if (dot <= 0 || !IsIdentifier(full[(dot + 1)..]) || !spaces.TryGetValue(full[..dot], out var space)
                || !space.Modules.Contains(module, StringComparer.OrdinalIgnoreCase)) return;
            var key = full + "`" + arity;
            if (byName.ContainsKey(key)) return;
            ImmutableArray<NlibTypeParameter> parameters = [.. Enumerable.Range(1, arity).Select(i => new NlibTypeParameter(arity == 1 ? "T" : "T" + i.ToString(CultureInfo.InvariantCulture), []))];
            var entry = new Entry(new NlibType(kind, full[..dot], full[(dot + 1)..], hnir, NlibModifiers.None) { TypeParameters = parameters }, module, space) { Resolved = true };
            entry.Unusable = new NotUsable(entry.Display, UndeclaredByCore, true);
            byName[key] = entry;
            byHnir[hnir] = entry;
            all.Add(entry);
        }
        foreach (var type in core.Declarations)
        {
            Named(type.Base);
            foreach (var listed in type.Interfaces) Named(listed);
            foreach (var member in type.Members)
            {
                Named(member.Type);
                foreach (var parameter in member.Parameters) Named(parameter.Type);
            }
        }
    }

    /// <summary>Two types of one scope whose names differ only in case: the first their stand-in naming both, the second left out.</summary>
    static void FindTwins(List<Entry> types)
    {
        foreach (var group in types.GroupBy(e => e.Type.Name.ToLowerInvariant() + "`" + e.Type.TypeParameters.Length))
        {
            var named = group.ToList();
            for (int i = 1; i < named.Count; i++)
                if (!string.Equals(named[i].Type.Name, named[0].Type.Name, StringComparison.Ordinal))
                {
                    var first = named[0];
                    if (first.Twin is null) first.Twin = named[i];
                    named[i].Twin = named[0];
                    named[i].Dropped = true;
                }
        }
    }

    /// <summary>Whether a C# library of the build declares a type in a namespace.</summary>
    public bool Declares(string name) => spaces.ContainsKey(name);

    /// <summary>A module, as the build names it, of whose libraries one declares a type in a namespace; null where none does.</summary>
    public string? ModuleOf(string module, string name) =>
        spaces.TryGetValue(name, out var space) ? space.Modules.FirstOrDefault(m => string.Equals(m, module, StringComparison.OrdinalIgnoreCase)) : null;

    /// <summary>The namespaces' names, a module of their libraries in front, by which the views name each other.</summary>
    public IEnumerable<(string Name, string Namespace)> ModuleNames(string name)
    {
        if (spaces.TryGetValue(name, out var space))
            foreach (var module in space.Modules) yield return (module + "." + space.Name, space.Name);
    }

    /// <summary>The view of a namespace and of the namespaces it reaches that have none yet, generated; null where no library declares the namespace or it is generated.</summary>
    public GeneratedViews? Generate(string name)
    {
        if (!spaces.TryGetValue(name, out var space) || space.Bound) return null;
        var generation = new Generation(this);
        var result = generation.Run(space);
        foreach (var generated in generation.Group) generated.Bound = true;
        return result;
    }

    // ----- What Pascal cannot use (the across draft's section 8.9) -----

    NotUsable? UnusableOf(Entry entry)
    {
        if (entry.Resolved) return entry.Unusable;
        entry.Resolved = true;
        var (why, yet) = TypeReason(entry);
        if (why is not null) entry.Unusable = new NotUsable(entry.Display, why, yet);
        return entry.Unusable;
    }

    static NlibMember? InvokeMember(NlibType type) =>
        type.Members.FirstOrDefault(m => m.Kind == NlibMemberKind.Method && m.Name == "Invoke");

    (string? Why, bool Yet) TypeReason(Entry entry)
    {
        var type = entry.Type;
        if (entry.Twin is { } twin)
        {
            var (first, second) = entry.Dropped ? (twin, entry) : (entry, twin);
            return ($"one of two types, '{first.Display}' and '{second.Display}', whose names differ only in case, which Pascal's names do not", false);
        }
        if (entry.Outer is { } outer && UnusableOf(outer) is { } outerReason)
            return ($"a type nested in '{outer.Display}', which is not usable in Native Pascal{(outerReason.Yet ? " yet" : "")}", outerReason.Yet);
        if (entry.Outer is { Type.Kind: NlibTypeKind.Interface }) return ("a type nested in an interface, which Pascal's interfaces have not", false);
        if (!IsIdentifier(entry.SimpleName)) return ("a type whose name is not an identifier", false);
        if (type.Only is { } only) return ($"{only.What}, which only C# uses", false);
        // String and the primitive types, which the core's declarations declare by their values' HNIR type: Pascal's own types,
        // whatever members they have (WriteAlias).
        if (PascalTypeOf(type) is not null) return (null, false);
        switch (type.Kind)
        {
            case NlibTypeKind.Delegate:
                if (!type.TypeParameters.IsEmpty) return ("a generic delegate type", true);
                if (InvokeMember(type) is null) return ("a delegate without Invoke", false);
                return (null, false);
            case NlibTypeKind.Distinct or NlibTypeKind.Unit:
                return ("a type Pascal's view of C# does not declare", false);
            case NlibTypeKind.Enum:
                return EnumReason(type);
            case NlibTypeKind.Class:
                return BaseOf(entry) is { } baseType ? BaseReason("a class", baseType) : (null, false);
            case NlibTypeKind.Interface:
                foreach (var parent in type.Interfaces)
                    if (parent is InterfaceType named)
                    {
                        if (!byHnir.TryGetValue(named.Name, out var found)) return ($"an interface whose base '{named.Name}' is in a library the build does not have", false);
                        // A base the core's declarations do not declare yet (AddUndeclared), whose methods a class implementing it would lack.
                        if (UnusableOf(found) is { Why: UndeclaredByCore })
                            return ($"an interface whose base '{found.Display}' is not usable in Native Pascal yet", true);
                    }
                return (null, false);
        }
        return (null, false);
    }

    /// <summary>A class's base: its declaration's, System.Object's for none, null for System.Object itself, the root.</summary>
    static HType? BaseOf(Entry entry) =>
        entry.Type.Kind != NlibTypeKind.Class ? null : entry.Type.Base ?? (entry.Type.HnirName == ObjectName ? null : HType.Object);

    Entry? BaseEntry(Entry entry) => BaseOf(entry) switch
    {
        ObjectType => byHnir.GetValueOrDefault(ObjectName),
        ClassType named => byHnir.GetValueOrDefault(named.Name),
        _ => null,
    };

    (string? Why, bool Yet) BaseReason(string what, HType baseType)
    {
        string name;
        ImmutableArray<HType> arguments = [];
        switch (baseType)
        {
            case ObjectType:
                name = ObjectName;
                break;
            case ClassType named:
                name = named.Name;
                arguments = named.TypeArguments;
                break;
            default:
                return ($"{what} whose base Pascal has no type of", false);
        }
        if (!byHnir.TryGetValue(name, out var found))
            return ($"{what} whose base '{(baseType is ObjectType ? "System.Object" : name)}' is in a library the build does not have", false);
        if (UnusableOf(found) is { } reason) return ($"{what} whose base '{found.Display}' is not usable in Native Pascal{(reason.Yet ? " yet" : "")}", reason.Yet);
        if (!arguments.IsDefaultOrEmpty)
            foreach (var argument in arguments)
                if (TypeArgumentReason(what, argument) is { Why: not null } argReason) return argReason;
        return (null, false);
    }

    (string? Why, bool Yet) TypeArgumentReason(string what, HType argument)
    {
        switch (argument)
        {
            case TypeParameterType or StringType or ObjectType:
                return (null, false);
            case PrimitiveType primitive:
                return PascalName(primitive.Kind) is not null ? (null, false) : ($"{what} whose base has a type argument Pascal has no type of", false);
            case ArrayType array:
                return TypeArgumentReason(what, array.Element);
            case EnumType named:
                return NamedArgumentReason(what, named.Name, []);
            case ClassType named:
                return NamedArgumentReason(what, named.Name, named.TypeArguments);
            case StructType named:
                return NamedArgumentReason(what, named.Name, named.TypeArguments);
            case InterfaceType named:
                return NamedArgumentReason(what, named.Name, named.TypeArguments);
            default:
                return ($"{what} whose base has a type argument ({Display(argument)}) Pascal has no type of", false);
        }
    }

    (string? Why, bool Yet) NamedArgumentReason(string what, string hnir, ImmutableArray<HType> arguments)
    {
        if (!byHnir.TryGetValue(hnir, out var found))
            return ($"{what} whose base names '{hnir}', in a library the build does not have", false);
        if (UnusableOf(found) is { } reason)
            return ($"{what} whose base names '{found.Display}', which is not usable in Native Pascal{(reason.Yet ? " yet" : "")}", reason.Yet);
        if (!arguments.IsDefaultOrEmpty)
            foreach (var argument in arguments)
                if (TypeArgumentReason(what, argument) is { Why: not null } argReason) return argReason;
        return (null, false);
    }

    static (string? Why, bool Yet) EnumReason(NlibType type)
    {
        if (type.Underlying is PrimitiveType { Kind: not (PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.I16 or PrimitiveKind.U16 or PrimitiveKind.I32 or PrimitiveKind.U32) } underlying)
            return ($"an enumeration of {NetName(underlying)}, an underlying type Pascal's enumerations have not", false);
        bool any = false;
        foreach (var member in type.Members)
        {
            if (member.Kind != NlibMemberKind.Constant || !IsIdentifier(member.Name)) continue;
            any = true;
            if (IntegerOf(member.Value) is not { } value || value < int.MinValue || value > int.MaxValue)
                return ($"an enumeration of a value Pascal's enumerations have not ({(member.Value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) : member.Value)})", false);
        }
        return any ? (null, false) : ("an enumeration of no values, which Pascal's enumerations have not", false);
    }

    // ----- Names -----

    static bool IsIdentifier(string name)
    {
        if (name.Length == 0 || !(char.IsLetter(name[0]) || name[0] == '_')) return false;
        foreach (var c in name)
            if (!(char.IsLetterOrDigit(c) || c == '_')) return false;
        return true;
    }

    /// <summary>A name as Pascal reads it: a reserved word, or a word a class's declaration reads otherwise, escaped (&amp;Type).</summary>
    static string Escaped(string name) => SyntaxFacts.GetReservedWordKind(name) != SyntaxKind.None || contextualWords.Contains(name) ? "&" + name : name;

    static string TypeParameterList(ImmutableArray<NlibTypeParameter> parameters) =>
        parameters.IsEmpty ? "" : "<" + string.Join(", ", parameters.Select(p => p.Name)) + ">";

    static string? PascalName(PrimitiveKind kind) => kind switch
    {
        PrimitiveKind.Bool => "Boolean", PrimitiveKind.Char => "Char", PrimitiveKind.I8 => "ShortInt", PrimitiveKind.U8 => "Byte",
        PrimitiveKind.I16 => "SmallInt", PrimitiveKind.U16 => "Word", PrimitiveKind.I32 => "Integer", PrimitiveKind.U32 => "Cardinal",
        PrimitiveKind.I64 => "Int64", PrimitiveKind.U64 => "UInt64", PrimitiveKind.F32 => "Single", PrimitiveKind.F64 => "Double",
        PrimitiveKind.NInt => "NativeInt", PrimitiveKind.NUInt => "NativeUInt", _ => null,
    };

    /// <summary>
    /// Pascal's own type that a type of the declarations is, where its values are HNIR's string or a primitive, as the core's
    /// declarations give String and the primitive types (their Underlying; the across draft's section 8.10, the block after its
    /// list, point 3): string for System.String, else the type PascalName gives a member's slot of the primitive (System.Int32
    /// Integer, System.Char Char, System.IntPtr NativeInt, System.UIntPtr NativeUInt); null for any other type. It does not hang
    /// on the type's members: the name is Pascal's type whatever members the declarations give it, which are never the view's
    /// (TO-DO-PAS "Native Pascal: The Core's Int32 and String Named in a Pascal Program").
    /// </summary>
    static string? PascalTypeOf(NlibType type) => type.Kind is NlibTypeKind.Class or NlibTypeKind.Struct && type.TypeParameters.IsEmpty
        ? type.Underlying switch { StringType => "string", PrimitiveType primitive => PascalName(primitive.Kind), _ => null }
        : null;

    static string? PointerName(PrimitiveKind kind) => kind switch
    {
        PrimitiveKind.Bool => "PBoolean", PrimitiveKind.Char => "PChar", PrimitiveKind.I8 => "PShortInt", PrimitiveKind.U8 => "PByte",
        PrimitiveKind.I16 => "PSmallInt", PrimitiveKind.U16 => "PWord", PrimitiveKind.I32 => "PInteger", PrimitiveKind.U32 => "PCardinal",
        PrimitiveKind.I64 => "PInt64", PrimitiveKind.U64 => "PUInt64", PrimitiveKind.F32 => "PSingle", PrimitiveKind.F64 => "PDouble",
        PrimitiveKind.NInt => "PNativeInt", PrimitiveKind.NUInt => "PNativeUInt", _ => null,
    };

    /// <summary>The Pascal types a view names, which a name of its own hides (and then names through Pascal's System unit).</summary>
    static readonly string[] pascalNames =
    [
        "Boolean", "Char", "ShortInt", "Byte", "SmallInt", "Word", "Integer", "Cardinal", "Int64", "UInt64", "Single", "Double", "NativeInt",
        "NativeUInt", "TArray", "Pointer", "PPointer", "PBoolean", "PChar", "PShortInt", "PByte", "PSmallInt", "PWord", "PInteger", "PCardinal",
        "PInt64", "PUInt64", "PSingle", "PDouble", "PNativeInt", "PNativeUInt", "True", "False", "TGUID",
    ];

    static string NetName(PrimitiveType type) => type.Kind switch
    {
        PrimitiveKind.Bool => "Boolean", PrimitiveKind.Char => "Char", PrimitiveKind.I8 => "SByte", PrimitiveKind.U8 => "Byte",
        PrimitiveKind.I16 => "Int16", PrimitiveKind.U16 => "UInt16", PrimitiveKind.I32 => "Int32", PrimitiveKind.U32 => "UInt32",
        PrimitiveKind.I64 => "Int64", PrimitiveKind.U64 => "UInt64", PrimitiveKind.F32 => "Single", PrimitiveKind.F64 => "Double",
        PrimitiveKind.NInt => "IntPtr", PrimitiveKind.NUInt => "UIntPtr", _ => type.ToString(),
    };

    /// <summary>A type as C#'s declarations name it in a member's (Int32, IEnumerable&lt;String&gt;, Point[]).</summary>
    string Display(HType type) => type switch
    {
        PrimitiveType primitive => NetName(primitive),
        StringType => "String",
        ObjectType => "Object",
        VoidType => "Void",
        EnumType named => ShortName(named.Name, []),
        ClassType named => ShortName(named.Name, named.TypeArguments),
        StructType named => ShortName(named.Name, named.TypeArguments),
        InterfaceType named => ShortName(named.Name, named.TypeArguments),
        ArrayType array => Display(array.Element) + "[]",
        PointerType pointer => Display(pointer.Element) + "*",
        NullableType nullable => Display(nullable.Value) + "?",
        FixedBufferType buffer => $"{Display(buffer.Element)}[{buffer.Length}]",
        DelegateType => "delegate",
        TypeParameterType parameter => parameter.Name,
        _ => type.ToString(),
    };

    string ShortName(string hnir, ImmutableArray<HType> arguments)
    {
        var name = byHnir.TryGetValue(hnir, out var entry) ? entry.Type.Name : hnir[(hnir.LastIndexOf('.') + 1)..];
        if (name.IndexOf('`') is > 0 and var tick) name = name[..tick];
        return arguments.IsDefaultOrEmpty ? name : name + "<" + string.Join(", ", arguments.Select(Display)) + ">";
    }

    string ParametersDisplay(ImmutableArray<NlibParameter> parameters) =>
        string.Join(", ", parameters.Select(p => p.Passing switch { NlibPassing.Ref => "ref ", NlibPassing.Out => "out ", NlibPassing.In => "in ", _ => "" } + Display(p.Type)));

    /// <summary>A member as C#'s declarations name it: Shapes.Circle.Area(), Shapes.Circle.Circle(Double), Shapes.Circle.Radius.</summary>
    string MemberDisplay(Entry entry, NlibMember member) => member.Kind switch
    {
        NlibMemberKind.Constructor => $"{entry.Display}.{entry.SimpleName}({ParametersDisplay(member.Parameters)})",
        NlibMemberKind.Method or NlibMemberKind.Operator or NlibMemberKind.Conversion or NlibMemberKind.Destructor =>
            $"{entry.Display}.{member.Name}{TypeParameterList(member.TypeParameters)}({ParametersDisplay(member.Parameters)})",
        NlibMemberKind.Property when !member.Parameters.IsEmpty => $"{entry.Display}.this[{ParametersDisplay(member.Parameters)}]",
        _ => $"{entry.Display}.{member.Name}",
    };

    static long? IntegerOf(object? value) => value switch
    {
        int i => i, uint u => u, long l => l, ulong u when u <= long.MaxValue => (long)u, short s => s, ushort u => u, byte b => b, sbyte s => s,
        char c => c, _ => null,
    };

    /// <summary>A string as a Pascal constant: its printable runs quoted, other characters as #n.</summary>
    static string Quoted(string text)
    {
        if (text.Length == 0) return "''";
        var result = new StringBuilder();
        bool inQuotes = false;
        foreach (var c in text)
        {
            if (c >= ' ' && c < 127)
            {
                if (!inQuotes) result.Append('\'');
                inQuotes = true;
                result.Append(c == '\'' ? "''" : c.ToString());
            }
            else
            {
                if (inQuotes) result.Append('\'');
                inQuotes = false;
                result.Append('#').Append(((int)c).ToString(CultureInfo.InvariantCulture));
            }
        }
        if (inQuotes) result.Append('\'');
        return result.ToString();
    }

    /// <summary>A real constant as Pascal reads it, or null for one it has no literal of (NaN, an infinity).</summary>
    static string? RealText(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return null;
        var text = value.ToString(CultureInfo.InvariantCulture);
        return text.IndexOf('.') >= 0 || text.IndexOf('E') >= 0 ? text : text + ".0";
    }

    // ----- The generation of a group of views -----

    /// <summary>A member's slot's type as Pascal names it, or why Pascal cannot use it, or Missing where the build has no declaration of it.</summary>
    readonly record struct Slot(string Text, string? Why, bool Yet, bool Missing)
    {
        public static Slot Of(string text) => new(text, null, false, false);
        public static Slot Bad(string why, bool yet) => new(StandIn, why, yet, false);
        public static readonly Slot Absent = new("", null, false, true);
    }

    /// <summary>A routine of a type's view: a method, a constructor, an operator or a property's accessor, as its line declares it.</summary>
    sealed class Routine
    {
        public string Name = "";
        public string Keyword = "";
        public string TypeParameters = "";
        public int Arity;
        public bool Class, Static, Virtual, Abstract, Override, Final, Protected, Constructor, Operator, Overload, Reintroduce;
        public string Parameters = "";
        public string? Result;
        public string Key = "";
        public ViewMark Mark = null!;
    }

    sealed class Generation(CSharpViews views)
    {
        public readonly List<Space> Group = [];
        readonly HashSet<Space> inGroup = [];
        readonly Dictionary<Space, StringBuilder> bodies = [];
        readonly Dictionary<Space, Dictionary<int, ViewMark>> marks = [];
        readonly Dictionary<Space, int> counts = [];
        readonly Dictionary<Space, HashSet<string>> hidden = [];
        readonly Dictionary<Space, string> aliases = [];
        readonly Dictionary<Space, HashSet<string>> used = [];
        readonly Dictionary<(Space Space, string Key), string> synthesizedDelegates = [];
        readonly Dictionary<Space, int> synthesizedCounts = [];
        readonly List<(Space Space, int Index)> order = [];
        readonly HashSet<Entry> emitted = [], open = [];
        Entry? currentAggregate;

        public GeneratedViews Run(Space requested)
        {
            Collect(requested);
            foreach (var space in Group)
            {
                bodies[space] = new StringBuilder();
                marks[space] = [];
                counts[space] = 0;
                used[space] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in space.Types)
                {
                    AssignTypeParameters(entry, null);
                    AddNames(entry, names);
                }
                names.Add(StandIn);
                var hiddenNames = new HashSet<string>(pascalNames.Where(names.Contains), StringComparer.OrdinalIgnoreCase);
                hidden[space] = hiddenNames;
                var alias = "Pascal";
                while (names.Contains(alias)) alias += "_";
                aliases[space] = alias;
            }
            // First each unit's stand-ins, enumerations and classes and interfaces declared forward.
            foreach (var space in Group)
            {
                Declare(space, null, () => Write(space, $"  {StandIn} = record end;\n"),
                    new ViewMark($"{space.Name}.{StandIn}", null, new NotUsable($"{space.Name}.{StandIn}", "the view's stand-in for what Pascal has no type of", false)));
                foreach (var entry in space.Types)
                {
                    if (entry.Dropped) continue;
                    if (views.UnusableOf(entry) is { } reason) Declare(space, entry, () => WriteStandIn(entry, reason, 2), null);
                    else if (PascalTypeOf(entry.Type) is { } pascalType) Declare(space, entry, () => WriteAlias(entry, pascalType), null);
                    else if (entry.Type.Kind == NlibTypeKind.Enum) Declare(space, entry, () => WriteEnum(entry, 2), null);
                    else if (entry.Type.Kind is NlibTypeKind.Class or NlibTypeKind.Interface)
                    {
                        var keyword = entry.Type.Kind == NlibTypeKind.Class ? "class" : "interface";
                        var typeParams = FormatTypeParameters(entry.ViewTypeParameters);
                        Declare(space, null, () => Write(space, $"  {Escaped(entry.SimpleName)}{typeParams} = {keyword};\n"), TypeMark(entry));
                        // System.Object's class reference type, of its services (ObjectClass).
                        if (IsValuesRoot(entry.Type))
                            Declare(space, null, () => Write(space, $"  {ObjectClass} = class of {Escaped(entry.SimpleName)};\n"), null);
                    }
                }
            }
            // Then the records, classes and interfaces, each after what it needs.
            var remaining = Group.SelectMany(s => s.Types).Where(e => !e.Dropped && e.IsAggregate && views.UnusableOf(e) is null).ToList();
            var needs = remaining.ToDictionary(e => e, Needs);
            while (remaining.Count > 0)
            {
                int pick = remaining.FindIndex(e => needs[e].Hard.All(emitted.Contains) && needs[e].Soft.All(emitted.Contains));
                if (pick < 0) pick = remaining.FindIndex(e => needs[e].Hard.All(emitted.Contains));
                if (pick < 0) pick = 0;
                var entry = remaining[pick];
                remaining.RemoveAt(pick);
                EnsureSynthesizedDelegates(entry);
                Declare(entry.Space, entry, () => WriteAggregate(entry, 2), null);
            }
            var texts = new List<(string, string, Dictionary<int, ViewMark>, IReadOnlyList<string>, IReadOnlyDictionary<string, List<string>>)>();
            foreach (var space in Group)
            {
                var header = new StringBuilder();
                header.Append("unit ").Append(Dotted(space.Name)).Append(";\n\n");
                header.Append("// The Pascal view of the C# namespace ").Append(space.Name).Append(", generated by npas from the declarations of ")
                    .Append(space.Modules.Count == 1 ? "the C# library " : "the C# libraries ").Append(string.Join(", ", space.Modules)).Append('\n')
                    .Append("// (Documents/architecture/pascal-csharp-across-draft.md, section 8.2): bound to their code by its HNIR names, what\n")
                    .Append("// Pascal cannot use declared and refused with NP0007 where a program uses it.\n\n");
                header.Append("{$SCOPEDENUMS ON}\n\ninterface\n\n");
                var named = used[space].Where(n => !string.Equals(n, space.Name, StringComparison.OrdinalIgnoreCase)).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
                if (named.Count > 0) header.Append("uses\n  ").Append(string.Join(",\n  ", named)).Append(";\n\n");
                header.Append("type\n");
                int shift = header.Length;
                var shifted = new Dictionary<int, ViewMark>();
                foreach (var (position, mark) in marks[space]) shifted[position + shift] = mark;
                header.Append(bodies[space]).Append("\nimplementation\n\nend.\n");
                texts.Add((space.Name, header.ToString(), shifted, space.Modules, space.Shared));
            }
            var index = Group.Select((s, i) => (s, i)).ToDictionary(p => p.s, p => p.i);
            return new GeneratedViews(texts, [.. order.Select(o => (index[o.Space], o.Index))], Group.ToDictionary(s => s.Name, s => aliases[s], StringComparer.OrdinalIgnoreCase));
        }

        static string Dotted(string name) => string.Join(".", name.Split('.').Select(Escaped));

        /// <summary>The namespaces a namespace's declarations reach, without views yet, into the group.</summary>
        void Collect(Space space)
        {
            if (space.Bound || !inGroup.Add(space)) return;
            Group.Add(space);
            foreach (var entry in space.Types)
                foreach (var name in Referenced(entry))
                    if (views.byHnir.TryGetValue(name, out var reached)) Collect(reached.Space);
        }

        /// <summary>The HNIR names of the types a type's declaration names, its nested types' too.</summary>
        IEnumerable<string> Referenced(Entry entry)
        {
            if (views.UnusableOf(entry) is not null || PascalTypeOf(entry.Type) is not null) yield break;
            var types = new List<HType>();
            if (BaseOf(entry) is { } baseType) types.Add(baseType);
            types.AddRange(entry.Type.Interfaces);
            foreach (var member in entry.Type.Members)
            {
                types.Add(member.Type);
                foreach (var parameter in member.Parameters) types.Add(parameter.Type);
            }
            foreach (var type in types)
                foreach (var name in Names(type)) yield return name;
            foreach (var nested in entry.Nested)
                foreach (var name in Referenced(nested)) yield return name;
        }

        static IEnumerable<string> Names(HType type)
        {
            switch (type)
            {
                case ObjectType: yield return ObjectName; break;
                case EnumType named: yield return named.Name; break;
                case ClassType named:
                    yield return named.Name;
                    if (!named.TypeArguments.IsDefaultOrEmpty)
                        foreach (var arg in named.TypeArguments)
                            foreach (var name in Names(arg)) yield return name;
                    break;
                case StructType named:
                    yield return named.Name;
                    if (!named.TypeArguments.IsDefaultOrEmpty)
                        foreach (var arg in named.TypeArguments)
                            foreach (var name in Names(arg)) yield return name;
                    break;
                case InterfaceType named:
                    yield return named.Name;
                    if (!named.TypeArguments.IsDefaultOrEmpty)
                        foreach (var arg in named.TypeArguments)
                            foreach (var name in Names(arg)) yield return name;
                    break;
                case ArrayType array: foreach (var name in Names(array.Element)) yield return name; break;
                case FixedBufferType buffer: foreach (var name in Names(buffer.Element)) yield return name; break;
                case DelegateType del:
                    foreach (var param in del.Parameters)
                        foreach (var name in Names(param)) yield return name;
                    foreach (var name in Names(del.Return)) yield return name;
                    break;
            }
        }

        static string FormatTypeParameters(IReadOnlyList<string> parameters) =>
            parameters.Count == 0 ? "" : "<" + string.Join(", ", parameters.Select(Escaped)) + ">";

        static void CollectMemberNames(Entry entry, HashSet<string> names)
        {
            names.Add(StandIn);
            names.Add("Create");
            foreach (var nested in entry.Nested)
            {
                names.Add(nested.SimpleName);
                CollectMemberNames(nested, names);
            }
            foreach (var member in entry.Type.Members)
            {
                if (IsIdentifier(member.Name)) names.Add(member.Name);
                if (member.Kind == NlibMemberKind.Property)
                {
                    if (PropertyName(member) is { } propertyName) names.Add(propertyName);
                    foreach (var accessor in member.Accessors)
                        if (AccessorName(accessor) is { } accessorName) names.Add(accessorName);
                }
                else if (member.Kind == NlibMemberKind.Event && IsIdentifier(member.Name))
                {
                    names.Add("Add" + member.Name);
                    names.Add("Remove" + member.Name);
                }
            }
        }

        static void AssignTypeParameters(Entry entry, HashSet<string>? outerNames)
        {
            entry.ViewTypeParameters.Clear();
            var taken = outerNames is null ? new HashSet<string>(StringComparer.OrdinalIgnoreCase) : new HashSet<string>(outerNames, StringComparer.OrdinalIgnoreCase);
            if (!entry.Type.TypeParameters.IsEmpty)
            {
                var memberNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                CollectMemberNames(entry, memberNames);
                for (int i = 0; i < entry.Type.TypeParameters.Length; i++)
                {
                    var raw = entry.Type.TypeParameters[i].Name;
                    var candidate = IsIdentifier(raw) ? raw : "T" + i.ToString(CultureInfo.InvariantCulture);
                    while (taken.Contains(candidate) || memberNames.Contains(candidate)) candidate += "_";
                    taken.Add(candidate);
                    entry.ViewTypeParameters.Add(candidate);
                }
            }
            foreach (var nested in entry.Nested) AssignTypeParameters(nested, taken);
        }

        static Dictionary<string, string> TypeParameterMap(Entry entry)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            var chain = new List<Entry>();
            for (Entry? e = entry; e is not null; e = e.Outer) chain.Insert(0, e);
            foreach (var e in chain)
                for (int i = 0; i < e.Type.TypeParameters.Length && i < e.ViewTypeParameters.Count; i++)
                    map[e.Type.TypeParameters[i].Name] = Escaped(e.ViewTypeParameters[i]);
            return map;
        }

        static void AddNames(Entry entry, HashSet<string> names)
        {
            names.Add(entry.SimpleName);
            foreach (var tp in entry.ViewTypeParameters) names.Add(tp);
            // A name of Pascal's own type declares none of its members (WriteAlias).
            if (PascalTypeOf(entry.Type) is not null) return;
            foreach (var member in entry.Type.Members)
            {
                names.Add(member.Name);
                foreach (var tp in member.TypeParameters) names.Add(tp.Name);
                if (member.Kind == NlibMemberKind.Property)
                    foreach (var accessor in member.Accessors)
                        if (AccessorName(accessor) is { } name) names.Add(name);
                else if (member.Kind == NlibMemberKind.Event && IsIdentifier(member.Name))
                {
                    names.Add("Add" + member.Name);
                    names.Add("Remove" + member.Name);
                }
            }
            names.Add("Create");
            foreach (var nested in entry.Nested) AddNames(nested, names);
        }

        /// <summary>What a record, class or interface needs declared before it in its group: Hard, its base and interfaces completed; Soft, the types its members name.</summary>
        (List<Entry> Hard, List<Entry> Soft) Needs(Entry entry)
        {
            var hard = new List<Entry>();
            var soft = new List<Entry>();
            void Need(HType type, bool isHard)
            {
                if (type is DelegateType del && FindDelegate(del, entry.Space, requireAvailable: false) is { } matchedDel
                    && inGroup.Contains(matchedDel.Space))
                {
                    var delTop = matchedDel.Top;
                    if (delTop != entry.Top && delTop.IsAggregate) hard.Add(delTop);
                }
                foreach (var name in Names(type))
                {
                    if (!views.byHnir.TryGetValue(name, out var found) || views.UnusableOf(found) is not null || !inGroup.Contains(found.Space)) continue;
                    var top = found.Top;
                    if (top == entry.Top || !top.IsAggregate) continue;
                    // A class or interface of the group is declared forward before any of these: its name needs nothing more.
                    if (!isHard && found == top && top.Type.Kind is NlibTypeKind.Class or NlibTypeKind.Interface) continue;
                    (isHard ? hard : soft).Add(top);
                }
            }
            void Walk(Entry e)
            {
                if (views.UnusableOf(e) is not null) return;
                if (BaseOf(e) is { } baseType) Need(baseType, true);
                foreach (var parent in e.Type.Interfaces) Need(parent, true);
                foreach (var member in e.Type.Members)
                {
                    Need(member.Type, false);
                    foreach (var parameter in member.Parameters) Need(parameter.Type, false);
                }
                foreach (var nested in e.Nested) Walk(nested);
            }
            Walk(entry);
            return (hard, soft);
        }

        // ----- Writing -----

        /// <summary>A top-level declaration of a space's type section, in the group's order; its mark where it is not the entry's own.</summary>
        void Declare(Space space, Entry? entry, Action write, ViewMark? mark)
        {
            order.Add((space, counts[space]++));
            if (mark is not null) Mark(space, bodies[space].Length + 2, mark);
            write();
            if (entry is not null) emitted.Add(entry);
        }

        void Write(Space space, string text) => bodies[space].Append(text);

        void Mark(Space space, int position, ViewMark mark) => marks[space][position] = mark;

        /// <summary>Writes a line at an indent, its declaration's mark at its first token.</summary>
        void Line(Space space, int indent, string text, ViewMark? mark = null)
        {
            var body = bodies[space];
            body.Append(new string(' ', indent));
            if (mark is not null) Mark(space, body.Length, mark);
            body.Append(text).Append('\n');
        }

        ViewMark TypeMark(Entry entry) => new(entry.Display, entry.Type.HnirName, views.UnusableOf(entry)) { Type = entry.Type, Module = entry.Module };

        void WriteStandIn(Entry entry, NotUsable reason, int indent)
        {
            var parameters = entry.ViewTypeParameters.Count > 0 ? FormatTypeParameters(entry.ViewTypeParameters)
                : entry.Type.TypeParameters.IsEmpty ? "" : "<" + string.Join(", ", entry.Type.TypeParameters.Select((p, i) => IsIdentifier(p.Name) ? Escaped(p.Name) : "T" + i)) + ">";
            Line(entry.Space, indent, $"{Escaped(entry.SimpleName)}{parameters} = record end;", new ViewMark(entry.Display, null, reason) { Type = entry.Type, Module = entry.Module });
            emitted.Add(entry);
        }

        /// <summary>
        /// String or a primitive type as a name of Pascal's own type of its values (PascalTypeOf): Int32 = Integer, &amp;String = string,
        /// Double = Pascal.Double where the view's Double hides Pascal's. The binder makes the name that type itself, never a type
        /// of the view's, so it has no mark and none of the declaration's members: a source that names it has Pascal's type, its
        /// helpers' members among them (N.ToString is SysUtils' TIntegerHelper's).
        /// </summary>
        void WriteAlias(Entry entry, string pascalType)
        {
            Line(entry.Space, 2, $"{Escaped(entry.SimpleName)} = {Pascal(entry.Space, pascalType)};");
            emitted.Add(entry);
        }

        void WriteEnum(Entry entry, int indent)
        {
            var size = entry.Type.Underlying is PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 } ? 1
                : entry.Type.Underlying is PrimitiveType { Kind: PrimitiveKind.I16 or PrimitiveKind.U16 } ? 2 : 4;
            var values = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var member in entry.Type.Members)
                if (member.Kind == NlibMemberKind.Constant && IsIdentifier(member.Name) && seen.Add(member.Name) && IntegerOf(member.Value) is { } value)
                    values.Add($"{Escaped(member.Name)} = {value.ToString(CultureInfo.InvariantCulture)}");
            Line(entry.Space, indent, $"{{$MINENUMSIZE {size}}}");
            Line(entry.Space, indent, $"{Escaped(entry.SimpleName)} = ({string.Join(", ", values)});", TypeMark(entry));
            emitted.Add(entry);
        }

        /// <summary>The type a member's slot has in a space's view, or why Pascal cannot use it there.</summary>
        Slot Spell(HType type, Space space, IReadOnlyDictionary<string, string>? typeParams = null)
        {
            switch (type)
            {
                case PrimitiveType primitive:
                    return PascalName(primitive.Kind) is { } name ? Slot.Of(Pascal(space, name)) : Slot.Bad($"a value of {primitive}, which Pascal has no type of", false);
                case StringType:
                    return Slot.Of("string");
                case ObjectType:
                    return Named(ObjectName, [], space, typeParams);
                case EnumType named:
                    return Named(named.Name, [], space, typeParams);
                case ClassType named:
                    return Named(named.Name, named.TypeArguments, space, typeParams);
                case StructType named:
                    return Named(named.Name, named.TypeArguments, space, typeParams);
                case InterfaceType named:
                    return Named(named.Name, named.TypeArguments, space, typeParams);
                case ArrayType array:
                    var element = Spell(array.Element, space, typeParams);
                    return element.Why is null && !element.Missing ? Slot.Of($"{Pascal(space, "TArray")}<{element.Text}>") : element;
                case PointerType pointer:
                    return Slot.Of(pointer.Element switch
                    {
                        PrimitiveType primitive when PointerName(primitive.Kind) is { } pointerName => Pascal(space, pointerName),
                        PointerType => Pascal(space, "PPointer"),
                        _ => Pascal(space, "Pointer"),
                    });
                case FixedBufferType buffer:
                    var item = Spell(buffer.Element, space, typeParams);
                    return item.Why is null && !item.Missing ? Slot.Of($"array[0..{buffer.Length - 1}] of {item.Text}") : item;
                case NullableType:
                    return Slot.Bad($"a nullable value ({views.Display(type)}), which Pascal has no type of", false);
                case DelegateType del:
                    return SpellDelegate(del, space, typeParams);
                case VectorType:
                    return Slot.Bad($"a vector ({views.Display(type)}), which Pascal has no type of", false);
                case TypeParameterType parameter:
                    return typeParams is not null && typeParams.TryGetValue(parameter.Name, out var mapped) ? Slot.Of(mapped)
                        : Slot.Bad("a generic type's parameter", true);
                default:
                    return Slot.Bad($"a value of {views.Display(type)}, which Pascal has no type of", false);
            }
        }

        Slot Named(string name, ImmutableArray<HType> arguments, Space space, IReadOnlyDictionary<string, string>? typeParams)
        {
            if (!views.byHnir.TryGetValue(name, out var entry)) return Slot.Absent;
            int count = arguments.IsDefault ? 0 : arguments.Length;
            if (count > 0)
            {
                foreach (var argument in arguments)
                    if (Spell(argument, space, typeParams).Missing) return Slot.Absent;
            }
            if (views.UnusableOf(entry) is { } reason) return Slot.Bad($"'{entry.Display}', {reason.Why}", reason.Yet);
            if (!Available(entry)) return Slot.Bad($"'{entry.Display}', declared after it in its view", true);
            if (count != entry.TotalArity)
                return Slot.Bad($"'{entry.Display}', whose type arguments do not match its declaration", false);
            if (count == 0) return Slot.Of(Reference(entry, space));
            var spelled = new List<string>(count);
            foreach (var argument in arguments)
            {
                var argSlot = Spell(argument, space, typeParams);
                if (argSlot.Missing) return Slot.Absent;
                if (argSlot.Why is not null) return Slot.Bad(argSlot.Why, argSlot.Yet);
                spelled.Add(argSlot.Text);
            }
            return Slot.Of(Reference(entry, space, spelled));
        }

        /// <summary>Whether a type is declared where a member of the group's being written names it.</summary>
        bool Available(Entry entry)
        {
            if (!inGroup.Contains(entry.Space) || emitted.Contains(entry) || open.Contains(entry)) return true;
            // A class or interface of the group, declared forward.
            return entry.Outer is null && entry.Type.Kind is NlibTypeKind.Class or NlibTypeKind.Interface;
        }

        /// <summary>A type's name in a space's view: its own, its outer types' in front, or with its module and namespace in front for another namespace's.</summary>
        string Reference(Entry entry, Space space, IReadOnlyList<string>? arguments = null)
        {
            var chain = new List<Entry>();
            for (Entry? e = entry; e is not null; e = e.Outer) chain.Insert(0, e);
            // Inside an enclosing aggregate (or a nested type within it), strip the shared enclosing prefix when its type arguments match.
            if (currentAggregate is not null && entry.Space == space && arguments is not null)
            {
                for (Entry? ctx = currentAggregate; ctx is not null; ctx = ctx.Outer)
                {
                    int anchor = chain.IndexOf(ctx);
                    if (anchor < 0 || anchor >= chain.Count - 1) continue;
                    var expected = new List<string>();
                    for (int i = 0; i <= anchor; i++)
                        foreach (var tp in chain[i].ViewTypeParameters) expected.Add(Escaped(tp));
                    if (expected.Count <= arguments.Count && expected.SequenceEqual(arguments.Take(expected.Count), StringComparer.Ordinal))
                    {
                        var rel = new List<string>();
                        int argIdx = expected.Count;
                        for (int i = anchor + 1; i < chain.Count; i++)
                        {
                            var part = Escaped(chain[i].SimpleName);
                            int arity = chain[i].Type.TypeParameters.Length;
                            if (arity > 0 && argIdx + arity <= arguments.Count)
                            {
                                part += "<" + string.Join(", ", arguments.Skip(argIdx).Take(arity)) + ">";
                                argIdx += arity;
                            }
                            rel.Add(part);
                        }
                        return string.Join(".", rel);
                    }
                }
            }
            var path = new List<string>();
            int argIndex = 0;
            foreach (var e in chain)
            {
                var part = Escaped(e.SimpleName);
                int arity = e.Type.TypeParameters.Length;
                if (arity > 0 && arguments is not null && argIndex + arity <= arguments.Count)
                {
                    part += "<" + string.Join(", ", arguments.Skip(argIndex).Take(arity)) + ">";
                    argIndex += arity;
                }
                path.Add(part);
            }
            if (entry.Space == space) return string.Join(".", path);
            var unit = Escaped(entry.Module) + "." + Dotted(entry.Space.Name);
            used[space].Add(unit);
            return unit + "." + string.Join(".", path);
        }

        /// <summary>A Pascal type's name, through Pascal's System unit where a name of the view hides it.</summary>
        string Pascal(Space space, string name) => hidden[space].Contains(name) ? aliases[space] + "." + name : name;

        /// <summary>A record, class or interface (the across draft's sections 8.2 and 8.6), its nested types first.</summary>
        void WriteAggregate(Entry entry, int indent)
        {
            var space = entry.Space;
            var type = entry.Type;
            if (type.Kind == NlibTypeKind.Delegate)
            {
                WriteDelegate(entry, indent);
                return;
            }
            // A nested class or interface whose base is not declared yet: a stand-in.
            if (entry.Outer is not null && type.Kind is NlibTypeKind.Class && views.BaseEntry(entry) is { } nestedBase && !Available(nestedBase))
            {
                entry.Unusable = new NotUsable(entry.Display, $"a class whose base '{nestedBase.Display}' is declared after it in its view", true);
                WriteStandIn(entry, entry.Unusable, indent);
                return;
            }
            var typeParams = TypeParameterMap(entry);
            var previousAggregate = currentAggregate;
            currentAggregate = entry;
            open.Add(entry);
            try
            {
                string heading;
                switch (type.Kind)
                {
                    case NlibTypeKind.Struct:
                        heading = "record";
                        break;
                    case NlibTypeKind.Interface:
                        heading = "interface";
                        if (Parent(entry, space, typeParams) is { } parent) heading += "(" + parent + ")";
                        break;
                    default:
                        heading = "class";
                        bool isStatic = type.Modifiers.HasFlag(NlibModifiers.Static), isAbstract = type.Modifiers.HasFlag(NlibModifiers.Abstract);
                        bool isSealed = type.Modifiers.HasFlag(NlibModifiers.Sealed);
                        if (isSealed && isAbstract && !isStatic) Line(space, indent, "// sealed: an abstract member of it is internal, which no class of another module can override");
                        if (isSealed || isStatic) heading += " sealed";
                        else if (isAbstract) heading += " abstract";
                        var heritage = new List<string>();
                        if (BaseOf(entry) is { } baseHType)
                        {
                            var baseSlot = Spell(baseHType, space, typeParams);
                            if (baseSlot.Why is null && !baseSlot.Missing) heritage.Add(baseSlot.Text);
                        }
                        foreach (var listed in type.Interfaces)
                            if (listed is InterfaceType)
                            {
                                var ifaceSlot = Spell(listed, space, typeParams);
                                if (ifaceSlot.Why is null && !ifaceSlot.Missing && !heritage.Contains(ifaceSlot.Text))
                                    heritage.Add(ifaceSlot.Text);
                            }
                        if (heritage.Count > 0) heading += "(" + string.Join(", ", heritage) + ")";
                        break;
                }
                Line(space, indent, $"{Escaped(entry.SimpleName)}{FormatTypeParameters(entry.ViewTypeParameters)} = {heading}", TypeMark(entry));
                if (type.Kind == NlibTypeKind.Interface && type.Guid is { } guid) Line(space, indent + 2, $"['{{{guid}}}']");
                WriteMembers(entry, indent, typeParams);
                Line(space, indent, "end;");
            }
            finally
            {
                open.Remove(entry);
                currentAggregate = previousAggregate;
            }
            emitted.Add(entry);
        }

        /// <summary>An interface's parent: the first of those it lists that Pascal can use and that no other of them derives from, spelled with its type arguments.</summary>
        string? Parent(Entry entry, Space space, IReadOnlyDictionary<string, string> typeParams)
        {
            var listed = new List<(Entry Entry, string Text)>();
            foreach (var parent in entry.Type.Interfaces)
                if (parent is InterfaceType named && views.byHnir.TryGetValue(named.Name, out var found)
                    && views.UnusableOf(found) is null && Available(found))
                {
                    var slot = Spell(parent, space, typeParams);
                    if (slot.Why is null && !slot.Missing) listed.Add((found, slot.Text));
                }
            foreach (var candidate in listed)
                if (!listed.Any(other => other.Entry != candidate.Entry && Derives(other.Entry, candidate.Entry, 0))) return candidate.Text;
            return listed.Count > 0 ? listed[0].Text : null;
        }

        bool Derives(Entry derived, Entry ancestor, int depth)
        {
            if (depth > 64) return false;
            foreach (var parent in derived.Type.Interfaces)
                if (parent is InterfaceType named && views.byHnir.TryGetValue(named.Name, out var found)
                    && (found == ancestor || Derives(found, ancestor, depth + 1))) return true;
            return false;
        }

        /// <summary>The names a type's bases declare routines of, for overload (the across draft's section 8.11, item 3).</summary>
        HashSet<string> BaseRoutineNames(Entry entry)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<Entry>();
            var pending = new Queue<Entry>();
            void Enqueue(Entry e)
            {
                if (entry.Type.Kind == NlibTypeKind.Class)
                {
                    if (views.BaseEntry(e) is { } baseEntry) pending.Enqueue(baseEntry);
                }
                else if (entry.Type.Kind == NlibTypeKind.Interface)
                    foreach (var parent in e.Type.Interfaces)
                        if (parent is InterfaceType named && views.byHnir.TryGetValue(named.Name, out var found)) pending.Enqueue(found);
            }
            Enqueue(entry);
            while (pending.Count > 0)
            {
                var current = pending.Dequeue();
                if (!seen.Add(current)) continue;
                if (IsValuesRoot(current.Type)) names.UnionWith(["Free", "Destroy", .. ObjectServices]);
                foreach (var member in current.Type.Members)
                {
                    if (member.Kind == NlibMemberKind.Method) names.Add(member.Name);
                    if (member.Kind == NlibMemberKind.Property)
                        foreach (var accessor in member.Accessors)
                            if (AccessorName(accessor) is { } name) names.Add(name);
                }
                Enqueue(current);
            }
            return names;
        }

        /// <summary>The members of a record, class or interface, by visibility: nested types, constants, fields, then routines and properties.</summary>
        void WriteMembers(Entry entry, int indent, IReadOnlyDictionary<string, string> typeParams)
        {
            var space = entry.Space;
            var type = entry.Type;
            bool isInterface = type.Kind == NlibTypeKind.Interface, isRecord = type.Kind == NlibTypeKind.Struct;
            int inner = indent + 2, deeper = indent + 4;

            // Two names that differ only in case: one stand-in naming both (the across draft's section 8.2, "Names").
            var spellings = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            void Spelled(string name)
            {
                if (!IsIdentifier(name)) return;
                if (!spellings.TryGetValue(name, out var list)) spellings[name] = list = [];
                if (!list.Contains(name, StringComparer.Ordinal)) list.Add(name);
            }
            foreach (var nested in entry.Nested) Spelled(nested.SimpleName);
            foreach (var member in type.Members)
                if (member.Kind != NlibMemberKind.Constructor) Spelled(PropertyName(member) ?? member.Name);
            var twins = spellings.Where(s => s.Value.Count > 1).ToDictionary(s => s.Key, s => s.Value, StringComparer.OrdinalIgnoreCase);
            bool Twin(string name) => twins.ContainsKey(name);

            // A class with no constructor Pascal may call declares a hidden one, so that its name never reaches a base's. Beside
            // the class's own methods named Create (File.Create, SHA256.Create) it is overload, as they are then: a source sees
            // them alone, and the hidden one, of no parameters, hides the base's constructor of none, a nearer method of its
            // signature (Binder.FindMemberAmong).
            bool hidden = type.Kind == NlibTypeKind.Class && !type.Members.Any(m => m.Kind == NlibMemberKind.Constructor);
            bool besideCreate = hidden && type.Members.Any(m => m.Kind == NlibMemberKind.Method && string.Equals(m.Name, "Create", StringComparison.OrdinalIgnoreCase));
            if (hidden)
            {
                Line(space, indent, "strict private");
                Line(space, inner, "constructor Create;" + (views.BaseEntry(entry) is null ? "" : " reintroduce;") + (besideCreate ? " overload;" : ""));
            }
            if (type.Kind == NlibTypeKind.Class) Line(space, indent, "public");

            // Nested types (none in an interface, which Pascal's have not: they are not usable, UnusableOf): enums and stand-ins first,
            // then aggregates ordered so a nested type referenced by a sibling (e.g. a class before an enumerator struct) comes first.
            var nestedTypes = isInterface ? [] : entry.Nested.Where(n => !n.Dropped && !Twin(n.SimpleName)).ToList();
            if (nestedTypes.Count > 0)
            {
                Line(space, inner, "type");
                var usableNested = new List<Entry>();
                foreach (var nested in nestedTypes)
                {
                    if (views.UnusableOf(nested) is { } reason) WriteStandIn(nested, reason, deeper);
                    else if (nested.Type.Kind == NlibTypeKind.Enum || nested.IsAggregate) usableNested.Add(nested);
                }
                var nestedSet = usableNested.ToHashSet();
                var siblingNeeds = usableNested.ToDictionary(n => n, n => Referenced(n).Select(h => views.byHnir.GetValueOrDefault(h))
                    .OfType<Entry>().Where(found => found != n && nestedSet.Contains(found)).ToHashSet());
                while (usableNested.Count > 0)
                {
                    int pick = usableNested.FindIndex(n => siblingNeeds[n].All(emitted.Contains));
                    if (pick < 0) pick = 0;
                    var next = usableNested[pick];
                    usableNested.RemoveAt(pick);
                    if (next.Type.Kind == NlibTypeKind.Enum)
                    {
                        WriteEnum(next, deeper);
                        emitted.Add(next);
                    }
                    else
                        WriteAggregate(next, deeper);
                }
            }

            // Constants, which Pascal folds.
            var constants = new List<string>();
            foreach (var member in type.Members)
                if (member.Kind == NlibMemberKind.Constant && !isInterface && IsIdentifier(member.Name) && !Twin(member.Name) && ConstantText(member.Value, member.Type, space) is { } value)
                    constants.Add($"{Escaped(member.Name)} = {value};");
            if (constants.Count > 0)
            {
                Line(space, inner, "const");
                foreach (var constant in constants) Line(space, deeper, constant);
            }

            var routines = new List<Routine>();
            var properties = new List<(string Name, string Text, ViewMark Mark, bool Protected)>();
            var fields = new List<(string Text, ViewMark Mark, bool Static, bool Protected)>();
            foreach (var (first, names) in twins.Select(t => (t.Value[0], t.Value)))
            {
                var display = $"{entry.Display}.{first}";
                var reason = new NotUsable(display, $"one of two members, '{names[0]}' and '{names[1]}', whose names differ only in case, which Pascal's names do not", false);
                if (isInterface) routines.Add(new Routine { Name = first, Keyword = "procedure", Key = first.ToLowerInvariant() + "()", Mark = new ViewMark(display, null, reason) });
                else fields.Add(($"{Escaped(first)}: {StandIn};", new ViewMark(display, null, reason), true, false));
            }

            // System.Object's Free, as TObject's, which frees any C# object: HNIR's Free where it is not nil, the lowering's own
            // (ObjectFree; the across draft's section 8.6, "Destruction: Free"); and the descriptor's services, declared as TObject
            // declares them, its class reference type ObjectClass for TClass, each read as TObject's reads the descriptor
            // (ObjectService; the draft's sections 8.6 and 8.11, items 6 and 18).
            if (IsValuesRoot(type))
            {
                routines.Add(new Routine { Name = "Free", Keyword = "procedure", Key = "free()", Mark = new ViewMark($"{entry.Display}.Free()", ObjectFree, null) });
                // A virtual destructor Destroy, which stands for HNIR's destructors, so that a Pascal class derived from a C# class
                // declares its own as destructor Destroy; override; (ObjectDestroy; the draft's sections 8.6, "Destruction", and
                // 8.11, item 19). No C# class's view declares one.
                routines.Add(new Routine
                {
                    Name = "Destroy", Keyword = "destructor", Virtual = true, Key = "destroy()", Mark = new ViewMark($"{entry.Display}.Destroy()", ObjectDestroy, null),
                });
                void Service(string name, bool isClass, string parameters, string? result) => routines.Add(new Routine
                {
                    Name = name, Keyword = result is null ? "procedure" : "function", Class = isClass, Parameters = parameters, Result = result,
                    Key = name.ToLowerInvariant() + "()", Mark = new ViewMark($"{entry.Display}.{name}()", ObjectService + name, null),
                });
                Service("ClassType", false, "", ObjectClass);
                Service("ClassName", true, "", "string");
                Service("ClassParent", true, "", ObjectClass);
                Service("InstanceSize", true, "", Pascal(space, "Integer"));
                Service("InheritsFrom", true, $"(AClass: {ObjectClass})", Pascal(space, "Boolean"));
                Service("ClassInfo", true, "", Pascal(space, "Pointer"));
                Service("UnitName", true, "", "string");
                Service("GetInterface", false, $"(const IID: {Pascal(space, "TGUID")}; out Obj)", Pascal(space, "Boolean"));
                // What a class under TObject has from TObject, for a Pascal class derived from a C# class (the draft's 8.11, item 18).
                Service("Dispatch", false, "(var Message)", null);
                Service("MethodAddress", true, "(const Name: string)", Pascal(space, "Pointer"));
                Service("MethodName", true, $"(Address: {Pascal(space, "Pointer")})", "string");
                Service("FieldAddress", false, "(const Name: string)", Pascal(space, "Pointer"));
            }
            var baseNames = BaseRoutineNames(entry);
            foreach (var member in type.Members)
            {
                bool isProtected = member.Modifiers.HasFlag(NlibModifiers.Protected);
                if (isProtected && (isInterface || isRecord)) continue;
                switch (member.Kind)
                {
                    case NlibMemberKind.Field:
                        if (!IsIdentifier(member.Name) || Twin(member.Name)) break;
                        bool isStatic = member.Modifiers.HasFlag(NlibModifiers.Static);
                        var display = views.MemberDisplay(entry, member);
                        var reasons = new List<(string Why, bool Yet)>();
                        if (member.Only is { } only) reasons.Add(($"{only.What}, which only C# uses", false));
                        if (isInterface && isStatic) reasons.Add(("a static member of an interface, which Pascal's interfaces have not", false));
                        var slot = Spell(member.Type, space, typeParams);
                        if (slot.Missing) break;
                        if (slot.Why is not null) reasons.Add(($"its type is {slot.Why}", slot.Yet));
                        var notUsable = Chosen(display, reasons);
                        var hnir = member.HnirName.Length > 0 ? member.HnirName : null;
                        var mark = new ViewMark(display, hnir, notUsable) { Member = member, ReadOnly = member.Modifiers.HasFlag(NlibModifiers.ReadOnly) };
                        if (isInterface)
                            routines.Add(new Routine { Name = member.Name, Keyword = "procedure", Key = member.Name.ToLowerInvariant() + "()", Mark = mark });
                        else
                            fields.Add(($"{Escaped(member.Name)}: {(notUsable is null ? slot.Text : StandIn)};", mark, isStatic, isProtected));
                        break;
                    case NlibMemberKind.Event:
                        if (!IsIdentifier(member.Name) || Twin(member.Name)) break;
                        AddEvent(routines, entry, member, space, isProtected, typeParams);
                        break;
                    case NlibMemberKind.Constructor:
                        if (isInterface) break;
                        AddRoutine(routines, entry, member, "Create", space, isProtected, typeParams);
                        break;
                    case NlibMemberKind.Method:
                        if (!IsIdentifier(member.Name) || Twin(member.Name)) break;
                        AddRoutine(routines, entry, member, member.Name, space, isProtected, typeParams);
                        break;
                    case NlibMemberKind.Operator:
                    case NlibMemberKind.Conversion:
                        AddRoutine(routines, entry, member, member.Name, space, isProtected, typeParams);
                        break;
                    case NlibMemberKind.Property:
                        if (PropertyName(member) is not { } propertyName || Twin(propertyName)) break;
                        AddProperty(routines, properties, entry, member, propertyName, space, isProtected,
                            first: member.Modifiers.HasFlag(NlibModifiers.Default) && !properties.Any(p => p.Text.EndsWith(" default;", StringComparison.Ordinal)), typeParams);
                        break;
                }
            }

            // A second routine of one Pascal signature is left out, and a method of a constructor's name and signature; a name
            // of several routines, or that a base declares too, is overload (the across draft's section 8.2, "Methods"), as Create
            // is beside the hidden constructor.
            var kept = new List<Routine>();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var routine in routines.OrderBy(r => r.Constructor ? 0 : 1))
                if (keys.Add(routine.Key)) kept.Add(routine);
            foreach (var routine in kept)
            {
                bool several = kept.Count(r => string.Equals(r.Name, routine.Name, StringComparison.OrdinalIgnoreCase) && !r.Operator) > 1;
                bool inBase = baseNames.Contains(routine.Name);
                if (routine.Constructor && type.Kind == NlibTypeKind.Class)
                {
                    routine.Reintroduce = views.BaseEntry(entry) is not null;
                    routine.Overload = true;
                }
                else if (!routine.Operator)
                {
                    routine.Overload = several || inBase || besideCreate && string.Equals(routine.Name, "Create", StringComparison.OrdinalIgnoreCase);
                    routine.Reintroduce = inBase && !routine.Override && type.Kind == NlibTypeKind.Class;
                }
            }
            kept = [.. kept.OrderBy(r => r.Constructor ? 0 : 1)];

            WriteSection(space, inner, deeper, fields.Where(f => !f.Protected).ToList(), kept.Where(r => !r.Protected).ToList(),
                properties.Where(p => !p.Protected).ToList(), isInterface);
            var protectedFields = fields.Where(f => f.Protected).ToList();
            var protectedRoutines = kept.Where(r => r.Protected).ToList();
            var protectedProperties = properties.Where(p => p.Protected).ToList();
            if (protectedFields.Count + protectedRoutines.Count + protectedProperties.Count > 0)
            {
                Line(space, indent, "protected");
                WriteSection(space, inner, deeper, protectedFields, protectedRoutines, protectedProperties, isInterface);
            }
        }

        void WriteSection(Space space, int inner, int deeper, List<(string Text, ViewMark Mark, bool Static, bool Protected)> fields, List<Routine> routines,
            List<(string Name, string Text, ViewMark Mark, bool Protected)> properties, bool isInterface)
        {
            if (fields.Any(f => !f.Static))
            {
                Line(space, inner, "var");
                foreach (var field in fields.Where(f => !f.Static)) Line(space, deeper, field.Text, field.Mark);
            }
            if (fields.Any(f => f.Static))
            {
                Line(space, inner, "class var");
                foreach (var field in fields.Where(f => f.Static)) Line(space, deeper, field.Text, field.Mark);
            }
            foreach (var routine in routines)
            {
                var text = new StringBuilder();
                if (routine.Class) text.Append("class ");
                text.Append(routine.Keyword).Append(' ').Append(routine.Operator && routine.Keyword == "operator" ? routine.Name : Escaped(routine.Name))
                    .Append(routine.TypeParameters).Append(routine.Parameters);
                if (routine.Result is not null) text.Append(": ").Append(routine.Result);
                text.Append(';');
                if (!isInterface)
                {
                    if (routine.Reintroduce) text.Append(" reintroduce;");
                    if (routine.Overload) text.Append(" overload;");
                    if (routine.Override) text.Append(" override;");
                    else if (routine.Virtual || routine.Abstract) text.Append(" virtual;");
                    if (routine.Abstract) text.Append(" abstract;");
                    else if (routine.Final) text.Append(" final;");
                    if (routine.Static) text.Append(" static;");
                }
                else if (routine.Overload) text.Append(" overload;");
                Line(space, inner, text.ToString(), routine.Mark);
            }
            foreach (var property in properties) Line(space, inner, property.Text, property.Mark);
        }

        /// <summary>Why a member is not usable: the first reason Pascal will never use it for, else the first of those brought later (Yet).</summary>
        static NotUsable? Chosen(string display, List<(string Why, bool Yet)> reasons)
        {
            if (reasons.Count == 0) return null;
            var (why, yet) = reasons.FirstOrDefault(r => !r.Yet) is { Why: not null } never ? never : reasons[0];
            return new NotUsable(display, why, yet);
        }

        static string? AccessorName(string hnir)
        {
            if (hnir.Length == 0) return null;
            var head = hnir.IndexOf('(') is >= 0 and var open ? hnir[..open] : hnir;
            var name = head[(head.LastIndexOf('.') + 1)..];
            return IsIdentifier(name) ? name : null;
        }

        /// <summary>A property's Pascal name: its own, an indexer's its accessors' (Item); null for one Pascal cannot name.</summary>
        static string? PropertyName(NlibMember member)
        {
            if (member.Kind != NlibMemberKind.Property) return null;
            if (IsIdentifier(member.Name)) return member.Name;
            if (member.Parameters.IsEmpty) return null;
            foreach (var accessor in member.Accessors)
                if (AccessorName(accessor) is { } name && name.Length > 4 && (name.StartsWith("get_", StringComparison.Ordinal) || name.StartsWith("set_", StringComparison.Ordinal)))
                    return name[4..];
            return null;
        }

        /// <summary>The parameters of a routine's line, their Pascal signature's key, and the reasons Pascal cannot use it; null where the build has no declaration of a type.</summary>
        (string Text, string Key, List<(string Why, bool Yet)> Reasons)? ParametersOf(ImmutableArray<NlibParameter> parameters, Space space, bool defaults,
            IReadOnlyDictionary<string, string>? typeParams = null, IReadOnlyDictionary<string, int>? methodParamIndex = null, string? extra = null)
        {
            var parts = new List<string>();
            var key = new StringBuilder();
            var reasons = new List<(string, bool)>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (typeParams is not null)
                foreach (var tp in typeParams.Values) names.Add(tp.TrimStart('&'));
            for (int i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters[i];
                var slot = Spell(parameter.Type, space, typeParams);
                if (slot.Missing) return null;
                if (slot.Why is not null) reasons.Add(($"it takes {slot.Why}", slot.Yet));
                var name = IsIdentifier(parameter.Name) && names.Add(parameter.Name) ? Escaped(parameter.Name) : "A" + i.ToString(CultureInfo.InvariantCulture);
                while (!IsIdentifier(parameter.Name) && !names.Add(name)) name += "_";
                names.Add(name);
                var passing = parameter.Passing switch { NlibPassing.Ref => "var ", NlibPassing.Out => "out ", NlibPassing.In => "const [ref] ", _ => "" };
                var text = $"{passing}{name}: {slot.Text}";
                if (parameter.HasDefault && defaults && slot.Why is null)
                {
                    if (ConstantText(parameter.Default, parameter.Type, space) is { } value) text += " = " + value;
                    else reasons.Add(($"its parameter '{parameter.Name}' has a default Pascal has no constant of", false));
                }
                parts.Add(text);
                key.Append(parameter.Passing is NlibPassing.Ref or NlibPassing.Out ? "&" : "").Append(KeyOf(parameter.Type, slot, methodParamIndex)).Append(',');
            }
            if (extra is not null) parts.Add(extra);
            return (parts.Count == 0 ? "" : "(" + string.Join("; ", parts) + ")", key.ToString(), reasons);
        }

        string KeyOf(HType type, Slot slot, IReadOnlyDictionary<string, int>? methodParamIndex = null) =>
            slot.Why is not null ? StandIn : KeyOf(type, methodParamIndex);

        /// <summary>A type in a routine's key: nint as i64/i32 and nuint as u64/u32 matching target pointer size.</summary>
        string KeyOf(HType type, IReadOnlyDictionary<string, int>? methodParamIndex = null) => type switch
        {
            PrimitiveType { Kind: PrimitiveKind.NInt } => views.pointerSize == 4 ? "i32" : "i64",
            PrimitiveType { Kind: PrimitiveKind.NUInt } => views.pointerSize == 4 ? "u32" : "u64",
            TypeParameterType tp when methodParamIndex is not null && methodParamIndex.TryGetValue(tp.Name, out var idx) => "#" + idx.ToString(CultureInfo.InvariantCulture),
            ArrayType a => KeyOf(a.Element, methodParamIndex) + "[]",
            ClassType c when !c.TypeArguments.IsDefaultOrEmpty => c.Name + "[" + string.Join(",", c.TypeArguments.Select(a => KeyOf(a, methodParamIndex))) + "]",
            StructType s when !s.TypeArguments.IsDefaultOrEmpty => s.Name + "[" + string.Join(",", s.TypeArguments.Select(a => KeyOf(a, methodParamIndex))) + "]",
            InterfaceType i when !i.TypeArguments.IsDefaultOrEmpty => i.Name + "[" + string.Join(",", i.TypeArguments.Select(a => KeyOf(a, methodParamIndex))) + "]",
            _ => type.ToString(),
        };

        static readonly Dictionary<string, string> operatorRoles = new(StringComparer.Ordinal)
        {
            ["op_Addition"] = "Add", ["op_Subtraction"] = "Subtract", ["op_Multiply"] = "Multiply", ["op_Division"] = "Divide", ["op_Modulus"] = "Modulus",
            ["op_UnaryNegation"] = "Negative", ["op_UnaryPlus"] = "Positive", ["op_LogicalNot"] = "LogicalNot", ["op_OnesComplement"] = "BitwiseNot",
            ["op_Equality"] = "Equal", ["op_Inequality"] = "NotEqual", ["op_LessThan"] = "LessThan", ["op_LessThanOrEqual"] = "LessThanOrEqual",
            ["op_GreaterThan"] = "GreaterThan", ["op_GreaterThanOrEqual"] = "GreaterThanOrEqual", ["op_BitwiseAnd"] = "BitwiseAnd",
            ["op_BitwiseOr"] = "BitwiseOr", ["op_ExclusiveOr"] = "BitwiseXor", ["op_LeftShift"] = "LeftShift", ["op_RightShift"] = "RightShift",
            ["op_Increment"] = "Inc", ["op_Decrement"] = "Dec", ["op_Implicit"] = "Implicit", ["op_Explicit"] = "Explicit",
        };

        /// <summary>A method, constructor or operator as a routine of the type's view (the across draft's section 8.2).</summary>
        void AddRoutine(List<Routine> routines, Entry entry, NlibMember member, string name, Space space, bool isProtected,
            IReadOnlyDictionary<string, string> typeParams)
        {
            var type = entry.Type;
            bool isInterface = type.Kind == NlibTypeKind.Interface, isRecord = type.Kind == NlibTypeKind.Struct;
            bool isStatic = member.Modifiers.HasFlag(NlibModifiers.Static);
            var display = views.MemberDisplay(entry, member);
            var reasons = new List<(string Why, bool Yet)>();
            var routine = new Routine { Name = name, Protected = isProtected, Arity = member.TypeParameters.Length };
            IReadOnlyDictionary<string, string> routineTypeParams = typeParams;
            Dictionary<string, int>? methodParamIndex = null;
            if (!member.TypeParameters.IsEmpty)
            {
                var extended = new Dictionary<string, string>(typeParams, StringComparer.Ordinal);
                var taken = new HashSet<string>(typeParams.Values.Select(v => v.TrimStart('&')), StringComparer.OrdinalIgnoreCase);
                taken.Add(StandIn);
                CollectMemberNames(entry, taken);
                var methodNames = new List<string>(member.TypeParameters.Length);
                methodParamIndex = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < member.TypeParameters.Length; i++)
                {
                    var raw = member.TypeParameters[i].Name;
                    var candidate = IsIdentifier(raw) ? raw : "T" + i.ToString(CultureInfo.InvariantCulture);
                    while (taken.Contains(candidate)) candidate += "_";
                    taken.Add(candidate);
                    methodNames.Add(candidate);
                    extended[raw] = Escaped(candidate);
                    methodParamIndex[raw] = i;
                }
                routineTypeParams = extended;
                routine.TypeParameters = FormatTypeParameters(methodNames);
            }
            if (member.Kind == NlibMemberKind.Constructor)
            {
                if (isStatic) return;
                routine.Constructor = true;
                routine.Keyword = "constructor";
                // A struct's own parameterless constructor: a stand-in, since a Pascal record has none (Default gives its zero).
                if (isRecord && member.Parameters.IsEmpty)
                {
                    routine.Constructor = false;
                    routine.Keyword = "function";
                    routine.Class = routine.Static = true;
                    routine.Result = Escaped(entry.SimpleName);
                    reasons.Add(($"a struct's parameterless constructor, which Pascal's records have not (Default({entry.SimpleName}) gives its zero)", false));
                }
            }
            else if (member.Kind is NlibMemberKind.Operator or NlibMemberKind.Conversion)
            {
                if (!operatorRoles.TryGetValue(member.Name, out var role)) return;
                if (isRecord && !isInterface)
                {
                    routine.Operator = true;
                    routine.Keyword = "operator";
                    routine.Class = true;
                    routine.Name = role;
                }
                else
                {
                    routine.Class = routine.Static = true;
                    routine.Keyword = member.Type is VoidType ? "procedure" : "function";
                }
            }
            else
            {
                routine.Keyword = member.Type is VoidType ? "procedure" : "function";
                if (isStatic && !isInterface) routine.Class = routine.Static = true;
            }
            if (!isInterface && !isRecord && !isStatic && member.Kind == NlibMemberKind.Method)
            {
                routine.Abstract = member.Modifiers.HasFlag(NlibModifiers.Abstract);
                routine.Override = member.Modifiers.HasFlag(NlibModifiers.Override);
                routine.Virtual = member.Modifiers.HasFlag(NlibModifiers.Virtual) && !routine.Override;
                routine.Final = routine.Override && member.Modifiers.HasFlag(NlibModifiers.Sealed);
            }
            if (member.Only is { } only) reasons.Add(($"{only.What}, which only C# uses", false));
            if (isInterface && isStatic)
                reasons.Add((member.Modifiers.HasFlag(NlibModifiers.Abstract) ? "an interface's static abstract member, which Pascal's interfaces have not"
                    : "a static member of an interface, which Pascal's interfaces have not", false));
            if (!isStatic && member.Kind == NlibMemberKind.Method && helpedTypes.Contains(type.HnirName))
                reasons.Add(($"an instance member of '{entry.Display}', which Pascal's helpers name otherwise", true));
            if (ParametersOf(member.Parameters, space, defaults: true, routineTypeParams, methodParamIndex) is not { } signature) return;
            var (parameters, key, parameterReasons) = signature;
            reasons.AddRange(parameterReasons);
            if (routine.Result is null && member.Type is not VoidType && !routine.Constructor)
            {
                var result = Spell(member.Type, space, routineTypeParams);
                if (result.Missing) return;
                if (result.Why is not null) reasons.Add(($"it gives {result.Why}", result.Yet));
                routine.Result = result.Text;
            }
            routine.Mark = new ViewMark(display, member.HnirName.Length > 0 ? member.HnirName : null, Chosen(display, reasons)) { Member = member };
            // An interface has no class methods: its static member, not usable, is declared as an instance one.
            if (isInterface) routine.Class = routine.Static = false;
            // A routine Pascal cannot use: its slots of what Pascal has no type of the stand-in, and without defaults.
            if (routine.Mark.NotUsable is not null && ParametersOf(member.Parameters, space, defaults: false, routineTypeParams, methodParamIndex) is { } bare) parameters = bare.Text;
            routine.Parameters = parameters;
            // A method named and typed as a constructor is left out; a constructor's key is its parameters'; a conversion's its
            // result's too, the stand-in for any Pascal cannot use, since two such are one Pascal signature, and nint as long
            // (KeyOf), since a conversion to NativeInt and one to Int64 are one too (TypeRelations.SameOverload; TO-DO-PAS "Native
            // Pascal: NativeInt as Int64 for var Parameters, Arrays and Overloads, as dcc64's": BigInteger's to long and to nint).
            routine.Key = (routine.Constructor || routine.Name.Equals("Create", StringComparison.OrdinalIgnoreCase) && !routine.Operator ? "create" : routine.Name.ToLowerInvariant())
                + (routine.Arity > 0 ? "`" + routine.Arity.ToString(CultureInfo.InvariantCulture) : "")
                + "(" + key + ")" + (member.Kind == NlibMemberKind.Conversion ? ":" + (routine.Result == StandIn ? StandIn : KeyOf(member.Type, methodParamIndex)) : "");
            routines.Add(routine);
        }

        /// <summary>A property as a Pascal property of its accessor functions, each declared as a method of its modifiers (the across draft's section 8.2, "Properties").</summary>
        void AddProperty(List<Routine> routines, List<(string Name, string Text, ViewMark Mark, bool Protected)> properties, Entry entry, NlibMember member, string name,
            Space space, bool isProtected, bool first, IReadOnlyDictionary<string, string> typeParams)
        {
            var type = entry.Type;
            bool isInterface = type.Kind == NlibTypeKind.Interface, isRecord = type.Kind == NlibTypeKind.Struct;
            bool isStatic = member.Modifiers.HasFlag(NlibModifiers.Static);
            string getter = member.Accessors.Length > 0 ? member.Accessors[0] : "", setter = member.Accessors.Length > 1 ? member.Accessors[1] : "";
            if (getter.Length == 0 && setter.Length == 0) return;
            var display = views.MemberDisplay(entry, member);
            var reasons = new List<(string Why, bool Yet)>();
            if (member.Only is { } only) reasons.Add(($"{only.What}, which only C# uses", false));
            if (isInterface && isStatic) reasons.Add(("a static member of an interface, which Pascal's interfaces have not", false));
            if (!isStatic && helpedTypes.Contains(type.HnirName)) reasons.Add(($"an instance member of '{entry.Display}', which Pascal's helpers name otherwise", true));
            var slot = Spell(member.Type, space, typeParams);
            if (slot.Missing || ParametersOf(member.Parameters, space, defaults: false, typeParams) is not { } signature) return;
            var (indexes, key, indexReasons) = signature;
            reasons.AddRange(indexReasons);
            if (slot.Why is not null) reasons.Add(($"its type is {slot.Why}", slot.Yet));
            var notUsable = Chosen(display, reasons);
            var propertyType = notUsable is null ? slot.Text : StandIn;
            var indexNames = member.Parameters.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var tp in typeParams.Values) indexNames.Add(tp.TrimStart('&'));
            var valueName = indexNames.Contains("Value") ? "AValue" : "Value";
            while (indexNames.Contains(valueName)) valueName += "_";
            bool classSide = isStatic && !isInterface;
            void Accessor(string hnir, bool get)
            {
                var accessor = new Routine
                {
                    Name = (get ? "get_" : "set_") + name, Keyword = get ? "function" : "procedure", Protected = isProtected,
                    Class = classSide, Static = classSide, Result = get ? propertyType : null,
                    Mark = new ViewMark(display, hnir, notUsable) { Member = member },
                };
                var setterValue = $"{valueName}: {propertyType}";
                accessor.Parameters = get ? indexes : indexes.Length == 0 ? $"({setterValue})" : indexes[..^1] + "; " + setterValue + ")";
                if (!isInterface && !isRecord && !isStatic)
                {
                    accessor.Abstract = member.Modifiers.HasFlag(NlibModifiers.Abstract);
                    accessor.Override = member.Modifiers.HasFlag(NlibModifiers.Override);
                    accessor.Virtual = member.Modifiers.HasFlag(NlibModifiers.Virtual) && !accessor.Override;
                    accessor.Final = accessor.Override && member.Modifiers.HasFlag(NlibModifiers.Sealed);
                }
                accessor.Key = accessor.Name.ToLowerInvariant() + "(" + key + (get ? "" : KeyOf(member.Type, slot) + ",") + ")";
                routines.Add(accessor);
            }
            if (getter.Length > 0) Accessor(getter, true);
            if (setter.Length > 0) Accessor(setter, false);
            var text = new StringBuilder();
            if (classSide) text.Append("class ");
            text.Append("property ").Append(Escaped(name));
            if (indexes.Length > 0) text.Append('[').Append(indexes[1..^1]).Append(']');
            text.Append(": ").Append(propertyType);
            if (getter.Length > 0) text.Append(" read get_").Append(name);
            if (setter.Length > 0) text.Append(" write set_").Append(name);
            text.Append(';');
            if (first && indexes.Length > 0) text.Append(" default;");
            // A second indexer: its accessors alone, since a type has one property of a name.
            if (!properties.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
                properties.Add((name, text.ToString(), new ViewMark(display, null, notUsable), isProtected));
        }

        /// <summary>
        /// A C# event projected as multicast Add&lt;Event&gt; / Remove&lt;Event&gt; methods in Native Pascal
        /// (gui-framework-v1.md, sections 4, 15.2 Q2; Prereq P4).
        /// </summary>
        void AddEvent(List<Routine> routines, Entry entry, NlibMember member, Space space, bool isProtected, IReadOnlyDictionary<string, string> typeParams)
        {
            var type = entry.Type;
            bool isInterface = type.Kind == NlibTypeKind.Interface, isRecord = type.Kind == NlibTypeKind.Struct;
            bool isStatic = member.Modifiers.HasFlag(NlibModifiers.Static);
            string adder = member.Accessors.Length > 0 ? member.Accessors[0] : "";
            string remover = member.Accessors.Length > 1 ? member.Accessors[1] : "";
            if (adder.Length == 0 && remover.Length == 0) return;
            var display = views.MemberDisplay(entry, member);
            var reasons = new List<(string Why, bool Yet)>();
            if (member.Only is { } only) reasons.Add(($"{only.What}, which only C# uses", false));
            if (isInterface && isStatic) reasons.Add(("a static member of an interface, which Pascal's interfaces have not", false));
            var slot = Spell(member.Type, space, typeParams);
            if (slot.Missing) return;
            if (slot.Why is not null) reasons.Add(($"its type is {slot.Why}", slot.Yet));
            var notUsable = Chosen(display, reasons);
            var handlerType = notUsable is null ? slot.Text : StandIn;
            bool classSide = isStatic && !isInterface;
            void Accessor(string hnir, string prefix)
            {
                var routine = new Routine
                {
                    Name = prefix + member.Name, Keyword = "procedure", Protected = isProtected,
                    Class = classSide, Static = classSide, Parameters = $"(Value: {handlerType})",
                    Mark = new ViewMark(display, hnir, notUsable) { Member = member },
                };
                if (!isInterface && !isRecord && !isStatic)
                {
                    routine.Abstract = member.Modifiers.HasFlag(NlibModifiers.Abstract);
                    routine.Override = member.Modifiers.HasFlag(NlibModifiers.Override);
                    routine.Virtual = member.Modifiers.HasFlag(NlibModifiers.Virtual) && !routine.Override;
                    routine.Final = routine.Override && member.Modifiers.HasFlag(NlibModifiers.Sealed);
                }
                routine.Key = routine.Name.ToLowerInvariant() + "(" + KeyOf(member.Type, slot) + ",)";
                routines.Add(routine);
            }
            if (adder.Length > 0) Accessor(adder, "Add");
            if (remover.Length > 0) Accessor(remover, "Remove");
        }

        static bool DelegateMatches(NlibType delegateType, DelegateType target)
        {
            if (delegateType.Kind != NlibTypeKind.Delegate || !delegateType.TypeParameters.IsEmpty) return false;
            if (InvokeMember(delegateType) is not { } invoke) return false;
            if (!invoke.Type.Equals(target.Return) || invoke.Parameters.Length != target.Parameters.Length) return false;
            for (int i = 0; i < target.Parameters.Length; i++)
            {
                if (!invoke.Parameters[i].Type.Equals(target.Parameters[i])) return false;
                bool pByRef = invoke.Parameters[i].Passing is NlibPassing.Ref or NlibPassing.Out or NlibPassing.In;
                if (pByRef != target.IsByRef(i)) return false;
            }
            return true;
        }

        Entry? FindDelegate(DelegateType target, Space preferredSpace, bool requireAvailable = true)
        {
            Entry? fallback = null;
            foreach (var candidate in views.byHnir.Values)
            {
                if (candidate.Dropped || candidate.Type.Kind != NlibTypeKind.Delegate || views.UnusableOf(candidate) is not null) continue;
                if (requireAvailable && !Available(candidate)) continue;
                if (!DelegateMatches(candidate.Type, target)) continue;
                if (candidate.Space == preferredSpace) return candidate;
                fallback ??= candidate;
            }
            return fallback;
        }

        void WriteDelegate(Entry entry, int indent)
        {
            var space = entry.Space;
            var type = entry.Type;
            var invoke = InvokeMember(type);
            var typeParams = TypeParameterMap(entry);
            var reasons = new List<(string Why, bool Yet)>();
            if (invoke is null)
            {
                WriteStandIn(entry, new NotUsable(entry.Display, "a delegate without Invoke", false), indent);
                return;
            }
            var sig = ParametersOf(invoke.Parameters, space, defaults: false, typeParams);
            if (sig is null)
            {
                WriteStandIn(entry, new NotUsable(entry.Display, "a delegate whose parameter type is missing", false), indent);
                return;
            }
            var (parameters, _, paramReasons) = sig.Value;
            reasons.AddRange(paramReasons);
            bool isFunc = invoke.Type is not VoidType;
            var returnSlot = isFunc ? Spell(invoke.Type, space, typeParams) : Slot.Of("");
            if (isFunc && returnSlot.Missing)
            {
                WriteStandIn(entry, new NotUsable(entry.Display, "a delegate whose return type is missing", false), indent);
                return;
            }
            if (isFunc && returnSlot.Why is not null) reasons.Add(($"its return type is {returnSlot.Why}", returnSlot.Yet));
            if (Chosen(entry.Display, reasons) is { } reason)
            {
                entry.Unusable = reason;
                WriteStandIn(entry, reason, indent);
                return;
            }
            var decl = isFunc
                ? $"{Escaped(entry.SimpleName)} = function{parameters}: {returnSlot.Text} of object;"
                : $"{Escaped(entry.SimpleName)} = procedure{parameters} of object;";
            Line(space, indent, decl, TypeMark(entry));
            emitted.Add(entry);
        }

        void EnsureSynthesizedDelegates(Entry entry)
        {
            if (entry.Type.Kind == NlibTypeKind.Delegate || views.UnusableOf(entry) is not null) return;
            var typeParams = TypeParameterMap(entry);
            void Scan(HType t)
            {
                switch (t)
                {
                    case DelegateType del:
                        foreach (var p in del.Parameters) Scan(p);
                        Scan(del.Return);
                        TrySynthesizeDelegate(del, entry.Space, typeParams);
                        break;
                    case ArrayType arr: Scan(arr.Element); break;
                    case PointerType ptr: Scan(ptr.Element); break;
                }
            }
            void Walk(Entry e)
            {
                foreach (var m in e.Type.Members)
                {
                    Scan(m.Type);
                    foreach (var p in m.Parameters) Scan(p.Type);
                }
                foreach (var n in e.Nested) Walk(n);
            }
            Walk(entry);
        }

        static string DelegateKey(DelegateType del)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < del.Parameters.Length; i++)
            {
                if (del.IsByRef(i)) sb.Append('&');
                sb.Append(del.Parameters[i]).Append(',');
            }
            sb.Append("->").Append(del.Return);
            return sb.ToString();
        }

        string? TrySynthesizeDelegate(DelegateType del, Space space, IReadOnlyDictionary<string, string>? typeParams)
        {
            if (FindDelegate(del, space) is not null) return null;
            // Cannot synthesize a top-level non-generic alias if the delegate references an aggregate's own type parameter.
            if (ContainsTypeParameter(del)) return null;
            var key = DelegateKey(del);
            if (synthesizedDelegates.TryGetValue((space, key), out var existing)) return existing;
            var parts = new List<string>(del.Parameters.Length);
            for (int i = 0; i < del.Parameters.Length; i++)
            {
                var ps = Spell(del.Parameters[i], space, typeParams);
                if (ps.Missing || ps.Why is not null) return null;
                parts.Add($"{(del.IsByRef(i) ? "var " : "")}P{i}: {ps.Text}");
            }
            bool isFunc = del.Return is not VoidType;
            var rs = isFunc ? Spell(del.Return, space, typeParams) : Slot.Of("");
            if (isFunc && (rs.Missing || rs.Why is not null)) return null;
            synthesizedCounts.TryGetValue(space, out var n);
            synthesizedCounts[space] = n + 1;
            var aliasName = $"__Delegate{n}";
            synthesizedDelegates[(space, key)] = aliasName;
            var paramText = parts.Count == 0 ? "" : "(" + string.Join("; ", parts) + ")";
            var decl = isFunc
                ? $"{aliasName} = function{paramText}: {rs.Text} of object;"
                : $"{aliasName} = procedure{paramText} of object;";
            Declare(space, null, () => Line(space, 2, decl), null);
            return aliasName;
        }

        static bool ContainsTypeParameter(HType t) => t switch
        {
            TypeParameterType => true,
            ArrayType a => ContainsTypeParameter(a.Element),
            PointerType p => ContainsTypeParameter(p.Element),
            FixedBufferType f => ContainsTypeParameter(f.Element),
            NullableType n => ContainsTypeParameter(n.Value),
            ClassType c => !c.TypeArguments.IsDefaultOrEmpty && c.TypeArguments.Any(ContainsTypeParameter),
            StructType s => !s.TypeArguments.IsDefaultOrEmpty && s.TypeArguments.Any(ContainsTypeParameter),
            InterfaceType i => !i.TypeArguments.IsDefaultOrEmpty && i.TypeArguments.Any(ContainsTypeParameter),
            DelegateType d => d.Parameters.Any(ContainsTypeParameter) || ContainsTypeParameter(d.Return),
            _ => false,
        };

        Slot SpellDelegate(DelegateType del, Space space, IReadOnlyDictionary<string, string>? typeParams)
        {
            if (FindDelegate(del, space) is { } matched) return Slot.Of(Reference(matched, space));
            var key = DelegateKey(del);
            if (synthesizedDelegates.TryGetValue((space, key), out var alias)) return Slot.Of(alias);
            return Slot.Bad("a delegate", true);
        }

        /// <summary>A constant's value as a Pascal constant of its type, or null for one Pascal has no constant of.</summary>
        string? ConstantText(object? value, HType type, Space space)
        {
            switch (type)
            {
                case StringType:
                    return value switch { null => "''", string text => Quoted(text), _ => null };
                case ObjectType or ClassType or InterfaceType or ArrayType or PointerType or DelegateType:
                    return value is null ? "nil" : null;
                case PrimitiveType { Kind: PrimitiveKind.Bool }:
                    return value is bool flag ? Pascal(space, flag ? "True" : "False") : null;
                case PrimitiveType { Kind: PrimitiveKind.Char }:
                    return value is char c ? "#" + ((int)c).ToString(CultureInfo.InvariantCulture) : null;
                case PrimitiveType { Kind: PrimitiveKind.F32 }:
                    return value is float single && RealText(single) is { } singleText ? $"{Pascal(space, "Single")}({singleText})" : null;
                case PrimitiveType { Kind: PrimitiveKind.F64 }:
                    return value is double real ? RealText(real) : null;
                case PrimitiveType primitive:
                    var integer = value is ulong unsigned ? unsigned.ToString(CultureInfo.InvariantCulture) : IntegerOf(value)?.ToString(CultureInfo.InvariantCulture);
                    if (integer is null || PascalName(primitive.Kind) is not { } name) return null;
                    return primitive.Kind == PrimitiveKind.I32 ? integer : $"{Pascal(space, name)}({integer})";
                case EnumType named:
                    if (IntegerOf(value) is not { } ordinal || !views.byHnir.TryGetValue(named.Name, out var entry) || views.UnusableOf(entry) is not null || !Available(entry))
                        return null;
                    var reference = Reference(entry, space);
                    foreach (var member in entry.Type.Members)
                        if (member.Kind == NlibMemberKind.Constant && IntegerOf(member.Value) == ordinal && IsIdentifier(member.Name)) return reference + "." + Escaped(member.Name);
                    return $"{reference}({ordinal.ToString(CultureInfo.InvariantCulture)})";
                default:
                    return null;
            }
        }
    }
}
