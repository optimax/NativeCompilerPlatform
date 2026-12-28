// The lowering's operators (Lowering.cs): short circuits, binary, checked, pointer and vector operations, and failures.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    IntPtr ShortCircuit(Binary b)
    {
        var left = Expression(b.Left);
        var leftEnd = LLVMGetInsertBlock(_builder);
        var right = NewBlock(b.Op == BinaryOp.LogicalAnd ? "and.rhs" : "or.rhs");
        var join = NewBlock(b.Op == BinaryOp.LogicalAnd ? "and.end" : "or.end");
        if (b.Op == BinaryOp.LogicalAnd) LLVMBuildCondBr(_builder, left, right, join);
        else LLVMBuildCondBr(_builder, left, join, right);
        MoveTo(right);
        var rightValue = Expression(b.Right);
        var rightEnd = LLVMGetInsertBlock(_builder);
        LLVMBuildBr(_builder, join);
        MoveTo(join);
        var phi = LLVMBuildPhi(_builder, _i1, "");
        var shortValue = LLVMConstInt(_i1, b.Op == BinaryOp.LogicalAnd ? 0UL : 1UL, 0);
        LLVMAddIncoming(phi, [shortValue, rightValue], [leftEnd, rightEnd], 2);
        return phi;
    }

    IntPtr BinaryOperation(Binary b)
    {
        if (TypeOf(b.Left) is StringType || TypeOf(b.Right) is StringType) return StringOperation(b);
        if (b.Op is BinaryOp.Eq or BinaryOp.Ne && TypeOf(b.Left) is InterfaceType && TypeOf(b.Right) is InterfaceType) return InterfacesCompared(b);
        var type = TypeOf(b.Left);
        var left = ObjectOf(b.Left);
        var right = ObjectOf(b.Right);
        if (type.IsFloating)
        {
            return b.Op switch
            {
                BinaryOp.Add => LLVMBuildFAdd(_builder, left, right, ""),
                BinaryOp.Sub => LLVMBuildFSub(_builder, left, right, ""),
                BinaryOp.Mul => LLVMBuildFMul(_builder, left, right, ""),
                BinaryOp.Div => LLVMBuildFDiv(_builder, left, right, ""),
                BinaryOp.Rem => FloatingRemainder(left, right, type),
                // C#: == is false and != true when either operand is NaN; the ordered comparisons are false.
                BinaryOp.Eq => LLVMBuildFCmp(_builder, LlvmRealPredicate.OEQ, left, right, ""),
                BinaryOp.Ne => LLVMBuildFCmp(_builder, LlvmRealPredicate.UNE, left, right, ""),
                BinaryOp.Lt => LLVMBuildFCmp(_builder, LlvmRealPredicate.OLT, left, right, ""),
                BinaryOp.Le => LLVMBuildFCmp(_builder, LlvmRealPredicate.OLE, left, right, ""),
                BinaryOp.Gt => LLVMBuildFCmp(_builder, LlvmRealPredicate.OGT, left, right, ""),
                BinaryOp.Ge => LLVMBuildFCmp(_builder, LlvmRealPredicate.OGE, left, right, ""),
                _ => RefuseValue($"the operator {b.Op} on double", b.Span),
            };
        }
        return b.Op switch
        {
            BinaryOp.Add => LLVMBuildAdd(_builder, left, right, ""),
            BinaryOp.Sub => LLVMBuildSub(_builder, left, right, ""),
            BinaryOp.Mul => LLVMBuildMul(_builder, left, right, ""),
            BinaryOp.Div or BinaryOp.Rem => CheckedDivision(b.Op, type, left, right),
            BinaryOp.And => LLVMBuildAnd(_builder, left, right, ""),
            BinaryOp.Or => LLVMBuildOr(_builder, left, right, ""),
            BinaryOp.Xor => LLVMBuildXor(_builder, left, right, ""),
            // C# masks the shift count to the operand's width; >> on a signed integer is arithmetic.
            BinaryOp.Shl => LLVMBuildShl(_builder, left, ShiftCount(type, right), ""),
            BinaryOp.Shr when type.IsUnsigned => LLVMBuildLShr(_builder, left, ShiftCount(type, right), ""),
            BinaryOp.Shr => LLVMBuildAShr(_builder, left, ShiftCount(type, right), ""),
            // Integers, bools and references (identity) compare the same way.
            BinaryOp.Eq => LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, left, right, ""),
            BinaryOp.Ne => LLVMBuildICmp(_builder, LlvmIntPredicate.NE, left, right, ""),
            // The unsigned kinds (char among them) compare without a sign.
            BinaryOp.Lt => LLVMBuildICmp(_builder, type.IsUnsigned ? LlvmIntPredicate.ULT : LlvmIntPredicate.SLT, left, right, ""),
            BinaryOp.Le => LLVMBuildICmp(_builder, type.IsUnsigned ? LlvmIntPredicate.ULE : LlvmIntPredicate.SLE, left, right, ""),
            BinaryOp.Gt => LLVMBuildICmp(_builder, type.IsUnsigned ? LlvmIntPredicate.UGT : LlvmIntPredicate.SGT, left, right, ""),
            BinaryOp.Ge => LLVMBuildICmp(_builder, type.IsUnsigned ? LlvmIntPredicate.UGE : LlvmIntPredicate.SGE, left, right, ""),
            _ => RefuseValue($"the operator {b.Op}", b.Span),
        };
    }

    /// <summary>
    /// Two interface references compared by == or != (TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as Delphi's"):
    /// equal where their objects are one, two nulls too, and for an object their slots are, each read from the reference's table
    /// (SlotOfTable), a COM reference's object and slot found from its COM table (ComIdentity: the program's object and its slot,
    /// another COM object's pointer and 0). A language whose classes name no slots compares the objects alone.
    /// </summary>
    IntPtr InterfacesCompared(Binary b)
    {
        var leftName = ((InterfaceType)TypeOf(b.Left)).Name;
        var rightName = ((InterfaceType)TypeOf(b.Right)).Name;
        var left = Expression(b.Left);
        var right = Expression(b.Right);
        (IntPtr Object, IntPtr Slot) Com(IntPtr value)
        {
            var pair = EmitCall(ComIdentity.Type, ComIdentity.Function, [value], mayThrow: false);
            return (LLVMBuildExtractValue(_builder, pair, 0, ""), LLVMBuildExtractValue(_builder, pair, 1, ""));
        }
        var leftCom = IsComInterface(leftName) ? Com(left) : default;
        var rightCom = IsComInterface(rightName) ? Com(right) : default;
        var leftObject = IsComInterface(leftName) ? leftCom.Object : LLVMBuildExtractValue(_builder, left, 0, "");
        var rightObject = IsComInterface(rightName) ? rightCom.Object : LLVMBuildExtractValue(_builder, right, 0, "");
        var sameObject = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, leftObject, rightObject, "");
        var start = LLVMGetInsertBlock(_builder);
        var slots = NewBlock("interface.slots");
        var done = NewBlock("interface.compared");
        LLVMBuildCondBr(_builder, LLVMBuildAnd(_builder, sameObject, LLVMBuildIsNotNull(_builder, leftObject, ""), ""), slots, done);
        MoveTo(slots);
        var leftSlot = IsComInterface(leftName) ? leftCom.Slot : SlotOfTable(LLVMBuildExtractValue(_builder, left, 1, ""), leftName);
        var rightSlot = IsComInterface(rightName) ? rightCom.Slot : SlotOfTable(LLVMBuildExtractValue(_builder, right, 1, ""), rightName);
        var sameSlot = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, leftSlot, rightSlot, "");
        var slotsEnd = LLVMGetInsertBlock(_builder);
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var equal = LLVMBuildPhi(_builder, _i1, "");
        LLVMAddIncoming(equal, [sameObject, sameSlot], [start, slotsEnd], 2);
        return b.Op == BinaryOp.Eq ? equal : LLVMBuildXor(_builder, equal, LLVMConstInt(_i1, 1, 0), "");
    }

    int Bits(HType t) => t switch
    {
        EnumType e => Bits(e.Underlying),
        PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 } => 8,
        PrimitiveType { Kind: PrimitiveKind.I16 or PrimitiveKind.U16 or PrimitiveKind.Char } => 16,
        PrimitiveType { Kind: PrimitiveKind.I64 or PrimitiveKind.U64 } => 64,
        PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.NUInt } => _ptrSize * 8,
        _ => 32,
    };

    IntPtr RefuseValue(string what, SourceSpan? span)
    {
        Refuse(what, span);
        return Zero(HType.I32);
    }

    IntPtr ShiftCount(HType type, IntPtr count)
    {
        // The count is an int in C#; widen it for a 64-bit shift, then mask.
        var wide = Bits(type) == 64;
        if (wide) count = LLVMBuildSExt(_builder, count, _i64, "");
        var llvmType = LlvmType(type)!.Value;
        return LLVMBuildAnd(_builder, count, LLVMConstInt(llvmType, wide ? 63UL : 31UL, 0), "");
    }

    /// <summary>Integer / and %: a zero divisor, or MinValue / -1, traps instead of reaching LLVM's undefined behavior.</summary>
    IntPtr CheckedDivision(BinaryOp op, HType type, IntPtr left, IntPtr right)
    {
        if (type.IsUnsigned)
        {
            // Unsigned: a zero divisor fails; nothing overflows.
            var zero = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, right, LLVMConstInt(LlvmType(type)!.Value, 0, 0), "");
            var nonZeroDivisor = NewBlock("div.ok");
            LLVMBuildCondBr(_builder, zero, FailureBlock(Failure.DivideByZero), nonZeroDivisor);
            MoveTo(nonZeroDivisor);
            return op == BinaryOp.Div ? LLVMBuildUDiv(_builder, left, right, "") : LLVMBuildURem(_builder, left, right, "");
        }
        var llvmType = LlvmType(type)!.Value;
        var min = Bits(type) == 64 ? unchecked((ulong)long.MinValue) : unchecked((ulong)int.MinValue);
        var isZero = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, right, LLVMConstInt(llvmType, 0, 0), "");
        var isMin = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, left, LLVMConstInt(llvmType, min, 1), "");
        var isMinusOne = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, right, LLVMConstInt(llvmType, ulong.MaxValue, 1), "");
        var overflow = LLVMBuildAnd(_builder, isMin, isMinusOne, "");
        // C# throws DivideByZeroException for a zero divisor, and OverflowException for MinValue / -1 and MinValue % -1.
        var nonZero = NewBlock("div.nonzero");
        var ok = NewBlock("div.ok");
        LLVMBuildCondBr(_builder, isZero, FailureBlock(Failure.DivideByZero), nonZero);
        MoveTo(nonZero);
        LLVMBuildCondBr(_builder, overflow, FailureBlock(Failure.Overflow), ok);
        MoveTo(ok);
        return op == BinaryOp.Div ? LLVMBuildSDiv(_builder, left, right, "") : LLVMBuildSRem(_builder, left, right, "");
    }

    /// <summary>
    /// Where an operation fails: a block that throws the module's class for the failure (Module.Failures), or a trap
    /// when the module names none. One block per failure, unwind destination and funclet: in a filter the exception
    /// makes it decline, and in a finally that runs while an exception unwinds it replaces that exception, as in C#.
    /// The block calls the image's helper for the failure (FailureHelper), which makes the exception and stores its address
    /// in the function's RaiseException argument, then raises it, as throw does. The call is cold, but in a cleanup funclet:
    /// there the block ended in a cleanupret, an epilogue, and LLVM 23.1.4's x86-64 code generation, given a cold call there in
    /// a function with a frame pointer (a dynamic alloca: a --trace line's, a stackalloc in a branch), merged its epilogue's
    /// tail into the funclet's other cleanupret, leaving a .seh_startepilogue without its end, and the assembler wrote an empty
    /// object ("Missing .seh_endepilogue"); it now goes to the funclet's one cleanupret (AfterRaise). Elsewhere the block ends
    /// in unreachable, with no epilogue.
    /// </summary>
    IntPtr FailureBlock(Failure failure)
    {
        if (!module.Failures.TryGetValue(failure, out var thrown)) return TrapBlock();
        if (_f.FailureBlocks.TryGetValue((failure, _f.Unwind, _f.Funclet), out var known)) return known;
        var current = LLVMGetInsertBlock(_builder);
        var block = NewBlock("fail." + failure);
        _f.FailureBlocks[(failure, _f.Unwind, _f.Funclet)] = block;
        MoveTo(block);
        if (_trace) TraceWrite($"{failure} in {_where}");
        var helper = FailureHelper(failure, thrown);
        var call = EmitCall(helper.Type, helper.Function, [_f.ThrowArgument]);
        if (_f.Funclet == IntPtr.Zero) LLVMAddCallSiteAttribute(call, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("cold"), 0));
        RaiseStored();
        MoveTo(current);
        return block;
    }

    /// <summary>LLVMTailCallKind's MustTail.</summary>
    const int MustTail = 2;

    /// <summary>
    /// __nc_fail.&lt;failure&gt;(argument): the image's one function that makes a failure's exception (TO-DO "Backend: A Function's
    /// NullReferenceException Thrown Through One Shared Helper"), never inlined, where each failure block made it inline, and LLVM
    /// copied that into each function it inlined the block's function into; its calls are cold (FailureBlock), not the function,
    /// whose attribute would make every call cold, those in cleanup funclets too. It allocates the failure's class outside any
    /// region, stores the object's address at `argument`, the RaiseException argument of the function whose failure block called
    /// it, and ends in a must-tail call of the class's constructor, never inlined there, which so returns straight to that block,
    /// which raises the exception (RaiseStored). The constructor thus runs as though the failing function had called it, as when
    /// the block called it itself: the frames a language's constructor records (the C# frontend's `$raised`, through the core's
    /// ExceptionLifetime.Thrown, for Exception.StackTrace) are what they were, the constructor's own, then the failing function's,
    /// and no frame of the helper's is among them. The helper raises nothing itself and returns, so LLVM never takes it as
    /// noreturn: after an invoke of a noreturn function LLVM drops the normal path, and in a cleanup funclet with it the
    /// cleanupret, from which alone SEH takes the cleanup's unwind destination (AfterRaise). Each image has its own (Images.cs,
    /// ImageOwn).
    /// </summary>
    (IntPtr Function, IntPtr Type) FailureHelper(Failure failure, FailureClass thrown)
    {
        if (_failureHelpers.TryGetValue(failure, out var known)) return known;
        var helper = RuntimeFunction("__nc_fail." + failure, _void, [_ptr]);
        _failureHelpers[failure] = helper;
        LLVMAddAttributeAtIndex(helper.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var outer = _f;
        var outerBuilder = _builder;
        var outerFma = _inFmaVersion;
        _f = new FunctionState(helper.Function, outer.Hnir) { Name = "__nc_fail." + failure };
        _builder = LLVMCreateBuilderInContext(context);
        _inFmaVersion = false;
        try
        {
            MoveTo(NewBlock("entry"));
            var instance = Allocate(_classes[thrown.Class], inRegion: false);
            LLVMBuildStore(_builder, LLVMBuildPtrToInt(_builder, instance, _iptr, ""), LLVMGetParam(helper.Function, 0));
            // The constructor takes only the receiver (the verifier's NCP0016), so its type is the helper's, as a must-tail call needs.
            var constructor = _functions[thrown.Constructor];
            var call = LLVMBuildCall2(_builder, constructor.Type, constructor.Value, [instance], 1, "");
            LLVMSetTailCallKind(call, MustTail);
            LLVMAddCallSiteAttribute(call, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
            LLVMBuildRetVoid(_builder);
        }
        finally
        {
            LLVMDisposeBuilder(_builder);
            _builder = outerBuilder;
            _f = outer;
            _inFmaVersion = outerFma;
        }
        return helper;
    }

    /// <summary>
    /// Where a reference cast fails (InvalidCast) with the object at hand: where the module's failure for it is Detailed (FailureClass)
    /// and the type's runtime name is known, a block of this cast that calls that function with the object and the name, which
    /// throws the language's exception naming both (TO-DO "Native C#: A Failed Interface Cast's Message"); else the failure's block.
    /// </summary>
    IntPtr CastFailureBlock(IntPtr instance, HType target)
    {
        if (!module.Failures.TryGetValue(Failure.InvalidCast, out var thrown) || thrown.Detailed is not { } detailed
            || !_functions.TryGetValue(detailed, out var thrower) || CastName(target) is not { } name)
            return FailureBlock(Failure.InvalidCast);
        var current = LLVMGetInsertBlock(_builder);
        var block = NewBlock("fail.cast");
        MoveTo(block);
        if (_trace) TraceWrite($"InvalidCast in {_where}");
        EmitCall(thrower.Type, thrower.Value, [instance, Literal(name)]);
        // The function does not return: unreachable, or a cleanup funclet's cleanupret (AfterRaise).
        AfterRaise();
        MoveTo(current);
        return block;
    }

    /// <summary>The runtime name of a type a reference is cast to, for a failed cast's message: null for a delegate's, which HNIR's types do not name.</summary>
    string? CastName(HType target) => target switch
    {
        DelegateType => null,
        ArrayType array => CastName(array.Element) is null ? null : NetName(target),
        ClassType or InterfaceType or StringType or ObjectType or StructType or PrimitiveType or EnumType => NetName(target),
        _ => null,
    };

    /// <summary>A block that ends the process (llvm.trap, then unreachable): one per function and funclet.</summary>
    IntPtr TrapBlock()
    {
        if (_f.TrapBlocks.TryGetValue(_f.Funclet, out var known)) return known;
        var current = LLVMGetInsertBlock(_builder);
        var trapBlock = NewBlock("trap");
        _f.TrapBlocks[_f.Funclet] = trapBlock;
        MoveTo(trapBlock);
        EmitCall(LLVMFunctionType(_void, [], 0, 0), Intrinsic("llvm.trap", []), [], mayThrow: false);
        LLVMBuildUnreachable(_builder);
        MoveTo(current);
        return trapBlock;
    }

    /// <summary>
    /// Pointer arithmetic, as C#'s: an integer added or subtracted counts elements (void's as bytes), two pointers
    /// subtracted give the elements between them, and pointers compare as unsigned addresses.
    /// </summary>
    IntPtr PointerOperation(Binary b)
    {
        HType left = TypeOf(b.Left), right = TypeOf(b.Right);
        var a = Expression(b.Left);
        var c = Expression(b.Right);
        IntPtr Element(HType pointer) => ((PointerType)pointer).Element is VoidType ? _i8 : LlvmType(((PointerType)pointer).Element)!.Value;
        IntPtr Wide(IntPtr integer, HType type)
        {
            int bits = Bits(type), ptrBits = _ptrSize * 8;
            return bits < ptrBits ? (type.IsUnsigned ? LLVMBuildZExt(_builder, integer, _iptr, "") : LLVMBuildSExt(_builder, integer, _iptr, ""))
                : bits > ptrBits ? LLVMBuildTrunc(_builder, integer, _iptr, "") : integer;
        }
        switch (b.Op)
        {
            case BinaryOp.Add when left is PointerType:
                return LLVMBuildGEP2(_builder, Element(left), a, [Wide(c, right)], 1, "");
            case BinaryOp.Add:
                return LLVMBuildGEP2(_builder, Element(right), c, [Wide(a, left)], 1, "");
            case BinaryOp.Sub when right is PointerType:
            {
                var bytes = LLVMBuildSub(_builder, LLVMBuildPtrToInt(_builder, a, _iptr, ""), LLVMBuildPtrToInt(_builder, c, _iptr, ""), "");
                var elemSize = LLVMSizeOf(Element(left));
                if (_isX86) elemSize = LLVMBuildTrunc(_builder, elemSize, _i32, "");
                var diff = LLVMBuildExactSDiv(_builder, bytes, elemSize, "");
                return _isX86 ? LLVMBuildSExt(_builder, diff, _i64, "") : diff;
            }
            case BinaryOp.Sub:
                return LLVMBuildGEP2(_builder, Element(left), a, [LLVMBuildNeg(_builder, Wide(c, right), "")], 1, "");
            default:
                var predicate = b.Op switch
                {
                    BinaryOp.Eq => LlvmIntPredicate.EQ, BinaryOp.Ne => LlvmIntPredicate.NE, BinaryOp.Lt => LlvmIntPredicate.ULT,
                    BinaryOp.Le => LlvmIntPredicate.ULE, BinaryOp.Gt => LlvmIntPredicate.UGT, _ => LlvmIntPredicate.UGE,
                };
                return LLVMBuildICmp(_builder, predicate, a, c, "");
        }
    }

    /// <summary>
    /// A vector operator, lane by lane: floating-point arithmetic on float and double lanes, integer arithmetic
    /// otherwise; the bitwise operators on the lanes' bits, a float vector's as integers of its size.
    /// </summary>
    IntPtr VectorOperation(Binary b, VectorType vector)
    {
        var left = Expression(b.Left);
        var right = Expression(b.Right);
        if (vector.Element.IsFloating && b.Op is BinaryOp.Add or BinaryOp.Sub or BinaryOp.Mul)
            return b.Op switch
            {
                BinaryOp.Add => LLVMBuildFAdd(_builder, left, right, ""),
                BinaryOp.Sub => LLVMBuildFSub(_builder, left, right, ""),
                _ => LLVMBuildFMul(_builder, left, right, ""),
            };
        var type = LlvmType(vector)!.Value;
        var bits = vector.Element.IsFloating ? LLVMVectorType(vector.Element == HType.F64 ? _i64 : _i32, (uint)vector.CountFor(_ptrSize)!.Value) : type;
        if (bits != type)
        {
            left = LLVMBuildBitCast(_builder, left, bits, "");
            right = LLVMBuildBitCast(_builder, right, bits, "");
        }
        var result = b.Op switch
        {
            BinaryOp.Add => LLVMBuildAdd(_builder, left, right, ""),
            BinaryOp.Sub => LLVMBuildSub(_builder, left, right, ""),
            BinaryOp.Mul => LLVMBuildMul(_builder, left, right, ""),
            BinaryOp.And => LLVMBuildAnd(_builder, left, right, ""),
            BinaryOp.Or => LLVMBuildOr(_builder, left, right, ""),
            _ => LLVMBuildXor(_builder, left, right, ""),
        };
        return bits != type ? LLVMBuildBitCast(_builder, result, type, "") : result;
    }
}
