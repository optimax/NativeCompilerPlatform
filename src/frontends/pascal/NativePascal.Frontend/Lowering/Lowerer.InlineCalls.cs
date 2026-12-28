// An inline routine's value parameters counted as dcc64 37.0's expansion counts them (TO-DO-PAS "Native Pascal: Inline
// Routines Expanded Where dcc64 Expands Them", its probes). npas calls an inline routine where dcc64 expands it, and gives
// the call what the expansion counts. dcc64's expansion reads an interface value parameter's argument in place, holding
// nothing, where the routine does not write the parameter; copies a variant or a record place given to a variant or a
// record value parameter, but takes a variant or a record it makes for the call (a conversion's, a call's result) as the
// parameter itself; copies a managed record as a call copies it. So a routine whose every call dcc64 expands
// (ExpandedEverywhere) does not hold an interface value parameter it names (Lowerer.InterfaceParameters.cs' HeldParameter;
// one it writes the platform owns all the same, as the expansion copies it), nor copy a variant or record value parameter
// it names but never writes (ExpandedBorrows; Lowerer.ManagedRecords.cs' CopiedParametersRelease), its caller copying a
// place given to one instead, released when the statement ends (ExpandedCopy). Such a routine's value parameter of an
// interface, a variant, a string or such a record that it may write is the caller's hidden local, passed by reference
// (ExpandedByReference, ExpandedReference; TO-DO-PAS "Native Pascal: An Inline Routine's Written Parameter and a Unit's
// Inline Routines Counted as dcc64's Expansion"): a place's copy, or the value made for the call itself, which the
// routine writes where it is, released when the statement ends, as dcc64's expansion writes and releases it. A routine
// dcc64 also calls somewhere, before its body in its source, through its address, as a property's reader or writer, or
// as a method that may implement an interface's (ImplementsInterface), has two functions, as dcc64 compiles a called
// routine beside its expansions (TO-DO-PAS "Native Pascal: A Called Copy Beside an Inline Routine's Expansions, as
// dcc64", the user's answer (a)): its function, which those uses call, holding and copying its value parameters as any
// routine does, and its expanded copy (ExpansionOf, Routine$inline), which the calls dcc64 expands call, lowered as the
// expansion counts (loweringExpansion, ExpandedHere), its caller giving it its arguments so (ExpandedArgument,
// CalledFunction). A unit built as a .nlib holds both for each such routine it declares, its view recording which
// parameters each names, writes and passes by reference (UnitInlineOf; UnitLibrary.Inlines), so that a program built
// against it calls the copy as dcc64's program expands the routine (TO-DO-PAS "Native Pascal: A Unit's Inline Routines
// Counted as dcc64's Expansion From Its .nlib"). A call's result given to a parameter the routine never names is kept until the
// routine's end, as dcc64's expansion keeps it, one given to a parameter it names released when the statement ends
// (Lowerer.DiscardedResults.cs' InlineNamed).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The routines dcc64 37.0 expands that some name of in the compilation is no expanded call (ExpandedEverywhere).</summary>
    HashSet<RoutineSymbol>? calledInline;

    /// <summary>The routines by whether dcc64 37.0 expands every call of them (ExpandedEverywhere).</summary>
    readonly Dictionary<RoutineSymbol, bool> expandedEverywhere = [];

    /// <summary>
    /// Whether dcc64 37.0 expands every call of a routine (Expandable, InlineExpanded), so that its one function is lowered as
    /// the expansion counts (Expansion): every name of it in the compilation, its own headings' aside, is a call made after its
    /// body in its source, none its address or a name without parentheses (a property's reader among them); and it is no
    /// method that may implement an interface's (ImplementsInterface), which a call through the interface calls. None of a
    /// unit built as a .nlib (unitMode), whose other uses its clients make: it holds both functions (ExpansionOf).
    /// </summary>
    bool ExpandedEverywhere(RoutineSymbol routine)
    {
        var declared = routine.Original as RoutineSymbol ?? routine;
        if (expandedEverywhere.TryGetValue(declared, out var known)) return known;
        if (unitMode || !Expansion(declared) || ImplementsInterface(declared)) return expandedEverywhere[declared] = false;
        if (calledInline is null)
        {
            calledInline = [];
            // A copy of the names: a generic's instance bound as the lowering asks for it names more.
            foreach (var (name, symbol) in compilation.References.ToArray())
                if (symbol is RoutineSymbol named && Expandable(named.Original as RoutineSymbol ?? named)
                    && name.FirstAncestorOrSelf<RoutineHeadingSyntax>() is null && !IsExpandedCall(name, named))
                    calledInline.Add(named.Original as RoutineSymbol ?? named);
        }
        return expandedEverywhere[declared] = !calledInline.Contains(declared);
    }

    /// <summary>The routines by whether dcc64 37.0's expansion of them counts otherwise than their calls (Expansion).</summary>
    readonly Dictionary<RoutineSymbol, bool> expansions = [];

    /// <summary>
    /// Whether dcc64 37.0's expansion of a routine's calls counts otherwise than its calls, so that those calls call a function
    /// lowered as the expansion counts: a routine whose calls dcc64 expands (Expandable) with a body that names a value
    /// parameter of an interface, a Variant, a long or a byte string, a record whose release runs code (BorrowedType), or a
    /// managed record an anonymous method captures (CapturedByAnonymous), which the expansion holds, copies or passes otherwise
    /// (LowerBody, ExpandedBorrows, ExpansionByReference); any generic one, whose type parameters may be given those.
    /// </summary>
    bool Expansion(RoutineSymbol declared)
    {
        if (expansions.TryGetValue(declared, out var known)) return known;
        bool result = Expandable(declared) && (declared.Implementation ?? declared.Declaration as RoutineDeclarationSyntax)?.Body is { } body
            && (IsGeneric(declared) || declared.BodyRoutine.Parameters.Any(parameter => parameter is { Modifier: ParameterModifier.Value, Type: { } type }
                && !IsOpenArray(type) && (IsInterfaceType(type) || IsVariant(type) || IsCountedText(type) || BorrowedType(type)
                    || IsManaged(type) && CapturedByAnonymous(body, parameter))
                && NamesParameter(body, parameter)));
        return expansions[declared] = result;
    }

    /// <summary>
    /// Whether the calls of a routine that dcc64 37.0 expands (InlineExpanded) call a function lowered as the expansion counts
    /// (Expansion): its one function where dcc64 expands every call of it (ExpandedEverywhere), else its expanded copy
    /// (ExpansionOf), for generic routines, generic types' methods, old-style objects' methods and nested routines too
    /// (TO-DO-PAS "Native Pascal: A Generic or Nested Inline Routine's Called Copy, as dcc64"); a routine of a unit given as a
    /// .nlib, where its view records a copy (UnitInline.Copied).
    /// </summary>
    bool Expands(RoutineSymbol routine)
    {
        var declared = routine.Original as RoutineSymbol ?? routine;
        if (FromView(declared)) return LibraryInline(declared) is { Copied: true };
        return Expansion(declared);
    }

    /// <summary>Whether a routine has an expanded copy beside its function (Expands, ExpansionOf): not one whose every call dcc64 expands.</summary>
    bool HasExpandedCopy(RoutineSymbol routine) => Expands(routine) && !ExpandedEverywhere(routine);

    /// <summary>The routine (its definition) whose expanded copy (ExpansionOf) LowerFunction lowers now; null while it lowers another function.</summary>
    RoutineSymbol? loweringExpansion;

    /// <summary>
    /// Whether the function lowered for a routine is lowered as dcc64 37.0's expansion counts: its one function where dcc64
    /// expands every call of it (ExpandedEverywhere), its expanded copy while LowerFunction lowers it (loweringExpansion).
    /// </summary>
    bool ExpandedHere(RoutineSymbol routine)
    {
        var declared = routine.Original as RoutineSymbol ?? routine;
        return ExpandedEverywhere(declared) || loweringExpansion == declared;
    }

    /// <summary>The expanded copies' names, by routine (ExpansionOf).</summary>
    readonly Dictionary<RoutineSymbol, string> expansionNames = [];

    /// <summary>
    /// A routine's expanded copy (HasExpandedCopy), lowered later if it is not yet: its function's name and $inline
    /// (Routine$inline), lowered as dcc64 37.0's expansion counts (loweringExpansion); a unit's given as a .nlib, from its code.
    /// </summary>
    string ExpansionOf(RoutineSymbol routine)
    {
        // A method's call: a use of its type, which runs the type's class constructor (Lowerer.ClassConstructors.cs), as FunctionOf.
        if (definingClasses == 0 && routine.Container is TypeSymbol methodType && !IsClassSpecial(routine)) UseType(methodType);
        // A generic routine's instance named in an instance's body, made there (Lowerer.ClassConstructors.cs' MadeInBody).
        if (routine.TypeArguments.Count > 0) MadeInBody(routine);
        if (expansionNames.TryGetValue(routine, out var name)) return name;
        name = ModuleName(routine, "$inline");
        expansionNames[routine] = name;
        if (FromLibrary(routine) && !IsInstance(routine)) LibraryFunction(routine, name);
        else pending.Enqueue((routine, true));
        return name;
    }

    /// <summary>
    /// Whether a call is one dcc64 37.0 expands (InlineExpanded): an invocation of a routine with its parentheses (F(X),
    /// O.M(X), inherited M(X)), as InlineCall finds its arguments' call.
    /// </summary>
    bool ExpandedInvocation(SyntaxNode at) =>
        at is InvocationExpressionSyntax call && SymbolOf(call.Expression) is RoutineSymbol routine && InlineExpanded(routine, call);

    /// <summary>
    /// The function a call of a routine calls: its expanded copy where dcc64 37.0 expands the call (ExpandedInvocation,
    /// HasExpandedCopy), whose arguments the call gives as the expansion takes them (ExpandedArgument, ExpandedCopy); else its
    /// function, its one function lowered as the expansion counts where dcc64 expands every call of it.
    /// </summary>
    string CalledFunction(RoutineSymbol routine, SyntaxNode at) =>
        ExpandedInvocation(at) && HasExpandedCopy(routine) ? ExpansionOf(routine) : FunctionOf(routine);

    /// <summary>
    /// Whether an argument is given to a value parameter that the function its call calls takes by reference as dcc64 37.0's
    /// expansion takes it (ExpansionByReference): the argument of a call dcc64 expands (InlineCall), whose function is the
    /// routine's expanded copy or its one function lowered so (CalledFunction).
    /// </summary>
    bool ExpandedArgument(ParameterSymbol parameter, ExpressionSyntax argument) => InlineCall(argument) is not null && ExpansionByReference(parameter);

    /// <summary>The names of the methods of the interfaces the compilation names, their ancestors' too (ImplementsInterface).</summary>
    HashSet<string>? interfaceMethodNames;

    /// <summary>
    /// Whether a class's method may implement an interface's method, which a call through the interface calls, not
    /// expanded: an instance method of the name of a method of an interface the compilation names (a class may implement
    /// one by an inherited method of its name, or name it in a resolution clause, a name of its own then).
    /// </summary>
    bool ImplementsInterface(RoutineSymbol routine)
    {
        if (routine.Container is not TypeSymbol owner || TypeRelations.Root(owner).TypeKind != TypeKind.Class || routine.IsClassMethod || routine.IsStatic)
            return false;
        if (interfaceMethodNames is null)
        {
            interfaceMethodNames = new(StringComparer.OrdinalIgnoreCase);
            foreach (var symbol in compilation.References.Values.ToArray())
                if (symbol is TypeSymbol type && TypeRelations.Root(type) is { TypeKind: TypeKind.Interface } listed)
                    for (TypeSymbol? current = listed; current is not null; current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
                        foreach (var member in current.Members?.Symbols ?? [])
                            if (member is RoutineSymbol method) interfaceMethodNames.Add(method.Name);
        }
        return interfaceMethodNames.Contains(routine.Name);
    }

    /// <summary>The parameters of inline routines' bodies by whether the body may write them (WritesParameter), each looked for once.</summary>
    readonly Dictionary<ParameterSymbol, bool> writtenParameters = [];

    /// <summary>The body's parameters of the functions lowered that are the caller's hidden local (ExpandedByReference).</summary>
    readonly HashSet<ParameterSymbol> expandedReferences = [];

    /// <summary>
    /// A parameter that is the caller's hidden local (ExpandedByReference), read by its routine for a const parameter of
    /// another: read through its address, which the platform borrows, as dcc64 37.0's expansion reads its local, where the
    /// platform would hold a parameter taken by reference for the call; null for another argument.
    /// </summary>
    Expr? ExpandedLocalRead(ExpressionSyntax argument, Expr lowered) =>
        lowered is ParamRef && SymbolAt(argument) is ParameterSymbol own && expandedReferences.Contains(own)
            ? new Deref(new H.AddressOf(lowered)) { Span = lowered.Span } : null;

    /// <summary>
    /// Whether a value parameter is passed by reference by the function lowered now as dcc64 37.0's expansion takes it
    /// (ExpansionByReference): its routine's one function where dcc64 expands every call of it, or its expanded copy, where
    /// that is the function lowered (ExpandedHere); a call of the copy asks ExpandedArgument.
    /// </summary>
    bool ExpandedByReference(ParameterSymbol parameter) =>
        ExpansionByReference(parameter) && parameter.Container is RoutineSymbol routine && ExpandedHere(routine);

    /// <summary>
    /// Whether a value parameter is passed by reference as dcc64 37.0's expansion takes it, the caller's hidden local the
    /// routine writes (ExpandedReference), by the function that the expanded calls call (Expands): a parameter of an
    /// interface, a variant, a string (a byte string too) or a record whose release runs code that is no managed record's
    /// (BorrowedType), of a procedure or a function (no operator), that its body may write (WritesParameter); not one
    /// declared [Ref], the caller's variable; of a unit's routine given as a .nlib, where its view records it so
    /// (UnitInlineParameter.ByReference). dcc64 copies a place given to such a parameter, and takes a value made for the call
    /// (a call's result, a conversion) as the parameter itself, which the routine then writes, released when the statement ends.
    /// </summary>
    bool ExpansionByReference(ParameterSymbol parameter)
    {
        if (parameter.Modifier != ParameterModifier.Value || parameter.Type is not { } declaredType || parameter.Container is not RoutineSymbol routine
            || IsRefParameter(parameter))
            return false;
        var declared = routine.Original as RoutineSymbol ?? routine;
        int index = routine.Parameters.IndexOf(parameter);
        if (FromView(declared))
            return index >= 0 && LibraryInline(declared) is { Copied: true } inline && index < inline.Parameters.Length && inline.Parameters[index].ByReference;
        var type = Substitute(declaredType) ?? declaredType;
        if (!(IsInterfaceType(type) || IsVariant(type) || BorrowedType(type) || TextOf(type) is Text.Unicode or Text.Bytes)) return false;
        var parameters = declared.BodyRoutine.Parameters;
        if (declared.RoutineKind is not (RoutineKind.Procedure or RoutineKind.Function) || index < 0 || index >= parameters.Count
            || !Expands(declared) || (declared.Implementation ?? declared.Declaration as RoutineDeclarationSyntax)?.Body is not { } body)
            return false;
        var bodyParameter = parameters[index];
        if (CapturedByAnonymous(body, bodyParameter)) return false;
        if (!writtenParameters.TryGetValue(bodyParameter, out var written))
            writtenParameters[bodyParameter] = written = WritesParameter(body, bodyParameter);
        return written;
    }

    /// <summary>
    /// The argument of a value parameter passed as the caller's hidden local (ExpandedByReference), released when the
    /// statement ends, as dcc64 37.0's expansion takes it: a call's result or a value converted to a variant kept in its own
    /// (Lowerer.DiscardedResults.cs' KeptResult, KeptVariant); a place copied into one, and any other value kept in one.
    /// </summary>
    Expr ExpandedReference(ParameterSymbol parameter, ExpressionSyntax argument)
    {
        var type = Substitute(parameter.Type) ?? parameter.Type!;
        var lowered = KeptVariant(LowerAssigned(argument, type), type, argument);
        if (AsKeptResult(lowered) is not null) return lowered;
        if (current.Results is not { } results) return ReferenceTo(lowered, Lower(type, argument));
        var kept = Temporary("result", Lower(type, argument));
        keptResults.Add(kept);
        results.Add((kept, type));
        current.InlineTemporaries?.Add((kept, type));
        return KeepResult(kept, lowered, argument);
    }

    /// <summary>
    /// Whether a routine's name is the routine called with parentheses (F(X), O.M(X), inherited M(X), TG&lt;Integer&gt;.M(X))
    /// where dcc64 37.0 expands the call.
    /// </summary>
    bool IsExpandedCall(SyntaxNode name, RoutineSymbol routine)
    {
        SyntaxNode called = name.Parent switch
        {
            MemberAccessExpressionSyntax member when member.Name == name => member,
            InheritedExpressionSyntax inherited when inherited.Name == name => inherited,
            _ => name,
        };
        return called.Parent is InvocationExpressionSyntax call && call.Expression == called && InlineExpanded(routine, call);
    }

    /// <summary>
    /// Whether the function that an inline routine's expanded calls call (Expands) reads a value parameter of it in place, the
    /// routine neither copying it nor finalizing it: a variant, or a record whose release runs code that is no managed record's
    /// nor an old-style object's (BorrowedType), that it names and never writes (WritesParameter) and no anonymous method in it
    /// captures (CapturedByAnonymous, whose frame copies it once; of a unit's routine given as a .nlib, as its view records it,
    /// UnitInlineParameter), whose argument the call copies where it is a place (ExpandedCopy), as dcc64 37.0's expansion takes
    /// it. The function itself, where it is the one lowered (ExpandedHere), copies none.
    /// </summary>
    bool ExpandedBorrows(RoutineSymbol routine, int index)
    {
        var declared = routine.Original as RoutineSymbol ?? routine;
        if (FromView(declared))
            return index < routine.Parameters.Count && routine.Parameters[index] is { Modifier: ParameterModifier.Value } given && BorrowedType(given.Type)
                && LibraryInline(declared) is { Copied: true } inline && index < inline.Parameters.Length && inline.Parameters[index] is { Named: true, Written: false };
        var parameters = declared.BodyRoutine.Parameters;
        var givenType = index < routine.Parameters.Count ? Substitute(routine.Parameters[index].Type) ?? routine.Parameters[index].Type : null;
        return index < parameters.Count && parameters[index] is { Modifier: ParameterModifier.Value } parameter && BorrowedType(givenType)
            && Expands(declared) && (declared.Implementation ?? declared.Declaration as RoutineDeclarationSyntax)?.Body is { } body
            && NamesParameter(body, parameter) && !WritesParameter(body, parameter) && !CapturedByAnonymous(body, parameter);
    }

    /// <summary>A variant, or a record whose release runs code, no managed record nor old-style object (ExpandedBorrows).</summary>
    bool BorrowedType(TypeSymbol? type) => IsVariant(type)
        || type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Record, IsObject: false } && !IsManaged(type) && ReleaseRunsCode(type);

    /// <summary>
    /// A variant place given to a variant value parameter that an expanded inline routine reads in place (ExpandedBorrows), or
    /// a record's place of the parameter's type for a non-generic inline routine (dcc64 37.0's expansion of a generic routine
    /// or a generic type's method reads a record place without copying it): copied into a hidden local, released when the
    /// statement ends, as dcc64 37.0's expansion copies it; any other argument as it was lowered (a variant made for the call,
    /// a call's result, is the parameter itself, Lowerer.DiscardedResults.cs' KeptVariant and KeptResult).
    /// </summary>
    Expr ExpandedCopy(ParameterSymbol parameter, ExpressionSyntax argument, Expr lowered)
    {
        if (current.Results is not { } results || current.InlineTemporaries is not { } inline || parameter.Modifier != ParameterModifier.Value
            || !BorrowedType(parameter.Type) || TypeOf(argument) is not { } given
            || !(IsVariant(parameter.Type) ? IsVariant(given) : given == parameter.Type || TypeRelations.SameType(parameter.Type, given))
            || !IsPlace(argument) || InlineCall(argument) is not var (routine, index) || !ExpandedBorrows(routine, index)
            || !IsVariant(parameter.Type) && IsGeneric(routine.Original as RoutineSymbol ?? routine))
            return lowered;
        var type = parameter.Type!;
        var kept = Temporary("result", Lower(type, argument));
        keptResults.Add(kept);
        results.Add((kept, type));
        inline.Add((kept, type));
        return KeepResult(kept, lowered, argument);
    }

    /// <summary>
    /// Whether a routine's body declares an anonymous method that captures a parameter (directly, through an absolute overlay,
    /// or through a with statement's target): dcc64 37.0's expansion copies such a parameter into the anonymous method's frame
    /// once, without holding or copying it for the routine itself or taking it by reference when written.
    /// </summary>
    bool CapturedByAnonymous(SyntaxNode body, ParameterSymbol parameter)
    {
        foreach (var anonymous in body.DescendantNodes<AnonymousMethodExpressionSyntax>())
            foreach (var name in anonymous.Block.DescendantNodes<IdentifierNameSyntax>())
            {
                if (compilation.GetWith(name) is { } target && !Inside(target, anonymous.Block)
                    && WithoutParentheses(target) is IdentifierNameSyntax withName && Matches(withName))
                    return true;
                if (name.FirstAncestorOrSelf<ParameterSyntax>() is null && Matches(name) && !FoldedAway(name))
                    return true;
            }
        return false;

        bool Matches(IdentifierNameSyntax name) =>
            ReferenceEquals(Storage(SymbolAt(name)), parameter) || ReferenceEquals(Storage(compilation.GetSymbol(name)), parameter);
    }

    /// <summary>
    /// Whether a routine's syntax may write a parameter: names it other than to read its value (ReadsInPlace), as an
    /// assignment's target or a part of one, its address, an argument of a var, out or untyped parameter, of a System
    /// routine, a with or a for statement's; not where the name is folded away, read by no code (SizeOf(A); Lowerer.
    /// InterfaceParameters.cs' FoldedAway).
    /// </summary>
    bool WritesParameter(SyntaxNode body, ParameterSymbol parameter)
    {
        foreach (var name in body.DescendantNodes<IdentifierNameSyntax>())
            if (name.FirstAncestorOrSelf<ParameterSyntax>() is null && (ReferenceEquals(SymbolAt(name), parameter)
                || ReferenceEquals(compilation.GetSymbol(name), parameter)) && !ReadsInPlace(name) && !FoldedAway(name))
                return true;
        return false;
    }

    /// <summary>
    /// Whether an expression's value is only read where it is: an operand, a typecast's or a member's or an element's that is,
    /// an assignment's value, a condition, a value or const argument of a routine with parameters, an index.
    /// </summary>
    bool ReadsInPlace(ExpressionSyntax expression) => expression.Parent switch
    {
        ParenthesizedExpressionSyntax parenthesized => ReadsInPlace(parenthesized),
        ConditionalExpressionSyntax conditional => ReadsInPlace(conditional),
        BinaryExpressionSyntax or UnaryExpressionSyntax => true,
        MemberAccessExpressionSyntax member => member.Expression == expression && ReadsInPlace(member),
        IndexExpressionSyntax element => element.Expression == expression && ReadsInPlace(element),
        AssignmentStatementSyntax assignment => assignment.Value == expression,
        IfStatementSyntax or WhileStatementSyntax or RepeatStatementSyntax or CaseStatementSyntax => true,
        ArgumentSyntax argument => argument.Expression == expression && ArgumentReads(argument),
        // An index of an element (A[V]), in the element's list of indexes.
        _ => expression.Parent?.Parent is IndexExpressionSyntax,
    };

    /// <summary>
    /// Whether an argument is only read: a typecast's that is (ReadsInPlace), a System routine's that reads its arguments
    /// (Write, Length, Copy, Round and the like), a routine's value or const parameter's.
    /// </summary>
    bool ArgumentReads(ArgumentSyntax argument)
    {
        if (argument.Parent?.Parent is not ArgumentListSyntax list) return false;
        switch (list.Parent)
        {
            case InvocationExpressionSyntax call when SymbolOf(call.Expression) is TypeSymbol:
                return ReadsInPlace(call);
            case InvocationExpressionSyntax call when SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: not Intrinsic.None } system:
                return system.Intrinsic is Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Length or Intrinsic.Copy or Intrinsic.Pos
                    or Intrinsic.Concat or Intrinsic.Ord or Intrinsic.Chr or Intrinsic.Odd or Intrinsic.Abs or Intrinsic.Sqr or Intrinsic.Sqrt
                    or Intrinsic.Trunc or Intrinsic.Round or Intrinsic.Int or Intrinsic.Frac or Intrinsic.Exp or Intrinsic.Ln or Intrinsic.Sin
                    or Intrinsic.Cos or Intrinsic.ArcTan or Intrinsic.Succ or Intrinsic.Pred or Intrinsic.UpCase or Intrinsic.Exit;
            case InvocationExpressionSyntax call when SymbolOf(call.Expression) is RoutineSymbol routine:
                for (int i = 0; i < list.Arguments.Count && i < routine.Parameters.Count; i++)
                    if (list.Arguments[i] == argument)
                        return routine.Parameters[i] is { Type: not null, Modifier: ParameterModifier.Value or ParameterModifier.Const };
                return false;
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether an inline routine's body names its parameter of an index (NamesParameter): from its body, or, for a unit's
    /// routine given as a .nlib, as its view records it (UnitInlineParameter.Named); null where neither tells.
    /// </summary>
    bool? InlineNames(RoutineSymbol declared, int index)
    {
        if (FromView(declared)) return LibraryInline(declared) is { } inline && index < inline.Parameters.Length ? inline.Parameters[index].Named : null;
        var parameters = declared.BodyRoutine.Parameters;
        return (declared.Implementation ?? declared.Declaration as RoutineDeclarationSyntax)?.Body is { } body && index < parameters.Count
            ? NamesParameter(body, parameters[index]) : null;
    }

    /// <summary>
    /// Whether a routine is a unit's given as a .nlib whose body its client does not see: not a generic one, whose body the
    /// unit's view keeps for the client to instantiate (UnitLibrary.GenericView).
    /// </summary>
    static bool FromView(RoutineSymbol declared) => FromLibrary(declared) && !IsGeneric(declared);

    /// <summary>
    /// A routine of a unit given as a .nlib whose calls dcc64 37.0 expands, as the unit's view records it (UnitLibrary.Inlines,
    /// by InlineKey); null where it records none.
    /// </summary>
    UnitInline? LibraryInline(RoutineSymbol declared) =>
        declared.Unit?.Library is { } library && library.Inlines.TryGetValue(InlineKey(declared), out var inline) ? inline : null;

    /// <summary>
    /// How a unit's view records an inline routine (UnitLibrary.Inlines): its path in its unit, and its place among the routines
    /// of its name where it is not the first ($2 and on), as ModuleName names its function.
    /// </summary>
    static string InlineKey(RoutineSymbol routine) => PathOf(routine) + (OverloadIndex(routine) is > 1 and var index ? "$" + index : "");

    /// <summary>The inline routines of a unit lowered for its .nlib, by InlineKey, which its view records (UnitInlineOf).</summary>
    readonly Dictionary<string, UnitInline> unitInlines = new(StringComparer.Ordinal);

    /// <summary>
    /// In a unit lowered for its .nlib, a routine that its clients may call (LowerUnitTable, LowerUnitType) whose calls dcc64
    /// 37.0 expands (Expandable), no generic one, whose body a client instantiates from the view: recorded for the view
    /// (unitInlines), whether the unit holds its expanded copy (HasExpandedCopy) and, for each parameter, whether its body
    /// names it, writes it, and the copy takes it by reference, so that a client's calls count as dcc64's expansion of them
    /// (TO-DO-PAS "Native Pascal: A Unit's Inline Routines Counted as dcc64's Expansion From Its .nlib"); its copy lowered. The
    /// copy's name, which the unit exports; null where it has none.
    /// </summary>
    string? UnitInlineOf(RoutineSymbol routine)
    {
        if (!unitMode || IsGeneric(routine) || !Expandable(routine) || (routine.Implementation ?? routine.Declaration as RoutineDeclarationSyntax)?.Body is not { } body)
            return null;
        bool copied = HasExpandedCopy(routine);
        var parameters = ImmutableArray.CreateBuilder<UnitInlineParameter>();
        for (int i = 0; i < routine.Parameters.Count; i++)
        {
            var own = i < routine.BodyRoutine.Parameters.Count ? routine.BodyRoutine.Parameters[i] : routine.Parameters[i];
            parameters.Add(new UnitInlineParameter(NamesParameter(body, own), WritesParameter(body, own) || CapturedByAnonymous(body, own), copied && ExpansionByReference(routine.Parameters[i])));
        }
        unitInlines[InlineKey(routine)] = new UnitInline(copied, parameters.ToImmutable());
        return copied ? ExpansionOf(routine) : null;
    }
}
