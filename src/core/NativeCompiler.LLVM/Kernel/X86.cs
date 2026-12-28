// The runtime kernel's Win32 x86 part (Documents/architecture/win32-target-v1-draft.md, sections 4–5; Kernel.cs):
// baseline pentium4 processor features (no FMA3 dispatch) and software FMA fallback; Win32 SEH (_except_handler3) and
// x86 fault conversion live here too (Part 4).
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// __nc_processor_features() on Win32 x86: baseline pentium4 (SSE2) reports no FMA3 so CoreMath stays on baseline
    /// SSE2 code paths without requiring AVX/FMA3 or x64 CPUID/XGETBV sequences.
    /// </summary>
    (IntPtr Function, IntPtr Type) FeaturesX86()
    {
        if (_features.Function != IntPtr.Zero) return _features;
        _features = RuntimeFunction("__nc_processor_features", _i32, []);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(_features.Function, "entry"));
            LLVMBuildRet(b, LLVMConstInt(_i32, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _features;
    }

    /// <summary>
    /// __nc_fma.f64 / __nc_fma.f32 on Win32 x86: CoreMath only calls this when ProcessorFeatures reports FMA, which
    /// FeaturesX86 never sets; emit a plain mul+add fallback so the module never references a CRT fma symbol.
    /// </summary>
    (IntPtr Function, IntPtr Type) FusedX86(IntPtr real, bool isDouble)
    {
        var known = isDouble ? _fusedDouble : _fusedSingle;
        if (known.Function != IntPtr.Zero) return known;
        known = RuntimeFunction(isDouble ? "__nc_fma.f64" : "__nc_fma.f32", real, [real, real, real]);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(known.Function, "entry"));
            var product = LLVMBuildFMul(b, LLVMGetParam(known.Function, 0), LLVMGetParam(known.Function, 1), "");
            LLVMBuildRet(b, LLVMBuildFAdd(b, product, LLVMGetParam(known.Function, 2), ""));
        }
        finally { LLVMDisposeBuilder(b); }
        if (isDouble) _fusedDouble = known; else _fusedSingle = known;
        return known;
    }

    IntPtr _exceptHandler3;

    /// <summary>
    /// Zero-CRT Win32 x86 SEH personality routine (<c>_except_handler3</c>; win32-target-v1-draft.md, section 5):
    /// walks the LLVM-emitted 12-byte <c>{ EnclosingLevel, FilterFunc, HandlerFunc }</c> scope table at
    /// <c>EstablisherFrame+8</c> with <c>FrameEbp = EstablisherFrame+16</c>, calls filters as
    /// <c>FilterFunc(&amp;exnPtrs, FrameEbp)</c>, invokes inbox <c>ntdll!RtlUnwind@16</c> (preserving EBX/ESI/EDI/EBP),
    /// runs local <c>finally</c> funclets with <c>EBP = FrameEbp</c>, and transfers control to LLVM's catchpad.
    /// Emitted in a discardable COMDAT section so multi-partition builds fold duplicates cleanly.
    /// </summary>
    internal const string X86RuntimeAsm =
        ".globl __tls_array\n" +
        "__tls_array = 44\n" +
        ExceptHandler3Asm;

    const string ExceptHandler3Asm =
        ".section .text$__except_handler3,\"xr\",discard,__except_handler3\n" +
        ".globl __except_handler3\n" +
        ".p2align 4\n" +
        "__except_handler3:\n" +
        "  pushl %ebp\n" +
        "  movl %esp, %ebp\n" +
        "  pushl %ebx\n" +
        "  pushl %esi\n" +
        "  pushl %edi\n" +
        "  subl $12, %esp\n" +
        "  cld\n" +
        "  movl 8(%ebp), %eax\n" +
        "  movl 12(%ebp), %esi\n" +
        "  testl $0x66, 4(%eax)\n" +
        "  jnz .Lseh3_unwind\n" +
        "  movl 16(%ebp), %ecx\n" +
        "  movl %eax, -24(%ebp)\n" +
        "  movl %ecx, -20(%ebp)\n" +
        "  movl -4(%esi), %edx\n" +
        "  movl %edx, -16(%ebp)\n" +
        "  leal -24(%ebp), %edx\n" +
        "  movl %edx, -4(%esi)\n" +
        "  movl 12(%esi), %ebx\n" +
        ".Lseh3_search:\n" +
        "  cmpl $-1, %ebx\n" +
        "  je .Lseh3_not_found\n" +
        "  movl 8(%esi), %ecx\n" +
        "  leal (%ebx,%ebx,2), %edx\n" +
        "  movl 4(%ecx,%edx,4), %eax\n" +
        "  testl %eax, %eax\n" +
        "  jz .Lseh3_next\n" +
        "  leal 16(%esi), %edi\n" +
        "  leal -24(%ebp), %ecx\n" +
        "  pushl %ebp\n" +
        "  pushl %ebx\n" +
        "  pushl %esi\n" +
        "  pushl %edi\n" +
        "  pushl %edi\n" +
        "  pushl %ecx\n" +
        "  movl %edi, %ebp\n" +
        "  calll *%eax\n" +
        "  addl $8, %esp\n" +
        "  popl %edi\n" +
        "  popl %esi\n" +
        "  popl %ebx\n" +
        "  popl %ebp\n" +
        "  cld\n" +
        "  testl %eax, %eax\n" +
        "  js .Lseh3_continue\n" +
        "  jg .Lseh3_take\n" +
        ".Lseh3_next:\n" +
        "  movl 8(%esi), %ecx\n" +
        "  leal (%ebx,%ebx,2), %edx\n" +
        "  movl (%ecx,%edx,4), %ebx\n" +
        "  jmp .Lseh3_search\n" +
        ".Lseh3_take:\n" +
        "  pushl %ebp\n" +
        "  pushl %ebx\n" +
        "  pushl %esi\n" +
        "  pushl %edi\n" +
        "  pushl $0\n" +
        "  pushl 8(%ebp)\n" +
        "  pushl $.Lseh3_after_global\n" +
        "  pushl %esi\n" +
        "  calll _RtlUnwind@16\n" +
        ".Lseh3_after_global:\n" +
        "  popl %edi\n" +
        "  popl %esi\n" +
        "  popl %ebx\n" +
        "  popl %ebp\n" +
        "  movl %esi, %fs:0\n" +
        "  cld\n" +
        ".Lseh3_local:\n" +
        "  movl 12(%esi), %edi\n" +
        "  cmpl $-1, %edi\n" +
        "  je .Lseh3_enter\n" +
        "  cmpl %ebx, %edi\n" +
        "  je .Lseh3_enter\n" +
        "  movl 8(%esi), %ecx\n" +
        "  leal (%edi,%edi,2), %edx\n" +
        "  movl (%ecx,%edx,4), %eax\n" +
        "  movl %eax, 12(%esi)\n" +
        "  cmpl $0, 4(%ecx,%edx,4)\n" +
        "  jne .Lseh3_local\n" +
        "  movl 8(%ecx,%edx,4), %eax\n" +
        "  testl %eax, %eax\n" +
        "  jz .Lseh3_local\n" +
        "  pushl %ebp\n" +
        "  pushl %ebx\n" +
        "  pushl %esi\n" +
        "  pushl %edi\n" +
        "  leal 16(%esi), %ebp\n" +
        "  calll *%eax\n" +
        "  popl %edi\n" +
        "  popl %esi\n" +
        "  popl %ebx\n" +
        "  popl %ebp\n" +
        "  cld\n" +
        "  jmp .Lseh3_local\n" +
        ".Lseh3_enter:\n" +
        "  movl 8(%esi), %ecx\n" +
        "  leal (%ebx,%ebx,2), %edx\n" +
        "  movl (%ecx,%edx,4), %eax\n" +
        "  movl %eax, 12(%esi)\n" +
        "  movl 8(%ecx,%edx,4), %eax\n" +
        "  leal 16(%esi), %ebp\n" +
        "  jmp *%eax\n" +
        ".Lseh3_continue:\n" +
        "  movl -16(%ebp), %edx\n" +
        "  movl %edx, -4(%esi)\n" +
        "  xorl %eax, %eax\n" +
        "  jmp .Lseh3_ret\n" +
        ".Lseh3_not_found:\n" +
        "  movl -16(%ebp), %edx\n" +
        "  movl %edx, -4(%esi)\n" +
        "  movl $1, %eax\n" +
        "  jmp .Lseh3_ret\n" +
        ".Lseh3_unwind:\n" +
        "  pushl %esi\n" +
        "  pushl $.Lseh3_collided\n" +
        "  pushl %fs:0\n" +
        "  movl %esp, %fs:0\n" +
        ".Lseh3_unwind_loop:\n" +
        "  movl 12(%esi), %edi\n" +
        "  cmpl $-1, %edi\n" +
        "  je .Lseh3_unwind_done\n" +
        "  movl 8(%esi), %ecx\n" +
        "  leal (%edi,%edi,2), %edx\n" +
        "  movl (%ecx,%edx,4), %eax\n" +
        "  movl %eax, 12(%esi)\n" +
        "  cmpl $0, 4(%ecx,%edx,4)\n" +
        "  jne .Lseh3_unwind_loop\n" +
        "  movl 8(%ecx,%edx,4), %eax\n" +
        "  testl %eax, %eax\n" +
        "  jz .Lseh3_unwind_loop\n" +
        "  pushl %ebp\n" +
        "  pushl %ebx\n" +
        "  pushl %esi\n" +
        "  pushl %edi\n" +
        "  leal 16(%esi), %ebp\n" +
        "  calll *%eax\n" +
        "  popl %edi\n" +
        "  popl %esi\n" +
        "  popl %ebx\n" +
        "  popl %ebp\n" +
        "  cld\n" +
        "  jmp .Lseh3_unwind_loop\n" +
        ".Lseh3_unwind_done:\n" +
        "  popl %fs:0\n" +
        "  addl $8, %esp\n" +
        "  movl $1, %eax\n" +
        ".Lseh3_ret:\n" +
        "  addl $12, %esp\n" +
        "  popl %edi\n" +
        "  popl %esi\n" +
        "  popl %ebx\n" +
        "  popl %ebp\n" +
        "  retl\n" +
        ".p2align 4\n" +
        ".Lseh3_collided:\n" +
        "  movl 4(%esp), %eax\n" +
        "  testl $0x66, 4(%eax)\n" +
        "  jnz .Lseh3_collided_unwind\n" +
        "  movl $1, %eax\n" +
        "  retl\n" +
        ".Lseh3_collided_unwind:\n" +
        "  movl 8(%esp), %ecx\n" +
        "  leal 8(%ecx), %eax\n" +
        "  movl 16(%esp), %edx\n" +
        "  movl %eax, (%edx)\n" +
        "  movl $3, %eax\n" +
        "  retl\n";

    /// <summary>
    /// Win32 x86 fault conversion trampoline (<c>___nc_fault_entry</c>): FaultVectored redirects Eip here with
    /// Eax = FaultThrow, Ecx = code, Edx = data, Esi = access, Edi = failure, and Esp below the faulting frame.
    /// Calling FaultThrow raises 0xE04E4321 and unwinds directly through FS:[0] into the faulting function's catch/finally.
    /// </summary>
    internal const string FaultEntryX86 =
        ".section .text$___nc_fault_entry,\"xr\",discard,___nc_fault_entry\n" +
        ".globl ___nc_fault_entry\n" +
        ".p2align 4\n" +
        "___nc_fault_entry:\n" +
        "  pushl %ebp\n" +
        "  movl %esp, %ebp\n" +
        "  pushl %edi\n" +
        "  pushl %esi\n" +
        "  pushl %edx\n" +
        "  pushl %ecx\n" +
        "  calll *%eax\n" +
        "  .byte 0xCC\n" +
        "  .ascii \"FAULTAT\"\n" +
        "  ud2\n";

    IntPtr ExceptHandler3()
    {
        if (_exceptHandler3 != IntPtr.Zero) return _exceptHandler3;
        var existing = LLVMGetNamedFunction(llvmModule, "_except_handler3");
        if (existing != IntPtr.Zero) return _exceptHandler3 = existing;
        var fn = LLVMAddFunction(llvmModule, "_except_handler3", LLVMFunctionType(_i32, [_ptr, _ptr, _ptr, _ptr], 4, 0));
        return _exceptHandler3 = fn;
    }
}
