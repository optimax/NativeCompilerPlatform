// Statements dcc64 37.0 ends after a name no scope declares (TO-DO-PAS "Native Pascal: E2066, E2017 and E2014 After a Name
// Reported Undeclared", its probes). A name no scope declares (reported undeclared now or before), its call, its index or
// it in parentheses is a value dcc64 cannot read a member of (Binder.Undeclared): it ends the statement's expression at
// the dot after it (Missing.Y, Missing(1).Y, Missing[1].Y, (Missing).Y, TUnknown.Create), reports E2066 at the name after
// the dot, and reads a statement from that name on (L := Missing.Y + 1 is L := Missing, then Y + 1, E2014), whose first
// name is then one no scope declares too (its E2003 at E2066's place, always left out by the flood control), and which may
// be ended again (Missing.Y.Z). It does so where its parser expects the statement's end: in an assignment's target and
// value, an expression statement and repeat's until condition. In a statement's header (if's and while's condition, with's
// objects, for's bounds, case's selector) and in a call's arguments the dot is dcc64's E2029 for what it wants after them,
// from which it reads on in its own way (ForceHeaderCut, ForceArgumentCut; TO-DO-PAS "Native Pascal: E2029 and the
// Statements dcc64 Skips After a Name Reported Undeclared"). Not under @ (@Missing.Y is a Pointer), nor inside parentheses or
// brackets themselves.
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

internal sealed partial class Binder
{
    /// <summary>Whether a node is another or inside it.</summary>
    static bool Contains(SyntaxNode node, SyntaxNode inner)
    {
        for (SyntaxNode? current = inner; current is not null; current = current.Parent)
            if (current == node) return true;
        return false;
    }

    /// <summary>
    /// Whether a name is one no scope declares: no symbol and no unit of its name, where the binder knows the names (not in a
    /// with statement over an unknown type); or one of a value of a type in error (a variable's, a parameter's, a field's,
    /// a typed constant's, a function's result, of a type reported undeclared or refused), which dcc64 37.0 cannot read a
    /// member of either (TO-DO-PAS "Native Pascal: A Redeclaration After E2004, as dcc64", its probes: R: Gone; then R.X :=
    /// 1 E2066, if R.X = 1 then E2029; R := 1 and R[1] := 2 silent).
    /// </summary>
    static bool IsUndeclaredName(SimpleNameSyntax name, Scope scope)
    {
        if (name is not IdentifierNameSyntax identifier || scope.InOpaqueScope()) return false;
        var found = scope.Lookup(identifier.Identifier.ValueText);
        if (found is null) return scope.LookupUnit(identifier.Identifier.ValueText) is null;
        var type = found is [var single] ? single switch
        {
            VariableSymbol variable => variable.Type,
            ParameterSymbol parameter => parameter.Type,
            FieldSymbol field => field.Type,
            ConstantSymbol { IsTyped: true } constant => constant.Type,
            RoutineSymbol { RoutineKind: RoutineKind.Function } function => function.ReturnType,
            _ => null,
        } : null;
        return type is { TypeKind: TypeKind.Error };
    }

    /// <summary>
    /// Whether an expression, read from a cut on (from: its name after the dot is the expression's first), is a value dcc64
    /// cannot read a member of: a name no scope declares, its call, its index, it in parentheses (Undeclared); an atomic
    /// call whose target is refused too (RefusedAtomicCall).
    /// </summary>
    static bool IsUndeclaredChain(ExpressionSyntax expression, MemberAccessExpressionSyntax? from, Scope scope) => expression switch
    {
        _ when expression == from => IsUndeclaredName(from.Name, scope),
        IdentifierNameSyntax identifier => IsUndeclaredName(identifier, scope),
        InvocationExpressionSyntax invocation when from is null && RefusedAtomicCall(invocation, scope) => true,
        InvocationExpressionSyntax invocation => IsUndeclaredChain(invocation.Expression, from, scope),
        IndexExpressionSyntax index => IsUndeclaredChain(index.Expression, from, scope),
        ParenthesizedExpressionSyntax parenthesized => from is null && IsUndeclaredChain(parenthesized.Expression, null, scope),
        _ => false,
    };

    /// <summary>
    /// Whether a call is an atomic routine's (AtomicExchange, AtomicCmpExchange, AtomicIncrement, AtomicDecrement) whose
    /// target (AtomicTargetType) is of a type it refuses (an object, a class reference, an interface, a Boolean: neither an
    /// integer nor an exchange's pointer; Binder.Intrinsics.cs' AtomicArgumentRefused), which dcc64 37.0 reads as a name no
    /// scope declares: a dot after it ends the statement's part, as after Missing (TO-DO-PAS "Native Pascal: What dcc64
    /// Reports After a Refused Atomic Call on an Object", its probes: AtomicExchange(O, nil).Free; E2066, if
    /// AtomicExchange(O, nil).Y then E2029), of a field's or an element's target alike (TO-DO-PAS "Native Pascal: E2066
    /// After a Refused Atomic Call on a Field or an Element, as dcc64", its probes: AtomicExchange(R.O, nil).Free,
    /// AtomicExchange(A[0], nil).Free, AtomicExchange(PO^, nil).Free).
    /// </summary>
    static bool RefusedAtomicCall(InvocationExpressionSyntax invocation, Scope scope)
    {
        if (invocation.Expression is not IdentifierNameSyntax callee || scope.InOpaqueScope()) return false;
        var routines = scope.Lookup(callee.Identifier.ValueText);
        if (routines is null || routines.Count != 1 || routines[0] is not RoutineSymbol routine) return false;
        if (routine.Intrinsic is not (Intrinsic.AtomicExchange or Intrinsic.AtomicCmpExchange or Intrinsic.AtomicIncrement or Intrinsic.AtomicDecrement))
            return false;
        var arguments = invocation.Arguments.Arguments;
        if (arguments.Count == 0 || AtomicTargetType(arguments[0].Expression, scope) is not { } type) return false;
        var kind = TypeRelations.Root(type).TypeKind;
        bool exchange = routine.Intrinsic is Intrinsic.AtomicExchange or Intrinsic.AtomicCmpExchange;
        return kind is not (TypeKind.Integer or TypeKind.Error) && !(exchange && kind == TypeKind.Pointer);
    }

    /// <summary>
    /// The type of an atomic call's target as its syntax names it, before the call is bound (RefusedAtomicCall): a name of a
    /// variable, a parameter, a field, a property without parameters or a typed constant; a field or such a property of a
    /// record, an object or a class so typed (R.O, R.Inner.O, C.O, Self.O, P.O of a pointer to a record); an element of an
    /// array so typed (A[0], D[0], M[0, 1], M[0][1]); a pointer's dereference (PO^, P^.O); any of them in parentheses. Null
    /// for another target, and where a name is not one symbol.
    /// </summary>
    static TypeSymbol? AtomicTargetType(ExpressionSyntax target, Scope scope)
    {
        switch (target)
        {
            case IdentifierNameSyntax name:
                return scope.Lookup(name.Identifier.ValueText) is [var single] ? TargetSymbolType(single) : null;
            case MemberAccessExpressionSyntax { Name: IdentifierNameSyntax member } access:
            {
                if (AtomicTargetType(access.Expression, scope) is not { } outer) return null;
                var owner = TypeRelations.Root(outer);
                if (owner.TypeKind == TypeKind.Pointer && owner.ElementType is { } pointed) owner = TypeRelations.Root(pointed);
                if (owner.TypeKind is not (TypeKind.Record or TypeKind.Class)) return null;
                return Members.Find(owner, member.Identifier.ValueText) is [var symbol] ? TargetSymbolType(symbol) : null;
            }
            case IndexExpressionSyntax index:
            {
                // M[0][1] as M[0, 1]: the indexes of the chain counted together, each array taking its own.
                int count = 0;
                ExpressionSyntax indexed = index;
                for (; indexed is IndexExpressionSyntax inner; indexed = inner.Expression) count += inner.Indexes.Count;
                if (AtomicTargetType(indexed, scope) is not { } array) return null;
                var current = TypeRelations.Root(array);
                while (count > 0)
                {
                    int taken = current.TypeKind switch
                    {
                        TypeKind.Array => Math.Max(current.IndexTypes.Count, 1),
                        TypeKind.DynamicArray or TypeKind.OpenArray => 1,
                        _ => 0,
                    };
                    if (taken == 0 || taken > count || current.ElementType is not { } element) return null;
                    count -= taken;
                    current = TypeRelations.Root(element);
                }
                return current;
            }
            case DereferenceExpressionSyntax dereference:
                return AtomicTargetType(dereference.Expression, scope) is { } pointer
                    && TypeRelations.Root(pointer) is { TypeKind: TypeKind.Pointer, ElementType: { } dereferenced } ? dereferenced : null;
            case ParenthesizedExpressionSyntax parenthesized:
                return AtomicTargetType(parenthesized.Expression, scope);
            default:
                return null;
        }
    }

    /// <summary>The type of a symbol an atomic call's target names (AtomicTargetType); null for a symbol of no such value.</summary>
    static TypeSymbol? TargetSymbolType(Symbol symbol) => symbol switch
    {
        VariableSymbol variable => variable.Type,
        ParameterSymbol parameter => parameter.Type,
        FieldSymbol field => field.Type,
        PropertySymbol { Parameters.Count: 0 } property => property.Type,
        ConstantSymbol { IsTyped: true } constant => constant.Type,
        _ => null,
    };

    /// <summary>Whether a member access is part of a unit's dotted name (Winapi.Windows.MessageBox), which no dot ends.</summary>
    static bool UnitQualified(MemberAccessExpressionSyntax access, Scope scope)
    {
        for (var current = access; ;)
        {
            if (DottedName(current) is { } dotted && scope.LookupUnit(dotted.Name) is not null) return true;
            if (current.Parent is MemberAccessExpressionSyntax outer && outer.Expression == current) current = outer;
            else return false;
        }
    }

    /// <summary>
    /// The first dot that ends a statement's part (its target, value or expression), read from a cut on (from, null for its
    /// start): a member access of a value dcc64 cannot read a member of (IsUndeclaredChain), where the dot is no deeper than
    /// operators, unary operators and the calls, indexes, dereferences and member accesses of a value; null where none does.
    /// </summary>
    static MemberAccessExpressionSyntax? FindCut(ExpressionSyntax node, MemberAccessExpressionSyntax? from, Scope scope)
    {
        switch (node)
        {
            case BinaryExpressionSyntax binary:
                if (from is not null && Contains(binary.Right, from)) return FindCut(binary.Right, from, scope);
                return FindCut(binary.Left, from, scope) ?? FindCut(binary.Right, null, scope);
            case UnaryExpressionSyntax unary:
                return FindCut(unary.Operand, from, scope);
            case MemberAccessExpressionSyntax access when access == from:
                return null;
            case MemberAccessExpressionSyntax access:
                if (IsUndeclaredChain(access.Expression, from, scope) && !UnitQualified(access, scope)) return access;
                return FindCut(access.Expression, from, scope);
            case InvocationExpressionSyntax invocation:
                return FindCut(invocation.Expression, from, scope);
            case IndexExpressionSyntax index:
                return FindCut(index.Expression, from, scope);
            case DereferenceExpressionSyntax dereference:
                return FindCut(dereference.Expression, from, scope);
            default:
                return null;
        }
    }

    /// <summary>The dots that end a statement's parts, in the source's order (FindCut): its target's, then its value's.</summary>
    static List<MemberAccessExpressionSyntax> Cuts(ExpressionSyntax? target, ExpressionSyntax value, Scope scope)
    {
        var cuts = new List<MemberAccessExpressionSyntax>();
        MemberAccessExpressionSyntax? from = null;
        if (target is not null)
            while (FindCut(target, from, scope) is { } cut)
            {
                cuts.Add(cut);
                from = cut;
            }
        from = null;
        while (FindCut(value, from, scope) is { } cut)
        {
            cuts.Add(cut);
            from = cut;
        }
        return cuts;
    }

    /// <summary>
    /// A cut in a statement's header (FindCut): if's or while's condition, a with's object, for's bounds, case's selector,
    /// where dcc64 37.0 reports E2029 at the name after the dot for the word it wants after the header (if Lost.Y then:
    /// "'THEN' expected but identifier 'Y' found"), and reads on in its own way (Parser's CutSkip and CutSkipTo; TO-DO-PAS
    /// "Native Pascal: E2029 and the Statements dcc64 Skips After a Name Reported Undeclared", its probes); the error forced
    /// there (ForceError), reported here where it cannot be (a unit's source), nothing then skipped. Whether there is one.
    /// A member access of a value of a type without members is one too (FindMemberlessCut: if (X).Y = 1 then of an Integer
    /// X, its E2671 and the skip alone; TO-DO-PAS "Native Pascal: (X).Y of an Integer or a Type's Name in a Call's Arguments,
    /// as dcc64", its probes).
    /// </summary>
    bool ForceHeaderCut(ExpressionSyntax header, string expected, Scope scope)
    {
        if ((FindCut(header, null, scope) ?? FindMemberlessCut(header)) is not { } cut) return false;
        var name = cut.Name.FirstToken()!;
        if (!compilation.ForceError(name, expected))
            Reading(At(name), () => Report(name, (s, t) => AsterErrors.Expected(s, t, expected, DescribeToken(name))));
        return true;
    }

    /// <summary>
    /// A cut in a call's argument (FindCut) in a statement: dcc64 37.0 ends the call at the dot, after the name before it,
    /// and checks it with the arguments up to there (ReportCall, CutAfterCall: Pair(Lost.Y, 2) E2035, Ov(Lost.Y) E2250 where
    /// no overload has one parameter, O.Free(Lost.Y) E2034), else reports "')' expected", for Write, WriteLn, Read and ReadLn
    /// "',' or ')' expected", at the name after the dot (TO-DO-PAS "Native Pascal: E2029 and the Statements dcc64 Skips After
    /// a Name Reported Undeclared", its probes); it reads on from there as from an error forced in a statement (Parser's
    /// ForceSkip), in a statement's header as after a cut there (Parser's CutSkip and CutSkipTo). The error forced there
    /// (ForceError), reported here, after the call's own diagnostics, where it cannot be (a unit's source: Writeln(X.Y) is
    /// E2003 alone, its E2029 within 10 columns of it). A call of a name no scope declares is not followed (Gone(Lost.Y)), nor
    /// one outside the statements.
    /// </summary>
    void ForceArgumentCut(InvocationExpressionSyntax invocation, Scope scope)
    {
        if (IsUndeclaredChain(invocation.Expression, null, scope) || invocation.FirstAncestorOrSelf<StatementSyntax>() is null) return;
        foreach (var argument in invocation.Arguments.Arguments)
        {
            // (TT).Y of a type's name: dcc64 37.0 wants the typecast's '(' at the parenthesis after the name, from which it
            // reads on as from an error forced in a statement (Parser's ForceSkip; ForcedTypeParenthesis).
            if (argument.Expression is MemberAccessExpressionSyntax { Expression: ParenthesizedExpressionSyntax { CloseParen.IsMissing: false } typeName }
                && compilation.GetSymbol(WithoutParentheses(typeName.Expression)) is TypeSymbol)
            {
                var close = typeName.CloseParen;
                if (!compilation.ForceError(close, "'('")) Report(close, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(close)));
                return;
            }
            if ((FindCut(argument.Expression, null, scope) ?? FindMemberlessCut(argument.Expression)) is not { } cut) continue;
            var name = cut.Name.FirstToken()!;
            var callee = compilation.GetSymbol(invocation.Expression is MemberAccessExpressionSyntax access ? access.Name : invocation.Expression);
            var expected = callee is RoutineSymbol { Intrinsic: Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn } ? "',' or ')'" : "')'";
            if (!compilation.ForceError(name, expected))
                Reading(At(name), () => Report(name, (s, t) => AsterErrors.Expected(s, t, expected, DescribeToken(name))));
            return;
        }
    }

    /// <summary>
    /// A call in a statement, of a routine, a method, a procedural value, a type or an intrinsic (Ord(1; Inc(J;), its
    /// arguments ending at a token that is no comma, closing parenthesis or dot, its parenthesis missing (Take1(1; Take1(1
    /// end; Take1(1 J := 2), the statement's call, an assignment's value, a header's (if Take1(1 then, for J := Take1(1 to)
    /// or another call's argument (J := Take1(Take1(1;; TO-DO-PAS "Native Pascal: The Parser Reading On as dcc64 After a
    /// Call Ended Early, and Item 38's Older Cases", its probes): dcc64 37.0 ends the call there and checks it with every
    /// parameter wanted, its errors at that
    /// token (EndedCallAt, CutAfterCall, ParametersWanted: J := Two(1; and D(1; of D(A: Integer; Z: Integer = 0) E2035,
    /// None(1; E2034, Take1('x'; E2010, VarP(1; E2197), then "')' expected" there, which they leave out (TO-DO-PAS "Native
    /// Pascal: The Parser Reading On as dcc64 in What Section 16, Item 38 Still Lists", its probes). The error is forced at
    /// that token (ForceError), which the parser then reports in place of its "',' or ')' expected" (Parser's
    /// ParseArgumentList). Not for Write, WriteLn, Read and ReadLn, whose "',' or ')' expected" dcc64 gives, nor another
    /// intrinsic whose binding reported an error (<paramref name="clean"/> false), nor a name no scope declares (Gone(1;
    /// E2003 alone). A System routine that dcc64 compiles itself (LastArgument; Copy taking two at least), the statement's
    /// call or an assignment's value, given fewer arguments than it takes before a semicolon (its E2035 not reported, its
    /// parenthesis missing: ReportCall): the
    /// semicolon is forced as the comma before its next argument (ParseOptions.SeparatorTaken), the next statement's start
    /// read as that argument and checked as one, its E2035 at the semicolon (SeparatorTakenAt), "')' expected" where the
    /// arguments end, the statement ending there (SetLength(S; then J := 'a';, Delete(S, 1; then J := 'b';: "')' expected"
    /// at :=; Insert('a', S; then WriteLn(1);: E2008), as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: The Parser Reading
    /// On as dcc64 After a Call Ended Early, and Item 38's Older Cases", its probes); not Include's or Exclude's of no set,
    /// which dcc64 ends there (its E2008); a dynamic array's SetLength given the array alone is "')' expected" there, its
    /// E2035 left out (SetLengthOfArrayAlone, EndedCallAt). A System routine given too few arguments is ended or read on so
    /// though its arguments' checks reported errors (Delete(1; E2008, the semicolon taken all the same), and each semicolon
    /// after its arguments is taken so while they are still too few (FillChar(B; J; J := 'x';: a second semicolon taken,
    /// "')' expected" at :=; TO-DO-PAS "Native Pascal: Item 38's Older Cases and the Arguments Checked Before E2035, as
    /// dcc64", its probes); where they are enough after one taken, the parser's "')' expected" stands. An assignment's :=
    /// that its arguments end at while they are still too few is taken so too, its value the next argument, after a
    /// semicolon taken or in its parentheses (Delete(S; then J :=   'x';, Delete(S, J :=   'x', 2): E2035 at :=, then E2008
    /// for 'x'; TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes).
    /// </summary>
    void ForceCallClose(InvocationExpressionSyntax invocation, Scope scope, bool clean)
    {
        bool assignmentTarget = invocation.Parent is AssignmentStatementSyntax target && target.Target == invocation;
        if (invocation.FirstAncestorOrSelf<StatementSyntax>() is null
            || invocation.Parent is AssignmentStatementSyntax assignment && assignment.Value != invocation && !assignmentTarget
            || invocation.Arguments is not { CloseParen: { IsMissing: true } close, Arguments: { Count: > 0 } arguments }
            || arguments[^1].LastToken() is not { IsMissing: false }
            || !close.Diagnostics.Any(d => d.Id == "E2029" && d.Message.StartsWith("',' or ')'", StringComparison.Ordinal))
                && SeparatorTakenAt(invocation) is null
            || TokensAfter(arguments[^1], 1) is not [var next]
            || next.Kind is SyntaxKind.CommaToken or SyntaxKind.CloseParenToken or SyntaxKind.DotToken or SyntaxKind.EndOfFileToken
            || IsUndeclaredChain(invocation.Expression, null, scope))
            return;
        var callee = compilation.GetSymbol(invocation.Expression is MemberAccessExpressionSyntax access ? access.Name : invocation.Expression);
        // The token the arguments end at where the parser skipped it before the next one (Parser.ParseStatement,
        // ParseStatementList): a := the arguments end at, the value after it the next statement's start, taken as their comma
        // too while they are still too few; a word that ends no statement.
        int end = PositionAfter(arguments[^1]);
        SyntaxTrivia? skippedAt = next.Position != end ? SkippedTriviaAt(arguments[^1], next, end) : null;
        SyntaxTrivia? skippedAssign = skippedAt is { Text: ":=" } ? skippedAt : null;
        // A ] the arguments end at, taken as their comma with a comma right after it while they are too few, the arguments
        // after it read on and checked, as dcc64 37.0 reads them (SetLength(S ] , 2), SetLength(S ] Foo), S := Copy(S ] , 1,
        // 2): its E2035 at the bracket; TO-DO-PAS "Native Pascal: What Follows a System Routine's Extra Argument Ended at a
        // Bracket, Read as dcc64", its probes).
        SyntaxTrivia? skippedBracket = skippedAt is { Text: "]" } && !assignmentTarget ? skippedAt : null;
        bool separator = next.Kind == SyntaxKind.SemicolonToken && !assignmentTarget || next.Kind == SyntaxKind.ColonEqualsToken
            || skippedAssign is not null || skippedBracket is not null;
        // A word that ends no statement, or a ], that a comma follows after such words (CommaAfterWords: WriteLn(1 ] , J), where
        // a System routine's arguments end at it: Write's read on after the comma (ParseOptions.ArgumentsGoOn), another's that
        // are as many as it takes skip the comma too (ParseOptions.CommaAfterWords), as dcc64 37.0 reads them (TO-DO-PAS
        // "Native Pascal: A System Routine's Extra Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes).
        SyntaxTrivia? wordBeforeComma = skippedAt is { } word && CommaAfterWords(word) ? word : null;
        if (callee is RoutineSymbol { Intrinsic: var intrinsic and not Intrinsic.None })
        {
            if (intrinsic is Intrinsic.Write or Intrinsic.WriteLn or Intrinsic.Read or Intrinsic.ReadLn)
            {
                if (wordBeforeComma is { } goesOn) compilation.ForceError(goesOn.Source, goesOn.Position, ParseOptions.ArgumentsGoOn);
                return;
            }
            bool tooFew = arguments.Count < (intrinsic == Intrinsic.Copy ? 2 : IntrinsicArity(intrinsic).Min);
            if (!clean && !tooFew) return;
            if (wordBeforeComma is { } skippedWith && !tooFew && !assignmentTarget && SeparatorTakenAt(invocation) is null)
            {
                compilation.ForceError(skippedWith.Source, skippedWith.Position, ParseOptions.CommaAfterWords);
                return;
            }
            if (tooFew && separator && invocation.Parent is ExpressionStatementSyntax or AssignmentStatementSyntax
                && !SetLengthOfArrayAlone(invocation)
                && (intrinsic == Intrinsic.SetLength || LastArgument(intrinsic, []) != -1)
                && !(intrinsic is Intrinsic.Include or Intrinsic.Exclude
                    && (compilation.GetType(arguments[0].Expression) is not { } set || TypeRelations.Root(set).TypeKind != TypeKind.Set)))
            {
                if ((skippedAssign ?? skippedBracket) is { } taken) compilation.ForceError(taken.Source, taken.Position, ParseOptions.SeparatorTaken);
                else compilation.ForceError(next, ParseOptions.SeparatorTaken);
                return;
            }
        }
        if (assignmentTarget || SeparatorTakenAt(invocation) is not null) return;
        // Where no System routine's call holds it, dcc64 37.0's statement ends at that token (ParseOptions.CallEndsStatement:
        // Take1(1 then, J := One(1 then, Take2(1, J := 'x')), where in one's arguments it reads on after it (WriteLn(One(1
        // then, J := Abs(1 then: the word skipped, the statement after it read).
        string expected = InSystemCall(invocation) ? "')'" : ParseOptions.CallEndsStatement;
        if (skippedAt is { } skipped) compilation.ForceError(skipped.Source, skipped.Position, expected);
        else compilation.ForceError(next, expected);
    }

    /// <summary>
    /// The token skipped at <paramref name="position"/> before <paramref name="next"/>, the first token after <paramref
    /// name="after"/> the parser took, in its leading trivia or a missing token's between them (ForceCallClose: I := Abs(1
    /// ] ) ) if, the bracket, the parenthesis and the second skipped before the block's end made up there; TO-DO-PAS
    /// "Native Pascal: A Statement Word After a Bracket and What Else a System Routine's Extra Argument Leaves, as
    /// dcc64"); null where none is.
    /// </summary>
    static SyntaxTrivia? SkippedTriviaAt(SyntaxNode after, SyntaxToken next, int position)
    {
        if (after.LastToken() is not { } last) return null;
        SyntaxNode root = after;
        while (root.Parent is { } parent) root = parent;
        bool past = false;
        foreach (var token in root.DescendantTokens())
        {
            if (!past)
            {
                past = token == last;
                continue;
            }
            foreach (var trivia in token.LeadingTrivia)
                if (trivia.Kind == SyntaxKind.SkippedTokensTrivia && trivia.Position == position && trivia.Source == next.Source)
                    return trivia;
            if (token == next) break;
        }
        return null;
    }

    /// <summary>
    /// Whether a word that ends no statement, or a ], that a call's arguments end at (ForceCallClose) is followed by a comma,
    /// after the other such words after it (WriteLn(1 ] , J), WriteLn(1 then ] , J)), as the source has them.
    /// </summary>
    static bool CommaAfterWords(SyntaxTrivia word)
    {
        var source = word.Source;
        var text = source.Text;
        bool skipped = false;
        for (int at = word.Position; at < text.Length; at = PositionAfter(source, at + TokenSpanAt(source, at).Length))
        {
            var token = text.Substring(at, TokenSpanAt(source, at).Length);
            if (token == ",") return skipped;
            if (token != "]" && token.ToLowerInvariant() is not ("then" or "do" or "of" or "to" or "until")) return false;
            skipped = true;
        }
        return false;
    }

    /// <summary>
    /// Whether a call is a System routine's that dcc64 37.0 compiles itself (Abs, Ord, WriteLn, Delete), or an argument of one
    /// in its statement (WriteLn(One(1 then): dcc64 reads on past the token such a call's arguments end at, their parenthesis
    /// missing (ForceCallClose), as its probes show (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List After
    /// an Error, Further, as dcc64").
    /// </summary>
    bool InSystemCall(InvocationExpressionSyntax invocation)
    {
        InvocationExpressionSyntax outer = invocation;
        for (SyntaxNode? node = invocation; node?.Parent is { } parent && node is not StatementSyntax; node = parent)
            if (parent is InvocationExpressionSyntax call && node == call.Arguments) outer = call;
        var name = outer.Expression is MemberAccessExpressionSyntax access ? access.Name : outer.Expression;
        return compilation.GetSymbol(name) is RoutineSymbol { Intrinsic: not Intrinsic.None };
    }

    /// <summary>
    /// A dynamic array's SetLength given the array alone (SetLength(A;), whose "')' expected" dcc64 37.0's parser gives
    /// before its E2035, which it leaves out (ForceCallClose, EndedCallAt).
    /// </summary>
    bool SetLengthOfArrayAlone(InvocationExpressionSyntax invocation) =>
        invocation.Arguments.Arguments is [var only]
        && compilation.GetSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.SetLength }
        && compilation.GetType(only.Expression) is { } type && TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray;

    /// <summary>
    /// A call of Write or WriteLn whose arguments end at a token that is no comma or closing parenthesis, their parenthesis
    /// missing, the last of them a value it does not write (WriteLn(P; of a pointer P, Write(R   I := 1 of a record R): dcc64
    /// 37.0 gives its E2054 alone there, not its "',' or ')' expected", and reads on from that token as after it, as its probes
    /// show (TO-DO-PAS "Native Pascal: New(P; and WriteLn(X; Read as dcc64 Reads Them"). An error forced at that token
    /// (ParseOptions.ArgumentsEndQuietly), which the parser then does not report; in the second parse, that token, where
    /// dcc64 counts an error more toward its limit (E2226: WriteLn(P; in each of many routines, E2226 at the 51st).
    /// </summary>
    SyntaxToken? QuietCallClose(SyntaxNode call)
    {
        if (call is not InvocationExpressionSyntax { Arguments: { CloseParen: { IsMissing: true } close, Arguments: [.., var last] } }
            || TokensAfter(last, 1) is not [{ IsMissing: false } next])
            return null;
        if (compilation.ForcedExpectation(next.Source, next.Position) == ParseOptions.ArgumentsEndQuietly) return next;
        if (close.Diagnostics.Any(d => d.Id == "E2029" && d.Message.StartsWith("',' or ')'", StringComparison.Ordinal)))
            compilation.ForceError(next, ParseOptions.ArgumentsEndQuietly);
        return null;
    }

    /// <summary>
    /// The first semicolon forced as the comma before a System routine's next argument (SeparatorsTaken), null for a call
    /// without one.
    /// </summary>
    SyntaxTrivia? SeparatorTakenAt(InvocationExpressionSyntax invocation) =>
        SeparatorsTaken(invocation) is [var (_, first), ..] ? first : null;

    /// <summary>
    /// The semicolons forced as the commas before a System routine's next arguments (ForceCallClose, ParseOptions.SeparatorTaken)
    /// in a call's arguments, in the main source's or a used unit's second parse, each skipped before the comma the parser made
    /// up, with the index of the argument before it (FillChar(B; J; J := 'x';: after 0 and 1); empty for any other call.
    /// </summary>
    List<(int Index, SyntaxTrivia Separator)> SeparatorsTaken(InvocationExpressionSyntax invocation)
    {
        var found = new List<(int, SyntaxTrivia)>();
        var arguments = invocation.Arguments.Arguments;
        for (int i = 0; i < arguments.SeparatorCount; i++)
            if (TakenSeparator(arguments.GetSeparator(i)) is { } separator) found.Add((i, separator));
        return found;
    }

    /// <summary>
    /// The semicolon, an assignment's :=, or a ], skipped before a comma the parser made up where it was taken as one
    /// (SeparatorsTaken); null for another token.
    /// </summary>
    SyntaxTrivia? TakenSeparator(SyntaxToken? comma)
    {
        if (comma is not { IsMissing: true }) return null;
        foreach (var trivia in comma.LeadingTrivia)
            if (trivia.Kind == SyntaxKind.SkippedTokensTrivia && trivia.Text is ";" or ":=" or "]"
                && compilation.ForcedExpectation(trivia.Source, trivia.Position) == ParseOptions.SeparatorTaken)
                return trivia;
        return null;
    }

    /// <summary>
    /// Where a call's arguments end at a token an error was forced at (ForceCallClose), or where they end after a semicolon
    /// taken as their comma (SeparatorTakenAt: FillChar(B; then J := 0; E2035 at :=), in the main source's or a used unit's
    /// second parse: that token's position, where dcc64 37.0 checks the call, its errors there before that error (Pass:
    /// endedCalls); null for any other call, and for a dynamic array's SetLength given the array alone, which dcc64 never
    /// checks (SetLengthOfArrayAlone, its argument bound).
    /// </summary>
    int? EndedCallAt(InvocationExpressionSyntax invocation)
    {
        if (invocation.Arguments is not { CloseParen.IsMissing: true, Arguments: { Count: > 0 } arguments }
            || arguments[^1].LastToken() is not { IsMissing: false } || arguments[^1].Source is not { } source
            || SetLengthOfArrayAlone(invocation))
            return null;
        int at = PositionAfter(arguments[^1]);
        return at < source.Length && source.Text[at] is not (',' or ')' or '.')
            && (compilation.WasForced(source, at) || SeparatorTakenAt(invocation) is not null) ? at : null;
    }

    /// <summary>
    /// Where a bound System routine's arguments end at the comma before one beyond its last, an error forced there
    /// (Binder.Intrinsics.cs' LastArgument: Delete(S, 1, 'x', 2)), in the main source's or a used unit's second parse: that
    /// comma's position, where dcc64 37.0 checks the arguments before its "')' expected", which their errors there then leave
    /// out (E2008 for 'x' alone; its probes of Delete, Insert, SetLength of a string, FillChar, Copy, Val and Inc; TO-DO-PAS "Native
    /// Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64"); null for another call, and for
    /// Include's, Exclude's and Str's, whose "')' expected" comes first.
    /// </summary>
    int? ExtraArgumentAt(InvocationExpressionSyntax invocation)
    {
        if (invocation.Arguments is not { CloseParen.IsMissing: true, Arguments: { Count: > 0 } arguments }
            || arguments[^1].LastToken() is not { IsMissing: false } || arguments[^1].Source is not { } source
            || compilation.GetSymbol(invocation.Expression) is not RoutineSymbol { Intrinsic: var intrinsic }
            || intrinsic is Intrinsic.None or Intrinsic.Include or Intrinsic.Exclude or Intrinsic.Str
            || intrinsic != Intrinsic.SetLength && LastArgument(intrinsic, []) < 0)
            return null;
        int at = PositionAfter(arguments[^1]);
        return at < source.Length && source.Text[at] == ',' && compilation.WasForced(source, at) ? at : null;
    }

    /// <summary>
    /// Where a bound System routine's arguments end at the comma before one beyond its last, an error forced there (as
    /// ExtraArgumentAt finds it, Str's too), the errors more than its "')' expected" that dcc64 37.0 counts toward E2226
    /// there besides its E2066 after the comma (Binder.Intrinsics.cs' AfterForcedComma), recorded for ReportSyntaxErrors
    /// (extraArgumentCommas): two for a procedure's call that is the statement, one for a function's in a value (TO-DO-PAS
    /// "Native Pascal: What Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes: Delete(S, 1, 'x',
    /// 2) and Str(J, 'x', 2) in each of many routines, E2226 in the 21st, Delete(S, 1, 2, 3) and Str(J, SS, 1) in the 26th, J
    /// := Length(S, 1) in the 34th, far or near).
    /// </summary>
    void CountExtraArgument(InvocationExpressionSyntax invocation)
    {
        if (invocation.Arguments is not { CloseParen.IsMissing: true, Arguments: { Count: > 0 } arguments }
            || arguments[^1].LastToken() is not { IsMissing: false } || arguments[^1].Source is not { } source
            || compilation.GetSymbol(invocation.Expression) is not RoutineSymbol { Intrinsic: var intrinsic }
            || intrinsic is Intrinsic.None or Intrinsic.Include or Intrinsic.Exclude
            || intrinsic != Intrinsic.SetLength && LastArgument(intrinsic, []) < 0)
            return;
        int at = PositionAfter(arguments[^1]);
        // None where dcc64 reads on after the value it reads after the comma (extraArgumentsReadOn).
        if (at < source.Length && source.Text[at] == ',' && compilation.WasForced(source, at))
            extraArgumentCommas[(source, at)] = extraArgumentsReadOn.Contains((source, at)) ? 0
                : (invocation.Parent is ExpressionStatementSyntax ? 2 : 1) - (extraArgumentsShown.Contains((source, at)) ? 1 : 0);
    }

    /// <summary>
    /// The positions of the tokens calls end at (EndedCallAt, ExtraArgumentAt), and of a statement's expression's token after it
    /// that ends no statement (BindExpressionStatement), by their sources, whose errors come before the syntax error there (Pass).
    /// </summary>
    readonly HashSet<(SourceText Source, int Position)> endedCalls = [];

    /// <summary>
    /// Whether a call's argument is a parenthesized type's name whose parenthesis an error was forced at (ForceArgumentCut:
    /// (TT).Y), in the main source's second parse: dcc64 37.0 checks nothing of the call (WriteLn((TT).Y) and Take(1,
    /// (TT).Y, 2) "'(' expected but ')' found" alone), which the binder binds without its diagnostics. Not a parenthesis
    /// whose value ends at another error forced after it, the comma before a System routine's argument beyond its last
    /// (WriteLn((Length(S, 1))): its own reading, Binder.Intrinsics.cs' AfterForcedComma; TO-DO-PAS "Native Pascal: An
    /// Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64").
    /// </summary>
    bool ForcedTypeParenthesis(InvocationExpressionSyntax invocation) =>
        invocation.Arguments.CloseParen.IsMissing && invocation.Arguments.Arguments.Any(argument =>
            argument.Expression is ParenthesizedExpressionSyntax { CloseParen.IsMissing: true, Expression: var inner } && inner.Source is { } source
            && compilation.ForcedExpectation(source, PositionAfter(inner)) == "'('");

    /// <summary>
    /// In a call's argument, the first member access of a value of a type without members (X.Y, (X).Y of an Integer X; its
    /// E2671, Binder.Bodies.cs' memberless), which dcc64 37.0 reads as it reads a cut there (ForceArgumentCut: the call ended
    /// at the dot, "',' or ')' expected" at the name after it, within 10 columns of the E2671, the statements after it
    /// skipped; TO-DO-PAS "Native Pascal: (X).Y of an Integer or a Type's Name in a Call's Arguments, as dcc64", its probes),
    /// no deeper than FindCut looks; null where none is. Not in a statement's own parts, where dcc64 reads on after it (J :=
    /// X.Y).
    /// </summary>
    MemberAccessExpressionSyntax? FindMemberlessCut(ExpressionSyntax node) => node switch
    {
        BinaryExpressionSyntax binary => FindMemberlessCut(binary.Left) ?? FindMemberlessCut(binary.Right),
        UnaryExpressionSyntax unary => FindMemberlessCut(unary.Operand),
        MemberAccessExpressionSyntax access when memberless.Contains(access) => access,
        MemberAccessExpressionSyntax access => FindMemberlessCut(access.Expression),
        InvocationExpressionSyntax invocation => FindMemberlessCut(invocation.Expression),
        IndexExpressionSyntax index => FindMemberlessCut(index.Expression),
        DereferenceExpressionSyntax dereference => FindMemberlessCut(dereference.Expression),
        _ => null,
    };

    /// <summary>
    /// A call's last argument before a cut's dot in the main source's second parse (the call's parenthesis missing, an error
    /// forced at the name after the dot: CutAfterCall's), of a value of a type without members (MemberlessValue): its E2671 at
    /// that name, dcc64 37.0's reading at the dot, as it reports it before the call's own errors, which then fall within 10
    /// columns of it (Take(1, (X).Y, 2) E2671 alone; FindMemberlessCut).
    /// </summary>
    void ReportMemberlessCut(InvocationExpressionSyntax invocation, ExpressionSyntax last, ExpressionInfo value)
    {
        if (!invocation.Arguments.CloseParen.IsMissing || value.IsError || value.Unit is not null || value.Type is not { } type
            || !MemberlessValue(type, value.IsType) || ForcedNameAfter(last) is not { } cut)
            return;
        Reading(new ReadingPosition(last.Source!, cut.Dot), () => Report(BindingErrors.HelperTypeQualifier(last.Source!, cut.Name)));
    }

    /// <summary>
    /// A statement's header that a cut ended in the main source's second parse after a value of a type without members
    /// (ForceHeaderCut's FindMemberlessCut: if (X).Y = 1 then of an Integer X, the header (X)), bound without its diagnostics:
    /// dcc64 37.0's E2671 at the name after the dot, its reading at the dot, before the header's own checks, which it gives
    /// none of where they would be after it (an if's or a while's E2012 for X). Whether it is one.
    /// </summary>
    bool ReportMemberlessHeader(ExpressionSyntax header, Scope scope)
    {
        if (ForcedNameAfter(header) is not { } cut) return false;
        // The operand the dot follows: the header's last (X of I + X.Y > 0, the header I + X).
        var operand = header;
        while (operand is BinaryExpressionSyntax or UnaryExpressionSyntax)
            operand = operand is BinaryExpressionSyntax binary ? binary.Right : ((UnaryExpressionSyntax)operand).Operand;
        quiet++;
        var value = BindExpression(operand, scope);
        quiet--;
        if (value.IsError || value.Unit is not null || value.Type is not { } type || !MemberlessValue(type, value.IsType)) return false;
        Reading(new ReadingPosition(header.Source!, cut.Dot), () => Report(BindingErrors.HelperTypeQualifier(header.Source!, cut.Name)));
        return true;
    }

    /// <summary>
    /// In the main source's second parse, a dot right after a node and the name after it an error was forced at (a cut's:
    /// Parser's AtCut, CutAfterCall): the dot's position and the name's span; null where there is none.
    /// </summary>
    (int Dot, TextSpan Name)? ForcedNameAfter(ExpressionSyntax node)
    {
        if (node.LastToken() is not { IsMissing: false } || node.Source is not { } source) return null;
        int dot = PositionAfter(node);
        var text = source.Text;
        if (dot + 1 >= text.Length || text[dot] != '.' || text[dot + 1] == '.') return null;
        int name = PositionAfter(source, dot + 1), end = name;
        if (!compilation.WasForced(source, name)) return null;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        return (dot, new TextSpan(name, Math.Max(end - name, 1)));
    }

    /// <summary>
    /// A cut in a parenthesized expression (FindCut) in a statement: dcc64 37.0's "')' expected" at the name after the dot,
    /// from which it reads on as from a cut in a call's arguments (ForceArgumentCut: I := (Lost.Y) as from an error forced
    /// in a statement, if (Lost.Y) then as after a cut in the header; TO-DO-PAS "Native Pascal: E2029 and the Statements
    /// dcc64 Skips After a Name Reported Undeclared", its probes).
    /// </summary>
    void ForceParenthesizedCut(ParenthesizedExpressionSyntax parenthesized, Scope scope)
    {
        if (parenthesized.FirstAncestorOrSelf<StatementSyntax>() is null || FindCut(parenthesized.Expression, null, scope) is not { } cut) return;
        var name = cut.Name.FirstToken()!;
        if (!compilation.ForceError(name, "')'"))
            Reading(At(name), () => Report(name, (s, t) => AsterErrors.Expected(s, t, "')'", DescribeToken(name))));
    }

    /// <summary>
    /// Where dcc64 37.0's reading is at a cut that ends the call a routine's name is the callee of (ForceArgumentCut), in the
    /// main source's second parse: at the name after the dot after the call's last argument, its parenthesis missing, an
    /// error forced at that name (Parser's AtCut), before that error, which the call's then leaves out (Take(1, Lost.   Y, 2)
    /// E2035 after Lost's E2003 where blanks put Y more than 10 columns after it, the E2029 at Y left out; TO-DO-PAS "Native
    /// Pascal: (X).Y With Y Far Along the Line, as dcc64", its probes): the position just before the name. At the token a
    /// call's arguments end at (EndedCallAt), that token's. Null for any other call.
    /// </summary>
    ReadingPosition? CutAfterCall(SyntaxToken name)
    {
        for (var node = name.Parent; node is not null; node = node.Parent)
        {
            if (node is ArgumentListSyntax) return null;
            if (node is not InvocationExpressionSyntax invocation) continue;
            if (CalleeName(invocation.Expression)?.Token != name && invocation.Expression.LastToken() != name) return null;
            if (EndedCallAt(invocation) is { } ended) return new ReadingPosition(invocation.Source!, ended);
            if (!invocation.Arguments.CloseParen.IsMissing || invocation.Arguments.Arguments.Count == 0) return null;
            var last = invocation.Arguments.Arguments[^1];
            if (last.LastToken() is not { IsMissing: false }) return null;
            var source = last.Source!;
            int dot = PositionAfter(last);
            if (dot + 1 >= source.Length || source.Text[dot] != '.' || source.Text[dot + 1] == '.') return null;
            int after = PositionAfter(source, dot + 1);
            return compilation.WasForced(source, after) ? new ReadingPosition(source, after - 1) : null;
        }
        return null;
    }

    /// <summary>
    /// A type's name that is no class's as a value (B := TRec, I := TEnum, P := TPtr, I := Integer; an operator's left operand
    /// in an assignment's value or an if's or a while's condition, if TRec = R then; its right one in an assignment's value,
    /// B := R = TRec), which dcc64 37.0 reads as a typecast whose parenthesis is missing (TO-DO-PAS "Native Pascal: A Type's
    /// Name as a Value Read as dcc64 Reads a Typecast Missing Its Parenthesis", its probes): "'(' expected" at the token
    /// after the name, forced there (ForceError; reported here where it cannot be), which the second parse skips, the
    /// expression ending at the name (the parser's TypecastSkip), an end there not skipped. Where dcc64's reading is when it
    /// checks what the name ends, in the main source's second parse: just before the token after the skipped one, before
    /// the parser's error there (B := TRec; then I on the next line: E2010 'Boolean' and 'TRec' at I, its E2066 left out);
    /// at a word not skipped, after its error. In the first parse at the token after the name; null for any other node.
    /// </summary>
    ReadingPosition? TypecastWithoutParenthesis(ExpressionSyntax node, ExpressionInfo info)
    {
        if (node is not IdentifierNameSyntax || info.IsError || !info.IsType || info.Type is not { } type || node.Source is not { } source
            || TypeRelations.Root(type).TypeKind is not (TypeKind.Record or TypeKind.Enumeration or TypeKind.Pointer or TypeKind.Integer
                or TypeKind.Boolean or TypeKind.Char or TypeKind.Real or TypeKind.Subrange)
            || TokensAfter(node, 1) is not [var next])
            return null;
        int at = PositionAfter(node);
        if (compilation.WasForced(source, at)) return next.Position == at ? At(next) : new ReadingPosition(source, next.Position - 1);
        if (next.Kind == SyntaxKind.OpenParenToken) return null;
        if (!compilation.ForceError(next, "'('")) Reading(At(next), () => Report(next, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(next))));
        return At(next);
    }

    /// <summary>
    /// Whether an assignment's target is a call that a cut ended (CutAfterCall, ForcedTypeParenthesis), in the main source's
    /// second parse, a := after the name after the cut's dot (WriteLn(X.   Y := 3), from which dcc64 37.0 reads the value,
    /// its errors reported, checking nothing of the assignment (TO-DO-PAS "Native Pascal: (X).Y With Y Far Along the Line,
    /// as dcc64", its probes: no E2064).
    /// </summary>
    bool CutTarget(ExpressionSyntax target)
    {
        if (target is not InvocationExpressionSyntax { Arguments.CloseParen.IsMissing: true } invocation || invocation.Arguments.Arguments.Count == 0)
            return false;
        return ForcedNameAfter(invocation.Arguments.Arguments[^1].Expression) is not null || ForcedTypeParenthesis(invocation);
    }

    /// <summary>
    /// The parameters a routine's call needs arguments for: those without a default (RequiredParameters), but every one where
    /// a cut ends the call or its arguments end at a token that is no closing parenthesis (CutAfterCall), as dcc64 37.0 counts
    /// them there (D(Lost.Y) and D(1; of D(A: Integer; Z: Integer = 0) E2035).
    /// </summary>
    int ParametersWanted(RoutineSymbol routine, SyntaxToken name) => CutAfterCall(name) is null ? RequiredParameters(routine) : routine.Parameters.Count;

    /// <summary>E2066 at the name after a dot that ends a statement, where dcc64 37.0's reading is, at that name.</summary>
    void ReportCut(MemberAccessExpressionSyntax cut)
    {
        var name = cut.Name.FirstToken()!;
        Reading(At(name), () => Report(name, BindingErrors.MissingOperatorOrSemicolon));
    }

    /// <summary>Where dcc64's reading has got to after a statement's part that a cut (to) ends where it is in it: at its dot; else after the part.</summary>
    ReadingPosition ViewEnd(ExpressionSyntax node, MemberAccessExpressionSyntax? to) =>
        to is not null && Contains(node, to) ? After(to.Expression) : After(node);

    /// <summary>
    /// A statement that dots end (Cuts), as dcc64 37.0 reads it: the statements its cuts make, each bound and checked in turn
    /// (an expression statement's E2014, E2035; an assignment's E2010, E2064), with E2066 at each cut's name between them.
    /// The part with the assignment's := is the assignment, the target read from its last cut on and the value up to its first.
    /// </summary>
    void BindCutStatement(ExpressionSyntax? target, ExpressionSyntax value, List<MemberAccessExpressionSyntax> cuts, Scope scope)
    {
        MemberAccessExpressionSyntax? from = null;
        int next = 0;
        if (target is not null)
        {
            for (; next < cuts.Count && Contains(target, cuts[next]); next++)
            {
                var part = BindView(target, from, cuts[next], scope);
                CheckStatementExpression(part.Syntax, part.Info, ViewEnd(target, cuts[next]), scope);
                ReportCut(cuts[next]);
                from = cuts[next];
            }
            ExpressionInfo assigned;
            ExpressionSyntax assignedSyntax;
            if (from is null)
            {
                assignmentTarget = target;
                assigned = BindExpression(target, scope);
                assignmentTarget = null;
                assignedSyntax = target;
            }
            else (assigned, assignedSyntax) = BindView(target, from, null, scope);
            var to = next < cuts.Count ? cuts[next] : null;
            var given = BindView(value, null, to, scope);
            AssignTo(assignedSyntax, assigned, given.Syntax, given.Info, ViewEnd(value, to), scope);
            if (to is null) return;
            ReportCut(to);
            from = to;
            next++;
        }
        for (; next <= cuts.Count; next++)
        {
            var to = next < cuts.Count ? cuts[next] : null;
            var part = BindView(value, from, to, scope);
            CheckStatementExpression(part.Syntax, part.Info, ViewEnd(value, to), scope);
            if (to is null) return;
            ReportCut(to);
            from = to;
        }
    }

    /// <summary>
    /// An inline variable's or constant's value among statements (<paramref name="declaration"/>), which dcc64 37.0 ends at a
    /// dot after a name no scope declares as it ends an assignment's value there (FindCut: Lost.X, Lost.X + 1, -Lost.X,
    /// (Lost).X, Lost(1).X; TO-DO-PAS "Native Pascal: A Dot After an Undeclared Name in an Inline Variable's or Constant's
    /// Value, as dcc64", its probes): the value's end forced at that dot (ForceError, ParseOptions.ValueCut), so that the
    /// second parse ends the declaration there and reads a statement from the name after it, an assignment too (const C =
    /// Lost.X := 'b'; the parser's ParseStatementList), and in that parse E2066 at that name, where dcc64's reading is, before
    /// that statement's errors, as ReportCut reports it. Not in a declaration read as an operand or where a constant's value
    /// is wanted (InlineDeclarationExpressionSyntax), nor where no name follows the dot (Lost.;, E2003 alone, as dcc64 reads
    /// it), nor in brackets or in an array constant's parentheses (the Language Reference's section 16).
    /// </summary>
    void InlineValueCut(StatementSyntax declaration, ExpressionSyntax value, Scope scope)
    {
        if (declaration.Parent is InlineDeclarationExpressionSyntax) return;
        if (FindCut(value, null, scope) is { } cut)
        {
            if (!cut.Name.FirstToken()!.IsMissing) compilation.ForceError(cut.Dot, ParseOptions.ValueCut);
            return;
        }
        if (compilation.ForcedExpectation(value.Source, PositionAfter(value)) == ParseOptions.ValueCut && NextStatementStart(declaration) is { } name)
            Reading(At(name), () => Report(name, BindingErrors.MissingOperatorOrSemicolon));
    }

    /// <summary>The first token of the statement after a statement in its list; null where none follows it there.</summary>
    static SyntaxToken? NextStatementStart(StatementSyntax statement)
    {
        if (statement.Parent is not SeparatedSyntaxList<StatementSyntax> list) return null;
        for (int i = 0; i + 1 < list.Count; i++)
            if (list[i] == statement) return list[i + 1].FirstToken();
        return null;
    }

    /// <summary>repeat's until condition, ended by dots as a statement is (Cuts): its first part the condition (CheckCondition), the others statements.</summary>
    void BindUntil(ExpressionSyntax condition, Scope scope)
    {
        var cuts = Cuts(null, condition, scope);
        if (cuts.Count == 0)
        {
            BindCondition(condition, scope);
            return;
        }
        var first = BindView(condition, null, cuts[0], scope);
        CheckCondition(first.Syntax, Called(first.Syntax, first.Info), ViewEnd(condition, cuts[0]));
        ReportCut(cuts[0]);
        for (int next = 1; next <= cuts.Count; next++)
        {
            var to = next < cuts.Count ? cuts[next] : null;
            var part = BindView(condition, cuts[next - 1], to, scope);
            CheckStatementExpression(part.Syntax, part.Info, ViewEnd(condition, to), scope);
            if (to is null) return;
            ReportCut(to);
        }
    }

    /// <summary>
    /// A statement's part as dcc64 37.0 reads it between two cuts (BindCutStatement): from a cut's name on (from, null for
    /// its start), up to a cut's dot (to, null for its end), bound as such: an operator's operand before from, and the
    /// operator, are another statement's, as are an operand after to; a cut's member access is its name alone after from,
    /// the value before its dot up to to. With the syntax that stands for it, for the checks that name or report at it.
    /// </summary>
    (ExpressionInfo Info, ExpressionSyntax Syntax) BindView(ExpressionSyntax node, MemberAccessExpressionSyntax? from, MemberAccessExpressionSyntax? to, Scope scope)
    {
        if (node == to) return BindView(to.Expression, from, null, scope);
        if (node == from) return (BindExpression(from.Name, scope), from.Name);
        bool hasFrom = from is not null && Contains(node, from);
        bool hasTo = to is not null && Contains(node, to);
        if (!hasFrom && !hasTo) return (BindExpression(node, scope), node);
        switch (node)
        {
            case BinaryExpressionSyntax binary:
                if (hasFrom && Contains(binary.Right, from!)) return BindView(binary.Right, from, to, scope);
                if (hasTo && Contains(binary.Left, to!)) return BindView(binary.Left, from, to, scope);
                var left = BindView(binary.Left, from, null, scope).Info;
                var right = BindView(binary.Right, null, to, scope).Info;
                ExpressionInfo result = default;
                Reading(ViewEnd(binary.Right, to), () => { result = BoundBinary(binary, left, right, scope); });
                return (result, binary);
            case UnaryExpressionSyntax unary:
                // The operator before a cut's name is the statement's before it (L := -Lost.Y is L := -Lost, then Y).
                if (hasFrom) return BindView(unary.Operand, from, to, scope);
                var operand = BindView(unary.Operand, null, to, scope);
                return (BoundUnary(unary, operand.Syntax, operand.Info, ViewEnd(unary.Operand, to), scope), unary);
            case MemberAccessExpressionSyntax or InvocationExpressionSyntax or IndexExpressionSyntax or DereferenceExpressionSyntax when hasTo:
                // A member access, a call, an index or a dereference after a cut's dot is the next statement's.
                return BindView(Postfixed(node), from, to, scope);
            default:
            {
                // A member access, a call, an index or a dereference after a cut's name, from which the statement's part
                // starts (Lost.O.F is Lost, then O.F; Lost.Pair(1, 'x') Lost, then Pair(1, 'x')): bound as it is, the cut's
                // member access standing for its name (cutName), as dcc64 37.0 binds it (TO-DO-PAS "Native Pascal: A Call or
                // a Member After a Name Reported Undeclared", its probes: E2010 for the call's argument or the assignment,
                // E2003 for the member's name, E2008, E2014, E2064, E2671 after a procedure's call).
                var outer = cutName;
                cutName = from;
                var info = BindExpression(node, scope);
                cutName = outer;
                return (info, node);
            }
        }
    }

    /// <summary>The member access of a cut that the statement's part being bound starts at (BindView), bound as its name alone (BindExpression).</summary>
    MemberAccessExpressionSyntax? cutName;

    /// <summary>The value a member access, a call, an index or a dereference is of.</summary>
    static ExpressionSyntax Postfixed(ExpressionSyntax node) => node switch
    {
        MemberAccessExpressionSyntax access => access.Expression,
        InvocationExpressionSyntax invocation => invocation.Expression,
        IndexExpressionSyntax index => index.Expression,
        DereferenceExpressionSyntax dereference => dereference.Expression,
        _ => node,
    };
}
