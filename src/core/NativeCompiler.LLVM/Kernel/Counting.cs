// The runtime kernel's reference counting (Kernel.cs; Documents/architecture/strings-and-lifetime-v1-draft.md): the count of live
// counted objects, the strings' descriptor and the runtime's helpers made at the first use of a string (EnsureRuntime,
// EmitRuntime), and __nc_retain, __nc_release, __nc_iretain and __nc_irelease.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>The count of live reference-counted objects, which LiveObjects reads (draft, section 6).</summary>
    IntPtr Live
    {
        get
        {
            if (_live != IntPtr.Zero) return _live;
            _live = LLVMAddGlobal(llvmModule, _i32, "__nc_live");
            LLVMSetLinkage(_live, LlvmLinkage.Internal);
            LLVMSetInitializer(_live, LLVMConstInt(_i32, 0, 0));
            return _live;
        }
    }

    /// <summary>
    /// The strings' descriptor and the runtime helpers (draft, section 5), emitted at the first use of a string, so a
    /// program without strings imports nothing for them. They have builders of their own, so any point may ask.
    /// </summary>
    void EnsureRuntime()
    {
        if (_retain.Function == IntPtr.Zero) EmitRuntime();
    }

    /// <summary>
    /// The strings' descriptor, alone: literals need it, and a program whose only strings are its classes' names (in
    /// their descriptors) needs none of the helpers, which would import the heap functions.
    /// </summary>
    void EnsureStringDescriptor()
    {
        if (_stringDescriptor != IntPtr.Zero) return;
        // Every counted kind's descriptor has desc.Counted as its base, which is how the dynamic retain and release of
        // an object slot tell a string, an array or a box from a native class object, whose chain ends at object.
        var descriptorType = LLVMStructTypeInContext(context, [_ptr, _ptr, _ptr], 3, 0);
        _countedRoot = LLVMAddGlobal(llvmModule, descriptorType, "desc.Counted");
        LLVMSetInitializer(_countedRoot, LLVMConstNull(descriptorType));
        LLVMSetGlobalConstant(_countedRoot, 1);
        LLVMSetLinkage(_countedRoot, LlvmLinkage.Internal);
        _stringDescriptor = Descriptor("desc.String", LLVMConstNull(_ptr), kind: HType.String);
        // Its name is a string literal, whose descriptor it is: made once the descriptor exists.
        var named = _counted.FindIndex(c => c.Descriptor == _stringDescriptor);
        _counted[named] = _counted[named] with { Third = Literal(NetName(HType.String)) };
    }

    void EmitRuntime()
    {
        EnsureStringDescriptor();
        _retain = RuntimeFunction("__nc_retain", _void, [_ptr]);
        _release = RuntimeFunction("__nc_release", _void, [_ptr]);
        _iretain = RuntimeFunction("__nc_iretain", _void, [_ptr, _ptr]);
        _irelease = RuntimeFunction("__nc_irelease", _void, [_ptr, _ptr]);
        _stringNew = RuntimeFunction("__nc_string_new", _ptr, [_i32]);
        _concat = RuntimeFunction("__nc_concat", _ptr, [_ptr, _ptr]);
        _equals = RuntimeFunction("__nc_string_equals", _i1, [_ptr, _ptr]);
        _arrayNew = RuntimeFunction("__nc_array_new", _ptr, [_i64, _i64, _ptr]);
        var arrayDestroy = RuntimeFunction("__nc_array_destroy", _void, [_ptr]);
        // Arrays of counted elements release them (ArrayDescriptor, one descriptor per element type).
        _arrayDestroy = arrayDestroy.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            EmitRetain(b);
            EmitRelease(b);
            EmitInterfaceCount(b, _iretain.Function, _retain, slot: 0);
            EmitInterfaceCount(b, _irelease.Function, _release, slot: 1);
            EmitStringNew(b);
            EmitConcat(b);
            EmitEquals(b);
            EmitArrayNew(b);
            EmitArrayDestroy(b, arrayDestroy.Function);
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>__nc_retain(p): null, native class objects and immortal objects aside, one reference more.</summary>
    void EmitRetain(IntPtr b)
    {
        var fn = _retain.Function;
        var p = LLVMGetParam(fn, 0);
        var entry = BlockOf(fn, "entry");
        var check = BlockOf(fn, "check");
        var add = BlockOf(fn, "add");
        var done = BlockOf(fn, "done");
        LLVMPositionBuilderAtEnd(b, entry);
        LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), done, BlockOf(fn, "kind"));
        CountedOnly(b, fn, p, check, done, "retain");
        LLVMPositionBuilderAtEnd(b, check);
        var count = At(b, p, CountOffset);
        if (_trace) CheckNotFreed(b, fn, p, count, "retain");
        LLVMBuildCondBr(b, IsNegative(b, AtomicLoad(b, count)), done, add);
        LLVMPositionBuilderAtEnd(b, add);
        LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Add, count, LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.Monotonic, 0);
        LLVMBuildBr(b, done);
        LLVMPositionBuilderAtEnd(b, done);
        LLVMBuildRetVoid(b);
    }

    /// <summary>
    /// __nc_iretain(object, table) and __nc_irelease(object, table): a counted interface's reference retained or
    /// released as its table's header says (TO-DO-PAS "Native Pascal: Interfaces"): null (a null reference has no table,
    /// or its objects are not counted), nothing; even, a counted object's table, the runtime's retain or release of the
    /// object; odd, the address plus one of the object's own retain and release functions (SelfCounting), the one at
    /// slot called with the object. Under BackendOptions.Trace, that object, a class object, is checked first, as an
    /// interface call on it is (TO-DO "Platform: --trace Checks a Freed Object's Class and Its Own Interface Counting"):
    /// one that Free has freed is reported (CheckClassNotFreed), where its own function would run on it unreported.
    /// </summary>
    void EmitInterfaceCount(IntPtr b, IntPtr fn, (IntPtr Function, IntPtr Type) counted, int slot)
    {
        var instance = LLVMGetParam(fn, 0);
        var table = LLVMGetParam(fn, 1);
        var entry = BlockOf(fn, "entry");
        var read = BlockOf(fn, "header");
        var kind = BlockOf(fn, "kind");
        var count = BlockOf(fn, "counted");
        var own = BlockOf(fn, "own");
        var done = BlockOf(fn, "done");
        LLVMPositionBuilderAtEnd(b, entry);
        LLVMBuildCondBr(b, LLVMBuildIsNull(b, table, ""), done, read);
        LLVMPositionBuilderAtEnd(b, read);
        var header = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, table, [PtrInt(-1)], 1, ""), "");
        LLVMBuildCondBr(b, LLVMBuildIsNull(b, header, ""), done, kind);
        LLVMPositionBuilderAtEnd(b, kind);
        var tag = LLVMBuildAnd(b, LLVMBuildPtrToInt(b, header, _iptr, ""), PtrInt(1), "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, tag, PtrInt(0), ""), count, own);
        LLVMPositionBuilderAtEnd(b, count);
        CallIn(b, counted, instance);
        LLVMBuildBr(b, done);
        LLVMPositionBuilderAtEnd(b, own);
        if (_trace) CheckClassNotFreed(b, fn, LLVMBuildLoad2(b, _ptr, instance, ""), $"interface {(slot == 0 ? "retain" : "release")} of an object freed already");
        var functions = LLVMBuildGEP2(b, _i8, header, [PtrInt(-1)], 1, "");
        var function = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, functions, [PtrInt(slot)], 1, ""), "");
        var type = LLVMFunctionType(_void, [_ptr], 1, 0);
        LLVMBuildCall2(b, type, function, [instance], 1, "");
        LLVMBuildBr(b, done);
        LLVMPositionBuilderAtEnd(b, done);
        LLVMBuildRetVoid(b);
    }

    /// <summary>
    /// __nc_release(p): null and immortal objects aside, one reference fewer; the last one runs the descriptor's
    /// destroy function, if any, and frees the object.
    /// </summary>
    void EmitRelease(IntPtr b)
    {
        var fn = _release.Function;
        var p = LLVMGetParam(fn, 0);
        var entry = BlockOf(fn, "entry");
        var check = BlockOf(fn, "check");
        var subtract = BlockOf(fn, "subtract");
        var free = BlockOf(fn, "free");
        var done = BlockOf(fn, "done");
        LLVMPositionBuilderAtEnd(b, entry);
        LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), done, BlockOf(fn, "kind"));
        CountedOnly(b, fn, p, check, done, "release");
        LLVMPositionBuilderAtEnd(b, check);
        var count = At(b, p, CountOffset);
        if (_trace) CheckNotFreed(b, fn, p, count, "release");
        LLVMBuildCondBr(b, IsNegative(b, AtomicLoad(b, count)), done, subtract);
        LLVMPositionBuilderAtEnd(b, subtract);
        // Acquire and release: the thread that frees sees every other thread's last use.
        var old = LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Sub, count, LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.AcquireRelease, 0);
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, old, LLVMConstInt(_i32, 1, 0), ""), free, done);
        LLVMPositionBuilderAtEnd(b, free);
        // The descriptor's destroy function releases what the object holds (an array's counted elements).
        var destroy = LLVMBuildLoad2(b, _ptr, At(b, LLVMBuildLoad2(b, _ptr, p, ""), DestroyOffset), "");
        var destroying = BlockOf(fn, "destroy");
        var memory = BlockOf(fn, "memory");
        LLVMBuildCondBr(b, LLVMBuildIsNull(b, destroy, ""), memory, destroying);
        LLVMPositionBuilderAtEnd(b, destroying);
        LLVMBuildCall2(b, LLVMFunctionType(_void, [_ptr], 1, 0), destroy, [p], 1, "");
        LLVMBuildBr(b, memory);
        LLVMPositionBuilderAtEnd(b, memory);
        LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Sub, Live, LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.Monotonic, 0);
        // With BackendOptions.Trace, kept from the heap, its count marked freed (CheckNotFreed), and where it was freed noted.
        if (_trace)
        {
            LLVMBuildStore(b, LLVMConstInt(_i32, unchecked((ulong)FreedCount), 1), count);
            var (ring, next) = FreedRing();
            var index = LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Add, next, LLVMConstInt(_i64, 1, 0), LlvmAtomicOrdering.Monotonic, 0);
            var slot = LLVMBuildMul(b, LLVMBuildAnd(b, index, LLVMConstInt(_i64, FreedRingSize - 1, 0), ""), LLVMConstInt(_i64, 2, 0), "");
            LLVMBuildStore(b, p, LLVMBuildGEP2(b, _ptr, ring, [slot], 1, ""));
            var returnAddress = LLVMBuildCall2(b, LLVMFunctionType(_ptr, [_i32], 1, 0), Intrinsic("llvm.returnaddress", [_ptr]), [LLVMConstInt(_i32, 0, 0)], 1, "");
            LLVMBuildStore(b, returnAddress, LLVMBuildGEP2(b, _ptr, ring, [LLVMBuildAdd(b, slot, LLVMConstInt(_i64, 1, 0), "")], 1, ""));
        }
        else OsHeapFree(b, p);
        LLVMBuildBr(b, done);
        LLVMPositionBuilderAtEnd(b, done);
        LLVMBuildRetVoid(b);
    }
}
