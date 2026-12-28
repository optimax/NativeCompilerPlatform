// The HNIR verifier (Plan §8.3, §8A.4): checks a module without knowing which frontend produced it. Every
// frontend's output passes through it before LNIR lowering; the backend relies on what it guarantees.
using System.Collections.Immutable;

namespace NativeCompiler.Hnir;

/// <summary>A verifier finding: an NCP code (Native Compiler Platform), a message, and where.</summary>
public sealed record VerifierError(string Code, string Message, string Where, SourceSpan? Span)
{
    public override string ToString() => $"{Code} {Where}: {Message}";
}

public static class Verifier
{
    /// <summary>
    /// The contract version this platform implements (the frontend contract draft, sections 3 and 3.1). It stays 1.0 while the
    /// platform is in development; the contract changes as the work needs until it is frozen.
    /// </summary>
    public static readonly ContractVersion PlatformContract = new(1, 0);

    /// <summary>The capabilities this platform provides.</summary>
    public static readonly ImmutableHashSet<string> PlatformCapabilities =
    [
        Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.ExceptionFaults, Capabilities.OwnershipFree,
        Capabilities.VirtualDispatch, Capabilities.Strings, Capabilities.Arrays, Capabilities.GenericTemplates, Capabilities.GenericVirtualMethods, Capabilities.Delegates,
        Capabilities.DelegateParts, Capabilities.ClassHandles, Capabilities.MessageMethods, Capabilities.VirtualConstructors, Capabilities.InterfaceDelegation,
        Capabilities.ComInterfaces, Capabilities.StructFinalizers, Capabilities.NullPointersFault, Capabilities.GenericTypeFacts,
        Capabilities.InPlaceParameters, Capabilities.GlobalData, Capabilities.UncountedStore,
    ];

    public static ImmutableArray<VerifierError> Verify(Module module, int pointerSize = 8) => new Run(module, pointerSize).Verify();

    /// <summary>NCP0001: the frontend's contract must have this platform's major version and no newer minor version.</summary>
    public static bool IsCompatible(ContractVersion contract) =>
        contract.Major == PlatformContract.Major && contract.Minor <= PlatformContract.Minor;

    sealed class Run(Module m, int pointerSize)
    {
        readonly List<VerifierError> _errors = [];
        readonly Dictionary<string, ClassDef> _classes = new(StringComparer.Ordinal);
        readonly Dictionary<string, StructDef> _structs = new(StringComparer.Ordinal);
        readonly Dictionary<string, InterfaceDef> _interfaces = new(StringComparer.Ordinal);
        // The array interfaces by their interface and the value interfaces' interfaces by their type, found once: a search of
        // all of them for each conversion made the check quadratic (TO-DO "Self-Hosting: Specialization and HNIR's Forms
        // Natively at Speed").
        readonly Dictionary<string, List<ArrayInterface>> _arrayInterfaces = new(StringComparer.Ordinal);
        readonly Dictionary<HType, List<InterfaceType>> _valueInterfaces = new();
        readonly Dictionary<string, Function> _functions = new(StringComparer.Ordinal);
        readonly Dictionary<string, Global> _globals = new(StringComparer.Ordinal);
        readonly HashSet<string> _used = new(StringComparer.Ordinal);
        string _where = "";
        Function? _function;
        // The parameters of the function being checked passed in place where in memory, which it only reads (NCP0043).
        readonly HashSet<string> _readOnly = new(StringComparer.Ordinal);
        // The module's read-only globals (Global.ReadOnly), which nothing writes (NCP0045).
        readonly HashSet<string> _readOnlyGlobals = new(StringComparer.Ordinal);
        Dictionary<string, HType> _vars = new(StringComparer.Ordinal);
        // The type parameters in scope: the definition's being checked, and a function's owner's.
        Dictionary<string, TypeParameterDef> _scope = new(StringComparer.Ordinal);
        int _catchDepth;
        int _loopDepth, _breakDepth;   // loops, and loops plus breakable blocks, around the statement being checked
        // The labels of the blocks around the statement being checked, innermost last: where a goto may go.
        List<HashSet<string>> _labelScopes = [];
        // Whether the type CheckType checks next may be a DistinctType (generics' section 12.2): a type argument, the type of a
        // TypeFact or a TypeName, or an array's element in one of those; CheckType clears it. And whether the module's type information is being checked, whose entries
        // may name one in a module without templates.
        bool _distinctAllowed, _inTypeInfos;

        void Error(string code, string message, SourceSpan? span = null) => _errors.Add(new(code, message, _where, span));

        public ImmutableArray<VerifierError> Verify()
        {
            _where = m.Name;
            if (!IsCompatible(m.Contract))
                Error("NCP0001", $"contract {m.Contract} is not compatible with the platform's {PlatformContract}");
            foreach (var c in m.Capabilities.Where(c => !PlatformCapabilities.Contains(c)))
                Error("NCP0002", $"capability '{c}' is not provided by the platform");

            foreach (var c in m.Classes) if (!_classes.TryAdd(c.Name, c)) Error("NCP0003", $"duplicate class '{c.Name}'", c.Span);
            foreach (var s in m.Structs) if (!_structs.TryAdd(s.Name, s) || _classes.ContainsKey(s.Name)) Error("NCP0003", $"duplicate type '{s.Name}'", s.Span);
            foreach (var i in m.Interfaces) if (!_interfaces.TryAdd(i.Name, i)) Error("NCP0003", $"duplicate interface '{i.Name}'");
            foreach (var a in m.ArrayInterfaces)
            {
                if (!_arrayInterfaces.TryGetValue(a.Interface, out var arrays)) { arrays = []; _arrayInterfaces.Add(a.Interface, arrays); }
                arrays.Add(a);
            }
            foreach (var v in m.ValueInterfaces)
            {
                if (!_valueInterfaces.TryGetValue(v.Type, out var implemented)) { implemented = []; _valueInterfaces.Add(v.Type, implemented); }
                implemented.Add(v.Interface);
            }
            foreach (var f in m.Functions) if (!_functions.TryAdd(f.Name, f)) Error("NCP0003", $"duplicate function '{f.Name}'", f.Span);
            foreach (var g in m.Globals)
            {
                if (!_globals.TryAdd(g.Name, g)) Error("NCP0003", $"duplicate global '{g.Name}'", g.Span);
                if (g.ReadOnly) _readOnlyGlobals.Add(g.Name);
            }

            foreach (var c in m.Classes) CheckClass(c);
            _where = m.Name;
            // The root the module names ("Across" slice 1, Documents/architecture/pascal-csharp-across-draft.md, section 4): a
            // class of its own without a base, not generic and not counted. Other classes without a base may be beside it,
            // hierarchies of their own.
            if (m.RootClass is { } rootName && (!_classes.TryGetValue(rootName, out var rootClass) || rootClass.Base is not null
                    || !rootClass.TypeParameters.IsEmpty || rootClass.Counted))
                Error("NCP0034", $"the root class '{rootName}' must be a class of the module without a base, not generic and not counted");
            CheckRootMethods(m);
            CheckExceptionModel(m);
            Scope([], null);
            foreach (var (failure, thrown) in m.Failures)
            {
                _used.Add(Capabilities.Exceptions);
                if (!_classes.ContainsKey(thrown.Class)) Error("NCP0004", $"class '{thrown.Class}', thrown for {failure}, is not defined");
                else if (!_functions.TryGetValue(thrown.Constructor, out var constructor) || constructor.Kind != FunctionKind.Constructor
                    || constructor.Owner != thrown.Class || constructor.Parameters.Length != 1)
                    Error("NCP0016", $"'{thrown.Constructor}' is not a constructor of {thrown.Class} without arguments, for {failure}");
                // A cast's failure detailed: a static function of the object and the type's runtime name (TO-DO "Native C#: A Failed Interface Cast's Message").
                if (thrown.Detailed is { } detailed && (!_functions.TryGetValue(detailed, out var thrower) || thrower.Kind != FunctionKind.Static || thrower.Return is not VoidType
                    || thrower.Parameters is not [{ Type: ObjectType or ClassType, ByRef: false }, { Type: StringType, ByRef: false }]))
                    Error("NCP0016", $"'{detailed}' is not a static function of an object and a string that returns nothing, for {failure}");
                // A fault's constructor (Documents/architecture/access-violation-v1-draft.md, section 6.1): of the class, of the receiver, the
                // code and data addresses and the access. A fault's failure and its constructor are the capability exceptions.faults.
                if (failure == Failure.AccessViolation || thrown.FaultConstructor is not null) _used.Add(Capabilities.ExceptionFaults);
                if (thrown.FaultConstructor is { } fault && (!_functions.TryGetValue(fault, out var faultConstructor) || faultConstructor.Kind != FunctionKind.Constructor
                    || faultConstructor.Owner != thrown.Class || faultConstructor.Parameters is not [{ ByRef: false }, { Type: PointerType { Element: VoidType }, ByRef: false },
                        { Type: PointerType { Element: VoidType }, ByRef: false }, { Type: PrimitiveType { Kind: PrimitiveKind.I32 }, ByRef: false }]))
                    Error("NCP0016", $"'{fault}' is not a constructor of {thrown.Class} of a code address, a data address (void*) and an access (int), for {failure}");
            }
            foreach (var g in m.Globals)
            {
                _where = g.Name;
                Scope(g.TypeParameters, g.Span);
                CheckType(g.Type, g.Span);
                if (g.Type is VoidType or NullType) Error("NCP0006", $"a global cannot be of type {g.Type}", g.Span);
                if (g.Initial is { } initial) Expect(TypeOf(initial), g.Type, "initial value", g.Span);
                if (g.HasData || g.ReadOnly) CheckData(g);
            }
            foreach (var s in m.Structs)
            {
                _where = s.Name;
                Scope(s.TypeParameters, s.Span);
                foreach (var f in s.Fields) CheckType(f.Type, s.Span);
                foreach (var i in s.Interfaces) if (!_interfaces.ContainsKey(i)) Error("NCP0004", $"interface '{i}' is not defined", s.Span);
                    // A COM object's table is in a class's object; a struct's box has none.
                    else if (_interfaces[i].ComId is not null) Error("NCP0032", $"the struct '{s.Name}' implements the COM interface '{i}', which only classes implement", s.Span);
                foreach (var i in s.ConstructedInterfaces) CheckConstructedInterface(i, s.Span);
                CheckImplementations(s);
                if (s.Finalizer is not null) _used.Add(Capabilities.StructFinalizers);
                // Its finalizer ends one value in place: static, with the struct's type parameters, of one by-reference struct parameter.
                if (s.Finalizer is { } finalizer &&(!_functions.TryGetValue(finalizer, out var ends) || ends.Kind != FunctionKind.Static || ends.Return is not VoidType
                    || ends.TypeParameters.Length != s.TypeParameters.Length || ends.IsAbstract
                    || ends.Parameters is not [{ ByRef: true, Type: StructType parameter }] || parameter.Name != s.Name || parameter.TypeArguments.Length != s.TypeParameters.Length))
                    Error("NCP0031", $"the finalizer '{finalizer}' of '{s.Name}' must be a static function with the struct's type parameters, of one by-reference parameter of the struct, that returns void", s.Span);
                CheckValueHooks(s);
                CheckObjectStruct(s);
                CheckFixedArray(s);
                if (s.Alignment is not (0 or 1 or 2 or 4 or 8 or 16))
                    Error("NCP0046", $"the struct '{s.Name}' has alignment {s.Alignment}; a struct's alignment must be 0 or a power of two up to 16", s.Span);
            }
            foreach (var i in m.Interfaces)
            {
                _where = i.Name;
                Scope(i.TypeParameters, null);
                foreach (var name in i.Methods)
                    if (!_functions.ContainsKey(name)) Error("NCP0007", $"interface method '{name}' is not a function of the module");
                foreach (var b in i.Bases)
                    if (!_interfaces.ContainsKey(b.Name)) Error("NCP0005", $"base interface '{b.Name}' is not defined");
                    else CheckType(b, null);
                if (BasesReach(i.Name, i.Name, 0)) Error("NCP0005", $"interface '{i.Name}' is its own base");
                // An interface whose objects count themselves: counted, its retain and release methods its own or a base's, of only the receiver.
                foreach (var counting in (string?[])[i.Retain, i.Release])
                {
                    if (counting is null) continue;
                    if (!i.Counted) Error("NCP0029", $"interface '{i.Name}' retains and releases through '{counting}' and is not counted");
                    bool member = i.Methods.Contains(counting)
                        || Generic.Bases(new InterfaceType(i.Name), _interfaces).Any(b => _interfaces.TryGetValue(b.Name, out var based) && based.Methods.Contains(counting));
                    if (!member || !_functions.TryGetValue(counting, out var countingMethod) || countingMethod.Parameters.Length != 1)
                        Error("NCP0029", $"'{counting}' is not a method of interface '{i.Name}' or of its bases with only the receiver");
                }
                // An interface whose objects answer QueryInterface: its method, its own or a base's, of the receiver, the ID's address and the address stored at, returning an i32.
                if (i.Query is { } query)
                {
                    bool member = i.Methods.Contains(query)
                        || Generic.Bases(new InterfaceType(i.Name), _interfaces).Any(b => _interfaces.TryGetValue(b.Name, out var based) && based.Methods.Contains(query));
                    if (!member || !_functions.TryGetValue(query, out var queryMethod) || !queryMethod.TypeParameters.IsEmpty || queryMethod.ReturnsByRef
                        || queryMethod.Parameters.Length != 3 || !QueriedId(queryMethod.Parameters[1]) || queryMethod.Parameters[2].Type is not PointerType
                        || queryMethod.Return is not PrimitiveType { Kind: PrimitiveKind.I32 })
                        Error("NCP0029", $"'{query}' is not a method of interface '{i.Name}' or of its bases of the receiver, the interface ID's address and the address the reference is stored at, that returns an int");
                }
                if (i.ComId is not null)
                {
                    _used.Add(Capabilities.ComInterfaces);
                    CheckComInterface(i);
                }
            }
            foreach (var f in m.Functions) CheckFunction(f);
            CheckValueMethods(m.ValueMethods);
            CheckArrayInterfaces(m.ArrayInterfaces);
            CheckValueInterfaces(m.ValueInterfaces);

            _where = m.Name;
            if (m.EntryPoint is { } entry && (!_functions.TryGetValue(entry, out var main) || main.Kind != FunctionKind.Static
                    || main.Parameters.Length != 0 || main.Return is not (VoidType or PrimitiveType { Kind: PrimitiveKind.I32 })))
                Error("NCP0017", $"the entry point '{entry}' must be a static function without parameters that returns int or void");
            if (m.UnhandledHandler is { } handler && (!_functions.TryGetValue(handler, out var handles) || handles.Kind != FunctionKind.Static
                    || handles.Parameters is not [{ Type: ClassType, ByRef: false }] || handles.Return is not PrimitiveType { Kind: PrimitiveKind.I32 }))
                Error("NCP0026", $"the unhandled-exception handler '{handler}' must be a static function of one class parameter that returns int");
            foreach (var name in m.Initializers)
                if (!_functions.TryGetValue(name, out var initializer) || initializer.Kind != FunctionKind.Static || initializer.Parameters.Length != 0
                    || initializer.Return is not VoidType || !initializer.TypeParameters.IsEmpty)
                    Error("NCP0023", $"the initializer '{name}' must be a static function without parameters or type parameters that returns void");
            foreach (var name in m.Finalizers)
                if (!_functions.TryGetValue(name, out var finalizer) || finalizer.Kind != FunctionKind.Static || finalizer.Parameters.Length != 0
                    || finalizer.Return is not VoidType || !finalizer.TypeParameters.IsEmpty)
                    Error("NCP0023", $"the finalizer '{name}' must be a static function without parameters or type parameters that returns void");
            // A generic static class has no definition: its globals name its initializer.
            var genericInitializers = m.Classes.Select(c => c.Initializer).Concat(m.Structs.Select(s => s.Initializer)).Concat(m.Globals.Select(g => g.Initializer))
                .OfType<string>().ToHashSet(StringComparer.Ordinal);
            // "Across" slice 3 (Documents/architecture/pascal-csharp-across-draft.md, section 5): data initializers are of an
            // initializer's shape, and the whole-program functions static functions of the module, merged by a join. A generic
            // class's, struct's or global's initializer among them stands for its instantiations' (generics' section 12.5), its
            // shape checked with its definition's below.
            foreach (var name in m.DataInitializers)
                if (!_functions.TryGetValue(name, out var initializer) || initializer.Kind != FunctionKind.Static || initializer.Parameters.Length != 0
                    || initializer.Return is not VoidType || !initializer.TypeParameters.IsEmpty && !genericInitializers.Contains(name))
                    Error("NCP0023", $"the data initializer '{name}' must be a static function without parameters that returns void, without type parameters unless a generic definition's initializer");
            foreach (var name in m.WholeProgram)
                if (!_functions.TryGetValue(name, out var tests) || tests.Kind != FunctionKind.Static || !tests.TypeParameters.IsEmpty)
                    Error("NCP0036", $"the whole-program function '{name}' must be a static function of the module without type parameters");
            foreach (var name in m.InitializeAfter.Where(string.IsNullOrEmpty))
                Error("NCP0036", "a module the module's initializers follow is named by an empty name");
            CheckExports(m);
            CheckDebugData(m);
            CheckTypeInfos(m);
            _where = m.Name;
            foreach (var name in m.FirstUseInitializers.Where(n => !m.Initializers.Contains(n) && !genericInitializers.Contains(n)))
                Error("NCP0023", $"the first-use initializer '{name}' is neither one of the module's initializers nor a generic type's");
            // A generic type's initializer has the type's type parameters.
            foreach (var (type, initializerName, typeParameters) in m.Classes.Select(c => (c.Name, c.Initializer, c.TypeParameters.Length))
                         .Concat(m.Structs.Select(s => (s.Name, s.Initializer, s.TypeParameters.Length)))
                         .Concat(m.Globals.Select(g => (g.Name, g.Initializer, g.TypeParameters.Length))))
                if (initializerName is not null && (!_functions.TryGetValue(initializerName, out var initializer) || initializer.Kind != FunctionKind.Static
                    || initializer.Parameters.Length != 0 || initializer.Return is not VoidType || initializer.TypeParameters.Length != typeParameters))
                    Error("NCP0023", $"the initializer '{initializerName}' of '{type}' must be a static function without parameters, with the type's type parameters, that returns void");
            foreach (var c in _used.Where(c => !m.Capabilities.Contains(c)))
                Error("NCP0002", $"capability '{c}' is used but not declared by the module");
            return [.. _errors];
        }

        void CheckClass(ClassDef c)
        {
            _where = c.Name;
            Scope(c.TypeParameters, c.Span);
            var seen = new HashSet<string>(StringComparer.Ordinal) { c.Name };
            for (var b = c.Base; b is not null; b = _classes.TryGetValue(b, out var bc) ? bc.Base : null)
            {
                if (!_classes.ContainsKey(b)) { Error("NCP0005", $"base class '{b}' is not defined", c.Span); break; }
                if (!seen.Add(b)) { Error("NCP0005", "the base classes form a cycle", c.Span); break; }
            }
            // A constructed base: its type arguments, in the class's terms, satisfy the base's constraints.
            if (c.Base is { } baseName && _classes.ContainsKey(baseName)) CheckType(new ClassType(baseName) { TypeArguments = c.BaseTypeArguments }, c.Span);
            foreach (var i in c.Interfaces) if (!_interfaces.ContainsKey(i)) Error("NCP0004", $"interface '{i}' is not defined", c.Span);
            foreach (var i in c.ConstructedInterfaces) CheckConstructedInterface(i, c.Span);
            foreach (var f in c.Fields) CheckType(f.Type, c.Span);
            CheckImplementations(c, seen);
            // Its tables' slots (TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as Delphi's"): each of an interface it
            // lists itself, once, and not 0, which a table without one has.
            for (int k = 0; k < c.Slots.Length; k++)
                if (!c.Interfaces.Contains(c.Slots[k].Interface) || c.Slots[k].Slot == 0 || c.Slots.Take(k).Any(s => s.Interface == c.Slots[k].Interface))
                    Error("NCP0015", $"the slot {c.Slots[k].Slot} of '{c.Slots[k].Interface}': a slot is not 0, of an interface the class lists itself, once", c.Span);
            // A counted class (TO-DO "Async and Await", the user's answer (b) to question 1): its layout has the count after the descriptor, so its base is counted
            // or the root, which has no fields, and what derives from it is counted; its references in an interface are retained.
            if (c.Base is { } counting && _classes.TryGetValue(counting, out var baseClass))
            {
                if (baseClass.Counted && !c.Counted) Error("NCP0028", $"class '{c.Name}' derives from the counted class '{counting}' and is not counted", c.Span);
                if (c.Counted && !baseClass.Counted && (baseClass.Base is not null || !baseClass.Fields.IsEmpty))
                    Error("NCP0028", $"the counted class '{c.Name}' derives from '{counting}', which is neither counted nor a root class without fields", c.Span);
            }
            if (c.Counted)
            {
                if (c.Base is null) Error("NCP0028", $"the counted class '{c.Name}' is the root class", c.Span);
                foreach (var (name, _) in Implemented(c.Interfaces, c.ConstructedInterfaces, new Dictionary<string, HType>()))
                    if (_interfaces.TryGetValue(name, out var implemented) && !implemented.Counted)
                        Error("NCP0028", $"the counted class '{c.Name}' implements '{name}', which is not counted", c.Span);
            }
            // A sealed class (TO-DO "Native C#: A Sealed Class's Type Test as One Comparison"): a type test against it compares
            // the object's descriptor with its own only, so nothing derives from it.
            if (c.Base is { } sealing && _classes.TryGetValue(sealing, out var sealedBase) && sealedBase.Sealed)
                Error("NCP0035", $"class '{c.Name}' derives from the sealed class '{sealing}'", c.Span);
            CheckDescriptorData(c);
        }

        /// <summary>
        /// NCP0039 (Documents/architecture/object-model-v1-draft.md, section 4.2): a class's descriptor data. Its TypeInfo is a global
        /// of the module; each message method an instance or virtual function of the class of the receiver and one parameter, by
        /// reference or of a pointer type, returning void, each id once in the class; each delegation of an interface of the module
        /// with a GUID that the class neither lists nor delegates twice, by a getter that is a static function of an object of the
        /// class or a base and a pointer, returning bool; each of its own constructors a handle makes it by a constructor of the class,
        /// no two of the same parameters (section 4.5).
        /// </summary>
        void CheckDescriptorData(ClassDef c)
        {
            if (c.TypeInfo is { } typeInfo && !_globals.ContainsKey(typeInfo))
                Error("NCP0039", $"the type information '{typeInfo}' of '{c.Name}' is not a global of the module", c.Span);
            // A generic global is each instantiation's own (generics' section 12.5): of the class's type parameters.
            else if (c.TypeInfo is { } generic && _globals[generic].TypeParameters.Length is var count and > 0 && count != c.TypeParameters.Length)
                Error("NCP0039", $"the type information '{generic}' of '{c.Name}' has {count} type parameters, not the class's {c.TypeParameters.Length}", c.Span);
            if (!c.Messages.IsEmpty) _used.Add(Capabilities.MessageMethods);
            if (!c.Delegations.IsEmpty) _used.Add(Capabilities.InterfaceDelegation);
            var ids = new HashSet<int>();
            foreach (var message in c.Messages)
            {
                if (!ids.Add(message.Id)) Error("NCP0039", $"'{c.Name}' has two message methods of the id {message.Id}", c.Span);
                if (!_functions.TryGetValue(message.Function, out var handler) || handler.Kind is not (FunctionKind.Instance or FunctionKind.Virtual) || handler.Owner != c.Name
                    || handler.IsClassSide || !handler.TypeParameters.IsEmpty || handler.Return is not VoidType || handler.ReturnsByRef || handler.Parameters.Length != 2
                    || !(handler.Parameters[1].ByRef || handler.Parameters[1].Type is PointerType))
                    Error("NCP0039", $"the message method '{message.Function}' of '{c.Name}' must be an instance or virtual function of the class, of the receiver and one parameter by reference or of a pointer type, that returns void", c.Span);
            }
            var delegated = new HashSet<string>(StringComparer.Ordinal);
            foreach (var delegation in c.Delegations)
            {
                if (!_interfaces.TryGetValue(delegation.Interface, out var definition) || (definition.Guid ?? definition.ComId) is null
                    || c.Interfaces.Contains(delegation.Interface) || !delegated.Add(delegation.Interface))
                    Error("NCP0039", $"'{c.Name}' delegates '{delegation.Interface}', which must be an interface of the module with a GUID that the class neither lists nor delegates twice", c.Span);
                if (!_functions.TryGetValue(delegation.Getter, out var getter) || getter.Kind != FunctionKind.Static || !getter.TypeParameters.IsEmpty
                    || getter.Return is not PrimitiveType { Kind: PrimitiveKind.Bool } || getter.ReturnsByRef
                    || getter.Parameters is not [{ ByRef: false, Type: ClassType gotFrom }, { ByRef: false, Type: PointerType }] || !DerivesFrom(c.Name, gotFrom.Name))
                    Error("NCP0039", $"the getter '{delegation.Getter}' of '{c.Name}' for '{delegation.Interface}' must be a static function of an object of the class and the address of an interface variable that returns bool", c.Span);
            }
            if (c.OwnConstructors is not { } own) return;
            _used.Add(Capabilities.ClassHandles);
            var signatures = new HashSet<string>(StringComparer.Ordinal);
            foreach (var k in own.Constructors)
                if (!_functions.TryGetValue(k, out var constructor) || constructor.Kind != FunctionKind.Constructor || constructor.Owner != c.Name)
                    Error("NCP0039", $"'{c.Name}' is made by '{k}', which must be a constructor of the class", c.Span);
                else if (!signatures.Add(OwnConstructors.Signature(constructor.Parameters)))
                    Error("NCP0039", $"'{c.Name}' is made by two constructors of the parameters ({OwnConstructors.Signature(constructor.Parameters)})", c.Span);
        }

        // ----- The generics' neutral forms (Documents/architecture/generics-v1-draft.md, section 12) -----

        /// <summary>
        /// NCP0031 for a struct's value hooks (section 12.3), of Finalizer's shape: its ValueInitializer a static function with the
        /// struct's type parameters, of one by-reference parameter of the struct, returning void; its Assigner the same, of two.
        /// </summary>
        void CheckValueHooks(StructDef s)
        {
            if (s.ValueInitializer is null && s.Assigner is null) return;
            _used.Add(Capabilities.GenericTypeFacts);
            CheckHookShape(s, s.ValueInitializer, 1, "value initializer");
            CheckHookShape(s, s.Assigner, 2, "assigner");
        }

        void CheckHookShape(StructDef s, string? hook, int places, string what)
        {
            if (hook is null) return;
            var shaped = _functions.TryGetValue(hook, out var runs) && runs.Kind == FunctionKind.Static && runs.Return is VoidType && !runs.ReturnsByRef
                && runs.TypeParameters.Length == s.TypeParameters.Length && !runs.IsAbstract && runs.Parameters.Length == places;
            for (var i = 0; shaped && i < places; i++)
                shaped = runs!.Parameters[i] is { ByRef: true, Type: StructType parameter } && parameter.Name == s.Name && parameter.TypeArguments.Length == s.TypeParameters.Length;
            if (!shaped)
                Error("NCP0031", $"the {what} '{hook}' of '{s.Name}' must be a static function with the struct's type parameters, of {(places == 1 ? "one by-reference parameter" : "two by-reference parameters")} of the struct, that returns void", s.Span);
        }

        /// <summary>
        /// A form the specialization pass resolves (sections 12.2 to 12.4): it marks generics.type-facts used, and it is only in a
        /// module that declares generics.templates, which goes through the pass, never after it (NCP0042).
        /// </summary>
        void Resolved(string form, SourceSpan? span)
        {
            _used.Add(Capabilities.GenericTypeFacts);
            if (!m.Capabilities.Contains(Capabilities.GenericTemplates))
                Error("NCP0042", $"{form} is only in a module that declares {Capabilities.GenericTemplates}, which the specialization pass resolves", span);
        }

        /// <summary>
        /// The module's type information (section 12.5; NCP0042): each entry's type closed, or a generic entry's a class, struct,
        /// interface or distinct type whose type arguments are its parameters in order, an array of its one parameter (System's
        /// `T[]`), or its own one parameter (the catch-all);
        /// its global a global of the module with its type parameters, whose initializer's shape NCP0023 checks with the globals';
        /// its name's placeholders within its parameters; two entries never for one type.
        /// </summary>
        void CheckTypeInfos(Module module)
        {
            if (module.TypeInfos.IsEmpty) return;
            _used.Add(Capabilities.GenericTypeFacts);
            _where = module.Name;
            _inTypeInfos = true;
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in module.TypeInfos)
            {
                Scope(e.TypeParameters, null);
                var key = e.Key;
                if (!e.TypeParameters.IsEmpty && key != TypeInfoEntry.CatchAll
                    && !(TypeInfoEntry.GenericKey(e.Type) is not null && TypeInfoEntry.ArgumentsOf(e.Type).SequenceEqual(Generic.ParameterTypes(e.TypeParameters))))
                    Error("NCP0042", $"the generic type information of {e.Type} describes no class, struct, interface or distinct type of its type parameters as its type arguments in order, nor the arrays of its one type parameter, nor is it its own one type parameter");
                _distinctAllowed = true;
                CheckType(e.Type, null);
                if (e.Type is VoidType or NullType) Error("NCP0042", $"type information of {e.Type}");
                if (e.Global is { } global && (!_globals.TryGetValue(global, out var holds) || holds.TypeParameters.Length != e.TypeParameters.Length))
                    Error("NCP0042", $"the type information of {e.Type} is in '{global}', which is not a global of the module with the entry's {e.TypeParameters.Length} type parameters");
                if (e.Name is { } pattern)
                    foreach (var index in RuntimeNames.Placeholders(pattern))
                        if (index >= e.TypeParameters.Length)
                            Error("NCP0042", $"the name '{pattern}' of the type information of {e.Type} has the placeholder {index}, past its {e.TypeParameters.Length} type parameters");
                if (!keys.Add(key)) Error("NCP0042", $"two entries of type information describe {e.Type}");
            }
            _inTypeInfos = false;
            Scope([], null);
        }

        /// <summary>
        /// A value hook (section 12.3): an expression statement, in a module that declares generics.templates (NCP0042); its place a
        /// place (NCP0013); Assign's source a place of the place's type, the others' none (NCP0013, NCP0006).
        /// </summary>
        void CheckValueHook(ValueHook hook)
        {
            Resolved("a value hook", hook.Span);
            var placed = TypeOf(hook.Place);
            if (!IsPlace(hook.Place)) Error("NCP0013", $"the value hook {hook.Kind} needs a place", hook.Span);
            // Its place is written; Assign's source only read, a parameter passed in place where in memory among them (NCP0043).
            NotWritten(hook.Place, $"the value hook {hook.Kind}", hook.Span);
            if (hook.Kind == ValueHookKind.Assign)
            {
                if (hook.Source is not { } source) { Error("NCP0006", "the value hook Assign needs a source", hook.Span); return; }
                var sourced = TypeOf(source);
                if (!IsPlace(source)) Error("NCP0013", "the source of the value hook Assign is a place", hook.Span);
                if (!sourced.Equals(placed)) Error("NCP0006", $"the value hook Assign of a place of {placed} from one of {sourced}", hook.Span);
            }
            else if (hook.Source is not null) Error("NCP0006", $"the value hook {hook.Kind} has no source", hook.Span);
        }

        /// <summary>A constructed interface a class or struct implements: a generic interface of the module, instantiated as its constraints allow.</summary>
        void CheckConstructedInterface(InterfaceType i, SourceSpan? span)
        {
            if (!_interfaces.TryGetValue(i.Name, out var definition) || definition.TypeParameters.IsEmpty)
                Error("NCP0004", $"'{i}' is not a generic interface of the module", span);
            else CheckType(i, span);
        }

        /// <summary>The interfaces a struct, or a class and its bases as it constructs them, implement: their names and type arguments.</summary>
        IEnumerable<(string Name, ImmutableArray<HType> Arguments)> Implemented(ImmutableArray<string> interfaces, ImmutableArray<InterfaceType> constructed,
            IReadOnlyDictionary<string, HType> map) =>
            interfaces.Select(i => new InterfaceType(i))
                .Concat(constructed.Select(i => new InterfaceType(i.Name) { TypeArguments = [.. i.TypeArguments.Select(a => Generic.Substitute(a, map))] }))
                // What implements an interface implements its bases.
                .SelectMany(i => (List<InterfaceType>)[i, .. Generic.Bases(i, _interfaces)])
                .Select(i => (i.Name, i.TypeArguments));

        /// <summary>The implementation of an interface's method for the interface's type arguments, if one is listed.</summary>
        static Implementation? ImplementationOf(ImmutableArray<Implementation> implementations, string method, ImmutableArray<HType> arguments) =>
            ImplementationAmong(implementations, implementations.Length, method, arguments);

        /// <summary>
        /// The first of the first count implementations of an interface's method for the type arguments, if one is: searched in a
        /// loop, where natively a query for each method of each class cost more than the search (TO-DO "Self-Hosting:
        /// Specialization and HNIR's Forms Natively at Speed"). Only the method's own implementation, which every table takes
        /// where no implementation via the table's interface replaces it (Implementation.Via), not one via an interface.
        /// </summary>
        static Implementation? ImplementationAmong(ImmutableArray<Implementation> implementations, int count, string method, ImmutableArray<HType> arguments)
        {
            for (var k = 0; k < count; k++)
                if (implementations[k].Via is null && implementations[k].InterfaceMethod == method && implementations[k].InterfaceTypeArguments.SequenceEqual(arguments))
                    return implementations[k];
            return null;
        }

        // "Across" slice 5 (Documents/architecture/pascal-csharp-across-draft.md, section 7.2): the values' root is the module's root,
        // and each root method a role once for a class without a base or derived from the root, of the role's shape: System.Object's
        // three virtual functions of the class, Free and the construction roles functions of only the object that return void. The
        // object model draft's section 6.5, part B: NewInstance a class-side virtual function of the class of only its handle that
        // returns an object of the class, FreeInstance a virtual function of the class of only the object that returns void; a class
        // that names one names the other, Free and Unconstructed too, so that every object its NewInstance made is freed by its
        // FreeInstance, the protocol's frees and the backend's own alike.
        void CheckRootMethods(Module m)
        {
            if (m.ValuesRoot && m.RootClass is null) Error("NCP0037", "a module whose root is the values' root names its root class");
            var roles = new HashSet<(string, string)>();
            foreach (var r in m.RootMethods)
            {
                if (!_classes.TryGetValue(r.Class, out var owner) || owner.Base is { } b && b != m.RootClass)
                    Error("NCP0037", $"the root method '{r.Function}' must be of a class of the module without a base or derived from its root, not '{r.Class}'");
                if (!RootRoles.IsRole(r.Role)) Error("NCP0037", $"'{r.Role}' is not a root method's role");
                else if (!roles.Add((r.Class, r.Role))) Error("NCP0037", $"the class '{r.Class}' names its root method for {r.Role} twice");
                if (!_functions.TryGetValue(r.Function, out var f)) { Error("NCP0037", $"the root method '{r.Function}' is not a function of the module"); continue; }
                var shaped = RootRoles.IsVirtual(r.Role)
                    ? f.Kind == FunctionKind.Virtual && f.Owner == r.Class && f.TypeParameters.IsEmpty && f.Parameters.All(p => !p.ByRef) && r.Role switch
                    {
                        RootRoles.ToStringMethod => f.Parameters.Length == 1 && f.Return is StringType,
                        RootRoles.GetHashCodeMethod => f.Parameters.Length == 1 && f.Return is PrimitiveType { Kind: PrimitiveKind.I32 },
                        _ => f.Parameters.Length == 2 && f.Parameters[1].Type is ObjectType or ClassType && f.Return is PrimitiveType { Kind: PrimitiveKind.Bool },
                    }
                    : r.Role == RootRoles.NewInstance
                    ? f.IsClassSide && f.Owner == r.Class && f.TypeParameters.IsEmpty && !f.Constructs && f.Parameters.Length == 1
                        && (f.Return is ObjectType || f.Return is ClassType made && made.Name == r.Class)
                    : r.Role == RootRoles.FreeInstance
                    ? f.Kind == FunctionKind.Virtual && !f.IsClassSide && f.Owner == r.Class && f.TypeParameters.IsEmpty && !f.Constructs && f.Return is VoidType
                        && f.Parameters is [{ ByRef: false, Type: ClassType freed }] && freed.Name == r.Class
                    : f.Kind is FunctionKind.Static or FunctionKind.Instance && f.TypeParameters.IsEmpty && f.Return is VoidType
                        && f.Parameters is [{ ByRef: false } only] && (only.Type is ObjectType || only.Type is ClassType c && c.Name == r.Class);
                if (!shaped && RootRoles.IsRole(r.Role))
                    Error("NCP0037", r.Role switch
                    {
                        RootRoles.NewInstance => $"the root method '{r.Function}' for NewInstance must be a class-side virtual function of '{r.Class}' of only its handle, that returns an object of '{r.Class}'",
                        RootRoles.FreeInstance => $"the root method '{r.Function}' for FreeInstance must be a virtual function of '{r.Class}' of only the object, that returns void",
                        _ => RootRoles.IsVirtual(r.Role)
                            ? $"the root method '{r.Function}' for {r.Role} must be a virtual function of '{r.Class}' of System.Object's {r.Role}'s parameters and result"
                            : $"the root method '{r.Function}' for {r.Role} must be a static or instance function of only the object, of '{r.Class}', that returns void",
                    });
            }
            var paired = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in m.RootMethods)
            {
                if (r.Role is not (RootRoles.NewInstance or RootRoles.FreeInstance) || !paired.Add(r.Class)) continue;
                var missing = ((string[])[RootRoles.NewInstance, RootRoles.FreeInstance, RootRoles.Free, RootRoles.Unconstructed]).Where(n => !roles.Contains((r.Class, n))).ToList();
                if (missing.Count > 0)
                    Error("NCP0037", $"the class '{r.Class}' names a root method for {r.Role} but none for {string.Join(" or ", missing)}: a root that names NewInstance or FreeInstance names both, and Free and Unconstructed");
            }
            foreach (var i in m.Interfaces)
                if (i.Guid is { } guid && (i.ComId is not null || !System.Guid.TryParseExact(guid, "D", out _)))
                    Error("NCP0037", $"the interface '{i.Name}' has the GUID '{guid}', not one of the form 00000000-0000-0000-0000-000000000000 of an interface that is not a COM one");
        }

        /// <summary>
        /// Checks Module.ExceptionModel and Module.ExceptionHooks ("Across" slice 8, pascal-csharp-across-draft.md, section 10).
        /// </summary>
        void CheckExceptionModel(Module m)
        {
            if (m.ExceptionModel is { } em)
            {
                if (!_classes.TryGetValue(em.Class, out var exClass) || !exClass.TypeParameters.IsEmpty)
                    Error("NCP0037", $"exception model class '{em.Class}' must be a non-generic class of the module");
                else
                {
                    if (em.MessageField is { } mf && !exClass.Fields.Any(f => f.Name == mf && f.Type is StringType))
                        Error("NCP0037", $"exception model message field '{mf}' must be a string field of '{em.Class}'");
                    if (em.InnerField is { } inf && !exClass.Fields.Any(f => f.Name == inf && f.Type is ClassType c && c.Name == em.Class))
                        Error("NCP0037", $"exception model inner field '{inf}' must be a field of '{em.Class}' typed '{em.Class}'");
                    foreach (var (label, fn) in ((string, string?)[])[("message getter", em.MessageGetter), ("ToString", em.ToStringMethod), ("GetBaseException", em.GetBaseExceptionMethod), ("stack trace getter", em.StackTraceGetter)])
                        if (fn is not null && !_functions.ContainsKey(fn))
                            Error("NCP0037", $"exception model {label} '{fn}' is not a function of the module");
                    var roles = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var sc in em.SharedClasses)
                    {
                        if (string.IsNullOrEmpty(sc.Role)) Error("NCP0037", "shared exception role must be non-empty");
                        else if (!roles.Add(sc.Role)) Error("NCP0037", $"shared exception role '{sc.Role}' is listed twice");
                        if (!_classes.TryGetValue(sc.Class, out var shared) || !shared.TypeParameters.IsEmpty)
                            Error("NCP0037", $"shared exception class '{sc.Class}' for role '{sc.Role}' must be a non-generic class of the module");
                        else if (!DerivesFrom(sc.Class, em.Class))
                            Error("NCP0037", $"shared exception class '{sc.Class}' for role '{sc.Role}' must derive from '{em.Class}'");
                    }
                }
            }
            if (m.ExceptionHooks is { } eh)
            {
                foreach (var (label, fn) in ((string, string?)[])[("Thrown", eh.Thrown), ("Caught", eh.Caught), ("Released", eh.Released),
                    ("Acquired", eh.Acquired), ("Unacquired", eh.Unacquired), ("ClearRaised", eh.ClearRaised)])
                    if (fn is not null && (!_functions.TryGetValue(fn, out var f) || f.Kind != FunctionKind.Static || !f.TypeParameters.IsEmpty))
                        Error("NCP0037", $"exception hook {label} '{fn}' must be a non-generic static function of the module");
            }
        }

        /// <summary>
        /// The exports (TO-DO "Platform: DLLs Loaded by Any Program"): each of a static function, not generic, with a body, whose
        /// parameters are primitives or pointers by value, or any type by reference (an address), and whose result is a
        /// primitive, a pointer or void; by a name the linker's export option takes, an ordinal from 1 to 65535, or both, each
        /// name and ordinal once. The library notification is a static function of one int that returns void.
        /// </summary>
        void CheckExports(Module m)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var ordinals = new HashSet<int>();
            foreach (var e in m.Exports)
            {
                if (!_functions.TryGetValue(e.Function, out var f) || f.Kind != FunctionKind.Static || !f.TypeParameters.IsEmpty || f.IsAbstract || f.ImportLibrary is not null
                    || f.Parameters.Any(p => !p.ByRef && p.Type is not (PrimitiveType or PointerType) && !(p.Type is StructType ps && SystemStruct(ps)))
                    || f.Return is not (PrimitiveType or PointerType or VoidType) && !(f.Return is StructType rs && SystemStruct(rs)))
                    Error("NCP0030", $"the export '{e.Function}' must be a static function with a body that takes primitives, pointers, unmanaged structs and references and returns a primitive, a pointer, an unmanaged struct or void");
                else if (HasInPlace(f)) InPlaceRefused($"the export '{e.Function}'", null);
                if (e.Name is null && e.Ordinal == 0) Error("NCP0030", $"the export of '{e.Function}' has neither a name nor an ordinal");
                if (e.Name is { } name && (name.Length == 0 || name.Any(c => c <= ' ' || c > '~' || c is ',' or '=' or '"') || !names.Add(name)))
                    Error("NCP0030", $"the export name '{name}' is empty, has a space, a comma, an equals sign, a quote or a character beyond ASCII, or is exported twice");
                if (e.Ordinal != 0 && (e.Ordinal is < 1 or > 65535 || !ordinals.Add(e.Ordinal)))
                    Error("NCP0030", $"the export ordinal {e.Ordinal} is outside 1 to 65535 or is exported twice");
            }
            if (m.LibraryNotification is { } notification && (!_functions.TryGetValue(notification, out var notified) || notified.Kind != FunctionKind.Static
                    || notified.Parameters is not [{ Type: PrimitiveType { Kind: PrimitiveKind.I32 }, ByRef: false }] || notified.Return is not VoidType || !notified.TypeParameters.IsEmpty))
                Error("NCP0030", $"the library notification '{notification}' must be a static function of one int parameter that returns void");
        }

        /// <summary>
        /// Each value method is for a primitive type or string, implements a virtual method of the root class (the one the
        /// module names, or in a module that names none a class without a base: Module.IsRoot) once per type, and is a static
        /// function that takes the value, then the method's parameters after its receiver, and returns its result.
        /// </summary>
        void CheckValueMethods(ImmutableArray<ValueMethod> methods)
        {
            var seen = new HashSet<(HType, string)>();
            foreach (var v in methods)
            {
                _where = v.Function;
                if (v.Type is not (PrimitiveType or StringType or EnumType)) Error("NCP0006", $"a value method is for a primitive type, an enum or string, not {v.Type}");
                else if (!seen.Add((v.Type, v.Method))) Error("NCP0015", $"two value methods implement '{v.Method}' for {v.Type}");
                else if (!_functions.TryGetValue(v.Method, out var method) || method.Kind != FunctionKind.Virtual || method.Owner is not { } owner || !IsRootClass(owner))
                    Error("NCP0007", $"'{v.Method}' is not a virtual method of the root class");
                else if (!_functions.TryGetValue(v.Function, out var function) || function.Kind != FunctionKind.Static || function.Parameters.IsEmpty
                    || function.Parameters[0].Type != (v.Type is EnumType e ? e.Underlying : v.Type) || function.Parameters[0].ByRef
                    || !SameSignature(method, function, new Dictionary<string, HType>(StringComparer.Ordinal)))
                    Error("NCP0015", $"'{v.Function}' does not implement '{v.Method}' for {v.Type}");
            }
        }

        /// <summary>
        /// Arrays implement counted interfaces only. A generic entry is for a generic interface with one type parameter,
        /// the element type, and each implementing function is a static function with one type parameter whose first
        /// parameter is an array of it; a specialized entry names its element type, a constructed interface and static
        /// functions whose first parameter is an array of it. Every method of the interface has one implementation.
        /// </summary>
        void CheckArrayInterfaces(ImmutableArray<ArrayInterface> arrays)
        {
            foreach (var a in arrays)
            {
                _where = a.Interface;
                if (!_interfaces.TryGetValue(a.Interface, out var definition))
                {
                    Error("NCP0004", $"interface '{a.Interface}' is not defined");
                    continue;
                }
                if (!definition.Counted) Error("NCP0025", $"arrays implement '{a.Interface}', which is not counted");
                // A generic interface with one type parameter, their element type, or a non-generic one, whose functions
                // take the element type as theirs (IEnumerable; TO-DO "M6: Binder: Non-Generic Interfaces").
                if (a.Element is null ? definition.TypeParameters.Length > 1 : !definition.TypeParameters.IsEmpty)
                    Error("NCP0025", $"arrays implement '{a.Interface}' with {(a.Element is null ? "one type parameter, their element type, or none" : $"elements of {a.Element}")}");
                foreach (var method in definition.Methods)
                    if (a.Implementations.Count(i => i.InterfaceMethod == method) != 1) Error("NCP0025", $"arrays do not implement '{method}' once");
                foreach (var i in a.Implementations)
                {
                    if (i.Via is not null) Error("NCP0025", $"arrays implement '{i.InterfaceMethod}' via '{i.Via}': only a class's implementation has a via");
                    if (!definition.Methods.Contains(i.InterfaceMethod)) Error("NCP0025", $"'{i.InterfaceMethod}' is not a method of '{a.Interface}'");
                    HType? element = a.Element ?? (_functions.TryGetValue(i.Function, out var g) && g.TypeParameters.Length == 1 ? new TypeParameterType(g.TypeParameters[0].Name) : null);
                    if (!_functions.TryGetValue(i.Function, out var function) || function.Kind != FunctionKind.Static || element is null
                        || function.TypeParameters.Length != (a.Element is null ? 1 : 0) || function.Parameters.IsEmpty || function.Parameters[0].ByRef
                        || function.Parameters[0].Type != new ArrayType(element))
                        Error("NCP0025", $"'{i.Function}' does not implement '{i.InterfaceMethod}' for arrays");
                }
            }
        }

        /// <summary>
        /// Each value interface is for a primitive type, or a struct without type parameters that does not list the
        /// interface itself (C#'s decimal), and for a defined interface with as many type arguments as it has type
        /// parameters, once for each, whose bases the type implements too. Each of the interface's own methods has one
        /// implementation: a static function without type parameters that takes the value first, then the method's
        /// parameters after its receiver, and returns its result, as the constructed interface gives its type parameters.
        /// </summary>
        void CheckValueInterfaces(ImmutableArray<ValueInterface> values)
        {
            var seen = new HashSet<(HType, InterfaceType)>();
            var none = new Dictionary<string, HType>(StringComparer.Ordinal);
            foreach (var v in values)
            {
                _where = v.Interface.Name;
                // A string's and an enum's boxes' too (TO-DO "Native C#: Interfaces of Strings and Enum Boxes"); an enum's functions take its underlying type.
                if (!(v.Type is PrimitiveType or StringType or EnumType || v.Type is StructType { TypeArguments.IsEmpty: true } st && _structs.TryGetValue(st.Name, out var sd)
                    && sd.TypeParameters.IsEmpty && !StructImplements(sd, st, v.Interface)))
                    Error("NCP0006", $"a value interface is for a primitive type, string, an enum, or a struct that does not list it, not {v.Type}");
                if (!_interfaces.TryGetValue(v.Interface.Name, out var definition))
                {
                    Error("NCP0004", $"interface '{v.Interface.Name}' is not defined");
                    continue;
                }
                if (definition.TypeParameters.Length != v.Interface.TypeArguments.Length)
                {
                    Error("NCP0022", $"'{v.Interface.Name}' takes {definition.TypeParameters.Length} type arguments, not {v.Interface.TypeArguments.Length}");
                    continue;
                }
                if (!seen.Add((v.Type, v.Interface))) Error("NCP0015", $"{v.Type} implements {v.Interface} twice");
                foreach (var b in Generic.Bases(v.Interface, _interfaces).Where(b => !_valueInterfaces[v.Type].Contains(b)))
                    Error("NCP0015", $"{v.Type} implements {v.Interface}, but not its base {b}");
                var map = Generic.Map(definition.TypeParameters, v.Interface.TypeArguments);
                foreach (var method in definition.Methods)
                    if (v.Implementations.Count(i => i.InterfaceMethod == method) != 1) Error("NCP0015", $"{v.Type} does not implement '{method}' once");
                foreach (var i in v.Implementations)
                {
                    if (i.Via is not null) Error("NCP0015", $"{v.Type} implements '{i.InterfaceMethod}' via '{i.Via}': only a class's implementation has a via");
                    // An interface's static member (TO-DO "Native C#: Generic Math"): a static function that takes the
                    // member's parameters, all of them, and returns its result; a generic member's (CreateChecked<TOther>)
                    // takes as many type parameters, its own in their places (TO-DO "Native C#: Generic Math's Conversions").
                    if (_functions.TryGetValue(i.InterfaceMethod, out var member) && member.Kind == FunctionKind.Static && member.Owner == v.Interface.Name)
                    {
                        if (!_functions.TryGetValue(i.Function, out var implementing) || implementing.Kind != FunctionKind.Static
                            || implementing.TypeParameters.Length != member.TypeParameters.Length
                            || !SameParameters(member, map, implementing, Generic.Map(implementing.TypeParameters, [.. member.TypeParameters.Select(p => (HType)new TypeParameterType(p.Name))])))
                            Error("NCP0015", $"'{i.Function}' does not implement '{i.InterfaceMethod}' for {v.Type}");
                        continue;
                    }
                    if (!definition.Methods.Contains(i.InterfaceMethod) || !_functions.TryGetValue(i.InterfaceMethod, out var method))
                        Error("NCP0015", $"'{i.InterfaceMethod}' is not a method of '{v.Interface.Name}'");
                    else if (!_functions.TryGetValue(i.Function, out var function) || function.Kind != FunctionKind.Static || !function.TypeParameters.IsEmpty
                        || function.Parameters.IsEmpty || function.Parameters[0].ByRef || function.Parameters[0].Type != (v.Type is EnumType valued ? valued.Underlying : v.Type)
                        || !SameSignature(method, map, function, none))
                        Error("NCP0015", $"'{i.Function}' does not implement '{i.InterfaceMethod}' for {v.Type}");
                }
            }
        }

        /// <summary>Whether a primitive type, C#'s decimal, string or an enum implements an interface by the module's value interfaces: one listed, or a base of one.</summary>
        bool ValueImplements(HType type, InterfaceType target)
        {
            if (!_valueInterfaces.TryGetValue(type, out var implemented)) return false;
            foreach (var i in implemented) if (i == target || Generic.Bases(i, _interfaces).Contains(target)) return true;
            return false;
        }

        /// <summary>A counted type: a string, an array, an object reference or a delegate, a counted interface's reference, or a counted class's.</summary>
        bool Counted(HType t) => t.IsCounted || t is InterfaceType i && _interfaces.TryGetValue(i.Name, out var definition) && (definition.Counted || definition.ComId is not null)
            || t is ClassType c && _classes.TryGetValue(c.Name, out var counted) && counted.Counted;

        /// <summary>A COM interface's reference (InterfaceDef.ComId).</summary>
        bool IsCom(HType t) => t is InterfaceType i && _interfaces.TryGetValue(i.Name, out var definition) && definition.ComId is not null;

        /// <summary>A COM interface of IUnknown's ID (InterfaceDef.IsUnknown).</summary>
        bool IsUnknownCom(HType t) => t is InterfaceType i && _interfaces.TryGetValue(i.Name, out var definition) && definition.IsUnknown;

        /// <summary>Whether a class or a base lists a COM interface, whose objects then have a first COM interface.</summary>
        bool ListsCom(string className)
        {
            for (string? c = className; c is not null && _classes.TryGetValue(c, out var definition); c = definition.Base)
                if (definition.Interfaces.Any(i => _interfaces.TryGetValue(i, out var listed) && listed.ComId is not null)) return true;
            return false;
        }

        bool NativeStructField(HType t, int depth) => t switch
        {
            PrimitiveType { Kind: PrimitiveKind.Bool } => false,
            PrimitiveType or EnumType or PointerType => true,
            FixedBufferType fb => depth < 32 && NativeStructField(fb.Element, depth + 1),
            StructType inner => NativeStruct(inner, depth + 1),
            _ => false,
        };

        /// <summary>An unmanaged blittable struct that a system import may pass or return by value.</summary>
        bool NativeStruct(StructType s, int depth = 0) => depth < 32 && s.TypeArguments.IsEmpty
            && _structs.TryGetValue(s.Name, out var definition)
            && definition.Finalizer is null && definition.ValueInitializer is null
            && definition.Assigner is null && definition.ObjectField is null
            && definition.Fields.All(f => NativeStructField(f.Type, depth + 1));

        bool SystemStructField(HType t, int depth) => t switch
        {
            PrimitiveType or EnumType or PointerType => true,
            FixedBufferType fb => depth < 32 && SystemStructField(fb.Element, depth + 1),
            StructType inner => SystemStruct(inner, depth + 1),
            _ => false,
        };

        /// <summary>An unmanaged blittable struct that an export, unmanaged callback or native delegate may pass or return by value.</summary>
        bool SystemStruct(StructType s, int depth = 0) => depth < 32 && s.TypeArguments.IsEmpty
            && _structs.TryGetValue(s.Name, out var definition)
            && definition.Finalizer is null && definition.ValueInitializer is null
            && definition.Assigner is null && definition.ObjectField is null
            && definition.Fields.All(f => SystemStructField(f.Type, depth + 1));

        /// <summary>
        /// What a COM interface's method, or a system library's function, takes and returns (TO-DO "Platform: COM Interface Pointers
        /// and Imports by Ordinal"): primitives but bool, whose size Windows does not fix, enums, pointers and COM references; by
        /// reference, those and structs without counted fields or references, whose place's address is passed.
        /// </summary>
        bool Native(HType t, bool byRef) => t switch
        {
            PrimitiveType { Kind: PrimitiveKind.Bool } => false,
            PrimitiveType or EnumType or PointerType => true,
            InterfaceType => IsCom(t),
            StructType s => byRef && NativeStruct(s),
            _ => false,
        };

        /// <summary>
        /// A struct that carries its own object (NCP0033; TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters"): its
        /// ObjectField a field of type object; its ObjectCast and ObjectTest, only with an ObjectField, static functions with the
        /// struct's type parameters, of one object parameter, that return the struct and a bool.
        /// </summary>
        void CheckObjectStruct(StructDef s)
        {
            if (s.ObjectField is { } field && !s.Fields.Any(f => f.Name == field && f.Type is ObjectType))
                Error("NCP0033", $"the object field '{field}' of '{s.Name}' is not a field of type object", s.Span);
            if (s.ObjectField is null && (s.ObjectCast is not null || s.ObjectTest is not null))
                Error("NCP0033", $"'{s.Name}' names an object cast or test without an object field", s.Span);
            bool Fits(string name, Func<HType, bool> returns) => _functions.TryGetValue(name, out var f) && f.Kind == FunctionKind.Static && !f.IsAbstract
                && f.TypeParameters.Length == s.TypeParameters.Length && f.Parameters is [{ ByRef: false, Type: ObjectType }] && returns(f.Return);
            if (s.ObjectCast is { } cast && !Fits(cast, r => r is StructType t && t.Name == s.Name && t.TypeArguments.Length == s.TypeParameters.Length))
                Error("NCP0033", $"the object cast '{cast}' of '{s.Name}' must be a static function with the struct's type parameters, of one object parameter, that returns the struct", s.Span);
            if (s.ObjectTest is { } test && !Fits(test, r => r == HType.Bool))
                Error("NCP0033", $"the object test '{test}' of '{s.Name}' must be a static function with the struct's type parameters, of one object parameter, that returns a bool", s.Span);
        }

        /// <summary>A query method's interface ID parameter (InterfaceDef.Query): its address, a pointer, or a struct by reference.</summary>
        static bool QueriedId(Parameter p) => p.ByRef ? p.Type is StructType : p.Type is PointerType;

        /// <summary>
        /// A COM interface (NCP0032): a registry-form interface ID, no type parameters, not counted as the platform's interfaces are,
        /// at most one base, itself COM, and methods that are abstract virtual functions without type parameters, of the interface's
        /// receiver, that take and return what Native allows; one of IUnknown's ID (InterfaceDef.IsUnknown) neither methods of its own
        /// nor a base, since every COM reference converts to it without a query, and a call of a method of its own would use a slot
        /// the object's table need not have (TO-DO-PAS "Platform: A Class or a COM Reference Converted to COM's IUnknown Without a
        /// Query").
        /// </summary>
        void CheckComInterface(InterfaceDef i)
        {
            if (!System.Guid.TryParseExact(i.ComId, "D", out _)) Error("NCP0032", $"the COM interface '{i.Name}' has the interface ID '{i.ComId}', not one of the form 00000000-0000-0000-0000-000000000000");
            if (!i.TypeParameters.IsEmpty) Error("NCP0032", $"the COM interface '{i.Name}' is generic");
            if (i.Counted) Error("NCP0032", $"the COM interface '{i.Name}' is counted as arrays' interfaces are; its references are counted by AddRef and Release");
            if (i.Bases.Length > 1 || i.Bases is [var single] && (!IsCom(single) || !single.TypeArguments.IsEmpty))
                Error("NCP0032", $"the COM interface '{i.Name}' has a base that is not a COM interface, or more than one");
            if (i.IsUnknown && (!i.Methods.IsEmpty || !i.Bases.IsEmpty)) Error("NCP0032", $"'{i.Name}' is a COM interface of IUnknown's ID with methods or a base");
            foreach (var name in i.Methods)
            {
                if (!_functions.TryGetValue(name, out var method)) continue;
                if (method.Kind != FunctionKind.Virtual || !method.IsAbstract || !method.TypeParameters.IsEmpty || method.ReturnsByRef
                    || method.Parameters.IsEmpty || method.Parameters[0] is not { ByRef: false, Type: InterfaceType receiver } || receiver.Name != i.Name
                    || method.Parameters.Skip(1).Any(p => !Native(p.Type, p.ByRef)) || method.Return is not VoidType && !Native(method.Return, false))
                    Error("NCP0032", $"the COM interface's method '{name}' is not an abstract virtual function of the interface's receiver that takes and returns primitives but bool, enums, pointers and COM references, or by reference those and structs without references", method.Span);
            }
        }

        /// <summary>Whether arrays of an element type implement an interface: by a generic entry before specialization, by their own after it.</summary>
        bool ArrayImplements(ArrayType array, InterfaceType i) => _arrayInterfaces.TryGetValue(i.Name, out var arrays) && arrays.Any(a =>
            // An enum argument is the array's element as it is (TO-DO "Native C#: Arrays of Enums Through Non-Generic Interfaces").
            a.Element is null ? i.TypeArguments is [var argument] ? argument == array.Element : i.TypeArguments.IsEmpty : i.TypeArguments.IsEmpty && a.Element == array.Element);

        /// <summary>Whether a class of the module is its root (Module.IsRoot).</summary>
        bool IsRootClass(string name) => _classes.TryGetValue(name, out var c) && m.IsRoot(c);

        /// <summary>
        /// Each method of each interface the struct implements has one implementing function, and so may each of the root
        /// class's virtual methods (a virtual function of the root, Module.IsRoot): an instance function of the struct,
        /// whose receiver is the struct's place, with the method's parameters after the receiver, and its result.
        /// </summary>
        void CheckImplementations(StructDef s)
        {
            var none = new Dictionary<string, HType>(StringComparer.Ordinal);
            for (int k = 0; k < s.Implementations.Length; k++)
                if (ImplementationAmong(s.Implementations, k, s.Implementations[k].InterfaceMethod, s.Implementations[k].InterfaceTypeArguments) is not null)
                    Error("NCP0015", $"two implementations of '{s.Implementations[k].InterfaceMethod}'", s.Span);
            var required = Implemented(s.Interfaces, s.ConstructedInterfaces, none).Where(i => _interfaces.ContainsKey(i.Name))
                .SelectMany(i => _interfaces[i.Name].Methods.Select(m => (Method: m, i.Arguments, Map: Generic.Map(_interfaces[i.Name].TypeParameters, i.Arguments)))).ToList();
            foreach (var (m, arguments, _) in required.Where(r => ImplementationOf(s.Implementations, r.Method, r.Arguments) is null))
                Error("NCP0015", $"no implementation of '{m}'{Generic.Display(arguments)}", s.Span);
            foreach (var entry in s.Implementations)
            {
                var (m, name) = (entry.InterfaceMethod, entry.Function);
                if (entry.Via is not null)
                {
                    Error("NCP0015", $"struct '{s.Name}' implements '{m}' via '{entry.Via}': only a class's implementation has a via", s.Span);
                    continue;
                }
                if (!_functions.TryGetValue(m, out var method) || !_functions.TryGetValue(name, out var function))
                {
                    Error("NCP0007", $"'{m}' or its implementation '{name}' is not a function of the module", s.Span);
                    continue;
                }
                if (method.Kind == FunctionKind.Static)
                {
                    CheckStaticImplementation(Implemented(s.Interfaces, s.ConstructedInterfaces, none), entry, method, function, s.Name, none, s.Span);
                    continue;
                }
                if (IsInterfaceGeneric(method))
                {
                    if (function.Kind != FunctionKind.Instance || function.Owner != s.Name || function.Parameters.IsEmpty || !function.Parameters[0].ByRef)
                        Error("NCP0015", $"'{name}' does not implement '{m}'", s.Span);
                    else CheckGenericImplementation(Implemented(s.Interfaces, s.ConstructedInterfaces, none), entry, method, function, none, s.Span);
                    continue;
                }
                var interfaceMap = required.FirstOrDefault(r => r.Method == m && r.Arguments.SequenceEqual(entry.InterfaceTypeArguments)).Map;
                if (interfaceMap is null && !(entry.InterfaceTypeArguments.IsEmpty && method.Kind == FunctionKind.Virtual && method.Owner is { } owner
                    && IsRootClass(owner)))
                    Error("NCP0015", $"'{m}' is neither a method of the struct's interfaces nor a virtual method of the root class", s.Span);
                else if (function.Kind != FunctionKind.Instance || function.Owner != s.Name || function.Parameters.IsEmpty || !function.Parameters[0].ByRef
                    || !SameSignature(method, interfaceMap ?? none, function, none))
                    Error("NCP0015", $"'{name}' does not implement '{m}'", s.Span);
            }
        }

        /// <summary>
        /// Each method of each interface the class implements, its bases' included, has one implementing function: an
        /// instance or virtual function of the class or a base, with the method's parameters after the receiver, and
        /// its result.
        /// </summary>
        void CheckImplementations(ClassDef c, HashSet<string> chain)
        {
            for (int k = 0; k < c.Implementations.Length; k++)
                if (c.Implementations[k].Via is null
                    && ImplementationAmong(c.Implementations, k, c.Implementations[k].InterfaceMethod, c.Implementations[k].InterfaceTypeArguments) is not null)
                    Error("NCP0015", $"two implementations of '{c.Implementations[k].InterfaceMethod}'", c.Span);
            if (SelfType(c.Name) is not ClassType self) return;
            // The interfaces of the class and its bases, constructed as the class constructs its bases.
            var implemented = new List<(string Name, ImmutableArray<HType> Arguments)>();
            foreach (var k in Chain(self).Take(chain.Count))
                if (_classes.TryGetValue(k.Name, out var kd))
                    foreach (var i in Implemented(kd.Interfaces, kd.ConstructedInterfaces, Generic.Map(kd.TypeParameters, k.TypeArguments)))
                        if (!implemented.Any(x => x.Name == i.Name && x.Arguments.SequenceEqual(i.Arguments))) implemented.Add(i);
            foreach (var (i, arguments) in implemented)
            {
                if (!_interfaces.TryGetValue(i, out var definition)) continue;
                var interfaceMap = Generic.Map(definition.TypeParameters, arguments);
                foreach (var m in definition.Methods)
                {
                    if (ImplementationOf(c.Implementations, m, arguments) is not { Function: var name }) { Error("NCP0015", $"no implementation of '{m}'{Generic.Display(arguments)}", c.Span); continue; }
                    if (!_functions.TryGetValue(m, out var method) || !_functions.TryGetValue(name, out var function))
                    {
                        Error("NCP0007", $"'{m}' or its implementation '{name}' is not a function of the module", c.Span);
                        continue;
                    }
                    // The implementation's signature as the class sees it: a generic base's, with the class's type arguments.
                    if (function.Kind is not (FunctionKind.Instance or FunctionKind.Virtual) || function.Owner is null
                        || Upcast(self, function.Owner) is not { } view
                        || !SameSignature(method, interfaceMap, function, Generic.Map(ClassParameters(function.Owner), view.TypeArguments)))
                        Error("NCP0015", $"'{name}' does not implement '{m}'", c.Span);
                }
            }
            CheckImplementationsVia(c, self, implemented);
            // An interface's static members the class implements, which no table holds (TO-DO "Native C#: Generic Math").
            foreach (var entry in c.Implementations)
                if (_functions.TryGetValue(entry.InterfaceMethod, out var method) && method.Kind == FunctionKind.Static && _functions.TryGetValue(entry.Function, out var function))
                {
                    var view = function.Owner is { } functionOwner ? Upcast(self, functionOwner) : null;
                    CheckStaticImplementation(implemented, entry, method, function, view?.Name ?? c.Name,
                        view is null ? new Dictionary<string, HType>(StringComparer.Ordinal) : Generic.Map(ClassParameters(view.Name), view.TypeArguments), c.Span);
                }
            // Its implementations of interfaces' generic methods, each a generic function of the class or a base (TO-DO "Native C#:
            // Generic Methods Through Interfaces").
            foreach (var entry in c.Implementations)
                if (_functions.TryGetValue(entry.InterfaceMethod, out var generic) && IsInterfaceGeneric(generic) && _functions.TryGetValue(entry.Function, out var function))
                {
                    if (function.Kind is not (FunctionKind.Instance or FunctionKind.Virtual) || function.Owner is null || Upcast(self, function.Owner) is not { } view)
                        Error("NCP0015", $"'{entry.Function}' does not implement '{entry.InterfaceMethod}'", c.Span);
                    else CheckGenericImplementation(implemented, entry, generic, function, Generic.Map(ClassParameters(view.Name), view.TypeArguments), c.Span);
                }
        }

        /// <summary>
        /// A class's implementations via an interface (Implementation.Via; TO-DO-PAS "Platform: An Interface's Base Methods Implemented
        /// per Derived Interface"): each after its method's own implementation, once per method and interface, for a method of no
        /// type arguments and not generic; the interface one the class or a base implements, not generic; its function an instance
        /// or virtual function of the class or a base that implements the method as the method's own implementation would. Via an
        /// interface that is not COM, the method is of the interface itself or of one of its bases, an interface's retain, release
        /// or query among them, which then count that interface's references (TO-DO "Platform: Retain, Release and Query Taken per
        /// Table via Its Listed Interface"); via a COM interface, one the class or a base lists, whose table it then fills, the method
        /// is an interface's retain, release or query, the AddRef, Release and QueryInterface of that table.
        /// </summary>
        void CheckImplementationsVia(ClassDef c, ClassType self, List<(string Name, ImmutableArray<HType> Arguments)> implemented)
        {
            var none = new Dictionary<string, HType>(StringComparer.Ordinal);
            for (int k = 0; k < c.Implementations.Length; k++)
            {
                var entry = c.Implementations[k];
                if (entry.Via is not { } via) continue;
                var (m, name) = (entry.InterfaceMethod, entry.Function);
                if (!entry.InterfaceTypeArguments.IsEmpty || ImplementationAmong(c.Implementations, k, m, []) is null)
                {
                    Error("NCP0015", $"the implementation of '{m}' via '{via}' does not follow the method's own implementation, of no type arguments", c.Span);
                    continue;
                }
                if (c.Implementations.Take(k).Any(x => x.Via == via && x.InterfaceMethod == m))
                {
                    Error("NCP0015", $"two implementations of '{m}' via '{via}'", c.Span);
                    continue;
                }
                if (!implemented.Any(x => x.Name == via && x.Arguments.IsEmpty) || !_interfaces.TryGetValue(via, out var viaDefinition)
                    || !viaDefinition.TypeParameters.IsEmpty
                    || viaDefinition.ComId is not null && !Chain(self).Any(x => _classes.TryGetValue(x.Name, out var listing) && listing.Interfaces.Contains(via)))
                {
                    Error("NCP0015", $"'{via}' is not an interface of the class of no type parameters, and listed by the class or a base where it is COM, for the implementation of '{m}'", c.Span);
                    continue;
                }
                if (!_functions.TryGetValue(m, out var method) || !_functions.TryGetValue(name, out var function))
                {
                    Error("NCP0007", $"'{m}' or its implementation '{name}' via '{via}' is not a function of the module", c.Span);
                    continue;
                }
                if (method.Kind != FunctionKind.Virtual || !method.TypeParameters.IsEmpty || method.Owner is not { } owner
                    || !_interfaces.TryGetValue(owner, out var ownerDefinition) || !ownerDefinition.TypeParameters.IsEmpty
                    || (viaDefinition.ComId is null
                        ? owner != via && !Generic.Bases(new InterfaceType(via), _interfaces).Any(b => b.Name == owner)
                        : !_interfaces.Values.Any(d => d.Retain == m || d.Release == m || d.Query == m)))
                {
                    Error("NCP0015", viaDefinition.ComId is null ? $"'{m}' is not a method of '{via}' or of its bases that a table of it takes via the interface"
                        : $"'{m}' is not an interface's retain, release or query, which alone a COM table takes via its interface '{via}'", c.Span);
                    continue;
                }
                if (function.Kind is not (FunctionKind.Instance or FunctionKind.Virtual) || function.Owner is null
                    || Upcast(self, function.Owner) is not { } view
                    || !SameSignature(method, none, function, Generic.Map(ClassParameters(function.Owner), view.TypeArguments)))
                    Error("NCP0015", $"'{name}' does not implement '{m}' via '{via}'", c.Span);
            }
        }

        /// <summary>Whether a function is a generic method of an interface, each instantiation of which is a method of the interface's table.</summary>
        bool IsInterfaceGeneric(Function f) => f.Kind == FunctionKind.Virtual && !f.TypeParameters.IsEmpty && f.Owner is { } owner && _interfaces.ContainsKey(owner);

        /// <summary>
        /// An implementation of an interface's generic method (TO-DO "Native C#: Generic Methods Through Interfaces"), before the
        /// specialization pass instantiates both: a function of as many type parameters, which takes the method's parameters
        /// after the receiver and returns its result, the interface as the type constructs it and the method's type parameters the function's.
        /// </summary>
        void CheckGenericImplementation(IEnumerable<(string Name, ImmutableArray<HType> Arguments)> implemented, Implementation entry, Function method,
            Function function, IReadOnlyDictionary<string, HType> functionMap, SourceSpan? span)
        {
            var constructed = implemented.FirstOrDefault(i => i.Name == method.Owner && i.Arguments.SequenceEqual(entry.InterfaceTypeArguments));
            if (constructed.Name is null || !_interfaces.TryGetValue(constructed.Name, out var definition))
            {
                Error("NCP0015", $"'{entry.InterfaceMethod}'{Generic.Display(entry.InterfaceTypeArguments)} is not a method of the type's interfaces", span);
                return;
            }
            if (function.TypeParameters.Length != method.TypeParameters.Length)
            {
                Error("NCP0015", $"'{entry.Function}' has {function.TypeParameters.Length} type parameters, and '{entry.InterfaceMethod}' {method.TypeParameters.Length}", span);
                return;
            }
            var map = Generic.Map(definition.TypeParameters, constructed.Arguments);
            foreach (var (theirs, mine) in method.TypeParameters.Zip(function.TypeParameters)) map[theirs.Name] = new TypeParameterType(mine.Name);
            if (!SameSignature(method, map, function, functionMap)) Error("NCP0015", $"'{entry.Function}' does not implement '{entry.InterfaceMethod}'", span);
        }

        /// <summary>
        /// An implementation of an interface's static member (TO-DO "Native C#: Generic Math"): a static function of the type,
        /// or of a base class, that takes the member's parameters, all of them, and returns its result, the interface as the
        /// type constructs it. A static member need not be implemented: a static virtual one has the interface's body.
        /// </summary>
        void CheckStaticImplementation(IEnumerable<(string Name, ImmutableArray<HType> Arguments)> implemented, Implementation entry, Function method,
            Function function, string owner, IReadOnlyDictionary<string, HType> functionMap, SourceSpan? span)
        {
            var constructed = implemented.FirstOrDefault(i => i.Name == method.Owner && i.Arguments.SequenceEqual(entry.InterfaceTypeArguments));
            if (constructed.Name is null || !_interfaces.TryGetValue(constructed.Name, out var definition))
            {
                Error("NCP0015", $"'{entry.InterfaceMethod}'{Generic.Display(entry.InterfaceTypeArguments)} is not a member of the type's interfaces", span);
                return;
            }
            var map = Generic.Map(definition.TypeParameters, constructed.Arguments);
            if (function.Kind != FunctionKind.Static || function.Owner is { } functionOwner && functionOwner != owner || !SameParameters(method, map, function, functionMap))
                Error("NCP0015", $"'{entry.Function}' does not implement '{entry.InterfaceMethod}'", span);
        }

        /// <summary>Whether two functions take the same parameters, all of them, and return the same, each seen through its map: a static member's implementation.</summary>
        static bool SameParameters(Function f, IReadOnlyDictionary<string, HType> fMap, Function o, IReadOnlyDictionary<string, HType> oMap) => SameFrom(0, f, fMap, o, oMap);

        void CheckType(HType t, SourceSpan? span)
        {
            var distinctAllowed = _distinctAllowed;
            _distinctAllowed = false;
            switch (t)
            {
                // A DistinctType (generics' section 12.2): only a type argument, the type of a TypeFact or a TypeName, or an entry
                // of type information, or an array's element at any depth in one of those places (ArrayType below); over a type
                // that is not one; resolved by the pass (NCP0042).
                case DistinctType dt:
                    if (!distinctAllowed) Error("NCP0042", $"the distinct type {dt} is only a type argument, the type of a type fact or a type name, or type information's, or an array's element in one of those", span);
                    if (_inTypeInfos) _used.Add(Capabilities.GenericTypeFacts);
                    else Resolved($"the distinct type {dt}", span);
                    if (dt.Underlying is DistinctType) Error("NCP0042", $"the distinct type {dt} is over another distinct type, {dt.Underlying}", span);
                    else if (dt.Underlying is VoidType or NullType) Error("NCP0042", $"the distinct type {dt} is over {dt.Underlying}", span);
                    else CheckType(dt.Underlying, span);
                    foreach (var a in dt.TypeArguments)
                    {
                        _distinctAllowed = true;
                        CheckType(a, span);
                        if (a is VoidType or NullType) Error("NCP0022", $"{a} is not a type argument", span);
                    }
                    break;
                case ClassType ct when !_classes.ContainsKey(ct.Name): Error("NCP0004", $"class '{ct.Name}' is not defined", span); break;
                case StructType st when !_structs.ContainsKey(st.Name): Error("NCP0004", $"struct '{st.Name}' is not defined", span); break;
                case InterfaceType it when !_interfaces.ContainsKey(it.Name): Error("NCP0004", $"interface '{it.Name}' is not defined", span); break;
                case ClassType ct: CheckConstruction(_classes[ct.Name].TypeParameters, ct.TypeArguments, "class", ct.Name, span); break;
                // A class handle (Documents/architecture/object-model-v1-draft.md, section 4.2): of a class of the module.
                case ClassHandleType ht:
                    _used.Add(Capabilities.ClassHandles);
                    if (!_classes.TryGetValue(ht.Class, out var handled)) Error("NCP0038", $"a handle of '{ht.Class}', which is not a class of the module", span);
                    else CheckConstruction(handled.TypeParameters, ht.TypeArguments, "class", ht.Class, span);
                    break;
                case StructType st: CheckConstruction(_structs[st.Name].TypeParameters, st.TypeArguments, "struct", st.Name, span); break;
                case InterfaceType it: CheckConstruction(_interfaces[it.Name].TypeParameters, it.TypeArguments, "interface", it.Name, span); break;
                case TypeParameterType tp:
                    _used.Add(Capabilities.GenericTemplates);
                    if (!_scope.ContainsKey(tp.Name)) Error("NCP0004", $"type parameter '{tp.Name}' is not in scope", span);
                    break;
                case PointerType pt:
                    // Any defined type: C# points only at unmanaged values, which its frontend checks, but generic code
                    // (the core's spans over pointers) has pointers to T in branches that never run for references.
                    if (pt.Element is not VoidType) CheckType(pt.Element, span);
                    break;
                case VectorType vt:
                    if (vt.Bits is not (64 or 128 or 256) || vt.Element is not TypeParameterType && VectorType.ElementBytes(vt.Element, pointerSize) is null)
                        Error("NCP0006", $"a vector of {vt.Bits} bits of {vt.Element}", span);
                    CheckType(vt.Element, span);
                    break;
                case FixedBufferType fb:
                    if (fb.Element is not PrimitiveType || fb.Length <= 0) Error("NCP0006", $"a fixed-size buffer of {fb.Length} {fb.Element}", span);
                    break;
                case NullableType nt:
                    if (nt.Value is not (PrimitiveType or StructType) && !IsValueParameter(nt.Value)) Error("NCP0006", $"a nullable holds a value type, not {nt.Value}", span);
                    CheckType(nt.Value, span);
                    break;
                case ArrayType at:
                    _used.Add(Capabilities.Arrays);
                    // An array of a counted interface's references releases each one's object as its table says. Its element may be
                    // a DistinctType where the array may be one (generics' section 12.2: `Unit.TCount[]` as a type argument).
                    _distinctAllowed = distinctAllowed;
                    CheckType(at.Element, span);
                    break;
                case DelegateType dt:
                    _used.Add(Capabilities.Delegates);
                    if (dt.CallingConvention is < CallConvention.Default or > CallConvention.Safecall)
                        Error("NCP0006", $"delegate type has unknown calling convention {dt.CallingConvention}", span);
                    foreach (var p in dt.Parameters) CheckType(p, span);
                    CheckType(dt.Return, span);
                    if (!dt.InPlaceWhereInMemory.IsDefaultOrEmpty) CheckInPlaceDelegate(dt, span);
                    break;
                case StringType: _used.Add(Capabilities.Strings); break;
                case EnumType et when et.Underlying.Kind is not (PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.I16 or PrimitiveKind.U16
                    or PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.I64 or PrimitiveKind.U64):
                    Error("NCP0006", $"enum {et.Name} needs an integer underlying type, not {et.Underlying}", span);
                    break;
            }
        }

        void CheckFunction(Function f)
        {
            _where = f.Name;
            _function = f;
            Scope(OwnerTypeParameters(f).AddRange(f.TypeParameters), f.Span);
            // The variables' table and the labels' scopes are cleared for each function rather than made anew, the table made
            // anew only after a function of many variables, whose buckets every clearing would go through: a table for each
            // function was a quarter of what verifying the specialized module allocated on the CLR (TO-DO "Self-Hosting:
            // Specialization and HNIR's Forms Natively at Speed").
            if (_vars.Count > 64) _vars = new(StringComparer.Ordinal);
            else _vars.Clear();
            _catchDepth = 0;
            _loopDepth = _breakDepth = 0;
            _labelScopes.Clear();
            _functionLabels = null;
            CollectLabels(f.Body);
            foreach (var p in f.Parameters)
            {
                CheckType(p.Type, f.Span);
                if (!_vars.TryAdd(p.Name, p.Type)) Error("NCP0003", $"duplicate parameter '{p.Name}'", f.Span);
                if (p.Debug is { } debug) CheckVariableDebug(p.Name, p.Type, debug, f.Span);
            }
            // A parameter passed in place where in memory (Parameter.InPlaceWhereInMemory; NCP0043): read only, in a module that declares
            // the capability, which the specialization pass resolves, so that none is left after it; never by reference, never a receiver.
            _readOnly.Clear();
            for (var i = 0; i < f.Parameters.Length; i++)
            {
                var p = f.Parameters[i];
                if (!p.InPlaceWhereInMemory) continue;
                _readOnly.Add(p.Name);
                _used.Add(Capabilities.InPlaceParameters);
                if (!m.Capabilities.Contains(Capabilities.InPlaceParameters))
                    Error("NCP0043", $"the parameter '{p.Name}' is passed in place where in memory, only in a module that declares {Capabilities.InPlaceParameters}, which the specialization pass resolves", f.Span);
                if (p.ByRef) Error("NCP0043", $"the parameter '{p.Name}' is passed in place where in memory and by reference", f.Span);
                if (i == 0 && f.Kind != FunctionKind.Static) Error("NCP0043", $"the receiver '{p.Name}' is passed in place where in memory", f.Span);
            }
            if (_readOnly.Count > 0 && (f.ImportLibrary is not null || f.Owner is { } comOwner && _interfaces.TryGetValue(comOwner, out var com) && com.ComId is not null))
                InPlaceRefused(f.ImportLibrary is not null ? $"the function of a system library '{f.Name}'" : $"the COM interface's method '{f.Name}'", f.Span);
            foreach (var l in f.Locals)
            {
                CheckType(l.Type, f.Span);
                if (!_vars.TryAdd(l.Name, l.Type)) Error("NCP0003", $"duplicate local '{l.Name}'", f.Span);
                if (l.Debug is { } debug) CheckVariableDebug(l.Name, l.Type, debug, f.Span);
            }
            CheckType(f.Return, f.Span);
            // Its language, where it is not its module's (Documents/architecture/native-debug-info-v1-draft.md, section 4.5).
            if (f.Language is "") Error("NCP0040", $"the function '{f.Name}' names its language by an empty ID", f.Span);
            if (f.CallingConvention is < CallConvention.Default or > CallConvention.Safecall)
                Error("NCP0006", $"the function '{f.Name}' has unknown calling convention {f.CallingConvention}", f.Span);
            if (f.PreserveNone && f.CallingConvention != CallConvention.Default)
                Error("NCP0006", $"the function '{f.Name}' cannot combine preserve-none with calling convention {f.CallingConvention}", f.Span);

            if (f.Kind != FunctionKind.Static)
            {
                // An instance function's first parameter is its receiver, of its owner's class. An interface's methods
                // are abstract virtual functions owned by the interface, with the interface as their receiver.
                if (f.Owner is { } i && _interfaces.ContainsKey(i))
                {
                    if (f.Kind != FunctionKind.Virtual || !f.IsAbstract)
                        Error("NCP0016", "an interface's function is abstract and virtual", f.Span);
                    if (f.Parameters.Length == 0 || f.Parameters[0].Type != SelfType(i))
                        Error("NCP0016", $"the first parameter of an interface function must be its receiver, of type {i}", f.Span);
                }
                else if (f.Owner is { } s && _structs.ContainsKey(s))
                {
                    // A struct's methods and constructors take their receiver by reference: the place they work on.
                    if (f.Kind is not (FunctionKind.Instance or FunctionKind.Constructor)) Error("NCP0016", $"a struct has no {f.Kind} function", f.Span);
                    else if (f.Parameters.Length == 0 || f.Parameters[0] is not { ByRef: true } receiver || receiver.Type != SelfType(s))
                        Error("NCP0016", $"the first parameter of a struct's {f.Kind} function must be its receiver, of type {s}, by reference", f.Span);
                }
                else if (f.Owner is null || !_classes.ContainsKey(f.Owner)) Error("NCP0016", $"{f.Kind} function needs an owner class", f.Span);
                // A class-side virtual function's receiver is a handle of its owner (the object model draft, section 4.5).
                else if (f.Parameters.Length == 0 || f.Parameters[0].Type != SelfType(f.Owner)
                    && !(f.IsClassSide && SelfType(f.Owner) is ClassType self && f.Parameters[0].Type == new ClassHandleType(self.Name) { TypeArguments = self.TypeArguments }))
                    Error("NCP0016", $"the first parameter of a {f.Kind} function must be its receiver, of type {f.Owner}", f.Span);
                if (f.Kind == FunctionKind.Constructor && f.Return != HType.Void) Error("NCP0016", "a constructor returns void", f.Span);
                if (f.Kind == FunctionKind.Destructor)
                {
                    if (f.Return != HType.Void || f.Parameters.Length != 1)
                        Error("NCP0016", "a destructor takes only its receiver and returns void", f.Span);
                    if (DestructorsOf(f.Owner) > 1)
                        Error("NCP0016", $"class {f.Owner} has more than one destructor", f.Span);
                }
                if (f.Kind == FunctionKind.Virtual) _used.Add(Capabilities.VirtualDispatch);
                if (f.Kind == FunctionKind.Virtual && !f.TypeParameters.IsEmpty) _used.Add(Capabilities.GenericVirtualMethods);
            }
            if (f.Overrides is { } overridden)
            {
                if (!_functions.TryGetValue(overridden, out var o) || o.Kind != FunctionKind.Virtual)
                    Error("NCP0015", $"'{overridden}' is not a virtual function to override", f.Span);
                else if (f.Kind != FunctionKind.Virtual || !SameSignature(f, o, OverrideMap(f, o)))
                    Error("NCP0015", $"'{f.Name}' does not match the signature of '{overridden}'", f.Span);
                // An override constructs where what it overrides does, and is class-side where it is (the object model draft, section 4.2).
                else
                {
                    if (f.Constructs != o.Constructs) Error("NCP0038", $"'{f.Name}' overrides '{overridden}', and only one of them constructs", f.Span);
                    if (f.IsClassSide != o.IsClassSide) Error("NCP0038", $"'{f.Name}' overrides '{overridden}', and only one of them is class-side", f.Span);
                    if (f.CallingConvention != o.CallingConvention)
                        Error("NCP0015", $"'{f.Name}' overrides '{overridden}' with calling convention {f.CallingConvention} instead of {o.CallingConvention}", f.Span);
                }
            }
            if (f.Constructs) _used.Add(Capabilities.VirtualConstructors);
            if (f.NullPointersFault) _used.Add(Capabilities.NullPointersFault);
            // A virtual constructor (Constructs) is a virtual function of a class on the new object, returning void; a class-side
            // function has no type parameters of its own (the object model draft, sections 4.2 and 4.5).
            if (f.Constructs &&(f.Kind != FunctionKind.Virtual || f.Owner is null || !_classes.ContainsKey(f.Owner) || f.IsClassSide || f.Return is not VoidType || f.ReturnsByRef))
                Error("NCP0038", $"'{f.Name}' constructs, so it must be a virtual function of a class, of the new object as its receiver, that returns void", f.Span);
            if (f.IsClassSide)
            {
                _used.Add(Capabilities.ClassHandles);
                if (!f.TypeParameters.IsEmpty) Error("NCP0038", $"the class-side function '{f.Name}' has type parameters of its own", f.Span);
            }

            // A function of a system library: static, no body, primitives, pointers and COM references only, and by reference
            // those and structs without references (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal").
            if (f.ImportLibrary is not null)
            {
                if (f.Kind != FunctionKind.Static || !f.Body.Statements.IsEmpty || f.ImportName is null
                    || f.Parameters.Any(p => p.ByRef ? !Native(p.Type, true) : p.Type is not (PrimitiveType or PointerType) && !IsCom(p.Type) && !(p.Type is StructType ps && NativeStruct(ps)))
                    || f.Return is not (PrimitiveType or PointerType or VoidType) && !IsCom(f.Return) && !(f.Return is StructType rs && NativeStruct(rs)))
                    Error("NCP0015", "a function of a system library is static, has no body, and takes and returns primitives, pointers, unmanaged structs and COM references, and by reference those and structs without references", f.Span);
                else if (!Imports.IsValid(f.ImportName))
                    Error("NCP0015", $"a function of a system library imported by its ordinal names it #1 to #65535, not '{f.ImportName}'", f.Span);
                return;
            }
            // Only an import is marked as never calling the program back (TO-DO "Native C#: Imports That Never Call Back, for
            // Borrowed Arguments"): a function with a body is summarized by its body.
            if (f.NeverCallsBack)
                Error("NCP0015", $"'{f.Name}' is marked as never calling back, but only a function of a system library is", f.Span);
            // An abstract function is a VMT slot without an implementation of its own: virtual, and with no body; or an
            // interface's static abstract member, which a static constrained call reaches through the type argument's
            // implementation (TO-DO "Native C#: Generic Math").
            if (f.IsAbstract)
            {
                if (!(f.Kind == FunctionKind.Virtual || f.Kind == FunctionKind.Static && f.Owner is { } staticOwner && _interfaces.ContainsKey(staticOwner))
                    || !f.Body.Statements.IsEmpty)
                    Error("NCP0015", "an abstract function is virtual, or an interface's static member, and has no body", f.Span);
                return;
            }
            CheckBlock(f.Body);
            if (f.Return != HType.Void && !AlwaysExits(f.Body))
                Error("NCP0010", "not every path returns a value", f.Span);
        }

        /// <summary>
        /// NCP0041 (Documents/architecture/native-debug-info-v1-draft.md, section 4.5): a variable's debug data has a name, and its
        /// declaration and scope name one document, the scope containing the declaration's start (its end included); its debug type,
        /// its enums made their underlying integers, is its type; each variable it holds names a field of what its type refers to (the
        /// struct an array of one holds, a class or a struct), and that variable's debug data keeps the same rules, of the field's type.
        /// </summary>
        void CheckVariableDebug(string variable, HType type, VariableDebug debug, SourceSpan? span)
        {
            if (string.IsNullOrEmpty(debug.Name)) Error("NCP0041", $"the debug data of '{variable}' names it by an empty name", span);
            if (debug.Declared is { } declared && debug.Scope is { } scope)
            {
                if (declared.Document != scope.Document)
                    Error("NCP0041", $"the debug data of '{variable}' declares it in '{declared.Document}' and scopes it in '{scope.Document}'", span);
                else if (declared.Start < scope.Start || declared.Start > scope.Start + scope.Length)
                    Error("NCP0041", $"the debug data of '{variable}' scopes it in a range that does not contain its declaration", span);
            }
            if (debug.Type is { } shown && Erased(shown) != Erased(type))
                Error("NCP0041", $"the debug data of '{variable}' shows it as {shown}, which is not its type {type} with enums as their integers", span);
            foreach (var held in debug.Held)
            {
                if (held.Debug is null || HeldField(type, held.Field) is not { } fieldType)
                {
                    Error("NCP0041", $"the debug data of '{variable}' holds a variable in '{held.Field}', which is no field of what its type {type} refers to", span);
                    continue;
                }
                CheckVariableDebug(variable + "." + held.Field, fieldType, held.Debug, span);
            }
        }

        /// <summary>A type as its values are: an enum its underlying integer, also as a nullable's value.</summary>
        static HType Erased(HType type) => type switch
        {
            EnumType e => e.Underlying,
            NullableType n => n with { Value = Erased(n.Value) },
            _ => type,
        };

        /// <summary>
        /// The type of a field of what a variable of a type refers to, where a variable's debug data may hold one (VariableDebug.Held):
        /// of the struct an array holds (a C# closure, an array of one), of a class or its bases, or of a struct; null for none.
        /// </summary>
        HType? HeldField(HType type, string field)
        {
            if (type is ArrayType { Element: StructType element }) type = element;
            if (type is StructType s && _structs.TryGetValue(s.Name, out var structDef))
                return structDef.Fields.FirstOrDefault(f => f.Name == field)?.Type;
            for (var name = (type as ClassType)?.Name; name is not null && _classes.TryGetValue(name, out var classDef); name = classDef.Base)
                if (classDef.Fields.FirstOrDefault(f => f.Name == field) is { } found) return found.Type;
            return null;
        }

        /// <summary>
        /// The module's debug data (the draft's section 4.5): NCP0040 for a language listed twice or by an empty ID or DWARF name;
        /// NCP0041 for a source file listed twice, a line length below 1, or a checksum neither empty nor 64 hex digits.
        /// </summary>
        void CheckDebugData(Module module)
        {
            var languages = new HashSet<string>(StringComparer.Ordinal);
            foreach (var language in module.Languages)
            {
                if (string.IsNullOrEmpty(language.Id) || string.IsNullOrEmpty(language.Dwarf))
                    Error("NCP0040", $"the language '{language.Id}' of the module is listed with an empty ID or DWARF name ('{language.Dwarf}')");
                else if (!languages.Add(language.Id)) Error("NCP0040", $"the language '{language.Id}' is listed twice");
            }
            var documents = new HashSet<string>(StringComparer.Ordinal);
            foreach (var file in module.SourceFiles)
            {
                if (!documents.Add(file.Document)) Error("NCP0041", $"the source file '{file.Document}' is listed twice");
                if (!file.LineLengths.IsDefault)
                    foreach (var length in file.LineLengths)
                        if (length < 1)
                        {
                            Error("NCP0041", $"the source file '{file.Document}' has a line of length {length}");
                            break;
                        }
                if (file.Checksum is not { Length: 0 } && !IsChecksum(file.Checksum))
                    Error("NCP0041", $"the source file '{file.Document}' has the checksum '{file.Checksum}', which is not 64 hex digits");
            }
            // The enums the variables' debug types name (debug information's part 5): each once, of an integer, its members named once each.
            var enums = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in module.Enums)
            {
                if (string.IsNullOrEmpty(e.Name) || !enums.Add(e.Name)) Error("NCP0041", $"the enum '{e.Name}' is listed twice or by an empty name");
                if (e.Underlying is not { IsInteger: true }) Error("NCP0041", $"the enum '{e.Name}' has the underlying type {e.Underlying}, which is no integer");
                var members = new HashSet<string>(StringComparer.Ordinal);
                foreach (var member in e.Members)
                    if (string.IsNullOrEmpty(member.Name) || !members.Add(member.Name))
                        Error("NCP0041", $"the enum '{e.Name}' has the member '{member.Name}' twice or one of an empty name");
            }
        }

        static bool IsChecksum(string? checksum)
        {
            if (checksum is not { Length: 64 }) return false;
            foreach (var c in checksum) if (!char.IsAsciiHexDigit(c)) return false;
            return true;
        }

        // True if control cannot fall off the end of the statement.
        static bool AlwaysExits(Stmt s) => s switch
        {
            Return or Throw or Rethrow or FailFast or Goto => true,
            Block b => BlockExits(b),
            // while (true) without a break that leaves it never ends normally (C#'s reachability, simplified).
            While { Condition: Const { Value: true } } w => !BreaksOut(w.Body) && (w.Step is null || !BreaksOut(w.Step)),
            BreakableBlock bb => AlwaysExits(bb.Body) && !BreaksOut(bb.Body),
            If i => i.Else is not null && AlwaysExits(i.Then) && AlwaysExits(i.Else),
            Try t => (t.Finally is not null && AlwaysExits(t.Finally)) || (AlwaysExits(t.Body) && t.Catches.All(c => AlwaysExits(c.Body))),
            _ => false,
        };

        /// <summary>
        /// Whether a statement of a block always exits, of those from its last label on: a goto can reach a label, so only
        /// they decide. In loops, without the list and the query each block made (TO-DO "Self-Hosting: Specialization and
        /// HNIR's Forms Natively at Speed").
        /// </summary>
        static bool BlockExits(Block b)
        {
            var statements = b.Statements;
            int from = 0;
            for (int i = statements.Length - 1; i >= 0; i--)
                if (statements[i] is Label)
                {
                    from = i;
                    break;
                }
            for (int i = from; i < statements.Length; i++)
                if (AlwaysExits(statements[i])) return true;
            return false;
        }

        /// <summary>Whether a Break in the statement leaves the construct around it (not a nested loop or breakable block).</summary>
        static bool BreaksOut(Stmt s) => s switch
        {
            Break => true,
            Block b => b.Statements.Any(BreaksOut),
            If i => BreaksOut(i.Then) || (i.Else is not null && BreaksOut(i.Else)),
            Try t => BreaksOut(t.Body) || t.Catches.Any(c => BreaksOut(c.Body)) || (t.Finally is not null && BreaksOut(t.Finally)),
            _ => false,   // While and BreakableBlock capture their own breaks
        };

        /// <summary>
        /// What a sequence expression may hold (NCP0019): assignments, expression statements, bindings of references,
        /// releases, and a cleanup, a try with only a finally, whose body holds the same and whose finally holds them and
        /// frees. A cleanup changes no control flow: the sequence goes on after its finally, or an exception leaves the
        /// sequence through it, as through a call (the C# frontend frees a half-built object so; TO-DO "Native C#: An
        /// Initializer That Throws Frees What It Made").
        /// </summary>
        static bool Sequenced(Stmt s) => s is Assign or StoreUncounted or ExprStmt or Release or BindRef
            || s is Try { Catches.IsEmpty: true, Finally: { } cleanup } t && t.Body.Statements.All(Sequenced) && cleanup.Statements.All(c => c is Free || Sequenced(c));

        void CheckBlock(Block b)
        {
            _labelScopes.Add(LabelsOf(b));
            foreach (var s in b.Statements) CheckStmt(s);
            _labelScopes.RemoveAt(_labelScopes.Count - 1);
        }

        // A block's own labels, a set made only for a block that has one: natively a set made for each block, and the
        // queries that made it, were a tenth of the verification of the compiler's specialized module (TO-DO "Self-Hosting:
        // Specialization and HNIR's Forms Natively at Speed"). Nothing adds to a block's set once made.
        readonly HashSet<string> _noLabels = new(StringComparer.Ordinal);
        HashSet<string>? _functionLabels;

        HashSet<string> LabelsOf(Block b)
        {
            HashSet<string>? labels = null;
            foreach (var s in b.Statements)
                if (s is Label l) (labels ??= new HashSet<string>(StringComparer.Ordinal)).Add(l.Name);
            return labels ?? _noLabels;
        }

        /// <summary>The labels of a function, in its blocks at every depth, in order, each name once (NCP0003).</summary>
        void CollectLabels(Stmt s)
        {
            switch (s)
            {
                case Label l:
                    if (!(_functionLabels ??= new HashSet<string>(StringComparer.Ordinal)).Add(l.Name)) Error("NCP0003", $"duplicate label '{l.Name}'", l.Span);
                    break;
                case Block b:
                    foreach (var statement in b.Statements) CollectLabels(statement);
                    break;
                case If i:
                    CollectLabels(i.Then);
                    if (i.Else is not null) CollectLabels(i.Else);
                    break;
                case While w:
                    CollectLabels(w.Body);
                    if (w.Step is not null) CollectLabels(w.Step);
                    break;
                case BreakableBlock bb:
                    CollectLabels(bb.Body);
                    break;
                case Try t:
                    CollectLabels(t.Body);
                    foreach (var c in t.Catches) CollectLabels(c.Body);
                    if (t.Finally is not null) CollectLabels(t.Finally);
                    break;
            }
        }

        /// <summary>
        /// Whether a label is one of a block around the statement checked, outside any finally it is in. This and LocalOf are
        /// methods of their own, without lambdas: one capturing a local of CheckStmt's switch was made at every call of
        /// CheckStmt (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
        /// </summary>
        bool InLabelScope(string label)
        {
            foreach (var scope in _labelScopes)
                if (scope.Contains(label)) return true;
            return false;
        }

        /// <summary>A function's local of a name, or null.</summary>
        static Local? LocalOf(Function f, string name)
        {
            foreach (var l in f.Locals)
                if (l.Name == name) return l;
            return null;
        }

        void CheckStmt(Stmt s)
        {
            switch (s)
            {
                case Block b: CheckBlock(b); break;
                case ExprStmt { Expression: ValueHook hook }: CheckValueHook(hook); break;
                case ExprStmt { Expression: GivenCall given }: CheckGivenCall(given); break;
                case ExprStmt e: TypeOf(e.Expression); break;
                case EnsureInitialized ei:
                    if (!_functions.TryGetValue(ei.Initializer, out var ensured) || ensured.Kind != FunctionKind.Static || ensured.Parameters.Length != 0 || ensured.Return is not VoidType)
                        Error("NCP0023", $"'{ei.Initializer}' is not an initializer: a static function without parameters that returns void", ei.Span);
                    break;
                case Assign a:
                    if (!IsPlace(a.Target))
                        Error("NCP0013", "the target of an assignment must be a place: a local, a parameter, a field, a global or an array element", a.Span);
                    NotWritten(a.Target, "an assignment", a.Span);
                    Expect(TypeOf(a.Value), TypeOf(a.Target), "assignment", a.Span);
                    break;
                case StoreUncounted su:
                {
                    _used.Add(Capabilities.UncountedStore);
                    if (m.LifetimesExplicit)
                        Error("NCP0020", "an uncounted store in a module whose lifetimes are explicit, which the lifetime lowering makes an assignment", su.Span);
                    var pointerType = TypeOf(su.Pointer);
                    var valueType = TypeOf(su.Value);
                    if (pointerType is not PointerType { Element: not VoidType } targetPointer)
                        Error("NCP0006", $"an uncounted store needs a pointer to a value or reference, not {pointerType}", su.Span);
                    else if (IsCom(valueType) && targetPointer.Element is ObjectType)
                        Error("NCP0032", $"no uncounted store of {valueType} into {targetPointer.Element}*: a COM interface's reference is not an object", su.Span);
                    else
                        Expect(valueType, targetPointer.Element, "uncounted store", su.Span);
                    break;
                }
                case If i: Expect(TypeOf(i.Condition), HType.Bool, "condition", i.Span); CheckBlock(i.Then); if (i.Else is not null) CheckBlock(i.Else); break;
                case While w:
                    Expect(TypeOf(w.Condition), HType.Bool, "condition", w.Span);
                    _loopDepth++; _breakDepth++;
                    CheckBlock(w.Body);
                    if (w.Step is not null) CheckBlock(w.Step);
                    _loopDepth--; _breakDepth--;
                    break;
                case BreakableBlock bb:
                    _breakDepth++;
                    CheckBlock(bb.Body);
                    _breakDepth--;
                    break;
                case Break br:
                    if (_breakDepth == 0) Error("NCP0018", "break outside a loop or breakable block", br.Span);
                    break;
                case Continue co:
                    if (_loopDepth == 0) Error("NCP0018", "continue outside a loop", co.Span);
                    break;
                case Label:
                    break;
                case Goto g:
                    if (!InLabelScope(g.Label))
                        Error("NCP0024", $"goto '{g.Label}', which is not a label of a block around it, or is outside the finally it is in", g.Span);
                    break;
                case BindRef br:
                    if (LocalOf(_function!, br.Local) is not { ByRef: true } reference)
                        Error("NCP0013", $"'{br.Local}' is not a by-reference local", br.Span);
                    else
                    {
                        if (!IsPlace(br.Place)) Error("NCP0013", "a reference is bound to a place", br.Span);
                        NotWritten(br.Place, "a reference bound to it", br.Span);
                        // A reference reads and writes the place as its own type: the types are the same.
                        if (TypeOf(br.Place) is var bound && bound != reference.Type)
                            Error("NCP0006", $"a reference of {reference.Type} bound to a place of {bound}", br.Span);
                    }
                    break;
                case Return r when _function!.ReturnsByRef && r.Value is { } place && !IsPlace(place):
                    Error("NCP0013", "a function that returns a reference returns a place", r.Span);
                    break;
                case Return r:
                    if (_function!.ReturnsByRef && r.Value is { } returned) NotWritten(returned, "a reference returned", r.Span);
                    var expected = _function!.Return;
                    // Without a value, a function whose result is neither void nor a reference returns ResultPlace's value (format 38); in a
                    // module whose results are given, only one whose result is given, the lowering having made any other return its local's.
                    if (r.Value is null)
                    {
                        if (expected != HType.Void && _function.ReturnsByRef) Error("NCP0006", $"return needs a value of type {expected}", r.Span);
                        else if (expected != HType.Void && m.ResultsGiven && !Rule.IsGiven(_function))
                            Error("NCP0044", $"a return without a value from a function whose result ({expected}) is not given, in a module whose results are given", r.Span);
                    }
                    else if (expected == HType.Void) Error("NCP0006", "a void function returns no value", r.Span);
                    else
                    {
                        Expect(TypeOf(r.Value), expected, "return value", r.Span);
                        // A given result is written into its storage, so the lowering leaves its returns without a value.
                        if (m.ResultsGiven && Rule.IsGiven(_function))
                            Error("NCP0044", $"a return with a value from a function whose result ({expected}) is given, in a module whose results are given", r.Span);
                    }
                    break;
                case Release rl:
                    Explicit(rl.Span);
                    // A struct releases its counted fields, if it has any; a nullable one its value's.
                    if (TypeOf(rl.Value) is var released && !Counted(released) && released is not (NullType or StructType or NullableType { Value: StructType }))
                        Error("NCP0006", $"Release needs a reference-counted value, not {released}", rl.Span);
                    break;
                case Free fr:
                    _used.Add(Capabilities.OwnershipFree);
                    // NC-002: Free destroys native class objects only, never RC strings, arrays, boxes or value types. An
                    // interface reference refers to one (Plan §4.7: a `using` resource typed as an interface), and so may an object
                    // slot, whose counted value Free leaves to its count where it runs (TO-DO "Native C#: Object.Free of a Pascal
                    // Object Held as object or a Type Parameter").
                    if (TypeOf(fr.Instance) is not (ClassType or InterfaceType or ObjectType)) Error("NCP0009", "Free applies to native class objects only (NC-002)", fr.Span);
                    // A COM reference's object is the COM object's, counted by its Release.
                    else if (IsCom(TypeOf(fr.Instance))) Error("NCP0032", "Free of a COM interface's reference, whose object Release ends", fr.Span);
                    // A counted class's objects are freed by their count (TO-DO "Async and Await", the user's answer (b) to question 1).
                    else if (Counted(TypeOf(fr.Instance)) && TypeOf(fr.Instance) is ClassType) Error("NCP0009", "Free applies to native class objects only, not a counted class's (NC-002)", fr.Span);
                    break;
                case EndInstance ei:
                {
                    // An object's fields ended, its memory kept (Documents/architecture/object-model-v1-draft.md, section 6.5; NCP0038): of a class
                    // that is not counted, whose object nothing but its count ends.
                    _used.Add(Capabilities.OwnershipFree);
                    var endedType = TypeOf(ei.Instance);
                    if (endedType is not ClassType endedClass) Error("NCP0038", $"end-instance needs an object of a class, not {endedType}", ei.Span);
                    else if (Counted(endedClass)) Error("NCP0038", $"end-instance of an object of '{endedClass.Name}', a counted class, whose objects their count ends", ei.Span);
                    break;
                }
                case Throw th:
                    _used.Add(Capabilities.Exceptions);
                    // Throwing null fails as a null reference does (C#'s `throw null` throws NullReferenceException).
                    if (TypeOf(th.Exception) is not (ClassType or NullType)) Error("NCP0006", "the thrown value must be a native class object", th.Span);
                    break;
                case FailFast ff:
                    if (ff.Message is not null && TypeOf(ff.Message) is not (StringType or NullType)) Error("NCP0006", "a fail-fast message must be a string", ff.Span);
                    break;
                case Rethrow rt:
                    _used.Add(Capabilities.Exceptions);
                    if (_catchDepth == 0) Error("NCP0011", "rethrow outside a catch handler", rt.Span);
                    break;
                case RunFinalizers:
                    // The program's finalizers not begun, wherever it is: nothing to check ("Across" slice 3).
                    break;
                case Try t:
                    _used.Add(Capabilities.Exceptions);
                    if (t.Catches.IsEmpty && t.Finally is null) Error("NCP0012", "a try needs a catch or a finally", t.Span);
                    CheckBlock(t.Body);
                    foreach (var c in t.Catches)
                    {
                        if (!_classes.ContainsKey(c.ExceptionClass)) Error("NCP0004", $"class '{c.ExceptionClass}' is not defined", t.Span);
                        // A catch of any object names the root as its code knows it: a root, or one a join rebased onto the module's root.
                        else if (c.AnyObject && _classes[c.ExceptionClass].Base is { } anyBase && anyBase != m.RootClass)
                            Error("NCP0037", $"a catch of any object names a class whose base is none or the module's root, not '{c.ExceptionClass}'", t.Span);
                        if (c.Local is not null && (!_vars.TryGetValue(c.Local, out var lt) || !Assignable(new ClassType(c.ExceptionClass), lt)))
                            Error("NCP0006", $"catch local '{c.Local}' must be a declared local that can hold {c.ExceptionClass}", t.Span);
                        if (c.Filter is not null)
                        {
                            _used.Add(Capabilities.ExceptionFilters);
                            Expect(TypeOf(c.Filter), HType.Bool, "filter", t.Span);
                        }
                        _catchDepth++;
                        CheckBlock(c.Body);
                        _catchDepth--;
                    }
                    if (t.Finally is not null)
                    {
                        // A goto never leaves a finally: inside one, only its own labels are reachable.
                        var outer = _labelScopes;
                        _labelScopes = [];
                        CheckBlock(t.Finally);
                        _labelScopes = outer;
                    }
                    break;
            }
        }

        void Expect(HType actual, HType expected, string what, SourceSpan? span)
        {
            if (actual is VoidType && expected is VoidType) return;
            if (!Assignable(actual, expected)) Error("NCP0006", $"{what}: {actual} is not assignable to {expected}", span);
        }

        bool Assignable(HType from, HType to)
        {
            if (from == to) return true;
            if (from is NullType) return to.IsReference || to is ClassHandleType || to is TypeParameterType tp && IsReferenceParameter(tp);
            if (to is ObjectType) return from.IsReference;
            // A handle of a class is a handle of its bases, as the chain constructs them (the object model draft, section 4.2).
            if (from is ClassHandleType fh) return to is ClassHandleType th && Upcast(fh.Instance, th.Class) is { } handleView && handleView.TypeArguments.SequenceEqual(th.TypeArguments);
            // An interface reference converts to the interface's bases.
            if (from is InterfaceType fi && to is InterfaceType && Generic.Bases(fi, _interfaces).Contains(to)) return true;
            // A class converts to its bases, as the chain constructs them, and to the interfaces they implement.
            if (from is ClassType fc)
                foreach (var c in Chain(fc))
                {
                    if (to is ClassType tc && c == tc) return true;
                    if (to is InterfaceType ti && _classes.TryGetValue(c.Name, out var cd)
                        && Implemented(cd.Interfaces, cd.ConstructedInterfaces, Generic.Map(cd.TypeParameters, c.TypeArguments)).Any(i => i.Name == ti.Name && i.Arguments.SequenceEqual(ti.TypeArguments)))
                        return true;
                }
            return false;
        }

        /// <summary>
        /// Whether a value of one type is a value of another as it is, the same pointer or the same bits, as MakeDelegate's signature
        /// takes a parameter by value and the result: one that passes alike, the same type or an nint as a long, an nuint as a ulong,
        /// an nint[] as a long[] (DelegateType.PassesAlike; TO-DO "Platform: A Delegate Over nint Taken as One Over long on the 64-bit
        /// Target"); a class's reference as a base's, or a class's, a string's, an array's or a delegate's as an object's, or an array
        /// of such references as an array of what each is as it is (C#'s array covariance: a string[] as an object[], a Cat[] as an
        /// Animal[]; TO-DO "Native C#: An Array by Variance as the Same Reference in a Method Group"); an interface's reference, the
        /// object with its table, only as itself, and an array of interfaces or of other values only as itself.
        /// </summary>
        bool KeepsRepresentation(HType from, HType to) => DelegateType.PassesAlike(from, to, pointerSize)
            || from is ClassType or StringType or ArrayType or DelegateType && to is ObjectType
            || from is ClassType && to is ClassType && Assignable(from, to)
            || from is ArrayType { Element: ClassType or StringType or ArrayType or DelegateType or ObjectType } fromArray && to is ArrayType toArray
                && KeepsRepresentation(fromArray.Element, toArray.Element);

        /// <summary>
        /// Whether an array of one element type is, as it is, an array of another, as a Convert between them (up, or down where the
        /// array is checked) takes it: the same type; references of one word each, a class's, a string's, a delegate's, object's or an
        /// array's whose elements are alike in turn (a string[] as an object[], an int[][] as an object[]); integers of one size, signed
        /// or not, and enums over them, nint and nuint of long's size (ArrayType.ConvertKind: an int[] as a uint[], an nint[] as a
        /// long[] or a ulong[], an nint[][] as a long[][]; HNIR's nint is 64 bits, the platform having one target, Windows x64); or a
        /// type parameter, checked again once specialized. An interface's reference is the object and its table, so an array of
        /// interfaces is only itself (not a Cat[] as an IAnimal[], an IAnimal[] as an object[], an IAnimal[][] as an object[][]; TO-DO
        /// "Native C#: An Array Whose Elements Change Their Representation Converted as the Same Array"), and an array of structs or
        /// other values only itself. The runtime's tests and casts of arrays are .NET's (ArrayType.IntegerKind), where an nint[] is no
        /// long[]: C# has no conversion between them, and a cast from object stays the CLR's.
        /// </summary>
        bool ElementsAlike(HType from, HType to) => from == to || from is TypeParameterType || to is TypeParameterType
            || from is ClassType or StringType or DelegateType or ObjectType or ArrayType && to is ClassType or StringType or DelegateType or ObjectType or ArrayType
                && (from is not ArrayType fromArray || to is not ArrayType toArray || ElementsAlike(fromArray.Element, toArray.Element))
            || new ArrayType(from).ConvertKindFor(pointerSize) is { } kind && kind == new ArrayType(to).ConvertKindFor(pointerSize);

        /// <summary>Whether an interface's bases, followed from it, come back to the one named: a cycle.</summary>
        bool BasesReach(string from, string target, int depth) =>
            depth < 64 && _interfaces.TryGetValue(from, out var d) && d.Bases.Any(b => b.Name == target || BasesReach(b.Name, target, depth + 1));

        /// <summary>Whether a class, or a base of it, lists the interface or one whose bases reach it.</summary>
        bool ClassImplements(string className, string interfaceName)
        {
            for (string? c = className; c is not null && _classes.TryGetValue(c, out var definition); c = definition.Base)
                if (definition.Interfaces.Any(i => i == interfaceName || BasesReach(i, interfaceName, 0))) return true;
            return false;
        }

        // ----- Generic templates (Documents/architecture/generics-v1-draft.md, section 4) -----

        /// <summary>Sets the type parameters in scope, each name once, and checks their constraints.</summary>
        void Scope(ImmutableArray<TypeParameterDef> parameters, SourceSpan? span)
        {
            // None in scope, as for each function of a specialized module: one empty table, which nothing adds to.
            if (parameters.IsEmpty)
            {
                _scope = _noTypeParameters;
                return;
            }
            _scope = new(StringComparer.Ordinal);
            foreach (var p in parameters)
            {
                _used.Add(Capabilities.GenericTemplates);
                if (!_scope.TryAdd(p.Name, p)) Error("NCP0003", $"duplicate type parameter '{p.Name}'", span);
            }
            foreach (var p in _scope.Values)
            {
                if (p.Constraints.HasFlag(TypeParameterConstraints.Class) && p.Constraints.HasFlag(TypeParameterConstraints.Struct))
                    Error("NCP0022", $"type parameter '{p.Name}' cannot be constrained to both class and struct", span);
                if (p.BaseClass is { } b && (b is not ClassType || p.Constraints.HasFlag(TypeParameterConstraints.Struct)))
                    Error("NCP0022", $"the base-class constraint of '{p.Name}' must be a class, without struct", span);
                if (p.BaseClass is { } checkedBase) CheckType(checkedBase, span);
                foreach (var q in p.ConvertsTo)
                    if (q == p.Name || !_scope.ContainsKey(q)) Error("NCP0022", $"type parameter '{p.Name}' must convert to another type parameter in scope, not '{q}'", span);
                foreach (var i in p.Interfaces)
                {
                    if (i is not InterfaceType) Error("NCP0022", $"an interface constraint of '{p.Name}' must be an interface, not {i}", span);
                    CheckType(i, span);
                }
            }
        }

        readonly Dictionary<string, TypeParameterDef> _noTypeParameters = new(StringComparer.Ordinal);

        /// <summary>The type parameters of a function's owner: a generic class's, struct's or interface's.</summary>
        ImmutableArray<TypeParameterDef> OwnerTypeParameters(Function f) => f.Owner is not { } o ? []
            : _classes.TryGetValue(o, out var c) ? c.TypeParameters
            : _structs.TryGetValue(o, out var s) ? s.TypeParameters
            : _interfaces.TryGetValue(o, out var i) ? i.TypeParameters : [];

        /// <summary>A type as its own functions see it: a generic one constructed from its type parameters (`Box<T>[T]`).</summary>
        HType SelfType(string owner) =>
            _classes.TryGetValue(owner, out var c) ? new ClassType(owner) { TypeArguments = Generic.ParameterTypes(c.TypeParameters) }
            : _structs.TryGetValue(owner, out var s) ? new StructType(owner) { TypeArguments = Generic.ParameterTypes(s.TypeParameters) }
            : _interfaces.TryGetValue(owner, out var i) ? new InterfaceType(owner) { TypeArguments = Generic.ParameterTypes(i.TypeParameters) }
            : new ClassType(owner);

        ImmutableArray<TypeParameterDef> ClassParameters(string name) => _classes.TryGetValue(name, out var c) ? c.TypeParameters : [];

        /// <summary>A class's base, constructed with the type arguments the class gives it; null at the root.</summary>
        ClassType? BaseOf(ClassType c)
        {
            if (!_classes.TryGetValue(c.Name, out var d) || d.Base is not { } b) return null;
            // A base without type arguments, as every base of a specialized module's classes is: nothing to substitute.
            if (d.BaseTypeArguments.IsEmpty) return new ClassType(b);
            // The base's type arguments are arguments: an enum keeps its identity (TO-DO "M6: Binder: the Platform's Stages").
            var map = Generic.Map(d.TypeParameters, c.TypeArguments);
            var arguments = new HType[d.BaseTypeArguments.Length];
            for (var i = 0; i < arguments.Length; i++) arguments[i] = Generic.SubstituteArgument(d.BaseTypeArguments[i], map);
            return new ClassType(b) { TypeArguments = [.. arguments] };
        }

        /// <summary>A class and its bases, constructed; a cycle, which CheckClass reports, ends it.</summary>
        IEnumerable<ClassType> Chain(ClassType start)
        {
            var steps = 0;
            for (ClassType? c = start; c is not null && steps++ <= _classes.Count; c = BaseOf(c)) yield return c;
        }

        /// <summary>The class named, as a class derived from it constructs it (`Visitor<TResult>[bool]` from `class V : Visitor<bool>`); null if it is not a base.</summary>
        ClassType? Upcast(ClassType from, string name)
        {
            // Chain's walk without its enumerator, which natively costs more than the walk.
            var steps = 0;
            for (ClassType? c = from; c is not null && steps++ <= _classes.Count; c = BaseOf(c))
                if (c.Name == name) return c;
            return null;
        }

        /// <summary>Whether a class is another or derives from it, by name.</summary>
        bool DerivesFrom(string name, string ancestor) => Upcast(new ClassType(name), ancestor) is not null;

        /// <summary>The first field of the name, or null.</summary>
        static Field? FieldNamed(ImmutableArray<Field> fields, string name)
        {
            foreach (var f in fields) if (f.Name == name) return f;
            return null;
        }

        /// <summary>
        /// The type arguments of a generic definition's instantiation: as many as its parameters, each a type that
        /// satisfies its parameter's constraints (NCP0022). Returns the parameters mapped to them.
        /// </summary>
        Dictionary<string, HType> CheckInstantiation(ImmutableArray<TypeParameterDef> parameters, ImmutableArray<HType> arguments, string of, SourceSpan? span)
        {
            var map = Generic.Map(parameters, arguments);
            if (parameters.IsEmpty && arguments.IsEmpty) return map;
            _used.Add(Capabilities.GenericTemplates);
            if (arguments.Length != parameters.Length)
            {
                Error("NCP0022", $"{of} takes {parameters.Length} type arguments, not {arguments.Length}", span);
                return map;
            }
            for (int i = 0; i < parameters.Length; i++)
            {
                _distinctAllowed = true;
                CheckType(arguments[i], span);
                if (arguments[i] is VoidType or NullType) Error("NCP0022", $"{arguments[i]} is not a type argument", span);
                else if (Violated(arguments[i], parameters[i], map) is { } constraint)
                    Error("NCP0022", $"{arguments[i]} does not satisfy the constraint {constraint} on '{parameters[i].Name}' of {of}", span);
            }
            return map;
        }

        /// <summary>
        /// A type's instantiation of its definition checked as CheckInstantiation checks it, the message's name made only for
        /// a generic one: the specialized module's every type is not (TO-DO "Self-Hosting: Specialization and HNIR's Forms
        /// Natively at Speed").
        /// </summary>
        void CheckConstruction(ImmutableArray<TypeParameterDef> parameters, ImmutableArray<HType> arguments, string kind, string name, SourceSpan? span)
        {
            if (parameters.IsEmpty && arguments.IsEmpty) return;
            CheckInstantiation(parameters, arguments, $"{kind} '{name}'", span);
        }

        /// <summary>The constraint of a type parameter that a type argument fails, or null; an argument that is a type parameter brings its own constraints.</summary>
        string? Violated(HType argument, TypeParameterDef p, Dictionary<string, HType> map)
        {
            // A distinct type satisfies what its underlying type does, an array of one what the array of that type does (generics' section 12.2).
            argument = Generic.Plain(argument);
            var own = argument is TypeParameterType tp && _scope.TryGetValue(tp.Name, out var d) ? d : null;
            bool Has(TypeParameterDef? def, TypeParameterConstraints k) => def is not null && (def.Constraints & k) != 0;
            // A struct that carries its own object (StructDef.ObjectField; a rectangular array) is a reference as a type argument, and
            // its object's interfaces are its own: the specializer converts it to one by a cast of its object, checked at run time.
            var carrier = argument is StructType carried && _structs.TryGetValue(carried.Name, out var carriedDef) && carriedDef.ObjectField is not null;
            var isReference = argument.IsReference || carrier || own is not null && (Has(own, TypeParameterConstraints.Class) || own.BaseClass is not null);
            var isValue = argument is PrimitiveType or StructType or EnumType || Has(own, TypeParameterConstraints.Struct | TypeParameterConstraints.Unmanaged);
            if (Has(p, TypeParameterConstraints.Class) && !isReference) return "class";
            if (Has(p, TypeParameterConstraints.Struct) && !isValue) return "struct";
            if (Has(p, TypeParameterConstraints.Unmanaged) && !(argument is PrimitiveType or EnumType || argument is StructType s && IsUnmanaged(s, 0) || Has(own, TypeParameterConstraints.Unmanaged)))
                return "unmanaged";
            if (Has(p, TypeParameterConstraints.NotNull) && argument is NullableType) return "notnull";
            if (Has(p, TypeParameterConstraints.New) && !(isValue || argument is ClassType c && HasDefaultConstructor(c.Name) || Has(own, TypeParameterConstraints.New)))
                return "new()";
            if (p.BaseClass is { } b && !Reaches(argument, Generic.Substitute(b, map))) return b.ToString();
            foreach (var q in p.ConvertsTo)
                if (map.TryGetValue(q, out var bound) && !argument.Equals(bound) && !Reaches(argument, bound)) return q;
            foreach (var i in p.Interfaces) if (!carrier && !Reaches(argument, Generic.Substitute(i, map))) return i.ToString();
            return null;
        }

        /// <summary>
        /// Whether a value of one type converts to another implicitly, or through a type parameter's constraints (another
        /// type parameter among them), or a struct implements an interface, or a primitive type, string or an enum does
        /// (ValueImplements; TO-DO "Native C#: Interfaces of Strings and Enum Boxes"), or an array does (ArrayImplements).
        /// </summary>
        bool Reaches(HType from, HType to)
        {
            // Without lambdas, which captured the parameters and so were made at every call (TO-DO "Self-Hosting: Specialization
            // and HNIR's Forms Natively at Speed").
            if (Assignable(from, to)) return true;
            if (from is PrimitiveType or StructType or StringType or EnumType && to is InterfaceType valued && ValueImplements(from, valued)) return true;
            // An array, an interface arrays implement of its element type, as its conversion to it does (TO-DO "Native C#: An Array as
            // the Type Argument of a Type Parameter Constrained to IReadOnlyList<T>").
            if (from is ArrayType array && to is InterfaceType collection && ArrayImplements(array, collection)) return true;
            if (from is StructType st && to is InterfaceType it && _structs.TryGetValue(st.Name, out var sd))
            {
                foreach (var i in Implemented(sd.Interfaces, sd.ConstructedInterfaces, Generic.Map(sd.TypeParameters, st.TypeArguments)))
                    if (i.Name == it.Name && i.Arguments.SequenceEqual(it.TypeArguments)) return true;
                return false;
            }
            if (from is TypeParameterType tp && _scope.TryGetValue(tp.Name, out var d))
            {
                if (d.BaseClass is { } b && Reaches(b, to)) return true;
                foreach (var i in d.Interfaces)
                    if (Reaches(i, to)) return true;
                foreach (var q in d.ConvertsTo)
                    if (to is TypeParameterType target && target.Name == q || q != tp.Name && Reaches(new TypeParameterType(q), to)) return true;
            }
            return false;
        }

        /// <summary>
        /// What an atomic operation works on (TO-DO "Async and Await"): a 32- or 64-bit integer, an enum of one, and unless
        /// only integers will do, an 8- or 16-bit integer, a char, a bool, an enum of one of them, a pointer, a float, a
        /// double, or a reference, an interface's too (a pair, which the backend guards with a lock); and a type parameter,
        /// whose arguments the specialized program's verification checks (Interlocked's generic forms, which .NET 10 takes
        /// of references, primitives and enums; TO-DO "Native C#: The Surface Report's Rest").
        /// </summary>
        bool Atomically(HType t, bool integers) => t switch
        {
            PrimitiveType { Kind: PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.I64 or PrimitiveKind.U64 or PrimitiveKind.NInt or PrimitiveKind.NUInt } => true,
            EnumType e => Atomically(e.Underlying, integers),
            PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.I16 or PrimitiveKind.U16 or PrimitiveKind.Char or PrimitiveKind.Bool } => !integers,
            PrimitiveType { Kind: PrimitiveKind.F32 or PrimitiveKind.F64 } or PointerType => !integers,
            ClassType or StringType or ArrayType or ObjectType or DelegateType or InterfaceType => !integers,
            TypeParameterType => !integers,
            _ => false,
        };

        /// <summary>
        /// What the system passes to a function it calls, or takes back: an integer, a bool, a char, a float, a double or a
        /// pointer, as Windows x64's convention passes them, every function's (a float or a double in its XMM register).
        /// </summary>
        bool ForTheSystem(HType t) => t is PointerType or PrimitiveType or EnumType || t is StructType s && SystemStruct(s);

        /// <summary>A type the system's call may take, or a template's type parameter, which the specialization pass closes and the verifier checks again.</summary>
        bool ForTheSystemOrOpen(HType t) => ForTheSystem(t) || t is TypeParameterType;

        /// <summary>A type parameter whose arguments are references: constrained to class, or to a base class.</summary>
        bool IsReferenceParameter(TypeParameterType tp) =>
            _scope.TryGetValue(tp.Name, out var d) && (d.Constraints.HasFlag(TypeParameterConstraints.Class) || d.BaseClass is not null);

        /// <summary>
        /// Whether a struct implements an interface, directly or through an interface it implements, or a construction
        /// of its definition that converts to it by variance (TO-DO "M6: Interface Variance").
        /// </summary>
        bool StructImplements(StructDef s, StructType type, InterfaceType target)
        {
            var map = Generic.Map(s.TypeParameters, type.TypeArguments);
            var direct = s.ConstructedInterfaces.Select(i => (InterfaceType)Generic.Substitute(i, map))
                .Concat(s.Interfaces.Where(n => !s.ConstructedInterfaces.Any(c => c.Name == n)).Select(n => new InterfaceType(n)));
            return direct.SelectMany(i => Generic.Bases(i, _interfaces).Prepend(i)).Any(i => i == target || Variant(i, target));
        }

        /// <summary>
        /// Whether a reference to one construction of a generic interface converts to another by the definition's
        /// variance (TO-DO "M6: Interface Variance"): before specialization two constructions of one definition, after
        /// it two specializations of one origin, each type argument the same, or references that convert as its type
        /// parameter's out or in allows.
        /// </summary>
        bool Variant(InterfaceType from, InterfaceType to)
        {
            ImmutableArray<HType> source, target;
            ImmutableArray<TypeParameterVariance> variances;
            if (from.Name == to.Name && _interfaces.TryGetValue(to.Name, out var definition) && definition.TypeParameters.Length == to.TypeArguments.Length
                && from.TypeArguments.Length == to.TypeArguments.Length)
                (source, target, variances) = (from.TypeArguments, to.TypeArguments, [.. definition.TypeParameters.Select(p => p.Variance)]);
            else if (_interfaces.TryGetValue(from.Name, out var fromDef) && _interfaces.TryGetValue(to.Name, out var toDef) && fromDef.Origin is { } origin
                && origin == toDef.Origin && fromDef.OriginArguments.Length == toDef.OriginArguments.Length && toDef.Variances.Length == toDef.OriginArguments.Length)
                (source, target, variances) = (fromDef.OriginArguments, toDef.OriginArguments, toDef.Variances);
            else return false;
            for (int k = 0; k < source.Length; k++)
            {
                if (source[k] == target[k]) continue;
                if (!source[k].IsReference || !target[k].IsReference) return false;
                if (!(variances[k] == TypeParameterVariance.Out && Assignable(source[k], target[k])
                    || variances[k] == TypeParameterVariance.In && Assignable(target[k], source[k]))) return false;
            }
            return true;
        }

        /// <summary>The bits of a primitive that BitCast reinterprets: 64 or 32; null for any other type.</summary>
        static int? BitSize(HType t) => t is VectorType v ? v.Bits : t is PrimitiveType p ? p.Kind switch
        {
            PrimitiveKind.I64 or PrimitiveKind.U64 or PrimitiveKind.F64 => 64,
            PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.F32 => 32,
            _ => null,
        } : null;

        /// <summary>A type parameter whose arguments are values: constrained to struct or unmanaged.</summary>
        bool IsValueParameter(HType t) =>
            t is TypeParameterType tp && _scope.TryGetValue(tp.Name, out var d) && (d.Constraints & (TypeParameterConstraints.Struct | TypeParameterConstraints.Unmanaged)) != 0;

        /// <summary>
        /// Whether a delegate of native code passes its parameters and result as an export does: primitives and pointers by
        /// value, any type by reference, and returns a primitive, a pointer or nothing. A method of its own, without a lambda:
        /// one capturing a local of TypeOf's switch was made at every call of TypeOf (TO-DO "Self-Hosting: Specialization and
        /// HNIR's Forms Natively at Speed").
        /// </summary>
        bool PassesAsNative(DelegateType native)
        {
            for (int i = 0; i < native.Parameters.Length; i++)
                if (!native.IsByRef(i) && native.Parameters[i] is not (PrimitiveType or PointerType or EnumType)
                    && !(native.Parameters[i] is StructType ps && SystemStruct(ps))) return false;
            return native.Return is PrimitiveType or PointerType or EnumType or VoidType
                || native.Return is StructType rs && SystemStruct(rs);
        }

        bool IsUnmanaged(StructType s, int depth) => depth < 32 && _structs.TryGetValue(s.Name, out var d)
            && d.Fields.All(f => f.Type is PrimitiveType || f.Type is StructType inner && IsUnmanaged(inner, depth + 1));

        // Each owner's destructors and whether it has a constructor without arguments, found once in the module's functions:
        // a search of all of them for each destructor, and for each `new()` argument, made the check quadratic (TO-DO
        // "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
        Dictionary<string, int>? _destructors;
        int _destructorsOfNone;
        HashSet<string>? _defaultConstructed;

        /// <summary>How many destructors the module's functions have of an owner, or without one.</summary>
        int DestructorsOf(string? owner)
        {
            if (_destructors is null)
            {
                _destructors = new(StringComparer.Ordinal);
                foreach (var g in _functions.Values)
                    if (g.Kind == FunctionKind.Destructor)
                    {
                        if (g.Owner is { } o) _destructors[o] = _destructors.GetValueOrDefault(o) + 1;
                        else _destructorsOfNone++;
                    }
            }
            return owner is null ? _destructorsOfNone : _destructors.GetValueOrDefault(owner);
        }

        bool HasDefaultConstructor(string type)
        {
            if (_defaultConstructed is null)
            {
                _defaultConstructed = new(StringComparer.Ordinal);
                foreach (var f in _functions.Values)
                    if (f.Kind == FunctionKind.Constructor && f.Owner is { } owner && f.Parameters.Length == 1) _defaultConstructed.Add(owner);
            }
            return _defaultConstructed.Contains(type);
        }

        // The module's classes without a base, counted once, for constrained calls of a root class's method in a module that
        // names no root: a search of all its classes for each call (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
        int _baseless = -1;
        string? _firstBaseless;

        /// <summary>Whether every class of the module but <paramref name="owner"/> has a base.</summary>
        bool OnlyBaseless(string owner)
        {
            if (_baseless < 0)
            {
                _baseless = 0;
                foreach (var c in _classes.Values)
                    if (c.Base is null)
                    {
                        if (_baseless == 0) _firstBaseless = c.Name;
                        _baseless++;
                    }
            }
            return _baseless == 0 || _baseless == 1 && _firstBaseless == owner;
        }

        /// <summary>A call's instantiation of its function: the owner's type arguments, then the function's own.</summary>
        IReadOnlyDictionary<string, HType> Instantiation(Function callee, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            var owner = OwnerTypeParameters(callee);
            // A function that is not generic, called without type arguments: nothing to check and nothing mapped, which the
            // specialized module's every call is (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
            if (owner.IsEmpty && callee.TypeParameters.IsEmpty && arguments.IsEmpty) return s_noArguments;
            return CheckInstantiation(owner.AddRange(callee.TypeParameters), arguments, $"'{callee.Name}'", span);
        }

        static readonly IReadOnlyDictionary<string, HType> s_noArguments = new Dictionary<string, HType>(StringComparer.Ordinal);

        /// <summary>The same parameters (after the receiver) and result, the second function's types substituted by the map.</summary>
        static bool SameSignature(Function f, Function o, IReadOnlyDictionary<string, HType> map) => SameSignature(f, s_noArguments, o, map);

        /// <summary>Whether two functions take the same parameters after the receiver and return the same, each seen through its map.</summary>
        static bool SameSignature(Function f, IReadOnlyDictionary<string, HType> fMap, Function o, IReadOnlyDictionary<string, HType> oMap) => SameFrom(1, f, fMap, o, oMap);

        /// <summary>
        /// Whether two functions have as many parameters, the same from the one at first on (type, by reference, and in place where in
        /// memory, which the pass then resolves alike for both), and the same result, each seen through its map. Compared in a loop:
        /// natively the queries that compared them cost more than the comparison (TO-DO "Self-Hosting: Specialization and HNIR's Forms
        /// Natively at Speed").
        /// </summary>
        static bool SameFrom(int first, Function f, IReadOnlyDictionary<string, HType> fMap, Function o, IReadOnlyDictionary<string, HType> oMap)
        {
            if (f.Parameters.Length != o.Parameters.Length || Generic.Substitute(f.Return, fMap) != Generic.Substitute(o.Return, oMap)) return false;
            for (var i = first; i < f.Parameters.Length; i++)
            {
                var (p, q) = (f.Parameters[i], o.Parameters[i]);
                if (p.ByRef != q.ByRef || p.InPlaceWhereInMemory != q.InPlaceWhereInMemory || Generic.Substitute(p.Type, fMap) != Generic.Substitute(q.Type, oMap)) return false;
            }
            return true;
        }

        /// <summary>
        /// The overridden function's types as the overriding one sees them: its owner's type parameters mapped to the
        /// arguments the override's class gives that base, and its own type parameters to the override's.
        /// </summary>
        Dictionary<string, HType> OverrideMap(Function f, Function o)
        {
            var map = f.Owner is { } owner && o.Owner is { } baseOwner && SelfType(owner) is ClassType self && Upcast(self, baseOwner) is { } view
                ? Generic.Map(ClassParameters(baseOwner), view.TypeArguments) : new Dictionary<string, HType>(StringComparer.Ordinal);
            if (f.TypeParameters.Length != o.TypeParameters.Length)
                Error("NCP0015", $"'{f.Name}' has {f.TypeParameters.Length} type parameters, and '{o.Name}' {o.TypeParameters.Length}", f.Span);
            foreach (var (theirs, mine) in o.TypeParameters.Zip(f.TypeParameters)) map[theirs.Name] = new TypeParameterType(mine.Name);
            return map;
        }

        // The commonest expressions are typed here, each by a function of its own, the others by TypeOfNode, kept out of line:
        // natively the one function of every case had the stack of all of them, 8 KB whose references were cleared and whose
        // pages were probed at each expression typed, and its cases are tested one by one, each test a walk of the class's
        // bases (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
        HType TypeOf(Expr e)
        {
            switch (e)
            {
                case LocalRef l: return VariableType(l.Name, l);
                case ParamRef p: return VariableType(p.Name, p);
                case Const c: return ConstType(c);
                case FieldRef fr: return FieldType(fr);
                case Call call: return CallType(call);
                case Binary b: return BinaryType(b);
                case Convert cv: return ConvertType(cv);
                default: return TypeOfNode(e);
            }
        }

        HType VariableType(string name, Expr e)
        {
            if (_vars.TryGetValue(name, out var t)) return t;
            Error("NCP0007", $"'{name}' is not a parameter or local", e.Span);
            return HType.Void;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        HType ConstType(Const c)
        {
            if (c.Type is StringType) _used.Add(Capabilities.Strings);
            // The value must be of its type's representation: a boxed long typed int is a frontend bug.
            var fits = (c.Type, c.Value) switch
            {
                (PrimitiveType { Kind: PrimitiveKind.I32 }, int) or (PrimitiveType { Kind: PrimitiveKind.I64 }, long)
                    or (PrimitiveType { Kind: PrimitiveKind.Bool }, bool) or (PrimitiveType { Kind: PrimitiveKind.F64 }, double)
                    or (PrimitiveType { Kind: PrimitiveKind.Char }, char)
                    or (PrimitiveType { Kind: PrimitiveKind.I8 }, sbyte) or (PrimitiveType { Kind: PrimitiveKind.U8 }, byte)
                    or (PrimitiveType { Kind: PrimitiveKind.I16 }, short) or (PrimitiveType { Kind: PrimitiveKind.U16 }, ushort)
                    or (PrimitiveType { Kind: PrimitiveKind.U32 }, uint) or (PrimitiveType { Kind: PrimitiveKind.U64 }, ulong)
                    or (PrimitiveType { Kind: PrimitiveKind.NInt }, long) or (PrimitiveType { Kind: PrimitiveKind.NUInt }, ulong)
                    or (PrimitiveType { Kind: PrimitiveKind.F32 }, float)
                    or (StringType, string) => true,
                (PrimitiveType, _) => false,
                (_, null) => c.Type.IsReference || c.Type is ClassHandleType,
                _ => true,
            };
            if (!fits) Error("NCP0006", $"the constant {c.Value} ({c.Value?.GetType().Name}) is not a {c.Type}", c.Span);
            return c.Type;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        HType FieldType(FieldRef fr)
        {
            if (_structs.TryGetValue(fr.Class, out var structDef))
            {
                var value = TypeOf(fr.Instance);
                if (value is not StructType { Name: var valueName } || valueName != fr.Class) Error("NCP0006", $"field access needs a {fr.Class}, not {value}", fr.Span);
                if (FieldNamed(structDef.Fields, fr.Field) is { } structField)
                    return structDef.TypeParameters.IsEmpty ? structField.Type
                        : Generic.Substitute(structField.Type, Generic.Map(structDef.TypeParameters, (value as StructType)?.TypeArguments ?? []));
                Error("NCP0007", $"struct '{fr.Class}' has no field '{fr.Field}'", fr.Span);
                return HType.Void;
            }
            var instance = TypeOf(fr.Instance);
            // The field's class as the instance's class constructs it, then up from there to the field.
            var view = instance is ClassType ic ? Upcast(ic, fr.Class) : null;
            if (view is null && instance is not NullType) Error("NCP0006", $"field access needs a {fr.Class}, not {instance}", fr.Span);
            if (view is not null || _classes.ContainsKey(fr.Class))
            {
                // Chain's walk without its enumerator, and a field's type substituted only in a generic class.
                var steps = 0;
                for (ClassType? c = view ?? new ClassType(fr.Class); c is not null && steps++ <= _classes.Count; c = BaseOf(c))
                    if (_classes.TryGetValue(c.Name, out var cd) && FieldNamed(cd.Fields, fr.Field) is { } field)
                        return cd.TypeParameters.IsEmpty ? field.Type : Generic.Substitute(field.Type, Generic.Map(cd.TypeParameters, c.TypeArguments));
            }
            Error("NCP0007", $"class '{fr.Class}' has no field '{fr.Field}'", fr.Span);
            return HType.Void;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        HType CallType(Call call)
        {
            if (!_functions.TryGetValue(call.Function, out var callee)) { Error("NCP0007", $"function '{call.Function}' is not defined", call.Span); return HType.Void; }
            // A constructor runs through New, or from a constructor of its own or a derived class on that
            // constructor's receiver (C#'s base(...) and this(...)), a virtual constructor's among them (Constructs: Delphi's
            // inherited Create in a virtual constructor; the object model draft, section 4.5). A Constructs function is a virtual
            // function, which anything may call directly on an object, as Delphi runs Obj.Create.
            // A struct's constructor works on any place it is given, so anything may call it.
            if (callee.Kind == FunctionKind.Constructor && !(callee.Owner is { } structOwner && _structs.ContainsKey(structOwner))
                && !(_function is { Owner: { } owner } current && (current.Kind == FunctionKind.Constructor || current.Constructs) && callee.Owner is { } calleeOwner
                     && call.Arguments.FirstOrDefault() is ParamRef receiver && receiver.Name == current.Parameters[0].Name
                     && DerivesFrom(owner, calleeOwner)))
                Error("NCP0016", "a constructor is called through New, or by a constructor of the same or a derived class on its receiver", call.Span);
            if (callee.Kind == FunctionKind.Destructor) Error("NCP0016", "a destructor runs only through Free", call.Span);
            var callMap = Instantiation(callee, call.TypeArguments, call.Span);
            CheckArguments(callee, call.Arguments, call.Span, callMap);
            return Given(call, Generic.Substitute(callee.Return, callMap), callee.ReturnsByRef);
        }

        // ----- Results with value hooks given by the caller (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9) -----

        // The rule over the module's structs, made when first asked (GivenResults), and the call a GivenCall being checked gives its storage.
        GivenResults? _givenResults;
        Expr? _givenCall;
        GivenResults Rule => _givenResults ??= new GivenResults(m);

        /// <summary>
        /// A call's result type, checked (NCP0044): in a module whose results are given (Module.ResultsGiven), a call of a function whose
        /// result is given is a GivenCall's, which gives it its storage, since the backend passes it the storage's address.
        /// </summary>
        HType Given(Expr call, HType result, bool byRef)
        {
            if (m.ResultsGiven && !byRef && !ReferenceEquals(call, _givenCall) && Rule.IsGiven(result))
                Error("NCP0044", $"a call of a function whose result ({result}) is given, without its storage, in a module whose results are given", call.Span);
            return result;
        }

        /// <summary>
        /// ResultPlace (NCP0044): in a function whose result is neither void nor a reference, of its result type; in a module whose results
        /// are given, only in a function whose result is given, the lowering of given results having made it a local in any other.
        /// </summary>
        HType ResultPlaceType(ResultPlace rp)
        {
            if (_function is not { } f || f.Return is VoidType || f.ReturnsByRef)
            {
                Error("NCP0044", "the result's place in a function whose result is void or a reference", rp.Span);
                return HType.Void;
            }
            if (m.ResultsGiven && !Rule.IsGiven(f))
                Error("NCP0044", $"the result's place in a function whose result ({f.Return}) is not given, in a module whose results are given", rp.Span);
            return f.Return;
        }

        /// <summary>
        /// A GivenCall (NCP0044): only in a module whose results are given, which only the platform's lowering writes; a Call, VirtualCall
        /// or Invoke of a function whose result is given, given a local or a parameter by value (neither by reference nor passed in place
        /// where in memory) of exactly its result type, or the result's place, as its storage.
        /// </summary>
        void CheckGivenCall(GivenCall g)
        {
            if (!m.ResultsGiven) Error("NCP0044", "a given call in a module whose results are not given: only the platform's lowering of given results writes one", g.Span);
            if (g.Call is not (Call or VirtualCall or Invoke))
            {
                Error("NCP0044", $"a given call of {g.Call.GetType().Name}, not of a call, a virtual call or an invocation", g.Span);
                TypeOf(g.Call);
                return;
            }
            var outer = _givenCall;
            _givenCall = g.Call;
            var result = TypeOf(g.Call);
            _givenCall = outer;
            var byRef = g.Call switch
            {
                Call c => _functions.TryGetValue(c.Function, out var callee) && callee.ReturnsByRef,
                VirtualCall vc => _functions.TryGetValue(vc.Function, out var target) && target.ReturnsByRef,
                _ => false,
            };
            if (byRef || !Rule.IsGiven(result)) Error("NCP0044", $"a given call of a function whose result ({result}) is not given", g.Span);
            if (g.Storage is not (LocalRef or ParamRef or ResultPlace)) Error("NCP0044", "a given call's storage is a local, a parameter by value or the result's place", g.Span);
            else if (g.Storage is ParamRef p && ParameterOf(p.Name) is { } parameter && (parameter.ByRef || parameter.InPlaceWhereInMemory))
                Error("NCP0044", $"a given call's storage, the parameter '{p.Name}', is by reference or passed in place where in memory: a parameter given is one by value", g.Span);
            else if (TypeOf(g.Storage) is var storage && storage != result) Error("NCP0044", $"a given call's storage of {storage}, for a result of {result}", g.Span);
            else if (g.Storage is ResultPlace && Rule.IsFixedArray(result))
                Error("NCP0044", $"a given call of a fixed array's result ({result}) given the result's place: a fixed array's result goes through a temporary", g.Span);
        }

        /// <summary>The parameter of the function being checked of a name; null where it has none (NCP0007 then, as a variable not found).</summary>
        Parameter? ParameterOf(string name)
        {
            if (_function is { } f)
                foreach (var p in f.Parameters)
                    if (p.Name == name) return p;
            return null;
        }

        /// <summary>
        /// A struct marked a fixed-length array (StructDef.FixedArray; NCP0044): a field at least, and its fields its elements, all of
        /// one type, or the parts of a long array, each a struct marked so, of one innermost element type (the last part shorter).
        /// </summary>
        void CheckFixedArray(StructDef s)
        {
            if (!s.FixedArray) return;
            if (s.Fields.IsEmpty)
            {
                Error("NCP0044", $"the fixed array '{s.Name}' has no fields: its fields are its elements", s.Span);
                return;
            }
            var first = s.Fields[0].Type;
            var same = true;
            foreach (var f in s.Fields) if (f.Type != first) { same = false; break; }
            if (same) return;
            var element = InnermostElement(first, 0);
            var parts = element is not null;
            foreach (var f in s.Fields) if (InnermostElement(f.Type, 0) is not { } e || e != element) { parts = false; break; }
            if (!parts)
                Error("NCP0044", $"the fixed array '{s.Name}' has fields of different types: its fields are its elements, of one type, or its parts, fixed arrays of one innermost element type", s.Span);
        }

        /// <summary>The innermost element type of a struct marked a fixed array, through its first field's, null for any other type.</summary>
        HType? InnermostElement(HType type, int depth)
        {
            if (depth > 32 || type is not StructType st || !_structs.TryGetValue(st.Name, out var d) || !d.FixedArray || d.Fields.IsEmpty) return null;
            var field = d.Fields[0].Type;
            return InnermostElement(field, depth + 1) ?? field;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        HType BinaryType(Binary b)
        {
            var left = TypeOf(b.Left);
            var right = TypeOf(b.Right);
            if (b.Op is BinaryOp.LogicalAnd or BinaryOp.LogicalOr)
            {
                Expect(left, HType.Bool, "operand", b.Span);
                Expect(right, HType.Bool, "operand", b.Span);
                return HType.Bool;
            }
            // Strings: + concatenates and == compares code units; null counts as a string.
            if (left is StringType && right is StringType or NullType || left is NullType && right is StringType)
            {
                if (b.Op == BinaryOp.Add) return HType.String;
                if (b.Op is BinaryOp.Eq or BinaryOp.Ne) return HType.Bool;
                Error("NCP0014", $"{b.Op} does not apply to strings", b.Span);
                return HType.Void;
            }
            // Class handles compare with handles and null only, by Eq and Ne (the object model draft, section 4.2).
            if (left is ClassHandleType || right is ClassHandleType)
            {
                if (b.Op is BinaryOp.Eq or BinaryOp.Ne && left is ClassHandleType or NullType && right is ClassHandleType or NullType) return HType.Bool;
                Error("NCP0038", $"{b.Op} of {left} and {right}: a class handle compares by == and != with a handle or null only", b.Span);
                return HType.Void;
            }
            if (b.Op is BinaryOp.Eq or BinaryOp.Ne && left.IsReference && right.IsReference) return HType.Bool;
            // A type parameter compares with null whatever its constraints; two of its values only as references.
            if (left is TypeParameterType || right is TypeParameterType)
            {
                if (b.Op is BinaryOp.Eq or BinaryOp.Ne && (left is NullType || right is NullType
                    || left == right && left is TypeParameterType compared && IsReferenceParameter(compared)))
                    return HType.Bool;
                Error("NCP0014", $"{b.Op} does not apply to {left} and {right}", b.Span);
                return HType.Void;
            }
            // A shift's count is an int, whatever the type it shifts (C#).
            if (b.Op is BinaryOp.Shl or BinaryOp.Shr)
            {
                if (left != HType.I32 && left != HType.I64 && left != HType.U32 && left != HType.U64 || right != HType.I32)
                    Error("NCP0014", $"{b.Op} shifts an int, uint, long or ulong by an int, not {left} by {right}", b.Span);
                return left;
            }
            // Vectors: element by element, the arithmetic and bitwise operators of one vector type.
            if (left is VectorType || right is VectorType)
            {
                if (left == right && b.Op is BinaryOp.Add or BinaryOp.Sub or BinaryOp.Mul or BinaryOp.And or BinaryOp.Or or BinaryOp.Xor) return left;
                Error("NCP0014", $"{b.Op} does not apply to {left} and {right}", b.Span);
                return HType.Void;
            }
            // Pointers: an integer added or subtracted, two of one type subtracted (a long count) or compared.
            if (left is PointerType || right is PointerType)
            {
                if (left is PointerType && right.IsInteger && b.Op is BinaryOp.Add or BinaryOp.Sub) return left;
                if (right is PointerType && left.IsInteger && b.Op == BinaryOp.Add) return right;
                if (left is PointerType && left == right && b.Op == BinaryOp.Sub) return HType.I64;
                if ((left == right || left is NullType || right is NullType)
                    && b.Op is BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge)
                    return HType.Bool;
                Error("NCP0014", $"{b.Op} does not apply to {left} and {right}", b.Span);
                return HType.Void;
            }
            if (left is not PrimitiveType || left != right) { Error("NCP0014", $"{b.Op} needs two operands of one primitive type, not {left} and {right}", b.Span); return HType.Void; }
            // C# computes on chars as ints, after a conversion the frontend makes explicit; chars only compare.
            if (left == HType.Char && b.Op is not (BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge))
                Error("NCP0014", $"{b.Op} does not apply to chars", b.Span);
            return b.Op is BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge ? HType.Bool : left;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        HType ConvertType(Convert cv)
        {
            var from = TypeOf(cv.Value);
            CheckType(cv.To, cv.Span);
            // A class handle (the object model draft, section 4.2) converts, unchecked, to a handle of a base or of a derived class and
            // to void*; to one convert null, void* and such handles. Nothing else converts to or from one.
            if (from is ClassHandleType || cv.To is ClassHandleType)
            {
                bool Related(HType a, HType b) => a is ClassHandleType ha && b is ClassHandleType hb && (DerivesFrom(ha.Class, hb.Class) || DerivesFrom(hb.Class, ha.Class));
                static bool VoidPointer(HType t) => t is PointerType { Element: VoidType };
                if (!(from == cv.To || Related(from, cv.To) || from is ClassHandleType && VoidPointer(cv.To) || cv.To is ClassHandleType && (VoidPointer(from) || from is NullType)))
                    Error("NCP0038", $"no conversion from {from} to {cv.To}: a class handle converts to and from a handle of a base or a derived class and void*, and from null", cv.Span);
                return cv.To;
            }
            // A COM reference converts to COM interfaces, by QueryInterface where the target is neither its interface nor a
            // base nor one of IUnknown's ID, and to a counted interface of the platform's, its count moved (TO-DO-PAS "Platform:
            // Atomic Exchange of a COM Reference and a COM Reference Moved Into a Counted Interface"); to one convert null, a COM
            // reference and a class that implements it (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"), and to
            // one of IUnknown's ID a class that lists any COM interface (TO-DO-PAS "Platform: A Class or a COM Reference Converted
            // to COM's IUnknown Without a Query").
            if (IsCom(from) && !IsCom(cv.To) && !(cv.To is InterfaceType && Counted(cv.To)) || IsCom(cv.To) && !IsCom(from) && from is not NullType
                && !(from is ClassType comClass && (ClassImplements(comClass.Name, ((InterfaceType)cv.To).Name) || IsUnknownCom(cv.To) && ListsCom(comClass.Name))))
                Error("NCP0032", $"no conversion from {from} to {cv.To}: a COM interface's references convert only to COM interfaces and to counted interfaces, and only null, a COM reference and a class that implements it convert to a COM interface, to IUnknown's a class that lists one", cv.Span);
            // An array converts to an interface, and back, only where the module says arrays implement it.
            if ((from, cv.To) is (ArrayType fromArray, InterfaceType toInterface) && !ArrayImplements(fromArray, toInterface)
                || (from, cv.To) is (InterfaceType fromInterface, ArrayType toArray) && !ArrayImplements(toArray, fromInterface))
                Error("NCP0014", $"arrays do not implement the interface in a conversion from {from} to {cv.To}", cv.Span);
            // An array converts to another array only as it is, up or down, the same pointer: where their elements are alike (TO-DO
            // "Native C#: An Array Whose Elements Change Their Representation Converted as the Same Array").
            if ((from, cv.To) is (ArrayType fromElements, ArrayType toElements) && !ElementsAlike(fromElements.Element, toElements.Element))
                Error("NCP0014", $"no conversion from {from} to {cv.To}: their elements are represented differently, so the one array is not the other", cv.Span);
            // A type parameter converts to and from object and interfaces, and to the types its constraints reach:
            // a box, an unbox, a cast or an upcast once it is specialized. One whose arguments are references converts
            // to and from classes too, as C#'s casts and `as` with an open type do; the specialized module is verified
            // again, where an impossible one is an error.
            // A pointer converts to another pointer and to and from an integer; null converts to a pointer.
            bool pointers = from is PointerType && (cv.To is PointerType || cv.To.IsInteger) || cv.To is PointerType && (from.IsInteger || from is NullType);
            // The address of native code converts to a delegate that calls it (TO-DO "Platform: Delegates of Native Code"), whose
            // parameters and result are passed as an export's are: primitives and pointers by value, any type by reference.
            bool nativeDelegate = from is PointerType && cv.To is DelegateType;
            if (nativeDelegate && cv.To is DelegateType nativeType && !PassesAsNative(nativeType))
                Error("NCP0014", $"a delegate of native code takes primitives, pointers and references and returns a primitive, a pointer or void, not {cv.To}", cv.Span);
            // The system's convention must be known before the pass: no parameter of it passed in place where in memory (NCP0043). Between
            // two delegate types, whose parameters' types the backend compares, their parameters passed so meet as MakeDelegate's do
            // (InPlaceMeets), so that no template's conversion holds for one type argument and not for another (TO-DO-PAS "Platform: A
            // Delegate Type's const Parameter Passed in Place Where in Memory").
            if (nativeDelegate && cv.To is DelegateType nativeInPlace && HasInPlace(nativeInPlace)) InPlaceRefused($"a delegate of native code of {cv.To}", cv.Span);
            if (from is DelegateType fromDelegate && cv.To is DelegateType toDelegate && fromDelegate.Parameters.Length == toDelegate.Parameters.Length
                && (HasInPlace(fromDelegate) || HasInPlace(toDelegate)))
                for (var i = 0; i < fromDelegate.Parameters.Length; i++)
                    if (fromDelegate.IsInPlace(i) || toDelegate.IsInPlace(i))
                        InPlaceMeets(fromDelegate.Parameters[i], fromDelegate.IsInPlace(i), fromDelegate.IsByRef(i), toDelegate.Parameters[i], toDelegate.IsInPlace(i),
                            toDelegate.IsByRef(i), $"parameter {i + 1} of {from} and of {cv.To}", cv.Span);
            // A struct converts to an interface it implements, which must be counted: its references hold the struct's box.
            bool boxing = from is StructType && cv.To is InterfaceType;
            if (boxing && (from, cv.To) is (StructType boxedStruct, InterfaceType boxedInterface))
            {
                if (!_interfaces.TryGetValue(boxedInterface.Name, out var boxedDef) || !boxedDef.Counted)
                    Error("NCP0014", $"a struct converted to {cv.To}, whose references are not counted", cv.Span);
                else if (_structs.TryGetValue(boxedStruct.Name, out var structDef) && !StructImplements(structDef, boxedStruct, boxedInterface)
                    && !ValueImplements(from, boxedInterface))
                    Error("NCP0014", $"{from} does not implement {cv.To}", cv.Span);
            }
            // A primitive converts to an interface it implements by the module's value interfaces, which must be
            // counted, as a struct's: its references hold the value's box (TO-DO "Native C#: Gaps in Everyday C#", item 10).
            bool valueBoxing = from is PrimitiveType && cv.To is InterfaceType valued && ValueImplements(from, valued);
            if (valueBoxing && (!_interfaces.TryGetValue(((InterfaceType)cv.To).Name, out var valuedDef) || !valuedDef.Counted))
                Error("NCP0014", $"a value converted to {cv.To}, whose references are not counted", cv.Span);
            // A conversion to the value's own type is the value (a struct's, where C# converts between spellings of one type:
            // tuple element names, nullable annotations; TO-DO "M6: Binder: the Platform's Stages").
            if (from != cv.To && !pointers && !nativeDelegate && !boxing && !valueBoxing && !(from is PrimitiveType && cv.To is PrimitiveType) && !(from.IsReference && cv.To.IsReference)
                && !(from is TypeParameterType && (cv.To is ObjectType or InterfaceType || from == cv.To || Reaches(from, cv.To)))
                && !(cv.To is TypeParameterType && from is ObjectType or InterfaceType)
                && !(from is TypeParameterType fromParameter && IsReferenceParameter(fromParameter) && cv.To is ClassType)
                && !(cv.To is TypeParameterType toParameter && IsReferenceParameter(toParameter) && from is ClassType)
                // A downcast to a type parameter constrained to the value's (`(U)t` where U : T; TO-DO "M6: Binder: the Platform's Stages").
                && !(cv.To is TypeParameterType && from is TypeParameterType && Reaches(cv.To, from)))
                Error("NCP0014", $"no conversion from {from} to {cv.To}", cv.Span);
            return cv.To;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        HType TypeOfNode(Expr e)
        {
            switch (e)
            {
                case GlobalRef gr:
                    if (_globals.TryGetValue(gr.Name, out var global))
                        return Generic.Substitute(global.Type, CheckInstantiation(global.TypeParameters, gr.TypeArguments, $"global '{gr.Name}'", gr.Span));
                    Error("NCP0007", $"'{gr.Name}' is not a global", gr.Span);
                    return HType.Void;
                case Default d:
                    CheckType(d.Type, d.Span);
                    return d.Type;
                case ArrayElement ae:
                    _used.Add(Capabilities.Arrays);
                    ExpectInteger(TypeOf(ae.Index), ae.Span);
                    if (TypeOf(ae.Array) is ArrayType arr) return arr.Value;
                    Error("NCP0006", "element access needs an array", ae.Span);
                    return HType.Void;
                case ArrayLength al:
                    _used.Add(Capabilities.Arrays);
                    // An array, or an object that is one (C#'s System.Array).
                    if (TypeOf(al.Array) is not (ArrayType or ObjectType)) Error("NCP0006", "length needs an array", al.Span);
                    return HType.I32;
                case NewArray na:
                    _used.Add(Capabilities.Arrays);
                    CheckType(na.Element, na.Span);
                    ExpectInteger(TypeOf(na.Length), na.Span);
                    return new ArrayType(na.Element);
                case ArrayIsUnique au:
                    // The array in a place, which is read without a retain (TO-DO "Platform: An Unshared Array Resized in Place").
                    _used.Add(Capabilities.Arrays);
                    if (TypeOf(au.Array) is not ArrayType) Error("NCP0006", "unique needs an array", au.Span);
                    if (!IsPlace(au.Array)) Error("NCP0013", "unique reads the array in a place: a local, a parameter, a field, a global or an array element", au.Span);
                    return HType.Bool;
                case ResizeArray ra:
                    _used.Add(Capabilities.Arrays);
                    if (TypeOf(ra.Array) is not ArrayType) Error("NCP0006", "resize needs an array", ra.Span);
                    if (!IsPlace(ra.Array)) Error("NCP0013", "resize changes the array in a place: a local, a parameter, a field, a global or an array element", ra.Span);
                    NotWritten(ra.Array, "a resize", ra.Span);
                    ExpectInteger(TypeOf(ra.Length), ra.Span);
                    return HType.Void;
                case CopyOf co:
                {
                    // A class's object copied as an object of that class.
                    if (!_classes.ContainsKey(co.Class)) { Error("NCP0004", $"class '{co.Class}' is not defined", co.Span); return HType.Void; }
                    var copied = new ClassType(co.Class) { TypeArguments = co.TypeArguments };
                    CheckType(copied, co.Span);
                    if (TypeOf(co.Object) is not ClassType) Error("NCP0006", $"a copy of a {TypeOf(co.Object)}, which is not an object of a class", co.Span);
                    return copied;
                }
                case New n:
                    if (!_classes.ContainsKey(n.Class)) { Error("NCP0004", $"class '{n.Class}' is not defined", n.Span); return HType.Void; }
                    var created = new ClassType(n.Class) { TypeArguments = n.TypeArguments };
                    CheckType(created, n.Span);
                    CheckConstructor(created, n.Constructor, n.Arguments, "new", n.Span);
                    return created;
                // Class handles (Documents/architecture/object-model-v1-draft.md, section 4.2; NCP0038).
                case ClassHandle ch:
                {
                    _used.Add(Capabilities.ClassHandles);
                    var handleType = new ClassHandleType(ch.Class) { TypeArguments = ch.TypeArguments };
                    CheckType(handleType, ch.Span);
                    return handleType;
                }
                case ClassOf co:
                    _used.Add(Capabilities.ClassHandles);
                    if (TypeOf(co.Instance) is ClassType ofClass) return new ClassHandleType(ofClass.Name) { TypeArguments = ofClass.TypeArguments };
                    Error("NCP0038", $"class-of needs an object of a class, not {TypeOf(co.Instance)}", co.Span);
                    return HType.Void;
                case NewThrough nt:
                {
                    _used.Add(Capabilities.ClassHandles);
                    var handleType = TypeOf(nt.Handle);
                    if (handleType is not ClassHandleType through || !_classes.ContainsKey(through.Class))
                    {
                        Error("NCP0038", $"new-through needs a handle typed class(C), not {handleType}", nt.Span);
                        foreach (var argument in nt.Arguments) TypeOf(argument);
                        return HType.Void;
                    }
                    CheckConstructor(through.Instance, nt.Constructor, nt.Arguments, "new-through", nt.Span);
                    return through.Instance;
                }
                case BeginInstance bi:
                {
                    // An object begun by the handle's class's allocator, in memory it takes or at Memory (the draft's section 6.5): a handle
                    // typed class(C), a pointer, and with it a class that is not counted, whose objects are freed by their count onto the heap.
                    _used.Add(Capabilities.ClassHandles);
                    var handleType = TypeOf(bi.Handle);
                    var memoryType = bi.Memory is null ? null : TypeOf(bi.Memory);
                    if (memoryType is not (null or PointerType or NullType)) Error("NCP0038", $"begin-instance's memory is a {memoryType}, not a pointer", bi.Span);
                    if (handleType is not ClassHandleType begun || !_classes.TryGetValue(begun.Class, out var begunClass))
                    {
                        Error("NCP0038", $"begin-instance needs a handle typed class(C), not {handleType}", bi.Span);
                        return HType.Void;
                    }
                    if (memoryType is not null && begunClass.Counted) Error("NCP0038", $"begin-instance in memory given of '{begun.Class}', a counted class, whose objects their count frees", bi.Span);
                    return begun.Instance;
                }
                case ClassHandleCall hc:
                {
                    _used.Add(Capabilities.ClassHandles);
                    if (hc.Op == ClassHandleOp.Name) _used.Add(Capabilities.Strings);
                    if (hc.Op == ClassHandleOp.Dispatch) _used.Add(Capabilities.MessageMethods);
                    if (hc.Op == ClassHandleOp.FirstComInterface) _used.Add(Capabilities.ComInterfaces);
                    var kinds = ClassHandleCall.ArgumentKinds(hc.Op);
                    var what = "class-" + hc.Op.ToString().ToLowerInvariant();
                    if (hc.Arguments.Length != kinds.Length) Error("NCP0038", $"{what} takes {kinds.Length} argument(s), not {hc.Arguments.Length}", hc.Span);
                    for (int i = 0; i < hc.Arguments.Length; i++)
                    {
                        var argumentType = TypeOf(hc.Arguments[i]);
                        if (i >= kinds.Length) continue;
                        var fits = kinds[i] switch
                        {
                            'H' => argumentType is ClassHandleType or NullType or PointerType { Element: VoidType },
                            'O' => argumentType is ClassType or NullType,
                            'P' => argumentType is PointerType or NullType,
                            _ => argumentType == HType.I32,
                        };
                        if (!fits)
                            Error("NCP0038", $"argument {i + 1} of {what} is a {argumentType}, not " + kinds[i] switch
                            {
                                'H' => "a class handle or a void*", 'O' => "an object of a class", 'P' => "a pointer", _ => "an int",
                            }, hc.Span);
                    }
                    return ClassHandleCall.ResultType(hc.Op);
                }
                case VirtualCall vc:
                    _used.Add(Capabilities.VirtualDispatch);
                    if (!_functions.TryGetValue(vc.Function, out var target)) { Error("NCP0007", $"function '{vc.Function}' is not defined", vc.Span); return HType.Void; }
                    if (target.Kind != FunctionKind.Virtual) Error("NCP0015", $"'{vc.Function}' is not virtual", vc.Span);
                    // A class-side function is called through a handle of its owner or of a class derived from it.
                    if (target.IsClassSide)
                    {
                        _used.Add(Capabilities.ClassHandles);
                        if (vc.Arguments.IsEmpty || TypeOf(vc.Arguments[0]) is not ClassHandleType receiverHandle || !DerivesFrom(receiverHandle.Class, target.Owner!))
                            Error("NCP0038", $"the class-side function '{vc.Function}' is called through a handle of {target.Owner} or of a class derived from it", vc.Span);
                    }
                    var virtualMap = Instantiation(target, vc.TypeArguments, vc.Span);
                    CheckArguments(target, vc.Arguments, vc.Span, virtualMap);
                    return Given(vc, Generic.Substitute(target.Return, virtualMap), target.ReturnsByRef);
                case ConstrainedCall cc:
                    return ConstrainedCallType(cc);
                case MakeDelegate md:
                    return MadeDelegate(md);
                case CombineDelegates cd:
                    return Combined(cd.Left, cd.Right, "combination", cd.Span);
                case RemoveDelegate rd:
                    return Combined(rd.Source, rd.Value, "removal", rd.Span);
                case DelegatesEqual de:
                    // Two delegates compared (TO-DO-PAS "Platform: Delegates Compared"): one type, either null.
                    Combined(de.Left, de.Right, "comparison", de.Span);
                    return HType.Bool;
                case DelegateCode dc:
                    // A delegate's parts (TO-DO-PAS "Platform: A Delegate's Code"): its code and its target, void*s. Of a delegate type whose
                    // parameter passed in place where in memory is of a type parameter too: the pass closes the type and resolves the flag by the
                    // rule that passes the closed type, as for a delegate type of a closed one (TO-DO "Generics: A Delegate's Code in a Template
                    // Whose In-Place Parameter Is of a Type Parameter").
                    _used.Add(Capabilities.DelegateParts);
                    if (TypeOf(dc.Delegate) is not DelegateType) Error("NCP0006", $"a delegate's code needs a delegate, not {TypeOf(dc.Delegate)}", dc.Span);
                    return new PointerType(HType.Void);
                case DelegateTarget dt:
                    _used.Add(Capabilities.DelegateParts);
                    if (TypeOf(dt.Delegate) is not DelegateType) Error("NCP0006", $"a delegate's target needs a delegate, not {TypeOf(dt.Delegate)}", dt.Span);
                    return new PointerType(HType.Void);
                case DelegateOf dof:
                {
                    _used.Add(Capabilities.DelegateParts);
                    CheckType(dof.Type, dof.Span);
                    // Its code a void*, which passes as the program says: of a delegate type of a type parameter's in-place parameter too.
                    if (dof.Type is not DelegateType) Error("NCP0006", $"a delegate of code and a target of {dof.Type}, which is not a delegate type", dof.Span);
                    Expect(TypeOf(dof.Code), new PointerType(HType.Void), "the delegate's code", dof.Span);
                    Expect(TypeOf(dof.Target), new PointerType(HType.Void), "the delegate's target", dof.Span);
                    return dof.Type;
                }
                case FunctionCode fc:
                {
                    // A function's code, a void*, which a delegate made of it calls on a target (DelegateOf). Of a function with a parameter
                    // passed in place where in memory too, open or at an instance: the pass resolves the function's parameter by the rule that
                    // resolves a delegate type's, so the code passes as a delegate type of the closed signature does, and its pairing with a
                    // delegate type of another passing is the program's own cast, as for any DelegateOf (TO-DO-PAS "Native Pascal: A Template
                    // Method's Code, a Pointer Cast to a Generic Procedural Type and a TMethod's Method Pointer in Templates"; ATLAS DevTools'
                    // decision (a) of 2026-11-29). NCP0006's check below of what a delegate calls on a target stays.
                    _used.Add(Capabilities.DelegateParts);
                    if (!_functions.TryGetValue(fc.Function, out var coded)) Error("NCP0007", $"function '{fc.Function}' is not defined", fc.Span);
                    else
                    {
                        // A generic function's instantiation, its full one as a call's (generics' section 12.8), which the pass names.
                        var instantiated = !fc.TypeArguments.IsEmpty;
                        if (instantiated) Instantiation(coded, fc.TypeArguments, fc.Span);
                        if (!instantiated && (!coded.TypeParameters.IsEmpty || coded.Owner is { } codedGeneric && (ClassParameters(codedGeneric).Length > 0 || _structs.TryGetValue(codedGeneric, out var codedStruct) && codedStruct.TypeParameters.Length > 0))
                            || !(coded.Kind is FunctionKind.Instance or FunctionKind.Virtual && coded.Owner is { } codedOwner && _classes.ContainsKey(codedOwner)
                                || coded.Kind == FunctionKind.Static && !coded.Parameters.IsEmpty && !coded.Parameters[0].ByRef && coded.ImportLibrary is null))
                            Error("NCP0006", $"the code of '{fc.Function}', which no delegate calls on a target: an instance or virtual function of a class, or a static function that takes the target first, not generic unless instantiated", fc.Span);
                    }
                    return new PointerType(HType.Void);
                }
                case Invoke iv:
                {
                    _used.Add(Capabilities.Delegates);
                    DelegateType? invoked;
                    if (iv.Direct && iv.Delegate is Convert { Value: var directFn, To: DelegateType directSig })
                    {
                        if (TypeOf(directFn) is not PointerType)
                            Error("NCP0006", "a direct invocation needs a function pointer", iv.Span);
                        CheckType(directSig, iv.Span);
                        invoked = directSig;
                    }
                    else
                    {
                        invoked = TypeOf(iv.Delegate) as DelegateType;
                    }
                    if (invoked is null)
                    {
                        Error("NCP0006", "an invocation needs a delegate", iv.Span);
                        return HType.Void;
                    }
                    if (iv.Arguments.Length != invoked.Parameters.Length)
                        Error("NCP0008", $"the delegate takes {invoked.Parameters.Length} arguments, not {iv.Arguments.Length}", iv.Span);
                    else
                        for (int i = 0; i < iv.Arguments.Length; i++)
                            if (!invoked.IsByRef(i)) Expect(TypeOf(iv.Arguments[i]), invoked.Parameters[i], $"argument {i + 1} of the delegate", iv.Span);
                            else if (!IsPlace(iv.Arguments[i])) Error("NCP0021", $"argument {i + 1} of the delegate is passed by reference, so it must be a place", iv.Span);
                            else if (TypeOf(iv.Arguments[i]) != invoked.Parameters[i])
                                Error("NCP0006", $"argument {i + 1} of the delegate is passed by reference, so it must be a {invoked.Parameters[i]}", iv.Span);
                            else NotWritten(iv.Arguments[i], $"argument {i + 1} of the delegate, passed by reference,", iv.Span);
                    return Given(iv, invoked.Return, false);
                }
                case NewOf no:
                    CheckType(no.Type, no.Span);
                    // Any type parameter in scope: the specialization makes a struct's default, calls a class's constructor without
                    // arguments, and refuses (NCP2001) a type argument that has none, as Activator.CreateInstance<T>() needs it
                    // (the core's Intrinsics.Created, for Lazy<T>(); TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest").
                    if (no.Type is not TypeParameterType created2 || !_scope.ContainsKey(created2.Name))
                        Error("NCP0006", $"new of {no.Type} needs a type parameter in scope", no.Span);
                    return no.Type;
                case Unary u:
                    var operand = TypeOf(u.Operand);
                    if (u.Op == UnaryOp.Not) { Expect(operand, HType.Bool, "operand", u.Span); return HType.Bool; }
                    if (operand is not PrimitiveType || operand == HType.Char) Error("NCP0014", $"{u.Op} needs a numeric operand, not {operand}", u.Span);
                    return operand;
                case StringLength sl:
                    Expect(TypeOf(sl.String), HType.String, "length operand", sl.Span);
                    return HType.I32;
                case StringChar sc:
                    Expect(TypeOf(sc.String), HType.String, "indexed operand", sc.Span);
                    ExpectInteger(TypeOf(sc.Index), sc.Span);
                    return HType.Char;
                case StringOf so:
                    _used.Add(Capabilities.Strings);
                    if (TypeOf(so.Source) is not (StringType or ArrayType { Element: PrimitiveType { Kind: PrimitiveKind.Char } }) and var source)
                        Error("NCP0006", $"a string is made of a string or a char array, not {source}", so.Span);
                    Expect(TypeOf(so.Start), HType.I32, "start", so.Span);
                    Expect(TypeOf(so.Length), HType.I32, "length", so.Span);
                    return HType.String;
                case UniqueString us:
                    // The string in a place made its own, to write its code units (TO-DO-PAS "Platform: A String's
                    // Characters Written in Place").
                    _used.Add(Capabilities.Strings);
                    if (!IsPlace(us.Place)) Error("NCP0006", "a string made its own in a value that is not a place", us.Span);
                    NotWritten(us.Place, "a string made its own", us.Span);
                    Expect(TypeOf(us.Place), HType.String, "place made its own", us.Span);
                    if (us.Length is not null) Expect(TypeOf(us.Length), HType.I32, "length", us.Span);
                    return new PointerType(HType.Char);
                case Take tk:
                {
                    // A move out of a place (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"): one
                    // an assignment may write, its value of the place's type; the lifetime lowering makes it a load and a store.
                    if (m.LifetimesExplicit) Error("NCP0020", "a take in a module whose lifetimes are explicit, which the lifetime lowering makes a load and a store", tk.Span);
                    var taken = TypeOf(tk.Place);
                    if (!IsPlace(tk.Place)) Error("NCP0006", "a take of a value that is not a place: a local, a parameter, a field, a global, an element or a pointer's target", tk.Span);
                    NotWritten(tk.Place, "a take", tk.Span);
                    return taken;
                }
                case ResultPlace rp:
                    return ResultPlaceType(rp);
                case GivenCall gc:
                    Error("NCP0044", "a given call is only an expression statement", gc.Span);
                    CheckGivenCall(gc);
                    return HType.Void;
                case Retain rt:
                    Explicit(rt.Span);
                    var retained = TypeOf(rt.Value);
                    if (!Counted(retained) && retained is not (NullType or StructType or NullableType { Value: StructType })) Error("NCP0006", $"Retain needs a reference-counted value, not {retained}", rt.Span);
                    return retained;
                case LiveObjects:
                    return HType.I32;
                case TypeNameOf tn:
                    _used.Add(Capabilities.Strings);
                    if (TypeOf(tn.Instance) is not (ClassType or ObjectType)) Error("NCP0006", "a type name needs a class object", tn.Span);
                    return HType.String;
                case TypeName tn:
                    _used.Add(Capabilities.Strings);
                    _distinctAllowed = true;
                    CheckType(tn.Type, tn.Span);
                    if (tn.Type is VoidType or NullType) Error("NCP0006", $"no type name of {tn.Type}", tn.Span);
                    return HType.String;
                case Box bx:
                    if (TypeOf(bx.Value) is StructType && bx.Enum is null) { }
                    else if (TypeOf(bx.Value) is not PrimitiveType boxed) Error("NCP0006", "a box holds a primitive value or a struct", bx.Span);
                    else if (bx.Enum is { } boxedEnum)
                    {
                        CheckType(boxedEnum, bx.Span);
                        if (boxed != boxedEnum.Underlying) Error("NCP0006", $"a box of {boxedEnum} holds a {boxedEnum.Underlying}, not a {boxed}", bx.Span);
                    }
                    return HType.Object;
                case Unbox ub:
                    if (TypeOf(ub.Object) is not (ObjectType or NullType)) Error("NCP0006", "unboxing needs an object", ub.Span);
                    if (ub.Type is not (PrimitiveType or StructType)) Error("NCP0006", "a box holds a primitive value or a struct", ub.Span);
                    return ub.Type;
                case TypeTest tt:
                    if (TypeOf(tt.Value) is var tested && !tested.IsReference && tested is not TypeParameterType) Error("NCP0006", "a type test needs a reference", tt.Span);
                    CheckType(tt.Type, tt.Span);
                    // A COM reference is tested against COM interfaces only, by QueryInterface; nothing else is tested against one.
                    if (IsCom(tested) != IsCom(tt.Type)) Error("NCP0032", $"a type test of {tested} against {tt.Type}: a COM interface's references are tested only against COM interfaces", tt.Span);
                    // An object of a class or a struct's box implements an interface: a test of an object's runtime type, or
                    // for a type parameter's value, of its type argument.
                    if (tt.Type is not (ClassType or StringType or PrimitiveType or EnumType or StructType or TypeParameterType)
                        && !(tt.Type is InterfaceType && tested is ObjectType or ClassType or InterfaceType or TypeParameterType)
                        && !(tt.Type is ArrayType testedArray && tested is InterfaceType testedInterface && ArrayImplements(testedArray, testedInterface))
                        && !(tt.Type is ArrayType && tested is ObjectType)
                        // An object tested against a delegate type: whether it is a delegate (TO-DO "M6: Binder: the Platform's Stages").
                        && !(tt.Type is DelegateType && tested is ObjectType))
                        Error("NCP0006", $"a type test against {tt.Type}", tt.Span);
                    return HType.Bool;
                case IdentityHash ih:
                    if (TypeOf(ih.Instance) is not (ClassType or ObjectType)) Error("NCP0006", "an identity hash needs a class object", ih.Span);
                    return HType.I32;
                case MakeVector mv:
                    CheckType(mv.Type, mv.Span);
                    foreach (var element in mv.Elements) Expect(TypeOf(element), mv.Type.Element, "vector element", mv.Span);
                    if (mv.Elements.Length != 1 && mv.Type.Count is { } lanes && mv.Elements.Length != lanes)
                        Error("NCP0006", $"a {mv.Type} of {mv.Elements.Length} elements", mv.Span);
                    return mv.Type;
                case VectorElement ve:
                    Expect(TypeOf(ve.Index), HType.I32, "vector index", ve.Span);
                    if (TypeOf(ve.Vector) is VectorType ofVector) return ofVector.Element;
                    Error("NCP0006", "an element of a vector, not of " + TypeOf(ve.Vector), ve.Span);
                    return HType.Void;
                case AddressOf ao:
                {
                    var placed = TypeOf(ao.Place);
                    // A string's char has an address too, to read through (TO-DO "M6: Binder: Read-Only Span References"); it is no place to assign.
                    if (!IsPlace(ao.Place) && ao.Place is not StringChar) Error("NCP0006", "the address of a value that is not a place", ao.Span);
                    var pointer = new PointerType(placed is FixedBufferType buffer ? buffer.Element : placed);
                    CheckType(pointer, ao.Span);
                    return pointer;
                }
                case Deref d:
                    if (TypeOf(d.Pointer) is PointerType { Element: not VoidType } dereferenced) return dereferenced.Element;
                    Error("NCP0006", "what a pointer to a type points to, not " + TypeOf(d.Pointer), d.Span);
                    return HType.Void;
                case StackAlloc sa:
                    if (!TypeOf(sa.Count).IsInteger) Error("NCP0014", "a stackalloc counts its elements with an integer", sa.Span);
                    CheckType(new PointerType(sa.Element), sa.Span);
                    return new PointerType(sa.Element);
                case SizeOf so:
                    if (so.Type is VoidType) Error("NCP0006", "the size of void", so.Span);
                    else CheckType(so.Type, so.Span);
                    return HType.I32;
                case FieldOffset fo:
                {
                    // A field of the struct, or of the class or one of its bases; a type parameter has none until it is closed. An
                    // undefined type is NCP0004's (CheckType).
                    if (fo.Type is not (StructType or ClassType)) { Error("NCP0006", $"a field's offset in a class or a struct, not in {fo.Type}", fo.Span); return HType.I32; }
                    CheckType(fo.Type, fo.Span);
                    var found = true;
                    if (fo.Type is StructType st && _structs.TryGetValue(st.Name, out var offsetStruct)) found = FieldNamed(offsetStruct.Fields, fo.Field) is not null;
                    else if (fo.Type is ClassType ct && _classes.ContainsKey(ct.Name))
                    {
                        found = false;
                        var steps = 0;
                        for (ClassType? c = ct; c is not null && !found && steps++ <= _classes.Count; c = BaseOf(c))
                            found = _classes.TryGetValue(c.Name, out var cd) && FieldNamed(cd.Fields, fo.Field) is not null;
                    }
                    if (!found) Error("NCP0007", $"'{fo.Type}' has no field '{fo.Field}'", fo.Span);
                    return HType.I32;
                }
                case RegionCall rc:
                {
                    var wanted = rc.Op is RegionOp.New or RegionOp.Current ? 0 : 1;
                    if (rc.Arguments.Length != wanted) Error("NCP0006", $"region-{rc.Op.ToString().ToLowerInvariant()} takes {wanted} argument(s), not {rc.Arguments.Length}", rc.Span);
                    foreach (var argument in rc.Arguments) Expect(TypeOf(argument), HType.I64, "region", rc.Span);
                    return rc.Op is RegionOp.Use or RegionOp.Hold or RegionOp.Release ? HType.Void : HType.I64;
                }
                case ElementTypeCall et:
                {
                    // An array's element type at run time (TO-DO "Native C#: Array's Forms of System.Array"): a void*, its arrays' descriptor.
                    _used.Add(Capabilities.Arrays);
                    if (et.Op == ElementTypeOp.Named) _used.Add(Capabilities.Strings);
                    var wanted = ElementTypeCall.ArgumentTypes(et.Op);
                    var what = "element-type-" + et.Op.ToString().ToLowerInvariant();
                    if (et.Arguments.Length != wanted.Length) Error("NCP0006", $"{what} takes {wanted.Length} argument(s), not {et.Arguments.Length}", et.Span);
                    else for (int i = 0; i < wanted.Length; i++) Expect(TypeOf(et.Arguments[i]), wanted[i], what, et.Span);
                    return ElementTypeCall.ResultType(et.Op);
                }
                case SystemValue sv:
                    if (sv.Kind == SystemValueKind.ModulePath) _used.Add(Capabilities.Strings);
                    return sv.Kind switch { SystemValueKind.ProcessorCount => HType.I32, SystemValueKind.ModulePath => HType.String, _ => HType.I64 };
                case ContainsReferences cr:
                    CheckType(cr.Type, cr.Span);
                    return HType.Bool;
                case IsValueType iv:
                    CheckType(iv.Type, iv.Span);
                    return HType.Bool;
                case SquareRoot sr:
                    var radicand = TypeOf(sr.Value);
                    if (radicand is not PrimitiveType { Kind: PrimitiveKind.F64 or PrimitiveKind.F32 })
                        Error("NCP0006", $"a square root of {radicand}: it takes a double or a float", sr.Span);
                    return radicand;
                case FusedMultiplyAdd fma:
                {
                    var factor = TypeOf(fma.X);
                    var multiplier = TypeOf(fma.Y);
                    var addend = TypeOf(fma.Z);
                    if (factor is not PrimitiveType { Kind: PrimitiveKind.F64 or PrimitiveKind.F32 } || multiplier != factor || addend != factor)
                        Error("NCP0006", $"a fused multiply-add of {factor}, {multiplier} and {addend}: it takes three doubles or three floats", fma.Span);
                    return factor;
                }
                case MultiplyHigh mh:
                {
                    var leftFactor = TypeOf(mh.Left);
                    var rightFactor = TypeOf(mh.Right);
                    if (leftFactor != HType.U64 || rightFactor != HType.U64)
                        Error("NCP0006", $"the high half of a product of {leftFactor} and {rightFactor}: it takes two ulongs", mh.Span);
                    return HType.U64;
                }
                case LeadingZeroCount lz:
                {
                    var counted = TypeOf(lz.Value);
                    if (counted != HType.U32 && counted != HType.U64)
                        Error("NCP0006", $"the leading zeros of {counted}: it takes a uint or a ulong", lz.Span);
                    return HType.I32;
                }
                case Atomic at:
                {
                    if (at.Op == AtomicOp.Fence)
                    {
                        if (at.Place is not null || at.Value is not null || at.Comparand is not null) Error("NCP0006", "a fence takes no place and no value", at.Span);
                        return HType.Void;
                    }
                    if (at.Place is null)
                    {
                        Error("NCP0006", $"an atomic {at.Op} needs a place", at.Span);
                        return HType.Void;
                    }
                    var placed = TypeOf(at.Place);
                    if (!IsPlace(at.Place)) Error("NCP0006", "an atomic operation on a value that is not a place", at.Span);
                    if (at.Op != AtomicOp.Read) NotWritten(at.Place, $"an atomic {at.Op}", at.Span);
                    // A COM reference's place is read or exchanged, one pointer (TO-DO-PAS "Platform: Atomic Exchange of a COM Reference
                    // and a COM Reference Moved Into a Counted Interface"); nothing else.
                    if (IsCom(placed) && at.Op is not (AtomicOp.Read or AtomicOp.Exchange))
                        Error("NCP0032", $"an atomic {at.Op} of a COM interface's reference: only a read and an exchange take one", at.Span);
                    if (!Atomically(placed, at.Op is AtomicOp.Add or AtomicOp.And or AtomicOp.Or))
                        Error("NCP0014", $"no atomic {at.Op} of {placed}: it takes a 32- or 64-bit integer" + (at.Op is AtomicOp.Add or AtomicOp.And or AtomicOp.Or ? "" : ", a smaller integer, a char, a bool, a pointer, a float, a double or a reference"), at.Span);
                    if ((at.Op != AtomicOp.Read) != (at.Value is not null)) Error("NCP0006", at.Op == AtomicOp.Read ? "an atomic read takes no value" : $"an atomic {at.Op} needs a value", at.Span);
                    if (at.Value is not null) Expect(TypeOf(at.Value), placed, "the atomic value", at.Span);
                    if ((at.Op == AtomicOp.CompareExchange) != (at.Comparand is not null)) Error("NCP0006", "a comparand is a compare-exchange's, and it needs one", at.Span);
                    if (at.Comparand is not null) Expect(TypeOf(at.Comparand), placed, "the comparand", at.Span);
                    return at.Op == AtomicOp.Write ? HType.Void : placed;
                }
                case FunctionAddress fa:
                {
                    if (!_functions.TryGetValue(fa.Function, out var called)) Error("NCP0007", $"function '{fa.Function}' is not defined", fa.Span);
                    else
                    {
                        if (HasInPlace(called)) InPlaceRefused($"the address of '{fa.Function}'", fa.Span);
                        // A generic function's instantiation (generics' section 12.8): its parameters and result as the arguments make them,
                        // a type parameter of a template's own checked again once the pass has closed it.
                        var instantiated = !fa.TypeArguments.IsEmpty;
                        var addressMap = instantiated ? Instantiation(called, fa.TypeArguments, fa.Span) : s_noArguments;
                        if (called.PreserveNone)
                        {
                            if (called.Kind != FunctionKind.Static
                                || !instantiated && (!called.TypeParameters.IsEmpty || called.Owner is { } genericPn && (ClassParameters(genericPn).Length > 0 || _structs.TryGetValue(genericPn, out var genericStructPn) && genericStructPn.TypeParameters.Length > 0))
                                || called.Parameters.Any(p => p.ByRef || Generic.Substitute(p.Type, addressMap).IsCounted)
                                || called.Return is not VoidType && Generic.Substitute(called.Return, addressMap).IsCounted
                                || called.ImportLibrary is not null)
                                Error("NCP0027", $"the address of '{fa.Function}', which is not a valid preserve-none tail handler", fa.Span);
                        }
                        else if (called.Kind != FunctionKind.Static
                            || !instantiated && (!called.TypeParameters.IsEmpty || called.Owner is { } generic && (ClassParameters(generic).Length > 0 || _structs.TryGetValue(generic, out var genericStruct) && genericStruct.TypeParameters.Length > 0))
                            || called.Parameters.Any(p => p.ByRef || !ForTheSystemOrOpen(Generic.Substitute(p.Type, addressMap)))
                            || called.Return is not VoidType && !ForTheSystemOrOpen(Generic.Substitute(called.Return, addressMap)) || called.ImportLibrary is not null)
                            Error("NCP0027", $"the address of '{fa.Function}', which the system cannot call: a function for it is static, not generic unless instantiated and not imported, its parameters and result integers, reals or pointers", fa.Span);
                    }
                    return new PointerType(HType.Void);
                }
                // The generics' neutral forms (section 12.3, 12.4): a value hook only as a statement; a type fact of a type in scope.
                case ValueHook vh:
                    Error("NCP0042", "a value hook is only an expression statement", vh.Span);
                    CheckValueHook(vh);
                    return HType.Void;
                case TypeFact tf:
                {
                    Resolved("a type fact", tf.Span);
                    _distinctAllowed = true;
                    CheckType(tf.Type, tf.Span);
                    if (tf.Type is VoidType or NullType) Error("NCP0006", $"no type fact of {tf.Type}", tf.Span);
                    return TypeFact.TypeOf(tf.Kind);
                }
                case BitCast bc:
                    var bits = TypeOf(bc.Value);
                    if (BitSize(bits) is not { } size || BitSize(bc.To) != size)
                        Error("NCP0014", $"no reinterpretation of {bits} as {bc.To}: both must be primitives of 32 or 64 bits", bc.Span);
                    return bc.To;
                case MakeNullable mn:
                    var wrapped = TypeOf(mn.Value);
                    if (wrapped is not (PrimitiveType or StructType) && !IsValueParameter(wrapped)) Error("NCP0006", $"a nullable holds a value type, not {wrapped}", mn.Span);
                    return new NullableType(wrapped);
                case HasValue hv:
                    if (TypeOf(hv.Nullable) is not NullableType) Error("NCP0006", "HasValue needs a nullable", hv.Span);
                    return HType.Bool;
                case ValueOf vo:
                    if (TypeOf(vo.Nullable) is NullableType held) return held.Value;
                    Error("NCP0006", "ValueOf needs a nullable", vo.Span);
                    return HType.Void;
                case ThrowExpression te:
                    _used.Add(Capabilities.Exceptions);
                    if (TypeOf(te.Exception) is not (ClassType or NullType)) Error("NCP0006", "the thrown value must be a native class object", te.Span);
                    CheckType(te.Type, te.Span);
                    return te.Type;
                case Sequence sq:
                    // Control flow inside an expression would leave it half evaluated.
                    foreach (var st in sq.Statements)
                        if (Sequenced(st)) CheckStmt(st);
                        else Error("NCP0019", "a sequence expression holds only assignments, expression statements, bindings of references, releases and cleanups (a try with only a finally)", st.Span ?? sq.Span);
                    return TypeOf(sq.Value);
                case Conditional cd:
                    Expect(TypeOf(cd.Condition), HType.Bool, "condition", cd.Span);
                    var whenTrue = TypeOf(cd.Then);
                    var whenFalse = TypeOf(cd.Else);
                    if (whenTrue is NullType) return whenFalse;
                    Expect(whenFalse, whenTrue, "the other branch", cd.Span);
                    return whenTrue;
                case IsInstance ii:
                    if (!TypeOf(ii.Value).IsReference) Error("NCP0006", "a type test needs a reference", ii.Span);
                    if (!_classes.ContainsKey(ii.Class)) Error("NCP0004", $"class '{ii.Class}' is not defined", ii.Span);
                    if (IsCom(TypeOf(ii.Value))) Error("NCP0032", "a class test of a COM interface's reference, which is not the platform's object", ii.Span);
                    return HType.Bool;
                default:
                    Error("NCP0007", $"unknown expression {e.GetType().Name}", e.Span);
                    return HType.Void;
            }
        }

        /// <summary>
        /// A place: a local, a parameter, a global, an array element, a class object's field, or a field of a struct
        /// that is itself in a place. What can be assigned and passed by reference.
        /// </summary>
        bool IsPlace(Expr e) => e switch
        {
            LocalRef or ParamRef or GlobalRef or ArrayElement or Deref or ResultPlace => true,
            Call c => _functions.TryGetValue(c.Function, out var callee) && callee.ReturnsByRef,
            FieldRef f => !_structs.ContainsKey(f.Class) || IsPlace(f.Instance),
            // Statements, then a place: C#'s temporary for an `in` argument that is a value.
            Sequence s => IsPlace(s.Value),
            _ => false,
        };

        /// <summary>
        /// The parameter passed in place where in memory that a place is, or is a part of (a struct's field of it, at any depth); null
        /// for none. A pointer's target (Deref of an AddressOf of it) is not one: a pointer is the frontend's to write through.
        /// </summary>
        string? ReadOnlyRoot(Expr place) => place switch
        {
            ParamRef p when _readOnly.Contains(p.Name) => p.Name,
            FieldRef f when _structs.ContainsKey(f.Class) => ReadOnlyRoot(f.Instance),
            Sequence s => ReadOnlyRoot(s.Value),
            _ => null,
        };

        /// <summary>The read-only global that a place is, or is a part of (a struct's field of it, at any depth); null for none.</summary>
        string? ReadOnlyGlobal(Expr place) => place switch
        {
            GlobalRef g when _readOnlyGlobals.Contains(g.Name) => g.Name,
            FieldRef f when _structs.ContainsKey(f.Class) => ReadOnlyGlobal(f.Instance),
            Sequence s => ReadOnlyGlobal(s.Value),
            _ => null,
        };

        /// <summary>
        /// NCP0043: a use of a place that may write it, which a parameter passed in place where in memory is not, nor any part of one: a
        /// store, a resize, a string made its own, an atomic write, a take, a value hook's place, a reference bound to it or returned,
        /// and an argument for a parameter by reference, which may write (a parameter passed in place where in memory takes it, read only).
        /// NCP0045: such a use of a read-only global or of a part of it (Documents/architecture/core-math-library-v1-draft.md, section
        /// 5.3); its address is the code's to read through.
        /// </summary>
        void NotWritten(Expr place, string what, SourceSpan? span)
        {
            if (_readOnly.Count > 0 && ReadOnlyRoot(place) is { } name)
                Error("NCP0043", $"{what} may write '{name}', a parameter passed in place where in memory, which its function only reads", span);
            if (_readOnlyGlobals.Count > 0 && ReadOnlyGlobal(place) is { } global)
                Error("NCP0045", $"{what} may write '{global}', a read-only global", span);
        }

        /// <summary>
        /// NCP0045 (Documents/architecture/core-math-library-v1-draft.md, section 5.3): a global's constant bytes (Global.Data) on a global
        /// whose type is neither a fixed-size buffer of a primitive nor a struct, not generic, whose only field is one, or of another length
        /// than the buffer's elements take, or with an initial value, an initializer, a copy per thread or type parameters; a read-only
        /// global without data. A global with data uses globals.data.
        /// </summary>
        void CheckData(Global g)
        {
            if (!g.HasData)
            {
                Error("NCP0045", $"the read-only global '{g.Name}' has no data: only a global of constant bytes is read-only", g.Span);
                return;
            }
            _used.Add(Capabilities.GlobalData);
            var buffer = g.Type switch
            {
                FixedBufferType f => f,
                StructType { TypeArguments.IsEmpty: true } s when _structs.TryGetValue(s.Name, out var d) && d.TypeParameters.IsEmpty && d.Fields is [{ Type: FixedBufferType f }] => f,
                _ => null,
            };
            if (buffer is null || Global.DataBytes(buffer.Element, pointerSize) is not { } bytes)
                Error("NCP0045", $"the global '{g.Name}' of {g.Type} has data: only a fixed-size buffer of a primitive, or a struct whose only field is one, has", g.Span);
            else if (g.Data.Length != (long)bytes * buffer.Length)
                Error("NCP0045", $"the global '{g.Name}' has {g.Data.Length} bytes of data, where its {buffer} takes {(long)bytes * buffer.Length}", g.Span);
            if (g.Initial is not null || g.Initializer is not null || g.ThreadLocal || !g.TypeParameters.IsEmpty)
                Error("NCP0045", $"the global '{g.Name}' has data and an initial value, an initializer, a copy per thread or type parameters", g.Span);
        }

        /// <summary>Whether a function has a parameter passed in place where in memory.</summary>
        static bool HasInPlace(Function f)
        {
            foreach (var p in f.Parameters) if (p.InPlaceWhereInMemory) return true;
            return false;
        }

        /// <summary>Whether a delegate type has a parameter passed in place where in memory.</summary>
        static bool HasInPlace(DelegateType d)
        {
            for (var i = 0; i < d.Parameters.Length; i++) if (d.IsInPlace(i)) return true;
            return false;
        }

        /// <summary>
        /// NCP0043: a function with a parameter passed in place where in memory where its parameters' passing must be known before the
        /// specialization pass resolves it: the system's (an import, an export, a COM method, a function's address, a delegate of native
        /// code), and a delegate's function that takes its target by one.
        /// </summary>
        void InPlaceRefused(string what, SourceSpan? span) =>
            Error("NCP0043", $"{what} has a parameter passed in place where in memory, whose passing the specialization pass decides, where it must be known before", span);

        /// <summary>
        /// A delegate type with parameters passed in place where in memory (DelegateType.InPlaceWhereInMemory; TO-DO-PAS "Platform: A
        /// Delegate Type's const Parameter Passed in Place Where in Memory"; NCP0043): one flag for each parameter, in a module that
        /// declares parameters.in-place-where-in-memory, which the specialization pass resolves where it closes the type, so that one
        /// left after it is refused before LNIR; never on a parameter by reference.
        /// </summary>
        void CheckInPlaceDelegate(DelegateType d, SourceSpan? span)
        {
            if (d.InPlaceWhereInMemory.Length != d.Parameters.Length)
            {
                Error("NCP0043", $"{d} says for {d.InPlaceWhereInMemory.Length} parameters whether each is passed in place where in memory, and has {d.Parameters.Length}", span);
                return;
            }
            if (!HasInPlace(d)) return;
            _used.Add(Capabilities.InPlaceParameters);
            if (!m.Capabilities.Contains(Capabilities.InPlaceParameters))
                Error("NCP0043", $"{d} has a parameter passed in place where in memory, only in a module that declares {Capabilities.InPlaceParameters}, which the specialization pass resolves", span);
            for (var i = 0; i < d.Parameters.Length; i++)
                if (d.IsInPlace(i) && i < d.ByRef.Length && d.ByRef[i])
                    Error("NCP0043", $"parameter {i + 1} of {d} is passed in place where in memory and by reference", span);
        }

        /// <summary>NCP0020: frontends leave lifetimes implicit; only the lifetime lowering writes Retain and Release.</summary>
        void Explicit(SourceSpan? span)
        {
            if (!m.LifetimesExplicit) Error("NCP0020", "an explicit lifetime operation in a module whose lifetimes are implicit", span);
        }

        void ExpectInteger(HType t, SourceSpan? span)
        {
            if (t is not PrimitiveType { Kind: PrimitiveKind.I32 or PrimitiveKind.I64 or PrimitiveKind.U32 or PrimitiveKind.U64 or PrimitiveKind.NInt })
                Error("NCP0006", $"an index or length must be an integer, not {t}", span);
        }

        /// <summary>
        /// A constrained call: the function is a method of an interface in the type parameter's constraints or of one
        /// they extend (an IFormattable's on an ISpanFormattable; Generic.Bases), or a virtual
        /// method of a class they reach (with no base class, the root class's: the language's object, the one the module names, or in
        /// a module that names none its only class without a base); the receiver is a
        /// value of the type parameter, and the other arguments match the method's parameters as the constraint constructs it.
        /// </summary>
        HType ConstrainedCallType(ConstrainedCall cc)
        {
            CheckType(cc.Constrained, cc.Span);
            if (cc.Constrained is not TypeParameterType tp || !_scope.TryGetValue(tp.Name, out var d))
            {
                Error("NCP0006", $"a constrained call needs a type parameter in scope, not {cc.Constrained}", cc.Span);
                return HType.Void;
            }
            // A static one names an interface's static member: abstract, or virtual with the interface's own body.
            if (!_functions.TryGetValue(cc.Function, out var method) || method.Owner is not { } owner
                || (cc.Static ? method.Kind != FunctionKind.Static || !_interfaces.ContainsKey(owner) : method.Kind is not (FunctionKind.Virtual or FunctionKind.Instance)))
            {
                Error("NCP0007", cc.Static ? $"'{cc.Function}' is not a static member of an interface" : $"'{cc.Function}' is not a method", cc.Span);
                return HType.Void;
            }
            // The owner as the call names it, which one of the constraints must reach: two constructions of one generic
            // interface (IEq<int> and IEq<string>) are told apart by their type arguments.
            var ownerParameters = OwnerTypeParameters(method);
            if (cc.TypeArguments.Length < ownerParameters.Length)
            {
                Error("NCP0022", $"'{cc.Function}' needs {ownerParameters.Length} type arguments for its owner, not {cc.TypeArguments.Length}", cc.Span);
                return HType.Void;
            }
            ImmutableArray<HType> ownerArguments = [.. cc.TypeArguments.Take(ownerParameters.Length)];
            HType? reached = d.Interfaces.OfType<InterfaceType>().SelectMany(i => Generic.Bases(i, _interfaces).Prepend(i))
                    .FirstOrDefault(it => it.Name == owner && it.TypeArguments.SequenceEqual(ownerArguments)) as HType
                ?? (d.BaseClass is ClassType b && Upcast(b, owner) is { } up && up.TypeArguments.SequenceEqual(ownerArguments) ? up : null)
                ?? (d.BaseClass is null && ownerArguments.IsEmpty && method.Kind == FunctionKind.Virtual && IsRootClass(owner)
                    && (m.RootClass is not null || OnlyBaseless(owner)) ? new ClassType(owner) : null);
            if (reached is null)
            {
                Error("NCP0006", $"'{cc.Function}'{Generic.Display(ownerArguments)} is not a method of the constraints of '{tp.Name}'", cc.Span);
                return HType.Void;
            }
            var map = CheckInstantiation(method.TypeParameters, [.. cc.TypeArguments.Skip(ownerParameters.Length)], $"'{method.Name}'", cc.Span);
            foreach (var (name, argument) in Generic.Map(ownerParameters, ownerArguments)) map[name] = argument;
            // A static member has no receiver: its arguments are its parameters'.
            if (cc.Static) CheckArguments(method, cc.Arguments, cc.Span, map);
            else if (cc.Arguments.IsEmpty || TypeOf(cc.Arguments[0]) != cc.Constrained)
                Error("NCP0006", $"the receiver of a constrained call must be a {cc.Constrained}", cc.Span);
            // The receiver stands in for the owner, as the call constructs it. A struct's implementation takes its place by reference, which
            // may write it, so that one passed in place where in memory is a receiver only where the constraint makes it a reference (NCP0043).
            else
            {
                if ((d.Constraints & TypeParameterConstraints.Class) == 0 && d.BaseClass is null) NotWritten(cc.Arguments[0], "a constrained call's receiver", cc.Span);
                CheckArguments(method, cc.Arguments.SetItem(0, new Const(null, Generic.Substitute(method.Parameters[0].Type, map))), cc.Span, map);
            }
            return Generic.Substitute(method.Return, map);
        }

        /// <summary>
        /// A delegate made of a function: a static one without a target, or an instance or virtual function of a class
        /// bound to a target its receiver takes; its other parameters, none by reference, and its result are the
        /// delegate type's.
        /// </summary>
        HType Combined(Expr left, Expr right, string what, SourceSpan? span)
        {
            _used.Add(Capabilities.Delegates);
            var (a, b) = (TypeOf(left), TypeOf(right));
            var type = a is NullType ? b : a;
            if (type is not DelegateType || b is not NullType && b != type)
            {
                Error("NCP0006", $"a delegate {what} needs operands of one delegate type, either of which may be null, not {a} and {b}", span);
                return type is DelegateType ? type : HType.Void;
            }
            return type;
        }

        HType MadeDelegate(MakeDelegate md)
        {
            _used.Add(Capabilities.Delegates);
            CheckType(md.Type, md.Span);
            if (md.Type is not DelegateType made) { Error("NCP0006", $"a delegate of {md.Type}, which is not a delegate type", md.Span); return HType.Void; }
            if (!_functions.TryGetValue(md.Function, out var bound)) { Error("NCP0007", $"function '{md.Function}' is not defined", md.Span); return md.Type; }
            var map = Instantiation(bound, md.TypeArguments, md.Span);
            var skip = 0;
            if (md.Target is null)
            {
                if (bound.Kind != FunctionKind.Static) Error("NCP0006", $"a delegate without a target needs a static function, not '{md.Function}'", md.Span);
            }
            // A target is an instance function's receiver, or a static function's first parameter (a closure), or an interface method's
            // receiver, a reference to the interface, through whose table the delegate binds the implementation of the object's class
            // when it is made (TO-DO "Native C#: A Delegate of an Interface Method"); not a COM interface's, nor through base.
            else if (!(bound.Kind is FunctionKind.Instance or FunctionKind.Virtual && bound.Owner is { } owner && _classes.ContainsKey(owner)
                || bound.Kind == FunctionKind.Virtual && !md.Direct && bound.Owner is { } slotOwner && _interfaces.TryGetValue(slotOwner, out var slotInterface) && slotInterface.ComId is null
                || bound.Kind == FunctionKind.Static && !bound.Parameters.IsEmpty && !bound.Parameters[0].ByRef))
                Error("NCP0006", $"a delegate's target needs an instance function of a class, a method of an interface or a static function that takes it first, not '{md.Function}'", md.Span);
            else
            {
                // A class method's delegate (the object model draft, section 4.2): a class-side virtual function's, resolved through
                // the handle's class side when it is made unless Direct, or a static function's that takes the handle first, on a
                // class handle, which the delegate never counts.
                var targetType = TypeOf(md.Target);
                var expected = Generic.Substitute(bound.Parameters[0].Type, map);
                if ((expected is ClassHandleType || targetType is ClassHandleType) && !Assignable(targetType, expected))
                    Error("NCP0038", $"the delegate's target is a {targetType}, and '{md.Function}' takes a {expected}: a class method's delegate is made on a handle of its class", md.Span);
                else Expect(targetType, expected, "the delegate's target", md.Span);
                // A target is passed by value, which a parameter passed in place where in memory is only where the pass makes it so (NCP0043).
                if (bound.Parameters[0].InPlaceWhereInMemory && bound.Kind == FunctionKind.Static)
                    InPlaceRefused($"the delegate's function '{md.Function}', whose target it takes first,", md.Span);
                skip = 1;
            }
            // A delegate made on a null target is a static function's, which takes it as its first argument (C#'s extension method bound
            // to its receiver; TO-DO "Native C#: An Extension Method's Group as a Delegate").
            if (md.NullTarget && (md.Target is null || bound.Kind != FunctionKind.Static))
                Error("NCP0006", $"a delegate made on a null target needs a static function that takes the target first, not '{md.Function}'", md.Span);
            // C#'s variance of method groups: a parameter of a base of the delegate's, a result of a class derived from its, where the
            // reference is the same pointer (KeepsRepresentation; TO-DO "M6: Binder: the Platform's Stages"); by reference, the same type,
            // or one that passes alike, a ref nint for a ref long (DelegateType.PassesAlike; TO-DO "Platform: A Delegate Over nint Taken
            // as One Over long on the 64-bit Target"). A parameter passed in place where in memory on either side meets the other as
            // InPlaceMeets says, its type then compared as for the passing they agree on (TO-DO-PAS "Platform: A Delegate Type's const
            // Parameter Passed in Place Where in Memory").
            var parameters = bound.Parameters.Skip(skip).ToList();
            var signature = bound.CallingConvention == made.CallingConvention
                && parameters.Count == made.Parameters.Length && KeepsRepresentation(Generic.Substitute(bound.Return, map), made.Return);
            for (var i = 0; signature && i < parameters.Count; i++)
            {
                var p = parameters[i];
                var type = Generic.Substitute(p.Type, map);
                bool byRef;
                if (p.InPlaceWhereInMemory || made.IsInPlace(i))
                {
                    if (InPlaceMeets(type, p.InPlaceWhereInMemory, p.ByRef, made.Parameters[i], made.IsInPlace(i), made.IsByRef(i),
                        $"parameter {i + 1 + skip} of '{md.Function}' and parameter {i + 1} of {md.Type}", md.Span) is not { } met) continue;
                    byRef = met;
                }
                else if (p.ByRef != made.IsByRef(i)) { signature = false; break; }
                else byRef = p.ByRef;
                signature = byRef ? DelegateType.PassesAlike(type, made.Parameters[i], pointerSize) : KeepsRepresentation(made.Parameters[i], type);
            }
            if (!signature) Error("NCP0006", $"'{md.Function}' does not have the signature of {md.Type}", md.Span);
            return md.Type;
        }

        /// <summary>
        /// How two parameters that meet, a function's and a delegate type's (MakeDelegate) or two delegate types' (Convert), are passed
        /// where one of them or both are passed in place where in memory (TO-DO-PAS "Platform: A Delegate Type's const Parameter Passed
        /// in Place Where in Memory"; Documents/architecture/generics-v1-draft.md, section 12.10, item 10): by reference (true) or by
        /// value (false), their types then compared as for that passing; null where they do not meet, which it reports (NCP0043). Two
        /// passed so are taken as passing by value, compared so (KeepsRepresentation: one layout, which the pass resolves alike). One
        /// passed so against one without it only where its type has no type parameter, so that the rule (InPlaceParameters) passes it
        /// as the other is passed before the pass, by reference or by value: a frontend binds a function's parameter by reference there
        /// only where its language refuses writes to it, since the platform cannot see that it only reads (the frontend contract
        /// draft's capability parameters.in-place-where-in-memory).
        /// </summary>
        bool? InPlaceMeets(HType a, bool aInPlace, bool aByRef, HType b, bool bInPlace, bool bByRef, string what, SourceSpan? span)
        {
            if (aInPlace && bInPlace) return false;
            var (flagged, otherByRef) = aInPlace ? (a, bByRef) : (b, aByRef);
            if (HasTypeParameter(flagged))
            {
                Error("NCP0043", $"{what} meet with one passed in place where in memory of {flagged}, whose passing only each instance knows, and the other not", span);
                return null;
            }
            var inPlace = InPlace(flagged);
            if (inPlace == otherByRef) return inPlace;
            Error("NCP0043", $"{what} meet with one passed in place where in memory of {flagged}, which the rule passes {(inPlace ? "in place" : "by value")}, and the other passed {(otherByRef ? "by reference" : "by value")}", span);
            return null;
        }

        /// <summary>
        /// Whether a type with no type parameter is passed in place, by reference, where a parameter of it is passed in place where in
        /// memory: the pass's rule (InPlaceParameters.InPlace), a struct laid out from its definition's fields at its type arguments, and
        /// one with value hooks by its definition and those fields (HasValueHooks).
        /// </summary>
        bool InPlace(HType closed) => InPlaceParameters.InPlace(closed, StructLayout, IsComInterface, HasValueHooks, pointerSize);

        /// <summary>
        /// Whether a struct has value hooks for the rule (InPlaceParameters.HasValueHooks), from its definition and its fields at its
        /// type arguments, as the pass finds it; none for a struct not defined, and none past StructLayout's depth.
        /// </summary>
        bool HasValueHooks(StructType s)
        {
            if (!_structs.TryGetValue(s.Name, out var definition) || _layoutDepth > 32) return false;
            _layoutDepth++;
            try
            {
                var map = Generic.Map(definition.TypeParameters, s.TypeArguments);
                return InPlaceParameters.HasValueHooks(definition, [.. definition.Fields.Select(f => f with { Type = Generic.Substitute(f.Type, map) })], HasValueHooks);
            }
            finally { _layoutDepth--; }
        }

        // How deep StructLayout or HasValueHooks has gone: a struct that holds itself, which no module verifies, ends there.
        int _layoutDepth;

        (long Size, long Align) StructLayout(StructType s)
        {
            if (!_structs.TryGetValue(s.Name, out var definition) || _layoutDepth > 32) return (0, 1);
            _layoutDepth++;
            try
            {
                var map = Generic.Map(definition.TypeParameters, s.TypeArguments);
                return InPlaceParameters.FieldsLayout([.. definition.Fields.Select(f => f with { Type = Generic.Substitute(f.Type, map) })], StructLayout, IsComInterface, definition.Alignment, pointerSize);
            }
            finally { _layoutDepth--; }
        }

        bool IsComInterface(string name) => _interfaces.TryGetValue(name, out var i) && i.ComId is not null;

        /// <summary>Whether a type names a type parameter anywhere in it: a template's, which only the specialization pass closes.</summary>
        static bool HasTypeParameter(HType type)
        {
            switch (type)
            {
                case PrimitiveType: return false;
                case TypeParameterType: return true;
                case ClassType c: return HasTypeParameter(c.TypeArguments);
                case ClassHandleType h: return HasTypeParameter(h.TypeArguments);
                case StructType s: return HasTypeParameter(s.TypeArguments);
                case InterfaceType i: return HasTypeParameter(i.TypeArguments);
                case ArrayType a: return HasTypeParameter(a.Element);
                case NullableType n: return HasTypeParameter(n.Value);
                case PointerType p: return HasTypeParameter(p.Element);
                case FixedBufferType f: return HasTypeParameter(f.Element);
                case VectorType v: return HasTypeParameter(v.Element);
                case DelegateType d: return HasTypeParameter(d.Parameters) || HasTypeParameter(d.Return);
                case DistinctType d: return HasTypeParameter(d.Underlying) || HasTypeParameter(d.TypeArguments);
                default: return false;
            }
        }

        static bool HasTypeParameter(ImmutableArray<HType> types)
        {
            foreach (var t in types) if (HasTypeParameter(t)) return true;
            return false;
        }

        /// <summary>
        /// What New and NewThrough run on the new object of a class (the object model draft, section 4.2; NCP0016): a constructor of the
        /// class or of a base, or a Constructs function of either, its arguments checked as the class's view of the function's owner
        /// instantiates it, the new object its receiver.
        /// </summary>
        void CheckConstructor(ClassType created, string constructor, ImmutableArray<Expr> arguments, string what, SourceSpan? span)
        {
            if (!_functions.TryGetValue(constructor, out var ctor) || !(ctor.Kind == FunctionKind.Constructor || ctor.Kind == FunctionKind.Virtual && ctor.Constructs)
                || ctor.Owner is not { } owner || !_classes.ContainsKey(owner) || Upcast(created, owner) is not { } view)
            {
                Error("NCP0016", $"'{constructor}' is neither a constructor nor a constructing function of {created.Name} or of a base, for {what}", span);
                foreach (var argument in arguments) TypeOf(argument);
                return;
            }
            CheckArguments(ctor, arguments.Insert(0, new Const(null, created)), span, Generic.Map(ClassParameters(owner), view.TypeArguments));
        }

        void CheckArguments(Function callee, ImmutableArray<Expr> arguments, SourceSpan? span, IReadOnlyDictionary<string, HType>? map = null)
        {
            if (arguments.Length != callee.Parameters.Length)
            {
                Error("NCP0008", $"'{callee.Name}' takes {callee.Parameters.Length} arguments, not {arguments.Length}", span);
                return;
            }
            for (int i = 0; i < arguments.Length; i++)
            {
                var parameter = callee.Parameters[i];
                var type = map is not null ? Generic.Substitute(parameter.Type, map) : parameter.Type;
                if (!parameter.ByRef)
                {
                    // The message is made only for an error: natively each argument's would cost a number's text and a
                    // concatenation (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
                    var argumentType = TypeOf(arguments[i]);
                    if (!(argumentType is VoidType && type is VoidType) && !Assignable(argumentType, type))
                        Expect(argumentType, type, $"argument {i + 1} of '{callee.Name}'", span);
                }
                else if (!IsPlace(arguments[i]))
                    Error("NCP0021", $"argument {i + 1} of '{callee.Name}' is passed by reference, so it must be a place", span);
                else if (TypeOf(arguments[i]) is var placeType && placeType != type)
                    Error("NCP0006", $"argument {i + 1} of '{callee.Name}' is passed by reference, so it must be a {type}, not {placeType}", span);
                else NotWritten(arguments[i], $"argument {i + 1} of '{callee.Name}', passed by reference,", span);
            }
        }
    }
}
