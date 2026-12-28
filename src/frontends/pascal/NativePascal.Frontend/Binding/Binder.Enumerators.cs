// for-in over enumerators (TO-DO-PAS "Native Pascal: Enumerators"), as Delphi's: a collection that is no array, set or
// string has a GetEnumerator function without parameters, its own, an ancestor's or a helper's, whose result, a class, a
// record or an interface, has a MoveNext function returning Boolean and a Current property; the loop's element is
// Current's type. E2430 where the collection has no GetEnumerator, E2431 where its enumerator lacks MoveNext or Current.
// The three are kept for the lowerer (PascalCompilation.GetEnumerator, Lowerer.ForIn.cs).
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>The members a for-in loop over an enumerator uses: the collection's GetEnumerator, the enumerator's MoveNext and Current.</summary>
public sealed record ForInEnumerator(RoutineSymbol GetEnumerator, RoutineSymbol MoveNext, PropertySymbol Current);

sealed partial class Binder
{
    /// <summary>
    /// The bracketed list a for-in loop goes over (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps" and "Native Pascal:
    /// for-in Over a Bracketed List of Integers"), as dcc64 37.0 takes it: a set where it has a range ([3, 1..2] goes over 1 2
    /// 3, each value once in ascending order), of Byte, AnsiChar or its first element's type (ForInSetType), and where it is
    /// empty; otherwise a dynamic array of its elements in their order,
    /// duplicates kept ([20, 10, 0, 10]): of strings where one is a string (of the loop's variable's string type where it has
    /// one, a byte string's or a short string's), of the first other element's type where another is no ordinal, and of
    /// ordinals of the list's own type (OrdinalListType), whatever the loop's variable's, each element given to the
    /// variable as an assignment's value (E2010, E1012, W1012), as dcc64 assigns it, else one the array takes. Recorded as
    /// BindExpression records an expression, so that the lowerer builds the array (Lowerer.ForIn.cs).
    /// </summary>
    ExpressionInfo BindForInList(SetConstructorSyntax list, TypeSymbol? variableType, Scope scope, bool inferred = false) =>
        BindForInElements(list, BindSetElements(list, scope), HasRange(list), variableType, scope, inferred);

    /// <summary>
    /// Bracketed lists joined by + that a for-in loop goes over, without parentheses (IsListJoin: for I in [3, 1] + [1] do),
    /// as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: SizeOf of a Bracketed List Holding a Variable, and a for-in Over
    /// Lists Joined by +, as dcc64", its probes): one dynamic array of all their elements, one list's after another's,
    /// duplicates kept (3 1 1, [V] + [1] 7 1, ['a'] + ['bc'] of strings), typed and checked as one list's (BindForInElements:
    /// for C in ['a'] + [1] E2010 'Char' and 'Integer'); a set where a list has a range ([1..3] + [5] goes over 1 2 3 5), as
    /// any expression's, typed as a for-in loop's set is (ForInSetOf: [3] + [V..5] goes over 3 4 5); - or * among them E2015
    /// (ListSetOperationRefused: [1] - [1], [V, 2] - [2]), after their elements' errors. In parentheses they are a set,
    /// BindExpression's (([2] + [1]) goes over 1 2).
    /// </summary>
    ExpressionInfo BindForInJoin(BinaryExpressionSyntax join, TypeSymbol? variableType, Scope scope, bool inferred = false)
    {
        var lists = JoinedLists(join);
        if (lists.Exists(HasRange)) return ForInSetOf(join, BindExpression(join, scope));
        var elements = new List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)>();
        foreach (var list in lists) elements.AddRange(BindSetElements(list, scope));
        if (ListSetOperationRefused(join))
        {
            compilation.Record(join, null, null);
            return Failed;
        }
        return BindForInElements(join, elements, false, variableType, scope, inferred);
    }

    /// <summary>
    /// A for-in loop's collection that is a set of integers or characters of no type that holds them in a byte's values (a
    /// bracketed list with a range joined with another, [3] + [V..5], [V] + [V..5], or with a set's variable, [2] + S, whose
    /// operation the binder types by its first list or leaves untyped when both lists hold variables): a set of Byte or of
    /// AnsiChar (ForInSetType), recorded for the lowerer, as dcc64 37.0 goes over it (TO-DO-PAS "Native Pascal: A for-in Over
    /// a Bracketed List Joined With a Range or a Set, as dcc64", its probes: 3 4 5, 4 5, and 1 2 7 of S = [7, 1]); any other
    /// collection as it is.
    /// </summary>
    ExpressionInfo ForInSetOf(ExpressionSyntax collection, ExpressionInfo bound)
    {
        if (bound.IsError || bound.IsType) return bound;
        if (bound.Type is null)
        {
            if (ListElementType(collection) is not { } listed) return bound;
            var untypedSet = ForInSetType(listed);
            compilation.Record(collection, untypedSet, bound.Value);
            return bound with { Type = untypedSet };
        }
        if (bound.Type is not { Name: "" } type || TypeRelations.Root(type) is not { TypeKind: TypeKind.Set, ElementType: { } element })
            return bound;
        var root = TypeRelations.Root(element);
        bool bytes = root.TypeKind == TypeKind.Integer ? element.Low is { } low && element.High is { } high && low >= 0 && high <= 255
            : root.TypeKind != TypeKind.Char || TypeLayout.Of(root).Size == 1;
        if (bytes) return bound;
        var set = ForInSetType(element);
        compilation.Record(collection, set, bound.Value);
        return bound with { Type = set };
    }

    /// <summary>
    /// The elements of a for-in loop's bracketed list, or of lists joined by + (<paramref name="at"/>; BindForInList,
    /// BindForInJoin), each bound (BindSetElements), and whether one is a range: a set, or a dynamic array of them, which is
    /// recorded at <paramref name="at"/> for the lowerer.
    /// </summary>
    ExpressionInfo BindForInElements(ExpressionSyntax at, List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements,
        bool hasRange, TypeSymbol? variableType, Scope scope, bool inferred = false)
    {
        // A procedure's name that is not overloaded (PlainProcedureNamed) in a list without a range, an array's element: E2010
        // naming the loop's variable's type and the procedure as ProcedureNamedAlone does, as dcc64 37.0 reports it (TO-DO-PAS
        // "Native Pascal: A Plain Procedure's Name Alone in a Bracketed List": for B in [P0] 'Byte' and 'Procedure', for C in
        // ['a', P0] 'Char'); in a set's list its call (ProcedureCallInSet).
        if (variableType is not null && !hasRange)
            foreach (var (low, _, syntax) in elements)
            {
                if (low.IsError) break;
                if (PlainProcedureNamed(syntax, low) is null || ProcedureNamedAlone(syntax, low) is not { } procedureName) continue;
                ReportIncompatible(syntax, variableType, TypeRelations.MessageName(variableType), procedureName);
                compilation.Record(at, null, null);
                return Failed;
            }
        TypeSymbol? element = null;
        bool ranges = false, failed = false;
        foreach (var (low, high, syntax) in elements)
        {
            failed |= low.IsError || high.IsError;
            if (syntax is RangeExpressionSyntax) ranges = true;
            else if (element is null && !low.IsType && low.Type is { } type && !IsOrdinalType(type))
                element = TypeRelations.Root(type).TypeKind != TypeKind.String ? type
                    : variableType is not null && TypeRelations.Root(variableType).TypeKind == TypeKind.String ? variableType : Types.String;
        }
        bool ordinals = element is null;
        if (ordinals && !failed && !ranges) element = OrdinalListType(elements);
        if (failed || ranges || element is null)
        {
            // Its checks stop at its first element in error, as dcc64 37.0's (for I in ['a', 1..2, 3, 4, 5, 6, 7] one E2010).
            var set = SetOf(elements, stopAtMisfit: true);
            var setType = !set.IsError && elements.Count > 0 && elements[0].Low is { IsType: false, Type: { } firstType } && IsOrdinalType(firstType)
                ? ForInSetType(firstType) : set.Type;
            compilation.Record(at, set.IsError ? null : setType, set.Value);
            return set.IsError || setType is null ? set : set with { Type = setType };
        }
        // An inline variable without its type (for var X in [2.5, 1], ['a'] + [1]) over elements of kinds dcc64 37.0 infers no
        // one type of (MixedKinds): E2624 at the list, the variable an Integer, as dcc64 types it (TO-DO-PAS "Native Pascal: A
        // for-in Over a Bracketed List Joined With a Range or a Set, as dcc64", its probes: S := X then 'string' and 'Integer').
        if (inferred && MixedKinds(elements))
        {
            Report(at, BindingErrors.ElementTypeNotInferred);
            var integers = new TypeSymbol("", TypeKind.DynamicArray, at) { Container = scope.Owner, ElementType = Types.Integer };
            compilation.Record(at, integers, null);
            return ExpressionInfo.OfValue(integers);
        }
        if (variableType is null) foreach (var (low, _, syntax) in elements) CheckValueFor(element, low, syntax);
        else
        {
            // Each element given to the loop's variable as an assignment's value, in their order, once dcc64 37.0 has read the
            // whole list, its reading at the token after it (TO-DO-PAS "Native Pascal: A for-in List's Later Element of
            // Another Type, and E2226 After Too Many Errors, as dcc64", its probes): E2010 naming the variable's type and the
            // element's, E1012 or W1012 for a constant beyond its bounds, all at one place, so that its flood control lets
            // the first error through and one after a warning (for C in ['a', 1, 2] 'Char' and 'Integer' once, for I in ['a',
            // 1] 'Integer' and 'Char', for B in [1, 'a', 300, 'b'] E2010, W1012, E2010).
            var given = Holding(() => Reading(at, () =>
            {
                foreach (var (low, _, syntax) in elements) CheckValueFor(variableType, low, syntax);
            }));
            foreach (var diagnostic in given) Pass(diagnostic, null);
            if (given.Any(d => d.Diagnostic.Severity >= DiagnosticSeverity.Error))
            {
                compilation.Record(at, null, null);
                return Failed;
            }
            // An array of the variable's type where the list's own type does not take an element the variable takes (for V
            // in [1, 'a'] of a Variant), else of the list's own type, as before.
            if (element != variableType && Holding(() => { foreach (var (low, _, syntax) in elements) CheckValueFor(element, low, syntax); })
                    .Any(d => d.Diagnostic.Severity >= DiagnosticSeverity.Error))
                element = variableType;
        }
        // An array of Variants ([V], [1, V]) goes over its elements in order, each converted to the loop's variable
        // (Lowerer.ForIn.cs); a character's refuses a Variant as an assignment does (for C in [V] E2010 'Char' and 'Variant',
        // TO-DO-PAS "Native Pascal: for-in Over a Bracketed List Holding a Variant", its probes).
        var array = new TypeSymbol("", TypeKind.DynamicArray, at) { Container = scope.Owner, ElementType = element };
        compilation.Record(at, array, null);
        return ExpressionInfo.OfValue(array);
    }

    /// <summary>
    /// The element type of a for-in loop's bracketed list of ordinals without a range, as dcc64 37.0 types it whatever the
    /// loop's variable: Integer for integers, Int64 where one is a 64-bit integer or a constant beyond Integer's range; the first
    /// element's type for characters, Booleans and enumerations (each other element checked against it, E2010); null for none.
    /// </summary>
    TypeSymbol? OrdinalListType(List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements)
    {
        if (elements.Count == 0 || elements[0].Low.Type is not { } first) return null;
        if (!IsIntegerType(first)) return first;
        foreach (var (low, _, _) in elements)
        {
            if (low.Type is not { } type || !IsIntegerType(type)) continue;
            var root = TypeRelations.Root(type);
            if (root == Types.Int64 || root == Types.UInt64) return Types.Int64;
            if (low.IsConstant && OrdinalOf(low.Value) is { } ordinal && (ordinal < int.MinValue || ordinal > int.MaxValue)) return Types.Int64;
        }
        return Types.Integer;
    }

    /// <summary>
    /// Whether a for-in loop's bracketed list, or lists joined by +, holds elements of two kinds that dcc64 37.0 infers no
    /// one element type of for an inline variable without its type (InferredKind; E2624, BindForInElements): an integer and
    /// a real, a character and an integer, a currency literal and another real ([2.5, 1e300], [D, 2.5] of a Double), a Boolean
    /// or an enumeration and an integer; false where an element is of another kind, which is not checked.
    /// </summary>
    bool MixedKinds(List<(ExpressionInfo Low, ExpressionInfo High, ExpressionSyntax Syntax)> elements)
    {
        object? first = null;
        bool mixed = false;
        foreach (var (low, _, syntax) in elements)
        {
            if (InferredKind(low, syntax) is not { } kind) return false;
            first ??= kind;
            mixed |= !Equals(first, kind);
        }
        return mixed;
    }

    /// <summary>
    /// The kind of an element of a for-in loop's list that dcc64 37.0 infers an inline variable's type by, as its probes show
    /// (MixedKinds): "Integer" for any integer type's (Integer, Int64, Word, Byte(1)); "string" for a character's or a
    /// string's of any type; "Boolean"; an enumeration its own type; "Currency" for a Currency value and a currency literal (a
    /// real literal of at most four decimals, 2.5, -2.5), "Extended" for any other real (1e300, 0.12345, a Double's or a
    /// Single's value, Single(1.5)); null for another type, a Comp's among them, and a type's name.
    /// </summary>
    static object? InferredKind(ExpressionInfo value, ExpressionSyntax syntax)
    {
        if (value.IsType || value.Type is null) return null;
        var root = TypeRelations.Root(value.Type);
        var bare = WithoutParentheses(syntax);
        if (bare is UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.MinusToken or SyntaxKind.PlusToken } signed) bare = WithoutParentheses(signed.Operand);
        return root.TypeKind switch
        {
            TypeKind.Integer => "Integer",
            TypeKind.Char or TypeKind.String => "string",
            TypeKind.Boolean => "Boolean",
            TypeKind.Enumeration => root,
            TypeKind.Real when root.Name == "Comp" => null,
            TypeKind.Real => root.Name == "Currency" || bare is LiteralExpressionSyntax { Token: { Kind: SyntaxKind.RealLiteralToken } token }
                && IsCurrencyLiteral(token.Text) ? "Currency" : "Extended",
            _ => null,
        };
    }

    /// <summary>
    /// The type of a for-in loop's bracketed list that is a set, as dcc64 37.0 types the loop's inline variable over it (TO-DO-PAS
    /// "Native Pascal: A for-in Set's Inline Variable and Its Elements Beyond 255"): a set of Byte where its first element is an
    /// integer, of AnsiChar where it is a character, of the first element's own type otherwise (an enumeration's subrange too).
    /// A set of variables among its elements has it too, which the lowerer builds in its shape (Lowerer.ForIn.cs).
    /// </summary>
    TypeSymbol ForInSetType(TypeSymbol first)
    {
        var element = IsIntegerType(first) ? SystemType("Byte") : TypeRelations.Root(first).TypeKind == TypeKind.Char ? Types.AnsiChar : first;
        if (!forInSetTypes.TryGetValue(element, out var type)) forInSetTypes[element] = type = new TypeSymbol("", TypeKind.Set, null) { ElementType = element };
        return type;
    }

    readonly Dictionary<TypeSymbol, TypeSymbol> forInSetTypes = [];

    /// <summary>The element type of a for-in loop over an enumerator, its members kept; null, with E2430 or E2431, where there is none.</summary>
    TypeSymbol? EnumeratedType(ForInStatementSyntax forIn, ExpressionInfo collection, Scope scope)
    {
        var type = collection.Type!;
        if (collection.IsError || type.TypeKind == TypeKind.TypeParameter) return null;
        var name = TypeRelations.DisplayName(type);
        var getEnumerator = FindMember(type, "GetEnumerator", scope)?.OfType<RoutineSymbol>().FirstOrDefault(r => r.Parameters.Count == 0 && r.ReturnType is not null);
        if (getEnumerator is null)
        {
            Report(forIn.Collection, (s, t) => BindingErrors.ForInCannotOperate(s, t, name));
            return null;
        }
        var enumerator = getEnumerator.ReturnType!;
        if (TypeRelations.Root(enumerator).TypeKind is not (TypeKind.Class or TypeKind.Record or TypeKind.Interface))
        {
            Report(forIn.Collection, (s, t) => BindingErrors.ForInCannotOperate(s, t, name));
            return null;
        }
        var moveNext = FindMember(enumerator, "MoveNext", scope)?.OfType<RoutineSymbol>()
            .FirstOrDefault(r => r.Parameters.Count == 0 && r.ReturnType is { } result && TypeRelations.Root(result).TypeKind == TypeKind.Boolean);
        var current = FindMember(enumerator, "Current", scope)?.OfType<PropertySymbol>().FirstOrDefault(p => p.Parameters.Count == 0 && p.Reader is not null);
        string? missing = moveNext is null ? "MoveNext" : current is null ? "Current" : null;
        if (missing is not null)
        {
            Report(forIn.Collection, (s, t) => BindingErrors.ForInMissingMember(s, t, name, TypeRelations.DisplayName(enumerator), missing));
            return null;
        }
        compilation.Enumerator(forIn, new ForInEnumerator(getEnumerator, moveNext!, current!));
        return current!.Type;
    }
}
