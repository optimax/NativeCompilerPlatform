// The lowering's types (Lowering.cs): program and native types, runtime and class names, type arguments, slots and globals.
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
    /// <summary>An interface the program declares, or a .NET one the native core defines (NativeCore.Defines).</summary>
    static bool IsNativeInterfaceType(INamedTypeSymbol t) => t.Locations.Any(l => l.IsInSource) || NativeCore.Defines(t);

    /// <summary>A native class of the program, a record class among them (TO-DO "Self-Hosting: Record Classes"): not static, or from a referenced assembly.</summary>
    internal static bool IsProgramClass(ITypeSymbol? t) =>
        t is INamedTypeSymbol { TypeKind: TypeKind.Class, IsStatic: false } n && n.Locations.Any(l => l.IsInSource);

    /// <summary>A type nested in a generic type, which has its outer type's type parameters too.</summary>
    static bool InGenericType(INamedTypeSymbol n)
    {
        for (var outer = n.ContainingType; outer is not null; outer = outer.ContainingType) if (outer.IsGenericType) return true;
        return false;
    }

    /// <summary>T, for C#'s T? of a value type (Nullable&lt;T&gt;); null for any other type.</summary>
    static ITypeSymbol? NullableOf(ITypeSymbol? t) =>
        t is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var value] } ? value : null;

    /// <summary>
    /// A struct of the program, not a record; a ref struct is one too, inline natively like every struct, and so is a
    /// tuple type, whose definition is the core's ValueTuple (a tuple type has no locations of its own), and so is .NET's
    /// ValueTuple of two to seven elements in a .NET member's signature (Math.DivRem's, IBinaryInteger&lt;T&gt;.DivRem's; TO-DO
    /// "Native C#: DivRem in Generic Math"), which is the core's of its name natively, and so is .NET's Guid, which the core's
    /// converts to and from (SortVersion's SortId and constructor; TO-DO "Native C#: CompareInfo's Searches and Sort Keys").
    /// </summary>
    internal static bool IsProgramStruct(ITypeSymbol? t) =>
        t is INamedTypeSymbol { TypeKind: TypeKind.Struct, SpecialType: SpecialType.None } n
        && (n.OriginalDefinition.Locations.Any(l => l.IsInSource)
            || n.OriginalDefinition is { Name: "ValueTuple", Arity: >= 2 and <= 7, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } }
            || n.OriginalDefinition is { Name: "Guid", Arity: 0, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } }
            || IsSpan(n));

    /// <summary>
    /// A span, the core's or .NET's: .NET's, in the core's members that implement .NET's interfaces (`dotnet::System.ReadOnlySpan&lt;char&gt;`;
    /// TO-DO "Native C#: BigInteger's INumber&lt;T&gt; and .NET's Spans"), is the core's of its name natively, as in .NET's signatures.
    /// </summary>
    static bool IsSpan(INamedTypeSymbol n) =>
        n.OriginalDefinition is { Name: "Span" or "ReadOnlySpan", Arity: 1, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

    /// <summary>A struct the program declares, or one the native core defines (KeyValuePair), whose definition the module then gets.</summary>
    bool IsNativeStruct(ITypeSymbol? t)
    {
        // A .NET struct the core stands in for is the core's struct (NativeCore.StandInStructName).
        if (IsProgramStruct(t) || NativeCore.StandInStructName(t) is not null) return true;
        if (!NativeCore.DefinesStruct(t)) return false;
        core.Add(ClassName(t!));
        return true;
    }

    /// <summary>A type whose instance methods the program declares: one of its classes or structs.</summary>
    static bool IsProgramType(ITypeSymbol? t) => IsProgramClass(t) || IsProgramStruct(t);

    /// <summary>
    /// The name a type's definition reports at run time, as .NET's Type.ToString() writes it: Namespace.Outer+Inner, each
    /// generic one with its arity (Box`1; TO-DO "M6: Binder: Type Reflection"); the specialization pass adds an instantiation's
    /// arguments. A core type that stands in for a .NET type reports the .NET type's (NativeCore.StandInRuntimeName). A type of a
    /// C# library the build names the module of reports the name its library's code gives it (CSharpFrontend.LibraryName).
    /// </summary>
    internal static string RuntimeName(INamedTypeSymbol t) =>
        // A type of a view generated from a library's declarations is named by its declaration's HNIR name, as its code names it, so
        // that a view's enumeration or distinct type in an array, a type argument, a box and a type test is the very EnumType of its
        // unit's code (`Shapes.TKind[]`; the across draft's section 6.14), as ClassName names a view's class.
        CSharpFrontend.t_declaredNames is { } declared && declared.TryGetValue(t.OriginalDefinition, out var given) ? given
            : CSharpFrontend.LibraryName(t.OriginalDefinition, MadeRuntimeName(t));

    /// <summary>RuntimeName's name of a type as C# declares it, its root namespace included where it is a named library's.</summary>
    internal static string MadeRuntimeName(INamedTypeSymbol t)
    {
        t = t.OriginalDefinition;
        if (NativeCore.StandInRuntimeName(t.ToDisplayString()) is { } standIn) return standIn;
        var name = t.MetadataName;
        for (var outer = t.ContainingType; outer is not null; outer = outer.ContainingType) name = outer.MetadataName + "+" + name;
        return t.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() + "." + name : name;
    }

    /// <summary>A class's HNIR name, without nullable annotations; for a .NET class the core stands in for (CultureInfo), the stand-in's.</summary>
    internal static string ClassName(ITypeSymbol t)
    {
        // A type of a view generated from a library's declarations keeps the HNIR name they give it (DeclaredViews).
        if (t is INamedTypeSymbol { OriginalDefinition: var declared } && CSharpFrontend.t_declaredNames is { } given && given.TryGetValue(declared, out var givenName))
            return givenName;
        // A named type's name is its definition's, kept while a build lowers its program (CSharpFrontend.t_names).
        if (t is not INamedTypeSymbol { OriginalDefinition: var definition } || CSharpFrontend.t_names is not { } names) return NamedClass(t);
        if (!names.TryGetValue(definition, out var name)) names[definition] = name = NamedClass(definition);
        return name;
    }

    /// <summary>ClassName's name of a type, made afresh; a named C# library's type's as its library's code names it (CSharpFrontend.LibraryName).</summary>
    static string NamedClass(ITypeSymbol t) =>
        NativeCore.StandInName(t) ?? NativeCore.StandInStructName(t) ?? CSharpFrontend.LibraryName(t.OriginalDefinition, t.OriginalDefinition.ToDisplayString(CSharpFrontend.Names));

    /// <summary>
    /// Whether a class or struct implements a native interface natively: none of its implementations of the interface's
    /// methods is extern, as the core's are where it declares .NET's interfaces only for programs to bind against, and
    /// it implements the interface's native bases natively.
    /// </summary>
    bool ImplementsNatively(INamedTypeSymbol type, INamedTypeSymbol i) =>
        !InterfaceMethods(i).Any(m => type.FindImplementationForInterfaceMember(m) is IMethodSymbol { IsExtern: true }) && IsNativeInterface(i)
        // A .NET base that the core stands in for implements its interfaces in .NET only (EventSource's IDisposable).
        && !InterfaceMethods(i).Any(m => type.FindImplementationForInterfaceMember(m) is { ContainingType: var owner } && NativeCore.StandInName(owner) is not null)
        && i.Interfaces.Where(IsNativeInterfaceType).All(b => ImplementsNatively(type, b));

    /// <summary>
    /// The methods of a native interface as its table has them: its own instance methods, and for IEnumerator&lt;T&gt; the
    /// members of its bases that foreach calls, MoveNext and Dispose, flattened into it (enumerables draft, section 1).
    /// </summary>
    IEnumerable<IMethodSymbol> InterfaceMethods(INamedTypeSymbol i)
    {
        var own = i.GetMembers().OfType<IMethodSymbol>().Where(m => !m.IsStatic && NativeCore.HasSlot(m));
        if (i.OriginalDefinition.SpecialType != SpecialType.System_Collections_Generic_IEnumerator_T) return own;
        return [.. own, BaseMember(SpecialType.System_Collections_IEnumerator, "MoveNext"), BaseMember(SpecialType.System_IDisposable, "Dispose")];
    }

    /// <summary>
    /// The generic methods of an interface of the program (TO-DO "Native C#: Generic Methods Through Interfaces", the user's
    /// answer (b)): abstract virtual functions outside its table's methods, each instantiation of which the specialization
    /// pass makes a method of the table, filled by each implementing class's and struct's implementation at the same type
    /// arguments. One with a default body (TO-DO "Native C#: Default Bodies of Generic Interface Methods") is among them.
    /// </summary>
    IEnumerable<IMethodSymbol> GenericMethods(INamedTypeSymbol i) =>
        i.GetMembers().OfType<IMethodSymbol>().Where(m => m is { IsStatic: false, IsGenericMethod: true } && (m.IsAbstract || m.IsVirtual) && InProgram(m));

    /// <summary>
    /// The implementations of an interface's generic methods (GenericMethods) by a class or struct: each its own generic
    /// method, or a base's, or for a class the interface's default body through a generic adapter of the class's own
    /// (GenericDefaultAdapter), which the specialization pass instantiates at each call's type arguments as it does a
    /// method of the class.
    /// </summary>
    bool GenericImplementations(INamedTypeSymbol symbol, INamedTypeSymbol i, ImmutableArray<Implementation>.Builder implementations, SyntaxNode at)
    {
        foreach (var method in GenericMethods(i))
        {
            if (symbol.FindImplementationForInterfaceMember(method) is not IMethodSymbol implementation || !InProgram(implementation))
                return Fail(at, $"an implementation of '{method.ToDisplayString()}' outside the program", false);
            string function;
            if (implementation.ContainingType.TypeKind != TypeKind.Interface) function = CSharpFrontend.NameOf(implementation);
            // A default member works on a box of the struct, which C# makes for the call, as the non-generic ones (Struct).
            else if (symbol.TypeKind == TypeKind.Struct)
                return Fail(at, $"a struct without its own implementation of the default member '{method.ToDisplayString()}'", false);
            else function = GenericDefaultAdapter(symbol, i, method, implementation, at);
            if (function.Length == 0) return false;
            implementations.Add(new Implementation(CSharpFrontend.NameOf(method), function) { InterfaceTypeArguments = TypeArgumentsOf(i, at) });
        }
        return true;
    }

    IMethodSymbol BaseMember(SpecialType type, string name) => model.Compilation.GetSpecialType(type).GetMembers(name).OfType<IMethodSymbol>().Single();

    /// <summary>A native interface's method's HNIR name: its own, or for a base's member flattened into the interface, under the interface's name.</summary>
    static string SlotName(INamedTypeSymbol i, IMethodSymbol method) =>
        SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, i.OriginalDefinition) ? CSharpFrontend.NameOf(method)
            : $"{CSharpFrontend.LibraryName(i.OriginalDefinition, i.OriginalDefinition.ToDisplayString(CSharpFrontend.Names))}.{method.Name}()";

    /// <summary>A call of a native interface's method on a reference to it, through its table; the interface's type arguments name it.</summary>
    Expr SlotCall(INamedTypeSymbol i, IMethodSymbol method, Expr receiver, SyntaxNode at) =>
        new VirtualCall(SlotName(i, method), [receiver]) { Span = At(at), TypeArguments = TypeArgumentsOf(i, at) };

    /// <summary>
    /// A native class: the program's, one the native core defines (whose definition the module then gets), or a .NET
    /// class the core's source stands in for (NativeCore.StandInName).
    /// </summary>
    bool IsNativeClass(ITypeSymbol? t)
    {
        if (IsProgramClass(t) || NativeCore.StandInName(t) is not null) return true;
        // A .NET class the core's source declares under its own name, where a .NET member's signature names it (Array.AsReadOnly's
        // ReadOnlyCollection<T>): natively the core's of its name, as .NET's spans and tuples are (CoreCounterpart; TO-DO "Native C#:
        // .NET's Classes in .NET's Signatures"). Where a program names the class, C# binds the core's.
        if (t is { TypeKind: TypeKind.Class } && !NativeCore.Defines(t) && CoreCounterpart(t) is { TypeKind: TypeKind.Class }) return true;
        if (t is not { TypeKind: TypeKind.Class } || !NativeCore.Defines(t)) return false;
        core.Add(ClassName(t));
        return true;
    }

    /// <summary>A native interface: the program's, generic ones included, or one the native core defines (IDisposable).</summary>
    bool IsNativeInterface(ITypeSymbol? t)
    {
        if (t is not INamedTypeSymbol { TypeKind: TypeKind.Interface } n) return false;
        if (n.Locations.Any(l => l.IsInSource)) return true;
        if (!NativeCore.Defines(n)) return false;
        core.Add(ClassName(n));
        return true;
    }

    HType Type(ITypeSymbol? t, SyntaxNode at) => t switch
    {
        { SpecialType: SpecialType.System_Int32 } => HType.I32,
        { SpecialType: SpecialType.System_Int64 } => HType.I64,
        { SpecialType: SpecialType.System_Boolean } => HType.Bool,
        { SpecialType: SpecialType.System_Char } => HType.Char,
        { SpecialType: SpecialType.System_String } => HType.String,
        IArrayTypeSymbol { Rank: 1 } array => new ArrayType(TypeArgument(array.ElementType, at)),
        // A rectangular array of rank 2 is the core's Array2D (TO-DO "M6: Multidimensional Arrays"); one of rank 3 or more, its
        // ArrayND (TO-DO "Native C#: Arrays of Rank 3 and More").
        IArrayTypeSymbol { Rank: > 1 } rectangular => Type(RectangularOf(rectangular), at),
        { SpecialType: SpecialType.System_Double } => HType.F64,
        { SpecialType: SpecialType.System_Single } => HType.F32,
        { SpecialType: SpecialType.System_SByte } => HType.I8,
        { SpecialType: SpecialType.System_Byte } => HType.U8,
        { SpecialType: SpecialType.System_Int16 } => HType.I16,
        { SpecialType: SpecialType.System_UInt16 } => HType.U16,
        { SpecialType: SpecialType.System_UInt32 } => HType.U32,
        { SpecialType: SpecialType.System_UInt64 } => HType.U64,
        { SpecialType: SpecialType.System_Void } => HType.Void,
        { SpecialType: SpecialType.System_Decimal } => DecimalType,
        { SpecialType: SpecialType.System_IntPtr } => new PrimitiveType(PrimitiveKind.NInt),
        { SpecialType: SpecialType.System_UIntPtr } => new PrimitiveType(PrimitiveKind.NUInt),
        INamedTypeSymbol { IsGenericType: true, TypeArguments: [var lane] } vector when IsVectorClass(vector) => new VectorType(Type(lane, at), VectorBits(vector)),
        IPointerTypeSymbol pointer => new PointerType(pointer.PointedAtType.SpecialType == SpecialType.System_Void ? HType.Void : Type(pointer.PointedAtType, at)),
        // A function pointer (delegate* unmanaged) is a void*: an address the system calls, which the program does not (TO-DO "Async and Await").
        IFunctionPointerTypeSymbol => new PointerType(HType.Void),
        // A struct with string or array fields too: its nullable's lifetime is its value's (TO-DO "M6: Binder: ImmutableArray").
        _ when NullableOf(t) is { } value => new NullableType(Type(value, at)),
        INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlying } => Type(underlying, at),
        // A view's distinct type is its integer where it is a value, as an enum is (the across draft's section 6.14).
        _ when Distinct(t) is { } distinct => distinct,
        { SpecialType: SpecialType.System_Object } => HType.Object,
        // System.Array: an object that is an array, of any element type (TO-DO "M3: Array Covariance and System.Array").
        { SpecialType: SpecialType.System_Array } => HType.Object,
        // System.Enum: an object that is an enum's box (TO-DO "Native C#: The Enum Constraint").
        { SpecialType: SpecialType.System_Enum } => HType.Object,
        // System.Delegate and System.MulticastDelegate: an object that is a delegate, of any type, as a delegate is in an object
        // slot (TO-DO "Native C#: FileSystemWatcher's Site and SynchronizingObject": ISynchronizeInvoke.BeginInvoke's method).
        { SpecialType: SpecialType.System_Delegate or SpecialType.System_MulticastDelegate } => HType.Object,
        ITypeParameterSymbol parameter => new TypeParameterType(parameter.Name),
        INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { } invoke } =>
            new DelegateType([.. invoke.Parameters.Select(p => Type(p.Type, at))], Type(invoke.ReturnType, at))
            { ByRef = invoke.Parameters.Any(p => p.RefKind != RefKind.None) ? [.. invoke.Parameters.Select(p => p.RefKind != RefKind.None)] : [] },
        // An anonymous type is a struct of its property names, generic in their types (TO-DO "M6: Binder: Query Expressions").
        INamedTypeSymbol { IsAnonymousType: true } anonymous => AnonymousType(anonymous, at),
        // ClassRef<T>: the class handle class(T) (the object model's part 4; Documents/csharp-virtual-constructors.md, section 5).
        INamedTypeSymbol { Arity: 1 } classRef when IsClassRef(classRef) => ClassRefType(classRef, at),
        _ when IsNativeStruct(t) => new StructType(ClassName(t!)) { TypeArguments = TypeArgumentsOf(t!, at) },
        _ when IsNativeClass(t) => new ClassType(ClassName(t!)) { TypeArguments = TypeArgumentsOf(t!, at) },
        _ when IsNativeInterface(t) => new InterfaceType(ClassName(t!)) { TypeArguments = TypeArgumentsOf(t!, at) },
        _ => Fail(at, $"the type '{t?.ToDisplayString()}'", HType.Void),
    };

    bool InProgram(ISymbol m) => m.ContainingAssembly.Equals(model.Compilation.Assembly, SymbolEqualityComparer.Default);

    /// <summary>
    /// The core's method for an instance method of .NET's ValueTuple or span, which is the core's natively (IsProgramStruct; Math.DivRem's
    /// result, TO-DO "Native C#: DivRem in Generic Math"; a span of .NET's in the core's source, TO-DO "Native C#: BigInteger's
    /// INumber&lt;T&gt; and .NET's Spans"): of its name, its parameters the same, the core's tuple or span where .NET's takes its own.
    /// Null for another method, or one the core's has not.
    /// </summary>
    IMethodSymbol? CoreTwinMethod(IMethodSymbol target)
    {
        // A .NET class the core declares under its name (CoreCounterpart) is the core's too (TO-DO "Native C#: .NET's Classes in .NET's Signatures").
        if (target is { IsStatic: true } || target.ContainingType is not { } tuple
            || !((tuple.IsTupleType || IsSpan(tuple)) && IsProgramStruct(tuple) || tuple.TypeKind == TypeKind.Class && !NativeCore.Defines(tuple) && CoreCounterpart(tuple) is not null)
            || InProgram(tuple.OriginalDefinition)) return null;
        var definition = tuple.OriginalDefinition;
        if (model.Compilation.GetTypeByMetadataName(definition.ContainingNamespace.ToDisplayString() + "." + definition.MetadataName) is not { } core || !InProgram(core)) return null;
        // A class that is not generic is the core's as it is (StringComparer, which CompareInfo.GetStringComparer returns; TO-DO "Native C#: Cultures").
        var twin = tuple.IsGenericType ? core.Construct([.. tuple.TypeArguments]) : core;
        return twin.GetMembers(target.Name).OfType<IMethodSymbol>().FirstOrDefault(m => !m.IsStatic && m.Arity == target.Arity
            && m.Parameters.Length == target.Parameters.Length && m.Parameters.Zip(target.Parameters).All(p => p.First.RefKind == p.Second.RefKind
                && p.First.Type.SpecialType == p.Second.Type.SpecialType && (p.First.Type is INamedTypeSymbol { IsTupleType: true }) == (p.Second.Type is INamedTypeSymbol { IsTupleType: true })));
    }

    /// <summary>
    /// A constructed generic type's type arguments as HNIR types (a generic definition's are its own type parameters);
    /// none for a type that is not generic. A template names its constructed types with them.
    /// </summary>
    ImmutableArray<HType> TypeArgumentsOf(ITypeSymbol t, SyntaxNode at) =>
        t is INamedTypeSymbol n ? [.. Chain(n).SelectMany(c => c.TypeArguments).Select(a => TypeArgument(a, at))] : [];

    /// <summary>
    /// A type argument as HNIR's: an enum keeps its identity (EnumType), which boxes and type tests of T need, named by
    /// its runtime name (TO-DO "M6: Binder: Type Reflection").
    /// </summary>
    HType TypeArgument(ITypeSymbol a, SyntaxNode at)
    {
        // A view's distinct type keeps its identity as an enum does, the EnumType of its HNIR name, its box's text made of its
        // conversion (DistinctText; the across draft's section 6.14).
        if (Distinct(a) is { } distinct)
        {
            DistinctText(a);
            return new EnumType(RuntimeName((INamedTypeSymbol)a), distinct);
        }
        if (a.TypeKind != TypeKind.Enum || Type(a, at) is not PrimitiveType underlying) return Type(a, at);
        // A .NET enum's names, for a generic type's ToString of its values (a tuple's; TO-DO "M6: Binder: Regular Expressions"), as a
        // written one's; and a view's enum's ("Across" slice 4), whose module is of another language (EnumToString keeps those only).
        EnumToString(a);
        return new EnumType(RuntimeName((INamedTypeSymbol)a), underlying);
    }

    /// <summary>
    /// The integer of a view's distinct type (CSharpFrontend.t_declaredDistinct; the across draft's section 6.14), a struct in C#
    /// whose values are that integer in the code: Pascal's ByteBool is sbyte; null for any other type.
    /// </summary>
    internal static PrimitiveType? Distinct(ITypeSymbol? t) =>
        t is INamedTypeSymbol { TypeKind: TypeKind.Struct } n && CSharpFrontend.t_declaredDistinct is { } distinct && distinct.TryGetValue(n.OriginalDefinition, out var underlying)
            ? underlying : null;

    /// <summary>A distinct type's implicit conversion to a primitive, whose text its values write (Pascal's ByteBool's to bool); null for none.</summary>
    internal static IMethodSymbol? DistinctTruth(ITypeSymbol type) =>
        type.GetMembers("op_Implicit").OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.Length == 1
            && SymbolEqualityComparer.Default.Equals(m.Parameters[0].Type.OriginalDefinition, type.OriginalDefinition) && NativeCore.ValueTypeOf(m.ReturnType) is PrimitiveType);

    /// <summary>
    /// The text of a distinct type's box, its ToString value method, noted for the module's code to make (NativeCore.For) of its
    /// conversion to a primitive and that primitive's text, as a view's enumeration's names are (EnumToString).
    /// </summary>
    void DistinctText(ITypeSymbol type)
    {
        var objectToString = model.Compilation.GetSpecialType(SpecialType.System_Object).GetMembers("ToString").OfType<IMethodSymbol>().First(NativeCore.IsObjectMethod);
        if (DistinctTruth(type) is not { } truth || NativeCore.ValueTypeOf(truth.ReturnType) is not { } truthType || NativeCore.ValueMethodName(truthType, objectToString) is not { } truthText)
            return;
        core.Add(NativeCore.EnumToStringName(type));
        core.Add(truthText);
    }

    /// <summary>A type and the types it is nested in, outermost first: a nested type has its outer types' type parameters before its own.</summary>
    static List<INamedTypeSymbol> Chain(INamedTypeSymbol t)
    {
        var chain = new List<INamedTypeSymbol>();
        for (var c = t; c is not null; c = c.ContainingType) chain.Insert(0, c);
        return chain;
    }

    /// <summary>A type definition's type parameters with its outer types', outermost first.</summary>
    internal static ImmutableArray<ITypeParameterSymbol> AllTypeParameters(INamedTypeSymbol t) => [.. Chain(t).SelectMany(c => c.TypeParameters)];

    /// <summary>
    /// The HNIR global of a static field (an auto-property's backing field included): its type and name. A static field
    /// of a generic type is one global per specialization, named by its definition; one of a C# library the build names the module
    /// of as its library's code names it (CSharpFrontend.LibraryName).
    /// </summary>
    static string GlobalName(IFieldSymbol f) =>
        // A static field of a view generated from a library's declarations is the global they name (DeclaredViews).
        CSharpFrontend.t_declaredNames is { } declared && declared.TryGetValue(f.OriginalDefinition, out var given) ? given
            : CSharpFrontend.LibraryName(f.OriginalDefinition, $"{f.OriginalDefinition.ContainingType.ToDisplayString(CSharpFrontend.Names)}.{f.Name}");

    /// <summary>The HNIR global of a static field-like event's delegate, named as a static field's.</summary>
    static string GlobalName(IEventSymbol ev) => CSharpFrontend.LibraryName(ev.OriginalDefinition, $"{ev.OriginalDefinition.ContainingType.ToDisplayString(CSharpFrontend.Names)}.{ev.Name}");

    /// <summary>The field the compiler declares for an auto-property, or for a property whose accessors use `field`.</summary>
    static IFieldSymbol? Backing(IPropertySymbol p) =>
        p.ContainingType.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, p));

    /// <summary>A property's get accessor, its own or the one it overrides (an override may declare only set).</summary>
    static IMethodSymbol? Getter(IPropertySymbol? p)
    {
        for (; p is not null; p = p.OverriddenProperty) if (p.GetMethod is { } get) return get;
        return null;
    }

    static IMethodSymbol? Setter(IPropertySymbol? p)
    {
        for (; p is not null; p = p.OverriddenProperty) if (p.SetMethod is { } set) return set;
        return null;
    }

    static bool IsHelper(IMethodSymbol m) =>
        m.ContainingAssembly?.Name == "NativeCSharp.Helpers" && m.Name is "Free" or "FreeAndNil";

    /// <summary>NativeRegions' methods from the platform's helper library: HNIR RegionCall (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)").</summary>
    static RegionOp? RegionOperation(IMethodSymbol m) =>
        m.ContainingAssembly?.Name != CSharpFrontend.PlatformHelpers || m.ContainingType.Name != "NativeRegions" ? null
            : m.Name switch { "New" => RegionOp.New, "Current" => RegionOp.Current, "Use" => RegionOp.Use, "Free" => RegionOp.Free, "Hold" => RegionOp.Hold, "Release" => RegionOp.Release, _ => null };

    /// <summary>NativeDiagnostics.LiveObjects() from the platform's helper library: HNIR LiveObjects, the count leak checks read.</summary>
    static bool IsLiveObjects(IMethodSymbol m) =>
        m.ContainingAssembly?.Name == CSharpFrontend.PlatformHelpers && m is { Name: "LiveObjects", ContainingType.Name: "NativeDiagnostics" };

    static bool IsString(ITypeSymbol? t) => t?.SpecialType == SpecialType.System_String;

    /// <summary>a[i] on a one-dimensional array, with one positional index.</summary>
    bool IsArrayElement(ExpressionSyntax e, out ElementAccessExpressionSyntax element, out ExpressionSyntax index)
    {
        element = (e as ElementAccessExpressionSyntax)!;
        index = null!;
        if (element is null || model.GetTypeInfo(element.Expression).Type is not IArrayTypeSymbol { Rank: 1 }
            || element.ArgumentList.Arguments is not [{ NameColon: null, RefKindKeyword.RawKind: 0 } argument]) return false;
        index = argument.Expression;
        return true;
    }

    /// <summary>Whether a type mentions a type parameter.</summary>
    static bool Open(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol array => Open(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(Open) || named.ContainingType is { } outer && Open(outer),
        _ => false,
    };
}
