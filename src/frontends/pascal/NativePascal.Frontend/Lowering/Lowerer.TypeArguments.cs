// Generic type arguments as HNIR's types (TO-DO-PAS "Native Pascal: Generic Type Arguments as HNIR's Types"; the generics draft,
// Documents/architecture/generics-v1-draft.md, sections 12.2 and 12.11, item 1). Delphi makes an instance for each distinct type
// argument, and so does the binder (Binder.Construct): TBox<TCount>, of TCount = type Integer, is not TBox<Integer>, though both
// arguments are HNIR's i32. So a Pascal type given as a type argument is the HNIR type itself only where it is the type's own:
// System's type of a primitive, of string and of void* (Integer i32, Byte u8, Double f64, Boolean bool, Char char, string string,
// Pointer void*, NativeInt nint and NativeUInt nuint: the Pascal types C#'s view of HNIR's primitives names, so that TList<Integer>
// from Pascal and TList<int> from C# are one instantiation, and TList<NativeInt> and TList<nint> one, apart from TList<Int64>
// and TList<long>, by the user's answer (b) to TO-DO-PAS "Native Pascal: C#'s int* and nint as One Type With Pascal's PInteger
// and NativeInt in Generics"); a class, an interface, a record, Currency, Comp and Real48, each HNIR's type of its own; an anonymous
// class reference. System's TArray<T>, its instances and their aliases (TBytes) are
// HNIR's counted array of their argument as a type argument, C#'s T[] itself (the user's answer to TO-DO-PAS "Native Pascal:
// TArray<T> and a C# Array as One Type in Generics"): TArray<Integer> is i32[], so that TList<TArray<Integer>> from Pascal and
// List<int[]> from C# are one instantiation; TArray<TCount> is an array of TCount's DistinctType. A named enumeration and
// ByteBool, WordBool and LongBool are their EnumTypes, as the declarations and an array's element give them (ArrayElementOf).
// Any other type is a DistinctType named by its identity (TypeIdentity) over its HNIR type as an array's element holds it:
// TCount, a subrange (of an enumeration, over the enumeration's EnumType), AnsiChar, type NativeInt, Extended, TDateTime, AnsiString,
// WideString, a named dynamic array or pointer, an anonymous dynamic array (a type of its own to the binder), an anonymous pointer
// (each a type of its own to the binder, each one inference gives too, as dcc64 37.0's: Binder.InferredPointer), a set, a static
// array (each anonymous one of no managed elements that inference gives a type of its own too: Binder.InferredArray), a
// procedural type, a variant, a file, an anonymous enumeration or subrange; another generic type's instance by its
// definition's name, with its type arguments (TMy<Integer> of TMy<T> = array of T is Unit.TMy over i32[] of [i32]). As an
// instance's arguments (TypeArgumentsOf), an anonymous dynamic array or another generic type's of an instance the binder takes
// as TArray<X>'s, as dcc64 37.0 does (TBox<array of Integer>, Same(A), TBox<TMy<Integer>> as TBox<TArray<Integer>>;
// Binder.SharedInstance and Made), is TArray<X>'s X[] (SystemArrayOf); of one the binder keeps apart, its own. A type
// parameter is HNIR's TypeParameterType, and its constraints its TypeParameterDef's: class as Class, record as Struct,
// constructor as New and Class (dcc64 takes only a class for it, E2513), its class as BaseClass, its interfaces as
// Interfaces. While the frontend still specializes its generics (Lowerer.Generics.cs), no module carries these forms:
// tests\PascalSemantics checks them through TypeArgumentForms and InstanceArgumentForms.
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// A Pascal type as a generic type argument: a type parameter's TypeParameterType; System's TArray&lt;T&gt;'s instance HNIR's
    /// array of its argument as a type argument; a named enumeration's or a wide Boolean's EnumType; the HNIR type itself where
    /// the type is its own (OwnsType); else a DistinctType of the type's identity over its HNIR type as an array's element holds
    /// it, a generic type's instance by its definition's name with its type arguments.
    /// </summary>
    HType TypeArgumentOf(TypeSymbol type, SyntaxNode? at)
    {
        if (type.TypeKind == TypeKind.TypeParameter) return new TypeParameterType(type.Name);
        if (IsSystemArray(type)) return new ArrayType(TypeArgumentsOf(type, at)[0]);
        var lowered = Lower(type, at);
        var element = ArrayElementOf(type, lowered);
        if (element is EnumType && TypeRelations.Root(type) == type) return element;
        if (OwnsType(type, lowered)) return lowered;
        if (type.GenericDefinition is not { } definition) return new DistinctType(TypeIdentity(type), element);
        // Its definition's name, the same for each instance and in each build (TypeIdentity's numbers left out: the arities of
        // TFunc<TResult> and TFunc<T, TResult> tell them apart), which its type arguments complete.
        var name = (definition.Unit?.CodeName ?? "System") + "." + TypePath(definition);
        return new DistinctType(name, element) { TypeArguments = TypeArgumentsOf(type, at) };
    }

    /// <summary>
    /// A generic type's or routine's instance's type arguments as HNIR's types (TypeArgumentOf), as the binder made it: of one
    /// that is System's TArray&lt;X&gt;'s instance (PascalCompilation.SystemArrayInstances, Binder.Made), each argument that is
    /// an anonymous dynamic array or another generic type's as TArray&lt;X&gt; of its structure (SystemArrayOf), so that
    /// TBox&lt;array of Integer&gt;, Same(A) of A: array of Integer and TBox&lt;TMy&lt;Integer&gt;&gt;, each the binder's
    /// TBox&lt;TArray&lt;Integer&gt;&gt; or Same&lt;TArray&lt;Integer&gt;&gt;, have i32[], as C#'s int[] (the generics draft's
    /// section 12.2). An instance of a second anonymous array the binder keeps apart has its argument's own DistinctType.
    /// </summary>
    ImmutableArray<HType> TypeArgumentsOf(Symbol instance, SyntaxNode? at)
    {
        IReadOnlyList<TypeSymbol> given = instance switch { TypeSymbol type => type.TypeArguments, RoutineSymbol routine => routine.TypeArguments, _ => [] };
        bool systemArrays = compilation.SystemArrayInstances.Contains(instance);
        var arguments = ImmutableArray.CreateBuilder<HType>(given.Count);
        foreach (var argument in given) arguments.Add(systemArrays && TypeRelations.IsStructuralArray(argument) ? SystemArrayOf(argument, at) : TypeArgumentOf(argument, at));
        return arguments.MoveToImmutable();
    }

    /// <summary>
    /// An anonymous dynamic array or a generic type's as System's TArray&lt;X&gt; of its structure is as a type argument: HNIR's
    /// counted array of its element's form, an element of either kind of array as TArray's too (array of array of Integer
    /// i32[][], as TArray&lt;TArray&lt;Integer&gt;&gt;).
    /// </summary>
    HType SystemArrayOf(TypeSymbol array, SyntaxNode? at) =>
        new ArrayType(TypeRelations.IsStructuralArray(array.ElementType!) ? SystemArrayOf(array.ElementType!, at) : TypeArgumentOf(array.ElementType!, at));

    /// <summary>
    /// Whether a type is its HNIR type's own as a type argument: System's type of a primitive, of string and of void* (OwnName);
    /// a class, an interface, a record and Currency, Comp and Real48 that are their own roots, each HNIR's type of its own; an
    /// anonymous class reference. Not an anonymous dynamic array: its HNIR type is TArray's (IsSystemArray), and the binder makes
    /// an instance of it apart from TArray's where it makes one before TArray's of another anonymous array (Binder.Made), its
    /// instance's argument then a type of its own. Not an anonymous pointer: the binder makes each a type of its own, each one
    /// written and each one inference gives, as dcc64 37.0 does (Binder.InferredPointer), its instances apart from every other
    /// pointer's, so that i32* of two would merge what the binder keeps apart. Not a static array, a struct of its elements
    /// that two such arrays share (ArrayStruct), each one inference gives a type of its own to the binder (Binder.InferredArray).
    /// </summary>
    bool OwnsType(TypeSymbol type, HType lowered)
    {
        if (TypeRelations.Root(type) != type) return false;
        switch (lowered)
        {
            case PrimitiveType or StringType or PointerType { Element: VoidType }:
                return OwnName(lowered) is { } name && SystemType(name) == type;
            // HNIR's object, C#'s System.Object (Lowerer.CSharp.cs); not the lowering's ObjectType, TObject.
            case ClassType or InterfaceType or H.ObjectType:
                return true;
            case StructType:
                return type.TypeKind == TypeKind.Record || IsScaled(lowered) || IsReal48(lowered);
        }
        return type.Name.Length == 0 && type.TypeKind == TypeKind.ClassReference;
    }

    /// <summary>
    /// Whether a type is an instance of System's TArray&lt;T&gt; (an alias of one too, TBytes): as a type argument HNIR's counted
    /// array of its argument, C#'s T[] itself (the generics draft's section 12.2), not another generic type's dynamic array.
    /// </summary>
    bool IsSystemArray(TypeSymbol type) =>
        type is { TypeKind: TypeKind.DynamicArray, TypeArguments.Count: 1, GenericDefinition: { Arity: 1 } definition }
        && definition.Unit == compilation.System && definition.Name.Equals("TArray", StringComparison.OrdinalIgnoreCase);

    /// <summary>The System type that owns a primitive, string or void* as a type argument: the one C#'s view names it by (CSharpViews' PascalName).</summary>
    static string? OwnName(HType type) => type switch
    {
        StringType => "string",
        PointerType => "Pointer",
        PrimitiveType primitive => primitive.Kind switch
        {
            PrimitiveKind.Bool => "Boolean", PrimitiveKind.Char => "Char", PrimitiveKind.I8 => "ShortInt", PrimitiveKind.U8 => "Byte",
            PrimitiveKind.I16 => "SmallInt", PrimitiveKind.U16 => "Word", PrimitiveKind.I32 => "Integer", PrimitiveKind.U32 => "Cardinal",
            PrimitiveKind.I64 => "Int64", PrimitiveKind.U64 => "UInt64", PrimitiveKind.F32 => "Single", PrimitiveKind.F64 => "Double",
            PrimitiveKind.NInt => "NativeInt", PrimitiveKind.NUInt => "NativeUInt", _ => null,
        },
        _ => null,
    };

    /// <summary>
    /// A type parameter as HNIR's definition of it, with its constraints: class as Class, record as Struct, constructor as New
    /// and Class (dcc64 takes only a class for it: E2513, Binder.CheckConstraints), its class as BaseClass, its interfaces as
    /// Interfaces. A constraint made of a type parameter (T: IComparable&lt;T&gt;) waits for generics lowered as templates.
    /// </summary>
    TypeParameterDef TypeParameterDefOf(TypeSymbol parameter, SyntaxNode? at)
    {
        var constraints = TypeParameterConstraints.None;
        if (parameter.Constraints.HasFlag(TypeConstraints.Class)) constraints |= TypeParameterConstraints.Class;
        if (parameter.Constraints.HasFlag(TypeConstraints.Record)) constraints |= TypeParameterConstraints.Struct;
        if (parameter.Constraints.HasFlag(TypeConstraints.Constructor)) constraints |= TypeParameterConstraints.New | TypeParameterConstraints.Class;
        var interfaces = ImmutableArray.CreateBuilder<HType>(parameter.Interfaces.Count);
        foreach (var required in parameter.Interfaces) interfaces.Add(ConstraintType(required, at));
        return new TypeParameterDef(parameter.Name)
        {
            Constraints = constraints,
            BaseClass = parameter.BaseType is { } baseClass ? ConstraintType(baseClass, at) : null,
            Interfaces = interfaces.MoveToImmutable(),
        };
    }

    /// <summary>A constraint's class or interface as HNIR's type; refused where it is made of a type parameter.</summary>
    HType ConstraintType(TypeSymbol type, SyntaxNode? at)
    {
        if (!NamesTypeParameter(type, 0)) return Lower(type, at);
        Refuse(at, "a type parameter's constraint made of a type parameter (" + TypeRelations.DisplayName(type) + ")");
        return HType.Object;
    }

    /// <summary>Whether a type is a type parameter or an instance of a generic type made of one, itself or in a type it is nested in.</summary>
    static bool NamesTypeParameter(TypeSymbol type, int depth) =>
        depth < 16 && (type.TypeKind == TypeKind.TypeParameter || type.TypeArguments.Any(argument => NamesTypeParameter(argument, depth + 1))
            || type.Container is TypeSymbol outer && NamesTypeParameter(outer, depth + 1));

    /// <summary>
    /// For tests\PascalSemantics' checks: types as type arguments (TypeArgumentOf) and type parameters as HNIR's definitions of
    /// them (TypeParameterDefOf), by a lowering of the compilation whose module is not made, with its refusals.
    /// </summary>
    internal static (ImmutableArray<HType> Arguments, ImmutableArray<TypeParameterDef> Parameters, IReadOnlyList<FrontendDiagnostic> Refusals)
        TypeArgumentForms(PascalCompilation compilation, IReadOnlyList<TypeSymbol> arguments, IReadOnlyList<TypeSymbol> parameters)
    {
        var lowerer = new Lowerer(compilation);
        var lowered = ImmutableArray.CreateBuilder<HType>(arguments.Count);
        foreach (var argument in arguments) lowered.Add(lowerer.TypeArgumentOf(argument, argument.Declaration));
        var defined = ImmutableArray.CreateBuilder<TypeParameterDef>(parameters.Count);
        foreach (var parameter in parameters) defined.Add(lowerer.TypeParameterDefOf(parameter, parameter.Declaration));
        return (lowered.MoveToImmutable(), defined.MoveToImmutable(), lowerer.refusals);
    }

    /// <summary>
    /// For tests\PascalSemantics' and tests\FrontendContract's checks: generic types' and routines' instances' type arguments
    /// (TypeArgumentsOf), by a lowering of the compilation whose module is not made, with its refusals.
    /// </summary>
    internal static (ImmutableArray<ImmutableArray<HType>> Arguments, IReadOnlyList<FrontendDiagnostic> Refusals)
        InstanceArgumentForms(PascalCompilation compilation, IReadOnlyList<Symbol> instances)
    {
        var lowerer = new Lowerer(compilation);
        var lowered = ImmutableArray.CreateBuilder<ImmutableArray<HType>>(instances.Count);
        foreach (var instance in instances) lowered.Add(lowerer.TypeArgumentsOf(instance, instance.Declaration));
        return (lowered.MoveToImmutable(), lowerer.refusals);
    }
}
