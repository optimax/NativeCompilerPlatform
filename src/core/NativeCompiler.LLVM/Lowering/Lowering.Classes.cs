// The lowering's class descriptors (Lowering.cs): boxes and type tests, classes declared and their descriptors initialized.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// The descriptor of boxes of a primitive type, one per type, which unboxing and type tests compare. An enum's boxes
    /// have one of their own, whose third word is its underlying type's descriptor, so that unboxing to either takes them.
    /// </summary>
    IntPtr BoxDescriptor(HType type)
    {
        EnsureStringDescriptor();
        if (_boxDescriptors.TryGetValue(type, out var known)) return known;
        // A struct's boxes release its counted fields, and are named as .NET names the struct (ValueType's ToString).
        if (type is StructType s)
            return _boxDescriptors[type] = Descriptor("desc.Box.struct." + s.Name, ElementsDestroyed(s) ? ElementArrayDestroy(s) : LLVMConstNull(_ptr), Literal(NetName(s)), s, map: ElementsMap(s));
        if (type is not EnumType e) return _boxDescriptors[type] = Descriptor("desc.Box." + type, LLVMConstNull(_ptr), Literal(NetName(type)), type);
        var underlying = BoxDescriptor(e.Underlying);
        return _boxDescriptors[type] = Descriptor("desc.Box.enum." + e.Name, LLVMConstNull(_ptr), Literal(NetName(e)), e, underlying);
    }

    /// <summary>Whether an object is a type's instance: a class's (IsInstanceOf), a string, or a box of a primitive; false for null.</summary>
    IntPtr TypeTestOf(IntPtr instance, HType type, SourceSpan? span)
    {
        if (type is ClassType c) return IsInstanceOf(instance, c.Name);
        if (type is ArrayType testedArray) return IsArrayOf(instance, testedArray.Element);
        if (type is InterfaceType i) return LLVMBuildIsNotNull(_builder, InterfaceTableOf(instance, i.Name), "");
        // A delegate of any type: every delegate has one descriptor, whatever its signature (TO-DO "M6: Binder: the Platform's Stages").
        var expected = type is StringType ? (EnsureDescriptorOfStrings()) : type is PrimitiveType or EnumType or StructType ? BoxDescriptor(type)
            : type is DelegateType ? DelegateDescriptor() : IntPtr.Zero;
        if (expected == IntPtr.Zero) return RefuseValue($"a type test against {type}", span);
        // Null has no descriptor: select the test's operand so that the load never reads through null.
        var isNull = LLVMBuildIsNull(_builder, instance, "");
        var test = NewBlock("test");
        var join = NewBlock("test.done");
        var from = LLVMGetInsertBlock(_builder);
        LLVMBuildCondBr(_builder, isNull, join, test);
        MoveTo(test);
        var same = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, LLVMBuildLoad2(_builder, _ptr, instance, ""), expected, "");
        LLVMBuildBr(_builder, join);
        MoveTo(join);
        var result = LLVMBuildPhi(_builder, _i1, "");
        LLVMAddIncoming(result, [LLVMConstInt(_i1, 0, 0), same], [from, test], 2);
        return result;
    }

    IntPtr EnsureDescriptorOfStrings()
    {
        EnsureStringDescriptor();
        return _stringDescriptor;
    }

    /// <summary>A place (Verifier.IsPlace): what has an address, so a struct's field in it can be written.</summary>
    bool IsPlace(Expr e) => e switch
    {
        LocalRef or ParamRef or GlobalRef or ArrayElement or ResultPlace => true,
        FieldRef f => !_structs.ContainsKey(f.Class) || IsPlace(f.Instance),
        Call c => _functions[c.Function].Hnir.ReturnsByRef,
        _ => false,
    };

    /// <summary>
    /// Whether an expression is a pointer's target (Deref) or a struct's field in one, at any depth: a place to the verifier, whose
    /// fields <see cref="FieldAddress"/> addresses through the pointer, as an assignment to one does.
    /// </summary>
    bool InPointersTarget(Expr e) => e is Deref || e is FieldRef f && _structs.ContainsKey(f.Class) && InPointersTarget(f.Instance);

    void DeclareClasses()
    {
        foreach (var c in module.Classes)
            _classes[c.Name] = new ClassInfo(c, LLVMStructCreateNamed(context, "class." + c.Name));
        // Each class's virtual functions and its destructor, in the module's order, gathered in one pass over the functions:
        // a pass for each class made the backend's IR quadratic, which natively took most of its time (TO-DO "Self-Hosting:
        // The Backend's IR Natively at Speed").
        var virtuals = new Dictionary<string, List<Function>>(StringComparer.Ordinal);
        foreach (var f in module.Functions)
        {
            if (f.Owner is not { } owner) continue;
            if (f.Kind == FunctionKind.Virtual)
            {
                if (!virtuals.TryGetValue(owner, out var own)) virtuals[owner] = own = [];
                own.Add(f);
            }
            else if (f.Kind == FunctionKind.Destructor) _destructors.TryAdd(owner, f);
        }
        // VMTs, bases first: a class starts with its base's slots, an override takes its overridden function's
        // slot, and a new virtual function a new slot (as the C11 prototype's descriptors do).
        // A class-side virtual function takes its slot on the class side the same way, which grows down from -64 (ClassSide.cs).
        foreach (var info in _classes.Values.OrderBy(i => Depth(i.Def)))
        {
            if (info.Def.Base is { } b)
            {
                info.Vmt.AddRange(_classes[b].Vmt);
                info.ClassSide.AddRange(_classes[b].ClassSide);
            }
            if (virtuals.TryGetValue(info.Def.Name, out var own))
                foreach (var f in own)
                {
                    var (slots, table) = f.IsClassSide ? (_classSlots, info.ClassSide) : (_slots, info.Vmt);
                    if (f.Overrides is { } overridden && slots.TryGetValue(overridden, out var slot)) table[slot] = f.Name;
                    else { slot = table.Count; table.Add(f.Name); }
                    slots[f.Name] = slot;
                }
            var descriptorType = LLVMStructTypeInContext(context, [_ptr, _ptr, _ptr, _ptr, LLVMArrayType2(_ptr, (ulong)info.Vmt.Count)], 5, 0);
            info.Descriptor = ClassDescriptorGlobal(info, descriptorType);
        }
        foreach (var info in _classes.Values)
        {
            _where = info.Def.Name;
            info.Fields = AllFields(info.Def);
            List<IntPtr> elements = info.Def.Counted ? [_ptr, _iptr] : [_ptr];
            foreach (var field in info.Fields)
            {
                if (LlvmType(field.Type) is { } t && field.Type is not VoidType) elements.Add(t);
                else { Refuse($"a field of type {field.Type}", info.Def.Span); elements.Add(_i8); }
            }
            LLVMStructSetBody(info.Struct, [.. elements], (uint)elements.Count, 0);
        }
    }

    int Depth(ClassDef c) => c.Base is { } b ? 1 + Depth(_classes[b].Def) : 0;

    /// <summary>The destructors Free runs for an object of a class: the class's own and its bases', derived to base (NC-003).</summary>
    List<Function> DestructorChain(ClassDef c)
    {
        var chain = new List<Function>();
        for (ClassDef? level = c; level is not null; level = level.Base is { } b ? _classes[b].Def : null)
            if (_destructors.TryGetValue(level.Name, out var destructor)) chain.Add(destructor);
        return chain;
    }

    /// <summary>The value initializer of a struct whose values begin by a frontend's code (StructDef.ValueInitializer); null for another type.</summary>
    string? ValueInitializerOf(HType type) => type is StructType s && _structs.TryGetValue(s.Name, out var known) ? known.Def.ValueInitializer : null;

    /// <summary>Whether a class's objects have fields to begin when they are made: its own or a base's of a struct that names a value initializer.</summary>
    bool BeginsFields(ClassDef c) =>
        c.Fields.Any(f => ValueInitializerOf(f.Type) is not null) || c.Base is { } b && BeginsFields(_classes[b].Def);

    /// <summary>
    /// Each descriptor: its base's descriptor, so a class test walks the chain (NC-007's RTTI, minimal), the class's
    /// __destroy, which Free calls, then the VMT's function pointers. Needs the functions declared.
    /// </summary>
    void InitializeDescriptors()
    {
        var destroyType = LLVMFunctionType(_void, [_ptr], 1, 0);
        var destructorChains = new Dictionary<string, List<Function>>(StringComparer.Ordinal);
        foreach (var info in _classes.Values)
        {
            info.Destroy = LLVMAddFunction(llvmModule, "__destroy." + info.Def.Name, destroyType);
            LLVMSetLinkage(info.Destroy, LlvmLinkage.Internal);
            var chain = DestructorChain(info.Def);
            destructorChains[info.Def.Name] = chain;
            if (chain.Count == 0) info.ReleaseFields = info.Destroy;
            else
            {
                info.ReleaseFields = LLVMAddFunction(llvmModule, "__fields." + info.Def.Name, destroyType);
                LLVMSetLinkage(info.ReleaseFields, LlvmLinkage.Internal);
            }

            if (!BeginsFields(info.Def)) continue;
            info.FieldsBegun = LLVMAddFunction(llvmModule, "__initfields." + info.Def.Name, destroyType);
            LLVMSetLinkage(info.FieldsBegun, LlvmLinkage.Internal);
            _beginsFields = true;
        }
        // __destroy.C: the destructors of C and its bases, derived to base (NC-003), then the release of every class's counted
        // fields, C's first, then its base's, so that a base's destructor that reaches a derived class's field through a virtual
        // method finds it alive: as Delphi frees an object, its fields after its last destructor (TO-DO-PAS "Native Pascal: A Class
        // Derived From C# Releases Its Fields After the Last Destructor, as dcc64"), and as the CLR keeps an object's fields until
        // its finalizers have run. The release is __fields.C, which releases C's own fields and calls its base's release; where
        // neither C nor a base has a destructor, __destroy.C is that release itself. Each class's fields from the last, as Delphi
        // frees an object's (TO-DO-PAS "Native Pascal: A Class Instance's Fields Finalized From the Last"), each whole: a struct's
        // finalizer first (StructDef.Finalizer), which ends it as its frontend ends a value, then its counted parts, the first first,
        // each left null, as EndInstance must leave them (EndField).
        var builder = LLVMCreateBuilderInContext(context);
        try
        {
            foreach (var info in _classes.Values)
            {
                if (info.ReleaseFields != info.Destroy)
                {
                    LLVMPositionBuilderAtEnd(builder, LLVMAppendBasicBlockInContext(context, info.Destroy, "entry"));
                    var destroyed = LLVMGetParam(info.Destroy, 0);
                    if (_isPosix)
                    {
                        // An exception escaping a destructor is fatal (NC-003): catch-all landingpad fails fast on Mach-O/ELF.
                        LLVMSetPersonalityFn(info.Destroy, ItaniumPersonality().Function);
                        var escaped = LLVMAppendBasicBlockInContext(context, info.Destroy, "escaped");
                        foreach (var destructor in destructorChains[info.Def.Name])
                        {
                            var next = LLVMAppendBasicBlockInContext(context, info.Destroy, "destroyed");
                            LLVMBuildInvoke2(builder, _functions[destructor.Name].Type, _functions[destructor.Name].Value, [destroyed], 1, next, escaped, "");
                            LLVMPositionBuilderAtEnd(builder, next);
                        }
                        LLVMBuildCall2(builder, destroyType, info.ReleaseFields, [destroyed], 1, "");
                        LLVMBuildRetVoid(builder);
                        LLVMPositionBuilderAtEnd(builder, escaped);
                        var lp = LLVMBuildLandingPad(builder, LandingPadType, IntPtr.Zero, 1, "lpad");
                        LLVMAddClause(lp, LLVMConstNull(_ptr));
                        EmitFailFastTermination(builder);
                        LLVMBuildUnreachable(builder);
                    }
                    else
                    {
                        // An exception escaping a destructor is fatal (NC-003): each destructor runs under a handler for every Native
                        // C# exception, which fails fast as FailFast does once the destructor's own finally blocks have run, no
                        // finally of its callers running (FailFastArguments).
                        LLVMSetPersonalityFn(info.Destroy, WindowsPersonality());
                        var escaped = LLVMAppendBasicBlockInContext(context, info.Destroy, "escaped");
                        foreach (var destructor in destructorChains[info.Def.Name])
                        {
                            var next = LLVMAppendBasicBlockInContext(context, info.Destroy, "destroyed");
                            LLVMBuildInvoke2(builder, _functions[destructor.Name].Type, _functions[destructor.Name].Value, [destroyed], 1, next, escaped, "");
                            LLVMPositionBuilderAtEnd(builder, next);
                        }
                        LLVMBuildCall2(builder, destroyType, info.ReleaseFields, [destroyed], 1, "");
                        LLVMBuildRetVoid(builder);
                        var escapedPad = LLVMAppendBasicBlockInContext(context, info.Destroy, "escaped.pad");
                        var fatal = LLVMAppendBasicBlockInContext(context, info.Destroy, "fatal");
                        LLVMPositionBuilderAtEnd(builder, escaped);
                        var catchSwitch = LLVMBuildCatchSwitch(builder, _none, IntPtr.Zero, 1, "");
                        LLVMAddHandler(catchSwitch, escapedPad);
                        LLVMPositionBuilderAtEnd(builder, escapedPad);
                        LLVMBuildCatchRet(builder, LLVMBuildCatchPad(builder, catchSwitch, [NativeExceptionFilter()], 1, ""), fatal);
                        LLVMPositionBuilderAtEnd(builder, fatal);
                        EmitFailFastTermination(builder);
                        LLVMBuildUnreachable(builder);
                    }
                }
                LLVMPositionBuilderAtEnd(builder, LLVMAppendBasicBlockInContext(context, info.ReleaseFields, "entry"));
                var instance = LLVMGetParam(info.ReleaseFields, 0);
                foreach (var field in info.Def.Fields.Where(EndsField).Reverse()) EndField(builder, info, instance, field, IntPtr.Zero);
                if (info.Def.Base is { } b)
                    LLVMBuildCall2(builder, destroyType, _classes[b].ReleaseFields, [instance], 1, "");
                LLVMBuildRetVoid(builder);
            }
            // __initfields.C, __destroy.C's mirror, which Allocate calls on a new object (TO-DO-PAS "Platform: A Class's Managed
            // Fields Initialized by the Platform When Its Object Is Made"): its base's __initfields first, then the value initializer
            // of each of C's own fields of a struct that names one (StructDef.ValueInitializer), in their order, on the field's zero,
            // so that an object's fields begin from its root class's down, each class's from the first, as Delphi begins them, and
            // end from its own class's up, each class's from the last. A struct that names none begins nothing, whatever its fields.
            // A value initializer that raises ends C's own fields before it, from the last, as __fields.C ends them, in a cleanup
            // funclet, and the exception goes on: the fields of C's bases stay begun and the object is not freed, no destructor run,
            // as dcc64 37.0 leaves an object whose field's Initialize raises (TO-DO-PAS "Native Pascal: A Field's Value Initializer
            // That Raises While Its Object Is Made, as dcc64").
            foreach (var info in _classes.Values)
            {
                if (info.FieldsBegun == IntPtr.Zero) continue;
                LLVMPositionBuilderAtEnd(builder, LLVMAppendBasicBlockInContext(context, info.FieldsBegun, "entry"));
                var instance = LLVMGetParam(info.FieldsBegun, 0);
                if (info.Def.Base is { } b && _classes[b].FieldsBegun is var begun && begun != IntPtr.Zero)
                    LLVMBuildCall2(builder, destroyType, begun, [instance], 1, "");
                var fields = info.Def.Fields;
                for (int k = 0; k < fields.Length; k++)
                {
                    var field = fields[k];
                    if (ValueInitializerOf(field.Type) is not { } initializer) continue;
                    if (!_functions.TryGetValue(initializer, out var initialize)) throw new InvalidOperationException($"the value initializer '{initializer}' of {field.Type} is not declared");
                    var address = LLVMBuildStructGEP2(builder, info.Struct, instance, info.IndexOf(field.Name), "");
                    var ended = fields.Take(k).Where(EndsField).Reverse().ToList();
                    if (ended.Count == 0)
                    {
                        LLVMBuildCall2(builder, initialize.Type, initialize.Value, [address], 1, "");
                        continue;
                    }
                    var next = LLVMAppendBasicBlockInContext(context, info.FieldsBegun, "begun");
                    var raised = LLVMAppendBasicBlockInContext(context, info.FieldsBegun, "raised");
                    if (_isPosix)
                    {
                        LLVMSetPersonalityFn(info.FieldsBegun, ItaniumPersonality().Function);
                        LLVMBuildInvoke2(builder, initialize.Type, initialize.Value, [address], 1, next, raised, "");
                        LLVMPositionBuilderAtEnd(builder, raised);
                        var lp = LLVMBuildLandingPad(builder, LandingPadType, IntPtr.Zero, 0, "lpad");
                        LLVMSetCleanup(lp, 1);
                        foreach (var before in ended) EndField(builder, info, instance, before, IntPtr.Zero);
                        LLVMBuildResume(builder, lp);
                    }
                    else
                    {
                        LLVMSetPersonalityFn(info.FieldsBegun, WindowsPersonality());
                        LLVMBuildInvoke2(builder, initialize.Type, initialize.Value, [address], 1, next, raised, "");
                        LLVMPositionBuilderAtEnd(builder, raised);
                        var cleanup = LLVMBuildCleanupPad(builder, _none, [], 0, "");
                        foreach (var before in ended) EndField(builder, info, instance, before, cleanup);
                        LLVMBuildCleanupRet(builder, cleanup, IntPtr.Zero);
                    }
                    LLVMPositionBuilderAtEnd(builder, next);
                }
                LLVMBuildRetVoid(builder);
            }
        }
        finally { LLVMDisposeBuilder(builder); }

        foreach (var info in _classes.Values)
        {
            var slots = info.Vmt.Select(name => _functions[name].Value).ToArray();
            var vmt = LLVMConstArray2(_ptr, slots, (ulong)slots.Length);
            var baseDescriptor = info.Def.Base is { } b ? _classes[b].Descriptor : LLVMConstNull(_ptr);
            // A counted class's base descriptor is tagged, its lowest bit set (TO-DO "Async and Await", the user's answer (b) to question 1): retain and release
            // count its objects by it (CountedOnly), and a class test clears it as it walks the chain (EmitIsInstance).
            if (info.Def.Counted) baseDescriptor = LLVMConstInBoundsGEP2(_i8, baseDescriptor, [PtrInt(1)], 1);
            // The class's runtime name, an immortal literal, which TypeNameOf reads (object.ToString()).
            var name = Literal(info.Def.RuntimeName ?? info.Def.Name);
            _classDescriptors.Add((info, baseDescriptor, name, vmt));
        }
    }

    /// <summary>Whether ending a class's field runs code: a struct that names a finalizer, or counted parts (EndField).</summary>
    bool EndsField(Field field) => CountedParts(field.Type).Length != 0 || FinalizerOf(field.Type) is not null;

    /// <summary>
    /// Ends a field of a class's object, as __fields.C ends each when the object is freed: a struct's finalizer first
    /// (StructDef.Finalizer), which ends it as its frontend ends a value, then its counted parts, the first first, each left null
    /// once released. Each call carries <paramref name="funclet"/>'s bundle where one is given, inside a cleanup funclet
    /// (__initfields.C's), as Windows EH requires.
    /// </summary>
    /// <remarks>
    /// The nulls are for EndInstance (the object model draft, section 6.5; TO-DO "Platform: EndInstance Leaves the Counted Fields It
    /// Ends Null, as dcc64's CleanupInstance"), whose object outlives it, as dcc64 37.0's CleanupInstance leaves each managed field
    /// nil. EndInstance reaches the fields through the object's descriptor's destroy function (word 8), the runtime class's and maybe
    /// another image's, which every free shares, so the frees store them too, as Delphi's FreeInstance does through CleanupInstance:
    /// an end of its own would need another word in every descriptor, or another parameter of word 8's function, an object ABI change.
    /// </remarks>
    void EndField(IntPtr builder, ClassInfo info, IntPtr instance, Field field, IntPtr funclet)
    {
        EnsureRuntime();
        var bundles = funclet != IntPtr.Zero ? new[] { LLVMCreateOperandBundle("funclet", 7, [funclet], 1) } : [];
        try
        {
            var address = LLVMBuildStructGEP2(builder, info.Struct, instance, info.IndexOf(field.Name), "");
            if (FinalizerOf(field.Type) is { } finalizer)
            {
                if (!_functions.TryGetValue(finalizer, out var finalize)) throw new InvalidOperationException($"the finalizer '{finalizer}' of {field.Type} is not declared");
                CallWith(builder, (finalize.Value, finalize.Type), [address], bundles);
                if (CountedParts(field.Type).Length == 0) return;
            }
            // A large struct's field released in place and its counted parts left null by a loop (TO-DO "Platform: Large Records Copied").
            if (IsLarge(field.Type)) CallWith(builder, StructEnder((StructType)field.Type), [address], bundles);
            else
            {
                foreach (var (runtime, arguments) in Counting(builder, LLVMBuildLoad2(builder, LlvmType(field.Type)!.Value, address, ""), field.Type, retain: false))
                    CallWith(builder, runtime, arguments, bundles);
                foreach (var (path, _) in CountedParts(field.Type))
                {
                    var (part, partType) = (address, field.Type);
                    foreach (var index in path)
                    {
                        part = LLVMBuildStructGEP2(builder, LlvmType(partType)!.Value, part, index, "");
                        partType = partType is StructType s ? _structs[s.Name].Def.Fields[(int)index].Type : ((NullableType)partType).Value;
                    }
                    LLVMBuildStore(builder, LLVMConstNull(LlvmType(partType)!.Value), part);
                }
            }
        }
        finally
        {
            foreach (var b in bundles) LLVMDisposeOperandBundle(b);
        }
    }

    /// <summary>A call built by <paramref name="builder"/>, with the operand bundles given, if any.</summary>
    static void CallWith(IntPtr builder, (IntPtr Function, IntPtr Type) callee, IntPtr[] arguments, IntPtr[] bundles)
    {
        if (bundles.Length > 0)
            LLVMBuildCallWithOperandBundles(builder, callee.Type, callee.Function, arguments, (uint)arguments.Length, bundles, (uint)bundles.Length, "");
        else LLVMBuildCall2(builder, callee.Type, callee.Function, arguments, (uint)arguments.Length, "");
    }

    /// <summary>
    /// The class descriptors' initializers: { base, destroy, name, interface map, VMT } (InterfaceMap), after the class side
    /// below word 0 (ClassSide.cs).
    /// </summary>
    void CompleteClassDescriptors()
    {
        foreach (var (info, baseDescriptor, name, vmt) in _classDescriptors)
            InitializeClassDescriptor(info, LLVMConstStructInContext(context, [baseDescriptor, info.Destroy, name, InterfaceMap(info.Descriptor), vmt], 5, 0));
    }

    /// <summary>A class's fields in its object, its bases' first, each class's own followed by the hidden fields of the COM interfaces it lists (Com.cs).</summary>
    ImmutableArray<Field> AllFields(ClassDef c) =>
        [.. (c.Base is { } b ? AllFields(_classes[b].Def) : []), .. c.Fields, .. ComFields(c)];

    bool IsSubclass(string derived, string ancestor)
    {
        for (string? c = derived; c is not null; c = _classes[c].Def.Base)
            if (c == ancestor) return true;
        return false;
    }
}
