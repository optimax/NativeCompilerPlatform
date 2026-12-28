// The runtime kernel's first-use initialization across threads (Kernel.cs): __nc_first_use_begin.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    (IntPtr Function, IntPtr Type) _firstUseBegin;

    /// <summary>
    /// __nc_first_use_begin(state): whether this thread is to run the initializer, having claimed its state; false when it
    /// is done, or this thread is running it already (a use inside its own initialization, as .NET's type initializers
    /// allow); while another thread runs it, this one waits, a millisecond at a time, since initializers are short and run once.
    /// </summary>
    (IntPtr Function, IntPtr Type) FirstUseBegin()
    {
        if (_firstUseBegin.Function != IntPtr.Zero) return _firstUseBegin;
        _firstUseBegin = RuntimeFunction("__nc_first_use_begin", _i1, [_ptr]);
        var fn = _firstUseBegin.Function;
        var state = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var other = BlockOf(fn, "other");
            var claim = BlockOf(fn, "claim");
            var wait = BlockOf(fn, "wait");
            var no = BlockOf(fn, "no");
            var yes = BlockOf(fn, "yes");
            LLVMPositionBuilderAtEnd(b, entry);
            var thread = OsCurrentThreadId(b);
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var current = LLVMBuildLoad2(b, _i64, state, "");
            LLVMSetOrdering(current, LlvmAtomicOrdering.Acquire);
            LLVMSetAlignment(current, 8);
            var settled = LLVMBuildOr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, current, LLVMConstInt(_i64, Initialized, 0), ""),
                LLVMBuildICmp(b, LlvmIntPredicate.EQ, current, thread, ""), "");
            LLVMBuildCondBr(b, settled, no, other);
            LLVMPositionBuilderAtEnd(b, other);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, current, LLVMConstInt(_i64, 0, 0), ""), claim, wait);
            LLVMPositionBuilderAtEnd(b, claim);
            var pair = LLVMBuildAtomicCmpXchg(b, state, LLVMConstInt(_i64, 0, 0), thread, LlvmAtomicOrdering.SequentiallyConsistent, LlvmAtomicOrdering.SequentiallyConsistent, 0);
            LLVMBuildCondBr(b, LLVMBuildExtractValue(b, pair, 1, ""), yes, loop);
            LLVMPositionBuilderAtEnd(b, wait);
            OsSleepMs(b, 1);
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
            LLVMPositionBuilderAtEnd(b, yes);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _firstUseBegin;
    }
}
