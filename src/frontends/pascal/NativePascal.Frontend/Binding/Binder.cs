// The binder (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): Aster's trees to symbols, in one pass in the order DCC
// reads the source, so that a name is declared before it is used, except where Delphi allows otherwise (a pointer type to a
// type later in its type section, a class declared forward). This file binds units, uses clauses and declarations; the
// bodies' statements and expressions are Binder.Bodies.cs's. Names are bound to symbols and the errors of names are
// reported (E2003, E2004, E2005, E2037, E2065…); types' sizes, constant values and expressions' types and overloads come
// with the tasks after it, and where a type the binder does not know yet decides what a name is (a member of an expression
// it cannot type, a with statement over one), it reports nothing rather than guess.
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

internal enum Section { Interface, Implementation, Program, Local }

internal sealed partial class Binder
{
    readonly PascalCompilation compilation;
    static readonly TypeSymbol errorType = new("?", TypeKind.Error, null);
    /// <summary>An expression with an error reported in it: nothing more is reported on it.</summary>
    static ExpressionInfo Failed => ExpressionInfo.OfValue(errorType);
    static readonly TypeSymbol undeclaredType = new("?", TypeKind.Error, null);
    /// <summary>A name no scope declares (reported undeclared now or before), its call, its index or it in parentheses: in error, and a value dcc64 37.0 cannot read a member or an element of (Binder.Cuts.cs; Dereferenced).</summary>
    static ExpressionInfo Undeclared => ExpressionInfo.OfValue(undeclaredType);

    public Binder(PascalCompilation compilation)
    {
        this.compilation = compilation;
        reported = new Flood(this);
    }

    BuiltinTypes Types => compilation.Types;

    /// <summary>
    /// A diagnostic, at the token dcc64's reading has got to (reading) where that is on a later line than npas's place for
    /// it (OnReadingLine), held where diagnostics are held, else reported through dcc64's flood control (Pass), in the
    /// declarations as in the statements.
    /// </summary>
    void Report(AsterDiagnostic diagnostic)
    {
        if (quiet != 0 || silentToRoutineEnd || checkedApart is not null) return;
        int position = diagnostic.Span.Start;
        if (reading is { } at && at.Source == diagnostic.Source)
        {
            diagnostic = OnReadingLine(diagnostic, at.Position);
            position = at.Position;
        }
        var heldDiagnostic = new HeldDiagnostic(diagnostic, position, diagnostic.Id == "E2251" ? relatedMethods : null);
        if (held is not null) held.Add(heldDiagnostic);
        else Pass(heldDiagnostic, null);
        reportedCount++;
        if (diagnostic.Severity == DiagnosticSeverity.Error) errorsReported++;
    }

    /// <summary>A diagnostic at the token that starts where dcc64's reading is (at), where that is on a later line than the diagnostic's start; else as it is.</summary>
    static AsterDiagnostic OnReadingLine(AsterDiagnostic diagnostic, int at)
    {
        var source = diagnostic.Source;
        if (at <= diagnostic.Span.Start || at >= source.Length) return diagnostic;
        if (source.GetLinePosition(at).Line <= source.GetLinePosition(diagnostic.Span.Start).Line) return diagnostic;
        var text = source.Text;
        int end = at + 1;
        if (char.IsLetterOrDigit(text[at]) || text[at] == '_')
            while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        else if (text[at] is ':' or '<' or '>' or '.' && end < text.Length && text[end] is '=' or '>' or '.') end++;
        return diagnostic with { Span = new TextSpan(at, end - at) };
    }

    /// <summary>The diagnostics the binder has reported or held, so that a check can tell whether a call's binding reported one (BindInvocation).</summary>
    int reportedCount;

    /// <summary>The errors among them (reportedCount), so that a check can tell whether a value was refused, not only warned of (Binder.Calls.cs' AssignTo).</summary>
    int errorsReported;

    /// <summary>dcc64's flood control over the statements' and calls' errors one after another (Flood, Pass).</summary>
    readonly Flood reported;

    /// <summary>Whether a flood control has let an error through, after which dcc64's flood control takes warnings too (Flood).</summary>
    bool errorAdmitted;

    /// <summary>Above 0 while the binder binds what dcc64 does not, whose diagnostics it drops: a call's arguments beyond its routines' parameters (BindArguments).</summary>
    int quiet;

    /// <summary>
    /// Whether dcc64 37.0 reports nothing more in the routine being bound, its diagnostics dropped: after Str of a type
    /// parameter's value with a precision written (Binder.Intrinsics.cs; TO-DO-PAS "Native Pascal: W1057 for Str Into a
    /// string or a WideString, and the Errors After Str of a Width and Precision"); BindRoutineBody keeps it to the routine.
    /// </summary>
    bool silentToRoutineEnd;

    /// <summary>
    /// The related methods' lines (E2494) of the E2251 being reported (Binder.Calls.cs' Best), which its held diagnostic
    /// keeps (Pass).
    /// </summary>
    IReadOnlyList<AsterDiagnostic>? relatedMethods;

    void Report(SyntaxNode at, Func<SourceText, TextSpan, AsterDiagnostic> make)
    {
        if (movedArgument is not null && at == movedArgument && movedTo is not null) Report(movedTo, make);
        else if (Switched(make(at.Source!, at.Span), at.FirstToken()?.Settings) is { } diagnostic) Report(diagnostic);
    }

    void Report(SyntaxToken at, Func<SourceText, TextSpan, AsterDiagnostic> make)
    {
        if (Switched(make(at.Source, at.Span), at.Settings) is { } diagnostic) Report(diagnostic);
    }

    // ----- Warnings' switches -----
    //
    // {$WARNINGS OFF} leaves out every warning until {$WARNINGS ON}, and {$WARN NAME ON|OFF|ERROR|DEFAULT} switches the
    // warning of that name (TO-DO-PAS "Native Pascal: Named $WARN Switches"), as dcc64 37.0 takes them where the warning is:
    // OFF leaves it out, ERROR reports it as the error of its number (E1012 for W1012), ON and DEFAULT as it is. An unknown
    // custom attribute is nothing where UNSUPPORTED_CONSTRUCT is off, and W1025 ('custom attribute', UNSUPPORTED_CONSTRUCT's)
    // where UNKNOWN_CUSTOM_ATTRIBUTE is, as dcc64's.

    /// <summary>The names of the warnings npas reports, by their numbers, as {$WARN} names them.</summary>
    static readonly Dictionary<string, string> warningNames = new(StringComparer.Ordinal)
    {
        ["W1000"] = "SYMBOL_DEPRECATED", ["W1001"] = "SYMBOL_LIBRARY", ["W1002"] = "SYMBOL_PLATFORM", ["W1003"] = "SYMBOL_EXPERIMENTAL",
        ["W1004"] = "UNIT_LIBRARY", ["W1005"] = "UNIT_PLATFORM", ["W1006"] = "UNIT_DEPRECATED", ["W1007"] = "UNIT_EXPERIMENTAL",
        ["W1010"] = "HIDDEN_VIRTUAL", ["W1012"] = "BOUNDS_ERROR", ["W1014"] = "STRING_CONST_TRUNCED",
        ["W1015"] = "FOR_LOOP_VAR_VARPAR", ["W1018"] = "CASE_LABEL_RANGE", ["W1021"] = "COMPARISON_FALSE",
        ["W1022"] = "COMPARISON_TRUE", ["W1023"] = "COMPARING_SIGNED_UNSIGNED", ["W1024"] = "COMBINING_SIGNED_UNSIGNED",
        ["W1025"] = "UNSUPPORTED_CONSTRUCT", ["W1036"] = "USE_BEFORE_DEF", ["W1037"] = "FOR_VARIABLE",
        ["W1050"] = "WIDECHAR_REDUCED", ["W1055"] = "TYPEINFO_IMPLICITLY_ADDED", ["W1057"] = "IMPLICIT_STRING_CAST",
        ["W1058"] = "IMPLICIT_STRING_CAST_LOSS", ["W1061"] = "CVT_WCHAR_TO_ACHAR", ["W1062"] = "CVT_NARROWING_STRING_LOST",
        ["W1073"] = "COMBINING_SIGNED_UNSIGNED64", ["W1074"] = "UNKNOWN_CUSTOM_ATTRIBUTE",
    };

    /// <summary>A diagnostic as the warnings' switches in force where it is make it: as it is, an error, or null where it is left out.</summary>
    static AsterDiagnostic? Switched(AsterDiagnostic diagnostic, CompilerSettings? settings)
    {
        if (settings is null || diagnostic.Severity != DiagnosticSeverity.Warning) return diagnostic;
        if (settings.Option("WARNINGS") == "OFF") return null;
        if (diagnostic.Id == "W1074")
        {
            if (settings.Warn("UNSUPPORTED_CONSTRUCT") == "OFF") return null;
            if (settings.Warn("UNKNOWN_CUSTOM_ATTRIBUTE") == "OFF")
                diagnostic = BindingErrors.UnsupportedFeature(diagnostic.Source, diagnostic.Span, "custom attribute");
        }
        if (!warningNames.TryGetValue(diagnostic.Id, out var name)) return diagnostic;
        return settings.Warn(name) switch
        {
            "OFF" => null,
            "ERROR" => diagnostic with { Id = "E" + diagnostic.Id.Substring(1), Severity = DiagnosticSeverity.Error },
            _ => diagnostic,
        };
    }

    // ----- Where dcc64 reports a call's errors -----
    //
    // dcc64 37.0 reports an error where its reading of the source has got to when it finds it (TO-DO-PAS "Native Pascal:
    // Diagnostics' Lines in a Call Over Several Lines"): an argument's (E2010, E2033, E2197, E2008, E2054, E2064, W1012) on
    // the line of the token after the argument, its comma or the call's closing parenthesis; a call's own (E2035, E2250,
    // E2251) and a typecast's (E2089) on the line of the closing parenthesis; an argument beyond the parameters (E2034) at
    // the argument. npas reports each at the argument, the routine's name or the typecast, as before, where that is on
    // dcc64's line, and at dcc64's token where the call goes on to a later line.

    /// <summary>The argument whose errors CheckValueFor reports at the token after it, while it checks one (CheckArgumentValue).</summary>
    SyntaxNode? movedArgument;
    SyntaxToken? movedTo;

    static int LineOf(SyntaxToken token) => token.Source.GetLinePosition(token.Position).Line;

    /// <summary>The token after a call's argument: its comma, or the closing parenthesis after the last one; null for an expression that is no argument of a parenthesized call.</summary>
    static SyntaxToken? TokenAfter(SyntaxNode argument)
    {
        if (argument.Parent is not ArgumentSyntax item || item.Parent is not SeparatedSyntaxList<ArgumentSyntax> list
            || list.Parent is not ArgumentListSyntax arguments) return null;
        for (int i = 0; i < list.Count; i++)
            if (list[i] == item) return i < list.SeparatorCount ? list.GetSeparator(i) : arguments.CloseParen;
        return null;
    }

    /// <summary>
    /// The compiler's settings where dcc64 37.0's reading has got to when it has read an expression and the parentheses
    /// around it: the next token's, past those parentheses (Take({$T+}@I{$T-}) and Take(({$T+}@I){$T-}) read @I under
    /// {$T-}, Take(@I{$T+}) under {$T+}; TO-DO-PAS "Native Pascal: {$T+} and the Type of @X", its probes); the expression's
    /// last token's where no token follows it.
    /// </summary>
    static CompilerSettings SettingsAfter(SyntaxNode expression)
    {
        while (expression.Parent is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized;
        return NextToken(expression)?.Settings ?? expression.LastToken()?.Settings ?? CompilerSettings.Default;
    }

    /// <summary>The token after a node's last in its tree, missing ones included; null where none follows it.</summary>
    static SyntaxToken? NextToken(SyntaxNode syntax)
    {
        for (var child = syntax; child.Parent is { } parent; child = parent)
        {
            bool after = false;
            for (int i = 0; i < parent.SlotCount; i++)
            {
                var slot = parent.GetSlot(i);
                if (!after)
                {
                    after = ReferenceEquals(slot, child);
                    continue;
                }
                if (slot is SyntaxToken token) return token;
                if (slot is SyntaxNode node && node.FirstToken() is { } first) return first;
            }
        }
        return null;
    }

    /// <summary>
    /// The span of the token of the source right after a token, given the tree's next token (NextToken): that token's, or, where
    /// the parser skipped the source's (an error forced there), the skipped token's among its leading trivia.
    /// </summary>
    static TextSpan TokenSpanAfter(SyntaxToken token, SyntaxToken next)
    {
        int at = PositionAfter(token.Source, token.Span.End);
        if (next.Position != at)
            foreach (var trivia in next.LeadingTrivia)
                if (trivia.Kind == SyntaxKind.SkippedTokensTrivia && trivia.Position == at && trivia.Text.Length > 0)
                    return new TextSpan(at, trivia.Text.Length);
        return next.Span;
    }

    /// <summary>The token after a call's argument (TokenAfter), where it is on a later line than the argument's start; null where it is on that line.</summary>
    static SyntaxToken? ArgumentEnd(SyntaxNode argument) =>
        TokenAfter(argument) is { } end && argument.FirstToken() is { } first && LineOf(end) > LineOf(first) ? end : null;

    /// <summary>The closing parenthesis of the call a routine's name (or a procedural value's last token) is the callee of; null for a name that is called without parentheses.</summary>
    static SyntaxToken? CallClose(SyntaxToken name)
    {
        for (var node = name.Parent; node is not null; node = node.Parent)
        {
            if (node is ArgumentListSyntax) return null;
            if (node is not InvocationExpressionSyntax invocation) continue;
            if (CalleeName(invocation.Expression)?.Token != name && invocation.Expression.LastToken() != name) return null;
            return invocation.Arguments.CloseParen;
        }
        return null;
    }

    /// <summary>The closing parenthesis of a name's call (CallClose), where it is on a later line than the name; null where it is on that line.</summary>
    static SyntaxToken? CallEnd(SyntaxToken name) => CallClose(name) is { } close && LineOf(close) > LineOf(name) ? close : null;

    /// <summary>
    /// An argument's error at the argument, or at the token after it where that is on a later line (ArgumentEnd); dcc64's
    /// reading at that token (reading). Where a semicolon taken as a comma follows the argument (Binder.Cuts.cs'
    /// SeparatorsTaken), at that semicolon so (Delete(1; then J := 1;: E2008 at the semicolon, as dcc64 37.0 reports it). An
    /// argument that ends in a statement read as its operand, the call's parenthesis missing after it (the parser's
    /// ParseArgumentList after a bracket a System routine's arguments took), at the token after the statement, as dcc64 37.0
    /// reports it (WriteLn(Abs(Length(S, 1] case I of 1: ; end;: E2054 at the semicolon; TO-DO-PAS "Native Pascal: The
    /// Parser's Last Forms After a Bracket, as dcc64", its probes).
    /// </summary>
    void ReportArgument(SyntaxNode argument, Func<SourceText, TextSpan, AsterDiagnostic> make)
    {
        var saved = reading;
        var after = TokenAfter(argument);
        if (TakenSeparator(after) is { } separator)
        {
            reading = new ReadingPosition(separator.Source, separator.Position);
            if (argument.FirstToken() is { } first && separator.Source.GetLinePosition(separator.Position).Line > LineOf(first))
                Report(make(separator.Source, separator.Span));
            else Report(argument, make);
            reading = saved;
            return;
        }
        if (after is { IsMissing: true } && argument is InlineDeclarationExpressionSyntax
                or BinaryExpressionSyntax { OperatorToken.IsMissing: true, Right: InlineDeclarationExpressionSyntax }
            && TokensAfter(argument, 1) is [var statementEnd])
        {
            reading = At(statementEnd);
            Report(statementEnd, make);
            reading = saved;
            return;
        }
        reading = after is not null ? At(after) : saved;
        if (ArgumentEnd(argument) is { } end) Report(end, make);
        else Report(argument, make);
        reading = saved;
    }

    /// <summary>
    /// A call's error (E2035, E2250, E2251) at the routine's name, or at the call's closing parenthesis where that is on a later
    /// line (CallEnd); dcc64's reading at that parenthesis. None where the parser made that parenthesis up: dcc64's reading
    /// stopped at the syntax error before it, and it never checks the call (P([1..3], X) of an open array; ForceError); but
    /// where a cut ended the call (CutAfterCall), at the name, dcc64's reading at the cut's dot.
    /// </summary>
    void ReportCall(SyntaxToken name, Func<SourceText, TextSpan, AsterDiagnostic> make)
    {
        // A call a cut ends, its parenthesis missing, is checked as dcc64 37.0 checks it there, where its reading is at the
        // dot (Binder.Cuts.cs' CutAfterCall).
        var cut = CutAfterCall(name);
        if (cut is null && CallClose(name) is { IsMissing: true }) return;
        var saved = reading;
        reading = cut ?? (CallClose(name) is { } close ? At(close) : saved);
        if (cut is null && CallEnd(name) is { } end) Report(end, make);
        else Report(name, make);
        reading = saved;
    }

    // ----- A call's errors in dcc64's order, and its flood control -----
    //
    // dcc64 37.0 reads a call's arguments one by one and checks each against its routine's parameter as it has read it, so
    // that an argument's errors come after those of the arguments before it, and before the next one's (Pair('a', Missing):
    // E2010, then E2003); an argument in error is passed over, and each wrong argument is reported (TO-DO-PAS "Native
    // Pascal: Diagnostics After an Error as dcc64 Gives Them"). npas binds the arguments first (BindArguments), holding each
    // one's diagnostics (held), and reports them with its checks (Binder.Calls.cs, ResolveAlone). dcc64 also leaves out an
    // error at most 10 columns after the last one it reported on the line, where its reading has got to (an argument's error
    // at the token after the argument, a call's at its closing parenthesis, an operator's at the token after its right
    // operand, an assignment's at the token after its value, E2003 at the name): Pair('a', 'b') is one E2010, Pair(Missing)
    // E2003 alone, Three(1, 'b') no E2035, X := Missing + Gone E2003 for Missing alone. npas leaves them out within a call
    // and within a statement (Flood), and over the statements and declarations one after another (reported): X := 'a';
    // X := Gone is E2010 alone.

    /// <summary>The diagnostics reported while an argument is bound (BindArguments) or a call's check made (Holding), held to be reported in dcc64's order (Pass).</summary>
    List<HeldDiagnostic>? held;

    /// <summary>The lists of diagnostics held now (Holding), the innermost last, held among them.</summary>
    readonly List<List<HeldDiagnostic>> holdings = [];

    /// <summary>Where dcc64's reading of the source has got to for the diagnostic being reported, where that is not where npas reports it (ReportArgument, ReportCall, Reading).</summary>
    ReadingPosition? reading;

    readonly record struct ReadingPosition(SourceText Source, int Position);

    static ReadingPosition At(SyntaxToken token) => new(token.Source, token.Position);

    /// <summary>dcc64's reading at the token after a node (PositionAfter).</summary>
    ReadingPosition After(SyntaxNode node) => new(node.Source!, PositionAfter(node));

    /// <summary>dcc64's reading at the token after a token (PositionAfter).</summary>
    static ReadingPosition After(SyntaxToken token) => new(token.Source, PositionAfter(token.Source, token.Span.End));

    /// <summary>An action whose diagnostics dcc64 reports where its reading has got to: at the token after a node (After), on that token's line where it is on a later line than npas's place (Report).</summary>
    void Reading(SyntaxNode after, Action action) => Reading(After(after), action);

    void Reading(ReadingPosition at, Action action)
    {
        var saved = reading;
        reading = at;
        try
        {
            action();
        }
        finally
        {
            reading = saved;
        }
    }

    T Reading<T>(SyntaxNode after, Func<T> action)
    {
        var result = default(T)!;
        Reading(After(after), () => { result = action(); });
        return result;
    }

    /// <summary>Where the token after a node starts, past the blanks and comments after it: where dcc64's reading is when it has read the node.</summary>
    int PositionAfter(SyntaxNode node) => PositionAfter(node.Source!, node.Span.End);

    /// <summary>Where the token after a position of a source starts, past the blanks and comments from there (PositionAfter).</summary>
    static int PositionAfter(SourceText source, int i)
    {
        var text = source.Text;
        while (i < text.Length)
        {
            char c = text[i];
            int end;
            if (char.IsWhiteSpace(c)) i++;
            else if (c == '{') i = (end = text.IndexOf('}', i)) < 0 ? text.Length : end + 1;
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/') i = (end = text.IndexOf('\n', i)) < 0 ? text.Length : end;
            else if (c == '(' && i + 1 < text.Length && text[i + 1] == '*') i = (end = text.IndexOf("*)", i + 2, StringComparison.Ordinal)) < 0 ? text.Length : end + 2;
            else break;
        }
        return i;
    }

    /// <summary>The diagnostics an action reports, held (and returned) rather than reported.</summary>
    List<HeldDiagnostic> Holding(Action action)
    {
        var outer = held;
        var mine = held = [];
        holdings.Add(mine);
        try
        {
            action();
        }
        catch
        {
            // A fatal error stops the compilation: what was held before it is reported, as dcc64 reports it.
            held = outer;
            holdings.RemoveAt(holdings.Count - 1);
            foreach (var diagnostic in mine) Pass(diagnostic, null);
            throw;
        }
        held = outer;
        holdings.RemoveAt(holdings.Count - 1);
        return mine;
    }

    /// <summary>
    /// A diagnostic held, reported now, or held further where diagnostics are held around it; one the flood control leaves
    /// out is not, but an E2251's related methods' lines are given in its place (PassRelated); nor one dcc64 does not give
    /// after a main source's syntax errors (PascalCompilation.LeftOutAfterSyntaxErrors). Reported, it comes after the main
    /// source's syntax errors before it (ReadTo); an error marks the unit read as one with errors
    /// (PascalCompilation.StopAfterErrors). An error found, reported or left out by the flood control, is counted (Found).
    /// </summary>
    void Pass(HeldDiagnostic diagnostic, Flood? flood)
    {
        if (quiet != 0 || terminated) return;
        // Errors only counted (CountAt): after the main source's syntax errors up to their place, nothing reported.
        if (diagnostic.CountOnly > 0)
        {
            if (held is not null) held.Add(diagnostic);
            else
            {
                ReadTo(diagnostic.Diagnostic.Source, diagnostic.Position);
                for (int i = 0; i < diagnostic.CountOnly; i++) Found(diagnostic.Diagnostic);
            }
            return;
        }
        if (flood is not null && !flood.Admits(diagnostic))
        {
            // Left out by a call's flood control where diagnostics are held around it: counted in its place among them, so that
            // one before it that is held further is counted first, as dcc64 37.0 counts them (TO-DO-PAS "Native Pascal: What
            // Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes: Ov(1.5) after 99 errors, E2250, then
            // E2226 for its check against the first overload, left out).
            if (held is not null && diagnostic.Diagnostic.Severity == DiagnosticSeverity.Error)
            {
                held.Add(new HeldDiagnostic(diagnostic.Diagnostic, diagnostic.Position, null, 1));
                PassRelated(diagnostic);
                if (moreErrors.TryGetValue((diagnostic.Diagnostic.Source, diagnostic.Diagnostic.Span.Start, diagnostic.Diagnostic.Id), out int more) && more > 0)
                    held.Add(new HeldDiagnostic(diagnostic.Diagnostic, diagnostic.Position, null, more));
                return;
            }
            // Counted after the main source's syntax errors before it, as dcc64 37.0 counts them (WriteLn(1 then J; in each of
            // many routines: E2226 at the E2066 after the last routine's "',' or ')' expected", the E2014 after it left out).
            ReadTo(diagnostic.Diagnostic.Source, diagnostic.Position - (beforeSyntaxErrorHere ? 1 : 0));
            Found(diagnostic.Diagnostic);
            PassRelated(diagnostic);
            FoundMore(diagnostic.Diagnostic);
        }
        else if (held is not null) held.Add(diagnostic);
        else if (!compilation.LeftOutAfterSyntaxErrors(diagnostic.Diagnostic))
        {
            // A warning where a call ended comes after the syntax error there, as dcc64 37.0 warns once it has read the call (Str(J;
            // then S := 'f';: "')' expected", then W1057).
            bool before = beforeSyntaxErrorHere || diagnostic.Diagnostic.Severity >= DiagnosticSeverity.Error
                && endedCalls.Contains((diagnostic.Diagnostic.Source, diagnostic.Position));
            ReadTo(diagnostic.Diagnostic.Source, diagnostic.Position - (before ? 1 : 0));
            Found(diagnostic.Diagnostic);
            if (!reported.Admits(diagnostic))
            {
                PassRelated(diagnostic);
                FoundMore(diagnostic.Diagnostic);
                return;
            }
            compilation.Report(diagnostic.Diagnostic);
            if (diagnostic.Diagnostic.Severity >= DiagnosticSeverity.Error && TypeRelations.MessageUnit is { } unit) compilation.MarkInError(unit);
            FoundMore(diagnostic.Diagnostic);
        }
    }

    /// <summary>
    /// The lines of an E2251's related methods that the flood control has left out, E2494 at each method's declaration,
    /// which dcc64 37.0 gives in its place (TO-DO-PAS "Native Pascal: E2494 Lines and W1057 or W1058 Beside E2251": I :=
    /// 'a';Amb(I,I) is E2010, then E2494 for each of the two overloads that tie); nothing for another diagnostic.
    /// </summary>
    void PassRelated(HeldDiagnostic left)
    {
        foreach (var line in left.Related ?? []) Pass(new HeldDiagnostic(line, line.Span.Start), null);
    }

    /// <summary>
    /// The main source's parser diagnostics, where it has syntax errors, that start in a source at or before a position the
    /// binding has reached in it (PascalCompilation.NextSyntaxError), reported in their order among the binding's, a syntax
    /// error before the binding's at its token, its errors through the same flood control (reported): dcc64 37.0, which binds
    /// as it parses, leaves out an error at most 10 columns after the last error it reported on its line, its parser's or its
    /// binding's, but for a second syntax error at the token of one (TO-DO-PAS "Native Pascal: Binding Errors After a Syntax
    /// Error in the Same Routine"; the corpus's BindingAfterSyntaxErrors). ReadToEnd reports those left.
    /// </summary>
    internal void ReadTo(SourceText source, int position) => ReportSyntaxErrors(source, position);

    internal void ReadToEnd() => ReportSyntaxErrors(null, int.MaxValue);

    /// <summary>
    /// The end of file's first syntax error, where a block's end is missing at it ("Statement expected but end of file
    /// found"): dcc64 37.0 ends the routine or the main block there, and reports what it reports at that end (E2074, E2065)
    /// before the end of file's next errors, the routine's semicolon's (TO-DO-PAS "Native Pascal: Binding Errors After a
    /// Declaration's Syntax Errors as dcc64's", its probes).
    /// </summary>
    void ReadThroughMissingEnd(SyntaxNode block)
    {
        if (block is not CompoundStatementSyntax { EndKeyword: { IsMissing: true } end, Source: { } source } || PositionAfter(source, end.Position) < source.Length)
            return;
        ReadTo(source, source.Length - 1);
        ReportSyntaxErrors(source, int.MaxValue, 1);
    }

    void ReportSyntaxErrors(SourceText? source, int position, int most = int.MaxValue)
    {
        while (!terminated && most-- > 0 && compilation.NextSyntaxError(source, position) is { } syntax)
        {
            // "BEGIN expected but END found" (a routine's block that its declarations end at end, Parser.EndWithoutBegin):
            // dcc64 37.0 gives it only where no error came before it in its unit (TO-DO-PAS "Native Pascal: A Record Helper's
            // Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes).
            if (AsterErrors.IsBeginMissingAtEnd(syntax) && compilation.HasErrorIn(syntax.Source)) continue;
            // The parser's E2226, where dcc64 37.0 stops at a syntax error (an anonymous method's body of asm,
            // Parser.RefusedAsmBody; TO-DO-PAS "Native Pascal: An Anonymous Method's asm Body Read as dcc64"): the compilation
            // ends there, nothing after it reported, a used unit's F2063 neither.
            if (syntax.Id == "E2226")
            {
                terminated = true;
                throw new FatalErrorException(syntax);
            }
            Found(syntax);
            // A cut in a call's arguments or a parenthesized expression in a statement (Binder.Cuts.cs' ForceArgumentCut):
            // dcc64 37.0 counts two errors more there toward its limit (Found), far or not (TO-DO-PAS "Native Pascal: (X).Y Far
            // Along the Line Before an Operator or a Colon, and dcc64's Error Count After a Cut", its probes: WriteLn(X.Z) in
            // each of many routines, E2226 at the 21st).
            if (IsArgumentCutError(syntax))
            {
                Found(syntax);
                Found(syntax);
            }
            // The "')' expected" at the comma before an argument beyond a System routine's last (Binder.Intrinsics.cs'
            // LastArgument): more as dcc64 37.0 counts them after it (Binder.Cuts.cs' CountExtraArgument).
            int more = syntax.Id == "E2029" && extraArgumentCommas.TryGetValue((syntax.Source, syntax.Span.Start), out int extra) ? extra : 0;
            if (moreAtSyntaxError.Remove((syntax.Source, syntax.Span.Start), out int counted)) more += counted;
            if (syntax.Severity < DiagnosticSeverity.Error || lastSyntaxError is { } last && last.Source == syntax.Source && last.Span.Start == syntax.Span.Start
                || reported.Admits(new HeldDiagnostic(syntax, FloodPosition(syntax))))
            {
                compilation.Report(syntax);
                if (syntax.Severity >= DiagnosticSeverity.Error) lastSyntaxError = syntax;
            }
            for (int i = 0; i < more && !terminated; i++) Found(syntax);
        }
    }

    /// <summary>
    /// Where the flood control counts a parser's diagnostic from: its start, but an invalid directive's (E1030, {$WARN BOGUS
    /// OFF}) from the directive's name, after its {$ or (*$, as dcc64 37.0's errors close together go (TO-DO-PAS "Native
    /// Pascal: E1030 for a $WARN Name dcc64 Does Not Know", its probes: X := 1; {$WARN BOGUS OFF} two errors).
    /// </summary>
    static int FloodPosition(AsterDiagnostic syntax)
    {
        int start = syntax.Span.Start;
        if (syntax.Id != "E1030" || start + 3 > syntax.Source.Length) return start;
        var opening = syntax.Source.ToString(new TextSpan(start, 3));
        return opening.StartsWith("{$", StringComparison.Ordinal) ? start + 2 : opening == "(*$" ? start + 3 : start;
    }

    /// <summary>The main source's last syntax error reported (ReportSyntaxErrors).</summary>
    AsterDiagnostic? lastSyntaxError;

    /// <summary>
    /// The commas before an argument beyond a System routine's last whose "')' expected" was forced (Binder.Intrinsics.cs'
    /// LastArgument), and the errors more dcc64 37.0 counts there toward E2226 (Binder.Cuts.cs' CountExtraArgument,
    /// ReportSyntaxErrors).
    /// </summary>
    readonly Dictionary<(SourceText Source, int Position), int> extraArgumentCommas = [];

    /// <summary>
    /// The errors more dcc64 37.0 counts toward E2226 at the first syntax error at a place (ReportSyntaxErrors), counted once:
    /// the "Identifier expected" at a try or an inherited after a bare New (Binder.Calls.cs' ReadAsArguments).
    /// </summary>
    readonly Dictionary<(SourceText Source, int Position), int> moreAtSyntaxError = [];

    /// <summary>
    /// Those of these commas after which the argument's statement error is shown (Binder.Intrinsics.cs'
    /// StatementAfterForcedComma), counted where it is reported, one fewer counted at the comma (CountExtraArgument).
    /// </summary>
    readonly HashSet<(SourceText Source, int Position)> extraArgumentsShown = [];

    /// <summary>
    /// Those of these commas after which dcc64 37.0 reads on as after a statement (Binder.Intrinsics.cs' CommaReadOn,
    /// ParseOptions.ReadOnAt), where it counts no error more at the comma (CountExtraArgument; TO-DO-PAS "Native Pascal: What
    /// Is Left of an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes: I := A[Length(S, 1]; in
    /// each of many routines, E2226 in the 51st).
    /// </summary>
    readonly HashSet<(SourceText Source, int Position)> extraArgumentsReadOn = [];

    /// <summary>
    /// Whether a parser's diagnostic is the E2029 of a cut in a call's arguments or in a parenthesized expression, at the name
    /// after the cut's dot, an error forced there (ForceArgumentCut, ForceParenthesizedCut).
    /// </summary>
    bool IsArgumentCutError(AsterDiagnostic syntax)
    {
        if (syntax.Id != "E2029" || compilation.ForcedExpectation(syntax.Source, syntax.Span.Start) is not ("')'" or "',' or ')'"))
            return false;
        var text = syntax.Source.Text;
        int at = syntax.Span.Start - 1;
        while (at >= 0 && char.IsWhiteSpace(text[at])) at--;
        return at >= 0 && text[at] == '.';
    }

    /// <summary>
    /// An error found, the parser's or the binding's, reported or left out by the flood control, counted: dcc64 37.0 stops
    /// at the 101st it finds with E2226 at its place, a fatal error (TO-DO-PAS "Native Pascal: A for-in List's Later Element
    /// of Another Type, and E2226 After Too Many Errors, as dcc64", its probes: 101 lines of I := 'a' 100 E2010 and E2226 on
    /// the last; 60 lines of I := 'a'; I := 'a' 50 E2010, each line's second left out, and E2226 on the 51st line; a for-in
    /// list of 130 misfits one E2010 and E2226 on its line). Nothing more is reported after it (terminated).
    /// </summary>
    void Found(AsterDiagnostic diagnostic)
    {
        if (diagnostic.Severity != DiagnosticSeverity.Error) return;
        if (++errorsFound <= MostErrors) return;
        terminated = true;
        throw new FatalErrorException(BindingErrors.TooManyErrors(diagnostic.Source, diagnostic.Span));
    }

    /// <summary>
    /// The errors more than one a System routine's E2035 or E2197 counts (moreErrors; Binder.Intrinsics.cs' ReportNotEnough,
    /// ReportSeparatorsThrough, ConstantAsUntypedVar; an ordinary routine's E2197, Binder.Calls.cs' ReportWrongArgument),
    /// counted once it is reported or left out (Found): dcc64 37.0 gives the
    /// error, then E2226 at it where they take its count past its limit (TO-DO-PAS "Native Pascal: Item 38's Older Cases and
    /// the Arguments Checked Before E2035, as dcc64", its probes: FillChar(B, 1) in each of many routines, E2035 in the 34th,
    /// then E2226).
    /// </summary>
    void FoundMore(AsterDiagnostic diagnostic)
    {
        if (!moreErrors.TryGetValue((diagnostic.Source, diagnostic.Span.Start, diagnostic.Id), out int more)) return;
        for (; more > 0; more--) Found(diagnostic);
    }

    /// <summary>
    /// Errors dcc64 37.0 counts toward its limit at a diagnostic's place without reporting one there, after the main source's
    /// syntax errors up to it, held as the diagnostics around them are (Pass): a System routine's missing argument after a
    /// semicolon taken as a comma, where its arguments end (Binder.Intrinsics.cs' MissingAfterSeparator), an E2226 there where
    /// they take the count past it.
    /// </summary>
    void CountAt(AsterDiagnostic diagnostic, int count)
    {
        if (quiet != 0 || silentToRoutineEnd || checkedApart is not null || count <= 0) return;
        var counted = new HeldDiagnostic(diagnostic, diagnostic.Span.Start, null, count);
        if (held is not null) held.Add(counted);
        else Pass(counted, null);
    }

    const int MostErrors = 100;

    /// <summary>The errors of System routines that count more than one (Found), by their source, start and ID, and how many more.</summary>
    readonly Dictionary<(SourceText Source, int Start, string Id), int> moreErrors = [];

    /// <summary>The errors found (Found), and whether the compilation has stopped at E2226 after too many.</summary>
    int errorsFound;
    bool terminated;

    /// <summary>An action's diagnostics through a call's flood control.</summary>
    void Flooded(Flood flood, Action action)
    {
        foreach (var diagnostic in Holding(action)) Pass(diagnostic, flood);
    }

    /// <summary>An argument's own diagnostics, held while it was bound (BindArguments), reported now (each once).</summary>
    void Release(Argument argument, Flood? flood = null)
    {
        if (argument.Held is not { Count: > 0 } list) return;
        var diagnostics = list.ToArray();
        list.Clear();
        foreach (var diagnostic in diagnostics) Pass(diagnostic, flood);
    }

    void Release(List<Argument> arguments, Flood? flood = null)
    {
        for (int i = 0; i < arguments.Count; i++)
        {
            // In a System routine's call, the E2035 of a semicolon taken as a comma before the argument (Binder.Intrinsics.cs).
            ReportSeparatorsThrough(i);
            Release(arguments[i], flood);
        }
    }

    /// <summary>
    /// dcc64 37.0's flood control, as its probes show it (TO-DO-PAS "Native Pascal: Diagnostics After an Error Among
    /// Declarations Left Out as dcc64's"), within a statement or a call and over the source: an error on the line of the
    /// last error it reported, at most 10 columns after it where dcc64's reading had got to, is left out, E1012 too (L :=
    /// 'a';Ch := 'z' of a Ch of 'a'..'f' is E2010 alone); a warning passes and starts the count anew (Three('a', 300, 'b')
    /// is E2010, W1012 and E2010); a class's E2291, all at its name, pass, and E2065, which dcc64 reports at a routine's or
    /// a unit's end, each at its routine's name (CheckLocalPendingBodies), and H2219, an interface's field names' at a unit's
    /// end (CheckPendingBodies), leaving no line behind. Once an error has been let through anywhere
    /// before (errorAdmitted), a warning is left out likewise after the last warning it reported, of any code, an error
    /// starting the count anew (TO-DO-PAS "Native Pascal: W1012 Flood Control After an Error"): case B of 300..400 one
    /// W1012, Three(300, 400, 'a') W1012 and E2010, Three(300, 'a', 400) both W1012s, (B &lt; 0) or (B &lt; 0) one W1021.
    /// An E2251 let through leaves no line behind, its related methods' lines, which dcc64 reports after it, being the last
    /// (TO-DO-PAS "Native Pascal: E2251 for Parameterless Overloads in a Bracketed List or a Procedure's Name as a Value":
    /// I := P of two procedures called without arguments E2251 and E2010, Amb(I, I);I:='a' E2251 and E2010); those lines of
    /// one left out, E2494 at the methods' declarations (Pass), pass and leave no line behind either.
    /// </summary>
    sealed class Flood
    {
        readonly Binder owner;
        SourceText? source;
        int line = -1;
        int position;
        bool warning;

        public Flood(Binder owner)
        {
            this.owner = owner;
        }

        public bool Admits(HeldDiagnostic held)
        {
            var diagnostic = held.Diagnostic;
            bool isWarning = diagnostic.Severity != DiagnosticSeverity.Error;
            // NP0009, a warning dcc64 does not give, passes without changing what dcc64's flood control has seen.
            if (!isWarning && diagnostic.Id is "E2291" or "E2065" or "E2494" || diagnostic.Id is "H2219" or "NP0009") return true;
            // An error the parser places past the text's end, at the end of file, is on the line SourceText.GetLinePosition
            // gives it, a line further for each time dcc64 37.0 read the end of file again (TO-DO-PAS "Native Pascal: The End
            // of File Read More Than Once and Its Messages"): a comment's E2057 at the text's end, "Statement expected" after it.
            int at = held.Position > diagnostic.Source.Length && held.Position == diagnostic.Span.Start ? held.Position
                : Math.Min(held.Position, diagnostic.Source.Length);
            int atLine = diagnostic.Source.GetLinePosition(at).Line;
            if (held.FloodLine >= 0 && held.FloodLine < diagnostic.Source.LineStarts.Length)
                (at, atLine) = (diagnostic.Source.LineStarts[held.FloodLine] + held.FloodColumn, held.FloodLine);
            // A statement's own flood control (BindStatement) does not see the syntax errors in it, which the main one reports
            // among the binding's (ReadTo): from the later of the main one's last let through and this one's on the line, those
            // not yet reported on the diagnostic's line before it are let through or left out as dcc64 37.0 does, the last
            // let through counting as this one's (repeat WriteLn(1 until B; J := 'x';: the E2014 at the semicolon left out
            // after the "',' or ')' expected" at until, J's E2010 reported; TO-DO-PAS "Native Pascal: A Statement Word After a
            // Bracket and What Else a System Routine's Extra Argument Leaves, as dcc64").
            if (this != owner.reported && !isWarning)
            {
                var main = owner.reported;
                bool mainHere = main.source == diagnostic.Source && main.line == atLine;
                bool ownHere = source == diagnostic.Source && line == atLine;
                var (lastAt, lastWarning, here) = ownHere && (!mainHere || position >= main.position) ? (position, warning, true)
                    : mainHere ? (main.position, main.warning, true) : (0, false, false);
                bool moved = false;
                foreach (int syntax in owner.compilation.UnreadSyntaxErrorsOnLine(diagnostic.Source, atLine, at))
                    if (!here || syntax > lastAt && (syntax - lastAt > 10 || lastWarning))
                        (lastAt, lastWarning, here, moved) = (syntax, false, true, true);
                if (moved && (!ownHere || lastAt > position))
                    (source, line, position, warning) = (diagnostic.Source, atLine, lastAt, lastWarning);
            }
            if (diagnostic.Source == source && atLine == line && at - position <= 10 && warning == isWarning && (!isWarning || owner.errorAdmitted))
                return false;
            (source, line, position, warning) = (diagnostic.Source, diagnostic.Id == "E2251" ? -1 : atLine, at, isWarning);
            if (!isWarning) owner.errorAdmitted = true;
            return true;
        }
    }

    // ----- Names no scope declares -----
    //
    // dcc64 37.0 reports a name no scope declares once (E2003), and then knows it in the routine it is used in (its locals'
    // scope; a routine's heading's names in the scope around the routine) or the unit, as a name of nothing that takes any
    // use (TO-DO-PAS "Native Pascal: Diagnostics After an Error as dcc64 Gives Them"): as a value it is in error, nothing
    // reported; as a type E2007 ("Constant or type identifier expected"), E2005 in a routine's heading and as a heritage's
    // type or a helper's extended type (ResolveHeritageType), nothing as a pointer's target or a class reference's class
    // bound at its type section's end. A member's name (O.Missing) is reported at each use.

    /// <summary>The names each routine's locals or unit's section has been told of as undeclared (E2003), by their table.</summary>
    readonly Dictionary<SymbolTable, HashSet<string>> undeclared = [];

    /// <summary>The scope a name reported undeclared in a scope is known in: the routine's locals' (whose body or local declarations it is in) or the unit's.</summary>
    static Scope? UndeclaredScope(Scope scope)
    {
        for (Scope? current = scope; current is not null; current = current.Parent)
            if (current.Table is not null && (current.Owner is RoutineSymbol routine && current.Table == routine.Locals || current.Owner is UnitSymbol)) return current;
        return null;
    }

    /// <summary>A name reported undeclared (E2003), known from now on where UndeclaredScope says.</summary>
    void DeclareUndeclared(string name, Scope scope)
    {
        if (quiet != 0 || UndeclaredScope(scope)?.Table is not { } table) return;
        if (!undeclared.TryGetValue(table, out var names)) undeclared[table] = names = new(StringComparer.OrdinalIgnoreCase);
        names.Add(name);
    }

    /// <summary>Whether a name has been reported undeclared in a scope that the scope sees, the unit's own sections' included.</summary>
    bool IsUndeclared(string name, Scope scope)
    {
        for (Scope? current = scope; current is not null; current = current.Parent)
            if (current.Table is not null && undeclared.TryGetValue(current.Table, out var names) && names.Contains(name)) return true;
        return false;
    }

    /// <summary>Above 0 while a routine's heading's types are resolved, where a name reported undeclared before is E2005 (DeclareUndeclared).</summary>
    int inHeading;

    /// <summary>The type of a heritage, or a helper's extended type, being resolved (ResolveHeritageType), where a name reported undeclared before is E2005.</summary>
    TypeSyntax? heritageName;

    /// <summary>Whether a unit's finalization section is being bound, where a loop over the unit's global is W1019 (CheckLoopVariable).</summary>
    bool inFinalization;

    /// <summary>A typecast's error at the typecast, or at its closing parenthesis where that is on a later line than its start.</summary>
    void ReportCall(InvocationExpressionSyntax invocation, Func<SourceText, TextSpan, AsterDiagnostic> make)
    {
        // dcc64 37.0 reads on to the token after the typecast's closing parenthesis (TO-DO-PAS "Native Pascal: An
        // Expression's Error on the Line of the Token After It").
        Reading(invocation, () =>
        {
            var close = invocation.Arguments.CloseParen;
            if (invocation.FirstToken() is { } first && LineOf(close) > LineOf(first)) Report(close, make);
            else Report(invocation, make);
        });
    }

    /// <summary>A call's argument given to a type (Exit's value, called, a dynamic array's Create's elements): CheckValueFor, its errors at the argument reported as ReportArgument reports them, dcc64's reading at the token after it (Exit([V, 1, 2, 3, 4, 5]) of a set of AnsiChar E2001, then E2010 'TCharSet' and 'Set').</summary>
    void CheckArgumentValue(TypeSymbol target, ExpressionInfo value, ExpressionSyntax argument, bool called = false)
    {
        var (savedArgument, savedTo, savedReading) = (movedArgument, movedTo, reading);
        movedTo = ArgumentEnd(argument);
        movedArgument = movedTo is null ? null : argument;
        reading = TokenAfter(argument) is { } after ? At(after) : reading;
        CheckValueFor(target, value, argument, called: called);
        (movedArgument, movedTo, reading) = (savedArgument, savedTo, savedReading);
    }

    /// <summary>A name as the source writes it, dotted, without type arguments: <c>System.SysUtils</c>, <c>TList</c>.</summary>
    public static string NameOf(NameSyntax name) => name switch
    {
        IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
        GenericNameSyntax generic => generic.Identifier.ValueText,
        QualifiedNameSyntax qualified => NameOf(qualified.Left) + "." + NameOf(qualified.Right),
        _ => "",
    };

    static SyntaxToken IdentifierOf(SimpleNameSyntax name) => name switch
    {
        GenericNameSyntax generic => generic.Identifier,
        _ => ((IdentifierNameSyntax)name).Identifier,
    };

    // ----- Units -----

    /// <summary>
    /// Binds a unit's or a program's part (bind) with the unit as the one E2010 names its own types in without its name
    /// (TypeRelations.MessageUnit), and the unit read before it again after it.
    /// </summary>
    static void ReadingUnit(UnitSymbol unit, Action bind)
    {
        var outer = TypeRelations.MessageUnit;
        TypeRelations.MessageUnit = unit;
        try
        {
            bind();
        }
        finally
        {
            TypeRelations.MessageUnit = outer;
        }
    }

    /// <summary>A unit's interface: its uses clause (each unit's interface bound first), then its declarations.</summary>
    public void BindInterface(UnitSymbol unit) => ReadingUnit(unit, () => BindUnitInterface(unit));

    void BindUnitInterface(UnitSymbol unit)
    {
        if (unit.Parts.Count > 0)
        {
            BindPartialUnitInterface(unit);
            return;
        }
        var syntax = (UnitSyntax)unit.Syntax!;
        unit.BindingInterface = true;
        interfacesBinding++;
        var uses = new UsesScope(compilation.Namespaces);
        unit.InterfaceUsesScope = uses;
        if (unit != compilation.System)
        {
            uses.Add("System", compilation.System);
            unit.InterfaceUses.Add(compilation.System);
            UseSysInit(unit, uses);
        }
        BindUses(unit, syntax.Interface.Uses, uses, unit.InterfaceUses);
        var scope = new Scope(unit.Interface, uses, unit);
        BindDeclarations(syntax.Interface.Declarations, scope, unit, Section.Interface);
        unit.BindingInterface = false;
        interfacesBinding--;
        unit.InterfaceBound = true;
        compilation.QueueImplementation(unit);
    }

    /// <summary>The interfaces being bound now, one inside another's uses clause (BindImplementationNow).</summary>
    int interfacesBinding;

    /// <summary>
    /// A used unit's implementation bound as soon as it can be, as dcc64 37.0 compiles a unit whole where a uses clause first
    /// names it, so that a unit's errors come, and its F2063 stops the compilation, before the units named after it are read
    /// (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"; PascalCompilation.StopAfterErrors): where no interface is
    /// being bound (a program's or an implementation's uses clause), the unit's and then those waiting (RunImplementations);
    /// while one is, the unit's where its implementation's uses clause names only units loaded with their interfaces bound,
    /// else it waits for the interfaces being bound, as dcc64's waits in a cycle of units.
    /// </summary>
    void BindImplementationNow(UnitSymbol used)
    {
        if (used.ImplementationBound || used.Syntax is not UnitSyntax syntax || used == compilation.MainUnit) return;
        if (interfacesBinding == 0)
        {
            BindImplementation(used);
            compilation.RunImplementations(this);
        }
        else if (used.Parts.Count > 0
            ? used.Parts.TrueForAll(p => p.Syntax.Implementation.Uses?.Units.All(item => item.Path is null
                && compilation.LoadedUnit(NameOf(item.Name)) is { InterfaceBound: true, BindingInterface: false }) ?? true)
            : syntax.Implementation.Uses?.Units.All(item => item.Path is null
                && compilation.LoadedUnit(NameOf(item.Name)) is { InterfaceBound: true, BindingInterface: false }) ?? true)
            BindImplementation(used);
    }

    /// <summary>
    /// A unit's implementation: its uses clause, its declarations and bodies, its initialization and finalization. Its
    /// code sees its implementation's declarations, its interface's, the units its implementation uses, then those its
    /// interface uses. Where its end's dot is missing, what the parser read after that end (UnitRestSyntax) is bound after
    /// the hints at the end, as the implementation's, as dcc64 37.0 binds it (TO-DO-PAS "Native Pascal: W1011 After a Unit's
    /// Final Dot Written as a Semicolon, as dcc64", its probes: a routine there implements the interface's, its undeclared
    /// name E2003; a global named there alone still H2164).
    /// </summary>
    public void BindImplementation(UnitSymbol unit) => ReadingUnit(unit, () => BindUnitImplementation(unit));

    void BindUnitImplementation(UnitSymbol unit)
    {
        if (unit.Parts.Count > 0)
        {
            BindPartialUnitImplementation(unit);
            return;
        }
        if (unit.ImplementationBound || unit.Syntax is not UnitSyntax syntax) return;
        unit.ImplementationBound = true;
        var uses = new UsesScope(unit.InterfaceUsesScope);
        BindUses(unit, syntax.Implementation.Uses, uses, unit.ImplementationUses);
        var ownInterface = new Scope(unit.Interface, uses, unit);
        var scope = new Scope(unit.Implementation, ownInterface, unit);
        // The implementation takes a number among the unit's types of no name of their own, as dcc64 37.0 numbers them (NumberAnonymous).
        TakeAnonymousNumber(unit);
        BindDeclarations(syntax.Implementation.Declarations, scope, unit, Section.Implementation);
        var outerCaptured = capturedAtBlockEnd;
        capturedAtBlockEnd = null;
        BindUnitSections(syntax.Initialization, syntax.Finalization, scope);
        // E2555 for what an anonymous method in the sections captured, at finalization, else at the unit's end (Binder.Bodies.cs).
        EndOfBlock(syntax.Finalization?.FinalizationKeyword ?? syntax.EndKeyword);
        HintUnitValueFlowAtCut(syntax, unit);
        HintUnitValueFlow(syntax, unit);
        if (syntax.Rest is { } rest)
        {
            BindDeclarations(rest.Declarations, scope, unit, Section.Implementation);
            BindUnitSections(rest.Initialization, rest.Finalization, scope);
        }
        capturedAtBlockEnd = outerCaptured;
        BindConditionsAfterEnd(syntax.EndOfFile, scope);
        CheckPendingBodies(unit);
        CheckInterfaceImplementations(unit);
        compilation.StopAfterErrors(unit);
    }

    /// <summary>A unit's initialization (or begin) and finalization sections' statements, or its rest's (BindUnitImplementation).</summary>
    void BindUnitSections(InitializationSectionSyntax? initialization, FinalizationSectionSyntax? finalization, Scope scope)
    {
        if (initialization is not null) BindStatements(initialization.Statements, new Scope(new SymbolTable(), scope));
        if (finalization is not null)
        {
            // A finalization section's loop over the unit's global is W1019, as a routine's (CheckLoopVariable).
            bool outerFinalization = inFinalization;
            inFinalization = true;
            BindStatements(finalization.Statements, new Scope(new SymbolTable(), scope));
            inFinalization = outerFinalization;
        }
    }

    /// <summary>
    /// A program or library: its uses clause (the units compiled first), its declarations and its main block; where the
    /// block's dot is missing, what the parser read after its end (ProgramRestSyntax), as dcc64 37.0 binds it (TO-DO-PAS
    /// "Native Pascal: class of as a Typed Constant's Type, ^class of, and an Anonymous Class Body to the Program's End, as
    /// dcc64", its probes): its declarations the program's, its block after the main block.
    /// </summary>
    public void BindProgram(UnitSymbol unit) => ReadingUnit(unit, () => BindProgramUnit(unit));

    void BindProgramUnit(UnitSymbol unit)
    {
        var syntax = (ProgramSyntax)unit.Syntax!;
        var uses = new UsesScope(compilation.Namespaces);
        unit.InterfaceUsesScope = uses;
        uses.Add("System", compilation.System);
        unit.InterfaceUses.Add(compilation.System);
        UseSysInit(unit, uses);
        // After a program heading whose semicolon is missing, dcc64 37.0 skips the uses clause, compiling none of its units
        // (program P then uses SysUtils, Nope;: no F2613, StrToInt E2003), as its probes show (TO-DO-PAS "Native Pascal: What
        // Section 16, Items 38 and 50 List After an Error, Further, as dcc64").
        if (syntax is not { Keyword: not null, Semicolon.IsMissing: true }) BindUses(unit, syntax.Uses, uses, unit.InterfaceUses);
        compilation.RunImplementations(this);
        var scope = new Scope(unit.Interface, uses, unit);
        BindDeclarations(syntax.Declarations, scope, unit, Section.Program);
        if (syntax.Body is not null) BlockCallingVirtuals(syntax.Body, () => BindStatement(syntax.Body, new Scope(new SymbolTable(), scope)));
        if (syntax.Body is { Source: { } source } body)
        {
            HintValueFlowAtCut(syntax, unit);
            ReadTo(source, body.Span.End - 1);
            ReadThroughMissingEnd(body);
        }
        if (syntax.Rest is { } rest)
        {
            BindDeclarations(rest.Declarations, scope, unit, Section.Program);
            if (rest.Body is { } block) BlockCallingVirtuals(block, () => BindStatement(block, new Scope(new SymbolTable(), scope)));
        }
        ReportLabelsNotSet(unit);
        // E2555 for what an anonymous method in the block captured, at its end (Binder.Bodies.cs).
        EndOfBlock(syntax.Body?.EndKeyword);
        if (syntax.Body is not null) HintZeroTimeWhiles(syntax.Body);
        HintMainValueFlow(syntax, unit);
        BindConditionsAfterEnd(syntax.EndOfFile, scope);
        CheckPendingBodies(unit);
        CheckInterfaceImplementations(unit);
        unit.InterfaceBound = unit.ImplementationBound = true;
    }

    /// <summary>A package: the units it contains, each compiled (the packages it requires are other packages').</summary>
    public void BindPackage(UnitSymbol unit)
    {
        var syntax = (PackageSyntax)unit.Syntax!;
        var uses = new UsesScope(compilation.Namespaces);
        unit.InterfaceUsesScope = uses;
        BindUses(unit, syntax.Contains, uses, unit.InterfaceUses);
        unit.InterfaceBound = unit.ImplementationBound = true;
    }

    /// <summary>
    /// A uses clause: each unit found and its interface bound (F2047 where it is the interface being bound, or uses it),
    /// added to the clause's scope by the name the clause gives it; a unit named twice is E2004, as is System. A unit named
    /// with its module in front, or given a short name with as (TO-DO-PAS "Native Pascal: Units of One Name From Two
    /// Modules"), is known by that name alone in this source; a short name given twice, or that another unit of the clause is
    /// known by, is E2004 too.
    /// </summary>
    void BindUses(UnitSymbol unit, UsesClauseSyntax? clause, UsesScope scope, List<UnitSymbol> list)
    {
        if (clause is null) return;
        foreach (var item in clause.Units)
        {
            // The main source's syntax errors before the unit, reported before what compiling it reports (ReadTo).
            if (item.Name.Source is { } source) ReadTo(source, item.Name.Span.Start);
            // A unit's name the parser made up (uses at the end of file, "Identifier expected") names no unit to load.
            if (item.Name.DescendantTokens().Any(token => token.IsMissing)) continue;
            var name = NameOf(item.Name);
            var file = item.Path?.ValueText;
            var alias = item.Alias is { IsMissing: false } aliasToken ? aliasToken.Text : null;
            if (string.Equals(name, "System", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, unit.Name, StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(name, unit.Name, StringComparison.OrdinalIgnoreCase) && unit.UnitKind == UnitKind.Unit)
                    throw new FatalErrorException(BindingErrors.CircularUnitReference(item.Name.Source!, item.Name.Span, name));
                Report(item.Name, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name));
                continue;
            }
            var used = compilation.LoadUnit(name, file, item.Name, unit);
            if (unit.InterfaceUses.Contains(used) || unit.ImplementationUses.Contains(used))
            {
                Report(item.Name, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name));
                continue;
            }
            if (alias is not null && (scope.Knows(alias) || string.Equals(alias, "System", StringComparison.OrdinalIgnoreCase)
                || string.Equals(alias, unit.Name, StringComparison.OrdinalIgnoreCase)))
            {
                Report(item.Alias!, (s, t) => BindingErrors.IdentifierRedeclared(s, t, alias));
                continue;
            }
            if (used.BindingInterface)
                throw new FatalErrorException(BindingErrors.CircularUnitReference(item.Name.Source!, item.Name.Span, used.Name));
            if (!used.InterfaceBound) BindInterface(used);
            BindImplementationNow(used);
            // Its module in front: the name is longer than the unit's own (a unit scope name leaves it shorter).
            scope.Add(alias ?? name, used, alone: alias is not null || name.Length > used.Name.Length);
            list.Add(used);
            compilation.Reference(item.Name, used);
            WarnUnitHints(used, item.Name);
        }
    }

    /// <summary>
    /// SysInit, which Delphi's units use after System without naming it (TO-DO-PAS "Native Pascal: The SysInit Unit"), used
    /// after System by a unit or a program whose source names it or a name it declares that System does not
    /// (PascalCompilation.SysInitFor), as one its uses clause names first; so `uses SysInit` is E2004 there, as in dcc64 37.0.
    /// </summary>
    void UseSysInit(UnitSymbol unit, UsesScope uses)
    {
        if (compilation.SysInitFor(unit) is not { } sysInit) return;
        if (sysInit.BindingInterface) return;
        if (!sysInit.InterfaceBound) BindInterface(sysInit);
        uses.Add(sysInit.Name, sysInit);
        unit.InterfaceUses.Add(sysInit);
    }

    /// <summary>Whether an {$IF} after a source's final end. is being bound (BindConditionsAfterEnd), where a name no scope declares is not reported.</summary>
    bool inConditionAfterEnd;

    /// <summary>
    /// The <c>{$IF}</c> and <c>{$ELSEIF}</c> expressions after a source's final end. (its end of file's directive trivia, which
    /// the preprocessor leaves unevaluated, Preprocessor.AfterEnd), evaluated as dcc64 37.0 evaluates them there, at the unit's
    /// end before its E2065 (TO-DO-PAS "Native Pascal: Directives After the Final end. That Need the Binder", its probes): in
    /// the scope of the unit's end, of its constants, types and the System functions (High(Byte), Length('abc'), SizeOf(TFoo),
    /// Ord(High(TE))), a name no scope declares a value in error that nothing reports ({$IF Foo}, {$IF Foo = 0}, {$IF Foo + 'a'
    /// = 2}), a variable's value one that is no constant, reported neither; E2012 for a value that is no Boolean ({$IF 'a'},
    /// {$IF K}), and the expression's own errors (1 + 'a' E2008, 1 div 0 E2098, Low(Integer) &lt; 0 W1022), each at its
    /// directive, before the parser's diagnostics there (W1011, E1030; ReportAtDirective). Their truth changes nothing, as
    /// nothing is read after the end. An expression that does not parse is NP1012, as the preprocessor reports it before end.
    /// </summary>
    void BindConditionsAfterEnd(SyntaxToken endOfFile, Scope scope)
    {
        foreach (var trivia in endOfFile.LeadingTrivia)
        {
            if (trivia.Kind != SyntaxKind.DirectiveTrivia || trivia.Directive is not { Name: "IF" or "ELSEIF" } directive) continue;
            var (source, span) = (trivia.Source, trivia.Span);
            var expression = SyntaxTree.ParseExpression(directive.Argument);
            if (expression.GetDiagnostics().Count > 0 || directive.Argument.Trim().Length == 0)
            {
                ReportAtDirective(AsterErrors.InvalidConditionalExpression(source, span, directive.Argument.Trim()));
                continue;
            }
            List<HeldDiagnostic> found;
            inConditionAfterEnd = true;
            try
            {
                found = Holding(() =>
                {
                    var info = BindExpression(expression, scope);
                    CheckCondition(expression, Called(expression, info), After(expression));
                });
            }
            finally
            {
                inConditionAfterEnd = false;
            }
            if (TypeNameWithoutParenthesis(expression) is { } after)
            {
                ReportAtDirective(AsterErrors.Expected(source, span, "'('", after));
                continue;
            }
            foreach (var held in found) ReportAtDirective(held.Diagnostic with { Source = source, Span = span });
        }
    }

    /// <summary>
    /// Where an {$IF} after the final end. names a type as a value (BindConditionsAfterEnd), which dcc64 37.0 wants a typecast's
    /// '(' after, what it finds there as E2029 names it ({$IF TFoo = 0} '=', {$IF TFoo} identifier '}', the brace read as a
    /// name); null where it names none: a type typecast, a member's (TFoo.X) or a System function's argument (SizeOf(TFoo)).
    /// </summary>
    string? TypeNameWithoutParenthesis(ExpressionSyntax expression)
    {
        foreach (var node in expression.DescendantNodesAndSelf())
        {
            if (node is not (IdentifierNameSyntax or MemberAccessExpressionSyntax) || compilation.GetSymbol(node is MemberAccessExpressionSyntax access ? access.Name : node) is not TypeSymbol)
                continue;
            if (node.Parent is InvocationExpressionSyntax invocation && invocation.Expression == node || node.Parent is ArgumentSyntax
                || node.Parent is MemberAccessExpressionSyntax { Expression: var owner } && owner == node || node.Parent is MemberAccessExpressionSyntax { Name: var member } && member == node)
                continue;
            var next = TokensAfter(node, 1);
            return next.Count == 0 || next[0].Kind == SyntaxKind.EndOfFileToken ? "identifier '}'" : DescribeToken(next[0]);
        }
        return null;
    }

    /// <summary>A diagnostic at a directive after the final end. (BindConditionsAfterEnd), through the flood control, before the parser's diagnostics there.</summary>
    void ReportAtDirective(AsterDiagnostic diagnostic)
    {
        ReadTo(diagnostic.Source, diagnostic.Span.Start - 1);
        if (terminated) return;
        Found(diagnostic);
        if (!reported.Admits(new HeldDiagnostic(diagnostic, diagnostic.Span.Start))) return;
        compilation.Report(diagnostic);
        if (diagnostic.Severity >= DiagnosticSeverity.Error && TypeRelations.MessageUnit is { } unit) compilation.MarkInError(unit);
    }

    /// <summary>
    /// E2065 for each routine declared without its body and never implemented in its unit, at the unit's end: after the main
    /// source's syntax errors (ReadTo), as dcc64 37.0 reports it after them; then H2219 for each name of an interface's fields
    /// (BindMembers) and each private member nothing uses, in their order, as dcc64 reports them after its E2065s (TO-DO-PAS
    /// "Native Pascal: Interface Method Directives Ranked, H2219 and E2228, as dcc64", its probes; ReportPrivateNeverUsed).
    /// </summary>
    void CheckPendingBodies(UnitSymbol unit)
    {
        if (unit.Parts.Count > 0)
        {
            foreach (var part in unit.Parts)
                if (part.Syntax.Source is { } partSource) ReadTo(partSource, int.MaxValue);
        }
        else if (unit.Syntax?.Source is { } source) ReadTo(source, int.MaxValue);
        CheckPartialAddressUses(unit);
        // A unit given as a .nlib: its bodies are in its code.
        if (unit.Library is not null) unit.PendingBodies.Clear();
        ReportUnsatisfied(unit.PendingBodies);
        unit.PendingBodies.Clear();
        var end = unit.Syntax switch
        {
            ProgramSyntax program => program.Dot,
            UnitSyntax syntax => syntax.Dot,
            _ => null,
        };
        ReportPrivateNeverUsed(unit, null, end is { IsMissing: false } ? end : unit.Syntax?.LastToken());
    }

    /// <summary>
    /// H2219 for each of a unit's names it keeps for it (UnitSymbol.PrivateNames), those of the types a routine declares at
    /// its end (CheckLocalPendingBodies), the others at the unit's: an interface's field's, and a private or strict private
    /// member's (NotePrivateMember) that nothing uses (PascalCompilation.IsUsedPrivateMember), nor a class's interface
    /// implements by its name or a method resolution clause; each where {$HINTS ON} is in force at its name and at the end
    /// given (the unit's final dot, the routine's last token), as dcc64 37.0 hints them (TO-DO-PAS "Native Pascal: W1002 for
    /// external's index and delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It", its probes).
    /// </summary>
    void ReportPrivateNeverUsed(UnitSymbol unit, RoutineSymbol? routine, SyntaxToken? end)
    {
        foreach (var entry in TakePrivateNames(unit, routine)) HintPrivateNeverUsed(unit, entry, end);
    }

    /// <summary>A unit's names for H2219 (UnitSymbol.PrivateNames), taken from it: those of the types a routine declares, or all for none given.</summary>
    static List<(Symbol? Member, SyntaxToken Name)> TakePrivateNames(UnitSymbol unit, RoutineSymbol? routine)
    {
        var names = routine is null ? [.. unit.PrivateNames]
            : unit.PrivateNames.FindAll(entry => entry.Member?.Container is TypeSymbol type && DeclaringRoutine(type) == routine);
        if (routine is null) unit.PrivateNames.Clear();
        else if (names.Count > 0) unit.PrivateNames.RemoveAll(names.Contains);
        return names;
    }

    /// <summary>H2219 for a name of a unit's (ReportPrivateNeverUsed): an interface's field's, or a member's nothing uses, under {$HINTS ON} at it and at the end given.</summary>
    void HintPrivateNeverUsed(UnitSymbol unit, (Symbol? Member, SyntaxToken Name) entry, SyntaxToken? end)
    {
        var (member, name) = entry;
        if (unit.Library is not null || end?.Settings?.Option("HINTS") == "OFF" || name.Settings?.Option("HINTS") == "OFF") return;
        if (member is null || !compilation.IsUsedPrivateMember(member) && !ImplementsInterfaceMethod(member))
            Report(name, (s, t) => BindingErrors.PrivateNeverUsed(s, t, name.Text));
    }

    /// <summary>Whether a class's method implements an interface its class or an ancestor lists, by its name or a method resolution clause's (ReportPrivateNeverUsed).</summary>
    bool ImplementsInterfaceMethod(Symbol member)
    {
        if (member is not RoutineSymbol { Container: TypeSymbol { TypeKind: TypeKind.Class } owner } routine) return false;
        for (TypeSymbol? type = owner; type is not null; type = type.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
        {
            if (type.Interfaces.Any(listed => DeclaresMethod(TypeRelations.Root(listed), routine.Name))) return true;
            if (type == owner)
            {
                if (type.PartDefinitions.Count > 0)
                {
                    foreach (var partDecl in type.PartDefinitions)
                        if (partDecl.Type is ClassTypeSyntax partSyntax
                            && partSyntax.Members.OfType<MethodResolutionSyntax>().Any(clause => NameOf(clause.Implementation).Equals(routine.Name, StringComparison.OrdinalIgnoreCase)))
                            return true;
                }
                else if ((type.Definition ?? type.Declaration) is TypeDeclarationSyntax { Type: ClassTypeSyntax syntax }
                    && syntax.Members.OfType<MethodResolutionSyntax>().Any(clause => NameOf(clause.Implementation).Equals(routine.Name, StringComparison.OrdinalIgnoreCase)))
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// E2065 at a routine's end for each method of a type it declares (a local class's, a local record's, a record's of no
    /// name) never implemented, as dcc64 37.0 reports it there, a nested routine's at its own end (TO-DO-PAS "Native Pascal:
    /// E2065 for an Anonymous Record's and a Local Class's Methods"), and for each nested routine it declares forward and
    /// never implements, after its body's diagnostics, before the later declarations' (TO-DO-PAS "Native Pascal: E2065 for a
    /// Nested forward Routine Where dcc64 Reports It", its probes); the unit's others at its end (CheckPendingBodies). Among
    /// them, in their declarations' order, H2219 for the private members of the types it declares (HintPrivateNeverUsed), a
    /// method's before its E2065, as dcc64 hints them (TO-DO-PAS "Native Pascal: W1002 for external's index and delayed,
    /// H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It", its probes).
    /// </summary>
    void CheckLocalPendingBodies(RoutineSymbol routine)
    {
        if (routine.Unit is not { } unit) return;
        var names = unit.PrivateNames.Count > 0 ? TakePrivateNames(unit, routine) : [];
        var end = (routine.Implementation ?? routine.Declaration as RoutineDeclarationSyntax)?.Body?.LastToken();
        var local = unit.Library is not null ? []
            : unit.PendingBodies.FindAll(pending => pending.Container == routine || pending.Container is TypeSymbol type && DeclaringRoutine(type) == routine);
        if (local.Count > 0) unit.PendingBodies.RemoveAll(pending => local.Contains(pending));
        int next = 0;
        foreach (var pending in local)
        {
            int at = (pending.Declaration as RoutineDeclarationSyntax)?.Heading.Name.Span.Start ?? int.MaxValue;
            while (next < names.Count && names[next].Name.Position <= at) HintPrivateNeverUsed(unit, names[next++], end);
            ReportUnsatisfied([pending]);
        }
        while (next < names.Count) HintPrivateNeverUsed(unit, names[next++], end);
    }

    /// <summary>The routine that declares a type, or the type it is declared in, however deep; null for a unit's.</summary>
    static RoutineSymbol? DeclaringRoutine(TypeSymbol type)
    {
        Symbol? container = type.Container;
        while (container is TypeSymbol outer) container = outer.Container;
        return container as RoutineSymbol;
    }

    /// <summary>
    /// E2065 for each of the routines not implemented, at its name, named as dcc64 37.0 names it: after its type's name
    /// ('TFoo.Bar'), a record's of no name the name E2010 gives it (':1.M', ':TG.:1.M'; TypeRelations.MessageName); a routine
    /// outside types on the line where dcc64 has read it (TO-DO-PAS "Native Pascal: E2267, E2023 and E2065 for Forward
    /// Declarations as dcc64's", its probes): a forward one's at its forward directive, one of a unit's interface at its
    /// heading's semicolon, a method's on its name's line. A refused declaration dcc64 keeps (KeepRefusedRoutine): a forward
    /// one repeating a declaration waits with that one, under its name; one of no name is named '.1', '.2'.
    /// </summary>
    void ReportUnsatisfied(List<RoutineSymbol> routines)
    {
        foreach (var routine in routines)
        {
            if ((repeatedForwards.GetValueOrDefault(routine) ?? routine).Implementation is not null) continue;
            // An unimplemented partial method has its calls erased at lowering time and never triggers E2065.
            if (routine.IsPartial) continue;
            // An abstract method that is not virtual waits for no body where its type declares a virtual abstract one (Binder.Objects.cs).
            if (SparedBody(routine)) continue;
            var at = routine.Declaration is RoutineDeclarationSyntax declaration ? (SyntaxNode)declaration.Heading.Name : routine.Declaration!;
            bool nameless = namelessRoutines.TryGetValue(routine, out var number);
            var name = nameless ? number! : (routine.Container is TypeSymbol { Name.Length: 0 } anonymous ? TypeRelations.MessageName(anonymous) + "." + routine.Name
                : routine.QualifiedName) + TypeParameterSuffix(routine);
            // One implemented in what the parser read after a program's missing dot, left unbound, where dcc64 37.0 binds it.
            if (routine is { Container: not TypeSymbol, Declaration: RoutineDeclarationSyntax { Heading: var heading } read })
            {
                var forward = read.Directives.FirstOrDefault(directive => directive.Keyword.Text.Equals("forward", StringComparison.OrdinalIgnoreCase));
                Reading(At(forward?.Keyword ?? heading.Semicolon ?? heading.LastToken()!), () => Report(at, (s, t) => BindingErrors.UnsatisfiedForward(s, t, name)));
            }
            else Report(at, (s, t) => BindingErrors.UnsatisfiedForward(s, t, name));
        }
    }

    /// <summary>
    /// A generic method's type parameters as dcc64 37.0 writes them after its name in E2037 and E2065: its declaration's list
    /// without its blanks, constraints included ('M&lt;T:class,constructor&gt;', 'M&lt;T;U:IShow&gt;', 'M&lt;T,U:IShow&gt;'; TO-DO-PAS
    /// "Native Pascal: A Generic Method's Constraints in Its Implementation as dcc64's"); none for a routine of none.
    /// </summary>
    static string TypeParameterSuffix(RoutineSymbol routine) =>
        routine.Declaration is RoutineDeclarationSyntax { Heading.TypeParameters: { } list } ? string.Concat(list.DescendantTokens().Select(token => token.Text)) : "";

    // ----- Declarations -----

    /// <summary>The table a declaration in a scope goes into, and the one it must not clash with besides (the interface's).</summary>
    static SymbolTable? OtherTable(Scope scope, Section section) =>
        section == Section.Implementation && scope.Owner is UnitSymbol unit ? unit.Interface : null;

    /// <summary>Declarations, each with its values taken under the {$T} in force at the token after it (TypeRelations.TypedPointers, SettingsAfter).</summary>
    void BindDeclarations(IReadOnlyList<DeclarationSyntax> declarations, Scope scope, Symbol container, Section section)
    {
        foreach (var declaration in declarations)
            UnderTypedPointers(SettingsAfter(declaration), () => BindDeclaration(declaration, scope, container, section));
    }

    void BindDeclaration(DeclarationSyntax declaration, Scope scope, Symbol container, Section section)
    {
        switch (declaration)
        {
            case LabelSectionSyntax labels:
                foreach (var label in labels.Labels)
                {
                    var token = label.FirstToken()!;
                    var symbol = new LabelSymbol(LabelName(token), label) { Container = container };
                    Declare(scope, symbol, token, section);
                }
                break;
            case ConstSectionSyntax constants:
                bool resourceStrings = constants.Keyword.Kind == SyntaxKind.ResourceStringKeyword;
                foreach (var constant in constants.Declarations) BindConstant(constant, scope, scope.Table!, container, section, resourceStrings);
                break;
            case TypeSectionSyntax types:
                BindTypeSection(types.Declarations, scope, scope.Table!, container, section);
                break;
            case VarSectionSyntax variables:
                var kind = variables.Keyword.Kind == SyntaxKind.ThreadVarKeyword ? VariableKind.ThreadVar
                    : section == Section.Local ? VariableKind.Local : VariableKind.Global;
                foreach (var variable in variables.Declarations) BindVariable(variable, scope, container, section, kind);
                break;
            case RoutineDeclarationSyntax routine:
                // A local routine of a generic method, of a method of a generic type or of a type declared in one, or of a routine
                // nested in either: E2570 at its name, bound all the same, as dcc64 37.0 reports it and goes on.
                if (section == Section.Local && container is RoutineSymbol outer && InGenericBody(outer))
                    Report(routine.Heading.Name, BindingErrors.LocalRoutineInGeneric);
                BindRoutine(routine, scope, container, section);
                break;
            case ExportsSectionSyntax exports:
                // Each export's routine, the first of its name, which the lowering exports (Lowerer.Exports.cs), and its
                // name 'X' and index N.
                foreach (var item in exports.Items)
                {
                    if (LookupName(item.Name, scope) is { Count: > 0 } found) compilation.Reference(item.Name, found[0]);
                    foreach (var specifier in item.Specifiers)
                        foreach (var value in specifier.Values) BindExpression(value, scope);
                }
                break;
            case StatementSectionSyntax statements:
                // An initialization or a finalization among a unit's interface declarations, refused, its statements bound in
                // their place, as dcc64 37.0 binds them (Parser.ParseInterfaceStatements).
                BindStatements(statements.Statements, new Scope(new SymbolTable(), scope));
                break;
        }
    }

    /// <summary>
    /// Whether a routine's body is generic code, where dcc64 37.0 declares no local routine (E2570; TO-DO-PAS "Native Pascal: E2570
    /// for a Local Procedure in a Generic Method, as dcc64", its probes): a generic method's, a method's of a generic type or of a
    /// type declared in one, and a routine's nested in such a body. A generic routine outside types, Native Pascal's extension
    /// (the Language Reference's section 13, item 2), which dcc64 has no rule for, keeps its nested routines.
    /// </summary>
    static bool InGenericBody(Symbol symbol)
    {
        for (Symbol? around = symbol; around is not null and not UnitSymbol; around = around.Container)
            if (around is RoutineSymbol { Arity: > 0, Container: TypeSymbol } or TypeSymbol { Arity: > 0 }) return true;
        return false;
    }

    /// <summary>
    /// Declares a symbol in a table: E2004 where its name is declared there already (or in the interface, for the
    /// implementation), except overloads all marked overload of different keys and generic types of different arities;
    /// overloads of one key (TypeRelations.SameOverloadKey: the same parameters whatever the results, NativeInt the same as
    /// Int64) are refused as dcc64 37.0 refuses them (ReportSameOverload), a type's methods not all overload so too
    /// (ReportUnmarkedOverload: E2254, E2267), a type's method of an earlier one's key declared all the same (E2252;
    /// KeepsSameKey), and routines outside types not all overload as dcc64 refuses them (DeclareUnmarkedOverload); E2004 too
    /// where it was reported undeclared there before (DeclaredAfterUndeclared), and for a local of an object type's method
    /// named as a member of its type (NamesObjectMember), declared all the same. A variable, a constant or a field declared
    /// again takes the name after its E2004 (SymbolTable.Replace); another symbol is refused.
    /// </summary>
    bool Declare(SymbolTable table, Symbol symbol, SyntaxToken at, SymbolTable? other = null)
    {
        if (table == routineBeingBound?.Locals && (NamesObjectMember(routineBeingBound, symbol.Name)
            || differedNames is var (differed, names) && differed == routineBeingBound && names.Contains(symbol.Name) && symbol is not ParameterSymbol))
            Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, symbol.Name));
        var existing = table.Find(symbol.Name) ?? other?.Find(symbol.Name);
        if (existing is null)
        {
            // A generic type is no name reported undeclared (LostGen<T> after LostGen), as dcc64 37.0 takes it (TO-DO-PAS "Native
            // Pascal: E2065 for a Class or Routine Not Declared After E2004", its probes).
            if ((ReportedUndeclared(table, symbol.Name) || ReportedUndeclared(other, symbol.Name)) && !(symbol is TypeSymbol generic && DeclaredArity(generic) > 0)
                && !DeclaredAfterUndeclared(symbol, at)) return false;
            table.Add(symbol);
            return true;
        }
        if (symbol is RoutineSymbol routine && existing.TrueForAll(s => s is RoutineSymbol))
        {
            bool overloads = routine.IsOverload && existing.TrueForAll(s => ((RoutineSymbol)s).IsOverload);
            if (overloads)
            {
                if (existing.Find(s => SameKey((RoutineSymbol)s, routine)) is RoutineSymbol same)
                {
                    ReportSameOverload(routine, same, at);
                    if (!KeepsSameKey(routine)) return false;
                }
                table.Add(symbol);
                return true;
            }
            if (routine is { Container: TypeSymbol, Declaration: RoutineDeclarationSyntax declaration } && routine.Unit?.View is null)
            {
                // Among a call's overloads only where the earlier one of its key is overload: of two procedure M; a call
                // takes the one dcc64 37.0 kept (TO-DO-PAS "Native Pascal: A Method Kept After E2252 Called Without
                // Arguments, as dcc64", its probes: O.M of two M, B(1) of B(X: Integer) and B(X: Integer); overload no
                // error; C(1) of C(X: Integer); overload and C(X: Integer) E2251).
                if (!ReportUnmarkedOverload(routine, existing, at, declaration) || !KeepsSameKey(routine)
                    || !existing.Exists(s => s is RoutineSymbol { IsOverload: true } earlier && SameKey(earlier, routine))) return false;
                table.Add(symbol);
                return true;
            }
            if (routine is { Declaration: RoutineDeclarationSyntax } && routine.Unit?.View is null)
                return DeclareUnmarkedOverload(table, routine, existing, at);
        }
        // Types of one name and different numbers of type parameters (TProc, TProc<T>), as Delphi's.
        if (symbol is TypeSymbol type && existing.TrueForAll(s => s is TypeSymbol other2 && DeclaredArity(other2) != DeclaredArity(type)))
        {
            table.Add(symbol);
            return true;
        }
        // A constructor, a destructor or a class operator outside a type named as another symbol (class operator C.Add after
        // const C = 1, the heading's rest skipped after C): E2037, as dcc64 37.0 reports it, where a procedure's or a
        // function's is E2004 (TO-DO-PAS "Native Pascal: What Section 16, Item 50 Still Lists After E2379, as dcc64", its probes).
        if (symbol is RoutineSymbol { RoutineKind: RoutineKind.Constructor or RoutineKind.Destructor or RoutineKind.Operator }
            && symbol.Container is not TypeSymbol)
        {
            // A constructor's or a destructor's on the line of the token after its name, where dcc64's reading is, where that is
            // a later line (constructor Create then its semicolon or its parameters on a line of their own; TO-DO-PAS "Native
            // Pascal: E2037's Place for a Constructor's Heading Named After a Variable, as dcc64", its probes); else at the name,
            // ahead of the parser's errors after it (constructor C.Create after const C = 1, its "';' expected" left out).
            var after = After(at);
            if (symbol is RoutineSymbol { RoutineKind: not RoutineKind.Operator } && after.Position < at.Source.Length
                && at.Source.GetLinePosition(after.Position).Line > at.Source.GetLinePosition(at.Span.Start).Line)
                Reading(after, () => Report(at, (s, t) => BindingErrors.DeclarationDiffers(s, t, symbol.Name)));
            else Report(at, (s, t) => BindingErrors.DeclarationDiffers(s, t, symbol.Name));
        }
        else Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, symbol.Name));
        // A variable, a constant, a field or an enumeration's member declared again takes the name from what it names (a
        // variable, a constant, a type, a routine; a parameter, by a local), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal:
        // A Redeclaration After E2004, as dcc64", its probes: V: Integer; V: string; then V := 1 E2010), in the implementation
        // over the interface's too; a type or a routine is refused.
        if (symbol is VariableSymbol or ConstantSymbol or FieldSymbol && symbol.Unit?.View is null)
        {
            table.Replace(symbol);
            return true;
        }
        return false;
    }

    /// <summary>A type's number of type parameters, its declaration's before they are bound.</summary>
    static int DeclaredArity(TypeSymbol type) => type.Declaration is TypeDeclarationSyntax { TypeParameters: { } parameters } ? parameters.Parameters.Count : type.Arity;

    bool Declare(Scope scope, Symbol symbol, SyntaxToken at, Section section) => Declare(scope.Table!, symbol, at, OtherTable(scope, section));

    /// <summary>
    /// Whether an overload is of an earlier one's key: TypeRelations.SameOverloadKey's in source; in a C# library's view, whose
    /// text npas writes (a class's static function Create beside the parameterless constructor it hides), SameOverload's.
    /// </summary>
    static bool SameKey(RoutineSymbol earlier, RoutineSymbol routine) =>
        routine.Unit?.View is not null ? TypeRelations.SameOverload(earlier, routine) : TypeRelations.SameOverloadKey(earlier, routine);

    /// <summary>
    /// dcc64 37.0's errors for an overload of the key of an earlier one (TypeRelations.SameOverloadKey), as its probes show
    /// them (TO-DO-PAS "Native Pascal: Overload Declaration Errors as dcc64 Reports Them"): a type's method E2252 (function
    /// R: Int64 and function R: Byte too), a conversion operator of the same result E2301; another routine E2004, after
    /// E2037 where both are declared without their bodies (forward, in the interface) and its heading differs as an
    /// implementation's would (ReportDiffers: its parameters' types, names, modifiers or default values, or its result;
    /// SameHeading) or it names another calling convention (ReportConventionDiffers; TO-DO-PAS "Native Pascal: E2037 for Two
    /// Declarations of One Key Differing Only in Calling Convention", its probes), where dcc64 knows it is no implementation
    /// of the earlier one, whether all are overload or not (TO-DO-PAS "Native Pascal: E2267 and E2254 for Routines of One
    /// Name Not All overload", its probes): where the earlier one waits for its body, a forward one at its last directive (on
    /// that line), one of a unit's interface at the token after it (its next line where that token is on one); else where
    /// dcc64 has read the heading to its semicolon (procedure T(X: Integer) after T(X: Integer) with its body, overload or
    /// inline on the next line, on the heading's line). The routine refused is kept as dcc64 keeps it (KeepRefusedRoutine).
    /// </summary>
    void ReportSameOverload(RoutineSymbol routine, RoutineSymbol same, SyntaxToken at)
    {
        var name = routine.Name;
        if (routine.Container is TypeSymbol)
        {
            Report(at, (s, t) => TypeRelations.IsConversionOperator(routine)
                ? BindingErrors.IdenticalParametersAndResult(s, t, name) : BindingErrors.IdenticalParameters(s, t, name));
            return;
        }
        if (routine.Declaration is not RoutineDeclarationSyntax declaration)
        {
            Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name));
            return;
        }
        bool waiting = declaration.Body is null && same is { Implementation: null, IsExternal: false, Declaration: RoutineDeclarationSyntax { Body: null } };
        if (waiting)
        {
            if (!SameHeading(same, routine)) ReportDiffers(declaration.Heading, at, name);
            ReportConventionDiffers(same, declaration, at, name);
        }
        var directives = declaration.Directives;
        var heading = declaration.Heading;
        var place = IsCut(heading) ? At(heading.Name.FirstToken()!) : !waiting ? At(heading.Semicolon ?? heading.LastToken()!)
            : routine.IsForward && directives.Count > 0 ? At(directives[directives.Count - 1].Keyword) : After(declaration);
        Reading(place, () => Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name)));
    }

    /// <summary>
    /// Whether the parser cut a routine's heading at a dot the binder forced an error at (procedure TNope.M; ResolveMethodOwner,
    /// Parser.ParseRoutineHeading): dcc64 37.0 reports a redeclaration of TNope (E2004) at its name, before the error at the
    /// dot, which its flood control then leaves out (a function's after its E2023, left out itself; TO-DO-PAS "Native
    /// Pascal: A Method's Implementation of a Class No Scope Declares, as dcc64", its probes).
    /// </summary>
    bool IsCut(RoutineHeadingSyntax heading) =>
        heading is { Name: IdentifierNameSyntax, Parameters: null, Semicolon: { } semicolon }
        && semicolon.LeadingTrivia.FirstOrDefault(t => t.Kind == SyntaxKind.SkippedTokensTrivia) is { Text: "." } dot
        && compilation.WasForced(dot.Source, dot.Position);

    /// <summary>
    /// Whether a type's method refused for an earlier one's key (E2252) is declared all the same, as dcc64 37.0 keeps it among
    /// the overloads a call takes (TO-DO-PAS "Native Pascal: A Method Refused With E2252 Still Among a Call's Overloads", its
    /// probes: C.M(1) of two M(X: Integer) E2251, its related methods both, and an interface's too), an implementation finding
    /// it as before (DeclarationsInOrder): a class's, a record's, an interface's or a helper's, not a conversion operator's
    /// (E2301) nor one of a C# library's view.
    /// </summary>
    static bool KeepsSameKey(RoutineSymbol routine) =>
        routine.Container is TypeSymbol && routine.Unit?.View is null && !TypeRelations.IsConversionOperator(routine);

    /// <summary>
    /// dcc64 37.0's errors for a type's method declared after another of its name where not all are overload, as its probes
    /// show them (TO-DO-PAS "Native Pascal: E2254 for Two Methods of One Name Without overload"; a class's, a record's, an
    /// interface's, a helper's): E2254 at its name where it is not overload, E2267 where it is and an earlier one is not, each
    /// counted by the flood control from its line's start (left out after any error on its line, as dcc64 leaves them out);
    /// then E2252 where an earlier one has its key, where dcc64 has read the declaration, at the token after it (its next
    /// line where that token is on one). True where it reported E2252, a declaration dcc64 keeps among a call's overloads
    /// (KeepsSameKey) where the earlier one of its key is overload (Declare); another is refused (KeepRefused), as dcc64 calls
    /// none of another key (A1(5) of A1 and A1(X: Integer) E2034).
    /// </summary>
    bool ReportUnmarkedOverload(RoutineSymbol routine, List<Symbol> existing, SyntaxToken at, RoutineDeclarationSyntax declaration)
    {
        var name = routine.Name;
        var source = at.Source;
        var lineStart = new ReadingPosition(source, source.LineStarts[source.GetLinePosition(at.Position).Line]);
        // A record's Initialize or Finalize, no overload (CreateRoutine), named as dcc64 37.0 names an operator there ('&op_Initialize').
        var named = routine.RoutineKind == RoutineKind.Operator ? "&op_" + name : name;
        Reading(lineStart, () => Report(at, (s, t) => routine.IsOverload
            ? BindingErrors.PreviousNotMarkedOverload(s, t, named) : BindingErrors.OverloadNotMarked(s, t, named)));
        if (!existing.Exists(s => SameKey((RoutineSymbol)s, routine))) return false;
        Reading(declaration, () => Report(at, (s, t) => BindingErrors.IdenticalParameters(s, t, name)));
        return true;
    }

    /// <summary>
    /// dcc64 37.0's errors for a routine outside types (a unit's, a program's, a nested one; forward, in the interface or with
    /// its body) declared after another of its name in its scope where not all are overload, as its probes show them
    /// (TO-DO-PAS "Native Pascal: E2267 and E2254 for Routines of One Name Not All overload"): E2004 where one has its key
    /// (ReportSameOverload), the routine refused; else E2267 ("Previous declaration ... not marked") where the name has one
    /// routine, not overload, whether this one is overload or not, E2254 where the name has more, or an overload, and this one
    /// is not, none where it has more and this one is overload; at its name, where dcc64 has read the heading to its semicolon
    /// (on that line). Unlike a type's method, the routine is declared all the same, one of the name's overloads, which calls
    /// take and which makes the name's next routine E2254 where it is not overload (P, then P(X) overload E2267, then P(Y)
    /// E2254); one declared without its body waits for it (E2065).
    /// </summary>
    bool DeclareUnmarkedOverload(SymbolTable table, RoutineSymbol routine, List<Symbol> existing, SyntaxToken at)
    {
        if (existing.Find(s => SameKey((RoutineSymbol)s, routine)) is RoutineSymbol same)
        {
            ReportSameOverload(routine, same, at);
            return false;
        }
        bool single = existing.Count == 1 && !((RoutineSymbol)existing[0]).IsOverload;
        if (single || !routine.IsOverload)
        {
            var heading = ((RoutineDeclarationSyntax)routine.Declaration!).Heading;
            var name = routine.Name;
            Reading(IsCut(heading) ? At(heading.Name.FirstToken()!) : At(heading.Semicolon ?? heading.LastToken()!), () => Report(at, (s, t) => single
                ? BindingErrors.PreviousNotMarkedOverload(s, t, name) : BindingErrors.OverloadNotMarked(s, t, name)));
        }
        table.Add(routine);
        return true;
    }

    /// <summary>
    /// E2037 for a heading that differs from the declaration it implements or repeats, at its name, where dcc64 37.0 has read
    /// it to its semicolon (on that line where it is a later one, Reading), from where its flood control counts (Flood): the
    /// E2004 of a method implemented again on the heading's line, at its body, is left out.
    /// </summary>
    void ReportDiffers(RoutineHeadingSyntax heading, SyntaxToken name, string text) =>
        Reading(At(heading.Semicolon ?? heading.LastToken()!), () => Report(name, (s, t) => BindingErrors.DeclarationDiffers(s, t, text)));

    /// <summary>
    /// The name of a method's implementation's second parameter, where a modifier does not start it, which dcc64 37.0 reads
    /// as a directive where a member other than a method has the method's name (TO-DO-PAS "Native Pascal: What dcc64 Reads
    /// After a Broken Property Index List", its probes); null where the heading has no second parameter.
    /// </summary>
    static IdentifierNameSyntax? FieldNamedDirective(RoutineHeadingSyntax heading) =>
        heading.Parameters is { OpenToken: { IsMissing: false, Kind: SyntaxKind.OpenParenToken }, Parameters: { Count: > 1 } parameters }
        && parameters[1] is { Modifier: null, Names: [{ Identifier.IsMissing: false } name, ..] } ? name : null;

    /// <summary>
    /// Whether a method's implementation's second parameter starts with var or const, which dcc64 37.0 reads as the routine's
    /// local section where a member other than a method has the method's name (TO-DO-PAS "Native Pascal: What dcc64 Still
    /// Reads Otherwise After a Broken Property Index List", its probes).
    /// </summary>
    static bool SecondParameterSection(RoutineHeadingSyntax heading) =>
        heading.Parameters is { OpenToken: { IsMissing: false, Kind: SyntaxKind.OpenParenToken }, Parameters: { Count: > 1 } parameters }
        && parameters[1].Modifier is { Kind: SyntaxKind.VarKeyword or SyntaxKind.ConstKeyword };

    /// <summary>
    /// Where a method's implementation's parameter list starts: its parenthesis, or the parenthesis the parser skipped from
    /// where the binder forced an error there (Parser.ParseRoutineHeading), the first token the heading's semicolon's skipped
    /// tokens hold; null where it has none.
    /// </summary>
    static ReadingPosition? HeadingParenthesis(RoutineHeadingSyntax heading)
    {
        if (heading.Parameters is { OpenToken: { IsMissing: false, Kind: SyntaxKind.OpenParenToken } open }) return At(open);
        if (heading.Parameters is not null || heading.Semicolon is not { } semicolon) return null;
        foreach (var trivia in semicolon.LeadingTrivia)
            if (trivia.Kind == SyntaxKind.SkippedTokensTrivia) return trivia.Text == "(" ? new ReadingPosition(semicolon.Source, trivia.Position) : null;
        return null;
    }

    /// <summary>
    /// E2037 for a heading that names a calling convention other than that of the declaration it implements or repeats
    /// (register where that one names none, winapi as stdcall), at its name, where dcc64 37.0 has read the convention, from
    /// where its flood control counts, as its probes show it (TO-DO-PAS "Native Pascal: E2037 for Two Declarations of One Key
    /// Differing Only in Calling Convention": procedure P; stdcall; forward; after procedure P; forward; is E2037, its E2004
    /// at forward left out within 10 columns of stdcall); after an E2037 for its heading too (ReportDiffers), as dcc64 gives
    /// both; none where it names no convention, which then is the declaration's.
    /// </summary>
    void ReportConventionDiffers(RoutineSymbol declared, RoutineDeclarationSyntax later, SyntaxToken name, string text)
    {
        foreach (var directive in later.Directives)
        {
            var convention = directive.Keyword.Text.ToLowerInvariant();
            if (convention is not ("stdcall" or "winapi" or "cdecl" or "safecall" or "pascal" or "register")) continue;
            if ((convention == "winapi" ? "stdcall" : convention) != ConventionOf(declared))
                Reading(At(directive.Keyword), () => Report(name, (s, t) => BindingErrors.DeclarationDiffers(s, t, text)));
            return;
        }
    }

    /// <summary>A second name for a type (<c>TFoo = Integer</c>, the same type to Delphi): E2004 where the name is declared already, or was reported undeclared there (DeclaredAfterUndeclared); E2004 too where it names a member of an object type whose method declares it (NamesObjectMember), declared all the same.</summary>
    void DeclareAlias(SymbolTable table, string name, TypeSymbol target, SyntaxToken at, SymbolTable? other)
    {
        if (table.Find(name) is not null || other?.Find(name) is not null || ReportedUndeclared(table, name) || ReportedUndeclared(other, name))
            Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name));
        else
        {
            if (table == routineBeingBound?.Locals && NamesObjectMember(routineBeingBound, name))
                Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name));
            table.Add(name, target);
        }
    }

    /// <summary>Whether a name was reported undeclared (E2003) where a table's names are known (Binder.cs, "Names no scope declares").</summary>
    bool ReportedUndeclared(SymbolTable? table, string name) => table is not null && undeclared.TryGetValue(table, out var names) && names.Contains(name);

    /// <summary>
    /// A name declared where it was reported undeclared before (ReportedUndeclared), as dcc64 37.0 takes it (TO-DO-PAS
    /// "Native Pascal: E2004 for a Name Declared After It Was Reported Undeclared"): E2004 at the name; a variable, a
    /// constant or an enumeration's member declared all the same (true), whose uses after it are checked as its; a type
    /// or a routine not (false), a type's uses after it E2007, a routine's calls silent (its body is bound all the same).
    /// </summary>
    bool DeclaredAfterUndeclared(Symbol symbol, SyntaxToken at)
    {
        Report(at, (s, t) => BindingErrors.IdentifierRedeclared(s, t, symbol.Name));
        return symbol is not (TypeSymbol or RoutineSymbol);
    }

    /// <summary>
    /// An inline variable's, an inline constant's or a for var loop's variable's name: E2004 where it was reported undeclared
    /// in its routine before (DeclaredAfterUndeclared), names a member of an object type whose method declares it
    /// (NamesObjectMember), or names its routine's local, parameter or Result (an anonymous method's own), in a block inside
    /// too, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index
    /// List", its probes); the variable declared all the same, its block's uses its own.
    /// </summary>
    void CheckInlineName(SyntaxToken name, Scope scope)
    {
        if (ReportedUndeclared(UndeclaredScope(scope)?.Table, name.ValueText) || NamesObjectMember(routineBeingBound, name.ValueText)
            || (anonymousBeingBound?.Routine ?? routineBeingBound)?.Locals?.Find(name.ValueText) is not null)
            Report(name, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name.ValueText));
    }

    /// <summary>
    /// A constant: a true constant's value is a constant expression's (E2026), of its type; a typed constant's is checked
    /// against its type. A resource string is a string loaded at run time, no constant expression's operand. An interface
    /// type's name is a true constant of its GUID, a TGUID without a value the binder knows (Winapi.ShlObj's IDefViewID =
    /// IUnknown; TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and Lookups"). A typed constant is
    /// declared at its name, before its type and its value are read, as dcc64 37.0 declares it (TO-DO-PAS "Native Pascal: An
    /// Untyped Constant's Name Followed by a Comma or a Word, and E2004's Place, as dcc64", its probes): its E2004 before
    /// their errors (K: Lost = 5 E2004 alone, K: Integer = Lost both), its own name one its value may name (P: Pointer = @P
    /// its own address, S: Integer = SizeOf(S) its size, T: Integer = T E2026); a true constant after its value
    /// (DeclareTrueConstant), one of a generic body that each instance gives without a value of its own (ByInstance). A typed
    /// constant of a generic body whose value, or a part of it, each instance gives is ValuedByInstance (CheckTypedValue), and
    /// one of a dynamic array there given a bracketed list with elements E2026 (typedInGenericBody).
    /// </summary>
    void BindConstant(ConstDeclarationSyntax constant, Scope scope, SymbolTable table, Symbol container, Section section, bool resourceString = false)
    {
        BindOwnAttributes(constant, scope);
        var symbol = new ConstantSymbol(constant.Identifier.ValueText, constant)
        {
            Container = container,
            IsTyped = constant.Type is not null,
            IsResourceString = resourceString,
            ValueSyntax = constant.Value,
        };
        var other = section == Section.Implementation ? OtherTable(scope, section) : null;
        if (symbol.IsTyped)
        {
            symbol.Type = errorType;
            Declare(table, symbol, constant.Identifier, other);
            ForceTypedConstantTypeEnd(constant.Type!, scope);
        }
        var type = constant.Type is null ? null : ResolveType(constant.Type, scope);
        object? value;
        var routines = constant.EqualsToken.IsMissing ? RoutineValues(constant.Value) : null;
        if (type is null && routines is not null)
        {
            // procedure or function after a constant's missing =, which dcc64 37.0 reads as an anonymous method
            // (Parser.ParseRoutineValue): its block bound, no E2026 for it, the constant in error (TO-DO-PAS "Native Pascal: A
            // Routine's Word After a Constant's Missing =, as dcc64", its probes: Lost := 1 in it E2003, I := 'a' E2010).
            BindRoutineValues(routines, constant.Value, scope);
            value = null;
            type = errorType;
        }
        else if (constant.EqualsToken.IsMissing && constant.Value is InlineDeclarationExpressionSyntax inline)
        {
            // var or const after a constant's missing =, which dcc64 37.0 reads as an inline declaration (Parser.
            // InlineDeclarationValue): its names declared, the constant in error. A record's, a file's or a variant's typed
            // constant ends before the word instead, which starts a section after it, as for a routine's word below.
            if (type is not null && EndsBeforeRoutineValue(type)) compilation.ForceError(inline.Declaration.FirstToken()!, ParseOptions.NextDeclarationStarts);
            else BindInlineDeclarationValue(inline, scope, table, container, section, type);
            value = null;
            type ??= errorType;
        }
        else if (type is null && !resourceString && TypeNameAsConstant(constant.Value, null, scope))
        {
            value = null;
            type = errorType;
        }
        else if (type is null)
        {
            ForceValueCut(constant.Value, scope);
            int errorsBefore = errorsReported;
            trueConstantValue++;
            var info = BindWantedConstant(constant.Value, scope);
            trueConstantValue--;
            if (!resourceString && info.IsType && info.Type is { } named && TypeRelations.Root(named).TypeKind == TypeKind.Interface)
            {
                // E2232 for an interface without a GUID (C = INoGuid), as dcc64 37.0 reports it (ReportedWithoutGuid).
                ReportedWithoutGuid(constant.Value, info);
                value = null;
                type = SystemType("TGUID");
            }
            else if (!resourceString && !info.IsConstant && !info.IsError && info.Type is { } instanceType && errorsReported == errorsBefore
                && ByInstance(constant.Value))
            {
                // A value each instance of a generic body gives (ByInstance: K = SizeOf(T) * 2), as dcc64 37.0 takes it: no value
                // of its own, of its expression's type, which the lowering gives where it is named (TO-DO-PAS "Native Pascal:
                // SizeOf(T) in a True Constant Inside a Generic Body, as dcc64"); not one whose binding gave an error (K =
                // Abs('a') its E2008, then E2026).
                symbol.IsByInstance = true;
                value = null;
                type = instanceType;
            }
            else
            {
                if (!info.IsConstant && !info.IsError)
                {
                    Reading(constant.Value, () => Report(constant.Value, BindingErrors.ConstantExpressionExpected));
                    info = Failed;
                }
                else if (info.IsError) ReportUndeclaredOperation(constant.Value, scope);
                value = resourceString ? null : info.Value;
                type = !info.IsConstant ? errorType : resourceString ? Types.String : info.Type;
            }
        }
        else
        {
            symbol.Type = type;
            // A custom managed record's typed constant is dcc64 37.0's E2635 where its reading is when it has read the type, at
            // the =, before the value's errors, the value bound all the same; where the = is missing, after the type, before the
            // syntax error there (ManagedInDeclaration; TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom
            // Managed Record's Typed Constant, Initialized, Thread and Absolute Variables, as dcc64", its probes).
            if (ManagedInDeclaration(type, true))
            {
                if (!constant.EqualsToken.IsMissing) Report(constant.EqualsToken, BindingErrors.ManagedRecordConstant);
                else Reading(constant.Type!, () =>
                {
                    beforeSyntaxErrorHere = true;
                    try
                    {
                        Report(constant.Type!, BindingErrors.ManagedRecordConstant);
                    }
                    finally
                    {
                        beforeSyntaxErrorHere = false;
                    }
                });
            }
            // A typed constant's alike, but for E2026 after it where its type takes a pointer (Pointer, a procedural type, a
            // class, an interface): nothing more for another (X: Integer procedure P;, X: string procedure;), as dcc64 37.0's
            // probes show. A record's, a file's or a variant's ends before the word, which starts a routine's declaration after
            // the section, nothing reported for it (X: Variant procedure P; then Y = 1; "Declaration expected but identifier 'Y'
            // found"; TO-DO-PAS "Native Pascal: An Inline Declaration Where a Constant's Value Is Wanted After Its Missing =, as
            // dcc64", its probes): the end forced there (ParseOptions.NextDeclarationStarts, Parser.RoutineValueRead), the second
            // parse's value missing without an error, no E2071 for it.
            var kind = TypeRelations.Root(type).TypeKind;
            if (routines is not null && EndsBeforeRoutineValue(type))
            {
                compilation.ForceError(routines[0].Keyword, ParseOptions.NextDeclarationStarts);
                value = null;
            }
            else if (constant.EqualsToken.IsMissing && constant.Value is IdentifierNameSyntax { Identifier.IsMissing: true } && NextToken(constant) is { } word
                && compilation.ForcedExpectation(word.Source, word.Position) == ParseOptions.NextDeclarationStarts)
                value = null;
            else if (routines is not null
                && kind is not (TypeKind.Pointer or TypeKind.Procedural or TypeKind.Class or TypeKind.ClassReference or TypeKind.Interface or TypeKind.Error))
            {
                BindRoutineValues(routines, constant.Value, scope);
                value = null;
            }
            else
            {
                var outer = (typedInRoutine, typedInGenericBody, typedListRefused, typedValuesByInstance);
                (typedInRoutine, typedInGenericBody, typedListRefused, typedValuesByInstance) =
                    (container is RoutineSymbol, InGenericBody(container), false, 0);
                try
                {
                    value = BindTypedValue(constant.Value, scope, type);
                    symbol.ValuedByInstance = typedValuesByInstance > 0;
                }
                finally
                {
                    (typedInRoutine, typedInGenericBody, typedListRefused, typedValuesByInstance) = outer;
                }
            }
        }
        symbol.Type = type;
        symbol.Value = value;
        if (!symbol.IsTyped) DeclareTrueConstant(constant, symbol, table, other);
    }

    /// <summary>
    /// Whether a typed constant of <paramref name="type"/> ends before a routine's word or an inline declaration's read for
    /// its value after its = is missing, as dcc64 37.0 reads it (BindConstant; TO-DO-PAS "Native Pascal: An Inline
    /// Declaration Where a Constant's Value Is Wanted After Its Missing =, as dcc64", its probes): a record's, a file's and a
    /// variant's.
    /// </summary>
    static bool EndsBeforeRoutineValue(TypeSymbol type) => TypeRelations.Root(type).TypeKind is TypeKind.Record or TypeKind.File or TypeKind.Variant;

    /// <summary>
    /// The anonymous methods of a procedure or a function read for a constant's value after its = is missing
    /// (Parser.RoutineValueRead): the first, then each block after it beyond a missing operator; null for another value.
    /// </summary>
    static List<AnonymousMethodExpressionSyntax>? RoutineValues(ExpressionSyntax value)
    {
        var routines = new List<AnonymousMethodExpressionSyntax>();
        while (value is BinaryExpressionSyntax { OperatorToken.IsMissing: true, Right: AnonymousMethodExpressionSyntax block } binary)
        {
            routines.Add(block);
            value = binary.Left;
        }
        if (value is not AnonymousMethodExpressionSyntax first) return null;
        routines.Add(first);
        routines.Reverse();
        return routines;
    }

    /// <summary>
    /// A procedure's or a function's anonymous methods read for a constant's value (RoutineValues), each bound, and E2671 at a
    /// dot after them, which the parser skipped (Parser.RoutineValueRead), as dcc64 37.0 reports it for a member of what is
    /// no record's (TO-DO-PAS "Native Pascal: An Inline Declaration Where a Constant's Value Is Wanted After Its Missing =, as
    /// dcc64", its probes: N procedure; begin end., the program's end. after a routine declared in it).
    /// </summary>
    void BindRoutineValues(List<AnonymousMethodExpressionSyntax> routines, ExpressionSyntax value, Scope scope)
    {
        foreach (var routine in routines) BindAnonymousMethod(routine, scope);
        if (value.Source is { } source && PositionAfter(source, value.Span.End) is var at && at < source.Text.Length && source.Text[at] == '.')
            Report(BindingErrors.HelperTypeQualifier(source, new TextSpan(at, 1)));
    }

    /// <summary>
    /// An inline variable's or constant's declaration read for a constant's value after its = is missing (Parser.
    /// InlineDeclarationValue), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: An Inline Declaration Where a Constant's
    /// Value Is Wanted After Its Missing =, as dcc64", its probes): bound as among statements (BindInlineVariable,
    /// BindInlineConstant), its names declared in the constant's section, a program's or a unit's variables global ones;
    /// then E2026 at the token after it, but where it has a syntax error, where a variable's value follows = (its E2008
    /// there instead), and where a lone name in error is the value of a declaration without a type (const K = Lost, var V :=
    /// Lost); for a typed constant of a pointer, a class reference or a long string (<paramref name="constantType"/>)
    /// E2010 there instead, the declaration's type 'procedure, untyped pointer or untyped parameter' (X: string var V:
    /// Integer;).
    /// </summary>
    void BindInlineDeclarationValue(InlineDeclarationExpressionSyntax inline, Scope scope, SymbolTable table, Symbol container, Section section,
        TypeSymbol? constantType)
    {
        var declarationScope = table == scope.Table ? scope : new Scope(table, scope);
        (TypeSyntax? type, ExpressionSyntax? value) = (null, null);
        switch (inline.Declaration)
        {
            case InlineVarStatementSyntax inlineVar:
                BindInlineVariable(inlineVar, declarationScope, container, section == Section.Local ? VariableKind.Local : VariableKind.Global);
                if (inlineVar.ColonEquals?.Kind == SyntaxKind.EqualsToken) return;
                (type, value) = (inlineVar.Type, inlineVar.Value);
                break;
            case InlineConstStatementSyntax inlineConst:
                BindInlineConstant(inlineConst, declarationScope);
                (type, value) = (inlineConst.Type, inlineConst.Value);
                break;
        }
        // Its syntax errors from its first name on leave E2026 out; "Identifier expected" at a semicolon skipped before that
        // name (const ; then K = 1;) does not, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: What Is Left of a
        // Constant's Missing = and a Bare New, as dcc64", its probes).
        int nameAt = inline.Declaration is InlineConstStatementSyntax named ? named.Identifier.Position
            : inline.Declaration is InlineVarStatementSyntax { Names: [var first, ..] } ? first.Identifier.Position : 0;
        if (inline.GetDiagnostics().Any(diagnostic => diagnostic.Span.Start >= nameAt)
            || type is null && value is IdentifierNameSyntax && compilation.GetType(value) is null || NextToken(inline) is not { } after)
            return;
        var root = constantType is null ? null : TypeRelations.Root(constantType);
        if (root is { TypeKind: TypeKind.Pointer or TypeKind.ClassReference } || root is not null && IsLongString(root))
        {
            string name = TypeRelations.MessageName(constantType!);
            Report(after, (s, t) => BindingErrors.IncompatibleTypes(s, t, name, "procedure, untyped pointer or untyped parameter"));
        }
        else Report(after, BindingErrors.ConstantExpressionExpected);
    }

    /// <summary>
    /// A typed constant's type whose last name a parenthesis follows that gives it no code page (N: Integer (5);, N:
    /// array[0..1] of Integer (1, 2);, R: TR (A: 1; B: 2);, the parenthesis on the next line too), which dcc64 37.0 reads as
    /// the type's end, "'=' expected but '(' found" there, the parenthesis starting the value, nothing more reported (TO-DO-PAS
    /// "Native Pascal: A Typed Constant's Missing = Before a Parenthesis, as dcc64", its probes): the type's end forced at the
    /// parenthesis (ParseOptions.TypeEndsBeforeValue), which the second parse reads so (Parser.ParseNamedType). A variable's
    /// or a field's type (<paramref name="variable"/>) alike, an AnsiString's code page too, which only a type's declaration
    /// gives in dcc64: "';' expected but '(' found" there, the declaration read on from the next name (V: Integer (5);, V: TE
    /// (A);, a record's F: Integer (5);, V: AnsiString (1252); the parser's ParseVarDeclaration; TO-DO-PAS "Native Pascal: A
    /// Variable's or a Field's Type Followed by a Parenthesis, as dcc64", its probes).
    /// </summary>
    void ForceTypedConstantTypeEnd(TypeSyntax type, Scope scope, bool variable = false)
    {
        var last = type;
        while (last is ArrayTypeSyntax array) last = array.ElementType;
        var open = last switch
        {
            CodePageTypeSyntax codePage when NamedType(codePage.Name, scope) is { } named && (variable || !TypeRelations.IsByteString(named))
                => codePage.OpenParen,
            SubrangeTypeSyntax { DotDot.IsMissing: true, Low: InvocationExpressionSyntax call } when call.Span.Start == last.Span.Start
                && NamedType(call.Expression, scope) is not null => call.Arguments.OpenParen,
            _ => null,
        };
        if (open is not null) compilation.ForceError(open, ParseOptions.TypeEndsBeforeValue);
    }

    /// <summary>The type a name names in scope, looked up without a diagnostic (ForceTypedConstantTypeEnd); null for another name.</summary>
    static TypeSymbol? NamedType(ExpressionSyntax name, Scope scope) =>
        name is IdentifierNameSyntax identifier && scope.Lookup(identifier.Identifier.ValueText) is [TypeSymbol type, ..] ? type : null;

    /// <summary>
    /// A true constant declared after its value, as dcc64 37.0 declares it (TO-DO-PAS "Native Pascal: An Untyped Constant's
    /// Name Followed by a Comma or a Word, and E2004's Place, as dcc64", its probes): its E2004 after its value's errors, the
    /// syntax errors up to its value's last token among them, on its name's line, and counted by dcc64's rule for errors close
    /// together at the column of the token after its value (AfterConstantValue: J = Lost1; K =5; both errors, J = Lost1;K=5;
    /// the E2003 alone; K; then 5 ) on the next line, within 10 columns of the "'=' expected" there, left out, as N; then
    /// X: Integer = 5; after a first N;). Where its value is missing at a token that ended it ("Expression expected but
    /// 'BEGIN' found", the semicolon missing without an error), dcc64's "';' expected" there follows the E2004.
    /// </summary>
    void DeclareTrueConstant(ConstDeclarationSyntax constant, ConstantSymbol symbol, SymbolTable table, SymbolTable? other)
    {
        bool redeclared = false;
        foreach (var diagnostic in Holding(() => Declare(table, symbol, constant.Identifier, other)))
        {
            redeclared |= diagnostic.Diagnostic.Id == "E2004";
            Pass(diagnostic.Diagnostic.Id == "E2004" ? AfterConstantValue(diagnostic, constant, symbol.Container is TypeSymbol) : diagnostic, null);
        }
        if (redeclared && constant.Semicolon is { IsMissing: true, Diagnostics.IsEmpty: true }
            && constant.Value is IdentifierNameSyntax { Identifier: { IsMissing: true, Diagnostics.IsEmpty: false } }
            && NextToken(constant) is { IsMissing: false } next)
            Report(next, (s, t) => AsterErrors.Expected(s, t, "';'", DescribeToken(next)));
    }

    /// <summary>
    /// A true constant's E2004 where dcc64 37.0 gives it (DeclareTrueConstant): after the syntax errors up to its value's
    /// last token, on its name's line at the column of the token after its value for its rule for errors close together; a
    /// class's or a record's constant's (member) at its name's column instead (J = Lost1; K = 5 with K 10 columns after
    /// Lost1 E2003 alone, K = 2; J = Lost with Lost 14 columns after K both errors).
    /// </summary>
    HeldDiagnostic AfterConstantValue(HeldDiagnostic diagnostic, ConstDeclarationSyntax constant, bool member)
    {
        var source = constant.Identifier.Source;
        if (constant.Value.Source != source || constant.Value.LastToken() is not { } last) return diagnostic;
        var name = source.GetLinePosition(constant.Identifier.Position);
        int column = member ? name.Character : source.GetLinePosition(PositionAfter(source, constant.Value.Span.End)).Character;
        int through = Math.Max(diagnostic.Position, PositionAfter(source, last.Position));
        return diagnostic with { Position = through, FloodLine = name.Line, FloodColumn = column };
    }

    /// <summary>
    /// A typed constant's or an initialized variable's value, checked against its type: an array constant's elements
    /// against its elements' type and count (E2072), a record constant's fields against its fields (E2003), and any other
    /// value a constant (E2026; an address, a routine or a class too, for a pointer, a procedural type or a class
    /// reference) that the type takes (E2010, E1012). Its value as the type holds it, where it is a scalar's. A value given
    /// to a file, and an empty () to an array of files, is E2071, as dcc64 37.0 reports it, the value not read, nor the rest
    /// of the record or array constant it is in (refusedInitializations), which dcc64 reads on from the semicolon after it
    /// (TO-DO-PAS "Native Pascal: A Typed Constant of a File Type Refused as dcc64", its probes): the declaration ending at
    /// the next semicolon in it, the section read on after it (ForceDeclarationEnd); a record constant that gives no value to
    /// its record's file fields is taken. So is a value given to a Variant or an OleVariant, a record constant's field's and
    /// an array constant's element's too (TO-DO-PAS "Native Pascal: E2071 for a Typed Constant of a Variant, as dcc64", its
    /// probes), and a dynamic array of variants refuses a bracketed list (VariantListRefused). A whole value refused so that
    /// starts with a name starts the section's next declaration (ForceNextDeclaration). A bracketed list given to a dynamic
    /// array of numbers whose elements hold a name no scope declares is E2026 after it (UndeclaredInList).
    /// </summary>
    object? BindTypedValue(ExpressionSyntax value, Scope scope, TypeSymbol? type)
    {
        var root = type is null || type.TypeKind == TypeKind.Error ? null : TypeRelations.Root(type);
        if (root is { TypeKind: TypeKind.File or TypeKind.Variant }
            || value is RecordConstantSyntax { Fields.Count: 0 } && root is { TypeKind: TypeKind.Array, ElementType: { } element }
                && TypeRelations.Root(element).TypeKind is TypeKind.File or TypeKind.Variant)
        {
            // A value the second parse left out, the next declaration started at its name (ForceNextDeclaration): E2071 at that
            // name, an array constant's last element's too (ArrayEndName).
            if (value is IdentifierNameSyntax { Identifier: { IsMissing: true, Diagnostics.IsEmpty: true } }
                && value.Parent is ConstDeclarationSyntax or VarDeclarationSyntax && NextToken(value.Parent) is { IsMissing: false } name)
                Report(name, BindingErrors.TypeCannotBeInitialized);
            else if (value is IdentifierNameSyntax { Identifier: { IsMissing: true, Diagnostics.IsEmpty: true } } && TokensAfter(value, 1) is [var forcedName]
                && compilation.ForcedExpectation(forcedName.Source, forcedName.Position) == ParseOptions.NextDeclarationStarts)
                Report(forcedName, BindingErrors.TypeCannotBeInitialized);
            else Report(value, BindingErrors.TypeCannotBeInitialized);
            refusedInitializations++;
            ForceDeclarationEnd(value);
            ForceNextDeclaration(value);
            return null;
        }
        if (root is { TypeKind: TypeKind.Record } && !IsGuidType(root) && RecordValueWithoutParenthesis(value)) return null;
        if (value.Parent is ConstDeclarationSyntax or VarDeclarationSyntax)
        {
            if (TypeNameAsConstant(value, root, scope)) return null;
            ForceValueCut(value, scope);
        }
        if (root is { TypeKind: TypeKind.DynamicArray } && VariantListRefused(value, scope, root)) return null;
        int undeclared = undeclaredNames;
        switch (value)
        {
            case ArrayConstantSyntax array:
                BindArrayConstant(array.Elements, array, scope, root);
                return null;
            case ParenthesizedExpressionSyntax single when root is { TypeKind: TypeKind.Array }:
                BindArrayConstant([single.Expression], single, scope, root);
                return null;
            case SetConstructorSyntax ranged when root is { TypeKind: TypeKind.DynamicArray } && HasRange(ranged):
                // A set, as dcc64 37.0 takes it: E2010 'TArray<Integer>' and 'Set' after its elements' errors (BindRangedList).
                if (!BindRangedList(ranged, scope).IsError) Reading(value, () => ReportIncompatible(ranged, type!, TypeRelations.MessageName(type!), "Set"));
                return null;
            case SetConstructorSyntax list when root is { TypeKind: TypeKind.DynamicArray }:
                foreach (var item in list.Elements) BindTypedValue(item, scope, root.ElementType);
                UndeclaredInList(value, root, undeclared);
                ListInGenericBody(value, list.Elements.Count > 0);
                return null;
            // A join of such lists ([1] + [2, 3]), their elements one list's after another's, as dcc64 37.0 takes it (TO-DO-PAS
            // "Native Pascal: Two Bracketed Lists Joined Into a Dynamic Array"): of - or * E2015 at the first, its elements not
            // checked (ListSetOperationRefused); one with a range a set, as an assignment's (E2010 'TInts' and 'Set').
            case BinaryExpressionSyntax join when root is { TypeKind: TypeKind.DynamicArray } && IsListJoin(join) && !JoinedLists(join).Exists(HasRange):
                var lists = JoinedLists(join);
                if (ListSetOperation(join) is null)
                {
                    foreach (var list in lists)
                        foreach (var item in list.Elements) BindTypedValue(item, scope, root.ElementType);
                    UndeclaredInList(value, root, undeclared);
                    ListInGenericBody(value, lists.Exists(list => list.Elements.Count > 0));
                }
                else
                {
                    foreach (var list in lists)
                        foreach (var item in list.Elements) BindExpression(item, scope);
                    ListSetOperationRefused(join);
                }
                return null;
            case RecordConstantSyntax record:
                int refused = refusedInitializations;
                foreach (var field in record.Fields)
                {
                    var found = root is { TypeKind: TypeKind.Record } ? FindMember(root, field.Identifier.ValueText) : null;
                    if (found is not null) compilation.Reference(field, found[0]);
                    else if (root is { TypeKind: TypeKind.Record })
                        Report(field.Identifier, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, field.Identifier.ValueText));
                    BindTypedValue(field.Value, scope, found?[0] is FieldSymbol f ? f.Type : null);
                    if (refusedInitializations != refused) break;
                }
                return null;
        }
        var info = BindWantedConstant(value, scope);
        // A bracketed list's element given to a dynamic array has its list's E2026 after the list (UndeclaredInList).
        if (info.IsError && root is not null && value.Parent?.FirstAncestorOrSelf<SetConstructorSyntax>() is null) ReportUndeclaredOperation(value, scope);
        if (type is null || root is null || info.IsError) return null;
        // Its errors where dcc64 37.0's reading has got to, the token after the value, as an assignment's (TO-DO-PAS "Native
        // Pascal: Diagnostics After an Error Among Declarations Left Out as dcc64's").
        return Reading(value, () => CheckTypedValue(value, info, type, root));
    }

    /// <summary>
    /// A bracketed list, or a + join of such lists, given to a dynamic array of variants at any depth (TArray&lt;Variant&gt;,
    /// TArray&lt;TArray&lt;Variant&gt;&gt;), as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: E2071 for a Typed Constant of a Variant,
    /// as dcc64", its probes): its elements read (BindVariantList), then E2026 at the token after it where a variant is given an
    /// element that is no list ([] and [[]] taken). True where the value is such a list; a list with a range, or a join with
    /// - or *, is left to BindTypedValue (E2010 'Set', E2015).
    /// </summary>
    bool VariantListRefused(ExpressionSyntax value, Scope scope, TypeSymbol root)
    {
        if (!HoldsVariants(root) || VariantJoin(value) is not { } lists) return false;
        bool elements = false;
        foreach (var list in lists) elements |= BindVariantList(list, scope, root);
        if (elements) Reading(value, () => Report(value, BindingErrors.ConstantExpressionExpected));
        return true;
    }

    /// <summary>
    /// A bracketed list's elements given to a dynamic array that holds variants (VariantListRefused): one given to a variant
    /// bound, or E2010 'Variant' and 'Set' where it is a list; an inner list given to a dynamic array of variants read as the
    /// outer one; any other the element type's value (BindTypedValue). True where a variant is given an element that is no list.
    /// </summary>
    bool BindVariantList(SetConstructorSyntax list, Scope scope, TypeSymbol root)
    {
        bool elements = false;
        var element = root.ElementType;
        var elementRoot = element is null || element.TypeKind == TypeKind.Error ? null : TypeRelations.Root(element);
        foreach (var item in list.Elements)
        {
            if (elementRoot is { TypeKind: TypeKind.Variant } && IsListJoin(item))
            {
                if (!BindExpression(item, scope).IsError) Reading(item, () => ReportIncompatible(item, element!, TypeRelations.MessageName(element!), "Set"));
            }
            else if (elementRoot is { TypeKind: TypeKind.Variant })
            {
                BindExpression(item, scope);
                elements = true;
            }
            else if (elementRoot is not null && HoldsVariants(elementRoot) && VariantJoin(item) is { } inner)
                foreach (var innerList in inner) elements |= BindVariantList(innerList, scope, elementRoot);
            else BindTypedValue(item, scope, element);
        }
        return elements;
    }

    /// <summary>Whether a type is a dynamic array of variants, or of such dynamic arrays (VariantListRefused).</summary>
    static bool HoldsVariants(TypeSymbol root) => root is { TypeKind: TypeKind.DynamicArray, ElementType: { } element }
        && TypeRelations.Root(element) is var elementRoot && (elementRoot.TypeKind == TypeKind.Variant || HoldsVariants(elementRoot));

    /// <summary>The lists of a bracketed list or a + join of such lists, without a range (VariantListRefused); null for any other value.</summary>
    static List<SetConstructorSyntax>? VariantJoin(ExpressionSyntax value)
    {
        if (!IsListJoin(value) || ListSetOperation(value) is not null) return null;
        var lists = JoinedLists(value);
        return lists.Exists(HasRange) ? null : lists;
    }

    /// <summary>A typed constant's or an initialized variable's value that is no array or record constant, as bound, checked against its type (BindTypedValue).</summary>
    object? CheckTypedValue(ExpressionSyntax value, ExpressionInfo info, TypeSymbol type, TypeSymbol root)
    {
        // A string or a character constant for an array of characters: E2010 where it does not fit it, as dcc64 37.0 reports
        // it (FitsCharArray: K: array[1..5] of Char = 'abcd' 'array[1..5] of Char' and 'string').
        if (root is { TypeKind: TypeKind.Array, ElementType: { } element } && TypeRelations.Root(element).TypeKind == TypeKind.Char && info.Value is string or char)
        {
            if (!FitsCharArray(type, info)) ReportIncompatible(value, type, TypeRelations.MessageName(type), ValueTypeName(value, info), info.Type);
            return null;
        }
        // An interface type's name as a TGUID's value (C: TGUID = IFoo, an element of an array of TGUID too): E2232 for an
        // interface without a GUID (ReportedWithoutGuid), else E2010 naming 'AnsiString', as dcc64 37.0 refuses it.
        if (IsGuidType(type) && InterfaceNamed(info) is { } guidOf)
        {
            if (!ReportedWithoutGuid(value, guidOf)) Report(value, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(type), "AnsiString"));
            return null;
        }
        if (!info.IsConstant)
        {
            // A resource string is a string's value too (Vcl.Menus' MenuKeyCaps: array[TMenuKeyCap] of string = (SmkcBkSp, …)).
            if (info.Symbol is ConstantSymbol { IsResourceString: true } && TypeRelations.IsAssignable(type, Types.String)) return null;
            // A value each instance of a generic body gives (ByInstance: TC: Integer = SizeOf(T), a record's field or an array's
            // element K * 2 of K = SizeOf(T)), as dcc64 37.0 takes it: no value of its own, the typed constant ValuedByInstance,
            // each instance's global set to the instance's, wrapped to the type (TB: Byte = SizeOf(T) * 100 144 in TBox<Integer>);
            // E2010 where the type does not take it (TS: string = SizeOf(T) 'string' and 'Int64'; TO-DO-PAS "Native Pascal: A
            // Generic Body's Typed Constants Per Instance, as dcc64", its probes).
            if ((typedInRoutine || typedInGenericBody) && info.Type is { } instanceType && ByInstance(value))
            {
                if (TypeRelations.IsAssignable(type, instanceType)) typedValuesByInstance++;
                else ReportIncompatible(value, type, TypeRelations.MessageName(type), TypeRelations.MessageName(instanceType), instanceType);
                return null;
            }
            // In a generic body, any other value that is no constant checked against the type first, as dcc64 37.0 checks it there:
            // E2010 where the type does not take it (TN: Integer = TS of a typed constant of string, 'Integer' and 'string'), E2026
            // where it does (TM: Integer = TI), where outside generic bodies it is E2026 for both (the same task's probes).
            if (typedInGenericBody && !info.IsType && info.Symbol is not RoutineSymbol && value is not AddressOfExpressionSyntax && info.Type is { } valueType
                && !TypeRelations.IsAssignable(type, valueType))
            {
                ReportIncompatible(value, type, TypeRelations.MessageName(type), TypeRelations.MessageName(valueType), valueType);
                return null;
            }
            // A class's name for a class or a string (A: TX = TX, S: string = TX): E2010 naming 'class of TX', as dcc64 37.0
            // reports it (TO-DO-PAS "Native Pascal: A class operator's const Read as a const Section, as dcc64", its probes; for
            // an Integer or an interface E2026, below).
            if (root.TypeKind is TypeKind.Class or TypeKind.String && ClassNameReference(info) is { } classOf)
            {
                Report(value, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(type), TypeRelations.MessageName(classOf)));
                return null;
            }
            // An address (of a variable, a routine, a class) is a typed constant's value too.
            bool address = value is AddressOfExpressionSyntax || info.Symbol is RoutineSymbol || info.IsType && info.Type?.TypeKind == TypeKind.Class;
            if (!address || root.TypeKind is not (TypeKind.Pointer or TypeKind.Procedural or TypeKind.ClassReference))
                Report(value, BindingErrors.ConstantExpressionExpected);
            // A routine for a procedural type or a pointer, as dcc64 37.0 takes it (RoutineValueError); one a procedural type
            // takes is of its signature, as an assignment's (CheckValueFor).
            else if (RoutineValueError(value, info, type, root) is { } refused) Report(value, refused);
            else if (root.TypeKind == TypeKind.Procedural && info.Symbol is RoutineSymbol) CheckValueFor(type, info, value);
            // @X under {$T+}, a pointer to X's type (AddressType): a pointer type it converts to (CP: PByte = @I of an Integer
            // E2010 'PByte' and 'Pointer', as dcc64 37.0 reports it; TO-DO-PAS "Native Pascal: {$T+} and the Type of @X").
            else if (root.TypeKind == TypeKind.Pointer && info.Type is { IsTypedAddress: true } typedAddress && !TypeRelations.IsAssignable(type, typedAddress))
                ReportIncompatible(value, type, TypeRelations.MessageName(type), TypeRelations.MessageName(typedAddress), typedAddress);
            // A class's name, of class of the class (ClassNameReference): a class reference type of it or of an ancestor (E2010).
            else if (root.TypeKind == TypeKind.ClassReference && ClassNameReference(info) is { } reference && !TypeRelations.IsAssignable(type, reference))
                Report(value, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(type), TypeRelations.MessageName(reference)));
            return null;
        }
        // P: Pointer = 0: nil (ZeroToNil).
        if (ZeroToNil(type, info, value))
        {
            ConvertZeroToNil(type, value);
            return NilValue.Instance;
        }
        return ConstantFor(type, info, value, stored: true);
    }

    /// <summary>
    /// dcc64 37.0's error for a routine or its address given as a typed constant's or an initialized variable's value, null
    /// where the type takes it (TO-DO-PAS "Native Pascal: A Procedural Global or Typed Constant Initialized With a Routine"):
    /// a procedural type or a method pointer takes a routine's name, not its address (E2026), and a method's only named
    /// through a type (TFoo.ClassClick; Self's or an object's is no constant, E2026), a static class method's anywhere; a
    /// reference to type takes neither (E2010 for the address, a Pointer to dcc64), and it and a pointer take a routine's
    /// name as its call without arguments (RoutineCalled).
    /// </summary>
    Func<SourceText, TextSpan, AsterDiagnostic>? RoutineValueError(ExpressionSyntax value, ExpressionInfo info, TypeSymbol type, TypeSymbol root)
    {
        bool address = value is AddressOfExpressionSyntax;
        if (root.TypeKind == TypeKind.Procedural && !root.IsReference)
        {
            if (address) return BindingErrors.ConstantExpressionExpected;
            return info.Symbol is RoutineSymbol { Container: TypeSymbol, IsStatic: false } && !NamedThroughType(value) ? BindingErrors.ConstantExpressionExpected : null;
        }
        if (root.TypeKind == TypeKind.Procedural && address)
            return (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(type), "Pointer");
        if (address || info.Symbol is not RoutineSymbol routine || root.TypeKind is not (TypeKind.Procedural or TypeKind.Pointer)) return null;
        return RoutineCalled(type, info.Candidates ?? new List<RoutineSymbol> { routine });
    }

    /// <summary>Whether a routine's name is named through a type (TFoo.Show, Unit.TFoo.Show, string.Helped), not bare or through a value.</summary>
    bool NamedThroughType(ExpressionSyntax value) =>
        value is MemberAccessExpressionSyntax member
        && (member.Expression is StringTypeSyntax
            || compilation.GetSymbol(member.Expression is MemberAccessExpressionSyntax qualified ? qualified.Name : member.Expression) is TypeSymbol);

    /// <summary>
    /// dcc64 37.0's error for a routine's name where a type takes no routine (a reference to type's or a pointer's typed
    /// constant): its call without arguments, which needs some of every overload (E2035), gives no value of a procedure
    /// (E2010, named as dcc64 names it), and of a function a value of another type (E2010) or no constant (E2026).
    /// </summary>
    static Func<SourceText, TextSpan, AsterDiagnostic> RoutineCalled(TypeSymbol type, IReadOnlyList<RoutineSymbol> overloads)
    {
        var callable = overloads.FirstOrDefault(overload => overload.Parameters.All(parameter => parameter.DefaultValue is not null));
        if (callable is null) return BindingErrors.NotEnoughParameters;
        if (callable.ReturnType is not { } result)
            return (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(type), "procedure, untyped pointer or untyped parameter");
        return TypeRelations.IsAssignable(type, result) ? BindingErrors.ConstantExpressionExpected
            : (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(type), TypeRelations.MessageName(result));
    }

    /// <summary>
    /// An array constant's elements, each of its array type's elements' type (an array of the other dimensions, for one of
    /// several), then its count of elements checked (CheckElementCount), unless one given to a file or a variant was refused.
    /// </summary>
    void BindArrayConstant(IReadOnlyList<ExpressionSyntax> elements, SyntaxNode at, Scope scope, TypeSymbol? array)
    {
        TypeSymbol? element = null;
        if (array is { TypeKind: TypeKind.Array } && array.IndexTypes.Count > 0)
        {
            if (array.IndexTypes.Count == 1) element = array.ElementType;
            else
            {
                element = new TypeSymbol("", TypeKind.Array, null) { ElementType = array.ElementType, IsPacked = array.IsPacked };
                for (int i = 1; i < array.IndexTypes.Count; i++) element.IndexTypes.Add(array.IndexTypes[i]);
            }
        }
        else if (array is { TypeKind: TypeKind.DynamicArray }) element = array.ElementType;
        // The elements after one given to a file (E2071) not read (BindTypedValue).
        int refused = refusedInitializations;
        foreach (var item in elements)
        {
            BindTypedValue(item, scope, element);
            if (refusedInitializations != refused) break;
        }
        if (array is { TypeKind: TypeKind.Array } && array.IndexTypes.Count > 0 && refusedInitializations == refused) CheckElementCount(at, elements.Count, array);
    }

    /// <summary>The values given to files the binder has refused (E2071; BindTypedValue), to leave the rest of their constant unread.</summary>
    int refusedInitializations;

    /// <summary>
    /// Whether the typed constant being bound is declared in a generic body (BindConstant, InGenericBody), where dcc64 37.0 takes
    /// no bracketed list with elements for a dynamic array (TO-DO-PAS "Native Pascal: A Generic Body's Typed Constants Per
    /// Instance, as dcc64", its probes: D: TArray&lt;Integer&gt; = [1] E2026, = [] and = nil taken); whether its E2026 is reported,
    /// once for the constant (typedListRefused, ListInGenericBody).
    /// </summary>
    bool typedInGenericBody, typedListRefused;

    /// <summary>
    /// Whether the typed constant being bound is declared in a routine (BindConstant), whose value each instance of a generic
    /// routine (standalone or in a type) may give (CheckTypedValue); a generic type's own typed constant is covered by
    /// typedInGenericBody (TO-DO-PAS "Native Pascal: A Typed Constant a Generic Type Declares, Each Instance's Own, as dcc64").
    /// </summary>
    bool typedInRoutine;

    /// <summary>The values of the typed constant being bound that each instance gives (CheckTypedValue), which make it ValuedByInstance.</summary>
    int typedValuesByInstance;

    /// <summary>
    /// A bracketed list with elements given to a dynamic array in a typed constant of a generic body (typedInGenericBody): E2026
    /// after it, once for the constant, as dcc64 37.0 reports it (S: array[0..1] of TArray&lt;Integer&gt; = ([1], [2]) one).
    /// </summary>
    void ListInGenericBody(ExpressionSyntax value, bool hasElements)
    {
        if (!typedInGenericBody || typedListRefused || !hasElements) return;
        typedListRefused = true;
        Reading(value, () => Report(value, BindingErrors.ConstantExpressionExpected));
    }

    /// <summary>
    /// After a value refused in a typed constant's or an initialized variable's record or array constant (E2071; BindTypedValue),
    /// its declaration's end forced at the next semicolon in the declaration, where that is not its own (ForceError,
    /// ParseOptions.DeclarationEnds): the second parse ends the constant there and reads on after it, the tokens after it
    /// declarations of the section, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: FilePos and FileSize of a Text File,
    /// as dcc64", its probes: (A: 1; F: 5; then G: ()) on the next line, "Identifier expected but ')' found"; B: 2) a typed
    /// constant B, "'..' expected but ')' found", a later B E2004; Z: Integer = 4; a typed constant Z).
    /// </summary>
    void ForceDeclarationEnd(ExpressionSyntax value)
    {
        SyntaxNode? declaration = value.Parent;
        while (declaration is not (null or ConstDeclarationSyntax or VarDeclarationSyntax)) declaration = declaration.Parent;
        var (whole, ending) = declaration switch
        {
            ConstDeclarationSyntax constant => (constant.Value, constant.Semicolon),
            VarDeclarationSyntax variable => (variable.Initializer, variable.Semicolon),
            _ => (null, null),
        };
        if (whole is null || whole == value || value.LastToken() is not { } last) return;
        bool past = false;
        foreach (var token in declaration!.DescendantTokens())
        {
            if (!past)
            {
                past = token == last;
                continue;
            }
            if (token.Kind != SyntaxKind.SemicolonToken || token.IsMissing) continue;
            if (token != ending) compilation.ForceError(token, ParseOptions.DeclarationEnds);
            return;
        }
    }

    /// <summary>
    /// After a file's or a variant's whole value refused in a typed constant or an initialized variable of a program's, a
    /// unit's, a routine's or a type's section (E2071; BindTypedValue), where the value starts with a name: the declaration's
    /// end forced before that name, which the second parse reads as the section's next declaration (ForceError,
    /// ParseOptions.NextDeclarationStarts), as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: What dcc64 Reads After E2071 of
    /// a Variant's Constant", its probes: V: Variant = N = 3; declares N; V: Variant = K; then X: Integer = 5; "'=' expected
    /// but ';' found", X undeclared and K redeclared, as after K; alone; F: Text = K; alike). A class's, a record's, a
    /// helper's or an old-style object type's constant alike (TO-DO-PAS "Native Pascal: A Class's Variant Constant Whose
    /// Value Starts With a Name, as dcc64", its probes: V: Variant = K = 4; declares TC.K; V: Variant = K; then end
    /// "Expression expected", then public "Undeclared identifier: 'public'").
    /// </summary>
    void ForceNextDeclaration(ExpressionSyntax value)
    {
        bool whole = value.Parent switch
        {
            ConstDeclarationSyntax constant => constant.Value == value,
            VarDeclarationSyntax variable => variable.Initializer == value && variable.InitializerToken?.Kind == SyntaxKind.EqualsToken,
            _ => false,
        };
        var name = whole ? value.FirstToken() : ArrayEndName(value)?.Identifier;
        if (name is not { Kind: SyntaxKind.IdentifierToken, IsMissing: false }) return;
        compilation.ForceError(name, ParseOptions.NextDeclarationStarts);
    }

    /// <summary>
    /// A record's typed constant's or initialized variable's whole value that does not start with a parenthesis, which dcc64
    /// 37.0's parser refuses by the type, "'(' expected" at its first token (TO-DO-PAS "Native Pascal: A Record's Value
    /// Without Its Parenthesis and a Hint Directive Before a Variable's =, Read as dcc64", its probes). One that starts with
    /// a name ends before it, the name the section's next declaration, as after a variant's E2071 (ForceNextDeclaration;
    /// K: TP = N; then J: Integer = 1;, N redeclared and J undeclared, its value; V: TP = N; then J: Integer; N and J
    /// variables of Integer); one that starts with another token has it skipped by the second parse, the semicolon wanted
    /// after it (ParseOptions.RecordValueParenthesis: K: TP = 'x'; nothing more, K: TP = ; then J: Integer = 1; "';'
    /// expected but identifier 'J' found"); so too the declaration's semicolon where the value is missing there (K: TP = ;,
    /// K: TP; without its =, the "'(' expected" there left out within 10 columns of its "'=' expected"). True where the value
    /// is such, nothing more checked of it. A TGUID's value is an expression, a string's, as dcc64 reads it (G: TGUID = N;
    /// E2010 'Integer' and 'AnsiString'), which BindTypedValue leaves out.
    /// </summary>
    bool RecordValueWithoutParenthesis(ExpressionSyntax value)
    {
        var declaration = value.Parent;
        SyntaxToken? semicolon;
        switch (declaration)
        {
            case ConstDeclarationSyntax constant when constant.Value == value:
                semicolon = constant.Semicolon;
                break;
            case VarDeclarationSyntax variable when variable.Initializer == value && variable.InitializerToken?.Kind == SyntaxKind.EqualsToken:
                semicolon = variable.Semicolon;
                break;
            default:
                return false;
        }
        if (value is IdentifierNameSyntax { Identifier: { IsMissing: true } missing })
        {
            // The second parse's: ended before the name forced as the next declaration, or a token skipped (its trivia).
            if (missing.Diagnostics.IsEmpty && NextToken(declaration) is { IsMissing: false } name
                && compilation.ForcedExpectation(name.Source, name.Position) == ParseOptions.NextDeclarationStarts)
            {
                Report(name, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(name)));
                return true;
            }
            if (missing.LeadingTrivia.Any(trivia => trivia.Kind == SyntaxKind.SkippedTokensTrivia)) return true;
            if (semicolon is { IsMissing: false } && NextToken(value) == semicolon && !compilation.ForceError(semicolon, ParseOptions.RecordValueParenthesis))
                Report(semicolon, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(semicolon)));
            return true;
        }
        if (value.FirstToken() is not { IsMissing: false } first || first.Kind == SyntaxKind.OpenParenToken) return false;
        if (first.Kind == SyntaxKind.IdentifierToken)
        {
            Report(first, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(first)));
            ForceNextDeclaration(value);
            return true;
        }
        if (!compilation.ForceError(first, ParseOptions.RecordValueParenthesis)) Report(first, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(first)));
        return true;
    }

    /// <summary>
    /// The name alone that ends the array constant of a constant's value a refused value is in (E2071; ForceNextDeclaration),
    /// its last element at any depth ((K), (1, K), ((K))), where dcc64 37.0 reads on from that name as the section's next
    /// declaration, as from a whole value that starts with a name (TO-DO-PAS "Native Pascal: An Array Constant Ending at a
    /// Name Alone or Missing Its Closing Parenthesis, as dcc64", its probes: (K); then W = 5;, W undeclared, the value of the
    /// constant K); null where the last element is no name alone ((K, 1), (K + 1)).
    /// </summary>
    static IdentifierNameSyntax? ArrayEndName(ExpressionSyntax value)
    {
        SyntaxNode node = value;
        while (node.Parent is ParenthesizedExpressionSyntax or SeparatedSyntaxList<ExpressionSyntax> { Parent: ArrayConstantSyntax })
            node = node.Parent is SeparatedSyntaxList<ExpressionSyntax> list ? list.Parent! : node.Parent;
        if (node == value || node.Parent is not ConstDeclarationSyntax constant || constant.Value != node) return null;
        var last = constant.Value;
        while (true)
        {
            if (last is ParenthesizedExpressionSyntax parenthesized) last = parenthesized.Expression;
            else if (last is ArrayConstantSyntax { Elements.Count: > 0 } array) last = array.Elements[array.Elements.Count - 1];
            else return last as IdentifierNameSyntax;
        }
    }

    /// <summary>
    /// A dot after a name no scope declares in a constant's, a typed constant's or an initialized variable's whole value
    /// (IsUndeclaredChain: Lost.X, Lost(1).X, (Lost).X, a typed constant's of a type in error), at any depth of it (an
    /// operand, a call's argument, an index, a set's element, an array or a record constant's), the first in the source:
    /// the value's end forced at that dot (ForceError, ParseOptions.ValueCut), as dcc64 37.0 reads it (TO-DO-PAS "Native
    /// Pascal: A Dot After an Undeclared Name in a Constant's Value, as dcc64", its probes): the second parse skips the dot,
    /// wants the closing token of what the value is in at the name after it, ')' of a parenthesis, a call or an array or a
    /// record constant, ']' of a set or an index, else the declaration's ';', by its rule for errors close together, and
    /// reads that name as the section's next declaration (I: Integer = Lost.X = 5; declares X). A unit's dot (System.X)
    /// is none.
    /// </summary>
    void ForceValueCut(ExpressionSyntax value, Scope scope)
    {
        SyntaxToken? first = null;
        foreach (var access in value.DescendantNodes<MemberAccessExpressionSyntax>())
            if ((first is null || access.Dot.Position < first.Position) && IsUndeclaredChain(access.Expression, null, scope)
                && !UnitQualified(access, scope))
                first = access.Dot;
        if (first is not null) compilation.ForceError(first, ParseOptions.ValueCut);
    }

    /// <summary>
    /// A type's name that is no class's (a record's, an enumeration's, a pointer's, an ordinal's or a real's, as Binder.Cuts.cs'
    /// TypecastWithoutParenthesis takes it in statements) as a constant's, a typed constant's of an ordinal or a real type, or
    /// an initialized variable's whole value, or as the left operand of its operators, which dcc64 37.0 reads as a typecast
    /// whose parenthesis is missing (TO-DO-PAS "Native Pascal: A Type's Name Used as a Value, as dcc64", its probes): "'('
    /// expected" at the token after the name; where that token is the declaration's semicolon (C = Integer;), E2026 at the
    /// token after it, E2066 at a begin (const C = Integer; begin), the next declaration read from there; after + or -
    /// (C = Integer + 1;), the operands after it bound, then E2026 at the token after the value where they hold no error;
    /// after another operator (Integer * 2), E2066 at the operand after it, which is not read. Not where no operand follows
    /// the operator, nor where a name follows another operator than + or - (Boolean or True), nor beside is or as, nor a
    /// record's or a pointer's typed constant (TR: TRec = TRec, a record constant's "'(' expected" at the name; C: PInt =
    /// PInt, dcc64's F2084), which dcc64 reads otherwise (the Language Reference's section 16). Whether it is one, reported.
    /// </summary>
    bool TypeNameAsConstant(ExpressionSyntax value, TypeSymbol? root, Scope scope)
    {
        var name = value;
        while (name is BinaryExpressionSyntax inner) name = inner.Left;
        if (name is not IdentifierNameSyntax { Identifier: { IsMissing: false } identifier } || scope.InOpaqueScope()
            || root is not null && root.TypeKind is not (TypeKind.Integer or TypeKind.Enumeration or TypeKind.Boolean or TypeKind.Char
                or TypeKind.Real or TypeKind.Subrange)
            || scope.Lookup(identifier.ValueText) is not [TypeSymbol type]
            || TypeRelations.Root(type).TypeKind is not (TypeKind.Record or TypeKind.Enumeration or TypeKind.Pointer or TypeKind.Integer
                or TypeKind.Boolean or TypeKind.Char or TypeKind.Real or TypeKind.Subrange))
            return false;
        // The token after the name, right after it in the source (no token skipped between them), and the one after that.
        int afterName = PositionAfter(name);
        if (name == value)
        {
            var semicolon = value.Parent switch { ConstDeclarationSyntax constant => constant.Semicolon, VarDeclarationSyntax variable => variable.Semicolon, _ => null };
            if (semicolon is not { IsMissing: false } || semicolon.Position != afterName || NextToken(value.Parent!) is not { IsMissing: false } after)
                return false;
            Reading(At(semicolon), () => Report(semicolon, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(semicolon))));
            Func<SourceText, TextSpan, AsterDiagnostic> make = BindingErrors.ConstantExpressionExpected;
            if (after.Kind == SyntaxKind.BeginKeyword) make = BindingErrors.MissingOperatorOrSemicolon;
            Reading(At(after), () => Report(after, make));
            return true;
        }
        var binary = (BinaryExpressionSyntax)name.Parent!;
        var op = binary.OperatorToken;
        bool additive = op.Kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken;
        if (op.Position != afterName || op.Kind is SyntaxKind.IsKeyword or SyntaxKind.AsKeyword || binary.Right.FirstToken() is not { IsMissing: false } operand
            || operand.Position != PositionAfter(op.Source, op.Span.End) || !additive && operand.Kind == SyntaxKind.IdentifierToken)
            return false;
        Reading(At(op), () => Report(op, (s, t) => AsterErrors.Expected(s, t, "'('", DescribeToken(op))));
        if (!additive)
        {
            Reading(At(operand), () => Report(operand, BindingErrors.MissingOperatorOrSemicolon));
            return true;
        }
        bool erroneous = false;
        for (SyntaxNode? node = binary; node is BinaryExpressionSyntax operation; node = node == value ? null : node.Parent)
            erroneous |= BindExpression(operation.Right, scope).IsError;
        if (!erroneous && NextToken(value) is { IsMissing: false } end) Reading(At(end), () => Report(end, BindingErrors.ConstantExpressionExpected));
        return true;
    }

    /// <summary>Whether a token the parser made up stands where a constant's value ended at a dot (ForceValueCut), the dot right after it.</summary>
    bool AtValueCut(SyntaxToken token) => token.IsMissing && token.Source is { } source
        && compilation.ForcedExpectation(source, PositionAfter(source, token.Position)) == ParseOptions.ValueCut;

    /// <summary>A value's way with a name no scope declares in it (UndeclaredIn): none in it, in error as the name itself, no constant's.</summary>
    enum UndeclaredUse { None, Error, NotConstant }

    /// <summary>
    /// What a constant's value makes of a name no scope declares in it, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal:
    /// dcc64's Extra E2026 After E2003 in a Constant's Value", its probes): the name itself in error, and so its call, its
    /// index, it in parentheses, not or + of it, Sqr of it, and an operation with a string, a character, a Boolean or nil
    /// (Y + 'a', S + Y; dcc64's E2015 for some with the last two and for is and as, OperatorRefusedBesideUndeclared); no constant's value an
    /// operation on it otherwise (-Y, Y + 2, Y = 2, Y * Z, Abs(Y), Ord(Y), Integer(Y), @Y, [Y], a function's call); SizeOf,
    /// High and Low of anything a constant's.
    /// </summary>
    UndeclaredUse UndeclaredIn(ExpressionSyntax expression, Scope scope)
    {
        switch (expression)
        {
            case IdentifierNameSyntax identifier:
                return IsUndeclaredName(identifier, scope) ? UndeclaredUse.Error : UndeclaredUse.None;
            case ParenthesizedExpressionSyntax parenthesized:
                return UndeclaredIn(parenthesized.Expression, scope);
            case UnaryExpressionSyntax unary:
            {
                var operand = UndeclaredIn(unary.Operand, scope);
                return operand == UndeclaredUse.None || unary.OperatorToken.Kind is SyntaxKind.NotKeyword or SyntaxKind.PlusToken ? operand
                    : UndeclaredUse.NotConstant;
            }
            case AddressOfExpressionSyntax address:
                return UndeclaredIn(address.Operand, scope) == UndeclaredUse.None ? UndeclaredUse.None : UndeclaredUse.NotConstant;
            case BinaryExpressionSyntax binary:
            {
                var (left, right) = (UndeclaredIn(binary.Left, scope), UndeclaredIn(binary.Right, scope));
                if (left == UndeclaredUse.None && right == UndeclaredUse.None) return UndeclaredUse.None;
                if (binary.OperatorToken.Kind is SyntaxKind.IsKeyword or SyntaxKind.AsKeyword)
                {
                    if (left != UndeclaredUse.None) OperatorRefusedBesideUndeclared(binary);
                    return UndeclaredUse.Error;
                }
                var other = left == UndeclaredUse.None ? binary.Left : right == UndeclaredUse.None ? binary.Right : null;
                var kind = other is not null && compilation.GetType(other) is { } type ? TypeRelations.Root(type).TypeKind : TypeKind.Error;
                if (kind is not (TypeKind.String or TypeKind.Char or TypeKind.Boolean or TypeKind.Nil)) return UndeclaredUse.NotConstant;
                if (kind == TypeKind.Nil
                    || kind == TypeKind.Boolean && binary.OperatorToken.Kind is SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword or SyntaxKind.InKeyword)
                    OperatorRefusedBesideUndeclared(binary);
                return UndeclaredUse.Error;
            }
            case InvocationExpressionSyntax invocation:
            {
                if (IsUndeclaredChain(invocation.Expression, null, scope)) return UndeclaredUse.Error;
                var most = UndeclaredUse.None;
                foreach (var argument in invocation.Arguments.Arguments)
                    if (UndeclaredIn(argument.Expression, scope) is var use && use > most) most = use;
                if (most == UndeclaredUse.None) return most;
                if (IsSystemIntrinsic(invocation.Expression, scope, "SizeOf", "High", "Low")) return UndeclaredUse.None;
                return IsSystemIntrinsic(invocation.Expression, scope, "Sqr") ? most : UndeclaredUse.NotConstant;
            }
            case IndexExpressionSyntax index:
                return IsUndeclaredChain(index.Expression, null, scope) ? UndeclaredUse.Error : UndeclaredUse.None;
            case SetConstructorSyntax set:
                foreach (var element in set.Elements)
                    if (element is RangeExpressionSyntax range
                        ? UndeclaredIn(range.Low, scope) != UndeclaredUse.None || UndeclaredIn(range.High, scope) != UndeclaredUse.None
                        : UndeclaredIn(element, scope) != UndeclaredUse.None)
                        return UndeclaredUse.NotConstant;
                return UndeclaredUse.None;
            default:
                return UndeclaredUse.None;
        }
    }

    /// <summary>
    /// dcc64 37.0's E2015 for an operation on a name no scope declares in a constant's value (UndeclaredIn), which it takes as
    /// an Integer (TO-DO-PAS "Native Pascal: dcc64's E2015 for an Undeclared Name Beside a Boolean, nil, is or as in a
    /// Constant's Value", its probes): with nil by any operator (Y + nil, nil = Y), with a Boolean by and, or, xor and in (Y or
    /// True, True in Y; not Y = True nor Y + True), and is or as after it (Y is TObject), at the token after the operation,
    /// each of a chain (Y or True or False twice); none for one in parentheses ((Y or True), not (Y or True)) but an operand
    /// of another operation ((Y or True) + 1, at its closing parenthesis).
    /// </summary>
    void OperatorRefusedBesideUndeclared(BinaryExpressionSyntax binary)
    {
        if (binary.Parent is ParenthesizedExpressionSyntax { Parent: not BinaryExpressionSyntax }) return;
        var after = NextToken(binary);
        if (after is null or { IsMissing: true }) after = TokensAfter(binary, 1) is [var real] ? real : null;
        if (after is not null) Report(after, BindingErrors.OperatorNotApplicable);
    }

    /// <summary>Whether a call's target is one of System's routines named (UndeclaredIn): of those names, and no other declaration of the name in scope.</summary>
    static bool IsSystemIntrinsic(ExpressionSyntax target, Scope scope, params string[] names)
    {
        if (target is not IdentifierNameSyntax identifier) return false;
        var name = identifier.Identifier.ValueText;
        if (!Array.Exists(names, candidate => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase))) return false;
        return scope.Lookup(name) is not { } found || found.TrueForAll(symbol => symbol.Container is UnitSymbol { Name: "System" });
    }

    /// <summary>
    /// dcc64 37.0's E2026 after the E2003 of a name no scope declares in a constant's, a typed constant's or an initialized
    /// variable's value, an array constant's element or a record constant's field, where the value is an operation on it that
    /// is no constant's (UndeclaredIn): where its reading is after the value, by its rule for errors close together (C = Y +
    /// 2 far along before its semicolon, the semicolon on the next line; 1 + Lost.X, the value cut at the dot, at X;
    /// TO-DO-PAS "Native Pascal: dcc64's Extra E2026 After E2003 in a Constant's Value", its probes).
    /// </summary>
    void ReportUndeclaredOperation(ExpressionSyntax value, Scope scope)
    {
        if (value.Source is not { } source || UndeclaredIn(value, scope) != UndeclaredUse.NotConstant) return;
        var text = source.Text;
        int after = PositionAfter(value);
        if (after + 1 >= text.Length || text[after] != '.' || text[after + 1] == '.')
        {
            Reading(new ReadingPosition(source, after), () => Report(value, BindingErrors.ConstantExpressionExpected));
            return;
        }
        // A value cut at the dot (ForceValueCut): at the name after it, before the "';' expected" there, which dcc64 then leaves
        // out; after the "')' expected" of a parenthesis, a call or a set the cut leaves open (Abs(Lost.X)), which leaves it out.
        int name = PositionAfter(source, after + 1);
        if (value.LastToken() is { IsMissing: true })
        {
            Reading(new ReadingPosition(source, name), () => Report(value, BindingErrors.ConstantExpressionExpected));
            return;
        }
        var at = source.GetLinePosition(name);
        foreach (var diagnostic in Holding(() => Reading(new ReadingPosition(source, name), () => Report(value, BindingErrors.ConstantExpressionExpected))))
            Pass(diagnostic with { Position = after, FloodLine = at.Line, FloodColumn = at.Character }, null);
    }

    /// <summary>The names no scope declares that the binder has bound, but for one a dot follows (BindIdentifier), so that a list can tell whether its elements hold one (UndeclaredInList).</summary>
    int undeclaredNames;

    /// <summary>
    /// E2026 at the token after a bracketed list, or a + join of such lists, given to a dynamic array of numbers at any depth
    /// (TArray&lt;Integer&gt;, TArray&lt;Double&gt;, TArray&lt;TArray&lt;Int64&gt;&gt;), where its elements hold a name no scope declares
    /// (undeclaredNames, counted from <paramref name="undeclaredBefore"/>), as dcc64 37.0 reports it ([Lost], [1, Abs(Lost)],
    /// [-Lost], [1] + [Lost]; an inner list's once, after the outer one; TO-DO-PAS "Native Pascal: What dcc64 Reads After
    /// E2071 of a Variant's Constant", its probes): dcc64 takes that name as an Integer, which a number takes, and the list is
    /// then no constant. Of characters, Booleans, enumerations, strings or classes nothing more, nor after another error in an
    /// element ([1, 2 + 'b'] E2008 alone).
    /// </summary>
    void UndeclaredInList(ExpressionSyntax value, TypeSymbol root, int undeclaredBefore)
    {
        if (undeclaredNames == undeclaredBefore || value.Parent is SetConstructorSyntax || value.Parent?.Parent is SetConstructorSyntax) return;
        var bottom = root;
        while (bottom is { TypeKind: TypeKind.DynamicArray, ElementType: { } element }) bottom = TypeRelations.Root(element);
        if (bottom.TypeKind is TypeKind.Integer or TypeKind.Real) Reading(value, () => Report(value, BindingErrors.ConstantExpressionExpected));
    }

    /// <summary>
    /// E2072 where an array constant has more or fewer elements than its type's first index has values; none where a dot in
    /// it ended the value, its closing parenthesis missing (AtValueCut), as dcc64 37.0 reads it ((Lost.X, 2) "')' expected
    /// but identifier 'X' found" alone; TO-DO-PAS "Native Pascal: A Dot After an Undeclared Name in a Constant's Value, as
    /// dcc64", its probes). It goes at the token after the closing parenthesis, after the elements' errors, as dcc64 reports
    /// it; where the parenthesis is missing at a semicolon, which the parser skipped (Parser.ArrayConstantClose), at the token
    /// after that, before the declaration's "';' expected" there (endedCalls); none where it is missing otherwise ((1 X);, X
    /// the next declaration's name), nor where the value ended without an error (the binder's forced end; TO-DO-PAS "Native
    /// Pascal: An Array Constant Ending at a Name Alone or Missing Its Closing Parenthesis, as dcc64", its probes).
    /// </summary>
    void CheckElementCount(SyntaxNode at, int count, TypeSymbol array)
    {
        if (array.IndexTypes[0] is not { Low: { } low, High: { } high } || at.LastToken() is not { } close || AtValueCut(close)) return;
        var declared = high - low + 1;
        if (count == declared) return;
        bool skippedSemicolon = close.IsMissing && close.LeadingTrivia.Any(trivia => trivia.Kind == SyntaxKind.SkippedTokensTrivia && trivia.Text == ";");
        if (close.IsMissing && !skippedSemicolon) return;
        var after = NextToken(at);
        if (after is null or { IsMissing: true }) after = TokensAfter(at, 1) is [var real] ? real : null;
        if (after is null) return;
        if (skippedSemicolon) endedCalls.Add((after.Source, after.Position));
        Report(after, (s, t) => BindingErrors.ElementCountDiffers(s, t, count, (long)declared));
    }

    void BindVariable(VarDeclarationSyntax variable, Scope scope, Symbol container, Section section, VariableKind kind)
    {
        BindOwnAttributes(variable, scope);
        // A declaration whose type dcc64 37.0 ended at a dot it refused (TMissing, Z: Unit2.TMissing; after another such one;
        // ForceQualifiedTypeEnd) declares its names there, after the type's E2003: E2004 for one declared before reported
        // there, by its rule for errors close together (TO-DO-PAS "Native Pascal: The Binder's Forced Parser Errors in a Used
        // Unit, as dcc64", its probes). Any other declares them before its type is read, as dcc64 declares them, so that a
        // name of the type's is the variable there (A, Word: Word, or the names read on after a forced dot, W: Nope.TMissing;
        // I Integer; L: Integer: E2007 at the type, the variables then of no type; TO-DO-PAS "Native Pascal: A Unit's Routine
        // Whose Block Begins at initialization, and a Type's Name After a Forced Dot, as dcc64", its probes).
        bool endedAtDot = variable.Type is NameSyntax && compilation.WasForced(variable.Source, PositionAfter(variable.Type));
        var declared = new List<VariableSymbol>();
        if (!endedAtDot)
            foreach (var name in variable.Names)
            {
                var symbol = new VariableSymbol(name.Identifier.ValueText, kind, variable) { Container = container };
                declared.Add(symbol);
                if (Declare(scope, symbol, name.Identifier, section)) compilation.Reference(name, symbol);
            }
        ForceTypedConstantTypeEnd(variable.Type, scope, variable: true);
        var type = ResolveType(variable.Type, scope);
        VariableSymbol? absoluteOf = null;
        Symbol? overlays = null;
        // X: T absolute Y names the variable X overlays (BindAbsolute); X: T = V gives X its first value. A global over a whole
        // global of its type is that global (SysInit's HInstance, System's; VariableSymbol.AbsoluteOf). A custom managed
        // record's variable declared absolute, given a value or a thread variable is an error of dcc64 37.0's where its reading
        // is when it has read the type, before the target's or the value's errors (ManagedInDeclaration; TO-DO-PAS "Native
        // Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized, Thread and Absolute
        // Variables, as dcc64", its probes): E2634 at absolute, after a thread variable's E2190 there; E2632 at the =; E2653
        // after the type of a thread variable given neither.
        // An absolute after the variable's hints, which the parser refused (E1030 at absolute; Parser.ParseVarDeclaration), is
        // left out unbound, as dcc64 37.0 leaves it (absolute Missing nothing more).
        bool absolute = variable.InitializerToken is { } absoluteToken
            && (absoluteToken.Kind == SyntaxKind.AbsoluteKeyword || absoluteToken.ContextualKind == SyntaxKind.AbsoluteKeyword);
        if (absolute && variable.Hints.Any(hint => hint.Span.Start < variable.InitializerToken!.Position)) { }
        else if (absolute && variable.InitializerToken is { } token)
        {
            if (kind == VariableKind.ThreadVar) Report(token, BindingErrors.ThreadVariableAbsolute);
            if (ManagedInDeclaration(type, true)) Report(token, BindingErrors.ManagedRecordAbsolute);
            overlays = BindAbsolute(variable, scope, kind);
            if (kind == VariableKind.Global && overlays is VariableSymbol { VariableKind: VariableKind.Global, Type: { } overType } target
                && type is not null && TypeRelations.IsIdentical(type, overType))
                absoluteOf = target.AbsoluteOf ?? target;
        }
        else if (variable.Initializer is { } value)
        {
            if (variable.InitializerToken is { } equals && ManagedInDeclaration(type, true)) Report(equals, BindingErrors.ManagedRecordInitialized);
            // A thread variable given a value is dcc64 37.0's E2194 at the value, which is bound with its errors, one value for
            // several names too; a routine's variable given one E2195, two or more given one E2196, each at the value, which is
            // bound with its own errors dropped, as dcc64 does (TO-DO-PAS "Native Pascal: E2196 for Inline Variables Initialized
            // Together"; "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized,
            // Thread and Absolute Variables, as dcc64", its probes).
            if (kind == VariableKind.ThreadVar)
            {
                Report(value, BindingErrors.ThreadVariableInitialized);
                BindTypedValue(value, scope, type);
            }
            else if (container is RoutineSymbol || variable.Names.Count > 1)
            {
                Report(value, container is RoutineSymbol ? BindingErrors.LocalVariableInitialized : BindingErrors.MultipleVariablesInitialized);
                quiet++;
                BindTypedValue(value, scope, type);
                quiet--;
            }
            else BindTypedValue(value, scope, type);
        }
        else if (kind == VariableKind.ThreadVar && ManagedInDeclaration(type, false))
            Reading(variable.Type, () => Report(variable.Type, BindingErrors.ManagedRecordThreadVariable));
        // Only the first of several names is absolute, the others variables of their own, as dcc64 37.0 declares them.
        if (!endedAtDot)
        {
            foreach (var symbol in declared)
            {
                (symbol.Type, symbol.AbsoluteOf, symbol.Overlays) = (type, absoluteOf, overlays);
                (absoluteOf, overlays) = (null, null);
            }
            return;
        }
        foreach (var name in variable.Names)
        {
            var symbol = new VariableSymbol(name.Identifier.ValueText, kind, variable) { Container = container, Type = type, AbsoluteOf = absoluteOf, Overlays = overlays };
            if (Reading(variable.Type, () => Declare(scope, symbol, name.Identifier, section))) compilation.Reference(name, symbol);
            (absoluteOf, overlays) = (null, null);
        }
    }

    /// <summary>
    /// What X: T absolute Y overlays (VariableSymbol.Overlays), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: absolute Over
    /// a Variable of Another Type or a Local", its probes): Y's name, a unit's in front or in parentheses too, of a variable
    /// (a global, a local of the routine or of one around it, Result, Self, another absolute variable), a parameter (a var,
    /// const or out one's the caller's variable, an untyped or open array one's what it is given) or a typed constant; or a
    /// part of one at its offset 0, which is that one (OverlaidAtStart: R.A, O.R.A, AR[0].A, SS[0]); a part at another
    /// offset, a class's field, a class var, a thread variable, a constant, a type, a routine, an address and the variable
    /// itself are E2088 at Y, where dcc64's reading is at the token after Y (absolute 5;X: Missing; E2088 alone, the E2003
    /// left out within 10 columns of the semicolon); null for those. A thread variable declared absolute, E2190 at absolute
    /// (BindVariable), overlays nothing, its Y bound with its errors all the same, as dcc64 37.0 binds it (TO-DO-PAS "Native
    /// Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized, Thread and Absolute
    /// Variables, as dcc64", its probes: T: Integer absolute Missing E2190, then E2003).
    /// </summary>
    Symbol? BindAbsolute(VarDeclarationSyntax variable, Scope scope, VariableKind kind)
    {
        var target = WithoutParentheses(variable.Initializer!);
        // X: T absolute X: X, which dcc64 has declared by then, is no variable yet.
        bool own = target is IdentifierNameSyntax named
            && variable.Names.Any(name => name.Identifier.ValueText.Equals(named.Identifier.ValueText, StringComparison.OrdinalIgnoreCase));
        if (own || target is not (IdentifierNameSyntax or MemberAccessExpressionSyntax or IndexExpressionSyntax))
        {
            Reading(variable.Initializer!, () => Report(target, BindingErrors.VariableNameExpected));
            return null;
        }
        var over = BindExpression(target, scope);
        if (over.IsError)
        {
            // A member of what has no members (O.R.A.Foo of a Word A, I.Foo; E2671), the last declaration of its section: dcc64
            // 37.0 then reads a type at the word after it, "Type expected but 'BEGIN' found", 'CONST', 'TYPE', 'VAR' (TO-DO-PAS
            // "Native Pascal: The Diagnostics dcc64 Gives Around a Generic Instance's SizeOf, absolute and Hint Directives,
            // as dcc64", its probes); another variable's name after it nothing more.
            if (target is MemberAccessExpressionSyntax access && memberless.Contains(access) && NextToken(variable) is { } next
                && next.Kind is SyntaxKind.BeginKeyword or SyntaxKind.ConstKeyword or SyntaxKind.TypeKeyword or SyntaxKind.VarKeyword
                    or SyntaxKind.ThreadVarKeyword or SyntaxKind.ResourceStringKeyword or SyntaxKind.LabelKeyword)
                Report(next, (s, t) => AsterErrors.Expected(s, t, "Type", "'" + next.Text.ToUpperInvariant() + "'"));
            return null;
        }
        switch (over.Symbol)
        {
            case VariableSymbol { VariableKind: not VariableKind.ThreadVar } overlaid when !over.IsType:
                return kind == VariableKind.ThreadVar ? null : overlaid;
            case ParameterSymbol or ConstantSymbol { IsTyped: true } when !over.IsType:
                return kind == VariableKind.ThreadVar ? null : over.Symbol;
            case not (VariableSymbol or ParameterSymbol or ConstantSymbol) when !over.IsType && OverlaidAtStart(target) is { } whole:
                return kind == VariableKind.ThreadVar ? null : whole;
            default:
                Reading(variable.Initializer!, () => Report(target, BindingErrors.VariableNameExpected));
                return null;
        }
    }

    /// <summary>
    /// The variable, parameter or typed constant (no thread variable) whose part at its offset 0 an absolute variable's target
    /// names, which dcc64 37.0 takes as over that one (TO-DO-PAS "Native Pascal: absolute Over a Record Variable's Field, as
    /// dcc64", its probes): a field of a record's or an old-style object's value at its offset 0, or a property that reads such
    /// a field (X: Word absolute R.A, O.R and O.R.A of a record holding that one first, Self.A, P.A of a parameter, CR.A of a
    /// typed constant, V.W of a variant part, U.R.A of a unit's), an element of a static array at each dimension's first index
    /// (AR[0].A, A1[1] of an array[1..2], AM[0, 0], AM[0][0], AE[Red]), a short string's length (SS[0]), in parentheses too;
    /// null for a part at another offset (R.B, O.R.B, AR[1]), a class's field, a property with a reader method, a dynamic
    /// array's element, a string's character, a pointer's target, which are E2088 (BindAbsolute).
    /// </summary>
    Symbol? OverlaidAtStart(ExpressionSyntax target)
    {
        switch (target)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return OverlaidAtStart(parenthesized.Expression);
            case IdentifierNameSyntax or MemberAccessExpressionSyntax
                when compilation.GetSymbol(target is MemberAccessExpressionSyntax qualified ? qualified.Name : target) is var whole
                    && whole is VariableSymbol { VariableKind: not VariableKind.ThreadVar } or ParameterSymbol or ConstantSymbol { IsTyped: true }:
                return whole;
            case MemberAccessExpressionSyntax access:
            {
                var field = compilation.GetSymbol(access.Name) switch
                {
                    FieldSymbol { IsClassVar: false } own => own,
                    PropertySymbol { Reader: FieldSymbol { IsClassVar: false } read } property when property.Parameters.Count == 0 => read,
                    _ => null,
                };
                if (field is null || compilation.GetType(access.Expression) is not { } owner || TypeRelations.Root(owner) is not { TypeKind: TypeKind.Record } record
                    || record.Size is null || field.Offset != 0)
                    return null;
                return OverlaidAtStart(access.Expression);
            }
            case IndexExpressionSyntax index when compilation.GetType(index.Expression) is { } indexed:
            {
                var array = TypeRelations.Root(indexed);
                if (TypeRelations.IsShortString(array))
                    return index.Indexes.Count == 1 && OrdinalOf(compilation.GetConstantValue(index.Indexes[0])) == 0 ? OverlaidAtStart(index.Expression) : null;
                int dimension = 0;
                foreach (var at in index.Indexes)
                {
                    if (dimension == array.IndexTypes.Count)
                    {
                        if (array.ElementType is not { } element || TypeRelations.Root(element) is not { TypeKind: TypeKind.Array } inner) return null;
                        (array, dimension) = (inner, 0);
                    }
                    if (array.TypeKind != TypeKind.Array || dimension >= array.IndexTypes.Count || array.IndexTypes[dimension].Low is not { } low
                        || OrdinalOf(compilation.GetConstantValue(at)) != low)
                        return null;
                    dimension++;
                }
                return OverlaidAtStart(index.Expression);
            }
            default:
                return null;
        }
    }

    /// <summary>
    /// Whether dcc64 37.0 takes a declared type as a custom managed record's, which a typed constant (E2635), a variable given
    /// a value (E2632) or declared absolute (E2634) may not be of, nor, where <paramref name="assign"/> is false, a thread
    /// variable (E2653) (TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant,
    /// Initialized, Thread and Absolute Variables, as dcc64", its probes): a record that declares the class operator Initialize
    /// or Finalize, or Assign where <paramref name="assign"/>, or holds one in a field, a nested record, a static array or an
    /// old-style object, a generic record's instance too (TG&lt;TR&gt;, TManaged&lt;Integer&gt;); not an old-style object
    /// type itself, whatever it holds, nor a dynamic array of one, nor a type a generic body leaves open (T, TG&lt;T&gt;,
    /// TManaged&lt;T&gt;), which dcc64 checks where it is declared and not in the body's instances.
    /// </summary>
    static bool ManagedInDeclaration(TypeSymbol? type, bool assign, int depth = 0)
    {
        if (type is null || depth > 64) return false;
        var root = TypeRelations.Root(type);
        if (IsOpenType(root) || root.TypeArguments.Any(argument => IsOpenType(argument))) return false;
        if (root.TypeKind == TypeKind.Array) return ManagedInDeclaration(root.ElementType, assign, depth + 1);
        if (root.TypeKind != TypeKind.Record || root.IsObject && depth == 0) return false;
        return DeclaresOperator(root, "Initialize") || DeclaresOperator(root, "Finalize") || assign && DeclaresOperator(root, "Assign")
            || root.Fields.Any(field => ManagedInDeclaration(field.Type, assign, depth + 1));
    }

    /// <summary>Whether a record declares a class operator of a name (Initialize, Finalize, Assign).</summary>
    static bool DeclaresOperator(TypeSymbol record, string name) =>
        record.Members?.Find(name)?.Any(symbol => symbol is RoutineSymbol { RoutineKind: RoutineKind.Operator }) == true;

    // ----- Types -----

    /// <summary>
    /// A type section: each declaration in order. A pointer's target, and a class reference's class, may be declared later
    /// in the section, and are bound at its end, a type of the section before one of its name further out, as dcc64 37.0
    /// binds them (Vcl.ComCtrls' TListColumnClass = class of TListColumn before TListColumn; TO-DO-PAS "Native Pascal: A
    /// Class Reference of a Descendant's Class Reference Type"); a class or interface declared forward must be completed in
    /// it (E2086). In a source with syntax errors the parser's errors up to the token that ends the section are reported
    /// before those of the targets, as dcc64 reports them, so that its rule for errors close together leaves out a
    /// target's E2003 near one (PK = ^class; and TA = Integer; on the next line: "';' expected" at the =, the E2003 of TA
    /// left out; TO-DO-PAS "Native Pascal: class of as a Typed Constant's Type, ^class of, and an Anonymous Class Body to
    /// the Program's End, as dcc64", its probes). At the end of an outermost section, after its E2086, the classes it
    /// declares are checked against the interfaces they list (CheckSectionImplementations).
    /// </summary>
    void BindTypeSection(IReadOnlyList<TypeDeclarationSyntax> declarations, Scope scope, SymbolTable table, Symbol container, Section section)
    {
        var pending = new List<(TypeSymbol Type, TypeSyntax Syntax, Scope Scope)>();
        var forwards = new List<(TypeSymbol Type, SyntaxToken Name)>();
        int listedBefore = listingClasses.Count;
        if (typeSectionDepth == 0) typeSection = ++typeSections;
        typeSectionDepth++;
        foreach (var declaration in declarations)
            BindTypeDeclaration(declaration, scope, table, container, section, pending, forwards);
        typeSectionDepth--;
        bool checksClasses = typeSectionDepth == 0 && listingClasses.Count > listedBefore;
        bool incomplete = forwards.Exists(forward => forward.Type.IsForward);
        if ((pending.Count > 0 || checksClasses || incomplete) && declarations.Count > 0 && declarations[^1].Source is { } source
            && compilation.HasSyntaxErrors(source) && NextToken(declarations[^1]) is { } next && next.Source == source)
            ReadTo(source, next.Span.Start);
        // Each target's name warned of once more here, as dcc64 37.0 warns of its hints (Binder.Hints.cs).
        BindingTypeNames(TypeNames.PendingTargets, () =>
        {
            foreach (var (type, syntax, pendingScope) in pending)
                type.ElementType = syntax is ClassOfTypeSyntax classOf ? ClassOf(classOf, pendingScope) : ResolveType(((PointerTypeSyntax)syntax).Type, pendingScope);
        });
        foreach (var (type, name) in forwards)
            if (type.IsForward) ReportNotCompletelyDefined(type, name);
        if (checksClasses) CheckSectionImplementations(listedBefore);
    }

    /// <summary>The types declared forward that their sections left incomplete, taken as completed after them (ReportNotCompletelyDefined).</summary>
    readonly HashSet<TypeSymbol> leftIncomplete = [];

    /// <summary>The outermost type sections bound so far, and the number of the one being bound (BindTypeSection), which namedInstances records.</summary>
    int typeSections, typeSection;

    /// <summary>
    /// The generic types' instances a unit's declarations have named (ResolveTypeName), each with the number of the type
    /// section it was first named in there, 0 outside one: an instance first named in the type section being bound, or not
    /// yet named in the unit, another unit's instances not counted, is not yet complete there, so that its SizeOf is E2086
    /// (IncompleteInstance).
    /// </summary>
    readonly Dictionary<(UnitSymbol? Unit, TypeSymbol Instance), int> namedInstances = [];

    /// <summary>An instance of a generic type named in the unit being bound (namedInstances), where it is named first.</summary>
    void NoteNamedInstance(TypeSymbol instance) =>
        namedInstances.TryAdd((TypeRelations.MessageUnit, instance), typeSectionDepth > 0 ? typeSection : 0);

    /// <summary>
    /// Whether a generic type's instance is not yet complete where a type section of the unit being bound names it: first
    /// named in that section, or not named in the unit before it (namedInstances), as dcc64 37.0 takes it (SizeOf's E2086,
    /// FoldIntrinsic); false outside a type section.
    /// </summary>
    bool IncompleteInstance(TypeSymbol instance) => typeSectionDepth > 0 && instance.GenericDefinition is not null
        && (!namedInstances.TryGetValue((TypeRelations.MessageUnit, instance), out var section) || section == typeSection);

    /// <summary>
    /// E2086 for a type its section declares forward and does not complete, which dcc64 37.0 reports at the section's end, on
    /// the line of the forward declaration's semicolon, as if before every error on that line: left out after one there, how
    /// far along the line soever (TO-DO-PAS "Native Pascal: An Interface's Class Members Refused, as dcc64", its probes:
    /// TA = class; TB = 1 + ; nothing but the expression's E2029, as TB = 1 + ; TA = class;). At the type's name where the
    /// semicolon is on its line, else at the semicolon; the flood control counts it from the start of that line (Reading).
    /// An interface a class member ended at a word, its end and its semicolon missing (EndedByClassMember), at that word,
    /// after which dcc64 takes it as completed, a class's heritage in a later section naming it without E2086 (TO-DO-PAS
    /// "Native Pascal: An Interface's Class Members Refused, as dcc64", its probes), as one ended at its semicolon. So is any
    /// type declared forward that its section leaves incomplete, as dcc64 takes it (TO-DO-PAS "Native Pascal: A Forward Class
    /// Left Incomplete, Named in a Later Section, as dcc64", its probes): a later section's heritage naming it no E2086, a
    /// class there descending from it with none of TObject's members (TB.Create E2003), a class of its name declared there
    /// E2004 at the token after its keyword, replacing it, an interface's completing it (leftIncomplete, BindTypeDeclaration).
    /// </summary>
    void ReportNotCompletelyDefined(TypeSymbol type, SyntaxToken name)
    {
        var declaration = name.Parent as TypeDeclarationSyntax;
        bool endedByClass = declaration is not null && EndedByClassMember(declaration);
        type.IsForward = false;
        type.Members ??= new SymbolTable();
        leftIncomplete.Add(type);
        var end = declaration?.Semicolon is { IsMissing: false } semicolon ? semicolon : endedByClass ? NextToken(declaration!) : null;
        if (end is null || end.Source != name.Source || end.Kind == SyntaxKind.EndOfFileToken)
        {
            Report(name, (s, t) => BindingErrors.TypeNotCompletelyDefined(s, t, type.Name));
            return;
        }
        var at = LineOf(end) > LineOf(name) ? end : name;
        int lineStart = end.Position - end.Source.GetLinePosition(end.Position).Character;
        Reading(new ReadingPosition(end.Source, lineStart), () => Report(at, (s, t) => BindingErrors.TypeNotCompletelyDefined(s, t, type.Name)));
    }

    /// <summary>The keyword of a class's, an old-style object type's, an interface's or a helper's type (class, object, interface, dispinterface, record of a record helper), which a routine may not declare (E2059); null for another type.</summary>
    static SyntaxToken? LocalClassKeyword(TypeSyntax syntax) => syntax switch
    {
        ClassTypeSyntax type => type.Keyword,
        InterfaceTypeSyntax type => type.Keyword,
        HelperTypeSyntax type => type.Keyword,
        _ => null,
    };

    /// <summary>
    /// The class a class reference type is of: a class's, E2021 for another type's, a type parameter's too, whatever its
    /// constraint (class of T in TBox&lt;T: class&gt;), as dcc64 37.0 reports it.
    /// </summary>
    TypeSymbol ClassOf(ClassOfTypeSyntax classOf, Scope scope)
    {
        // A type declaration's class of A.B: dcc64 37.0 reads the class's name past a dot only after a unit's name; after a
        // type's or one it does not know, E2029 "';' expected but '.' found" at the first dot, the name after it the next
        // declaration's (ForceError; TO-DO-PAS "Native Pascal: A Qualified Name After class of"). The main source's second
        // parse ends the name there (Parser.ForceDeclarationEnd), and the reference has no class, as dcc64 binds none.
        if (classOf.Parent is TypeDeclarationSyntax declaration)
        {
            if (classOf.Type is QualifiedNameSyntax qualified && !StartsWithUnit(qualified, scope))
            {
                var dot = qualified.Dot;
                for (var left = qualified.Left; left is QualifiedNameSyntax inner; left = inner.Left) dot = inner.Dot;
                if (!compilation.ForceError(dot, "';'")) Report(dot, (s, t) => AsterErrors.Expected(s, t, "';'", "'.'"));
                return errorType;
            }
            if (declaration.Semicolon.LeadingTrivia.Any(t => t.Kind == SyntaxKind.SkippedTokensTrivia && compilation.WasForced(declaration.Semicolon.Source, t.Position)))
                return errorType;
        }
        var type = ResolveType(classOf.Type, scope);
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Error)) Report(classOf.Type, BindingErrors.ClassTypeRequired);
        return type;
    }

    /// <summary>
    /// A type declaration's class of U.T, its class named after a unit's name: dcc64 37.0 binds it at once, no forward
    /// reference, so that a class the section declares after it, or one it does not know, is E2003 at its name, and E2005
    /// "'U' is not a type identifier" at the token after the declaration (TO-DO-PAS "Native Pascal: class of Where dcc64
    /// Refuses It or Binds Its Name").
    /// </summary>
    TypeSymbol ClassOfAfterUnit(ClassOfTypeSyntax classOf, QualifiedNameSyntax qualified, TypeDeclarationSyntax declaration, Scope scope)
    {
        var type = ResolveType(qualified, scope);
        if (type.TypeKind == TypeKind.Error)
        {
            // E2005 where the name before the last dot is a unit's, not a type's (class of System.TObject.Foo E2003 alone).
            if (scope.LookupUnit(NameOf(qualified.Left)) is not null)
                Reading(After(declaration.Semicolon), () => Report(qualified.Left, (s, t) => BindingErrors.NotATypeIdentifier(s, t, NameOf(qualified.Left))));
            return errorType;
        }
        if (type.TypeKind != TypeKind.Class) Report(classOf.Type, BindingErrors.ClassTypeRequired);
        return type;
    }

    /// <summary>
    /// The identifier after a class reference's refused dot (class of TOuter.TInner; ClassOf), which dcc64 37.0 reads as the
    /// next declaration's name, its '=' missing (Parser.ForceDeclarationEnd skips it): a type of that name is declared, of no
    /// kind, as dcc64 declares it, so that the name is known after it (V: TInner) and a later declaration of it is E2004 (TO-DO-PAS
    /// "Native Pascal: class of Where dcc64 Refuses It or Binds Its Name"). Where the name is declared before (by such a
    /// declaration too: class of TOuter.TInner twice), nothing, without E2004, as dcc64 37.0 does (its probes: TFoo = Integer;
    /// then class of Nope. with TFoo; on the next line, only "'=' expected").
    /// </summary>
    void DeclareAfterRefusedDot(TypeDeclarationSyntax declaration, SymbolTable table, Symbol container, SymbolTable? other)
    {
        var semicolon = declaration.Semicolon;
        var trivia = semicolon.LeadingTrivia;
        int i = 0;
        while (i < trivia.Length && !(trivia[i].Kind == SyntaxKind.SkippedTokensTrivia && compilation.WasForced(semicolon.Source, trivia[i].Position))) i++;
        for (i++; i < trivia.Length && trivia[i].Kind != SyntaxKind.SkippedTokensTrivia; i++) { }
        if (i >= trivia.Length || trivia[i].Text is not { Length: > 0 } text || !(char.IsLetter(text[0]) || text[0] is '_' or '&')) return;
        var name = text.TrimStart('&');
        if ((table.Find(name) ?? other?.Find(name)) is not null) return;
        table.Add(new TypeSymbol(name, TypeKind.Error, declaration) { Container = container });
    }

    /// <summary>Whether a dotted name starts with a unit's name, or with a unit's dotted name (System.Generics.Collections.TList): its first name no other declaration in scope.</summary>
    static bool StartsWithUnit(QualifiedNameSyntax name, Scope scope)
    {
        var first = name.FirstToken()!.ValueText;
        if (scope.Lookup(first) is { } found) return found.Exists(symbol => symbol is UnitSymbol);
        for (NameSyntax left = name; left is QualifiedNameSyntax qualified; left = qualified.Left)
            if (scope.LookupUnit(NameOf(qualified.Left)) is not null) return true;
        return false;
    }

    void BindTypeDeclaration(TypeDeclarationSyntax declaration, Scope scope, SymbolTable table, Symbol container, Section section,
        List<(TypeSymbol, TypeSyntax, Scope)> pending, List<(TypeSymbol, SyntaxToken)> forwards)
    {
        BindOwnAttributes(declaration, scope);
        var name = declaration.Identifier.ValueText;
        var syntax = declaration.Type;
        var other = section == Section.Implementation ? OtherTable(scope, section) : null;
        // A generic type a routine declares is E2594 at its name, and a class, an object type, an interface or a helper
        // E2059 at the token after its keyword (forward too), as dcc64 37.0 reports them; each is declared all the same, as
        // dcc64 declares it (TO-DO-PAS "Native Pascal: E2059 for a Local Class").
        if (container is RoutineSymbol)
        {
            if (declaration.TypeParameters is not null) Report(declaration.Identifier, BindingErrors.LocalGenericType);
            if (LocalClassKeyword(syntax) is { } keyword) Reading(After(keyword), () => Report(keyword, BindingErrors.LocalClassType));
        }
        if (TryBindSameFilePartialClass(declaration, scope, table, container, other, forwards)) return;

        // A class or interface declared forward, and the declaration that completes it; a generic one with its parameters,
        // which the completing declaration names again (TO-DO-PAS "Native Pascal: Generic Types Declared Forward and
        // Nested Types"). An old-style object type is never declared forward (CheckObjectDeclaration). An interface a class
        // member ended at its semicolon (EndedByClassMember) is bound as one completed, then taken as one not completely
        // defined (below).
        bool endedByClass = EndedByClassMember(declaration);
        bool isForward = !endedByClass && syntax switch
        {
            ClassTypeSyntax { EndKeyword: null, Heritage: null, Keyword.Kind: SyntaxKind.ClassKeyword } => true,
            InterfaceTypeSyntax { EndKeyword: null, Heritage: null, Guid: null } => true,
            _ => false,
        };
        TypeSymbol? forward = null;
        if (syntax is ClassTypeSyntax or InterfaceTypeSyntax)
            forward = table.Find(name)?.FirstOrDefault(s => s is TypeSymbol t && (t.IsForward || leftIncomplete.Contains(t))
                && t.Arity == (declaration.TypeParameters?.Parameters.Count ?? 0)) as TypeSymbol;
        // A type of the name of such an interface, which it does not complete: E2004 at the token after its keyword, a type of
        // its own replacing it, as dcc64 37.0 reports it, the interface's E2086 left out (TO-DO-PAS "Native Pascal: An
        // Interface's Class Members Refused, as dcc64", its probes: a class then implementing the later interface's methods).
        // So for a class declared forward that its section left incomplete, in a later section, whose earlier uses keep it
        // (TO-DO-PAS "Native Pascal: A Forward Class Left Incomplete, Named in a Later Section, as dcc64", its probes: A: TA
        // before the later TA, A.F E2003); an interface's completes it there, as dcc64 takes it.
        TypeSymbol? replacing = null;
        if (forward is { Declaration: TypeDeclarationSyntax incomplete }
            && (EndedByClassMember(incomplete) || leftIncomplete.Contains(forward) && forward.TypeKind == TypeKind.Class))
        {
            var keyword = LocalClassKeyword(syntax)!;
            Reading(After(keyword), () => Report(keyword, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name)));
            forward.IsForward = false;
            forward = null;
            isForward = false;
            replacing = new TypeSymbol(name, KindOf(syntax), declaration) { Container = container };
            table.Replace(replacing);
        }
        if (isForward && forward is null)
        {
            var type = new TypeSymbol(name, syntax is ClassTypeSyntax ? TypeKind.Class : TypeKind.Interface, declaration)
            {
                Container = container,
                IsForward = true,
            };
            if (declaration.TypeParameters is not null)
            {
                type.TypeParameterTable = new SymbolTable();
                foreach (var parameter in declaration.TypeParameters.Parameters)
                {
                    var made = new TypeSymbol(parameter.Identifier.ValueText, TypeKind.TypeParameter, parameter) { Container = type };
                    if (Declare(type.TypeParameterTable, made, parameter.Identifier)) type.TypeParameters.Add(made);
                }
            }
            if (Declare(table, type, declaration.Identifier, other)) forwards.Add((type, declaration.Identifier));
            compilation.Reference(declaration, type);
            return;
        }

        // A type's name a parenthesis follows that gives no code page (TA = Integer ();) ends there, as below.
        if (declaration.TypeParameters is null && syntax is SubrangeTypeSyntax { DotDot.IsMissing: true, Low: InvocationExpressionSyntax call }
            && call.Span.Start == syntax.Span.Start && NamedType(call.Expression, scope) is not null)
            compilation.ForceError(call.Arguments.OpenParen, ParseOptions.TypeEndsBeforeValue);

        // A name for an existing type, or a distinct one (type Integer). TF = file names System's untyped file type, as dcc64
        // 37.0 takes it (E2010 'file', a var parameter of TF given a file); TF = type file is a file type of its own, made below.
        if (declaration.TypeParameters is null && (syntax is NameSyntax or StringTypeSyntax or CodePageTypeSyntax
            || syntax is FileTypeSyntax { OfKeyword: null } && declaration.TypeKeyword is null))
        {
            // A code page dcc64 37.0 takes only after type and System's AnsiString, named so or by an alias of it (TA = type
            // AnsiString(1252)): after another name (TA = Integer (5);, TA = AnsiString(1252);, TA = type UTF8String(1252);) the
            // parenthesis ends the type, "';' expected but '(' found" there (ParseOptions.TypeEndsBeforeValue, Parser.
            // TypeDeclarationSemicolon), as its probes show (TO-DO-PAS "Native Pascal: A Type Declaration's Stray Tokens and a
            // Procedural Type's Last Directives, as dcc64").
            if (syntax is CodePageTypeSyntax codePage)
            {
                quiet++;
                var named = ResolveTypeName(codePage.Name, scope);
                quiet--;
                if (declaration.TypeKeyword is null || !ReferenceEquals(named, SystemType("AnsiString")))
                    compilation.ForceError(codePage.OpenParen, ParseOptions.TypeEndsBeforeValue);
            }
            var target = ResolveType(syntax, scope);
            // TS20 = string[20]: a short string type of its own, as an array type is, named so where dcc64 37.0 names it (E2010
            // 'TS20', not 'ShortString'; TO-DO-PAS "Native Pascal: Named Short String and Real Types Named as dcc64"), as System's
            // ShortString is named.
            if (declaration.TypeKeyword is null && syntax is StringTypeSyntax { Length: not null } && target is { TypeKind: TypeKind.String, MaxLength: { } length })
            {
                var named = new TypeSymbol(name, TypeKind.String, declaration) { Container = container, MaxLength = length };
                Declare(table, named, declaration.Identifier, other);
                compilation.Reference(declaration, named);
                return;
            }
            if (declaration.TypeKeyword is null)
            {
                // The alias's name, whose uses warn of its own hints, not of its type's (Binder.Hints.cs). Of a type in error (TA
                // = Nope;, TA = ;, TA after a stray name, TA = Integer Foo;: Foo) it names a type of no kind, which takes any use
                // without an error, as dcc64 37.0 declares it (TO-DO-PAS "Native Pascal: A Type Declaration's Stray Tokens and a
                // Procedural Type's Last Directives, as dcc64", its probes: TC = TA; then silent, Foo = Byte; then E2004), its
                // E2004 where dcc64's reading is when it has read the type, at the token after it (procedure; cdecl; stdcall;
                // twice: the second stdcall's left out after its "'=' expected but ';' found").
                bool known = table.Find(name) is not null;
                if (target.TypeKind != TypeKind.Error) DeclareAlias(table, name, target, declaration.Identifier, other);
                else Reading(declaration.Type, () => DeclareAlias(table, name, new TypeSymbol(name, TypeKind.Error, declaration) { Container = container },
                    declaration.Identifier, other));
                if (!known && table.Find(name) is { } aliased) aliases[aliased] = container is TypeSymbol ? null : declaration;
                compilation.Reference(declaration, target);
                return;
            }
            var distinct = new TypeSymbol(name, target.TypeKind, declaration) { Container = container, BaseType = target };
            CopyStructure(distinct, target);
            Declare(table, distinct, declaration.Identifier, other);
            compilation.Reference(declaration, distinct);
            return;
        }

        TypeSymbol symbol;
        if (replacing is not null) symbol = replacing;
        else if (forward is not null)
        {
            symbol = forward;
            symbol.IsForward = false;
        }
        else if (RedeclaredClass(declaration, table, other) is { } earlier)
        {
            // A class after a class of its name, an interface after an interface: E2004 at the token after its keyword, where
            // dcc64 37.0 looks for a forward declaration's semicolon. The later class takes the name, the earlier one keeping
            // it for its methods' E2065 ('TA.M'); the later interface's members join the earlier's (TI = interface procedure M;
            // end; then TI = interface procedure N; end; X.M and X.N both found, M declared again E2252), as dcc64 takes them
            // (TO-DO-PAS "Native Pascal: A Redeclaration After E2004, as dcc64", its probes).
            var keyword = LocalClassKeyword(syntax)!;
            Reading(After(keyword), () => Report(keyword, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name)));
            if (earlier.TypeKind == TypeKind.Interface) symbol = earlier;
            else
            {
                symbol = new TypeSymbol(name, TypeKind.Class, declaration) { Container = container };
                table.Replace(symbol);
            }
        }
        else
        {
            symbol = new TypeSymbol(name, KindOf(syntax), declaration) { Container = container };
            if (!Declare(table, symbol, declaration.Identifier, other)) symbol = RefusedType(syntax, declaration, container);
        }
        symbol.Definition = declaration;
        compilation.Reference(declaration, symbol);
        // A class or an old-style object type takes a number among its scope's types of no name of their own, as dcc64 37.0
        // numbers them (NumberAnonymous), but one declared in a class or a record (TO-DO-PAS "Native Pascal: Local Types
        // Qualified in E2014", its probes); one a routine declares (E2059), a method or a nested routine too, takes its
        // unit's or program's, not the routine's (TO-DO-PAS "Native Pascal: E2065 for an Anonymous Record's and a Local
        // Class's Methods", its probes).
        if (syntax is ClassTypeSyntax && container is not TypeSymbol && (container is RoutineSymbol ? (Symbol?)container.Unit : NumberingScope(container)) is { } numbering)
            TakeAnonymousNumber(numbering);

        var typeScope = scope;
        if (declaration.TypeParameters is not null && forward is not null)
        {
            // The forward declaration's parameters, which the instances made meanwhile replace, named again: E2037 where
            // the names differ.
            var parameters = new SymbolTable();
            symbol.TypeParameterTable = parameters;
            typeScope = new Scope(parameters, scope, symbol);
            var list = declaration.TypeParameters.Parameters;
            for (int i = 0; i < list.Count && i < symbol.TypeParameters.Count; i++)
            {
                var parameter = symbol.TypeParameters[i];
                if (!string.Equals(parameter.Name, list[i].Identifier.ValueText, StringComparison.OrdinalIgnoreCase))
                    Report(list[i].Identifier, (s, t) => BindingErrors.DeclarationDiffers(s, t, name));
                parameters.Add(parameter.Name, parameter);
                compilation.Reference(list[i], parameter);
            }
            for (int i = 0; i < list.Count && i < symbol.TypeParameters.Count; i++) BindConstraints(symbol.TypeParameters[i], list[i], typeScope);
        }
        else if (declaration.TypeParameters is not null)
        {
            var parameters = new SymbolTable();
            symbol.TypeParameterTable = parameters;
            typeScope = new Scope(parameters, scope, symbol);
            BindTypeParameters(declaration.TypeParameters, parameters, symbol.TypeParameters, typeScope, symbol);
        }
        if (syntax is PointerTypeSyntax pointer)
        {
            symbol.PointerMath = pointer.Caret.Settings.Option("POINTERMATH") is "ON";
            WarnPointerTarget(pointer.Type, typeScope);
            pending.Add((symbol, pointer, typeScope));
            return;
        }
        if (syntax is ClassOfTypeSyntax classOf)
        {
            WarnPointerTarget(classOf.Type, typeScope);
            if (classOf.Type is QualifiedNameSyntax qualified && StartsWithUnit(qualified, typeScope))
                symbol.ElementType = ClassOfAfterUnit(classOf, qualified, declaration, typeScope);
            else pending.Add((symbol, syntax, typeScope));
            DeclareAfterRefusedDot(declaration, table, container, other);
            return;
        }
        if (syntax is ClassTypeSyntax { Keyword.Kind: SyntaxKind.ObjectKeyword } objectType) CheckObjectDeclaration(declaration, objectType);
        FillType(symbol, syntax, typeScope, table);
        if (forward is not null) CompletePendingInstances(symbol);
        // A class's resolution clauses' errors as dcc64 37.0 reports them, as it reads the class (CheckSectionImplementations).
        if (symbol.TypeKind == TypeKind.Class && listingClasses.Contains(symbol)) CheckResolutionClauses(symbol);
        // An interface a class member ended at its semicolon, its heritage, its GUID and its members bound as dcc64 37.0 reads
        // them before that member: not completely defined, E2086 at the section's end and in a class's heritage.
        if (endedByClass)
        {
            symbol.IsForward = true;
            forwards.Add((symbol, declaration.Identifier));
        }
    }

    /// <summary>
    /// Whether a type's declaration is of an interface a class member ended (the parser's TakeInterfaceClass), one not
    /// completely defined as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: An Interface's Class Members Refused, as dcc64",
    /// its probes): at its semicolon, of no end, the tokens from class skipped before that semicolon (an interface declared
    /// forward, TI = interface;, has none there), or at a word, its end missing after them.
    /// </summary>
    static bool EndedByClassMember(TypeDeclarationSyntax declaration) => declaration.Type switch
    {
        InterfaceTypeSyntax { EndKeyword: null } => declaration.Semicolon.LeadingTrivia.Any(t => t.Kind == SyntaxKind.SkippedTokensTrivia),
        InterfaceTypeSyntax { EndKeyword: { IsMissing: true } end } => end.LeadingTrivia.Any(t => t.Kind == SyntaxKind.SkippedTokensTrivia),
        _ => false,
    };

    /// <summary>
    /// A distinct type's (type T) parts, its original's: its bounds, elements, fields and signature. A class's are its
    /// ancestor's, which the distinct class is a descendant of.
    /// </summary>
    static void CopyStructure(TypeSymbol distinct, TypeSymbol target)
    {
        distinct.ElementType = target.ElementType;
        distinct.Low = target.Low;
        distinct.High = target.High;
        distinct.MaxLength = target.MaxLength;
        distinct.IsPacked = target.IsPacked;
        distinct.DeclaredAlignment = target.DeclaredAlignment;
        distinct.Settings = target.Settings;
        distinct.Signature = target.Signature;
        distinct.IsMethodPointer = target.IsMethodPointer;
        distinct.IsReference = target.IsReference;
        if (target.TypeKind is TypeKind.Class or TypeKind.Interface) return;
        distinct.Members = target.Members;
        distinct.VariantPart = target.VariantPart;
        distinct.IndexTypes.AddRange(target.IndexTypes);
        distinct.Fields.AddRange(target.Fields);
        distinct.EnumMembers.AddRange(target.EnumMembers);
    }

    /// <summary>
    /// A generic type's or routine's parameters, declared in their own table; then their constraints, which may name them,
    /// unless <paramref name="constraints"/> is false (a method's implementation, which names none).
    /// </summary>
    void BindTypeParameters(TypeParameterListSyntax list, SymbolTable table, List<TypeSymbol> parameters, Scope scope, Symbol container, bool constraints = true)
    {
        foreach (var parameter in list.Parameters)
        {
            var symbol = new TypeSymbol(parameter.Identifier.ValueText, TypeKind.TypeParameter, parameter) { Container = container };
            if (Declare(table, symbol, parameter.Identifier)) parameters.Add(symbol);
        }
        if (!constraints) return;
        // Its constraints (Binder.Generics.cs).
        foreach (var parameter in list.Parameters)
            if (parameters.FirstOrDefault(p => p.Declaration == parameter) is { } declared) BindConstraints(declared, parameter, scope);
            else foreach (var constraint in parameter.Constraints) if (constraint.Type is not null) ResolveType(constraint.Type, scope);
    }

    static TypeKind KindOf(TypeSyntax syntax) => syntax switch
    {
        // An old-style object type: a record with an ancestor (FillObjectType).
        ClassTypeSyntax { Keyword.Kind: SyntaxKind.ObjectKeyword } => TypeKind.Record,
        ClassTypeSyntax => TypeKind.Class,
        RecordTypeSyntax => TypeKind.Record,
        InterfaceTypeSyntax => TypeKind.Interface,
        HelperTypeSyntax => TypeKind.Helper,
        EnumTypeSyntax => TypeKind.Enumeration,
        SetTypeSyntax => TypeKind.Set,
        ArrayTypeSyntax { ElementType: ConstTypeSyntax } => TypeKind.ArrayOfConst,
        ArrayTypeSyntax array => array.Indexes.Count > 0 ? TypeKind.Array : TypeKind.DynamicArray,
        PointerTypeSyntax => TypeKind.Pointer,
        ClassOfTypeSyntax => TypeKind.ClassReference,
        ProceduralTypeSyntax => TypeKind.Procedural,
        SubrangeTypeSyntax => TypeKind.Subrange,
        FileTypeSyntax => TypeKind.File,
        StringTypeSyntax => TypeKind.String,
        _ => TypeKind.Error,
    };

    /// <summary>
    /// A type in a declaration: a name bound to its type (E2003, E2005), or a type the syntax makes (anonymous), whose
    /// enumeration members are declared where the declaration is.
    /// </summary>
    TypeSymbol ResolveType(TypeSyntax syntax, Scope scope, bool parameter = false)
    {
        switch (syntax)
        {
            case NameSyntax name:
                return ResolveTypeName(name, scope);
            case StringTypeSyntax text:
                // string is the long string under {$H-} too, as dcc64 37.0 ignores the switch (TO-DO-PAS "Native Pascal: {$H-}
                // and string, as dcc64 Gives Them"); {$IFOPT H-} still sees it off.
                if (text.Length is null) return Types.String;
                return ShortStringType(text, scope);
            case CodePageTypeSyntax codePage:
            {
                // AnsiString(N): a byte string of code page N, which TypeRelations.CodePageOf finds; its values are AnsiString's.
                var page = BindExpression(codePage.CodePage, scope);
                var named = ResolveTypeName(codePage.Name, scope);
                if (!TypeRelations.IsByteString(named) || OrdinalOf(page.Value) is not { } number || number < 0 || number > 0xFFFF) return named;
                return new TypeSymbol($"{named.Name}({number})", TypeKind.String, syntax) { Container = scope.Owner, BaseType = named, CodePage = (int)number };
            }
            case ConstTypeSyntax:
                // The element type of array of const: System's TVarRec (TO-DO-PAS "Native Pascal: The Run-Time Library").
                return SystemType("TVarRec");
            case FileTypeSyntax { OfKeyword: null }:
                // file: System's untyped file type, one type wherever it is written, as System.file is, as dcc64 37.0 takes it
                // (TO-DO-PAS "Native Pascal: System.file as the Untyped File Type").
                return SystemType("file");
            default:
                // A class, an old-style object type, an interface or a dispinterface of no name of its own (a variable's or
                // a field's type) is E2058 at its keyword, and in a routine E2059 at the token after it too, as dcc64 37.0
                // reports them; it is made all the same (TO-DO-PAS "Native Pascal: E2058 for a Class or Interface as an
                // Anonymous Variable Type").
                if (syntax is ClassTypeSyntax or InterfaceTypeSyntax && LocalClassKeyword(syntax) is { } keyword)
                {
                    Report(keyword, BindingErrors.ClassOutsideTypeSection);
                    if (scope.Routine is not null) Reading(After(keyword), () => Report(keyword, BindingErrors.LocalClassType));
                }
                var kind = KindOf(syntax);
                if (parameter && syntax is ArrayTypeSyntax { Indexes.Count: 0 } && kind == TypeKind.DynamicArray) kind = TypeKind.OpenArray;
                var type = new TypeSymbol("", kind, syntax) { Container = InCode(scope) ? CodeOwner(scope) : scope.Owner };
                if (syntax is PointerTypeSyntax pointer)
                {
                    // Its target's name reported undeclared before E2005, as in a routine's heading (R: ^Lost after A: Lost).
                    inHeading++;
                    type.ElementType = ResolveType(pointer.Type, scope);
                    inHeading--;
                    type.PointerMath = pointer.Caret.Settings.Option("POINTERMATH") is "ON";
                }
                else FillType(type, syntax, scope, scope.Table);
                NumberAnonymous(type, scope.Owner);
                return type;
        }
    }

    /// <summary>
    /// Whether a scope is a block of statements (a compound statement's, a try's, an inline variable's, a with statement's), whose
    /// own scopes have no owner of their own or a with statement's object's type.
    /// </summary>
    static bool InCode(Scope scope) => scope.Owner is null || scope is MemberScope { With: not null };

    /// <summary>
    /// The routine, or the program or unit, whose code a block of statements is (InCode): what a type of no name written there
    /// (TBox&lt;array of Integer&gt; in a statement, an inline variable's) is declared in, so that it is named after its own unit
    /// (TBox&lt;Unit.array of Integer&gt;; TO-DO-PAS "Native Pascal: An Anonymous Array's Generic Instance Named in Its Own
    /// Unit"), not System's. It is numbered as before, by the block's own scope (NumberAnonymous).
    /// </summary>
    static Symbol? CodeOwner(Scope scope)
    {
        for (Scope? current = scope; current is not null; current = current.Parent)
            if (current.Owner is RoutineSymbol or UnitSymbol) return current.Owner;
        return null;
    }

    /// <summary>
    /// How many numbers dcc64 37.0 has given in each scope it numbers types of no name of their own in (NumberAnonymous): a
    /// unit or a program, a routine, and a record, an object type or a class, whose methods' locals it numbers too.
    /// </summary>
    readonly Dictionary<Symbol, int> anonymousCounts = [];

    /// <summary>
    /// A type of no name of its own numbered as dcc64 37.0 numbers it in its scope (NumberingScope), after the types it holds,
    /// so that E2010 and E2014 name an enumeration or a record of no name by it (TypeRelations.MessageName; TO-DO-PAS "Native
    /// Pascal: Unnamed Enumerations and Records Named as dcc64", its probes): an enumeration, a record, a dynamic array and a
    /// static array of managed elements (HoldsManagedValues) take a number; a set, a subrange, a pointer, a procedural type, a
    /// short string, a file, an open array and another static array do not. A class or an object type declared, a unit's
    /// implementation, a type and a routine whose declarations were refused take one too (TakeAnonymousNumber, RefusedType,
    /// KeepRefusedRoutine). A class, an object type and an interface of no name of their own
    /// (E2058) take one, and a class or an object type then another among its unit's or program's, a record's field's and a
    /// routine's too, as one a routine declares does (BindTypeDeclaration): C ':1', I ':3', O ':4', CD ':6' of four in a row
    /// (TO-DO-PAS "Native Pascal: E2058 for a Class or Interface as an Anonymous Variable Type", its probes).
    /// </summary>
    void NumberAnonymous(TypeSymbol type, Symbol? owner)
    {
        bool numbered = type.TypeKind switch
        {
            TypeKind.Enumeration or TypeKind.Record or TypeKind.DynamicArray or TypeKind.Class or TypeKind.Interface => true,
            TypeKind.Array => HoldsManagedValues(type.ElementType),
            _ => false,
        };
        if (!numbered || NumberingScope(owner) is not { } scope) return;
        type.AnonymousNumber = TakeAnonymousNumber(scope);
        if ((type.TypeKind == TypeKind.Class || type.IsObject) && owner?.Unit is { } unit) TakeAnonymousNumber(unit);
    }

    /// <summary>
    /// A type whose declaration was refused (E2004: its name reported undeclared before, or declared already), kept as dcc64
    /// 37.0 keeps it (TO-DO-PAS "Native Pascal: E2065 for a Class or Routine Not Declared After E2004", its probes): a type of
    /// no name of its own, numbered among its scope's (NumberingScope) where such a type of its kind is (NumberAnonymous's
    /// enumerations, records, dynamic arrays, classes, object types and interfaces), a class's and an object type's before the
    /// number every class declared takes (BindTypeDeclaration), so that its methods' E2065 name it (':1.M') and a record's
    /// methods are E2433, as those of a record of no name.
    /// </summary>
    TypeSymbol RefusedType(TypeSyntax syntax, TypeDeclarationSyntax declaration, Symbol container)
    {
        var type = new TypeSymbol("", KindOf(syntax), declaration) { Container = container };
        if (type.TypeKind is TypeKind.Enumeration or TypeKind.Record or TypeKind.DynamicArray or TypeKind.Class or TypeKind.Interface
            && NumberingScope(container) is { } scope)
            type.AnonymousNumber = TakeAnonymousNumber(scope);
        return type;
    }

    /// <summary>
    /// The class a class declaration declares again, or the interface an interface declaration does, which dcc64 37.0 takes as
    /// a forward declaration's completion after E2004 (BindTypeDeclaration): the one type of the name declared before, in the
    /// table or in the interface, complete, of that kind and of no type parameters; null for any other declaration (an object
    /// type, a dispinterface, a record after a class, a class after an interface or after a name for a type).
    /// </summary>
    static TypeSymbol? RedeclaredClass(TypeDeclarationSyntax declaration, SymbolTable table, SymbolTable? other)
    {
        var kind = declaration.Type switch
        {
            ClassTypeSyntax { Keyword.Kind: SyntaxKind.ClassKeyword } => TypeKind.Class,
            InterfaceTypeSyntax { Keyword.Kind: SyntaxKind.InterfaceKeyword } => TypeKind.Interface,
            _ => TypeKind.Error,
        };
        if (kind == TypeKind.Error || declaration.TypeParameters is not null) return null;
        var name = declaration.Identifier.ValueText;
        return (table.Find(name) ?? other?.Find(name)) is [TypeSymbol { IsForward: false, Arity: 0, Declaration: TypeDeclarationSyntax } earlier]
            && earlier.TypeKind == kind && earlier.Unit?.View is null && string.Equals(earlier.Name, name, StringComparison.OrdinalIgnoreCase) ? earlier : null;
    }

    /// <summary>The next of a scope's numbers for types of no name of their own (NumberAnonymous).</summary>
    int TakeAnonymousNumber(Symbol scope)
    {
        anonymousCounts.TryGetValue(scope, out var count);
        anonymousCounts[scope] = ++count;
        return count;
    }

    /// <summary>
    /// The scope dcc64 37.0 numbers a type of no name of its own in: a method's locals, and those of a routine nested in a
    /// method, however deep, its record's, object type's or class's (TypeRelations.NumberingType), else where it is declared.
    /// </summary>
    static Symbol? NumberingScope(Symbol? owner) => TypeRelations.NumberingType(owner) is { } type ? type : owner;

    /// <summary>Whether a type's values are managed as Delphi manages them: a long string, a dynamic array, an interface, a variant, a reference to a routine, a record or a static array holding one.</summary>
    static bool HoldsManagedValues(TypeSymbol? type, int depth = 0)
    {
        if (type is null || depth > 64) return false;
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.String => root.MaxLength is null,
            TypeKind.DynamicArray or TypeKind.Interface or TypeKind.Variant => true,
            TypeKind.Procedural => root.IsReference,
            TypeKind.Array => HoldsManagedValues(root.ElementType, depth + 1),
            TypeKind.Record => root.Fields.Any(field => HoldsManagedValues(field.Type, depth + 1)),
            _ => false,
        };
    }

    /// <summary>
    /// A record's end align N (Delphi 13): N a constant integer, 1, 2, 4, 8 or 16, else none, as dcc64 37.0 takes it: E2573 for
    /// another integer, E2010 naming the value's type and Integer for a value of another type. N is compared with ==, not a
    /// constant pattern, which Stage 0 does not compile for a decimal.
    /// </summary>
    int? RecordAlignment(RecordAlignmentSyntax alignment, Scope scope)
    {
        var value = BindConstantExpression(alignment.Value, scope);
        if (!value.IsConstant) return null;
        if (value.Type is { } given && !IsIntegerType(given))
        {
            Report(alignment.Value, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(given), "Integer"));
            return null;
        }
        if (OrdinalOf(value.Value) is { } n && (n == 1 || n == 2 || n == 4 || n == 8 || n == 16)) return (int)n;
        Report(alignment.Value, BindingErrors.IllegalAlignValue);
        return null;
    }

    /// <summary>
    /// string[N]: a short string of N characters, N an integer constant from 0 to 255, as dcc64 37.0 checks it (TO-DO-PAS
    /// "Native Pascal: TypeErrors' Diagnostics as dcc64 37.0 Gives Them", its probes): E2056 for one beyond (string[300],
    /// string[-1]), E2013 for a constant of another type (string[1.5], string['a'], string[KS]).
    /// </summary>
    TypeSymbol ShortStringType(StringTypeSyntax text, Scope scope)
    {
        var length = BindConstantExpression(text.Length!, scope);
        int maxLength = 255;
        if (length.IsConstant)
        {
            if (!IsIntegerType(length.Type)) Report(text.Length!, BindingErrors.IntegerExpressionRequired);
            else if (OrdinalOf(length.Value) is { } n && n >= 0 && n <= 255) maxLength = (int)n;
            else Report(text.Length!, BindingErrors.ShortStringTooLong);
        }
        return new TypeSymbol("", TypeKind.String, text) { Container = scope.Owner, MaxLength = maxLength };
    }

    TypeSymbol SystemType(string name) =>
        compilation.System.Interface.Find(name)?.FirstOrDefault(s => s is TypeSymbol) as TypeSymbol ?? errorType;

    /// <summary>
    /// The scope around the outermost type an enumeration is nested in (past the types' declaration scopes and generic
    /// parameters): the unit's section, the program's or the routine's. dcc64 37.0 declares a nested enumeration's names
    /// there too, unscoped ones, at any depth and of an anonymous field type too (TBase.TKind's kC seen in the unit and in
    /// the units that use it, E2004 for a name declared there again; TO-DO-PAS "Native Pascal: A Nested Enumeration's
    /// Names Seen in Its Unit"); the type's own name is not.
    /// </summary>
    static Scope? EnclosingDeclarations(Scope scope)
    {
        for (Scope? current = scope; current is not null; current = current.Parent)
            if (current.Owner is not TypeSymbol && current.Table is not null) return current;
        return null;
    }

    /// <summary>
    /// A type's parts and members from its syntax; enumeration members go into <paramref name="enumTable"/> too, and a
    /// nested enumeration's into the scope around its outermost type (EnclosingDeclarations).
    /// </summary>
    void FillType(TypeSymbol type, TypeSyntax syntax, Scope scope, SymbolTable? enumTable)
    {
        switch (syntax)
        {
            case ClassTypeSyntax cls:
                type.Settings = cls.Keyword.Settings;
                type.IsPacked = cls.PackedKeyword is not null;
                bool abstractSealed = CheckAbstractSealed(cls);
                if (cls.Keyword.Kind == SyntaxKind.ObjectKeyword) FillObjectType(type, cls, scope);
                else
                {
                    BindHeritage(type, cls.Heritage, scope);
                    // A C# view's class without a base is System.Object, the values' root (CSharpViews.cs), under no TObject.
                    if (type.BaseType is null && cls.Keyword.Kind == SyntaxKind.ClassKeyword && !IsSystemType(type, "TObject") && type.Unit?.View is null)
                        type.BaseType = SystemType("TObject") is { TypeKind: TypeKind.Class } root ? root : null;
                    // The first section, which names no visibility, published in a class declared in the {$M+} state or descending
                    // from one, as Delphi's (TPersistent's descendants, their components' fields), else public.
                    BindMembers(cls.Members, type, scope, HasTypeInfoState(type) ? Visibility.Published : Visibility.Public);
                }
                // abstract and sealed together: E2540 at the token after the type's end (or its heritage, short), naming it.
                if (abstractSealed)
                    Reading(cls, () => Report(cls.EndKeyword is { IsMissing: false } end ? end : cls.LastToken()!, (s, t) => BindingErrors.SealedAbstractType(s, t, type.Name)));
                break;
            case InterfaceTypeSyntax interfaceType:
                // A dispinterface's ancestor: E2228 at its open parenthesis (TO-DO-PAS "Native Pascal: Interface Method
                // Directives Ranked, H2219 and E2228, as dcc64", its probes). A dispinterface without its GUID: E2229 at the
                // token after its keyword or its ancestor, after a routine's E2059 there, which the flood control leaves it out
                // after, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2229 for a Dispinterface Without Its GUID").
                if (interfaceType is { Keyword.Kind: SyntaxKind.DispInterfaceKeyword, Heritage: { } ancestor })
                    Report(ancestor.OpenParen, BindingErrors.DispinterfaceAncestor);
                // After two ancestors or more dcc64 reads no GUID: E2229 at the token after the GUID ("Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as dcc64").
                if (interfaceType.Keyword.Kind == SyntaxKind.DispInterfaceKeyword && (interfaceType.Guid is null || interfaceType.Heritage is { Types.Count: > 1 }))
                    Reading(interfaceType.Guid is { } unread ? After(unread) : interfaceType.Heritage is { } heritage ? After(heritage) : After(interfaceType.Keyword),
                        () => Report(interfaceType.Keyword, BindingErrors.DispinterfaceWithoutGuid));
                BindHeritage(type, interfaceType.Heritage, scope);
                // A C# view's interface is seen without IInterface (the across draft's section 8.6).
                if (type.BaseType is null && interfaceType.Keyword.Kind == SyntaxKind.InterfaceKeyword && !IsSystemType(type, "IInterface") && type.Unit?.View is null)
                    type.BaseType = SystemType("IInterface") is { TypeKind: TypeKind.Interface } root ? root : null;
                if (interfaceType.Guid is not null) BindExpression(interfaceType.Guid.Value, scope);
                BindMembers(interfaceType.Members, type, scope, Visibility.Public);
                break;
            case RecordTypeSyntax record:
                type.Settings = record.RecordKeyword.Settings;
                type.IsPacked = record.PackedKeyword is not null;
                if (record.Alignment is not null) type.DeclaredAlignment = RecordAlignment(record.Alignment, scope);
                BindMembers(record.Members, type, scope, Visibility.Public);
                if (record.VariantPart is not null) type.VariantPart = BindVariantPart(record.VariantPart, type, new DeclarationScope(type, scope));
                break;
            case HelperTypeSyntax helper:
                type.ElementType = ResolveHeritageType(helper.ExtendedType, scope);
                CheckHelperType(helper, type.ElementType, scope);
                if (helper.Heritage is not null && helper.Heritage.Types.Count > 0) type.BaseType = ResolveHeritageType(helper.Heritage.Types[0], scope);
                compilation.Helpers.Add(type);
                BindMembers(helper.Members, type, scope, Visibility.Public);
                break;
            case EnumTypeSyntax enumeration:
                type.Members = new SymbolTable();
                type.Settings = enumeration.OpenParen.Settings;
                bool scoped = enumeration.OpenParen.Settings.Option("SCOPEDENUMS") is "ON";
                long ordinal = 0;
                foreach (var member in enumeration.Members)
                {
                    // A member's value is an integer constant's or an earlier member's of the enumeration (TP_CALLBACK_PRIORITY_COUNT =
                    // TP_CALLBACK_PRIORITY_INVALID, TO-DO-PAS "Native Pascal: Delphi's Windows Units' Smaller Constructs"; E2026,
                    // E2010), else the one after the member before it.
                    if (member.Value is not null && BindConstantExpression(member.Value, scope) is { IsConstant: true } given)
                    {
                        bool own = given.Type is not null && TypeRelations.Root(given.Type) == type;
                        if ((IsIntegerType(given.Type) || own) && OrdinalOf(given.Value) is { } explicitOrdinal && explicitOrdinal >= int.MinValue && explicitOrdinal <= int.MaxValue)
                            ordinal = (long)explicitOrdinal;
                        else if (IsIntegerType(given.Type)) Report(member.Value, BindingErrors.ConstantViolatesSubrange);
                        else Report(member.Value, (s, t) => BindingErrors.IncompatibleTypes(s, t, "Integer", ValueTypeName(member.Value, given)));
                    }
                    type.Low = type.Low is { } least ? Math.Min(least, ordinal) : ordinal;
                    type.High = type.High is { } greatest ? Math.Max(greatest, ordinal) : ordinal;
                    var symbol = new ConstantSymbol(member.Identifier.ValueText, member)
                    {
                        Container = type.Name.Length > 0 ? type : scope.Owner,
                        Type = type,
                        Value = ordinal,
                        ValueSyntax = member.Value,
                    };
                    ordinal++;
                    if (!Declare(type.Members, symbol, member.Identifier)) continue;
                    type.EnumMembers.Add(symbol);
                    compilation.Reference(member, symbol);
                    if (!scoped && enumTable is not null) Declare(enumTable, symbol, member.Identifier);
                    if (!scoped && type.Container is TypeSymbol && EnclosingDeclarations(scope) is { Table: { } outerTable } outer)
                        Declare(outerTable, symbol, member.Identifier, outer.Owner is UnitSymbol unit && outerTable != unit.Interface ? unit.Interface : null);
                }
                break;
            case SetTypeSyntax set:
                type.IsPacked = set.PackedKeyword is not null;
                type.ElementType = ResolveType(set.ElementType, scope);
                // A set's elements are an ordinal type's (E2001) with ordinals from 0 to 255 (E2028); a set of Char is one of AnsiChar.
                // A set of Char, or of a subrange of Char from #127 or below ('a'..'z', #0..#0, laid out over 0..255 as
                // TypeLayout.SetRange lays it), is W1050, as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: W1050 as dcc64 Gives
                // It"); one from #128 (#128..#255) is not.
                if (type.ElementType.TypeKind == TypeKind.Error) break;
                bool beyond = type.ElementType.Low is { } elementLow && elementLow < 0 || type.ElementType.High is { } elementHigh && elementHigh > 255;
                if (!IsOrdinalType(type.ElementType)) Report(set.ElementType, BindingErrors.OrdinalTypeRequired);
                else if (TypeRelations.Root(type.ElementType) == Types.Char && (beyond || (type.ElementType.Low ?? 0) <= 127))
                {
                    Report(set.ElementType, BindingErrors.WideCharReducedInSet);
                    if (beyond) type.ElementType = Types.AnsiChar;
                }
                else if (beyond) Report(set.ElementType, BindingErrors.SetTooLarge);
                break;
            case ArrayTypeSyntax array:
                type.IsPacked = array.PackedKeyword is not null;
                foreach (var index in array.Indexes)
                {
                    var indexType = ResolveType(index, scope);
                    type.IndexTypes.Add(indexType);
                    if (indexType.TypeKind != TypeKind.Error && !IsOrdinalType(indexType)) Report(index, BindingErrors.OrdinalTypeRequired);
                }
                type.ElementType = ResolveType(array.ElementType, scope);
                if (array.Indexes.Count > 0) CheckViewStructPart(array.ElementType, type.ElementType, "a static array's element");
                if (IsTooLarge(type)) Report(syntax, BindingErrors.DataTypeTooLarge);
                break;
            case ClassOfTypeSyntax classOf:
                type.ElementType = ClassOf(classOf, scope);
                break;
            case ProceduralTypeSyntax procedural:
                var kind = procedural.Keyword.Kind == SyntaxKind.FunctionKeyword ? RoutineKind.Function : RoutineKind.Procedure;
                var signature = new RoutineSymbol("", kind, syntax) { Container = type };
                // Its parameters' and result's types as a routine's heading's, a name reported undeclared before E2005 there
                // (LookupName; TO-DO-PAS "Native Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a
                // Parenthesis, and E2005 or E2124, as dcc64", its probes: G, F: function: Lost; after A: Lost;).
                inHeading++;
                BindParameters(procedural.Parameters, signature, scope);
                if (procedural.ReturnType is not null)
                {
                    // A function's name where its colon is, read after a field's names (the parser's E2023 there): that error
                    // first, the name's own after it at its column (E2005 for a field's name) left out by dcc64 37.0's rule for
                    // errors close together (var X function GetP after a property's broken index list made GetP a field;
                    // TO-DO-PAS "Native Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index List", its probes).
                    if (procedural.Colon is { IsMissing: true } && procedural.ReturnType.Source is { } resultSource)
                        ReadTo(resultSource, procedural.ReturnType.Span.Start);
                    signature.ReturnType = ResolveResultType(procedural.ReturnType, scope);
                    // procedure: Integer: E2025 (ReportProcedureResult).
                    if (kind == RoutineKind.Procedure) ReportProcedureResult(procedural.ReturnType);
                }
                inHeading--;
                type.Signature = signature;
                type.IsMethodPointer = procedural.OfKeyword is not null;
                type.IsReference = procedural.ReferenceKeyword is not null;
                break;
            case SubrangeTypeSyntax subrange:
                BindSubrange(type, subrange, scope);
                break;
            case FileTypeSyntax file:
                if (file.Type is not null) type.ElementType = ResolveType(file.Type, scope);
                type.FileRecord = compilation.FileRecord;
                break;
            case StringTypeSyntax text:
                if (text.Length is not null) BindExpression(text.Length, scope);
                break;
        }
    }

    /// <summary>
    /// A subrange's bounds: constants (E2026) of one ordinal type (E2001, E2010), the low not above the high (E2011). Its
    /// host is their type, or for integers Integer, or Int64 or UInt64 where the bounds need it. A wrong one is an error type.
    /// As dcc64 37.0 checks them in a type declaration (TO-DO-PAS "Native Pascal: An Untyped Real Constant Named Double or
    /// Comp in E2010 Outside a List", its probes), a real low bound is taken as an Integer's: a high bound of no ordinal type
    /// or of another type than the low's is E2010 naming the low 'Integer' for a real, 'Int64' for an integer constant that
    /// is no typecast's, and the high as ValueTypeName names it (1..KR 'Int64' and 'Comp', KR..'a' 'Integer' and 'Char',
    /// 1..'z' 'Int64' and 'Char'); then a low bound of no ordinal type is E2001 (KR..3).
    /// </summary>
    void BindSubrange(TypeSymbol type, SubrangeTypeSyntax subrange, Scope scope)
    {
        var low = BindConstantExpression(subrange.Low, scope);
        var high = BindConstantExpression(subrange.High, scope);
        type.TypeKind = TypeKind.Error;
        // A typecast starting it, a type declaration's, a set's of one, a variable's or a field's (AnsiChar(#65)..AnsiChar(#90),
        // set of Char(65)..Char(70), Byte(1)..5): dcc64 37.0 reads the type's name as the type, E2029 "';' expected but '('
        // found" at its '(' (TO-DO-PAS "Native Pascal: E2011 for a Subrange Beyond Int64, and an Anonymous Enumeration's
        // Subrange Named 'Enumeration'", its probes); the main source's second parse reads on as dcc64 does (ForceError,
        // Parser.ForceTypeNameEnd).
        if (!low.IsError && LeadingTypecast(subrange, scope) is { } typecast)
        {
            var open = typecast.Arguments.OpenParen;
            if (!compilation.ForceError(open, "';'")) Report(open, (s, t) => AsterErrors.Expected(s, t, "';'", "'('"));
            return;
        }
        // An ordinal constant without '..' and a high bound, the parser's "'..' expected" (J: 5;, J: E of an enumeration's E,
        // J: Integer where an enumeration among a record's field's names has made Integer its element): dcc64 37.0 takes the
        // subrange of the low bound alone, so that a value of another type is E2010 'Integer', 'Char', 'Boolean' or
        // 'Enumeration' (TO-DO-PAS "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a
        // Field's Names, as dcc64", its probes).
        if (subrange.DotDot.IsMissing && !low.IsError && IsOrdinalType(low.Type)) high = low;
        if (low.IsError || high.IsError) return;
        bool realLow = TypeRelations.Root(low.Type!).TypeKind == TypeKind.Real;
        var lowType = realLow ? Types.Integer : low.Type!;
        // Its errors where dcc64 37.0's reading has got to, the token after its high bound (TO-DO-PAS "Native Pascal:
        // Diagnostics After an Error Among Declarations Left Out as dcc64's").
        if (IsOrdinalType(lowType) && (!IsOrdinalType(high.Type) || !TypeRelations.AreCompatible(lowType, high.Type!)))
        {
            string lowName = realLow ? "Integer" : UntypedIntegerName(subrange.Low, low) is not null ? "Int64" : TypeRelations.MessageName(low.Type!);
            Reading(subrange.High, () => Report(subrange.High, (s, t) => BindingErrors.IncompatibleTypes(s, t, lowName, ValueTypeName(subrange.High, high))));
            return;
        }
        if (!IsOrdinalType(low.Type) || !IsOrdinalType(high.Type))
        {
            Reading(subrange.High, () => Report(subrange, BindingErrors.OrdinalTypeRequired));
            return;
        }
        // A type declaration's subrange of characters, a set's in one too, from #128 to #255 up to one above #255
        // (#128..#300): dcc64 37.0 takes it as AnsiChar's, the high bound narrowed to AnsiChar (NarrowToAnsiChar: W1061 where
        // it lost information, #300 'I'), E2011 after it where it falls below the low one (TO-DO-PAS "Native Pascal: A Set
        // Type of a Char Subrange From #128 Beyond #255", its probes).
        if (low.Value is char lowChar && lowChar is >= (char)0x80 and <= (char)0xFF && high.Value is char highChar && highChar > 0xFF
            && (subrange.Parent is SetTypeSyntax set ? set.Parent : subrange.Parent) is TypeDeclarationSyntax)
            high = NarrowToAnsiChar(subrange.High, Types.AnsiChar, high) ?? high;
        decimal first = OrdinalOf(low.Value)!.Value, last = OrdinalOf(high.Value)!.Value;
        // Integer bounds as dcc64 37.0 holds them, in 64 bits (TO-DO-PAS "Native Pascal: E2011 for a Subrange Beyond Int64, and
        // an Anonymous Enumeration's Subrange Named 'Enumeration'", its probes): one above High(Int64) its bits as an Int64's
        // (9223372036854775808 -9223372036854775808, 18446744073709551615 -1), W1012 first for a high one above
        // 9223372036854775808 where the low one is not above High(Int64): 0..18446744073709551615 W1012 and E2011, -5..KU
        // W1012 and -5..-1, 9223372036854775808..18446744073709551615 -9223372036854775808..-1.
        bool integers = TypeRelations.Root(low.Type!).TypeKind == TypeKind.Integer && IsIntegerType(high.Type);
        if (integers && first <= long.MaxValue && last > 9223372036854775808m)
            Reading(subrange.High, () => Report(subrange, BindingErrors.AssignedViolatesSubrange));
        if (integers && first > long.MaxValue) first -= 18446744073709551616m;
        if (integers && last > long.MaxValue) last -= 18446744073709551616m;
        if (first > last)
        {
            Reading(subrange.High, () => Report(subrange, BindingErrors.LowBoundExceedsHighBound));
            return;
        }
        var host = TypeRelations.Root(low.Type!);
        if (host.TypeKind == TypeKind.Integer)
            host = first >= int.MinValue && last <= int.MaxValue ? Types.Integer : first >= long.MinValue && last <= long.MaxValue ? Types.Int64 : Types.UInt64;
        type.TypeKind = TypeKind.Subrange;
        type.BaseType = host;
        type.Low = first;
        type.High = last;
    }

    /// <summary>
    /// The typecast a subrange type starts with (AnsiChar(#65) of AnsiChar(#65)..AnsiChar(#90)), where it is a type
    /// declaration's type, a set's in one, or a variable's or a field's (BindSubrange), its low bound bound without an
    /// error; null for any other.
    /// </summary>
    InvocationExpressionSyntax? LeadingTypecast(SubrangeTypeSyntax subrange, Scope scope)
    {
        SyntaxNode? owner = subrange.Parent is SetTypeSyntax set ? set.Parent : subrange.Parent;
        if (owner is not (TypeDeclarationSyntax or VarDeclarationSyntax)) return null;
        var first = subrange.Low;
        while (first is BinaryExpressionSyntax binary) first = binary.Left;
        if (first is not InvocationExpressionSyntax invocation || invocation.Span.Start != subrange.Span.Start) return null;
        bool typecast = invocation.Expression is QualifiedNameSyntax qualified
            ? LookupName(qualified, scope) is [TypeSymbol, ..] : compilation.GetSymbol(invocation.Expression) is TypeSymbol;
        return typecast ? invocation : null;
    }

    /// <summary>Whether a static array's size is 2 GB or more (E2100), where its index types and element size are known.</summary>
    static bool IsTooLarge(TypeSymbol array)
    {
        if (array.TypeKind != TypeKind.Array || array.ElementType?.Size is not { } elementSize) return false;
        decimal size = elementSize;
        foreach (var index in array.IndexTypes)
        {
            if (index.Low is not { } low || index.High is not { } high) return false;
            size *= high - low + 1;
            if (size > int.MaxValue) return true;
        }
        return false;
    }

    bool IsSystemType(TypeSymbol type, string name) =>
        type.Container == compilation.System && string.Equals(type.Name, name, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A class's ancestor and interfaces, or an interface's parent: the first type of its heritage that is a class is its
    /// ancestor. A class derived from a sealed class or from its descendant (IsSealedLine: class sealed, or a C# class whose
    /// declarations say so) is E2353 at the token after the heritage, naming its ancestor, the class its descendant all the
    /// same, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Delphi's sealed Classes as HNIR's Sealed Classes"), before
    /// the verifier would see it (NCP0035). A class of a C# library's view is its library's own, derived as C# let it derive in
    /// its module (the core's XText from XNode, which its declarations mark Sealed): no E2353 (TO-DO-PAS "Native Pascal: The
    /// Real Core's Declarations the View Leaves Out Silently"). The type itself as its ancestor (TC = class(TC), IFoo =
    /// interface(IFoo), a generic one's instance too), or a class or interface declared forward and not yet completed (TB =
    /// class(TA) before TA's declaration completes it), first in the heritage, or an interface at any place, is E2086 at it,
    /// naming that type, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Class or Interface Its Own Ancestor";
    /// TypeNotCompleteName): the type is bound without it, a class under TObject, an interface under IInterface, so that no
    /// line of ancestors goes round. A class's first type that is no class (a class reference type, Integer, a record, an
    /// interface: class(IX) too) is E2021, and a type after it that is no interface (class(TObject, TC)), or an interface's
    /// parent that is none, E2205 "Interface type required", each at the type and left out, as dcc64 37.0 reports them (TO-DO-PAS
    /// "Native Pascal: Binding Errors After a Declaration's Syntax Errors as dcc64's", its probes: TH = class(TR) of a TR
    /// that a refused dot declared as class of TObject).
    /// </summary>
    void BindHeritage(TypeSymbol type, HeritageSyntax? heritage, Scope scope)
    {
        if (heritage is null) return;
        for (int i = 0; i < heritage.Types.Count; i++)
        {
            var parent = ResolveHeritageType(heritage.Types[i], scope);
            if (parent.TypeKind == TypeKind.Error) continue;
            if (TypeRelations.Root(parent) is var named && (i == 0 || named.TypeKind == TypeKind.Interface)
                && (named == type || named.GenericDefinition == type || named.IsForward))
            {
                var incomplete = named.GenericDefinition ?? named;
                Report(heritage.Types[i], (s, t) => BindingErrors.TypeNotCompletelyDefined(s, t, TypeNotCompleteName(incomplete)));
                continue;
            }
            // A class descending from an old-style object type is E2021, as dcc64 37.0 reports it (Binder.Objects.cs).
            if (type.TypeKind == TypeKind.Class && TypeRelations.Root(parent).IsObject)
            {
                Report(heritage.Types[i], BindingErrors.ClassTypeRequired);
                continue;
            }
            // A reference to type is an interface there (TImpl = class(TInterfacedObject, TRI)).
            bool first = i == 0 && type.TypeKind == TypeKind.Class;
            var root = TypeRelations.Root(parent);
            var kind = root is { TypeKind: TypeKind.Procedural, IsReference: true } ? TypeKind.Interface : root.TypeKind;
            if (type.TypeKind is TypeKind.Class or TypeKind.Interface && kind is not (TypeKind.TypeParameter or TypeKind.Error)
                && kind != (first ? TypeKind.Class : TypeKind.Interface))
            {
                Report(heritage.Types[i], first ? BindingErrors.ClassTypeRequired : BindingErrors.InterfaceTypeRequired);
                continue;
            }
            CheckViewHeritage(heritage.Types[i], type, parent);
            if (i == 0 && (parent.TypeKind == TypeKind.Class || type.TypeKind == TypeKind.Interface))
            {
                type.BaseType = parent;
                if (type.TypeKind == TypeKind.Class && type.Unit?.View is null && TypeRelations.Root(parent) is var ancestor && IsSealedLine(ancestor))
                    Reading(heritage, () => Report(heritage.Types[0], (s, t) => BindingErrors.SealedAncestor(s, t, ancestor.Name)));
            }
            // An interface the heritage names again, through an alias or as one generic instance too (class(TBase, IX, IX2) of
            // IX2 = IX, IG<Integer> twice): E2208 at it, its reading at the token after it, left out, as dcc64 37.0 reports it
            // (TO-DO-PAS "Native Pascal: E2208 for an Interface Named Twice in a Class's Heritage, as dcc64"); an interface an
            // ancestor implements or another of the heritage descends from is no error.
            else if (type.TypeKind == TypeKind.Class && type.Interfaces.Any(listed => TypeRelations.Root(listed) == root))
            {
                var duplicate = heritage.Types[i];
                Reading(duplicate, () => Report(duplicate, (s, t) => BindingErrors.InterfaceAlreadyImplemented(s, t, TypeRelations.MessageName(root), type.Name)));
            }
            else
            {
                type.Interfaces.Add(parent);
                WarnComListedAgain(heritage.Types[i], type, root);
            }
        }
        NoteListingClass(type);
    }

    /// <summary>
    /// A type of a class's, an interface's, an old-style object type's or a helper's heritage, or a helper's extended type:
    /// a name reported undeclared before is E2005 "'IMissing' is not a type identifier" there, not E2007, as dcc64 37.0
    /// reports it; a type argument in it (class(TList&lt;TMissing&gt;)) E2007 as elsewhere (TO-DO-PAS "Native Pascal: E2005
    /// for an Undeclared Identifier Named Again in a Class's Heritage, as dcc64", its probes).
    /// </summary>
    TypeSymbol ResolveHeritageType(TypeSyntax syntax, Scope scope)
    {
        var outer = heritageName;
        heritageName = syntax;
        try
        {
            return ResolveType(syntax, scope);
        }
        finally
        {
            heritageName = outer;
        }
    }

    /// <summary>
    /// NP0009, a warning of Native Pascal's own, where a class lists a COM interface that an ancestor lists itself
    /// (TDerived = class(TBase, IOCom), TBase listing IOCom): the platform gives the listing the ancestor's pointer, one
    /// hidden field of the object for both, where dcc64 37.0 gives it one of its own (the Language Reference's section 3.5,
    /// item 5, a deviation the user kept; TO-DO-PAS "Native Pascal: A Warning Where a Class Lists Again an Interface Its
    /// Ancestor Implements"). At the interface in the heritage, naming it and the nearest ancestor that lists it; dcc64 says
    /// nothing there. A Native Pascal interface listed again has a pointer of its own, as Delphi's, and is not warned of.
    /// </summary>
    void WarnComListedAgain(SyntaxNode at, TypeSymbol type, TypeSymbol listed)
    {
        if (type.TypeKind != TypeKind.Class || !TypeLayout.IsComInterface(listed) || TypeLayout.IsDispinterface(listed)) return;
        for (var ancestor = type.BaseType is { } parent ? TypeRelations.Root(parent) : null; ancestor is not null;
            ancestor = ancestor.BaseType is { } next ? TypeRelations.Root(next) : null)
        {
            if (!ancestor.Interfaces.Any(each => TypeRelations.Root(each) == listed)) continue;
            var lister = TypeRelations.MessageName(ancestor);
            Report(at, (s, t) => BindingErrors.ComInterfaceListedAgain(s, t, TypeRelations.MessageName(listed), lister, type.Name));
            return;
        }
    }

    /// <summary>
    /// A type's name as E2086 names it in a heritage (BindHeritage): a generic class's with its declaration's type parameters
    /// ('TG&lt;T&gt;', for TG&lt;Integer&gt; too), a generic interface's without them ('IG'), as dcc64 37.0 names them.
    /// </summary>
    static string TypeNotCompleteName(TypeSymbol type) =>
        type.Name + (type.TypeKind == TypeKind.Class && (type.Definition ?? type.Declaration) is TypeDeclarationSyntax { TypeParameters: { } list }
            ? string.Concat(list.DescendantTokens().Select(token => token.Text)) : "");

    /// <summary>
    /// Whether a class or an old-style object type is declared both abstract and sealed (class abstract sealed, object sealed
    /// abstract), E2383 at the first modifier of the other word than the first's, once, as dcc64 37.0 reports it (TO-DO-PAS
    /// "Native Pascal: abstract sealed After class and object"); FillType then reports E2540 at the token after its end. The
    /// type is sealed (TypeSymbol.IsSealed, E2353 for a descendant); a word written twice (abstract abstract) is taken.
    /// </summary>
    bool CheckAbstractSealed(ClassTypeSyntax syntax)
    {
        var modifiers = syntax.Modifiers;
        for (int i = 1; i < modifiers.Count; i++)
            if (modifiers[i].ContextualKind != modifiers[0].ContextualKind)
            {
                Report(modifiers[i], BindingErrors.AbstractAndSealed);
                return true;
            }
        return false;
    }

    // ----- Members -----

    /// <summary>
    /// The members of a class, record, interface or helper, in order, each seeing the members before it and the type's
    /// name: fields and class vars, constants, nested types, methods (their bodies come later, in the implementation),
    /// properties; visibility sections set each member's visibility. Their names are looked up as dcc64 looks them up in a
    /// declaration (DeclarationScope: the unit's own declarations, then the type's and its enclosing types' members, then
    /// the units used, never an ancestor's members); a property's accessors and specifiers are the type's members, its
    /// ancestors' too (BindProperty).
    /// </summary>
    void BindMembers(IReadOnlyList<DeclarationSyntax> members, TypeSymbol type, Scope outer, Visibility visibility)
    {
        type.Members ??= new SymbolTable();
        var scope = new DeclarationScope(type, outer);
        var memberScope = new MemberScope(type, outer);
        // A field right after a method or a property of an object type, a class or a record is E2169 at its first name, as
        // dcc64 37.0 reports it (a helper's field is its E2599); a field, a visibility section and a var or class var
        // section begin a run of fields again, as does a method's directive that dcc64 takes for a field's name, and a record's
        // virtual, after which it reads the next directive as one (TakenMethodDirectives).
        bool ordered = type.TypeKind is TypeKind.Class or TypeKind.Record, afterMethods = false;
        // A local record's or a record's of no name: a method E2433, a property E2434 and a class member E2435 (a class
        // method, a class var section, a class property), the first of these alone, a constant section E2437 and a type
        // section E2436, each at its keyword, the member declared all the same, as dcc64 37.0 reports them (TO-DO-PAS "Native
        // Pascal: E2433, E2434 and E2435 in Local and Anonymous Records"; the methods' E2065, CheckLocalPendingBodies).
        bool restricted = type.TypeKind == TypeKind.Record && !type.IsObject && (type.Name.Length == 0 || type.Container is RoutineSymbol);
        bool memberReported = false, interfaceFieldReported = false;
        foreach (var member in members)
        {
            if (restricted) ReportRestrictedMember(member, ref memberReported);
            switch (member)
            {
                case VisibilitySyntax section:
                    afterMethods = false;
                    visibility = (section.Keyword.Text.ToLowerInvariant(), section.StrictKeyword is not null) switch
                    {
                        ("private", true) => Visibility.StrictPrivate,
                        ("private", false) => Visibility.Private,
                        ("protected", true) => Visibility.StrictProtected,
                        ("protected", false) => Visibility.Protected,
                        ("published", _) => Visibility.Published,
                        ("automated", _) => Visibility.Automated,
                        _ => Visibility.Public,
                    };
                    // An old-style object type has no published section (E2184), as dcc64 37.0 reports it; its members are public.
                    if (type.IsObject && visibility == Visibility.Published)
                    {
                        Report(section.Keyword, BindingErrors.PublishedOnlyInClasses);
                        visibility = Visibility.Public;
                    }
                    // A class's published section where neither it nor an ancestor is of the {$M+} state: W1055 at its word,
                    // naming the class, its first one alone, the class then of that state for its descendants (their first
                    // section published), as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: W1055 and E2217 for a Published
                    // Section, as dcc64", its probes; an empty section, a nested, a generic or a local class too), under the
                    // warnings' switches of the token after the word ({$WARN TYPEINFO_IMPLICITLY_ADDED OFF} right after it too).
                    if (visibility == Visibility.Published && type is { TypeKind: TypeKind.Class, IsObject: false } && type.Unit?.View is null
                        && !HasTypeInfoState(type))
                    {
                        type.TypeInfoAdded = true;
                        var added = BindingErrors.TypeInfoAddedByPublished(section.Keyword.Source, section.Keyword.Span, TypeInfoAddedName(type));
                        if (Switched(added, (NextToken(section) ?? section.Keyword).Settings) is { } switched) Report(switched);
                    }
                    // A class's automated section, where dcc64 37.0 takes dispid, is a deprecated symbol's W1000 at its word, as
                    // dcc64 warns (TO-DO-PAS "Native Pascal: dispid Where dcc64 Takes It, and E2185 in a Record or a Helper").
                    if (visibility == Visibility.Automated && type is { TypeKind: TypeKind.Class, IsObject: false })
                        Report(section.Keyword, (s, t) => BindingErrors.SymbolHint(s, t, HintKinds.Deprecated, "AUTOMATED", null, unit: false));
                    break;
                case VarSectionSyntax fields:
                    afterMethods = false;
                    bool classVars = fields.ClassKeyword is not null;
                    foreach (var field in fields.Declarations)
                    {
                        ReportFieldInitializer(field);
                        BindField(field, type, scope, visibility, classVars, classVars ? null : type.Fields);
                    }
                    break;
                case VarDeclarationSyntax field:
                    // A helper's field is E2599 at its first name, wherever it is (a var section ends a helper: the parser's), as
                    // dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2599 for a Field in a Helper Type"), and "'END' expected"
                    // at its semicolon, by dcc64's rule for errors close together (Binder.cs, Flood); at its initializer's = too,
                    // before (TO-DO-PAS "Native Pascal: A Helper's Field Before a Class Method and With an Initializer, as dcc64").
                    // It is not declared, as dcc64 does not declare it: a property's accessor naming it E2168, its name in a
                    // method E2003 (TO-DO-PAS "Native Pascal: A Helper's Field Left Undeclared and Field Initializers Refused,
                    // as dcc64", its probes); its type is bound.
                    if (type.TypeKind == TypeKind.Helper)
                    {
                        Report(field.Names[0].Identifier, BindingErrors.FieldInHelper);
                        if (field.InitializerToken is { Kind: SyntaxKind.EqualsToken } equals)
                            Report(equals, (s, t) => AsterErrors.Expected(s, t, "'END'", "'='"));
                        if (field.Semicolon is { IsMissing: false } semicolon) Report(semicolon, (s, t) => AsterErrors.Expected(s, t, "'END'", "';'"));
                        BindOwnAttributes(field, scope);
                        if (field.Type is not IdentifierNameSyntax { Identifier.IsMissing: true })
                            ResolveType(field.Type, scope);
                        afterMethods = false;
                        break;
                    }
                    // An interface's field (a property's hint after its semicolon) is E2209 at its first name, the interface's
                    // first field's alone, its names each H2219 at the unit's end (CheckPendingBodies), as dcc64 37.0 reports
                    // them (TO-DO-PAS "Native Pascal: Interface Method Directives Ranked, H2219 and E2228, as dcc64", and "Native
                    // Pascal: W1002 for external's index and delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where
                    // dcc64 Takes It", their probes).
                    else if (type.TypeKind == TypeKind.Interface)
                    {
                        if (!interfaceFieldReported) Report(field.Names[0].Identifier, BindingErrors.FieldInInterface);
                        interfaceFieldReported = true;
                        foreach (var fieldName in field.Names)
                            if (!fieldName.Identifier.IsMissing) type.Unit?.PrivateNames.Add((null, fieldName.Identifier));
                    }
                    else if (ordered && afterMethods) Report(field.Names[0].Identifier, BindingErrors.FieldAfterMethods);
                    if (type.TypeKind is not (TypeKind.Helper or TypeKind.Interface)) ReportFieldInitializer(field);
                    afterMethods = false;
                    BindField(field, type, scope, visibility, false, type.Fields);
                    break;
                case ConstSectionSyntax constants:
                    foreach (var constant in constants.Declarations)
                    {
                        BindConstant(constant, scope, type.Members, type, Section.Local);
                        if (type.Members.Find(constant.Identifier.ValueText) is { } declared) declared[^1].Visibility = visibility;
                    }
                    break;
                case TypeSectionSyntax types:
                    BindTypeSection(types.Declarations, scope, type.Members, type, Section.Local);
                    break;
                // A routine's heading with a qualified name (procedure TO1.B;, procedure Nope.B(var M);): E2003 for the name before
                // the first dot, whatever declares it, and nothing declared, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A
                // Qualified Method Heading Among a Type's Members, as dcc64", its probes).
                case RoutineDeclarationSyntax { Heading.Name: QualifiedNameSyntax qualified }:
                    var qualifier = qualified.FirstToken()!;
                    if (!qualifier.IsMissing) Report(qualifier, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, qualifier.ValueText));
                    afterMethods = true;
                    break;
                case RoutineDeclarationSyntax method:
                    afterMethods = TakenMethodDirectives(method, type) == method.Directives.Count;
                    BindMethodDeclaration(method, type, scope, visibility);
                    break;
                case PropertyDeclarationSyntax property:
                    afterMethods = true;
                    BindProperty(property, type, scope, memberScope, visibility);
                    break;
            }
        }
    }

    /// <summary>
    /// A member a local record or a record of no name may not have (BindMembers): E2433, E2434 or E2435 where none of these
    /// has been reported in the record since its last field (reported; a method after a field E2433 again, as dcc64 37.0
    /// reports it, TO-DO-PAS "Native Pascal: The Declarations dcc64 Reads After E2379 With Another Directive, a class operator
    /// or a class var Section", its probes), E2437, E2436.
    /// </summary>
    void ReportRestrictedMember(DeclarationSyntax member, ref bool reported)
    {
        SyntaxToken? classKeyword = null, keyword = null;
        Func<SourceText, TextSpan, AsterDiagnostic>? make = null;
        switch (member)
        {
            case VarDeclarationSyntax:
                reported = false;
                return;
            case ConstSectionSyntax constants:
                Report(constants.Keyword, BindingErrors.LocalRecordConstant);
                return;
            case TypeSectionSyntax types:
                Report(types.TypeKeyword, BindingErrors.LocalRecordType);
                return;
            case VarSectionSyntax { ClassKeyword: { } classVar }:
                classKeyword = classVar;
                break;
            case RoutineDeclarationSyntax method:
                classKeyword = method.Heading.ClassKeyword;
                keyword = method.Heading.Keyword;
                make = BindingErrors.LocalRecordMethod;
                break;
            case PropertyDeclarationSyntax property:
                classKeyword = property.ClassKeyword;
                keyword = property.PropertyKeyword;
                make = BindingErrors.LocalRecordProperty;
                break;
            default:
                return;
        }
        if (reported) return;
        reported = true;
        if (classKeyword is { } at) Report(at, BindingErrors.LocalRecordClassMember);
        else if (keyword is { } plain && make is not null) Report(plain, make);
    }

    /// <summary>
    /// A field's initializer in a class, a record, an old-style object type or a class var section: "';' expected but '='
    /// found" at its =, as dcc64 37.0 refuses it, the parser having skipped what follows (ParseVarDeclaration; TO-DO-PAS
    /// "Native Pascal: A Helper's Field Left Undeclared and Field Initializers Refused, as dcc64", its probes); a helper's
    /// is "'END' expected" (BindMembers).
    /// </summary>
    void ReportFieldInitializer(VarDeclarationSyntax field)
    {
        if (field.InitializerToken is { Kind: SyntaxKind.EqualsToken } equals)
            Report(equals, (s, t) => AsterErrors.Expected(s, t, "';'", "'='"));
    }

    /// <summary>
    /// A field declaration's fields, declared among the type's members and laid out in <paramref name="layout"/> (null for
    /// class vars). A name a member before it has is E2004 at it before its type is read, as dcc64 37.0 reports it, the type's
    /// errors after it, which its rule for errors close together then leaves out within 10 columns (A: Lost E2004 alone; a
    /// field a routine's parameter list makes after a property's broken index list, E2004 left out after the errors before
    /// it on its line; TO-DO-PAS "Native Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index List", its
    /// probes); the names are declared after the type is read (W: record U: W; end E2003 'W').
    /// </summary>
    void BindField(VarDeclarationSyntax field, TypeSymbol type, Scope scope, Visibility visibility, bool classVar, List<FieldSymbol>? layout)
    {
        BindOwnAttributes(field, scope);
        var redeclared = new HashSet<IdentifierNameSyntax>();
        var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in field.Names)
        {
            if (name.Identifier.IsMissing) continue;
            if (type.Members!.Find(name.Identifier.ValueText) is not null || named.Contains(name.Identifier.ValueText))
            {
                Report(name.Identifier, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name.Identifier.ValueText));
                redeclared.Add(name);
            }
            named.Add(name.Identifier.ValueText);
        }
        // In a variant part too, which the parser skips from up to the closing parenthesis after it (ParseVarDeclaration).
        ForceTypedConstantTypeEnd(field.Type, scope, variable: true);
        var fieldType = ResolveType(field.Type, scope);
        // A class's field the platform lays out (Lowerer.ClassLayouts.cs), a record's and an object type's npas does.
        if (!classVar && type.TypeKind != TypeKind.Class) CheckViewStructPart(field.Type, fieldType, "a field of a Pascal record or object type");
        // A class's published field, a class var too, of a type that is no class or interface (a type parameter's, whatever its
        // constraint, a class reference's, a dynamic array's): E2217 for each name, at the token after its type, where dcc64
        // 37.0 has read it, the flood control leaving out a second one there (G, H: Integer), as dcc64 reports it (TO-DO-PAS
        // "Native Pascal: W1055 and E2217 for a Published Section, as dcc64", its probes).
        if (visibility == Visibility.Published && type is { TypeKind: TypeKind.Class, IsObject: false } && type.Unit?.View is null
            && fieldType.TypeKind != TypeKind.Error && TypeRelations.Root(fieldType).TypeKind is not (TypeKind.Class or TypeKind.Interface))
            foreach (var name in field.Names)
                if (!name.Identifier.IsMissing)
                    Reading(field.Type, () => Report(name.Identifier, (s, t) => BindingErrors.PublishedFieldType(s, t, name.Identifier.ValueText)));
        if (field.Initializer is not null) BindExpression(field.Initializer, scope);
        foreach (var name in field.Names)
        {
            var symbol = new FieldSymbol(name.Identifier.ValueText, field)
            {
                Container = type,
                Type = fieldType,
                IsClassVar = classVar,
                Visibility = visibility,
            };
            // Its E2004 reported before the type (above) not again.
            bool added = false;
            foreach (var diagnostic in Holding(() => added = Declare(type.Members!, symbol, name.Identifier)))
                if (!(redeclared.Contains(name) && diagnostic.Diagnostic.Id == "E2004")) Pass(diagnostic, null);
            if (added)
            {
                compilation.Reference(name, symbol);
                layout?.Add(symbol);
                NotePrivateMember(symbol, name.Identifier);
            }
        }
    }

    /// <summary>
    /// A type's private or strict private field, class var, method or property, H2219 at the end of its unit or routine where
    /// nothing uses it (ReportPrivateNeverUsed), as dcc64 37.0 hints it (TO-DO-PAS "Native Pascal: W1002 for external's index
    /// and delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It", its probes): of a class, a
    /// record, an old-style object type or a helper; not a constant or a type, nor an override, a message method, a class
    /// constructor or a class destructor.
    /// </summary>
    void NotePrivateMember(Symbol member, SyntaxToken name)
    {
        if (member.Visibility is not (Visibility.Private or Visibility.StrictPrivate) || name.IsMissing || member.Unit is not { } unit) return;
        // A helper's field (E2599), which dcc64 does not declare.
        if (member is FieldSymbol { Container: TypeSymbol { TypeKind: TypeKind.Helper } }) return;
        if (member is RoutineSymbol routine && (routine.IsOverride || routine.MessageId is not null
            || routine is { IsClassMethod: true, RoutineKind: RoutineKind.Constructor or RoutineKind.Destructor }))
            return;
        unit.PrivateNames.Add((member, name));
    }

    /// <summary>A record's variant part: its tag (of an ordinal type, E2001), its labels (BindVariantLabel), its variants' fields.</summary>
    VariantPart BindVariantPart(VariantPartSyntax part, TypeSymbol type, Scope scope)
    {
        var result = new VariantPart();
        var tagType = ResolveType(part.TagType, scope);
        bool ordinal = tagType.TypeKind != TypeKind.Error && IsOrdinalType(tagType);
        if (tagType.TypeKind != TypeKind.Error && !ordinal) Report(part.TagType, BindingErrors.OrdinalTypeRequired);
        if (part.TagName is { } tag)
        {
            var field = new FieldSymbol(tag.ValueText, part) { Container = type, Type = tagType };
            if (Declare(type.Members!, field, tag)) result.Tag = field;
        }
        var held = new HashSet<decimal>();
        foreach (var variant in part.Variants)
        {
            var fields = new RecordVariant();
            foreach (var label in variant.Labels) BindVariantLabel(label, scope, ordinal ? tagType : null, held);
            foreach (var field in variant.Fields)
            {
                ReportFieldInitializer(field);
                BindField(field, type, scope, Visibility.Public, false, fields.Fields);
            }
            if (variant.VariantPart is not null) fields.VariantPart = BindVariantPart(variant.VariantPart, type, scope);
            result.Variants.Add(fields);
        }
        return result;
    }

    /// <summary>
    /// A variant part's label, as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: A Variant Part's Tags Checked as dcc64"):
    /// a constant (E2026) of the tag's type (E2010), held among the labels of its variant part before it,
    /// <paramref name="held"/>, E2027 where it holds a value one of them holds, else E1012 where the value is outside the tag
    /// type's bounds, held all the same. An integer label beyond an integer tag type's bounds is W1012, its value cut to the
    /// type's size, signed for a 4-byte type and of the type's own sign otherwise (TagValue: a Byte's 300 is 44, a 1..5's
    /// 258 2, a Cardinal's -1 -1), so that a Cardinal's 3000000000 is E1012 without W1012; a label of another ordinal type is
    /// its ordinal, a WideChar's above #$FF for an AnsiChar narrowed (NarrowToAnsiChar), TColor(5) of a TColor and Blue of a
    /// Red..Green E1012. A range is E2029 at its '..' after its low bound's checks, as dcc64 reads no range there ("':'
    /// expected but '..' found"); dcc64's errors after it, where its reading has lost its way, are not given.
    /// A real label is E2010 for an integer tag type too, an untyped one named as dcc64 37.0 names it (ValueTypeName: 1.5
    /// 'Double', KR = 2.5 'Comp'; TO-DO-PAS "Native Pascal: An Untyped Real Constant Named Double or Comp in E2010 Outside a
    /// List"). Without <paramref name="tagType"/> (one that is no ordinal type's) a label is a constant, nothing more checked.
    /// </summary>
    void BindVariantLabel(ExpressionSyntax label, Scope scope, TypeSymbol? tagType, HashSet<decimal> held)
    {
        if (label is RangeExpressionSyntax range)
        {
            BindVariantLabel(range.Low, scope, tagType, []);
            Report(range.DotDot, (s, t) => AsterErrors.Expected(s, t, "':'", "'..'"));
            quiet++;
            BindConstantExpression(range.High, scope);
            quiet--;
            return;
        }
        var value = BindConstantExpression(label, scope);
        // A name no scope declares holds 0, as dcc64 37.0 holds it: E2027 at a label of 0 after it, at its own after one (left
        // out within 10 columns of its E2003), where dcc64's reading has got to (TO-DO-PAS "Native Pascal: An Extra Argument in
        // Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as dcc64", its probes).
        if (tagType is not null && value.Type == undeclaredType)
        {
            if (!held.Add(0)) Reading(label, () => Report(label, BindingErrors.DuplicateTagValue));
            return;
        }
        if (tagType is null || !value.IsConstant) return;
        if (!TypeRelations.AreCompatible(tagType, value.Type!) || TypeRelations.Root(value.Type!).TypeKind == TypeKind.Real)
        {
            Reading(label, () => Report(label, (s, t) => BindingErrors.IncompatibleTypes(s, t, TypeRelations.MessageName(tagType), ValueTypeName(label, value))));
            return;
        }
        var narrowed = NarrowToAnsiChar(label, tagType, value) ?? value;
        if (OrdinalOf(narrowed.Value, narrowed.Type) is not { } ordinal) return;
        if (TypeRelations.Root(tagType).TypeKind == TypeKind.Integer && IsIntegerType(value.Type))
        {
            if (tagType.Low is { } least && tagType.High is { } most && (ordinal < least || ordinal > most))
                Reading(label, () => Report(label, BindingErrors.AssignedViolatesSubrange));
            ordinal = TagValue(ordinal, tagType);
        }
        if (!held.Add(ordinal)) Reading(label, () => Report(label, BindingErrors.DuplicateTagValue));
        else if (tagType.Low is { } low && tagType.High is { } high && (ordinal < low || ordinal > high))
            Reading(label, () => Report(label, BindingErrors.ConstantViolatesSubrange));
    }

    /// <summary>
    /// An integer label's value as dcc64 37.0 holds it for a variant part's integer tag type: cut to the type's size, signed
    /// for a 4-byte type (a Cardinal's too) and of the type's own sign otherwise (BindVariantLabel).
    /// </summary>
    static decimal TagValue(decimal ordinal, TypeSymbol tagType)
    {
        var (size, signed) = Conversions.IntegerSizeAndSign(tagType);
        ulong bits = BitsOf(ordinal);
        if (size >= 8) return signed ? unchecked((long)bits) : bits;
        int width = size * 8;
        bits &= (1UL << width) - 1;
        if ((signed || size == 4) && (bits >> (width - 1)) != 0) return (long)bits - (long)(1UL << width);
        return bits;
    }

    /// <summary>
    /// Whether a case label is a constant of no string or character type by its syntax and the constants it names, which
    /// makes a string selector's case statement dcc64 37.0's E2001, its labels checked as an Integer's, rather than Native
    /// Pascal's case over strings (TO-DO-PAS "Native Pascal: A Case Statement With a String Selector"): a number, a sign
    /// before one, a constant of another type named (an enumeration's member, True, KI = 7), an operation whose left
    /// operand is one, and any range, since ranges of strings or characters are no labels of the extension (the Language
    /// Reference's section 13, item 6: 'apple'..'grape' and 'a'..'c' E2001, E2010 'Integer' and 'string' or 'Char', as
    /// dcc64 37.0 reports them; TO-DO-PAS "Native Pascal: A case Label That Is a Range of Strings Refused, as dcc64"); a
    /// string, a character, any other name and any other expression are not, so that the extension's case statements stay
    /// as they are.
    /// </summary>
    static bool OrdinalCaseLabel(ExpressionSyntax label, Scope scope) => WithoutParentheses(label) switch
    {
        RangeExpressionSyntax => true,
        LiteralExpressionSyntax literal => literal.Token.Kind is SyntaxKind.IntegerLiteralToken or SyntaxKind.RealLiteralToken,
        UnaryExpressionSyntax unary => OrdinalCaseLabel(unary.Operand, scope),
        BinaryExpressionSyntax binary => OrdinalCaseLabel(binary.Left, scope),
        IdentifierNameSyntax name => scope.Lookup(name.Identifier.ValueText) is [ConstantSymbol { Type: { } type }, ..] && !TypeRelations.IsTextual(type),
        _ => false,
    };

    /// <summary>
    /// A case label, of a case statement or a variant part: a constant, or a range of two (E2026), of the selector's type
    /// (E2010, the selector named <paramref name="selectorName"/> and the label as a value given to a type is, ValueTypeName;
    /// a real of an ordinal selector too, 'Integer' and 'Double' of case I of 1.5). Of a case statement's integer selector,
    /// an integer label beyond the selector's type is warned of (W1012) and taken cut to the type (CutToType), which the
    /// lowering compares (a Byte's 300 matches 44), each bound of a range (300..400 of a Byte twice, as 12..20 of a 1..10,
    /// where dcc64's flood control does not leave the second out, Flood), and a range whose low bound is above its high
    /// bound, cut or not, is E2011 (250..260 of a Byte),
    /// as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: W1012 for Case Labels Beyond the Selector's Type", "Native
    /// Pascal: NativeInt and NativeUInt Typed as dcc64 Types Them"; an 8-byte selector's type is Integer here,
    /// PascalCompilation.CaseSelectorType); an ordinal selector's range of
    /// characters or an enumeration's members so is E2011 too. Of a selector of an enumeration, a Boolean or a subrange of
    /// one or of a character type, a label of another type beyond a subrange's bounds is E1012 (Blue of a Red..Green,
    /// CheckRange). Of any ordinal selector, a label outside the selector's range, cut, is W1018 (TColor(5) of a TColor,
    /// after Blue's E1012; 0 of a 1..10 after its W1012), a range's low bound and, where it is not above it, its high
    /// bound; a range above its high bound's E1012 is no E2011, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal:
    /// W1018 for an Enumeration's Case Label Outside Its Selector's Range"). A Boolean selector's label that is a typecast
    /// to Boolean is checked and held with the ordinal dcc64 keeps (BooleanCastOrdinal: Boolean(5) W1018, Boolean(-1)
    /// True), and a label of a type whose bounds are within the selector's, a subrange's beyond its bounds, is W1018 without
    /// W1012 or E1012 (TSmall(50) or TTiny(50) of a TSmall, TTiny = 2..5; TVowels('5') of an 'a'..'z'), as dcc64 37.0 takes
    /// them (TO-DO-PAS "Native Pascal: W1018 for Boolean(5) as a Case Label"); the lowering matches a Boolean typecast's
    /// label by the low byte of the ordinal it keeps, Boolean(5) neither False nor True, Boolean(256) False, as dcc64's
    /// matches it (PascalCompilation.GetBooleanLabel; TO-DO-PAS "Native Pascal: A Boolean Typecast of a Constant Keeping
    /// Its Value, as dcc64").
    /// A label in error (E2010, E2003, E2026) of an
    /// ordinal selector is taken as 0: W1018 where 0 is outside the selector's range ('a' of a 1..10 after its E2010), and
    /// a range with a bound in error is no E2011 ('a'..-5 of an Integer), as dcc64 37.0 takes it (TO-DO-PAS "Native
    /// Pascal: W1018 After a Case Label's E2010"). Of a case statement's ordinal selector, a label is held among the
    /// statement's labels before it, <paramref name="held"/>, E2030 where it holds a value one of them holds
    /// (HoldCaseLabel); one in error whose 0 is within the selector's range is held unchecked, as dcc64 37.0 holds it
    /// ('a', 'b' of an Integer no E2030, 'a', 0 E2030), but a name reported undeclared, checked as a 0 (Check).
    /// </summary>
    void BindCaseLabel(ExpressionSyntax label, Scope scope, TypeSymbol? selector = null, List<(decimal Low, decimal High, CaseItemSyntax? Item)>? held = null, string? selectorName = null)
    {
        bool failed = false, erred = false;
        var selectorRoot = selector is null ? null : TypeRelations.Root(selector);
        bool ranged = selector is not null && (selectorRoot!.TypeKind is TypeKind.Enumeration or TypeKind.Boolean
            || selector.TypeKind == TypeKind.Subrange && selectorRoot.TypeKind == TypeKind.Char);
        bool ordinalSelector = selector is not null && IsOrdinalType(selector);
        // A label in error (E2010, E2003, E2026) of an ordinal selector: taken as 0, as dcc64 37.0 takes it.
        decimal? Erred()
        {
            if (!ordinalSelector) return null;
            erred = true;
            return 0;
        }
        decimal? Check(ExpressionSyntax syntax)
        {
            failed = false;
            erred = false;
            var value = BindConstantExpression(syntax, scope);
            if (selector is null) return null;
            // A name reported undeclared (Undeclared) of an ordinal selector: a 0 checked as a constant's, against the labels
            // before it and as a range's bound (case I of 0: and Foo: E2030, Foo, Bar: E2030, 5..Foo E2011), as dcc64 37.0
            // takes it (TO-DO-PAS "Native Pascal: A Second Error Beside an Undeclared Name's Uses, as dcc64", its probes).
            if (!value.IsConstant) return value.Type == undeclaredType && ordinalSelector ? 0 : Erred();
            // A string of an ordinal selector, a Char's too ('apple' or 'apple'..'z' of a Char, E2010 'Char' and 'string'), as
            // dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A case Label That Is a Range of Strings Refused, as dcc64").
            if (!TypeRelations.AreCompatible(selector, value.Type!) || ordinalSelector && TypeRelations.Root(value.Type!).TypeKind is TypeKind.Real or TypeKind.String)
            {
                var name = selectorName ?? TypeRelations.MessageName(selector);
                Reading(syntax, () => Report(syntax, (s, t) => BindingErrors.IncompatibleTypes(s, t, name, ValueTypeName(syntax, value))));
                return Erred();
            }
            // A WideChar label above #$FF of an AnsiChar selector: the AnsiChar it narrows to (#300 'I' with W1061, KC of
            // KC = #300 ','), as dcc64 37.0 matches it (NarrowToAnsiChar).
            // An AnsiChar label of #128 to #255 of a WideChar selector: the Char the ANSI code page makes of it (#128 '€'),
            // but a constant's name its byte's code, as dcc64 37.0 matches it (WidenToChar).
            var narrowed = NarrowToAnsiChar(syntax, selector, value) ?? WidenToChar(syntax, selector, value) ?? value;
            if (!IsOrdinalType(selector) || OrdinalOf(narrowed.Value) is not { } ordinal) return null;
            // A label of a type whose bounds are within the selector's (TSmall(50) or TTiny(50) of a TSmall, TTiny = 2..5) is
            // no conversion: no W1012 or E1012, its value kept, as dcc64 37.0 takes it.
            bool within = value.Type is { Low: { } typeLow, High: { } typeHigh } && selector.Low is { } selectorLow
                && selector.High is { } selectorHigh && typeLow >= selectorLow && typeHigh <= selectorHigh;
            if (selectorRoot!.TypeKind != TypeKind.Integer || !IsIntegerType(value.Type))
            {
                if (ranged && selector.TypeKind == TypeKind.Subrange && !within && !CheckRange(syntax, selector, narrowed, out _))
                    failed = true;
                // A Boolean typecast's ordinal as dcc64 37.0 keeps it, Boolean(5) 5 (BooleanCastOrdinal), which the lowering
                // matches by its low byte.
                bool boolean = selectorRoot.TypeKind == TypeKind.Boolean && !TypeRelations.IsWideBoolean(selector);
                if (!boolean || BooleanCastOrdinal(syntax) is not { } kept) return ordinal;
                compilation.RecordBooleanLabel(syntax, kept);
                return kept;
            }
            if (selector.Low is not { } low || selector.High is not { } high || ordinal >= low && ordinal <= high || within)
                return ordinal;
            Reading(syntax, () => Report(syntax, BindingErrors.AssignedViolatesSubrange));
            var cut = CutToType(value.Value!, selector);
            compilation.Record(syntax, value.Type, cut);
            return OrdinalOf(cut);
        }
        bool Beyond(decimal ordinal) => selector!.Low is { } low && selector.High is { } high && (ordinal < low || ordinal > high);
        void Outside(ExpressionSyntax syntax, decimal? ordinal)
        {
            if (ordinal is { } given && Beyond(given)) Reading(syntax, () => Report(syntax, BindingErrors.CaseLabelOutsideRange));
        }
        decimal? first, last;
        if (label is RangeExpressionSyntax range)
        {
            first = Check(range.Low);
            bool lowErred = erred;
            Outside(range.Low, first);
            last = Check(range.High);
            if (first is { } bottom && last is { } top && bottom > top)
            {
                if (!failed && !erred && !lowErred) Reading(range, () => Report(range, BindingErrors.LowBoundExceedsHighBound));
                return;
            }
            Outside(range.High, last);
            if (lowErred) erred = true;
        }
        else
        {
            first = last = Check(label);
            Outside(label, first);
        }
        if (held is null || first is not { } firstValue || last is not { } lastValue) return;
        // A label in error taken as 0 within the selector's range is held unchecked against the labels before it.
        if (erred && !Beyond(0)) held.Add((firstValue, lastValue, label.FirstAncestorOrSelf<CaseItemSyntax>()));
        else HoldCaseLabel(label, firstValue, lastValue, held);
    }

    /// <summary>
    /// The ordinal dcc64 37.0 keeps for a typecast to Boolean of an integer or a character constant, which a Boolean
    /// selector's label is checked and held with (BindCaseLabel): of 0 to 4294967295 the value as it is (Boolean(5) 5, W1018;
    /// Boolean('a') 97), a negative value's or an 8-byte integer's False or True as it is zero or not (Boolean(-1),
    /// Boolean(Int64(5)), Boolean(5000000000) True), a constant's declared so too (KB of KB = Boolean(5)); null for any
    /// other label, whose ordinal is its value's (TO-DO-PAS "Native Pascal: W1018 for Boolean(5) as a Case Label", its
    /// probes). So too for not, and, or and xor of Boolean constants one of which keeps an ordinal, and Succ and Pred of
    /// one, as dcc64 37.0 computes them (TO-DO-PAS "Native Pascal: A Boolean Typecast of a Constant in Conditions, not,
    /// and, Succ and Integer Casts, as dcc64", its probes): not 1 of 0 and 0 of others (not Boolean(5) 0); and the second's
    /// where the first's is not 0, else the first's (Boolean(5) and Boolean(2) 2, True and Boolean(5) 5, Boolean(256) and
    /// True 1); or the first's where it is not 0, else the second's (Boolean(256) or False 256, False or Boolean(5) 5); xor
    /// their bits' (Boolean(5) xor True 4); Succ and Pred one more and one less in 32 bits (Succ(Boolean(5)) 6,
    /// Succ(Boolean(4294967295)) 0, Pred(Boolean(0)) 4294967295). The ordinal is 0 to 4294967295, which KeptBoolean and
    /// KeptBooleanCast take as an Integer's 32 bits.
    /// </summary>
    decimal? BooleanCastOrdinal(ExpressionSyntax label, int depth = 0)
    {
        while (label is ParenthesizedExpressionSyntax parenthesized) label = parenthesized.Expression;
        if (depth > 16) return null;
        if (label is IdentifierNameSyntax or MemberAccessExpressionSyntax)
            return NamedSymbol(label) is ConstantSymbol { IsTyped: false, ValueSyntax: { } declared }
                ? BooleanCastOrdinal(declared, depth + 1) : null;
        if (label is UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.NotKeyword } unary)
            return KeptOperand(unary.Operand, depth) is (true, var operand) ? (operand == 0 ? 1 : 0) : null;
        if (label is BinaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.AndKeyword or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword } binary)
        {
            if (KeptOperand(binary.Left, depth) is not (var leftKept, var x) || KeptOperand(binary.Right, depth) is not (var rightKept, var y)
                || !leftKept && !rightKept)
                return null;
            return binary.OperatorToken.Kind switch
            {
                SyntaxKind.AndKeyword => x != 0 ? y : x,
                SyntaxKind.OrKeyword => x != 0 ? x : y,
                _ => (ulong)x ^ (ulong)y,
            };
        }
        if (label is not InvocationExpressionSyntax { Arguments.Arguments: [{ Expression: var argument }] } invocation) return null;
        if (NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Succ or Intrinsic.Pred } counter)
            return KeptOperand(argument, depth) is (true, var counted)
                ? unchecked((uint)(long)(counter.Intrinsic == Intrinsic.Succ ? counted + 1 : counted - 1)) : null;
        if (TypecastTo(invocation) is not { } target || TypeRelations.Root(target).TypeKind != TypeKind.Boolean
            || TypeRelations.IsWideBoolean(target))
            return null;
        if (BooleanCastOrdinal(argument, depth + 1) is { } kept) return kept;
        if (compilation.GetType(argument) is not { } type || TypeRelations.Root(type).TypeKind is not (TypeKind.Integer or TypeKind.Char)
            || OrdinalOf(compilation.GetConstantValue(argument)) is not { } ordinal)
            return null;
        return KeptBooleanOrdinal(ordinal, type);
    }

    /// <summary>
    /// An operand of not, and, or, xor, Succ or Pred that is a constant of the Boolean type (BooleanCastOrdinal): the ordinal it
    /// keeps, Kept, or its False's 0 or True's 1; null where it is no such constant.
    /// </summary>
    (bool Kept, decimal Ordinal)? KeptOperand(ExpressionSyntax operand, int depth)
    {
        if (compilation.GetType(operand) is not { } type || TypeRelations.Root(type).TypeKind != TypeKind.Boolean || TypeRelations.IsWideBoolean(type)
            || compilation.GetConstantValue(operand) is not bool truth)
            return null;
        return BooleanCastOrdinal(operand, depth + 1) is { } kept ? (true, kept) : (false, truth ? 1 : 0);
    }

    /// <summary>
    /// A Boolean constant's value as dcc64 37.0 stores it where its ordinal is kept (BooleanCastOrdinal): False or True as its
    /// low byte is 0 or not (not Boolean(256) False, Boolean(256) or False False, Boolean(5) and Boolean(2) True).
    /// </summary>
    static bool KeptTruth(decimal kept) => (BitsOf(kept) & 0xFF) != 0;

    /// <summary>
    /// A Boolean constant whose ordinal is kept (BooleanCastOrdinal: Boolean(5), not Boolean(5), Boolean(256) or False,
    /// Succ(Boolean(5))) cast to an integer, a character or an enumeration: the ordinal taken as an Integer's 32 bits, wrapped
    /// to the type (Byte(Boolean(5)) 5, Byte(Boolean(256)) 0, ShortInt(Boolean(200)) -56, Int64(Boolean(4000000000))
    /// -294967296, Cardinal(Pred(Boolean(0))) 4294967295); cast to a ByteBool, WordBool or LongBool, True where it is not 0
    /// (ByteBool(Boolean(256)) True), as dcc64 37.0 casts them (TO-DO-PAS "Native Pascal: A Boolean Typecast of a Constant in
    /// Conditions, not, and, Succ and Integer Casts, as dcc64"); null for any other typecast, FoldTypecast's.
    /// </summary>
    ExpressionInfo? KeptBooleanCast(TypeSymbol type, ExpressionSyntax syntax, ExpressionInfo argument)
    {
        var root = TypeRelations.Root(type);
        if (root.TypeKind is not (TypeKind.Integer or TypeKind.Char or TypeKind.Enumeration or TypeKind.Boolean)
            || root.TypeKind == TypeKind.Boolean && !TypeRelations.IsWideBoolean(type) || argument.Value is not bool
            || argument.Type is not { } from || TypeRelations.Root(from).TypeKind != TypeKind.Boolean || TypeRelations.IsWideBoolean(from)
            || BooleanCastOrdinal(syntax) is not { } kept)
            return null;
        if (root.TypeKind == TypeKind.Boolean) return ExpressionInfo.Constant(kept != 0, type);
        return ExpressionInfo.Constant(OrdinalValue(type, Wrap(KeptInteger(kept), type)), type);
    }

    /// <summary>A kept Boolean ordinal (BooleanCastOrdinal, 0 to 4294967295) as dcc64 37.0 compares and casts it: an Integer's 32 bits, 4294967295 -1.</summary>
    static decimal KeptInteger(decimal kept) => unchecked((int)(uint)BitsOf(kept));

    /// <summary>
    /// The ordinal dcc64 37.0 keeps for a typecast to Boolean of an integer or a character constant of a type: of 0 to
    /// 4294967295 the value as it is, a negative value's or an 8-byte integer's 0 or 1 as it is zero or not.
    /// </summary>
    static decimal KeptBooleanOrdinal(decimal ordinal, TypeSymbol type) =>
        IsWide(type) || ordinal < 0 || ordinal > uint.MaxValue ? (ordinal != 0 ? 1 : 0) : ordinal;

    /// <summary>
    /// A Boolean constant's ordinal as dcc64 37.0 orders and compares it and Ord gives it (TO-DO-PAS "Native Pascal: A Boolean
    /// Typecast of a Constant Keeping Its Value, as dcc64"): a typecast's to Boolean the ordinal it keeps (BooleanCastOrdinal:
    /// Ord(Boolean(5)) 5, Boolean(5) = True False, Boolean(256) = False False), as an Integer's 32 bits (KeptInteger:
    /// Boolean(4000000000) < False True, as dcc64 37.0 compares it), the constant itself otherwise.
    /// </summary>
    ExpressionInfo KeptBoolean(ExpressionSyntax syntax, ExpressionInfo constant) =>
        constant.Value is bool && constant.Type is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Boolean
            && !TypeRelations.IsWideBoolean(type) && BooleanCastOrdinal(syntax) is { } kept
            ? constant with { Value = IntegerValue(KeptInteger(kept)) } : constant;

    /// <summary>
    /// A case statement's label holding the values from <paramref name="low"/> to <paramref name="high"/>, among the labels
    /// before it as <paramref name="held"/> keeps them: E2030 where it meets one of them, on the line of the token after the
    /// label, where dcc64 37.0's reading is (TO-DO-PAS "Native Pascal: A Case Label's Diagnostics on the Line of the Token
    /// After It"). It is kept whole, and each label it meets keeps only its values below it, as dcc64 37.0 tells duplicates:
    /// after 1..10 and 3, 8 is none, the 3 having left 1..2 of the range; after -128..127 and 200 of a ShortInt (-56), -129
    /// (127) is none (TO-DO-PAS "Native Pascal: E2030 for Duplicate Case Labels"). The labels of one item next to each other
    /// are one range so, in any order (1, 2 and 2, 1 as 1..2; 1, 3, 2 as 1..3), not those of different items: after 1, 2: and
    /// 1:, 2 is none, after 1: 2: and 1:, 2 E2030 (TO-DO-PAS "Native Pascal: A Case Label's Diagnostics on the Line of the
    /// Token After It", its probes).
    /// </summary>
    void HoldCaseLabel(ExpressionSyntax label, decimal low, decimal high, List<(decimal Low, decimal High, CaseItemSyntax? Item)> held)
    {
        var item = label.FirstAncestorOrSelf<CaseItemSyntax>();
        bool duplicate = false;
        for (int i = held.Count - 1; i >= 0; i--)
        {
            var (bottom, top, owner) = held[i];
            if (bottom > high || top < low) continue;
            duplicate = true;
            if (bottom < low) held[i] = (bottom, low - 1, owner);
            else held.RemoveAt(i);
        }
        if (duplicate) Reading(label, () => Report(label, BindingErrors.DuplicateCaseLabel));
        for (bool joined = true; joined;)
        {
            joined = false;
            for (int i = held.Count - 1; i >= 0; i--)
            {
                var (bottom, top, owner) = held[i];
                if (owner is null || owner != item || top + 1 != low && bottom - 1 != high) continue;
                (low, high) = (Math.Min(low, bottom), Math.Max(high, top));
                held.RemoveAt(i);
                joined = true;
            }
        }
        held.Add((low, high, item));
    }

    /// <summary>
    /// A property: its parameters' and type's names looked up in the type's declaration (<paramref name="scope"/>), its
    /// reader and writer among the type's members and its ancestors', and its other specifiers' expressions (index,
    /// stored, default) in <paramref name="memberScope"/>, the members' and its ancestors' before the unit's, as a method's
    /// body sees them (stored IsFontStored of an ancestor's method).
    /// </summary>
    void BindProperty(PropertyDeclarationSyntax property, TypeSymbol type, Scope scope, Scope memberScope, Visibility visibility)
    {
        BindOwnAttributes(property, scope);
        var name = property.Identifier.ValueText;
        var symbol = new PropertySymbol(name, property) { Container = type, Visibility = visibility, IsClassProperty = property.ClassKeyword is not null };
        // An index list's property whose type the parser found missing, after the list read on from its E2029 (property
        // P[S: string[5]] read GetP;, ParseProperty): no type and no parameters, no array property (default; E2132, indexing
        // its object E2149), its accessors taken unchecked, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: A Property's
        // Index Parameter of string[N] Read On as dcc64", its probes).
        bool untyped = property.Parameters is not null && property.Type is IdentifierNameSyntax { Identifier.IsMissing: true };
        if (property.Parameters is not null)
        {
            var signature = new RoutineSymbol(name, RoutineKind.Function, property);
            BindParameters(property.Parameters, signature, scope);
            if (!untyped) symbol.Parameters.AddRange(signature.Parameters);
        }
        // A property of a class's automated section, as dcc64 37.0 refuses it (TO-DO-PAS "Native Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as dcc64", its
        // probes): a type the section does not take E2176 at the token after it (Binder.Objects.cs, AutomationType); a field as its reader or
        // writer E2096 at the token after it; neither reader nor writer E2128 (AccessorClauseExpected); a dispid an automated
        // member before it has E2180 at the token after it (TakeDispid).
        bool automated = visibility == Visibility.Automated && type is { TypeKind: TypeKind.Class, IsObject: false } && type.Unit?.View is null;
        // A dispinterface's property takes the automated section's types too (TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as dcc64").
        bool automationTypes = automated || type.TypeKind == TypeKind.Interface && type.Unit?.View is null && InDispinterface(property);
        if (untyped) symbol.Type = null;
        else if (property.Type is not null)
        {
            symbol.Type = ResolveType(property.Type, scope);
            if (automationTypes && symbol.Type is { } propertyType && !AutomationType(propertyType) && NextToken(property.Type) is { } afterType)
                Report(afterType, (s, t) => BindingErrors.AutomationIllegalType(s, t, TypeRelations.MessageName(propertyType)));
        }
        else
        {
            // A property redeclared to change its visibility, default or some of its specifiers: the ancestor's, its
            // parameters, reader, writer and index kept where it gives none anew (TCustomForm's property ClientHeight write
            // SetClientHeight stored IsClientSizeStored reads as TControl's; TO-DO-PAS "Native Pascal: Delphi's Windows
            // Units' Assignments, Pointers and Lookups").
            var inherited = type.BaseType is null ? null : FindMember(type.BaseType, name);
            if (inherited?[0] is PropertySymbol original)
            {
                // A use of an ancestor's private property, as dcc64 37.0 counts it (H2219, ReportPrivateNeverUsed).
                compilation.UsePrivateMember(original);
                symbol.Type = original.Type;
                if (property.Parameters is null) symbol.Parameters.AddRange(original.Parameters);
                symbol.Reader = original.Reader;
                symbol.Writer = original.Writer;
                symbol.IndexSpecifier = original.IndexSpecifier;
                symbol.IsDefault = original.IsDefault;
                // Its visibility raised, never lowered (TCustomForm's Width redeclared in its protected section stays public).
                if (original.Visibility > symbol.Visibility) symbol.Visibility = original.Visibility;
            }
            else Report(property.Identifier, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, name));
        }
        CheckPublishedProperty(symbol, type, property.Type is not null ? After(property.Type) : After(property.Identifier), property.Identifier);
        bool indexed = property.Specifiers.Any(specifier => specifier.Keyword.Text.Equals("index", StringComparison.OrdinalIgnoreCase));
        foreach (var specifier in property.Specifiers)
        {
            var keyword = specifier.Keyword.Text.ToLowerInvariant();
            foreach (var value in specifier.Values)
            {
                if (keyword is "read" or "write" && AccessorName(value) is { } accessor)
                {
                    // A name that is no field or method of the type or an ancestor (one undeclared, a global, a member
                    // declared after the property, another property, a constant, a type, a constructor): E2168, the
                    // property without that accessor, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2168 for a
                    // Property Accessor That Is No Member", its probes; NamesAccessor), where dcc64 has read it, the
                    // token after it.
                    var found = FindMember(type, accessor.Identifier.ValueText)?.FindAll(IsAccessor);
                    var path = AccessorPath(accessor, found);
                    int? dotAt = type.Unit?.View is null ? DotEndingProperty(path, accessor) : null;
                    if (found is not { Count: > 0 }) Reading(After(accessor), () => Report(accessor, BindingErrors.FieldOrMethodExpected));
                    else
                    {
                        // Among overloads, the method of the property's type: its value parameter's, or its result's
                        // (TStream.Size written by SetSize(Int64), not SetSize(Longint)), as Delphi chooses; the one
                        // whose shape fits where one does (CheckAccessor).
                        bool write = keyword == "write";
                        var chosen = found.FirstOrDefault(member => member is RoutineSymbol routine
                            && TypeRelations.SameType(write ? routine.Parameters.LastOrDefault()?.Type : routine.ReturnType, symbol.Type)) ?? found[0];
                        if (symbol.Type is not null && type.Unit?.View is null && CheckAccessor(symbol, path, accessor, found, write, indexed, dotAt) is { } fitting)
                            chosen = fitting;
                        compilation.Reference(accessor, chosen);
                        WarnHints(null, chosen, accessor.Identifier);
                        if (keyword == "read") symbol.Reader = chosen;
                        else symbol.Writer = chosen;
                        if (automated && chosen is FieldSymbol && NextToken(path) is { } afterField) Report(afterField, BindingErrors.MethodIdentifierExpected);
                    }
                    // The token dcc64 takes for the property's semicolon: its E2029 after the accessor's errors there.
                    if (dotAt is { } dot && accessor.Source is { } dotSource)
                        Report(AsterErrors.Expected(dotSource, new TextSpan(dot, 1), "';'", $"'{dotSource.Text[dot]}'"));
                }
                // An index and a dispid an integer constant, a default one the property's type takes (Binder.Objects.cs).
                else if (keyword is "index" or "dispid")
                {
                    var bound = BindVirtualIndex(value, memberScope, enumerations: keyword == "index");
                    if (keyword == "index") symbol.IndexSpecifier = value;
                    if (keyword == "dispid" && bound is { IsConstant: true } && OrdinalOf(bound.Value) is { } dispidValue) dispidValues[value] = (long)dispidValue;
                }
                else if (keyword == "default") BindPropertyDefault(value, symbol.Type, memberScope);
                else BindExpression(value, memberScope);
            }
        }
        if (automated && property.Type is not null) CheckAutomatedProperty(property, symbol, type);
        // default; of a property that is no array property: E2132 at default, not the type's default property, as dcc64 37.0
        // reports it (TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On as dcc64", its probes).
        foreach (var directive in property.Directives)
            if (directive.Keyword.Text.Equals("default", StringComparison.OrdinalIgnoreCase))
            {
                if (symbol.Parameters.Count > 0) symbol.IsDefault = true;
                else Report(directive.Keyword, BindingErrors.DefaultPropertyNotArray);
            }
        if (Declare(type.Members!, symbol, property.Identifier))
        {
            compilation.Reference(property, symbol);
            NotePrivateMember(symbol, property.Identifier);
        }
    }

    /// <summary>
    /// A class's published property, a redeclared one too, of a type dcc64 37.0 does not publish, at the token after its type
    /// (or its name, redeclared), where dcc64 has read it, before its accessors' errors (TO-DO-PAS "Native Pascal: W1055 and
    /// E2217 for a Published Section, as dcc64", its probes): one with parameters E2188 'ARRAY', of a pointer (PChar and a
    /// typed one too) E2188 'POINTER', of a static array 'ARRAY', of a procedural type neither of object nor reference to
    /// 'PROCEDURE'; of a set of more than 4 bytes E2187; of Real48 E2186; a class property E2545, after those. A record, a
    /// dynamic array, a Variant, an Int64, a class reference, a short string, Comp and Currency are published.
    /// </summary>
    void CheckPublishedProperty(PropertySymbol symbol, TypeSymbol type, ReadingPosition after, SyntaxToken name)
    {
        if (symbol.Visibility != Visibility.Published || type is not { TypeKind: TypeKind.Class, IsObject: false } || type.Unit?.View is not null
            || symbol.Type is not { } propertyType || propertyType.TypeKind == TypeKind.Error || name.IsMissing)
            return;
        var root = TypeRelations.Root(propertyType);
        var text = name.ValueText;
        Func<SourceText, TextSpan, AsterDiagnostic>? make = null;
        if (symbol.Parameters.Count > 0 || root.TypeKind == TypeKind.Array) make = (s, t) => BindingErrors.PublishedPropertyKind(s, t, text, "ARRAY");
        else if (root.TypeKind == TypeKind.Pointer) make = (s, t) => BindingErrors.PublishedPropertyKind(s, t, text, "POINTER");
        else if (root is { TypeKind: TypeKind.Procedural, IsMethodPointer: false, IsReference: false })
            make = (s, t) => BindingErrors.PublishedPropertyKind(s, t, text, "PROCEDURE");
        else if (root.TypeKind == TypeKind.Set && root.Size is { } size && size > 4) make = (s, t) => BindingErrors.PublishedSetSize(s, t, text);
        else if (IsSystemType(root, "Real48")) make = (s, t) => BindingErrors.PublishedRealProperty(s, t, text);
        else if (symbol.IsClassProperty) make = (s, t) => BindingErrors.PublishedClassProperty(s, t, text);
        if (make is not null) Reading(after, () => Report(name, make));
    }

    /// <summary>
    /// A property of a class's automated section without its reader and writer, as dcc64 37.0 refuses it (TO-DO-PAS "Native
    /// Pascal: An Automated Section's Errors, and a dispid Read as a Field's Name, as dcc64", its probes): E2128 at the first
    /// specifier after its index, "READ or WRITE clause expected", or at its semicolon, "INDEX, READ or WRITE" where no index
    /// is given, and then at the token after the semicolon again; or its dispid (TakeDispid), E2180 at the token after the
    /// dispid's value where an automated member before it has it.
    /// </summary>
    void CheckAutomatedProperty(PropertyDeclarationSyntax property, PropertySymbol symbol, TypeSymbol type)
    {
        bool Is(DirectiveSpecifierSyntax specifier, SyntaxKind kind) => specifier.Keyword.Is(kind);
        if (!property.Specifiers.Any(specifier => Is(specifier, SyntaxKind.ReadKeyword) || Is(specifier, SyntaxKind.WriteKeyword)))
        {
            bool index = property.Specifiers.Any(specifier => Is(specifier, SyntaxKind.IndexKeyword));
            if (property.Specifiers.FirstOrDefault(specifier => !Is(specifier, SyntaxKind.IndexKeyword)) is { } other)
                Report(other.Keyword, (s, t) => BindingErrors.AccessorClauseExpected(s, t, false, DescribeToken(other.Keyword)));
            else if (property.Semicolon is { IsMissing: false } semicolon)
            {
                Report(semicolon, (s, t) => BindingErrors.AccessorClauseExpected(s, t, !index, "';'"));
                var next = property.Directives.Count > 0 ? property.Directives[0].FirstToken() : NextToken(property);
                if (next is { IsMissing: false } wanted)
                    Report(wanted, (s, t) => BindingErrors.AccessorClauseExpected(s, t, !index && wanted.Kind != SyntaxKind.IdentifierToken, DescribeToken(wanted)));
            }
            return;
        }
        // Named by its reader or else its writer that is a method, with the type that declares it ('TBase.GetI'); one of
        // fields alone (E2096) takes no dispid.
        if ((symbol.Reader as RoutineSymbol ?? symbol.Writer as RoutineSymbol) is not { Container: TypeSymbol declaring } accessor) return;
        var dispid = property.Specifiers.FirstOrDefault(specifier => Is(specifier, SyntaxKind.DispIdKeyword))?.Values.FirstOrDefault();
        long? given = dispid is not null && dispidValues.TryGetValue(dispid, out var value) ? value : null;
        TakeDispid(type, declaring.Name + "." + accessor.Name, given, (id, user) =>
        {
            if (dispid is not null && NextToken(dispid) is { } after) Report(after, (s, t) => BindingErrors.DispidUsed(s, t, id, user));
        });
    }

    /// <summary>Whether a member can be a property's reader or writer: a field, or a method that is no constructor or destructor.</summary>
    static bool IsAccessor(Symbol member) => member is FieldSymbol || member is RoutineSymbol { RoutineKind: not (RoutineKind.Constructor or RoutineKind.Destructor) };

    /// <summary>
    /// The name a property's reader or writer starts with, under the member accesses, indexes, calls and dereferences after
    /// it (read FR.X, read CArr[0], read GetR(1), read CP^); null for another expression.
    /// </summary>
    static IdentifierNameSyntax? AccessorName(ExpressionSyntax value)
    {
        while (true)
            switch (value)
            {
                case IdentifierNameSyntax name: return name;
                case MemberAccessExpressionSyntax access: value = access.Expression; break;
                case IndexExpressionSyntax index: value = index.Expression; break;
                case InvocationExpressionSyntax call: value = call.Expression; break;
                case DereferenceExpressionSyntax dereference: value = dereference.Expression; break;
                default: return null;
            }
    }

    /// <summary>
    /// What dcc64 37.0 reads as a property's accessor (TO-DO-PAS "Native Pascal: The Parser Out of Step After E2356 and E2008
    /// in a Property's Reader, as dcc64", "Native Pascal: A Property Accessor's Dot in a Used Unit and After a class var
    /// Accessor, as dcc64", their probes): after an instance field the fields named and the elements indexed (read FR.X,
    /// read FArr[0]), any other name (a class var, a method, a name of no member) alone.
    /// </summary>
    static ExpressionSyntax AccessorPath(IdentifierNameSyntax accessor, List<Symbol>? found)
    {
        ExpressionSyntax path = accessor;
        if (found is [FieldSymbol { IsClassVar: false }, ..])
            while (path.Parent is MemberAccessExpressionSyntax access && access.Expression == path || path.Parent is IndexExpressionSyntax index && index.Expression == path)
                path = (ExpressionSyntax)path.Parent;
        return path;
    }

    /// <summary>
    /// Where the token is that dcc64 37.0 takes for a property's semicolon after its accessor (<paramref name="path"/>,
    /// AccessorPath), as its probes show (TO-DO-PAS "Native Pascal: The Parser Out of Step After E2356 and E2008 in a
    /// Property's Reader, as dcc64", "Native Pascal: A Property Accessor's Dot in a Used Unit and After a class var Accessor,
    /// as dcc64"): a dot, a bracket, a parenthesis or a caret after it (read CV.X, read CArr[0], read GetR(1), read FP^);
    /// dcc64 ends the property there and reads what follows as the next member, X a field's name. The binder forces that end (PascalCompilation.ForceError with no expectation of the
    /// parser's, which the second parse of the source, the main source's or a used unit's, takes in ParseProperty) and finds
    /// the token there after the accessor (WasForced). Null where no such token is.
    /// </summary>
    int? DotEndingProperty(ExpressionSyntax path, IdentifierNameSyntax accessor)
    {
        if (accessor.Source is not { } source) return null;
        SyntaxToken? ending = path.Parent switch
        {
            MemberAccessExpressionSyntax access when access.Expression == path => access.Dot,
            IndexExpressionSyntax index when index.Expression == path => index.OpenBracket,
            InvocationExpressionSyntax call when call.Expression == path => call.Arguments.OpenParen,
            DereferenceExpressionSyntax dereference when dereference.Expression == path => dereference.Caret,
            _ => null,
        };
        if (ending is { IsMissing: false })
        {
            compilation.ForceError(ending, "");
            return ending.Position;
        }
        int after = PositionAfter(path);
        return compilation.WasForced(source, after) ? after : null;
    }

    /// <summary>
    /// A property's reader or writer found among its type's members (<paramref name="found"/>; E2168 otherwise), checked as
    /// dcc64 37.0 checks it, its probes show (TO-DO-PAS "Native Pascal: E2008, E2356, E2355 and E2467 for Property Accessors
    /// of the Wrong Shape"), the accessor kept whatever is reported: a class property's a class var or a static class method
    /// (E2355 at it), an instance property's no class var nor static class method (E2356 at it), its checks going on after
    /// these as dcc64's do (TO-DO-PAS "Native Pascal: The Parser Out of Step After E2356 and E2008 in a Property's Reader,
    /// as dcc64", its probes); a class var's field named or element indexed (read CV.X, read CArr[0]) E2459 at the dot or
    /// the bracket (<paramref name="dotAt"/>, the token that ends the property; DotEndingProperty), nothing more checked; a
    /// member named after a field (read FR.X) a field of a record or an old-style object (E2467 at its name, E2003 for one
    /// undeclared, E2562 for one that is no field), an element indexed an array's (read FArr[0]; "Native Pascal: A Property
    /// Accessor's Dot in a Used Unit and After a class var Accessor, as dcc64"); a field of the property's type (E2010 naming
    /// both, E2008 where dcc64 names both alike: a string[20] field of a ShortString property), not an array property's (E2008); a method of the array property's parameters, their modifiers the same,
    /// an Integer after them where an index is given, and a writer's value parameter of the property's type by value or
    /// const (E2282 for var or out), a reader a function of the property's type (E2008), each type identical
    /// (SamePropertyType: an array of Integer field or result of a TArray&lt;Integer&gt; property too); of overloads the
    /// first that fits, E2250 at their name where none does. E2008, E2010 and E2282 at the token after the accessor, where
    /// dcc64 has read it, from where its flood control counts: the token after its value, the dot for a name dcc64 reads
    /// alone. The overload that fits, or null (TO-DO-PAS "Native Pascal: A TArray&lt;Integer&gt; Property Reading an array
    /// of Integer Field, and a ShortString Property Reading a string[20] Field, as dcc64", its probes).
    /// </summary>
    RoutineSymbol? CheckAccessor(PropertySymbol property, ExpressionSyntax value, IdentifierNameSyntax accessor, List<Symbol> found, bool write, bool indexed,
        int? dotAt)
    {
        var leftmost = found[0];
        bool classMember = leftmost is FieldSymbol { IsClassVar: true } || leftmost is RoutineSymbol { IsClassMethod: true, IsStatic: true };
        if (property.IsClassProperty != classMember)
            Report(accessor, property.IsClassProperty ? BindingErrors.ClassPropertyAccessor : BindingErrors.InstancePropertyAccessor);
        var after = dotAt is { } dot ? new ReadingPosition(accessor.Source!, dot) : After(value);
        if (leftmost is FieldSymbol field)
        {
            if (dotAt is { } selector && accessor.Source!.Text[selector] is '.' or '[')
            {
                Report(BindingErrors.ClassAccessorFieldSelector(accessor.Source!, new TextSpan(selector, 1)));
                return null;
            }
            var fieldType = field.Type;
            var steps = new List<ExpressionSyntax>();
            for (var path = value; path is MemberAccessExpressionSyntax or IndexExpressionSyntax;)
            {
                steps.Insert(0, path);
                path = path is MemberAccessExpressionSyntax member ? member.Expression : ((IndexExpressionSyntax)path).Expression;
            }
            foreach (var step in steps)
            {
                if (step is IndexExpressionSyntax element)
                {
                    // An element of a static array, each index another dimension's.
                    foreach (var _ in element.Indexes)
                    {
                        if (fieldType is null || TypeRelations.Root(fieldType) is not { TypeKind: TypeKind.Array } array) return null;
                        fieldType = array.ElementType;
                    }
                    continue;
                }
                var name = ((MemberAccessExpressionSyntax)step).Name;
                if (fieldType is null || TypeRelations.Root(fieldType) is not { } root || root.TypeKind == TypeKind.Error || name is not IdentifierNameSyntax identifier)
                    return null;
                if (root.TypeKind != TypeKind.Record && !root.IsObject)
                {
                    Report(name, BindingErrors.RecordOrObjectTypeRequired);
                    return null;
                }
                var text = identifier.Identifier.ValueText;
                switch (root.Members?.Find(text)?[0])
                {
                    case null:
                        Report(name, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, text));
                        return null;
                    case FieldSymbol next:
                        fieldType = next.Type;
                        break;
                    default:
                        Report(name, BindingErrors.FieldIdentifierRequired);
                        return null;
                }
            }
            if (property.Parameters.Count > 0) Reading(after, () => Report(value, BindingErrors.IncompatibleTypesPlain));
            else if (fieldType is not null && property.Type is { } propertyType && !SamePropertyType(propertyType, fieldType))
            {
                var (propertyName, fieldName) = (TypeRelations.MessageName(propertyType), TypeRelations.MessageName(fieldType));
                Reading(after, () => Report(value, (s, t) => propertyName == fieldName ? BindingErrors.IncompatibleTypesPlain(s, t)
                    : BindingErrors.IncompatibleTypes(s, t, propertyName, fieldName)));
            }
            return null;
        }
        var methods = found.OfType<RoutineSymbol>().ToList();
        if (methods.Find(method => AccessorFits(property, method, write, indexed) != false) is { } fits)
        {
            if (AccessorFits(property, fits, write, indexed) is null) Reading(after, () => Report(value, BindingErrors.PropertySetterVarParameter));
            return fits;
        }
        if (methods.Count > 1) Report(accessor, (s, t) => BindingErrors.NoOverload(s, t, accessor.Identifier.ValueText));
        else Reading(after, () => Report(value, BindingErrors.IncompatibleTypesPlain));
        return null;
    }

    /// <summary>
    /// Whether a method fits a property as its reader or writer (CheckAccessor): its parameters the array property's, the
    /// same types and modifiers, then an Integer where an index is given, then a writer's value of the property's type, a
    /// reader's result that type; null where it fits but for a writer's value parameter that is var or out (E2282).
    /// </summary>
    bool? AccessorFits(PropertySymbol property, RoutineSymbol method, bool write, bool indexed)
    {
        int count = property.Parameters.Count + (indexed ? 1 : 0);
        if (method.RoutineKind != (write ? RoutineKind.Procedure : RoutineKind.Function) || method.Parameters.Count != count + (write ? 1 : 0)) return false;
        // A parameter of the property's without its type (E2067) takes any.
        for (int i = 0; i < property.Parameters.Count; i++)
            if (method.Parameters[i].Modifier != property.Parameters[i].Modifier
                || property.Parameters[i].Type is { } type && !TypeRelations.SameOverloadType(method.Parameters[i].Type, type))
                return false;
        if (indexed && (method.Parameters[count - 1] is not { Modifier: ParameterModifier.Value or ParameterModifier.Const } index
            || !TypeRelations.SameOverloadType(index.Type, Types.Integer)))
            return false;
        if (!write) return SamePropertyType(method.ReturnType, property.Type);
        var given = method.Parameters[count];
        if (!SamePropertyType(given.Type, property.Type)) return false;
        return given.Modifier is ParameterModifier.Var or ParameterModifier.Out ? null : true;
    }

    /// <summary>
    /// Whether a field's type, a reader's result or a writer's value is a property's type as dcc64 37.0 takes it: identical
    /// (TypeRelations.SameOverloadType), or two dynamic arrays it takes as one (TypeRelations.SameDynamicArray: an array of
    /// Integer and a TArray&lt;Integer&gt;, a generic type's TMy&lt;Integer&gt;, an array of NativeInt and a TArray&lt;Int64&gt;),
    /// as its probes show (TO-DO-PAS "Native Pascal: A TArray&lt;Integer&gt; Property Reading an array of Integer Field, and
    /// a ShortString Property Reading a string[20] Field, as dcc64").
    /// </summary>
    static bool SamePropertyType(TypeSymbol? given, TypeSymbol? property) =>
        TypeRelations.SameOverloadType(given, property) || given is not null && property is not null && TypeRelations.SameDynamicArray(given, property);

    /// <summary>
    /// Whether a property's declaration names a reader or a writer, found or not: one whose accessor is refused (E2168) has
    /// none, and is E2130 read or E2129 written, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2168 for a Property
    /// Accessor That Is No Member", its probes: of read Missing, I := C.P E2130 and C.P := 1 E2129).
    /// </summary>
    static bool NamesAccessor(PropertySymbol property) =>
        property.Declaration is PropertyDeclarationSyntax declaration
        && declaration.Specifiers.Any(specifier => specifier.Keyword.Text.Equals("read", StringComparison.OrdinalIgnoreCase)
            || specifier.Keyword.Text.Equals("write", StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether a class is declared in the {$M+} state ({$TYPEINFO ON}), or given it by a published section (W1055, TypeInfoAdded), or descends from one that is.</summary>
    static bool HasTypeInfoState(TypeSymbol type)
    {
        TypeSymbol? current = type;
        for (int guard = 0; guard < 256 && current is not null; guard++)
        {
            if (current.Settings?.IsOn('M') == true || current.TypeInfoAdded) return true;
            if (current.PartDefinitions.Exists(d => d.Type is ClassTypeSyntax s && s.Keyword.Settings.IsOn('M'))) return true;
            current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null;
        }
        return false;
    }

    /// <summary>A class's name as W1055 gives it: within the types it is nested in ('TOuter.TInner'), a generic one's by its type parameters' count ('TG`1'), without its unit's.</summary>
    static string TypeInfoAddedName(TypeSymbol type)
    {
        var name = type.TypeParameters.Count > 0 ? type.Name + "`" + type.TypeParameters.Count : type.Name;
        return type.Container is TypeSymbol outer ? TypeInfoAddedName(outer) + "." + name : name;
    }

    // ----- Routines -----

    /// <summary>
    /// E2025 for a procedure's, a constructor's, a destructor's or a procedural type's procedure: heading with a result type
    /// (procedure P: Integer;), where dcc64 37.0 has read the type, at the token after it, after the type's own errors (E2003
    /// for an undeclared one, which leaves it out): the result kept, so that Result is the procedure's and an implementation
    /// is compared with it as a function's (procedure TC.N(X: Integer); of procedure N(X: Integer): string; E2037), as its
    /// probes show (TO-DO-PAS "Native Pascal: E2025 for a Procedure's Result Type, as dcc64").
    /// </summary>
    void ReportProcedureResult(TypeSyntax returnType) =>
        Reading(After(returnType), () => Report(returnType, BindingErrors.ProcedureCannotHaveResult));

    /// <summary>A routine's symbol from its heading and directives; its parameters' and result's types bound in <paramref name="scope"/>.</summary>
    RoutineSymbol CreateRoutine(RoutineDeclarationSyntax declaration, Scope scope, Symbol container, string name)
    {
        var heading = declaration.Heading;
        var kind = heading.Keyword.Kind switch
        {
            SyntaxKind.FunctionKeyword => RoutineKind.Function,
            SyntaxKind.ConstructorKeyword => RoutineKind.Constructor,
            SyntaxKind.DestructorKeyword => RoutineKind.Destructor,
            SyntaxKind.ProcedureKeyword => RoutineKind.Procedure,
            _ => RoutineKind.Operator,
        };
        // A record's Initialize or Finalize without parameters is a method of the record, its Self the record initialized or
        // finalized, without the directive overload (SelfManagementOperator).
        bool selfOperator = SelfManagementOperator(kind, container, name, heading);
        var routine = new RoutineSymbol(name, kind, declaration)
        {
            Container = container,
            IsClassMethod = (heading.ClassKeyword is not null || kind == RoutineKind.Operator) && !selfOperator,
            // Class operators overload one another without the directive, as Delphi's do (Implicit to and from a record), but
            // Initialize and Finalize (SelfManagementOperator).
            IsOverload = kind == RoutineKind.Operator && !IsInitializeOrFinalize(kind, container, name),
            IsPartial = heading.PartialKeyword is not null,
        };
        var parameterScope = scope;
        if (heading.TypeParameters is not null)
        {
            var table = new SymbolTable();
            parameterScope = new Scope(table, scope, routine);
            // A method's implementation names no constraint: E2029 at each one's colon, as dcc64 37.0's parser refuses it, the
            // constraint not read; its type parameters take its declaration's (TakeConstraints).
            bool implementation = heading.Name is QualifiedNameSyntax;
            if (implementation)
                foreach (var parameter in heading.TypeParameters.Parameters)
                    if (parameter.Colon is { } colon) Report(colon, (s, t) => AsterErrors.Expected(s, t, "',', ';' or '>'", "':'"));
            BindTypeParameters(heading.TypeParameters, table, routine.TypeParameters, parameterScope, routine, !implementation);
        }
        // A method of a class's automated section (Binder.Objects.cs, CheckAutomatedMethod): a constructor or a destructor
        // E2177 at the token after its name, before its parameters' errors; the types it does not take there.
        bool automated = container is TypeSymbol { TypeKind: TypeKind.Class, IsObject: false } automatedOwner && automatedOwner.Unit?.View is null
            && InAutomatedSection(declaration, automatedOwner);
        if (automated && kind is RoutineKind.Constructor or RoutineKind.Destructor && NextToken(heading.Name) is { } afterName)
            Report(afterName, BindingErrors.AutomatedConstructor);
        inHeading++;
        BindParameters(heading.Parameters, routine, parameterScope);
        if (heading.ReturnType is not null)
        {
            routine.ReturnType = ResolveResultType(heading.ReturnType, parameterScope);
            // A record's Initialize, Finalize or Assign operator is a procedure to dcc64 37.0, E2025 at its declaration and its
            // implementation (CheckManagementOperator).
            if (kind is RoutineKind.Procedure or RoutineKind.Constructor or RoutineKind.Destructor || IsManagementOperator(kind, container, name))
                ReportProcedureResult(heading.ReturnType);
        }
        inHeading--;
        // A dispinterface's method takes the automated section's types (TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as dcc64", its probes).
        if (automated || container is TypeSymbol { TypeKind: TypeKind.Interface } dispinterface && dispinterface.Unit?.View is null && InDispinterface(declaration))
            CheckAutomationTypes(heading, routine);
        // A method of an object type, a class, a record or a helper has the directives dcc64 37.0 takes there, those before one
        // it reads as a field's name (Binder.Objects.cs).
        int directiveCount = container is TypeSymbol owner ? TakenMethodDirectives(declaration, owner) : declaration.Directives.Count;
        for (int i = 0; i < directiveCount; i++)
        {
            var directive = declaration.Directives[i];
            // A record's class operator's virtual, dynamic or override, which dcc64 37.0 refuses (E1030) and leaves out.
            if (container is TypeSymbol operatorOwner && RecordOperatorVirtual(declaration, directive.Keyword, operatorOwner)) continue;
            switch (directive.Keyword.Text.ToLowerInvariant())
            {
                case "overload": routine.IsOverload = true; break;
                case "forward": routine.IsForward = true; break;
                case "external":
                    routine.IsExternal = true;
                    // The library and the name, string constants (TO-DO-PAS "Native Pascal: External Routines of Other Libraries").
                    // index and delayed are W1002 at their word, a platform's symbol 'INDEX' or 'DELAYED', and index's value an
                    // integer constant of 32 bits at most, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: W1002 for
                    // external's index and delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It").
                    if (directive.Argument is not null) BindExpression(directive.Argument, parameterScope);
                    foreach (var specifier in directive.Specifiers)
                    {
                        bool index = specifier.Keyword.Is(SyntaxKind.IndexKeyword);
                        if (index || specifier.Keyword.Is(SyntaxKind.DelayedKeyword))
                            Report(specifier.Keyword, (s, t) => BindingErrors.SymbolHint(s, t, HintKinds.Platform, index ? "INDEX" : "DELAYED", null, unit: false));
                        foreach (var value in specifier.Values)
                            if (index) BindVirtualIndex(value, parameterScope);
                            else BindExpression(value, parameterScope);
                    }
                    break;
                case "abstract": routine.IsAbstract = true; break;
                case "virtual" or "dynamic":
                    routine.IsVirtual = true;
                    // An object type's virtual 5 (Binder.Objects.cs).
                    if (directive.Argument is not null) BindVirtualIndex(directive.Argument, parameterScope);
                    break;
                case "override": routine.IsOverride = true; break;
                case "final": routine.IsFinal = true; break;
                case "static": routine.IsStatic = true; break;
                // A method's dispid, an integer constant as an object type's virtual index, its number an automated method's
                // (Binder.Objects.cs, TakeDispid).
                case "dispid" when directive.Argument is not null:
                    if (BindVirtualIndex(directive.Argument, parameterScope) is { IsConstant: true } dispid && OrdinalOf(dispid.Value) is { } dispidValue)
                        dispidValues[directive] = (long)dispidValue;
                    break;
                case "message" when directive.Argument is not null:
                    // A message method's message, an integer constant as an object type's virtual index (TO-DO-PAS "Native Pascal:
                    // Message Methods and TObject.Dispatch"). An object type's message method is virtual, no handler of a message,
                    // its second constant one as its first, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: An Object Message
                    // Method's Second Constant").
                    var messageId = BindVirtualIndex(directive.Argument, parameterScope);
                    if (container is TypeSymbol { IsObject: true })
                    {
                        routine.IsVirtual = true;
                        if (directive.SecondArgument is not null) BindVirtualIndex(directive.SecondArgument, parameterScope);
                    }
                    else routine.MessageId = OrdinalOf(messageId.Value) is { } message ? (long)message : null;
                    break;
                default:
                    if (directive.Argument is not null) BindExpression(directive.Argument, parameterScope);
                    break;
            }
        }
        // An override of an overloaded method is overloaded too, as in Delphi: a class overrides both of TStream's SetSize
        // without the directive, and its override of one Read leaves TStream's others in reach (FindMember).
        if (routine.IsOverride && !routine.IsOverload && container is TypeSymbol { TypeKind: TypeKind.Class, BaseType: { } ancestor }
            && (FindMember(ancestor, name) ?? []).Any(member => member is RoutineSymbol { IsOverload: true } overloaded && TypeRelations.SameSignature(overloaded, routine)))
            routine.IsOverload = true;
        // An override of a message method, which is not virtual: a message method of the same message, called by name as
        // the static method it is, as Delphi's (TO-DO-PAS "Native Pascal: Message Methods and TObject.Dispatch").
        if (routine.IsOverride && container is TypeSymbol { TypeKind: TypeKind.Class, BaseType: { } messageAncestor }
            && (FindMember(messageAncestor, name) ?? []).OfType<RoutineSymbol>().FirstOrDefault(member => member.MessageId is not null && !member.IsVirtual && !member.IsOverride) is { } handler)
        {
            routine.IsOverride = false;
            routine.MessageId ??= handler.MessageId;
        }
        return routine;
    }

    void BindParameters(ParameterListSyntax? list, RoutineSymbol routine, Scope scope)
    {
        if (list is null) return;
        foreach (var parameter in list.Parameters)
        {
            var modifier = parameter.Modifier?.Kind switch
            {
                SyntaxKind.VarKeyword => ParameterModifier.Var,
                SyntaxKind.ConstKeyword => parameter.ModifierAttributes.Count > 0 ? ParameterModifier.ConstRef : ParameterModifier.Const,
                SyntaxKind.OutKeyword => ParameterModifier.Out,
                _ => parameter.Modifier is { } token && token.Text.Equals("out", StringComparison.OrdinalIgnoreCase)
                    ? ParameterModifier.Out : ParameterModifier.Value,
            };
            var type = parameter.Type is null ? null : ResolveType(parameter.Type, scope, parameter: true);
            // A var parameter declared ShortString (or a name of it) under {$P+}, Delphi's default, is an open string, as dcc64 37.0
            // takes it (TO-DO-PAS "Native Pascal: A var ShortString Parameter as an Open String"): System's OpenString, which
            // takes any short string variable; not string under {$H-}, nor out, const or a value one, nor string[255].
            if (modifier == ParameterModifier.Var && type is not null && parameter.Type is not StringTypeSyntax && type == SystemType("ShortString")
                && parameter.Type!.FirstToken()?.Settings.IsOn('P') == true && SystemType("OpenString") is { IsOpenString: true } openString)
                type = openString;
            // A value parameter of a file type (F: Text, F, G: file, a property's index too): E2002 at its type, once for its names,
            // its default value left unchecked, and a var parameter then, as dcc64 37.0 takes it (E2197 for a constant given it,
            // E2033 for a variable of another type; TO-DO-PAS "Native Pascal: E2002 and E2024 for a File Value Parameter and a
            // File Result"); not an open array's of files, a record's holding one or a type parameter's.
            if (modifier == ParameterModifier.Value && type is not null && TypeRelations.Root(type).TypeKind == TypeKind.File)
            {
                Report(parameter.Type!, BindingErrors.FileTypeNotAllowed);
                modifier = ParameterModifier.Var;
            }
            // A default value of one name only: given to several (A, B: Integer = 0), E2237 at the last, before E2239, as dcc64
            // 37.0 reports it (TO-DO-PAS "Native Pascal: E2237 for Several Names With One Default"); not to value parameters
            // without a type, whose E2067 dcc64 reports there first, leaving E2237 out by its rule for errors close together
            // (TO-DO-PAS "Native Pascal: E2067 for a Value Parameter Without a Type").
            else if (parameter.Default is not null && parameter.Names.Count > 1 && (parameter.Type is not null || parameter.Modifier is not null))
            {
                var last = parameter.Names[parameter.Names.Count - 1];
                Report(last, (s, t) => BindingErrors.DefaultForSeveral(s, t, last.Identifier.ValueText));
            }
            // A default value only of a parameter Delphi passes as a value: not of a var, out or [Ref] one (E2239, as dcc64 37.0).
            else if (parameter.Default is not null && parameter.Names.Count > 0
                && (modifier is ParameterModifier.Var or ParameterModifier.Out || DeclaresRef(parameter.Attributes) || DeclaresRef(parameter.ModifierAttributes)))
            {
                var first = parameter.Names[0];
                Report(first, (s, t) => BindingErrors.DefaultByReference(s, t, first.Identifier.ValueText));
            }
            else if (parameter.Default is { } defaultValue) BindDefault(defaultValue, type, routine, scope);
            foreach (var name in parameter.Names)
            {
                var symbol = new ParameterSymbol(name.Identifier.ValueText, modifier, parameter) { Container = routine, Type = type, DefaultValue = parameter.Default };
                routine.Parameters.Add(symbol);
                compilation.Reference(name, symbol);
            }
        }
    }

    /// <summary>
    /// A parameter's default value: a constant of the parameter's type (E2026 where it is none; ConstantFor's errors), or, in a
    /// generic's declaration, a value each instance gives (ByInstance: X: Integer = SizeOf(T), SizeOf(T) * 2, a true constant of
    /// the type's own of SizeOf(T)), which a call is given with the type arguments of the routine it calls, each instance's real
    /// size (Lowerer.Names.cs' InstanceDefault), by the user's answer (b) to TO-DO-PAS "Native Pascal: A Parameter's Default of
    /// SizeOf(T) in a Generic Type, as dcc64?", where dcc64 37.0 gives values that are not the instance's (4 for every
    /// unconstrained T). As dcc64 reports them: E2010 where the parameter's type does not take its Int64 (S: string = SizeOf(T)
    /// 'string' and 'Int64'), and E2026 at a method's implementation that gives it again (its probes).
    /// </summary>
    void BindDefault(ExpressionSyntax value, TypeSymbol? type, RoutineSymbol routine, Scope scope)
    {
        var given = BindWantedConstant(value, scope);
        if (!given.IsConstant && !given.IsError && given.Type is { } instanceType
            && routine.Declaration is not RoutineDeclarationSyntax { Heading.Name: QualifiedNameSyntax } && ByInstance(value))
        {
            if (type is not null && !TypeRelations.IsAssignable(type, instanceType))
                Reading(value, () => ReportIncompatible(value, type, TypeRelations.MessageName(type), TypeRelations.MessageName(instanceType), instanceType));
            return;
        }
        if (!given.IsConstant && !given.IsError)
        {
            Report(value, BindingErrors.ConstantExpressionExpected);
            return;
        }
        if (given.IsConstant && type is not null && type.TypeKind is not (TypeKind.OpenArray or TypeKind.ArrayOfConst or TypeKind.DynamicArray))
            Reading(value, () => ConstantFor(type, given, value, stored: true));
    }

    /// <summary>
    /// A function's result type, a routine's, a procedural type's or an anonymous method's: of a file type E2024 at it (or at
    /// <paramref name="after"/>, the token after it, where dcc64 reports it), the type kept, as dcc64 37.0 reports it (TO-DO-PAS
    /// "Native Pascal: E2002 and E2024 for a File Value Parameter and a File Result"); not a record's holding a file nor a
    /// static array's of files.
    /// </summary>
    TypeSymbol ResolveResultType(TypeSyntax syntax, Scope scope, SyntaxToken? after = null)
    {
        var type = ResolveType(syntax, scope);
        if (TypeRelations.Root(type).TypeKind != TypeKind.File) return type;
        if (after is { } token) Report(token, BindingErrors.InvalidResultType);
        else Report(syntax, BindingErrors.InvalidResultType);
        return type;
    }

    /// <summary>Whether attribute lists name System's RefAttribute, [Ref], which makes a parameter the caller's variable (Lowerer.ConstReferences.cs).</summary>
    internal static bool DeclaresRef(SyntaxList<AttributeListSyntax> lists)
    {
        foreach (var list in lists)
            foreach (var attribute in list.Attributes)
            {
                var name = attribute.Name is QualifiedNameSyntax qualified ? qualified.Right : attribute.Name;
                if (name is IdentifierNameSyntax identifier && identifier.Identifier.ValueText is var text
                    && (text.Equals("Ref", StringComparison.OrdinalIgnoreCase) || text.Equals("RefAttribute", StringComparison.OrdinalIgnoreCase)))
                    return true;
            }
        return false;
    }

    /// <summary>
    /// The key a member is kept by in its type's table: its name, but a class constructor's and a class destructor's, which
    /// no name finds, as Delphi's (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and Lookups"): a
    /// class constructor Create beside the constructor Create (TScrollBox's), and TFoo.Create calling the constructor, not
    /// the class constructor; the lowering runs them from the table's symbols (Lowerer.ClassReferences.cs).
    /// </summary>
    internal static string MemberKey(Symbol symbol) =>
        symbol is RoutineSymbol { IsClassMethod: true, RoutineKind: RoutineKind.Constructor or RoutineKind.Destructor } special
            ? ClassSpecialKey(special.RoutineKind == RoutineKind.Constructor) : symbol.Name;

    /// <summary>The key of a class constructor or a class destructor (MemberKey), a phrase that no identifier is.</summary>
    static string ClassSpecialKey(bool constructor) => constructor ? "class constructor" : "class destructor";

    /// <summary>The key a heading's method is found by in its type's table: MemberKey's of a class constructor or destructor, else its name.</summary>
    static string MemberKeyOf(RoutineHeadingSyntax heading, string name) =>
        heading.ClassKeyword is not null && heading.Keyword.Kind is SyntaxKind.ConstructorKeyword or SyntaxKind.DestructorKeyword
            ? ClassSpecialKey(heading.Keyword.Kind == SyntaxKind.ConstructorKeyword) : name;

    /// <summary>
    /// A method declared in a class, record, interface or helper; its body is the implementation's, later. The first
    /// directive dcc64 37.0 does not take is read as a field after the method is declared (ReportNotTakenDirective: E2254 at
    /// the method's name before E2169 at overload after stdcall).
    /// </summary>
    void BindMethodDeclaration(RoutineDeclarationSyntax declaration, TypeSymbol type, Scope scope, Visibility visibility)
    {
        BindOwnAttributes(declaration, scope);
        var name = NameOf(declaration.Heading.Name);
        var routine = CreateRoutine(declaration, scope, type, name);
        routine.Visibility = visibility;
        CheckPartialMethodDeclaration(declaration, routine, type);
        if (routine.RoutineKind == RoutineKind.Operator && type is { TypeKind: TypeKind.Record, IsObject: false } && type.Unit?.View is null)
            CheckOperatorTypes(declaration.Heading, routine, type);
        // A record's or a record helper's constructor without parameters: E2394 at the heading's semicolon, before the
        // directives' errors; one whose parameters all have default values E2471, as dcc64 37.0 reports them (a class
        // constructor whose class it takes away after E2379 so read; TO-DO-PAS "Native Pascal: Constructors and Destructors
        // Implemented as Class Ones, and Methods After E2379, as dcc64", its probes).
        if (routine is { RoutineKind: RoutineKind.Constructor, IsClassMethod: false }
            && (type is { TypeKind: TypeKind.Record, IsObject: false } || IsRecordHelper(type))
            && routine.Parameters.TrueForAll(parameter => parameter.DefaultValue is not null))
        {
            var heading = declaration.Heading;
            Report(heading.Semicolon is { IsMissing: false } semicolon ? semicolon : heading.LastToken()!, routine.Parameters.Count == 0
                ? BindingErrors.ParameterlessRecordConstructor : BindingErrors.PossiblyParameterlessRecordConstructor);
        }
        bool ranked = RanksDirectives(declaration, type);
        // W1010 after the heading's errors, before the directives', as dcc64 37.0 orders them (Binder.Objects.cs).
        bool warned = ranked && type is { TypeKind: TypeKind.Class, IsObject: false } && WarnHiddenVirtual(declaration, routine, type);
        if (type.TypeKind == TypeKind.Class) UseHiddenPrivateMethods(routine, type);
        if (ranked) CheckMethodDirectives(declaration, routine, type, warned);
        // An override of a method that is not virtual, final, of another declaration or none: E2170, E2352, E2037, E2137 (Binder.Objects.cs).
        if (ranked && type is { TypeKind: TypeKind.Class, IsObject: false }) CheckOverride(declaration, routine, type);
        // A destructor of a class whose root is C#'s System.Object other than destructor Destroy; override;: NP0007 (Binder.Views.cs).
        if (type is { TypeKind: TypeKind.Class, IsObject: false }) CheckViewDestructor(declaration, routine);
        // An override of a C# virtual method Pascal cannot use, a generic one: NP0007 (Binder.Views.cs).
        if (type is { TypeKind: TypeKind.Class, IsObject: false }) CheckViewOverride(declaration, routine, type);
        if (!type.IsObject && routine.IsOverride && Overridden(routine, type) is { } overridden)
        {
            TakeDeclaredTypes(overridden, routine);
            // The hints of the method it overrides, warned of at its override directive (Binder.Hints.cs).
            if (declaration.Directives.FirstOrDefault(directive => directive.Keyword.Is(SyntaxKind.OverrideKeyword)) is { } directive)
                WarnHints(null, overridden, directive.Keyword);
        }
        DeclareMethod(declaration, routine, type, name);
        if (ranked) ReportNotTakenDirective(declaration, type);
    }

    /// <summary>A method of a type's declaration in its type's table (BindMethodDeclaration), its body waited for unless it is abstract or external or the type an interface.</summary>
    void DeclareMethod(RoutineDeclarationSyntax declaration, RoutineSymbol routine, TypeSymbol type, string name)
    {
        var nameToken = declaration.Heading.Name.FirstToken()!;
        var key = MemberKey(routine);
        if (key != name)
        {
            // A class constructor or destructor: one of each in a type (E2004 for another), kept where no name finds it.
            if (type.Members!.Find(key) is not null)
            {
                Report(nameToken, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name));
                return;
            }
            type.Members.Add(key, routine);
        }
        else
        {
            if (TryDeduplicatePartialMethod(declaration, routine, type, name)) return;
            if (!Declare(type.Members!, routine, nameToken))
            {
                KeepRefused(routine, type);
                return;
            }
        }
        if (routine.IsPartial && routine.Unit?.Library is { } unitLibrary
            && unitLibrary.ImplementedPartials.Contains(UnitLibrary.PartialMethodKey(routine)))
            routine.IsImplementedInLibrary = true;
        compilation.Reference(declaration.Heading.Name, routine);
        if (type.TypeKind != TypeKind.Interface && (!routine.IsAbstract || AbstractWaitsForBody(routine)) && !routine.IsExternal && routine.Unit is { } unit)
            unit.PendingBodies.Add(routine);
        NotePrivateMember(routine, nameToken);
    }

    /// <summary>
    /// A record's class operator that takes no parameter of the record's type, its result's aside, E2518; a conversion
    /// operator (Implicit, Explicit) whose parameter and result are not one of them of the record's type, E2521 (both of it
    /// too); at the heading's semicolon, after E2435 in a record of no name or a routine's, as dcc64 37.0 reports them (TO-DO-PAS
    /// "Native Pascal: E2518 for a Class Operator Without Its Record's Type", its probes). The operator is declared all the same.
    /// Not for a C# library's view, whose operators are C#'s. Initialize, Finalize and Assign take dcc64's rules of their own
    /// (CheckManagementOperator) where they have parameters; Initialize and Finalize without any are taken
    /// (SelfManagementOperator). A second Initialize or Finalize in a record, of any parameters, is E2646 or E2647 there,
    /// after its parameters' error, which leaves it out, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Initialize and
    /// Finalize Operators Without Parameters, as dcc64", its probes; its declaration's E2254 or E2252 then Declare's,
    /// neither being overload).
    /// </summary>
    void CheckOperatorTypes(RoutineHeadingSyntax heading, RoutineSymbol routine, TypeSymbol record)
    {
        bool Of(TypeSymbol? type) => type is not null && (type == record || type.GenericDefinition == record);
        var name = IdentifierOf((SimpleNameSyntax)heading.Name).ValueText;
        var at = heading.Semicolon is { IsMissing: false } semicolon ? semicolon : heading.LastToken()!;
        if (IsManagementOperator(routine.RoutineKind, record, name))
        {
            if (routine.Parameters.Count > 0 || name.Equals("Assign", StringComparison.OrdinalIgnoreCase))
                CheckManagementOperator(heading, routine, record, name, at);
            if (IsInitializeOrFinalize(routine.RoutineKind, record, name)
                && record.Members?.Find(name)?.Exists(symbol => symbol is RoutineSymbol { RoutineKind: RoutineKind.Operator }) == true)
            {
                var recordName = OperatorRecordName(record);
                Report(at, (s, t) => name.Equals("Initialize", StringComparison.OrdinalIgnoreCase)
                    ? BindingErrors.MultipleInitializeOperators(s, t, recordName) : BindingErrors.MultipleFinalizeOperators(s, t, recordName));
            }
        }
        else if (name.Equals("Implicit", StringComparison.OrdinalIgnoreCase) || name.Equals("Explicit", StringComparison.OrdinalIgnoreCase))
        {
            if (routine.Parameters.Count(parameter => Of(parameter.Type)) + (Of(routine.ReturnType) ? 1 : 0) != 1)
                Report(at, (s, t) => BindingErrors.ConversionOperatorType(s, t, name, OperatorRecordName(record)));
        }
        else if (!routine.Parameters.Any(parameter => Of(parameter.Type)))
            Report(at, (s, t) => BindingErrors.OperatorType(s, t, name, OperatorRecordName(record)));
    }

    /// <summary>Whether a routine is a record's class operator Initialize, Finalize or Assign, which dcc64 37.0 declares as a procedure's (E2025 for a result).</summary>
    static bool IsManagementOperator(RoutineKind kind, Symbol container, string name) =>
        IsInitializeOrFinalize(kind, container, name) || kind == RoutineKind.Operator
            && container is TypeSymbol { TypeKind: TypeKind.Record, IsObject: false } record && record.Unit?.View is null
            && name.Equals("Assign", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether a routine is a record's class operator Initialize or Finalize, which dcc64 37.0 takes once in a record (E2646,
    /// E2647; CheckOperatorTypes) and without overload (E2254 for another of another key, E2252 of its key; Declare).
    /// </summary>
    static bool IsInitializeOrFinalize(RoutineKind kind, Symbol container, string name) =>
        kind == RoutineKind.Operator && container is TypeSymbol { TypeKind: TypeKind.Record, IsObject: false } record && record.Unit?.View is null
            && (name.Equals("Initialize", StringComparison.OrdinalIgnoreCase) || name.Equals("Finalize", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Whether a routine is a record's class operator Initialize or Finalize declared without parameters, which dcc64 37.0
    /// takes as a method of the record (TO-DO-PAS "Native Pascal: Initialize and Finalize Operators Without Parameters, as
    /// dcc64", its probes): its Self the record it initializes or finalizes, its fields named bare in its body, called where
    /// one with a parameter would be (Lowerer.ManagedRecords.cs; Lowerer.Methods.cs' TakesSelf); an implementation's short
    /// heading of either form takes its declaration's (BindMethodImplementation).
    /// </summary>
    static bool SelfManagementOperator(RoutineKind kind, Symbol container, string name, RoutineHeadingSyntax heading) =>
        heading.Parameters is not { Parameters.Count: > 0 } && IsInitializeOrFinalize(kind, container, name);

    /// <summary>
    /// A record's class operator Initialize, Finalize or Assign whose parameters are not those dcc64 37.0 takes, at the
    /// heading's semicolon, one error for the heading, as its probes show (TO-DO-PAS "Native Pascal: E2618 for an Assign
    /// Operator's Plain const Parameter, as dcc64"): with a result, E2025 alone (CreateRoutine); Assign of other than two
    /// parameters E2616, its first not a var one of the record's type E2617, its second not a var one or a const one marked
    /// [Ref] (const [Ref] Src, [Ref] const Src) E2618; Initialize or Finalize of more than one E2640 or E2641, its parameter
    /// not an out one or a var one of the record's type E2644 or E2645. E2518 is never theirs.
    /// </summary>
    void CheckManagementOperator(RoutineHeadingSyntax heading, RoutineSymbol routine, TypeSymbol record, string name, SyntaxToken at)
    {
        if (heading.ReturnType is not null) return;
        var parameters = routine.Parameters;
        bool Is(int i, ParameterModifier modifier) =>
            parameters[i].Modifier == modifier && parameters[i].Type is { } type && (type == record || type.GenericDefinition == record);
        if (name.Equals("Assign", StringComparison.OrdinalIgnoreCase))
        {
            bool referenced = parameters.Count == 2 && parameters[1].Declaration is ParameterSyntax source
                && (DeclaresRef(source.Attributes) || DeclaresRef(source.ModifierAttributes));
            if (parameters.Count != 2) Report(at, BindingErrors.AssignOperatorParameters);
            else if (!Is(0, ParameterModifier.Var)) Report(at, BindingErrors.AssignOperatorTarget);
            else if (!Is(1, ParameterModifier.Var) && !(referenced && (Is(1, ParameterModifier.Const) || Is(1, ParameterModifier.ConstRef))))
                Report(at, BindingErrors.AssignOperatorSource);
        }
        else if (name.Equals("Initialize", StringComparison.OrdinalIgnoreCase))
        {
            if (parameters.Count != 1) Report(at, BindingErrors.InitializeOperatorParameters);
            else if (!Is(0, ParameterModifier.Out)) Report(at, BindingErrors.InitializeOperatorParameter);
        }
        else if (parameters.Count != 1) Report(at, BindingErrors.FinalizeOperatorParameters);
        else if (!Is(0, ParameterModifier.Var)) Report(at, BindingErrors.FinalizeOperatorParameter);
    }

    /// <summary>
    /// A record's name as E2518 and E2521 give it: as E2010 names it (TypeRelations.MessageName), a generic one's with its type
    /// parameters ('TG&lt;T&gt;'), one of no name by the number it takes once its members are bound (NumberAnonymous: ':1').
    /// </summary>
    string OperatorRecordName(TypeSymbol record)
    {
        if (record.Name.Length > 0 || record.AnonymousNumber is not null || NumberingScope(record.Container) is not { } scope)
            return TypeRelations.MessageName(record) + ((record.Definition ?? record.Declaration) is TypeDeclarationSyntax { TypeParameters: { } list }
                ? string.Concat(list.DescendantTokens().Select(token => token.Text)) : "");
        anonymousCounts.TryGetValue(scope, out var count);
        record.AnonymousNumber = count + 1;
        var name = TypeRelations.MessageName(record);
        record.AnonymousNumber = null;
        return name;
    }

    /// <summary>The methods' declarations refused (E2004, E2254, E2267, E2301) by their types (KeepRefused).</summary>
    readonly Dictionary<TypeSymbol, List<RoutineSymbol>> refusedMethods = [];

    /// <summary>
    /// A method's declaration refused (E2004, E2254 or E2267 of another key, E2301), which dcc64 37.0 keeps among its type's methods of its name for an
    /// implementation to find (DeclarationsInOrder) and reports unsatisfied (E2065) unless one implements it, as its probes show
    /// (TO-DO-PAS "Native Pascal: Overload Declaration Errors as dcc64 Reports Them"); no call finds it, unlike one of an
    /// earlier one's key (E2252), declared all the same (KeepsSameKey). An interface's is not kept.
    /// </summary>
    void KeepRefused(RoutineSymbol routine, TypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Interface) return;
        if (!refusedMethods.TryGetValue(type, out var refused)) refusedMethods[type] = refused = [];
        refused.Add(routine);
        if (!routine.IsAbstract && !routine.IsExternal && routine.Unit is { } unit) unit.PendingBodies.Add(routine);
    }

    /// <summary>
    /// A routine outside types: a declaration without its body (forward, in the interface, external), or one with its body,
    /// which implements an earlier declaration of its scope (or of the interface) where there is one, or a method's
    /// implementation (<c>procedure TFoo.Bar</c>). A heading that gives its parameters implements only a declaration of their
    /// key; of none it declares a routine of its own, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2267, E2023 and
    /// E2065 for Forward Declarations as dcc64's", its probes: procedure L(X: string) after procedure L(X: Integer); forward
    /// is E2267, Declare, and the forward one E2065); Delphi's short form, without them, the only declaration or the first.
    /// </summary>
    void BindRoutine(RoutineDeclarationSyntax declaration, Scope scope, Symbol container, Section section)
    {
        BindOwnAttributes(declaration, scope);
        var heading = declaration.Heading;
        if (heading.Name is QualifiedNameSyntax qualified)
        {
            // A local routine's heading with a qualified name (procedure TC.M; among a routine's declarations): dcc64 37.0's "';'
            // expected but '.' found" at its first dot whatever the name before it names, a type and its method included, the
            // routine then named by that name, the rest of its heading skipped, as for a name no scope declares
            // (ResolveMethodOwner; Parser.ParseRoutineHeading; TO-DO-PAS "Native Pascal: A Record Helper's Missing end Before a
            // Type, and an Enumeration Among a Field's Names, as dcc64", its probes: TC.M of a class TC and its method M; TH.A
            // and TH.B after a helper TH ended early, among the declarations of a routine its method's heading became, E2004 at
            // the second TH, TH.A's declaration E2065).
            NameSyntax leftmost = qualified;
            while (leftmost is QualifiedNameSyntax inner) leftmost = inner.Left;
            if (section == Section.Local && leftmost is IdentifierNameSyntax { Parent: QualifiedNameSyntax { Dot: var dot } }
                && compilation.ForceError(dot, "';'"))
                return;
            BindMethodImplementation(declaration, qualified, scope, section);
            return;
        }
        var nameToken = heading.Name.FirstToken()!;
        var name = NameOf(heading.Name);
        if (heading.PartialKeyword is { } partialOutsideClass)
            Report(partialOutsideClass, (s, t) => BindingErrors.InvalidPartialMethod(s, t, name,
                "partial methods are only allowed inside a partial class"));
        // class before a routine's heading outside types (class function NoClass: Integer;, a class constructor's, a class
        // operator's): dcc64 37.0's E2003 at its name, before its parameters' errors, its reading at the token after the name
        // (class procedure P; static; E2003 alone, the E2070 at static 10 columns on given), where its scope declares nothing of
        // its name (a unit's implementation, its interface neither), the routine declared and bound all the same, without
        // class; else it is declared as any routine (E2004 after a constant or a routine's body, E2267 beside a forward one of
        // other parameters), one that implements a declaration E2037 (below), as its probes show (TO-DO-PAS "Native Pascal:
        // E2003 for a Class Method's Implementation Outside a Class in a Program"). A constructor's or a destructor's heading
        // of a name not qualified gives that E2003 too (constructor Create; after class among an interface's members ended
        // it; TO-DO-PAS "Native Pascal: An Interface's Class Members Refused, as dcc64", its probes).
        bool classOutsideTypes = heading.ClassKeyword is not null;
        if ((classOutsideTypes || heading.Keyword.Kind is SyntaxKind.ConstructorKeyword or SyntaxKind.DestructorKeyword) && scope.Table!.Find(name) is null
            && !(section == Section.Implementation && scope.Owner is UnitSymbol unitOwner && unitOwner.Interface.Find(name) is not null))
            Reading(After(nameToken), () => Report(nameToken, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, name)));
        var routine = CreateRoutine(declaration, scope, container, name);
        var table = scope.Table!;
        // inline on a routine with an open array parameter E2439 at its inline, as dcc64 37.0 reports it (TO-DO-PAS "Native
        // Pascal: E2439 and E2501 for an Inline Routine With an Open Array Parameter or a Nested Routine's Call").
        if (InlineDirective(declaration) is { } inline && HasOpenArrayParameter(routine)) Report(inline.Keyword, BindingErrors.InlineOpenArray);

        if (declaration.Body is null)
        {
            if (routine.IsExternal && BindExternalImplementation(declaration, routine, scope, section)) return;
            ReportNeedsResultType(routine, heading);
            if (!Declare(scope, routine, nameToken, section))
            {
                KeepRefusedRoutine(routine, scope, container, section);
                return;
            }
            compilation.Reference(heading.Name, routine);
            if (!routine.IsExternal && routine.Unit is { } unit) unit.PendingBodies.Add(routine);
            return;
        }

        var named = table.Find(name);
        var declared = Pending(named, declaration);
        if (declared.Count == 0 && section == Section.Implementation && scope.Owner is UnitSymbol owner)
            declared = Pending(named = owner.Interface.Find(name), declaration);
        bool given = heading.Parameters is not null || heading.ReturnType is not null;
        if (declared.Count > 0 && (Match(declared, routine, heading) ?? (given || routine.IsOverload ? null : declared[0])) is { } match)
        {
            bool differs = given && !SameHeading(match, routine);
            // A procedure's heading in the short form for a function declared forward, or a function's for a procedure, is E2037,
            // implementing it all the same, its body bound as the declaration's (TO-DO-PAS "Native Pascal: What Section 16, Items
            // 38 and 50 Still List After an Error, as dcc64", its probes: procedure F; of function F: Integer; forward;, Result
            // := 'f' E2010, no E2065, a later function F E2004).
            bool kindDiffers = !given && match.RoutineKind is RoutineKind.Procedure or RoutineKind.Function
                && routine.RoutineKind is RoutineKind.Procedure or RoutineKind.Function && match.RoutineKind != routine.RoutineKind;
            if (differs || classOutsideTypes || kindDiffers) ReportDiffers(heading, nameToken, name);
            else if (given) TakeDeclaredTypes(match, routine);
            ReportConventionDiffers(match, declaration, nameToken, name);
            ReportUnmarkedImplementation(match, routine, named!, heading, nameToken);
            match.Implementation = declaration;
            compilation.Reference(heading.Name, match);
            // A heading that differs from the declaration of its key is bound with the declaration's parameters and result, as
            // dcc64 37.0 binds it (SameHeading).
            match.BodyRoutine = !given || differs ? match : routine;
            // Its declaration's overload, by which E2014 names its local types (TypeRelations.StatementName).
            if (match.IsOverload) match.BodyRoutine.IsOverload = true;
            // Its body leaves out the warnings of its declaration's hints (Binder.Hints.cs).
            bool declaredInline = InlineDirective(declaration) is not null || InlineDirective(match.Declaration) is not null;
            QuietHints(HintsOf(match.Declaration).Kinds | HintsOf(declaration).Kinds,
                () => BindRoutineBody(declaration.Body, match.BodyRoutine, scope, null, declaredInline));
            return;
        }
        // A heading cut at the dot after a name of no routine (function C.N: Integer of a constant C; ResolveMethodOwner):
        // dcc64 37.0 reports its E2004 at the name first, its E2023 then left out by the flood control (TO-DO-PAS "Native
        // Pascal: The Declarations dcc64 Reads After E2379 With Another Directive, a class operator or a class var Section",
        // its probes).
        bool valueRedeclared = IsCut(heading) && named is { } values && !values.Exists(symbol => symbol is RoutineSymbol);
        if (!valueRedeclared) ReportNeedsResultType(routine, heading);
        if (Declare(scope, routine, nameToken, section)) compilation.Reference(heading.Name, routine);
        else KeepRefusedRoutine(routine, scope, container, section);
        if (valueRedeclared) ReportNeedsResultType(routine, heading);
        routine.Implementation = declaration;
        QuietHints(HintsOf(declaration).Kinds, () => BindRoutineBody(declaration.Body, routine, scope, null, InlineDirective(declaration) is not null));
    }

    /// <summary>A routine declaration's inline directive, or null.</summary>
    static RoutineDirectiveSyntax? InlineDirective(SyntaxNode? declaration) =>
        (declaration as RoutineDeclarationSyntax)?.Directives.FirstOrDefault(directive => directive.Keyword.Is(SyntaxKind.InlineKeyword));

    /// <summary>Whether a routine has an open array parameter, an array of T or an array of const (E2439 where it is inline).</summary>
    static bool HasOpenArrayParameter(RoutineSymbol routine) =>
        routine.Parameters.Any(parameter => parameter.Type is { } type && TypeRelations.Root(type).TypeKind is TypeKind.OpenArray or TypeKind.ArrayOfConst);

    /// <summary>
    /// E2501 at each name in an inline routine's own statements (not its nested routines') of a routine nested in it, a call
    /// or an address, as dcc64 37.0 reports it as it compiles the routine's code (TO-DO-PAS "Native Pascal: E2439 and E2501 for
    /// an Inline Routine With an Open Array Parameter or a Nested Routine's Call", its probes): only where {$INLINE ON} is in
    /// force at the block's end ({$INLINE OFF} and {$INLINE AUTO} there leave the routine uninlined, without the error), and
    /// only where the compilation has reported no error yet, since dcc64 compiles no routine's code after its first error;
    /// one a line (Pass), as dcc64's.
    /// </summary>
    void ReportInlineNestedCalls(RoutineBodySyntax body, RoutineSymbol routine)
    {
        if (body.Block.LastToken() is not { } end || end.Settings.Option("INLINE") != "ON"
            || compilation.Diagnostics.Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
            return;
        foreach (var name in body.Block.DescendantNodes<IdentifierNameSyntax>())
            if (compilation.GetSymbol(name) is RoutineSymbol nested && nested.Container == routine)
                Report(name, (s, t) => BindingErrors.InlineNestedCall(s, t, nested.Name));
    }

    /// <summary>
    /// A routine outside types whose declaration was refused (E2004), kept as dcc64 37.0 keeps it, its probes show (TO-DO-PAS
    /// "Native Pascal: E2037 for Two Declarations of One Key Differing Only in Calling Convention" and "Native Pascal: E2065
    /// for a Forward Declaration Written After Its Routine's Body"): a forward one of the key of a declaration that waits for
    /// its body (forward, or in the interface) waits with it, E2065 at its own forward directive where no implementation
    /// comes, an implementation of that one its implementation too (repeatedForwards); an interface one of that key is
    /// dropped. Any other (after its key's body, or of a name that is no routine's) is a routine of no name, numbered in its
    /// scope as declared, a refused body included: '.1', '.2', from 1 in a program, a library and a routine, through a unit's
    /// interface and implementation, its digits written the last first ('.01' the tenth; namelessRoutines). Its number is
    /// one of those of its scope's types of no name of their own (TakeAnonymousNumber), as dcc64 numbers both together
    /// (TO-DO-PAS "Native Pascal: E2065 for a Class or Routine Not Declared After E2004", its probes: a class declared before
    /// it takes one, a refused class two, the unit's implementation one). One without its body waits for it, E2065 under that
    /// name with its scope's others.
    /// </summary>
    void KeepRefusedRoutine(RoutineSymbol routine, Scope scope, Symbol container, Section section)
    {
        var declaration = (RoutineDeclarationSyntax)routine.Declaration!;
        var named = scope.Table!.Find(routine.Name) ?? OtherTable(scope, section)?.Find(routine.Name);
        if (named?.Find(s => s is RoutineSymbol { Implementation: null, IsExternal: false, Declaration: RoutineDeclarationSyntax { Body: null } } earlier
            && SameKey(earlier, routine)) is RoutineSymbol waiting)
        {
            if (declaration.Body is null && routine.IsForward && routine.Unit is { } unit)
            {
                repeatedForwards[routine] = waiting;
                unit.PendingBodies.Add(routine);
            }
            return;
        }
        int count = TakeAnonymousNumber(NumberingScope(container) ?? container);
        if (declaration.Body is not null || routine.IsExternal || routine.Unit is not { } owner) return;
        // The number's digits the last first, as dcc64 writes it: '.01' for the tenth, '.21' for the twelfth.
        namelessRoutines[routine] = "." + string.Concat(count.ToString(System.Globalization.CultureInfo.InvariantCulture).Reverse());
        owner.PendingBodies.Add(routine);
    }

    /// <summary>Forward declarations refused for repeating one that waits for its body, by that one (KeepRefusedRoutine).</summary>
    readonly Dictionary<RoutineSymbol, RoutineSymbol> repeatedForwards = [];

    /// <summary>The names dcc64 37.0 gives refused routines of no name that wait for their bodies, '.1', '.2' (KeepRefusedRoutine).</summary>
    readonly Dictionary<RoutineSymbol, string> namelessRoutines = [];

    /// <summary>
    /// E2023 for a function declared the first time without its result (with its body, forward, in the interface or
    /// external), at its name where dcc64 37.0 has read the heading to its semicolon (on that line), as its probes show it
    /// (TO-DO-PAS "Native Pascal: E2267, E2023 and E2065 for Forward Declarations as dcc64's"): the E2004 or E2267 of its
    /// declaration, there too, then left out by the flood control (function F(X: Integer); after F's body E2023 alone). Where
    /// the heading's semicolon is missing, or a refused directive comes before it, at the token after the heading, where dcc64
    /// wants the result's colon, before that token's own syntax error, which the flood control then leaves out (function F(X:
    /// Integer) forward; E2023 alone, begin on the next line E2023 on its line; TO-DO-PAS "Native Pascal: Binding Errors After
    /// a Declaration's Syntax Errors as dcc64's", its probes).
    /// </summary>
    void ReportNeedsResultType(RoutineSymbol routine, RoutineHeadingSyntax heading)
    {
        if (routine.RoutineKind != RoutineKind.Function || heading.ReturnType is not null) return;
        if (heading.Semicolon is { } semicolon && (semicolon.IsMissing || semicolon.LeadingTrivia.Any(t => t.Kind == SyntaxKind.SkippedTokensTrivia))
            && heading.DescendantTokens().LastOrDefault(token => token != semicolon && !token.IsMissing) is { } last)
        {
            var next = new ReadingPosition(last.Source, PositionAfter(last.Source, last.Span.End));
            Reading(next, () =>
            {
                beforeSyntaxErrorHere = true;
                try
                {
                    Report(heading.Name, (s, t) => BindingErrors.FunctionNeedsResultType(s, t));
                }
                finally
                {
                    beforeSyntaxErrorHere = false;
                }
            });
            return;
        }
        Reading(At(heading.Semicolon ?? heading.LastToken()!), () => Report(heading.Name, (s, t) => BindingErrors.FunctionNeedsResultType(s, t)));
    }

    /// <summary>Whether the diagnostic being reported comes before the main source's syntax error at the token dcc64's reading is at (Pass, ReportNeedsResultType).</summary>
    bool beforeSyntaxErrorHere;

    /// <summary>
    /// The names declared by the bodies of a method's implementations whose short heading is a procedure's for a function or
    /// the other way round (BindMethodImplementation), by the method; and while a later such body is bound, the method and
    /// those names, each E2004 where that body declares it again (Declare).
    /// </summary>
    readonly Dictionary<RoutineSymbol, HashSet<string>> differedBodies = [];
    (RoutineSymbol Routine, HashSet<string> Names)? differedNames;

    /// <summary>
    /// An external heading that implements a routine declared earlier without its body, in the interface or forward in its
    /// scope, as Delphi's Windows units bind theirs (<c>function FreeResource; external kernelbase name 'FreeResource';</c>,
    /// TO-DO-PAS "Native Pascal: Routines of a Unit's Interface Bound to a Library in Its Implementation"): the routine becomes
    /// external, its library, name and index the heading's (Lowerer.Declarations.cs, ExternalDirectives); a heading that gives
    /// the parameters implements the declaration of their key with them (E2037 where it differs), as an implementation with a
    /// body does. False where there is no such routine, so that the heading declares a routine of its own (E2267 for one of
    /// another key that is not overload, as dcc64 37.0 takes it, the declaration E2065; TO-DO-PAS "Native Pascal: E2267, E2023
    /// and E2065 for Forward Declarations as dcc64's").
    /// </summary>
    bool BindExternalImplementation(RoutineDeclarationSyntax declaration, RoutineSymbol routine, Scope scope, Section section)
    {
        var heading = declaration.Heading;
        var name = routine.Name;
        var declared = Pending(scope.Table!.Find(name), declaration);
        if (declared.Count == 0 && section == Section.Implementation && scope.Owner is UnitSymbol owner)
            declared = Pending(owner.Interface.Find(name), declaration);
        if (declared.Count == 0) return false;
        bool given = heading.Parameters is not null || heading.ReturnType is not null;
        var match = Match(declared, routine, heading);
        if (match is null && (given || routine.IsOverload)) return false;
        match ??= declared[0];
        if (given)
        {
            if (!SameHeading(match, routine)) ReportDiffers(heading, heading.Name.FirstToken()!, name);
            else TakeDeclaredTypes(match, routine);
        }
        ReportConventionDiffers(match, declaration, heading.Name.FirstToken()!, name);
        match.IsExternal = true;
        match.Implementation = declaration;
        match.BodyRoutine = heading.Parameters is null && heading.ReturnType is null ? match : routine;
        compilation.Reference(heading.Name, match);
        return true;
    }

    /// <summary>
    /// E2254 for an implementation, not overload, of a routine declared neither overload nor first of its name (one refused
    /// with E2267 or E2254 and declared all the same, DeclareUnmarkedOverload), as dcc64 37.0 reports it (TO-DO-PAS "Native
    /// Pascal: E2267 and E2254 for Routines of One Name Not All overload", its probes: of P(X: Integer) and P(X: string)
    /// forward, P(X: string) with its body E2254, P(X: Integer) none), at its name where dcc64 has read the heading to its
    /// semicolon (on that line); it implements the declaration all the same.
    /// </summary>
    void ReportUnmarkedImplementation(RoutineSymbol declared, RoutineSymbol implementation, List<Symbol> named, RoutineHeadingSyntax heading, SyntaxToken at)
    {
        if (declared.IsOverload || implementation.IsOverload || named.Count == 0 || named[0] == declared) return;
        var name = declared.Name;
        Reading(At(heading.Semicolon ?? heading.LastToken()!), () => Report(at, (s, t) => BindingErrors.OverloadNotMarked(s, t, name)));
    }

    /// <summary>The routines among <paramref name="symbols"/> declared without their body and not yet implemented.</summary>
    static List<RoutineSymbol> Pending(List<Symbol>? symbols, RoutineDeclarationSyntax implementation)
    {
        var pending = new List<RoutineSymbol>();
        if (symbols is null) return pending;
        foreach (var symbol in symbols)
            if (symbol is RoutineSymbol { Implementation: null, IsExternal: false, Intrinsic: Intrinsic.None } routine
                && routine.Declaration is RoutineDeclarationSyntax { Body: null } && routine.Declaration != implementation)
                pending.Add(routine);
        return pending;
    }

    /// <summary>
    /// The declaration an implementation implements: the one of its key, its parameters whatever its result, NativeInt as
    /// Int64 and NativeUInt as UInt64 (TypeRelations.SameOverloadKey; E2037 where the result differs, as dcc64 37.0 reports
    /// it, TakeDeclaredTypes where it does not), or the only one where the implementation's heading leaves them out (Delphi's
    /// short form); null where none has them.
    /// </summary>
    static RoutineSymbol? Match(List<RoutineSymbol> declared, RoutineSymbol implementation, RoutineHeadingSyntax heading)
    {
        if (heading.Parameters is null && heading.ReturnType is null && declared.Count == 1) return declared[0];
        foreach (var candidate in declared)
            if (TypeRelations.SameOverloadKey(candidate, implementation)) return candidate;
        return null;
    }

    /// <summary>
    /// Whether an implementation's heading that gives its parameters gives its declaration's, as dcc64 37.0 compares them
    /// (TO-DO-PAS "Native Pascal: E2037 for an Implementation's Parameter Names Other Than Its Declaration's", its probes):
    /// SameOverload's types and result, and each parameter's name (whatever its case), modifier (const [Ref] another than
    /// const) and default value, left out or the declaration's value (0 + 1 for 1), none where the declaration gives none,
    /// none of a constant where the declaration's is one each instance gives (X: Integer = 4 of X: Integer = SizeOf(T);
    /// BindDefault). Else E2037 (ReportDiffers), and the body is bound with the declaration's parameters and result: procedure
    /// F(B: Integer) of F(A: Integer) is E2003 for B in its body, F(A: Integer) of F(const A: Integer) E2064 for A := 1.
    /// </summary>
    bool SameHeading(RoutineSymbol declared, RoutineSymbol implementation)
    {
        if (!TypeRelations.SameOverload(declared, implementation)) return false;
        // A generic method's type parameters by their names too (M<U> of M<T>; TO-DO-PAS "Native Pascal: A Generic Method's
        // Constraints in Its Implementation as dcc64's").
        for (int i = 0; i < declared.TypeParameters.Count && i < implementation.TypeParameters.Count; i++)
            if (!string.Equals(declared.TypeParameters[i].Name, implementation.TypeParameters[i].Name, StringComparison.OrdinalIgnoreCase)) return false;
        for (int i = 0; i < declared.Parameters.Count && i < implementation.Parameters.Count; i++)
        {
            var (expected, given) = (declared.Parameters[i], implementation.Parameters[i]);
            if (!string.Equals(expected.Name, given.Name, StringComparison.OrdinalIgnoreCase) || expected.Modifier != given.Modifier) return false;
            if (given.DefaultValue is { } value && (expected.DefaultValue is not { } original
                || !SameConstant(compilation.GetConstantValue(original), compilation.GetConstantValue(value))
                || compilation.GetConstantValue(value) is not null && ByInstance(original))) return false;
        }
        return true;
    }

    /// <summary>Whether two constants' values are one: equal, or ordinals of one ordinal; true where either is not known.</summary>
    static bool SameConstant(object? a, object? b) => a is null || b is null || Equals(a, b) || OrdinalOf(a) is { } x && x == OrdinalOf(b);

    /// <summary>
    /// A type's methods of one key, the declarations refused among them (KeepRefused) too, in the order dcc64 37.0 looks
    /// through them for an implementation's declaration, as its probes show it (TO-DO-PAS "Native Pascal: A Strict Private
    /// Constructor Beside a Class Function of One Name and Parameters"): taken as declared, each goes in front of the list's
    /// first where it is more visible than that one (VisibleBefore), else right after it. Of methods of one visibility the
    /// first declared, then the others from the last back (of procedure M(A: Integer), procedure M(A: string) and function
    /// M(A: string): Integer, the last refused, TC.M(A: string) finds the last, E2037); of a strict private constructor
    /// Create(A: Integer) and a public class function Create(A: Integer) after it, refused, the class function, so that the
    /// constructor's implementation finds it (E2037, the constructor E2065). None where the name is not a method's.
    /// </summary>
    List<RoutineSymbol> DeclarationsInOrder(TypeSymbol owner, string key, List<Symbol>? existing)
    {
        if (existing is null || !existing.Any(s => s is RoutineSymbol)) return [];
        var all = existing.OfType<RoutineSymbol>();
        if (refusedMethods.TryGetValue(owner, out var refused))
            all = all.Concat(refused.Where(r => string.Equals(MemberKey(r), key, StringComparison.OrdinalIgnoreCase)));
        return OverloadOrder(all);
    }

    /// <summary>
    /// Routines of one name and scope in dcc64 37.0's order (DeclarationsInOrder): taken as declared, each goes in front of the
    /// list's first where it is more visible than that one (VisibleBefore), else right after it.
    /// </summary>
    static List<RoutineSymbol> OverloadOrder(IEnumerable<RoutineSymbol> routines)
    {
        var ordered = new List<RoutineSymbol>();
        foreach (var routine in routines.OrderBy(r => r.Declaration?.Span.Start ?? -1))
            ordered.Insert(ordered.Count == 0 || VisibleBefore(routine.Visibility, ordered[0].Visibility) ? 0 : 1, routine);
        return ordered;
    }

    /// <summary>
    /// Whether a method declared later goes in front of the first of its name and key in dcc64 37.0's order (DeclarationsInOrder):
    /// public and published (automated too) before protected and strict protected, before private and strict private, and of
    /// a protected and a strict protected one the later either way, as its probes of every pair show it.
    /// </summary>
    static bool VisibleBefore(Visibility later, Visibility first) =>
        VisibilityRank(later) > VisibilityRank(first) || VisibilityRank(later) == 1 && VisibilityRank(first) == 1 && later != first;

    static int VisibilityRank(Visibility visibility) => visibility switch
    {
        Visibility.StrictPrivate or Visibility.Private => 0,
        Visibility.StrictProtected or Visibility.Protected => 1,
        _ => 2,
    };

    /// <summary>
    /// The declaration a method's implementation names, among its type's methods of its name in dcc64 37.0's order
    /// (DeclarationsInOrder): the first of its key (TypeRelations.SameOverloadKey), or, where the heading leaves the parameters
    /// out (Delphi's short form), the only one not implemented yet, else the only one; null where none is. A short form after
    /// the first's implementation, where the one not implemented has the key of one implemented (procedure M; twice, E2252;
    /// a record's Initialize without parameters twice, E2646), finds the first again, as dcc64 37.0 finds it: E2004 at its
    /// body, the second E2065 (TO-DO-PAS "Native Pascal: A Parameterless Initialize or Finalize as a Constructor or
    /// Destructor, as dcc64", its probes).
    /// </summary>
    static RoutineSymbol? FindDeclaration(List<RoutineSymbol> candidates, RoutineSymbol implementation, bool given)
    {
        if (!given)
        {
            var pending = candidates.FindAll(c => c.Implementation is null);
            if (pending.Count == 1 && !candidates.Exists(c => c != pending[0] && c.Implementation is not null
                    && TypeRelations.SameOverloadKey(c, pending[0])))
                return pending[0];
            if (candidates.Count == 1) return candidates[0];
        }
        return candidates.Find(c => TypeRelations.SameOverloadKey(c, implementation));
    }

    /// <summary>
    /// E2004 for a method implemented again, named after its type ('TFoo.Bar', an operator's 'TFoo.&amp;op_Add') at its body's
    /// first token, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Overload Declaration Errors as dcc64 Reports Them").
    /// </summary>
    void ReportImplementedAgain(RoutineDeclarationSyntax declaration, SyntaxToken name, RoutineSymbol implemented)
    {
        var text = implemented.Container is TypeSymbol type
            ? type.QualifiedName + "." + (implemented.RoutineKind == RoutineKind.Operator ? "&op_" : "") + implemented.Name : implemented.Name;
        Report(declaration.Body?.FirstToken() ?? name, (s, t) => BindingErrors.IdentifierRedeclared(s, t, text));
    }

    /// <summary>
    /// The virtual method an override overrides, whose parameters' and result's types it takes where its heading names NativeInt
    /// for that one's Int64 (TakeDeclaredTypes): the nearest ancestor's virtual method of its name and parameters, NativeInt
    /// as Int64 (TypeRelations.SameOverload), as the lowering finds it (Lowerer.Classes.cs' Overridden); null where none is.
    /// </summary>
    static RoutineSymbol? Overridden(RoutineSymbol routine, TypeSymbol type)
    {
        for (var ancestor = type.BaseType; ancestor is not null; ancestor = TypeRelations.Root(ancestor).BaseType)
            foreach (var symbol in TypeRelations.Root(ancestor).Members?.Find(routine.Name) ?? [])
                if (symbol is RoutineSymbol candidate && (candidate.IsVirtual || candidate.IsOverride || candidate.IsAbstract) && TypeRelations.SameOverload(candidate, routine))
                    return candidate;
        return null;
    }

    /// <summary>
    /// An implementation's heading, or an override's, that names NativeInt where its declaration, or the virtual method it
    /// overrides, names Int64 (NativeUInt and UInt64, an open array's or a dynamic array's elements too; TypeRelations.SameOverload),
    /// one type to dcc64 37.0 on Win64 (TO-DO-PAS "Native Pascal: NativeInt as Int64 in Signatures", its probes): its parameters
    /// and result given the declaration's types, so that its body and its function take them as its callers and its slot give
    /// them, with no thunk between.
    /// </summary>
    static void TakeDeclaredTypes(RoutineSymbol declared, RoutineSymbol implementation)
    {
        if (declared == implementation) return;
        for (int i = 0; i < declared.Parameters.Count && i < implementation.Parameters.Count; i++)
            if (!TypeRelations.SameType(declared.Parameters[i].Type, implementation.Parameters[i].Type)) implementation.Parameters[i].Type = declared.Parameters[i].Type;
        if (!TypeRelations.SameType(declared.ReturnType, implementation.ReturnType)) implementation.ReturnType = declared.ReturnType;
    }

    /// <summary>
    /// A method's implementation, <c>procedure TFoo.Bar</c> or <c>TOuter.TInner.Bar</c>: the type found (E2003), the method
    /// among its own members, those refused included, as dcc64 37.0 finds it (FindDeclaration; TO-DO-PAS "Native Pascal:
    /// Overload Declaration Errors as dcc64 Reports Them"): E2003 where nothing has that name, E2037 where no method has these
    /// parameters' types, or where the one found has another result, other names, modifiers or default values (SameHeading;
    /// implemented all the same, unless one is a procedure and the other a function, its body bound with the declaration's
    /// parameters) or the name is not a method's, E2004 where it is implemented already, E2136 where it is abstract; and the
    /// body bound with the type's members in scope. A procedure's or a function's heading with class where the declaration
    /// is neither a class method nor static, or without it where the declaration is either (procedure S; static; is a class
    /// method's), and a procedure's heading in the short form for a function or a function's for a procedure (procedure
    /// TC.E; of function E: Integer), is E2037 too and implements nothing, the declaration E2065; its body is bound as the
    /// declaration's, its parameters, Result and Self, without the type's members in scope, as dcc64 37.0 binds it
    /// (TO-DO-PAS "Native Pascal: E2037 for a static Method That Is No Class Method, E2398 for a Record's Class Method
    /// Without static", its probes). A class constructor or a class destructor implements its class's of its name only
    /// (ImplicitClassSpecial).
    /// </summary>
    void BindMethodImplementation(RoutineDeclarationSyntax declaration, QualifiedNameSyntax qualified, Scope scope, Section section)
    {
        var owner = ResolveMethodOwner(qualified.Left, scope);
        var nameToken = IdentifierOf(qualified.Right);
        var name = nameToken.ValueText;
        if (owner is null)
        {
            // One whose type's name was reported undeclared before the type (E2004, ResolveMethodOwner) is a routine of no name,
            // numbered as a refused routine is (KeepRefusedRoutine), as dcc64 37.0 numbers it (TO-DO-PAS "Native Pascal: E2065
            // for a Class or Routine Not Declared After E2004", its probes), its body bound as a routine's outside types, the
            // type's members and Self undeclared there (TO-DO-PAS "Native Pascal: A Redeclaration After E2004, as dcc64", its
            // probes: F := 'a' E2003 for the class's field F, L := 'b' E2010 for a local).
            bool undeclaredType = qualified.Left is not QualifiedNameSyntax && qualified.Left.FirstToken() is { } typeName
                && scope.Lookup(typeName.ValueText) is null && IsUndeclared(typeName.ValueText, scope);
            if (undeclaredType) TakeAnonymousNumber(NumberingScope(scope.Owner) ?? scope.Owner!);
            var orphan = CreateRoutine(declaration, new Scope(null, scope) { Opaque = true }, scope.Owner!, name);
            if (declaration.Body is not null) BindRoutineBody(declaration.Body, orphan, new Scope(null, scope) { Opaque = !undeclaredType }, null);
            return;
        }
        var typeScope = TypeScope(owner, scope);
        var routine = CreateRoutine(declaration, HeadingScope(owner, scope), owner, name);
        var heading = declaration.Heading;
        var key = MemberKeyOf(heading, name);
        var existing = owner.Members?.Find(key);
        // A class constructor's or a class destructor's (key not its name): its class's of its name, else none
        // (ImplicitClassSpecial).
        if (existing is not null && key != name && !existing.Exists(symbol => symbol.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            existing = null;
        if (existing is null && key != name && ImplicitClassSpecial(declaration, owner, routine, nameToken, name, scope, typeScope))
            return;
        bool given = heading.Parameters is not null || heading.ReturnType is not null;
        var found = FindDeclaration(DeclarationsInOrder(owner, key, existing), routine, given);
        RoutineSymbol? match = null;
        bool classDiffers = false, headingSkipped = false;
        if (found is null)
        {
            // An operator's name nothing has (a class's class operator, which the parser read as a field's name, E2123): E2003
            // at the token after it, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2123 for a Class's class operator, as
            // dcc64", its probes: class operator TX.Add followed by its parameters, its result's colon or its semicolon), before
            // the parser's error forced there (below).
            if (existing is null && routine.RoutineKind == RoutineKind.Operator && NextToken(heading.Name) is { } afterName)
            {
                var span = TokenSpanAfter(nameToken, afterName);
                beforeSyntaxErrorHere = true;
                try
                {
                    Report(BindingErrors.UndeclaredIdentifier(nameToken.Source, span, name));
                }
                finally
                {
                    beforeSyntaxErrorHere = false;
                }
            }
            else if (existing is null)
                Report(nameToken, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, name));
            else if (Pending(existing, declaration).Count == 0 && existing.Any(e => e is RoutineSymbol { IsAbstract: true }))
                Report(nameToken, (s, t) => BindingErrors.AbstractMethodDefined(s, t, AbstractMethodName(routine, name)));
            // A name only a member other than a method declares, of a heading with its parameters: E2037 where dcc64 37.0 has
            // read the parenthesis, from where its flood control counts (TO-DO-PAS "Native Pascal: What dcc64 Reads After a
            // Broken Property Index List", its probes: each token of the heading on a line of its own).
            else if (!existing.Exists(symbol => symbol is RoutineSymbol) && HeadingParenthesis(heading) is { } parenthesis)
            {
                // Before the parser's error forced at the parenthesis where var or const starts the second parameter (below),
                // which its parameters are skipped from.
                beforeSyntaxErrorHere = heading.Parameters is null;
                try
                {
                    Reading(parenthesis, () => Report(nameToken, (s, t) => BindingErrors.DeclarationDiffers(s, t, name)));
                }
                finally
                {
                    beforeSyntaxErrorHere = false;
                }
                // dcc64 then skips up to the first semicolon among the parameters and reads the name after it as a directive,
                // E2070 "Unknown directive" there, the token after it "Declaration expected", by its rule for errors close
                // together, the rest of the heading and its directives skipped (function TC.GetP(S: ShortString; N: Integer):
                // Integer;: E2070 'N', inline after it no E1030).
                if (FieldNamedDirective(heading) is { } directive)
                {
                    Report(directive.Identifier, (s, t) => AsterErrors.UnknownDirective(s, t, directive.Identifier.Text));
                    if (NextToken(directive) is { IsMissing: false } after)
                        Report(after, (s, t) => AsterErrors.Expected(s, t, "Declaration", DescribeToken(after)));
                    headingSkipped = true;
                }
            }
            else ReportDiffers(heading, nameToken, name);
            // Its parameter list, which dcc64 37.0 does not read as the heading's: "';' expected" at its parenthesis, the
            // tokens from there skipped up to the heading's semicolon, or to a const or var among the parameters, which then
            // begins the routine's local declarations (procedure TX.Foo(const L, R: TX); a section of constants, "'=' expected
            // but ',' found"; TO-DO-PAS "Native Pascal: A class operator's const Read as a const Section, as dcc64", its probes;
            // the parser's ParseRoutineHeading). Its body is bound as below. So too where a member other than a method has the
            // name and the second parameter starts with var or const, the error there left out within 10 columns of the E2037
            // (function TC.GetP(S: ShortString; var N: Integer): Integer;: "';' expected but ')' found", "Type expected" at
            // the begin; TO-DO-PAS "Native Pascal: What dcc64 Still Reads Otherwise After a Broken Property Index List", its
            // probes).
            if ((existing is null || !existing.Exists(symbol => symbol is RoutineSymbol) && SecondParameterSection(heading))
                && heading.Parameters is { OpenToken: { IsMissing: false, Kind: SyntaxKind.OpenParenToken } open })
                compilation.ForceError(open, "';'");
        }
        else
        {
            bool same = !given || SameHeading(found, routine);
            // A procedure's heading in the short form for a function, or a function's for a procedure (procedure TC.E; of
            // function E: Integer, class procedure TC.H; of class function H: Integer), is E2037 so too, implementing nothing,
            // its body bound as the declaration's without the type's members (TO-DO-PAS "Native Pascal: What Section 16, Items
            // 38 and 50 Still List After an Error, as dcc64", its probes: Result := 'a' E2010, a field E2003).
            // A constructor, a destructor or a record's Initialize or Finalize declared static (StaticSpecial) so too.
            classDiffers = found.RoutineKind is RoutineKind.Procedure or RoutineKind.Function && routine.RoutineKind is RoutineKind.Procedure or RoutineKind.Function
                && ((found.IsClassMethod || found.IsStatic) != routine.IsClassMethod || !given && found.RoutineKind != routine.RoutineKind)
                || StaticSpecial(found);
            if (!same || classDiffers) ReportDiffers(heading, nameToken, name + TypeParameterSuffix(found));
            ReportConventionDiffers(found, declaration, nameToken, name + TypeParameterSuffix(found));
            if (heading.PartialKeyword is { } partialImplKw && !found.IsPartial)
                Report(partialImplKw, (s, t) => BindingErrors.InvalidPartialMethod(s, t, found.QualifiedName,
                    "method was not declared 'partial'"));
            if (found.IsAbstract)
                Report(nameToken, (s, t) => BindingErrors.AbstractMethodDefined(s, t, AbstractMethodName(found, name)));
            else if (found.Implementation is not null)
                ReportImplementedAgain(declaration, nameToken, found);
            else if (!classDiffers && (same || found.RoutineKind == routine.RoutineKind))
            {
                match = found;
                match.Implementation = declaration;
                compilation.Reference(qualified.Right, match);
                compilation.Reference(qualified, match);
                TakeConstraints(match, routine);
            }
        }
        // inline on a method's implementation, a constructor's, a destructor's, a class operator's and a helper's method's
        // too: E1030 "Invalid compiler directive: 'INLINE'" at it, as dcc64 37.0 reports it, whether or not the declaration
        // has it (TO-DO-PAS "Native Pascal: Initialize and Finalize Operators' Directives as dcc64's", its probes).
        foreach (var directive in declaration.Directives)
            if (directive.Keyword.Is(SyntaxKind.InlineKeyword) && !headingSkipped)
                Report(directive.Keyword, (s, t) => AsterErrors.InvalidDirective(s, t, "INLINE"));
        if (declaration.Body is null) return;
        if (classDiffers)
        {
            // A second such body of a procedure's heading for a function or the other way round is bound in the first's scope,
            // as dcc64 37.0 binds it (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List After an Error, Further,
            // as dcc64", its probes): a function's Result E2004 at the token after the heading, each local of a name an earlier
            // one declared E2004 at its name (Declare, differedNames).
            bool kindDiffers = !given && found!.RoutineKind != routine.RoutineKind;
            var earlier = kindDiffers && differedBodies.TryGetValue(found!, out var names) ? names : null;
            if (earlier is not null && found!.RoutineKind == RoutineKind.Function && declaration.Body.FirstToken() is { } first)
                Report(first, (s, t) => BindingErrors.IdentifierRedeclared(s, t, "Result"));
            var outerDiffered = differedNames;
            differedNames = earlier is null ? null : (found!, earlier);
            QuietHints(TypeHints(owner), () => BindRoutineBody(declaration.Body, found!, scope, owner));
            differedNames = outerDiffered;
            if (kindDiffers && found!.Locals is { } locals)
            {
                if (earlier is null) differedBodies[found] = earlier = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var local in locals.Symbols)
                    if (local is not (ParameterSymbol or VariableSymbol { VariableKind: VariableKind.Result or VariableKind.Self })) earlier.Add(local.Name);
            }
            return;
        }
        // A method no member's name declares (E2003): its body bound as a procedure's of no parameters, without Self, Result
        // or the type's members, as dcc64 37.0 binds it (TO-DO-PAS "Native Pascal: W1002 for external's index and delayed,
        // H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It", its probes): E2003 for a parameter,
        // Result or a field named, E2025 for Exit's value. So is one whose name only a member other than a method declares
        // (E2037), a field that took the method's name (GetP after property P[S: string[5]]: Integer read GetP;, ParseProperty),
        // as dcc64 binds it (TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On as dcc64", its probes).
        if (found is null && (existing is null || !existing.Exists(symbol => symbol is RoutineSymbol)))
        {
            var undeclared = new RoutineSymbol(name, RoutineKind.Procedure, declaration) { Container = scope.Owner };
            QuietHints(TypeHints(owner), () => BindRoutineBody(declaration.Body, undeclared, scope, null));
            return;
        }
        // A heading that differs from its declaration is bound with the declaration's parameters and result (SameHeading).
        var bodyRoutine = match is not null && (!given || !SameHeading(match, routine)) ? match : routine;
        if (match is not null && TypeRelations.SameOverload(match, bodyRoutine)) TakeDeclaredTypes(match, bodyRoutine);
        if (match is not null) match.BodyRoutine = bodyRoutine;
        // Its declaration's overload, by which E2014 names its local types (TypeRelations.StatementName).
        if (match is { IsOverload: true }) bodyRoutine.IsOverload = true;
        // Its body leaves out the warnings of its type's hints, not of its own (Binder.Hints.cs).
        bool declaredInline = InlineDirective(declaration) is not null || InlineDirective(match?.Declaration) is not null;
        QuietHints(TypeHints(owner), () => BindRoutineBody(declaration.Body, bodyRoutine, typeScope, owner, declaredInline));
    }

    /// <summary>
    /// An abstract method's name in E2136 for its implementation: a class operator's after its type's ('TR.Add', 'TR.Initialize'),
    /// another method's alone ('M'), as dcc64 37.0 names them (TO-DO-PAS "Native Pascal: Initialize and Finalize Operators'
    /// Directives as dcc64's", its probes).
    /// </summary>
    static string AbstractMethodName(RoutineSymbol method, string name) => method.RoutineKind == RoutineKind.Operator ? method.QualifiedName : name;

    /// <summary>
    /// A class constructor's or a class destructor's implementation that its class's of its name does not declare (another
    /// name is E2003, as no member's; BindMethodImplementation): where the class declares a class constructor and no class
    /// destructor, dcc64 37.0 has a class destructor Destroy of its own, and where a class destructor and no class
    /// constructor, a class constructor Create; an implementation of it is E2004 'TC.Destroy@' at its body, which is bound
    /// as a class method's with the type's members in scope, with parameters E2037, its body bound as no member's (as its
    /// probes show; TO-DO-PAS "Native Pascal: Constructors and Destructors Implemented as Class Ones, and Methods After E2379,
    /// as dcc64"). False where the class has no such one.
    /// </summary>
    bool ImplicitClassSpecial(RoutineDeclarationSyntax declaration, TypeSymbol owner, RoutineSymbol routine, SyntaxToken nameToken,
        string name, Scope scope, Scope typeScope)
    {
        bool constructor = declaration.Heading.Keyword.Is(SyntaxKind.ConstructorKeyword);
        string implicitName = constructor ? "Create" : "Destroy";
        if (!name.Equals(implicitName, StringComparison.OrdinalIgnoreCase) || owner.Members is not { } members
            || members.Find(ClassSpecialKey(!constructor)) is null || members.Find(ClassSpecialKey(constructor)) is not null)
            return false;
        var body = declaration.Body;
        if (routine.Parameters.Count > 0)
        {
            ReportDiffers(declaration.Heading, nameToken, implicitName);
            var undeclared = new RoutineSymbol(name, RoutineKind.Procedure, declaration) { Container = scope.Owner };
            if (body is not null) QuietHints(TypeHints(owner), () => BindRoutineBody(body, undeclared, scope, null));
            return true;
        }
        string text = owner.QualifiedName + "." + implicitName + "@";
        Report(body?.FirstToken() ?? nameToken, (s, t) => BindingErrors.IdentifierRedeclared(s, t, text));
        if (body is not null) QuietHints(TypeHints(owner), () => BindRoutineBody(body, routine, typeScope, owner));
        return true;
    }

    /// <summary>
    /// A method implementation's type parameters given its declaration's constraints, which dcc64 37.0 applies in its body, the
    /// implementation naming none (CreateRoutine's E2029): X.Show of a T: IShow, T.Create of a T: class, constructor, B :=
    /// X of a T: TBase (TO-DO-PAS "Native Pascal: A Generic Method's Constraints in Its Implementation as dcc64's").
    /// </summary>
    static void TakeConstraints(RoutineSymbol declared, RoutineSymbol implementation)
    {
        if (declared == implementation) return;
        for (int i = 0; i < declared.TypeParameters.Count && i < implementation.TypeParameters.Count; i++)
        {
            var (from, to) = (declared.TypeParameters[i], implementation.TypeParameters[i]);
            to.Constraints = from.Constraints;
            to.BaseType = from.BaseType;
            to.Interfaces.Clear();
            to.Interfaces.AddRange(from.Interfaces);
        }
    }

    /// <summary>The type a method implementation's heading names before its method: nested types and generic types by their arity.</summary>
    TypeSymbol? ResolveMethodOwner(NameSyntax name, Scope scope)
    {
        List<Symbol>? found;
        SyntaxToken identifier;
        int arity = name is GenericNameSyntax generic ? generic.TypeArguments.Arguments.Count : 0;
        if (name is QualifiedNameSyntax qualified)
        {
            var outer = ResolveMethodOwner(qualified.Left, scope);
            if (outer is null) return null;
            identifier = IdentifierOf(qualified.Right);
            arity = qualified.Right is GenericNameSyntax g ? g.TypeArguments.Arguments.Count : 0;
            found = outer.Members?.Find(identifier.ValueText);
        }
        else
        {
            identifier = name.FirstToken()!;
            found = scope.Lookup(identifier.ValueText);
        }
        var type = found?.FirstOrDefault(s => s is TypeSymbol t && t.Arity == arity) as TypeSymbol ?? found?.FirstOrDefault(s => s is TypeSymbol) as TypeSymbol;
        if (type is null)
        {
            // A class's name reported undeclared before the class (DeclaredAfterUndeclared), as dcc64 37.0 reports it: E2004.
            bool undeclaredBefore = found is null && name is not QualifiedNameSyntax && IsUndeclared(identifier.ValueText, scope);
            // A name no scope declares before the heading's first dot (procedure TNope.M): dcc64 37.0's parser's "';' expected
            // but '.' found" there, the routine then TNope's, the rest of its heading skipped, its body bound as a routine's
            // (Parser.ParseRoutineHeading; TO-DO-PAS "Native Pascal: A Method's Implementation of a Class No Scope Declares, as
            // dcc64", its probes); the binder's E2003 in a unit's source, which the parse is not given. So too a name that names
            // no type (a constant, a variable, an enumeration's member, a routine: procedure C.M), the routine then C's, E2004 at
            // its name where it is no forward routine's implementation, the dot's error left out by the flood control after it
            // (TO-DO-PAS "Native Pascal: The Declarations dcc64 Reads After E2379 With Another Directive, a class operator or a
            // class var Section", its probes); E2004 here where the parse is not given it.
            if ((found is null && !undeclaredBefore || found is not null) && name is IdentifierNameSyntax
                && name.Parent is QualifiedNameSyntax { Dot: var dot } outerName && outerName.Left == name && compilation.ForceError(dot, "';'"))
                return null;
            Report(identifier, (s, t) => found is not null && name is QualifiedNameSyntax
                ? BindingErrors.NotATypeIdentifier(s, t, identifier.ValueText)
                : found is not null || undeclaredBefore ? BindingErrors.IdentifierRedeclared(s, t, identifier.ValueText)
                : BindingErrors.UndeclaredIdentifier(s, t, identifier.ValueText));
            return null;
        }
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Record or TypeKind.Interface or TypeKind.Helper))
        {
            Report(identifier, (s, t) => BindingErrors.RecordObjectOrClassRequired(s, t));
            return null;
        }
        compilation.Reference(name, type);
        return type;
    }

    /// <summary>
    /// The scopes a method implementation's heading sees: its type's and the enclosing types' type parameters, then the type's
    /// declaration's lookup (DeclarationScope), as dcc64 resolves the heading's types as the declaration's: a type an ancestor
    /// nests is E2003 there, as in the declaration, though the body sees it.
    /// </summary>
    static Scope HeadingScope(TypeSymbol type, Scope outer)
    {
        var chain = new List<TypeSymbol>();
        for (Symbol? current = type; current is TypeSymbol t; current = t.Container) chain.Add(t);
        var scope = outer;
        for (int i = chain.Count - 1; i >= 0; i--)
            if (chain[i].TypeParameterTable is { } parameters) scope = new Scope(parameters, scope, chain[i]);
        return new DeclarationScope(type, scope);
    }

    /// <summary>
    /// The scopes a method's body sees between its locals and the unit: its type's members and type parameters, then the enclosing
    /// types'. A nested type's method sees the enclosing types' members after the unit's own declarations (its implementation's
    /// and interface's, or the program's), before the units it uses, as dcc64 37.0 finds a name there (TO-DO-PAS "Compile VCL:
    /// The VCL's Errors in npas's Binding", its probes: StyleServices in a method of Vcl.StdCtrls' TScrollBarStyleHook.TScrollWindow
    /// is Vcl.Themes' function, not TStyleHook's instance method; a global constant, type, variable or routine of the unit before
    /// the enclosing class's member of its name, which comes before a used unit's): the unit's own scopes again before them.
    /// </summary>
    Scope TypeScope(TypeSymbol type, Scope outer)
    {
        var chain = new List<TypeSymbol>();
        for (Symbol? current = type; current is TypeSymbol t; current = t.Container) chain.Add(t);
        var scope = outer;
        if (chain.Count > 1)
        {
            for (int i = chain.Count - 1; i >= 1; i--) scope = new MemberScope(chain[i], scope) { HelperMembers = HelperMembersOf(chain[i], outer) };
            var own = new List<Scope>();
            for (Scope? current = outer; current is not null && current.Owner is UnitSymbol && current.Table is not null && current is not UsesScope; current = current.Parent)
                own.Add(current);
            for (int i = own.Count - 1; i >= 0; i--) scope = new Scope(own[i].Table, scope, own[i].Owner);
            for (int i = chain.Count - 1; i >= 1; i--)
                if (chain[i].TypeParameterTable is { } outerParameters) scope = new Scope(outerParameters, scope, chain[i]);
            if (type.TypeParameterTable is { } parameters) scope = new Scope(parameters, scope, type);
            return new MemberScope(type, scope) { HelperMembers = HelperMembersOf(type, scope) };
        }
        for (int i = chain.Count - 1; i >= 0; i--)
        {
            if (chain[i].TypeParameterTable is { } parameters) scope = new Scope(parameters, scope, chain[i]);
            scope = new MemberScope(chain[i], scope) { HelperMembers = HelperMembersOf(chain[i], scope) };
        }
        return scope;
    }

    /// <summary>
    /// A routine's body: its parameters, Result (a function's) and Self (a method's) as its first locals, then its local
    /// declarations and its block; an inline routine's calls of its nested routines checked at its end (ReportInlineNestedCalls).
    /// </summary>
    void BindRoutineBody(RoutineBodySyntax body, RoutineSymbol routine, Scope outer, TypeSymbol? selfType, bool declaredInline = false)
    {
        var locals = new SymbolTable();
        routine.Locals = locals;
        if (routine.TypeParameters.Count > 0)
        {
            var parameters = new SymbolTable();
            foreach (var parameter in routine.TypeParameters) parameters.Add(parameter);
            outer = new Scope(parameters, outer, routine);
        }
        foreach (var parameter in routine.Parameters)
        {
            SyntaxToken? token = null;
            if (parameter.Declaration is ParameterSyntax declaration)
                foreach (var name in declaration.Names)
                    if (name.Identifier.ValueText == parameter.Name) token = name.Identifier;
            if (token is not null) Declare(locals, parameter, token);
            else locals.Add(parameter);
        }
        // A function declared without its result (E2023) has a Result of no type, which dcc64 37.0 takes without an error; a
        // procedure, a constructor or a destructor declared with one (E2025, ReportProcedureResult) a Result of that type, as
        // dcc64's. So has a class operator whose heading was cut at its dot (class operator C.Add of a constant C, of a class's
        // class operator's parameter list read as an enumeration naming the class; E2037), as dcc64 37.0's (TO-DO-PAS "Native
        // Pascal: E2123 for a Class's class operator, as dcc64", its probes: Result := 'x' no error, Result.Foo E2066).
        bool cutOperator = routine.RoutineKind == RoutineKind.Operator
            && routine.Declaration is RoutineDeclarationSyntax { Heading: var cut } && IsCut(cut);
        if ((routine.ReturnType is not null || routine.RoutineKind == RoutineKind.Function || cutOperator) && locals.Find("Result") is null)
            locals.Add(new VariableSymbol("Result", VariableKind.Result, null) { Container = routine, Type = routine.ReturnType ?? errorType });
        // No Self in a class constructor's or a class destructor's body, a class's or a record's, as dcc64 37.0 declares none
        // there: Self.V := 1 is E2003 'Self', a name no scope declares (TO-DO-PAS "Native Pascal: Self in a Class Constructor or
        // Destructor, E2003 as dcc64", its probes).
        if (selfType is not null && !routine.IsStatic && routine is not { IsClassMethod: true, RoutineKind: RoutineKind.Constructor or RoutineKind.Destructor })
        {
            // Self is the object; in a helper's method the value of the type it extends; in a class method the class.
            var self = selfType.TypeKind == TypeKind.Helper && selfType.ElementType is { } extended ? extended : selfType;
            if (routine.IsClassMethod && self.TypeKind == TypeKind.Class) self = ClassReferenceTo(self);
            locals.Add(new VariableSymbol("Self", VariableKind.Self, null) { Container = routine, Type = self });
        }
        var scope = new Scope(locals, outer, routine);
        var outerRoutine = routineBeingBound;
        routineBeingBound = routine;
        if (selfType is { IsObject: true }) CheckObjectMethodNames(body, routine);
        BindDeclarations(body.Declarations, scope, routine, Section.Local);
        int outerLoops = loopDepth;
        loopDepth = 0;
        bool outerSilent = silentToRoutineEnd;
        silentToRoutineEnd = false;
        BlockCallingVirtuals(body.Block, () => BindStatement(body.Block, new Scope(new SymbolTable(), scope)));
        // The calls of HNIR constructors on Self, a constructor's of its parent where its class has a C# ancestor (Binder.Views.cs).
        CheckConstruction(body, routine);
        // The inherited calls of HNIR's destructors, at a destructor's end only (Binder.Views.cs).
        CheckDestruction(body, routine);
        // What is reported at the routine's end comes after the main source's syntax errors in it (ReadTo), the end of file's
        // where its block's end is missing (ReadThroughMissingEnd); E2074 for its labels never set first.
        if (body.Source is { } source) ReadTo(source, body.Span.End - 1);
        ReadThroughMissingEnd(body.Block);
        ReportLabelsNotSet(routine);
        // E2555 for a record's Self or a function's Result an anonymous method captured without naming it, at the block's end (Binder.Bodies.cs).
        EndOfRoutine(body, routine);
        HintZeroTimeWhiles(body.Block);
        HintValueFlow(body, routine);
        if (declaredInline) ReportInlineNestedCalls(body, routine);
        silentToRoutineEnd = outerSilent;
        loopDepth = outerLoops;
        routineBeingBound = outerRoutine;
        CheckLocalPendingBodies(routine);
    }
}

