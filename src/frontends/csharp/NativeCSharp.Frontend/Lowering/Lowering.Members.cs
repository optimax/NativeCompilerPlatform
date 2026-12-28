// The lowering's members (Lowering.cs): top-level statements, methods, static fields, properties, indexers, events,
// constructors and destructors as functions, and fields.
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
    /// <summary>
    /// A program's top-level statements (C# 9): the body of the entry point C# makes of them (`Program.<Main>$`, its
    /// parameter `args`), in source order, their lambdas and local functions lifted as a method's are (TO-DO "M5: The
    /// Parser Natively"). One that returns an int returns 0 where its statements end, as C# does.
    /// </summary>
    public Function? TopLevelMain(CompilationUnitSyntax unit)
    {
        List<StatementSyntax> statements = [.. unit.Members.OfType<GlobalStatementSyntax>().Select(g => g.Statement)];
        if (model.GetEnclosingSymbol(statements[0].SpanStart) is not IMethodSymbol { IsStatic: true } symbol)
            return Fail<Function?>(statements[0], "these top-level statements", null);
        var closure = Closure(unit, symbol);
        var body = Statements(statements, 0);
        if (!closure.IsEmpty) body = new H.Block([.. closure, .. body.Statements]);
        if (symbol.ReturnType.SpecialType == SpecialType.System_Int32 && model.AnalyzeControlFlow(statements[0], statements[^1]) is { Succeeded: true, EndPointIsReachable: true })
            body = new H.Block([.. body.Statements, new H.Return(new Const(0, HType.I32)) { Span = At(statements[^1]) }]);
        // Spanned from its first statement's start to its last's end, as a method from its declaration's start to its end.
        var f = new Function(CSharpFrontend.NameOf(symbol), FunctionKind.Static, null, Parameters(symbol, unit), Type(symbol.ReturnType, unit), [.. _locals], body)
            { Span = SpanIn(unit.SyntaxTree, Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(statements[0].SpanStart, statements[^1].Span.End)) };
        return _failed ? null : f;
    }

    public Function? Method(BaseMethodDeclarationSyntax m)
    {
        var symbol = model.GetDeclaredSymbol(m)!;
        // A partial method's defining declaration: its implementation is lowered; without one, C# removes its calls.
        if (symbol.IsPartialDefinition) return null;
        // A [LibraryImport] declaration's extern implementation (LibraryImports): the library's function and the marshalling around it.
        if (symbol.IsExtern && m is MethodDeclarationSyntax importing && LibraryImports.Attribute(symbol) is { } import) return LibraryImport(importing, symbol, import);
        // An extern member of the core is a platform operation (NativeCore.Intrinsics) or a member it does not implement
        // yet, which calls refuse: neither has a body to lower.
        // NativeCore.Kernel32's extern methods are the system's functions of their names (TO-DO "M8: Console, Files and Arguments"),
        // and NativeCore.Icu's are icu.dll's (NativeCore.SystemLibraryOf).
        // One the core marks as never calling back (NativeCore.NeverCallsBackAttribute) is so marked in HNIR (Function.NeverCallsBack).
        if (symbol.IsExtern && NativeCore.IsCore(symbol) && NativeCore.SystemLibraryOf(symbol.ContainingType) is { } library)
        {
            var importName = symbol.Name;
            if (LibraryImports.Attribute(symbol) is { } imp)
                foreach (var arg in imp.NamedArguments)
                    if (arg.Key == "EntryPoint" && arg.Value.Value is string ep && ep.Length > 0)
                        importName = ep;
            return new Function(CSharpFrontend.NameOf(symbol), FunctionKind.Static, null,
                [.. symbol.Parameters.Select(p => new Parameter(p.Name, Type(p.Type, m)))], Type(symbol.ReturnType, m), [], H.Block.Of())
                { Span = At(m), ImportLibrary = library, ImportName = importName, NeverCallsBack = MarkedNeverCallsBack(symbol), CallingConvention = LibraryImports.SystemLibraryCallConvention(symbol, library) };
        }
        if (symbol.IsExtern) return NativeCore.IsCore(symbol) ? null : Fail<Function?>(m, "an extern method", null);
        if (ExtensionReceiver(symbol) is not null && (symbol.ContainingType.IsGenericType || symbol.IsGenericMethod))
            return Fail<Function?>(m, "a generic instance extension member", null);
        if (!symbol.IsStatic && ExtensionReceiver(symbol) is null && !IsProgramType(symbol.ContainingType)) return Fail<Function?>(m, "an instance method of this type", null);
        // An override of a method outside the program (ToString, Equals and the like) has no slot here yet. A struct's
        // overrides of object's methods have no slot either: they are its instance methods, which its StructDef names.
        var isStruct = symbol.ContainingType.TypeKind == TypeKind.Struct;
        if (symbol.IsOverride && (symbol.OverriddenMethod is not { } overridden
            || !(InProgram(overridden) || NativeCore.IsObjectMethod(overridden) || isStruct && NativeCore.ObjectMethodOf(symbol) is not null)))
            return Fail<Function?>(m, $"an override of '{symbol.OverriddenMethod?.ToDisplayString()}'", null);
        if (symbol.OverriddenMethod is { IsExtern: true } externBase && NativeCore.IsCore(externBase) && !(symbol.IsExtern && NativeCore.IsCore(symbol)))
            return Fail<Function?>(m, $"an override of '{externBase.ToDisplayString()}', which the native core does not implement yet,", null);
        var isVirtual = (symbol.IsVirtual || symbol.IsAbstract || symbol.IsOverride) && !isStruct;
        var parameters = Parameters(symbol, m);
        // An iterator's lambdas are in its MoveNext, whose closure would be its own; so are an async method's.
        var closure = symbol.IsIterator || symbol.IsAsync ? [] : Closure(m, symbol);
        var body = symbol.IsAbstract ? H.Block.Of()
            : symbol.IsIterator && symbol.IsAsync ? AsyncIterator(m, m.Body, symbol)
            : symbol.IsIterator ? Iterator(m, m.Body, symbol)
            : symbol.IsAsync ? Async(m, m.Body, m.ExpressionBody?.Expression, symbol)
            : m.Body is { } b ? Block(b)
            : m.ExpressionBody is { } e ? H.Block.Of(symbol.ReturnsVoid ? ExpressionStatement(e.Expression) : Returning(e.Expression, e))
            : Fail(m, "a method without a body", H.Block.Of());
        if (!closure.IsEmpty) body = new H.Block([.. closure, .. body.Statements]);
        var isStatic = symbol.IsStatic || ExtensionReceiver(symbol) is not null;
        var f = new Function(CSharpFrontend.NameOf(symbol),
            isStatic ? FunctionKind.Static : isVirtual ? FunctionKind.Virtual : FunctionKind.Instance,
            isStatic ? null : ClassName(symbol.ContainingType), parameters, Type(symbol.ReturnType, m), [.. _locals], body)
        {
            Span = At(m),
            ReturnsByRef = symbol.ReturnsByRef || symbol.ReturnsByRefReadonly,
            Overrides = symbol.IsOverride && !isStruct ? CSharpFrontend.NameOf(symbol.OverriddenMethod!) : null,
            IsAbstract = symbol.IsAbstract,
            TypeParameters = TypeParametersOf(StaticTypeParameters(symbol), m),
            NoInline = (symbol.MethodImplementationFlags & System.Reflection.MethodImplAttributes.NoInlining) != 0,
            ProcessorVersions = (symbol.MethodImplementationFlags & System.Reflection.MethodImplAttributes.AggressiveOptimization) != 0,
            PreserveNone = isStatic && symbol.GetAttributes().Any(a => a.AttributeClass?.Name == "NativeTailHandlerAttribute"),
            CallingConvention = isStatic ? LibraryImports.UnmanagedCallersOnlyConvention(symbol) : CallConvention.Default,
        };
        return _failed ? null : f;
    }

    /// <summary>
    /// C#'s type parameters with their constraints, as HNIR's: class, struct, unmanaged, notnull and new(), a base
    /// class, interfaces, other type parameters, the delegate constraint, a class constraint, and the enum constraint, one
    /// to the core's IEnumValue&lt;T&gt; too (TO-DO "Native C#: The Enum Constraint").
    /// </summary>
    ImmutableArray<TypeParameterDef> TypeParametersOf(ImmutableArray<ITypeParameterSymbol> parameters, SyntaxNode at) => [.. parameters.Select(p =>
    {
        if (parameters.Count(q => q.Name == p.Name) > 1) Fail<object?>(at, $"a type parameter '{p.Name}' that hides another", null);
        var constraints = (p.HasReferenceTypeConstraint ? TypeParameterConstraints.Class : 0) | (p.HasValueTypeConstraint ? TypeParameterConstraints.Struct : 0)
            | (p.HasUnmanagedTypeConstraint ? TypeParameterConstraints.Unmanaged : 0) | (p.HasNotNullConstraint ? TypeParameterConstraints.NotNull : 0)
            | (p.HasConstructorConstraint ? TypeParameterConstraints.New : 0);
        HType? baseClass = null;
        var interfaces = ImmutableArray.CreateBuilder<HType>();
        var convertsTo = ImmutableArray.CreateBuilder<string>();
        foreach (var c in p.ConstraintTypes)
            if (c is ITypeParameterSymbol other) convertsTo.Add(other.Name);
            // The delegate constraint only says the type argument is a delegate, a reference natively: a class constraint,
            // since a delegate's members are its type argument's (TO-DO "M6: Binder: Refusals V").
            else if (c.SpecialType is SpecialType.System_Delegate or SpecialType.System_MulticastDelegate) constraints |= TypeParameterConstraints.Class;
            // The enum constraint (TO-DO "Native C#: The Enum Constraint"): one to the core's IEnumValue<T> too, which each enum
            // implements (NativeCore.EnumValueFunctions), by whose static members the core's Enum members read the enum's.
            else if (c.SpecialType is SpecialType.System_Enum)
            {
                if (model.Compilation.GetTypeByMetadataName("NativeCore.IEnumValue`1") is not { } enumValue)
                    Fail<object?>(at, $"the constraint '{c.ToDisplayString()}'", null);
                else if (Type(enumValue.Construct(p), at) is var enumConstraint && !interfaces.Contains(enumConstraint)) interfaces.Add(enumConstraint);
            }
            else if (c.TypeKind == TypeKind.Interface)
            {
                if (Type(c, at) is var constraint && !interfaces.Contains(constraint)) interfaces.Add(constraint);
            }
            else baseClass = Type(c, at);
        return new TypeParameterDef(p.Name)
        {
            Constraints = constraints, BaseClass = baseClass, Interfaces = interfaces.ToImmutable(), ConvertsTo = convertsTo.ToImmutable(),
            Variance = NativeCore.VarianceOf(p),
        };
    })];

    /// <summary>
    /// Static fields: module globals. A constant initializer is the global's initial value; one that runs code is
    /// assigned by its class's initializer (<see cref="StaticInitializer"/>).
    /// </summary>
    public ImmutableArray<Global> StaticFields(FieldDeclarationSyntax f)
    {
        var globals = ImmutableArray.CreateBuilder<Global>();
        foreach (var v in f.Declaration.Variables)
            if (StaticGlobal((IFieldSymbol)model.GetDeclaredSymbol(v)!, v.Initializer?.Value, v) is { } global) globals.Add(global);
        return _failed ? [] : globals.ToImmutable();
    }

    /// <summary>A static field-like event's delegate: a module global, as a static field's (TO-DO "Native C#: Gaps in Everyday C#", item 4).</summary>
    public ImmutableArray<Global> StaticEvents(EventFieldDeclarationSyntax e)
    {
        var globals = ImmutableArray.CreateBuilder<Global>();
        foreach (var v in e.Declaration.Variables)
            if (model.GetDeclaredSymbol(v) is IEventSymbol ev)
                globals.Add(new Global(GlobalName(ev), Type(ev.Type, v)) { Span = At(v), TypeParameters = TypeParametersOf(AllTypeParameters(ev.ContainingType), v) });
        return _failed ? [] : globals.ToImmutable();
    }

    Global? StaticGlobal(IFieldSymbol field, ExpressionSyntax? initializer, SyntaxNode at)
    {
        var type = Type(field.Type, at);
        // A constant that lowers to a constant starts the global; anything else is assigned by the class's initializer. A
        // [ThreadStatic] field's initializer runs only on the thread that initializes the class, as .NET's, so it is
        // always assigned there (TO-DO "Async and Await").
        var threadLocal = IsThreadStatic(field);
        return new Global(GlobalName(field), type)
        {
            Span = At(at),
            Initial = !threadLocal && initializer is not null && model.GetConstantValue(initializer).HasValue ? Expr(initializer) as Const : null,
            TypeParameters = TypeParametersOf(AllTypeParameters(field.ContainingType), at),
            ThreadLocal = threadLocal,
        };
    }

    /// <summary>Whether a static field is C#'s [ThreadStatic]: each thread has its own.</summary>
    static bool IsThreadStatic(IFieldSymbol field) =>
        field.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.ThreadStaticAttribute");

    /// <summary>
    /// A property: the accessors it declares, each lowered as a function of its own (<see cref="Accessor"/>), and for a
    /// static auto-property the global that holds its value. An instance auto-property's value is a field of the class.
    /// </summary>
    public (ImmutableArray<IMethodSymbol> Accessors, Global? Backing) Property(PropertyDeclarationSyntax p)
    {
        var symbol = model.GetDeclaredSymbol(p)!;
        if (symbol.IsPartialDefinition) return ([], null);   // its implementation declares the accessors
        if (!symbol.IsStatic && !symbol.ContainingType.IsExtension && !IsProgramType(symbol.ContainingType)) return Fail<(ImmutableArray<IMethodSymbol>, Global?)>(p, "a property of this type", ([], null));
        if (!symbol.IsStatic && symbol.ContainingType.IsGenericType && symbol.ContainingType.IsExtension)
            return Fail<(ImmutableArray<IMethodSymbol>, Global?)>(p, "a generic instance extension member", ([], null));
        // An override of a property outside the program (Exception.Message and the like) has no slot here yet.
        if (symbol.IsOverride && (symbol.OverriddenProperty is not { } overridden || !InProgram(overridden)))
            return Fail<(ImmutableArray<IMethodSymbol>, Global?)>(p, $"an override of '{symbol.OverriddenProperty?.ToDisplayString()}'", ([], null));
        if (symbol.OverriddenProperty is { } overriddenProperty && NativeCore.IsCore(overriddenProperty)
            && (overriddenProperty.GetMethod ?? overriddenProperty.SetMethod) is { IsExtern: true } && !NativeCore.IsCore(symbol))
            return Fail<(ImmutableArray<IMethodSymbol>, Global?)>(p, $"an override of '{overriddenProperty.ToDisplayString()}', which the native core does not implement yet,", ([], null));
        ImmutableArray<IMethodSymbol> accessors = p.AccessorList is { } list
            ? [.. list.Accessors.Select(a => model.GetDeclaredSymbol(a)!)]
            : [symbol.GetMethod!];
        var backing = symbol.IsStatic && Backing(symbol) is { } field ? StaticGlobal(field, p.Initializer?.Value, p) : null;
        return _failed ? ([], null) : (accessors, backing);
    }

    /// <summary>An indexer: the accessors it declares, each a function with its index parameters (<see cref="Accessor"/>).</summary>
    public ImmutableArray<IMethodSymbol> Indexer(IndexerDeclarationSyntax ix)
    {
        var symbol = model.GetDeclaredSymbol(ix)!;
        if (!IsProgramType(symbol.ContainingType)) return Fail<ImmutableArray<IMethodSymbol>>(ix, "an indexer of this type", []);
        if (symbol.IsOverride && (symbol.OverriddenProperty is not { } overridden || !InProgram(overridden)))
            return Fail<ImmutableArray<IMethodSymbol>>(ix, $"an override of '{symbol.OverriddenProperty?.ToDisplayString()}'", []);
        return ix.AccessorList is { } list ? [.. list.Accessors.Select(a => model.GetDeclaredSymbol(a)!)] : [symbol.GetMethod!];
    }

    /// <summary>
    /// An event with its own add and remove accessors (TO-DO "Native C#: Events With Their Own Accessors"): the accessors, each a function
    /// (<see cref="Accessor"/>), instance, virtual or static as the event is.
    /// </summary>
    public ImmutableArray<IMethodSymbol> Event(EventDeclarationSyntax e)
    {
        var symbol = model.GetDeclaredSymbol(e)!;
        if (!symbol.IsStatic && !IsProgramType(symbol.ContainingType)) return Fail<ImmutableArray<IMethodSymbol>>(e, "an event of this type", []);
        if (symbol.IsOverride && (symbol.OverriddenEvent is not { } overridden || !InProgram(overridden)))
            return Fail<ImmutableArray<IMethodSymbol>>(e, $"an override of '{symbol.OverriddenEvent?.ToDisplayString()}'", []);
        return _failed ? [] : [.. new[] { symbol.AddMethod, symbol.RemoveMethod }.OfType<IMethodSymbol>()];
    }

    /// <summary>
    /// A class's field-like event's add or remove accessor (TO-DO "Native C#: Events With Their Own Accessors"): its delegate field
    /// combined with the handler, or the handler removed from it, as C#'s accessors do (without their atomic exchange, as the
    /// field's += does natively); abstract for an abstract event, which has no field. An interface's slot, an override and a
    /// subscription through the accessors call it; += and -= on the class's own field-like event use the field.
    /// </summary>
    public Function? FieldLikeAccessor(IEventSymbol ev, IMethodSymbol symbol, SyntaxNode at)
    {
        if (!IsProgramType(ev.ContainingType)) return Fail<Function?>(at, "an event of this type", null);
        if (ev.IsOverride && (ev.OverriddenEvent is not { } overridden || !InProgram(overridden)))
            return Fail<Function?>(at, $"an override of '{ev.OverriddenEvent?.ToDisplayString()}'", null);
        var body = H.Block.Of();
        if (!symbol.IsAbstract)
        {
            Expr field = ev.IsStatic
                ? new GlobalRef(GlobalName(ev)) { Span = At(at) }
                : new FieldRef(new ParamRef(This) { Span = At(at) }, ClassName(ev.ContainingType), ev.Name) { Span = At(at) };
            var handler = new ParamRef(ParameterName(symbol.Parameters[0])) { Span = At(at) };
            body = H.Block.Of(new Assign(field, symbol.MethodKind == MethodKind.EventAdd ? new CombineDelegates(field, handler) { Span = At(at) }
                : new RemoveDelegate(field, handler) { Span = At(at) }) { Span = At(at) });
        }
        var isVirtual = !ev.IsStatic && (symbol.IsVirtual || symbol.IsAbstract || symbol.IsOverride);
        var kind = ev.IsStatic ? FunctionKind.Static : isVirtual ? FunctionKind.Virtual : FunctionKind.Instance;
        return _failed ? null : new Function(CSharpFrontend.NameOf(symbol), kind, ev.IsStatic ? null : ClassName(symbol.ContainingType),
            Parameters(symbol, at), Type(symbol.ReturnType, at), [], body)
        {
            Span = At(at),
            Overrides = symbol.IsOverride && symbol.OverriddenMethod is { } overriddenAccessor ? CSharpFrontend.NameOf(overriddenAccessor) : null,
            IsAbstract = symbol.IsAbstract,
            TypeParameters = TypeParametersOf(StaticTypeParameters(symbol), at),
        };
    }

    /// <summary>
    /// A get, set or init accessor of a property or an indexer: a function named as Roslyn names it (get_X, set_X,
    /// get_Item), static, instance or virtual as its property is. Without a body, it reads or writes the property's
    /// backing field.
    /// </summary>
    public Function? Accessor(BasePropertyDeclarationSyntax p, IMethodSymbol symbol)
    {
        // An extern accessor of the core is not implemented yet, like an extern method: nothing to lower.
        if (symbol.IsExtern && NativeCore.IsCore(symbol)) return null;
        var syntax = p.AccessorList?.Accessors.FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(model.GetDeclaredSymbol(a), symbol));
        var arrow = syntax is not null ? syntax.ExpressionBody
            : p is PropertyDeclarationSyntax property ? property.ExpressionBody : (p as IndexerDeclarationSyntax)?.ExpressionBody;
        var getter = symbol.MethodKind == MethodKind.PropertyGet;
        var isVirtual = symbol.IsVirtual || symbol.IsAbstract || symbol.IsOverride;
        var parameters = Parameters(symbol, p);
        // An iterator's lambdas are in its MoveNext, whose closure would be its own.
        var closure = symbol.IsIterator ? [] : Closure((SyntaxNode?)syntax ?? p, symbol);
        var body = symbol.IsAbstract ? H.Block.Of()
            : arrow is not null ? H.Block.Of(getter ? Returning(arrow.Expression, arrow) : ExpressionStatement(arrow.Expression))
            : syntax?.Body is { } b ? symbol.IsIterator ? Iterator(syntax, b, symbol) : Block(b)
            : Backing((IPropertySymbol)symbol.AssociatedSymbol!) is { } field
                ? H.Block.Of(getter ? new H.Return(FieldOf(field, null, p)) { Span = At(p) } : new Assign(FieldOf(field, null, p), new ParamRef("value")) { Span = At(p) })
            : Fail(p, "an accessor without a body", H.Block.Of());
        var isStatic = symbol.IsStatic || ExtensionReceiver(symbol) is not null;
        var f = new Function(CSharpFrontend.NameOf(symbol),
            isStatic ? FunctionKind.Static : isVirtual ? FunctionKind.Virtual : FunctionKind.Instance,
            isStatic ? null : ClassName(symbol.ContainingType), parameters, Type(symbol.ReturnType, p), [.. _locals], body)
        {
            Span = At(syntax ?? (SyntaxNode)p),
            ReturnsByRef = symbol.ReturnsByRef || symbol.ReturnsByRefReadonly,
            Overrides = symbol.IsOverride && symbol.OverriddenMethod is { } overridden ? CSharpFrontend.NameOf(overridden) : null,
            IsAbstract = symbol.IsAbstract,
            TypeParameters = TypeParametersOf(StaticTypeParameters(symbol), p),
        };
        if (!closure.IsEmpty) f = f with { Body = new H.Block([.. closure, .. f.Body.Statements]) };
        return _failed ? null : f;
    }

    /// <summary>
    /// A function's own type parameters, after its type's for a static one: a static function has no owner to have
    /// them from, and a call names its type's arguments first, as for any function of a generic type.
    /// </summary>
    static ImmutableArray<ITypeParameterSymbol> StaticTypeParameters(IMethodSymbol symbol) =>
        symbol.IsStatic ? [.. AllTypeParameters(symbol.ContainingType), .. symbol.TypeParameters] : symbol.TypeParameters;

    public Function? Constructor(ConstructorDeclarationSyntax c)
    {
        var symbol = model.GetDeclaredSymbol(c)!;
        if (symbol.IsPartialDefinition) return null;   // its implementation is the constructor
        if (symbol.IsStatic) return null;   // its body runs in the class's initializer (StaticInitializer)
        if (symbol.IsExtern && NativeCore.IsCore(symbol)) return null;   // not implemented yet; creations refuse it
        if (!IsProgramType(symbol.ContainingType)) return Fail<Function?>(c, "a constructor of this type", null);
        var parameters = Parameters(symbol, c);
        var body = new List<Stmt>(Closure(c, symbol));
        body.AddRange(Prologue(symbol.ContainingType, c.Initializer, c));
        if (c.Body is { } b) body.Add(Block(b));
        else if (c.ExpressionBody is { } e) body.Add(ExpressionStatement(e.Expression));
        return ConstructorFunction(symbol, parameters, body, c);
    }

    /// <summary>
    /// ~ClassName(): a native destructor (NC-003), which Free runs derived to base. Stage 0 compiles it as a CLR
    /// finalizer instead (Plan §9.3), so its order is observable only natively.
    /// </summary>
    public Function? Destructor(DestructorDeclarationSyntax d)
    {
        var symbol = model.GetDeclaredSymbol(d)!;
        if (!IsProgramClass(symbol.ContainingType)) return Fail<Function?>(d, "a destructor of this type", null);
        var parameters = Parameters(symbol, d);
        var body = d.Body is { } b ? Block(b)
            : d.ExpressionBody is { } e ? H.Block.Of(ExpressionStatement(e.Expression))
            : Fail(d, "a destructor without a body", H.Block.Of());
        // In a class derived from a class of another language's unit, whose objects its language's virtual destructor destroys
        // (Pascal's Destroy): its override of the nearest one above it, its body and then that one's, as Pascal's inherited Destroy
        // at a destructor's end and as C#'s destructors run derived to base ("Across" slice 5, Documents/architecture/
        // pascal-csharp-across-draft.md, section 7.7).
        if (DestructorAbove(symbol.ContainingType) is { } above)
            return _failed ? null : new Function(CSharpFrontend.NameOf(symbol), FunctionKind.Virtual, ClassName(symbol.ContainingType), parameters, HType.Void, [.. _locals],
                H.Block.Of(new Try(body, [], H.Block.Of(new ExprStmt(new Call(above, [new ParamRef(parameters[0].Name)])) { Span = At(d) })) { Span = At(d) })) { Span = At(d), Overrides = above };
        var f = new Function(CSharpFrontend.NameOf(symbol), FunctionKind.Destructor, ClassName(symbol.ContainingType),
            parameters, HType.Void, [.. _locals], body) { Span = At(d) };
        return _failed ? null : f;
    }

    /// <summary>
    /// The function of the virtual destructor nearest above a class that another language's unit's class has, a view's (Pascal's
    /// Destroy, or an override of it) or a C# class's override of it (its ~C()); null where no base is of another language's unit.
    /// </summary>
    static string? DestructorAbove(INamedTypeSymbol type)
    {
        if (CSharpFrontend.t_declaredDestructors is not { Count: > 0 } destructors) return null;
        for (var b = type.BaseType; b is not null && b.SpecialType != SpecialType.System_Object; b = b.BaseType)
        {
            foreach (var m in b.OriginalDefinition.GetMembers().OfType<IMethodSymbol>())
            {
                if (destructors.Contains(m)) return CSharpFrontend.NameOf(m);
                if (m.MethodKind == MethodKind.Destructor && !CSharpFrontend.InDeclaredView(m) && DestructorAbove(b.OriginalDefinition) is not null) return CSharpFrontend.NameOf(m);
            }
        }
        return null;
    }

    /// <summary>A field of a native class, without an instance expression of this; or a static field of the program, a global.</summary>
    Expr Field(ExpressionSyntax? instance, IFieldSymbol f, SyntaxNode at)
    {
        // A constant of a reference type, null (`const ConstantValue? NotAvailable = null`; TO-DO "M6: Binder: the Platform's Stages"), has no storage either.
        if (f.IsConst && f.ConstantValue is null && f.Type.IsReferenceType) return new Const(null, HType.Null) { Span = At(at) };
        // A static field of a .NET type the core implements: its core method (NativeCore.StaticFieldImplementation).
        if (f.IsStatic && !InProgram(f) && NativeCore.StaticFieldImplementation(f, model.Compilation) is { } getter)
            return new Call(CSharpFrontend.NameOf(getter), []) { Span = At(at) };
        if (f.IsStatic ? !InProgram(f) : !IsProgramType(f.ContainingType)) return Fail<Expr>(at, "a field of this type", new Const(0, HType.I32));
        return FieldOf(f, instance, at);
    }

    /// <summary>A field-like event's delegate: its class's field of its name, or a static one's global (GlobalName).</summary>
    Expr EventField(IEventSymbol ev, ExpressionSyntax? instance, SyntaxNode at) => ev.IsStatic
        ? new GlobalRef(GlobalName(ev)) { Span = At(at), TypeArguments = TypeArgumentsOf(ev.ContainingType, at) }
        : new FieldRef(instance is null ? ThisRef(at) : InstanceOf(instance, ev.ContainingType), ClassName(ev.ContainingType), ev.Name) { Span = At(at) };

    /// <summary>
    /// A volatile field's read (TO-DO "Async and Await II"): an acquire, as .NET's, HNIR's atomic read of it; of a field too
    /// narrow for one (a bool, a byte, a char, a short), the read, then a fence.
    /// </summary>
    Expr VolatileRead(Expr place, IFieldSymbol f, SyntaxNode at)
    {
        if (Atomically(Type(f.Type, at))) return new Atomic(AtomicOp.Read, place, null, null) { Span = At(at) };
        var held = new LocalRef(Temporary(f.Type, at)) { Span = At(at) };
        return new Sequence([new Assign(held, place) { Span = At(at) }, new ExprStmt(new Atomic(AtomicOp.Fence, null, null, null) { Span = At(at) }) { Span = At(at) }], held) { Span = At(at) };
    }

    /// <summary>A volatile field's write: a release, HNIR's atomic write; of a field too narrow for one, a fence, then the write.</summary>
    Stmt VolatileWrite(Expr place, Expr value, IFieldSymbol f, SyntaxNode at) => Atomically(Type(f.Type, at))
        ? new ExprStmt(new Atomic(AtomicOp.Write, place, value, null) { Span = At(at) }) { Span = At(at) }
        : H.Block.Of(new ExprStmt(new Atomic(AtomicOp.Fence, null, null, null) { Span = At(at) }) { Span = At(at) }, new Assign(place, value) { Span = At(at) });

    /// <summary>Whether HNIR's atomic reads and writes take a type: a 32- or 64-bit integer, an enum of one, a float, a double, a pointer or a reference.</summary>
    static bool Atomically(HType t) => t switch
    {
        PrimitiveType { Kind: PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.I64 or PrimitiveKind.U64 or PrimitiveKind.NInt or PrimitiveKind.NUInt or PrimitiveKind.F32 or PrimitiveKind.F64 } => true,
        EnumType e => Atomically(e.Underlying),
        PointerType or ClassType or StringType or ArrayType or ObjectType or DelegateType or InterfaceType => true,
        _ => false,
    };

    Expr FieldOf(IFieldSymbol f, ExpressionSyntax? instance, SyntaxNode at)
    {
        // A view's constant of a distinct type, a static field without an HNIR name: 0, its value, which C# has no constant of (DeclaredViews;
        // the across draft's section 6.14).
        if (f.IsStatic && Distinct(f.Type) is { } distinct && CSharpFrontend.InDeclaredView(f) && CSharpFrontend.t_declaredNames?.ContainsKey(f.OriginalDefinition) != true)
            return new Default(distinct) { Span = At(at) };
        if (f.IsStatic) return new GlobalRef(GlobalName(f)) { Span = At(at), TypeArguments = TypeArgumentsOf(f.ContainingType, at) };
        // A union's field that shares its first's storage: that one's bits, reinterpreted.
        if (UnionStorage(f) is { } storage) return new BitCast(FieldOf(storage, instance, at), Type(f.Type, at)) { Span = At(at) };
        var field = new FieldRef(instance is null ? ThisRef(at) : InstanceOf(instance, f.ContainingType), ClassName(f.ContainingType), FieldName(f)) { Span = At(at) };
        // A fixed-size buffer read is its address, a pointer to its first element (C#).
        return f.IsFixedSizeBuffer ? new AddressOf(field) { Span = At(at) } : field;
    }

    /// <summary>A field's HNIR type: a fixed-size buffer's is its elements inline (TO-DO "M8: Pointers").</summary>
    HType FieldType(IFieldSymbol f, SyntaxNode at) =>
        f is { IsFixedSizeBuffer: true, Type: IPointerTypeSymbol buffer } ? new FixedBufferType(Type(buffer.PointedAtType, at), f.FixedSize) : Type(f.Type, at);
}
