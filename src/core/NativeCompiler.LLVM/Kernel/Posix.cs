// The POSIX / Darwin runtime kernel (Documents/architecture/macos-target-v1-draft.md, section 6): OS primitives
// from libSystem for Mach-O targets (arm64-apple-macosx and x86_64-apple-macosx), keeping Windows.cs unchanged.
// Covers heap allocation (with an intrusive 32-byte doubly-linked registry when regions are active so RegionFree
// scans live heap objects without Windows HeapWalk), virtual memory (mmap/mprotect/munmap), locks (os_unfair_lock),
// thread identity/sleep/stack bounds, UTF-16 stderr output, system values (clock_gettime, sysconf, task_info,
// _NSGetExecutablePath), and signal-based default fault reports (sigaction + sigaltstack + backtrace + dladdr).
using System.Text;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    // POSIX / Darwin / Linux <sys/mman.h> constants.
    const int PosixProtNone = 0x00;
    const int PosixProtReadWrite = 0x03; // PROT_READ | PROT_WRITE
    const int DarwinMapPrivateAnon = 0x1002; // MAP_PRIVATE (0x0002) | MAP_ANON (0x1000)
    const int LinuxMapPrivateAnon = 0x0022;  // MAP_PRIVATE (0x0002) | MAP_ANONYMOUS (0x0020)

    // Darwin & Linux <time.h> and <unistd.h> constants.
    const int DarwinClockMonotonic = 6;
    const int LinuxClockMonotonic = 1;
    const int DarwinScNprocessorsOnln = 58;
    const int LinuxScNprocessorsOnln = 84;
    const int LinuxScPagesize = 30;

    // Linux futex syscall numbers and ops (x86_64 = 202, aarch64 = 98).
    const ulong LinuxSysFutexX64 = 202;
    const ulong LinuxSysFutexArm64 = 98;
    const ulong LinuxFutexWaitPrivate = 128;
    const ulong LinuxFutexWakePrivate = 129;

    // Darwin <mach/task_info.h>: MACH_TASK_BASIC_INFO = 20, count = 12 natural_t (48 bytes), resident_size at +8.
    const int DarwinMachTaskBasicInfo = 20;
    const int DarwinMachTaskBasicInfoCount = 12;

    // Signal constants (64-bit Darwin and Linux x86_64/aarch64).
    const int PosixSigIll = 4;
    const int PosixSigFpe = 8;
    const int DarwinSigBus = 10;
    const int LinuxSigBus = 7;
    const int PosixSigSegv = 11;
    const int DarwinSaOnStack = 0x0001;
    const int DarwinSaResetHand = 0x0004;
    const int DarwinSaSigInfo = 0x0040;
    const int LinuxSaSigInfo = 0x00000004;
    const int LinuxSaOnStack = 0x08000000;
    const int LinuxSaResetHand = unchecked((int)0x80000000);
    const int PosixAltStackSize = 65536;

    // 32-byte 16-byte-aligned intrusive header placed before process-heap allocations on POSIX when UsesRegions:
    // { ptr prev (0), ptr next (8), i64 size (16), i64 magic (24) }.
    const ulong PosixHeapHeaderSize = 32;
    const ulong PosixHeapMagic = 0x4E43504845415000UL; // "NCPHEAP\0"

    IntPtr _posixArgc, _posixArgv, _posixEnvp;
    IntPtr _posixHeapHead, _posixHeapLock;
    IntPtr _posixFaultLock, _posixAltStack;
    bool _hasTry;
    bool ShouldConvertFaults => FaultsConvert && _hasTry;
    IntPtr _posixTlsKey;
    (IntPtr Function, IntPtr Type) _posixHeapAlloc, _posixHeapRealloc, _posixHeapFree;
    (IntPtr Function, IntPtr Type) _posixWriteUtf16Stderr, _posixTickCount, _posixModulePath;
    (IntPtr Function, IntPtr Type) _posixFaultHandler, _posixRegisterThread, _posixThreadDestructor;
    (IntPtr Function, IntPtr Type) _linuxLock, _linuxUnlock;

    /// <summary>Declares a POSIX / Darwin libSystem function with its exact C ABI signature.</summary>
    (IntPtr Function, IntPtr Type) PosixImport(string name)
    {
        if (_imports.TryGetValue(name, out var cached)) return cached;
        var type = name switch
        {
            "write" => LLVMFunctionType(_i64, [_i32, _ptr, _i64], 3, 0),
            "read" => LLVMFunctionType(_i64, [_i32, _ptr, _i64], 3, 0),
            "open" => LLVMFunctionType(_i32, [_ptr, _i32], 2, 1),
            "close" => LLVMFunctionType(_i32, [_i32], 1, 0),
            "readlink" => LLVMFunctionType(_i64, [_ptr, _ptr, _i64], 3, 0),
            "syscall" => LLVMFunctionType(_i64, [_i64], 1, 1),
            "gettid" => LLVMFunctionType(_i32, [], 0, 0),
            "abort" => LLVMFunctionType(_void, [], 0, 0),
            "_exit" => LLVMFunctionType(_void, [_i32], 1, 0),
            "calloc" => LLVMFunctionType(_ptr, [_i64, _i64], 2, 0),
            "malloc" => LLVMFunctionType(_ptr, [_i64], 1, 0),
            "free" => LLVMFunctionType(_void, [_ptr], 1, 0),
            "realloc" => LLVMFunctionType(_ptr, [_ptr, _i64], 2, 0),
            "getenv" => LLVMFunctionType(_ptr, [_ptr], 1, 0),
            "mmap" => LLVMFunctionType(_ptr, [_ptr, _i64, _i32, _i32, _i32, _i64], 6, 0),
            "mprotect" => LLVMFunctionType(_i32, [_ptr, _i64, _i32], 3, 0),
            "munmap" => LLVMFunctionType(_i32, [_ptr, _i64], 2, 0),
            "nanosleep" => LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0),
            "clock_gettime" => LLVMFunctionType(_i32, [_i32, _ptr], 2, 0),
            "sysconf" => LLVMFunctionType(_i64, [_i32], 1, 0),
            "pthread_self" => LLVMFunctionType(_ptr, [], 0, 0),
            "pthread_threadid_np" => LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0),
            "pthread_get_stackaddr_np" => LLVMFunctionType(_ptr, [_ptr], 1, 0),
            "pthread_get_stacksize_np" => LLVMFunctionType(_i64, [_ptr], 1, 0),
            "pthread_getattr_np" => LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0),
            "pthread_attr_getstack" => LLVMFunctionType(_i32, [_ptr, _ptr, _ptr], 3, 0),
            "pthread_attr_destroy" => LLVMFunctionType(_i32, [_ptr], 1, 0),
            "pthread_key_create" => LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0),
            "pthread_setspecific" => LLVMFunctionType(_i32, [_i64, _ptr], 2, 0),
            "os_unfair_lock_lock" => LLVMFunctionType(_void, [_ptr], 1, 0),
            "os_unfair_lock_unlock" => LLVMFunctionType(_void, [_ptr], 1, 0),
            "task_info" => LLVMFunctionType(_i32, [_i32, _i32, _ptr, _ptr], 4, 0),
            "_NSGetExecutablePath" => LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0),
            "sigaction" => LLVMFunctionType(_i32, [_i32, _ptr, _ptr], 3, 0),
            "sigaltstack" => LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0),
            "backtrace" => LLVMFunctionType(_i32, [_ptr, _i32], 2, 0),
            "dladdr" => LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0),
            "raise" => LLVMFunctionType(_i32, [_i32], 1, 0),
            "__cxa_atexit" => LLVMFunctionType(_i32, [_ptr, _ptr, _ptr], 3, 0),
            "_Unwind_RaiseException" => LLVMFunctionType(_i32, [_ptr], 1, 0),
            "_Unwind_Resume" => LLVMFunctionType(_void, [_ptr], 1, 0),
            "_Unwind_GetLanguageSpecificData" => LLVMFunctionType(_ptr, [_ptr], 1, 0),
            "_Unwind_GetRegionStart" => LLVMFunctionType(_i64, [_ptr], 1, 0),
            "_Unwind_GetIP" => LLVMFunctionType(_i64, [_ptr], 1, 0),
            "_Unwind_GetCFA" => LLVMFunctionType(_i64, [_ptr], 1, 0),
            "_Unwind_SetGR" => LLVMFunctionType(_void, [_ptr, _i32, _i64], 3, 0),
            "_Unwind_SetIP" => LLVMFunctionType(_void, [_ptr, _i64], 2, 0),
            _ => throw new InvalidOperationException($"Unknown POSIX import '{name}'."),
        };
        var declared = LLVMGetNamedFunction(llvmModule, name);
        var import = (declared != IntPtr.Zero ? declared : LLVMAddFunction(llvmModule, name, type), type);
        _imports[name] = import;
        return import;
    }

    /// <summary>Stores main(argc, argv, envp) into internal kernel globals on Mach-O executables.</summary>
    void StorePosixEntryArgs(IntPtr b, IntPtr fn)
    {
        _posixArgc = RuntimeGlobal("__nc_posix_argc", _i32, LLVMConstInt(_i32, 0, 0));
        _posixArgv = RuntimeGlobal("__nc_posix_argv", _ptr, LLVMConstNull(_ptr));
        _posixEnvp = RuntimeGlobal("__nc_posix_envp", _ptr, LLVMConstNull(_ptr));
        LLVMBuildStore(b, LLVMGetParam(fn, 0), _posixArgc);
        LLVMBuildStore(b, LLVMGetParam(fn, 1), _posixArgv);
        LLVMBuildStore(b, LLVMGetParam(fn, 2), _posixEnvp);
    }

    // -------------------------------------------------------------------------
    // OS-abstracted heap primitives (plain malloc/calloc/realloc/free when
    // !UsesRegions; 32-byte intrusive doubly-linked list when UsesRegions on
    // Mach-O so RegionFree scans heap objects without Windows HeapWalk).
    // -------------------------------------------------------------------------

    IntPtr PosixHeapHead => _posixHeapHead != IntPtr.Zero ? _posixHeapHead
        : _posixHeapHead = RuntimeGlobal("__nc_posix_heap_head", _ptr, LLVMConstNull(_ptr));

    IntPtr PosixHeapLock => _posixHeapLock != IntPtr.Zero ? _posixHeapLock
        : _posixHeapLock = RuntimeGlobal("__nc_posix_heap_lock", _i32, LLVMConstInt(_i32, 0, 0));

    /// <summary>
    /// Calls an OS runtime function on <paramref name="b"/>: when <paramref name="b"/> is the active function builder
    /// (<c>_builder</c>), routes through <see cref="EmitCall"/> so Windows SEH funclet operand bundles are preserved
    /// inside <c>finally</c>/<c>catch</c> funclets; otherwise emits a direct call inside a standalone helper.
    /// </summary>
    IntPtr CallOs(IntPtr b, (IntPtr Function, IntPtr Type) callee, params IntPtr[] arguments) =>
        b == _builder && _f is not null
            ? EmitCall(callee.Type, callee.Function, arguments, mayThrow: false)
            : CallIn(b, callee, arguments);

    IntPtr WinSize(IntPtr b, IntPtr size) => _isX86 ? LLVMBuildTrunc(b, size, _i32, "") : size;

    IntPtr OsHeapAllocZero(IntPtr b, IntPtr size)
    {
        if (!_isPosix)
            return CallOs(b, Import("HeapAlloc"), CallOs(b, Import("GetProcessHeap")), LLVMConstInt(_i32, 8 /* HEAP_ZERO_MEMORY */, 0), WinSize(b, size));
        if (UsesRegions) return CallOs(b, PosixHeapAlloc(), size, LLVMConstInt(_i1, 1, 0));
        return CallOs(b, PosixImport("calloc"), LLVMConstInt(_i64, 1, 0), size);
    }

    IntPtr OsHeapAlloc(IntPtr b, IntPtr size)
    {
        if (!_isPosix)
            return CallOs(b, Import("HeapAlloc"), CallOs(b, Import("GetProcessHeap")), LLVMConstInt(_i32, 0, 0), WinSize(b, size));
        if (UsesRegions) return CallOs(b, PosixHeapAlloc(), size, LLVMConstInt(_i1, 0, 0));
        return CallOs(b, PosixImport("malloc"), size);
    }

    IntPtr OsHeapReAllocZero(IntPtr b, IntPtr ptr, IntPtr oldSize, IntPtr newSize)
    {
        if (!_isPosix)
            return CallOs(b, Import("HeapReAlloc"), CallOs(b, Import("GetProcessHeap")), LLVMConstInt(_i32, 8 /* HEAP_ZERO_MEMORY */, 0), ptr, WinSize(b, newSize));
        if (UsesRegions) return CallOs(b, PosixHeapRealloc(), ptr, oldSize, newSize);
        return CallOs(b, PosixPlainReallocZero(), ptr, oldSize, newSize);
    }

    void OsHeapFree(IntPtr b, IntPtr ptr)
    {
        if (!_isPosix)
        {
            CallOs(b, Import("HeapFree"), CallOs(b, Import("GetProcessHeap")), LLVMConstInt(_i32, 0, 0), ptr);
            return;
        }
        if (UsesRegions) CallOs(b, PosixHeapFree(), ptr);
        else CallOs(b, PosixImport("free"), ptr);
    }

    /// <summary>Untracked POSIX realloc that zeroes any grown tail [oldSize, newSize), matching HeapReAlloc(HEAP_ZERO_MEMORY).</summary>
    (IntPtr Function, IntPtr Type) PosixPlainReallocZero()
    {
        if (_posixHeapRealloc.Function != IntPtr.Zero) return _posixHeapRealloc;
        _posixHeapRealloc = RuntimeFunction("__nc_posix_realloc_zero", _ptr, [_ptr, _i64, _i64]);
        var fn = _posixHeapRealloc.Function;
        var (p, oldSize, newSize) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var ok = BlockOf(fn, "ok");
            var zero = BlockOf(fn, "zero");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var q = CallIn(b, PosixImport("realloc"), p, newSize);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, q, ""), done, ok);
            LLVMPositionBuilderAtEnd(b, ok);
            var grew = LLVMBuildICmp(b, LlvmIntPredicate.UGT, newSize, oldSize, "");
            LLVMBuildCondBr(b, grew, zero, done);
            LLVMPositionBuilderAtEnd(b, zero);
            var tail = LLVMBuildGEP2(b, _i8, q, [oldSize], 1, "");
            var extra = LLVMBuildSub(b, newSize, oldSize, "");
            LLVMBuildMemSet(b, tail, LLVMConstInt(_i8, 0, 0), extra, 1);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, q);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixHeapRealloc;
    }

    /// <summary>Tracked POSIX heap allocation with a 32-byte intrusive doubly-linked header for RegionFree escape scanning.</summary>
    (IntPtr Function, IntPtr Type) PosixHeapAlloc()
    {
        if (_posixHeapAlloc.Function != IntPtr.Zero) return _posixHeapAlloc;
        _posixHeapAlloc = RuntimeFunction("__nc_posix_heap_alloc", _ptr, [_i64, _i1]);
        var fn = _posixHeapAlloc.Function;
        var (size, zeroed) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var doZero = BlockOf(fn, "zeroed");
            var doRaw = BlockOf(fn, "raw");
            var allocated = BlockOf(fn, "allocated");
            var fail = BlockOf(fn, "fail");
            var link = BlockOf(fn, "link");
            var linkHead = BlockOf(fn, "link.head");
            var linkDone = BlockOf(fn, "link.done");
            LLVMPositionBuilderAtEnd(b, entry);
            var total = LLVMBuildAdd(b, size, Bytes(PosixHeapHeaderSize), "");
            LLVMBuildCondBr(b, zeroed, doZero, doRaw);
            LLVMPositionBuilderAtEnd(b, doZero);
            var zptr = CallIn(b, PosixImport("calloc"), Bytes(1), total);
            LLVMBuildBr(b, allocated);
            LLVMPositionBuilderAtEnd(b, doRaw);
            var mptr = CallIn(b, PosixImport("malloc"), total);
            LLVMBuildBr(b, allocated);
            LLVMPositionBuilderAtEnd(b, allocated);
            var raw = LLVMBuildPhi(b, _ptr, "raw");
            LLVMAddIncoming(raw, [zptr, mptr], [doZero, doRaw], 2);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, raw, ""), fail, link);
            LLVMPositionBuilderAtEnd(b, fail);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
            LLVMPositionBuilderAtEnd(b, link);
            SetWord(b, raw, 0, LLVMConstNull(_ptr));
            SetWord(b, raw, 16, size);
            SetWord(b, raw, 24, Bytes(PosixHeapMagic));
            PosixLock(b, PosixHeapLock);
            var head = LLVMBuildLoad2(b, _ptr, PosixHeapHead, "");
            SetWord(b, raw, 8, head);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, head, ""), linkDone, linkHead);
            LLVMPositionBuilderAtEnd(b, linkHead);
            SetWord(b, head, 0, raw);
            LLVMBuildBr(b, linkDone);
            LLVMPositionBuilderAtEnd(b, linkDone);
            LLVMBuildStore(b, raw, PosixHeapHead);
            PosixUnlock(b, PosixHeapLock);
            LLVMBuildRet(b, Offset(b, raw, Bytes(PosixHeapHeaderSize)));
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixHeapAlloc;
    }

    /// <summary>Tracked POSIX heap realloc: unlinks old node, reallocs + zeroes grown tail, and relinks the new node.</summary>
    (IntPtr Function, IntPtr Type) PosixHeapRealloc()
    {
        if (_posixHeapRealloc.Function != IntPtr.Zero) return _posixHeapRealloc;
        _posixHeapRealloc = RuntimeFunction("__nc_posix_heap_realloc", _ptr, [_ptr, _i64, _i64]);
        var fn = _posixHeapRealloc.Function;
        var (p, oldSize, newSize) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var unlinkPrev = BlockOf(fn, "unlink.prev");
            var unlinkHead = BlockOf(fn, "unlink.head");
            var unlinkNextCheck = BlockOf(fn, "unlink.next.check");
            var unlinkNext = BlockOf(fn, "unlink.next");
            var doRealloc = BlockOf(fn, "do.realloc");
            var fail = BlockOf(fn, "fail");
            var ok = BlockOf(fn, "ok");
            var zero = BlockOf(fn, "zero");
            var relink = BlockOf(fn, "relink");
            var relinkHead = BlockOf(fn, "relink.head");
            var relinkDone = BlockOf(fn, "relink.done");
            LLVMPositionBuilderAtEnd(b, entry);
            var oldRaw = Offset(b, p, LLVMConstInt(_i64, unchecked((ulong)-(long)PosixHeapHeaderSize), 1));
            PosixLock(b, PosixHeapLock);
            var prev = Word(b, oldRaw, 0, _ptr);
            var next = Word(b, oldRaw, 8, _ptr);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, prev, ""), unlinkHead, unlinkPrev);
            LLVMPositionBuilderAtEnd(b, unlinkHead);
            LLVMBuildStore(b, next, PosixHeapHead);
            LLVMBuildBr(b, unlinkNextCheck);
            LLVMPositionBuilderAtEnd(b, unlinkPrev);
            SetWord(b, prev, 8, next);
            LLVMBuildBr(b, unlinkNextCheck);
            LLVMPositionBuilderAtEnd(b, unlinkNextCheck);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, next, ""), doRealloc, unlinkNext);
            LLVMPositionBuilderAtEnd(b, unlinkNext);
            SetWord(b, next, 0, prev);
            LLVMBuildBr(b, doRealloc);
            LLVMPositionBuilderAtEnd(b, doRealloc);
            PosixUnlock(b, PosixHeapLock);
            var newTotal = LLVMBuildAdd(b, newSize, Bytes(PosixHeapHeaderSize), "");
            var newRaw = CallIn(b, PosixImport("realloc"), oldRaw, newTotal);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, newRaw, ""), fail, ok);
            LLVMPositionBuilderAtEnd(b, fail);
            // Re-insert oldRaw on realloc failure so tracking stays consistent.
            PosixLock(b, PosixHeapLock);
            var curHeadFail = LLVMBuildLoad2(b, _ptr, PosixHeapHead, "");
            SetWord(b, oldRaw, 0, LLVMConstNull(_ptr));
            SetWord(b, oldRaw, 8, curHeadFail);
            var failLinkHead = BlockOf(fn, "fail.link.head");
            var failLinkDone = BlockOf(fn, "fail.link.done");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, curHeadFail, ""), failLinkDone, failLinkHead);
            LLVMPositionBuilderAtEnd(b, failLinkHead);
            SetWord(b, curHeadFail, 0, oldRaw);
            LLVMBuildBr(b, failLinkDone);
            LLVMPositionBuilderAtEnd(b, failLinkDone);
            LLVMBuildStore(b, oldRaw, PosixHeapHead);
            PosixUnlock(b, PosixHeapLock);
            LLVMBuildRet(b, LLVMConstNull(_ptr));

            LLVMPositionBuilderAtEnd(b, ok);
            var payload = Offset(b, newRaw, Bytes(PosixHeapHeaderSize));
            var grew = LLVMBuildICmp(b, LlvmIntPredicate.UGT, newSize, oldSize, "");
            LLVMBuildCondBr(b, grew, zero, relink);
            LLVMPositionBuilderAtEnd(b, zero);
            LLVMBuildMemSet(b, Offset(b, payload, oldSize), LLVMConstInt(_i8, 0, 0), LLVMBuildSub(b, newSize, oldSize, ""), 1);
            LLVMBuildBr(b, relink);
            LLVMPositionBuilderAtEnd(b, relink);
            SetWord(b, newRaw, 0, LLVMConstNull(_ptr));
            SetWord(b, newRaw, 16, newSize);
            SetWord(b, newRaw, 24, Bytes(PosixHeapMagic));
            PosixLock(b, PosixHeapLock);
            var head = LLVMBuildLoad2(b, _ptr, PosixHeapHead, "");
            SetWord(b, newRaw, 8, head);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, head, ""), relinkDone, relinkHead);
            LLVMPositionBuilderAtEnd(b, relinkHead);
            SetWord(b, head, 0, newRaw);
            LLVMBuildBr(b, relinkDone);
            LLVMPositionBuilderAtEnd(b, relinkDone);
            LLVMBuildStore(b, newRaw, PosixHeapHead);
            PosixUnlock(b, PosixHeapLock);
            LLVMBuildRet(b, payload);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixHeapRealloc;
    }

    /// <summary>Tracked POSIX heap free: unlinks the 32-byte header node under PosixHeapLock and frees it.</summary>
    (IntPtr Function, IntPtr Type) PosixHeapFree()
    {
        if (_posixHeapFree.Function != IntPtr.Zero) return _posixHeapFree;
        _posixHeapFree = RuntimeFunction("__nc_posix_heap_free", _void, [_ptr]);
        var fn = _posixHeapFree.Function;
        var p = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var body = BlockOf(fn, "body");
            var unlinkHead = BlockOf(fn, "unlink.head");
            var unlinkPrev = BlockOf(fn, "unlink.prev");
            var unlinkNextCheck = BlockOf(fn, "unlink.next.check");
            var unlinkNext = BlockOf(fn, "unlink.next");
            var doFree = BlockOf(fn, "do.free");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), done, body);
            LLVMPositionBuilderAtEnd(b, body);
            var raw = Offset(b, p, LLVMConstInt(_i64, unchecked((ulong)-(long)PosixHeapHeaderSize), 1));
            PosixLock(b, PosixHeapLock);
            var prev = Word(b, raw, 0, _ptr);
            var next = Word(b, raw, 8, _ptr);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, prev, ""), unlinkHead, unlinkPrev);
            LLVMPositionBuilderAtEnd(b, unlinkHead);
            LLVMBuildStore(b, next, PosixHeapHead);
            LLVMBuildBr(b, unlinkNextCheck);
            LLVMPositionBuilderAtEnd(b, unlinkPrev);
            SetWord(b, prev, 8, next);
            LLVMBuildBr(b, unlinkNextCheck);
            LLVMPositionBuilderAtEnd(b, unlinkNextCheck);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, next, ""), doFree, unlinkNext);
            LLVMPositionBuilderAtEnd(b, unlinkNext);
            SetWord(b, next, 0, prev);
            LLVMBuildBr(b, doFree);
            LLVMPositionBuilderAtEnd(b, doFree);
            PosixUnlock(b, PosixHeapLock);
            CallIn(b, PosixImport("free"), raw);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixHeapFree;
    }

    // -------------------------------------------------------------------------
    // OS-abstracted virtual memory, locks, sleep, thread ID, stderr, exit.
    // -------------------------------------------------------------------------

    ulong MapPrivateAnon => _isLinux ? (ulong)LinuxMapPrivateAnon : (ulong)DarwinMapPrivateAnon;

    /// <summary>__nc_linux_lock(lockPtr): 3-state zero-initialized atomic futex mutex (0=free, 1=locked, 2=contended).</summary>
    (IntPtr Function, IntPtr Type) LinuxLock()
    {
        if (_linuxLock.Function != IntPtr.Zero) return _linuxLock;
        _linuxLock = RuntimeFunction("__nc_linux_lock", _void, [_ptr]);
        var fn = _linuxLock.Function;
        var lockPtr = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var slow = BlockOf(fn, "slow");
            var markContended = BlockOf(fn, "mark.contended");
            var doWait = BlockOf(fn, "wait");
            var tryAgain = BlockOf(fn, "try.again");
            var done = BlockOf(fn, "done");

            LLVMPositionBuilderAtEnd(b, entry);
            var fast = LLVMBuildAtomicCmpXchg(b, lockPtr, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 1, 0),
                LlvmAtomicOrdering.Acquire, LlvmAtomicOrdering.Monotonic, 0);
            var fastPrev = LLVMBuildExtractValue(b, fast, 0, "prev");
            var fastOk = LLVMBuildExtractValue(b, fast, 1, "ok");
            LLVMBuildCondBr(b, fastOk, done, slow);

            LLVMPositionBuilderAtEnd(b, slow);
            var c = LLVMBuildPhi(b, _i32, "c");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, c, LLVMConstInt(_i32, 2, 0)), doWait, markContended);

            LLVMPositionBuilderAtEnd(b, markContended);
            var promoted = LLVMBuildAtomicCmpXchg(b, lockPtr, LLVMConstInt(_i32, 1, 0), LLVMConstInt(_i32, 2, 0),
                LlvmAtomicOrdering.Monotonic, LlvmAtomicOrdering.Monotonic, 0);
            LLVMBuildCondBr(b, LLVMBuildExtractValue(b, promoted, 1, "promoted"), doWait, tryAgain);

            LLVMPositionBuilderAtEnd(b, doWait);
            var sysFutex = _isArm64 ? LinuxSysFutexArm64 : LinuxSysFutexX64;
            CallIn(b, PosixImport("syscall"), Bytes(sysFutex), lockPtr, Bytes(LinuxFutexWaitPrivate),
                Bytes(2), LLVMConstNull(_ptr), LLVMConstNull(_ptr), Bytes(0));
            LLVMBuildBr(b, tryAgain);

            LLVMPositionBuilderAtEnd(b, tryAgain);
            var retry = LLVMBuildAtomicCmpXchg(b, lockPtr, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 2, 0),
                LlvmAtomicOrdering.Acquire, LlvmAtomicOrdering.Monotonic, 0);
            var retryPrev = LLVMBuildExtractValue(b, retry, 0, "retry.prev");
            var retryOk = LLVMBuildExtractValue(b, retry, 1, "retry.ok");
            LLVMBuildCondBr(b, retryOk, done, slow);
            LLVMAddIncoming(c, [fastPrev, retryPrev], [entry, tryAgain], 2);

            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _linuxLock;
    }

    /// <summary>__nc_linux_unlock(lockPtr): releases a 3-state futex mutex and wakes one waiter if contended.</summary>
    (IntPtr Function, IntPtr Type) LinuxUnlock()
    {
        if (_linuxUnlock.Function != IntPtr.Zero) return _linuxUnlock;
        _linuxUnlock = RuntimeFunction("__nc_linux_unlock", _void, [_ptr]);
        var fn = _linuxUnlock.Function;
        var lockPtr = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var wake = BlockOf(fn, "wake");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var prev = LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Xchg, lockPtr, LLVMConstInt(_i32, 0, 0),
                LlvmAtomicOrdering.Release, 0);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, prev, LLVMConstInt(_i32, 2, 0)), wake, done);
            LLVMPositionBuilderAtEnd(b, wake);
            var sysFutex = _isArm64 ? LinuxSysFutexArm64 : LinuxSysFutexX64;
            CallIn(b, PosixImport("syscall"), Bytes(sysFutex), lockPtr, Bytes(LinuxFutexWakePrivate),
                Bytes(1), LLVMConstNull(_ptr), LLVMConstNull(_ptr), Bytes(0));
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _linuxUnlock;
    }

    void PosixLock(IntPtr b, IntPtr lockPtr)
    {
        if (_isLinux) CallIn(b, LinuxLock(), lockPtr);
        else CallIn(b, PosixImport("os_unfair_lock_lock"), lockPtr);
    }

    void PosixUnlock(IntPtr b, IntPtr lockPtr)
    {
        if (_isLinux) CallIn(b, LinuxUnlock(), lockPtr);
        else CallIn(b, PosixImport("os_unfair_lock_unlock"), lockPtr);
    }

    IntPtr OsVirtualReserve(IntPtr b, IntPtr size)
    {
        if (!_isPosix)
            return CallIn(b, Import("VirtualAlloc"), LLVMConstNull(_ptr), WinSize(b, size),
                LLVMConstInt(_i32, 0x2000 /* MEM_RESERVE */, 0), LLVMConstInt(_i32, 1 /* PAGE_NOACCESS */, 0));
        var mapped = CallIn(b, PosixImport("mmap"), LLVMConstNull(_ptr), size,
            LLVMConstInt(_i32, PosixProtNone, 0), LLVMConstInt(_i32, MapPrivateAnon, 0),
            LLVMConstInt(_i32, unchecked((ulong)-1), 1), Bytes(0));
        var failed = Compare(b, LlvmIntPredicate.EQ, Integer(b, mapped), Bytes(ulong.MaxValue));
        return LLVMBuildSelect(b, failed, LLVMConstNull(_ptr), mapped, "");
    }

    IntPtr OsVirtualCommit(IntPtr b, IntPtr addr, IntPtr size)
    {
        if (!_isPosix)
            return CallIn(b, Import("VirtualAlloc"), addr, WinSize(b, size),
                LLVMConstInt(_i32, 0x1000 /* MEM_COMMIT */, 0), LLVMConstInt(_i32, 4 /* PAGE_READWRITE */, 0));
        var rc = CallIn(b, PosixImport("mprotect"), addr, size, LLVMConstInt(_i32, PosixProtReadWrite, 0));
        var ok = Compare(b, LlvmIntPredicate.EQ, rc, LLVMConstInt(_i32, 0, 0));
        return LLVMBuildSelect(b, ok, addr, LLVMConstNull(_ptr), "");
    }

    IntPtr OsVirtualAllocReadWrite(IntPtr b, IntPtr size)
    {
        if (!_isPosix)
            return CallIn(b, Import("VirtualAlloc"), LLVMConstNull(_ptr), WinSize(b, size),
                LLVMConstInt(_i32, 0x3000 /* MEM_COMMIT | MEM_RESERVE */, 0), LLVMConstInt(_i32, 4 /* PAGE_READWRITE */, 0));
        var mapped = CallIn(b, PosixImport("mmap"), LLVMConstNull(_ptr), size,
            LLVMConstInt(_i32, PosixProtReadWrite, 0), LLVMConstInt(_i32, MapPrivateAnon, 0),
            LLVMConstInt(_i32, unchecked((ulong)-1), 1), Bytes(0));
        var failed = Compare(b, LlvmIntPredicate.EQ, Integer(b, mapped), Bytes(ulong.MaxValue));
        return LLVMBuildSelect(b, failed, LLVMConstNull(_ptr), mapped, "");
    }

    void OsVirtualRelease(IntPtr b, IntPtr addr, IntPtr size)
    {
        if (!_isPosix)
            CallIn(b, Import("VirtualFree"), addr, PtrInt(0), LLVMConstInt(_i32, 0x8000 /* MEM_RELEASE */, 0));
        else
            CallIn(b, PosixImport("munmap"), addr, size);
    }

    void OsLockExclusive(IntPtr b, IntPtr lockPtr)
    {
        if (_isPosix) PosixLock(b, lockPtr);
        else CallIn(b, Import("AcquireSRWLockExclusive"), lockPtr);
    }

    void OsUnlockExclusive(IntPtr b, IntPtr lockPtr)
    {
        if (_isPosix) PosixUnlock(b, lockPtr);
        else CallIn(b, Import("ReleaseSRWLockExclusive"), lockPtr);
    }

    void OsLockShared(IntPtr b, IntPtr lockPtr)
    {
        if (_isPosix) PosixLock(b, lockPtr);
        else CallIn(b, Import("AcquireSRWLockShared"), lockPtr);
    }

    void OsUnlockShared(IntPtr b, IntPtr lockPtr)
    {
        if (_isPosix) PosixUnlock(b, lockPtr);
        else CallIn(b, Import("ReleaseSRWLockShared"), lockPtr);
    }

    void OsSleepMs(IntPtr b, uint ms)
    {
        if (!_isPosix)
        {
            CallIn(b, Import("Sleep"), LLVMConstInt(_i32, ms, 0));
            return;
        }
        var ts = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 2), "ts");
        LLVMBuildStore(b, Bytes(ms / 1000UL), ts);
        LLVMBuildStore(b, Bytes((ms % 1000UL) * 1_000_000UL), At(b, ts, 8));
        CallIn(b, PosixImport("nanosleep"), ts, LLVMConstNull(_ptr));
    }

    IntPtr OsCurrentThreadId(IntPtr b)
    {
        if (!_isPosix)
            return LLVMBuildZExt(b, CallIn(b, Import("GetCurrentThreadId")), _i64, "thread");
        if (_isLinux)
            return LLVMBuildZExt(b, CallIn(b, PosixImport("gettid")), _i64, "thread");
        var tid = LLVMBuildAlloca(b, _i64, "tid");
        LLVMBuildStore(b, Bytes(0), tid);
        CallIn(b, PosixImport("pthread_threadid_np"), LLVMConstNull(_ptr), tid);
        return LLVMBuildLoad2(b, _i64, tid, "thread");
    }

    void OsWriteStderr(IntPtr b, IntPtr bytes, IntPtr length32)
    {
        if (_isPosix)
        {
            CallOs(b, PosixImport("write"), LLVMConstInt(_i32, 2, 0), bytes, LLVMBuildZExt(b, length32, _i64, ""));
            return;
        }
        var written = LLVMBuildAlloca(b, _i32, "written");
        var error = CallOs(b, Import("GetStdHandle"), LLVMConstInt(_i32, unchecked((ulong)-12), 1));
        CallOs(b, Import("WriteFile"), error, bytes, length32, written, LLVMConstNull(_ptr));
    }

    void OsExitProcess(IntPtr b, IntPtr code32)
    {
        if (_isPosix) CallOs(b, PosixImport("_exit"), code32);
        else CallOs(b, Import("ExitProcess"), code32);
    }

    /// <summary>__nc_posix_write_utf16_stderr(units, count): converts UTF-16LE code units to UTF-8 and writes to fd 2.</summary>
    (IntPtr Function, IntPtr Type) PosixWriteUtf16Stderr()
    {
        if (_posixWriteUtf16Stderr.Function != IntPtr.Zero) return _posixWriteUtf16Stderr;
        _posixWriteUtf16Stderr = RuntimeFunction("__nc_posix_write_utf16_stderr", _void, [_ptr, _i32]);
        var fn = _posixWriteUtf16Stderr.Function;
        var (units, count) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var flushCheck = BlockOf(fn, "flush.check");
            var doFlush = BlockOf(fn, "do.flush");
            var decode = BlockOf(fn, "decode");
            var oneByte = BlockOf(fn, "utf8.1");
            var multi = BlockOf(fn, "utf8.multi");
            var twoByte = BlockOf(fn, "utf8.2");
            var threeByte = BlockOf(fn, "utf8.3");
            var step = BlockOf(fn, "step");
            var done = BlockOf(fn, "done");
            var finalFlush = BlockOf(fn, "final.flush");
            var ret = BlockOf(fn, "ret");
            LLVMPositionBuilderAtEnd(b, entry);
            var buf = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 256), "utf8");
            var pos = LLVMBuildAlloca(b, _i64, "pos");
            LLVMBuildStore(b, Bytes(0), pos);
            var n = LLVMBuildZExt(b, count, _i64, "");
            LLVMBuildBr(b, loop);

            LLVMPositionBuilderAtEnd(b, loop);
            var i = LLVMBuildPhi(b, _i64, "i");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, i, n), flushCheck, done);

            LLVMPositionBuilderAtEnd(b, flushCheck);
            var curPos = LLVMBuildLoad2(b, _i64, pos, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.UGE, curPos, Bytes(250)), doFlush, decode);

            LLVMPositionBuilderAtEnd(b, doFlush);
            CallIn(b, PosixImport("write"), LLVMConstInt(_i32, 2, 0), buf, curPos);
            LLVMBuildStore(b, Bytes(0), pos);
            LLVMBuildBr(b, decode);

            LLVMPositionBuilderAtEnd(b, decode);
            var u = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i16, units, [i], 1, ""), ""), _i32, "u");
            var p0 = LLVMBuildLoad2(b, _i64, pos, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, u, LLVMConstInt(_i32, 0x80, 0), ""), oneByte, multi);

            LLVMPositionBuilderAtEnd(b, oneByte);
            LLVMBuildStore(b, LLVMBuildTrunc(b, u, _i8, ""), Offset(b, buf, p0));
            LLVMBuildStore(b, LLVMBuildAdd(b, p0, Bytes(1), ""), pos);
            LLVMBuildBr(b, step);

            LLVMPositionBuilderAtEnd(b, multi);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, u, LLVMConstInt(_i32, 0x800, 0), ""), twoByte, threeByte);

            LLVMPositionBuilderAtEnd(b, twoByte);
            var b20 = LLVMBuildTrunc(b, LLVMBuildOr(b, LLVMConstInt(_i32, 0xC0, 0), LLVMBuildLShr(b, u, LLVMConstInt(_i32, 6, 0), ""), ""), _i8, "");
            var b21 = LLVMBuildTrunc(b, LLVMBuildOr(b, LLVMConstInt(_i32, 0x80, 0), LLVMBuildAnd(b, u, LLVMConstInt(_i32, 0x3F, 0), ""), ""), _i8, "");
            LLVMBuildStore(b, b20, Offset(b, buf, p0));
            LLVMBuildStore(b, b21, Offset(b, buf, LLVMBuildAdd(b, p0, Bytes(1), "")));
            LLVMBuildStore(b, LLVMBuildAdd(b, p0, Bytes(2), ""), pos);
            LLVMBuildBr(b, step);

            LLVMPositionBuilderAtEnd(b, threeByte);
            var b30 = LLVMBuildTrunc(b, LLVMBuildOr(b, LLVMConstInt(_i32, 0xE0, 0), LLVMBuildLShr(b, u, LLVMConstInt(_i32, 12, 0), ""), ""), _i8, "");
            var b31 = LLVMBuildTrunc(b, LLVMBuildOr(b, LLVMConstInt(_i32, 0x80, 0), LLVMBuildAnd(b, LLVMBuildLShr(b, u, LLVMConstInt(_i32, 6, 0), ""), LLVMConstInt(_i32, 0x3F, 0), ""), ""), _i8, "");
            var b32 = LLVMBuildTrunc(b, LLVMBuildOr(b, LLVMConstInt(_i32, 0x80, 0), LLVMBuildAnd(b, u, LLVMConstInt(_i32, 0x3F, 0), ""), ""), _i8, "");
            LLVMBuildStore(b, b30, Offset(b, buf, p0));
            LLVMBuildStore(b, b31, Offset(b, buf, LLVMBuildAdd(b, p0, Bytes(1), "")));
            LLVMBuildStore(b, b32, Offset(b, buf, LLVMBuildAdd(b, p0, Bytes(2), "")));
            LLVMBuildStore(b, LLVMBuildAdd(b, p0, Bytes(3), ""), pos);
            LLVMBuildBr(b, step);

            LLVMPositionBuilderAtEnd(b, step);
            var nextI = LLVMBuildAdd(b, i, Bytes(1), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(i, [Bytes(0), nextI], [entry, step], 2);

            LLVMPositionBuilderAtEnd(b, done);
            var rem = LLVMBuildLoad2(b, _i64, pos, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.UGT, rem, Bytes(0)), finalFlush, ret);
            LLVMPositionBuilderAtEnd(b, finalFlush);
            CallIn(b, PosixImport("write"), LLVMConstInt(_i32, 2, 0), buf, rem);
            LLVMBuildBr(b, ret);
            LLVMPositionBuilderAtEnd(b, ret);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixWriteUtf16Stderr;
    }

    // -------------------------------------------------------------------------
    // System values on macOS (TickCount, ProcessorCount, ModulePath, Committed).
    // -------------------------------------------------------------------------

    /// <summary>__nc_posix_tick_count(): monotonic milliseconds via clock_gettime(CLOCK_MONOTONIC).</summary>
    (IntPtr Function, IntPtr Type) PosixTickCount()
    {
        if (_posixTickCount.Function != IntPtr.Zero) return _posixTickCount;
        _posixTickCount = RuntimeFunction("__nc_posix_tick_count", _i64, []);
        var fn = _posixTickCount.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var ts = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 2), "ts");
            LLVMBuildStore(b, Bytes(0), ts);
            LLVMBuildStore(b, Bytes(0), At(b, ts, 8));
            CallIn(b, PosixImport("clock_gettime"), LLVMConstInt(_i32, (ulong)(_isLinux ? LinuxClockMonotonic : DarwinClockMonotonic), 0), ts);
            var sec = LLVMBuildLoad2(b, _i64, ts, "");
            var nsec = LLVMBuildLoad2(b, _i64, At(b, ts, 8), "");
            var ms = LLVMBuildAdd(b, LLVMBuildMul(b, sec, Bytes(1000), ""), LLVMBuildUDiv(b, nsec, Bytes(1_000_000), ""), "");
            LLVMBuildRet(b, ms);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixTickCount;
    }

    /// <summary>__nc_posix_module_path(): executable path via _NSGetExecutablePath converted from UTF-8 to a managed string.</summary>
    (IntPtr Function, IntPtr Type) PosixModulePath()
    {
        if (_posixModulePath.Function != IntPtr.Zero) return _posixModulePath;
        EnsureRuntime();
        _posixModulePath = RuntimeFunction("__nc_posix_module_path", _ptr, []);
        var fn = _posixModulePath.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var lenDone = BlockOf(fn, "len.done");
            var copyLoop = BlockOf(fn, "copy.loop");
            var copyBody = BlockOf(fn, "copy.body");
            var copyDone = BlockOf(fn, "copy.done");
            LLVMPositionBuilderAtEnd(b, entry);
            var buf = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 4096), "path");
            LLVMBuildStore(b, LLVMConstInt(_i8, 0, 0), buf);
            IntPtr len;
            if (_isLinux)
            {
                var procBytes = Encoding.ASCII.GetBytes("/proc/self/exe\0");
                var procPath = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)procBytes.Length), "__nc_proc_self_exe");
                LLVMSetLinkage(procPath, LlvmLinkage.Internal);
                LLVMSetGlobalConstant(procPath, 1);
                LLVMSetInitializer(procPath, LLVMConstArray2(_i8, [.. procBytes.Select(c => LLVMConstInt(_i8, c, 0))], (ulong)procBytes.Length));
                var n = CallIn(b, PosixImport("readlink"), procPath, buf, Bytes(4095));
                var ok = LLVMBuildICmp(b, LlvmIntPredicate.SGT, n, Bytes(0), "");
                len = LLVMBuildSelect(b, ok, n, Bytes(0), "len");
                LLVMBuildBr(b, lenDone);
                LLVMPositionBuilderAtEnd(b, lenDone);
            }
            else
            {
                var lenLoop = BlockOf(fn, "len.loop");
                var lenCheck = BlockOf(fn, "len.check");
                var sizePtr = LLVMBuildAlloca(b, _i32, "size");
                LLVMBuildStore(b, LLVMConstInt(_i32, 4096, 0), sizePtr);
                var rc = CallIn(b, PosixImport("_NSGetExecutablePath"), buf, sizePtr);
                var ok = Compare(b, LlvmIntPredicate.EQ, rc, LLVMConstInt(_i32, 0, 0));
                LLVMBuildCondBr(b, ok, lenLoop, lenDone);

                // Find NUL terminator of UTF-8 path (ASCII/UTF-8 bytes; non-ASCII decoded in Part 6).
                LLVMPositionBuilderAtEnd(b, lenLoop);
                var idx = LLVMBuildPhi(b, _i64, "idx");
                LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, idx, Bytes(4095)), lenCheck, lenDone);
                LLVMPositionBuilderAtEnd(b, lenCheck);
                var ch = LLVMBuildLoad2(b, _i8, Offset(b, buf, idx), "");
                var nextIdx = LLVMBuildAdd(b, idx, Bytes(1), "");
                LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, ch, LLVMConstInt(_i8, 0, 0)), lenDone, lenLoop);
                LLVMAddIncoming(idx, [Bytes(0), nextIdx], [entry, lenCheck], 2);

                LLVMPositionBuilderAtEnd(b, lenDone);
                len = LLVMBuildPhi(b, _i64, "len");
                LLVMAddIncoming(len, [Bytes(0), idx, idx], [entry, lenLoop, lenCheck], 3);
            }
            var result = CallIn(b, _stringNew, LLVMBuildTrunc(b, len, _i32, ""));
            var dst = At(b, result, 16);
            LLVMBuildBr(b, copyLoop);

            LLVMPositionBuilderAtEnd(b, copyLoop);
            var j = LLVMBuildPhi(b, _i64, "j");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, j, len), copyBody, copyDone);
            LLVMPositionBuilderAtEnd(b, copyBody);
            var byteVal = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i8, Offset(b, buf, j), ""), _i16, "");
            LLVMBuildStore(b, byteVal, LLVMBuildGEP2(b, _i16, dst, [j], 1, ""));
            var nextJ = LLVMBuildAdd(b, j, Bytes(1), "");
            LLVMBuildBr(b, copyLoop);
            LLVMAddIncoming(j, [Bytes(0), nextJ], [lenDone, copyBody], 2);

            LLVMPositionBuilderAtEnd(b, copyDone);
            LLVMBuildRet(b, result);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixModulePath;
    }

    /// <summary>Emits the body of __nc_committed() on macOS (task_info) and Linux (/proc/self/statm field 2 * pagesize).</summary>
    void EmitPosixCommittedBody(IntPtr b)
    {
        if (_isLinux)
        {
            var fn = LLVMGetBasicBlockParent(LLVMGetInsertBlock(b));
            var opened = BlockOf(fn, "statm.open");
            var skip1 = BlockOf(fn, "statm.skip1");
            var skip1Ch = BlockOf(fn, "statm.skip1.ch");
            var skipSp = BlockOf(fn, "statm.skipsp");
            var skipSpCh = BlockOf(fn, "statm.skipsp.ch");
            var parse = BlockOf(fn, "statm.parse");
            var parseCh = BlockOf(fn, "statm.parse.ch");
            var parseAcc = BlockOf(fn, "statm.parse.acc");
            var retVal = BlockOf(fn, "statm.ret");
            var fail = BlockOf(fn, "statm.fail");

            var pathBytes = Encoding.ASCII.GetBytes("/proc/self/statm\0");
            var pathGlobal = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)pathBytes.Length), "__nc_proc_self_statm");
            LLVMSetLinkage(pathGlobal, LlvmLinkage.Internal);
            LLVMSetGlobalConstant(pathGlobal, 1);
            LLVMSetInitializer(pathGlobal, LLVMConstArray2(_i8, [.. pathBytes.Select(c => LLVMConstInt(_i8, c, 0))], (ulong)pathBytes.Length));

            var fd = CallIn(b, PosixImport("open"), pathGlobal, LLVMConstInt(_i32, 0 /* O_RDONLY */, 0), LLVMConstInt(_i32, 0, 0));
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.SGE, fd, LLVMConstInt(_i32, 0, 0), ""), opened, fail);

            LLVMPositionBuilderAtEnd(b, opened);
            var buf = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 128), "statm");
            var n = CallIn(b, PosixImport("read"), fd, buf, Bytes(127));
            CallIn(b, PosixImport("close"), fd);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.SGT, n, Bytes(0), ""), skip1, fail);

            // Skip field 1 (VmSize in pages).
            LLVMPositionBuilderAtEnd(b, skip1);
            var i1 = LLVMBuildPhi(b, _i64, "i1");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, i1, n), skip1Ch, fail);
            LLVMPositionBuilderAtEnd(b, skip1Ch);
            var c1 = LLVMBuildLoad2(b, _i8, Offset(b, buf, i1), "");
            var n1 = LLVMBuildAdd(b, i1, Bytes(1), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULE, c1, LLVMConstInt(_i8, 32, 0)), skipSp, skip1);
            LLVMAddIncoming(i1, [Bytes(0), n1], [opened, skip1Ch], 2);

            // Skip separating whitespace.
            LLVMPositionBuilderAtEnd(b, skipSp);
            var i2 = LLVMBuildPhi(b, _i64, "i2");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, i2, n), skipSpCh, fail);
            LLVMPositionBuilderAtEnd(b, skipSpCh);
            var c2 = LLVMBuildLoad2(b, _i8, Offset(b, buf, i2), "");
            var n2 = LLVMBuildAdd(b, i2, Bytes(1), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULE, c2, LLVMConstInt(_i8, 32, 0)), skipSp, parse);
            LLVMAddIncoming(i2, [i1, n2], [skip1Ch, skipSpCh], 2);

            // Parse field 2 (VmRSS in pages).
            LLVMPositionBuilderAtEnd(b, parse);
            var i3 = LLVMBuildPhi(b, _i64, "i3");
            var acc = LLVMBuildPhi(b, _i64, "rss");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, i3, n), parseCh, retVal);
            LLVMPositionBuilderAtEnd(b, parseCh);
            var c3 = LLVMBuildLoad2(b, _i8, Offset(b, buf, i3), "");
            var isDigit = LLVMBuildAnd(b,
                Compare(b, LlvmIntPredicate.UGE, c3, LLVMConstInt(_i8, (byte)'0', 0)),
                Compare(b, LlvmIntPredicate.ULE, c3, LLVMConstInt(_i8, (byte)'9', 0)), "");
            LLVMBuildCondBr(b, isDigit, parseAcc, retVal);
            LLVMPositionBuilderAtEnd(b, parseAcc);
            var digit = LLVMBuildZExt(b, LLVMBuildSub(b, c3, LLVMConstInt(_i8, (byte)'0', 0), ""), _i64, "");
            var nextAcc = LLVMBuildAdd(b, LLVMBuildMul(b, acc, Bytes(10), ""), digit, "");
            var n3 = LLVMBuildAdd(b, i3, Bytes(1), "");
            LLVMBuildBr(b, parse);
            LLVMAddIncoming(i3, [i2, n3], [skipSpCh, parseAcc], 2);
            LLVMAddIncoming(acc, [Bytes(0), nextAcc], [skipSpCh, parseAcc], 2);

            LLVMPositionBuilderAtEnd(b, retVal);
            var pageSize = CallIn(b, PosixImport("sysconf"), LLVMConstInt(_i32, LinuxScPagesize, 0));
            LLVMBuildRet(b, LLVMBuildMul(b, acc, pageSize, ""));

            LLVMPositionBuilderAtEnd(b, fail);
            LLVMBuildRet(b, Bytes(0));
            return;
        }
        var taskSelf = LLVMGetNamedGlobal(llvmModule, "mach_task_self_");
        if (taskSelf == IntPtr.Zero) taskSelf = LLVMAddGlobal(llvmModule, _i32, "mach_task_self_");
        var port = LLVMBuildLoad2(b, _i32, taskSelf, "task");
        var info = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 6), "task.info");
        LLVMBuildStore(b, Bytes(0), At(b, info, 8));
        var count = LLVMBuildAlloca(b, _i32, "count");
        LLVMBuildStore(b, LLVMConstInt(_i32, DarwinMachTaskBasicInfoCount, 0), count);
        CallIn(b, PosixImport("task_info"), port, LLVMConstInt(_i32, DarwinMachTaskBasicInfo, 0), info, count);
        LLVMBuildRet(b, Word(b, info, 8, _i64));
    }

    // -------------------------------------------------------------------------
    // POSIX thread registration for region thread-local scanning (pthread_key).
    // -------------------------------------------------------------------------

    IntPtr PosixTlsKey => _posixTlsKey != IntPtr.Zero ? _posixTlsKey
        : _posixTlsKey = RuntimeGlobal("__nc_posix_tls_key", _i64, Bytes(0));

    /// <summary>__nc_posix_thread_detach(block): pthread_key destructor unlinking a thread's TLV block from Threads.</summary>
    (IntPtr Function, IntPtr Type) PosixThreadDestructor()
    {
        if (_posixThreadDestructor.Function != IntPtr.Zero) return _posixThreadDestructor;
        _posixThreadDestructor = RuntimeFunction("__nc_posix_thread_detach", _void, [_ptr]);
        var fn = _posixThreadDestructor.Function;
        var mine = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var lockBlock = BlockOf(fn, "lock");
            var find = BlockOf(fn, "find");
            var test = BlockOf(fn, "test");
            var found = BlockOf(fn, "found");
            var unlock = BlockOf(fn, "unlock");
            var done = BlockOf(fn, "done");
            // On Mach-O, ThreadBlock(b) is ThreadLocalAddress(b, ThreadLink), so linkOffset == 0.
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, mine, ""), done, lockBlock);
            LLVMPositionBuilderAtEnd(b, lockBlock);
            LockThreads(b, fn);
            var lockedFrom = LLVMGetInsertBlock(b);
            LLVMBuildBr(b, find);
            LLVMPositionBuilderAtEnd(b, find);
            var place = LLVMBuildPhi(b, _ptr, "place");
            var block = LLVMBuildLoad2(b, _ptr, place, "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, block, ""), unlock, test);
            LLVMPositionBuilderAtEnd(b, test);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, Integer(b, block), Integer(b, mine)), found, find);
            LLVMAddIncoming(place, [Threads, block], [lockedFrom, test], 2);
            LLVMPositionBuilderAtEnd(b, found);
            LLVMBuildStore(b, LLVMBuildLoad2(b, _ptr, mine, ""), place);
            LLVMBuildBr(b, unlock);
            LLVMPositionBuilderAtEnd(b, unlock);
            UnlockThreads(b);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixThreadDestructor;
    }

    /// <summary>__nc_posix_register_thread(): registers this thread's TLV block in Threads once and arms pthread_key cleanup.</summary>
    (IntPtr Function, IntPtr Type) PosixRegisterThread()
    {
        if (_posixRegisterThread.Function != IntPtr.Zero) return _posixRegisterThread;
        var registered = LLVMAddGlobal(llvmModule, _i8, "__nc_posix_thread_registered");
        LLVMSetLinkage(registered, LlvmLinkage.Internal);
        LLVMSetInitializer(registered, LLVMConstInt(_i8, 0, 0));
        LLVMSetThreadLocal(registered, 1);
        var keyReady = RuntimeGlobal("__nc_posix_tls_key_ready", _i32, LLVMConstInt(_i32, 0, 0));
        var dtor = PosixThreadDestructor();
        _posixRegisterThread = RuntimeFunction("__nc_posix_register_thread", _void, []);
        var fn = _posixRegisterThread.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var reg = BlockOf(fn, "reg");
            var initKey = BlockOf(fn, "init.key");
            var link = BlockOf(fn, "link");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var flag = ThreadLocalAddress(b, registered);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, LLVMBuildLoad2(b, _i8, flag, ""), LLVMConstInt(_i8, 0, 0)), done, reg);
            LLVMPositionBuilderAtEnd(b, reg);
            LLVMBuildStore(b, LLVMConstInt(_i8, 1, 0), flag);
            LockThreads(b, fn);
            var ready = LLVMBuildLoad2(b, _i32, keyReady, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, ready, LLVMConstInt(_i32, 0, 0)), initKey, link);
            LLVMPositionBuilderAtEnd(b, initKey);
            CallIn(b, PosixImport("pthread_key_create"), PosixTlsKey, dtor.Function);
            LLVMBuildStore(b, LLVMConstInt(_i32, 1, 0), keyReady);
            LLVMBuildBr(b, link);
            LLVMPositionBuilderAtEnd(b, link);
            var mine = ThreadLocalAddress(b, ThreadLink);
            LLVMBuildStore(b, LLVMBuildLoad2(b, _ptr, Threads, ""), mine);
            LLVMBuildStore(b, mine, Threads);
            var key = LLVMBuildLoad2(b, _i64, PosixTlsKey, "");
            UnlockThreads(b);
            CallIn(b, PosixImport("pthread_setspecific"), key, mine);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixRegisterThread;
    }

    // -------------------------------------------------------------------------
    // Signal handlers and default stack fault reports on macOS
    // (sigaltstack + sigaction(SA_SIGINFO | SA_ONSTACK | SA_RESETHAND) + backtrace + dladdr).
    // -------------------------------------------------------------------------

    const string PosixConvertsFaultsGlobal = "__nc_posix_converts_faults";

    /// <summary>
    /// After LLVM optimization on POSIX (macOS/Linux), if no remaining live function contains an <c>invoke</c>
    /// instruction, no converted hardware fault can ever be caught: clears <c>__nc_posix_converts_faults</c> to 0
    /// so <c>simplifycfg,globalopt,globaldce</c> eliminates the unreachable conversion branch and
    /// <c>__nc_posix_fault_trampoline</c> (mirroring Windows's <c>DropUnneededFaultFilter</c>).
    /// </summary>
    public static bool DropUnneededPosixFaultConversion(IntPtr llvmModule)
    {
        var flag = LLVMGetNamedGlobal(llvmModule, PosixConvertsFaultsGlobal);
        if (flag == IntPtr.Zero) return false;
        var i8 = LLVMInt8TypeInContext(LLVMGetModuleContext(llvmModule));
        LLVMSetLinkage(flag, LlvmLinkage.Internal);

        // Walk reachable functions from entry/exported roots while excluding the fault handler/trampoline themselves,
        // so invokes inside exception-formatting helpers reachable only from the trampoline do not keep it alive.
        var visited = new HashSet<IntPtr>();
        var work = new Stack<IntPtr>();
        void Enqueue(IntPtr value)
        {
            if (value == IntPtr.Zero || !visited.Add(value)) return;
            if (LLVMIsAFunction(value) != IntPtr.Zero)
            {
                var name = NameOf(value);
                if (name is "__nc_posix_fault_handler" or "__nc_posix_fault_trampoline") return;
                if (LLVMIsDeclaration(value) == 0) work.Push(value);
                return;
            }
            if (LLVMIsAGlobalVariable(value) != IntPtr.Zero)
            {
                var init = LLVMGetInitializer(value);
                if (init != IntPtr.Zero) work.Push(init);
                return;
            }
            if (LLVMIsAConstant(value) != IntPtr.Zero)
                work.Push(value);
        }

        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            if (LLVMIsDeclaration(f) == 0 && LLVMGetLinkage(f) is not (LlvmLinkage.Internal or LlvmLinkage.Private))
                Enqueue(f);

        while (work.Count > 0)
        {
            var cur = work.Pop();
            if (LLVMIsAFunction(cur) != IntPtr.Zero)
            {
                for (var bb = LLVMGetFirstBasicBlock(cur); bb != IntPtr.Zero; bb = LLVMGetNextBasicBlock(bb))
                    for (var inst = LLVMGetFirstInstruction(bb); inst != IntPtr.Zero; inst = LLVMGetNextInstruction(inst))
                    {
                        if (LLVMGetInstructionOpcode(inst) == InvokeOpcode)
                        {
                            LLVMSetGlobalConstant(flag, 1);
                            return false;
                        }
                        int n = LLVMGetNumOperands(inst);
                        for (uint i = 0; i < (uint)n; i++) Enqueue(LLVMGetOperand(inst, i));
                    }
            }
            else
            {
                int n = LLVMGetNumOperands(cur);
                for (uint i = 0; i < (uint)n; i++) Enqueue(LLVMGetOperand(cur, i));
            }
        }

        LLVMSetInitializer(flag, LLVMConstInt(i8, 0, 0));
        LLVMSetGlobalConstant(flag, 1);
        return true;
    }

    IntPtr PosixFaultLock => _posixFaultLock != IntPtr.Zero ? _posixFaultLock
        : _posixFaultLock = RuntimeGlobal("__nc_posix_fault_lock", _i32, LLVMConstInt(_i32, 0, 0));

    /// <summary>Installs Darwin or Linux signal handlers for SIGSEGV, SIGBUS, SIGFPE, and SIGILL at the start of main().</summary>
    void InstallPosixFaultHandler(BackendOptions options)
    {
        var entry = LLVMGetNamedFunction(llvmModule, options.EntrySymbol);
        if (entry == IntPtr.Zero) return;
        var handler = PosixFaultHandler();
        _posixAltStack = RuntimeGlobal("__nc_posix_altstack", LLVMArrayType2(_i8, PosixAltStackSize),
            LLVMConstNull(LLVMArrayType2(_i8, PosixAltStackSize)));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderBefore(b, LLVMGetFirstInstruction(LLVMGetEntryBasicBlock(entry)));
            var ss = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 3), "altstack");
            if (_isLinux)
            {
                // Linux stack_t: { ptr ss_sp (0), i32 ss_flags (8), pad (12), i64 ss_size (16) } = 24 bytes.
                LLVMBuildStore(b, _posixAltStack, ss);
                LLVMBuildStore(b, Bytes(0), At(b, ss, 8));
                LLVMBuildStore(b, Bytes(PosixAltStackSize), At(b, ss, 16));
            }
            else
            {
                // Darwin stack_t: { ptr ss_sp (0), i64 ss_size (8), i32 ss_flags (16), i32 pad (20) } = 24 bytes.
                LLVMBuildStore(b, _posixAltStack, ss);
                LLVMBuildStore(b, Bytes(PosixAltStackSize), At(b, ss, 8));
                LLVMBuildStore(b, Bytes(0), At(b, ss, 16));
            }
            CallIn(b, PosixImport("sigaltstack"), ss, LLVMConstNull(_ptr));

            // Keep handler persistent when FaultsConvert is active so multiple caught hardware faults convert cleanly.
            IntPtr sa;
            if (_isLinux)
            {
                // Linux glibc struct sigaction: { ptr handler (0), sigset_t sa_mask (8..135), i32 sa_flags (136), ptr sa_restorer (144) } = 152 bytes.
                sa = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 19), "sa");
                LLVMBuildMemSet(b, sa, LLVMConstInt(_i8, 0, 0), Bytes(152), 8);
                LLVMBuildStore(b, handler.Function, sa);
                var flags = ShouldConvertFaults ? LinuxSaSigInfo | LinuxSaOnStack : LinuxSaSigInfo | LinuxSaOnStack | LinuxSaResetHand;
                LLVMBuildStore(b, LLVMConstInt(_i32, unchecked((ulong)flags), 0), At(b, sa, 136));
            }
            else
            {
                // Darwin 64-bit struct sigaction: { ptr handler (0), i32 sa_mask (8), i32 sa_flags (12) } = 16 bytes.
                sa = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 2), "sa");
                LLVMBuildStore(b, handler.Function, sa);
                LLVMBuildStore(b, LLVMConstInt(_i32, 0, 0), At(b, sa, 8));
                var flags = ShouldConvertFaults ? DarwinSaSigInfo | DarwinSaOnStack : DarwinSaSigInfo | DarwinSaOnStack | DarwinSaResetHand;
                LLVMBuildStore(b, LLVMConstInt(_i32, (ulong)flags, 0), At(b, sa, 12));
            }
            var sigBus = _isLinux ? LinuxSigBus : DarwinSigBus;
            foreach (var sig in new[] { PosixSigSegv, sigBus, PosixSigFpe, PosixSigIll })
                CallIn(b, PosixImport("sigaction"), LLVMConstInt(_i32, (ulong)sig, 0), sa, LLVMConstNull(_ptr));
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>
    /// __nc_posix_fault_handler(sig, info, uctx): writes a default fault report (signal name + backtrace/dladdr frames)
    /// to stderr unless NATIVE_COMPILER_FAULT_REPORT is "0", then re-raises the fatal signal.
    /// </summary>
    (IntPtr Function, IntPtr Type) PosixFaultHandler()
    {
        if (_posixFaultHandler.Function != IntPtr.Zero) return _posixFaultHandler;
        _posixFaultHandler = RuntimeFunction("__nc_posix_fault_handler", _void, [_i32, _ptr, _ptr]);
        var fn = _posixFaultHandler.Function;
        var (sig, sigInfo, uctx) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
        var trampoline = ShouldConvertFaults ? PosixFaultTrampoline() : default;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var checkEnv = BlockOf(fn, "check.env");
            var checkZero = BlockOf(fn, "check.zero");
            var report = BlockOf(fn, "report");
            var frameLoop = BlockOf(fn, "frame.loop");
            var frameBody = BlockOf(fn, "frame.body");
            var dlOk = BlockOf(fn, "dl.ok");
            var hasSym = BlockOf(fn, "has.sym");
            var hasFile = BlockOf(fn, "has.file");
            var noInfo = BlockOf(fn, "no.info");
            var frameNext = BlockOf(fn, "frame.next");
            var reportDone = BlockOf(fn, "report.done");
            var finish = BlockOf(fn, "finish");

            void WriteLit(string s)
            {
                var bytes = Encoding.UTF8.GetBytes(s);
                var g = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)bytes.Length), "fault.txt");
                LLVMSetLinkage(g, LlvmLinkage.Internal);
                LLVMSetGlobalConstant(g, 1);
                LLVMSetInitializer(g, LLVMConstArray2(_i8, [.. bytes.Select(c => LLVMConstInt(_i8, c, 0))], (ulong)bytes.Length));
                CallIn(b, PosixImport("write"), LLVMConstInt(_i32, 2, 0), g, Bytes((ulong)bytes.Length));
            }

            void WriteCStr(IntPtr cstr)
            {
                var lLoop = BlockOf(fn, "cstr.loop");
                var lCheck = BlockOf(fn, "cstr.check");
                var lDone = BlockOf(fn, "cstr.done");
                var from = LLVMGetInsertBlock(b);
                LLVMBuildBr(b, lLoop);
                LLVMPositionBuilderAtEnd(b, lLoop);
                var k = LLVMBuildPhi(b, _i64, "k");
                LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, k, Bytes(1024)), lCheck, lDone);
                LLVMPositionBuilderAtEnd(b, lCheck);
                var ch = LLVMBuildLoad2(b, _i8, Offset(b, cstr, k), "");
                var nk = LLVMBuildAdd(b, k, Bytes(1), "");
                LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, ch, LLVMConstInt(_i8, 0, 0)), lDone, lLoop);
                LLVMAddIncoming(k, [Bytes(0), nk], [from, lCheck], 2);
                LLVMPositionBuilderAtEnd(b, lDone);
                CallIn(b, PosixImport("write"), LLVMConstInt(_i32, 2, 0), cstr, k);
            }

            void WriteHex(IntPtr value)
            {
                var digits = LLVMBuildAlloca(b, LLVMArrayType2(_i8, 16), "hex");
                for (int d = 0; d < 16; d++)
                {
                    var nibble = LLVMBuildTrunc(b, LLVMBuildAnd(b, LLVMBuildLShr(b, value, Bytes((ulong)(60 - 4 * d)), ""), Bytes(15), ""), _i8, "");
                    var ch = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, nibble, LLVMConstInt(_i8, 10, 0), ""),
                        LLVMBuildAdd(b, nibble, LLVMConstInt(_i8, 48, 0), ""), LLVMBuildAdd(b, nibble, LLVMConstInt(_i8, 55, 0), ""), "");
                    LLVMBuildStore(b, ch, Offset(b, digits, Bytes((ulong)d)));
                }
                CallIn(b, PosixImport("write"), LLVMConstInt(_i32, 2, 0), digits, Bytes(16));
            }

            // Respect NATIVE_COMPILER_FAULT_REPORT=0, matching Windows FaultFilter.
            LLVMPositionBuilderAtEnd(b, entry);
            if (ShouldConvertFaults)
            {
                // Convert SIGSEGV/SIGBUS (si_addr < 64KB -> NullReference, else AccessViolation) and SIGFPE (DivideByZero)
                // by redirecting ucontext_t IP/PC to __nc_posix_fault_trampoline. Gated by __nc_posix_converts_faults so
                // DropUnneededPosixFaultConversion can fold it out when optimization removes all live invokes.
                var convFlag = LLVMGetNamedGlobal(llvmModule, PosixConvertsFaultsGlobal);
                if (convFlag == IntPtr.Zero)
                {
                    convFlag = LLVMAddGlobal(llvmModule, _i8, PosixConvertsFaultsGlobal);
                    LLVMSetInitializer(convFlag, LLVMConstInt(_i8, 1, 0));
                }
                var tryConvert = BlockOf(fn, "convert");
                var doReport = BlockOf(fn, "do.report");
                var sigBus = _isLinux ? LinuxSigBus : DarwinSigBus;
                var isMem = LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, sig, LLVMConstInt(_i32, PosixSigSegv, 0)),
                    Compare(b, LlvmIntPredicate.EQ, sig, LLVMConstInt(_i32, (ulong)sigBus, 0)), "");
                var isFpe = Compare(b, LlvmIntPredicate.EQ, sig, LLVMConstInt(_i32, PosixSigFpe, 0));
                var convEnabled = Compare(b, LlvmIntPredicate.NE, LLVMBuildLoad2(b, _i8, convFlag, ""), LLVMConstInt(_i8, 0, 0));
                var convertible = LLVMBuildAnd(b, convEnabled, LLVMBuildAnd(b, LLVMBuildOr(b, isMem, isFpe, ""),
                    LLVMBuildAnd(b, LLVMBuildIsNotNull(b, sigInfo, ""), LLVMBuildIsNotNull(b, uctx, ""), ""), ""), "");
                LLVMBuildCondBr(b, convertible, tryConvert, doReport);

                LLVMPositionBuilderAtEnd(b, tryConvert);
                var trampAddr = Integer(b, trampoline.Function);
                if (_isLinux)
                {
                    // Linux siginfo_t.si_addr is at offset 16 on both x86_64 and aarch64.
                    var faultAddr = Word(b, sigInfo, 16, _i64);
                    var isNullAddr = Compare(b, LlvmIntPredicate.ULT, faultAddr, Bytes(65536));
                    var memKind = LLVMBuildSelect(b, isNullAddr, LLVMConstInt(_i32, 1, 0), LLVMConstInt(_i32, 2, 0), "");
                    var kind = LLVMBuildSelect(b, isFpe, LLVMConstInt(_i32, 3, 0), memKind, "");
                    LLVMBuildStore(b, kind, ThreadLocalAddress(b, PosixFaultKind));
                    if (_isArm64)
                    {
                        // Linux aarch64 ucontext_t: uc_mcontext at +176; regs[30] (LR) at +424, pc at +440.
                        var oldPc = Word(b, uctx, 440, _i64);
                        SetWord(b, uctx, 424, LLVMBuildAdd(b, oldPc, Bytes(4), ""));
                        SetWord(b, uctx, 440, trampAddr);
                    }
                    else
                    {
                        // Linux x86_64 ucontext_t: uc_mcontext.gregs at +40; REG_RSP (15) at +160, REG_RIP (16) at +168.
                        // Push oldRip + 1 so DWARF unwinder's (retAddr - 1) lands inside the faulting function's FDE.
                        var oldRsp = Word(b, uctx, 160, _i64);
                        var oldRip = Word(b, uctx, 168, _i64);
                        var newRsp = LLVMBuildSub(b, oldRsp, Bytes(8), "");
                        LLVMBuildStore(b, LLVMBuildAdd(b, oldRip, Bytes(1), ""), Address(b, newRsp));
                        SetWord(b, uctx, 160, newRsp);
                        SetWord(b, uctx, 168, trampAddr);
                    }
                    LLVMBuildRetVoid(b);
                }
                else
                {
                    var mctx = Word(b, uctx, 48, _ptr);
                    var hasMctx = BlockOf(fn, "convert.mctx");
                    LLVMBuildCondBr(b, LLVMBuildIsNull(b, mctx, ""), doReport, hasMctx);

                    LLVMPositionBuilderAtEnd(b, hasMctx);
                    // Darwin siginfo_t.si_addr is at offset 24 on both arm64 and x86_64.
                    var faultAddr = Word(b, sigInfo, 24, _i64);
                    var isNullAddr = Compare(b, LlvmIntPredicate.ULT, faultAddr, Bytes(65536));
                    var memKind = LLVMBuildSelect(b, isNullAddr, LLVMConstInt(_i32, 1, 0), LLVMConstInt(_i32, 2, 0), "");
                    var kind = LLVMBuildSelect(b, isFpe, LLVMConstInt(_i32, 3, 0), memKind, "");
                    LLVMBuildStore(b, kind, ThreadLocalAddress(b, PosixFaultKind));
                    if (_isArm64)
                    {
                        // Darwin arm64 mcontext: __ss.lr at +256, __ss.pc at +272.
                        var oldPc = Word(b, mctx, 272, _i64);
                        SetWord(b, mctx, 256, LLVMBuildAdd(b, oldPc, Bytes(4), ""));
                        SetWord(b, mctx, 272, trampAddr);
                    }
                    else
                    {
                        // Darwin x86_64 mcontext: __ss.rsp at +72, __ss.rip at +144. Push old rip + 1 so unwinding sees caller frame.
                        var oldRsp = Word(b, mctx, 72, _i64);
                        var oldRip = Word(b, mctx, 144, _i64);
                        var newRsp = LLVMBuildSub(b, oldRsp, Bytes(8), "");
                        LLVMBuildStore(b, LLVMBuildAdd(b, oldRip, Bytes(1), ""), Address(b, newRsp));
                        SetWord(b, mctx, 72, newRsp);
                        SetWord(b, mctx, 144, trampAddr);
                    }
                    LLVMBuildRetVoid(b);
                }

                LLVMPositionBuilderAtEnd(b, doReport);
            }
            var envName = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)Backend.FaultReportVariable.Length + 1), "fault.env");
            LLVMSetLinkage(envName, LlvmLinkage.Internal);
            LLVMSetGlobalConstant(envName, 1);
            var envBytes = Encoding.ASCII.GetBytes(Backend.FaultReportVariable + "\0");
            LLVMSetInitializer(envName, LLVMConstArray2(_i8, [.. envBytes.Select(c => LLVMConstInt(_i8, c, 0))], (ulong)envBytes.Length));
            var envVal = CallIn(b, PosixImport("getenv"), envName);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, envVal, ""), report, checkEnv);

            LLVMPositionBuilderAtEnd(b, checkEnv);
            var c0 = LLVMBuildLoad2(b, _i8, envVal, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, c0, LLVMConstInt(_i8, (byte)'0', 0)), checkZero, report);
            LLVMPositionBuilderAtEnd(b, checkZero);
            var c1 = LLVMBuildLoad2(b, _i8, At(b, envVal, 1), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, c1, LLVMConstInt(_i8, 0, 0)), finish, report);

            LLVMPositionBuilderAtEnd(b, report);
            PosixLock(b, PosixFaultLock);
            WriteLit("Fault report: signal 0x");
            WriteHex(LLVMBuildZExt(b, sig, _i64, ""));
            WriteLit("\n");

            var frames = LLVMBuildAlloca(b, LLVMArrayType2(_ptr, 64), "frames");
            // Darwin Dl_info: { ptr dli_fname (0), ptr dli_fbase (8), ptr dli_sname (16), ptr dli_saddr (24) }.
            var dlInfo = LLVMBuildAlloca(b, LLVMArrayType2(_ptr, 4), "dlinfo");
            var count32 = CallIn(b, PosixImport("backtrace"), frames, LLVMConstInt(_i32, 64, 0));
            var count = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.SGT, count32, LLVMConstInt(_i32, 0, 0), ""),
                LLVMBuildZExt(b, count32, _i64, ""), Bytes(0), "");
            LLVMBuildBr(b, frameLoop);

            LLVMPositionBuilderAtEnd(b, frameLoop);
            var idx = LLVMBuildPhi(b, _i64, "idx");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, idx, count), frameBody, reportDone);

            LLVMPositionBuilderAtEnd(b, frameBody);
            WriteLit("   at ");
            var addrPtr = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, frames, [idx], 1, ""), "");
            var addr = Integer(b, addrPtr);
            LLVMBuildStore(b, LLVMConstNull(_ptr), dlInfo);
            LLVMBuildStore(b, LLVMConstNull(_ptr), At(b, dlInfo, 8));
            LLVMBuildStore(b, LLVMConstNull(_ptr), At(b, dlInfo, 16));
            LLVMBuildStore(b, LLVMConstNull(_ptr), At(b, dlInfo, 24));
            var dlRc = CallIn(b, PosixImport("dladdr"), addrPtr, dlInfo);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, dlRc, LLVMConstInt(_i32, 0, 0)), dlOk, noInfo);

            LLVMPositionBuilderAtEnd(b, dlOk);
            var sname = Word(b, dlInfo, 16, _ptr);
            var fname = Word(b, dlInfo, 0, _ptr);
            LLVMBuildCondBr(b, LLVMBuildIsNotNull(b, sname, ""), hasSym, hasFile);

            LLVMPositionBuilderAtEnd(b, hasSym);
            WriteCStr(sname);
            WriteLit("+0x");
            WriteHex(LLVMBuildSub(b, addr, Integer(b, Word(b, dlInfo, 24, _ptr)), ""));
            var symHasFile = BlockOf(fn, "sym.file");
            var symNoFile = BlockOf(fn, "sym.nofile");
            LLVMBuildCondBr(b, LLVMBuildIsNotNull(b, fname, ""), symHasFile, symNoFile);
            LLVMPositionBuilderAtEnd(b, symHasFile);
            WriteLit(" (");
            WriteCStr(fname);
            WriteLit("+0x");
            WriteHex(LLVMBuildSub(b, addr, Integer(b, Word(b, dlInfo, 8, _ptr)), ""));
            WriteLit(")\n");
            LLVMBuildBr(b, frameNext);
            LLVMPositionBuilderAtEnd(b, symNoFile);
            WriteLit("\n");
            LLVMBuildBr(b, frameNext);

            LLVMPositionBuilderAtEnd(b, hasFile);
            var fileOk = BlockOf(fn, "file.ok");
            LLVMBuildCondBr(b, LLVMBuildIsNotNull(b, fname, ""), fileOk, noInfo);
            LLVMPositionBuilderAtEnd(b, fileOk);
            WriteCStr(fname);
            WriteLit("+0x");
            WriteHex(LLVMBuildSub(b, addr, Integer(b, Word(b, dlInfo, 8, _ptr)), ""));
            WriteLit("\n");
            LLVMBuildBr(b, frameNext);

            LLVMPositionBuilderAtEnd(b, noInfo);
            WriteLit("0x");
            WriteHex(addr);
            WriteLit("\n");
            LLVMBuildBr(b, frameNext);

            LLVMPositionBuilderAtEnd(b, frameNext);
            var nextIdx = LLVMBuildAdd(b, idx, Bytes(1), "");
            LLVMBuildBr(b, frameLoop);
            LLVMAddIncoming(idx, [Bytes(0), nextIdx], [report, frameNext], 2);

            LLVMPositionBuilderAtEnd(b, reportDone);
            PosixUnlock(b, PosixFaultLock);
            LLVMBuildBr(b, finish);

            LLVMPositionBuilderAtEnd(b, finish);
            if (ShouldConvertFaults)
            {
                // Restore SIG_DFL before re-raising when handler was installed without SA_RESETHAND.
                IntPtr dfl;
                if (_isLinux)
                {
                    dfl = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 19), "dfl");
                    LLVMBuildMemSet(b, dfl, LLVMConstInt(_i8, 0, 0), Bytes(152), 8);
                }
                else
                {
                    dfl = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 2), "dfl");
                    LLVMBuildStore(b, LLVMConstNull(_ptr), dfl);
                    LLVMBuildStore(b, Bytes(0), At(b, dfl, 8));
                }
                CallIn(b, PosixImport("sigaction"), sig, dfl, LLVMConstNull(_ptr));
            }
            CallIn(b, PosixImport("raise"), sig);
            CallIn(b, PosixImport("_exit"), LLVMBuildAdd(b, LLVMConstInt(_i32, 128, 0), sig, ""));
            LLVMBuildUnreachable(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixFaultHandler;
    }
}
