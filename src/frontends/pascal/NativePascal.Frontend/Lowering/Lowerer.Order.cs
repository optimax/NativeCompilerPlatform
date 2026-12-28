// The order of operands, as dcc64 evaluates them (TO-DO-PAS "Native Pascal: The Order Delphi Evaluates Operands In", the
// user's answer (a): Delphi's order, its exceptions included). An expression's calls come first, from left to right, each
// call's arguments by the same rule when it is made; what the expression reads otherwise (a variable, a field, an element,
// a dereference) and its operators come after them: G + SetG(5) is 10 where SetG(5) sets G to 5. A call's arguments are
// one such expression, its object among them (Box.N + Box.SetN(5) reads Box.N after the call, Box.M(SetBox(0)) reads Box
// after SetBox), and so are an array property's indexes and a System routine's arguments (Copy, Pos, Delete, Insert, Move,
// SetLength…). Write and WriteLn write each argument before the next, as dcc64 does. An assignment's place and value are
// one too: the value's calls before the place's where the value is held in a general register (an ordinal of 4 bytes or
// less, a pointer, an object, a class reference, a plain procedure, a record, a static array or a set of 1, 2, 4 or 8
// bytes holding nothing counted), the place's first for any other (a 64-bit integer, a real, Currency, a string, a
// variant, an interface, a dynamic array, a method pointer, a value of another size), and in Inc and Dec; the reads after
// both. What dcc64 evaluates as a call counts as one: a routine's, a method's, a procedural value's, a property's reader,
// a class operator, a comparison of strings, a variant's operator and conversion, is and as, and the System routines it
// calls or makes as calls (Abs and Sqr of integers, Length and High of strings and dynamic arrays, Trunc, Round, Frac,
// Int, Sqrt, UpCase, Copy, Pos and others), not Ord, Chr, Succ, Pred, Odd or a typecast. Its exceptions: a set operator's
// left operand, and a variant operator's left operand (dcc64 copies either before the right one), are taken first as a
// call is; and and or keep their left operand first, the right one evaluated only as {$B-} has it. A routine's own locals
// and value parameters that nothing captures and whose address nothing takes cannot change in a call, so where an
// expression reads nothing else its calls stay where they are.
//
// The lowering: before an expression (a statement's, or a call's arguments) is lowered, its syntax is scanned for its
// calls and its reads; where a call could change what it reads, its calls are evaluated first, in order, into temporaries,
// which the expression's lowering then takes in their place (current.Evaluated). A call that a lowering takes otherwise
// than through LowerExpression or LowerSet would be evaluated twice, so where one is not taken, the expression is lowered
// again without them. A temporary of a counted type (a string, an interface…) is the statement's, released when the
// statement ends (StatementTemporary), not when the routine does.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// How an operand of an expression is evaluated: a value, a place (written or passed), a place read, a value taken first as
    /// a call is, apart, or an out argument's place that the caller clears, a call after its place's (Lowerer.OutParameters.cs).
    /// </summary>
    enum OperandKind { Value, Place, ReadPlace, First, Apart, Out }

    readonly record struct Operand(ExpressionSyntax Syntax, OperandKind Kind, TypeSymbol? Type = null);

    /// <summary>A call (or an operand taken first) evaluated before the expression around it, its value kept, and whether the expression took it.</summary>
    sealed class Evaluated(Expr value, TypeSymbol? type)
    {
        public Expr Value { get; } = value;
        public TypeSymbol? Type { get; } = type;
        public bool Taken { get; set; }
    }

    /// <summary>What a scan of an expression found: its calls in order, whether it reads what a call could change, the nodes it decided.</summary>
    sealed class OrderScan
    {
        public List<(ExpressionSyntax Syntax, TypeSymbol? Type)> First { get; } = [];
        public int Calls { get; set; }
        public int PlaceCalls { get; set; }
        public bool Reads { get; set; }
        public List<Symbol> Variables { get; } = [];
        public List<SyntaxNode> Decided { get; } = [];
        /// <summary>The out arguments among First whose clearing is the call there, not their value.</summary>
        public HashSet<ExpressionSyntax> Clearings { get; } = [];
    }

    /// <summary>A call's value evaluated before the expression around it, where one was (LowerExpression).</summary>
    Expr? EvaluatedValue(ExpressionSyntax expression)
    {
        if (!current.Evaluated.TryGetValue(expression, out var evaluated)) return null;
        evaluated.Taken = true;
        return evaluated.Value;
    }

    /// <summary>A set's value evaluated before the expression around it, in a set type's shape (LowerSet).</summary>
    Expr? EvaluatedSet(ExpressionSyntax expression, SetShape shape)
    {
        if (!current.Evaluated.TryGetValue(expression, out var evaluated) || ShapeOf(evaluated.Type) is not { } from) return null;
        evaluated.Taken = true;
        return CopySet(evaluated.Value, from, shape);
    }

    /// <summary>An expression in dcc64's order, where no expression around it decided it: itself, its calls first (LowerExpression).</summary>
    Expr? InOrderOf(ExpressionSyntax expression, Func<Expr> lower) =>
        expression is IdentifierNameSyntax || current.Ordered.Contains(expression) || compilation.GetConstantValue(expression) is not null ? null
            : InOrder([new Operand(expression, OperandKind.Value)], lower);

    /// <summary>An expression of operands lowered in dcc64's order: its calls evaluated first into temporaries where it reads what one could change.</summary>
    Expr InOrder(IReadOnlyList<Operand> operands, Func<Expr> lower, bool placeCalls = false)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        var result = Ordered(operands, statements, lower, placeCalls);
        return statements.Count == 0 ? result : new Sequence(statements.ToImmutable(), result);
    }

    /// <summary>
    /// A statement's operands lowered in dcc64's order, the calls evaluated first before it. Where a call evaluated first is one
    /// whose result the platform gives (a managed record's, Lowerer.ManagedRecords.cs' Made), the calls and the statement are one
    /// statement of HNIR's (OneStatement), so that the call's temporary is the statement's, begun when it starts and ended when
    /// it ends, as dcc64 37.0's, the temporary that keeps its value a copy of its bits for the statement's use. Where the
    /// statement is an assignment of such a call that comes after its place (a value of another type the record's Implicit
    /// converts), the place's calls evaluated first are run before the call's first argument (GivenFirst), so that the call's
    /// temporary is begun before them, and the assignment is the platform's, as dcc64 37.0 begins it and assigns it.
    /// </summary>
    void InOrder(IReadOnlyList<Operand> operands, Action<ImmutableArray<Stmt>.Builder> lower, ImmutableArray<Stmt>.Builder into, bool placeCalls = false)
    {
        var lowered = ImmutableArray.CreateBuilder<Stmt>();
        var first = ImmutableArray.CreateBuilder<Stmt>();
        int given = current.GivenEvaluated;
        int calls = current.GivenCalls;
        Ordered(operands, first, () =>
        {
            lowered.Clear();
            lower(lowered);
            return Int(0);
        }, placeCalls);
        if (current.GivenEvaluated > given && OneStatement([.. first, .. lowered]) is { } one) into.Add(one);
        else if (current.GivenCalls > calls && first.Count > 0 && lowered.Count == 1 && lowered[0] is Assign { Value: var value } assignment
            && IsCallValue(value) && GivenFirst(new Sequence(first.ToImmutable(), value) { Span = value.Span }) is var folded && folded is not Sequence)
            into.Add(assignment with { Value = folded });
        else
        {
            into.AddRange(first);
            into.AddRange(lowered);
        }
        current.GivenEvaluated = given;
    }

    /// <summary>
    /// Statements as one statement of HNIR's, an expression statement of their sequence, where each is one a sequence holds as a
    /// statement's part (an assignment, an expression statement, a reference bound, a free, a try with a finally alone, as the
    /// platform's lowering of given results takes them); null otherwise. The statement's own calls are all evaluated first
    /// where any is (Ordered), so that none of its assignments is of a given call's value, whose target a sequence would not
    /// give the call.
    /// </summary>
    static Stmt? OneStatement(ImmutableArray<Stmt> statements)
    {
        if (statements.Length == 0 || !statements.All(HeldInSequence)) return null;
        var span = statements[statements.Length - 1].Span;
        return new ExprStmt(new Sequence(statements, new Const(0, HType.I32)) { Span = span }) { Span = span };
    }

    /// <summary>Whether a statement is one a sequence holds as its statement's part (OneStatement).</summary>
    static bool HeldInSequence(Stmt statement) => statement switch
    {
        Assign or StoreUncounted or ExprStmt or BindRef or Free => true,
        Try { Catches.IsEmpty: true, Finally: { } final } tried => tried.Body.Statements.All(HeldInSequence) && final.Statements.All(HeldInSequence),
        _ => false,
    };

    /// <summary>
    /// The operands scanned, their calls evaluated first into the statements given where the expression reads what a call
    /// could change (or, for placeCalls, where a place has a call, which its lowering may name twice), then the expression
    /// lowered; lowered again without them where it did not take one.
    /// </summary>
    Expr Ordered(IReadOnlyList<Operand> operands, ImmutableArray<Stmt>.Builder statements, Func<Expr> lower, bool placeCalls)
    {
        var scan = new OrderScan();
        foreach (var operand in operands) Scan(operand, scan);
        bool first = scan.Calls > 0 && (placeCalls && scan.PlaceCalls > 0 || scan.Reads || scan.Variables.Any(VolatileVariable));
        int refusalsBefore = refusals.Count;
        int statementsBefore = statements.Count;
        var temporaries = current.StatementTemporaries;
        int temporariesBefore = temporaries?.Count ?? 0;
        var evaluated = new List<ExpressionSyntax>();
        var cleared = new List<ExpressionSyntax>();
        if (first)
            foreach (var (syntax, type) in scan.First)
            {
                if (scan.Clearings.Contains(syntax))
                {
                    // An out argument cleared where dcc64 clears it, among the calls, its place kept (Lowerer.OutParameters.cs).
                    if (current.Cleared.ContainsKey(syntax)) continue;
                    current.Cleared[syntax] = new Evaluated(ClearOutArgument(syntax, statements), null);
                    cleared.Add(syntax);
                    continue;
                }
                if (type is null || current.Evaluated.ContainsKey(syntax)) continue;
                var value = IsSet(type) ? LowerSet(syntax, type) : RecordText(syntax)?.Text ?? LowerExpression(syntax);
                Expr kept;
                if (value is Const) kept = value;
                else if (IsManagedTemporary(value))
                {
                    // A managed record a call made: its statement's temporary already (Lowerer.ManagedRecords.cs).
                    for (; value is Sequence sequence; value = sequence.Value) statements.AddRange(sequence.Statements);
                    kept = value;
                }
                else if (AsKeptResult(value) is var (keeping, local))
                {
                    // A call's result kept in its hidden local until the routine ends: that local (Lowerer.DiscardedResults.cs).
                    statements.AddRange(keeping);
                    kept = local;
                }
                else if (IsManaged(type) && IsCallValue(value))
                {
                    // A call whose result the platform gives (Lowerer.ManagedRecords.cs' Made): its temporary the platform's, begun as
                    // the statement starts and ended as it ends, the value's bits in a temporary for the expression's use, the calls
                    // and a statement one statement of HNIR's (InOrder's OneStatement), where a sequence's assignment copies them.
                    var temporary = new LocalRef(Temporary("first", Lower(type, syntax)));
                    statements.Add(new Assign(temporary, value) { Span = SpanOf(syntax) });
                    kept = temporary;
                    current.GivenEvaluated++;
                }
                else
                {
                    // A counted value (a string, an interface, a record holding one…) kept until the statement ends, not the routine.
                    var lowered = Lower(type, syntax);
                    var temporary = new LocalRef(NeedsFinalization(type) ? StatementTemporary("first", lowered) : Temporary("first", lowered));
                    statements.Add(new Assign(temporary, value) { Span = SpanOf(syntax) });
                    kept = temporary;
                }
                current.Evaluated[syntax] = new Evaluated(kept, type);
                evaluated.Add(syntax);
            }
        var result = lower();
        bool untaken = false;
        foreach (var syntax in evaluated)
        {
            untaken |= !current.Evaluated[syntax].Taken;
            current.Evaluated.Remove(syntax);
        }
        foreach (var syntax in cleared)
        {
            untaken |= !current.Cleared[syntax].Taken;
            current.Cleared.Remove(syntax);
        }
        if (untaken)
        {
            // A call its lowering took otherwise (it would run twice): the expression in its own order.
            refusals.RemoveRange(refusalsBefore, refusals.Count - refusalsBefore);
            statements.RemoveRange(statementsBefore, statements.Count - statementsBefore);
            temporaries?.RemoveRange(temporariesBefore, temporaries.Count - temporariesBefore);
            result = lower();
        }
        foreach (var node in scan.Decided) current.Ordered.Remove(node);
        return result;
    }

    void Decide(SyntaxNode node, OrderScan scan)
    {
        if (current.Ordered.Add(node)) scan.Decided.Add(node);
    }

    void Scan(Operand operand, OrderScan scan)
    {
        switch (operand.Kind)
        {
            case OperandKind.Value:
                ScanValue(operand.Syntax, scan);
                break;
            case OperandKind.Place or OperandKind.ReadPlace:
                int calls = scan.Calls;
                ScanPlace(operand.Syntax, operand.Kind == OperandKind.ReadPlace, scan);
                scan.PlaceCalls += scan.Calls - calls;
                break;
            case OperandKind.Out:
                int placeCalls = scan.Calls;
                ScanPlace(operand.Syntax, false, scan);
                scan.PlaceCalls += scan.Calls - placeCalls;
                // Its clearing, a call in dcc64 (_UStrClr, _IntfClear…): after its place's calls, before the next operand's.
                scan.First.Add((operand.Syntax, null));
                scan.Clearings.Add(operand.Syntax);
                scan.Calls++;
                break;
            case OperandKind.First:
                Decide(operand.Syntax, scan);
                if (compilation.GetConstantValue(operand.Syntax) is not null) break;
                scan.First.Add((operand.Syntax, operand.Type ?? TypeOf(operand.Syntax)));
                if (IsCallLike(operand.Syntax) || ContainsCall(operand.Syntax)) scan.Calls++;
                break;
        }
    }

    /// <summary>A value's calls and reads, in the order it is evaluated.</summary>
    void ScanValue(ExpressionSyntax expression, OrderScan scan)
    {
        Decide(expression, scan);
        if (compilation.GetConstantValue(expression) is not null) return;
        if (IsCallLike(expression))
        {
            // A record's value converted to text beside a string: the text, its operator's call (Lowerer.Strings.cs' RecordText).
            scan.First.Add((expression, compilation.GetRecordText(expression) ?? TypeOf(expression)));
            scan.Calls++;
            return;
        }
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                ScanValue(parenthesized.Expression, scan);
                break;
            case BinaryExpressionSyntax procedural when IsProceduralComparison(procedural):
                // Procedural values compared by identity: a routine named is its value, no call (an object's method, the object read).
                foreach (var side in new[] { procedural.Left, procedural.Right })
                {
                    var inner = WithoutParentheses(side);
                    if (SymbolOf(inner) is not RoutineSymbol) ScanValue(side, scan);
                    else if (inner is MemberAccessExpressionSyntax { Expression: var owner } && SymbolOf(owner) is not (TypeSymbol or UnitSymbol)) ScanValue(owner, scan);
                }
                break;
            case BinaryExpressionSyntax binary:
                // A set operator's left operand, which dcc64 copies before it evaluates the right one.
                if (binary.SecondOperatorToken is null && binary.OperatorToken.Text is "+" or "-" or "*" && IsSet(TypeOf(binary)))
                    Scan(new Operand(binary.Left, OperandKind.First, TypeOf(binary.Left) ?? TypeOf(binary)), scan);
                else ScanValue(binary.Left, scan);
                ScanValue(binary.Right, scan);
                break;
            case UnaryExpressionSyntax unary:
                ScanValue(unary.Operand, scan);
                break;
            case IdentifierNameSyntax or GenericNameSyntax:
                Read(SymbolOf(expression), scan);
                break;
            case MemberAccessExpressionSyntax member:
                if (SymbolOf(member.Expression) is not (TypeSymbol or UnitSymbol)) ScanValue(member.Expression, scan);
                Read(SymbolOf(member), scan);
                break;
            case IndexExpressionSyntax index:
                ScanValue(index.Expression, scan);
                foreach (var position in index.Indexes) ScanValue(position, scan);
                scan.Reads = true;
                break;
            case DereferenceExpressionSyntax dereference:
                ScanValue(dereference.Expression, scan);
                scan.Reads = true;
                break;
            case AddressOfExpressionSyntax address:
                ScanPlace(address.Operand, false, scan);
                break;
            case InvocationExpressionSyntax invocation:
                // A typecast, or a System routine that is no call.
                foreach (var argument in invocation.Arguments.Arguments) ScanValue(argument.Expression, scan);
                break;
            case SetConstructorSyntax list:
                foreach (var element in list.Elements)
                    if (element is RangeExpressionSyntax range)
                    {
                        ScanValue(range.Low, scan);
                        ScanValue(range.High, scan);
                    }
                    else ScanValue(element, scan);
                break;
            case ConditionalExpressionSyntax conditional:
                ScanValue(conditional.Condition, scan);
                ScanValue(conditional.WhenTrue, scan);
                ScanValue(conditional.WhenFalse, scan);
                break;
        }
    }

    /// <summary>A place's calls and reads: what its address is made of, and the place itself where it is read (Inc's).</summary>
    void ScanPlace(ExpressionSyntax place, bool read, OrderScan scan)
    {
        Decide(place, scan);
        switch (place)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                ScanPlace(parenthesized.Expression, read, scan);
                break;
            case IdentifierNameSyntax or GenericNameSyntax:
                if (read) Read(SymbolOf(place), scan);
                break;
            case MemberAccessExpressionSyntax member:
                if (SymbolOf(member.Expression) is not (TypeSymbol or UnitSymbol))
                {
                    if (TypeOf(member.Expression) is { } owner && TypeRelations.Root(owner).TypeKind == TypeKind.Record) ScanPlace(member.Expression, false, scan);
                    else ScanValue(member.Expression, scan);
                }
                if (read) Read(SymbolOf(member), scan);
                break;
            case IndexExpressionSyntax index:
                if (PropertyOf(index) is var (_, _, instance))
                {
                    // An array property's writer: its object, then its indexes.
                    var owner = instance ?? (index.Expression as MemberAccessExpressionSyntax)?.Expression;
                    if (owner is not null && SymbolOf(owner) is not (TypeSymbol or UnitSymbol)) ScanValue(owner, scan);
                }
                else if (TypeOf(index.Expression) is { } indexed && (TypeRelations.Root(indexed).TypeKind is TypeKind.Array or TypeKind.String))
                    ScanPlace(index.Expression, false, scan);
                else ScanValue(index.Expression, scan);
                foreach (var position in index.Indexes) ScanValue(position, scan);
                if (read) scan.Reads = true;
                break;
            case DereferenceExpressionSyntax dereference:
                ScanValue(dereference.Expression, scan);
                if (read) scan.Reads = true;
                break;
            case InvocationExpressionSyntax { Arguments.Arguments: [var single] } cast when SymbolOf(cast.Expression) is TypeSymbol:
                ScanPlace(single.Expression, read, scan);
                break;
            default:
                ScanValue(place, scan);
                break;
        }
    }

    /// <summary>
    /// A variable read: a global's, a field's or a typed constant's is one a call could change; a local's or a parameter's is
    /// decided after the scan; an absolute variable's is that of what it overlays (Lowerer.Absolute.cs).
    /// </summary>
    static void Read(Symbol? symbol, OrderScan scan)
    {
        switch (Storage(symbol))
        {
            case FieldSymbol or PropertySymbol or ConstantSymbol { IsTyped: true }:
            case VariableSymbol { VariableKind: VariableKind.Global or VariableKind.ThreadVar }:
                scan.Reads = true;
                break;
            case (VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result } or ParameterSymbol) and var stored:
                scan.Variables.Add(stored);
                break;
        }
    }

    /// <summary>
    /// Whether a call could change a local or a parameter: a var, out or untyped parameter, a const one passed by reference,
    /// one an anonymous method or a nested routine captures, or one whose address its routine takes or passes.
    /// </summary>
    bool VolatileVariable(Symbol variable)
    {
        if (variable is ParameterSymbol parameter && (parameter.Type is null || parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out or ParameterModifier.ConstRef
            || parameter.Modifier == ParameterModifier.Const && TypeRelations.Root(parameter.Type).TypeKind is TypeKind.Record or TypeKind.Array or TypeKind.Set
            || referencedParameters.Contains(parameter)))
            return true;
        return CapturedOwner(variable) is not null || Exposed(variable);
    }

    /// <summary>The locals and parameters of each routine whose address it takes (@X, Addr) or passes as an argument (any, by reference or not).</summary>
    readonly Dictionary<Symbol, HashSet<Symbol>?> exposedVariables = [];

    bool Exposed(Symbol variable)
    {
        if (variable.Container is not { } container) return true;
        if (!exposedVariables.TryGetValue(container, out var exposed))
        {
            var body = container is RoutineSymbol routine ? (SyntaxNode?)routine.Implementation ?? routine.Declaration : container.Declaration;
            if (body is not null)
            {
                exposed = [];
                foreach (var node in body.DescendantNodesAndSelf())
                {
                    var operand = node switch
                    {
                        AddressOfExpressionSyntax address => address.Operand,
                        ArgumentSyntax argument => argument.Expression,
                        _ => null,
                    };
                    if (operand is not null && RootVariable(operand) is { } root) exposed.Add(root);
                }
            }
            exposedVariables[container] = exposed;
        }
        return exposed is null || exposed.Contains(variable);
    }

    /// <summary>The variable a place is part of: X of X, X.F, X[I] and T(X); what X overlays where it is absolute (Lowerer.Absolute.cs).</summary>
    Symbol? RootVariable(ExpressionSyntax place) => place switch
    {
        ParenthesizedExpressionSyntax parenthesized => RootVariable(parenthesized.Expression),
        MemberAccessExpressionSyntax member => RootVariable(member.Expression),
        IndexExpressionSyntax index => RootVariable(index.Expression),
        InvocationExpressionSyntax { Arguments.Arguments: [var single] } => RootVariable(single.Expression),
        IdentifierNameSyntax => Storage(SymbolAt(place)),
        _ => null,
    };

    /// <summary>Whether dcc64 evaluates an expression as a call, before the reads of the expression around it.</summary>
    bool IsCallLike(ExpressionSyntax expression)
    {
        // A record's value converted to text beside a string by its class operator Implicit, a call (G := G + R reads G after it).
        if (compilation.GetImplicitCall(expression) is not null || compilation.GetRecordText(expression) is not null) return true;
        switch (expression)
        {
            case InvocationExpressionSyntax invocation:
                if (compilation.IsArrayCreation(invocation)) return true;
                switch (SymbolOf(invocation.Expression))
                {
                    case TypeSymbol type:
                        // A typecast: a call where a record's class operator or a variant's conversion makes it (not
                        // TVarData(V), the variant's place).
                        return OperatorAt(invocation) is not null || invocation.Arguments.Arguments is [var single] && TypeOf(single.Expression) is { } from
                            && (ConversionOperator(single.Expression, from, type, typecast: true) is not null
                                || IsVariant(from) != IsVariant(type) && TypeRelations.Root(IsVariant(from) ? type : from).TypeKind != TypeKind.Record);
                    case RoutineSymbol { Intrinsic: Intrinsic.None }:
                        return true;
                    case RoutineSymbol routine:
                        return IntrinsicCall(routine.Intrinsic, invocation.Arguments.Arguments);
                    case null when invocation.Expression is StringTypeSyntax or FileTypeSyntax:
                        return false;
                    default:
                        return true;
                }
            case IdentifierNameSyntax or MemberAccessExpressionSyntax or GenericNameSyntax:
                return SymbolOf(expression) switch
                {
                    // A function's name that begins an assignment's target, its Result (Lowerer.Places.cs).
                    RoutineSymbol when IsResultBeginningTarget(expression) => false,
                    RoutineSymbol { Intrinsic: Intrinsic.None } => true,
                    RoutineSymbol routine => IntrinsicCall(routine.Intrinsic, []),
                    PropertySymbol property => property.Reader is RoutineSymbol,
                    _ => false,
                };
            case IndexExpressionSyntax index:
                return PropertyOf(index) is var (indexed, _, _) ? indexed.Reader is RoutineSymbol : IsVariant(TypeOf(index.Expression));
            case BinaryExpressionSyntax binary:
            {
                // Procedural values compared by identity: no call (Lowerer.Procedural.cs).
                if (IsProceduralComparison(binary)) return false;
                if (OperatorAt(binary) is not null || IsVariant(TypeOf(binary.Left)) || IsVariant(TypeOf(binary.Right))) return true;
                var op = binary.OperatorToken.Text.ToLowerInvariant();
                if (binary.SecondOperatorToken is null && op is "is" or "as") return true;
                if (op is "=" or "<>" or "<" or ">" or "<=" or ">=") return IsStringComparison(binary);
                // and and or of truths, the right operand evaluated only as {$B-} has it: a call as a whole where either has one.
                if (op is "and" or "or" && TypeOf(binary) is { } truth && TypeRelations.Root(truth).TypeKind == TypeKind.Boolean) return ContainsCall(binary);
                return false;
            }
            case UnaryExpressionSyntax unary:
                return OperatorAt(unary) is not null || IsVariant(TypeOf(unary.Operand));
            case ConditionalExpressionSyntax conditional:
                return ContainsCall(conditional);
            case InheritedExpressionSyntax:
                return true;
            default:
                return false;
        }
    }

    /// <summary>A comparison of procedural values (ProceduralComparison's): by identity, or of a function's results where it calls one.</summary>
    bool IsProceduralComparison(BinaryExpressionSyntax binary) =>
        binary.SecondOperatorToken is null && binary.OperatorToken.Text is "=" or "<>" && (ProceduralOperand(binary.Left) ?? ProceduralOperand(binary.Right)) is not null;

    /// <summary>A comparison of strings, a call of the run-time library's in dcc64 (but against '', a test of the reference).</summary>
    bool IsStringComparison(BinaryExpressionSyntax binary)
    {
        bool IsString(ExpressionSyntax side) => TypeOf(side) is { } type && TypeRelations.Root(type).TypeKind == TypeKind.String;
        bool IsEmpty(ExpressionSyntax side) => compilation.GetConstantValue(side) is "";
        return (IsString(binary.Left) || IsString(binary.Right)) && !IsEmpty(binary.Left) && !IsEmpty(binary.Right);
    }

    /// <summary>Whether a node under an expression is a call.</summary>
    bool ContainsCall(ExpressionSyntax expression)
    {
        foreach (var node in expression.DescendantNodesAndSelf())
            if (node != expression && node is ExpressionSyntax inner && IsCallLike(inner)) return true;
        return false;
    }

    /// <summary>The System routines dcc64 evaluates as calls.</summary>
    bool IntrinsicCall(Intrinsic intrinsic, IReadOnlyList<ArgumentSyntax> arguments)
    {
        var first = arguments.Count > 0 ? TypeOf(arguments[0].Expression) : null;
        var kind = first is null ? TypeKind.Error : TypeRelations.Root(first).TypeKind;
        return intrinsic switch
        {
            Intrinsic.Abs or Intrinsic.Sqr => kind is TypeKind.Integer or TypeKind.Variant,
            Intrinsic.Length or Intrinsic.High => kind == TypeKind.DynamicArray || kind == TypeKind.String && !TypeRelations.IsShortString(TypeRelations.Root(first!)),
            Intrinsic.UpCase or Intrinsic.Trunc or Intrinsic.Round or Intrinsic.Frac or Intrinsic.Int or Intrinsic.Sqrt or Intrinsic.Pos or Intrinsic.Copy
                or Intrinsic.Concat or Intrinsic.Sin or Intrinsic.Cos or Intrinsic.ArcTan or Intrinsic.Ln or Intrinsic.Exp
                or Intrinsic.Eof or Intrinsic.Eoln or Intrinsic.SeekEof or Intrinsic.SeekEoln or Intrinsic.FilePos
                or Intrinsic.FileSize or Intrinsic.AtomicCmpExchange
                or Intrinsic.AtomicDecrement or Intrinsic.AtomicExchange or Intrinsic.AtomicIncrement => true,
            _ => false,
        };
    }

    /// <summary>The arguments of a System routine dcc64 calls: an Atomic routine's target a place, the others values.</summary>
    static List<Operand> IntrinsicOperands(Intrinsic intrinsic, IReadOnlyList<ArgumentSyntax> arguments) =>
        [.. arguments.Select((argument, i) => new Operand(argument.Expression, i == 0 && intrinsic is Intrinsic.AtomicCmpExchange or Intrinsic.AtomicDecrement
            or Intrinsic.AtomicExchange or Intrinsic.AtomicIncrement ? OperandKind.Place : OperandKind.Value))];

    /// <summary>A System procedure's arguments as dcc64 evaluates a call's, its places by reference; null for another procedure.</summary>
    static Operand[]? ProcedureOperands(Intrinsic intrinsic, IReadOnlyList<ArgumentSyntax> arguments)
    {
        int[]? places = intrinsic switch
        {
            Intrinsic.Delete or Intrinsic.SetLength or Intrinsic.FillChar or Intrinsic.SetString => [0],
            Intrinsic.Insert => [1],
            Intrinsic.Move => [0, 1],
            Intrinsic.Val => [1, 2],
            _ => null,
        };
        if (places is null || arguments.Count < 2) return null;
        return [.. arguments.Select((argument, i) => new Operand(argument.Expression,
            places.Contains(i) ? OperandKind.Place : argument.Expression is SetConstructorSyntax ? OperandKind.Apart : OperandKind.Value))];
    }

    /// <summary>An array property's operands: its object (where it is used on one), then its indexes.</summary>
    List<Operand> PropertyOperands(IndexExpressionSyntax index, IReadOnlyList<ExpressionSyntax> indexes, ExpressionSyntax? instance)
    {
        var operands = new List<Operand>();
        var owner = instance ?? (index.Expression as MemberAccessExpressionSyntax)?.Expression;
        if (owner is not null && SymbolOf(owner) is not (TypeSymbol or UnitSymbol) && TypeOf(owner) is { } ownerType)
            operands.Add(new Operand(owner, TypeRelations.Root(ownerType).TypeKind == TypeKind.Record ? OperandKind.Place : OperandKind.Value));
        operands.AddRange(indexes.Select(position => new Operand(position, OperandKind.Value)));
        return operands;
    }

    /// <summary>A call's operands: its object (where it is called on one) and its arguments, as its parameters take them.</summary>
    List<Operand> CallOperands(IReadOnlyList<ParameterSymbol> parameters, IReadOnlyList<ArgumentSyntax> arguments, SyntaxNode at, ExpressionSyntax? value = null)
    {
        var operands = new List<Operand>();
        if (value is not null) operands.Add(new Operand(value, OperandKind.Value));
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        if (target is MemberAccessExpressionSyntax { Expression: var instance } && SymbolOf(instance) is not (TypeSymbol or UnitSymbol) && TypeOf(instance) is { } instanceType)
            operands.Add(new Operand(instance, TypeRelations.Root(instanceType).TypeKind == TypeKind.Record ? OperandKind.Place : OperandKind.Value));
        for (int i = 0; i < arguments.Count; i++)
        {
            var parameter = i < parameters.Count ? parameters[i] : null;
            var argument = arguments[i].Expression;
            // An open array's list: its elements in order, as dcc64 makes it before the call; a routine given as a procedural value.
            if (parameter is not null && (IsOpenArray(parameter.Type) && argument is SetConstructorSyntax || IsRoutineValue(argument, parameter.Type)))
                operands.Add(new Operand(argument, OperandKind.Apart));
            // An out argument that the caller clears, its clearing a call (Lowerer.OutParameters.cs); another var or out one.
            else if (parameter is { Modifier: ParameterModifier.Out } && !IsOpenArray(parameter.Type) && ClearedAsOut(TypeOf(argument)))
                operands.Add(new Operand(argument, OperandKind.Out));
            else if (parameter is { Type: null } or { Modifier: ParameterModifier.Var or ParameterModifier.Out }) operands.Add(new Operand(argument, OperandKind.Place));
            // The caller's variable given to a parameter passed by reference (Lowerer.ConstReferences.cs), but one an expanded inline
            // routine writes, which takes a copy (Lowerer.InlineCalls.cs' ExpandedReference).
            else if (parameter is not null && PassedByReference(parameter) && !ExpandedByReference(parameter)
                && (IsReferencePlace(argument, Lower(parameter.Type, argument)) || IsShorterPlace(argument, parameter.Type)))
                operands.Add(new Operand(argument, OperandKind.Place));
            else operands.Add(new Operand(argument, OperandKind.Value));
        }
        return operands;
    }

    /// <summary>A routine named where a procedural type is expected: its value, no call.</summary>
    bool IsRoutineValue(ExpressionSyntax expression, TypeSymbol? target) =>
        target is not null && TypeRelations.Root(target).TypeKind == TypeKind.Procedural && WithoutParentheses(expression) is var named
        && (named is AnonymousMethodExpressionSyntax || named is not InvocationExpressionSyntax && SymbolOf(named) is RoutineSymbol);

    /// <summary>The operands of an operator dcc64 evaluates as a call: a class operator's, a comparison of strings', a variant operator's; null for another.</summary>
    Operand[]? OperatorOperands(BinaryExpressionSyntax binary)
    {
        if (!IsCallLike(binary) || binary.SecondOperatorToken is not null || IsProceduralComparison(binary)) return null;
        var op = binary.OperatorToken.Text.ToLowerInvariant();
        if (op is "is" or "as" or "and" or "or" && OperatorAt(binary) is null && !IsVariant(TypeOf(binary.Left)) && !IsVariant(TypeOf(binary.Right))) return null;
        if (OperatorAt(binary) is null && (IsVariant(TypeOf(binary.Left)) || IsVariant(TypeOf(binary.Right))))
        {
            // A variant operator: its left operand copied first, and an operand of another type converted, both calls in dcc64;
            // a comparison reads a variant where it is, and so is a character pointer beside it read, its calls first, as its
            // characters (Lowerer.CharArrays.cs' VariantBesideAnsiChars), where a pointer kept would outlive the string a
            // typecast of a call's makes (V = PAnsiChar(AnsiString(S))).
            bool comparison = op is "=" or "<>" or "<" or ">" or "<=" or ">=";
            Operand Side(ExpressionSyntax side, bool left) =>
                !IsVariant(TypeOf(side)) && (TypeOf(side) is not { } type || TypeRelations.CharPointerElement(type) is null) || left && !comparison && IsVariant(TypeOf(side))
                    ? new Operand(side, OperandKind.First) : new Operand(side, OperandKind.Value);
            return [Side(binary.Left, true), Side(binary.Right, false)];
        }
        return [new Operand(binary.Left, OperandKind.Value), new Operand(binary.Right, OperandKind.Value)];
    }

    /// <summary>
    /// Whether dcc64 evaluates an assignment's value before its place: where the value is held in a general register (an
    /// ordinal of 4 bytes or less, a pointer, an object, a class reference, a plain procedure, a record, a static array or a
    /// set of 1, 2, 4 or 8 bytes holding nothing counted), and where a call makes a managed record, whose result the platform
    /// gives a temporary of the statement that the call fills before the place is found, whatever its size (the lifetime
    /// draft's section 9.3; Lowerer.ManagedRecords.cs' AssignManagedFrom), as dcc64 37.0 does; not where a property's writer
    /// is called with it.
    /// </summary>
    bool ValueFirst(AssignmentStatementSyntax assignment)
    {
        if (PropertyOf(assignment.Target) is var (property, _, _) && property.Writer is RoutineSymbol) return false;
        if (TargetType(assignment.Target) is not { } type) return false;
        if (MakesManaged(WithoutParentheses(assignment.Value), type)) return true;
        var root = TypeRelations.Root(type);
        int? size = TypeLayout.Of(type).Size;
        return root.TypeKind switch
        {
            TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration or TypeKind.Subrange => size <= 4,
            TypeKind.Pointer or TypeKind.Class or TypeKind.ClassReference => true,
            TypeKind.Procedural => IsPlainProcedural(type),
            TypeKind.Record or TypeKind.Array or TypeKind.Set => size is 1 or 2 or 4 or 8 && !NeedsFinalization(type),
            _ => false,
        };
    }
}
