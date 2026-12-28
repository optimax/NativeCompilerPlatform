// The lowering's value types (Lowering.cs): counted descriptors, object methods of structs and enums, and their thunks.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// A counted kind's descriptor, of the class descriptors' shape: { desc.Counted, destroy, third word, interface map, VMT
    /// of the root class's virtual methods, underlying, element, element type }. The third word is an array's .NET name, which object's ToString reads, or an enum box's
    /// underlying type's descriptor. Its VMT is filled once the module's functions are all known
    /// (CompleteCountedDescriptors): the kind's value methods, through a thunk that unboxes a box, else object's own; and an
    /// array's element type's record then too (ElementTypes.cs).
    /// </summary>
    IntPtr Descriptor(string name, IntPtr destroy, IntPtr third = default, HType? kind = null, IntPtr underlying = default, IntPtr map = default, IntPtr element = default)
    {
        var type = LLVMStructTypeInContext(context, [_ptr, _ptr, _ptr, _ptr, LLVMArrayType2(_ptr, ObjectSlots), _ptr, _ptr, _ptr], 8, 0);
        var descriptor = DescriptorGlobal(name, type);
        _counted.Add((descriptor, destroy, third == IntPtr.Zero ? LLVMConstNull(_ptr) : third, kind, underlying == IntPtr.Zero ? LLVMConstNull(_ptr) : underlying, map,
            element == IntPtr.Zero ? LLVMConstNull(_ptr) : element));
        return descriptor;
    }

    /// <summary>Where a counted descriptor's word after its VMT is: an enum box's underlying type's box descriptor.</summary>
    int CountedUnderlying => VmtOffset + _ptrSize * ObjectSlots;

    /// <summary>Where a counted descriptor's last word is: an array's element type's descriptor (ElementDescriptor), else null.</summary>
    int CountedElement => CountedUnderlying + _ptrSize;

    /// <summary>
    /// The counted kinds' descriptors get their VMTs, so that object's virtual methods called through an object or an
    /// interface reference reach a string's, an array's or a box's: for each of the root class's slots, the kind's value
    /// method (a string's directly, a box's through a thunk that unboxes it), an enum box's Equals of its own, or
    /// object's own method (an array's, whose ToString reads its name). Without a root class there is nothing to call.
    /// </summary>
    void CompleteCountedDescriptors()
    {
        // The root the module names (Module.RootClass), else, in a module that names none, its first class without a base.
        var root = module.RootClass is { } named ? _classes.GetValueOrDefault(named) : _classes.Values.FirstOrDefault(c => c.Def.Base is null);
        foreach (var (descriptor, destroy, third, kind, underlying, map, element) in _counted.ToList())
        {
            IntPtr[] slots = root is null || root.Vmt.Count != ObjectSlots ? [.. Enumerable.Repeat(LLVMConstNull(_ptr), ObjectSlots)]
                : [.. root.Vmt.Select(slot => ObjectMethodOf(kind, slot))];
            InitializeDescriptor(descriptor, LLVMConstStructInContext(context,
                [_countedRoot, destroy, third, InterfaceMap(descriptor), LLVMConstArray2(_ptr, slots, ObjectSlots), underlying, element, ElementRecordOf(descriptor)], 8, 0), map);
        }
    }

    /// <summary>What a counted kind's VMT slot calls: see CompleteCountedDescriptors.</summary>
    IntPtr ObjectMethodOf(HType? kind, string slot)
    {
        var own = _functions[slot].Value;
        string? Valued(HType type) => module.ValueMethods.FirstOrDefault(v => v.Type == type && v.Method == slot)?.Function;
        var method = _functions[slot].Hnir;
        var isEquals = method.Parameters.Length == 2 && method.Return == HType.Bool;
        var isHash = method.Parameters.Length == 1 && method.Return == HType.I32;
        return kind switch
        {
            StringType when Valued(kind) is { } function => _functions[function].Value,
            PrimitiveType when Valued(kind) is { } function => BoxThunk(kind, slot, function),
            EnumType e when isEquals => EnumEquals(e, slot),
            EnumType e when isHash && Valued(e.Underlying) is { } function => BoxThunk(e.Underlying, slot, function),
            EnumType e when Valued(e) is { } function => BoxThunk(e.Underlying, slot, function),
            StructType s when _structs[s.Name].Def.Implementations.FirstOrDefault(i => i.InterfaceMethod == slot) is { } overridden => StructBoxThunk(slot, overridden.Function),
            StructType s when isEquals => StructBitwise(s, slot),
            StructType s when isHash => StructHash(s, slot),
            DelegateType when isEquals => DelegateEquals(slot),
            DelegateType when isHash => DelegateHash(slot),
            _ => own,
        };
    }

    /// <summary>
    /// __box.interface.F for a struct's implementation F of an interface method: of F's own type (the receiver a
    /// pointer, then the method's parameters), F called with the boxed struct's place, after the box's header.
    /// </summary>
    IntPtr StructInterfaceThunk(string function)
    {
        var key = "interface|" + function;
        if (_boxThunks.TryGetValue(key, out var known)) return known;
        var (callee, calleeType, hnir) = _functions[function];
        var thunk = LLVMAddFunction(llvmModule, "__box.interface." + function, calleeType);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, LLVMAppendBasicBlockInContext(context, thunk, "entry"));
            IntPtr[] arguments = [At(b, LLVMGetParam(thunk, 0), 16), .. Forwarded(thunk, 1)];
            var result = LLVMBuildCall2(b, calleeType, callee, arguments, (uint)arguments.Length, "");
            ReturnForwarded(b, result, hnir);
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[key] = thunk;
    }

    /// <summary>__box.F for a struct's override F: the boxed struct's place, after the box's header, as F's receiver.</summary>
    IntPtr StructBoxThunk(string slot, string function)
    {
        if (_boxThunks.TryGetValue(function, out var known)) return known;
        var thunk = LLVMAddFunction(llvmModule, "__box." + function, _functions[slot].Type);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, LLVMAppendBasicBlockInContext(context, thunk, "entry"));
            var count = _functions[slot].Hnir.Parameters.Length;
            IntPtr[] arguments = [At(b, LLVMGetParam(thunk, 0), 16), .. Enumerable.Range(1, count - 1).Select(i => LLVMGetParam(thunk, (uint)i))];
            var (callee, calleeType, hnir) = _functions[function];
            var result = LLVMBuildCall2(b, calleeType, callee, arguments, (uint)arguments.Length, "");
            if (hnir.Return is VoidType) LLVMBuildRetVoid(b);
            else LLVMBuildRet(b, result);
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[function] = thunk;
    }

    /// <summary>
    /// ValueType's Equals of a box of a struct that overrides neither Equals nor GetHashCode, for the structs whose bits .NET
    /// compares (the frontend boxes no other such struct): another box of the struct with the same bytes.
    /// </summary>
    IntPtr StructBitwise(StructType s, string slot)
    {
        var name = "__box.struct." + s.Name + ".Equals";
        if (_boxThunks.TryGetValue(name, out var known)) return known;
        var thunk = LLVMAddFunction(llvmModule, name, _functions[slot].Type);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var self = LLVMGetParam(thunk, 0);
            var size = LLVMSizeOf(_structs[s.Name].Type);
            var entry = BlockOf(thunk, "entry");
            var loop = BlockOf(thunk, "loop");
            var body = BlockOf(thunk, "body");
            var done = BlockOf(thunk, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var other = LLVMGetParam(thunk, 1);
            var differ = BlockOf(thunk, "differ");
            var kind = BlockOf(thunk, "kind");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, other, ""), differ, kind);
            LLVMPositionBuilderAtEnd(b, kind);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, self, ""), LLVMBuildLoad2(b, _ptr, other, ""), ""), loop, differ);
            LLVMPositionBuilderAtEnd(b, loop);
            var i = LLVMBuildPhi(b, _i64, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, i, size, ""), done, body);
            LLVMPositionBuilderAtEnd(b, body);
            var mine = LLVMBuildLoad2(b, _i8, LLVMBuildGEP2(b, _i8, At(b, self, 16), [i], 1, ""), "");
            var next = LLVMBuildAdd(b, i, LLVMConstInt(_i64, 1, 0), "");
            var theirs = LLVMBuildLoad2(b, _i8, LLVMBuildGEP2(b, _i8, At(b, other, 16), [i], 1, ""), "");
            var same = BlockOf(thunk, "same");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, mine, theirs, ""), same, differ);
            LLVMPositionBuilderAtEnd(b, same);
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(i, [LLVMConstInt(_i64, 0, 0), next], [kind, same], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            LLVMPositionBuilderAtEnd(b, differ);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[name] = thunk;
    }

    /// <summary>
    /// ValueType's GetHashCode of a box of a struct that overrides neither Equals nor GetHashCode (StructBitwise): its first
    /// field's hash, as a constrained call on the struct makes it (the specializer's FieldHash), so that a box hashes as its
    /// value does (TO-DO "Native C#: The Equality of Structs of Thousands of Fields"; it hashed its bytes before): a nested
    /// struct's override, or its own first field's; a primitive's, an enum's underlying value's and a string's value method
    /// (0 for a null string); 0 for a struct without fields and for any other field.
    /// </summary>
    IntPtr StructHash(StructType s, string slot)
    {
        var name = "__box.struct." + s.Name + ".GetHashCode";
        if (_boxThunks.TryGetValue(name, out var known)) return known;
        var thunk = LLVMAddFunction(llvmModule, name, _functions[slot].Type);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(thunk, "entry"));
            var address = At(b, LLVMGetParam(thunk, 0), 16);
            HType type = s;
            IntPtr? hashed = null;
            while (hashed is null && type is StructType nested)
            {
                var (structType, definition) = _structs[nested.Name];
                if (nested != s && definition.Implementations.FirstOrDefault(i => i.InterfaceMethod == slot && i.InterfaceTypeArguments.IsEmpty) is { } overridden)
                {
                    var (callee, calleeType, _) = _functions[overridden.Function];
                    hashed = LLVMBuildCall2(b, calleeType, callee, [address], 1, "");
                }
                else if (definition.Fields.IsEmpty) hashed = LLVMConstInt(_i32, 0, 0);
                else
                {
                    address = LLVMBuildStructGEP2(b, structType, address, 0, "");
                    type = definition.Fields[0].Type;
                }
            }
            if (hashed is null)
            {
                var valued = type is EnumType e ? e.Underlying : type;
                if (valued is PrimitiveType or StringType && module.ValueMethods.FirstOrDefault(v => v.Type == valued && v.Method == slot) is { } method)
                {
                    var (callee, calleeType, _) = _functions[method.Function];
                    var value = LLVMBuildLoad2(b, LlvmType(type)!.Value, address, "");
                    if (valued is StringType)
                    {
                        var called = BlockOf(thunk, "hash");
                        var none = BlockOf(thunk, "null");
                        LLVMBuildCondBr(b, LLVMBuildIsNull(b, value, ""), none, called);
                        LLVMPositionBuilderAtEnd(b, none);
                        LLVMBuildRet(b, LLVMConstInt(_i32, 0, 0));
                        LLVMPositionBuilderAtEnd(b, called);
                    }
                    hashed = LLVMBuildCall2(b, calleeType, callee, [value], 1, "");
                }
                else hashed = LLVMConstInt(_i32, 0, 0);
            }
            LLVMBuildRet(b, hashed.Value);
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[name] = thunk;
    }

    /// <summary>__box.F: a box's slot of a root class's virtual method: the boxed value, at its offset, given to the value method F.</summary>
    IntPtr BoxThunk(HType value, string slot, string function)
    {
        if (_boxThunks.TryGetValue(function, out var known)) return known;
        var slotType = _functions[slot].Type;
        var thunk = LLVMAddFunction(llvmModule, "__box." + function, slotType);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, LLVMAppendBasicBlockInContext(context, thunk, "entry"));
            var count = _functions[slot].Hnir.Parameters.Length;
            IntPtr[] arguments = [LLVMBuildLoad2(b, LlvmType(value)!.Value, At(b, LLVMGetParam(thunk, 0), 16), ""),
                .. Enumerable.Range(1, count - 1).Select(i => LLVMGetParam(thunk, (uint)i))];
            var (callee, calleeType, hnir) = _functions[function];
            var result = LLVMBuildCall2(b, calleeType, callee, arguments, (uint)arguments.Length, "");
            if (hnir.Return is VoidType) LLVMBuildRetVoid(b);
            else LLVMBuildRet(b, result);
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[function] = thunk;
    }

    /// <summary>__box.enum.E.Equals: .NET's Enum.Equals of a box of the enum: another box of the same enum, with the same value.</summary>
    IntPtr EnumEquals(EnumType e, string slot)
    {
        var name = "__box.enum." + e.Name + ".Equals";
        if (_boxThunks.TryGetValue(name, out var known)) return known;
        var thunk = LLVMAddFunction(llvmModule, name, _functions[slot].Type);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var self = LLVMGetParam(thunk, 0);
            var other = LLVMGetParam(thunk, 1);
            var entry = BlockOf(thunk, "entry");
            var compare = BlockOf(thunk, "compare");
            var differ = BlockOf(thunk, "differ");
            LLVMPositionBuilderAtEnd(b, entry);
            var sameEnum = BlockOf(thunk, "kind");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, other, ""), differ, sameEnum);
            LLVMPositionBuilderAtEnd(b, sameEnum);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, self, ""), LLVMBuildLoad2(b, _ptr, other, ""), ""), compare, differ);
            LLVMPositionBuilderAtEnd(b, compare);
            var type = LlvmType(e.Underlying)!.Value;
            LLVMBuildRet(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, type, At(b, self, 16), ""), LLVMBuildLoad2(b, type, At(b, other, 16), ""), ""));
            LLVMPositionBuilderAtEnd(b, differ);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[name] = thunk;
    }
}
