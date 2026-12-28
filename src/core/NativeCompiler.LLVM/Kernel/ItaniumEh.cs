// Itanium C++ ABI / DWARF zero-cost exception handling runtime kernel for POSIX targets (macOS and Linux, arm64 and x86_64):
//   - __nc_eh_throw(obj): wraps a Native Compiler Platform exception object in a 48-byte _Unwind_Exception record
//     and calls libSystem's / libgcc_s's _Unwind_RaiseException.
//   - __nc_eh_begin_catch(record): extracts the platform exception object and frees the 48-byte unwind record.
//   - __nc_eh_personality(version, actions, exnClass, exnRecord, ctx): parses LLVM's DWARF LSDA (.gcc_except_table),
//     evaluates typed catch descriptors (__nc_eh_is_instance) and C# Phase-1 `when` filters before inner `finally`
//     cleanups run, and installs landingpad contexts in Phase 2.
//   - __nc_posix_fault_trampoline(): signal-to-exception bridge when FaultsConvert is enabled.
using System.Text;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    const ulong ItaniumExceptionClass = 0x4E43500045480000UL; // "NCP\0EH\0\0"
    const ulong ItaniumClauseMagic = 0x4E435046494C5400UL;    // "NCPFILT\0"

    // Itanium _Unwind_Action flags and _Unwind_Reason_Code values.
    const int UaSearchPhase = 1;
    const int UaCleanupPhase = 2;
    const int UaHandlerFrame = 4;
    const int UaForceUnwind = 8;
    const int UrcHandlerFound = 6;
    const int UrcInstallContext = 7;
    const int UrcContinueUnwind = 8;

    IntPtr _landingPadType, _itaniumClauseType, _ehFrameHead, _posixFaultKind;
    int _itaniumClauseCount;
    (IntPtr Function, IntPtr Type) _ehCleanup, _ehThrow, _ehBeginCatch, _ehPersonality;
    (IntPtr Function, IntPtr Type) _ehReadUleb, _ehReadSleb, _ehReadEncoded, _ehIsInstance, _ehFindFrame;
    (IntPtr Function, IntPtr Type) _posixFaultTrampoline;

    /// <summary>LLVM landingpad result type: { ptr exception_record, i32 selector }.</summary>
    IntPtr LandingPadType => _landingPadType != IntPtr.Zero ? _landingPadType
        : _landingPadType = LLVMStructTypeInContext(context, [_ptr, _i32], 2, 0);

    /// <summary>Constant clause descriptor type: { i64 magic, ptr class_desc_or_null, ptr filter_fn_or_null }.</summary>
    IntPtr ItaniumClauseType => _itaniumClauseType != IntPtr.Zero ? _itaniumClauseType
        : _itaniumClauseType = LLVMStructTypeInContext(context, [_i64, _ptr, _ptr], 3, 0);

    /// <summary>Thread-local head of the stack-allocated frame-node list for Phase-1 C# `when` filters.</summary>
    IntPtr EhFrameHead
    {
        get
        {
            if (_ehFrameHead != IntPtr.Zero) return _ehFrameHead;
            _ehFrameHead = LLVMAddGlobal(llvmModule, _ptr, "__nc_eh_frame_head");
            LLVMSetLinkage(_ehFrameHead, LlvmLinkage.Internal);
            LLVMSetInitializer(_ehFrameHead, LLVMConstNull(_ptr));
            LLVMSetThreadLocal(_ehFrameHead, 1);
            return _ehFrameHead;
        }
    }

    /// <summary>Thread-local fault classification set by PosixFaultHandler before redirecting to __nc_posix_fault_trampoline.</summary>
    IntPtr PosixFaultKind
    {
        get
        {
            if (_posixFaultKind != IntPtr.Zero) return _posixFaultKind;
            _posixFaultKind = LLVMAddGlobal(llvmModule, _i32, "__nc_posix_fault_kind");
            LLVMSetLinkage(_posixFaultKind, LlvmLinkage.Internal);
            LLVMSetInitializer(_posixFaultKind, LLVMConstInt(_i32, 0, 0));
            LLVMSetThreadLocal(_posixFaultKind, 1);
            return _posixFaultKind;
        }
    }

    /// <summary>Emits a constant __nc_eh_clause global referenced by an LLVM landingpad catch clause.</summary>
    IntPtr EmitItaniumClause(IntPtr descOrNull, IntPtr filterOrNull)
    {
        var g = LLVMAddGlobal(llvmModule, ItaniumClauseType, $"__nc_eh_clause.{_itaniumClauseCount++}");
        LLVMSetLinkage(g, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(g, 1);
        LLVMSetInitializer(g, LLVMConstStructInContext(context,
            [LLVMConstInt(_i64, ItaniumClauseMagic, 0), descOrNull, filterOrNull], 3, 0));
        return g;
    }

    /// <summary>__nc_eh_cleanup(reason, record): foreign-EH cleanup callback that frees a 48-byte __nc_eh_record.</summary>
    (IntPtr Function, IntPtr Type) ItaniumEhCleanup()
    {
        if (_ehCleanup.Function != IntPtr.Zero) return _ehCleanup;
        _ehCleanup = RuntimeFunction("__nc_eh_cleanup", _void, [_i32, _ptr]);
        var fn = _ehCleanup.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            CallIn(b, PosixImport("free"), LLVMGetParam(fn, 1));
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehCleanup;
    }

    /// <summary>__nc_eh_throw(exceptionObj): allocates a 48-byte _Unwind_Exception record and invokes _Unwind_RaiseException.</summary>
    (IntPtr Function, IntPtr Type) ItaniumThrow()
    {
        if (_ehThrow.Function != IntPtr.Zero) return _ehThrow;
        var cleanup = ItaniumEhCleanup();
        _ehThrow = RuntimeFunction("__nc_eh_throw", _void, [_ptr]);
        var fn = _ehThrow.Function;
        var obj = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var ok = BlockOf(fn, "ok");
            var fail = BlockOf(fn, "fail");
            LLVMPositionBuilderAtEnd(b, entry);
            var rec = CallIn(b, PosixImport("calloc"), Bytes(1), Bytes(48));
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, rec, ""), fail, ok);
            LLVMPositionBuilderAtEnd(b, fail);
            CallIn(b, PosixImport("abort"));
            LLVMBuildUnreachable(b);
            LLVMPositionBuilderAtEnd(b, ok);
            SetWord(b, rec, 0, Bytes(ItaniumExceptionClass));
            SetWord(b, rec, 8, cleanup.Function);
            SetWord(b, rec, 32, obj);
            SetWord(b, rec, 40, LLVMConstNull(_ptr));
            CallIn(b, PosixImport("_Unwind_RaiseException"), rec);
            // Only reached on _URC_END_OF_STACK (no handler caught the exception).
            CallIn(b, PosixImport("free"), rec);
            var msg = Encoding.UTF8.GetBytes("Unhandled exception\n");
            var g = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)msg.Length), "eh.unhandled");
            LLVMSetLinkage(g, LlvmLinkage.Internal);
            LLVMSetGlobalConstant(g, 1);
            LLVMSetInitializer(g, LLVMConstArray2(_i8, [.. msg.Select(c => LLVMConstInt(_i8, c, 0))], (ulong)msg.Length));
            CallIn(b, PosixImport("write"), LLVMConstInt(_i32, 2, 0), g, Bytes((ulong)msg.Length));
            CallIn(b, PosixImport("_exit"), LLVMConstInt(_i32, 1, 0));
            LLVMBuildUnreachable(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehThrow;
    }

    /// <summary>__nc_eh_begin_catch(record) -> ptr: reads exception_object at +32 and frees the 48-byte unwind record.</summary>
    (IntPtr Function, IntPtr Type) ItaniumBeginCatch()
    {
        if (_ehBeginCatch.Function != IntPtr.Zero) return _ehBeginCatch;
        _ehBeginCatch = RuntimeFunction("__nc_eh_begin_catch", _ptr, [_ptr]);
        var fn = _ehBeginCatch.Function;
        var rec = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var has = BlockOf(fn, "has");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, rec, ""), none, has);
            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
            LLVMPositionBuilderAtEnd(b, has);
            var obj = Word(b, rec, 32, _ptr);
            CallIn(b, PosixImport("free"), rec);
            LLVMBuildRet(b, obj);
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehBeginCatch;
    }

    /// <summary>__nc_eh_read_uleb128(ptr pPtr) -> i64: decodes an unsigned LEB128 value and advances *pPtr.</summary>
    (IntPtr Function, IntPtr Type) ItaniumReadUleb()
    {
        if (_ehReadUleb.Function != IntPtr.Zero) return _ehReadUleb;
        _ehReadUleb = RuntimeFunction("__nc_eh_read_uleb128", _i64, [_ptr]);
        var fn = _ehReadUleb.Function;
        var pPtr = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var start = LLVMBuildLoad2(b, _ptr, pPtr, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var cur = LLVMBuildPhi(b, _ptr, "cur");
            var acc = LLVMBuildPhi(b, _i64, "acc");
            var shift = LLVMBuildPhi(b, _i64, "shift");
            var bv = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i8, cur, ""), _i64, "");
            var nextCur = Offset(b, cur, Bytes(1));
            var low = LLVMBuildAnd(b, bv, Bytes(0x7F), "");
            var nextAcc = LLVMBuildOr(b, acc, LLVMBuildShl(b, low, shift, ""), "");
            var nextShift = LLVMBuildAdd(b, shift, Bytes(7), "");
            var more = Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, bv, Bytes(0x80), ""), Bytes(0));
            LLVMBuildCondBr(b, more, loop, done);
            LLVMAddIncoming(cur, [start, nextCur], [entry, loop], 2);
            LLVMAddIncoming(acc, [Bytes(0), nextAcc], [entry, loop], 2);
            LLVMAddIncoming(shift, [Bytes(0), nextShift], [entry, loop], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildStore(b, nextCur, pPtr);
            LLVMBuildRet(b, nextAcc);
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehReadUleb;
    }

    /// <summary>__nc_eh_read_sleb128(ptr pPtr) -> i64: decodes a signed LEB128 value and advances *pPtr.</summary>
    (IntPtr Function, IntPtr Type) ItaniumReadSleb()
    {
        if (_ehReadSleb.Function != IntPtr.Zero) return _ehReadSleb;
        _ehReadSleb = RuntimeFunction("__nc_eh_read_sleb128", _i64, [_ptr]);
        var fn = _ehReadSleb.Function;
        var pPtr = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var done = BlockOf(fn, "done");
            var signExt = BlockOf(fn, "signext");
            var finish = BlockOf(fn, "finish");
            LLVMPositionBuilderAtEnd(b, entry);
            var start = LLVMBuildLoad2(b, _ptr, pPtr, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var cur = LLVMBuildPhi(b, _ptr, "cur");
            var acc = LLVMBuildPhi(b, _i64, "acc");
            var shift = LLVMBuildPhi(b, _i64, "shift");
            var bv = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i8, cur, ""), _i64, "");
            var nextCur = Offset(b, cur, Bytes(1));
            var low = LLVMBuildAnd(b, bv, Bytes(0x7F), "");
            var nextAcc = LLVMBuildOr(b, acc, LLVMBuildShl(b, low, shift, ""), "");
            var nextShift = LLVMBuildAdd(b, shift, Bytes(7), "");
            var more = Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, bv, Bytes(0x80), ""), Bytes(0));
            LLVMBuildCondBr(b, more, loop, done);
            LLVMAddIncoming(cur, [start, nextCur], [entry, loop], 2);
            LLVMAddIncoming(acc, [Bytes(0), nextAcc], [entry, loop], 2);
            LLVMAddIncoming(shift, [Bytes(0), nextShift], [entry, loop], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildStore(b, nextCur, pPtr);
            var neg = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.ULT, nextShift, Bytes(64)),
                Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, bv, Bytes(0x40), ""), Bytes(0)), "");
            LLVMBuildCondBr(b, neg, signExt, finish);
            LLVMPositionBuilderAtEnd(b, signExt);
            var extended = LLVMBuildOr(b, nextAcc, LLVMBuildShl(b, Bytes(ulong.MaxValue), nextShift, ""), "");
            LLVMBuildBr(b, finish);
            LLVMPositionBuilderAtEnd(b, finish);
            var res = LLVMBuildPhi(b, _i64, "res");
            LLVMAddIncoming(res, [nextAcc, extended], [done, signExt], 2);
            LLVMBuildRet(b, res);
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehReadSleb;
    }

    /// <summary>__nc_eh_read_encoded(ptr pPtr, i8 enc) -> i64: decodes a DWARF DW_EH_PE_* pointer (including pcrel & indirect).</summary>
    (IntPtr Function, IntPtr Type) ItaniumReadEncoded()
    {
        if (_ehReadEncoded.Function != IntPtr.Zero) return _ehReadEncoded;
        var readUleb = ItaniumReadUleb();
        var readSleb = ItaniumReadSleb();
        _ehReadEncoded = RuntimeFunction("__nc_eh_read_encoded", _i64, [_ptr, _i8]);
        var fn = _ehReadEncoded.Function;
        var (pPtr, enc) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var retZero = BlockOf(fn, "ret.zero");
            var fmtSwitch = BlockOf(fn, "fmt");
            var fmtAbs = BlockOf(fn, "fmt.abs");
            var fmtUleb = BlockOf(fn, "fmt.uleb");
            var fmtU2 = BlockOf(fn, "fmt.u2");
            var fmtU4 = BlockOf(fn, "fmt.u4");
            var fmtSleb = BlockOf(fn, "fmt.sleb");
            var fmtS2 = BlockOf(fn, "fmt.s2");
            var fmtS4 = BlockOf(fn, "fmt.s4");
            var apply = BlockOf(fn, "apply");
            var addPc = BlockOf(fn, "apply.pcrel");
            var checkInd = BlockOf(fn, "check.ind");
            var doInd = BlockOf(fn, "do.ind");
            var done = BlockOf(fn, "done");

            LLVMPositionBuilderAtEnd(b, entry);
            var omit = Compare(b, LlvmIntPredicate.EQ, enc, LLVMConstInt(_i8, 0xFF, 0));
            var fieldPtr = LLVMBuildLoad2(b, _ptr, pPtr, "field");
            var fieldAddr = Integer(b, fieldPtr);
            LLVMBuildCondBr(b, omit, retZero, fmtSwitch);

            LLVMPositionBuilderAtEnd(b, retZero);
            LLVMBuildRet(b, Bytes(0));

            LLVMPositionBuilderAtEnd(b, fmtSwitch);
            var fmt = LLVMBuildAnd(b, enc, LLVMConstInt(_i8, 0x0F, 0), "fmt");
            var sw = LLVMBuildSwitch(b, fmt, fmtAbs, 8);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x00, 0), fmtAbs);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x01, 0), fmtUleb);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x02, 0), fmtU2);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x03, 0), fmtU4);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x04, 0), fmtAbs);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x09, 0), fmtSleb);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x0A, 0), fmtS2);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x0B, 0), fmtS4);
            LLVMAddCase(sw, LLVMConstInt(_i8, 0x0C, 0), fmtAbs);

            LLVMPositionBuilderAtEnd(b, fmtAbs);
            var vAbs = LLVMBuildLoad2(b, _i64, fieldPtr, "");
            LLVMSetAlignment(vAbs, 1);
            LLVMBuildStore(b, Offset(b, fieldPtr, Bytes(8)), pPtr);
            LLVMBuildBr(b, apply);

            LLVMPositionBuilderAtEnd(b, fmtUleb);
            var vUleb = CallIn(b, readUleb, pPtr);
            LLVMBuildBr(b, apply);

            LLVMPositionBuilderAtEnd(b, fmtU2);
            var ldU2 = LLVMBuildLoad2(b, _i16, fieldPtr, "");
            LLVMSetAlignment(ldU2, 1);
            var vU2 = LLVMBuildZExt(b, ldU2, _i64, "");
            LLVMBuildStore(b, Offset(b, fieldPtr, Bytes(2)), pPtr);
            LLVMBuildBr(b, apply);

            LLVMPositionBuilderAtEnd(b, fmtU4);
            var ldU4 = LLVMBuildLoad2(b, _i32, fieldPtr, "");
            LLVMSetAlignment(ldU4, 1);
            var vU4 = LLVMBuildZExt(b, ldU4, _i64, "");
            LLVMBuildStore(b, Offset(b, fieldPtr, Bytes(4)), pPtr);
            LLVMBuildBr(b, apply);

            LLVMPositionBuilderAtEnd(b, fmtSleb);
            var vSleb = CallIn(b, readSleb, pPtr);
            LLVMBuildBr(b, apply);

            LLVMPositionBuilderAtEnd(b, fmtS2);
            var ldS2 = LLVMBuildLoad2(b, _i16, fieldPtr, "");
            LLVMSetAlignment(ldS2, 1);
            var vS2 = LLVMBuildSExt(b, ldS2, _i64, "");
            LLVMBuildStore(b, Offset(b, fieldPtr, Bytes(2)), pPtr);
            LLVMBuildBr(b, apply);

            LLVMPositionBuilderAtEnd(b, fmtS4);
            var ldS4 = LLVMBuildLoad2(b, _i32, fieldPtr, "");
            LLVMSetAlignment(ldS4, 1);
            var vS4 = LLVMBuildSExt(b, ldS4, _i64, "");
            LLVMBuildStore(b, Offset(b, fieldPtr, Bytes(4)), pPtr);
            LLVMBuildBr(b, apply);

            LLVMPositionBuilderAtEnd(b, apply);
            var raw = LLVMBuildPhi(b, _i64, "raw");
            LLVMAddIncoming(raw, [vAbs, vUleb, vU2, vU4, vSleb, vS2, vS4],
                [fmtAbs, fmtUleb, fmtU2, fmtU4, fmtSleb, fmtS2, fmtS4], 7);
            // DWARF rule: an encoded raw value of 0 stays 0 (never pcrel/indirect dereferenced).
            var isZero = Compare(b, LlvmIntPredicate.EQ, raw, Bytes(0));
            var app = LLVMBuildAnd(b, enc, LLVMConstInt(_i8, 0x70, 0), "app");
            var isPcRel = LLVMBuildAnd(b, LLVMBuildNot(b, isZero, ""), Compare(b, LlvmIntPredicate.EQ, app, LLVMConstInt(_i8, 0x10, 0)), "");
            LLVMBuildCondBr(b, isPcRel, addPc, checkInd);

            LLVMPositionBuilderAtEnd(b, addPc);
            var pcVal = LLVMBuildAdd(b, fieldAddr, raw, "");
            LLVMBuildBr(b, checkInd);

            LLVMPositionBuilderAtEnd(b, checkInd);
            var applied = LLVMBuildPhi(b, _i64, "applied");
            LLVMAddIncoming(applied, [raw, pcVal], [apply, addPc], 2);
            var isInd = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.NE, applied, Bytes(0)),
                Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, enc, LLVMConstInt(_i8, 0x80, 0), ""), LLVMConstInt(_i8, 0, 0)), "");
            LLVMBuildCondBr(b, isInd, doInd, done);

            LLVMPositionBuilderAtEnd(b, doInd);
            var deref = LLVMBuildLoad2(b, _i64, Address(b, applied), "");
            LLVMBuildBr(b, done);

            LLVMPositionBuilderAtEnd(b, done);
            var finalVal = LLVMBuildPhi(b, _i64, "final");
            LLVMAddIncoming(finalVal, [applied, deref], [checkInd, doInd], 2);
            LLVMBuildRet(b, finalVal);
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehReadEncoded;
    }

    /// <summary>__nc_eh_is_instance(obj, targetDesc) -> i1: walks the object's descriptor base chain at offset 0.</summary>
    (IntPtr Function, IntPtr Type) ItaniumIsInstance()
    {
        if (_ehIsInstance.Function != IntPtr.Zero) return _ehIsInstance;
        _ehIsInstance = RuntimeFunction("__nc_eh_is_instance", _i1, [_ptr, _ptr]);
        var fn = _ehIsInstance.Function;
        var (obj, target) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var start = BlockOf(fn, "start");
            var loop = BlockOf(fn, "loop");
            var check = BlockOf(fn, "check");
            var step = BlockOf(fn, "step");
            var yes = BlockOf(fn, "yes");
            var no = BlockOf(fn, "no");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, obj, ""), no, start);
            LLVMPositionBuilderAtEnd(b, start);
            var first = LLVMBuildLoad2(b, _ptr, obj, "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var cur = LLVMBuildPhi(b, _ptr, "cur");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, cur, ""), no, check);
            LLVMPositionBuilderAtEnd(b, check);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, Integer(b, cur), Integer(b, target)), yes, step);
            LLVMPositionBuilderAtEnd(b, step);
            // Strip low bit (counted class tag) before walking base pointer at offset 0.
            var rawBase = LLVMBuildLoad2(b, _ptr, cur, "");
            var cleanBase = Address(b, LLVMBuildAnd(b, Integer(b, rawBase), Bytes(~1UL), ""));
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(cur, [first, cleanBase], [start, step], 2);
            LLVMPositionBuilderAtEnd(b, yes);
            LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
            LLVMPositionBuilderAtEnd(b, no);
            LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehIsInstance;
    }

    /// <summary>__nc_eh_find_frame(funcAddr, cfa) -> ptr: finds the active __nc_eh_frame_node's env pointer for a Phase-1 filter.</summary>
    (IntPtr Function, IntPtr Type) ItaniumFindFrame()
    {
        if (_ehFindFrame.Function != IntPtr.Zero) return _ehFindFrame;
        _ehFindFrame = RuntimeFunction("__nc_eh_find_frame", _ptr, [_i64, _i64]);
        var fn = _ehFindFrame.Function;
        var (funcAddr, cfa) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var check = BlockOf(fn, "check");
            var step = BlockOf(fn, "step");
            var found = BlockOf(fn, "found");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entry);
            var head = LLVMBuildLoad2(b, _ptr, ThreadLocalAddress(b, EhFrameHead), "");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var node = LLVMBuildPhi(b, _ptr, "node");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, node, ""), none, check);
            LLVMPositionBuilderAtEnd(b, check);
            // Stack grows down on both arm64 and x86_64. On both macOS (Apple libunwind) and Linux (GNU libgcc_s),
            // _Unwind_GetCFA returns this activation's SP at the call site (strictly below its stack-allocated
            // __nc_eh_frame_node), whereas any inner recursive activation's node sits below this activation's SP.
            // Walking from innermost to outermost, the first node with node->func == funcAddr and node >= cfa
            // belongs to this activation.
            var nFunc = Integer(b, Word(b, node, 8, _ptr));
            var sameFunc = Compare(b, LlvmIntPredicate.EQ, nFunc, funcAddr);
            var inOrAboveSp = LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, cfa, Bytes(0)),
                Compare(b, LlvmIntPredicate.UGE, Integer(b, node), cfa), "");
            LLVMBuildCondBr(b, LLVMBuildAnd(b, sameFunc, inOrAboveSp, ""), found, step);
            LLVMPositionBuilderAtEnd(b, step);
            var prev = Word(b, node, 0, _ptr);
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(node, [head, prev], [entry, step], 2);
            LLVMPositionBuilderAtEnd(b, found);
            LLVMBuildRet(b, node);
            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehFindFrame;
    }

    /// <summary>
    /// __nc_eh_personality(version, actions, exceptionClass, exceptionObject, context) -> _Unwind_Reason_Code:
    /// two-phase Itanium / DWARF LSDA personality for Native Compiler Platform on POSIX (macOS and Linux, arm64 and x86_64).
    /// </summary>
    (IntPtr Function, IntPtr Type) ItaniumPersonality()
    {
        if (_ehPersonality.Function != IntPtr.Zero) return _ehPersonality;
        var readUleb = ItaniumReadUleb();
        var readSleb = ItaniumReadSleb();
        var readEnc = ItaniumReadEncoded();
        var isInst = ItaniumIsInstance();
        var findFrame = ItaniumFindFrame();
        _ehPersonality = RuntimeFunction("__nc_eh_personality", _i32, [_i32, _i32, _i64, _ptr, _ptr]);
        var fn = _ehPersonality.Function;
        var (version, actions, exnClass, exnObj, ctx) =
            (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2), LLVMGetParam(fn, 3), LLVMGetParam(fn, 4));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var hasLsda = BlockOf(fn, "has.lsda");
            var readLpStart = BlockOf(fn, "read.lpstart");
            var afterLpStart = BlockOf(fn, "after.lpstart");
            var readTtype = BlockOf(fn, "read.ttype");
            var afterTtype = BlockOf(fn, "after.ttype");
            var csLoop = BlockOf(fn, "cs.loop");
            var csBody = BlockOf(fn, "cs.body");
            var csMatch = BlockOf(fn, "cs.match");
            var csCleanupOnly = BlockOf(fn, "cs.cleanup");
            var actStart = BlockOf(fn, "act.start");
            var actLoop = BlockOf(fn, "act.loop");
            var actIsCleanup = BlockOf(fn, "act.cleanup");
            var actCatch = BlockOf(fn, "act.catch");
            var actCheckPhase = BlockOf(fn, "act.phase");
            var actPhase1 = BlockOf(fn, "act.p1");
            var actP1CheckClause = BlockOf(fn, "act.p1.clause");
            var actP1CheckMagic = BlockOf(fn, "act.p1.magic");
            var actP1CheckDesc = BlockOf(fn, "act.p1.desc");
            var actP1CheckFilter = BlockOf(fn, "act.p1.filter");
            var actP1RunFilter = BlockOf(fn, "act.p1.runfilter");
            var actP1RawDesc = BlockOf(fn, "act.p1.rawdesc");
            var actP1Accept = BlockOf(fn, "act.p1.accept");
            var actPhase2 = BlockOf(fn, "act.p2");
            var actNext = BlockOf(fn, "act.next");
            var actEnd = BlockOf(fn, "act.end");
            var install = BlockOf(fn, "install");
            var cont = BlockOf(fn, "cont");

            LLVMPositionBuilderAtEnd(b, entry);
            var pSlot = LLVMBuildAlloca(b, _ptr, "p");
            var ttPtrSlot = LLVMBuildAlloca(b, _ptr, "tt.p");
            var badVer = Compare(b, LlvmIntPredicate.NE, version, LLVMConstInt(_i32, 1, 0));
            var lsda = CallIn(b, PosixImport("_Unwind_GetLanguageSpecificData"), ctx);
            LLVMBuildCondBr(b, LLVMBuildOr(b, badVer, LLVMBuildIsNull(b, lsda, ""), ""), cont, hasLsda);

            LLVMPositionBuilderAtEnd(b, hasLsda);
            var regionStart = CallIn(b, PosixImport("_Unwind_GetRegionStart"), ctx);
            var ip = LLVMBuildSub(b, CallIn(b, PosixImport("_Unwind_GetIP"), ctx), Bytes(1), "ip");
            var lpStartEnc = LLVMBuildLoad2(b, _i8, lsda, "lp.enc");
            LLVMBuildStore(b, Offset(b, lsda, Bytes(1)), pSlot);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, lpStartEnc, LLVMConstInt(_i8, 0xFF, 0)), readLpStart, afterLpStart);

            LLVMPositionBuilderAtEnd(b, readLpStart);
            var customLpStart = CallIn(b, readEnc, pSlot, lpStartEnc);
            LLVMBuildBr(b, afterLpStart);

            LLVMPositionBuilderAtEnd(b, afterLpStart);
            var lpStart = LLVMBuildPhi(b, _i64, "lp.start");
            LLVMAddIncoming(lpStart, [regionStart, customLpStart], [hasLsda, readLpStart], 2);
            var pAfterLp = LLVMBuildLoad2(b, _ptr, pSlot, "");
            var ttEnc = LLVMBuildLoad2(b, _i8, pAfterLp, "tt.enc");
            LLVMBuildStore(b, Offset(b, pAfterLp, Bytes(1)), pSlot);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, ttEnc, LLVMConstInt(_i8, 0xFF, 0)), readTtype, afterTtype);

            LLVMPositionBuilderAtEnd(b, readTtype);
            var ttOff = CallIn(b, readUleb, pSlot);
            var ttEndComputed = Offset(b, LLVMBuildLoad2(b, _ptr, pSlot, ""), ttOff);
            LLVMBuildBr(b, afterTtype);

            LLVMPositionBuilderAtEnd(b, afterTtype);
            var ttEnd = LLVMBuildPhi(b, _ptr, "tt.end");
            LLVMAddIncoming(ttEnd, [LLVMConstNull(_ptr), ttEndComputed], [afterLpStart, readTtype], 2);
            // Type table entry byte stride from low nibble of ttEnc (0x03/0x0B -> 4, 0x02/0x0A -> 2, else 8).
            var ttFmt = LLVMBuildAnd(b, ttEnc, LLVMConstInt(_i8, 0x0F, 0), "");
            var is4 = LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, ttFmt, LLVMConstInt(_i8, 0x03, 0)),
                Compare(b, LlvmIntPredicate.EQ, ttFmt, LLVMConstInt(_i8, 0x0B, 0)), "");
            var is2 = LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, ttFmt, LLVMConstInt(_i8, 0x02, 0)),
                Compare(b, LlvmIntPredicate.EQ, ttFmt, LLVMConstInt(_i8, 0x0A, 0)), "");
            var ttStride = LLVMBuildSelect(b, is4, Bytes(4), LLVMBuildSelect(b, is2, Bytes(2), Bytes(8), ""), "tt.stride");

            var pAtCs = LLVMBuildLoad2(b, _ptr, pSlot, "");
            var csEnc = LLVMBuildLoad2(b, _i8, pAtCs, "cs.enc");
            LLVMBuildStore(b, Offset(b, pAtCs, Bytes(1)), pSlot);
            var csLen = CallIn(b, readUleb, pSlot);
            var csStartPtr = LLVMBuildLoad2(b, _ptr, pSlot, "");
            var csEndPtr = Offset(b, csStartPtr, csLen);
            var actionTable = csEndPtr;
            LLVMBuildBr(b, csLoop);

            // Walk call-site table until we find [regionStart + csStart, regionStart + csStart + csSize) containing ip.
            LLVMPositionBuilderAtEnd(b, csLoop);
            var pCs = LLVMBuildLoad2(b, _ptr, pSlot, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, Integer(b, pCs), Integer(b, csEndPtr)), csBody, cont);

            LLVMPositionBuilderAtEnd(b, csBody);
            var csStart = CallIn(b, readEnc, pSlot, csEnc);
            var csSize = CallIn(b, readEnc, pSlot, csEnc);
            var csLp = CallIn(b, readEnc, pSlot, csEnc);
            var csAction = CallIn(b, readUleb, pSlot);
            var rangeStart = LLVMBuildAdd(b, regionStart, csStart, "");
            var rangeEnd = LLVMBuildAdd(b, rangeStart, csSize, "");
            var inRange = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, ip, rangeStart), Compare(b, LlvmIntPredicate.ULT, ip, rangeEnd), "");
            LLVMBuildCondBr(b, inRange, csMatch, csLoop);

            LLVMPositionBuilderAtEnd(b, csMatch);
            var lpAddr = LLVMBuildAdd(b, lpStart, csLp, "lp.addr");
            var isSearch = Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, actions, LLVMConstInt(_i32, UaSearchPhase, 0), ""), LLVMConstInt(_i32, 0, 0));
            var isCleanup = Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, actions, LLVMConstInt(_i32, UaCleanupPhase, 0), ""), LLVMConstInt(_i32, 0, 0));
            var isHandlerFrame = Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, actions, LLVMConstInt(_i32, UaHandlerFrame, 0), ""), LLVMConstInt(_i32, 0, 0));
            var isForce = Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, actions, LLVMConstInt(_i32, UaForceUnwind, 0), ""), LLVMConstInt(_i32, 0, 0));
            var isOurs = Compare(b, LlvmIntPredicate.EQ, exnClass, Bytes(ItaniumExceptionClass));
            var noLp = Compare(b, LlvmIntPredicate.EQ, csLp, Bytes(0));
            var hasLp = BlockOf(fn, "cs.haslp");
            LLVMBuildCondBr(b, noLp, cont, hasLp);

            LLVMPositionBuilderAtEnd(b, hasLp);
            var noAction = Compare(b, LlvmIntPredicate.EQ, csAction, Bytes(0));
            LLVMBuildCondBr(b, noAction, csCleanupOnly, actStart);

            // Cleanup-only call site (finally with no enclosing catch in this function).
            LLVMPositionBuilderAtEnd(b, csCleanupOnly);
            LLVMBuildCondBr(b, isSearch, cont, install);

            // Walk action chain starting at actionTable + (csAction - 1).
            LLVMPositionBuilderAtEnd(b, actStart);
            var firstAct = Offset(b, actionTable, LLVMBuildSub(b, csAction, Bytes(1), ""));
            LLVMBuildBr(b, actLoop);

            LLVMPositionBuilderAtEnd(b, actLoop);
            var actPtr = LLVMBuildPhi(b, _ptr, "act.ptr");
            var sawCleanup = LLVMBuildPhi(b, _i1, "saw.cleanup");
            LLVMBuildStore(b, actPtr, pSlot);
            var ttypeIdx = CallIn(b, readSleb, pSlot);
            var nextOffPtr = LLVMBuildLoad2(b, _ptr, pSlot, "");
            var nextActOff = CallIn(b, readSleb, pSlot);
            var isZeroType = Compare(b, LlvmIntPredicate.EQ, ttypeIdx, Bytes(0));
            LLVMBuildCondBr(b, isZeroType, actIsCleanup, actCatch);

            LLVMPositionBuilderAtEnd(b, actIsCleanup);
            LLVMBuildBr(b, actNext);

            LLVMPositionBuilderAtEnd(b, actCatch);
            var canCatch = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.SGT, ttypeIdx, Bytes(0)),
                LLVMBuildAnd(b, isOurs, LLVMBuildNot(b, isForce, ""), ""), "");
            LLVMBuildCondBr(b, canCatch, actCheckPhase, actNext);

            LLVMPositionBuilderAtEnd(b, actCheckPhase);
            // Decode clause pointer from type table at ttEnd - ttypeIdx * ttStride.
            var ttOffBytes = LLVMBuildSub(b, Bytes(0), LLVMBuildMul(b, ttypeIdx, ttStride, ""), "");
            LLVMBuildStore(b, Offset(b, ttEnd, ttOffBytes), ttPtrSlot);
            var clauseAddr = CallIn(b, readEnc, ttPtrSlot, ttEnc);
            var clausePtr = Address(b, clauseAddr);
            LLVMBuildCondBr(b, isSearch, actPhase1, actPhase2);

            // Phase 1: check descriptor match + optional Phase-1 C# `when` filter.
            LLVMPositionBuilderAtEnd(b, actPhase1);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, clausePtr, ""), actP1Accept, actP1CheckClause);

            LLVMPositionBuilderAtEnd(b, actP1CheckClause);
            var platObj = Word(b, exnObj, 32, _ptr);
            var firstWord = Word(b, clausePtr, 0, _i64);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, firstWord, Bytes(ItaniumClauseMagic)), actP1CheckMagic, actP1RawDesc);

            LLVMPositionBuilderAtEnd(b, actP1CheckMagic);
            var descPtr = Word(b, clausePtr, 8, _ptr);
            var filterPtr = Word(b, clausePtr, 16, _ptr);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, descPtr, ""), actP1CheckFilter, actP1CheckDesc);

            LLVMPositionBuilderAtEnd(b, actP1CheckDesc);
            var descOk = CallIn(b, isInst, platObj, descPtr);
            LLVMBuildCondBr(b, descOk, actP1CheckFilter, actNext);

            LLVMPositionBuilderAtEnd(b, actP1CheckFilter);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, filterPtr, ""), actP1Accept, actP1RunFilter);

            LLVMPositionBuilderAtEnd(b, actP1RunFilter);
            var cfa = CallIn(b, PosixImport("_Unwind_GetCFA"), ctx);
            var frameNode = CallIn(b, findFrame, regionStart, cfa);
            var hasEnv = BlockOf(fn, "act.p1.hasenv");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, frameNode, ""), actNext, hasEnv);
            LLVMPositionBuilderAtEnd(b, hasEnv);
            var frameEnv = Word(b, frameNode, 16, _ptr);
            var frameAt = Word(b, frameNode, 24, _i64);
            var filterType = LLVMFunctionType(_i32, [_ptr, _ptr, _i64], 3, 0);
            var filterRes = LLVMBuildCall2(b, filterType, filterPtr, [platObj, frameEnv, frameAt], 3, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, filterRes, LLVMConstInt(_i32, 0, 0)), actP1Accept, actNext);

            LLVMPositionBuilderAtEnd(b, actP1RawDesc);
            var rawOk = CallIn(b, isInst, platObj, clausePtr);
            LLVMBuildCondBr(b, rawOk, actP1Accept, actNext);

            LLVMPositionBuilderAtEnd(b, actP1Accept);
            SetWord(b, exnObj, 40, clausePtr);
            LLVMBuildRet(b, LLVMConstInt(_i32, UrcHandlerFound, 0));

            // Phase 2: if _UA_HANDLER_FRAME, match the clause won in Phase 1 (never re-running `when` filters!).
            LLVMPositionBuilderAtEnd(b, actPhase2);
            var matched = Word(b, exnObj, 40, _ptr);
            var p2Match = LLVMBuildAnd(b, isHandlerFrame,
                LLVMBuildOr(b, LLVMBuildIsNull(b, clausePtr, ""), Compare(b, LlvmIntPredicate.EQ, Integer(b, clausePtr), Integer(b, matched)), ""), "");
            LLVMBuildCondBr(b, p2Match, install, actNext);

            LLVMPositionBuilderAtEnd(b, actNext);
            var nextSawCleanup = LLVMBuildPhi(b, _i1, "next.cleanup");
            LLVMAddIncoming(nextSawCleanup,
                [LLVMConstInt(_i1, 1, 0), sawCleanup, sawCleanup, sawCleanup, sawCleanup, sawCleanup, sawCleanup],
                [actIsCleanup, actCatch, actP1CheckDesc, actP1RunFilter, hasEnv, actP1RawDesc, actPhase2], 7);
            var hasNextAct = Compare(b, LlvmIntPredicate.NE, nextActOff, Bytes(0));
            var nextActPtr = Offset(b, nextOffPtr, nextActOff);
            LLVMBuildCondBr(b, hasNextAct, actLoop, actEnd);
            LLVMAddIncoming(actPtr, [firstAct, nextActPtr], [actStart, actNext], 2);
            LLVMAddIncoming(sawCleanup, [LLVMConstInt(_i1, 0, 0), nextSawCleanup], [actStart, actNext], 2);

            LLVMPositionBuilderAtEnd(b, actEnd);
            var doCleanup = LLVMBuildAnd(b, nextSawCleanup, isCleanup, "");
            LLVMBuildCondBr(b, doCleanup, install, cont);

            // Install landingpad context: GR0 = exnObj, GR1 = selector (0 for cleanup, ttypeIdx for catch), IP = lpAddr.
            LLVMPositionBuilderAtEnd(b, install);
            var sel = LLVMBuildPhi(b, _i64, "sel");
            LLVMAddIncoming(sel, [Bytes(0), ttypeIdx, Bytes(0)], [csCleanupOnly, actPhase2, actEnd], 3);
            CallIn(b, PosixImport("_Unwind_SetGR"), ctx, LLVMConstInt(_i32, 0, 0), Integer(b, exnObj));
            CallIn(b, PosixImport("_Unwind_SetGR"), ctx, LLVMConstInt(_i32, 1, 0), sel);
            CallIn(b, PosixImport("_Unwind_SetIP"), ctx, lpAddr);
            LLVMBuildRet(b, LLVMConstInt(_i32, UrcInstallContext, 0));

            LLVMPositionBuilderAtEnd(b, cont);
            LLVMBuildRet(b, LLVMConstInt(_i32, UrcContinueUnwind, 0));
        }
        finally { LLVMDisposeBuilder(b); }
        return _ehPersonality;
    }

    /// <summary>
    /// __nc_posix_fault_trampoline(): invoked when PosixFaultHandler redirects a SIGSEGV/SIGBUS/SIGFPE in a module
    /// with FaultsConvert; constructs the module's NullReference, AccessViolation, or DivideByZero exception and
    /// throws it via ItaniumThrow.
    /// </summary>
    (IntPtr Function, IntPtr Type) PosixFaultTrampoline()
    {
        if (_posixFaultTrampoline.Function != IntPtr.Zero) return _posixFaultTrampoline;
        _posixFaultTrampoline = RuntimeFunction("__nc_posix_fault_trampoline", _void, []);
        var fn = _posixFaultTrampoline.Function;
        LLVMAddAttributeAtIndex(fn, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        if (!_isArm64)
            LLVMAddAttributeAtIndex(fn, unchecked((uint)-1), LLVMCreateStringAttribute(context, "stackrealign", 12, "", 0));
        var throwFn = ItaniumThrow();
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var onNull = BlockOf(fn, "fault.null");
            var onAv = BlockOf(fn, "fault.av");
            var onDiv = BlockOf(fn, "fault.div");
            var fallback = BlockOf(fn, "fault.abort");

            void EmitRaiseFailure(Failure failure)
            {
                if (!module.Failures.TryGetValue(failure, out var fc) || !_classes.TryGetValue(fc.Class, out var info)
                    || !_functions.TryGetValue(fc.Constructor, out var ctor))
                {
                    LLVMBuildBr(b, fallback);
                    return;
                }
                var inst = OsHeapAllocZero(b, Bytes(InstanceSize(info)));
                var ok = BlockOf(fn, "alloc.ok." + failure);
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, inst, ""), fallback, ok);
                LLVMPositionBuilderAtEnd(b, ok);
                LLVMBuildStore(b, info.Descriptor, LLVMBuildStructGEP2(b, info.Struct, inst, 0, ""));
                if (info.Def.Counted)
                {
                    EnsureRuntime();
                    LLVMBuildStore(b, Bytes(1), LLVMBuildStructGEP2(b, info.Struct, inst, 1, ""));
                    LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Add, Live, LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.Monotonic, 0);
                }
                LLVMBuildCall2(b, ctor.Type, ctor.Value, [inst], 1, "");
                CallIn(b, throwFn, inst);
                LLVMBuildUnreachable(b);
            }

            LLVMPositionBuilderAtEnd(b, entry);
            var kind = LLVMBuildLoad2(b, _i32, ThreadLocalAddress(b, PosixFaultKind), "kind");
            var sw = LLVMBuildSwitch(b, kind, fallback, 3);
            LLVMAddCase(sw, LLVMConstInt(_i32, 1, 0), onNull);
            LLVMAddCase(sw, LLVMConstInt(_i32, 2, 0), onAv);
            LLVMAddCase(sw, LLVMConstInt(_i32, 3, 0), onDiv);

            LLVMPositionBuilderAtEnd(b, onNull);
            EmitRaiseFailure(Failure.NullReference);
            LLVMPositionBuilderAtEnd(b, onAv);
            EmitRaiseFailure(Failure.AccessViolation);
            LLVMPositionBuilderAtEnd(b, onDiv);
            EmitRaiseFailure(Failure.DivideByZero);

            LLVMPositionBuilderAtEnd(b, fallback);
            CallIn(b, PosixImport("abort"));
            LLVMBuildUnreachable(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _posixFaultTrampoline;
    }
}
