// A class's type information with its published properties (TO-DO-PAS "Native Pascal: TObject.ClassInfo and Published
// Properties' Type Information"). Every class has its type information, as every class has in Delphi 13: the global its
// descriptor points to (ClassDef.TypeInfo, Lowerer.Classes.cs), which TObject.ClassInfo reads (HNIR's class-info). A class's
// information has its class data, which System's _InitClassTypeInfo fills after _InitTypeInfo: its reference, its
// ancestor's information, its unit's name and its own published properties, each filled by _InitPropInfo with Delphi's
// fields (its type's information, its index specifier, its default as dcc64 gives it, whether it is stored) and the
// functions that read it, write it (PropertyAccess, Lowerer.Rtti.cs) and tell whether it is stored, which System.TypInfo's
// GetPropInfo, GetPropList, GetOrdProp, SetStrProp and the others call. A class of a unit given as a .nlib has its unit's
// code fill it (that unit's DefineClass), a generic type's instance the program's too. What these functions name is no
// use of a type that runs its class constructor (UseType), as Delphi's RTTI's is none.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>How deep the lowering is in writing type information, where what it names is no use of a type (UseType).</summary>
    int quietUses;

    /// <summary>A class's published properties of its own, in their order: not an array property's or a class property's.</summary>
    static List<PropertySymbol> PublishedProperties(TypeSymbol root) =>
        [.. (root.Members?.Symbols ?? []).OfType<PropertySymbol>()
            .Where(property => property.Visibility == Visibility.Published && property.Parameters.Count == 0 && !property.IsClassProperty && property.Type is not null)];

    /// <summary>
    /// The names of a class's published properties with its ancestors', each at its NameIndex, as Delphi numbers them: its
    /// ancestors' first; a property it redeclares at its ancestor's place.
    /// </summary>
    static List<string> PublishedNames(TypeSymbol root)
    {
        var chain = new List<TypeSymbol>();
        for (TypeSymbol? type = root; type is not null && chain.Count < 256; type = type.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null) chain.Add(type);
        var names = new List<string>();
        for (int i = chain.Count - 1; i >= 0; i--)
            foreach (var property in PublishedProperties(chain[i]))
                if (!names.Contains(property.Name, StringComparer.OrdinalIgnoreCase)) names.Add(property.Name);
        return names;
    }

    /// <summary>
    /// A class's information's class data, in its information's initializer after _InitTypeInfo (TypeInfoGlobal's statements,
    /// or ClassTemplateTypeInfo's for a template class with its type parameters and arguments); its ancestor's information
    /// through its entry (RttiTypeInfo).
    /// </summary>
    void ClassTypeData(TypeSymbol root, string global, SyntaxNode? at, List<Stmt> statements,
        ImmutableArray<TypeParameterDef> typeParameters = default, ImmutableArray<HType> typeArguments = default)
    {
        if (FromLibrary(root) && root.GenericDefinition is null) return;
        quietUses++;
        try
        {
            var classRef = ClassTypeOf(root, at);
            var infoType = Lower(SystemTypeSymbol("_PTypeInfo"), at);
            var info = new H.Convert(new AddressOf(new GlobalRef(global) { TypeArguments = typeArguments.IsDefault ? [] : typeArguments }), infoType);
            // The ancestor's information, nil where the ancestor is a C# class, which has none (DescribedAncestor).
            Expr parent = DescribedAncestor(root) is { } ancestor ? RttiTypeInfo(ancestor, at) : new H.Convert(NullConstant, infoType);
            var properties = PublishedProperties(root);
            var names = PublishedNames(root);
            var classType = Lower(SystemTypeSymbol("TClass"), at);
            statements.Add(new ExprStmt(SystemCall("_InitClassTypeInfo", info,
                AsTClass(new ClassHandle(classRef.Name) { TypeArguments = classRef.TypeArguments }, root, classType), parent,
                new Const(root.Unit?.Name ?? "System", HType.String), Int(names.Count), Int(properties.Count))));
            var identity = typeParameters.IsDefaultOrEmpty ? TypeIdentity(root) : classRef.Name;
            for (int i = 0; i < properties.Count; i++)
            {
                var property = properties[i];
                var propertyAt = property.Declaration ?? at!;
                // A method pointer's value is a TMethod to TypInfo (GetMethodProp; Lowerer.MethodPointers.cs).
                var lowered = IsMethodPointerType(property.Type) ? Lower(MethodRecord, propertyAt) : Lower(property.Type, propertyAt);
                int index = property.IndexSpecifier is { } specifier && compilation.GetConstantValue(specifier) is { } indexValue && Ordinal(indexValue) is { } ordinal
                    ? (int)ordinal : int.MinValue;
                var (storedKind, stored) = StoredOf(root, property, identity, propertyAt, typeParameters, typeArguments);
                Expr subKind = property.Type!.TypeKind == TypeKind.TypeParameter ? SubKindByForm(new TypeParameterType(property.Type.Name))
                    : Int(SubKindOf(TypeRelations.Root(property.Type!), lowered));
                statements.Add(new ExprStmt(SystemCall("_InitPropInfo", info, Int(i), new Const(property.Name, HType.String), TemplateRttiTypeInfo(property.Type, propertyAt),
                    new H.Convert(new SizeOf(lowered), HType.I32), subKind, Int(index),
                    Int(DefaultOf(root, property)), Int(names.FindIndex(published => published.Equals(property.Name, StringComparison.OrdinalIgnoreCase))),
                    PropertyAccess(root, property, write: false, propertyAt, "_TPropAccess", "$typinfo.get." + property.Name + "$" + identity, typeParameters, typeArguments),
                    PropertyAccess(root, property, write: true, propertyAt, "_TPropAccess", "$typinfo.set." + property.Name + "$" + identity, typeParameters, typeArguments),
                    Int(storedKind), stored)));
            }
            // Its published methods, for MethodAddress and MethodName, and its published fields, for FieldAddress
            // (Lowerer.MethodPointers.cs).
            ClassMethods(root, info, at, statements);
            ClassFields(root, info, identity, at, statements, typeParameters, typeArguments);
            if (typeParameters.IsDefaultOrEmpty) ClassVariants(root, info, at, statements);
        }
        finally { quietUses--; }
    }

    /// <summary>
    /// A class's Variants and OleVariants of its own fields, in their records and static arrays too, in its information
    /// (TO-DO-PAS "Native Pascal: A Variant Field Read After CleanupInstance, as dcc64?"): runs of them, each from its offset
    /// in an object (the field's FieldOffset and the place in the field's value), so many of them so many bytes apart
    /// (_InitClassVariants, _InitVariantRun), which System's TObject.CleanupInstance makes Unassigned after it ends the
    /// object's fields, as dcc64 37.0's empties them.
    /// </summary>
    void ClassVariants(TypeSymbol root, Expr info, SyntaxNode? at, List<Stmt> statements)
    {
        var runs = new List<(FieldSymbol Field, long Offset, long Count, long Stride)>();
        foreach (var field in root.Fields)
            if (!field.IsClassVar)
                foreach (var (offset, count, stride) in VariantRuns(field.Type, 0)) runs.Add((field, offset, count, stride));
        if (runs.Count == 0) return;
        var nativeInt = Lower(SystemTypeSymbol("NativeInt"), at);
        statements.Add(new ExprStmt(SystemCall("_InitClassVariants", info, Int(runs.Count))));
        for (int i = 0; i < runs.Count; i++)
        {
            var (field, offset, count, stride) = runs[i];
            var fieldAt = field.Declaration ?? at;
            Expr place = new H.Convert(ClassFieldOffset(root, field, fieldAt), HType.I64);
            if (offset != 0) place = new Binary(BinaryOp.Add, place, new Const(offset, HType.I64));
            statements.Add(new ExprStmt(SystemCall("_InitVariantRun", info, Int(i), new H.Convert(place, nativeInt), Int((int)count), Int((int)stride))));
        }
    }

    /// <summary>
    /// The Variants in a value of a type, as runs, each from an offset in the value, so many of them so many bytes apart: a
    /// Variant's one, a record's (an object type's too) its fields' at their offsets, a static array's its element's along
    /// its elements, a run for each of the element's Variants, or for each element where it has fewer.
    /// </summary>
    static List<(long Offset, long Count, long Stride)> VariantRuns(TypeSymbol? type, int depth)
    {
        var runs = new List<(long Offset, long Count, long Stride)>();
        if (type is null || depth > 64) return runs;
        var root = TypeRelations.Root(type);
        switch (root.TypeKind)
        {
            case TypeKind.Variant:
                runs.Add((0, 1, 0));
                break;
            case TypeKind.Record:
                foreach (var field in root.Fields)
                    if (!field.IsClassVar)
                        foreach (var (offset, count, stride) in VariantRuns(field.Type, depth + 1)) runs.Add((offset + (field.Offset ?? 0), count, stride));
                break;
            case TypeKind.Array:
                var (dimensions, element) = Shape(root);
                if (element is null || TypeRelations.Root(element).Size is not { } size) break;
                long elements = 1;
                foreach (var (_, length) in dimensions) elements *= length;
                foreach (var (offset, count, stride) in VariantRuns(element, depth + 1))
                {
                    if (count == 1 || count <= elements)
                        for (long k = 0; k < count; k++) runs.Add((offset + k * stride, elements, size));
                    else
                        for (long k = 0; k < elements; k++) runs.Add((offset + k * size, count, stride));
                }
                break;
        }
        return runs;
    }

    /// <summary>
    /// A property's specifier of the keyword (default, nodefault, stored): its own declaration's, else, where it redeclares an
    /// ancestor's property without giving it, that one's; null for none.
    /// </summary>
    static DirectiveSpecifierSyntax? SpecifierOf(TypeSymbol root, PropertySymbol property, params string[] keywords)
    {
        var current = property;
        var type = root;
        for (int guard = 0; guard < 256 && current is not null; guard++)
        {
            if (current.Declaration is PropertyDeclarationSyntax declaration)
            {
                foreach (var specifier in declaration.Specifiers)
                    if (keywords.Any(keyword => specifier.Keyword.Text.Equals(keyword, StringComparison.OrdinalIgnoreCase))) return specifier;
                if (declaration.Type is not null) return null;
            }
            // The ancestor's property it redeclares.
            current = null;
            for (var ancestor = type.BaseType; ancestor is not null && current is null; ancestor = TypeRelations.Root(ancestor).BaseType)
            {
                type = TypeRelations.Root(ancestor);
                current = (type.Members?.Find(property.Name) ?? []).OfType<PropertySymbol>().FirstOrDefault();
            }
        }
        return null;
    }

    /// <summary>
    /// A published property's Default, as dcc64 gives it: its default specifier's ordinal (a set's elements' bits);
    /// Low(Integer) for nodefault, and for none but a string's or a real's 0.
    /// </summary>
    int DefaultOf(TypeSymbol root, PropertySymbol property)
    {
        var specifier = SpecifierOf(root, property, "default", "nodefault");
        if (specifier is not null && specifier.Keyword.Text.Equals("default", StringComparison.OrdinalIgnoreCase) && specifier.Values.Count > 0)
        {
            var value = compilation.GetConstantValue(specifier.Values[0]);
            if (value is SetValue set) return set.Ordinals.Where(ordinal => ordinal < 32).Aggregate(0, (bits, ordinal) => bits | (1 << ordinal));
            if (Ordinal(value) is { } ordinal) return unchecked((int)ordinal);
        }
        if (specifier is not null) return int.MinValue;
        return TypeRelations.Root(property.Type!).TypeKind is TypeKind.String or TypeKind.Real ? 0 : int.MinValue;
    }

    /// <summary>
    /// The field or method a published property's stored specifier names; null where it has none or names a Boolean constant.
    /// For a closed instance of a generic class (or a class derived from one), maps a member bound on the generic definition
    /// to the corresponding member of the instance.
    /// </summary>
    Symbol? StoredSymbol(TypeSymbol root, PropertySymbol property)
    {
        if (SpecifierOf(root, property, "stored") is not { Values.Count: > 0 } specifier || compilation.GetConstantValue(specifier.Values[0]) is bool)
            return null;
        var symbol = SymbolOf(specifier.Values[0]);
        if (symbol is not (FieldSymbol or RoutineSymbol) || IsClassDefinition(root)
            || symbol.Container is not TypeSymbol { TypeParameters.Count: > 0, GenericDefinition: null } definition)
            return symbol;
        for (var current = ClassRoot(root); current is not null; current = current.BaseType is { } parent ? ClassRoot(parent) : null)
            if (current.GenericDefinition == definition)
                foreach (var candidate in current.Members?.Find(symbol.Name) ?? [])
                    if ((candidate.Original ?? candidate) == symbol) return candidate;
        return symbol;
    }

    /// <summary>
    /// Whether a published property is stored: 0 where its stored specifier is False, 1 where it has none or True, 2 where
    /// a field or a method tells, with the function that reads the field or calls the method (with its index specifier where
    /// it has one), nil otherwise.
    /// </summary>
    (int Kind, Expr Function) StoredOf(TypeSymbol root, PropertySymbol property, string identity, SyntaxNode at,
        ImmutableArray<TypeParameterDef> typeParameters = default, ImmutableArray<HType> typeArguments = default)
    {
        var nothing = new H.Convert(NullConstant, Lower(SystemTypeSymbol("_TPropStored"), at));
        if (SpecifierOf(root, property, "stored") is not { Values.Count: > 0 } specifier) return (1, nothing);
        var value = specifier.Values[0];
        if (compilation.GetConstantValue(value) is bool constant) return (constant ? 1 : 0, nothing);
        var symbol = StoredSymbol(root, property);
        if (symbol is not (FieldSymbol or RoutineSymbol)) return (1, nothing);
        var function = RttiFunction("stored", "_TPropStored", (parameters, types, returns) =>
        {
            Expr StoredInstance() => InstanceOf(root, parameters[0], types[0], at);
            if (symbol is FieldSymbol field)
                return [new Return(field.IsClassVar ? ClassVarPlace(field, at) : FieldOf(StoredInstance(), ClassOwner(field) ?? root, field, at))];
            var routine = (RoutineSymbol)symbol;
            var arguments = ImmutableArray.CreateBuilder<Expr>();
            if (property.IndexSpecifier is { } index && compilation.GetConstantValue(index) is { } indexValue && routine.Parameters.Count > 0)
                arguments.Add(ConstantValue(indexValue, Lower(routine.Parameters[0].Type, at), at));
            if (TakesObject(routine)) arguments.Insert(0, StoredInstance());
            var typeArgs = TemplateArgumentsOf(routine, at);
            var call = IsVirtualMethod(routine) && TakesObject(routine)
                ? (Expr)new VirtualCall(FunctionOf(routine), arguments.ToImmutable()) { TypeArguments = typeArgs }
                : new H.Call(FunctionOf(routine), arguments.ToImmutable()) { TypeArguments = typeArgs };
            return [new Return(call)];
        }, "$typinfo.stored." + property.Name + "$" + identity, typeParameters);
        return (2, RttiDelegate(function, "_TPropStored", typeArguments));
    }
}
