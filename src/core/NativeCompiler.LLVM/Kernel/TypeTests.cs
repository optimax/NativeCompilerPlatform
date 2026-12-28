// The runtime kernel's type tests (Kernel.cs): a class's test (__nc_is_instance), array covariance (__nc_is_array.E,
// __nc_store_ok.E, __nc_assignable), and the interface lookups through the descriptors' interface maps (__nc_as.I,
// __nc_interface_of).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    (IntPtr, IntPtr) EmitIsInstance()
    {
        var type = LLVMFunctionType(_i1, [_ptr, _ptr], 2, 0);
        var fn = LLVMAddFunction(llvmModule, "__nc_is_instance", type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            IntPtr Block(string name) => LLVMAppendBasicBlockInContext(context, fn, name);
            var entry = Block("entry");
            var load = Block("load");
            var loop = Block("loop");
            var compare = Block("compare");
            var next = Block("next");
            var yes = Block("yes");
            var no = Block("no");
            var instance = LLVMGetParam(fn, 0);
            var target = LLVMGetParam(fn, 1);
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, instance, ""), no, load);
            LLVMPositionBuilderAtEnd(b, load);
            var first = LLVMBuildLoad2(b, _ptr, instance, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var descriptor = LLVMBuildPhi(b, _ptr, "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, descriptor, ""), no, compare);
            LLVMPositionBuilderAtEnd(b, compare);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, descriptor, target, ""), yes, next);
            LLVMPositionBuilderAtEnd(b, next);
            // A counted class's base is tagged in its lowest bit (InitializeDescriptors), which is cleared here.
            var tagged = LLVMBuildPtrToInt(b, LLVMBuildLoad2(b, _ptr, descriptor, ""), _iptr, "");
            var baseDescriptor = LLVMBuildIntToPtr(b, LLVMBuildAnd(b, tagged, PtrInt(-2L), ""), _ptr, "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(descriptor, [first, baseDescriptor], [load, next], 2);
            LLVMPositionBuilderAtEnd(b, yes);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return (fn, type);
    }

    // ----- Array covariance (TO-DO "M3: Array Covariance and System.Array"; TO-DO "Modules: Descriptors Across Images") -----

    readonly Dictionary<HType, (IntPtr Function, IntPtr Type)> _arrayTests = [], _storeChecks = [];
    (IntPtr Function, IntPtr Type) _assignable;

    /// <summary>
    /// Whether an object is an array of the element type or of one whose arrays convert to it (__nc_is_array.E); false
    /// for null. Its descriptor is the element type's arrays' (this image's), or, for an element type of references, one
    /// that __nc_assignable finds assignable to it by the descriptors alone, wherever the array was made.
    /// </summary>
    IntPtr IsArrayOf(IntPtr instance, HType element)
    {
        // An interface's arrays, object's, and arrays of those, as the CLR answers (an IAnimal[] is an object[], a Cat[][] an
        // IAnimal[][]; TO-DO "Native C#: Variance in Type Tests"; Variance.cs).
        if (ThroughInterfaces(element)) return InterfaceArrayTest(instance, element, asItIs: false);
        var helper = ArrayTest(element);
        return EmitCall(helper.Type, helper.Function, [instance], mayThrow: false);
    }

    /// <summary>__nc_is_array.E, which IsArrayOf calls: made when first asked for.</summary>
    (IntPtr Function, IntPtr Type) ArrayTest(HType element)
    {
        if (!_arrayTests.TryGetValue(element, out var helper))
        {
            var type = LLVMFunctionType(_i1, [_ptr], 1, 0);
            var fn = LLVMAddFunction(llvmModule, "__nc_is_array." + element, type);
            LLVMSetLinkage(fn, LlvmLinkage.Internal);
            _arrayTests[element] = helper = (fn, type);
            var arrays = ArrayDescriptor(element);
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                var instanceOf = LLVMGetParam(fn, 0);
                var entry = BlockOf(fn, "entry");
                var load = BlockOf(fn, "load");
                var none = BlockOf(fn, "none");
                LLVMPositionBuilderAtEnd(b, entry);
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, instanceOf, ""), none, load);
                LLVMPositionBuilderAtEnd(b, load);
                var descriptor = LLVMBuildLoad2(b, _ptr, instanceOf, "");
                var exact = LLVMBuildICmp(b, LlvmIntPredicate.EQ, descriptor, arrays, "");
                // A value type's or an interface's arrays are only themselves (ElementDescriptor), but the arrays of integers of one
                // kind and of enums of it are each other's, as .NET's are (IntegerKind): the kind's arrays, or a counted kind's
                // descriptor whose underlying word names them (ArrayDescriptor).
                if (ElementDescriptor(element) == IntPtr.Zero && IntegerArrays(element) is { } integers)
                {
                    var yes = BlockOf(fn, "yes");
                    var counted = BlockOf(fn, "counted");
                    var underlying = BlockOf(fn, "underlying");
                    LLVMBuildCondBr(b, LLVMBuildOr(b, exact, LLVMBuildICmp(b, LlvmIntPredicate.EQ, descriptor, integers, ""), ""), yes, counted);
                    LLVMPositionBuilderAtEnd(b, counted);
                    LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, descriptor, ""), _countedRoot, ""), underlying, none);
                    LLVMPositionBuilderAtEnd(b, underlying);
                    LLVMBuildRet(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, At(b, descriptor, CountedUnderlying), ""), integers, ""));
                    LLVMPositionBuilderAtEnd(b, yes);
                    LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
                }
                else if (ElementDescriptor(element) == IntPtr.Zero) LLVMBuildRet(b, exact);
                else
                {
                    var yes = BlockOf(fn, "yes");
                    var walk = BlockOf(fn, "walk");
                    LLVMBuildCondBr(b, exact, yes, walk);
                    LLVMPositionBuilderAtEnd(b, yes);
                    LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
                    LLVMPositionBuilderAtEnd(b, walk);
                    var assignable = Assignable();
                    LLVMBuildRet(b, LLVMBuildCall2(b, assignable.Type, assignable.Function, [instanceOf, arrays], 2, ""));
                }
                LLVMPositionBuilderAtEnd(b, none);
                LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
            }
            finally { LLVMDisposeBuilder(b); }
        }
        return helper;
    }

    /// <summary>
    /// Whether a store into an array whose static element type is element needs no check (StoreAllowed): an array of integers or
    /// of enums over them, at any depth (an int[], a long[][]). Whatever such an array is at run time, it holds arrays alike to
    /// what is stored: a Convert takes it only as an array of alike elements (Verifier.ElementsAlike, ArrayType.ConvertKind: an
    /// nint[][] as a long[][]; TO-DO "Platform: nint[] and long[] One Array on the 64-bit Target"), and a cast from object only as
    /// its own type, this image's (IsArrayOf). Checked, an nint[] stored into an nint[][] made as a long[][] failed, since the
    /// arrays of nint and of long are not each other's by .NET's rule (Assignable). C# sees nothing of it: its arrays of arrays of
    /// integers are of the type they were made as, where the check always passed.
    /// </summary>
    bool StoresAlike(HType element) =>
        element is ArrayType array && (array.Element is ArrayType ? StoresAlike(array.Element) : array.ConvertKindFor(_ptrSize) is not null);

    /// <summary>
    /// Whether a value may be stored in an array whose static element type is element (__nc_store_ok.E): null; any value
    /// of it where the array is of the element type's arrays (this image's descriptor), the common case; else one that
    /// __nc_assignable finds assignable to the array's runtime element type, its descriptor's element word.
    /// </summary>
    IntPtr StoreAllowed(IntPtr array, IntPtr value, HType element)
    {
        if (!_storeChecks.TryGetValue(element, out var helper))
        {
            var type = LLVMFunctionType(_i1, [_ptr, _ptr], 2, 0);
            var fn = LLVMAddFunction(llvmModule, "__nc_store_ok." + element, type);
            LLVMSetLinkage(fn, LlvmLinkage.Internal);
            _storeChecks[element] = helper = (fn, type);
            var arrays = ArrayDescriptor(element);
            var assignable = Assignable();
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                var target = LLVMGetParam(fn, 0);
                var stored = LLVMGetParam(fn, 1);
                var entry = BlockOf(fn, "entry");
                var yes = BlockOf(fn, "yes");
                var load = BlockOf(fn, "load");
                var walk = BlockOf(fn, "walk");
                LLVMPositionBuilderAtEnd(b, entry);
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, stored, ""), yes, load);
                LLVMPositionBuilderAtEnd(b, load);
                var descriptor = LLVMBuildLoad2(b, _ptr, target, "");
                LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, descriptor, arrays, ""), yes, walk);
                LLVMPositionBuilderAtEnd(b, walk);
                var runtimeElement = LLVMBuildLoad2(b, _ptr, At(b, descriptor, CountedElement), "");
                LLVMBuildRet(b, LLVMBuildCall2(b, assignable.Type, assignable.Function, [stored, runtimeElement], 2, ""));
                LLVMPositionBuilderAtEnd(b, yes);
                LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            }
            finally { LLVMDisposeBuilder(b); }
        }
        return EmitCall(helper.Type, helper.Function, [array, value], mayThrow: false);
    }

    /// <summary>
    /// What an array descriptor's element word holds (CountedElement): the element type's descriptor where its arrays hold
    /// one reference each and may be seen as others' (covariance): a class's, desc.String, an array type's, the delegates';
    /// desc.Counted for object, to which every reference is assignable; none (IntPtr.Zero) for a value type or an
    /// interface, whose arrays are only themselves (an interface reference is two words).
    /// </summary>
    IntPtr ElementDescriptor(HType element)
    {
        switch (element)
        {
            case ObjectType:
                EnsureStringDescriptor();
                return _countedRoot;
            case StringType:
                return EnsureDescriptorOfStrings();
            case ClassType c when _classes.TryGetValue(c.Name, out var info):
                return info.Descriptor;
            case ArrayType inner:
                return ArrayDescriptor(inner.Element);
            case DelegateType:
                return DelegateDescriptor();
            default:
                return IntPtr.Zero;
        }
    }

    /// <summary>
    /// __nc_assignable(o, t): whether an object, not null, may be seen as of the type whose descriptor t is: t on its
    /// descriptor's chain (its class or a base, or a counted kind's own descriptor); t desc.Counted, which stands for
    /// object as an array's element; or both arrays of references whose element types are so assignable, by their
    /// descriptors' element words (covariance). It reads descriptors only, so it holds for an object another image made
    /// of types it imports (the object ABI draft, section 10).
    /// </summary>
    (IntPtr Function, IntPtr Type) Assignable()
    {
        if (_assignable.Function != IntPtr.Zero) return _assignable;
        EnsureStringDescriptor();
        var type = LLVMFunctionType(_i1, [_ptr, _ptr], 2, 0);
        var fn = LLVMAddFunction(llvmModule, "__nc_assignable", type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _assignable = (fn, type);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var pair = BlockOf(fn, "pair");
            var chain = BlockOf(fn, "chain");
            var compare = BlockOf(fn, "compare");
            var next = BlockOf(fn, "next");
            var arrays = BlockOf(fn, "arrays");
            var elements = BlockOf(fn, "elements");
            var yes = BlockOf(fn, "yes");
            var no = BlockOf(fn, "no");
            LLVMPositionBuilderAtEnd(b, entry);
            var first = LLVMBuildLoad2(b, _ptr, LLVMGetParam(fn, 0), "");
            LLVMBuildBr(b, pair);
            // A descriptor and a target: the object's and t, then two arrays' element types'.
            LLVMPositionBuilderAtEnd(b, pair);
            var descriptor = LLVMBuildPhi(b, _ptr, "");
            var target = LLVMBuildPhi(b, _ptr, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, target, _countedRoot, ""), yes, chain);
            LLVMPositionBuilderAtEnd(b, chain);
            var link = LLVMBuildPhi(b, _ptr, "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, link, ""), arrays, compare);
            LLVMPositionBuilderAtEnd(b, compare);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, link, target, ""), yes, next);
            LLVMPositionBuilderAtEnd(b, next);
            // A counted class's base is tagged in its lowest bit (InitializeDescriptors), which is cleared here.
            var tagged = LLVMBuildPtrToInt(b, LLVMBuildLoad2(b, _ptr, link, ""), _iptr, "");
            var baseDescriptor = LLVMBuildIntToPtr(b, LLVMBuildAnd(b, tagged, PtrInt(-2L), ""), _ptr, "");
            LLVMBuildBr(b, chain);
            LLVMAddIncoming(link, [descriptor, baseDescriptor], [pair, next], 2);
            // Both counted kinds, and both with an element type of references: arrays, compared by their elements.
            LLVMPositionBuilderAtEnd(b, arrays);
            var counted = LLVMBuildAnd(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, descriptor, ""), _countedRoot, ""),
                LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, target, ""), _countedRoot, ""), "");
            LLVMBuildCondBr(b, counted, elements, no);
            LLVMPositionBuilderAtEnd(b, elements);
            var fromElement = LLVMBuildLoad2(b, _ptr, At(b, descriptor, CountedElement), "");
            var toElement = LLVMBuildLoad2(b, _ptr, At(b, target, CountedElement), "");
            LLVMBuildCondBr(b, LLVMBuildOr(b, LLVMBuildIsNull(b, fromElement, ""), LLVMBuildIsNull(b, toElement, ""), ""), no, pair);
            LLVMAddIncoming(descriptor, [first, fromElement], [entry, elements], 2);
            LLVMAddIncoming(target, [LLVMGetParam(fn, 1), toElement], [entry, elements], 2);
            LLVMPositionBuilderAtEnd(b, yes);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _assignable;
    }

    readonly Dictionary<string, (IntPtr Function, IntPtr Type)> _lookups = new(StringComparer.Ordinal);

    /// <summary>The table of an object's runtime type for an interface; null for null and for a type that does not implement it.</summary>
    IntPtr InterfaceTableOf(IntPtr instance, string interfaceName)
    {
        var lookup = LookupOf(interfaceName);
        return EmitCall(lookup.Type, lookup.Function, [instance], mayThrow: false);
    }

    /// <summary>The lookup of an interface's tables (__nc_as.I), declared when first asked for, its body made by CompleteInterfaceLookups.</summary>
    (IntPtr Function, IntPtr Type) LookupOf(string interfaceName)
    {
        if (_lookups.TryGetValue(interfaceName, out var lookup)) return lookup;
        var type = LLVMFunctionType(_ptr, [_ptr], 1, 0);
        var fn = LLVMAddFunction(llvmModule, "__nc_as." + interfaceName, type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        return _lookups[interfaceName] = (fn, type);
    }

    /// <summary>
    /// The bodies of the interface lookups (__nc_as.I), made once every function is lowered, when every class and
    /// struct box is known: each class, struct's box, value's box, string and array whose type implements I gets I's
    /// descriptor and its table for I in its descriptor's interface map (InterfaceMap), and the lookup finds the table
    /// in the object's map (__nc_interface_of; TO-DO "Modules: Descriptors Across Images"), so that it needs no list of
    /// the image's types; null for any other object, and for null. A lookup asked for while completing another (an
    /// adapted table's thunks look up the constructions they call through and convert to; Variance.cs) is completed too.
    /// </summary>
    void CompleteInterfaceLookups()
    {
        var completed = new HashSet<string>(StringComparer.Ordinal);
        while (_lookups.Keys.Where(n => !completed.Contains(n)).ToList() is { Count: > 0 } pending)
            foreach (var name in pending)
            {
                completed.Add(name);
                CompleteLookup(name, _lookups[name].Function);
            }
    }

    // What each lookup asks of every class, box and array, gathered once for all of them: a pass over every class and box for
    // each lookup took most of the backend's IR natively (TO-DO "Self-Hosting: The Backend's IR Natively at Speed"). Each class's
    // position in _classes' order is kept under each interface it implements (Implemented), each struct box's position in the
    // order the boxes were made (none is replaced or removed) under each interface its struct lists (Listed), and each array
    // interface under its interface. A lookup asks only the positions kept under its interface and its variant and adapted
    // sources, ascending, so it meets the types in the order a pass over all of them would, and the tables come out the same.
    List<ClassInfo>? _lookupClasses;
    Dictionary<string, List<int>>? _classesOf;
    readonly List<(HType Boxed, IntPtr Descriptor)> _lookupBoxes = [];
    readonly Dictionary<string, List<int>> _structBoxesOf = new(StringComparer.Ordinal);
    Dictionary<string, List<ArrayInterface>>? _arraysOf;

    /// <summary>
    /// One interface's lookup and its entries in the interface maps (CompleteInterfaceLookups); for the types of other images
    /// that implement it by variance only, whose maps are those images', entries the lookup compares after the map.
    /// </summary>
    void CompleteLookup(string name, IntPtr fn)
    {
        {
            // A type that implements I only by its variance gives its table for the construction it implements (TO-DO
            // "M6: Interface Variance"); one whose construction converts to I only with a change of representation, an
            // adapted table (TO-DO "Native C#: Variance in Type Tests"; Variance.cs).
            var variants = VariantSources(name);
            var adapted = AdaptedSources(name);
            var implementers = new List<(IntPtr Descriptor, IntPtr Table)>();
            var byVariance = new HashSet<IntPtr>();
            void Variant(IntPtr descriptor, IntPtr table)
            {
                implementers.Add((descriptor, table));
                byVariance.Add(descriptor);
            }
            if (_classesOf is null)
            {
                _lookupClasses = _classes.Values.ToList();
                _classesOf = new Dictionary<string, List<int>>(StringComparer.Ordinal);
                for (int i = 0; i < _lookupClasses.Count; i++)
                    foreach (var listed in Implemented(_lookupClasses[i].Def.Name)) Positions(_classesOf, listed).Add(i);
            }
            foreach (var i in Candidates(_classesOf, name, variants, adapted))
            {
                var c = _lookupClasses![i];
                if (ClassImplements(c.Def.Name, name))
                    implementers.Add((c.Descriptor, TableFor(c.Def.Name, name)));
                else if (ImplementedVariant(c.Def.Name, variants) is { } implemented)
                    Variant(c.Descriptor, TableFor(c.Def.Name, implemented));
                else if (ImplementedVariant(c.Def.Name, adapted) is { } source)
                    Variant(c.Descriptor, AdaptedTable(source, name, c.Def.Counted));
            }
            // The boxes made since the last lookup, taken in here, where a copy of _boxDescriptors was taken before.
            if (_boxDescriptors.Count > _lookupBoxes.Count)
            {
                int position = 0;
                foreach (var (boxed, descriptor) in _boxDescriptors)
                {
                    if (position++ < _lookupBoxes.Count) continue;
                    _lookupBoxes.Add((boxed, descriptor));
                    if (boxed is StructType listing)
                        foreach (var listed in Listed(listing)) Positions(_structBoxesOf, listed).Add(_lookupBoxes.Count - 1);
                }
            }
            // Where no type of the module's value interfaces implements it, only the struct boxes whose structs list it, or a
            // variant or adapted source of it, may.
            var valueListed = ValueInterfacesOf(name);
            List<int> boxCandidates;
            if (valueListed is null) boxCandidates = Candidates(_structBoxesOf, name, variants, adapted);
            else
            {
                boxCandidates = new List<int>(_lookupBoxes.Count);
                for (int i = 0; i < _lookupBoxes.Count; i++) boxCandidates.Add(i);
            }
            foreach (var i in boxCandidates)
            {
                var (boxed, descriptor) = _lookupBoxes[i];
                if (boxed is StructType s)
                {
                    var lists = StructLists(s, name);
                    var listed = lists ? name : ListedVariant(s, variants);
                    if (listed is not null && StructTable(s, listed) is { } structTable)
                    {
                        if (lists) implementers.Add((descriptor, structTable));
                        else Variant(descriptor, structTable);
                    }
                    else if (listed is null && ValueTable(s, name) is { } decimalTable) implementers.Add((descriptor, decimalTable));
                    else if (listed is null && ListedVariant(s, adapted) is { } source && StructTable(s, source) is not null)
                        Variant(descriptor, AdaptedTable(source, name, counted: true));
                }
                // A primitive's boxes, and an enum's, for an interface the module says the type implements (TO-DO "Native C#: Gaps
                // in Everyday C#", item 10; TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
                else if (boxed is PrimitiveType or EnumType && ValueTable(boxed, name) is { } valueTable) implementers.Add((descriptor, valueTable));
            }
            // In a client's or a library's image, the boxes another image makes of its structs, which this one never boxes (an
            // enumerator the core's code returns through an adapted table's thunk), found by variance only: their descriptors,
            // imported (DefinedElsewhere).
            if (_image is BackendImage.Client or BackendImage.Library && variants.Count + adapted.Count > 0)
                foreach (var structName in _structs.Keys.ToList())
                {
                    var s = new StructType(structName);
                    if (_boxDescriptors.ContainsKey(s) || StructLists(s, name) || ImporterOf("desc.Box.struct." + structName) is null) continue;
                    var listed = ListedVariant(s, variants);
                    if (listed is not null && StructTable(s, listed) is { } structTable) Variant(BoxDescriptor(s), structTable);
                    else if (listed is null && ListedVariant(s, adapted) is { } source && StructTable(s, source) is not null)
                        Variant(BoxDescriptor(s), AdaptedTable(source, name, counted: true));
                }
            // Strings, for an interface they implement (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
            if (valueListed is not null && valueListed.Exists(v => v.Type is StringType) && ValueTable(HType.String, name) is { } stringTable)
                implementers.Add((EnsureDescriptorOfStrings(), stringTable));
            // Arrays of each element type the module has a table of arrays for the interface for (TO-DO "M6: Non-Generic Collections in the Core").
            if (_arraysOf is null)
            {
                _arraysOf = new Dictionary<string, List<ArrayInterface>>(StringComparer.Ordinal);
                foreach (var a in module.ArrayInterfaces)
                    if (a.Element is not null)
                    {
                        if (!_arraysOf.TryGetValue(a.Interface, out var own)) _arraysOf[a.Interface] = own = [];
                        own.Add(a);
                    }
            }
            if (_arraysOf.TryGetValue(name, out var arrays))
                foreach (var implemented in arrays)
                    if (ArrayTable(new ArrayType(implemented.Element!), name, null) is { } arrayTable)
                        implementers.Add((ArrayDescriptor(implemented.Element!), arrayTable));
            // And the arrays of references whose arrays are those as they are, or convert to I by covariance and variance (Variance.cs).
            var before = implementers.Count;
            ArrayImplementers(name, variants, implementers);
            for (var k = before; k < implementers.Count; k++) byVariance.Add(implementers[k].Descriptor);
            // A type another image defines (the core's string[], List<string>) has that image's map, which names what that image
            // looked up: what this one finds for it by variance only stays here, asked after the map (TO-DO "Native C#: Variance
            // in Type Tests"; the lookups are each image's own, Images.cs's ImageOwn).
            var elsewhere = new List<(IntPtr Descriptor, IntPtr Table)>();
            var interfaceDescriptor = InterfaceDescriptor(name);
            foreach (var (known, its) in implementers)
            {
                if (byVariance.Contains(known) && DefinedElsewhere(known))
                {
                    if (!elsewhere.Exists(e => e.Descriptor == known)) elsewhere.Add((known, its));
                    continue;
                }
                if (!_interfaceMaps.TryGetValue(known, out var entries)) _interfaceMaps[known] = entries = [];
                if (!entries.Exists(e => e.Interface == interfaceDescriptor)) entries.Add((interfaceDescriptor, its));
            }
            var lookup = InterfaceOf();
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
                var instance = LLVMGetParam(fn, 0);
                var table = LLVMBuildCall2(b, lookup.Type, lookup.Function, [instance, interfaceDescriptor], 2, "");
                if (elsewhere.Count == 0)
                {
                    LLVMBuildRet(b, table);
                    return;
                }
                var found = BlockOf(fn, "found");
                var other = BlockOf(fn, "elsewhere");
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, LLVMBuildOr(b, LLVMBuildIsNull(b, instance, ""), LLVMBuildIsNotNull(b, table, ""), ""), ""), other, found);
                LLVMPositionBuilderAtEnd(b, found);
                LLVMBuildRet(b, table);
                LLVMPositionBuilderAtEnd(b, other);
                var descriptor = LLVMBuildLoad2(b, _ptr, instance, "");
                var result = LLVMConstNull(_ptr);
                for (var k = elsewhere.Count - 1; k >= 0; k--)
                    result = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, descriptor, elsewhere[k].Descriptor, ""), elsewhere[k].Table, result, "");
                LLVMBuildRet(b, result);
            }
            finally { LLVMDisposeBuilder(b); }
        }
    }

    /// <summary>The positions kept under a name in an index (CompleteInterfaceLookups), its list made when first asked for.</summary>
    static List<int> Positions(Dictionary<string, List<int>> index, string name)
    {
        if (!index.TryGetValue(name, out var positions)) index[name] = positions = [];
        return positions;
    }

    /// <summary>The positions an index keeps under an interface and under its variant and adapted sources, ascending, each once.</summary>
    static List<int> Candidates(Dictionary<string, List<int>> index, string name, List<InterfaceDef> variants, List<InterfaceDef> adapted)
    {
        if (!index.TryGetValue(name, out var own)) own = [];
        if (variants.Count + adapted.Count == 0) return own;
        var all = new List<int>(own);
        foreach (var v in variants)
            if (index.TryGetValue(v.Name, out var its)) all.AddRange(its);
        foreach (var a in adapted)
            if (index.TryGetValue(a.Name, out var its)) all.AddRange(its);
        all.Sort();
        var distinct = new List<int>();
        foreach (var position in all)
            if (distinct.Count == 0 || distinct[^1] != position) distinct.Add(position);
        return distinct;
    }
    /// <summary>Each descriptor's interface map's entries (CompleteInterfaceLookups): an interface's descriptor and the type's table for it.</summary>
    readonly Dictionary<IntPtr, List<(IntPtr Interface, IntPtr Table)>> _interfaceMaps = [];

    readonly Dictionary<string, IntPtr> _interfaceDescriptors = new(StringComparer.Ordinal);

    /// <summary>
    /// An interface's descriptor, by which an interface map and an interface table name it (the draft's section 10): { name,
    /// GUID, kind } (ABI version 4, Documents/architecture/object-model-v1-draft.md, section 4.1), the interface's name an
    /// immortal literal, the address of its GUID's 16 bytes in TGUID's layout or null for none, and 0 for an interface of the
    /// platform's or 1 for a COM interface; one per interface the module looks up or a class's interface table lists.
    /// </summary>
    IntPtr InterfaceDescriptor(string name)
    {
        if (_interfaceDescriptors.TryGetValue(name, out var known)) return known;
        var type = LLVMStructTypeInContext(context, [_ptr, _ptr, _iptr], 3, 0);
        var descriptor = LLVMAddGlobal(llvmModule, type, "desc.I." + name);
        var defined = _interfaceDefs.TryGetValue(name, out var d) ? d : null;
        var guidText = defined?.Guid ?? defined?.ComId;
        var guid = guidText is null ? LLVMConstNull(_ptr) : ComId(guidText);
        var kind = PtrInt(defined?.ComId is not null ? 1 : 0);
        LLVMSetInitializer(descriptor, LLVMConstStructInContext(context, [Literal(defined?.RuntimeName ?? name), guid, kind], 3, 0));
        LLVMSetGlobalConstant(descriptor, 1);
        LLVMSetLinkage(descriptor, LlvmLinkage.Internal);
        return _interfaceDescriptors[name] = descriptor;
    }

    int _interfaceMapCount;

    /// <summary>
    /// A descriptor's interface map, made once the lookups are (CompleteInterfaceLookups): { count, (interface descriptor,
    /// table)… }, a constant; null for a type with no entry.
    /// </summary>
    IntPtr InterfaceMap(IntPtr descriptor)
    {
        if (!_interfaceMaps.TryGetValue(descriptor, out var entries) || entries.Count == 0) return LLVMConstNull(_ptr);
        var words = entries.SelectMany(e => new[] { e.Interface, e.Table }).ToArray();
        var type = LLVMStructTypeInContext(context, [_iptr, LLVMArrayType2(_ptr, (ulong)words.Length)], 2, 0);
        var map = LLVMAddGlobal(llvmModule, type, "imap." + _interfaceMapCount++);
        LLVMSetInitializer(map, LLVMConstStructInContext(context, [PtrInt(entries.Count), LLVMConstArray2(_ptr, words, (ulong)words.Length)], 2, 0));
        LLVMSetGlobalConstant(map, 1);
        LLVMSetLinkage(map, LlvmLinkage.Internal);
        return map;
    }

    (IntPtr Function, IntPtr Type) _interfaceOf;

    /// <summary>
    /// __nc_interface_of(object, interface): the object's type's table for the interface, from its descriptor's interface
    /// map; null for null, for a type with no map and for one whose map does not name the interface.
    /// </summary>
    (IntPtr Function, IntPtr Type) InterfaceOf()
    {
        if (_interfaceOf.Function != IntPtr.Zero) return _interfaceOf;
        _interfaceOf = RuntimeFunction("__nc_interface_of", _ptr, [_ptr, _ptr]);
        var fn = _interfaceOf.Function;
        var (instance, wanted) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var load = BlockOf(fn, "load");
            var scan = BlockOf(fn, "scan");
            var loop = BlockOf(fn, "loop");
            var test = BlockOf(fn, "test");
            var found = BlockOf(fn, "found");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, instance, ""), none, load);
            LLVMPositionBuilderAtEnd(b, load);
            var descriptor = LLVMBuildLoad2(b, _ptr, instance, "");
            var map = LLVMBuildLoad2(b, _ptr, At(b, descriptor, InterfaceMapOffset), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, map, ""), none, scan);
            LLVMPositionBuilderAtEnd(b, scan);
            var count = LLVMBuildLoad2(b, _iptr, map, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var index = LLVMBuildPhi(b, _iptr, "index");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, index, count, ""), test, none);
            LLVMPositionBuilderAtEnd(b, test);
            var pair = LLVMBuildAdd(b, LLVMBuildShl(b, index, PtrInt(1), ""), PtrInt(1), "");
            var key = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, map, [pair], 1, ""), "");
            var next = LLVMBuildAdd(b, index, PtrInt(1), "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, key, wanted, ""), found, loop);
            LLVMAddIncoming(index, [PtrInt(0), next], [scan, test], 2);
            LLVMPositionBuilderAtEnd(b, found);
            LLVMBuildRet(b, LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, map, [LLVMBuildAdd(b, pair, PtrInt(1), "")], 1, ""), ""));
            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
        }
        finally { LLVMDisposeBuilder(b); }
        return _interfaceOf;
    }
}
