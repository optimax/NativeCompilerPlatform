// The C# frontend's lowering of a module's trees (CSharpFrontend.cs): each tree's members, the lowered trees, and the
// entry point's tasks.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend
{
    /// <summary>
    /// One syntax tree's members lowered into what a module is made of (LowerMembers), with the enums its variables' debug types
    /// name listed there too (Lowering.t_enums, on the thread that lowers it), and the globals of constant bytes it makes
    /// (Lowering.t_data), each once among its LoweredTrees' globals (AddData).
    /// </summary>
    static void LowerTree(SemanticModel model, LoweredTrees into)
    {
        var enclosing = Lowering.t_enums;
        var enclosingData = Lowering.t_data;
        var data = new List<Global>();
        Lowering.t_enums = into.Enums;
        Lowering.t_data = data;
        try { LowerMembers(model, into); }
        finally
        {
            Lowering.t_enums = enclosing;
            Lowering.t_data = enclosingData;
        }
        foreach (var g in data) into.AddData(g);
    }

    /// <summary>
    /// One syntax tree's members lowered into what a module is made of (its definitions, functions, globals and static
    /// initialization), the native core definitions they use, and the lowering's diagnostics.
    /// </summary>
    static void LowerMembers(SemanticModel model, LoweredTrees into)
    {
        var tree = model.SyntaxTree;
        var (classes, structs, interfaces, functions, globals, initializers) = (into.Classes, into.Structs, into.Interfaces, into.Functions, into.Globals, into.Initializers);
        var (genericInitializers, globalOwners, typeInitializers, initializedTypes, core, diagnostics) =
            (into.GenericInitializers, into.GlobalOwners, into.TypeInitializers, into.InitializedTypes, into.Core, into.Diagnostics);
        // A class's or struct's static initialization, once, at its first part: the program runs it at its start.
        void Initialize(TypeDeclarationSyntax declaration)
        {
            if (model.GetDeclaredSymbol(declaration) is not { } type || type.DeclaringSyntaxReferences[0].Span != declaration.Span
                || type.DeclaringSyntaxReferences[0].SyntaxTree != declaration.SyntaxTree) return;
            var lowering = new Lowering(model, diagnostics, core);
            if (lowering.StaticInitializer(type, declaration) is { } initializer)
            {
                functions.Add(initializer);
                functions.AddRange(lowering.LiftedFunctions);
                if (initializer.TypeParameters.IsEmpty) initializers.Add(initializer.Name);
                else genericInitializers[Lowering.ClassName(type)] = initializer.Name;
                typeInitializers[Lowering.ClassName(type)] = initializer.Name;
                initializedTypes.Add(InitializedType.Of(type));
            }
        }
        // A function, with the local functions lifted out of it (TO-DO "M7: Local Functions").
        void Lower(Func<Lowering, Function?> lower)
        {
            var lowering = new Lowering(model, diagnostics, core);
            if (lower(lowering) is not { } function) return;
            functions.Add(function);
            functions.AddRange(lowering.LiftedFunctions);
            structs.AddRange(lowering.ClosureStructs);
            classes.AddRange(lowering.IteratorClasses);
        }
        foreach (var node in tree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>())
        {
            // The members of a type refused below are not visited one by one.
            // A type nested in an interface is a type of its own (TO-DO "M6: Binder: Refusals V").
            if (node.Parent is TypeDeclarationSyntax and not (ClassDeclarationSyntax or StructDeclarationSyntax or ExtensionBlockDeclarationSyntax or RecordDeclarationSyntax)
                && !(node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax && node.Parent is InterfaceDeclarationSyntax)) continue;
            // A member the frontend fails on is reported, and the others are still lowered.
            try
            {
                switch (node)
                {
                    case BaseNamespaceDeclarationSyntax:
                        break;
                    case ExtensionBlockDeclarationSyntax:
                        // C# 14's extension block: its members are visited one by one, static ones as static methods,
                        // instance methods and properties as static functions of the receiver and their parameters (TO-DO "M6: Binder: Refusals V").
                        break;
                    case MemberDeclarationSyntax extensionMember when node.Parent is ExtensionBlockDeclarationSyntax
                        && model.GetDeclaredSymbol(extensionMember) is { IsStatic: false } && extensionMember is not (MethodDeclarationSyntax or PropertyDeclarationSyntax):
                        diagnostics.Add(Unsupported(node, "an instance extension member"));
                        break;
                    case EnumDeclarationSyntax or EnumMemberDeclarationSyntax:
                        // An enum is its underlying primitive and its members are constants: nothing to define.
                        break;
                    case StructDeclarationSyntax st:
                    {
                        // Its functions too: .NET's ValueType comparison where it needs one (ValueTypeEquality).
                        var structLowering = new Lowering(model, diagnostics, core);
                        if (structLowering.Struct(st) is { } structDef)
                        {
                            structs.Add(structDef);
                            functions.AddRange(structLowering.LiftedFunctions);
                        }
                        Initialize(st);
                        if (st.ParameterList is not null) Lower(lowering => lowering.PrimaryConstructor(st));
                        break;
                    }
                    case RecordDeclarationSyntax record when Lowering.IsRecordStruct(record):
                        // A record struct (TO-DO "M6: Binder: Record Structs"): a struct, whose primary constructor stores its
                        // positional properties, with the members C# synthesizes for it (RecordMember), lowered once.
                        if (new Lowering(model, diagnostics, core).Struct(record) is { } recordDef)
                        {
                            structs.Add(recordDef);
                            foreach (var synthesized in Lowering.RecordMembers(model.GetDeclaredSymbol(record)!))
                                Lower(lowering => lowering.RecordMember(record, synthesized));
                        }
                        Initialize(record);
                        if (record.ParameterList is not null) Lower(lowering => lowering.PrimaryConstructor(record));
                        break;
                    case RecordDeclarationSyntax recordClass:
                        // A record class (TO-DO "Self-Hosting: Record Classes"): a class, whose primary constructor stores its
                        // positional properties, with the members C# synthesizes for it (RecordClassMember), its copy
                        // constructor and the clone method behind `with` among them, lowered once.
                        Initialize(recordClass);
                        var recordLowering = new Lowering(model, diagnostics, core);
                        if (recordLowering.Class(recordClass) is { } recordClassDef)
                        {
                            classes.Add(recordClassDef);
                            functions.AddRange(recordLowering.LiftedFunctions);
                            foreach (var synthesized in Lowering.RecordClassMembers(model.GetDeclaredSymbol(recordClass)!))
                                Lower(lowering => lowering.RecordClassMember(recordClass, synthesized));
                        }
                        if (recordClass.ParameterList is not null) Lower(lowering => lowering.PrimaryConstructor(recordClass));
                        break;
                    case ClassDeclarationSyntax c:
                    {
                        Initialize(c);
                        // Its functions too: its adapters to default interface members (DefaultAdapter).
                        var classLowering = new Lowering(model, diagnostics, core);
                        if (classLowering.Class(c) is { } def)
                        {
                            classes.Add(def);
                            functions.AddRange(classLowering.LiftedFunctions);
                            if (model.GetDeclaredSymbol(c)!.InstanceConstructors.All(k => k.IsImplicitlyDeclared)
                                && new Lowering(model, diagnostics, core).ImplicitConstructor(c) is { } implicitConstructor)
                                functions.Add(implicitConstructor);
                            // Its copy, where it derives from a class that calls MemberwiseClone (TO-DO "M6: Binder: MemberwiseClone").
                            if (new Lowering(model, diagnostics, core).MemberwiseCopy(c) is { } copy) functions.Add(copy);
                            // Its virtual constructors' functions: its overrides of those of its ancestors, of another language's unit (the
                            // object model's part 3) or C#'s, and those its [VirtualConstructor] constructors introduce (part 4).
                            functions.AddRange(new Lowering(model, diagnostics, core).VirtualConstructors(c));
                        }
                        // A primary constructor, by whichever part of a partial class declares it, as a struct's.
                        if (c.ParameterList is not null) Lower(lowering => lowering.PrimaryConstructor(c));
                        break;
                    }
                    case InterfaceDeclarationSyntax i:
                        if (new Lowering(model, diagnostics, core).Interface(i) is var (definition, slots) && definition is not null)
                        {
                            interfaces.Add(definition);
                            functions.AddRange(slots);
                        }
                        break;
                    case MethodDeclarationSyntax or PropertyDeclarationSyntax when model.GetDeclaredSymbol(node) is { } explicitMember && Lowering.ExplicitOutsideNative(explicitMember):
                        // An explicit implementation of a .NET interface that is not native (IEnumerator.Reset):
                        // nothing natively can call it.
                        break;
                    case MethodDeclarationSyntax or OperatorDeclarationSyntax or ConversionOperatorDeclarationSyntax:
                        // A user-defined operator or conversion is a static method that C# calls by its operator.
                        Lower(lowering => lowering.Method((BaseMethodDeclarationSyntax)node));
                        break;
                    case ConstructorDeclarationSyntax k:
                        Lower(lowering => lowering.Constructor(k));
                        break;
                    case DestructorDeclarationSyntax d:
                        Lower(lowering => lowering.Destructor(d));
                        break;
                    case FieldDeclarationSyntax f:
                        // Instance fields belong to their class; constants need no storage; static fields are globals.
                        if (f.Modifiers.Any(SyntaxKind.StaticKeyword) && !f.Modifiers.Any(SyntaxKind.ConstKeyword))
                            foreach (var global in new Lowering(model, diagnostics, core).StaticFields(f))
                            {
                                globals.Add(global);
                                if (model.GetDeclaredSymbol(f.Declaration.Variables[0]) is IFieldSymbol { ContainingType: var fieldOwner })
                                    globalOwners[global.Name] = Lowering.ClassName(fieldOwner);
                            }
                        break;
                    case DelegateDeclarationSyntax:
                        // A delegate type is its signature (DelegateType); declaring one defines nothing.
                        break;
                    case GlobalStatementSyntax { Parent: CompilationUnitSyntax unit } global:
                        // Top-level statements are one function, the entry point C# makes of them, lowered at the first.
                        if (unit.Members.OfType<GlobalStatementSyntax>().First() == global) Lower(lowering => lowering.TopLevelMain(unit));
                        break;
                    case EventFieldDeclarationSyntax eventField:
                        // A field-like event is its delegate field, which its class has (TO-DO "M6: Expressions II"); a static
                        // one's is a global, as a static field's (TO-DO "Native C#: Gaps in Everyday C#", item 4).
                        if (eventField.Modifiers.Any(SyntaxKind.StaticKeyword))
                        {
                            foreach (var global in new Lowering(model, diagnostics, core).StaticEvents(eventField))
                            {
                                globals.Add(global);
                                if (model.GetDeclaredSymbol(eventField.Declaration.Variables[0]) is IEventSymbol { ContainingType: var eventOwner })
                                    globalOwners[global.Name] = Lowering.ClassName(eventOwner);
                            }
                            foreach (var variable in eventField.Declaration.Variables)
                                if (model.GetDeclaredSymbol(variable) is IEventSymbol { ContainingType.TypeKind: TypeKind.Class, AddMethod: { } add, RemoveMethod: { } remove } staticFieldLike)
                                    foreach (var accessor in new[] { add, remove })
                                        Lower(lowering => lowering.FieldLikeAccessor(staticFieldLike, accessor, variable));
                        }
                        // A class's instance one has its add and remove accessors too, which an interface's slot, an override and
                        // a subscription through the accessors call (TO-DO "Native C#: Events With Their Own Accessors").
                        else
                            foreach (var variable in eventField.Declaration.Variables)
                                if (model.GetDeclaredSymbol(variable) is IEventSymbol { ContainingType.TypeKind: TypeKind.Class, AddMethod: { } add, RemoveMethod: { } remove } fieldLike)
                                    foreach (var accessor in new[] { add, remove })
                                        Lower(lowering => lowering.FieldLikeAccessor(fieldLike, accessor, variable));
                        break;
                    case EventDeclarationSyntax eventDeclaration:
                        // An event with its own add and remove accessors (TO-DO "Native C#: Events With Their Own Accessors"): each a function, as a property's accessors are.
                        foreach (var accessor in new Lowering(model, diagnostics, core).Event(eventDeclaration))
                            Lower(lowering => lowering.Accessor(eventDeclaration, accessor));
                        break;
                    case IndexerDeclarationSyntax indexer:
                        // An indexer's accessors are functions with its index parameters (get_Item, set_Item).
                        foreach (var accessor in new Lowering(model, diagnostics, core).Indexer(indexer))
                            Lower(lowering => lowering.Accessor(indexer, accessor));
                        break;
                    case PropertyDeclarationSyntax p:
                        // Each accessor is a function, lowered with locals of its own.
                        var (accessors, backing) = new Lowering(model, diagnostics, core).Property(p);
                        foreach (var accessor in accessors)
                            Lower(lowering => lowering.Accessor(p, accessor));
                        if (backing is not null)
                        {
                            globals.Add(backing);
                            if (model.GetDeclaredSymbol(p) is { ContainingType: var propertyOwner }) globalOwners[backing.Name] = Lowering.ClassName(propertyOwner);
                        }
                        break;
                    default:
                        diagnostics.Add(Unsupported(node, "this kind of type or member"));
                        break;
                }
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                diagnostics.Add(new("NC0002", Severity.Error, $"the frontend failed on this member: {e.GetType().Name}: {e.Message}", Span(node.GetLocation())));
            }
        }
    }

    /// <summary>What lowering syntax trees gives, merged into a module: definitions, functions, globals, static initialization, the core definitions used, diagnostics.</summary>
    sealed class LoweredTrees
    {
        public readonly ImmutableArray<ClassDef>.Builder Classes = ImmutableArray.CreateBuilder<ClassDef>();
        public readonly ImmutableArray<StructDef>.Builder Structs = ImmutableArray.CreateBuilder<StructDef>();
        public readonly ImmutableArray<InterfaceDef>.Builder Interfaces = ImmutableArray.CreateBuilder<InterfaceDef>();
        public readonly ImmutableArray<Function>.Builder Functions = ImmutableArray.CreateBuilder<Function>();
        public readonly ImmutableArray<Global>.Builder Globals = ImmutableArray.CreateBuilder<Global>();
        /// <summary>Static initialization, in source order.</summary>
        public readonly ImmutableArray<string>.Builder Initializers = ImmutableArray.CreateBuilder<string>();
        /// <summary>A generic type's initializer, by the type's name.</summary>
        public readonly Dictionary<string, string> GenericInitializers = new(StringComparer.Ordinal);
        /// <summary>A static field's type, by the global's name.</summary>
        public readonly Dictionary<string, string> GlobalOwners = new(StringComparer.Ordinal);
        /// <summary>A non-generic type's initializer, by the type's name.</summary>
        public readonly Dictionary<string, string> TypeInitializers = new(StringComparer.Ordinal);
        public readonly List<InitializedType> InitializedTypes = [];
        /// <summary>The native core classes used (NativeCore.For), and the anonymous types made.</summary>
        public readonly HashSet<string> Core = new(StringComparer.Ordinal);
        /// <summary>Whether the trees make a Thread (MakesThreads), which a module's lowering carries to the build that joins it.</summary>
        public bool MakesThreads { get; set; }
        /// <summary>The enums the variables' debug types name, by their names (Lowering.t_enums while a tree is lowered), which the module lists.</summary>
        public readonly Dictionary<string, EnumDef> Enums = new(StringComparer.Ordinal);
        public readonly ImmutableArray<FrontendDiagnostic>.Builder Diagnostics = ImmutableArray.CreateBuilder<FrontendDiagnostic>();
        /// <summary>The trees' C# errors.</summary>
        public ImmutableArray<FrontendDiagnostic> Errors { get; init; } = [];

        // The names of the globals of constant bytes among Globals (AddData), made at the first.
        HashSet<string>? _dataNames;

        /// <summary>
        /// A global of constant bytes, named by its content (Lowering.ConstantData), once: two trees' tables of one content are one
        /// global (Documents/architecture/core-math-library-v1-draft.md, section 5.5).
        /// </summary>
        public void AddData(Global g)
        {
            if (_dataNames is null)
            {
                _dataNames = new(StringComparer.Ordinal);
                foreach (var known in Globals) if (known.HasData) _dataNames.Add(known.Name);
            }
            if (_dataNames.Add(g.Name)) Globals.Add(g);
        }

        /// <summary>Another's lowering after this one's, as its trees come after these.</summary>
        public void Add(LoweredTrees other)
        {
            Classes.AddRange(other.Classes);
            Structs.AddRange(other.Structs);
            Interfaces.AddRange(other.Interfaces);
            Functions.AddRange(other.Functions);
            foreach (var g in other.Globals)
                if (g.HasData) AddData(g);
                else Globals.Add(g);
            Initializers.AddRange(other.Initializers);
            foreach (var (name, initializer) in other.GenericInitializers) GenericInitializers[name] = initializer;
            foreach (var (name, owner) in other.GlobalOwners) GlobalOwners[name] = owner;
            foreach (var (name, initializer) in other.TypeInitializers) TypeInitializers[name] = initializer;
            InitializedTypes.AddRange(other.InitializedTypes);
            Core.UnionWith(other.Core);
            foreach (var (name, enumDef) in other.Enums) Enums.TryAdd(name, enumDef);
            Diagnostics.AddRange(other.Diagnostics);
        }
    }

    /// <summary>A type with static initialization: its HNIR name, its static members' and constructors' functions, its type parameters.</summary>
    sealed record InitializedType(string Name, ImmutableArray<string> StaticMembers, ImmutableArray<string> TypeParameters)
    {
        public static InitializedType Of(INamedTypeSymbol type) => new(Lowering.ClassName(type),
            [.. type.GetMembers().OfType<IMethodSymbol>().Where(m => m.IsStatic || m.MethodKind == MethodKind.Constructor).Select(NameOf)],
            [.. Lowering.AllTypeParameters(type).Select(p => p.Name)]);
    }

    /// <summary>The program's static Main that gives a Task or a Task&lt;int&gt; (C# 7.1's async Main), or null.</summary>
    static IMethodSymbol? TaskMain(IEnumerable<SemanticModel> models) =>
        models.SelectMany(model => model.SyntaxTree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
                .Where(m => m.Identifier.Text == "Main" && m.Modifiers.Any(SyntaxKind.StaticKeyword)).Select(m => model.GetDeclaredSymbol(m)))
            .OfType<IMethodSymbol>()
            .FirstOrDefault(m => m.ReturnType is INamedTypeSymbol { Name: "Task", ContainingNamespace: { Name: "Tasks", ContainingNamespace.Name: "Threading" } } task
                && (!task.IsGenericType || task.TypeArguments[0].SpecialType == SpecialType.System_Int32)
                && (m.Parameters.IsEmpty || m.Parameters is [{ Type: IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_String } }]));

    /// <summary>Whether any of the functions calls the one named, through HNIR's walk of their bodies (Nodes.AddChildren), on a stack of its own.</summary>
    static bool Calls(IEnumerable<Function> functions, string callee)
    {
        var pending = new List<object>();
        var children = new List<object>();
        foreach (var function in functions)
        {
            pending.Add(function.Body);
            while (pending.Count > 0)
            {
                var node = pending[^1];
                pending.RemoveAt(pending.Count - 1);
                if (node is Call call && call.Function == callee) return true;
                children.Clear();
                Nodes.AddChildren(node, children);
                pending.AddRange(children);
            }
        }
        return false;
    }

    /// <summary>Whether the program makes a Thread (TO-DO "Async and Await"): only a Thread can be a foreground one, which keeps the program.</summary>
    static bool MakesThreads(IEnumerable<SemanticModel> models) =>
        models.Any(model => model.SyntaxTree.GetRoot().DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>()
            .Any(creation => model.GetTypeInfo(creation).Type?.ToDisplayString() == "System.Threading.Thread"));
}
