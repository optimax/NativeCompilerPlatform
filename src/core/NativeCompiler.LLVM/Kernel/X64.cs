// The runtime kernel's x86-64 part (Documents/architecture/target-portability-note.md, section 3.1; Kernel.cs): the fused
// multiply-add compiled for FMA3 (__nc_fma.f64, __nc_fma.f32) and the processor's features read by CPUID and XGETBV
// (__nc_processor_features), which the versions of functions for FMA (DeclareProcessorVersions) rest on.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    (IntPtr Function, IntPtr Type) _fusedDouble, _fusedSingle, _features;

    /// <summary>
    /// __nc_fma.f64 and __nc_fma.f32, which FusedMultiplyAdd calls (TO-DO "Native C#: The Core's Math at Speed"): llvm.fma in a
    /// function of its own compiled for FMA3 ("target-features" +fma), which x64 makes one vfmadd instruction. The rest of
    /// the module is baseline x86-64, which has none (llvm.fma there would be a call of the C runtime's fma), so LLVM inlines
    /// it nowhere: a function's features must include its callee's. A module calls it only where ProcessorFeatures has FMA.
    /// </summary>
    (IntPtr Function, IntPtr Type) Fused(IntPtr real, bool isDouble)
    {
        if (_isX86) return FusedX86(real, isDouble);
        if (_isArm64) return FusedArm64(real, isDouble);
        var known = isDouble ? _fusedDouble : _fusedSingle;
        if (known.Function != IntPtr.Zero) return known;
        known = RuntimeFunction(isDouble ? "__nc_fma.f64" : "__nc_fma.f32", real, [real, real, real]);
        FunctionAttribute(known.Function, "target-features", "+fma");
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

    /// <summary>
    /// __nc_processor_features(), what SystemValue(ProcessorFeatures) gives (ProcessorFeature's bits): the image's global
    /// __nc_processor_features, read once by __nc_processor_features.read and kept with bit 31 set, so that 0 is unread. The
    /// function is small, for LLVM to inline: a load and a test. Two threads that read them first at once both write the
    /// same value.
    /// </summary>
    (IntPtr Function, IntPtr Type) Features()
    {
        if (_isX86) return FeaturesX86();
        if (_isArm64) return FeaturesArm64();
        if (_features.Function != IntPtr.Zero) return _features;
        var global = LLVMAddGlobal(llvmModule, _i32, "__nc_processor_features");
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetInitializer(global, LLVMConstInt(_i32, 0, 0));
        var read = FeaturesRead(global);
        _features = RuntimeFunction("__nc_processor_features", _i32, []);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(_features.Function, "entry");
            var known = BlockOf(_features.Function, "known");
            var unread = BlockOf(_features.Function, "unread");
            LLVMPositionBuilderAtEnd(b, entry);
            var value = LLVMBuildLoad2(b, _i32, global, "");
            LLVMSetOrdering(value, LlvmAtomicOrdering.Unordered);
            LLVMSetAlignment(value, 4);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, value, LLVMConstInt(_i32, 0, 0), ""), unread, known);
            LLVMPositionBuilderAtEnd(b, known);
            LLVMBuildRet(b, LLVMBuildAnd(b, value, LLVMConstInt(_i32, 0x7FFFFFFF, 0), ""));
            LLVMPositionBuilderAtEnd(b, unread);
            LLVMBuildRet(b, LLVMBuildAnd(b, CallIn(b, read), LLVMConstInt(_i32, 0x7FFFFFFF, 0), ""));
        }
        finally { LLVMDisposeBuilder(b); }
        return _features;
    }

    /// <summary>
    /// __nc_processor_features.read(): the processor's features by CPUID and XGETBV, kept in the global with bit 31 set. FMA
    /// needs CPUID leaf 1's FMA, AVX and OSXSAVE bits (ECX 12, 28 and 27) and the operating system saving the SSE and AVX
    /// registers (XCR0's bits 1 and 2), which XGETBV may read only where OSXSAVE is set. As .NET 10's JIT, it leaves FMA out
    /// where one of the environment variables DOTNET_EnableAVX2, DOTNET_EnableAVX and DOTNET_EnableHWIntrinsic is 0, which
    /// runs the code for baseline x86-64 on any processor (a test of it, such as tools\CoreMathCheck's) and leaves
    /// MultiplyAddEstimate unfused, as .NET's then is. .NET 10 ignores DOTNET_EnableFMA, which .NET 9 read, and so does the
    /// core: with it, .NET's estimate stays fused, and the core's must too. Not inlined: it runs once.
    /// </summary>
    (IntPtr Function, IntPtr Type) FeaturesRead(IntPtr global)
    {
        var read = RuntimeFunction("__nc_processor_features.read", _i32, []);
        LLVMAddAttributeAtIndex(read.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(read.Function, "entry");
            var extended = BlockOf(read.Function, "xcr0");
            var setting = BlockOf(read.Function, "setting");
            var done = BlockOf(read.Function, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var buffer = LLVMBuildAlloca(b, LLVMArrayType2(_i16, 2), "setting");
            var cpuidType = LLVMFunctionType(LLVMStructTypeInContext(context, [_i32, _i32, _i32, _i32], 4, 0), [_i32, _i32], 2, 0);
            const string cpuidConstraints = "={ax},={bx},={cx},={dx},{ax},{cx},~{dirflag},~{fpsr},~{flags}";
            var cpuid = LLVMGetInlineAsm(cpuidType, "cpuid", 5, cpuidConstraints, (nuint)cpuidConstraints.Length, 1, 0, 0, 0);
            var leaf1 = LLVMBuildCall2(b, cpuidType, cpuid, [LLVMConstInt(_i32, 1, 0), LLVMConstInt(_i32, 0, 0)], 2, "");
            const ulong FmaAvxOsxsave = (1UL << 12) | (1UL << 27) | (1UL << 28);
            var bits = LLVMBuildAnd(b, LLVMBuildExtractValue(b, leaf1, 2, ""), LLVMConstInt(_i32, FmaAvxOsxsave, 0), "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, bits, LLVMConstInt(_i32, FmaAvxOsxsave, 0), ""), extended, done);
            LLVMPositionBuilderAtEnd(b, extended);
            var xgetbvType = LLVMFunctionType(LLVMStructTypeInContext(context, [_i32, _i32], 2, 0), [_i32], 1, 0);
            const string xgetbvConstraints = "={ax},={dx},{cx},~{dirflag},~{fpsr},~{flags}";
            var xgetbv = LLVMGetInlineAsm(xgetbvType, "xgetbv", 6, xgetbvConstraints, (nuint)xgetbvConstraints.Length, 1, 0, 0, 0);
            var xcr0 = LLVMBuildExtractValue(b, LLVMBuildCall2(b, xgetbvType, xgetbv, [LLVMConstInt(_i32, 0, 0)], 1, ""), 0, "");
            var saved = LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildAnd(b, xcr0, LLVMConstInt(_i32, 6, 0), ""), LLVMConstInt(_i32, 6, 0), "");
            LLVMBuildCondBr(b, saved, setting, done);
            // Each switch's value, if it is one character: 0 leaves FMA out. The buffer starts as no character, so that what a
            // longer value leaves in it is never read as one.
            LLVMPositionBuilderAtEnd(b, setting);
            var off = LLVMConstInt(_i1, 0, 0);
            if (_isPosix)
            {
                var getenvType = LLVMFunctionType(_ptr, [_ptr], 1, 0);
                var getenv = LLVMGetNamedFunction(llvmModule, "getenv");
                if (getenv == IntPtr.Zero) getenv = LLVMAddFunction(llvmModule, "getenv", getenvType);
                foreach (var (name, symbol) in new[] { ("DOTNET_EnableAVX2", "__nc_enable_avx2"), ("DOTNET_EnableAVX", "__nc_enable_avx"), ("DOTNET_EnableHWIntrinsic", "__nc_enable_hwintrinsic") })
                {
                    var bytes = (name + "\0").Select(c => LLVMConstInt(_i8, c, 0)).ToArray();
                    var text = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)bytes.Length), symbol);
                    LLVMSetInitializer(text, LLVMConstArray2(_i8, bytes, (ulong)bytes.Length));
                    LLVMSetGlobalConstant(text, 1);
                    LLVMSetLinkage(text, LlvmLinkage.Internal);
                    var valuePtr = LLVMBuildCall2(b, getenvType, getenv, [text], 1, "");
                    var checkChar = BlockOf(read.Function, "env.check");
                    var nextEnv = BlockOf(read.Function, "env.next");
                    var fromBlock = LLVMGetInsertBlock(b);
                    LLVMBuildCondBr(b, LLVMBuildIsNotNull(b, valuePtr, ""), checkChar, nextEnv);
                    LLVMPositionBuilderAtEnd(b, checkChar);
                    var c0 = LLVMBuildLoad2(b, _i8, valuePtr, "");
                    var c1 = LLVMBuildLoad2(b, _i8, LLVMBuildGEP2(b, _i8, valuePtr, [LLVMConstInt(_i64, 1, 0)], 1, ""), "");
                    var isZero = LLVMBuildAnd(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, c0, LLVMConstInt(_i8, '0', 0), ""),
                        LLVMBuildICmp(b, LlvmIntPredicate.EQ, c1, LLVMConstInt(_i8, 0, 0), ""), "");
                    LLVMBuildBr(b, nextEnv);
                    LLVMPositionBuilderAtEnd(b, nextEnv);
                    var phi = LLVMBuildPhi(b, _i1, "");
                    LLVMAddIncoming(phi, [LLVMConstInt(_i1, 0, 0), isZero], [fromBlock, checkChar], 2);
                    off = LLVMBuildOr(b, off, phi, "");
                }
            }
            else
            {
                LLVMBuildStore(b, LLVMConstInt(_i16, 0, 0), buffer);
                foreach (var (name, symbol) in new[] { ("DOTNET_EnableAVX2", "__nc_enable_avx2"), ("DOTNET_EnableAVX", "__nc_enable_avx"), ("DOTNET_EnableHWIntrinsic", "__nc_enable_hwintrinsic") })
                {
                    var units = (name + "\0").Select(c => LLVMConstInt(_i16, c, 0)).ToArray();
                    var text = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i16, (ulong)units.Length), symbol);
                    LLVMSetInitializer(text, LLVMConstArray2(_i16, units, (ulong)units.Length));
                    LLVMSetGlobalConstant(text, 1);
                    LLVMSetLinkage(text, LlvmLinkage.Internal);
                    var length = CallIn(b, Import("GetEnvironmentVariableW"), text, buffer, LLVMConstInt(_i32, 2, 0));
                    var zero = LLVMBuildAnd(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, length, LLVMConstInt(_i32, 1, 0), ""),
                        LLVMBuildICmp(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _i16, buffer, ""), LLVMConstInt(_i16, '0', 0), ""), "");
                    off = LLVMBuildOr(b, off, zero, "");
                }
            }
            var settingEnd = LLVMGetInsertBlock(b);
            var fma = LLVMBuildZExt(b, LLVMBuildXor(b, off, LLVMConstInt(_i1, 1, 0), ""), _i32, "");
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            var features = LLVMBuildPhi(b, _i32, "");
            LLVMAddIncoming(features, [LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 0, 0), fma], [entry, extended, settingEnd], 3);
            var kept = LLVMBuildOr(b, features, LLVMConstInt(_i32, 0x80000000, 0), "");
            var store = LLVMBuildStore(b, kept, global);
            LLVMSetOrdering(store, LlvmAtomicOrdering.Unordered);
            LLVMSetAlignment(store, 4);
            LLVMBuildRet(b, kept);
        }
        finally { LLVMDisposeBuilder(b); }
        return read;
    }

    /// <summary>
    /// __nc_fault_entry, in the module's assembly as __chkstk is (Backend.Run, EmitObjects), where the image converts faults (Windows.cs'
    /// FaultVectored, which resumes the faulting thread here; Documents/architecture/access-violation-v1-draft.md, section 6.2): it
    /// reserves five words and stores in them a machine frame, R10 (the address the unwinding goes on from), the thread's CS, its
    /// flags, R11 (that frame's stack pointer) and its SS, which .seh_pushframe (UWOP_PUSH_MACHFRAME without an error code) then
    /// describes, so that every walk of the stack (Windows' dispatch and unwinding, RtlCaptureStackBackTrace, a debugger) goes from it
    /// to the faulting frame as from Windows' own exception dispatcher; CS and SS are the thread's own, since RtlRestoreContext may load
    /// them. Then it reserves its call frame and calls __nc_fault_throw, whose address the handler put in RAX, with the fault in RCX, RDX,
    /// R8 and R9; it never returns. Its return address is followed by int3 and a mark that the core's stack traces know (NativeCore's
    /// StackTraces.FromFault), which leave out the frames up to it, so that a fault's trace begins at the routine that faulted: "FAULTAT"
    /// where the frame below is at the faulting instruction (the machine frame's address, R10 as it came, is the fault's code address,
    /// RCX), which is no return address, "FAULTIN"
    /// where it is the return address of the call that faulted (the draft's 5.2, item 3 (b) and (c)). The assembly names nothing of the
    /// IR's, so a module split into parts carries it in its first.
    /// </summary>
    public const string FaultEntryAssembly = """
        .text
        .globl __nc_fault_entry
        .def __nc_fault_entry
        .scl 2
        .type 32
        .endef
        .p2align 4
        __nc_fault_entry:
        .seh_proc __nc_fault_entry
            subq $40, %rsp
            movq %r10, (%rsp)
            movq %r11, 24(%rsp)
            xorl %r10d, %r10d
            movw %cs, %r10w
            movq %r10, 8(%rsp)
            pushfq
            popq %r10
            movq %r10, 16(%rsp)
            xorl %r10d, %r10d
            movw %ss, %r10w
            movq %r10, 32(%rsp)
        .seh_pushframe
            subq $40, %rsp
        .seh_stackalloc 40
        .seh_endprologue
            cmpq 40(%rsp), %rcx
            jne 1f
            callq *%rax
            int3
            .ascii "FAULTAT"
        1:
            callq *%rax
            int3
            .ascii "FAULTIN"
        .seh_endproc

        """;

    /// <summary>Whether a module keeps the image's conversion of faults after DropUnneededFaultFilter, and so needs FaultEntryAssembly.</summary>
    public static bool ConvertsFaults(IntPtr llvmModule) => LLVMGetNamedFunction(llvmModule, FaultVectoredName) != IntPtr.Zero;
}
