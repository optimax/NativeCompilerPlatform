// The runtime kernel's checks of frees under BackendOptions.Trace (Kernel.cs): the freed objects' ring and descriptor, and the
// reports a runtime helper writes to the standard error before the program ends.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    // BackendOptions.Trace's check of frees (TO-DO "Self-Hosting: Stage 1"): a freed object is marked and kept from the
    // heap, a native class object by a descriptor of its own, a counted object by its count, and a second free, retain
    // or release of it is reported, the program ending with FreedExit.
    const int FreedCount = int.MinValue + 7;
    const int FreedExit = 0xDF;
    IntPtr _freedDescriptor;

    /// <summary>
    /// Under BackendOptions.Trace, the last FreedRingSize counted objects freed and where each was freed (the return address
    /// of the release that freed it), in pairs, and the count of them so far.
    /// </summary>
    (IntPtr Ring, IntPtr Next) FreedRing()
    {
        if (_freedRing.Ring != IntPtr.Zero) return _freedRing;
        var ringType = LLVMArrayType2(_ptr, 2 * FreedRingSize);
        var ring = LLVMAddGlobal(llvmModule, ringType, "trace.freed");
        LLVMSetInitializer(ring, LLVMConstNull(ringType));
        LLVMSetLinkage(ring, LlvmLinkage.Internal);
        var next = LLVMAddGlobal(llvmModule, _i64, "trace.freed.next");
        LLVMSetInitializer(next, LLVMConstInt(_i64, 0, 0));
        LLVMSetLinkage(next, LlvmLinkage.Internal);
        return _freedRing = (ring, next);
    }

    const ulong FreedRingSize = 1 << 16;
    (IntPtr Ring, IntPtr Next) _freedRing;

    /// <summary>The descriptor a native class object freed under BackendOptions.Trace has: one of its own, all null.</summary>
    IntPtr FreedDescriptor()
    {
        if (_freedDescriptor != IntPtr.Zero) return _freedDescriptor;
        var descriptorType = LLVMStructTypeInContext(context, [_ptr, _ptr, _ptr, _ptr], 4, 0);
        _freedDescriptor = LLVMAddGlobal(llvmModule, descriptorType, "desc.Freed");
        LLVMSetInitializer(_freedDescriptor, LLVMConstNull(descriptorType));
        LLVMSetGlobalConstant(_freedDescriptor, 1);
        LLVMSetLinkage(_freedDescriptor, LlvmLinkage.Internal);
        return _freedDescriptor;
    }

    /// <summary>
    /// What a runtime helper's check under BackendOptions.Trace writes to the standard error where the builder is: bytes of
    /// a length, a text (UTF-8), an address as sixteen hexadecimal digits, and UTF-16 code units of a count as UTF-8, as the
    /// rest of the line is (a type's name).
    /// </summary>
    (Action<IntPtr, IntPtr> Write, Action<string> Text, Action<IntPtr> Hex, Action<IntPtr, IntPtr> Units) TraceOutput(IntPtr b)
    {
        void Write(IntPtr bytes, IntPtr length) => OsWriteStderr(b, bytes, length);
        void Text(string line)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(line);
            var text = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)bytes.Length), "trace");
            LLVMSetInitializer(text, LLVMConstArray2(_i8, [.. bytes.Select(c => LLVMConstInt(_i8, c, 0))], (ulong)bytes.Length));
            Write(text, LLVMConstInt(_i32, (ulong)bytes.Length, 0));
        }
        void Hex(IntPtr address)
        {
            int count = _ptrSize * 2;
            var digits = LLVMBuildAlloca(b, LLVMArrayType2(_i8, (ulong)count), "hex");
            var value = LLVMBuildPtrToInt(b, address, _iptr, "");
            int topShift = _ptrSize * 8 - 4;
            for (int i = 0; i < count; i++)
            {
                var nibble = LLVMBuildTrunc(b, LLVMBuildAnd(b, LLVMBuildLShr(b, value, PtrInt(topShift - 4 * i), ""), PtrInt(15), ""), _i8, "");
                var digit = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, nibble, LLVMConstInt(_i8, 10, 0), ""),
                    LLVMBuildAdd(b, nibble, LLVMConstInt(_i8, 48, 0), ""), LLVMBuildAdd(b, nibble, LLVMConstInt(_i8, 87, 0), ""), "");
                LLVMBuildStore(b, digit, LLVMBuildGEP2(b, _i8, digits, [PtrInt(i)], 1, ""));
            }
            Write(digits, LLVMConstInt(_i32, (ulong)count, 0));
        }
        // kernel32's WideCharToMultiByte on Windows, or __nc_posix_write_utf16_stderr on Mach-O, so type names write UTF-8.
        void Units(IntPtr units, IntPtr count)
        {
            if (_isPosix)
            {
                CallIn(b, PosixWriteUtf16Stderr(), units, count);
                return;
            }
            var size = LLVMBuildMul(b, count, LLVMConstInt(_i32, 3, 0), "");
            var buffer = LLVMBuildArrayAlloca(b, _i8, size, "utf8");
            var length = CallIn(b, Import("WideCharToMultiByte"),
                LLVMConstInt(_i32, 65001, 0), LLVMConstInt(_i32, 0, 0), units, count, buffer, size, LLVMConstNull(_ptr), LLVMConstNull(_ptr));
            Write(buffer, length);
        }
        return (Write, Text, Hex, Units);
    }

    /// <summary>
    /// In a runtime helper, under BackendOptions.Trace: a counted object whose count says it was freed is reported, ending
    /// the program: where it was called from and where the helper is, as addresses, which the linker's map (`.map` beside
    /// the executable) turns into the calling function, and the object's type name (UTF-8, as the rest of the line).
    /// </summary>
    void CheckNotFreed(IntPtr b, IntPtr fn, IntPtr p, IntPtr count, string what)
    {
        var freed = BlockOf(fn, "freed");
        var live = BlockOf(fn, "live");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, AtomicLoad(b, count), LLVMConstInt(_i32, unchecked((ulong)FreedCount), 1), ""), freed, live);
        LLVMPositionBuilderAtEnd(b, freed);
        var (_, Text, Hex, Units) = TraceOutput(b);
        Text($"{what} of a counted object freed already, from 0x");
        Hex(LLVMBuildCall2(b, LLVMFunctionType(_ptr, [_i32], 1, 0), Intrinsic("llvm.returnaddress", [_ptr]), [LLVMConstInt(_i32, 0, 0)], 1, ""));
        Text(" (the helper at 0x");
        Hex(fn);
        Text("): ");
        // The type's name: the descriptor's third word, a string, its length at 12 and its UTF-16 units at 16.
        var name = LLVMBuildLoad2(b, _ptr, At(b, LLVMBuildLoad2(b, _ptr, p, ""), NameOffset), "");
        Units(At(b, name, PayloadOffset), LLVMBuildLoad2(b, _i32, At(b, name, LengthOffset), ""));
        // Where it was freed: the ring searched from the latest free back, as far as it reaches.
        var (ring, next) = FreedRing();
        var last = LLVMBuildLoad2(b, _i64, next, "");
        var index = LLVMBuildAlloca(b, _i64, "index");
        LLVMBuildStore(b, last, index);
        var search = BlockOf(fn, "search");
        var test = BlockOf(fn, "test");
        var found = BlockOf(fn, "found");
        var end = BlockOf(fn, "end");
        LLVMBuildBr(b, search);
        LLVMPositionBuilderAtEnd(b, search);
        var i = LLVMBuildLoad2(b, _i64, index, "");
        var within = LLVMBuildAnd(b, LLVMBuildICmp(b, LlvmIntPredicate.UGT, i, LLVMConstInt(_i64, 0, 0), ""),
            LLVMBuildICmp(b, LlvmIntPredicate.ULE, LLVMBuildSub(b, last, i, ""), LLVMConstInt(_i64, FreedRingSize - 1, 0), ""), "");
        LLVMBuildCondBr(b, within, test, end);
        LLVMPositionBuilderAtEnd(b, test);
        var previous = LLVMBuildSub(b, i, LLVMConstInt(_i64, 1, 0), "");
        LLVMBuildStore(b, previous, index);
        var slot = LLVMBuildMul(b, LLVMBuildAnd(b, previous, LLVMConstInt(_i64, FreedRingSize - 1, 0), ""), LLVMConstInt(_i64, 2, 0), "");
        var freedObject = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, ring, [slot], 1, ""), "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, freedObject, p, ""), found, search);
        LLVMPositionBuilderAtEnd(b, found);
        Text(", freed from 0x");
        Hex(LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, ring, [LLVMBuildAdd(b, slot, LLVMConstInt(_i64, 1, 0), "")], 1, ""), ""));
        LLVMBuildBr(b, end);
        LLVMPositionBuilderAtEnd(b, end);
        Text(_isPosix ? "\n" : Environment.NewLine);
        OsExitProcess(b, LLVMConstInt(_i32, FreedExit, 0));
        LLVMBuildUnreachable(b);
        LLVMPositionBuilderAtEnd(b, live);
    }

    /// <summary>
    /// In the block just appended (the "kind" block): go on to <paramref name="counted"/> for a string, an array or a box,
    /// whose descriptor's base is desc.Counted, or a counted class's object, whose descriptor's base is tagged in its
    /// lowest bit (TO-DO "Async and Await", the user's answer (b) to question 1), and to <paramref name="other"/> for a native class object, which an object slot
    /// holds without owning it (Plan §4.2). Under BackendOptions.Trace, a helper that names <paramref name="what"/> it does
    /// reports a class object freed already (CheckClassNotFreed).
    /// </summary>
    void CountedOnly(IntPtr b, IntPtr fn, IntPtr p, IntPtr counted, IntPtr other, string? what = null)
    {
        LLVMPositionBuilderAtEnd(b, LLVMGetLastBasicBlock(fn));
        var header = LLVMBuildLoad2(b, _ptr, p, "");
        if (_trace && what is not null) CheckClassNotFreed(b, fn, header, $"{what} of an object slot whose class object was freed already");
        var kind = LLVMBuildLoad2(b, _ptr, header, "");
        var tag = LLVMBuildAnd(b, LLVMBuildPtrToInt(b, kind, _iptr, ""), PtrInt(1), "");
        var countedKind = LLVMBuildOr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, kind, _countedRoot, ""), LLVMBuildICmp(b, LlvmIntPredicate.NE, tag, PtrInt(0), ""), "");
        LLVMBuildCondBr(b, countedKind, counted, other);
    }

    /// <summary>
    /// In __nc_retain or __nc_release, under BackendOptions.Trace: an object slot's native class object that Free has freed
    /// (its descriptor desc.Freed, FreedDescriptor) is reported, ending the program, as CheckNotFreed reports a counted one:
    /// without Trace the helper reads the header of memory the heap has back, and may write to it once a counted object
    /// has it (the root implementation.md's trap "An object slot must not outlive the class object in it"). In __nc_iretain
    /// or __nc_irelease, an object that counts itself, before its own retain or release runs on it (EmitInterfaceCount;
    /// TO-DO "Platform: --trace Checks a Freed Object's Class and Its Own Interface Counting"). The report is what was done,
    /// then where from and the helper's address. The builder goes on in a block of its own.
    /// </summary>
    void CheckClassNotFreed(IntPtr b, IntPtr fn, IntPtr header, string report)
    {
        var freed = BlockOf(fn, "class.freed");
        var live = BlockOf(fn, "class.live");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, header, FreedDescriptor(), ""), freed, live);
        LLVMPositionBuilderAtEnd(b, freed);
        var (_, Text, Hex, _) = TraceOutput(b);
        Text($"{report}, from 0x");
        Hex(LLVMBuildCall2(b, LLVMFunctionType(_ptr, [_i32], 1, 0), Intrinsic("llvm.returnaddress", [_ptr]), [LLVMConstInt(_i32, 0, 0)], 1, ""));
        Text(" (the helper at 0x");
        Hex(fn);
        Text(")" + (_isPosix ? "\n" : Environment.NewLine));
        OsExitProcess(b, LLVMConstInt(_i32, FreedExit, 0));
        LLVMBuildUnreachable(b);
        LLVMPositionBuilderAtEnd(b, live);
    }
}
