// with statements (TO-DO-PAS "Native Pascal: with Statements"): each object is evaluated once, in order, before the
// statement, as Delphi evaluates it; a name the binder found among an object's members (PascalCompilation.GetWith) is
// that object's, which SelfRef gives where it gives Self for a bare name in a method. An object that an anonymous method
// inside the statement uses (a name of its members there) is kept in the frame of the routine or anonymous method whose
// statement it is (Lowerer.Closures.cs), where the anonymous method reaches it: a record variable of the routine's as a
// captured variable, a global as it is, another record place's address, a record value, a pointer, an object, an
// interface or a class reference in a field of its own (CapturedWith).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>What a with statement's object is: a record's place, an object, an interface, a class reference, or a type named.</summary>
    enum WithKind { Record, Object, Interface, ClassReference, Type }

    /// <summary>A with statement's object as the statement uses it, in the function whose local holds it.</summary>
    sealed record WithObject(Expr? Instance, WithKind Kind, TypeSymbol? Type, FunctionContext Context, ExpressionSyntax Target);

    /// <summary>
    /// A with statement's object kept in a frame's field for an anonymous method inside the statement: of Type, a record
    /// place's address or a pointer where Address (the object its target), the object itself otherwise.
    /// </summary>
    sealed record CapturedWith(ExpressionSyntax Target, HType Type, bool Address);

    /// <summary>A with statement's object that a frame keeps, and the owner of that frame; null for another.</summary>
    (ClosureOwner Owner, CapturedWith Key)? CapturedWithOf(ExpressionSyntax target) =>
        current.Closures is { } closures && closures.WithOwners.TryGetValue(target, out var captured) ? captured : null;

    /// <summary>The objects of the with statements being lowered, by their expressions.</summary>
    readonly Dictionary<ExpressionSyntax, WithObject> withObjects = [];

    /// <summary>
    /// A with statement: its objects evaluated in order, then its statement. A record variable's place is used as it is,
    /// another record's place by its address in a temporary (a field reached through an object, an array's element, P^),
    /// a record's value in a temporary; a pointer to a record, an object, an interface and a class reference in a temporary;
    /// a class or a record named by its type for its class members, a class's as its class reference.
    /// </summary>
    void LowerWith(WithStatementSyntax with, ImmutableArray<Stmt>.Builder into)
    {
        var ended = new List<(LocalRef Kept, TypeSymbol Type)>();
        foreach (var target in with.Objects)
        {
            if (SymbolOf(target) is TypeSymbol named)
            {
                withObjects[target] = new(IsClassType(named) ? ClassReference(named, target) : null, WithKind.Type, named, current, target);
                continue;
            }
            var type = TypeOf(target);
            var root = type is null ? null : TypeRelations.Root(type);
            WithObject? found = null;
            // A call's result held by the with statement's own temporary, as dcc64 holds it until the routine's locals go, in
            // no hidden local of the routine's kept results (Lowerer.DiscardedResults.cs).
            var outerDirect = current.DirectResult;
            current.DirectResult = target;
            switch (root?.TypeKind)
            {
                // A managed record a call gives (Lowerer.ManagedRecords.cs' Made): the statement's own temporary, begun first and
                // given to the call itself, the platform taking it as begun, and ended after the statement, as dcc64 37.0 begins and
                // ends it (the lifetime draft's section 9.3). A record constructor's on the type and Default(T)'s are the
                // statement's temporary npas begins (NewManagedRecord), as below. Where an anonymous method inside the statement
                // uses it, its frame keeps the temporary's address (CaptureWith).
                case TypeKind.Record when IsManaged(type) && MakesManaged(WithoutParentheses(target), type)
                    && ConstructorOfType(WithoutParentheses(target), type!) is null && !IsDefaultOf(WithoutParentheses(target), type!):
                {
                    var kept = new LocalRef(Temporary("with", Lower(type, target)));
                    into.Add(new Assign(kept, new H.Default(Lower(type, target))) { Span = SpanOf(target) });
                    InitializeValue(kept, type!, target, into);
                    into.Add(new Assign(kept, GivenFirst(LowerExpression(target))) { Span = SpanOf(target) });
                    if (CapturedWithOf(target) is { } keptFor)
                        into.Add(new Assign(CapturedPlace(keptFor.Key, keptFor.Owner, target), new H.AddressOf(kept)) { Span = SpanOf(target) });
                    ended.Add((kept, type!));
                    found = new(kept, WithKind.Record, type, current, target);
                    break;
                }
                case TypeKind.Record:
                {
                    var place = RecordPlace(target, out _, out var setup);
                    into.AddRange(setup);
                    if (CapturedWithOf(target) is { } captured)
                    {
                        // Kept in its frame: the place's address, or a record value.
                        var key = captured.Key;
                        into.Add(new Assign(CapturedPlace(key, captured.Owner, target), key.Address ? new H.AddressOf(place) : place) { Span = SpanOf(target) });
                        place = key.Address ? new Deref(CapturedPlace(key, captured.Owner, target)) : CapturedPlace(key, captured.Owner, target);
                    }
                    else if (place is not (LocalRef or ParamRef or GlobalRef))
                    {
                        var address = Temporary("with", new PointerType(Lower(type, target)));
                        into.Add(new Assign(new LocalRef(address), new H.AddressOf(place)) { Span = SpanOf(target) });
                        place = new Deref(new LocalRef(address));
                    }
                    found = new(place, WithKind.Record, type, current, target);
                    break;
                }
                case TypeKind.Pointer when root.ElementType is { } pointed && TypeRelations.Root(pointed).TypeKind == TypeKind.Record:
                    found = new(new Deref(Kept(target, type!)), WithKind.Record, pointed, current, target);
                    break;
                case TypeKind.Class:
                    found = new(Kept(target, type!), WithKind.Object, type, current, target);
                    break;
                case TypeKind.Interface:
                    // A variable's interface read again at each use, as dcc64 37.0 reads it, not held (ReadAgain), where the
                    // statement's anonymous methods do not keep it; any other held in a temporary.
                    found = new(ReadAgain(target) && CapturedWithOf(target) is null ? BorrowedRead(LowerExpression(target), target) : Kept(target, type!),
                        WithKind.Interface, type, current, target);
                    break;
                case TypeKind.ClassReference:
                    found = new(Kept(target, type!), WithKind.ClassReference, type, current, target);
                    break;
                default:
                    Refuse(target, "a with statement over this expression");
                    break;
            }
            current.DirectResult = outerDirect;
            if (found is not null) withObjects[target] = found;
        }
        if (ended.Count == 0) LowerStatement(with.Statement, into);
        else
        {
            var body = ImmutableArray.CreateBuilder<Stmt>();
            LowerStatement(with.Statement, body);
            var finalizers = new List<Stmt>();
            for (int i = ended.Count - 1; i >= 0; i--) FinalizeValue(ended[i].Kept, ended[i].Type, with, finalizers);
            usesFinally = true;
            into.Add(new Try(new H.Block(body.ToImmutable()), [], new H.Block([.. finalizers])) { Span = SpanOf(with) });
        }
        foreach (var target in with.Objects) withObjects.Remove(target);

        // The object's value in a temporary, evaluated now; in its frame's field where an anonymous method uses it. An as
        // cast to a COM interface is asked into the temporary (AssignValue), so that its reference is counted once.
        Expr Kept(ExpressionSyntax target, TypeSymbol type)
        {
            if (CapturedWithOf(target) is { } captured)
            {
                into.Add(AssignValue(CapturedPlace(captured.Key, captured.Owner, target), LowerExpression(target), target));
                return CapturedPlace(captured.Key, captured.Owner, target);
            }
            var kept = Temporary("with", Lower(type, target));
            into.Add(AssignValue(new LocalRef(kept), LowerExpression(target), target));
            return new LocalRef(kept);
        }
    }

    /// <summary>
    /// Whether a with statement's interface is a variable's, which dcc64 37.0 holds nothing for and reads again at each name
    /// the statement finds in it, so that one assigned inside it is the new reference's (TO-DO-PAS "Native Pascal: A with
    /// Statement's Interface Variable as dcc64's"): a local, a global (a unit-qualified one too), a class var, a parameter
    /// (value, const or var), Result, a field of a record or an old-style object held in one of those, an element of a static
    /// array held so by constant indexes, and an interface typecast or parentheses of one. dcc64 holds, to the routine's end,
    /// one reached through a pointer (an object's field, Self's too,
    /// a dynamic array's element, P^'s field), an element by an index computed when the program runs, a property's, and a
    /// call's or an as cast's result, which a temporary holds here.
    /// </summary>
    bool ReadAgain(ExpressionSyntax target)
    {
        var expression = WithoutParentheses(target);
        switch (expression)
        {
            case IdentifierNameSyntax:
                return SymbolOf(expression) is VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Global or VariableKind.Result }
                    or ParameterSymbol { Type: not null } or FieldSymbol { IsClassVar: true };
            case MemberAccessExpressionSyntax member:
                return SymbolOf(member) switch
                {
                    VariableSymbol { VariableKind: VariableKind.Global } or FieldSymbol { IsClassVar: true } => true,
                    FieldSymbol => TypeOf(member.Expression) is { } owner && TypeRelations.Root(owner).TypeKind == TypeKind.Record && ReadAgain(member.Expression),
                    _ => false,
                };
            case IndexExpressionSyntax index:
                return TypeOf(index.Expression) is { } array && TypeRelations.Root(array).TypeKind == TypeKind.Array
                    && index.Indexes.All(i => compilation.GetConstantValue(i) is not null) && ReadAgain(index.Expression);
            case InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast when SymbolOf(cast.Expression) is TypeSymbol castType && IsInterfaceType(castType):
                return IsInterfaceType(TypeOf(only.Expression)) && ReadAgain(only.Expression);
            default:
                return false;
        }
    }

    /// <summary>The with statement's object a bare name (called, or indexed as a property) was found among; null for another.</summary>
    WithObject? WithObjectOf(SyntaxNode at)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        if (target is IndexExpressionSyntax index) target = index.Expression;
        return target is IdentifierNameSyntax or GenericNameSyntax && compilation.GetWith(target) is { } with && withObjects.TryGetValue(with, out var found)
            ? found : null;
    }

    /// <summary>
    /// A with statement's object for a name in it. In an anonymous method inside the statement, whose function does not
    /// hold it: its frame's field (CapturedWith), a record variable's captured or global place, a type's class reference.
    /// </summary>
    Expr? WithInstance(WithObject with, SyntaxNode at)
    {
        if (with.Context == current || with.Kind == WithKind.Type) return with.Instance;
        if (CapturedWithOf(with.Target) is { } captured)
            return captured.Key.Address ? new Deref(CapturedPlace(captured.Key, captured.Owner, at)) : CapturedPlace(captured.Key, captured.Owner, at);
        var variable = WithoutParentheses(with.Target);
        if (with.Kind == WithKind.Record && SymbolOf(variable) is { } symbol
            && (symbol is VariableSymbol { VariableKind: VariableKind.Global } || symbol is VariableSymbol or ParameterSymbol && CapturedOwner(symbol) is not null))
            return Place(variable);
        return Refused(at, "a with statement's object used in an anonymous method or a nested routine");
    }

    /// <summary>
    /// A with statement's object outside an anonymous method's or a nested routine's body that a name in the body has, as
    /// the frame around keeps it: a record variable of a routine's to capture as any variable it names, returned; a global
    /// record or a type, nothing; any other object a field of its own in the frame of the owner whose body holds the
    /// statement (the function's where none does).
    /// </summary>
    IdentifierNameSyntax? CaptureWith(Closures closures, ExpressionSyntax target, Dictionary<SyntaxNode, ClosureOwner> bodyOwners)
    {
        if (closures.WithOwners.ContainsKey(target) || SymbolOf(target) is TypeSymbol || TypeOf(target) is not { } type) return null;
        var root = TypeRelations.Root(type);
        HType kept;
        bool address = false;
        switch (root.TypeKind)
        {
            case TypeKind.Record:
            {
                var inner = WithoutParentheses(target);
                var symbol = SymbolOf(inner);
                if (symbol is VariableSymbol { VariableKind: VariableKind.Global }) return null;
                if (inner is IdentifierNameSyntax variable && symbol is VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result } or ParameterSymbol)
                    return variable;
                // A place, a property a field reads too, as LowerWith's RecordPlace takes it: its address; a managed record's value,
                // the address of the statement's temporary that holds it, begun and ended with the statement, which the method
                // reads while the routine runs, as dcc64 37.0 keeps it (TO-DO-PAS "Native Pascal: A Custom Managed Record Captured
                // by an Anonymous Method or Used by a Nested Routine, as dcc64").
                if (InParts(() => IsPlace(target)) || IsManaged(type)) (kept, address) = (new PointerType(Lower(type, target)), true);
                else kept = Lower(type, target);
                break;
            }
            case TypeKind.Pointer when root.ElementType is { } pointed && TypeRelations.Root(pointed).TypeKind == TypeKind.Record:
                (kept, address) = (Lower(type, target), true);
                break;
            case TypeKind.Class or TypeKind.Interface or TypeKind.ClassReference:
                kept = Lower(type, target);
                break;
            default:
                return null;
        }
        var declaring = closures.Root;
        for (SyntaxNode? node = target; node is not null; node = node.Parent)
            if (bodyOwners.TryGetValue(node, out var found))
            {
                declaring = found;
                break;
            }
        var key = new CapturedWith(target, kept, address);
        declaring.Fields[key] = "with$" + (closures.WithOwners.Count + 1);
        closures.WithOwners[target] = (declaring, key);
        return null;
    }

    /// <summary>Whether a node is in a body.</summary>
    static bool Inside(SyntaxNode node, SyntaxNode body)
    {
        for (SyntaxNode? at = node; at is not null; at = at.Parent)
            if (at == body) return true;
        return false;
    }
}
