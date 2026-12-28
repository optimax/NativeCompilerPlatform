// The runtime kernel's strings (Kernel.cs; Documents/architecture/strings-and-lifetime-v1-draft.md): __nc_string_new, __nc_concat
// and __nc_string_equals.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>__nc_string_new(n): a string of n code units with a count of one and its NUL; the units are not written.</summary>
    void EmitStringNew(IntPtr b)
    {
        var fn = _stringNew.Function;
        var n = LLVMGetParam(fn, 0);
        var entry = BlockOf(fn, "entry");
        var ok = BlockOf(fn, "ok");
        var fail = BlockOf(fn, "fail");
        LLVMPositionBuilderAtEnd(b, entry);
        var units = LLVMBuildZExt(b, n, _i64, "");
        var size = LLVMBuildAdd(b, LLVMConstInt(_i64, 16 + 2, 0), LLVMBuildMul(b, units, LLVMConstInt(_i64, 2, 0), ""), "");
        var p = OsHeapAlloc(b, size);
        LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), fail, ok);
        LLVMPositionBuilderAtEnd(b, ok);
        LLVMBuildStore(b, _stringDescriptor, p);
        LLVMBuildStore(b, LLVMConstInt(_i32, 1, 0), At(b, p, CountOffset));
        LLVMBuildStore(b, n, At(b, p, LengthOffset));
        if (_isX86) LLVMBuildStore(b, LLVMConstInt(_i32, 0, 0), At(b, p, 12));
        LLVMBuildStore(b, LLVMConstInt(_i16, 0, 0), LLVMBuildGEP2(b, _i16, At(b, p, 16), [units], 1, ""));
        LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Add, Live, LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.Monotonic, 0);
        LLVMBuildRet(b, p);
        LLVMPositionBuilderAtEnd(b, fail);
        TrapIn(b);
    }

    /// <summary>
    /// __nc_concat(a, b), owned. Null counts as empty; with one side empty, the other is returned retained, and with
    /// both, the immortal "" (C#'s string.Concat).
    /// </summary>
    void EmitConcat(IntPtr b)
    {
        var fn = _concat.Function;
        var left = LLVMGetParam(fn, 0);
        var right = LLVMGetParam(fn, 1);
        LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
        var leftLength = LengthOrZero(b, fn, left);
        var rightLength = LengthOrZero(b, fn, right);
        var leftEmpty = BlockOf(fn, "left.empty");
        var leftSome = BlockOf(fn, "left.some");
        var empty = BlockOf(fn, "empty");
        var returnRight = BlockOf(fn, "return.right");
        var returnLeft = BlockOf(fn, "return.left");
        var both = BlockOf(fn, "both");
        var copy = BlockOf(fn, "copy");
        var fail = BlockOf(fn, "fail");
        var zero = LLVMConstInt(_i32, 0, 0);
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, leftLength, zero, ""), leftEmpty, leftSome);
        LLVMPositionBuilderAtEnd(b, leftEmpty);
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, rightLength, zero, ""), empty, returnRight);
        LLVMPositionBuilderAtEnd(b, empty);
        LLVMBuildRet(b, Literal(""));
        LLVMPositionBuilderAtEnd(b, returnRight);
        CallIn(b, _retain, right);
        LLVMBuildRet(b, right);
        LLVMPositionBuilderAtEnd(b, leftSome);
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, rightLength, zero, ""), returnLeft, both);
        LLVMPositionBuilderAtEnd(b, returnLeft);
        CallIn(b, _retain, left);
        LLVMBuildRet(b, left);
        LLVMPositionBuilderAtEnd(b, both);
        var leftUnits = LLVMBuildZExt(b, leftLength, _i64, "");
        var rightUnits = LLVMBuildZExt(b, rightLength, _i64, "");
        var total = LLVMBuildAdd(b, leftUnits, rightUnits, "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.UGT, total, LLVMConstInt(_i64, MaxStringLength, 0), ""), fail, copy);
        LLVMPositionBuilderAtEnd(b, copy);
        var result = CallIn(b, _stringNew, LLVMBuildTrunc(b, total, _i32, ""));
        var units = At(b, result, 16);
        var two = LLVMConstInt(_i64, 2, 0);
        LLVMBuildMemCpy(b, units, 2, At(b, left, 16), 2, LLVMBuildMul(b, leftUnits, two, ""));
        LLVMBuildMemCpy(b, LLVMBuildGEP2(b, _i16, units, [leftUnits], 1, ""), 2, At(b, right, 16), 2, LLVMBuildMul(b, rightUnits, two, ""));
        LLVMBuildRet(b, result);
        LLVMPositionBuilderAtEnd(b, fail);
        TrapIn(b);
    }

    /// <summary>A string's length, or 0 for null; continues in a new block.</summary>
    IntPtr LengthOrZero(IntPtr b, IntPtr fn, IntPtr text)
    {
        var from = LLVMGetInsertBlock(b);
        var load = BlockOf(fn, "length");
        var join = BlockOf(fn, "length.done");
        LLVMBuildCondBr(b, LLVMBuildIsNull(b, text, ""), join, load);
        LLVMPositionBuilderAtEnd(b, load);
        var length = LLVMBuildLoad2(b, _i32, At(b, text, LengthOffset), "");
        LLVMBuildBr(b, join);
        LLVMPositionBuilderAtEnd(b, join);
        var phi = LLVMBuildPhi(b, _i32, "");
        LLVMAddIncoming(phi, [LLVMConstInt(_i32, 0, 0), length], [from, load], 2);
        return phi;
    }

    /// <summary>
    /// __nc_string_equals(a, b): the same object, or two strings with the same code units; null equals only null. The units
    /// are compared eight bytes at a time while eight remain, then a unit at a time, never reading past the last unit: a
    /// unit at a time made a dictionary's lookup of a string natively several times the CLR's (TO-DO "Self-Hosting:
    /// Specialization and HNIR's Forms Natively at Speed").
    /// </summary>
    void EmitEquals(IntPtr b)
    {
        var fn = _equals.Function;
        var left = LLVMGetParam(fn, 0);
        var right = LLVMGetParam(fn, 1);
        var entry = BlockOf(fn, "entry");
        var notSame = BlockOf(fn, "not.same");
        var lengths = BlockOf(fn, "lengths");
        var words = BlockOf(fn, "words");
        var word = BlockOf(fn, "word");
        var nextWord = BlockOf(fn, "next.word");
        var units = BlockOf(fn, "units");
        var unitBody = BlockOf(fn, "unit");
        var nextUnit = BlockOf(fn, "next.unit");
        var yes = BlockOf(fn, "yes");
        var no = BlockOf(fn, "no");
        LLVMPositionBuilderAtEnd(b, entry);
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, left, right, ""), yes, notSame);
        LLVMPositionBuilderAtEnd(b, notSame);
        LLVMBuildCondBr(b, LLVMBuildOr(b, LLVMBuildIsNull(b, left, ""), LLVMBuildIsNull(b, right, ""), ""), no, lengths);
        LLVMPositionBuilderAtEnd(b, lengths);
        var length = LLVMBuildLoad2(b, _i32, At(b, left, LengthOffset), "");
        var otherLength = LLVMBuildLoad2(b, _i32, At(b, right, LengthOffset), "");
        var leftUnits = At(b, left, 16);
        var rightUnits = At(b, right, 16);
        var bytes = LLVMBuildShl(b, LLVMBuildZExt(b, length, _i64, ""), LLVMConstInt(_i64, 1, 0), "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, length, otherLength, ""), no, words);
        // Eight bytes at a time while eight remain.
        LLVMPositionBuilderAtEnd(b, words);
        var offset = LLVMBuildPhi(b, _i64, "");
        var end = LLVMBuildAdd(b, offset, LLVMConstInt(_i64, 8, 0), "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULE, end, bytes, ""), word, units);
        LLVMPositionBuilderAtEnd(b, word);
        var mine = LLVMBuildLoad2(b, _i64, LLVMBuildGEP2(b, _i8, leftUnits, [offset], 1, ""), "");
        LLVMSetAlignment(mine, 2);
        var theirs = LLVMBuildLoad2(b, _i64, LLVMBuildGEP2(b, _i8, rightUnits, [offset], 1, ""), "");
        LLVMSetAlignment(theirs, 2);
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, mine, theirs, ""), no, nextWord);
        LLVMPositionBuilderAtEnd(b, nextWord);
        LLVMBuildBr(b, words);
        LLVMAddIncoming(offset, [LLVMConstInt(_i64, 0, 0), end], [lengths, nextWord], 2);
        // The last units, fewer than four.
        LLVMPositionBuilderAtEnd(b, units);
        var at = LLVMBuildPhi(b, _i64, "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, at, bytes, ""), yes, unitBody);
        LLVMPositionBuilderAtEnd(b, unitBody);
        var unit = LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i8, leftUnits, [at], 1, ""), "");
        var otherUnit = LLVMBuildLoad2(b, _i16, LLVMBuildGEP2(b, _i8, rightUnits, [at], 1, ""), "");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, unit, otherUnit, ""), no, nextUnit);
        LLVMPositionBuilderAtEnd(b, nextUnit);
        var following = LLVMBuildAdd(b, at, LLVMConstInt(_i64, 2, 0), "");
        LLVMBuildBr(b, units);
        LLVMAddIncoming(at, [offset, following], [words, nextUnit], 2);
        LLVMPositionBuilderAtEnd(b, yes);
        LLVMBuildRet(b, LLVMConstInt(_i1, 1, 0));
        LLVMPositionBuilderAtEnd(b, no);
        LLVMBuildRet(b, LLVMConstInt(_i1, 0, 0));
    }
}
