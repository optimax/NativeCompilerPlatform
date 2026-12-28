// Class constructors and class destructors (TO-DO-PAS "Native Pascal: Class Constructors and Class Destructors"), as dcc64
// 37.0 runs them: a class's or a record's class constructor while the unit that declares it is initialized, before its
// initialization section, the unit's types without a class constructor first, then those with one, each in the order they
// are declared, then the generic types' instances in the order compiling the unit makes them: those its source names, where
// first named, then those their bodies name (PlaceInstances; TO-DO-PAS "Native Pascal: Generic Types' Instances Started in
// dcc64's Order"); the class destructors while the unit is finalized, after its finalization section, in the reverse order;
// a generic type's instance with the first unit, in the order of initialization, whose source or whose code's lowering names
// it. A type's class variables go with them, as dcc64's do (TO-DO-PAS
// "Native Pascal: A Managed Record's Class Variable Finalized, as dcc64"): those of managed records begun before its class
// constructor, and they and those of strings, interfaces and the like ended after its class destructor, from the last
// (ClassStep); Halt in a class constructor ends only the types begun.
// Like dcc64's, whose linker keeps only the types the program uses, only a type the program uses: the lowered code calls one
// of its methods, reads or writes one of its class variables, takes its class reference (creates an object of it, is, as,
// the class as a value), or declares a global variable or a typed constant of the type itself, or a local variable or a
// function's result of a record type; a class's ancestors with it. A parameter's type, a pointer's, an array's element's, a
// typecast's and SizeOf are no use, as they are none to dcc64; a class's field of the type is one to dcc64 (its RTTI names
// the type) and none to npas. A unit given as a .nlib runs its own types' class constructors and destructors, all of them,
// in its classes' initializer and finalizer (LowerUnit, UnitParts); its generic types' instances are the program's.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The types used that have a class constructor or destructor, in the order they were first used (UseType).</summary>
    readonly List<TypeSymbol> usedTypes = [];
    /// <summary>Each used type's unit, its index in the order of initialization, whose initialization runs its class constructor.</summary>
    readonly Dictionary<TypeSymbol, int> usedTypeUnits = new(ReferenceEqualityComparer.Instance);
    /// <summary>Whether a type has a class constructor or a class destructor, as known.</summary>
    readonly Dictionary<TypeSymbol, bool> classSpecials = new(ReferenceEqualityComparer.Instance);
    /// <summary>Whether a type has a class step (HasClassStep), as known.</summary>
    readonly Dictionary<TypeSymbol, bool> classSteps = new(ReferenceEqualityComparer.Instance);
    /// <summary>The types whose class variables their class steps end (EndedClassVars), in the order found, and how many LowerClassVars has lowered.</summary>
    readonly List<TypeSymbol> classVarTypes = [];
    int classVarsLowered;
    /// <summary>Each such type's class variables' code (LowerClassVars), and its class step once made (ClassStep).</summary>
    readonly Dictionary<TypeSymbol, ClassVarsCode> classVarsCode = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<TypeSymbol, (List<Stmt> Begin, List<Stmt> End)> classStepsMade = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// A type's class variables' code: the name its functions are named after (ClassVarsName), the function that begins those
    /// of managed records (null where it has none), and each such one's end, lowered in the context whose locals its class
    /// variables' finalizer takes.
    /// </summary>
    sealed record ClassVarsCode(string Name, string? Initializer, FunctionContext FinalContext, Dictionary<FieldSymbol, ImmutableArray<Stmt>> Finalize);
    /// <summary>The index of each unit in the order of initialization.</summary>
    Dictionary<UnitSymbol, int>? unitIndexes;
    /// <summary>How many of usedTypes have their class constructors' and destructors' functions asked for (RequestClassSpecials).</summary>
    int requestedTypes;
    /// <summary>The unit whose initialization or finalization section is lowered (LowerUnitSection), the program while LowerMain lowers its block; null after.</summary>
    UnitSymbol? sectionUnit;
    /// <summary>Where the program's part of $main starts, its class constructors' and its globals' Initialize (LowerMain).</summary>
    int mainStart;
    /// <summary>The number of $main's statements LowerMain made, which PlaceUnitParts inserts the program's part among.</summary>
    int mainLength;
    /// <summary>The program's initializers and finalizers, in the order the platform runs them (PlaceUnitParts).</summary>
    readonly List<string> unitInitializers = [];
    readonly List<string> unitFinalizers = [];
    /// <summary>How deep ClassOf is: the methods it names for the class's virtual table and interfaces are no use of the class.</summary>
    int definingClasses;

    static bool IsClassSpecial(RoutineSymbol routine) =>
        routine is { IsClassMethod: true, RoutineKind: RoutineKind.Constructor or RoutineKind.Destructor };

    /// <summary>A type's class constructor (constructor true) or class destructor; none for a type without one.</summary>
    static IEnumerable<RoutineSymbol> ClassSpecialsOf(TypeSymbol type, bool constructor) =>
        (type.Members?.Symbols ?? []).OfType<RoutineSymbol>()
            .Where(routine => IsClassSpecial(routine) && routine.RoutineKind == (constructor ? RoutineKind.Constructor : RoutineKind.Destructor));

    /// <summary>Whether a class or a record, not a generic definition, has a class constructor or a class destructor.</summary>
    bool HasClassSpecials(TypeSymbol root)
    {
        if (classSpecials.TryGetValue(root, out var has)) return has;
        has = root.TypeKind is TypeKind.Class or TypeKind.Record && !(root.GenericDefinition is null && Binder.ParametersOf(root).Count > 0)
            && (root.Members?.Symbols ?? []).Any(symbol => symbol is RoutineSymbol routine && IsClassSpecial(routine));
        return classSpecials[root] = has;
    }

    /// <summary>
    /// A class's or a record's own class variables that its class step ends, in their order: of a managed record (or a record or
    /// a static array holding one), which it begins too, and of a string, a dynamic array, an interface, a variant or a value
    /// holding one, which it releases; not a [Weak] or [Unsafe] one, which is not counted.
    /// </summary>
    List<FieldSymbol> EndedClassVars(TypeSymbol root) =>
        [.. (root.Members?.Symbols ?? []).OfType<FieldSymbol>()
            .Where(field => field.IsClassVar && field.Type is { } type && NeedsFinalization(type) && !IsUncounted(field, out _))];

    /// <summary>
    /// Whether a class or a record, not a generic definition, has a class step (ClassStep): a class constructor or a class
    /// destructor, or class variables that it ends (EndedClassVars).
    /// </summary>
    bool HasClassStep(TypeSymbol root)
    {
        if (classSteps.TryGetValue(root, out var has)) return has;
        classSteps[root] = false;
        has = HasClassSpecials(root) || (root.TypeKind is TypeKind.Class or TypeKind.Record
            && !(root.GenericDefinition is null && Binder.ParametersOf(root).Count > 0) && EndedClassVars(root).Count > 0);
        return classSteps[root] = has;
    }

    int UnitIndex(UnitSymbol? unit)
    {
        if (unitIndexes is null)
        {
            unitIndexes = new(ReferenceEqualityComparer.Instance);
            for (int i = 0; i < compilation.InitializationOrder.Count; i++) unitIndexes[compilation.InitializationOrder[i]] = i;
        }
        return unit is not null && unitIndexes.TryGetValue(unit, out var index) ? index : compilation.InitializationOrder.Count - 1;
    }

    /// <summary>
    /// The unit whose code is lowered, by its index in the order of initialization: a routine's, a section's in LowerMain; a
    /// generic type's instance's routine is lowered for the code that named the instance, so the instance's unit where it is
    /// used, else none (int.MaxValue).
    /// </summary>
    int LoweringUnit()
    {
        var routine = current?.Routine;
        for (Symbol? symbol = routine; symbol is not null; symbol = symbol.Container)
            if (symbol is TypeSymbol { GenericDefinition: not null } instance)
                return usedTypeUnits.TryGetValue(TypeRelations.Root(instance), out var unit) ? unit : int.MaxValue;
        return UnitIndex(routine?.Unit ?? sectionUnit ?? compilation.MainUnit);
    }

    /// <summary>
    /// A use of a type, a class or a record, which runs its class step and its ancestors' (the file's comment: its class
    /// constructor, its class variables begun); by, where the use is a global's, the global's unit. Nothing in a unit lowered
    /// for its .nlib, which runs its own types', nor for a type of a unit given as a .nlib, which runs it.
    /// </summary>
    void UseType(TypeSymbol? type, UnitSymbol? by = null)
    {
        if (unitMode || type is null || quietUses > 0) return;
        var root = TypeRelations.Root(type);
        if (Open(root)) return;
        while (root.TypeKind is TypeKind.Class or TypeKind.Record)
        {
            if (root.GenericDefinition is not null) MadeInBody(root);
            if (HasClassStep(root) && !(FromLibrary(root) && root.GenericDefinition is null))
            {
                int unit = root.GenericDefinition is null ? UnitIndex(root.Unit) : by is not null ? UnitIndex(by) : LoweringUnit();
                if (usedTypeUnits.TryGetValue(root, out var known)) usedTypeUnits[root] = Math.Min(known, unit);
                else
                {
                    usedTypeUnits[root] = Math.Min(unit, compilation.InitializationOrder.Count - 1);
                    usedTypes.Add(root);
                    if (EndedClassVars(root).Count > 0) classVarTypes.Add(root);
                }
            }
            if (root.TypeKind != TypeKind.Class || root.BaseType is not { } ancestor) break;
            root = TypeRelations.Root(ancestor);
        }
    }

    /// <summary>A use of a record type (a local variable's, a function's result's): UseType's; none of another type.</summary>
    void UseRecordType(TypeSymbol? type)
    {
        if (type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Record) UseType(type);
    }

    bool ClassSpecialsPending => requestedTypes < usedTypes.Count;

    /// <summary>The class constructors and destructors of the types used since, lowered with the program.</summary>
    void RequestClassSpecials()
    {
        while (requestedTypes < usedTypes.Count)
        {
            var type = usedTypes[requestedTypes++];
            foreach (var special in ClassSpecialsOf(type, constructor: true).Concat(ClassSpecialsOf(type, constructor: false))) FunctionOf(special);
        }
    }

    /// <summary>
    /// A unit's used types in the order their class steps run: those it declares (InStepOrder), then its generic types' instances
    /// in the order dcc64 37.0 makes them compiling the unit (PlaceInstances, startRanks).
    /// </summary>
    List<TypeSymbol> UsedTypesOf(int unit) =>
        [.. InStepOrder(usedTypes.Where(type => usedTypeUnits[type] == unit && type.GenericDefinition is null)),
            .. usedTypes.Where(type => usedTypeUnits[type] == unit && type.GenericDefinition is not null)
                .OrderBy(type => startRanks.TryGetValue((type, unit), out var rank) ? rank : int.MaxValue)];

    /// <summary>The instance whose body LowerRoutine lowers (BodyInstance), whose body makes the instances it names (MadeInBody); null in other code.</summary>
    Symbol? loweredInstance;
    /// <summary>Each instance's body's instances, generic types' and routines', in the order its lowering first named them (MadeInBody).</summary>
    readonly Dictionary<Symbol, List<Symbol>> madeInBodies = new(ReferenceEqualityComparer.Instance);
    /// <summary>Each used generic type's instance's place among its unit's, by the unit's index (PlaceInstances).</summary>
    readonly Dictionary<(TypeSymbol Type, int Unit), int> startRanks = [];

    /// <summary>
    /// The instance whose body a routine is, or is nested in: a generic routine's instance, or the generic type's instance it is
    /// a method of; null for any other routine.
    /// </summary>
    static Symbol? BodyInstance(RoutineSymbol routine)
    {
        for (Symbol? symbol = routine; symbol is not null; symbol = symbol.Container)
        {
            if (symbol is RoutineSymbol { TypeArguments.Count: > 0 } instance) return instance;
            if (symbol is TypeSymbol { GenericDefinition: not null } type) return TypeRelations.Root(type);
        }
        return null;
    }

    /// <summary>An instance, a generic type's or a generic routine's, named by the instance's body being lowered (loweredInstance).</summary>
    void MadeInBody(Symbol instance) => RecordMadeInBody(loweredInstance, instance);

    /// <summary>Records an instance made inside another instance's body (for PlaceInstances' BFS start order).</summary>
    void RecordMadeInBody(Symbol? owner, Symbol instance)
    {
        if (owner is null || owner == instance) return;
        if (!madeInBodies.TryGetValue(owner, out var made)) madeInBodies[owner] = made = [];
        if (!made.Contains(instance)) made.Add(instance);
    }

    /// <summary>
    /// The used generic types' instances placed as dcc64 37.0 starts them (TO-DO-PAS "Native Pascal: Generic Types' Instances
    /// Started in dcc64's Order"), which makes an instance's code in each unit that names it, the first in the order of
    /// initialization running its class constructor, and compiling a unit makes its instances in this order: those its source
    /// names, where first named (in a type's declaration, a routine's, uncalled ones too, or its block), with those made
    /// with each (a field's, an ancestor's, a nested type's, a generic routine's parameter's: PascalCompilation.InstancesMadeWith);
    /// then those the bodies of those instances name (a generic routine's, a generic type's methods'), each body's in the
    /// order its instance was made, in the order the body names them; then those the bodies of these name, and so on. Each
    /// used instance goes to the first unit, in the order of initialization, that makes it so, if its code's lowering did not
    /// place it earlier (UseType), at its place there (startRanks).
    /// </summary>
    void PlaceInstances()
    {
        if (!usedTypes.Exists(type => type.GenericDefinition is not null)) return;
        // The instances each unit's source names, where first named: by the source's unit, the first offset of each.
        var units = new Dictionary<NativePascal.Aster.Text.SourceText, int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < compilation.InitializationOrder.Count; i++)
        {
            var ordered = compilation.InitializationOrder[i];
            if (ordered.Parts.Count > 0)
            {
                foreach (var part in ordered.Parts)
                    if (part.Syntax.Source is { } partSource) units[partSource] = i;
            }
            else if (ordered.Syntax?.Source is { } source) units[source] = i;
        }
        if (compilation.MainUnit is { } mainUnit)
        {
            int mainIdx = UnitIndex(mainUnit);
            if (mainUnit.Parts.Count > 0)
            {
                foreach (var part in mainUnit.Parts)
                    if (part.Syntax.Source is { } partSource) units[partSource] = mainIdx;
            }
            else if (mainUnit.Syntax?.Source is { } main) units[main] = mainIdx;
        }
        var named = new Dictionary<int, Dictionary<Symbol, int>>();
        foreach (var reference in compilation.References)
        {
            Symbol instance = reference.Value is TypeSymbol type ? TypeRelations.Root(type) : reference.Value;
            if (instance is not (TypeSymbol { GenericDefinition: not null } or RoutineSymbol { TypeArguments.Count: > 0 })) continue;
            if (reference.Key.Source is not { } source || !units.TryGetValue(source, out var unit)) continue;
            if (!named.TryGetValue(unit, out var first)) named[unit] = first = new Dictionary<Symbol, int>(ReferenceEqualityComparer.Instance);
            int at = reference.Key.Span.Start;
            if (!first.TryGetValue(instance, out var earlier) || at < earlier) first[instance] = at;
        }
        // Each unit's instances in the order made, its used types' places; a used type to the first unit that makes it.
        foreach (var unit in named.Keys.OrderBy(unit => unit))
        {
            var ranks = new Dictionary<Symbol, int>(ReferenceEqualityComparer.Instance);
            var level = new List<Symbol>();
            foreach (var instance in named[unit].OrderBy(pair => pair.Value).Select(pair => pair.Key)) PlaceMade(instance, ranks, level);
            while (level.Count > 0)
            {
                var next = new List<Symbol>();
                foreach (var body in level)
                    if (madeInBodies.TryGetValue(body, out var made))
                        foreach (var instance in made) PlaceMade(instance, ranks, next);
                level = next;
            }
            foreach (var type in usedTypes)
            {
                if (type.GenericDefinition is null || !ranks.TryGetValue(type, out var rank)) continue;
                if (unit < usedTypeUnits[type]) usedTypeUnits[type] = unit;
                startRanks[(type, unit)] = rank;
            }
        }
    }

    /// <summary>An instance placed after those placed before (PlaceInstances), then those made with it (PascalCompilation.InstancesMadeWith).</summary>
    void PlaceMade(Symbol instance, Dictionary<Symbol, int> ranks, List<Symbol> level)
    {
        if (ranks.ContainsKey(instance)) return;
        ranks[instance] = ranks.Count;
        level.Add(instance);
        if (compilation.InstancesMadeWith.TryGetValue(instance, out var parts))
            foreach (var part in parts) PlaceMade(part, ranks, level);
    }

    /// <summary>
    /// A unit's declared types in the order of their class steps, as dcc64 37.0 runs them: those without a class constructor (a
    /// class destructor or class variables alone) first, then those with one, each in the order they are declared.
    /// </summary>
    static List<TypeSymbol> InStepOrder(IEnumerable<TypeSymbol> declared) =>
        [.. declared.OrderBy(type => ClassSpecialsOf(type, constructor: true).Any() ? 1 : 0).ThenBy(type => type.Declaration?.Span.Start ?? int.MaxValue)];

    ExprStmt CallOf(RoutineSymbol special) => new(new H.Call(FunctionOf(special), []));

    bool ClassVarsPending => classVarsLowered < classVarTypes.Count;

    /// <summary>
    /// The class variables of the types found since (classVarTypes), lowered with the program: each of a managed record made a
    /// global, its Initialize in its type's `&lt;Type&gt;.$initClassVars` in the order they are declared, as a global's is
    /// (InitializeValue), and its finalization lowered for its type's class variables' finalizer (ClassVarsFinalizer), so that
    /// what they call is lowered in the driver's loop.
    /// </summary>
    void LowerClassVars()
    {
        for (; classVarsLowered < classVarTypes.Count; classVarsLowered++)
        {
            var type = classVarTypes[classVarsLowered];
            var at = type.Declaration ?? compilation.MainUnit!.Syntax!;
            var saved = current;
            var initContext = new FunctionContext(null);
            var finalContext = new FunctionContext(null);
            var initialize = ImmutableArray.CreateBuilder<Stmt>();
            var finalize = new Dictionary<FieldSymbol, ImmutableArray<Stmt>>(ReferenceEqualityComparer.Instance);
            foreach (var field in EndedClassVars(type))
            {
                if (!IsManaged(field.Type)) continue;
                var fieldAt = field.Declaration ?? at;
                current = initContext;
                var global = ClassVarPlace(field, fieldAt);
                InitializeValue(global, field.Type!, fieldAt, initialize);
                current = finalContext;
                var parts = ImmutableArray.CreateBuilder<Stmt>();
                FinalizeParts(global, field.Type!, fieldAt, parts);
                finalize[field] = parts.ToImmutable();
            }
            current = saved;
            var name = ClassVarsName(type, at);
            string? initializer = null;
            if (initialize.Count > 0)
            {
                initializer = name + ".$initClassVars";
                functions.Add(new Function(initializer, FunctionKind.Static, null, [], HType.Void, [.. initContext.Locals], new H.Block(initialize.ToImmutable())) { Span = SpanOf(at) });
            }
            classVarsCode[type] = new ClassVarsCode(name, initializer, finalContext, finalize);
        }
    }

    /// <summary>
    /// The name a type's class variables' functions are named after: its class's, its record's struct's (both made in the driver's
    /// loop); a generic record's instance whose struct is its template's, and a generic class's instance that is its template's
    /// class (Lowerer.ClassTemplates.cs), which every instance shares, a name of its own.
    /// </summary>
    string ClassVarsName(TypeSymbol root, SyntaxNode at) =>
        root.TypeKind == TypeKind.Class ? ClassTemplateInstance(ClassRoot(root), at) is null ? ClassOf(root, at) : ModuleName(root)
            : Lower(root, at) is StructType { Name: var name, TypeArguments.Length: 0 } ? name : ModuleName(root);

    /// <summary>
    /// A type's class step, as dcc64 37.0 runs it: at the start its class variables of managed records begun ($initClassVars),
    /// then its class constructor; at the end its class destructor, then its class variables ended ($finalClassVars). Made once,
    /// after the driver's loop.
    /// </summary>
    (List<Stmt> Begin, List<Stmt> End) ClassStep(TypeSymbol type)
    {
        if (classStepsMade.TryGetValue(type, out var made)) return made;
        var begin = new List<Stmt>();
        var end = new List<Stmt>();
        classVarsCode.TryGetValue(type, out var code);
        if (code?.Initializer is { } initializer) begin.Add(new ExprStmt(new H.Call(initializer, [])));
        begin.AddRange(ClassSpecialsOf(type, constructor: true).Select(CallOf));
        end.AddRange(ClassSpecialsOf(type, constructor: false).Select(CallOf));
        if (code is not null && ClassVarsFinalizer(type, code) is { } finalizer) end.Add(new ExprStmt(new H.Call(finalizer, [])));
        return classStepsMade[type] = (begin, end);
    }

    /// <summary>
    /// A type's class variables' finalizer, `&lt;Type&gt;.$finalClassVars`, as dcc64 37.0 ends them after the type's class
    /// destructor: from the last, each as a whole (FinalizeParts), a managed record's as LowerClassVars lowered it, a string,
    /// a dynamic array, an interface or a variant that the program names made nil, which releases what it holds; null where
    /// there is nothing to end.
    /// </summary>
    string? ClassVarsFinalizer(TypeSymbol type, ClassVarsCode code)
    {
        var at = type.Declaration ?? compilation.MainUnit!.Syntax!;
        var saved = current;
        current = code.FinalContext;
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        foreach (var field in Enumerable.Reverse(EndedClassVars(type)))
        {
            if (code.Finalize.TryGetValue(field, out var parts)) statements.AddRange(parts);
            else if (globalNames.TryGetValue(field, out var global)) FinalizeParts(new GlobalRef(global), field.Type!, field.Declaration ?? at, statements);
            // A generic record's whose struct is a template, which its template's methods may have named (Lowerer.RecordTemplates.cs).
            else if (ClassVarTemplatePlace(field, at) is { } templated) FinalizeParts(templated, field.Type!, field.Declaration ?? at, statements);
        }
        current = saved;
        if (statements.Count == 0) return null;
        var name = code.Name + ".$finalClassVars";
        functions.Add(new Function(name, FunctionKind.Static, null, [], HType.Void, [.. code.FinalContext.Locals], new H.Block(statements.ToImmutable())) { Span = SpanOf(at) });
        return name;
    }

    /// <summary>
    /// Each unit's part of the program's start and end as initializers and finalizers, which the platform runs ("Across" slice
    /// 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7, items 1 and 2; UnitParts), listed in the order of
    /// initialization (unitInitializers) and its reverse, the program's first (unitFinalizers): a unit compiled from its source
    /// gets the functions its .nlib's code has, a unit given as a .nlib its code's own, after the program's class constructors
    /// of the generic types' instances it owns and its globals the program made (`Unit.$client`), and a C# library its code's
    /// own where the order places it. The program's own part goes into $main, before its block: its class constructors, then its
    /// managed globals' Initialize.
    /// </summary>
    void PlaceUnitParts()
    {
        int index = functions.FindIndex(function => function.Name == EntryName);
        if (index < 0) return;
        var main = functions[index];
        if (main.Body.Statements.Length != mainLength) throw new InvalidOperationException("$main changed after LowerMain");
        PlaceInstances();
        var order = compilation.InitializationOrder;
        var finalizers = new List<List<string>>();
        var started = new List<Stmt>();
        var at = compilation.MainUnit!.Syntax!;
        for (int i = 0; i < order.Count; i++)
        {
            var unit = order[i];
            var steps = UsedTypesOf(i).Select(ClassStep).ToList();
            if (unit == compilation.MainUnit)
            {
                var (_, programFinalizers) = UnitParts(unit.CodeName, steps, UnitGlobalsInitialization(unit), UnitGlobalsFinalization(unit), null, null, at, started);
                finalizers.Add(programFinalizers);
                continue;
            }
            // A C# library's place (PascalCompilation.InitializationOrder): its code's initializers, static initialization in its
            // code's order, its first-use ones among them, since a Pascal build initializes nothing on first use, and its finalizers,
            // which C#'s code has none of (TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a Pascal Build"; the
            // across draft's section 8.5).
            if (unit.CSharpLibrary is { } csharp)
            {
                if (csharp.Code is { } code)
                {
                    unitInitializers.AddRange(code.Initializers);
                    finalizers.Add([.. code.Finalizers]);
                }
                continue;
            }
            if (unit.Library is { } library)
            {
                var (clientInitializers, clientFinalizers) = UnitParts(unit.CodeName + ".$client", steps, UnitGlobalsInitialization(unit), [], null, null, at, null);
                unitInitializers.AddRange(clientInitializers);
                unitInitializers.AddRange(library.Code.Initializers);
                finalizers.Add([.. library.Code.Finalizers, .. clientFinalizers]);
                continue;
            }
            var initialization = unit.CodeName + InitializationName;
            var finalization = unit.CodeName + FinalizationName;
            // A C# namespace's view has neither (Binder.FinalizationOf), and takes no Pascal unit's of its name: the core's System
            // beside Pascal's System compiled from its source, whose $begun it made twice (TO-DO-PAS "Native Pascal: A
            // System.&Object Compared With nil").
            bool own = unit.View is null;
            var (initializers, unitEnd) = UnitParts(unit.CodeName, steps, UnitGlobalsInitialization(unit), UnitGlobalsFinalization(unit),
                own && functions.Any(function => function.Name == initialization) ? initialization : null,
                own && functions.Any(function => function.Name == finalization) ? finalization : null, unit.Syntax ?? at, null);
            unitInitializers.AddRange(initializers);
            finalizers.Add(unitEnd);
            // Its finalization where it has nothing to finalize: a function that does nothing, which the program's code, or a unit's
            // .nlib's, may name as a procedure (UnitFinalization), and the platform's pruning drops where nothing names it; none of
            // a C# namespace's view, which has no finalization (Binder.FinalizationOf).
            if (unit is { UnitKind: UnitKind.Unit, View: null } && !functions.Exists(function => function.Name == finalization))
                functions.Add(EmptyFunction(finalization, unit.Syntax ?? at));
        }
        // The program's finalizers first, then the units' in the reverse order of their initialization.
        unitFinalizers.AddRange(finalizers[^1]);
        for (int i = finalizers.Count - 2; i >= 0; i--) unitFinalizers.AddRange(finalizers[i]);
        var statements = main.Body.Statements.ToList();
        statements.InsertRange(mainStart, started);
        functions[index] = main with { Body = new H.Block([.. statements]) };
    }

    /// <summary>A unit's initialization function's name after its own (Unit.$initialization), and its finalization function's.</summary>
    const string InitializationName = ".$initialization", FinalizationName = ".$finalization";

    /// <summary>
    /// A unit's finalization named as a procedure (U.finalization, &amp;finalization; Binder.FinalizationOf; TO-DO-PAS "Native
    /// Pascal: A Unit's Finalization and Initialization Called as Procedures"): its finalizer, `Unit.$finalization`, which runs
    /// once (UnitParts). Of a unit compiled from its source, the one its parts make, or one that does nothing where it finalizes
    /// nothing, which the program defines for every such unit (PlaceUnitParts), so that a unit's .nlib names another unit's
    /// compiled from its source, its code calling the function the program defines (TO-DO-PAS "Native Pascal: A Unit's .nlib
    /// Calling Another Unit's Finalization"). Of a unit given as a .nlib, its code's, or one that does nothing where its code
    /// has none, which the client defines, the same wherever it is defined, so that the join keeps one.
    /// </summary>
    string UnitFinalization(UnitSymbol unit)
    {
        var name = unit.CodeName + FinalizationName;
        if (unit.Library is { } library && !functions.Exists(function => function.Name == name))
            functions.Add(library.Code.Functions.FirstOrDefault(function => function.Name == name) ?? EmptyFunction(name, null));
        return name;
    }

    /// <summary>A function of no parameters that does nothing.</summary>
    static Function EmptyFunction(string name, SyntaxNode? at) => new(name, FunctionKind.Static, null, [], HType.Void, [], new H.Block([])) { Span = SpanOf(at) };

    /// <summary>
    /// A unit's part of the program's start and end ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md,
    /// section 5.7, item 1), two steps each way, as dcc64 37.0 runs them: Halt in a unit's finalization section runs its class
    /// destructors still, and Halt in a class constructor finalizes the unit's classes begun alone. Its classes' step:
    /// `Unit.$classConstructors`, an initializer, which runs each type's class step's start (ClassStep), and
    /// `Unit.$classDestructors`, a finalizer, which runs the ends of the types begun in the reverse order. Its own:
    /// `Unit.$initialization`, its managed globals' Initialize (`Unit.$initializeGlobals`) and then its initialization section,
    /// and `Unit.$finalization`, its finalization section and then its globals finalized (`Unit.$finalizeGlobals`; TO-DO-PAS
    /// "Native Pascal: Managed Global Records Finalized in Declaration Order"), each section the function LowerUnitSection made
    /// where the unit has one (initialization, finalization). A finalizer does nothing where its initializer has not begun,
    /// which notes it first (`Unit.$classesBegun`, the number of types begun, set before each type that has an end;
    /// `Unit.$begun`, a flag), as Delphi finalizes only the units it began to start, the one whose initialization raised or
    /// halted included (TO-DO-PAS "Native Pascal: Halt During Initialization Finalizes the Units Initialized"), and of a unit
    /// whose class constructor halted only the types begun, the halting one included (TO-DO-PAS "Native Pascal: A Managed
    /// Record's Class Variable Finalized, as dcc64", its probes). The initializers' names in the order they run, and the
    /// finalizers'; where start is given (the program, whose part its entry runs), the initializers' statements go there
    /// instead, and none is made.
    /// </summary>
    (List<string> Initializers, List<string> Finalizers) UnitParts(string unit, List<(List<Stmt> Begin, List<Stmt> End)> steps, List<Stmt> initializeGlobals,
        List<Stmt> finalizeGlobals, string? initialization, string? finalization, SyntaxNode at, List<Stmt>? start)
    {
        var initializers = new List<string>();
        var finalizers = new List<string>();
        Stmt Begin(string flag)
        {
            globals.Add(new Global(flag, HType.Bool));
            return new Assign(new GlobalRef(flag), new Const(true, HType.Bool));
        }
        string Make(string name, IEnumerable<Local> locals, IEnumerable<Stmt> body)
        {
            functions.Add(new Function(name, FunctionKind.Static, null, [], HType.Void, [.. locals], new H.Block([.. body])) { Span = SpanOf(at) });
            return name;
        }
        Function Named(string name) => functions.First(function => function.Name == name);
        void Replace(Function function) => functions[functions.FindIndex(f => f.Name == function.Name)] = function;
        // Its classes' step: each type's start, the number begun set before each one that has an end; the ends of those begun.
        var classesStart = new List<Stmt>();
        string? classesEnd = null;
        var counter = unit + ".$classesBegun";
        var ends = new List<Stmt>();
        for (int i = 0; i < steps.Count; i++)
        {
            var (begin, end) = steps[i];
            if (end.Count > 0)
            {
                classesStart.Add(new Assign(new GlobalRef(counter), Int(i + 1)));
                ends.Insert(0, new If(new Binary(BinaryOp.Gt, new GlobalRef(counter), Int(i)), new H.Block([.. end]), null));
            }
            classesStart.AddRange(begin);
        }
        if (ends.Count > 0)
        {
            globals.Add(new Global(counter, HType.I32));
            classesEnd = Make(unit + ".$classDestructors", [], ends);
        }
        // Its globals' Initialize and finalization, each a function of its own, with the locals of the context it was lowered in.
        var initializeFunction = initializeGlobals.Count > 0 ? Make(unit + ".$initializeGlobals", globalsInitContext?.Locals ?? [], initializeGlobals) : null;
        var finalizeFunction = finalizeGlobals.Count > 0 ? Make(unit + ".$finalizeGlobals", finalContext?.Locals ?? [], finalizeGlobals) : null;
        // Its own step.
        var unitStart = new List<Stmt>();
        if (finalization is not null || finalizeFunction is not null)
        {
            var flag = unit + ".$begun";
            unitStart.Add(Begin(flag));
            // It runs once, as dcc64 37.0's: named as a procedure (UnitFinalization), it does nothing again, at the program's end
            // too; System's, which writes what the output buffer holds, each time.
            Stmt[] once = unit == compilation.System.CodeName ? [] : [new Assign(new GlobalRef(flag), new Const(false, HType.Bool))];
            Stmt[] after = finalizeFunction is null ? [] : [new ExprStmt(new H.Call(finalizeFunction, []))];
            if (finalization is not null)
            {
                // Its globals finalized after its statements, before the label Exit goes to (LowerUnitSection), which so skips
                // them, as dcc64's Exit in a finalization section does.
                var section = Named(finalization);
                var statements = section.Body.Statements.ToList();
                int end = statements.Count > 0 && statements[^1] is H.Label ? statements.Count - 1 : statements.Count;
                statements.InsertRange(end, after);
                Replace(section with { Body = H.Block.Of(new If(new GlobalRef(flag), new H.Block([.. once, .. statements]), null)) });
            }
            else finalization = Make(unit + FinalizationName, [], [new If(new GlobalRef(flag), new H.Block([.. once, .. after]), null)]);
            finalizers.Add(finalization);
        }
        if (classesEnd is not null) finalizers.Add(classesEnd);
        if (initializeFunction is not null) unitStart.Add(new ExprStmt(new H.Call(initializeFunction, [])));
        if (start is not null)
        {
            start.AddRange(classesStart);
            start.AddRange(unitStart);
            return (initializers, finalizers);
        }
        if (classesStart.Count > 0) initializers.Add(Make(unit + ".$classConstructors", [], classesStart));
        if (initialization is not null)
        {
            var section = Named(initialization);
            if (unitStart.Count > 0) Replace(section with { Body = new H.Block([.. unitStart, .. section.Body.Statements]) });
            initializers.Add(initialization);
        }
        else if (unitStart.Count > 0) initializers.Add(Make(unit + InitializationName, [], unitStart));
        return (initializers, finalizers);
    }

    /// <summary>
    /// A unit's own types that have a class step (a class constructor or destructor, class variables to end), for its .nlib, in
    /// the order of their class steps (InStepOrder): its interface's and its implementation's, and the types declared in them;
    /// not a generic one, whose instances are the program's.
    /// </summary>
    List<TypeSymbol> DeclaredClassSpecialTypes(UnitSymbol unit)
    {
        var found = new List<TypeSymbol>();
        void Visit(IEnumerable<Symbol> symbols)
        {
            foreach (var symbol in symbols)
                if (symbol is TypeSymbol type && type.Unit == unit && TypeRelations.Root(type) == type && type.GenericDefinition is null
                    && Binder.ParametersOf(type).Count == 0 && !found.Contains(type))
                {
                    if (HasClassStep(type)) found.Add(type);
                    if (type.Members is { } members) Visit(members.Symbols);
                }
        }
        Visit(unit.Interface.Symbols);
        Visit(unit.Implementation.Symbols);
        return InStepOrder(found);
    }
}
