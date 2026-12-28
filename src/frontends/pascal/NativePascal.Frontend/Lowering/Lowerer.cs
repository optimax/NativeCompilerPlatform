// The lowering of a bound program to HNIR (TO-DO-PAS "Native Pascal: The First Programs"). It starts at the program's main
// block and lowers each routine and global the program reaches, the System unit's among them, as it reaches it, so that
// what a program does not use is never lowered; a construct it reaches that Native Pascal does not lower yet is refused
// with NP0001 at the construct, and the module is not handed over. What is lowered: global variables and typed constants,
// procedures and functions with value, const, var and out parameters, external routines of Windows' libraries, the ordinal types,
// reals, string and pointers, every statement but with, goto and case of strings, and Write and WriteLn to the
// console through the System unit's routines.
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
    /// <summary>The program's entry point's name.</summary>
    const string EntryName = "$main";

    readonly PascalCompilation compilation;
    readonly int pointerSize;
    readonly List<FrontendDiagnostic> refusals = [];
    readonly List<Function> functions = [];
    readonly List<Global> globals = [];
    readonly Dictionary<Symbol, string> globalNames = [];
    readonly Dictionary<RoutineSymbol, string> functionNames = [];
    /// <summary>The routines whose functions are named and not lowered yet, each with whether it is its expanded copy (Lowerer.InlineCalls.cs' ExpansionOf).</summary>
    readonly Queue<(RoutineSymbol Routine, bool Expansion)> pending = new();
    readonly HashSet<string> moduleNames = new(StringComparer.Ordinal);
    bool usesStrings;
    bool usesArrays;
    /// <summary>Whether the module's HNIR searches message tables (TObject.Dispatch's dispatch-message; WithLanguageCapabilities).</summary>
    bool usesDispatch;
    /// <summary>Whether it searches a class's COM tables (System's _FirstComInterface; WithLanguageCapabilities).</summary>
    bool usesComSearch;
    /// <summary>Whether the module emitted a StoreUncounted (Lowerer.OpenArrays.cs' OpenArrayUncounted; WithLanguageCapabilities).</summary>
    bool usesUncountedStore;

    Lowerer(PascalCompilation compilation)
    {
        this.compilation = compilation;
        pointerSize = compilation.PointerSize;
    }

    /// <summary>Whether this compilation targets 32-bit Windows (win-x86).</summary>
    bool IsWin32 => compilation.Target == TargetDescription.WindowsX86;
    /// <summary>The fixed-width signed integer type matching the target pointer width (i32 on Win32, i64 on 64-bit).</summary>
    HType NativeSigned => pointerSize == 4 ? HType.I32 : HType.I64;
    /// <summary>The fixed-width unsigned integer type matching the target pointer width (u32 on Win32, u64 on 64-bit).</summary>
    HType NativeUnsigned => pointerSize == 4 ? HType.U32 : HType.U64;
    /// <summary>An unsigned integer constant of pointer width (u32 on Win32, u64 on 64-bit).</summary>
    Expr NativeUConst(ulong value) => pointerSize == 4 ? new Const((uint)value, HType.U32) : new Const(value, HType.U64);

    /// <summary>
    /// The HNIR calling convention of a routine or procedural type signature for Win32 interop (external imports, DLL exports,
    /// routine address thunks, and native delegates); always Default on 64-bit targets where calling conventions unify.
    /// </summary>
    CallConvention NativeCallingConvention(Symbol? routine)
    {
        if (!IsWin32) return CallConvention.Default;
        IEnumerable<RoutineDirectiveSyntax> directives;
        if (routine is RoutineSymbol rs)
        {
            if (rs.IsExternal && ExternalHeading(rs) is { } extHeading) directives = extHeading.Directives;
            else if (rs.Declaration is RoutineDeclarationSyntax declaration) directives = declaration.Directives;
            else if (rs.Declaration is ProceduralTypeSyntax procedural) directives = procedural.Conventions.Concat(procedural.Directives);
            else return CallConvention.Default;
        }
        else return CallConvention.Default;
        var convention = CallConvention.Default;
        foreach (var directive in directives)
            switch (directive.Keyword.Text.ToLowerInvariant())
            {
                case "stdcall" or "winapi": convention = CallConvention.StdCall; break;
                case "safecall": convention = CallConvention.Safecall; break;
                case "cdecl": convention = CallConvention.Cdecl; break;
                case "pascal": convention = CallConvention.Pascal; break;
                case "register": convention = CallConvention.Default; break;
            }
        return convention;
    }

    /// <summary>
    /// The program's module and the code of the units given as .nlib files, which the platform joins after it (LibraryParts);
    /// or null with the refusals where it reaches what is not lowered yet. With forNlib (the driver draft's slice 8), strips
    /// definitions owned by .nlib units so the program's .nlib carries only its own code.
    /// </summary>
    public static (Module? Module, ImmutableArray<NlibJoinPart> Parts, IReadOnlyList<FrontendDiagnostic> Refusals) Lower(PascalCompilation compilation,
        string name, FrontendDescriptor descriptor, bool forNlib = false)
    {
        var lowerer = new Lowerer(compilation);
        var main = compilation.MainUnit;
        // A program whose block is end. without its begin is one of no statements, as dcc64 37.0 compiles it (TO-DO-PAS "Native
        // Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes: program P; end.).
        if (main?.Syntax is not ProgramSyntax program || main.UnitKind is not (UnitKind.Program or UnitKind.Library))
        {
            lowerer.Refuse(main?.Syntax, "a unit or package as what is compiled (only a program or a library is)");
            return (null, [], lowerer.refusals);
        }
        // A library: a DLL, its block run when it is loaded, its exports' functions (Lowerer.Exports.cs).
        lowerer.libraryMode = main.UnitKind == UnitKind.Library;
        // HNIR's failures as SysUtils' exceptions, or as runtime errors without it (Lowerer.Exceptions.cs), before any code,
        // which raises them under {$R+} and {$Q+} (Lowerer.Checks.cs).
        lowerer.DefineFailures();
        lowerer.LowerLibrariesGlobals();
        // The managed globals of the program and of the units compiled from their source, named or not (Lowerer.ManagedRecords.cs).
        foreach (var unit in compilation.InitializationOrder)
            if (unit is { Library: null, CSharpLibrary: null, View: null, Syntax: { } unitSyntax }) lowerer.MakeManagedGlobals(unit, unitSyntax);
        lowerer.LowerMain(program.Body, program);
        // System's catch-all entry of type information, where the program lowers System from its source (Lowerer.TypeInfo.cs).
        lowerer.CatchAllEntry();
        string? notification = null;
        if (lowerer.libraryMode)
        {
            lowerer.LowerExports(program);
            lowerer.LibraryFlag();
            notification = lowerer.SystemFunction("_DllNotify");
        }
        while (lowerer.pending.Count > 0 || lowerer.InitializersPending || lowerer.ManagedGlobalsPending || lowerer.ExceptionsPending || lowerer.RttiPending
            || lowerer.ClassSpecialsPending || lowerer.ClassVarsPending || lowerer.RootMethodsPending
            || lowerer.ExceptionHooksPending || lowerer.ExceptionModelPending)
        {
            while (lowerer.pending.TryDequeue(out var next)) lowerer.LowerRoutine(next.Routine, next.Expansion);
            // System.Rtti's tables of the types named since (Lowerer.Rtti.cs).
            lowerer.EmitRtti();
            lowerer.LowerInitializers();
            lowerer.InitializeGlobals();
            lowerer.LowerExceptionHandler();
            // The class constructors and destructors of the types used since, and their class variables (Lowerer.ClassConstructors.cs).
            lowerer.RequestClassSpecials();
            lowerer.LowerClassVars();
            // TObject's root methods, where the program defines TObject from System's source (Lowerer.Exceptions.cs).
            if (lowerer.RootMethodsPending) lowerer.DefineRootMethods();
            if (lowerer.ExceptionHooksPending) lowerer.DefineExceptionHooks();
            if (lowerer.ExceptionModelPending) lowerer.DefineExceptionModel();
        }
        // Each unit's initializers and finalizers, and the program's part of its entry (Lowerer.ClassConstructors.cs).
        lowerer.PlaceUnitParts();
        var initializer = lowerer.FinishInitializers();
        var initializers = ImmutableArray.CreateBuilder<string>();
        initializers.AddRange(lowerer.unitInitializers);
        if (lowerer.libraryMode) initializers.Add(lowerer.FinishLibraryBlock());
        lowerer.FinishMakers();
        lowerer.FinishGenericMethods();
        lowerer.FinishInterfaces();
        lowerer.FinishClassData();
        lowerer.FinishFree();
        var exports = lowerer.libraryMode ? lowerer.FinishExports() : ImmutableArray<Export>.Empty;
        if (lowerer.refusals.Count > 0) return (null, [], lowerer.refusals);
        // Counted locals are released by a finally, which the exceptions capability gives.
        var capabilities = ImmutableHashSet.CreateBuilder<string>();
        if (lowerer.usesStrings) capabilities.Add(Capabilities.Strings);
        if (lowerer.usesArrays) capabilities.Add(Capabilities.Arrays);
        if (lowerer.usesDelegates) capabilities.Add(Capabilities.Delegates);
        if (lowerer.usesDelegateParts) capabilities.Add(Capabilities.DelegateParts);
        if (capabilities.Count > 0 || lowerer.usesFinally || lowerer.usesExceptions || lowerer.failures.Count > 0) capabilities.Add(Capabilities.Exceptions);
        if (lowerer.usesFilters) capabilities.Add(Capabilities.ExceptionFilters);
        if (lowerer.failures.ContainsKey(Failure.AccessViolation) || lowerer.failures.Values.Any(f => f.FaultConstructor is not null))
            capabilities.Add(Capabilities.ExceptionFaults);
        // Objects are freed by the program, and their virtual methods called through their classes (Lowerer.Classes.cs).
        if (lowerer.classes.Count > 0)
        {
            capabilities.Add(Capabilities.OwnershipFree);
            capabilities.Add(Capabilities.VirtualDispatch);
            capabilities.Add(Capabilities.ClassHandles);
        }
        var module = new Module(name, descriptor.LanguageId, descriptor.Contract, capabilities.ToImmutable(), [.. lowerer.classes], [.. lowerer.structs.Values], [.. lowerer.interfaceDefs],
            lowerer.ModuleFunctions())
        {
            EntryPoint = lowerer.libraryMode ? null : EntryName,
            // TObject, the root of every class, once a class is named ("Across" slice 1, Documents/architecture/pascal-csharp-across-draft.md, section 4),
            // and its root methods where the program defines it from System's source ("Across" slice 5, the draft's section 7.11, item 3).
            RootClass = lowerer.rootClass,
            RootMethods = lowerer.rootMethods,
            ExceptionModel = lowerer.exceptionModel,
            ExceptionHooks = lowerer.exceptionHooks,
            UnhandledHandler = lowerer.unhandledHandler,
            Failures = lowerer.failures,
            // The initial values of the globals ($init) before any initializer ("Across" slice 3, Documents/architecture/
            // pascal-csharp-across-draft.md, section 5.2), the units' given as .nlib files before it, as their code lists them.
            // A library's sets System's IsLibrary and HInstance (Lowerer.Exports.cs). Before it, the initializers of the classes'
            // information, which their descriptors point to (Lowerer.TypeInfo.cs); after it, those of the templates' thunks'
            // registrations, which the platform's pass lists for each instantiation (Lowerer.RoutineAddresses.cs' TemplateThunks).
            DataInitializers = [.. lowerer.classInfoInitializers, .. initializer is null ? [] : new[] { initializer }, .. lowerer.templateThunkInitializers],
            // The type information of the types it declares, which the specialization pass matches TypeFacts against (Lowerer.TypeInfo.cs).
            TypeInfos = [.. lowerer.typeInfoEntries],
            // Every unit's initializers in the order of initialization, its finalizers in the reverse order, the program's first,
            // in a library its block's initializer after them; the platform runs them, and Halt runs the finalizers not begun.
            Initializers = initializers.ToImmutable(),
            Finalizers = [.. lowerer.unitFinalizers],
            Globals = [.. lowerer.globals],
            // A library's notification, which the platform calls with 0 when it is unloaded, before the finalizers.
            LibraryNotification = notification,
            Exports = exports,
            // The language's DWARF name, which the backend gives LLVM (Documents/architecture/native-debug-info-v1-draft.md, section 4.1).
            Languages = [new LanguageInfo(descriptor.LanguageId, PascalFrontend.DwarfLanguage)],
        };
        if (forNlib)
        {
            module = StripLibraries(compilation, module);
            if (module.RootClass is { } root && !module.Classes.Any(c => c.Name == root))
                module = module with { RootClass = null, RootMethods = [] };
            if (module.ExceptionModel is { } em && !module.Classes.Any(c => c.Name == em.Class))
                module = module with { ExceptionModel = null };
            if (module.ExceptionHooks is { Thrown: { } th } && !module.Functions.Any(f => f.Name == th))
                module = module with { ExceptionHooks = null };
            return (lowerer.WithLanguageCapabilities(module), [], lowerer.refusals);
        }
        // The code of the units given as .nlib files, which the platform's join stage joins (Lowerer.Libraries.cs).
        return (lowerer.WithLanguageCapabilities(module), lowerer.LibraryParts(), lowerer.refusals);
    }

    /// <summary>
    /// The module with the language's own features it uses declared (the frontend contract draft, section 3.2), each only where
    /// its HNIR has it, as the verifier finds it (NCP0002): message methods (a class's message table, or TObject.Dispatch's
    /// search of them, usesDispatch); virtual constructors (Function.Constructs); interfaces a class delegates to a property;
    /// COM interfaces (an interface's ComId, or System's _FirstComInterface's search of a class's COM tables, usesComSearch);
    /// structs ended by their finalizers (Lowerer.ManagedArrays.cs); functions in which a nil pointer is the processor's
    /// fault, which every function of the module is (ModuleFunctions); and the generics' forms (Documents/architecture/
    /// generics-v1-draft.md, sections 12.3, 12.4 and 12.9): templates, the dynamic arrays' helpers (Lowerer.Arrays.cs), and
    /// calls naming their specializations (usesTemplates), which the platform's specialization pass makes, and the value hooks
    /// and type facts the templates use, with the value hooks a managed record's struct names (Lowerer.ManagedRecords.cs). A
    /// unit's module is asked once its definitions that are the units' given as .nlib files are left out (LowerUnit).
    /// </summary>
    Module WithLanguageCapabilities(Module module)
    {
        var capabilities = module.Capabilities.ToBuilder();
        if (usesDispatch || module.Classes.Any(c => !c.Messages.IsEmpty)) capabilities.Add(Capabilities.MessageMethods);
        if (module.Functions.Any(f => f.Constructs)) capabilities.Add(Capabilities.VirtualConstructors);
        if (module.Classes.Any(c => !c.Delegations.IsEmpty)) capabilities.Add(Capabilities.InterfaceDelegation);
        if (usesComSearch || module.Interfaces.Any(i => i.ComId is not null)) capabilities.Add(Capabilities.ComInterfaces);
        if (module.Structs.Any(s => s.Finalizer is not null)) capabilities.Add(Capabilities.StructFinalizers);
        if (module.Functions.Any(f => f.NullPointersFault)) capabilities.Add(Capabilities.NullPointersFault);
        bool templates = module.Functions.Any(f => !f.TypeParameters.IsEmpty) || module.Structs.Any(s => !s.TypeParameters.IsEmpty)
            || module.Classes.Any(c => !c.TypeParameters.IsEmpty) || module.Interfaces.Any(i => !i.TypeParameters.IsEmpty);
        // A type fact (TypeInfo, GetTypeKind) is one the specialization pass resolves, in a module of templates (Lowerer.TypeInfo.cs).
        if (templates || usesTemplates || usesTypeFacts) capabilities.Add(Capabilities.GenericTemplates);
        if (module.Functions.Any(f => f.Kind == FunctionKind.Virtual && !f.TypeParameters.IsEmpty)) capabilities.Add(Capabilities.GenericVirtualMethods);
        // A managed record's struct naming a value initializer or an assigner (Lowerer.ManagedRecords.cs' ValueHooks); a type fact,
        // or the module's type information.
        if (templates || usesTypeFacts || !module.TypeInfos.IsEmpty || module.Structs.Any(s => s.ValueInitializer is not null || s.Assigner is not null))
            capabilities.Add(Capabilities.GenericTypeFacts);
        // A template's const parameter of a type parameter of values, passed in place where in memory (Lowerer.Templates.cs), and
        // a generic procedural type's const parameter of its type parameter, of its delegate and of an anonymous method of it
        // (Lowerer.Procedural.cs' DelegateOfSignature).
        if (usesInPlaceDelegates || module.Functions.Any(f => f.Parameters.Any(p => p.InPlaceWhereInMemory))) capabilities.Add(Capabilities.InPlaceParameters);
        // A platform feature, asked here as the verifier finds it: a global of constant bytes, a typed constant's or an initialized
        // variable's array of numbers (Lowerer.StaticArrays.cs' ArrayData), or a unit's .nlib's that the module names.
        if (module.Globals.Any(g => g.HasData)) capabilities.Add(Capabilities.GlobalData);
        // Uncounted stores into raw value open array buffers (Lowerer.OpenArrays.cs' OpenArrayUncounted), declared only where
        // the module's own functions after StripLibraries hold one.
        if (usesUncountedStore && HasUncountedStore(module)) capabilities.Add(Capabilities.UncountedStore);
        return module with { Capabilities = capabilities.ToImmutable() };
    }

    /// <summary>Whether any function remaining in the module contains a StoreUncounted statement.</summary>
    static bool HasUncountedStore(Module module)
    {
        var stack = new Stack<object>();
        var children = new List<object>();
        foreach (var function in module.Functions)
            if (function.Body is { } body) stack.Push(body);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node is StoreUncounted) return true;
            children.Clear();
            Nodes.AddChildren(node, children);
            foreach (var child in children) stack.Push(child);
        }
        return false;
    }

    /// <summary>
    /// The module's functions, each marked NullPointersFault: a read or a write through a nil pointer stays the processor's
    /// fault at -O2 too, where the optimizer would take an access through a pointer it knows nil as a path never run
    /// (TO-DO-PAS "Native Pascal: A Store Through a Constant nil Pointer at -O2 as dcc64"), which the platform converts to
    /// EAccessViolation with System.SysUtils or ends with $C0000005 without it (Documents/architecture/access-violation-v1-draft.md);
    /// but the initializers of the type information, which access no pointer of the program's (Lowerer.TypeInfo.cs).
    /// </summary>
    ImmutableArray<Function> ModuleFunctions()
    {
        var marked = ImmutableArray.CreateBuilder<Function>(functions.Count);
        foreach (var function in functions) marked.Add(typeInfoInitializers.Contains(function.Name) ? function : function with { NullPointersFault = true });
        return marked.MoveToImmutable();
    }

    /// <summary>NP0001 at a construct the program reaches that is not lowered yet.</summary>
    void Refuse(SyntaxNode? at, string what)
    {
        refusals.Add(new FrontendDiagnostic("NP0001", Severity.Error, $"Native Pascal does not lower {what} yet", SpanOf(at)));
    }

    /// <summary>A placeholder for an expression refused: the module is not handed over, so its value never matters.</summary>
    Expr Refused(SyntaxNode? at, string what)
    {
        Refuse(at, what);
        return new Const(0, HType.I32);
    }

    static H.SourceSpan? SpanOf(SyntaxNode? node) =>
        node?.Source is { } source ? new H.SourceSpan(source.Path, node.Span.Start, node.Span.Length) : null;

    /// <summary>
    /// A name not used yet in the module: the symbol's unit and qualified name, with $2, $3 for the second and third routine
    /// of the name in its unit, type or routine, in the order they are declared (the interface's first), so that a unit
    /// lowered alone for its .nlib and the program that uses it name its routines alike, whatever order each lowers them
    /// in (Lowerer.Libraries.cs); another $ and a number where the name is taken all the same. A template's has its type
    /// parameters after its own name (suffix: Unit.TUtil.Show&lt;T&gt;, Lowerer.Templates.cs' TemplateName).
    /// </summary>
    string ModuleName(Symbol symbol, string suffix = "")
    {
        var name = (symbol.Unit?.CodeName ?? "System") + "." + PathOf(symbol) + suffix;
        if (OverloadIndex(symbol) is > 1 and var index) name += "$" + index;
        // A class constructor or destructor, which no name finds (Binder.MemberKey): a name of its own beside a constructor or
        // destructor of its name, the same in a unit's .nlib and in its clients, whatever order they name them in.
        if (symbol is RoutineSymbol { IsClassMethod: true, RoutineKind: RoutineKind.Constructor or RoutineKind.Destructor }) name += "$class";
        var unique = name;
        for (int i = 2; !moduleNames.Add(unique); i++) unique = name + "$" + i;
        return unique;
    }

    /// <summary>A routine's place among the routines of its name in its unit, type or routine, from 1; 0 for any other symbol.</summary>
    static int OverloadIndex(Symbol symbol)
    {
        if (symbol is not RoutineSymbol) return 0;
        var original = symbol.Original ?? symbol;
        IEnumerable<Symbol> named = original.Container switch
        {
            UnitSymbol unit => [.. unit.Interface.Find(original.Name) ?? [], .. unit.Implementation.Find(original.Name) ?? []],
            TypeSymbol type => type.Members?.Find(original.Name) ?? [],
            RoutineSymbol routine => routine.Locals?.Find(original.Name) ?? [],
            _ => [],
        };
        int index = 0;
        foreach (var candidate in named)
            if (candidate is RoutineSymbol)
            {
                index++;
                if (ReferenceEquals(candidate, original)) return index;
            }
        return 0;
    }

    /// <summary>
    /// The names of a symbol's containers below its unit, and its own: <c>Outer.Inner</c> for a nested routine. A generic
    /// type's or routine's instance is its definition's name with its type arguments' identities (IdentityOf), as they were
    /// when the binder made it (<c>TBox&lt;System.Integer&gt;</c>, <c>Make&lt;Unit.array of Single@120&gt;</c>), so that a unit's
    /// .nlib and its program name the instance of one type alike, which the join takes once, and instances of two types named
    /// alike apart (TO-DO-PAS "Native Pascal: Generic Instances of Like-Named Types Apart Between Modules"); a type nested in a
    /// generic type's instance is its definition's name with the instance's arguments.
    /// </summary>
    static string PathOf(Symbol symbol) =>
        (symbol.Container is null or UnitSymbol ? "" : PathOf(symbol.Container) + ".") + symbol switch
        {
            RoutineSymbol { TypeArguments.Count: > 0 } instance => instance.Name + "<" + string.Join(",", instance.TypeArguments.Select(IdentityOf)) + ">",
            TypeSymbol { GenericDefinition: { } definition, TypeArguments.Count: > 0 } instance
                => definition.Name + "<" + string.Join(",", instance.TypeArguments.Select(IdentityOf)) + ">",
            _ => symbol.Name,
        };
}
