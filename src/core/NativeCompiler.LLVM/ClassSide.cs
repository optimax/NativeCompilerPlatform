using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

// The class side (Documents/architecture/object-model-v1-draft.md, sections 4.1 to 4.4 and 4.10; the object ABI's version 4,
// word -16 as version 5 has it, Documents/architecture/object-abi-v1-draft.md, sections 4 and 10): every class's descriptor,
// whatever language made it, has words below word 0, at fixed offsets, its global holding them from its lowest word up and then
// the words from 0:
// -  -8  the type's reference map where the module uses regions (Regions.cs), null otherwise;
// - -16  the instance size, the bytes the platform allocates for an object of the class, its hidden COM fields (Com.cs) included;
// - -24  the address of the class's type information (ClassDef.TypeInfo), null for none;
// - -32  its interface table, { count, (interface descriptor, table, getter)... }: the interfaces with a GUID it lists, a COM
//        one with the backend's getter (ComGetter), then those it delegates (ClassDef.Delegations), each with its getter;
// - -40  its message table, { count, (id, function)... } (ClassDef.Messages);
// - -48  its allocator (handle, memory), which makes an object as New does before its constructor, or begins one in the memory
//        given (the object ABI's version 8): __alloc.<class>, or the image's one __nc_alloc for a class that needs none of its own;
// - -56  its table of the constructors a handle makes its objects by, { count, (parameters' key, function)... }, where only
//        constructors of its own make them (ClassDef.OwnConstructors; the object ABI's version 6), null otherwise;
// - -64 - 8k  class-side slot k: its class-side virtual functions, its base's slots first (DeclareClasses).
// The tables and the allocator are written in every image but an executable, which writes them only where its module reads
// them (BodySurvey): a C# program pays the seven words per class and nothing more. A class handle is the descriptor's address;
// ClassHandleCall's operations read these words, the tables through runtime functions written once per image where used.
sealed partial class Lowering
{
    /// <summary>The class side's words below word 0 (the draft's section 4.1).</summary>
    int InstanceSizeOffset => -2 * _ptrSize;
    int TypeInfoOffset => -3 * _ptrSize;
    int InterfaceTableOffset => -4 * _ptrSize;
    int MessageTableOffset => -5 * _ptrSize;
    int AllocatorOffset => -6 * _ptrSize;
    int ConstructorTableOffset => -7 * _ptrSize;
    int ClassSlotsOffset => -8 * _ptrSize;

    /// <summary>The bytes of an interface table's entry (interface descriptor, table, getter), a message table's (id, function) and a constructor table's (key, function).</summary>
    int InterfaceEntryBytes => 3 * _ptrSize;
    int MessageEntryBytes => 2 * _ptrSize;
    int ConstructorEntryBytes => 2 * _ptrSize;

    /// <summary>Each class descriptor's global (ClassDescriptorGlobal), by the descriptor's address in it.</summary>
    readonly Dictionary<IntPtr, IntPtr> _classDescriptorGlobals = [];

    /// <summary>
    /// A class's descriptor's global, internal and constant: { class-side slots from the last to the first, constructor table,
    /// allocator, message table, interface table, type information, instance size, reference map, the words from 0 }; the
    /// descriptor is the address of word 0. Among the descriptors' section where the module uses regions, as DescriptorGlobal's.
    /// </summary>
    IntPtr ClassDescriptorGlobal(ClassInfo info, IntPtr descriptorType)
    {
        var prefixed = LLVMStructTypeInContext(context, [LLVMArrayType2(_ptr, (ulong)info.ClassSide.Count), _ptr, _ptr, _ptr, _ptr, _ptr, _iptr, _ptr, descriptorType], 9, 0);
        var global = LLVMAddGlobal(llvmModule, prefixed, "desc." + info.Def.Name);
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(global, UsesRegions && DescriptorsWritable ? 0 : 1);
        if (UsesRegions) LLVMSetSection(global, _isMachO ? "__DATA,__ncdesc" : _isElf ? "nc_desc" : DescriptorSection + "$m");
        var descriptor = LLVMConstInBoundsGEP2(prefixed, global, [LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 8, 0)], 2);
        _classDescriptorGlobals[descriptor] = global;
        return descriptor;
    }

    /// <summary>A class's descriptor's words: its class side (the draft's section 4.1), then the words from 0 given.</summary>
    void InitializeClassDescriptor(ClassInfo info, IntPtr words)
    {
        var executable = _image == BackendImage.Executable;
        var slots = new IntPtr[info.ClassSide.Count];
        for (int k = 0; k < slots.Length; k++) slots[slots.Length - 1 - k] = _functions[info.ClassSide[k]].Value;
        var map = !UsesRegions ? LLVMConstNull(_ptr) : ClassMap(info) is var own && own != IntPtr.Zero ? own : ReferenceMap(0, []);
        IntPtr[] parts =
        [
            LLVMConstArray2(_ptr, slots, (ulong)slots.Length),
            _constructorTables.TryGetValue(info.Def.Name, out var constructors) ? constructors : LLVMConstNull(_ptr),
            !executable || Survey.MakesThroughHandles ? Allocator(info) : LLVMConstNull(_ptr),
            !executable || Survey.Dispatches ? MessageTable(info) : LLVMConstNull(_ptr),
            !executable || Survey.FindsInterfaces ? InterfaceTable(info) : LLVMConstNull(_ptr),
            info.Def.TypeInfo is { } typeInfo && _globals.TryGetValue(typeInfo, out var global) ? global.Global : LLVMConstNull(_ptr),
            PtrUInt(InstanceSize(info)),
            map,
            words,
        ];
        LLVMSetInitializer(_classDescriptorGlobals[info.Descriptor], LLVMConstStructInContext(context, parts, (uint)parts.Length, 0));
    }

    /// <summary>
    /// A class's instance size (word -16; the object ABI's version 5): the bytes the platform allocates for an object of the
    /// class, its struct's whole size: the header (the descriptor, a counted class's count), its bases' fields and its own, and
    /// the hidden COM fields (Com.cs), as the user's answer (b) to the object model draft's question 7 has it; a multiple of 8,
    /// the struct's alignment. Allocate and AllocateInRegion ask the heap and the region for this many bytes, so the word and
    /// what New makes cannot differ.
    /// </summary>
    ulong InstanceSize(ClassInfo info) => LayoutSize(info.Struct);

    /// <summary>The type of an allocator (word -48; the object ABI's version 8): (handle, memory) to the object.</summary>
    IntPtr AllocatorType => LLVMFunctionType(_ptr, [_ptr, _ptr], 2, 0);

    /// <summary>
    /// A class's allocator (word -48; the object ABI's version 8), of the handle and the memory, null where the allocator takes its
    /// own: the image's one allocator where the class needs none of its own (SharedAllocator), else __alloc.&lt;class&gt;(handle,
    /// memory): without memory a new object of the class, as New makes one before its constructor (Allocate: zeroed, its descriptor
    /// set, a counted class's count 1, its hidden COM fields set, in the thread's region where the module uses regions, its fields of
    /// structs that name a value initializer begun); with it, the same begun in the instance size's bytes there, zeroed, never a
    /// region's (Begun; the object model draft, section 6.5), but for a counted class, whose objects their count frees onto the
    /// heap, which fails fast. The handle is the class's own; another image's class's is that image's (Images.cs).
    /// </summary>
    IntPtr Allocator(ClassInfo info)
    {
        if (SharedAllocation(info)) return SharedAllocator();
        var name = "__alloc." + info.Def.Name;
        var fn = LLVMAddFunction(llvmModule, name, AllocatorType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        LowerBackendFunction(fn, name, new ClassType(info.Def.Name), () =>
        {
            var memory = LLVMGetParam(fn, 1);
            var given = NewBlock("alloc.given");
            var taken = NewBlock("alloc.taken");
            LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, memory, ""), taken, given);
            MoveTo(taken);
            LLVMBuildRet(_builder, Allocate(info));
            MoveTo(given);
            if (info.Def.Counted)
            {
                FailFastHere($"An object of {info.Def.RuntimeName ?? info.Def.Name}, a counted class, is begun in memory given, which its count would free");
                return;
            }
            LLVMBuildMemSet(_builder, memory, LLVMConstInt(_i8, 0, 0), LLVMConstInt(_i64, InstanceSize(info), 0), 1);
            LLVMBuildRet(_builder, Begun(info, memory));
        });
        return fn;
    }

    /// <summary>
    /// Whether a class's word -48 is its image's one allocator (SharedAllocator; the object model draft, section 6.5): a class that is
    /// not counted, lists no COM interface, nor does a base (no hidden COM field to set), and has no field to begin, its bases' none,
    /// in a module without regions or in a multi-image build (where SharedAllocator allocates through __nc_region_alloc_current).
    /// </summary>
    bool SharedAllocation(ClassInfo info) => !info.Def.Counted && info.FieldsBegun == IntPtr.Zero && (!UsesRegions || _image != BackendImage.Executable) && AllComInterfaces(info.Def.Name).Count == 0;

    IntPtr _sharedAllocator;

    /// <summary>
    /// __nc_alloc(handle, memory), the image's one allocator of the classes that need none of their own (SharedAllocation): the
    /// instance size read from the handle's word -16; without memory, as many zeroed bytes of the process heap (a trap where it has
    /// none, as Allocate's), with it, as many bytes there zeroed; the handle stored at word 0. Written once per image where a
    /// descriptor names it, the image's own, neither exported nor imported (Images.cs' ImageOwn).
    /// </summary>
    IntPtr SharedAllocator()
    {
        if (_sharedAllocator != IntPtr.Zero) return _sharedAllocator;
        var fn = _sharedAllocator = RuntimeFunction("__nc_alloc", _ptr, [_ptr, _ptr]).Function;
        LowerBackendFunction(fn, "__nc_alloc", ClassHandleCall.Address, () =>
        {
            var (handle, memory) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
            var rawSize = LLVMBuildLoad2(_builder, _iptr, At(handle, InstanceSizeOffset), "");
            var size = _isX86 ? LLVMBuildZExt(_builder, rawSize, _i64, "") : rawSize;
            var given = NewBlock("alloc.given");
            var taken = NewBlock("alloc.taken");
            var begun = NewBlock("alloc.begun");
            LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, memory, ""), taken, given);
            MoveTo(taken);
            IntPtr allocated, allocatedFrom;
            if (UsesRegions)
            {
                var allocCurrent = RegionAllocCurrent();
                allocated = EmitCall(allocCurrent.Type, allocCurrent.Function, [size], mayThrow: false);
                allocatedFrom = LLVMGetInsertBlock(_builder);
                LLVMBuildBr(_builder, begun);
            }
            else
            {
                allocated = OsHeapAllocZero(_builder, size);
                var ok = NewBlock("alloc.ok");
                LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, allocated, ""), TrapBlock(), ok);
                MoveTo(ok);
                allocatedFrom = ok;
                LLVMBuildBr(_builder, begun);
            }
            MoveTo(given);
            LLVMBuildMemSet(_builder, memory, LLVMConstInt(_i8, 0, 0), size, 1);
            LLVMBuildBr(_builder, begun);
            MoveTo(begun);
            var instance = LLVMBuildPhi(_builder, _ptr, "instance");
            LLVMAddIncoming(instance, [allocated, memory], [allocatedFrom, given], 2);
            LLVMBuildStore(_builder, handle, instance);
            LLVMBuildRet(_builder, instance);
        });
        return fn;
    }

    /// <summary>
    /// An allocator the backend writes, of (handle, memory), lowered with the lowering's own builder and a FunctionState of its own, as a
    /// function of the module is, so that Allocate, CallImport and the failures' blocks work in it; the function being lowered, if any, after.
    /// </summary>
    void LowerBackendFunction(IntPtr fn, string name, HType result, Action body)
    {
        var hnir = new Function(name, FunctionKind.Static, null, [new Parameter("handle", ClassHandleCall.Address), new Parameter("memory", ClassHandleCall.Address)],
            result, [], Block.Of());
        var (outerFunction, outerBuilder, outerWhere) = (_f, _builder, _where);
        _where = name;
        _f = new FunctionState(fn, hnir);
        _builder = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(_builder, LLVMAppendBasicBlockInContext(context, fn, "entry"));
            body();
        }
        finally
        {
            LLVMDisposeBuilder(_builder);
            (_f, _builder, _where) = (outerFunction, outerBuilder, outerWhere);
        }
    }

    /// <summary>
    /// A class's message table (word -40), table.messages.&lt;class&gt;: { count, (id, function)... }, its own message methods in
    /// its ClassDef's order, each id a 64-bit word, a virtual method's entry its thunk (Thunk), so that an override is called;
    /// null for none. A constant of the image, neither exported nor imported (ImageOwn).
    /// </summary>
    IntPtr MessageTable(ClassInfo info)
    {
        var messages = info.Def.Messages;
        if (messages.IsEmpty) return LLVMConstNull(_ptr);
        var entryType = LLVMStructTypeInContext(context, [_iptr, _ptr], 2, 0);
        var entries = new IntPtr[messages.Length];
        for (int i = 0; i < entries.Length; i++)
            entries[i] = LLVMConstStructInContext(context, [PtrInt(messages[i].Id), Entered(messages[i].Function)], 2, 0);
        return TableGlobal("table.messages." + info.Def.Name, LLVMConstArray2(entryType, entries, (ulong)entries.Length), LLVMArrayType2(entryType, (ulong)entries.Length), entries.Length);
    }

    /// <summary>
    /// A class's interface table (word -32), table.guid.&lt;class&gt;: { count, (interface descriptor, table, getter)... }, the
    /// interfaces with a GUID its ClassDef lists, in its order, each with the class's table for it and no getter, a COM interface
    /// with no table and the backend's getter (ComGetter); then those it delegates, each with its getter (the draft's section
    /// 4.7); null for none. A constant of the image, neither exported nor imported (ImageOwn).
    /// </summary>
    IntPtr InterfaceTable(ClassInfo info)
    {
        var words = new List<IntPtr>();
        var name = info.Def.Name;
        foreach (var listed in info.Def.Interfaces.Distinct())
        {
            if (!_interfaceDefs.TryGetValue(listed, out var definition) || (definition.Guid ?? definition.ComId) is null) continue;
            var com = definition.ComId is not null;
            words.AddRange([InterfaceDescriptor(listed), com ? LLVMConstNull(_ptr) : TableFor(name, listed), com ? ComGetter(name, listed) : LLVMConstNull(_ptr)]);
        }
        foreach (var delegated in info.Def.Delegations)
            words.AddRange([InterfaceDescriptor(delegated.Interface), LLVMConstNull(_ptr), _functions[delegated.Getter].Value]);
        if (words.Count == 0) return LLVMConstNull(_ptr);
        return TableGlobal("table.guid." + name, LLVMConstArray2(_ptr, [.. words], (ulong)words.Count), LLVMArrayType2(_ptr, (ulong)words.Count), words.Count / 3);
    }

    /// <summary>Each class's table of the constructors a handle makes its objects by (word -56; PrepareConstructorTables), by the class's name.</summary>
    readonly Dictionary<string, IntPtr> _constructorTables = new(StringComparer.Ordinal);

    /// <summary>
    /// The tables of the constructors a handle makes a class's objects by (word -56; ClassDef.OwnConstructors; the draft's section
    /// 4.5), table.constructors.&lt;class&gt;: { count, (parameters' key, function)... }, each function what New runs for the
    /// constructor (ConstructingByRoles), for each class of the image that has OwnConstructors, empty for one that has no such
    /// constructor; written where the allocators are (section 4.1). Made before the constructors' wrappers are lowered
    /// (CompleteConstructing). A constant of the image, neither exported nor imported (ImageOwn).
    /// </summary>
    void PrepareConstructorTables()
    {
        if (_image == BackendImage.Executable && !Survey.MakesThroughHandles) return;
        foreach (var (info, _, _, _) in _classDescriptors)
        {
            if (info.Def.OwnConstructors is not { } own) continue;
            var words = new List<IntPtr>();
            foreach (var k in own.Constructors) words.AddRange([ParametersKey(_all[k]), _functions[ConstructingByRoles(info.Def.Name, k)].Value]);
            var name = "table.constructors." + info.Def.Name;
            _constructorTables[info.Def.Name] = TableGlobal(name, LLVMConstArray2(_ptr, [.. words], (ulong)words.Count), LLVMArrayType2(_ptr, (ulong)words.Count), words.Count / 2);
        }
    }

    readonly Dictionary<string, IntPtr> _parametersKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// The key of a constructor's parameters (OwnConstructors.Signature) in a constructor table: the first 16 bytes of the SHA-256 of
    /// their text, a constant of the image compared 16 bytes at a time as a GUID is (SameGuid), so that images agree on it.
    /// </summary>
    IntPtr ParametersKey(Function constructor)
    {
        var signature = OwnConstructors.Signature(constructor.Parameters);
        if (_parametersKeys.TryGetValue(signature, out var known)) return known;
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(signature));
        Array.Resize(ref bytes, 16);
        var global = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, 16), "key.constructor." + System.Convert.ToHexString(bytes));
        LLVMSetInitializer(global, LLVMConstArray2(_i8, [.. bytes.Select(b => LLVMConstInt(_i8, b, 0))], 16));
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(global, 1);
        return _parametersKeys[signature] = global;
    }

    /// <summary>A table global, internal and constant: { count, entries }.</summary>
    IntPtr TableGlobal(string name, IntPtr entries, IntPtr entriesType, int count)
    {
        var type = LLVMStructTypeInContext(context, [_iptr, entriesType], 2, 0);
        var table = LLVMAddGlobal(llvmModule, type, name);
        LLVMSetInitializer(table, LLVMConstStructInContext(context, [PtrInt(count), entries], 2, 0));
        LLVMSetGlobalConstant(table, 1);
        LLVMSetLinkage(table, LlvmLinkage.Internal);
        return table;
    }

    /// <summary>The function a table's entry calls: the function itself, or a virtual one's thunk, which calls the object's override (Thunk).</summary>
    IntPtr Entered(string function) => _functions[function].Hnir.Kind == FunctionKind.Virtual ? Thunk(function) : _functions[function].Value;

    /// <summary>
    /// __com.&lt;class&gt;|&lt;interface&gt;(object, out), the getter of a COM interface's entry in a class's interface table: the
    /// object's COM reference for it, the address of its hidden field (ComField), retained through its table's AddRef and stored
    /// where out points, the reference there before released; true.
    /// </summary>
    IntPtr ComGetter(string className, string listed)
    {
        var name = "__com." + className + "|" + listed;
        if (LLVMGetNamedFunction(llvmModule, name) is var known && known != IntPtr.Zero) return known;
        var type = LLVMFunctionType(_i1, [_ptr, _ptr], 2, 0);
        var fn = LLVMAddFunction(llvmModule, name, type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var (info, field) = ComField(className, listed);
        var (addRef, release) = (ComAddRef, ComRelease);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var (instance, place) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
            var reference = LLVMBuildStructGEP2(b, info.Struct, instance, info.IndexOf(field), "");
            CallIn(b, addRef, reference);
            var old = LLVMBuildLoad2(b, _ptr, place, "");
            LLVMBuildStore(b, reference, place);
            CallIn(b, release, old);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return fn;
    }

    /// <summary>The address of a class-side function's slot in a descriptor (DeclareClasses): -64 - 8k.</summary>
    IntPtr ClassSideSlot(IntPtr descriptor, string function) => At(descriptor, ClassSlotsOffset - _ptrSize * _classSlots[function]);

    /// <summary>
    /// The function New runs to construct an object of an exact class: the constructor given, of the class or a base, or for a
    /// Constructs function the one the class's VMT holds in its slot (the draft's section 4.2).
    /// </summary>
    string ConstructorOf(string className, string constructor) =>
        _all[constructor].Kind == FunctionKind.Virtual && _slots.TryGetValue(constructor, out var slot) ? _classes[className].Vmt[slot] : constructor;

    /// <summary>
    /// The override a class's NewInstance slot holds (RootRoles.NewInstance; the object model draft, section 6.5, part B), which New and
    /// CopyOf of the class, exact, call directly with its handle for their object: the function in its class side's slot of its root's
    /// NewInstance, named by its declarations for another image's class as its VMT's are; null where the slot holds the root's own
    /// function, whose object the platform makes inline in its place, or no root of the class names the role.
    /// </summary>
    string? NewInstanceOverride(string className)
    {
        if (RoleOf(className, RootRoles.NewInstance) is not { } role || !_classSlots.TryGetValue(role, out var slot)) return null;
        var held = _classes[className].ClassSide[slot];
        return held == role ? null : held;
    }

    /// <summary>
    /// The root's NewInstance whose class-side slot NewThrough without InstanceOnly calls through the handle for its object (the object
    /// model draft, section 6.5, part B): the role's function of the handle's class's root, in any image but an executable, whose classes
    /// may be another image's, and in an executable where some class's slot holds an override of it; null otherwise, the allocator called.
    /// </summary>
    string? NewInstanceThrough(string handleClass)
    {
        if (RoleOf(handleClass, RootRoles.NewInstance) is not { } role || !_classSlots.ContainsKey(role)) return null;
        if (_image != BackendImage.Executable) return role;
        if (_overriddenNewInstances is null)
        {
            _overriddenNewInstances = new HashSet<string>(StringComparer.Ordinal);
            foreach (var info in _classes.Values)
                if (NewInstanceOverride(info.Def.Name) is not null) _overriddenNewInstances.Add(RoleOf(info.Def.Name, RootRoles.NewInstance)!);
        }
        return _overriddenNewInstances.Contains(role) ? role : null;
    }

    HashSet<string>? _overriddenNewInstances;

    /// <summary>
    /// The object the override a class's NewInstance slot holds gives (NewInstanceOverride), called directly with the class's handle: taken
    /// as it is, unchecked, as Delphi takes NewInstance's result (a single instance, an object of a derived class); null failing as a null
    /// reference before anything runs on it.
    /// </summary>
    IntPtr NewInstanceOf(string over, ClassInfo info)
    {
        var made = _functions[over];
        return NullChecked(EmitCall(made.Type, made.Value, [info.Descriptor]));
    }

    /// <summary>
    /// NewThrough (the draft's section 4.4): the handle, then the arguments, then the handle's null check; the object made by the
    /// allocator in the handle's descriptor (word -48), then constructed as New constructs one: a constructor that is not virtual
    /// as New runs it (ConstructingByRoles), or, on an object of a class whose own constructors alone make it, below the class that
    /// declares the constructor, as what __nc_constructor_of finds in its place (sections 4.5 and 6.4); a Constructs function through
    /// the new object's VMT, by $newthrough.&lt;constructor&gt; where the root has construction roles or the module an exception class
    /// to catch (ConstructingThrough), else directly. With InstanceOnly, none of the root's roles (section 4.4): a constructor that is
    /// not virtual as New with InstanceOnly runs it (Constructing), without the walk of the constructor tables, whose entries run the
    /// roles (section 6.5), a Constructs function by $newthrough.instance.&lt;constructor&gt;. The allocator is given no memory. Without
    /// InstanceOnly, under a root that names NewInstance, the object is its class-side slot's function's, called with the handle, a null
    /// result failing as a null reference, where an image may hold an override of it (NewInstanceThrough; section 6.5, part B).
    /// </summary>
    IntPtr NewThroughHandle(NewThrough nt)
    {
        var handleClass = ((ClassHandleType)TypeOf(nt.Handle)).Class;
        var handle = Expression(nt.Handle);
        var arguments = Arguments(_all[nt.Constructor], nt.Arguments, 1);
        NullChecked(handle);
        IntPtr instance;
        if (!nt.InstanceOnly && NewInstanceThrough(handleClass) is { } newInstance)
        {
            var slotted = _functions[newInstance];
            instance = NullChecked(EmitCall(slotted.Type, LLVMBuildLoad2(_builder, _ptr, ClassSideSlot(handle, newInstance), ""), [handle]));
        }
        else
        {
            var allocator = LLVMBuildLoad2(_builder, _ptr, At(handle, AllocatorOffset), "");
            // The allocator raises only where it begins a field whose value initializer raises (Allocate), which a class of the module may.
            instance = EmitCall(AllocatorType, allocator, [handle, LLVMConstNull(_ptr)], mayThrow: _beginsFields);
        }
        if (ConstructingThrough(handleClass, nt.Constructor, nt.InstanceOnly) is { } wrapper)
        {
            var constructing = _functions[wrapper];
            var function = constructing.Value;
            if (_all[nt.Constructor].Kind != FunctionKind.Virtual && OwnConstructorsMet && !nt.InstanceOnly)
            {
                var walk = ConstructorOfWalk();
                var named = _all[nt.Constructor];
                // The class that declares the constructor named (its owner, the handle's class or a base, NCP0016): the walk stops there.
                var declaring = _classes[named.Owner!].Descriptor;
                var refusing = _functions[Refusing(nt.Constructor, RoleOf(handleClass, RootRoles.FreeInstance))].Value;
                var own = EmitCall(walk.Type, walk.Function, [instance, ParametersKey(named), refusing, declaring], mayThrow: false);
                function = LLVMBuildSelect(_builder, LLVMBuildIsNull(_builder, own, ""), function, own, "");
            }
            EmitCall(constructing.Type, function, [instance, .. arguments]);
        }
        else
        {
            var target = _functions[nt.Constructor];
            var descriptor = LLVMBuildLoad2(_builder, _ptr, instance, "");
            var function = LLVMBuildLoad2(_builder, _ptr, At(descriptor, VmtOffset + _ptrSize * _slots[nt.Constructor]), "");
            EmitCall(target.Type, function, [instance, .. arguments]);
        }
        return instance;
    }

    /// <summary>
    /// BeginInstance (the draft's section 6.5): the handle, then the memory where it is given, then their null checks; the object
    /// begun by the allocator in the handle's descriptor (word -48), given the memory, or null, so that it takes its own, as
    /// NewThrough's; no constructor and no role runs.
    /// </summary>
    IntPtr BeginInstanceThroughHandle(BeginInstance bi)
    {
        var handle = Expression(bi.Handle);
        var memory = bi.Memory is null ? LLVMConstNull(_ptr) : Expression(bi.Memory);
        NullChecked(handle);
        if (bi.Memory is not null) NullChecked(memory);
        var allocator = LLVMBuildLoad2(_builder, _ptr, At(handle, AllocatorOffset), "");
        return EmitCall(AllocatorType, allocator, [handle, memory], mayThrow: _beginsFields);
    }

    /// <summary>
    /// What NewThrough runs on its new object: for a constructor that is not virtual, what New runs (ConstructingByRoles); for a
    /// Constructs function, $newthrough.&lt;constructor&gt;, HNIR the backend writes as it writes $construct.&lt;constructor&gt;, the
    /// constructor called through the object's VMT: Constructing, the constructor and Constructed in a try whose catch, of every
    /// exception (the module's root), runs Unconstructed, or Free where the root names none, and throws on ("Across" slice 5);
    /// where the root names no role, as $new.&lt;constructor&gt;, a catch of the handler's exception class that frees the object with
    /// InstanceOnly and throws on. Null where neither applies: the constructor called through the VMT directly. With
    /// <paramref name="instanceOnly"/> (NewThrough.InstanceOnly), no role, as New's: for a constructor that is not virtual what New with
    /// InstanceOnly runs (Constructing), for a Constructs function $newthrough.instance.&lt;constructor&gt;, as where the root names none.
    /// </summary>
    string? ConstructingThrough(string className, string constructor, bool instanceOnly)
    {
        if (_all[constructor].Kind != FunctionKind.Virtual) return instanceOnly ? Constructing(constructor) : ConstructingByRoles(className, constructor);
        var before = instanceOnly ? null : RoleOf(className, RootRoles.Constructing);
        var after = instanceOnly ? null : RoleOf(className, RootRoles.Constructed);
        var failed = instanceOnly ? null : RoleOf(className, RootRoles.Unconstructed);
        var roles = before is not null || after is not null || failed is not null;
        var handled = module.UnhandledHandler is { } handler ? ((ClassType)_all[handler].Parameters[0].Type).Name : null;
        var caught = roles ? module.RootClass ?? handled : handled;
        if (!roles && caught is null) return null;
        var name = (instanceOnly ? "$newthrough.instance." : "$newthrough.") + constructor;
        if (_functions.ContainsKey(name)) return name;
        var target = _functions[constructor];
        var parameters = target.Hnir.Parameters;
        Expr self = new ParamRef(parameters[0].Name);
        Stmt Run(string role) => new ExprStmt(new Call(role, [self]));
        var body = new List<Stmt>();
        if (before is not null) body.Add(Run(before));
        var constructing = new List<Stmt> { new ExprStmt(new VirtualCall(constructor, [.. parameters.Select(p => (Expr)new ParamRef(p.Name))])) };
        if (after is not null) constructing.Add(Run(after));
        if (caught is null) body.AddRange(constructing);
        else body.Add(new Try(new Block([.. constructing]), [new Catch(caught, null, null, Block.Of(failed is not null ? Run(failed) : new Free(self) { InstanceOnly = !roles }, new Rethrow()))], null));
        var wrapper = new Function(name, FunctionKind.Static, null, parameters, HType.Void, [], new Block([.. body]));
        var fn = LLVMAddFunction(llvmModule, name, target.Type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _functions[name] = (fn, target.Type, wrapper);
        _constructingPending.Add(wrapper);
        return name;
    }

    bool? _ownConstructorsMet;

    /// <summary>
    /// Whether an object NewThrough makes may be of a class whose own constructors alone make it (ClassDef.OwnConstructors): in any
    /// image but an executable, whose classes may be another image's; in an executable, where its module has such a class.
    /// </summary>
    bool OwnConstructorsMet => _ownConstructorsMet ??= _image != BackendImage.Executable || module.Classes.Any(c => c.OwnConstructors is not null);

    /// <summary>
    /// $refuse.&lt;constructor&gt;, HNIR the backend writes, of the constructor's parameters: what NewThrough runs on an object of a
    /// class whose own constructors alone make it where none of them has the constructor's parameters (the draft's section 4.5):
    /// the platform's refusal at run time (Failure.NotSupported), the module's thrower called with the object and the reason, else
    /// the failure's class made and thrown, else a fast fail; in a try whose catch, of the module's root or of its handler's class,
    /// frees the object, on which no constructor ran, with InstanceOnly, and throws on. Where the handle's class's root names FreeInstance
    /// (<paramref name="freeInstance"/>; the object model draft, section 6.5, part B), the object, which its NewInstance made, is freed by
    /// a virtual call of it instead, $refuse.&lt;constructor&gt;|&lt;FreeInstance&gt;.
    /// </summary>
    string Refusing(string constructor, string? freeInstance)
    {
        var name = "$refuse." + constructor + (freeInstance is null ? "" : "|" + freeInstance);
        if (_functions.ContainsKey(name)) return name;
        var target = _functions[constructor];
        var parameters = target.Hnir.Parameters;
        Expr self = new ParamRef(parameters[0].Name);
        var reason = "cannot be made through a class reference by a constructor that is not virtual: its class is abstract or has no public constructor"
            + $" of the parameters ({OwnConstructors.Signature(parameters)})";
        Stmt refusal;
        if (module.Failures.TryGetValue(Failure.NotSupported, out var thrown) && thrown.Detailed is { } detailed && _functions.ContainsKey(detailed))
            refusal = new ExprStmt(new Call(detailed, [new NativeCompiler.Hnir.Convert(self, _all[detailed].Parameters[0].Type), new Const(reason, HType.String)]));
        else if (thrown is not null) refusal = new Throw(new New(thrown.Class, thrown.Constructor, []));
        else refusal = new FailFast(new Const("Natively, an object " + reason, HType.String));
        var caught = module.RootClass ?? (module.UnhandledHandler is { } handler ? ((ClassType)_all[handler].Parameters[0].Type).Name : null);
        Stmt freed = freeInstance is null ? new Free(self) { InstanceOnly = true } : new ExprStmt(new VirtualCall(freeInstance, [self]));
        var body = caught is null ? refusal : new Try(Block.Of(refusal), [new Catch(caught, null, null, Block.Of(freed, new Rethrow()))], null);
        var wrapper = new Function(name, FunctionKind.Static, null, parameters, HType.Void, [], Block.Of(body));
        var fn = LLVMAddFunction(llvmModule, name, target.Type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _functions[name] = (fn, target.Type, wrapper);
        _constructingPending.Add(wrapper);
        return name;
    }

    (IntPtr Function, IntPtr Type) _constructorOf;

    /// <summary>
    /// __nc_constructor_of(object, key, refuser, declaring): what NewThrough of a constructor that is not virtual runs on its new
    /// object in the constructor's place (the draft's sections 4.5 and 6.4): from the object's class up to, and not including, the
    /// class that declares the constructor (declaring, its descriptor), at the first class with a constructor table (word -56), the
    /// function of its entry whose parameters' key is the 16 bytes at key, else the refuser; null where no class on the way has a
    /// table, for the constructor itself, as Delphi's rule runs it. So a class of Delphi's rule below a C# class, its own
    /// constructor named, runs its own, and one named of a Pascal base above the C# class runs the C# class's.
    /// </summary>
    (IntPtr Function, IntPtr Type) ConstructorOfWalk()
    {
        if (_constructorOf.Function != IntPtr.Zero) return _constructorOf;
        _constructorOf = RuntimeFunction("__nc_constructor_of", _ptr, [_ptr, _ptr, _ptr, _ptr]);
        var fn = _constructorOf.Function;
        var (instance, key, refuser, declaring) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2), LLVMGetParam(fn, 3));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entryBlock = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var scan = BlockOf(fn, "scan");
            var counted = BlockOf(fn, "counted");
            var iterate = BlockOf(fn, "iterate");
            var body = BlockOf(fn, "body");
            var found = BlockOf(fn, "found");
            var advance = BlockOf(fn, "advance");
            var refused = BlockOf(fn, "refused");
            var next = BlockOf(fn, "next");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entryBlock);
            var first = LLVMBuildLoad2(b, _ptr, instance, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var descriptor = LLVMBuildPhi(b, _ptr, "descriptor");
            // The declaring class is the object's class or a base, so the walk ends there; at null only where it is not on the chain.
            var ended = LLVMBuildOr(b, LLVMBuildIsNull(b, descriptor, ""), LLVMBuildICmp(b, LlvmIntPredicate.EQ, descriptor, declaring, ""), "");
            LLVMBuildCondBr(b, ended, none, scan);
            LLVMPositionBuilderAtEnd(b, scan);
            var table = LLVMBuildLoad2(b, _ptr, At(b, descriptor, ConstructorTableOffset), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, table, ""), next, counted);
            LLVMPositionBuilderAtEnd(b, counted);
            var count = LLVMBuildLoad2(b, _iptr, table, "");
            LLVMBuildBr(b, iterate);
            LLVMPositionBuilderAtEnd(b, iterate);
            var index = LLVMBuildPhi(b, _iptr, "index");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, index, count, ""), body, refused);
            LLVMPositionBuilderAtEnd(b, body);
            var offset = LLVMBuildAdd(b, PtrInt(_ptrSize), LLVMBuildMul(b, index, PtrInt(ConstructorEntryBytes), ""), "");
            var entry = LLVMBuildGEP2(b, _i8, table, [offset], 1, "");
            LLVMBuildCondBr(b, SameGuid(b, LLVMBuildLoad2(b, _ptr, entry, ""), key), found, advance);
            LLVMPositionBuilderAtEnd(b, found);
            LLVMBuildRet(b, LLVMBuildLoad2(b, _ptr, At(b, entry, _ptrSize), ""));
            LLVMPositionBuilderAtEnd(b, advance);
            var following = LLVMBuildAdd(b, index, PtrInt(1), "");
            LLVMBuildBr(b, iterate);
            LLVMAddIncoming(index, [PtrInt(0), following], [counted, advance], 2);
            LLVMPositionBuilderAtEnd(b, refused);
            LLVMBuildRet(b, refuser);
            LLVMPositionBuilderAtEnd(b, next);
            // The base's descriptor, word 0, its tag cleared (InitializeDescriptors).
            var tagged = LLVMBuildPtrToInt(b, LLVMBuildLoad2(b, _ptr, descriptor, ""), _iptr, "");
            var baseDescriptor = LLVMBuildIntToPtr(b, LLVMBuildAnd(b, tagged, PtrInt(-2L), ""), _ptr, "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(descriptor, [first, baseDescriptor], [entryBlock, next], 2);
            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
        }
        finally { LLVMDisposeBuilder(b); }
        return _constructorOf;
    }

    /// <summary>
    /// ClassHandleCall (the draft's section 4.2): its arguments in order, then the operation. Parent, Name, InstanceSize and
    /// TypeInfo read the descriptor, a null handle failing as a null reference; the others call the runtime's walks of the tables.
    /// </summary>
    IntPtr ClassHandleOperation(ClassHandleCall hc)
    {
        var arguments = new IntPtr[hc.Arguments.Length];
        for (int i = 0; i < arguments.Length; i++) arguments[i] = Expression(hc.Arguments[i]);
        switch (hc.Op)
        {
            case ClassHandleOp.Parent:
            {
                // Word 0, its tag cleared (a counted class's base is tagged in its lowest bit, InitializeDescriptors).
                var tagged = LLVMBuildPtrToInt(_builder, LLVMBuildLoad2(_builder, _ptr, NullChecked(arguments[0]), ""), _iptr, "");
                return LLVMBuildIntToPtr(_builder, LLVMBuildAnd(_builder, tagged, PtrInt(-2L), ""), _ptr, "");
            }
            case ClassHandleOp.Name:
                return LLVMBuildLoad2(_builder, _ptr, At(NullChecked(arguments[0]), NameOffset), "");
            case ClassHandleOp.InstanceSize:
            {
                var size = LLVMBuildLoad2(_builder, _iptr, At(NullChecked(arguments[0]), InstanceSizeOffset), "");
                return _isX86 ? size : LLVMBuildTrunc(_builder, size, _i32, "");
            }
            case ClassHandleOp.TypeInfo:
                return LLVMBuildLoad2(_builder, _ptr, At(NullChecked(arguments[0]), TypeInfoOffset), "");
            case ClassHandleOp.GetInterface:
                return EmitCall(GetInterfaceWalk().Type, GetInterfaceWalk().Function, arguments);
            case ClassHandleOp.ClassGetInterface:
                arguments[0] = NullChecked(arguments[0]);
                return EmitCall(ClassGetInterfaceWalk().Type, ClassGetInterfaceWalk().Function, arguments, mayThrow: false);
            case ClassHandleOp.FirstComInterface:
                return EmitCall(FirstComWalk().Type, FirstComWalk().Function, arguments);
            default:
                return EmitCall(DispatchWalk().Type, DispatchWalk().Function, arguments);
        }
    }

    (IntPtr Function, IntPtr Type) _getInterface, _classGetInterface, _firstCom, _dispatch;

    /// <summary>
    /// __nc_get_interface(object, iid, out): from the object's class up its bases, each class's interface table in order, the
    /// first entry whose interface's GUID is the 16 bytes at iid: a getter's entry calls its getter with the object and out and
    /// gives its result; a table's entry stores { object, table } where out points, as an assignment to a variable of the
    /// interface does: the new reference retained and the old one released through __nc_iretain and __nc_irelease, which call the
    /// interface's own Retain and Release where its table's header says so (TO-DO-PAS "Native Pascal: Interfaces"); true. False
    /// for null and where no class lists it.
    /// </summary>
    (IntPtr Function, IntPtr Type) GetInterfaceWalk()
    {
        if (_getInterface.Function != IntPtr.Zero) return _getInterface;
        EnsureRuntime();
        _getInterface = RuntimeFunction("__nc_get_interface", _i1, [_ptr, _ptr, _ptr]);
        var fn = _getInterface.Function;
        var (instance, iid, place) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
        EmitTableWalk(fn, instance, InterfaceTableOffset, InterfaceEntryBytes, (b, entry, advance) =>
        {
            var test = BlockOf(fn, "test");
            var found = BlockOf(fn, "found");
            var byGetter = BlockOf(fn, "getter");
            var byTable = BlockOf(fn, "table");
            var guid = LLVMBuildLoad2(b, _ptr, At(b, LLVMBuildLoad2(b, _ptr, entry, ""), _ptrSize), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, guid, ""), advance, test);
            LLVMPositionBuilderAtEnd(b, test);
            LLVMBuildCondBr(b, SameGuid(b, guid, iid), found, advance);
            LLVMPositionBuilderAtEnd(b, found);
            var getter = LLVMBuildLoad2(b, _ptr, At(b, entry, 2 * _ptrSize), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, getter, ""), byTable, byGetter);
            LLVMPositionBuilderAtEnd(b, byGetter);
            LLVMBuildRet(b, LLVMBuildCall2(b, LLVMFunctionType(_i1, [_ptr, _ptr], 2, 0), getter, [instance, place], 2, ""));
            LLVMPositionBuilderAtEnd(b, byTable);
            var table = LLVMBuildLoad2(b, _ptr, At(b, entry, _ptrSize), "");
            var (oldObject, oldTable) = (LLVMBuildLoad2(b, _ptr, place, ""), LLVMBuildLoad2(b, _ptr, At(b, place, _ptrSize), ""));
            CallIn(b, _iretain, instance, table);
            LLVMBuildStore(b, instance, place);
            LLVMBuildStore(b, table, At(b, place, _ptrSize));
            CallIn(b, _irelease, oldObject, oldTable);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
        });
        return _getInterface;
    }

    /// <summary>__nc_class_get_interface(handle, iid): whether the class or a base lists the GUID's interface, by an entry of either kind.</summary>
    (IntPtr Function, IntPtr Type) ClassGetInterfaceWalk()
    {
        if (_classGetInterface.Function != IntPtr.Zero) return _classGetInterface;
        _classGetInterface = RuntimeFunction("__nc_class_get_interface", _i1, [_ptr, _ptr]);
        var fn = _classGetInterface.Function;
        var (handle, iid) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
        EmitTableWalk(fn, handle, InterfaceTableOffset, InterfaceEntryBytes, (b, entry, advance) =>
        {
            var test = BlockOf(fn, "test");
            var found = BlockOf(fn, "found");
            var guid = LLVMBuildLoad2(b, _ptr, At(b, LLVMBuildLoad2(b, _ptr, entry, ""), _ptrSize), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, guid, ""), advance, test);
            LLVMPositionBuilderAtEnd(b, test);
            LLVMBuildCondBr(b, SameGuid(b, guid, iid), found, advance);
            LLVMPositionBuilderAtEnd(b, found);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
        }, fromHandle: true);
        return _classGetInterface;
    }

    /// <summary>
    /// __nc_first_com(object, out): from the object's class up, the first entry of a COM interface (its descriptor's kind 1), whose
    /// getter stores the object's COM reference where out points, retained, and gives true. False for null and where none.
    /// </summary>
    (IntPtr Function, IntPtr Type) FirstComWalk()
    {
        if (_firstCom.Function != IntPtr.Zero) return _firstCom;
        _firstCom = RuntimeFunction("__nc_first_com", _i1, [_ptr, _ptr]);
        var fn = _firstCom.Function;
        var (instance, place) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
        EmitTableWalk(fn, instance, InterfaceTableOffset, InterfaceEntryBytes, (b, entry, advance) =>
        {
            var found = BlockOf(fn, "found");
            var kind = LLVMBuildLoad2(b, _iptr, At(b, LLVMBuildLoad2(b, _ptr, entry, ""), 2 * _ptrSize), "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, kind, PtrInt(1), ""), found, advance);
            LLVMPositionBuilderAtEnd(b, found);
            var getter = LLVMBuildLoad2(b, _ptr, At(b, entry, 2 * _ptrSize), "");
            LLVMBuildRet(b, LLVMBuildCall2(b, LLVMFunctionType(_i1, [_ptr, _ptr], 2, 0), getter, [instance, place], 2, ""));
        });
        return _firstCom;
    }

    /// <summary>
    /// __nc_dispatch(object, id, message): from the object's class up, each class's message table, the first entry of the id,
    /// whose function is called with the object and the message; true. False for null and where none.
    /// </summary>
    (IntPtr Function, IntPtr Type) DispatchWalk()
    {
        if (_dispatch.Function != IntPtr.Zero) return _dispatch;
        _dispatch = RuntimeFunction("__nc_dispatch", _i1, [_ptr, _i32, _ptr]);
        var fn = _dispatch.Function;
        var (instance, id, message) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
        EmitTableWalk(fn, instance, MessageTableOffset, MessageEntryBytes, (b, entry, advance) =>
        {
            var found = BlockOf(fn, "found");
            var wide = _isX86 ? id : LLVMBuildSExt(b, id, _i64, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _iptr, entry, ""), wide, ""), found, advance);
            LLVMPositionBuilderAtEnd(b, found);
            var function = LLVMBuildLoad2(b, _ptr, At(b, entry, _ptrSize), "");
            LLVMBuildCall2(b, LLVMFunctionType(_void, [_ptr, _ptr], 2, 0), function, [instance, message], 2, "");
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
        });
        return _dispatch;
    }

    /// <summary>
    /// A runtime function's walk of a class's tables (GetInterfaceWalk and the others): from the object's descriptor (or the handle
    /// itself, fromHandle) up its bases, each class's table at the offset, each of its entries of the stride given to onEntry, which
    /// ends its block by returning or by going on to the entry after (its third argument); false where the walk ends, and for null.
    /// </summary>
    void EmitTableWalk(IntPtr fn, IntPtr start, int tableOffset, int stride, Action<IntPtr, IntPtr, IntPtr> onEntry, bool fromHandle = false)
    {
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entryBlock = BlockOf(fn, "entry");
            var load = BlockOf(fn, "load");
            var loop = BlockOf(fn, "loop");
            var scan = BlockOf(fn, "scan");
            var counted = BlockOf(fn, "counted");
            var iterate = BlockOf(fn, "iterate");
            var body = BlockOf(fn, "body");
            var advance = BlockOf(fn, "advance");
            var next = BlockOf(fn, "next");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entryBlock);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, start, ""), none, load);
            LLVMPositionBuilderAtEnd(b, load);
            var first = fromHandle ? start : LLVMBuildLoad2(b, _ptr, start, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var descriptor = LLVMBuildPhi(b, _ptr, "descriptor");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, descriptor, ""), none, scan);
            LLVMPositionBuilderAtEnd(b, scan);
            var table = LLVMBuildLoad2(b, _ptr, At(b, descriptor, tableOffset), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, table, ""), next, counted);
            LLVMPositionBuilderAtEnd(b, counted);
            var count = LLVMBuildLoad2(b, _iptr, table, "");
            LLVMBuildBr(b, iterate);
            LLVMPositionBuilderAtEnd(b, iterate);
            var index = LLVMBuildPhi(b, _iptr, "index");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, index, count, ""), body, next);
            LLVMPositionBuilderAtEnd(b, body);
            var offset = LLVMBuildAdd(b, PtrInt(_ptrSize), LLVMBuildMul(b, index, PtrInt(stride), ""), "");
            onEntry(b, LLVMBuildGEP2(b, _i8, table, [offset], 1, ""), advance);
            LLVMPositionBuilderAtEnd(b, advance);
            var following = LLVMBuildAdd(b, index, PtrInt(1), "");
            LLVMBuildBr(b, iterate);
            LLVMAddIncoming(index, [PtrInt(0), following], [counted, advance], 2);
            LLVMPositionBuilderAtEnd(b, next);
            // The base's descriptor, word 0, its tag cleared (InitializeDescriptors).
            var tagged = LLVMBuildPtrToInt(b, LLVMBuildLoad2(b, _ptr, descriptor, ""), _iptr, "");
            var baseDescriptor = LLVMBuildIntToPtr(b, LLVMBuildAnd(b, tagged, PtrInt(-2L), ""), _ptr, "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(descriptor, [first, baseDescriptor], [load, next], 2);
            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>Whether two GUIDs' 16 bytes are the same: two words each, read unaligned.</summary>
    IntPtr SameGuid(IntPtr b, IntPtr x, IntPtr y)
    {
        IntPtr Word(IntPtr p, int at)
        {
            var load = LLVMBuildLoad2(b, _i64, At(b, p, at), "");
            LLVMSetAlignment(load, 1);
            return load;
        }
        return LLVMBuildAnd(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, Word(x, 0), Word(y, 0), ""), LLVMBuildICmp(b, LlvmIntPredicate.EQ, Word(x, 8), Word(y, 8), ""), "");
    }
}
