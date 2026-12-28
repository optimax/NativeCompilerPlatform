// The lowering's conversions (Lowering.cs).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// A conversion between numeric kinds, as C#'s unchecked conversions: an integer widens with its sign (zero for
    /// the unsigned kinds and char) and narrows to its low bits; floating point converts by the integer's sign, and
    /// to an integer saturates, NaN giving 0, as .NET 9 and later do (llvm.fpto[su]i.sat): to the 32- and 64-bit
    /// integers at their own range, and to byte, sbyte, short, ushort and char at int's, keeping the low bits, as
    /// .NET 10's JIT converts to them through int ((byte)300.0 is 44, (ushort)-2.5 65534; TO-DO "Platform:
    /// Conversions of Floats to the Small Integers").
    /// </summary>
    IntPtr NumericConversion(IntPtr value, HType from, HType to)
    {
        var target = LlvmType(to)!.Value;
        if (from.IsInteger && to.IsInteger)
        {
            int bits = Bits(from), wanted = Bits(to);
            return wanted > bits ? (from.IsUnsigned ? LLVMBuildZExt(_builder, value, target, "") : LLVMBuildSExt(_builder, value, target, ""))
                : wanted < bits ? LLVMBuildTrunc(_builder, value, target, "") : value;
        }
        _usesFloat = true;
        if (from.IsInteger)
            return from.IsUnsigned ? LLVMBuildUIToFP(_builder, value, target, "") : LLVMBuildSIToFP(_builder, value, target, "");
        if (to.IsFloating) return to == HType.F64 ? LLVMBuildFPExt(_builder, value, target, "") : LLVMBuildFPTrunc(_builder, value, target, "");
        var source = LlvmType(from)!.Value;
        if (Bits(to) < 32)
        {
            var throughInt = Intrinsic("llvm.fptosi.sat", [_i32, source]);
            var asInt = EmitCall(LLVMFunctionType(_i32, [source], 1, 0), throughInt, [value], mayThrow: false);
            return LLVMBuildTrunc(_builder, asInt, target, "");
        }
        var saturate = Intrinsic(to.IsUnsigned ? "llvm.fptoui.sat" : "llvm.fptosi.sat", [target, source]);
        return EmitCall(LLVMFunctionType(target, [source], 1, 0), saturate, [value], mayThrow: false);
    }

    IntPtr Conversion(HConvert cv)
    {
        var from = TypeOf(cv.Value);
        var to = cv.To;
        // A large struct boxed to an interface it implements (or via a value table): copy it in memory (BoxLarge) before
        // Expression() would load the struct whole, which expands per field into hundreds of kilobytes of code.
        if (from is StructType largeStruct && to is InterfaceType largeInterface && IsLarge(from))
        {
            IntPtr? table = (StructLists(largeStruct, largeInterface.Name) ? largeInterface.Name : ListedVariant(largeStruct, VariantSources(largeInterface.Name))
                ?? (ValueTable(from, largeInterface.Name) is null ? largeInterface.Name : null)) is { } listed
                ? StructTable(largeStruct, listed)
                : ValueTable(from, largeInterface.Name);
            if (table is { } interfaceTable)
            {
                var box = BoxLarge(cv.Value, from);
                return LLVMBuildInsertValue(_builder, LLVMBuildInsertValue(_builder, LLVMConstNull(FatType), box, 0, ""), interfaceTable, 1, "");
            }
        }
        var value = Expression(cv.Value);
        if (from == to) return value;
        // A class handle to a related handle or void*, and back, unchecked: the descriptor's address as it is (NCP0038 allows no other).
        if (from is ClassHandleType || to is ClassHandleType) return value;
        if (IsCom(from) || IsCom(to)) return ComConversion(from, to, value, cv.Span);
        // Pointers: to another pointer as they are, to and from integers as addresses.
        if (from is PointerType && to is PointerType || from is NullType && to is PointerType) return value;
        // The address of native code as a delegate that calls it (TO-DO "Platform: Delegates of Native Code").
        if (from is PointerType && to is DelegateType nativeDelegate) return NativeDelegate(value, nativeDelegate);
        if (from is PointerType)
        {
            var address = LLVMBuildPtrToInt(_builder, value, _iptr, "");
            int ptrBits = _ptrSize * 8, wanted = Bits(to);
            var target = LlvmType(to)!.Value;
            return wanted > ptrBits ? LLVMBuildZExt(_builder, address, target, "")
                : wanted < ptrBits ? LLVMBuildTrunc(_builder, address, target, "") : address;
        }
        if (to is PointerType)
        {
            int bits = Bits(from), ptrBits = _ptrSize * 8;
            var sized = bits < ptrBits ? (from.IsUnsigned ? LLVMBuildZExt(_builder, value, _iptr, "") : LLVMBuildSExt(_builder, value, _iptr, ""))
                : bits > ptrBits ? LLVMBuildTrunc(_builder, value, _iptr, "") : value;
            return LLVMBuildIntToPtr(_builder, sized, _ptr, "");
        }
        // A reference converts to its class's bases and to object without a change; anything else needs a check.
        if (from is ClassType fc && (to is ObjectType || (to is ClassType tc && IsSubclass(fc.Name, tc.Name)))) return value;
        if (from is NullType && LlvmType(to) == _ptr) return value;
        // To an interface: the object with its class's table for the interface; a null object gets no table.
        if (from is NullType && to is InterfaceType) return LLVMConstNull(FatType);
        // A class that implements the interface only by its variance (List<Cat> as IEnumerable<Animal>): its table for the
        // construction it implements, whose methods differ only in reference types (TO-DO "M6: Interface Variance").
        if (from is ClassType source && to is InterfaceType destination
            && (ClassImplements(source.Name, destination.Name) ? destination.Name : ImplementedVariant(source.Name, VariantSources(destination.Name))) is { } implemented)
        {
            var table = LLVMBuildSelect(_builder, LLVMBuildIsNull(_builder, value, ""), LLVMConstNull(_ptr), TableFor(source.Name, implemented), "");
            var withObject = LLVMBuildInsertValue(_builder, LLVMConstNull(FatType), value, 0, "");
            return LLVMBuildInsertValue(_builder, withObject, table, 1, "");
        }
        // A string to an interface strings implement (TO-DO "Native C#: Interfaces of Strings and Enum Boxes"): the string itself with the strings' table for the
        // interface; a null string gets no table.
        if (from is StringType && to is InterfaceType stringInterface && ValueTable(HType.String, stringInterface.Name) is { } stringTable)
        {
            var table = LLVMBuildSelect(_builder, LLVMBuildIsNull(_builder, value, ""), LLVMConstNull(_ptr), stringTable, "");
            return LLVMBuildInsertValue(_builder, LLVMBuildInsertValue(_builder, LLVMConstNull(FatType), value, 0, ""), table, 1, "");
        }
        // A struct to an interface it implements: a box of it, with the table of the struct's box for the interface.
        // One it implements only by variance: the table of the construction it lists (TO-DO "M6: Interface Variance").
        // C#'s decimal and the stand-ins of Int128 and UInt128, to an interface they do not list that the module says they
        // implement natively, take their value table below, as their boxes' type tests do (CompleteInterfaceLookups; TO-DO
        // "Native C#: The Floating-Point Types' Exponents and Significands").
        if (from is StructType boxedStruct && to is InterfaceType boxedInterface
            && (StructLists(boxedStruct, boxedInterface.Name) ? boxedInterface.Name : ListedVariant(boxedStruct, VariantSources(boxedInterface.Name))
                ?? (ValueTable(from, boxedInterface.Name) is null ? boxedInterface.Name : null)) is { } listedInterface
            && StructTable(boxedStruct, listedInterface) is { } structTable)
        {
            EnsureRuntime();
            var box = EmitCall(_arrayNew.Type, _arrayNew.Function, [LLVMConstInt(_i64, 1, 0), LLVMSizeOf(LlvmType(from)!.Value), BoxDescriptor(from)], mayThrow: false);
            LLVMBuildStore(_builder, value, At(box, PayloadOffset));
            return LLVMBuildInsertValue(_builder, LLVMBuildInsertValue(_builder, LLVMConstNull(FatType), box, 0, ""), structTable, 1, "");
        }
        // A primitive, or C#'s decimal, to an interface the type implements: a box of it, with the table of its boxes for the
        // interface (TO-DO "Native C#: Gaps in Everyday C#", item 10).
        if (from is PrimitiveType or StructType && to is InterfaceType valueInterface && ValueTable(from, valueInterface.Name) is { } valueTable)
        {
            EnsureRuntime();
            var box = EmitCall(_arrayNew.Type, _arrayNew.Function, [LLVMConstInt(_i64, 1, 0), LLVMSizeOf(LlvmType(from)!.Value), BoxDescriptor(from)], mayThrow: false);
            LLVMBuildStore(_builder, value, At(box, PayloadOffset));
            return LLVMBuildInsertValue(_builder, LLVMBuildInsertValue(_builder, LLVMConstNull(FatType), box, 0, ""), valueTable, 1, "");
        }
        // An array to an interface arrays implement: the array with their table; and back, checked by the table.
        if (from is ArrayType array && to is InterfaceType arrayInterface && ArrayTable(array, arrayInterface.Name, cv.Span) is { } arrayTable)
        {
            var table = LLVMBuildSelect(_builder, LLVMBuildIsNull(_builder, value, ""), LLVMConstNull(_ptr), arrayTable, "");
            return LLVMBuildInsertValue(_builder, LLVMBuildInsertValue(_builder, LLVMConstNull(FatType), value, 0, ""), table, 1, "");
        }
        // An interface's array that its elements' representation keeps it from being natively is refused (ArrayChecked; Variance.cs).
        if (from is InterfaceType && to is ArrayType interfaceArray)
        {
            var instance = LLVMBuildExtractValue(_builder, value, 0, "");
            ArrayChecked(instance, interfaceArray);
            return instance;
        }
        if (from is InterfaceType && to is ObjectType) return LLVMBuildExtractValue(_builder, value, 0, "");
        // To a base of the interface: the object with its table for the base, which the table holds; null stays null.
        if (from is InterfaceType derived && to is InterfaceType baseInterface && BaseIndex(derived.Name, baseInterface.Name) is var k and >= 0)
            return ToBase(value, k);
        // To a construction of its definition that it converts to by variance (IEnumerable<Cat> as IEnumerable<Animal>):
        // the same object and table, whose methods differ only in reference types; or its base's that does (IList<Cat>
        // as IEnumerable<Animal>). TO-DO "M6: Interface Variance".
        if (from is InterfaceType variantFrom && to is InterfaceType variantTo && VariantSources(variantTo.Name) is { Count: > 0 } variantSources)
        {
            if (Named(variantSources, variantFrom.Name)) return value;
            var fromBases = BasesOf(variantFrom.Name);
            for (int kb = 0; kb < fromBases.Count; kb++)
                if (Named(variantSources, fromBases[kb].Name)) return ToBase(value, kb);
        }
        // To an interface the static type does not implement: the table of the object's runtime type for it (__nc_as.I);
        // null passes, and an object whose type does not implement it fails.
        if (to is InterfaceType dynamicInterface && from is ObjectType or ClassType or InterfaceType)
        {
            var instance = from is InterfaceType ? LLVMBuildExtractValue(_builder, value, 0, "") : value;
            var table = InterfaceTableOf(instance, dynamicInterface.Name);
            var passes = LLVMBuildOr(_builder, LLVMBuildIsNull(_builder, instance, ""), LLVMBuildIsNotNull(_builder, table, ""), "");
            var ok = NewBlock("cast.ok");
            LLVMBuildCondBr(_builder, passes, ok, CastFailureBlock(instance, to));
            MoveTo(ok);
            return LLVMBuildInsertValue(_builder, LLVMBuildInsertValue(_builder, LLVMConstNull(FatType), instance, 0, ""), table, 1, "");
        }
        // An array to an array of a base of its element type is the same array (covariance), whose stores are checked
        // (StoreAllowed); an object to an array, checked by its descriptor (IsArrayOf). TO-DO "M3: Array Covariance".
        if (from is ArrayType && to is ArrayType) return value;
        if (from is ObjectType && to is ArrayType checkedArray)
        {
            ArrayChecked(value, checkedArray);
            return value;
        }
        // A string, an array or a delegate (a counted object as an array is, with a descriptor of its own; TO-DO "M6: Binder: Non-Generic Interfaces")
        // in an object slot is the same pointer; out of one, a string is checked.
        if (from is StringType or ArrayType or DelegateType && to is ObjectType) return value;
        // A delegate as another delegate type whose parameters and result each keep their representation (C#'s variance, a
        // class's reference as a base's): the same delegate (TO-DO "M6: Binder: the Platform's Stages"); the frontend adapts others.
        if (from is DelegateType fromDelegate && to is DelegateType toDelegate && DelegateKeepsRepresentation(fromDelegate, toDelegate)) return value;
        // An interface reference to a string (`source is string s` of an IEnumerable<T>): its object, checked.
        if (from is InterfaceType && to is StringType)
        {
            var held = LLVMBuildExtractValue(_builder, value, 0, "");
            var passes = LLVMBuildOr(_builder, LLVMBuildIsNull(_builder, held, ""), TypeTestOf(held, HType.String, cv.Span), "");
            var ok = NewBlock("cast.ok");
            LLVMBuildCondBr(_builder, passes, ok, CastFailureBlock(held, to));
            MoveTo(ok);
            return held;
        }
        // From an object to a string, or to a delegate (any delegate, as the type test takes it): checked.
        if (from is ObjectType && to is StringType or DelegateType)
        {
            var passes = LLVMBuildOr(_builder, LLVMBuildIsNull(_builder, value, ""), TypeTestOf(value, to, cv.Span), "");
            var ok = NewBlock("cast.ok");
            LLVMBuildCondBr(_builder, passes, ok, CastFailureBlock(value, to));
            MoveTo(ok);
            return value;
        }
        // To the root class from an object, interface, string or array reference: every object is one, a string, an
        // array or a box too, whose descriptors have the root's VMT (a constrained call of object's method on an array
        // type argument, TO-DO "M5: The Parser Module").
        // A delegate too, whose descriptor has it as well (a constrained Equals of a struct's delegate field; TO-DO "M6: Binder: Objects II").
        if (to is ClassType rootClass && _classes.TryGetValue(rootClass.Name, out var rootInfo) && module.IsRoot(rootInfo.Def) && from is ObjectType or InterfaceType or StringType or ArrayType or DelegateType)
            return from is InterfaceType ? LLVMBuildExtractValue(_builder, value, 0, "") : value;
        // A downcast, from a base class, object or an interface: null passes, an object of another class fails.
        if (to is ClassType castTo && from is ClassType or ObjectType or InterfaceType)
        {
            var instance = from is InterfaceType ? LLVMBuildExtractValue(_builder, value, 0, "") : value;
            var passes = LLVMBuildOr(_builder, LLVMBuildIsNull(_builder, instance, ""), IsInstanceOf(instance, castTo.Name), "");
            var ok = NewBlock("cast.ok");
            LLVMBuildCondBr(_builder, passes, ok, CastFailureBlock(instance, to));
            MoveTo(ok);
            return instance;
        }
        if ((from.IsInteger || from.IsFloating) && (to.IsInteger || to.IsFloating)) return NumericConversion(value, from, to);
        return RefuseValue($"a conversion from {from} to {to}", cv.Span);
    }
}
