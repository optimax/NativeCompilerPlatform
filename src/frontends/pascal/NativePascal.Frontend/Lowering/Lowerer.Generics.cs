// Generic types' and routines' instances (TO-DO-PAS "Native Pascal: Generics"), specialized in the frontend. A constructed
// type (TList<Integer>) is lowered as any class, record or interface is, from its members, which the binder made with the
// type arguments in place of the parameters (Binder.Generics.cs). An instance's method, and a generic routine's instance,
// is lowered from its definition's body as the binder bound it once, with the instance's substitution in force: each
// type the lowering asks of the body has the arguments in place of the parameters (T is Integer, array of T an array of
// Integer, TNode<T> TNode<Integer>), and each symbol is the instance's own: the definition's members the instance's, a
// generic routine's instance for T the one for the argument, the body's parameters the instance's, its locals, Result,
// Self and nested routines copies with the arguments' types, made when first named. Names are resolved once, at the
// definition, against the parameters' constraints, as DCC resolves them; SizeOf and Default of a type parameter are the
// argument's. Native Pascal's generic virtual and interface methods (Native-Pascal-Dialect.md, section 3, item 3; TO-DO-PAS
// "Native Pascal: Generic Virtual and Interface Methods"): a generic virtual method's instance is a virtual function of its
// own, overriding the instance of the method it overrides for the same type arguments, and every class the program
// lowers has its overrides instantiated for each instance's arguments, so that a call through an ancestor finds the
// object's class's; a generic interface method's instance is a method of its interface of its own, which every class
// implementing the interface implements by its generic method's instance for the same arguments. The interfaces' and
// classes' definitions take those methods when every function is lowered (FinishGenericMethods).
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// An instance's substitution: its type parameters' arguments, the body's symbols' copies made so far, and the unit whose
    /// instances those the body names are chosen among (InstancesUnitOf).
    /// </summary>
    sealed class Specialization(Dictionary<TypeSymbol, TypeSymbol> map, UnitSymbol? unit)
    {
        public Dictionary<TypeSymbol, TypeSymbol> Map { get; } = map;
        public Dictionary<Symbol, Symbol> Symbols { get; } = new(ReferenceEqualityComparer.Instance);
        public UnitSymbol? Unit { get; } = unit;
    }

    /// <summary>
    /// The unit an instance's body is specialized for: the last unit or program to name the instance, or the generic type's
    /// instance it is a method of (PascalCompilation.InstanceUnits), as dcc64's linker keeps the last unit's copy of an
    /// instance's code, whose instances are that unit's (Binder.SharedInstance; TO-DO-PAS "Native Pascal: Anonymous Array
    /// Instances Apart Between Units in a Build From Sources"); else the routine's own unit.
    /// </summary>
    UnitSymbol? InstancesUnitOf(RoutineSymbol routine)
    {
        if (compilation.InstanceUnits.TryGetValue(routine, out var unit)) return unit;
        for (Symbol? container = routine.Container; container is TypeSymbol type; container = type.Container)
            if (compilation.InstanceUnits.TryGetValue(type, out unit)) return unit;
        return routine.Unit;
    }

    /// <summary>The substitution of the routine being lowered; null outside an instance's body.</summary>
    Specialization? specialization;
    readonly Dictionary<RoutineSymbol, Specialization> specializations = new(ReferenceEqualityComparer.Instance);

    /// <summary>The generic virtual methods' instances so far: the method each overrides first, and their type arguments.</summary>
    readonly List<(RoutineSymbol Root, List<TypeSymbol> Arguments, UnitSymbol? Unit)> genericVirtuals = [];
    /// <summary>The generic interface methods' instances so far, and the methods each interface and class takes at the end.</summary>
    readonly List<RoutineSymbol> genericInterfaceMethods = [];
    readonly Dictionary<string, List<string>> lateInterfaceMethods = new(StringComparer.Ordinal);
    readonly Dictionary<string, List<Implementation>> lateImplementations = new(StringComparer.Ordinal);

    /// <summary>
    /// A routine lowered with its substitution in force, if it is an instance's (or a routine nested in one), the instances it
    /// names made in the instance's body (loweredInstance; Lowerer.ClassConstructors.cs' MadeInBody); its function, or its
    /// expanded copy (expansion; Lowerer.InlineCalls.cs' ExpansionOf).
    /// </summary>
    void LowerRoutine(RoutineSymbol routine, bool expansion)
    {
        var outerInstance = loweredInstance;
        loweredInstance = null;
        try
        {
            // A generic routine lowered once as a template (Lowerer.Templates.cs).
            if (IsTemplate(routine))
            {
                LowerTemplate(routine);
                return;
            }
            loweredInstance = BodyInstance(routine);
            // A generic virtual method's instance: each lowered class's override for its arguments too.
            if (routine.TypeArguments.Count > 0 && IsVirtualMethod(routine)) GenericVirtual(routine);
            var outer = specialization;
            specialization = SpecializationOf(routine);
            try
            {
                LowerFunction(routine, expansion);
            }
            finally
            {
                specialization = outer;
            }
        }
        finally
        {
            loweredInstance = outerInstance;
        }
    }

    /// <summary>
    /// A routine's substitution: a constructed type's method's, its type's parameters' arguments; a generic routine's
    /// instance's, its own too. The definition's routine stands for the instance, which takes its body and its locals.
    /// </summary>
    Specialization? SpecializationOf(RoutineSymbol routine)
    {
        if (specializations.TryGetValue(routine, out var known)) return known;
        if (routine.Original is not RoutineSymbol original) return null;
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        // A generic method's implementation names its type parameters again, its own.
        for (int i = 0; i < routine.TypeArguments.Count && i < original.TypeParameters.Count; i++) map[original.TypeParameters[i]] = routine.TypeArguments[i];
        for (int i = 0; i < routine.TypeArguments.Count && i < original.BodyRoutine.TypeParameters.Count; i++) map[original.BodyRoutine.TypeParameters[i]] = routine.TypeArguments[i];
        for (Symbol? container = routine.Container; container is TypeSymbol type; container = type.Container)
            if (type.GenericDefinition is { } definition)
                for (int i = 0; i < type.TypeArguments.Count && i < definition.TypeParameters.Count; i++) map[definition.TypeParameters[i]] = type.TypeArguments[i];
        if (map.Count == 0) return null;
        var made = new Specialization(map, InstancesUnitOf(routine));
        specializations[routine] = made;
        made.Symbols[original.BodyRoutine] = routine;
        routine.Implementation ??= original.Implementation;
        var outer = specialization;
        specialization = made;
        try
        {
            routine.Locals ??= SpecializedLocals(original.BodyRoutine);
        }
        finally
        {
            specialization = outer;
        }
        return made;
    }

    /// <summary>A body's locals, each the instance's copy, in their order.</summary>
    SymbolTable? SpecializedLocals(RoutineSymbol body)
    {
        if (body.Locals is not { } locals) return null;
        var table = new SymbolTable();
        foreach (var symbol in locals.Symbols) table.Add(symbol.Name, Specialize(symbol)!);
        return table;
    }

    /// <summary>A type with the substitution's arguments in place of its parameters; itself outside an instance's body.</summary>
    TypeSymbol? Substitute(TypeSymbol? type) =>
        specialization is { } made && type is not null && compilation.Specializer is { } binder ? binder.InstancesIn(made.Unit, () => binder.Substitute(type, made.Map)) : type;

    /// <summary>
    /// A true constant each instance of a generic type's body gives (Binder.ByInstance), named through one of the type's
    /// instances (TBox&lt;Integer&gt;.RC, B.RC of a TBox&lt;Integer&gt;): its expression lowered with that instance's substitution,
    /// as dcc64 37.0 gives each instance's (40 and 80 for RC = SizeOf(T) * 10 of TBox&lt;Integer&gt; and TBox&lt;string&gt;;
    /// TO-DO-PAS "Native Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as dcc64", its probes). Null where it is
    /// named otherwise: in the body, whose own substitution or template is in force.
    /// </summary>
    Expr? InstanceConstant(ExpressionSyntax name, ConstantSymbol constant)
    {
        if (name is not MemberAccessExpressionSyntax access || constant.Container is not TypeSymbol definition || constant.ValueSyntax is not { } value
            || constant.Type is not { } type)
            return null;
        if (Substitute(SymbolOf(access.Expression) as TypeSymbol ?? TypeOf(access.Expression)) is not { } through) return null;
        var instance = TypeRelations.Root(through);
        if (instance.GenericDefinition != definition) return null;
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < instance.TypeArguments.Count && i < definition.TypeParameters.Count; i++) map[definition.TypeParameters[i]] = instance.TypeArguments[i];
        var outer = specialization;
        specialization = new Specialization(map, outer?.Unit ?? (current.Routine is { } routine ? InstancesUnitOf(routine) : null));
        try
        {
            return ByInstanceValue(value, type);
        }
        finally
        {
            specialization = outer;
        }
    }

    /// <summary>How deep the lowering is in true constants' expressions that each instance of a generic body gives (ByInstanceValue).</summary>
    int byInstanceValues;

    /// <summary>
    /// The expression of a true constant each instance of a generic body gives (Binder.ByInstance), lowered where the constant is
    /// named, in the body or through an instance (InstanceConstant): its integer div and mod by a divisor the instance makes 0
    /// give 0, as dcc64 37.0 folds them (Lowerer.Operators.cs, LowerBinary).
    /// </summary>
    Expr ByInstanceValue(ExpressionSyntax value, TypeSymbol type)
    {
        byInstanceValues++;
        try
        {
            return LowerTo(value, type);
        }
        finally
        {
            byInstanceValues--;
        }
    }

    /// <summary>Whether an expression of an instance's body is of a type parameter as the definition's body was bound: a T, whatever T's argument.</summary>
    bool OfTypeParameter(ExpressionSyntax expression) =>
        specialization is not null && compilation.GetType(expression) is { } bound && TypeRelations.Root(bound).TypeKind == TypeKind.TypeParameter;

    /// <summary>The symbol a body's name refers to, the instance's own in an instance's body.</summary>
    Symbol? SymbolAt(SyntaxNode node) => Specialize(compilation.GetSymbol(node));

    /// <summary>The operator a body's operation calls, the instance's own in an instance's body.</summary>
    RoutineSymbol? OperatorAt(SyntaxNode node) => Specialize(compilation.GetOperator(node)) as RoutineSymbol;

    /// <summary>
    /// A symbol in an instance's body: a type substituted; the definition's member the instance's; a generic routine's
    /// instance for parameters the one for their arguments; a parameter, local or nested routine of the body a copy with
    /// the arguments' types, made once. Any other symbol is itself.
    /// </summary>
    Symbol? Specialize(Symbol? symbol)
    {
        if (symbol is null || specialization is not { } made || compilation.Specializer is not { } binder) return symbol;
        if (symbol is TypeSymbol type) return Substitute(type);
        if (made.Symbols.TryGetValue(symbol, out var known)) return known;
        Symbol result = symbol;
        switch (symbol)
        {
            case ParameterSymbol parameter when parameter.Container is RoutineSymbol owner && Specialize(owner) is RoutineSymbol mapped && mapped != owner:
                int index = owner.Parameters.IndexOf(parameter);
                if (index >= 0 && index < mapped.Parameters.Count) result = mapped.Parameters[index];
                break;
            case VariableSymbol variable when variable.Container is RoutineSymbol owner && Specialize(owner) is RoutineSymbol mapped && mapped != owner:
                result = new VariableSymbol(variable.Name, variable.VariableKind, variable.Declaration)
                {
                    Container = mapped, Type = Substitute(variable.Type), IsInline = variable.IsInline, Original = variable, Visibility = variable.Visibility,
                    // An absolute local's: over the copy of what it overlays (Lowerer.Absolute.cs).
                    Overlays = Specialize(variable.Overlays),
                };
                break;
            case RoutineSymbol routine:
                result = SpecializeRoutine(routine, binder, made);
                break;
            // A typed constant of the body: a copy of its own, the instance's global, set to the instance's value (Lowerer.
            // GenericTypedConstants.cs).
            case ConstantSymbol { IsTyped: true } typed when typed.Container is RoutineSymbol owner && Specialize(owner) is RoutineSymbol mapped && mapped != owner:
                result = InstanceTypedConstant(typed, mapped, made);
                break;
            case FieldSymbol or PropertySymbol or ConstantSymbol { IsTyped: true } when symbol.Container is TypeSymbol owner && Substitute(owner) is { } instance && instance != owner:
                result = MemberOf(instance, symbol) ?? symbol;
                break;
        }
        made.Symbols[symbol] = result;
        return result;
    }

    /// <summary>A routine in an instance's body: the instance's member, the generic routine's instance for the arguments, or a nested routine's copy.</summary>
    RoutineSymbol SpecializeRoutine(RoutineSymbol routine, Binding.Binder binder, Specialization made)
    {
        var result = routine;
        if (routine.Container is TypeSymbol owner && Substitute(owner) is { } instance && instance != owner)
            result = MemberOf(instance, routine) as RoutineSymbol ?? routine;
        if (routine.TypeArguments.Count > 0)
        {
            var arguments = routine.TypeArguments.Select(argument => Substitute(argument)!).ToList();
            bool changed = result != routine || !arguments.Zip(routine.TypeArguments).All(pair => ReferenceEquals(pair.First, pair.Second));
            // The instance's member is the generic method itself, its own instance made for the arguments.
            var generic = result != routine ? result : routine.Original as RoutineSymbol;
            if (changed && generic is not null && generic.TypeParameters.Count == arguments.Count)
                return binder.InstancesIn(made.Unit, () => binder.Instantiate(generic, arguments, null));
            return result;
        }
        if (result != routine) return result;
        // A routine nested in the body: a copy of its own, lowered with the same substitution.
        if (routine.Container is RoutineSymbol outer && Specialize(outer) is RoutineSymbol mappedOuter && mappedOuter != outer)
        {
            var copy = binder.InstancesIn(made.Unit, () => binder.CloneRoutine(routine, mappedOuter, made.Map));
            copy.Implementation ??= routine.Implementation;
            made.Symbols[routine] = copy;
            made.Symbols[routine.BodyRoutine] = copy;
            specializations[copy] = made;
            var previous = specialization;
            specialization = made;
            try
            {
                copy.Locals ??= SpecializedLocals(routine.BodyRoutine);
            }
            finally
            {
                specialization = previous;
            }
            return copy;
        }
        return routine;
    }

    /// <summary>The generic method an instance is of: its type's member (a constructed type's copy), or the generic routine.</summary>
    static RoutineSymbol? GenericOf(RoutineSymbol instance)
    {
        if (instance.Original is not RoutineSymbol original) return null;
        if (instance.Container is TypeSymbol owner)
            foreach (var member in owner.Members?.Find(instance.Name) ?? [])
                if (member is RoutineSymbol { Arity: > 0 } generic && ReferenceEquals(generic.Original ?? generic, original)) return generic;
        return original;
    }

    /// <summary>The virtual method a method overrides, a generic method's instance's the overridden method's instance for its arguments.</summary>
    RoutineSymbol? OverriddenOf(RoutineSymbol method)
    {
        if (method.TypeArguments.Count == 0 || GenericOf(method) is not { } generic) return Overridden(method);
        return Overridden(generic) is { } overridden && compilation.Specializer is { } binder
            ? binder.InstancesIn(InstancesUnitOf(method), () => binder.Instantiate(overridden, method.TypeArguments, null)) : null;
    }

    /// <summary>The method a virtual method overrides first: itself where it overrides none.</summary>
    static RoutineSymbol RootOf(RoutineSymbol method)
    {
        for (int guard = 0; guard < 256 && Overridden(method) is { } overridden; guard++) method = overridden;
        return method;
    }

    /// <summary>A generic virtual method's instance: its arguments recorded, and each lowered class's override instantiated for them.</summary>
    void GenericVirtual(RoutineSymbol instance)
    {
        if (GenericOf(instance) is not { } generic) return;
        var root = RootOf(generic);
        if (genericVirtuals.Any(known => known.Root == root && known.Arguments.SequenceEqual(instance.TypeArguments))) return;
        var unit = InstancesUnitOf(instance);
        genericVirtuals.Add((root, [.. instance.TypeArguments], unit));
        foreach (var lowered in classNames.Keys.ToList()) InstantiateOverrides(lowered, root, instance.TypeArguments, unit);
    }

    /// <summary>A class's generic virtual methods that override a root, instantiated for its arguments, taken by the unit of the instance that gave them.</summary>
    void InstantiateOverrides(TypeSymbol type, RoutineSymbol root, List<TypeSymbol> arguments, UnitSymbol? unit)
    {
        if (compilation.Specializer is not { } binder || type.TypeParameters.Count > 0 && type.GenericDefinition is null) return;
        foreach (var symbol in type.Members?.Symbols ?? [])
            if (symbol is RoutineSymbol { Arity: > 0 } method && method.Arity == arguments.Count && IsVirtualMethod(method) && RootOf(method) == root)
                FunctionOf(binder.InstancesIn(unit, () => binder.Instantiate(method, arguments, null)));
    }

    /// <summary>A class just lowered: its overrides and its interfaces' generic methods for the instances so far.</summary>
    void LowerGenericMethods(TypeSymbol type)
    {
        foreach (var (root, arguments, unit) in genericVirtuals.ToList()) InstantiateOverrides(type, root, arguments, unit);
        foreach (var instance in genericInterfaceMethods.ToList()) ImplementGenericMethod(type, instance);
        foreach (var def in emittedGenericInterfaceMethods.ToList()) ImplementGenericInterfaceMethodTemplate(type, def);
    }

    /// <summary>A generic interface method's instance: a method of its interface, which each lowered class implementing it implements.</summary>
    void GenericInterfaceMethod(RoutineSymbol instance, string interfaceName)
    {
        var name = InterfaceMethod(instance, interfaceName);
        if (!lateInterfaceMethods.TryGetValue(interfaceName, out var methods)) lateInterfaceMethods[interfaceName] = methods = [];
        methods.Add(name);
        genericInterfaceMethods.Add(instance);
        foreach (var lowered in classNames.Keys.ToList()) ImplementGenericMethod(lowered, instance);
    }

    /// <summary>
    /// A class's implementation of a generic interface method's instance, where it implements the interface: the generic
    /// method of the name and parameters from the nearest class that lists it (or an interface descending from it) up,
    /// instantiated for the instance's arguments.
    /// </summary>
    void ImplementGenericMethod(TypeSymbol type, RoutineSymbol instance)
    {
        if (InterfaceOwner(instance) is not { } owner || GenericOf(instance) is not { } generic || compilation.Specializer is not { } binder) return;
        var declaring = TypeRelations.Root(owner);
        if (!classNames.TryGetValue(type, out var className)) return;
        for (var lister = type; lister is not null; lister = lister.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
            foreach (var listed in lister.Interfaces.Select(TypeRelations.Root))
            {
                if (!Descends(listed, declaring)) continue;
                if (DelegationsOf(lister, lister.Declaration).Any(delegation => delegation.Interface == listed))
                    Refuse(lister.Declaration, "a generic method of an interface delegated to a property");
                else if (ImplementingMethod(lister, listed, declaring, generic) is { Arity: > 0 } implementing)
                {
                    string function;
                    if (type.TypeParameters.Count > 0 && type.GenericDefinition is null && IsTemplate(OriginalOf(implementing)))
                    {
                        var implDef = OriginalOf(implementing);
                        var methodName = functionNames[instance];
                        var thunkName = "$intf." + className + "." + FunctionOf(implDef) + "." + methodName;
                        if (thunkNames.Add(thunkName))
                        {
                            var callArgs = OwnTypeArguments(type).AddRange(TypeArgumentsOf(instance, instance.Declaration));
                            thunks.Add(new InterfaceThunk(thunkName, className, FunctionOf(implDef), IsVirtualMethod(implDef), methodName, methodName, [], [], callArgs));
                        }
                        function = thunkName;
                    }
                    else
                    {
                        var made = binder.InstancesIn(InstancesUnitOf(instance), () => binder.Instantiate(implementing, instance.TypeArguments, null));
                        function = ImplementingFunction(made, instance);
                    }
                    if (!lateImplementations.TryGetValue(className, out var implementations)) lateImplementations[className] = implementations = [];
                    implementations.Add(new Implementation(functionNames[instance], function));
                }
                else Refuse(lister.Declaration, $"{lister.Name} without an implementation of {declaring.Name}.{instance.Name}");
                return;
            }

        static bool Descends(TypeSymbol listed, TypeSymbol declaring)
        {
            for (TypeSymbol? current = listed; current is not null; current = current.BaseType is { } parent ? TypeRelations.Root(parent) : null)
                if (current == declaring) return true;
            return false;
        }
    }

    /// <summary>The interfaces' and classes' definitions with the generic methods' instances, once every function is lowered.</summary>
    void FinishGenericMethods()
    {
        for (int i = 0; i < interfaceDefs.Count; i++)
            if (lateInterfaceMethods.TryGetValue(interfaceDefs[i].Name, out var methods))
                interfaceDefs[i] = interfaceDefs[i] with { Methods = interfaceDefs[i].Methods.AddRange(methods) };
        for (int i = 0; i < classes.Count; i++)
            if (lateImplementations.TryGetValue(classes[i].Name, out var implementations))
                classes[i] = classes[i] with { Implementations = classes[i].Implementations.AddRange(implementations) };
    }

    /// <summary>An instance's member that stands for a definition's member (or for what that member stands for).</summary>
    static Symbol? MemberOf(TypeSymbol instance, Symbol member)
    {
        var original = member.Original ?? member;
        foreach (var candidate in instance.Members?.Find(member.Name) ?? [])
            if (ReferenceEquals(candidate.Original ?? candidate, original)) return candidate;
        return null;
    }

    /// <summary>
    /// SizeOf and Default of a type the binder could not decide, a type parameter's or one made of it, in an instance's
    /// body: HNIR's SizeOf and Default of the argument's lowered type, which a template's SizeOf(T) and Default(T) are and the
    /// platform's specialization makes of them at the argument (the generics draft's sections 12.7 and 12.11, item 5; TO-DO-PAS
    /// "Native Pascal: SizeOf, Default, IsManagedType and HasWeakRef of a Type Parameter"): its size, the platform's, which
    /// Pascal's sizes are (Symbols\TypeLayout.cs), and its default value (0, nil, '', a record of them). SizeOf of a generic
    /// record's definition in a template of its methods (SizeOf(TDuo&lt;T&gt;) and SizeOf(Self) in TDuo&lt;T&gt;'s), HNIR's SizeOf of
    /// its struct at its type parameters (Lowerer.RecordTemplates.cs' RecordTemplateInstance), which each instance the template
    /// is used for lays out as Delphi does (LaysOutNaturally); an instance's body has the instance's type, whose size is known
    /// (TO-DO-PAS "Native Pascal: SizeOf of a Generic Record's Instance at a Type Parameter in a Generic Body, as dcc64"). Null
    /// for the others.
    /// </summary>
    Expr? GenericIntrinsic(Intrinsic intrinsic, SyntaxNode call, ExpressionSyntax argument)
    {
        if (intrinsic is not (Intrinsic.SizeOf or Intrinsic.Default)) return null;
        // Default's type is its result's; SizeOf's its argument's, a type's or a value's.
        var type = intrinsic == Intrinsic.Default && call is ExpressionSyntax expression ? TypeOf(expression) : SymbolOf(argument) as TypeSymbol ?? TypeOf(argument);
        // SizeOf of a template's type parameter: HNIR's SizeOf of it; Default of one, HNIR's Default of it (Lowerer.Templates.cs).
        if (intrinsic == Intrinsic.SizeOf && TypeQueryOf(intrinsic, call, type) is { } ofParameter) return ofParameter;
        if (intrinsic == Intrinsic.Default && template is not null && type is { TypeKind: TypeKind.TypeParameter }) return new H.Default(Lower(type, call)) { Span = SpanOf(call) };
        if (type is null || type.TypeKind == TypeKind.TypeParameter) return null;
        // SizeOf of a reference's type made of a type parameter whose size the binder knows, which it takes as no constant, as
        // dcc64 37.0 does (Binder.FoldIntrinsic: PT = ^T declared in the body, TArray<T>, TProc<T>): that size, every instance's.
        if (intrinsic == Intrinsic.SizeOf && type.Size is { } known
            && TypeRelations.Root(type).TypeKind is TypeKind.Pointer or TypeKind.Procedural or TypeKind.ClassReference or TypeKind.DynamicArray)
            return Integral(known, HType.I32, call);
        // SizeOf of a static array's or a record's type of its own name declared in the body, made of a type parameter (AT = array[0..1]
        // of T, a record of a T field, an array of one), a value's too, in an instance's body: the instance's size, which the binder
        // values (Binder.Generics.cs' SizeAt), as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A Generic Body's Typed Constants Per
        // Instance, as dcc64").
        if (intrinsic == Intrinsic.SizeOf && type.Size is null && specialization is { } made && compilation.Specializer is { } binder
            && binder.InstancesIn(made.Unit, () => binder.SizeAt(type, made.Map)) is { } instanceSize)
            return Integral(instanceSize, HType.I32, call);
        if (intrinsic == Intrinsic.SizeOf)
            return type.Size is null && !(template is not null && RecordTemplateInstance(TypeRelations.Root(type), call) is not null)
                ? Refused(call, "SizeOf of the type " + TypeRelations.DisplayName(type)) : new H.SizeOf(Lower(type, call)) { Span = SpanOf(call) };
        return new H.Default(Lower(type, call)) { Span = SpanOf(call) };
    }
}
