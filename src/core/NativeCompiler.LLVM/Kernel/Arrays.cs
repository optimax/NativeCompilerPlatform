// The runtime kernel's arrays (Kernel.cs): __nc_array_new and __nc_array_destroy, the destroy functions of arrays whose elements
// a frontend's finalizer ends or that have counted parts (__nc_array_destroy.T), and __nc_array_resize.T.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// The finalizer of a struct whose values end by a frontend's code (StructDef.Finalizer; TO-DO "Platform: Array Elements
    /// Finalized by the Frontend"), which an array's or a box's destroy calls on each element; null for any other type.
    /// </summary>
    string? FinalizerOf(HType type) => type is StructType s && _structs.TryGetValue(s.Name, out var known) ? known.Def.Finalizer : null;

    /// <summary>Whether destroying an array of an element type, or a box of it, has work: counted parts to release, or a finalizer to call.</summary>
    bool ElementsDestroyed(HType element) => element is StructType or InterfaceType or NullableType && CountedParts(element).Length != 0 || FinalizerOf(element) is not null;

    /// <summary>
    /// The destroy function of arrays of a struct with counted fields or a finalizer, or of a counted interface: it calls
    /// each element's finalizer, then releases its counted parts, the element ended whole before the next.
    /// </summary>
    IntPtr ElementArrayDestroy(HType element)
    {
        if (_structArrayDescriptors.TryGetValue(element.ToString(), out var known)) return known;
        var (fn, _) = RuntimeFunction("__nc_array_destroy." + element, _void, [_ptr]);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var p = LLVMGetParam(fn, 0);
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "body");
            var done = BlockOf(fn, "done");
            var structType = LlvmType(element)!.Value;
            LLVMPositionBuilderAtEnd(b, entry);
            var length = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, p, LengthOffset), ""), _i64, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var i = LLVMBuildPhi(b, _i64, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, i, length, ""), done, body);
            LLVMPositionBuilderAtEnd(b, body);
            var address = LLVMBuildGEP2(b, structType, At(b, p, 16), [i], 1, "");
            EndElement(b, address, element);
            var next = LLVMBuildAdd(b, i, LLVMConstInt(_i64, 1, 0), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(i, [LLVMConstInt(_i64, 0, 0), next], [entry, body], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _structArrayDescriptors[element.ToString()] = fn;
    }

    /// <summary>
    /// Ends one element of an array at its address, as the array's destroy does: a struct's or a counted interface's
    /// finalizer first, which may change its counted fields, then their release; a counted element released; another
    /// element has nothing to end.
    /// </summary>
    void EndElement(IntPtr b, IntPtr address, HType element)
    {
        if (ElementsDestroyed(element))
        {
            if (FinalizerOf(element) is { } finalizer)
            {
                if (!_functions.TryGetValue(finalizer, out var finalize)) throw new InvalidOperationException($"the finalizer '{finalizer}' of {element} is not declared");
                LLVMBuildCall2(b, finalize.Type, finalize.Value, [address], 1, "");
            }
            // A large struct's element released in place (TO-DO "Platform: Large Records Copied").
            if (IsLarge(element)) CallIn(b, StructCounter((StructType)element, release: true), address);
            else foreach (var (runtime, arguments) in Counting(b, LLVMBuildLoad2(b, LlvmType(element)!.Value, address, ""), element, retain: false)) CallIn(b, runtime, arguments);
        }
        else if (IsCountedType(element)) CallIn(b, _release, LLVMBuildLoad2(b, _ptr, address, ""));
    }

    readonly Dictionary<string, (IntPtr Function, IntPtr Type)> _arrayResizes = [];

    /// <summary>
    /// __nc_array_resize.T(p, n), ResizeArray's (TO-DO "Platform: An Unshared Array Resized in Place"): the unique array
    /// p of T resized to n elements, n not negative, and given back, maybe moved. A shared array traps, as does a length
    /// past the largest (__nc_array_new's); the elements from n on are ended as the array's destroy ends them, then
    /// HeapReAlloc keeps the others bitwise and zeroes those it adds (HEAP_ZERO_MEMORY), and the length is n.
    /// </summary>
    (IntPtr Function, IntPtr Type) ArrayResize(HType element)
    {
        if (_arrayResizes.TryGetValue(element.ToString(), out var known)) return known;
        var made = RuntimeFunction("__nc_array_resize." + element, _ptr, [_ptr, _i64]);
        _arrayResizes[element.ToString()] = made;
        var fn = made.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var p = LLVMGetParam(fn, 0);
            var n = LLVMGetParam(fn, 1);
            var entry = BlockOf(fn, "entry");
            var unique = BlockOf(fn, "unique");
            var reallocate = BlockOf(fn, "reallocate");
            var ok = BlockOf(fn, "ok");
            var fail = BlockOf(fn, "fail");
            var elementType = LlvmType(element)!.Value;
            LLVMPositionBuilderAtEnd(b, entry);
            var shared = LLVMBuildICmp(b, LlvmIntPredicate.NE, AtomicLoad(b, At(b, p, CountOffset)), LLVMConstInt(_i32, 1, 0), "");
            var tooLong = LLVMBuildICmp(b, LlvmIntPredicate.UGT, n, LLVMConstInt(_i64, MaxArrayLength, 0), "");
            LLVMBuildCondBr(b, LLVMBuildOr(b, shared, tooLong, ""), fail, unique);
            LLVMPositionBuilderAtEnd(b, unique);
            if (ElementsDestroyed(element) || IsCountedType(element))
            {
                // The dropped elements, from n to the old length, each ended whole before the next.
                var loop = BlockOf(fn, "loop");
                var body = BlockOf(fn, "body");
                var length = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, p, LengthOffset), ""), _i64, "");
                LLVMBuildBr(b, loop);
                LLVMPositionBuilderAtEnd(b, loop);
                var i = LLVMBuildPhi(b, _i64, "");
                LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.UGE, i, length, ""), reallocate, body);
                LLVMPositionBuilderAtEnd(b, body);
                EndElement(b, LLVMBuildGEP2(b, elementType, At(b, p, 16), [i], 1, ""), element);
                var next = LLVMBuildAdd(b, i, LLVMConstInt(_i64, 1, 0), "");
                LLVMBuildBr(b, loop);
                LLVMAddIncoming(i, [n, next], [unique, body], 2);
            }
            else LLVMBuildBr(b, reallocate);
            LLVMPositionBuilderAtEnd(b, reallocate);
            var oldLength = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, p, LengthOffset), ""), _i64, "");
            var oldBytes = LLVMBuildAdd(b, LLVMConstInt(_i64, 16, 0), LLVMBuildMul(b, oldLength, LLVMSizeOf(elementType), ""), "");
            var bytes = LLVMBuildAdd(b, LLVMConstInt(_i64, 16, 0), LLVMBuildMul(b, n, LLVMSizeOf(elementType), ""), "");
            var q = OsHeapReAllocZero(b, p, oldBytes, bytes);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, q, ""), fail, ok);
            LLVMPositionBuilderAtEnd(b, ok);
            LLVMBuildStore(b, LLVMBuildTrunc(b, n, _i32, ""), At(b, q, LengthOffset));
            LLVMBuildRet(b, q);
            LLVMPositionBuilderAtEnd(b, fail);
            TrapIn(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return made;
    }

    /// <summary>__nc_array_new(n, size, descriptor): n zeroed elements of size bytes, with a count of one; n is not negative.</summary>
    void EmitArrayNew(IntPtr b)
    {
        var fn = _arrayNew.Function;
        var n = LLVMGetParam(fn, 0);
        var size = LLVMGetParam(fn, 1);
        var descriptor = LLVMGetParam(fn, 2);
        var entry = BlockOf(fn, "entry");
        var allocate = BlockOf(fn, "allocate");
        var ok = BlockOf(fn, "ok");
        var fail = BlockOf(fn, "fail");
        LLVMPositionBuilderAtEnd(b, entry);
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.UGT, n, LLVMConstInt(_i64, MaxArrayLength, 0), ""), fail, allocate);
        LLVMPositionBuilderAtEnd(b, allocate);
        var bytes = LLVMBuildAdd(b, LLVMConstInt(_i64, 16, 0), LLVMBuildMul(b, n, size, ""), "");
        var p = OsHeapAllocZero(b, bytes);
        LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), fail, ok);
        LLVMPositionBuilderAtEnd(b, ok);
        LLVMBuildStore(b, descriptor, p);
        LLVMBuildStore(b, LLVMConstInt(_i32, 1, 0), At(b, p, CountOffset));
        LLVMBuildStore(b, LLVMBuildTrunc(b, n, _i32, ""), At(b, p, LengthOffset));
        LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Add, Live, LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.Monotonic, 0);
        LLVMBuildRet(b, p);
        LLVMPositionBuilderAtEnd(b, fail);
        TrapIn(b);
    }

    /// <summary>__nc_array_destroy(p): releases each element of an array of counted values, which are pointers.</summary>
    void EmitArrayDestroy(IntPtr b, IntPtr fn)
    {
        var p = LLVMGetParam(fn, 0);
        var entry = BlockOf(fn, "entry");
        var loop = BlockOf(fn, "loop");
        var body = BlockOf(fn, "body");
        var done = BlockOf(fn, "done");
        LLVMPositionBuilderAtEnd(b, entry);
        var length = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, p, LengthOffset), ""), _i64, "");
        LLVMBuildBr(b, loop);
        LLVMPositionBuilderAtEnd(b, loop);
        var i = LLVMBuildPhi(b, _i64, "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, i, length, ""), done, body);
        LLVMPositionBuilderAtEnd(b, body);
        var element = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, At(b, p, 16), [i], 1, ""), "");
        CallIn(b, _release, element);
        var next = LLVMBuildAdd(b, i, LLVMConstInt(_i64, 1, 0), "");
        LLVMBuildBr(b, loop);
        LLVMAddIncoming(i, [LLVMConstInt(_i64, 0, 0), next], [entry, body], 2);
        LLVMPositionBuilderAtEnd(b, done);
        LLVMBuildRetVoid(b);
    }
}
