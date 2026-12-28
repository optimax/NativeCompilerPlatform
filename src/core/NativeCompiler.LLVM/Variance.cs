using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

// Variance in type tests (TO-DO "Native C#: Variance in Type Tests"): an object answers a test, an `as` or a cast against an interface
// or an array type by C#'s variance and array covariance, as on the CLR, where natively it is one only by a change of representation.
// - A class, a struct's box or an array whose type converts to an interface only with a change of representation (a List<Cat> as an
//   IEnumerable<IAnimal>: a Cat's reference is one word, an IAnimal's two; an IComparer<object> as an IComparer<IAnimal>; a Cat[] as an
//   IList<IAnimal>, by covariance) gets an adapted table for it in its interface map (AdaptedTable): each entry a thunk that finds the
//   object's table for the construction it implements, converts the arguments to it, calls it and converts the result back
//   (AdaptedThunk), so that the object is the interface's as it is, as on the CLR, and no adapter object is made. An entry whose
//   values do not convert natively (a value passed in that would need a cast, an array of classes' references as one of interfaces',
//   a delegate) refuses the call at run time with NotSupportedException and the reason (Failure.NotSupported).
// - Arrays of references take the table of the arrays their element type's arrays are as they are (a string[] object[]'s for
//   IList<object>, a Cat[] Animal[]'s), or of a construction of the interface their own converts to as it is (IEnumerable<string>'s
//   for IEnumerable<object>), and an adapted table for one they convert to only with a change of representation (ArrayImplementers).
// - An array tested against an array of an interface type answers as the CLR does (a Cat[] is an IAnimal[]), and an array that is
//   one only by a change of its elements' representation is refused where it is converted to one (InterfaceArrayTest, ArrayChecked).
// The adapted tables are the same for every implementer, since their thunks find the implementer's table at run time; the lookups
// they make are completed with the others (CompleteInterfaceLookups).
sealed partial class Lowering
{
    readonly Dictionary<string, List<InterfaceDef>> _adaptedSources = new(StringComparer.Ordinal);
    Dictionary<string, List<InterfaceDef>>? _constructions;

    /// <summary>The module's specializations of each generic interface definition, by the definition (InterfaceDef.Origin).</summary>
    List<InterfaceDef> ConstructionsOf(string origin)
    {
        if (_constructions is null)
        {
            _constructions = new(StringComparer.Ordinal);
            foreach (var d in _interfaceDefs.Values)
                if (d.Origin is { } o)
                {
                    if (!_constructions.TryGetValue(o, out var list)) _constructions[o] = list = [];
                    list.Add(d);
                }
        }
        return _constructions.TryGetValue(origin, out var found) ? found : [];
    }

    /// <summary>
    /// The module's other specializations of an interface's definition that convert to it by its variance only with a change of
    /// representation (a type argument a class's reference where the interface's is an interface's, or an interface's where it is
    /// object): each type argument the same, or for an out parameter one that converts to the interface's (ConvertsImplicitly), for
    /// an in parameter one that the interface's converts to; those that convert as they are (VariantSources) left out.
    /// </summary>
    List<InterfaceDef> AdaptedSources(string interfaceName, int depth = 0)
    {
        if (depth == 0 && _adaptedSources.TryGetValue(interfaceName, out var known)) return known;
        var sources = new List<InterfaceDef>();
        if (depth <= 3 && _interfaceDefs.TryGetValue(interfaceName, out var target) && target.Origin is { } origin
            && target.Variances.Any(v => v != TypeParameterVariance.None))
        {
            var byReference = VariantSources(interfaceName, depth);
            foreach (var d in ConstructionsOf(origin))
                if (d.Name != target.Name && d.OriginArguments.Length == target.OriginArguments.Length && !Named(byReference, d.Name)
                    && Enumerable.Range(0, d.OriginArguments.Length).All(a => d.OriginArguments[a] == target.OriginArguments[a]
                        || target.Variances[a] == TypeParameterVariance.Out && ConvertsImplicitly(d.OriginArguments[a], target.OriginArguments[a], depth + 1)
                        || target.Variances[a] == TypeParameterVariance.In && ConvertsImplicitly(target.OriginArguments[a], d.OriginArguments[a], depth + 1)))
                    sources.Add(d);
        }
        if (depth == 0) _adaptedSources[interfaceName] = sources;
        return sources;
    }

    /// <summary>Whether a type's values are references: of a class, a string, an array, a delegate, an interface, or object.</summary>
    static bool IsReference(HType type) => type is ClassType or StringType or ArrayType or DelegateType or InterfaceType or ObjectType;

    /// <summary>
    /// Whether a reference of one closed type converts to another implicitly, as C#'s implicit reference conversions take it: as
    /// it is (ConvertsByReference), or with a change of representation: an interface's to object; a class's, a string's or an
    /// array's to an interface its type implements, by variance too; an interface's to a base, or to a construction of its
    /// definition by variance; an array's to an array of a type its elements' convert to; a delegate's to a delegate type whose
    /// parameters convert to its own and whose result its own converts to. Natively, the reference itself may not be the other's.
    /// </summary>
    bool ConvertsImplicitly(HType from, HType to, int depth)
    {
        if (from == to || ConvertsByReference(from, to, depth)) return true;
        if (depth > 3) return false;
        return (from, to) switch
        {
            (InterfaceType, ObjectType) => true,
            (ClassType c, InterfaceType i) => _classes.ContainsKey(c.Name) && (ClassImplements(c.Name, i.Name)
                || ImplementedVariant(c.Name, VariantSources(i.Name, depth)) is not null || ImplementedVariant(c.Name, AdaptedSources(i.Name, depth + 1)) is not null),
            (StringType, InterfaceType i) => module.ValueInterfaces.Any(v => v.Type is StringType && (v.Interface.Name == i.Name
                || Named(VariantSources(i.Name, depth), v.Interface.Name) || Named(AdaptedSources(i.Name, depth + 1), v.Interface.Name))),
            (ArrayType a, InterfaceType i) => ArrayImplements(a.Element, i.Name, depth),
            (InterfaceType d, InterfaceType b) => BaseIndex(d.Name, b.Name) >= 0 || Named(AdaptedSources(b.Name, depth + 1), d.Name)
                || BasesOf(d.Name).Exists(k => Named(VariantSources(b.Name, depth), k.Name) || Named(AdaptedSources(b.Name, depth + 1), k.Name)),
            (ArrayType a, ArrayType b) => IsReference(a.Element) && IsReference(b.Element) && ConvertsImplicitly(a.Element, b.Element, depth + 1),
            (DelegateType f, DelegateType t) => f.CallingConvention == t.CallingConvention && f.Parameters.Length == t.Parameters.Length
                && Enumerable.Range(0, f.Parameters.Length).All(i => f.IsByRef(i) == t.IsByRef(i) && (f.IsByRef(i) ? f.Parameters[i] == t.Parameters[i]
                    : f.Parameters[i] == t.Parameters[i] || IsReference(f.Parameters[i]) && IsReference(t.Parameters[i]) && ConvertsImplicitly(t.Parameters[i], f.Parameters[i], depth + 1)))
                && (f.Return == t.Return || IsReference(f.Return) && IsReference(t.Return) && ConvertsImplicitly(f.Return, t.Return, depth + 1)),
            _ => false,
        };
    }

    HashSet<string>? _arrayInterfaceNames, _arrayInterfaceOrigins;

    /// <summary>
    /// Whether arrays of an element type implement an interface: a non-generic one arrays implement (the module's array interfaces),
    /// or a construction of a generic one they implement whose type argument is the element type or one it converts to implicitly,
    /// a reference's (covariance: a Cat[] is an IAnimal[], and so an IList&lt;IAnimal&gt;).
    /// </summary>
    bool ArrayImplements(HType element, string interfaceName, int depth)
    {
        if (_arrayInterfaceNames is null)
        {
            _arrayInterfaceNames = new(StringComparer.Ordinal);
            _arrayInterfaceOrigins = new(StringComparer.Ordinal);
            foreach (var a in module.ArrayInterfaces)
                if (a.Element is not null && _interfaceDefs.TryGetValue(a.Interface, out var d))
                {
                    _arrayInterfaceNames.Add(a.Interface);
                    if (d.Origin is { } o) _arrayInterfaceOrigins.Add(o);
                }
        }
        if (!_interfaceDefs.TryGetValue(interfaceName, out var i)) return false;
        if (i.Origin is null) return _arrayInterfaceNames.Contains(interfaceName);
        if (i.OriginArguments.Length != 1 || !_arrayInterfaceOrigins!.Contains(i.Origin)) return false;
        var argument = i.OriginArguments[0];
        return element == argument || IsReference(element) && IsReference(argument) && ConvertsImplicitly(element, argument, depth + 1);
    }

    Dictionary<string, List<ArrayInterface>>? _arrayInterfacesByOrigin;

    /// <summary>
    /// Arrays' entries in an interface's lookup beyond those of the arrays of the element type of each construction they implement
    /// (CompleteInterfaceLookups): arrays of each element type of references the image makes take the table of the arrays their
    /// arrays are as they are (covariance: a string[] object[]'s, a Cat[] Animal[]'s) for the interface or for a construction that
    /// converts to it as it is (VariantSources); else an adapted table (AdaptedTable) of such a construction of the interface's
    /// definition whose type argument converts to the interface's only with a change of representation (a Cat[]'s IList&lt;Cat&gt;
    /// for IList&lt;IAnimal&gt;, its IEnumerable&lt;Cat&gt; for IEnumerable&lt;IAnimal&gt;).
    /// </summary>
    void ArrayImplementers(string name, List<InterfaceDef> variants, List<(IntPtr Descriptor, IntPtr Table)> implementers)
    {
        if (!_interfaceDefs.TryGetValue(name, out var target)) return;
        if (_arrayInterfacesByOrigin is null)
        {
            _arrayInterfacesByOrigin = new(StringComparer.Ordinal);
            foreach (var a in module.ArrayInterfaces)
                if (a.Element is not null && _interfaceDefs.TryGetValue(a.Interface, out var d))
                {
                    var key = d.Origin ?? d.Name;
                    if (!_arrayInterfacesByOrigin.TryGetValue(key, out var list)) _arrayInterfacesByOrigin[key] = list = [];
                    list.Add(a);
                }
        }
        if (!_arrayInterfacesByOrigin.TryGetValue(target.Origin ?? target.Name, out var candidates)) return;
        HType? argument = target.Origin is not null && target.OriginArguments.Length == 1 ? target.OriginArguments[0] : null;
        foreach (var (element, descriptor) in _arrayDescriptors.ToList())
        {
            if (!IsReference(element)) continue;
            IntPtr? asItIs = null, adapted = null;
            foreach (var a in candidates)
            {
                var other = a.Element!;
                if (other != element && !(IsReference(other) && ConvertsByReference(element, other, 0))) continue;
                if (a.Interface == name || Named(variants, a.Interface)) asItIs ??= ArrayTable(new ArrayType(other), a.Interface, null);
                else if (argument is not null && IsReference(argument) && IsReference(other) && ConvertsImplicitly(other, argument, 0))
                    adapted ??= AdaptedTable(a.Interface, name, counted: true);
            }
            if ((asItIs ?? adapted) is { } table) implementers.Add((descriptor, table));
        }
    }

    readonly Dictionary<string, IntPtr> _adaptedTables = new(StringComparer.Ordinal), _adaptedThunks = new(StringComparer.Ordinal);

    /// <summary>
    /// The table for an interface of the objects that implement another construction of its definition (source), which converts
    /// to it only with a change of representation: per method, a thunk (AdaptedThunk); per base of the interface, the adapted table
    /// of the source's base in its place, or of the source's base of that base's definition; the header that of the objects' own
    /// tables (counted for an array's, a box's and a counted class's). The same for every such object.
    /// </summary>
    IntPtr AdaptedTable(string? source, string target, bool counted)
    {
        var key = source + "|" + target + "|" + counted;
        if (_adaptedTables.TryGetValue(key, out var known)) return known;
        var definition = _interfaceDefs[target];
        var entries = new IntPtr[definition.Methods.Length];
        for (int k = 0; k < entries.Length; k++) entries[k] = AdaptedThunk(source, target, k);
        var targetBases = BasesOf(target);
        List<InterfaceType> sourceBases = source is null ? [] : BasesOf(source);
        var bases = new IntPtr[targetBases.Count];
        for (int k = 0; k < bases.Length; k++)
        {
            var wanted = _interfaceDefs[targetBases[k].Name];
            bool Corresponds(InterfaceType b) => b.Name == wanted.Name || wanted.Origin is { } o && _interfaceDefs[b.Name].Origin == o;
            var sourceBase = k < sourceBases.Count && Corresponds(sourceBases[k]) ? sourceBases[k].Name : sourceBases.Find(Corresponds)?.Name;
            bases[k] = AdaptedTable(sourceBase, wanted.Name, counted);
        }
        return _adaptedTables[key] = Table($"table.adapted.{source}|{target}" + (counted ? "|counted" : ""), counted, entries, bases);
    }

    /// <summary>
    /// __variant.n: an adapted table's entry for one of its interface's methods (AdaptedTable), of the method's type: the object's
    /// table for the source construction, from its interface map (__nc_as), its entry in the same place called with the arguments
    /// converted to the source's types (AdaptedValue) and its result converted back. Where a value does not convert natively, or
    /// the source's method is not there, a call refuses at run time with the reason (Failure.NotSupported). Null for a method
    /// nothing calls, whose declaration is gone.
    /// </summary>
    IntPtr AdaptedThunk(string? source, string target, int slot)
    {
        var key = source + "|" + target + "|" + slot;
        if (_adaptedThunks.TryGetValue(key, out var known)) return known;
        var targetName = _interfaceDefs[target].Methods[slot];
        if (!_all.TryGetValue(targetName, out var targetMethod)) return _adaptedThunks[key] = LLVMConstNull(_ptr);
        var sourceDefinition = source is null ? null : _interfaceDefs[source];
        var sourceMethod = sourceDefinition is not null && slot < sourceDefinition.Methods.Length && SameMethod(sourceDefinition.Methods[slot], targetName)
            && _all.TryGetValue(sourceDefinition.Methods[slot], out var found) ? found : null;
        var thunk = LLVMAddFunction(llvmModule, "__variant." + _adaptedThunks.Count, ImplementationType(targetMethod));
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        _adaptedThunks[key] = thunk;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, LLVMAppendBasicBlockInContext(context, thunk, "entry"));
            var self = LLVMGetParam(thunk, 0);
            if (sourceMethod is null || !Adaptable(sourceMethod, targetMethod))
            {
                RefuseIn(b, self, $"is not called through '{NetName(new InterfaceType(target))}' for '{MethodName(targetName)}'"
                    + (source is null ? ", which it does not implement natively as it is."
                        : $", which it implements as '{NetName(new InterfaceType(source))}': the method's values do not convert between the two as they are."));
                return thunk;
            }
            var lookup = LookupOf(source!);
            var table = LLVMBuildCall2(b, lookup.Type, lookup.Function, [self], 1, "");
            var entry = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _i8, table, [PtrInt(_ptrSize * slot)], 1, ""), "");
            var arguments = new List<IntPtr> { self };
            for (int i = 1; i < targetMethod.Parameters.Length; i++)
            {
                var (from, to) = (targetMethod.Parameters[i], sourceMethod.Parameters[i]);
                arguments.Add(from.ByRef ? LLVMGetParam(thunk, (uint)i) : AdaptedValue(b, LLVMGetParam(thunk, (uint)i), from.Type, to.Type));
            }
            var byAddress = ResultByAddress(targetMethod.Return, false);
            if (byAddress) arguments.Add(LLVMGetParam(thunk, (uint)targetMethod.Parameters.Length));
            var result = LLVMBuildCall2(b, ImplementationType(sourceMethod), entry, [.. arguments], (uint)arguments.Count, "");
            if (targetMethod.Return is VoidType || byAddress) LLVMBuildRetVoid(b);
            else LLVMBuildRet(b, AdaptedValue(b, result, sourceMethod.Return, targetMethod.Return));
        }
        finally { LLVMDisposeBuilder(b); }
        return thunk;
    }

    /// <summary>Whether two constructions' methods are the same method of their definition: their names but for the type arguments that close them.</summary>
    static bool SameMethod(string a, string b)
    {
        static string Open(string name) => name.LastIndexOf(")[", StringComparison.Ordinal) is var at and >= 0 ? name[..(at + 1)] : name;
        return Open(a) == Open(b);
    }

    /// <summary>A method's own name, for a refusal's message: what its full name has between the owner and the parameters.</summary>
    static string MethodName(string name)
    {
        var parameters = name.IndexOf('(');
        var head = parameters < 0 ? name : name[..parameters];
        return head[(head.LastIndexOf('.') + 1)..];
    }

    /// <summary>
    /// Whether a method of a construction can be called through another's: the same parameters, each passed in convertible from the
    /// other's type to its own and one by reference of the same type, and a result convertible from its own to the other's
    /// (CanAdapt).
    /// </summary>
    bool Adaptable(Function source, Function target) =>
        source.Parameters.Length == target.Parameters.Length
        && Enumerable.Range(1, source.Parameters.Length - 1).All(i => source.Parameters[i].ByRef == target.Parameters[i].ByRef
            && (source.Parameters[i].ByRef ? source.Parameters[i].Type == target.Parameters[i].Type : CanAdapt(target.Parameters[i].Type, source.Parameters[i].Type)))
        && (ResultByAddress(source.Return, false) || ResultByAddress(target.Return, false) ? source.Return == target.Return : CanAdapt(source.Return, target.Return));

    /// <summary>
    /// Whether a thunk converts a value of one type to another (AdaptedValue): the same type; one that converts as it is
    /// (ConvertsByReference); an interface's reference to object; a class's, a string's, an array's or an interface's reference to
    /// an interface it converts to implicitly. Not a cast, an array of other elements' representation, nor a delegate's signature.
    /// </summary>
    bool CanAdapt(HType from, HType to) =>
        from == to || ConvertsByReference(from, to, 0)
        || from is InterfaceType && to is ObjectType
        || from is ClassType or StringType or ArrayType or InterfaceType && to is InterfaceType && !IsCom(from) && !IsCom(to) && ConvertsImplicitly(from, to, 0);

    /// <summary>
    /// A value converted in a thunk (CanAdapt): as it is; an interface reference's object; or the object with its runtime type's
    /// table for the interface (__nc_as), which it has, as it converts; null stays a null reference.
    /// </summary>
    IntPtr AdaptedValue(IntPtr b, IntPtr value, HType from, HType to)
    {
        if (from == to || ConvertsByReference(from, to, 0)) return value;
        var instance = from is InterfaceType ? LLVMBuildExtractValue(b, value, 0, "") : value;
        if (to is ObjectType) return instance;
        var lookup = LookupOf(((InterfaceType)to).Name);
        var table = LLVMBuildCall2(b, lookup.Type, lookup.Function, [instance], 1, "");
        return LLVMBuildInsertValue(b, LLVMBuildInsertValue(b, LLVMConstNull(FatType), instance, 0, ""), table, 1, "");
    }

    /// <summary>
    /// Ends a thunk with the platform's refusal at run time: the module's thrower for NotSupported (FailureClass.Detailed) called
    /// with the object and the reason, which throws the language's exception; where the module has none, a trap.
    /// </summary>
    void RefuseIn(IntPtr b, IntPtr instance, string reason)
    {
        if (module.Failures.TryGetValue(Failure.NotSupported, out var thrown) && thrown.Detailed is { } detailed && _functions.TryGetValue(detailed, out var thrower))
            LLVMBuildCall2(b, thrower.Type, thrower.Value, [instance, Literal(reason)], 2, "");
        else
            LLVMBuildCall2(b, LLVMFunctionType(_void, [], 0, 0), Intrinsic("llvm.trap", []), [], 0, "");
        LLVMBuildUnreachable(b);
    }

    /// <summary>
    /// Where a conversion is refused at run time with the object at hand (Failure.NotSupported): a block of this conversion that
    /// calls the module's thrower with the object and the reason (FailureClass.Detailed); else the failure's block.
    /// </summary>
    IntPtr RefusalBlock(IntPtr instance, string reason)
    {
        if (!module.Failures.TryGetValue(Failure.NotSupported, out var thrown) || thrown.Detailed is not { } detailed || !_functions.TryGetValue(detailed, out var thrower))
            return FailureBlock(Failure.NotSupported);
        var current = LLVMGetInsertBlock(_builder);
        var block = NewBlock("fail.refused");
        MoveTo(block);
        if (_trace) TraceWrite($"NotSupported in {_where}");
        EmitCall(thrower.Type, thrower.Value, [instance, Literal(reason)]);
        AfterRaise();
        MoveTo(current);
        return block;
    }

    readonly Dictionary<(string Element, bool AsItIs), (IntPtr Function, IntPtr Type, HType Element)> _interfaceArrayTests = [];

    /// <summary>
    /// Whether a test against arrays of the element type, and a conversion to them, go through InterfaceArrayTest, as the CLR
    /// answers across the representations of interfaces' references: a non-COM interface, object, or arrays of such, at any
    /// depth (IAnimal[], object[][]; TO-DO "Native C#: Variance in Type Tests").
    /// </summary>
    bool ThroughInterfaces(HType element) =>
        element is InterfaceType && !IsCom(element) || element is ObjectType || element is ArrayType { Element: var inner } && ThroughInterfaces(inner);

    /// <summary>
    /// Whether an object is an array of an interface type (__nc_is_array_variant.I), as the CLR answers: its arrays, arrays of an interface
    /// that converts to it implicitly, or arrays of references whose element type implements it (a Cat[] is an IAnimal[]), by the
    /// interface's lookup of the element type; or, asItIs, whether it is one natively as it is (__nc_is_array_as.I): its arrays, or arrays of
    /// a construction its variance converts to it as it is (VariantSources). For object as the element type, an array of
    /// references (ArrayTest), or, but asItIs, of an interface's (an IAnimal[] is an object[]). For an array type as the element
    /// type (ThroughInterfaces), its arrays, or arrays whose element type's arrays are that array type's, the same test of the
    /// element word (a Cat[][] is an IAnimal[][], an IAnimal[][] an object[][]). False for null. Declared where first asked for,
    /// and made once the image's array types are known (CompleteInterfaceArrayTests).
    /// </summary>
    IntPtr InterfaceArrayTest(IntPtr instance, HType element, bool asItIs)
    {
        var helper = InterfaceArrayHelper(element, asItIs);
        return EmitCall(helper.Type, helper.Function, [instance], mayThrow: false);
    }

    /// <summary>The function InterfaceArrayTest calls, declared with what it needs: for an array element type, its element type's test too.</summary>
    (IntPtr Function, IntPtr Type) InterfaceArrayHelper(HType element, bool asItIs)
    {
        if (element is ObjectType && asItIs) return ArrayTest(element);
        if (_interfaceArrayTests.TryGetValue((element.ToString(), asItIs), out var known)) return (known.Function, known.Type);
        var type = LLVMFunctionType(_i1, [_ptr], 1, 0);
        var fn = LLVMAddFunction(llvmModule, (asItIs ? "__nc_is_array_as." : "__nc_is_array_variant.") + element, type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _interfaceArrayTests[(element.ToString(), asItIs)] = (fn, type, element);
        ArrayDescriptor(element);
        // The element types' interface maps name the interface (CompleteInterfaceLookups).
        if (!asItIs && element is InterfaceType looked && _interfaceDefs.ContainsKey(looked.Name)) LookupOf(looked.Name);
        if (element is ObjectType) ArrayTest(element);
        // An array element type's test asks its own element type's (CompleteInterfaceArrayTests), declared now, so that the array types
        // those tests compare are known before any is made.
        if (element is ArrayType nested) InterfaceArrayHelper(nested.Element, asItIs);
        return (fn, type);
    }

    /// <summary>The bodies of the tests of arrays of interfaces and of object (InterfaceArrayTest), made before the lookups are completed.</summary>
    void CompleteInterfaceArrayTests()
    {
        foreach (var ((_, asItIs), (fn, _, element)) in _interfaceArrayTests.ToList())
        {
            var same = new List<IntPtr>();
            if (element is InterfaceType or ArrayType) same.Add(ArrayDescriptor(element));
            if (element is InterfaceType or ObjectType)
                foreach (var (other, descriptor) in _arrayDescriptors.ToList())
                    if (other is InterfaceType j && other != element && !IsCom(j)
                        && (element is ObjectType || (asItIs ? Named(VariantSources(((InterfaceType)element).Name), j.Name) : ConvertsImplicitly(j, element, 0))))
                        same.Add(descriptor);
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                var instance = LLVMGetParam(fn, 0);
                var entry = BlockOf(fn, "entry");
                var load = BlockOf(fn, "load");
                var yes = BlockOf(fn, "yes");
                var no = BlockOf(fn, "no");
                LLVMPositionBuilderAtEnd(b, entry);
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, instance, ""), no, load);
                LLVMPositionBuilderAtEnd(b, load);
                var descriptor = LLVMBuildLoad2(b, _ptr, instance, "");
                var any = LLVMConstInt(_i1, 0, 0);
                foreach (var d in same) any = LLVMBuildOr(b, any, LLVMBuildICmp(b, LlvmIntPredicate.EQ, descriptor, d, ""), "");
                if (element is ObjectType)
                {
                    // An array of references, as object's arrays' test finds it, or of an interface's.
                    var objects = ArrayTest(element);
                    LLVMBuildRet(b, LLVMBuildOr(b, any, LLVMBuildCall2(b, objects.Type, objects.Function, [instance], 1, ""), ""));
                }
                else if (asItIs && element is InterfaceType) LLVMBuildRet(b, any);
                else
                {
                    // Else an array of references (a counted kind with an element word) whose element type implements the interface,
                    // as the interface's lookup finds it (CompleteLookup: the map, then another image's types found by variance), or
                    // whose element type's arrays are the element array type's, by its own test: the element word's address is read as
                    // an object whose descriptor it holds.
                    var counted = BlockOf(fn, "counted");
                    var elements = BlockOf(fn, "elements");
                    var mapped = BlockOf(fn, "mapped");
                    LLVMBuildCondBr(b, any, yes, counted);
                    LLVMPositionBuilderAtEnd(b, counted);
                    LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, descriptor, ""), _countedRoot, ""), elements, no);
                    LLVMPositionBuilderAtEnd(b, elements);
                    var word = At(b, descriptor, CountedElement);
                    var elementDescriptor = LLVMBuildLoad2(b, _ptr, word, "");
                    var none = LLVMBuildOr(b, LLVMBuildIsNull(b, elementDescriptor, ""), LLVMBuildICmp(b, LlvmIntPredicate.EQ, elementDescriptor, _countedRoot, ""), "");
                    LLVMBuildCondBr(b, none, no, mapped);
                    LLVMPositionBuilderAtEnd(b, mapped);
                    if (element is InterfaceType tested)
                    {
                        var lookup = LookupOf(tested.Name);
                        LLVMBuildRet(b, LLVMBuildIsNotNull(b, LLVMBuildCall2(b, lookup.Type, lookup.Function, [word], 1, ""), ""));
                    }
                    else
                    {
                        var inner = InterfaceArrayHelper(((ArrayType)element).Element, asItIs);
                        LLVMBuildRet(b, LLVMBuildCall2(b, inner.Type, inner.Function, [word], 1, ""));
                    }
                }
                LLVMPositionBuilderAtEnd(b, yes);
                LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
                LLVMPositionBuilderAtEnd(b, no);
                LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
            }
            finally { LLVMDisposeBuilder(b); }
        }
    }

    /// <summary>
    /// A reference converted to an array type, checked: null and an array of the type pass; for an element type of interfaces or
    /// object, or arrays of such (ThroughInterfaces), an array that is one only by a change of its elements' representation (a
    /// Cat[] as an IAnimal[], an IAnimal[] as an object[], a Cat[][] as an IAnimal[][]) is refused at run time (RefusalBlock), and
    /// any other object fails the cast.
    /// </summary>
    void ArrayChecked(IntPtr instance, ArrayType to)
    {
        var ok = NewBlock("cast.ok");
        if (ThroughInterfaces(to.Element))
        {
            var element = to.Element;
            var other = NewBlock("cast.array");
            LLVMBuildCondBr(_builder, LLVMBuildOr(_builder, LLVMBuildIsNull(_builder, instance, ""), InterfaceArrayTest(instance, element, asItIs: true), ""), ok, other);
            MoveTo(other);
            var elements = element is ArrayType ? "the array's elements are arrays of another type" : "the array's elements are of another type";
            var refused = RefusalBlock(instance, $"is not converted to '{NetName(to)}': an interface's references are two words each, and {elements}.");
            LLVMBuildCondBr(_builder, InterfaceArrayTest(instance, element, asItIs: false), refused, CastFailureBlock(instance, to));
        }
        else
            LLVMBuildCondBr(_builder, LLVMBuildOr(_builder, LLVMBuildIsNull(_builder, instance, ""), IsArrayOf(instance, to.Element), ""), ok, CastFailureBlock(instance, to));
        MoveTo(ok);
    }
}
