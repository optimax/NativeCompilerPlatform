// Interface delegation and queries (TO-DO-PAS "Native Pascal: Interface Delegation and Weak References"). A property
// marked implements gives the interfaces it names, which its class lists, as Delphi's does. A property of an interface
// type is the reference itself: the object as one of those interfaces is the property's value (Coerce, its getter in ClassDef.Delegations),
// which counts and calls the delegate's object; the HNIR class does not implement the interface. A property of a class
// type: the class implements the interface (ClassDef.Interfaces), each method by the class's own where it has one (its
// resolution clause for the interface, or the method of the name and parameters from it up), else by an instance function
// of its own ($deleg.Class.Property.Method) that calls the delegate's method of the name and parameters, found from the
// property's class up, as dcc64 37.0 takes them (Lowerer.Interfaces.cs' ImplementationsOf); the reference is to the class's object,
// whose IInterface methods are the class's where it lists IInterface, so that a TAggregatedObject's counting, which
// counts its controller, never calls itself. HNIR's GetInterface finds an interface from the nearest class that lists it, as
// Delphi's GetInterface does, a delegated one too, and `as` with an interface that has a GUID asks the QueryInterface of
// the interface's or the object's IInterface, so that a delegate's or a controller's answer is the one taken; `is` with
// an interface is E2015, as dcc64 37.0's.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>An interface a class lists and delegates to a property (implements): by a property of a class type or of an interface type.</summary>
    sealed record Delegation(PropertySymbol Property, TypeSymbol Interface, bool ByClass);
    sealed record DelegateThunk(string Name, string Owner, PropertySymbol Property, string Target, bool Virtual,
        string MethodKey, string MethodName, ImmutableArray<HType> InterfaceTypeArguments, ImmutableArray<HType> TypeArguments);

    readonly Dictionary<TypeSymbol, List<Delegation>> delegations = [];
    /// <summary>
    /// The delegating thunks to write once every function is lowered: their name, the class, the property, the method called and
    /// whether virtually, the interface method key, its definition function name, the interface's type arguments, and the type
    /// arguments its call names where the method's function is a template's.
    /// </summary>
    readonly List<DelegateThunk> delegateThunks = [];
    readonly HashSet<string> queryNames = new(StringComparer.Ordinal);

    /// <summary>A class's own implements properties, each with an interface it names, one the class lists.</summary>
    List<Delegation> DelegationsOf(TypeSymbol root, SyntaxNode? at)
    {
        if (delegations.TryGetValue(root, out var known)) return known;
        var found = new List<Delegation>();
        delegations[root] = found;
        foreach (var symbol in root.Members?.Symbols ?? [])
        {
            if (symbol is not PropertySymbol property || property.Declaration is not PropertyDeclarationSyntax declaration) continue;
            foreach (var specifier in declaration.Specifiers)
            {
                if (!specifier.Keyword.Text.Equals("implements", StringComparison.OrdinalIgnoreCase)) continue;
                bool byClass = IsClassType(property.Type);
                if (!byClass && !IsInterfaceType(property.Type) || property.Parameters.Count > 0 || property.IsClassProperty
                    || property.Reader is not (FieldSymbol { IsClassVar: false } or RoutineSymbol { Parameters.Count: 0 }))
                {
                    Refuse(declaration, "implements by a property that is not an object's, of an interface or a class type, read by a field or a method");
                    continue;
                }
                // The getter, lowered now: the delegating functions are written after every other.
                if (property.Reader is RoutineSymbol reader) FunctionOf(reader);
                foreach (var value in specifier.Values)
                {
                    var listed = ResolveImplementsTarget(root, value);
                    if (listed is null)
                        Refuse(value, "implements of an interface its class does not list");
                    else if (!byClass && !DescendsFrom(TypeRelations.Root(property.Type!), InterfaceTypeOf(listed, value)))
                        Refuse(value, "implements by a property of an interface that is not the one it names or a descendant of it");
                    else
                    {
                        if (!byClass && IsComInterface(property.Type) && !IsComInterface(listed))
                        {
                            SystemFunction("_ComObjectReference");
                            InterfaceOf(SystemTypeSymbol("_IComUnknown"), value);
                            ComIInterface();
                        }
                        found.Add(new Delegation(property, listed, byClass));
                    }
                }
            }
        }
        return found;
    }

    /// <summary>Whether an interface is the HNIR interface type or descends from it.</summary>
    bool DescendsFrom(TypeSymbol type, InterfaceType target)
    {
        for (var current = TypeRelations.Root(type); current is not null; current = current.BaseType is { } parent ? TypeRelations.Root(parent) : null)
            if (InterfaceTypeOf(current, null) == target) return true;
        return false;
    }

    /// <summary>The property of a class type that a class-type delegation calls the methods of.</summary>
    static TypeSymbol DelegateClass(Delegation delegation) => TypeRelations.Root(delegation.Property.Type!);

    /// <summary>
    /// A property's value read from an object for delegation: its field, or its getter called on the object, a generic class's
    /// template's with the class's type arguments, its own type parameters in its template class (Lowerer.ClassTemplates.cs; TO-DO-PAS
    /// "Native Pascal: Generic Classes as Templates, Step 3: Interfaces").
    /// </summary>
    Expr DelegateValue(PropertySymbol property, Expr instance, SyntaxNode? at)
    {
        switch (property.Reader)
        {
            case FieldSymbol field when ClassOwner(field) is { } owner:
                // In its region of bytes where it has one (Lowerer.ClassLayouts.cs).
                return ClassFieldOf(instance, owner, field, at);
            case RoutineSymbol reader:
                var typeArguments = ClassTemplateOwner(reader) is { } templateOwner ? OwnTypeArguments(templateOwner) : TemplateArgumentsOf(reader, at);
                return IsVirtualMethod(reader) ? new VirtualCall(FunctionOf(reader), [instance]) { TypeArguments = typeArguments }
                    : new H.Call(FunctionOf(reader), [instance]) { TypeArguments = typeArguments };
            default:
                throw new InvalidOperationException("a delegating property without a reader");
        }
    }

    /// <summary>
    /// The interface-type delegation an object of a class converts to an interface by, the nearest class that lists it
    /// deciding (the interface itself first, then one descending from it); null where the class implements it itself.
    /// </summary>
    Delegation? DelegatedTo(TypeSymbol type, InterfaceType target, SyntaxNode? at)
    {
        foreach (bool exact in (bool[])[true, false])
            for (var lister = TypeRelations.Root(type); lister is not null; lister = lister.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
                foreach (var listed in lister.Interfaces.Select(TypeRelations.Root))
                {
                    if (exact ? InterfaceTypeOf(listed, at) != target : !DescendsFrom(listed, target)) continue;
                    return DelegationsOf(lister, at).FirstOrDefault(d => d.Interface == listed) is { ByClass: false } delegation ? delegation : null;
                }
        return null;
    }

    /// <summary>
    /// The interface of the type where a class lists it itself, as a query by GUID finds it: Delphi's GetInterface finds the
    /// interfaces a class lists, not their ancestors, which only a conversion gives.
    /// </summary>
    TypeSymbol? ListingOf(TypeSymbol lister, InterfaceType target) =>
        lister.Interfaces.Select(TypeRelations.Root).FirstOrDefault(i => InterfaceTypeOf(i, null) == target);

    /// <summary>
    /// The function by which a class implements an interface's method through a property of a class type: the delegate's method called
    /// on the property's value, a generic class's template's instance's with its type arguments; owned by the class, a template class
    /// too, whose instance the platform's pass makes with each instance of it (TO-DO-PAS "Native Pascal: Generic Classes as Templates,
    /// Step 3: Interfaces").
    /// </summary>
    string DelegateFunction(TypeSymbol lister, Delegation delegation, RoutineSymbol implementing, RoutineSymbol method, string? key = null,
        ImmutableArray<HType> ifaceArgs = default)
    {
        var methodName = FunctionOf(method);
        var methodKey = key ?? methodName;
        var ifaceArgsNorm = ifaceArgs.IsDefault ? ImmutableArray<HType>.Empty : ifaceArgs;
        if (comDynamicArrayMethods.Contains(methodName))
        {
            Refuse(implementing.Declaration, "a class implementing a COM method with a dynamic array parameter");
            return FunctionOf(implementing);
        }
        var owner = ClassOf(lister, null);
        var name = "$deleg." + owner + "." + delegation.Property.Name + "." + methodKey;
        if (thunkNames.Add(name))
            delegateThunks.Add(new DelegateThunk(name, owner, delegation.Property, FunctionOf(implementing), IsVirtualMethod(implementing), methodKey, methodName, ifaceArgsNorm,
                TemplateArgumentsOf(implementing, implementing.Declaration)));
        return name;
    }

    /// <summary>The delegating functions, once every function is lowered: the delegate's method called on the property's value with the interface method's parameters.</summary>
    void FinishDelegation()
    {
        var lowered = new Dictionary<string, Function>(StringComparer.Ordinal);
        foreach (var function in functions) lowered.TryAdd(function.Name, function);
        foreach (var t in delegateThunks)
        {
            var (sigParams, sigReturn) = InterfaceThunkSignature(t.MethodKey, t.MethodName, t.InterfaceTypeArguments, []);
            var parameters = sigParams.RemoveAt(0).Insert(0, new Parameter("Self", ThunkSelf(t.Owner)));
            var taken = lowered.TryGetValue(t.Target, out var targetFunction) ? targetFunction.Parameters : [];
            var forwarded = parameters.RemoveAt(0).Select((p, idx) =>
                idx + 1 < taken.Length && p.InPlaceWhereInMemory && !taken[idx + 1].InPlaceWhereInMemory && taken[idx + 1].ByRef
                    ? (Expr)new Deref(new H.AddressOf(new ParamRef(p.Name)))
                    : new ParamRef(p.Name)).ToImmutableArray();
            var arguments = forwarded.Insert(0, DelegateValue(t.Property, new ParamRef("Self"), null));
            Expr call = t.Virtual ? new VirtualCall(t.Target, arguments) { TypeArguments = t.TypeArguments } : new H.Call(t.Target, arguments) { TypeArguments = t.TypeArguments };
            var body = sigReturn == HType.Void ? H.Block.Of(new ExprStmt(call)) : H.Block.Of(new Return(call));
            functions.Add(new Function(t.Name, FunctionKind.Instance, t.Owner, parameters, sigReturn, [], body));
        }
    }

    /// <summary>
    /// The interfaces with a GUID a class delegates to a property of an interface type (ClassDef.Delegations; Documents/architecture/
    /// object-model-v1-draft.md, sections 4.2 and 4.7), in its order, each with its getter $implements.&lt;class&gt;.&lt;interface&gt;(instance,
    /// obj), written here: the property's value, as the interface, stored where obj points as an assignment to an interface variable
    /// stores it, and whether it is not nil. GetInterface and Supports find the interface by it, true where the property is not nil,
    /// as Delphi's; an interface delegated to a property of a class type is the class's own (ClassDef.Interfaces), its table's methods
    /// the delegating functions.
    /// </summary>
    ImmutableArray<InterfaceDelegation> DelegationsFor(TypeSymbol root, string className)
    {
        var found = ImmutableArray.CreateBuilder<InterfaceDelegation>();
        var objectType = Lower(ObjectType, null);
        foreach (var delegation in DelegationsOf(root, null))
        {
            if (delegation.ByClass || GuidOf(delegation.Interface) is null) continue;
            var name = InterfaceOf(delegation.Interface, null);
            if (found.Any(d => d.Interface == name)) continue;
            var reference = new InterfaceType(name);
            var target = new Deref(new H.Convert(new ParamRef("obj"), new PointerType(reference)));
            var saved = current;
            current = new FunctionContext(null);
            var value = DelegateValue(delegation.Property, new ParamRef("instance"), null);
            var propertyType = Lower(delegation.Property.Type, null);
            if (propertyType != reference)
                value = propertyType is InterfaceType com && comNames.Contains(com.Name) && !comNames.Contains(name)
                    ? ComAsUnknown(value, com, delegation.Property.Declaration!)
                    : new H.Convert(value, reference);
            var locals = current.Locals.ToImmutableArray();
            current = saved;
            // A COM reference cannot convert to System.TObject (NCP0032); reading its pointer word at obj tests nil without counting it.
            Expr nonNull = comNames.Contains(name)
                ? new Binary(BinaryOp.Ne, new Deref(new H.Convert(new ParamRef("obj"), new PointerType(VoidPointer))), new H.Convert(NullConstant, VoidPointer))
                : new Binary(BinaryOp.Ne, new H.Convert(target, objectType), NullConstant);
            var getter = "$implements." + className + "." + name;
            // A template class's getter, a static function it owns, with its type parameters in scope, which the platform's pass makes
            // with each instance and names in its delegations (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 3: Interfaces").
            var self = ThunkSelf(className);
            functions.Add(new Function(getter, FunctionKind.Static, self.TypeArguments.IsEmpty ? null : className,
                [new Parameter("instance", self), new Parameter("obj", BytePointer)], HType.Bool,
                locals, H.Block.Of(new Assign(target, value), new Return(nonNull))));
            found.Add(new InterfaceDelegation(name, getter));
        }
        return found.ToImmutable();
    }

    /// <summary>The GUID of an interface of the name; null for one without.</summary>
    Guid? GuidOf(string interfaceName)
    {
        foreach (var (named, guid) in guids.Concat(comGuids))
            if (named == interfaceName) return guid;
        return null;
    }

    /// <summary>
    /// X as I for an interface with a GUID, asked as dcc64 37.0 asks it (TO-DO-PAS "Native Pascal: An Object's as Through
    /// Its IInterface's QueryInterface"): the QueryInterface of X's IInterface, an object's converted to it without counting
    /// it, as an interface is ($as.I); the reference found, nil where X is nil, EIntfCastError where QueryInterface refuses
    /// (runtime error 228 without SysUtils). An interface that a global, a field, an element or a var parameter holds is
    /// read borrowed, through its place's address, not counted for the query, as dcc64 37.0 asks it
    /// (Lowerer.InterfaceParameters.cs' BorrowedRead; TO-DO-PAS "Native Pascal: An IInterface Queried as an Interface Its
    /// Class Lists Without IInterface, Counted as dcc64's"). Null for an interface without a GUID.
    /// </summary>
    Expr? QueryOf(ExpressionSyntax source, TypeSymbol target, SyntaxNode at)
    {
        var interfaceType = InterfaceTypeOf(target, at);
        if (GuidOf(interfaceType.Name) is not { } guid) return null;
        var sourceType = TypeOf(source);
        if (!IsClassType(sourceType) && !IsInterfaceType(sourceType)) return null;
        var unknown = new InterfaceType(InterfaceOf(IInterfaceType, at));
        var given = Coerce(LowerExpression(source), sourceType, unknown, source);
        if (IsInterfaceType(sourceType)) given = BorrowedRead(given, source);
        return new H.Call(QueryFunction(interfaceType, guid), [given]) { Span = SpanOf(at), TypeArguments = interfaceType.TypeArguments };
    }

    /// <summary>
    /// $as.I(source): source's QueryInterface asked for I's GUID into a local, which gives the reference the caller takes,
    /// counted once, by QueryInterface, as dcc64's: a Pascal interface's moved out of the local by HNIR's atomic exchange with
    /// nil, whose old value is the caller's as a call's result is, where returning the local would retain it and its end
    /// release it, a pair of _AddRef and _Release that a class with its own counting shows; a COM interface's, which HNIR's
    /// atomic operations do not take, returned as the local, with that pair, but where a place is assigned it, which
    /// $asinto.I asks into (AssignValue, QueryIntoFunction). For a template generic interface, one generic $as.I function is
    /// emitted with the interface's type parameters and called with the target's type arguments.
    /// </summary>
    string QueryFunction(InterfaceType interfaceType, Guid guid)
    {
        var interfaceName = interfaceType.Name;
        var name = "$as." + interfaceName;
        if (!queryNames.Add(name)) return name;
        if (comNames.Contains(interfaceName)) comQueryInto[name] = (() => QueryIntoFunction(interfaceName, guid), interfaceName);
        ImmutableArray<TypeParameterDef> typeParameters = [];
        InterfaceType reference;
        if (!interfaceType.TypeArguments.IsEmpty && interfaceTemplateDefs.TryGetValue(interfaceName, out var templateDef))
        {
            typeParameters = templateDef.TypeParameters;
            reference = new InterfaceType(interfaceName) { TypeArguments = [.. typeParameters.Select(p => (HType)new TypeParameterType(p.Name))] };
        }
        else reference = new InterfaceType(interfaceName);
        var result = new LocalRef("result");
        var address = new H.Convert(new H.AddressOf(result), BytePointer);
        var iid = new H.Call(SystemFunction("_MakeGUID"), GuidParts(guid));
        var locals = ImmutableArray.CreateBuilder<Local>();
        locals.Add(new Local("result", reference));
        var query = InterfaceMethodName(IInterfaceType, "QueryInterface");
        // The IID in a local, which QueryInterface takes by reference, a const TGUID (Lowerer.ConstReferences.cs).
        var taken = interfaceMethods[query].Parameters[1];
        Expr given = iid;
        if (taken.ByRef)
        {
            locals.Add(new Local("iid", taken.Type));
            given = new Sequence([new Assign(new LocalRef("iid"), iid)], new LocalRef("iid"));
        }
        var found = new Binary(BinaryOp.Eq, new VirtualCall(query, [new ParamRef("source"), given, address]), ConstantValue(0L, interfaceMethods[query].Return, null));
        Expr moved = comNames.Contains(interfaceName) ? result : new Atomic(AtomicOp.Exchange, result, new H.Convert(NullConstant, reference), null);
        var body = H.Block.Of(
            new If(new Binary(BinaryOp.Eq, new H.Convert(new ParamRef("source"), Lower(ObjectType, null)), NullConstant), H.Block.Of(new Return(result)), null),
            new If(new Unary(UnaryOp.Not, found), H.Block.Of(new ExprStmt(new H.Call(IntfCastErrorFunction(), []))), null),
            new Return(moved));
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("source", new InterfaceType(InterfaceOf(IInterfaceType, null)))], reference,
            locals.ToImmutable(), body) { TypeParameters = typeParameters });
        return name;
    }

    /// <summary>
    /// The as functions of COM interfaces ($as.I, QueryFunction; $comas.F.T, Lowerer.Com.cs) by name, each with what makes
    /// its function that asks into a place (AssignValue) and the COM interface it gives.
    /// </summary>
    readonly Dictionary<string, (Func<string> Into, string Target)> comQueryInto = new(StringComparer.Ordinal);

    /// <summary>
    /// A value assigned to a place (an assignment's, an inline variable's, Exit's to Result, a call's result kept in a hidden
    /// local, a with statement's object): an as cast to a COM interface, the call of its $as.I or $comas.F.T, is asked into
    /// the place itself by $asinto.I or $comasinto.F.T, which takes the place's address, so that its reference is counted
    /// once, by QueryInterface, as dcc64 37.0 counts it (TO-DO-PAS "Native Pascal: A COM Interface's as Counted Once" and
    /// "Native Pascal: A COM Reference's as Asks Its Object's QueryInterface"), where its local returned would count it once
    /// more, an _AddRef and a _Release, HNIR's atomic exchange taking no COM reference; so is one converted to a COM base of
    /// that interface, the same pointer, for a place of the base's type (C := C as ICom2 of an ICom C); an interface made
    /// into a variant is built in the place (Lowerer.Variants.cs' VariantBuiltInPlace); a variable (a local, a global, a
    /// parameter) assigned a safecall method's IUnknown result is cleared before the call, as dcc64 37.0 gives the variable
    /// itself as the method's out parameter (Lowerer.Com.cs' SafecallCall); any other value is assigned.
    /// </summary>
    Stmt AssignValue(Expr target, Expr value, SyntaxNode at)
    {
        // An interface made into a variant: built where it lands (Lowerer.Variants.cs).
        if (VariantBuiltInPlace(target, value, at) is { } built) return built;
        var asked = value is H.Convert { Value: H.Call inner, To: InterfaceType to } && comNames.Contains(to.Name) ? inner : value;
        if (asked is H.Call { Arguments: [var source] } call && comQueryInto.TryGetValue(call.Function, out var into)
            && (asked == value || ComBases(into.Target).Contains(((InterfaceType)((H.Convert)value).To).Name)))
            return new ExprStmt(new H.Call(into.Into(), [source, new H.Convert(new AddressOf(target), BytePointer)]) { Span = SpanOf(at) }) { Span = SpanOf(at) };
        if (value is Sequence { Value: Atomic { Op: AtomicOp.Exchange, Place: LocalRef { Name: var moved } } }
            && moved.StartsWith(SafecallUnknownName + "$", StringComparison.Ordinal) && target is LocalRef or GlobalRef or ParamRef)
        {
            var cleared = new H.Convert(NullConstant, new InterfaceType(InterfaceOf(IInterfaceType, at)));
            return H.Block.Of(new Assign(target, cleared) { Span = SpanOf(at) }, new Assign(target, value) { Span = SpanOf(at) });
        }
        return new Assign(target, value) { Span = SpanOf(at) };
    }

    /// <summary>A COM interface's HNIR name and its COM bases' (its HNIR bases), nearest first.</summary>
    IEnumerable<string> ComBases(string interfaceName)
    {
        for (string? i = interfaceName; i is not null; i = interfaceDefs.FirstOrDefault(d => d.Name == i)?.Bases is [var parent] ? parent.Name : null)
            yield return i;
    }

    /// <summary>
    /// $asinto.I(source, dest): $as.I of a COM interface I (QueryFunction) asked into the place dest points to: source's
    /// QueryInterface asked for I's GUID into a word of the function's, which then replaces the place's reference uncounted,
    /// the reference it held released as the function's local old ends (MovedInto); nil where source is nil, EIntfCastError
    /// where QueryInterface refuses, the place unchanged.
    /// </summary>
    string QueryIntoFunction(string interfaceName, Guid guid)
    {
        var name = "$asinto." + interfaceName;
        if (!queryNames.Add(name)) return name;
        var reference = new InterfaceType(interfaceName);
        var locals = ImmutableArray.CreateBuilder<Local>();
        locals.Add(new Local("bits", BytePointer));
        locals.Add(new Local("old", reference));
        var query = InterfaceMethodName(IInterfaceType, "QueryInterface");
        var taken = interfaceMethods[query].Parameters[1];
        Expr given = new H.Call(SystemFunction("_MakeGUID"), GuidParts(guid));
        if (taken.ByRef)
        {
            locals.Add(new Local("iid", taken.Type));
            given = new Sequence([new Assign(new LocalRef("iid"), given)], new LocalRef("iid"));
        }
        var address = new H.Convert(new AddressOf(new LocalRef("bits")), BytePointer);
        var found = new Binary(BinaryOp.Eq, new VirtualCall(query, [new ParamRef("source"), given, address]), ConstantValue(0L, interfaceMethods[query].Return, null));
        var body = new H.Block([
            new If(new Binary(BinaryOp.Eq, new H.Convert(new ParamRef("source"), Lower(ObjectType, null)), NullConstant),
                new H.Block([.. MovedInto(new H.Default(BytePointer)), new Return(null)]), null),
            new If(new Unary(UnaryOp.Not, found), H.Block.Of(new ExprStmt(new H.Call(IntfCastErrorFunction(), []))), null),
            .. MovedInto(new LocalRef("bits"))]);
        functions.Add(new Function(name, FunctionKind.Static, null,
            [new Parameter("source", new InterfaceType(InterfaceOf(IInterfaceType, null))), new Parameter("dest", BytePointer)], HType.Void, locals.ToImmutable(), body));
        return name;
    }

    /// <summary>
    /// A COM reference's bits put where dest points (QueryIntoFunction), uncounted, the bits it held copied into the counted
    /// local old first, which releases them as the function ends.
    /// </summary>
    static ImmutableArray<Stmt> MovedInto(Expr bits)
    {
        Expr Slot() => new Deref(new H.Convert(new ParamRef("dest"), new PointerType(BytePointer)));
        var old = new Deref(new H.Convert(new AddressOf(new LocalRef("old")), new PointerType(BytePointer)));
        return [new Assign(old, Slot()), new Assign(Slot(), bits)];
    }

    /// <summary>What a failed `as` with an interface does: SysUtils' EIntfCastError where the program uses it, runtime error 228 otherwise.</summary>
    string IntfCastErrorFunction() => SysUtils is null ? SystemFunction("_IntfCastError") : FunctionOf(SysUtilsSymbol<RoutineSymbol>("_RaiseIntfCastError"));
}
