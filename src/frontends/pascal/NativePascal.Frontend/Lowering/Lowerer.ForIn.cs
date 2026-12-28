// for X in C (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets") over a string's characters, an array's elements (a
// dynamic, static or open array's; a multi-dimensional array's innermost elements, or its rows where the binder gives
// rows) and a set's elements in order: C evaluated once, then an index from the first to the last, X given each. Continue
// goes to the step. Over an enumerator, a class's, a record's or an interface's (TO-DO-PAS "Native Pascal: Enumerators"):
// GetEnumerator, MoveNext and Current, as the binder found them (Binder.Enumerators.cs).
//
// The loop's end releases the copy of a dynamic array it goes over, then its inline variable (for var X), as dcc64 37.0
// releases them (TO-DO-PAS "Native Pascal: A For-In Loop's Variable and Its Array Released as dcc64"), Break too; an
// enumerator's finally releases the variable after it frees the enumerator, Exit and an exception too; for Exit, raise and
// goto, the routine's end releases the others after its kept results, the last made first (ForInsAtEnd). A variable the
// routine declares is its local, released with its locals.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    void LowerForIn(ForInStatementSyntax forIn, ImmutableArray<Stmt>.Builder into)
    {
        var (variable, variableType) = SymbolAt(forIn) switch
        {
            VariableSymbol symbol => (Variable(symbol, forIn), symbol.Type),
            ParameterSymbol symbol => (ParameterRef(symbol, forIn), symbol.Type),
            _ => (Refused(forIn, "this for-in loop's variable"), null),
        };
        var collection = forIn.Collection;
        var collectionType = TypeOf(collection);
        if (variableType is null || collectionType is null) return;
        var target = Lower(variableType, forIn);
        var root = TypeRelations.Root(collectionType);
        var index = new LocalRef(Temporary("index", HType.I32));
        var count = new LocalRef(Temporary("count", HType.I32));
        var inline = LoopInlineVariable(forIn);
        // What the loop's end releases, in this order: a dynamic array's copy, then the inline variable.
        var ended = new List<(string Local, TypeSymbol Type)>();
        Expr element;
        switch (root.TypeKind)
        {
            case TypeKind.String when TextOf(collectionType) == Text.Bytes:
            {
                var bytes = new LocalRef(Temporary("bytes", BytesType));
                into.Add(new Assign(bytes, LowerExpression(collection)));
                into.Add(new Assign(count, ByteStringLength(bytes)));
                element = Coerce(new ArrayElement(bytes, index), HType.U8, target, forIn);
                break;
            }
            case TypeKind.String when TextOf(collectionType) == Text.Short:
            {
                // The characters after the length byte; of a typecast to a shorter type (TS5(SS)) its type's, as dcc64 37.0 reads
                // them (ShortAddress).
                var address = new LocalRef(Temporary("short", BytePointer));
                into.Add(new Assign(address, ShortAddress(collection, cut: true)));
                into.Add(new Assign(count, new H.Convert(new Deref(address), HType.I32)));
                element = Coerce(new Deref(new Binary(BinaryOp.Add, address, new H.Convert(new Binary(BinaryOp.Add, index, Int(1)), HType.I64))), HType.U8, target, forIn);
                break;
            }
            case TypeKind.String when Lower(collectionType, collection) is StringType:
            {
                var text = new LocalRef(Temporary("text", HType.String));
                into.Add(new Assign(text, LowerExpression(collection)));
                into.Add(new Assign(count, StringLengthOf(text)));
                element = Coerce(new StringChar(text, index), HType.Char, target, forIn);
                break;
            }
            case TypeKind.DynamicArray:
            {
                var type = Lower(collectionType, collection);
                var array = new LocalRef(Temporary("array", type));
                // A bracketed list the binder took for an array, of strings among them: its elements (Binder.Enumerators.cs); lists
                // joined by + one array of all their elements (BindForInJoin, JoinedListsArray). A call's result is taken as it is,
                // in no hidden local, so that the loop's end releases it.
                WithDirectResult(collection, () => into.Add(new Assign(array, collection switch
                {
                    SetConstructorSyntax list => ArrayOf(list, collectionType),
                    BinaryExpressionSyntax join when Binder.IsListJoin(join) => JoinedListsArray(join, collectionType),
                    _ => LowerExpression(collection),
                })));
                if (ReleaseRunsCode(collectionType)) ended.Add((array.Name, collectionType));
                into.Add(new Assign(count, ArrayLengthOf(array, type)));
                // A Variant's converted as a Variant converts to the variable's type ([1, V]: Binder.BindForInList's array of
                // Variants; TO-DO-PAS "Native Pascal: for-in Over a Bracketed List Holding a Variant").
                element = IsVariant(root.ElementType) && !IsVariant(variableType) ? FromVariant(new ArrayElement(array, index), target, variableType, forIn)
                    : Coerce(new ArrayElement(array, index), ((ArrayType)type).Value, target, forIn);
                break;
            }
            case TypeKind.OpenArray or TypeKind.ArrayOfConst when OpenParameter(collection) is var (elements, high):
                into.Add(new Assign(count, new Binary(BinaryOp.Add, high, Int(1))));
                element = Coerce(new Deref(new Binary(BinaryOp.Add, elements, new H.Convert(index, HType.I64))), OpenElement(collectionType, collection), target, forIn);
                break;
            case TypeKind.Array when Lower(collectionType, collection) is StructType structType:
            {
                var (dimensions, inner) = Shape(collectionType);
                var innerType = Lower(inner, collection);
                bool rows = dimensions.Count > 1 && root.ElementType is { } given && TypeRelations.Root(given).TypeKind == TypeKind.Array;
                long total = 1;
                foreach (var (_, length) in dimensions) total *= length;
                var itemType = rows ? Lower(root.ElementType, collection) : innerType;
                Expr first;
                if (IsPlace(collection)) first = FirstElement(Place(collection), structType);
                else
                {
                    var kept = new LocalRef(Temporary("array", structType));
                    into.Add(new Assign(kept, LowerExpression(collection)));
                    first = FirstElement(kept, structType);
                }
                var pointer = new LocalRef(Temporary("elements", new PointerType(itemType)));
                into.Add(new Assign(pointer, rows ? new H.Convert(first, new PointerType(itemType)) : first));
                into.Add(new Assign(count, Int((int)(rows ? dimensions[0].Count : total))));
                element = Coerce(new Deref(new Binary(BinaryOp.Add, pointer, new H.Convert(index, HType.I64))), itemType, target, forIn);
                break;
            }
            case TypeKind.Set when compilation.GetConstantValue(collection) is SetValue constant:
                // A constant set, [10, 20] among them, whose type may have no bounds: its own elements'.
                if (!constant.IsEmpty)
                    LowerForInSet(forIn, variable, target, SetConstant(constant, ShapeFor(constant), collection), ShapeFor(constant),
                        constant.Ordinals.First(), constant.Ordinals.Last(), into);
                return;
            case TypeKind.Set when ShapeOf(collectionType) is { } shape && root.ElementType is { Low: { } low, High: { } high }:
                LowerForInSet(forIn, variable, target, LowerSet(collection, collectionType), shape, (int)low, (int)high, into);
                return;
            default:
                if (compilation.GetEnumerator(forIn) is { } enumerator) LowerForInEnumerator(forIn, enumerator, variable, variableType, target, inline, into);
                else Refuse(forIn, "a for-in loop over " + TypeRelations.DisplayName(collectionType));
                return;
        }
        if (inline is not null) ended.Add((inline, variableType));
        current.ForIns?.AddRange(ended);
        var label = current.NewLabel("continue");
        EnterLoop(label);
        var body = ImmutableArray.CreateBuilder<Stmt>();
        // A managed record's element: the variable's Assign from its place (Lowerer.ManagedRecords.cs).
        if (ValuedParameter(variableType) is { } valuedElem)
            AssignTemplateValueExpr(variable, element, valuedElem, variableType, forIn, body, call: false);
        else if (IsManaged(variableType)) AssignValue(variable, AsPlace(element, target, body), variableType, forIn, body);
        // A short string's length and characters alone, as dcc64 37.0 copies them (Lowerer.AnsiStrings.cs).
        else if (TextOf(variableType) == Text.Short) body.Add(ShortStringCopy(variable, element, variableType!, forIn));
        else body.Add(new Assign(variable, element));
        InScope(forIn.Statement, lowered => LowerStatement(forIn.Statement, lowered), body);
        var broken = LeaveLoop();
        body.Add(new H.Label(label));
        body.Add(new Assign(index, new Binary(BinaryOp.Add, index, Int(1))));
        into.Add(new Assign(index, Int(0)));
        into.Add(new While(new Binary(BinaryOp.Lt, index, count), new H.Block(body.ToImmutable())) { Span = SpanOf(forIn) });
        if (broken is not null) into.Add(new H.Label(broken));
        foreach (var (local, type) in ended) FinalizeParts(new LocalRef(local), type, forIn, into);
    }

    /// <summary>
    /// A for-in loop's inline variable (for var X in C) whose release runs code and that is no managed record (an interface,
    /// a variant, an anonymous method, a dynamic array of them, a record or a static array holding one), the local its loop's
    /// end releases, as dcc64 37.0 releases it; null for any other, a [Weak] or [Unsafe] one and one an anonymous method
    /// captures, which its frame holds, among them.
    /// </summary>
    string? LoopInlineVariable(ForInStatementSyntax forIn) =>
        SymbolAt(forIn) is VariableSymbol { IsInline: true, Type: { } type } variable && !IsManaged(type) && ReleaseRunsCode(type)
        && !IsUncounted(variable, out _) && CapturedOwner(variable) is null && Variable(variable, forIn) is LocalRef local ? local.Name : null;

    /// <summary>
    /// What the routine's for-in loops left at its end, released after its kept results, the last made first (a loop's variable
    /// before its array's copy, an inner loop's before an outer's), as dcc64 37.0 releases them for Exit, raise and goto;
    /// those a loop's end released already are nil.
    /// </summary>
    List<Stmt> ForInsAtEnd(SyntaxNode at)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        if (current.ForIns is { } left) ReleaseDiscarded(left, at, statements);
        return [.. statements];
    }

    /// <summary>
    /// for X in C over an enumerator, as Delphi's: E := C.GetEnumerator, then while E.MoveNext, X := E.Current and the
    /// statement. An object E is freed after the loop, and an interface E released, in a finally, so that Break, Exit and
    /// an exception do it too; a record E is a local, a managed record finalized there (Lowerer.ManagedRecords.cs). A
    /// managed record X is assigned E.Current as an assignment does, a reader's result finalized each time. Continue goes
    /// to MoveNext. In a generic instance's body, the three are the instance's members. An inline variable whose release runs
    /// code (inline, LoopInlineVariable) is released after the enumerator in that finally, as dcc64 37.0 releases it, or,
    /// where there is none, when the loop ends, the routine's end releasing it for Exit, raise and goto (ForInsAtEnd).
    /// </summary>
    void LowerForInEnumerator(ForInStatementSyntax forIn, ForInEnumerator found, Expr variable, TypeSymbol variableType, HType target, string? inline,
        ImmutableArray<Stmt>.Builder into)
    {
        var getEnumerator = Specialize(found.GetEnumerator) as RoutineSymbol ?? found.GetEnumerator;
        var moveNext = Specialize(found.MoveNext) as RoutineSymbol ?? found.MoveNext;
        var currentProperty = Specialize(found.Current) as PropertySymbol ?? found.Current;
        var enumeratorType = getEnumerator.ReturnType!;
        var collection = forIn.Collection;
        var enumerator = new LocalRef(Temporary("enumerator", Lower(enumeratorType, forIn)));
        // GetEnumerator on the collection: a record's place (Self by reference), an object, an interface reference.
        ImmutableArray<Stmt> setup = [];
        var source = TakesSelf(getEnumerator) ? RecordPlace(collection, out _, out setup) : LowerExpression(collection);
        into.AddRange(setup);
        // A managed record's enumerator begun first, where the loop starts, as dcc64 37.0 begins it: GetEnumerator's result is
        // given, the local itself its storage, which the platform takes as begun (the lifetime draft's section 9.3).
        var enumValued = ValuedParameter(enumeratorType);
        if (enumValued is not null)
        {
            into.Add(new Assign(enumerator, new H.Default(Lower(enumeratorType, forIn))) { Span = SpanOf(collection) });
            into.Add(Hook(ValueHookKind.Initialize, enumerator, null, forIn));
        }
        else if (IsManaged(enumeratorType))
        {
            into.Add(new Assign(enumerator, new H.Default(Lower(enumeratorType, forIn))) { Span = SpanOf(collection) });
            InitializeValue(enumerator, enumeratorType, forIn, into);
        }
        into.Add(new Assign(enumerator, CallOn(getEnumerator, source, TypeOf(collection), forIn)) { Span = SpanOf(collection) });
        Expr element = currentProperty.Reader switch
        {
            FieldSymbol field when (RecordOwner(field) ?? ClassOwner(field)) is { } owner => FieldOf(enumerator, owner, field, forIn),
            RoutineSymbol reader when reader.Parameters.Count == 0 => CallOn(reader, enumerator, enumeratorType, forIn),
            _ => Refused(forIn, "this enumerator's Current"),
        };
        var label = current.NewLabel("continue");
        EnterLoop(label);
        var body = ImmutableArray.CreateBuilder<Stmt>();
        // A managed record's Current of a reader's call: a given result, the variable itself where it is a local, else a temporary
        // of the statement and the type's assignment, as dcc64 37.0 gives it (the lifetime draft's section 9.3); a field's, the
        // variable's Assign from its place (Lowerer.ManagedRecords.cs).
        if (ValuedParameter(variableType) is { } valuedItem)
            AssignTemplateValueExpr(variable, Coerce(element, Lower(currentProperty.Type, forIn), target, forIn), valuedItem, variableType, forIn, body, call: currentProperty.Reader is RoutineSymbol);
        else if (IsManaged(variableType) && currentProperty.Reader is RoutineSymbol && IsManaged(currentProperty.Type))
            body.Add(new Assign(variable, element) { Span = SpanOf(forIn) });
        else if (IsManaged(variableType))
            LowerWithTemporaries(forIn, assigned => AssignValue(variable, AsPlace(element, target, assigned), variableType, forIn, assigned), body);
        // A short string's length and characters alone, as dcc64 37.0 copies them (Lowerer.AnsiStrings.cs).
        else if (TextOf(variableType) == Text.Short) body.Add(ShortStringCopy(variable, Coerce(element, Lower(currentProperty.Type, forIn), target, forIn), variableType, forIn));
        else body.Add(new Assign(variable, Coerce(element, Lower(currentProperty.Type, forIn), target, forIn)));
        InScope(forIn.Statement, lowered => LowerStatement(forIn.Statement, lowered), body);
        var broken = LeaveLoop();
        body.Add(new H.Label(label));
        Stmt loop = new While(CallOn(moveNext, enumerator, enumeratorType, forIn), new H.Block(body.ToImmutable())) { Span = SpanOf(forIn) };
        if (broken is not null) loop = H.Block.Of(loop, new H.Label(broken));
        var done = new List<Stmt>();
        switch (TypeRelations.Root(enumeratorType).TypeKind)
        {
            case TypeKind.Class:
                if (TypeRelations.DescendsFrom(enumeratorType, ObjectType))
                    done.Add(new ExprStmt(CallOn(ObjectMethod("Free"), enumerator, enumeratorType, forIn)));
                else
                    done.Add(new ExprStmt(new H.Call(FreeFunctionOf(Lower(enumeratorType, forIn)), [enumerator]) { Span = SpanOf(forIn) }));
                break;
            case TypeKind.Interface:
                done.Add(new Assign(enumerator, new H.Convert(NullConstant, Lower(enumeratorType, forIn))));
                break;
            case TypeKind.Record when enumValued is not null:
                done.Add(Where(Fact(TypeFactKind.Finalizes, enumValued), Hook(ValueHookKind.Finalize, enumerator, null, forIn)));
                break;
            case TypeKind.Record when IsManaged(enumeratorType):
                FinalizeValue(enumerator, enumeratorType, forIn, done);
                break;
        }
        if (done.Count == 0)
        {
            into.Add(loop);
            if (inline is null) return;
            current.ForIns?.Add((inline, variableType));
            FinalizeParts(new LocalRef(inline), variableType, forIn, into);
            return;
        }
        if (inline is not null)
        {
            var release = ImmutableArray.CreateBuilder<Stmt>();
            FinalizeParts(new LocalRef(inline), variableType, forIn, release);
            done.AddRange(release);
        }
        usesFinally = true;
        into.Add(new Try(H.Block.Of(loop), [], new H.Block([.. done])) { Span = SpanOf(forIn) });
    }

    /// <summary>A method without arguments called on a value: an interface's through the reference, a class's on the object, a record's on its place.</summary>
    Expr CallOn(RoutineSymbol method, Expr receiver, TypeSymbol? receiverType, SyntaxNode at)
    {
        if (InterfaceOwner(method) is { } owner)
            return new VirtualCall(FunctionOf(method), [Coerce(receiver, receiverType, InterfaceTypeOf(owner, at), at)])
                { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(method, at) };
        if (TakesObject(method))
            return IsVirtualMethod(method)
                ? new VirtualCall(FunctionOf(method), [receiver]) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(method, at) }
                : new H.Call(FunctionOf(method), [receiver]) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(method, at) };
        // A generic record's method lowered once as a template: with its record's instance's type arguments (Lowerer.RecordTemplates.cs).
        if (TakesSelf(method)) return new H.Call(FunctionOf(method), [receiver]) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(method, at) };
        return Refused(at, "a class method or a static method as an enumerator's " + method.Name);
    }

    /// <summary>for X in S of a set: each element of S's element type, from Low to High, that S has.</summary>
    void LowerForInSet(ForInStatementSyntax forIn, Expr variable, HType target, Expr value, SetShape shape, int low, int high, ImmutableArray<Stmt>.Builder into)
    {
        var type = SetType(shape);
        var set = new LocalRef(Temporary("set", type));
        into.Add(new Assign(set, value));
        var ordinal = new LocalRef(Temporary("ordinal", HType.I32));
        var offset = new Binary(BinaryOp.Sub, ordinal, Int(shape.Base));
        Expr has = shape.IsInteger
            ? new Binary(BinaryOp.Ne, new Binary(BinaryOp.And, new Binary(BinaryOp.Shr, new H.Convert(set, HType.U64), offset), new Const(1UL, HType.U64)), new Const(0UL, HType.U64))
            : new Binary(BinaryOp.Ne, new Binary(BinaryOp.And,
                new H.Convert(new Deref(new Binary(BinaryOp.Add, BytesOf(set, shape, type), new H.Convert(new Binary(BinaryOp.Shr, offset, Int(3)), HType.I64))), HType.I32),
                new Binary(BinaryOp.Shl, Int(1), new Binary(BinaryOp.And, offset, Int(7)))), Int(0));
        var label = current.NewLabel("continue");
        EnterLoop(label);
        var inner = ImmutableArray.CreateBuilder<Stmt>();
        // A set of characters' element given to a string, as Delphi's ['x', 'y'] to a string variable: the character's string.
        var item = target is StringType ? Coerce(Coerce(ordinal, HType.I32, HType.Char, forIn), HType.Char, target, forIn) : Coerce(ordinal, HType.I32, target, forIn);
        inner.Add(new Assign(variable, item));
        InScope(forIn.Statement, lowered => LowerStatement(forIn.Statement, lowered), inner);
        var broken = LeaveLoop();
        var body = ImmutableArray.CreateBuilder<Stmt>();
        body.Add(new If(has, new H.Block(inner.ToImmutable()), null));
        body.Add(new H.Label(label));
        body.Add(new Assign(ordinal, new Binary(BinaryOp.Add, ordinal, Int(1))));
        into.Add(new Assign(ordinal, Int(low)));
        into.Add(new While(new Binary(BinaryOp.Le, ordinal, Int(high)), new H.Block(body.ToImmutable())) { Span = SpanOf(forIn) });
        if (broken is not null) into.Add(new H.Label(broken));
    }
}
