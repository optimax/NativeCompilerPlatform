// The lowering's boxing and nullable values (Lowering.cs).
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    /// <summary>
    /// A value put in an object slot: a string or an array as it is, counted there dynamically; a primitive in a new box
    /// (NC-007 Rev. 2). An enum or a struct would need a box of its own type, and is refused.
    /// </summary>
    Expr ToObject(Expr value, ITypeSymbol from, SyntaxNode at)
    {
        // A value of a type parameter: the specialization pass boxes it, or not, by its type argument.
        if (from is ITypeParameterSymbol) return new H.Convert(value, HType.Object) { Span = At(at) };
        // A T? boxes as C# does: null without a value, else a box of the value.
        if (NullableOf(from) is { } boxedValue)
        {
            var held = Temporary(from, at);
            return new Sequence([new Assign(new LocalRef(held), value) { Span = At(at) }],
                new Conditional(new HasValue(new LocalRef(held)), ToObject(new ValueOf(new LocalRef(held), false), boxedValue, at), new Const(null, HType.Null))) { Span = At(at) };
        }
        // An anonymous object, a struct natively, boxed (TO-DO "M6: Binder: Query Expressions").
        if (IsAnonymous(from)) return new Box(value) { Span = At(at) };
        // A rectangular array's object (TO-DO "Native C#: Rectangular Arrays as Objects").
        if (from is IArrayTypeSymbol { Rank: > 1 } rectangular) return RectangularObject(value, rectangular, at);
        // A reference as it is: a string, an array, a class object.
        if (from.IsReferenceType) return new H.Convert(value, HType.Object) { Span = At(at) };
        // A struct the core stands in for compares as its stand-in does, which may give .NET's comparison of the fields (DictionaryEntry; TO-DO "M6: Binder: Non-Generic Interfaces").
        var standIn = NativeCore.StandInStructName(from) is { } standInName ? model.Compilation.GetTypeByMetadataName(standInName) : null;
        // A boxed distinct type is of its type, as an enum's box is, its bits compared and hashed by its box's VMT (the across draft's section 6.14).
        if (Distinct(from) is not null) return new Box(value) { Span = At(at), Enum = (EnumType)TypeArgument(from, at) };
        // A boxed enum is of its enum, not of its underlying type (`o is Color`, not `o is int`).
        if (from.TypeKind == TypeKind.Enum)
        {
            EnumToString(from);
            return new Box(value) { Span = At(at), Enum = (EnumType)TypeArgument(from, at) };
        }
        // A struct of the program boxes as itself; one whose Equals and GetHashCode .NET would make by reflection over
        // its fields (it overrides neither and has fields other than integers, chars, bools and enums) is refused.
        if (from.TypeKind == TypeKind.Struct && from.SpecialType == SpecialType.None)
            return !IsProgramStruct(from) && NativeCore.StandInStructName(from) is null && !NativeCore.DefinesStruct(from) ? Fail<Expr>(at, "boxing a struct", new Const(null, HType.Null))
                // KeyValuePair, which the frontend defines, and a struct of the program, which gets .NET's ValueType comparison
                // where it overrides neither (ValueTypeEquality; TO-DO "M6: Binder: Objects II"), compare as .NET's do.
                : NativeCore.DefinesStruct(from) || IsProgramStruct(from) && !from.IsRefLikeType || Overrides(from, "Equals") && Overrides(from, "GetHashCode") || standIn is not null && Overrides(standIn, "Equals") && Overrides(standIn, "GetHashCode")
                    || BitComparable(from) ? new Box(value) { Span = At(at) }
                : Fail<Expr>(at, "boxing a struct that compares its fields by reflection", new Const(null, HType.Null));
        return new Box(value) { Span = At(at) };
    }

    /// <summary>Whether a struct overrides one of object's methods.</summary>
    static bool Overrides(ITypeSymbol type, string name) =>
        type.GetMembers(name).OfType<IMethodSymbol>().Any(m => m.IsOverride && NativeCore.ObjectMethodOf(m) is not null);

    /// <summary>The bytes of an integer: Pascal's distinct types are 1, 2 and 4 (the across draft's section 6.14).</summary>
    static int IntegerBytes(PrimitiveType integer) => integer.Kind switch
    {
        PrimitiveKind.I8 or PrimitiveKind.U8 => 1,
        PrimitiveKind.I16 or PrimitiveKind.U16 => 2,
        PrimitiveKind.I32 or PrimitiveKind.U32 => 4,
        _ => 8,
    };

    /// <summary>Whether .NET compares a struct by its bits: its fields are integers, chars, bools, enums, a view's distinct types and such structs.</summary>
    static bool BitComparable(ITypeSymbol type) => type.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic).All(f =>
        f.Type.TypeKind == TypeKind.Enum || Distinct(f.Type) is not null || f.Type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_SByte
            or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32
            or SpecialType.System_Int64 or SpecialType.System_UInt64
        // A fixed-size buffer and a pointer are bits too (TO-DO "M6: Binder: Objects II").
        || f.IsFixedSizeBuffer || f.Type.TypeKind == TypeKind.Pointer
        || IsProgramStruct(f.Type) && BitComparable(f.Type));

    /// <summary>
    /// How many fields a constrained call's ValueType Equals compares in place for a struct .NET compares by its bits (the
    /// specializer's FieldsEqual): each field, a nested struct's own unless they are more than LargeStructFields, when it
    /// has an Equals of its own (ValueTypeEquality; TO-DO "Native C#: The Equality of Structs of Thousands of Fields").
    /// </summary>
    static int BitFields(ITypeSymbol type) => type.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic)
        .Sum(f => IsProgramStruct(f.Type) && Distinct(f.Type) is null && BitFields(f.Type) is var nested && nested <= LargeStructFields ? nested : 1);

    /// <summary>
    /// Whether a struct has no padding, as .NET's CanCompareBits asks before it compares a struct's bytes: each field where
    /// the last one ended, a nested struct's too, and none after the last (a union of one storage has none).
    /// </summary>
    static bool TightlyPacked(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol structType || IsExplicitLayout(structType)) return true;
        int end = 0, alignment = 1;
        foreach (var field in InstanceFields(structType))
        {
            (int Size, int Alignment)? layout = !field.IsFixedSizeBuffer ? NaturalLayout(field.Type)
                : field.Type is IPointerTypeSymbol buffer && NaturalLayout(buffer.PointedAtType) is var (element, aligned) ? (element * field.FixedSize, aligned) : null;
            if (layout is not var (size, fieldAlignment) || end % fieldAlignment != 0 || IsProgramStruct(field.Type) && Distinct(field.Type) is null && !TightlyPacked(field.Type)) return false;
            end += size;
            alignment = Math.Max(alignment, fieldAlignment);
        }
        return end % alignment == 0;
    }

    /// <summary>
    /// The group of fields from the k-th on that a large struct's Equals compares by a loop (ValueTypeEquality): the shortest
    /// one, of at most LargeStructFields fields, whose types repeat at least FieldsLooped times in a row, and how many times;
    /// (1, 1) for none. Fields of one type lie an element's size apart; the groups of a longer pattern lie a stride apart only
    /// where each begins as the first did, which a first field as aligned as any of them (eight bytes; Alignment) makes sure of.
    /// </summary>
    static (int Period, int Times) Repeated(ImmutableArray<Field> fields, List<IFieldSymbol> symbols, int k)
    {
        for (int period = 1; period <= LargeStructFields && k + period * FieldsLooped <= fields.Length; period++)
        {
            if (fields.Skip(k).Take(period).Any(f => f.Type is FixedBufferType)) continue;
            if (period > 1 && (Alignment(symbols[k].Type) != 8 || symbols.Skip(k).Take(period).Any(f => Alignment(f.Type) is not (>= 1 and <= 8)))) continue;
            int times = 1;
            while (k + (times + 1) * period <= fields.Length && Enumerable.Range(0, period).All(i => fields[k + times * period + i].Type == fields[k + i].Type)) times++;
            if (times >= FieldsLooped) return (period, times);
        }
        return (1, 1);
    }

    /// <summary>
    /// A field type's alignment natively, where it is known: a primitive's size, eight for a string, a class, an array, a
    /// delegate and a pointer, an enum's underlying type's, and a struct's largest field's; null for any other type (an
    /// interface's reference, a nullable, a decimal, a type parameter, a rectangular array, an anonymous type).
    /// </summary>
    static int? Alignment(ITypeSymbol type)
    {
        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean or SpecialType.System_Byte or SpecialType.System_SByte: return 1;
            case SpecialType.System_Char or SpecialType.System_Int16 or SpecialType.System_UInt16: return 2;
            case SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Single: return 4;
            case SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Double or SpecialType.System_IntPtr or SpecialType.System_UIntPtr
                or SpecialType.System_String or SpecialType.System_Object: return 8;
        }
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlying }) return Alignment(underlying);
        // A view's distinct type is its integer (the across draft's section 6.14).
        if (Distinct(type) is { } distinct) return IntegerBytes(distinct);
        if (type.IsAnonymousType || type is IArrayTypeSymbol { Rank: > 1 }) return null;
        if (type.TypeKind is TypeKind.Pointer or TypeKind.Class or TypeKind.Array or TypeKind.Delegate) return 8;
        if (!IsProgramStruct(type) || IsExplicitLayout((INamedTypeSymbol)type)) return null;
        int alignment = 1;
        foreach (var field in InstanceFields((INamedTypeSymbol)type))
        {
            if (field.IsFixedSizeBuffer || Alignment(field.Type) is not { } fieldAlignment) return null;
            alignment = Math.Max(alignment, fieldAlignment);
        }
        return alignment;
    }

    /// <summary>
    /// A value converted to T?: a T (or a value of a type that converts to T) wrapped; a narrower T? (int? to long?)
    /// widened when it has a value, else none.
    /// </summary>
    Expr ToNullable(Expr value, ITypeSymbol from, ITypeSymbol to, SyntaxNode at)
    {
        var target = NullableOf(to)!;
        var targetType = Type(target, at);
        // The value converted to the target's: to or from a decimal through the core's (a char's to a decimal?; TO-DO "Self-Hosting: The Gaps").
        Expr Converted(Expr v, ITypeSymbol valueType) => Type(valueType, at) == targetType ? v
            : DecimalConversion(v, valueType, target, at) ?? new H.Convert(v, targetType);
        if (NullableOf(from) is { } fromValue)
        {
            var held = Temporary(from, at);
            var widened = Converted(new ValueOf(new LocalRef(held), false), fromValue);
            return new Sequence([new Assign(new LocalRef(held), value) { Span = At(at) }],
                new Conditional(new HasValue(new LocalRef(held)), new MakeNullable(widened), new Default(new NullableType(targetType)))) { Span = At(at) };
        }
        return new MakeNullable(Converted(value, from)) { Span = At(at) };
    }

    /// <summary>(T?)o: null for null, else the box's value, checked, wrapped.</summary>
    Expr UnboxNullable(CastExpressionSyntax cast)
    {
        var nullableType = Type(model.GetTypeInfo(cast).Type, cast);
        var held = Temporary(model.GetTypeInfo(cast.Expression).Type, cast.Expression);
        return new Sequence([new Assign(new LocalRef(held), Expr(cast.Expression)) { Span = At(cast) }],
            new Conditional(new Binary(BinaryOp.Eq, new LocalRef(held), new Const(null, HType.Null)), new Default(nullableType),
                new MakeNullable(new Unbox(new LocalRef(held), ((NullableType)nullableType).Value)))) { Span = At(cast) };
    }
}
