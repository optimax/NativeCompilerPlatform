// The runtime kernel's ARM64 (AArch64) part (Documents/architecture/macos-target-v1-draft.md, section 5.2; Kernel\X64.cs):
// baseline AArch64 hardware always supports IEEE 754 fused multiply-add (fmadd), so __nc_fma.f64/.f32 emit llvm.fma directly
// without x86 target-features attributes, and __nc_processor_features reports ProcessorFeature.Fma without CPUID/XGETBV.
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    (IntPtr Function, IntPtr Type) FusedArm64(IntPtr real, bool isDouble)
    {
        var known = isDouble ? _fusedDouble : _fusedSingle;
        if (known.Function != IntPtr.Zero) return known;
        known = RuntimeFunction(isDouble ? "__nc_fma.f64" : "__nc_fma.f32", real, [real, real, real]);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(known.Function, "entry"));
            IntPtr[] operands = [LLVMGetParam(known.Function, 0), LLVMGetParam(known.Function, 1), LLVMGetParam(known.Function, 2)];
            LLVMBuildRet(b, LLVMBuildCall2(b, known.Type, Intrinsic("llvm.fma", [real]), operands, 3, ""));
        }
        finally { LLVMDisposeBuilder(b); }
        if (isDouble) _fusedDouble = known; else _fusedSingle = known;
        return known;
    }

    (IntPtr Function, IntPtr Type) FeaturesArm64()
    {
        if (_features.Function != IntPtr.Zero) return _features;
        _features = RuntimeFunction("__nc_processor_features", _i32, []);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(_features.Function, "entry"));
            LLVMBuildRet(b, LLVMConstInt(_i32, (ulong)ProcessorFeature.Fma, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _features;
    }

    /// <summary>Ends the process immediately: abort() on Mach-O/ELF, kernel32 RaiseFailFastException on Windows.</summary>
    void EmitFailFastTermination(IntPtr? builder = null)
    {
        if (_isPosix)
        {
            var abort = PosixImport("abort");
            if (builder is { } b) LLVMBuildCall2(b, abort.Type, abort.Function, [], 0, "");
            else EmitCall(abort.Type, abort.Function, [], mayThrow: false);
            return;
        }
        var (raiseFailFast, raiseFailFastType) = Import("RaiseFailFastException");
        if (builder is { } wb) LLVMBuildCall2(wb, raiseFailFastType, raiseFailFast, FailFastArguments(), 3, "");
        else EmitCall(raiseFailFastType, raiseFailFast, FailFastArguments(), mayThrow: false);
    }

    /// <summary>
    /// Windows ARM64 __nc_fault_entry (Documents/architecture/win-arm64-target-v1-draft.md, section 3.3): FaultVectored places
    /// the unwound ARM64_NT_CONTEXT at [sp] with Pc = resume and Sp = frame, loads (code, data, access, failure, __nc_fault_throw,
    /// resume) into (x0, x1, x2, x3, x9, x10), and resumes here. .seh_context (unwind code 0xEA) tells RtlVirtualUnwind to
    /// restore the entire saved ARM64_NT_CONTEXT from [sp] (preserving Lr even for leaf functions).
    /// </summary>
    public const string FaultEntryAssemblyArm64 = """
        .text
        .globl __nc_fault_entry
        .def __nc_fault_entry
        .scl 2
        .type 32
        .endef
        .p2align 2
        __nc_fault_entry:
        .seh_proc __nc_fault_entry
            nop
        .seh_context
        .seh_endprologue
            cmp x10, x0
            b.ne 1f
            blr x9
            brk #0
            .ascii "FAULTAT\0"
        1:
            blr x9
            brk #0
            .ascii "FAULTIN\0"
        .seh_endproc

        """;
}
