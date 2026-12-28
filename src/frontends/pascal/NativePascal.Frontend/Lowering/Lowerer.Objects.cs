// Old-style object types (TO-DO-PAS "Native Pascal: Old-Style object Types"; the frontend's implementation.md, "Old-Style
// object Types"). An object type is a record's struct (Lowerer.Records.cs) laid out as dcc64 37.0 lays it out
// (Symbols\TypeLayout.cs), its ancestors' fields where its ancestor has them, so that a descendant's place is its ancestor's
// at its address (AncestorPlace) and a descendant's value has its ancestor's part (AncestorPart). Its methods are a
// record's, Self by reference. A type with virtual methods has a table: a native class of its own (Unit.TObj$table),
// descending from its ancestor's table's, of which one object is made, when first asked for (TableInstance), and held by
// the hidden pointer of the type's objects (TypeSymbol.TableField); for each virtual method a virtual function of the
// table's class, its thunk, which calls the method on the object at the address it is given, overriding the thunk of the
// nearest ancestor's virtual method of its name. A constructor called on an object (O.Init, P^.Init, New(P, Init)) stores the
// table of the object's type in it first, as dcc64 does, not one called by inherited or as TObj.Init in a descendant's
// method; a virtual method called through Self, a pointer, a var parameter, a field or an element is called through the
// table's thunk, on a variable of the type, through its type and by inherited the method itself, as dcc64 binds them.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The classes of object types' tables, and the functions that give their objects, by type.</summary>
    readonly Dictionary<TypeSymbol, string> tableClasses = [];
    readonly Dictionary<TypeSymbol, string> tableInstances = [];

    readonly Dictionary<TypeSymbol, bool> holdsObjectTable = [];

    /// <summary>
    /// Whether a value of a type holds an object with a table of virtual methods in its place: an object type with a table,
    /// a record (an object type without one) with such a field, a static array of such elements, at any depth; not a dynamic
    /// array's elements, nor a class's fields. dcc64 37.0 finalizes a routine's locals of such a type with its managed records,
    /// before the other locals (InitializeLocals; TO-DO-PAS "Native Pascal: Object Locals Finalized in dcc64's Order").
    /// </summary>
    bool HoldsObjectTable(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (holdsObjectTable.TryGetValue(root, out var known)) return known;
        holdsObjectTable[root] = false;
        bool result = root.TypeKind switch
        {
            TypeKind.Record => root.IsObject && TypeLayout.TableOf(root) is not null
                || root.Fields.Any(field => field.Type is { } fieldType && HoldsObjectTable(fieldType)),
            TypeKind.Array => Shape(root).Element is { } element && HoldsObjectTable(element),
            _ => false,
        };
        return holdsObjectTable[root] = result;
    }

    /// <summary>Whether a routine is an object type's method that takes Self (TakesSelf).</summary>
    static bool IsObjectMethod(RoutineSymbol routine) =>
        TakesSelf(routine) && RecordOwner(routine) is { } owner && TypeRelations.Root(owner).IsObject;

    /// <summary>
    /// Whether a routine is an object type's constructor, whose function returns the object's address as a Pointer, nil where
    /// Fail left it (LowerBody's $constructed), as dcc64 37.0 gives a constructor's call its value.
    /// </summary>
    static bool IsObjectConstructor(RoutineSymbol routine) => routine.RoutineKind == RoutineKind.Constructor && IsObjectMethod(routine);

    /// <summary>Whether a routine is an object type's virtual method, which its type's table calls through its thunk.</summary>
    static bool IsVirtualObjectMethod(RoutineSymbol routine) => routine.IsVirtual && IsObjectMethod(routine);

    /// <summary>
    /// The class of an object type's table, defined when first named (its ancestor's first, which it descends from, where the
    /// ancestor has a table); its virtual methods are lowered with it, so that their thunks are its virtual functions.
    /// </summary>
    string TableClassOf(TypeSymbol type, SyntaxNode? at)
    {
        var root = TypeRelations.Root(type);
        if (tableClasses.TryGetValue(root, out var name)) return name;
        // Named after the type's struct, whose layout, made first, defines this class where it holds the table's pointer.
        var structName = RecordLayoutOf(root, at)?.Type.Name;
        if (tableClasses.TryGetValue(root, out name)) return name;
        name = (structName ?? ModuleName(root)) + "$table";
        tableClasses[root] = name;
        string? baseName = root.BaseType is { } ancestor && TypeLayout.TableOf(ancestor) is not null ? TableClassOf(ancestor, at) : null;
        functions.Add(new Function(AllocatorOf(name), FunctionKind.Constructor, name, [new Parameter("Self", new ClassType(name))], HType.Void, [], H.Block.Of()));
        classes.Add(new ClassDef(name, baseName, [], []) { Span = SpanOf(root.Declaration) });
        // The size of the type's objects, which SizeOf of an object reads (ObjectSize).
        functions.Add(new Function(name + ".$size", FunctionKind.Virtual, name, [new Parameter("Self", new ClassType(name))], HType.I32, [],
            H.Block.Of(new Return(Int(root.Size ?? 0)))) { Span = SpanOf(root.Declaration), Overrides = baseName is null ? null : baseName + ".$size" });
        foreach (var symbol in root.Members?.Symbols ?? [])
            if (symbol is RoutineSymbol method && IsVirtualObjectMethod(method)) FunctionOf(method);
        return name;
    }

    /// <summary>An object type's table: the one object of its table's class, made by the function that gives it when first asked for.</summary>
    Expr TableInstance(TypeSymbol type, SyntaxNode? at)
    {
        var root = TypeRelations.Root(type);
        if (!tableInstances.TryGetValue(root, out var getter))
        {
            var table = TableClassOf(root, at);
            getter = table + ".$instance";
            tableInstances[root] = getter;
            var global = table + ".$object";
            var tableType = new ClassType(table);
            globals.Add(new Global(global, tableType) { Span = SpanOf(root.Declaration) });
            var made = new If(new Binary(BinaryOp.Eq, new GlobalRef(global), NullConstant),
                H.Block.Of(new Assign(new GlobalRef(global), new New(table, AllocatorOf(table), []))), null);
            functions.Add(new Function(getter, FunctionKind.Static, null, [], tableType, [], H.Block.Of(made, new Return(new GlobalRef(global)))));
        }
        return new H.Call(getter, []) { Span = SpanOf(at) };
    }

    /// <summary>A place of an object type as a place of its ancestor's, the same memory: itself for the type's own.</summary>
    Expr AncestorPlace(Expr place, TypeSymbol from, TypeSymbol to, SyntaxNode? at)
    {
        if (TypeRelations.Root(from) == TypeRelations.Root(to)) return place;
        return new Deref(new H.Convert(new H.AddressOf(place), new PointerType(Lower(to, at))));
    }

    /// <summary>
    /// A var parameter's argument: its place, a descendant object type's variable as the parameter's ancestor type's, a
    /// NativeInt's as an Int64's and back (Win64Place), as dcc64 37.0 passes them.
    /// </summary>
    Expr VarArgument(ParameterSymbol parameter, ExpressionSyntax argument) =>
        TypeRelations.IsObjectDescendant(TypeOf(argument), parameter.Type)
            ? AncestorPlace(Place(argument), TypeOf(argument)!, parameter.Type!, argument)
            : Win64Place(Place(argument), TypeOf(argument), parameter.Type, argument);

    /// <summary>An out parameter's argument (OutArgument), a NativeInt's place as an Int64's and back (Win64Place).</summary>
    Expr OutArgument(ParameterSymbol parameter, ExpressionSyntax argument) => Win64Place(OutArgument(argument), TypeOf(argument), parameter.Type, argument);

    /// <summary>
    /// A NativeInt's place given to a var or out parameter of Int64, or an Int64's to one of NativeInt (NativeUInt and UInt64
    /// alike), one type to dcc64 37.0 on Win64 (TypeRelations.IsWin64Identical; TO-DO-PAS "Native Pascal: NativeInt as Int64
    /// for var Parameters, Arrays and Overloads, as dcc64's"): the same memory as a place of the parameter's type, its address
    /// converted, HNIR's nint and i64 being both of 8 bytes; an out argument cleared first keeps its statements before it. A
    /// TArray&lt;NativeInt&gt;'s place given to one of TArray&lt;Int64&gt; and back (TypeRelations.SameDynamicArray; TO-DO-PAS
    /// "Native Pascal: TArray&lt;NativeInt&gt; as TArray&lt;Int64&gt;, as dcc64's") so too, nested ones too, the one array's
    /// reference as the other's (ElementsAlike), since a Convert of the array is no place. Any other place as it is.
    /// </summary>
    Expr Win64Place(Expr place, TypeSymbol? from, TypeSymbol? to, SyntaxNode at)
    {
        if (from is null || to is null || from == to) return place;
        bool arrays = TypeRelations.SameDynamicArray(from, to);
        if (!arrays && !TypeRelations.IsWin64Identical(from, to)) return place;
        var target = Lower(to, at);
        var source = Lower(from, at);
        if (source == target || arrays && !(source is ArrayType s && target is ArrayType t && ElementsAlike(s.Element, t.Element))) return place;
        if (place is Sequence cleared) return new Sequence(cleared.Statements, Win64Place(cleared.Value, from, to, at));
        return new Deref(new H.Convert(new H.AddressOf(place), new PointerType(target)));
    }

    /// <summary>
    /// An object type's value as an ancestor's of the HNIR type <paramref name="to"/>: its ancestor's part, read through a
    /// temporary holding the value; null where no ancestor's struct is that type.
    /// </summary>
    Expr? AncestorPart(Expr value, TypeSymbol from, HType to, SyntaxNode at)
    {
        int guard = 0;
        for (var ancestor = TypeRelations.Root(from).BaseType; ancestor is not null && guard < 256; ancestor = TypeRelations.Root(ancestor).BaseType, guard++)
        {
            if (Lower(ancestor, at) != to) continue;
            var kept = new LocalRef(Temporary("object", Lower(from, at)));
            return new Sequence([new Assign(kept, value)], AncestorPlace(kept, from, ancestor, at));
        }
        return null;
    }

    /// <summary>The type whose method is being lowered, a routine nested in it and an anonymous method in it too; null outside methods.</summary>
    TypeSymbol? MethodType()
    {
        for (var routine = current.Routine; routine is not null; routine = routine.Container as RoutineSymbol)
            if (routine.Container is TypeSymbol type) return Substitute(type);
        for (var routine = current.Closures?.Root.Routine as RoutineSymbol; routine is not null; routine = routine.Container as RoutineSymbol)
            if (routine.Container is TypeSymbol type) return Substitute(type);
        return null;
    }

    /// <summary>The object type of Self at a bare name: a with statement's object's, or the method's type; null for any other type.</summary>
    TypeSymbol? ObjectSelfType(SyntaxNode at) =>
        (WithObjectOf(at) is { } with ? with.Type : MethodType()) is { } type && TypeRelations.Root(type).IsObject ? type : null;

    /// <summary>
    /// Whether a virtual method called on an object is bound to the object's type, as dcc64 37.0 binds it: on a variable of the
    /// type (a global, a local, a value or a const parameter), named or a with statement's; not on anything else (Self, P^, a
    /// var parameter, a field, an element, a typecast).
    /// </summary>
    bool BoundToType(ExpressionSyntax instance)
    {
        var inner = WithoutParentheses(instance);
        if (inner is not IdentifierNameSyntax || TypeOf(inner) is not { } type || !TypeRelations.Root(type).IsObject) return false;
        return SymbolOf(inner) switch
        {
            VariableSymbol { VariableKind: VariableKind.Global or VariableKind.Local or VariableKind.ThreadVar } => true,
            ParameterSymbol { Modifier: ParameterModifier.Value or ParameterModifier.Const } => true,
            _ => false,
        };
    }

    /// <summary>
    /// The object type of the place a property is used on (PropertyInstance's): R's of R.P and R.Items[I], the type P points
    /// to of P.P, <paramref name="instance"/>'s for a default array property, a with statement's object's or Self's for a bare
    /// name; null where it is no object type.
    /// </summary>
    TypeSymbol? ObjectInstanceType(SyntaxNode at, ExpressionSyntax? instance)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        if (target is IndexExpressionSyntax index) target = index.Expression;
        TypeSymbol? type;
        if (instance is not null) type = TypeOf(instance);
        else if (target is MemberAccessExpressionSyntax member) type = SymbolOf(member.Expression) is TypeSymbol ? null : TypeOf(member.Expression);
        else return ObjectSelfType(at);
        if (type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Pointer, ElementType: { } pointed }) type = pointed;
        return type is not null && TypeRelations.Root(type).IsObject ? type : null;
    }

    /// <summary>
    /// The type a property's field is reached through on the place it is used on: the field's own type, but for an object
    /// type's field the place's object type, a descendant's, whose struct holds its ancestors' fields at their offsets.
    /// </summary>
    TypeSymbol? PropertyFieldOwner(FieldSymbol field, SyntaxNode at, ExpressionSyntax? instance)
    {
        var owner = RecordOwner(field) ?? ClassOwner(field);
        if (owner is null || !TypeRelations.Root(owner).IsObject) return owner;
        return ObjectInstanceType(at, instance) ?? owner;
    }

    /// <summary>
    /// A call of an object type's method on the object it is called on (R.M, P^.M, a bare name on Self or a with statement's
    /// object; inherited M and TObj.M on Self, bound to the method named; a property's reader or writer on the object the
    /// property is used on, <paramref name="instance"/> for a default array property's): a constructor stores the table of
    /// the object's type first where it has one (not by inherited nor as TObj.Init); a virtual method is called through the
    /// table's thunk unless bound to the object's type (BoundToType), a property's always through it, as dcc64 37.0 calls
    /// them; the object is the method's Self as its ancestor's where the method is one's.
    /// </summary>
    Expr ObjectMethodCall(RoutineSymbol routine, ImmutableArray<Expr> arguments, SyntaxNode at, ExpressionSyntax? instance = null, bool fromProperty = false)
    {
        var owner = TypeRelations.Root(RecordOwner(routine)!);
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var (place, type, bound, onSelf) = ObjectOfMethod(at, instance, fromProperty, statements);
        if (place is null || type is null) return Refused(at, "a method without the object it is called on");
        bool dispatch = IsVirtualObjectMethod(routine) && !bound;
        bool setsTable = routine.RoutineKind == RoutineKind.Constructor && !onSelf && TypeLayout.TableOf(type) is not null;
        // The object's place taken once where it is used twice: its address in a temporary.
        if ((dispatch || setsTable) && place is not (LocalRef or ParamRef or GlobalRef))
        {
            var address = new LocalRef(Temporary("object", new PointerType(Lower(type, at))));
            statements.Add(new Assign(address, new H.AddressOf(place)) { Span = SpanOf(at) });
            place = new Deref(address);
        }
        if (setsTable && TypeLayout.TableOf(type) is { Container: TypeSymbol holder } table)
            statements.Add(new Assign(FieldOf(place, type, table, at), new H.Convert(TableInstance(type, at), new ClassType(TableClassOf(holder, at)))) { Span = SpanOf(at) });
        Expr call;
        if (dispatch && TypeLayout.TableOf(type) is { Container: TypeSymbol tableHolder } tableField)
        {
            var thunk = TableThunkOf(routine, at);
            Expr receiver = FieldOf(place, type, tableField, at);
            if (TypeRelations.Root(tableHolder) != owner) receiver = new H.Convert(receiver, new ClassType(TableClassOf(owner, at)));
            call = new VirtualCall(thunk, [receiver, new H.Convert(new H.AddressOf(place), BytePointer), .. arguments]) { Span = SpanOf(at) };
        }
        else call = new H.Call(fromProperty ? AccessorFunction(routine, at) : CalledFunction(routine, at), [AncestorPlace(place, type, owner, at), .. arguments]) { Span = SpanOf(at) };
        if (statements.Count == 0) return call;
        return routine.ReturnType is null && !IsObjectConstructor(routine) ? new Sequence([.. statements, new ExprStmt(call)], Int(0)) : new Sequence(statements.ToImmutable(), call);
    }

    /// <summary>
    /// The object an object type's method is called or named on, as ObjectMethodCall and ObjectMethodPointer take it: Self
    /// for inherited M and TObj.M (OnSelf, bound to the method named), <paramref name="instance"/>'s place or the object
    /// before the name (R.M, P^.M, Self.M), a with statement's object, or Self for a bare name; Bound where a virtual method
    /// is bound to the object's type (BoundToType), never from a property. The statements that take the place go to
    /// <paramref name="statements"/>; a null Place or Type where there is no object.
    /// </summary>
    (Expr? Place, TypeSymbol? Type, bool Bound, bool OnSelf) ObjectOfMethod(SyntaxNode at, ExpressionSyntax? instance, bool fromProperty,
        ImmutableArray<Stmt>.Builder statements)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        if (target is IndexExpressionSyntax index) target = index.Expression;
        if (instance is null && (target is InheritedExpressionSyntax || IsTypeQualified(at))) return (SelfRef(at), MethodType(), true, true);
        if ((instance ?? (target as MemberAccessExpressionSyntax)?.Expression) is { } of)
        {
            var place = RecordPlace(of, out var type, out var setup);
            statements.AddRange(setup);
            return (place, type, !fromProperty && BoundToType(of), false);
        }
        if (WithObjectOf(target) is { } with) return (WithInstance(with, target), with.Type, !fromProperty && BoundToType(with.Target), false);
        return (SelfRef(at), MethodType(), false, false);
    }

    /// <summary>
    /// A method pointer of an object type's method (MP := O.M, P^.M, Self.M, a bare name on Self or a with statement's
    /// object), as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: Method Pointers of an Object's Methods"): its data the
    /// object's address, its code the method's thunk (AddObjectThunks' $method), a virtual method's through the table of the
    /// object's type, resolved when the pointer is made ($code), unless bound to the object's type, as ObjectMethodCall binds
    /// a call. A constructor's is refused.
    /// </summary>
    Expr ObjectMethodPointer(RoutineSymbol routine, ExpressionSyntax named, HType delegateType, SyntaxNode at)
    {
        if (IsObjectConstructor(routine)) return Refused(at, "an object type's constructor as a procedural value");
        var owner = TypeRelations.Root(RecordOwner(routine)!);
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var (place, type, bound, _) = ObjectOfMethod(named, null, false, statements);
        if (place is null || type is null) return Refused(at, "a method without the object it is named on");
        bool dispatch = IsVirtualObjectMethod(routine) && !bound;
        // The object's place taken once where it is used twice: its address in a temporary.
        if (dispatch && place is not (LocalRef or ParamRef or GlobalRef))
        {
            var address = new LocalRef(Temporary("object", new PointerType(Lower(type, at))));
            statements.Add(new Assign(address, new H.AddressOf(place)) { Span = SpanOf(at) });
            place = new Deref(address);
        }
        Expr code;
        if (dispatch && TypeLayout.TableOf(type) is { Container: TypeSymbol tableHolder } tableField)
        {
            Expr receiver = FieldOf(place, type, tableField, at);
            if (TypeRelations.Root(tableHolder) != owner) receiver = new H.Convert(receiver, new ClassType(TableClassOf(owner, at)));
            code = new VirtualCall(TableThunkOf(routine, at, "$code"), [receiver]) { Span = SpanOf(at) };
        }
        else code = new FunctionCode(FunctionOf(routine) + "$method") { Span = SpanOf(at) };
        usesDelegateParts = true;
        var made = new DelegateOf(code, new H.Convert(new H.AddressOf(place), VoidPointer), delegateType) { Span = SpanOf(at) };
        return statements.Count == 0 ? made : new Sequence(statements.ToImmutable(), made);
    }

    /// <summary>
    /// A virtual function of an object type's table for one of its virtual methods (AddObjectThunks): its thunk, $virtual,
    /// which calls it, or $code, which gives its method pointer's code.
    /// </summary>
    string TableThunkOf(RoutineSymbol routine, SyntaxNode? at, string kind = "$virtual")
    {
        TableClassOf(RecordOwner(routine)!, at);
        return FunctionOf(routine) + kind;
    }

    /// <summary>The virtual method an object type's virtual method overrides: the nearest ancestor's of its name and parameters; null for none.</summary>
    static RoutineSymbol? OverriddenObjectMethod(RoutineSymbol method)
    {
        int guard = 0;
        for (var ancestor = TypeRelations.Root(RecordOwner(method)!).BaseType; ancestor is not null && guard < 256; ancestor = TypeRelations.Root(ancestor).BaseType, guard++)
            foreach (var symbol in TypeRelations.Root(ancestor).Members?.Find(method.Name) ?? [])
                if (symbol is RoutineSymbol candidate && IsVirtualObjectMethod(candidate) && TypeRelations.SameSignature(candidate, method)) return candidate;
        return null;
    }

    /// <summary>
    /// An object type's method's thunks, made with its function, each calling the method on the object at an address: its
    /// method pointer's code, $method, a static function taking the address (a Pointer) and the method's parameters, which
    /// ObjectMethodPointer's delegate calls, but for a constructor; and for a virtual method two virtual functions of the
    /// type's table, overriding those of the method it overrides (OverriddenObjectMethod): $virtual, taking the table, the
    /// object's address and the method's parameters, which a call through the table calls, and $code, which gives $method's
    /// code to a method pointer made through the table.
    /// </summary>
    void AddObjectThunks(RoutineSymbol routine, string function, ImmutableArray<Parameter> parameters, HType returns, SyntaxNode? at)
    {
        if (!IsObjectMethod(routine) || IsObjectConstructor(routine)) return;
        var owner = TypeRelations.Root(RecordOwner(routine)!);
        var forwarded = parameters.RemoveAt(0);
        var pointer = new PointerType(Lower(owner, at));
        H.Block Body()
        {
            var call = new H.Call(function, [new Deref(new H.Convert(new ParamRef("$self"), pointer)), .. forwarded.Select(parameter => (Expr)new ParamRef(parameter.Name))])
                { Span = SpanOf(at) };
            return returns == HType.Void ? H.Block.Of(new ExprStmt(call)) : H.Block.Of(new Return(call));
        }
        functions.Add(new Function(function + "$method", FunctionKind.Static, null, [new Parameter("$self", VoidPointer), .. forwarded], returns, [], Body())
            { Span = SpanOf(at) });
        if (!IsVirtualObjectMethod(routine)) return;
        var table = TableClassOf(owner, at);
        var overridden = OverriddenObjectMethod(routine);
        // $code's FunctionCode needs the capability delegates.parts.
        usesDelegateParts = true;
        functions.Add(new Function(function + "$virtual", FunctionKind.Virtual, table,
            [new Parameter("$table", new ClassType(table)), new Parameter("$self", BytePointer), .. forwarded], returns, [], Body())
        {
            Span = SpanOf(at),
            Overrides = overridden is null ? null : TableThunkOf(overridden, at),
        });
        functions.Add(new Function(function + "$code", FunctionKind.Virtual, table, [new Parameter("$table", new ClassType(table))], VoidPointer, [],
            H.Block.Of(new Return(new FunctionCode(function + "$method") { Span = SpanOf(at) })))
        {
            Span = SpanOf(at),
            Overrides = overridden is null ? null : TableThunkOf(overridden, at, "$code"),
        });
    }

    /// <summary>TypeOf(X) and TypeOf(T): the table of X's object or of the object type T, as a Pointer; nil for an object no constructor ran on.</summary>
    Expr ObjectTableAddress(ExpressionSyntax argument, SyntaxNode call)
    {
        var pointer = Lower(TypeOf((ExpressionSyntax)call), call);
        if (SymbolOf(argument) is TypeSymbol named)
            return TypeLayout.TableOf(named) is { Container: TypeSymbol holder }
                ? Coerce(new H.Convert(TableInstance(named, call), new ClassType(TableClassOf(holder, call))), new ClassType(TableClassOf(holder, call)), pointer, call)
                : Refused(call, "TypeOf of this type");
        var place = RecordPlace(argument, out var type, out var setup);
        if (type is null || TypeLayout.TableOf(type) is not { Container: TypeSymbol tableHolder } table) return Refused(call, "TypeOf of this value");
        var address = Coerce(FieldOf(place, type, table, call), new ClassType(TableClassOf(tableHolder, call)), pointer, call);
        return setup.IsEmpty ? address : new Sequence(setup, address);
    }

    /// <summary>
    /// SizeOf(X) of a value of an object type with a table: the size of the type whose table X's object holds, as dcc64 37.0
    /// reads it (SizeOf(P^) of a descendant's object is the descendant's); null for any other argument, a type among them.
    /// </summary>
    Expr? ObjectSize(ExpressionSyntax argument, SyntaxNode call)
    {
        if (SymbolOf(argument) is TypeSymbol || TypeOf(argument) is not { } type || !TypeRelations.Root(type).IsObject
            || TypeLayout.TableOf(type) is not { Container: TypeSymbol holder } table)
            return null;
        var place = RecordPlace(argument, out _, out var setup);
        var size = new VirtualCall(TableClassOf(holder, call) + ".$size", [FieldOf(place, type, table, call)]) { Span = SpanOf(call) };
        return setup.IsEmpty ? size : new Sequence(setup, size);
    }

    /// <summary>
    /// New(P, Init(…)) and Dispose(P, Done) of a pointer to an object type: P given the new object as New(PT, Init(…)) gives
    /// it (NewObjectValue), after the constructor returns, as dcc64 37.0 assigns it (P unchanged in the constructor and where
    /// it raises); the destructor called on P^, through its table where it is virtual, then P^ finalized and freed as
    /// Dispose(P) does (Lowerer.NewAndDispose.cs). New(P, Create(…)) of a pointer to a record type alike: the record's
    /// constructor called on the new record, P given it after the call returns (TO-DO-PAS "Native Pascal: What dcc64 Reads
    /// After a System Routine's Extra Argument", its probes).
    /// </summary>
    void LowerObjectNewOrDispose(Intrinsic intrinsic, ExpressionSyntax pointer, TypeSymbol pointed, ExpressionSyntax call, SyntaxNode at,
        ImmutableArray<Stmt>.Builder into)
    {
        if (intrinsic == Intrinsic.New)
        {
            var made = NewMemory(TypeOf(pointer), pointed, at, into);
            if (!TypeRelations.Root(pointed).IsObject)
            {
                into.Add(new ExprStmt(CallOnObject(pointer, new Deref(made), pointed, call)) { Span = SpanOf(call) });
                into.Add(new Assign(Place(pointer), made) { Span = SpanOf(at) });
                return;
            }
            into.Add(new Assign(Place(pointer), Constructed(TypeOf(pointer), made, CallOnObject(pointer, new Deref(made), pointed, call), pointed, at)) { Span = SpanOf(at) });
            return;
        }
        var held = new LocalRef(Temporary("object", Lower(TypeOf(pointer), at)));
        into.Add(new Assign(held, LowerExpression(pointer)) { Span = SpanOf(at) });
        into.Add(new ExprStmt(CallOnObject(pointer, new Deref(held), pointed, call)) { Span = SpanOf(call) });
        FinalizeParts(new Deref(held), pointed, at, into);
        into.Add(new ExprStmt(SystemCall("_FreeMem", new H.Convert(held, new PointerType(HType.Void)))) { Span = SpanOf(at) });
    }

    /// <summary>
    /// New(PT, Init(…)) of a pointer type: a new object of the type it points to, made as New(P) makes it, the constructor
    /// called on it, its table stored first; the pointer is the value, nil where the constructor fails (Constructed). Of a
    /// pointer to a record type, the record's constructor called on the new record, the pointer the value.
    /// </summary>
    Expr NewObjectValue(ExpressionSyntax pointerType, ExpressionSyntax call, SyntaxNode at)
    {
        var type = SymbolOf(pointerType) as TypeSymbol;
        if (type is null || TypeRelations.Root(type) is not { TypeKind: TypeKind.Pointer, ElementType: { } pointed }) return Refused(at, "New of this type");
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var made = NewMemory(type, pointed, at, statements);
        if (!TypeRelations.Root(pointed).IsObject)
        {
            statements.Add(new ExprStmt(CallOnObject(pointerType, new Deref(made), pointed, call)) { Span = SpanOf(call) });
            return new Sequence(statements.ToImmutable(), made);
        }
        return new Sequence(statements.ToImmutable(), Constructed(type, made, CallOnObject(pointerType, new Deref(made), pointed, call), pointed, at));
    }

    /// <summary>
    /// A new object's pointer after its constructor's call: the pointer where the constructor's value is not nil; else, where it
    /// failed (Fail), nil, the object finalized and freed as Dispose(P) frees it, where dcc64 37.0 frees it unfinalized (the
    /// Language Reference, section 16): $ObjectMade&lt;T&gt;(P, Constructed), a function, since an expression's sequence holds
    /// no if.
    /// </summary>
    Expr Constructed(TypeSymbol? pointerType, LocalRef made, Expr constructed, TypeSymbol pointed, SyntaxNode at)
    {
        var pointer = Lower(pointerType, at) as PointerType ?? new PointerType(Lower(pointed, at));
        var helper = Helper("ObjectMade", pointer.Element, name =>
        {
            Expr p = new ParamRef("p");
            var failed = ImmutableArray.CreateBuilder<Stmt>();
            FinalizeParts(new Deref(p), pointed, at, failed);
            failed.Add(new ExprStmt(SystemCall("_FreeMem", new H.Convert(p, new PointerType(HType.Void)))));
            failed.Add(new Return(new H.Convert(NullConstant, pointer)));
            var body = H.Block.Of(new If(new Binary(BinaryOp.Eq, new ParamRef("constructed"), NullConstant), new H.Block(failed.ToImmutable()), null), new Return(p));
            return new Function(name, FunctionKind.Static, null, [new Parameter("p", pointer), new Parameter("constructed", new PointerType(HType.Void))], pointer, [], body);
        });
        return new H.Call(helper, [made, constructed]) { Span = SpanOf(at) };
    }

    /// <summary>A constructor's or a destructor's call (New's and Dispose's second argument) on an object, which the binder bound as a with statement's object's member.</summary>
    Expr CallOnObject(ExpressionSyntax target, Expr place, TypeSymbol type, ExpressionSyntax call)
    {
        withObjects[target] = new WithObject(place, WithKind.Record, type, current, target);
        try { return LowerExpression(call); }
        finally { withObjects.Remove(target); }
    }
}
