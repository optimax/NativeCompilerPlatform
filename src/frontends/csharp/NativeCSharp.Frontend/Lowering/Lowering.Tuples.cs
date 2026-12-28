// The lowering's tuples and deconstruction (Lowering.cs).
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
    /// A tuple literal (a, b): a ValueTuple of the tuple type it is converted to, whose elements Roslyn converts to that
    /// type's, in a temporary: the elements stored in order, then the temporary.
    /// </summary>
    Expr Tuple(TupleExpressionSyntax tuple)
    {
        var info = model.GetTypeInfo(tuple);
        // One converted to a T? of a tuple is built as that tuple, its elements converted to its (TO-DO "M6: Binder: the Platform's Stages").
        var type = info.ConvertedType is INamedTypeSymbol { IsTupleType: true } converted ? converted
            : NullableOf(info.ConvertedType) is INamedTypeSymbol { IsTupleType: true } liftedTuple ? liftedTuple : info.Type;
        if (type is not INamedTypeSymbol { IsTupleType: true } || !IsProgramStruct(type)) return Fail<Expr>(tuple, "a tuple of this type", new Const(0, HType.I32));
        var held = new LocalRef(Temporary(type, tuple)) { Span = At(tuple) };
        var stores = new List<Stmt> { new Assign(held, new Default(Type(type, tuple))) { Span = At(tuple) } };
        for (int i = 0; i < tuple.Arguments.Count; i++)
            stores.Add(new Assign(new FieldRef(held, ClassName(type), $"Item{i + 1}"), Expr(tuple.Arguments[i].Expression)) { Span = At(tuple.Arguments[i]) });
        return new Sequence([.. stores], held) { Span = At(tuple) };
    }

    /// <summary>A value deconstruction holds: an evaluated value of a C# type, or a tuple literal's elements, each held.</summary>
    sealed record Held(Expr? Value, ITypeSymbol? Type, ImmutableArray<Held> Parts);

    /// <summary>
    /// (x, y) = v and var (a, b) = v: v is evaluated first, a tuple literal element by element, any other value into a
    /// temporary; then each target is assigned, left to right, nested ones in turn, converting where C# does: a tuple's
    /// elements, or the parts v's Deconstruct method gives. Targets are discards, new variables, and variables and
    /// fields that evaluating after v cannot change.
    /// </summary>
    Stmt Deconstruction(AssignmentExpressionSyntax a)
    {
        var statements = new List<Stmt>();
        var held = Evaluated(a.Right, a.Left, statements);
        AssignTo(a.Left, held, statements, a);
        return new H.Block([.. statements]) { Span = At(a) };
    }

    /// <summary>The targets of a deconstructing target, in order: a tuple's, or a parenthesized designation's; null for one target.</summary>
    static IReadOnlyList<SyntaxNode>? Parts(SyntaxNode target) => target switch
    {
        TupleExpressionSyntax t => [.. t.Arguments.Select(a => (SyntaxNode)a.Expression)],
        DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax p } => p.Variables,
        ParenthesizedVariableDesignationSyntax p => p.Variables,
        _ => null,
    };

    /// <summary>
    /// The right side of a deconstruction, evaluated into temporaries: a tuple literal's elements one by one. They, and the
    /// parts a Deconstruct method gives (AssignTo), let go of what they hold as the statement ends (StatementTemporary).
    /// </summary>
    Held Evaluated(ExpressionSyntax value, SyntaxNode target, List<Stmt> statements)
    {
        if (value is TupleExpressionSyntax tuple && Parts(target) is { } parts && parts.Count == tuple.Arguments.Count)
            return new Held(null, null, [.. tuple.Arguments.Select((a, i) => Evaluated(a.Expression, parts[i], statements))]);
        var info = model.GetTypeInfo(value);
        var type = info.ConvertedType ?? info.Type;
        var temporary = new LocalRef(StatementTemporary(type, value)) { Span = At(value) };
        statements.Add(new Assign(temporary, Expr(value)) { Span = At(value) });
        return new Held(temporary, type, []);
    }

    /// <summary>A deconstruction's target assigned what it holds; a deconstructing one takes a tuple's elements in turn.</summary>
    void AssignTo(SyntaxNode target, Held held, List<Stmt> statements, SyntaxNode at)
    {
        if (Parts(target) is { } parts)
        {
            if (held.Value is null)
            {
                for (int i = 0; i < parts.Count; i++) AssignTo(parts[i], held.Parts[i], statements, at);
                return;
            }
            if (held.Type is not INamedTypeSymbol { IsTupleType: true, TupleElements: var elements } tupleType || elements.Length != parts.Count)
            {
                // v.Deconstruct(out p1, ..., out pn), an instance method of v's type, into temporaries; then each part.
                if (held.Type?.GetMembers("Deconstruct").OfType<IMethodSymbol>()
                        .SingleOrDefault(m => !m.IsStatic && m.Parameters.Length == parts.Count && m.Parameters.All(p => p.RefKind == RefKind.Out)) is not { } deconstruct)
                {
                    Fail<object?>(target, "a deconstruction through this Deconstruct method", null);
                    return;
                }
                var outs = deconstruct.Parameters.Select(p => new LocalRef(StatementTemporary(p.Type, target)) { Span = At(target) }).ToList();
                statements.Add(new ExprStmt(CallOn(deconstruct, held.Value, false, [.. outs], target)) { Span = At(target) });
                for (int i = 0; i < parts.Count; i++) AssignTo(parts[i], new Held(outs[i], deconstruct.Parameters[i].Type, []), statements, at);
                return;
            }
            for (int i = 0; i < parts.Count; i++)
                AssignTo(parts[i], new Held(new FieldRef(held.Value, ClassName(tupleType), $"Item{i + 1}") { Span = At(target) }, elements[i].Type, []), statements, at);
            return;
        }
        switch (target)
        {
            case DiscardDesignationSyntax or DeclarationExpressionSyntax { Designation: DiscardDesignationSyntax }:
                return;
            case IdentifierNameSyntax when model.GetSymbolInfo(target).Symbol is IDiscardSymbol:
                return;
            case SingleVariableDesignationSyntax or DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax }:
            {
                var designation = target as SingleVariableDesignationSyntax ?? (SingleVariableDesignationSyntax)((DeclarationExpressionSyntax)target).Designation;
                var local = (ILocalSymbol)model.GetDeclaredSymbol(designation)!;
                // A local a lambda captures is the closure's field, which the deconstruction only assigns.
                var variable = _closureOf.ContainsKey(local) ? Variable(local, designation) : new LocalRef(DeclareLocal(local, Type(local.Type, designation))) { Span = At(designation) };
                if (Converted(held, local.Type, designation) is { } value) statements.Add(new Assign(variable, value) { Span = At(designation) });
                return;
            }
            case ExpressionSyntax place when IsUnchangedTarget(place):
                if (Converted(held, model.GetTypeInfo(place).Type, place) is { } stored) statements.Add(Store(place, stored, at));
                return;
            default:
                Fail<object?>(target, "this deconstruction target", null);
                return;
        }
    }

    /// <summary>
    /// A held value converted to a target's type: as it is for an identity, else C#'s implicit numeric or reference conversion, as
    /// Adapted makes it, an array that would natively be another refused (TO-DO "Native C#: An Array Whose Elements Change Their
    /// Representation Converted as the Same Array").
    /// </summary>
    Expr? Converted(Held held, ITypeSymbol? to, SyntaxNode at)
    {
        if (held.Value is not { } value || held.Type is not { } from || to is null) return Fail<Expr?>(at, "this deconstruction", null);
        var conversion = model.Compilation.ClassifyConversion(from, to);
        if (conversion.IsIdentity) return value;
        return conversion is { IsImplicit: true, IsNumeric: true } or { IsImplicit: true, IsReference: true }
            ? Adapted(value, from, to, at) ?? Fail<Expr?>(at, $"an array converted to '{Generically(to)}' by a deconstruction", null)
            : Fail<Expr?>(at, "this deconstruction conversion", null);
    }

    /// <summary>A target whose place evaluating the deconstructed value first cannot change: a variable, or a field of this or of a variable.</summary>
    bool IsUnchangedTarget(ExpressionSyntax e) => e switch
    {
        IdentifierNameSyntax => model.GetSymbolInfo(e).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol or IPropertySymbol,
        MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or IdentifierNameSyntax } m =>
            model.GetSymbolInfo(m).Symbol is IFieldSymbol or IPropertySymbol { IsIndexer: false }
            && (m.Expression is ThisExpressionSyntax || model.GetSymbolInfo(m.Expression).Symbol is ILocalSymbol or IParameterSymbol or INamedTypeSymbol),
        // An array's element, the array such a target and the index of variables and constants (TO-DO "M6: Binder: Expressions II"),
        // a ref-returning indexer (Span<T>[i]), and an indexer's, set through its set accessor (TO-DO "M6: Binder: the Rest").
        ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ NameColon: null, Expression: var index }] } element
            when IsArrayElement(element, out _, out _) || ReturnsReference(element) || model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true, SetMethod: not null } =>
            IsUnchangedTarget(element.Expression) && Pure(index),
        _ => false,
    };

    /// <summary>An index of constants and variables only, which gives the same value wherever it is evaluated.</summary>
    bool Pure(ExpressionSyntax e) => e switch
    {
        LiteralExpressionSyntax => true,
        IdentifierNameSyntax => model.GetSymbolInfo(e).Symbol is ILocalSymbol or IParameterSymbol,
        ParenthesizedExpressionSyntax p => Pure(p.Expression),
        BinaryExpressionSyntax b => Pure(b.Left) && Pure(b.Right) && model.GetSymbolInfo(b).Symbol is not IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator },
        _ => false,
    };

    /// <summary>
    /// C#'s lifted operators on T?, when an operand is one: == and != with null test for a value; == and != between two
    /// are equal when both have none or both have equal values; the relations are false when either has none; arithmetic,
    /// bitwise and shift operators yield none when either has none, but bool?'s & and | are three-valued (ThreeValued). Null
    /// when the operator is not lifted.
    /// </summary>
    /// <summary>An element of an operand of tuple equality: its value, held, and its type; a tuple literal's elements; or neither, the null literal.</summary>
    sealed record TupleItem(Expr? Value, ITypeSymbol? Type, ImmutableArray<TupleItem> Items);

    /// <summary>
    /// (a, b) == (c, d) and != (ITupleBinaryOperation; TO-DO "Native C#: Tuple Equality"), as C# evaluates them: the left
    /// operand, then the right, a tuple literal element by element and another tuple whole, each held in a temporary; then
    /// each pair of elements, in order, by its own == or != (<see cref="PairCompared"/>), nested tuples pair by pair, joined
    /// by &amp;&amp; for == and || for !=, so the first pair that decides ends it. HNIR's Eq of two tuples would compare nothing.
    /// </summary>
    Expr TupleEquality(BinaryExpressionSyntax b)
    {
        var equal = b.IsKind(SyntaxKind.EqualsExpression);
        var held = new List<Stmt>();
        var compared = TupleItems(b.Left, held) is { } left && TupleItems(b.Right, held) is { } right ? TupleCompared(left, right, equal, b) : null;
        return compared is null ? Fail<Expr>(b, "tuple equality of these operands", new Const(equal, HType.Bool))
            : new Sequence([.. held], compared) { Span = At(b) };
    }

    /// <summary>
    /// An operand's elements, each held as it is evaluated: a tuple literal's in order (a typeless one, such as default, as the
    /// type C# gives it; a nested literal's in turn), another tuple whole, then read element by element. Null for what the
    /// frontend cannot hold, such as a tuple of more than seven elements, which .NET nests in Rest.
    /// </summary>
    ImmutableArray<TupleItem>? TupleItems(ExpressionSyntax e, List<Stmt> held)
    {
        if (e is ParenthesizedExpressionSyntax parenthesized) return TupleItems(parenthesized.Expression, held);
        if (e is TupleExpressionSyntax literal)
        {
            var items = ImmutableArray.CreateBuilder<TupleItem>();
            foreach (var argument in literal.Arguments)
            {
                var element = argument.Expression;
                if (element is TupleExpressionSyntax or ParenthesizedExpressionSyntax { Expression: TupleExpressionSyntax })
                {
                    if (TupleItems(element, held) is not { } nested) return null;
                    items.Add(new TupleItem(null, null, nested));
                    continue;
                }
                var info = model.GetTypeInfo(element);
                if (info.Type is null && IsNullLiteral(element) && info.ConvertedType is null or { TypeKind: TypeKind.Error })
                {
                    items.Add(new TupleItem(null, null, []));
                    continue;
                }
                if ((info.Type ?? info.ConvertedType) is not { TypeKind: not TypeKind.Error } type) return null;
                var temporary = new LocalRef(Temporary(type, element)) { Span = At(element) };
                // A constant of its own type, as C# compares it (1 beside a long is converted with the other operand's).
                Expr value = info.Type is null ? Expr(element)
                    : model.GetConstantValue(element) is { HasValue: true, Value: { } constant and not decimal }
                    ? new Const(constant is string ? constant : ConstantOf(constant, Type(type, element)), Type(type, element)) { Span = At(element) }
                    : Unconverted(element);
                held.Add(new Assign(temporary, value) { Span = At(element) });
                items.Add(new TupleItem(temporary, type, default));
            }
            return items.ToImmutable();
        }
        if (model.GetTypeInfo(e).Type is not INamedTypeSymbol { IsTupleType: true } tuple) return null;
        var whole = new LocalRef(Temporary(tuple, e)) { Span = At(e) };
        held.Add(new Assign(whole, Unconverted(e)) { Span = At(e) });
        return ElementsOf(whole, tuple, e);
    }

    /// <summary>A held tuple's elements, each read from it; null beyond seven.</summary>
    ImmutableArray<TupleItem>? ElementsOf(Expr whole, INamedTypeSymbol tuple, SyntaxNode at)
    {
        var elements = tuple.TupleElements;
        if (elements.Length > 7) return null;
        return [.. elements.Select((element, i) => new TupleItem(new FieldRef(whole, ClassName(tuple), $"Item{i + 1}") { Span = At(at) }, element.Type, default))];
    }

    /// <summary>The pairs of two operands' elements compared in order, joined by &amp;&amp; for == and || for !=; null where a pair cannot be.</summary>
    Expr? TupleCompared(ImmutableArray<TupleItem> left, ImmutableArray<TupleItem> right, bool equal, BinaryExpressionSyntax at)
    {
        if (left.Length != right.Length) return null;
        Expr? result = null;
        for (int i = 0; i < left.Length; i++)
        {
            if (PairCompared(left[i], right[i], equal, at) is not { } pair) return null;
            result = result is null ? pair : new Binary(equal ? BinaryOp.LogicalAnd : BinaryOp.LogicalOr, result, pair) { Span = At(at) };
        }
        return result ?? new Const(equal, HType.Bool);
    }

    /// <summary>A tuple literal's elements, or a held tuple's read from it; null for an element that is not a tuple.</summary>
    ImmutableArray<TupleItem>? NestedItems(TupleItem item, SyntaxNode at) =>
        item.Value is null ? item.Items.IsDefaultOrEmpty ? null : item.Items
        : item.Type is INamedTypeSymbol { IsTupleType: true } tuple ? ElementsOf(item.Value, tuple, at) : null;

    /// <summary>
    /// One pair of elements compared as C# compares them: nested tuples pair by pair; the null literal by whether the other has
    /// no value; else by the operator C# chooses for the two types, which binding `default(T) == default(U)` where the tuples
    /// are gives: a user-defined one called (decimal's by the core's arithmetic), a built-in one on the operands converted to
    /// its parameters' types, and over a T? lifted: equal when neither has a value, unequal when one has, else the operator.
    /// </summary>
    Expr? PairCompared(TupleItem left, TupleItem right, bool equal, BinaryExpressionSyntax at)
    {
        if (NestedItems(left, at) is { } leftItems && NestedItems(right, at) is { } rightItems) return TupleCompared(leftItems, rightItems, equal, at);
        static bool IsNullItem(TupleItem item) => item.Value is null && item.Items is { IsDefault: false, IsEmpty: true };
        if (IsNullItem(left) || IsNullItem(right))
        {
            var other = IsNullItem(left) ? right : left;
            if (IsNullItem(other)) return new Const(equal, HType.Bool);
            if (other.Value is not { } value || other.Type is not { } otherType) return null;
            Expr? isNull = NullableOf(otherType) is not null ? new Unary(UnaryOp.Not, new HasValue(value) { Span = At(at) }) { Span = At(at) }
                : otherType.IsReferenceType ? new Binary(BinaryOp.Eq, NullComparable(value, otherType), new Const(null, HType.Null)) { Span = At(at) } : null;
            return isNull is null ? null : equal ? isNull : new Unary(UnaryOp.Not, isNull) { Span = At(at) };
        }
        if (left.Value is not { } l || right.Value is not { } r || left.Type is not { } lt || right.Type is not { } rt) return null;
        var probe = SyntaxFactory.ParseExpression($"default({lt.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}) {(equal ? "==" : "!=")} default({rt.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})");
        if (model.GetSpeculativeSymbolInfo(at.SpanStart, probe, SpeculativeBindingOption.BindAsExpression).Symbol is not IMethodSymbol { Parameters.Length: 2 } op) return null;
        var kind = equal ? BinaryOp.Eq : BinaryOp.Ne;
        var (p0, p1) = (op.Parameters[0].Type, op.Parameters[1].Type);
        if (!(NullableOf(lt) is not null || NullableOf(rt) is not null) || NullableOf(p0) is not null)
            return TupleOperand(l, lt, p0, at) is { } a && TupleOperand(r, rt, p1, at) is { } c ? OperatorOn(op, kind, a, c, at) : null;
        // Lifted over T?: the values compared when both have one.
        Expr Has(Expr v, ITypeSymbol t) => NullableOf(t) is not null ? new HasValue(v) { Span = At(at) } : new Const(true, HType.Bool);
        Expr ValueIn(Expr v, ITypeSymbol t) => NullableOf(t) is not null ? new ValueOf(v, false) { Span = At(at) } : v;
        if (TupleOperand(ValueIn(l, lt), NullableOf(lt) ?? lt, p0, at) is not { } lv || TupleOperand(ValueIn(r, rt), NullableOf(rt) ?? rt, p1, at) is not { } rv
            || OperatorOn(op, kind, lv, rv, at) is not { } values) return null;
        Expr hasLeft = Has(l, lt), hasRight = Has(r, rt);
        return equal
            ? new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Eq, hasLeft, hasRight) { Span = At(at) },
                new Binary(BinaryOp.LogicalOr, new Unary(UnaryOp.Not, hasLeft) { Span = At(at) }, values) { Span = At(at) }) { Span = At(at) }
            : new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Ne, hasLeft, hasRight) { Span = At(at) },
                new Binary(BinaryOp.LogicalAnd, hasLeft, values) { Span = At(at) }) { Span = At(at) };
    }

    /// <summary>
    /// An element's value converted to an operator's parameter type as C# converts it implicitly: as it is, a number widened, a
    /// reference converted, a number to a decimal by the core's, a value made a T?. Null for another conversion (user-defined).
    /// </summary>
    Expr? TupleOperand(Expr value, ITypeSymbol from, ITypeSymbol to, SyntaxNode at)
    {
        if (SymbolEqualityComparer.Default.Equals(from, to)) return value;
        var conversion = model.Compilation.ClassifyConversion(from, to);
        if (!conversion.IsImplicit || conversion.IsUserDefined) return null;
        if (conversion.IsIdentity) return value;
        if (DecimalConversion(value, from, to, at) is { } toDecimal) return toDecimal;
        if (conversion.IsNumeric || conversion.IsReference) return new H.Convert(value, Type(to, at)) { Span = At(at) };
        if (conversion.IsNullable && NullableOf(to) is { } underlying && NullableOf(from) is null)
            return TupleOperand(value, from, underlying, at) is { } inner ? new MakeNullable(inner) { Span = At(at) } : null;
        return null;
    }
}
