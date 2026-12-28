// System.Rtti's tables (TO-DO-PAS "Native Pascal: System.Rtti"). Where the program uses System.Rtti, each type it
// describes has, beside its TypeInfo (Lowerer.TypeInfo.cs), a global of System's _TRtti, filled in $init by System's
// _RttiType, _RttiField, _RttiProperty, _RttiMethod and _RttiParameter: the types the program declares itself (its own
// units', not the run-time library's), the types TypeInfo names, and, from each type described, its ancestor, its
// elements' type and its members' types. A type the program declares is described with its members, as {$RTTI} chooses
// them where it is declared (Delphi's default: every field, the public and published methods and properties); a type of
// the run-time library's without them. A type's members' access is a function written for it, which System.Rtti calls
// through a procedural value: a type's Copy and Clear (an assignment, counted values counted), a field's address in
// an object or a record, a property's reading into and writing from a buffer (its field, or its reader and writer with
// its index specifier), a method's call (Invoke) with its arguments' addresses and its result's, on an object (through
// its class for a virtual method), a class reference (a constructor makes an object of the class it refers to, as
// C.Create does), or a record's address; a destructor's call frees the object, as Free does. The attributes declared on
// a type or a member are made by a function of the index, each when System.Rtti asks for it, as Delphi makes them.
// What is not described: generic methods, class operators, class constructors and destructors, array and class
// properties; an interface's methods are described without their call, as a method with an array of const parameter
// or a managed record's parameter or result; a variant's type is given no table. A type of a C# library's view (a C#
// struct a Pascal class's field is of) is described as a run-time library's is, without its members (DescribeType).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    const string RttiUnitName = "System.Rtti";

    bool? usesRtti;
    bool rttiSeeded;
    /// <summary>The type whose table is being made (TypeIdentity), and the number of its functions made, which name its functions.</summary>
    string rttiType = "";
    int rttiFunctions;
    /// <summary>The types whose TypeInfo is made and whose table is not yet.</summary>
    readonly Queue<TypeSymbol> rttiPending = new();

    /// <summary>Whether the program uses System.Rtti, which its types' tables are made for.</summary>
    bool UsesRtti => usesRtti ??= compilation.Units.Any(unit => string.Equals(unit.Name, RttiUnitName, StringComparison.OrdinalIgnoreCase));

    bool RttiPending => UsesRtti && (!rttiSeeded || rttiPending.Count > 0);

    /// <summary>The tables of the types named since the last call; the first call names the program's own types.</summary>
    void EmitRtti()
    {
        if (!UsesRtti) return;
        if (!rttiSeeded)
        {
            rttiSeeded = true;
            foreach (var unit in compilation.Units)
            {
                if (compilation.IsLibraryUnit(unit)) continue;
                foreach (var symbol in unit.Interface.Symbols.Concat(unit.Implementation.Symbols))
                    if (symbol is TypeSymbol type) SeedRtti(type);
            }
        }
        while (rttiPending.Count > 0) Describe(rttiPending.Dequeue());
    }

    /// <summary>A type the program declares, and the types declared in it, given their TypeInfo's entries and tables.</summary>
    void SeedRtti(TypeSymbol type)
    {
        if (!Describable(type)) return;
        TypeInfoGlobal(type, type.Declaration);
        QueueRtti(type);
        foreach (var member in TypeRelations.Root(type).Members?.Symbols ?? [])
            if (member is TypeSymbol nested && nested.Container == type) SeedRtti(nested);
    }

    /// <summary>
    /// Whether a type is given a table: one TypeInfo describes, not a generic definition, a forward declaration, a variant
    /// or an enumeration with values of its own (which Delphi gives no TypeInfo), nor a type the lowering refuses.
    /// </summary>
    bool Describable(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (KindOf(type) is null || root.TypeKind is TypeKind.Variant || root.IsForward) return false;
        if (type.TypeParameters.Count > 0 && type.GenericDefinition is null || InGenericDefinition(type)) return false;
        if (root.TypeKind == TypeKind.Enumeration && root.EnumMembers.Select((member, i) => member.Value is long value && value == i).Contains(false)) return false;
        if (root.TypeKind == TypeKind.DynamicArray && (root.ElementType is null || IsManaged(root.ElementType))) return false;
        return true;
    }

    static bool InGenericDefinition(TypeSymbol type)
    {
        for (var container = type.Container; container is not null; container = container.Container)
            if (container is TypeSymbol { TypeParameters.Count: > 0, GenericDefinition: null }) return true;
        return false;
    }

    /// <summary>
    /// A type's information's address as System's _PTypeInfo, through its entry (TypeInfoAddress): nil for a type TypeInfo does
    /// not describe.
    /// </summary>
    Expr RttiTypeInfo(TypeSymbol? type, SyntaxNode? at)
    {
        var pointer = Lower(SystemTypeSymbol("_PTypeInfo"), at);
        if (type is not null && type.TypeKind is not (TypeKind.TypeParameter or TypeKind.Error) && KindOf(type) is not null)
            return new H.Convert(TypeInfoAddress(type, at), pointer);
        return new H.Convert(NullConstant, pointer);
    }

    /// <summary>
    /// A type's table (DescribeType), its statements in $init run where the type's information has no table yet: a unit's
    /// .nlib that describes the type and the program built against it each run them on the one table the platform's join keeps
    /// (TO-DO-PAS "Native Pascal: The Run-Time Library as .nlib Files"); not where no entry gives it information.
    /// </summary>
    void Describe(TypeSymbol type)
    {
        if (!Describable(type)) return;
        // A generic class's instance that its template takes: its template's generic type information initializer fills its
        // System.Rtti table too (ClassTemplateTypeInfo); naming its information here instantiates the template's entry even
        // where no code names the class (type TIntBox = TBox<Integer>), and queues the types its members name.
        if (IsClassType(type) && ClassTemplateInstance(ClassRoot(type), type.Declaration) is not null)
        {
            initStatements.Add(new ExprStmt(RttiTypeInfo(type, type.Declaration)));
            QueueTemplateRtti(ClassRoot(type), type.Declaration);
            return;
        }
        int first = initStatements.Count;
        rttiType = TypeIdentity(type);
        rttiFunctions = 0;
        DescribeType(type);
        if (initStatements.Count == first) return;
        var statements = ImmutableArray.CreateRange(initStatements.Skip(first));
        while (initStatements.Count > first) initStatements.RemoveAt(initStatements.Count - 1);
        var info = RttiTypeInfo(type, null);
        var described = new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, info, new H.Convert(NullConstant, Lower(SystemTypeSymbol("_PTypeInfo"), null))),
            new Binary(BinaryOp.Eq, SystemCall("_RttiDescribed", info), new Const(false, HType.Bool)));
        initStatements.Add(new If(described, new H.Block(statements), null));
    }

    /// <summary>A type's table: its global, _RttiType's call, and its members' where the program declares it.</summary>
    void DescribeType(TypeSymbol type)
    {
        var at = type.Definition ?? type.Declaration;
        var root = TypeRelations.Root(type);
        var lowered = Lower(type, at);
        var rtti = "$rtti$" + rttiType;
        globals.Add(new Global(rtti, Lower(SystemTypeSymbol("_TRtti"), at)) { Span = SpanOf(at) });
        var table = new H.Convert(new AddressOf(new GlobalRef(rtti)), Lower(SystemTypeSymbol("_PRtti"), at));
        // A type of a C# library's view is described as a run-time library's is, without its members, whose places and code
        // its library's code has (TO-DO-PAS "Native Pascal: A C# Struct Field of a Pascal Class Built and Run").
        bool declared = type.Unit is { View: null } unit && !compilation.IsLibraryUnit(unit);
        int flags = (declared ? 1 : 0) | (HoldsManaged(type) ? 4 : 0);

        // A class's ancestor and reference, an interface's parent, the type of an array's, a set's or a pointer's elements.
        TypeSymbol? parent = root.TypeKind == TypeKind.Class ? DescribedAncestor(root) : root.TypeKind == TypeKind.Interface ? root.BaseType : null;
        TypeSymbol? element = root.TypeKind switch
        {
            TypeKind.Array => Shape(root).Element,
            TypeKind.DynamicArray or TypeKind.Set or TypeKind.Pointer or TypeKind.ClassReference => root.ElementType,
            _ => null,
        };
        int count = root.TypeKind == TypeKind.Array ? (int)Shape(root).Dimensions.Aggregate(1L, (product, dimension) => product * dimension.Count) : 0;
        var classType = Lower(SystemTypeSymbol("TClass"), at);
        Expr reference = root.TypeKind == TypeKind.Class ? AsTClass(ClassReference(root, at), root, classType) : new H.Convert(NullConstant, classType);
        var pointerType = new PointerType(lowered);
        var copy = RttiFunction("copy", "_TRttiCopy", (parameters, types, _) =>
            [new Assign(new Deref(new H.Convert(parameters[0], pointerType)), new Deref(new H.Convert(parameters[1], pointerType)))]);
        var clear = RttiFunction("clear", "_TRttiClear", (parameters, types, _) =>
            [new Assign(new Deref(new H.Convert(parameters[0], pointerType)), new Default(lowered))]);
        var (qualified, sub) = (QualifiedNameOf(type), SubKindOf(root, lowered));
        Expr attributes = declared ? AttributesOf(TypeAttributeListsOf(root, at), at) : NullConstant;
        initContext ??= new FunctionContext(null);
        initStatements.Add(new ExprStmt(SystemCall("_RttiType", RttiTypeInfo(type, at),
            table, new Const(qualified, HType.String), new H.Convert(new SizeOf(lowered), HType.I32), Int(flags), Int(sub), Int(count),
            RttiDelegate(copy, "_TRttiCopy"), RttiDelegate(clear, "_TRttiClear"), RttiTypeInfo(parent, at), RttiTypeInfo(element, at), reference, attributes)));
        if (root.TypeKind == TypeKind.Interface && (root.Definition ?? root.Declaration) is TypeDeclarationSyntax { Type: InterfaceTypeSyntax { Guid: { } guid } }
            && compilation.GetConstantValue(guid.Value) is string text && Guid.TryParse(text, out var parsed))
        {
            // The GUID, which _RttiGuid takes by reference (Lowerer.ConstReferences.cs), in a local of the statements' function.
            var made = new LocalRef(initContext.AddLocal(initContext.NewLabel("guid"), Lower(SystemTypeSymbol("TGUID"), at)));
            initStatements.Add(new Assign(made, new H.Call(SystemFunction("_MakeGUID"), GuidParts(parsed))));
            initStatements.Add(new ExprStmt(SystemCall("_RttiGuid", table, made)));
        }
        if (lowered is ArrayType)
        {
            // A dynamic array's length (0 for nil) and its Index-th element's address.
            var length = RttiFunction("length", "_TRttiArrayLength", (parameters, types, returns) =>
            {
                var array = new Deref(new H.Convert(parameters[0], pointerType));
                return [new Return(new Conditional(new Binary(BinaryOp.Eq, array, NullConstant), Int(0), new H.Convert(new ArrayLength(array), HType.I32)))];
            });
            var elementAddress = RttiFunction("element", "_TRttiArrayElement", (parameters, types, returns) =>
                [new Return(new H.Convert(new AddressOf(new ArrayElement(new Deref(new H.Convert(parameters[0], pointerType)), parameters[1])), returns))]);
            initStatements.Add(new ExprStmt(SystemCall("_RttiArray", table, RttiDelegate(length, "_TRttiArrayLength"), RttiDelegate(elementAddress, "_TRttiArrayElement"))));
        }
        if (!declared) return;

        if (root.TypeKind is TypeKind.Class or TypeKind.Record)
        {
            var visible = RttiVisibilities(root, CompilerSettings.RttiFields);
            foreach (var field in root.TypeKind == TypeKind.Record ? AllFields(root) : root.Fields)
            {
                if (!visible[VisibilityOf(field)] || field.Type is null) continue;
                var fieldAt = field.Declaration ?? at!;
                var address = RttiFunction("field", "_TRttiAddress", (parameters, types, returns) =>
                    [new Return(new H.Convert(new AddressOf(FieldOf(InstanceOf(root, parameters[0], types[0], fieldAt), root, field, fieldAt)), returns))]);
                initStatements.Add(new ExprStmt(SystemCall("_RttiField", table, new Const(field.Name, HType.String), RttiTypeInfo(field.Type, fieldAt),
                    new Const((byte)VisibilityOf(field), HType.U8), FieldOffset(root, field, fieldAt), RttiDelegate(address, "_TRttiAddress"),
                    AttributesOf(AttributeListsOf(field.Declaration), fieldAt))));
            }
        }
        if (root.TypeKind is TypeKind.Class or TypeKind.Record)
        {
            var visible = RttiVisibilities(root, CompilerSettings.RttiProperties);
            foreach (var symbol in root.Members?.Symbols ?? [])
            {
                if (symbol is not PropertySymbol { Parameters.Count: 0, IsClassProperty: false, Type: not null } property || !visible[VisibilityOf(property)]) continue;
                var propertyAt = property.Declaration ?? at!;
                initStatements.Add(new ExprStmt(SystemCall("_RttiProperty", table, new Const(property.Name, HType.String), RttiTypeInfo(property.Type, propertyAt),
                    new Const((byte)VisibilityOf(property), HType.U8), PropertyAccess(root, property, write: false, propertyAt),
                    PropertyAccess(root, property, write: true, propertyAt), AttributesOf(AttributeListsOf(property.Declaration), propertyAt))));
            }
        }
        if (root.TypeKind is TypeKind.Class or TypeKind.Record or TypeKind.Interface)
        {
            var visible = root.TypeKind == TypeKind.Interface ? [true, true, true, true] : RttiVisibilities(root, CompilerSettings.RttiMethods);
            foreach (var symbol in root.Members?.Symbols ?? [])
            {
                if (symbol is not RoutineSymbol { Arity: 0 } method || method.IsUnimplementedPartial || method.RoutineKind == RoutineKind.Operator || !visible[VisibilityOf(method)]) continue;
                if (method.IsClassMethod && method.RoutineKind is RoutineKind.Constructor or RoutineKind.Destructor) continue;
                var methodAt = method.Declaration ?? at!;
                int kind = method.RoutineKind switch
                {
                    RoutineKind.Constructor => 2,
                    RoutineKind.Destructor => 3,
                    _ => (method.IsClassMethod ? 4 : 0) + (method.ReturnType is null ? 0 : 1),
                };
                int methodFlags = (method.IsClassMethod ? 1 : 0) | (method.IsStatic ? 2 : 0) | (IsVirtualMethod(method) ? 4 : 0);
                // A constructor's result is the object it makes, of its class.
                var returnType = method.RoutineKind == RoutineKind.Constructor ? root : method.ReturnType;
                Expr invoke = Invoker(root, method, methodAt) is { } invoker ? RttiDelegate(invoker, "_TRttiInvoke") : NullConstant;
                initStatements.Add(new ExprStmt(SystemCall("_RttiMethod", table, new Const(method.Name, HType.String), new Const((byte)kind, HType.U8),
                    new Const((byte)VisibilityOf(method), HType.U8), new Const((byte)methodFlags, HType.U8), RttiTypeInfo(returnType, methodAt), invoke,
                    AttributesOf(AttributeListsOf(method.Declaration), methodAt))));
                foreach (var parameter in method.Parameters)
                {
                    int parameterFlags = parameter.Modifier switch
                    {
                        ParameterModifier.Var => 1,
                        ParameterModifier.Const => 2,
                        ParameterModifier.ConstRef => 2 | 16,
                        ParameterModifier.Out => 32,
                        _ => 0,
                    } | (IsOpenArray(parameter.Type) ? 4 : 0);
                    var parameterType = IsOpenArray(parameter.Type) ? TypeRelations.Root(parameter.Type!).ElementType : parameter.Type;
                    if (parameter.Type is not null && TypeRelations.Root(parameter.Type).TypeKind == TypeKind.ArrayOfConst) parameterType = null;
                    initStatements.Add(new ExprStmt(SystemCall("_RttiParameter", table, new Const(parameter.Name, HType.String), RttiTypeInfo(parameterType, methodAt),
                        new Const((byte)parameterFlags, HType.U8))));
                }
            }
        }
    }

    /// <summary>Which visibilities' members of a kind a type's table holds: {$RTTI}'s where it is declared, a class's ancestor's added unless EXPLICIT.</summary>
    static bool[] RttiVisibilities(TypeSymbol root, string kind)
    {
        var settings = root.Settings ?? CompilerSettings.Default;
        var own = settings.RttiVisibilities(kind);
        bool explicitRtti = settings.RttiIsExplicit;
        if (root.PartDefinitions.Count > 1)
        {
            own = [.. own];
            foreach (var partDef in root.PartDefinitions)
                if (partDef.Type is ClassTypeSyntax cls)
                {
                    var partVis = cls.Keyword.Settings.RttiVisibilities(kind);
                    for (int i = 0; i < own.Length && i < partVis.Length; i++) own[i] |= partVis[i];
                    if (cls.Keyword.Settings.RttiIsExplicit) explicitRtti = true;
                }
        }
        if (explicitRtti || root.TypeKind != TypeKind.Class || root.BaseType is not { } parent) return own;
        var inherited = RttiVisibilities(TypeRelations.Root(parent), kind);
        return [.. own.Select((visible, i) => visible || inherited[i])];
    }

    /// <summary>
    /// A field's offset as Delphi's TRttiField gives it: in its record, Delphi's; in its object, its class's pointer counted,
    /// where the platform put it, which only the backend knows (Lowerer.ClassLayouts.cs' ClassFieldOffset).
    /// </summary>
    Expr FieldOffset(TypeSymbol root, FieldSymbol field, SyntaxNode at) =>
        root.TypeKind != TypeKind.Class ? Int(field.Offset ?? 0) : ClassFieldOffset(root, field, at);

    /// <summary>A member's visibility as System.TypInfo's TMemberVisibility: mvPrivate, mvProtected, mvPublic, mvPublished.</summary>
    static int VisibilityOf(Symbol member) => member.Visibility switch
    {
        Visibility.StrictPrivate or Visibility.Private => 0,
        Visibility.StrictProtected or Visibility.Protected => 1,
        Visibility.Published => 3,
        _ => 2,
    };

    /// <summary>
    /// A type's name with its unit's and its containers': Delphi's QualifiedName; an anonymous subrange of integer constants'
    /// (IsConstantRange) 'Integer', as dcc64 37.0 names such a type argument ('TBox&lt;Integer&gt;', 'TPair&lt;Integer,System.Char&gt;').
    /// </summary>
    string QualifiedNameOf(TypeSymbol type) => IsConstantRange(type) ? "Integer" : (type.Unit?.Name ?? "System") + "." + RttiNameOf(type);

    /// <summary>
    /// A type's name as Delphi's type information, ClassName and TRttiType.Name give it (TO-DO-PAS "Native Pascal: Class Names
    /// of Nested and Generic Classes"): the types it is declared in, then its name, each generic one's type arguments with
    /// their units' names, comma-separated without a space ('TOuter.TInner', 'TBox&lt;System.Integer&gt;',
    /// 'TGenOuter&lt;System.string&gt;.TNested'), as dcc64's (NameParts). A generic instance's name is made as the platform's
    /// specialization names an instantiation (the generics draft's section 12.5; TO-DO-PAS "Native Pascal: Generic Instances'
    /// Names as Runtime Name Patterns"): its definition's runtime name pattern (TBox&lt;{0:d}&gt;, PatternOf) filled by
    /// RuntimeNames.Instance with its type arguments' described names, the names of their entries (QualifiedNameOf's, which
    /// EntryNameOf gives), as the pass fills {N:d}. An anonymous type keeps its display name, but an anonymous subrange of
    /// integer constants is ':2', as dcc64 37.0 names the first such type argument of an instance (TO-DO-PAS "Native Pascal:
    /// The Anonymous Integer Subranges' Instance: Class Variables of T, Shared Code and Names as dcc64's"; TypeInfoOf names a
    /// later one).
    /// </summary>
    string RttiNameOf(TypeSymbol type)
    {
        if (IsConstantRange(type)) return ":2";
        if (type.Name.Length == 0) return TypeRelations.DisplayName(type);
        var parts = NameParts(type, definition: false);
        var described = parts.SelectMany(part => part.Arguments).Select(QualifiedNameOf).ToList();
        var pattern = PatternOf(parts);
        return described.Count == 0 ? pattern : RuntimeNames.Instance(pattern, described, described);
    }

    /// <summary>
    /// The parts of a type's runtime name, the outermost first: each type it is declared in, then its own name, each with the
    /// type arguments it takes. A generic instance's arguments are its definition's and the outer definitions' it is nested in,
    /// so each definition from the innermost takes its own number of them from the end; an outer instance in the chain gives
    /// its own parts (a generic type nested in a generic type, made for the outer type's instance: Binder.NestedGenericOf). Of
    /// a definition (definition: a generic instance's, or the type itself), each generic type takes its type parameters, so that
    /// the parts are its template's, the outer types' parameters before its own, as a template nested in a generic type has them.
    /// </summary>
    static List<(string Name, List<TypeSymbol> Arguments)> NameParts(TypeSymbol type, bool definition)
    {
        var parts = new List<(string Name, List<TypeSymbol> Arguments)>();
        var arguments = type.TypeArguments;
        int left = arguments.Count;
        for (Symbol? symbol = type.GenericDefinition ?? type; symbol is TypeSymbol declared; symbol = declared.Container)
        {
            if (parts.Count > 0 && declared.GenericDefinition is not null)
            {
                parts.InsertRange(0, NameParts(declared, definition));
                break;
            }
            var own = new List<TypeSymbol>();
            if (definition) own.AddRange(declared.TypeParameters);
            else if (declared.Arity > 0 && left >= declared.Arity)
            {
                own.AddRange(arguments.Skip(left - declared.Arity).Take(declared.Arity));
                left -= declared.Arity;
            }
            parts.Insert(0, (declared.Name, own));
        }
        return parts;
    }

    /// <summary>
    /// A runtime name pattern of a name's parts (NameParts; the generics draft's section 12.5): each part's name, a generic one's
    /// followed by {N:d} for each of its type arguments, numbered from the outermost part's first, comma-separated without a space.
    /// </summary>
    static string PatternOf(List<(string Name, List<TypeSymbol> Arguments)> parts)
    {
        var text = new System.Text.StringBuilder();
        int index = 0;
        foreach (var (name, arguments) in parts)
        {
            if (text.Length > 0) text.Append('.');
            text.Append(name);
            if (arguments.Count == 0) continue;
            text.Append('<');
            for (int i = 0; i < arguments.Count; i++) text.Append(i > 0 ? "," : "").Append('{').Append(index++).Append(":d}");
            text.Append('>');
        }
        return text.ToString();
    }

    /// <summary>
    /// A generic definition's runtime name pattern, its template's ClassDef, StructDef or InterfaceDef RuntimeName (the generics
    /// draft's sections 12.5 and 12.11, item 7): RttiNameOf's form with {N:d} for each type argument, numbered over the
    /// template's type parameters, an outer generic type's first ('TBox&lt;{0:d}&gt;', 'TPair&lt;{0:d},{1:d}&gt;',
    /// 'TGenOuter&lt;{0:d}&gt;.TNested', 'TOuter&lt;{0:d}&gt;.TBox&lt;{1:d}&gt;'), which the specialization pass fills with
    /// the arguments' described names (EntryNameOf). Of an instance, its definition's.
    /// </summary>
    static string RuntimeNamePatternOf(TypeSymbol type) => PatternOf(NameParts(type, definition: true));

    /// <summary>
    /// The name of a type's entry in its module's type information (TypeInfoEntry.Name; the generics draft's sections 12.5 and
    /// 12.11, item 7), a runtime name pattern's {N:d}: QualifiedNameOf's, its unit's name before its own ('System.Integer',
    /// 'Unit.TCount', 'Unit.TBox&lt;System.Integer&gt;', an anonymous subrange of integer constants' 'Integer'); of a generic
    /// definition (a generic type, or a type nested in one), a generic entry's, its unit's name before its pattern
    /// ('Unit.TBox&lt;{0:d}&gt;'), which the pass fills as it fills an instance's runtime name.
    /// </summary>
    string EntryNameOf(TypeSymbol type) =>
        type.TypeKind != TypeKind.TypeParameter && type.Name.Length > 0 && (type.Arity > 0 && type.GenericDefinition is null || InGenericDefinition(type))
            ? (type.Unit?.Name ?? "System") + "." + RuntimeNamePatternOf(type) : QualifiedNameOf(type);

    /// <summary>
    /// For tests\PascalSemantics' and tests\FrontendContract's checks: each type's runtime name pattern (RuntimeNamePatternOf), its
    /// entry's name (EntryNameOf), its runtime name (RttiNameOf) and the type arguments that fill its pattern, an outer type's
    /// first, by a lowering of the compilation whose module is not made.
    /// </summary>
    internal static IReadOnlyList<(string Pattern, string Entry, string Name, IReadOnlyList<TypeSymbol> Arguments)> NameForms(PascalCompilation compilation, IReadOnlyList<TypeSymbol> types)
    {
        var lowerer = new Lowerer(compilation);
        var forms = new List<(string Pattern, string Entry, string Name, IReadOnlyList<TypeSymbol> Arguments)>();
        foreach (var type in types)
            forms.Add((RuntimeNamePatternOf(type), lowerer.EntryNameOf(type), lowerer.RttiNameOf(type), NameParts(type, definition: false).SelectMany(part => part.Arguments).ToList()));
        return forms;
    }

    /// <summary>
    /// Whether a type is one of the anonymous subranges of Integer that integer constants give a type parameter
    /// (Binder.ConstantRange: 0..127, 0..32767, 0..2147483647), declared nowhere, a unit's and its program's alike.
    /// </summary>
    bool IsConstantRange(TypeSymbol type) =>
        type is { TypeKind: TypeKind.Subrange, Name.Length: 0, Declaration: null, Low: { } low, High: { } high, BaseType: { } host }
        && low == 0 && (high == sbyte.MaxValue || high == short.MaxValue || high == int.MaxValue) && ReferenceEquals(host, compilation.Types.Integer);

    /// <summary>An ordinal type's System.TypInfo TOrdType, a real type's TFloatType, a byte string's code page; 0 for another type.</summary>
    static int SubKindOf(TypeSymbol root, HType lowered)
    {
        if (root.TypeKind == TypeKind.Real)
            return root.Name switch { "Single" => 0, "Extended" => 2, "Comp" => 3, "Currency" => 4, _ => 1 };
        if (root.TypeKind == TypeKind.String) return root.CodePage ?? 0;
        if (lowered == HType.I8) return 0;
        if (lowered == HType.U8 || lowered == HType.Bool) return 1;
        if (lowered == HType.I16) return 2;
        if (lowered == HType.U16 || lowered == HType.Char) return 3;
        if (lowered == HType.I32) return 4;
        if (lowered == HType.U32) return 5;
        return 0;
    }

    /// <summary>
    /// A function of the RTTI's, its parameters and result a System procedural type's, its body written from its parameters;
    /// named name where given (the same in each build that writes it, Lowerer.PublishedProperties.cs). What it names is no use
    /// of a type that runs its class constructor (UseType). Of a template class, generic with the class's type parameters.
    /// </summary>
    string RttiFunction(string kind, string procedural, Func<ImmutableArray<Expr>, ImmutableArray<HType>, HType, IEnumerable<Stmt>> body, string? name = null,
        ImmutableArray<TypeParameterDef> typeParameters = default)
    {
        var type = (DelegateType)Lower(SystemTypeSymbol(procedural), null);
        name ??= "$rtti." + kind + "." + rttiFunctions++ + "$" + rttiType;
        var context = new FunctionContext(null);
        var saved = current;
        current = context;
        var parameters = type.Parameters.Select((parameter, i) => new Parameter("p" + i, parameter) { ByRef = type.IsByRef(i) }).ToImmutableArray();
        quietUses++;
        ImmutableArray<Stmt> statements;
        try { statements = body([.. parameters.Select(parameter => (Expr)new ParamRef(parameter.Name))], type.Parameters, type.Return).ToImmutableArray(); }
        finally { quietUses--; }
        current = saved;
        functions.Add(new Function(name, FunctionKind.Static, null, parameters, type.Return, [.. context.Locals], new H.Block(statements))
        {
            TypeParameters = typeParameters.IsDefault ? [] : typeParameters,
        });
        return name;
    }

    /// <summary>A function of the RTTI's as a value of the System procedural type it is written for, with type arguments where generic.</summary>
    Expr RttiDelegate(string function, string procedural, ImmutableArray<HType> typeArguments = default) =>
        new MakeDelegate(function, null, Lower(SystemTypeSymbol(procedural), null))
        {
            TypeArguments = typeArguments.IsDefault ? [] : typeArguments,
        };

    /// <summary>The object or the record an untyped pointer gives a function of the RTTI's: an object's reference, a record's place.</summary>
    Expr InstanceOf(TypeSymbol root, Expr instance, HType pointer, SyntaxNode at) =>
        root.TypeKind == TypeKind.Class
            ? Reinterpret(instance, pointer, ClassTypeOf(root, at))
            : new Deref(new H.Convert(instance, new PointerType(Lower(root, at))));

    /// <summary>
    /// A property's reading into a buffer, or writing from one: its field, or its reader or writer called; nil where it has
    /// none. A delegate of the System procedural type given (System.Rtti's _TRttiAccess, or _TPropAccess for System.TypInfo's
    /// published properties), its function named name where given.
    /// </summary>
    Expr PropertyAccess(TypeSymbol root, PropertySymbol property, bool write, SyntaxNode at, string procedural = "_TRttiAccess", string? name = null,
        ImmutableArray<TypeParameterDef> typeParameters = default, ImmutableArray<HType> typeArguments = default)
    {
        var accessor = write ? property.Writer : property.Reader;
        // A field of a procedural type of native code holds code, which a delegate written from the buffer has not of its own:
        // read as its delegate, not written (Lowerer.CodePointers.cs).
        if (write && accessor is FieldSymbol code && IsCodeField(code)) accessor = null;
        if (accessor is not (FieldSymbol or RoutineSymbol)) return procedural == "_TRttiAccess" ? NullConstant : new H.Convert(NullConstant, Lower(SystemTypeSymbol(procedural), at));
        var valueType = Lower(property.Type, at);
        // TypInfo's buffer of a method pointer is a TMethod (GetMethodProp, SetMethodProp; Lowerer.MethodPointers.cs).
        bool asMethod = procedural == "_TPropAccess" && IsMethodPointerType(property.Type);
        var function = RttiFunction(write ? "set" : "get", procedural, (parameters, types, _) =>
        {
            var buffer = new Deref(new H.Convert(parameters[1], new PointerType(asMethod ? Lower(MethodRecord, at) : valueType)));
            Expr Written() => asMethod ? DelegateOfMethod(buffer, valueType, property.Type, at) : buffer;
            Stmt Read(Expr value) => new Assign(buffer, asMethod ? MethodOfDelegate(value, valueType, property.Type, at) : value);
            Expr Instance() => InstanceOf(root, parameters[0], types[0], at);
            if (accessor is FieldSymbol field)
            {
                Expr place = field.IsClassVar ? ClassVarPlace(field, at)
                    : FieldOf(Instance(), RecordOwner(field) ?? ClassOwner(field) ?? root, field, at);
                if (IsUncounted(field, out bool weak))
                {
                    if (!write) return [Read(ReadUncounted(place, field.Type, at))];
                    Expr stored = new H.Convert(Written(), Lower(ObjectType, at));
                    return [weak
                        ? new ExprStmt(new H.Call(SystemFunction("_WeakAssign"), [new H.AddressOf(place), stored]))
                        : new Assign(place, stored)];
                }
                if (write && property.Type is { TypeKind: TypeKind.TypeParameter })
                    return [Hook(ValueHookKind.Assign, place, Written(), at)];
                return [write ? new Assign(place, Written()) : Read(IsCodeField(field) ? CodeFieldValue(place, field, at) : place)];
            }
            var routine = (RoutineSymbol)accessor;
            var arguments = ImmutableArray.CreateBuilder<Expr>();
            if (property.IndexSpecifier is { } index && compilation.GetConstantValue(index) is { } indexValue && routine.Parameters.Count > 0)
                arguments.Add(ConstantValue(indexValue, Lower(routine.Parameters[0].Type, at), at));
            if (write) arguments.Add(Written());
            // A const record or method pointer the writer takes by reference, a place or a temporary (Lowerer.ConstReferences.cs).
            var given = ReferencesFor(routine, arguments.ToArray());
            arguments.Clear();
            arguments.AddRange(given);
            Expr call;
            var methodTypeArgs = TemplateArgumentsOf(routine, at);
            if (TakesObject(routine) || TakesSelf(routine))
            {
                arguments.Insert(0, Instance());
                // A generic record's or class's method lowered once as a template: with its type arguments (Lowerer.RecordTemplates.cs, Lowerer.ClassTemplates.cs).
                call = IsVirtualMethod(routine) ? new VirtualCall(FunctionOf(routine), arguments.ToImmutable()) { TypeArguments = methodTypeArgs }
                    : new H.Call(FunctionOf(routine), arguments.ToImmutable()) { TypeArguments = methodTypeArgs };
            }
            else call = new H.Call(FunctionOf(routine), arguments.ToImmutable()) { TypeArguments = methodTypeArgs };
            return [write ? new ExprStmt(call) : Read(call)];
        }, name, typeParameters);
        return RttiDelegate(function, procedural, typeArguments);
    }

    /// <summary>
    /// A method's call with its arguments' addresses and its result's (TRttiMethod.Invoke): on an object, a class reference
    /// or a record's address; null for a method the RTTI does not call (an interface's, one with an array of const
    /// parameter or a managed record's parameter or result).
    /// </summary>
    string? Invoker(TypeSymbol root, RoutineSymbol method, SyntaxNode at, ImmutableArray<TypeParameterDef> typeParameters = default)
    {
        if (InterfaceOwner(method) is not null || IsManaged(method.ReturnType)) return null;
        foreach (var parameter in method.Parameters)
            if (parameter.Type is { } parameterType && (TypeRelations.Root(parameterType).TypeKind == TypeKind.ArrayOfConst || IsManaged(parameterType))) return null;
        return RttiFunction("invoke", "_TRttiInvoke", (parameters, types, _) =>
        {
            var (instance, args, result) = (parameters[0], parameters[1], parameters[2]);
            var statements = new List<Stmt>();
            var arguments = ImmutableArray.CreateBuilder<Expr>();
            for (int i = 0; i < method.Parameters.Count; i++)
            {
                var parameter = method.Parameters[i];
                Expr address = new ArrayElement(args, Int(i));
                if (parameter.Type is null) arguments.Add(new H.Convert(address, BytePointer));
                else if (IsOpenArray(parameter.Type) && TypeRelations.Root(parameter.Type).ElementType is { } opened)
                {
                    // An open array's argument is a dynamic array of its elements: their address and its High.
                    var arrayType = new ArrayType(Lower(opened, at));
                    var kept = Temporary("array", arrayType);
                    statements.Add(new Assign(new LocalRef(kept), new Deref(new H.Convert(address, new PointerType(arrayType)))));
                    arguments.Add(Coerce(new LocalRef(kept), arrayType, Lower(parameter.Type, at), at));
                    arguments.Add(new Conditional(new Binary(BinaryOp.Eq, new LocalRef(kept), NullConstant), Int(-1),
                        new Binary(BinaryOp.Sub, new H.Convert(new ArrayLength(new LocalRef(kept)), HType.I32), Int(1))));
                }
                else arguments.Add(new Deref(new H.Convert(address, new PointerType(Lower(parameter.Type, at)))));
            }
            Expr? call;
            var methodTypeArgs = TemplateArgumentsOf(method, at);
            if (method.RoutineKind == RoutineKind.Constructor && ClassOwner(method) is { } created)
            {
                // A new object of the class the reference refers to, the constructor run on it (NewThrough, Lowerer.ClassReferences.cs).
                var madeType = ClassTypeOf(created, at);
                var made = new NewThrough(HandleOfPointer(instance, types[0], HandleType(created, at)), ConstructorFunction(method), arguments.ToImmutable());
                statements.Add(new Assign(new Deref(new H.Convert(result, new PointerType(madeType))), made));
                return statements;
            }
            // A destructor HNIR runs, of a class whose root is C#'s System.Object: HNIR's Free of the object, as Obj.Destroy (Lowerer.CSharp.cs).
            if (TypeRelations.IsHnirDestructor(method) && ClassOwner(method) is { } freed)
            {
                statements.Add(new Free(InstanceOf(freed, instance, types[0], at)));
                return statements;
            }
            if (method.RoutineKind == RoutineKind.Destructor && ClassOwner(method) is { } destroyed)
            {
                // BeforeDestruction, the destructor, and the object freed by its FreeInstance, as Free does.
                var kept = new LocalRef(Temporary("object", ClassTypeOf(destroyed, at)));
                statements.Add(new Assign(kept, InstanceOf(destroyed, instance, types[0], at)));
                statements.Add(new ExprStmt(new VirtualCall(FunctionOf(ObjectMethod("BeforeDestruction")), [kept])));
                var all = arguments.ToImmutable().Insert(0, kept);
                statements.Add(new ExprStmt(IsVirtualMethod(method) ? new VirtualCall(FunctionOf(method), all) { TypeArguments = methodTypeArgs }
                    : new H.Call(FunctionOf(method), all) { TypeArguments = methodTypeArgs }));
                statements.Add(new ExprStmt(FreeInstanceCall(kept)));
                return statements;
            }
            if (method.RoutineKind == RoutineKind.Constructor && RecordOwner(method) is { } record)
            {
                // A record's constructor works on a new record, the result.
                var recordType = Lower(record, at);
                var made = new Deref(new H.Convert(result, new PointerType(recordType)));
                statements.Add(new Assign(made, new Default(recordType)));
                statements.Add(new ExprStmt(new H.Call(FunctionOf(method), arguments.ToImmutable().Insert(0, made)) { TypeArguments = methodTypeArgs }));
                return statements;
            }
            if (TakesObject(method))
            {
                var all = arguments.ToImmutable().Insert(0, InstanceOf(root, instance, types[0], at));
                call = IsVirtualMethod(method) ? new VirtualCall(FunctionOf(method), all) { TypeArguments = methodTypeArgs }
                    : new H.Call(FunctionOf(method), all) { TypeArguments = methodTypeArgs };
            }
            else if (TakesClass(method))
            {
                var self = new H.Convert(HandleOfPointer(instance, types[0], HandleType(root, at)), HandleType(ClassOwner(method)!, at));
                var all = arguments.ToImmutable().Insert(0, self);
                call = IsVirtualMethod(method) ? new VirtualCall(FunctionOf(method), all) { TypeArguments = methodTypeArgs }
                    : new H.Call(FunctionOf(method), all) { TypeArguments = methodTypeArgs };
            }
            // A generic record's method lowered once as a template: with its record's instance's type arguments (Lowerer.RecordTemplates.cs).
            else if (TakesSelf(method))
                call = new H.Call(FunctionOf(method), arguments.ToImmutable().Insert(0, InstanceOf(root, instance, types[0], at))) { TypeArguments = methodTypeArgs };
            else call = new H.Call(FunctionOf(method), arguments.ToImmutable()) { TypeArguments = methodTypeArgs };
            statements.Add(method.ReturnType is { } returned
                ? new Assign(new Deref(new H.Convert(result, new PointerType(Lower(returned, at)))), call)
                : new ExprStmt(call));
            return statements;
        }, typeParameters: typeParameters);
    }

    /// <summary>The attribute lists of a type, aggregating across all parts of a partial class in deterministic order.</summary>
    static IEnumerable<AttributeListSyntax> TypeAttributeListsOf(TypeSymbol type, SyntaxNode? fallback)
    {
        if (type.PartDefinitions.Count > 0)
        {
            var combined = new List<AttributeListSyntax>();
            foreach (var part in type.PartDefinitions)
                combined.AddRange(part.Attributes);
            return combined;
        }
        return AttributeListsOf(fallback);
    }

    /// <summary>The attribute lists of a type's, a field's, a property's or a method's declaration.</summary>
    static IEnumerable<AttributeListSyntax> AttributeListsOf(SyntaxNode? declaration)
    {
        if (declaration is TypeDeclarationSyntax type) return type.Attributes;
        if (declaration is VarDeclarationSyntax field) return field.Attributes;
        if (declaration is PropertyDeclarationSyntax property) return property.Attributes;
        if (declaration is RoutineDeclarationSyntax routine) return routine.Attributes;
        return [];
    }

    /// <summary>
    /// The function that makes the Index-th of a declaration's attributes (each its class's object, made by its
    /// constructor with its arguments), nil past the last; nil for a declaration without any. System's own attributes
    /// ([Weak], [Unsafe], [Ref], [Volatile]), which the compiler reads, are not among them, as Delphi's are not.
    /// </summary>
    Expr AttributesOf(IEnumerable<AttributeListSyntax> lists, SyntaxNode? at)
    {
        var attributes = new List<(AttributeSyntax Syntax, TypeSymbol Class, RoutineSymbol Constructor)>();
        foreach (var list in lists)
            foreach (var attribute in list.DescendantNodes<AttributeSyntax>())
                if (compilation.GetSymbol(attribute) is RoutineSymbol constructor && compilation.GetSymbol(attribute.Name) is TypeSymbol made
                    && made.Unit != compilation.System && ClassOwner(constructor) is not null)
                    attributes.Add((attribute, made, constructor));
        if (attributes.Count == 0) return NullConstant;
        var function = RttiFunction("attributes", "_TRttiAttributes", (parameters, types, returns) =>
        {
            var statements = new List<Stmt>();
            for (int i = 0; i < attributes.Count; i++)
            {
                var (syntax, made, constructor) = attributes[i];
                var arguments = ArgumentsFor(constructor.Parameters, [.. syntax.Arguments?.Arguments ?? (IEnumerable<ArgumentSyntax>)[]], syntax);
                var instance = new New(ClassOf(made, syntax), ConstructorFunction(constructor), arguments) { Span = SpanOf(syntax) };
                statements.Add(new If(new Binary(BinaryOp.Eq, parameters[0], Int(i)), H.Block.Of(new Return(new H.Convert(instance, returns))), null));
            }
            statements.Add(new Return(new H.Convert(NullConstant, returns)));
            return statements;
        });
        return RttiDelegate(function, "_TRttiAttributes");
    }
}
