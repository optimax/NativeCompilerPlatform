// The debug data of the program's variables (debug information's part 3: Documents/architecture/native-debug-info-v1-draft.md,
// sections 4.2, 4.6 and 9): what a debugger shows of each source variable (VariableDebug), its source name (X for the local
// X$2), where it is declared, for its line, and the source range in which its name is visible, null for the whole function. A
// var section's local, a parameter, Self and Result are visible in the whole function; an inline variable in its block
// (InlineScope), a for var loop's variable in its loop, an exception handler's variable in its handler. The frontend's own locals
// and parameters (its temporaries, an open array's or an open string's High, an old-style object's $constructed) have none. A
// variable an anonymous method or a nested routine captures lives in its routine's frame (Lowerer.Closures.cs), and is shown
// through what holds the frame: the frame's local ($frame) and the frame a function is given ($given), each by its own name and
// holding the frame's variables under their own names (VariableDebug.Held, the draft's sections 4.2 and 5.7), but those the frame
// holds the place's address of; a parameter or Result that its own function's frame holds a copy of is described by the copy
// only, since the code uses the copy. Under {$L-}, Delphi's switch of local symbols, and under {$D-}, under which Delphi ignores
// $L, a routine's variables are not described (DescribesVariables), as the routine's first token has them; its lines are, since
// HNIR has no switch for a function's lines (the draft's section 11).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>A method's Self as a debugger shows it: visible in the whole function, declared nowhere.</summary>
    static readonly VariableDebug SelfDebug = new("Self", null, null);

    /// <summary>A function's Result as a debugger shows it: visible in the whole function, declared nowhere.</summary>
    static readonly VariableDebug ResultDebug = new("Result", null, null);

    /// <summary>
    /// Whether the variables of what is compiled at a node are described: under {$D+} and {$L+}, Delphi's defaults, as the
    /// node's first token has them; {$L-} leaves out local symbols, and so does {$D-}, under which Delphi ignores $L.
    /// </summary>
    static bool DescribesVariables(SyntaxNode? at) => at?.FirstToken()?.Settings is not { } settings || settings.IsOn('D') && settings.IsOn('L');

    /// <summary>
    /// A local's debug data in the function being lowered, null where its variables are not described: its source name and
    /// its name's span; visible in its block for an inline variable (InlineScope), in its loop for a for var loop's, in its
    /// handler for an exception handler's, in the whole function for a var section's.
    /// </summary>
    VariableDebug? LocalDebug(VariableSymbol variable)
    {
        if (!current.Described) return null;
        return variable.Declaration switch
        {
            VarDeclarationSyntax declared => DebugOf(variable.Name, NameSpan(declared.Names, variable.Name) ?? SpanOf(declared), null),
            InlineVarStatementSyntax inline => DebugOf(variable.Name, NameSpan(inline.Names, variable.Name) ?? SpanOf(inline), InlineScope(inline)),
            ForStatementSyntax loop => DebugOf(variable.Name, TokenSpan(loop.Variable), SpanOf(loop)),
            ForInStatementSyntax loop => DebugOf(variable.Name, TokenSpan(loop.Variable), SpanOf(loop)),
            ExceptionHandlerSyntax handler => DebugOf(variable.Name, handler.Identifier is { } name ? TokenSpan(name) : SpanOf(handler), SpanOf(handler)),
            _ => DebugOf(variable.Name, SpanOf(variable.Declaration), null),
        };
    }

    /// <summary>A parameter's debug data in the function being lowered, null where its variables are not described: its source name and its name's span, the whole function its scope.</summary>
    VariableDebug? ParameterDebug(ParameterSymbol parameter) =>
        !current.Described ? null
        : DebugOf(parameter.Name, parameter.Declaration is ParameterSyntax declared ? NameSpan(declared.Names, parameter.Name) ?? SpanOf(declared) : SpanOf(parameter.Declaration), null);

    /// <summary>Result's debug data in the function being lowered: none where its variables are not described, or where a nested routine uses it, which its frame holds then.</summary>
    VariableDebug? ResultLocalDebug() => current.Described && current.Owner?.CapturedResult is null ? ResultDebug : null;

    /// <summary>
    /// The debug data of a frame's local ($frame) or of the frame a function is given ($given), null where its variables are
    /// not described: its own name, visible in the whole function, holding the frame's variables (HeldBy).
    /// </summary>
    VariableDebug? FrameDebug(string name, ClosureOwner owner, Closures closures, bool given) =>
        current.Described ? new VariableDebug(name, null, null) { Held = HeldBy(owner, closures, given) } : null;

    /// <summary>
    /// The variables a frame holds, which a debugger shows under their own names through what holds the frame (VariableDebug.Held;
    /// the draft's sections 4.2 and 5.7): each captured local, parameter and Result in its field, as its own debug data has it, but
    /// one whose place's address the field holds (CapturedByAddress), which its routine describes in its own place; in a function
    /// given the frame, visible in the whole function, and the method's Self there as Self where the function has none of its own.
    /// The frames around it are not followed: CodeView reaches a variable through one pointer only, so theirs show through outer$.
    /// </summary>
    ImmutableArray<HeldVariable> HeldBy(ClosureOwner owner, Closures closures, bool given)
    {
        var held = ImmutableArray.CreateBuilder<HeldVariable>();
        foreach (var (key, field) in owner.Fields)
        {
            VariableDebug? debug = key switch
            {
                _ when ReferenceEquals(key, CapturedSelf) => given && current.SelfName is null && !closures.SelfByAddress ? SelfDebug : null,
                VariableSymbol { VariableKind: VariableKind.Result } => ResultDebug,
                VariableSymbol { VariableKind: VariableKind.Local } local when !CapturedByAddress(local, closures) => LocalDebug(local),
                ParameterSymbol parameter when !CapturedByAddress(parameter, closures) => ParameterDebug(parameter),
                _ => null,
            };
            if (debug is not null) held.Add(new HeldVariable(field, given ? debug with { Scope = null } : debug));
        }
        return held.ToImmutable();
    }

    /// <summary>
    /// The parameters of the function being lowered with their debug data, where its variables are described: each parameter
    /// symbol's (ParameterDebug), but one its own frame holds a copy of, which the frame's local shows; Self; and the frame it
    /// is given ($given, FrameDebug). An open array's or an open string's High has none.
    /// </summary>
    ImmutableArray<Parameter> WithDebug(ImmutableArray<Parameter> parameters, IReadOnlyList<ParameterSymbol> symbols)
    {
        if (!current.Described) return parameters;
        var debugs = new Dictionary<string, VariableDebug>(StringComparer.Ordinal);
        foreach (var symbol in symbols)
            if (current.TryGetName(symbol, out var name) && !HeldByOwnFrame(symbol) && ParameterDebug(symbol) is { } debug) debugs[name] = debug;
        if (current.SelfName is { } self) debugs[self] = SelfDebug;
        if (current.GivenName is { } given && current.Owner?.Given is { } owner && current.Closures is { } closures && FrameDebug("$given", owner, closures, given: true) is { } frame)
            debugs[given] = frame;
        return [.. parameters.Select(p => debugs.TryGetValue(p.Name, out var debug) ? p with { Debug = debug } : p)];
    }

    /// <summary>Whether the function being lowered keeps a parameter in its own frame, as a copy the code uses from the start, not as its place's address.</summary>
    bool HeldByOwnFrame(ParameterSymbol parameter) =>
        current.Closures is { } closures && CapturedOwner(parameter) is { } owner && owner == current.Owner && !CapturedByAddress(parameter, closures);

    /// <summary>
    /// The block an inline variable's name is visible in, as the binder scopes it (Binder.Bodies.cs): its begin … end, its repeat
    /// loop, its try statement's statements, its except clause's statements or its else's, its finally's, its exception handler, or
    /// its unit's initialization or finalization section; null where none is around it.
    /// </summary>
    static H.SourceSpan? InlineScope(SyntaxNode statement)
    {
        SyntaxNode child = statement;
        for (var node = statement.Parent; node is not null; child = node, node = node.Parent)
            switch (node)
            {
                case CompoundStatementSyntax or RepeatStatementSyntax or FinallyClauseSyntax or ExceptionHandlerSyntax or InitializationSectionSyntax
                    or FinalizationSectionSyntax:
                    return SpanOf(node);
                case TryStatementSyntax tried:
                    return Between(tried.TryKeyword, tried.Statements.LastToken());
                case ExceptClauseSyntax except:
                    return ReferenceEquals(child, except.ElseStatements) && except.ElseKeyword is { } otherwise ? Between(otherwise, except.LastToken()) : SpanOf(except);
            }
        return null;
    }

    /// <summary>A variable's debug data, its scope left out where it does not contain its declaration's start in the same document (a block that ends in an include file).</summary>
    static VariableDebug DebugOf(string name, H.SourceSpan? declared, H.SourceSpan? scope) =>
        new(name, declared, scope is { } s && declared is { } d && (s.Document != d.Document || d.Start < s.Start || d.Start >= s.Start + Math.Max(s.Length, 1)) ? null : scope);

    /// <summary>The span of the name of a declaration's names that is the symbol's; null where none is.</summary>
    static H.SourceSpan? NameSpan(SeparatedSyntaxList<IdentifierNameSyntax> names, string name)
    {
        for (int i = 0; i < names.Count; i++)
            if (names[i].Identifier.ValueText == name) return SpanOf(names[i]);
        return null;
    }

    /// <summary>A token's span.</summary>
    static H.SourceSpan TokenSpan(SyntaxToken token) => new(token.Source.Path, token.Position, token.Text.Length);

    /// <summary>The span from a token's start to another's end, in the first's source; the first token's where the last is none, in another source or before it.</summary>
    static H.SourceSpan Between(SyntaxToken first, SyntaxToken? last) =>
        last is not null && last.Source == first.Source && last.Position >= first.Position
            ? new(first.Source.Path, first.Position, last.Position + last.Text.Length - first.Position) : TokenSpan(first);
}
