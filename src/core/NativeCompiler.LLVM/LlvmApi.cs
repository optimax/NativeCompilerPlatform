// The part of LLVM's C API (LLVM-C.dll, LLVM 23.1.4) that the backend uses. Signatures follow the headers in
// toolchains/LLVM-23.1.4/include/llvm-c; LLVM's handles are opaque pointers. Stage 0 calls LLVM by P/Invoke
// (Plan §9.2); Stages 1 and 2 call the same functions natively, imported from LLVM-C.dll.
using System.Reflection;
using System.Runtime.InteropServices;

namespace NativeCompiler.Llvm;

public enum LlvmLinkage { External = 0, AvailableExternally = 1, LinkOnceODR = 3, Appending = 7, Internal = 8, Private = 9 }
public enum LlvmIntPredicate { EQ = 32, NE, UGT, UGE, ULT, ULE, SGT, SGE, SLT, SLE }
public enum LlvmRealPredicate { False, OEQ, OGT, OGE, OLT, OLE, ONE, ORD, UNO, UEQ, UGT, UGE, ULT, ULE, UNE, True }
public enum LlvmAtomicOrdering { NotAtomic = 0, Unordered = 1, Monotonic = 2, Acquire = 4, Release = 5, AcquireRelease = 6, SequentiallyConsistent = 7 }
public enum LlvmAtomicRmwOp { Xchg, Add, Sub, And, Nand, Or, Xor }

internal static partial class LlvmApi
{
#if MACOS
    const string Lib = "LLVM";
#else
    const string Lib = "LLVM-C";
#endif

    static LlvmApi() => NativeLibrary.SetDllImportResolver(typeof(LlvmApi).Assembly, Resolve);

    /// <summary>Finds LLVM-C.dll (Windows) or libLLVM.dylib (macOS) in the pinned toolchain (<see cref="Toolchain"/>).</summary>
    static IntPtr Resolve(string name, Assembly assembly, DllImportSearchPath? path) =>
        name == Lib ? NativeLibrary.Load(Toolchain.LlvmSharedLibrary) : IntPtr.Zero;

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMGetVersion(out uint major, out uint minor, out uint patch);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeX86TargetInfo();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeX86Target();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeX86TargetMC();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeX86AsmPrinter();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeX86AsmParser();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeAArch64TargetInfo();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeAArch64Target();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeAArch64TargetMC();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeAArch64AsmPrinter();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMInitializeAArch64AsmParser();
    [LibraryImport(Lib)] public static partial void LLVMParseCommandLineOptions(int argc, IntPtr[] argv, IntPtr overview);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMContextCreate();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMContextDispose(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMModuleCreateWithNameInContext(string name, IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposeModule(IntPtr module);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetTarget(IntPtr module, string triple);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetModuleInlineAsm2(IntPtr module, string asm, nuint length);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetModuleDataLayout(IntPtr module, IntPtr layout);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMPrintModuleToString(IntPtr module);
    [LibraryImport(Lib)] public static partial IntPtr LLVMPrintTypeToString(IntPtr type);
    [LibraryImport(Lib)] public static partial int LLVMIsLiteralStruct(IntPtr type);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetStructName(IntPtr type);   // LLVM's own string, not to be disposed
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposeMessage(IntPtr message);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int LLVMVerifyModule(IntPtr module, int action, out IntPtr message);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMInt1TypeInContext(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMInt32TypeInContext(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMInt64TypeInContext(IntPtr context);
    [LibraryImport(Lib)] public static partial IntPtr LLVMIntTypeInContext(IntPtr context, uint bits);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMDoubleTypeInContext(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMVoidTypeInContext(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMFunctionType(IntPtr returnType, IntPtr[] parameters, uint count, int varArg);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMAddFunction(IntPtr module, string name, IntPtr functionType);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetParam(IntPtr function, uint index);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetLinkage(IntPtr global, LlvmLinkage linkage);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMAddGlobal(IntPtr module, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetInitializer(IntPtr global, IntPtr value);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial uint LLVMLookupIntrinsicID(string name, nuint length);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetIntrinsicDeclaration(IntPtr module, uint id, IntPtr[] types, nuint count);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMConstInt(IntPtr type, ulong value, int signExtend);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMConstReal(IntPtr type, double value);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMAppendBasicBlockInContext(IntPtr context, IntPtr function, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetBasicBlockTerminator(IntPtr block);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMCreateBuilderInContext(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposeBuilder(IntPtr builder);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMPositionBuilderAtEnd(IntPtr builder, IntPtr block);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetLastBasicBlock(IntPtr function);
    [LibraryImport(Lib)] public static partial void LLVMMoveBasicBlockAfter(IntPtr block, IntPtr movePosition);
    [LibraryImport(Lib)] public static partial IntPtr LLVMBasicBlockAsValue(IntPtr block);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetFirstUse(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetNextUse(IntPtr use);
    [LibraryImport(Lib)] public static partial void LLVMDeleteBasicBlock(IntPtr block);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetInsertBlock(IntPtr builder);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetBasicBlockParent(IntPtr block);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetEntryBasicBlock(IntPtr function);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetFirstInstruction(IntPtr block);
    [LibraryImport(Lib)] public static partial void LLVMPositionBuilderBefore(IntPtr builder, IntPtr instruction);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildRet(IntPtr builder, IntPtr value);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildRetVoid(IntPtr builder);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildBr(IntPtr builder, IntPtr destination);
    [LibraryImport(Lib)] public static partial IntPtr LLVMBuildSwitch(IntPtr builder, IntPtr value, IntPtr otherwise, uint cases);
    [LibraryImport(Lib)] public static partial void LLVMAddCase(IntPtr @switch, IntPtr value, IntPtr destination);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildCondBr(IntPtr builder, IntPtr condition, IntPtr then, IntPtr @else);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildUnreachable(IntPtr builder);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildAdd(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildSub(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildMul(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildSDiv(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildSRem(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildXor(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildShl(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildLShr(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildAShr(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFAdd(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFSub(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFMul(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFDiv(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFRem(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildAnd(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildOr(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildNeg(IntPtr builder, IntPtr value, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFNeg(IntPtr builder, IntPtr value, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildNot(IntPtr builder, IntPtr value, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildICmp(IntPtr builder, LlvmIntPredicate op, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFCmp(IntPtr builder, LlvmRealPredicate op, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildSExt(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildTrunc(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildBitCast(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildArrayAlloca(IntPtr builder, IntPtr type, IntPtr count, string name);
    [LibraryImport(Lib)] public static partial IntPtr LLVMBuildMemSet(IntPtr builder, IntPtr pointer, IntPtr value, IntPtr length, uint align);
    [LibraryImport(Lib)] public static partial void LLVMSetAlignment(IntPtr value, uint bytes);
    [LibraryImport(Lib)] public static partial IntPtr LLVMVectorType(IntPtr elementType, uint count);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetPoison(IntPtr type);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildInsertElement(IntPtr builder, IntPtr vector, IntPtr element, IntPtr index, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildExtractElement(IntPtr builder, IntPtr vector, IntPtr index, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildExactSDiv(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildZExt(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildUIToFP(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFPExt(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFPTrunc(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildUDiv(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildURem(IntPtr builder, IntPtr left, IntPtr right, string name);
    [LibraryImport(Lib)] public static partial IntPtr LLVMFloatTypeInContext(IntPtr context);
    [LibraryImport(Lib)] public static partial IntPtr LLVMBuildAtomicRMW(IntPtr builder, LlvmAtomicRmwOp op, IntPtr pointer, IntPtr value, LlvmAtomicOrdering ordering, int singleThread);
    [LibraryImport(Lib)] public static partial void LLVMSetOrdering(IntPtr access, LlvmAtomicOrdering ordering);
    [LibraryImport(Lib)] public static partial void LLVMSetVolatile(IntPtr access, int isVolatile);
    [LibraryImport(Lib)] public static partial IntPtr LLVMBuildAtomicCmpXchg(IntPtr builder, IntPtr pointer, IntPtr comparand, IntPtr value, LlvmAtomicOrdering successOrdering, LlvmAtomicOrdering failureOrdering, int singleThread);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFence(IntPtr builder, LlvmAtomicOrdering ordering, int singleThread, string name);
    [LibraryImport(Lib)] public static partial void LLVMSetThreadLocal(IntPtr global, int isThreadLocal);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetSection(IntPtr global, string section);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetSection(IntPtr global);
    [LibraryImport(Lib)] public static partial int LLVMIsGlobalConstant(IntPtr global);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMAddNamedMetadataOperand(IntPtr module, string name, IntPtr value);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMMDStringInContext2(IntPtr context, string text, nuint length);
    [LibraryImport(Lib)] public static partial IntPtr LLVMMDNodeInContext2(IntPtr context, IntPtr[] nodes, nuint count);
    [LibraryImport(Lib)] public static partial IntPtr LLVMMetadataAsValue(IntPtr context, IntPtr metadata);
    [LibraryImport(Lib)] public static partial IntPtr LLVMValueAsMetadata(IntPtr value);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial uint LLVMGetMDKindIDInContext(IntPtr context, string name, uint length);
    [LibraryImport(Lib)] public static partial void LLVMSetMetadata(IntPtr value, uint kind, IntPtr node);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetMetadata(IntPtr value, uint kind);
    [LibraryImport(Lib)] public static partial IntPtr LLVMBuildMemCpy(IntPtr builder, IntPtr destination, uint destinationAlign, IntPtr source, uint sourceAlign, IntPtr size);
    [LibraryImport(Lib)] public static partial IntPtr LLVMBuildMemMove(IntPtr builder, IntPtr destination, uint destinationAlign, IntPtr source, uint sourceAlign, IntPtr size);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildSIToFP(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildFPToSI(IntPtr builder, IntPtr value, IntPtr type, string name);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildAlloca(IntPtr builder, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildLoad2(IntPtr builder, IntPtr type, IntPtr pointer, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildStore(IntPtr builder, IntPtr value, IntPtr pointer);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildCall2(IntPtr builder, IntPtr functionType, IntPtr function, IntPtr[] arguments, uint count, string name);
    /// <summary>A call's tail call kind: LLVMTailCallKind's None 0, Tail 1, MustTail 2, NoTail 3.</summary>
    [LibraryImport(Lib)] public static partial void LLVMSetTailCallKind(IntPtr call, int kind);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildPhi(IntPtr builder, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMAddIncoming(IntPtr phi, IntPtr[] values, IntPtr[] blocks, uint count);

    // Objects: pointers, named structs, field addresses, globals.
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMInt8TypeInContext(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMInt16TypeInContext(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMPointerTypeInContext(IntPtr context, uint addressSpace);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMTokenTypeInContext(IntPtr context);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMStructCreateNamed(IntPtr context, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMStructSetBody(IntPtr structType, IntPtr[] elements, uint count, int packed);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildStructGEP2(IntPtr builder, IntPtr type, IntPtr pointer, uint index, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildGEP2(IntPtr builder, IntPtr type, IntPtr pointer, IntPtr[] indices, uint count, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMConstNull(IntPtr type);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMStructTypeInContext(IntPtr context, IntPtr[] elements, uint count, int packed);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMConstStructInContext(IntPtr context, IntPtr[] values, uint count, int packed);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMArrayType2(IntPtr elementType, ulong count);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMConstArray2(IntPtr elementType, IntPtr[] values, ulong count);
    [LibraryImport(Lib)] public static partial IntPtr LLVMConstStringInContext2(IntPtr context, byte[] text, nuint length, int dontNullTerminate);
    [LibraryImport(Lib)] public static partial IntPtr LLVMConstDataArray(IntPtr elementType, byte[] data, nuint sizeInBytes);
    [LibraryImport(Lib)] public static partial void LLVMSetUnnamedAddress(IntPtr global, int unnamedAddr);
    [LibraryImport(Lib)] public static partial IntPtr LLVMConstInBoundsGEP2(IntPtr type, IntPtr constant, IntPtr[] indices, uint count);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMSizeOf(IntPtr type);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetGlobalConstant(IntPtr global, int isConstant);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildPtrToInt(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildIntToPtr(IntPtr builder, IntPtr value, IntPtr type, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildIsNull(IntPtr builder, IntPtr value, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildIsNotNull(IntPtr builder, IntPtr value, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetNamedFunction(IntPtr module, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetNamedGlobal(IntPtr module, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildInsertValue(IntPtr builder, IntPtr aggregate, IntPtr element, uint index, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildExtractValue(IntPtr builder, IntPtr aggregate, uint index, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildSelect(IntPtr builder, IntPtr condition, IntPtr then, IntPtr @else, string name);

    // Windows exception handling: invokes, funclet pads, operand bundles, the personality.
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildInvoke2(IntPtr builder, IntPtr functionType, IntPtr function, IntPtr[] arguments, uint count, IntPtr then, IntPtr unwind, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildInvokeWithOperandBundles(IntPtr builder, IntPtr functionType, IntPtr function, IntPtr[] arguments, uint count, IntPtr then, IntPtr unwind, IntPtr[] bundles, uint bundleCount, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildCallWithOperandBundles(IntPtr builder, IntPtr functionType, IntPtr function, IntPtr[] arguments, uint count, IntPtr[] bundles, uint bundleCount, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMCreateOperandBundle(string tag, nuint tagLength, IntPtr[] arguments, uint count);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposeOperandBundle(IntPtr bundle);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildCatchSwitch(IntPtr builder, IntPtr parentPad, IntPtr unwind, uint handlerCount, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMAddHandler(IntPtr catchSwitch, IntPtr destination);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildCatchPad(IntPtr builder, IntPtr parentPad, IntPtr[] arguments, uint count, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildCatchRet(IntPtr builder, IntPtr catchPad, IntPtr block);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildCleanupPad(IntPtr builder, IntPtr parentPad, IntPtr[] arguments, uint count, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildCleanupRet(IntPtr builder, IntPtr cleanupPad, IntPtr unwind);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMBuildLandingPad(IntPtr builder, IntPtr ty, IntPtr persFn, uint numClauses, string name);
    [LibraryImport(Lib)] public static partial void LLVMAddClause(IntPtr landingPad, IntPtr clauseVal);
    [LibraryImport(Lib)] public static partial void LLVMSetCleanup(IntPtr landingPad, int val);
    [LibraryImport(Lib)] public static partial IntPtr LLVMBuildResume(IntPtr builder, IntPtr exn);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetPersonalityFn(IntPtr function, IntPtr personality);

    // A function's prefix data, written right before its first instruction (TO-DO "Native C#: An Interface Method's Delegate
    // Equal Across Images": a class's virtual implementation's thunk preceded by a mark and its VMT slot's offset).
    [LibraryImport(Lib)] public static partial void LLVMSetPrefixData(IntPtr function, IntPtr prefixData);

    // Functions' attributes and inline assembly (TO-DO "Native C#: The Core's Math at Speed": the FMA helpers compiled for
    // FMA3, the processor's features read by CPUID and XGETBV). An attribute's index ~0 is the function itself.
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMCreateStringAttribute(IntPtr context, string key, uint keyLength, string value, uint valueLength);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial uint LLVMGetEnumAttributeKindForName(string name, nuint length);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMCreateEnumAttribute(IntPtr context, uint kind, ulong value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMCreateTypeAttribute(IntPtr context, uint kind, IntPtr type);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMAddAttributeAtIndex(IntPtr function, uint index, IntPtr attribute);
    [LibraryImport(Lib)] public static partial void LLVMAddCallSiteAttribute(IntPtr call, uint index, IntPtr attribute);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetInlineAsm(IntPtr functionType, string asm, nuint asmLength, string constraints, nuint constraintsLength,
        int hasSideEffects, int isAlignStack, int dialect, int canThrow);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int LLVMGetTargetFromTriple(string triple, out IntPtr target, out IntPtr error);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMCreateTargetMachine(IntPtr target, string triple, string cpu, string features, int level, int reloc, int codeModel);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposeTargetMachine(IntPtr machine);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMCreateTargetDataLayout(IntPtr machine);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposeTargetData(IntPtr layout);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetModuleDataLayout(IntPtr module);
    [LibraryImport(Lib)] public static partial ulong LLVMABISizeOfType(IntPtr layout, IntPtr type);
    [LibraryImport(Lib)] public static partial uint LLVMABIAlignmentOfType(IntPtr layout, IntPtr type);
    [LibraryImport(Lib)] public static partial ulong LLVMOffsetOfElement(IntPtr layout, IntPtr structType, uint element);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int LLVMTargetMachineEmitToFile(IntPtr machine, IntPtr module, string file, int fileType, out IntPtr error);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetOrInsertComdat(IntPtr module, string name);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetComdat(IntPtr value, IntPtr comdat);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetComdat(IntPtr value);
    /// <summary>LLVMComdatSelectionKind (llvm-c/Comdat.h): Any 0, ExactMatch 1, Largest 2, NoDeduplicate 3, SameSize 4.</summary>
    [LibraryImport(Lib)] public static partial void LLVMSetComdatSelectionKind(IntPtr comdat, int kind);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetValueName2(IntPtr value, out nuint length);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetFirstFunction(IntPtr module);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetNextFunction(IntPtr function);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetFirstGlobal(IntPtr module);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetNextGlobal(IntPtr global);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial int LLVMIsDeclaration(IntPtr global);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial LlvmLinkage LLVMGetLinkage(IntPtr global);
    [LibraryImport(Lib)] public static partial int LLVMIsThreadLocal(IntPtr global);
    [LibraryImport(Lib)] public static partial void LLVMSetDLLStorageClass(IntPtr global, int storageClass);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMSetValueName2(IntPtr value, string name, nuint length);
    [LibraryImport(Lib)] public static partial int LLVMGetDLLStorageClass(IntPtr global);
    [LibraryImport(Lib)] public static partial void LLVMReplaceAllUsesWith(IntPtr oldValue, IntPtr newValue);
    [LibraryImport(Lib)] public static partial void LLVMDeleteFunction(IntPtr function);
    [LibraryImport(Lib)] public static partial void LLVMDeleteGlobal(IntPtr global);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGlobalGetValueType(IntPtr global);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetInitializer(IntPtr global);
    [LibraryImport(Lib)] public static partial IntPtr LLVMIsAGlobalVariable(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMIsAGlobalValue(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMIsAConstantStruct(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMIsAConstantArray(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMIsAConstantExpr(IntPtr value);
    [LibraryImport(Lib)] public static partial int LLVMGetConstOpcode(IntPtr value);
    [LibraryImport(Lib)] public static partial int LLVMGetNumOperands(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetOperand(IntPtr value, uint index);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetGEPSourceElementType(IntPtr gep);
    [LibraryImport(Lib)] public static partial long LLVMConstIntGetSExtValue(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMConstNamedStruct(IntPtr structType, IntPtr[] values, uint count);
    [LibraryImport(Lib)] public static partial int LLVMGetTypeKind(IntPtr type);
    [LibraryImport(Lib)] public static partial IntPtr LLVMTypeOf(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMStructGetTypeAtIndex(IntPtr structType, uint index);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetElementType(IntPtr type);
    [LibraryImport(Lib)] public static partial uint LLVMCountParams(IntPtr function);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetReturnType(IntPtr functionType);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposeMemoryBuffer(IntPtr buffer);

    // Parts' small functions (TO-DO "Backend: Small Functions Inlined Across llvm-split's Parts"): each part links in, available
    // externally, those of the others that it calls. The lazy reader takes the buffer only when it reads the module; the linker
    // takes the source module.
    [LibraryImport(Lib)] public static partial int LLVMGetBitcodeModuleInContext2(IntPtr context, IntPtr buffer, out IntPtr module);
    [LibraryImport(Lib)] public static partial int LLVMLinkModules2(IntPtr destination, IntPtr source);
    // The parts read from the module's bitcode in memory (Backend.ReadPart), every part over the same bytes, which a buffer of a
    // memory range does not own; the functions of the other parts declared again with their attributes (Backend.Redeclare), which
    // LLVM writes into the array given.
    [LibraryImport(Lib)] public static partial IntPtr LLVMWriteBitcodeToMemoryBuffer(IntPtr module);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetBufferStart(IntPtr buffer);
    [LibraryImport(Lib)] public static partial nuint LLVMGetBufferSize(IntPtr buffer);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMCreateMemoryBufferWithMemoryRange(IntPtr data, nuint length, string name, int requiresNullTerminator);
    [LibraryImport(Lib)] public static partial uint LLVMGetAttributeCountAtIndex(IntPtr function, uint index);
    [LibraryImport(Lib)] public static partial void LLVMGetAttributesAtIndex(IntPtr function, uint index, IntPtr[] attributes);
    [LibraryImport(Lib)] public static partial int LLVMHasPersonalityFn(IntPtr function);
    [LibraryImport(Lib)] public static partial uint LLVMGetFunctionCallConv(IntPtr function);
    [LibraryImport(Lib)] public static partial void LLVMSetFunctionCallConv(IntPtr function, uint callingConvention);
    [LibraryImport(Lib)] public static partial void LLVMSetInstructionCallConv(IntPtr instruction, uint callingConvention);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetFirstBasicBlock(IntPtr function);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetNextBasicBlock(IntPtr block);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetNextInstruction(IntPtr instruction);
    /// <summary>LLVMOpcode: Invoke 5.</summary>
    [LibraryImport(Lib)] public static partial int LLVMGetInstructionOpcode(IntPtr instruction);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetUser(IntPtr use);
    [LibraryImport(Lib)] public static partial void LLVMInstructionEraseFromParent(IntPtr instruction);
    // A terminator's successors and an invoke's normal destination, which the asynchronous regions' walk follows (MakeRegionsVolatile).
    [LibraryImport(Lib)] public static partial uint LLVMGetNumSuccessors(IntPtr terminator);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetSuccessor(IntPtr terminator, uint index);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetNormalDest(IntPtr invoke);
    // The regions in which nothing may fault after optimization, dropped (DropFaultlessRegions): an invoke's unwind destination, an
    // intrinsic's memory effects (its memory attribute, 0 for none), and a builder in the module's context.
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetUnwindDest(IntPtr invoke);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetEnumAttributeAtIndex(IntPtr function, uint index, uint kind);
    [LibraryImport(Lib)] public static partial ulong LLVMGetEnumAttributeValue(IntPtr attribute);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetModuleContext(IntPtr module);
    [LibraryImport(Lib)] public static partial IntPtr LLVMIsAConstantInt(IntPtr value);
    // What the module's own code reaches, the fault filter's and conversion's left out (ReachesInvoke).
    [LibraryImport(Lib)] public static partial IntPtr LLVMIsAConstant(IntPtr value);
    [LibraryImport(Lib)] public static partial IntPtr LLVMIsAFunction(IntPtr value);
    /// <summary>Module assembly added after what the module has (the fault's entry routine, FaultEntry, after StackProbe).</summary>
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMAppendModuleInlineAsm(IntPtr module, string asm, nuint length);
    /// <summary>LLVMVisibility: Default 0, Hidden 1, Protected 2.</summary>
    [LibraryImport(Lib)] public static partial int LLVMGetVisibility(IntPtr global);
    [LibraryImport(Lib)] public static partial void LLVMSetVisibility(IntPtr global, int visibility);

    // Debug information (Documents/architecture/native-debug-info-v1-draft.md, sections 2.8 and 5; Debug.cs): llvm-c/DebugInfo.h's
    // DIBuilder and Core.h's module flags and builders' locations, as LLVM 23.1.4's headers declare them. A name or a path goes as its
    // UTF-8 bytes and their count (Debug.cs' Utf8), not its count of chars, which differ outside ASCII; LLVMBool is an int; the enums
    // (LLVMDWARFSourceLanguage, LLVMDWARFEmissionKind, LLVMChecksumKind, LLVMDIFlags, LLVMModuleFlagBehavior) are ints too.
    [LibraryImport(Lib)] public static partial uint LLVMDebugMetadataVersion();
    [LibraryImport(Lib)] public static partial IntPtr LLVMCreateDIBuilder(IntPtr module);
    [LibraryImport(Lib)] public static partial void LLVMDisposeDIBuilder(IntPtr builder);
    [LibraryImport(Lib)] public static partial void LLVMDIBuilderFinalize(IntPtr builder);
    [LibraryImport(Lib)] public static partial void LLVMDIBuilderFinalizeSubprogram(IntPtr builder, IntPtr subprogram);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateCompileUnit(IntPtr builder, int language, IntPtr file, byte[] producer, nuint producerLength,
        int isOptimized, byte[] flags, nuint flagsLength, uint runtimeVersion, byte[] splitName, nuint splitNameLength, int kind, uint dwoId, int splitDebugInlining,
        int debugInfoForProfiling, byte[] sysRoot, nuint sysRootLength, byte[] sdk, nuint sdkLength);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateFile(IntPtr builder, byte[] name, nuint nameLength, byte[] directory, nuint directoryLength);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateFileWithChecksum(IntPtr builder, byte[] name, nuint nameLength, byte[] directory, nuint directoryLength,
        int checksumKind, byte[] checksum, nuint checksumLength, byte[]? source, nuint sourceLength);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateSubroutineType(IntPtr builder, IntPtr file, IntPtr[] parameterTypes, uint count, int flags);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateFunction(IntPtr builder, IntPtr scope, byte[] name, nuint nameLength, byte[] linkageName,
        nuint linkageNameLength, IntPtr file, uint line, IntPtr type, int isLocalToUnit, int isDefinition, uint scopeLine, int flags, int isOptimized);
    [LibraryImport(Lib)] public static partial void LLVMSetSubprogram(IntPtr function, IntPtr subprogram);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetSubprogram(IntPtr function);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateLexicalBlock(IntPtr builder, IntPtr scope, IntPtr file, uint line, uint column);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateDebugLocation(IntPtr context, uint line, uint column, IntPtr scope, IntPtr inlinedAt);
    [LibraryImport(Lib)] public static partial void LLVMSetCurrentDebugLocation2(IntPtr builder, IntPtr location);
    [LibraryImport(Lib)] public static partial IntPtr LLVMGetCurrentDebugLocation2(IntPtr builder);
    [LibraryImport(Lib)] public static partial IntPtr LLVMInstructionGetDebugLoc(IntPtr instruction);
    [LibraryImport(Lib)] public static partial void LLVMInstructionSetDebugLoc(IntPtr instruction, IntPtr location);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateAutoVariable(IntPtr builder, IntPtr scope, byte[] name, nuint nameLength, IntPtr file, uint line,
        IntPtr type, int alwaysPreserve, int flags, uint alignInBits);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateParameterVariable(IntPtr builder, IntPtr scope, byte[] name, nuint nameLength, uint argumentNumber,
        IntPtr file, uint line, IntPtr type, int alwaysPreserve, int flags);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateExpression(IntPtr builder, ulong[] operations, nuint length);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderInsertDeclareRecordAtEnd(IntPtr builder, IntPtr storage, IntPtr variable, IntPtr expression, IntPtr location,
        IntPtr block);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateBasicType(IntPtr builder, byte[] name, nuint nameLength, ulong sizeInBits, uint encoding, int flags);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreatePointerType(IntPtr builder, IntPtr pointee, ulong sizeInBits, uint alignInBits, uint addressSpace,
        byte[] name, nuint nameLength);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateReferenceType(IntPtr builder, uint tag, IntPtr type);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateStructType(IntPtr builder, IntPtr scope, byte[] name, nuint nameLength, IntPtr file, uint line,
        ulong sizeInBits, uint alignInBits, int flags, IntPtr derivedFrom, IntPtr[] elements, uint count, uint runtimeLanguage, IntPtr vtableHolder, byte[] uniqueId,
        nuint uniqueIdLength);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateMemberType(IntPtr builder, IntPtr scope, byte[] name, nuint nameLength, IntPtr file, uint line,
        ulong sizeInBits, uint alignInBits, ulong offsetInBits, int flags, IntPtr type);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateForwardDecl(IntPtr builder, uint tag, byte[] name, nuint nameLength, IntPtr scope, IntPtr file,
        uint line, uint runtimeLanguage, ulong sizeInBits, uint alignInBits, byte[] uniqueIdentifier, nuint uniqueIdentifierLength);
    [LibraryImport(Lib)] public static partial void LLVMAddModuleFlag(IntPtr module, int behavior, byte[] key, nuint keyLength, IntPtr value);
    // Debug information's part 5 (the draft's section 5.8): classes, their bases and the types not yet described, enums, the kernel's
    // arrays of elements, and globals, as 23.1.4's DebugInfo.h and Core.h declare them.
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateClassType(IntPtr builder, IntPtr scope, byte[] name, nuint nameLength, IntPtr file, uint line,
        ulong sizeInBits, uint alignInBits, ulong offsetInBits, int flags, IntPtr derivedFrom, IntPtr[] elements, uint count, IntPtr vtableHolder, IntPtr templateParameters,
        byte[] uniqueIdentifier, nuint uniqueIdentifierLength);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateInheritance(IntPtr builder, IntPtr type, IntPtr baseType, ulong baseOffset, uint vbPointerOffset, int flags);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateReplaceableCompositeType(IntPtr builder, uint tag, byte[] name, nuint nameLength, IntPtr scope, IntPtr file,
        uint line, uint runtimeLanguage, ulong sizeInBits, uint alignInBits, int flags, byte[] uniqueIdentifier, nuint uniqueIdentifierLength);
    [LibraryImport(Lib)] public static partial void LLVMMetadataReplaceAllUsesWith(IntPtr temporary, IntPtr replacement);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateEnumerationType(IntPtr builder, IntPtr scope, byte[] name, nuint nameLength, IntPtr file, uint line,
        ulong sizeInBits, uint alignInBits, IntPtr[] elements, uint count, IntPtr underlyingType);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateEnumerator(IntPtr builder, byte[] name, nuint nameLength, long value, int isUnsigned);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateArrayType(IntPtr builder, ulong size, uint alignInBits, IntPtr elementType, IntPtr[] subscripts, uint count);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderGetOrCreateSubrange(IntPtr builder, long lowerBound, long count);
    [LibraryImport(Lib)] public static partial IntPtr LLVMDIBuilderCreateGlobalVariableExpression(IntPtr builder, IntPtr scope, byte[] name, nuint nameLength, byte[] linkage,
        nuint linkageLength, IntPtr file, uint line, IntPtr type, int localToUnit, IntPtr expression, IntPtr declaration, uint alignInBits);
    [LibraryImport(Lib)] public static partial void LLVMGlobalAddDebugInfo(IntPtr global, IntPtr expression);

    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMCreatePassBuilderOptions();
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposePassBuilderOptions(IntPtr options);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMRunPasses(IntPtr module, string passes, IntPtr machine, IntPtr options);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial IntPtr LLVMGetErrorMessage(IntPtr error);
    [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] public static partial void LLVMDisposeErrorMessage(IntPtr message);

    /// <summary>Takes an LLVM-allocated message: its text, after which LLVM frees it.</summary>
    /// <summary>A value's name.</summary>
    public static string NameOf(IntPtr value) => Marshal.PtrToStringUTF8(LLVMGetValueName2(value, out var length), (int)length);

    /// <summary>A module's functions and global variables, defined or declared.</summary>
    public static IEnumerable<IntPtr> Globals(IntPtr module)
    {
        for (var f = LLVMGetFirstFunction(module); f != IntPtr.Zero; f = LLVMGetNextFunction(f)) yield return f;
        for (var g = LLVMGetFirstGlobal(module); g != IntPtr.Zero; g = LLVMGetNextGlobal(g)) yield return g;
    }

    public static string TakeMessage(IntPtr message)
    {
        if (message == IntPtr.Zero) return "";
        try { return Marshal.PtrToStringUTF8(message) ?? ""; }
        finally { LLVMDisposeMessage(message); }
    }

    /// <summary>A named struct type's name, which LLVM keeps.</summary>
    public static string StructName(IntPtr type) => Marshal.PtrToStringUTF8(LLVMGetStructName(type)) ?? "";

    /// <summary>Takes an LLVMErrorRef: null if it is success, else its message.</summary>
    public static string? TakeError(IntPtr error)
    {
        if (error == IntPtr.Zero) return null;
        var message = LLVMGetErrorMessage(error);
        try { return Marshal.PtrToStringUTF8(message) ?? ""; }
        finally { LLVMDisposeErrorMessage(message); }
    }
}
