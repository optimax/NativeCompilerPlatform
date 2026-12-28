// A C# module's code made complete platform code (the driver draft's slice 7, Documents/architecture/
// native-compiler-platform-driver-draft.md, section 4, and its section 2.4, item 3): what joining a module needed of the whole
// program, done for each module alone, so that the platform joins the modules' code (NlibJoin) as it joins any library's. A
// module is the program with its --module files, a library written as a .nlib, or the native core. Its own lowering gets its
// interfaces counted where its compilation's structs and counted classes implement them; its generic types' initializers;
// the structs of the anonymous types it makes; the core's definitions of what it uses (NativeCore.For), which two modules
// make alike and the join keeps once, with the bodies of the core's program functions for what it defines, which its code
// lists for any join to merge (Module.WholeProgram); for the program, the entry that calls Main; C#'s first use of a type, by its own
// initializers and its dependencies'; and, where it defines the classes the platform throws (the core), their constructors
// for an operation's failure and its table of them. A program that joins a module counts that module's lowered interfaces
// again, since its own structs may implement them (Part).
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend
{
    /// <summary>
    /// A module's complete code (Completed), the names of the interfaces its own lowering defines, which a program that joins it
    /// counts again (Part), and the interfaces its compilation counts, by which a program counts the code it joins.
    /// </summary>
    sealed record Completion(Module Code, ImmutableArray<string> LoweredInterfaces, IReadOnlySet<string> CountedInterfaces);

    /// <summary>
    /// The program's entry (Completed): Add adds the functions of the entry that calls Main, before first use, and gives the
    /// entry's name; Main is Main's function, whose own type's initializer runs before it, as .NET runs its static constructor first.
    /// </summary>
    sealed record ProgramEntry(Func<ImmutableArray<Function>.Builder, string?> Add, string? Main);

    /// <summary>
    /// A module's own lowering made complete code: name and descriptor its module's; ownTrees the trees it declares in its
    /// compilation; dependencies the lowerings of what it binds to (the libraries before it, the core), whose types' initializers
    /// its first use names; program whether it is the build's program, which has its resources, its assembly's attributes and
    /// the program's "!program" (NativeCore.For); entry the program's entry, if any; wholeCore every core definition For knows
    /// (CSharpFrontend.WholeCore); rooted whether it derives its classes from System.Object, which every module does but the
    /// correctly rounded math library, which has no class and no core (CoreMathLibrary).
    /// </summary>
    static Completion Completed(string name, FrontendDescriptor descriptor, LoweredTrees own, Compilation compilation, IReadOnlySet<SyntaxTree> ownTrees,
        IReadOnlyList<LoweredTrees> dependencies, ImmutableArray<SourceResource> resources, bool program, bool wholeCore, ProgramEntry? entry, bool rooted = true)
    {
        var classes = ImmutableArray.CreateBuilder<ClassDef>();
        var structs = ImmutableArray.CreateBuilder<StructDef>();
        var interfaces = ImmutableArray.CreateBuilder<InterfaceDef>();
        var functions = ImmutableArray.CreateBuilder<Function>();
        var globals = ImmutableArray.CreateBuilder<Global>();
        classes.AddRange(own.Classes);
        structs.AddRange(own.Structs);
        interfaces.AddRange(own.Interfaces);
        // A variable that a closure of its function holds a copy of is described by the copy (debug information's part 5; DebugData.cs).
        foreach (var f in own.Functions) functions.Add(Lowering.WithoutShadowed(f));
        globals.AddRange(own.Globals);
        // An interface of the module's source is counted when a struct or a counted class of its compilation implements it; a
        // program that joins the module counts it again by its own (Part).
        var countedInterfaces = Lowering.CountedInterfaceNames(compilation);
        for (int i = 0; i < interfaces.Count; i++) interfaces[i] = interfaces[i] with { Counted = countedInterfaces.Contains(interfaces[i].Name) };
        ImmutableArray<string> lowered = [.. interfaces.Select(i => i.Name)];
        // A generic type's initializer is its definition's, which the specialization pass runs for each instantiation.
        for (int i = 0; i < classes.Count; i++)
            if (own.GenericInitializers.TryGetValue(classes[i].Name, out var classInitializer)) classes[i] = classes[i] with { Initializer = classInitializer };
        for (int i = 0; i < structs.Count; i++)
            if (own.GenericInitializers.TryGetValue(structs[i].Name, out var structInitializer)) structs[i] = structs[i] with { Initializer = structInitializer };
        // So is each of its static fields', which may be used where the type itself is not.
        for (int i = 0; i < globals.Count; i++)
            if (own.GlobalOwners.TryGetValue(globals[i].Name, out var owner) && own.GenericInitializers.TryGetValue(owner, out var globalInitializer))
                globals[i] = globals[i] with { Initializer = globalInitializer };
        // The struct of each anonymous type the lowering made (TO-DO "M6: Binder: Query Expressions").
        foreach (var anonymous in own.Core.Where(n => n.StartsWith(Lowering.AnonymousPrefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList())
        {
            var (anonymousStruct, anonymousFunctions) = Lowering.AnonymousStruct(anonymous, compilation);
            structs.Add(anonymousStruct);
            functions.AddRange(anonymousFunctions);
        }
        // Every native class derives from the core's System.Object; the core's source defines the exception classes the
        // platform throws where an operation fails.
        var used = new HashSet<string>(own.Core, StringComparer.Ordinal);
        if (rooted) used.Add(NativeCore.ObjectName);
        var (coreClasses, coreStructs, coreInterfaces, coreFunctions, valueMethods, arrayInterfaces, valueInterfaces) =
            NativeCore.For(wholeCore ? new NativeCore.EveryName(used) : used, compilation, program ? resources : [], ownTrees, program);
        classes.AddRange(coreClasses);
        structs.AddRange(coreStructs);
        interfaces.AddRange(coreInterfaces);
        functions.AddRange(coreFunctions);
        var entryName = entry?.Add(functions);
        // C#'s first use of a type (FirstUse; TO-DO "M5: The Parser Natively"): each function names the initializers of the
        // types whose static members it uses, its own module's or a dependency's, which the platform runs there when the build
        // initializes on first use.
        var typeInitializers = new Dictionary<string, string>(StringComparer.Ordinal);
        var typeParameters = new Dictionary<string, ImmutableArray<string>>(StringComparer.Ordinal);
        var staticOwners = new Dictionary<string, string>(StringComparer.Ordinal);
        var globalOwners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var lowering in dependencies.Append(own))
        {
            foreach (var (type, initializer) in lowering.TypeInitializers) typeInitializers[type] = initializer;
            foreach (var (global, type) in lowering.GlobalOwners) globalOwners[global] = type;
            foreach (var type in lowering.InitializedTypes)
            {
                typeParameters[type.Name] = type.TypeParameters;
                foreach (var member in type.StaticMembers) staticOwners[member] = type.Name;
            }
        }
        if (typeInitializers.Count > 0)
        {
            var initialized = new FirstUse.Types(typeInitializers, typeParameters, staticOwners, globalOwners);
            for (int i = 0; i < functions.Count; i++) functions[i] = FirstUse.Ensured(functions[i], initialized);
            // Main's own type, which nothing calls into: initialized before Main runs, as .NET runs its static constructor first (TO-DO "Native C#: What the Manuals Found").
            if (entry?.Main is { } main && staticOwners.TryGetValue(main, out var entryType) && typeInitializers.TryGetValue(entryType, out var entryInitializer)
                && functions.IndexOf(functions.FirstOrDefault(f => f.Name == main)!) is var at and >= 0)
                functions[at] = functions[at] with { Body = new H.Block([new EnsureInitialized(entryInitializer) { Span = functions[at].Span }, .. functions[at].Body.Statements]) };
        }
        // The classes the platform throws where an operation fails, where the module defines them (the core's): their
        // constructors for a failure among its functions, and its table of them, which the join gives the program.
        var defined = new HashSet<string>(functions.Select(f => f.Name), StringComparer.Ordinal);
        var definedClasses = new HashSet<string>(classes.Select(c => c.Name), StringComparer.Ordinal);
        var throws = NativeCore.Failures.Values.Any(f => defined.Contains(f.Constructor));
        var failures = RaisedFailures(compilation, functions);
        var definesRoot = definedClasses.Contains(NativeCore.ObjectName);
        var code = new H.Module(name, descriptor.LanguageId, descriptor.Contract, descriptor.Requires,
            classes.ToImmutable(), structs.ToImmutable(), interfaces.ToImmutable(), functions.ToImmutable())
        {
            EntryPoint = entryName,
            // Every native class derives from System.Object, the root ("Across" slice 1, Documents/architecture/
            // pascal-csharp-across-draft.md, section 4).
            RootClass = definesRoot ? NativeCore.ObjectName : null,
            // System.Object is the root of every value, which a join makes the joined root, rebasing the others onto it, and its
            // three virtual methods are those a rebased root's override ("Across" slice 5, the across draft's section 7.2).
            ValuesRoot = definesRoot,
            RootMethods = definesRoot ? NativeCore.ObjectRootMethods(compilation, defined) : [],
            ExceptionModel = definesRoot ? NativeCore.ExceptionModelOf(compilation, definedClasses, defined) : null,
            ExceptionHooks = definesRoot ? NativeCore.ExceptionHooksOf(compilation, defined) : null,
            Globals = globals.ToImmutable(),
            Failures = throws ? failures : ImmutableDictionary<Failure, FailureClass>.Empty,
            Initializers = own.Initializers.ToImmutable(),
            FirstUseInitializers = [.. own.TypeInitializers.Values],
            // The core's program functions the module defines (NativeCore.ProgramFunctions, whose bodies For made for what it knows):
            // a join merges their tests whichever frontend asks for it, or none ("Across" slice 6, Documents/architecture/
            // pascal-csharp-across-draft.md, section 8.10). The core's code lists them all, so a library written before joins too.
            WholeProgram = [.. NativeCore.ProgramFunctions(compilation).Where(defined.Contains)],
            ValueMethods = valueMethods,
            ArrayInterfaces = arrayInterfaces,
            ValueInterfaces = valueInterfaces,
            // The language's DWARF name, which the backend gives LLVM (Documents/architecture/native-debug-info-v1-draft.md, section 4.1).
            Languages = [new H.LanguageInfo(descriptor.LanguageId, CSharpFrontend.DwarfLanguage)],
            // The enums its variables' debug types name, in the order of their names (debug information's part 5; DebugData.cs).
            Enums = [.. own.Enums.Values.OrderBy(e => e.Name, StringComparer.Ordinal)],
        };
        return new Completion(code, lowered, countedInterfaces);
    }

    /// <summary>
    /// A module's complete code as a part the platform joins after the program's (NlibJoinPart): its lowered interfaces counted
    /// as the program's compilation counts them, since a struct or counted class of the program may implement one, as the
    /// old join of the whole program did; the core's definitions of what it uses keep their own.
    /// </summary>
    static NlibJoinPart Part(string name, Module code, ImmutableArray<string> loweredInterfaces, IReadOnlySet<string> countedInterfaces)
    {
        var lowered = loweredInterfaces.ToHashSet(StringComparer.Ordinal);
        var changed = false;
        var interfaces = code.Interfaces.ToBuilder();
        for (int i = 0; i < interfaces.Count; i++)
            if (lowered.Contains(interfaces[i].Name) && countedInterfaces.Contains(interfaces[i].Name) != interfaces[i].Counted)
            {
                interfaces[i] = interfaces[i] with { Counted = !interfaces[i].Counted };
                changed = true;
            }
        return new NlibJoinPart(name, changed ? code with { Interfaces = interfaces.ToImmutable() } : code);
    }
}
