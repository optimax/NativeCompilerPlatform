// Joining the code of .nlib files into a program's module (Documents/architecture/nlib-v1-draft.md, section 6; "Across"
// slice 1, Documents/architecture/pascal-csharp-across-draft.md, section 4, which moved it here from Native Pascal's
// JoinLibraries so that every frontend joins alike). The libraries' code is joined by name, in the order given, after the
// program's own module: a definition the program or a library before has too is kept once where it is the same (an HNIR
// listing without spans), else a conflict, which the program's frontend reports in its own words (npas: F2051, the unit
// compiled with a different version of the definition). A function a frontend makes of the whole program, a chain of tests
// over what its module knows (C#'s program functions, the core's intrinsics made from the whole program), is not compared
// but merged, by the language's rule (MergeTests by default). A library that shares its name with another (a
// Pascal unit of one name from two modules) keeps its own copy, under its prefix, of what else its code has that differs from
// what is joined already (Apart). A function a library's frontend names repeatable (NlibJoinPart.Repeatable, a Pascal generic
// instance, which each unit that uses it makes for itself) that differs from the one of its name joined already, its signature
// the same, is kept once, the one joined already, as dcc64's linker keeps one copy, and is not renamed apart (KeptOnce; TO-DO
// "Platform: A Repeatable Function a Library and Its Program Both Make, One Kept"). The libraries' data initializers and initializers run before the program's, in their order;
// their finalizers after the program's, in the reverse order, as Delphi finalizes units; an entry the program's own list has
// runs where the program puts it, and each runs once ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md,
// section 5.2). The whole-program functions are those every code names (Module.WholeProgram) and the frontend's. The root class
// is the values' root where a code names one (Module.ValuesRoot, C#'s System.Object), every other root a code names rebased onto
// it (Pascal's TObject), else the program's, else the first a library names ("Across" slice 5, the draft's section 7.2). The root
// methods of every code are joined, each once by its class and role, another function for the same a conflict; a rebased root's
// ToString and GetHashCode override the values' root's, and its Equals of its own class through an adapter that gives false for
// an object of another hierarchy (Adapter). Where two roots are joined, a class's implementations are completed from its base's
// for the interface methods it lists none of (Completed, the draft's section 7.8); an interface is found by its GUID through the
// classes' descriptors, for a class of any language, so the join writes nothing for it (Documents/architecture/
// object-model-v1-draft.md, sections 4.7 and 4.8). The module's tables are joined too (the driver draft's slice 7,
// Documents/architecture/native-compiler-platform-driver-draft.md, section 4), so that a library's code is complete without
// its frontend: the initializers that may run on first use, each once; the value methods, the interfaces arrays implement and
// those values implement, each once by what it is for (a type's method, an interface, a type's interface), a different one a
// conflict; the classes the platform throws where an operation fails, the program's for each failure, else the first
// library's. InitializationOrder orders a build's libraries for the join, by their code's InitializeAfter and their
// manifests' dependencies (the "Across" draft's section 5.2). A library's functions of another language than the program's say
// theirs (Function.Language), set before anything is compared, the languages' DWARF names are joined by ID, and the source files by
// document, a library's file of another version than the program's kept under another name, its spans with it (Documents/
// architecture/native-debug-info-v1-draft.md, sections 4.1 and 4.3).
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCompiler.Modules;

/// <summary>A library's code to join into a program (NlibJoin.Join), named as its frontend names it in a conflict.</summary>
public sealed record NlibJoinPart(string Name, Module Code)
{
    /// <summary>
    /// The functions its code runs at the program's start, before any initializer and before the program's own data
    /// initializers, in this order; default: its code's DataInitializers ("Across" slice 3).
    /// </summary>
    public ImmutableArray<string> DataInitializers { get; init; }
    /// <summary>The functions its code runs at the program's start, before the program's own, in this order; default: its code's Initializers.</summary>
    public ImmutableArray<string> Initializers { get; init; }
    /// <summary>The functions its code runs at the program's end, in this order; default: its code's Finalizers.</summary>
    public ImmutableArray<string> Finalizers { get; init; }
    /// <summary>
    /// Where the library shares its name with another: the prefix under which its code keeps its own copy (`prefix::name`) of
    /// what differs from a definition of its name joined already, and the references to it with it; null for none.
    /// </summary>
    public string? Prefix { get; init; }
    /// <summary>
    /// The definitions its library's frontend may make in more than one module (a Pascal generic instance, which each module
    /// that uses it makes for itself): a function named here that differs from the one of its name joined already, with the
    /// same signature (its listing without its body and locals), is no conflict and is not renamed apart; the one joined
    /// already is kept, the program's, else the first library's, as Delphi's linker keeps one copy (TO-DO "Platform: A
    /// Repeatable Function a Library and Its Program Both Make, One Kept"). Default: none.
    /// </summary>
    public ImmutableArray<string> Repeatable { get; init; }
}

/// <summary>A definition a library's code has that differs from the one of its name joined already: the library's name and the definition's.</summary>
public sealed record NlibJoinConflict(string Part, string Name);

/// <summary>The joined module, and the conflicts in the order met, each library's classes, structs, interfaces, functions and globals in turn.</summary>
public sealed record NlibJoinResult(Module Module, ImmutableArray<NlibJoinConflict> Conflicts);

public static class NlibJoin
{
    /// <summary>
    /// The program's module joined with the libraries' code, in their order: what the program or a library before defines too kept
    /// once where it is the same, else a conflict; the whole-program functions (those wholeProgram names, and those the program's
    /// code and each library's name, Module.WholeProgram) merged by merge (MergeTests where null) where the module joined so far
    /// has them, the program's or the earlier library's first; the libraries' data initializers and initializers before the
    /// program's, their finalizers after the program's, the last library's first, an entry of the program's own list not added
    /// from a library and each entry once ("Across" slice 3, section 5.2); the capabilities of all; the program's root class,
    /// else the first a library names; the first-use initializers, value methods, array interfaces and value interfaces of all,
    /// the program's first, each once (a different one for the same type's method or interface a conflict); for each failure,
    /// the program's class, else the first library's. The program's module itself where there are no libraries.
    /// </summary>
    public static NlibJoinResult Join(Module program, IReadOnlyList<NlibJoinPart> parts, IEnumerable<string>? wholeProgram = null,
        Func<Function, Function, Function>? merge = null, bool sharedCore = false)
    {
        if (parts.Count == 0) return new(program, []);
        var whole = new HashSet<string>(wholeProgram ?? [], StringComparer.Ordinal);
        whole.UnionWith(program.WholeProgram);
        foreach (var part in parts) whole.UnionWith(part.Code.WholeProgram);
        return new Run(program, whole, merge ?? MergeTests, sharedCore).Join(parts);
    }

    /// <summary>
    /// A build's libraries in the order their initializers run, as indices into the list given ("Across" slice 3,
    /// Documents/architecture/pascal-csharp-across-draft.md, section 5.2): depth first from the order given, each library after
    /// the libraries its code's InitializeAfter names, then those its manifest names as dependencies; a library met again while
    /// it is being placed is left where it is (units that use each other). A library whose code names those it starts after (a
    /// Pascal unit) is placed after another such library only by those names: its manifest also names the units it reaches only
    /// through units that use each other (Shapes' implementation uses Registry, whose implementation uses Extra, whose interface
    /// uses Shapes), which would otherwise start before it, where Pascal starts them after (TO-DO-PAS "Native Pascal: A Pascal
    /// Unit's .nlib Joined Into Another Frontend's Program"). A name is the library of that manifest name, ignoring
    /// case; where several have it (units of one name from two modules), the one whose declarations' hash or source hash the
    /// naming library's manifest records for that name, and none where it records neither. A dependency a C# library records as
    /// Prefix::Name (a unit of one name from two modules; the draft's section 6.12, question 8) names the library of that name
    /// whose hash it records. So Pascal units come in the order of their uses clauses, as Native Pascal's compilation orders
    /// them, and a library whose code names none (C#'s) after its dependencies, otherwise in the order given.
    /// </summary>
    public static ImmutableArray<int> InitializationOrder(IReadOnlyList<(NlibManifest Manifest, Module Code)> libraries)
    {
        var byName = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < libraries.Count; i++)
        {
            if (!byName.TryGetValue(libraries[i].Manifest.Name, out var named)) byName[libraries[i].Manifest.Name] = named = [];
            named.Add(i);
        }
        int? Hashed(List<int> candidates, string? recorded)
        {
            if (recorded is null) return null;
            foreach (var candidate in candidates)
                if (libraries[candidate].Manifest.DeclarationsHash == recorded || libraries[candidate].Manifest.Source == recorded) return candidate;
            return null;
        }
        int? Named(int naming, string name)
        {
            if (!byName.TryGetValue(name, out var candidates)) return null;
            if (candidates.Count == 1) return candidates[0];
            return Hashed(candidates, libraries[naming].Manifest.Dependencies.FirstOrDefault(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase))?.Hash);
        }
        int? Depended(int naming, NlibDependency dependency)
        {
            var separator = dependency.Name.IndexOf("::", StringComparison.Ordinal);
            if (separator < 0) return Named(naming, dependency.Name);
            return byName.TryGetValue(dependency.Name[(separator + 2)..], out var candidates) ? Hashed(candidates, dependency.Hash) : null;
        }
        var state = new int[libraries.Count];   // 0 not met, 1 being placed, 2 placed
        var order = ImmutableArray.CreateBuilder<int>(libraries.Count);
        void Place(int i)
        {
            if (state[i] != 0) return;
            state[i] = 1;
            foreach (var name in libraries[i].Code.InitializeAfter)
                if (Named(i, name) is int after) Place(after);
            foreach (var dependency in libraries[i].Manifest.Dependencies)
                if (Depended(i, dependency) is int after && (libraries[i].Code.InitializeAfter.IsEmpty || libraries[after].Code.InitializeAfter.IsEmpty)) Place(after);
            state[i] = 2;
            order.Add(i);
        }
        for (int i = 0; i < libraries.Count; i++) Place(i);
        return order.MoveToImmutable();
    }

    /// <summary>
    /// Two whole-program functions of one name merged as chains of tests (Native Pascal's): the program's tests and those of the
    /// library's that the program has not, the library's first, since a class only the library names is never an ancestor of one
    /// the program names, and may descend from one; then the longer of the two ends ($free's with [Weak] references cleared,
    /// where either has them). Tests are the body's if statements, compared by their listing; the end is the rest.
    /// </summary>
    public static Function MergeTests(Function mine, Function theirs)
    {
        string Text(Stmt s) => Listing(One("one", Verifier.PlatformContract, functions: [mine with { Body = Block.Of(s) }]));
        var known = mine.Body.Statements.Select(Text).ToHashSet(StringComparer.Ordinal);
        var added = theirs.Body.Statements.OfType<If>().Where(s => !known.Contains(Text(s))).ToList();
        var myEnd = mine.Body.Statements.Where(s => s is not If).ToList();
        var theirEnd = theirs.Body.Statements.Where(s => s is not If).ToList();
        if (added.Count == 0 && theirEnd.Count <= myEnd.Count) return mine;
        return mine with { Body = new Block([.. added, .. mine.Body.Statements.OfType<If>(), .. theirEnd.Count > myEnd.Count ? theirEnd : myEnd]) };
    }

    /// <summary>A module of one definition, which its listing compares with another's.</summary>
    static Module One(string language, ContractVersion contract, ImmutableArray<ClassDef> classes = default, ImmutableArray<StructDef> structs = default,
        ImmutableArray<InterfaceDef> interfaces = default, ImmutableArray<Function> functions = default, ImmutableArray<Global> globals = default) =>
        new("one", language, contract, [], classes.IsDefault ? [] : classes, structs.IsDefault ? [] : structs,
            interfaces.IsDefault ? [] : interfaces, functions.IsDefault ? [] : functions) { Globals = globals.IsDefault ? [] : globals };

    static string Listing(Module one) => HnirText.Write(one, new HnirTextOptions { Spans = false });

    /// <summary>One join: the definitions known by name, the program's and those added since, and what the libraries add.</summary>
    sealed class Run(Module program, HashSet<string> wholeProgram, Func<Function, Function, Function> merge, bool sharedCore)
    {
        readonly Dictionary<string, ClassDef> _classes = program.Classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
        readonly Dictionary<string, StructDef> _structs = program.Structs.ToDictionary(s => s.Name, StringComparer.Ordinal);
        readonly Dictionary<string, InterfaceDef> _interfaces = program.Interfaces.ToDictionary(i => i.Name, StringComparer.Ordinal);
        readonly Dictionary<string, Function> _functions = program.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
        readonly Dictionary<string, Global> _globals = program.Globals.ToDictionary(g => g.Name, StringComparer.Ordinal);
        readonly List<ClassDef> _addedClasses = [];
        readonly List<StructDef> _addedStructs = [];
        readonly List<InterfaceDef> _addedInterfaces = [];
        readonly List<Function> _addedFunctions = [];
        readonly List<Global> _addedGlobals = [];
        readonly ImmutableArray<NlibJoinConflict>.Builder _conflicts = ImmutableArray.CreateBuilder<NlibJoinConflict>();

        public NlibJoinResult Join(IReadOnlyList<NlibJoinPart> parts)
        {
            // The program places what it names: an entry of its own list is not added from a part, and each entry runs once.
            var dataInitializers = new Placed(program.DataInitializers);
            var initializers = new Placed(program.Initializers);
            var finalizers = new Placed(program.Finalizers);
            var finalizersByPart = new List<List<string>>();
            var wholeProgramNames = new Placed([]);
            wholeProgramNames.Add(program.WholeProgram);
            var capabilities = program.Capabilities.ToBuilder();
            var root = program.RootClass;
            var firstUse = new List<string>(program.FirstUseInitializers);
            var firstUseKnown = new HashSet<string>(firstUse, StringComparer.Ordinal);
            var failures = program.Failures.ToBuilder();
            var valueMethods = new Table<ValueMethod>(program.ValueMethods, v => $"{v.Type} {v.Method}", v => $"{v.Function}");
            var arrayInterfaces = new Table<ArrayInterface>(program.ArrayInterfaces, a => $"{a.Interface} {a.Element}", a => Text(a.Implementations));
            var valueInterfaces = new Table<ValueInterface>(program.ValueInterfaces, v => $"{v.Type} {v.Interface}", v => Text(v.Implementations));
            var rootMethods = new Table<RootMethod>(program.RootMethods, r => $"{r.Class} {r.Role}", r => r.Function);
            // The type information of the codes' types (Documents/architecture/generics-v1-draft.md, section 12.5): one entry for one
            // type kept once where equal, as only the module that declares a type writes it; two different ones a conflict.
            var typeInfos = new Table<TypeInfoEntry>(program.TypeInfos, e => e.Key, Described);
            // The roots the codes name, and the values' root, the first a code names so ("Across" slice 5, the draft's section 7.2).
            var roots = new List<string>();
            if (program.RootClass is { } programRoot) roots.Add(programRoot);
            var valuesRoot = program.ValuesRoot ? program.RootClass : null;
            // Cross-language exception models, lifetime hooks, and per-side failures ("Across" slice 8, section 10).
            var valuesException = program.ValuesRoot ? program.ExceptionModel : null;
            var otherExceptions = new List<ExceptionModel>();
            if (!program.ValuesRoot && program.ExceptionModel is { } programEx) otherExceptions.Add(programEx);
            var valuesHooks = program.ValuesRoot ? program.ExceptionHooks : null;
            var otherHooks = new List<ExceptionHooks>();
            if (!program.ValuesRoot && program.ExceptionHooks is { } programHooks) otherHooks.Add(programHooks);
            var valuesFailures = ImmutableDictionary.CreateBuilder<Failure, FailureClass>();
            var otherFailures = ImmutableDictionary.CreateBuilder<Failure, FailureClass>();
            foreach (var (failure, thrown) in program.Failures)
                (program.ValuesRoot ? valuesFailures : otherFailures).TryAdd(failure, thrown);
            // The languages and the source files of every code, each once (Documents/architecture/native-debug-info-v1-draft.md,
            // sections 4.1 and 4.3): a language by its ID, a file by its document, the program's first.
            var languages = new List<LanguageInfo>(program.Languages);
            var languageIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var language in program.Languages) languageIds.Add(language.Id);
            var files = new Dictionary<string, SourceFile>(StringComparer.Ordinal);
            foreach (var file in program.SourceFiles) files.TryAdd(file.Document, file);
            var addedFiles = new List<SourceFile>();
            // The enums the variables' debug types name, each once by its name, the program's first (the draft's part 5, section 4.2).
            var enums = new List<EnumDef>(program.Enums);
            var enumNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in program.Enums) enumNames.Add(e.Name);
            foreach (var part in parts)
            {
                var renamed = new Dictionary<string, string>(StringComparer.Ordinal);
                var repeatable = part.Repeatable.IsDefaultOrEmpty ? null : new HashSet<string>(part.Repeatable, StringComparer.Ordinal);
                // Its functions' languages and its files' documents settled before its definitions are compared or renamed apart.
                var settled = Documented(Languaged(part.Code, program.SourceLanguage), files, addedFiles);
                var code = part.Prefix is { } prefix ? Apart(settled, prefix, renamed, repeatable) : settled;
                foreach (var language in code.Languages)
                    if (languageIds.Add(language.Id)) languages.Add(language);
                foreach (var e in code.Enums)
                    if (enumNames.Add(e.Name)) enums.Add(e);
                capabilities.UnionWith(code.Capabilities);
                foreach (var c in code.Classes) Join(part, c.Name, c, _classes, _addedClasses, x => One(classes: [x]));
                foreach (var s in code.Structs) Join(part, s.Name, s, _structs, _addedStructs, x => One(structs: [x]));
                foreach (var i in code.Interfaces) Join(part, i.Name, i, _interfaces, _addedInterfaces, x => One(interfaces: [x]));
                foreach (var f in code.Functions)
                    if (wholeProgram.Contains(f.Name) && _functions.TryGetValue(f.Name, out var mine)) _functions[f.Name] = merge(mine, f);
                    else if (!KeptOnce(repeatable, f)) Join(part, f.Name, f, _functions, _addedFunctions, x => One(functions: [x]));
                foreach (var g in code.Globals) Join(part, g.Name, g, _globals, _addedGlobals, x => One(globals: [x]));
                dataInitializers.Add(Names(part.DataInitializers.IsDefault ? code.DataInitializers : part.DataInitializers, renamed));
                initializers.Add(Names(part.Initializers.IsDefault ? code.Initializers : part.Initializers, renamed));
                finalizersByPart.Add(finalizers.Add(Names(part.Finalizers.IsDefault ? code.Finalizers : part.Finalizers, renamed)));
                wholeProgramNames.Add(code.WholeProgram);
                root ??= code.RootClass;
                if (code.RootClass is { } codeRoot && !roots.Contains(codeRoot)) roots.Add(codeRoot);
                if (code.ValuesRoot) valuesRoot ??= code.RootClass;
                if (code.ExceptionModel is { } codeEx)
                {
                    if (code.ValuesRoot) valuesException ??= codeEx;
                    else otherExceptions.Add(codeEx);
                }
                if (code.ExceptionHooks is { } codeHooks)
                {
                    if (code.ValuesRoot) valuesHooks ??= codeHooks;
                    else otherHooks.Add(codeHooks);
                }
                rootMethods.Join(part, code.RootMethods, "root-method", _conflicts);
                foreach (var initializer in code.FirstUseInitializers)
                    if (firstUseKnown.Add(initializer)) firstUse.Add(initializer);
                foreach (var (failure, thrown) in code.Failures)
                {
                    failures.TryAdd(failure, thrown);
                    (code.ValuesRoot ? valuesFailures : otherFailures).TryAdd(failure, thrown);
                }
                valueMethods.Join(part, code.ValueMethods, "value-method", _conflicts);
                arrayInterfaces.Join(part, code.ArrayInterfaces, "array-interface", _conflicts);
                valueInterfaces.Join(part, code.ValueInterfaces, "value-interface", _conflicts);
                typeInfos.Join(part, code.TypeInfos, "type-info", _conflicts);
            }
            finalizersByPart.Reverse();
            if (valuesRoot is not null) root = valuesRoot;
            List<Function> rebased = valuesRoot is null ? [] : Rebase(roots, valuesRoot, rootMethods.Items);
            var joinedClasses = program.Classes.AddRange(_addedClasses).Select(c => _classes.TryGetValue(c.Name, out var joined) ? joined : c).ToImmutableArray();
            // Two hierarchies joined: a class of one derived from the other's lists only what its own methods implement.
            var classes = roots.Count > 1 ? Completed(joinedClasses) : joinedClasses;
            var module = program with
            {
                Capabilities = capabilities.ToImmutable(),
                Classes = classes,
                Structs = program.Structs.AddRange(_addedStructs),
                Interfaces = program.Interfaces.AddRange(_addedInterfaces),
                Functions = [.. program.Functions.Select(f => _functions[f.Name]), .. _addedFunctions.Select(f => _functions[f.Name]), .. rebased],
                Globals = program.Globals.AddRange(_addedGlobals),
                DataInitializers = [.. dataInitializers.Added, .. program.DataInitializers],
                Initializers = [.. initializers.Added, .. program.Initializers],
                Finalizers = [.. program.Finalizers, .. finalizersByPart.SelectMany(f => f)],
                WholeProgram = [.. wholeProgramNames.Added],
                RootClass = root,
                FirstUseInitializers = [.. firstUse],
                Failures = failures.ToImmutable(),
                ValueMethods = valueMethods.Items,
                ArrayInterfaces = arrayInterfaces.Items,
                ValueInterfaces = valueInterfaces.Items,
                ValuesRoot = valuesRoot is not null,
                RootMethods = rootMethods.Items,
                ExceptionModel = valuesException ?? otherExceptions.FirstOrDefault(),
                ExceptionHooks = valuesHooks ?? otherHooks.FirstOrDefault(),
                Languages = [.. languages],
                SourceFiles = [.. program.SourceFiles, .. addedFiles],
                Enums = [.. enums],
                TypeInfos = typeInfos.Items,
            };
            module = ExceptionUnification.Unify(module, valuesRoot, roots, valuesException, otherExceptions,
                valuesHooks, otherHooks, valuesFailures.ToImmutable(), otherFailures.ToImmutable(), sharedCore);
            return new(module, _conflicts.ToImmutable());
        }

        /// <summary>A type information entry as two of one type compare: its type, global, kind, name and type parameters.</summary>
        static string Described(TypeInfoEntry e) =>
            $"{TypeInfoEntry.ExactKey(e.Type)} {TypeForms.Of(e.Type)} {e.Global} {e.Kind} {e.Name} {string.Join(",", e.TypeParameters.Select(p => p.Name))}";

        /// <summary>
        /// A library's code with each function's language where it is not the program's (Documents/architecture/native-debug-info-v1-draft.md,
        /// section 4.1): its own, else its code's, and null where that is the program's; so a Pascal unit's functions in a C# program
        /// say native-pascal, and two definitions of one name from two languages are never the same. The code itself where none changes.
        /// </summary>
        static Module Languaged(Module code, string programLanguage)
        {
            Function[]? changed = null;
            var functions = code.Functions;
            for (var i = 0; i < functions.Length; i++)
            {
                var f = functions[i];
                var language = f.Language ?? code.SourceLanguage;
                var own = language == programLanguage ? null : language;
                if (own == f.Language) continue;
                if (changed is null)
                {
                    changed = new Function[functions.Length];
                    functions.CopyTo(changed);
                }
                changed[i] = f with { Language = own };
            }
            return changed is null ? code : code with { Functions = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsImmutableArray(changed) };
        }

        /// <summary>
        /// A library's code with its source files joined to those of the codes before it (the draft's section 4.3), the files added
        /// to files and to added: a file of a document none has, kept; of one whose entry agrees (the same checksum and lines), one entry;
        /// of one whose entry does not (a library built from another version of a file the program has too), kept under another name,
        /// `document#` and its checksum's first 8 hex digits (`document#2`, `#3`… where it has none or that name is another's), with the
        /// file's path, and its spans renamed to it (HnirRenaming.RenameDocuments). The code itself where none is renamed.
        /// </summary>
        static Module Documented(Module code, Dictionary<string, SourceFile> files, List<SourceFile> added)
        {
            Dictionary<string, string>? renames = null;
            foreach (var file in code.SourceFiles)
            {
                var name = JoinedName(file, files);
                var entry = file;
                if (name != file.Document)
                {
                    (renames ??= new(StringComparer.Ordinal))[file.Document] = name;
                    entry = file with { Document = name, Path = file.Path ?? file.Document };
                }
                if (files.TryAdd(name, entry)) added.Add(entry);
            }
            return renames is null ? code : HnirRenaming.RenameDocuments(code, renames);
        }

        /// <summary>The name a library's file is joined under: its document where no code before has it or where its entry agrees, else another (Documented).</summary>
        static string JoinedName(SourceFile file, Dictionary<string, SourceFile> files)
        {
            if (!files.TryGetValue(file.Document, out var mine) || Agree(mine, file)) return file.Document;
            if (file.Checksum.Length >= 8)
            {
                var hashed = file.Document + "#" + file.Checksum[..8];
                if (!files.TryGetValue(hashed, out var there) || Agree(there, file)) return hashed;
            }
            for (var n = 2; ; n++)
            {
                var numbered = file.Document + "#" + n;
                if (!files.TryGetValue(numbered, out var there) || Agree(there, file)) return numbered;
            }
        }

        /// <summary>Whether two entries are of one file: the same checksum and the same lines.</summary>
        static bool Agree(SourceFile a, SourceFile b)
        {
            if (a.Checksum != b.Checksum || a.LineLengths.IsDefault != b.LineLengths.IsDefault) return false;
            if (a.LineLengths.IsDefault) return true;
            if (a.LineLengths.Length != b.LineLengths.Length) return false;
            for (var i = 0; i < a.LineLengths.Length; i++)
                if (a.LineLengths[i] != b.LineLengths[i]) return false;
            return true;
        }

        /// <summary>
        /// "Across" slice 5 (Documents/architecture/pascal-csharp-across-draft.md, section 7.2): every root the codes name other
        /// than the values' root, a class without a base, rebased onto it (Native Pascal's TObject onto C#'s System.Object), and
        /// each of its root methods for one of System.Object's virtual roles made to override the values' root's of the role: the
        /// function itself where it takes the same parameters after its receiver and returns the same, else an adapter, which the
        /// returned functions are: a virtual function of the rebased root (`Root.$root.Role`) that calls it virtually where each
        /// argument its parameters take as a class of their own is null or of that class, and gives the result's default where one
        /// is not. A root method whose function overrides something already is left as it is.
        /// </summary>
        List<Function> Rebase(List<string> roots, string valuesRoot, ImmutableArray<RootMethod> rootMethods)
        {
            var adapters = new List<Function>();
            var adaptedVirtuals = new Dictionary<string, string>(StringComparer.Ordinal);
            var adapterNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in roots)
            {
                if (r == valuesRoot || !_classes.TryGetValue(r, out var definition) || definition.Base is not null) continue;
                _classes[r] = definition with { Base = valuesRoot };
                foreach (var method in rootMethods)
                {
                    if (method.Class != r || !RootRoles.IsVirtual(method.Role) || !_functions.TryGetValue(method.Function, out var own) || own.Overrides is not null) continue;
                    if (rootMethods.FirstOrDefault(m => m.Class == valuesRoot && m.Role == method.Role) is not { } values
                        || !_functions.TryGetValue(values.Function, out var overridden) || overridden.Parameters.Length != own.Parameters.Length || overridden.Return != own.Return)
                        continue;
                    if (Enumerable.Range(1, own.Parameters.Length - 1).All(i => own.Parameters[i].Type == overridden.Parameters[i].Type && own.Parameters[i].ByRef == overridden.Parameters[i].ByRef))
                    {
                        _functions[own.Name] = own with { Overrides = overridden.Name };
                        continue;
                    }
                    if (Adapter(r, own, overridden) is { } adapter)
                    {
                        adapters.Add(_functions[adapter.Name] = adapter);
                        adapterNames.Add(adapter.Name);
                        if (Enumerable.Range(1, own.Parameters.Length - 1).All(i => own.Parameters[i].Type == overridden.Parameters[i].Type
                            || overridden.Parameters[i].Type is ObjectType || overridden.Parameters[i].Type is ClassType { Name: var pn } && pn == valuesRoot))
                            adaptedVirtuals[own.Name] = overridden.Name;
                    }
                }
            }
            if (adaptedVirtuals.Count > 0) RedirectAdaptedVirtuals(adaptedVirtuals, adapterNames);
            return adapters;
        }

        /// <summary>
        /// Redirects virtual calls to a rebased root's adapted method (such as System.TObject.Equals) to the values' root's
        /// virtual slot (object.Equals(object)) outside the adapter itself, so Pascal generics (such as TDefaultEqualityComparer&lt;T&gt;)
        /// calling Equals on a tkClass value work when T is instantiated with a C# class deriving from object rather than TObject.
        /// </summary>
        void RedirectAdaptedVirtuals(Dictionary<string, string> adapted, HashSet<string> adapterNames)
        {
            var stack = new List<object>();
            foreach (var name in _functions.Keys.ToList())
            {
                if (adapterNames.Contains(name)) continue;
                var fn = _functions[name];
                if (!HasAdaptedVirtualCall(fn.Body, adapted, stack)) continue;
                _functions[name] = fn with { Body = (Block)RewriteStmt(fn.Body, adapted) };
            }

            static bool HasAdaptedVirtualCall(Block body, Dictionary<string, string> adapted, List<object> stack)
            {
                stack.Clear();
                stack.Add(body);
                while (stack.Count > 0)
                {
                    var node = stack[^1];
                    stack.RemoveAt(stack.Count - 1);
                    if (node is VirtualCall vc && adapted.ContainsKey(vc.Function)) return true;
                    Nodes.AddChildren(node, stack);
                }
                return false;
            }

            static Stmt RewriteStmt(Stmt stmt, Dictionary<string, string> adapted) => stmt switch
            {
                Block b => b with { Statements = [.. b.Statements.Select(s => RewriteStmt(s, adapted))] },
                BreakableBlock bb => bb with { Body = (Block)RewriteStmt(bb.Body, adapted) },
                ExprStmt e => e with { Expression = RewriteExpr(e.Expression, adapted) },
                Assign a => a with { Target = RewriteExpr(a.Target, adapted), Value = RewriteExpr(a.Value, adapted) },
                BindRef br => br with { Place = RewriteExpr(br.Place, adapted) },
                Return r => r.Value is null ? r : r with { Value = RewriteExpr(r.Value, adapted) },
                If i => i with { Condition = RewriteExpr(i.Condition, adapted), Then = (Block)RewriteStmt(i.Then, adapted), Else = i.Else is null ? null : (Block)RewriteStmt(i.Else, adapted) },
                While w => w with { Condition = RewriteExpr(w.Condition, adapted), Body = (Block)RewriteStmt(w.Body, adapted), Step = w.Step is null ? null : (Block)RewriteStmt(w.Step, adapted) },
                Try t => t with
                {
                    Body = (Block)RewriteStmt(t.Body, adapted),
                    Catches = [.. t.Catches.Select(c => c with { Filter = c.Filter is null ? null : RewriteExpr(c.Filter, adapted), Body = (Block)RewriteStmt(c.Body, adapted) })],
                    Finally = t.Finally is null ? null : (Block)RewriteStmt(t.Finally, adapted),
                },
                Throw th => th with { Exception = RewriteExpr(th.Exception, adapted) },
                FailFast ff => ff.Message is null ? ff : ff with { Message = RewriteExpr(ff.Message, adapted) },
                Free f => f with { Instance = RewriteExpr(f.Instance, adapted) },
                EndInstance ei => ei with { Instance = RewriteExpr(ei.Instance, adapted) },
                Release rl => rl with { Value = RewriteExpr(rl.Value, adapted) },
                StoreUncounted su => su with { Pointer = RewriteExpr(su.Pointer, adapted), Value = RewriteExpr(su.Value, adapted) },
                _ => stmt,
            };

            static Expr RewriteExpr(Expr expr, Dictionary<string, string> adapted) => expr switch
            {
                VirtualCall vc => (adapted.TryGetValue(vc.Function, out var target) ? vc with { Function = target } : vc)
                    with { Arguments = [.. vc.Arguments.Select(a => RewriteExpr(a, adapted))] },
                Call c => c with { Arguments = [.. c.Arguments.Select(a => RewriteExpr(a, adapted))] },
                ConstrainedCall cc => cc with { Arguments = [.. cc.Arguments.Select(a => RewriteExpr(a, adapted))] },
                RegionCall rc => rc with { Arguments = [.. rc.Arguments.Select(a => RewriteExpr(a, adapted))] },
                ElementTypeCall ec => ec with { Arguments = [.. ec.Arguments.Select(a => RewriteExpr(a, adapted))] },
                ClassHandleCall chc => chc with { Arguments = [.. chc.Arguments.Select(a => RewriteExpr(a, adapted))] },
                New n => n with { Arguments = [.. n.Arguments.Select(a => RewriteExpr(a, adapted))] },
                NewThrough nt => nt with { Handle = RewriteExpr(nt.Handle, adapted), Arguments = [.. nt.Arguments.Select(a => RewriteExpr(a, adapted))] },
                BeginInstance bi => bi with { Handle = RewriteExpr(bi.Handle, adapted), Memory = bi.Memory is null ? null : RewriteExpr(bi.Memory, adapted) },
                Invoke inv => inv with { Delegate = RewriteExpr(inv.Delegate, adapted), Arguments = [.. inv.Arguments.Select(a => RewriteExpr(a, adapted))] },
                GivenCall gc => gc with { Call = RewriteExpr(gc.Call, adapted), Storage = RewriteExpr(gc.Storage, adapted) },
                Retain rt => rt with { Value = RewriteExpr(rt.Value, adapted) },
                ResizeArray ra => ra with { Array = RewriteExpr(ra.Array, adapted), Length = RewriteExpr(ra.Length, adapted) },
                UniqueString us => us with { Place = RewriteExpr(us.Place, adapted), Length = us.Length is null ? null : RewriteExpr(us.Length, adapted) },
                ValueHook vh => vh with { Place = RewriteExpr(vh.Place, adapted), Source = vh.Source is null ? null : RewriteExpr(vh.Source, adapted) },
                Binary b => b with { Left = RewriteExpr(b.Left, adapted), Right = RewriteExpr(b.Right, adapted) },
                Unary u => u with { Operand = RewriteExpr(u.Operand, adapted) },
                Conditional c => c with { Condition = RewriteExpr(c.Condition, adapted), Then = RewriteExpr(c.Then, adapted), Else = RewriteExpr(c.Else, adapted) },
                Sequence s => s with { Statements = [.. s.Statements.Select(st => RewriteStmt(st, adapted))], Value = RewriteExpr(s.Value, adapted) },
                FieldRef f => f with { Instance = RewriteExpr(f.Instance, adapted) },
                ArrayElement ae => ae with { Array = RewriteExpr(ae.Array, adapted), Index = RewriteExpr(ae.Index, adapted) },
                ArrayLength al => al with { Array = RewriteExpr(al.Array, adapted) },
                ArrayIsUnique au => au with { Array = RewriteExpr(au.Array, adapted) },
                NewArray na => na with { Length = RewriteExpr(na.Length, adapted) },
                StringChar sc => sc with { String = RewriteExpr(sc.String, adapted), Index = RewriteExpr(sc.Index, adapted) },
                StringLength sl => sl with { String = RewriteExpr(sl.String, adapted) },
                StringOf so => so with { Source = RewriteExpr(so.Source, adapted), Start = RewriteExpr(so.Start, adapted), Length = RewriteExpr(so.Length, adapted) },
                NativeCompiler.Hnir.Convert cv => cv with { Value = RewriteExpr(cv.Value, adapted) },
                BitCast bc => bc with { Value = RewriteExpr(bc.Value, adapted) },
                Box bx => bx with { Value = RewriteExpr(bx.Value, adapted) },
                Unbox ub => ub with { Object = RewriteExpr(ub.Object, adapted) },
                IsInstance ii => ii with { Value = RewriteExpr(ii.Value, adapted) },
                TypeTest tt => tt with { Value = RewriteExpr(tt.Value, adapted) },
                AddressOf ao => ao with { Place = RewriteExpr(ao.Place, adapted) },
                Deref dr => dr with { Pointer = RewriteExpr(dr.Pointer, adapted) },
                Take tk => tk with { Place = RewriteExpr(tk.Place, adapted) },
                Atomic at => at with { Place = at.Place is null ? null : RewriteExpr(at.Place, adapted), Value = at.Value is null ? null : RewriteExpr(at.Value, adapted), Comparand = at.Comparand is null ? null : RewriteExpr(at.Comparand, adapted) },
                MakeDelegate md => md.Target is null ? md : md with { Target = RewriteExpr(md.Target, adapted) },
                CombineDelegates cd => cd with { Left = RewriteExpr(cd.Left, adapted), Right = RewriteExpr(cd.Right, adapted) },
                RemoveDelegate rd => rd with { Source = RewriteExpr(rd.Source, adapted), Value = RewriteExpr(rd.Value, adapted) },
                DelegatesEqual de => de with { Left = RewriteExpr(de.Left, adapted), Right = RewriteExpr(de.Right, adapted) },
                DelegateCode dc => dc with { Delegate = RewriteExpr(dc.Delegate, adapted) },
                DelegateTarget dt => dt with { Delegate = RewriteExpr(dt.Delegate, adapted) },
                DelegateOf dof => dof with { Code = RewriteExpr(dof.Code, adapted), Target = RewriteExpr(dof.Target, adapted) },
                ClassOf co => co with { Instance = RewriteExpr(co.Instance, adapted) },
                CopyOf cp => cp with { Object = RewriteExpr(cp.Object, adapted) },
                TypeNameOf tn => tn with { Instance = RewriteExpr(tn.Instance, adapted) },
                IdentityHash ih => ih with { Instance = RewriteExpr(ih.Instance, adapted) },
                MakeNullable mn => mn with { Value = RewriteExpr(mn.Value, adapted) },
                HasValue hv => hv with { Nullable = RewriteExpr(hv.Nullable, adapted) },
                ValueOf vo => vo with { Nullable = RewriteExpr(vo.Nullable, adapted) },
                MakeVector mv => mv with { Elements = [.. mv.Elements.Select(e => RewriteExpr(e, adapted))] },
                VectorElement ve => ve with { Vector = RewriteExpr(ve.Vector, adapted), Index = RewriteExpr(ve.Index, adapted) },
                SquareRoot sr => sr with { Value = RewriteExpr(sr.Value, adapted) },
                FusedMultiplyAdd fma => fma with { X = RewriteExpr(fma.X, adapted), Y = RewriteExpr(fma.Y, adapted), Z = RewriteExpr(fma.Z, adapted) },
                MultiplyHigh mh => mh with { Left = RewriteExpr(mh.Left, adapted), Right = RewriteExpr(mh.Right, adapted) },
                LeadingZeroCount lzc => lzc with { Value = RewriteExpr(lzc.Value, adapted) },
                StackAlloc sa => sa with { Count = RewriteExpr(sa.Count, adapted) },
                ThrowExpression te => te with { Exception = RewriteExpr(te.Exception, adapted) },
                _ => expr,
            };
        }

        /// <summary>
        /// The adapter of a rebased root's function to the values' root's that it cannot override itself (Rebase), or null where a
        /// parameter differs otherwise than by a class of its own where the values' root's takes an object or the values' root.
        /// </summary>
        static Function? Adapter(string root, Function own, Function overridden)
        {
            var arguments = new List<Expr> { new ParamRef(own.Parameters[0].Name) };
            Expr? accepted = null;
            for (int i = 1; i < own.Parameters.Length; i++)
            {
                var (mine, theirs) = (own.Parameters[i], overridden.Parameters[i]);
                Expr given = new ParamRef(theirs.Name);
                if (mine.Type == theirs.Type && mine.ByRef == theirs.ByRef)
                {
                    arguments.Add(given);
                    continue;
                }
                if (mine.ByRef || theirs.ByRef || mine.Type is not ClassType { TypeArguments.IsEmpty: true } wanted || theirs.Type is not (ObjectType or ClassType)) return null;
                Expr test = new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Eq, given, new Const(null, HType.Null)), new IsInstance(given, wanted.Name));
                accepted = accepted is null ? test : new Binary(BinaryOp.LogicalAnd, accepted, test);
                arguments.Add(new NativeCompiler.Hnir.Convert(given, wanted));
            }
            if (accepted is null) return null;
            Stmt call = own.Return is VoidType
                ? new ExprStmt(new VirtualCall(own.Name, [.. arguments]))
                : new Return(new VirtualCall(own.Name, [.. arguments]));
            Stmt otherwise = own.Return is VoidType ? new Return(null) : new Return(new Default(own.Return));
            return new Function($"{root}.$root.{own.Name}", FunctionKind.Virtual, root, [own.Parameters[0], .. overridden.Parameters.Skip(1)], own.Return, [],
                Block.Of(new If(accepted, Block.Of(call), Block.Of(otherwise)))) { Overrides = overridden.Name, Language = own.Language };
        }

        /// <summary>
        /// The classes with the implementations each lacks of a method of an interface it or a base implements completed from its
        /// nearest base's ("Across" slice 5, the draft's section 7.8): a C# class derived from a Pascal one lists only what its own
        /// methods implement, its base's code having the rest (Native Pascal's $intf thunks among them), which no declaration
        /// names. Interfaces with type parameters are left to their frontend's lists.
        /// </summary>
        ImmutableArray<ClassDef> Completed(ImmutableArray<ClassDef> classes)
        {
            var current = new Dictionary<string, ClassDef>(StringComparer.Ordinal);
            foreach (var c in classes) current[c.Name] = _classes.TryGetValue(c.Name, out var joined) ? joined : c;
            var required = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            List<string> Required(string name)
            {
                if (required.TryGetValue(name, out var known)) return known;
                required[name] = known = [];
                if (!current.TryGetValue(name, out var c)) return known;
                if (c.Base is { } b) known.AddRange(Required(b));
                var pending = new List<string>(c.Interfaces);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                while (pending.Count > 0)
                {
                    var i = pending[^1];
                    pending.RemoveAt(pending.Count - 1);
                    if (!seen.Add(i) || !_interfaces.TryGetValue(i, out var definition) || !definition.TypeParameters.IsEmpty) continue;
                    foreach (var m in definition.Methods) if (!known.Contains(m)) known.Add(m);
                    foreach (var baseInterface in definition.Bases) if (baseInterface.TypeArguments.IsEmpty) pending.Add(baseInterface.Name);
                }
                return known;
            }
            var result = ImmutableArray.CreateBuilder<ClassDef>(classes.Length);
            foreach (var original in classes)
            {
                var c = current[original.Name];
                if (c.Base is null || !c.TypeParameters.IsEmpty)
                {
                    result.Add(c);
                    continue;
                }
                List<Implementation>? added = null;
                foreach (var m in Required(c.Name))
                {
                    if (c.Implementations.Any(i => i.InterfaceMethod == m && i.InterfaceTypeArguments.IsEmpty)) continue;
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    for (string? b = c.Base; b is not null && seen.Add(b) && current.TryGetValue(b, out var baseClass); b = baseClass.Base)
                        if (baseClass.Implementations.FirstOrDefault(i => i.InterfaceMethod == m && i.InterfaceTypeArguments.IsEmpty) is { } inherited)
                        {
                            (added ??= []).Add(inherited);
                            break;
                        }
                }
                result.Add(added is null ? c : c with { Implementations = c.Implementations.AddRange(added) });
            }
            return result.MoveToImmutable();
        }

        /// <summary>
        /// A list of the joined module's (its data initializers, initializers, finalizers or whole-program functions): the entries
        /// the parts add, in their order, each once, none the program's own list has (known, not added).
        /// </summary>
        sealed class Placed(ImmutableArray<string> known)
        {
            readonly HashSet<string> _known = new(known.IsDefault ? [] : known, StringComparer.Ordinal);
            public readonly List<string> Added = [];

            /// <summary>The names not known yet, added and returned, in their order.</summary>
            public List<string> Add(ImmutableArray<string> names)
            {
                var added = new List<string>();
                if (names.IsDefault) return added;
                foreach (var name in names)
                    if (_known.Add(name))
                    {
                        Added.Add(name);
                        added.Add(name);
                    }
                return added;
            }
        }

        /// <summary>Implementations as the listing writes them, which two tables' entries compare by.</summary>
        static string Text(ImmutableArray<Implementation> implementations) =>
            string.Join("; ", implementations.Select(i => $"{i.InterfaceMethod}<{string.Join(", ", i.InterfaceTypeArguments)}>{(i.Via is null ? "" : " via " + i.Via)} {i.Function}"));

        /// <summary>
        /// A table of the module's joined (value methods, array interfaces, value interfaces): each entry once by what it is for,
        /// the program's first; an entry of a library for the same as one before, but different, a conflict named by its kind and key.
        /// </summary>
        sealed class Table<T>(ImmutableArray<T> program, Func<T, string> key, Func<T, string> content)
        {
            readonly List<T> _items = [.. program];
            readonly Dictionary<string, string> _known = Known(program, key, content);

            public ImmutableArray<T> Items => [.. _items];

            static Dictionary<string, string> Known(ImmutableArray<T> program, Func<T, string> key, Func<T, string> content)
            {
                var known = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var entry in program) known.TryAdd(key(entry), content(entry));
                return known;
            }

            public void Join(NlibJoinPart part, ImmutableArray<T> entries, string kind, ImmutableArray<NlibJoinConflict>.Builder conflicts)
            {
                foreach (var entry in entries)
                {
                    var k = key(entry);
                    if (!_known.TryGetValue(k, out var mine))
                    {
                        _known[k] = content(entry);
                        _items.Add(entry);
                    }
                    else if (mine != content(entry)) conflicts.Add(new NlibJoinConflict(part.Name, kind + " " + k));
                }
            }
        }

        /// <summary>Names as a library's code was renamed (Apart).</summary>
        static ImmutableArray<string> Names(ImmutableArray<string> names, Dictionary<string, string> renamed) =>
            renamed.Count == 0 ? names : [.. names.Select(n => renamed.TryGetValue(n, out var r) ? r : n)];

        /// <summary>A definition of a library's: added where its name is new, kept once where the same, else a conflict.</summary>
        void Join<T>(NlibJoinPart part, string name, T definition, Dictionary<string, T> known, List<T> added, Func<T, Module> alone) where T : class
        {
            if (!known.TryGetValue(name, out var mine))
            {
                known[name] = definition;
                added.Add(definition);
                return;
            }
            if (ReferenceEquals(mine, definition) || Listing(alone(mine)) == Listing(alone(definition))) return;
            _conflicts.Add(new NlibJoinConflict(part.Name, name));
        }

        /// <summary>
        /// Whether a library's function is one its part names repeatable (NlibJoinPart.Repeatable) and a function of its name is
        /// joined already with the same signature: then the one joined already is kept, and the library's is neither joined nor
        /// renamed apart, whatever its body.
        /// </summary>
        bool KeptOnce(HashSet<string>? repeatable, Function f) =>
            repeatable is not null && repeatable.Contains(f.Name) && _functions.TryGetValue(f.Name, out var mine)
            && (ReferenceEquals(mine, f) || Listing(One(functions: [Signature(mine)])) == Listing(One(functions: [Signature(f)])));

        /// <summary>A function as its signature: its listing without its body and its locals.</summary>
        static Function Signature(Function f) => f with { Locals = [], Body = new Block([]) };

        /// <summary>
        /// A shared name's code with what differs from a definition of its name joined already renamed under its prefix, and the
        /// references to it with it, until nothing does; its own definitions (renamed already, `prefix::`) are compared as before,
        /// as is a whole-program function and a name a constant has too (HnirRenaming.Constants), and a repeatable function kept
        /// once (KeptOnce) is not renamed. The names renamed are added to renamed.
        /// </summary>
        Module Apart(Module code, string prefix, Dictionary<string, string> renamed, HashSet<string>? repeatable)
        {
            var constants = HnirRenaming.Constants(code);
            while (true)
            {
                var map = new Dictionary<string, string>(StringComparer.Ordinal);
                void Differing<T>(IEnumerable<T> definitions, Func<T, string> name, Dictionary<string, T> known, Func<T, Module> alone) where T : class
                {
                    foreach (var definition in definitions)
                    {
                        var n = name(definition);
                        if (n.StartsWith(prefix + "::", StringComparison.Ordinal) || wholeProgram.Contains(n) || constants.Contains(n) || !known.TryGetValue(n, out var mine)) continue;
                        if (!ReferenceEquals(mine, definition) && Listing(alone(mine)) != Listing(alone(definition))) map[n] = prefix + "::" + n;
                    }
                }
                Differing(code.Classes, c => c.Name, _classes, x => One(classes: [x]));
                Differing(code.Structs, s => s.Name, _structs, x => One(structs: [x]));
                Differing(code.Interfaces, i => i.Name, _interfaces, x => One(interfaces: [x]));
                Differing(code.Functions.Where(f => !KeptOnce(repeatable, f)), f => f.Name, _functions, x => One(functions: [x]));
                Differing(code.Globals, g => g.Name, _globals, x => One(globals: [x]));
                if (map.Count == 0) return code;
                foreach (var (from, to) in map) renamed[from] = to;
                code = HnirRenaming.Rename(code, map);
            }
        }

        Module One(ImmutableArray<ClassDef> classes = default, ImmutableArray<StructDef> structs = default, ImmutableArray<InterfaceDef> interfaces = default,
            ImmutableArray<Function> functions = default, ImmutableArray<Global> globals = default) =>
            NlibJoin.One(program.SourceLanguage, program.Contract, classes, structs, interfaces, functions, globals);
    }
}
