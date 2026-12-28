// A unit's declarations in its .nlib (TO-DO-PAS "Native Pascal: A Unit's .nlib Declarations of Format 3.0"; the platform's
// NlibDeclarations, format 3.0; Documents/architecture/nlib-v1-draft.md, section 4): what its interface declares, in the
// platform's terms, made of its symbols, each declaration's HNIR name its link to the code its lowering made. Its routines,
// variables and constants are a unit's (NlibTypeKind.Unit, named Unit in the unit's container, its dotted name); its classes,
// records, interfaces, enumerations and procedural types are types of the container, a nested one named after its outer
// one; System's ByteBool, WordBool and LongBool distinct types with their conversions (.nlib format 6.0). A member's type is
// the HNIR type of its code, an enumeration's and a wide Boolean's its EnumType, a pointer's target too; a parameter's passing
// is its function's (a const record Pascal passes by address is In); a constructor names its maker, and a class after its own
// constructors each it inherits, the declaring class's function with a maker of its own; a property its accessors, a field one as
// <type's HNIR name>.<field>, its index and whether it is published or its type's default; an interface its GUID, where it
// is declared with one (.nlib format 5.0); a member's class reference its class's handle, class(C), which C# takes as
// ClassRef<C> (Documents/architecture/object-model-v1-draft.md, section 6.3). What only Pascal can use (sets, static
// arrays, variant and packed records, a class reference type's own declaration, short and byte strings, variants, files,
// open arrays and array of const, untyped parameters, Currency, Comp and Real48, class methods with their class as Self,
// defaults the platform has no constant of) says so (NlibLanguageOnly), for another language's diagnostic.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// The declarations of a unit's interface, once its roots and what they reach are lowered: its types, then the unit of
    /// its routines, variables and constants. A constructor's maker is made here, which the lowering then finishes.
    /// </summary>
    ImmutableArray<NlibType> UnitDeclarations(UnitSymbol unit)
    {
        var at = (SyntaxNode)unit.Syntax!;
        var byName = functions.ToDictionary(function => function.Name, StringComparer.Ordinal);
        var types = ImmutableArray.CreateBuilder<NlibType>();
        var free = ImmutableArray.CreateBuilder<NlibMember>();
        foreach (var symbol in unit.Interface.Symbols)
            switch (symbol)
            {
                case RoutineSymbol routine:
                    if (RoutineMember(routine, null, byName, at) is { } member) free.Add(member);
                    break;
                case VariableSymbol variable when Variable(variable, at) is GlobalRef { Name: var global }:
                    free.Add(Typed(NlibMemberKind.Field, variable.Name, global, NlibModifiers.Static, variable.Type, at));
                    break;
                case ConstantSymbol { IsTyped: true } typed:
                    free.Add(Typed(NlibMemberKind.Field, typed.Name, GlobalOf(typed, typed.Type, typed.Value, at), NlibModifiers.Static | NlibModifiers.ReadOnly,
                        typed.Type, at));
                    break;
                // A resource string: its text, which a client may take, and its TResStringRec (Lowerer.ResourceStrings.cs).
                case ConstantSymbol { IsResourceString: true } resource:
                    free.Add(Typed(NlibMemberKind.Constant, resource.Name, ResourceRecord(resource, at), NlibModifiers.Static, resource.Type, at)
                        with { Value = resource.Value as string });
                    break;
                // A constant of the unit; an enumeration's members are its type's.
                case ConstantSymbol constant when constant.Container is UnitSymbol:
                    free.Add(ConstantMember(constant, at));
                    break;
                case TypeSymbol type when TypeRelations.Root(type) == type && type.Unit == unit:
                    DeclareType(type, unit, types, byName, at);
                    break;
            }
        types.Add(new NlibType(NlibTypeKind.Unit, unit.Name, "Unit", "", NlibModifiers.None) { Members = free.ToImmutable() });
        return types.ToImmutable();
    }

    /// <summary>A type of the unit's interface, and the types nested in it that are not private.</summary>
    void DeclareType(TypeSymbol type, UnitSymbol unit, ImmutableArray<NlibType>.Builder types, Dictionary<string, Function> byName, SyntaxNode at)
    {
        var name = PathOf(type);
        var declaredAt = type.Declaration ?? at;
        bool isGeneric = AllTypeParametersOf(type).Count > 0;
        var typeParams = DeclaredTypeParameters(type.TypeParameters, declaredAt);
        switch (type.TypeKind)
        {
            case TypeKind.Class:
            {
                if (isGeneric)
                {
                    if (ClassTemplateName(type) is not { } genClassName || !classDefinitions.TryGetValue(genClassName, out var genDef))
                    {
                        types.Add(new NlibType(NlibTypeKind.Class, unit.Name, name, "", type.IsSealed ? NlibModifiers.Sealed : NlibModifiers.None)
                        {
                            TypeParameters = typeParams,
                            Only = new NlibLanguageOnly(PascalFrontend.LanguageId, "a generic class that is not an HNIR template"),
                        });
                        break;
                    }
                    var genMembers = ImmutableArray.CreateBuilder<NlibMember>();
                    foreach (var field in genDef.Fields)
                        genMembers.Add(FieldMember(type, genClassName, field, declaredAt));
                    TypeMembers(type, genClassName, genMembers, byName, declaredAt);
                    DeclareInheritedConstructors(type, genMembers, genDef.Fields.Length, byName, declaredAt);
                    types.Add(new NlibType(NlibTypeKind.Class, unit.Name, name, genClassName, type.IsSealed ? NlibModifiers.Sealed : NlibModifiers.None)
                    {
                        TypeParameters = typeParams,
                        Base = genDef.Base is { } genBase ? new ClassType(genBase) { TypeArguments = genDef.BaseTypeArguments } : null,
                        Interfaces = [.. genDef.Interfaces.Select(i => (HType)new InterfaceType(i)), .. genDef.ConstructedInterfaces.Select(i => (HType)i)],
                        Members = genMembers.ToImmutable(),
                    });
                    break;
                }
                var className = ClassOf(type, declaredAt);
                var definition = classes.FirstOrDefault(c => c.Name == className);
                var members = ImmutableArray.CreateBuilder<NlibMember>();
                foreach (var field in definition?.Fields ?? [])
                    members.Add(FieldMember(type, className, field, declaredAt));
                TypeMembers(type, className, members, byName, declaredAt);
                DeclareInheritedConstructors(type, members, definition?.Fields.Length ?? 0, byName, declaredAt);
                // A class declared sealed is Sealed, from which another language derives no class (TO-DO-PAS "Native Pascal: A
                // Sealed Class Marked So in the Declarations, Both Ways"; ncs's view declares it a sealed class, CS0509).
                types.Add(new NlibType(NlibTypeKind.Class, unit.Name, name, className, type.IsSealed ? NlibModifiers.Sealed : NlibModifiers.None)
                {
                    Base = definition?.Base is { } baseClass ? new ClassType(baseClass) { TypeArguments = definition.BaseTypeArguments } : null,
                    Interfaces = [.. (definition?.Interfaces ?? []).Select(i => (HType)new InterfaceType(i)),
                        .. (definition?.ConstructedInterfaces ?? []).Select(i => (HType)i)],
                    Members = members.ToImmutable(),
                });
                break;
            }
            case TypeKind.Record:
            {
                if (isGeneric)
                {
                    if (RecordTemplateName(type) is not { } genStructName || !structs.TryGetValue(genStructName, out var genDef))
                    {
                        types.Add(new NlibType(NlibTypeKind.Struct, unit.Name, name, "", NlibModifiers.None)
                        {
                            TypeParameters = typeParams,
                            Only = new NlibLanguageOnly(PascalFrontend.LanguageId, "a generic record that is not an HNIR template"),
                        });
                        break;
                    }
                    var genMembers = ImmutableArray.CreateBuilder<NlibMember>();
                    foreach (var field in genDef.Fields)
                        genMembers.Add(FieldMember(type, genDef.Name, field, declaredAt));
                    TypeMembers(type, genDef.Name, genMembers, byName, declaredAt);
                    types.Add(new NlibType(NlibTypeKind.Struct, unit.Name, name, genDef.Name, NlibModifiers.None)
                    {
                        TypeParameters = typeParams,
                        Only = PascalOnlyWhat(type) is { } genWhat ? new NlibLanguageOnly(PascalFrontend.LanguageId, genWhat) : null,
                        Members = genMembers.ToImmutable(),
                    });
                    break;
                }
                if (RecordLayoutOf(type, declaredAt) is not { } layout || !structs.TryGetValue(layout.Type.Name, out var definition)) break;
                var members = ImmutableArray.CreateBuilder<NlibMember>();
                foreach (var field in definition.Fields)
                    members.Add(FieldMember(type, definition.Name, field, declaredAt));
                TypeMembers(type, definition.Name, members, byName, declaredAt);
                types.Add(new NlibType(NlibTypeKind.Struct, unit.Name, name, definition.Name, NlibModifiers.None)
                {
                    Only = PascalOnlyWhat(type) is { } what ? new NlibLanguageOnly(PascalFrontend.LanguageId, what) : null,
                    Members = members.ToImmutable(),
                });
                break;
            }
            case TypeKind.Interface:
            {
                if (isGeneric)
                {
                    if (InterfaceTemplateName(type) is not { } genIfaceName || !interfaceTemplateDefs.TryGetValue(genIfaceName, out var genIface))
                    {
                        types.Add(new NlibType(NlibTypeKind.Interface, unit.Name, name, "", NlibModifiers.None)
                        {
                            TypeParameters = typeParams,
                            Only = new NlibLanguageOnly(PascalFrontend.LanguageId, "a generic interface that is not an HNIR template"),
                        });
                        break;
                    }
                    var genMembers = ImmutableArray.CreateBuilder<NlibMember>();
                    TypeMembers(type, genIfaceName, genMembers, byName, declaredAt);
                    types.Add(new NlibType(NlibTypeKind.Interface, unit.Name, name, genIfaceName, NlibModifiers.None)
                    {
                        TypeParameters = typeParams,
                        Interfaces = [.. genIface.Bases.Select(b => (HType)b)],
                        Members = genMembers.ToImmutable(),
                        Guid = GuidOf(type) is { } genGuid ? GuidText(genGuid) : null,
                    });
                    break;
                }
                var interfaceName = InterfaceOf(type, declaredAt);
                var members = ImmutableArray.CreateBuilder<NlibMember>();
                TypeMembers(type, interfaceName, members, byName, declaredAt);
                types.Add(new NlibType(NlibTypeKind.Interface, unit.Name, name, interfaceName, NlibModifiers.None)
                {
                    Interfaces = type.BaseType is { } parent ? [InterfaceTypeOf(parent, declaredAt)] : [],
                    Members = members.ToImmutable(),
                    // Its GUID, where it is declared with one, which C#'s view writes as its [Guid] ("Across" slice 5,
                    // Documents/architecture/pascal-csharp-across-draft.md, section 7.11, item 2; .nlib format 5.0).
                    Guid = GuidOf(type) is { } guid ? GuidText(guid) : null,
                });
                break;
            }
            case TypeKind.Enumeration when Lower(type, declaredAt) is PrimitiveType underlying:
            {
                var enumType = new EnumType(EnumName(type), underlying);
                types.Add(new NlibType(NlibTypeKind.Enum, unit.Name, name, enumType.Name, NlibModifiers.None)
                {
                    Underlying = underlying,
                    Members = [.. type.EnumMembers.Select(member =>
                        new NlibMember(NlibMemberKind.Constant, member.Name, "", NlibModifiers.Static, enumType) { Value = Boxed(member.Value, underlying).Value })],
                });
                break;
            }
            // ByteBool, WordBool and LongBool, System's: types of their own over their integers, each with its two conversions to and
            // from Boolean, functions of System's code (WideBooleanConversions; Documents/architecture/pascal-csharp-across-draft.md,
            // section 6.14; .nlib format 6.0).
            case TypeKind.Boolean when TypeRelations.IsWideBoolean(type) && Lower(type, declaredAt) is PrimitiveType integer:
            {
                var distinct = new EnumType(EnumName(type), integer);
                if (types.Any(declared => declared.HnirName == distinct.Name)) break;
                var (toBoolean, ofBoolean) = WideBooleanConversions(distinct, declaredAt);
                types.Add(new NlibType(NlibTypeKind.Distinct, unit.Name, name, distinct.Name, NlibModifiers.None)
                {
                    Underlying = integer,
                    Members = [new NlibMember(NlibMemberKind.Conversion, "op_Implicit", toBoolean, NlibModifiers.Static, HType.Bool)
                            { Parameters = [new NlibParameter("Value", distinct, NlibPassing.Value)] },
                        new NlibMember(NlibMemberKind.Conversion, "op_Implicit", ofBoolean, NlibModifiers.Static, distinct)
                            { Parameters = [new NlibParameter("Value", HType.Bool, NlibPassing.Value)] }],
                });
                break;
            }
            // A procedural type, a method pointer or a reference to type: a delegate (Lowerer.Procedural.cs), its signature an Invoke.
            case TypeKind.Procedural when isGeneric:
                types.Add(new NlibType(NlibTypeKind.Delegate, unit.Name, name, "", NlibModifiers.None)
                {
                    TypeParameters = typeParams,
                    Only = new NlibLanguageOnly(PascalFrontend.LanguageId, "a generic procedural type"),
                });
                break;
            case TypeKind.Procedural when type.Signature is { } signature && Lower(type, declaredAt) is DelegateType { } lowered:
            {
                string? only = null;
                var parameters = ImmutableArray.CreateBuilder<NlibParameter>();
                for (int i = 0; i < signature.Parameters.Count; i++)
                {
                    var parameter = signature.Parameters[i];
                    var hnir = i < lowered.Parameters.Length ? lowered.Parameters[i] : HType.Void;
                    // A generic procedural type's instance's parameter passed in place where in memory as the platform's pass
                    // resolves it at the closed type (Lowerer.Procedural.cs' RuleInPlace), as another language's delegate passes it.
                    var byRef = parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || PassedByReference(parameter)
                        || i < lowered.Parameters.Length && lowered.IsInPlace(i) && RuleInPlace(hnir);
                    parameters.Add(DeclaredParameter(parameter, hnir, byRef, ref only));
                }
                if (signature.Parameters.Count != lowered.Parameters.Length) only ??= "a procedural type of parameters Native Pascal passes in two";
                only ??= PascalOnlyWhat(signature.ReturnType, result: true);
                types.Add(new NlibType(NlibTypeKind.Delegate, unit.Name, name, "", NlibModifiers.None)
                {
                    Only = only is null ? null : new NlibLanguageOnly(PascalFrontend.LanguageId, only),
                    Members = [new NlibMember(NlibMemberKind.Method, "Invoke", "", NlibModifiers.None, DeclaredType(signature.ReturnType, lowered.Return))
                        { Parameters = parameters.ToImmutable() }],
                });
                break;
            }
            // Types only Pascal has, declared so that another language names them in its diagnostics.
            case TypeKind.Set or TypeKind.Array or TypeKind.ClassReference:
                types.Add(new NlibType(type.TypeKind == TypeKind.ClassReference ? NlibTypeKind.Class : NlibTypeKind.Struct, unit.Name, name, "", NlibModifiers.None)
                {
                    Only = new NlibLanguageOnly(PascalFrontend.LanguageId, type.TypeKind switch
                    {
                        TypeKind.Set => "a set",
                        TypeKind.Array => "a static array",
                        _ => "a class reference",
                    }),
                });
                break;
        }
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Record or TypeKind.Interface)) return;
        foreach (var member in type.Members?.Symbols ?? [])
            if (member is TypeSymbol nested && nested.Container == type && TypeRelations.Root(nested) == nested && Visible(nested))
                DeclareType(nested, unit, types, byName, at);
    }

    /// <summary>Generic type parameters and their constraints as NlibDeclarations represent them.</summary>
    ImmutableArray<NlibTypeParameter> DeclaredTypeParameters(IReadOnlyList<TypeSymbol> parameters, SyntaxNode at)
    {
        if (parameters.Count == 0) return [];
        var list = ImmutableArray.CreateBuilder<NlibTypeParameter>(parameters.Count);
        foreach (var parameter in parameters)
        {
            var constraints = ImmutableArray.CreateBuilder<string>();
            if (parameter.Constraints.HasFlag(TypeConstraints.Class)) constraints.Add("class");
            if (parameter.Constraints.HasFlag(TypeConstraints.Record)) constraints.Add("struct");
            if (parameter.BaseType is { } baseType && !Open(baseType))
                constraints.Add(ClassOf(baseType, parameter.Declaration ?? at));
            foreach (var iface in parameter.Interfaces)
                if (!Open(iface)) constraints.Add(InterfaceOf(iface, parameter.Declaration ?? at));
            if (parameter.Constraints.HasFlag(TypeConstraints.Constructor)) constraints.Add("new()");
            list.Add(new NlibTypeParameter(parameter.Name, constraints.ToImmutable()));
        }
        return list.MoveToImmutable();
    }

    /// <summary>
    /// The constructors a class inherits ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md, sections 5.3 and
    /// 7.11, item 1), after its own constructors (after its fields where it has none), the nearest class's first: each the declaring
    /// class's function, with a maker of this class (MakerOf), which the unit's code makes, so that another language makes the class
    /// through a constructor it inherits as Pascal does. Their functions are lowered before the declarations (LowerInheritedConstructors).
    /// </summary>
    void DeclareInheritedConstructors(TypeSymbol type, ImmutableArray<NlibMember>.Builder members, int fields, Dictionary<string, Function> byName, SyntaxNode at)
    {
        int place = fields;
        for (int i = 0; i < members.Count; i++)
            if (members[i].Kind == NlibMemberKind.Constructor) place = i + 1;
        foreach (var constructor in InheritedConstructors(type))
        {
            var declared = OriginalOf(constructor);
            if (ClassOwner(declared) is { } declaring && RoutineMember(declared, declaring, byName, at, made: type) is { } member)
                members.Insert(place++, member);
        }
    }

    /// <summary>
    /// The constructors a class inherits, the nearest class's first, each as the code of another unit that may call it reaches it on
    /// the class (FoundElsewhere): a public or published one as dcc64 reaches it from another unit that is no descendant, where the
    /// class's or a nearer ancestor's protected, strict protected, private and strict private members of its name are neither found
    /// nor hiding (TO-DO-PAS "Native Pascal: A Protected Constructor Hiding an Ancestor's Public One in a Class's Declarations"); a
    /// protected or strict protected one as a descendant in another unit reaches it, where only private and strict private members
    /// are not. For each name, the constructors so reached of the nearest class that declares any, and where all of those are
    /// overload, its ancestors' beside them but for those of a signature a nearer one has, as far as a class whose are not (so a
    /// constructor declared reintroduce without overload hides its ancestors'), a virtual constructor overridden being the nearest
    /// override's. Not the class's own.
    /// </summary>
    static List<RoutineSymbol> InheritedConstructors(TypeSymbol type)
    {
        var inherited = new List<RoutineSymbol>();
        var found = new Dictionary<string, List<Symbol>>(StringComparer.OrdinalIgnoreCase);
        var foundByDescendants = new Dictionary<string, List<Symbol>>(StringComparer.OrdinalIgnoreCase);
        int guard = 0;
        for (var ancestor = TypeRelations.Root(type).BaseType; ancestor is not null && guard < 256; ancestor = TypeRelations.Root(ancestor).BaseType, guard++)
            foreach (var symbol in TypeRelations.Root(ancestor).Members?.Symbols ?? [])
                if (symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor, IsClassMethod: false } constructor && Visible(constructor) && !inherited.Contains(constructor))
                {
                    var descendants = !ReachedByAnyUnit(constructor);
                    var lookups = descendants ? foundByDescendants : found;
                    if (!lookups.TryGetValue(constructor.Name, out var named)) lookups[constructor.Name] = named = FoundElsewhere(type, constructor.Name, descendants);
                    if (named.Contains(constructor)) inherited.Add(constructor);
                }
        return inherited;
    }

    /// <summary>
    /// The members of a class or its ancestors a name finds from another unit, as dcc64's lookup finds them, a member the code there
    /// cannot reach neither found nor hiding: from a descendant's code (<paramref name="descendants"/>) all but private and strict
    /// private ones, else the public and published ones alone.
    /// </summary>
    static List<Symbol> FoundElsewhere(TypeSymbol type, string name, bool descendants)
    {
        var found = new List<Symbol>();
        int guard = 0;
        for (TypeSymbol? current = TypeRelations.Root(type); current is not null && guard < 256; current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null, guard++)
        {
            if (current.Members?.Find(name)?.FindAll(symbol => descendants ? Visible(symbol) : ReachedByAnyUnit(symbol)) is not { Count: > 0 } named) continue;
            foreach (var symbol in named)
                if (symbol is not RoutineSymbol routine || !found.Exists(nearer => nearer is RoutineSymbol near && TypeRelations.SameSignature(near, routine))) found.Add(symbol);
            if (!named.TrueForAll(symbol => symbol is RoutineSymbol { IsOverload: true })) break;
        }
        return found;
    }

    /// <summary>Whether the code of any unit reaches a member: a public, published or automated one.</summary>
    static bool ReachedByAnyUnit(Symbol symbol) => symbol.Visibility is Visibility.Public or Visibility.Published or Visibility.Automated;

    /// <summary>
    /// The constructors the classes of a unit's interface inherit (InheritedConstructors), lowered where they are not, as those of a
    /// unit compiled from its source are only where something calls them: its declarations are made of the functions lowered.
    /// </summary>
    void LowerInheritedConstructors(UnitSymbol unit)
    {
        foreach (var type in DeclaredClasses(unit.Interface.Symbols, unit, null))
            foreach (var constructor in InheritedConstructors(type))
            {
                var declared = OriginalOf(constructor);
                if (AllTypeParametersOf(type).Count > 0 && ClassTemplateName(type) is null) continue;
                if (ClassTemplateOwner(declared) is not null && !IsTemplate(declared)) continue;
                if (declared.TypeParameters.Count > 0) continue;
                FunctionOf(declared);
            }
    }

    /// <summary>The classes among the types a unit's interface declares, its nested types that are not private among them, as DeclareType declares them.</summary>
    static IEnumerable<TypeSymbol> DeclaredClasses(IEnumerable<Symbol> symbols, UnitSymbol unit, TypeSymbol? container)
    {
        foreach (var symbol in symbols)
        {
            if (symbol is not TypeSymbol type || TypeRelations.Root(type) != type) continue;
            if (container is null ? type.Unit != unit : type.Container != container || !Visible(type)) continue;
            if (type.TypeKind == TypeKind.Class) yield return type;
            if (type.TypeKind is TypeKind.Class or TypeKind.Record or TypeKind.Interface)
                foreach (var nested in DeclaredClasses(type.Members?.Symbols ?? [], unit, type)) yield return nested;
        }
    }

    /// <summary>A class's or record's methods, class variables and properties, and an interface's, that are not private.</summary>
    void TypeMembers(TypeSymbol type, string owner, ImmutableArray<NlibMember>.Builder members, Dictionary<string, Function> byName, SyntaxNode at)
    {
        foreach (var symbol in type.Members?.Symbols ?? [])
        {
            if (!Visible(symbol)) continue;
            switch (symbol)
            {
                case RoutineSymbol routine when !routine.IsUnimplementedPartial:
                    if (RoutineMember(routine, type, byName, at) is { } member) members.Add(member);
                    break;
                case FieldSymbol { IsClassVar: true } classVar:
                    if (AllTypeParametersOf(type).Count > 0)
                    {
                        var cvName = ClassVarTemplate(type, classVar);
                        var cvGlobal = globals.FirstOrDefault(g => g.Name == cvName);
                        if (cvGlobal is not null)
                        {
                            var cvOnly = classVar.Type is null ? "a declaration without a type" : PascalOnlyWhat(classVar.Type);
                            members.Add(new NlibMember(NlibMemberKind.Field, classVar.Name, cvName, NlibModifiers.Static | Modifiers(classVar), DeclaredType(classVar.Type, cvGlobal.Type))
                            {
                                Only = cvOnly is null ? null : new NlibLanguageOnly(PascalFrontend.LanguageId, cvOnly),
                            });
                        }
                    }
                    else
                        members.Add(Typed(NlibMemberKind.Field, classVar.Name, GlobalOf(classVar, classVar.Type, null, at), NlibModifiers.Static | Modifiers(classVar),
                            classVar.Type, at));
                    break;
                case ConstantSymbol { IsTyped: true } typedConst when AllTypeParametersOf(type).Count > 0 && IsTemplateTypeConstant(typedConst):
                    var tcName = TemplateTypeConstant(type, typedConst, at);
                    var tcGlobal = globals.FirstOrDefault(g => g.Name == tcName);
                    if (tcGlobal is not null)
                    {
                        var tcOnly = typedConst.Type is null ? "a declaration without a type" : PascalOnlyWhat(typedConst.Type);
                        members.Add(new NlibMember(NlibMemberKind.Field, typedConst.Name, tcName, NlibModifiers.Static | NlibModifiers.ReadOnly | Modifiers(typedConst), DeclaredType(typedConst.Type, tcGlobal.Type))
                        {
                            Only = tcOnly is null ? null : new NlibLanguageOnly(PascalFrontend.LanguageId, tcOnly),
                        });
                    }
                    break;
                case PropertySymbol property:
                    if (PropertyMember(property, type, owner, at) is { } declared) members.Add(declared);
                    break;
            }
        }
    }

    /// <summary>
    /// A class's or record's field of its HNIR type, in its order: named where Pascal names it and it is not private, unnamed
    /// where it is private or the layout's own (a record's padding, a packed or variant record's region of bytes).
    /// </summary>
    NlibMember FieldMember(TypeSymbol type, string owner, Field field, SyntaxNode at)
    {
        var symbol = type.Members?.Find(field.Name)?.OfType<FieldSymbol>().FirstOrDefault(f => !f.IsClassVar && f.Container == type);
        if (symbol is null || !Visible(symbol)) return new NlibMember(NlibMemberKind.Field, "", owner + "." + field.Name, NlibModifiers.None, field.Type);
        var only = PascalOnlyWhat(symbol.Type);
        return new NlibMember(NlibMemberKind.Field, symbol.Name, owner + "." + field.Name, Modifiers(symbol), DeclaredType(symbol.Type, field.Type))
        {
            Only = only is null ? null : new NlibLanguageOnly(PascalFrontend.LanguageId, only),
        };
    }

    /// <summary>
    /// Whether a routine is TObject's CleanupInstance or FreeInstance, or an override of FreeInstance, the allocation protocol of
    /// TObject's that Pascal's own code runs (TO-DO-PAS "Native Pascal: A Constructor Calling Its Class's NewInstance, as Delphi").
    /// </summary>
    bool IsAllocationProtocol(RoutineSymbol routine) => ClassOwner(routine) is { } owner
        && (routine.Name.Equals("CleanupInstance", StringComparison.OrdinalIgnoreCase) && owner == ObjectType
            || routine.Name.Equals("FreeInstance", StringComparison.OrdinalIgnoreCase) && (owner == ObjectType || routine.IsOverride && TypeRelations.DescendsFrom(owner, ObjectType)));

    /// <summary>
    /// A routine's declaration from its function: its parameters the function's after Self, named and passed as Pascal
    /// declares them; null where it has no function (an intrinsic, a generic, an HNIR operation, a class constructor). A
    /// constructor of a class its maker, of the class <paramref name="made"/> where it inherits the constructor from its owner.
    /// </summary>
    NlibMember? RoutineMember(RoutineSymbol routine, TypeSymbol? owner, Dictionary<string, Function> byName, SyntaxNode at, TypeSymbol? made = null)
    {
        if (routine.Intrinsic != Intrinsic.None) return null;
        if (routine.IsClassMethod && routine.RoutineKind is RoutineKind.Constructor or RoutineKind.Destructor) return null;
        if (!functionNames.TryGetValue(routine, out var name) || !byName.TryGetValue(name, out var function)) return null;
        string? only = null;
        // Self: an object, a record's address, an interface, or a class method's class; a static method has none, nor has an
        // operator, but a record's Initialize or Finalize without parameters (TakesSelf).
        bool selfOperator = routine is { RoutineKind: RoutineKind.Operator, IsClassMethod: false };
        int self = owner is not null && !routine.IsStatic && (routine.RoutineKind != RoutineKind.Operator || selfOperator) ? 1 : 0;
        var hnir = function.Parameters.Skip(self).ToList();
        Dictionary<string, HType>? inheritedMap = null;
        if (made is not null && owner is not null && made != owner && AllTypeParametersOf(made).Count > 0 && AllTypeParametersOf(owner).Count > 0
            && ClassTemplateName(made) is { } madeClassName && classDefinitions.TryGetValue(madeClassName, out var madeDef)
            && ClassTemplateName(owner) is { } ownerClassName)
            inheritedMap = AncestorTypeMap(madeDef, ownerClassName);
        var parameters = ImmutableArray.CreateBuilder<NlibParameter>();
        if (hnir.Count == routine.Parameters.Count)
            for (int i = 0; i < hnir.Count; i++)
            {
                var paramHType = inheritedMap is not null ? Generic.Substitute(hnir[i].Type, inheritedMap) : hnir[i].Type;
                parameters.Add(DeclaredParameter(routine.Parameters[i], paramHType, hnir[i].ByRef, ref only));
            }
        else
        {
            // An open array's elements and their High, which Native Pascal passes as two parameters.
            foreach (var parameter in hnir) parameters.Add(new NlibParameter(parameter.Name, parameter.Type, parameter.ByRef ? NlibPassing.Ref : NlibPassing.Value));
            only = "a routine of parameters Native Pascal passes in two";
        }
        only ??= PascalOnlyWhat(routine.ReturnType, result: true);
        // TObject's FreeInstance, an override of it and CleanupInstance, which C# neither calls nor overrides, as it calls no Destroy
        // (Documents/architecture/object-model-v1-draft.md, section 6.5, part C, item 6).
        if (IsAllocationProtocol(routine)) only ??= "TObject's allocation protocol";
        var modifiers = Modifiers(routine);
        if (owner is null || routine.IsStatic || routine.RoutineKind == RoutineKind.Operator && !selfOperator) modifiers |= NlibModifiers.Static;
        if (owner?.TypeKind == TypeKind.Interface) modifiers |= NlibModifiers.Abstract;
        else if (routine.IsAbstract) modifiers |= NlibModifiers.Abstract;
        if (routine.IsOverride) modifiers |= NlibModifiers.Override;
        else if (routine.IsVirtual) modifiers |= NlibModifiers.Virtual;
        // A class method's Self is its class, a class reference, which no other language passes.
        if (routine.IsClassMethod && !routine.IsStatic && owner?.TypeKind == TypeKind.Class) only ??= "a class method, its class its Self";
        var kind = routine.RoutineKind switch
        {
            RoutineKind.Constructor => NlibMemberKind.Constructor,
            RoutineKind.Destructor => NlibMemberKind.Destructor,
            RoutineKind.Operator when routine.Name is "Implicit" or "Explicit" => NlibMemberKind.Conversion,
            RoutineKind.Operator => NlibMemberKind.Operator,
            _ => NlibMemberKind.Method,
        };
        var memberName = routine.Name;
        if (routine.RoutineKind == RoutineKind.Operator)
        {
            if (OperatorRole(routine.Name) is { } role) memberName = role;
            else only ??= "a class operator " + routine.Name;
        }
        var result = routine.RoutineKind is RoutineKind.Constructor or RoutineKind.Destructor ? function.Return : DeclaredType(routine.ReturnType, function.Return);
        var maker = "";
        // A class's constructor: its maker, HNIR's New of the class with the constructor, TObject's construction roles around it
        // (Lowerer.Exceptions.cs); an inherited one's makes an object of the class that inherits it (DeclareInheritedConstructors);
        // a record's is called on the record.
        if (routine.RoutineKind == RoutineKind.Constructor && owner?.TypeKind == TypeKind.Class)
            maker = MakerOf(made is null ? ClassOf(owner, at) : ClassOf(made, at), routine);
        return new NlibMember(kind, memberName, name, modifiers, result)
        {
            TypeParameters = DeclaredTypeParameters(routine.TypeParameters, at),
            Parameters = parameters.ToImmutable(),
            Maker = maker,
            Only = only is null ? null : new NlibLanguageOnly(PascalFrontend.LanguageId, only),
        };
    }

    /// <summary>
    /// A property: its type, its parameters (an array property's), its accessors (a field as its type's HNIR name and the
    /// field's, a class variable as its global, a method as its function), its index, and whether it is published or its
    /// type's default; null where an accessor has no function.
    /// </summary>
    NlibMember? PropertyMember(PropertySymbol property, TypeSymbol owner, string ownerName, SyntaxNode at)
    {
        var declaredAt = property.Declaration ?? at;
        bool inGeneric = AllTypeParametersOf(owner).Count > 0;
        if (inGeneric && (property.Type is null || Open(property.Type) && !CanDeclareGenericType(owner, property.Type))) return null;
        string? only = PascalOnlyWhat(property.Type);
        var type = DeclaredType(property.Type, inGeneric ? DeclareGenericHType(owner, property.Type!, declaredAt) : Lower(property.Type, declaredAt));
        var accessors = new string[2];
        var fields = NlibFieldAccessors.None;
        Symbol?[] specifiers = [property.Reader, property.Writer];
        for (int i = 0; i < 2; i++)
            switch (specifiers[i])
            {
                case null:
                    accessors[i] = "";
                    break;
                case FieldSymbol { IsClassVar: true } classVar:
                    accessors[i] = inGeneric && classVar.Container == owner ? ClassVarTemplate(owner, classVar) : GlobalOf(classVar, classVar.Type, null, declaredAt);
                    fields |= i == 0 ? NlibFieldAccessors.Get : NlibFieldAccessors.Set;
                    break;
                case FieldSymbol field when field.Container is TypeSymbol fieldOwner:
                    accessors[i] = (fieldOwner == owner ? ownerName : FieldOwnerName(fieldOwner, declaredAt)) + "." + field.Name;
                    fields |= i == 0 ? NlibFieldAccessors.Get : NlibFieldAccessors.Set;
                    // A field of a field (read FBounds.Left): not one of the type's own fields.
                    if (fieldOwner != owner && !TypeRelations.DescendsFrom(owner, fieldOwner)) only ??= "a property of a field's field";
                    break;
                case RoutineSymbol accessor:
                    var resolved = OriginalOf(accessor);
                    if (!functionNames.TryGetValue(resolved, out var function)) return null;
                    accessors[i] = function;
                    break;
                default:
                    accessors[i] = "";
                    only ??= "a property of an accessor Native Pascal names otherwise";
                    break;
            }
        var parameters = ImmutableArray.CreateBuilder<NlibParameter>();
        foreach (var parameter in property.Parameters)
        {
            if (inGeneric && parameter.Type is not null && Open(parameter.Type) && !CanDeclareGenericType(owner, parameter.Type)) return null;
            var passing = parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || (!inGeneric || parameter.Type is null || !Open(parameter.Type)) && PassedByReference(parameter);
            var paramHType = inGeneric && parameter.Type is not null && Open(parameter.Type) ? DeclareGenericHType(owner, parameter.Type, parameter.Declaration ?? declaredAt) : Lower(parameter.Type, parameter.Declaration ?? declaredAt);
            parameters.Add(DeclaredParameter(parameter, paramHType, passing, ref only));
        }
        int? index = null;
        if (property.IndexSpecifier is { } specifier && Ordinal(compilation.GetConstantValue(specifier)) is { } ordinal) index = (int)ordinal;
        var modifiers = Modifiers(property);
        if (property.IsClassProperty) modifiers |= NlibModifiers.Static;
        if (property.IsDefault) modifiers |= NlibModifiers.Default;
        return new NlibMember(NlibMemberKind.Property, property.Name, "", modifiers, type)
        {
            Parameters = parameters.ToImmutable(),
            Accessors = [.. accessors],
            FieldAccessors = fields,
            Index = index,
            Only = only is null ? null : new NlibLanguageOnly(PascalFrontend.LanguageId, only),
        };
    }

    /// <summary>The HNIR name a field accessor names its field's type by: a class's, or a record's struct.</summary>
    string FieldOwnerName(TypeSymbol fieldOwner, SyntaxNode at) =>
        fieldOwner.TypeKind == TypeKind.Record && RecordType(fieldOwner, at) is StructType record ? record.Name : ClassOf(fieldOwner, at);

    /// <summary>Whether an open type used in a generic type's property can be lowered to an HNIR type for NlibDeclarations.</summary>
    bool CanDeclareGenericType(TypeSymbol owner, TypeSymbol type)
    {
        var allParams = AllTypeParametersOf(owner);
        if (type.TypeKind == TypeKind.TypeParameter) return allParams.Contains(type);
        if (MadeElement(type) is { } elem && allParams.Contains(elem)) return true;
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Class && CanonicalDefinitionOf(root) is { } cls && ClassTemplateName(cls) is not null)
            return AllTypeArgumentsOf(root).All(a => !Open(a) || a.TypeKind == TypeKind.TypeParameter && allParams.Contains(a));
        if (root.TypeKind == TypeKind.Record && CanonicalDefinitionOf(root) is { } rec && RecordTemplateName(rec) is not null)
            return AllTypeArgumentsOf(root).All(a => !Open(a) || a.TypeKind == TypeKind.TypeParameter && allParams.Contains(a));
        if (root.TypeKind == TypeKind.Interface && CanonicalDefinitionOf(root) is { } iface && InterfaceTemplateName(iface) is not null)
            return AllTypeArgumentsOf(root).All(a => !Open(a) || a.TypeKind == TypeKind.TypeParameter && allParams.Contains(a));
        return false;
    }

    /// <summary>Lowers an open type inside a generic type's declaration (for PropertyMember).</summary>
    HType DeclareGenericHType(TypeSymbol owner, TypeSymbol type, SyntaxNode at)
    {
        if (!Open(type)) return Lower(type, at);
        if (type.TypeKind == TypeKind.TypeParameter) return new TypeParameterType(type.Name);
        if (MadeElement(type) is { } elem) return MadeFieldType(type, elem);
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Class && CanonicalDefinitionOf(root) is { } cls && ClassTemplateName(cls) is { } clsName)
            return new ClassType(clsName) { TypeArguments = [.. AllTypeArgumentsOf(root).Select(a => DeclareGenericHType(owner, a, at))] };
        if (root.TypeKind == TypeKind.Record && CanonicalDefinitionOf(root) is { } rec && RecordTemplateName(rec) is { } recName)
            return new StructType(recName) { TypeArguments = [.. AllTypeArgumentsOf(root).Select(a => DeclareGenericHType(owner, a, at))] };
        if (root.TypeKind == TypeKind.Interface && CanonicalDefinitionOf(root) is { } iface && InterfaceTemplateName(iface) is { } ifaceName)
            return new InterfaceType(ifaceName) { TypeArguments = [.. AllTypeArgumentsOf(root).Select(a => DeclareGenericHType(owner, a, at))] };
        return Lower(type, at);
    }

    /// <summary>A constant of the unit: its value where the platform has a constant of it, else what it is in Pascal.</summary>
    NlibMember ConstantMember(ConstantSymbol constant, SyntaxNode at)
    {
        string? only = PascalOnlyWhat(constant.Type);
        var lowered = constant.Type is null ? HType.I64 : Lower(constant.Type, constant.Declaration ?? at);
        var (boxable, value) = Boxed(constant.Value, lowered);
        if (!boxable) only ??= "a constant the platform has no constant of";
        return new NlibMember(NlibMemberKind.Constant, constant.Name, "", NlibModifiers.Static, DeclaredType(constant.Type, lowered))
        {
            Value = boxable ? value : null,
            Only = only is null ? null : new NlibLanguageOnly(PascalFrontend.LanguageId, only),
        };
    }

    /// <summary>A variable, a typed constant, a class variable or a resource string: its global, of its type.</summary>
    NlibMember Typed(NlibMemberKind kind, string name, string hnirName, NlibModifiers modifiers, TypeSymbol? type, SyntaxNode at)
    {
        var only = type is null ? "a declaration without a type" : PascalOnlyWhat(type);
        return new NlibMember(kind, name, hnirName, modifiers, type is null ? HType.Void : DeclaredType(type, Lower(type, at)))
        {
            Only = only is null ? null : new NlibLanguageOnly(PascalFrontend.LanguageId, only),
        };
    }

    /// <summary>
    /// A parameter: its HNIR type (an enumeration's EnumType), its passing (var Ref, out Out, a const one passed by address
    /// In, else Value), and its default where it has one the platform has a constant of (nil the type's default).
    /// </summary>
    NlibParameter DeclaredParameter(ParameterSymbol parameter, HType type, bool byRef, ref string? only)
    {
        only ??= PascalOnlyWhat(parameter.Type);
        var passing = parameter.Modifier switch
        {
            ParameterModifier.Var => NlibPassing.Ref,
            ParameterModifier.Out => NlibPassing.Out,
            _ => byRef ? NlibPassing.In : NlibPassing.Value,
        };
        if (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out && !byRef) only ??= "a parameter passed by its address";
        bool hasDefault = false;
        object? fallback = null;
        if (parameter.DefaultValue is { } syntax)
        {
            (hasDefault, fallback) = Boxed(compilation.GetConstantValue(syntax), type);
            if (!hasDefault) only ??= "a default parameter the platform has no constant of";
        }
        return new NlibParameter(parameter.Name, DeclaredType(parameter.Type, type), passing) { HasDefault = hasDefault, Default = fallback };
    }

    /// <summary>
    /// A type as the declarations give it: an enumeration's, a ByteBool's, a WordBool's or a LongBool's EnumType, of the integer its
    /// code uses, also as a pointer's target (PKind, C#'s TKind*; Documents/architecture/pascal-csharp-across-draft.md, section 6.14);
    /// else its HNIR type, an array of one its code's array of the EnumType (Lowerer.Types.cs' ArrayElementOf).
    /// </summary>
    HType DeclaredType(TypeSymbol? type, HType lowered)
    {
        if (type is null) return lowered;
        var root = TypeRelations.Root(type);
        if (lowered is PrimitiveType underlying && (root is { TypeKind: TypeKind.Enumeration, Name.Length: > 0 } || TypeRelations.IsWideBoolean(root)))
            return new EnumType(EnumName(root), underlying);
        return root is { TypeKind: TypeKind.Pointer, ElementType: { } target } && lowered is PointerType pointer ? new PointerType(DeclaredType(target, pointer.Element)) : lowered;
    }

    /// <summary>An enumeration's name in the declarations: its unit's and its own, as the unit's other definitions are named.</summary>
    static string EnumName(TypeSymbol enumeration) => (enumeration.Unit?.CodeName ?? "System") + "." + PathOf(enumeration);

    /// <summary>
    /// What a type is in Pascal where only Pascal can use it; null for a type every language has, a class reference among them, its
    /// class's handle (TO-DO-PAS "Native Pascal: A Class Reference in the Declarations as class(C)").
    /// </summary>
    string? PascalOnlyWhat(TypeSymbol? type, bool result = false)
    {
        if (type is null) return result ? null : "an untyped parameter";
        var root = TypeRelations.Root(type);
        string? what = root.TypeKind switch
        {
            TypeKind.Set => "a set",
            TypeKind.Array => "a static array",
            TypeKind.OpenArray => "an open array",
            TypeKind.ArrayOfConst => "an array of const",
            TypeKind.Variant => "a variant",
            TypeKind.File => "a file",
            TypeKind.String when root.MaxLength is not null => "a short string",
            TypeKind.String when !IsUnicodeString(root) => "a byte string",
            TypeKind.Real when root.Name is "Currency" or "Comp" or "Real48" => "a " + root.Name,
            TypeKind.Record when Open(root) || AllTypeParametersOf(root).Count > 0
                => root.VariantPart is not null ? "a variant record" : root.IsPacked ? "a packed record" : null,
            TypeKind.Record when RecordLayoutOf(root, root.Declaration) is { } layout && layout.Places.Values.Any(place => place.Offset is not null)
                => root.IsPacked ? "a packed record" : "a variant record",
            TypeKind.DynamicArray when root.ElementType is { } element => PascalOnlyWhat(element) is { } inner ? "an array of " + inner : null,
            _ => null,
        };
        return what is null ? null : root.Name.Length > 0 ? what + ", " + TypeRelations.DisplayName(type) : what;
    }

    /// <summary>A member's visibility as the platform's modifiers: protected, or published.</summary>
    static NlibModifiers Modifiers(Symbol symbol) => symbol.Visibility switch
    {
        Visibility.Protected or Visibility.StrictProtected => NlibModifiers.Protected,
        Visibility.Published => NlibModifiers.Published,
        _ => NlibModifiers.None,
    };

    /// <summary>Whether another module's code may name a member: not a private one.</summary>
    static bool Visible(Symbol symbol) => symbol.Visibility is not (Visibility.Private or Visibility.StrictPrivate);

    /// <summary>A class operator's neutral role, as C# names it; null for one C# has none of (Trunc, Round, In, IntDivide, the logical ones).</summary>
    static string? OperatorRole(string name) => name switch
    {
        "Implicit" => "op_Implicit",
        "Explicit" => "op_Explicit",
        "Negative" => "op_UnaryNegation",
        "Positive" => "op_UnaryPlus",
        "Inc" => "op_Increment",
        "Dec" => "op_Decrement",
        "LogicalNot" => "op_LogicalNot",
        "Equal" => "op_Equality",
        "NotEqual" => "op_Inequality",
        "GreaterThan" => "op_GreaterThan",
        "GreaterThanOrEqual" => "op_GreaterThanOrEqual",
        "LessThan" => "op_LessThan",
        "LessThanOrEqual" => "op_LessThanOrEqual",
        "Add" => "op_Addition",
        "Subtract" => "op_Subtraction",
        "Multiply" => "op_Multiply",
        "Divide" => "op_Division",
        "Modulus" => "op_Modulus",
        "LeftShift" => "op_LeftShift",
        "RightShift" => "op_RightShift",
        "BitwiseAnd" => "op_BitwiseAnd",
        "BitwiseOr" => "op_BitwiseOr",
        "BitwiseXor" => "op_ExclusiveOr",
        _ => null,
    };

    /// <summary>
    /// A Pascal constant as the platform's constant of its HNIR type (an enumeration's as its integer), and whether the
    /// platform has one: nil is the type's default (null); a set, a record, a pointer or an array has none.
    /// </summary>
    static (bool Ok, object? Value) Boxed(object? value, HType type)
    {
        if (value is NilValue) return (true, null);
        if (type is EnumType enumType) type = enumType.Underlying;
        if (type is StringType) return value switch
        {
            string text => (true, text),
            char single => (true, single.ToString()),
            _ => (false, null),
        };
        if (type is not PrimitiveType primitive) return (false, null);
        switch (primitive.Kind)
        {
            case PrimitiveKind.Bool:
                return value is bool flag ? (true, flag) : (false, null);
            case PrimitiveKind.Char:
                return value switch
                {
                    char single => (true, single),
                    string { Length: 1 } text => (true, text[0]),
                    _ => (false, null),
                };
            case PrimitiveKind.F64:
                return Real(value) is { } real ? (true, real) : (false, null);
            case PrimitiveKind.F32:
                return Real(value) is { } single32 ? (true, (float)single32) : (false, null);
        }
        // A ByteBool's, WordBool's or LongBool's True is all ones, as dcc64's (Lowerer.WideBooleans.cs).
        long? ordinal = value is bool wide ? (wide ? -1L : 0L) : Ordinal(value);
        if (ordinal is not { } n) return (false, null);
        return primitive.Kind switch
        {
            PrimitiveKind.I8 => (true, unchecked((sbyte)n)),
            PrimitiveKind.U8 => (true, unchecked((byte)n)),
            PrimitiveKind.I16 => (true, unchecked((short)n)),
            PrimitiveKind.U16 => (true, unchecked((ushort)n)),
            PrimitiveKind.I32 => (true, unchecked((int)n)),
            PrimitiveKind.U32 => (true, unchecked((uint)n)),
            PrimitiveKind.I64 or PrimitiveKind.NInt => (true, n),
            PrimitiveKind.U64 or PrimitiveKind.NUInt => (true, unchecked((ulong)n)),
            _ => (false, null),
        };
    }

    /// <summary>A real constant's value, or an integer's as a real.</summary>
    static double? Real(object? value) => value switch
    {
        double d => d,
        float f => f,
        decimal m => (double)m,
        long n => n,
        int n => n,
        _ => null,
    };
}
