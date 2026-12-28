// The element types of arrays at run time (TO-DO "Native C#: Array's Forms of System.Array" and "Native C#: Rectangular Arrays as
// Objects", the user's answer (a); Documents/architecture/object-abi-v1-draft.md, section 4, word 72): each array type's descriptor
// points to a record of its element type, as .NET's method table points to its element type's, which HNIR's ElementTypeCall reads
// for the core's System.Array members that copy, clone and make arrays of element types known only at run time.
// - An element type is the descriptor of its arrays (ElementTypeOp.Of: the array's word 0).
// - The record (ElementRecord), a constant { i64 kind, i64 size, ptr identity, ptr converts }: the kind as HNIR's ElementKinds numbers
//   it; an element's size in bytes, by which NewArray makes an array of the type (__nc_array_new); the element type's identity, what a
//   value of it is recognized by: a reference type's descriptor (desc.Counted for object), an interface's descriptor, a value type's
//   box descriptor (a nullable's, its value type's), null for a value type the image never boxes, of which no object can be; and for an
//   interface, a null-terminated list of the descriptors of the interfaces it converts to (its bases, and the constructions its variance
//   converts it to), null otherwise.
// - Every array type has one in an image other than an executable, whose clients' arrays the core's code may be given; in an
//   executable, only where the program uses ElementTypeCall, and then every interface that is an element type is looked up, so that
//   the interface maps of the types that implement it name it (__nc_element_is, __nc_element_converts).
// - Named finds an element type by its arrays' runtime name among the image's arrays (elem.arrays, the image's own, never exported),
//   inline where it is used: the core's ArrayTypeNamed is a program function, so that a client's asks its own arrays, then the core's.
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>Where an array's descriptor points to its element type's record (ElementRecord), after the element word.</summary>
    int CountedElementType => CountedElement + _ptrSize;

    /// <summary>Whether the module uses ElementTypeCall (lowered so far), and so needs the arrays' records in an executable.</summary>
    bool _usesElementTypes;

    /// <summary>Whether the arrays' descriptors get their records (CompleteElementTypes).</summary>
    bool _elementRecords;

    /// <summary>The element type of each array descriptor ArrayDescriptor made, for its record.</summary>
    readonly Dictionary<IntPtr, HType> _arrayElements = [];

    /// <summary>The records made, by element type, and how many, which names them.</summary>
    readonly Dictionary<HType, IntPtr> _elementRecordsMade = [];

    /// <summary>The image's arrays' table (elem.arrays: the address of { count, descriptors… }), made where Named is used.</summary>
    IntPtr _arraysTable;

    (IntPtr Function, IntPtr Type) _elementIs, _elementConverts, _elementKind, _elementNew;

    /// <summary>An ElementTypeCall: its arguments, then the operation (ElementTypeOp).</summary>
    IntPtr ElementType(ElementTypeCall et)
    {
        _usesElementTypes = true;
        EnsureRuntime();
        var arguments = new IntPtr[et.Arguments.Length];
        for (int i = 0; i < arguments.Length; i++) arguments[i] = Expression(et.Arguments[i]);
        switch (et.Op)
        {
            case ElementTypeOp.Of:
                return LLVMBuildLoad2(_builder, _ptr, NullChecked(arguments[0]), "");
            case ElementTypeOp.Named:
                return ArrayNamed(arguments[0]);
            case ElementTypeOp.Kind:
                return EmitCall(ElementKind().Type, ElementKind().Function, [arguments[0]], mayThrow: false);
            case ElementTypeOp.NewArray:
            {
                // A negative length fails as NewArray's does (C#'s OverflowException).
                var length = LLVMBuildSExt(_builder, arguments[1], _i64, "");
                var ok = NewBlock("length.ok");
                LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.SLT, length, LLVMConstInt(_i64, 0, 0), ""), FailureBlock(Failure.Overflow), ok);
                MoveTo(ok);
                return EmitCall(ElementNew().Type, ElementNew().Function, [arguments[0], length], mayThrow: false);
            }
            case ElementTypeOp.IsInstance:
                return EmitCall(ElementIs().Type, ElementIs().Function, [arguments[0], arguments[1]], mayThrow: false);
            default:
                return EmitCall(ElementConverts().Type, ElementConverts().Function, [arguments[0], arguments[1]], mayThrow: false);
        }
    }

    /// <summary>
    /// Before the interface lookups are completed: whether the arrays get their records (an image other than an executable, or one
    /// that uses ElementTypeCall), and then each interface that is an element type looked up, so that the maps name it.
    /// </summary>
    void CompleteElementTypes()
    {
        _elementRecords = _image != BackendImage.Executable || _usesElementTypes;
        if (!_elementRecords) return;
        foreach (var element in _arrayDescriptors.Keys.ToList())
            if (element is InterfaceType i && _interfaceDefs.ContainsKey(i.Name)) LookupOf(i.Name);
    }

    /// <summary>The record of an array descriptor's element type, for its word 72 (CompleteCountedDescriptors); null for another descriptor.</summary>
    IntPtr ElementRecordOf(IntPtr descriptor) =>
        _elementRecords && _arrayElements.TryGetValue(descriptor, out var element) ? ElementRecord(element) : LLVMConstNull(_ptr);

    /// <summary>The record of an element type (the file's comment): { kind, size, identity, converts }, a constant of the image.</summary>
    IntPtr ElementRecord(HType element)
    {
        if (_elementRecordsMade.TryGetValue(element, out var known)) return known;
        var value = new ArrayType(element).Value;
        var size = LlvmType(value) is { } llvm ? LayoutSize(llvm) : 0;
        IntPtr identity = LLVMConstNull(_ptr), converts = LLVMConstNull(_ptr);
        switch (element)
        {
            case InterfaceType i:
                identity = InterfaceDescriptor(i.Name);
                converts = InterfaceConversions(i);
                break;
            case NullableType n:
                if (_boxDescriptors.TryGetValue(n.Value, out var valueBox)) identity = valueBox;
                break;
            default:
                if (ElementDescriptor(element) is var reference && reference != IntPtr.Zero) identity = reference;
                else if (_boxDescriptors.TryGetValue(element, out var box)) identity = box;
                break;
        }
        var type = LLVMStructTypeInContext(context, [_i64, _i64, _ptr, _ptr], 4, 0);
        var record = LLVMAddGlobal(llvmModule, type, "elem." + _elementRecordsMade.Count);
        LLVMSetInitializer(record, LLVMConstStructInContext(context,
            [LLVMConstInt(_i64, (ulong)ElementKinds.Of(element), 0), LLVMConstInt(_i64, size, 0), identity, converts], 4, 0));
        LLVMSetGlobalConstant(record, 1);
        LLVMSetLinkage(record, LlvmLinkage.Internal);
        return _elementRecordsMade[element] = record;
    }

    /// <summary>
    /// The interfaces an interface's values convert to, as an element type's record lists them: its bases, and the module's other
    /// constructions of its definition that its variance converts it to; a null-terminated constant array of their descriptors.
    /// </summary>
    IntPtr InterfaceConversions(InterfaceType i)
    {
        var targets = new List<string>();
        foreach (var b in BasesOf(i.Name)) if (!targets.Contains(b.Name)) targets.Add(b.Name);
        // Only another specialization of its own definition has it among its variant sources (ConstructionsOf).
        if (_interfaceDefs.TryGetValue(i.Name, out var definition) && definition.Origin is { } origin)
            foreach (var d in ConstructionsOf(origin))
                if (d.Name != i.Name && !targets.Contains(d.Name) && VariantSources(d.Name).Exists(s => s.Name == i.Name)) targets.Add(d.Name);
        var words = targets.Select(InterfaceDescriptor).Append(LLVMConstNull(_ptr)).ToArray();
        var list = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, (ulong)words.Length), "elem.converts." + _elementRecordsMade.Count);
        LLVMSetInitializer(list, LLVMConstArray2(_ptr, words, (ulong)words.Length));
        LLVMSetGlobalConstant(list, 1);
        LLVMSetLinkage(list, LlvmLinkage.Internal);
        return list;
    }

    /// <summary>
    /// The image's arrays' table, once every descriptor is made (LowerModule): elem.arrays holds the address of { count,
    /// descriptors… }, the array descriptors that have records, which Named searches.
    /// </summary>
    void CompleteArraysTable()
    {
        if (_arraysTable == IntPtr.Zero) return;
        var descriptors = _arrayElements.Keys.ToArray();
        var type = LLVMStructTypeInContext(context, [_iptr, LLVMArrayType2(_ptr, (ulong)descriptors.Length)], 2, 0);
        var table = LLVMAddGlobal(llvmModule, type, "elem.arrays.table");
        LLVMSetInitializer(table, LLVMConstStructInContext(context, [PtrInt(descriptors.Length), LLVMConstArray2(_ptr, descriptors, (ulong)descriptors.Length)], 2, 0));
        LLVMSetGlobalConstant(table, 1);
        LLVMSetLinkage(table, LlvmLinkage.Internal);
        LLVMSetInitializer(_arraysTable, table);
    }

    /// <summary>
    /// Named, inline: the descriptor among the image's arrays (elem.arrays) whose name equals the string, or null; inline, so that
    /// each image searches its own (the file's comment).
    /// </summary>
    IntPtr ArrayNamed(IntPtr name)
    {
        if (_arraysTable == IntPtr.Zero)
        {
            _arraysTable = LLVMAddGlobal(llvmModule, _ptr, "elem.arrays");
            LLVMSetInitializer(_arraysTable, LLVMConstNull(_ptr));
            LLVMSetLinkage(_arraysTable, LlvmLinkage.Internal);
        }
        var start = LLVMGetInsertBlock(_builder);
        var scan = NewBlock("named.scan");
        var loop = NewBlock("named.loop");
        var test = NewBlock("named.test");
        var next = NewBlock("named.next");
        var done = NewBlock("named.done");
        var table = LLVMBuildLoad2(_builder, _ptr, _arraysTable, "");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, table, ""), done, scan);
        MoveTo(scan);
        var count = LLVMBuildLoad2(_builder, _iptr, table, "");
        LLVMBuildBr(_builder, loop);
        MoveTo(loop);
        var index = LLVMBuildPhi(_builder, _iptr, "");
        LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.ULT, index, count, ""), test, done);
        MoveTo(test);
        var descriptor = LLVMBuildLoad2(_builder, _ptr, LLVMBuildGEP2(_builder, _ptr, table, [LLVMBuildAdd(_builder, index, PtrInt(1), "")], 1, ""), "");
        var named = LLVMBuildLoad2(_builder, _ptr, At(descriptor, NameOffset), "");
        var same = EmitCall(_equals.Type, _equals.Function, [named, name], mayThrow: false);
        var found = LLVMGetInsertBlock(_builder);
        LLVMBuildCondBr(_builder, same, done, next);
        MoveTo(next);
        var following = LLVMBuildAdd(_builder, index, PtrInt(1), "");
        LLVMBuildBr(_builder, loop);
        LLVMAddIncoming(index, [PtrInt(0), following], [scan, next], 2);
        MoveTo(done);
        var result = LLVMBuildPhi(_builder, _ptr, "");
        LLVMAddIncoming(result, [LLVMConstNull(_ptr), LLVMConstNull(_ptr), descriptor], [start, loop, found], 3);
        return result;
    }

    /// <summary>__nc_element_kind(type): the kind its record names (ElementKinds); -1 for a descriptor without a record.</summary>
    (IntPtr Function, IntPtr Type) ElementKind()
    {
        if (_elementKind.Function != IntPtr.Zero) return _elementKind;
        _elementKind = RuntimeFunction("__nc_element_kind", _i32, [_ptr]);
        var fn = _elementKind.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var load = BlockOf(fn, "load");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entry);
            var record = LLVMBuildLoad2(b, _ptr, At(b, LLVMGetParam(fn, 0), CountedElementType), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, record, ""), none, load);
            LLVMPositionBuilderAtEnd(b, load);
            LLVMBuildRet(b, LLVMBuildTrunc(b, LLVMBuildLoad2(b, _i64, record, ""), _i32, ""));
            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, LLVMConstInt(_i32, unchecked((ulong)-1L), 1));
        }
        finally { LLVMDisposeBuilder(b); }
        return _elementKind;
    }

    /// <summary>__nc_element_new(type, length): a new array of the element type, its elements of the record's size; the length is not negative.</summary>
    (IntPtr Function, IntPtr Type) ElementNew()
    {
        if (_elementNew.Function != IntPtr.Zero) return _elementNew;
        _elementNew = RuntimeFunction("__nc_element_new", _ptr, [_ptr, _i64]);
        var fn = _elementNew.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var descriptor = LLVMGetParam(fn, 0);
            var record = LLVMBuildLoad2(b, _ptr, At(b, descriptor, CountedElementType), "");
            var size = LLVMBuildLoad2(b, _i64, At(b, record, 8), "");
            LLVMBuildRet(b, CallIn(b, _arrayNew, LLVMGetParam(fn, 1), size, descriptor));
        }
        finally { LLVMDisposeBuilder(b); }
        return _elementNew;
    }

    /// <summary>
    /// __nc_element_is(type, object): whether an object, not null, is of the element type: by __nc_assignable for a reference type,
    /// by its interface map for an interface, by its descriptor, the value type's box descriptor itself, for a value type.
    /// </summary>
    (IntPtr Function, IntPtr Type) ElementIs()
    {
        if (_elementIs.Function != IntPtr.Zero) return _elementIs;
        var assignable = Assignable();
        var interfaceOf = InterfaceOf();
        _elementIs = RuntimeFunction("__nc_element_is", _i1, [_ptr, _ptr]);
        var fn = _elementIs.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var (descriptor, instance) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
            var entry = BlockOf(fn, "entry");
            var load = BlockOf(fn, "load");
            var reference = BlockOf(fn, "reference");
            var other = BlockOf(fn, "other");
            var face = BlockOf(fn, "interface");
            var value = BlockOf(fn, "value");
            var no = BlockOf(fn, "no");
            LLVMPositionBuilderAtEnd(b, entry);
            var record = LLVMBuildLoad2(b, _ptr, At(b, descriptor, CountedElementType), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, record, ""), no, load);
            LLVMPositionBuilderAtEnd(b, load);
            var kind = LLVMBuildLoad2(b, _i64, record, "");
            var identity = LLVMBuildLoad2(b, _ptr, At(b, record, 16), "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, kind, LLVMConstInt(_i64, ElementKinds.Reference, 0), ""), reference, other);
            LLVMPositionBuilderAtEnd(b, reference);
            LLVMBuildRet(b, CallIn(b, assignable, instance, identity));
            LLVMPositionBuilderAtEnd(b, other);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, kind, LLVMConstInt(_i64, ElementKinds.Interface, 0), ""), face, value);
            LLVMPositionBuilderAtEnd(b, face);
            LLVMBuildRet(b, LLVMBuildIsNotNull(b, CallIn(b, interfaceOf, instance, identity), ""));
            LLVMPositionBuilderAtEnd(b, value);
            var exact = LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, instance, ""), identity, "");
            LLVMBuildRet(b, LLVMBuildAnd(b, exact, LLVMBuildIsNotNull(b, identity, ""), ""));
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _elementIs;
    }

    /// <summary>
    /// __nc_element_converts(from, to): whether a value of one element type converts to the other by reference or by boxing, as
    /// .NET's CanCastTo of two element types: the same type; anything to object; a reference type to another by __nc_assignable,
    /// its record's identity word taken as an object's descriptor; a reference type other than object, or a value type the image
    /// boxes (not a nullable), to an interface its descriptor's interface map names; an interface to one its record lists.
    /// </summary>
    (IntPtr Function, IntPtr Type) ElementConverts()
    {
        if (_elementConverts.Function != IntPtr.Zero) return _elementConverts;
        var assignable = Assignable();
        var interfaceOf = InterfaceOf();
        _elementConverts = RuntimeFunction("__nc_element_converts", _i1, [_ptr, _ptr]);
        var fn = _elementConverts.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var (from, to) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
            var entry = BlockOf(fn, "entry");
            var records = BlockOf(fn, "records");
            var load = BlockOf(fn, "load");
            var notObject = BlockOf(fn, "not.object");
            var references = BlockOf(fn, "references");
            var notReferences = BlockOf(fn, "not.references");
            var toInterface = BlockOf(fn, "to.interface");
            var fromInterface = BlockOf(fn, "from.interface");
            var scan = BlockOf(fn, "scan");
            var listed = BlockOf(fn, "listed");
            var nextListed = BlockOf(fn, "next.listed");
            var fromOther = BlockOf(fn, "from.other");
            var mapped = BlockOf(fn, "mapped");
            var yes = BlockOf(fn, "yes");
            var no = BlockOf(fn, "no");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, from, to, ""), yes, records);
            LLVMPositionBuilderAtEnd(b, records);
            var fromRecord = LLVMBuildLoad2(b, _ptr, At(b, from, CountedElementType), "");
            var toRecord = LLVMBuildLoad2(b, _ptr, At(b, to, CountedElementType), "");
            LLVMBuildCondBr(b, LLVMBuildOr(b, LLVMBuildIsNull(b, fromRecord, ""), LLVMBuildIsNull(b, toRecord, ""), ""), no, load);
            LLVMPositionBuilderAtEnd(b, load);
            var fromKind = LLVMBuildLoad2(b, _i64, fromRecord, "");
            var toKind = LLVMBuildLoad2(b, _i64, toRecord, "");
            var fromIdentityWord = At(b, fromRecord, 16);
            var fromIdentity = LLVMBuildLoad2(b, _ptr, fromIdentityWord, "");
            var toIdentity = LLVMBuildLoad2(b, _ptr, At(b, toRecord, 16), "");
            var toReference = LLVMBuildICmp(b, LlvmIntPredicate.EQ, toKind, LLVMConstInt(_i64, ElementKinds.Reference, 0), "");
            // Anything converts to object.
            LLVMBuildCondBr(b, LLVMBuildAnd(b, toReference, LLVMBuildICmp(b, LlvmIntPredicate.EQ, toIdentity, _countedRoot, ""), ""), yes, notObject);
            LLVMPositionBuilderAtEnd(b, notObject);
            var fromReference = LLVMBuildICmp(b, LlvmIntPredicate.EQ, fromKind, LLVMConstInt(_i64, ElementKinds.Reference, 0), "");
            LLVMBuildCondBr(b, LLVMBuildAnd(b, fromReference, toReference, ""), references, notReferences);
            // Two reference types: the identity word as an object whose descriptor it is.
            LLVMPositionBuilderAtEnd(b, references);
            LLVMBuildRet(b, CallIn(b, assignable, fromIdentityWord, toIdentity));
            LLVMPositionBuilderAtEnd(b, notReferences);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, toKind, LLVMConstInt(_i64, ElementKinds.Interface, 0), ""), toInterface, no);
            LLVMPositionBuilderAtEnd(b, toInterface);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, fromKind, LLVMConstInt(_i64, ElementKinds.Interface, 0), ""), fromInterface, fromOther);
            // An interface to another: one its record lists.
            LLVMPositionBuilderAtEnd(b, fromInterface);
            var list = LLVMBuildLoad2(b, _ptr, At(b, fromRecord, 16 + _ptrSize), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, list, ""), no, scan);
            LLVMPositionBuilderAtEnd(b, scan);
            var index = LLVMBuildPhi(b, _iptr, "");
            var target = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, list, [index], 1, ""), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, target, ""), no, listed);
            LLVMPositionBuilderAtEnd(b, listed);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, target, toIdentity, ""), yes, nextListed);
            LLVMPositionBuilderAtEnd(b, nextListed);
            var following = LLVMBuildAdd(b, index, PtrInt(1), "");
            LLVMBuildBr(b, scan);
            LLVMAddIncoming(index, [PtrInt(0), following], [fromInterface, nextListed], 2);
            // A reference type but object, or a value type the image boxes but a nullable, to an interface its map names.
            LLVMPositionBuilderAtEnd(b, fromOther);
            var mappable = LLVMBuildAnd(b, LLVMBuildIsNotNull(b, fromIdentity, ""),
                LLVMBuildAnd(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, fromIdentity, _countedRoot, ""),
                    LLVMBuildICmp(b, LlvmIntPredicate.NE, fromKind, LLVMConstInt(_i64, ElementKinds.Nullable, 0), ""), ""), "");
            LLVMBuildCondBr(b, mappable, mapped, no);
            LLVMPositionBuilderAtEnd(b, mapped);
            LLVMBuildRet(b, LLVMBuildIsNotNull(b, CallIn(b, interfaceOf, fromIdentityWord, toIdentity), ""));
            LLVMPositionBuilderAtEnd(b, yes);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _elementConverts;
    }
}
