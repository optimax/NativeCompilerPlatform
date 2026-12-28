// Managed records (TO-DO-PAS "Native Pascal: Records and Managed Records"): a record with the class operators Initialize,
// Finalize or Assign (Delphi 10.4's custom managed records), or with a field of such a record or a static array of them,
// is managed. A local variable of such a type is initialized when its routine starts (its fields' Initialize, then its
// own) and finalized when the routine ends, Exit included (its own Finalize, then its fields'), in a finally, which ends
// those begun before one whose Initialize raises (InitializeLocals); a global, named or not (MakeManagedGlobals),
// by its unit's Unit.$initializeGlobals and Unit.$finalizeGlobals, which its initializer and finalizer call
// (Lowerer.ClassConstructors.cs, UnitParts), a class var with its type's class step there (ClassStep). Assigning a
// variable to another calls Assign; where the record has none but its fields do, each field is assigned so; without
// either it is copied. A value parameter is the routine's own copy (TO-DO-PAS "Native Pascal: Custom Managed Records by
// Value"); a function's result is given by its caller, the platform's (Result its ResultPlace), and a call that makes one
// left to the platform, which gives it a local variable or a value parameter itself or a temporary of the statement's,
// begun when the statement starts and ended when it ends (Made; Documents/architecture/strings-and-lifetime-v1-draft.md,
// section 9; TO-DO-PAS "Native Pascal: A Statement's Custom Managed Record Results Initialized When It Starts, as dcc64";
// "Native Pascal: A Value Parameter Assigned a Call, Given to the Call as dcc64 Gives It"); a record
// constructor's and Default(T)'s temporary npas begins when the statement starts (NewManagedRecord), an if statement's
// condition's finalized before its branches (IfCondition); a dynamic array's
// elements as Lowerer.ManagedArrays.cs says; a class's field is begun
// by the platform when its object is made, by its struct's value initializer (ValueHooks), and ended when it is freed, by its
// struct's finalizer; a value open array's copy as Lowerer.OpenArrays.cs' CopyManagedOpenArray says. A typed constant, an
// initialized, thread or absolute variable of such a record is the binder's error, as dcc64 37.0's (Binder.cs'
// ManagedInDeclaration). What dcc64 compiles of these is compiled as dcc64 makes it (TO-DO-PAS "Native Pascal: What dcc64
// Compiles of a Custom Managed Record's Declarations, Compiled", its probes): an old-style object type's typed constant and
// thread variable holding one, neither initialized nor finalized, its variable given a value initialized over its value and
// finalized (InitializeGlobals), a thread variable of a record of Assign alone, and an inline constant of one, which is an
// inline variable (Lowerer.InlineConstants.cs).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    readonly Dictionary<TypeSymbol, bool> managed = [];
    readonly List<(string Global, TypeSymbol Type, Symbol Symbol)> managedGlobals = [];
    /// <summary>Each managed global's Initialize and Finalize, by its global, which its unit runs in its place (PlaceUnitParts, LowerUnit).</summary>
    readonly Dictionary<string, (ImmutableArray<Stmt> Initialize, ImmutableArray<Stmt> Finalize)> managedGlobalCode = new(StringComparer.Ordinal);
    /// <summary>The context the managed globals' Initialize is lowered in, whose locals go where it is placed (UnitParts' Unit.$initializeGlobals).</summary>
    FunctionContext? globalsInitContext;
    /// <summary>The context the globals' finalization is lowered in, whose locals go where it is placed (UnitParts' Unit.$finalizeGlobals).</summary>
    FunctionContext? finalContext;
    int managedInitialized;
    bool usesFinally;

    /// <summary>Whether managed globals named since the last <see cref="InitializeGlobals"/> wait for it.</summary>
    bool ManagedGlobalsPending => managedInitialized < managedGlobals.Count;

    /// <summary>A record's class operator Initialize, Finalize or Assign; null where it declares none.</summary>
    static RoutineSymbol? ManagementOperator(TypeSymbol record, string name)
    {
        foreach (var symbol in TypeRelations.Root(record).Members?.Find(name) ?? [])
            if (symbol is RoutineSymbol { RoutineKind: RoutineKind.Operator } routine) return routine;
        return null;
    }

    /// <summary>
    /// Whether a type is a managed record, or a record or static array holding one; in a template of a generic record's method, not
    /// the record's own type whose values the template begins, ends, copies and assigns by its struct's value hooks
    /// (Lowerer.RecordTemplates.cs' HookedOwnRecord, Lowerer.Templates.cs' ValuedParameter).
    /// </summary>
    bool IsManaged(TypeSymbol? type)
    {
        if (type is null || template is not null && HookedOwnRecord(type) is not null) return false;
        var root = TypeRelations.Root(type);
        if (managed.TryGetValue(root, out var known)) return known;
        managed[root] = false;
        bool result = root.TypeKind switch
        {
            TypeKind.Record => ManagementOperator(root, "Initialize") is not null || ManagementOperator(root, "Finalize") is not null
                || ManagementOperator(root, "Assign") is not null || AllFields(root).Any(field => IsManaged(field.Type)),
            TypeKind.Array => Shape(root).Element is { } element && IsManaged(element),
            _ => false,
        };
        return managed[root] = result;
    }

    /// <summary>The most elements of a static array that a walk of them reaches one by one (EachElement); more go through a loop.</summary>
    const int MostElementsInline = 16;

    /// <summary>
    /// Each of a static array's elements of its innermost type given to an action with its place, and the source's beside it
    /// where one is given (an assignment's), the first first: one by one where the array's struct holds at most
    /// MostElementsInline of them as its fields; where it holds more, as its fields or in parts, more than MostFields
    /// (Lowerer.StaticArrays.cs' ArrayStruct), by a call of a function made once for the struct and the action's kind,
    /// $Each&lt;Kind&gt;&lt;S&gt; (ElementLoop), which gives the action each element in a loop over their addresses, so that the code is
    /// one element's however many there are, built in the time of a small array's (TO-DO-PAS "Native Pascal: A Static Array of
    /// Managed Records Walked by a Loop Above a Few Elements"), and a sequence expression may hold the call (an out parameter's
    /// argument's; TO-DO-PAS "Native Pascal: A Static Array of More Than 4096 Managed Records"). With <paramref name="end"/>,
    /// always by that function, where the action raises on an element, the elements given to it before are ended by
    /// <paramref name="end"/>, from the first or from the last (<paramref name="endFromFirst"/>), and the exception raised on
    /// (EndingBegun), as dcc64 37.0 ends the elements begun before one whose Initialize raises (InitializeValue): the
    /// handler is in the function, so that a sequence expression may hold the call still (an out parameter's argument's,
    /// a managed record's temporary of a record constructor).
    /// </summary>
    void EachElement(Expr place, Expr? source, TypeSymbol arrayType, SyntaxNode? at, ImmutableArray<Stmt>.Builder into, string kind,
        Action<Expr, Expr?, ImmutableArray<Stmt>.Builder> each, Action<Expr, ImmutableArray<Stmt>.Builder>? end = null, bool endFromFirst = false)
    {
        if (Lower(arrayType, at) is not StructType type || !structs.TryGetValue(type.Name, out var definition)) return;
        if (end is null && !partedArrays.Contains(type.Name) && definition.Fields.Length <= MostElementsInline)
        {
            foreach (var field in definition.Fields)
                each(new FieldRef(place, type.Name, field.Name), source is null ? null : new FieldRef(source, type.Name, field.Name), into);
            return;
        }
        var name = "$Each" + kind + "<" + type.Name + ">";
        if (elementLoops.Add(name))
        {
            long count = 1;
            foreach (var (_, length) in Shape(arrayType).Dimensions) count *= length;
            functions.Add(ElementLoop(name, type, count, source is not null, each, end, endFromFirst));
        }
        into.Add(new ExprStmt(new H.Call(name, source is null ? [place] : [place, source])) { Span = SpanOf(at) });
    }

    /// <summary>
    /// Parts of a value begun one after another (a record's fields, as a class's field's), each with the statements that
    /// begin it and those that end it: where a part's beginning raises, the parts begun before it whose end does anything are
    /// ended, from the first or from the last, and the exception raised on, as dcc64 37.0 ends them (InitializeValue). The
    /// beginnings are in a try, a count of the parts begun kept after each part that ends, and its handler ends each part the
    /// count holds; they are as they are where no part that ends comes before the last one that begins.
    /// </summary>
    void BeginParts(List<(ImmutableArray<Stmt> Begin, ImmutableArray<Stmt> End)> parts, bool fromFirst, ImmutableArray<Stmt>.Builder into)
    {
        int last = parts.FindLastIndex(part => part.Begin.Length > 0);
        if (!parts.Take(Math.Max(last, 0)).Any(part => part.End.Length > 0))
        {
            foreach (var part in parts) into.AddRange(part.Begin);
            return;
        }
        var begun = new LocalRef(Temporary("begun", HType.I32));
        into.Add(new Assign(begun, Int(0)));
        var body = ImmutableArray.CreateBuilder<Stmt>();
        for (int k = 0; k <= last; k++)
        {
            body.AddRange(parts[k].Begin);
            if (k < last && parts[k].End.Length > 0) body.Add(new Assign(begun, Int(k + 1)));
        }
        var ended = new List<Stmt>();
        for (int i = 0; i < last; i++)
        {
            int k = fromFirst ? i : last - 1 - i;
            if (parts[k].End.Length > 0) ended.Add(new If(new Binary(BinaryOp.Gt, begun, Int(k)), new H.Block(parts[k].End), null));
        }
        into.Add(new Try(new H.Block(body.ToImmutable()), [RaisedOn(ended)], null));
    }

    /// <summary>
    /// A static array's loop over its elements that begins them (ElementLoop), <paramref name="index"/> the element it begins,
    /// in a try whose handler ends the elements begun before the one that raised, from the first or from the last, and raises
    /// the exception on (EachElement); the loop as it is where ending an element does nothing.
    /// </summary>
    Stmt EndingBegun(Stmt walk, LocalRef index, StructType type, Action<Expr, ImmutableArray<Stmt>.Builder> end, bool fromFirst)
    {
        var other = new LocalRef(Temporary("ended", HType.I64));
        var ended = ImmutableArray.CreateBuilder<Stmt>();
        end(new Deref(new Binary(BinaryOp.Add, FirstElement(new ParamRef("value"), type), other)), ended);
        if (ended.Count == 0) return walk;
        var one = new Const(1L, HType.I64);
        Stmt[] loop = fromFirst
            ? [new Assign(other, new Const(0L, HType.I64)),
                new While(new Binary(BinaryOp.Lt, other, index), new H.Block([.. ended, new Assign(other, new Binary(BinaryOp.Add, other, one))]))]
            : [new Assign(other, index),
                new While(new Binary(BinaryOp.Gt, other, new Const(0L, HType.I64)), new H.Block([new Assign(other, new Binary(BinaryOp.Sub, other, one)), .. ended]))];
        return new Try(H.Block.Of(walk), [RaisedOn(loop)], null);
    }

    /// <summary>A handler of any exception, a C# one too, that runs <paramref name="ended"/> and raises the exception on.</summary>
    Catch RaisedOn(IEnumerable<Stmt> ended)
    {
        usesExceptions = true;
        return new Catch(ClassOf(ObjectType, null), null, null, new H.Block([.. ended, new Rethrow()])) { AnyObject = true };
    }

    /// <summary>The functions of the static arrays' elements' loops made (EachElement), by name.</summary>
    readonly HashSet<string> elementLoops = new(StringComparer.Ordinal);

    /// <summary>
    /// A static array's loop over its elements (EachElement): a static function of the array's struct by reference, of
    /// two for an assignment's (the target, then the source), giving the action each element through its address, from the
    /// first, lowered in a function context of its own; with <paramref name="end"/>, where the action raises, the elements
    /// before ended (EndingBegun).
    /// </summary>
    Function ElementLoop(string name, StructType type, long count, bool assigns, Action<Expr, Expr?, ImmutableArray<Stmt>.Builder> each,
        Action<Expr, ImmutableArray<Stmt>.Builder>? end = null, bool endFromFirst = false)
    {
        var saved = current;
        var context = current = new FunctionContext(null);
        var index = new LocalRef(Temporary("element", HType.I64));
        var body = ImmutableArray.CreateBuilder<Stmt>();
        each(new Deref(new Binary(BinaryOp.Add, FirstElement(new ParamRef("value"), type), index)),
            assigns ? new Deref(new Binary(BinaryOp.Add, FirstElement(new ParamRef("source"), type), index)) : null, body);
        body.Add(new Assign(index, new Binary(BinaryOp.Add, index, new Const(1L, HType.I64))));
        Stmt walk = new While(new Binary(BinaryOp.Lt, index, new Const(count, HType.I64)), new H.Block(body.ToImmutable()));
        if (end is not null) walk = EndingBegun(walk, index, type, end, endFromFirst);
        current = saved;
        ImmutableArray<Parameter> parameters = assigns
            ? [new Parameter("value", type) { ByRef = true }, new Parameter("source", type) { ByRef = true }]
            : [new Parameter("value", type) { ByRef = true }];
        return new Function(name, FunctionKind.Static, null, parameters, HType.Void, [.. context.Locals],
            H.Block.Of(new Assign(index, new Const(0L, HType.I64)), walk));
    }

    /// <summary>
    /// A managed value's Initialize: its fields' (an array's elements'), then its own. Where one raises, what began before it
    /// is ended as dcc64 37.0 ends it (TO-DO-PAS "Native Pascal: A Raising Field's Own Parts Ended as dcc64", its probes),
    /// and the exception raised on: a static array's elements begun (of its innermost element type), each as a whole
    /// (FinalizeParts), from the last, as a local's, New's and a record's that declares its own Initialize are ended, or from
    /// the first where the value is begun as a class's field or a dynamic array's element is (<paramref name="asField"/>, its
    /// struct's value initializer, ValueHooks); and, begun so, a record's fields before the raising one whose end does
    /// anything, from the last, each as a whole, where the record declares no Initialize of its own, whose fields are begun
    /// as a local's are. A record begun otherwise ends none of its fields, and its own Finalize is never called. A static
    /// array of more than one element whose elements both begin and end is begun by its loop's function (EachElement), as an
    /// out parameter's argument is too (dcc64's caller ends it so).
    /// </summary>
    void InitializeValue(Expr place, TypeSymbol type, SyntaxNode? at, ImmutableArray<Stmt>.Builder into, bool asField = false)
    {
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Array)
        {
            var shape = Shape(root);
            var element = shape.Element!;
            long count = 1;
            foreach (var (_, length) in shape.Dimensions) count *= length;
            Action<Expr, ImmutableArray<Stmt>.Builder>? end = count > 1 && Begins(element) && NeedsFinalization(element)
                ? (item, body) => FinalizeParts(item, element, at!, body) : null;
            EachElement(place, null, type, at, into, asField ? "InitializeField" : "Initialize", (item, _, body) => InitializeValue(item, element, at, body, asField),
                end, endFromFirst: asField);
            return;
        }
        var initialize = ManagementOperator(root, "Initialize");
        if (asField && initialize is null)
        {
            var parts = new List<(ImmutableArray<Stmt> Begin, ImmutableArray<Stmt> End)>();
            foreach (var field in root.Fields)
            {
                if (field.Type is not { } fieldType || !NeedsFinalization(fieldType)) continue;
                var fieldPlace = FieldOf(place, type, field, at!);
                var begin = ImmutableArray.CreateBuilder<Stmt>();
                if (IsManaged(fieldType)) InitializeValue(fieldPlace, fieldType, at, begin, asField: true);
                var end = ImmutableArray.CreateBuilder<Stmt>();
                FinalizeParts(fieldPlace, fieldType, at!, end);
                parts.Add((begin.ToImmutable(), end.ToImmutable()));
            }
            BeginParts(parts, fromFirst: false, into);
            return;
        }
        foreach (var field in root.Fields)
            if (IsManaged(field.Type)) InitializeValue(FieldOf(place, type, field, at!), field.Type!, at, into);
        // A generic record's operator lowered once as a template: with its instance's type arguments (Lowerer.RecordTemplates.cs).
        if (initialize is not null)
            into.Add(new ExprStmt(new H.Call(FunctionOf(initialize), [place]) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(initialize, at) }) { Span = SpanOf(at) });
    }

    /// <summary>Whether a value's Initialize does anything (InitializeValue): a record's own Initialize, or a field's or an element's that does.</summary>
    bool Begins(TypeSymbol? type)
    {
        if (!IsManaged(type)) return false;
        var root = TypeRelations.Root(type!);
        return root.TypeKind == TypeKind.Array ? Begins(Shape(root).Element) : ManagementOperator(root, "Initialize") is not null || root.Fields.Any(field => Begins(field.Type));
    }

    /// <summary>
    /// A managed value's Finalize, as Delphi finalizes it (FinalizeParts): its own, then its fields from the last, a static
    /// array's elements from the first, each counted part made nil in its place among them (TO-DO-PAS "Native Pascal: Managed
    /// Global Records Finalized in Declaration Order").
    /// </summary>
    void FinalizeValue(Expr place, TypeSymbol type, SyntaxNode? at, List<Stmt> into)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        FinalizeParts(place, type, at!, statements);
        into.AddRange(statements);
    }

    /// <summary>The managed records' and static arrays' structs given their value hooks, by name, with their types.</summary>
    readonly Dictionary<string, TypeSymbol> hookedStructs = new(StringComparer.Ordinal);

    /// <summary>
    /// A managed record's or static array's struct given those of its three value hooks that do anything (Documents/architecture/
    /// generics-v1-draft.md, sections 12.3 and 12.11, item 4), once, when its struct is made, each a static function of the
    /// struct by reference, of two for the assigner (the target, then the source), as the platform calls them (NCP0031): the
    /// ValueInitializer, $Initialize&lt;S&gt;, which begins a value in a place holding the struct's zero as dcc64 37.0 begins a
    /// class's field and a dynamic array's element, where the platform and the arrays' helpers call it (InitializeValue as a
    /// field's: its fields' Initialize, then its own, what began before one that raises ended), where an Initialize is
    /// reached; the Assigner, $Assign&lt;S&gt;,
    /// which assigns a value from another's place (AssignValue: its Assign, else its fields'), where an Assign is reached
    /// (AssignsByOperator), any other assignment of the struct being a copy; the Finalizer, $Finalize&lt;S&gt;, which ends a value
    /// as a local's end does (FinalizeParts: its Finalize, then its fields from the last, a static array's elements from the
    /// first, each counted part made nil), where it does anything. A template's ValueHook calls them, its TypeFact saying
    /// whether the struct names each (the dynamic arrays' helpers, Lowerer.Arrays.cs); the platform calls the finalizer on an
    /// array's elements and a class's field too (Lowerer.ManagedArrays.cs).
    /// </summary>
    void ValueHooks(TypeSymbol type, StructType lowered, SyntaxNode? at)
    {
        if (!structs.ContainsKey(lowered.Name) || !hookedStructs.TryAdd(lowered.Name, type)) return;
        var declared = (type.Declaration ?? TypeRelations.Root(type).Declaration ?? at)!;
        var initializer = HookFunction("Initialize", lowered, false, (place, _, into) => InitializeValue(place, type, declared, into, asField: true));
        var assigner = AssignsByOperator(type) ? HookFunction("Assign", lowered, true, (place, source, into) => AssignValue(place, source!, type, declared, into)) : null;
        var finalizer = HookFunction("Finalize", lowered, false, (place, _, into) => FinalizeParts(place, type, declared, into));
        structs[lowered.Name] = structs[lowered.Name] with { ValueInitializer = initializer, Assigner = assigner, Finalizer = finalizer };
    }

    /// <summary>
    /// A struct's value hook, $Kind&lt;S&gt;, of its place by reference (value), and of the source's (source) for an assigner,
    /// lowered in a function context of its own; null where its body does nothing.
    /// </summary>
    string? HookFunction(string kind, StructType lowered, bool assigns, Action<Expr, Expr?, ImmutableArray<Stmt>.Builder> build)
    {
        var saved = current;
        var context = current = new FunctionContext(null);
        var body = ImmutableArray.CreateBuilder<Stmt>();
        build(new ParamRef("value"), assigns ? new ParamRef("source") : null, body);
        current = saved;
        if (body.Count == 0) return null;
        var name = "$" + kind + "<" + lowered.Name + ">";
        ImmutableArray<Parameter> parameters = assigns
            ? [new Parameter("value", lowered) { ByRef = true }, new Parameter("source", lowered) { ByRef = true }]
            : [new Parameter("value", lowered) { ByRef = true }];
        functions.Add(new Function(name, FunctionKind.Static, null, parameters, HType.Void, [.. context.Locals], new H.Block(body.ToImmutable())));
        return name;
    }

    /// <summary>Whether a managed value's assignment calls an Assign: its own, else a field's or an array's element's, at any depth (AssignValue); else it is a copy.</summary>
    bool AssignsByOperator(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.Record => ManagementOperator(root, "Assign") is { Parameters.Count: 2 }
                || AllFields(root).Any(field => field.Type is { } fieldType && IsManaged(fieldType) && AssignsByOperator(fieldType)),
            TypeKind.Array => Shape(root).Element is { } element && AssignsByOperator(element),
            _ => false,
        };
    }

    /// <summary>A managed value assigned from another's place: its Assign, else field by field (an array element by element), else a copy.</summary>
    void AssignValue(Expr target, Expr source, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.Array)
        {
            var element = Shape(root).Element!;
            EachElement(target, source, type, at, into, "Assign", (to, from, body) => AssignValue(to, from!, element, at, body));
            return;
        }
        if (ManagementOperator(root, "Assign") is { Parameters.Count: 2 } assign)
        {
            // Its const [Ref] source a place or a temporary (Lowerer.ConstReferences.cs); a generic record's Assign lowered once as a
            // template called with its instance's type arguments (Lowerer.RecordTemplates.cs).
            into.Add(new ExprStmt(new H.Call(FunctionOf(assign), [.. ReferencesFor(assign, [target, source])]) { TypeArguments = TemplateArgumentsOf(assign, at) })
                { Span = SpanOf(at) });
            return;
        }
        if (!AllFields(root).Any(field => IsManaged(field.Type)))
        {
            into.Add(new Assign(target, source) { Span = SpanOf(at) });
            return;
        }
        foreach (var field in AllFields(root))
        {
            if (field.Type is null) continue;
            var to = FieldOf(target, type, field, at);
            var from = FieldOf(source, type, field, at);
            if (IsManaged(field.Type)) AssignValue(to, from, field.Type, at, into);
            else into.Add(new Assign(to, from) { Span = SpanOf(at) });
        }
    }

    /// <summary>A managed record assigned a value of its type: its Assign from the value's place (Lowerer.ManagedRecords.cs).</summary>
    void AssignManaged(AssignmentStatementSyntax assignment, TypeSymbol type, ImmutableArray<Stmt>.Builder into) =>
        AssignManagedFrom(Target(assignment.Target), assignment.Value, type, assignment, into);

    /// <summary>
    /// A managed record's place assigned a value: Assign from a variable's place as it is; a call's (a function's, an
    /// operator's, a typecast's by Implicit or Explicit) a plain assignment of the call, a given result whose storage the
    /// platform gives (the lifetime draft's section 9.3): the place itself where it is a local, a value parameter or Result
    /// that nothing of the call names, as dcc64 37.0 gives the function the variable itself, else a temporary of the
    /// statement assigned to the place by the type's assignment (Assign); a value of another type converted by the record's
    /// Implicit, and Exit's value
    /// (<paramref name="itself"/> false), through such a temporary and Assign whatever the place, as dcc64 37.0 assigns them
    /// (NotItself); from a constructor called on the type, the temporary the statement keeps it in (NewManagedRecord),
    /// finalized when the statement ends; from any other value (a conditional expression), a copy of its bits, which its own
    /// place owns. Default(T) of its type, where its assignment is a copy (no Assign reached, AssignsByOperator), finalizes the
    /// place, makes it zero and initializes it, in no temporary, as dcc64 37.0 does (AssignDefault; TO-DO-PAS "Native Pascal:
    /// Default(T) of a Managed Record Given to a Variable, as dcc64"); one that Assign takes goes through the temporary (the
    /// Language Reference's section 3.4, item 2, a difference kept).
    /// </summary>
    void AssignManagedFrom(Expr target, ExpressionSyntax value, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into, bool itself = true)
    {
        if (IsDefaultOf(value, type) && !AssignsByOperator(type))
        {
            AssignDefault(target, type, at, into);
            return;
        }
        var same = TypeOf(value) is { } from && TypeRelations.Root(from) == TypeRelations.Root(type);
        var source = same && IsPlace(value) ? Place(value) : LowerTo(value, type);
        if (IsCallValue(source))
        {
            into.Add(new Assign(same && itself ? target : NotItself(target), GivenFirst(source)) { Span = SpanOf(at) });
            return;
        }
        AssignValue(target, AsPlace(source, Lower(type, at), into), type, at, into);
    }

    /// <summary>
    /// A place that the platform never gives a call of a given result itself: a local, a value parameter or Result as the
    /// target of its address, so that the call goes through a temporary of the statement and the type's assignment, as for a
    /// global or a field (the lifetime draft's section 9.3); any other place as it is.
    /// </summary>
    static Expr NotItself(Expr target) =>
        target is LocalRef or ParamRef or ResultPlace ? new Deref(new H.AddressOf(target)) { Span = target.Span } : target;

    /// <summary>
    /// A call of a given result after statements (a Sequence's: its arguments' calls evaluated first, Lowerer.Order.cs) as the
    /// call itself, the statements run before its first argument, which it evaluates first, so that a statement that assigns
    /// it gives the platform the call (the target itself, or a temporary and the type's assignment), the given calls among
    /// the statements its temporaries too; a call without arguments stays after the statements.
    /// </summary>
    static Expr GivenFirst(Expr value)
    {
        if (value is not Sequence sequence) return value;
        var inner = GivenFirst(sequence.Value);
        Expr Before(Expr first) => new Sequence(sequence.Statements, first) { Span = first.Span ?? sequence.Span };
        return inner switch
        {
            H.Call { Arguments.Length: > 0 } call => call with { Arguments = call.Arguments.SetItem(0, Before(call.Arguments[0])) },
            VirtualCall { Arguments.Length: > 0 } call => call with { Arguments = call.Arguments.SetItem(0, Before(call.Arguments[0])) },
            Invoke invoke => invoke with { Delegate = Before(invoke.Delegate) },
            _ => sequence with { Value = inner },
        };
    }

    /// <summary>A value as a place: a place as it is, a sequence's statements first, any other value in a temporary.</summary>
    Expr AsPlace(Expr value, HType type, ImmutableArray<Stmt>.Builder into)
    {
        switch (value)
        {
            case Sequence sequence:
                into.AddRange(sequence.Statements);
                return AsPlace(sequence.Value, type, into);
            case LocalRef or ParamRef or GlobalRef or FieldRef or Deref or ArrayElement:
                return value;
            default:
                var kept = Temporary("record", type);
                into.Add(new Assign(new LocalRef(kept), value));
                return new LocalRef(kept);
        }
    }

    /// <summary>The temporaries that keep managed records the program's calls make, by name.</summary>
    readonly HashSet<string> managedTemporaries = new(StringComparer.Ordinal);

    /// <summary>
    /// A new temporary for a managed record, and the flag that says it holds one, which the statement being lowered
    /// finalizes when it ends (<see cref="LowerWithTemporaries"/>); refused outside a statement.
    /// </summary>
    (string Temporary, string Live)? NewManagedTemporary(TypeSymbol type, SyntaxNode at)
    {
        if (current.ManagedTemporaries is not { } made)
        {
            Refuse(at, "a managed record made outside a statement");
            return null;
        }
        var temporary = Temporary("managed", Lower(type, at));
        var live = Temporary("live", HType.Bool);
        managedTemporaries.Add(temporary);
        made.Add((temporary, live, type));
        return (temporary, live);
    }

    /// <summary>
    /// A managed record a call makes (an operator's, a conversion's, a function's result): the call as it is, a given result,
    /// whose storage the platform gives (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9): a temporary of
    /// the statement, begun when the statement starts and ended when it ends, the last begun first, or the local or the
    /// Result that a statement assigns it to (AssignManagedFrom), as dcc64 37.0 gives a function its result. The function
    /// writes its Result there (ResultPlace; Lowerer.Declarations.cs' LowerBody). Counted (GivenCalls), so that a statement that
    /// lowers to several of HNIR's makes them one where its calls are given (Lowerer.Write.cs).
    /// </summary>
    Expr Made(Expr value, TypeSymbol type, SyntaxNode at)
    {
        current.GivenCalls++;
        return value;
    }

    /// <summary>
    /// Whether a lowered value of a managed record is a call, whose result the platform gives (Made): a function's, a method's
    /// or a procedural value's, a Sequence's value among them.
    /// </summary>
    static bool IsCallValue(Expr value) => value is H.Call or VirtualCall or Invoke || value is Sequence sequence && IsCallValue(sequence.Value);

    bool IsManagedTemporary(Expr value) => value is LocalRef local && managedTemporaries.Contains(local.Name)
        || value is Sequence { Value: var kept } && IsManagedTemporary(kept);

    /// <summary>
    /// Whether an expression makes a new managed record, which a temporary keeps: a call (a routine's, a procedural value's,
    /// a property's reader's), an operator's, a conversion's; not a place, a typecast of one, or a conditional expression,
    /// whose branches make theirs.
    /// </summary>
    bool MakesManaged(ExpressionSyntax expression, TypeSymbol? type)
    {
        if (!IsManaged(type)) return false;
        return expression switch
        {
            InvocationExpressionSyntax invocation => SymbolOf(invocation.Expression) is not TypeSymbol target
                || invocation.Arguments.Arguments.Count == 1 && TypeOf(invocation.Arguments.Arguments[0].Expression) is { } from
                    && ConversionOperator(invocation.Arguments.Arguments[0].Expression, from, target, typecast: true) is not null,
            BinaryExpressionSyntax or UnaryExpressionSyntax => true,
            IdentifierNameSyntax or MemberAccessExpressionSyntax or GenericNameSyntax or InheritedExpressionSyntax => SymbolOf(expression) switch
            {
                RoutineSymbol => true,
                PropertySymbol property => property.Reader is RoutineSymbol,
                _ => false,
            },
            IndexExpressionSyntax index => PropertyOf(index) is var (property, _, _) && property.Reader is RoutineSymbol,
            _ => false,
        };
    }

    /// <summary>
    /// A statement's (or a part's) lowering, the managed records its calls make kept in temporaries and finalized when it
    /// ends, in a finally, so that an exception, Exit, Break and goto finalize them too; each one's flag, cleared before,
    /// says whether it was made, so that one whose call raised is not finalized. Those it makes itself (a record
    /// constructor's, Default(T)'s) are begun when it starts, in that try, before anything else it does (NewManagedRecord).
    /// </summary>
    void LowerWithTemporaries(SyntaxNode at, Action<ImmutableArray<Stmt>.Builder> lower, ImmutableArray<Stmt>.Builder into)
    {
        var context = current;
        var outer = context.ManagedTemporaries;
        var outerBeginnings = context.ManagedBeginnings;
        var outerTemporaries = context.StatementTemporaries;
        var outerInline = context.InlineTemporaries;
        var made = context.ManagedTemporaries = [];
        var beginnings = context.ManagedBeginnings = ImmutableArray.CreateBuilder<Stmt>();
        var temporaries = context.StatementTemporaries = [];
        var inline = context.InlineTemporaries = [];
        var lowered = ImmutableArray.CreateBuilder<Stmt>();
        lower(lowered);
        context.ManagedTemporaries = outer;
        context.ManagedBeginnings = outerBeginnings;
        context.StatementTemporaries = outerTemporaries;
        context.InlineTemporaries = outerInline;
        bool leaves = lowered.Count > 0 && lowered[lowered.Count - 1] is Return or Throw or Break or Continue or Goto;
        Guard(made, beginnings, lowered.ToImmutable(), at, into);
        if (leaves) return;
        // An inline routine's arguments kept for the statement, released first, the last made first (Lowerer.DiscardedResults.cs).
        ReleaseDiscarded(inline, at, into);
        ReleaseTemporaries(temporaries, at, into);
    }

    /// <summary>
    /// A dynamic array a statement makes for its calls (an open array's list, an Insert's element), kept in a temporary that
    /// the statement releases when it ends (TO-DO-PAS "Native Pascal: Temporaries Released at the Statement's End"); a
    /// temporary of the routine's outside a statement.
    /// </summary>
    string StatementArray(string kind, HType type) => StatementTemporary(kind, type);

    /// <summary>
    /// A temporary of a counted type (a dynamic array's, a string's, an interface's, a variant's, a record's holding one)
    /// that the statement releases when it ends, as Delphi ends its temporaries (Lowerer.Order.cs' calls evaluated first);
    /// a temporary of the routine's outside a statement.
    /// </summary>
    string StatementTemporary(string kind, HType type)
    {
        var made = Temporary(kind, type);
        current.StatementTemporaries?.Add((made, type));
        return made;
    }

    /// <summary>
    /// The temporaries a statement made for its calls released after it, an array set to nil, any other to its type's
    /// default, so that an array of managed records or an object that nothing else holds ends there, as Delphi ends its
    /// temporaries; where the statement leaves the routine or its block (Exit, raise, Break, Continue, goto), the routine's
    /// end releases them.
    /// </summary>
    void ReleaseTemporaries(List<(string Name, HType Type)> temporaries, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        foreach (var (name, type) in temporaries)
            into.Add(new Assign(new LocalRef(name), type is ArrayType ? NullConstant : new Default(type)) { Span = SpanOf(at) });
    }

    /// <summary>
    /// Statements that made managed temporaries, in a try whose finally finalizes them, those they make themselves begun first
    /// in it (<paramref name="beginnings"/>); the statements as they are where they made none.
    /// </summary>
    void Guard(List<(string Temporary, string Live, TypeSymbol Type)> made, ImmutableArray<Stmt>.Builder beginnings, ImmutableArray<Stmt> lowered, SyntaxNode at,
        ImmutableArray<Stmt>.Builder into)
    {
        if (made.Count == 0)
        {
            into.AddRange(lowered);
            return;
        }
        // A template's temporary of a type parameter of values, flagged where its argument needs anything when it ends (Lowerer.Templates.cs).
        foreach (var (_, live, type) in made)
            into.Add(ValuedParameter(type) is { } valued ? Where(Fact(TypeFactKind.Managed, valued), new Assign(new LocalRef(live), new Const(false, HType.Bool)))
                : new Assign(new LocalRef(live), new Const(false, HType.Bool)));
        usesFinally = true;
        into.Add(new Try(new H.Block([.. beginnings, .. lowered]), [], new H.Block([.. FinalizeTemporaries(made, at)])) { Span = SpanOf(at) });
    }

    /// <summary>The temporaries' finalization, the last made first, each where its flag says it was made.</summary>
    List<Stmt> FinalizeTemporaries(List<(string Temporary, string Live, TypeSymbol Type)> made, SyntaxNode at)
    {
        var finalizers = new List<Stmt>();
        for (int i = made.Count - 1; i >= 0; i--)
        {
            var (temporary, live, type) = made[i];
            if (ValuedParameter(type) is { } valued)
            {
                finalizers.Add(TemplateTemporaryEnded(temporary, live, valued, at));
                continue;
            }
            var body = new List<Stmt> { new Assign(new LocalRef(live), new Const(false, HType.Bool)) };
            FinalizeValue(new LocalRef(temporary), type, at, body);
            finalizers.Add(new If(new LocalRef(live), new H.Block([.. body]), null));
        }
        return finalizers;
    }

    /// <summary>
    /// A condition evaluated where it is used again (a while or repeat loop's), the managed records it makes begun when its
    /// evaluation starts, those it makes itself (NewManagedRecord), and finalized as soon as it is evaluated: its value in a
    /// flag, then the flag; the condition itself where it makes none. The inline routines' arguments it keeps are released
    /// then too, as dcc64 37.0 ends them.
    /// </summary>
    (ImmutableArray<Stmt> Statements, Expr Value) LoopCondition(ExpressionSyntax condition)
    {
        var context = current;
        var outer = context.ManagedTemporaries;
        var outerBeginnings = context.ManagedBeginnings;
        var outerTemporaries = context.StatementTemporaries;
        var outerInline = context.InlineTemporaries;
        var made = context.ManagedTemporaries = [];
        var beginnings = context.ManagedBeginnings = ImmutableArray.CreateBuilder<Stmt>();
        var temporaries = context.StatementTemporaries = [];
        var inline = context.InlineTemporaries = [];
        var value = Condition(condition);
        context.ManagedTemporaries = outer;
        context.ManagedBeginnings = outerBeginnings;
        context.StatementTemporaries = outerTemporaries;
        context.InlineTemporaries = outerInline;
        if (made.Count == 0 && temporaries.Count == 0 && inline.Count == 0) return ([], value);
        var flag = new LocalRef(Temporary("condition", HType.Bool));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        Guard(made, beginnings, [new Assign(flag, value) { Span = SpanOf(condition) }], condition, statements);
        ReleaseDiscarded(inline, condition, statements);
        ReleaseTemporaries(temporaries, condition, statements);
        return (statements.ToImmutable(), flag);
    }

    /// <summary>
    /// An if statement's condition: the managed records it makes begun when it starts, those it makes itself
    /// (NewManagedRecord), and finalized, and the inline routines' arguments it keeps released, as soon as it is evaluated,
    /// before either branch runs, as dcc64 37.0 ends them (TO-DO-PAS "Native Pascal: A Record Constructor's Temporary
    /// Initialized When Its Statement Starts, as dcc64", its probes): its value in a flag, then the flag; the condition
    /// itself where it makes and keeps none, its other temporaries the statement's.
    /// </summary>
    (ImmutableArray<Stmt> Statements, Expr Value) IfCondition(ExpressionSyntax condition)
    {
        var context = current;
        var outer = context.ManagedTemporaries;
        var outerBeginnings = context.ManagedBeginnings;
        var outerInline = context.InlineTemporaries;
        var made = context.ManagedTemporaries = [];
        var beginnings = context.ManagedBeginnings = ImmutableArray.CreateBuilder<Stmt>();
        var inline = context.InlineTemporaries = [];
        var value = Condition(condition);
        context.ManagedTemporaries = outer;
        context.ManagedBeginnings = outerBeginnings;
        context.InlineTemporaries = outerInline;
        if (made.Count == 0 && inline.Count == 0) return ([], value);
        var flag = new LocalRef(Temporary("condition", HType.Bool));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        Guard(made, beginnings, [new Assign(flag, value) { Span = SpanOf(condition) }], condition, statements);
        ReleaseDiscarded(inline, condition, statements);
        return (statements.ToImmutable(), flag);
    }

    /// <summary>
    /// A record constructor called on its managed record's type (TRec.Create(…)), or Default(T): a temporary of the
    /// statement's, initialized when the statement starts, before anything else it does, whether its evaluation reaches the
    /// call or not, and so finalized at the statement's end, as dcc64 37.0 begins it (TO-DO-PAS "Native Pascal: A Record
    /// Constructor's Temporary Initialized When Its Statement Starts, as dcc64", its probes); the constructor works on it
    /// and the call's value is it. Its beginning is the statement's (ManagedBeginnings), the setup it leaves here none.
    /// </summary>
    Expr? NewManagedRecord(TypeSymbol type, SyntaxNode at, out ImmutableArray<Stmt> setup)
    {
        setup = [];
        if (NewManagedTemporary(type, at) is not var (temporary, live)) return null;
        var place = new LocalRef(temporary);
        var made = ImmutableArray.CreateBuilder<Stmt>();
        made.Add(new Assign(place, new Default(Lower(type, at))));
        InitializeValue(place, type, at, made);
        made.Add(new Assign(new LocalRef(live), new Const(true, HType.Bool)));
        if (current.ManagedBeginnings is { } beginnings) beginnings.AddRange(made);
        else setup = made.ToImmutable();
        return place;
    }

    /// <summary>
    /// A managed inline variable's value that a record constructor called on the variable's type makes (var R := TRec.Create(…),
    /// var R: TRec := TRec.Create(…)), which works on the variable itself, initialized where it is declared, in no temporary
    /// and with no Assign, as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: A Record Constructor's Temporary Initialized When
    /// Its Statement Starts, as dcc64", its probes); null for any other value.
    /// </summary>
    InvocationExpressionSyntax? ConstructorOfType(ExpressionSyntax value, TypeSymbol type) =>
        value is InvocationExpressionSyntax invocation && SymbolOf(invocation.Expression) is RoutineSymbol { RoutineKind: RoutineKind.Constructor } routine
        && IsTypeQualified(invocation) && RecordOwner(routine) is { } owner && TypeRelations.Root(owner) == TypeRelations.Root(type) ? invocation : null;

    /// <summary>
    /// A value parameter of a managed record: the routine's own copy, as Delphi makes it, a new record initialized and
    /// assigned the argument (Initialize, then Assign) before the routine's locals are initialized, finalized after them; in
    /// the parameter itself where an anonymous method captures it too, whose frame is assigned the copy when it is made, as
    /// dcc64 37.0 copies it twice (Lowerer.Closures.cs' MakeFrame), or a nested routine uses it, whose frame holds its address.
    /// </summary>
    void CopyManagedParameter(ParameterSymbol parameter, SyntaxNode at, ImmutableArray<Stmt>.Builder into, List<Stmt> finalizers)
    {
        Expr place = current.TryGetName(parameter, out var name) ? new ParamRef(name) : ParameterRef(parameter, at);
        var type = Lower(parameter.Type, at);
        var given = new LocalRef(Temporary("given", type));
        into.Add(new Assign(given, place));
        into.Add(new Assign(place, new Default(type)));
        InitializeValue(place, parameter.Type!, at, into);
        AssignValue(place, given, parameter.Type!, at, into);
        into.Add(new Assign(given, new Default(type)));
        FinalizeValue(place, parameter.Type!, at, finalizers);
    }

    /// <summary>
    /// A routine's managed locals initialized at its start; what finalizes them, run in a finally at its end, as dcc64 37.0
    /// finalizes them: its managed records and its locals that hold an object with a table of virtual methods
    /// (HoldsObjectTable; TO-DO-PAS "Native Pascal: Object Locals Finalized in dcc64's Order") in the reverse of their
    /// order, then the frame an anonymous method holds given up (frameRelease, AnonymousFrameRelease), then its other locals
    /// whose release runs code (ReleaseRunsCode) in the reverse of their order, each as a whole (FinalizeParts: a record's
    /// fields from the last, a static array's elements from the first; TO-DO-PAS "Native Pascal: A Local Record's Counted
    /// Fields Released From the Last"). Strings, whose release runs none, the platform releases after them; a local that an
    /// anonymous method captures, which its frame holds, goes with the frame (a managed record begun and ended by the platform
    /// with it, Lowerer.Closures.cs' InFrame), and one only nested routines use, which their frame holds the address of, after
    /// the value parameters the routine copies (NestedRelease), but one holding an object with a table, and a managed record,
    /// which go with the managed records here, as dcc64 37.0 finalizes them. Managed: how many of the
    /// finalizers end the managed records' group, after which the routine releases its kept results (LowerBody).
    /// The managed records are begun in their order, as a local is begun (InitializeValue), inside the routine's try
    /// (LowerBody): where one's Initialize raises, the finally finalizes those begun before it alone, as dcc64 37.0 does
    /// (TO-DO-PAS "Native Pascal: A Local Record's Raising Initialize Ending the Locals Before It, as dcc64", its probes),
    /// by a count of those begun kept after each from the first whose beginning does anything (a record of Finalize alone
    /// before it is begun from the start), which each one's finalizer from there on asks first.
    /// </summary>
    List<Stmt> InitializeLocals(RoutineSymbol routine, SyntaxNode at, ImmutableArray<Stmt>.Builder into, out int managed, Stmt? frameRelease = null)
    {
        var finalizers = new List<Stmt>();
        var released = new List<Stmt>();
        LocalRef? begun = null;
        // A template's count of those begun, made where the arguments of its locals' type parameters are managed records alone
        // (Lowerer.Templates.cs' TemplateLocal), which a closed managed local after them sets where it is begun from.
        bool begunWhere = false;
        int count = 0;
        var valuedLocals = (routine.BodyRoutine.Locals?.Symbols ?? []).OfType<VariableSymbol>()
            .Where(local => local is { VariableKind: VariableKind.Local, IsInline: false, Overlays: null }).Select(local => ValuedParameter(local.Type))
            .OfType<HType>().DistinctBy(valued => valued.ToString()).ToList();
        foreach (var symbol in routine.BodyRoutine.Locals?.Symbols ?? [])
        {
            // An absolute local: what it overlays, neither initialized nor finalized as its type (Lowerer.Absolute.cs).
            if (symbol is VariableSymbol { Overlays: not null }) continue;
            // A template's local of a type parameter of values, by its argument's kind (Lowerer.Templates.cs).
            if (symbol is VariableSymbol { VariableKind: VariableKind.Local, IsInline: false } valuedLocal && ValuedParameter(valuedLocal.Type) is { } valued)
            {
                if (begun is null)
                {
                    begun = new LocalRef(Temporary("begun", HType.I32));
                    var anyHooked = valuedLocals.Select(HookedFact).Aggregate((left, right) => new Binary(BinaryOp.LogicalOr, left, right));
                    into.Add(Where(anyHooked, new Assign(begun, Int(0)) { Span = SpanOf(valuedLocal.Declaration ?? at) }));
                    begunWhere = true;
                }
                TemplateLocal(valuedLocal, valued, begun, count, valuedLocal.Declaration ?? at, into, finalizers, released);
                count++;
                continue;
            }
            // A [Weak] local's place, given up when the routine ends (Lowerer.WeakReferences.cs).
            if (symbol is VariableSymbol { VariableKind: VariableKind.Local } weakLocal && IsUncounted(weakLocal, out bool weak) && weak)
            {
                finalizers.Insert(0, ReleaseWeak(Variable(weakLocal, weakLocal.Declaration ?? at)));
                continue;
            }
            if (symbol is VariableSymbol { VariableKind: VariableKind.Local, IsInline: false, Type: { } counted } local && !IsManaged(counted)
                && ReleaseRunsCode(counted) && !IsUncounted(local, out _) && (CapturedOwner(local) is null || HoldsObjectTable(counted) && OwnPlace(local, at) is not null))
            {
                var localAt = local.Declaration ?? at;
                var release = ImmutableArray.CreateBuilder<Stmt>();
                FinalizeParts(OwnPlace(local, localAt) ?? Variable(local, localAt), counted, localAt, release);
                (HoldsObjectTable(counted) ? finalizers : released).InsertRange(0, release);
                continue;
            }
            if (symbol is not VariableSymbol { VariableKind: VariableKind.Local } variable || !IsManaged(variable.Type)) continue;
            // One an anonymous method captures: its frame's, which the platform begins and ends (Lowerer.Closures.cs' InFrame); one
            // only nested routines use: the routine's own, in its place among the others, as dcc64 37.0 begins and ends it (OwnPlace).
            if (InFrame(variable)) continue;
            var declared = variable.Declaration ?? at;
            var place = OwnPlace(variable, declared) ?? Variable(variable, declared);
            var initialize = ImmutableArray.CreateBuilder<Stmt>();
            InitializeValue(place, variable.Type!, declared, initialize);
            if (initialize.Count > 0 && begun is null)
            {
                begun = new LocalRef(Temporary("begun", HType.I32));
                into.Add(new Assign(begun, Int(0)) { Span = SpanOf(declared) });
            }
            var finalizer = new List<Stmt>();
            FinalizeValue(place, variable.Type!, declared, finalizer);
            // After a template's locals whose count is made only where their arguments are managed records: those before it begun.
            if (begunWhere && begun is not null && (initialize.Count > 0 || finalizer.Count > 0))
            {
                into.Add(new Assign(begun, Int(count)) { Span = SpanOf(declared) });
                begunWhere = false;
            }
            into.AddRange(initialize);
            if (begun is not null && finalizer.Count > 0)
            {
                into.Add(new Assign(begun, Int(count + 1)) { Span = SpanOf(declared) });
                finalizer = [new If(new Binary(BinaryOp.Gt, begun, Int(count)), new H.Block([.. finalizer]), null)];
            }
            count++;
            finalizers.InsertRange(0, finalizer);
        }
        managed = finalizers.Count;
        if (frameRelease is not null) finalizers.Add(frameRelease);
        finalizers.AddRange(released);
        return finalizers;
    }

    /// <summary>
    /// Where the routine's frame holds a variable an anonymous method captures (Lowerer.Closures.cs): the frame's local made
    /// nil, which InitializeLocals puts after the managed records' group and before the other locals, as dcc64 37.0 gives up
    /// its frame there, so that its captured variables are released when the last delegate holding it goes, a local one in
    /// its place among the locals; null where it has no such frame. A frame only nested routines use holds the addresses of
    /// the variables and parameters they use, which the routine finalizes itself where it owns them (NestedRelease), and
    /// the copies of Result and Self. Nor where the frame holds the function's Result, which a nested
    /// routine uses (ResultRef) and the function returns after its locals: dcc64 keeps a Result on the stack; but where it
    /// holds a managed Result's address, the storage the caller gave (Lowerer.Closures.cs' CapturedByAddress).
    /// </summary>
    Stmt? AnonymousFrameRelease()
    {
        if (current.FrameLocal is not { } frame || current.Owner is not { } owner || current.Closures is not { } closures
            || owner.CapturedResult is { } result && !CapturedByAddress(result, closures)
            || !owner.Fields.Keys.Any(key => key is Symbol variable && closures.AnonymousCaptures.Contains(variable)))
            return null;
        var type = current.Locals.First(local => local.Name == frame).Type;
        return new Assign(new LocalRef(frame), new Default(type));
    }

    /// <summary>
    /// The value parameters a routine copies finalized after its locals, the last first, as dcc64 37.0 finalizes them (TO-DO-PAS
    /// "Native Pascal: Value Parameters Finalized in dcc64's Order"): a managed record's copy and a value open array's of
    /// managed records (copies, CopyManagedParameter, Lowerer.OpenArrays.cs' CopyManagedOpenArray),
    /// a record's, an old-style object's, a static array's or a variant's that the routine names, each as a whole
    /// (FinalizeParts: a record's fields from the last, a static array's elements from the first), and a value open array's
    /// copy (CopyOpenArray), its elements from the first, where its release runs code (ReleaseRunsCode). dcc64 copies none
    /// the routine never names, nor one declared [Ref] (Lowerer.ConstReferences.cs). A parameter an anonymous method or a
    /// nested routine captures goes with its frame (AnonymousFrameRelease). The platform then releases the parameters it
    /// owns, an interface, a dynamic array or an anonymous method the routine names, the first first, as dcc64 releases them.
    /// </summary>
    List<Stmt> CopiedParametersRelease(RoutineSymbol routine, SyntaxNode at, Dictionary<ParameterSymbol, List<Stmt>> copies)
    {
        var statements = new List<Stmt>();
        var parameters = routine.BodyRoutine.Parameters;
        for (int i = parameters.Count - 1; i >= 0; i--)
        {
            var parameter = parameters[i];
            if (copies.TryGetValue(parameter, out var copy))
            {
                // A managed record's copy only nested routines use: after the others, with what they use (NestedRelease).
                if (OwnPlace(parameter, at) is null || !IsManaged(parameter.Type)) statements.AddRange(copy);
                continue;
            }
            if (parameter.Modifier != ParameterModifier.Value || parameter.Type is not { } type || referencedParameters.Contains(parameter)) continue;
            // A value open array's copy is the routine's own, a nested routine's frame holding only its address.
            if (IsOpenArray(type))
            {
                if (current.OpenArrayCopies.TryGetValue(parameter, out var copied) && TypeRelations.Root(type).ElementType is { } element && ReleaseRunsCode(element))
                    statements.Add(new Assign(new LocalRef(copied.Copy), new Default(copied.Type)) { Span = SpanOf(at) });
                continue;
            }
            // A parameter only nested routines use is finalized by NestedRelease; one an anonymous method captures is copied
            // into its frame, and the routine itself holds its own copy only where it is called, not in its expanded copy
            // (Lowerer.InlineCalls.cs' ExpandedHere).
            bool captured = CapturedOwner(parameter) is not null;
            if (captured && (current.Closures is not { } closures || CapturedByAddress(parameter, closures) || ExpandedHere(routine))) continue;
            // A variant the function that an inline routine's expanded calls call reads in place: not its own copy (Lowerer.InlineCalls.cs).
            if (TypeRelations.Root(type).TypeKind is not (TypeKind.Record or TypeKind.Array or TypeKind.Variant) || IsManaged(type) || !ReleaseRunsCode(type)
                || !NamesParameter(at, parameter) || ExpandedBorrows(routine, i) && ExpandedHere(routine))
                continue;
            var place = captured && current.TryGetName(parameter, out var paramName) ? new ParamRef(paramName) : ParameterRef(parameter, at);
            var release = ImmutableArray.CreateBuilder<Stmt>();
            FinalizeParts(place, type, at, release);
            statements.AddRange(release);
        }
        return statements;
    }

    /// <summary>
    /// The variables a routine declares that only routines nested in it use, which their frame holds the addresses of
    /// (Lowerer.Closures.cs' CapturedByAddress), finalized after the value parameters it copies, in the reverse of the order
    /// dcc64 37.0 first names them as it compiles the nested routines (NestedUses), as dcc64 finalizes them (TO-DO-PAS "Native
    /// Pascal: A Parameter a Nested Routine Uses Beside an Anonymous Method's Frame"): a local whose release runs code (not one
    /// holding an object with a table, which InitializeLocals finalizes with the managed records) and a value parameter the
    /// routine copies (a record, an old-style object, a static array, a variant), each as a whole (FinalizeParts), in its own
    /// place (OwnPlace), since the routine may have given up its frame already (AnonymousFrameRelease). A managed record's
    /// value parameter the routine copies is among them, as dcc64 37.0 finalizes it, a managed local not, which InitializeLocals
    /// finalizes with the managed records (TO-DO-PAS "Native Pascal: A Custom Managed Record Captured by an Anonymous Method or
    /// Used by a Nested Routine, as dcc64"). Those it holds
    /// (HeldType) the platform releases after them, among the other parameters it holds; strings too.
    /// </summary>
    List<Stmt> NestedRelease(SyntaxNode at)
    {
        var statements = new List<Stmt>();
        if (current.Owner is not { } owner || current.Closures is not { } closures) return statements;
        var uses = NestedUses(owner, closures);
        for (int i = uses.Count - 1; i >= 0; i--)
        {
            var type = uses[i] switch
            {
                VariableSymbol { VariableKind: VariableKind.Local, Type: { } local } when !HoldsObjectTable(local) && !IsManaged(local) => local,
                ParameterSymbol { Modifier: ParameterModifier.Value, Type: { } copied } when !HeldType(copied) => copied,
                _ => null,
            };
            if (type is null || !IsManaged(type) && !ReleaseRunsCode(type) || OwnPlace(uses[i], at) is not { } place) continue;
            var release = ImmutableArray.CreateBuilder<Stmt>();
            FinalizeParts(place, type, at, release);
            statements.AddRange(release);
        }
        return statements;
    }

    readonly Dictionary<TypeSymbol, bool> releaseRunsCode = [];

    /// <summary>
    /// Whether releasing a value of a type may run code: an interface's (its object's destructor), a variant's, an anonymous
    /// method's (what it captured), a dynamic array's of such values or of managed records, a record's or a static array's
    /// holding one; not a string's.
    /// </summary>
    bool ReleaseRunsCode(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (releaseRunsCode.TryGetValue(root, out var known)) return known;
        releaseRunsCode[root] = false;
        bool result = root.TypeKind switch
        {
            TypeKind.Interface or TypeKind.Variant => true,
            TypeKind.Procedural => root.IsReference,
            TypeKind.DynamicArray => root.ElementType is { } element && (IsManaged(element) || ReleaseRunsCode(element)),
            TypeKind.Record => root.Fields.Any(field => field.Type is { } fieldType && ReleaseRunsCode(fieldType)),
            TypeKind.Array => Shape(root).Element is { } element && ReleaseRunsCode(element),
            _ => false,
        };
        return releaseRunsCode[root] = result;
    }

    /// <summary>
    /// The global variables of managed records (or of records or static arrays holding one) that a unit declares, made whether
    /// any code names them or not, so that its unit initializes and finalizes each with the others, in the order they are
    /// declared, as dcc64 37.0 does with every one of them, its interface's and its implementation's, the program's too, and
    /// runs their types' class constructors (TO-DO-PAS "Native Pascal: A Global of a Custom Managed Record the Program Never
    /// Names, as dcc64"; tests\PascalExecution' UnnamedManagedGlobals). Of each unit compiled from its source and the program
    /// (Lower), and of a unit lowered for its .nlib (LowerUnit); not one declared absolute, which is the variable it overlays.
    /// </summary>
    void MakeManagedGlobals(UnitSymbol unit, SyntaxNode at)
    {
        foreach (var symbol in unit.Interface.Symbols.Concat(unit.Implementation.Symbols))
            if (symbol is VariableSymbol { VariableKind: VariableKind.Global, Type: { } type, Overlays: null, AbsoluteOf: null } variable && IsManaged(type))
                GlobalOf(variable, type, InitialValue(variable), variable.Declaration ?? at);
    }

    /// <summary>
    /// The managed globals named since the last call: each one's Initialize and Finalize lowered, which its unit runs in its
    /// place (UnitGlobalsInitialization, UnitGlobalsFinalization). A variable given a value (an old-style object's holding a
    /// managed record, VO: TOb = (S: 'a'; R: (V: 4))), which $init has set, is initialized over it as dcc64 37.0 initializes it:
    /// its counted parts made nil and its managed records' Initialize given what they hold (InitializeParts: S '', R.V's
    /// Initialize reading 4), its other fields kept (TO-DO-PAS "Native Pascal: What dcc64 Compiles of a Custom Managed Record's
    /// Declarations, Compiled", its probes).
    /// </summary>
    void InitializeGlobals()
    {
        for (; managedInitialized < managedGlobals.Count; managedInitialized++)
        {
            var (global, type, symbol) = managedGlobals[managedInitialized];
            current = globalsInitContext ??= new FunctionContext(null);
            var initialize = ImmutableArray.CreateBuilder<Stmt>();
            if (InitialSyntax(symbol) is not null) InitializeParts(new GlobalRef(global), type, type.Declaration ?? compilation.MainUnit!.Syntax!, initialize);
            else InitializeValue(new GlobalRef(global), type, type.Declaration, initialize);
            current = finalContext ??= new FunctionContext(null);
            var finalize = ImmutableArray.CreateBuilder<Stmt>();
            FinalizeParts(new GlobalRef(global), type, type.Declaration ?? compilation.MainUnit!.Syntax!, finalize);
            managedGlobalCode[global] = (initialize.ToImmutable(), finalize.ToImmutable());
        }
    }

    /// <summary>
    /// Where a global is declared, the order its unit initializes and finalizes it in: its declaration's place, then its
    /// place among the declaration's names (<c>C, D: T</c>).
    /// </summary>
    static (int Position, int Index) DeclarationOrder(Symbol symbol)
    {
        int index = 0;
        if (symbol.Declaration is VarDeclarationSyntax declaration)
            foreach (var name in declaration.Names)
            {
                if (string.Equals(name.Identifier.ValueText, symbol.Name, StringComparison.OrdinalIgnoreCase)) break;
                index++;
            }
        return (symbol.Declaration?.FirstToken()?.Position ?? int.MaxValue, index);
    }

    /// <summary>
    /// A unit's managed globals' Initialize, in the order they are declared, as dcc64 37.0 runs them while the unit is
    /// initialized: after its class constructors, before its initialization section (the program's after every unit's
    /// initialization, before its block; TO-DO-PAS "Native Pascal: Managed Global Records Finalized in Declaration Order").
    /// </summary>
    List<Stmt> UnitGlobalsInitialization(UnitSymbol unit) =>
        [.. managedGlobals.Where(global => global.Symbol.Unit == unit).OrderBy(global => DeclarationOrder(global.Symbol))
            .SelectMany(global => managedGlobalCode[global.Global].Initialize)];

    /// <summary>
    /// A unit's global variables finalized, as dcc64 37.0 finalizes them while the unit is finalized, after its finalization
    /// section and before its class destructors (the program's first of all; TO-DO-PAS "Native Pascal: Managed Global
    /// Records Finalized in Declaration Order"): in the order they are declared, each as a whole (FinalizeParts), a managed
    /// record's Finalize, its fields from the last, a static array's elements from the first, each string, dynamic array,
    /// interface, variant or procedural value made nil in its place, which releases what it holds. A unit given as a .nlib
    /// finalizes its own, in its code's finalizer (Lowerer.Libraries.cs). The System unit's are not finalized: its output is
    /// written after them.
    /// </summary>
    List<Stmt> UnitGlobalsFinalization(UnitSymbol unit)
    {
        var statements = new List<Stmt>();
        if (unit == compilation.System || unit.Library is not null || (unitMode && unit != compilation.MainUnit)) return statements;
        current = finalContext ??= new FunctionContext(null);
        foreach (var (symbol, name) in globalNames.Where(pair => pair.Key is VariableSymbol && pair.Key.Unit == unit).OrderBy(pair => DeclarationOrder(pair.Key)))
        {
            if (managedGlobalCode.TryGetValue(name, out var code)) statements.AddRange(code.Finalize);
            // Not a [Weak] or [Unsafe] one, a TObject slot (Lowerer.WeakReferences.cs), which is not counted, nor a thread variable
            // holding a managed record, which dcc64 37.0 does not finalize (InitializeGlobals).
            else if (symbol is VariableSymbol { Type: { } type } && NeedsFinalization(type) && !IsUncounted(symbol, out _)
                && !(symbol is VariableSymbol { VariableKind: VariableKind.ThreadVar } && IsManaged(type)))
            {
                var finalize = ImmutableArray.CreateBuilder<Stmt>();
                FinalizeParts(new GlobalRef(name), type, symbol.Declaration ?? compilation.MainUnit!.Syntax!, finalize);
                statements.AddRange(finalize);
            }
        }
        // The frame of its block's or its initialization section's anonymous methods that holds its inline variables, after its
        // globals, as dcc64 37.0 releases it (Lowerer.Closures.cs' MakeFrame).
        foreach (var (frameUnit, frame, frameType) in blockFrames)
            if (frameUnit == unit) statements.Add(new Assign(new GlobalRef(frame), new Default(frameType)));
        return statements;
    }

    /// <summary>
    /// Whether a value of a type holds what the platform counts: a string, a dynamic array, an interface, a delegate, a struct with
    /// one, a template's by its fields at its type arguments (Lowerer.RecordTemplates.cs' StructFields), each instance seen once.
    /// </summary>
    bool HoldsCounted(HType type, HashSet<string> seen) => type switch
    {
        StringType or ArrayType or InterfaceType or DelegateType => true,
        StructType structType => seen.Add(structType.ToString()) && StructFields(structType).Any(field => HoldsCounted(field.Type, seen)),
        _ => false,
    };
}
