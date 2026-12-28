// Old-style object types (TO-DO-PAS "Native Pascal: Old-Style object Types"; the frontend's implementation.md, "Old-Style
// object Types"): an object type is a record (TypeKind.Record, IsObject) whose BaseType is its ancestor, an object type
// too, whose fields it has first and whose members it finds after its own; its values are copied as a record's, and a
// descendant's value is assigned and passed to an ancestor's variable and parameters (TypeRelations.IsObjectDescendant).
// What dcc64 37.0 refuses of them: an ancestor that is no object type (E2019), a published section (E2184), a method named
// through an object type outside the methods of that type and its descendants (TObj.M, E2075), a constructor called on
// Self in a method (E2382), New's and Dispose's second argument that is no constructor's or destructor's call (E2079,
// E2080), TypeOf of an object type without a table of virtual methods (E2082) or of another type's value (E2019); and of
// declarations (TO-DO-PAS "Native Pascal: Object Type Declarations dcc64 Refuses"): type parameters (E2508), an object type
// without members and end (E2029), a directive dcc64 does not take in an object type's method, never or in its place among
// the others (E2169), a virtual method of an ancestor declared again otherwise (E2037), message, static, abstract and final
// where the method does not take them (E2138, E2376, E2167, E2351), a class operator (the parser's E2123), a record
// helper or a class helper for an object type (E2474, E2021; CheckHelperType, with the other types a helper cannot
// extend); the index after virtual, which dcc64 takes (virtual 5), an integer constant (E2010, E2026); a message method,
// which is virtual, and the second constant after its message (message 5; 6;), one as that index (TO-DO-PAS "Native
// Pascal: An Object Message Method's Second Constant").
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

internal sealed partial class Binder
{
    /// <summary>
    /// An object type's parts: its ancestor, an object type (E2019 for any other type, as dcc64 37.0 reports it), whose fields
    /// it has first; then its own members, public where no section names their visibility. An ancestor declared sealed, or
    /// descending from one, is E2353 at the token after the heritage, the type its descendant all the same, as dcc64 reports
    /// it (TO-DO-PAS "Native Pascal: object abstract and object sealed"); abstract changes nothing.
    /// </summary>
    void FillObjectType(TypeSymbol type, ClassTypeSyntax syntax, Scope scope)
    {
        type.IsObject = true;
        if (syntax.Heritage is { Types.Count: > 0 } heritage)
        {
            var ancestor = ResolveHeritageType(heritage.Types[0], scope);
            if (TypeRelations.Root(ancestor) is { IsObject: true } root && root != type)
            {
                if (IsSealedLine(root)) Reading(heritage, () => Report(heritage.Types[0], (s, t) => BindingErrors.SealedAncestor(s, t, root.Name)));
                type.BaseType = root;
                type.Fields.AddRange(root.Fields);
            }
            // The type named as its own ancestor is E2086 there, as dcc64 37.0 reports it, and bound without an ancestor.
            else if (TypeRelations.Root(ancestor) == type) Report(heritage.Types[0], (s, t) => BindingErrors.TypeNotCompletelyDefined(s, t, type.Name));
            else if (ancestor.TypeKind != TypeKind.Error) Report(heritage.Types[0], BindingErrors.ObjectTypeRequired);
        }
        BindMembers(syntax.Members, type, scope, Visibility.Public);
    }

    /// <summary>
    /// Whether an object type or a class, or one of its ancestors, is sealed (TypeSymbol.IsSealed: object sealed, class
    /// sealed, a C# class whose declarations say so, which its view declares class sealed), which a type derived from it is
    /// E2353 for (FillObjectType, BindHeritage). A C# class's line ends at it: its declarations say whether another module may
    /// derive from it, its library's classes derived from a sealed one too (the core's XText from XNode; TO-DO-PAS "Native
    /// Pascal: The Real Core's Declarations the View Leaves Out Silently").
    /// </summary>
    static bool IsSealedLine(TypeSymbol type)
    {
        for (TypeSymbol? current = type; current is not null; current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
        {
            if (current.IsSealed) return true;
            if (current.Unit?.View is not null) return false;
        }
        return false;
    }

    /// <summary>
    /// The error of a call of an object type's method that dcc64 37.0 refuses, null for any other: E2075 for a method named
    /// through an object type (TObj.M, a constructor, a virtual or a class method too) outside the methods of that type and
    /// its descendants, where it is a call on Self of that type's method (Lowerer.Objects.cs); E2382 for a constructor called
    /// on Self in a method, by its bare name or as Self.Init (not by a with statement's object, nor through its type). A
    /// class's or a record's constructor's, ConstructorOnSelfError.
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? ObjectCallError(ExpressionSyntax callee, RoutineSymbol chosen, Scope? scope)
    {
        if (chosen.Container is not TypeSymbol { IsObject: true }) return ConstructorOnSelfError(callee, chosen);
        if (ObjectTypeNaming(callee) is { } named)
            return EnclosingMethodType() is { } inside && TypeRelations.DescendsFrom(TypeRelations.Root(inside), named) ? null : BindingErrors.ObjectMethodThroughType;
        if (chosen.RoutineKind != RoutineKind.Constructor || scope is null) return null;
        var inner = WithoutParentheses(callee);
        if (inner is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax self }
            && compilation.GetSymbol(self) is VariableSymbol { VariableKind: VariableKind.Self })
            return BindingErrors.ConstructorOnInstance;
        if (inner is not IdentifierNameSyntax name) return null;
        for (Scope? current = scope; current is not null; current = current.Parent)
            if (current is MemberScope member && Members.Find(member.Type, name.Identifier.ValueText) is not null)
                return member.With is null ? BindingErrors.ConstructorOnInstance : null;
        return null;
    }

    /// <summary>
    /// dcc64 37.0's E2382 for a class's or a record's constructor called on Self where Self is an object or a record: named
    /// bare (Create;, Create('re');, Result := Create), as Self.Create, or in a with statement on Self, in an instance method,
    /// a destructor, a static class method or a routine nested in a constructor; not in a constructor itself, nor where Self
    /// is a class reference (a class method, a routine nested in one), nor on another object (O.Create), nor by inherited, as
    /// its probes show (TO-DO-PAS "Native Pascal: A Constructor Named Bare in a Class Method"). Null for any other call.
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? ConstructorOnSelfError(ExpressionSyntax callee, RoutineSymbol chosen)
    {
        if (chosen.RoutineKind != RoutineKind.Constructor || chosen.IsClassMethod || chosen.Container is not TypeSymbol) return null;
        bool onSelf = WithoutParentheses(callee) switch
        {
            IdentifierNameSyntax name => compilation.GetWith(name) is not { } with || IsSelf(with),
            MemberAccessExpressionSyntax { Expression: var through } => IsSelf(through),
            _ => false,
        };
        if (!onSelf || routineBeingBound is not { } routine || routine is { RoutineKind: RoutineKind.Constructor, Container: TypeSymbol }) return null;
        for (RoutineSymbol? current = routine; current is not null; current = current.Container as RoutineSymbol)
            if (current.Container is TypeSymbol owner)
            {
                // static is its declaration's, which the implementation's heading does not repeat.
                bool isStatic = current.IsStatic || owner.Members?.Find(current.Name)?.OfType<RoutineSymbol>()
                    .FirstOrDefault(declared => declared.BodyRoutine == current) is { IsStatic: true };
                return current.IsClassMethod && !isStatic ? null : BindingErrors.ConstructorOnInstance;
            }
        return null;
    }

    /// <summary>Whether an expression is a method's Self.</summary>
    bool IsSelf(ExpressionSyntax expression) =>
        WithoutParentheses(expression) is IdentifierNameSyntax self && compilation.GetSymbol(self) is VariableSymbol { VariableKind: VariableKind.Self };

    /// <summary>
    /// New(P, Init(…)), New(PT, Init(…)) and Dispose(P, Done) of a pointer to an object type (Delphi's extended syntax): the
    /// second argument a call of the type's constructor or destructor (E2079, E2080 for anything else, as dcc64 37.0 reports
    /// them), bound among the type's members as a with statement's of P^; New of a pointer type a function whose value is the
    /// new pointer (Lowerer.Objects.cs). A name the type has no member of is E2601 or E2602 at it, as dcc64 reports it, after
    /// which it reads on, of a bare name (New(PO, Missing)), else as after until, the rest of the block skipped (New(PO,
    /// Missing(1)): an error of no expectation forced at it, the second parse's NewOrDisposeSecond); of a pointer to a record
    /// type, New's alike, the record's constructor called on P^ (New(PR, Create(1)), New(PR, Create) E2035, a member that is
    /// no constructor E2079, New(PR, X); TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument",
    /// its probes); a first argument in error the skip alone (New(Missing, I); TO-DO-PAS "Native Pascal: Str's E2066 and New's
    /// or Dispose's Second Argument, as dcc64", its probes). Null where the second argument starts with no name, where the
    /// first is no pointer to an object type, nor for New to a record type, the call then bound as any System routine's
    /// (NewOrDisposeSecond).
    /// </summary>
    ExpressionInfo? BindObjectNewOrDispose(InvocationExpressionSyntax invocation, Intrinsic intrinsic, Scope scope)
    {
        var first = invocation.Arguments.Arguments[0].Expression;
        var second = invocation.Arguments.Arguments[1].Expression;
        if (second.FirstToken() is not { Kind: SyntaxKind.IdentifierToken, IsMissing: false } secondName) return null;
        var pointer = BindExpression(first, scope);
        if (pointer.IsError)
        {
            compilation.ForceError(secondName, "");
            return Failed;
        }
        if (pointer.Type is not { } pointerType || TypeRelations.Root(pointerType) is not { TypeKind: TypeKind.Pointer, ElementType: { } element }
            || TypeRelations.Root(element) is not { TypeKind: TypeKind.Record } pointed || !pointed.IsObject && intrinsic != Intrinsic.New)
            return null;
        // New(PR; then a statement starting with a name (NewBeforeStatement): E2035 at the semicolon taken as the comma,
        // counting two errors toward dcc64 37.0's limit.
        if (TakenSeparator(invocation.Arguments.Arguments.GetSeparator(0)) is { } taken)
        {
            var notEnough = BindingErrors.NotEnoughParameters(taken.Source, taken.Span);
            moreErrors[(notEnough.Source, notEnough.Span.Start, notEnough.Id)] = 1;
            Report(notEnough);
        }
        if (LeadingName(second) is { } leading && Members.Find(pointed, leading.Identifier.ValueText) is not { Count: > 0 })
        {
            var name = leading.Identifier;
            if (WithoutParentheses(second) is IdentifierNameSyntax || !compilation.ForceError(name, ""))
                Report(BadNewOrDisposeName(intrinsic, pointed, name.Source, name.Span, name.ValueText));
            return Failed;
        }
        var info = BindExpression(second, new MemberScope(pointed, scope) { With = first });
        if (info.IsError) return Failed;
        // A bare name (Done): its call without arguments.
        if (WithoutParentheses(second) is not InvocationExpressionSyntax && info.Candidates is { } candidates && CalleeName(WithoutParentheses(second)) is { } bare)
            ResolveCall(candidates, [], bare.Token, bare.Node);
        var wanted = intrinsic == Intrinsic.New ? RoutineKind.Constructor : RoutineKind.Destructor;
        if (CalledRoutine(second) is not { } called || called.RoutineKind != wanted)
        {
            Report(second, intrinsic == Intrinsic.New ? BindingErrors.NewNeedsConstructor : BindingErrors.DisposeNeedsDestructor);
            return Failed;
        }
        return pointer.IsType ? ExpressionInfo.OfValue(pointerType) : ExpressionInfo.OfValue(null);
    }

    /// <summary>The name an expression starts with: X of X, X(1), X.Y, X[0], X^ and (X); null for any other.</summary>
    static IdentifierNameSyntax? LeadingName(ExpressionSyntax expression) => expression switch
    {
        IdentifierNameSyntax name => name,
        InvocationExpressionSyntax call => LeadingName(call.Expression),
        MemberAccessExpressionSyntax access => LeadingName(access.Expression),
        IndexExpressionSyntax index => LeadingName(index.Expression),
        DereferenceExpressionSyntax dereference => LeadingName(dereference.Expression),
        ParenthesizedExpressionSyntax parenthesized => LeadingName(parenthesized.Expression),
        _ => null,
    };

    /// <summary>
    /// New's or Dispose's second argument where it calls no constructor or destructor of the record or object type the
    /// pointer points to (BindObjectNewOrDispose), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Str's E2066 and New's
    /// or Dispose's Second Argument, as dcc64", its probes), checked in turn: a first argument in error, its error alone; one
    /// that is no pointer E2008 (New(I, I)); a second argument that starts with no name E2029 "Identifier expected", for
    /// Dispose "')' expected", at it (New(P, 1), Dispose(P, nil)); a pointer to no record or object type E2467, for Dispose
    /// to no object type E2019, at the second argument (New(P, I) of a PInteger P); a third argument E2029 "')' expected" at
    /// the comma before it (New(PO, Init, 1)). After each, dcc64 reads on as after until, the rest of the block skipped: an
    /// error forced at the second argument or at that comma (ForceError; the parser's ForcedAfterComma), E2029 the parser's,
    /// the others of no expectation, their diagnostics the binder's in the second parse (BadNewOrDispose), where the call is
    /// New(P with its arguments up to the comma. Null where the call is none of these.
    /// </summary>
    ExpressionInfo? NewOrDisposeSecond(Intrinsic intrinsic, InvocationExpressionSyntax call, List<Argument> arguments)
    {
        if (arguments.Count == 0) return null;
        var first = arguments[0].Info;
        // New's second argument at begin, if or end after a pointer: "Identifier expected" there, the statements read on from
        // it (ParseOptions.StatementAfterComma), as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: New(P; and WriteLn(X; Read
        // as dcc64 Reads Them", its probes: New(P, begin, New(PR, if ... then, New(P, then end), counting three errors toward
        // dcc64's limit (E2226 at the 34th of many routines' New(P, begin end;).
        if (intrinsic == Intrinsic.New && call.Arguments.Arguments is { Count: > 1 } withSecond && !first.IsError && PointedBy(first, orUntyped: true) is not null
            && TokensAfter(withSecond[0], 2) is [{ Kind: SyntaxKind.CommaToken }, { Kind: SyntaxKind.BeginKeyword or SyntaxKind.IfKeyword or SyntaxKind.EndKeyword } word])
        {
            compilation.ForceError(word, ParseOptions.StatementAfterComma);
            moreAtSyntaxError[(word.Source, word.Position)] = 2;
            return Failed;
        }
        if (arguments.Count == 1)
        {
            // The second parse: the comma after the first argument and the token after it skipped, an error of no
            // expectation forced at that token.
            if (!call.Arguments.CloseParen.IsMissing || arguments[0].Syntax is not { Source: { } source } firstSyntax) return null;
            var text = source.Text;
            int comma = PositionAfter(firstSyntax);
            if (comma >= text.Length || text[comma] != ',') return null;
            int start = PositionAfter(source, comma + 1), end = start;
            if (compilation.ForcedExpectation(source, start) is not "") return null;
            while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
            ReleaseThrough(arguments, 0);
            BadNewOrDispose(intrinsic, first, firstSyntax, source, new TextSpan(start, Math.Max(end - start, 1)), text[start..end]);
            return Failed;
        }
        var listed = call.Arguments.Arguments;
        if (listed.Count < 2 || listed[1].Expression.FirstToken() is not { IsMissing: false } second) return null;
        var pointed = first.IsError ? null : PointedBy(first, orUntyped: true);
        if (pointed is not null && second.Kind != SyntaxKind.IdentifierToken)
        {
            string expected = intrinsic == Intrinsic.New ? "Identifier" : "')'";
            if (!compilation.ForceError(second, expected)) Report(second, (s, t) => AsterErrors.Expected(s, t, expected, DescribeToken(second)));
            return Failed;
        }
        if (intrinsic == Intrinsic.New ? pointed is { TypeKind: TypeKind.Record } : pointed is { IsObject: true })
        {
            if (arguments.Count == 2 || listed.SeparatorCount < 2) return null;
            var comma = listed.GetSeparator(1);
            if (!compilation.ForceError(comma, "')'")) Report(comma, (s, t) => AsterErrors.Expected(s, t, "')'", "','"));
            return Failed;
        }
        if (!compilation.ForceError(second, ""))
        {
            ReleaseThrough(arguments, 0);
            BadNewOrDispose(intrinsic, first, arguments[0].Syntax, second.Source, second.Span, second.ValueText);
        }
        return Failed;
    }

    /// <summary>
    /// New's one argument where it is neither a pointer's value nor a pointer type, as dcc64 37.0 reports it at the token after
    /// it, where its reading has got to (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument",
    /// its probes): E2064 for nil, E2008 for another value or type (New(I), New(1), New(P^), New(TR)), each read on after;
    /// an argument that dcc64 reads up to its first binary operator (New(I + 1)), E2008 there, E2035 where the value before
    /// it is a pointer (New(P + 1)), after which it reads none of the block (an error of no expectation forced at the
    /// operator, the parser's ForceSkip, the second parse's argument the value before it). A value in parentheses, which is
    /// no variable, E2064 too once dcc64 has read the call, at the token after it, after the E2008 of one that is no pointer's
    /// (New((P)) E2064, New((J)) and New((Foo)) E2008 and E2064; TO-DO-PAS "Native Pascal: System Routines' Errors After an
    /// Undeclared Name, as dcc64", its probes). Null where the argument is a pointer's variable or a pointer type, of no type
    /// or in error.
    /// </summary>
    ExpressionInfo? NewOfNoPointer(InvocationExpressionSyntax call, List<Argument> arguments)
    {
        var argument = arguments[0];
        if (argument.Syntax is BinaryExpressionSyntax operation)
        {
            while (operation.Left is BinaryExpressionSyntax left) operation = left;
            var op = operation.OperatorToken;
            if (op.IsMissing) return null;
            if (!compilation.ForceError(op, "")) Report(op, BindingErrors.IncompatibleTypesPlain);
            return Failed;
        }
        if (argument.Info is not { IsError: false, Type: { } type } info || call.Source is not { } source) return null;
        var root = TypeRelations.Root(type);
        if (root.TypeKind == TypeKind.TypeParameter) return null;
        int after = PositionAfter(argument.Syntax);
        bool atOperator = call.Arguments.CloseParen.IsMissing && compilation.ForcedExpectation(source, after) == "";
        bool parenthesized = !call.Arguments.CloseParen.IsMissing && argument.Syntax is ParenthesizedExpressionSyntax && !info.IsType;
        if (root.TypeKind == TypeKind.Pointer && !atOperator && !parenthesized) return null;
        if (!atOperator && call.Arguments.CloseParen.IsMissing) return null;
        ReleaseThrough(arguments, 0);
        if (root.TypeKind != TypeKind.Pointer || atOperator)
        {
            // nil's E2064 once dcc64 has read the call, at the token after it.
            bool nil = !atOperator && root.TypeKind == TypeKind.Nil && !info.IsType;
            if (nil) after = PositionAfter(call);
            var span = TokenSpanAt(source, after);
            var refused = atOperator && root.TypeKind == TypeKind.Pointer ? BindingErrors.NotEnoughParameters(source, span)
                : nil ? BindingErrors.LeftSideCannotBeAssigned(source, span) : BindingErrors.IncompatibleTypesPlain(source, span);
            Reading(new ReadingPosition(source, after), () => Report(refused));
            if (nil) return Failed;
        }
        if (parenthesized)
        {
            int end = PositionAfter(call);
            Reading(new ReadingPosition(source, end), () => Report(BindingErrors.LeftSideCannotBeAssigned(source, TokenSpanAt(source, end))));
        }
        return Failed;
    }

    /// <summary>
    /// New's one argument, the statement's call, before a semicolon, its parenthesis missing (New(P; then I := 1;), which
    /// dcc64 37.0 takes for the comma before the constructor's name, as its probes show (TO-DO-PAS "Native Pascal: New(P; and
    /// WriteLn(X; Read as dcc64 Reads Them"): E2035 at the semicolon after a pointer, E2008 after a value that is no pointer
    /// or of no type (New(I;, New( then a try statement), nothing after an argument in error (New(Gone;); then at the next
    /// statement's first token E2601 for a name the record type the pointer points to has no member of, E2467 for another
    /// name or an @, "Identifier expected" for any other token (begin, if, end); the statement after the semicolon then
    /// read as a statement, its errors left out within 10 columns of that error. An error forced at the semicolon (ParseOptions.
    /// ArgumentsEndQuietly), whose "')' expected" the parser then does not report, the errors the binder's in the second
    /// parse. Where the next statement starts with the name of a member of that record type (New(PR; then X := 1;, then
    /// Create(1);), dcc64 reads it as the second argument: the semicolon is taken as the comma (ParseOptions.SeparatorTaken),
    /// E2035 at it (BindObjectNewOrDispose), the argument bound as New's second (E2079 for no constructor), the parser's
    /// "')' expected" where it ends. Null where the call is none of these, or where it is New of one argument in the first
    /// parse, bound as before.
    /// </summary>
    ExpressionInfo? NewBeforeStatement(InvocationExpressionSyntax call, List<Argument> arguments)
    {
        if (!call.Arguments.CloseParen.IsMissing || call.Parent is not ExpressionStatementSyntax || arguments[0].Syntax.LastToken() is not { IsMissing: false }
            || TokensAfter(arguments[0].Syntax, 2) is not [{ Kind: SyntaxKind.SemicolonToken } semicolon, { IsMissing: false } next]
            || next.Kind == SyntaxKind.EndOfFileToken)
            return null;
        var first = arguments[0].Info;
        var pointed = first.IsError ? null : PointedBy(first);
        var forced = compilation.ForcedExpectation(semicolon.Source, semicolon.Position);
        if (forced is null)
        {
            bool second = pointed is { TypeKind: TypeKind.Record } && next.Kind == SyntaxKind.IdentifierToken;
            compilation.ForceError(semicolon, second ? ParseOptions.SeparatorTaken : ParseOptions.ArgumentsEndQuietly);
            return null;
        }
        if (forced != ParseOptions.ArgumentsEndQuietly) return null;
        ReleaseThrough(arguments, 0);
        // Each counting more than one error toward dcc64 37.0's limit (E2226; its probes, New(P; then I := 1; in each of many
        // routines: E2226 at the 21st's E2035; New(I; at the 17th's E2467, New(PR; at the 17th's E2601): E2035 two, E2008
        // three, E2467 and "Identifier expected" three, as after a bare New, E2601 four.
        if (!first.IsError)
        {
            bool pointer = PointedBy(first, orUntyped: true) is not null;
            Report(semicolon, (s, t) =>
            {
                var refused = pointer ? BindingErrors.NotEnoughParameters(s, t) : BindingErrors.IncompatibleTypesPlain(s, t);
                moreErrors[(s, t.Start, refused.Id)] = pointer ? 1 : 2;
                return refused;
            });
        }
        Report(next, (s, t) =>
        {
            var wanted = next.Kind is SyntaxKind.IdentifierToken or SyntaxKind.AtToken ? BindingErrors.RecordOrObjectTypeRequired(s, t)
                : AsterErrors.Expected(s, t, "Identifier", DescribeToken(next));
            moreErrors[(s, t.Start, wanted.Id)] = 2;
            return wanted;
        });
        return Failed;
    }

    /// <summary>
    /// The type a value of a pointer type or a pointer type's name points to, its root (NewOrDisposeSecond); with
    /// <paramref name="orUntyped"/>, an untyped pointer's or nil's own type; null where the value is of no pointer.
    /// </summary>
    static TypeSymbol? PointedBy(ExpressionInfo value, bool orUntyped = false) =>
        value.Type is { } type && TypeRelations.Root(type) is { TypeKind: TypeKind.Pointer or TypeKind.Nil } pointer
            ? pointer.ElementType is { } element ? TypeRelations.Root(element) : orUntyped ? pointer : null
            : null;

    /// <summary>
    /// New's or Dispose's first argument beside a second that calls no constructor or destructor (NewOrDisposeSecond): its
    /// error alone where it is in error, E2008 where it is no pointer, E2467 or E2019 at the second argument where it points
    /// to another type than a record or object type or than an object type, else E2601 or E2602 for the second argument's
    /// name, which the type has no member of (BadNewOrDisposeName).
    /// </summary>
    void BadNewOrDispose(Intrinsic intrinsic, ExpressionInfo first, ExpressionSyntax firstSyntax, SourceText source, TextSpan second, string name)
    {
        if (first.IsError) return;
        if (PointedBy(first, orUntyped: true) is not { } pointed) Report(firstSyntax, BindingErrors.IncompatibleTypesPlain);
        else if (intrinsic == Intrinsic.New ? pointed.TypeKind != TypeKind.Record : !pointed.IsObject)
            Report(intrinsic == Intrinsic.New ? BindingErrors.RecordOrObjectTypeRequired(source, second) : BindingErrors.ObjectTypeRequired(source, second));
        else Report(BadNewOrDisposeName(intrinsic, pointed, source, second, name));
    }

    /// <summary>E2601 for New's, E2602 for Dispose's second argument whose name the record or object type its pointer points to has no member of.</summary>
    static AsterDiagnostic BadNewOrDisposeName(Intrinsic intrinsic, TypeSymbol pointed, SourceText source, TextSpan span, string name) =>
        intrinsic == Intrinsic.New ? BindingErrors.NewNeedsConstructorName(source, span, TypeRelations.MessageName(pointed), name)
            : BindingErrors.DisposeNeedsDestructorName(source, span, TypeRelations.MessageName(pointed), name);

    /// <summary>
    /// Whether a name a method of an object type declares among its own locals (a parameter, a function's Result, a local
    /// variable, constant, type, label or routine, an inline variable) is a member of its type or of an ancestor (a field, a
    /// method, a property, a constant, a nested type), which dcc64 37.0 refuses (E2004; TO-DO-PAS "Native Pascal: A Method's
    /// Parameter or Result Named as Its Object's Member"); a class's and a record's methods, and routines nested in a method,
    /// may declare them.
    /// </summary>
    static bool NamesObjectMember(RoutineSymbol? routine, string name) =>
        routine?.Container is TypeSymbol { IsObject: true } type && Members.Find(type, name) is { Count: > 0 };

    /// <summary>
    /// An object type's method's parameters, and a function's Result, named as a member of its type (NamesObjectMember):
    /// E2004 for each at the token after the implementation's heading, where dcc64 37.0 declares them, the second at that
    /// place left out by its flood control (Binder.cs, Flood); a local declared so is E2004 at its name (Declare,
    /// DeclareAlias, CheckInlineName). Each is declared all the same, as dcc64 declares it (X := 'a' of a string parameter
    /// X beside an Integer field X is no E2010).
    /// </summary>
    void CheckObjectMethodNames(RoutineBodySyntax body, RoutineSymbol routine)
    {
        var at = body.FirstToken()!;
        foreach (var parameter in routine.Parameters)
            if (NamesObjectMember(routine, parameter.Name)) Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, parameter.Name));
        if (routine.RoutineKind == RoutineKind.Function && NamesObjectMember(routine, "Result"))
            Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, "Result"));
    }

    /// <summary>The routine a call or a routine's bare name calls, as the binder chose it; null for any other expression.</summary>
    internal RoutineSymbol? CalledRoutine(ExpressionSyntax call)
    {
        var inner = WithoutParentheses(call);
        if (inner is InvocationExpressionSyntax invocation) inner = WithoutParentheses(invocation.Expression);
        return compilation.GetSymbol(inner is MemberAccessExpressionSyntax member ? member.Name : inner) as RoutineSymbol;
    }

    /// <summary>The object type a callee names its method through (TObj of TObj.M, of Unit.TObj.M); null for any other callee.</summary>
    TypeSymbol? ObjectTypeNaming(ExpressionSyntax callee) =>
        WithoutParentheses(callee) is MemberAccessExpressionSyntax member
        && compilation.GetSymbol(member.Expression is MemberAccessExpressionSyntax qualified ? qualified.Name : member.Expression) is TypeSymbol type
        && TypeRelations.Root(type) is { IsObject: true } root ? root : null;

    /// <summary>The type whose method's body is being bound, a routine nested in it too; null outside methods.</summary>
    TypeSymbol? EnclosingMethodType()
    {
        for (var routine = routineBeingBound; routine is not null; routine = routine.Container as RoutineSymbol)
            if (routine.Container is TypeSymbol type) return type;
        return null;
    }

    /// <summary>
    /// What dcc64 37.0 refuses of an object type's declaration: type parameters (E2508, at object); and object; or
    /// object(TBase); without members and end, which is no forward declaration (E2029 at its semicolon, where dcc64 wants the
    /// end): the type is complete there, without members of its own, so that a later declaration of its name is E2004, as
    /// dcc64's (BindTypeDeclaration).
    /// </summary>
    void CheckObjectDeclaration(TypeDeclarationSyntax declaration, ClassTypeSyntax syntax)
    {
        if (declaration.TypeParameters is not null) Report(syntax.Keyword, BindingErrors.TypeParametersNotAllowed);
        if (syntax.EndKeyword is null) Report(declaration.Semicolon, (s, t) => AsterErrors.Expected(s, t, "'END'", "';'"));
    }

    /// <summary>
    /// How many of a method's directives dcc64 37.0 takes in an object type, a class, a record or a helper: it takes them in
    /// an order only, and reads the first it does not take as the name of a field after the method (E2169, E2599 in a helper;
    /// CheckMethodDirectives), the directives from that one on not the method's (CreateRoutine). Each directive has a rank
    /// (MethodDirectiveRank), and one is taken where its rank is above the rank of the directive before it, or both are 4:
    /// overload after virtual, virtual after stdcall, inline or abstract, overload after static or a calling convention and
    /// reintroduce after overload are not; those it never takes there are not, first or after others (TO-DO-PAS "Native
    /// Pascal: Object Method Directives Taken Only in dcc64's Order", "Native Pascal: Class Method Directives Taken Only in
    /// dcc64's Order"). A record's virtual, dynamic or message taken there ends its directives, not the method's (E2379,
    /// recordVirtual). An interface's method, a method resolution clause and a C# library's view's method take theirs all.
    /// </summary>
    internal static int TakenMethodDirectives(RoutineDeclarationSyntax declaration, TypeSymbol type) =>
        TakenMethodDirectives(declaration, type, out _, out _);

    /// <summary>
    /// TakenMethodDirectives, with whether a record's virtual, dynamic or message ends the directives taken (E2379), and
    /// whether dispid does where it would be taken but its method is in no class's automated section (E2185; TO-DO-PAS "Native
    /// Pascal: dispid Where dcc64 Takes It, and E2185 in a Record or a Helper", its probes).
    /// </summary>
    static int TakenMethodDirectives(RoutineDeclarationSyntax declaration, TypeSymbol type, out bool recordVirtual, out bool refusedDispid)
    {
        var directives = declaration.Directives;
        recordVirtual = refusedDispid = false;
        if (!RanksDirectives(declaration, type)) return directives.Count;
        // A constructor or a destructor of an automated section (E2177) takes no dispid, which is then a field's name without
        // E2185, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as dcc64", its probes).
        bool automated = InAutomatedSection(declaration, type) && declaration.Heading.Keyword.Kind is not (SyntaxKind.ConstructorKeyword or SyntaxKind.DestructorKeyword);
        int rank = 0;
        for (int i = 0; i < directives.Count; i++)
        {
            var keyword = directives[i].Keyword;
            int next = MethodDirectiveRank(keyword, type, automated);
            if (next == 0 || next < rank || next == rank && rank != 4) return i;
            if (keyword.Is(SyntaxKind.DispIdKeyword) && !automated)
            {
                refusedDispid = true;
                return i;
            }
            // A record's class operator's virtual, dynamic or override: E1030, nothing more (RecordOperatorVirtual).
            if (RecordOperatorVirtual(declaration, keyword, type)) continue;
            if ((type is { TypeKind: TypeKind.Record, IsObject: false } || IsRecordHelper(type)) && next == 3 && !keyword.Is(SyntaxKind.OverrideKeyword))
            {
                recordVirtual = true;
                return i;
            }
            rank = next;
        }
        return directives.Count;
    }

    /// <summary>
    /// Whether a directive is virtual, dynamic or override on a record's class operator, which dcc64 37.0 refuses as an invalid
    /// compiler directive, E1030 naming it as written, and reads on after it as if it were not there (TO-DO-PAS "Native Pascal:
    /// Initialize and Finalize Operators' Directives as dcc64's", its probes: no E2379, the directives after it taken;
    /// TakenMethodDirectives, CheckMethodDirectives).
    /// </summary>
    static bool RecordOperatorVirtual(RoutineDeclarationSyntax declaration, SyntaxToken keyword, TypeSymbol type) =>
        type is { TypeKind: TypeKind.Record, IsObject: false } && declaration.Heading.Keyword.Is(SyntaxKind.OperatorKeyword)
        && (keyword.Is(SyntaxKind.VirtualKeyword) || keyword.Is(SyntaxKind.DynamicKeyword) || keyword.Is(SyntaxKind.OverrideKeyword));

    /// <summary>Whether a type is a record helper, whose virtual, dynamic and message dcc64 37.0 refuses as a record's (E2598; TakenMethodDirectives).</summary>
    static bool IsRecordHelper(TypeSymbol type) =>
        type.TypeKind == TypeKind.Helper
        && ((type.Definition ?? type.Declaration) is TypeDeclarationSyntax declaration ? declaration.Type : type.Definition ?? type.Declaration)
            is HelperTypeSyntax { Keyword.Kind: SyntaxKind.RecordKeyword };

    /// <summary>Whether a class's method is declared in an automated section, the only place dcc64 37.0 takes dispid in (TakenMethodDirectives).</summary>
    static bool InAutomatedSection(RoutineDeclarationSyntax declaration, TypeSymbol type)
    {
        var parent = declaration.Parent;
        while (parent is not null and not ClassTypeSyntax) parent = parent.Parent;
        if (type is not { TypeKind: TypeKind.Class, IsObject: false } || parent is not ClassTypeSyntax owner) return false;
        VisibilitySyntax? section = null;
        foreach (var member in owner.Members)
        {
            if (member == declaration) break;
            if (member is VisibilitySyntax visibility) section = visibility;
        }
        return section is not null && section.Keyword.Text.Equals("automated", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The member after a record's member among its members; null for its last.</summary>
    static DeclarationSyntax? NextMember(DeclarationSyntax member)
    {
        var owner = member.Parent;
        while (owner is not null and not RecordTypeSyntax) owner = owner.Parent;
        if (owner is not RecordTypeSyntax record) return null;
        for (int i = 0; i + 1 < record.Members.Count; i++)
            if (record.Members[i] == member) return record.Members[i + 1];
        return null;
    }

    /// <summary>Whether a member is a dispinterface's, whose types are an automated section's (CheckAutomationTypes).</summary>
    static bool InDispinterface(SyntaxNode member)
    {
        var parent = member.Parent;
        while (parent is not null and not InterfaceTypeSyntax) parent = parent.Parent;
        return parent is InterfaceTypeSyntax { Keyword.Kind: SyntaxKind.DispInterfaceKeyword };
    }

    /// <summary>Whether dcc64 37.0 takes a method's directives in their order (TakenMethodDirectives): an object type's, a class's, a record's or a helper's method of Pascal's own, no method resolution clause.</summary>
    static bool RanksDirectives(RoutineDeclarationSyntax declaration, TypeSymbol type) =>
        type.TypeKind is TypeKind.Class or TypeKind.Record or TypeKind.Helper && declaration.Heading.Name is not QualifiedNameSyntax
        && type.Unit?.View is null;

    /// <summary>
    /// A directive's rank in a method, as dcc64 37.0's probes order them (TakenMethodDirectives): reintroduce 1, overload 2,
    /// virtual, dynamic, override and message 3, abstract 5, final 6, the others 4 (static, inline, a calling convention, a
    /// hint, export, unsafe, noreturn, dispid outside a class's automated section, which TakenMethodDirectives refuses where
    /// it would take it), dispid in a class's automated section 7, taken after any other and none taken after it, and 0 for
    /// those it never takes there (varargs, assembler, far, near, local, external, forward; override and dynamic in an object
    /// type).
    /// </summary>
    static int MethodDirectiveRank(SyntaxToken keyword, TypeSymbol type, bool automated) =>
        keyword.Is(SyntaxKind.VarArgsKeyword) || keyword.Is(SyntaxKind.AssemblerKeyword) || keyword.Is(SyntaxKind.FarKeyword)
        || keyword.Is(SyntaxKind.NearKeyword) || keyword.Is(SyntaxKind.LocalKeyword) || keyword.Is(SyntaxKind.ExternalKeyword)
        || keyword.Is(SyntaxKind.ForwardKeyword) ? 0
        : keyword.Is(SyntaxKind.OverrideKeyword) || keyword.Is(SyntaxKind.DynamicKeyword) ? (type.IsObject ? 0 : 3)
        : keyword.Is(SyntaxKind.DispIdKeyword) ? (automated ? 7 : 4)
        : keyword.Is(SyntaxKind.ReintroduceKeyword) ? 1
        : keyword.Is(SyntaxKind.OverloadKeyword) ? 2
        : keyword.Is(SyntaxKind.VirtualKeyword) || keyword.Is(SyntaxKind.MessageKeyword) ? 3
        : keyword.Is(SyntaxKind.AbstractKeyword) ? 5
        : keyword.Is(SyntaxKind.FinalKeyword) ? 6
        : 4;

    /// <summary>
    /// Whether dcc64 37.0 takes a method for a constructor or a destructor: a class's, a class one and a record's too,
    /// and a record's Initialize or Finalize operator of a parameter or none (IsInitializeOrFinalize), on which it takes
    /// no inline (E2442, CheckMethodDirectives); static on one but a class one is E2376, its implementation then E2037
    /// (StaticSpecial).
    /// </summary>
    static bool ConstructorLike(RoutineSymbol routine, TypeSymbol type) =>
        routine.RoutineKind is RoutineKind.Constructor or RoutineKind.Destructor
        || IsInitializeOrFinalize(routine.RoutineKind, type, routine.Name);

    /// <summary>
    /// Whether a method declared static is a constructor or a destructor to dcc64 37.0 (ConstructorLike), but a class
    /// one: after its E2376, an implementation of it is E2037 and implements nothing, its body bound as a static method's
    /// of the declaration, without the type's members in scope, the declaration E2065 (BindMethodImplementation;
    /// TO-DO-PAS "Native Pascal: A Parameterless Initialize or Finalize as a Constructor or Destructor, as dcc64", its
    /// probes).
    /// </summary>
    static bool StaticSpecial(RoutineSymbol declared) => declared.IsStatic && declared.Container is TypeSymbol type
        && (declared.RoutineKind is RoutineKind.Constructor or RoutineKind.Destructor && !declared.IsClassMethod
            || IsInitializeOrFinalize(declared.RoutineKind, type, declared.Name));

    /// <summary>
    /// What dcc64 37.0 refuses of a method declaration of an object type, a class, a record or a helper, in its order as it
    /// reads the directives (an object type's class operator is the parser's E2123, read on as a field's name: Parser's
    /// TakeRefusedClassOperator): a message method that is no procedure of one var or out parameter, or a class method (E2138 at
    /// message); an object type's method of the name of an ancestor's virtual method, the nearest's, that is not virtual or
    /// differs from it in its kind, parameters or result (E2037, once the directives up to virtual are read; its parameters'
    /// names and default values may differ), or in its calling convention (E2037 after the directives); static on a method
    /// that is no class method or is virtual, dynamic, an override or a message method (E2376, once for each, a method that
    /// is neither twice); abstract and final on a method that is neither virtual, dynamic nor an override (E2167, E2351, at
    /// the directive; TO-DO-PAS "Native Pascal: message, static, abstract and final Without virtual in an Object Method",
    /// "Native Pascal: abstract, final, static and message Without virtual in Class and Record Methods"); the
    /// first directive dcc64 does not take, which begins a field after the method in its reading (E2169 there, E2599 in a
    /// helper; TakenMethodDirectives), its semicolon or argument then E2029 "',' or ':' expected" ("'END' expected" in a
    /// helper), as a field's name that no colon follows, by dcc64's rule for errors close together (Binder.cs, Flood), or,
    /// inline and library being reserved words, which end the type ('END' expected but 'INLINE' found), once the method is
    /// declared (ReportNotTakenDirective); a record's virtual, dynamic or message taken in its place, E2379 at it, the next
    /// directive then beginning a field without E2169 (TO-DO-PAS "Native Pascal: Class Method Directives Taken Only in
    /// dcc64's Order"); a record's or a record helper's class method without static (E2398, after the directives; TO-DO-PAS
    /// "Native Pascal: E2037 for a static Method That Is No Class Method, E2398 for a Record's Class Method Without
    /// static"); dispid outside a class's automated section where it would be taken (E2185, TakenMethodDirectives; TO-DO-PAS
    /// "Native Pascal: dispid Where dcc64 Takes It, and E2185 in a Record or a Helper"); inline on a constructor, a
    /// destructor or a record's Initialize or Finalize (E2442, ConstructorLike). E2037, E2185, E2376 and E2398 are
    /// the method's symbol's errors: dcc64 reports the first at the start of the
    /// method's name's line, so that its flood control (Binder.cs, Flood) leaves it out after any error before it on that
    /// line (Y: Gone; procedure V; override; is E2003 and E2169), and each later one where its reading is, at the directive
    /// or the token after the directives (MethodPlace). dcc64's errors after these, of its reading on (the type wanted at
    /// the next member or the end after a directive taken for a field's name, a method after it taken for a procedural
    /// type), are not given; an object type's message taken is read with its second constant by the parser. A W1010 at the
    /// method's name (<paramref name="warned"/>, WarnHiddenVirtual) is its first, each error after it where its reading is
    /// (TO-DO-PAS "Native Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as dcc64", its probes). A method of a class's automated section has that section's errors
    /// (CheckAutomatedMethod).
    /// </summary>
    void CheckMethodDirectives(RoutineDeclarationSyntax declaration, RoutineSymbol routine, TypeSymbol type, bool warned)
    {
        var heading = declaration.Heading;
        bool isObject = type.IsObject;
        var inherited = isObject && type.BaseType is { } ancestor ? NearestVirtual(ancestor, routine.Name) : null;
        bool differs = inherited is not null
            && (!routine.IsVirtual || routine.RoutineKind != inherited.RoutineKind || !TypeRelations.SameSignature(routine, inherited));
        bool conventionDiffers = inherited is not null && !differs && TakenConvention(routine) != TakenConvention(inherited);
        var directives = declaration.Directives;
        int taken = TakenMethodDirectives(declaration, type, out bool recordVirtual, out bool refusedDispid);
        // abstract and final want a virtual, dynamic or overriding method; static none of these nor a message method, as
        // dcc64 37.0 takes a class's, a record's and a helper's methods (TO-DO-PAS "Native Pascal: abstract, final, static and
        // message Without virtual in Class and Record Methods").
        bool isVirtual = routine.IsVirtual || routine.IsOverride;
        bool dispatched = isVirtual || Takes(declaration, taken, SyntaxKind.MessageKeyword);
        bool first = !warned, isAbstract = false;
        for (int i = 0; ; i++)
        {
            var reading = i < directives.Count ? At(directives[i].Keyword) : After(declaration);
            if (differs && (i >= taken || MethodDirectiveRank(directives[i].Keyword, type, automated: false) >= 4))
            {
                ReportAtMethod(heading, MethodPlace(heading, first, reading), (s, t) => BindingErrors.DeclarationDiffers(s, t, routine.Name));
                first = differs = false;
            }
            if (i >= taken) break;
            var keyword = directives[i].Keyword;
            // A record's class operator's virtual, dynamic or override: E1030 naming it as written (RecordOperatorVirtual); a
            // calling convention other than register on a record's Initialize, Finalize or Assign: E2648, E2649 or E2580, an
            // error of the method's symbol (MethodPlace), as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Initialize and
            // Finalize Operators' Directives as dcc64's", its probes).
            if (RecordOperatorVirtual(declaration, keyword, type))
                Report(keyword, (s, t) => AsterErrors.InvalidDirective(s, t, keyword.Text));
            else if ((keyword.Is(SyntaxKind.CdeclKeyword) || keyword.Is(SyntaxKind.StdCallKeyword) || keyword.Is(SyntaxKind.SafeCallKeyword)
                || keyword.Is(SyntaxKind.PascalKeyword) || keyword.Is(SyntaxKind.WinApiKeyword)) && IsManagementOperator(routine.RoutineKind, type, routine.Name))
            {
                ReportAtMethod(heading, MethodPlace(heading, first, reading), (s, t) => BindingErrors.ManagementOperatorConvention(s, t, routine.Name));
                first = false;
            }
            else if (keyword.Is(SyntaxKind.MessageKeyword) && !TakesMessage(routine)) Report(keyword, BindingErrors.InvalidMessageParameters);
            else if (keyword.Is(SyntaxKind.AbstractKeyword))
            {
                isAbstract = true;
                if (!isVirtual) Report(keyword, BindingErrors.AbstractNotVirtual);
            }
            // final after abstract on a virtual method is E2371 at final, and inline on a virtual, dynamic, overriding or
            // message method E2425 at the method's place, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: abstract and
            // final Together, inline With virtual").
            else if (keyword.Is(SyntaxKind.FinalKeyword))
            {
                if (!isVirtual) Report(keyword, BindingErrors.FinalNotVirtual);
                else if (isAbstract) Report(keyword, BindingErrors.AbstractAndFinal);
            }
            else if (keyword.Is(SyntaxKind.InlineKeyword) && dispatched)
            {
                ReportAtMethod(heading, MethodPlace(heading, first, reading), BindingErrors.InlineVirtual);
                first = false;
            }
            // inline on a constructor or a destructor, a class one's and a record's too, and on a record's Initialize
            // or Finalize, which dcc64 37.0 takes for a constructor and a destructor, of a parameter or none: E2442 at
            // the method's place, as it reports it (TO-DO-PAS "Native Pascal: A Parameterless Initialize or Finalize as
            // a Constructor or Destructor, as dcc64", its probes).
            else if (keyword.Is(SyntaxKind.InlineKeyword) && ConstructorLike(routine, type))
            {
                ReportAtMethod(heading, MethodPlace(heading, first, reading), BindingErrors.InlineConstructor);
                first = false;
            }
            // inline on a method with an open array parameter E2439 at the method's place, as dcc64 37.0 reports it (TO-DO-PAS
            // "Native Pascal: E2439 and E2501 for an Inline Routine With an Open Array Parameter or a Nested Routine's Call").
            else if (keyword.Is(SyntaxKind.InlineKeyword) && HasOpenArrayParameter(routine))
            {
                ReportAtMethod(heading, MethodPlace(heading, first, reading), BindingErrors.InlineOpenArray);
                first = false;
            }
            else if (keyword.Is(SyntaxKind.StaticKeyword))
            {
                // A record's Initialize or Finalize of a parameter too, a class method to npas, is a constructor or a
                // destructor to dcc64 37.0, which takes no static on it (TO-DO-PAS "Native Pascal: A Parameterless
                // Initialize or Finalize as a Constructor or Destructor, as dcc64", its probes).
                if (!routine.IsClassMethod || IsInitializeOrFinalize(routine.RoutineKind, type, routine.Name))
                {
                    ReportAtMethod(heading, MethodPlace(heading, first, reading), BindingErrors.StaticNotClassMethod);
                    first = false;
                }
                if (dispatched)
                {
                    ReportAtMethod(heading, MethodPlace(heading, first, reading), BindingErrors.StaticNotClassMethod);
                    first = false;
                }
            }
        }
        bool automated = InAutomatedSection(declaration, type);
        if (automated) CheckAutomatedMethod(declaration, routine, type, taken, ref first);
        // dispid where it would be taken, in no class's automated section: E2185 at the method's place, dispid then a field's
        // name (ReportNotTakenDirective), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: dispid Where dcc64 Takes It, and
        // E2185 in a Record or a Helper", its probes).
        if (refusedDispid && !automated)
        {
            ReportAtMethod(heading, MethodPlace(heading, first, At(directives[taken].Keyword)), (s, t) => BindingErrors.DispidNotAutomated(s, t, routine.Name));
            first = false;
        }
        if (conventionDiffers)
            ReportAtMethod(heading, MethodPlace(heading, first, taken < directives.Count ? At(directives[taken].Keyword) : After(declaration)),
                (s, t) => BindingErrors.DeclarationDiffers(s, t, routine.Name));
        if (recordVirtual)
        {
            Report(directives[taken].Keyword, type.TypeKind == TypeKind.Helper ? BindingErrors.VirtualInRecordHelper : BindingErrors.VirtualInRecord);
            // A record's with no directive after it: dcc64 37.0 takes class away from the member right after it (a class
            // method a method, so that its implementation with class is E2037, a class constructor a constructor, a class
            // property a property, class var the record's end), which the second parse skips (the parser's ParseMembers;
            // TO-DO-PAS "Native Pascal: Constructors and Destructors Implemented as Class Ones, and Methods After E2379, as
            // dcc64", its probes).
            if (type.TypeKind == TypeKind.Record && taken + 1 == directives.Count && NextMember(declaration) is { } next
                && (next switch
                    {
                        RoutineDeclarationSyntax method => method.Heading.ClassKeyword,
                        PropertyDeclarationSyntax property => property.ClassKeyword,
                        VarSectionSyntax section => section.ClassKeyword,
                        _ => null,
                    }) is { } classKeyword)
                compilation.ForceError(classKeyword, "");
        }
        // A record's or a record helper's class procedure or function that static does not follow among the directives dcc64
        // 37.0 takes: E2398, once they are read, an error of the method's symbol (TO-DO-PAS "Native Pascal: E2037 for a static
        // Method That Is No Class Method, E2398 for a Record's Class Method Without static", its probes).
        if (routine is { IsClassMethod: true, RoutineKind: RoutineKind.Procedure or RoutineKind.Function } && !Takes(declaration, taken, SyntaxKind.StaticKeyword)
            && (type is { TypeKind: TypeKind.Record, IsObject: false } || IsRecordHelper(type)))
            ReportAtMethod(heading, MethodPlace(heading, first, After(declaration)), BindingErrors.RecordClassMethodNotStatic);
    }

    /// <summary>
    /// The first directive of a method that dcc64 37.0 does not take (TakenMethodDirectives), read once the method is declared
    /// (BindMethodDeclaration): E2169 (E2599 in a helper) as a field's name, E2029 at its semicolon or argument, or 'END'
    /// expected at inline or library; after a record's virtual (E2379, CheckMethodDirectives), the next directive a field's
    /// name without E2169, E2029 at its semicolon, inline and library taken silently.
    /// </summary>
    void ReportNotTakenDirective(RoutineDeclarationSyntax declaration, TypeSymbol type)
    {
        var directives = declaration.Directives;
        int taken = TakenMethodDirectives(declaration, type, out bool recordVirtual, out _);
        if (taken == directives.Count) return;
        var notTaken = directives[taken];
        bool helper = type.TypeKind == TypeKind.Helper;
        if (recordVirtual)
        {
            // The directive after it, outside a helper, without an argument or before the type's end without its semicolon, is
            // forced so that the second parse reads it as a field's name, as the one not taken below, what follows read as
            // after names without their colon: a class method after it the class of no name that is the field's type (E2058),
            // as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The Declarations dcc64 Reads After E2379 With Another
            // Directive, a class operator or a class var Section", its probes); another reported here.
            if (taken + 1 < directives.Count
                && directives[taken + 1] is { Keyword.Kind: not (SyntaxKind.InlineKeyword or SyntaxKind.LibraryKeyword) } next
                && !(!helper && (next.Argument is null && next.Specifiers.Count == 0 || next.Semicolon is null or { IsMissing: true })
                    && compilation.ForceError(next.Keyword, "")))
                ReportFieldNameEnd(next, helper ? "'END'" : "',' or ':'");
        }
        else if (notTaken.Keyword.Kind is SyntaxKind.InlineKeyword or SyntaxKind.LibraryKeyword)
            Report(notTaken.Keyword, (s, t) => AsterErrors.Expected(s, t, "'END'", "'" + notTaken.Keyword.Text.ToUpperInvariant() + "'"));
        // One without an argument, or one before the type's end without its semicolon, outside a helper, in the main source
        // (dispid aside, whose E2185 CheckMethodDirectives gives): its second parse reads it as a field's name (the parser's
        // ParseRoutineDirectives), E2169 then the field's (BindMembers), what follows read as after names without their
        // colon, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Type Expected After a Directive dcc64 Reads as a Field's
        // Name, and a Message Method's Constants Read On", its probes): "Type expected" at end or property, a method after it
        // the field's procedural type (E2070 at its name, a function's E2023), the method not declared.
        else if (!helper && !notTaken.Keyword.Is(SyntaxKind.DispIdKeyword)
            && (notTaken.Argument is null && notTaken.Specifiers.Count == 0 || notTaken.Semicolon is null or { IsMissing: true })
            && compilation.ForceError(notTaken.Keyword, ""))
            return;
        else
        {
            Report(notTaken.Keyword, helper ? BindingErrors.FieldInHelper : BindingErrors.FieldAfterMethods);
            ReportFieldNameEnd(notTaken, helper ? "'END'" : "',' or ':'");
            // dispid so read with its value before the type's end without a semicolon: dcc64 37.0 reads the value as a
            // subrange's first bound, "'..' expected but 'END' found", in a helper nothing (the type's end skipped to),
            // which the second parse reports at that end in place of the semicolon's E2029 (the parser's
            // ParseRoutineDirectives; TO-DO-PAS "Native Pascal: A dispid's Value Before end and an Object's message Without
            // Its Semicolon, as dcc64", its probes).
            if (notTaken.Keyword.Is(SyntaxKind.DispIdKeyword) && notTaken.Argument is not null
                && notTaken.Semicolon is null or { IsMissing: true } && NextToken(notTaken) is { Kind: SyntaxKind.EndKeyword } end)
                compilation.ForceError(end, helper ? "" : "'..'");
            // dispid so read: dcc64 37.0 reads a directive after it as another field's name, its argument or its semicolon
            // "',' or ':' expected", and a method after it as their procedural type (E2070 at its name), as after the names of
            // fields without their colon (TO-DO-PAS "Native Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as dcc64", its probes). In the main source or a
            // used unit, a directive without an argument, or one before the type's end without its semicolon, is forced so that
            // the second parse reads it so (as above); another is reported here.
            if (!helper && notTaken.Keyword.Is(SyntaxKind.DispIdKeyword) && taken + 1 < directives.Count
                && directives[taken + 1] is { Keyword.Kind: not (SyntaxKind.InlineKeyword or SyntaxKind.LibraryKeyword) } next)
            {
                if (!((next.Argument is null && next.Specifiers.Count == 0 || next.Semicolon is null or { IsMissing: true }) && compilation.ForceError(next.Keyword, "")))
                    ReportFieldNameEnd(next, "',' or ':'");
            }
        }
    }

    /// <summary>
    /// A method of a class's automated section, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as dcc64", its
    /// probes): E2179 for a calling convention other than register, E2178 for dynamic or message, and E2180 for a dispid
    /// that an automated member before it has (TakeDispid), in that order, the first at the method's place (MethodPlace),
    /// each later one at the token after its declaration, E2180 at the token after the dispid's value. A constructor's or a
    /// destructor's E2177 is its heading's (CreateRoutine); it takes no dispid.
    /// </summary>
    void CheckAutomatedMethod(RoutineDeclarationSyntax declaration, RoutineSymbol routine, TypeSymbol type, int taken, ref bool first)
    {
        var heading = declaration.Heading;
        bool firstHere = first;
        void ReportHere(ReadingPosition reading, Func<SourceText, TextSpan, AsterDiagnostic> make)
        {
            ReportAtMethod(heading, MethodPlace(heading, firstHere, reading), make);
            firstHere = false;
        }
        if (TakenConvention(routine) != "register") ReportHere(After(declaration), BindingErrors.AutomatedConvention);
        if (Takes(declaration, taken, SyntaxKind.DynamicKeyword) || Takes(declaration, taken, SyntaxKind.MessageKeyword))
            ReportHere(After(declaration), BindingErrors.AutomatedDynamic);
        if (routine.RoutineKind is not (RoutineKind.Constructor or RoutineKind.Destructor))
        {
            var dispid = declaration.Directives.Take(taken).FirstOrDefault(directive => directive.Keyword.Is(SyntaxKind.DispIdKeyword));
            long? given = dispid is not null && dispidValues.TryGetValue(dispid, out var value) ? value : null;
            var afterValue = dispid?.Argument is { } argument ? After(argument) : After(declaration);
            TakeDispid(type, routine.Name, given, (id, user) => ReportHere(afterValue, (s, t) => BindingErrors.DispidUsed(s, t, id, user)));
        }
        first = firstHere;
    }

    // The dispids given, by their directive or their property's specifier's value (CreateRoutine, BindProperty), and those of
    // each class's automated members, with each one's member as E2180 names it and the type that declares it, and the highest
    // of them (TakeDispid).
    readonly Dictionary<SyntaxNode, long> dispidValues = [];
    readonly Dictionary<TypeSymbol, (Dictionary<long, (string Name, TypeSymbol Owner)> Used, long Highest)> automatedDispids = [];

    /// <summary>
    /// The dispid of a member of a class's automated section, a method or a property, in their order, as dcc64 37.0 numbers
    /// them (TO-DO-PAS "Native Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as dcc64", its probes): the one given, E2180 (<paramref name="used"/>) where
    /// a member before it has it, which it takes then; one past the highest so far for a member without one. An ancestor's
    /// members come first (one the binding has numbered), named by the class that declares them; a method by its name, a
    /// property by its reader or else its writer that is a method, with the type that declares that ('TBase.GetI').
    /// </summary>
    void TakeDispid(TypeSymbol type, string name, long? given, Action<long, string> used)
    {
        if (!automatedDispids.TryGetValue(type, out var dispids))
        {
            dispids = ([], 0);
            if (type.BaseType is { } ancestor && automatedDispids.TryGetValue(TypeRelations.Root(ancestor), out var inherited))
                dispids = (new(inherited.Used), inherited.Highest);
        }
        long id = given ?? dispids.Highest + 1;
        if (given is { } value && dispids.Used.TryGetValue(value, out var user)) used(value, user.Owner == type ? user.Name : user.Owner.Name);
        dispids.Used[id] = (name, type);
        automatedDispids[type] = (dispids.Used, Math.Max(dispids.Highest, id));
    }

    /// <summary>
    /// The types of a method's parameters and result in a class's automated section that dcc64 37.0 does not take there
    /// (AutomationType): E2176 at the token after each one, an untyped parameter's after its names, a var or out ShortString
    /// named 'OpenString' (TO-DO-PAS "Native Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as dcc64", its probes).
    /// </summary>
    void CheckAutomationTypes(RoutineHeadingSyntax heading, RoutineSymbol routine)
    {
        int index = 0;
        if (heading.Parameters is { } list)
            foreach (var parameter in list.Parameters)
            {
                var bound = index < routine.Parameters.Count ? routine.Parameters[index] : null;
                index += parameter.Names.Count;
                SyntaxNode? last = parameter.Type ?? (SyntaxNode?)parameter.Names.LastOrDefault();
                if (last is null || NextToken(last) is not { } at) continue;
                if (parameter.Type is null) Report(at, (s, t) => BindingErrors.AutomationIllegalType(s, t, null));
                else if (bound?.Type is { } type && !AutomationType(type))
                {
                    var name = bound.Modifier is ParameterModifier.Var or ParameterModifier.Out && TypeRelations.IsShortString(type) ? "OpenString" : TypeRelations.MessageName(type);
                    Report(at, (s, t) => BindingErrors.AutomationIllegalType(s, t, name));
                }
            }
        if (heading.ReturnType is { } result && routine.ReturnType is { } returned && !AutomationType(returned) && NextToken(result) is { } after)
            Report(after, (s, t) => BindingErrors.AutomationIllegalType(s, t, TypeRelations.MessageName(returned)));
    }

    /// <summary>
    /// Whether a class's automated section takes a type, as dcc64 37.0's probes show (CheckAutomationTypes): an integer type
    /// (no subrange nor enumeration), a real type but Comp, WordBool (no Boolean, ByteBool nor LongBool), a string but a short
    /// string, a variant and an interface; no character, pointer, class, class reference, record, array, set nor procedural
    /// type. A type in error is taken.
    /// </summary>
    static bool AutomationType(TypeSymbol type) => type.TypeKind != TypeKind.Subrange && TypeRelations.Root(type) switch
    {
        { TypeKind: TypeKind.Error or TypeKind.TypeParameter or TypeKind.Integer or TypeKind.Variant or TypeKind.Interface } => true,
        { TypeKind: TypeKind.Real } real => real.Name != "Comp",
        { TypeKind: TypeKind.Boolean } boolean => boolean.Size == 2,
        { TypeKind: TypeKind.String } text => !TypeRelations.IsShortString(text),
        _ => false,
    };

    /// <summary>
    /// Whether a method is abstract and neither virtual, dynamic nor an override (E2167), which dcc64 37.0 leaves waiting for
    /// a body all the same, a body written for it being E2136 (E2065 at the unit's end; DeclareMethod), unless its type or an
    /// ancestor declares a virtual abstract method (ReportUnsatisfied, DeclaresVirtualAbstract), as its probes show.
    /// </summary>
    static bool IsAbstractNotVirtual(RoutineSymbol routine) =>
        routine is { IsAbstract: true, IsVirtual: false, IsOverride: false, Container: TypeSymbol { TypeKind: not TypeKind.Interface } };

    /// <summary>
    /// Whether an abstract method waits for a body all the same (DeclareMethod; E2065 where it has none, a body written for
    /// it E2136): one that is not virtual (IsAbstractNotVirtual), unless its type or an ancestor declares a virtual abstract
    /// one (ReportUnsatisfied), and a helper's, virtual or not, whatever else it declares, as dcc64 37.0's probes show.
    /// </summary>
    static bool AbstractWaitsForBody(RoutineSymbol routine) =>
        IsAbstractNotVirtual(routine) || routine is { IsAbstract: true, Container: TypeSymbol { TypeKind: TypeKind.Helper } };

    /// <summary>Whether a method waiting for its body (AbstractWaitsForBody) is spared E2065: an abstract one that is not virtual of a type, no helper, that declares a virtual abstract one, or whose ancestor does.</summary>
    static bool SparedBody(RoutineSymbol routine) =>
        IsAbstractNotVirtual(routine) && routine.Container is TypeSymbol { TypeKind: not TypeKind.Helper } type && DeclaresVirtualAbstract(type);

    /// <summary>Whether a type or one of its ancestors declares a virtual, dynamic, overriding or message method abstract (IsAbstractNotVirtual; a message method abstract is E2167 all the same).</summary>
    static bool DeclaresVirtualAbstract(TypeSymbol type)
    {
        for (TypeSymbol? current = type; current is not null; current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
            if (current.Members?.Symbols.Any(member => member is RoutineSymbol { IsAbstract: true } routine
                && (routine.IsVirtual || routine.IsOverride || routine.MessageId is not null)) == true)
                return true;
        return false;
    }

    /// <summary>Whether one of a method's first <paramref name="taken"/> directives, those dcc64 37.0 takes (TakenMethodDirectives), is of a kind.</summary>
    static bool Takes(RoutineDeclarationSyntax declaration, int taken, SyntaxKind kind)
    {
        for (int i = 0; i < taken; i++)
            if (declaration.Directives[i].Keyword.Is(kind)) return true;
        return false;
    }

    /// <summary>
    /// dcc64 37.0's E2029 at the token after a directive it reads as a field's name (CheckMethodDirectives): its argument, or
    /// its semicolon, where it wants <paramref name="expected"/>; nothing where the directive has neither.
    /// </summary>
    void ReportFieldNameEnd(RoutineDirectiveSyntax directive, string expected)
    {
        if ((directive.Argument?.FirstToken() ?? (directive.Specifiers.Count > 0 ? directive.Specifiers[0].Keyword : directive.Semicolon)) is not { } after)
            return;
        Report(after, (s, t) => AsterErrors.Expected(s, t, expected, DescribeToken(after)));
    }

    /// <summary>
    /// Where dcc64 37.0 reports an error of a method's symbol (E2037, E2376, E2398): its first at the start of the line of the
    /// method's name, which no error after it on that line within 10 columns of it follows and which follows no error before
    /// it on that line (Binder.cs, Flood), each later one where its reading is.
    /// </summary>
    static ReadingPosition MethodPlace(RoutineHeadingSyntax heading, bool first, ReadingPosition reading)
    {
        if (!first) return reading;
        var name = heading.Name.FirstToken()!;
        var text = name.Source.Text;
        int start = name.Position;
        while (start > 0 && text[start - 1] != '\n') start--;
        return new ReadingPosition(name.Source, start);
    }

    /// <summary>An error of a method's symbol at its name, on the line of the place dcc64's reading is (MethodPlace) where that is later.</summary>
    void ReportAtMethod(RoutineHeadingSyntax heading, ReadingPosition place, Func<SourceText, TextSpan, AsterDiagnostic> make) =>
        Reading(place, () => Report(heading.Name, make));

    /// <summary>Whether a method takes message: a procedure, no class method, of one var or out parameter, as dcc64 37.0 takes it (E2138).</summary>
    static bool TakesMessage(RoutineSymbol routine) =>
        routine.RoutineKind == RoutineKind.Procedure && !routine.IsClassMethod && routine.Parameters.Count == 1
        && routine.Parameters[0].Modifier is ParameterModifier.Var or ParameterModifier.Out;

    /// <summary>
    /// W1010 at a class's method that hides a virtual method of an ancestor, as dcc64 37.0 warns (TO-DO-PAS "Native Pascal:
    /// Hint Directives Read as dcc64 Reads Them: a Second deprecated, unsafe, After external, W1010", its probes): a method
    /// with neither override nor reintroduce, whose nearest ancestor that declares its name where the class sees it (a
    /// private member in the class's unit, no strict private one) declares it virtual, dynamic or an override, of the
    /// method's parameters where that one is overload, whatever its kind (a class method hides an instance method); named
    /// by that ancestor. A message method, which is not virtual, is hidden by none. Its {$WARN HIDDEN_VIRTUAL} state is the
    /// one dcc64 has read to when it warns (HiddenVirtualSettings). Whether it warns.
    /// </summary>
    bool WarnHiddenVirtual(RoutineDeclarationSyntax declaration, RoutineSymbol routine, TypeSymbol type)
    {
        if (routine.IsOverride || routine.RoutineKind == RoutineKind.Operator || type.BaseType is null
            || routine is { IsClassMethod: true, RoutineKind: RoutineKind.Constructor or RoutineKind.Destructor }
            || Takes(declaration, TakenMethodDirectives(declaration, type), SyntaxKind.ReintroduceKeyword))
            return false;
        for (var ancestor = type.BaseType; ancestor is not null; ancestor = TypeRelations.Root(ancestor).BaseType)
        {
            var owner = TypeRelations.Root(ancestor);
            var seen = (owner.Members?.Find(routine.Name) ?? []).FindAll(member => member.Visibility switch
            {
                Visibility.StrictPrivate => false,
                Visibility.Private => owner.Unit == type.Unit,
                _ => true,
            });
            if (seen.Count == 0) continue;
            var hidden = seen.OfType<RoutineSymbol>().Where(member => member.IsVirtual || member.IsOverride)
                .FirstOrDefault(member => !member.IsOverload || TypeRelations.SameOverloadKey(member, routine));
            if (hidden?.Container is TypeSymbol declaring && declaration.Heading.Name.Source is { } source
                && Switched(BindingErrors.HiddenVirtual(source, declaration.Heading.Name.Span, routine.Name, declaring.Name), HiddenVirtualSettings(declaration)) is { } warning)
            {
                Report(warning);
                return true;
            }
            return false;
        }
        return false;
    }

    /// <summary>
    /// A class's override checked against the method it overrides, as dcc64 37.0 checks it (its probes; TO-DO-PAS "Native Pascal:
    /// Overrides of C# Virtual Methods", the across draft's section 8.6, "Overrides", whose C# methods the view declares as Pascal's):
    /// from the nearest ancestor that declares its name where the class sees it, the method of its parameters' types, the one of
    /// the name where it is no overload, else, among overloads none of which has them, the next ancestor's. That method not
    /// virtual, dynamic, abstract or an override is E2170, a final one E2352, one of other modifiers or another result E2037; no
    /// ancestor's is E2137; each at the method's name, whose line dcc64 gives. A generic class's, or one under a generic
    /// instance, whose ancestors' members name type parameters, is not checked, nor a class of a C# library's view, its library's.
    /// </summary>
    void CheckOverride(RoutineDeclarationSyntax declaration, RoutineSymbol routine, TypeSymbol type)
    {
        if (!routine.IsOverride || type.Unit?.View is not null || type.TypeParameters.Count > 0 || type.GenericDefinition is not null
            || routine.Arity > 0) return;
        var name = declaration.Heading.Name;
        for (var ancestor = type.BaseType; ancestor is not null; ancestor = TypeRelations.Root(ancestor).BaseType)
        {
            var owner = TypeRelations.Root(ancestor);
            if (owner.TypeKind != TypeKind.Class || owner.TypeParameters.Count > 0 || owner.TypeArguments.Count > 0 && owner.Unit?.View is null) return;
            var seen = (owner.Members?.Find(routine.Name) ?? []).FindAll(member => member.Visibility switch
            {
                Visibility.StrictPrivate => false,
                Visibility.Private => owner.Unit == type.Unit,
                _ => true,
            }).OfType<RoutineSymbol>().ToList();
            if (seen.Count == 0) continue;
            var overridden = seen.FirstOrDefault(member => TypeRelations.SameOverloadKey(member, routine))
                ?? (seen.TrueForAll(member => member.IsOverload) ? null : seen[0]);
            if (overridden is null) continue;
            if (!(overridden.IsVirtual || overridden.IsOverride || overridden.IsAbstract)) Report(name, BindingErrors.OverrideNonVirtual);
            else if (overridden.IsFinal) Report(name, BindingErrors.OverrideFinal);
            else if (!TypeRelations.SameOverload(overridden, routine)) Report(name, (s, t) => BindingErrors.DeclarationDiffers(s, t, routine.Name));
            return;
        }
        Report(name, (s, t) => BindingErrors.OverriddenNotFound(s, t, routine.Name));
    }

    /// <summary>
    /// The private methods of the nearest ancestor that declares a method's name where its class sees it, which the method
    /// overrides, reintroduces or hides, used, as dcc64 37.0 counts them, whatever their kinds, but for an overload of other
    /// parameters (TO-DO-PAS "Native Pascal: W1002 for external's index and delayed, H2219 for Private Members, and {$WARN
    /// HIDDEN_VIRTUAL} Where dcc64 Takes It", its probes; H2219, ReportPrivateNeverUsed). A field of the name is not.
    /// </summary>
    void UseHiddenPrivateMethods(RoutineSymbol routine, TypeSymbol type)
    {
        for (var ancestor = type.BaseType; ancestor is not null; ancestor = TypeRelations.Root(ancestor).BaseType)
        {
            var owner = TypeRelations.Root(ancestor);
            var seen = (owner.Members?.Find(routine.Name) ?? []).FindAll(member => member.Visibility switch
            {
                Visibility.StrictPrivate => false,
                Visibility.Private => owner.Unit == type.Unit,
                _ => true,
            });
            if (seen.Count == 0) continue;
            foreach (var hidden in seen.OfType<RoutineSymbol>())
                if (hidden.Visibility == Visibility.Private && (!hidden.IsOverload || TypeRelations.SameOverloadKey(hidden, routine)))
                    compilation.UsePrivateMember(hidden);
            return;
        }
    }

    /// <summary>
    /// The compiler's settings where dcc64 37.0 warns of a method hiding a virtual one (W1010), as its probes show (TO-DO-PAS
    /// "Native Pascal: W1002 for external's index and delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64
    /// Takes It"): at the token after its heading and the directives reintroduce, overload, virtual, dynamic, message and
    /// override at its start, the first other directive's or the next member's (procedure M; {$WARN HIDDEN_VIRTUAL OFF}
    /// overload; {$WARN HIDDEN_VIRTUAL ON} warns, procedure M; {$WARN HIDDEN_VIRTUAL OFF} stdcall; does not).
    /// </summary>
    static CompilerSettings? HiddenVirtualSettings(RoutineDeclarationSyntax declaration)
    {
        foreach (var directive in declaration.Directives)
        {
            var keyword = directive.Keyword;
            if (!(keyword.Is(SyntaxKind.ReintroduceKeyword) || keyword.Is(SyntaxKind.OverloadKeyword) || keyword.Is(SyntaxKind.VirtualKeyword)
                || keyword.Is(SyntaxKind.DynamicKeyword) || keyword.Is(SyntaxKind.MessageKeyword) || keyword.Is(SyntaxKind.OverrideKeyword)))
                return keyword.Settings;
        }
        return SettingsAfter(declaration);
    }

    /// <summary>The virtual method of a name that an object type, or its nearest ancestor that has one, declares; null where none does.</summary>
    static RoutineSymbol? NearestVirtual(TypeSymbol type, string name)
    {
        for (TypeSymbol? current = type; current is not null; current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
            if (current.Members?.Find(name) is { } found)
                foreach (var member in found)
                    if (member is RoutineSymbol { IsVirtual: true } routine) return routine;
        return null;
    }

    /// <summary>An object type's method's calling convention by the directives dcc64 37.0 takes of it (TakenMethodDirectives), register where none names one.</summary>
    static string TakenConvention(RoutineSymbol routine)
    {
        if (routine.Declaration is not RoutineDeclarationSyntax declaration || routine.Container is not TypeSymbol type) return ConventionOf(routine);
        for (int i = 0, taken = TakenMethodDirectives(declaration, type); i < taken; i++)
            switch (declaration.Directives[i].Keyword.Text.ToLowerInvariant())
            {
                case "stdcall" or "winapi": return "stdcall";
                case var convention when convention is "cdecl" or "safecall" or "pascal": return convention;
            }
        return "register";
    }

    /// <summary>
    /// The index after virtual in an object type's method (virtual 5; the parser takes one there only), which dcc64 37.0 takes
    /// and which changes nothing that runs, a message method's message and an object type's message method's second constant
    /// (message 5; 6;, TO-DO-PAS "Native Pascal: An Object Message Method's Second Constant"): an integer constant of 32 bits
    /// at most, an untyped one by its value (-2147483648 and 3000000000 taken, $100000000 not), a typed one by its type
    /// (Cardinal(5) taken, Int64(5) not); E2010 naming another type, an untyped real constant as dcc64 names it (ValueTypeName:
    /// 1.5 'Double', KR = 2.5 'Comp'), E2026 for an expression that is no constant. A dispid's number and a property's index
    /// are checked so too (TO-DO-PAS "Native Pascal: An Untyped Real Constant Named Double or Comp in E2010 Outside a List",
    /// its probes), a property's index an enumeration's value as well (<paramref name="enumerations"/>: index eB taken). The
    /// bound constant is returned.
    /// </summary>
    ExpressionInfo BindVirtualIndex(ExpressionSyntax index, Scope scope, bool enumerations = false)
    {
        var given = BindConstantExpression(index, scope);
        if (!given.IsConstant || given.Type is not { } type) return given;
        bool taken = IsIntegerType(type) && (given.Value is long or ulong && compilation.IsUntypedConstant(index)
            ? LeastIntegerSize(given.Value) <= 4 : type.Size <= 4)
            || enumerations && TypeRelations.Root(type).TypeKind == TypeKind.Enumeration;
        if (!taken) Report(index, (s, t) => BindingErrors.IncompatibleTypes(s, t, ValueTypeName(index, given), "Integer"));
        return given;
    }

    /// <summary>
    /// A property's default value (default 5), as dcc64 37.0 checks it for a property of an ordinal type (TO-DO-PAS "Native
    /// Pascal: An Untyped Real Constant Named Double or Comp in E2010 Outside a List", its probes): a constant (E2026) its
    /// type takes, E2010 naming the type and the value's (a real an integer type takes neither, 1.5 'Double', KR = 2.5
    /// 'Comp'; an Integer an enumeration neither), W1012 for an integer beyond an integer type's bounds (300 of a Byte).
    /// A property of another type's (a set's) is a constant, nothing more checked.
    /// </summary>
    void BindPropertyDefault(ExpressionSyntax value, TypeSymbol? propertyType, Scope scope)
    {
        var given = BindConstantExpression(value, scope);
        if (!given.IsConstant || given.Type is null || propertyType is null || !IsOrdinalType(propertyType) || IsUnknownType(propertyType)) return;
        if (!TypeRelations.AreCompatible(propertyType, given.Type) || TypeRelations.Root(given.Type).TypeKind == TypeKind.Real)
            Report(value, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(propertyType), ValueTypeName(value, given)));
        else if (TypeRelations.Root(propertyType).TypeKind == TypeKind.Integer && IsIntegerType(given.Type) && OrdinalOf(given.Value) is { } ordinal
            && propertyType.Low is { } low && propertyType.High is { } high && (ordinal < low || ordinal > high))
            Report(value, BindingErrors.AssignedViolatesSubrange);
    }

    /// <summary>
    /// A helper for a type it cannot extend, as dcc64 37.0 reports it at the token after the extended type (its first member's
    /// first, or the end): a record helper for a class, a class reference, an interface, a procedural type, a static array or
    /// an old-style object type is E2474, a class helper for anything but a class E2021 (TO-DO-PAS "Native Pascal: Record and
    /// Class Helpers for Types They Cannot Extend"). A class helper for a name no scope declares, after its E2003 or E2005, is
    /// E2021 there too, a record helper's nothing more, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2005 for an
    /// Undeclared Identifier Named Again in a Class's Heritage, as dcc64", its probes).
    /// </summary>
    void CheckHelperType(HelperTypeSyntax helper, TypeSymbol extended, Scope scope)
    {
        var root = TypeRelations.Root(extended);
        bool record = helper.Keyword.Kind == SyntaxKind.RecordKeyword;
        bool undeclared = root.TypeKind == TypeKind.Error && !record && helper.ExtendedType is IdentifierNameSyntax name
            && IsUndeclared(name.Identifier.ValueText, scope);
        if (root.TypeKind is TypeKind.Error && !undeclared || root.TypeKind is TypeKind.TypeParameter) return;
        bool refused = undeclared || (record
            ? root.IsObject || root.TypeKind is TypeKind.Class or TypeKind.ClassReference or TypeKind.Interface or TypeKind.Procedural or TypeKind.Array
            : root.TypeKind != TypeKind.Class);
        if (!refused) return;
        var at = (helper.Members.Count > 0 ? helper.Members[0].FirstToken() : null) ?? helper.EndKeyword;
        Report(at, record ? BindingErrors.RecordTypeRequired : BindingErrors.ClassTypeRequired);
    }
}
