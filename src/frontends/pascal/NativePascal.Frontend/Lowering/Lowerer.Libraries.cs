// Units as .nlib files (TO-DO-PAS "Native Pascal: Units as .nlib"; UnitLibrary.cs). A unit lowered for its .nlib (LowerUnit)
// starts at what its interface declares (its routines, globals and typed constants, and its classes', records' and
// interfaces' methods) and at its initialization and finalization sections, each a function of its own, and lowers what
// they reach, the run-time library's routines and helpers among it, as a program's lowering does. Its code is platform
// code ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7, item 1): it lists its data
// initializer ($init), its initializers and finalizers (Lowerer.ClassConstructors.cs, UnitParts), the units it starts after
// (InitializeAfter), so that a program of any language starts and ends it. It has no whole-program functions (Module.WholeProgram,
// FrontendResult.WholeProgram): what tests over the program's classes would need, each class's descriptor answers (HNIR's
// ClassHandleCall; Documents/architecture/object-model-v1-draft.md, section 4.8; Lowerer.Classes.cs' FinishClassData). A program (or a
// unit) built against a unit's .nlib binds the unit's view and lowers its own code: a routine of the unit is the unit's
// function, taken from its code, and a global of the unit is its global; its classes, records and interfaces are made from
// their declarations, as the unit made them. The platform's join stage then joins the unit's code by name (LibraryParts,
// FrontendResult.Join): a definition the build made too must be the same, else F2051, the unit compiled with a different
// version of what the definition is (PascalFrontend.Conflicting), but a generic instance's function, of which the one joined
// already is kept, the program's (LibraryParts, InstanceFunction). Names do not depend on the order of lowering (ModuleName,
// OverloadIndex), so both name a routine alike.
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Lowering a unit for its .nlib: no entry point, no unhandled-exception handler, no failures' classes (the program's).</summary>
    bool unitMode;
    /// <summary>The names of what a unit's interface declares, which its .nlib exports.</summary>
    readonly HashSet<string> exported = new(StringComparer.Ordinal);
    /// <summary>The globals of other units compiled from their source that a unit's code reaches, which the program finalizes and releases.</summary>
    readonly List<UnitGlobal> reachedGlobals = [];

    /// <summary>Whether a symbol is a unit's given as a .nlib, whose code is joined rather than lowered.</summary>
    static bool FromLibrary(Symbol symbol) => symbol.Unit?.Library is not null;

    /// <summary>A routine of a unit given as a .nlib: its function, from the unit's code; refused where the code has none.</summary>
    void LibraryFunction(RoutineSymbol routine, string name)
    {
        var library = routine.Unit!.Library!;
        var function = library.Code.Functions.FirstOrDefault(f => f.Name == name);
        if (function is null)
        {
            refusals.Add(new FrontendDiagnostic("F2051", Severity.Error, $"Unit {library.Name} was compiled with a different version of {routine.QualifiedName}", SpanOf(routine.Declaration)));
            return;
        }
        functions.Add(function);
    }

    /// <summary>
    /// A global of a unit given as a .nlib, from the unit's code, which sets its initial value and finalizes it; where the code
    /// has none (the unit's code never names it), the build's own, as a global of a unit compiled from its source.
    /// </summary>
    bool LibraryGlobal(Symbol symbol, string name)
    {
        if (symbol.Unit!.Library!.Code.Globals.FirstOrDefault(g => g.Name == name) is not { } global) return false;
        globals.Add(global);
        return true;
    }

    /// <summary>
    /// In a unit lowered for its .nlib, a global of another unit compiled from its source: noted for the program, which
    /// initializes, finalizes and releases it as its own (UnitLowering.Globals), so not here. True where it is so.
    /// </summary>
    bool OtherUnitsGlobal(Symbol symbol)
    {
        if (!unitMode || symbol.Unit == compilation.MainUnit || symbol.Unit is null || FromLibrary(symbol) || symbol is not VariableSymbol) return false;
        var global = new UnitGlobal(symbol.Unit.Name, symbol.Name);
        if (!reachedGlobals.Contains(global)) reachedGlobals.Add(global);
        return true;
    }

    /// <summary>The globals of other units that the units given as .nlib files reach, lowered as the program's own.</summary>
    void LowerLibrariesGlobals()
    {
        foreach (var unit in compilation.InitializationOrder)
            if (unit.Library is { } library)
                foreach (var (unitName, name) in library.Lowering.Globals.Select(g => (g.Unit, g.Name)))
                {
                    var owner = compilation.Units.FirstOrDefault(u => string.Equals(u.Name, unitName, StringComparison.OrdinalIgnoreCase));
                    if (owner is null || owner.Library is not null) continue;
                    var variable = (owner.Interface.Find(name) ?? []).Concat(owner.Implementation.Find(name) ?? []).OfType<VariableSymbol>().FirstOrDefault();
                    if (variable is null)
                    {
                        refusals.Add(new FrontendDiagnostic("F2051", Severity.Error, $"Unit {library.Name} was compiled with a different version of {unitName}.{name}", null));
                        continue;
                    }
                    Variable(variable, owner.Syntax!);
                }
    }

    /// <summary>
    /// A unit's module for its .nlib, what joining it needs besides HNIR, its interface's declarations (Lowerer.NlibDeclarations.cs),
    /// and its inline routines, which its view records (Lowerer.InlineCalls.cs' UnitInlineOf); null with the refusals where it
    /// reaches what is not lowered yet.
    /// </summary>
    public static (Module? Module, UnitLowering? Lowering, ImmutableHashSet<string> Exported, ImmutableArray<NlibType> Declarations,
        IReadOnlyDictionary<string, UnitInline> Inlines, IReadOnlyList<FrontendDiagnostic> Refusals) LowerUnit(PascalCompilation compilation, string name,
        FrontendDescriptor descriptor)
    {
        var lowerer = new Lowerer(compilation) { unitMode = true };
        var unit = compilation.MainUnit!;
        var syntax = (UnitSyntax)unit.Syntax!;
        lowerer.LowerLibrariesGlobals();
        if (unit.Name.Equals("System.SysUtils", StringComparison.OrdinalIgnoreCase)) lowerer.DefineFailures();
        lowerer.LowerUnitRoots(unit);
        // Its managed globals its code never names, its implementation's, which it initializes and finalizes (Lowerer.ManagedRecords.cs).
        lowerer.MakeManagedGlobals(unit, syntax);
        // Its types' class steps, all of them: their class constructors and their class variables begun, at the end their class
        // destructors and their class variables ended, in the reverse order (Lowerer.ClassConstructors.cs).
        var specials = lowerer.DeclaredClassSpecialTypes(unit);
        foreach (var type in specials)
        {
            foreach (var special in ClassSpecialsOf(type, constructor: true).Concat(ClassSpecialsOf(type, constructor: false))) lowerer.FunctionOf(special);
            if (lowerer.EndedClassVars(type).Count > 0) lowerer.classVarTypes.Add(type);
        }
        var initialization = lowerer.LowerUnitSections(unit, unit.Name + InitializationName, isFinalization: false);
        var finalization = lowerer.LowerUnitSections(unit, unit.Name + FinalizationName, isFinalization: true);
        void LowerReached()
        {
            while (lowerer.pending.Count > 0 || lowerer.InitializersPending || lowerer.ManagedGlobalsPending || lowerer.ClassVarsPending || lowerer.RttiPending
                || lowerer.RootMethodsPending || lowerer.ExceptionHooksPending || lowerer.ExceptionModelPending)
            {
                while (lowerer.pending.TryDequeue(out var next)) lowerer.LowerRoutine(next.Routine, next.Expansion);
                lowerer.EmitRtti();
                lowerer.LowerInitializers();
                lowerer.InitializeGlobals();
                lowerer.LowerClassVars();
                // TObject's root methods, where the unit's code defines TObject: System's (Lowerer.Exceptions.cs).
                if (lowerer.RootMethodsPending) lowerer.DefineRootMethods();
                if (lowerer.ExceptionHooksPending) lowerer.DefineExceptionHooks();
                if (lowerer.ExceptionModelPending) lowerer.DefineExceptionModel();
            }
        }
        // The constructors its classes inherit, which its declarations name with makers of the classes ("Across" slice 5,
        // Documents/architecture/pascal-csharp-across-draft.md, section 7.11, item 1; Lowerer.NlibDeclarations.cs).
        lowerer.LowerInheritedConstructors(unit);
        // The entries of its types' information that its clients' type facts reach, and System's catch-all where it lowers
        // System (Lowerer.TypeInfo.cs).
        lowerer.EnterUnitTypes(unit);
        lowerer.CatchAllEntry();
        LowerReached();
        // Its interface's declarations, of the functions lowered: the makers of its classes' constructors they name, and what
        // those reach, lowered after them.
        var declarations = lowerer.UnitDeclarations(unit);
        LowerReached();
        // Its data initializer, the initial values of its globals and its classes' references.
        var initializer = lowerer.FinishInitializers(unit.Name + ".$init");
        // Its initializers and finalizers, as the program makes a unit's compiled from its source (Lowerer.ClassConstructors.cs).
        var steps = specials.Select(lowerer.ClassStep).ToList();
        var (initializers, finalizers) = lowerer.UnitParts(unit.Name, steps, lowerer.UnitGlobalsInitialization(unit), lowerer.UnitGlobalsFinalization(unit),
            initialization, finalization, syntax, null);
        lowerer.FinishMakers();
        lowerer.FinishGenericMethods();
        lowerer.FinishInterfaces();
        lowerer.FinishClassData();
        lowerer.FinishFree();
        if (lowerer.refusals.Count > 0) return (null, null, [], [], lowerer.unitInlines, lowerer.refusals);
        // The units it starts after, by their names: its interface's uses, then its implementation's, System first, a C# namespace
        // as the C# libraries that declare it, then the C# libraries its code reaches otherwise, each once (PascalCompilation.
        // InitializeAfterNames; TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a Pascal Build").
        var after = compilation.InitializeAfterNames(unit);
        var module = new Module(name, descriptor.LanguageId, descriptor.Contract, lowerer.ModuleCapabilities(), [.. lowerer.classes], [.. lowerer.structs.Values],
            [.. lowerer.interfaceDefs], lowerer.ModuleFunctions())
        {
            Globals = [.. lowerer.globals],
            Failures = lowerer.failures,
            // The initializers of its classes' information, which their descriptors point to, before $init (Lowerer.TypeInfo.cs); after
            // it, those of the templates' thunks' registrations (Lowerer.RoutineAddresses.cs' TemplateThunks).
            DataInitializers = [.. lowerer.classInfoInitializers, .. initializer is null ? [] : new[] { initializer }, .. lowerer.templateThunkInitializers],
            Initializers = [.. initializers],
            Finalizers = [.. finalizers],
            InitializeAfter = [.. after],
            Languages = [new LanguageInfo(descriptor.LanguageId, PascalFrontend.DwarfLanguage)],
            TypeInfos = [.. lowerer.typeInfoEntries],
        };
        // What the units given as .nlib files define is theirs: their .nlib files give it to the program, the information of a
        // generic instance's type they made too among it.
        module = StripLibraries(compilation, module);
        // TObject, where the unit's code defines it (System's, or a unit's built with System from its source), with its root methods
        // ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md, section 7.11, item 3).
        if (lowerer.rootClass is { } root && module.Classes.Any(c => c.Name == root))
            module = module with { RootClass = root, RootMethods = lowerer.rootMethods, ExceptionHooks = lowerer.exceptionHooks };
        if (lowerer.exceptionModel is { } exModel && module.Classes.Any(c => c.Name == exModel.Class))
            module = module with { ExceptionModel = exModel };
        // The language's own features its code uses, once what is the libraries' is left out (Lowerer.cs).
        return (lowerer.WithLanguageCapabilities(module), new UnitLowering([.. lowerer.reachedGlobals]), [.. lowerer.exported], declarations, lowerer.unitInlines,
            lowerer.refusals);
    }

    /// <summary>
    /// Removes definitions owned by units given as .nlib files from a module emitted as a .nlib (a unit's or a program's), so
    /// the .nlib carries only its own code and joins cleanly with those units' .nlibs.
    /// </summary>
    static Module StripLibraries(PascalCompilation compilation, Module module)
    {
        var theirs = new HashSet<string>(StringComparer.Ordinal);
        var theirEntries = new HashSet<string>(StringComparer.Ordinal);
        foreach (var used in compilation.Units)
            if (used.Library is { } library)
            {
                theirs.UnionWith(library.Code.Functions.Select(f => f.Name));
                theirs.UnionWith(library.Code.Globals.Select(g => g.Name));
                theirs.UnionWith(library.Code.Classes.Select(c => c.Name));
                theirs.UnionWith(library.Code.Structs.Select(s => s.Name));
                theirs.UnionWith(library.Code.Interfaces.Select(i => i.Name));
                theirEntries.UnionWith(library.Code.TypeInfos.Select(e => e.Key));
            }
        if (theirs.Count == 0 && theirEntries.Count == 0) return module;
        return module with
        {
            Functions = [.. module.Functions.Where(f => !theirs.Contains(f.Name))],
            Globals = [.. module.Globals.Where(g => !theirs.Contains(g.Name))],
            Classes = [.. module.Classes.Where(c => !theirs.Contains(c.Name))],
            Structs = [.. module.Structs.Where(s => !theirs.Contains(s.Name))],
            Interfaces = [.. module.Interfaces.Where(i => !theirs.Contains(i.Name))],
            DataInitializers = [.. module.DataInitializers.Where(d => !theirs.Contains(d))],
            TypeInfos = [.. module.TypeInfos.Where(e => !theirEntries.Contains(e.Key))],
        };
    }

    /// <summary>The capabilities of the platform's features a module's HNIR uses, as Lower declares them; the language's own are WithLanguageCapabilities'.</summary>
    ImmutableHashSet<string> ModuleCapabilities()
    {
        var capabilities = ImmutableHashSet.CreateBuilder<string>();
        if (usesStrings) capabilities.Add(Capabilities.Strings);
        if (usesArrays) capabilities.Add(Capabilities.Arrays);
        if (usesDelegates) capabilities.Add(Capabilities.Delegates);
        if (usesDelegateParts) capabilities.Add(Capabilities.DelegateParts);
        if (capabilities.Count > 0 || usesFinally || usesExceptions || failures.Count > 0) capabilities.Add(Capabilities.Exceptions);
        if (usesFilters) capabilities.Add(Capabilities.ExceptionFilters);
        if (failures.ContainsKey(Failure.AccessViolation) || failures.Values.Any(f => f.FaultConstructor is not null))
            capabilities.Add(Capabilities.ExceptionFaults);
        if (classes.Count > 0)
        {
            capabilities.Add(Capabilities.OwnershipFree);
            capabilities.Add(Capabilities.VirtualDispatch);
            capabilities.Add(Capabilities.ClassHandles);
        }
        return capabilities.ToImmutable();
    }

    /// <summary>
    /// What a unit's interface declares, lowered for its .nlib: its routines, its globals and typed constants, and its classes',
    /// records' and interfaces' methods with bodies, each exported; a generic one is not, nor an external routine's import
    /// beyond the routine. A unit with generic bodies, which its view keeps for its clients to instantiate (TO-DO-PAS "Native
    /// Pascal: Exported Generics as Templates"; UnitLibrary.GenericView): what its implementation section declares too, not
    /// exported, which those bodies may name and the clients then take from its code.
    /// </summary>
    void LowerUnitRoots(UnitSymbol unit)
    {
        var at = unit.Syntax!;
        bool generic = Bodies(unit).Values.Any(IsGeneric);
        // A routine of the interface bound external in the implementation (Binder.BindExternalImplementation): a client binds
        // the view without the implementation, so calls it as a routine of the unit's own, which gives a procedural argument
        // as its delegate where the routine's function takes a routine's code (ExternalCode); refused where it takes one,
        // but in a unit with generic bodies, whose view keeps the implementation's external headings.
        if (!generic)
            foreach (var symbol in unit.Interface.Symbols)
                if (symbol is RoutineSymbol { IsExternal: true, Implementation: { Body: null } bound } routine
                    && routine.Parameters.Any(p => p.Modifier is not (ParameterModifier.Var or ParameterModifier.Out) && IsRoutineCode(p.Type)))
                    Refuse(bound, "a routine of the interface bound external in the implementation, with a parameter of a procedural type, in a .nlib");
        LowerUnitTable(unit.Interface, unit, at, export: true);
        if (generic) LowerUnitTable(unit.Implementation, unit, at, export: false);
    }

    /// <summary>The routines, globals, typed constants and types a section of a unit declares, lowered; exported where it is the interface.</summary>
    void LowerUnitTable(SymbolTable table, UnitSymbol unit, SyntaxNode at, bool export)
    {
        foreach (var symbol in table.Symbols)
        {
            string? name = null;
            switch (symbol)
            {
                // Not System's HNIR operations (external '$hnir'), which have no function: their calls are the operations.
                case RoutineSymbol routine when routine.Intrinsic == Intrinsic.None && routine.TypeParameters.Count == 0
                    && !(routine.IsExternal && ExternalOf(routine) is ("$hnir", _)):
                    name = FunctionOf(routine);
                    // An inline routine's expanded copy, which its clients' expanded calls call (Lowerer.InlineCalls.cs' UnitInlineOf).
                    if (UnitInlineOf(routine) is { } routineCopy && export) exported.Add(routineCopy);
                    break;
                // A generic routine lowered once as an HNIR template (the generics draft, section 12.11, item 9).
                case RoutineSymbol routine when routine.Intrinsic == Intrinsic.None && routine.TypeParameters.Count > 0
                    && !(routine.IsExternal && ExternalOf(routine) is ("$hnir", _)) && IsTemplate(routine):
                    name = FunctionOf(routine);
                    break;
                case VariableSymbol variable:
                    if (Variable(variable, at) is GlobalRef { Name: var global }) name = global;
                    break;
                case ConstantSymbol { IsTyped: true } constant:
                    name = GlobalOf(constant, constant.Type, constant.Value, at);
                    break;
                // A resource string's TResStringRec, which a client's @S names (Lowerer.ResourceStrings.cs).
                case ConstantSymbol { IsResourceString: true } resource:
                    name = ResourceRecord(resource, at);
                    break;
                case TypeSymbol type when TypeRelations.Root(type) is { } root && root.Unit == unit && root.TypeParameters.Count == 0:
                    LowerUnitType(root, at, export);
                    break;
                case TypeSymbol type when TypeRelations.Root(type) is { } root && root.Unit == unit && root.TypeParameters.Count > 0:
                    LowerUnitGenericType(root, at, export);
                    break;
            }
            if (export && name is not null) exported.Add(name);
        }
    }

    /// <summary>A unit's class, record or interface: its HNIR type and its methods with bodies, its nested types'; exported where it is the interface's.</summary>
    void LowerUnitType(TypeSymbol type, SyntaxNode at, bool export)
    {
        string? name = type.TypeKind switch
        {
            TypeKind.Class => ClassOf(type, type.Declaration ?? at),
            TypeKind.Record => RecordType(type, type.Declaration ?? at) is StructType record ? record.Name : null,
            TypeKind.Interface => InterfaceOf(type, type.Declaration ?? at),
            _ => null,
        };
        if (export && name is not null) exported.Add(name);
        // A helper has no type of its own, but its methods are functions as a class's are.
        if (type.TypeKind == TypeKind.Interface)
        {
            foreach (var member in type.Members?.Symbols ?? [])
                if (member is RoutineSymbol { TypeParameters.Count: > 0 } genericMethod && IsGenericInterfaceMethodTemplate(genericMethod))
                {
                    var fn = FunctionOf(genericMethod);
                    if (export) exported.Add(fn);
                }
            return;
        }
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Record or TypeKind.Helper)) return;
        foreach (var member in type.Members?.Symbols ?? [])
        {
            name = null;
            switch (member)
            {
                case RoutineSymbol routine when routine.TypeParameters.Count == 0 && (routine.Implementation is not null || routine.IsAbstract || routine.IsExternal):
                    name = FunctionOf(routine);
                    // An inline method's expanded copy, which its clients' expanded calls call (Lowerer.InlineCalls.cs' UnitInlineOf).
                    if (UnitInlineOf(routine) is { } methodCopy && export) exported.Add(methodCopy);
                    break;
                case RoutineSymbol routine when routine.TypeParameters.Count > 0
                    && (routine.Implementation is not null || routine.IsAbstract || routine.IsExternal)
                    && (IsVirtualMethod(routine) ? IsGenericVirtualTemplate(routine) : IsTemplate(routine)):
                    name = FunctionOf(routine);
                    break;
                case FieldSymbol { IsClassVar: true } field:
                    name = GlobalOf(field, field.Type, null, at);
                    break;
                case TypeSymbol nested when nested.TypeParameters.Count == 0 && nested.Container == type:
                    LowerUnitType(nested, at, export);
                    break;
                case TypeSymbol nested when nested.TypeParameters.Count > 0 && nested.Container == type:
                    LowerUnitGenericType(nested, at, export);
                    break;
            }
            if (export && name is not null) exported.Add(name);
        }
    }

    /// <summary>
    /// A unit's generic class, record or interface (or nested type inside one) lowered once as an HNIR template into the unit's
    /// .nlib code (the generics draft, section 12.11, item 9): its HNIR template type, template methods, constructors' makers,
    /// generic class variables, generic type typed constants, and nested generic/template types; exported where it is the interface's.
    /// </summary>
    void LowerUnitGenericType(TypeSymbol type, SyntaxNode at, bool export)
    {
        if (type.IsForward || type.TypeArguments.Count > 0 || type.GenericDefinition is not null || type.Original is not null) return;
        string? name = type.TypeKind switch
        {
            TypeKind.Class => ClassTemplateName(type),
            TypeKind.Record => RecordTemplateName(type),
            TypeKind.Interface => InterfaceTemplateName(type),
            _ => null,
        };
        if (name is null) return;
        if (export) exported.Add(name);
        if (type.TypeKind == TypeKind.Interface)
        {
            foreach (var member in type.Members?.Symbols ?? [])
            {
                if (member is RoutineSymbol { TypeParameters.Count: > 0 } genericMethod && IsGenericInterfaceMethodTemplate(genericMethod))
                {
                    var fn = FunctionOf(genericMethod);
                    if (export) exported.Add(fn);
                }
                else if (member is TypeSymbol nested && nested.Container == type)
                    LowerUnitGenericType(nested, at, export);
            }
            return;
        }
        foreach (var member in type.Members?.Symbols ?? [])
        {
            string? memberName = null;
            switch (member)
            {
                case RoutineSymbol routine when !IsClassSpecial(routine)
                    && (routine.Implementation is not null || routine.IsAbstract || routine.IsExternal)
                    && (IsVirtualMethod(routine) && routine.TypeParameters.Count > 0 ? IsGenericVirtualTemplate(routine) : IsTemplate(routine)):
                    memberName = FunctionOf(routine);
                    if (type.TypeKind == TypeKind.Class && routine.RoutineKind == RoutineKind.Constructor && Visible(routine))
                    {
                        var maker = MakerOf(name, routine);
                        if (export) exported.Add(maker);
                    }
                    break;
                case FieldSymbol { IsClassVar: true } field:
                    memberName = ClassVarTemplate(type, field);
                    break;
                case ConstantSymbol { IsTyped: true } constant when IsTemplateTypeConstant(constant):
                    memberName = TemplateTypeConstant(type, constant, at);
                    break;
                case TypeSymbol nested when nested.Container == type:
                    LowerUnitGenericType(nested, at, export);
                    break;
            }
            if (export && memberName is not null) exported.Add(memberName);
        }
    }

    /// <summary>
    /// The routines of a unit that have bodies, by their bodies' declarations: its own, and its types' methods, its nested
    /// types' too (UnitLibrary.GenericView keeps the generic ones in the unit's view).
    /// </summary>
    internal static Dictionary<RoutineDeclarationSyntax, RoutineSymbol> Bodies(UnitSymbol unit)
    {
        var bodies = new Dictionary<RoutineDeclarationSyntax, RoutineSymbol>();
        AddBodies(unit.Interface.Symbols, unit, bodies);
        AddBodies(unit.Implementation.Symbols, unit, bodies);
        return bodies;
    }

    /// <summary>The routines with bodies among symbols declared in a container, and those of the types declared there.</summary>
    static void AddBodies(IEnumerable<Symbol> symbols, Symbol container, Dictionary<RoutineDeclarationSyntax, RoutineSymbol> bodies)
    {
        foreach (var symbol in symbols)
            if (symbol is RoutineSymbol { Implementation: { } body } routine) bodies.TryAdd(body, routine);
            else if (symbol is TypeSymbol { Members: { } members } type && type.Container == container) AddBodies(members.Symbols, type, bodies);
    }

    /// <summary>Whether a routine is generic: its own type parameters, or a generic type's around it.</summary>
    internal static bool IsGeneric(RoutineSymbol routine)
    {
        if (routine.TypeParameters.Count > 0) return true;
        for (var container = routine.Container; container is TypeSymbol type; container = type.Container)
            if (type.TypeParameters.Count > 0) return true;
        return false;
    }

    /// <summary>Whether a routine is an instance of a generic: its own type arguments, or a generic type's instance around it.</summary>
    static bool IsInstance(RoutineSymbol routine)
    {
        if (routine.TypeArguments.Count > 0) return true;
        for (var container = routine.Container; container is TypeSymbol type; container = type.Container)
            if (type.TypeArguments.Count > 0) return true;
        return false;
    }

    /// <summary>
    /// A unit's initialization or finalization section as a function of its own, with its anonymous methods; Exit in it goes
    /// to the function's end, a label last of its statements. The program's initializer and finalizer of the unit run it, a
    /// flag and its globals' Initialize put in front of it, its globals' finalization after it but before that label, which
    /// Exit so skips, as dcc64 37.0's does (Lowerer.ClassConstructors.cs, UnitParts). The frame of its anonymous methods that
    /// holds its inline variables (Lowerer.Closures.cs' MakeFrame): an initialization section's a global of the unit's, which
    /// it releases after its other globals, a finalization section's given up after its statements, before the unit's globals
    /// are finalized, as dcc64 37.0 releases them. Its name.
    /// </summary>
    /// <summary>
    /// Lowers a unit's initialization or finalization section(s) into a single HNIR function. For a multi-file partial unit,
    /// initialization blocks run in deterministic part order (0..N-1) and finalization blocks run in exact reverse order (N-1..0).
    /// Returns null if no part has the requested section.
    /// </summary>
    string? LowerUnitSections(UnitSymbol unit, string name, bool isFinalization)
    {
        var sections = new List<(SyntaxNode Section, IReadOnlyList<StatementSyntax> Statements)>();
        if (unit.Parts.Count > 0)
        {
            if (isFinalization)
            {
                for (int i = unit.Parts.Count - 1; i >= 0; i--)
                    if (unit.Parts[i].Syntax.Finalization is { } fin) sections.Add((fin, fin.Statements));
            }
            else
            {
                for (int i = 0; i < unit.Parts.Count; i++)
                    if (unit.Parts[i].Syntax.Initialization is { } init) sections.Add((init, init.Statements));
            }
        }
        else if (unit.Syntax is UnitSyntax single)
        {
            if (isFinalization && single.Finalization is { } fin) sections.Add((fin, fin.Statements));
            else if (!isFinalization && single.Initialization is { } init) sections.Add((init, init.Statements));
        }
        if (sections.Count == 0) return null;
        if (sections.Count == 1) return LowerUnitSection(sections[0].Section, sections[0].Statements, name, unit);

        var first = sections[0].Section;
        var saved = current;
        var savedUnit = sectionUnit;
        current = new FunctionContext(null)
            { ExitsToEnd = true, Described = DescribesVariables(first), FrameUnit = !isFinalization ? unit : null };
        sectionUnit = unit;
        var body = ImmutableArray.CreateBuilder<Stmt>();
        FindClosures([.. sections.Select(s => s.Section)], name, null, body, first);
        foreach (var (section, statements) in sections)
            KeepingResults(section, kept => InScope(section, lowered => { foreach (var statement in statements) LowerStatement(statement, lowered); }, kept), body);
        if (!current.FrameIsGlobal && current.FrameLocal is { } frame && current.Owner?.Fields.Keys.Any(key => key is VariableSymbol) == true)
            body.Add(new Assign(new LocalRef(frame), new H.Default(current.Locals.First(local => local.Name == frame).Type)));
        EndLabel(body);
        functions.Add(new Function(name, FunctionKind.Static, null, [], HType.Void, [.. current.Locals], new H.Block(body.ToImmutable())) { Span = SpanOf(first) });
        current = saved;
        sectionUnit = savedUnit;
        return name;
    }

    string LowerUnitSection(SyntaxNode section, IEnumerable<StatementSyntax> statements, string name, UnitSymbol unit)
    {
        var saved = current;
        var savedUnit = sectionUnit;
        current = new FunctionContext(null)
            { ExitsToEnd = true, Described = DescribesVariables(section), FrameUnit = section is InitializationSectionSyntax ? unit : null };
        sectionUnit = unit;
        var body = ImmutableArray.CreateBuilder<Stmt>();
        FindClosures([section], name, null, body, section);
        // Its statements a block of their own, which releases the discarded results it keeps (Lowerer.DiscardedResults.cs).
        KeepingResults(section, kept => InScope(section, lowered => { foreach (var statement in statements) LowerStatement(statement, lowered); }, kept), body);
        if (!current.FrameIsGlobal && current.FrameLocal is { } frame && current.Owner?.Fields.Keys.Any(key => key is VariableSymbol) == true)
            body.Add(new Assign(new LocalRef(frame), new H.Default(current.Locals.First(local => local.Name == frame).Type)));
        EndLabel(body);
        functions.Add(new Function(name, FunctionKind.Static, null, [], HType.Void, [.. current.Locals], new H.Block(body.ToImmutable())) { Span = SpanOf(section) });
        current = saved;
        sectionUnit = savedUnit;
        return name;
    }

    /// <summary>
    /// The code of the units given as .nlib files, in their order of initialization, which the platform's join stage joins after
    /// the program's module (FrontendResult.Join; "Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section
    /// 5.7, item 3): what the build made too is kept once where it is the same (an HNIR listing without spans), else F2051
    /// (PascalFrontend.Conflicting); the whole program's functions merged as chains of tests (NlibJoin.MergeTests). Each part
    /// runs its code's own lists, which the program lists in its own order (PlaceUnitParts), so the join adds none of them
    /// again; its data initializer runs before the program's. A unit that shares its name with another (UnitSymbol.CodePrefix;
    /// TO-DO-PAS "Native Pascal: Units of One Name From Two Modules") keeps its own copy, under its prefix, of what else its
    /// code has that differs from what is joined already (the other unit's instances of a generic over a type of their name,
    /// their helpers). In a program or library that reaches C#, each C# library's code and the core's among them, where the
    /// order of initialization places the library (UnitSymbol.CSharpLibrary; TO-DO-PAS "Native Pascal: C# Libraries' Parts and
    /// Their Order in a Pascal Build"; the across draft's section 8.5), its own lists with it, of which the program lists its
    /// initializers and finalizers. The correctly rounded math library the build joins (PascalCompilation.JoinedMath: the one
    /// that the core or a unit's .nlib records, else the one the lowering called; Lowerer.CoreMath.cs), once, just before the
    /// core's code where the build joins the core, which calls it, else after the units (Documents/architecture/
    /// core-math-library-v1-draft.md, section 10, item 3): it has no initializers, so its place starts nothing; F2048 where its
    /// code cannot be read. A unit's functions of its generic instances are repeatable (NlibJoinPart.Repeatable;
    /// InstanceFunction): where the program or a unit before made one of that name differently, of the same signature, the one
    /// joined already is kept, not F2051, as dcc64's linker keeps one copy (TO-DO-PAS "Native Pascal: A Generic Instance Both
    /// a Unit's .nlib and Its Program Make", the user's answer (a): `Once<Integer>` whose body names `TJar<array of T>`, which
    /// the unit makes for itself and the program takes as its `TJar<TArray<Integer>>`).
    /// </summary>
    internal static ImmutableArray<NlibJoinPart> LibraryPartsFor(PascalCompilation compilation, ImmutableArray<FrontendDiagnostic>.Builder refusals)
    {
        var parts = ImmutableArray.CreateBuilder<NlibJoinPart>();
        NlibJoinPart? math = null;
        if (compilation.JoinedMath is { } joinedMath)
        {
            if (joinedMath.Code is { } mathCode) math = new NlibJoinPart(DeclaredLibrary.MathName, mathCode);
            else refusals.Add(new FrontendDiagnostic("F2048", Severity.Error, $"Bad unit format: '{joinedMath.Path}' has no code to join", null));
        }
        foreach (var unit in compilation.InitializationOrder)
            if (unit.Library is { } library)
                parts.Add(new NlibJoinPart(library.Name, library.Code)
                {
                    Prefix = unit.CodePrefix,
                    Repeatable = [.. library.Code.Functions.Where(f => f.TypeParameters.IsEmpty && InstanceFunction(f.Name)).Select(f => f.Name)],
                });
            else if (unit.CSharpLibrary is { Code: { } code } csharp)
            {
                if (csharp.IsCore && math is not null)
                {
                    parts.Add(math);
                    math = null;
                }
                parts.Add(new NlibJoinPart(csharp.Name, code) { Prefix = csharp.Prefix });
            }
        if (math is not null) parts.Add(math);
        return parts.ToImmutable();
    }

    ImmutableArray<NlibJoinPart> LibraryParts()
    {
        var collected = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
        var parts = LibraryPartsFor(compilation, collected);
        refusals.AddRange(collected);
        return parts;
    }

    /// <summary>
    /// Whether a unit's function is of a generic instance, which each module that names the instance makes for itself: a
    /// generic routine's instance, a method of a generic type's instance, or a routine nested in one, whose name has the
    /// instance's type arguments in angle brackets (ModuleName, PathOf), which no identifier has; not a helper of the module's
    /// own named after a type (`$SetLength<...>`, Lowerer.Arrays.cs).
    /// </summary>
    static bool InstanceFunction(string name) => !name.StartsWith('$') && name.Contains('<');
}
