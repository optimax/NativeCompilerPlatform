// Generic interfaces, generic virtual methods and generic interface methods lowered once as HNIR templates (the generics draft,
// Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 5; TO-DO-PAS "Native Pascal: Generic Interfaces and
// Generic Virtual and Interface Methods as Templates").
//
// 1. Generic interfaces: a generic Native Pascal interface (InterfaceTemplateKind: not COM, dispinterface, C#, reference-to, nor
//    of a .nlib unit or lowered for one; each type parameter with closed constraints and not constructor; parent and method
//    signatures lowerable at the interface's type parameters) is one HNIR InterfaceDef with TypeParameters (Unit.IGetter<T>,
//    RuntimeName IGetter<{0:d}>), its methods abstract functions owned by it (with InPlaceWhereInMemory on const X: T), and a
//    generic $typeinfo$ global and TypeInfoEntry. Each use names InterfaceType with TypeArguments, ClassDef.ConstructedInterfaces,
//    and Implementation.InterfaceTypeArguments; X as I with a GUID calls one generic $as.<Interface> function. Narrow edge cases
//    not yet supported by HNIR/Specializer (COM generic interfaces, GUID generic interfaces delegated to an interface-typed
//    property, Implementation.Via involving a generic interface, classes mixing COM and generic Native Pascal interfaces, and
//    non-COM Native Pascal interface arguments to an InPlaceWhereInMemory parameter) fall back cleanly to frontend specialization.
//
// 2. Generic virtual methods (Native Pascal's extension): a generic virtual method (not a class method, which Verifier NCP0038
//    forbids) whose root and every override in the compilation are templates (IsGenericVirtualTemplate) lowers once as a virtual
//    function with the method's own TypeParameters (and on a template class, the class's type parameters in scope via Owner).
//    Calls through base references and overrides dispatch through Specializer's generic virtual slots; bare inherited and named
//    inherited call the overridden template directly. Any call whose arguments do not fit every override in the family falls back
//    to frontend GenericVirtual on a separate VMT slot.
//
// 3. Generic interface methods (Native Pascal's extension): a generic method on a Native Pascal interface (non-generic or
//    template generic) whose every implementing class in the compilation is either concrete or a template class with a matching
//    template implementation (IsGenericInterfaceMethodTemplate) lowers once as an abstract FunctionKind.Virtual owned by the
//    interface (outside InterfaceDef.Methods), with each implementing class's ClassDef.Implementations naming its virtual method
//    directly or a generic $intf. thunk (FunctionKind.Instance, TypeParameters = method's own). Any call whose arguments do not
//    fit every implementing class falls back cleanly to frontend GenericInterfaceMethod.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Generic interface definitions by their template interface's HNIR name; null for one that is no template.</summary>
    readonly Dictionary<TypeSymbol, string?> interfaceTemplates = new(ReferenceEqualityComparer.Instance);
    /// <summary>Closed generic interface instances by their template InterfaceType; null for one the template does not take.</summary>
    readonly Dictionary<TypeSymbol, InterfaceType?> interfaceTemplateInstances = new(ReferenceEqualityComparer.Instance);
    /// <summary>Template interface definitions by their HNIR name (for thunk signature substitution and $as. helpers).</summary>
    readonly Dictionary<string, InterfaceDef> interfaceTemplateDefs = new(StringComparer.Ordinal);
    /// <summary>How many generic interface templates or generic interface method templates are currently being defined.</summary>
    int definingInterfaceTemplates;

    /// <summary>Generic interface definitions and closed instances whose uses require frontend specialization (ScanUnsupportedInterfaces).</summary>
    HashSet<TypeSymbol>? unsupportedInterfaceDefs;
    HashSet<TypeSymbol>? unsupportedInterfaceInstances;

    /// <summary>Generic virtual method roots mapped to every generic virtual method definition in their override family.</summary>
    Dictionary<RoutineSymbol, List<RoutineSymbol>>? genericVirtualFamilies;
    /// <summary>Generic virtual roots whose template eligibility is currently being checked (breaks mutual recursion).</summary>
    readonly HashSet<RoutineSymbol> genericVirtualChecked = new(ReferenceEqualityComparer.Instance);

    /// <summary>Generic interface method definitions already emitted as abstract template functions on their interfaces.</summary>
    readonly HashSet<RoutineSymbol> emittedGenericInterfaceMethods = new(ReferenceEqualityComparer.Instance);
    /// <summary>Interfaces (by definition) mapped to every class in the compilation that lists them (or a descendant).</summary>
    Dictionary<TypeSymbol, List<(TypeSymbol Lister, TypeSymbol Listed, TypeSymbol Declaring)>>? genericInterfaceImplementers;
    /// <summary>Generic interface methods whose template eligibility is currently being checked.</summary>
    readonly HashSet<RoutineSymbol> genericInterfaceMethodChecked = new(ReferenceEqualityComparer.Instance);

    /// <summary>Open template generic interfaces held by each template routine, for InstanceFits (InterfaceUsesFit).</summary>
    readonly Dictionary<RoutineSymbol, List<TypeSymbol>> interfacesHeldBy = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<TypeSymbol, List<TypeSymbol>> interfacesHeld = new(ReferenceEqualityComparer.Instance);
    readonly HashSet<RoutineSymbol> interfacesHeldOpen = new(ReferenceEqualityComparer.Instance);

    // ----- Section 1: Generic Interfaces as HNIR Templates -----

    /// <summary>
    /// Scans all classes in the compilation once to find generic interfaces whose uses hit HNIR/Specializer constraints that
    /// require frontend specialization: (a) a generic interface with a GUID delegated to an interface-typed implements property
    /// (ClassDef.Delegations has no TypeArguments), (b) a class implementing both a COM interface and a generic Native Pascal
    /// interface (ComUnknownTable has no TypeArguments), and (c) Implementation.Via naming or targeting a generic interface
    /// (Verifier NCP0015 forbids Via on generic interfaces).
    /// </summary>
    void EnsureUnsupportedInterfacesScanned()
    {
        if (unsupportedInterfaceDefs is not null) return;
        unsupportedInterfaceDefs = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
        unsupportedInterfaceInstances = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
        void MarkUnsupported(TypeSymbol iface)
        {
            var root = TypeRelations.Root(iface);
            if (root.GenericDefinition is not { } def)
            {
                if (root.TypeParameters.Count > 0) unsupportedInterfaceDefs.Add(root);
                return;
            }
            if (root.TypeArguments.Any(Open)) unsupportedInterfaceDefs.Add(def);
            else unsupportedInterfaceInstances.Add(root);
        }
        var seen = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<TypeSymbol>();
        foreach (var unit in compilation.InitializationOrder)
            if (unit.CSharpLibrary is null)
                foreach (var symbol in unit.Interface.Symbols.Concat(unit.Implementation.Symbols))
                    if (symbol is TypeSymbol declared) pending.Push(declared);
        while (pending.Count > 0)
        {
            var type = pending.Pop();
            if (!seen.Add(type)) continue;
            foreach (var member in type.Members?.Symbols ?? [])
                if (member is TypeSymbol nested) pending.Push(nested);
            if (type.TypeKind != TypeKind.Class) continue;
            // Collect all interfaces listed on this class and its ancestors.
            var listedAll = new List<(TypeSymbol Lister, TypeSymbol Listed)>();
            int guard = 0;
            for (var lister = type; lister is not null && guard++ < 256; lister = lister.BaseType is { } anc ? TypeRelations.Root(anc) : null)
                foreach (var listed in lister.Interfaces.Select(TypeRelations.Root))
                    listedAll.Add((lister, listed));
            if (listedAll.Count == 0) continue;
            bool hasCom = listedAll.Any(e => IsComInterface(e.Listed));
            // (a) Interface-typed implements delegation of a generic interface with a GUID.
            foreach (var property in ImplementsProperties(type))
            {
                if (property.Type is null || IsClassType(property.Type) || !IsInterfaceType(property.Type)) continue;
                if (property.Declaration is not PropertyDeclarationSyntax decl) continue;
                foreach (var spec in decl.Specifiers)
                {
                    if (!spec.Keyword.Text.Equals("implements", StringComparison.OrdinalIgnoreCase)) continue;
                    foreach (var value in spec.Values)
                    {
                        var target = ResolveImplementsTarget(type, value);
                        if (target is { GenericDefinition: not null } && GuidOf(target) is not null) MarkUnsupported(target);
                    }
                }
            }
            // (b) Mixing COM interfaces and generic Native Pascal interfaces on one class.
            if (hasCom)
                foreach (var (_, listed) in listedAll)
                    if (!IsComInterface(listed) && (listed.GenericDefinition is not null || listed.TypeParameters.Count > 0))
                        MarkUnsupported(listed);
            // (c) Implementation.Via conflicts involving generic interfaces (a shared base method resolved differently).
            if (listedAll.Count > 1 && !Open(type))
            {
                var first = new Dictionary<(TypeSymbol Declaring, RoutineSymbol Method), (TypeSymbol Listed, RoutineSymbol Impl, PropertySymbol? Via)>();
                foreach (var (lister, listed) in listedAll)
                {
                    var propDeleg = FindImplementsProperty(lister, listed);
                    if (propDeleg is not null && !IsClassType(propDeleg.Type)) continue;
                    int iGuard = 0;
                    for (TypeSymbol? declaring = listed; declaring is not null && iGuard++ < 256; declaring = InterfaceParent(declaring))
                    {
                        foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                        {
                            if (symbol is not RoutineSymbol { Arity: 0 } method) continue;
                            var key = (declaring, method);
                            var strictImpl = ImplementingMethod(lister, listed, declaring, method, strict: true);
                            PropertySymbol? via = null;
                            if (strictImpl is null && propDeleg is not null && IsClassType(propDeleg.Type))
                            {
                                strictImpl = ImplementingMethod(TypeRelations.Root(propDeleg.Type!), listed, declaring, method);
                                via = propDeleg;
                            }
                            if (!first.TryGetValue(key, out var earlier))
                            {
                                var ownImpl = ImplementingMethod(lister, listed, declaring, method);
                                if (ownImpl is not null) first[key] = (listed, ownImpl, null);
                                else if (propDeleg is not null && IsClassType(propDeleg.Type)
                                    && ImplementingMethod(TypeRelations.Root(propDeleg.Type!), listed, declaring, method) is { } delImpl)
                                    first[key] = (listed, delImpl, propDeleg);
                                continue;
                            }
                            if (strictImpl is not null && (!SameImplementation(strictImpl, earlier.Impl) || via != earlier.Via))
                            {
                                if (listed.GenericDefinition is not null || listed.TypeParameters.Count > 0) MarkUnsupported(listed);
                                if (declaring.GenericDefinition is not null || declaring.TypeParameters.Count > 0) MarkUnsupported(declaring);
                            }
                        }
                    }
                }
            }
        }
    }

    /// <summary>Resolves the listed interface named in an implements specifier value, preferring the bound symbol over name splitting.</summary>
    TypeSymbol? ResolveImplementsTarget(TypeSymbol root, SyntaxNode value)
    {
        if (compilation.GetSymbol(value) is TypeSymbol bound && TypeRelations.Root(bound) is var boundRoot
            && root.Interfaces.Select(TypeRelations.Root).FirstOrDefault(i => i == boundRoot) is { } matched)
            return matched;
        var named = value is NameSyntax name ? NameText(name).Split('.')[^1] : "";
        return root.Interfaces.Select(TypeRelations.Root).FirstOrDefault(i => i.Name.Equals(named, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Finds an implements property on lister that delegates listed, without lowering any getters.</summary>
    PropertySymbol? FindImplementsProperty(TypeSymbol lister, TypeSymbol listed)
    {
        foreach (var property in ImplementsProperties(lister))
            if (property.Declaration is PropertyDeclarationSyntax decl)
                foreach (var spec in decl.Specifiers)
                    if (spec.Keyword.Text.Equals("implements", StringComparison.OrdinalIgnoreCase))
                        foreach (var value in spec.Values)
                            if (ResolveImplementsTarget(lister, value) == listed) return property;
        return null;
    }

    /// <summary>
    /// The HNIR name of a generic interface's template (Unit.IGetter&lt;T&gt;), defined when first asked for; null if the
    /// definition cannot be lowered as an HNIR interface template.
    /// </summary>
    string? InterfaceTemplateName(TypeSymbol definition)
    {
        if (interfaceTemplates.TryGetValue(definition, out var known)) return known;
        interfaceTemplates[definition] = null;
        if (!InterfaceTemplateKind(definition)) return null;
        var allParams = AllTypeParametersOf(definition);
        var name = ModuleName(definition, "<" + string.Join(",", allParams.Select(p => p.Name)) + ">");
        interfaceTemplates[definition] = name;
        DefineInterfaceTemplate(definition, name);
        return name;
    }

    /// <summary>Whether a generic interface (or interface nested in a generic type) qualifies as an HNIR interface template.</summary>
    bool InterfaceTemplateKind(TypeSymbol definition)
    {
        if (definition is not { TypeKind: TypeKind.Interface, TypeArguments.Count: 0, GenericDefinition: null, Original: null, IsForward: false }
            || AllTypeParametersOf(definition).Count == 0
            || IsCSharp(definition)
            || IsComInterface(definition) || TypeLayout.IsDispinterface(definition) || IsReferenceType(definition)
            || !TemplateContainerNested(definition))
            return false;
        EnsureUnsupportedInterfacesScanned();
        if (unsupportedInterfaceDefs!.Contains(definition)) return false;
        if (AllTypeParametersOf(definition).Any(p => !ConstraintsClosed(p) || p.Constraints.HasFlag(TypeConstraints.Constructor)))
            return false;
        if (InterfaceParent(definition) is { } parent)
        {
            if (IsComInterface(parent) || TypeLayout.IsDispinterface(parent) || IsCSharp(parent) || IsReferenceType(parent))
                return false;
            if (Open(parent) && !InterfaceTemplateRef(definition, parent, allowSelf: false)) return false;
        }
        foreach (var symbol in TypeRelations.InterfaceMembers(definition))
        {
            if (symbol is not RoutineSymbol { Arity: 0 } method) continue;
            if (method.ReturnType is { } ret && !InterfaceTemplateMemberType(definition, ret)) return false;
            foreach (var parameter in method.Parameters)
            {
                if (parameter.Type is null) continue;
                if (!InterfaceTemplateMemberType(definition, parameter.Type)) return false;
            }
        }
        return true;
    }

    /// <summary>Whether an open interface reference in a generic interface template targets a template interface.</summary>
    bool InterfaceTemplateRef(TypeSymbol definition, TypeSymbol target, bool allowSelf)
    {
        var root = TypeRelations.Root(target);
        var allParams = AllTypeParametersOf(definition);
        if (allowSelf && (ReferenceEquals(root, definition) || CanonicalDefinitionOf(root) == definition && AllTypeArgumentsOf(root).SequenceEqual(allParams)))
            return true;
        if (root.TypeKind != TypeKind.Interface || CanonicalDefinitionOf(root) is not { } generic || generic == definition)
            return false;
        if (!AllTypeArgumentsOf(root).All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : !Open(arg)))
            return false;
        return InterfaceTemplateName(generic) is not null;
    }

    /// <summary>Whether a parameter or return type of a generic interface template's method can be lowered in the template.</summary>
    bool InterfaceTemplateMemberType(TypeSymbol definition, TypeSymbol type)
    {
        if (!Open(type)) return true;
        var allParams = AllTypeParametersOf(definition);
        if (type.TypeKind == TypeKind.TypeParameter) return allParams.Contains(type);
        if (MadeElement(type) is { } elem && allParams.Contains(elem)) return true;
        if (TemplateProcedural(type) && AllTypeArgumentsOf(type).All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : !Open(arg)))
            return true;
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Interface) return InterfaceTemplateRef(definition, root, allowSelf: true);
        if (root is { TypeKind: TypeKind.Class, IsDistinctClass: false } && CanonicalDefinitionOf(root) is { } clsGen
            && AllTypeArgumentsOf(root).All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : !Open(arg)))
            return ClassTemplateName(clsGen) is not null;
        if (root is { TypeKind: TypeKind.Record, IsObject: false } && CanonicalDefinitionOf(root) is { } recGen
            && AllTypeArgumentsOf(root).All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : !Open(arg)))
            return RecordTemplateName(recGen) is not null;
        return false;
    }

    /// <summary>Defines a generic interface's HNIR InterfaceDef, abstract template methods, and generic TypeInfo.</summary>
    void DefineInterfaceTemplate(TypeSymbol definition, string name)
    {
        var methodSuffix = "<" + string.Join(",", AllTypeParametersOf(definition).Select(p => p.Name)) + ">";
        if (FromLibrary(definition) && definition.Unit!.Library!.Code.Interfaces.FirstOrDefault(i => i.Name == name) is { } libIface)
        {
            interfaceNames[definition] = name;
            interfaceDefs.Add(libIface);
            interfaceTemplateDefs[name] = libIface;
            var libCode = definition.Unit!.Library!.Code;
            foreach (var symbol in TypeRelations.InterfaceMembers(definition))
                if (symbol is RoutineSymbol { Arity: 0 } method)
                {
                    var methodName = ModuleName(method, methodSuffix);
                    functionNames[method] = methodName;
                    if (libCode.Functions.FirstOrDefault(f => f.Name == methodName) is { } libMethod)
                    {
                        functions.Add(libMethod);
                        interfaceMethods[methodName] = libMethod;
                    }
                }
            if (GuidOf(definition) is { } parsedGuid) guids.Add((name, parsedGuid));
            return;
        }
        definingInterfaceTemplates++;
        try
        {
            interfaceNames[definition] = name;
            var at = definition.Declaration;
            var typeParameters = ImmutableArray.CreateRange(AllTypeParametersOf(definition).Select(p => TypeParameterDefOf(p, p.Declaration ?? at)));
            var selfType = new InterfaceType(name) { TypeArguments = OwnTypeArguments(definition) };
            ImmutableArray<InterfaceType> bases = InterfaceParent(definition) is { } parent ? [InterfaceTypeOf(parent, at)] : [];
            var methods = ImmutableArray.CreateBuilder<string>();
            foreach (var symbol in TypeRelations.InterfaceMembers(definition))
                if (symbol is RoutineSymbol { Arity: 0 } method)
                {
                    var methodName = ModuleName(method, methodSuffix);
                    functionNames[method] = methodName;
                    var function = InterfaceSignature(method, methodName, selfType, inPlaceTemplate: true);
                    functions.Add(function);
                    interfaceMethods[methodName] = function;
                    methods.Add(methodName);
                }
            var guid = GuidOf(definition);
            if (guid is { } parsed) guids.Add((name, parsed));
            var counting = IInterfaceType;
            var made = new InterfaceDef(name, methods.ToImmutable())
            {
                Bases = bases,
                Counted = true,
                Retain = InterfaceMethodName(counting, "_AddRef"),
                Release = InterfaceMethodName(counting, "_Release"),
                Guid = guid is { } declared ? GuidText(declared) : null,
                TypeParameters = typeParameters,
                RuntimeName = RuntimeNamePatternOf(definition),
            };
            interfaceDefs.Add(made);
            interfaceTemplateDefs[name] = made;
            InterfaceTemplateTypeInfo(definition, name, selfType, typeParameters, at);
        }
        finally
        {
            definingInterfaceTemplates--;
        }
    }

    /// <summary>Generic type information global, initializer, and TypeInfoEntry for a template generic interface.</summary>
    void InterfaceTemplateTypeInfo(TypeSymbol definition, string name, InterfaceType self, ImmutableArray<TypeParameterDef> typeParameters, SyntaxNode? at)
    {
        quietUses++;
        try
        {
            var arguments = self.TypeArguments;
            var global = "$typeinfo$" + name;
            var initializer = "$typeinfo.init$" + name;
            globals.Add(new Global(global, Lower(SystemTypeSymbol("_TTypeInfo"), at)) { Span = SpanOf(at), TypeParameters = typeParameters, Initializer = initializer });
            var address = new AddressOf(new GlobalRef(global) { TypeArguments = arguments });
            var kinds = SystemTypeSymbol("TTypeKind");
            var kind = KindOf(definition) ?? "tkInterface";
            var ordinal = kinds.EnumMembers.First(member => member.Name == kind).Value!;
            usesStrings = true;
            var statements = new List<Stmt>
            {
                new ExprStmt(SystemCall("_InitTypeInfo", address, ConstantValue(ordinal, Lower(kinds, at), at), new TypeName(self), new Const(0L, HType.I64),
                    new Const(0L, HType.I64), new Const("", HType.String))) { Span = SpanOf(at) },
            };
            functions.Add(new Function(initializer, FunctionKind.Static, null, [], HType.Void, [], new H.Block([.. statements]))
            {
                Span = SpanOf(at), NoInline = true, TypeParameters = typeParameters,
            });
            typeInfoInitializers.Add(initializer);
            typeInfoEntries.Add(new TypeInfoEntry(self) { Global = global, Kind = (int)(long)ordinal, Name = EntryNameOf(definition), TypeParameters = typeParameters });
        }
        finally
        {
            quietUses--;
        }
    }

    /// <summary>
    /// A generic interface's HNIR InterfaceType at its type arguments (its template's InterfaceType), or null if the definition
    /// is not a template or the closed instance falls back to frontend specialization.
    /// </summary>
    InterfaceType? InterfaceTemplateInstance(TypeSymbol root, SyntaxNode? at)
    {
        if (root.TypeKind != TypeKind.Interface) return null;
        if (CanonicalDefinitionOf(root) is not { } definition || InterfaceTemplateName(definition) is not { } name) return null;
        if (ReferenceEquals(root, definition))
            return new InterfaceType(name) { TypeArguments = OwnTypeArguments(definition) };
        var allArgs = AllTypeArgumentsOf(root);
        bool open = template is not null || definingClassTemplates > 0 || definingRecordTemplates > 0 || definingInterfaceTemplates > 0;
        if (allArgs.Any(argument => MadeOfTypeParameter(argument, 0)) || open && allArgs.Any(HoldsDefinition))
            return open && allArgs.All(argument => argument.TypeKind == TypeKind.TypeParameter || HeldArgument(argument, 0))
                ? new InterfaceType(name) { TypeArguments = AllTypeArgumentsHnirOf(root, at) } : null;
        if (interfaceTemplateInstances.TryGetValue(root, out var known)) return known;
        interfaceTemplateInstances[root] = null;
        if (!InterfaceInstanceTaken(definition, root, at)) return null;
        var type = new InterfaceType(name) { TypeArguments = AllTypeArgumentsHnirOf(root, at) };
        interfaceTemplateInstances[root] = type;
        foreach (var argument in allArgs) TypeInfoGlobal(argument, at);
        return type;
    }

    /// <summary>Whether a closed generic interface instance is taken by its template (versus falling back to frontend specialization).</summary>
    bool InterfaceInstanceTaken(TypeSymbol definition, TypeSymbol root, SyntaxNode? at)
    {
        EnsureUnsupportedInterfacesScanned();
        if (unsupportedInterfaceInstances!.Contains(root) || compilation.SystemArrayInstances.Contains(root)) return false;
        var allParams = AllTypeParametersOf(definition);
        var allArgs = AllTypeArgumentsOf(root);
        if (allParams.Count != allArgs.Count) return false;
        foreach (var argument in allArgs)
            if (argument.TypeKind is TypeKind.Error or TypeKind.TypeParameter || argument.Name.Length == 0 || IsConstantRange(argument) || IsCSharp(argument)
                || argument.InferredAt is not null || MadeOfTypeParameter(argument, 0))
                return false;
        // If any non-generic method of the template has an InPlaceKind parameter of type parameter T, check argument compatibility.
        for (int i = 0; i < allParams.Count && i < allArgs.Count; i++)
        {
            var tp = allParams[i];
            bool inPlace = TypeRelations.InterfaceMembers(definition).OfType<RoutineSymbol>()
                .Any(m => m.Arity == 0 && m.Parameters.Any(p => InPlaceKind(p) && p.Type == tp));
            if (!inPlace) continue;
            var arg = allArgs[i];
            var argRoot = TypeRelations.Root(arg);
            if (argRoot.TypeKind == TypeKind.Interface && !IsComInterface(arg)) return false;
            if (argRoot.TypeKind is TypeKind.Record or TypeKind.Array && Lower(arg, at) is StructType hooked && StructHasValueHooks(hooked) && !RuleAgrees(arg))
                return false;
        }
        // If parent is open (e.g. IReadWrite<T> = interface(IGetter<T>)), the closed parent must also be its template's instance.
        if (InterfaceParent(definition) is { } parent && Open(parent)
            && (InterfaceParent(root) is not { } closedParent || InterfaceTemplateInstance(closedParent, at) is null))
            return false;
        // Any open template interface/class/record referenced in method signatures must also be its template's instance at root's args.
        var defMembers = TypeRelations.InterfaceMembers(definition).OfType<RoutineSymbol>().Where(m => m.Arity == 0).ToList();
        var instMembers = TypeRelations.InterfaceMembers(root).OfType<RoutineSymbol>().Where(m => m.Arity == 0).ToList();
        for (int m = 0; m < defMembers.Count && m < instMembers.Count; m++)
        {
            if (defMembers[m].ReturnType is { } dr && instMembers[m].ReturnType is { } ir && !InterfaceMemberFits(dr, ir, at)) return false;
            for (int p = 0; p < defMembers[m].Parameters.Count && p < instMembers[m].Parameters.Count; p++)
                if (defMembers[m].Parameters[p].Type is { } dp && instMembers[m].Parameters[p].Type is { } ip && !InterfaceMemberFits(dp, ip, at)) return false;
        }
        return true;
    }

    /// <summary>Checks that an open template type appearing in a generic interface method signature stays a template at closed arguments.</summary>
    bool InterfaceMemberFits(TypeSymbol defType, TypeSymbol instType, SyntaxNode? at)
    {
        if (!Open(defType)) return true;
        if (defType.TypeKind == TypeKind.TypeParameter || MadeElement(defType) is not null || TemplateProcedural(defType)) return true;
        var defRoot = TypeRelations.Root(defType);
        var instRoot = TypeRelations.Root(instType);
        if (defRoot.TypeKind == TypeKind.Interface) return InterfaceTemplateInstance(instRoot, at) is not null;
        if (defRoot.TypeKind == TypeKind.Class) return ClassTemplateInstance(ClassRoot(instRoot), at) is not null;
        if (defRoot.TypeKind == TypeKind.Record) return RecordTemplateInstance(instRoot, at) is not null;
        return false;
    }

    /// <summary>
    /// If routine is a non-generic method of a template generic interface (or its instance), returns the definition's method
    /// symbol (whose function is owned by the template interface); null otherwise.
    /// </summary>
    RoutineSymbol? InterfaceTemplateMethod(RoutineSymbol routine)
    {
        if (routine.Arity > 0 || routine.TypeArguments.Count > 0 || InterfaceOwner(routine) is not { } owner) return null;
        var root = TypeRelations.Root(owner);
        if (CanonicalDefinitionOf(root) is not { } definition || InterfaceTemplateInstance(root, null) is null) return null;
        var original = OriginalOf(routine);
        return original.Container == definition ? original : null;
    }

    /// <summary>
    /// Substitutes a template interface's type parameters in a signature's parameters and return type, when building a thunk for
    /// a constructed template interface (FinishInterfaces, FinishDelegation).
    /// </summary>
    (ImmutableArray<Parameter> Parameters, HType Return) InterfaceThunkSignature(string methodKey, string methodName, ImmutableArray<HType> ifaceArgs,
        ImmutableArray<TypeParameterDef> methodTypeParameters)
    {
        if (interfaceMethods.TryGetValue(methodKey, out var exact)) return (exact.Parameters, exact.Return);
        var sig = interfaceMethods[methodName];
        if (ifaceArgs.IsEmpty && methodTypeParameters.IsEmpty) return (sig.Parameters, sig.Return);
        var map = new Dictionary<string, HType>(StringComparer.Ordinal);
        if (!ifaceArgs.IsEmpty && sig.Owner is { } ownerName && interfaceTemplateDefs.TryGetValue(ownerName, out var def))
            for (int i = 0; i < def.TypeParameters.Length && i < ifaceArgs.Length; i++)
                map[def.TypeParameters[i].Name] = ifaceArgs[i];
        if (!methodTypeParameters.IsEmpty)
            for (int i = 0; i < sig.TypeParameters.Length && i < methodTypeParameters.Length; i++)
                map[sig.TypeParameters[i].Name] = new TypeParameterType(methodTypeParameters[i].Name);
        if (map.Count == 0) return (sig.Parameters, sig.Return);
        var parameters = ImmutableArray.CreateRange(sig.Parameters.Select(p => p with { Type = Generic.Substitute(p.Type, map) }));
        return (parameters, Generic.Substitute(sig.Return, map));
    }

    // ----- Open template generic interfaces held inside templates (generic routines, generic classes, generic records) -----

    /// <summary>Whether a type is an open template generic interface usable inside a template routine/method.</summary>
    bool TemplateInterfaceValueType(TypeSymbol type, RoutineSymbol definition)
    {
        var root = TypeRelations.Root(type);
        if (root.TypeKind != TypeKind.Interface || CanonicalDefinitionOf(root) is not { } generic) return false;
        var args = AllTypeArgumentsOf(root);
        if (!args.Any(Open)) return false;
        var allowed = TemplateParametersOf(definition);
        if (!args.All(arg => arg.TypeKind == TypeKind.TypeParameter ? HasTypeParameter(allowed, arg) : HeldArgumentIn(arg, allowed, 0)))
            return false;
        return InterfaceTemplateName(generic) is not null;
    }

    /// <summary>Whether a generic class's field of an open template generic interface can be lowered in the template class.</summary>
    bool TemplateInterfaceField(TypeSymbol classDef, FieldSymbol field)
    {
        if (field.Type is not { } type) return false;
        var root = TypeRelations.Root(type);
        if (root.TypeKind != TypeKind.Interface || CanonicalDefinitionOf(root) is not { } generic) return false;
        var args = AllTypeArgumentsOf(root);
        if (!args.Any(Open)) return false;
        var allParams = AllTypeParametersOf(classDef);
        if (!args.All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : HeldArgumentIn(arg, allParams, 0)))
            return false;
        return InterfaceTemplateName(generic) is not null;
    }

    /// <summary>Records an open template generic interface held by a template routine/method.</summary>
    void HoldInterface(RoutineSymbol definition, TypeSymbol held)
    {
        if (!interfacesHeldBy.TryGetValue(definition, out var list)) interfacesHeldBy[definition] = list = [];
        if (!list.Contains(held)) list.Add(held);
        if (ClassTemplateOwner(definition) is { } owner)
        {
            if (!interfacesHeld.TryGetValue(owner, out var ownerList)) interfacesHeld[owner] = ownerList = [];
            if (!ownerList.Contains(held)) ownerList.Add(held);
        }
    }

    void InterfacesHeldTaken(RoutineSymbol definition, RoutineSymbol method, bool open)
    {
        if (open) interfacesHeldOpen.Add(definition);
        else if (interfacesHeldOpen.Contains(method)) interfacesHeldOpen.Add(definition);
        foreach (var held in interfacesHeldBy.GetValueOrDefault(method) ?? []) HoldInterface(definition, held);
    }

    void ForgetInterfacesHeld(RoutineSymbol definition)
    {
        interfacesHeldBy.Remove(definition);
        interfacesHeldOpen.Remove(definition);
    }

    /// <summary>Verifies that every open template generic interface held by a template fits at the instance's type arguments.</summary>
    bool InterfaceUsesFit(RoutineSymbol definition, RoutineSymbol instance)
    {
        var owner = ClassTemplateOwner(definition);
        var held = owner is not null && interfacesHeldOpen.Contains(definition)
            ? interfacesHeld.GetValueOrDefault(owner)
            : interfacesHeldBy.GetValueOrDefault(definition);
        if (held is not { Count: > 0 }) return true;
        var parameters = TemplateParametersOf(definition);
        var arguments = InstanceArgumentsOf(instance);
        if (arguments.Any(Open)) return true;
        if (compilation.Specializer is not { } binder || arguments.Count < parameters.Count) return false;
        var map = TemplateSubstitutionMap(definition, parameters, arguments);
        foreach (var type in held.ToList())
            if (binder.InstancesIn(InstancesUnitOf(instance), () => binder.Substitute(type, map)) is not { } closed
                || InterfaceTemplateInstance(TypeRelations.Root(closed), null) is null)
                return false;
        return true;
    }

    /// <summary>Whether an expression of an open template generic interface is used in a way a template lowers.</summary>
    bool TemplateInterfaceValue(ExpressionSyntax expression, TypeSymbol type, RoutineSymbol definition)
    {
        var value = WithoutParentheses(expression);
        var context = ContextOf(expression);
        bool place = IsTemplatePlace(value);
        bool made = place
            || value is InvocationExpressionSyntax call && NamedSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.None }
            || value is not InvocationExpressionSyntax && NamedSymbol(value) is RoutineSymbol { Intrinsic: Intrinsic.None }
            || value is BinaryExpressionSyntax { SecondOperatorToken: null } asCast && asCast.OperatorToken.Text.Equals("as", StringComparison.OrdinalIgnoreCase)
            || value is InvocationExpressionSyntax { Arguments.Arguments: [var castArg] } ifaceCast && compilation.GetSymbol(ifaceCast.Expression) is TypeSymbol
                && (compilation.GetConstantValue(castArg.Expression) is NilValue
                    || compilation.GetType(castArg.Expression) is { } fromType && (IsClassType(fromType) || IsInterfaceType(fromType)));
        if (!made) return false;
        switch (context)
        {
            case AssignmentStatementSyntax:
                return true;
            case InlineVarStatementSyntax inlineVar:
                return inlineVar.Value is { } initVal && WithoutParentheses(initVal) == value;
            case InlineConstStatementSyntax inlineConst:
                return WithoutParentheses(inlineConst.Value) == value;
            case ExpressionStatementSyntax:
                return !place;
            case MemberAccessExpressionSyntax member:
                return WithoutParentheses(member.Expression) == value;
            case BinaryExpressionSyntax { SecondOperatorToken: null } binary:
                var op = binary.OperatorToken.Text.ToLowerInvariant();
                if (op is "=" or "<>")
                {
                    var other = WithoutParentheses(binary.Left) == value ? binary.Right : binary.Left;
                    return compilation.GetConstantValue(other) is NilValue || compilation.GetType(other) is { } otherType && IsInterfaceType(otherType);
                }
                return op == "as" && WithoutParentheses(binary.Left) == value
                    && compilation.GetSymbol(binary.Right) is TypeSymbol target && IsInterfaceType(target)
                    && (!Open(target) || TemplateInterfaceValueType(target, definition));
            case ArgumentSyntax { Parent: var list } when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                int index = invocation.Arguments.Arguments.ToList().FindIndex(argument => argument.Expression == expression);
                return NamedSymbol(invocation.Expression) switch
                {
                    RoutineSymbol { Intrinsic: Intrinsic.Exit or Intrinsic.Assigned } => true,
                    RoutineSymbol { Intrinsic: Intrinsic.None } routine when index >= 0 && index < routine.Parameters.Count
                        => routine.Parameters[index] is { Type: { } parameterType } parameter
                            && (parameterType == type || TypeRelations.SameType(parameterType, type)
                                || IsInterfaceType(parameterType) && (!Open(parameterType) || TemplateInterfaceValueType(parameterType, definition))
                                    && parameter.Modifier is ParameterModifier.Value or ParameterModifier.Const),
                    _ => false,
                };
            default:
                return false;
        }
    }

    /// <summary>Whether an expression is a call to a template interface method (or generic interface method template) returning a type parameter.</summary>
    bool InterfaceMethodResult(ExpressionSyntax value)
    {
        var routine = (value is InvocationExpressionSyntax call ? NamedSymbol(call.Expression) : NamedSymbol(value)) as RoutineSymbol;
        if (routine is not { Intrinsic: Intrinsic.None } || InterfaceOwner(routine) is null) return false;
        if (routine.TypeArguments.Count > 0)
            return GenericOf(routine) is { } generic && IsGenericInterfaceMethodTemplate(generic);
        return InterfaceTemplateMethod(routine) is not null;
    }

    // ----- Section 2: Generic Virtual Methods as HNIR Templates -----

    /// <summary>The root definition of a virtual method's override chain, crossing generic class instantiations via OriginalOf.</summary>
    static RoutineSymbol VirtualRootOf(RoutineSymbol method)
    {
        method = OriginalOf(method);
        for (int guard = 0; guard < 256 && Overridden(method) is { } overridden; guard++)
            method = OriginalOf(overridden);
        return method;
    }

    /// <summary>Every generic virtual method definition in the compilation sharing a given virtual root.</summary>
    List<RoutineSymbol> GenericVirtualFamily(RoutineSymbol root)
    {
        if (genericVirtualFamilies is null)
        {
            genericVirtualFamilies = new Dictionary<RoutineSymbol, List<RoutineSymbol>>(ReferenceEqualityComparer.Instance);
            var seen = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
            var pending = new Stack<TypeSymbol>();
            foreach (var unit in compilation.InitializationOrder)
                if (unit.CSharpLibrary is null)
                    foreach (var symbol in unit.Interface.Symbols.Concat(unit.Implementation.Symbols))
                        if (symbol is TypeSymbol declared) pending.Push(declared);
            while (pending.Count > 0)
            {
                var type = pending.Pop();
                if (!seen.Add(type)) continue;
                foreach (var member in type.Members?.Symbols ?? [])
                    if (member is TypeSymbol nested) pending.Push(nested);
                if (type.TypeKind != TypeKind.Class || type.GenericDefinition is not null) continue;
                foreach (var symbol in type.Members?.Symbols ?? [])
                    if (symbol is RoutineSymbol { Arity: > 0, TypeArguments.Count: 0 } method && method.Container == type && IsVirtualMethod(method))
                    {
                        var r = VirtualRootOf(method);
                        if (!genericVirtualFamilies.TryGetValue(r, out var list)) genericVirtualFamilies[r] = list = [];
                        if (!list.Contains(method)) list.Add(method);
                    }
            }
        }
        return genericVirtualFamilies.TryGetValue(root, out var family) ? family : [root];
    }

    /// <summary>
    /// Whether a generic virtual method (and its entire override family) lowers once as an HNIR generic virtual method template.
    /// </summary>
    bool IsGenericVirtualTemplate(RoutineSymbol method)
    {
        var def = OriginalOf(method);
        if (def.TypeParameters.Count == 0 || !IsVirtualMethod(def) || def.IsClassMethod)
            return false;
        var root = VirtualRootOf(def);
        if (!genericVirtualChecked.Add(root)) return true;
        try
        {
            foreach (var member in GenericVirtualFamily(root))
            {
                if (member.IsClassMethod) return false;
                if (member.Container is TypeSymbol cls && CanonicalDefinitionOf(cls) == cls && ClassTemplateName(cls) is null) return false;
                if (!IsTemplate(member)) return false;
            }
            return true;
        }
        finally
        {
            genericVirtualChecked.Remove(root);
        }
    }

    /// <summary>
    /// Whether an instantiation of a generic virtual method fits every override in its family (so all overrides share the
    /// specialized VMT slot); if any override cannot take the arguments as a template, this specific instantiation falls back
    /// to frontend GenericVirtual on a separate VMT slot.
    /// </summary>
    bool GenericVirtualInstanceFits(RoutineSymbol generic, RoutineSymbol instance)
    {
        var root = VirtualRootOf(generic);
        foreach (var member in GenericVirtualFamily(root))
            if (!MethodArgumentsFit(member, instance.TypeArguments, instance))
                return false;
        return true;
    }

    /// <summary>Checks whether a list of method type arguments fits the method's own type parameters (after any owner class params).</summary>
    bool MethodArgumentsFit(RoutineSymbol definition, IReadOnlyList<TypeSymbol> methodArgs, RoutineSymbol sourceInstance)
    {
        var owner = ClassTemplateOwner(definition);
        if (owner is null)
        {
            // Non-generic class method: check directly via InstanceFits (constructing arguments if needed).
            if (sourceInstance.TypeArguments.Count == definition.TypeParameters.Count && ClassMethodHolder(sourceInstance) is null)
                return InstanceFits(definition, sourceInstance);
        }
        int offset = owner is not null ? AllTypeParametersOf(owner).Count : 0;
        var parameters = TemplateParametersOf(definition);
        if (informedParameters.TryGetValue(definition, out var informed) && informed.Count > 0)
            for (int i = 0; i < methodArgs.Count && offset + i < parameters.Count; i++)
                if (informed.Contains(parameters[offset + i].Name) && IsConstantRange(methodArgs[i])) return false;
        if (objectParameters.TryGetValue(definition, out var objects) && objects.Count > 0)
            for (int i = 0; i < methodArgs.Count && offset + i < parameters.Count; i++)
                if (objects.Contains(parameters[offset + i].Name) && methodArgs[i].TypeKind != TypeKind.TypeParameter
                    && !(IsClassType(methodArgs[i]) && TypeRelations.DescendsFrom(TypeRelations.Root(methodArgs[i]), TypeRelations.Root(ObjectType))))
                    return false;
        if (madeParameters.TryGetValue(definition, out var made) && made.Count > 0)
            for (int i = 0; i < methodArgs.Count && offset + i < parameters.Count; i++)
                if (made.Contains(parameters[offset + i].Name) && !PlainArgument(methodArgs[i])) return false;
        if (codedParameters.TryGetValue(definition, out var coded) && coded.Count > 0)
            for (int i = 0; i < methodArgs.Count && offset + i < parameters.Count; i++)
                if (coded.Contains(parameters[offset + i].Name) && !RuleAgrees(methodArgs[i])) return false;
        if (valuedParameters.TryGetValue(definition, out var valued) && valued.Count > 0)
            for (int i = 0; i < methodArgs.Count && offset + i < parameters.Count; i++)
                if (valued.Contains(parameters[offset + i].Name) && !TemplateArgument(definition, parameters[offset + i], methodArgs[i]))
                    return false;
        return true;
    }

    // ----- Section 3: Generic Interface Methods as HNIR Templates -----

    /// <summary>Every class definition in the compilation that lists an interface (by definition) or a descendant of it.</summary>
    List<(TypeSymbol Lister, TypeSymbol Listed, TypeSymbol Declaring)> GenericInterfaceImplementers(TypeSymbol interfaceDef)
    {
        if (genericInterfaceImplementers is null)
        {
            genericInterfaceImplementers = new Dictionary<TypeSymbol, List<(TypeSymbol, TypeSymbol, TypeSymbol)>>(ReferenceEqualityComparer.Instance);
            var seen = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
            var pending = new Stack<TypeSymbol>();
            foreach (var unit in compilation.InitializationOrder)
                if (unit.CSharpLibrary is null)
                    foreach (var symbol in unit.Interface.Symbols.Concat(unit.Implementation.Symbols))
                        if (symbol is TypeSymbol declared) pending.Push(declared);
            while (pending.Count > 0)
            {
                var type = pending.Pop();
                if (!seen.Add(type)) continue;
                foreach (var member in type.Members?.Symbols ?? [])
                    if (member is TypeSymbol nested) pending.Push(nested);
                if (type.TypeKind != TypeKind.Class || type.GenericDefinition is not null || type.Interfaces.Count == 0) continue;
                foreach (var listed in type.Interfaces.Select(TypeRelations.Root))
                {
                    int iGuard = 0;
                    for (TypeSymbol? declaring = listed; declaring is not null && iGuard++ < 256; declaring = InterfaceParent(declaring))
                    {
                        var key = declaring.GenericDefinition ?? declaring;
                        if (!genericInterfaceImplementers.TryGetValue(key, out var list)) genericInterfaceImplementers[key] = list = [];
                        if (!list.Any(e => e.Lister == type && e.Listed == listed && e.Declaring == declaring))
                            list.Add((type, listed, declaring));
                    }
                }
            }
        }
        return genericInterfaceImplementers.TryGetValue(interfaceDef, out var found) ? found : [];
    }

    /// <summary>
    /// Whether a generic method declared on an interface lowers once as an HNIR generic interface method template (an abstract
    /// FunctionKind.Virtual owned by the interface, outside InterfaceDef.Methods).
    /// </summary>
    bool IsGenericInterfaceMethodTemplate(RoutineSymbol method)
    {
        var def = OriginalOf(method);
        if (def.TypeParameters.Count == 0 || InterfaceOwner(def) is not { } owner) return false;
        owner = TypeRelations.Root(owner);
        var ownerDef = CanonicalDefinitionOf(owner) ?? owner;
        if (IsComInterface(ownerDef) || TypeLayout.IsDispinterface(ownerDef) || IsCSharp(ownerDef) || IsReferenceType(ownerDef))
            return false;
        if (AllTypeParametersOf(ownerDef).Count > 0 && InterfaceTemplateName(ownerDef) is null) return false;
        if (def.TypeParameters.Any(p => !ConstraintsClosed(p) || p.Constraints.HasFlag(TypeConstraints.Constructor)))
            return false;
        if (!GenericInterfaceMethodSignatureOk(ownerDef, def)) return false;
        if (!genericInterfaceMethodChecked.Add(def)) return true;
        try
        {
            foreach (var (lister, listed, declaring) in GenericInterfaceImplementers(ownerDef))
            {
                if (FindImplementsProperty(lister, listed) is not null) return false;
                if (CanonicalDefinitionOf(lister) == lister && ClassTemplateName(lister) is null) return false;
                var declaringMethod = MemberOf(declaring, def) as RoutineSymbol ?? def;
                if (ImplementingMethod(lister, listed, declaring, declaringMethod) is not { Arity: > 0 } impl || impl.Arity != def.Arity)
                    return false;
                var implDef = OriginalOf(impl);
                if (!TypeRelations.SameSignature(impl, declaringMethod)) return false;
                if (IsVirtualMethod(implDef) ? !IsGenericVirtualTemplate(implDef) : !IsTemplate(implDef))
                    return false;
            }
            return true;
        }
        finally
        {
            genericInterfaceMethodChecked.Remove(def);
        }
    }

    /// <summary>Whether a generic interface method's signature types can be lowered in template mode.</summary>
    bool GenericInterfaceMethodSignatureOk(TypeSymbol ownerDef, RoutineSymbol def)
    {
        bool Ok(TypeSymbol? type)
        {
            if (type is null || !Open(type)) return true;
            if (type.TypeKind == TypeKind.TypeParameter)
                return def.TypeParameters.Contains(type) || ownerDef.TypeParameters.Contains(type);
            if (MadeElement(type) is { } elem)
                return def.TypeParameters.Contains(elem) || ownerDef.TypeParameters.Contains(elem);
            if (TemplateProcedural(type))
                return type.TypeArguments.All(a => !Open(a) || a.TypeKind == TypeKind.TypeParameter && (def.TypeParameters.Contains(a) || ownerDef.TypeParameters.Contains(a)));
            return false;
        }
        if (!Ok(def.ReturnType)) return false;
        foreach (var p in def.Parameters)
            if (!Ok(p.Type)) return false;
        return true;
    }

    /// <summary>Whether a specific call to a generic interface method fits every implementing class as a template.</summary>
    bool GenericInterfaceInstanceFits(RoutineSymbol generic, RoutineSymbol instance)
    {
        var def = OriginalOf(generic);
        var owner = TypeRelations.Root(InterfaceOwner(instance)!);
        var ownerDef = owner.GenericDefinition ?? owner;
        if (ownerDef.TypeParameters.Count > 0 && InterfaceTemplateInstance(owner, null) is null) return false;
        // Reject non-COM Native Pascal interface arguments to InPlaceKind method parameters (matching CountedArgument).
        for (int i = 0; i < def.TypeParameters.Count && i < instance.TypeArguments.Count; i++)
        {
            var tp = def.TypeParameters[i];
            bool inPlace = def.Parameters.Any(p => InPlaceKind(p) && p.Type == tp);
            if (!inPlace) continue;
            var arg = instance.TypeArguments[i];
            if (arg.TypeKind == TypeKind.TypeParameter) continue;
            var argRoot = TypeRelations.Root(arg);
            if (argRoot.TypeKind == TypeKind.Interface && !IsComInterface(arg)) return false;
            if (argRoot.TypeKind is TypeKind.Record or TypeKind.Array && Lower(arg, null) is StructType hooked && StructHasValueHooks(hooked) && !RuleAgrees(arg))
                return false;
        }
        foreach (var (lister, listed, declaring) in GenericInterfaceImplementers(ownerDef))
        {
            var declaringMethod = MemberOf(declaring, def) as RoutineSymbol ?? def;
            if (ImplementingMethod(lister, listed, declaring, declaringMethod) is not { } impl) return false;
            var implDef = OriginalOf(impl);
            if (IsVirtualMethod(implDef))
            {
                if (!GenericVirtualInstanceFits(implDef, instance)) return false;
            }
            else if (!MethodArgumentsFit(implDef, instance.TypeArguments, instance))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Emits a generic interface method's abstract FunctionKind.Virtual template on its interface (outside InterfaceDef.Methods)
    /// and wires implementations for every class already lowered.
    /// </summary>
    string EmitGenericInterfaceMethodTemplate(RoutineSymbol def)
    {
        if (functionNames.TryGetValue(def, out var existing)) return existing;
        var owner = TypeRelations.Root(InterfaceOwner(def)!);
        var ownerDef = owner.GenericDefinition ?? owner;
        definingInterfaceTemplates++;
        string name;
        try
        {
            var ownerType = InterfaceTypeOf(ownerDef, def.Declaration);
            var methodTypeParams = ImmutableArray.CreateRange(def.TypeParameters.Select(p => TypeParameterDefOf(p, p.Declaration ?? def.Declaration)));
            var allMethodParams = AllTypeParametersOf(ownerDef).Concat(def.TypeParameters);
            name = ModuleName(def, "<" + string.Join(",", allMethodParams.Select(p => p.Name)) + ">");
            functionNames[def] = name;
            var function = FromLibrary(ownerDef) && ownerDef.Unit!.Library!.Code.Functions.FirstOrDefault(f => f.Name == name) is { } libMethod
                ? libMethod
                : InterfaceSignature(def, name, ownerType, inPlaceTemplate: true, typeParameters: methodTypeParams);
            functions.Add(function);
            interfaceMethods[name] = function;
        }
        finally
        {
            definingInterfaceTemplates--;
        }
        emittedGenericInterfaceMethods.Add(def);
        foreach (var lowered in classNames.Keys.ToList())
            ImplementGenericInterfaceMethodTemplate(lowered, def);
        return name;
    }

    /// <summary>Wires a class's Implementation entry for an emitted generic interface method template.</summary>
    void ImplementGenericInterfaceMethodTemplate(TypeSymbol cls, RoutineSymbol def)
    {
        // A closed instance of a template class inherits the implementation from the template class itself.
        if (CanonicalDefinitionOf(cls) is { } clsDef && !ReferenceEquals(cls, clsDef) && classTemplates.GetValueOrDefault(clsDef) is not null) return;
        if (!classNames.TryGetValue(cls, out var className) || libraryTemplateClasses.Contains(className)) return;
        var owner = TypeRelations.Root(InterfaceOwner(def)!);
        var ownerDef = CanonicalDefinitionOf(owner) ?? owner;
        bool openClass = ReferenceEquals(CanonicalDefinitionOf(cls), cls);
        if (openClass) definingClassTemplates++;
        try
        {
            var done = new HashSet<string>(StringComparer.Ordinal);
            int cGuard = 0;
            for (var lister = cls; lister is not null && cGuard++ < 256; lister = lister.BaseType is { } anc ? TypeRelations.Root(anc) : null)
                foreach (var listed in lister.Interfaces.Select(TypeRelations.Root))
                {
                    int iGuard = 0;
                    for (TypeSymbol? declaring = listed; declaring is not null && iGuard++ < 256; declaring = InterfaceParent(declaring))
                    {
                        if ((declaring.GenericDefinition ?? declaring) != ownerDef) continue;
                        var declaringType = InterfaceTypeOf(declaring, cls.Declaration);
                        var ifaceArgs = declaringType.TypeArguments;
                        var methodName = functionNames[def];
                        var key = ifaceArgs.IsEmpty ? methodName : methodName + Generic.Display(ifaceArgs);
                        if (!done.Add(key)) continue;
                        var declaringMethod = MemberOf(declaring, def) as RoutineSymbol ?? def;
                        if (ImplementingMethod(lister, listed, declaring, declaringMethod) is not { Arity: > 0 } impl) continue;
                        var methodTypeParams = ImmutableArray.CreateRange(def.TypeParameters.Select(p => TypeParameterDefOf(p, p.Declaration ?? def.Declaration)));
                        var implFunc = ImplementingFunction(cls, impl, declaringMethod, key, ifaceArgs, methodTypeParams);
                        if (!lateImplementations.TryGetValue(className, out var list)) lateImplementations[className] = list = [];
                        if (!list.Any(i => i.InterfaceMethod == methodName && i.InterfaceTypeArguments.SequenceEqual(ifaceArgs)))
                            list.Add(new Implementation(methodName, implFunc) { InterfaceTypeArguments = ifaceArgs });
                    }
                }
        }
        finally
        {
            if (openClass) definingClassTemplates--;
        }
    }
}
