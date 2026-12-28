// The lowering's places (Lowering.cs): the addresses of fields, variables, unboxed values and other places.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    IntPtr FieldAddress(FieldRef field)
    {
        // A struct's field is inside the struct's place.
        if (_structs.TryGetValue(field.Class, out var s))
            return LLVMBuildStructGEP2(_builder, s.Type, PlaceAddress(field.Instance), (uint)s.Def.Fields.IndexOf(s.Def.Fields.First(f => f.Name == field.Field)), "");
        var info = _classes[field.Class];
        var instance = NullChecked(Expression(field.Instance));
        if (_trace && !info.Def.Counted) NotFreed(instance, FreedUse.Field);
        return LLVMBuildStructGEP2(_builder, info.Struct, instance, info.IndexOf(field.Field), "");
    }

    /// <summary>
    /// A reference that must not be null. C# throws NullReferenceException; until the runtime has it, null traps.
    /// The check is explicit because a load through null is undefined behavior in LLVM, which the optimizer exploits.
    /// </summary>
    /// <summary>A variable's address: its slot, or for a by-reference parameter the place its slot points to.</summary>
    IntPtr VariableAddress(string name)
    {
        var slot = _f.Variables[name].Slot;
        return _f.ByRef.Contains(name) ? LLVMBuildLoad2(_builder, _ptr, slot, "") : slot;
    }

    /// <summary>
    /// Where an unboxed value is: the box's after its header, once the box is checked to be one of the type, or of an enum
    /// whose underlying type it is (the word after the enum descriptor's VMT); null fails as a null reference.
    /// </summary>
    IntPtr UnboxedAddress(Unbox ub)
    {
        var box = NullChecked(Expression(ub.Object));
        var ok = NewBlock("unbox.ok");
        var descriptor = LLVMBuildLoad2(_builder, _ptr, box, "");
        var expected = BoxDescriptor(ub.Type);
        var exact = LLVMBuildOr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, descriptor, expected, ""),
            LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, LLVMBuildLoad2(_builder, _ptr, At(descriptor, CountedUnderlying), ""), expected, ""), "");
        LLVMBuildCondBr(_builder, exact, ok, FailureBlock(Failure.InvalidCast));
        MoveTo(ok);
        return At(box, 16);
    }

    IntPtr PlaceAddress(Expr place) => place switch
    {
        LocalRef l => VariableAddress(l.Name),
        ParamRef p => VariableAddress(p.Name),
        // A given result's storage (ResultPlaceVariable), which only a function with a given result names once given results are lowered.
        ResultPlace => VariableAddress(ResultPlaceVariable),
        GlobalRef g => GlobalAddress(g.Name),
        FieldRef f => FieldAddress(f),
        ArrayElement ae => ElementAddress(Expression(ae.Array), Expression(ae.Index), TypeOf(ae.Index), TypeOf(ae)),
        Sequence sq => SequencePlace(sq),
        Deref d => Expression(d.Pointer),
        Call c => CallPlace(c),
        StringChar sc => CharAddress(sc),
        _ => throw new InvalidOperationException("a by-reference argument that is not a place (the module was not verified)"),
    };

    /// <summary>A sequence's statements, then its place's address: C#'s temporary for an `in` argument that is a value.</summary>
    IntPtr SequencePlace(Sequence sq)
    {
        foreach (var statement in sq.Statements) Statement(statement);
        return PlaceAddress(sq.Value);
    }
}
