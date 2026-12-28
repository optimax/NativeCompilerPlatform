// An out parameter's argument cleared by the caller before the call (TO-DO-PAS "Native Pascal: An out Parameter of a
// Counted Type Cleared Before the Call", its probes of dcc64 37.0). Delphi's caller clears what an out parameter would
// hold when the variable's type has a part Delphi finalizes, whatever the parameter's type (an untyped out one's too): a
// string (but a short one), an interface, a reference to a procedure and a dynamic array are made nil, so that the object
// behind an interface is released then, and a variant empty (VType 0); a record or a static array holding one has those
// parts cleared, the rest of it kept (an integer field, a method pointer); a managed record is finalized, then initialized
// (its Finalize, then its Initialize, which the routine reads). An integer, an object, a short string, a method pointer, a
// plain procedural value or a record holding none of those parts is not touched. A virtual method's, an interface's
// method's, a procedural value's and a bare inherited's out parameter is cleared so, and the routine's own out parameter
// given to another. The clearing is a call where dcc64 makes it: after the calls of the place's address (A[Index]'s
// Index), before the next argument's calls, and before what the call's arguments read (Lowerer.Order.cs counts it as a call
// and, where the calls are evaluated first, clears the argument among them, current.Cleared).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    readonly Dictionary<TypeSymbol, bool> clearedAsOut = [];

    /// <summary>
    /// Whether a variable of the type given to an out parameter is cleared before the call, as Delphi's caller clears it: a
    /// string but a short one, an interface, a reference to a procedure, a dynamic array, a variant, a managed record, and a
    /// record or a static array holding one of those.
    /// </summary>
    bool ClearedAsOut(TypeSymbol? type)
    {
        if (type is null) return false;
        // A template's of a type parameter of values: by its argument's kind (ClearOut).
        if (ValuedParameter(type) is not null) return true;
        var root = TypeRelations.Root(type);
        if (clearedAsOut.TryGetValue(root, out var known)) return known;
        clearedAsOut[root] = false;
        bool result = root.TypeKind switch
        {
            TypeKind.Record => IsManaged(root) || root.Fields.Any(field => ClearedAsOut(field.Type)),
            TypeKind.Array => Shape(root).Element is { } element && ClearedAsOut(element),
            TypeKind.Procedural => root.IsReference,
            _ => IsCountedPart(root),
        };
        return clearedAsOut[root] = result;
    }

    /// <summary>A variable given to an out parameter cleared: its parts finalized (FinalizeOut), then a managed record initialized.</summary>
    void ClearOut(Expr place, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        // A template's of a type parameter of values (Lowerer.Templates.cs): finalized by its struct's finalizer, else made its
        // type's zero where it holds what the platform counts, then begun by its struct's value initializer where it names one,
        // by value hooks in the sequence expression holding the clearing, from which the platform's pass drops a hook that comes
        // out as nothing (TO-DO "Generics: A Value Hook a Struct Names No Function For, Dropped From a Sequence").
        if (ValuedParameter(type) is { } valued)
        {
            into.Add(Hook(ValueHookKind.Finalize, place, null, at));
            into.Add(Hook(ValueHookKind.Initialize, place, null, at));
            return;
        }
        FinalizeOut(place, type, at, into);
        if (IsManaged(type)) InitializeValue(place, type, at, into);
    }

    /// <summary>
    /// The parts of a variable that Delphi's caller finalizes before an out parameter takes it: a record's own Finalize, then its
    /// fields from the last; a static array's elements from the first, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Managed
    /// Global Records Finalized in Declaration Order"); a counted part made nil (a method pointer kept).
    /// </summary>
    void FinalizeOut(Expr place, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        if (!ClearedAsOut(type)) return;
        var root = TypeRelations.Root(type);
        switch (root.TypeKind)
        {
            case TypeKind.Record:
                // A generic record's operator lowered once as a template: with its instance's type arguments (Lowerer.RecordTemplates.cs).
                if (ManagementOperator(root, "Finalize") is { } finalize)
                    into.Add(new ExprStmt(new H.Call(FunctionOf(finalize), [place]) { TypeArguments = TemplateArgumentsOf(finalize, at) }) { Span = SpanOf(at) });
                for (int i = root.Fields.Count - 1; i >= 0; i--)
                    if (root.Fields[i].Type is { } fieldType) FinalizeOut(FieldOf(place, type, root.Fields[i], at), fieldType, at, into);
                break;
            case TypeKind.Array:
                var element = Shape(root).Element!;
                EachElement(place, null, type, at, into, "FinalizeOut", (item, _, body) => FinalizeOut(item, element, at, body));
                break;
            // A template's field of a type parameter of values, of a generic record's own type's place (Lowerer.RecordTemplates.cs'
            // OwnRecordValue): finalized by its argument's kind, made zero only where it holds what the platform counts (ClearOut).
            case TypeKind.TypeParameter when ValuedParameter(type) is not null:
                into.Add(Hook(ValueHookKind.Finalize, place, null, at));
                break;
            default:
                var lowered = Lower(type, at);
                into.Add(new Assign(place, lowered is ArrayType ? NullConstant : new H.Default(lowered)) { Span = SpanOf(at) });
                break;
        }
    }

    /// <summary>
    /// A place given to an out parameter, cleared by the statements added where its type asks it (ClearedAsOut): the place
    /// itself where it is a variable or a record's field in one, else what a pointer taken once to it points to, so that its
    /// address is computed once, as Delphi's caller computes it.
    /// </summary>
    Expr ClearedPlace(Expr place, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        if (!ClearedAsOut(type)) return place;
        while (place is Sequence sequence && IsHnirPlace(sequence.Value))
        {
            into.AddRange(sequence.Statements);
            place = sequence.Value;
        }
        if (!IsHnirPlace(place)) return place;
        if (!IsVariablePlace(place))
        {
            var address = new LocalRef(Temporary("out", new PointerType(Lower(type, at))));
            into.Add(new Assign(address, new H.AddressOf(place)) { Span = SpanOf(at) });
            place = new Deref(address);
        }
        ClearOut(place, type, at, into);
        return place;
    }

    /// <summary>A local, a parameter, a global, or a record's field in one: a place whose address its reading again does not change.</summary>
    bool IsVariablePlace(Expr place) => place switch
    {
        LocalRef or ParamRef or GlobalRef => true,
        FieldRef field => structs.ContainsKey(field.Class) && IsVariablePlace(field.Instance),
        _ => false,
    };

    /// <summary>An out argument's place, cleared by the statements added (ClearedPlace): where an expression around the call evaluates its calls first (Lowerer.Order.cs).</summary>
    Expr ClearOutArgument(ExpressionSyntax argument, ImmutableArray<Stmt>.Builder into) =>
        TypeOf(argument) is { } type ? ClearedPlace(Place(argument), type, argument, into) : Place(argument);

    /// <summary>
    /// An out argument's place and the statements that clear it before the call (ClearedPlace); none where the expression
    /// around the call cleared it already, among its calls (current.Cleared, Lowerer.Order.cs).
    /// </summary>
    (ImmutableArray<Stmt> Clearing, Expr Place) OutPlace(ExpressionSyntax argument)
    {
        if (current.Cleared.TryGetValue(argument, out var cleared))
        {
            cleared.Taken = true;
            return ([], cleared.Value);
        }
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var place = ClearOutArgument(argument, statements);
        return (statements.ToImmutable(), place);
    }

    /// <summary>An out parameter's argument: its place, cleared first where Delphi's caller clears it.</summary>
    Expr OutArgument(ExpressionSyntax argument)
    {
        var (clearing, place) = OutPlace(argument);
        return clearing.IsEmpty ? place : new Sequence(clearing, place);
    }

    /// <summary>A place the lowering gives an out parameter (a bare inherited's), cleared first where Delphi's caller clears it.</summary>
    Expr OutArgument(Expr place, TypeSymbol type, SyntaxNode at)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var cleared = ClearedPlace(place, type, at, statements);
        return statements.Count == 0 ? cleared : new Sequence(statements.ToImmutable(), cleared);
    }

    /// <summary>
    /// An open array given to an out parameter, its elements cleared before the call as dcc64 37.0's caller clears them
    /// (TO-DO-PAS "Native Pascal: An out Open Array's Elements Before the Call"): its address and High kept in temporaries
    /// and given to the element type's clearing function (OpenClearer); the argument as it is where its element type has
    /// nothing to clear.
    /// </summary>
    (Expr Elements, Expr High) ClearedOpenArgument(Expr elements, Expr high, TypeSymbol parameterType, SyntaxNode at)
    {
        // An open array of a type parameter in a template only takes plain arguments (madeParameters), which need no clearing.
        if (TypeRelations.Root(parameterType).ElementType is not { } elementType || elementType.TypeKind == TypeKind.TypeParameter || !ClearedAsOut(elementType))
            return (elements, high);
        var element = OpenElement(parameterType, at);
        var address = new LocalRef(Temporary("out", new PointerType(element)));
        var last = new LocalRef(Temporary("high", HType.I32));
        return (new Sequence([new Assign(address, elements) { Span = SpanOf(at) }, new Assign(last, high),
            new ExprStmt(new H.Call(OpenClearer(elementType, element, at), [address, last]))], address), last);
    }

    /// <summary>The clearing functions of out open arrays made, by name.</summary>
    readonly HashSet<string> openClearers = new(StringComparer.Ordinal);

    /// <summary>
    /// $clearOut.T(elements, high): an out open array's elements of the type T cleared, every one's parts finalized from the
    /// first (FinalizeOut), then, of managed records, every one initialized, as dcc64's caller clears them; a function of
    /// its own, since a loop is no part of a sequence expression, made once in a module and the same in every module,
    /// which joining keeps once.
    /// </summary>
    string OpenClearer(TypeSymbol elementType, HType element, SyntaxNode at)
    {
        var name = "$clearOut." + element;
        if (!openClearers.Add(name)) return name;
        var saved = (current, template, specialization);
        (current, template, specialization) = (new FunctionContext(null), null, null);
        try
        {
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            Expr elements = new ParamRef("elements"), last = new ParamRef("high");
            EachOpenElement(elements, last, statements, (item, into) => FinalizeOut(item, elementType, at, into));
            if (IsManaged(elementType)) EachOpenElement(elements, last, statements, (item, into) => InitializeValue(item, elementType, at, into));
            functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("elements", new PointerType(element)), new Parameter("high", HType.I32)],
                HType.Void, [.. current.Locals], new H.Block(statements.ToImmutable())));
            return name;
        }
        finally
        {
            (current, template, specialization) = saved;
        }
    }

    /// <summary>A loop over an open array's elements, from the first to High, each given to the statements made for it.</summary>
    void EachOpenElement(Expr address, Expr last, ImmutableArray<Stmt>.Builder into, Action<Expr, ImmutableArray<Stmt>.Builder> each)
    {
        var i = new LocalRef(Temporary("i", HType.I32));
        var body = ImmutableArray.CreateBuilder<Stmt>();
        each(new Deref(new Binary(BinaryOp.Add, address, new H.Convert(i, HType.I64))), body);
        body.Add(new Assign(i, new Binary(BinaryOp.Add, i, Int(1))));
        into.Add(new Assign(i, Int(0)));
        into.Add(new While(new Binary(BinaryOp.Le, i, last), new H.Block(body.ToImmutable())));
    }

    /// <summary>Whether the expression around a call cleared an out argument already, among its calls (current.Cleared): taken so, for a lowering that clears it its own way (Lowerer.Com.cs).</summary>
    bool TakeCleared(ExpressionSyntax argument)
    {
        if (!current.Cleared.TryGetValue(argument, out var cleared)) return false;
        cleared.Taken = true;
        return true;
    }
}
