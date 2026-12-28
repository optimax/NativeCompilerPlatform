// The runtime kernel's arithmetic (Kernel.cs): __nc_fmod, C#'s % of doubles without the C runtime's fmod.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    (IntPtr Function, IntPtr Type) _remainder;

    /// <summary>
    /// __nc_fmod(x, y): C#'s % of doubles, exactly the C runtime's fmod, which LLVM's frem would call and a native
    /// program does not link (TO-DO "M6: Binder: Remainder of Doubles"). NaN where x is infinite or NaN or y is zero or NaN; x where y
    /// is infinite or |x| is less than |y|; otherwise |x| reduced by binary long division: |y| doubled while it stays
    /// at most |x|, then subtracted wherever it fits as it is halved back to |y|. Each subtraction takes t from r where
    /// t &lt;= r &lt; 2t, which is exact (Sterbenz), so the result is exact, and it has x's sign, a zero's too.
    /// </summary>
    (IntPtr Function, IntPtr Type) Remainder()
    {
        if (_remainder.Function != IntPtr.Zero) return _remainder;
        _remainder = RuntimeFunction("__nc_fmod", _f64, [_f64, _f64]);
        var fn = _remainder.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var nan = BlockOf(fn, "nan");
            var check = BlockOf(fn, "check");
            var same = BlockOf(fn, "same");
            var start = BlockOf(fn, "start");
            var up = BlockOf(fn, "up");
            var doubled = BlockOf(fn, "doubled");
            var downStart = BlockOf(fn, "down.start");
            var down = BlockOf(fn, "down");
            var step = BlockOf(fn, "step");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            IntPtr x = LLVMGetParam(fn, 0), y = LLVMGetParam(fn, 1);
            var unaryType = LLVMFunctionType(_f64, [_f64], 1, 0);
            var fabs = Intrinsic("llvm.fabs", [_f64]);
            var ax = LLVMBuildCall2(b, unaryType, fabs, [x], 1, "ax");
            var ay = LLVMBuildCall2(b, unaryType, fabs, [y], 1, "ay");
            var t = LLVMBuildAlloca(b, _f64, "t");
            var r = LLVMBuildAlloca(b, _f64, "r");
            var infinity = LLVMConstReal(_f64, double.PositiveInfinity);
            // x infinite or NaN (not less than infinity), or y zero or NaN.
            var xBad = LLVMBuildFCmp(b, LlvmRealPredicate.UGE, ax, infinity, "");
            var yBad = LLVMBuildFCmp(b, LlvmRealPredicate.UEQ, ay, LLVMConstReal(_f64, 0), "");
            LLVMBuildCondBr(b, LLVMBuildOr(b, xBad, yBad, ""), nan, check);
            LLVMPositionBuilderAtEnd(b, nan);
            LLVMBuildRet(b, LLVMConstReal(_f64, double.NaN));
            LLVMPositionBuilderAtEnd(b, check);
            var yInfinite = LLVMBuildFCmp(b, LlvmRealPredicate.OEQ, ay, infinity, "");
            var smaller = LLVMBuildFCmp(b, LlvmRealPredicate.OLT, ax, ay, "");
            LLVMBuildCondBr(b, LLVMBuildOr(b, yInfinite, smaller, ""), same, start);
            LLVMPositionBuilderAtEnd(b, same);
            LLVMBuildRet(b, x);
            LLVMPositionBuilderAtEnd(b, start);
            LLVMBuildStore(b, ay, t);
            LLVMBuildBr(b, up);
            // Up: t doubled while twice it is at most |x| (an infinite double is not).
            LLVMPositionBuilderAtEnd(b, up);
            var twice = LLVMBuildFMul(b, LLVMBuildLoad2(b, _f64, t, ""), LLVMConstReal(_f64, 2), "twice");
            LLVMBuildCondBr(b, LLVMBuildFCmp(b, LlvmRealPredicate.OLE, twice, ax, ""), doubled, downStart);
            LLVMPositionBuilderAtEnd(b, doubled);
            LLVMBuildStore(b, twice, t);
            LLVMBuildBr(b, up);
            LLVMPositionBuilderAtEnd(b, downStart);
            LLVMBuildStore(b, ax, r);
            LLVMBuildBr(b, down);
            // Down: while t is at least |y|, t taken from r where it fits, then halved.
            LLVMPositionBuilderAtEnd(b, down);
            var current = LLVMBuildLoad2(b, _f64, t, "");
            LLVMBuildCondBr(b, LLVMBuildFCmp(b, LlvmRealPredicate.OGE, current, ay, ""), step, done);
            LLVMPositionBuilderAtEnd(b, step);
            var rest = LLVMBuildLoad2(b, _f64, r, "");
            var fits = LLVMBuildFCmp(b, LlvmRealPredicate.OGE, rest, current, "");
            LLVMBuildStore(b, LLVMBuildSelect(b, fits, LLVMBuildFSub(b, rest, current, ""), rest, ""), r);
            LLVMBuildStore(b, LLVMBuildFMul(b, current, LLVMConstReal(_f64, 0.5), ""), t);
            LLVMBuildBr(b, down);
            LLVMPositionBuilderAtEnd(b, done);
            var copysign = Intrinsic("llvm.copysign", [_f64]);
            var signed = LLVMBuildCall2(b, LLVMFunctionType(_f64, [_f64, _f64], 2, 0), copysign, [LLVMBuildLoad2(b, _f64, r, ""), x], 2, "");
            LLVMBuildRet(b, signed);
        }
        finally { LLVMDisposeBuilder(b); }
        return _remainder;
    }
}
