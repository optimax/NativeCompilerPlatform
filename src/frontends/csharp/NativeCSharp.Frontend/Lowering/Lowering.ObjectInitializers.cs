// The lowering's object initializers and with expressions (Lowering.cs).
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
    /// new C(...) { X = a, Y = b }: the object in a temporary, then its initializer's members in source order (Initialize),
    /// then the temporary, as one HNIR sequence, so that the object is complete before anything uses it.
    /// </summary>
    Expr ObjectInitializer(Expr created, ITypeSymbol type, InitializerExpressionSyntax initializer)
    {
        var temporary = $"$new{_temporaries++}";
        _locals.Add(new Local(temporary, Type(type, initializer)));
        // An initializer that awaits, in an async method's statement being spilled (Async.cs's Spill): the object made and
        // filled in the statements before the statement, its members' awaits among them, as C# makes it before the awaits
        // (TO-DO "Native C#: Operands Evaluated Before an Await Stay Evaluated Before It"); the statement reads it after.
        if (_initializingInto is { } into && HasAwait(initializer))
        {
            _initializingInto = null;
            KeepSpilled(_locals[^1]);
            var spilledFilling = new List<Stmt>();
            Initialize(() => new LocalRef(temporary), initializer, spilledFilling, spilling: true);
            var locals = _locals.Count;
            var (spilledStatements, spilledComplete) = Building(temporary, type, new Assign(new LocalRef(temporary), created) { Span = created.Span }, spilledFilling, initializer);
            foreach (var made in _locals.Skip(locals).ToList()) KeepSpilled(made);
            into.AddRange(spilledStatements);
            return spilledComplete;
        }
        var filling = new List<Stmt>();
        Initialize(() => new LocalRef(temporary), initializer, filling);
        var (statements, complete) = Building(temporary, type, new Assign(new LocalRef(temporary), created) { Span = created.Span }, filling, initializer);
        return new Sequence([.. statements], complete) { Span = At(initializer) };
    }

    /// <summary>
    /// An object built in a temporary (TO-DO "Native C#: An Initializer That Throws Frees What It Made"): <paramref name="made"/>
    /// makes it in <paramref name="building"/>, <paramref name="filling"/> fills it (an initializer's members, a collection's
    /// Add of each element), and the result reads it, complete. Where filling may throw (MayThrow) and the object is the
    /// program's to free (a native class's, not a counted one), filling runs in a cleanup, a try with only a finally (HNIR's
    /// NCP0019), which frees what <paramref name="building"/> still holds: the try ends by moving the complete object to a
    /// temporary of its own and setting <paramref name="building"/> to null, so on the normal path the finally frees nothing,
    /// and an exception from filling frees the half-built object wherever it goes, as a constructor that throws frees its
    /// object (NC-003). Not in a filter, which runs as a function of its own.
    /// </summary>
    (List<Stmt> Statements, Expr Complete) Building(string building, ITypeSymbol? type, Stmt made, List<Stmt> filling, SyntaxNode at)
    {
        var statements = new List<Stmt> { made };
        if (_inFilter || !IsNativeClass(type) || IsCountedClass(type) || !MayThrow(filling, building))
        {
            statements.AddRange(filling);
            return (statements, new LocalRef(building) { Span = At(at) });
        }
        var complete = $"$made{_temporaries++}";
        var objectType = Type(type, at);
        _locals.Add(new Local(complete, objectType));
        var cleanup = new H.Try(new H.Block([.. filling,
                new Assign(new LocalRef(complete) { Span = At(at) }, new LocalRef(building) { Span = At(at) }) { Span = At(at) },
                new Assign(new LocalRef(building) { Span = At(at) }, new Const(null, HType.Null) { Span = At(at) }) { Span = At(at) }]),
            [], H.Block.Of(new H.Free(new LocalRef(building) { Span = At(at) }) { Span = At(at) },
                new Assign(new LocalRef(building) { Span = At(at) }, new Const(null, HType.Null) { Span = At(at) }) { Span = At(at) })) { Span = At(at) };
        statements.Add(cleanup);
        return (statements, new LocalRef(complete) { Span = At(at) });
    }

    /// <summary>
    /// Whether filling an object may throw (Building): any statement but a store of a constant, a variable or a default into
    /// a field of the object itself, which nothing can make fail.
    /// </summary>
    static bool MayThrow(List<Stmt> filling, string building) => filling.Any(s =>
        s is not Assign { Target: FieldRef { Instance: LocalRef { Name: var instance } }, Value: Const or LocalRef or ParamRef or Default } || instance != building);

    /// <summary>
    /// An object or collection initializer applied to the object receiver() reads, its statements added in source order: a
    /// collection's Add of each element, as Roslyn binds it (TO-DO "M6: Expressions II"); a member assigned (a property through
    /// its set or init accessor); an indexer's [i] = v, the index arguments and then the value (TO-DO "Self-Hosting: Constructs
    /// the Compiler Uses"); and a nested initializer, X = { ... } or [i] = { ... }, applied in turn to the member's value, which
    /// is read again for each of its own members, as Roslyn lowers it: a getter called each time, a struct field initialized
    /// in place, an indexer's arguments evaluated once into temporaries (TO-DO "Native C#: Nested Member Initializers").
    /// </summary>
    void Initialize(Func<Expr> receiver, InitializerExpressionSyntax initializer, List<Stmt> statements, bool spilling = false)
    {
        if (initializer.IsKind(SyntaxKind.CollectionInitializerExpression))
        {
            foreach (var element in initializer.Expressions)
            {
                if (model.GetCollectionInitializerSymbolInfo(element).Symbol is not IMethodSymbol { IsStatic: false, MethodKind: MethodKind.Ordinary } add)
                {
                    statements.Add(Fail<Stmt>(element, "this collection initializer element", H.Block.Of()));
                    continue;
                }
                ImmutableArray<ExpressionSyntax> values = element is InitializerExpressionSyntax complex ? [.. complex.Expressions] : [element];
                // An element that awaits (an initializer spilled, ObjectInitializer): its awaits before its Add, its values before them held.
                if (spilling && HasAwait(element)) SpillOperands(statements, [.. values]);
                statements.Add(new ExprStmt(CallOn(add, receiver(), false, [.. values.Select(Expr)], element)) { Span = At(element) });
            }
            return;
        }
        foreach (var member in initializer.Expressions)
        {
            if (member is not AssignmentExpressionSyntax { Left: var left, Right: var value } assignment || !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
            {
                statements.Add(Fail<Stmt>(member, "this member initializer", H.Block.Of()));
                continue;
            }
            if (left is ImplicitElementAccessSyntax element && model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true, IsStatic: false, ReturnsByRef: false } indexer)
            {
                // A member that awaits (an initializer spilled, ObjectInitializer): its index arguments, then its value, each before the awaits after it held.
                if (spilling && HasAwait(member))
                {
                    var operands = element.ArgumentList.Arguments.Select(a => a.Expression).ToList();
                    if (value is not InitializerExpressionSyntax) operands.Add(value);
                    SpillOperands(statements, operands);
                }
                if (value is not InitializerExpressionSyntax)
                {
                    statements.Add(Setter(indexer) is { } indexSetter
                        ? new ExprStmt(CallOn(indexSetter, receiver(), false, [.. IndexArguments(element.ArgumentList, indexer), Expr(value)], member)) { Span = At(member) }
                        : Fail<Stmt>(member, "this member initializer", H.Block.Of()));
                    continue;
                }
                // [i] = { ... }: the index arguments into temporaries once, then the indexer's value for each nested member.
                var given = IndexArguments(element.ArgumentList, indexer);
                if (Getter(indexer) is not { } indexGetter || given.Length != indexer.Parameters.Length)
                {
                    statements.Add(Fail<Stmt>(member, "this nested indexer initializer", H.Block.Of()));
                    continue;
                }
                var indices = new List<string>();
                for (int k = 0; k < given.Length; k++)
                {
                    var index = Temporary(indexer.Parameters[k].Type, element);
                    statements.Add(new Assign(new LocalRef(index) { Span = At(element) }, given[k]) { Span = At(element) });
                    indices.Add(index);
                }
                Initialize(() => CallOn(indexGetter, receiver(), false, [.. indices.Select(i => (Expr)new LocalRef(i) { Span = At(element) })], member),
                    (InitializerExpressionSyntax)value, statements, spilling);
                continue;
            }
            if (left is not IdentifierNameSyntax name)
            {
                statements.Add(Fail<Stmt>(member, "this member initializer", H.Block.Of()));
                continue;
            }
            var symbol = model.GetSymbolInfo(name).Symbol;
            if (value is InitializerExpressionSyntax nested)
            {
                // X = { ... }: the member's value, read again for each nested member (a struct field's place).
                if (MemberRead(receiver, symbol, name) is { } read) Initialize(read, nested, statements, spilling);
                else statements.Add(Fail<Stmt>(member, "this nested member initializer", H.Block.Of()));
                continue;
            }
            // A value that awaits (an initializer spilled, ObjectInitializer): its awaits before its store.
            if (spilling && HasAwait(value)) Spill(statements, value);
            statements.Add(StoreInto(receiver(), symbol, Expr(value), assignment));
        }
    }

    /// <summary>
    /// A nested initializer's member of the object receiver() reads, as a reader of its value: a field of the program's
    /// types, a place (a struct field's, initialized in place), or a property through its getter; null for another member.
    /// </summary>
    Func<Expr>? MemberRead(Func<Expr> receiver, ISymbol? member, SyntaxNode at) => member switch
    {
        IFieldSymbol { IsStatic: false } f when IsProgramType(f.ContainingType) && UnionStorage(f) is null =>
            () => new FieldRef(receiver(), ClassName(f.ContainingType), FieldName(f)) { Span = At(at) },
        IPropertySymbol { IsIndexer: false, IsStatic: false, ReturnsByRef: false } p when Getter(p) is { } getter => () => CallOn(getter, receiver(), false, [], at),
        _ => null,
    };

    /// <summary>
    /// `value with { X = a, Y = b }` on a struct, a record struct among them, or on a record class, a copy its clone method makes (C# 10; TO-DO "M6: Binder: Record Structs"):
    /// a copy of the value in a temporary, then each member assigned in source order (a property through its set or init
    /// accessor), then the copy, as Roslyn lowers it.
    /// </summary>
    Expr With(WithExpressionSyntax with)
    {
        var type = model.GetTypeInfo(with.Expression).Type;
        // On a record class (TO-DO "Self-Hosting: Record Classes"): its clone, which overrides return as the first record's,
        // cast back to the record's type.
        var clone = type is INamedTypeSymbol { IsRecord: true, TypeKind: TypeKind.Class } recordType && IsProgramClass(recordType)
            ? recordType.GetMembers("<Clone>$").OfType<IMethodSymbol>().FirstOrDefault() : null;
        if (!IsProgramStruct(type) && clone is null) return Fail(with, "a with expression on this type", new Const(null, HType.Null));
        var copy = Temporary(type, with);
        var original = Expr(with.Expression);
        var copied = clone is null ? original : new H.Convert(CallOn(clone, original, false, [], with), Type(type, with)) { Span = At(with) };
        var filling = new List<Stmt>();
        foreach (var member in with.Initializer.Expressions)
        {
            if (member is not AssignmentExpressionSyntax { Left: IdentifierNameSyntax name, Right: var value } assignment
                || !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) || value is InitializerExpressionSyntax)
                return Fail(member, "this member initializer", new Const(null, HType.Null));
            filling.Add(StoreInto(new LocalRef(copy), model.GetSymbolInfo(name).Symbol, Expr(value), assignment));
        }
        // A record class's copy is freed should a member throw (Building; TO-DO "Native C#: An Initializer That Throws Frees What It Made").
        var (statements, complete) = Building(copy, type, new Assign(new LocalRef(copy), copied) { Span = At(with) }, filling, with);
        return new Sequence([.. statements], complete) { Span = At(with) };
    }
}
