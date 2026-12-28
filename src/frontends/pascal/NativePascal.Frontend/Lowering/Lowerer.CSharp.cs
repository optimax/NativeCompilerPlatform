// A C# library's code from Pascal (TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code"; Documents/architecture/
// pascal-csharp-across-draft.md, sections 8.6 and 8.7, and section 8.11, item 5). What a C# namespace's view declares
// (Binding\CSharpViews.cs) is named by its declarations' HNIR names and never defined: the library's code defines it, and the
// platform's join joins that code after the program's module (Lowerer.LibraryParts). A C# class is HNIR's class of its
// HNIR name, made by HNIR's New with the C# constructor's function (ConstructorFunction), as C#'s new; its methods are called
// by their functions, a virtual one through the object's class, its fields by their own names, its static fields as globals
// of their HNIR names. A C# struct is HNIR's struct, which npas never lays out, its fields named by their own names and its
// methods taking the record by reference, as C#'s this. A C# interface is HNIR's interface, its references counted by HNIR's
// rule by their object's kind (the lifetime lowering's, as for every interface), never through _AddRef or _Release, which its
// table lacks. A C# enumeration is its declared integer, and an array of one HNIR's array of the enumeration (EnumType).
// System.Object, the values' root (TypeSymbol.IsValuesRoot), is HNIR's object slot: an object of a class of either language,
// an interface's reference, a string and a dynamic array convert to it as they are; a primitive value and a record are boxed
// (Box), a C# enumeration's with its enumeration, a Pascal one's as its integer; `is` and `as` take a value out of it by HNIR's
// type test and checked conversion. Obj.Free, System.Object's view's (CSharpViews.ObjectFree), is HNIR's Free where the object
// is not nil, of its class's object or of an object slot; its view's other services (ClassType, ClassName, ClassParent,
// InstanceSize, InheritsFrom, ClassInfo, UnitName, GetInterface) read the descriptor as TObject's do (ObjectServiceCall,
// ObjectClassServiceCall; TO-DO-PAS "Native Pascal: System.Object's Services and Supports of a C# Object"), and a C# object
// given to SysUtils' Supports as its TObject is its bits (CSharpAsObject). `is` and `as` of a C# interface are HNIR's type test and checked
// conversion, as C#'s, with no GUID and no QueryInterface. A Pascal class that lists a C# interface implements it as it does
// its own (TO-DO-PAS "Native Pascal: A Pascal Class Implementing a C# Interface"; the across draft's sections 8.6 and 8.11,
// item 7): ImplementationsOf names the interface's methods by their functions (CSharpInterface) and writes a $intf. thunk
// of the interface's signature (CSharpInterfaceMethod) for a static method, none of IInterface's, which the interface has
// not; the interface's GUID, where its declaration carries one, is a TGUID for Supports and GetInterface.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>HNIR's root class, which C#'s System.Object is in its code.</summary>
    const string ValuesRootClass = "object";

    /// <summary>Whether a symbol is one a C# namespace's view declares, its library's code's.</summary>
    static bool IsCSharp(Symbol symbol) => symbol.Unit?.View is not null;

    /// <summary>The HNIR name of what a symbol of a C# namespace's view declares (NamespaceView.HnirName); null for any other symbol.</summary>
    static string? CSharpName(Symbol symbol) => symbol.Unit?.View?.HnirName(symbol);

    /// <summary>
    /// The Pascal type arguments a C# generic type's instance carries in HNIR order (enclosing types' outer-to-inner, then the
    /// type's own): a nested non-generic type takes its enclosing type's arguments; a nested generic type appends its own.
    /// </summary>
    static ImmutableArray<TypeSymbol> CSharpTypeSymbolsOf(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        var outer = root.Container is TypeSymbol enclosing ? CSharpTypeSymbolsOf(enclosing) : [];
        return root.GenericDefinition is { Arity: > 0 } ? outer.AddRange(root.TypeArguments) : outer;
    }

    /// <summary>
    /// The HNIR type arguments of a C# generic type's instance ("Across" slice 7): empty for a non-generic C# type; otherwise
    /// lowered in HNIR order, enabling the module's GenericTemplates capability and ensuring default constructors for Pascal
    /// classes satisfying C#'s new() constraint.
    /// </summary>
    ImmutableArray<HType> CSharpTypeArgumentsOf(TypeSymbol type, SyntaxNode? at)
    {
        var symbols = CSharpTypeSymbolsOf(type);
        if (symbols.IsEmpty) return [];
        usesTemplates = true;
        var lowered = ImmutableArray.CreateBuilder<HType>(symbols.Length);
        foreach (var symbol in symbols) lowered.Add(Lower(symbol, at));
        if (type.Unit?.View?.DeclarationOf(TypeRelations.Root(type)) is { TypeParameters.IsEmpty: false } declaration)
            EnsureCSharpNewConstraints(declaration.TypeParameters, symbols, at);
        return lowered.MoveToImmutable();
    }

    /// <summary>
    /// The HNIR type arguments of a C# routine call ("Across" slice 7): its enclosing generic type's arguments (outer-to-inner)
    /// followed by its own generic method arguments, enabling GenericTemplates and ensuring default constructors for new().
    /// </summary>
    ImmutableArray<HType> CSharpRoutineTypeArgumentsOf(RoutineSymbol routine, SyntaxNode? at)
    {
        var ownerSymbols = routine.Container is TypeSymbol owner ? CSharpTypeSymbolsOf(owner) : [];
        var methodSymbols = routine.TypeArguments.Count == 0 ? ImmutableArray<TypeSymbol>.Empty : [.. routine.TypeArguments];
        var all = ownerSymbols.AddRange(methodSymbols);
        if (all.IsEmpty) return [];
        usesTemplates = true;
        var lowered = ImmutableArray.CreateBuilder<HType>(all.Length);
        foreach (var symbol in all) lowered.Add(Lower(symbol, at));
        if (routine.Container is TypeSymbol ownerType && ownerType.Unit?.View?.DeclarationOf(TypeRelations.Root(ownerType)) is { TypeParameters.IsEmpty: false } ownerDecl)
            EnsureCSharpNewConstraints(ownerDecl.TypeParameters, ownerSymbols, at);
        if (!methodSymbols.IsEmpty && routine.Unit?.View?.MemberDeclarationOf(routine) is { TypeParameters.IsEmpty: false } memberDecl)
            EnsureCSharpNewConstraints(memberDecl.TypeParameters, methodSymbols, at);
        return lowered.MoveToImmutable();
    }

    /// <summary>The Pascal classes for which a default HNIR constructor wrapper has been emitted for C#'s new() constraint.</summary>
    readonly HashSet<string> csharpDefaultCtors = new(StringComparer.Ordinal);

    /// <summary>
    /// Ensures any Pascal class passed to a C# generic type parameter with the new() constraint has a parameterless HNIR
    /// constructor owned by that class so HNIR verification and generic specialization (new T()) find it.
    /// </summary>
    void EnsureCSharpNewConstraints(ImmutableArray<NlibTypeParameter> parameters, ImmutableArray<TypeSymbol> arguments, SyntaxNode? at)
    {
        for (int i = 0; i < parameters.Length && i < arguments.Length; i++)
            if (parameters[i].Constraints.Any(c => c == "new()"))
                EnsureCSharpDefaultConstructor(arguments[i], at);
    }

    void EnsureCSharpDefaultConstructor(TypeSymbol argument, SyntaxNode? at)
    {
        var root = ClassRoot(argument);
        if (root.TypeKind != TypeKind.Class || IsCSharp(root) || ParameterlessCreate(root) is not { } ctor) return;
        var classType = ClassTypeOf(root, at);
        if (ClassOwner(ctor) == root && !IsVirtualMethod(ctor))
        {
            ConstructorFunction(ctor);
            return;
        }
        if (!classType.TypeArguments.IsEmpty || !csharpDefaultCtors.Add(classType.Name)) return;
        var owner = ClassOwner(ctor)!;
        var function = FunctionOf(ctor);
        Expr self = owner == root ? new ParamRef("Self") : new H.Convert(new ParamRef("Self"), ClassTypeOf(owner, at));
        Expr call = IsVirtualMethod(ctor)
            ? new VirtualCall(function, [self]) { TypeArguments = TemplateArgumentsOf(ctor, at) }
            : new H.Call(function, [self]) { TypeArguments = TemplateArgumentsOf(ctor, at) };
        functions.Add(new Function("$ctor.default." + classType.Name, FunctionKind.Constructor, classType.Name,
            [new Parameter("Self", new ClassType(classType.Name))], HType.Void, [], H.Block.Of(new ExprStmt(call))));
    }

    /// <summary>
    /// The service of System.Object's view a routine is (CSharpViews.ObjectService): Free, ClassType, ClassName, ClassParent,
    /// InstanceSize, InheritsFrom, ClassInfo, UnitName or GetInterface, which ObjectServiceCall and ObjectClassServiceCall lower;
    /// null for any other routine.
    /// </summary>
    static string? ObjectServiceOf(RoutineSymbol routine) =>
        CSharpName(routine) is { } name && name.StartsWith(CSharpViews.ObjectService, StringComparison.Ordinal) ? name[CSharpViews.ObjectService.Length..] : null;

    /// <summary>A C# method's, constructor's or accessor's function, its library's code's; null for a routine of another source.</summary>
    string? CSharpFunction(RoutineSymbol routine)
    {
        if (!IsCSharp(routine)) return null;
        var name = CSharpName(routine);
        // System.Object's Free and services have no function: ObjectCall and ClassMethodCall make them (ObjectServiceCall).
        if (name is null || ObjectServiceOf(routine) is not null) Refuse(routine.Declaration, $"{routine.QualifiedName} of a C# library as a value");
        return functionNames[routine] = name ?? routine.QualifiedName;
    }

    /// <summary>
    /// The object a method of System.Object's view is called on, with its HNIR type: a System.Object value, HNIR's object slot,
    /// converted to the root's class, as C#'s lowering converts it for object's methods (a string's or a box's descriptor answers
    /// the root's virtual methods too); any other as it is, of its type's class (the root's where the call names no object).
    /// </summary>
    (Expr Receiver, HType Type) CSharpReceiver(Expr self, SyntaxNode at)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        var rootClass = new ClassType(ValuesRootClass);
        var type = target is MemberAccessExpressionSyntax member && TypeOf(member.Expression) is { } given ? Lower(given, at)
            : WithObjectOf(target) is { Type: { } with } ? Lower(with, at) : rootClass;
        return type is H.ObjectType ? (new H.Convert(self, rootClass) { Span = SpanOf(at) }, rootClass) : (self, type);
    }

    /// <summary>
    /// A service of System.Object's view called on an object (CSharpViews.ObjectService; the across draft's sections 8.6 and 8.11,
    /// items 6 and 18), each as TObject's reads the descriptor: Free, HNIR's Free where the object is not nil (FreeCSharp);
    /// ClassType, the handle of its class (ClassOf), as TObject's; GetInterface and FieldAddress, TObject's own, given the object's
    /// bits as TObject's, which read it only through the interface tables of its class and its ancestors, and through their type
    /// information's published fields (a C# class's none); Dispatch, System's _ObjectDispatch, the nearest message method called
    /// as TObject's Dispatch calls it, and nothing where there is none, since DefaultHandler is TObject's virtual method, which a
    /// class not under TObject has not. The object a C# class's or a Pascal class's derived from one, or System.Object's value taken
    /// as the root's class (CSharpReceiver).
    /// </summary>
    Expr ObjectServiceCall(string service, Expr self, ImmutableArray<Stmt> setup, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        if (service == "Free") return FreeCSharp(self, setup, at);
        var (receiver, type) = CSharpReceiver(self, at);
        Expr AsObject() => Reinterpret(receiver, type, Lower(ObjectType, at));
        Expr call = service switch
        {
            "ClassType" => new H.Convert(new ClassOf(receiver), new ClassHandleType(ValuesRootClass)),
            "GetInterface" or "FieldAddress" => new H.Call(FunctionOf(ObjectMethod(service)), arguments.Insert(0, AsObject())),
            "Dispatch" => new H.Call(SystemFunction("_ObjectDispatch"), arguments.Insert(0, AsObject())),
            _ => Refused(at, $"System.Object's {service} on an object"),
        };
        call = call with { Span = SpanOf(at) };
        return setup.IsEmpty ? call : new Sequence(setup, call);
    }

    /// <summary>
    /// A class service of System.Object's view called on a C# class's reference, a class's, an object's class's or a class
    /// reference's (CSharpViews.ObjectService; the across draft's sections 8.6 and 8.11, items 6 and 18), each as TObject's reads
    /// the descriptor: ClassName its runtime name, ClassParent its base's (nil above System.Object), InstanceSize its word -16 and
    /// ClassInfo its type information (nil for a C# class), as HNIR's reads of it; UnitName, InheritsFrom, MethodAddress and
    /// MethodName TObject's own, given the handles through a pointer as TClass's, which read the type information ('' and no
    /// published method without it) and walk the parents.
    /// </summary>
    Expr ObjectClassServiceCall(string service, Expr handle, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        var classType = Lower(SystemTypeSymbol("TClass"), at);
        Expr AsClass(Expr reference) => new H.Convert(new H.Convert(reference, VoidPointer), classType);
        Expr call = service switch
        {
            "ClassName" => new ClassHandleCall(ClassHandleOp.Name, [handle]),
            "ClassParent" => new H.Convert(new ClassHandleCall(ClassHandleOp.Parent, [handle]), new ClassHandleType(ValuesRootClass)),
            "InstanceSize" => new ClassHandleCall(ClassHandleOp.InstanceSize, [handle]),
            "ClassInfo" => new ClassHandleCall(ClassHandleOp.TypeInfo, [handle]),
            "UnitName" => new H.Call(FunctionOf(ObjectMethod("UnitName")), [AsClass(handle)]),
            "InheritsFrom" when arguments.Length == 1 => new H.Call(FunctionOf(ObjectMethod("InheritsFrom")), [AsClass(handle), AsClass(arguments[0])]),
            "MethodAddress" or "MethodName" when arguments.Length == 1 => new H.Call(FunctionOf(ObjectMethod(service)), [AsClass(handle), arguments[0]]),
            _ => Refused(at, $"System.Object's {service} on a class"),
        };
        return call with { Span = SpanOf(at) };
    }

    /// <summary>
    /// A class's handle as System's TClass, which its type information and its System.Rtti table hold: as it is for a class under
    /// TObject; through void* for a class under none, a C# class or a Pascal class derived from one (the across draft's section 8.6,
    /// "The class side"), as InheritsFrom's handles are given (ObjectClassServiceCall).
    /// </summary>
    Expr AsTClass(Expr handle, TypeSymbol root, HType classType) =>
        TypeRelations.DescendsFrom(root, ObjectType) ? new H.Convert(handle, classType) : new H.Convert(new H.Convert(handle, VoidPointer), classType);

    /// <summary>
    /// The ancestor a class's type information and System.Rtti table name: none where it is a C# class, which has no Pascal type
    /// information, so that TypInfo's and System.Rtti's walks up the parents end at the first Pascal class under it (the across
    /// draft's section 8.6, "The class side").
    /// </summary>
    static TypeSymbol? DescribedAncestor(TypeSymbol root) =>
        root.BaseType is { } ancestor && TypeRelations.Root(ancestor) is var parent && !IsCSharp(parent) ? parent : null;

    /// <summary>
    /// The first Pascal class under a C# class (the across draft's section 8.6, "Overrides"; TO-DO-PAS "Native Pascal: Overrides of C#
    /// Virtual Methods"): for each C# abstract method that no C# class from its parent up overrides and that it does not override
    /// itself, an override of its own that raises EAbstractError where the program uses SysUtils, else stops with runtime error 210,
    /// as a Pascal abstract method's body does (LowerFunction), so that a call from C# code meets Pascal's error where the abstract
    /// slot would trap; a Pascal class under it overrides that one in turn. An abstract method Pascal cannot use (a generic one, one
    /// of a type it has not) has none, since no Pascal class can override it either.
    /// </summary>
    void AbstractFills(TypeSymbol root, string className)
    {
        if (root.BaseType is not { } parent || !IsCSharp(TypeRelations.Root(parent))) return;
        var overrides = (root.Members?.Symbols ?? []).OfType<RoutineSymbol>().Where(method => method.IsOverride).ToList();
        int guard = 0;
        for (TypeSymbol? current = TypeRelations.Root(parent); current is not null && guard < 256; current = current.BaseType is { } next ? TypeRelations.Root(next) : null, guard++)
            foreach (var method in (current.Members?.Symbols ?? []).OfType<RoutineSymbol>().ToList())
            {
                if (method is { IsAbstract: true, IsClassMethod: false, Arity: 0 } && current.Unit?.View is { } view && view.NotUsableOf(method) is null
                    && CSharpName(method) is { } function
                    && !overrides.Any(own => string.Equals(own.Name, method.Name, StringComparison.OrdinalIgnoreCase) && TypeRelations.SameSignature(own, method)))
                {
                    var name = "$abstract." + className + "." + function;
                    var signature = InterfaceSignature(method, name, className);
                    var stop = new ExprStmt(new H.Call(AbstractErrorFunction(), []));
                    functions.Add(signature with
                    {
                        Kind = FunctionKind.Virtual, Owner = className, IsAbstract = false, Overrides = function,
                        Parameters = signature.Parameters.SetItem(0, new Parameter("Self", new ClassType(className))),
                        Body = signature.Return == HType.Void ? H.Block.Of(stop) : H.Block.Of(stop, new Return(new Default(signature.Return))),
                    });
                }
                if (method.IsOverride) overrides.Add(method);
            }
    }

    /// <summary>A C# class's HNIR class, its library's code's, object for System.Object; null for a class of another source.</summary>
    string? CSharpClass(TypeSymbol root)
    {
        if (!IsCSharp(root)) return null;
        return classNames[root] = root.IsValuesRoot ? ValuesRootClass : CSharpName(root) ?? root.Name;
    }

    /// <summary>A C# class's HNIR ClassType, with its generic type arguments where constructed; null for a class of another source.</summary>
    ClassType? CSharpClassType(TypeSymbol root, SyntaxNode? at)
    {
        if (!IsCSharp(root) || root.TypeKind != TypeKind.Class) return null;
        var name = CSharpClass(root)!;
        var args = CSharpTypeArgumentsOf(root, at);
        return args.IsEmpty ? new ClassType(name) : new ClassType(name) { TypeArguments = args };
    }

    /// <summary>
    /// A C# interface's HNIR interface, its library's code's; null for an interface of another source. Its methods are named by
    /// their functions, which a Pascal class's implementations of it name (ImplementationsOf), and its GUID, where its declaration
    /// carries one, is a TGUID as a Pascal interface's is (InterfaceGuid, for Supports and GetInterface).
    /// </summary>
    string? CSharpInterface(TypeSymbol root)
    {
        if (!IsCSharp(root)) return null;
        var name = interfaceNames[root] = CSharpName(root) ?? root.Name;
        foreach (var symbol in TypeRelations.InterfaceMembers(root))
            if (symbol is RoutineSymbol { Arity: 0 } method && CSharpName(method) is { } function) functionNames.TryAdd(method, function);
        if (GuidOf(root) is { } guid) guids.Add((name, guid));
        return name;
    }

    /// <summary>A C# interface's HNIR InterfaceType, with its generic type arguments where constructed; null for an interface of another source.</summary>
    InterfaceType? CSharpInterfaceType(TypeSymbol root, SyntaxNode? at)
    {
        if (!IsCSharp(root) || root.TypeKind != TypeKind.Interface) return null;
        var name = interfaceNames.TryGetValue(root, out var known) ? known : CSharpInterface(root)!;
        var args = CSharpTypeArgumentsOf(root, at);
        return args.IsEmpty ? new InterfaceType(name) : new InterfaceType(name) { TypeArguments = args };
    }

    /// <summary>
    /// A C# interface's method's signature, which a Pascal class's thunk for it takes ($intf., FinishInterfaces): its parameters
    /// and result as the view's types lower, as the C# function's are, kept with the interfaces' methods under <paramref name="key"/>
    /// (which includes interface type arguments for generic C# interfaces) but not added to the module, whose function the library's
    /// code defines (the across draft's section 8.6). Nothing for a method of another source.
    /// </summary>
    void CSharpInterfaceMethod(RoutineSymbol method, string? key = null)
    {
        if (!IsCSharp(method) || InterfaceOwner(method) is not { } owner) return;
        var name = functionNames[method];
        var slot = key ?? name;
        if (!interfaceMethods.ContainsKey(slot)) interfaceMethods[slot] = InterfaceSignature(method, name, InterfaceTypeOf(owner, method.Declaration));
    }

    /// <summary>
    /// A C# struct's layout: HNIR's struct of its HNIR name (with its generic type arguments where constructed), its library's
    /// code's, laid out by the platform, each field the struct's of its own name; null for a record of another source.
    /// </summary>
    RecordLayout? CSharpStruct(TypeSymbol root, SyntaxNode? at)
    {
        if (!IsCSharp(root)) return null;
        var args = CSharpTypeArgumentsOf(root, at);
        var structType = args.IsEmpty ? new StructType(CSharpName(root) ?? root.Name) : new StructType(CSharpName(root) ?? root.Name) { TypeArguments = args };
        var layout = new RecordLayout(structType);
        foreach (var field in root.Fields) layout.Places[field] = new FieldPlace(CSharpName(field) ?? field.Name, null);
        records[root] = layout;
        return layout;
    }

    /// <summary>A C# enumeration's integer, its declaration's underlying type; null for a type of another source.</summary>
    static PrimitiveType? CSharpInteger(TypeSymbol root) =>
        root.TypeKind == TypeKind.Enumeration && root.Unit?.View?.DeclarationOf(root)?.Underlying is PrimitiveType integer ? integer : null;

    /// <summary>A C# enumeration's HNIR type, EnumType of its HNIR name over its integer; null for a type of another source.</summary>
    static EnumType? CSharpEnum(TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type) is var root && CSharpInteger(root) is { } integer && CSharpName(root) is { } name ? new EnumType(name, integer) : null;

    /// <summary>
    /// An object of a class not under TObject, a C# class's or a Pascal class's derived from one, given as a TObject, which the
    /// binder takes only for SysUtils' two Supports of an object (Binder's TakenForObject; the across draft's sections 8.6 and
    /// 8.11, items 6 and 18): its bits, as Supports reads it only through GetInterface, a descriptor service; null for any other
    /// conversion.
    /// </summary>
    Expr? CSharpAsObject(Expr value, TypeSymbol? from, HType to, SyntaxNode at) =>
        from is not null && TypeRelations.Root(from) is { TypeKind: TypeKind.Class } given && (IsCSharp(given) || TypeRelations.HasCSharpAncestor(given)) && !given.IsValuesRoot
        && to is ClassType target && target.Name == ClassOf(ObjectType, at) && !TypeRelations.DescendsFrom(given, ObjectType)
            ? Reinterpret(value, Lower(from, at), to) : null;

    /// <summary>A value of a C# enumeration boxed into System.Object, its box keeping its enumeration (`O is Color`); null for another value.</summary>
    static Expr? CSharpBox(Expr value, TypeSymbol? from, HType to, SyntaxNode at) =>
        to is H.ObjectType && CSharpEnum(from) is { } enumeration ? new Box(value) { Enum = enumeration, Span = SpanOf(at) } : null;

    /// <summary>
    /// A value of one HNIR type as System.Object's object slot or out of it: a reference as it is, a primitive value or a struct
    /// boxed; a reference out of it by HNIR's checked conversion; null for any other conversion.
    /// </summary>
    static Expr? ObjectSlotConversion(Expr value, HType from, HType to, SyntaxNode at)
    {
        if (to is H.ObjectType)
            return from switch
            {
                NullType => value,
                ClassType or InterfaceType or StringType or ArrayType => new H.Convert(value, to) { Span = SpanOf(at) },
                PrimitiveType or StructType => new Box(value) { Span = SpanOf(at) },
                _ => null,
            };
        return from is H.ObjectType && to is ClassType or InterfaceType ? new H.Convert(value, to) { Span = SpanOf(at) } : null;
    }

    /// <summary>
    /// A constant given to C#'s System.Object, boxed as C# boxes its literal: an enumeration's value as its enumeration's (a C#
    /// one's with its enumeration), an integer as an Integer where it fits, else as an Int64 or a UInt64, a real as a Double, a
    /// Boolean and a character as themselves, a string as itself.
    /// </summary>
    Expr ObjectConstant(object value, ExpressionSyntax expression)
    {
        var type = TypeOf(expression);
        if (type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Enumeration)
            return Coerce(ConstantValue(value, Lower(type, expression), expression), type, HType.Object, expression);
        HType? own = value switch
        {
            long integer => integer is >= int.MinValue and <= int.MaxValue ? HType.I32 : HType.I64,
            ulong => HType.U64,
            double => HType.F64,
            bool => HType.Bool,
            char => HType.Char,
            string => HType.String,
            _ => null,
        };
        if (own is null) return Refused(expression, "this constant as a System.Object");
        return ObjectSlotConversion(ConstantValue(value, own, expression), own, HType.Object, expression) ?? Refused(expression, "this constant as a System.Object");
    }

    /// <summary>
    /// X is T where a C# interface takes part: X is I, I a C# interface, HNIR's type test, false for nil, as C#'s is; Intf is C,
    /// Intf a C# interface's reference, its object's class tested through the object slot, since it is no TObject. Null for
    /// any other test.
    /// </summary>
    Expr? CSharpIs(BinaryExpressionSyntax binary)
    {
        if (SymbolOf(binary.Right) is not TypeSymbol tested) return null;
        if (IsInterfaceType(tested) && IsCSharp(TypeRelations.Root(tested)))
            return new TypeTest(LowerExpression(binary.Left), Lower(tested, binary)) { Span = SpanOf(binary) };
        if (IsClassType(tested) && TypeOf(binary.Left) is { } left && IsInterfaceType(left) && IsCSharp(TypeRelations.Root(left)))
        {
            UseType(tested);
            return Once(new H.Convert(LowerExpression(binary.Left), HType.Object), HType.Object, instance =>
                new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, instance, NullConstant), InstanceTest(instance, tested, binary))) with { Span = SpanOf(binary) };
        }
        return null;
    }

    /// <summary>X as I, I a C# interface: HNIR's checked conversion, as C#'s cast, nil as nil; null for any other.</summary>
    Expr? CSharpAs(BinaryExpressionSyntax binary) =>
        SymbolOf(binary.Right) is TypeSymbol asked && IsInterfaceType(asked) && IsCSharp(TypeRelations.Root(asked))
            ? new H.Convert(LowerExpression(binary.Left), Lower(asked, binary)) { Span = SpanOf(binary) } : null;

    /// <summary>
    /// Obj.Free of a C# object, System.Object's view's (CSharpViews.ObjectFree), as C#'s Object.Free: a call of $free.&lt;class&gt;
    /// (FreeFunctionOf), HNIR's Free where it is not nil, of the object's own class where the call names it, else of an object slot.
    /// </summary>
    Expr FreeCSharp(Expr instance, ImmutableArray<Stmt> setup, SyntaxNode at)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        var receiverSymbol = target is MemberAccessExpressionSyntax member ? TypeOf(member.Expression) : null;
        if (receiverSymbol is { IsCountedClass: true })
            return setup.IsEmpty ? new Sequence([new ExprStmt(instance)], Int(0)) : new Sequence([.. setup, new ExprStmt(instance)], Int(0));
        var type = receiverSymbol is not null ? Lower(receiverSymbol, at) : HType.Object;
        if (type is not (ClassType or H.ObjectType))
        {
            instance = new H.Convert(instance, HType.Object);
            type = HType.Object;
        }
        Expr call = new H.Call(FreeFunctionOf(type), [instance]) { Span = SpanOf(at) };
        return setup.IsEmpty ? call : new Sequence([.. setup, new ExprStmt(call)], Int(0));
    }

    /// <summary>
    /// Obj.Destroy, or Destroy named bare in a method, of a destructor HNIR runs (TypeRelations.IsHnirDestructor: System.Object's
    /// view's Destroy, CSharpViews.ObjectDestroy, or a Pascal class's derived from a C# class; the across draft's sections 8.6,
    /// "Destruction", and 8.11, item 19): HNIR's Free of the object without the test for nil, as Delphi's call of a destructor
    /// frees it ($destroy.&lt;class&gt;, FreeFunctionOf), which runs its classes' destructors, derived to base, releases its counted
    /// fields and frees its memory. Its inherited call at a destructor's end is nothing (ObjectCall).
    /// </summary>
    Expr DestroyCall(Expr self, ImmutableArray<Stmt> setup, SyntaxNode at)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        var receiverSymbol = target is MemberAccessExpressionSyntax member ? TypeOf(member.Expression) : null;
        var (receiver, type) = CSharpReceiver(self, at);
        if (receiverSymbol is { IsCountedClass: true })
            return setup.IsEmpty ? new Sequence([new ExprStmt(receiver)], Int(0)) : new Sequence([.. setup, new ExprStmt(receiver)], Int(0));
        if (type is not (ClassType or H.ObjectType))
        {
            receiver = new H.Convert(receiver, HType.Object);
            type = HType.Object;
        }
        Expr call = new H.Call(FreeFunctionOf(type, unlessNil: false), [receiver]) { Span = SpanOf(at) };
        return setup.IsEmpty ? call : new Sequence([.. setup, new ExprStmt(call)], Int(0));
    }

    /// <summary>The $free.&lt;class&gt; and $destroy.&lt;class&gt; functions made, by name (FreeFunctionOf).</summary>
    readonly HashSet<string> csharpFrees = new(StringComparer.Ordinal);

    /// <summary>
    /// $free.&lt;class&gt;, the free of a C# class's object, or $free.object of System.Object's object slot: HNIR's Free where the
    /// object is not nil, which runs its classes' destructors (~C()), releases its counted fields and frees its memory, and of an
    /// object slot leaves a counted value (a string, an array, a box) to its count (the across draft's section 8.6); without the
    /// test for nil (<paramref name="unlessNil"/> false), $destroy.&lt;class&gt;, Obj.Destroy's (DestroyCall).
    /// </summary>
    string FreeFunctionOf(HType type, bool unlessNil = true)
    {
        var name = (unlessNil ? "$free." : "$destroy.") + (type is ClassType named ? named.ToString() : ValuesRootClass);
        if (csharpFrees.Add(name))
        {
            var instance = new ParamRef("instance");
            functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("instance", type)], HType.Void, [], unlessNil
                ? H.Block.Of(new If(new Binary(BinaryOp.Ne, instance, NullConstant), H.Block.Of(new Free(instance)), null))
                : H.Block.Of(new Free(instance))));
        }
        return name;
    }
}
