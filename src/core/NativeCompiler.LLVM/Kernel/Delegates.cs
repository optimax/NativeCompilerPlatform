// The runtime kernel's delegates (Kernel.cs): the delegates' descriptor and its destroy function (__nc_delegate_destroy), combined
// delegates (__nc_invoke_all.N, __nc_delegate_combine, __nc_delegate_remove, __nc_delegate_equal), and the delegates' Equals and
// GetHashCode (__nc_delegate_equals, __nc_delegate_hash).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// The descriptor of delegates: counted, and its destroy function (__nc_delegate_destroy) releases the target where the
    /// delegate retained it when it was made, which its third word says (DelegateSize). A counted target (a closure) is so
    /// kept alive. A native class object is not counted, so a delegate of one neither retains nor releases it: the object
    /// may be freed before the delegate (one that frees itself in the method the delegate calls; TO-DO "Async and Await"),
    /// and a release would read its freed memory to learn it is not counted.
    /// </summary>
    IntPtr DelegateDescriptor()
    {
        EnsureStringDescriptor();
        if (_delegateDescriptor != IntPtr.Zero) return _delegateDescriptor;
        EnsureRuntime();
        var destroy = LLVMAddFunction(llvmModule, "__nc_delegate_destroy", LLVMFunctionType(_void, [_ptr], 1, 0));
        LLVMSetLinkage(destroy, LlvmLinkage.Internal);
        var builder = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(builder, LLVMAppendBasicBlockInContext(context, destroy, "entry"));
            var made = LLVMGetParam(destroy, 0);
            var retained = BlockOf(destroy, "retained");
            var done = BlockOf(destroy, "done");
            LLVMBuildCondBr(builder, LLVMBuildIsNotNull(builder, LLVMBuildLoad2(builder, _iptr, At(builder, made, DelegateRetainedOffset), ""), ""), retained, done);
            LLVMPositionBuilderAtEnd(builder, retained);
            var target = LLVMBuildLoad2(builder, _ptr, At(builder, made, DelegateTargetOffset), "");
            LLVMBuildCall2(builder, _release.Type, _release.Function, [target], 1, "");
            LLVMBuildBr(builder, done);
            LLVMPositionBuilderAtEnd(builder, done);
            LLVMBuildRetVoid(builder);
        }
        finally { LLVMDisposeBuilder(builder); }
        // Of the delegates' kind, whatever their signature: object's Equals and GetHashCode compare and hash by method and target (ObjectMethodOf).
        return _delegateDescriptor = Descriptor("desc.Delegate", destroy, Literal("System.Delegate"), new DelegateType([], HType.Void), map: DelegateMap());
    }

    // ----- Combined delegates (TO-DO "M6: Combined Delegates and Events") -----

    (IntPtr Function, IntPtr Type) _delegateCombine, _delegateRemove;
    IntPtr _delegateListDescriptor;
    readonly Dictionary<DelegateType, IntPtr> _invokeAll = [];

    /// <summary>
    /// A combined delegate's function for its signature (__nc_invoke_all.N): its target is the array of the delegates it
    /// invokes, which it calls in order with its own arguments, releasing each one's result but the last's, which it returns;
    /// a given result's storage, its caller's, given to every call (the lifetime draft's section 9.4). A delegate is combined when its function is its type's invoke-all function.
    /// </summary>
    IntPtr InvokeAll(DelegateType type)
    {
        if (_invokeAll.TryGetValue(type, out var known)) return known;
        EnsureRuntime();
        var signature = DelegateSignature(type);
        var fn = LLVMAddFunction(llvmModule, $"__nc_invoke_all.{_invokeAll.Count}", signature);
        var byAddress = ResultByAddress(type.Return, false);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _invokeAll[type] = fn;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "body");
            var last = BlockOf(fn, "last");
            LLVMPositionBuilderAtEnd(b, entry);
            var list = LLVMGetParam(fn, 0);
            var lastIndex = LLVMBuildSub(b, LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, list, LengthOffset), ""), _i64, ""), LLVMConstInt(_i64, 1, 0), "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var i = LLVMBuildPhi(b, _i64, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, i, lastIndex, ""), last, body);
            LLVMPositionBuilderAtEnd(b, body);
            var result = CallListed(b, fn, signature, list, i, type);
            // A large result is written at the invoke-all function's own result address, and its parts released there. A given
            // result's storage is its caller's, begun, which every call writes into as its result is assigned, the last call's
            // left there (the lifetime draft's section 9.4): nothing is released between them.
            if (Given(type.Return)) { }
            else if (byAddress && CountedParts(type.Return).Length != 0)
                CallIn(b, StructCounter((StructType)type.Return, release: true), LLVMGetParam(fn, (uint)type.Parameters.Length + 1));
            else if (!byAddress) foreach (var (runtime, arguments) in Counting(b, result, type.Return, retain: false)) CallIn(b, runtime, arguments);
            var bodyEnd = LLVMGetInsertBlock(b);
            var next = LLVMBuildAdd(b, i, LLVMConstInt(_i64, 1, 0), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(i, [LLVMConstInt(_i64, 0, 0), next], [entry, bodyEnd], 2);
            LLVMPositionBuilderAtEnd(b, last);
            var final = CallListed(b, fn, signature, list, lastIndex, type);
            if (type.Return is VoidType || byAddress) LLVMBuildRetVoid(b);
            else LLVMBuildRet(b, final);
        }
        finally { LLVMDisposeBuilder(b); }
        return fn;
    }

    /// <summary>
    /// A call of the delegate at an index of a combined delegate's array, with the arguments of the invoke-all function, a
    /// large result's address among them; a large struct by value is copied for each delegate, which may change it as its own (ByCopy).
    /// </summary>
    IntPtr CallListed(IntPtr b, IntPtr fn, IntPtr signature, IntPtr list, IntPtr index, DelegateType type)
    {
        var listed = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, At(b, list, 16), [index], 1, ""), "");
        var function = LLVMBuildLoad2(b, _ptr, At(b, listed, PayloadOffset), "");
        var count = (int)LLVMCountParams(fn);
        var arguments = new IntPtr[count];
        arguments[0] = LLVMBuildLoad2(b, _ptr, At(b, listed, DelegateTargetOffset), "");
        for (int k = 1; k < count; k++)
        {
            var argument = LLVMGetParam(fn, (uint)k);
            if (k - 1 < type.Parameters.Length && ByCopy(type.Parameters[k - 1], type.IsByRef(k - 1)) && type.Parameters[k - 1] is var copied)
            {
                var size = LayoutSize(LlvmType(copied)!.Value);
                var copy = EntryAlloca(fn, LLVMArrayType2(_i8, size), CopyAlignment(copied));
                LLVMBuildMemCpy(b, copy, CopyAlignment(copied), argument, CopyAlignment(copied), LLVMConstInt(_i64, size, 0));
                argument = copy;
            }
            arguments[k] = argument;
        }
        return LLVMBuildCall2(b, signature, function, arguments, (uint)arguments.Length, "");
    }

    /// <summary>The descriptor of combined delegates' arrays, whose destroy function releases the delegates in them.</summary>
    IntPtr DelegateListDescriptor()
    {
        if (_delegateListDescriptor != IntPtr.Zero) return _delegateListDescriptor;
        EnsureRuntime();
        return _delegateListDescriptor = Descriptor("desc.Array.System.Delegate[]", _arrayDestroy, Literal("System.Delegate[]"));
    }

    /// <summary>
    /// __nc_delegate_combine(a, b, invokeAll): the other where one is null, retained; else a new combined delegate of a's
    /// delegates and then b's, each retained in its array (a combined one's own, flattened), with the invoke-all function.
    /// </summary>
    (IntPtr Function, IntPtr Type) DelegateCombine()
    {
        if (_delegateCombine.Function != IntPtr.Zero) return _delegateCombine;
        EnsureRuntime();
        var (delegates, lists) = (DelegateDescriptor(), DelegateListDescriptor());
        _delegateCombine = RuntimeFunction("__nc_delegate_combine", _ptr, [_ptr, _ptr, _ptr]);
        var fn = _delegateCombine.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var (left, right, invokeAll) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
            var entry = BlockOf(fn, "entry");
            var checkRight = BlockOf(fn, "right");
            var both = BlockOf(fn, "both");
            var giveRight = BlockOf(fn, "give.right");
            var giveLeft = BlockOf(fn, "give.left");
            LLVMPositionBuilderAtEnd(b, entry);
            var (leftSlot, rightSlot) = (Slot(b, left), Slot(b, right));
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, left, ""), giveRight, checkRight);
            LLVMPositionBuilderAtEnd(b, checkRight);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, right, ""), giveLeft, both);
            LLVMPositionBuilderAtEnd(b, both);
            var (leftItems, leftCount) = Listed(b, fn, left, leftSlot);
            var (rightItems, rightCount) = Listed(b, fn, right, rightSlot);
            var list = CallIn(b, _arrayNew, LLVMBuildAdd(b, leftCount, rightCount, ""), LLVMConstInt(_i64, (ulong)_ptrSize, 0), lists);
            CopyRetained(b, fn, leftItems, leftCount, list, LLVMConstInt(_i64, 0, 0));
            CopyRetained(b, fn, rightItems, rightCount, list, leftCount);
            LLVMBuildRet(b, NewCombined(b, list, invokeAll, delegates));
            LLVMPositionBuilderAtEnd(b, giveRight);
            CallIn(b, _retain, right);
            LLVMBuildRet(b, right);
            LLVMPositionBuilderAtEnd(b, giveLeft);
            CallIn(b, _retain, left);
            LLVMBuildRet(b, left);
        }
        finally { LLVMDisposeBuilder(b); }
        return _delegateCombine;
    }

    /// <summary>
    /// __nc_delegate_remove(a, b, invokeAll): a without the last run of b's delegates in a's, each matched by its function and
    /// target (the same delegate, or one made again of the same method on the same object); a retained where there is none
    /// (or b is null), null for none left, the one left retained, or a new combined delegate of the rest, each retained.
    /// </summary>
    (IntPtr Function, IntPtr Type) DelegateRemove()
    {
        if (_delegateRemove.Function != IntPtr.Zero) return _delegateRemove;
        EnsureRuntime();
        var (delegates, lists) = (DelegateDescriptor(), DelegateListDescriptor());
        _delegateRemove = RuntimeFunction("__nc_delegate_remove", _ptr, [_ptr, _ptr, _ptr]);
        var fn = _delegateRemove.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var (source, value, invokeAll) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
            var entry = BlockOf(fn, "entry");
            var checkValue = BlockOf(fn, "value");
            var lists2 = BlockOf(fn, "lists");
            var search = BlockOf(fn, "search");
            var compare = BlockOf(fn, "compare");
            var compareBody = BlockOf(fn, "compare.body");
            var compareNext = BlockOf(fn, "compare.next");
            var mismatch = BlockOf(fn, "mismatch");
            var found = BlockOf(fn, "found");
            var notEmpty = BlockOf(fn, "not.empty");
            var single = BlockOf(fn, "single");
            var many = BlockOf(fn, "many");
            var giveNull = BlockOf(fn, "give.null");
            var giveSource = BlockOf(fn, "give.source");
            LLVMPositionBuilderAtEnd(b, entry);
            var (sourceSlot, valueSlot) = (Slot(b, source), Slot(b, value));
            var startSlot = LLVMBuildAlloca(b, _i64, "start");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, source, ""), giveNull, checkValue);
            LLVMPositionBuilderAtEnd(b, checkValue);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, value, ""), giveSource, lists2);
            LLVMPositionBuilderAtEnd(b, lists2);
            var (sourceItems, sourceCount) = Listed(b, fn, source, sourceSlot);
            var (valueItems, valueCount) = Listed(b, fn, value, valueSlot);
            LLVMBuildStore(b, LLVMBuildSub(b, sourceCount, valueCount, ""), startSlot);
            LLVMBuildBr(b, search);
            // The last start where b's delegates are a's, from the end back.
            LLVMPositionBuilderAtEnd(b, search);
            var start = LLVMBuildLoad2(b, _i64, startSlot, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.SLT, start, LLVMConstInt(_i64, 0, 0), ""), giveSource, compare);
            LLVMPositionBuilderAtEnd(b, compare);
            var k = LLVMBuildPhi(b, _i64, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, k, valueCount, ""), compareBody, found);
            LLVMPositionBuilderAtEnd(b, compareBody);
            var x = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, sourceItems, [LLVMBuildAdd(b, start, k, "")], 1, ""), "");
            var y = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, valueItems, [k], 1, ""), "");
            var sameFunction = LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, At(b, x, PayloadOffset), ""), LLVMBuildLoad2(b, _ptr, At(b, y, PayloadOffset), ""), "");
            var sameTarget = LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, At(b, x, DelegateTargetOffset), ""), LLVMBuildLoad2(b, _ptr, At(b, y, DelegateTargetOffset), ""), "");
            var same = LLVMBuildOr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, x, y, ""), LLVMBuildAnd(b, sameFunction, sameTarget, ""), "");
            LLVMBuildCondBr(b, same, compareNext, mismatch);
            LLVMPositionBuilderAtEnd(b, compareNext);
            var nextK = LLVMBuildAdd(b, k, LLVMConstInt(_i64, 1, 0), "");
            LLVMBuildBr(b, compare);
            LLVMAddIncoming(k, [LLVMConstInt(_i64, 0, 0), nextK], [search, compareNext], 2);
            LLVMPositionBuilderAtEnd(b, mismatch);
            LLVMBuildStore(b, LLVMBuildSub(b, start, LLVMConstInt(_i64, 1, 0), ""), startSlot);
            LLVMBuildBr(b, search);
            // Found at start: what is left of a.
            LLVMPositionBuilderAtEnd(b, found);
            var rest = LLVMBuildSub(b, sourceCount, valueCount, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, rest, LLVMConstInt(_i64, 0, 0), ""), giveNull, notEmpty);
            LLVMPositionBuilderAtEnd(b, notEmpty);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, rest, LLVMConstInt(_i64, 1, 0), ""), single, many);
            LLVMPositionBuilderAtEnd(b, single);
            var leftIndex = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, start, LLVMConstInt(_i64, 0, 0), ""), valueCount, LLVMConstInt(_i64, 0, 0), "");
            var left = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, sourceItems, [leftIndex], 1, ""), "");
            CallIn(b, _retain, left);
            LLVMBuildRet(b, left);
            LLVMPositionBuilderAtEnd(b, many);
            var list = CallIn(b, _arrayNew, rest, LLVMConstInt(_i64, (ulong)_ptrSize, 0), lists);
            CopyRetained(b, fn, sourceItems, start, list, LLVMConstInt(_i64, 0, 0));
            var after = LLVMBuildAdd(b, start, valueCount, "");
            CopyRetained(b, fn, LLVMBuildGEP2(b, _ptr, sourceItems, [after], 1, ""), LLVMBuildSub(b, sourceCount, after, ""), list, start);
            LLVMBuildRet(b, NewCombined(b, list, invokeAll, delegates));
            LLVMPositionBuilderAtEnd(b, giveNull);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
            LLVMPositionBuilderAtEnd(b, giveSource);
            CallIn(b, _retain, source);
            LLVMBuildRet(b, source);
        }
        finally { LLVMDisposeBuilder(b); }
        return _delegateRemove;
    }

    (IntPtr Function, IntPtr Type) _delegateEqual;

    /// <summary>
    /// __nc_delegate_equal(a, b), 1 or 0 (TO-DO-PAS "Platform: Delegates Compared"): 1 for the same object (two nulls too),
    /// 0 where one is null, else 1 where they invoke as many delegates and each of a's matches b's at its place by its
    /// function and target, as .NET's Delegate.Equals compares them.
    /// </summary>
    (IntPtr Function, IntPtr Type) DelegateEqual()
    {
        if (_delegateEqual.Function != IntPtr.Zero) return _delegateEqual;
        EnsureRuntime();
        _delegateEqual = RuntimeFunction("__nc_delegate_equal", _i32, [_ptr, _ptr]);
        var fn = _delegateEqual.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var (left, right) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
            var entry = BlockOf(fn, "entry");
            var checkNull = BlockOf(fn, "null");
            var lists = BlockOf(fn, "lists");
            var compare = BlockOf(fn, "compare");
            var body = BlockOf(fn, "compare.body");
            var next = BlockOf(fn, "compare.next");
            var yes = BlockOf(fn, "yes");
            var no = BlockOf(fn, "no");
            LLVMPositionBuilderAtEnd(b, entry);
            var (leftSlot, rightSlot) = (Slot(b, left), Slot(b, right));
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, left, right, ""), yes, checkNull);
            LLVMPositionBuilderAtEnd(b, checkNull);
            LLVMBuildCondBr(b, LLVMBuildOr(b, LLVMBuildIsNull(b, left, ""), LLVMBuildIsNull(b, right, ""), ""), no, lists);
            LLVMPositionBuilderAtEnd(b, lists);
            var (leftItems, leftCount) = Listed(b, fn, left, leftSlot);
            var (rightItems, rightCount) = Listed(b, fn, right, rightSlot);
            var counted = LLVMGetInsertBlock(b);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, leftCount, rightCount, ""), compare, no);
            LLVMPositionBuilderAtEnd(b, compare);
            var k = LLVMBuildPhi(b, _i64, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, k, leftCount, ""), body, yes);
            LLVMPositionBuilderAtEnd(b, body);
            var x = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, leftItems, [k], 1, ""), "");
            var y = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, rightItems, [k], 1, ""), "");
            var sameFunction = LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, At(b, x, PayloadOffset), ""), LLVMBuildLoad2(b, _ptr, At(b, y, PayloadOffset), ""), "");
            var sameTarget = LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, At(b, x, DelegateTargetOffset), ""), LLVMBuildLoad2(b, _ptr, At(b, y, DelegateTargetOffset), ""), "");
            var same = LLVMBuildOr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, x, y, ""), LLVMBuildAnd(b, sameFunction, sameTarget, ""), "");
            LLVMBuildCondBr(b, same, next, no);
            LLVMPositionBuilderAtEnd(b, next);
            var nextK = LLVMBuildAdd(b, k, LLVMConstInt(_i64, 1, 0), "");
            LLVMBuildBr(b, compare);
            LLVMAddIncoming(k, [LLVMConstInt(_i64, 0, 0), nextK], [counted, next], 2);
            LLVMPositionBuilderAtEnd(b, yes);
            LLVMBuildRet(b, LLVMConstInt(_i32, 1, 0));
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i32, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _delegateEqual;
    }

    /// <summary>A value in a stack slot of the function's entry, as a list of one delegate (Listed).</summary>
    IntPtr Slot(IntPtr b, IntPtr value)
    {
        var slot = LLVMBuildAlloca(b, _ptr, "");
        LLVMBuildStore(b, value, slot);
        return slot;
    }

    /// <summary>
    /// The delegates a delegate (not null) invokes, as where they are and how many: a combined one's array's elements, or
    /// itself, in its slot. A combined delegate is known by its third word (DelegateCombined).
    /// </summary>
    (IntPtr Items, IntPtr Count) Listed(IntPtr b, IntPtr fn, IntPtr d, IntPtr slot)
    {
        var combined = LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _iptr, At(b, d, DelegateRetainedOffset), ""), PtrInt(DelegateCombined), "");
        var whenCombined = BlockOf(fn, "combined");
        var join = BlockOf(fn, "listed");
        var from = LLVMGetInsertBlock(b);
        LLVMBuildCondBr(b, combined, whenCombined, join);
        LLVMPositionBuilderAtEnd(b, whenCombined);
        var list = LLVMBuildLoad2(b, _ptr, At(b, d, DelegateTargetOffset), "");
        var length = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, list, LengthOffset), ""), _i64, "");
        var elements = At(b, list, 16);
        LLVMBuildBr(b, join);
        LLVMPositionBuilderAtEnd(b, join);
        var items = LLVMBuildPhi(b, _ptr, "");
        LLVMAddIncoming(items, [slot, elements], [from, whenCombined], 2);
        var count = LLVMBuildPhi(b, _i64, "");
        LLVMAddIncoming(count, [LLVMConstInt(_i64, 1, 0), length], [from, whenCombined], 2);
        return (items, count);
    }

    /// <summary>Count delegates from where they are into a new array's elements from an index, each retained.</summary>
    void CopyRetained(IntPtr b, IntPtr fn, IntPtr items, IntPtr count, IntPtr list, IntPtr at)
    {
        var from = LLVMGetInsertBlock(b);
        var loop = BlockOf(fn, "copy");
        var body = BlockOf(fn, "copy.body");
        var done = BlockOf(fn, "copied");
        LLVMBuildBr(b, loop);
        LLVMPositionBuilderAtEnd(b, loop);
        var k = LLVMBuildPhi(b, _i64, "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, k, count, ""), body, done);
        LLVMPositionBuilderAtEnd(b, body);
        var item = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, items, [k], 1, ""), "");
        CallIn(b, _retain, item);
        LLVMBuildStore(b, item, LLVMBuildGEP2(b, _ptr, At(b, list, 16), [LLVMBuildAdd(b, at, k, "")], 1, ""));
        var next = LLVMBuildAdd(b, k, LLVMConstInt(_i64, 1, 0), "");
        LLVMBuildBr(b, loop);
        LLVMAddIncoming(k, [LLVMConstInt(_i64, 0, 0), next], [from, body], 2);
        LLVMPositionBuilderAtEnd(b, done);
    }

    /// <summary>A new combined delegate: the invoke-all function and the array, whose one count it takes.</summary>
    IntPtr NewCombined(IntPtr b, IntPtr list, IntPtr invokeAll, IntPtr delegates)
    {
        var made = CallIn(b, _arrayNew, LLVMConstInt(_i64, 1, 0), LLVMConstInt(_i64, DelegateSize, 0), delegates);
        LLVMBuildStore(b, invokeAll, At(b, made, PayloadOffset));
        LLVMBuildStore(b, list, At(b, made, DelegateTargetOffset));
        // The list is the delegate's: its destroy releases it, and its third word marks it combined (Listed).
        LLVMBuildStore(b, PtrInt(DelegateCombined), At(b, made, DelegateRetainedOffset));
        return made;
    }

    /// <summary>
    /// A combined delegate's third word: it retained its target, the array of the delegates it invokes. It tells a combined
    /// delegate from one whatever its type (TO-DO "Native C#: Delegates Equal by Method and Target"): object's Equals and
    /// GetHashCode know none, and each image has invoke-all functions of its own.
    /// </summary>
    const long DelegateCombined = 2;

    /// <summary>
    /// A delegate's function (at 16) or its target (at 24), a pointer, null for a null delegate (DelegateCode, DelegateTarget;
    /// TO-DO-PAS "Platform: A Delegate's Code").
    /// </summary>
    IntPtr DelegatePart(IntPtr made, int offset)
    {
        var start = LLVMGetInsertBlock(_builder);
        var read = NewBlock("delegate.part");
        var done = NewBlock("delegate.part.done");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, made, ""), done, read);
        MoveTo(read);
        var part = LLVMBuildLoad2(_builder, _ptr, At(made, offset), "");
        var readEnd = LLVMGetInsertBlock(_builder);
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var result = LLVMBuildPhi(_builder, _ptr, "");
        LLVMAddIncoming(result, [LLVMConstNull(_ptr), part], [start, readEnd], 2);
        return result;
    }

    /// <summary>
    /// __nc_delegate_equals, the delegates' Equals (TO-DO "Native C#: Delegates Equal by Method and Target"): false for null
    /// and for an object that is no delegate, else whether the two invoke the same delegates in the same order, each of the
    /// same function and target (__nc_delegate_equal), as .NET's MulticastDelegate.Equals compares their invocation lists.
    /// A delegate carries no type natively, so two delegates of different types are compared so too.
    /// </summary>
    IntPtr DelegateEquals(string slot)
    {
        const string name = "__nc_delegate_equals";
        if (_boxThunks.TryGetValue(name, out var known)) return known;
        var equal = DelegateEqual();
        var fn = LLVMAddFunction(llvmModule, name, _functions[slot].Type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var (self, other) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
            var entry = BlockOf(fn, "entry");
            var kind = BlockOf(fn, "kind");
            var compare = BlockOf(fn, "compare");
            var differ = BlockOf(fn, "differ");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, other, ""), differ, kind);
            LLVMPositionBuilderAtEnd(b, kind);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _ptr, other, ""), DelegateDescriptor(), ""), compare, differ);
            LLVMPositionBuilderAtEnd(b, compare);
            LLVMBuildRet(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, CallIn(b, equal, self, other), LLVMConstInt(_i32, 0, 0), ""));
            LLVMPositionBuilderAtEnd(b, differ);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[name] = fn;
    }

    /// <summary>
    /// __nc_delegate_hash, the delegates' GetHashCode (TO-DO "Native C#: Delegates Equal by Method and Target"), consistent with
    /// their Equals: a delegate's function's address times 33 plus its target's, each folded to 32 bits as an IntPtr's hash;
    /// a combined delegate's, the hashes of the delegates it invokes, each added to 33 times the hash so far, as .NET's
    /// MulticastDelegate.GetHashCode combines them. .NET's hash of a delegate depends on its type, not its method; only its
    /// consistency with Equals is specified.
    /// </summary>
    IntPtr DelegateHash(string slot)
    {
        const string name = "__nc_delegate_hash";
        if (_boxThunks.TryGetValue(name, out var known)) return known;
        var fn = LLVMAddFunction(llvmModule, name, _functions[slot].Type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var self = LLVMGetParam(fn, 0);
            var entry = BlockOf(fn, "entry");
            var single = BlockOf(fn, "single");
            var listed = BlockOf(fn, "listed");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "body");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var combined = LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _iptr, At(b, self, DelegateRetainedOffset), ""), PtrInt(DelegateCombined), "");
            LLVMBuildCondBr(b, combined, listed, single);
            LLVMPositionBuilderAtEnd(b, single);
            LLVMBuildRet(b, DelegateItemHash(b, self));
            LLVMPositionBuilderAtEnd(b, listed);
            var list = LLVMBuildLoad2(b, _ptr, At(b, self, DelegateTargetOffset), "");
            var count = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, list, LengthOffset), ""), _i64, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var k = LLVMBuildPhi(b, _i64, "");
            var hash = LLVMBuildPhi(b, _i32, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, k, count, ""), body, done);
            LLVMPositionBuilderAtEnd(b, body);
            var item = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, At(b, list, 16), [k], 1, ""), "");
            var nextHash = LLVMBuildAdd(b, LLVMBuildMul(b, hash, LLVMConstInt(_i32, 33, 0), ""), DelegateItemHash(b, item), "");
            var nextK = LLVMBuildAdd(b, k, LLVMConstInt(_i64, 1, 0), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(k, [LLVMConstInt(_i64, 0, 0), nextK], [listed, body], 2);
            LLVMAddIncoming(hash, [LLVMConstInt(_i32, 0, 0), nextHash], [listed, body], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, hash);
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[name] = fn;
    }

    /// <summary>One delegate's hash, not a combined one's: its function's address's hash times 33 plus its target's.</summary>
    IntPtr DelegateItemHash(IntPtr b, IntPtr d)
    {
        IntPtr Folded(IntPtr address)
        {
            var bits = LLVMBuildPtrToInt(b, address, _iptr, "");
            if (_isX86) return bits;
            return LLVMBuildXor(b, LLVMBuildTrunc(b, bits, _i32, ""), LLVMBuildTrunc(b, LLVMBuildLShr(b, bits, LLVMConstInt(_i64, 32, 0), ""), _i32, ""), "");
        }
        var function = Folded(LLVMBuildLoad2(b, _ptr, At(b, d, PayloadOffset), ""));
        return LLVMBuildAdd(b, LLVMBuildMul(b, function, LLVMConstInt(_i32, 33, 0), ""), Folded(LLVMBuildLoad2(b, _ptr, At(b, d, DelegateTargetOffset), "")), "");
    }
}
