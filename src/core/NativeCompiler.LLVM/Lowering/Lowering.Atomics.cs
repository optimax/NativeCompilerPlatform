// The lowering's atomic operations (Lowering.cs).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// An atomic operation (TO-DO "Async and Await"): the place's address, then the value and the comparand, as C#
    /// evaluates Interlocked's arguments; a read as an acquire, a write as a release, the others sequentially consistent,
    /// each at its type's natural alignment. A compare-exchange of a float or a double compares their bits. A counted
    /// reference stored is retained first, and one taken out of the place is the caller's; where a compare-exchange does
    /// not store, the value is released again and the one it gives back retained, so that it is the caller's either way.
    /// </summary>
    IntPtr AtomicOperation(Atomic at)
    {
        if (at.Op == AtomicOp.Fence) return LLVMBuildFence(_builder, LlvmAtomicOrdering.SequentiallyConsistent, 0, "");
        var type = TypeOf(at.Place!);
        var llvmType = LlvmType(type)!.Value;
        var alignment = AtomicAlignment(type);
        var address = PlaceAddress(at.Place!);
        var value = at.Value is null ? IntPtr.Zero : Expression(at.Value);
        var comparand = at.Comparand is null ? IntPtr.Zero : Expression(at.Comparand);
        if (IsCom(type)) return ComAtomic(at.Op, address, value, at.Span);
        if (type is InterfaceType) return InterfaceAtomic(at.Op, type, llvmType, address, value, comparand);
        if (type is PrimitiveType { Kind: PrimitiveKind.Bool }) return BoolAtomic(at.Op, address, value, comparand);
        var counted = IsCountedType(type);
        if (counted) EnsureRuntime();
        void Count((IntPtr Function, IntPtr Type) runtime, IntPtr reference) => EmitCall(runtime.Type, runtime.Function, [reference], mayThrow: false);
        IntPtr Natural(IntPtr instruction)
        {
            LLVMSetAlignment(instruction, alignment);
            return instruction;
        }
        switch (at.Op)
        {
            case AtomicOp.Read:
            {
                var load = Natural(LLVMBuildLoad2(_builder, llvmType, address, ""));
                LLVMSetOrdering(load, LlvmAtomicOrdering.Acquire);
                return load;
            }
            case AtomicOp.Write when counted:
                Count(_retain, value);
                Count(_release, Natural(LLVMBuildAtomicRMW(_builder, LlvmAtomicRmwOp.Xchg, address, value, LlvmAtomicOrdering.SequentiallyConsistent, 0)));
                return IntPtr.Zero;
            case AtomicOp.Write:
            {
                var store = Natural(LLVMBuildStore(_builder, value, address));
                LLVMSetOrdering(store, LlvmAtomicOrdering.Release);
                return store;
            }
            case AtomicOp.Exchange:
                if (counted) Count(_retain, value);
                return Natural(LLVMBuildAtomicRMW(_builder, LlvmAtomicRmwOp.Xchg, address, value, LlvmAtomicOrdering.SequentiallyConsistent, 0));
            case AtomicOp.CompareExchange:
            {
                if (counted) Count(_retain, value);
                // cmpxchg takes integers and pointers: a float's or a double's bits.
                var bits = type is PrimitiveType { Kind: PrimitiveKind.F32 } ? _i32 : type is PrimitiveType { Kind: PrimitiveKind.F64 } ? _i64 : llvmType;
                IntPtr AsBits(IntPtr v) => bits == llvmType ? v : LLVMBuildBitCast(_builder, v, bits, "");
                var pair = Natural(LLVMBuildAtomicCmpXchg(_builder, address, AsBits(comparand), AsBits(value),
                    LlvmAtomicOrdering.SequentiallyConsistent, LlvmAtomicOrdering.SequentiallyConsistent, 0));
                var old = LLVMBuildExtractValue(_builder, pair, 0, "");
                if (bits != llvmType) old = LLVMBuildBitCast(_builder, old, llvmType, "");
                if (counted)
                {
                    var stored = LLVMBuildExtractValue(_builder, pair, 1, "");
                    var none = LLVMConstNull(_ptr);
                    Count(_release, LLVMBuildSelect(_builder, stored, none, value, ""));
                    Count(_retain, LLVMBuildSelect(_builder, stored, none, old, ""));
                }
                return old;
            }
            default:
                var op = at.Op switch { AtomicOp.Add => LlvmAtomicRmwOp.Add, AtomicOp.And => LlvmAtomicRmwOp.And, _ => LlvmAtomicRmwOp.Or };
                return Natural(LLVMBuildAtomicRMW(_builder, op, address, value, LlvmAtomicOrdering.SequentiallyConsistent, 0));
        }
    }

    /// <summary>
    /// An atomic read or exchange of a COM reference's place (TO-DO-PAS "Platform: Atomic Exchange of a COM Reference and a COM
    /// Reference Moved Into a Counted Interface"), the verifier's only ones (NCP0032): one pointer, read as an acquire, which the
    /// lifetime lowering retains as a field read, or exchanged sequentially consistent, the value stored retained by its AddRef
    /// and the one taken out the caller's.
    /// </summary>
    IntPtr ComAtomic(AtomicOp op, IntPtr address, IntPtr value, SourceSpan? span)
    {
        switch (op)
        {
            case AtomicOp.Read:
            {
                var load = LLVMBuildLoad2(_builder, _ptr, address, "");
                LLVMSetAlignment(load, (uint)_ptrSize);
                LLVMSetOrdering(load, LlvmAtomicOrdering.Acquire);
                return load;
            }
            case AtomicOp.Exchange:
            {
                EmitComCount(ComAddRef, value);
                var exchanged = LLVMBuildAtomicRMW(_builder, LlvmAtomicRmwOp.Xchg, address, value, LlvmAtomicOrdering.SequentiallyConsistent, 0);
                LLVMSetAlignment(exchanged, (uint)_ptrSize);
                return exchanged;
            }
            default:
                return RefuseValue($"an atomic {op} of a COM interface's reference", span);
        }
    }

    /// <summary>
    /// An atomic operation on an interface's reference (TO-DO "Async and Await"), a pair of words, which no instruction here
    /// stores whole: under one of 64 spin locks (`__nc_atomic_locks`), chosen by the place's address, taken with a
    /// compare-exchange (an acquire) and let go with a release. A compare-exchange compares the objects. The counts are
    /// kept as for a single reference: the value stored retained, and what is taken out the caller's.
    /// </summary>
    /// <summary>An atomic place's natural alignment: its size, a pointer's or a reference's pointer size.</summary>
    uint AtomicAlignment(HType t) => t switch
    {
        EnumType e => AtomicAlignment(e.Underlying),
        PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.Bool } => 1u,
        PrimitiveType { Kind: PrimitiveKind.I16 or PrimitiveKind.U16 or PrimitiveKind.Char } => 2u,
        PrimitiveType { Kind: PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.F32 } => 4u,
        PrimitiveType { Kind: PrimitiveKind.I64 or PrimitiveKind.U64 or PrimitiveKind.F64 } => 8u,
        _ => (uint)_ptrSize,
    };

    /// <summary>
    /// An atomic operation on a bool (Interlocked's generic forms; TO-DO "Native C#: The Surface Report's Rest"): a bool is
    /// a byte in memory, so the operation is the byte's, its value and comparand widened and its result narrowed.
    /// </summary>
    IntPtr BoolAtomic(AtomicOp op, IntPtr address, IntPtr value, IntPtr comparand)
    {
        IntPtr Byte(IntPtr v) => LLVMBuildZExt(_builder, v, _i8, "");
        IntPtr Bool(IntPtr v) => LLVMBuildTrunc(_builder, v, _i1, "");
        IntPtr Aligned(IntPtr instruction)
        {
            LLVMSetAlignment(instruction, 1);
            return instruction;
        }
        switch (op)
        {
            case AtomicOp.Read:
            {
                var load = Aligned(LLVMBuildLoad2(_builder, _i8, address, ""));
                LLVMSetOrdering(load, LlvmAtomicOrdering.Acquire);
                return Bool(load);
            }
            case AtomicOp.Write:
            {
                var store = Aligned(LLVMBuildStore(_builder, Byte(value), address));
                LLVMSetOrdering(store, LlvmAtomicOrdering.Release);
                return store;
            }
            case AtomicOp.Exchange:
                return Bool(Aligned(LLVMBuildAtomicRMW(_builder, LlvmAtomicRmwOp.Xchg, address, Byte(value), LlvmAtomicOrdering.SequentiallyConsistent, 0)));
            default:
            {
                var pair = Aligned(LLVMBuildAtomicCmpXchg(_builder, address, Byte(comparand), Byte(value),
                    LlvmAtomicOrdering.SequentiallyConsistent, LlvmAtomicOrdering.SequentiallyConsistent, 0));
                return Bool(LLVMBuildExtractValue(_builder, pair, 0, ""));
            }
        }
    }

    IntPtr InterfaceAtomic(AtomicOp op, HType type, IntPtr pairType, IntPtr address, IntPtr value, IntPtr comparand)
    {
        if (_atomicLocks == IntPtr.Zero)
        {
            var locksType = LLVMArrayType2(_i32, 64);
            _atomicLocks = LLVMAddGlobal(llvmModule, locksType, "__nc_atomic_locks");
            LLVMSetInitializer(_atomicLocks, LLVMConstNull(locksType));
            LLVMSetLinkage(_atomicLocks, LlvmLinkage.Internal);
        }
        var counted = CountedParts(type).Length != 0;
        if (counted) EnsureRuntime();
        void Count(bool retain, IntPtr pair)
        {
            foreach (var (runtime, arguments) in Counting(_builder, pair, type, retain)) EmitCall(runtime.Type, runtime.Function, arguments, mayThrow: false);
        }
        if (counted && op is AtomicOp.Write or AtomicOp.Exchange or AtomicOp.CompareExchange) Count(retain: true, value);
        var index = LLVMBuildAnd(_builder, LLVMBuildLShr(_builder, LLVMBuildPtrToInt(_builder, address, _iptr, ""), PtrInt(4), ""), PtrInt(63), "");
        var slot = LLVMBuildGEP2(_builder, _i32, _atomicLocks, [index], 1, "");
        var spin = NewBlock("atomic.spin");
        var held = NewBlock("atomic.held");
        LLVMBuildBr(_builder, spin);
        MoveTo(spin);
        var taken = LLVMBuildAtomicCmpXchg(_builder, slot, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.Acquire, LlvmAtomicOrdering.Monotonic, 0);
        LLVMBuildCondBr(_builder, LLVMBuildExtractValue(_builder, taken, 1, ""), held, spin);
        MoveTo(held);
        var old = LLVMBuildLoad2(_builder, pairType, address, "");
        IntPtr stored = IntPtr.Zero;
        switch (op)
        {
            case AtomicOp.Write or AtomicOp.Exchange:
                LLVMBuildStore(_builder, value, address);
                break;
            case AtomicOp.CompareExchange:
            {
                stored = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, LLVMBuildExtractValue(_builder, old, 0, ""), LLVMBuildExtractValue(_builder, comparand, 0, ""), "");
                LLVMBuildStore(_builder, LLVMBuildSelect(_builder, stored, value, old, ""), address);
                break;
            }
        }
        var release = LLVMBuildStore(_builder, LLVMConstInt(_i32, 0, 0), slot);
        LLVMSetOrdering(release, LlvmAtomicOrdering.Release);
        LLVMSetAlignment(release, 4);
        if (counted)
            switch (op)
            {
                case AtomicOp.Read:
                    // Retained as a field read is, by the lifetime lowering.
                    break;
                case AtomicOp.Write:
                    Count(retain: false, old);
                    break;
                case AtomicOp.CompareExchange:
                {
                    var none = LLVMConstNull(pairType);
                    Count(retain: false, LLVMBuildSelect(_builder, stored, none, value, ""));
                    Count(retain: true, LLVMBuildSelect(_builder, stored, none, old, ""));
                    break;
                }
            }
        return op == AtomicOp.Write ? IntPtr.Zero : old;
    }
}
