// The lowering's using statements and declarations, and the disposers they call (Lowering.cs).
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
    /// using (NC-002 as amended, Plan §4.7): each resource is disposed, when its type implements IDisposable, and then
    /// freed, on every exit from the scope; several are released in reverse order. Lowered as
    /// <c>r = …; try { try { body } finally { if (r != null) r.Dispose(); } } finally { Free(r); }</c>, which keeps
    /// §4.7's order (Dispose, then Free even if Dispose throws) without a try inside a finally. A struct resource is
    /// only disposed, on its variable: <c>r = …; try { body } finally { r.Dispose(); }</c>. await using (TO-DO "Async and Await
    /// II") awaits each resource's DisposeAsync in a finally that awaits (Async.cs's AwaitingFinally), then frees it.
    /// </summary>
    Stmt Using(VariableDeclarationSyntax? declaration, ExpressionSyntax? expression, Func<H.Block> body, SyntaxNode at)
    {
        var awaited = at is UsingStatementSyntax { AwaitKeyword.RawKind: (int)SyntaxKind.AwaitKeyword } or LocalDeclarationStatementSyntax { AwaitKeyword.RawKind: (int)SyntaxKind.AwaitKeyword };
        if (awaited && _iterator is not { Async: true }) return Fail<Stmt>(at, "await using outside an async method", H.Block.Of());
        var resources = new List<(Expr Resource, ITypeSymbol? Type, Stmt Acquire)>();
        if (declaration is not null)
        {
            foreach (var v in declaration.Variables)
            {
                var local = (ILocalSymbol)model.GetDeclaredSymbol(v)!;
                // A variable a lambda or a local function captures is its closure's, where the resource is acquired, disposed and freed, as C# hoists it.
                Expr resource = _closureOf.ContainsKey(local) ? Variable(local, v) : new LocalRef(DeclareLocal(local, Type(local.Type, v)));
                resources.Add((resource, local.Type, new Assign(resource, Expr(v.Initializer!.Value)) { Span = At(v) }));
            }
        }
        else
        {
            // The expression form captures the value when the statement starts, so the object freed is the one acquired.
            var type = model.GetTypeInfo(expression!).Type;
            var held = $"$using{_temporaries++}";
            _locals.Add(new Local(held, Type(type, expression!)));
            resources.Add((new LocalRef(held), type, new Assign(new LocalRef(held), Expr(expression!)) { Span = At(expression!) }));
        }
        // await using: a finally that awaits for each resource, entered before the body, which may return through them.
        var regions = new List<(string Label, string Returning, string Thrown)>();
        if (awaited)
        {
            if (JumpsOut([at is UsingStatementSyntax us ? us.Statement : at.Parent!], at is UsingStatementSyntax ? at : at.Parent!).FirstOrDefault(j => j.SpanStart >= at.SpanStart) is { } jump)
                return Fail<Stmt>(jump, "a jump out of an await using", H.Block.Of());
            foreach (var _ in resources) regions.Add(EnterAwaitingFinally());
        }
        var scope = body();
        var awaitInfo = at switch
        {
            UsingStatementSyntax us when awaited => model.GetAwaitExpressionInfo(us),
            LocalDeclarationStatementSyntax ld when awaited => model.GetAwaitExpressionInfo(ld),
            _ => default,
        };
        for (int i = resources.Count - 1; i >= 0; i--)
        {
            var (resource, type, acquire) = resources[i];
            if (awaited)
            {
                // The resource's DisposeAsync awaited in a finally that awaits, then a class object freed.
                if (type is null || AwaitedDisposal(type, resource, awaitInfo, at) is not { } disposal)
                    return Fail<Stmt>(at, "an await using resource without DisposeAsync", H.Block.Of());
                var region = regions[i];
                var guarded = LeaveAwaitingFinally(region, [.. scope.Statements], () => disposal, at);
                scope = IsProgramStruct(type) ? H.Block.Of(acquire, guarded)
                    : !IsNativeClass(type) && !IsNativeInterface(type) ? Fail<H.Block>(at, "an await using resource that is not a native class object", H.Block.Of())
                    : IsCountedClass(type) ? H.Block.Of(acquire, guarded)
                    : H.Block.Of(acquire, new H.Try(guarded, [], H.Block.Of(new H.Free(resource) { Span = At(at) })) { Span = At(at) });
                continue;
            }
            if (IsProgramStruct(type))
            {
                // A struct is disposed on its variable, as C# does (no copy, no box), and not freed: it is no object.
                if (StructDisposer(type!, resource, at) is not { } structDispose)
                    return Fail<Stmt>(at, "a using resource struct without Dispose", H.Block.Of());
                scope = H.Block.Of(acquire, new H.Try(scope, [], H.Block.Of(structDispose)) { Span = At(at) });
                continue;
            }
            if (type is ITypeParameterSymbol parameter)
            {
                // A type parameter's resource (TO-DO "Native C#: Object.Free of a Pascal Object Held as object or a Type Parameter"): disposed
                // through its constraint, as C# disposes it, then freed through object as Free frees a type parameter's value (Helper): a
                // class object by its root's Free role where the root names one, a value's box left to its count.
                var disposedParameter = ParameterDisposer(parameter, resource, at) is { } parameterDispose ? H.Block.Of(new H.Try(scope, [], H.Block.Of(parameterDispose)) { Span = At(at) }) : scope;
                scope = H.Block.Of(acquire, new H.Try(disposedParameter, [], H.Block.Of(new H.Free(ThroughObject(resource, parameter, at)) { Span = At(at) })) { Span = At(at) });
                continue;
            }
            if (!IsNativeClass(type) && !IsNativeInterface(type)) return Fail<Stmt>(at, "a using resource that is not a native class object", H.Block.Of());
            var disposed = Disposer(type!, resource, at) is { } dispose ? H.Block.Of(new H.Try(scope, [], H.Block.Of(dispose)) { Span = At(at) }) : scope;
            // A counted class's object (a task) is disposed and left to its count (TO-DO "Async and Await", the user's answer (b) to question 1).
            scope = IsCountedClass(type) ? H.Block.Of(acquire, disposed) : H.Block.Of(acquire, new H.Try(disposed, [], H.Block.Of(new H.Free(resource) { Span = At(at) })) { Span = At(at) });
        }
        return scope;
    }

    /// <summary>
    /// A struct resource's Dispose, called on its variable: the method that implements IDisposable.Dispose, or a ref
    /// struct's Dispose pattern (an instance Dispose() without parameters); null when it has neither.
    /// </summary>
    Stmt? StructDisposer(ITypeSymbol type, Expr resource, SyntaxNode at)
    {
        var dispose = model.Compilation.GetSpecialType(SpecialType.System_IDisposable).GetMembers("Dispose").OfType<IMethodSymbol>().Single();
        var method = type.FindImplementationForInterfaceMember(dispose) as IMethodSymbol
            ?? (type.IsRefLikeType ? type.GetMembers("Dispose").OfType<IMethodSymbol>().FirstOrDefault(m => !m.IsStatic && m.Parameters.IsEmpty) : null);
        return method is null ? null : new ExprStmt(CallOn(method, resource, false, [], at)) { Span = At(at) };
    }

    /// <summary>if (r != null) r.Dispose(), through the method that implements IDisposable.Dispose for r's class; null without IDisposable.</summary>
    Stmt? Disposer(ITypeSymbol type, Expr resource, SyntaxNode at)
    {
        var disposable = model.Compilation.GetSpecialType(SpecialType.System_IDisposable);
        var dispose = disposable.GetMembers("Dispose").OfType<IMethodSymbol>().Single();
        // A resource typed IDisposable is disposed through the interface.
        if (SymbolEqualityComparer.Default.Equals(type, disposable) && IsNativeInterface(disposable))
            return new If(new Binary(BinaryOp.Ne, new H.Convert(resource, HType.Object), new Const(null, HType.Null)),
                H.Block.Of(new ExprStmt(new VirtualCall(CSharpFrontend.NameOf(dispose), [resource])) { Span = At(at) }), null) { Span = At(at) };
        if (!type.AllInterfaces.Contains(disposable, SymbolEqualityComparer.Default)) return null;
        // A native interface that extends IDisposable (IEnumerator<T>): Dispose through its table, or its base's (TO-DO "M6: Binder: Objects II").
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Interface } extending && IsNativeInterface(extending) && IsNativeInterface(disposable))
            return new If(new Binary(BinaryOp.Ne, new H.Convert(resource, HType.Object), new Const(null, HType.Null)),
                H.Block.Of(new ExprStmt(MemberSlotCall(extending, dispose, resource, at)) { Span = At(at) }), null) { Span = At(at) };
        if (type.FindImplementationForInterfaceMember(dispose) is not IMethodSymbol implementation || !InProgram(implementation))
            return Fail<Stmt?>(at, "this Dispose", null);
        Expr call = implementation.IsVirtual || implementation.IsAbstract || implementation.IsOverride
            ? new VirtualCall(CSharpFrontend.NameOf(implementation), [resource])
            : new Call(CSharpFrontend.NameOf(implementation), [resource]);
        return new If(new Binary(BinaryOp.Ne, resource, new Const(null, HType.Null)), H.Block.Of(new ExprStmt(call) { Span = At(at) }), null) { Span = At(at) };
    }

    /// <summary>
    /// A type parameter's resource's Dispose, through its constraint: a constrained call, which the specialization pass resolves for the
    /// type argument, made on a value's resource as it is and on a reference's where it is not null, as C#'s using makes it; null where the
    /// type parameter does not convert to IDisposable.
    /// </summary>
    Stmt? ParameterDisposer(ITypeParameterSymbol parameter, Expr resource, SyntaxNode at)
    {
        var disposable = model.Compilation.GetSpecialType(SpecialType.System_IDisposable);
        if (!model.Compilation.ClassifyConversion(parameter, disposable).IsImplicit) return null;
        var dispose = disposable.GetMembers("Dispose").OfType<IMethodSymbol>().Single();
        var call = new ConstrainedCall(Type(parameter, at), CSharpFrontend.NameOf(dispose), [resource]) { Span = At(at) };
        var present = new Binary(BinaryOp.LogicalOr, new IsValueType(TypeArgument(parameter, at)) { Span = At(at) },
            new Binary(BinaryOp.Ne, new H.Convert(resource, HType.Object) { Span = At(at) }, new Const(null, HType.Null)) { Span = At(at) }) { Span = At(at) };
        return new If(present, H.Block.Of(new ExprStmt(call) { Span = At(at) }), null) { Span = At(at) };
    }
}
