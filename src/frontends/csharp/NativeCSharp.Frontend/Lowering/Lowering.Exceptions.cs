// The lowering's exceptions (Lowering.cs): try, catch clauses and their filters, and what is thrown and caught.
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
    /// try with catch clauses and finally (NC-006). A clause catches a native exception class; its variable is a local
    /// of the function, and `when` is its filter. catch without a type takes every Native C# exception: they all
    /// derive from System.Exception. .NET exceptions the native core does not define (DivideByZeroException and the
    /// like) are refused: their conditions trap natively until the core has them.
    /// </summary>
    Stmt Try(TryStatementSyntax t)
    {
        // In an async method, a catch or finally clause that awaits (TO-DO "Async and Await II").
        if (_iterator is { Async: true } && (t.Catches.Any(c => HasAwait(c.Block)) || t.Finally is { } final && HasAwait(final.Block))) return AwaitingTry(t);
        var catches = ImmutableArray.CreateBuilder<Catch>();
        foreach (var clause in t.Catches)
            if (CatchClause(clause) is { } lowered) catches.Add(lowered);
        var (locals, awaiters) = (_locals.Count, _iterator?.Awaiters.Count ?? 0);
        var block = Block(t.Block);
        return new H.Try(block, Clearing(catches.ToImmutable(), locals, awaiters, t), t.Finally is { } f ? Block(f.Block) : null) { Span = At(t) };
    }

    /// <summary>
    /// A try's clauses, each of which sets to their default, once it holds its exception (after Catching), the temporaries
    /// the try's block made since <paramref name="locals"/> that may hold counted values: the arrays of ArrayOf and its kin,
    /// the values of Temporary (a struct made by its constructor, an operand held across an await) and the objects of
    /// initializers (`$new`: a struct, a counted class's object; one the program frees, Building has freed). Each is made
    /// for one construct of the block, which assigns it before it reads it, and a statement that throws leaves it holding
    /// its value; the lifetime lowering releases its own temporaries there too. In an async method, the fields of the
    /// block's awaiters since <paramref name="awaiters"/> as well, which an await clears once its GetResult returns and one
    /// that throws leaves holding their tasks (TO-DO "Native C#: Temporaries of an Expression That Throws", "Native C#: An
    /// Initializer That Throws Frees What It Made").
    /// </summary>
    ImmutableArray<Catch> Clearing(ImmutableArray<Catch> catches, int locals, int awaiters, SyntaxNode at)
    {
        var cleared = _locals.Skip(locals)
            .Where(l => !l.ByRef && (l.Name.StartsWith("$array", StringComparison.Ordinal) || l.Name.StartsWith("$held", StringComparison.Ordinal)
                    || l.Name.StartsWith("$new", StringComparison.Ordinal))
                && l.Type is not (PrimitiveType or EnumType or PointerType or VectorType or FixedBufferType))
            .Select(l => (Stmt)new Assign(new LocalRef(l.Name), new Default(l.Type)) { Span = At(at) }).ToList();
        if (_iterator is { Async: true } info)
            cleared.AddRange(info.Awaiters.Skip(awaiters).Select(w =>
                (Stmt)new Assign(new FieldRef(new ParamRef(This), info.Name, w.Name), new Default(w.Type)) { Span = At(at) }));
        return cleared.Count == 0 ? catches
            : [.. catches.Select(c => c with { Body = new H.Block([c.Body.Statements[0], .. cleared, .. c.Body.Statements.Skip(1)]) })];
    }

    /// <summary>A catch clause: its exception held while its body runs, and released however it is left; null where it is refused.</summary>
    Catch? CatchClause(CatchClauseSyntax clause)
    {
        // A bare `catch { }` catches System.Object so non-Exception objects raised by another language (such as Pascal's
        // `raise TObject.Create`) are caught and freed cleanly without leaking, while System.Exception objects follow the
        // full ExceptionLifetime protocol ("Across" slice 8, Documents/architecture/pascal-csharp-across-draft.md, section 10).
        if (clause.Declaration is null)
        {
            var objectClass = new ClassType(NativeCore.ObjectName);
            var bareHeld = $"$caught{_temporaries++}";
            var rethrown = $"$rethrown{_temporaries++}";
            _locals.Add(new Local(bareHeld, objectClass));
            _locals.Add(new Local(rethrown, HType.Bool));
            var bareFilter = CoreCall(Lifetime, "AcceptedObject", clause, [], new LocalRef(bareHeld) { Span = At(clause) },
                clause.Filter is { } bareWhen ? FilterOf(bareWhen) : new Const(true, HType.Bool), StackRoom(clause));
            _bareCatchRethrown[bareHeld] = rethrown;
            _caught.Push(bareHeld);
            var bareBlock = Block(clause.Block);
            _caught.Pop();
            var bareBody = new List<Stmt>
            {
                new Assign(new LocalRef(bareHeld) { Span = At(clause) },
                    new H.Convert(CoreCall(Lifetime, "CaughtObject", clause, [], new LocalRef(bareHeld) { Span = At(clause) }, StackRoom(clause)), objectClass) { Span = At(clause) }) { Span = At(clause) },
                new Assign(new LocalRef(rethrown) { Span = At(clause) }, new Const(false, HType.Bool)) { Span = At(clause) },
                new H.Try(bareBlock, [], H.Block.Of(new ExprStmt(CoreCall(Lifetime, "ReleasedObject", clause, [], new LocalRef(bareHeld), new LocalRef(rethrown))) { Span = At(clause) })) { Span = At(clause) },
            };
            return new Catch(NativeCore.ObjectName, bareHeld, bareFilter, new H.Block([.. bareBody]));
        }
        var type = model.GetTypeInfo(clause.Declaration.Type).Type;
        if (!IsNativeClass(type)) return Fail<Catch?>(clause, $"catching '{type?.ToDisplayString()}'", null);
        string? local = null;
        if (model.GetDeclaredSymbol(clause.Declaration) is ILocalSymbol variable)
            local = DeclareLocal(variable, Type(type, clause.Declaration));
        // The exception in a hidden local, which the clause holds while it runs and releases however it is left:
        // the runtime then frees it, unless it is thrown again or acquired (Documents/architecture/exception-lifetime-v1-draft.md).
        var held = $"$caught{_temporaries++}";
        _locals.Add(new Local(held, Type(type, clause)));
        var filter = Accepting(local ?? held, clause.Filter is { } when ? FilterOf(when) : null, clause);
        _caught.Push(held);
        var block = Block(clause.Block);
        _caught.Pop();
        // The exception its own dispatch accepted, held, and the clause's variable bound to it again (Catching).
        var body = new List<Stmt> { Catching(held, local ?? held, Type(type, clause), clause) };
        if (local is not null) body.Add(new Assign(new LocalRef(local), new LocalRef(held)) { Span = At(clause) });
        // A captured exception variable: the clause's closure, made as it is entered, has it; the program keeps it past
        // its handling, as with AcquireException, since a lambda may read it after the clause (TO-DO "M6: Closures II").
        if (model.GetDeclaredSymbol(clause.Declaration) is ILocalSymbol caught && local is not null
            && _scopes.TryGetValue(clause, out var clauseClosure) && _closureOf.ContainsKey(caught))
        {
            body.AddRange(Allocation(clauseClosure, clause.Block));
            body.Add(new Assign(ClosureVariable(clauseClosure, caught, clause.Block),
                CoreCall(Lifetime, "Acquire", clause, [Type(caught.Type, clause)], new LocalRef(local))) { Span = At(clause) });
        }
        body.Add(new H.Try(block, [], H.Block.Of(new ExprStmt(CoreCall(Lifetime, "Released", clause, [], new LocalRef(held))) { Span = At(clause) })) { Span = At(clause) });
        return new Catch(ClassName(type!), local ?? held, filter, new H.Block([.. body]));
    }

    /// <summary>
    /// An exception thrown: given to the runtime, in flight, raised here (NativeCore.ExceptionLifetime.Thrown, which
    /// yields it).
    /// </summary>
    Expr Thrown(Expr exception, SyntaxNode at) => CoreCall(Lifetime, "Thrown", at, [], exception, StackRoom(at));

    /// <summary>
    /// Where a throw raises or a handler takes an exception, for the runtime's exceptions in flight (TO-DO "Native C#:
    /// Exceptions a Finally Replaces"): the room left on the stack, which the platform measures from a function of its own
    /// that this function calls, so a throw and a handler of one function measure the same.
    /// </summary>
    Expr StackRoom(SyntaxNode at) => new SystemValue(SystemValueKind.StackAvailable) { Span = At(at) };

    /// <summary>
    /// A catch clause's filter: its `when` condition, or true, through NativeCore.ExceptionLifetime.Accepted, which notes
    /// that the clause took the exception its filter bound to `exception`, for Catching (TO-DO "Native C#: Exceptions a
    /// Finally Replaces"): a finally run by the unwinding may raise another exception, whose own first pass binds the
    /// clause's variable again.
    /// </summary>
    Expr Accepting(string exception, Expr? when, SyntaxNode at) =>
        CoreCall(Lifetime, "Accepted", at, [], new LocalRef(exception) { Span = At(at) }, when ?? new Const(true, HType.Bool), StackRoom(at));

    /// <summary>
    /// A catch clause's handler begins: `held` is the exception that its own filter accepted in this dispatch, which
    /// the clause now holds (NativeCore.ExceptionLifetime.Caught; `bound`, what its filter bound, where none is noted),
    /// converted to the clause's class where that is not System.Exception.
    /// </summary>
    Stmt Catching(string held, string bound, HType type, SyntaxNode at)
    {
        Expr caught = CoreCall(Lifetime, "Caught", at, [], new LocalRef(bound) { Span = At(at) }, StackRoom(at));
        if (type is not ClassType { Name: var name } || name != ClassName(model.Compilation.GetTypeByMetadataName("System.Exception")!))
            caught = new H.Convert(caught, type) { Span = At(at) };
        return new Assign(new LocalRef(held) { Span = At(at) }, caught) { Span = At(at) };
    }

    /// <summary>A native exception class: System.Exception of the core's source, or a class derived from it.</summary>
    bool IsException(ITypeSymbol type)
    {
        var exception = model.Compilation.GetTypeByMetadataName("System.Exception");
        for (var t = type; t is not null; t = t.BaseType)
            if (SymbolEqualityComparer.Default.Equals(t, exception)) return IsNativeClass(type);
        return false;
    }

    /// <summary>A catch clause's `when` condition, lowered as a filter (_inFilter).</summary>
    Expr FilterOf(CatchFilterClauseSyntax when)
    {
        var outer = _inFilter;
        _inFilter = true;
        var condition = Expr(when.FilterExpression);
        _inFilter = outer;
        return condition;
    }
}
