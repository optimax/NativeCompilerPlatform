// The lowering's strings (Lowering.cs): literals, characters and string operations.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>The address <paramref name="offset"/> bytes into an object: 8 is a string's count, 12 its length, 16 its code units.</summary>
    IntPtr At(IntPtr instance, int offset) => At(_builder, instance, offset);

    IntPtr At(IntPtr builder, IntPtr instance, int offset) =>
        LLVMBuildGEP2(builder, _i8, instance, [PtrInt(offset)], 1, "");

    /// <summary>A literal: a constant string with an immortal count, one per distinct value.</summary>
    IntPtr Literal(string value)
    {
        if (_literals.TryGetValue(value, out var known)) return known;
        EnsureStringDescriptor();
        var units = value.Select(c => LLVMConstInt(_i16, c, 0)).Append(LLVMConstInt(_i16, 0, 0)).ToArray();
        var unitsArrayType = LLVMArrayType2(_i16, (ulong)units.Length);
        var unitsArray = LLVMConstArray2(_i16, units, (ulong)units.Length);
        IntPtr type, init;
        if (_isX86)
        {
            type = LLVMStructTypeInContext(context, [_ptr, _i32, _i32, _i32, unitsArrayType], 5, 0);
            init = LLVMConstStructInContext(context,
                [_stringDescriptor, LLVMConstInt(_i32, unchecked((ulong)ImmortalCount), 1), LLVMConstInt(_i32, (ulong)value.Length, 0),
                 LLVMConstInt(_i32, 0, 0), unitsArray], 5, 0);
        }
        else
        {
            type = LLVMStructTypeInContext(context, [_ptr, _i32, _i32, unitsArrayType], 4, 0);
            init = LLVMConstStructInContext(context,
                [_stringDescriptor, LLVMConstInt(_i32, unchecked((ulong)ImmortalCount), 1), LLVMConstInt(_i32, (ulong)value.Length, 0),
                 unitsArray], 4, 0);
        }
        var literal = LLVMAddGlobal(llvmModule, type, $"str.{_literals.Count}");
        LLVMSetInitializer(literal, init);
        LLVMSetGlobalConstant(literal, 1);
        LLVMSetLinkage(literal, LlvmLinkage.Internal);
        _literals[value] = literal;
        return literal;
    }

    /// <summary>s[i]: the string, then the index, are evaluated; a null string or an index outside [0, length) fails.</summary>
    IntPtr CharAt(StringChar sc) => LLVMBuildLoad2(_builder, _i16, CharAddress(sc), "");

    /// <summary>The address of a string's char, checked as reading it is: a null string and an index outside it fail (TO-DO "M6: Binder: Read-Only Span References").</summary>
    IntPtr CharAddress(StringChar sc)
    {
        var text = Expression(sc.String);
        var index = Expression(sc.Index);
        NullChecked(text);
        if (TypeOf(sc.Index) != HType.I64) index = LLVMBuildSExt(_builder, index, _i64, "");
        var length = LLVMBuildZExt(_builder, Tagged(LLVMBuildLoad2(_builder, _i32, At(text, LengthOffset), ""), _tbaa.Length), _i64, "");
        // Compared unsigned, a negative index is above every length.
        var ok = NewBlock("index.ok");
        LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.UGE, index, length, ""), FailureBlock(Failure.IndexOutOfRange), ok);
        MoveTo(ok);
        return LLVMBuildGEP2(_builder, _i16, At(text, 16), [index], 1, "");
    }

    /// <summary>
    /// A new string of a string's or a char array's code units, which share the header and keep their units from offset
    /// 16: the source, start and length are evaluated in order; a null source fails, and so does a range outside it.
    /// </summary>
    IntPtr StringOfUnits(StringOf so)
    {
        EnsureRuntime();
        var source = NullChecked(Expression(so.Source));
        var start = LLVMBuildSExt(_builder, Expression(so.Start), _i64, "");
        var length = Expression(so.Length);
        var length64 = LLVMBuildSExt(_builder, length, _i64, "");
        // In 64 bits, so that nothing wraps: start and length not negative, and start + length within the source.
        var available = LLVMBuildZExt(_builder, LLVMBuildLoad2(_builder, _i32, At(source, LengthOffset), ""), _i64, "");
        var zero = LLVMConstInt(_i64, 0, 0);
        var outside = LLVMBuildOr(_builder,
            LLVMBuildOr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.SLT, start, zero, ""), LLVMBuildICmp(_builder, LlvmIntPredicate.SLT, length64, zero, ""), ""),
            LLVMBuildICmp(_builder, LlvmIntPredicate.SGT, LLVMBuildAdd(_builder, start, length64, ""), available, ""), "");
        var ok = NewBlock("range.ok");
        LLVMBuildCondBr(_builder, outside, FailureBlock(Failure.IndexOutOfRange), ok);
        MoveTo(ok);
        var result = EmitCall(_stringNew.Type, _stringNew.Function, [length], mayThrow: false);
        LLVMBuildMemCpy(_builder, At(result, 16), 2, LLVMBuildGEP2(_builder, _i16, At(source, 16), [start], 1, ""), 2,
            LLVMBuildMul(_builder, length64, LLVMConstInt(_i64, 2, 0), ""));
        return result;
    }

    /// <summary>
    /// The string in a place made its own, and the address of its first code unit (TO-DO-PAS "Platform: A String's
    /// Characters Written in Place"): the place, then the length, are evaluated. A string whose count is one, and is not
    /// shorter than the length, is written where it is: a shorter length stored, with the NUL after it. Any other (a shared
    /// string, a literal, whose count is negative, null, or one too short) is replaced by a new string of its units that
    /// fit, the others zero, and released.
    /// </summary>
    IntPtr UniqueChars(UniqueString us)
    {
        EnsureRuntime();
        var place = PlaceAddress(us.Place);
        var requested = us.Length is null ? IntPtr.Zero : Expression(us.Length);
        if (requested != IntPtr.Zero)
        {
            var notNegative = NewBlock("unique.length");
            LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.SLT, requested, LLVMConstInt(_i32, 0, 0), ""), FailureBlock(Failure.IndexOutOfRange), notNegative);
            MoveTo(notNegative);
        }
        var old = LLVMBuildLoad2(_builder, _ptr, place, "");
        var start = LLVMGetInsertBlock(_builder);
        var header = NewBlock("unique.header");
        var decide = NewBlock("unique.decide");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, old, ""), decide, header);
        MoveTo(header);
        var count = LLVMBuildLoad2(_builder, _i32, At(old, CountOffset), "");
        var held = LLVMBuildLoad2(_builder, _i32, At(old, LengthOffset), "");
        LLVMBuildBr(_builder, decide);
        MoveTo(decide);
        // A null string: no count, so never written where it is, and no units.
        var oldCount = LLVMBuildPhi(_builder, _i32, "");
        LLVMAddIncoming(oldCount, [LLVMConstInt(_i32, 0, 0), count], [start, header], 2);
        var oldLength = LLVMBuildPhi(_builder, _i32, "");
        LLVMAddIncoming(oldLength, [LLVMConstInt(_i32, 0, 0), held], [start, header], 2);
        var length = requested == IntPtr.Zero ? oldLength : requested;
        var inPlace = LLVMBuildAnd(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, oldCount, LLVMConstInt(_i32, 1, 0), ""),
            LLVMBuildICmp(_builder, LlvmIntPredicate.SLE, length, oldLength, ""), "");
        var cut = NewBlock("unique.cut");
        var copy = NewBlock("unique.copy");
        var done = NewBlock("unique.done");
        LLVMBuildCondBr(_builder, inPlace, cut, copy);
        MoveTo(cut);
        LLVMBuildStore(_builder, length, At(old, LengthOffset));
        LLVMBuildStore(_builder, LLVMConstInt(_i16, 0, 0), LLVMBuildGEP2(_builder, _i16, At(old, 16), [LLVMBuildZExt(_builder, length, _i64, "")], 1, ""));
        LLVMBuildBr(_builder, done);
        MoveTo(copy);
        var made = EmitCall(_stringNew.Type, _stringNew.Function, [length], mayThrow: false);
        var kept = LLVMBuildZExt(_builder, LLVMBuildSelect(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.SLT, length, oldLength, ""), length, oldLength, ""), _i64, "");
        var two = LLVMConstInt(_i64, 2, 0);
        LLVMBuildMemCpy(_builder, At(made, 16), 2, At(old, 16), 2, LLVMBuildMul(_builder, kept, two, ""));
        LLVMBuildMemSet(_builder, LLVMBuildGEP2(_builder, _i16, At(made, 16), [kept], 1, ""), LLVMConstInt(_i8, 0, 0),
            LLVMBuildMul(_builder, LLVMBuildSub(_builder, LLVMBuildZExt(_builder, length, _i64, ""), kept, ""), two, ""), 2);
        LLVMBuildStore(_builder, made, place);
        EmitCall(_release.Type, _release.Function, [old], mayThrow: false);
        var copied = LLVMGetInsertBlock(_builder);
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var result = LLVMBuildPhi(_builder, _ptr, "");
        LLVMAddIncoming(result, [old, made], [cut, copied], 2);
        return At(result, 16);
    }

    /// <summary>+ on strings concatenates, and == and != compare the code units; null counts as a string in both.</summary>
    IntPtr StringOperation(Binary b)
    {
        EnsureRuntime();
        var left = Expression(b.Left);
        var right = Expression(b.Right);
        return b.Op switch
        {
            BinaryOp.Add => EmitCall(_concat.Type, _concat.Function, [left, right], mayThrow: false),
            BinaryOp.Eq => EmitCall(_equals.Type, _equals.Function, [left, right], mayThrow: false),
            BinaryOp.Ne => LLVMBuildNot(_builder, EmitCall(_equals.Type, _equals.Function, [left, right], mayThrow: false), ""),
            _ => RefuseValue($"the operator {b.Op} on strings", b.Span),
        };
    }
}
