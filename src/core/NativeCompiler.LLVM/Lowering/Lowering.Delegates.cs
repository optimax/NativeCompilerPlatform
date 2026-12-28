// The lowering's delegates (Lowering.cs): delegates of code, native and static thunks, and interface delegates.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// A delegate made of a function's code and a target, which it does not retain, as MakeDelegate makes one of an instance
    /// function on a native class object; a null code gives a null delegate (DelegateOf; TO-DO-PAS "Platform: A Delegate's Code").
    /// </summary>
    IntPtr DelegateOfCode(IntPtr code, IntPtr target)
    {
        EnsureRuntime();
        var start = LLVMGetInsertBlock(_builder);
        var make = NewBlock("delegate.of");
        var done = NewBlock("delegate.of.done");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, code, ""), done, make);
        MoveTo(make);
        var made = EmitCall(_arrayNew.Type, _arrayNew.Function, [LLVMConstInt(_i64, 1, 0), LLVMConstInt(_i64, DelegateSize, 0), DelegateDescriptor()], mayThrow: false);
        LLVMBuildStore(_builder, code, At(made, PayloadOffset));
        LLVMBuildStore(_builder, target, At(made, DelegateTargetOffset));
        var madeEnd = LLVMGetInsertBlock(_builder);
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var result = LLVMBuildPhi(_builder, _ptr, "");
        LLVMAddIncoming(result, [LLVMConstNull(_ptr), made], [start, madeEnd], 2);
        return result;
    }

    /// <summary>A static function as a delegate calls it: with the target first, which it drops.</summary>
    /// <summary>A thunk's parameters from one on, to forward: each of its own, a large struct's copy and a large result's address among them.</summary>
    static IntPtr[] Forwarded(IntPtr thunk, int from) => [.. Enumerable.Range(from, (int)LLVMCountParams(thunk) - from).Select(i => LLVMGetParam(thunk, (uint)i))];

    /// <summary>A thunk's return of its callee's result: none for void, or for a large result, which the callee wrote at its address (ResultByAddress).</summary>
    void ReturnForwarded(IntPtr b, IntPtr result, Function callee)
    {
        if (callee.Return is VoidType || ResultByAddress(callee.Return, callee.ReturnsByRef)) LLVMBuildRetVoid(b);
        else LLVMBuildRet(b, result);
    }

    /// <summary>
    /// A delegate that calls native code at an address (TO-DO "Platform: Delegates of Native Code"): a delegate as MakeDelegate
    /// makes one, whose target is the address, not counted, and whose function is the type's <see cref="NativeThunk"/>; a null
    /// address gives a null delegate.
    /// </summary>
    IntPtr NativeDelegate(IntPtr address, DelegateType type)
    {
        EnsureRuntime();
        var start = LLVMGetInsertBlock(_builder);
        var make = NewBlock("native.delegate");
        var done = NewBlock("native.delegate.done");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, address, ""), done, make);
        MoveTo(make);
        var made = EmitCall(_arrayNew.Type, _arrayNew.Function, [LLVMConstInt(_i64, 1, 0), LLVMConstInt(_i64, DelegateSize, 0), DelegateDescriptor()], mayThrow: false);
        LLVMBuildStore(_builder, NativeThunk(type), At(made, PayloadOffset));
        LLVMBuildStore(_builder, address, At(made, DelegateTargetOffset));
        var madeEnd = LLVMGetInsertBlock(_builder);
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var result = LLVMBuildPhi(_builder, _ptr, "");
        LLVMAddIncoming(result, [LLVMConstNull(_ptr), made], [start, madeEnd], 2);
        return result;
    }

    /// <summary>
    /// The function of a delegate of native code: it takes the delegate's target, the code's address, then the delegate's
    /// arguments, and calls the address with Windows x64's convention, its arguments and its result as an export passes them,
    /// a bool as a byte (as C's and Windows' bool and Pascal's Boolean); one for each delegate type.
    /// </summary>
    IntPtr NativeThunk(DelegateType type)
    {
        if (_nativeThunks.TryGetValue(type, out var known)) return known;
        var sig = ComputeCAbiSignature(type.Parameters.Select((p, i) => (p, type.IsByRef(i))), type.Return, false, boolAsByte: true);
        var thunk = LLVMAddFunction(llvmModule, $"__nc_native_delegate.{_nativeThunks.Count}", DelegateSignature(type));
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try { EmitCAbiNativeThunkBody(b, thunk, type, sig); }
        finally { LLVMDisposeBuilder(b); }
        _nativeThunks[type] = thunk;
        return thunk;
    }

    IntPtr StaticThunk(string name)
    {
        if (_staticThunks.TryGetValue(name, out var known)) return known;
        var callee = _functions[name];
        var type = Signature(callee.Hnir.Parameters.Select(p => (p.Type, p.ByRef)), callee.Hnir.Return, false, _ptr)!.Value;
        var thunk = LLVMAddFunction(llvmModule, name + "$thunk", type);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var builder = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(builder, LLVMAppendBasicBlockInContext(context, thunk, "entry"));
            var arguments = Forwarded(thunk, 1);
            var result = LLVMBuildCall2(builder, callee.Type, callee.Value, arguments, (uint)arguments.Length, "");
            ReturnForwarded(builder, result, callee.Hnir);
        }
        finally { LLVMDisposeBuilder(builder); }
        return _staticThunks[name] = thunk;
    }

    /// <summary>
    /// __ithunk.F: calls the function in F's VMT slot of the receiver's class, so an override in a derived class wins. Its prefix,
    /// the two words right before its first instruction (LLVM's prefix data), is a mark (ThunkMark) and that slot's offset in a
    /// descriptor, by which a delegate of an interface's method knows the thunk in a table's entry, whatever image made the
    /// table, and takes the function in the slot of the object's class instead (DelegateFunction). Each image has its own
    /// thunks (ImageOwn), so that a table this image makes holds a thunk of its own with its prefix, neither exported nor patched at start.
    /// </summary>
    IntPtr Thunk(string implementation)
    {
        if (_thunks.TryGetValue(implementation, out var known)) return known;
        var (_, type, hnir) = _functions[implementation];
        var thunk = LLVMAddFunction(llvmModule, "__ithunk." + implementation, type);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var offset = (ulong)(VmtOffset + _ptrSize * _slots[implementation]);
        LLVMSetPrefixData(thunk, LLVMConstStructInContext(context, [LLVMConstInt(_i64, ThunkMark, 0), LLVMConstInt(_i64, offset, 0)], 2, 0));
        // A client's thunk of an imported function stays the client's, where that function's own body is not lowered, and at -O0
        // stays though the table that held it was imported: one passing a floating-point value needs _fltused, as LowerFunction's do.
        if (hnir.Return.IsFloating) _usesFloat = true;
        foreach (var p in hnir.Parameters)
            if (p.Type.IsFloating) _usesFloat = true;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, LLVMAppendBasicBlockInContext(context, thunk, "entry"));
            var parameters = Forwarded(thunk, 0);
            var descriptor = LLVMBuildLoad2(b, _ptr, parameters[0], "");
            var slot = LLVMBuildGEP2(b, _i8, descriptor, [PtrUInt(offset)], 1, "");
            var result = LLVMBuildCall2(b, type, LLVMBuildLoad2(b, _ptr, slot, ""), parameters, (uint)parameters.Length, "");
            if (_isPosix)
            {
                // LLVM's SelectionDAG demotes multi-field aggregate returns that exceed the target's return registers
                // (2 GP regs on x86_64 SysV, 8 on AArch64) to a hidden sret slot and disables tail-call lowering,
                // which triggers a fatal backend error on a call marked musttail. Keep musttail for all non-aggregate
                // and indirect-return thunks, and use a normal tail hint for by-value struct/nullable/fixed-buffer returns.
                var canMustTail = hnir.Return is VoidType || hnir.ReturnsByRef
                    || ResultByAddress(hnir.Return, hnir.ReturnsByRef)
                    || hnir.Return is not (StructType or NullableType or FixedBufferType or DistinctType);
                LLVMSetTailCallKind(result, canMustTail ? MustTail : 1 /* LLVMTailCallKind::Tail */);
            }
            ReturnForwarded(b, result, hnir);
        }
        finally { LLVMDisposeBuilder(b); }
        _thunks[implementation] = thunk;
        return thunk;
    }

    /// <summary>
    /// A delegate of an interface's method on a reference to the interface (TO-DO "Native C#: A Delegate of an Interface Method"), as
    /// the CLR binds one: its target the object the reference refers to, null-checked as the CLR's ldvirtftn checks it, and its function
    /// the implementation of the object's class, the entry of the reference's table for the method, resolved where it is a thunk of a
    /// class's virtual implementation (Thunk) to the function in that slot of the object's class (DelegateFunction), whatever image
    /// made the table, so that it equals a delegate of the class's method on the object. It retains a counted object, one whose
    /// table's header is even and not null (a box's, an array's, a string's, a counted class's), and not a class object, as a
    /// delegate of a class's method does not.
    /// </summary>
    IntPtr InterfaceDelegate(MakeDelegate md, InterfaceDef definition)
    {
        EnsureRuntime();
        var target = md.Target!;
        if (TypeOf(target) is InterfaceType given && given.Name != definition.Name) target = new HConvert(target, new InterfaceType(definition.Name)) { Span = md.Span };
        var index = definition.Methods.IndexOf(md.Function);
        if (TypeOf(target) is not InterfaceType || IsCom(TypeOf(target)) || index < 0)
        {
            Refuse($"a delegate of '{md.Function}' on a {TypeOf(target)}", md.Span);
            return LLVMConstNull(_ptr);
        }
        _interfaceDelegates.Add((definition.Name, md.Function));
        var reference = Expression(target);
        var table = LLVMBuildExtractValue(_builder, reference, 1, "");
        var instance = NullChecked(LLVMBuildExtractValue(_builder, reference, 0, ""));
        var entry = LLVMBuildLoad2(_builder, _ptr, LLVMBuildGEP2(_builder, _i8, table, [PtrInt(_ptrSize * index)], 1, ""), "");
        var function = DelegateFunction(instance, entry);
        var made = EmitCall(_arrayNew.Type, _arrayNew.Function, [LLVMConstInt(_i64, 1, 0), LLVMConstInt(_i64, DelegateSize, 0), DelegateDescriptor()], mayThrow: false);
        LLVMBuildStore(_builder, function, At(made, PayloadOffset));
        LLVMBuildStore(_builder, instance, At(made, DelegateTargetOffset));
        var header = LLVMBuildPtrToInt(_builder, LLVMBuildLoad2(_builder, _ptr, LLVMBuildGEP2(_builder, _ptr, table, [PtrInt(-1)], 1, ""), ""), _iptr, "");
        var counted = LLVMBuildAnd(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.NE, header, PtrInt(0), ""),
            LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, LLVMBuildAnd(_builder, header, PtrInt(1), ""), PtrInt(0), ""), "");
        EmitCall(_retain.Type, _retain.Function, [LLVMBuildSelect(_builder, counted, instance, LLVMConstNull(_ptr), "")], mayThrow: false);
        LLVMBuildStore(_builder, LLVMBuildZExt(_builder, counted, _iptr, ""), At(made, DelegateRetainedOffset));
        return made;
    }

    /// <summary>
    /// Whether a delegate's target in an object slot is counted, asked when the delegate is made: false for null, else CountedOnly's
    /// rule (a string, an array, a box, a delegate or a counted class's object, not a native class object). The delegate retains and
    /// releases only a counted one, so that its destroy function never reads a class object, which may be freed before it (the root
    /// implementation.md's trap "An object slot must not outlive the class object in it"; TO-DO "Native C#: An Extension Method's
    /// Group as a Delegate": an interface method's adapter, bound to the object as object, released one freed already).
    /// </summary>
    IntPtr CountedTarget(IntPtr target)
    {
        var start = LLVMGetInsertBlock(_builder);
        var read = NewBlock("target.kind");
        var done = NewBlock("target.counted");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, target, ""), done, read);
        MoveTo(read);
        var kind = LLVMBuildLoad2(_builder, _ptr, LLVMBuildLoad2(_builder, _ptr, target, ""), "");
        var tag = LLVMBuildAnd(_builder, LLVMBuildPtrToInt(_builder, kind, _iptr, ""), PtrInt(1), "");
        var counted = LLVMBuildOr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, kind, _countedRoot, ""),
            LLVMBuildICmp(_builder, LlvmIntPredicate.NE, tag, PtrInt(0), ""), "");
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var result = LLVMBuildPhi(_builder, _i1, "");
        LLVMAddIncoming(result, [LLVMConstInt(_i1, 0, 0), counted], [start, read], 2);
        return result;
    }

    /// <summary>
    /// The function a delegate of an interface's method holds for an object whose table holds the entry: where the entry is the thunk
    /// of a class's virtual implementation (Thunk), known by its prefix, the word before the entry being the offset of the thunk's
    /// slot in a descriptor and the word before that the mark (ThunkMark), the function in that slot of the object's class, which
    /// the thunk would call; else the entry itself (a class's implementation that is not virtual, a default member's adapter, a
    /// struct box's, a value's or an array's implementation, an adapted table's thunk). So it needs no list of thunks and holds
    /// wherever the table was made, the core's DLL or a library's: an image's code reaches the bytes before any function of an image,
    /// which follow the image's headers, padding or the end of other code, and a thunk's prefix is the only data in an image's code.
    /// The prefix is read only for an entry that is not null (a pruned value's), through an address made of an integer, since LLVM's
    /// object of a function holds no bytes before it, and a byte at a time aligned, assuming nothing of where an entry's function starts.
    /// An entry of another image's function holds its own address in that image, as every address of it does (ImportedFunction).
    /// </summary>
    IntPtr DelegateFunction(IntPtr instance, IntPtr entry)
    {
        var start = LLVMGetInsertBlock(_builder);
        var known = NewBlock("idelegate.entry");
        var slot = NewBlock("idelegate.slot");
        var done = NewBlock("idelegate.function");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, entry, ""), done, known);
        MoveTo(known);
        var prefix = LLVMBuildIntToPtr(_builder, LLVMBuildSub(_builder, LLVMBuildPtrToInt(_builder, entry, _iptr, ""), PtrInt(ThunkPrefix), ""), _ptr, "");
        var mark = LLVMBuildLoad2(_builder, _i64, prefix, "");
        LLVMSetAlignment(mark, 1);
        LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, mark, LLVMConstInt(_i64, ThunkMark, 0), ""), slot, done);
        MoveTo(slot);
        var offset = LLVMBuildLoad2(_builder, _i64, At(prefix, 8), "");
        LLVMSetAlignment(offset, 1);
        var descriptor = LLVMBuildLoad2(_builder, _ptr, instance, "");
        var byteOffset = _isX86 ? LLVMBuildTrunc(_builder, offset, _i32, "") : offset;
        var resolved = LLVMBuildLoad2(_builder, _ptr, LLVMBuildGEP2(_builder, _i8, descriptor, [byteOffset], 1, ""), "");
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var function = LLVMBuildPhi(_builder, _ptr, "");
        LLVMAddIncoming(function, [entry, entry, resolved], [start, known, slot], 3);
        return function;
    }

    /// <summary>
    /// What the interface delegates hold keeps an address of its own (Sections.cs), once every function is lowered: for each method
    /// the module makes delegates of, every class's implementation of it that is not virtual, and every array's, is marked, and every
    /// virtual one's slot, as a delegate bound through the VMT marks it.
    /// </summary>
    void CompleteInterfaceDelegates()
    {
        foreach (var (interfaceName, method) in _interfaceDelegates)
        {
            foreach (var info in _classes.Values)
                foreach (var implementation in info.Def.Implementations)
                {
                    if (implementation.InterfaceMethod != method || !_functions.TryGetValue(implementation.Function, out var implementing)) continue;
                    if (implementing.Hnir.Kind != FunctionKind.Virtual) _addressTaken.Add(implementation.Function);
                    else _delegateSlots.Add(implementation.Function);
                }
            foreach (var arrays in module.ArrayInterfaces)
                if (arrays.Interface == interfaceName)
                    foreach (var implementation in arrays.Implementations)
                        if (implementation.InterfaceMethod == method) _addressTaken.Add(implementation.Function);
        }
    }
}
