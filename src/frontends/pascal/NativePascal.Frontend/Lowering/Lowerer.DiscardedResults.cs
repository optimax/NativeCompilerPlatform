// Discarded results (TO-DO-PAS "Native Pascal: A Discarded Record Result Released at the Routine's End"): a call made as a
// statement whose result's release may run code (an interface, a variant, an anonymous method, a record or an array
// holding one; ReleaseRunsCode) is kept in a hidden local of the routine, as dcc64 37.0 keeps it, and released as a whole
// value is (FinalizeValue: a record's fields from the last) when the innermost statement list around the call ends: a
// begin-end block's, a loop's body (a single statement too), a try block's (an exception leaving it too, before its
// handlers or its finally run), a finally part's, an exception handler's or a case statement's else part's, or a unit's
// initialization or finalization section. Break and Continue release those of the blocks they leave in their loop; Exit,
// raise and goto leave them to the routine's end, which releases them all before its locals, the last made first. A managed
// record's result is finalized when its statement ends (Lowerer.ManagedRecords.cs), as dcc64 finalizes it. A long string's
// or a byte string's is kept as such a result is, its count one more while it is, as StringRefCount shows it (TO-DO-PAS
// "Native Pascal: String Reference Counts Where Section 16, Item 155 Lists Them, as dcc64"; a WideString's, which Delphi
// does not count, is dropped at once). An inline variable whose release runs code, no managed record, is
// kept so too, among the discarded results in their order (KeepInlineVariable; TO-DO-PAS "Native Pascal: Inline Variables
// Finalized at Their Block's End").
//
// Results kept until the routine's end (TO-DO-PAS "Native Pascal: A Call's Counted Result in an Expression Kept Until the
// Routine's End"): such a result of a call made in an expression (a routine's, a method's, a procedural value's, a property
// reader's, a class operator's), a long string's or a byte string's too, is kept in a hidden local of the routine, as dcc64
// 37.0 keeps it, made before the call's
// arguments make theirs, a loop's next pass assigning it again; the routine's end releases them after its discarded
// results and before its locals, the last made first, however it ends; a unit's section and the program's block release
// theirs when they end. A local variable, a value parameter or Result assigned a call's result takes it as it is (but one
// an anonymous method captures, or an outer routine's, OwnPlaceForResult); a
// field, an element, a global and a var parameter take it through such a hidden local, as dcc64 does. An as cast's
// interface assigned to any of them is taken as it is, as dcc64 assigns it (TO-DO-PAS "Native Pascal: Supports of an
// Object Whose Count Is 0 Frees It"), but by a property's writer method.
//
// In a generic routine, a call's result of the type parameter's type, discarded or in an expression, is its statement's
// temporary instead, which the statement ends in its finally, as dcc64 37.0, compiling a generic body once, ends it at
// every argument (TO-DO-PAS "Native Pascal: A Discarded Result of a Type Parameter's Type Released When Its Statement Ends,
// as dcc64"): a template's (Lowerer.Templates.cs' TemplateTemporary), the frontend's instance's (StatementTemporaryOf).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// A call's value made as a statement, of the given type: kept in a hidden local of the routine where its release may
    /// run code and a block is being lowered, which releases it when it ends; dropped at once otherwise. In a generic routine,
    /// a value of a type parameter (Same&lt;T&gt;(A);, F(); and F; of a TFunc&lt;T&gt;) is its statement's temporary instead, which the
    /// statement ends, as dcc64 37.0 ends it at every argument (TO-DO-PAS "Native Pascal: A Discarded Result of a Type
    /// Parameter's Type Released When Its Statement Ends, as dcc64"): a template's (Lowerer.Templates.cs' TemplateTemporary,
    /// TemplateTemporaryEnded) and the frontend's instance's (StatementTemporaryOf).
    /// </summary>
    void DropOrKeep(Expr value, TypeSymbol? type, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        // A template's of a type parameter of values: its statement's temporary, which the statement's finally ends by its argument's
        // kind; where no statement keeps temporaries, kept with its block's discarded results (TemplateReleased).
        if (current.DiscardScopes.Count > 0 && ValuedParameter(type) is { } valued)
        {
            if (current.ManagedTemporaries is not null)
            {
                into.Add(TemplateDiscarded(value, valued, TemplateTemporary(value, valued, type!, at, null, begins: false, out _), at));
                return;
            }
            var discarded = Temporary("discarded", valued);
            current.Discarded.Add((discarded, type!));
            current.DiscardScopes[^1].Kept.Add((discarded, type!));
            into.Add(TemplateDiscarded(value, valued, TemplateTemporary(value, valued, type!, at, discarded, begins: false, out _), at));
            return;
        }
        if (current.DiscardScopes.Count == 0 || type is null || IsManaged(type) || !ReleaseRunsCode(type) && !IsCountedText(type))
        {
            into.Add(new ExprStmt(value) { Span = SpanOf(at) });
            return;
        }
        // The frontend's instance's call of a type parameter's value as the definition's body was bound: its statement's.
        if (at is ExpressionSyntax call && ResultOfTypeParameter(call) && StatementTemporaryOf(type, at) is var (temporary, live))
        {
            into.Add(AssignValue(new LocalRef(temporary), value, at));
            into.Add(new Assign(new LocalRef(live), new Const(true, HType.Bool)) { Span = SpanOf(at) });
            return;
        }
        var kept = Temporary("discarded", Lower(type, at));
        current.Discarded.Add((kept, type));
        current.DiscardScopes[^1].Kept.Add((kept, type));
        into.Add(AssignValue(new LocalRef(kept), value, at));
    }

    /// <summary>
    /// Whether a call in an instance's body that the frontend specializes gives a value of a type parameter as the definition's
    /// body was bound (OfTypeParameter: Same&lt;T&gt;(A), F(), F of a TFunc&lt;T&gt; that its context calls; a procedural value of a
    /// TFunc&lt;T&gt; called as a statement, F;), whatever its argument: dcc64 37.0, which compiles a generic body once, releases
    /// such a temporary when its statement ends (StatementTemporaryOf), a closed type's (a TArray&lt;T&gt;'s among them) as any.
    /// </summary>
    bool ResultOfTypeParameter(ExpressionSyntax expression) =>
        OfTypeParameter(expression)
        || specialization is not null && compilation.GetSymbol(expression) is not RoutineSymbol && compilation.GetType(expression) is { } bound
            && TypeRelations.Root(bound) is { TypeKind: TypeKind.Procedural, Signature.ReturnType: { } result } && TypeRelations.Root(result).TypeKind == TypeKind.TypeParameter;

    /// <summary>
    /// A temporary of the statement being lowered for a value of a type parameter in the frontend's instance (ResultOfTypeParameter),
    /// and its flag, which the statement's finally finalizes where the flag says it was made, as a managed record's temporary
    /// (Lowerer.ManagedRecords.cs' Guard, FinalizeTemporaries); null outside a statement.
    /// </summary>
    (string Temporary, string Live)? StatementTemporaryOf(TypeSymbol type, SyntaxNode at)
    {
        if (current.ManagedTemporaries is not { } made) return null;
        var temporary = Temporary("discarded", Lower(type, at));
        var live = Temporary("live", HType.Bool);
        made.Add((temporary, live, type));
        return (temporary, live);
    }

    /// <summary>
    /// An inline variable that is no managed record, whose release runs code (ReleaseRunsCode: an interface, a variant, an
    /// anonymous method, a dynamic array of them, a record, an old-style object or a static array holding one), kept by its
    /// block as a discarded result is, among them in their order, as dcc64 37.0 keeps it (TO-DO-PAS "Native Pascal: Inline
    /// Variables Finalized at Their Block's End"): released when its block ends, each pass of a loop's, the last first, an
    /// object with a table in its place, before the routine's locals, by Break and Continue, by an exception leaving a try
    /// block, and by the routine's end for Exit and raise (a goto into or out of its block is the binder's E2127); a managed record's finally releases those after it
    /// (Lowerer.Statements.cs' LowerStatements). Not a [Weak] or [Unsafe] one, nor one an anonymous method captures, which
    /// its frame holds.
    /// </summary>
    void KeepInlineVariable(VariableSymbol variable, SyntaxNode at)
    {
        if (current.DiscardScopes.Count == 0 || variable.Type is not { } type || IsManaged(type) || !ReleaseRunsCode(type)
            || IsUncounted(variable, out _) || CapturedOwner(variable) is not null || Variable(variable, at) is not LocalRef local)
            return;
        current.Discarded.Add((local.Name, type));
        current.DiscardScopes[^1].Kept.Add((local.Name, type));
    }

    /// <summary>A statement list's lowering, the discarded results it keeps released after it, unless it leaves its block.</summary>
    void InScope(SyntaxNode at, Action<ImmutableArray<Stmt>.Builder> lower, ImmutableArray<Stmt>.Builder into)
    {
        var (lowered, kept) = Scoped(lower);
        into.AddRange(lowered);
        if (!Leaves(lowered)) ReleaseDiscarded(kept, at, into);
    }

    /// <summary>A loop's body, a block of its own whose discarded results are released when each pass ends.</summary>
    H.Block ScopedBlock(StatementSyntax statement)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        InScope(statement, lowered => LowerStatement(statement, lowered), statements);
        return new H.Block(statements.ToImmutable());
    }

    /// <summary>
    /// A try block's statements: the discarded results made in them, in their inner blocks too, released in a finally, so
    /// that an exception leaving them releases them before the try's handlers or its finally run, as dcc64 does; the
    /// statements as they are where they keep none.
    /// </summary>
    void TryBlockScope(SyntaxNode at, Action<ImmutableArray<Stmt>.Builder> lower, ImmutableArray<Stmt>.Builder into)
    {
        int first = current.Discarded.Count;
        var (lowered, _) = Scoped(lower);
        if (current.Discarded.Count == first)
        {
            into.AddRange(lowered);
            return;
        }
        var releases = ImmutableArray.CreateBuilder<Stmt>();
        ReleaseDiscarded(current.Discarded.GetRange(first, current.Discarded.Count - first), at, releases);
        usesFinally = true;
        into.Add(new Try(new H.Block(lowered.ToImmutable()), [], new H.Block(releases.ToImmutable())) { Span = SpanOf(at) });
    }

    /// <summary>A statement list lowered as a block of its own: its statements, and the discarded results it keeps.</summary>
    (ImmutableArray<Stmt>.Builder Lowered, List<(string Local, TypeSymbol Type)> Kept) Scoped(Action<ImmutableArray<Stmt>.Builder> lower)
    {
        var kept = new List<(string Local, TypeSymbol Type)>();
        current.DiscardScopes.Add((current.ContinueLabels.Count, kept));
        var lowered = ImmutableArray.CreateBuilder<Stmt>();
        lower(lowered);
        current.DiscardScopes.RemoveAt(current.DiscardScopes.Count - 1);
        return (lowered, kept);
    }

    /// <summary>Whether statements end by leaving their block (Exit, raise, Break, Continue, goto), so that nothing after them runs.</summary>
    static bool Leaves(ImmutableArray<Stmt>.Builder lowered) =>
        lowered.Count > 0 && lowered[lowered.Count - 1] is Return or Throw or Break or Continue or Goto;

    /// <summary>
    /// Break or Continue: the discarded results and inline variables of the blocks it leaves in its loop released first, the
    /// innermost block's first; those of a block with a managed record's finally around it are that finally's
    /// (Lowerer.Statements.cs' LowerStatements), which runs as Break and Continue leave it.
    /// </summary>
    void ReleaseLeftBlocks(SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        int loops = current.ContinueLabels.Count;
        for (int i = current.DiscardScopes.Count - 1; i >= 0 && current.DiscardScopes[i].Loops == loops; i--)
            if (!current.ManagedFloors.ContainsKey(current.DiscardScopes[i].Kept)) ReleaseDiscarded(current.DiscardScopes[i].Kept, at, into);
    }

    /// <summary>The routine's discarded results released at its end, before its locals, the last made first; none of those released already holds anything.</summary>
    List<Stmt> DiscardedAtEnd(SyntaxNode at)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        ReleaseDiscarded(current.Discarded, at, statements);
        return [.. statements];
    }

    /// <summary>The hidden locals that keep calls' results made in expressions (KeptResult), by name.</summary>
    readonly HashSet<string> keptResults = new(StringComparer.Ordinal);

    /// <summary>
    /// A hidden local of the routine that keeps the result of a call made in an expression until the routine's end, as dcc64
    /// 37.0 keeps it, where its release may run code and is not a managed record's (ReleaseRunsCode), or it is a long string
    /// or a byte string, whose count StringRefCount shows (IsCountedText; TO-DO-PAS "Native Pascal: String Reference Counts
    /// Where Section 16, Item 155 Lists Them, as dcc64"): a routine's, a method's, a procedural value's, a property reader's
    /// or a class operator's result, but one its assignment's target takes as it is (DirectResult). Made before the call's
    /// arguments are lowered, so that a call in an argument is made after it and released before it, as dcc64 releases them.
    /// Null for any other expression, and where nothing keeps results (outside a routine's, a section's or the program's
    /// block). Called: a procedural value its context calls without parentheses (Binder.Called). In the frontend's instance of a
    /// generic routine, a value of a type parameter as the definition's body was bound (ResultOfTypeParameter) is finalized when
    /// its statement ends too, in its finally, where its flag says it was made (FunctionContext.StatementResults, KeepResult),
    /// as dcc64 37.0 ends such a temporary at every argument (TO-DO-PAS "Native Pascal: A Discarded Result of a Type Parameter's Type Released
    /// When Its Statement Ends, as dcc64").
    /// </summary>
    string? KeptResult(ExpressionSyntax expression, TypeSymbol? type, bool called = false)
    {
        if (current.Results is not { } results || expression == current.DirectResult || type is null || IsManaged(type)
            || !ReleaseRunsCode(type) && !IsCountedText(type) || !(called || IsCallResult(expression)))
            return null;
        var kept = Temporary("result", Lower(type, expression));
        keptResults.Add(kept);
        results.Add((kept, type));
        if (ResultOfTypeParameter(expression) && current.ManagedTemporaries is not null)
            current.StatementResults[kept] = (Temporary("live", HType.Bool), type);
        // A record's or a variant's given to an inline routine, an interface's given to its value parameter: released when the
        // statement ends too, as dcc64 37.0 ends it (InlineParameter), where the routine names the parameter (InlineNamed).
        if (InlineParameter(expression) is { } parameter
            && (!IsInterfaceType(type) || parameter.Modifier == ParameterModifier.Value) && InlineNamed(expression))
            current.InlineTemporaries?.Add((kept, type));
        return kept;
    }

    /// <summary>
    /// A variant's value converted to an interface (an IInterface, or an IDispatch where the type is given): kept in a hidden
    /// local until the routine's end as a call's result is (KeptResult), as dcc64 37.0 keeps it (a typecast's in an
    /// expression, an argument's, a property writer method's); as it is where an assignment's place takes it, a variable, a
    /// field, an element, a var parameter or Result (TakesConversionItself; TO-DO-PAS "Native Pascal: Variant Lifetimes as
    /// dcc64's"), and where nothing keeps results.
    /// </summary>
    Expr KeptConversion(Expr value, SyntaxNode at, TypeSymbol? interfaceType = null)
    {
        if (current.Results is not { } results || TakesConversionItself(at)) return value;
        var type = interfaceType ?? SystemTypeSymbol("IInterface");
        var kept = Temporary("result", Lower(type, at));
        keptResults.Add(kept);
        results.Add((kept, type));
        return KeepResult(kept, value, at);
    }

    /// <summary>
    /// Whether a variant's conversion to an interface at a node is one its assignment's target takes as it is (DirectConversion):
    /// the assignment's value, or the variant a typecast of it converts (I := IInterface(V)).
    /// </summary>
    bool TakesConversionItself(SyntaxNode at) =>
        current.DirectConversion is { } direct && (at == direct || direct is InvocationExpressionSyntax cast && SymbolOf(cast.Expression) is TypeSymbol
            && cast.Arguments.Arguments.Count == 1 && cast.Arguments.Arguments[0].Expression == at);

    /// <summary>A lowering during which a variant's conversion to an interface at a value its target takes as it is keeps no hidden local (DirectConversion).</summary>
    void WithDirectConversion(ExpressionSyntax? value, Action lower)
    {
        var outer = current.DirectConversion;
        current.DirectConversion = value;
        lower();
        current.DirectConversion = outer;
    }

    /// <summary>
    /// A value converted to a variant for a Variant parameter, value or const (Lowerer.Methods.cs' ArgumentFor), where its
    /// release runs code (an interface, an anonymous method): kept in a hidden local until the routine's end, the last made
    /// first, as dcc64 37.0 keeps the variant it makes
    /// (a section's and the program's block's until they end; TO-DO-PAS "Native Pascal: Variant Lifetimes as dcc64's"); the
    /// conversion as it is for a variant, a value whose release runs nothing, and where nothing keeps results.
    /// </summary>
    Expr KeptVariant(Expr converted, TypeSymbol? variant, ExpressionSyntax from)
    {
        if (current.Results is not { } results || !IsVariant(variant) || IsVariant(TypeOf(from)) || TypeOf(from) is not { } given || !ReleaseRunsCode(given))
            return converted;
        // A variable given to a parameter an expanded inline routine never names: no variant made, as dcc64 37.0 makes none.
        if (InlineUnnamed(from)) return new Default(Lower(variant, from));
        var kept = Temporary("result", Lower(variant, from));
        keptResults.Add(kept);
        results.Add((kept, variant!));
        // An inline routine's argument: released when the statement ends too, as dcc64 37.0 ends it (InlineParameter), where the
        // routine names the parameter (InlineNamed).
        if (InlineParameter(from) is not null && InlineNamed(from)) current.InlineTemporaries?.Add((kept, variant!));
        return KeepResult(kept, converted, from);
    }

    /// <summary>
    /// The parameter of an inline routine whose call dcc64 37.0 expands (InlineExpanded) that an expression is given to as an
    /// argument, which dcc64 ends where the expansion's statement ends (TO-DO-PAS "Native Pascal: An Inline Routine's Const
    /// Variant Argument Released After the Call"): the variant made for a Variant parameter, a call's record or variant
    /// result given to any parameter, its interface result given to a value parameter; null for another expression.
    /// </summary>
    ParameterSymbol? InlineParameter(ExpressionSyntax argument) =>
        InlineCall(argument) is var (routine, index) ? routine.Parameters[index] : null;

    /// <summary>
    /// The inline routine whose expanded call (InlineExpanded) an expression is given to as an argument, and the argument's
    /// index; a property's index or value given to its reader or writer that dcc64 37.0 expands there (InlineAccessor); null
    /// for another expression.
    /// </summary>
    (RoutineSymbol Routine, int Index)? InlineCall(ExpressionSyntax argument)
    {
        if (argument.Parent is not ArgumentSyntax given || given.Parent?.Parent is not ArgumentListSyntax list
            || list.Parent is not InvocationExpressionSyntax call || SymbolOf(call.Expression) is not RoutineSymbol routine
            || !InlineExpanded(routine, call))
            return InlineAccessor(argument);
        for (int i = 0; i < list.Arguments.Count && i < routine.Parameters.Count; i++)
            if (list.Arguments[i] == given) return (routine, i);
        return null;
    }

    /// <summary>
    /// The inline reader or writer of a property (Lowerer.Methods.cs' PropertyCall) that dcc64 37.0 expands where the property
    /// is used (InlineExpanded, at the property's index expression or the assignment's target, AccessorFunction) that an
    /// expression is given to: an index of an array property, the reader's (the writer's where the property is assigned), or
    /// the value assigned to a property, the writer's last parameter (TO-DO-PAS "Native Pascal: A Called Copy Beside an Inline
    /// Routine's Expansions, as dcc64", its probes); null for another expression.
    /// </summary>
    (RoutineSymbol Routine, int Index)? InlineAccessor(ExpressionSyntax argument)
    {
        if (argument.Parent is AssignmentStatementSyntax assignment && assignment.Value == argument && PropertyOf(assignment.Target) is var (written, _, _)
            && written.Writer is RoutineSymbol writer && writer.Parameters.Count > 0 && InlineExpanded(writer, assignment.Target))
            return (writer, writer.Parameters.Count - 1);
        if (argument.Parent?.Parent is not IndexExpressionSyntax index || PropertyOf(index) is not var (property, indexes, _)) return null;
        var accessor = index.Parent is AssignmentStatementSyntax target && target.Target == index ? property.Writer : property.Reader;
        if (accessor is not RoutineSymbol routine || !InlineExpanded(routine, index)) return null;
        for (int i = 0; i < indexes.Count && i < routine.Parameters.Count; i++)
            if (indexes[i] == argument) return (routine, i);
        return null;
    }

    /// <summary>
    /// The function a property's reader or writer is called by where the property is used (Lowerer.Methods.cs' PropertyCall, at
    /// its index expression or the assignment's target): its expanded copy where dcc64 37.0 expands it there (InlineAccessor),
    /// its function otherwise.
    /// </summary>
    string AccessorFunction(RoutineSymbol accessor, SyntaxNode at) =>
        InlineExpanded(accessor, at) && HasExpandedCopy(accessor) ? ExpansionOf(accessor) : FunctionOf(accessor);

    /// <summary>
    /// Whether a variable is given to a parameter that an inline routine whose call dcc64 37.0 expands never names, for which
    /// the expansion makes no variant, counting nothing (InlineCall).
    /// </summary>
    bool InlineUnnamed(ExpressionSyntax argument)
    {
        if (argument is not IdentifierNameSyntax || SymbolAt(argument) is not (VariableSymbol or ParameterSymbol)
            || InlineCall(argument) is not var (routine, index))
            return false;
        // From its body, or from its unit's view where the unit is given as a .nlib (Lowerer.InlineCalls.cs' InlineNames).
        return InlineNames(routine.Original as RoutineSymbol ?? routine, index) == false;
    }

    /// <summary>
    /// Whether an argument of an expanded inline routine's call (InlineCall) is given to a parameter the routine names, whose
    /// argument dcc64 37.0 ends where the expansion's statement ends; one the routine never names it keeps until the routine's
    /// end, as a call's (TO-DO-PAS "Native Pascal: Inline Routines Expanded Where dcc64 Expands Them", its probes).
    /// </summary>
    bool InlineNamed(ExpressionSyntax argument) =>
        InlineCall(argument) is var (routine, index) && InlineNames(routine.Original as RoutineSymbol ?? routine, index) == true;

    /// <summary>
    /// Whether dcc64 37.0 expands a routine's call where it is: a routine whose calls it expands (Expandable), whose body ends
    /// before the call (in another unit, or earlier in the call's own source, so neither calls before the body nor recursive
    /// calls inside it are expanded); a generic routine, a generic type's method or a nested routine is expanded where the
    /// caller's routine did not begin under {$INLINE OFF}, a non-generic top-level or type method even where the call itself is
    /// under {$INLINE OFF}. A unit's routine given as a .nlib, where its view records it (Lowerer.InlineCalls.cs' LibraryInline;
    /// TO-DO-PAS "Native Pascal: A Unit's Inline Routines Counted as dcc64's Expansion From Its .nlib").
    /// </summary>
    bool InlineExpanded(RoutineSymbol routine, SyntaxNode call)
    {
        var declared = routine.Original as RoutineSymbol ?? routine;
        if (FromView(declared)) return LibraryInline(declared) is not null;
        if (call.FirstToken() is not { } at || !Expandable(declared)) return false;
        if ((IsGeneric(declared) || declared.Container is RoutineSymbol)
            && (call.FirstAncestorOrSelf<RoutineDeclarationSyntax>()?.Body?.FirstToken() ?? at).Settings.Option("INLINE") == "OFF")
            return false;
        var body = declared.Implementation ?? declared.Declaration as RoutineDeclarationSyntax;
        return body?.FirstToken() is { } first && body.LastToken() is { } last
            && !(first.Source == at.Source && first.Position > at.Position)
            && !(last.Source == at.Source && last.Position >= at.Position);
    }

    /// <summary>The routines by whether dcc64 37.0 expands their calls made after their bodies (Expandable).</summary>
    readonly Dictionary<RoutineSymbol, bool> expandable = [];

    /// <summary>
    /// Whether dcc64 37.0 expands a routine's calls made after its body: a routine declared inline, neither virtual nor
    /// abstract, no constructor, destructor or message method, no generic method of a generic type, with a body, and where
    /// {$INLINE OFF} was not in force at the body for a non-generic, non-nested routine (a generic or nested one's depends on
    /// the caller's routine, InlineExpanded). {$INLINE AUTO}, which expands small routines declared without inline too, is
    /// taken as {$INLINE ON}: dcc64's probes expanded none with an interface value parameter under it, whose expansion counts
    /// differently from a call (TO-DO-PAS "Native Pascal: Inline Routines Expanded Where dcc64 Expands Them").
    /// </summary>
    bool Expandable(RoutineSymbol declared)
    {
        if (expandable.TryGetValue(declared, out var known)) return known;
        var body = declared.Implementation ?? declared.Declaration as RoutineDeclarationSyntax;
        bool result = !declared.IsVirtual && !declared.IsOverride && !declared.IsAbstract && !declared.IsExternal
            && declared.MessageId is null && declared.RoutineKind is not (RoutineKind.Constructor or RoutineKind.Destructor)
            && !(declared.TypeParameters.Count > 0 && HasGenericOwner(declared))
            && body?.Body is not null && body.FirstToken() is not null
            && (Inline(declared.Declaration as RoutineDeclarationSyntax) ?? Inline(body)) is not null
            && (IsGeneric(declared) || declared.Container is RoutineSymbol || body.Body.FirstToken()?.Settings.Option("INLINE") != "OFF");
        return expandable[declared] = result;

        static RoutineDirectiveSyntax? Inline(RoutineDeclarationSyntax? syntax) => syntax?.Directives.FirstOrDefault(
            directive => directive.Keyword.Text.Equals("inline", StringComparison.OrdinalIgnoreCase));

        static bool HasGenericOwner(RoutineSymbol routine)
        {
            for (var container = routine.Container; container is TypeSymbol type; container = type.Container)
                if (type.TypeParameters.Count > 0) return true;
            return false;
        }
    }

    /// <summary>
    /// A call's value kept in its hidden local (KeptResult): the local assigned it, then read; a loop's next pass assigns it
    /// again, releasing the value it held; a variant built in the local, its statements (AssignValue's block) the sequence's.
    /// </summary>
    Expr KeepResult(string kept, Expr value, SyntaxNode at)
    {
        var assigned = AssignValue(new LocalRef(kept), value, at);
        ImmutableArray<Stmt> statements = assigned is H.Block block ? block.Statements : [assigned];
        // One its statement finalizes too (KeptResult, FunctionContext.StatementResults): listed among the statement's temporaries
        // once its call's arguments made theirs, so that it ends before them, the last made first, as dcc64 37.0 ends them; its
        // flag set once it holds the value.
        if (current.StatementResults.Remove(kept, out var ended) && current.ManagedTemporaries is { } made)
        {
            made.Add((kept, ended.Live, ended.Type));
            statements = statements.Add(new Assign(new LocalRef(ended.Live), new Const(true, HType.Bool)));
        }
        return new Sequence(statements, new LocalRef(kept));
    }

    /// <summary>
    /// A value lowered as a call's kept result (KeepResult), or its hidden local itself (a call evaluated first, Lowerer.Order.cs):
    /// the statements that keep it, and the local, a place to take as it is, not copied into a temporary of the routine's,
    /// which would hold the value past the release; null for another value.
    /// </summary>
    (ImmutableArray<Stmt> Statements, LocalRef Local)? AsKeptResult(Expr value) => value switch
    {
        Sequence { Value: LocalRef local } sequence when keptResults.Contains(local.Name) => (sequence.Statements, local),
        LocalRef local when keptResults.Contains(local.Name) => ([], local),
        _ => null,
    };

    /// <summary>
    /// Whether an expression is a call whose result dcc64 keeps in a hidden local: a routine's or a procedural value's call
    /// (not a typecast, string(X) too, not a System routine's), a routine or a property read through its reader named alone, an array
    /// property's read, a class operator's application (Round(R) and Trunc(R) of a record's own operator among them), an as
    /// cast (to an interface, the only one whose release runs code).
    /// </summary>
    bool IsCallResult(ExpressionSyntax expression) => expression switch
    {
        BinaryExpressionSyntax { SecondOperatorToken: null } cast when cast.OperatorToken.Text.Equals("as", StringComparison.OrdinalIgnoreCase) => true,
        InvocationExpressionSyntax invocation => invocation.Expression is not StringTypeSyntax
            && SymbolOf(invocation.Expression) is not (TypeSymbol or RoutineSymbol { Intrinsic: not Intrinsic.None }) || IsRoundingOperatorCall(invocation),
        IdentifierNameSyntax or MemberAccessExpressionSyntax or GenericNameSyntax or InheritedExpressionSyntax => SymbolOf(expression) switch
        {
            RoutineSymbol routine => routine.Intrinsic == Intrinsic.None,
            PropertySymbol property => property.Reader is RoutineSymbol,
            _ => false,
        },
        IndexExpressionSyntax index => PropertyOf(index) is var (property, _, _) && property.Reader is RoutineSymbol,
        BinaryExpressionSyntax or UnaryExpressionSyntax => OperatorAt(expression) is not null,
        _ => false,
    };

    /// <summary>
    /// Whether an expression is Round(R) or Trunc(R) of a record, its own class operator's call (Binder.RoundingOperator),
    /// whose result dcc64 37.0 keeps as a class operator's (TO-DO-PAS "Native Pascal: Round and Trunc of a Record's Own
    /// Operator, and of a Variant").
    /// </summary>
    bool IsRoundingOperatorCall(ExpressionSyntax expression) =>
        expression is InvocationExpressionSyntax invocation && SymbolOf(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Round or Intrinsic.Trunc }
        && OperatorAt(invocation) is not null;

    /// <summary>
    /// Whether an assignment's target takes a call's result as it is, as dcc64 37.0 gives the call the target's own place: a
    /// local variable, a value parameter, Result or the function's name; a field (a local record's too), an element, a global,
    /// a var or out parameter take it through a hidden local the routine's end releases (KeptResult), and so do a local and a
    /// value parameter that are not the routine's own place (OwnPlaceForResult); an absolute variable as what it overlays
    /// (Lowerer.Absolute.cs).
    /// </summary>
    bool TakesResultItself(ExpressionSyntax target) =>
        IsResultName(target) || target is IdentifierNameSyntax && Storage(SymbolOf(target)) switch
        {
            VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result } local => OwnPlaceForResult(local),
            ParameterSymbol { Modifier: ParameterModifier.Value } parameter => !referencedParameters.Contains(parameter) && OwnPlaceForResult(parameter),
            _ => false,
        };

    /// <summary>
    /// Whether an assignment's variable is named in the arguments of the call whose result it is assigned (V := PassV(V),
    /// I := PassI(I)), for which dcc64 37.0 keeps the result in a hidden local, as for a field, and then copies it into the
    /// variable, where it gives the call the variable itself otherwise (TO-DO-PAS "Native Pascal: A Variant or Record Result
    /// Holding an Interface Written Into the Caller's Variable").
    /// </summary>
    bool GivenToItsCall(AssignmentStatementSyntax assignment)
    {
        if (assignment.Value is not InvocationExpressionSyntax call || Storage(SymbolAt(assignment.Target)) is not { } variable)
            return false;
        foreach (var argument in call.Arguments.Arguments)
            foreach (var node in argument.Expression.DescendantNodesAndSelf())
                if (node is IdentifierNameSyntax name && ReferenceEquals(Storage(SymbolAt(name)), variable)) return true;
        return false;
    }

    /// <summary>
    /// Whether a local or a value parameter is a place the routine being lowered gives a call's result as it is: its own, but
    /// not one an anonymous method captures, which its frame holds, and not an outer routine's that a nested routine or an
    /// anonymous method assigns, as dcc64 37.0 keeps such a result in a hidden local until the routine's end (TO-DO-PAS
    /// "Native Pascal: A Local an Anonymous Method Captures Assigned a Call's Result"); one only nested routines use is the
    /// routine's own still.
    /// </summary>
    bool OwnPlaceForResult(Symbol variable) =>
        CapturedOwner(variable) is not { } owner || owner == current.Owner && current.Closures?.AnonymousCaptures.Contains(variable) != true;

    /// <summary>
    /// Whether an assignment's value is an as cast whose interface its target takes as it is, as dcc64 37.0 assigns it to any
    /// variable, a field, an element, a var parameter and a property written to its field, where a call's result would be kept
    /// (TO-DO-PAS "Native Pascal: Supports of an Object Whose Count Is 0 Frees It"); a property's writer method is given it as
    /// an argument, which keeps it as a call's result is.
    /// </summary>
    bool TakesCastItself(AssignmentStatementSyntax assignment) =>
        assignment.Value is BinaryExpressionSyntax { SecondOperatorToken: null } cast && cast.OperatorToken.Text.Equals("as", StringComparison.OrdinalIgnoreCase)
        && !(PropertyOf(assignment.Target) is var (property, _, _) && property.Writer is RoutineSymbol);

    /// <summary>
    /// A value that a target of the given type, one that takes a call's result as it is (TakesResultItself), takes so: the
    /// value, but null where it is converted to or from a variant, whose call's result dcc64 37.0 keeps in a hidden local, a
    /// local variable's too, and where a Variant is converted to an OleVariant's kinds (an interface to an ancestor's, a
    /// variant to a variant of its type, is taken as it is).
    /// </summary>
    ExpressionSyntax? TakenAsItIs(ExpressionSyntax value, TypeSymbol? target) =>
        IsVariant(target) != IsVariant(TypeOf(value)) || IsOleVariant(target) && !IsOleVariant(TypeOf(value)) ? null : value;

    /// <summary>A lowering during which a value, a call whose result its target takes as it is, keeps no hidden local (DirectResult).</summary>
    void WithDirectResult(ExpressionSyntax? value, Action lower)
    {
        var outer = current.DirectResult;
        current.DirectResult = value;
        lower();
        current.DirectResult = outer;
    }

    /// <summary>
    /// A unit's initialization or finalization section, or the program's block, lowered with the results of the calls in
    /// its expressions kept until it ends and released then, after its discarded results, as Delphi's section is a routine
    /// of its own; where it leaves (Exit), the function's end releases them.
    /// </summary>
    void KeepingResults(SyntaxNode at, Action<ImmutableArray<Stmt>.Builder> lower, ImmutableArray<Stmt>.Builder into)
    {
        var outer = current.Results;
        List<(string Local, TypeSymbol Type)> results = [];
        current.Results = results;
        var lowered = ImmutableArray.CreateBuilder<Stmt>();
        lower(lowered);
        current.Results = outer;
        into.AddRange(lowered);
        if (Leaves(lowered)) return;
        int start = into.Count;
        ReleaseDiscarded(results, at, into);
        // Released as the block ends: on its last token's line for a debugger (Lowerer.Statements.cs' Spanned).
        if (at.LastToken() is { } last)
            for (int i = start; i < into.Count; i++) into[i] = Spanned(into[i], TokenSpan(last), every: true);
    }

    /// <summary>
    /// The routine's kept results released at its end, the last made first: after its discarded results and its managed records'
    /// group (its managed records and its locals holding an object with a table), before the frame an anonymous method holds
    /// and its other locals, as dcc64 37.0 releases them (Lowerer.Declarations.cs' LowerBody).
    /// </summary>
    List<Stmt> ResultsAtEnd(SyntaxNode at)
    {
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        if (current.Results is { } results) ReleaseDiscarded(results, at, statements);
        return [.. statements];
    }

    /// <summary>
    /// Discarded results released, the last kept first, each as a whole value (a record's fields from the last), made nil in
    /// its place; a long string's or a byte string's through its address, which keeps the platform from handing its value on
    /// at its last read (its moves at a last use leave a variable whose address is taken alone), so that the hidden local
    /// holds it until here, as dcc64 37.0's does.
    /// </summary>
    void ReleaseDiscarded(List<(string Local, TypeSymbol Type)> kept, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        for (int i = kept.Count - 1; i >= 0; i--)
        {
            var (local, type) = kept[i];
            // A template's of a type parameter of values, by its argument's kind (Lowerer.Templates.cs).
            if (ValuedParameter(type) is { } valued) into.Add(TemplateReleased(local, valued, at));
            else if (IsCountedText(type)) into.Add(new Assign(new Deref(new H.AddressOf(new LocalRef(local))), new Default(Lower(type, at))) { Span = SpanOf(at) });
            else FinalizeParts(new LocalRef(local), type, at, into);
        }
    }
}
