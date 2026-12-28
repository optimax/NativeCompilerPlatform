// The lowering's arrays (Lowering.cs): array descriptors, element addresses and new arrays.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// The descriptor of arrays of an element type: its destroy function releases counted elements (a struct's counted
    /// fields in each, after its finalizer), its name is .NET's name of the array type, which object's ToString reads, and
    /// its element word the element type's descriptor, which array covariance reads (ElementDescriptor, Assignable).
    /// </summary>
    IntPtr ArrayDescriptor(HType element)
    {
        if (_arrayDescriptors.TryGetValue(element, out var known)) return known;
        EnsureRuntime();
        var destroy = ElementsDestroyed(element) ? ElementArrayDestroy(element)
            : IsCountedType(element) ? _arrayDestroy : LLVMConstNull(_ptr);
        var name = NetName(element) + "[]";
        var elementDescriptor = ElementDescriptor(element);
        // Arrays of an integer type or an enum name their kind's arrays in the word after their VMT, as an enum's box names its type's
        // box; the kind's own arrays name none (IsArrayOf, IntegerKind).
        var underlying = IntegerKind(element) is { } kind && kind != element ? ArrayDescriptor(kind) : IntPtr.Zero;
        var descriptor = Descriptor("desc.Array." + name, destroy, Literal(name), underlying: underlying, map: ElementsMap(element), element: elementDescriptor);
        // Its element type's record, made with the VMT (ElementTypes.cs).
        _arrayElements[descriptor] = element;
        return _arrayDescriptors[element] = descriptor;
    }

    /// <summary>The kind of an integer element as .NET's arrays are each other's (ArrayType.IntegerKind); null for any other element.</summary>
    static PrimitiveType? IntegerKind(HType element) => new ArrayType(element).IntegerKind;

    /// <summary>The descriptor of the arrays of an integer element's kind (IntegerKind), whose arrays and the kind's are each other's; null for another element.</summary>
    IntPtr? IntegerArrays(HType element) => IntegerKind(element) is { } kind ? ArrayDescriptor(kind) : null;

    /// <summary>A closed type's runtime name, as .NET's Type.ToString() writes it (RuntimeNames; TO-DO "M6: Binder: Type Reflection").</summary>
    string NetName(HType type) => RuntimeNames.Of(type, named => named switch
    {
        ClassType c when _classes.TryGetValue(c.Name, out var info) => info.Def.RuntimeName ?? c.Name,
        StructType s when _structs.TryGetValue(s.Name, out var structInfo) => structInfo.Def.RuntimeName,
        InterfaceType i when _interfaceDefs.TryGetValue(i.Name, out var interfaceDef) => interfaceDef.RuntimeName,
        _ => null,
    });

    /// <summary>An element's address: a null array fails as a null reference, an index outside [0, length) as IndexOutOfRange.</summary>
    IntPtr ElementAddress(IntPtr array, IntPtr index, HType indexType, HType elementType)
    {
        NullChecked(array);
        if (indexType != HType.I64) index = LLVMBuildSExt(_builder, index, _i64, "");
        var length = LLVMBuildZExt(_builder, Tagged(LLVMBuildLoad2(_builder, _i32, At(array, LengthOffset), ""), _tbaa.Length), _i64, "");
        // Compared unsigned, a negative index is above every length.
        var ok = NewBlock("index.ok");
        LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.UGE, index, length, ""), FailureBlock(Failure.IndexOutOfRange), ok);
        MoveTo(ok);
        return LLVMBuildGEP2(_builder, LlvmType(elementType)!.Value, At(array, 16), [index], 1, "");
    }

    /// <summary>
    /// new T[n]: a negative length fails as Overflow (C#'s OverflowException); __nc_array_new then allocates zeroed
    /// elements behind the header, with a count of one and the descriptor that says whether they are counted.
    /// </summary>
    IntPtr NewArrayOf(NewArray na)
    {
        EnsureRuntime();
        var length = Expression(na.Length);
        if (TypeOf(na.Length) != HType.I64) length = LLVMBuildSExt(_builder, length, _i64, "");
        var ok = NewBlock("length.ok");
        LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.SLT, length, LLVMConstInt(_i64, 0, 0), ""), FailureBlock(Failure.Overflow), ok);
        MoveTo(ok);
        return EmitCall(_arrayNew.Type, _arrayNew.Function, [length, LLVMSizeOf(LlvmType(na.Element)!.Value), ArrayDescriptor(na.Element)], mayThrow: false);
    }
}
