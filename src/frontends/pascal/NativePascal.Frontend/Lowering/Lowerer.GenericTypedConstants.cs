// A generic body's typed constants, each instance's own (TO-DO-PAS "Native Pascal: A Generic Body's Typed Constants Per
// Instance, as dcc64"): dcc64 37.0 gives each instance of a generic type's method or of a generic method its own typed
// constants, a writable one's ({$J+}) value kept apart for each (11 12 11 12 of N := N + 1 called twice in each of two
// instances), one of a value each instance gives (TC: Integer = SizeOf(T), a record's field or an array's element of K =
// SizeOf(T); ConstantSymbol.ValuedByInstance) that instance's value. No new platform form (the generics draft,
// Documents/architecture/generics-v1-draft.md, sections 12.7 and 12.8):
//   - in an instance's body the frontend specializes, the constant is a copy of its own (InstanceTypedConstant), a global named
//     by the instance (Unit.TBox<System.Integer>.Count.N), set where the program starts ($init) as any typed constant is, a value
//     each instance gives lowered there with the instance's substitution (Lowerer.StaticArrays.cs' LowerInitializers);
//   - in a template, it is a generic global of the template's type parameters (Unit.TBox.Count.N<T>; TemplateTypedConstant),
//     named at them, a constant its Initial, any other value set by its generic initializer, a data initializer after $init that
//     the platform's pass lists for each instantiation of the global, as a template thunk's registration is (Lowerer.
//     RoutineAddresses.cs' TemplateThunks).
// Not matched: dcc64's internal error F2084 (L5248) on a typed constant in a generic method of a class that is not generic and on
// a writable long string in a generic body, which npas gives each instance as any other (the Language Reference's section 16,
// item 505).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The instances' copies of their bodies' typed constants (InstanceTypedConstant), with the substitution their values are lowered with.</summary>
    readonly Dictionary<ConstantSymbol, Specialization> instanceConstants = new(ReferenceEqualityComparer.Instance);

    /// <summary>The generic globals of templates' typed constants, by the constant (TemplateTypedConstant, TemplateTypeConstant).</summary>
    readonly Dictionary<ConstantSymbol, string> templateConstants = new(ReferenceEqualityComparer.Instance);
    /// <summary>How many generic type typed-constant initializers are currently being lowered (allows TypeQueryOf and TypeParameter lowering).</summary>
    int definingTypeConstants;

    /// <summary>
    /// A typed constant of a generic body in an instance's body the frontend specializes (Lowerer.Generics.cs' Specialize): a copy
    /// of its own, of the instance's routine, whose global is the instance's (GlobalOf, named by the instance), its value lowered
    /// with the instance's substitution where it is set (instanceConstants).
    /// </summary>
    ConstantSymbol InstanceTypedConstant(ConstantSymbol typed, RoutineSymbol mapped, Specialization made)
    {
        var copy = new ConstantSymbol(typed.Name, typed.Declaration)
        {
            Container = mapped, IsTyped = true, Type = Substitute(typed.Type), Value = typed.Value, ValueSyntax = typed.ValueSyntax,
            ValuedByInstance = typed.ValuedByInstance, Original = typed, Visibility = typed.Visibility,
        };
        instanceConstants[copy] = made;
        return copy;
    }

    /// <summary>The substitution a typed constant's value is lowered with: an instance's copy's (InstanceTypedConstant), or a generic type's instance's (TypeSpecializationOf); null for any other.</summary>
    Specialization? InstanceOfConstant(Symbol symbol) =>
        symbol is not ConstantSymbol constant ? null
        : instanceConstants.TryGetValue(constant, out var made) ? made
        : constant.Container is TypeSymbol owner ? TypeSpecializationOf(owner) : null;

    /// <summary>The substitution for a generic type's instance (and any enclosing generic types' instances), for lowering a typed constant declared directly in a generic type.</summary>
    Specialization? TypeSpecializationOf(TypeSymbol owner)
    {
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        UnitSymbol? unit = null;
        for (Symbol? container = owner; container is TypeSymbol type; container = type.Container)
        {
            if (unit is null && compilation.InstanceUnits.TryGetValue(type, out var taken)) unit = taken;
            if (type.GenericDefinition is { } definition)
                for (int i = 0; i < type.TypeArguments.Count && i < definition.TypeParameters.Count; i++)
                    map[definition.TypeParameters[i]] = type.TypeArguments[i];
        }
        return map.Count > 0 ? new Specialization(map, unit ?? owner.Unit) : null;
    }

    /// <summary>Whether a typed constant is declared in an open generic type (or in a type nested in one).</summary>
    static bool IsGenericTypeConstant(ConstantSymbol constant) =>
        constant.IsTyped && constant.Container is TypeSymbol owner && (Open(owner) || OfTypeParameters(owner) || DeclaredInGeneric(constant));

    /// <summary>
    /// Whether a typed constant declared in a generic class or record (or nested type in one) can be lowered as a generic global
    /// of its declaring type's template parameters (TemplateTypeConstant).
    /// </summary>
    bool IsTemplateTypeConstant(ConstantSymbol constant)
    {
        if (!constant.IsTyped || constant.Container is not TypeSymbol owner) return false;
        var declared = constant.Original as ConstantSymbol ?? constant;
        if (declared.Container is not TypeSymbol definition) return false;
        if (CanonicalDefinitionOf(definition) is not { } canonical || !ReferenceEquals(definition, canonical)) return false;
        bool isTemplateType = definition.TypeKind == TypeKind.Class ? ClassTemplateName(definition) is not null
            : definition.TypeKind == TypeKind.Record && RecordTemplateName(definition) is not null;
        if (!isTemplateType) return false;
        if (declared.Type is not { } type) return false;
        if (Open(type) && !ClosedAnonymousType(type) && type.TypeKind != TypeKind.TypeParameter && MadeElement(type) is null)
            return false;
        if (type.TypeKind == TypeKind.TypeParameter && !AllTypeParametersOf(definition).Contains(type)) return false;
        if (MadeElement(type) is { } elem && !AllTypeParametersOf(definition).Contains(elem)) return false;
        if (ReferenceEquals(owner, definition)) return true;
        if (CanonicalDefinitionOf(owner) != definition) return false;
        return definition.TypeKind == TypeKind.Class
            ? ClassTemplateInstance(ClassRoot(owner), null) is not null
            : RecordTemplateInstance(TypeRelations.Root(owner), null) is not null;
    }

    /// <summary>
    /// A generic type's typed constant's generic global reference at the type it is named on (TemplateTypeConstant), or null if
    /// the declaring type or instance is not a template.
    /// </summary>
    GlobalRef? TypeConstantTemplatePlace(ConstantSymbol constant, SyntaxNode at)
    {
        if (!constant.IsTyped || constant.Container is not TypeSymbol owner) return null;
        var declared = constant.Original as ConstantSymbol ?? constant;
        if (declared.Container is not TypeSymbol definition) return null;
        if (!IsTemplateTypeConstant(constant)) return null;
        ImmutableArray<HType>? arguments = definition.TypeKind == TypeKind.Class
            ? (ReferenceEquals(owner, definition) ? OwnTypeArguments(definition) : ClassTemplateInstance(ClassRoot(owner), at)?.TypeArguments)
            : (ReferenceEquals(owner, definition) ? RecordTypeArguments(definition, at) : RecordTemplateInstance(TypeRelations.Root(owner), at)?.TypeArguments);
        if (arguments is not { } args) return null;
        return new GlobalRef(TemplateTypeConstant(definition, declared, at)) { TypeArguments = args, Span = SpanOf(at) };
    }

    /// <summary>
    /// A generic type's typed constant's generic global, made when first named: Unit.TCls.Counter&lt;T&gt; of the type's
    /// template parameters (outer first, then own), with Initial or a generic $const.init. initializer.
    /// </summary>
    string TemplateTypeConstant(TypeSymbol definition, ConstantSymbol constant, SyntaxNode at)
    {
        if (templateConstants.TryGetValue(constant, out var known)) return known;
        var parameters = AllTypeParametersOf(definition);
        var name = ModuleName(constant, "<" + string.Join(",", parameters.Select(parameter => parameter.Name)) + ">");
        templateConstants[constant] = name;
        if (FromLibrary(definition) && definition.Unit!.Library!.Code.Globals.FirstOrDefault(g => g.Name == name) is { } libGlobal)
        {
            globals.Add(libGlobal);
            return name;
        }
        var typeParameters = ImmutableArray.CreateRange(parameters.Select(parameter => TypeParameterDefOf(parameter, parameter.Declaration ?? definition.Declaration)));
        ImmutableArray<HType> arguments = [.. typeParameters.Select(parameter => (HType)new TypeParameterType(parameter.Name))];
        var type = constant.Type;
        var outer = (current, template, specialization);
        (current, template, specialization) = (new FunctionContext(null), null, null);
        definingTypeConstants++;
        try
        {
            if (type is not null && !Open(type)) UseType(type, constant.Unit);
            var lowered = SlotType(constant, type, at);
            Const? initial = null;
            if (type is not null && !constant.ValuedByInstance && lowered is not (StructType or ArrayType or PointerType))
                initial = constant.Value switch
                {
                    SetValue set => ShapeOf(type) is { } shape ? SetConstant(set, shape, at) as Const : null,
                    { } value => ConstantOf(value, type, lowered, at) as Const,
                    null => null,
                };
            string? initializer = null;
            if (initial is null && type is not null && InitialSyntax(constant) is { } syntax)
            {
                initializer = "$const.init." + name;
                var into = ImmutableArray.CreateBuilder<Stmt>();
                Initialize(new GlobalRef(name) { TypeArguments = arguments }, type, syntax, into);
                functions.Add(new Function(initializer, FunctionKind.Static, null, [], HType.Void, [.. current.Locals], new H.Block(into.ToImmutable()))
                    { TypeParameters = typeParameters, NoInline = true });
                templateThunkInitializers.Add(initializer);
            }
            globals.Add(new Global(name, lowered) { Span = SpanOf(constant.Declaration), TypeParameters = typeParameters, Initial = initial, Initializer = initializer });
        }
        finally
        {
            definingTypeConstants--;
            (current, template, specialization) = outer;
        }
        return name;
    }

    /// <summary>
    /// A typed constant's place: its global (Lowerer.Context.cs' GlobalOf); in a template, one its body declares the template's
    /// generic global at the template's type parameters (TemplateTypedConstant); one a template generic type declares, that type's
    /// generic global (TypeConstantTemplatePlace); an inline one whose value is no constant expression, its local.
    /// </summary>
    Expr TypedConstantRef(ConstantSymbol constant, SyntaxNode at)
    {
        if (InlineConstantLocal(constant) is { } local) return Variable(local, at);
        if (template is { } definition && constant.IsTyped && constant.Container is RoutineSymbol owner && (owner == definition || owner == definition.BodyRoutine))
        {
            var arguments = ImmutableArray.CreateRange(TemplateParametersOf(definition).Select(parameter => (HType)new TypeParameterType(parameter.Name)));
            return new GlobalRef(TemplateTypedConstant(definition, constant, at)) { TypeArguments = arguments, Span = SpanOf(at) };
        }
        if (TypeConstantTemplatePlace(constant, at) is { } typeConst) return typeConst;
        return new GlobalRef(GlobalOf(constant, constant.Type, constant.Value, at));
    }

    /// <summary>
    /// A template's typed constant's generic global, made when first named: Unit.TBox.Count.N&lt;T&gt; of the template's type
    /// parameters, of the constant's type; its Initial the constant's value where that is a constant of the global's type, else
    /// its generic initializer ($const.init.&lt;its name&gt;) sets it, lowered as the template is (Lowerer.StaticArrays.cs'
    /// Initialize: a record field by field, an array element by element, a value each instance gives at the template's type
    /// parameters), a data initializer after $init, which the platform's pass lists for each instantiation of the global.
    /// </summary>
    string TemplateTypedConstant(RoutineSymbol definition, ConstantSymbol constant, SyntaxNode at)
    {
        if (templateConstants.TryGetValue(constant, out var known)) return known;
        var parameters = TemplateParametersOf(definition);
        var name = ModuleName(constant, "<" + string.Join(",", parameters.Select(parameter => parameter.Name)) + ">");
        templateConstants[constant] = name;
        if (FromLibrary(definition) && definition.Unit!.Library!.Code.Globals.FirstOrDefault(g => g.Name == name) is { } libGlobal)
        {
            globals.Add(libGlobal);
            return name;
        }
        var typeParameters = ImmutableArray.CreateRange(parameters.Select(parameter => TypeParameterDefOf(parameter, parameter.Declaration ?? definition.Declaration)));
        ImmutableArray<HType> arguments = [.. typeParameters.Select(parameter => (HType)new TypeParameterType(parameter.Name))];
        var type = constant.Type;
        UseType(type, constant.Unit);
        var lowered = SlotType(constant, type, at);
        Const? initial = null;
        if (type is not null && !constant.ValuedByInstance && lowered is not (StructType or ArrayType or PointerType))
            initial = constant.Value switch
            {
                SetValue set => ShapeOf(type) is { } shape ? SetConstant(set, shape, at) as Const : null,
                { } value => ConstantOf(value, type, lowered, at) as Const,
                null => null,
            };
        string? initializer = null;
        if (initial is null && type is not null && InitialSyntax(constant) is { } syntax)
        {
            initializer = "$const.init." + name;
            var into = ImmutableArray.CreateBuilder<Stmt>();
            var outer = (current, template, specialization);
            (current, template, specialization) = (new FunctionContext(null), definition, null);
            var context = current;
            try
            {
                Initialize(new GlobalRef(name) { TypeArguments = arguments }, type, syntax, into);
            }
            finally
            {
                (current, template, specialization) = outer;
            }
            functions.Add(new Function(initializer, FunctionKind.Static, null, [], HType.Void, [.. context.Locals], new H.Block(into.ToImmutable()))
                { TypeParameters = typeParameters, NoInline = true });
            templateThunkInitializers.Add(initializer);
        }
        globals.Add(new Global(name, lowered) { Span = SpanOf(constant.Declaration), TypeParameters = typeParameters, Initial = initial, Initializer = initializer });
        return name;
    }
}
