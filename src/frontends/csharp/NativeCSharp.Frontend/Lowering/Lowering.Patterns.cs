// The lowering's patterns and type tests (Lowering.cs): as, is, patterns, switch expressions and conditional access.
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
    /// x as C, for a native class C: the value in a temporary, so it is evaluated once, then the value as a C if it is
    /// one, else null.
    /// </summary>
    Expr As(BinaryExpressionSyntax test)
    {
        var target = model.GetTypeInfo(test.Right).Type;
        // x as Array of an object, an interface reference or a type parameter's value: the core's, null for another object (ArrayFrom; TO-DO
        // "Native C#: Arrays' Last Gaps").
        if (target?.SpecialType == SpecialType.System_Array && ArraySource(model.GetTypeInfo(test.Left).Type))
            return ArrayFrom(Expr(test.Left), model.GetTypeInfo(test.Left).Type, "AsArrayOrNull", test)!;
        // x as T[,] of an object, a System.Array, an interface reference or another rectangular array: the core's, C#'s null array for another object (RectangularFrom).
        if (target is IArrayTypeSymbol { Rank: > 1 } rectangularTarget
            && RectangularFrom(Expr(test.Left), model.GetTypeInfo(test.Left).Type, rectangularTarget, "AsOrDefault", test) is { } rectangularValue)
            return rectangularValue;
        // x as S? of a reference: the box's value if it holds an S, else none (TO-DO "M6: Binder: Expressions II").
        if (NullableOf(target) is { } asValue && model.GetTypeInfo(test.Left).Type is { IsReferenceType: true } boxing && TestedType(asValue) is { } valueType)
        {
            var boxed = Temporary(boxing, test.Left);
            var acquireBox = new Assign(new LocalRef(boxed), Expr(test.Left)) { Span = At(test) };
            Expr unboxed = new MakeNullable(new Unbox(new LocalRef(boxed), valueType) { Span = At(test) }) { Span = At(test) };
            Expr noValue = new Default(Type(target, test)) { Span = At(test) };
            // The temporary lets go of what it tested (LetGo), the value taken first into a temporary of S?.
            if (LetGo(boxed, Type(boxing, test.Left), test) is { } letGoBox)
            {
                var value = Temporary(target, test);
                unboxed = new Sequence([new Assign(new LocalRef(value), unboxed) { Span = At(test) }, letGoBox], new LocalRef(value)) { Span = At(test) };
                noValue = new Sequence([LetGo(boxed, Type(boxing, test.Left), test)!], noValue) { Span = At(test) };
            }
            return new Sequence([acquireBox], new Conditional(new TypeTest(new LocalRef(boxed), valueType) { Span = At(test) }, unboxed, noValue) { Span = At(test) }) { Span = At(test) };
        }
        HType? type = IsNativeClass(target) ? Type(target, test) : IsString(target) ? HType.String
            : target is ITypeParameterSymbol || ArrayInSequence(model.GetTypeInfo(test.Left).Type, target)
                || InterfaceTested(model.GetTypeInfo(test.Left).Type, target)
                || target is IArrayTypeSymbol { Rank: 1 } && ObjectOrArray(model.GetTypeInfo(test.Left).Type) ? Type(target, test) : null;
        if (type is null) return Fail<Expr>(test, "as with this type", new Const(null, HType.Null));
        // A value of a type parameter as a class (`(operation as Operation)?` of a T: IOperation): as an object first, which
        // the specialization pass boxes or keeps (TO-DO "Self-Hosting: The Gaps").
        var operandType = model.GetTypeInfo(test.Left).Type;
        var throughObject = operandType is ITypeParameterSymbol && target is not ITypeParameterSymbol;
        var heldType = throughObject ? model.Compilation.ObjectType : operandType;
        var held = Temporary(heldType, test.Left);
        var operand = throughObject ? new H.Convert(Expr(test.Left), HType.Object) { Span = At(test) } : Expr(test.Left);
        // As a type parameter, its default when the test fails: null for a reference, C#'s null array for a rectangular array, whose
        // struct the specialization pass keeps (TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters").
        Expr none = target is ITypeParameterSymbol ? new Default(type) { Span = At(test) } : new Const(null, HType.Null);
        Expr converted = new H.Convert(new LocalRef(held), type);
        // The temporary lets go of what it tested (LetGo), the value as a C taken first into a temporary of C, whose slot
        // reads nothing of a class object; one of an interface lets go of it as its statement has used it, as a statement's
        // arrays do (_statementTemporaries).
        if (LetGo(held, Type(heldType, test.Left), test) is { } letGo)
        {
            var result = Temporary(target, test);
            if (type is InterfaceType) _statementTemporaries.Add(_locals[^1]);
            converted = new Sequence([new Assign(new LocalRef(result), converted) { Span = At(test) }, letGo], new LocalRef(result)) { Span = At(test) };
            none = new Sequence([LetGo(held, Type(heldType, test.Left), test)!], none) { Span = At(test) };
        }
        return new Sequence([new Assign(new LocalRef(held), operand) { Span = At(test) }],
            new Conditional(TypeTestOf(new LocalRef(held), type, null), converted, none))
        { Span = At(test) };
    }

    /// <summary>
    /// x is C c, x is null and x is not null. The declaration pattern holds x in a temporary, tests it, and assigns the
    /// pattern's variable only when it matches, as C# does; the temporaries of the test let go of what they hold as the
    /// match is decided, whichever way (LettingGo). Other patterns are refused.
    /// </summary>
    Expr Pattern(IsPatternExpressionSyntax pattern)
    {
        var input = model.GetTypeInfo(pattern.Expression).Type;
        int from = _locals.Count;
        var held = Temporary(input, pattern.Expression);
        var acquire = new Assign(new LocalRef(held), Expr(pattern.Expression)) { Span = At(pattern) };
        var matched = Match(new LocalRef(held), input, pattern.Pattern) ?? Fail<Expr>(pattern.Pattern, "this pattern", new Const(false, HType.Bool));
        var tested = _locals.Skip(from).ToList();
        if (LettingGo(tested, pattern) is { Count: > 0 } lettingGo)
            matched = new Conditional(matched, new Sequence([.. lettingGo], new Const(true, HType.Bool)) { Span = At(pattern) },
                new Sequence([.. LettingGo(tested, pattern)], new Const(false, HType.Bool)) { Span = At(pattern) }) { Span = At(pattern) };
        return new Sequence([acquire], matched) { Span = At(pattern) };
    }

    /// <summary>
    /// Whether a value, held in a variable, matches a pattern: a bool, which assigns the pattern's variables as it
    /// matches, as C# does. Constants (null among them), relational, type, declaration, var and discard patterns, with
    /// not, and, or and parentheses; null for others (property, positional and list patterns), which the caller refuses.
    /// </summary>
    Expr? Match(Expr value, ITypeSymbol? input, PatternSyntax pattern)
    {
        var yes = new Const(true, HType.Bool);
        // On a T?, null matches no value, and anything else matches the value, if there is one.
        if (NullableOf(input) is { } underlying && pattern is not (UnaryPatternSyntax or BinaryPatternSyntax or ParenthesizedPatternSyntax or DiscardPatternSyntax
            or VarPatternSyntax { Designation: SingleVariableDesignationSyntax or DiscardDesignationSyntax }))
        {
            if (pattern is ConstantPatternSyntax { Expression: var nullConstant } && IsNullConstant(nullConstant))
                return new Unary(UnaryOp.Not, new HasValue(value)) { Span = At(pattern) };
            return Match(new ValueOf(value, false), underlying, pattern) is { } onValue ? new Binary(BinaryOp.LogicalAnd, new HasValue(value), onValue) { Span = At(pattern) } : null;
        }
        switch (pattern)
        {
            case DiscardPatternSyntax:
                return yes;
            case ParenthesizedPatternSyntax p:
                return Match(value, input, p.Pattern);
            case UnaryPatternSyntax u when u.IsKind(SyntaxKind.NotPattern):
                return Match(value, input, u.Pattern) is { } inner ? new Unary(UnaryOp.Not, inner) { Span = At(u) } : null;
            case BinaryPatternSyntax b:
            {
                // After `and`, the value as its left narrows it: a T?'s value, a reference as the type it was tested for, or a
                // box's value (`is > 0 and var n` on an int?, `is string and var s` on an object; TO-DO "M6: Binder: the
                // Platform's Stages"). C# types the right by it: in `o is long n and >= 1`, 1 is a long, which a test of the
                // object for an int would miss (TO-DO "Native C#: A Declaration Pattern With Relational Patterns").
                var (rightValue, rightInput) = (value, input);
                if (b.IsKind(SyntaxKind.AndPattern) && model.GetOperation(b.Left) is IPatternOperation { NarrowedType: { } narrowed }
                    && input is not null && !SymbolEqualityComparer.Default.Equals(narrowed, input))
                {
                    if (NullableOf(input) is { } inputValue && SymbolEqualityComparer.Default.Equals(inputValue, narrowed))
                        (rightValue, rightInput) = (new ValueOf(value, false) { Span = At(b) }, narrowed);
                    else if (input.IsReferenceType && narrowed.IsReferenceType && input is not ITypeParameterSymbol && narrowed is not ITypeParameterSymbol
                        && model.Compilation.ClassifyConversion(input, narrowed) is { IsReference: true, IsExplicit: true })
                        (rightValue, rightInput) = (new H.Convert(value, Type(narrowed, b)) { Span = At(b) }, narrowed);
                    else if ((input.IsReferenceType || input is ITypeParameterSymbol) && narrowed.IsValueType && narrowed is not ITypeParameterSymbol
                        && NullableOf(narrowed) is null && TestOf(value, input, narrowed) is var (_, boxed))
                    {
                        // Out of its box, as the declaration pattern unboxes it: an enum as its underlying type, an interface
                        // reference or a type parameter's value through its object.
                        var unboxedType = boxed is EnumType boxedEnum ? boxedEnum.Underlying : boxed;
                        Expr source = input is ITypeParameterSymbol || Type(input, b) is InterfaceType ? new H.Convert(value, HType.Object) { Span = At(b) } : value;
                        (rightValue, rightInput) = (new Unbox(source, unboxedType) { Span = At(b) }, narrowed);
                    }
                }
                return (Match(value, input, b.Left), Match(rightValue, rightInput, b.Right)) is ({ } left, { } right)
                    ? new Binary(b.IsKind(SyntaxKind.AndPattern) ? BinaryOp.LogicalAnd : BinaryOp.LogicalOr, left, right) { Span = At(b) } : null;
            }
            // null, or a constant that is null (ConstantValue.NotAvailable; TO-DO "M6: Binder: Patterns II").
            case ConstantPatternSyntax c when IsNullConstant(c.Expression):
                return new Binary(BinaryOp.Eq, input is null ? value : NullComparable(value, input), new Const(null, HType.Null)) { Span = At(c) };
            case ConstantPatternSyntax c when Comparable(input):
                // The constant converted to the input's type, as Roslyn reports it; strings compare by their code units.
                return ComparePattern(BinaryOp.Eq, input, value, Expr(c.Expression), c);
            case ConstantPatternSyntax c when input?.SpecialType == SpecialType.System_Object && ObjectConstant(value, input, c.Expression, BinaryOp.Eq) is { } equal:
                return equal;
            case RelationalPatternSyntax r when input?.SpecialType == SpecialType.System_Object && !IsString(model.GetTypeInfo(r.Expression).Type)
                && ObjectConstant(value, input, r.Expression, r.OperatorToken.Kind() switch
                {
                    SyntaxKind.LessThanToken => BinaryOp.Lt, SyntaxKind.LessThanEqualsToken => BinaryOp.Le,
                    SyntaxKind.GreaterThanToken => BinaryOp.Gt, _ => BinaryOp.Ge,
                }) is { } related:
                return related;
            case RelationalPatternSyntax r when Comparable(input) && !IsString(input):
                var op = r.OperatorToken.Kind() switch
                {
                    SyntaxKind.LessThanToken => BinaryOp.Lt, SyntaxKind.LessThanEqualsToken => BinaryOp.Le,
                    SyntaxKind.GreaterThanToken => BinaryOp.Gt, _ => BinaryOp.Ge,
                };
                return ComparePattern(op, input, value, Expr(r.Expression), r);
            case TypePatternSyntax t when TestOf(value, input, model.GetTypeInfo(t.Type).Type) is var (test, _):
                return test;
            // A type alone in a switch arm (`Big => …`) parses as a constant and binds as a type pattern.
            case ConstantPatternSyntax c when model.GetSymbolInfo(c.Expression).Symbol is ITypeSymbol named && TestOf(value, input, named) is var (namedTest, _):
                return namedTest;
            case DeclarationPatternSyntax { Designation: SingleVariableDesignationSyntax designation } d
                when model.GetDeclaredSymbol(designation) is ILocalSymbol local && TestOf(value, input, model.GetTypeInfo(d.Type).Type) is var (test, type):
            {
                // The value as the pattern's type: as it is, converted, or out of its box; assigned only when it matches.
                // An enum's value is its underlying type; only the test knows the enum.
                var valueType = type is EnumType tested ? tested.Underlying : type;
                var name = DeclareLocal(local, valueType);
                // A value of a type parameter goes through object: boxed if it is a value, then unboxed or cast. So does an
                // interface reference to a box, which is unboxed from its object.
                var unboxing = valueType is PrimitiveType or StructType && (input is ITypeParameterSymbol || Type(input, d) is not (PrimitiveType or StructType));
                var source = input is ITypeParameterSymbol || unboxing && Type(input, d) is InterfaceType ? new H.Convert(value, HType.Object) : value;
                // A rectangular array out of an object, a System.Array or an interface reference: the core's cast (RectangularFrom).
                Expr typed = model.GetTypeInfo(d.Type).Type is IArrayTypeSymbol { Rank: > 1 } rectangularDeclared && RectangularFrom(value, input, rectangularDeclared, "As", d) is { } rectangularValue
                    ? rectangularValue : unboxing ? new Unbox(source, valueType) : new H.Convert(source, valueType);
                // A captured one is its closure's field, of the local's own type.
                var matched = _closureOf.ContainsKey(local)
                    ? new Sequence([new Assign(Variable(local, designation), Equals(valueType, Type(local.Type, d)) ? typed : new H.Convert(typed, Type(local.Type, d)))], yes)
                    : new Sequence([new Assign(new LocalRef(name), typed)], yes);
                return test is Const { Value: true } ? matched : new Conditional(test, matched, new Const(false, HType.Bool)) { Span = At(d) };
            }
            // T _ (TO-DO "M6: Binder: Patterns II"): the type test alone.
            case DeclarationPatternSyntax { Designation: DiscardDesignationSyntax } discarded when TestOf(value, input, model.GetTypeInfo(discarded.Type).Type) is var (discardedTest, _):
                return discardedTest;
            case VarPatternSyntax { Designation: DiscardDesignationSyntax }:
                return yes;
            case VarPatternSyntax { Designation: ParenthesizedVariableDesignationSyntax deconstructed }:
                return Deconstructed(value, input, deconstructed);
            case VarPatternSyntax { Designation: SingleVariableDesignationSyntax designation } v when model.GetDeclaredSymbol(designation) is ILocalSymbol local:
                return new Sequence([new Assign(_closureOf.ContainsKey(local) ? Variable(local, v) : new LocalRef(DeclareLocal(local, Type(local.Type, v))), value)], yes);
            case RecursivePatternSyntax { PositionalPatternClause: null } r:
                return PropertyPattern(value, input, r, null);
            case RecursivePatternSyntax { PositionalPatternClause: { } positional, PropertyPatternClause: null, Type: null, Designation: null or DiscardDesignationSyntax or SingleVariableDesignationSyntax } r
                when input is INamedTypeSymbol { IsTupleType: true, TupleElements: var elements } tuple && elements.Length == positional.Subpatterns.Count:
                return PositionalPattern(value, tuple, elements, r);
            // T(p1, …) through T's Deconstruct (TO-DO "M6: Binder: Patterns II").
            case RecursivePatternSyntax { PositionalPatternClause: { } } r when model.GetOperation(r) is IRecursivePatternOperation { DeconstructSymbol: IMethodSymbol deconstruct }:
                return PropertyPattern(value, input, r, deconstruct);
            case ListPatternSyntax list:
                return ListPattern(value, input, list);
            default:
                return null;
        }
    }

    /// <summary>Whether an expression is null as a constant: the literal, or a constant whose value is null.</summary>
    bool IsNullConstant(ExpressionSyntax e) =>
        e is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.NullLiteralExpression) || model.GetConstantValue(e) is { HasValue: true, Value: null };

    /// <summary>
    /// A property pattern, T { P: p, … } d, or a positional one through T's Deconstruct, T(p1, …) { … } d: a reference
    /// is not null, and of T when T is written (a struct's box, unboxed; TO-DO "M6: Binder: Patterns II"); Deconstruct's results,
    /// held in temporaries, match the positional patterns, and each member's value, held too, its pattern, in order; and
    /// the designation is assigned when all of it matches. Null for what the frontend cannot match: T other than a native
    /// class, an interface, or a struct out of a reference.
    /// </summary>
    Expr? PropertyPattern(Expr value, ITypeSymbol? input, RecursivePatternSyntax r, IMethodSymbol? deconstruct)
    {
        var type = r.Type is { } written ? model.GetTypeInfo(written).Type : input;
        if (type is null || input is null) return null;
        var parts = new List<Expr>();
        var receiver = value;
        if (r.Type is not null && !SymbolEqualityComparer.Default.Equals(input, type))
        {
            // The value as T, held, since each member is read from it; a class test is false for null.
            var held = new LocalRef(Temporary(type, r)) { Span = At(r) };
            if (IsNativeClass(type) && input.IsReferenceType || InterfaceTested(input, type))
            {
                parts.Add(IsNativeClass(type) ? ClassTest(value, input, type, r) : new TypeTest(value, Type(type, r)) { Span = At(r) });
                parts.Add(new Sequence([new Assign(held, new H.Convert(value, Type(type, r))) { Span = At(r) }], new Const(true, HType.Bool)) { Span = At(r) });
            }
            else if (type.IsReferenceType && input.IsReferenceType && TestOf(value, input, type) is var (referenceTest, referenceType))
            {
                // A string or an array out of an object (TO-DO "Native C#: Gaps in Everyday C#", item 5).
                parts.Add(referenceTest);
                parts.Add(new Sequence([new Assign(held, new H.Convert(value, referenceType)) { Span = At(r) }], new Const(true, HType.Bool)) { Span = At(r) });
            }
            else if (type.IsValueType && input.IsReferenceType && TestOf(value, input, type) is var (boxTest, boxed))
            {
                // A struct's box, out of its object (an interface reference's through its object).
                Expr source = Type(input, r) is InterfaceType ? new H.Convert(value, HType.Object) { Span = At(r) } : value;
                parts.Add(boxTest);
                parts.Add(new Sequence([new Assign(held, new Unbox(source, boxed)) { Span = At(r) }], new Const(true, HType.Bool)) { Span = At(r) });
            }
            else return null;
            receiver = held;
        }
        else if (input.IsReferenceType)
            parts.Add(new Binary(BinaryOp.Ne, NullComparable(value, input), new Const(null, HType.Null)) { Span = At(r) });
        if (deconstruct is not null)
        {
            // receiver.Deconstruct(out t1, …), then each result against its pattern; names are the parameters', which C# checks.
            var subpatterns = r.PositionalPatternClause!.Subpatterns;
            if (deconstruct.Parameters.Length != subpatterns.Count || subpatterns.Any(s => s.ExpressionColon is not (null or NameColonSyntax))) return null;
            var outs = deconstruct.Parameters.Select(p => new LocalRef(Temporary(p.Type, r)) { Span = At(r) }).ToList();
            parts.Add(new Sequence([new ExprStmt(CallOn(deconstruct, receiver, false, [.. outs], r)) { Span = At(r) }], new Const(true, HType.Bool)) { Span = At(r) });
            for (int i = 0; i < outs.Count; i++)
            {
                if (Match(outs[i], deconstruct.Parameters[i].Type, subpatterns[i].Pattern) is not { } positional) return null;
                parts.Add(positional);
            }
        }
        foreach (var sub in r.PropertyPatternClause?.Subpatterns ?? [])
        {
            // A.B: p, an extended member name, is A: { B: p }.
            var path = sub.NameColon is { } nameColon ? [nameColon.Name] : sub.ExpressionColon is { } expressionColon ? MemberPath(expressionColon.Expression) : null;
            if (path is null || MemberMatch(receiver, path, 0, sub.Pattern, sub) is not { } matched) return null;
            parts.Add(matched);
        }
        if (r.Designation is SingleVariableDesignationSyntax designation && model.GetDeclaredSymbol(designation) is ILocalSymbol local)
            parts.Add(new Sequence([new Assign(_closureOf.ContainsKey(local) ? Variable(local, designation) : new LocalRef(DeclareLocal(local, Type(local.Type, designation))), receiver) { Span = At(designation) }],
                new Const(true, HType.Bool)) { Span = At(designation) });
        else if (r.Designation is not (null or DiscardDesignationSyntax)) return null;
        return parts.Count == 0 ? new Const(true, HType.Bool) : parts.Aggregate((a, b) => new Binary(BinaryOp.LogicalAnd, a, b) { Span = At(r) });
    }

    /// <summary>The names of an extended member name, outermost first: A.B.C as A, B and C; null for anything else.</summary>
    static List<SimpleNameSyntax>? MemberPath(ExpressionSyntax e) => e switch
    {
        IdentifierNameSyntax name => [name],
        MemberAccessExpressionSyntax { Name: IdentifierNameSyntax name } access when MemberPath(access.Expression) is { } outer => [.. outer, name],
        _ => null,
    };

    /// <summary>
    /// Whether a member of a receiver, path[k], matches: the member's value held in a temporary, then matched by the
    /// pattern, or for an extended name, not null (a reference) and its next member matched in turn.
    /// </summary>
    Expr? MemberMatch(Expr receiver, List<SimpleNameSyntax> path, int k, PatternSyntax pattern, SyntaxNode at)
    {
        if (model.GetSymbolInfo(path[k]).Symbol is not { } member) return null;
        var memberType = member switch { IFieldSymbol f => f.Type, IPropertySymbol property => property.Type, _ => null };
        if (memberType is null || MemberOf(receiver, member, at) is not { } read) return null;
        var held = new LocalRef(Temporary(memberType, at)) { Span = At(at) };
        Expr? matched;
        if (k == path.Count - 1) matched = Match(held, memberType, pattern);
        else if (NullableOf(memberType) is not null) return null;
        else
        {
            matched = MemberMatch(held, path, k + 1, pattern, at);
            if (matched is not null && memberType.IsReferenceType)
                matched = new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, NullComparable(held, memberType), new Const(null, HType.Null)) { Span = At(at) }, matched) { Span = At(at) };
        }
        return matched is null ? null : new Sequence([new Assign(held, read) { Span = At(at) }], matched) { Span = At(at) };
    }

    /// <summary>
    /// A positional pattern on a tuple, (p1, …, pn): each element, held in a temporary, matches its pattern, in order
    /// (TO-DO "M4: Patterns II").
    /// </summary>
    Expr? PositionalPattern(Expr value, INamedTypeSymbol tuple, ImmutableArray<IFieldSymbol> elements, RecursivePatternSyntax r)
    {
        var parts = new List<Expr>();
        for (int i = 0; i < elements.Length; i++)
        {
            var sub = r.PositionalPatternClause!.Subpatterns[i];
            // A name (isError: p) is the element's, which C# checks; the position decides (TO-DO "M6: Binder: Patterns II").
            if (sub.ExpressionColon is not (null or NameColonSyntax)) return null;
            var held = new LocalRef(Temporary(elements[i].Type, sub)) { Span = At(sub) };
            if (Match(held, elements[i].Type, sub.Pattern) is not { } matched) return null;
            var element = new FieldRef(value, ClassName(tuple), $"Item{i + 1}") { Span = At(sub) };
            parts.Add(new Sequence([new Assign(held, element) { Span = At(sub) }], matched) { Span = At(sub) });
        }
        // (p1, …) d: the tuple assigned to d when all of it matches (TO-DO "M6: Binder: Regular Expressions").
        if (r.Designation is SingleVariableDesignationSyntax designation && model.GetDeclaredSymbol(designation) is ILocalSymbol local)
            parts.Add(new Sequence([new Assign(_closureOf.ContainsKey(local) ? Variable(local, designation) : new LocalRef(DeclareLocal(local, Type(local.Type, designation))), value) { Span = At(designation) }],
                new Const(true, HType.Bool)) { Span = At(designation) });
        return parts.Count == 0 ? new Const(true, HType.Bool) : parts.Aggregate((a, b) => new Binary(BinaryOp.LogicalAnd, a, b) { Span = At(r) });
    }

    /// <summary>
    /// var (a, b, …) of a tuple (TO-DO "M6: Binder: Patterns II"): each element assigned to its variable, a nested designation's
    /// element held and deconstructed in turn, a discard's skipped; it always matches. Null for another type.
    /// </summary>
    Expr? Deconstructed(Expr value, ITypeSymbol? input, ParenthesizedVariableDesignationSyntax designation)
    {
        var assigned = new List<Stmt>();
        var parts = new List<(Expr Value, ITypeSymbol Type)>();
        if (input is INamedTypeSymbol { IsTupleType: true, TupleElements: var elements } tuple && elements.Length == designation.Variables.Count)
            for (int i = 0; i < elements.Length; i++) parts.Add((new FieldRef(value, ClassName(tuple), $"Item{i + 1}") { Span = At(designation) }, elements[i].Type));
        else if (input?.GetMembers("Deconstruct").OfType<IMethodSymbol>()
                .SingleOrDefault(m => !m.IsStatic && m.Parameters.Length == designation.Variables.Count && m.Parameters.All(p => p.RefKind == RefKind.Out)) is { } deconstruct)
        {
            // Of another type, its Deconstruct's results (TO-DO "M6: Binder: Patterns II"); a reference must not be null.
            var outs = deconstruct.Parameters.Select(p => new LocalRef(Temporary(p.Type, designation)) { Span = At(designation) }).ToList();
            assigned.Add(new ExprStmt(CallOn(deconstruct, value, false, [.. outs], designation)) { Span = At(designation) });
            for (int i = 0; i < outs.Count; i++) parts.Add((outs[i], deconstruct.Parameters[i].Type));
            if (input.IsReferenceType && Deconstructed(parts, assigned, designation) is { } fromReference)
                return new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ne, NullComparable(value, input), new Const(null, HType.Null)) { Span = At(designation) },
                    fromReference) { Span = At(designation) };
        }
        else return null;
        return Deconstructed(parts, assigned, designation);
    }

    /// <summary>Each part assigned to its variable, a nested designation's held and deconstructed in turn, a discard's skipped, after what is assigned: true.</summary>
    Expr? Deconstructed(List<(Expr Value, ITypeSymbol Type)> parts, List<Stmt> assigned, ParenthesizedVariableDesignationSyntax designation)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            var (element, elementType) = parts[i];
            switch (designation.Variables[i])
            {
                case DiscardDesignationSyntax:
                    break;
                case SingleVariableDesignationSyntax single when model.GetDeclaredSymbol(single) is ILocalSymbol local:
                    assigned.Add(new Assign(_closureOf.ContainsKey(local) ? Variable(local, single) : new LocalRef(DeclareLocal(local, Type(local.Type, single))), element) { Span = At(single) });
                    break;
                case ParenthesizedVariableDesignationSyntax nested:
                {
                    var held = new LocalRef(Temporary(elementType, nested)) { Span = At(nested) };
                    assigned.Add(new Assign(held, element) { Span = At(nested) });
                    if (Deconstructed(held, elementType, nested) is not { } inner) return null;
                    assigned.Add(new ExprStmt(inner) { Span = At(nested) });
                    break;
                }
                default:
                    return null;
            }
        }
        return new Sequence([.. assigned], new Const(true, HType.Bool)) { Span = At(designation) };
    }

    /// <summary>
    /// A list pattern, [p1, …, .., …, pn], on an array, a string, or a type with a Length or Count and an int indexer:
    /// not null, its count held and compared (equal, or at least the elements without a slice), and each element, held
    /// in a temporary, matching its pattern, from the start before the slice and from the end after it. A slice with a
    /// pattern of its own is refused (TO-DO "M4: Patterns II").
    /// </summary>
    Expr? ListPattern(Expr value, ITypeSymbol? input, ListPatternSyntax list)
    {
        if (input is null || list.Designation is not (null or DiscardDesignationSyntax or SingleVariableDesignationSyntax)) return null;
        var slices = list.Patterns.Count(p => p is SlicePatternSyntax);
        if (slices > 1 || list.Patterns.OfType<SlicePatternSyntax>().Any(s => s.Pattern is not null)) return null;
        var slice = list.Patterns.IndexOf(p => p is SlicePatternSyntax);
        Expr length;
        Func<Expr, Expr> element;
        ITypeSymbol elementType;
        if (input is IArrayTypeSymbol { Rank: 1 } array)
            (length, element, elementType) = (new ArrayLength(value) { Span = At(list) }, i => new ArrayElement(value, i) { Span = At(list) }, array.ElementType);
        else if (IsString(input))
            (length, element, elementType) = (new StringLength(value) { Span = At(list) }, i => new StringChar(value, i) { Span = At(list) }, model.Compilation.GetSpecialType(SpecialType.System_Char));
        else if (model.GetOperation(list) is IListPatternOperation { LengthSymbol: IPropertySymbol counted, IndexerSymbol: IPropertySymbol { Parameters: [{ Type.SpecialType: SpecialType.System_Int32 }] } indexer }
            && Getter(counted) is { } countGetter && Getter(indexer) is { } indexGetter)
            (length, element, elementType) = (CallOn(countGetter, value, false, [], list), i => CallOn(indexGetter, value, false, [i], list), indexer.Type);
        else
            return null;
        var parts = new List<Expr>();
        if (input.IsReferenceType) parts.Add(new Binary(BinaryOp.Ne, value, new Const(null, HType.Null)) { Span = At(list) });
        var count = new LocalRef(Temporary(model.Compilation.GetSpecialType(SpecialType.System_Int32), list)) { Span = At(list) };
        var required = new Const(list.Patterns.Count - slices, HType.I32);
        parts.Add(new Sequence([new Assign(count, length) { Span = At(list) }],
            new Binary(slices > 0 ? BinaryOp.Ge : BinaryOp.Eq, count, required) { Span = At(list) }) { Span = At(list) });
        for (int k = 0; k < list.Patterns.Count; k++)
        {
            if (k == slice) continue;
            Expr index = slice < 0 || k < slice ? new Const(k, HType.I32) : new Binary(BinaryOp.Sub, count, new Const(list.Patterns.Count - k, HType.I32)) { Span = At(list) };
            var held = new LocalRef(Temporary(elementType, list.Patterns[k])) { Span = At(list.Patterns[k]) };
            if (Match(held, elementType, list.Patterns[k]) is not { } matched) return null;
            parts.Add(new Sequence([new Assign(held, element(index)) { Span = At(list.Patterns[k]) }], matched) { Span = At(list.Patterns[k]) });
        }
        // [ … ] d: the designation assigned when all of it matches (TO-DO "M6: Binder: Patterns II").
        if (list.Designation is SingleVariableDesignationSyntax designation && model.GetDeclaredSymbol(designation) is ILocalSymbol local)
            parts.Add(new Sequence([new Assign(_closureOf.ContainsKey(local) ? Variable(local, designation) : new LocalRef(DeclareLocal(local, Type(local.Type, designation))), value) { Span = At(designation) }],
                new Const(true, HType.Bool)) { Span = At(designation) });
        return parts.Aggregate((a, b) => new Binary(BinaryOp.LogicalAnd, a, b) { Span = At(list) });
    }

    /// <summary>
    /// A constant or relational pattern on an object: the object of the constant's type (a box, or a string), then its
    /// value compared with the constant (TO-DO "M7: Non-Generic Enumerators"); null for a null constant or another type.
    /// The constant's type is the one C# converted it to, where that is a number's: a pattern narrowed by another's (`long
    /// and >= 1`) compares a long (TO-DO "Native C#: A Declaration Pattern With Relational Patterns").
    /// </summary>
    Expr? ObjectConstant(Expr value, ITypeSymbol input, ExpressionSyntax constant, BinaryOp op)
    {
        var constantInfo = model.GetTypeInfo(constant);
        var constantType = constantInfo.ConvertedType is { } converted && Comparable(converted) ? converted : constantInfo.Type;
        if (model.GetConstantValue(constant) is not { HasValue: true, Value: { } constantValue } || constantType is null
            || !Comparable(constantType) || TestOf(value, input, constantType) is not var (test, tested)) return null;
        var held = tested is EnumType boxedEnum ? boxedEnum.Underlying : tested;
        Expr unboxed = held == HType.String ? new H.Convert(value, HType.String) : new Unbox(value, held);
        Expr compared = constantType.SpecialType == SpecialType.System_Decimal
            ? Expr(constant)
            : new Const(constantValue is string ? constantValue : ConstantOf(constantValue, held), held) { Span = At(constant) };
        return new Binary(BinaryOp.LogicalAnd, test, ComparePattern(op, constantType, unboxed, compared, constant)) { Span = At(constant) };
    }

    Expr ComparePattern(BinaryOp op, ITypeSymbol? type, Expr left, Expr right, SyntaxNode at) =>
        type?.SpecialType == SpecialType.System_Decimal ? DecimalBinary(op, left, right, at) : new Binary(op, left, right) { Span = At(at) };

    /// <summary>A reference as compared with null: an interface reference through its object.</summary>
    static Expr NullComparable(Expr value, ITypeSymbol type) => type.TypeKind == TypeKind.Interface && !IsComInterface(type) ? new H.Convert(value, HType.Object) : value;

    /// <summary>A member's value, read from a receiver already evaluated: a field, a string's or an array's Length, or a property's get accessor.</summary>
    Expr? MemberOf(Expr receiver, ISymbol member, SyntaxNode at) => member switch
    {
        IFieldSymbol { IsStatic: false } f when IsProgramType(f.ContainingType) => new FieldRef(receiver, ClassName(f.ContainingType), FieldName(f)) { Span = At(at) },
        IPropertySymbol { Name: "Length" } p when IsString(p.ContainingType) => new StringLength(receiver) { Span = At(at) },
        IPropertySymbol { Name: "Length" } p when p.ContainingType.SpecialType == SpecialType.System_Array => new ArrayLength(receiver) { Span = At(at) },
        // An interface's property through its table, a base interface's through the base's (as InstanceOf).
        IPropertySymbol { IsIndexer: false, IsStatic: false, ContainingType.TypeKind: TypeKind.Interface } p when Getter(p) is { } getter =>
            CallOn(getter, new H.Convert(receiver, Type(p.ContainingType, at)) { Span = At(at) }, false, [], at),
        IPropertySymbol { IsIndexer: false, IsStatic: false } p when Getter(p) is { } getter => CallOn(getter, receiver, false, [], at),
        _ => null,
    };

    /// <summary>Whether values of a type compare with constants and relations: numbers, chars, bools, enums and strings.</summary>
    static bool Comparable(ITypeSymbol? t) => t is not null && (t.TypeKind == TypeKind.Enum || IsString(t)
        || t.SpecialType is >= SpecialType.System_Boolean and <= SpecialType.System_Double);

    /// <summary>
    /// The test of a type pattern, and the HNIR type it tests: always true when the input is already of the type, else a
    /// class test, or a type test for a string or a boxed primitive. Null when the frontend cannot test it.
    /// </summary>
    (Expr Test, HType Type)? TestOf(Expr value, ITypeSymbol? input, ITypeSymbol? tested)
    {
        if (tested is null || input is null) return null;
        if (SymbolEqualityComparer.Default.Equals(input, tested) && input.IsValueType) return (new Const(true, HType.Bool), Type(tested, model.SyntaxTree.GetRoot()));
        // A value of a type parameter is tested as it is; the specialization pass knows the answer for a value type.
        if (input is ITypeParameterSymbol && (IsNativeClass(tested) || tested is INamedTypeSymbol { TypeKind: TypeKind.Interface } && IsNativeInterface(tested)
                ? Type(tested, model.SyntaxTree.GetRoot()) : TestedType(tested)) is { } parameterTested)
            return (new TypeTest(value, parameterTested), parameterTested);
        // `is object` of a type parameter's value or a T?: whether it is not null, the value boxed as the specialization pass
        // boxes it, or the nullable's HasValue (TO-DO "M6: Binder: the Rest").
        if (tested.SpecialType == SpecialType.System_Object && input is ITypeParameterSymbol)
            return (new Binary(BinaryOp.Ne, new H.Convert(value, HType.Object), new Const(null, HType.Null)), HType.Object);
        if (tested.SpecialType == SpecialType.System_Object && NullableOf(input) is not null)
            return (new HasValue(value), HType.Object);
        // System.Array of an object, an interface reference or a type parameter's value: the core's test (ArrayFrom; TO-DO "Native C#:
        // Arrays' Last Gaps"); the value is then the object.
        if (tested.SpecialType == SpecialType.System_Array && ArrayFrom(value, input, "IsArray", model.SyntaxTree.GetRoot()) is { } arrayTest)
            return (arrayTest, HType.Object);
        if (!input.IsReferenceType) return null;
        // A rectangular array's test of an object, a System.Array or an interface reference: the core's (RectangularFrom).
        if (tested is IArrayTypeSymbol { Rank: > 1 } rectangularTested && RectangularFrom(value, input, rectangularTested, "Is", model.SyntaxTree.GetRoot()) is { } rectangularTest)
            return (rectangularTest, Type(tested, model.SyntaxTree.GetRoot()));
        // A reference of the type itself or one it converts to by reference (object, a base, an interface it implements):
        // whether it is not null (TO-DO "M6: Binder: Patterns II").
        if (model.Compilation.ClassifyConversion(input, tested) is { IsIdentity: true } or { IsImplicit: true, IsReference: true })
            return (new Binary(BinaryOp.Ne, NullComparable(value, input), new Const(null, HType.Null)), Type(tested, model.SyntaxTree.GetRoot()));
        if (IsNativeClass(tested)) return (ClassTest(value, input, tested, model.SyntaxTree.GetRoot()), Type(tested, model.SyntaxTree.GetRoot()));
        if (ArrayInSequence(input, tested) || InterfaceTested(input, tested) || tested is IArrayTypeSymbol { Rank: 1 } && ObjectOrArray(input))
            return (TypeTestOf(value, Type(tested, model.SyntaxTree.GetRoot()), null), Type(tested, model.SyntaxTree.GetRoot()));
        return TestedType(tested) is { } type ? (new TypeTest(value, type), type) : null;
    }

    /// <summary>
    /// The type test of an `is`, an `as` or a pattern: in the core's own code, against an array type, of an array only as it is
    /// natively (TypeTest.AsItIs; TO-DO "Native C#: Variance in Type Tests"), not one of other elements that C# finds to be one by
    /// covariance (a Cat[] as an IAnimal[]), which a conversion would refuse: the core's paths for arrays fall back on others.
    /// </summary>
    TypeTest TypeTestOf(Expr value, HType type, SyntaxNode? at) =>
        new(value, type) { Span = at is null ? null : At(at), AsItIs = type is ArrayType && model.SyntaxTree.FilePath.StartsWith("NativeCore/", StringComparison.Ordinal) };

    /// <summary>
    /// x switch { pattern [when condition] => value, ... }: x in a temporary, then the arms as a chain of ?: in their
    /// order; when none matches, SwitchExpressionException is thrown, as C# does. The temporaries of the tests let go of
    /// what they hold before the arm that matched gives its value, and before the throw (LettingGo).
    /// </summary>
    Expr SwitchExpression(SwitchExpressionSyntax sw)
    {
        var input = model.GetTypeInfo(sw.GoverningExpression).Type;
        // The arms' type, as Roslyn converts them: the switch's natural type where the whole is converted after (an
        // IBinaryOperation's arms assigned to an IOperation), else its target's (TO-DO "Self-Hosting: The Gaps").
        var armType = sw.Arms.Select(a => a.Expression).FirstOrDefault(a => a is not ThrowExpressionSyntax) is { } valued ? model.GetTypeInfo(valued).ConvertedType : null;
        var resultType = Type(armType ?? model.GetTypeInfo(sw).ConvertedType ?? model.GetTypeInfo(sw).Type, sw);
        int from = _locals.Count;
        var held = Temporary(input, sw.GoverningExpression);
        var tests = new Expr[sw.Arms.Count];
        var values = new Expr[sw.Arms.Count];
        // The temporaries of the arms' values, which their arms make after the tests, and which the tests' letting go leaves.
        var ofValues = new HashSet<string>();
        for (int i = sw.Arms.Count - 1; i >= 0; i--)
        {
            var arm = sw.Arms[i];
            var test = Match(new LocalRef(held), input, arm.Pattern) ?? Fail<Expr>(arm.Pattern, "this pattern", new Const(false, HType.Bool));
            if (arm.WhenClause is { } when) test = new Binary(BinaryOp.LogicalAnd, test, Expr(when.Condition)) { Span = At(when) };
            tests[i] = test;
            int before = _locals.Count;
            values[i] = Expr(arm.Expression);
            ofValues.UnionWith(_locals.Skip(before).Select(l => l.Name));
        }
        var acquire = new Assign(new LocalRef(held), Expr(sw.GoverningExpression)) { Span = At(sw) };
        // The throw where no arm matches, made only where the last arm may not match: after one that always does, the chain
        // never reaches it, and the correctly rounded math library, whose switch ends so, has no core to throw with
        // (Documents/architecture/core-math-library-v1-draft.md, section 4.2). It names the core's functions, nothing more.
        Expr thrown = tests.Length > 0 && tests[^1] is Const { Value: true } ? new Default(resultType) { Span = At(sw) }
            : new ThrowExpression(Thrown(new New(NativeCore.SwitchExpressionExceptionName, NativeCore.ConstructorOf(NativeCore.SwitchExpressionExceptionName), []), sw), resultType) { Span = At(sw) };
        var tested = _locals.Skip(from).Where(l => !ofValues.Contains(l.Name)).ToList();
        Expr LetGoBefore(Expr value, SyntaxNode at) => LettingGo(tested, at) is { Count: > 0 } lettingGo ? new Sequence([.. lettingGo], value) { Span = At(at) } : value;
        Expr result = LetGoBefore(thrown, sw);
        for (int i = sw.Arms.Count - 1; i >= 0; i--)
        {
            var value = LetGoBefore(values[i], sw.Arms[i]);
            // An arm that always matches ends the chain: what follows it is never reached.
            result = tests[i] is Const { Value: true } ? value : new Conditional(tests[i], value, result) { Span = At(sw.Arms[i]) };
        }
        return new Sequence([acquire], result) { Span = At(sw) };
    }

    /// <summary>
    /// a?.b, a?.M(), a?[i] and chains of them, yielding a reference: a in a temporary, then the access on it when it is
    /// not null, else null. One yielding a value type yields its T?. On a T? (TO-DO "M6: Binder: Expressions II"), the access is on its
    /// value, held in a temporary of its own, when it has one. A temporary of object, an interface or a type parameter lets go of
    /// a once the access has its value, either way (LetGo): the value taken first into a temporary of its own, which lets go as
    /// its statement has used it (StatementTemporary; TO-DO "Native C#: The Other Temporaries Let Go After Their Use").
    /// </summary>
    Expr ConditionalAccess(ConditionalAccessExpressionSyntax access)
    {
        // One that yields a value type yields its T?: the value wrapped, or none.
        var yieldsValue = NullableOf(model.GetTypeInfo(access).Type) is not null;
        if (model.GetTypeInfo(access).Type is not { IsReferenceType: true } && !yieldsValue)
            return Fail<Expr>(access, "this ?.", new Const(null, HType.Null));
        var held = Temporary(model.GetTypeInfo(access.Expression).Type, access.Expression);
        var letGo = LetGoOfLast(access);
        var acquire = new Assign(new LocalRef(held), Expr(access.Expression)) { Span = At(access) };
        Expr receiver = new LocalRef(held);
        Expr present = new Binary(BinaryOp.Ne, new LocalRef(held), new Const(null, HType.Null));
        var prepare = new List<Stmt>();
        if (NullableOf(model.GetTypeInfo(access.Expression).Type) is { } valueType)
        {
            var value = Temporary(valueType, access.Expression);
            present = new HasValue(new LocalRef(held)) { Span = At(access) };
            prepare.Add(new Assign(new LocalRef(value), new ValueOf(new LocalRef(held), false) { Span = At(access) }) { Span = At(access) });
            receiver = new LocalRef(value);
        }
        _receivers.Push(receiver);
        try
        {
            var whenNotNull = Expr(access.WhenNotNull);
            if (yieldsValue && NullableOf(model.GetTypeInfo(access.WhenNotNull).Type) is null) whenNotNull = new MakeNullable(whenNotNull);
            if (prepare.Count > 0) whenNotNull = new Sequence([.. prepare], whenNotNull) { Span = At(access) };
            Expr none = yieldsValue ? new Default(Type(model.GetTypeInfo(access).Type, access)) : new Const(null, HType.Null);
            var chosen = new Conditional(present, whenNotNull, none);
            if (letGo is null) return new Sequence([acquire], chosen) { Span = At(access) };
            var value = StatementTemporary(model.GetTypeInfo(access).Type, access, counted: true);
            return new Sequence([acquire, new Assign(new LocalRef(value), chosen) { Span = At(access) }, letGo], new LocalRef(value)) { Span = At(access) };
        }
        finally { _receivers.Pop(); }
    }

    /// <summary>
    /// Whether a value is of a native class: IsInstance, by the class's name; a constructed generic class, or a value of
    /// a type parameter, is tested as a type (TypeTest), which the specialization pass makes concrete.
    /// </summary>
    Expr ClassTest(Expr value, ITypeSymbol? valueType, ITypeSymbol tested, SyntaxNode at) =>
        valueType is ITypeParameterSymbol || tested is INamedTypeSymbol { IsGenericType: true }
            ? new TypeTest(value, Type(tested, at)) { Span = At(at) }
            : new IsInstance(value, ClassName(tested)) { Span = At(at) };

    /// <summary>
    /// Whether a reference of a type may be an array of the other: an IEnumerable&lt;T&gt; or a collection interface of T,
    /// and T[] (enumerables draft, section 4).
    /// </summary>
    bool ArrayInSequence(ITypeSymbol? from, ITypeSymbol? to) =>
        from is INamedTypeSymbol { TypeArguments: [var element] } sequence && NativeCore.IsArrayInterface(sequence) && to is IArrayTypeSymbol { Rank: 1 } array
        && SymbolEqualityComparer.Default.Equals(element, array.ElementType) && IsNativeInterface(sequence);

    /// <summary>
    /// Whether a reference of a type is tested against a native interface by its object's runtime type: from object, a
    /// native class or a native interface (TO-DO "M4: Patterns II"); or a value of a type parameter, which the specialization
    /// pass tests by its type argument (TO-DO "Native C#: Type Tests of an Unconstrained Type Parameter Against Interfaces").
    /// </summary>
    bool InterfaceTested(ITypeSymbol? from, ITypeSymbol? to) =>
        to is INamedTypeSymbol { TypeKind: TypeKind.Interface } tested && IsNativeInterface(tested)
        && (from?.SpecialType == SpecialType.System_Object || IsNativeClass(from) || from is INamedTypeSymbol { TypeKind: TypeKind.Interface } source && IsNativeInterface(source)
            || from is ITypeParameterSymbol);

    /// <summary>
    /// Whether arrays of one element type convert to arrays of another as themselves (C#'s covariance): references, to
    /// a base class or object, that HNIR holds alike (SameReference: not interfaces, whose references are pairs, nor arrays of
    /// them, an IShape[] as an object[], at any depth).
    /// </summary>
    bool Covariant(ITypeSymbol from, ITypeSymbol to) =>
        SameReference(from, to) && model.Compilation.ClassifyConversion(from, to) is { IsImplicit: true, IsReference: true };

    /// <summary>
    /// Whether a reference that C# converts to another type by reference, up or down, is natively that type's as it is, the same
    /// pointer: the same type, or both one object's pointer (OneReference), an array as an array only where its elements are so in
    /// turn (a string[] as an object[], an int[][] or an IShape[][] as an object[], not an IShape[] as an object[] nor an IShape[][] as
    /// an object[][]; TO-DO "Native C#: An Array Whose Elements Change Their Representation Converted as the Same Array").
    /// </summary>
    bool SameReference(ITypeSymbol from, ITypeSymbol to) =>
        Identical(from, to) || OneReference(from) && OneReference(to)
            && (from is not IArrayTypeSymbol fromArray || to is not IArrayTypeSymbol toArray || SameReference(fromArray.ElementType, toArray.ElementType));

    /// <summary>
    /// Whether a type's values are one object's pointer natively: a class's, a string's, a delegate's, object's, or a one-dimensional
    /// array's; not an interface's reference, the object and its table, nor a rectangular array, the core's struct (Array2D, ArrayND),
    /// nor a type parameter's value, which may be either.
    /// </summary>
    static bool OneReference(ITypeSymbol type) =>
        type.IsReferenceType && type is not ITypeParameterSymbol && type.TypeKind != TypeKind.Interface && type is not IArrayTypeSymbol { Rank: > 1 };

    /// <summary>The HNIR type a type test checks for a string or a boxed primitive; null for others.</summary>
    HType? TestedType(ITypeSymbol? t) => IsString(t) ? HType.String
        // A view's distinct type is tested as its box is made, by its EnumType (the across draft's section 6.14).
        : Distinct(t) is not null ? TypeArgument(t!, model.SyntaxTree.GetRoot())
        : t is ITypeParameterSymbol || IsProgramStruct(t) || NativeCore.StandInStructName(t) is not null || NativeCore.DefinesStruct(t) || IsDecimal(t) ? Type(t, model.SyntaxTree.GetRoot())
        : t is { TypeKind: TypeKind.Enum } ? TypeArgument(t, model.SyntaxTree.GetRoot())
        : t?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_Double
            or SpecialType.System_Single or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr
            ? Type(t, model.SyntaxTree.GetRoot()) : null;
}
