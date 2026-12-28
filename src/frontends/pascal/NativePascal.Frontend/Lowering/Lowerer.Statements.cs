// Statements as HNIR's (TO-DO-PAS "Native Pascal: The First Programs"). A while loop is HNIR's; a repeat loop and a for loop
// are loops whose end tests come after a label that Continue goes to. A for loop evaluates its bounds once, does nothing
// where the start is past the finish, and stops at the finish before stepping past it, so that it ends at High of its type.
// A case statement is a chain of ifs on its selector, kept in a local; try and raise are HNIR's Try and Throw
// (Lowerer.Exceptions.cs). with statements are Lowerer.With.cs', goto and labels Lowerer.Goto.cs'; asm blocks are refused.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// A statement, the managed records its calls make finalized when it ends (Lowerer.ManagedRecords.cs); what it lowers to
    /// that has no span of its own given the statement's (Spanned), but a begin … end's, whose own statements (the results it
    /// keeps, released) keep the line before them.
    /// </summary>
    void LowerStatement(StatementSyntax statement, ImmutableArray<Stmt>.Builder into)
    {
        int start = into.Count;
        LowerWithTemporaries(statement, lowered => LowerStatementItself(statement, lowered), into);
        if (statement is CompoundStatementSyntax || SpanOf(statement) is not { } span) return;
        for (int i = start; i < into.Count; i++) into[i] = Spanned(into[i], span);
    }

    /// <summary>
    /// A statement lowered from a source statement with that statement's span where it has none of its own, and so its blocks'
    /// statements, nested ones too, so that a debugger has a line for each (Documents/architecture/native-debug-info-v1-draft.md,
    /// section 5.6): a for loop's step and end test on the for's line, a call's temporaries released on the call's, WriteLn's
    /// line end on WriteLn's. A nested source statement's were given its own as it was lowered (LowerStatement), a handler's
    /// bookkeeping its handler's (Lowerer.Exceptions.cs' HandlerBody). With every, each statement takes the span, its own or
    /// none (a routine's finalizers at its end, LowerBody). A block takes none itself. The statement itself where nothing changes.
    /// </summary>
    static Stmt Spanned(Stmt statement, H.SourceSpan span, bool every = false)
    {
        var s = (every || statement.Span is null) && statement is not H.Block ? statement with { Span = span } : statement;
        switch (s)
        {
            case H.Block block:
                return SpannedBlock(block, span, every);
            case If branch:
            {
                var (then, otherwise) = (SpannedBlock(branch.Then, span, every), branch.Else is { } given ? SpannedBlock(given, span, every) : null);
                return ReferenceEquals(then, branch.Then) && ReferenceEquals(otherwise, branch.Else) ? s : branch with { Then = then, Else = otherwise };
            }
            case While loop:
            {
                var (body, step) = (SpannedBlock(loop.Body, span, every), loop.Step is { } given ? SpannedBlock(given, span, every) : null);
                return ReferenceEquals(body, loop.Body) && ReferenceEquals(step, loop.Step) ? s : loop with { Body = body, Step = step };
            }
            case BreakableBlock breakable:
            {
                var body = SpannedBlock(breakable.Body, span, every);
                return ReferenceEquals(body, breakable.Body) ? s : breakable with { Body = body };
            }
            case Try tried:
            {
                var body = SpannedBlock(tried.Body, span, every);
                var catches = tried.Catches;
                for (int i = 0; i < catches.Length; i++)
                    if (SpannedBlock(catches[i].Body, span, every) is var handled && !ReferenceEquals(handled, catches[i].Body)) catches = catches.SetItem(i, catches[i] with { Body = handled });
                var final = tried.Finally is { } given ? SpannedBlock(given, span, every) : null;
                return ReferenceEquals(body, tried.Body) && catches == tried.Catches && ReferenceEquals(final, tried.Finally) ? s
                    : tried with { Body = body, Catches = catches, Finally = final };
            }
            default:
                return s;
        }
    }

    /// <summary>A block whose statements are spanned (Spanned); the block itself where none changes.</summary>
    static H.Block SpannedBlock(H.Block block, H.SourceSpan span, bool every = false)
    {
        ImmutableArray<Stmt>.Builder? changed = null;
        for (int i = 0; i < block.Statements.Length; i++)
        {
            var spanned = Spanned(block.Statements[i], span, every);
            if (changed is null)
            {
                if (ReferenceEquals(spanned, block.Statements[i])) continue;
                changed = ImmutableArray.CreateBuilder<Stmt>(block.Statements.Length);
                changed.AddRange(block.Statements, i);
            }
            changed.Add(spanned);
        }
        return changed is null ? block : block with { Statements = changed.MoveToImmutable() };
    }

    void LowerStatementItself(StatementSyntax statement, ImmutableArray<Stmt>.Builder into)
    {
        switch (statement)
        {
            case EmptyStatementSyntax:
                break;
            case CompoundStatementSyntax compound:
                // A block of its own, which releases the discarded results it keeps when it ends (Lowerer.DiscardedResults.cs).
                InScope(compound, lowered => LowerStatements(compound.Statements, 0, lowered), into);
                break;
            case AssignmentStatementSyntax assignment:
            {
                // Its place and value in dcc64's order, a place's calls evaluated once (Lowerer.Order.cs).
                var place = new Operand(assignment.Target, OperandKind.Place);
                var value = new Operand(assignment.Value, IsRoutineValue(assignment.Value, TargetType(assignment.Target)) ? OperandKind.Apart : OperandKind.Value);
                // A call's result that a local variable, a value parameter or Result takes as it is, but one the call is given too,
                // and an as cast's that any place takes so, in no hidden local (Lowerer.DiscardedResults.cs); so too a variant's
                // interface any place but a property's writer method takes (Lowerer.Variants.cs' FromVariant).
                bool direct = TakesResultItself(assignment.Target) && !GivenToItsCall(assignment) || TakesCastItself(assignment);
                WithDirectConversion(PropertyOf(assignment.Target) is var (property, _, _) && property.Writer is RoutineSymbol ? null : assignment.Value,
                    () => WithDirectResult(direct ? TakenAsItIs(assignment.Value, TargetType(assignment.Target)) : current.DirectResult,
                        () => InOrder(ValueFirst(assignment) ? [value, place] : [place, value], lowered => LowerAssignment(assignment, lowered), into, placeCalls: true)));
                break;
            }
            case ExpressionStatementSyntax expression:
                LowerCallStatement(expression.Expression, into);
                break;
            case IfStatementSyntax ifStatement:
            {
                // The managed records its condition makes finalized, and the inline routines' arguments it keeps released, before
                // either branch (Lowerer.ManagedRecords.cs).
                var (evaluation, condition) = IfCondition(ifStatement.Condition);
                into.AddRange(evaluation);
                into.Add(new If(condition, BlockOf(ifStatement.Statement),
                    ifStatement.ElseStatement is { } otherwise ? BlockOf(otherwise) : null) { Span = SpanOf(statement) });
                break;
            }
            case WhileStatementSyntax whileStatement:
            {
                // A condition that makes managed records: evaluated at the loop's start, they finalized at once (Lowerer.ManagedRecords.cs).
                var (evaluation, condition) = LoopCondition(whileStatement.Condition);
                EnterLoop(null);
                var body = ScopedBlock(whileStatement.Statement);
                var broken = LeaveLoop();
                if (evaluation.IsEmpty) into.Add(new While(condition, body) { Span = SpanOf(statement) });
                else into.Add(new While(new Const(true, HType.Bool),
                    new H.Block([.. evaluation, new If(new Unary(UnaryOp.Not, condition), H.Block.Of(new Break()), null), .. body.Statements])) { Span = SpanOf(statement) });
                // Past the loop, where Break in a case statement in it goes (Lowerer.Loops.cs' BreakOut).
                if (broken is not null) into.Add(new H.Label(broken));
                break;
            }
            case RepeatStatementSyntax repeat:
            {
                var label = current.NewLabel("continue");
                EnterLoop(label);
                var body = ImmutableArray.CreateBuilder<Stmt>();
                InScope(repeat, lowered => LowerStatements(repeat.Statements, 0, lowered), body);
                var broken = LeaveLoop();
                body.Add(new H.Label(label));
                // Its end test on until's condition's line, for a debugger (Spanned).
                var (evaluation, condition) = LoopCondition(repeat.Condition);
                var until = SpanOf(repeat.Condition);
                foreach (var evaluated in evaluation) body.Add(until is { } line ? Spanned(evaluated, line) : evaluated);
                body.Add(new If(condition, H.Block.Of(new Break { Span = until }), null) { Span = until });
                into.Add(new While(new Const(true, HType.Bool), new H.Block(body.ToImmutable())) { Span = SpanOf(statement) });
                if (broken is not null) into.Add(new H.Label(broken));
                break;
            }
            case ForStatementSyntax forStatement:
                LowerFor(forStatement, into);
                break;
            case ForInStatementSyntax forIn:
                LowerForIn(forIn, into);
                break;
            case CaseStatementSyntax caseStatement:
                LowerCase(caseStatement, into);
                break;
            case TryStatementSyntax tryStatement:
                LowerTry(tryStatement, into);
                break;
            case RaiseStatementSyntax raise:
                LowerRaise(raise, into);
                break;
            case InlineVarStatementSyntax inlineVar when IsManagedInlineVar(inlineVar):
                // In a begin-end block's statements or a repeat loop's (LowerStatements).
                Refuse(inlineVar, "an inline variable of a managed record outside a block's statements");
                break;
            case InlineVarStatementSyntax inlineVar:
                if (inlineVar.Value is { } initializer && SymbolAt(inlineVar.Names[0]) is VariableSymbol first)
                {
                    // var A, B: T := V: the value given to the first, evaluated once, then the first's to each other (TO-DO-PAS
                    // "Native Pascal: The Refusal Table's Small Constructs"); a call's result the first takes as it is, but one an
                    // anonymous method captures (Lowerer.DiscardedResults.cs' OwnPlaceForResult).
                    WithDirectConversion(initializer, () => WithDirectResult(OwnPlaceForResult(first) ? TakenAsItIs(initializer, first.Type) : current.DirectResult,
                        () => into.Add(AssignValue(Variable(first, inlineVar), LowerAssigned(initializer, first.Type), statement))));
                    for (int i = 1; i < inlineVar.Names.Count; i++)
                        if (SymbolAt(inlineVar.Names[i]) is VariableSymbol other)
                            into.Add(new Assign(Variable(other, inlineVar), Variable(first, inlineVar)) { Span = SpanOf(statement) });
                }
                // var S: T without a value, T holding counted parts: empty where it is declared, as Delphi initializes it, a loop's
                // next pass too.
                else
                    foreach (var name in inlineVar.Names)
                        if (SymbolAt(name) is VariableSymbol { Type: { } type } empty && NeedsFinalization(type) && !IsUncounted(empty, out _))
                            into.Add(new Assign(Variable(empty, inlineVar), new Default(Lower(type, inlineVar))) { Span = SpanOf(statement) });
                // Kept until its block ends, where its release runs code (Lowerer.DiscardedResults.cs).
                foreach (var name in inlineVar.Names)
                    if (SymbolAt(name) is VariableSymbol kept) KeepInlineVariable(kept, inlineVar);
                break;
            case InlineConstStatementSyntax inlineConst when InlineConstantLocal(SymbolAt(inlineConst)) is { } managedConstant && IsManaged(managedConstant.Type):
                // In a begin-end block's statements or a repeat loop's (LowerStatements).
                Refuse(inlineConst, "an inline constant of a managed record outside a block's statements");
                break;
            case InlineConstStatementSyntax inlineConst when InlineConstantLocal(SymbolAt(inlineConst)) is { } local:
                // One whose value is no constant expression: its local given its value, as an inline variable's above, and kept
                // until its block ends (Lowerer.InlineConstants.cs).
                WithDirectConversion(inlineConst.Value, () => WithDirectResult(OwnPlaceForResult(local) ? TakenAsItIs(inlineConst.Value, local.Type) : current.DirectResult,
                    () => into.Add(AssignValue(Variable(local, inlineConst), LowerAssigned(inlineConst.Value, local.Type), statement))));
                KeepInlineVariable(local, inlineConst);
                break;
            case InlineConstStatementSyntax inlineConst:
                if (compilation.GetConstantValue(inlineConst.Value) is null) Refuse(inlineConst, "an inline constant whose value is not a constant expression's");
                // An integer constant beyond its declared integer type, which the binder warned of (W1012) and holds cut to the
                // type: under {$R+} it fails where it is declared, as dcc64 37.0's does (Lowerer.Checks.cs).
                else if (SymbolAt(inlineConst) is ConstantSymbol { IsTyped: true, Type: { } constType } && RangeChecks(inlineConst.Value)
                    && IntegerConstantBeyond(inlineConst.Value, constType))
                    into.Add(Fails(Failure.IndexOutOfRange, inlineConst));
                break;
            case WithStatementSyntax with:
                LowerWith(with, into);
                break;
            case LabeledStatementSyntax labeled:
                // The label's place, then its statement (Lowerer.Goto.cs).
                if (compilation.GetSymbol(labeled) is LabelSymbol labelSymbol) into.Add(new H.Label(LabelName(labelSymbol)) { Span = SpanOf(statement) });
                LowerStatement(labeled.Statement, into);
                break;
            case GotoStatementSyntax gotoStatement:
                LowerGoto(gotoStatement, into);
                break;
            default:
                Refuse(statement, "this statement");
                break;
        }
    }

    void LowerAssignment(AssignmentStatementSyntax assignment, ImmutableArray<Stmt>.Builder into)
    {
        if (PropertyOf(assignment.Target) is var (property, indexes, instance))
            // A property's writer, or its field (Lowerer.Methods.cs).
            into.Add(PropertyWrite(assignment.Target, property, indexes, instance, assignment.Value));
        else if (AssignCode(assignment) is { } code)
            // A field of a procedural type of native code, its code (Lowerer.CodePointers.cs).
            into.Add(code);
        else if (WriteMethodHalf(assignment, into))
        {
            // TMethod(E).Code := P, TMethod(E).Data := O, TMethod(E) := M of a method pointer (Lowerer.MethodPointers.cs).
        }
        else if (AssignRoutineAddress(assignment) is { } routineAddress)
            // @F := GetProcAddress(…) of a procedural variable (Lowerer.NativeDelegates.cs).
            into.Add(routineAddress);
        else if (UncountedTarget(assignment.Target) is { } uncounted)
            // A [Weak] or [Unsafe] reference (Lowerer.WeakReferences.cs).
            into.Add(AssignUncounted(assignment, uncounted));
        else if (InterfaceBitsWrite(assignment) is { } bitsWrite)
            // IFoo(N) := I of an 8-byte integer or a pointer N, a Native Pascal interface (Lowerer.InterfaceBits.cs).
            into.Add(bitsWrite);
        else if (ReferenceBitsWrite(assignment) is { } referenceWrite)
            // NativeInt(S) := N, string(N) := S, TArr(N) := A, TProc(N) := Routine (Lowerer.ReferenceBits.cs).
            into.Add(referenceWrite);
        else if (assignment.Target is IndexExpressionSyntax variantIndex && IsVariant(TypeOf(variantIndex.Expression)))
            // V[I, J…] := X of a variant array (Lowerer.Variants.cs).
            into.Add(new ExprStmt(VariantIndexPut(variantIndex, assignment.Value)) { Span = SpanOf(assignment) });
        else if (assignment.Target is IndexExpressionSyntax { Indexes.Count: 1 } index && TypeOf(index.Expression) is { } indexed && Lower(indexed, index) is StringType)
            into.Add(SetStringChar(index, assignment.Value));
        else if (assignment.Target is IndexExpressionSyntax { Indexes.Count: 1 } bytes && TextOf(TypeOf(bytes.Expression)) == Text.Bytes)
            into.Add(SetByteStringChar(bytes, assignment.Value));
        else if (MovedCharacterWrite(assignment) is { } movedWrite)
            // PS[I, J] := C of a string's character through a pointer that moves by an index (Lowerer.MovedIndexes.cs).
            into.Add(movedWrite);
        else if (TargetType(assignment.Target) is { } assigned && IsManaged(assigned))
            // A managed record's Assign, or its fields' (Lowerer.ManagedRecords.cs).
            AssignManaged(assignment, assigned, into);
        else if (TargetType(assignment.Target) is { } valuedType && ValuedParameter(valuedType) is { } valued)
            // A template's value of a type parameter of values, by its argument's kind (Lowerer.Templates.cs).
            AssignTemplateValue(Target(assignment.Target), assignment.Value, valued, valuedType, assignment, variantCopy: true, into);
        else if (TargetType(assignment.Target) is { } cleared && ClearsByDefault(assignment.Value, cleared))
            // Default(T) of a record or a static array: the place finalized, then made zero.
            AssignDefault(Target(assignment.Target), cleared, assignment, into);
        else if (OpenStringHigh(assignment.Target) is { } high)
            // An open string: no more than its variable's greatest length written (Lowerer.OpenStrings.cs).
            AssignOpenString(assignment.Target, high, assignment.Value, assignment, into);
        else if (TargetType(assignment.Target) is { } shortType && TextOf(shortType) == Text.Short)
            // A short string: its length and its characters written, the bytes after them as they were (Lowerer.AnsiStrings.cs).
            into.Add(ShortStringWrite(Target(assignment.Target), shortType, assignment.Value, assignment));
        else if (TargetType(assignment.Target) is { } stepped && SteppedInPlace(assignment, stepped) is var (op, amount, operation, at))
        {
            // I := I + N, I := N + I, I := I - N, I := Succ(I) under {$Q+}: the place set to the result wrapped before the
            // overflow fails, as Inc's, as dcc64 37.0 sets it (SteppedInPlace, CheckedStep; Lowerer.Checks.cs).
            var type = Lower(stepped, assignment);
            Expr by = amount is null ? new Const(1L, HType.I64) : new H.Convert(LowerTo(amount, operation), HType.I64);
            var step = CheckedStep(Target(assignment.Target), op, by, type, at, Lower(operation, at));
            into.Add(SpanOf(assignment) is { } span ? SpannedBlock(step, span) : step);
        }
        else if (ArrayJoinAssigned(assignment) is { } joined)
            // V := A + B of dynamic arrays, Concat too: joined into V, as dcc64 37.0 joins into its destination (Lowerer.Arrays.cs).
            into.Add(joined);
        else
        {
            // A variant read from a place: the old value released first (Lowerer.Variants.cs). A string constant copied where
            // the place does not share it (Lowerer.Strings.cs' SharesConstant).
            var (target, targetType) = (Target(assignment.Target), TargetType(assignment.Target));
            var value = LowerAssigned(assignment.Value, targetType);
            if (!SharesConstant(assignment.Target)) value = CopiedConstant(assignment.Value, targetType, value);
            into.Add(VariantCopy(target, value, targetType, assignment.Value, assignment)
                ?? AssignValue(target, value, assignment));
        }
    }

    /// <summary>
    /// Whether a value assigned to a place of a type is Default(T) of a record or a static array whose release may run code
    /// (not a managed record's, which its Assign takes), which dcc64 37.0 assigns by finalizing the place, a record's fields
    /// from the last, where a copy releases them from the first (TO-DO-PAS "Native Pascal: Default(T) Assigned to a Record
    /// Releases Its Fields From the Last"). Default of a type made of a type parameter (Default(T), Default(TBox&lt;T&gt;) in a
    /// generic body) is not: dcc64 copies it, the fields released from the first.
    /// </summary>
    bool ClearsByDefault(ExpressionSyntax value, TypeSymbol? type) =>
        type is not null && !IsManaged(type) && TypeRelations.Root(type).TypeKind is TypeKind.Record or TypeKind.Array && ReleaseRunsCode(type)
        && value is InvocationExpressionSyntax { Expression: var named } && SymbolOf(named) is RoutineSymbol { Intrinsic: Intrinsic.Default }
        && ReferenceEquals(compilation.GetType(value), TypeOf(value));

    /// <summary>
    /// Whether a value is Default(T) of a place's own type, not one made of a type parameter (ClearsByDefault): what a managed
    /// record's place given it takes (Lowerer.ManagedRecords.cs' AssignManagedFrom, an inline variable's value, LowerStatements).
    /// </summary>
    bool IsDefaultOf(ExpressionSyntax value, TypeSymbol type) =>
        value is InvocationExpressionSyntax { Expression: var named } && SymbolOf(named) is RoutineSymbol { Intrinsic: Intrinsic.Default }
        && TypeOf(value) is { } made && TypeRelations.Root(made) == TypeRelations.Root(type) && ReferenceEquals(compilation.GetType(value), made);

    /// <summary>
    /// Default(T) assigned to a place (ClearsByDefault): the place's address taken once, the place finalized as Finalize
    /// finalizes it (FinalizeParts: a record's fields from the last, a static array's elements from the first, each counted
    /// part made nil in its place), then made zero, as dcc64 37.0 does; a managed record's whose assignment is a copy, or a
    /// record's or a static array's holding one, then initialized, as dcc64 37.0 does (InitializeValue; AssignManagedFrom).
    /// </summary>
    void AssignDefault(Expr place, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        var lowered = Lower(type, at);
        var address = Temporary("cleared", new PointerType(lowered));
        into.Add(new Assign(new LocalRef(address), new AddressOf(place)) { Span = SpanOf(at) });
        FinalizeParts(new Deref(new LocalRef(address)), type, at, into);
        into.Add(new Assign(new Deref(new LocalRef(address)), new H.Default(lowered)) { Span = SpanOf(at) });
        if (IsManaged(type)) InitializeValue(new Deref(new LocalRef(address)), type, at, into);
    }

    bool IsManagedInlineVar(InlineVarStatementSyntax inlineVar) =>
        inlineVar.Names.Any(name => SymbolAt(name) is VariableSymbol { Type: var type } && (IsManaged(type) || ValuedParameter(type) is not null));

    /// <summary>
    /// An inline variable of a managed record or template valued type (IsManagedInlineVar), or an inline constant of one whose value is no constant
    /// expression, which is a local as such a variable is (Lowerer.InlineConstants.cs): its statement, its variables of a type,
    /// and its value; null for any other statement.
    /// </summary>
    (StatementSyntax Declaration, List<VariableSymbol> Variables, ExpressionSyntax? Value)? ManagedInlineDeclaration(StatementSyntax statement)
    {
        switch (statement)
        {
            case InlineVarStatementSyntax inlineVar when IsManagedInlineVar(inlineVar):
                var variables = new List<VariableSymbol>();
                foreach (var name in inlineVar.Names)
                    if (SymbolAt(name) is VariableSymbol { Type: not null } variable) variables.Add(variable);
                return (inlineVar, variables, inlineVar.Value);
            case InlineConstStatementSyntax inlineConst when InlineConstantLocal(SymbolAt(inlineConst)) is { } local && (IsManaged(local.Type) || ValuedParameter(local.Type) is not null):
                return (inlineConst, [local], inlineConst.Value);
            default:
                return null;
        }
    }

    /// <summary>
    /// A block's statements from one on. An inline variable of a managed record, and an inline constant of one whose value is
    /// no constant expression (ManagedInlineDeclaration), is initialized where it is declared (then assigned its value, where
    /// it is given one, as an assignment does, but a record constructor's call on its type, which works on it, and Default(T)
    /// of its type, which it is already; one an anonymous method captures neither initialized there nor finalized at its
    /// block's end, Lowerer.Closures.cs' InFrame) and finalized when the block ends, in a finally around the statements after
    /// it, as Delphi does (Lowerer.ManagedRecords.cs). What the block keeps (inline variables, KeepInlineVariable, and
    /// discarded results, Lowerer.DiscardedResults.cs) after it is released in that finally first, the last first, and what it
    /// keeps before it, since the managed record before it, after it, so that the block's end, Break and Continue release what
    /// it holds in the reverse of its order, a managed record among the rest, as dcc64 37.0 does (TO-DO-PAS "Native Pascal:
    /// Inline Variables Finalized at Their Block's End"; an inline constant's as an inline variable's, TO-DO-PAS "Native
    /// Pascal: What dcc64 Compiles of a Custom Managed Record's Declarations, Compiled").
    /// </summary>
    void LowerStatements(IReadOnlyList<StatementSyntax> statements, int start, ImmutableArray<Stmt>.Builder into)
    {
        for (int i = start; i < statements.Count; i++)
        {
            if (ManagedInlineDeclaration(statements[i]) is not (StatementSyntax declaration, List<VariableSymbol> variables, var value))
            {
                LowerStatement(statements[i], into);
                continue;
            }
            var scope = current.DiscardScopes.Count > 0 ? current.DiscardScopes[^1].Kept : null;
            int first = into.Count;
            int keptBefore = scope?.Count ?? 0;
            bool open = scope is not null && current.ManagedFloors.ContainsKey(scope);
            int floor = scope is not null && open ? current.ManagedFloors[scope] : 0;
            if (scope is not null) current.ManagedFloors[scope] = keptBefore;
            var finalizers = new List<Stmt>();
            foreach (var variable in variables)
            {
                // One an anonymous method captures: its frame's, begun when the routine makes the frame and ended when the frame
                // goes, neither here nor where its block ends, as dcc64 37.0 begins and ends it (Lowerer.Closures.cs' InFrame).
                if (InFrame(variable)) continue;
                var type = variable.Type!;
                var place = Variable(variable, declaration);
                if (ValuedParameter(type) is { } valued)
                {
                    into.Add(new Assign(place, new Default(valued)));
                    into.Add(Hook(ValueHookKind.Initialize, place, null, declaration));
                    finalizers.Insert(0, Hook(ValueHookKind.Finalize, place, null, declaration));
                }
                else
                {
                    into.Add(new Assign(place, new Default(Lower(type, declaration))));
                    InitializeValue(place, type, declaration, into);
                    var finalizer = new List<Stmt>();
                    FinalizeValue(place, type, declaration, finalizer);
                    finalizers.InsertRange(0, finalizer);
                }
            }
            var rest = ImmutableArray.CreateBuilder<Stmt>();
            if (value is { } initializer && variables.Count > 0)
                LowerWithTemporaries(declaration, assigned =>
                {
                    // A record constructor called on its type works on the variable itself, in no temporary, as dcc64 37.0
                    // makes it (Lowerer.ManagedRecords.cs' ConstructorOfType). Default(T) of its type is its own Initialize
                    // alone, where it is declared, as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: Default(T) of a Managed
                    // Record Given to a Variable, as dcc64").
                    if (ValuedParameter(variables[0].Type!) is { } firstValued)
                    {
                        if (!IsDefaultOf(initializer, variables[0].Type!))
                            AssignTemplateValue(Variable(variables[0], declaration), initializer, firstValued, variables[0].Type!, declaration, variantCopy: true, assigned, itself: false);
                        for (int k = 1; k < variables.Count; k++)
                            AssignTemplateValueExpr(Variable(variables[k], declaration), Variable(variables[0], declaration), firstValued, variables[k].Type!, declaration, assigned, call: false);
                        return;
                    }
                    if (ConstructorOfType(initializer, variables[0].Type!) is { } constructor)
                    {
                        var outer = current.ConstructedIn;
                        current.ConstructedIn = (constructor, Variable(variables[0], declaration));
                        LowerCallStatement(constructor, assigned);
                        current.ConstructedIn = outer;
                    }
                    else if (!IsDefaultOf(initializer, variables[0].Type!))
                        AssignManagedFrom(Variable(variables[0], declaration), initializer, variables[0].Type!, declaration, assigned);
                    for (int k = 1; k < variables.Count; k++)
                        AssignValue(Variable(variables[k], declaration), Variable(variables[0], declaration), variables[k].Type!, declaration, assigned);
                }, rest);
            LowerStatements(statements, i + 1, rest);
            var ending = ImmutableArray.CreateBuilder<Stmt>();
            if (scope is not null)
            {
                if (open) current.ManagedFloors[scope] = floor;
                else current.ManagedFloors.Remove(scope);
                ReleaseDiscarded(scope.GetRange(keptBefore, scope.Count - keptBefore), declaration, ending);
            }
            ending.AddRange(finalizers);
            if (scope is not null)
            {
                ReleaseDiscarded(scope.GetRange(floor, keptBefore - floor), declaration, ending);
                scope.RemoveRange(floor, scope.Count - floor);
            }
            usesFinally = true;
            into.Add(new Try(new H.Block(rest.ToImmutable()), [], new H.Block(ending.ToImmutable())) { Span = SpanOf(declaration) });
            // Its initialization, its value's assignment and its finalization on its line for a debugger, as LowerStatement's (Spanned).
            if (SpanOf(declaration) is { } span)
                for (int k = first; k < into.Count; k++) into[k] = Spanned(into[k], span);
            return;
        }
    }

    H.Block BlockOf(StatementSyntax statement)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        LowerStatement(statement, statements);
        return new H.Block(statements.ToImmutable());
    }

    /// <summary>
    /// A condition: a Boolean, or one of ByteBool, WordBool and LongBool, true where it is not 0; a Boolean typecast's constant
    /// true where the ordinal dcc64 37.0 keeps for it is not 0, if Boolean(256) (PascalCompilation.GetKeptCondition).
    /// </summary>
    Expr Condition(ExpressionSyntax condition) => compilation.GetKeptCondition(condition) is { } holds
        ? new Const(holds, HType.Bool)
        : Coerce(LowerExpression(condition), TypeOf(condition), HType.Bool, condition);

    /// <summary>A local the function keeps a value in: a for loop's bounds, a case statement's selector.</summary>
    /// <summary>
    /// A new local of the routine's. One of an array type declares the platform's arrays, as a dynamic array's type does,
    /// for the arrays the lowerer makes of its own ([A, B] given to an open array, a value open array's copy, an array of
    /// const) in a module with no dynamic array of its own.
    /// </summary>
    string Temporary(string kind, HType type)
    {
        if (type is ArrayType) usesArrays = true;
        return current.AddLocal(current.NewLabel(kind), type);
    }
}
