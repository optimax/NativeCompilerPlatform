// Classes (TO-DO-PAS "Native Pascal: Classes"). A class is an HNIR native class: its objects are references, zeroed when
// made and freed by the program, as Delphi's are, its fields the class's fields, its ancestor HNIR's base. A method is a
// function whose first parameter is Self, the object: a static method a static function, a virtual, dynamic or abstract
// one and its overrides HNIR's virtual functions, called through the object's class except by inherited (an abstract one
// stops the program with runtime error 210, as Delphi does without SysUtils). Every virtual method of a class the program
// names is lowered with it, so that a call through an ancestor finds the override of the object's class. A constructor
// called on a class type makes an object (HNIR's New, TObject's construction roles around the constructor: AfterConstruction,
// and the object destroyed where they raise), the object being the call's value; called on an object (inherited Create,
// Obj.Create) it runs on that object as a method, followed by the object's AfterConstruction where it is not called on Self
// nor by inherited (ConstructedOnObject). A destructor called by inherited runs as a method; called any other way it runs
// BeforeDestruction, itself, then HNIR's Free, which frees the object and releases its counted fields (Delphi's
// FreeInstance). `is` is HNIR's type test, nil being no object; `as` and a typecast to a class are HNIR's conversion,
// which stops the program where the object is not of the class.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    readonly Dictionary<TypeSymbol, string> classNames = [];
    readonly List<ClassDef> classes = [];
    /// <summary>The program's classes' HNIR classes by name, as DefineClass makes them.</summary>
    readonly Dictionary<string, ClassDef> classDefinitions = new(StringComparer.Ordinal);
    /// <summary>Each class's type information's global, by its HNIR class's name (ClassDef.TypeInfo).</summary>
    readonly Dictionary<string, string?> classTypeInfos = new(StringComparer.Ordinal);

    /// <summary>The class a method, a property or a field belongs to (a class helper's method or property its class's); null for any other symbol.</summary>
    static TypeSymbol? ClassOwner(Symbol symbol) =>
        (HelperOwner(symbol) ?? symbol.Container as TypeSymbol) is { } owner && TypeRelations.Root(owner).TypeKind == TypeKind.Class ? TypeRelations.Root(owner) : null;

    static bool IsClassType(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Class;

    /// <summary>Whether a routine is a class's method that works on an object: not a class method or a static one.</summary>
    static bool TakesObject(RoutineSymbol routine) => ClassOwner(routine) is not null && !routine.IsClassMethod && !routine.IsStatic;

    /// <summary>Whether a class's method is called through the object's class: virtual, dynamic, abstract or an override.</summary>
    static bool IsVirtualMethod(RoutineSymbol routine) =>
        ClassOwner(routine) is not null && (routine.IsVirtual || routine.IsOverride || routine.IsAbstract);

    static string AllocatorOf(string className) => className + ".$new";

    /// <summary>A class's HNIR class, defined when first named (its ancestor's first); its virtual methods are lowered with it.</summary>
    string ClassOf(TypeSymbol type, SyntaxNode? at)
    {
        // A distinct class type (TDistinct = type TA) is its original's class at run time, as dcc64 37.0's: TDistinct.ClassName
        // is 'TA', an object of TA is TDistinct (TypeSymbol.IsDistinctClass; ClassRoot).
        var root = ClassRoot(type);
        if (classNames.TryGetValue(root, out var name)) return name;
        // A C# class: its library's code's, never defined here (Lowerer.CSharp.cs).
        if (CSharpClass(root) is { } csharp) return csharp;
        // A generic class's instance that its template takes, and the definition in its template: the template's class, whose type
        // arguments ClassTypeOf gives where HNIR's form takes them (Lowerer.ClassTemplates.cs).
        if (ClassTemplateInstance(root, at) is { } instance) return instance.Name;
        // The methods named for its virtual table and its interfaces are no use of the class (Lowerer.ClassConstructors.cs).
        definingClasses++;
        try { return DefineClass(root, at); }
        finally { definingClasses--; }
    }

    /// <summary>ClassOf's class, not defined before.</summary>
    string DefineClass(TypeSymbol root, SyntaxNode? at)
    {
        var name = ModuleName(root);
        classNames[root] = name;
        // Its ancestor's class; a generic class's instance that its template takes, the template with the instance's type arguments
        // (Lowerer.ClassTemplates.cs).
        var baseType = root.BaseType is { } ancestor ? ClassTypeOf(ancestor, at) : null;
        string? baseName = baseType?.Name;
        // Its own fields in declaration order, which the platform lays out (Lowerer.ClassLayouts.cs).
        var fields = ClassLayoutOf(root, at).Fields;
        // A [Weak] reference is given up when the object is freed (Lowerer.WeakReferences.cs). A field of a managed record, or
        // of a record whose fields dcc64 releases from the last, is ended by its struct's finalizer, which the platform calls
        // when the object is freed, its fields from the last (Lowerer.ManagedArrays.cs' FinalizedElement).
        foreach (var field in root.Fields)
        {
            if (IsUncounted(field, out bool weak) && weak)
            {
                weakFields.Add((name, field.Name));
                // What the class's destructor calls to give the field up (Lowerer.WeakReferences.cs' FinishFree), lowered now.
                SystemFunction("_WeakAssign");
            }
            if (field.Type is { } fieldType && TypeRelations.Root(fieldType).TypeKind is TypeKind.Record or TypeKind.Array)
                FinalizedElement(fieldType, Lower(fieldType, field.Declaration ?? at), field.Declaration ?? at);
        }
        rootClass ??= baseName is null ? name : null;
        // Its interfaces, and each method's implementation, its ancestors' included (Lowerer.Interfaces.cs); its COM tables'
        // QueryInterface where its objects are COM objects that implement IInterface (Lowerer.Com.cs); the slots of its tables,
        // as dcc64 37.0 shares its interfaces' pointers (ListedSlots, and WithComQuery's for the interfaces it adds).
        var (interfaces, constructedInterfaces, implementations, slots) = WithComQuery(name, baseName, ImplementationsOf(root, at), ListedSlots(root, at));
        // Its name at run time, Delphi's ClassName, which TObject.ClassName reads from its descriptor: the classes it is declared in
        // before its own, a generic one's type arguments with their units' names ('TOuter.TInner', 'TBox<System.Integer>';
        // Lowerer.Rtti.cs' RttiNameOf; Documents/architecture/object-model-v1-draft.md, section 4.6). A class declared sealed is
        // HNIR's sealed class, against which a type test, a cast and a handler compare the object's class once (TO-DO-PAS
        // "Native Pascal: Delphi's sealed Classes as HNIR's Sealed Classes"; the binder's E2353 refuses a class derived from it).
        var definition = new ClassDef(name, baseName, fields, interfaces)
        {
            Span = SpanOf(root.Declaration), Implementations = implementations, RuntimeName = RttiNameOf(root), Sealed = root.IsSealed, Counted = root.IsCountedClass,
            Slots = [.. interfaces.Where(i => slots.ContainsKey(i)).Select(i => new InterfaceSlot(i, slots[i]))],
            BaseTypeArguments = baseType is null ? [] : baseType.TypeArguments,
            ConstructedInterfaces = constructedInterfaces,
        };
        classes.Add(definition);
        classDefinitions[name] = definition;
        // Its type information, which every class has, as in Delphi 13, and TObject.ClassInfo reads from its descriptor
        // (ClassDef.TypeInfo, FinishClassData; Lowerer.PublishedProperties.cs): a class of a unit given as a .nlib, but a generic
        // one's instance, has its unit's code make it, under the name that code gives it (its unit's name without the prefix of
        // a unit of one name from two modules, UnitSymbol.CodePrefix, which TypeIdentity has). Another's, the global its entry
        // names, which its initializer fills, listed among the module's data initializers (Lowerer.TypeInfo.cs' TypeInfoGlobal).
        if (FromLibrary(root) && root.GenericDefinition is null)
            classTypeInfos[name] = root.Unit!.Library!.Code.Classes.FirstOrDefault(c => c.Name == name)?.TypeInfo ?? TypeInfoName(root);
        else
        {
            classTypeInfos[name] = TypeInfoGlobal(root, root.Declaration);
            QueueRtti(root);
        }
        // A generic method is lowered for each of its instances, or once as a generic virtual template (Lowerer.InterfaceTemplates.cs);
        // a message method for its class's message table (Lowerer.Messages.cs).
        foreach (var symbol in root.Members?.Symbols ?? [])
            if (symbol is RoutineSymbol method && ((IsVirtualMethod(method) || method.MessageId is not null) && method.Arity == 0
                || IsVirtualMethod(method) && method.Arity > 0 && IsGenericVirtualTemplate(method)))
                FunctionOf(method);
        LowerGenericMethods(root);
        // Under a C# class, an override raising EAbstractError for each C# abstract method nothing overrides (Lowerer.CSharp.cs).
        AbstractFills(root, name);
        return name;
    }

    /// <summary>
    /// Each class's descriptor data, once every function is lowered (Documents/architecture/object-model-v1-draft.md, sections 4.2,
    /// 4.7 and 4.8): its type information's global (ClassDef.TypeInfo), its message table (ClassDef.Messages, Lowerer.Messages.cs)
    /// and the interfaces it delegates to a property of an interface type (ClassDef.Delegations, Lowerer.Delegation.cs), which
    /// HNIR's TypeInfo, Dispatch and GetInterface read.
    /// </summary>
    void FinishClassData()
    {
        var symbols = new Dictionary<string, TypeSymbol>(StringComparer.Ordinal);
        foreach (var pair in classNames)
            if (!IsCSharp(pair.Key)) symbols.TryAdd(pair.Value, pair.Key);
        for (int i = 0; i < classes.Count; i++)
        {
            if (libraryTemplateClasses.Contains(classes[i].Name)) continue;
            if (!symbols.TryGetValue(classes[i].Name, out var root)) continue;
            classes[i] = classes[i] with
            {
                TypeInfo = classTypeInfos.GetValueOrDefault(classes[i].Name),
                Messages = MessagesOf(root, classes[i].Name),
                Delegations = DelegationsFor(root, classes[i].Name),
            };
            classDefinitions[classes[i].Name] = classes[i];
        }
    }

    /// <summary>The virtual method a method overrides: the nearest ancestor's of its name and parameters; null for none.</summary>
    static RoutineSymbol? Overridden(RoutineSymbol method)
    {
        if (!method.IsOverride || ClassOwner(method) is not { } owner) return null;
        for (var ancestor = owner.BaseType; ancestor is not null; ancestor = TypeRelations.Root(ancestor).BaseType)
            foreach (var symbol in TypeRelations.Root(ancestor).Members?.Find(method.Name) ?? [])
                if (symbol is RoutineSymbol candidate && IsVirtualMethod(candidate) && TypeRelations.SameSignature(candidate, method)) return candidate;
        return null;
    }

    /// <summary>TObject's method of the name (AfterConstruction, BeforeDestruction), which the lowering calls itself.</summary>
    RoutineSymbol ObjectMethod(string name)
    {
        foreach (var symbol in compilation.System.Interface.Find("TObject") ?? [])
            if (symbol is TypeSymbol { Members: { } members })
                foreach (var member in members.Find(name) ?? [])
                    if (member is RoutineSymbol routine) return routine;
        throw new InvalidOperationException("the System unit's TObject has no " + name);
    }

    /// <summary>
    /// Whether a destructor's call is TObject's Destroy on a TObject (O.Destroy of a TObject O, a bare Destroy in TObject's own
    /// methods, TObject.Free's), which may be given an object whose class is not under TObject (ObjectCall).
    /// </summary>
    bool OnTObject(RoutineSymbol destructor, SyntaxNode target)
    {
        if (ClassOwner(destructor) is not { } owner || TypeRelations.Root(owner) != TypeRelations.Root(ObjectType)) return false;
        var receiver = target is MemberAccessExpressionSyntax member ? TypeOf(member.Expression)
            : WithObjectOf(target) is { } with ? with.Type : MethodType();
        return receiver is not null && TypeRelations.Root(receiver) == TypeRelations.Root(ObjectType);
    }

    /// <summary>
    /// A call of a class's method on an object: the object R.M is called on, Self for a bare name in a method; through the
    /// object's class for a virtual method unless by inherited. A constructor called on a class type makes an object.
    /// </summary>
    Expr ObjectCall(RoutineSymbol routine, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        bool inherited = target is InheritedExpressionSyntax;
        var owner = ClassOwner(routine)!;
        if (routine.RoutineKind == RoutineKind.Constructor && target is MemberAccessExpressionSyntax { Expression: var qualifier } && SymbolOf(qualifier) is TypeSymbol created)
        {
            // T.Create in an instance's body whose T, of the constructor constraint, is given a type that is no class (Integer,
            // string, a pointer, a real, a set, a static array, TClass): T's default value, no constructor run, as dcc64 37.0
            // makes it (TO-DO-PAS "Native Pascal: T.Create of a Type Parameter With the constructor Constraint Given Integer").
            if (TypeRelations.Root(created).TypeKind != TypeKind.Class) return new H.Default(Lower(created, at)) { Span = SpanOf(at) };
            // Given a class: the class's own Create of no parameters, the nearest up its ancestry (ParameterlessCreate), where
            // the body was bound to its constraint's (TObject's, TFoo's), as dcc64 37.0 runs it.
            if (arguments.IsEmpty && compilation.GetSymbol(qualifier) is TypeSymbol { TypeKind: TypeKind.TypeParameter } && ParameterlessCreate(created) is { } own)
                routine = own;
            return NewObject(created, routine, arguments, at);
        }
        // A constructor called on a class reference, or bare in a class method (Lowerer.ClassReferences.cs).
        if (routine.RoutineKind == RoutineKind.Constructor && !inherited
            && (target is MemberAccessExpressionSyntax { Expression: var referenced } && IsClassReferenceType(TypeOf(referenced))
                || target is not MemberAccessExpressionSyntax
                    && (WithObjectOf(target) is { } with ? with.Kind is WithKind.ClassReference or WithKind.Type : current.SelfIsClass))
            && ClassReferenceOf(target) is { } reference)
            return NewObjectOf(reference, routine, arguments, at);
        // A destructor HNIR runs, System.Object's view's Destroy or a Pascal class's derived from C#, by inherited at a destructor's end:
        // nothing, HNIR running the bases' destructors after the class's own (Lowerer.CSharp.cs).
        if (inherited && TypeRelations.IsHnirDestructor(routine)) return Int(0);
        if (InstancePlace(at, out var setup) is not { } self) return Refused(at, "a method without the object it is called on");
        // Obj.Destroy of such a destructor: HNIR's Free of the object without the test for nil (Lowerer.CSharp.cs).
        if (TypeRelations.IsHnirDestructor(routine)) return DestroyCall(self, setup, at);
        // Free of a C# object, System.Object's: HNIR's Free where it is not nil; and the descriptor's services of its view (Lowerer.CSharp.cs).
        if (ObjectServiceOf(routine) is { } service) return ObjectServiceCall(service, self, setup, arguments, at);
        // A method of System.Object's view (ToString) on System.Object's value: on it as the root's class (Lowerer.CSharp.cs).
        if (IsCSharp(routine) && owner.IsValuesRoot) self = CSharpReceiver(self, at).Receiver;
        // An inline method's expanded copy where dcc64 37.0 expands the call (Lowerer.InlineCalls.cs' CalledFunction).
        var function = CalledFunction(routine, at);
        bool dispatch = IsVirtualMethod(routine) && (!inherited || MessageDefault(routine));
        // A template's instance: the template's call with the instance's type arguments (Lowerer.Templates.cs).
        var typeArguments = TemplateArgumentsOf(routine, at);
        Expr Invoke(Expr receiver) => dispatch
            ? new VirtualCall(function, arguments.Insert(0, receiver)) { Span = SpanOf(at), TypeArguments = typeArguments }
            : new H.Call(function, arguments.Insert(0, receiver)) { Span = SpanOf(at), TypeArguments = typeArguments };
        // An HNIR constructor called on Self in a constructor of a class with a C# ancestor (inherited Create(…), a bare inherited,
        // Create(0)): HNIR's call of it on the constructor's receiver itself, as C#'s base(…) and this(…), Self its value; the binder
        // lets no other call of one on an object through (Binder.Views.cs' CheckConstruction).
        if (TypeRelations.IsHnirConstructor(routine) && current.Routine is { RoutineKind: RoutineKind.Constructor } && current.SelfName is { } selfName)
        {
            var receiver = new ParamRef(selfName);
            return new Sequence([.. setup, new ExprStmt(Invoke(receiver))], receiver);
        }
        if (routine.RoutineKind == RoutineKind.Constructor || routine.RoutineKind == RoutineKind.Destructor && !inherited)
        {
            // A constructor's value is the object, of the type of what it is called on, as the binder types the call (Binder.Bodies.cs'
            // OnObjectType: D.Create of a TDerived D whose Create TBase declares is a TDerived).
            var keptType = routine.RoutineKind == RoutineKind.Constructor && at is ExpressionSyntax made && TypeOf(made) is { } given && TypeRelations.Root(given).TypeKind == TypeKind.Class
                && TypeRelations.DescendsFrom(given, owner) ? given : owner;
            var kept = new LocalRef(Temporary("object", ClassTypeOf(keptType, at)));
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            statements.AddRange(setup);
            statements.Add(new Assign(kept, self));
            // A constructor called on an object runs on it as a method, the object being its value; on another object than Self
            // (O.Create, with O do Create), not by inherited, with the object's AfterConstruction after it (ConstructedOnObject).
            if (routine.RoutineKind == RoutineKind.Constructor)
            {
                if (inherited || OnSelf(target) || !TypeRelations.DescendsFrom(owner, ObjectType)) statements.Add(new ExprStmt(Invoke(kept)));
                else statements.Add(new ExprStmt(new H.Call(ConstructedOnObject(function, dispatch), arguments.Insert(0, kept))) { Span = SpanOf(at) });
                return new Sequence(statements.ToImmutable(), kept);
            }
            // A destructor called on an object, not by inherited: BeforeDestruction, the destructor, and the object freed by its FreeInstance.
            ImmutableArray<Stmt> destroy = [new ExprStmt(new VirtualCall(FunctionOf(ObjectMethod("BeforeDestruction")), [kept])),
                new ExprStmt(Invoke(kept)), new ExprStmt(FreeInstanceCall(kept))];
            // TObject's Destroy on a TObject (TObject.Free's, FreeAndNil's, E.Destroy): an object whose class is not under TObject,
            // a C# exception the program acquired, freed by HNIR's Free of an object slot, its own destructors run, since its class
            // has no BeforeDestruction or Destroy (System's _NotTObject; the across draft's section 8.6, "Destruction"; TO-DO-PAS
            // "Native Pascal: An Acquired C# Exception Freed Through TObject.Free").
            if (OnTObject(routine, target))
            {
                Expr other = new Sequence([new ExprStmt(new H.Call(FreeFunctionOf(HType.Object), [new H.Convert(kept, HType.Object)]))],
                    Int(0));
                var chosen = new Conditional(SystemCall("_NotTObject", kept), other, new Sequence(destroy, Int(0)));
                statements.Add(new ExprStmt(chosen) { Span = SpanOf(at) });
            }
            else statements.AddRange(destroy);
            return new Sequence(statements.ToImmutable(), Int(0));
        }
        var call = Invoke(self);
        if (setup.IsEmpty) return call;
        return routine.ReturnType is null ? new Sequence([.. setup, new ExprStmt(call)], Int(0)) : new Sequence(setup, call);
    }

    /// <summary>
    /// Whether a constructor's call on an object is on Self, in a constructor, which runs no AfterConstruction of its own: named
    /// bare, the object no with statement's or Self (Create, with Self do Create), or through Self (Self.Create).
    /// </summary>
    bool OnSelf(SyntaxNode target) => target switch
    {
        MemberAccessExpressionSyntax { Expression: var through } => IsSelfName(through),
        IdentifierNameSyntax or GenericNameSyntax => compilation.GetWith(target) is not { } with || IsSelfName(with),
        _ => false,
    };

    /// <summary>Whether an expression is a method's Self, as written.</summary>
    bool IsSelfName(ExpressionSyntax expression) =>
        WithoutParentheses(expression) is IdentifierNameSyntax self && compilation.GetSymbol(self) is VariableSymbol { VariableKind: VariableKind.Self };

    /// <summary>The functions that run constructors called on objects (ConstructedOnObject), made once every function is lowered (FinishConstructedOnObject).</summary>
    readonly List<(string Name, string Constructor, bool Dispatch)> onObjectFunctions = [];
    readonly HashSet<string> onObjectNames = new(StringComparer.Ordinal);

    /// <summary>
    /// A constructor called on an object that is not Self, nor by inherited (O.Create, with O do Create, TC(O).Create, F.Create),
    /// as dcc64 37.0 runs it (TO-DO-PAS "Native Pascal: AfterConstruction of a Constructor Called on an Object, as dcc64", its
    /// probes): a function of the constructor's parameters, `$onObject.&lt;function&gt;` (through the object's class for a
    /// virtual one, `$onObject.virtual.&lt;function&gt;`), since a sequence expression holds no handler, which runs the
    /// constructor on the object, then the object's AfterConstruction through its class; where the constructor raises, the
    /// object's Destroy and FreeInstance, without BeforeDestruction, and where AfterConstruction raises, its BeforeDestruction,
    /// Destroy and FreeInstance, the exception raised on (BeforeDestruction's own where it raises, Destroy still run). The call's
    /// value is the object (ObjectCall), of the type of what it is called on. Neither its fields of managed records are begun again nor a TInterfacedObject's
    /// count set, so that its AfterConstruction takes 1 from the count, as Delphi's does. What the function calls is named now,
    /// so that the driver's loop lowers it.
    /// </summary>
    string ConstructedOnObject(string constructor, bool dispatch)
    {
        usesExceptions = true;
        FunctionOf(ObjectMethod("AfterConstruction"));
        FunctionOf(ObjectMethod("BeforeDestruction"));
        FunctionOf(ObjectMethod("Destroy"));
        FunctionOf(ObjectMethod("FreeInstance"));
        ClassOf(ObjectType, null);
        var name = (dispatch ? "$onObject.virtual." : "$onObject.") + constructor;
        if (onObjectNames.Add(name)) onObjectFunctions.Add((name, constructor, dispatch));
        return name;
    }

    /// <summary>The functions of ConstructedOnObject, their parameters the constructors' (FinishMakers).</summary>
    void FinishConstructedOnObject(Dictionary<string, Function> byName)
    {
        foreach (var (name, constructor, dispatch) in onObjectFunctions)
        {
            var parameters = byName[constructor].Parameters;
            var arguments = parameters.Select(p => (Expr)new ParamRef(p.Name)).ToImmutableArray();
            var instance = arguments[0];
            Stmt Method(string method) => new ExprStmt(new VirtualCall(FunctionOf(ObjectMethod(method)), [instance]));
            // A handler of any object that runs what it is given, then Destroy and FreeInstance, and raises the exception on.
            Catch Destroying(params Stmt[] first) =>
                new Catch(ClassOf(ObjectType, null), null, null, new H.Block([.. first, Method("Destroy"), Method("FreeInstance"), new Rethrow()])) { AnyObject = true };
            Expr call = dispatch ? new VirtualCall(constructor, arguments) : new H.Call(constructor, arguments);
            // Where AfterConstruction raises, BeforeDestruction, whose own exception goes on in its place where it raises, Destroy still
            // run, as dcc64 37.0 runs them (TO-DO-PAS "Native Pascal: A Constructor Called on an Object as a Value, as dcc64", its probes).
            functions.Add(new Function(name, FunctionKind.Static, null, parameters, HType.Void, [], H.Block.Of(
                new Try(H.Block.Of(new ExprStmt(call)), [Destroying()], null),
                new Try(H.Block.Of(Method("AfterConstruction")), [Destroying(new Try(H.Block.Of(Method("BeforeDestruction")), [Destroying()], null))], null))));
        }
    }

    /// <summary>
    /// The constructor T.Create runs in an instance's body where T, a type parameter of the constructor constraint, is given a
    /// class: the class's nearest constructor Create of no parameters up its ancestry, an override's too (one of parameters,
    /// of defaults only too, passed over: TObject's Create for a class whose only Create takes Create(K: Integer = 9)), as
    /// dcc64 37.0 runs it (TO-DO-PAS "Native Pascal: T.Create of a Type Parameter With the constructor Constraint Given
    /// Integer", its probes); null where the class has none.
    /// </summary>
    static RoutineSymbol? ParameterlessCreate(TypeSymbol type)
    {
        for (TypeSymbol? ancestor = TypeRelations.Root(type); ancestor is not null; ancestor = ancestor.BaseType is { } parent ? TypeRelations.Root(parent) : null)
            foreach (var symbol in ancestor.Members?.Find("Create") ?? [])
                if (symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor, IsClassMethod: false, Parameters.Count: 0 } constructor) return constructor;
        return null;
    }

    /// <summary>
    /// A constructor called on a class type: HNIR's New of the class, the constructor run on the new object, TObject's construction
    /// roles around it (a TInterfacedObject's count, AfterConstruction, and the object destroyed where they raise; Lowerer.Exceptions.cs);
    /// the object is the value.
    /// </summary>
    Expr NewObject(TypeSymbol created, RoutineSymbol constructor, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        // A use of the class, which runs its class constructor (Lowerer.ClassConstructors.cs).
        UseType(created);
        // A generic class's instance that its template takes: its template's class with the instance's type arguments, which the
        // platform's pass makes the instance's, and its constructor's wrapper (Lowerer.ClassTemplates.cs).
        var made = ClassTypeOf(created, at);
        return new New(made.Name, ConstructorFunction(constructor), arguments) { Span = SpanOf(at), TypeArguments = made.TypeArguments };
    }

    /// <summary>
    /// The free a destructor's call on an object ends with, and TObject's protocol where a constructor or AfterConstruction raises:
    /// the object's FreeInstance through its class, as Delphi's (TO-DO-PAS "Native Pascal: A Constructor Calling Its Class's
    /// NewInstance, as Delphi"; Documents/architecture/object-model-v1-draft.md, section 6.5, part C, item 4). TObject's own sets the
    /// [Weak] references to the object to nil (System's _WeakClear), then frees it by HNIR's Free with InstanceOnly, which runs no
    /// Free role of TObject's, which is TObject.Free and ends here ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md,
    /// section 7.11, item 4); an object's own [Weak] fields are given up by its class's destructor, which HNIR's Free runs
    /// (Lowerer.WeakReferences.cs; the object model draft's section 4.8).
    /// </summary>
    Expr FreeInstanceCall(Expr instance) => new VirtualCall(FunctionOf(ObjectMethod("FreeInstance")), [instance]);

    /// <summary>X is T: whether X is an object of T or of a class descending from it; nil is none.</summary>
    Expr IsObject(BinaryExpressionSyntax binary)
    {
        // O is T in a template, T a type parameter of the class constraint: HNIR's TypeTest of it, false for nil (Lowerer.Templates.cs).
        if (TemplateClassType(binary.Right) is { } parameter) return new TypeTest(LowerExpression(binary.Left), parameter) { Span = SpanOf(binary) };
        var named = ReferencedClassName(binary.Right);
        // X is C, C a class reference's value: System's _IsClass, X's InheritsFrom of the class C holds at run time (TO-DO-PAS
        // "Native Pascal: is and as With a Class Reference's Value").
        if (named is null && ClassTypeName(binary.Right) is null && IsClassReferenceType(TypeOf(binary.Right)))
            return SystemCall("_IsClass", LowerTo(binary.Left, ObjectType), LowerTo(binary.Right, SystemTypeSymbol("TClass"))) with { Span = SpanOf(binary) };
        // X is I, an interface, is E2015, as dcc64 37.0's (Binder.Operators.cs' TypeIs). Intf is T: whether its object, as
        // TObject's, is of the class (Lowerer.Interfaces.cs).
        // X is I of a C# interface, and Intf is C of a C# interface's reference (Lowerer.CSharp.cs).
        if (CSharpIs(binary) is { } csharp) return csharp;
        // X is TAK, a class reference type's name: X is its class (ReferencedClassName).
        var tested = named ?? SymbolOf(binary.Right) as TypeSymbol;
        // A use of the class, which runs its class constructor (Lowerer.ClassConstructors.cs).
        if (tested is { } used && IsClassType(used)) UseType(used);
        if (tested is { } classTested && IsClassType(classTested) && IsInterfaceType(TypeOf(binary.Left)))
            return Once(new H.Convert(LowerExpression(binary.Left), Lower(ObjectType, binary)), Lower(ObjectType, binary), instance =>
                new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, instance, NullConstant), InstanceTest(instance, classTested, binary))) with { Span = SpanOf(binary) };
        if (tested is not { } type || !IsClassType(type)) return Refused(binary, "is with this type");
        // A template's value of a type parameter of the class constraint: as an object of its constraint's class (Lowerer.Templates.cs).
        var constraint = ConstraintClass(TypeOf(binary.Left));
        var value = constraint is null ? LowerExpression(binary.Left) : ConstrainedObject(binary.Left, constraint);
        // A generic class's instance that its template takes: HNIR's TypeTest of its class type (Lowerer.ClassTemplates.cs' InstanceTest).
        return Once(value, Lower(constraint ?? TypeOf(binary.Left), binary.Left), instance =>
            new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, instance, NullConstant), InstanceTest(instance, type, binary))) with { Span = SpanOf(binary) };
    }

    /// <summary>X as T: X as an object of T, nil as nil; the program stops where X is an object of another class.</summary>
    Expr AsObject(BinaryExpressionSyntax binary)
    {
        // O as T in a template, T a type parameter of the class constraint: HNIR's checked conversion to it, nil as nil (Lowerer.Templates.cs).
        if (TemplateClassType(binary.Right) is { } parameter) return new H.Convert(LowerExpression(binary.Left), parameter) { Span = SpanOf(binary) };
        // X as TBK, a class reference type's name: X as its class (ReferencedClassName).
        if (ReferencedClassName(binary.Right) is { } named)
        {
            if (!IsClassType(TypeOf(binary.Left))) return Refused(binary, "as with this type");
            UseType(named);
            return new H.Convert(LowerExpression(binary.Left), ClassTypeOf(named, binary)) { Span = SpanOf(binary) };
        }
        // X as C, C a class reference's value: System's _AsClass, X where it is an object of the class C holds (nil too), a
        // failed class typecast where it is not; then X as the class C's type refers to, which it now is.
        if (ClassTypeName(binary.Right) is null && TypeOf(binary.Right) is { } referenceType
            && TypeRelations.Root(referenceType) is { TypeKind: TypeKind.ClassReference, ElementType: { } referenced })
            return new H.Convert(SystemCall("_AsClass", LowerTo(binary.Left, ObjectType), LowerTo(binary.Right, SystemTypeSymbol("TClass"))),
                ClassTypeOf(referenced, binary)) { Span = SpanOf(binary) };
        // X as I: the QueryInterface of X's IInterface asked for the interface's GUID, failing with EIntfCastError
        // (Lowerer.Delegation.cs); for an interface without one, and Intf as T, HNIR's checked conversion; nil as nil
        // (Lowerer.Interfaces.cs).
        // As a C# interface, HNIR's checked conversion (Lowerer.CSharp.cs).
        if (CSharpAs(binary) is { } csharp) return csharp;
        // Between COM interfaces, QueryInterface (Lowerer.Com.cs).
        if (SymbolOf(binary.Right) is TypeSymbol comAsked && IsInterfaceType(comAsked) && ComAs(binary, comAsked) is { } com)
            return com;
        if (SymbolOf(binary.Right) is TypeSymbol asked && IsInterfaceType(asked) && QueryOf(binary.Left, asked, binary) is { } query)
            return query;
        if (SymbolOf(binary.Right) is TypeSymbol converted && (IsInterfaceType(converted) || IsInterfaceType(TypeOf(binary.Left))))
            return new H.Convert(LowerExpression(binary.Left), Lower(converted, binary)) { Span = SpanOf(binary) };
        // A template's value of a type parameter of the class constraint: as an object of its constraint's class (Lowerer.Templates.cs).
        var constraint = ConstraintClass(TypeOf(binary.Left));
        if (SymbolOf(binary.Right) is not TypeSymbol type || !IsClassType(type) || !IsClassType(constraint ?? TypeOf(binary.Left))) return Refused(binary, "as with this type");
        // A use of the class, which runs its class constructor (Lowerer.ClassConstructors.cs).
        UseType(type);
        var value = constraint is null ? LowerExpression(binary.Left) : ConstrainedObject(binary.Left, constraint);
        return new H.Convert(value, ClassTypeOf(type, binary)) { Span = SpanOf(binary) };
    }

    /// <summary>
    /// A routine's function: a virtual method's HNIR's virtual function of its class, overriding its ancestor's, a virtual class
    /// method's a class-side one (its Self the class's handle), a virtual constructor's one that constructs (Function.Constructs,
    /// in the VMT); another constructor of a class with a C# ancestor an HNIR constructor of its class, which calls its parent's on
    /// its receiver as C#'s base(…) (the across draft's section 8.6, "Its constructors are HNIR's"); any other a static function
    /// (Documents/architecture/object-model-v1-draft.md, section 4.5).
    /// </summary>
    Function MethodFunction(RoutineSymbol routine, string name, ImmutableArray<Parameter> parameters, HType returns, ImmutableArray<Local> locals, H.Block body, SyntaxNode? at)
    {
        // The destructor of a class whose root is C#'s System.Object, destructor Destroy; override;: its class's HNIR destructor, which
        // HNIR's Free runs, its bases' after it, and nothing calls (the across draft's section 8.6, "Destruction"; Lowerer.CSharp.cs).
        if (TypeRelations.IsHnirDestructor(routine))
            return new Function(name, FunctionKind.Destructor, ClassOf(ClassOwner(routine)!, at), parameters, returns, locals, body) { Span = SpanOf(at) };
        if (!IsVirtualMethod(routine) && TypeRelations.IsHnirConstructor(routine))
            return new Function(name, FunctionKind.Constructor, ClassOf(ClassOwner(routine)!, at), parameters, returns, locals, body) { Span = SpanOf(at) };
        if (!IsVirtualMethod(routine) || !TakesObject(routine) && !TakesClass(routine))
            return new Function(name, FunctionKind.Static, null, parameters, returns, locals, body) { Span = SpanOf(at) };
        return new Function(name, FunctionKind.Virtual, ClassOf(ClassOwner(routine)!, at), parameters, returns, locals, body)
        {
            Span = SpanOf(at),
            Overrides = OverriddenOf(routine) is { } overridden ? FunctionOf(overridden) : null,
            Constructs = routine.RoutineKind == RoutineKind.Constructor,
        };
    }

    /// <summary>A bare inherited: the ancestor's method of the method's name and parameters, given the method's own; nothing where no ancestor has one.</summary>
    Expr InheritedCall(InheritedExpressionSyntax inherited)
    {
        if (SymbolOf(inherited) is not RoutineSymbol routine || current.Routine is not { } method) return Int(0);
        // In a generic virtual template, call the overridden template directly; in a frontend-specialized instance, instantiate it.
        if (template is not null && routine.Arity > 0 && routine.Arity == method.TypeParameters.Count)
            routine = OriginalOf(routine);
        else if (routine.Arity > 0 && routine.Arity == method.TypeArguments.Count && compilation.Specializer is { } binder)
            routine = binder.InstancesIn(InstancesUnitOf(method), () => binder.Instantiate(routine, method.TypeArguments, null));
        var arguments = ImmutableArray.CreateBuilder<Expr>();
        for (int i = 0; i < method.Parameters.Count; i++)
        {
            var parameter = method.Parameters[i];
            if (IsOpenArray(parameter.Type)) return Refused(inherited, "a bare inherited in a method with an open array parameter");
            // An open string given to the ancestor's open string: its variable and greatest length (Lowerer.OpenStrings.cs).
            if (IsOpenString(parameter))
            {
                if (i >= routine.Parameters.Count || !IsOpenString(routine.Parameters[i]) || !current.TryGetHigh(parameter, out var high))
                    return Refused(inherited, "a bare inherited giving an open string parameter to another kind of parameter");
                arguments.Add(ParameterRef(parameter, inherited));
                arguments.Add(new ParamRef(high));
                continue;
            }
            // A message method's record given to the ancestor's of the message or to DefaultHandler, whose parameter may be
            // of another type or untyped (Lowerer.Messages.cs).
            var target = i < routine.Parameters.Count ? routine.Parameters[i] : null;
            bool passedOn = target is { Modifier: ParameterModifier.Var or ParameterModifier.Out } && parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out
                && (parameter.Type is null || target.Type is null || Lower(parameter.Type, inherited) != Lower(target.Type, inherited));
            arguments.Add(passedOn ? PassedOn(parameter, target!, inherited)
                // The ancestor's out parameter cleared first, as Delphi's bare inherited clears it (Lowerer.OutParameters.cs).
                : target is { Modifier: ParameterModifier.Out } && Substitute(parameter.Type) is { } outType ? OutArgument(ParameterRef(parameter, inherited), outType, inherited)
                : ParameterRef(parameter, inherited));
        }
        return CallWith(routine, arguments.ToImmutable(), inherited);
    }
}
