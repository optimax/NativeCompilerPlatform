// Generic types' and routines' instances (TO-DO-PAS "Native Pascal: Generics"). A generic type named with type arguments
// (TList<Integer>) is a type of its own, made once for each definition and list of arguments in a compilation
// (PascalCompilation.Instances), an anonymous dynamic array or another generic type's making the instance made first of
// one dcc64 takes as it (TBox<array of Integer> is TBox<TArray<Integer>>; SharedInstance): its definition's members with
// the arguments in place of the parameters (fields, methods, properties, their types; the ancestor, the interfaces, an
// array's element, a procedural type's signature), each knowing the definition's member it stands for (Symbol.Original),
// laid out as any type is. Inside its definition,
// a type named with its own parameters is the definition itself. A generic routine named with type arguments
// (Max<Integer>), or whose call's arguments give them, is a routine of its own likewise, its Original the generic one; an
// anonymous pointer type an argument gives makes a pointer type of its own, as dcc64's (InferredPointer), and so does an
// anonymous static array of no managed elements (InferredArray).
// Each argument must satisfy its parameter's constraints, which the parameter keeps (TypeSymbol.Constraints, its class
// as BaseType, its interfaces), as DCC checks them (E2511 to E2515); type arguments a call's arguments give that do not
// satisfy them make no instance, and the routine is not among the call's overloads (Binder.Calls.cs, ResolveCall), as
// DCC's TInterlocked.CompareExchange(I, 7, 5) of an Integer is its Integer overload's call, not one of its generic
// overload <T: class>'s. A type nested in a generic type (TList<T>.TEnumerator,
// a class, record, interface, array, pointer or procedural type) is generic in its outer type's parameters: each instance
// of the outer type has its own (TList<Integer>.TEnumerator), made with the outer one's arguments (TO-DO-PAS "Native
// Pascal: Generic Types Declared Forward and Nested Types"). An instance of a generic type declared forward and not yet
// completed is made without its members, which it takes when the declaration that completes it is bound.
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>A generic definition and its type arguments, compared by the arguments' identity: one instance for each.</summary>
internal sealed record GenericKey(Symbol Definition, TypeSymbol[] Arguments)
{
    public bool Equals(GenericKey? other) =>
        other is not null && ReferenceEquals(Definition, other.Definition) && Arguments.Length == other.Arguments.Length
        && Arguments.Zip(other.Arguments).All(pair => ReferenceEquals(pair.First, pair.Second));

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Definition));
        foreach (var argument in Arguments) hash.Add(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(argument));
        return hash.ToHashCode();
    }
}

sealed partial class Binder
{
    /// <summary>
    /// A generic type with type arguments: the definition itself where they are its own parameters, else its instance for
    /// them, made the first time (its arguments checked against its parameters' constraints, at their syntax where given).
    /// </summary>
    TypeSymbol Construct(TypeSymbol definition, IReadOnlyList<TypeSymbol> arguments, IReadOnlyList<SyntaxNode>? at)
    {
        // An instance for each distinct type argument, as Delphi's: TBox<TCount> (TCount = type Integer) and TBox<TShade>
        // (a subrange) are not TBox<Integer> and TBox<TColor>; an alias is its type. The constraints are their roots'. An
        // anonymous dynamic array or a generic type's makes the first instance made of one dcc64 takes as one (SharedInstance).
        var given = arguments.ToArray();
        var parameters = ParametersOf(definition);
        if (given.Length != parameters.Count || given.Length == 0 || given.Any(argument => argument.TypeKind == TypeKind.Error)) return definition;
        if (given.Zip(parameters).All(pair => ReferenceEquals(pair.First, pair.Second))) return definition;
        bool nested = definition.Arity == 0;
        if (!nested)
        {
            CheckConstraints(definition.TypeParameters, RootsOf(given), at);
            CheckViewConstraints(definition, given, at);
        }
        var key = new GenericKey(definition, given);
        if (KnownInstance(key) is { } known) return (TypeSymbol)known;
        // A nested type's instance is its outer type's instance's member, which that instance may have made just now.
        TypeSymbol? outer = null;
        if (nested)
        {
            outer = Construct((TypeSymbol)definition.Container!, given, at);
            if (KnownInstance(key) is { } member) return (TypeSymbol)member;
        }
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < given.Length; i++) map[parameters[i]] = given[i];
        var name = outer is not null ? outer.Name + "." + definition.Name : definition.Name + "<" + string.Join(",", given.Select(TypeRelations.DisplayName)) + ">";
        var instance = new TypeSymbol(name, definition.TypeKind, definition.Declaration)
        {
            Container = outer ?? definition.Container,
            Visibility = definition.Visibility,
            GenericDefinition = definition,
        };
        instance.TypeArguments.AddRange(given);
        // Known before its members are made: a member's type may name the instance itself.
        Made(key, instance);
        madeMeanwhile?.Add(instance);
        if (definition.IsForward)
        {
            if (!pendingInstances.TryGetValue(definition, out var pending)) pendingInstances[definition] = pending = [];
            pending.Add((instance, map));
            return instance;
        }
        PopulateMaking(instance, definition, map);
        return instance;
    }

    /// <summary>The instances of generic types declared forward, made before the declarations that complete them.</summary>
    readonly Dictionary<TypeSymbol, List<(TypeSymbol Instance, Dictionary<TypeSymbol, TypeSymbol> Map)>> pendingInstances = new(ReferenceEqualityComparer.Instance);

    /// <summary>A generic type declared forward, now completed: the instances made of it meanwhile take its members.</summary>
    void CompletePendingInstances(TypeSymbol definition)
    {
        if (!pendingInstances.Remove(definition, out var pending)) return;
        foreach (var (instance, map) in pending) PopulateMaking(instance, definition, map);
    }

    /// <summary>The instances made while an instance's parts are made (PopulateMaking, Instantiate), which are made with it.</summary>
    List<Symbol>? madeMeanwhile;

    /// <summary>
    /// An instance's parts made (Populate), the instances made meanwhile made with it (MadeWith), as dcc64 37.0 makes a field's,
    /// an ancestor's and a nested type's instance with the type's (TO-DO-PAS "Native Pascal: Generic Types' Instances Started in
    /// dcc64's Order").
    /// </summary>
    void PopulateMaking(TypeSymbol instance, TypeSymbol definition, Dictionary<TypeSymbol, TypeSymbol> map)
    {
        var made = new List<Symbol>();
        var outer = madeMeanwhile;
        madeMeanwhile = made;
        try
        {
            Populate(instance, definition, map);
        }
        finally
        {
            madeMeanwhile = outer;
        }
        MadeWith(instance, made);
    }

    /// <summary>The instances made with another, in the order made (PascalCompilation.InstancesMadeWith); nothing where there are none.</summary>
    void MadeWith(Symbol maker, List<Symbol> made)
    {
        if (made.Count > 0) compilation.InstancesMadeWith[maker] = made;
    }

    /// <summary>
    /// The parameters an instance's arguments replace: a generic type's own; for a type nested in a generic type (a class,
    /// record, interface, array, pointer or procedural type declared in it, and an enumeration, a subrange or a set, each
    /// instance's its own type, as dcc64 37.0 takes TDuo&lt;Integer&gt;.TKind and TDuo&lt;Byte&gt;.TKind apart, E2010 between
    /// them, with information of their own: TO-DO-PAS "Native Pascal: TypeInfo of a Generic Record's Own Enumeration, and Its
    /// Instances' Nested Types Told Apart, as dcc64"), its outer type's; none for another type.
    /// </summary>
    internal static IReadOnlyList<TypeSymbol> ParametersOf(TypeSymbol type)
    {
        if (type.Arity > 0) return type.TypeParameters;
        if (type.GenericDefinition is null && type.Container is TypeSymbol { GenericDefinition: null } outer && type.Name.Length > 0
            && type.TypeKind is TypeKind.Class or TypeKind.Record or TypeKind.Interface or TypeKind.Array or TypeKind.DynamicArray
                or TypeKind.Pointer or TypeKind.Procedural or TypeKind.ClassReference or TypeKind.Enumeration or TypeKind.Subrange or TypeKind.Set)
            return ParametersOf(outer);
        return [];
    }

    /// <summary>The generic types nested in generic types, made for the outer types' instances: by the instance and the nested definition.</summary>
    readonly Dictionary<(TypeSymbol Outer, TypeSymbol Nested), TypeSymbol> nestedGenerics = [];

    /// <summary>
    /// A generic type nested in a generic type, for an instance of the outer type (TO-DO-PAS "Native Pascal: Generic Types
    /// Nested in Generic Types"): a generic type of the nested one's own parameters, a member of the instance, its parts the
    /// nested one's with the instance's arguments in place of the outer type's parameters. Its instances are Construct's of
    /// it (TOuter&lt;string&gt;.TBox&lt;Byte&gt;, in the outer instance, so that each instance of the outer type has its own),
    /// their methods the nested definition's, specialized by the outer instance's arguments and their own.
    /// </summary>
    TypeSymbol NestedGenericOf(TypeSymbol outer, TypeSymbol nested, Dictionary<TypeSymbol, TypeSymbol> map)
    {
        if (nestedGenerics.TryGetValue((outer, nested), out var known)) return known;
        var open = new TypeSymbol(nested.Name, nested.TypeKind, nested.Declaration) { Container = outer, Visibility = nested.Visibility, Original = nested.Original ?? nested };
        open.TypeParameters.AddRange(nested.TypeParameters);
        // Known before its parts are made: they may name it, and its instances they name (TBox<string> in TBox<U>'s methods)
        // take its parts once it has them, as a forward generic type's instances do.
        nestedGenerics[(outer, nested)] = open;
        open.IsForward = true;
        Populate(open, nested, map);
        open.IsForward = false;
        CompletePendingInstances(open);
        return open;
    }

    /// <summary>
    /// A generic type nested in a generic type, named inside the outer type (TBox&lt;U&gt; or TBox&lt;Integer&gt; in
    /// TOuter&lt;T&gt;), where map gives the outer type's parameters arguments: the nested type made for the outer type's
    /// instance of them (NestedGenericOf); null for another type, or where the outer instance is not complete yet.
    /// </summary>
    TypeSymbol? NestedGenericIn(TypeSymbol definition, Dictionary<TypeSymbol, TypeSymbol> map)
    {
        if (definition.Arity == 0 || definition.GenericDefinition is not null || definition.Container is not TypeSymbol { GenericDefinition: null } outer) return null;
        var parameters = ParametersOf(outer);
        if (parameters.Count == 0 || !parameters.Any(map.ContainsKey)) return null;
        var instance = Construct(outer, parameters.Select(parameter => Substitute(parameter, map)!).ToList(), null);
        return nestedGenerics.TryGetValue((instance, definition), out var open) ? open : null;
    }

    /// <summary>An instance's parts, its definition's with the arguments in place of the parameters.</summary>
    void Populate(TypeSymbol instance, TypeSymbol definition, Dictionary<TypeSymbol, TypeSymbol> map)
    {
        instance.Definition = definition.Definition;
        instance.Settings = definition.Settings;
        if (definition.Unit?.View is not null && instance.TypeKind == TypeKind.Record) instance.Layout = (null, 8);
        instance.IsPacked = definition.IsPacked;
        instance.DeclaredAlignment = definition.DeclaredAlignment;
        instance.IsMethodPointer = definition.IsMethodPointer;
        instance.IsReference = definition.IsReference;
        // An enumeration's or a subrange's bounds, nested in a generic type (ParametersOf).
        instance.Low = definition.Low;
        instance.High = definition.High;
        var given = instance.TypeArguments.ToArray();
        instance.BaseType = Substitute(definition.BaseType, map);
        foreach (var listed in definition.Interfaces) instance.Interfaces.Add(Substitute(listed, map)!);
        instance.ElementType = Substitute(definition.ElementType, map);
        foreach (var index in definition.IndexTypes) instance.IndexTypes.Add(Substitute(index, map)!);
        if (definition.Signature is { } signature) instance.Signature = CloneRoutine(signature, instance, map);
        if (definition.Members is { } members)
        {
            var table = new SymbolTable();
            instance.Members = table;
            var clones = new Dictionary<Symbol, Symbol>(ReferenceEqualityComparer.Instance);
            // A generic type nested in the definition, the instance's own (NestedGenericOf), first: the other members' types
            // may name it.
            foreach (var member in members.Symbols)
                if (member is TypeSymbol nestedGeneric && nestedGeneric.Container == definition && nestedGeneric.Arity > 0 && given.Length > 0)
                    clones[member] = NestedGenericOf(instance, nestedGeneric, map);
            // Each member knows the definition's it stands for, through a nested generic type's for its instances' (NestedGenericOf).
            // A class variable another instance shares is that one's (ClassVariablesInstance).
            var shared = ClassVariablesInstance(instance, definition);
            foreach (var member in members.Symbols)
                if (member is FieldSymbol field)
                    clones[member] = SharedClassVariable(shared, field, map) ?? new FieldSymbol(field.Name, field.Declaration)
                    {
                        Type = Substitute(field.Type, map), IsClassVar = field.IsClassVar, Container = instance, Visibility = field.Visibility, Original = field.Original ?? field,
                    };
                else if (member is RoutineSymbol routine) clones[member] = CloneRoutine(routine, instance, map);
                // An enumeration's member, of the instance's enumeration (TDuo<Integer>.TKind.kA), its value the definition's.
                else if (member is ConstantSymbol constant && definition.EnumMembers.Contains(constant))
                    clones[member] = new ConstantSymbol(constant.Name, constant.Declaration)
                    {
                        Container = instance, Type = instance, Value = constant.Value, ValueSyntax = constant.ValueSyntax, Original = constant.Original ?? constant,
                    };
                // A typed constant declared in the generic type: each instance's own (or the shared one for constant-range
                // instances where its value does not depend on the instance; SharedTypedConstant).
                else if (member is ConstantSymbol { IsTyped: true } typed)
                    clones[member] = SharedTypedConstant(shared, typed, map) ?? new ConstantSymbol(typed.Name, typed.Declaration)
                    {
                        Container = instance, IsTyped = true, Type = Substitute(typed.Type, map), Value = typed.Value,
                        ValueSyntax = typed.ValueSyntax, ValuedByInstance = typed.ValuedByInstance,
                        Original = typed.Original ?? typed, Visibility = typed.Visibility,
                    };
                // A type nested in the definition, the instance's own for the same arguments.
                else if (member is TypeSymbol nestedType && nestedType.Container == definition && nestedType.Arity == 0 && ParametersOf(nestedType).Count == given.Length)
                    clones[member] = Construct(nestedType, given, null);
            // Properties after the fields and methods they read and write.
            foreach (var member in members.Symbols)
                if (member is PropertySymbol property)
                {
                    var copy = new PropertySymbol(property.Name, property.Declaration)
                    {
                        Type = Substitute(property.Type, map), Container = instance, Visibility = property.Visibility, Original = property.Original ?? property,
                        IsDefault = property.IsDefault, IsClassProperty = property.IsClassProperty,
                        Reader = property.Reader is { } reader && clones.TryGetValue(reader, out var readerClone) ? readerClone : property.Reader,
                        Writer = property.Writer is { } writer && clones.TryGetValue(writer, out var writerClone) ? writerClone : property.Writer,
                    };
                    foreach (var parameter in property.Parameters) copy.Parameters.Add(CloneParameter(parameter, copy, map));
                    clones[member] = copy;
                }
            foreach (var member in members.Symbols) table.Add(MemberKey(member), clones.TryGetValue(member, out var clone) ? clone : member);
            foreach (var field in definition.Fields)
                if (clones.TryGetValue(field, out var clone)) instance.Fields.Add((FieldSymbol)clone);
            foreach (var enumMember in definition.EnumMembers)
                if (clones.TryGetValue(enumMember, out var clone)) instance.EnumMembers.Add((ConstantSymbol)clone);
            // A record's variant part, of the instance's fields, which its members name and its layout places (TypeLayout).
            if (definition.VariantPart is { } part) instance.VariantPart = CloneVariantPart(part, clones);
        }
    }

    /// <summary>
    /// A generic record's variant part in its instance (Populate; TO-DO-PAS "Native Pascal: Generic Records' Other Kinds and Their
    /// Last Methods as Templates"): its tag and its variants' fields the instance's of the definition's, its nested variant parts so.
    /// </summary>
    static VariantPart CloneVariantPart(VariantPart part, Dictionary<Symbol, Symbol> clones)
    {
        var copy = new VariantPart { Tag = part.Tag is { } tag && clones.TryGetValue(tag, out var tagClone) ? (FieldSymbol)tagClone : part.Tag };
        foreach (var variant in part.Variants)
        {
            var fields = new RecordVariant();
            foreach (var field in variant.Fields) fields.Fields.Add(clones.TryGetValue(field, out var clone) ? (FieldSymbol)clone : field);
            if (variant.VariantPart is { } inner) fields.VariantPart = CloneVariantPart(inner, clones);
            copy.Variants.Add(fields);
        }
        return copy;
    }

    /// <summary>
    /// A generic routine's instance for type arguments, made the first time (checked against its constraints), the generic
    /// types' instances its parameters and result make made with it (MadeWith).
    /// </summary>
    internal RoutineSymbol Instantiate(RoutineSymbol routine, IReadOnlyList<TypeSymbol> arguments, IReadOnlyList<SyntaxNode>? at)
    {
        // An instance for each distinct type argument, as Construct's, a dynamic array's too.
        var given = arguments.ToArray();
        if (given.Length != routine.Arity || given.Any(argument => argument.TypeKind == TypeKind.Error)) return routine;
        CheckConstraints(routine.TypeParameters, RootsOf(given), at);
        CheckViewConstraints(routine, given, at);
        var key = new GenericKey(routine, given);
        if (KnownInstance(key) is { } known) return (RoutineSymbol)known;
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < given.Length; i++) map[routine.TypeParameters[i]] = given[i];
        var made = new List<Symbol>();
        var outer = madeMeanwhile;
        madeMeanwhile = made;
        RoutineSymbol instance;
        try
        {
            instance = CloneRoutine(routine, routine.Container, map, keepTypeParameters: false);
        }
        finally
        {
            madeMeanwhile = outer;
        }
        instance.TypeArguments.AddRange(given);
        Made(key, instance);
        madeMeanwhile?.Add(instance);
        MadeWith(instance, made);
        return instance;
    }

    /// <summary>
    /// The instance known for a definition and type arguments: where one is an anonymous dynamic array or a generic type's,
    /// the one the unit has made or named of arguments dcc64 37.0 takes as these (SharedInstance); else the one made of these
    /// very arguments, by any unit, which is one type's instance in each module (the join takes it once); null where there is
    /// none. The unit takes it (Taken).
    /// </summary>
    Symbol? KnownInstance(GenericKey key)
    {
        if (SharedInstance(key) is { } shared) return Taken(key, shared);
        return compilation.Instances.TryGetValue(key, out var known) ? Taken(key, known) : null;
    }

    /// <summary>
    /// The unit or program whose instances SharedInstance chooses among, and that takes those made or named: the lowering's
    /// while it specializes an instance's body (InstancesUnit, the unit that last named the instance), else the code's the
    /// binder reads (CodeUnit).
    /// </summary>
    UnitSymbol? InstanceUnit => InstancesUnit ?? CodeUnit;

    /// <summary>The unit the lowering specializes an instance's body for (InstancesIn); null while the binder reads code.</summary>
    internal UnitSymbol? InstancesUnit { get; private set; }

    /// <summary>What make gives with the instances it makes or names taken by a unit (InstancesUnit), as the lowering makes them.</summary>
    internal T InstancesIn<T>(UnitSymbol? unit, Func<T> make)
    {
        var outer = InstancesUnit;
        InstancesUnit = unit;
        try
        {
            return make();
        }
        finally
        {
            InstancesUnit = outer;
        }
    }

    /// <summary>
    /// An instance the unit makes or names (InstanceUnit): the last unit to name it (PascalCompilation.InstanceUnits), and where
    /// one of its arguments is an anonymous dynamic array or a generic type's, among the unit's instances of its definition
    /// that another such argument there may make again (SharedInstance), in the order taken.
    /// </summary>
    Symbol Taken(GenericKey key, Symbol instance)
    {
        var unit = InstanceUnit;
        compilation.InstanceUnits[instance] = unit;
        if (key.Arguments.Any(TypeRelations.IsStructuralArray))
        {
            var made = ArrayInstancesOf(unit, key.Definition);
            if (!made.Any(earlier => ReferenceEquals(earlier.Instance, instance))) made.Add((key.Arguments, instance));
        }
        return instance;
    }

    /// <summary>A unit's instances of a definition with an argument an anonymous dynamic array or a generic type's, in the order taken.</summary>
    List<(TypeSymbol[] Arguments, Symbol Instance)> ArrayInstancesOf(UnitSymbol? unit, Symbol definition)
    {
        if (!compilation.ArrayInstances.TryGetValue((unit, definition), out var made)) compilation.ArrayInstances[(unit, definition)] = made = [];
        return made;
    }

    /// <summary>
    /// The instance the unit made or named before (InstanceUnit) of type arguments dcc64 37.0 takes as these (TO-DO-PAS "Native
    /// Pascal: An Anonymous array of X as TArray&lt;X&gt; in Generic Instances, as dcc64's", its probes), where one is an
    /// anonymous dynamic array or a generic type's: the first whose arguments are each the same type or such an array dcc64
    /// takes as one (TypeRelations.OneTypeArgument); null where there is none. So TBox&lt;array of Integer&gt;, a Same(A) of A:
    /// array of Integer, a TBox&lt;TMy&lt;Integer&gt;&gt; and TBox&lt;TArray&lt;Integer&gt;&gt; are the first of them made, its
    /// class variables shared; but two anonymous arrays are not one: where the first made is one, a second one makes an
    /// instance of its own. Each unit's are its own, as dcc64 makes them compiling each unit apart and npas against a unit's
    /// .nlib (TO-DO-PAS "Native Pascal: Anonymous Array Instances Apart Between Units in a Build From Sources", its probes): a
    /// program's TJar&lt;TArray&lt;Single&gt;&gt; is not the instance of a unit's array of Single made first in the unit, but
    /// its own, nor is a program's TJar&lt;T&gt; of its own array of Single a unit's TJar&lt;TArray&lt;Single&gt;&gt;; an
    /// instance of one type's that a unit made (TJar&lt;TArray&lt;Single&gt;&gt; made so first) is the program's too, which
    /// it takes when it names it. dcc64 makes a generic routine's instances' bodies' instances after the code that names
    /// them, as the lowering does (Lowerer.Generics.cs).
    /// </summary>
    Symbol? SharedInstance(GenericKey key)
    {
        if (!key.Arguments.Any(TypeRelations.IsStructuralArray) || !compilation.ArrayInstances.TryGetValue((InstanceUnit, key.Definition), out var made)) return null;
        foreach (var (arguments, instance) in made)
            if (arguments.Length == key.Arguments.Length && key.Arguments.Zip(arguments).All(pair => TypeRelations.OneTypeArgument(pair.First, pair.Second)))
                return instance;
        return null;
    }

    /// <summary>
    /// A new instance, known by its definition and arguments, and taken by its unit (Taken): where one of its arguments is an
    /// anonymous dynamic array or a generic type's, System's TArray&lt;X&gt;'s instance, of TArray&lt;X&gt; in place of each such
    /// array, where none of the unit's instances of its definition is (TypeRelations.OneWithSystemArray), so that the lowering
    /// gives each such argument of it as TArray&lt;X&gt;'s HNIR type, X[] (PascalCompilation.SystemArrayInstances; the
    /// generics draft's section 12.2), as the unit's .nlib does. An instance of a second anonymous array after the first's is
    /// not: its argument is a type of its own there.
    /// </summary>
    void Made(GenericKey key, Symbol instance)
    {
        compilation.Instances[key] = instance;
        if (key.Arguments.Any(TypeRelations.IsStructuralArray) && !ArrayInstancesOf(InstanceUnit, key.Definition).Any(earlier => earlier.Arguments.Length == key.Arguments.Length
            && key.Arguments.Zip(earlier.Arguments).All(pair => TypeRelations.OneWithSystemArray(pair.First, pair.Second))))
            compilation.SystemArrayInstances.Add(instance);
        Taken(key, instance);
    }

    /// <summary>
    /// Why a generic routine's call's arguments give it no instance (Inferred): dcc64 37.0's error and where, null the call's
    /// name; and whether dcc64 reports it among overloads too (E2531, E2532), or leaves the routine out there (E2010).
    /// </summary>
    internal readonly record struct Refusal(SyntaxNode? At, Func<SourceText, TextSpan, AsterDiagnostic> Make, bool AmongOverloads);

    /// <summary>
    /// A generic routine's instance for the type arguments its call's arguments give, each parameter's type matched with its
    /// argument's (T, array of T); null where they do not give every one, E2531 (refused), as dcc64 37.0 reports it (TO-DO-PAS
    /// "Native Pascal: No Type Parameter Inferred From a Parameter of TArray&lt;T&gt; or TBox&lt;T&gt;, as dcc64", its probes:
    /// Make(5) of Make&lt;T&gt;(X: Integer), Box(nil) of Box&lt;T&gt;(B: TBox&lt;T&gt;)). A Pascal routine's parameter of a generic
    /// type's instance of its type parameters (TArray&lt;T&gt;, TBox&lt;T&gt;, TFunc&lt;T&gt;, TBox&lt;TArray&lt;T&gt;&gt;) gives
    /// nothing, and an argument there other than nil is its error (Incompatible: E2010 'TArray&lt;T&gt;' and
    /// 'TArray&lt;Integer&gt;', E2033 for a var parameter), before any other, the routine left out among overloads, as dcc64
    /// 37.0 infers it (XArr(I, TIA) of XArr&lt;T&gt;(X: T; const A: TArray&lt;T&gt;) too, XArr(I, nil) taken); a C# view's
    /// infers from the instance's arguments, as C# does. A type parameter an anonymous pointer gives takes a pointer type of
    /// its own (InferredPointer), and one an anonymous static array of no managed elements gives a static array type of its
    /// own (InferredArray), as dcc64 37.0's does. A bracketed list gives what ListTypeArgument gives; where it gives none and
    /// no other argument gives every type parameter, its error (refused). An integer constant or nil given to a type parameter
    /// itself gives it what ConstantTypeArgument gives (One(5) 0..127, One(nil) Pointer), nil a TObject to one of the class
    /// constraint, as dcc64 37.0 infers it (Cls(nil) of Cls&lt;T: class&gt; Cls&lt;TObject&gt;). An argument that gives a type
    /// parameter a type that breaks its constraints, nil's not checked, is decided before E2532 and E2531: among overloads (not
    /// anyway) the routine is left out (unmet), as dcc64 decides it (TInterlocked.CompareExchange(I, B, 5) of an Integer and a
    /// Byte its Integer overload's call); the call's only routine is refused, the first such argument's error (Incompatible:
    /// E2010 'T' and 'Integer' of Cls(5) and of Cls2(O, I) of Cls&lt;T: class&gt;, 'array of T' and 'array of Integer' of
    /// ClsArr(IA)), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2010 for a Generic Routine Whose Inferred Type
    /// Arguments Break Its Constraints", its probes). Every argument that gives
    /// a type parameter must give it one type (OneInferredType), else E2532, as dcc64 37.0 infers them (TO-DO-PAS "Native
    /// Pascal: E2532 for a Constant Beside a Typed Argument of One Type Parameter", "Native Pascal: E2532 for a Generic Method's
    /// Arguments of Different Types", their probes): Two(5, 300), Two(5, I) of an Integer I, Two(O, nil) of an object, Two(I, B)
    /// of a Byte, Two(O, Bar) of a descendant's object, Two(S, AS) of an AnsiString, Two(S, 'a'), Two(D, 1.5) of a Double,
    /// Two(Q, Q) of an anonymous pointer, Two(IA, IA2) of two anonymous arrays; not Two(B, 200), Two(P, nil) of a Pointer,
    /// Two(NI, L) of a NativeInt and an Int64, Two(S, 'abc'), Two(E, 1.5) of an Extended, Two(IA, TIA) of an array of Integer
    /// and a TArray&lt;Integer&gt;. The type is the first argument's that is no integer constant or nil, else the first's
    /// (Two(NI, 5000000000) a NativeInt).
    /// </summary>
    RoutineSymbol? Inferred(RoutineSymbol routine, List<Argument> arguments, bool anyway, out bool unmet, out Refusal? refused)
    {
        unmet = false;
        refused = null;
        Refusal? listed = null, mismatch = null;
        // A Pascal routine's parameter of a generic type's instance gives nothing (a C# view's infers as C# does).
        bool pascal = routine.Unit?.View is null;
        // What each argument gives each type parameter, in the arguments' order: the type, the argument, and whether it is an
        // integer constant or nil given to the type parameter itself (ConstantTypeArgument).
        var gives = new List<(TypeSymbol Parameter, TypeSymbol Type, ExpressionSyntax Giver, bool Constant)>();
        for (int i = 0; i < arguments.Count && i < routine.Parameters.Count; i++)
        {
            if (arguments[i].Info.IsError) continue;
            var found = new List<(TypeSymbol Parameter, TypeSymbol Type)>();
            bool constant = false, nil = arguments[i].Info.Type?.TypeKind == TypeKind.Nil;
            if (pascal && routine.Parameters[i] is { Type: { TypeKind: TypeKind.TypeParameter } typeParameter, Modifier: not (ParameterModifier.Var or ParameterModifier.Out) }
                && routine.TypeParameters.Contains(typeParameter) && ConstantTypeArgument(arguments[i]) is { } constantType)
            {
                constant = true;
                found.Add((typeParameter, nil && typeParameter.Constraints.HasFlag(TypeConstraints.Class) ? SystemType("TObject") : constantType));
            }
            // One(Proc) and One(O.M) of One<T>(X: T), a procedure's name: no value, E2010 'T' and 'procedure, untyped pointer or
            // untyped parameter'; One(O.MP) of a method of parameters its call, E2035 (ProcedureValueOf), as dcc64 37.0 reports
            // them (TO-DO-PAS "Native Pascal: Values Given to a Type Parameter in a Generic Body, as dcc64", its probes).
            else if (routine.Parameters[i] is { Type: { TypeKind: TypeKind.TypeParameter } own, Modifier: not (ParameterModifier.Var or ParameterModifier.Out) }
                && routine.TypeParameters.Contains(own) && arguments[i].Elements is null
                && ProcedureValueOf(arguments[i].Syntax, arguments[i].Info) is not ProcedureValue.None and var procedure)
            {
                var ownName = TypeRelations.MessageName(own);
                mismatch ??= procedure == ProcedureValue.NoValue
                    ? new Refusal(arguments[i].Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, ownName, ProcedureValueName), false)
                    : new Refusal(arguments[i].Syntax, BindingErrors.NotEnoughParameters, false);
            }
            else if (pascal && arguments[i].Elements is null && routine.Parameters[i].Type is { GenericDefinition: not null } instance
                && NamesAnyOf(instance, routine.TypeParameters, 0))
            {
                if (!nil && (arguments[i].Info.Type is not null || NamedRoutine(arguments[i]) is not null))
                    mismatch ??= Incompatible(routine.Parameters[i], arguments[i]);
            }
            else
            {
                var argumentType = arguments[i] is { Elements: { } elements, Syntax: SetConstructorSyntax list }
                    ? ListTypeArgument(routine, routine.Parameters[i], list, elements, ref listed) : arguments[i].Info.Type;
                Match(routine.Parameters[i].Type, argumentType, routine.TypeParameters, found, !pascal);
            }
            foreach (var (parameter, type) in found)
            {
                if (!nil && !CheckConstraints([parameter], RootsOf([type]), null))
                {
                    if (anyway)
                    {
                        mismatch ??= Incompatible(routine.Parameters[i], arguments[i]);
                        continue;
                    }
                    unmet = true;
                    return null;
                }
                gives.Add((parameter, type, arguments[i].Syntax, constant));
            }
        }
        if (mismatch is not null)
        {
            refused = mismatch;
            return null;
        }
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        var givers = new Dictionary<TypeSymbol, ExpressionSyntax>(ReferenceEqualityComparer.Instance);
        foreach (var parameter in routine.TypeParameters)
        {
            var given = gives.FindAll(give => ReferenceEquals(give.Parameter, parameter));
            if (given.Count == 0) continue;
            var chosen = given[Math.Max(0, given.FindIndex(give => !give.Constant))];
            var made = InferredArray(InferredPointer(chosen.Type, chosen.Giver, parameter), chosen.Giver, parameter);
            foreach (var other in given)
                if (!ReferenceEquals(other.Giver, chosen.Giver)
                    && !OneInferredType(made, InferredArray(InferredPointer(other.Type, other.Giver, parameter), other.Giver, parameter)))
                {
                    var name = routine.Name;
                    refused = listed ?? new Refusal(null, (s, t) => BindingErrors.DifferentTypeArguments(s, t, name), true);
                    return null;
                }
            map[parameter] = chosen.Type;
            givers[parameter] = chosen.Giver;
        }
        if (!routine.TypeParameters.All(map.ContainsKey))
        {
            var name = routine.Name;
            refused = listed ?? (pascal ? new Refusal(null, (s, t) => BindingErrors.ExplicitTypeArgumentsRequired(s, t, name), true) : null);
            return null;
        }
        TypeSymbol[] inferred = [.. routine.TypeParameters.Select(p => InferredArray(InferredPointer(map[p], givers[p], p), givers[p], p))];
        unmet = !anyway && (!CheckConstraints(routine.TypeParameters, RootsOf(inferred), null) || !CheckViewConstraints(routine, inferred, null));
        return unmet ? null : Instantiate(routine, inferred, !pascal && anyway ? [.. routine.TypeParameters.Select(p => (SyntaxNode)givers[p])] : null);
    }

    /// <summary>
    /// Whether two types that a call's arguments give one type parameter are one to dcc64 37.0 (Inferred, its probes): one type,
    /// an alias's too; NativeInt and Int64, NativeUInt and UInt64 (TypeRelations.IsWin64Identical), their generic types' dynamic
    /// arrays too (IsWin64SameInstance); two dynamic arrays dcc64 takes as one, at least one a generic type's instance, of one
    /// element type (OneTypeArgument: array of Integer and TArray&lt;Integer&gt; or TMy&lt;Integer&gt;). Not two anonymous
    /// dynamic arrays declared apart, a named one (TInts) and another, nor the types InferredPointer and InferredArray make for
    /// each argument (Two(Q, Q) of an anonymous pointer, Two(SA, SA) of an anonymous static array of no managed elements).
    /// </summary>
    static bool OneInferredType(TypeSymbol first, TypeSymbol second) =>
        TypeRelations.OneTypeArgument(first, second) || TypeRelations.OneTypeArgument(second, first)
        || TypeRelations.IsWin64Identical(first, second) || TypeRelations.IsWin64SameInstance(first, second);

    /// <summary>
    /// The error of an argument that gives a generic routine no type argument it can take, as dcc64 37.0 reports it (Inferred):
    /// E2010 naming the parameter's type and the argument's ('TArray&lt;T&gt;' and 'TArray&lt;Integer&gt;', 'T' and 'Integer' of
    /// Cls(5) of Cls&lt;T: class&gt;, 'array of T' and 'array of Integer'), a bracketed list's element type parameter and its first
    /// element's type ('T' and 'Integer' of ClsArr([1, 2])); a routine's name, a function's too, as dcc64 names it given as a
    /// value ('TFunc&lt;T&gt;' and 'Procedure' of Fn(Five), 'Procedure of object' of Fn(O.M), 'Randomize'; RoutineValueName;
    /// TO-DO-PAS "Native Pascal: A Function Given to a TFunc&lt;T&gt; Parameter Named 'Procedure' in E2010", its probes);
    /// E2033 naming them, unquoted, for a var or out parameter.
    /// </summary>
    Refusal Incompatible(ParameterSymbol parameter, Argument argument)
    {
        string parameterName, argumentName;
        if (argument is { Elements: { Count: > 0 } elements, Syntax: SetConstructorSyntax list } && ListItems(list) is var items && items.Count == elements.Count)
            (parameterName, argumentName) = (TypeRelations.MessageName(parameter.Type!.ElementType ?? parameter.Type), ValueTypeName(items[0], elements[0]));
        else if (NamedRoutine(argument) is { } named)
            (parameterName, argumentName) = (TypeRelations.MessageName(parameter.Type!), RoutineValueName(named, NamedThroughType(WithoutParentheses(argument.Syntax))));
        else (parameterName, argumentName) = (TypeRelations.MessageName(parameter.Type!), argument.Info.Type is null ? "Set" : ValueTypeName(argument.Syntax, argument.Info));
        return parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out
            ? new Refusal(argument.Syntax, (s, t) => BindingErrors.VarParameterTypes(s, t, parameterName, argumentName), false)
            : new Refusal(argument.Syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, parameterName, argumentName), false);
    }

    /// <summary>
    /// Whether a routine that is not generic takes a call's arguments as they are (ArgumentTakenAsGiven, each of them), so that
    /// dcc64 37.0 considers none of the call's generic overloads, whose inference's errors it then does not report (ResolveAmong;
    /// TO-DO-PAS "Native Pascal: E2532 for a Generic Method's Arguments of Different Types", its probes): of Ov(X, Y: Integer)
    /// and Ov&lt;T&gt;(X, Y: T), Ov(5, 300), Ov(5, I), Ov(I, Cnt) of a type Integer and Ov(5, 6) call the first, Ov(I, B) of a
    /// Byte and Ov(I, nil) are E2532, and Ov(B, B) calls Ov&lt;Byte&gt;.
    /// </summary>
    bool TakesAsGiven(RoutineSymbol routine, List<Argument> arguments)
    {
        if (arguments.Count > routine.Parameters.Count || arguments.Count < RequiredParameters(routine)) return false;
        for (int i = 0; i < arguments.Count; i++)
            if (!ArgumentTakenAsGiven(routine.Parameters[i], arguments[i])) return false;
        return true;
    }

    /// <summary>
    /// Whether a parameter takes an argument as it is beside a generic overload, as dcc64 37.0 takes it (TakesAsGiven, its
    /// probes): of its own type, of a type declared as it (TCount = type Integer to an Integer), an integer constant its integer
    /// type holds (300, Byte(5), Ord('a') to an Integer), a class or an interface to an ancestor or an interface it implements,
    /// a class reference to an ancestor's, a pointer to another pointer type it goes to (PInteger to a Pointer, @I to a
    /// PInteger) and nil to a pointer, a Char, a PChar, an array of Char or a WideString to a string, a Double to an Extended,
    /// a ByteBool to a Boolean, a bracketed list to a type that takes it. Not an integer to one of other bounds (a Byte, a
    /// ShortInt, a Cardinal, a subrange of Integer, a typed constant of Byte or an Int64 to an Integer), an integer constant
    /// beyond its type or to a real (5000000000 to an Integer, 2 to a Double), a real constant or a Single to a Double, an
    /// integer to a real, an AnsiString, a short string or an AnsiChar to a string, an AnsiChar to a Char, an object to a
    /// pointer, nil to a class, an interface, a class reference or a string, nor a value to or from a Variant. A conversion
    /// its probes did not try is taken as it is.
    /// </summary>
    bool ArgumentTakenAsGiven(ParameterSymbol parameter, Argument argument)
    {
        var info = argument.Info;
        if (info.IsError) return true;
        long cost = ArgumentCost(parameter, argument, out _, true);
        if (cost < 0) return false;
        if (cost == 0 || parameter.Type is not { } target || IsOpenType(target) || argument.Elements is not null || info.Type is not { } source
            || IsOpenType(source)) return true;
        return ValueTakenAsGiven(target, info, source, cost, IsIntegerConstant(argument));
    }

    /// <summary>
    /// Whether a type takes a value of another type as it is, at a conversion's cost (ArgumentTakenAsGiven's, which a bracketed
    /// list's element given to an open or a dynamic array ranks by too: Binder.Calls.cs' ElementRank).
    /// </summary>
    static bool ValueTakenAsGiven(TypeSymbol target, ExpressionInfo info, TypeSymbol source, long cost, bool integerConstant)
    {
        var (x, y) = (TypeRelations.Root(target), TypeRelations.Root(source));
        if (integerConstant) return x.TypeKind == TypeKind.Integer && Conversions.CostClass(cost) == 0;
        if (x.TypeKind == TypeKind.Variant || y.TypeKind == TypeKind.Variant) return false;
        if (y.TypeKind == TypeKind.Nil) return x.TypeKind == TypeKind.Pointer;
        int characterSize = TypeRelations.IsByteString(x) ? 1 : 2;
        return (x.TypeKind, y.TypeKind) switch
        {
            (TypeKind.Integer, TypeKind.Integer) => (target.Low ?? x.Low) == (source.Low ?? y.Low) && (target.High ?? x.High) == (source.High ?? y.High),
            (TypeKind.Real, TypeKind.Real) => !info.IsConstant && Conversions.KeepsRepresentation(target, source),
            (TypeKind.Real, _) => false,
            (TypeKind.String, TypeKind.Pointer) => x.MaxLength is null && TypeRelations.CharPointerElement(source)?.Size == characterSize,
            (TypeKind.String, TypeKind.Array) => x.MaxLength is null && TypeRelations.CharArrayElement(source)?.Size == characterSize,
            (TypeKind.String or TypeKind.Char, TypeKind.String or TypeKind.Char) => Conversions.KeepsRepresentation(target, source),
            (TypeKind.Pointer, _) => y.TypeKind == TypeKind.Pointer,
            _ => true,
        };
    }

    /// <summary>The pointer types InferredPointer made, by the argument that gave each and its type parameter.</summary>
    readonly Dictionary<(ExpressionSyntax Argument, TypeSymbol Parameter), TypeSymbol> inferredPointers = [];

    /// <summary>The static array types InferredArray made, by the argument that gave each and its type parameter.</summary>
    readonly Dictionary<(ExpressionSyntax Argument, TypeSymbol Parameter), TypeSymbol> inferredArrays = [];

    /// <summary>
    /// What a bracketed list given to a generic routine's parameter gives inference as its argument's type, as dcc64 37.0
    /// infers from it (TO-DO-PAS "Native Pascal: A Type Parameter Inferred From a Bracketed List", its probes): to an open
    /// array of T, an open array of its elements' type (ListElementType: Elem([5, 6]) a 0..127 of one byte, Elem([I]) an
    /// Integer, Elem(['a', 'b']) a Char), E2532 where its elements' types differ, E2531 where it is empty; to a dynamic array
    /// of T (TArray&lt;T&gt;, a generic type's array of T), nothing, E2010 naming T and its first element's type ('T' and
    /// 'Integer' of [5, 6]), E2531 where it is empty; to T, a set of its elements (ListSetType), E2531 where it is empty;
    /// null to any other parameter, or where an element has no type that gives one.
    /// </summary>
    TypeSymbol? ListTypeArgument(RoutineSymbol routine, ParameterSymbol parameter, SetConstructorSyntax list, List<ExpressionInfo> elements,
        ref Refusal? refused)
    {
        if (parameter.Type is not { } type || !NamesParameters(type, 0) || elements.Any(element => element.IsError)) return null;
        bool open = type.TypeKind == TypeKind.OpenArray, dynamic = TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray;
        if (!open && !dynamic && type.TypeKind != TypeKind.TypeParameter) return null;
        var name = routine.Name;
        if (elements.Count == 0)
        {
            refused ??= new Refusal(null, (s, t) => BindingErrors.ExplicitTypeArgumentsRequired(s, t, name), true);
            return null;
        }
        var items = ListItems(list);
        if (items.Count != elements.Count) return null;
        if (dynamic)
        {
            var parameterName = TypeRelations.Root(type).ElementType is { } element ? TypeRelations.MessageName(element) : "T";
            var elementName = ValueTypeName(items[0], elements[0]);
            refused ??= new Refusal(list, (s, t) => BindingErrors.IncompatibleTypes(s, t, parameterName, elementName), false);
            return null;
        }
        if (!open) return ListSetType(list, parameter, items, elements);
        // Arr([Proc]) of Arr<T>(const A: array of T), a procedure's name: no value, E2010 'T' and 'procedure, untyped pointer or
        // untyped parameter', as dcc64 37.0 reports it (Inferred).
        for (int i = 0; i < items.Count; i++)
            if (ProcedureValueOf(items[i], elements[i]) == ProcedureValue.NoValue && type.ElementType is { } ownElement)
            {
                var elementName = TypeRelations.MessageName(ownElement);
                refused ??= new Refusal(items[i], (s, t) => BindingErrors.IncompatibleTypes(s, t, elementName, ProcedureValueName), false);
                return null;
            }
        var common = ListElementType(items, elements, out bool different);
        if (different) refused ??= new Refusal(null, (s, t) => BindingErrors.DifferentTypeArguments(s, t, name), true);
        return common is null ? null : new TypeSymbol("", TypeKind.OpenArray, list) { ElementType = common };
    }

    /// <summary>A bracketed list's elements as their bound values are listed (Argument.Elements): a range's two bounds, each other element itself.</summary>
    static List<ExpressionSyntax> ListItems(SetConstructorSyntax list) =>
        [.. list.Elements.SelectMany(element => element is RangeExpressionSyntax range ? new[] { range.Low, range.High } : new[] { element })];

    /// <summary>
    /// The type of a bracketed list's elements for inference, each element's (ListElementInferred), as dcc64 37.0 infers it;
    /// different where two differ ([1, 300] a 0..127 and a 0..32767, [I, B], [5, B], ['a', 'bc'], [S, 'a'], [1, 2.5]); null
    /// there, and where an element gives none.
    /// </summary>
    TypeSymbol? ListElementType(List<ExpressionSyntax> items, List<ExpressionInfo> elements, out bool different)
    {
        different = false;
        TypeSymbol? common = null;
        for (int i = 0; i < items.Count; i++)
        {
            if (ListElementInferred(items[i], elements[i]) is not { } type) return null;
            if (common is null) common = type;
            else if (!TypeRelations.SameType(common, type))
            {
                different = true;
                return null;
            }
        }
        return common;
    }

    /// <summary>
    /// The type a bracketed list's element gives inference, as dcc64 37.0 gives it: an integer constant that is no typecast's
    /// by its value (ConstantIntegerType: 5 a 0..127, 200 a Byte, -5 a ShortInt; Byte(5) a Byte), nil an untyped Pointer, a
    /// real constant an Extended, a character constant a Char, a string constant a string, an integer operation of values
    /// never negative nor above High(Integer) what NonNegativeOperationArgument gives ([B + 1] a 0..2147483647, so that
    /// [B + 1, 5] is E2532), any other its own type (a variable's, an enumeration's value's, a Boolean's); null for a type's
    /// name or an element of no type.
    /// </summary>
    TypeSymbol? ListElementInferred(ExpressionSyntax item, ExpressionInfo element)
    {
        if (element.IsType || element.Type is not { } type) return null;
        if (type.TypeKind == TypeKind.Nil) return SystemType("Pointer");
        return ConstantIntegerArgument(item, element) ?? NonNegativeOperationArgument(item, element) ?? type;
    }

    /// <summary>
    /// The type an argument given to a type parameter itself gives it where it is an integer constant that is no typecast's
    /// (ConstantIntegerArgument: One(5) a 0..127, One(300) a 0..32767, One(-1) a ShortInt, One(5000000000) an Int64, One(SizeOf(X))
    /// a 0..2147483647; One(Byte(5)) a Byte), or nil (an untyped Pointer, one instance with a Pointer variable's), as dcc64 37.0
    /// gives it (TO-DO-PAS "Native Pascal: A Type Parameter Inferred From an Integer Constant or nil", its probes); null for any
    /// other argument.
    /// </summary>
    TypeSymbol? ConstantTypeArgument(Argument argument)
    {
        if (argument.Elements is not null || argument.Info.IsType || argument.Info.Type is not { } type) return null;
        return type.TypeKind == TypeKind.Nil ? SystemType("Pointer")
            : ConstantIntegerArgument(argument.Syntax, argument.Info) ?? NonNegativeOperationArgument(argument.Syntax, argument.Info);
    }

    /// <summary>
    /// The type an integer operation of values that are never negative nor above High(Integer) gives a type parameter itself
    /// where dcc64 37.0 gives it another than the binder's (TO-DO-PAS "Native Pascal: A Byte Expression's Type Given to a Type
    /// Parameter as dcc64's", its probes: TypeInfo(T) of One(X)): +, *, div, mod, shl and shr of two such values (B + 1, B + B,
    /// W * 2, R + 1 of R: 0..200, B + 70000), and + of one, the anonymous 0..2147483647 (ConstantRange), where the binder gives
    /// Integer; and, or and xor of two such values the one of the two types with the higher bound (B or 300 a 0..32767, W and
    /// (B + 1) a 0..2147483647; B and W a Word, B and 1 a Byte, as the binder's), so that Two(I, B + 1) is E2532 and
    /// Two(B + 1, W * 2) one instance, which shares its class variables with the integer constants' (ClassVariablesInstance).
    /// Null for any other expression and for a constant one (ConstantIntegerArgument): B - 1, -B, B + I and Succ(B) an Integer,
    /// B + C of a Cardinal a Cardinal, as the binder gives them.
    /// </summary>
    TypeSymbol? NonNegativeOperationArgument(ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (info.IsConstant || info.Type is not { } type || !IsIntegerType(type)) return null;
        var given = NonNegativeType(syntax);
        return given is null || ReferenceEquals(given, type) ? null : given;
    }

    /// <summary>
    /// The type dcc64 37.0 gives an integer expression whose values are never negative nor above High(Integer)
    /// (NonNegativeOperationArgument): a constant's by its value (ConstantIntegerType), an operation's by its operator, any
    /// other's the binder's where its bounds are within 0..2147483647 (Byte, Word, 0..200); null for any other.
    /// </summary>
    TypeSymbol? NonNegativeType(ExpressionSyntax syntax)
    {
        while (syntax is ParenthesizedExpressionSyntax parenthesized) syntax = parenthesized.Expression;
        var type = compilation.GetType(syntax);
        if (type is null || !IsIntegerType(type)) return null;
        if (compilation.GetConstantValue(syntax) is { } constant)
            return OrdinalOf(constant) is { } value && value >= 0 && value <= int.MaxValue ? ConstantIntegerType(value) : null;
        switch (syntax)
        {
            case BinaryExpressionSyntax binary when binary.SecondOperatorToken is null && compilation.GetOperator(binary) is null:
                if (NonNegativeType(binary.Left) is not { } left || NonNegativeType(binary.Right) is not { } right) return null;
                switch (binary.OperatorToken.Text.ToLowerInvariant())
                {
                    case "+" or "*" or "div" or "mod" or "shl" or "shr":
                        return ConstantRange(int.MaxValue);
                    case "and" or "or" or "xor":
                        return HighOf(right) > HighOf(left) ? right : left;
                    default:
                        return null;
                }
            case UnaryExpressionSyntax { OperatorToken.Text: "+" } unary when compilation.GetOperator(unary) is null:
                return NonNegativeType(unary.Operand) is null ? null : ConstantRange(int.MaxValue);
        }
        var root = TypeRelations.Root(type);
        return (type.Low ?? root.Low) is { } low && low >= 0 && (type.High ?? root.High) is { } high && high <= int.MaxValue ? type : null;

        static decimal HighOf(TypeSymbol type) => type.High ?? TypeRelations.Root(type).High ?? 0;
    }

    /// <summary>
    /// The type an integer constant that is no typecast's gives a type parameter, as dcc64 37.0 gives it: by its value
    /// (ConstantIntegerType), where SizeOf takes it by its value (PascalCompilation.IsSizedByValue); SizeOf's value 0..2147483647,
    /// parenthesized or named by a constant declared as one (PascalCompilation.IsSizeOfConstant), its operations' by their
    /// values (One(SizeOf(X) * 2) of 3 bytes a 0..127); null for any other expression.
    /// </summary>
    TypeSymbol? ConstantIntegerArgument(ExpressionSyntax syntax, ExpressionInfo info)
    {
        if (!info.IsConstant || info.Type is not { } type || !IsIntegerType(type) || OrdinalOf(info.Value) is not { } value) return null;
        if (compilation.IsSizeOfConstant(syntax)) return ConstantRange(int.MaxValue);
        return compilation.IsSizedByValue(syntax) ? ConstantIntegerType(value) : null;
    }

    /// <summary>
    /// The type dcc64 37.0 gives an integer constant that is no typecast's where it gives a type parameter its type (its
    /// probes: TypeInfo(T) of Elem([N]) and One(N)): from 0, 0..127 (one byte), Byte, 0..32767 (two), Word, 0..2147483647
    /// (four), Cardinal, Int64, UInt64; below 0, ShortInt, SmallInt, Integer, Int64; each the least that holds its value.
    /// The three subranges are anonymous, one each for the compilation (ConstantRange).
    /// </summary>
    TypeSymbol ConstantIntegerType(decimal value)
    {
        if (value < 0)
            return value >= sbyte.MinValue ? IntegerTypeOf(1, true) : value >= short.MinValue ? IntegerTypeOf(2, true) : value >= int.MinValue ? Types.Integer : Types.Int64;
        if (value <= 127) return ConstantRange(127);
        if (value <= byte.MaxValue) return IntegerTypeOf(1, false);
        if (value <= short.MaxValue) return ConstantRange(short.MaxValue);
        if (value <= ushort.MaxValue) return IntegerTypeOf(2, false);
        if (value <= int.MaxValue) return ConstantRange(int.MaxValue);
        if (value <= uint.MaxValue) return Types.Cardinal;
        return value <= long.MaxValue ? Types.Int64 : Types.UInt64;
    }

    /// <summary>The anonymous subranges 0..High of Integer ConstantIntegerType gives, by their high bounds.</summary>
    readonly Dictionary<decimal, TypeSymbol> constantRanges = [];

    TypeSymbol ConstantRange(decimal high)
    {
        if (!constantRanges.TryGetValue(high, out var range))
            constantRanges[high] = range = new TypeSymbol("", TypeKind.Subrange, null) { BaseType = Types.Integer, Low = 0, High = high, Container = compilation.System };
        return range;
    }

    /// <summary>Whether a type is one of the anonymous subranges ConstantRange made.</summary>
    bool IsConstantRange(TypeSymbol type) =>
        type is { TypeKind: TypeKind.Subrange, High: { } high } && constantRanges.TryGetValue(high, out var range) && ReferenceEquals(range, type);

    /// <summary>
    /// The instance whose class variables an instance shares where its type arguments are among the anonymous subranges of
    /// integer constants (ConstantRange: 0..127, 0..32767, 0..2147483647), as dcc64 37.0 shares one class variable among them
    /// (TO-DO-PAS "Native Pascal: One Generic Instance for the Anonymous Subranges of Integer Constants", its probes: TBox&lt;T&gt;'s
    /// in One(5), Elem([300]) and One(70000), in a unit and its program alike): the definition's instance with 0..2147483647 in
    /// place of each such subrange, which names them alike in every module; null for any other instance, and for that one.
    /// Each instance keeps its own methods and its own T, as dcc64's methods of T's parameters do.
    /// </summary>
    TypeSymbol? ClassVariablesInstance(TypeSymbol instance, TypeSymbol definition)
    {
        var given = instance.TypeArguments;
        var widest = constantRanges.GetValueOrDefault(int.MaxValue);
        if (instance.GenericDefinition != definition || !given.Any(argument => IsConstantRange(argument) && argument != widest)) return null;
        var shared = Construct(definition, [.. given.Select(argument => IsConstantRange(argument) ? ConstantRange(int.MaxValue) : argument)], null);
        return shared == definition || shared == instance ? null : shared;
    }

    /// <summary>
    /// The class variable of the instance ClassVariablesInstance gives that a definition's class variable is in an instance of
    /// it, where its type is the same in both (Count: Integer); null where its type names a type parameter given such a
    /// subrange (Last: T), each instance's own, where dcc64's is one, and where that instance has no members yet (a generic
    /// type declared forward).
    /// </summary>
    FieldSymbol? SharedClassVariable(TypeSymbol? shared, FieldSymbol field, Dictionary<TypeSymbol, TypeSymbol> map)
    {
        if (shared is null || !field.IsClassVar) return null;
        var original = field.Original ?? field;
        foreach (var candidate in shared.Members?.Find(field.Name) ?? [])
            if (candidate is FieldSymbol { IsClassVar: true } variable && ReferenceEquals(variable.Original ?? variable, original))
                return TypeRelations.SameType(variable.Type, Substitute(field.Type, map)) ? variable : null;
        return null;
    }

    /// <summary>
    /// The typed constant of the instance ClassVariablesInstance gives that a definition's typed constant is in an instance of
    /// it, where its type is the same in both and its value does not depend on the instance (SharedClassVariable's rule).
    /// </summary>
    ConstantSymbol? SharedTypedConstant(TypeSymbol? shared, ConstantSymbol typed, Dictionary<TypeSymbol, TypeSymbol> map)
    {
        if (shared is null || !typed.IsTyped || typed.ValuedByInstance) return null;
        var original = typed.Original ?? typed;
        foreach (var candidate in shared.Members?.Find(typed.Name) ?? [])
            if (candidate is ConstantSymbol { IsTyped: true } constant && ReferenceEquals(constant.Original ?? constant, original))
                return TypeRelations.SameType(constant.Type, Substitute(typed.Type, map)) ? constant : null;
        return null;
    }

    /// <summary>
    /// The set a bracketed list given to a parameter of a type parameter gives it, as dcc64 37.0 infers it (its probes: SizeOf(T)
    /// of One([5, 6]) 1, of One([0, 255]) 32, of One([I]) 32): a set type of its own for each such argument and type parameter
    /// (One([5, 6]) twice two instances, a call in a loop one), of the least range that holds the elements where all are
    /// constants (a subrange of their ordinal type from the least to the greatest: [5, 6] 5..6, ['a', 'b'] AnsiChar's 'a'..'b',
    /// [Red, Blue] Red..Blue), else of all an integer's or a character's values that a set holds (Byte's, AnsiChar's) or of the
    /// elements' enumeration or Boolean; but one set of an enumeration's values for each range of bytes, and of an AnsiChar's or
    /// a Boolean's variables, as dcc64 shares them (sharedSets). Null where an element is no ordinal or their types are not
    /// compatible. A set of its own, and its subrange, are named in HNIR after the list and the code that holds the call
    /// (TypeSymbol.InferredAt, InferredIn); a shared one, declared nowhere, after what it holds (Lowerer.TypePath), so that each
    /// module that makes it names it alike (TO-DO-PAS "Native Pascal: Generic Instances of Like-Named Types Apart Between Modules").
    /// </summary>
    TypeSymbol? ListSetType(SetConstructorSyntax list, ParameterSymbol parameter, List<ExpressionSyntax> items, List<ExpressionInfo> elements)
    {
        if (listSets.TryGetValue((list, parameter), out var made)) return made;
        TypeSymbol? host = null;
        bool constant = true;
        decimal least = decimal.MaxValue, greatest = decimal.MinValue;
        for (int i = 0; i < items.Count; i++)
        {
            if (elements[i].IsType || elements[i].Type is not { } type || !IsOrdinalType(type)) return null;
            var root = TypeRelations.Root(type);
            if (host is null) host = root;
            else if (!TypeRelations.AreCompatible(host, root)) return null;
            if (elements[i].IsConstant && OrdinalOf(elements[i].Value) is { } value)
            {
                least = Math.Min(least, value);
                greatest = Math.Max(greatest, value);
            }
            else constant = false;
        }
        if (host is null) return null;
        // The set of an enumeration's values is one for each range of whole bytes it holds of the enumeration, of constants by
        // those they span ([Red, Blue] and [Green] one type, [Red..Gray] of nine values another, the one of [K] of a TColor
        // variable), and so is the set of all an AnsiChar's or a Boolean's values a list of variables gives, as dcc64 shares
        // them (its probes: TBox<T>'s class variable).
        if (host.TypeKind == TypeKind.Enumeration && host.Name.Length > 0 || !constant && (host == Types.AnsiChar || host.TypeKind == TypeKind.Boolean))
        {
            decimal low = host.Low ?? 0, high = host.High ?? 0;
            if (constant)
            {
                low = Math.Max(low, Math.Floor(least / 8) * 8);
                high = Math.Min(high, Math.Floor(greatest / 8) * 8 + 7);
            }
            if (!sharedSets.TryGetValue((host, low, high), out made))
            {
                var held = low == host.Low && high == host.High ? host
                    : new TypeSymbol("", TypeKind.Subrange, null) { BaseType = host, Low = low, High = high, Container = compilation.System };
                sharedSets[(host, low, high)] = made = new TypeSymbol("", TypeKind.Set, null) { ElementType = held, Container = compilation.System };
            }
            return listSets[(list, parameter)] = made;
        }
        TypeSymbol element;
        // Characters' as AnsiChar's, as a set holds them (a subrange of WideChar is laid out over 0..255: TypeLayout.SetRange).
        if (constant && host.TypeKind == TypeKind.Char) host = Types.AnsiChar;
        if (constant)
            element = new TypeSymbol("", TypeKind.Subrange, list)
            {
                BaseType = host, Low = least, High = greatest, Container = compilation.System, InferredAt = list, InferredIn = CodeUnit,
            };
        else element = host.TypeKind == TypeKind.Integer ? IntegerTypeOf(1, false) : host.TypeKind == TypeKind.Char ? Types.AnsiChar : host;
        made = new TypeSymbol("", TypeKind.Set, list) { ElementType = element, Container = compilation.System, InferredAt = list, InferredIn = CodeUnit };
        return listSets[(list, parameter)] = made;
    }

    /// <summary>The set types ListSetType made, by the list and the parameter it is given to.</summary>
    readonly Dictionary<(SetConstructorSyntax List, ParameterSymbol Parameter), TypeSymbol> listSets = [];

    /// <summary>The set types ListSetType shares, of an enumeration's, an AnsiChar's or a Boolean's values, by their element type and range.</summary>
    readonly Dictionary<(TypeSymbol Host, decimal Low, decimal High), TypeSymbol> sharedSets = [];

    /// <summary>
    /// The type argument an argument gives a type parameter by inference: of an anonymous pointer type (Q's of Q: ^Integer, a
    /// field's, @I's under {$T+}, an array's element's) a pointer type of its own to its target, made once for the argument and
    /// the parameter, as dcc64 37.0 makes one for each (TO-DO-PAS "Native Pascal: Anonymous Pointer Types in Generic Instances,
    /// as dcc64's", its probes), so that Infer(Q) twice is two instances, and Infer(Q3) and Infer(Q4) of Q3, Q4: ^Integer
    /// declared together two, but a generic body's call, bound once, one for all the body's instances, and a call in a loop
    /// one; one type with the argument's for a var parameter (TypeSymbol.InferredFrom, TypeRelations.SameType). Any other type
    /// is itself, a named pointer's too (PInteger). Named in HNIR after the argument and the code that holds the call
    /// (TypeSymbol.InferredAt, InferredIn; TO-DO-PAS "Native Pascal: Generic Instances of Like-Named Types Apart Between Modules").
    /// </summary>
    TypeSymbol InferredPointer(TypeSymbol type, ExpressionSyntax argument, TypeSymbol parameter)
    {
        if (type is not { TypeKind: TypeKind.Pointer, Name.Length: 0, ElementType: not null }) return type;
        if (inferredPointers.TryGetValue((argument, parameter), out var made)) return made;
        made = new TypeSymbol("", TypeKind.Pointer, type.Declaration)
        {
            Container = type.Container, ElementType = type.ElementType, PointerMath = type.PointerMath, InferredFrom = type.InferredFrom ?? type,
            IsTypedAddress = type.IsTypedAddress,
            InferredAt = argument, InferredIn = CodeUnit,
        };
        inferredPointers[(argument, parameter)] = made;
        return made;
    }

    /// <summary>
    /// The unit or program whose code the binder reads, a routine's or its main block's: a type inference makes for a call
    /// there is named after it in HNIR (TypeSymbol.InferredIn).
    /// </summary>
    UnitSymbol? CodeUnit => routineBeingBound?.Unit ?? TypeRelations.MessageUnit;

    /// <summary>
    /// The type argument an argument gives a type parameter by inference where it is an anonymous static array of elements
    /// that are not managed (SA's of SA: array[0..1] of Integer, a field's, a typed constant's, a row's, an array's element's,
    /// of records, of characters, packed, of any dimensions): a static array type of its own, made once for the argument and
    /// the parameter, as dcc64 37.0 makes one for each (TO-DO-PAS "Native Pascal: Anonymous Static Arrays in Generic
    /// Instances, as dcc64's", its probes), so that Infer(SA) twice is two instances, Infer(SA1) and Infer(SA2) of SA1, SA2
    /// declared together two, a var parameter's and a value parameter's call two more, but a generic body's call, bound once,
    /// one for all the body's instances, and a call in a loop one; its parameter takes the argument's value and variable
    /// (TypeSymbol.InferredFrom: TypeRelations.IsAssignable, SameType). One of managed elements (strings, interfaces,
    /// variants, dynamic arrays, a managed record's, references to routines: NeedsFinalization) is itself, one instance for
    /// each such type, as dcc64's is. Any other type is itself, a named static array's too (TSA). Named in HNIR after the
    /// argument and the code that holds the call, as InferredPointer's.
    /// </summary>
    TypeSymbol InferredArray(TypeSymbol type, ExpressionSyntax argument, TypeSymbol parameter)
    {
        if (type is not { TypeKind: TypeKind.Array, Name.Length: 0, ElementType: not null } || NeedsFinalization(type)) return type;
        if (inferredArrays.TryGetValue((argument, parameter), out var made)) return made;
        made = new TypeSymbol("", TypeKind.Array, type.Declaration)
        {
            Container = type.Container, ElementType = type.ElementType, IsPacked = type.IsPacked, Settings = type.Settings,
            DeclaredAlignment = type.DeclaredAlignment, InferredFrom = type.InferredFrom ?? type, InferredAt = argument, InferredIn = CodeUnit,
        };
        made.IndexTypes.AddRange(type.IndexTypes);
        inferredArrays[(argument, parameter)] = made;
        return made;
    }

    /// <summary>Type arguments' roots (a subrange's host, a distinct type's original), which their constraints are checked on.</summary>
    static TypeSymbol[] RootsOf(TypeSymbol[] arguments) =>
        [.. arguments.Select(argument => argument.TypeKind == TypeKind.TypeParameter ? argument : TypeRelations.Root(argument))];

    /// <summary>
    /// A parameter's type matched with an argument's: the type each type parameter it names takes from it, in order; from a
    /// generic type's instance's arguments only where <paramref name="instances"/> (a C# view's routine), as dcc64 37.0
    /// takes none from them (Inferred).
    /// </summary>
    static void Match(TypeSymbol? parameter, TypeSymbol? argument, List<TypeSymbol> parameters, List<(TypeSymbol Parameter, TypeSymbol Type)> found,
        bool instances)
    {
        if (parameter is null || argument is null || argument.TypeKind is TypeKind.Error or TypeKind.Nil) return;
        if (parameter.TypeKind == TypeKind.TypeParameter)
        {
            if (parameters.Contains(parameter)) found.Add((parameter, argument));
            return;
        }
        if (!instances && parameter.GenericDefinition is not null) return;
        var given = TypeRelations.Root(argument);
        if (parameter.TypeKind is TypeKind.DynamicArray or TypeKind.OpenArray && given.TypeKind is TypeKind.DynamicArray or TypeKind.Array or TypeKind.OpenArray)
            Match(parameter.ElementType, given.ElementType, parameters, found, instances);
        else if (parameter.GenericDefinition is { } definition && given.GenericDefinition == definition)
            for (int i = 0; i < parameter.TypeArguments.Count && i < given.TypeArguments.Count; i++)
                Match(parameter.TypeArguments[i], given.TypeArguments[i], parameters, found, instances);
    }

    /// <summary>Whether a type names one of the given type parameters: itself, a generic type's instance's arguments, an anonymous type's parts.</summary>
    static bool NamesAnyOf(TypeSymbol? type, List<TypeSymbol> parameters, int depth)
    {
        if (type is null || depth > 16) return false;
        if (type.TypeKind == TypeKind.TypeParameter) return parameters.Contains(type);
        if (type.GenericDefinition is not null) return type.TypeArguments.Any(a => NamesAnyOf(a, parameters, depth + 1));
        if (type.Name.Length > 0) return false;
        return NamesAnyOf(type.ElementType, parameters, depth + 1) || type.IndexTypes.Any(i => NamesAnyOf(i, parameters, depth + 1))
            || type.Signature is { } signature
            && (NamesAnyOf(signature.ReturnType, parameters, depth + 1) || signature.Parameters.Any(p => NamesAnyOf(p.Type, parameters, depth + 1)));
    }

    /// <summary>A routine with types substituted: a constructed type's method, a generic routine's instance; its Original the routine it copies.</summary>
    internal RoutineSymbol CloneRoutine(RoutineSymbol routine, Symbol? container, Dictionary<TypeSymbol, TypeSymbol> map, bool keepTypeParameters = true)
    {
        var clone = new RoutineSymbol(routine.Name, routine.RoutineKind, routine.Declaration)
        {
            Container = container,
            Visibility = routine.Visibility,
            Original = routine.Original ?? routine,
            ReturnType = Substitute(routine.ReturnType, map),
            IsClassMethod = routine.IsClassMethod,
            IsStatic = routine.IsStatic,
            IsOverload = routine.IsOverload,
            IsExternal = routine.IsExternal,
            IsAbstract = routine.IsAbstract,
            IsVirtual = routine.IsVirtual,
            IsOverride = routine.IsOverride,
            IsFinal = routine.IsFinal,
            MessageId = routine.MessageId,
            Intrinsic = routine.Intrinsic,
            Implementation = routine.Implementation,
        };
        if (keepTypeParameters) clone.TypeParameters.AddRange(routine.TypeParameters);
        clone.TypeArguments.AddRange(routine.TypeArguments.Select(argument => Substitute(argument, map)!));
        foreach (var parameter in routine.Parameters) clone.Parameters.Add(CloneParameter(parameter, clone, map));
        return clone;
    }

    ParameterSymbol CloneParameter(ParameterSymbol parameter, Symbol container, Dictionary<TypeSymbol, TypeSymbol> map) =>
        new(parameter.Name, parameter.Modifier, parameter.Declaration)
        {
            Type = Substitute(parameter.Type, map), DefaultValue = parameter.DefaultValue, Container = container, Original = parameter.Original ?? parameter,
        };

    /// <summary>A type with type arguments in place of the parameters it names: itself where it names none.</summary>
    internal TypeSymbol? Substitute(TypeSymbol? type, Dictionary<TypeSymbol, TypeSymbol> map)
    {
        if (type is null || map.Count == 0) return type;
        if (type.TypeKind == TypeKind.TypeParameter) return map.TryGetValue(type, out var argument) ? argument : type;
        // A generic type nested in a generic type, named inside the outer type: the outer instance's own (NestedGenericIn), of
        // its arguments, or of its own parameters where it is named bare.
        if (NestedGenericIn(type.GenericDefinition ?? type, map) is { } open)
            return Construct(open, (type.GenericDefinition is null ? open.TypeParameters : type.TypeArguments).Select(a => Substitute(a, map)!).ToList(), null);
        if (type.GenericDefinition is { } definition)
        {
            var arguments = type.TypeArguments.Select(a => Substitute(a, map)!).ToList();
            return arguments.Zip(type.TypeArguments).All(pair => ReferenceEquals(pair.First, pair.Second)) ? type : Construct(definition, arguments, null);
        }
        // A generic definition named inside itself, with its own parameters; a type nested in a generic type, named inside
        // it, its instance for the outer type's arguments.
        if (ParametersOf(type) is { Count: > 0 } parameters && parameters.Any(map.ContainsKey))
            return Construct(type, parameters.Select(p => Substitute(p, map)!).ToList(), null);
        if (type.Name.Length > 0 || !NamesParameters(type, 0) && !ReferencesDefinitionIn(type, map)) return type;
        // An anonymous type made of a parameter (array of T, ^T, class of T, a procedural type): a copy with the argument, named
        // in HNIR after the type and its parts (TypeSymbol.SubstitutedFrom), one for the type and its parts, so that each place
        // that substitutes it, in an instance's body as often as the lowering asks, has the one type, whose generic instance
        // (TJar<array of T>) is one (TO-DO-PAS "Native Pascal: An Instance of an Anonymous Array of T in a Generic Method's
        // Body as One").
        var copy = new TypeSymbol(type.Name, type.TypeKind, type.Declaration)
        {
            Container = type.Container, Settings = type.Settings, IsPacked = type.IsPacked, DeclaredAlignment = type.DeclaredAlignment,
            IsMethodPointer = type.IsMethodPointer, IsReference = type.IsReference,
            ElementType = Substitute(type.ElementType, map), Low = type.Low, High = type.High, SubstitutedFrom = type.SubstitutedFrom ?? type,
        };
        foreach (var index in type.IndexTypes) copy.IndexTypes.Add(Substitute(index, map)!);
        if (type.Signature is { } signature) copy.Signature = CloneRoutine(signature, copy, map);
        var key = new GenericKey(copy.SubstitutedFrom, [.. PartsOf(copy)]);
        if (substitutedCopies.TryGetValue(key, out var made)) return made;
        substitutedCopies[key] = copy;
        return copy;
    }

    /// <summary>
    /// The size of a type of its own name declared in a generic body whose size its type parameters make (AT = array[0..1] of T,
    /// RT = record A: T; B: Byte end, ART = array[1..3] of RT; Binder.Constants.cs' OwnNameMadeOfParameters), at an instance's
    /// arguments: a copy of it with the arguments in place of the parameters, its parts of their own names made so copied too,
    /// laid out as any type is (TypeLayout), as dcc64 37.0 gives each instance's (TO-DO-PAS "Native Pascal: A Generic Body's Typed
    /// Constants Per Instance, as dcc64", its probes: 8, 8, 24 in TBox&lt;Integer&gt;; 48, 32, 96 in a TBox of a record of three
    /// Int64s). Null where it has none.
    /// </summary>
    internal int? SizeAt(TypeSymbol type, Dictionary<TypeSymbol, TypeSymbol> map) => InstanceCopy(type, map, 0) is { } copy ? copy.Size : Substitute(type, map)?.Size;

    /// <summary>
    /// A static array's or a record's type of its own name made of type parameters (SizeAt), copied with the arguments in place of
    /// the parameters, its element's and its fields' types of their own names made so copied too; null for any other type.
    /// </summary>
    TypeSymbol? InstanceCopy(TypeSymbol type, Dictionary<TypeSymbol, TypeSymbol> map, int depth)
    {
        if (depth > 16 || type.Name.Length == 0 || type.TypeKind is not (TypeKind.Array or TypeKind.Record) || type.TypeParameters.Count > 0
            || type.GenericDefinition is not null || !OwnNameMadeOfParameters(type))
            return null;
        TypeSymbol? Part(TypeSymbol? part) => part is null ? null : InstanceCopy(part, map, depth + 1) ?? Substitute(part, map);
        var copy = new TypeSymbol(type.Name, type.TypeKind, type.Declaration)
        {
            Container = type.Container, Settings = type.Settings, IsPacked = type.IsPacked, DeclaredAlignment = type.DeclaredAlignment, IsObject = type.IsObject,
        };
        if (type.TypeKind == TypeKind.Array)
        {
            copy.ElementType = Part(type.ElementType);
            foreach (var index in type.IndexTypes) copy.IndexTypes.Add(Substitute(index, map)!);
            return copy;
        }
        // A record's fields, its variant part's of them, each of the instance's types.
        var clones = new Dictionary<Symbol, Symbol>(ReferenceEqualityComparer.Instance);
        FieldSymbol Field(FieldSymbol field)
        {
            if (clones.TryGetValue(field, out var known)) return (FieldSymbol)known;
            var made = new FieldSymbol(field.Name, field.Declaration)
            {
                Type = Part(field.Type), IsClassVar = field.IsClassVar, Container = copy, Visibility = field.Visibility, Original = field.Original ?? field,
            };
            clones[field] = made;
            return made;
        }
        foreach (var field in type.Fields) copy.Fields.Add(Field(field));
        void Variants(VariantPart part)
        {
            if (part.Tag is { } tag) Field(tag);
            foreach (var variant in part.Variants)
            {
                foreach (var field in variant.Fields) Field(field);
                if (variant.VariantPart is { } inner) Variants(inner);
            }
        }
        if (type.VariantPart is { } variantPart)
        {
            Variants(variantPart);
            copy.VariantPart = CloneVariantPart(variantPart, clones);
        }
        return copy;
    }

    /// <summary>
    /// Whether an anonymous class reference or pointer is of a generic definition named inside itself, whose parameters the
    /// map replaces: Self of a class method of a TBox&lt;T&gt;, of class of TBox&lt;T&gt;, which an instance's body takes as
    /// the instance's (class of TBox&lt;string&gt;), so that the lowering lays out the instance and not the definition, whose
    /// field of T it cannot (TO-DO-PAS "Native Pascal: A Generic Class's Self Given to a TClass Parameter in Its Class Method").
    /// So is an anonymous dynamic or static array of one, of a generic type's instance given one (array of TBox&lt;T&gt;, array of
    /// TList&lt;TBox&lt;T&gt;&gt; in TBox&lt;T&gt;'s method), or of such an anonymous type, which an instance's body takes as an
    /// array of the instance's (TO-DO-PAS "Native Pascal: Generic Classes as Templates, What Step 1's Rest Left: Another
    /// Enumerator, Its Own Class Held in Another Type, a Held Class's Value Compared, Cast or Passed by var").
    /// </summary>
    static bool ReferencesDefinitionIn(TypeSymbol type, Dictionary<TypeSymbol, TypeSymbol> map) =>
        type.TypeKind is TypeKind.ClassReference or TypeKind.Pointer or TypeKind.DynamicArray or TypeKind.Array && type.ElementType is { } element
            && DefinitionIn(element, map, 0);

    /// <summary>
    /// Whether a type is a generic definition named inside itself whose parameters the map replaces (ReferencesDefinitionIn), a
    /// named type nested in one, a generic type's instance given one as a type argument, or an anonymous type of one.
    /// </summary>
    static bool DefinitionIn(TypeSymbol type, Dictionary<TypeSymbol, TypeSymbol> map, int depth)
    {
        if (depth > 16) return false;
        if (type.GenericDefinition is not null) return type.TypeArguments.Any(argument => DefinitionIn(argument, map, depth + 1));
        if (type.Name.Length > 0) return ParametersOf(type) is { Count: > 0 } parameters && parameters.Any(map.ContainsKey);
        return ReferencesDefinitionIn(type, map);
    }

    /// <summary>The copies Substitute made of anonymous types made of type parameters, by the type each copies and their parts (PartsOf).</summary>
    readonly Dictionary<GenericKey, TypeSymbol> substitutedCopies = [];

    /// <summary>The types an anonymous type is made of: a static array's index types, an element or target, a signature's parameters' and result's.</summary>
    static IEnumerable<TypeSymbol> PartsOf(TypeSymbol type)
    {
        foreach (var index in type.IndexTypes) yield return index;
        if (type.ElementType is { } element) yield return element;
        if (type.Signature is not { } signature) yield break;
        foreach (var parameter in signature.Parameters)
            if (parameter.Type is { } parameterType) yield return parameterType;
        if (signature.ReturnType is { } result) yield return result;
    }

    /// <summary>Whether an anonymous type is made of a type parameter (an array's element, a pointer's target, a signature's types).</summary>
    static bool NamesParameters(TypeSymbol? type, int depth)
    {
        if (type is null || depth > 16) return false;
        if (type.TypeKind == TypeKind.TypeParameter || type.GenericDefinition is not null && type.TypeArguments.Any(a => NamesParameters(a, depth + 1))) return true;
        if (type.Name.Length > 0) return false;
        return NamesParameters(type.ElementType, depth + 1) || type.IndexTypes.Any(i => NamesParameters(i, depth + 1))
            || type.Signature is { } signature && (NamesParameters(signature.ReturnType, depth + 1) || signature.Parameters.Any(p => NamesParameters(p.Type, depth + 1)));
    }

    /// <summary>
    /// Each type argument against its parameter's constraints: a class (E2511), a value type (E2512), a constructor (E2513),
    /// an interface (E2514), a class or its descendant (E2515), reported where at gives the argument's place; whether they
    /// meet them all. A type parameter as an argument satisfies what its own constraints promise. A constructor constraint
    /// refuses only a record and an interface, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2010 for a Generic Routine
    /// Whose Inferred Type Arguments Break Its Constraints", its probes: TBoxC&lt;Integer&gt;, TBoxC&lt;string&gt;, of a
    /// pointer, an enumeration, a set, an array, a procedural type, a Variant or a class reference taken; a class without a
    /// constructor Create of no parameters too). An interface constraint is
    /// met by a class that implements the interface, the interface itself, and an interface that descends from it, one or
    /// several levels down, with a GUID or without, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: An Interface Type
    /// Argument Descending From an Interface Constraint"; TBox&lt;IMid&gt; of TBox&lt;T: IBase&gt;, IMid = interface(IBase)).
    /// </summary>
    bool CheckConstraints(IReadOnlyList<TypeSymbol> parameters, IReadOnlyList<TypeSymbol> arguments, IReadOnlyList<SyntaxNode>? at)
    {
        bool met = true;
        for (int i = 0; i < parameters.Count && i < arguments.Count; i++)
        {
            var parameter = parameters[i];
            var argument = arguments[i];
            var where = at is not null && i < at.Count ? at[i] : null;
            bool isClass = argument.TypeKind == TypeKind.Class || argument.TypeKind == TypeKind.TypeParameter && (argument.Constraints.HasFlag(TypeConstraints.Class) || argument.BaseType is not null);
            if (parameter.Constraints.HasFlag(TypeConstraints.Class) && !isClass)
                met = Unmet(where, (s, t) => BindingErrors.MustBeClassType(s, t, parameter.Name));
            if (parameter.Constraints.HasFlag(TypeConstraints.Record) && !IsValueType(argument))
                met = Unmet(where, (s, t) => BindingErrors.MustBeValueType(s, t, parameter.Name));
            if (parameter.Constraints.HasFlag(TypeConstraints.Constructor) && (argument.TypeKind == TypeKind.TypeParameter
                ? !isClass && !argument.Constraints.HasFlag(TypeConstraints.Constructor)
                : TypeRelations.Root(argument).TypeKind is TypeKind.Record or TypeKind.Interface))
                met = Unmet(where, (s, t) => BindingErrors.MustHaveConstructor(s, t, parameter.Name));
            if (parameter.BaseType is { } baseClass && argument.TypeKind != TypeKind.TypeParameter && !TypeRelations.DescendsFrom(argument, baseClass))
                met = Unmet(where, (s, t) => BindingErrors.NotCompatibleWithConstraint(s, t, parameter.Name, TypeRelations.DisplayName(baseClass)));
            foreach (var required in parameter.Interfaces)
                if (argument.TypeKind != TypeKind.TypeParameter && !ReferenceEquals(argument, TypeRelations.Root(required)) && !TypeRelations.Implements(argument, required)
                    && !(TypeRelations.Root(argument) is { TypeKind: TypeKind.Interface } descendant && TypeRelations.DescendsFrom(descendant, TypeRelations.Root(required))))
                    met = Unmet(where, (s, t) => BindingErrors.MustSupportInterface(s, t, parameter.Name, TypeRelations.DisplayName(required)));
        }
        return met;
    }

    /// <summary>A constraint a type argument does not meet, reported where its place is given: false.</summary>
    bool Unmet(SyntaxNode? where, Func<SourceText, TextSpan, AsterDiagnostic> make)
    {
        if (where is not null) Report(where, make);
        return false;
    }

    /// <summary>A type a record constraint takes: an ordinal, a real, a record, a set, a static array, a pointer; not a string, an array of variable length, a class or an interface.</summary>
    static bool IsValueType(TypeSymbol type) => type.TypeKind == TypeKind.TypeParameter
        ? type.Constraints.HasFlag(TypeConstraints.Record)
        : TypeRelations.Root(type).TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration
            or TypeKind.Subrange or TypeKind.Record or TypeKind.Set or TypeKind.Array or TypeKind.Pointer;

    /// <summary>
    /// A type parameter's constraints from its declaration: class, record, constructor, a class type (its BaseType), interfaces.
    /// A type that is neither an interface nor a class a type can derive from is E2510, the parameter left without it, as
    /// dcc64 37.0 reports it and checks the generic body after (TO-DO-PAS "Native Pascal: Values Given to a Type Parameter in a
    /// Generic Body, as dcc64", its probes): TObject, a sealed class, a class reference, a record, an enumeration, Integer.
    /// </summary>
    void BindConstraints(TypeSymbol parameter, TypeParameterSyntax syntax, Scope scope)
    {
        foreach (var constraint in syntax.Constraints)
        {
            if (constraint.Type is { } constraintType)
            {
                var resolved = ResolveType(constraintType, scope);
                var root = TypeRelations.Root(resolved);
                if (root.TypeKind == TypeKind.Class && !IsSystemType(root, "TObject") && !root.IsSealed) parameter.BaseType = resolved;
                else if (root.TypeKind == TypeKind.Interface) parameter.Interfaces.Add(resolved);
                else if (root.TypeKind is not (TypeKind.Error or TypeKind.TypeParameter))
                    Report(constraintType, (s, t) => BindingErrors.InvalidConstraint(s, t, TypeRelations.DisplayName(resolved)));
                continue;
            }
            switch (constraint.Keyword?.Kind)
            {
                case SyntaxKind.ClassKeyword: parameter.Constraints |= TypeConstraints.Class; break;
                case SyntaxKind.RecordKeyword: parameter.Constraints |= TypeConstraints.Record; break;
                case SyntaxKind.ConstructorKeyword: parameter.Constraints |= TypeConstraints.Constructor; break;
            }
        }
    }
}
