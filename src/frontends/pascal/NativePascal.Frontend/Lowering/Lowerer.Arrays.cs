// Dynamic arrays (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets"): Delphi's dynamic array is HNIR's counted array, nil
// its null, indexed from 0. Assignment shares the array, as Delphi's does; Length is 0 for nil and High one less; [A, B, C]
// where a dynamic array is expected makes one. SetLength, Copy, Delete, Insert and + are functions the lowering builds
// once, each a template of the element type ($SetLength<T> and the others; Documents/architecture/generics-v1-draft.md,
// sections 12.6 and 12.11, item 3), which every call names with its element type and the platform's specialization makes
// for it, each working as dcc64 37.0's does (TO-DO-PAS "Native Pascal: A Dynamic Array of Managed Records Grown, Copied or
// Joined as dcc64"): SetLength's result is never shared, as Delphi's is unique, and elements past the old length are their
// type's zero; + into a variable, Insert and Delete change an array that nothing else holds in place.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    readonly HashSet<string> arrayHelpers = new(StringComparer.Ordinal);

    /// <summary>
    /// An array's length, 0 for nil: a plain place read at each use, as a string's (OnceOrRead), so that a field's array is
    /// measured where it is rather than kept in a temporary, a retain and a release at each Length (TO-DO-PAS "Native Pascal:
    /// System.RegularExpressions' Backtracking Speed": the engine's Push measured its stack so at each backtrack); any other
    /// array as ArrayReadAlone reads it.
    /// </summary>
    Expr ArrayLengthOf(Expr array, HType type) =>
        ArrayReadAlone(array, type, value => new Conditional(new Binary(BinaryOp.Eq, value, NullConstant), Int(0), new ArrayLength(value)));

    /// <summary>
    /// A dynamic array used more than once by uses that keep none of it (its length, its test for nil, its first element's
    /// address): a plain place read again at each use (OnceOrRead); any other place (an element of an array of arrays, P^,
    /// a field of an element) its reference's bits read once where it is and the array read through them at each use, as
    /// CountedElement reads an indexed array, so that no temporary keeps the array after the expression, as dcc64 37.0
    /// keeps none (TO-DO-PAS "Native Pascal: An Element of an Array of Arrays Read by Length Kept No Longer Than dcc64 Keeps
    /// It"), a place reached after statements (a field of the object a call gives) too, those run first; another value (a
    /// call's result) kept once, as dcc64 keeps it until the routine ends.
    /// </summary>
    Expr ArrayReadAlone(Expr array, HType type, Func<Expr, Expr> use)
    {
        if (array is Sequence { Value: var last } reached && IsHnirPlace(last)) return new Sequence(reached.Statements, ArrayReadAlone(last, type, use));
        if (IsPlainPlace(array) || !IsHnirPlace(array)) return OnceOrRead(array, type, use);
        var (read, alone) = ArrayBits(array, type);
        return new Sequence([read], use(alone));
    }

    /// <summary>
    /// A dynamic array's place read once where it is, its reference's bits into a temporary of the routine's, and the array
    /// seen through them, which the lifetime lowering neither retains nor releases, as a place's own read and its element's
    /// address would be retained for the expression (ArrayReadAlone, Lowerer.OpenArrays.cs' OpenArgument).
    /// </summary>
    (Stmt Read, Expr Array) ArrayBits(Expr place, HType type)
    {
        var nuintType = HType.Primitive(PrimitiveKind.NUInt);
        var bits = new LocalRef(Temporary("bits", nuintType));
        return (new Assign(bits, new Deref(new H.Convert(new AddressOf(place), new PointerType(nuintType)))),
            new Deref(new H.Convert(new AddressOf(bits), new PointerType(type))));
    }

    /// <summary>[A, B, C] as a new dynamic array of the elements converted to its element type; nil for []; with a range, RangedArray's.</summary>
    Expr ArrayOf(SetConstructorSyntax list, TypeSymbol? arrayType)
    {
        if (list.Elements.Any(element => element is RangeExpressionSyntax))
            return Lower(arrayType, list) is ArrayType array && arrayType is not null && TypeRelations.Root(arrayType).ElementType is { } element
                ? RangedArray(list, element, array)
                : Refused(list, "this array constructor");
        return ArrayOf([.. list.Elements], arrayType, list);
    }

    /// <summary>
    /// [A, B..C, D] as a new array of its elements converted to the element type, a range's each value from its low bound to
    /// its high one (none where the high is below the low), as Delphi makes it (TO-DO-PAS "Native Pascal: The Refusal
    /// Table's Small Constructs"): the elements and the bounds evaluated once each, in order, then the array of their count
    /// made, an element stored in its place, a range's values by System's _RangeFill (a sequence holds no loop).
    /// </summary>
    Expr RangedArray(SetConstructorSyntax list, TypeSymbol element, ArrayType array)
    {
        if (!TypeRelations.Root(element).IsOrdinal || TypeRelations.Root(element).Size is not > 0)
            return Refused(list, "a range in an array constructor of this element type");
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var parts = new List<(LocalRef Value, LocalRef? High)>();
        Expr count = new Const(0L, HType.I64);
        foreach (var item in list.Elements)
        {
            if (item is RangeExpressionSyntax range)
            {
                var low = new LocalRef(Temporary("low", HType.I64));
                var high = new LocalRef(Temporary("high", HType.I64));
                var bound = Lower(element, range);
                statements.Add(new Assign(low, Coerce(LowerTo(range.Low, element), bound, HType.I64, range.Low)) { Span = SpanOf(range.Low) });
                statements.Add(new Assign(high, Coerce(LowerTo(range.High, element), bound, HType.I64, range.High)) { Span = SpanOf(range.High) });
                count = new Binary(BinaryOp.Add, count, new Conditional(new Binary(BinaryOp.Ge, high, low),
                    new Binary(BinaryOp.Add, new Binary(BinaryOp.Sub, high, low), new Const(1L, HType.I64)), new Const(0L, HType.I64)));
                parts.Add((low, high));
            }
            else
            {
                var value = new LocalRef(Temporary("element", array.Value));
                statements.Add(new Assign(value, LowerTo(item, element)) { Span = SpanOf(item) });
                count = new Binary(BinaryOp.Add, count, new Const(1L, HType.I64));
                parts.Add((value, null));
            }
        }
        var made = new LocalRef(StatementArray("array", array));
        var index = new LocalRef(Temporary("index", HType.I32));
        statements.Add(new Assign(made, new NewArray(array.Element, Coerce(count, HType.I64, HType.I32, list))));
        statements.Add(new Assign(index, Int(0)));
        var size = Int(TypeRelations.Root(element).Size ?? 0);
        foreach (var (value, high) in parts)
        {
            if (high is null)
            {
                statements.Add(new Assign(new ArrayElement(made, index), value));
                statements.Add(new Assign(index, new Binary(BinaryOp.Add, index, Int(1))));
            }
            else
                statements.Add(new Assign(index, new H.Call(SystemFunction("_RangeFill"),
                    [Coerce(made, array, new PointerType(HType.U8), list), size, index, value, high])));
        }
        return new Sequence(statements.ToImmutable(), made);
    }

    /// <summary>
    /// Elements as a new dynamic array of them converted to its element type, nil for none: [A, B, C] given to a dynamic
    /// array, and a dynamic array type's Create(A, B, C).
    /// </summary>
    Expr ArrayOf(IReadOnlyList<ExpressionSyntax> elements, TypeSymbol? arrayType, SyntaxNode at)
    {
        var lowered = Lower(arrayType, at);
        if (lowered is not ArrayType array || arrayType is null) return Refused(at, "this array constructor");
        // None: nil, as a value of the array's type, which Length and the comparisons take.
        if (elements.Count == 0)
        {
            var none = Temporary("array", array);
            return new Sequence([new Assign(new LocalRef(none), NullConstant)], new LocalRef(none));
        }
        var element = TypeRelations.Root(arrayType).ElementType;
        var made = StatementArray("array", array);
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        FillArray(new LocalRef(made), array.Element, element, elements, statements);
        return new Sequence(statements.ToImmutable(), new LocalRef(made));
    }

    /// <summary>
    /// A join of bracketed lists given to a dynamic array ([1, 2] + [2, 3], Binder.BindJoinedElements): one new array of all
    /// their elements, one list's after another's, as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: Two Bracketed Lists
    /// Joined Into a Dynamic Array"); nil for none.
    /// </summary>
    Expr JoinedListsArray(ExpressionSyntax join, TypeSymbol? arrayType) =>
        ArrayOf([.. Binder.JoinedLists(join).SelectMany(list => list.Elements)], arrayType, join);

    /// <summary>
    /// Concat of dynamic arrays, as + of them is (ArrayJoinOf): its arguments' operands joined in one (JoinedArrayOperands),
    /// each converted to the joined type (TO-DO-PAS "Native Pascal: Concat of Dynamic Arrays").
    /// </summary>
    Expr ArrayConcat(IReadOnlyList<ArgumentSyntax> arguments, TypeSymbol joined, SyntaxNode call)
    {
        var operands = new List<ExpressionSyntax>();
        foreach (var argument in arguments) JoinedArrayOperands(argument.Expression, operands);
        return ArrayJoinOf(operands, joined, call);
    }

    /// <summary>
    /// A join of dynamic arrays' operands, each converted to the joined type (a bracketed list made one), as dcc64 37.0
    /// joins them where no variable takes it (TO-DO-PAS "Native Pascal: Concat of Dynamic Arrays", "Native Pascal: A Dynamic
    /// Array Joined With an Empty One Returned Itself"; the execution tests ConcatArrays and EmptyArrayJoins): one operand is
    /// itself, the array it holds; of two, the other where one is empty (A + E is A itself), else a new array of both
    /// ($Concat&lt;T&gt;, ConcatTemplate); of more, a new array of all their elements ($Join&lt;T&gt; of the operands' arrays,
    /// JoinTemplate), whatever is empty; nil for no element. An assignment of a join to a variable joins into the variable
    /// (ArrayJoinAssigned).
    /// </summary>
    Expr ArrayJoinOf(List<ExpressionSyntax> operands, TypeSymbol joined, SyntaxNode at)
    {
        var type = (ArrayType)Lower(joined, at);
        if (operands.Count == 1) return LowerTo(operands[0], joined);
        if (operands.Count == 2) return TemplateCall(ConcatTemplate(), type.Element, [LowerTo(operands[0], joined), LowerTo(operands[1], joined)]);
        return TemplateCall(JoinTemplate(), type.Element, [JoinedParts(operands, joined, type)]);
    }

    /// <summary>The arrays of a join's operands, each converted to the joined type, as an array of them that the statement releases.</summary>
    Expr JoinedParts(IReadOnlyList<ExpressionSyntax> operands, TypeSymbol joined, ArrayType type)
    {
        var parts = new LocalRef(StatementArray("parts", new ArrayType(type)));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        statements.Add(new Assign(parts, new NewArray(type, Int(operands.Count))));
        for (int i = 0; i < operands.Count; i++)
            statements.Add(new Assign(new ArrayElement(parts, Int(i)), LowerTo(operands[i], joined)) { Span = SpanOf(operands[i]) });
        return new Sequence(statements.ToImmutable(), parts);
    }

    /// <summary>
    /// A join of dynamic arrays (+ of them, Concat) assigned to a variable, joined into it as dcc64 37.0 joins into its
    /// destination (TO-DO-PAS "Native Pascal: A Dynamic Array of Managed Records Grown, Copied or Joined as dcc64"; the
    /// execution test ManagedRecordHooks): V := V + B appends B's elements to V ($Append&lt;T&gt;: V's array grown as SetLength
    /// grows it, in place where nothing else holds it, then B's elements assigned); V := A + B of another first operand gives
    /// V A's array, its old one released first, then appends ($ConcatTo&lt;T&gt;), or, where V holds B's array, a new array
    /// of both; of three operands or more, V's array grown and the others' elements assigned where V is the first and no other
    /// holds its array, else a new array of all ($JoinAll&lt;T&gt;). Null for any other assignment, and for a target that is a
    /// property, which takes the joined value (ArrayJoinOf).
    /// </summary>
    Stmt? ArrayJoinAssigned(AssignmentStatementSyntax assignment)
    {
        var value = WithoutParentheses(assignment.Value);
        if (TargetType(assignment.Target) is not { } targetType || TypeRelations.Root(targetType).TypeKind != TypeKind.DynamicArray
            || TypeOf(value) is not { } joined || TypeRelations.Root(joined).TypeKind != TypeKind.DynamicArray)
            return null;
        bool join = value is BinaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken, SecondOperatorToken: null } plus && !Binder.IsListJoin(plus) && OperatorAt(plus) is null
            || value is InvocationExpressionSyntax { Arguments.Arguments.Count: > 1 } call && SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Concat };
        if (!join || Lower(targetType, assignment) is not ArrayType type || Lower(joined, value) is not ArrayType joinedType || !type.Equals(joinedType)) return null;
        var operands = new List<ExpressionSyntax>();
        JoinedArrayOperands(value, operands);
        if (operands.Count < 2) return null;
        var place = Target(assignment.Target);
        bool first = SamePlace(operands[0], assignment.Target);
        H.Call joining;
        if (operands.Count == 2 && first)
        {
            bool self = SamePlace(operands[1], assignment.Target);
            joining = TemplateCall(AppendTemplate(), type.Element, [place, self ? NullConstant : LowerTo(operands[1], joined), new Const(self, HType.Bool)]);
        }
        else if (operands.Count == 2)
            joining = TemplateCall(ConcatToTemplate(), type.Element, [place, LowerTo(operands[0], joined), LowerTo(operands[1], joined)]);
        else
            joining = TemplateCall(JoinAllTemplate(), type.Element, [place, JoinedParts(first ? operands.GetRange(1, operands.Count - 1) : operands, joined, type),
                new Const(first, HType.Bool)]);
        return new ExprStmt(joining) { Span = SpanOf(assignment) };
    }

    /// <summary>
    /// The operands dcc64 37.0 joins in one join of dynamic arrays (ArrayJoinOf), as its probes show: + of dynamic arrays
    /// and Concat of them, in parentheses too, each of their operands and arguments in turn ((A + E) + E, A + (E + E) and
    /// Concat(A, E) + E three, E + Concat(A) two); a join of bracketed lists alone one ([] + [] + A two, Binder.IsListJoin);
    /// any other expression one (Pass(A) + E, TInts(A) + E).
    /// </summary>
    void JoinedArrayOperands(ExpressionSyntax expression, List<ExpressionSyntax> into)
    {
        var inner = WithoutParentheses(expression);
        bool joinsArrays = TypeOf(inner) is { } type && TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray;
        if (joinsArrays && inner is BinaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken, SecondOperatorToken: null } plus && !Binder.IsListJoin(plus))
        {
            JoinedArrayOperands(plus.Left, into);
            JoinedArrayOperands(plus.Right, into);
        }
        else if (joinsArrays && inner is InvocationExpressionSyntax { Arguments.Arguments.Count: > 0 } call
            && SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Concat })
            foreach (var argument in call.Arguments.Arguments) JoinedArrayOperands(argument.Expression, into);
        else into.Add(expression);
    }

    /// <summary>
    /// The System routines of dynamic arrays: Length, High, Low, Copy; SetLength, Delete, Insert as calls. SetLength of an
    /// array whose innermost element is a static array that begins its elements as a run of its innermost ones (ElementRun)
    /// calls $SetLengthRun&lt;T,U&gt; or $SetLengthKRun&lt;T,U&gt;, their count to an element its last argument.
    /// </summary>
    Expr? ArrayIntrinsic(Intrinsic intrinsic, SyntaxNode call, IReadOnlyList<ArgumentSyntax> arguments)
    {
        var first = arguments[0].Expression;
        var type = (ArrayType)Lower(TypeOf(first), first);
        Expr Integer(int index, int fallback) => index < arguments.Count ? LowerTo(arguments[index].Expression, IntegerType) : Int(fallback);
        HType ResultType() => Lower(TypeOf((ExpressionSyntax)call), call);
        switch (intrinsic)
        {
            case Intrinsic.Length:
                return Coerce(ArrayLengthOf(LowerExpression(first), type), HType.I32, ResultType(), call);
            case Intrinsic.High:
                return Coerce(new Binary(BinaryOp.Sub, ArrayLengthOf(LowerExpression(first), type), Int(1)), HType.I32, ResultType(), call);
            case Intrinsic.Low:
                return ConstantValue(0L, ResultType(), call);
            case Intrinsic.Copy:
                return TemplateCall(CopyTemplate(), type.Element, [LowerExpression(first), Integer(1, 0), Integer(2, int.MaxValue)]);
            case Intrinsic.SetLength when arguments.Count == 2:
            {
                if (ElementRun(TypeOf(first) is { } arrayType ? TypeRelations.Root(arrayType).ElementType : null, call) is var (inner, count))
                    return TemplateCall(SetLengthRunTemplate(), [type.Element, inner], [Place(first), Integer(1, 0), Int(count)]);
                return TemplateCall(SetLengthTemplate(), type.Element, [Place(first), Integer(1, 0)]);
            }
            case Intrinsic.SetLength:
            {
                // Of several dimensions, an array of arrays (SetLengthsTemplate), its innermost element the type argument.
                int dimensions = arguments.Count - 1;
                ArrayType? level = type;
                var element = TypeOf(first) is { } arrayType ? TypeRelations.Root(arrayType).ElementType : null;
                for (int d = 1; d < dimensions && level is not null; d++)
                {
                    level = level.Element as ArrayType;
                    element = element is null ? null : TypeRelations.Root(element).ElementType;
                }
                if (level is null) return Refused(call, "SetLength of more dimensions than the array has");
                var lengths = ImmutableArray.CreateBuilder<Expr>();
                lengths.Add(Place(first));
                for (int d = 1; d <= dimensions; d++) lengths.Add(Integer(d, 0));
                if (ElementRun(element, call) is var (inner, count))
                {
                    lengths.Add(Int(count));
                    return TemplateCall(SetLengthsTemplate(dimensions, run: true), [level.Element, inner], lengths.ToImmutable());
                }
                return TemplateCall(SetLengthsTemplate(dimensions), level.Element, lengths.ToImmutable());
            }
            case Intrinsic.Delete:
                return TemplateCall(DeleteTemplate(), type.Element, [Place(first), Integer(1, 0), Integer(2, 0)]);
            default:
                return null;
        }
    }

    /// <summary>
    /// Insert(V, A, I), as dcc64 37.0 inserts (TO-DO-PAS "Native Pascal: A Dynamic Array of Managed Records Grown, Copied or
    /// Joined as dcc64"): V an array of A's type (a bracketed list made one), its elements put into A ($Insert&lt;T&gt;; V
    /// A itself, Insert(A, A, I), named so, its array not passed beside it), or an element of it, put itself
    /// ($InsertOne&lt;T&gt;), A grown as SetLength grows it and its elements from I moved by assignment. An element as the binder
    /// takes it (IsInsertedElement): an array of an array of arrays, a bracketed list of the element array's elements
    /// (TO-DO-PAS "Native Pascal: Insert of One Array Into an Array of Arrays").
    /// </summary>
    Expr ArrayInsert(IReadOnlyList<ArgumentSyntax> arguments)
    {
        var target = arguments[1].Expression;
        var arrayType = TypeOf(target);
        var type = (ArrayType)Lower(arrayType, target);
        var value = arguments[0].Expression;
        var index = arguments.Count > 2 ? LowerTo(arguments[2].Expression, IntegerType) : Int(0);
        if (!compilation.IsInsertedElement(value) && (value is SetConstructorSyntax || Lower(TypeOf(value), value) is ArrayType))
        {
            bool self = SamePlace(value, target);
            return TemplateCall(InsertTemplate(), type.Element, [self ? NullConstant : LowerTo(value, arrayType), Place(target), index, new Const(self, HType.Bool)]);
        }
        return TemplateCall(InsertOneTemplate(), type.Element, [LowerTo(value, TypeRelations.Root(arrayType!).ElementType), Place(target), index]);
    }

    /// <summary>A[I] of a dynamic array, A[I, J] as A[I][J], checked under {$R+} only, as dcc64 37.0's (CountedElement).</summary>
    Expr ArrayIndex(IndexExpressionSyntax index)
    {
        Expr indexed = LowerExpression(index.Expression);
        var type = TypeOf(index.Expression);
        foreach (var position in index.Indexes)
        {
            var root = type is null ? null : TypeRelations.Root(type);
            if (root is not { TypeKind: TypeKind.DynamicArray } || Lower(type, position) is not ArrayType array) return Refused(position, "this index");
            indexed = CountedElement(indexed, array, Coerce(LowerExpression(position), TypeOf(position), HType.I32, position), array.Value, 0, index);
            type = root.ElementType;
        }
        return indexed;
    }

    string Helper(string kind, HType element, Func<string, Function> build)
    {
        var name = "$" + kind + "<" + element + ">";
        if (arrayHelpers.Add(name)) functions.Add(build(name));
        return name;
    }

    static Expr Add(Expr left, Expr right) => new Binary(BinaryOp.Add, left, right);

    static Expr Sub(Expr left, Expr right) => new Binary(BinaryOp.Sub, left, right);

    static Expr LengthOf(Expr array) => new Conditional(new Binary(BinaryOp.Eq, array, NullConstant), Int(0), new ArrayLength(array));

    // ----- The helpers as templates (Documents/architecture/generics-v1-draft.md, sections 12.6 and 12.11, item 3) -----

    /// <summary>The type parameter of the helpers' templates: the arrays' element type.</summary>
    static readonly TypeParameterType ElementParameter = new("T");

    /// <summary>Whether the module names a template's specialization: a call of a helper's (generics.templates; WithLanguageCapabilities).</summary>
    bool usesTemplates;

    /// <summary>The second type parameter of a template of a static array's elements: their innermost element type (SetLengthRunTemplate).</summary>
    static readonly TypeParameterType InnerParameter = new("U");

    /// <summary>A call of a helper's template for an element type, its type argument, of which the specialization makes the function.</summary>
    H.Call TemplateCall(string template, HType element, ImmutableArray<Expr> arguments) => TemplateCall(template, [element], arguments);

    /// <summary>A call of a helper's template for its type arguments (an element type, and a static array's innermost one), of which the specialization makes the function.</summary>
    H.Call TemplateCall(string template, ImmutableArray<HType> typeArguments, ImmutableArray<Expr> arguments)
    {
        usesTemplates = true;
        return new H.Call(template, arguments) { TypeArguments = typeArguments };
    }

    /// <summary>
    /// A helper of dynamic arrays as a template: one generic function of the element type, T (`$SetLength<T>`, `$Copy<T>` and
    /// the others), made once, which every call names with its element type as its type argument (TemplateCall), from every
    /// module, so that the platform's specialization makes `$SetLength<T>[i32]` where the lowering made `$SetLength<i32>`. Its
    /// body is HNIR's array operations over T[]; an element it adds is begun by ValueHook(Initialize) under TypeFact(Initializes)
    /// (BeginElements), one it keeps or joins put by ValueHook(Assign) (AssignElements), which the specialization makes
    /// nothing and an assignment for an element whose struct names no value hook. With <paramref name="inner"/>, a template of
    /// two type parameters, T and U, a static array element type's innermost one (`$SetLengthRun<T,U>`, SetLengthRunTemplate).
    /// </summary>
    string Template(string kind, Func<string, Function> build, bool inner = false)
    {
        var name = "$" + kind + (inner ? "<T,U>" : "<T>");
        if (arrayHelpers.Add(name))
            functions.Add(build(name) with
            {
                TypeParameters = inner ? [new TypeParameterDef(ElementParameter.Name), new TypeParameterDef(InnerParameter.Name)] : [new TypeParameterDef(ElementParameter.Name)],
            });
        return name;
    }

    /// <summary>
    /// if TypeFact(Initializes, T): while I &lt; To: ValueHook(Initialize, A[I]), I from From: the elements a helper adds begun,
    /// the first first, where T's struct names a value initializer; nothing for another T, their zero being their value.
    /// </summary>
    static Stmt BeginElements(Expr array, Expr from, Expr to)
    {
        var i = new LocalRef("i");
        return new If(new TypeFact(TypeFactKind.Initializes, ElementParameter), H.Block.Of(
            new Assign(i, from),
            new While(new Binary(BinaryOp.Lt, i, to), H.Block.Of(
                new ExprStmt(new ValueHook(ValueHookKind.Initialize, new ArrayElement(array, i), null)),
                new Assign(i, Add(i, Int(1)))))), null);
    }

    /// <summary>
    /// What BeginElementsDropping and BeginRunDropping do with the elements before From when an added element's Initialize
    /// raises: Drop (a new array of a shared or nil SetLength, whose copied elements belong to the other holder), Finalize
    /// (a 1D array resized in place, whose old elements are ended once after the added ones begun before the raising one,
    /// leaving the variable nil), or Keep (a row of several dimensions resized in place, moved into a new array of their
    /// count so that they are ended once in row order with the outer array).
    /// </summary>
    enum RaisingOldElements { Drop, Finalize, Keep }

    /// <summary>
    /// The elements SetLength adds begun (BeginElements), in a try whose finally, where one's Initialize raised (Done not
    /// set), ends those begun before it, the first first (ValueHook(Finalize, A[J]), J from From to I), then handles the
    /// elements before From as <paramref name="old"/> says: Drop drops the array with nothing more of it ended (Dropped);
    /// Finalize ends the elements from 0 to From, the first first, then drops the array (TO-DO-PAS "Native Pascal: A Raising
    /// SetLength of One Dimension, Its Old Records Finalized?", the user's answer (b)); Keep moves them into a new array of
    /// From in place of being dropped (KeptElements); then runs <paramref name="after"/>, the exception going on; a finally,
    /// not a handler, so that a program that raises nothing takes no unhandled-exception handler for it. The raising element's
    /// own parts begun its value initializer ends first.
    /// </summary>
    Stmt BeginElementsDropping(Expr array, Expr from, Expr to, RaisingOldElements old, params Stmt[] after)
    {
        Expr i = new LocalRef("i"), j = new LocalRef("j"), done = new LocalRef("done");
        var ended = ImmutableArray.CreateBuilder<Stmt>();
        ended.Add(new Assign(j, from));
        ended.Add(new While(new Binary(BinaryOp.Lt, j, i), H.Block.Of(
            new ExprStmt(new ValueHook(ValueHookKind.Finalize, new ArrayElement(array, j), null)),
            new Assign(j, Add(j, Int(1))))));
        if (old == RaisingOldElements.Finalize)
        {
            ended.Add(new Assign(j, Int(0)));
            ended.Add(new While(new Binary(BinaryOp.Lt, j, from), H.Block.Of(
                new ExprStmt(new ValueHook(ValueHookKind.Finalize, new ArrayElement(array, j), null)),
                new Assign(j, Add(j, Int(1))))));
        }
        ended.Add(old == RaisingOldElements.Keep ? KeptElements(array, from) : Dropped(array));
        ended.AddRange(after);
        usesFinally = true;
        return new If(new TypeFact(TypeFactKind.Initializes, ElementParameter), H.Block.Of(
            new Assign(done, new Const(false, HType.Bool)),
            new Try(H.Block.Of(BeginElements(array, from, to), new Assign(done, new Const(true, HType.Bool))), [],
                H.Block.Of(new If(new Unary(UnaryOp.Not, done), new H.Block(ended.ToImmutable()), null)))), null);
    }

    /// <summary>
    /// The elements SetLength adds of a static array type T, of K elements of its innermost type U, begun as one run of
    /// those (ValueHook(Initialize, U) of each, through U's pointer from the array's first element, the first first), in a
    /// try whose finally, where one's Initialize raised (Done not set), ends those of the run begun before it, the first
    /// first, each as a whole (ValueHook(Finalize, U)), whatever element of T they are in, then handles the elements before
    /// From as <paramref name="old"/> says: Drop drops the array (Dropped), Finalize ends the innermost elements from 0 to
    /// From * K, the first first, then drops the array (TO-DO-PAS "Native Pascal: A Raising SetLength of One Dimension, Its
    /// Old Records Finalized?", the user's answer (b)), and Keep keeps them in a new array of From (KeptElements); then runs
    /// <paramref name="after"/>, the exception going on. The raising innermost element's own parts its value initializer ends
    /// first.
    /// </summary>
    Stmt BeginRunDropping(Expr array, Expr from, Expr to, RaisingOldElements old, params Stmt[] after)
    {
        Expr f = new LocalRef("f"), g = new LocalRef("g"), done = new LocalRef("done"), one = new Const(1L, HType.I64);
        Expr Flat(Expr index) => new Binary(BinaryOp.Mul, new H.Convert(index, HType.I64), new H.Convert(new ParamRef("k"), HType.I64));
        Expr Inner(Expr index) =>
            new Deref(Add(new H.Convert(new AddressOf(new ArrayElement(array, Int(0))), new PointerType(InnerParameter)), index));
        var ended = ImmutableArray.CreateBuilder<Stmt>();
        ended.Add(new Assign(g, Flat(from)));
        ended.Add(new While(new Binary(BinaryOp.Lt, g, f), H.Block.Of(
            new ExprStmt(new ValueHook(ValueHookKind.Finalize, Inner(g), null)),
            new Assign(g, Add(g, one)))));
        if (old == RaisingOldElements.Finalize)
        {
            ended.Add(new Assign(g, new Const(0L, HType.I64)));
            ended.Add(new While(new Binary(BinaryOp.Lt, g, Flat(from)), H.Block.Of(
                new ExprStmt(new ValueHook(ValueHookKind.Finalize, Inner(g), null)),
                new Assign(g, Add(g, one)))));
        }
        ended.Add(old == RaisingOldElements.Keep ? KeptElements(array, from) : Dropped(array));
        ended.AddRange(after);
        Stmt[] begun =
        [
            new Assign(f, Flat(from)),
            new While(new Binary(BinaryOp.Lt, f, Flat(to)), H.Block.Of(
                new ExprStmt(new ValueHook(ValueHookKind.Initialize, Inner(f), null)),
                new Assign(f, Add(f, one)))),
            new Assign(done, new Const(true, HType.Bool)),
        ];
        usesFinally = true;
        return new If(new TypeFact(TypeFactKind.Initializes, InnerParameter), H.Block.Of(
            new Assign(done, new Const(false, HType.Bool)),
            new Try(new H.Block([.. begun]), [], H.Block.Of(new If(new Unary(UnaryOp.Not, done), new H.Block(ended.ToImmutable()), null)))), null);
    }

    /// <summary>An array's place made nil without a release, the array left to no one and nothing of it ended (BeginElementsDropping).</summary>
    static Stmt Dropped(Expr array) =>
        new Assign(new Deref(new H.Convert(new AddressOf(array), new PointerType(VoidPointer))), new H.Convert(NullConstant, VoidPointer));

    /// <summary>
    /// A row of several dimensions resized in place whose added element's Initialize raised ($SetLengthRow&lt;T&gt;): its
    /// elements before Count, those it held before the SetLength, begun whole, moved bitwise into a new array of Count (HNIR's
    /// NewArray begins none; System's _Move counts nothing), which its place then holds, the resized array dropped as
    /// Dropped drops it; so that they are ended once, with the array the row is in, and the raising element and those after
    /// it never, by the user's answer (b) to TO-DO-PAS "Native Pascal: A Raising SetLength's Row Resized in Place, Its
    /// Records Finalized as dcc64?" (the Language Reference's section 3.4, item 2). None to keep: dropped alone.
    /// </summary>
    Stmt KeptElements(Expr array, Expr count)
    {
        var r = new LocalRef("r");
        var bytes = new Binary(BinaryOp.Mul, new H.Convert(new SizeOf(ElementParameter), HType.I64), new H.Convert(count, HType.I64));
        var moved = SystemCall("_Move", new H.Convert(new AddressOf(new ArrayElement(array, Int(0))), BytePointer),
            new H.Convert(new AddressOf(new ArrayElement(r, Int(0))), BytePointer), new H.Convert(bytes, Lower(SystemType("NativeInt"), null)));
        return new If(new Binary(BinaryOp.Gt, count, Int(0)),
            H.Block.Of(new Assign(r, new NewArray(ElementParameter, count)), new ExprStmt(moved), Dropped(array), new Assign(array, r)),
            H.Block.Of(Dropped(array)));
    }

    /// <summary>
    /// while I &lt; Count: ValueHook(Assign, To[At + I], From[Start + I]), I from 0: each element assigned, by its struct's
    /// assigner where it names one, never a copy of its bits past it (an assignment of any other T).
    /// </summary>
    static Stmt[] AssignElements(Expr to, Expr at, Expr from, Expr start, Expr count)
    {
        var i = new LocalRef("i");
        return
        [
            new Assign(i, Int(0)),
            new While(new Binary(BinaryOp.Lt, i, count), H.Block.Of(
                new ExprStmt(new ValueHook(ValueHookKind.Assign, new ArrayElement(to, Add(at, i)), new ArrayElement(from, Add(start, i)))),
                new Assign(i, Add(i, Int(1))))),
        ];
    }

    /// <summary>R := a new array of Count elements of T, each begun (BeginElements).</summary>
    static Stmt[] NewElementsOf(Expr r, Expr count) => [new Assign(r, new NewArray(ElementParameter, count)), BeginElements(r, Int(0), count)];

    /// <summary>T[] nested to a depth, T itself at 0.</summary>
    static HType ElementArrays(int depth)
    {
        HType type = ElementParameter;
        for (int d = 0; d < depth; d++) type = new ArrayType(type);
        return type;
    }

    /// <summary>ValueHook(Assign, To, From): one element assigned another, by its struct's assigner where it names one.</summary>
    static Stmt Put(Expr to, Expr from) => new ExprStmt(new ValueHook(ValueHookKind.Assign, to, from));

    static Stmt Step(Expr i, int by) => new Assign(i, Add(i, Int(by)));

    /// <summary>
    /// $Concat&lt;T&gt;(A, B), a join no variable takes: B where A is empty, A where B is, else a new array of both, A's
    /// elements assigned into it without being begun, then B's places begun and B's elements assigned, as dcc64 37.0 joins
    /// into a destination of its own (TO-DO-PAS "Native Pascal: A Dynamic Array of Managed Records Grown, Copied or Joined as
    /// dcc64").
    /// </summary>
    string ConcatTemplate() => Template("Concat", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr a = new ParamRef("a"), b = new ParamRef("b"), r = new LocalRef("r"), na = new LocalRef("na"), nb = new LocalRef("nb");
        Stmt[] body =
        [
            new Assign(na, LengthOf(a)),
            new If(new Binary(BinaryOp.Eq, na, Int(0)), H.Block.Of(new Return(b)), null),
            new Assign(nb, LengthOf(b)),
            new If(new Binary(BinaryOp.Eq, nb, Int(0)), H.Block.Of(new Return(a)), null),
            new Assign(r, new NewArray(ElementParameter, Add(na, nb))),
            .. AssignElements(r, Int(0), a, Int(0), na),
            BeginElements(r, na, Add(na, nb)),
            .. AssignElements(r, na, b, Int(0), nb),
            new Return(r),
        ];
        return new Function(name, FunctionKind.Static, null, [new Parameter("a", array), new Parameter("b", array)], array,
            [new Local("r", array), new Local("na", HType.I32), new Local("nb", HType.I32), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $ConcatTo&lt;T&gt;(var D, A, B): D := A + B, A not D itself (ArrayJoinAssigned), as dcc64 37.0 joins into D: D given B
    /// where A is empty, A where B is; where D holds B's array and not A's, a new array of both, each element begun, then A's
    /// and B's assigned, given to D, its old array released after; else D given A's array, its old one released first, and B's
    /// elements appended ($Append&lt;T&gt;).
    /// </summary>
    string ConcatToTemplate() => Template("ConcatTo", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr d = new ParamRef("d"), a = new ParamRef("a"), b = new ParamRef("b"), r = new LocalRef("r"), na = new LocalRef("na"), nb = new LocalRef("nb");
        Stmt[] joined =
        [
            new Assign(r, new NewArray(ElementParameter, Add(na, nb))),
            BeginElements(r, Int(0), Add(na, nb)),
            .. AssignElements(r, Int(0), a, Int(0), na),
            .. AssignElements(r, na, b, Int(0), nb),
            new Assign(d, r),
            new Return(null),
        ];
        Stmt[] body =
        [
            new Assign(na, LengthOf(a)),
            new If(new Binary(BinaryOp.Eq, na, Int(0)), H.Block.Of(new Assign(d, b), new Return(null)), null),
            new Assign(nb, LengthOf(b)),
            new If(new Binary(BinaryOp.Eq, nb, Int(0)), H.Block.Of(new Assign(d, a), new Return(null)), null),
            new If(new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, d, a), new Binary(BinaryOp.Eq, d, b)), new H.Block([.. joined]), null),
            new If(new Binary(BinaryOp.Ne, d, a), H.Block.Of(new Assign(d, a)), null),
            new ExprStmt(TemplateCall(AppendTemplate(), ElementParameter, [d, b, new Const(false, HType.Bool)])),
        ];
        return new Function(name, FunctionKind.Static, null, [new Parameter("d", array) { ByRef = true }, new Parameter("a", array), new Parameter("b", array)],
            HType.Void, [new Local("r", array), new Local("na", HType.I32), new Local("nb", HType.I32), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $Append&lt;T&gt;(var D, B, Self): D := D + B (Self: D := D + D, D's own array not passed beside it, which would hold it),
    /// as dcc64 37.0 appends: nothing where B is empty, D given B where D is; else D grown as SetLength grows it (in place
    /// where nothing else holds it, its new places begun; else a new array, D's elements assigned into it without being
    /// begun, then its new places begun) and B's elements assigned to its new places, from D's array as it is now where B
    /// was D's.
    /// </summary>
    string AppendTemplate() => Template("Append", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr d = new ParamRef("d"), b = new ParamRef("b"), self = new ParamRef("self"), nd = new LocalRef("nd"), nb = new LocalRef("nb"), same = new LocalRef("same");
        Stmt[] body =
        [
            new Assign(nd, LengthOf(d)),
            new Assign(nb, new Conditional(self, nd, LengthOf(b))),
            new If(new Binary(BinaryOp.Eq, nb, Int(0)), H.Block.Of(new Return(null)), null),
            new If(new Binary(BinaryOp.Eq, nd, Int(0)), H.Block.Of(new Assign(d, b), new Return(null)), null),
            new Assign(same, new Binary(BinaryOp.LogicalOr, self, new Binary(BinaryOp.Eq, b, d))),
            new ExprStmt(TemplateCall(SetLengthTemplate(), ElementParameter, [d, Add(nd, nb)])),
            new If(same, new H.Block([.. AssignElements(d, nd, d, Int(0), nb)]), new H.Block([.. AssignElements(d, nd, b, Int(0), nb)])),
        ];
        return new Function(name, FunctionKind.Static, null, [new Parameter("d", array) { ByRef = true }, new Parameter("b", array), new Parameter("self", HType.Bool)],
            HType.Void, [new Local("nd", HType.I32), new Local("nb", HType.I32), new Local("same", HType.Bool), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $JoinAll&lt;T&gt;(var D, Parts, First): D := X1 + … + Xn of three operands or more (ArrayJoinAssigned), First where X1
    /// is D itself and Parts holds X2 … Xn, else Parts holds X1 … Xn; as dcc64 37.0 joins into D: where D holds X1's array and
    /// no other operand's, D grown as SetLength grows it and the others' elements assigned to its new places; else a new
    /// array of all, each element begun, then each operand's assigned, given to D, its old array released after (nil for no
    /// element).
    /// </summary>
    string JoinAllTemplate() => Template("JoinAll", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr d = new ParamRef("d"), parts = new ParamRef("parts"), first = new ParamRef("first"), total = new LocalRef("total"), k = new LocalRef("k");
        Expr start = new LocalRef("start"), inPlace = new LocalRef("inplace"), at = new LocalRef("at"), n = new LocalRef("n"), p = new LocalRef("p"), r = new LocalRef("r");
        Expr count = new ArrayLength(parts);
        Stmt Each(Expr from, Stmt[] statements) =>
            H.Block.Of(new Assign(k, from), new While(new Binary(BinaryOp.Lt, k, count), new H.Block([new Assign(p, new ArrayElement(parts, k)), .. statements, Step(k, 1)])));
        Stmt[] PutPart(Expr into) => [new Assign(n, LengthOf(p)), .. AssignElements(into, at, p, Int(0), n), new Assign(at, Add(at, n))];
        Stmt[] grown =
        [
            new Assign(at, LengthOf(d)),
            new ExprStmt(TemplateCall(SetLengthTemplate(), ElementParameter, [d, total])),
            Each(start, PutPart(d)),
            new Return(null),
        ];
        Stmt[] body =
        [
            new Assign(total, new Conditional(first, LengthOf(d), Int(0))),
            Each(Int(0), [new Assign(total, Add(total, LengthOf(p)))]),
            new Assign(start, new Conditional(first, Int(0), Int(1))),
            new Assign(inPlace, new Binary(BinaryOp.LogicalOr, first, new Binary(BinaryOp.Eq, d, new ArrayElement(parts, Int(0))))),
            Each(start, [new If(new Binary(BinaryOp.Eq, p, d), H.Block.Of(new Assign(inPlace, new Const(false, HType.Bool))), null)]),
            new If(inPlace, new H.Block([.. grown]), null),
            new If(new Binary(BinaryOp.Eq, total, Int(0)), H.Block.Of(new Assign(d, NullConstant), new Return(null)), null),
            new Assign(r, new NewArray(ElementParameter, total)),
            BeginElements(r, Int(0), total),
            new Assign(at, Int(0)),
            new If(first, new H.Block([new Assign(at, LengthOf(d)), .. AssignElements(r, Int(0), d, Int(0), at)]), null),
            Each(Int(0), PutPart(r)),
            new Assign(d, r),
        ];
        return new Function(name, FunctionKind.Static, null,
            [new Parameter("d", array) { ByRef = true }, new Parameter("parts", new ArrayType(array)), new Parameter("first", HType.Bool)], HType.Void,
            [new Local("total", HType.I32), new Local("k", HType.I32), new Local("start", HType.I32), new Local("inplace", HType.Bool), new Local("at", HType.I32),
                new Local("n", HType.I32), new Local("p", array), new Local("r", array), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $SetLength&lt;T&gt;(var A, N), as Delphi's: nil for N of 0; for a negative N a range error, A kept, as dcc64 37.0's
    /// (runtime error 201, ERangeError with SysUtils; TO-DO-PAS "Native Pascal: A Negative SetLength of a Dynamic Array,
    /// Runtime Error 201 as dcc64"); A resized in place where nothing else holds it (ArrayIsUnique, ResizeArray: its kept
    /// elements moved, those it drops ended by their struct's finalizer, those it adds zeroed and begun, the first first),
    /// left as it is at its own length; else a new array of N, A's first ones assigned into it without being begun, then
    /// the elements it adds begun, as dcc64 37.0 does (TO-DO-PAS "Native Pascal: SetLength Moving Managed Records", "Native
    /// Pascal: A Dynamic Array of Managed Records Grown, Copied or Joined as dcc64"). Where an added element's Initialize
    /// raises, the elements added before it are ended, the first first; for A resized in place, the elements A held before
    /// are then ended once, the first first, and the array dropped leaving A nil (TO-DO-PAS "Native Pascal: A Raising
    /// SetLength of One Dimension, Its Old Records Finalized?", the user's answer (b)); for A shared or nil, the new array
    /// is dropped and A made nil, its old array released for its other holders.
    /// </summary>
    string SetLengthTemplate() => Template("SetLength", name => SetLengthFunction(name, run: false));

    /// <summary>
    /// $SetLengthRun&lt;T,U&gt;(var A, N, K) of a static array element type T of K elements of its innermost type U, more than
    /// one, which both begin and end (ElementRun): $SetLength&lt;T&gt;, the elements it adds begun as one run of their
    /// innermost elements, which a raising one ends from the first, then those it held before where resized in place
    /// (BeginRunDropping).
    /// </summary>
    string SetLengthRunTemplate() => Template("SetLengthRun", name => SetLengthFunction(name, run: true), inner: true);

    /// <summary>
    /// $SetLengthRow&lt;T&gt;(var A, N), the innermost arrays' SetLength of several dimensions ($SetLengthK&lt;T&gt;): $SetLength&lt;T&gt;,
    /// but where A, resized in place, has an added element's Initialize raise, A keeps the elements it held before, which
    /// are ended once with the array A is in, in place of being dropped (KeptElements; TO-DO-PAS "Native Pascal: A Raising
    /// SetLength's Row Resized in Place, Its Records Finalized as dcc64?", the user's answer (b)). $SetLengthRowRun&lt;T,U&gt;
    /// so of $SetLengthRun&lt;T,U&gt;.
    /// </summary>
    string SetLengthRowTemplate(bool run) => run
        ? Template("SetLengthRowRun", name => SetLengthFunction(name, run: true, row: true), inner: true)
        : Template("SetLengthRow", name => SetLengthFunction(name, run: false, row: true));

    /// <summary>
    /// The function of $SetLength&lt;T&gt;, or with <paramref name="run"/> of $SetLengthRun&lt;T,U&gt;, which takes K after N and
    /// begins the elements it adds as a run of their innermost ones; with <paramref name="row"/>, of $SetLengthRow&lt;T&gt; or
    /// $SetLengthRowRun&lt;T,U&gt;, an array resized in place keeping what it held where an added element raises rather than
    /// finalizing them immediately.
    /// </summary>
    Function SetLengthFunction(string name, bool run, bool row = false)
    {
        var array = new ArrayType(ElementParameter);
        Expr a = new ParamRef("a"), n = new ParamRef("n"), r = new LocalRef("r"), count = new LocalRef("count");
        Stmt Begin(Expr into, RaisingOldElements old, params Stmt[] after) =>
            run ? BeginRunDropping(into, count, n, old, after) : BeginElementsDropping(into, count, n, old, after);
        // Of its own length, the array left as it is, not moved (HNIR's ResizeArray may move it), as dcc64 leaves it.
        Stmt[] resized =
        [
            new Assign(count, new ArrayLength(a)),
            new If(new Binary(BinaryOp.Ne, count, n), H.Block.Of(new ExprStmt(new ResizeArray(a, n)),
                Begin(a, row ? RaisingOldElements.Keep : RaisingOldElements.Finalize)), null),
            new Return(null),
        ];
        Stmt[] body =
        [
            new If(new Binary(BinaryOp.Lt, n, Int(0)), H.Block.Of(IndexFails()), null),
            new If(new Binary(BinaryOp.Eq, n, Int(0)), H.Block.Of(new Assign(a, NullConstant), new Return(null)), null),
            new If(new ArrayIsUnique(a), new H.Block([.. resized]), null),
            new Assign(r, new NewArray(ElementParameter, n)),
            new Assign(count, LengthOf(a)),
            new If(new Binary(BinaryOp.Gt, count, n), H.Block.Of(new Assign(count, n)), null),
            .. AssignElements(r, Int(0), a, Int(0), count),
            Begin(r, RaisingOldElements.Drop, new Assign(a, NullConstant)),
            new Assign(a, r),
        ];
        ImmutableArray<Parameter> parameters = run
            ? [new Parameter("a", array) { ByRef = true }, new Parameter("n", HType.I32), new Parameter("k", HType.I32)]
            : [new Parameter("a", array) { ByRef = true }, new Parameter("n", HType.I32)];
        ImmutableArray<Local> locals = run
            ? [new Local("r", array), new Local("count", HType.I32), new Local("i", HType.I32), new Local("f", HType.I64), new Local("g", HType.I64), new Local("done", HType.Bool)]
            : [new Local("r", array), new Local("count", HType.I32), new Local("i", HType.I32), new Local("j", HType.I32), new Local("done", HType.Bool)];
        return new Function(name, FunctionKind.Static, null, parameters, HType.Void, locals, new H.Block([.. body]));
    }

    /// <summary>
    /// The innermost element type of a dynamic array's static array element type and their count to an element, where
    /// SetLength begins its elements as one run of those ($SetLengthRun&lt;T,U&gt;, BeginRunDropping): more than one, which
    /// both begin and end, as only there the order of their ends differs; else null, $SetLength&lt;T&gt; beginning each element.
    /// </summary>
    (HType Inner, int Count)? ElementRun(TypeSymbol? element, SyntaxNode at)
    {
        if (element is null || TypeRelations.Root(element).TypeKind != TypeKind.Array) return null;
        var (dimensions, inner) = Shape(element);
        long count = 1;
        foreach (var (_, length) in dimensions) count *= length;
        if (inner is null || count <= 1 || count > int.MaxValue || !Begins(inner) || !NeedsFinalization(inner)) return null;
        return (Lower(inner, at), (int)count);
    }

    /// <summary>
    /// $SetLengthK&lt;T&gt;(A, N1, …, NK) of an array of arrays of K dimensions, 2 or more, T its innermost element (TO-DO-PAS
    /// "Native Pascal: The Reference's Smaller Gaps"): A's length set to N1 ($SetLength&lt;T&gt; of T's arrays of K - 1
    /// dimensions), then each of its arrays' to N2 and so on, as Delphi's SetLength of several dimensions sets them, the
    /// elements that stay kept. A negative length that dcc64 37.0 reaches, after lengths above 0 only, is a range error before
    /// any length is set (SetLength(M, 2, -1) of a nil M leaves it nil, SetLength(M, 0, -1) is none; TO-DO-PAS "Native Pascal:
    /// A Negative SetLength of a Dynamic Array, Runtime Error 201 as dcc64"). Where an array's SetLength raises (an element's
    /// Initialize, which ends what that SetLength began), A is made nil in a finally, as the exception leaves, so that its
    /// arrays set before the raising one and those after it are ended as A's array goes, the first first, as dcc64 37.0 ends
    /// them, A left nil (TO-DO-PAS "Native Pascal: A Raising SetLength's Static Array Elements and Its Several Dimensions Ended
    /// as dcc64"), where T's struct names a value initializer; the innermost arrays set by $SetLengthRow&lt;T&gt;, so that one
    /// resized in place whose added element raised keeps the elements it held, ended with its array (TO-DO-PAS "Native
    /// Pascal: A Raising SetLength's Row Resized in Place, Its Records Finalized as dcc64?"). With <paramref name="run"/>,
    /// $SetLengthKRun&lt;T,U&gt;(A, N1, …, NK, K) of a static array T, whose innermost arrays $SetLengthRowRun&lt;T,U&gt; sets.
    /// </summary>
    string SetLengthsTemplate(int dimensions, bool run = false) => Template("SetLength" + dimensions + (run ? "Run" : ""), name =>
    {
        var array = (ArrayType)ElementArrays(dimensions);
        Expr a = new ParamRef("a"), i = new LocalRef("i"), done = new LocalRef("done");
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        parameters.Add(new Parameter("a", array) { ByRef = true });
        var rest = ImmutableArray.CreateBuilder<Expr>();
        rest.Add(new ArrayElement(a, i));
        for (int d = 1; d <= dimensions; d++)
        {
            parameters.Add(new Parameter("n" + d, HType.I32));
            if (d > 1) rest.Add(new ParamRef("n" + d));
        }
        if (run)
        {
            parameters.Add(new Parameter("k", HType.I32));
            rest.Add(new ParamRef("k"));
        }
        ImmutableArray<HType> typeArguments = run ? [ElementParameter, InnerParameter] : [ElementParameter];
        var row = TemplateCall(dimensions == 2 ? SetLengthRowTemplate(run) : SetLengthsTemplate(dimensions - 1, run), typeArguments, rest.ToImmutable());
        // n1 < 0 || n1 > 0 && (n2 < 0 || n2 > 0 && (… nK < 0)).
        Expr negative = new Binary(BinaryOp.Lt, new ParamRef("n" + dimensions), Int(0));
        for (int d = dimensions - 1; d >= 1; d--)
        {
            Expr length = new ParamRef("n" + d);
            negative = new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Lt, length, Int(0)),
                new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Gt, length, Int(0)), negative));
        }
        Stmt[] rows =
        [
            new Assign(i, Int(0)),
            new While(new Binary(BinaryOp.Lt, i, LengthOf(a)), H.Block.Of(new ExprStmt(row), new Assign(i, Add(i, Int(1))))),
        ];
        usesFinally = true;
        Stmt[] body =
        [
            new If(negative, H.Block.Of(IndexFails()), null),
            new ExprStmt(TemplateCall(SetLengthTemplate(), array.Element, [a, new ParamRef("n1")])),
            new If(new TypeFact(TypeFactKind.Initializes, ElementParameter),
                H.Block.Of(new Assign(done, new Const(false, HType.Bool)),
                    new Try(new H.Block([.. rows, new Assign(done, new Const(true, HType.Bool))]), [],
                        H.Block.Of(new If(new Unary(UnaryOp.Not, done), H.Block.Of(new Assign(a, NullConstant)), null)))),
                new H.Block([.. rows])),
        ];
        return new Function(name, FunctionKind.Static, null, parameters.ToImmutable(), HType.Void, [new Local("i", HType.I32), new Local("done", HType.Bool)],
            new H.Block([.. body]));
    }, inner: run);

    /// <summary>
    /// $Copy&lt;T&gt;(A, Index, Count): a new array of Count elements from Index, both cut to A's, A's elements assigned into it
    /// without being begun, as dcc64 37.0 copies them; nil for none.
    /// </summary>
    string CopyTemplate() => Template("Copy", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr a = new ParamRef("a"), index = new ParamRef("index"), count = new ParamRef("count"), r = new LocalRef("r"), total = new LocalRef("total");
        Stmt[] body =
        [
            new Assign(total, LengthOf(a)),
            new If(new Binary(BinaryOp.Lt, index, Int(0)), H.Block.Of(new Assign(index, Int(0))), null),
            new If(new Binary(BinaryOp.Gt, index, total), H.Block.Of(new Assign(index, total)), null),
            new If(new Binary(BinaryOp.Gt, count, Sub(total, index)), H.Block.Of(new Assign(count, Sub(total, index))), null),
            new If(new Binary(BinaryOp.Le, count, Int(0)), H.Block.Of(new Return(NullConstant)), null),
            new Assign(r, new NewArray(ElementParameter, count)),
            .. AssignElements(r, Int(0), a, index, count),
            new Return(r),
        ];
        return new Function(name, FunctionKind.Static, null, [new Parameter("a", array), new Parameter("index", HType.I32), new Parameter("count", HType.I32)],
            array, [new Local("r", array), new Local("total", HType.I32), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $Join&lt;T&gt;(Parts), a join of three operands or more that no variable takes: a new array of all their elements, each
    /// begun, then each operand's assigned, as dcc64 37.0 joins them; nil for none.
    /// </summary>
    string JoinTemplate() => Template("Join", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr parts = new ParamRef("parts"), r = new LocalRef("r"), total = new LocalRef("total"), k = new LocalRef("k"), at = new LocalRef("at"), n = new LocalRef("n");
        var part = new ArrayElement(parts, k);
        Stmt EachPart(Stmt[] statements) =>
            H.Block.Of(new Assign(k, Int(0)), new While(new Binary(BinaryOp.Lt, k, new ArrayLength(parts)), new H.Block([.. statements, Step(k, 1)])));
        Stmt[] body =
        [
            new Assign(total, Int(0)),
            EachPart([new Assign(total, Add(total, LengthOf(part)))]),
            new If(new Binary(BinaryOp.Eq, total, Int(0)), H.Block.Of(new Return(NullConstant)), null),
            new Assign(r, new NewArray(ElementParameter, total)),
            BeginElements(r, Int(0), total),
            new Assign(at, Int(0)),
            EachPart([new Assign(n, LengthOf(part)), .. AssignElements(r, at, part, Int(0), n), new Assign(at, Add(at, n))]),
            new Return(r),
        ];
        return new Function(name, FunctionKind.Static, null, [new Parameter("parts", new ArrayType(array))], array,
            [new Local("r", array), new Local("total", HType.I32), new Local("k", HType.I32), new Local("at", HType.I32), new Local("n", HType.I32),
                new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $Delete&lt;T&gt;(var A, Index, Count), as dcc64 37.0 deletes: a shared A made the variable's own first ($SetLength&lt;T&gt;
    /// of its length: a new array, its elements assigned without being begun), whatever is deleted; nothing more for an Index
    /// outside A or a Count of 0 or less; else Count cut to the elements after Index, those after them assigned to their
    /// places, the first first, and A shrunk by Count, in place, its last elements ended (nil for none).
    /// </summary>
    string DeleteTemplate() => Template("Delete", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr a = new ParamRef("a"), index = new ParamRef("index"), count = new ParamRef("count"), total = new LocalRef("total"), i = new LocalRef("i");
        Stmt[] body =
        [
            new Assign(total, LengthOf(a)),
            new If(new Binary(BinaryOp.Eq, total, Int(0)), H.Block.Of(new Return(null)), null),
            new ExprStmt(TemplateCall(SetLengthTemplate(), ElementParameter, [a, total])),
            new If(new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Lt, index, Int(0)), new Binary(BinaryOp.Ge, index, total)),
                new Binary(BinaryOp.Le, count, Int(0))), H.Block.Of(new Return(null)), null),
            new If(new Binary(BinaryOp.Gt, count, Sub(total, index)), H.Block.Of(new Assign(count, Sub(total, index))), null),
            new Assign(i, index),
            new While(new Binary(BinaryOp.Lt, i, Sub(total, count)), H.Block.Of(Put(new ArrayElement(a, i), new ArrayElement(a, Add(i, count))), Step(i, 1))),
            new ExprStmt(TemplateCall(SetLengthTemplate(), ElementParameter, [a, Sub(total, count)])),
        ];
        return new Function(name, FunctionKind.Static, null,
            [new Parameter("a", array) { ByRef = true }, new Parameter("index", HType.I32), new Parameter("count", HType.I32)], HType.Void,
            [new Local("total", HType.I32), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $Insert&lt;T&gt;(B, var A, Index, Self): B's elements put into A at Index, cut to 0 and A's length (Self: A's own, Insert(A,
    /// A, I), its array not passed beside it, which would hold it), as dcc64 37.0 inserts: nothing where B is empty; else A
    /// grown as SetLength grows it (in place where nothing else holds it), its elements from Index assigned to their new
    /// places, the last first, then B's to the places they leave, from A's array as it is now, the last first, where B was A's.
    /// </summary>
    string InsertTemplate() => Template("Insert", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr b = new ParamRef("b"), a = new ParamRef("a"), index = new ParamRef("index"), self = new ParamRef("self");
        Expr na = new LocalRef("na"), nb = new LocalRef("nb"), same = new LocalRef("same"), i = new LocalRef("i");
        Stmt[] body =
        [
            new Assign(na, LengthOf(a)),
            new Assign(nb, new Conditional(self, na, LengthOf(b))),
            new If(new Binary(BinaryOp.Eq, nb, Int(0)), H.Block.Of(new Return(null)), null),
            new If(new Binary(BinaryOp.Lt, index, Int(0)), H.Block.Of(new Assign(index, Int(0))), null),
            new If(new Binary(BinaryOp.Gt, index, na), H.Block.Of(new Assign(index, na)), null),
            new Assign(same, new Binary(BinaryOp.LogicalOr, self, new Binary(BinaryOp.Eq, b, a))),
            new ExprStmt(TemplateCall(SetLengthTemplate(), ElementParameter, [a, Add(na, nb)])),
            new Assign(i, Sub(na, Int(1))),
            new While(new Binary(BinaryOp.Ge, i, index), H.Block.Of(Put(new ArrayElement(a, Add(i, nb)), new ArrayElement(a, i)), Step(i, -1))),
            new If(same,
                H.Block.Of(new Assign(i, Sub(nb, Int(1))),
                    new While(new Binary(BinaryOp.Ge, i, Int(0)), H.Block.Of(Put(new ArrayElement(a, Add(index, i)), new ArrayElement(a, i)), Step(i, -1)))),
                new H.Block([.. AssignElements(a, index, b, Int(0), nb)])),
        ];
        return new Function(name, FunctionKind.Static, null,
            [new Parameter("b", array), new Parameter("a", array) { ByRef = true }, new Parameter("index", HType.I32), new Parameter("self", HType.Bool)], HType.Void,
            [new Local("na", HType.I32), new Local("nb", HType.I32), new Local("same", HType.Bool), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $InsertOne&lt;T&gt;(V, var A, Index): V put into A at Index, cut to 0 and A's length, as dcc64 37.0 inserts an element:
    /// A grown by one as SetLength grows it (in place where nothing else holds it), its elements from Index assigned to their
    /// new places, the last first, then V assigned to the place they leave.
    /// </summary>
    string InsertOneTemplate() => Template("InsertOne", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr v = new ParamRef("v"), a = new ParamRef("a"), index = new ParamRef("index"), na = new LocalRef("na"), i = new LocalRef("i");
        Stmt[] body =
        [
            new Assign(na, LengthOf(a)),
            new If(new Binary(BinaryOp.Lt, index, Int(0)), H.Block.Of(new Assign(index, Int(0))), null),
            new If(new Binary(BinaryOp.Gt, index, na), H.Block.Of(new Assign(index, na)), null),
            new ExprStmt(TemplateCall(SetLengthTemplate(), ElementParameter, [a, Add(na, Int(1))])),
            new Assign(i, Sub(na, Int(1))),
            new While(new Binary(BinaryOp.Ge, i, index), H.Block.Of(Put(new ArrayElement(a, Add(i, Int(1))), new ArrayElement(a, i)), Step(i, -1))),
            Put(new ArrayElement(a, index), v),
        ];
        return new Function(name, FunctionKind.Static, null,
            [new Parameter("v", ElementParameter), new Parameter("a", array) { ByRef = true }, new Parameter("index", HType.I32)], HType.Void,
            [new Local("na", HType.I32), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $NewArray&lt;T&gt;(N): a new array of N elements, each begun, the first first (BeginElements): what makes an array of
    /// managed records for a list's [A, B] (NewElements, Lowerer.ManagedArrays.cs).
    /// </summary>
    string NewArrayTemplate() => Template("NewArray", name =>
    {
        var array = new ArrayType(ElementParameter);
        Expr r = new LocalRef("r");
        Stmt[] body = [.. NewElementsOf(r, new ParamRef("n")), new Return(r)];
        return new Function(name, FunctionKind.Static, null, [new Parameter("n", HType.I32)], array,
            [new Local("r", array), new Local("i", HType.I32)], new H.Block([.. body]));
    });

    /// <summary>
    /// $SetElement&lt;T&gt;(var target: T; const source: T): assigns an array constructor element in a template, using
    /// VariantCopy for Variant and ValueHook(Assign) otherwise, keeping control flow out of HNIR Sequence expressions.
    /// </summary>
    string SetElementTemplate() => Template("SetElement", name =>
    {
        Expr target = new ParamRef("target"), source = new ParamRef("source");
        var assigned = new ExprStmt(new ValueHook(ValueHookKind.Assign, target, source));
        var body = new If(KindFact(ElementParameter, "tkVariant"),
            TemplateVariantCopy(target, source, ElementParameter, compilation.MainUnit!.Syntax!), H.Block.Of(assigned));
        return new Function(name, FunctionKind.Static, null,
            [new Parameter("target", ElementParameter) { ByRef = true }, new Parameter("source", ElementParameter) { InPlaceWhereInMemory = true }],
            HType.Void, [], H.Block.Of(body));
    });
}
