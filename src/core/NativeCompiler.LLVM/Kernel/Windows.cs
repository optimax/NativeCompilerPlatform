// The runtime kernel's Windows x64 part (Documents/architecture/target-portability-note.md, section 3.1; Kernel.cs): the functions
// of kernel32 and ntdll the backend calls and their signatures (Import, CallImport), and the emission that exists only for
// Windows: the TLS directory (_tls_used), the stack's limits (__nc_stack_available), the SEH filter that takes Native C#'s
// exceptions (__nc_native_filter), the fail fast's record and arguments for RaiseFailFastException, the process's
// unhandled-exception filter for hardware faults (__nc_fault_filter) and its report of a fault (__nc_fault_report), and the
// executable's path (GetModuleFileNameW).
// Another target's kernel would put its own beside it (the note's sections 3.1 and 6).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// The image's TLS directory (TO-DO "Async and Await"), which the C runtime's tlssup supplies where there is one: the
    /// bounds of the thread-locals' template (`.tls` before LLVM's `.tls$` data, `.tls$ZZZ` after it), the index the loader
    /// fills and LLVM's thread-local accesses read (`_tls_index`), and no callbacks. The linker points the image's
    /// directory at `_tls_used`, which a linker directive keeps, since nothing refers to it.
    /// </summary>
    void EmitTlsDirectory()
    {
        IntPtr Data(string name, IntPtr type, IntPtr value, string? section)
        {
            var global = LLVMAddGlobal(llvmModule, type, name);
            LLVMSetInitializer(global, value);
            if (section is not null) LLVMSetSection(global, section);
            return global;
        }
        var start = Data("_tls_start", _i8, LLVMConstInt(_i8, 0, 0), ".tls");
        var end = Data("_tls_end", _i8, LLVMConstInt(_i8, 0, 0), ".tls$ZZZ");
        var index = _tlsIndex = Data("_tls_index", _i32, LLVMConstInt(_i32, 0, 0), null);
        // Where the module uses regions and has thread-locals of its own to track, the callback that keeps the threads' registry for a region's free (TlsCallback).
        var needsCallback = UsesRegions && (_image == BackendImage.Executable || ThreadSlots().Count > 0);
        var callbacks = needsCallback ? Data("__nc_tls_callbacks", LLVMArrayType2(_ptr, 2), LLVMConstArray2(_ptr, [TlsCallback(), LLVMConstNull(_ptr)], 2), null)
            : Data("__nc_tls_callbacks", _ptr, LLVMConstNull(_ptr), null);
        LLVMSetLinkage(callbacks, LlvmLinkage.Internal);
        var directoryType = LLVMStructTypeInContext(context, [_ptr, _ptr, _ptr, _ptr, _i32, _i32], 6, 0);
        var directory = Data("_tls_used", directoryType,
            LLVMConstStructInContext(context, [start, end, index, callbacks, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 0, 0)], 6, 0), ".rdata$T");
        LLVMSetGlobalConstant(directory, 1);
        var include = _isX86 ? "/include:__tls_used" : "/include:_tls_used";
        var option = LLVMMDNodeInContext2(context, [LLVMMDStringInContext2(context, include, (nuint)include.Length)], 1);
        LLVMAddNamedMetadataOperand(llvmModule, "llvm.linker.options", LLVMMetadataAsValue(context, option));
    }

    /// <summary>A function of Windows the program calls, declared once; the linker resolves it through an import library.</summary>
    (IntPtr Function, IntPtr Type) Import(string name)
    {
        if (_imports.TryGetValue(name, out var known)) return known;
        var type = name switch
        {
            "GetProcessHeap" => LLVMFunctionType(_ptr, [], 0, 0),
            "HeapAlloc" => LLVMFunctionType(_ptr, [_ptr, _i32, _iptr], 3, 0),
            "HeapFree" => LLVMFunctionType(_i32, [_ptr, _i32, _ptr], 3, 0),
            // An unshared array resized in place (ArrayResize; TO-DO "Platform: An Unshared Array Resized in Place").
            "HeapReAlloc" => LLVMFunctionType(_ptr, [_ptr, _i32, _ptr, _iptr], 4, 0),
            "RaiseException" => LLVMFunctionType(_void, [_i32, _i32, _i32, _ptr], 4, 0),
            // A fail fast's end (FailFastArguments), and a hardware fault's (FaultFilter, InstallFaultFilter).
            "RaiseFailFastException" => LLVMFunctionType(_void, [_ptr, _ptr, _i32], 3, 0),
            "SetUnhandledExceptionFilter" => LLVMFunctionType(_ptr, [_ptr], 1, 0),
            "GetTickCount64" => LLVMFunctionType(_i64, [], 0, 0),
            "GetActiveProcessorCount" => LLVMFunctionType(_i32, [_i16], 1, 0),
            "GetCurrentThreadStackLimits" => LLVMFunctionType(_void, [_ptr, _ptr], 2, 0),
            "GetModuleFileNameW" => LLVMFunctionType(_i32, [_ptr, _ptr, _i32], 3, 0),
            "GetEnvironmentVariableW" => LLVMFunctionType(_i32, [_ptr, _ptr, _i32], 3, 0),
            "ExitProcess" => LLVMFunctionType(_void, [_i32], 1, 0),
            "GetCurrentThreadId" => LLVMFunctionType(_i32, [], 0, 0),
            "Sleep" => LLVMFunctionType(_void, [_i32], 1, 0),
            "__C_specific_handler" => LLVMFunctionType(_i32, [], 0, 1),
            // The regions' runtime (Regions.cs).
            "VirtualAlloc" => LLVMFunctionType(_ptr, [_ptr, _iptr, _i32, _i32], 4, 0),
            "VirtualFree" => LLVMFunctionType(_i32, [_ptr, _iptr, _i32], 3, 0),
            "HeapLock" or "HeapUnlock" => LLVMFunctionType(_i32, [_ptr], 1, 0),
            "HeapWalk" => LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0),
            "GetModuleHandleW" => LLVMFunctionType(_ptr, [_ptr], 1, 0),
            "AcquireSRWLockShared" or "ReleaseSRWLockShared" or "AcquireSRWLockExclusive" or "ReleaseSRWLockExclusive" => LLVMFunctionType(_void, [_ptr], 1, 0),
            "K32GetProcessMemoryInfo" => LLVMFunctionType(_i32, [_ptr, _ptr, _i32], 3, 0),
            "GetCurrentProcess" => LLVMFunctionType(_ptr, [], 0, 0),
            "CloseHandle" => LLVMFunctionType(_i32, [_ptr], 1, 0),
            "GetFileAttributesW" => LLVMFunctionType(_i32, [_ptr], 1, 0),
            "WideCharToMultiByte" => LLVMFunctionType(_i32, [_i32, _i32, _ptr, _i32, _ptr, _i32, _ptr, _ptr], 8, 0),
            "GetStdHandle" => LLVMFunctionType(_ptr, [_i32], 1, 0),
            "WriteFile" => LLVMFunctionType(_i32, [_ptr, _ptr, _i32, _ptr, _ptr], 5, 0),
            // A fault's report (FaultReport, FaultPlace, FaultSymLoad): the stack's return addresses, the image an address is in,
            // and System32's dbghelp.dll for function names and source lines where a PDB is beside the image.
            "RtlCaptureStackBackTrace" => LLVMFunctionType(_i16, [_i32, _i32, _ptr, _ptr], 4, 0),
            "RtlPcToFileHeader" => LLVMFunctionType(_ptr, [_ptr, _ptr], 2, 0),
            "GetSystemDirectoryW" => LLVMFunctionType(_i32, [_ptr, _i32], 2, 0),
            "LoadLibraryExW" => LLVMFunctionType(_ptr, [_ptr, _ptr, _i32], 3, 0),
            "GetProcAddress" => LLVMFunctionType(_ptr, [_ptr, _ptr], 2, 0),
            "DuplicateHandle" => LLVMFunctionType(_i32, [_ptr, _ptr, _ptr, _ptr, _i32, _i32, _i32], 7, 0),
            // A fault converted into the module's failure (FaultVectored, InstallFaultConversion): the image's vectored handler, and the
            // virtual unwind of a system routine's frame.
            "AddVectoredExceptionHandler" => LLVMFunctionType(_ptr, [_i32, _ptr], 2, 0),
            "RemoveVectoredExceptionHandler" => LLVMFunctionType(_i32, [_ptr], 1, 0),
            "RtlLookupFunctionEntry" => LLVMFunctionType(_ptr, [_i64, _ptr, _ptr], 3, 0),
            "RtlVirtualUnwind" => LLVMFunctionType(_ptr, [_i32, _i64, _i64, _ptr, _ptr, _ptr, _ptr, _ptr], 8, 0),
            _ => throw new ArgumentException("unknown import " + name),
        };
        // The program's own import of the function (a [LibraryImport]'s; TO-DO "Self-Hosting: Native Library Imports") is the
        // same symbol: its declaration is used, the calls giving their function type.
        var declared = LLVMGetNamedFunction(llvmModule, name);
        var fn = declared != IntPtr.Zero ? declared : LLVMAddFunction(llvmModule, name, type);
        if (_isX86 && name != "__C_specific_handler") LLVMSetFunctionCallConv(fn, X86StdCall);
        var import = (fn, type);
        _imports[name] = import;
        return import;
    }

    (IntPtr Function, IntPtr Type) _stackAvailable;

    /// <summary>
    /// __nc_stack_available(): the bytes between its own frame and the low end of the thread's stack, as
    /// GetCurrentThreadStackLimits gives it; made when a program first asks (RuntimeHelpers.EnsureSufficientExecutionStack).
    /// </summary>
    (IntPtr Function, IntPtr Type) StackAvailable()
    {
        if (_stackAvailable.Function != IntPtr.Zero) return _stackAvailable;
        _stackAvailable = RuntimeFunction("__nc_stack_available", _i64, []);
        if (_isPosix) LLVMAddAttributeAtIndex(_stackAvailable.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(_stackAvailable.Function, "entry"));
            if (_isMachO)
            {
                var probe = LLVMBuildAlloca(b, _i64, "probe");
                var self = CallIn(b, PosixImport("pthread_self"));
                var high = LLVMBuildPtrToInt(b, CallIn(b, PosixImport("pthread_get_stackaddr_np"), self), _i64, "high");
                var size = CallIn(b, PosixImport("pthread_get_stacksize_np"), self);
                var low = LLVMBuildSub(b, high, size, "low");
                var cur = LLVMBuildPtrToInt(b, probe, _i64, "cur");
                var avail = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.UGT, cur, low, ""), LLVMBuildSub(b, cur, low, ""), LLVMConstInt(_i64, 0, 0), "");
                LLVMBuildRet(b, avail);
            }
            else if (_isLinux)
            {
                // Linux glibc: pthread_getattr_np + pthread_attr_getstack returns lowest stack address in stackAddr.
                // sizeof(pthread_attr_t) is 56 bytes on x86_64 and 64 bytes on aarch64 -> 8 x i64 (64 bytes) fits both.
                var probe = LLVMBuildAlloca(b, _i64, "probe");
                var attr = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 8), "attr");
                var stackAddr = LLVMBuildAlloca(b, _ptr, "stack.addr");
                var stackSize = LLVMBuildAlloca(b, _i64, "stack.size");
                LLVMBuildStore(b, LLVMConstNull(_ptr), stackAddr);
                LLVMBuildStore(b, Bytes(0), stackSize);
                var self = CallIn(b, PosixImport("pthread_self"));
                CallIn(b, PosixImport("pthread_getattr_np"), self, attr);
                CallIn(b, PosixImport("pthread_attr_getstack"), attr, stackAddr, stackSize);
                CallIn(b, PosixImport("pthread_attr_destroy"), attr);
                var low = LLVMBuildPtrToInt(b, LLVMBuildLoad2(b, _ptr, stackAddr, "low.ptr"), _i64, "low");
                var cur = LLVMBuildPtrToInt(b, probe, _i64, "cur");
                var avail = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.UGT, cur, low, ""), LLVMBuildSub(b, cur, low, ""), LLVMConstInt(_i64, 0, 0), "");
                LLVMBuildRet(b, avail);
            }
            else
            {
                var low = LLVMBuildAlloca(b, _iptr, "low");
                var high = LLVMBuildAlloca(b, _iptr, "high");
                CallIn(b, Import("GetCurrentThreadStackLimits"), low, high);
                var avail = LLVMBuildSub(b, LLVMBuildPtrToInt(b, low, _iptr, ""), LLVMBuildLoad2(b, _iptr, low, ""), "");
                LLVMBuildRet(b, _isX86 ? LLVMBuildZExt(b, avail, _i64, "") : avail);
            }
        }
        finally { LLVMDisposeBuilder(b); }
        return _stackAvailable;
    }

    IntPtr CallImport(string name, params IntPtr[] arguments)
    {
        var (fn, type) = Import(name);
        return EmitCall(type, fn, arguments, mayThrow: name == "RaiseException");
    }

    /// <summary>__nc_native_filter: an SEH filter that takes every Native C# exception and declines any other code.</summary>
    IntPtr NativeExceptionFilter()
    {
        if (_nativeFilter != IntPtr.Zero) return _nativeFilter;
        _nativeFilter = LLVMAddFunction(llvmModule, "__nc_native_filter", LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0));
        LLVMSetLinkage(_nativeFilter, LlvmLinkage.Internal);
        var builder = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(builder, LLVMAppendBasicBlockInContext(context, _nativeFilter, "entry"));
            var record = LLVMBuildLoad2(builder, _ptr, LLVMGetParam(_nativeFilter, 0), "");   // EXCEPTION_POINTERS.ExceptionRecord
            var code = LLVMBuildLoad2(builder, _i32, record, "");                              // ExceptionRecord.ExceptionCode
            var ours = LLVMBuildICmp(builder, LlvmIntPredicate.EQ, code, LLVMConstInt(_i32, Backend.ExceptionCode, 0), "");
            LLVMBuildRet(builder, LLVMBuildZExt(builder, ours, _i32, ""));
        }
        finally { LLVMDisposeBuilder(builder); }
        return _nativeFilter;
    }

    /// <summary>
    /// The arguments of a fail fast's end (FailFast, an exception escaping a destructor, a library's DLL of another ABI):
    /// kernel32's RaiseFailFastException of the module's record of .NET's COR_E_FAILFAST (FailFastRecord), no context, no
    /// flags, as the core's Environment.FailFast ends the process. It goes to no handler: no filter, catch or finally runs,
    /// nothing unwinds, and the process ends with that code. RaiseException of the same code did not end it so (TO-DO "Native
    /// C#: Debug.Fail and Debug.Assert Run finally Blocks Natively"): no Native C# filter takes a code not its own, but the
    /// system's filter around the thread's start (RtlUserThreadStart's, through UnhandledExceptionFilter) takes what nothing
    /// else takes, and its unwinding ran every finally on the way. The call never returns and never unwinds: a call, not an
    /// invoke, so a cleanup that only it reached is left out.
    /// </summary>
    IntPtr[] FailFastArguments() => [FailFastRecord(), LLVMConstNull(_ptr), LLVMConstInt(_i32, 0, 0)];

    IntPtr _failFastRecord;

    /// <summary>
    /// The EXCEPTION_RECORD a fail fast raises (FailFastArguments), as the core's Environment.FailFast makes its own: the code
    /// .NET's COR_E_FAILFAST, the flags EXCEPTION_NONCONTINUABLE, the rest of its 152 bytes 0. One for the image, its own (not
    /// a name images export: ExportImage), and writable, since the system may write it.
    /// </summary>
    IntPtr FailFastRecord()
    {
        if (_failFastRecord != IntPtr.Zero) return _failFastRecord;
        var rest = LLVMArrayType2(_i8, 144);
        var type = LLVMStructTypeInContext(context, [_i32, _i32, rest], 3, 0);
        _failFastRecord = LLVMAddGlobal(llvmModule, type, "failfast.record");
        LLVMSetLinkage(_failFastRecord, LlvmLinkage.Internal);
        LLVMSetInitializer(_failFastRecord, LLVMConstStructInContext(context, [LLVMConstInt(_i32, Backend.FailFastCode, 0), LLVMConstInt(_i32, 1, 0), LLVMConstNull(rest)], 3, 0));
        LLVMSetAlignment(_failFastRecord, 8);
        return _failFastRecord;
    }

    /// <summary>
    /// A program's end at a hardware fault (TO-DO "Native C#: A Hardware Fault in a Callee Runs the finally Blocks Around the Call";
    /// the Language Reference's 6.4, item 3): the program's entry (EntrySymbol) first makes FaultFilter the process's
    /// unhandled-exception filter, by kernel32's SetUnhandledExceptionFilter, before the images start and before any initializer
    /// runs. Windows asks that filter, on any thread, once the first pass has found no handler of the program or of a system
    /// library that takes the exception, and before the second pass unwinds: without it, the system's filter around the thread's
    /// start (RtlUserThreadStart's, through UnhandledExceptionFilter) takes what nothing else takes, and unwinding to it ran every
    /// finally (cleanup funclet) reached through an invoke on the way, so an access violation in a function called inside a try
    /// ran the finally blocks around the call. Only where something of the program could run as it unwinds: a function of the
    /// module has a handler or a cleanup (the SEH personality, __C_specific_handler), and still invokes after optimization
    /// (DropUnneededFaultFilter), or the core's DLL, with its own, is beside a client; so a program that needs nothing still
    /// imports only ExitProcess. Not in a DLL (BackendOptions.Dll, the core's, a library's), which has no program's entry: the
    /// filter is the process's, its host's to set.
    /// </summary>
    bool _usesWindowsPersonality;

    /// <summary>The Windows SEH personality function: __C_specific_handler on x64/arm64, _except_handler3 on Win32 x86.</summary>
    IntPtr WindowsPersonality()
    {
        _usesWindowsPersonality = true;
        return _isX86 ? ExceptHandler3() : Import("__C_specific_handler").Function;
    }

    void InstallFaultFilter(BackendOptions options)
    {
        if (_image != BackendImage.Client && !_usesWindowsPersonality) return;
        var entry = LLVMGetNamedFunction(llvmModule, options.EntrySymbol);
        var filter = FaultFilter();
        var builder = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderBefore(builder, LLVMGetFirstInstruction(LLVMGetEntryBasicBlock(entry)));
            CallIn(builder, Import("SetUnhandledExceptionFilter"), filter);
        }
        finally { LLVMDisposeBuilder(builder); }
    }

    /// <summary>
    /// __nc_fault_filter, the program's unhandled-exception filter (InstallFaultFilter): a Native C# exception that nothing takes
    /// goes on to the system's filter as before (EXCEPTION_CONTINUE_SEARCH), ending the process with 0xE04E4321 where no
    /// unhandled-exception handler of the module took it; any other code, a hardware fault's (an access violation, an illegal
    /// instruction, a stack overflow) or a system library's, ends the process where it stands, as a fail fast does: kernel32's
    /// RaiseFailFastException of the exception's own record and context, which goes to no handler, so no finally runs, here or
    /// on any other thread, and the process ends with the exception's code, as a .NET process ends on a corrupting fault. A
    /// fault that a system library's own handler takes (a __try around its own code or a callback) never reaches it. Before the
    /// fail fast, by default it writes a report of the fault to the standard error (FaultReport); setting the environment
    /// variable NATIVE_COMPILER_FAULT_REPORT (Backend.FaultReportVariable) to "0", read there and then, suppresses it, and the
    /// process ends the same either way. GetEnvironmentVariableW gives 1 with value[0] == '0' only when set to "0" (0 when unset
    /// or empty, or > 1 when longer than one character). The variable's name and those two units are on the filter's own frame,
    /// which stays small: the report's buffers are on the report's (not inlined).
    /// </summary>
    IntPtr FaultFilter()
    {
        var fn = LLVMAddFunction(llvmModule, FaultFilterName, LLVMFunctionType(_i32, [_ptr], 1, 0));
        if (_isX86) LLVMSetFunctionCallConv(fn, X86StdCall);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var report = FaultReport();
        var builder = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = LLVMAppendBasicBlockInContext(context, fn, "entry");
            var search = LLVMAppendBasicBlockInContext(context, fn, "search");
            var fault = LLVMAppendBasicBlockInContext(context, fn, "fault");
            var checkZero = LLVMAppendBasicBlockInContext(context, fn, "check.zero");
            var reporting = LLVMAppendBasicBlockInContext(context, fn, "report");
            var end = LLVMAppendBasicBlockInContext(context, fn, "end");
            LLVMPositionBuilderAtEnd(builder, entry);
            var name = LLVMBuildAlloca(builder, LLVMArrayType2(_i16, (ulong)Backend.FaultReportVariable.Length + 1), "name");
            var value = LLVMBuildAlloca(builder, LLVMArrayType2(_i16, 2), "value");
            var pointers = LLVMGetParam(fn, 0);
            var record = LLVMBuildLoad2(builder, _ptr, pointers, "");                          // EXCEPTION_POINTERS.ExceptionRecord
            var code = LLVMBuildLoad2(builder, _i32, record, "");                              // ExceptionRecord.ExceptionCode
            var ours = LLVMBuildICmp(builder, LlvmIntPredicate.EQ, code, LLVMConstInt(_i32, Backend.ExceptionCode, 0), "");
            LLVMBuildCondBr(builder, ours, search, fault);
            LLVMPositionBuilderAtEnd(builder, search);
            LLVMBuildRet(builder, LLVMConstInt(_i32, 0, 0));                                   // EXCEPTION_CONTINUE_SEARCH
            LLVMPositionBuilderAtEnd(builder, fault);
            // A fault from here on ends the process as before, not converted (FaultMark), where this image converts faults.
            if (FaultsConvert && _usesWindowsPersonality) LLVMBuildStore(builder, LLVMConstInt(_i8, 1, 0), FaultMark());
            StoreBytes(builder, name, System.Text.Encoding.Unicode.GetBytes(Backend.FaultReportVariable + "\0"));
            var length = CallIn(builder, Import("GetEnvironmentVariableW"), name, value, LLVMConstInt(_i32, 2, 0));
            LLVMBuildCondBr(builder, Compare(builder, LlvmIntPredicate.EQ, length, LLVMConstInt(_i32, 1, 0)), checkZero, reporting);
            LLVMPositionBuilderAtEnd(builder, checkZero);
            var first = LLVMBuildLoad2(builder, _i16, value, "");
            LLVMBuildCondBr(builder, Compare(builder, LlvmIntPredicate.EQ, first, LLVMConstInt(_i16, '0', 0)), end, reporting);
            LLVMPositionBuilderAtEnd(builder, reporting);
            CallIn(builder, report, pointers);
            LLVMBuildBr(builder, end);
            LLVMPositionBuilderAtEnd(builder, end);
            var contextAt = LLVMBuildGEP2(builder, _i8, pointers, [LLVMConstInt(_i64, (ulong)_ptrSize, 0)], 1, "");
            var contextRecord = LLVMBuildLoad2(builder, _ptr, contextAt, "");                  // EXCEPTION_POINTERS.ContextRecord
            CallIn(builder, Import("RaiseFailFastException"), record, contextRecord, LLVMConstInt(_i32, 0, 0));
            LLVMBuildUnreachable(builder);
        }
        finally { LLVMDisposeBuilder(builder); }
        return fn;
    }

    const string FaultFilterName = "__nc_fault_filter";

    /// <summary>What the names of the filter and of the report's functions begin with, by which DropUnneededFaultFilter finds them.</summary>
    const string FaultPrefix = "__nc_fault_";
    const string FaultReportName = "__nc_fault_report", FaultPlaceName = "__nc_fault_place", FaultHexName = "__nc_fault_hex",
        FaultDecName = "__nc_fault_dec", FaultWriteName = "__nc_fault_write", FaultFlushName = "__nc_fault_flush",
        FaultUtf8Name = "__nc_fault_utf8", FaultHasPdbName = "__nc_fault_has_pdb", FaultSymLoadName = "__nc_fault_sym_load",
        FaultSymLookupName = "__nc_fault_sym_lookup", FaultSymAppendName = "__nc_fault_sym_append",
        FaultSymPlaceName = "__nc_fault_sym_place", FaultLockName = "__nc_fault_lock";

    /// <summary>
    /// The frames RtlCaptureStackBackTrace walks (fewer than 63 on older Windows, as the core's StackTraces.Most), the most of them a
    /// report writes, from the faulting one on, the units of an image's path read (MAX_PATH and its zero, as the core's),
    /// the most of its file name written in an offset place, the buffered output's size (under a page so FaultReport needs no
    /// __chkstk), the longest symbol name dbghelp reads (MAX_SYM_NAME), and the minimum stack left before dbghelp is tried.
    /// </summary>
    const int FaultFramesCaptured = 60, FaultFramesPrinted = 32, FaultPathUnits = 261, FaultNameMost = 64,
        FaultBufferBytes = 2048, FaultSymNameMost = 2000, FaultStackMinimum = 65536;
    const uint FaultStackOverflowCode = 0xC00000FD, FaultHeapCorruptionCode = 0xC0000374, FaultSymOptions = 0x02089294,
        FaultSymFlagExport = 0x200, FaultLoadSystem32 = 0x800, FaultInvalidAttributes = 0xFFFFFFFF;

    /// <summary>The most bytes an offset place writes: a file name, "+0x" and an offset, or "0x" and an address alone.</summary>
    const int FaultPlaceMost = FaultNameMost + 3 + 16;

    const string FaultHeading = "Fault report: exception 0x", FaultFrame = "   at ";
    const string FaultLost = "   (the stack's walk did not reach the faulting frame; the whole walk follows)\r\n";
    static readonly string[] FaultAccesses = [", a read of 0x", ", a write to 0x", ", an execution at 0x", ", an access to 0x"];

    IntPtr _faultLock;

    /// <summary>__nc_fault_lock: SRWLOCK serializing fault reports and dbghelp calls across simultaneously faulting threads.</summary>
    IntPtr FaultLock()
    {
        if (_faultLock != IntPtr.Zero) return _faultLock;
        _faultLock = LLVMAddGlobal(llvmModule, _ptr, FaultLockName);
        LLVMSetLinkage(_faultLock, LlvmLinkage.Internal);
        LLVMSetInitializer(_faultLock, LLVMConstNull(_ptr));
        return _faultLock;
    }

    /// <summary>Writes ASCII text to a fault writer through a 32-byte stack scratch buffer, using StoreBytes (no globals, no memcpy).</summary>
    void WriteFaultText(IntPtr b, (IntPtr Function, IntPtr Type) write, IntPtr writer, IntPtr scratch, string text)
    {
        var bytes = System.Text.Encoding.ASCII.GetBytes(text);
        for (int offset = 0; offset < bytes.Length; offset += 32)
        {
            int chunk = Math.Min(32, bytes.Length - offset);
            StoreBytes(b, scratch, bytes[offset..(offset + chunk)]);
            CallIn(b, write, writer, scratch, LLVMConstInt(_i32, (ulong)chunk, 0));
        }
    }

    /// <summary>Stores a byte/word using volatile accesses so LLVM never synthesizes ntdll's memcpy, memset or wcslen in fault helpers.</summary>
    static void StoreVolatile(IntPtr b, IntPtr value, IntPtr ptr) => LLVMSetVolatile(LLVMBuildStore(b, value, ptr), 1);
    static IntPtr LoadVolatile(IntPtr b, IntPtr type, IntPtr ptr) { var load = LLVMBuildLoad2(b, type, ptr, ""); LLVMSetVolatile(load, 1); return load; }

    /// <summary>
    /// __nc_fault_report(pointers): a fault's report (TO-DO "Platform: A Native Program's Fault Report Before Its Fail Fast",
    /// "Platform: A Native Program's Fault Report by Default"), which the filter writes before its fail fast by default (unless
    /// NATIVE_COMPILER_FAULT_REPORT=0) to the standard error:
    /// <code>
    /// Fault report: exception 0xC0000005 at Program.Faulting(int*) in D:\app\program.cs:line 6, a write to 0x0000000000010040
    ///    at Program.Faulting(int*) in D:\app\program.cs:line 6
    ///    at Program.Caller(int*) in D:\app\program.cs:line 8
    ///    at KERNEL32.DLL+0x2E8D7
    /// </code>
    /// Each place is named by its function, file and line from the PDB beside its image (or in the executable's folder) through
    /// System32's dbghelp.dll, with inlined calls expanded as frames of their own (innermost first), as NativeCore's StackTraces
    /// writes an exception's stack trace; falling back cleanly to `image+0xOFFSET` (or `0xADDRESS` outside every image) without a
    /// PDB, for system DLLs, or on stack overflow / heap corruption / low stack (where dbghelp.dll is never loaded so the report
    /// stays strictly on its small stack frame without allocating). Not inlined (FaultFilter).
    /// </summary>
    /// <summary>Offsets inside FaultReport's local writer ({ HANDLE, ptr, i32, i32 }) and sym ({ i32, i32, ptr[8] }) structs.</summary>
    int WriterBufOff => _ptrSize;
    int WriterAtOff => 2 * _ptrSize;
    int WriterCapOff => 2 * _ptrSize + 4;
    int SymOff(int slot) => 8 + slot * _ptrSize;

    /// <summary>Loads an address-sized word at <paramref name="offset"/> from <paramref name="p"/> as i64 (zero-extended on Win32).</summary>
    IntPtr LoadAddr64(IntPtr b, IntPtr p, int offset) =>
        _isX86 ? LLVMBuildZExt(b, Word(b, p, offset, _i32), _i64, "") : Word(b, p, offset, _i64);

    /// <summary>Calls an indirect Win32 stdcall function pointer (e.g. dbghelp.dll) with x86_stdcallcc on Win32.</summary>
    IntPtr CallStd(IntPtr b, IntPtr fnType, IntPtr fnPtr, IntPtr[] args)
    {
        var call = LLVMBuildCall2(b, fnType, fnPtr, args, (uint)args.Length, "");
        if (_isX86) LLVMSetInstructionCallConv(call, X86StdCall);
        return call;
    }

    (IntPtr Function, IntPtr Type) FaultReport()
    {
        var hex = FaultHex();
        var dec = FaultDec();
        var flush = FaultFlush();
        var write = FaultWrite(flush);
        var utf8 = FaultUtf8(write);
        var hasPdb = FaultHasPdb();
        var symLoad = FaultSymLoad();
        var symLookup = FaultSymLookup();
        var symAppend = FaultSymAppend(write, utf8, dec);
        var symPlace = FaultSymPlace(write, hasPdb, symLoad, symLookup, symAppend);
        var place = FaultPlace(hex, write, symPlace);
        var report = RuntimeFunction(FaultReportName, _void, [_ptr]);
        var fn = report.Function;
        LLVMAddAttributeAtIndex(fn, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var writerType = LLVMStructTypeInContext(context, [_ptr, _ptr, _i32, _i32], 4, 0);
        // Symbolizer state: state (0=init, 1=loaded, 2=disabled), pad, process, loadModule, fromAddress, lineFromAddr,
        // inlinedCount, inlinedQuery, fromInlined, lineInlined.
        var symType = LLVMStructTypeInContext(context, [_i32, _i32, _ptr, _ptr, _ptr, _ptr, _ptr, _ptr, _ptr, _ptr], 10, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var buffer = LLVMBuildAlloca(b, LLVMArrayType2(_i8, FaultBufferBytes), "buffer");
            var frames = LLVMBuildAlloca(b, LLVMArrayType2(_iptr, FaultFramesCaptured), "frames");
            var writer = LLVMBuildAlloca(b, writerType, "writer");
            var sym = LLVMBuildAlloca(b, symType, "sym");
            var scratch = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 32), "scratch");
            var low = LLVMBuildAlloca(b, _iptr, "low");
            var high = LLVMBuildAlloca(b, _iptr, "high");
            var index = LLVMBuildAlloca(b, _i64, "index");
            var first = LLVMBuildAlloca(b, _i64, "first");
            var foundFault = LLVMBuildAlloca(b, _i1, "found");
            var last = LLVMBuildAlloca(b, _i64, "last");

            CallIn(b, Import("AcquireSRWLockExclusive"), FaultLock());

            var error = CallIn(b, Import("GetStdHandle"), LLVMConstInt(_i32, unchecked((ulong)-12), 1));     // STD_ERROR_HANDLE
            LLVMBuildStore(b, error, At(b, writer, 0));
            LLVMBuildStore(b, buffer, At(b, writer, WriterBufOff));
            LLVMBuildStore(b, LLVMConstInt(_i32, 0, 0), At(b, writer, WriterAtOff));
            LLVMBuildStore(b, LLVMConstInt(_i32, FaultBufferBytes, 0), At(b, writer, WriterCapOff));

            void Text(string words) => WriteFaultText(b, write, writer, scratch, words);
            void Hex(IntPtr value, int digits)
            {
                var n = CallIn(b, hex, scratch, value, LLVMConstInt(_i32, (ulong)digits, 0));
                CallIn(b, write, writer, scratch, n);
            }
            void Place(IntPtr address, IntPtr isReturn, IntPtr expandInlined) =>
                CallIn(b, place, writer, sym, address, isReturn, expandInlined);
            IntPtr Frame(IntPtr slot)
            {
                var raw = LLVMBuildLoad2(b, _iptr, LLVMBuildGEP2(b, _iptr, frames, [slot], 1, ""), "");
                return _isX86 ? LLVMBuildZExt(b, raw, _i64, "") : raw;
            }

            var pointers = LLVMGetParam(fn, 0);
            var record = LLVMBuildLoad2(b, _ptr, pointers, "");                                // EXCEPTION_POINTERS.ExceptionRecord
            var contextRecord = LLVMBuildLoad2(b, _ptr, At(b, pointers, _ptrSize), "");        // EXCEPTION_POINTERS.ContextRecord
            var code = LLVMBuildLoad2(b, _i32, record, "");                                    // EXCEPTION_RECORD.ExceptionCode

            // Skip dbghelp.dll on stack overflow, heap corruption, or low remaining stack so the report stays strictly stack-only.
            CallIn(b, Import("GetCurrentThreadStackLimits"), low, high);
            var lowVal = _isX86 ? LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, low, ""), _i64, "") : LLVMBuildLoad2(b, _i64, low, "");
            var stackAvail = LLVMBuildSub(b, LLVMBuildPtrToInt(b, low, _i64, ""), lowVal, "");
            var skipSym = LLVMBuildOr(b,
                LLVMBuildOr(b,
                    Compare(b, LlvmIntPredicate.EQ, code, LLVMConstInt(_i32, FaultStackOverflowCode, 0)),
                    Compare(b, LlvmIntPredicate.EQ, code, LLVMConstInt(_i32, FaultHeapCorruptionCode, 0)), ""),
                Compare(b, LlvmIntPredicate.ULT, stackAvail, Bytes(FaultStackMinimum)), "");
            var initialState = LLVMBuildSelect(b, skipSym, LLVMConstInt(_i32, 2, 0), LLVMConstInt(_i32, 0, 0), "");
            LLVMBuildStore(b, initialState, At(b, sym, 0));

            Text(FaultHeading);
            Hex(LLVMBuildZExt(b, code, _i64, ""), 8);
            Text(" at ");
            Place(LoadAddr64(b, record, _isX86 ? 12 : 16), LLVMConstInt(_i1, 0, 0), LLVMConstInt(_i1, 0, 0)); // ExceptionAddress (exact instruction, single line)

            // An access violation's kind and address, where NumberParameters gives them: ExceptionInformation[0] and [1].
            var access = BlockOf(fn, "access");
            var target = BlockOf(fn, "target");
            var accessed = BlockOf(fn, "accessed");
            var violation = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.EQ, code, LLVMConstInt(_i32, AccessViolationCode, 0)),
                Compare(b, LlvmIntPredicate.UGE, Word(b, record, _isX86 ? 16 : 24, _i32), LLVMConstInt(_i32, 2, 0)), "");
            LLVMBuildCondBr(b, violation, access, accessed);
            LLVMPositionBuilderAtEnd(b, access);
            var kinds = new[] { BlockOf(fn, "read"), BlockOf(fn, "write"), BlockOf(fn, "execute"), BlockOf(fn, "other") };
            var choice = LLVMBuildSwitch(b, LoadAddr64(b, record, _isX86 ? 20 : 32), kinds[3], 3);
            LLVMAddCase(choice, Bytes(0), kinds[0]);
            LLVMAddCase(choice, Bytes(1), kinds[1]);
            LLVMAddCase(choice, Bytes(8), kinds[2]);
            for (int k = 0; k < kinds.Length; k++)
            {
                LLVMPositionBuilderAtEnd(b, kinds[k]);
                Text(FaultAccesses[k]);
                LLVMBuildBr(b, target);
            }
            LLVMPositionBuilderAtEnd(b, target);
            Hex(LoadAddr64(b, record, _isX86 ? 24 : 40), _isX86 ? 8 : 16);
            LLVMBuildBr(b, accessed);
            LLVMPositionBuilderAtEnd(b, accessed);
            Text("\r\n");

            // The stack: the walk's first frame at the faulting instruction, or its whole walk where none is.
            var count = LLVMBuildZExt(b, CallIn(b, Import("RtlCaptureStackBackTrace"), LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, FaultFramesCaptured, 0), frames,
                LLVMConstNull(_ptr)), _i64, "");
            var faulting = LoadAddr64(b, contextRecord, _isX86 ? X86ContextEip : _isArm64 ? Arm64ContextPc : ContextRip); // CONTEXT.Eip / Rip / Pc
            var find = BlockOf(fn, "find");
            var compare = BlockOf(fn, "compare");
            var next = BlockOf(fn, "next");
            var matched = BlockOf(fn, "matched");
            var lost = BlockOf(fn, "lost");
            var print = BlockOf(fn, "print");
            var frame = BlockOf(fn, "frame");
            var line = BlockOf(fn, "line");
            var done = BlockOf(fn, "done");
            var closeSym = BlockOf(fn, "close.sym");
            var finish = BlockOf(fn, "finish");
            LLVMBuildStore(b, Bytes(0), index);
            LLVMBuildBr(b, find);
            LLVMPositionBuilderAtEnd(b, find);
            var i = LLVMBuildLoad2(b, _i64, index, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, i, count), compare, lost);
            LLVMPositionBuilderAtEnd(b, compare);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, Frame(i), faulting), matched, next);
            LLVMPositionBuilderAtEnd(b, next);
            LLVMBuildStore(b, LLVMBuildAdd(b, i, Bytes(1), ""), index);
            LLVMBuildBr(b, find);
            LLVMPositionBuilderAtEnd(b, matched);
            LLVMBuildStore(b, i, first);
            LLVMBuildStore(b, LLVMConstInt(_i1, 1, 0), foundFault);
            LLVMBuildBr(b, print);
            LLVMPositionBuilderAtEnd(b, lost);
            Text(FaultLost);
            LLVMBuildStore(b, Bytes(0), index);
            LLVMBuildStore(b, Bytes(0), first);
            LLVMBuildStore(b, LLVMConstInt(_i1, 0, 0), foundFault);
            LLVMBuildBr(b, print);
            LLVMPositionBuilderAtEnd(b, print);
            var most = LLVMBuildAdd(b, LLVMBuildLoad2(b, _i64, index, ""), Bytes(FaultFramesPrinted), "");
            LLVMBuildStore(b, LLVMBuildSelect(b, Compare(b, LlvmIntPredicate.ULT, count, most), count, most, ""), last);
            LLVMBuildBr(b, frame);
            LLVMPositionBuilderAtEnd(b, frame);
            var j = LLVMBuildLoad2(b, _i64, index, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, j, LLVMBuildLoad2(b, _i64, last, "")), line, done);
            LLVMPositionBuilderAtEnd(b, line);
            Text(FaultFrame);
            // The matched faulting frame is the exact instruction (CONTEXT.Rip); every subsequent frame is a return address (-1 for PDB).
            var isReturn = LLVMBuildOr(b,
                LLVMBuildXor(b, LLVMBuildLoad2(b, _i1, foundFault, ""), LLVMConstInt(_i1, 1, 0), ""),
                Compare(b, LlvmIntPredicate.NE, j, LLVMBuildLoad2(b, _i64, first, "")), "");
            Place(Frame(j), isReturn, LLVMConstInt(_i1, 1, 0));
            Text("\r\n");
            LLVMBuildStore(b, LLVMBuildAdd(b, j, Bytes(1), ""), index);
            LLVMBuildBr(b, frame);
            LLVMPositionBuilderAtEnd(b, done);
            CallIn(b, flush, writer);
            var loaded = Compare(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _i32, At(b, sym, 0), ""), LLVMConstInt(_i32, 1, 0));
            LLVMBuildCondBr(b, loaded, closeSym, finish);
            LLVMPositionBuilderAtEnd(b, closeSym);
            CallIn(b, Import("CloseHandle"), LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(0)), ""));
            LLVMBuildBr(b, finish);
            LLVMPositionBuilderAtEnd(b, finish);
            CallIn(b, Import("ReleaseSRWLockExclusive"), FaultLock());
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return report;
    }

    /// <summary>__nc_fault_flush(writer): writes buffered bytes to stderr and resets writer.at to 0.</summary>
    (IntPtr Function, IntPtr Type) FaultFlush()
    {
        var flush = RuntimeFunction(FaultFlushName, _void, [_ptr]);
        var fn = flush.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var send = BlockOf(fn, "send");
            var done = BlockOf(fn, "done");
            var writer = LLVMGetParam(fn, 0);
            LLVMPositionBuilderAtEnd(b, entry);
            var written = LLVMBuildAlloca(b, _i32, "written");
            var at = LLVMBuildLoad2(b, _i32, At(b, writer, WriterAtOff), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.SGT, at, LLVMConstInt(_i32, 0, 0)), send, done);
            LLVMPositionBuilderAtEnd(b, send);
            var handle = LLVMBuildLoad2(b, _ptr, At(b, writer, 0), "");
            var buffer = LLVMBuildLoad2(b, _ptr, At(b, writer, WriterBufOff), "");
            CallIn(b, Import("WriteFile"), handle, buffer, at, written, LLVMConstNull(_ptr));
            LLVMBuildStore(b, LLVMConstInt(_i32, 0, 0), At(b, writer, WriterAtOff));
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return flush;
    }

    /// <summary>__nc_fault_write(writer, data, length): appends bytes to the fault writer, flushing to stderr when full.</summary>
    (IntPtr Function, IntPtr Type) FaultWrite((IntPtr Function, IntPtr Type) flush)
    {
        var write = RuntimeFunction(FaultWriteName, _void, [_ptr, _ptr, _i32]);
        var fn = write.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var check = BlockOf(fn, "check");
            var doFlush = BlockOf(fn, "flush");
            var afterFlush = BlockOf(fn, "after.flush");
            var direct = BlockOf(fn, "direct");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "body");
            var copied = BlockOf(fn, "copied");
            var done = BlockOf(fn, "done");
            var writer = LLVMGetParam(fn, 0);
            var data = LLVMGetParam(fn, 1);
            var length = LLVMGetParam(fn, 2);
            LLVMPositionBuilderAtEnd(b, entry);
            var written = LLVMBuildAlloca(b, _i32, "written");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.SGT, length, LLVMConstInt(_i32, 0, 0)), check, done);
            LLVMPositionBuilderAtEnd(b, check);
            var at = LLVMBuildLoad2(b, _i32, At(b, writer, WriterAtOff), "");
            var cap = LLVMBuildLoad2(b, _i32, At(b, writer, WriterCapOff), "");
            var need = LLVMBuildAdd(b, LLVMBuildZExt(b, at, _i64, ""), LLVMBuildZExt(b, length, _i64, ""), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.UGT, need, LLVMBuildZExt(b, cap, _i64, "")), doFlush, afterFlush);
            LLVMPositionBuilderAtEnd(b, doFlush);
            CallIn(b, flush, writer);
            LLVMBuildBr(b, afterFlush);
            LLVMPositionBuilderAtEnd(b, afterFlush);
            var curAt = LLVMBuildPhi(b, _i32, "cur.at");
            LLVMAddIncoming(curAt, [at, LLVMConstInt(_i32, 0, 0)], [check, doFlush], 2);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.SGT, length, cap), direct, loop);
            LLVMPositionBuilderAtEnd(b, direct);
            CallIn(b, Import("WriteFile"), LLVMBuildLoad2(b, _ptr, At(b, writer, 0), ""), data, length, written, LLVMConstNull(_ptr));
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, loop);
            var k = LLVMBuildPhi(b, _i32, "k");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, k, length), body, copied);
            LLVMPositionBuilderAtEnd(b, body);
            var buffer = LLVMBuildLoad2(b, _ptr, At(b, writer, WriterBufOff), "");
            var dest = LLVMBuildGEP2(b, _i8, buffer, [LLVMBuildZExt(b, curAt, _i64, "")], 1, "");
            var idx = LLVMBuildZExt(b, k, _i64, "");
            var ch = LoadVolatile(b, _i8, LLVMBuildGEP2(b, _i8, data, [idx], 1, ""));
            StoreVolatile(b, ch, LLVMBuildGEP2(b, _i8, dest, [idx], 1, ""));
            var nextK = LLVMBuildAdd(b, k, LLVMConstInt(_i32, 1, 0), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(k, [LLVMConstInt(_i32, 0, 0), nextK], [afterFlush, body], 2);
            LLVMPositionBuilderAtEnd(b, copied);
            LLVMBuildStore(b, LLVMBuildAdd(b, curAt, length, ""), At(b, writer, WriterAtOff));
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return write;
    }

    /// <summary>__nc_fault_dec(out, value): unsigned 32-bit decimal digits written at out; returns the digit count (1..10).</summary>
    (IntPtr Function, IntPtr Type) FaultDec()
    {
        var dec = RuntimeFunction(FaultDecName, _i32, [_ptr, _i32]);
        var fn = dec.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var div = BlockOf(fn, "div");
            var rev = BlockOf(fn, "rev");
            var copy = BlockOf(fn, "copy");
            var done = BlockOf(fn, "done");
            var output = LLVMGetParam(fn, 0);
            var value = LLVMGetParam(fn, 1);
            LLVMPositionBuilderAtEnd(b, entry);
            var digits = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 12), "digits");
            LLVMBuildBr(b, div);
            LLVMPositionBuilderAtEnd(b, div);
            var rem = LLVMBuildPhi(b, _i32, "rem");
            var n = LLVMBuildPhi(b, _i32, "n");
            var d = LLVMBuildTrunc(b, LLVMBuildURem(b, rem, LLVMConstInt(_i32, 10, 0), ""), _i8, "");
            StoreVolatile(b, LLVMBuildAdd(b, d, LLVMConstInt(_i8, '0', 0), ""), LLVMBuildGEP2(b, _i8, digits, [LLVMBuildZExt(b, n, _i64, "")], 1, ""));
            var q = LLVMBuildUDiv(b, rem, LLVMConstInt(_i32, 10, 0), "");
            var n1 = LLVMBuildAdd(b, n, LLVMConstInt(_i32, 1, 0), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, q, LLVMConstInt(_i32, 0, 0)), div, rev);
            LLVMAddIncoming(rem, [value, q], [entry, div], 2);
            LLVMAddIncoming(n, [LLVMConstInt(_i32, 0, 0), n1], [entry, div], 2);
            LLVMPositionBuilderAtEnd(b, rev);
            var k = LLVMBuildPhi(b, _i32, "k");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, k, n1), copy, done);
            LLVMPositionBuilderAtEnd(b, copy);
            var srcIdx = LLVMBuildZExt(b, LLVMBuildSub(b, LLVMBuildSub(b, n1, LLVMConstInt(_i32, 1, 0), ""), k, ""), _i64, "");
            var ch = LoadVolatile(b, _i8, LLVMBuildGEP2(b, _i8, digits, [srcIdx], 1, ""));
            StoreVolatile(b, ch, LLVMBuildGEP2(b, _i8, output, [LLVMBuildZExt(b, k, _i64, "")], 1, ""));
            var k1 = LLVMBuildAdd(b, k, LLVMConstInt(_i32, 1, 0), "");
            LLVMBuildBr(b, rev);
            LLVMAddIncoming(k, [LLVMConstInt(_i32, 0, 0), k1], [div, copy], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, n1);
        }
        finally { LLVMDisposeBuilder(b); }
        return dec;
    }

    /// <summary>__nc_fault_utf8(writer, wide, wideLen): writes UTF-16 units to writer as UTF-8 in chunks via WideCharToMultiByte.</summary>
    (IntPtr Function, IntPtr Type) FaultUtf8((IntPtr Function, IntPtr Type) write)
    {
        var utf8 = RuntimeFunction(FaultUtf8Name, _void, [_ptr, _ptr, _i32]);
        var fn = utf8.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "body");
            var checkSurrogate = BlockOf(fn, "surrogate");
            var convert = BlockOf(fn, "convert");
            var done = BlockOf(fn, "done");
            var writer = LLVMGetParam(fn, 0);
            var wide = LLVMGetParam(fn, 1);
            var wideLen = LLVMGetParam(fn, 2);
            LLVMPositionBuilderAtEnd(b, entry);
            var buf = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 384), "utf8");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var pos = LLVMBuildPhi(b, _i32, "pos");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.SLT, pos, wideLen), body, done);
            LLVMPositionBuilderAtEnd(b, body);
            var rem = LLVMBuildSub(b, wideLen, pos, "");
            var full = Compare(b, LlvmIntPredicate.SGT, rem, LLVMConstInt(_i32, 128, 0));
            LLVMBuildCondBr(b, full, checkSurrogate, convert);
            LLVMPositionBuilderAtEnd(b, checkSurrogate);
            // Do not split a UTF-16 surrogate pair across chunk boundaries.
            var lastUnit = LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i16, wide, [LLVMBuildZExt(b, LLVMBuildAdd(b, pos, LLVMConstInt(_i32, 127, 0), ""), _i64, "")], 1, ""), "");
            var highSurrogate = Compare(b, LlvmIntPredicate.EQ, LLVMBuildAnd(b, lastUnit, LLVMConstInt(_i16, 0xFC00, 0), ""), LLVMConstInt(_i16, 0xD800, 0));
            var safeChunk = LLVMBuildSelect(b, highSurrogate, LLVMConstInt(_i32, 127, 0), LLVMConstInt(_i32, 128, 0), "");
            LLVMBuildBr(b, convert);
            LLVMPositionBuilderAtEnd(b, convert);
            var chunk = LLVMBuildPhi(b, _i32, "chunk");
            LLVMAddIncoming(chunk, [rem, safeChunk], [body, checkSurrogate], 2);
            var src = LLVMBuildGEP2(b, _i16, wide, [LLVMBuildZExt(b, pos, _i64, "")], 1, "");
            var written = CallIn(b, Import("WideCharToMultiByte"), LLVMConstInt(_i32, 65001, 0), LLVMConstInt(_i32, 0, 0),
                src, chunk, buf, LLVMConstInt(_i32, 384, 0), LLVMConstNull(_ptr), LLVMConstNull(_ptr));
            CallIn(b, write, writer, buf, written);
            var nextPos = LLVMBuildAdd(b, pos, chunk, "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(pos, [LLVMConstInt(_i32, 0, 0), nextPos], [entry, convert], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return utf8;
    }

    /// <summary>
    /// __nc_fault_has_pdb(path, pathLen): true if a .pdb file exists beside the module (replacing its extension with .pdb)
    /// or in the executable's folder (never in the current working directory). Avoids loading dbghelp.dll when no PDB is present.
    /// </summary>
    (IntPtr Function, IntPtr Type) FaultHasPdb()
    {
        var hasPdb = RuntimeFunction(FaultHasPdbName, _i1, [_ptr, _i32]);
        var fn = hasPdb.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            const int BufUnits = 270;
            var entry = BlockOf(fn, "entry");
            var scan = BlockOf(fn, "scan");
            var scanChar = BlockOf(fn, "scan.char");
            var scanDot = BlockOf(fn, "scan.dot");
            var scanNext = BlockOf(fn, "scan.next");
            var beside = BlockOf(fn, "beside");
            var copyBeside = BlockOf(fn, "copy.beside");
            var copyBesideBody = BlockOf(fn, "copy.beside.body");
            var testBeside = BlockOf(fn, "test.beside");
            var exeCheck = BlockOf(fn, "exe.check");
            var exeScan = BlockOf(fn, "exe.scan");
            var exeTestChar = BlockOf(fn, "exe.test.char");
            var exeJoin = BlockOf(fn, "exe.join");
            var copyStem = BlockOf(fn, "copy.stem");
            var copyStemBody = BlockOf(fn, "copy.stem.body");
            var testExe = BlockOf(fn, "test.exe");
            var yes = BlockOf(fn, "yes");
            var no = BlockOf(fn, "no");
            var path = LLVMGetParam(fn, 0);
            var pathLen = LLVMGetParam(fn, 1);
            LLVMPositionBuilderAtEnd(b, entry);
            var pdb = LLVMBuildAlloca(b, LLVMArrayType2(_i16, BufUnits), "pdb");
            var exe = LLVMBuildAlloca(b, LLVMArrayType2(_i16, BufUnits), "exe");
            var slashSlot = LLVMBuildAlloca(b, _i32, "slash");
            var dotSlot = LLVMBuildAlloca(b, _i32, "dot");
            LLVMBuildStore(b, LLVMConstInt(_i32, 0, 0), slashSlot);
            LLVMBuildStore(b, pathLen, dotSlot);
            LLVMBuildBr(b, scan);

            // Scan backwards from pathLen to find the file name's start (slash) and last '.' after it (dot).
            LLVMPositionBuilderAtEnd(b, scan);
            var p = LLVMBuildPhi(b, _i32, "p");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, p, LLVMConstInt(_i32, 0, 0)), beside, scanChar);
            LLVMPositionBuilderAtEnd(b, scanChar);
            var prev = LLVMBuildSub(b, p, LLVMConstInt(_i32, 1, 0), "");
            var ch = LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i16, path, [LLVMBuildZExt(b, prev, _i64, "")], 1, ""), "");
            var isSep = LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, ch, LLVMConstInt(_i16, '\\', 0)),
                Compare(b, LlvmIntPredicate.EQ, ch, LLVMConstInt(_i16, '/', 0)), "");
            var foundSlash = BlockOf(fn, "found.slash");
            LLVMBuildCondBr(b, isSep, foundSlash, scanDot);
            LLVMPositionBuilderAtEnd(b, foundSlash);
            LLVMBuildStore(b, p, slashSlot);
            LLVMBuildBr(b, beside);
            LLVMPositionBuilderAtEnd(b, scanDot);
            var isDot = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.EQ, ch, LLVMConstInt(_i16, '.', 0)),
                Compare(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _i32, dotSlot, ""), pathLen), "");
            var keepDot = LLVMBuildSelect(b, isDot, prev, LLVMBuildLoad2(b, _i32, dotSlot, ""), "");
            LLVMBuildStore(b, keepDot, dotSlot);
            LLVMBuildBr(b, scanNext);
            LLVMPositionBuilderAtEnd(b, scanNext);
            LLVMBuildBr(b, scan);
            LLVMAddIncoming(p, [pathLen, prev], [entry, scanNext], 2);

            // Check 1: <path[0..dot]>.pdb
            LLVMPositionBuilderAtEnd(b, beside);
            var slash = LLVMBuildLoad2(b, _i32, slashSlot, "");
            var dot = LLVMBuildLoad2(b, _i32, dotSlot, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULE, LLVMBuildAdd(b, dot, LLVMConstInt(_i32, 5, 0), ""), LLVMConstInt(_i32, BufUnits, 0)), copyBeside, exeCheck);
            LLVMPositionBuilderAtEnd(b, copyBeside);
            var cb = LLVMBuildPhi(b, _i32, "cb");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, cb, dot), copyBesideBody, testBeside);
            LLVMPositionBuilderAtEnd(b, copyBesideBody);
            var cbIdx = LLVMBuildZExt(b, cb, _i64, "");
            StoreVolatile(b, LoadVolatile(b, _i16, LLVMBuildGEP2(b, _i16, path, [cbIdx], 1, "")), LLVMBuildGEP2(b, _i16, pdb, [cbIdx], 1, ""));
            var cbNext = LLVMBuildAdd(b, cb, LLVMConstInt(_i32, 1, 0), "");
            LLVMBuildBr(b, copyBeside);
            LLVMAddIncoming(cb, [LLVMConstInt(_i32, 0, 0), cbNext], [beside, copyBesideBody], 2);
            LLVMPositionBuilderAtEnd(b, testBeside);
            StoreBytes(b, LLVMBuildGEP2(b, _i16, pdb, [LLVMBuildZExt(b, dot, _i64, "")], 1, ""), System.Text.Encoding.Unicode.GetBytes(".pdb\0"));
            var attr1 = CallIn(b, Import("GetFileAttributesW"), pdb);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, attr1, LLVMConstInt(_i32, FaultInvalidAttributes, 0)), yes, exeCheck);

            // Check 2: <exeDir><stem>.pdb
            LLVMPositionBuilderAtEnd(b, exeCheck);
            var exeLen = CallIn(b, Import("GetModuleFileNameW"), LLVMConstNull(_ptr), exe, LLVMConstInt(_i32, FaultPathUnits, 0));
            var validExe = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.NE, exeLen, LLVMConstInt(_i32, 0, 0)),
                Compare(b, LlvmIntPredicate.ULT, exeLen, LLVMConstInt(_i32, FaultPathUnits, 0)), "");
            LLVMBuildCondBr(b, validExe, exeScan, no);
            LLVMPositionBuilderAtEnd(b, exeScan);
            var ep = LLVMBuildPhi(b, _i32, "ep");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, ep, LLVMConstInt(_i32, 0, 0)), exeJoin, exeTestChar);
            LLVMPositionBuilderAtEnd(b, exeTestChar);
            var ePrev = LLVMBuildSub(b, ep, LLVMConstInt(_i32, 1, 0), "");
            var eCh = LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i16, exe, [LLVMBuildZExt(b, ePrev, _i64, "")], 1, ""), "");
            var eSep = LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, eCh, LLVMConstInt(_i16, '\\', 0)),
                Compare(b, LlvmIntPredicate.EQ, eCh, LLVMConstInt(_i16, '/', 0)), "");
            LLVMBuildCondBr(b, eSep, exeJoin, exeScan);
            LLVMAddIncoming(ep, [exeLen, ePrev], [exeCheck, exeTestChar], 2);
            LLVMPositionBuilderAtEnd(b, exeJoin);
            var exeSlash = ep;
            var stemLen = LLVMBuildSub(b, dot, slash, "");
            var totalExe = LLVMBuildAdd(b, LLVMBuildAdd(b, exeSlash, stemLen, ""), LLVMConstInt(_i32, 5, 0), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULE, totalExe, LLVMConstInt(_i32, BufUnits, 0)), copyStem, no);
            LLVMPositionBuilderAtEnd(b, copyStem);
            var cs = LLVMBuildPhi(b, _i32, "cs");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, cs, stemLen), copyStemBody, testExe);
            LLVMPositionBuilderAtEnd(b, copyStemBody);
            var srcAt = LLVMBuildZExt(b, LLVMBuildAdd(b, slash, cs, ""), _i64, "");
            var dstAt = LLVMBuildZExt(b, LLVMBuildAdd(b, exeSlash, cs, ""), _i64, "");
            StoreVolatile(b, LoadVolatile(b, _i16, LLVMBuildGEP2(b, _i16, path, [srcAt], 1, "")), LLVMBuildGEP2(b, _i16, exe, [dstAt], 1, ""));
            var csNext = LLVMBuildAdd(b, cs, LLVMConstInt(_i32, 1, 0), "");
            LLVMBuildBr(b, copyStem);
            LLVMAddIncoming(cs, [LLVMConstInt(_i32, 0, 0), csNext], [exeJoin, copyStemBody], 2);
            LLVMPositionBuilderAtEnd(b, testExe);
            StoreBytes(b, LLVMBuildGEP2(b, _i16, exe, [LLVMBuildZExt(b, LLVMBuildAdd(b, exeSlash, stemLen, ""), _i64, "")], 1, ""),
                System.Text.Encoding.Unicode.GetBytes(".pdb\0"));
            var attr2 = CallIn(b, Import("GetFileAttributesW"), exe);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, attr2, LLVMConstInt(_i32, FaultInvalidAttributes, 0)), yes, no);

            LLVMPositionBuilderAtEnd(b, yes);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return hasPdb;
    }

    /// <summary>
    /// __nc_fault_sym_load(sym): loads System32's dbghelp.dll by full path (LOAD_LIBRARY_SEARCH_SYSTEM32), resolves its functions,
    /// sets the same symbol options as NativeCore's Symbols (no symbol server, no publics, no CV record fallback, deferred loads,
    /// lines), duplicates the current process handle for an isolated session, and initializes it with the executable's folder.
    /// Sets sym.state to 1 on success, 2 on failure. Not inlined.
    /// </summary>
    (IntPtr Function, IntPtr Type) FaultSymLoad()
    {
        var load = RuntimeFunction(FaultSymLoadName, _void, [_ptr]);
        var fn = load.Function;
        LLVMAddAttributeAtIndex(fn, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loadLib = BlockOf(fn, "load.lib");
            var procs = BlockOf(fn, "procs");
            var dup = BlockOf(fn, "dup");
            var init = BlockOf(fn, "init");
            var exeScan = BlockOf(fn, "exe.scan");
            var exeChar = BlockOf(fn, "exe.char");
            var exeDone = BlockOf(fn, "exe.done");
            var callInit = BlockOf(fn, "call.init");
            var ok = BlockOf(fn, "ok");
            var closeFail = BlockOf(fn, "close.fail");
            var fail = BlockOf(fn, "fail");
            var sym = LLVMGetParam(fn, 0);
            LLVMPositionBuilderAtEnd(b, entry);
            var sysPath = LLVMBuildAlloca(b, LLVMArrayType2(_i16, FaultPathUnits + 14), "sys.path");
            var exePath = LLVMBuildAlloca(b, LLVMArrayType2(_i16, FaultPathUnits), "exe.path");
            var procName = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 32), "proc.name");
            var processSlot = LLVMBuildAlloca(b, _ptr, "proc");
            LLVMBuildStore(b, LLVMConstInt(_i32, 2, 0), At(b, sym, 0));
            var sysLen = CallIn(b, Import("GetSystemDirectoryW"), sysPath, LLVMConstInt(_i32, FaultPathUnits, 0));
            var sysOk = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.NE, sysLen, LLVMConstInt(_i32, 0, 0)),
                Compare(b, LlvmIntPredicate.ULT, sysLen, LLVMConstInt(_i32, FaultPathUnits, 0)), "");
            LLVMBuildCondBr(b, sysOk, loadLib, fail);

            LLVMPositionBuilderAtEnd(b, loadLib);
            StoreBytes(b, LLVMBuildGEP2(b, _i16, sysPath, [LLVMBuildZExt(b, sysLen, _i64, "")], 1, ""),
                System.Text.Encoding.Unicode.GetBytes("\\dbghelp.dll\0"));
            var lib = CallIn(b, Import("LoadLibraryExW"), sysPath, LLVMConstNull(_ptr), LLVMConstInt(_i32, FaultLoadSystem32, 0));
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, lib, ""), fail, procs);

            LLVMPositionBuilderAtEnd(b, procs);
            IntPtr Proc(string name)
            {
                StoreBytes(b, procName, System.Text.Encoding.ASCII.GetBytes(name + "\0"));
                return CallIn(b, Import("GetProcAddress"), lib, procName);
            }
            var setOptions = Proc("SymSetOptions");
            var initialize = Proc("SymInitializeW");
            var loadModule = Proc("SymLoadModuleExW");
            var fromAddress = Proc("SymFromAddrW");
            var lineFromAddress = Proc("SymGetLineFromAddrW64");
            var anyMissing = LLVMBuildOr(b,
                LLVMBuildOr(b, LLVMBuildOr(b, LLVMBuildIsNull(b, setOptions, ""), LLVMBuildIsNull(b, initialize, ""), ""),
                    LLVMBuildOr(b, LLVMBuildIsNull(b, loadModule, ""), LLVMBuildIsNull(b, fromAddress, ""), ""), ""),
                LLVMBuildIsNull(b, lineFromAddress, ""), "");
            LLVMBuildCondBr(b, anyMissing, fail, dup);

            LLVMPositionBuilderAtEnd(b, dup);
            var inlinedCount = Proc("SymAddrIncludeInlineTrace");
            var inlinedQuery = Proc("SymQueryInlineTrace");
            var fromInlined = Proc("SymFromInlineContextW");
            var lineInlined = Proc("SymGetLineFromInlineContextW");
            var setOptionsType = LLVMFunctionType(_i32, [_i32], 1, 0);
            CallStd(b, setOptionsType, setOptions, [LLVMConstInt(_i32, FaultSymOptions, 0)]);
            var current = CallIn(b, Import("GetCurrentProcess"));
            var dupOk = CallIn(b, Import("DuplicateHandle"), current, current, current, processSlot,
                LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 2, 0));
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, dupOk, LLVMConstInt(_i32, 0, 0)), init, fail);

            LLVMPositionBuilderAtEnd(b, init);
            var process = LLVMBuildLoad2(b, _ptr, processSlot, "");
            var exeLen = CallIn(b, Import("GetModuleFileNameW"), LLVMConstNull(_ptr), exePath, LLVMConstInt(_i32, FaultPathUnits, 0));
            var exeValid = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.NE, exeLen, LLVMConstInt(_i32, 0, 0)),
                Compare(b, LlvmIntPredicate.ULT, exeLen, LLVMConstInt(_i32, FaultPathUnits, 0)), "");
            var exeEmpty = BlockOf(fn, "exe.empty");
            LLVMBuildCondBr(b, exeValid, exeScan, exeEmpty);
            LLVMPositionBuilderAtEnd(b, exeEmpty);
            LLVMBuildStore(b, LLVMConstInt(_i16, 0, 0), exePath);
            LLVMBuildBr(b, callInit);
            LLVMPositionBuilderAtEnd(b, exeScan);
            var ep = LLVMBuildPhi(b, _i32, "ep");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, ep, LLVMConstInt(_i32, 0, 0)), exeDone, exeChar);
            LLVMPositionBuilderAtEnd(b, exeChar);
            var ePrev = LLVMBuildSub(b, ep, LLVMConstInt(_i32, 1, 0), "");
            var eCh = LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i16, exePath, [LLVMBuildZExt(b, ePrev, _i64, "")], 1, ""), "");
            var eSep = LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, eCh, LLVMConstInt(_i16, '\\', 0)),
                Compare(b, LlvmIntPredicate.EQ, eCh, LLVMConstInt(_i16, '/', 0)), "");
            LLVMBuildCondBr(b, eSep, exeDone, exeScan);
            LLVMAddIncoming(ep, [exeLen, ePrev], [init, exeChar], 2);
            LLVMPositionBuilderAtEnd(b, exeDone);
            LLVMBuildStore(b, LLVMConstInt(_i16, 0, 0), LLVMBuildGEP2(b, _i16, exePath, [LLVMBuildZExt(b, ep, _i64, "")], 1, ""));
            LLVMBuildBr(b, callInit);

            LLVMPositionBuilderAtEnd(b, callInit);
            var initType = LLVMFunctionType(_i32, [_ptr, _ptr, _i32], 3, 0);
            var initOk = CallStd(b, initType, initialize, [process, exePath, LLVMConstInt(_i32, 0, 0)]);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, initOk, LLVMConstInt(_i32, 0, 0)), ok, closeFail);

            LLVMPositionBuilderAtEnd(b, ok);
            LLVMBuildStore(b, process, At(b, sym, SymOff(0)));
            LLVMBuildStore(b, loadModule, At(b, sym, SymOff(1)));
            LLVMBuildStore(b, fromAddress, At(b, sym, SymOff(2)));
            LLVMBuildStore(b, lineFromAddress, At(b, sym, SymOff(3)));
            var hasInline = LLVMBuildAnd(b,
                LLVMBuildAnd(b, LLVMBuildIsNotNull(b, inlinedCount, ""), LLVMBuildIsNotNull(b, inlinedQuery, ""), ""),
                LLVMBuildAnd(b, LLVMBuildIsNotNull(b, fromInlined, ""), LLVMBuildIsNotNull(b, lineInlined, ""), ""), "");
            var nullPtr = LLVMConstNull(_ptr);
            LLVMBuildStore(b, LLVMBuildSelect(b, hasInline, inlinedCount, nullPtr, ""), At(b, sym, SymOff(4)));
            LLVMBuildStore(b, LLVMBuildSelect(b, hasInline, inlinedQuery, nullPtr, ""), At(b, sym, SymOff(5)));
            LLVMBuildStore(b, LLVMBuildSelect(b, hasInline, fromInlined, nullPtr, ""), At(b, sym, SymOff(6)));
            LLVMBuildStore(b, LLVMBuildSelect(b, hasInline, lineInlined, nullPtr, ""), At(b, sym, SymOff(7)));
            LLVMBuildStore(b, LLVMConstInt(_i32, 1, 0), At(b, sym, 0));
            LLVMBuildRetVoid(b);

            LLVMPositionBuilderAtEnd(b, closeFail);
            CallIn(b, Import("CloseHandle"), process);
            LLVMBuildBr(b, fail);

            LLVMPositionBuilderAtEnd(b, fail);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return load;
    }

    /// <summary>__nc_fault_sym_lookup(sym, symbolBuf, at, inlineCtx, inlined): fills SYMBOL_INFOW via SymFromAddrW or SymFromInlineContextW.</summary>
    (IntPtr Function, IntPtr Type) FaultSymLookup()
    {
        var lookup = RuntimeFunction(FaultSymLookupName, _i1, [_ptr, _ptr, _i64, _i32, _i1]);
        var fn = lookup.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var callInlined = BlockOf(fn, "inlined");
            var callPlain = BlockOf(fn, "plain");
            var check = BlockOf(fn, "check");
            var sym = LLVMGetParam(fn, 0);
            var symbolBuf = LLVMGetParam(fn, 1);
            var at = LLVMGetParam(fn, 2);
            var inlineCtx = LLVMGetParam(fn, 3);
            var inlined = LLVMGetParam(fn, 4);
            LLVMPositionBuilderAtEnd(b, entry);
            var disp = LLVMBuildAlloca(b, _i64, "disp");
            LLVMBuildStore(b, Bytes(0), disp);
            // Zero the 88-byte SYMBOL_INFOW header (volatile so LLVM emits no memset).
            for (int off = 0; off < 88; off += 8) StoreVolatile(b, Bytes(0), At(b, symbolBuf, off));
            LLVMBuildStore(b, LLVMConstInt(_i32, 88, 0), At(b, symbolBuf, 0));
            LLVMBuildStore(b, LLVMConstInt(_i32, FaultSymNameMost, 0), At(b, symbolBuf, 80));
            var process = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(0)), "");
            LLVMBuildCondBr(b, inlined, callInlined, callPlain);

            LLVMPositionBuilderAtEnd(b, callInlined);
            var fromInlined = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(6)), "");
            var fromInlinedType = LLVMFunctionType(_i32, [_ptr, _i64, _i32, _ptr, _ptr], 5, 0);
            var f1 = CallStd(b, fromInlinedType, fromInlined, [process, at, inlineCtx, disp, symbolBuf]);
            LLVMBuildBr(b, check);

            LLVMPositionBuilderAtEnd(b, callPlain);
            var fromAddress = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(2)), "");
            var fromAddressType = LLVMFunctionType(_i32, [_ptr, _i64, _ptr, _ptr], 4, 0);
            var f0 = CallStd(b, fromAddressType, fromAddress, [process, at, disp, symbolBuf]);
            LLVMBuildBr(b, check);

            LLVMPositionBuilderAtEnd(b, check);
            var found = LLVMBuildPhi(b, _i32, "found");
            LLVMAddIncoming(found, [f1, f0], [callInlined, callPlain], 2);
            var hasName = Compare(b, LlvmIntPredicate.NE, LLVMBuildLoad2(b, _i16, At(b, symbolBuf, 84), ""), LLVMConstInt(_i16, 0, 0));
            LLVMBuildRet(b, LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.NE, found, LLVMConstInt(_i32, 0, 0)), hasName, ""));
        }
        finally { LLVMDisposeBuilder(b); }
        return lookup;
    }

    /// <summary>__nc_fault_sym_append(writer, sym, symbolBuf, at, inlineCtx, inlined): writes symbol name and optional " in file:line N".</summary>
    (IntPtr Function, IntPtr Type) FaultSymAppend((IntPtr Function, IntPtr Type) write, (IntPtr Function, IntPtr Type) utf8, (IntPtr Function, IntPtr Type) dec)
    {
        var append = RuntimeFunction(FaultSymAppendName, _void, [_ptr, _ptr, _ptr, _i64, _i32, _i1]);
        var fn = append.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var nameLoop = BlockOf(fn, "name.loop");
            var nameCheck = BlockOf(fn, "name.check");
            var nameDone = BlockOf(fn, "name.done");
            var lineInlined = BlockOf(fn, "line.inlined");
            var linePlain = BlockOf(fn, "line.plain");
            var lineCheck = BlockOf(fn, "line.check");
            var fileCheck = BlockOf(fn, "file.check");
            var fileLoop = BlockOf(fn, "file.loop");
            var fileChar = BlockOf(fn, "file.char");
            var fileDone = BlockOf(fn, "file.done");
            var done = BlockOf(fn, "done");
            var writer = LLVMGetParam(fn, 0);
            var sym = LLVMGetParam(fn, 1);
            var symbolBuf = LLVMGetParam(fn, 2);
            var at = LLVMGetParam(fn, 3);
            var inlineCtx = LLVMGetParam(fn, 4);
            var inlined = LLVMGetParam(fn, 5);
            LLVMPositionBuilderAtEnd(b, entry);
            var lineBuf = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 40), "line");
            LLVMSetAlignment(lineBuf, 8);
            var disp = LLVMBuildAlloca(b, _i32, "disp");
            var decBuf = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 12), "dec");
            var scratch = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 32), "scratch");
            var namePtr = At(b, symbolBuf, 84);
            LLVMBuildBr(b, nameLoop);

            // Measure UTF-16 symbol name length (volatile so LLVM emits no wcslen).
            LLVMPositionBuilderAtEnd(b, nameLoop);
            var ni = LLVMBuildPhi(b, _i32, "ni");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, ni, LLVMConstInt(_i32, FaultSymNameMost, 0)), nameCheck, nameDone);
            LLVMPositionBuilderAtEnd(b, nameCheck);
            var nCh = LoadVolatile(b, _i16, LLVMBuildGEP2(b, _i16, namePtr, [LLVMBuildZExt(b, ni, _i64, "")], 1, ""));
            var niNext = LLVMBuildAdd(b, ni, LLVMConstInt(_i32, 1, 0), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, nCh, LLVMConstInt(_i16, 0, 0)), nameDone, nameLoop);
            LLVMAddIncoming(ni, [LLVMConstInt(_i32, 0, 0), niNext], [entry, nameCheck], 2);

            LLVMPositionBuilderAtEnd(b, nameDone);
            CallIn(b, utf8, writer, namePtr, ni);
            // Zero IMAGEHLP_LINEW64 (24 bytes on Win32 x86, 40 bytes on Win64).
            int lineStructSize = _isX86 ? 24 : 40;
            for (int off = 0; off < lineStructSize; off += 8) StoreVolatile(b, Bytes(0), At(b, lineBuf, off));
            LLVMBuildStore(b, LLVMConstInt(_i32, (ulong)lineStructSize, 0), At(b, lineBuf, 0));
            LLVMBuildStore(b, LLVMConstInt(_i32, 0, 0), disp);
            var process = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(0)), "");
            LLVMBuildCondBr(b, inlined, lineInlined, linePlain);

            LLVMPositionBuilderAtEnd(b, lineInlined);
            var lineInlinedFn = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(7)), "");
            var lineInlinedType = LLVMFunctionType(_i32, [_ptr, _i64, _i32, _i64, _ptr, _ptr], 6, 0);
            var lf1 = CallStd(b, lineInlinedType, lineInlinedFn, [process, at, inlineCtx, Bytes(0), disp, lineBuf]);
            LLVMBuildBr(b, lineCheck);

            LLVMPositionBuilderAtEnd(b, linePlain);
            var linePlainFn = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(3)), "");
            var linePlainType = LLVMFunctionType(_i32, [_ptr, _i64, _ptr, _ptr], 4, 0);
            var lf0 = CallStd(b, linePlainType, linePlainFn, [process, at, disp, lineBuf]);
            LLVMBuildBr(b, lineCheck);

            LLVMPositionBuilderAtEnd(b, lineCheck);
            var lineFound = LLVMBuildPhi(b, _i32, "line.found");
            LLVMAddIncoming(lineFound, [lf1, lf0], [lineInlined, linePlain], 2);
            var number = LLVMBuildLoad2(b, _i32, At(b, lineBuf, _isX86 ? 8 : 16), "");
            var file = LLVMBuildLoad2(b, _ptr, At(b, lineBuf, _isX86 ? 12 : 24), "");
            var validLine = LLVMBuildAnd(b,
                LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.NE, lineFound, LLVMConstInt(_i32, 0, 0)),
                    Compare(b, LlvmIntPredicate.NE, number, LLVMConstInt(_i32, 0, 0)), ""),
                LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.ULT, number, LLVMConstInt(_i32, 0xF00000, 0)),
                    LLVMBuildIsNotNull(b, file, ""), ""), "");
            LLVMBuildCondBr(b, validLine, fileCheck, done);

            LLVMPositionBuilderAtEnd(b, fileCheck);
            var fileNonEmpty = Compare(b, LlvmIntPredicate.NE, LoadVolatile(b, _i16, file), LLVMConstInt(_i16, 0, 0));
            LLVMBuildCondBr(b, fileNonEmpty, fileLoop, done);

            LLVMPositionBuilderAtEnd(b, fileLoop);
            var fi = LLVMBuildPhi(b, _i32, "fi");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, fi, LLVMConstInt(_i32, 4096, 0)), fileChar, fileDone);
            LLVMPositionBuilderAtEnd(b, fileChar);
            var fCh = LoadVolatile(b, _i16, LLVMBuildGEP2(b, _i16, file, [LLVMBuildZExt(b, fi, _i64, "")], 1, ""));
            var fiNext = LLVMBuildAdd(b, fi, LLVMConstInt(_i32, 1, 0), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, fCh, LLVMConstInt(_i16, 0, 0)), fileDone, fileLoop);
            LLVMAddIncoming(fi, [LLVMConstInt(_i32, 0, 0), fiNext], [fileCheck, fileChar], 2);

            LLVMPositionBuilderAtEnd(b, fileDone);
            WriteFaultText(b, write, writer, scratch, " in ");
            CallIn(b, utf8, writer, file, fi);
            WriteFaultText(b, write, writer, scratch, ":line ");
            var decLen = CallIn(b, dec, decBuf, number);
            CallIn(b, write, writer, decBuf, decLen);
            LLVMBuildBr(b, done);

            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return append;
    }

    /// <summary>
    /// __nc_fault_sym_place(writer, sym, address, image, path, pathLen, isReturn, expandInlined): attempts to write a place
    /// using the module's PDB via dbghelp.dll, expanding inlined calls innermost first when expandInlined is true (or taking the
    /// innermost inlined call alone for the single-line heading). Returns false without writing if the module has no debug
    /// directory, no PDB beside it or in the executable's folder, dbghelp fails to load, or only an export symbol matches.
    /// Not inlined so its 4 KB SYMBOL_INFOW buffer stays off FaultReport's stack on stack overflow.
    /// </summary>
    (IntPtr Function, IntPtr Type) FaultSymPlace((IntPtr Function, IntPtr Type) write, (IntPtr Function, IntPtr Type) hasPdb,
        (IntPtr Function, IntPtr Type) symLoad, (IntPtr Function, IntPtr Type) symLookup, (IntPtr Function, IntPtr Type) symAppend)
    {
        var symPlace = RuntimeFunction(FaultSymPlaceName, _i1, [_ptr, _ptr, _i64, _ptr, _ptr, _i32, _i1, _i1]);
        var fn = symPlace.Function;
        LLVMAddAttributeAtIndex(fn, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var checkPdb = BlockOf(fn, "check.pdb");
            var checkLoad = BlockOf(fn, "check.load");
            var doLoad = BlockOf(fn, "do.load");
            var ready = BlockOf(fn, "ready");
            var resolve = BlockOf(fn, "resolve");
            var checkInline = BlockOf(fn, "check.inline");
            var queryInline = BlockOf(fn, "query.inline");
            var inlineBranch = BlockOf(fn, "inline.branch");
            var headingInline = BlockOf(fn, "heading.inline");
            var headingFallback = BlockOf(fn, "heading.fallback");
            var frameLoop = BlockOf(fn, "frame.loop");
            var frameStep = BlockOf(fn, "frame.step");
            var frameHit = BlockOf(fn, "frame.hit");
            var frameNext = BlockOf(fn, "frame.next");
            var frameOuter = BlockOf(fn, "frame.outer");
            var plain = BlockOf(fn, "plain");
            var fail = BlockOf(fn, "fail");
            var writer = LLVMGetParam(fn, 0);
            var sym = LLVMGetParam(fn, 1);
            var address = LLVMGetParam(fn, 2);
            var image = LLVMGetParam(fn, 3);
            var path = LLVMGetParam(fn, 4);
            var pathLen = LLVMGetParam(fn, 5);
            var isReturn = LLVMGetParam(fn, 6);
            var expandInlined = LLVMGetParam(fn, 7);
            LLVMPositionBuilderAtEnd(b, entry);
            var symbolBuf = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 88 + 2 * FaultSymNameMost), "symbol");
            LLVMSetAlignment(symbolBuf, 8);
            var inlineCtx = LLVMBuildAlloca(b, _i32, "inline.ctx");
            var inlineIdx = LLVMBuildAlloca(b, _i32, "inline.idx");
            var scratch = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 32), "scratch");

            // Check PE32 / PE32+ Debug Directory (DataDirectory[6]: 0xA8/0xAC on PE32, 0xB8/0xBC on PE32+).
            var headers = LLVMBuildGEP2(b, _i8, image, [LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, image, 0x3C), ""), _i64, "")], 1, "");
            var numDirs = LLVMBuildLoad2(b, _i32, At(b, headers, _isX86 ? 0x74 : 0x84), "");
            var debugRva = LLVMBuildLoad2(b, _i32, At(b, headers, _isX86 ? 0xA8 : 0xB8), "");
            var debugSize = LLVMBuildLoad2(b, _i32, At(b, headers, _isX86 ? 0xAC : 0xBC), "");
            var hasDebugDir = LLVMBuildAnd(b,
                Compare(b, LlvmIntPredicate.UGT, numDirs, LLVMConstInt(_i32, 6, 0)),
                LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.NE, debugRva, LLVMConstInt(_i32, 0, 0)),
                    Compare(b, LlvmIntPredicate.NE, debugSize, LLVMConstInt(_i32, 0, 0)), ""), "");
            LLVMBuildCondBr(b, hasDebugDir, checkPdb, fail);

            LLVMPositionBuilderAtEnd(b, checkPdb);
            LLVMBuildCondBr(b, CallIn(b, hasPdb, path, pathLen), checkLoad, fail);

            LLVMPositionBuilderAtEnd(b, checkLoad);
            var state = LLVMBuildLoad2(b, _i32, At(b, sym, 0), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, state, LLVMConstInt(_i32, 0, 0)), doLoad, ready);
            LLVMPositionBuilderAtEnd(b, doLoad);
            CallIn(b, symLoad, sym);
            LLVMBuildBr(b, ready);

            LLVMPositionBuilderAtEnd(b, ready);
            var curState = LLVMBuildLoad2(b, _i32, At(b, sym, 0), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, curState, LLVMConstInt(_i32, 1, 0)), resolve, fail);

            LLVMPositionBuilderAtEnd(b, resolve);
            var sizeOfImage = LLVMBuildLoad2(b, _i32, At(b, headers, 0x50), "");
            var process = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(0)), "");
            var loadModFn = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(1)), "");
            var loadModType = LLVMFunctionType(_i64, [_ptr, _ptr, _ptr, _ptr, _i64, _i32, _ptr, _i32], 8, 0);
            CallStd(b, loadModType, loadModFn, [process, LLVMConstNull(_ptr), path, LLVMConstNull(_ptr),
                LLVMBuildPtrToInt(b, image, _i64, ""), sizeOfImage, LLVMConstNull(_ptr), LLVMConstInt(_i32, 0, 0)]);
            var at = LLVMBuildSelect(b, isReturn, LLVMBuildSub(b, address, Bytes(1), ""), address, "");
            var found = CallIn(b, symLookup, sym, symbolBuf, at, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i1, 0, 0));
            var flags = LLVMBuildLoad2(b, _i32, At(b, symbolBuf, 40), "");
            var notExport = Compare(b, LlvmIntPredicate.EQ, LLVMBuildAnd(b, flags, LLVMConstInt(_i32, FaultSymFlagExport, 0), ""), LLVMConstInt(_i32, 0, 0));
            LLVMBuildCondBr(b, LLVMBuildAnd(b, found, notExport, ""), checkInline, fail);

            LLVMPositionBuilderAtEnd(b, checkInline);
            var inlinedCountFn = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(4)), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, inlinedCountFn, ""), plain, queryInline);

            LLVMPositionBuilderAtEnd(b, queryInline);
            var inlinedCountType = LLVMFunctionType(_i32, [_ptr, _i64], 2, 0);
            var inlined = CallStd(b, inlinedCountType, inlinedCountFn, [process, at]);
            var inlinedQueryFn = LLVMBuildLoad2(b, _ptr, At(b, sym, SymOff(5)), "");
            var inlinedQueryType = LLVMFunctionType(_i32, [_ptr, _i64, _i32, _i64, _i64, _ptr, _ptr], 7, 0);
            var hasInlined = Compare(b, LlvmIntPredicate.UGT, inlined, LLVMConstInt(_i32, 0, 0));
            var doQuery = BlockOf(fn, "do.query");
            LLVMBuildCondBr(b, hasInlined, doQuery, plain);
            LLVMPositionBuilderAtEnd(b, doQuery);
            LLVMBuildStore(b, LLVMConstInt(_i32, 0, 0), inlineCtx);
            LLVMBuildStore(b, LLVMConstInt(_i32, 0, 0), inlineIdx);
            var queried = CallStd(b, inlinedQueryType, inlinedQueryFn, [process, at, LLVMConstInt(_i32, 0, 0), at, at, inlineCtx, inlineIdx]);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, queried, LLVMConstInt(_i32, 0, 0)), inlineBranch, plain);

            LLVMPositionBuilderAtEnd(b, inlineBranch);
            var baseCtx = LLVMBuildLoad2(b, _i32, inlineCtx, "");
            LLVMBuildCondBr(b, expandInlined, frameLoop, headingInline);

            // Heading line: print the innermost inlined call alone, or fall back to the outer function.
            LLVMPositionBuilderAtEnd(b, headingInline);
            var headHit = CallIn(b, symLookup, sym, symbolBuf, at, baseCtx, LLVMConstInt(_i1, 1, 0));
            var headingWrite = BlockOf(fn, "heading.write");
            LLVMBuildCondBr(b, headHit, headingWrite, headingFallback);
            LLVMPositionBuilderAtEnd(b, headingWrite);
            CallIn(b, symAppend, writer, sym, symbolBuf, at, baseCtx, LLVMConstInt(_i1, 1, 0));
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            LLVMPositionBuilderAtEnd(b, headingFallback);
            CallIn(b, symLookup, sym, symbolBuf, at, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i1, 0, 0));
            LLVMBuildBr(b, plain);

            // Frame line: print each inlined call innermost first, separated by "\r\n   at ", then the outer function.
            LLVMPositionBuilderAtEnd(b, frameLoop);
            var k = LLVMBuildPhi(b, _i32, "k");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, k, inlined), frameStep, frameOuter);
            LLVMPositionBuilderAtEnd(b, frameStep);
            var curCtx = LLVMBuildAdd(b, baseCtx, k, "");
            var stepHit = CallIn(b, symLookup, sym, symbolBuf, at, curCtx, LLVMConstInt(_i1, 1, 0));
            LLVMBuildCondBr(b, stepHit, frameHit, frameNext);
            LLVMPositionBuilderAtEnd(b, frameHit);
            CallIn(b, symAppend, writer, sym, symbolBuf, at, curCtx, LLVMConstInt(_i1, 1, 0));
            WriteFaultText(b, write, writer, scratch, "\r\n" + FaultFrame);
            LLVMBuildBr(b, frameNext);
            LLVMPositionBuilderAtEnd(b, frameNext);
            var kNext = LLVMBuildAdd(b, k, LLVMConstInt(_i32, 1, 0), "");
            LLVMBuildBr(b, frameLoop);
            LLVMAddIncoming(k, [LLVMConstInt(_i32, 0, 0), kNext], [inlineBranch, frameNext], 2);

            LLVMPositionBuilderAtEnd(b, frameOuter);
            CallIn(b, symLookup, sym, symbolBuf, at, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i1, 0, 0));
            LLVMBuildBr(b, plain);

            LLVMPositionBuilderAtEnd(b, plain);
            CallIn(b, symAppend, writer, sym, symbolBuf, at, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i1, 0, 0));
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));

            LLVMPositionBuilderAtEnd(b, fail);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return symPlace;
    }

    /// <summary>
    /// __nc_fault_place(writer, sym, address, isReturn, expandInlined): an address of a fault's report (FaultReport) written to
    /// writer: named from its module's PDB when available (FaultSymPlace), else the file name of the image it is in and "+0x" its
    /// offset in the image ("app.exe+0x1A2B"), or "0x" and the address alone (sixteen digits) outside every image.
    /// </summary>
    (IntPtr Function, IntPtr Type) FaultPlace((IntPtr Function, IntPtr Type) hex, (IntPtr Function, IntPtr Type) write,
        (IntPtr Function, IntPtr Type) symPlace)
    {
        var place = RuntimeFunction(FaultPlaceName, _void, [_ptr, _ptr, _i64, _i1, _i1]);
        var fn = place.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var lookup = BlockOf(fn, "lookup");
            var raw = BlockOf(fn, "raw");
            var trySym = BlockOf(fn, "try.sym");
            var callSym = BlockOf(fn, "call.sym");
            var named = BlockOf(fn, "named");
            var scan = BlockOf(fn, "scan");
            var test = BlockOf(fn, "test");
            var copy = BlockOf(fn, "copy");
            var copying = BlockOf(fn, "copying");
            var unit = BlockOf(fn, "unit");
            var copied = BlockOf(fn, "copied");
            var done = BlockOf(fn, "done");
            var writer = LLVMGetParam(fn, 0);
            var sym = LLVMGetParam(fn, 1);
            var address = LLVMGetParam(fn, 2);
            var isReturn = LLVMGetParam(fn, 3);
            var expandInlined = LLVMGetParam(fn, 4);
            LLVMPositionBuilderAtEnd(b, entry);
            var path = LLVMBuildAlloca(b, LLVMArrayType2(_i16, FaultPathUnits), "path");
            var imageBase = LLVMBuildAlloca(b, _ptr, "base");
            var output = LLVMBuildAlloca(b, LLVMArrayType2(_i8, FaultPlaceMost), "out");
            var at = LLVMBuildAlloca(b, _i32, "at");
            var image = CallIn(b, Import("RtlPcToFileHeader"), Address(b, address), imageBase);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, image, ""), raw, lookup);
            LLVMPositionBuilderAtEnd(b, lookup);
            var length = CallIn(b, Import("GetModuleFileNameW"), image, path, LLVMConstInt(_i32, FaultPathUnits, 0));
            LLVMBuildCondBr(b, LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, length, LLVMConstInt(_i32, 0, 0)),
                Compare(b, LlvmIntPredicate.UGE, length, LLVMConstInt(_i32, FaultPathUnits, 0)), ""), raw, trySym);

            LLVMPositionBuilderAtEnd(b, trySym);
            var disabled = Compare(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _i32, At(b, sym, 0), ""), LLVMConstInt(_i32, 2, 0));
            LLVMBuildCondBr(b, disabled, named, callSym);
            LLVMPositionBuilderAtEnd(b, callSym);
            var resolved = CallIn(b, symPlace, writer, sym, address, image, path, length, isReturn, expandInlined);
            LLVMBuildCondBr(b, resolved, done, named);

            LLVMPositionBuilderAtEnd(b, raw);
            StoreText(b, output, "0x");
            CallIn(b, hex, At(b, output, 2), address, LLVMConstInt(_i32, 16, 0));
            CallIn(b, write, writer, output, LLVMConstInt(_i32, 18, 0));
            LLVMBuildBr(b, done);

            // The file name: from after the path's last separator ('\' or '/'), found from its end.
            LLVMPositionBuilderAtEnd(b, named);
            LLVMBuildStore(b, length, at);
            LLVMBuildBr(b, scan);
            LLVMPositionBuilderAtEnd(b, scan);
            var start = LLVMBuildLoad2(b, _i32, at, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, start, LLVMConstInt(_i32, 0, 0)), copy, test);
            LLVMPositionBuilderAtEnd(b, test);
            var before = LLVMBuildSub(b, start, LLVMConstInt(_i32, 1, 0), "");
            var previous = LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i16, path, [LLVMBuildZExt(b, before, _i64, "")], 1, ""), "");
            LLVMBuildStore(b, before, at);
            LLVMBuildCondBr(b, LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, previous, LLVMConstInt(_i16, '\\', 0)),
                Compare(b, LlvmIntPredicate.EQ, previous, LLVMConstInt(_i16, '/', 0)), ""), copy, scan);

            // Its units as bytes, ASCII as it is and any other unit "?", FaultNameMost of them at most.
            LLVMPositionBuilderAtEnd(b, copy);
            var most = LLVMBuildAdd(b, start, LLVMConstInt(_i32, FaultNameMost, 0), "");
            var end = LLVMBuildSelect(b, Compare(b, LlvmIntPredicate.ULT, length, most), length, most, "");
            LLVMBuildStore(b, start, at);
            LLVMBuildBr(b, copying);
            LLVMPositionBuilderAtEnd(b, copying);
            var k = LLVMBuildLoad2(b, _i32, at, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, k, end), unit, copied);
            LLVMPositionBuilderAtEnd(b, unit);
            var u = LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i16, path, [LLVMBuildZExt(b, k, _i64, "")], 1, ""), "");
            var ascii = LLVMBuildSelect(b, Compare(b, LlvmIntPredicate.ULT, u, LLVMConstInt(_i16, 128, 0)), LLVMBuildTrunc(b, u, _i8, ""), LLVMConstInt(_i8, '?', 0), "");
            LLVMBuildStore(b, ascii, LLVMBuildGEP2(b, _i8, output, [LLVMBuildZExt(b, LLVMBuildSub(b, k, start, ""), _i64, "")], 1, ""));
            LLVMBuildStore(b, LLVMBuildAdd(b, k, LLVMConstInt(_i32, 1, 0), ""), at);
            LLVMBuildBr(b, copying);

            // Then "+0x" and the offset, as many digits as it has.
            LLVMPositionBuilderAtEnd(b, copied);
            var name = LLVMBuildSub(b, end, start, "");
            var tail = LLVMBuildGEP2(b, _i8, output, [LLVMBuildZExt(b, name, _i64, "")], 1, "");
            StoreText(b, tail, "+0x");
            var digits = CallIn(b, hex, At(b, tail, 3), LLVMBuildSub(b, address, Integer(b, image), ""), LLVMConstInt(_i32, 0, 0));
            CallIn(b, write, writer, output, LLVMBuildAdd(b, LLVMBuildAdd(b, name, LLVMConstInt(_i32, 3, 0), ""), digits, ""));
            LLVMBuildBr(b, done);

            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return place;
    }

    /// <summary>
    /// __nc_fault_hex(out, value, digits): a value in hexadecimal digits, upper case, written at out: as many as digits says,
    /// or with digits 0 as many as it has, at least one, as .NET's "X" format writes it. Returns the digits written.
    /// </summary>
    (IntPtr Function, IntPtr Type) FaultHex()
    {
        var hex = RuntimeFunction(FaultHexName, _i32, [_ptr, _i64, _i32]);
        var fn = hex.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var count = BlockOf(fn, "count");
            var write = BlockOf(fn, "write");
            var loop = BlockOf(fn, "loop");
            var digit = BlockOf(fn, "digit");
            var end = BlockOf(fn, "end");
            var output = LLVMGetParam(fn, 0);
            var value = LLVMGetParam(fn, 1);
            var digits = LLVMGetParam(fn, 2);
            LLVMPositionBuilderAtEnd(b, entry);
            var shifted = LLVMBuildLShr(b, value, Bytes(4), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, digits, LLVMConstInt(_i32, 0, 0)), write, count);
            // The digits it has: one, and one more for each four bits left above them.
            LLVMPositionBuilderAtEnd(b, count);
            var n = LLVMBuildPhi(b, _i32, "n");
            var rest = LLVMBuildPhi(b, _i64, "rest");
            var more = LLVMBuildAdd(b, n, LLVMConstInt(_i32, 1, 0), "");
            var restMore = LLVMBuildLShr(b, rest, Bytes(4), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, rest, Bytes(0)), count, write);
            LLVMAddIncoming(n, [LLVMConstInt(_i32, 1, 0), more], [entry, count], 2);
            LLVMAddIncoming(rest, [shifted, restMore], [entry, count], 2);
            LLVMPositionBuilderAtEnd(b, write);
            var total = LLVMBuildPhi(b, _i32, "total");
            LLVMAddIncoming(total, [digits, n], [entry, count], 2);
            LLVMBuildBr(b, loop);
            // From the last digit back, four bits each.
            LLVMPositionBuilderAtEnd(b, loop);
            var i = LLVMBuildPhi(b, _i32, "i");
            var left = LLVMBuildPhi(b, _i64, "left");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, i, LLVMConstInt(_i32, 0, 0)), end, digit);
            LLVMPositionBuilderAtEnd(b, digit);
            var previous = LLVMBuildSub(b, i, LLVMConstInt(_i32, 1, 0), "");
            var nibble = LLVMBuildTrunc(b, LLVMBuildAnd(b, left, Bytes(15), ""), _i8, "");
            var character = LLVMBuildSelect(b, Compare(b, LlvmIntPredicate.ULT, nibble, LLVMConstInt(_i8, 10, 0)),
                LLVMBuildAdd(b, nibble, LLVMConstInt(_i8, '0', 0), ""), LLVMBuildAdd(b, nibble, LLVMConstInt(_i8, 'A' - 10, 0), ""), "");
            LLVMBuildStore(b, character, LLVMBuildGEP2(b, _i8, output, [LLVMBuildZExt(b, previous, _i64, "")], 1, ""));
            var leftMore = LLVMBuildLShr(b, left, Bytes(4), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(i, [total, previous], [write, digit], 2);
            LLVMAddIncoming(left, [value, leftMore], [write, digit], 2);
            LLVMPositionBuilderAtEnd(b, end);
            LLVMBuildRet(b, total);
        }
        finally { LLVMDisposeBuilder(b); }
        return hex;
    }

    /// <summary>
    /// Constant bytes stored at a pointer, eight at a time and the rest by four, two and one, unaligned: the bytes are the
    /// stores' own operands, no constant of the module's, so that nothing is copied (no memcpy, which ntdll's is) and nothing is
    /// left of them where their function goes. Returns their count.
    /// </summary>
    int StoreBytes(IntPtr b, IntPtr at, byte[] bytes)
    {
        for (int k = 0; k < bytes.Length;)
        {
            var size = bytes.Length - k >= 8 ? 8 : bytes.Length - k >= 4 ? 4 : bytes.Length - k >= 2 ? 2 : 1;
            ulong chunk = 0;
            for (int i = size - 1; i >= 0; i--) chunk = chunk << 8 | bytes[k + i];
            var type = size switch { 8 => _i64, 4 => _i32, 2 => _i16, _ => _i8 };
            LLVMSetAlignment(LLVMBuildStore(b, LLVMConstInt(type, chunk, 0), At(b, at, k)), 1);
            k += size;
        }
        return bytes.Length;
    }

    /// <summary>An ASCII text stored at a pointer (StoreBytes); returns its length.</summary>
    int StoreText(IntPtr b, IntPtr at, string text) => StoreBytes(b, at, System.Text.Encoding.ASCII.GetBytes(text));

    /// <summary>LLVMOpcode's invoke.</summary>
    const int InvokeOpcode = 5;

    /// <summary>
    /// After optimization (Backend.Run): the entry's call that makes FaultFilter the process's filter (InstallFaultFilter), and
    /// the filter, removed where no function of the module invokes anything any more, so that nothing of it can be unwound
    /// through: the optimizer makes an invoke of what cannot raise a call and drops the pads it reached, as in a program that
    /// returns 42, which so imports only ExitProcess, as the answer to TO-DO "Modularize Native Execution Testing"'s question
    /// has every executable do that needs nothing else. Unoptimized, and before a split into parts that are optimized apart
    /// (Backend.EmitObjects), the invokes are all there and the call stays. The report's functions go with the filter
    /// (FaultReport, FaultPlace, FaultHex), and whatever the optimizer made of them, by their names' prefix, each once nothing
    /// calls it, so that none of their imports is left.
    /// </summary>
    /// <returns>Whether the filter or conversion went, and so the module wants what only its functions called removed (Backend.Run).</returns>
    public static bool DropUnneededFaultFilter(IntPtr llvmModule, bool keepFilter = false)
    {
        // The conversion of faults goes with the filter, by the same rule (FaultVectored, InstallFaultConversion): its install and
        // uninstall, called where the image starts and ends, and then its handler, throw function and helpers, by their prefix. The
        // conversion's own functions are no reason to keep it, nor what only they reach (ReachesInvoke). A client image keeps the
        // process filter for the core's DLL (keepFilter), while dropping its own conversion when nothing of its own invokes.
        IntPtr[] dropped = keepFilter
            ? [LLVMGetNamedFunction(llvmModule, FaultInstallName), LLVMGetNamedFunction(llvmModule, FaultUninstallName)]
            : [LLVMGetNamedFunction(llvmModule, FaultFilterName), LLVMGetNamedFunction(llvmModule, FaultInstallName),
                LLVMGetNamedFunction(llvmModule, FaultUninstallName)];
        if (dropped.All(f => f == IntPtr.Zero) || ReachesInvoke(llvmModule)) return false;
        foreach (var function in dropped.Where(f => f != IntPtr.Zero))
        {
            for (var use = LLVMGetFirstUse(function); use != IntPtr.Zero; use = LLVMGetFirstUse(function))
                LLVMInstructionEraseFromParent(LLVMGetUser(use));
            LLVMDeleteFunction(function);
        }
        for (var deleted = true; deleted;)
        {
            deleted = false;
            for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero;)
            {
                var next = LLVMGetNextFunction(f);
                if (LLVMIsDeclaration(f) == 0 && LLVMGetFirstUse(f) == IntPtr.Zero && NameOf(f).StartsWith(FaultPrefix, StringComparison.Ordinal))
                {
                    LLVMDeleteFunction(f);
                    deleted = true;
                }
                f = next;
            }
        }
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero;)
        {
            var next = LLVMGetNextGlobal(g);
            if (LLVMIsDeclaration(g) == 0 && LLVMGetFirstUse(g) == IntPtr.Zero && NameOf(g).StartsWith(FaultPrefix, StringComparison.Ordinal)) LLVMDeleteGlobal(g);
            g = next;
        }
        return true;
    }

    /// <summary>
    /// Whether a function with a personality that invokes something is reached from what the loader and other images see of the
    /// module (its functions and variables neither internal nor private), by the functions, variables and constants that code and
    /// initializers name, not through the filter's and the conversion's own (FaultPrefix): what only those reach, the constructor
    /// of the class the conversion raises included, is no reason to keep them (DropUnneededFaultFilter).
    /// </summary>
    static bool ReachesInvoke(IntPtr llvmModule)
    {
        var seen = new HashSet<IntPtr>();
        var pending = new Stack<IntPtr>();
        // Constants only, globals among them: no block, argument, inline assembly or metadata, whose operands are none of these.
        void Reach(IntPtr value)
        {
            if (value == IntPtr.Zero || LLVMIsAConstant(value) == IntPtr.Zero || !seen.Add(value)) return;
            if (LLVMIsAGlobalValue(value) == IntPtr.Zero || !NameOf(value).StartsWith(FaultPrefix, StringComparison.Ordinal)) pending.Push(value);
        }
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            if (LLVMIsDeclaration(f) == 0 && LLVMGetLinkage(f) is not (LlvmLinkage.Internal or LlvmLinkage.Private)) Reach(f);
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero; g = LLVMGetNextGlobal(g))
            if (LLVMIsDeclaration(g) == 0 && LLVMGetLinkage(g) is not (LlvmLinkage.Internal or LlvmLinkage.Private)) Reach(g);
        while (pending.Count > 0)
        {
            var value = pending.Pop();
            if (LLVMIsAFunction(value) == IntPtr.Zero)
            {
                // A variable's initializer, an alias's aliasee, a constant expression's or aggregate's elements.
                for (uint i = 0, n = (uint)LLVMGetNumOperands(value); i < n; i++) Reach(LLVMGetOperand(value, i));
                continue;
            }
            var personality = LLVMHasPersonalityFn(value) != 0;
            for (var block = LLVMGetFirstBasicBlock(value); block != IntPtr.Zero; block = LLVMGetNextBasicBlock(block))
                for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
                {
                    if (personality && LLVMGetInstructionOpcode(instruction) == InvokeOpcode) return true;
                    for (uint i = 0, n = (uint)LLVMGetNumOperands(instruction); i < n; i++) Reach(LLVMGetOperand(instruction, i));
                }
        }
        return false;
    }

    // ----- Faults converted into the module's failures (Documents/architecture/access-violation-v1-draft.md, sections 5.1, 5.2 and 5.10) -----

    const string FaultInstallName = "__nc_fault_install", FaultUninstallName = "__nc_fault_uninstall", FaultVectoredName = "__nc_fault_vectored",
        FaultThrowName = "__nc_fault_throw", FaultMarkName = "__nc_fault_mark", FaultHandleName = "__nc_fault_handle";

    /// <summary>
    /// The routine of the module's assembly that a converted fault resumes at (FaultVectored; X64.cs' FaultEntry), defined there and
    /// not by the IR: the backend adds that assembly where the module keeps the handler (Backend.Run, EmitObjects).
    /// </summary>
    public const string FaultEntryName = "__nc_fault_entry";

    /// <summary>
    /// Where the image converts faults (FaultsConvert), and something of this image can be unwound through (it has the SEH
    /// personality; each DLL installs its own handler in __nc_core_start, __nc_library_start or DllMain): the image's vectored
    /// exception handler (FaultVectored), installed first in the process's list as the image starts, before any initializer runs,
    /// by __nc_fault_install: a program at its entry, the core's DLL as __nc_core_start runs, a library's as __nc_library_start
    /// does, a DLL as DllMain attaches; a DLL removes it as DllMain detaches, after $detach, before its code is unloaded
    /// (__nc_fault_uninstall). Each image converts the faults of its own code only, into its own module's classes, with its own
    /// handler, entry routine, throw function and mark (ImageOwn); after optimization DropUnneededFaultFilter drops them where no
    /// function of the module invokes anything.
    /// </summary>
    void InstallFaultConversion(BackendOptions options)
    {
        if (!FaultsConvert || !_usesWindowsPersonality) return;
        void CallAt((IntPtr Function, IntPtr Type) callee, IntPtr before)
        {
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                LLVMPositionBuilderBefore(b, before);
                CallIn(b, callee, []);
            }
            finally { LLVMDisposeBuilder(b); }
        }
        // The blocks the starts were made with (Images.cs' EmitCoreStart and EmitLibraryStart: entry, run, done, the function kept,
        // since ExportImage may name it again; EmitDllEntry: entry, attach, detach, thread, done).
        IntPtr Block(IntPtr function, int index)
        {
            var block = LLVMGetEntryBasicBlock(function);
            for (int i = 0; i < index; i++) block = LLVMGetNextBasicBlock(block);
            return block;
        }
        if (module.EntryPoint is not null) CallAt(FaultInstall(), LLVMGetFirstInstruction(LLVMGetEntryBasicBlock(LLVMGetNamedFunction(llvmModule, options.EntrySymbol))));
        else if (options.Dll)
        {
            var entry = LLVMGetNamedFunction(llvmModule, options.EntrySymbol);
            CallAt(FaultInstall(), LLVMGetFirstInstruction(Block(entry, 1)));
            CallAt(FaultUninstall(), LLVMGetBasicBlockTerminator(Block(entry, 2)));
        }
        else if (_image is BackendImage.Core or BackendImage.Library && _imageStart != IntPtr.Zero) CallAt(FaultInstall(), LLVMGetFirstInstruction(Block(_imageStart, 1)));
    }

    IntPtr _faultMark, _faultHandle;

    /// <summary>
    /// __nc_fault_mark, a thread-local byte: 1 while a fault's exception is made on the thread, from the handler's redirect to
    /// FaultThrow's raise, and from the start of the process's filter (FaultFilter), so that a fault then ends the process as
    /// before (the draft's 5.2, item 2). The image's TLS directory is made for it where the module has none.
    /// </summary>
    IntPtr FaultMark()
    {
        if (_faultMark != IntPtr.Zero) return _faultMark;
        if (_tlsIndex == IntPtr.Zero) EmitTlsDirectory();
        _faultMark = LLVMAddGlobal(llvmModule, _i8, FaultMarkName);
        LLVMSetLinkage(_faultMark, LlvmLinkage.Internal);
        LLVMSetInitializer(_faultMark, LLVMConstInt(_i8, 0, 0));
        LLVMSetThreadLocal(_faultMark, 1);
        return _faultMark;
    }

    /// <summary>__nc_fault_handle: what AddVectoredExceptionHandler gave, which a DLL's detach removes (FaultUninstall).</summary>
    IntPtr FaultHandle()
    {
        if (_faultHandle != IntPtr.Zero) return _faultHandle;
        _faultHandle = LLVMAddGlobal(llvmModule, _ptr, FaultHandleName);
        LLVMSetLinkage(_faultHandle, LlvmLinkage.Internal);
        LLVMSetInitializer(_faultHandle, LLVMConstNull(_ptr));
        return _faultHandle;
    }

    /// <summary>__nc_fault_install(): FaultVectored made the first of the process's vectored handlers, its handle kept. Not inlined, so that DropUnneededFaultFilter finds its calls.</summary>
    (IntPtr Function, IntPtr Type) FaultInstall()
    {
        var install = RuntimeFunction(FaultInstallName, _void, []);
        LLVMAddAttributeAtIndex(install.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(install.Function, "entry"));
            LLVMBuildStore(b, CallIn(b, Import("AddVectoredExceptionHandler"), LLVMConstInt(_i32, 1, 0), FaultVectored()), FaultHandle());
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return install;
    }

    /// <summary>__nc_fault_uninstall(): the handler FaultInstall installed removed, where it was. Not inlined.</summary>
    (IntPtr Function, IntPtr Type) FaultUninstall()
    {
        var uninstall = RuntimeFunction(FaultUninstallName, _void, []);
        LLVMAddAttributeAtIndex(uninstall.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(uninstall.Function, "entry");
            var remove = BlockOf(uninstall.Function, "remove");
            var done = BlockOf(uninstall.Function, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var handle = LLVMBuildLoad2(b, _ptr, FaultHandle(), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, handle, ""), done, remove);
            LLVMPositionBuilderAtEnd(b, remove);
            CallIn(b, Import("RemoveVectoredExceptionHandler"), handle);
            LLVMBuildStore(b, LLVMConstNull(_ptr), FaultHandle());
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return uninstall;
    }

    /// <summary>
    /// The x64 CONTEXT and ARM64_NT_CONTEXT sizes and register offsets that fault conversion reads and writes (winnt.h),
    /// and the access violation code.
    /// </summary>
    const int ContextSize = 0x4D0, ContextRax = 0x78, ContextRcx = 0x80, ContextRdx = 0x88, ContextRsp = 0x98, ContextR8 = 0xB8, ContextR9 = 0xC0,
        ContextR10 = 0xC8, ContextR11 = 0xD0, ContextRip = 0xF8;
    const int Arm64ContextSize = 0x390, Arm64ContextX0 = 0x08, Arm64ContextX1 = 0x10, Arm64ContextX2 = 0x18, Arm64ContextX3 = 0x20,
        Arm64ContextX9 = 0x50, Arm64ContextX10 = 0x58, Arm64ContextLr = 0xF8, Arm64ContextSp = 0x100, Arm64ContextPc = 0x108;
    const int X86ContextSize = 0x2CC, X86ContextEdi = 0x9C, X86ContextEsi = 0xA0, X86ContextEdx = 0xA8, X86ContextEcx = 0xAC,
        X86ContextEax = 0xB0, X86ContextEbp = 0xB4, X86ContextEip = 0xB8, X86ContextEsp = 0xC4;
    const uint AccessViolationCode = 0xC0000005;

    /// <summary>The failures a fault converts into, as FaultVectored passes them to FaultThrow (R9).</summary>
    const int FaultNullReference = 0, FaultAccessViolation = 1;

    /// <summary>
    /// __nc_fault_vectored(pointers), the image's vectored exception handler (the draft's 5.1 and 5.2), which Windows calls first, for
    /// every exception of the process: an access violation (and no other code) with its two parameters, while no fault's exception
    /// is made on the thread (FaultMark), of a failure the module names a class for (below 64 KB NullReference, else AccessViolation),
    /// is converted where it is (a) at an instruction of this image's code (FaultInCode), (b) in ntdll's memcpy, memmove, memset,
    /// strlen or wcslen (FaultRoutine) called from this image's code, one virtual unwind up (RtlLookupFunctionEntry and RtlVirtualUnwind
    /// on a copy of the context; a routine without unwind data has its return address at the stack pointer), or (c) an execution at
    /// the data address, a call through a bad pointer, whose return address at the stack pointer is in this image's code. It then
    /// redirects the thread and returns EXCEPTION_CONTINUE_EXECUTION: the context resumes at __nc_fault_entry (X64.cs), its stack
    /// pointer the frame's (the faulting one's, or in (b) and (c) the caller's) less 128, aligned to 16, with RCX the fault's code
    /// address, RDX its data address, R8 the access, R9 the failure, R10 the address the unwinding goes on from (the faulting
    /// instruction, or the caller's return address), R11 that frame's stack pointer and RAX FaultThrow's address; in (b) the
    /// nonvolatile registers as the virtual unwind gives them. Anything else goes on as before (EXCEPTION_CONTINUE_SEARCH). It
    /// allocates nothing, calls only those two routines and RtlPcToFileHeader, and writes nothing to the stack but its own frame.
    /// </summary>
    IntPtr FaultVectored()
    {
        var existing = LLVMGetNamedFunction(llvmModule, FaultVectoredName);
        if (existing != IntPtr.Zero) return existing;
        var vectored = RuntimeFunction(FaultVectoredName, _i32, [_ptr]);
        var fn = vectored.Function;
        if (_isX86) LLVMSetFunctionCallConv(fn, X86StdCall);
        var inCode = FaultInCode();
        var routine = FaultRoutine();
        var throwing = FaultThrow();
        var entryRoutine = LLVMGetNamedFunction(llvmModule, FaultEntryName);
        if (entryRoutine == IntPtr.Zero) entryRoutine = LLVMAddFunction(llvmModule, FaultEntryName, LLVMFunctionType(_void, [], 0, 0));
        bool convertsNull = module.Failures.ContainsKey(Failure.NullReference), convertsOther = module.Failures.ContainsKey(Failure.AccessViolation);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            IntPtr Block(string name) => BlockOf(fn, name);
            var entry = Block("entry");
            var parameters = Block("parameters");
            var unmarked = Block("unmarked");
            var classify = Block("classify");
            var own = Block("own");
            var call = Block("call");
            var called = Block("called");
            var library = Block("library");
            var unwind = Block("unwind");
            var virtualUnwind = Block("virtual");
            var leafUnwind = Block("leaf");
            var unwound = Block("unwound");
            var copyBack = Block("copyback");
            var redirect = Block("redirect");
            var search = Block("search");
            IntPtr Load(IntPtr type, IntPtr at, int offset) => LLVMBuildLoad2(b, type, At(b, at, offset), "");
            void Store(IntPtr value, IntPtr at, int offset) => LLVMBuildStore(b, value, At(b, at, offset));
            IntPtr Int(ulong value) => LLVMConstInt(_i64, value, 0);
            IntPtr Pointer(IntPtr address) => LLVMBuildIntToPtr(b, address, _ptr, "");

            LLVMPositionBuilderAtEnd(b, entry);
            var ctxSize = _isX86 ? X86ContextSize : _isArm64 ? Arm64ContextSize : ContextSize;
            var ctxPc = _isX86 ? X86ContextEip : _isArm64 ? Arm64ContextPc : ContextRip;
            var ctxSp = _isX86 ? X86ContextEsp : _isArm64 ? Arm64ContextSp : ContextRsp;
            var copy = LLVMBuildAlloca(b, LLVMArrayType2(_i8, (ulong)ctxSize), "context");
            LLVMSetAlignment(copy, 16);
            var imageBase = LLVMBuildAlloca(b, _i64, "base");
            var handlerData = LLVMBuildAlloca(b, _ptr, "handler");
            var establisher = LLVMBuildAlloca(b, _i64, "establisher");
            var pointers = LLVMGetParam(fn, 0);
            var record = LLVMBuildLoad2(b, _ptr, pointers, "");                       // EXCEPTION_POINTERS.ExceptionRecord
            var contextRecord = Load(_ptr, pointers, _ptrSize);                        // EXCEPTION_POINTERS.ContextRecord
            var code = LLVMBuildLoad2(b, _i32, record, "");                           // ExceptionRecord.ExceptionCode
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, code, LLVMConstInt(_i32, AccessViolationCode, 0)), parameters, search);
            LLVMPositionBuilderAtEnd(b, parameters);
            var count = Load(_i32, record, _isX86 ? 16 : 24);                          // ExceptionRecord.NumberParameters
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.UGE, count, LLVMConstInt(_i32, 2, 0)), unmarked, search);
            LLVMPositionBuilderAtEnd(b, unmarked);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, LLVMBuildLoad2(b, _i8, FaultMark(), ""), LLVMConstInt(_i8, 0, 0)), classify, search);
            LLVMPositionBuilderAtEnd(b, classify);
            var access = LoadAddr64(b, record, _isX86 ? 20 : 32);                      // ExceptionInformation[0]: 0 read, 1 write, 8 execution
            var data = LoadAddr64(b, record, _isX86 ? 24 : 40);                        // ExceptionInformation[1]: the data address
            var rip = LoadAddr64(b, contextRecord, ctxPc);
            var rsp = LoadAddr64(b, contextRecord, ctxSp);
            var low = Compare(b, LlvmIntPredicate.ULT, data, Int(0x10000));
            var failure = LLVMBuildSelect(b, low, LLVMConstInt(_i64, FaultNullReference, 0), LLVMConstInt(_i64, FaultAccessViolation, 0), "");
            var converts = LLVMBuildSelect(b, low, LLVMConstInt(_i1, convertsNull ? 1UL : 0, 0), LLVMConstInt(_i1, convertsOther ? 1UL : 0, 0), "");
            LLVMBuildCondBr(b, converts, own, search);
            // (a) an instruction of this image's code.
            LLVMPositionBuilderAtEnd(b, own);
            LLVMBuildCondBr(b, CallIn(b, inCode, rip), redirect, call);
            // (c) a call through a bad pointer: an execution at the data address (return address in Lr on ARM64, at [Rsp/Esp] on x64/x86).
            LLVMPositionBuilderAtEnd(b, call);
            var execution = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.EQ, access, Int(8)), Compare(b, LlvmIntPredicate.EQ, data, rip), "");
            LLVMBuildCondBr(b, execution, called, library);
            LLVMPositionBuilderAtEnd(b, called);
            var returnAddress = _isArm64 ? Load(_i64, contextRecord, Arm64ContextLr) : LoadAddr64(b, Pointer(rsp), 0);
            var callerFrame = _isArm64 ? rsp : LLVMBuildAdd(b, rsp, Int((ulong)_ptrSize), "");
            LLVMBuildCondBr(b, CallIn(b, inCode, returnAddress), redirect, search);
            // (b) a system routine that LLVM calls for the program, called from this image's code.
            LLVMPositionBuilderAtEnd(b, library);
            var start = CallIn(b, routine, rip);
            var copying = LLVMConstInt(_i1, 0, 0);
            foreach (var name in FaultRoutines)
                copying = LLVMBuildOr(b, copying, Compare(b, LlvmIntPredicate.EQ, start, LLVMBuildPtrToInt(b, LLVMBuildLoad2(b, _ptr, ImportSlot(name), ""), _i64, "")), "");
            copying = LLVMBuildAnd(b, copying, Compare(b, LlvmIntPredicate.NE, start, Int(0)), "");
            LLVMBuildCondBr(b, copying, unwind, search);
            LLVMPositionBuilderAtEnd(b, unwind);
            CopyContext(b, copy, contextRecord);
            if (_isX86)
            {
                // Win32 x86 ntdll memcpy/memmove/memset/strlen/wcslen: try leaf return at [esp], else EBP frame [ebp+4].
                var leafRet = LoadAddr64(b, Pointer(rsp), 0);
                LLVMBuildCondBr(b, CallIn(b, inCode, leafRet), leafUnwind, virtualUnwind);
                LLVMPositionBuilderAtEnd(b, leafUnwind);
                Store(LLVMBuildTrunc(b, leafRet, _i32, ""), copy, X86ContextEip);
                Store(LLVMBuildTrunc(b, LLVMBuildAdd(b, rsp, Int(4), ""), _i32, ""), copy, X86ContextEsp);
                LLVMBuildBr(b, unwound);
                LLVMPositionBuilderAtEnd(b, virtualUnwind);
                var ebp = LoadAddr64(b, copy, X86ContextEbp);
                var ebpOk = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.NE, ebp, Int(0)),
                    Compare(b, LlvmIntPredicate.EQ, LLVMBuildAnd(b, ebp, Int(3), ""), Int(0)), "");
                var ebpFrame = Block("ebp.frame");
                LLVMBuildCondBr(b, ebpOk, ebpFrame, search);
                LLVMPositionBuilderAtEnd(b, ebpFrame);
                Store(Load(_i32, Pointer(ebp), 4), copy, X86ContextEip);
                Store(LLVMBuildTrunc(b, LLVMBuildAdd(b, ebp, Int(8), ""), _i32, ""), copy, X86ContextEsp);
                Store(Load(_i32, Pointer(ebp), 0), copy, X86ContextEbp);
                LLVMBuildBr(b, unwound);
            }
            else
            {
                var function = CallIn(b, Import("RtlLookupFunctionEntry"), rip, imageBase, LLVMConstNull(_ptr));
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, function, ""), leafUnwind, virtualUnwind);
                LLVMPositionBuilderAtEnd(b, virtualUnwind);
                CallIn(b, Import("RtlVirtualUnwind"), LLVMConstInt(_i32, 0, 0) /* UNW_FLAG_NHANDLER */, LLVMBuildLoad2(b, _i64, imageBase, ""), rip, function, copy,
                    handlerData, establisher, LLVMConstNull(_ptr));
                LLVMBuildBr(b, unwound);
                LLVMPositionBuilderAtEnd(b, leafUnwind);
                if (_isArm64)
                {
                    Store(Load(_i64, copy, Arm64ContextLr), copy, Arm64ContextPc);
                }
                else
                {
                    Store(LLVMBuildLoad2(b, _i64, Pointer(rsp), ""), copy, ContextRip);
                    Store(LLVMBuildAdd(b, rsp, Int(8), ""), copy, ContextRsp);
                }
                LLVMBuildBr(b, unwound);
            }
            LLVMPositionBuilderAtEnd(b, unwound);
            var callerRip = LoadAddr64(b, copy, ctxPc);
            var callerRsp = LoadAddr64(b, copy, ctxSp);
            LLVMBuildCondBr(b, CallIn(b, inCode, callerRip), copyBack, search);
            LLVMPositionBuilderAtEnd(b, copyBack);
            CopyContext(b, contextRecord, copy);
            LLVMBuildBr(b, redirect);
            // The redirect: the thread resumes at the entry routine, which raises the failure from the frame.
            LLVMPositionBuilderAtEnd(b, redirect);
            var resume = LLVMBuildPhi(b, _i64, "resume");
            LLVMAddIncoming(resume, [rip, returnAddress, callerRip], [own, called, copyBack], 3);
            var frame = LLVMBuildPhi(b, _i64, "frame");
            LLVMAddIncoming(frame, [rsp, callerFrame, callerRsp], [own, called, copyBack], 3);
            LLVMBuildStore(b, LLVMConstInt(_i8, 1, 0), FaultMark());
            if (_isX86)
            {
                Store(LLVMBuildTrunc(b, rip, _i32, ""), contextRecord, X86ContextEcx);
                Store(LLVMBuildTrunc(b, data, _i32, ""), contextRecord, X86ContextEdx);
                Store(LLVMBuildTrunc(b, access, _i32, ""), contextRecord, X86ContextEsi);
                Store(LLVMBuildTrunc(b, failure, _i32, ""), contextRecord, X86ContextEdi);
                Store(LLVMBuildPtrToInt(b, throwing, _i32, ""), contextRecord, X86ContextEax);
                Store(LLVMBuildTrunc(b, LLVMBuildAnd(b, LLVMBuildSub(b, frame, Int(128), ""), Int(unchecked((ulong)-16L)), ""), _i32, ""), contextRecord, X86ContextEsp);
                Store(LLVMBuildPtrToInt(b, entryRoutine, _i32, ""), contextRecord, X86ContextEip);
            }
            else if (_isArm64)
            {
                // Save the full unwound ARM64_NT_CONTEXT on the faulting thread's stack for __nc_fault_entry's .seh_context.
                Store(resume, contextRecord, Arm64ContextPc);
                Store(frame, contextRecord, Arm64ContextSp);
                var savedCtx = LLVMBuildAnd(b, LLVMBuildSub(b, frame, Int(128 + 0x3A0), ""), Int(unchecked((ulong)-16L)), "");
                CopyContext(b, Pointer(savedCtx), contextRecord);
                Store(rip, contextRecord, Arm64ContextX0);
                Store(data, contextRecord, Arm64ContextX1);
                Store(access, contextRecord, Arm64ContextX2);
                Store(failure, contextRecord, Arm64ContextX3);
                Store(LLVMBuildPtrToInt(b, throwing, _i64, ""), contextRecord, Arm64ContextX9);
                Store(resume, contextRecord, Arm64ContextX10);
                Store(savedCtx, contextRecord, Arm64ContextSp);
                Store(LLVMBuildPtrToInt(b, entryRoutine, _i64, ""), contextRecord, Arm64ContextPc);
            }
            else
            {
                Store(rip, contextRecord, ContextRcx);
                Store(data, contextRecord, ContextRdx);
                Store(access, contextRecord, ContextR8);
                Store(failure, contextRecord, ContextR9);
                Store(resume, contextRecord, ContextR10);
                Store(frame, contextRecord, ContextR11);
                Store(LLVMBuildPtrToInt(b, throwing, _i64, ""), contextRecord, ContextRax);
                Store(LLVMBuildAnd(b, LLVMBuildSub(b, frame, Int(128), ""), Int(unchecked((ulong)-16L)), ""), contextRecord, ContextRsp);
                Store(LLVMBuildPtrToInt(b, entryRoutine, _i64, ""), contextRecord, ContextRip);
            }
            LLVMBuildRet(b, LLVMConstInt(_i32, unchecked((ulong)-1L), 1));             // EXCEPTION_CONTINUE_EXECUTION
            LLVMPositionBuilderAtEnd(b, search);
            LLVMBuildRet(b, LLVMConstInt(_i32, 0, 0));                                  // EXCEPTION_CONTINUE_SEARCH
        }
        finally { LLVMDisposeBuilder(b); }
        return fn;
    }

    /// <summary>The system routines a converted fault may be in (the draft's 5.2, item 3 (b)): those LLVM calls for the program's copies and counts, which the image imports from ntdll.</summary>
    static readonly string[] FaultRoutines = ["memcpy", "memmove", "memset", "strlen", "wcslen"];

    /// <summary>The import table's slot of an ntdll routine (__imp_ name), which the linker fills with the routine's address.</summary>
    IntPtr ImportSlot(string name)
    {
        var slotName = _isX86 ? "\x01__imp__" + name : "__imp_" + name;
        var slot = LLVMGetNamedGlobal(llvmModule, slotName);
        return slot != IntPtr.Zero ? slot : LLVMAddGlobal(llvmModule, _ptr, slotName);
    }

    /// <summary>A CONTEXT's bytes copied word by word, volatile, so that LLVM calls no memcpy for it (FaultVectored).</summary>
    void CopyContext(IntPtr b, IntPtr to, IntPtr from)
    {
        var size = _isX86 ? X86ContextSize : _isArm64 ? Arm64ContextSize : ContextSize;
        var step = _isX86 ? 4 : 8;
        var wordType = _isX86 ? _i32 : _i64;
        for (int offset = 0; offset < size; offset += step)
        {
            var word = LLVMBuildLoad2(b, wordType, At(b, from, offset), "");
            LLVMSetVolatile(word, 1);
            LLVMSetVolatile(LLVMBuildStore(b, word, At(b, to, offset)), 1);
        }
    }

    /// <summary>
    /// __nc_fault_in_code(address): whether an address is in an executable section of this image, read from its section headers at
    /// __ImageBase (the draft's 5.2, item 3).
    /// </summary>
    (IntPtr Function, IntPtr Type) FaultInCode()
    {
        var inCode = RuntimeFunction("__nc_fault_in_code", _i1, [_i64]);
        var fn = inCode.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "section");
            var next = BlockOf(fn, "next");
            var yes = BlockOf(fn, "yes");
            var no = BlockOf(fn, "no");
            LLVMPositionBuilderAtEnd(b, entry);
            var image = ImageBase();
            var rva = LLVMBuildSub(b, LLVMGetParam(fn, 0), LLVMBuildPtrToInt(b, image, _i64, ""), "");
            var headers = LLVMBuildGEP2(b, _i8, image, [LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, image, 0x3C), ""), _i64, "")], 1, "");   // e_lfanew
            var sections = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i16, At(b, headers, 6), ""), _i64, "");                                       // NumberOfSections
            var optional = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i16, At(b, headers, 20), ""), _i64, "");                                      // SizeOfOptionalHeader
            var first = LLVMBuildGEP2(b, _i8, headers, [LLVMBuildAdd(b, optional, LLVMConstInt(_i64, 24, 0), "")], 1, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var k = LLVMBuildPhi(b, _i64, "k");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, k, sections), body, no);
            LLVMPositionBuilderAtEnd(b, body);
            var header = LLVMBuildGEP2(b, _i8, first, [LLVMBuildMul(b, k, LLVMConstInt(_i64, 40, 0), "")], 1, "");
            var size = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, header, 8), ""), _i64, "");                                            // VirtualSize
            var address = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, header, 12), ""), _i64, "");                                        // VirtualAddress
            var characteristics = LLVMBuildLoad2(b, _i32, At(b, header, 36), "");
            var executable = Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, characteristics, LLVMConstInt(_i32, 0x20000000, 0), ""), LLVMConstInt(_i32, 0, 0));   // IMAGE_SCN_MEM_EXECUTE
            var within = Compare(b, LlvmIntPredicate.ULT, LLVMBuildSub(b, rva, address, ""), size);
            LLVMBuildCondBr(b, LLVMBuildAnd(b, executable, within, ""), yes, next);
            LLVMPositionBuilderAtEnd(b, next);
            var following = LLVMBuildAdd(b, k, LLVMConstInt(_i64, 1, 0), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(k, [LLVMConstInt(_i64, 0, 0), following], [entry, next], 2);
            LLVMPositionBuilderAtEnd(b, yes);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return inCode;
    }

    /// <summary>
    /// __nc_fault_routine(address): the start of the function an address is in, 0 where it finds none: by its unwind data's start
    /// (RtlLookupFunctionEntry), or for a routine without unwind data by the nearest of its image's exports at or below it
    /// (RtlPcToFileHeader, the export directory's functions), as the draft's 5.2, item 3 (b) finds ntdll's routines.
    /// </summary>
    (IntPtr Function, IntPtr Type) FaultRoutine()
    {
        var routine = RuntimeFunction("__nc_fault_routine", _i64, [_i64]);
        var fn = routine.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var withData = BlockOf(fn, "unwind.data");
            var leaf = BlockOf(fn, "leaf");
            var exports = BlockOf(fn, "exports");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "export");
            var done = BlockOf(fn, "done");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entry);
            var imageBase = LLVMBuildAlloca(b, _iptr, "base");
            var address = LLVMGetParam(fn, 0);
            if (_isX86)
            {
                LLVMBuildBr(b, leaf);
                LLVMPositionBuilderAtEnd(b, withData);
                LLVMBuildRet(b, LLVMConstInt(_i64, 0, 0));
            }
            else
            {
                var function = CallIn(b, Import("RtlLookupFunctionEntry"), address, imageBase, LLVMConstNull(_ptr));
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, function, ""), leaf, withData);
                LLVMPositionBuilderAtEnd(b, withData);
                LLVMBuildRet(b, LLVMBuildAdd(b, LLVMBuildLoad2(b, _i64, imageBase, ""), LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, function, ""), _i64, ""), ""));   // BeginAddress
            }
            LLVMPositionBuilderAtEnd(b, leaf);
            var image = CallIn(b, Import("RtlPcToFileHeader"), LLVMBuildIntToPtr(b, address, _ptr, ""), imageBase);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, image, ""), none, exports);
            LLVMPositionBuilderAtEnd(b, exports);
            var headers = LLVMBuildGEP2(b, _i8, image, [LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, image, 0x3C), ""), _i64, "")], 1, "");
            var directoryRva = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, headers, _isX86 ? 0x78 : 0x88), ""), _i64, "");      // the export directory (PE32 / PE32+)
            var directory = LLVMBuildGEP2(b, _i8, image, [directoryRva], 1, "");
            var count = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, directory, 0x14), ""), _i64, "");        // NumberOfFunctions
            var functions = LLVMBuildGEP2(b, _i8, image, [LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, At(b, directory, 0x1C), ""), _i64, "")], 1, "");   // AddressOfFunctions
            var rva = LLVMBuildSub(b, address, LLVMBuildPtrToInt(b, image, _i64, ""), "");
            var hasDirectory = Compare(b, LlvmIntPredicate.NE, directoryRva, LLVMConstInt(_i64, 0, 0));
            var counted = LLVMBuildSelect(b, hasDirectory, count, LLVMConstInt(_i64, 0, 0), "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var k = LLVMBuildPhi(b, _i64, "k");
            var best = LLVMBuildPhi(b, _i64, "best");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, k, counted), body, done);
            LLVMPositionBuilderAtEnd(b, body);
            var exported = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, LLVMBuildGEP2(b, _i32, functions, [k], 1, ""), ""), _i64, "");
            var nearer = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.ULE, exported, rva), Compare(b, LlvmIntPredicate.UGT, exported, best), "");
            var kept = LLVMBuildSelect(b, nearer, exported, best, "");
            var following = LLVMBuildAdd(b, k, LLVMConstInt(_i64, 1, 0), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(k, [LLVMConstInt(_i64, 0, 0), following], [exports, body], 2);
            LLVMAddIncoming(best, [LLVMConstInt(_i64, 0, 0), kept], [exports, body], 2);
            LLVMPositionBuilderAtEnd(b, done);
            var found = Compare(b, LlvmIntPredicate.NE, best, LLVMConstInt(_i64, 0, 0));
            LLVMBuildRet(b, LLVMBuildSelect(b, found, LLVMBuildAdd(b, LLVMBuildPtrToInt(b, image, _i64, ""), best, ""), LLVMConstInt(_i64, 0, 0), ""));
            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, LLVMConstInt(_i64, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return routine;
    }

    /// <summary>
    /// __nc_fault_throw(code, data, access, failure), which __nc_fault_entry calls on the faulting thread (the draft's 6.2): the failure's
    /// class allocated outside any region, as a failure's helper allocates it (FailureHelper), its fault constructor run with the
    /// addresses and the access, or its plain one; the thread's mark cleared (FaultMark), also where the constructor raises, whose
    /// call is an invoke with a cleanup that clears it; and the object raised as throw raises it. Never inlined; it never returns.
    /// </summary>
    IntPtr FaultThrow()
    {
        var existing = LLVMGetNamedFunction(llvmModule, FaultThrowName);
        if (existing != IntPtr.Zero) return existing;
        var throwing = RuntimeFunction(FaultThrowName, _void, [_ptr, _ptr, _i32, _i32]);
        var fn = throwing.Function;
        LLVMAddAttributeAtIndex(fn, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        LLVMSetPersonalityFn(fn, WindowsPersonality());
        var outer = _f;
        var outerBuilder = _builder;
        var outerFma = _inFmaVersion;
        _f = new FunctionState(fn, outer?.Hnir ?? module.Functions[0]) { Name = FaultThrowName };
        _builder = LLVMCreateBuilderInContext(context);
        _inFmaVersion = false;
        try
        {
            var entry = NewBlock("entry");
            var raise = NewBlock("raise");
            var clear = NewBlock("clear");
            MoveTo(entry);
            var argument = LLVMBuildAlloca(_builder, _iptr, "raise.argument");
            var failures = new List<(int Value, FailureClass Thrown)>();
            if (module.Failures.TryGetValue(Failure.NullReference, out var nullReference)) failures.Add((FaultNullReference, nullReference));
            if (module.Failures.TryGetValue(Failure.AccessViolation, out var accessViolation)) failures.Add((FaultAccessViolation, accessViolation));
            var made = new List<(IntPtr Value, IntPtr Block)>();
            var blocks = failures.Select(f => NewBlock("make." + f.Value)).ToList();
            var choice = LLVMBuildSwitch(_builder, LLVMGetParam(fn, 3), blocks[0], (uint)failures.Count);
            for (int i = 0; i < failures.Count; i++)
            {
                LLVMAddCase(choice, LLVMConstInt(_i32, (ulong)failures[i].Value, 0), blocks[i]);
                MoveTo(blocks[i]);
                var thrown = failures[i].Thrown;
                var instance = Allocate(_classes[thrown.Class], inRegion: false);
                var constructor = _functions[thrown.FaultConstructor ?? thrown.Constructor];
                IntPtr[] arguments = thrown.FaultConstructor is null ? [instance] : [instance, LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2)];
                LLVMBuildInvoke2(_builder, constructor.Type, constructor.Value, arguments, (uint)arguments.Length, raise, clear, "");
                made.Add((instance, LLVMGetInsertBlock(_builder)));
            }
            MoveTo(raise);
            var exception = LLVMBuildPhi(_builder, _ptr, "exception");
            LLVMAddIncoming(exception, [.. made.Select(m => m.Value)], [.. made.Select(m => m.Block)], (uint)made.Count);
            LLVMBuildStore(_builder, LLVMConstInt(_i8, 0, 0), FaultMark());
            LLVMBuildStore(_builder, LLVMBuildPtrToInt(_builder, exception, _iptr, ""), argument);
            _raises = true;
            CallIn(_builder, Import("RaiseException"),
                LLVMConstInt(_i32, Backend.ExceptionCode, 0), LLVMConstInt(_i32, 1, 0), LLVMConstInt(_i32, 1, 0), argument);
            LLVMBuildUnreachable(_builder);
            MoveTo(clear);
            var cleanup = LLVMBuildCleanupPad(_builder, _none, [], 0, "");
            LLVMBuildStore(_builder, LLVMConstInt(_i8, 0, 0), FaultMark());
            LLVMBuildCleanupRet(_builder, cleanup, IntPtr.Zero);
        }
        finally
        {
            LLVMDisposeBuilder(_builder);
            _builder = outerBuilder;
            _f = outer!;
            _inFmaVersion = outerFma;
        }
        return fn;
    }

    IntPtr _pathBuffer;

    /// <summary>
    /// The executable's path (Assembly.Location, TO-DO "M9: Reflection and Attributes"): GetModuleFileNameW of the
    /// process's module into a buffer of the longest path Windows has (one thread natively), then a new string of it.
    /// </summary>
    IntPtr ModulePath()
    {
        EnsureRuntime();
        const int longest = 32768;
        if (_pathBuffer == IntPtr.Zero)
        {
            var bufferType = LLVMArrayType2(_i16, longest);
            _pathBuffer = LLVMAddGlobal(llvmModule, bufferType, "__nc_module_path");
            LLVMSetLinkage(_pathBuffer, LlvmLinkage.Internal);
            LLVMSetInitializer(_pathBuffer, LLVMConstNull(bufferType));
        }
        var length = CallImport("GetModuleFileNameW", LLVMConstNull(_ptr), _pathBuffer, LLVMConstInt(_i32, longest, 0));
        var result = EmitCall(_stringNew.Type, _stringNew.Function, [length], mayThrow: false);
        LLVMBuildMemCpy(_builder, At(result, 16), 2, _pathBuffer, 2, LLVMBuildMul(_builder, LLVMBuildZExt(_builder, length, _i64, ""), LLVMConstInt(_i64, 2, 0), ""));
        return result;
    }
}
