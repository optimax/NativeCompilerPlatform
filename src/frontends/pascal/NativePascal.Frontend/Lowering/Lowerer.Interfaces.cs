// Interfaces (TO-DO-PAS "Native Pascal: Interfaces"). An interface is an HNIR interface (Unit.Name), its parent its base
// (IInterface every other's), counted, its references retained and released through IInterface's _AddRef and _Release
// (InterfaceDef.Retain and Release): the lifetime lowering retains and releases them where it does strings (locals,
// parameters, results, fields, arrays, records), and the backend calls the object's own _AddRef and _Release through
// its table, so that the object's count (TInterfacedObject's) decides when it is destroyed, as Delphi's does. Its
// methods are abstract functions of the interface, called through the reference. A class lists the interfaces it
// declares (ClassDef.Interfaces), and for those and its ancestors' each method's implementation, as Delphi binds it:
// a method resolution clause's (procedure IFoo.Bar = Baz), or the method of the name and parameters found from the
// class that declares the interface up; a virtual one is called through the object's class, a static one through an
// instance function of its own ($intf.M), which HNIR's tables call. An interface type used as a TGUID is its GUID (its
// InterfaceDef.Guid too); GetInterface finds an interface by its GUID in the interface tables of the object's class and its
// ancestors, the nearest first (get-interface, HNIR's ClassHandleCall(GetInterface); Documents/architecture/
// object-model-v1-draft.md, section 4.7): each class's those it lists itself that have a GUID, then those it delegates to a
// property of an interface type (Lowerer.Delegation.cs). Untyped var and out parameters (QueryInterface's Obj) are the
// addresses of their arguments.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    readonly Dictionary<TypeSymbol, string> interfaceNames = [];
    readonly List<InterfaceDef> interfaceDefs = [];
    /// <summary>The interfaces' methods' functions by name, which the thunks take their signatures from.</summary>
    readonly Dictionary<string, Function> interfaceMethods = new(StringComparer.Ordinal);
    sealed record InterfaceThunk(string Name, string Owner, string Target, bool Virtual, string MethodKey, string MethodName,
        ImmutableArray<HType> InterfaceTypeArguments, ImmutableArray<TypeParameterDef> MethodTypeParameters, ImmutableArray<HType> TypeArguments);

    /// <summary>
    /// The thunks to write once every function is lowered: their name, the class, the method's function, whether it is called
    /// virtually (a virtual method's for a COM method whose function differs from its, Lowerer.Com.cs, or an in-place mismatch),
    /// the interface method key, its definition function name, the interface's type arguments, the method's own type parameters,
    /// and the type arguments its call names where the target function is a template's (Lowerer.Templates.cs).
    /// </summary>
    readonly List<InterfaceThunk> thunks = [];
    readonly HashSet<string> thunkNames = new(StringComparer.Ordinal);
    /// <summary>The interfaces with a GUID, each with its GUID (InterfaceGuid, GuidOf).</summary>
    readonly List<(string Name, Guid Guid)> guids = [];

    static bool IsInterfaceType(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Interface;

    /// <summary>The interface a method or property belongs to; null for any other symbol.</summary>
    static TypeSymbol? InterfaceOwner(Symbol symbol) => symbol.Container is TypeSymbol { TypeKind: TypeKind.Interface } owner ? owner : null;

    /// <summary>An interface's HNIR InterfaceType, with its generic type arguments where constructed (a C# or Pascal template generic interface).</summary>
    InterfaceType InterfaceTypeOf(TypeSymbol type, SyntaxNode? at) =>
        CSharpInterfaceType(TypeRelations.Root(type), at) ?? InterfaceTemplateInstance(TypeRelations.Root(type), at) ?? new InterfaceType(InterfaceOf(type, at));

    /// <summary>An interface's HNIR interface, defined when first named (its parent's first).</summary>
    string InterfaceOf(TypeSymbol type, SyntaxNode? at)
    {
        var root = TypeRelations.Root(type);
        if (interfaceNames.TryGetValue(root, out var name)) return name;
        // A C# interface: its library's code's, never defined here, counted by HNIR's rule (Lowerer.CSharp.cs).
        if (CSharpInterface(root) is { } csharp) return csharp;
        // A generic interface whose definition is a template: its template's InterfaceDef (Lowerer.InterfaceTemplates.cs).
        if (InterfaceTemplateInstance(root, at) is { } templateInstance) return templateInstance.Name;
        // A dispinterface: System's IDispatch, whose reference it is, as Delphi's (TO-DO-PAS "Native Pascal: A Dispinterface
        // Field Lowered"); its methods, which Delphi calls through IDispatch's Invoke, are refused (InterfaceCall).
        if (TypeLayout.IsDispinterface(root) && SystemType("IDispatch") is { } dispatch && TypeRelations.Root(dispatch) != root)
            return interfaceNames[root] = InterfaceOf(dispatch, at);
        name = ModuleName(root);
        interfaceNames[root] = name;
        if (IsComInterface(root)) return ComInterfaceOf(root, name, at);
        ImmutableArray<InterfaceType> bases = InterfaceParent(root) is { } parent ? [InterfaceTypeOf(parent, at)] : [];
        var methods = ImmutableArray.CreateBuilder<string>();
        // A generic method's instances are added as they are named (Lowerer.Generics.cs). A reference to type's is its Invoke,
        // its parent IInterface, Delphi's interface of the type, which a class that lists the type implements (TO-DO-PAS "Native
        // Pascal: A Class Implementing a Reference-to Type Given to It").
        foreach (var symbol in TypeRelations.InterfaceMembers(root))
            if (symbol is RoutineSymbol { Arity: 0 } method) methods.Add(InterfaceMethod(method, name));
        var guid = GuidOf(root);
        if (guid is { } parsed) guids.Add((name, parsed));
        var counting = IInterfaceType;
        // System's _IComIInterface, by which the compiler takes a COM reference's table as an IInterface, is not counted: its
        // references are stored and read without counting, and the IInterface they convert to is counted (Lowerer.Com.cs' ComView).
        bool uncounted = root.Name == "_IComIInterface" && SystemType("_IComIInterface") is { } comIInterface && TypeRelations.Root(comIInterface) == root;
        interfaceDefs.Add(new InterfaceDef(name, methods.ToImmutable())
        {
            Bases = bases,
            Counted = !uncounted,
            Retain = uncounted ? null : InterfaceMethodName(counting, "_AddRef"),
            Release = uncounted ? null : InterfaceMethodName(counting, "_Release"),
            // Its GUID, by which GetInterface and Supports find it in any language's object, in its class's descriptor (InterfaceDef.Guid,
            // HNIR's ClassHandleCall GetInterface; Documents/architecture/object-model-v1-draft.md, section 4.8).
            Guid = guid is { } declared ? GuidText(declared) : null,
        });
        return name;
    }

    /// <summary>A GUID as the registry writes it, as InterfaceDef.ComId, InterfaceDef.Guid and NlibType.Guid take it: "00000000-0000-0000-C000-000000000046".</summary>
    static string GuidText(Guid guid) => guid.ToString("D").ToUpperInvariant();

    /// <summary>An interface's parent, IInterface for a reference to type's (InterfaceOf); null for IInterface.</summary>
    TypeSymbol? InterfaceParent(TypeSymbol declaring) =>
        IsReferenceType(declaring) ? TypeRelations.Root(IInterfaceType) : declaring.BaseType is { } parent ? TypeRelations.Root(parent) : null;

    /// <summary>The System unit's IInterface, whose _AddRef and _Release count an interface's references.</summary>
    TypeSymbol IInterfaceType
    {
        get
        {
            foreach (var symbol in compilation.System.Interface.Find("IInterface") ?? [])
                if (symbol is TypeSymbol { TypeKind: TypeKind.Interface } type) return type;
            throw new InvalidOperationException("the System unit has no IInterface");
        }
    }

    /// <summary>The function of an interface's method of the name, its interface defined.</summary>
    string InterfaceMethodName(TypeSymbol type, string name)
    {
        InterfaceOf(type, null);
        foreach (var symbol in TypeRelations.Root(type).Members?.Find(name) ?? [])
            if (symbol is RoutineSymbol method) return functionNames[method];
        throw new InvalidOperationException(type.Name + " has no " + name);
    }

    /// <summary>An interface's method: an abstract function of the interface whose receiver is a reference to it.</summary>
    string InterfaceMethod(RoutineSymbol method, string interfaceName)
    {
        var name = ModuleName(method);
        functionNames[method] = name;
        var function = InterfaceSignature(method, name, interfaceName);
        functions.Add(function);
        interfaceMethods[name] = function;
        return name;
    }

    /// <summary>
    /// An interface's method's function of a name: abstract, its receiver a reference to the interface, its parameters and result
    /// as their types lower; not added to the module (InterfaceMethod adds a Pascal interface's, and Lowerer.CSharp.cs'
    /// CSharpInterfaceMethod keeps a C# one's for its thunks).
    /// </summary>
    Function InterfaceSignature(RoutineSymbol method, string name, string interfaceName) =>
        InterfaceSignature(method, name, new InterfaceType(interfaceName));

    Function InterfaceSignature(RoutineSymbol method, string name, InterfaceType interfaceType, bool inPlaceTemplate = false,
        ImmutableArray<TypeParameterDef> typeParameters = default)
    {
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        parameters.Add(new Parameter("Self", interfaceType));
        foreach (var parameter in method.Parameters)
        {
            var at = parameter.Declaration ?? method.Declaration;
            if (parameter.Type is null)
            {
                parameters.Add(new Parameter(parameter.Name, BytePointer));
                continue;
            }
            var type = Lower(parameter.Type, at);
            // Var and out ones by reference, and those Delphi passes as the caller's variable (Lowerer.ConstReferences.cs), a
            // reference to type's Invoke's too; a template interface method's const X: T in place where in memory (Lowerer.InterfaceTemplates.cs).
            bool inPlace = inPlaceTemplate && InPlaceKind(parameter);
            parameters.Add(new Parameter(parameter.Name, type)
            {
                ByRef = parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || !inPlace && PassedByReferenceAsDeclared(parameter),
                InPlaceWhereInMemory = inPlace,
            });
            if (IsOpenArray(parameter.Type) || IsOpenString(parameter)) parameters.Add(new Parameter(parameter.Name + "$high", HType.I32));
        }
        var returns = method.ReturnType is { } returnType ? Lower(returnType, method.Declaration) : HType.Void;
        return new Function(name, FunctionKind.Virtual, interfaceType.Name, parameters.ToImmutable(), returns, [], H.Block.Of())
        {
            IsAbstract = true,
            TypeParameters = typeParameters.IsDefault ? [] : typeParameters,
            Span = SpanOf(method.Declaration),
        };
    }

    /// <summary>
    /// A class's interfaces and their methods' implementations, its ancestors' included, as Delphi binds them: from the
    /// nearest class that lists the interface, a method resolution clause's or the method of the name and parameters
    /// found from that class up. The interfaces the classes implement themselves come first, so that IInterface's methods
    /// are the class's own where it lists IInterface; then those delegated to a property of a class type, each method the
    /// class's own where it has one (its clause for the interface, or the method of the name from it up), else the
    /// delegate's, as dcc64 37.0 takes them (Lowerer.Delegation.cs). One delegated to a property of an interface type is the
    /// property's reference, which the class does not implement (where an ancestor lists it, HNIR's class implements it
    /// as the ancestor does, but conversions and queries take the property's). Each of Delphi's tables takes its listed
    /// interface's methods, its ancestors' included, by that interface's own clauses or by name (TO-DO-PAS "Native Pascal:
    /// Method Resolution Clauses of an Interface and Its Descendant"): a method's own implementation is the first listed
    /// interface's that has it, and each listed interface whose table takes another routine, or the delegate's through
    /// another property, has its own, via that interface (HNIR's Implementation.Via; TO-DO-PAS "Platform: An Interface's
    /// Base Methods Implemented per Derived Interface"), which the interface's table and its ancestors' tables within it
    /// take, so that a reference to it converted to an ancestor keeps its routines. IInterface's _AddRef and _Release are each
    /// table's own too, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Tables That Count or Ask by Their Own Methods"): a listed
    /// interface's table, a COM interface's too, that takes another pair counts by it, via that interface, which the platform's
    /// tables take for their counting (so a TInterfacedObject's descendant with its own pair that lists IFoo counts IFoo by it,
    /// and the IInterface its ancestor lists by TInterfacedObject's). A COM interface's table takes no other method of its own:
    /// a class whose COM interface would take another routine for one is refused (TO-DO-PAS "Native Pascal: NP0001 for Listed
    /// Interfaces That Resolve an Inherited Method Apart"), at the class's clause for it where it has one. IInterface's
    /// QueryInterface is each table's own, as Delphi's (TO-DO-PAS "Native Pascal: A Class's Own QueryInterface Asked Through
    /// Its Interfaces"): a Native Pascal interface's table, IInterface's too, takes the routine of its listed interface via it
    /// where it differs, as any method's; the COM interfaces' tables ask their query (Lowerer.Com.cs' WithComQuery), whose Ask
    /// is the first COM interface's routine. The first COM interface's IInterface methods, where they are not the methods' own
    /// implementations, are given as ComUnknown, which the query's Ask (QueryInterface's) and System's _IComIInterface's table
    /// take; each COM interface the class implements itself whose table takes another routine for one of them is given as a
    /// ComTable, for a query of its own and the IInterface the compiler's questions of a reference to it take (TO-DO-PAS
    /// "Native Pascal: A COM Reference's Own Questions Asked Through Its Table"). Each Native Pascal interface the class
    /// implements itself, IInterface too, is given with the COM table whose IInterface methods its table takes (ComUnknowns:
    /// the first COM interface's, another's, or one made for them where none takes them, SynthesizedComInterface), whose
    /// pointer Windows is given for a reference to it (TO-DO-PAS "Native Pascal: An IInterface Given to Windows as the Pointer
    /// It Holds"; Lowerer.Com.cs' ComUnknownArgument).
    /// </summary>
    (ImmutableArray<string> Interfaces, ImmutableArray<InterfaceType> ConstructedInterfaces, ImmutableArray<Implementation> Implementations,
        ImmutableArray<Implementation> ComUnknown, ImmutableArray<ComTable> ComTables, ImmutableArray<ComUnknownTable> ComUnknowns) ImplementationsOf(TypeSymbol root, SyntaxNode? at)
    {
        var rootDelegations = DelegationsOf(root, at);
        var ownBuilder = ImmutableArray.CreateBuilder<string>();
        var ownSeen = new HashSet<string>(StringComparer.Ordinal);
        var constructedBuilder = ImmutableArray.CreateBuilder<InterfaceType>();
        var constructedSeen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var listed in root.Interfaces.Select(TypeRelations.Root).Where(listed => !rootDelegations.Any(d => !d.ByClass && d.Interface == listed)))
        {
            var ifaceType = InterfaceTypeOf(listed, at);
            if (!ifaceType.TypeArguments.IsEmpty)
            {
                if (constructedSeen.Add(ifaceType.ToString())) constructedBuilder.Add(ifaceType);
            }
            else if (ownSeen.Add(ifaceType.Name))
                ownBuilder.Add(ifaceType.Name);
        }
        var own = ownBuilder.ToImmutable();
        var constructed = constructedBuilder.ToImmutable();
        // Each interface from the nearest class that implements it, itself or by a property of a class type.
        var nearest = new Dictionary<TypeSymbol, (TypeSymbol Lister, Delegation? Delegation)>();
        var order = new List<TypeSymbol>();
        for (var lister = root; lister is not null; lister = lister.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
            foreach (var listed in lister.Interfaces.Select(TypeRelations.Root))
            {
                var delegation = DelegationsOf(lister, at).FirstOrDefault(d => d.Interface == listed);
                if (delegation is not { ByClass: false } && nearest.TryAdd(listed, (lister, delegation))) order.Add(listed);
            }
        var implementations = ImmutableArray.CreateBuilder<Implementation>();
        var done = new HashSet<string>(StringComparer.Ordinal);
        // Each method's own implementation, for the first interface the class or an ancestor implements itself that has it.
        // A delegated interface's method is its delegate's (Via, the property) where the class has none of its own.
        var first = new Dictionary<string, (TypeSymbol Listed, TypeSymbol Lister, RoutineSymbol Implementing, PropertySymbol? Via)>(StringComparer.Ordinal);
        // The routines the first COM interface's table takes for IInterface's methods, and their functions where they are not the methods' own.
        var comFirst = new Dictionary<string, (TypeSymbol Listed, TypeSymbol Lister, RoutineSymbol Implementing, PropertySymbol? Via)>(StringComparer.Ordinal);
        var comUnknown = ImmutableArray.CreateBuilder<Implementation>();
        // The routines each COM interface the class implements itself takes for IInterface's methods, the first COM interface's first.
        var comTables = new List<(TypeSymbol Listed, List<(RoutineSymbol Method, RoutineSymbol Taken)> Routines)>();
        // The routines each Native Pascal interface the class implements itself takes for IInterface's methods, with the class that lists it.
        var pascalTables = new List<(TypeSymbol Listed, TypeSymbol Lister, List<(RoutineSymbol Method, RoutineSymbol Taken)> Routines)>();
        var iinterface = TypeRelations.Root(IInterfaceType);
        foreach (bool delegated in (bool[])[false, true])
            foreach (var listed in order)
            {
                var (lister, delegation) = nearest[listed];
                if ((delegation is not null) != delegated) continue;
                for (TypeSymbol? declaring = listed; declaring is not null; declaring = InterfaceParent(declaring))
                {
                    var declaringType = InterfaceTypeOf(declaring, at);
                    var ifaceArgs = declaringType.TypeArguments;
                    foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                    {
                        if (symbol is not RoutineSymbol { Arity: 0 } method) continue;
                        var name = FunctionOf(method);
                        var key = ifaceArgs.IsEmpty ? name : name + Generic.Display(ifaceArgs);
                        // The routine the listed interface's own table takes: its clause for the interface, or the method of the name.
                        var forListed = ImplementingMethod(lister, listed, declaring, method, strict: true);
                        PropertySymbol? via = null;
                        if (forListed is null && delegation is not null)
                        {
                            forListed = ImplementingMethod(DelegateClass(delegation), listed, declaring, method);
                            via = delegation.Property;
                        }
                        if (done.Add(key))
                        {
                            // The class's own method first, then the delegate's, as Delphi takes them (TO-DO-PAS "Native Pascal: Interfaces
                            // Delegated to a Property Compared for the Refusal of Methods Resolved Apart").
                            if (ImplementingMethod(lister, listed, declaring, method) is { } implementing)
                            {
                                implementations.Add(new Implementation(name, ImplementingFunction(root, implementing, method, key, ifaceArgs)) { InterfaceTypeArguments = ifaceArgs });
                                first[key] = (listed, lister, implementing, null);
                            }
                            else if (delegation is not null && ImplementingMethod(DelegateClass(delegation), listed, declaring, method) is { } byDelegate)
                            {
                                implementations.Add(new Implementation(name, DelegateFunction(lister, delegation, byDelegate, method, key, ifaceArgs)) { InterfaceTypeArguments = ifaceArgs });
                                first[key] = (listed, lister, byDelegate, delegation.Property);
                            }
                            else
                            {
                                Refuse(lister.Declaration ?? at, $"{lister.Name} without an implementation of {declaring.Name}.{method.Name}");
                                continue;
                            }
                        }
                        // IInterface's methods of a COM interface the class implements itself: noted for its table, the first COM
                        // interface's for the others' to be compared with (ComTables; their _AddRef and _Release, as every table's, are
                        // also compared with the methods' own, for the platform's counting).
                        bool query = declaring == iinterface && method.Name.Equals("QueryInterface", StringComparison.OrdinalIgnoreCase);
                        bool counting = declaring == iinterface && !query;
                        bool com = IsComInterface(listed);
                        bool asked = query && com && forListed is not null && via is null;
                        if (!com && declaring == iinterface && forListed is not null && via is null)
                        {
                            if (pascalTables.Count == 0 || pascalTables[^1].Listed != listed) pascalTables.Add((listed, lister, []));
                            pascalTables[^1].Routines.Add((method, forListed));
                        }
                        if (com && declaring == iinterface && forListed is not null && via is null)
                        {
                            if (comTables.Count == 0 || comTables[^1].Listed != listed) comTables.Add((listed, []));
                            comTables[^1].Routines.Add((method, forListed));
                            if (comFirst.TryAdd(name, (listed, lister, forListed, null)))
                            {
                                if (first.TryGetValue(name, out var itsOwn) && !(itsOwn.Via is null && SameImplementation(forListed, itsOwn.Implementing)))
                                    comUnknown.Add(new Implementation(name, ImplementingFunction(forListed, method)));
                                if (asked) continue;
                            }
                        }
                        if (!(asked ? comFirst : first).TryGetValue(asked ? name : key, out var earlier) || forListed is null
                            || SameImplementation(forListed, earlier.Implementing) && via == earlier.Via)
                            continue;
                        if (!com || counting)
                            implementations.Add(new Implementation(name, via is null ? ImplementingFunction(root, forListed, method, key, ifaceArgs) : DelegateFunction(lister, delegation!, forListed, method, key, ifaceArgs))
                            {
                                Via = InterfaceOf(listed, at),
                                InterfaceTypeArguments = ifaceArgs,
                            });
                        else if (!asked && (lister == root || earlier.Lister == root))
                        {
                            var clause = (lister == root ? ResolutionOf(root, listed, declaring, method, strict: true) : null)
                                ?? (earlier.Lister == root ? ResolutionOf(root, earlier.Listed, declaring, method, strict: true) : null);
                            Refuse(clause ?? root.Declaration ?? at, $"{root.Name}'s {declaring.Name}.{method.Name} implemented by {Implementer(earlier.Implementing, earlier.Via)} for "
                                + $"{earlier.Listed.Name} and by {Implementer(forListed, via)} for {listed.Name}");
                            first.Remove(key);
                        }
                    }
                }
            }
        // The COM interfaces whose tables take another routine for one of IInterface's methods than the first COM interface's.
        var tables = ImmutableArray.CreateBuilder<ComTable>();
        bool AsFirst(RoutineSymbol method, RoutineSymbol taken) => comFirst.TryGetValue(functionNames[method], out var firsts) && SameImplementation(taken, firsts.Implementing);
        foreach (var (listed, routines) in comTables)
        {
            if (routines.All(r => AsFirst(r.Method, r.Taken))) continue;
            var unknown = routines.Select(r => new Implementation(functionNames[r.Method], ImplementingFunction(r.Taken, r.Method))).ToImmutableArray();
            var (queryMethod, queried) = routines.FirstOrDefault(r => r.Method.Name.Equals("QueryInterface", StringComparison.OrdinalIgnoreCase));
            var function = queried is null || AsFirst(queryMethod, queried) ? null : ImplementingFunction(queried, queryMethod);
            tables.Add(new ComTable(InterfaceOf(listed, at), unknown, function, function is not null && function == FunctionOf(queried!) && IsVirtualMethod(queried!)));
        }
        // Each Native Pascal interface's table, by the COM table that takes its IInterface methods: the first COM interface's,
        // another's, or one made for them (SynthesizedComInterface, a ComTable of its own, counted by them via it), whose pointer
        // an IInterface of that table given to Windows is, as dcc64 37.0 gives the pointer it holds (Lowerer.Com.cs'
        // ComUnknownArgument); the table GetInterface gives of one an ancestor lists, its own, too.
        var unknowns = ImmutableArray.CreateBuilder<ComUnknownTable>();
        if (comTables.Count > 0)
        {
            var firstCom = InterfaceOf(comTables[0].Listed, at);
            unknowns.Add(new ComUnknownTable(ComIInterface(), null, firstCom));
            static bool Same(List<(RoutineSymbol Method, RoutineSymbol Taken)> a, List<(RoutineSymbol Method, RoutineSymbol Taken)> b) =>
                a.Count == b.Count && a.All(x => b.Exists(y => y.Method == x.Method && SameImplementation(x.Taken, y.Taken)));
            var made = new List<(string Com, List<(RoutineSymbol Method, RoutineSymbol Taken)> Routines)>();
            foreach (var (listed, lister, routines) in pascalTables)
            {
                if (routines.Count != comTables[0].Routines.Count) continue;
                var family = InterfaceOf(listed, at);
                string com;
                if (routines.All(r => AsFirst(r.Method, r.Taken))) com = firstCom;
                else if (comTables.FindIndex(t => Same(t.Routines, routines)) is var found and >= 0) com = InterfaceOf(comTables[found].Listed, at);
                else if (made.FindIndex(m => Same(m.Routines, routines)) is var again and >= 0) com = made[again].Com;
                else
                {
                    com = SynthesizedComInterface(family);
                    made.Add((com, routines));
                    var (queryMethod, queried) = routines.FirstOrDefault(r => r.Method.Name.Equals("QueryInterface", StringComparison.OrdinalIgnoreCase));
                    var function = queried is null || AsFirst(queryMethod, queried) ? null : ImplementingFunction(queried, queryMethod);
                    tables.Add(new ComTable(com, routines.Select(r => new Implementation(functionNames[r.Method], ImplementingFunction(r.Taken, r.Method))).ToImmutableArray(),
                        function, function is not null && function == FunctionOf(queried!) && IsVirtualMethod(queried!)));
                    // Its _AddRef and _Release via it where they are not the methods' own, which the platform's table counts by.
                    foreach (var (method, taken) in routines)
                        if (method != queryMethod && !(first.TryGetValue(functionNames[method], out var itsOwn) && itsOwn.Via is null && SameImplementation(taken, itsOwn.Implementing)))
                            implementations.Add(new Implementation(functionNames[method], ImplementingFunction(taken, method)) { Via = com });
                }
                unknowns.Add(new ComUnknownTable(family, null, com));
                if (lister != root) unknowns.Add(new ComUnknownTable(family, ClassOf(lister, at), com));
            }
        }
        return (own, constructed, implementations.ToImmutable(), comUnknown.ToImmutable(), tables.ToImmutable(), unknowns.ToImmutable());
    }

    /// <summary>Whether two methods implement an interface's method alike: the same method, or virtual methods of one slot, which the object's class decides.</summary>
    static bool SameImplementation(RoutineSymbol a, RoutineSymbol b) => a == b || IsVirtualMethod(a) && IsVirtualMethod(b) && RootOf(a) == RootOf(b);

    /// <summary>
    /// The slots of the tables of the interfaces a class lists itself (HNIR's ClassDef.Slots), by their HNIR names, which
    /// interface `=` and `&lt;&gt;` compare beside the object (TO-DO-PAS "Native Pascal: A COM Reference Compared With Its
    /// IInterface as dcc64's"): dcc64 37.0 gives each interface a class lists a pointer into the object of its own, after its
    /// ancestors', which stay, but an interface that is an ancestor of another the class lists shares the pointer of the last
    /// listed such one, taken again where that one is itself an ancestor of another, IInterface too ((IInterface, ICom, ICom2,
    /// IPas) gives ICom ICom2's pointer and IInterface IPas's), but for an interface the class names in a method resolution
    /// clause, which shares with none (IBar.QueryInterface = BarQuery beside IBarEx: two pointers, even where the clause names
    /// the method of the name or IBarEx has the same clause), as its probes found. A slot is the position in the class's list
    /// of the interface whose pointer it is, after the interfaces its ancestors list, so that an object's tables share one only
    /// where dcc64's pointers are one.
    /// </summary>
    Dictionary<string, int> ListedSlots(TypeSymbol root, SyntaxNode? at)
    {
        var listed = root.Interfaces.Select(TypeRelations.Root).Distinct().ToList();
        int first = 1;
        for (var ancestor = root.BaseType; ancestor is not null; ancestor = TypeRelations.Root(ancestor).BaseType)
            first += TypeRelations.Root(ancestor).Interfaces.Count;
        var resolved = new HashSet<TypeSymbol>();
        var defs = root.PartDefinitions.Count > 0 ? root.PartDefinitions
            : (root.Definition ?? root.Declaration) is TypeDeclarationSyntax singleDef ? [singleDef] : (IReadOnlyList<TypeDeclarationSyntax>)[];
        foreach (var def in defs)
            if (def.Type is ClassTypeSyntax classType)
                foreach (var member in classType.Members)
                    if (member is MethodResolutionSyntax { InterfaceMethod: QualifiedNameSyntax qualified } && ListedNamed(root, NameText(qualified.Left)) is { } named)
                        resolved.Add(named);
        bool Derives(TypeSymbol derived, TypeSymbol based)
        {
            for (var parent = InterfaceParent(derived); parent is not null; parent = InterfaceParent(parent))
                if (parent == based) return true;
            return false;
        }
        var slots = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int k = 0; k < listed.Count; k++)
        {
            int index = k;
            for (int guard = 0; guard < listed.Count && !resolved.Contains(listed[index]); guard++)
            {
                var shared = listed[index];
                int last = listed.FindLastIndex(other => other != shared && !resolved.Contains(other) && Derives(other, shared));
                if (last < 0) break;
                index = last;
            }
            slots.TryAdd(InterfaceOf(listed[k], at), first + index);
        }
        return slots;
    }

    /// <summary>A class's slot for an interface (ClassDef.Slots): the one it names, else its nearest ancestor's; 0 where none names one.</summary>
    int InheritedSlot(string? className, string interfaceName)
    {
        for (var name = className; name is not null && classDefinitions.TryGetValue(name, out var definition); name = definition.Base)
            foreach (var slot in definition.Slots)
                if (slot.Interface == interfaceName) return slot.Slot;
        return 0;
    }

    /// <summary>A class's method as a message names it: its class's name and its own.</summary>
    static string MethodName(RoutineSymbol method) => ClassOwner(method) is { } owner ? owner.Name + "." + method.Name : method.Name;

    /// <summary>An interface method's implementation as a message names it: the method, and the property it is called through where it is a delegate's.</summary>
    static string Implementer(RoutineSymbol method, PropertySymbol? via) => via is null ? MethodName(method) : MethodName(method) + " through " + via.Name;

    /// <summary>
    /// The method of a class (lister) that implements an interface's method: its resolution clause's, or the method of the
    /// name and parameters from it up. A clause that names the listed interface (function IEnumerable&lt;string&gt;.GetEnumerator
    /// = GetEnumeratorString) is the method its name finds from that interface, not an ancestor interface's method of the name
    /// that it hides (IEnumerable.GetEnumerator), which the class implements by name, as Delphi's do (TO-DO-PAS "Native
    /// Pascal: System.IOUtils' Enumerating Listings"). The binder's E2291 check asks it too (Binder.InterfaceImplementations.cs).
    /// Strict, only a clause that names the listed interface, as Delphi's table for that interface takes it, not one that
    /// names the ancestor interface declaring the method (ImplementationsOf's refusal of listed interfaces apart). Its
    /// parameters and result may name NativeInt for the interface's Int64 (TypeRelations.SameOverload), one type to dcc64
    /// 37.0 on Win64, which a thunk converts (ImplementingFunction; TO-DO-PAS "Native Pascal: NativeInt as Int64 in Signatures").
    /// </summary>
    internal static RoutineSymbol? ImplementingMethod(TypeSymbol lister, TypeSymbol listed, TypeSymbol declaring, RoutineSymbol method, bool strict = false)
    {
        var name = (ResolutionOf(lister, listed, declaring, method, strict) is { } resolution ? NameText(resolution.Implementation) : null) ?? method.Name;
        for (var current = lister; current is not null; current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
            foreach (var symbol in current.Members?.Find(name) ?? [])
                if (symbol is RoutineSymbol { IsClassMethod: false, IsStatic: false } candidate && TypeRelations.SameOverload(candidate, method)) return candidate;
        return null;
    }

    /// <summary>The method a resolution clause of the class names for an interface's method (procedure IFoo.Run = DoRun), null where none does.</summary>
    internal static string? ResolvedName(TypeSymbol lister, TypeSymbol listed, TypeSymbol declaring, RoutineSymbol method) =>
        ResolutionOf(lister, listed, declaring, method) is { } resolution ? NameText(resolution.Implementation) : null;

    /// <summary>
    /// The resolution clause of the class for an interface's method, the last where several name it; null where none does.
    /// Strict, only one that names the listed interface. A clause naming an interface the class does not list itself counts
    /// for nothing, as in dcc64 37.0, which reports E2003 for it (Binder.InterfaceImplementations.cs).
    /// </summary>
    static MethodResolutionSyntax? ResolutionOf(TypeSymbol lister, TypeSymbol listed, TypeSymbol declaring, RoutineSymbol method, bool strict = false)
    {
        MethodResolutionSyntax? found = null;
        var defs = lister.PartDefinitions.Count > 0 ? lister.PartDefinitions
            : (lister.Definition ?? lister.Declaration) is TypeDeclarationSyntax singleDef ? [singleDef] : (IReadOnlyList<TypeDeclarationSyntax>)[];
        foreach (var def in defs)
            if (def.Type is ClassTypeSyntax classType)
                foreach (var member in classType.Members)
                    if (member is MethodResolutionSyntax resolution && resolution.InterfaceMethod is QualifiedNameSyntax qualified
                        && NameText(qualified.Right).Equals(method.Name, StringComparison.OrdinalIgnoreCase)
                        && (qualified.Left is not IdentifierNameSyntax left || ListedNamed(lister, left.Identifier.ValueText) is not null)
                        && (!strict && NameText(qualified.Left).Equals(declaring.Name, StringComparison.OrdinalIgnoreCase)
                            || NameText(qualified.Left).Equals(listed.Name, StringComparison.OrdinalIgnoreCase) && FoundFrom(listed, declaring, method.Name)))
                        found = resolution;
        return found;
    }

    /// <summary>
    /// The interface of a name, its own or an alias's, that a class lists itself, as a resolution clause must name one in
    /// dcc64 37.0 (not one only an ancestor lists, nor a listed interface's ancestor); null where it lists none of the name.
    /// </summary>
    internal static TypeSymbol? ListedNamed(TypeSymbol lister, string name)
    {
        foreach (var listed in lister.Interfaces)
            if (listed.Name.Equals(name, StringComparison.OrdinalIgnoreCase) || TypeRelations.Root(listed).Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                return TypeRelations.Root(listed);
        return null;
    }

    /// <summary>Whether a method's name, looked up from an interface down its ancestors, finds the one declaring declares: no interface before it declares the name.</summary>
    static bool FoundFrom(TypeSymbol listed, TypeSymbol declaring, string name)
    {
        for (var current = listed; current is not null && current != declaring; current = current.BaseType is { } parent ? TypeRelations.Root(parent) : null)
            if (current.Members?.Find(name) is { Count: > 0 }) return false;
        return true;
    }

    static string NameText(NameSyntax name) => name switch
    {
        IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
        QualifiedNameSyntax qualified => NameText(qualified.Left) + "." + NameText(qualified.Right),
        _ => name.ToString(),
    };

    /// <summary>
    /// The function that implements an interface's method: a virtual method's own, a static one's thunk, an instance function
    /// of its class; a thunk for a virtual one too where the method is a COM method whose function differs from a Pascal
    /// method's (a record by value, a var or out one, safecall; Lowerer.Com.cs), which calls it virtually, or where the class's
    /// method names NativeInt for the interface method's Int64 (NativeUInt and UInt64; ImplementingMethod), whose values and
    /// places the thunk converts, HNIR's nint and i64 being both of 8 bytes (Win64Alike; TO-DO-PAS "Native Pascal: NativeInt as
    /// Int64 in Signatures"), a dynamic array of one as the other's, the same array (TO-DO-PAS "Native Pascal:
    /// TArray&lt;NativeInt&gt; as TArray&lt;Int64&gt;, as dcc64's"); a generic instance of one refused (TBox&lt;NativeInt&gt; for
    /// TBox&lt;Int64&gt;), an instance of its own (the Language Reference's section 16, item 32).
    /// </summary>
    string ImplementingFunction(RoutineSymbol implementing, RoutineSymbol method, string? key = null) =>
        ImplementingFunction(null, implementing, method, key);

    string ImplementingFunction(TypeSymbol? implementingClass, RoutineSymbol implementing, RoutineSymbol method, string? key = null,
        ImmutableArray<HType> ifaceArgs = default, ImmutableArray<TypeParameterDef> methodTypeParameters = default)
    {
        var originalImplementing = implementing;
        var ifaceArgsNorm = ifaceArgs.IsDefault ? ImmutableArray<HType>.Empty : ifaceArgs;
        var methodTPs = methodTypeParameters.IsDefault ? ImmutableArray<TypeParameterDef>.Empty : methodTypeParameters;
        // A generic class's method that its template takes, the definition's or an instance's (Lowerer.ClassTemplates.cs'
        // ClassTemplateImplementing): its template's function, a virtual one's the template class's, and its thunk the template's,
        // owned by the template class and calling the template with the class's type parameters, which the platform's pass makes
        // with each instance, a closed class derived from an instance naming it at its base's arguments (TO-DO-PAS "Native Pascal:
        // Generic Classes as Templates, Step 3: Interfaces").
        var templateOwner = ClassTemplateImplementing(implementing) is { } defined ? ClassTemplateOwner(defined) : null;
        if (templateOwner is not null) implementing = ClassTemplateImplementing(implementing)!;
        else if (!methodTPs.IsEmpty) implementing = OriginalOf(implementing);
        var function = FunctionOf(implementing);
        var methodName = FunctionOf(method);
        var methodKey = key ?? methodName;
        if (comDynamicArrayMethods.Contains(methodName))
        {
            Refuse(implementing.Declaration, "a class implementing a COM method with a dynamic array parameter");
            return function;
        }
        bool isVirtual = IsVirtualMethod(implementing);
        bool win64 = !TypeRelations.SameSignature(originalImplementing, method);
        if (win64 && !Win64Signature(originalImplementing, method)) Refuse(implementing.Declaration, $"{MethodName(implementing)} implementing an interface method "
            + "whose generic instances' arguments are Int64 where its are NativeInt (or UInt64 and NativeUInt)");
        bool inPlaceMismatch = false;
        if (interfaceMethods.TryGetValue(methodName, out var ifaceSig))
        {
            int pi = 1;
            for (int i = 0; i < implementing.Parameters.Count && pi < ifaceSig.Parameters.Length; i++)
            {
                var ip = implementing.Parameters[i];
                bool implInPlace = IsTemplate(implementing) ? InPlaceKind(ip) : InPlaceParameter(ip);
                if (ifaceSig.Parameters[pi].InPlaceWhereInMemory != implInPlace) { inPlaceMismatch = true; break; }
                pi += ip.Type is not null && (IsOpenArray(ip.Type) || IsOpenString(ip)) ? 2 : 1;
            }
        }
        if (isVirtual && !win64 && !inPlaceMismatch && !comAdapted.Contains(methodName)
            && (methodTPs.IsEmpty || implementing.TypeParameters.Count == methodTPs.Length))
            return function;
        bool scopedToClass = !ifaceArgsNorm.IsEmpty || !methodTPs.IsEmpty;
        var ownerSymbol = scopedToClass ? implementingClass ?? templateOwner ?? ClassOwner(implementing)! : templateOwner ?? ClassOwner(implementing)!;
        var owner = ClassOf(ownerSymbol, implementing.Declaration);
        var name = scopedToClass ? "$intf." + owner + "." + function + "." + methodKey : "$intf." + function + "." + methodKey;
        // A C# interface's method: the signature its thunk takes, which its library's code declares (Lowerer.CSharp.cs).
        CSharpInterfaceMethod(method, methodKey);
        if (thunkNames.Add(name))
        {
            // A safecall method's thunk: its handler's routines lowered with the rest (Lowerer.Com.cs' SafecallThunkBody).
            if (comSafecalls.ContainsKey(methodName)) UseSafecallHandler();
            ImmutableArray<HType> callTypeArgs;
            if (!methodTPs.IsEmpty)
            {
                var ownMethodArgs = ImmutableArray.CreateRange(methodTPs.Select(tp => (HType)new TypeParameterType(tp.Name)));
                callTypeArgs = ClassTemplateOwner(implementing) is { } clsOwner
                    ? (ownerSymbol == clsOwner ? OwnTypeArguments(clsOwner) : TemplateArgumentsOf(originalImplementing, originalImplementing.Declaration)).AddRange(ownMethodArgs)
                    : ownMethodArgs;
            }
            else if (templateOwner is not null)
                callTypeArgs = scopedToClass && ownerSymbol != templateOwner
                    ? TemplateArgumentsOf(originalImplementing, originalImplementing.Declaration)
                    : OwnTypeArguments(templateOwner);
            else
                callTypeArgs = TemplateArgumentsOf(originalImplementing, originalImplementing.Declaration);
            thunks.Add(new InterfaceThunk(name, owner, function, isVirtual, methodKey, methodName, ifaceArgsNorm, methodTPs, callTypeArgs));
        }
        return name;
    }

    /// <summary>
    /// The class a thunk owned by a class takes as its Self (FinishInterfaces, FinishDelegation): a template class's at its own type
    /// parameters, whose instance the platform's pass makes with each instance of the class (Lowerer.ClassTemplates.cs); another's itself.
    /// </summary>
    ClassType ThunkSelf(string owner) =>
        classDefinitions.TryGetValue(owner, out var defined) && !defined.TypeParameters.IsEmpty
            ? new ClassType(owner) { TypeArguments = [.. defined.TypeParameters.Select(parameter => (HType)new TypeParameterType(parameter.Name))] }
            : new ClassType(owner);

    /// <summary>Whether two routines' parameters and results lower to types a thunk converts between (Win64Alike).</summary>
    bool Win64Signature(RoutineSymbol a, RoutineSymbol b)
    {
        for (int i = 0; i < a.Parameters.Count && i < b.Parameters.Count; i++)
            if (a.Parameters[i].Type is { } x && b.Parameters[i].Type is { } y && !Win64Alike(Lower(x, a.Declaration), Lower(y, b.Declaration))) return false;
        return a.ReturnType is not { } r || b.ReturnType is not { } s || Win64Alike(Lower(r, a.Declaration), Lower(s, b.Declaration));
    }

    /// <summary>
    /// Whether two HNIR types hold one value of dcc64 37.0's on Win64, which a thunk converts: the same type, nint and i64, nuint
    /// and u64, pointers to such (an open array's elements' address, a var parameter's place), or arrays of such, nested ones
    /// too, the one array as the other (ElementsAlike: a TArray&lt;NativeInt&gt; as a TArray&lt;Int64&gt;; TO-DO-PAS "Native
    /// Pascal: TArray&lt;NativeInt&gt; as TArray&lt;Int64&gt;, as dcc64's").
    /// </summary>
    bool Win64Alike(HType a, HType b) => a == b || Sized(a) == Sized(b) && (Sized(a) == NativeSigned || Sized(a) == NativeUnsigned)
        || a is PointerType { Element: var x } && b is PointerType { Element: var y } && Win64Alike(x, y)
        || a is ArrayType { Element: var e } && b is ArrayType { Element: var f } && Win64Alike(e, f) && ElementsAlike(e, f);

    /// <summary>
    /// The thunks, once every function is lowered: the method called with the object and the interface method's parameters.
    /// For a COM method (Lowerer.Com.cs): a var or out record or a record by value that it takes as its address given to the
    /// method's parameter as the place it points to, a record by value it takes as an integer as the place that holds the
    /// integer; a safecall one's result stored in its out parameter, and the HRESULT returned.
    /// </summary>
    void FinishInterfaces()
    {
        var lowered = new Dictionary<string, Function>(StringComparer.Ordinal);
        foreach (var function in functions) lowered.TryAdd(function.Name, function);
        foreach (var thunk in thunks)
        {
            var (name, owner, target, isVirtual, methodKey, methodName) = (thunk.Name, thunk.Owner, thunk.Target, thunk.Virtual, thunk.MethodKey, thunk.MethodName);
            var (ifaceArgs, methodTypeParams, typeArguments) = (thunk.InterfaceTypeArguments, thunk.MethodTypeParameters, thunk.TypeArguments);
            var (sigParams, sigReturn) = InterfaceThunkSignature(methodKey, methodName, ifaceArgs, methodTypeParams);
            var parameters = sigParams.RemoveAt(0).Insert(0, new Parameter("Self", ThunkSelf(owner)));
            var taken = lowered.TryGetValue(target, out var targetFunction) ? targetFunction.Parameters : [];
            bool safecall = comSafecalls.TryGetValue(methodName, out var safecallResult);
            var given = safecall && safecallResult is not null ? parameters.RemoveAt(parameters.Length - 1) : parameters;
            var locals = ImmutableArray.CreateBuilder<Local>();
            // A COM method's out IUnknown or out WideString: the method given a local of its own type, which is stored after
            // the call where Windows' pointer points, as the COM object's IUnknown or as a BSTR (Lowerer.Com.cs).
            var after = new List<Stmt>();
            Expr OutLocal(Parameter p, int i, Func<Expr, Expr> converted)
            {
                var local = "out$" + i;
                locals.Add(new Local(local, taken[i].Type));
                after.Add(new Assign(new ParamRef(p.Name), converted(new LocalRef(local))));
                return new LocalRef(local);
            }
            // An out IUnknown: the pointer the method's reference holds, moved to Windows' place
            // (Lowerer.Com.cs' ComUnknownMoved).
            Expr OutUnknownLocal(Parameter p, int i)
            {
                var local = "out$" + i;
                locals.Add(new Local(local, taken[i].Type));
                after.AddRange(ComUnknownMoved(new ParamRef(p.Name), new LocalRef(local)));
                return new LocalRef(local);
            }
            ImmutableArray<Expr> arguments = [.. given.Select((p, i) =>
                i < taken.Length && !p.ByRef && p.Type is PointerType { Element: var pointed } && pointed == taken[i].Type ? new Deref(new ParamRef(p.Name))
                : i < taken.Length && !p.ByRef && !taken[i].ByRef && p.Type is PrimitiveType && taken[i].Type is StructType record
                    ? new Deref(new H.Convert(new H.AddressOf(new ParamRef(p.Name)), new PointerType(record)))
                : i < taken.Length && p.ByRef && p.Type is InterfaceType outCom && outCom.Name == ComUnknownType.Name && taken[i].Type is InterfaceType outPascal
                    && !comNames.Contains(outPascal.Name)
                    ? OutUnknownLocal(p, i)
                : i < taken.Length && p.ByRef && p.Type is PointerType { Element: PrimitiveType } && taken[i].Type is StringType
                    ? OutLocal(p, i, value => new H.Call(SystemFunction("_StringToBstr"), [value]))
                : i < taken.Length && p.Type is InterfaceType com && comNames.Contains(com.Name) && taken[i].Type is InterfaceType pascal && !comNames.Contains(pascal.Name)
                    ? ComObjectReference(new ParamRef(p.Name), com)
                // An Int64 given to the method's NativeInt and back (ImplementingFunction): the value converted, a place as the other's.
                : i < taken.Length && p.Type != taken[i].Type && Win64Alike(p.Type, taken[i].Type)
                    ? p.ByRef ? new Deref(new H.Convert(new H.AddressOf(new ParamRef(p.Name)), new PointerType(taken[i].Type))) : new H.Convert(new ParamRef(p.Name), taken[i].Type)
                // An InPlaceWhereInMemory parameter passed to a ByRef target parameter (Verifier NCP0043 allows Deref of AddressOf).
                : i < taken.Length && p.InPlaceWhereInMemory && !taken[i].InPlaceWhereInMemory && taken[i].ByRef
                    ? new Deref(new H.AddressOf(new ParamRef(p.Name)))
                : (Expr)new ParamRef(p.Name))];
            Expr call = isVirtual
                ? new VirtualCall(target, arguments) { TypeArguments = typeArguments }
                : new H.Call(target, arguments) { TypeArguments = typeArguments };
            if (targetFunction is not null && targetFunction.Return != sigReturn && Win64Alike(targetFunction.Return, sigReturn))
                call = new H.Convert(call, sigReturn);
            H.Block body;
            if (safecall) body = SafecallThunkBody(methodName, call, locals, after);
            else if (sigReturn == HType.Void) body = new H.Block([new ExprStmt(call), .. after]);
            else if (after.Count == 0) body = H.Block.Of(new Return(call));
            else
            {
                locals.Add(new Local("result$", sigReturn));
                body = new H.Block([new Assign(new LocalRef("result$"), call), .. after, new Return(new LocalRef("result$"))]);
            }
            functions.Add(new Function(name, FunctionKind.Instance, owner, parameters, sigReturn, locals.ToImmutable(), body)
            {
                TypeParameters = methodTypeParams,
            });
        }
        FinishDelegation();
        FinishComQueries();
    }

    /// <summary>
    /// A call of an interface's method through the reference it is called on; a dispinterface's refused, which Delphi calls
    /// through IDispatch's Invoke by its dispid (InterfaceOf).
    /// </summary>
    Expr InterfaceCall(RoutineSymbol routine, ImmutableArray<Expr> arguments, SyntaxNode at, ExpressionSyntax? instance = null)
    {
        var owner = InterfaceOwner(routine)!;
        if (TypeLayout.IsDispinterface(owner)) return Refused(at, "a dispinterface's method or property, called through IDispatch's Invoke");
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        if (target is IndexExpressionSyntax index) target = index.Expression;
        var receiverSyntax = instance ?? (target as MemberAccessExpressionSyntax)?.Expression;
        // A with statement's interface (Lowerer.With.cs).
        // QueryInterface called on a COM reference asks its object's own (Lowerer.Com.cs' ComQueryCall), and _AddRef and
        // _Release count the object through its table (ComCountCall), bare in a with statement too.
        Expr receiver;
        if (receiverSyntax is null && WithObjectOf(at) is { Kind: WithKind.Interface } with && WithInstance(with, at) is { } held)
        {
            if (IsComQuery(routine, owner, with.Type)) return ComQueryCall(held, with.Type!, arguments, at);
            if (IsComCount(routine, owner, with.Type)) return ComCountCall(routine, held, with.Type!, at);
            receiver = Coerce(held, with.Type, InterfaceTypeOf(owner, at), at);
        }
        else if (receiverSyntax is null) return Refused(at, "an interface's method without the reference it is called on");
        // A template's value of a type parameter of an interface constraint: HNIR's ConstrainedCall, which the platform's pass makes
        // the argument class's call through the interface, uncounted, as the instance's (Lowerer.Templates.cs' TemplateConstrained).
        else if (template is not null && TypeOf(receiverSyntax) is { TypeKind: TypeKind.TypeParameter } constrained)
            return new ConstrainedCall(Lower(constrained, receiverSyntax), FunctionOf(routine), arguments.Insert(0, LowerExpression(receiverSyntax)))
            {
                Span = SpanOf(at),
                TypeArguments = TemplateArgumentsOf(routine, at),
            };
        else if (ComCount(routine, owner, receiverSyntax, at) is { } count) return count;
        else if (IsComQuery(routine, owner, TypeOf(receiverSyntax))) return ComQueryCall(ComSource(receiverSyntax), TypeOf(receiverSyntax)!, arguments, at);
        // A global, a field, an element or a var parameter read where it is, not counted for the call, as dcc64 37.0 calls it.
        else receiver = BorrowedRead(Coerce(LowerExpression(receiverSyntax), TypeOf(receiverSyntax), InterfaceTypeOf(owner, at), receiverSyntax), receiverSyntax);
        var function = FunctionOf(routine);
        // A COM interface's safecall method: its HRESULT checked (Lowerer.Com.cs).
        if (comSafecalls.ContainsKey(function)) return SafecallCall(function, arguments.Insert(0, receiver), at);
        return new VirtualCall(function, arguments.Insert(0, receiver)) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(routine, at) };
    }

    /// <summary>An interface type used as a value, a TGUID: its GUID (System's _MakeGUID); refused for an interface without one.</summary>
    Expr InterfaceGuid(TypeSymbol type, SyntaxNode at)
    {
        var name = InterfaceOf(type, at);
        // A COM interface's from its declaration, since GetInterface does not look for it (Lowerer.Com.cs).
        if (IsComInterface(type) && GuidOf(TypeRelations.Root(type)) is { } com) return new H.Call(SystemFunction("_MakeGUID"), GuidParts(com)) { Span = SpanOf(at) };
        foreach (var (named, guid) in guids)
            if (named == name) return new H.Call(SystemFunction("_MakeGUID"), GuidParts(guid)) { Span = SpanOf(at) };
        return Refused(at, "an interface without a GUID used as one");
    }

    /// <summary>A GUID's parts as _MakeGUID and _SameGUID take them: D1, D2, D3, and D4's bytes in a UInt64, the first lowest.</summary>
    static ImmutableArray<Expr> GuidParts(Guid guid)
    {
        var bytes = guid.ToByteArray();
        return
        [
            new Const(BitConverter.ToUInt32(bytes, 0), HType.U32),
            new Const(BitConverter.ToUInt16(bytes, 4), HType.U16),
            new Const(BitConverter.ToUInt16(bytes, 6), HType.U16),
            new Const(BitConverter.ToUInt64(bytes, 8), HType.U64),
        ];
    }

    /// <summary>
    /// An operand of = or &lt;&gt; beside an interface: its object as TObject's, nil as nil; an interface read from a place the
    /// platform would retain it from (a global, an element, an object's or a record's field, a var parameter) read borrowed
    /// (BorrowedRead), uncounted, as dcc64 37.0 compares it (TO-DO-PAS "Native Pascal: A Record Parameter's Counted Field Read
    /// Without a Count"). Compared with another interface (compared), the interface itself, so read, which HNIR's comparison of
    /// interfaces takes with its slot (TO-DO-PAS "Native Pascal: A COM Reference Compared With Its IInterface as dcc64's"); a COM
    /// reference as it is.
    /// </summary>
    Expr ComparedObject(ExpressionSyntax operand, HType type, bool compared = false)
    {
        if (type is NullType) return NullConstant;
        if (compared) return IsComInterface(TypeOf(operand)) ? LowerExpression(operand) : BorrowedRead(LowerExpression(operand), operand);
        return new H.Convert(type is InterfaceType ? BorrowedRead(LowerExpression(operand), operand) : LowerExpression(operand), Lower(ObjectType, operand));
    }

    /// <summary>A System type by name.</summary>
    TypeSymbol SystemTypeSymbol(string name) => SystemType(name) ?? throw new InvalidOperationException("the System unit has no " + name);
}
