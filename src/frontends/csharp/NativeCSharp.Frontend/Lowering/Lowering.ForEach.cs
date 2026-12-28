// The lowering's foreach loops (Lowering.cs): over arrays, patterns, interfaces and the core's enumerators.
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
    /// What a foreach does with each element, converted to the target's type: assign its variable, or for `foreach (var
    /// (a, b) in ...)` hold it and deconstruct it into its variables, as a deconstruction does.
    /// </summary>
    sealed record ForEachTarget(ITypeSymbol Type, Func<Expr, IEnumerable<Stmt>> Bind);

    ForEachTarget? TargetOf(CommonForEachStatementSyntax each, ForEachStatementInfo info)
    {
        if (each is ForEachStatementSyntax single && model.GetDeclaredSymbol(single) is ILocalSymbol variable)
        {
            // A captured one: a closure made for each iteration, which its field takes the element in.
            if (_closureOf.TryGetValue(variable, out var iteration))
                return new(variable.Type, current => [.. Allocation(iteration, each), new Assign(new FieldRef(new ArrayElement(new LocalRef(iteration.Local), new Const(0, HType.I32)),
                    iteration.Type.Name, iteration.Fields[variable]) { Span = At(each) }, current) { Span = At(each) }]);
            var name = DeclareLocal(variable, Type(variable.Type, each));
            return new(variable.Type, current => [new Assign(new LocalRef(name), current) { Span = At(each) }]);
        }
        if (each is ForEachVariableStatementSyntax deconstructing && info.ElementType is { } element)
        {
            var held = new LocalRef(Temporary(element, each)) { Span = At(each) };
            return new(element, current =>
            {
                // Captured variables: a closure made for each iteration, whose fields the deconstruction assigns.
                var statements = new List<Stmt>(Entered(each)) { new Assign(held, current) { Span = At(each) } };
                AssignTo(deconstructing.Variable, new Held(held, element, []), statements, each);
                return statements;
            });
        }
        return null;
    }

    /// <summary>
    /// foreach over an array or a string: the collection in a temporary, then a loop over its indexes whose step
    /// advances the index, so continue reaches it.
    /// </summary>
    IEnumerable<Stmt> ForEach(CommonForEachStatementSyntax each)
    {
        // await foreach (Async.cs; TO-DO "Async and Await II").
        if (each.AwaitKeyword.IsKind(SyntaxKind.AwaitKeyword)) return AwaitForEach(each);
        var collectionType = model.GetTypeInfo(each.Expression).Type;
        var isString = IsString(collectionType);
        var info = model.GetForEachStatementInfo(each);
        if (TargetOf(each, info) is not { } target) return [Fail<Stmt>(each, "this foreach", H.Block.Of())];
        // A rectangular array: its items, row by row, as .NET enumerates it (Array2D's and ArrayND's Items; TO-DO "M6: Binder: foreach and Collection Expressions II").
        var rectangular = collectionType is IArrayTypeSymbol { Rank: > 1 } rows ? rows : null;
        if (collectionType is not IArrayTypeSymbol { Rank: 1 } && rectangular is null && !isString && info is { GetEnumeratorMethod: not null } pattern)
            return pattern.GetEnumeratorMethod.ContainingType.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T
                // The non-generic IEnumerable, but not a rectangular array's (System.Array's GetEnumerator).
                || pattern.GetEnumeratorMethod.ContainingType.SpecialType == SpecialType.System_Collections_IEnumerable && collectionType is not IArrayTypeSymbol
                // A native interface's own GetEnumerator that gives one (IDictionary's, an IDictionaryEnumerator; TO-DO "M6: Binder: Non-Generic Interfaces").
                || collectionType is not IArrayTypeSymbol && pattern.GetEnumeratorMethod.ContainingType is { TypeKind: TypeKind.Interface } owner && IsNativeInterface(owner)
                    && pattern.GetEnumeratorMethod.ReturnType is INamedTypeSymbol { TypeKind: TypeKind.Interface } given && IsNativeInterface(given)
                // A class's own GetEnumerator that gives a native IEnumerator<T> (MatchCollection's; TO-DO "M6: Binder: Regular Expressions"),
                // a .NET class's the core has a class of its own for too, whose GetEnumerator is called (CoreTwinMethod; Array.AsReadOnly's
                // ReadOnlyCollection<T>, TO-DO "Native C#: .NET's Classes in .NET's Signatures").
                || pattern.GetEnumeratorMethod.ReturnType is INamedTypeSymbol { TypeKind: TypeKind.Interface } returned && IsNativeInterface(returned)
                    && (Callable(pattern.GetEnumeratorMethod) || !pattern.GetEnumeratorMethod.IsStatic && CoreTwinMethod(pattern.GetEnumeratorMethod) is not null)
                // An array held as System.Array: the core's Array.GetEnumerator, its IEnumerable's (TO-DO "Native C#: Enum's Members by Type and Format").
                || collectionType?.SpecialType == SpecialType.System_Array
                ? InterfaceForEach(each, pattern, target) : PatternForEach(each, pattern, target);
        if (!(collectionType is IArrayTypeSymbol { Rank: 1 } || isString || rectangular is not null) || !ElementConvertible(info.ElementConversion, target.Type))
            return [Fail<Stmt>(each, "this foreach", H.Block.Of())];
        var collection = $"$each{_temporaries++}";
        _locals.Add(new Local(collection, rectangular is not null ? new ArrayType(TypeArgument(rectangular.ElementType, each.Expression)) : Type(collectionType, each.Expression)));
        var start = new List<Stmt>();
        // A constant string is its text; another collection is lowered as it is.
        Expr items = model.GetConstantValue(each.Expression) is { HasValue: true, Value: string text } ? new Const(text, HType.String) : Unconverted(each.Expression);
        if (rectangular is not null && Type(rectangular, each.Expression) is StructType grid)
        {
            var whole = Temporary(rectangular, each.Expression);
            start.Add(new Assign(new LocalRef(whole), items) { Span = At(each.Expression) });
            items = new FieldRef(new LocalRef(whole), grid.Name, "Items") { Span = At(each.Expression) };
        }
        var index = $"$index{_temporaries++}";
        _locals.Add(new Local(index, HType.I32));
        Expr current = Element(isString ? new StringChar(new LocalRef(collection), new LocalRef(index)) : new ArrayElement(new LocalRef(collection), new LocalRef(index)),
            info.ElementConversion, target.Type, each, info.ElementType);
        Expr length = isString ? new StringLength(new LocalRef(collection)) : new ArrayLength(new LocalRef(collection));
        var body = new H.Block([.. target.Bind(current), .. AsBlock(each.Statement).Statements]);
        // The index's start and step at the statement's line, which the loop's condition then has too.
        var step = H.Block.Of(new Assign(new LocalRef(index), new Binary(BinaryOp.Add, new LocalRef(index), new Const(1, HType.I32))) { Span = At(each) });
        return [
            .. start,
            // Roslyn converts the collection for its enumerator pattern; the loop indexes it as it is.
            new Assign(new LocalRef(collection), items) { Span = At(each.Expression) },
            new Assign(new LocalRef(index), new Const(0, HType.I32)) { Span = At(each) },
            new While(new Binary(BinaryOp.Lt, new LocalRef(index), length), body) { Span = At(each), Step = step },
        ];
    }

    /// <summary>
    /// foreach over a type with C#'s enumerator pattern (Roslyn's ForEachStatementInfo): the enumerator in a temporary,
    /// then while (e.MoveNext()) { item = e.Current; body }, in a try whose finally calls the enumerator's own Dispose
    /// when it has one. The methods must be the program's, or a .NET struct's that the core stands in for; a struct
    /// enumerator is called on its temporary.
    /// </summary>
    IEnumerable<Stmt> PatternForEach(CommonForEachStatementSyntax each, ForEachStatementInfo info, ForEachTarget target)
    {
        var (getEnumerator, moveNext, current, disposing) = (info.GetEnumeratorMethod, info.MoveNextMethod, info.CurrentProperty, info.DisposeMethod);
        // A .NET collection the core has a class of its own of the same name for (the List<T> that .NET's ToList gives):
        // the core's class's enumerator pattern (TO-DO "M6: Binder: Refusals V").
        if (getEnumerator is { IsExtensionMethod: false } && !Callable(getEnumerator) && CoreCounterpart(model.GetTypeInfo(each.Expression).Type) is { } core
            && core.GetMembers("GetEnumerator").OfType<IMethodSymbol>().FirstOrDefault(m => m is { IsStatic: false, Parameters.IsEmpty: true, DeclaredAccessibility: Accessibility.Public })
                is { ReturnType: var coreEnumerator } coreGetEnumerator)
        {
            getEnumerator = coreGetEnumerator;
            moveNext = coreEnumerator.GetMembers("MoveNext").OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.IsEmpty);
            current = coreEnumerator.GetMembers("Current").OfType<IPropertySymbol>().FirstOrDefault();
            disposing = coreEnumerator.GetMembers("Dispose").OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.IsEmpty);
        }
        if (getEnumerator is null || moveNext is null || current is null
            || Getter(current) is not { } currentGetter || !Callable(getEnumerator) || !Callable(moveNext) || !Callable(currentGetter)
            || getEnumerator.IsExtensionMethod || !ElementConvertible(info.ElementConversion, target.Type))
            return [Fail<Stmt>(each, "foreach over this type", H.Block.Of())];
        var enumerator = new LocalRef(Temporary(getEnumerator.ReturnType, each)) { Span = At(each) };
        var body = new H.Block([.. target.Bind(Element(CallOn(currentGetter, enumerator, false, [], each), info.ElementConversion, target.Type, each, info.ElementType)),
            .. AsBlock(each.Statement).Statements]);
        Stmt loop = new While(CallOn(moveNext, enumerator, false, [], each), body) { Span = At(each) };
        if (disposing is { } dispose)
        {
            var implementation = dispose.ContainingType.TypeKind == TypeKind.Interface
                ? getEnumerator.ReturnType.FindImplementationForInterfaceMember(dispose) as IMethodSymbol : dispose;
            if (implementation is null || !Callable(implementation)) return [Fail<Stmt>(each, "this enumerator's Dispose", H.Block.Of())];
            loop = new H.Try(H.Block.Of(loop), [], H.Block.Of(new ExprStmt(CallOn(implementation, enumerator, false, [], each)) { Span = At(each) })) { Span = At(each) };
        }
        // A T? collection is its value, checked (InvalidOperationException), as C# takes its Value (TO-DO "M6: Binder: the Platform's Stages").
        var gotten = NullableOf(model.GetTypeInfo(each.Expression).Type) is not null
            ? CallOn(getEnumerator, new ValueOf(Expr(each.Expression), true) { Span = At(each.Expression) }, false, [], each)
            : CallOf(getEnumerator, each.Expression, [], each);
        return [new Assign(enumerator, gotten) { Span = At(each) }, loop];
    }

    /// <summary>The core's own class of a .NET class's name, constructed alike (List&lt;T&gt;); null for another type.</summary>
    INamedTypeSymbol? CoreCounterpart(ITypeSymbol? t) =>
        t is INamedTypeSymbol { TypeKind: TypeKind.Class } n && !InProgram(n)
        && model.Compilation.Assembly.GetTypeByMetadataName(n.OriginalDefinition.ContainingNamespace.ToDisplayString() + "." + n.OriginalDefinition.MetadataName) is { } core
        && NativeCore.IsCore(core) && core.Arity == n.Arity
            ? n.IsGenericType ? core.Construct([.. n.TypeArguments]) : core : null;

    /// <summary>An enumerator pattern's method: the program's, or one of a .NET struct the core stands in for (string.EnumerateRunes's).</summary>
    bool Callable(IMethodSymbol m) => InProgram(m) || NativeCore.StandInStructName(m.ContainingType) is not null;

    /// <summary>
    /// foreach through IEnumerable&lt;T&gt; (a reference to it, or a class converted to it): the enumerator through the
    /// interface, then while (e.MoveNext()) { item = e.Current; body } in a try whose finally calls Dispose and frees the
    /// enumerator, which the loop owns (Documents/architecture/enumerables-v1-draft.md, section 2). Over a call of an
    /// iterator method of the program, or a property whose get accessor is one, the loop owns the iterator too, a new
    /// object nothing else holds, and frees it after the enumerator. A class's own GetEnumerator that gives an
    /// IEnumerator&lt;T&gt; is called as it is, the enumerator then used through the interface. Through the non-generic
    /// IEnumerable (TO-DO "M6: Binder: Non-Generic Interfaces"), each element is an object, converted as an explicit cast converts it, and the
    /// enumerator is disposed of where it is an IDisposable at run time, as C# says; its base's members (IEnumerator's,
    /// of an IDictionaryEnumerator) are called through the base's table.
    /// </summary>
    IEnumerable<Stmt> InterfaceForEach(CommonForEachStatementSyntax each, ForEachStatementInfo info, ForEachTarget target)
    {
        var enumerable = info.GetEnumeratorMethod!.ContainingType;
        var throughInterface = enumerable.TypeKind == TypeKind.Interface;
        if (info.GetEnumeratorMethod.ReturnType is not INamedTypeSymbol enumerator || throughInterface && !IsNativeInterface(enumerable) || !IsNativeInterface(enumerator)
            || info.CurrentProperty?.GetMethod is not { } current || info.MoveNextMethod is not { } moveNext || !ElementConvertible(info.ElementConversion, target.Type))
            return [Fail<Stmt>(each, "foreach over this type", H.Block.Of())];
        var collection = Expr(each.Expression);
        if (throughInterface && !SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(each.Expression).Type, enumerable))
            collection = new H.Convert(collection, Type(enumerable, each.Expression)) { Span = At(each.Expression) };
        var start = new List<Stmt>();
        var cleanup = new List<Stmt>();
        if ((each.Expression is InvocationExpressionSyntax call ? model.GetSymbolInfo(call).Symbol as IMethodSymbol
                : (model.GetSymbolInfo(each.Expression).Symbol as IPropertySymbol)?.GetMethod) is { IsIterator: true, IsVirtual: false, IsAbstract: false, IsOverride: false } iterator
            && InProgram(iterator))
        {
            var iteratorObject = new LocalRef(Temporary(enumerable, each)) { Span = At(each) };
            start.Add(new Assign(iteratorObject, collection) { Span = At(each) });
            collection = iteratorObject;
            cleanup.Add(new H.Free(iteratorObject) { Span = At(each) });
        }
        var held = new LocalRef(Temporary(enumerator, each)) { Span = At(each) };
        var body = new H.Block([.. target.Bind(Element(MemberSlotCall(enumerator, current, held, each), info.ElementConversion, target.Type, each, info.ElementType)),
            .. AsBlock(each.Statement).Statements]);
        var loop = new While(MemberSlotCall(enumerator, moveNext, held, each), body) { Span = At(each) };
        var disposable = model.Compilation.GetSpecialType(SpecialType.System_IDisposable);
        var dispose = BaseMember(SpecialType.System_IDisposable, "Dispose");
        Stmt disposal = InterfaceMethods(enumerator).Contains(dispose, SymbolEqualityComparer.Default) || enumerator.AllInterfaces.Contains(disposable, SymbolEqualityComparer.Default)
            ? new ExprStmt(MemberSlotCall(enumerator, dispose, held, each)) { Span = At(each) }
            : IsNativeInterface(disposable) ? new If(new TypeTest(held, Type(disposable, each)) { Span = At(each) },
                H.Block.Of(new ExprStmt(SlotCall(disposable, dispose, new H.Convert(held, Type(disposable, each)) { Span = At(each) }, each)) { Span = At(each) }), null) { Span = At(each) }
            : H.Block.Of();
        cleanup.InsertRange(0, [disposal, new H.Free(held) { Span = At(each) }]);
        var made = throughInterface ? SlotCall(enumerable, info.GetEnumeratorMethod, collection, each) : CallOn(info.GetEnumeratorMethod, collection, false, [], each);
        return [.. start, new Assign(held, made) { Span = At(each) }, new H.Try(H.Block.Of(loop), [], new H.Block([.. cleanup])) { Span = At(each) }];
    }

    /// <summary>A method of an interface or of a base it extends, on a reference to it: a base's through the base's table.</summary>
    Expr MemberSlotCall(INamedTypeSymbol i, IMethodSymbol method, Expr receiver, SyntaxNode at) =>
        InterfaceMethods(i).Contains(method, SymbolEqualityComparer.Default) ? SlotCall(i, method, receiver, at)
            : SlotCall(method.ContainingType, method, new H.Convert(receiver, Type(method.ContainingType, at)) { Span = At(at) }, at);

    /// <summary>
    /// Whether foreach can convert each element to its variable's type, as C# does with an explicit cast: as it is, a
    /// numeric conversion, an upcast, or a downcast to a native class, a string or a native interface, which HNIR checks
    /// (InvalidCastException), or an object unboxed (the non-generic IEnumerable's; TO-DO "M6: Binder: Non-Generic Interfaces").
    /// </summary>
    bool ElementConvertible(Conversion conversion, ITypeSymbol type) =>
        conversion.IsIdentity || conversion.IsNumeric || conversion.IsReference && (conversion.IsImplicit || IsNativeClass(type) || IsString(type) || IsNativeInterface(type))
        // A cast to a type parameter, which the specialization pass makes (TO-DO "M6: Binder: foreach and Collection Expressions II").
        || type is ITypeParameterSymbol && (conversion.IsReference || conversion.IsUnboxing)
        || conversion.IsUnboxing && (type is { SpecialType: not SpecialType.None } or { TypeKind: TypeKind.Enum } || IsProgramStruct(type) || NativeCore.StandInStructName(type) is not null || NativeCore.DefinesStruct(type));

    /// <summary>
    /// An element of the collection's <paramref name="element"/> type as foreach's variable takes it: converted to its type unless it
    /// is of it, a box unboxed, an array by an implicit conversion as Adapted converts it, one that would natively be another array
    /// refused (TO-DO "Native C#: An Array Whose Elements Change Their Representation Converted as the Same Array").
    /// </summary>
    Expr Element(Expr current, Conversion conversion, ITypeSymbol type, SyntaxNode at, ITypeSymbol? element) =>
        conversion.IsIdentity ? current : conversion.IsUnboxing ? new Unbox(current, Type(type, at)) { Span = At(at) }
        : element is IArrayTypeSymbol && conversion is { IsImplicit: true, IsReference: true }
            ? Adapted(current, element, type, at) ?? Fail(at, $"an array converted to '{Generically(type)}' by foreach", current)
        : new H.Convert(current, Type(type, at)) { Span = At(at) };
}
