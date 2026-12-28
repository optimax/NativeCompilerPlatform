// The lowering's assignments (Lowering.cs): by reference, held places, assignments, increments and compound assignments
// as values, and stores.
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
    /// <summary>A value freed through object (Helper): a type parameter's converted to object, which the specialization pass makes the type argument's own; an object's as it is.</summary>
    Expr ThroughObject(Expr value, ITypeSymbol? type, SyntaxNode at) => type is ITypeParameterSymbol ? new H.Convert(value, HType.Object) { Span = At(at) } : value;

    /// <summary>
    /// Whether reading a target and then assigning it evaluates nothing twice: a local, a parameter, a static member, or
    /// a member of this, a local or a parameter.
    /// </summary>
    /// <summary>A call of a method, property or indexer that returns a writable reference.</summary>
    bool ReturnsReference(ExpressionSyntax target) =>
        model.GetSymbolInfo(target).Symbol is IMethodSymbol { ReturnsByRef: true } or IPropertySymbol { ReturnsByRef: true };

    /// <summary>
    /// x op= v and x++ where x is a call that returns a reference: the reference bound once, as C# makes the call once,
    /// then read and written through.
    /// </summary>
    Stmt ThroughReference(ExpressionSyntax target, BinaryOp op, Func<Expr> operand, SyntaxNode at) =>
        ByReference(target, current => Compute(op, target, operand(), at, current), at);

    /// <summary>A target's place bound by reference once (a call that returns one, a variable C# takes the address of), and next of what it holds stored there.</summary>
    Stmt ByReference(ExpressionSyntax target, Func<Expr, Expr> next, SyntaxNode at)
    {
        var reference = $"$ref{_temporaries++}";
        _locals.Add(new Local(reference, Type(model.GetTypeInfo(target).Type, at)) { ByRef = true });
        var bind = new BindRef(reference, Target(target)) { Span = At(at) };
        return H.Block.Of(bind, new Assign(new LocalRef(reference), next(new LocalRef(reference))) { Span = At(at) });
    }

    /// <summary>A variable C# takes the address of: a pointer's or an array's element, or a field of a struct that is one or a local's or a parameter's.</summary>
    bool IsVariable(ExpressionSyntax e) => e switch
    {
        ParenthesizedExpressionSyntax p => IsVariable(p.Expression),
        ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ NameColon: null, RefKindKeyword.RawKind: 0 }] } element =>
            model.GetTypeInfo(element.Expression).Type is IPointerTypeSymbol or IArrayTypeSymbol { Rank: 1 },
        // A rectangular array's element, a place (RectangularElement; TO-DO "Native C#: Arrays of Rank 3 and More").
        ElementAccessExpressionSyntax { ArgumentList.Arguments: var indices } rectangular when model.GetTypeInfo(rectangular.Expression).Type is IArrayTypeSymbol { Rank: > 1 } rows =>
            indices.Count == rows.Rank && indices.All(a => a.NameColon is null && a.RefKindKeyword.RawKind == 0),
        MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression, Expression: var instance } access =>
            model.GetSymbolInfo(access).Symbol is IFieldSymbol { IsStatic: false, IsReadOnly: false } && model.GetTypeInfo(instance).Type is { IsValueType: true }
            && (IsVariable(instance) || model.GetSymbolInfo(instance).Symbol is ILocalSymbol or IParameterSymbol),
        _ => false,
    };

    /// <summary>
    /// A member of an object that is not a variable, the object of a reference type held in a temporary, read and stored
    /// through it: a property's get and set accessors, or a field; or an indexer's element, its arguments held too
    /// (TO-DO "M6: Binder: Refusals V"). Null for another target. Temporaries of object, an interface or a type parameter (an
    /// interface's or a type parameter's object, an index of object) let go of what they hold once the store has it (LetGo;
    /// TO-DO "Native C#: The Other Temporaries Let Go After Their Use").
    /// </summary>
    Stmt? HeldMember(ExpressionSyntax target, Func<Expr, Expr> next, SyntaxNode at)
    {
        var lettingGo = new List<Stmt>();
        if (target is ElementAccessExpressionSyntax { Expression: var indexed } element && model.GetTypeInfo(indexed).Type is { IsReferenceType: true } indexedType
            && model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true, IsStatic: false, ReturnsByRef: false } indexer
            && Getter(indexer) is { } indexGetter && Setter(indexer) is { } indexSetter)
        {
            var receiver = new LocalRef(Temporary(indexedType, indexed)) { Span = At(indexed) };
            if (LetGoOfLast(at) is { } receiverGo) lettingGo.Add(receiverGo);
            var holds = new List<Stmt> { new Assign(receiver, Expr(indexed)) { Span = At(indexed) } };
            var given = IndexArguments(element.ArgumentList, indexer);
            if (given.Length != indexer.Parameters.Length) return null;
            var indices = ImmutableArray.CreateBuilder<Expr>();
            for (int k = 0; k < given.Length; k++)
            {
                var index = new LocalRef(Temporary(indexer.Parameters[k].Type, element)) { Span = At(element) };
                if (LetGoOfLast(at) is { } indexGo) lettingGo.Add(indexGo);
                holds.Add(new Assign(index, given[k]) { Span = At(element) });
                indices.Add(index);
            }
            holds.Add(new ExprStmt(CallOn(indexSetter, receiver, false, [.. indices, next(CallOn(indexGetter, receiver, false, indices.ToImmutable(), at))], at)) { Span = At(at) });
            return new H.Block([.. holds, .. lettingGo]);
        }
        if (target is not MemberAccessExpressionSyntax { Expression: var instance } || model.GetTypeInfo(instance).Type is not { IsReferenceType: true } instanceType) return null;
        var member = model.GetSymbolInfo(target).Symbol;
        var held = new LocalRef(Temporary(instanceType, instance)) { Span = At(instance) };
        if (LetGoOfLast(at) is { } heldGo) lettingGo.Add(heldGo);
        var hold = new Assign(held, Expr(instance)) { Span = At(instance) };
        if (member is IPropertySymbol { IsIndexer: false, IsStatic: false, ReturnsByRef: false } property && Getter(property) is { } getter && Setter(property) is { } setter)
            return new H.Block([hold, new ExprStmt(CallOn(setter, held, false, [next(CallOn(getter, held, false, [], at))], at)) { Span = At(at) }, .. lettingGo]);
        if (member is IFieldSymbol { IsStatic: false } field && IsProgramClass(field.ContainingType))
        {
            var place = new FieldRef(held, ClassName(field.ContainingType), FieldName(field)) { Span = At(target) };
            return new H.Block([hold, new Assign(place, next(place)) { Span = At(at) }, .. lettingGo]);
        }
        return null;
    }

    /// <summary>An array's element as a place its array and index are evaluated for once, each held in a temporary, and the statement on it.</summary>
    Stmt HeldElement(ElementAccessExpressionSyntax element, ExpressionSyntax index, Func<Expr, Stmt> statement)
    {
        var array = Temporary(model.GetTypeInfo(element.Expression).Type, element.Expression);
        // The index as the element access converts it (a char to int; TO-DO "M6: Binder: the Platform's Stages").
        var at = Temporary(model.GetTypeInfo(index).ConvertedType ?? model.GetTypeInfo(index).Type, index);
        return H.Block.Of(new Assign(new LocalRef(array), Expr(element.Expression)) { Span = At(element) }, new Assign(new LocalRef(at), Expr(index)) { Span = At(element) },
            statement(new ArrayElement(new LocalRef(array), new LocalRef(at)) { Span = At(element) }));
    }

    /// <summary>
    /// An array's element whose array a variable or a field of the program holds (a static field, or a field of this, of a local or of a
    /// parameter), not volatile, and whose index is a constant, a variable or the built-in operators of them (PlainIndex): reading the
    /// array and the index again reads the same ones while nothing has run.
    /// </summary>
    bool PlainElement(ExpressionSyntax target) =>
        !SingleEvaluation(target) && IsArrayElement(target, out var element, out var index) && PlainIndex(index) && PlainArray(element.Expression);

    bool PlainIndex(ExpressionSyntax index) => model.GetConstantValue(index).HasValue || index switch
    {
        IdentifierNameSyntax => model.GetSymbolInfo(index).Symbol is ILocalSymbol or IParameterSymbol,
        ParenthesizedExpressionSyntax p => PlainIndex(p.Expression),
        BinaryExpressionSyntax b => model.GetSymbolInfo(b).Symbol is IMethodSymbol { MethodKind: MethodKind.BuiltinOperator } && PlainIndex(b.Left) && PlainIndex(b.Right),
        PrefixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.UnaryMinusExpression) || u.IsKind(SyntaxKind.BitwiseNotExpression) =>
            model.GetSymbolInfo(u).Symbol is IMethodSymbol { MethodKind: MethodKind.BuiltinOperator } && PlainIndex(u.Operand),
        _ => false,
    };

    bool PlainArray(ExpressionSyntax e) => e switch
    {
        ParenthesizedExpressionSyntax p => PlainArray(p.Expression),
        IdentifierNameSyntax when model.GetSymbolInfo(e).Symbol is ILocalSymbol or IParameterSymbol => true,
        IdentifierNameSyntax or MemberAccessExpressionSyntax when model.GetSymbolInfo(e).Symbol is not IFieldSymbol { IsVolatile: false, RefKind: RefKind.None } f
            || (f.IsStatic ? !InProgram(f) : !IsProgramType(f.ContainingType)) => false,
        IdentifierNameSyntax => true,
        MemberAccessExpressionSyntax access => model.GetSymbolInfo(access).Symbol is IFieldSymbol { IsStatic: true } || access.Expression is ThisExpressionSyntax
            || model.GetSymbolInfo(access.Expression).Symbol is ILocalSymbol or IParameterSymbol,
        _ => false,
    };

    bool SingleEvaluation(ExpressionSyntax target) => target switch
    {
        IdentifierNameSyntax or FieldExpressionSyntax => true,
        ElementAccessExpressionSyntax { Expression: IdentifierNameSyntax array, ArgumentList.Arguments: [{ Expression: var index }] } when IsArrayElement(target, out _, out _) =>
            model.GetSymbolInfo(array).Symbol is ILocalSymbol or IParameterSymbol
            && (index is LiteralExpressionSyntax || model.GetSymbolInfo(index).Symbol is ILocalSymbol or IParameterSymbol),
        // A rectangular array's element, the array a variable or a field and the indices variables or constants.
        ElementAccessExpressionSyntax { ArgumentList.Arguments: { Count: > 1 } indices } rectangular
            when model.GetTypeInfo(rectangular.Expression).Type is IArrayTypeSymbol { Rank: > 1 } && RectangularPlace(rectangular.Expression) is not null =>
            indices.All(index => index.Expression is LiteralExpressionSyntax || model.GetSymbolInfo(index.Expression).Symbol is ILocalSymbol or IParameterSymbol),
        MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is { IsStatic: true } => true,
        MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } => true,
        MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax instance } =>
            model.GetSymbolInfo(instance).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol { IsStatic: false, Type.IsValueType: true },
        ParenthesizedExpressionSyntax p => SingleEvaluation(p.Expression),
        _ => false,
    };

    /// <summary>
    /// x = v whose value is used (C#'s value is v, as stored): the store, then x read again, for a target evaluated
    /// once; for a property, v in a temporary, stored through the setter, and the temporary. An array element whose
    /// index the value could change is refused, since its index would be read after the value.
    /// </summary>
    Expr AssignmentValue(AssignmentExpressionSyntax a)
    {
        // An element of an array that is not a variable (a static field's), or whose value may contain an assignment or
        // increment (an object initializer among them): the array and the index held, once, then the value held, stored and
        // given (TO-DO "M6: Binder: Expressions III"; TO-DO "Native C#: Four Language Lowering Gaps Found by WebLingo").
        if (IsArrayElement(a.Left, out var heldElement, out var heldIndex)
            && (!SingleEvaluation(a.Left) || a.Right.DescendantNodesAndSelf().Any(n => n is AssignmentExpressionSyntax || n is ExpressionSyntax x && IncrementOf(x).Operand is not null)))
        {
            var array = new LocalRef(Temporary(model.GetTypeInfo(heldElement.Expression).Type, heldElement.Expression)) { Span = At(a) };
            var index = new LocalRef(Temporary(model.GetTypeInfo(heldIndex).ConvertedType ?? model.GetTypeInfo(heldIndex).Type, heldIndex)) { Span = At(a) };
            var value = new LocalRef(StatementTemporary(model.GetTypeInfo(a.Left).Type, a)) { Span = At(a) };
            return new Sequence([new Assign(array, Expr(heldElement.Expression)) { Span = At(a) }, new Assign(index, Expr(heldIndex)) { Span = At(a) },
                new Assign(value, Expr(a.Right)) { Span = At(a) }, new Assign(new ArrayElement(array, index) { Span = At(a) }, value) { Span = At(a) }], value) { Span = At(a) };
        }
        // An indexer's element whose object is a reference (a dictionary's; TO-DO "Self-Hosting: Constructs the Compiler Uses"):
        // the object and the index arguments held, once, in C#'s order, then the value held, stored through the set
        // accessor, and given.
        if (a.Left is ElementAccessExpressionSyntax indexed && model.GetSymbolInfo(indexed).Symbol is IPropertySymbol { IsIndexer: true, ReturnsByRef: false, IsStatic: false } indexer
            && Setter(indexer) is { } indexSetter && model.GetTypeInfo(indexed.Expression).Type is { IsReferenceType: true } indexedType)
        {
            // The object and the indices let go of what they hold once the set accessor has it (LetGo), the value as its
            // statement has used it (StatementTemporary).
            var lettingGo = new List<Stmt>();
            var receiver = new LocalRef(Temporary(indexedType, indexed.Expression)) { Span = At(a) };
            if (LetGoOfLast(a) is { } receiverGo) lettingGo.Add(receiverGo);
            var held = new List<Stmt> { new Assign(receiver, Expr(indexed.Expression)) { Span = At(a) } };
            var indices = IndexArguments(indexed.ArgumentList, indexer);
            var heldIndices = new List<Expr>();
            for (int i = 0; i < indices.Length; i++)
            {
                var index = new LocalRef(Temporary(indexSetter.Parameters[i].Type, a)) { Span = At(a) };
                if (LetGoOfLast(a) is { } indexGo) lettingGo.Add(indexGo);
                held.Add(new Assign(index, indices[i]) { Span = At(a) });
                heldIndices.Add(index);
            }
            var stored = new LocalRef(StatementTemporary(model.GetTypeInfo(a.Left).Type, a)) { Span = At(a) };
            held.Add(new Assign(stored, Expr(a.Right)) { Span = At(a) });
            held.Add(new ExprStmt(CallOn(indexSetter, receiver, false, [.. heldIndices, stored], a)) { Span = At(a) });
            return new Sequence([.. held, .. lettingGo], stored) { Span = At(a) };
        }
        // A reference a call returns (a span's element through a call or a field's span), or another variable C# takes the
        // address of: its place bound once, as C# evaluates the target first, then the value held, stored there and given
        // (TO-DO "Native C#: Stackalloc With an Initializer, and a Span's Element Through a Field or a Call").
        if (ReturnsReference(a.Left) || !SingleEvaluation(a.Left) && IsVariable(a.Left))
        {
            var given = new LocalRef(StatementTemporary(model.GetTypeInfo(a.Left).Type, a)) { Span = At(a) };
            var bound = ByReference(a.Left, _ => new Sequence([new Assign(given, Expr(a.Right)) { Span = At(a) }], given) { Span = At(a) }, a);
            return new Sequence([.. Flattened(bound)], given) { Span = At(a) };
        }
        if (!SingleEvaluation(a.Left)) return Fail<Expr>(a, "an assignment whose value is used, to a member of a computed object", new Const(0, HType.I32));
        if (model.GetSymbolInfo(a.Left).Symbol is IPropertySymbol)
        {
            var held = StatementTemporary(model.GetTypeInfo(a.Left).Type, a);
            return new Sequence([new Assign(new LocalRef(held), Expr(a.Right)) { Span = At(a) }, Store(a.Left, new LocalRef(held), a)], new LocalRef(held)) { Span = At(a) };
        }
        if (IsArrayElement(a.Left, out _, out _) && a.Right.DescendantNodesAndSelf().Any(n => n is AssignmentExpressionSyntax || n is ExpressionSyntax x && IncrementOf(x).Operand is not null))
            return Fail<Expr>(a, "an assignment whose value is used, to an element its value may move", new Const(0, HType.I32));
        return new Sequence([Store(a.Left, Expr(a.Right), a)], Expr(a.Left)) { Span = At(a) };
    }

    /// <summary>
    /// x++ and ++x whose value is used: the old value or the new one, in a temporary, and the store; x is evaluated once.
    /// A target that reading and storing would evaluate twice is held as the statement forms hold it (TO-DO "Native C#: An
    /// Increment of a Computed Object's Member"): a reference a call returns, bound once; an array's element, its array and
    /// index held; a member of a computed object or an indexer's element, its object and arguments held; another variable,
    /// its place bound once.
    /// </summary>
    Expr IncrementValue(ExpressionSyntax e, ExpressionSyntax operand, BinaryOp op)
    {
        var held = StatementTemporary(model.GetTypeInfo(operand).Type, e);
        var postfix = e is PostfixUnaryExpressionSyntax;
        if (SingleEvaluation(operand))
        {
            Stmt[] steps = postfix
                ? [new Assign(new LocalRef(held), Expr(operand)) { Span = At(e) }, Store(operand, Compute(op, operand, One(operand), e), e)]
                : [new Assign(new LocalRef(held), Compute(op, operand, One(operand), e)) { Span = At(e) }, Store(operand, new LocalRef(held), e)];
            return new Sequence([.. steps], new LocalRef(held)) { Span = At(e) };
        }
        // The value stored on a place read as current: the old value held and the new one given, or the new one held and given.
        Expr Next(Expr current) => postfix
            ? new Sequence([new Assign(new LocalRef(held), current) { Span = At(e) }], Compute(op, operand, One(operand), e, new LocalRef(held))) { Span = At(e) }
            : new Sequence([new Assign(new LocalRef(held), Compute(op, operand, One(operand), e, current)) { Span = At(e) }], new LocalRef(held)) { Span = At(e) };
        var stored = ReturnsReference(operand) ? ByReference(operand, Next, e)
            : IsArrayElement(operand, out var element, out var index) ? HeldElement(element, index, place => new Assign(place, Next(place)) { Span = At(e) })
            : HeldMember(operand, Next, e) ?? (IsVariable(operand) ? ByReference(operand, Next, e) : null);
        return stored is null ? Fail<Expr>(e, "an increment whose value is used, of this target", new Const(0, HType.I32))
            : new Sequence([.. Flattened(stored)], new LocalRef(held)) { Span = At(e) };
    }

    /// <summary>
    /// x op= v whose value is used, where x is a property or a target that reading and storing would evaluate twice: the
    /// new value held, stored and given, the target held as an increment's is (IncrementValue; TO-DO "Native C#: An
    /// Increment of a Computed Object's Member").
    /// </summary>
    Expr CompoundValue(AssignmentExpressionSyntax a, BinaryOp op)
    {
        var held = StatementTemporary(model.GetTypeInfo(a.Left).Type, a);
        if (SingleEvaluation(a.Left))
            return new Sequence([new Assign(new LocalRef(held), Compute(op, a.Left, CompoundOperand(a, op), a)) { Span = At(a) }, Store(a.Left, new LocalRef(held), a)],
                new LocalRef(held)) { Span = At(a) };
        Expr Next(Expr current) =>
            new Sequence([new Assign(new LocalRef(held), Compute(op, a.Left, CompoundOperand(a, op), a, current)) { Span = At(a) }], new LocalRef(held)) { Span = At(a) };
        var stored = ReturnsReference(a.Left) ? ByReference(a.Left, Next, a)
            : IsArrayElement(a.Left, out var element, out var index) ? HeldElement(element, index, place => new Assign(place, Next(place)) { Span = At(a) })
            : HeldMember(a.Left, Next, a) ?? (IsVariable(a.Left) ? ByReference(a.Left, Next, a) : null);
        return stored is null ? Fail<Expr>(a, "a compound assignment whose value is used, to this target", new Const(0, HType.I32))
            : new Sequence([.. Flattened(stored)], new LocalRef(held)) { Span = At(a) };
    }

    /// <summary>A statement's statements without the blocks around them, as a sequence expression holds them (HNIR's NCP0019).</summary>
    static IEnumerable<Stmt> Flattened(Stmt statement) => statement is H.Block block ? block.Statements.SelectMany(Flattened) : [statement];

    static BinaryOp? CompoundOperator(SyntaxKind k) => k switch
    {
        SyntaxKind.AddAssignmentExpression => BinaryOp.Add, SyntaxKind.SubtractAssignmentExpression => BinaryOp.Sub,
        SyntaxKind.MultiplyAssignmentExpression => BinaryOp.Mul, SyntaxKind.DivideAssignmentExpression => BinaryOp.Div,
        SyntaxKind.ModuloAssignmentExpression => BinaryOp.Rem,
        SyntaxKind.AndAssignmentExpression => BinaryOp.And, SyntaxKind.OrAssignmentExpression => BinaryOp.Or,
        SyntaxKind.ExclusiveOrAssignmentExpression => BinaryOp.Xor,
        SyntaxKind.LeftShiftAssignmentExpression => BinaryOp.Shl, SyntaxKind.RightShiftAssignmentExpression => BinaryOp.Shr,
        _ => null,
    };

    static (ExpressionSyntax? Operand, BinaryOp Op) IncrementOf(ExpressionSyntax e) => e switch
    {
        PostfixUnaryExpressionSyntax p when p.IsKind(SyntaxKind.PostIncrementExpression) => (p.Operand, BinaryOp.Add),
        PostfixUnaryExpressionSyntax p when p.IsKind(SyntaxKind.PostDecrementExpression) => (p.Operand, BinaryOp.Sub),
        PrefixUnaryExpressionSyntax p when p.IsKind(SyntaxKind.PreIncrementExpression) => (p.Operand, BinaryOp.Add),
        PrefixUnaryExpressionSyntax p when p.IsKind(SyntaxKind.PreDecrementExpression) => (p.Operand, BinaryOp.Sub),
        _ => (null, BinaryOp.Add),
    };

    /// <summary>The 1 that ++ and -- add: of the operand's type, or an int for the narrow kinds, which C# promotes.</summary>
    Expr One(ExpressionSyntax operand) => Type(model.GetTypeInfo(operand).Type, operand) switch
    {
        // decimal?'s 1: the core's struct of its words, wrapped (TO-DO "Native C#: Lifted decimal Operators").
        NullableType { Value: var d } when d == DecimalType => new MakeNullable(DecimalConstant(1m, operand)),
        NullableType { Value: var v } => new MakeNullable(new Const(ConstantOf(1, IsNarrow(v) ? HType.I32 : v), IsNarrow(v) ? HType.I32 : v)),
        var t when (t.IsInteger || t.IsFloating) && !IsNarrow(t) => new Const(ConstantOf(1, t), t),
        var t when t == DecimalType => DecimalConstant(1m, operand),
        _ => new Const(1, HType.I32),
    };

    Expr Compute(BinaryOp op, ExpressionSyntax target, Expr operand, SyntaxNode at, Expr? read = null)
    {
        // A target whose operand awaits: its value read before the await (Async.cs's Spill).
        var current = (_spilledReads is not null && _spilledReads.TryGetValue(target, out var spilledRead) ? spilledRead : null) ?? read ?? Expr(target);
        if (IsDecimal(model.GetTypeInfo(target).Type)) return DecimalBinary(op, current, operand, at);
        // On a delegate, += and -= combine and remove (TO-DO "M6: Combined Delegates and Events").
        if (model.GetTypeInfo(target).Type is { TypeKind: TypeKind.Delegate } && op is BinaryOp.Add or BinaryOp.Sub)
            return op == BinaryOp.Add ? new CombineDelegates(current, operand) { Span = At(at) } : new RemoveDelegate(current, operand) { Span = At(at) };
        if (IsVectorClass(model.GetTypeInfo(target).Type)) return new Binary(op, current, operand) { Span = At(at) };
        // x += y and x++ with a user-defined operator call it: op_Addition(x, y), op_Increment(x).
        if (model.GetSymbolInfo(at).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator } compound)
            return CallOn(compound, null, false, compound.Parameters.Length == 1 ? [current] : [current, operand], at);
        var type = Type(model.GetTypeInfo(target).Type, target);
        // bool?'s &=, |= and ^= (TO-DO "Native C#: bool?'s Three-Valued Logic"): the target's value and the operand, each once.
        if (type is NullableType { Value: PrimitiveType { Kind: PrimitiveKind.Bool } } nullableBool && op is BinaryOp.And or BinaryOp.Or or BinaryOp.Xor)
        {
            var heldCurrent = new LocalRef(Temporary(model.GetTypeInfo(target).Type, at)) { Span = At(at) };
            var heldOperand = new LocalRef(Temporary(model.GetTypeInfo(target).Type, at)) { Span = At(at) };
            return new Sequence([new Assign(heldCurrent, current) { Span = At(at) }, new Assign(heldOperand, operand) { Span = At(at) }],
                ThreeValued(op, heldCurrent, heldOperand, nullableBool, at)) { Span = At(at) };
        }
        // decimal?'s compound assignment, ++ and --: the core's arithmetic on the target's value and the operand, each read once,
        // none where either has none (TO-DO "Native C#: Lifted decimal Operators").
        if (type is NullableType { Value: var heldValue } nullableDecimal && heldValue == DecimalType)
        {
            var heldCurrent = new LocalRef(Temporary(model.GetTypeInfo(target).Type, at)) { Span = At(at) };
            var heldOperand = new LocalRef(Temporary(model.GetTypeInfo(target).Type, at)) { Span = At(at) };
            return new Sequence([new Assign(heldCurrent, current) { Span = At(at) }, new Assign(heldOperand, operand) { Span = At(at) }],
                new Conditional(new Binary(BinaryOp.LogicalAnd, new HasValue(heldCurrent), new HasValue(heldOperand)) { Span = At(at) },
                    new MakeNullable(DecimalBinary(op, new ValueOf(heldCurrent, false), new ValueOf(heldOperand, false), at)) { Span = At(at) },
                    new Default(nullableDecimal) { Span = At(at) }) { Span = At(at) }) { Span = At(at) };
        }
        if (type is NullableType nullable) return LiftedArithmetic(op, current, operand, nullable, at);
        var isChecked = model.GetOperation(at) is ICompoundAssignmentOperation { IsChecked: true } or IIncrementOrDecrementOperation { IsChecked: true };
        // In a checked context, +, - and * are the core's checked ones; the other operators are the same in either context.
        if (isChecked && !IsNarrow(type) && op is BinaryOp.Add or BinaryOp.Sub or BinaryOp.Mul)
            return CheckedOperation(op, model.GetTypeInfo(target).Type!) is { } checkedName
                ? CoreCall(NativeCore.CheckedName, checkedName, at, [], current, operand)
                : Fail<Expr>(at, "a checked operation of this type", current);
        if (!IsNarrow(type)) return new Binary(op, current, operand) { Span = At(at) };
        // Roslyn converts the operand to int, but for an enum's operators, which take the enum (or its underlying type) itself.
        var narrowOperand = operand is Const { Type: var constantType } && IsNarrow(constantType) || model.GetTypeInfo(target).Type is { TypeKind: TypeKind.Enum };
        var left = new H.Convert(current, HType.I32);
        var right = narrowOperand ? new H.Convert(operand, HType.I32) : operand;
        if (isChecked)
        {
            // A narrow type's, checked: C#'s int arithmetic, checked, then the checked conversion back (TO-DO "Native C#: Checked Conversions").
            var int32 = model.Compilation.GetSpecialType(SpecialType.System_Int32);
            Expr checkedWide = CheckedOperation(op, int32) is { } intName ? CoreCall(NativeCore.CheckedName, intName, at, [], left, right) : new Binary(op, left, right) { Span = At(at) };
            return CheckedConversion(checkedWide, int32, model.GetTypeInfo(target).Type, at) ?? Fail<Expr>(at, "a checked operation of this type", current);
        }
        var wide = new Binary(op, left, right) { Span = At(at) };
        return new H.Convert(wide, type) { Span = At(at) };
    }

    /// <summary>The kinds C# computes on as int: sbyte, byte, short, ushort and char.</summary>
    static bool IsNarrow(HType t) => t is PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.I16 or PrimitiveKind.U16 or PrimitiveKind.Char };

    /// <summary>
    /// An assignment of a value to a target. A property is assigned through its set or init accessor; a get-only
    /// auto-property, which C# lets a constructor assign, through its backing field.
    /// </summary>
    /// <summary>
    /// c ? ref x : ref y as a place: what the address of x or of y, as c chooses, points to (TO-DO "M6: Binder: Expressions III"); nothing
    /// moves objects natively, so the address stays good while the place is.
    /// </summary>
    Expr ChosenPlace(ConditionalExpressionSyntax chosen)
    {
        var pointer = new PointerType(Type(model.GetTypeInfo(chosen).Type, chosen));
        Expr AddressOfPlace(RefExpressionSyntax place) => new H.Convert(new AddressOf(Target(place.Expression)) { Span = At(place) }, pointer) { Span = At(place) };
        return new Deref(new Conditional(Expr(chosen.Condition), AddressOfPlace((RefExpressionSyntax)chosen.WhenTrue), AddressOfPlace((RefExpressionSyntax)chosen.WhenFalse)) { Span = At(chosen) })
            { Span = At(chosen) };
    }

    Stmt Store(ExpressionSyntax target, Expr value, SyntaxNode at)
    {
        // A volatile field: a release (VolatileWrite).
        if (model.GetSymbolInfo(target).Symbol is IFieldSymbol { IsVolatile: true } volatileField) return VolatileWrite(Target(target), value, volatileField, at);
        // A union's field that shares its first's storage: the value's bits, reinterpreted, stored there.
        if (model.GetSymbolInfo(target).Symbol is IFieldSymbol { IsStatic: false } shared && UnionStorage(shared) is { } storage)
            return new Assign(FieldOf(storage, (target as MemberAccessExpressionSyntax)?.Expression, target), new BitCast(value, Type(storage.Type, at)) { Span = At(at) }) { Span = At(at) };
        // (c ? ref x : ref y) = v: the chosen place, bound first, then v stored in it, as C# evaluates them.
        var unwrapped = target;
        while (unwrapped is ParenthesizedExpressionSyntax parenthesized) unwrapped = parenthesized.Expression;
        if (unwrapped is ConditionalExpressionSyntax { WhenTrue: RefExpressionSyntax, WhenFalse: RefExpressionSyntax } chosen)
            return new Assign(ChosenPlace(chosen), value) { Span = At(at) };
        // A property or indexer that returns a reference is stored through, as a ref-returning method's result is.
        if (model.GetSymbolInfo(target).Symbol is not IPropertySymbol property || property.ReturnsByRef)
            return new Assign(Target(target), value) { Span = At(at) };
        var instance = (target as MemberAccessExpressionSyntax)?.Expression;
        // x[i] = v with an indexer: its set accessor, on the receiver, the index arguments and then the value.
        if (property.IsIndexer)
            return target is ElementAccessExpressionSyntax indexed && Setter(property) is { } indexSetter
                ? new ExprStmt(CallOf(indexSetter, indexed.Expression, [.. IndexArguments(indexed.ArgumentList, property), value], target)) { Span = At(at) }
                : Fail<Stmt>(target, "an assignment to this indexer", H.Block.Of());
        if (Setter(property) is { } setter) return new ExprStmt(CallOf(setter, instance, [value], target)) { Span = At(at) };
        if (Backing(property) is { } backing) return new Assign(FieldOf(backing, instance, target), value) { Span = At(at) };
        return Fail<Stmt>(target, "an assignment to this property", H.Block.Of());
    }

    Expr Target(ExpressionSyntax e) => e is ThisExpressionSyntax ? ThisRef(e)
        : PointerPlace(e) is { } pointed ? pointed
        : e is ParenthesizedExpressionSyntax parenthesized ? Target(parenthesized.Expression)
        : RectangularElement(e) is { } rectangularPlace ? rectangularPlace
        : model.GetSymbolInfo(e).Symbol is IMethodSymbol { ReturnsByRef: true } or IMethodSymbol { ReturnsByRefReadonly: true }
            or IPropertySymbol { ReturnsByRef: true } or IPropertySymbol { ReturnsByRefReadonly: true } ? Unconverted(e)
        : IsArrayElement(e, out var element, out var index)
        ? IsIndex(index) ? IndexedTarget(element, index) : new ArrayElement(Expr(element.Expression), Expr(index)) { Span = At(e) }
        : model.GetSymbolInfo(e).Symbol switch
    {
        ILocalSymbol or IParameterSymbol => Variable(model.GetSymbolInfo(e).Symbol!, e),
        IFieldSymbol shared when UnionStorage(shared) is not null => Fail<Expr>(e, "a reference to a union's field that shares another's storage", new Const(0, HType.I32)),
        IFieldSymbol f => Field(e is MemberAccessExpressionSyntax ma ? ma.Expression : null, f, e),
        // A field-like event assigned in its class (`Changed = null`): its delegate.
        IEventSymbol ev when IsFieldLike(ev) && IsProgramType(ev.ContainingType) => EventField(ev, !ev.IsStatic && e is MemberAccessExpressionSyntax owner ? owner.Expression : null, e),
        // c ? ref x : ref y, parenthesized or not: the chosen place (TO-DO "M6: Binder: Refusals IV").
        _ when Unparenthesized(e) is ConditionalExpressionSyntax { WhenTrue: RefExpressionSyntax, WhenFalse: RefExpressionSyntax } chosenTarget => ChosenPlace(chosenTarget),
        _ => Fail<Expr>(e, "this assignment target", new Const(0, HType.I32)),
    };

    /// <summary>A place through a pointer: *p, p[i] or p-&gt;f; null for any other expression.</summary>
    Expr? PointerPlace(ExpressionSyntax e) => e switch
    {
        PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PointerIndirectionExpression } star => new Deref(Expr(star.Operand)) { Span = At(e) },
        ElementAccessExpressionSyntax { ArgumentList.Arguments: [var index] } element when model.GetTypeInfo(element.Expression).Type is IPointerTypeSymbol =>
            PointerElement(Expr(element.Expression), Expr(index.Expression), e),
        MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.PointerMemberAccessExpression } arrow when model.GetSymbolInfo(arrow).Symbol is IFieldSymbol f =>
            new FieldRef(new Deref(Expr(arrow.Expression)) { Span = At(e) }, ClassName(f.ContainingType), FieldName(f)) { Span = At(e) },
        _ => null,
    };

    /// <summary>
    /// A return of a value, or for return ref (and => ref), of the place itself. An IEnumerable&lt;T&gt;'s GetEnumerator
    /// that returns an enumerator it keeps (a field, a static field, this, or what a method of the program returns that
    /// gives one) returns a new SharedEnumerator of it instead, since foreach frees the enumerator it gets (TO-DO "M5: The
    /// Parser Natively").
    /// </summary>
    Stmt Returning(ExpressionSyntax value, SyntaxNode at) => value is RefExpressionSyntax reference
        ? new H.Return(Target(reference.Expression)) { Span = At(at) }
        : model.GetEnclosingSymbol(value.SpanStart) is IMethodSymbol method && GivesEnumerators(method)
            && Kept(model, value, new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default))
            ? new H.Return(method.ReturnType is INamedTypeSymbol { TypeArguments: [var element] }
                ? CoreCall("NativeCore.SharedEnumerator`1", "Of", at, [TypeArgument(element, at)], Expr(value))
                : CoreCall("NativeCore.SharedEnumerator", "Of", at, [], Expr(value))) { Span = At(at) }
            : new H.Return(Expr(value)) { Span = At(at) };

    /// <summary>
    /// Whether an expression gives an object something keeps: a field's or a static field's, this, or what a method or a
    /// property getter of the program returns that gives one (Roslyn's SpecializedCollections.EmptyEnumerator&lt;T&gt;(), a
    /// static singleton, which SyntaxTokenList's GetEnumerator returns; TO-DO "Self-Hosting: Stage 1").
    /// </summary>
    static bool Kept(SemanticModel model, ExpressionSyntax e, HashSet<IMethodSymbol> visiting) => e switch
    {
        ParenthesizedExpressionSyntax p => Kept(model, p.Expression, visiting),
        CastExpressionSyntax c => Kept(model, c.Expression, visiting),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed => Kept(model, suppressed.Operand, visiting),
        ThisExpressionSyntax => true,
        // A library's or the core's C# view says so of a body it does not have (DeclarationsOnly; TO-DO "Modules: The Native Core as a .nlib").
        ThrowExpressionSyntax { Expression: PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } } => true,
        _ => model.GetSymbolInfo(e).Symbol switch
        {
            IFieldSymbol => true,
            IMethodSymbol method when e is InvocationExpressionSyntax => ReturnsKept(model.Compilation, method, visiting),
            IPropertySymbol { GetMethod: { } getter } => ReturnsKept(model.Compilation, getter, visiting),
            _ => false,
        },
    };

    /// <summary>Whether a method of the program, not a GetEnumerator (whose results are new), returns something kept (Kept).</summary>
    internal static bool ReturnsKept(Compilation compilation, IMethodSymbol method, HashSet<IMethodSymbol> visiting)
    {
        method = method.OriginalDefinition;
        if (GivesEnumerators(method) || !visiting.Add(method)) return false;
        static IEnumerable<ExpressionSyntax> Returned(SyntaxNode body) => body
            .DescendantNodes(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<ReturnStatementSyntax>().Select(r => r.Expression).OfType<ExpressionSyntax>();
        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var syntax = reference.GetSyntax();
            IEnumerable<ExpressionSyntax> returned = syntax switch
            {
                BaseMethodDeclarationSyntax { ExpressionBody: { } arrow } => [arrow.Expression],
                BaseMethodDeclarationSyntax { Body: { } body } => Returned(body),
                AccessorDeclarationSyntax { ExpressionBody: { } arrow } => [arrow.Expression],
                AccessorDeclarationSyntax { Body: { } body } => Returned(body),
                ArrowExpressionClauseSyntax arrow => [arrow.Expression],
                _ => [],
            };
            var model = compilation.GetSemanticModel(syntax.SyntaxTree);
            if (returned.Any(r => Kept(model, r, visiting))) return true;
        }
        return false;
    }

    /// <summary>
    /// Whether a method is its type's implementation of IEnumerable&lt;T&gt;.GetEnumerator, or of the non-generic
    /// IEnumerable's (TO-DO "Self-Hosting: Stage 1"), whose result foreach frees.
    /// </summary>
    static bool GivesEnumerators(IMethodSymbol m)
    {
        bool Implements(SpecialType enumerable) => m.ContainingType.AllInterfaces.Any(i => i.OriginalDefinition.SpecialType == enumerable
            && SymbolEqualityComparer.Default.Equals(m.ContainingType.FindImplementationForInterfaceMember(i.GetMembers("GetEnumerator")[0]), m));
        return m.Parameters.IsEmpty
            && (m.ReturnType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerator_T }
                    && Implements(SpecialType.System_Collections_Generic_IEnumerable_T)
                || m.ReturnType.SpecialType == SpecialType.System_Collections_IEnumerator && Implements(SpecialType.System_Collections_IEnumerable));
    }
}
