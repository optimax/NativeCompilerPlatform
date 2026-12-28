// The runtime kernel (Documents/architecture/target-portability-note.md, section 3.1): the functions that every image's code calls
// and no frontend writes, which the backend emits as LLVM IR into each image, most of them the __nc_* functions: allocation and
// Free of class objects, reference counting, strings, arrays, delegates, type tests and interface lookups, first-use
// initialization, regions, and the checks of frees under BackendOptions.Trace. The files of this folder are parts of Lowering,
// as the rest of the backend is, moved here unchanged from Backend.cs, so that the code generation calls the kernel as it did and
// what the backend emits is the same. What is Windows' is in Windows.cs: Import declares every function of Windows the kernel
// calls (but the standard error's GetStdHandle and WriteFile and the type name's WideCharToMultiByte, which Trace.cs's
// TraceOutput declares itself), and the emission
// that exists only for Windows (its exception filters, the fail fast's record, the fault filter, the TLS directory, the stack's
// limits, the module's path); what is x86-64's is in X64.cs. Here: the helpers the kernel's functions are built with.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    (IntPtr Function, IntPtr Type) RuntimeFunction(string name, IntPtr result, IntPtr[] parameters)
    {
        var type = LLVMFunctionType(result, parameters, (uint)parameters.Length, 0);
        var fn = LLVMAddFunction(llvmModule, name, type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        return (fn, type);
    }

    IntPtr BlockOf(IntPtr fn, string name) => LLVMAppendBasicBlockInContext(context, fn, name);

    static IntPtr CallIn(IntPtr b, (IntPtr Function, IntPtr Type) callee, params IntPtr[] arguments)
    {
        var call = LLVMBuildCall2(b, callee.Type, callee.Function, arguments, (uint)arguments.Length, "");
        if (LLVMIsAFunction(callee.Function) != IntPtr.Zero && LLVMGetFunctionCallConv(callee.Function) is var cc && cc != 0)
            LLVMSetInstructionCallConv(call, cc);
        return call;
    }

    IntPtr AtomicLoad(IntPtr b, IntPtr address)
    {
        var value = LLVMBuildLoad2(b, _i32, address, "");
        LLVMSetOrdering(value, LlvmAtomicOrdering.Monotonic);
        return value;
    }

    IntPtr IsNegative(IntPtr b, IntPtr value) => LLVMBuildICmp(b, LlvmIntPredicate.SLT, value, LLVMConstInt(_i32, 0, 0), "");

    void TrapIn(IntPtr b)
    {
        LLVMBuildCall2(b, LLVMFunctionType(_void, [], 0, 0), Intrinsic("llvm.trap", []), [], 0, "");
        LLVMBuildUnreachable(b);
    }
}
