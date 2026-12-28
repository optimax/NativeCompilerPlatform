// The specialization pass (Documents/architecture/generics-v1-draft.md, section 5): a module with generic templates in,
// a module without them out. From its roots, every definition that is not generic, it instantiates each generic class,
// struct, function and global that the code reaches, once per instantiation, substituting the type arguments and
// resolving the operations whose meaning depends on them, until no new instantiation appears.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;

namespace NativeCompiler.Generics;

/// <summary>The specialized module, or the errors that prevented it.</summary>
public sealed record SpecializationResult(Module? Module, ImmutableArray<VerifierError> Errors)
{
    /// <summary>
    /// The data initializers the pass listed because a type information fact reached their global, which the module did not list
    /// (Documents/architecture/generics-v1-draft.md, section 12.5), each with that global, in the order listed: a generic entry's
    /// instantiation has no Initializer of its own, so that only this pairs it with its initializer. A second prune reaches each
    /// only with its global (Pruning.PruneSpecialized; TO-DO-PAS "Platform: Type Information Pruned Again After Specialization").
    /// </summary>
    public ImmutableArray<(string Initializer, string Global)> ReachedInformation { get; init; } = Empty<(string Initializer, string Global)>.Array;
}

public static class Specializer
{
    /// <summary>The deepest nesting of type arguments before instantiation is taken not to end (NCP2002).</summary>
    public const int MaxDepth = 16;
    /// <summary>The most instantiations of one definition before instantiation is taken not to end (NCP2002).</summary>
    public const int MaxInstantiations = 10_000;

    /// <summary>
    /// Specializes a verified module. One without templates (that does not declare generics.templates) comes back as
    /// it is, but for its type information, which it drops; the result never declares the capability. With everyTable (the core's image, which other images' objects and
    /// tests meet; TO-DO "Modules: The Core as a DLL"), every value interface has its boxes' tables, and each array type the
    /// module makes has its tables for every interface arrays implement, as if each were tested. A module that declares
    /// parameters.in-place-where-in-memory goes through the pass with templates or without, which resolves each such parameter in
    /// every function and every delegate type, and each call's and Invoke's argument for it (InPlaceParameters); the result never
    /// declares that capability either.
    /// </summary>
    public static SpecializationResult Specialize(Module module, bool everyTable = false, bool sharedCore = false, int pointerSize = 8) =>
        module.Capabilities.Contains(Capabilities.GenericTemplates) || module.Capabilities.Contains(Capabilities.InPlaceParameters)
            ? new Run(module, everyTable, sharedCore, pointerSize).Specialize()
            // A module without templates may still describe its types for others' (Module.TypeInfos), which no later stage reads.
            : new(module.TypeInfos.IsEmpty ? module : module with { TypeInfos = Empty<TypeInfoEntry>.Array }, []);

    sealed class Run(Module m, bool everyTable, bool sharedCore, int pointerSize)
    {
        static readonly IReadOnlyDictionary<string, HType> None = new Dictionary<string, HType>();

        readonly Dictionary<string, ClassDef> _classes = m.Classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
        readonly Dictionary<string, StructDef> _structs = m.Structs.ToDictionary(s => s.Name, StringComparer.Ordinal);
        readonly Dictionary<string, InterfaceDef> _interfaces = m.Interfaces.ToDictionary(i => i.Name, StringComparer.Ordinal);
        readonly Dictionary<string, Function> _functions = m.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
        readonly Dictionary<string, Global> _globals = m.Globals.ToDictionary(g => g.Name, StringComparer.Ordinal);
        // Each slot of a generic virtual method (the function that introduces it) and the functions that fill it.
        readonly Dictionary<string, List<Function>> _slots = new(StringComparer.Ordinal);

        // What the pass writes, in the order it writes it, and the specializations it has asked for.
        readonly List<ClassDef> _outClasses = [];
        readonly List<StructDef> _outStructs = [];
        readonly List<InterfaceDef> _outInterfaces = [];
        // The initializers of the generic types' instantiations, in the order they are made.
        readonly List<string> _outInitializers = [];

        /// <summary>
        /// A generic type's initializer for an instantiation, once: when the type or one of its static fields is instantiated. An
        /// instantiation of a data initializer is listed where its template is, and that of a global of type information (information,
        /// the instantiated global) among the data initializers too (Documents/architecture/generics-v1-draft.md, section 12.5).
        /// </summary>
        void Initialize(string? initializer, ImmutableArray<HType> arguments, SourceSpan? span, string? information = null)
        {
            if (initializer is null) return;
            var name = FunctionName(initializer, arguments, span);
            if (!_initialized.Add(name)) return;
            if (_dataListed.Contains(initializer))
            {
                if (!_outDataInstances.TryGetValue(initializer, out var made)) _outDataInstances[initializer] = made = [];
                made.Add(name);
                return;
            }
            if (information is not null)
            {
                _outDataReached.Add(name);
                _reachedInformation.Add((name, information));
                return;
            }
            _outInitializers.Add(name);
            // An instantiation of a first-use initializer runs on first use too (TO-DO "M5: The Parser Natively").
            if (_firstUse.Contains(initializer)) _outFirstUse.Add(name);
        }

        // The generics' neutral forms (Documents/architecture/generics-v1-draft.md, section 12), in a module that declares
        // generics.type-facts: the data initializers the module lists, the instantiations made of its generic ones in their order,
        // and the initializers of type information that facts reached, not listed by the module, in the order reached.
        readonly bool _typeFacts = m.Capabilities.Contains(Capabilities.GenericTypeFacts);
        readonly HashSet<string> _dataListed = new(m.DataInitializers, StringComparer.Ordinal);
        readonly Dictionary<string, List<string>> _outDataInstances = new(StringComparer.Ordinal);
        readonly List<string> _outDataReached = [];
        readonly HashSet<string> _dataReached = new(StringComparer.Ordinal);
        // Those reached initializers with their globals (SpecializationResult.ReachedInformation).
        readonly List<(string Initializer, string Global)> _reachedInformation = [];
        // The globals the type information's entries name, whose instantiations' initializers are data initializers.
        readonly HashSet<string> _entryGlobals = new(m.TypeInfos.Select(e => e.Global).OfType<string>(), StringComparer.Ordinal);
        readonly HashSet<string> _firstUse = [.. m.FirstUseInitializers];
        readonly List<string> _outFirstUse = [];
        // The initializers listed, found without a search of the list at each EnsureInitialized (TO-DO "Self-Hosting:
        // Specialization and HNIR's Forms Natively at Speed").
        readonly HashSet<string> _initialized = new(StringComparer.Ordinal);

        /// <summary>A generic type's EnsureInitialized: its instantiation's initializer, made and listed as Initialize makes it.</summary>
        Stmt Ensure(EnsureInitialized ei)
        {
            var arguments = Arguments(ei.TypeArguments);
            Initialize(ei.Initializer, arguments, ei.Span);
            return new EnsureInitialized(FunctionName(ei.Initializer, arguments, ei.Span)) { Span = ei.Span };
        }
        readonly List<ArrayInterface> _outArrayInterfaces = [];
        readonly HashSet<string> _arrayTables = new(StringComparer.Ordinal);
        // The element types of arrays that become objects or interface references, and the interfaces such references are
        // tested or cast against, by their text: arrays' tables for them, so that the tests find arrays (TO-DO "M6: Non-Generic Collections in the Core").
        // Their types are substituted, not closed: a delegate type with a parameter passed in place where in memory and its resolved
        // twin are two texts here, whose tables ArrayTable makes once, closed and named by the resolved type (_arrayTables).
        readonly Dictionary<string, HType> _escapedArrays = new(StringComparer.Ordinal);
        readonly Dictionary<string, InterfaceType> _testedInterfaces = new(StringComparer.Ordinal);
        // The pairs taken, by the interface's text and the element's (TextPairComparer).
        readonly HashSet<(string Interface, string Element)> _testedArrays = new(TextPairComparer.Instance);
        // How many of the tested interfaces and the escaped arrays the rounds before have paired, and how many of the tested
        // interfaces they have looked up among the value interfaces (Specialize).
        int _pairedTested, _pairedEscaped, _valuedTested;
        // The value interfaces of the interfaces objects are tested or cast against, or values converted to: their boxes'
        // tables (ValueTable; TO-DO "Native C#: Gaps in Everyday C#", item 10).
        readonly List<ValueInterface> _outValueInterfaces = [];
        readonly HashSet<string> _valueTables = new(StringComparer.Ordinal);
        readonly List<Function> _outFunctions = [];
        readonly List<Global> _outGlobals = [];
        readonly HashSet<string> _requested = new(StringComparer.Ordinal);
        readonly Queue<Action> _work = new();
        readonly Dictionary<string, int> _instantiations = new(StringComparer.Ordinal);
        readonly Dictionary<string, int> _depths = new(StringComparer.Ordinal);
        readonly Dictionary<string, (string Definition, ImmutableArray<HType> Arguments)> _origins = new(StringComparer.Ordinal);
        readonly List<VerifierError> _errors = [];
        string _where = "";

        // The function being rewritten: its template's variables, the substitution, and the temporaries the pass adds.
        Dictionary<string, HType> _vars = new(StringComparer.Ordinal);
        IReadOnlyDictionary<string, HType> _map = None;
        List<Local> _temporaries = [];
        // The temporaries' lists of the rewrites done, cleared, for the next (Rewrite).
        readonly Stack<List<Local>> _spareTemporaries = new();

        void Error(string code, string message, SourceSpan? span) => _errors.Add(new(code, message, _where, span));

        public SpecializationResult Specialize()
        {
            foreach (var f in m.Functions.Where(IsGenericVirtual))
            {
                var slot = SlotOf(f).Name;
                if (!_slots.TryGetValue(slot, out var fillers)) _slots[slot] = fillers = [];
                fillers.Add(f);
            }
            // The roots: what is not generic, rewritten so that the constructed types in it name specializations.
            foreach (var c in m.Classes.Where(c => c.TypeParameters.IsEmpty))
            {
                _where = c.Name;
                _outClasses.Add(RewriteClass(c, None));
                FillGenericSlots(c.Name, c.Implementations, None, c.Name);
            }
            foreach (var s in m.Structs.Where(s => s.TypeParameters.IsEmpty))
            {
                _where = s.Name;
                _outStructs.Add(RewriteStruct(s, None, [], s.Name));
                FillGenericSlots(s.Name, s.Implementations, None, s.Name);
            }
            foreach (var g in m.Globals.Where(g => g.TypeParameters.IsEmpty)) _outGlobals.Add(g with { Type = Close(g.Type, None) });
            foreach (var i in m.Interfaces.Where(i => i.TypeParameters.IsEmpty))
            {
                _where = i.Name;
                _outInterfaces.Add(i with { Bases = [.. i.Bases.Select(b => (InterfaceType)Close(b, None))] });
            }
            foreach (var f in m.Functions.Where(f => !IsGeneric(f)))
            {
                _where = f.Name;
                // A struct's hook made ahead, to see whether its body is empty (HooksOf), is taken as it was made.
                if (_made.TryGetValue(f.Name, out var ahead)) _made.Remove(f.Name);
                var rewritten = ahead ?? Rewrite(f, None);
                _outFunctions.Add(rewritten);
                if (_typeFacts) _byName[f.Name] = rewritten;
            }
            while (true)
            {
                while (_work.TryDequeue(out var next)) next();
                // The core's image: every value interface, and each interface arrays implement for each array it makes, as tested.
                if (everyTable)
                {
                    foreach (var v in m.ValueInterfaces) _testedInterfaces.TryAdd(v.Interface.ToString(), v.Interface);
                    // An integer element's kind too (sbyte for byte, short for ushort, ...): the backend makes the kind's arrays'
                    // descriptor for the element's arrays, which name it, and a client imports it for the arrays of the kind it makes,
                    // so it needs the tables though the core makes no such array (TO-DO "Native C#: Enum's Members by Type and Format").
                    foreach (var e in _escapedArrays.Values.ToList())
                        if (new ArrayType(e).IntegerKind is { } kind) _escapedArrays.TryAdd(kind.ToString(), kind);
                    foreach (var e in _escapedArrays.Values.ToList())
                        foreach (var a in m.ArrayInterfaces)
                        {
                            if (a.Element is not null || !_interfaces.TryGetValue(a.Interface, out var definition) || definition.TypeParameters.Length > 1) continue;
                            var tested = new InterfaceType(a.Interface) { TypeArguments = definition.TypeParameters.IsEmpty ? [] : [e] };
                            _testedInterfaces.TryAdd(tested.ToString(), tested);
                        }
                }
                else if (sharedCore)
                {
                    // A client of the core's DLL exports no types of its own, but its boxed enums and escaped arrays enter the
                    // core's DLL as object or System.Enum, where the core tests them against non-generic interfaces (IComparable,
                    // IFormattable, IList, IEnumerable) whose call sites were stubbed in pruning. Adding only non-generic
                    // interfaces avoids instantiating generic interfaces such as IEnumValue<ConsoleKey> for unreferenced core enums.
                    foreach (var v in m.ValueInterfaces)
                        if (v.Interface.TypeArguments.IsEmpty) _testedInterfaces.TryAdd(v.Interface.ToString(), v.Interface);
                    foreach (var a in m.ArrayInterfaces)
                        if (a.Element is null && _interfaces.TryGetValue(a.Interface, out var definition) && definition.TypeParameters.IsEmpty)
                            _testedInterfaces.TryAdd(a.Interface, new InterfaceType(a.Interface));
                }
                // An array that became an object or an interface reference may be tested or cast against an interface arrays
                // implement: their table for it, which may need more functions specialized (TO-DO "M6: Non-Generic Collections in the Core").
                // By covariance and variance too (TO-DO "Native C#: Variance in Type Tests"): arrays of references tested against a
                // construction whose type argument their elements convert to (ArrayTableFor).
                // The tested interfaces and the escaped arrays are only added to, in their order, and whether a pair is taken
                // depends on the pair alone: a round looks only at the pairs with one added since the round before, in the same
                // order. Every pair's types written as text at every round was half the pass natively on the compiler's joining
                // module (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
                // An interface of no type arguments pairs with every escaped array; one of one type argument with the array of
                // that element, found by its key, and, where arrays implement the interface and the argument is a reference type,
                // with each array of references whose elements may convert to it, in the arrays' order (ArrayTableFor: a value
                // type's or a type parameter's array converts to no other); one of more with none. Each interface compared with
                // every array was a tenth of the pass natively.
                // A pair is taken by the texts the tables keep their types by, not written out again for it, nor for the
                // conversion it may need (ArrayTableFor): the texts written and joined for each pair were the most the pairing
                // allocated (TO-DO "Self-Hosting: The Compiler's Own Allocations").
                var escaped = _escapedArrays.ToList();
                Dictionary<string, int>? escapedAt = null;
                var pending = new List<(InterfaceType Interface, HType Element)>();
                var testedAt = 0;
                foreach (var tested in _testedInterfaces)
                {
                    var (iText, i) = (tested.Key, tested.Value);
                    var start = testedAt++ < _pairedTested ? _pairedEscaped : 0;
                    if (start >= escaped.Count) continue;
                    if (i.TypeArguments.IsEmpty)
                    {
                        for (var k = start; k < escaped.Count; k++)
                            if (_testedArrays.Add((iText, escaped[k].Key))) pending.Add((i, escaped[k].Value));
                    }
                    else if (i.TypeArguments.Length == 1)
                    {
                        var argument = i.TypeArguments[0];
                        var argumentText = argument.ToString();
                        if (!IsValue(argument) && argument is not TypeParameterType && ArraysImplement(i.Name))
                        {
                            for (var k = start; k < escaped.Count; k++)
                            {
                                var (eText, e) = (escaped[k].Key, escaped[k].Value);
                                if (eText == argumentText)
                                {
                                    if (_testedArrays.Add((iText, eText))) pending.Add((i, e));
                                }
                                else if (!IsValue(e) && e is not TypeParameterType && ArrayTableFor(i, argumentText, e, eText) is { } table
                                    && _testedArrays.Add((ReferenceEquals(table.Interface, i) ? iText : table.Interface.ToString(), eText)))
                                    pending.Add(table);
                            }
                            continue;
                        }
                        if (escapedAt is null)
                        {
                            escapedAt = new(StringComparer.Ordinal);
                            for (var k = 0; k < escaped.Count; k++) escapedAt[escaped[k].Key] = k;
                        }
                        if (escapedAt.TryGetValue(argumentText, out var at) && at >= start && _testedArrays.Add((iText, escaped[at].Key)))
                            pending.Add((i, escaped[at].Value));
                    }
                }
                _pairedTested = testedAt;
                _pairedEscaped = escaped.Count;
                // What those conversions need in turn (ElementConversion): the tables of strings and arrays for the interfaces their
                // elements convert to, through which the backend's adapted tables convert them.
                var needed = false;
                foreach (var (escapedElement, interfaceTested) in _conversionNeeds)
                {
                    if (escapedElement is not null) needed |= _escapedArrays.TryAdd(escapedElement.ToString(), escapedElement);
                    needed |= _testedInterfaces.TryAdd(interfaceTested.ToString(), interfaceTested);
                }
                _conversionNeeds.Clear();
                // A primitive's boxes, and decimal's, may be tested or cast against an interface the type implements, as arrays may.
                var values = new List<ValueInterface>();
                testedAt = 0;
                foreach (var i in _testedInterfaces.Values)
                    if (testedAt++ >= _valuedTested && ValueInterfacesNamed(i.Name) is { } named)
                        foreach (var v in named)
                            if (v.Interface.TypeArguments.SequenceEqual(i.TypeArguments) && _valueTables.Add(i + "|" + v.Type)) values.Add(v);
                _valuedTested = testedAt;
                if (pending.Count == 0 && values.Count == 0 && !needed) break;
                _map = None;
                foreach (var (i, e) in pending) ArrayTable(i, e, null);
                foreach (var v in values) ValueTable(v);
            }

            if (_errors.Count > 0) return new(null, [.. _errors]);
            return new(m with
            {
                Capabilities = m.Capabilities.Remove(Capabilities.GenericTemplates).Remove(Capabilities.GenericVirtualMethods).Remove(Capabilities.InPlaceParameters),
                Classes = BasesFirst([.. _outClasses.Select(c => _genericImplementations.TryGetValue(c.Name, out var g) ? c with { Implementations = [.. c.Implementations, .. g] } : c)]),
                Structs = [.. _outStructs.Select(s => _genericImplementations.TryGetValue(s.Name, out var g) ? s with { Implementations = [.. s.Implementations, .. g] } : s)],
                Interfaces = [.. _outInterfaces.Select(i => _genericSlots.TryGetValue(i.Name, out var g) ? i with { Methods = [.. i.Methods, .. g] } : i)],
                Functions = [.. InTableOrder()],
                Globals = [.. _outGlobals],
                ArrayInterfaces = [.. _outArrayInterfaces],
                // Resolved in the constrained calls on primitive types; what remains are their boxes' tables (ValueTable).
                ValueInterfaces = [.. _outValueInterfaces],
                // The instantiations' initializers first: the program's others may read their statics.
                Initializers = [.. _outInitializers, .. m.Initializers],
                FirstUseInitializers = [.. m.FirstUseInitializers.Where(i => m.Initializers.Contains(i)), .. _outFirstUse],
                DataInitializers = DataInitializersMade(),
                // Matched where facts asked for them (Fact); no later stage reads them.
                TypeInfos = Empty<TypeInfoEntry>.Array,
            }, []) { ReachedInformation = [.. _reachedInformation] };
        }

        /// <summary>
        /// The data initializers (generics' section 12.5): first those of the type information facts reached that the module does not
        /// list, then the module's, a generic one's place taken by its instantiations', in the order they were made.
        /// </summary>
        ImmutableArray<string> DataInitializersMade()
        {
            if (_outDataReached.Count == 0 && _outDataInstances.Count == 0
                && !m.DataInitializers.Any(d => _functions.TryGetValue(d, out var f) && !f.TypeParameters.IsEmpty)) return m.DataInitializers;
            var made = new List<string>(_outDataReached);
            foreach (var d in m.DataInitializers)
                if (_outDataInstances.TryGetValue(d, out var instances)) made.AddRange(instances);
                else if (!(_functions.TryGetValue(d, out var f) && !f.TypeParameters.IsEmpty)) made.Add(d);
            return [.. made];
        }

        // The module's value interfaces by their interfaces' names and by their types, each list in the module's order, made
        // when first asked for: each tested interface, each constrained call on a value and each value's table looked through
        // all of them, the compiler's joining module's two thousand (TO-DO "Self-Hosting: Specialization and HNIR's Forms
        // Natively at Speed").
        Dictionary<string, List<ValueInterface>>? _valueInterfacesByName;
        Dictionary<HType, List<ValueInterface>>? _valueInterfacesByType;
        static readonly List<ValueInterface> s_noValueInterfaces = [];

        /// <summary>The module's value interfaces of a type, in the module's order.</summary>
        List<ValueInterface> ValueInterfacesOf(HType type)
        {
            if (_valueInterfacesByType is null)
            {
                _valueInterfacesByType = [];
                foreach (var v in m.ValueInterfaces)
                {
                    if (!_valueInterfacesByType.TryGetValue(v.Type, out var typed)) _valueInterfacesByType[v.Type] = typed = [];
                    typed.Add(v);
                }
            }
            return _valueInterfacesByType.TryGetValue(type, out var found) ? found : s_noValueInterfaces;
        }

        /// <summary>The module's value interfaces of an interface's name, in the module's order, or null for none.</summary>
        List<ValueInterface>? ValueInterfacesNamed(string name)
        {
            if (_valueInterfacesByName is null)
            {
                _valueInterfacesByName = new(StringComparer.Ordinal);
                foreach (var v in m.ValueInterfaces)
                {
                    if (!_valueInterfacesByName.TryGetValue(v.Interface.Name, out var named)) _valueInterfacesByName[v.Interface.Name] = named = [];
                    named.Add(v);
                }
            }
            return _valueInterfacesByName.TryGetValue(name, out var found) ? found : null;
        }

        // ----- Definitions -----

        ImmutableArray<TypeParameterDef> OwnerParameters(Function f) => f.Owner is not { } o ? []
            : _classes.TryGetValue(o, out var c) ? c.TypeParameters
            : _structs.TryGetValue(o, out var s) ? s.TypeParameters
            : _interfaces.TryGetValue(o, out var i) ? i.TypeParameters : [];

        /// <summary>A function with type parameters of its own or of its owner: a template.</summary>
        bool IsGeneric(Function f) => !f.TypeParameters.IsEmpty || !OwnerParameters(f).IsEmpty;

        ImmutableArray<Field> Fields(ImmutableArray<Field> fields, IReadOnlyDictionary<string, HType> map) =>
            [.. fields.Select(f => f with { Type = Close(f.Type, map) })];

        /// <summary>A class with its base, fields, interfaces and interface implementations specialized by the map.</summary>
        ClassDef RewriteClass(ClassDef c, IReadOnlyDictionary<string, HType> map)
        {
            var self = SelfType(c.Name);
            return c with
            {
                Base = c.Base is { } b && !c.BaseTypeArguments.IsEmpty ? ClassName(b, [.. c.BaseTypeArguments.Select(a => CloseArgument(a, map))], c.Span) : c.Base,
                BaseTypeArguments = [],
                TypeParameters = [],
                Fields = Fields(c.Fields, map),
                Interfaces = [.. c.Interfaces, .. c.ConstructedInterfaces.Select(i => ((InterfaceType)Close(i, map)).Name)],
                ConstructedInterfaces = [],
                // An implementation in a generic base is that base's specialization's, as this class constructs it. Those of
            // interfaces' generic methods are FillGenericSlots's.
                Implementations = [.. c.Implementations.Where(i => !IsStaticMember(i) && !IsInterfaceGeneric(i.InterfaceMethod)).Select(i => Implementing(_functions.TryGetValue(i.Function, out var f) && IsGeneric(f) && f.Owner is { } owner
                    && Upcast(self, owner) is { } view
                    ? i with { Function = FunctionName(f.Name, [.. view.TypeArguments.Select(a => CloseArgument(a, map))], c.Span) } : i, map, c.Span))],
                // Its messages' methods and its delegations' getters, as it constructs their owners, as its implementations
                // (Documents/architecture/object-model-v1-draft.md, section 4.2). Its type information is one global for all, or
                // each instantiation's own where the global is generic (MakeClass).
                Messages = c.Messages.IsEmpty ? c.Messages : [.. c.Messages.Select(m => m with { Function = Described(m.Function, self, map, c.Span) })],
                Delegations = c.Delegations.IsEmpty ? c.Delegations : [.. c.Delegations.Select(d => d with { Getter = Described(d.Getter, self, map, c.Span) })],
                // The constructors a handle makes its objects by, its own, specialized with it (section 4.5).
                OwnConstructors = c.OwnConstructors is { } own ? own with { Constructors = [.. own.Constructors.Select(k => Described(k, self, map, c.Span))] } : null,
            };
        }

        /// <summary>A function a class's descriptor names, specialized as the class constructs the function's owner where that is generic.</summary>
        string Described(string function, HType self, IReadOnlyDictionary<string, HType> map, SourceSpan? span) =>
            _functions.TryGetValue(function, out var f) && IsGeneric(f) && f.Owner is { } owner && Upcast(self, owner) is { } view
                ? FunctionName(f.Name, [.. view.TypeArguments.Select(a => CloseArgument(a, map))], span) : function;

        /// <summary>
        /// A struct with its fields, interfaces and implementations specialized by the map; its functions take the arguments. Name is
        /// the specialization's, or the struct's own where it is not generic.
        /// </summary>
        StructDef RewriteStruct(StructDef s, IReadOnlyDictionary<string, HType> map, ImmutableArray<HType> arguments, string name)
        {
            // Its finalizer, specialized with it (TO-DO "Platform: Array Elements Finalized by the Frontend"); in a module of the
            // generics' neutral forms, with its value hooks, each dropped where its body comes out empty (HooksOf).
            Hooks hooks = _typeFacts ? HooksOf(name) : new(null, null, s.Finalizer is { } finalizer ? FunctionName(finalizer, arguments, s.Span) : null);
            return s with
            {
                TypeParameters = [],
                Fields = Fields(s.Fields, map),
                Interfaces = [.. s.Interfaces, .. s.ConstructedInterfaces.Select(i => ((InterfaceType)Close(i, map)).Name)],
                ConstructedInterfaces = [],
                // Its implementations are its functions' specializations, which a constrained call on it may call; those of
                // interfaces' generic methods, FillGenericSlots's.
                Implementations = [.. s.Implementations.Where(i => !IsStaticMember(i) && !IsInterfaceGeneric(i.InterfaceMethod)).Select(i => Implementing(i with { Function = FunctionName(i.Function, arguments, s.Span) }, map, s.Span))],
                Finalizer = hooks.Finalizer,
                ValueInitializer = hooks.Initializer,
                Assigner = hooks.Assigner,
                // Its object's cast and test, whose uses the pass makes calls of their specializations (ObjectStruct).
                ObjectCast = null,
                ObjectTest = null,
            };
        }

        /// <summary>
        /// An implementation of an interface's static member (TO-DO "Native C#: Generic Math"), which no table has: a
        /// constrained call finds it in the type's definition (TypeImplementation), so a specialization leaves it out.
        /// </summary>
        bool IsStaticMember(Implementation i) => _functions.TryGetValue(i.InterfaceMethod, out var member) && member.Kind == FunctionKind.Static;

        /// <summary>An implementation of a constructed interface's method names that method's specialization.</summary>
        Implementation Implementing(Implementation i, IReadOnlyDictionary<string, HType> map, SourceSpan? span) =>
            i.InterfaceTypeArguments.IsEmpty ? i
                : i with { InterfaceMethod = FunctionName(i.InterfaceMethod, [.. i.InterfaceTypeArguments.Select(a => CloseArgument(a, map))], span), InterfaceTypeArguments = [] };

        // Each owner's functions in the module's order, found once: each instantiation of a class, and each `new T()`, looks
        // for its definition's, which a search of all the module's functions made quadratic (TO-DO "Self-Hosting:
        // Specialization and HNIR's Forms Natively at Speed").
        Dictionary<string, List<Function>>? _owned;
        static readonly List<Function> s_ownsNone = [];

        /// <summary>The functions a class, struct or interface owns, in the module's order.</summary>
        List<Function> Owned(string owner)
        {
            if (_owned is null)
            {
                _owned = new(StringComparer.Ordinal);
                foreach (var f in m.Functions)
                    if (f.Owner is { } o)
                    {
                        if (!_owned.TryGetValue(o, out var functions)) _owned[o] = functions = [];
                        functions.Add(f);
                    }
            }
            return _owned.TryGetValue(owner, out var owned) ? owned : s_ownsNone;
        }

        void MakeClass(ClassDef c, ImmutableArray<HType> arguments, string name)
        {
            _where = name;
            var map = Generic.Map(c.TypeParameters, arguments);
            // Its type information, where the global is generic, its own (generics' section 12.5), whose initializer is listed where its
            // template's is.
            var typeInfo = c.TypeInfo is { } info && _globals.TryGetValue(info, out var holds) && !holds.TypeParameters.IsEmpty ? GlobalName(info, arguments, c.Span) : c.TypeInfo;
            _outClasses.Add(RewriteClass(c, map) with { Name = name, RuntimeName = _runtimeNames[name], Initializer = null, TypeInfo = typeInfo });
            FillGenericSlots(c.Name, c.Implementations, map, name);
            Initialize(c.Initializer, arguments, c.Span);
            // Its VMT and its destruction: every virtual function, abstract ones too, and its destructor, specialized with it.
            var virtuals = new List<string>();
            foreach (var f in Owned(c.Name).Where(f => f.TypeParameters.IsEmpty && f.Kind is FunctionKind.Virtual or FunctionKind.Destructor))
                if (FunctionName(f.Name, arguments, f.Span) is var specialized && f.Kind == FunctionKind.Virtual) virtuals.Add(specialized);
            _tableOrders.Add(virtuals);
            // And its generic virtual methods, for each instantiation of their slots made so far (SpecializeSlot makes those after).
            if (!_classInstantiations.TryGetValue(c.Name, out var instances)) _classInstantiations[c.Name] = instances = [];
            instances.Add(arguments);
            foreach (var g in Owned(c.Name).Where(IsGenericVirtual))
            {
                var slot = SlotOf(g);
                foreach (var (slotOwner, method) in _slotInstantiations.GetValueOrDefault(slot.Name) ?? []) OverrideFor(g, arguments, slot, slotOwner, method);
            }
        }

        void MakeStruct(StructDef s, ImmutableArray<HType> arguments, string name)
        {
            _where = name;
            var map = Generic.Map(s.TypeParameters, arguments);
            _outStructs.Add(RewriteStruct(s, map, arguments, name) with { Name = name, RuntimeName = _runtimeNames[name], Initializer = null });
            FillGenericSlots(s.Name, s.Implementations, map, name);
            Initialize(s.Initializer, arguments, s.Span);
        }

        /// <summary>
        /// A constructed interface: its methods' specializations, each an abstract function the interface owns, and its
        /// bases as it constructs them.
        /// </summary>
        void MakeInterface(InterfaceDef i, ImmutableArray<HType> arguments, string name)
        {
            _where = name;
            var map = Generic.Map(i.TypeParameters, arguments);
            _outInterfaces.Add(i with
            {
                Name = name,
                RuntimeName = _runtimeNames[name],
                TypeParameters = [],
                Origin = i.Name,
                OriginArguments = arguments,
                Variances = [.. i.TypeParameters.Select(p => p.Variance)],
                Methods = [.. i.Methods.Select(m => FunctionName(m, arguments, null))],
                Bases = [.. i.Bases.Select(b => (InterfaceType)Close(b, map))],
            });
        }

        void MakeGlobal(Global g, ImmutableArray<HType> arguments, string name)
        {
            _where = name;
            _outGlobals.Add(g with { Name = name, TypeParameters = [], Type = Close(g.Type, Generic.Map(g.TypeParameters, arguments)), Initializer = null });
            Initialize(g.Initializer, arguments, g.Span, _entryGlobals.Contains(g.Name) ? name : null);
        }

        void MakeFunction(Function f, ImmutableArray<HType> arguments, string name)
        {
            // A struct's hook made ahead, to see whether its body is empty (HooksOf), is taken as it was made.
            if (_made.TryGetValue(name, out var ahead)) _made.Remove(name);
            var made = ahead ?? Specialized(f, arguments, name);
            _outFunctions.Add(made);
            if (_typeFacts) _byName[name] = made;
            if (IsGenericVirtual(f)) SpecializeSlot(f, arguments);
        }

        /// <summary>A generic function specialized by its arguments, the owner's and then its own, under its specialization's name.</summary>
        Function Specialized(Function f, ImmutableArray<HType> arguments, string name)
        {
            var owner = OwnerParameters(f);
            // The owner's type parameters and then the function's, each mapped to its argument, for as many as both have
            // (Generic.Map), in a table of the ones before, cleared: the rewrite keeps nothing of it, and a table made for each
            // function, with the parameters joined into an array for it, was the most the pass allocated after the names
            // (TO-DO "Self-Hosting: The Compiler's Own Allocations").
            var map = _spareMaps.Count > 0 ? _spareMaps.Pop() : new Dictionary<string, HType>(StringComparer.Ordinal);
            for (var i = 0; i < owner.Length + f.TypeParameters.Length && i < arguments.Length; i++)
                map.Add(i < owner.Length ? owner[i].Name : f.TypeParameters[i - owner.Length].Name, arguments[i]);
            try
            {
                var ownerName = f.Owner is { } o && !owner.IsEmpty ? TypeName(o, arguments[..owner.Length], f.Span) : f.Owner;
                return Rewrite(f, map) with { Name = name, Owner = ownerName };
            }
            finally
            {
                map.Clear();
                _spareMaps.Push(map);
            }
        }

        readonly Stack<Dictionary<string, HType>> _spareMaps = new();

        static bool IsGenericVirtual(Function f) => f.Kind == FunctionKind.Virtual && !f.TypeParameters.IsEmpty;

        /// <summary>The generic virtual method that introduces the slot a function overrides, or fills itself.</summary>
        Function SlotOf(Function f)
        {
            var steps = 0;
            while (f.Overrides is { } o && _functions.TryGetValue(o, out var overridden) && IsGenericVirtual(overridden) && steps++ <= _functions.Count) f = overridden;
            return f;
        }

        // Each slot's instantiations, as its class's type arguments and its own; the instantiations made of each generic
        // class, whose overrides of the slots made before or after it are instantiated for it (TO-DO "M6: Binder: the Platform's Stages").
        readonly Dictionary<string, List<(ImmutableArray<HType> Owner, ImmutableArray<HType> Method)>> _slotInstantiations = new(StringComparer.Ordinal);
        readonly HashSet<string> _slotsInstantiated = new(StringComparer.Ordinal);
        readonly Dictionary<string, List<ImmutableArray<HType>>> _classInstantiations = new(StringComparer.Ordinal);

        /// <summary>
        /// A generic virtual method instantiated: its slot and every override of the slot, with the same type arguments of
        /// their own, so that each class's VMT has its own implementation of that instantiation (the draft's section 6). An
        /// override in a generic class is instantiated for each instantiation of its class that sees the slot's class as the
        /// slot's instantiation has it (OverrideFor), those made later as they are made (MakeClass).
        /// </summary>
        void SpecializeSlot(Function f, ImmutableArray<HType> arguments)
        {
            if (f.Owner is { } interfaceOwner && _interfaces.ContainsKey(interfaceOwner))
            {
                InterfaceSlot(f, arguments);
                return;
            }
            var slot = SlotOf(f);
            var ownerLength = OwnerParameters(f).Length;
            if (SlotOwnerArguments(f, arguments[..ownerLength], slot) is not { } slotOwner) return;
            var method = arguments[ownerLength..];
            if (!_slotsInstantiated.Add(slot.Name + Generic.Display([.. slotOwner, .. method]))) return;
            if (!_slotInstantiations.TryGetValue(slot.Name, out var instantiations)) _slotInstantiations[slot.Name] = instantiations = [];
            instantiations.Add((slotOwner, method));
            foreach (var filler in _slots.GetValueOrDefault(slot.Name) ?? [])
                if (OwnerParameters(filler).IsEmpty) OverrideFor(filler, [], slot, slotOwner, method);
                else if (filler.Owner is { } owner)
                    foreach (var instance in _classInstantiations.GetValueOrDefault(owner) ?? []) OverrideFor(filler, instance, slot, slotOwner, method);
        }

        /// <summary>The type arguments of a slot's class as a function's class with these arguments sees it; null where it cannot.</summary>
        ImmutableArray<HType>? SlotOwnerArguments(Function f, ImmutableArray<HType> ownerArguments, Function slot)
        {
            if (OwnerParameters(slot).IsEmpty) return [];
            if (f.Owner is not { } owner || slot.Owner is not { } slotOwner || Upcast(SelfType(owner), slotOwner) is not { } view)
            {
                Unsupported("a generic virtual method of a generic type", f.Span);
                return null;
            }
            var map = Generic.Map(OwnerParameters(f), ownerArguments);
            return [.. view.TypeArguments.Select(a => CloseArgument(a, map))];
        }

        /// <summary>An override, in its class with these arguments, of a slot's instantiation, where the class sees the slot's class so.</summary>
        void OverrideFor(Function filler, ImmutableArray<HType> ownerArguments, Function slot, ImmutableArray<HType> slotOwner, ImmutableArray<HType> method)
        {
            if (SlotOwnerArguments(filler, ownerArguments, slot) is { } seen && Generic.Display(seen) == Generic.Display(slotOwner))
                FunctionName(filler.Name, [.. ownerArguments, .. method], filler.Span);
        }

        // ----- Generic methods of interfaces -----

        // The generic methods of interfaces (TO-DO "Native C#: Generic Methods Through Interfaces", the user's answer (b)): for
        // each, the types that implement it, each class and struct and each instantiation of a generic one as it is made, with
        // the interface's type arguments as the type has them and the function that implements it, its owner's type arguments
        // as the type has them; for each interface, the instantiations of its generic methods made, which its table has after
        // its own methods; for each type, its implementations of those, which its tables have.
        readonly Dictionary<string, List<(string Type, ImmutableArray<HType> Interface, string Function, ImmutableArray<HType> FunctionOwner)>> _genericFillers = new(StringComparer.Ordinal);
        readonly Dictionary<string, List<string>> _genericSlots = new(StringComparer.Ordinal);
        readonly Dictionary<string, List<Implementation>> _genericImplementations = new(StringComparer.Ordinal);

        /// <summary>Whether a function is a generic method of an interface, whose instantiations are methods of the interface's table.</summary>
        bool IsInterfaceGeneric(string name) => _functions.TryGetValue(name, out var f) && IsGenericVirtual(f) && f.Owner is { } owner && _interfaces.ContainsKey(owner);

        /// <summary>
        /// A type's implementations of interfaces' generic methods, the type's definition made with this map under this name:
        /// each the implementing function, a generic base's as the type constructs that base, at the type arguments of each
        /// instantiation of the method made so far for the interface as the type has it (InterfaceSlot implements those made after).
        /// </summary>
        void FillGenericSlots(string definition, ImmutableArray<Implementation> implementations, IReadOnlyDictionary<string, HType> map, string name)
        {
            foreach (var i in implementations.Where(i => IsInterfaceGeneric(i.InterfaceMethod)))
            {
                if (!_functions.TryGetValue(i.Function, out var f) || f.Owner is not { } owner
                    || (owner == definition ? Generic.ParameterTypes(OwnerParameters(f)) : Upcast(SelfType(definition), owner)?.TypeArguments) is not { } view)
                {
                    Unsupported($"'{i.Function}', an implementation of '{i.InterfaceMethod}' outside the type and its bases,", f?.Span);
                    continue;
                }
                ImmutableArray<HType> functionOwner = [.. view.Select(a => CloseArgument(a, map))];
                ImmutableArray<HType> interfaceArguments = [.. i.InterfaceTypeArguments.Select(a => CloseArgument(a, map))];
                if (!_genericFillers.TryGetValue(i.InterfaceMethod, out var fillers)) _genericFillers[i.InterfaceMethod] = fillers = [];
                fillers.Add((name, interfaceArguments, i.Function, functionOwner));
                foreach (var (slotOwner, method) in _slotInstantiations.GetValueOrDefault(i.InterfaceMethod) ?? [])
                    if (Generic.Display(slotOwner) == Generic.Display(interfaceArguments)) ImplementGeneric(name, i.InterfaceMethod, slotOwner, method, i.Function, functionOwner, f.Span);
            }
        }

        /// <summary>
        /// An instantiation of an interface's generic method: a method of the interface's table, as the instantiation constructs
        /// the interface, after its own; each type that implements the interface so has its implementation's at the same type arguments.
        /// </summary>
        void InterfaceSlot(Function f, ImmutableArray<HType> arguments)
        {
            var ownerLength = OwnerParameters(f).Length;
            var (slotOwner, method) = (arguments[..ownerLength], arguments[ownerLength..]);
            var name = FunctionName(f.Name, arguments, f.Span);
            if (!_slotsInstantiated.Add(name)) return;
            if (!_slotInstantiations.TryGetValue(f.Name, out var instantiations)) _slotInstantiations[f.Name] = instantiations = [];
            instantiations.Add((slotOwner, method));
            var owner = InterfaceName(f.Owner!, slotOwner, f.Span);
            if (!_genericSlots.TryGetValue(owner, out var slots)) _genericSlots[owner] = slots = [];
            slots.Add(name);
            foreach (var (type, interfaceArguments, function, functionOwner) in _genericFillers.GetValueOrDefault(f.Name) ?? [])
                if (Generic.Display(interfaceArguments) == Generic.Display(slotOwner)) ImplementGeneric(type, f.Name, slotOwner, method, function, functionOwner, f.Span);
        }

        /// <summary>A type's implementation of an instantiation of an interface's generic method: its implementing function's at the same type arguments.</summary>
        void ImplementGeneric(string type, string slot, ImmutableArray<HType> slotOwner, ImmutableArray<HType> method, string function, ImmutableArray<HType> functionOwner, SourceSpan? span)
        {
            if (!_genericImplementations.TryGetValue(type, out var implementations)) _genericImplementations[type] = implementations = [];
            implementations.Add(new Implementation(FunctionName(slot, [.. slotOwner, .. method], span), FunctionName(function, [.. functionOwner, .. method], span)));
        }

        // ----- Requests -----

        /// <summary>
        /// Asks for a specialization once; false if it was asked for before, or if it is one too many or nested too
        /// deep (NCP2002), which ends instantiation that would not.
        /// </summary>
        bool Request(string definition, string name, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            if (!_requested.Add(name)) return false;
            _origins[name] = (definition, arguments);
            // The deepest argument in a loop: natively a query's delegate and enumerator were made for each request (TO-DO
            // "Self-Hosting: The Compiler's Own Allocations"). The arguments of a request are never none.
            var deepest = 0;
            for (var i = 0; i < arguments.Length; i++) deepest = Math.Max(deepest, Depth(arguments[i]));
            var depth = 1 + deepest;
            _depths[name] = depth;
            var count = _instantiations[definition] = _instantiations.GetValueOrDefault(definition) + 1;
            if (depth <= MaxDepth && count <= MaxInstantiations) return true;
            Error("NCP2002", $"the instantiation of '{definition}' does not end: {name}", span);
            return false;
        }

        int Depth(HType t) => t switch
        {
            ClassType c => _depths.GetValueOrDefault(c.Name, 1),
            StructType s => _depths.GetValueOrDefault(s.Name, 1),
            ArrayType a => 1 + Depth(a.Element),
            NullableType n => 1 + Depth(n.Value),
            _ => 1,
        };

        // The names below ask for a specialization the first time it is named, and only then make the work's closure, in a
        // method of its own (Make): one in the naming method, capturing its parameters, was made at every call (TO-DO
        // "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").

        // The names made, by their definitions and arguments, a table for each kind: a type or a call named again and again in
        // the functions specialized was a name written out each time, with its arguments' names, and looked up as a string,
        // half of what the pass allocated (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed"). A name
        // in a table has been requested, so a name found there asks for nothing.
        readonly Dictionary<(string Definition, ImmutableArray<HType> Arguments), string> _classNames = new(InstantiationComparer.Instance);
        readonly Dictionary<(string Definition, ImmutableArray<HType> Arguments), string> _structNames = new(InstantiationComparer.Instance);
        readonly Dictionary<(string Definition, ImmutableArray<HType> Arguments), string> _interfaceNames = new(InstantiationComparer.Instance);
        readonly Dictionary<(string Definition, ImmutableArray<HType> Arguments), string> _functionNames = new(InstantiationComparer.Instance);
        readonly Dictionary<(string Definition, ImmutableArray<HType> Arguments), string> _globalNames = new(InstantiationComparer.Instance);

        /// <summary>
        /// A definition's name and its arguments, equal where the arguments are equal types: Display writes equal types alike. The
        /// arguments are closed (Arguments, CloseArgument, ClosedEach), so that a delegate type among them has its parameters passed in
        /// place where in memory resolved (Closed, Resolved): two delegate type arguments that differ only by the flag, which
        /// DelegateType.Equals tells apart, are one key once resolved, and so one instantiation, named by the resolved type, whose
        /// Display is one name for Request (TO-DO-PAS "Platform: A Delegate Type's const Parameter Passed in Place Where in Memory").
        /// DelegateType.GetHashCode, which leaves the flag out, stays consistent with Equals.
        /// </summary>
        sealed class InstantiationComparer : IEqualityComparer<(string Definition, ImmutableArray<HType> Arguments)>
        {
            public static readonly InstantiationComparer Instance = new();

            public bool Equals((string Definition, ImmutableArray<HType> Arguments) x, (string Definition, ImmutableArray<HType> Arguments) y)
            {
                if (x.Definition != y.Definition || x.Arguments.Length != y.Arguments.Length) return false;
                for (var i = 0; i < x.Arguments.Length; i++)
                    if (!x.Arguments[i].Equals(y.Arguments[i])) return false;
                return true;
            }

            public int GetHashCode((string Definition, ImmutableArray<HType> Arguments) key)
            {
                // In a loop by index: natively a foreach made the arguments' enumerator on the heap.
                var hash = key.Definition.GetHashCode();
                for (var i = 0; i < key.Arguments.Length; i++) hash = hash * 31 + key.Arguments[i].GetHashCode();
                return hash;
            }
        }

        /// <summary>
        /// Two types' texts, equal where both texts are: the keys of the pairs taken and the conversions found, which were the
        /// texts joined by a bar, two strings made for each lookup (TO-DO "Self-Hosting: The Compiler's Own Allocations").
        /// </summary>
        sealed class TextPairComparer : IEqualityComparer<(string, string)>
        {
            public static readonly TextPairComparer Instance = new();

            public bool Equals((string, string) x, (string, string) y) => x.Item1 == y.Item1 && x.Item2 == y.Item2;

            public int GetHashCode((string, string) key) => key.Item1.GetHashCode() * 31 + key.Item2.GetHashCode();
        }

        /// <summary>The name of an instantiation named before, or null.</summary>
        static string? Known(Dictionary<(string Definition, ImmutableArray<HType> Arguments), string> names, string definition, ImmutableArray<HType> arguments) =>
            names.TryGetValue((definition, arguments), out var known) ? known : null;

        string ClassName(string name, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            if (arguments.IsEmpty || !_classes.TryGetValue(name, out var c)) return name;
            if (Known(_classNames, name, arguments) is { } known) return known;
            var special = name + Generic.Display(arguments);
            _classNames[(name, arguments)] = special;
            if (Request(name, special, arguments, span))
            {
                NameAtRunTime(special, c.RuntimeName ?? RuntimeNames.Default(c.Name), arguments);
                Make(c, arguments, special);
            }
            return special;
        }

        void Make(ClassDef c, ImmutableArray<HType> arguments, string special) => _work.Enqueue(() => MakeClass(c, arguments, special));

        string StructName(string name, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            if (arguments.IsEmpty || !_structs.TryGetValue(name, out var s)) return name;
            if (Known(_structNames, name, arguments) is { } known) return known;
            var special = name + Generic.Display(arguments);
            _structNames[(name, arguments)] = special;
            if (Request(name, special, arguments, span))
            {
                NameAtRunTime(special, s.RuntimeName ?? RuntimeNames.Default(s.Name), arguments);
                Make(s, arguments, special);
            }
            return special;
        }

        void Make(StructDef s, ImmutableArray<HType> arguments, string special) => _work.Enqueue(() => MakeStruct(s, arguments, special));

        // The runtime names of the instantiations made, by their HNIR names: each written when it is first requested,
        // its arguments', instantiations themselves, having been requested before it (TO-DO "M6: Binder: Type Reflection").
        readonly Dictionary<string, string> _runtimeNames = new(StringComparer.Ordinal);

        // A pattern's {N:d} is the argument's described name, its type information's (generics' section 12.5; DescribedNames).
        void NameAtRunTime(string special, string definition, ImmutableArray<HType> arguments) =>
            _runtimeNames[special] = RuntimeNames.Instance(definition, arguments.Select(a => RuntimeNames.Of(a, RuntimeNameOf)),
                _typeFacts && definition.Contains(":d}", StringComparison.Ordinal) ? DescribedNames(arguments) : null);

        /// <summary>The runtime name of a class, struct or interface by its HNIR name: an instantiation's, or the definition's own; null for Default's.</summary>
        string? RuntimeNameOf(HType named)
        {
            var name = named switch { ClassType c => c.Name, StructType s => s.Name, InterfaceType i => i.Name, _ => "" };
            if (_runtimeNames.TryGetValue(name, out var instance)) return instance;
            return named switch
            {
                ClassType when _classes.TryGetValue(name, out var c) => c.RuntimeName,
                StructType when _structs.TryGetValue(name, out var s) => s.RuntimeName,
                InterfaceType when _interfaces.TryGetValue(name, out var i) => i.RuntimeName,
                _ => null,
            };
        }

        string TypeName(string name, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            if (_structs.ContainsKey(name)) return StructName(name, arguments, span);
            if (_interfaces.ContainsKey(name)) return InterfaceName(name, arguments, span);
            return ClassName(name, arguments, span);
        }

        string InterfaceName(string name, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            if (arguments.IsEmpty || !_interfaces.TryGetValue(name, out var i)) return name;
            if (Known(_interfaceNames, name, arguments) is { } known) return known;
            var special = name + Generic.Display(arguments);
            _interfaceNames[(name, arguments)] = special;
            if (Request(name, special, arguments, span))
            {
                NameAtRunTime(special, i.RuntimeName ?? RuntimeNames.Default(i.Name), arguments);
                Make(i, arguments, special);
            }
            return special;
        }

        void Make(InterfaceDef i, ImmutableArray<HType> arguments, string special) => _work.Enqueue(() => MakeInterface(i, arguments, special));

        string FunctionName(string name, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            if (arguments.IsEmpty || !_functions.TryGetValue(name, out var f)) return name;
            if (Known(_functionNames, name, arguments) is { } known) return known;
            var special = name + Generic.Display(arguments);
            _functionNames[(name, arguments)] = special;
            if (Request(name, special, arguments, span)) Make(f, arguments, special);
            return special;
        }

        void Make(Function f, ImmutableArray<HType> arguments, string special)
        {
            var where = _where;
            _work.Enqueue(() => { _where = special; MakeFunction(f, arguments, special); _where = where; });
        }

        string GlobalName(string name, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            if (arguments.IsEmpty || !_globals.TryGetValue(name, out var g)) return name;
            if (Known(_globalNames, name, arguments) is { } known) return known;
            var special = name + Generic.Display(arguments);
            _globalNames[(name, arguments)] = special;
            if (Request(name, special, arguments, span)) Make(g, arguments, special);
            return special;
        }

        void Make(Global g, ImmutableArray<HType> arguments, string special) => _work.Enqueue(() => MakeGlobal(g, arguments, special));

        /// <summary>NCP2003: what the pass does not specialize yet (constrained calls, generic virtual methods, generic interfaces).</summary>
        void Unsupported(string what, SourceSpan? span) => Error("NCP2003", $"{what} is not specialized yet", span);

        // ----- Types -----

        /// <summary>
        /// A type of the template, substituted and closed: a constructed type becomes its specialization, named by its
        /// definition and arguments (`Box<T>[int]`), which the pass is asked to write.
        /// </summary>
        HType Close(HType t, IReadOnlyDictionary<string, HType> map) => Closed(Generic.Substitute(t, map), null);

        // A type made of types that close to themselves closes to itself, kept rather than copied, and so do such types in
        // turn: an array's, a delegate's, ... type made again for each was much of what the specializer allocated (TO-DO
        // "Self-Hosting: The Compiler's Own Allocations"). An instantiation is the one type made: named by its specialization.
        HType Closed(HType t, SourceSpan? span)
        {
            switch (t)
            {
                case TypeParameterType p:
                    Error("NCP2001", $"type parameter '{p.Name}' has no type argument", span);
                    return HType.Void;
                case ClassType { TypeArguments.IsEmpty: false } c:
                    return new ClassType(ClassName(c.Name, ClosedEach(c.TypeArguments, span), span));
                case ClassHandleType { TypeArguments.IsEmpty: false } h:
                    return new ClassHandleType(ClassName(h.Class, ClosedEach(h.TypeArguments, span), span));
                case StructType { TypeArguments.IsEmpty: false } s:
                    return new StructType(StructName(s.Name, ClosedEach(s.TypeArguments, span), span));
                case InterfaceType { TypeArguments.IsEmpty: false } i:
                    return new InterfaceType(InterfaceName(i.Name, ClosedEach(i.TypeArguments, span), span));
                case ArrayType a:
                {
                    var element = Closed(a.Element, span);
                    return ReferenceEquals(element, a.Element) ? a : new ArrayType(element);
                }
                case PointerType p:
                {
                    var element = Closed(p.Element, span);
                    return ReferenceEquals(element, p.Element) ? p : new PointerType(element);
                }
                case VectorType v:
                {
                    var element = Closed(v.Element, span);
                    return ReferenceEquals(element, v.Element) ? v : v with { Element = element };
                }
                case FixedBufferType f:
                {
                    var element = Closed(f.Element, span);
                    return ReferenceEquals(element, f.Element) ? f : f with { Element = element };
                }
                case DelegateType d:
                {
                    var (parameters, returned) = (ClosedEach(d.Parameters, span), Closed(d.Return, span));
                    if (!d.InPlaceWhereInMemory.IsDefaultOrEmpty) return Resolved(d, parameters, returned);
                    return parameters == d.Parameters && ReferenceEquals(returned, d.Return) ? d : d with { Parameters = parameters, Return = returned };
                }
                case NullableType n:
                {
                    var value = Closed(n.Value, span);
                    return ReferenceEquals(value, n.Value) ? n : new NullableType(value);
                }
                // A type argument of a distinct type (generics' section 12.2) keeps its identity, its parts closed.
                case DistinctType d:
                {
                    var (underlying, arguments) = (Closed(d.Underlying, span), ClosedEach(d.TypeArguments, span));
                    return ReferenceEquals(underlying, d.Underlying) && arguments == d.TypeArguments ? d : d with { Underlying = underlying, TypeArguments = arguments };
                }
                default: return t;
            }
        }

        /// <summary>Types closed in order, in a loop rather than a query and its closure; the types themselves where each closes to itself.</summary>
        ImmutableArray<HType> ClosedEach(ImmutableArray<HType> types, SourceSpan? span)
        {
            HType[]? closed = null;
            for (var i = 0; i < types.Length; i++)
            {
                var type = Closed(types[i], span);
                if (closed is null)
                {
                    if (ReferenceEquals(type, types[i])) continue;
                    closed = new HType[types.Length];
                    for (var k = 0; k < i; k++) closed[k] = types[k];
                }
                closed[i] = type;
            }
            return closed is null ? types : Made(closed);
        }

        HType SelfType(string owner) =>
            _classes.TryGetValue(owner, out var c) ? new ClassType(owner) { TypeArguments = Generic.ParameterTypes(c.TypeParameters) }
            : _structs.TryGetValue(owner, out var s) ? new StructType(owner) { TypeArguments = Generic.ParameterTypes(s.TypeParameters) }
            : new ClassType(owner);

        ClassType? BaseOf(ClassType c)
        {
            if (!_classes.TryGetValue(c.Name, out var d) || d.Base is not { } b) return null;
            if (d.BaseTypeArguments.IsEmpty) return new ClassType(b);
            var map = Generic.Map(d.TypeParameters, c.TypeArguments);
            var arguments = new HType[d.BaseTypeArguments.Length];
            for (var i = 0; i < arguments.Length; i++) arguments[i] = Generic.Substitute(d.BaseTypeArguments[i], map);
            return new ClassType(b) { TypeArguments = Made(arguments) };
        }

        /// <summary>The class named, as a class derived from it constructs it; null if it is not a base.</summary>
        ClassType? Upcast(HType from, string name)
        {
            var steps = 0;
            for (var c = from as ClassType; c is not null && steps++ <= _classes.Count; c = BaseOf(c))
                if (c.Name == name) return c;
            return null;
        }

        static bool IsValue(HType t) => t is PrimitiveType or StructType or NullableType or EnumType;

        // ----- Functions -----

        Function Rewrite(Function f, IReadOnlyDictionary<string, HType> map)
        {
            var (outerVars, outerMap, outerTemporaries, outerReturned) = (_vars, _map, _temporaries, _returned);
            _vars = _spareVars.Count > 0 ? _spareVars.Pop() : new(StringComparer.Ordinal);
            _returned = f.Return;
            foreach (var p in f.Parameters) _vars[p.Name] = p.Type;
            foreach (var l in f.Locals) _vars[l.Name] = l.Type;
            _map = map;
            _temporaries = _spareTemporaries.Count > 0 ? _spareTemporaries.Pop() : [];
            try
            {
                var body = f.IsAbstract ? f.Body : Block(f.Body);
                // Closed in the order the queries closed them, parameters, result, then locals, which the requests they make keep.
                // A parameter or a local whose type closes to itself is kept, not copied: a copy of each was the most the rewrite
                // allocated (TO-DO "Self-Hosting: The Compiler's Own Allocations").
                // One passed in place where in memory is resolved by its closed type: by reference where the type's values live in
                // memory, else by value (InPlaceParameters), in a template's instantiation and in a function that is not generic alike.
                var parameters = new Parameter[f.Parameters.Length];
                for (var i = 0; i < parameters.Length; i++)
                {
                    var parameter = f.Parameters[i];
                    var type = Close(parameter.Type, map);
                    parameters[i] = parameter.InPlaceWhereInMemory ? parameter with { Type = type, ByRef = InPlace(type), InPlaceWhereInMemory = false }
                        : ReferenceEquals(type, parameter.Type) ? parameter : parameter with { Type = type };
                }
                var returned = Close(f.Return, map);
                var locals = new Local[f.Locals.Length + _temporaries.Count];
                for (var i = 0; i < f.Locals.Length; i++)
                {
                    var local = f.Locals[i];
                    var type = Close(local.Type, map);
                    locals[i] = ReferenceEquals(type, local.Type) ? local : local with { Type = type };
                }
                for (var i = 0; i < _temporaries.Count; i++) locals[f.Locals.Length + i] = _temporaries[i];
                return f with
                {
                    Parameters = Made(parameters),
                    Return = returned,
                    Locals = Made(locals),
                    Body = body,
                    Overrides = Overridden(f, map),
                    TypeParameters = Empty<TypeParameterDef>.Array,
                };
            }
            finally
            {
                // The table goes back cleared for the next rewrite, unless it grew large, whose clearing would go through all
                // its buckets: a table for each function rewritten was the most the pass allocated after the names (TO-DO
                // "Self-Hosting: Specialization and HNIR's Forms Natively at Speed"). The temporaries' list goes back cleared too.
                var used = _vars;
                var temporaries = _temporaries;
                (_vars, _map, _temporaries, _returned) = (outerVars, outerMap, outerTemporaries, outerReturned);
                if (used.Count <= 64)
                {
                    used.Clear();
                    _spareVars.Push(used);
                }
                temporaries.Clear();
                _spareTemporaries.Push(temporaries);
            }
        }

        readonly Stack<Dictionary<string, HType>> _spareVars = new();
        // The result type of the function being rewritten, as its template writes it: ResultPlace's (TypeOf).
        HType _returned = HType.Void;

        /// <summary>The function an override overrides, as the overriding class constructs its base.</summary>
        string? Overridden(Function f, IReadOnlyDictionary<string, HType> map)
        {
            if (f.Overrides is not { } name || !_functions.TryGetValue(name, out var o) || !IsGeneric(o)) return f.Overrides;
            // An override of a generic virtual method overrides the same instantiation of it: its own type arguments.
            if (!o.TypeParameters.IsEmpty)
            {
                // Of a generic class, as the overriding class constructs it (TO-DO "M6: Binder: the Platform's Stages").
                ImmutableArray<HType> ownerArguments = [];
                if (!OwnerParameters(o).IsEmpty)
                {
                    if (f.Owner is not { } derived || o.Owner is not { } overriddenOwner || Upcast(SelfType(derived), overriddenOwner) is not { } seen)
                    {
                        Unsupported("a generic virtual method of a generic type", f.Span);
                        return name;
                    }
                    ownerArguments = [.. seen.TypeArguments.Select(a => CloseArgument(a, map))];
                }
                // As type arguments, an enum's kept (CloseArgument), as the calls of the slot have it (`Accept<RetargetOptions, Symbol>`).
                return FunctionName(name, [.. ownerArguments, .. f.TypeParameters.Select(p => CloseArgument(new TypeParameterType(p.Name), map))], f.Span);
            }
            return f.Owner is { } owner && o.Owner is { } baseOwner && Upcast(SelfType(owner), baseOwner) is { } view
                ? FunctionName(name, [.. view.TypeArguments.Select(a => CloseArgument(a, map))], f.Span) : name;
        }

        string Temporary(HType type)
        {
            var name = $"$special{_temporaries.Count}";
            _temporaries.Add(new Local(name, type));
            return name;
        }

        // A block's statements, an expression's operands and type arguments rewritten in loops, each in order: natively a query
        // for each, its enumerator and the list it filled, were a third of the pass (TO-DO "Self-Hosting: Specialization and
        // HNIR's Forms Natively at Speed").
        Block Block(Block b)
        {
            var statements = b.Statements;
            var rewritten = new Stmt[statements.Length];
            for (var i = 0; i < rewritten.Length; i++) rewritten[i] = Stmt(statements[i]);
            return new(Made(rewritten)) { Span = b.Span };
        }

        /// <summary>An array made into an immutable one without a copy; none as the process's empty one (Empty).</summary>
        static ImmutableArray<T> Made<T>(T[] items) => items.Length == 0 ? Empty<T>.Array : System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsImmutableArray(items);

        Stmt Stmt(Stmt s) => s switch
        {
            Block b => Block(b),
            ExprStmt { Expression: ValueHook hook } => Hooked(hook),
            ExprStmt e => e with { Expression = Expr(e.Expression) },
            EnsureInitialized { TypeArguments.IsEmpty: false } ei => Ensure(ei),
            Assign a => a with { Target = Expr(a.Target), Value = Expr(a.Value) },
            StoreUncounted su => su with { Pointer = Expr(su.Pointer), Value = Expr(su.Value) },
            // A condition of type facts (generics' section 12.4), SizeOf and FieldOffset among them in a module of any language: only the
            // branch it takes, specialized.
            If i when Folded(i.Condition) is { } taken => taken ? Block(i.Then) : i.Else is { } otherwise ? Block(otherwise) : Nothing(i.Span),
            If i => i with { Condition = Expr(i.Condition), Then = Block(i.Then), Else = i.Else is null ? null : Block(i.Else) },
            While w => w with { Condition = Expr(w.Condition), Body = Block(w.Body), Step = w.Step is null ? null : Block(w.Step) },
            BreakableBlock bb => bb with { Body = Block(bb.Body) },
            Return r => r with { Value = r.Value is null ? null : Expr(r.Value) },
            BindRef br => br with { Place = Expr(br.Place) },
            Free fr => fr with { Instance = Expr(fr.Instance) },
            EndInstance ei => ei with { Instance = Expr(ei.Instance) },
            Release rl => rl with { Value = Expr(rl.Value) },
            Throw th => th with { Exception = Expr(th.Exception) },
            FailFast ff => ff with { Message = ff.Message is null ? null : Expr(ff.Message) },
            Try t => Tried(t),
            _ => s,   // Break, Continue, Rethrow
        };

        /// <summary>
        /// A try rewritten; one without catches whose finally type facts emptied (generics' section 12.4: a temporary's end that only a
        /// managed type argument needs) is its body alone.
        /// </summary>
        Stmt Tried(Try t)
        {
            var tried = TryOf(t);
            return _typeFacts && tried.Catches.IsEmpty && t.Finally is { } written && !IsEmpty(written) && tried.Finally is { } made && IsEmpty(made) ? tried.Body : tried;
        }

        /// <summary>
        /// A try rewritten. A method of its own: its lambda, capturing the try, was made at every call of Stmt (TO-DO
        /// "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
        /// </summary>
        Try TryOf(Try t) => t with
        {
            Body = Block(t.Body),
            Catches = [.. t.Catches.Select(c => c with { ExceptionClass = NotGeneric(c.ExceptionClass, t.Span), Filter = c.Filter is null ? null : Expr(c.Filter), Body = Block(c.Body) })],
            Finally = t.Finally is null ? null : Block(t.Finally),
        };

        /// <summary>
        /// The specialization of a constructor that New or NewThrough names, as the class created constructs the constructor's
        /// owner: its own class's with the class's closed arguments, or a base class's with the base's arguments as the class
        /// constructs it (Documents/architecture/object-model-v1-draft.md, section 4.2); the constructor itself where neither
        /// is generic.
        /// </summary>
        string ConstructorName(ClassType created, ImmutableArray<HType> closed, string constructor, SourceSpan? span)
        {
            if (!_functions.TryGetValue(constructor, out var f) || f.Owner is not { } owner) return constructor;
            if (owner == created.Name) return FunctionName(constructor, closed, span);
            return Upcast(created, owner) is { TypeArguments.IsEmpty: false } view ? FunctionName(constructor, Arguments(view.TypeArguments), span) : constructor;
        }

        // ----- Parameters passed in place where in memory (InPlaceParameters) -----

        // The functions of the module, templates or not, with a parameter passed in place where in memory, whose calls' arguments
        // for it Passed makes places where the closed type passes it in place; none in a module without the capability.
        readonly HashSet<string> _inPlaceFunctions = new(m.Capabilities.Contains(Capabilities.InPlaceParameters)
            ? m.Functions.Where(f => f.Parameters.Any(p => p.InPlaceWhereInMemory)).Select(f => f.Name) : [], StringComparer.Ordinal);
        // Each closed struct's layout, found once (InPlace).
        readonly Dictionary<string, (long Size, long Align)> _structLayouts = new(StringComparer.Ordinal);
        // Whether each closed struct has value hooks, found once (InPlace).
        readonly Dictionary<string, bool> _structHooks = new(StringComparer.Ordinal);

        /// <summary>
        /// Whether a parameter passed in place where in memory, of a closed type, is passed in place, by reference: by the platform's
        /// rule from the type's layout and whether a struct has value hooks (InPlaceParameters.InPlace), a struct's from its definition
        /// and its fields at its arguments.
        /// </summary>
        bool InPlace(HType closed) => InPlaceParameters.InPlace(closed, StructLayout, IsComInterface, HasValueHooks, pointerSize);

        /// <summary>
        /// Whether a struct has value hooks for the rule (InPlaceParameters.HasValueHooks): its definition names one, or a field of it
        /// at its type arguments, substituted but not closed, is a struct that has them, as the verifier finds it before the pass; a
        /// closed one memoized by name.
        /// </summary>
        bool HasValueHooks(StructType s)
        {
            var closed = s.TypeArguments.IsEmpty;
            if (closed && _structHooks.TryGetValue(s.Name, out var known)) return known;
            var (definition, arguments) = !closed || _structs.ContainsKey(s.Name) ? (s.Name, s.TypeArguments) : _origins[s.Name];
            var def = _structs[definition];
            var map = Generic.Map(def.TypeParameters, arguments);
            var hooked = InPlaceParameters.HasValueHooks(def, [.. def.Fields.Select(f => f with { Type = Generic.Substitute(f.Type, map) })], HasValueHooks);
            if (closed) _structHooks[s.Name] = hooked;
            return hooked;
        }

        /// <summary>
        /// A struct's layout from its definition's fields at its type arguments (a specialization's as it was requested), their types
        /// substituted but not closed, as the verifier lays it out before the pass: a delegate is one word whatever its parameters, so
        /// that a struct holding a delegate type of a parameter of itself passed in place where in memory is laid out without that
        /// delegate type resolved, which would ask for the struct's layout while it is laid out (TO-DO-PAS "Platform: A Delegate Type's
        /// const Parameter Passed in Place Where in Memory"). A struct named with type arguments, a field's, is laid out from them.
        /// </summary>
        (long Size, long Align) StructLayout(StructType s)
        {
            var closed = s.TypeArguments.IsEmpty;
            if (closed && _structLayouts.TryGetValue(s.Name, out var known)) return known;
            var (definition, arguments) = !closed || _structs.ContainsKey(s.Name) ? (s.Name, s.TypeArguments) : _origins[s.Name];
            var def = _structs[definition];
            var map = Generic.Map(def.TypeParameters, arguments);
            var layout = InPlaceParameters.FieldsLayout([.. def.Fields.Select(f => f with { Type = Generic.Substitute(f.Type, map) })], StructLayout, IsComInterface, def.Alignment, pointerSize);
            if (closed) _structLayouts[s.Name] = layout;
            return layout;
        }

        /// <summary>Whether an interface is COM's, a constructed one's by its definition.</summary>
        bool IsComInterface(string name) => (_interfaces.TryGetValue(name, out var i) || _origins.TryGetValue(name, out var origin) && _interfaces.TryGetValue(origin.Definition, out i))
            && i.ComId is not null;

        /// <summary>
        /// A delegate type with parameters passed in place where in memory, its parameters and result closed, resolved (TO-DO-PAS
        /// "Platform: A Delegate Type's const Parameter Passed in Place Where in Memory"; Documents/architecture/generics-v1-draft.md,
        /// section 12.10, item 10): each such parameter ByRef where its closed type is passed in place, else by value (InPlace, the rule a
        /// function's parameter is resolved by in Rewrite), and the flags cleared, so that a function and a delegate type of one closed
        /// signature agree, and no later stage meets the flag. Two delegate types that resolve alike are then one type, so that a
        /// template's instantiations at delegate type arguments that differ only by the flag are one, named by the resolved type.
        /// </summary>
        DelegateType Resolved(DelegateType d, ImmutableArray<HType> parameters, HType returned)
        {
            var byRef = new bool[parameters.Length];
            var any = false;
            for (var i = 0; i < byRef.Length; i++) any |= byRef[i] = d.IsByRef(i) || d.IsInPlace(i) && InPlace(parameters[i]);
            return d with { Parameters = parameters, Return = returned, ByRef = any ? Made(byRef) : Empty<bool>.Array, InPlaceWhereInMemory = Empty<bool>.Array };
        }

        /// <summary>
        /// An Invoke's arguments rewritten: each for a parameter its delegate's type, as the template writes it, passes in place where in
        /// memory made as a call's argument for a function's parameter passed so is (InPlaceArgument), by that parameter's closed type; the
        /// others as any expression (Exprs).
        /// </summary>
        ImmutableArray<Expr> Invoked(HType invoked, ImmutableArray<Expr> arguments)
        {
            if (invoked is not DelegateType { InPlaceWhereInMemory.IsDefaultOrEmpty: false } d) return Exprs(arguments);
            var rewritten = new Expr[arguments.Length];
            for (var i = 0; i < rewritten.Length; i++)
                rewritten[i] = i < d.Parameters.Length && d.IsInPlace(i) ? InPlaceArgument(arguments[i], Close(d.Parameters[i], _map)) : Expr(arguments[i]);
            return Made(rewritten);
        }

        /// <summary>
        /// A call's arguments rewritten, the first for the callee's parameter at first: each for a parameter passed in place where in
        /// memory that its closed type, by the call's closed type arguments, passes in place made a place (InPlaceArgument); the others
        /// as any expression (Exprs).
        /// </summary>
        ImmutableArray<Expr> Passed(string function, ImmutableArray<HType> closedTypeArguments, ImmutableArray<Expr> arguments, int first = 0)
        {
            if (_inPlaceFunctions.Count == 0 || !_inPlaceFunctions.Contains(function) || !_functions.TryGetValue(function, out var callee)) return Exprs(arguments);
            var map = Generic.Map(OwnerParameters(callee).AddRange(callee.TypeParameters), closedTypeArguments);
            var rewritten = new Expr[arguments.Length];
            for (var i = 0; i < rewritten.Length; i++)
            {
                var parameter = first + i < callee.Parameters.Length ? callee.Parameters[first + i] : null;
                rewritten[i] = parameter is { InPlaceWhereInMemory: true } ? InPlaceArgument(arguments[i], Close(parameter.Type, map)) : Expr(arguments[i]);
            }
            return Made(rewritten);
        }

        /// <summary>The arguments of a New or a NewThrough of a constructor, after its receiver (Passed), as the class created constructs the constructor's owner.</summary>
        ImmutableArray<Expr> PassedToConstructor(ClassType created, ImmutableArray<HType> closed, string constructor, ImmutableArray<Expr> arguments)
        {
            if (_inPlaceFunctions.Count == 0 || !_inPlaceFunctions.Contains(constructor) || !_functions.TryGetValue(constructor, out var f) || f.Owner is not { } owner)
                return Exprs(arguments);
            var ownerArguments = owner == created.Name ? closed : Upcast(created, owner) is { TypeArguments.IsEmpty: false } view ? Arguments(view.TypeArguments) : Empty<HType>.Array;
            return Passed(constructor, ownerArguments, arguments, 1);
        }

        /// <summary>
        /// A template's argument for a parameter passed in place where in memory, of a closed type: by value where the type is passed by
        /// value; else by reference, the place it is where it is a place of exactly that type (a variable, a field, an element, a
        /// pointer's target, a parameter, in place or by value), as Delphi passes the caller's own variable, otherwise a temporary of the
        /// type holding its value (a constant, a function's result, an expression, a value of another type).
        /// </summary>
        Expr InPlaceArgument(Expr argument, HType closed)
        {
            if (!InPlace(closed) || IsPlace(argument) && Close(TypeOf(argument), _map) == closed) return Expr(argument);
            var copy = Temporary(closed);
            _vars[copy] = closed;
            return new Sequence([new Assign(new LocalRef(copy), Expr(argument)) { Span = argument.Span }], new LocalRef(copy)) { Span = argument.Span };
        }

        /// <summary>A place of a template, as the verifier takes one (its IsPlace): what a parameter by reference takes as it is.</summary>
        bool IsPlace(Expr e) => e switch
        {
            LocalRef or ParamRef or GlobalRef or ArrayElement or Deref or ResultPlace => true,
            Call c => _functions.TryGetValue(c.Function, out var callee) && callee.ReturnsByRef,
            FieldRef f => !_structs.ContainsKey(f.Class) || IsPlace(f.Instance),
            Sequence s => IsPlace(s.Value),
            _ => false,
        };

        /// <summary>A class named without type arguments, which must then not be generic.</summary>
        string NotGeneric(string name, SourceSpan? span)
        {
            if (_classes.TryGetValue(name, out var c) && !c.TypeParameters.IsEmpty) Unsupported($"'{name}' without type arguments", span);
            return name;
        }

        ImmutableArray<HType> Arguments(ImmutableArray<HType> arguments)
        {
            // None as they are, without an array made for none (most calls have no type arguments).
            if (arguments.IsEmpty) return arguments;
            var closed = new HType[arguments.Length];
            for (var i = 0; i < closed.Length; i++) closed[i] = CloseArgument(arguments[i], _map);
            return Made(closed);
        }

        /// <summary>A type argument closed: an enum keeps its identity, which the specialization's boxes and type tests need.</summary>
        HType CloseArgument(HType a, IReadOnlyDictionary<string, HType> map) => Closed(Generic.SubstituteArgument(a, map), null);

        /// <summary>
        /// A template type as the specialization knows it: a type parameter's enum argument as the enum, a distinct type's as its
        /// underlying type, never boxed or tested as itself (generics' section 12.2), else substituted.
        /// </summary>
        HType Identity(HType t) => t is TypeParameterType p && _map.TryGetValue(p.Name, out var argument) ? Plain(argument) : Generic.Substitute(t, _map);

        /// <summary>A type argument with its distinct types, at its top and as arrays' elements, made their underlying types: what a value of it is.</summary>
        static HType Plain(HType argument) => Generic.Plain(argument);

        /// <summary>Whether a closed type argument is a distinct type or an array of one, at any depth: what no stage after the pass knows (section 12.2).</summary>
        static bool IsDistinct(HType argument)
        {
            while (argument is ArrayType array) argument = array.Element;
            return argument is DistinctType;
        }

        ImmutableArray<Expr> Exprs(ImmutableArray<Expr> es)
        {
            if (es.IsEmpty) return es;
            var rewritten = new Expr[es.Length];
            for (var i = 0; i < rewritten.Length; i++) rewritten[i] = Expr(es[i]);
            return Made(rewritten);
        }

        // The commonest expressions here, the others by ExprNode, kept out of line (TO-DO "Self-Hosting: Specialization and HNIR's
        // Forms Natively at Speed"): natively these skip the switch's type tests, each a walk of the class's bases, and the counted
        // locals of its cases, slots of the whole function, which each call that may throw stores (LNIR's "Temporaries shared").
        Expr Expr(Expr e) => e switch
        {
            LocalRef or ParamRef or LiveObjects => e,
            Const c => ConstOf(c),
            _ => ExprNode(e),
        };

        /// <summary>A constant of its type closed; kept where its type closes to itself, as most do, not copied (Rewrite's parameters).</summary>
        Expr ConstOf(Const c)
        {
            var type = Close(c.Type, _map);
            return ReferenceEquals(type, c.Type) ? c : c with { Type = type };
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        Expr ExprNode(Expr e)
        {
            switch (e)
            {
                case GlobalRef g:
                    return _globals.TryGetValue(g.Name, out var global) && !global.TypeParameters.IsEmpty
                        ? new GlobalRef(GlobalName(g.Name, Arguments(g.TypeArguments), g.Span)) { Span = g.Span } : g;
                case FieldRef f:
                {
                    var instanceType = TypeOf(f.Instance);
                    var owner = _structs.ContainsKey(f.Class) ? instanceType : Upcast(instanceType, f.Class);
                    var name = Close(owner ?? new ClassType(f.Class), _map) is ClassType { Name: var c } ? c
                        : Close(owner ?? new StructType(f.Class), _map) is StructType { Name: var s } ? s : f.Class;
                    var instance = Expr(f.Instance);
                    return ReferenceEquals(instance, f.Instance) && name == f.Class ? f : f with { Instance = instance, Class = name };
                }
                case Default d: return d with { Type = Close(d.Type, _map) };
                case ArrayElement ae: return ae with { Array = Expr(ae.Array), Index = Expr(ae.Index) };
                case ArrayLength al: return al with { Array = Expr(al.Array) };
                case ArrayIsUnique au: return au with { Array = Expr(au.Array) };
                case ResizeArray ra: return ra with { Array = Expr(ra.Array), Length = Expr(ra.Length) };
                case NewArray na:
                    // The core's image gives each array it makes its tables (everyTable), another image's tests unknown; not an
                    // array of structs, whose equality IList<T> may need and which another image hardly meets.
                    if (everyTable && Generic.Substitute(new ArrayType(na.Element), _map) is ArrayType { Element: not StructType } made)
                        _escapedArrays.TryAdd(made.Element.ToString(), made.Element);
                    return na with { Element = Plain(CloseArgument(na.Element, _map)), Length = Expr(na.Length) };
                case CopyOf co:
                    return new CopyOf(Expr(co.Object), co.TypeArguments.IsEmpty ? NotGeneric(co.Class, co.Span) : ClassName(co.Class, Arguments(co.TypeArguments), co.Span)) { Span = co.Span };
                case New n:
                {
                    var created = new ClassType(n.Class) { TypeArguments = n.TypeArguments };
                    if (n.TypeArguments.IsEmpty)
                        return n with { Class = NotGeneric(n.Class, n.Span), Constructor = ConstructorName(created, [], n.Constructor, n.Span), Arguments = PassedToConstructor(created, [], n.Constructor, n.Arguments) };
                    var arguments = Arguments(n.TypeArguments);
                    return new New(ClassName(n.Class, arguments, n.Span), ConstructorName(created, arguments, n.Constructor, n.Span),
                        PassedToConstructor(created, arguments, n.Constructor, n.Arguments)) { Span = n.Span, InstanceOnly = n.InstanceOnly };
                }
                case ClassHandle ch when ch.TypeArguments.IsEmpty:
                    NotGeneric(ch.Class, ch.Span);
                    return ch;
                case ClassHandle ch:
                    return new ClassHandle(ClassName(ch.Class, Arguments(ch.TypeArguments), ch.Span)) { Span = ch.Span };
                case ClassOf cof:
                    return cof with { Instance = Expr(cof.Instance) };
                case NewThrough nt:
                {
                    // Its constructor as the handle's class constructs the constructor's owner, as New's (ConstructorName); its
                    // InstanceOnly kept, as New's (TO-DO-PAS "Native Pascal: TObject.NewInstance, an Object Made Without Its Constructor, as Delphi").
                    var handled = TypeOf(nt.Handle) as ClassHandleType;
                    var handleArguments = handled is null ? Empty<HType>.Array : Arguments(handled.TypeArguments);
                    var constructor = handled is not null ? ConstructorName(handled.Instance, handleArguments, nt.Constructor, nt.Span) : nt.Constructor;
                    var through = Expr(nt.Handle);
                    var passed = handled is not null ? PassedToConstructor(handled.Instance, handleArguments, nt.Constructor, nt.Arguments) : Exprs(nt.Arguments);
                    return nt with { Handle = through, Constructor = constructor, Arguments = passed };
                }
                case BeginInstance bi:
                    // Its class the handle's, whose type arguments the handle's specialization substitutes (the object model draft, section 6.5).
                    return bi with { Handle = Expr(bi.Handle), Memory = bi.Memory is null ? null : Expr(bi.Memory) };
                case ClassHandleCall hc:
                    return hc with { Arguments = Exprs(hc.Arguments) };
                case Call call:
                {
                    var typeArguments = Arguments(call.TypeArguments);
                    return new Call(FunctionName(call.Function, typeArguments, call.Span), Passed(call.Function, typeArguments, call.Arguments)) { Span = call.Span };
                }
                case VirtualCall vc when ValueInterfaceCall(vc) is { } direct:
                    return direct;
                case VirtualCall vc:
                {
                    var typeArguments = Arguments(vc.TypeArguments);
                    return new VirtualCall(FunctionName(vc.Function, typeArguments, vc.Span), Passed(vc.Function, typeArguments, vc.Arguments)) { Span = vc.Span };
                }
                case MakeDelegate md:
                    return new MakeDelegate(FunctionName(md.Function, Arguments(md.TypeArguments), md.Span), md.Target is null ? null : Expr(md.Target), Close(md.Type, _map)) { Span = md.Span, Direct = md.Direct, NullTarget = md.NullTarget };
                case Invoke iv:
                    return iv with { Delegate = Expr(iv.Delegate), Arguments = Invoked(TypeOf(iv.Delegate), iv.Arguments) };
                case CombineDelegates cd:
                    return cd with { Left = Expr(cd.Left), Right = Expr(cd.Right) };
                case DelegatesEqual de:
                    return de with { Left = Expr(de.Left), Right = Expr(de.Right) };
                case DelegateCode dc:
                    return dc with { Delegate = Expr(dc.Delegate) };
                case DelegateTarget dt:
                    return dt with { Delegate = Expr(dt.Delegate) };
                case DelegateOf dof:
                    return dof with { Code = Expr(dof.Code), Target = Expr(dof.Target), Type = Close(dof.Type, _map) };
                case RemoveDelegate rd:
                    return rd with { Source = Expr(rd.Source), Value = Expr(rd.Value) };
                case ConstrainedCall cc:
                    return Constrained(cc);
                case NewOf no:
                    return Created(Generic.Substitute(no.Type, _map), no.Span);
                case Binary { Op: BinaryOp.Eq or BinaryOp.Ne } b when TypeOf(b.Left) is TypeParameterType || TypeOf(b.Right) is TypeParameterType:
                    return Compare(b);
                case Binary b:
                {
                    // Kept where its operands are, as a local's and a constant's are.
                    var (left, right) = (Expr(b.Left), Expr(b.Right));
                    return ReferenceEquals(left, b.Left) && ReferenceEquals(right, b.Right) ? b : b with { Left = left, Right = right };
                }
                case Unary u: return u with { Operand = Expr(u.Operand) };
                case HConvert cv when TypeOf(cv.Value) is TypeParameterType || cv.To is TypeParameterType:
                    return Conversion(Expr(cv.Value), Identity(TypeOf(cv.Value)), Identity(cv.To), cv.Span);
                case HConvert cv when (TypeOf(cv.Value), cv.To) is (ArrayType, InterfaceType) or (InterfaceType, ArrayType):
                    ArrayTable(TypeOf(cv.Value) as InterfaceType ?? (InterfaceType)cv.To, (TypeOf(cv.Value) as ArrayType ?? (ArrayType)cv.To).Element, cv.Span);
                    Escaping(TypeOf(cv.Value), cv.To);
                    return new HConvert(Expr(cv.Value), Close(cv.To, _map)) { Span = cv.Span };
                case HConvert cv:
                    Escaping(TypeOf(cv.Value), cv.To);
                    return new HConvert(Expr(cv.Value), Close(cv.To, _map)) { Span = cv.Span };
                case IsInstance ii: return ii with { Value = Expr(ii.Value), Class = NotGeneric(ii.Class, ii.Span) };
                // A condition of type facts (generics' section 12.4), SizeOf and FieldOffset among them in a module of any language: only
                // the branch it takes, specialized.
                case Conditional cd when Folded(cd.Condition) is { } chosen: return Expr(chosen ? cd.Then : cd.Else);
                case Conditional cd: return cd with { Condition = Expr(cd.Condition), Then = Expr(cd.Then), Else = Expr(cd.Else) };
                case Sequence sq:
                    return sq with { Statements = InSequence(sq.Statements), Value = Expr(sq.Value) };
                case ThrowExpression te: return te with { Exception = Expr(te.Exception), Type = Close(te.Type, _map) };
                case MakeNullable mn: return mn with { Value = Expr(mn.Value) };
                case HasValue hv: return hv with { Nullable = Expr(hv.Nullable) };
                case ValueOf vo: return vo with { Nullable = Expr(vo.Nullable) };
                case StringLength sl: return sl with { String = Expr(sl.String) };
                case StringChar sc: return sc with { String = Expr(sc.String), Index = Expr(sc.Index) };
                case StringOf so: return so with { Source = Expr(so.Source), Start = Expr(so.Start), Length = Expr(so.Length) };
                case UniqueString us: return us with { Place = Expr(us.Place), Length = us.Length is null ? null : Expr(us.Length) };
                case Retain rt: return rt with { Value = Expr(rt.Value) };
                // A move out of a place (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"): of the
                // place's type, which closes with the place.
                case Take tk: return tk with { Place = Expr(tk.Place) };
                // The result's place (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9.2), of the closed result type: an
                // instance whose result type closes to a struct with value hooks has its result given, any other a local the lowering of
                // given results makes (GivenResults), so that one template serves both.
                case ResultPlace: return e;
                case TypeNameOf tn: return tn with { Instance = Expr(tn.Instance) };
                case NativeCompiler.Hnir.TypeName tn:
                {
                    // A distinct type's name, or an array's of one (Unit.TCount[]), its runtime name, which no later stage knows (generics' section 12.2).
                    var named = CloseArgument(tn.Type, _map);
                    return IsDistinct(named) ? new Const(RuntimeNames.Of(named, RuntimeNameOf), HType.String) { Span = tn.Span } : tn with { Type = named };
                }
                case Box bx: return bx with { Value = Expr(bx.Value) };
                case Unbox ub: return ub with { Object = Expr(ub.Object), Type = Close(ub.Type, _map) };
                case TypeTest tt: return Tested(tt);
                case IdentityHash ih: return ih with { Instance = Expr(ih.Instance) };
                case BitCast bc: return bc with { Value = Expr(bc.Value) };
                case SquareRoot sr: return sr with { Value = Expr(sr.Value) };
                case FusedMultiplyAdd fma: return fma with { X = Expr(fma.X), Y = Expr(fma.Y), Z = Expr(fma.Z) };
                case MultiplyHigh mh: return mh with { Left = Expr(mh.Left), Right = Expr(mh.Right) };
                case LeadingZeroCount lz: return lz with { Value = Expr(lz.Value) };
                case SystemValue: return e;
                case RegionCall rc: return rc with { Arguments = Exprs(rc.Arguments) };
                case ElementTypeCall et: return et with { Arguments = Exprs(et.Arguments) };
                case AddressOf ao: return ao with { Place = Expr(ao.Place) };
                case MakeVector mv: return mv with { Type = (VectorType)Close(mv.Type, _map), Elements = [.. mv.Elements.Select(Expr)] };
                case VectorElement ve: return ve with { Vector = Expr(ve.Vector), Index = Expr(ve.Index) };
                case Deref d: return d with { Pointer = Expr(d.Pointer) };
                case StackAlloc sa: return sa with { Element = Close(sa.Element, _map), Count = Expr(sa.Count) };
                case SizeOf so: return so with { Type = Close(so.Type, _map) };
                case FieldOffset fo: return fo with { Type = Close(fo.Type, _map) };
                case ContainsReferences cr: return cr with { Type = Close(cr.Type, _map) };
                case IsValueType iv: return iv with { Type = Close(iv.Type, _map) };
                case Atomic at:
                    return at with { Place = at.Place is null ? null : Expr(at.Place), Value = at.Value is null ? null : Expr(at.Value), Comparand = at.Comparand is null ? null : Expr(at.Comparand) };
                // A generic function's instantiation's address or code (generics' section 12.8): its specialization's.
                case FunctionAddress fa:
                    return fa.TypeArguments.IsEmpty ? e : new FunctionAddress(FunctionName(fa.Function, Arguments(fa.TypeArguments), fa.Span)) { Span = fa.Span };
                case FunctionCode fc:
                    return fc.TypeArguments.IsEmpty ? e : new FunctionCode(FunctionName(fc.Function, Arguments(fc.TypeArguments), fc.Span)) { Span = fc.Span };
                case TypeFact tf: return Fact(tf);
                default:
                    Error("NCP2001", $"the specialization pass does not know {e.GetType().Name}", e.Span);
                    return e;
            }
        }

        // ----- The generics' neutral forms (Documents/architecture/generics-v1-draft.md, section 12) -----

        /// <summary>A struct's value hooks after the pass: the functions it names, null for one it names not or whose body came out empty.</summary>
        sealed record Hooks(string? Initializer, string? Assigner, string? Finalizer)
        {
            public static readonly Hooks None = new(null, null, null);
            public bool Any => Initializer is not null || Assigner is not null || Finalizer is not null;
        }

        // Each closed struct's hooks (HooksOf), the structs whose hooks are being made, the functions made ahead of their turn to see
        // whether their bodies are empty, which the roots and MakeFunction take, and every function made so far by its name.
        readonly Dictionary<string, Hooks> _hooks = new(StringComparer.Ordinal);
        readonly HashSet<string> _hooking = new(StringComparer.Ordinal);
        readonly Dictionary<string, Function> _made = new(StringComparer.Ordinal);
        readonly Dictionary<string, Function> _byName = new(StringComparer.Ordinal);

        /// <summary>
        /// The hooks of a closed struct, by its name (section 12.3): its ValueInitializer, Assigner and Finalizer made with it, each
        /// dropped where its body does nothing (Hook), so that a TPair&lt;T&gt;[i32] names none and its values cost no call. A struct whose
        /// hooks reach its own while they are made has them as they are named.
        /// </summary>
        Hooks HooksOf(string closed)
        {
            if (_hooks.TryGetValue(closed, out var known)) return known;
            var (definition, arguments) = _structs.ContainsKey(closed) ? (closed, Empty<HType>.Array)
                : _origins.TryGetValue(closed, out var origin) ? origin : (closed, Empty<HType>.Array);
            if (!_structs.TryGetValue(definition, out var s)) return Hooks.None;
            if (!_hooking.Add(closed))
                return new(Named(s.ValueInitializer, arguments, s.Span), Named(s.Assigner, arguments, s.Span), Named(s.Finalizer, arguments, s.Span));
            var where = _where;
            try
            {
                var hooks = new Hooks(Hook(s.ValueInitializer, arguments, s.Span), Hook(s.Assigner, arguments, s.Span, s.Fields), Hook(s.Finalizer, arguments, s.Span));
                _hooks[closed] = hooks;
                return hooks;
            }
            finally
            {
                _where = where;
                _hooking.Remove(closed);
            }
        }

        string? Named(string? hook, ImmutableArray<HType> arguments, SourceSpan? span) => hook is null ? null : FunctionName(hook, arguments, span);

        /// <summary>
        /// A hook's specialization, made now if it is not made yet; null where its body does nothing: is empty, or for an assigner
        /// (copied, the struct's fields) copies each field and nothing more, as the struct's own assignment does. Its function is made
        /// either way.
        /// </summary>
        string? Hook(string? hook, ImmutableArray<HType> arguments, SourceSpan? span, ImmutableArray<Field> copied = default)
        {
            if (hook is null) return null;
            var name = FunctionName(hook, arguments, span);
            if (!_byName.TryGetValue(name, out var made) && !_made.TryGetValue(name, out made))
            {
                if (!_functions.TryGetValue(hook, out var template)) return name;
                _where = name;
                made = arguments.IsEmpty ? Rewrite(template, None) : Specialized(template, arguments, name);
                _made[name] = made;
            }
            return IsEmptyBody(made.Body) || !copied.IsDefault && CopiesOnly(made, copied) ? null : name;
        }

        /// <summary>
        /// Whether an assigner's body does nothing an assignment of the struct does not: only empty blocks, returns without a value, and
        /// each field copied once from the source's field of its name to the target's, as ValueHook(Assign) makes a field of a type
        /// without an assigner. The struct's own assignment then stands for it, as for a TPair&lt;T&gt;[i32].
        /// </summary>
        static bool CopiesOnly(Function assigner, ImmutableArray<Field> fields)
        {
            if (assigner.Parameters.Length != 2) return false;
            var (target, source) = (assigner.Parameters[0].Name, assigner.Parameters[1].Name);
            var copied = new HashSet<string>(StringComparer.Ordinal);
            if (!Copies(assigner.Body, target, source, copied) || copied.Count != fields.Length) return false;
            foreach (var f in fields) if (!copied.Contains(f.Name)) return false;
            return true;
        }

        static bool Copies(Stmt s, string target, string source, HashSet<string> copied)
        {
            switch (s)
            {
                case Block b:
                    foreach (var inner in b.Statements) if (!Copies(inner, target, source, copied)) return false;
                    return true;
                case Return { Value: null }: return true;
                case Assign { Target: FieldRef { Instance: ParamRef to } into, Value: FieldRef { Instance: ParamRef from } read }:
                    return to.Name == target && from.Name == source && into.Field == read.Field && into.Class == read.Class && copied.Add(into.Field);
                default: return false;
            }
        }

        /// <summary>Whether a statement does nothing: a block of such statements.</summary>
        static bool IsEmpty(Stmt s) => s is Block b && b.Statements.All(IsEmpty);

        /// <summary>Whether a function's body does nothing: only empty blocks and returns without a value.</summary>
        static bool IsEmptyBody(Stmt s) => s is Return { Value: null } || s is Block b && b.Statements.All(IsEmptyBody);

        static Block Nothing(SourceSpan? span) => new(Empty<Stmt>.Array) { Span = span };

        /// <summary>
        /// A value hook on its place's closed type (section 12.3): a call of the struct's hook where it names one; else nothing for
        /// Initialize, the place made its type's zero for Finalize where the type holds what the lifetime lowering releases, and an
        /// assignment for Assign.
        /// </summary>
        Stmt Hooked(ValueHook hook)
        {
            var type = Close(TypeOf(hook.Place), _map);
            var span = hook.Span;
            var hooks = type is StructType s ? HooksOf(s.Name) : Hooks.None;
            var place = Expr(hook.Place);
            switch (hook.Kind)
            {
                case ValueHookKind.Initialize:
                    return hooks.Initializer is { } initializer ? Called(initializer, [place], span) : Nothing(span);
                case ValueHookKind.Finalize:
                    if (hooks.Finalizer is { } finalizer) return Called(finalizer, [place], span);
                    return Releases(type, 0) ? new Assign(place, new Default(type) { Span = span }) { Span = span } : Nothing(span);
                default:
                    var source = hook.Source is { } given ? Expr(given) : new Default(type) { Span = span };
                    return hooks.Assigner is { } assigner ? Called(assigner, [place, source], span) : new Assign(place, source) { Span = span };
            }
        }

        static Stmt Called(string function, ImmutableArray<Expr> arguments, SourceSpan? span) => new ExprStmt(new Call(function, arguments) { Span = span }) { Span = span };

        /// <summary>
        /// A sequence's statements rewritten. A sequence holds no block (the verifier's NCP0019), so a block there is one the pass
        /// made: a value hook its struct names no function for (Hooked's Nothing, an empty block) or the body of a cleanup whose finally
        /// came out as nothing (Tried). Its statements stand in its place, those that are nothing dropped, as they are from the body and
        /// the finally of a cleanup kept (TO-DO "Generics: A Value Hook a Struct Names No Function For, Dropped From a Sequence").
        /// </summary>
        ImmutableArray<Stmt> InSequence(ImmutableArray<Stmt> statements)
        {
            var kept = new List<Stmt>(statements.Length);
            foreach (var statement in statements)
            {
                var rewritten = Stmt(statement);
                if (rewritten is Block b) { kept.AddRange(WithoutNothing(b.Statements)); continue; }
                if (rewritten is Try { Catches.IsEmpty: true, Finally: { } cleanup } t)
                    rewritten = t with { Body = t.Body with { Statements = WithoutNothing(t.Body.Statements) }, Finally = cleanup with { Statements = WithoutNothing(cleanup.Statements) } };
                kept.Add(rewritten);
            }
            return [.. kept];
        }

        static ImmutableArray<Stmt> WithoutNothing(ImmutableArray<Stmt> statements) =>
            statements.Any(s => s is Block { Statements.IsEmpty: true }) ? [.. statements.Where(s => s is not Block { Statements.IsEmpty: true })] : statements;

        /// <summary>
        /// Whether a closed type holds what the lifetime lowering releases (LNIR's IsCounted): a string, an array, object, a
        /// delegate, a counted class's or a counted or COM interface's reference, or a struct or nullable holding one.
        /// </summary>
        bool Releases(HType type, int depth)
        {
            if (depth > MaxDepth * 4) return false;
            switch (type)
            {
                case StringType or ArrayType or ObjectType or DelegateType: return true;
                case ClassType c: return DefinitionOf(c.Name) is var (definition, _) && _classes.TryGetValue(definition, out var cd) && cd.Counted;
                case InterfaceType i: return DefinitionOf(i.Name) is var (named, _) && _interfaces.TryGetValue(named, out var id) && (id.Counted || id.ComId is not null);
                case NullableType n: return Releases(n.Value, depth + 1);
                case StructType s:
                    foreach (var f in StructFields(s)) if (Releases(f.Type, depth + 1)) return true;
                    return false;
                default: return false;
            }
        }

        /// <summary>
        /// Whether a value of a closed type needs anything when it ends (TypeFact's Managed, section 12.4): it holds what the lifetime
        /// lowering releases, or it is a struct naming a hook, or a struct, nullable or fixed buffer holding either.
        /// </summary>
        bool Managed(HType type, int depth)
        {
            if (depth > MaxDepth * 4) return false;
            switch (type)
            {
                case StructType s:
                    if (HooksOf(s.Name).Any) return true;
                    foreach (var f in StructFields(s)) if (Managed(f.Type, depth + 1)) return true;
                    return false;
                case NullableType n: return Managed(n.Value, depth + 1);
                case FixedBufferType b: return Managed(b.Element, depth + 1);
                default: return Releases(type, depth);
            }
        }

        /// <summary>A closed type's definition and arguments: a specialization's, or the definition itself with none.</summary>
        (string Definition, ImmutableArray<HType> Arguments) DefinitionOf(string closed) =>
            _origins.TryGetValue(closed, out var origin) ? origin : (closed, Empty<HType>.Array);

        /// <summary>A type fact (section 12.4), the constant of its closed type.</summary>
        Expr Fact(TypeFact tf)
        {
            var type = CloseArgument(tf.Type, _map);
            var span = tf.Span;
            switch (tf.Kind)
            {
                case TypeFactKind.Initializes: return Truth(Plain(type) is StructType initialized && HooksOf(initialized.Name).Initializer is not null, span);
                case TypeFactKind.Assigns: return Truth(Plain(type) is StructType assigned && HooksOf(assigned.Name).Assigner is not null, span);
                case TypeFactKind.Finalizes: return Truth(Plain(type) is StructType finalized && HooksOf(finalized.Name).Finalizer is not null, span);
                case TypeFactKind.Managed: return Truth(Managed(Plain(type), 0), span);
                case TypeFactKind.Form: return new Const(TypeForms.Of(type), HType.I32) { Span = span };
                case TypeFactKind.Kind: return new Const(Match(type) is { } kind ? kind.Entry.Kind : -1, HType.I32) { Span = span };
                default:
                    // Its information: the address of its entry's global, an instantiation of a generic entry's, else null (section 12.5).
                    if (Match(type) is not ({ Global: { } global }, var arguments)) return new Default(new PointerType(HType.Void)) { Span = span };
                    return new HConvert(new AddressOf(new GlobalRef(Reached(global, arguments, span)) { Span = span }) { Span = span }, new PointerType(HType.Void)) { Span = span };
            }
        }

        static Const Truth(bool value, SourceSpan? span) => new(value, HType.Bool) { Span = span };

        /// <summary>
        /// A global of type information that a fact reaches, by its name for the arguments: a generic one's instantiation, whose
        /// initializer MakeGlobal lists among the data initializers; another's initializer listed there the first time, where the
        /// module does not list it.
        /// </summary>
        string Reached(string global, ImmutableArray<HType> arguments, SourceSpan? span)
        {
            if (!arguments.IsEmpty) return GlobalName(global, arguments, span);
            if (_globals.TryGetValue(global, out var g) && g.Initializer is { } initializer && !_dataListed.Contains(initializer) && _dataReached.Add(initializer))
            {
                _outDataReached.Add(initializer);
                _reachedInformation.Add((initializer, global));
            }
            return global;
        }

        // The type information's entries by their keys (TypeInfoEntry.Key), made when first asked for.
        Dictionary<string, TypeInfoEntry>? _entries;

        /// <summary>
        /// The entry that describes a closed type, and the arguments that bind its type parameters (section 12.5): the type's own;
        /// else the generic entry of its definition, bound to its arguments; else the catch-all, bound to the type; null for none.
        /// </summary>
        (TypeInfoEntry Entry, ImmutableArray<HType> Arguments)? Match(HType closed)
        {
            if (m.TypeInfos.IsEmpty) return null;
            if (_entries is null)
            {
                _entries = new(StringComparer.Ordinal);
                foreach (var e in m.TypeInfos) _entries.TryAdd(e.Key, e);
            }
            if (_entries.TryGetValue(TypeInfoEntry.ExactKey(closed), out var exact) && exact.TypeParameters.IsEmpty) return (exact, Empty<HType>.Array);
            if (Constructed(closed) is ({ } key, var arguments) && _entries.TryGetValue(key, out var generic)) return (generic, arguments);
            if (_entries.TryGetValue(TypeInfoEntry.CatchAll, out var all)) return (all, [closed]);
            return null;
        }

        /// <summary>
        /// The key of the generic entry that would describe a closed type, and its arguments: a generic distinct type's, an array's (the
        /// arrays' entry, `T[]`, bound to its element, which keeps a distinct type's identity; section 12.5), or a specialization's definition's.
        /// </summary>
        (string? Key, ImmutableArray<HType> Arguments) Constructed(HType closed)
        {
            if (TypeInfoEntry.GenericKey(closed) is { } key) return (key, TypeInfoEntry.ArgumentsOf(closed));
            var kind = closed switch { ClassType => "class ", StructType => "struct ", InterfaceType => "interface ", _ => null };
            var name = closed switch { ClassType c => c.Name, StructType s => s.Name, InterfaceType i => i.Name, _ => "" };
            if (kind is null || !_origins.TryGetValue(name, out var origin)) return (null, Empty<HType>.Array);
            return (kind + origin.Definition + "`" + origin.Arguments.Length, origin.Arguments);
        }

        /// <summary>
        /// Types' described names, which a runtime name pattern's {N:d} takes (section 12.5): each its entry's Name, a generic one's
        /// pattern filled with the bound arguments', else its runtime name.
        /// </summary>
        List<string> DescribedNames(ImmutableArray<HType> arguments)
        {
            var names = new List<string>(arguments.Length);
            foreach (var a in arguments) names.Add(DescribedName(a));
            return names;
        }

        string DescribedName(HType closed)
        {
            if (Match(closed) is not ({ Name: { } described } entry, var arguments)) return RuntimeNames.Of(closed, RuntimeNameOf);
            if (entry.TypeParameters.IsEmpty || !RuntimeNames.IsPattern(described)) return described;
            // The catch-all's {0:d} is the type's runtime name: it has no description of its own.
            return RuntimeNames.Instance(described, arguments.Select(a => RuntimeNames.Of(a, RuntimeNameOf)), entry.Key == TypeInfoEntry.CatchAll ? null : DescribedNames(arguments));
        }

        /// <summary>
        /// A condition made of type facts and constants by Not, LogicalAnd, LogicalOr, comparisons and conversions to an integer type, a
        /// fact at least among them (section 12.4), a SizeOf and a FieldOffset facts too: its value for the closed types, so that only
        /// the branch it takes is specialized; null for any other, and for one whose value the pass does not know (Evaluated's s_none:
        /// a SizeOf or a FieldOffset of a layout only the backend knows, a conversion that would wrap).
        /// </summary>
        bool? Folded(Expr condition) => Facts(condition) > 0 && Evaluated(Expr(condition)) is bool value ? (bool?)value : null;

        /// <summary>
        /// The type facts in a condition made only of facts and constants by Not, LogicalAnd, LogicalOr, comparisons and conversions to an
        /// integer type (Native Pascal's SizeOf(T), an Int64, is HNIR's i32 SizeOf converted), a SizeOf's and a FieldOffset's int constant
        /// of the closed type among the facts; -1 for any other, found at its first operand that is neither.
        /// </summary>
        static int Facts(Expr e)
        {
            switch (e)
            {
                case TypeFact or SizeOf or FieldOffset: return 1;
                case Const: return 0;
                case HConvert { To: PrimitiveType { IsInteger: true } } cv: return Facts(cv.Value);
                case Unary { Op: UnaryOp.Not } u: return Facts(u.Operand);
                case Binary { Op: BinaryOp.LogicalAnd or BinaryOp.LogicalOr or BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge } b:
                    var left = Facts(b.Left);
                    if (left < 0) return -1;
                    var right = Facts(b.Right);
                    return right < 0 ? -1 : left + right;
                default: return -1;
            }
        }

        /// <summary>
        /// The bytes a value of a closed type takes, a SizeOf's (section 12.4), as the backend lays the type out: its LLVM type's size on
        /// Windows x64, which InPlaceParameters.Layout gives; null for a type whose layout only the backend knows (Laid).
        /// </summary>
        long? Size(HType closed) => Laid(closed, 0) ? (long?)InPlaceParameters.Layout(closed, StructLayout, IsComInterface, pointerSize).Size : null;

        /// <summary>
        /// A field's byte offset in a closed struct, or in an object of a closed class, a FieldOffset's (section 12.4), as the backend lays
        /// it out: a struct's fields each at its alignment in order (InPlaceParameters.FieldsOffset); an object's descriptor word, a counted
        /// class's count after it, then the fields of its bases, the farthest's first, and its own (the backend's ClassInfo), the field
        /// the class's own of the name or else its nearest base's. Null where the pass does not know the layout: a field or one before it
        /// of a type Laid does not know, a struct or a class the module does not define, and a field after a base that lists a COM
        /// interface, whose hidden field for it only the backend lays out.
        /// </summary>
        long? Offset(HType closed, string field)
        {
            var laid = new List<HType>();
            if (closed is StructType s)
            {
                if (FieldsOf(s) is not { } fields) return null;
                foreach (var f in fields)
                {
                    laid.Add(f.Type);
                    if (f.Name == field) return Placed(laid);
                }
                return null;
            }
            if (closed is not ClassType c) return null;
            // The class and its bases, the farthest first, each by its definition and its map of type arguments; a base the module does
            // not define ends it.
            ClassType? level = null;
            if (_classes.ContainsKey(c.Name)) level = new ClassType(c.Name);
            else if (_origins.TryGetValue(c.Name, out var origin)) level = new ClassType(origin.Definition) { TypeArguments = origin.Arguments };
            var chain = new List<(ClassDef Def, Dictionary<string, HType> Map)>();
            for (var steps = 0; level is not null; level = BaseOf(level))
            {
                if (!_classes.TryGetValue(level.Name, out var def) || steps++ > _classes.Count) return null;
                chain.Insert(0, (def, Generic.Map(def.TypeParameters, level.TypeArguments)));
            }
            // The class whose field it is: the nearest to the class that has one of the name, its last of the name.
            var owner = chain.Count - 1;
            while (owner >= 0 && LastNamed(chain[owner].Def.Fields, field) < 0) owner--;
            if (owner < 0) return null;
            laid.Add(new PointerType(HType.Void));
            if (chain[chain.Count - 1].Def.Counted) laid.Add(HType.Primitive(PrimitiveKind.NInt));
            for (var k = 0; k < owner; k++)
            {
                var (def, map) = chain[k];
                foreach (var listed in def.Interfaces)
                    if (IsComInterface(listed)) return null;
                foreach (var constructed in def.ConstructedInterfaces)
                    if (IsComInterface(constructed.Name)) return null;
                foreach (var f in def.Fields) laid.Add(Generic.Substitute(f.Type, map));
            }
            var own = chain[owner].Def.Fields;
            var at = LastNamed(own, field);
            for (var i = 0; i <= at; i++) laid.Add(Generic.Substitute(own[i].Type, chain[owner].Map));
            return Placed(laid);
        }

        /// <summary>The index of the last of fields of a name; -1 for none.</summary>
        static int LastNamed(ImmutableArray<Field> fields, string name)
        {
            for (var i = fields.Length - 1; i >= 0; i--)
                if (fields[i].Name == name) return i;
            return -1;
        }

        /// <summary>Where the last of fields of these types begins, laid out in order (InPlaceParameters.FieldsOffset); null where Laid does not know one.</summary>
        long? Placed(List<HType> fields)
        {
            foreach (var type in fields)
                if (!Laid(type, 0)) return null;
            return InPlaceParameters.FieldsOffset(fields, fields.Count - 1, StructLayout, IsComInterface, pointerSize);
        }

        /// <summary>
        /// Whether the pass knows a type's layout as the backend lays it out (InPlaceParameters.Layout): a primitive, an enum, a class's,
        /// an object's, a string's, an array's, a delegate's and an interface's reference, a pointer, a class handle, a vector of 64, 128
        /// or 256 bits of numbers, and a fixed buffer, a nullable, a distinct type or a struct of the module of such types; not void,
        /// a type parameter, or a struct the module does not define, which the backend lays out otherwise or not at all.
        /// </summary>
        bool Laid(HType type, int depth)
        {
            if (depth > 64) return false;
            switch (type)
            {
                case PrimitiveType or EnumType or ClassType or ObjectType or StringType or ArrayType or DelegateType or InterfaceType or PointerType or ClassHandleType:
                    return true;
                case VectorType v: return v.Count is not null && v.Bits is 64 or 128 or 256;
                case FixedBufferType f: return Laid(f.Element, depth + 1);
                case NullableType n: return Laid(n.Value, depth + 1);
                case DistinctType d: return Laid(d.Underlying, depth + 1);
                case StructType s:
                {
                    if (FieldsOf(s) is not { } fields) return false;
                    foreach (var f in fields)
                        if (!Laid(f.Type, depth + 1)) return false;
                    return true;
                }
                default: return false;
            }
        }

        /// <summary>
        /// A struct's fields at its type arguments, substituted but not closed, as StructLayout lays them out: a specialization's as it
        /// was requested, a struct named with type arguments (a field's) by them; null for a struct the module does not define.
        /// </summary>
        ImmutableArray<Field>? FieldsOf(StructType s)
        {
            var definition = s.Name;
            var arguments = s.TypeArguments;
            if (arguments.IsEmpty && !_structs.ContainsKey(definition))
            {
                if (!_origins.TryGetValue(definition, out var origin)) return null;
                definition = origin.Definition;
                arguments = origin.Arguments;
            }
            if (!_structs.TryGetValue(definition, out var def)) return null;
            var map = Generic.Map(def.TypeParameters, arguments);
            ImmutableArray<Field> fields = [.. def.Fields.Select(f => f with { Type = Generic.Substitute(f.Type, map) })];
            return fields;
        }

        // A type information's address, for a comparison with null: one that is not.
        static readonly object s_address = new();
        // What is no constant to the pass, never taken for null: two such operands are not equal.
        static readonly object s_none = new();

        /// <summary>
        /// A rewritten condition's value: a bool, a number as a long, null, or s_address; s_none where it is no constant. A SizeOf and a
        /// FieldOffset are their numbers, of the layout the backend gives the closed type (Size, Offset).
        /// </summary>
        object? Evaluated(Expr e)
        {
            switch (e)
            {
                case SizeOf so: return Size(so.Type) is { } size ? (object)size : s_none;
                case FieldOffset fo: return Offset(fo.Type, fo.Field) is { } offset ? (object)offset : s_none;
                case Const { Value: bool truth }: return truth;
                case Const { Value: int number }: return (long)number;
                case Const { Value: long wide }: return wide;
                case Const { Value: null }: return null;
                case Default { Type: PointerType }: return null;
                case HConvert { Value: AddressOf { Place: GlobalRef } }: return s_address;
                // A number converted to an integer type that holds it is the same number; one the conversion would wrap is no constant here.
                case HConvert { To: PrimitiveType { IsInteger: true } to } cv: return Evaluated(cv.Value) is long converted && Holds(to.Kind, converted) ? (object)converted : s_none;
                case Unary { Op: UnaryOp.Not } u: return Evaluated(u.Operand) is bool operand ? (object)!operand : s_none;
                case Binary binary:
                {
                    var left = Evaluated(binary.Left);
                    var right = Evaluated(binary.Right);
                    switch (binary.Op)
                    {
                        case BinaryOp.LogicalAnd: return left is bool l1 && right is bool r1 ? (object)(l1 && r1) : s_none;
                        case BinaryOp.LogicalOr: return left is bool l2 && right is bool r2 ? (object)(l2 || r2) : s_none;
                        case BinaryOp.Eq or BinaryOp.Ne:
                        {
                            bool equal;
                            if (left is long a && right is long c) equal = a == c;
                            else if (left is bool x && right is bool y) equal = x == y;
                            else if ((left is null || ReferenceEquals(left, s_address)) && (right is null || ReferenceEquals(right, s_address))) equal = ReferenceEquals(left, right);
                            else return s_none;
                            return (binary.Op == BinaryOp.Eq) == equal;
                        }
                        default:
                            if (left is not long p || right is not long q) return s_none;
                            return binary.Op switch { BinaryOp.Lt => p < q, BinaryOp.Le => p <= q, BinaryOp.Gt => p > q, _ => p >= q };
                    }
                }
                default: return s_none;
            }
        }

        /// <summary>Whether an integer type holds a number, so that a conversion to it keeps the number.</summary>
        static bool Holds(PrimitiveKind kind, long number) => kind switch
        {
            PrimitiveKind.I8 => number >= sbyte.MinValue && number <= sbyte.MaxValue,
            PrimitiveKind.U8 => number >= 0 && number <= byte.MaxValue,
            PrimitiveKind.I16 => number >= short.MinValue && number <= short.MaxValue,
            PrimitiveKind.U16 or PrimitiveKind.Char => number >= 0 && number <= ushort.MaxValue,
            PrimitiveKind.I32 => number >= int.MinValue && number <= int.MaxValue,
            PrimitiveKind.U32 => number >= 0 && number <= uint.MaxValue,
            PrimitiveKind.U64 or PrimitiveKind.NUInt => number >= 0,
            _ => true,
        };

        // ----- The operations whose meaning depends on a type argument (the draft's section 3) -----

        /// <summary>
        /// A struct that carries its own object (StructDef.ObjectField; a rectangular array, TO-DO "Native C#: Rectangular Arrays as
        /// Values of Type Parameters"), closed, with its definition and type arguments; null for another type.
        /// </summary>
        (StructDef Def, ImmutableArray<HType> Arguments, StructType Closed)? ObjectStruct(HType type, SourceSpan? span)
        {
            if (type is not StructType || Closed(type, span) is not StructType closed) return null;
            return (_structs.ContainsKey(closed.Name) ? (closed.Name, []) : _origins.GetValueOrDefault(closed.Name)) is ({ } definition, var arguments)
                && _structs.TryGetValue(definition, out var def) && def.ObjectField is not null ? (def, arguments, closed) : null;
        }

        /// <summary>The object of a value of such a struct: its ObjectField, read from its place, or from a copy of a value that is none.</summary>
        Expr ObjectOf(Expr value, (StructDef Def, ImmutableArray<HType> Arguments, StructType Closed) carrier, SourceSpan? span)
        {
            if (value is LocalRef or ParamRef or FieldRef or ArrayElement or GlobalRef) return new FieldRef(value, carrier.Closed.Name, carrier.Def.ObjectField!) { Span = span };
            var copy = Temporary(carrier.Closed);
            return new Sequence([new Assign(new LocalRef(copy), value) { Span = span }],
                new FieldRef(new LocalRef(copy), carrier.Closed.Name, carrier.Def.ObjectField!) { Span = span }) { Span = span };
        }

        /// <summary>A value of a type parameter converted: a box or an unbox for a value type, a reference conversion otherwise.</summary>
        Expr Conversion(Expr value, HType from, HType to, SourceSpan? span)
        {
            // To an interface (TO-DO "Native C#: Type Tests of an Unconstrained Type Parameter Against Interfaces"): noted for the
            // tables of the objects cast at run time. A T?, an enum, and a value, string, array or delegate whose type does not
            // implement it go through object, a box for a value (null for a T? without one), whose cast then fails where it
            // runs (InvalidCastException) as the CLR's, or passes null; an enum's box is found by its descriptor.
            if (to is InterfaceType toInterface)
            {
                Tested(to);
                if (from is NullableType or EnumType || from is PrimitiveType or StructType or StringType or ArrayType or DelegateType && !Implements(from, toInterface, span))
                    return new HConvert(Conversion(value, from, HType.Object, span), Closed(to, span)) { Span = span };
                if (from is ArrayType arrayFrom)
                {
                    ArrayTable(toInterface, arrayFrom.Element, span);
                    Escaping(from, to);
                }
            }
            // An enum boxes as itself; otherwise it is its underlying type, and unboxing takes either's box.
            if (from is EnumType boxedEnum && to is ObjectType) return new Box(value) { Span = span, Enum = boxedEnum };
            if (from is EnumType fromEnum) from = fromEnum.Underlying;
            if (to is EnumType toEnum) to = toEnum.Underlying;
            if (from == to) return value;
            // A struct that carries its own object (a rectangular array) is that object as object or an interface, not a box, and is
            // made of an object or an interface reference by its ObjectCast, which refuses another object as a cast does.
            if (to is ObjectType or InterfaceType && ObjectStruct(from, span) is { } carrier)
            {
                var carried = ObjectOf(value, carrier, span);
                if (to is ObjectType) return carried;
                Tested(to);
                return new HConvert(carried, Closed(to, span)) { Span = span };
            }
            if (from is ObjectType or InterfaceType && ObjectStruct(to, span) is { Def.ObjectCast: { } objectCast } castTo)
                return new Call(FunctionName(objectCast, castTo.Arguments, span), [from is ObjectType ? value : new HConvert(value, HType.Object) { Span = span }]) { Span = span };
            if (from.IsReference && to.IsReference) return new HConvert(value, Closed(to, span)) { Span = span };
            if (to is ObjectType)
                switch (from)
                {
                    case PrimitiveType: return new Box(value) { Span = span };
                    case StructType: return new Box(value) { Span = span };
                    case NullableType { Value: PrimitiveType or StructType or EnumType } boxedNullable:
                    {
                        // null without a value, else a box of the value, as the CLR boxes a T? (of a struct or an enum too; TO-DO
                        // "M6: Binder: the Platform's Stages").
                        var held = Temporary(Closed(from, span));
                        _vars[held] = from;
                        Expr boxed = boxedNullable.Value is EnumType nullableEnum
                            ? new Box(new ValueOf(new LocalRef(held), false)) { Enum = nullableEnum } : new Box(new ValueOf(new LocalRef(held), false));
                        return new Sequence([new Assign(new LocalRef(held), value) { Span = span }],
                            new Conditional(new HasValue(new LocalRef(held)), boxed, new Const(null, HType.Null))) { Span = span };
                    }
                }
            // A value converted to an interface it implements: a box of it with its table (TO-DO "Native C#: Gaps in Everyday C#", item 10).
            if (from is PrimitiveType or StructType && to is InterfaceType)
            {
                Tested(to);
                return new HConvert(value, Closed(to, span)) { Span = span };
            }
            if (from is ObjectType)
                switch (to)
                {
                    case PrimitiveType or StructType: return new Unbox(value, to) { Span = span };
                    case NullableType { Value: PrimitiveType or StructType } unboxedNullable:
                    {
                        var held = Temporary(HType.Object);
                        _vars[held] = HType.Object;
                        var inner = Closed(unboxedNullable.Value, span);
                        return new Sequence([new Assign(new LocalRef(held), value) { Span = span }],
                            new Conditional(new Binary(BinaryOp.Eq, new LocalRef(held), new Const(null, HType.Null)), new Default(Closed(to, span)),
                                new MakeNullable(new Unbox(new LocalRef(held), inner)))) { Span = span };
                    }
                }
            Error("NCP2004", $"a conversion from {from} to {to} on a type argument is not supported yet", span);
            return value;
        }

        /// <summary>
        /// == and != with a value of a type parameter: with null, a reference comparison, HasValue for a nullable, and
        /// a constant for a value type, which is never null; two values (under class) compare as references, as C#
        /// compares them, so two equal strings are not the same object.
        /// </summary>
        Expr Compare(Binary b)
        {
            var left = Generic.Substitute(TypeOf(b.Left), _map);
            var right = Generic.Substitute(TypeOf(b.Right), _map);
            if (left is NullType || right is NullType)
            {
                var (operand, type) = left is NullType ? (b.Right, right) : (b.Left, left);
                var value = Expr(operand);
                if (type.IsReference) return b with { Left = value, Right = new Const(null, HType.Null) };
                // A struct that carries its own object (a rectangular array, under `class`) is null where its object is.
                if (ObjectStruct(type, b.Span) is { } carrier) return b with { Left = ObjectOf(value, carrier, b.Span), Right = new Const(null, HType.Null) };
                if (type is NullableType)
                    return b.Op == BinaryOp.Ne ? new HasValue(value) { Span = b.Span } : new Unary(UnaryOp.Not, new HasValue(value)) { Span = b.Span };
                var never = new Const(b.Op == BinaryOp.Ne, HType.Bool) { Span = b.Span };
                return value is LocalRef or ParamRef or Const ? never : new Sequence([new ExprStmt(value)], never) { Span = b.Span };
            }
            // As objects; a struct that carries its own object (a rectangular array) as that object, not a box.
            Expr AsObject(Expr operand, HType type) =>
                ObjectStruct(type, b.Span) is { } carrier ? ObjectOf(Expr(operand), carrier, b.Span) : new HConvert(Expr(operand), HType.Object);
            return b with { Left = AsObject(b.Left, left), Right = AsObject(b.Right, right) };
        }

        /// <summary>A type test with a type parameter on either side: of a value, known from its type; of a reference, as it is.</summary>
        /// <summary>
        /// Arrays converted to an interface, or tested and cast back from one: the specialized entry for their element
        /// type (a generic interface's type argument; for a non-generic one, IEnumerable, only its functions' TO-DO "M6: Binder: Non-Generic Interfaces"),
        /// whose functions are the generic entry's specializations.
        /// </summary>
        // Each instantiated class's virtual functions in its template's order (InTableOrder).
        readonly List<List<string>> _tableOrders = [];

        /// <summary>
        /// The functions written, each instantiated class's virtual functions among them in its template's order, whatever order
        /// they were asked for in: a class's VMT takes them in the module's order (the backend's DeclareClasses), which another
        /// image that shares the class's descriptor, made from another module, must agree with (TO-DO "Modules: The Core as a DLL").
        /// </summary>
        List<Function> InTableOrder()
        {
            var functions = new List<Function>(_outFunctions);
            var at = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < _outFunctions.Count; i++) at.TryAdd(_outFunctions[i].Name, i);
            foreach (var virtuals in _tableOrders)
            {
                var written = virtuals.Where(at.ContainsKey).Distinct().ToList();
                var positions = written.Select(n => at[n]).Order().ToList();
                for (int i = 0; i < positions.Count; i++) functions[positions[i]] = _outFunctions[at[written[i]]];
            }
            return functions;
        }

        /// <summary>
        /// The array table an interface tested at run time needs for an escaped array's element type (ArrayTable takes it): for a
        /// non-generic interface or the element's own construction, the element's; for a construction of a generic one arrays
        /// implement whose type argument is a reference type the element's converts to (TO-DO "Native C#: Variance in Type
        /// Tests"), the argument's arrays' where the element's arrays are those as they are (a string[] object[]'s for
        /// IList&lt;object&gt;), else the element's own construction's, which the backend adapts (a Cat[]'s IList&lt;Cat&gt; for
        /// IList&lt;IAnimal&gt;); null for none. Specialize's pairing takes the first two itself, by the arrays' keys. The texts are
        /// the interface's one type argument's and the element's, as the pairing has them (ElementConversion).
        /// </summary>
        (InterfaceType Interface, HType Element)? ArrayTableFor(InterfaceType i, string argumentText, HType element, string elementText)
        {
            if (i.TypeArguments.IsEmpty || i.TypeArguments.Length == 1 && argumentText == elementText) return (i, element);
            if (i.TypeArguments.Length != 1 || !ArraysImplement(i.Name)) return null;
            return ElementConversion(element, elementText, i.TypeArguments[0], argumentText, 0) switch
            {
                ReferenceConversion.Keeps => (i, element),
                ReferenceConversion.Changes => (new InterfaceType(i.Name) { TypeArguments = [element] }, element),
                _ => null,
            };
        }

        HashSet<string>? _arrayInterfaceNames;

        /// <summary>Whether arrays implement the interface for each element type (an array interface of no element), found once.</summary>
        bool ArraysImplement(string name) =>
            (_arrayInterfaceNames ??= new(m.ArrayInterfaces.Where(a => a.Element is null).Select(a => a.Interface), StringComparer.Ordinal)).Contains(name);

        enum ReferenceConversion { None, Keeps, Changes }

        readonly Dictionary<(string From, string To), ReferenceConversion> _elementConversions = new(TextPairComparer.Instance);

        /// <summary>
        /// The tables the conversions ElementConversion found need, noted while the tested interfaces are enumerated: an element type
        /// of arrays that become interface references (null for none), and the interface its values convert to.
        /// </summary>
        readonly List<(HType? Escaped, InterfaceType Tested)> _conversionNeeds = [];

        /// <summary>
        /// How a reference of one type converts to another's as an array's element, in the template's terms (TO-DO "Native C#:
        /// Variance in Type Tests"): Keeps where arrays of the one are arrays of the other as they are (covariance: a class's to
        /// a base's or object's, a string's, an array's or a delegate's to object's, arrays of such to arrays); Changes where
        /// only with a change of representation (to an interface the type implements, by variance too; an interface's to
        /// object's); None for value types and types that do not convert.
        /// </summary>
        ReferenceConversion ElementConversion(HType from, HType to, int depth) => ElementConversion(from, from.ToString(), to, to.ToString(), depth);

        /// <summary>ElementConversion of types whose texts the caller has: the pairing's, which wrote them out at every pair.</summary>
        ReferenceConversion ElementConversion(HType from, string fromText, HType to, string toText, int depth)
        {
            if (fromText == toText) return ReferenceConversion.Keeps;
            if (depth > 3 || IsValue(from) || IsValue(to) || from is TypeParameterType || to is TypeParameterType) return ReferenceConversion.None;
            var key = (fromText, toText);
            if (_elementConversions.TryGetValue(key, out var known)) return known;
            var conversion = (from, to) switch
            {
                (ClassType or StringType or ArrayType or DelegateType, ObjectType) => ReferenceConversion.Keeps,
                (InterfaceType, ObjectType) => ReferenceConversion.Changes,
                (ClassType c, ClassType b) => Upcast(c, b.Name) is { } upcast && upcast.TypeArguments.Select(a => a.ToString()).SequenceEqual(b.TypeArguments.Select(a => a.ToString()))
                    ? ReferenceConversion.Keeps : ReferenceConversion.None,
                (ArrayType a, ArrayType b) => ElementConversion(a.Element, b.Element, depth + 1),
                (ArrayType a, InterfaceType b) => m.ArrayInterfaces.Any(x => x.Element is null && x.Interface == b.Name)
                    && (b.TypeArguments.IsEmpty || b.TypeArguments.Length == 1 && ElementConversion(a.Element, b.TypeArguments[0], depth + 1) != ReferenceConversion.None)
                    ? ReferenceConversion.Changes : ReferenceConversion.None,
                (ClassType or StringType or InterfaceType, InterfaceType b) => ListedInterfaces(from).Any(l => InterfaceConverts(l, b, depth))
                    ? ReferenceConversion.Changes : ReferenceConversion.None,
                _ => ReferenceConversion.None,
            };
            // A string's or an array's value converted to an interface reference needs its type's table for the interface.
            if (conversion == ReferenceConversion.Changes && to is InterfaceType needed && from is StringType or ArrayType)
                _conversionNeeds.Add(((from as ArrayType)?.Element, needed));
            return _elementConversions[key] = conversion;
        }

        /// <summary>The interfaces a class (its bases' too), a string or an interface lists, in the template's terms, and their bases.</summary>
        IEnumerable<InterfaceType> ListedInterfaces(HType type)
        {
            var listed = new List<InterfaceType>();
            if (type is InterfaceType self) listed.Add(self);
            else if (type is StringType) listed.AddRange(m.ValueInterfaces.Where(v => v.Type is StringType).Select(v => v.Interface));
            else
                for (var (c, steps) = (type as ClassType, 0); c is not null && _classes.TryGetValue(c.Name, out var d) && steps++ <= _classes.Count; c = BaseOf(c))
                {
                    var map = Generic.Map(d.TypeParameters, c.TypeArguments);
                    listed.AddRange(d.Interfaces.Select(n => new InterfaceType(n)));
                    listed.AddRange(d.ConstructedInterfaces.Select(i => (InterfaceType)Generic.Substitute(i, map)));
                }
            return listed.Concat(listed.SelectMany(i => _interfaces.ContainsKey(i.Name) ? Generic.Bases(i, _interfaces) : new List<InterfaceType>())).ToList();
        }

        /// <summary>Whether a construction converts to another of its definition: each type argument the same, or converting by the parameter's variance.</summary>
        bool InterfaceConverts(InterfaceType from, InterfaceType to, int depth) =>
            from.Name == to.Name && from.TypeArguments.Length == to.TypeArguments.Length && _interfaces.TryGetValue(to.Name, out var definition)
            && definition.TypeParameters.Length == to.TypeArguments.Length
            && Enumerable.Range(0, to.TypeArguments.Length).All(k => from.TypeArguments[k].ToString() == to.TypeArguments[k].ToString()
                || definition.TypeParameters[k].Variance == TypeParameterVariance.Out && ElementConversion(from.TypeArguments[k], to.TypeArguments[k], depth + 1) != ReferenceConversion.None
                || definition.TypeParameters[k].Variance == TypeParameterVariance.In && ElementConversion(to.TypeArguments[k], from.TypeArguments[k], depth + 1) != ReferenceConversion.None);

        void ArrayTable(InterfaceType i, HType element, SourceSpan? span)
        {
            if (i.TypeArguments.Length > 1 || m.ArrayInterfaces.FirstOrDefault(a => a.Element is null && a.Interface == i.Name) is not { } generic) return;
            var source = i.TypeArguments is [var argument] ? argument : element;
            ImmutableArray<HType> arguments = [CloseArgument(source, _map)];
            ImmutableArray<HType> interfaceArguments = i.TypeArguments.IsEmpty ? [] : arguments;
            var name = InterfaceName(i.Name, interfaceArguments, span);
            if (!_arrayTables.Add(name + "|" + arguments[0])) return;
            // The element keeps its enum, as the array's type does (ArrayType.Value; TO-DO "Native C#: Arrays of Enums Through Non-Generic Interfaces").
            _outArrayInterfaces.Add(new ArrayInterface(name, [.. generic.Implementations.Select(x =>
                new Implementation(FunctionName(x.InterfaceMethod, interfaceArguments, span), FunctionName(x.Function, arguments, span)))]) { Element = arguments[0] });
            // Arrays' table for the interface holds their tables for its bases.
            foreach (var b in Generic.Bases(i, _interfaces)) ArrayTable(b, source, span);
        }

        /// <summary>
        /// A value interface of an interface that objects are tested or cast against, or values converted to (TO-DO "Native
        /// C#: Gaps in Everyday C#", item 10): its specialized entry, whose table the type's boxes get, and its bases'.
        /// </summary>
        void ValueTable(ValueInterface v)
        {
            var arguments = v.Interface.TypeArguments;
            var name = InterfaceName(v.Interface.Name, arguments, null);
            _outValueInterfaces.Add(new ValueInterface(v.Type, new InterfaceType(name),
                [.. v.Implementations.Where(x => !IsStaticMember(x)).Select(x => new Implementation(FunctionName(x.InterfaceMethod, arguments, null), x.Function))]));
            foreach (var b in Generic.Bases(v.Interface, _interfaces))
                if (ValueInterfacesOf(v.Type).FirstOrDefault(o => o.Interface.Name == b.Name && o.Interface.TypeArguments.SequenceEqual(b.TypeArguments)) is { } based
                    && _valueTables.Add(b + "|" + v.Type))
                    ValueTable(based);
        }

        /// <summary>
        /// Notes a conversion for arrays' and values' tables: an array to an object or an interface reference escapes its
        /// static type, a reference to an interface it may not implement statically is tested at run time (__nc_as), and a
        /// value converted to an interface is boxed with its table for it.
        /// </summary>
        void Escaping(HType from, HType to)
        {
            if (from is ArrayType && to is ObjectType or ClassType or InterfaceType && Generic.Substitute(from, _map) is ArrayType escaped) Escape(escaped.Element);
            if (to is InterfaceType && from is ObjectType or ClassType or InterfaceType or PrimitiveType or StructType or StringType) Tested(to);
            if (to is ArrayType && from is ObjectType or InterfaceType) TestedElements(to);
        }

        /// <summary>
        /// Notes the interfaces of an array type tested or cast against at run time, at any depth (IAnimal[], IEquatable&lt;string&gt;[][]),
        /// which the backend's test asks of the elements' types (TO-DO "Native C#: Variance in Type Tests").
        /// </summary>
        void TestedElements(HType type)
        {
            for (var t = Generic.Substitute(type, _map); t is ArrayType { Element: var inner }; t = inner)
                if (inner is InterfaceType) Tested(inner);
        }

        /// <summary>
        /// Notes the element type of arrays that escape, and of the arrays they hold (a Cat[][]'s Cat[] and Cat), which a test of
        /// arrays of arrays of interfaces reads as objects (TO-DO "Native C#: Variance in Type Tests").
        /// </summary>
        void Escape(HType element)
        {
            for (HType? e = element; e is not null; e = (e as ArrayType)?.Element) _escapedArrays.TryAdd(e.ToString(), e);
        }

        /// <summary>Notes an interface an object is tested or cast against at run time, as ArrayTable takes it: its definition and type arguments.</summary>
        void Tested(HType type)
        {
            if (Generic.Substitute(type, _map) is InterfaceType substituted) _testedInterfaces.TryAdd(substituted.ToString(), substituted);
        }

        Expr Tested(TypeTest tt)
        {
            var valueType = Identity(TypeOf(tt.Value));
            var tested = Identity(tt.Type);
            if (tested is InterfaceType) Tested(tt.Type);
            TestedElements(tt.Type);
            var value = Expr(tt.Value);
            // A value of a struct that carries its own object (a rectangular array) is tested as that object; an object or an
            // interface reference tested against such a struct, by its ObjectTest.
            if (ObjectStruct(valueType, tt.Span) is { } carrier)
            {
                value = ObjectOf(value, carrier, tt.Span);
                valueType = HType.Object;
            }
            if (valueType is ObjectType or InterfaceType && ObjectStruct(tested, tt.Span) is { Def.ObjectTest: { } objectTest } testedCarrier)
                return new Call(FunctionName(objectTest, testedCarrier.Arguments, tt.Span),
                    [valueType is ObjectType ? value : new HConvert(value, HType.Object) { Span = tt.Span }]) { Span = tt.Span };
            // An interface reference tested against an array type: whether its table is the arrays'.
            if (tested is ArrayType && TypeOf(tt.Value) is InterfaceType tableOf)
            {
                ArrayTable(tableOf, ((ArrayType)tested).Element, tt.Span);
                return new TypeTest(value, Closed(tested, tt.Span)) { Span = tt.Span, AsItIs = tt.AsItIs };
            }
            if (IsValue(valueType))
            {
                // A T? is of an interface its value's type implements, where it has a value (its box is the value's).
                if (valueType is NullableType n)
                    return n.Value == tested || tested is InterfaceType nullableTested && Implements(n.Value, nullableTested, tt.Span)
                        ? new HasValue(value) { Span = tt.Span } : new Const(false, HType.Bool) { Span = tt.Span };
                // A struct is of an interface it implements, whose test a box of it then passes (TO-DO "M9: Core Library II"); a
                // primitive type, decimal or an enum of one the module's value interfaces list for it (TO-DO "Native C#: Type Tests
                // of an Unconstrained Type Parameter Against Interfaces").
                var implements = tested is InterfaceType testedInterface && Implements(valueType, testedInterface, tt.Span);
                var known = new Const(valueType == tested || implements, HType.Bool) { Span = tt.Span };
                return value is LocalRef or ParamRef or Const ? known : new Sequence([new ExprStmt(value)], known) { Span = tt.Span };
            }
            // Every reference is an object: a test against object (a type parameter made object) is whether it is not null.
            if (tested is ObjectType) return new Binary(BinaryOp.Ne, value, new Const(null, HType.Null)) { Span = tt.Span };
            // A string implements the interfaces the module's value interfaces list for strings, a delegate none natively, and an
            // array those the module's array interfaces list of its element type, when it is not null (`a is IEquatable<T>` of one;
            // TO-DO "M6: The Binder Natively").
            if (valueType is StringType or DelegateType or ArrayType && tested is InterfaceType interfaceTested)
            {
                if (valueType is ArrayType testedArray && Implements(testedArray, interfaceTested, tt.Span))
                {
                    // Its table for the interface, which a conversion of it after the test looks up.
                    ArrayTable(interfaceTested, testedArray.Element, tt.Span);
                    return new Binary(BinaryOp.Ne, value, new Const(null, HType.Null)) { Span = tt.Span };
                }
                if (valueType is StringType && Implements(valueType, interfaceTested, tt.Span)) return new Binary(BinaryOp.Ne, value, new Const(null, HType.Null)) { Span = tt.Span };
                // An array of references may implement one arrays implement by covariance and variance, its runtime type another than
                // its static one (TO-DO "Native C#: Variance in Type Tests"): tested as an object is, its element type's arrays noted
                // as escaping.
                if (valueType is ArrayType { Element: var element } && !IsValue(element) && m.ArrayInterfaces.Any(a => a.Element is null && a.Interface == interfaceTested.Name))
                {
                    Escape(element);
                    return new TypeTest(new HConvert(value, HType.Object) { Span = tt.Span }, Closed(tested, tt.Span)) { Span = tt.Span };
                }
                return value is LocalRef or ParamRef or Const ? new Const(false, HType.Bool) { Span = tt.Span }
                    : new Sequence([new ExprStmt(value)], new Const(false, HType.Bool) { Span = tt.Span }) { Span = tt.Span };
            }
            // A box is of a T? where it is of T, as C#'s `is int?` is `is int` (TO-DO "M6: Binder: the Platform's Stages").
            if (tested is NullableType testedNullable) tested = testedNullable.Value;
            if (tested is not (ClassType or StringType or PrimitiveType or EnumType or StructType or InterfaceType or ArrayType or DelegateType))
            {
                Error("NCP2004", $"a type test against {tested} is not supported yet", tt.Span);
                return new Const(false, HType.Bool);
            }
            return new TypeTest(value, Closed(tested, tt.Span)) { Span = tt.Span, AsItIs = tt.AsItIs };
        }

        /// <summary>
        /// A constrained call with a reference type argument: the call on the receiver converted to the method's owner,
        /// an interface or a class its constraint reaches, through the interface table or the VMT when the method is
        /// virtual. With a primitive type, or C#'s decimal, its implementation of an interface's method that the module's
        /// value interfaces list (ValueCall); with a struct, the struct's implementation of the method on its place
        /// (StructCall); with a primitive type or string, the module's value method for it (the language's value semantics
        /// for object's methods). Other value type arguments are not done yet (NCP2004); methods of generic owners are NCP2003.
        /// </summary>
        Expr Constrained(ConstrainedCall cc)
        {
            if (Identity(cc.Constrained) is EnumType enumArgument) return EnumCall(cc, enumArgument);
            var argument = Generic.Substitute(cc.Constrained, _map);
            if (!_functions.TryGetValue(cc.Function, out var method) || method.Owner is not { } owner)
            {
                Error("NCP2001", $"'{cc.Function}' is not a method", cc.Span);
                return new Const(null, HType.Null);
            }
            // A generic interface's method: the interface as the call constructs it, its first type arguments.
            var ownerLength = OwnerParameters(method).Length;
            if (ownerLength > 0 && !_interfaces.ContainsKey(owner))
            {
                Unsupported("a constrained call of a method of a generic class", cc.Span);
                return new Const(null, HType.Null);
            }
            var typeArguments = Arguments(cc.TypeArguments);
            if (cc.Static) return StaticCall(cc, argument, method, owner, typeArguments, ownerLength);
            // A struct that carries its own object (a rectangular array): the call on that object, as on a reference type argument.
            Expr? carried = null;
            if (ObjectStruct(argument, cc.Span) is { } carrier)
            {
                carried = ObjectOf(Expr(cc.Arguments[0]), carrier, cc.Span);
                argument = HType.Object;
            }
            var ownerArguments = typeArguments[..ownerLength];
            if (argument is PrimitiveType or StructType or StringType && ValueCall(cc, Closed(argument, cc.Span), owner, ownerArguments) is { } valued) return valued;
            if (argument is StructType structType) return StructCall(cc, structType, ownerArguments, typeArguments[ownerLength..]);
            if (argument is PrimitiveType or StringType && m.ValueMethods.FirstOrDefault(v => v.Type == argument && v.Method == cc.Function) is { } value)
                return new Call(value.Function, [.. cc.Arguments.Select(Expr)]) { Span = cc.Span };
            if (argument is NullableType nullable) return NullableCall(cc, nullable);
            if (!argument.IsReference)
            {
                Error("NCP2004", $"a constrained call on the value type {argument} is not supported yet", cc.Span);
                return new Const(null, HType.Null);
            }
            HType ownerType = _interfaces.ContainsKey(owner) ? new InterfaceType(InterfaceName(owner, ownerArguments, cc.Span)) : new ClassType(owner);
            var receiver = carried ?? Expr(cc.Arguments[0]);
            if (carried is not null && ownerType is InterfaceType) Tested(ownerType);
            var closedArgument = Closed(argument, cc.Span);
            // An array (TO-DO "Native C#: An Array as the Type Argument of a Type Parameter Constrained to IReadOnlyList<T>"): converted to
            // the interface by arrays' table for it, as a T of one converted to its constraint is (Conversion).
            if (closedArgument is ArrayType array && ownerType is InterfaceType)
            {
                ArrayTable(new InterfaceType(owner) { TypeArguments = ownerArguments }, array.Element, cc.Span);
                Escaping(array, ownerType);
            }
            var converted = closedArgument == ownerType ? receiver : new HConvert(receiver, ownerType) { Span = cc.Span };
            ImmutableArray<Expr> arguments = [converted, .. Passed(cc.Function, typeArguments, cc.Arguments.RemoveAt(0), 1)];
            var name = FunctionName(cc.Function, typeArguments, cc.Span);
            return method.Kind == FunctionKind.Virtual ? new VirtualCall(name, arguments) { Span = cc.Span } : new Call(name, arguments) { Span = cc.Span };
        }

        /// <summary>
        /// An interface's method called on a value converted to the interface, `((IEquatable&lt;T&gt;)a).Equals(b)` where T's
        /// argument is a primitive type or a struct that implements the method (TO-DO "Native C#: EqualityComparer's Default on a
        /// Value at Speed"): the call a constrained call makes, the value's own implementation, without the box the conversion
        /// makes and the dispatch through its table. A struct's is called on a copy, which stands for the box: what the call
        /// changes in it, nothing sees. Null for another call, which stays as written.
        /// </summary>
        Expr? ValueInterfaceCall(VirtualCall vc)
        {
            if (vc.Arguments.IsEmpty || vc.Arguments[0] is not HConvert { To: InterfaceType converted } conversion) return null;
            var type = Generic.Substitute(TypeOf(conversion.Value), _map);
            if (type is not (PrimitiveType or StructType) || ObjectStruct(type, vc.Span) is not null) return null;
            if (!_functions.TryGetValue(vc.Function, out var method) || method.Owner is not { } owner || owner != converted.Name) return null;
            var ownerArguments = Arguments(vc.TypeArguments)[..OwnerParameters(method).Length];
            var closed = Closed(type, vc.Span);
            if (!Arguments(converted.TypeArguments).SequenceEqual(ownerArguments) || !ConstrainedReaches(closed, vc.Function, owner, ownerArguments)) return null;
            if (closed is PrimitiveType)
                return Constrained(new ConstrainedCall(closed, vc.Function, [conversion.Value, .. vc.Arguments.Skip(1)]) { Span = vc.Span, TypeArguments = vc.TypeArguments });
            var copy = Temporary(closed);
            _vars[copy] = closed;
            var call = Constrained(new ConstrainedCall(closed, vc.Function, [new LocalRef(copy), .. vc.Arguments.Skip(1)]) { Span = vc.Span, TypeArguments = vc.TypeArguments });
            return new Sequence([new Assign(new LocalRef(copy), Expr(conversion.Value)) { Span = vc.Span }], call) { Span = vc.Span };
        }

        /// <summary>
        /// Whether a constrained call of an interface's method, as these arguments construct the interface, finds the value
        /// type's implementation: by the module's value interfaces (ValueCall) or among a struct's own (StructCall).
        /// </summary>
        bool ConstrainedReaches(HType type, string function, string owner, ImmutableArray<HType> ownerArguments)
        {
            if (m.ValueInterfaces.Any(v => v.Type == type && v.Interface.Name == owner && v.Interface.TypeArguments.SequenceEqual(ownerArguments)
                    && v.Implementations.Any(i => i.InterfaceMethod == function)))
                return true;
            if (type is not StructType s) return false;
            var (definition, arguments) = _structs.ContainsKey(s.Name) ? (s.Name, []) : _origins[s.Name];
            var def = _structs[definition];
            var map = Generic.Map(def.TypeParameters, arguments);
            return def.Implementations.Any(i => i.InterfaceMethod == function && i.InterfaceTypeArguments.Select(a => CloseArgument(a, map)).SequenceEqual(ownerArguments));
        }

        /// <summary>
        /// A constrained call of an interface's static abstract or virtual member (C# 11's `T.Zero`, `a + b` of a T; TO-DO
        /// "Native C#: Generic Math"), with the member's own arguments: the type argument's implementation of it, a primitive's
        /// or decimal's by the module's value interfaces (ValueCall), a struct's or a class's by its implementations
        /// (TypeImplementation); otherwise the interface's own body of a static virtual member that the type does not implement.
        /// </summary>
        Expr StaticCall(ConstrainedCall cc, HType argument, Function method, string owner, ImmutableArray<HType> typeArguments, int ownerLength)
        {
            var closed = Closed(argument, cc.Span);
            var ownerArguments = typeArguments[..ownerLength];
            if (closed is PrimitiveType or StructType or StringType && ValueCall(cc, closed, owner, ownerArguments, typeArguments[ownerLength..]) is { } valued) return valued;
            if (TypeImplementation(closed, cc.Function, ownerArguments) is { } implementation)
            {
                var name = FunctionName(implementation.Function, [.. implementation.Arguments, .. typeArguments[ownerLength..]], cc.Span);
                return new Call(name, [.. cc.Arguments.Select(Expr)]) { Span = cc.Span };
            }
            if (!method.IsAbstract) return new Call(FunctionName(cc.Function, typeArguments, cc.Span), [.. cc.Arguments.Select(Expr)]) { Span = cc.Span };
            Error("NCP2004", $"{closed} does not implement the static member '{cc.Function}'", cc.Span);
            return new Const(null, HType.Null);
        }

        /// <summary>
        /// A struct's or a class's implementation of an interface's static member, of the interface as these arguments
        /// construct it: the implementing function, with the type arguments of its owner as the type sees it (a class's
        /// may be a base's); null if the type has none.
        /// </summary>
        (string Function, ImmutableArray<HType> Arguments)? TypeImplementation(HType type, string member, ImmutableArray<HType> ownerArguments)
        {
            string definition;
            ImmutableArray<HType> arguments;
            ImmutableArray<TypeParameterDef> parameters;
            ImmutableArray<Implementation> implementations;
            if (type is StructType s && (_structs.ContainsKey(s.Name) ? (s.Name, []) : _origins.GetValueOrDefault(s.Name)) is ({ } sd, var sa) && _structs.TryGetValue(sd, out var sdef))
                (definition, arguments, parameters, implementations) = (sd, sa, sdef.TypeParameters, sdef.Implementations);
            else if (type is ClassType c && (_classes.ContainsKey(c.Name) ? (c.Name, []) : _origins.GetValueOrDefault(c.Name)) is ({ } cd, var ca) && _classes.TryGetValue(cd, out var cdef))
                (definition, arguments, parameters, implementations) = (cd, ca, cdef.TypeParameters, cdef.Implementations);
            else return null;
            var map = Generic.Map(parameters, arguments);
            foreach (var i in implementations)
            {
                if (i.InterfaceMethod != member || i.InterfaceTypeArguments.Length != ownerArguments.Length) continue;
                var same = true;
                for (int k = 0; k < ownerArguments.Length && same; k++) same = CloseArgument(i.InterfaceTypeArguments[k], map) == ownerArguments[k];
                if (!same) continue;
                if (!_functions.TryGetValue(i.Function, out var f) || f.Owner is not { } fo || fo == definition) return (i.Function, arguments);
                return (i.Function, Upcast(SelfType(definition), fo) is { } view ? [.. view.TypeArguments.Select(a => CloseArgument(a, map))] : []);
            }
            return null;
        }

        /// <summary>
        /// A constrained call of an interface's method on a primitive type, or on C#'s decimal, that implements the
        /// interface by the module's value interfaces: a call of the implementing function on the value, or of a static
        /// member's with the member's own type arguments (StaticCall); null if none implements the interface so constructed for the type.
        /// </summary>
        Expr? ValueCall(ConstrainedCall cc, HType type, string owner, ImmutableArray<HType> ownerArguments, ImmutableArray<HType> methodArguments = default)
        {
            if (ValueInterfacesOf(type).FirstOrDefault(v => v.Interface.Name == owner && v.Interface.TypeArguments.SequenceEqual(ownerArguments)) is not { } implemented
                || implemented.Implementations.FirstOrDefault(i => i.InterfaceMethod == cc.Function) is not { } implementation)
                return null;
            var function = methodArguments.IsDefaultOrEmpty ? implementation.Function : FunctionName(implementation.Function, methodArguments, cc.Span);
            return new Call(function, [.. cc.Arguments.Select(Expr)]) { Span = cc.Span };
        }

        /// <summary>Whether a struct implements an interface: one it lists, closed with its type arguments, or a base of one.</summary>
        bool StructImplements(StructType type, InterfaceType tested, SourceSpan? span)
        {
            var closed = (StructType)Closed(type, span);
            var (definition, arguments) = _structs.ContainsKey(closed.Name) ? (closed.Name, []) : _origins[closed.Name];
            var def = _structs[definition];
            var map = Generic.Map(def.TypeParameters, arguments);
            var listed = def.Interfaces.Select(n => new InterfaceType(n)).Concat(def.ConstructedInterfaces.Select(i => (InterfaceType)Generic.Substitute(i, map)));
            return listed.Any(i => SameInterface(i, tested, span) || Generic.Bases(i, _interfaces).Any(b => SameInterface(b, tested, span)));
        }

        /// <summary>
        /// Whether a value of a type argument implements an interface as its type does (TO-DO "Native C#: Type Tests of an
        /// Unconstrained Type Parameter Against Interfaces"): a struct one it lists or a base of one; a primitive type, C#'s
        /// decimal, an enum or a string one the module's value interfaces list for it; an array one the module's array
        /// interfaces list of its element type.
        /// </summary>
        bool Implements(HType type, InterfaceType tested, SourceSpan? span) => type switch
        {
            StructType s when StructImplements(s, tested, span) => true,
            PrimitiveType or StructType or EnumType or StringType => ValueInterfacesOf(type).Any(v => SameInterface(v.Interface, tested, span)),
            ArrayType a => m.ArrayInterfaces.Any(x => x.Interface == tested.Name && (tested.TypeArguments is [var argument] ? argument == a.Element : tested.TypeArguments.IsEmpty)),
            _ => false,
        };

        /// <summary>
        /// Whether two constructions of interfaces are one, their type arguments compared closed: a generic struct's argument is
        /// its definition with arguments on one side and its specialization's name on the other (`IEquatable&lt;Key&lt;T&gt;[string]&gt;`;
        /// TO-DO "M6: The Binder Natively").
        /// </summary>
        bool SameInterface(InterfaceType a, InterfaceType b, SourceSpan? span) =>
            a == b || a.Name == b.Name && a.TypeArguments.Length == b.TypeArguments.Length
                && a.TypeArguments.Select(t => Closed(t, span)).SequenceEqual(b.TypeArguments.Select(t => Closed(t, span)));

        /// <summary>
        /// A constrained call on a struct type argument: the function that implements the method for the struct (an
        /// interface's method, or one of object's that the struct overrides), on the receiver's place, or on a copy of a
        /// receiver that is not one, as C# copies it. Object's methods that the struct does not override are ValueType's
        /// (ValueTypeCall).
        /// </summary>
        Expr StructCall(ConstrainedCall cc, StructType type, ImmutableArray<HType> ownerArguments, ImmutableArray<HType> methodArguments)
        {
            var closed = (StructType)Closed(type, cc.Span);
            var (definition, arguments) = _structs.ContainsKey(closed.Name) ? (closed.Name, []) : _origins[closed.Name];
            var def = _structs[definition];
            var structMap = Generic.Map(def.TypeParameters, arguments);
            if (def.Implementations.FirstOrDefault(i => i.InterfaceMethod == cc.Function
                && i.InterfaceTypeArguments.Select(a => CloseArgument(a, structMap)).SequenceEqual(ownerArguments)) is not { } implementation)
            {
                if (_functions.TryGetValue(cc.Function, out var method) && method.Owner is { } owner && _classes.TryGetValue(owner, out var root) && m.IsRoot(root))
                    return ValueTypeCall(cc, closed, method, owner);
                Error("NCP2004", $"a constrained call of '{cc.Function}' on {closed}, which does not implement it, is not supported yet", cc.Span);
                return new Const(null, HType.Null);
            }
            var name = FunctionName(implementation.Function, [.. arguments, .. methodArguments], cc.Span);
            var receiver = Expr(cc.Arguments[0]);
            ImmutableArray<Expr> rest = [.. cc.Arguments.Skip(1).Select(Expr)];
            if (receiver is LocalRef or ParamRef or FieldRef or ArrayElement or GlobalRef) return new Call(name, [receiver, .. rest]) { Span = cc.Span };
            var copy = Temporary(closed);
            return new Sequence([new Assign(new LocalRef(copy), receiver) { Span = cc.Span }], new Call(name, [new LocalRef(copy), .. rest]) { Span = cc.Span }) { Span = cc.Span };
        }

        /// <summary>
        /// Object's Equals, GetHashCode and ToString on a struct that overrides none of them, as .NET's ValueType gives
        /// them (TO-DO "M5: The Parser Module": Roslyn's structs override Equals and GetHashCode but not ToString, and the
        /// core's collections compare their items by Equals): Equals, whether the other object is a box of the struct
        /// whose fields each equal the receiver's (FieldsEqual); GetHashCode, the first field's hash (FieldHash), which
        /// equal structs share; ToString, the struct's type name. As for enums (EnumCall), only a constrained call that
        /// asks for one makes it.
        /// </summary>
        Expr ValueTypeCall(ConstrainedCall cc, StructType closed, Function method, string root)
        {
            var self = Temporary(closed);
            List<Stmt> evaluated = [new Assign(new LocalRef(self), Expr(cc.Arguments[0])) { Span = cc.Span }];
            if (method.Parameters.Length == 1 && method.Return == HType.String)
                return new Sequence([.. evaluated], new NativeCompiler.Hnir.TypeName(closed) { Span = cc.Span }) { Span = cc.Span };
            if (method.Parameters.Length == 1 && method.Return == HType.I32)
                return new Sequence([.. evaluated], FieldHash(closed, new LocalRef(self), root, cc.Function, cc.Span)) { Span = cc.Span };
            if (method.Parameters.Length == 2 && method.Return == HType.Bool)
            {
                string other = Temporary(HType.Object), unboxed = Temporary(closed);
                evaluated.Add(new Assign(new LocalRef(other), Expr(cc.Arguments[1])) { Span = cc.Span });
                var fields = new Sequence([new Assign(new LocalRef(unboxed), new Unbox(new LocalRef(other), closed)) { Span = cc.Span }],
                    FieldsEqual(closed, new LocalRef(self), new LocalRef(unboxed), root, cc.Function, cc.Span)) { Span = cc.Span };
                return new Sequence([.. evaluated],
                    new Binary(BinaryOp.LogicalAnd, new TypeTest(new LocalRef(other), closed) { Span = cc.Span }, fields) { Span = cc.Span }) { Span = cc.Span };
            }
            Error("NCP2004", $"a constrained call of '{cc.Function}' on {closed}, which does not implement it, is not supported yet", cc.Span);
            return new Const(null, HType.Null);
        }

        /// <summary>A specialized struct's fields, their types closed.</summary>
        ImmutableArray<Field> StructFields(StructType closed)
        {
            var (definition, arguments) = _structs.ContainsKey(closed.Name) ? (closed.Name, []) : _origins[closed.Name];
            var def = _structs[definition];
            return Fields(def.Fields, Generic.Map(def.TypeParameters, arguments));
        }

        /// <summary>The function that implements an object method for a specialized struct, if it overrides it.</summary>
        string? StructOverride(StructType closed, string objectMethod)
        {
            var (definition, arguments) = _structs.ContainsKey(closed.Name) ? (closed.Name, []) : _origins[closed.Name];
            return _structs[definition].Implementations.FirstOrDefault(i => i.InterfaceMethod == objectMethod && i.InterfaceTypeArguments.IsEmpty) is { } implementation
                ? FunctionName(implementation.Function, arguments, null) : null;
        }

        /// <summary>Whether two values of a struct, places, have equal fields, each compared as ValueType.Equals compares it.</summary>
        Expr FieldsEqual(StructType closed, Expr a, Expr b, string root, string equals, SourceSpan? span)
        {
            Expr? all = null;
            foreach (var f in StructFields(closed))
            {
                var equal = ValueEqual(f.Type, new FieldRef(a, closed.Name, f.Name) { Span = span }, new FieldRef(b, closed.Name, f.Name) { Span = span }, root, equals, span);
                all = all is null ? equal : new Binary(BinaryOp.LogicalAnd, all, equal) { Span = span };
            }
            return all ?? new Const(true, HType.Bool) { Span = span };
        }

        /// <summary>
        /// Whether two field values are equal as ValueType.Equals finds them, by the field's own Equals: values by value
        /// (NaN equal to NaN, as Double.Equals has it), strings by their text, a struct by its Equals or else its fields, a
        /// T? by having a value and its value, and other references by their virtual Equals, null equal only to null.
        /// </summary>
        Expr ValueEqual(HType type, Expr a, Expr b, string root, string equals, SourceSpan? span)
        {
            Expr Op(BinaryOp op, Expr x, Expr y) => new Binary(op, x, y) { Span = span };
            switch (type)
            {
                case PrimitiveType { Kind: PrimitiveKind.F32 or PrimitiveKind.F64 }:
                    return Op(BinaryOp.LogicalOr, Op(BinaryOp.Eq, a, b), Op(BinaryOp.LogicalAnd, Op(BinaryOp.Ne, a, a), Op(BinaryOp.Ne, b, b)));
                case PrimitiveType or StringType or PointerType or ArrayType:
                    return Op(BinaryOp.Eq, a, b);
                case EnumType e:
                {
                    string x = Temporary(e.Underlying), y = Temporary(e.Underlying);
                    return new Sequence([new Assign(new LocalRef(x), a) { Span = span }, new Assign(new LocalRef(y), b) { Span = span }],
                        Op(BinaryOp.Eq, new LocalRef(x), new LocalRef(y))) { Span = span };
                }
                case StructType nested:
                {
                    // Places, as a struct's Equals takes its receiver by reference: a T?'s value is copied first.
                    var copies = new List<Stmt>();
                    Expr Held(Expr v)
                    {
                        if (v is LocalRef or ParamRef or FieldRef or ArrayElement or GlobalRef) return v;
                        var copy = Temporary(nested);
                        copies.Add(new Assign(new LocalRef(copy), v) { Span = span });
                        return new LocalRef(copy);
                    }
                    var (x, y) = (Held(a), Held(b));
                    var compared = StructOverride(nested, equals) is { } overridden
                        ? new Call(overridden, [x, new Box(y) { Span = span }]) { Span = span }
                        : FieldsEqual(nested, x, y, root, equals, span);
                    return copies.Count == 0 ? compared : new Sequence([.. copies], compared) { Span = span };
                }
                case NullableType n:
                    return Op(BinaryOp.LogicalAnd, Op(BinaryOp.Eq, new HasValue(a) { Span = span }, new HasValue(b) { Span = span }),
                        Op(BinaryOp.LogicalOr, new Unary(UnaryOp.Not, new HasValue(a) { Span = span }) { Span = span },
                            ValueEqual(n.Value, new ValueOf(a, false) { Span = span }, new ValueOf(b, false) { Span = span }, root, equals, span)));
                case ClassType or ObjectType or InterfaceType:
                    return new Conditional(Op(BinaryOp.Eq, a, new Const(null, HType.Null)), Op(BinaryOp.Eq, b, new Const(null, HType.Null)),
                        new VirtualCall(equals, [new HConvert(a, new ClassType(root)) { Span = span }, new HConvert(b, HType.Object) { Span = span }]) { Span = span }) { Span = span };
                default:
                    Error("NCP2004", $"a field of {type} compared as ValueType.Equals compares it is not supported yet", span);
                    return new Const(false, HType.Bool);
            }
        }

        /// <summary>
        /// A struct's hash as ValueType.GetHashCode makes it from its first field (0 without fields or for a null one):
        /// the field's value method or virtual GetHashCode, a struct's own or its first field's, so that equal structs
        /// hash alike.
        /// </summary>
        Expr FieldHash(StructType closed, Expr self, string root, string hash, SourceSpan? span)
        {
            if (StructFields(closed) is not [var first, ..]) return new Const(0, HType.I32) { Span = span };
            Expr value = new FieldRef(self, closed.Name, first.Name) { Span = span };
            var type = first.Type;
            if (type is EnumType e)
            {
                var underlying = Temporary(e.Underlying);
                value = new Sequence([new Assign(new LocalRef(underlying), value) { Span = span }], new LocalRef(underlying)) { Span = span };
                type = e.Underlying;
            }
            Expr NullOr(Expr hashed) => new Conditional(new Binary(BinaryOp.Eq, value, new Const(null, HType.Null)) { Span = span }, new Const(0, HType.I32), hashed) { Span = span };
            return type switch
            {
                PrimitiveType when m.ValueMethods.FirstOrDefault(v => v.Type == type && v.Method == hash) is { } valueHash => new Call(valueHash.Function, [value]) { Span = span },
                StringType when m.ValueMethods.FirstOrDefault(v => v.Type == type && v.Method == hash) is { } textHash => NullOr(new Call(textHash.Function, [value]) { Span = span }),
                StructType nested => StructOverride(nested, hash) is { } overridden ? new Call(overridden, [value]) { Span = span } : FieldHash(nested, value, root, hash, span),
                ClassType or ObjectType or InterfaceType => NullOr(new VirtualCall(hash, [new HConvert(value, new ClassType(root)) { Span = span }]) { Span = span }),
                _ => new Const(0, HType.I32) { Span = span },
            };
        }

        /// <summary>
        /// A constrained call of object's method on an enum argument: Equals is .NET's Enum.Equals, a box of the same enum
        /// with the same value; GetHashCode is the underlying type's value method; ToString is the enum's value method. An
        /// interface's member that the enum implements by the module's value interfaces (the core's IEnumValue&lt;TSelf&gt;'s;
        /// TO-DO "Native C#: The Enum Constraint") calls the implementing function (ValueCall), the value as its underlying type.
        /// </summary>
        Expr EnumCall(ConstrainedCall cc, EnumType type)
        {
            var method = _functions.TryGetValue(cc.Function, out var f) ? f : null;
            if (method?.Owner is { } implemented && _interfaces.ContainsKey(implemented))
            {
                var typeArguments = Arguments(cc.TypeArguments);
                var ownerLength = OwnerParameters(method).Length;
                if (ValueCall(cc, type, implemented, typeArguments[..ownerLength], typeArguments[ownerLength..]) is { } valued) return valued;
            }
            if (method?.Owner is not { } owner || !_classes.TryGetValue(owner, out var root) || !m.IsRoot(root))
            {
                Error("NCP2004", $"a constrained call of '{cc.Function}' on the enum {type} is not supported yet", cc.Span);
                return new Const(null, HType.Null);
            }
            var receiver = Temporary(type.Underlying);
            ImmutableArray<Stmt> evaluated = [new Assign(new LocalRef(receiver), Expr(cc.Arguments[0])) { Span = cc.Span }];
            if (method.Parameters.Length == 2)
            {
                var other = Temporary(HType.Object);
                return new Sequence([.. evaluated, new Assign(new LocalRef(other), Expr(cc.Arguments[1])) { Span = cc.Span }],
                    new Binary(BinaryOp.LogicalAnd, new TypeTest(new LocalRef(other), type),
                        new Binary(BinaryOp.Eq, new LocalRef(receiver), new Unbox(new LocalRef(other), type.Underlying)))) { Span = cc.Span };
            }
            if (method.Return == HType.I32 && m.ValueMethods.FirstOrDefault(v => v.Type == type.Underlying && v.Method == cc.Function) is { } hash)
                return new Sequence(evaluated, new Call(hash.Function, [new LocalRef(receiver)])) { Span = cc.Span };
            // ToString: the enum's own value method, which knows its members' names.
            if (m.ValueMethods.FirstOrDefault(v => v.Type == type && v.Method == cc.Function) is { } own)
                return new Sequence(evaluated, new Call(own.Function, [new LocalRef(receiver)])) { Span = cc.Span };
            Error("NCP2004", $"a constrained call of '{cc.Function}' on the enum {type}, which needs its members' names, is not supported yet", cc.Span);
            return new Const(null, HType.Null);
        }

        /// <summary>
        /// A constrained call of object's method on a T? argument, as .NET's Nullable&lt;T&gt; has them (TO-DO "M6: Binder: the
        /// Platform's Stages": Optional&lt;T&gt;.ToString on an int?): with a value, the constrained call on the value; without one,
        /// ToString is "", GetHashCode 0, and Equals whether the other object is null.
        /// </summary>
        Expr NullableCall(ConstrainedCall cc, NullableType type)
        {
            if (!_functions.TryGetValue(cc.Function, out var method) || method.Owner is not { } owner || !_classes.TryGetValue(owner, out var root) || !m.IsRoot(root))
            {
                Error("NCP2004", $"a constrained call of '{cc.Function}' on the value type {type} is not supported yet", cc.Span);
                return new Const(null, HType.Null);
            }
            var held = Temporary(Closed(type, cc.Span));
            _vars[held] = type;
            var evaluated = new List<Stmt> { new Assign(new LocalRef(held), Expr(cc.Arguments[0])) { Span = cc.Span } };
            ImmutableArray<Expr> rest = [.. cc.Arguments.Skip(1)];
            Expr none = method.Return == HType.String ? new Const("", HType.String) : new Const(0, HType.I32);
            if (method.Parameters.Length == 2)
            {
                var other = Temporary(HType.Object);
                _vars[other] = HType.Object;
                evaluated.Add(new Assign(new LocalRef(other), Expr(cc.Arguments[1])) { Span = cc.Span });
                rest = [new LocalRef(other)];
                none = new Binary(BinaryOp.Eq, new LocalRef(other), new Const(null, HType.Null)) { Span = cc.Span };
            }
            var onValue = Constrained(cc with { Constrained = type.Value, Arguments = [new ValueOf(new LocalRef(held), false) { Span = cc.Span }, .. rest] });
            return new Sequence([.. evaluated], new Conditional(new HasValue(new LocalRef(held)) { Span = cc.Span }, onValue, none) { Span = cc.Span }) { Span = cc.Span };
        }

        /// <summary>new T(): a class's constructor without arguments, or a value type's zero.</summary>
        Expr Created(HType type, SourceSpan? span)
        {
            // Under `class` alone (the core's Intrinsics.Created), the argument may be a reference that has no constructor.
            if (type.IsReference && type is not ClassType)
            {
                Error("NCP2001", $"{type} has no constructor without arguments for new()", span);
                return new Const(null, HType.Null);
            }
            if (type is not ClassType c) return new Default(Closed(type, span)) { Span = span };
            // A type argument that is a specialization already (List<T>[i32]) is made from its definition, as written.
            var (definition, arguments) = c.TypeArguments.IsEmpty && _origins.TryGetValue(c.Name, out var origin) ? origin
                : (c.Name, (ImmutableArray<HType>)[.. c.TypeArguments.Select(a => Closed(a, span))]);
            var constructor = Owned(definition).FirstOrDefault(f => f.Kind == FunctionKind.Constructor && f.Parameters.Length == 1);
            if (constructor is null)
            {
                Error("NCP2001", $"class '{c.Name}' has no constructor without arguments for new()", span);
                return new Const(null, HType.Null);
            }
            return new New(ClassName(definition, arguments, span), FunctionName(constructor.Name, arguments, span), []) { Span = span };
        }

        // ----- Types of template expressions, before substitution -----

        /// <summary>The type of the first of two operands, or of the second where the first is null: the first typed once, since
    /// typing it twice made a chain of n operands cost 2^n (TO-DO "M6: Binder: DateTime Members").</summary>
    HType TypeOfEither(Expr first, Expr second)
    {
        var type = TypeOf(first);
        return type is NullType ? TypeOf(second) : type;
    }

    HType TypeOf(Expr e) => e switch
        {
            Const c => c.Type,
            LocalRef l => _vars.GetValueOrDefault(l.Name, HType.Void),
            ParamRef p => _vars.GetValueOrDefault(p.Name, HType.Void),
            GlobalRef g => _globals.TryGetValue(g.Name, out var global) ? Generic.Substitute(global.Type, Generic.Map(global.TypeParameters, g.TypeArguments)) : HType.Void,
            FieldRef f => FieldType(f),
            Call c => ReturnOf(c.Function, c.TypeArguments),
            VirtualCall vc => ReturnOf(vc.Function, vc.TypeArguments),
            // A constrained call's result, as its method's (`(TValueSet)set.Complement()`; TO-DO "M6: Binder: the Platform's Stages").
            ConstrainedCall cc => ReturnOf(cc.Function, cc.TypeArguments),
            New n => new ClassType(n.Class) { TypeArguments = n.TypeArguments },
            ClassHandle ch => new ClassHandleType(ch.Class) { TypeArguments = ch.TypeArguments },
            ClassOf cof => TypeOf(cof.Instance) is ClassType instance ? new ClassHandleType(instance.Name) { TypeArguments = instance.TypeArguments } : HType.Void,
            NewThrough nt => TypeOf(nt.Handle) is ClassHandleType handle ? handle.Instance : HType.Void,
            BeginInstance bi => TypeOf(bi.Handle) is ClassHandleType begun ? begun.Instance : HType.Void,
            ClassHandleCall hc => ClassHandleCall.ResultType(hc.Op),
            CopyOf co => new ClassType(co.Class) { TypeArguments = co.TypeArguments },
            NewOf no => no.Type,
            MakeDelegate md => md.Type,
            Invoke iv => TypeOf(iv.Delegate) is DelegateType d ? d.Return : HType.Void,
            CombineDelegates cd => TypeOfEither(cd.Left, cd.Right),
            DelegatesEqual => HType.Bool,
            DelegateCode or DelegateTarget or FunctionCode => new PointerType(HType.Void),
            DelegateOf dof => dof.Type,
            RemoveDelegate rd => TypeOfEither(rd.Source, rd.Value),
            Binary { Op: BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge or BinaryOp.LogicalAnd or BinaryOp.LogicalOr } => HType.Bool,
            // Two pointers subtracted: a long count of their elements, as the verifier types it.
            Binary { Op: BinaryOp.Sub } b when TypeOf(b.Left) is PointerType && TypeOf(b.Right) is PointerType => HType.I64,
            Binary b => TypeOfEither(b.Left, b.Right),
            Unary u => TypeOf(u.Operand),
            HConvert cv => cv.To,
            BitCast bc => bc.To,
            SquareRoot sr => TypeOf(sr.Value),
            FusedMultiplyAdd fma => TypeOf(fma.X),
            MultiplyHigh => HType.U64,
            LeadingZeroCount => HType.I32,
            SystemValue sv => sv.Kind == SystemValueKind.ProcessorCount ? HType.I32 : HType.I64,
            RegionCall rc => rc.Op is RegionOp.Use or RegionOp.Hold or RegionOp.Release ? HType.Void : HType.I64,
            ElementTypeCall et => ElementTypeCall.ResultType(et.Op),
            ContainsReferences or IsValueType => HType.Bool,
            AddressOf ao => TypeOf(ao.Place) is FixedBufferType buffer ? new PointerType(buffer.Element) : new PointerType(TypeOf(ao.Place)),
            Deref d => TypeOf(d.Pointer) is PointerType pointer ? pointer.Element : HType.Void,
            StackAlloc sa => new PointerType(sa.Element),
            SizeOf or FieldOffset => HType.I32,
            MakeVector mv => mv.Type,
            VectorElement ve => TypeOf(ve.Vector) is VectorType vector ? vector.Element : HType.Void,
            IsInstance or TypeTest or HasValue or ArrayIsUnique => HType.Bool,
            ResizeArray => HType.Void,
            Conditional cd => TypeOfEither(cd.Then, cd.Else),
            Sequence sq => TypeOf(sq.Value),
            Default d => d.Type,
            StringLength or LiveObjects or IdentityHash or ArrayLength => HType.I32,
            TypeNameOf or NativeCompiler.Hnir.TypeName => HType.String,
            Box => HType.Object,
            ThrowExpression te => te.Type,
            MakeNullable mn => new NullableType(TypeOf(mn.Value)),
            ValueOf vo => TypeOf(vo.Nullable) is NullableType n ? n.Value : HType.Void,
            Unbox ub => ub.Type,
            StringChar => HType.Char,
            StringOf => HType.String,
            UniqueString => new PointerType(HType.Char),
            Retain r => TypeOf(r.Value),
            Take tk => TypeOf(tk.Place),
            // The result's place (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9.2): of the template's result type.
            ResultPlace => _returned,
            ArrayElement ae => TypeOf(ae.Array) is ArrayType a ? a.Value : HType.Void,
            NewArray na => new ArrayType(na.Element),
            Atomic { Op: AtomicOp.Write or AtomicOp.Fence } => HType.Void,
            Atomic at => TypeOf(at.Place!),
            FunctionAddress => new PointerType(HType.Void),
            TypeFact tf => TypeFact.TypeOf(tf.Kind),
            _ => HType.Void,
        };

        HType ReturnOf(string function, ImmutableArray<HType> arguments) =>
            _functions.TryGetValue(function, out var f) ? Generic.Substitute(f.Return, Generic.Map(OwnerParameters(f).AddRange(f.TypeParameters), arguments)) : HType.Void;

        HType FieldType(FieldRef f)
        {
            var instance = TypeOf(f.Instance);
            if (_structs.TryGetValue(f.Class, out var s))
                return s.Fields.FirstOrDefault(x => x.Name == f.Field) is { } sf
                    ? Generic.Substitute(sf.Type, Generic.Map(s.TypeParameters, (instance as StructType)?.TypeArguments ?? [])) : HType.Void;
            for (var c = Upcast(instance, f.Class) ?? new ClassType(f.Class); c is not null; c = BaseOf(c))
                if (_classes.TryGetValue(c.Name, out var d) && d.Fields.FirstOrDefault(x => x.Name == f.Field) is { } field)
                    return Generic.Substitute(field.Type, Generic.Map(d.TypeParameters, c.TypeArguments));
            return HType.Void;
        }

        /// <summary>Classes ordered so that each base comes before the classes derived from it.</summary>
        static ImmutableArray<ClassDef> BasesFirst(List<ClassDef> classes)
        {
            var byName = classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
            var ordered = new List<ClassDef>();
            var placed = new HashSet<string>(StringComparer.Ordinal);
            void Place(ClassDef c, int depth)
            {
                if (placed.Contains(c.Name) || depth > classes.Count) return;
                if (c.Base is { } b && byName.TryGetValue(b, out var bc)) Place(bc, depth + 1);
                if (placed.Add(c.Name)) ordered.Add(c);
            }
            foreach (var c in classes) Place(c, 0);
            return [.. ordered];
        }
    }
}
