// Macros (6.10.3): their definitions, and their expansion by Prosser's algorithm. Each token carries the macros it is not to be
// expanded as again (HideSet); a macro's result goes back before the tokens that follow and is read again with them.
using System.Globalization;
using System.Text;
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;

namespace NativeC.Caesar;

public sealed partial class Preprocessor
{
    sealed class Macro(string name, string[]? parameters, bool variadic, List<SyntaxToken> body, bool builtin = false)
    {
        public readonly string Name = name;
        /// <summary>A function-like macro's parameters, __VA_ARGS__ the last of a variadic one's; null for an object-like macro.</summary>
        public readonly string[]? Parameters = parameters;
        public readonly bool Variadic = variadic;
        public readonly List<SyntaxToken> Body = body;
        /// <summary>One whose value depends on where it is: __FILE__, __LINE__, __COUNTER__, and the operator _Pragma.</summary>
        public readonly bool Builtin = builtin;

        public int Parameter(SyntaxToken token)
        {
            if (Parameters is null || token.Kind != SyntaxKind.IdentifierToken) return -1;
            for (int i = 0; i < Parameters.Length; i++)
                if (Parameters[i] == token.ValueText) return i;
            return -1;
        }
    }

    // Where expansion reads tokens: those put back, the next last, then the files, where it reads them.
    sealed class Input(bool files)
    {
        public readonly List<SyntaxToken> Pending = new();
        public readonly bool Files = files;

        public void PutBack(List<SyntaxToken> tokens)
        {
            for (int i = tokens.Count - 1; i >= 0; i--) Pending.Add(tokens[i]);
        }
    }

    readonly Dictionary<string, Macro> macros = new(StringComparer.Ordinal);
    readonly Input input;
    // The files' tokens that macros' uses took since the last token read, as the next one's trivia.
    readonly List<SyntaxTrivia> used = new();
    int counter;

    public bool IsDefined(string name) => macros.ContainsKey(name) || name == "__has_include";

    void Predefine()
    {
        foreach (var name in new[] { "__FILE__", "__LINE__", "__COUNTER__", "_Pragma" }) macros[name] = new Macro(name, null, false, [], builtin: true);
        DefineText("__DATE__", "\"" + options.Date + "\"");
        DefineText("__TIME__", "\"" + options.Time + "\"");
        for (int i = 0; i < options.Macros.Count; i++) DefineText(options.Macros[i].Name, options.Macros[i].Body);
    }

    void DefineText(string name, string body)
    {
        var source = new SourceText("#define " + name + " " + body, "<command line>");
        Define(DirectiveTokens(new Frame(source, new Lexer(source, diagnostics), ""), [], out _));
    }

    void Define(List<SyntaxToken> tokens)
    {
        if (tokens.Count < 2 || SyntaxKind.IdentifierToken != tokens[1].Kind) { Report(DiagnosticIds.BadMacro, "#define needs a macro's name", tokens[^1]); return; }
        var name = tokens[1];
        if (name.ValueText is "defined" or "__has_include") { Report(DiagnosticIds.BadMacro, $"'{name.ValueText}' cannot be a macro", name); return; }
        int at = 2;
        string[]? parameters = null;
        bool variadic = false;
        // A ( right after the name, no space between, starts the parameters.
        if (at < tokens.Count && tokens[at].Kind == SyntaxKind.OpenParenToken && !tokens[at].SpaceBefore)
        {
            var names = new List<string>();
            at++;
            bool closed = at < tokens.Count && tokens[at].Kind == SyntaxKind.CloseParenToken;
            while (!closed)
            {
                if (at >= tokens.Count) break;
                var parameter = tokens[at++];
                if (parameter.Kind == SyntaxKind.DotDotDotToken) { variadic = true; names.Add("__VA_ARGS__"); }
                else if (parameter.Kind == SyntaxKind.IdentifierToken && !names.Contains(parameter.ValueText) && parameter.ValueText != "__VA_ARGS__") names.Add(parameter.ValueText);
                else { Report(DiagnosticIds.BadMacro, $"unexpected '{parameter.ValueText}' in a macro's parameters", parameter); return; }
                if (at >= tokens.Count) break;
                closed = tokens[at].Kind == SyntaxKind.CloseParenToken;
                if (!closed && (variadic || tokens[at].Kind != SyntaxKind.CommaToken)) { Report(DiagnosticIds.BadMacro, $"unexpected '{tokens[at].ValueText}' in a macro's parameters", tokens[at]); return; }
                if (!closed) at++;
            }
            if (!closed) { Report(DiagnosticIds.BadMacro, "a macro's parameters need a ')'", tokens[^1]); return; }
            at++;
            parameters = names.ToArray();
        }
        var body = tokens.GetRange(at, tokens.Count - at);
        var macro = new Macro(name.ValueText, parameters, variadic, body);
        for (int i = 0; i < body.Count; i++)
        {
            if (body[i].Kind == SyntaxKind.HashHashToken && (i == 0 || i == body.Count - 1)) { Report(DiagnosticIds.BadMacro, "'##' cannot start or end a macro", body[i]); return; }
            if (parameters is not null && body[i].Kind == SyntaxKind.HashToken && (i == body.Count - 1 || macro.Parameter(body[i + 1]) < 0))
            {
                Report(DiagnosticIds.BadMacro, "'#' in a macro needs a parameter after it", body[i]);
                return;
            }
            if (!variadic && body[i].ValueText == "__VA_ARGS__") { Report(DiagnosticIds.BadMacro, "'__VA_ARGS__' is only for a macro with '...'", body[i]); return; }
        }
        if (macros.TryGetValue(macro.Name, out var before) && !Same(before, macro))
            Report(DiagnosticIds.MacroRedefined, $"the macro '{macro.Name}' is defined again, differently", name, DiagnosticSeverity.Warning);
        macros[macro.Name] = macro;
    }

    static bool Same(Macro a, Macro b)
    {
        if (a.Builtin || a.Body.Count != b.Body.Count || a.Variadic != b.Variadic || a.Parameters?.Length != b.Parameters?.Length) return false;
        for (int i = 0; i < (a.Parameters?.Length ?? 0); i++)
            if (a.Parameters![i] != b.Parameters![i]) return false;
        for (int i = 0; i < a.Body.Count; i++)
            if (a.Body[i].ValueText != b.Body[i].ValueText || i > 0 && a.Body[i].SpaceBefore != b.Body[i].SpaceBefore) return false;
        return true;
    }

    // The next token as it stands, null at the end of a list. A file's EndOfFileToken comes again for as long as it is asked.
    SyntaxToken? Take(Input from)
    {
        if (from.Pending.Count > 0)
        {
            var token = from.Pending[^1];
            from.Pending.RemoveAt(from.Pending.Count - 1);
            return token;
        }
        return from.Files ? ReadFile() : null;
    }

    // The next token that no macro expands further.
    SyntaxToken? Next(Input from)
    {
        while (true)
        {
            var token = Take(from);
            if (token is null || token.Kind != SyntaxKind.IdentifierToken || !macros.TryGetValue(token.ValueText, out var macro)
                || HideSet.Contains(token.Hidden, macro.Name) || !Expanded(from, token, macro)) return token;
        }
    }

    /// <summary>A list of tokens with its macros expanded, by itself: an argument, a directive's rest.</summary>
    List<SyntaxToken> Expand(List<SyntaxToken> tokens)
    {
        var alone = new Input(false);
        alone.PutBack(tokens);
        var expanded = new List<SyntaxToken>(tokens.Count);
        while (Next(alone) is { } token) expanded.Add(token);
        return expanded;
    }

    // A file's token that a macro's use takes: its text and trivia go to the next token's trivia.
    void Use(Input from, SyntaxToken token)
    {
        if (!from.Files || token.Expansion is not null) return;
        used.AddRange(token.LeadingTrivia);
        used.Add(new SyntaxTrivia(SyntaxKind.MacroUseTrivia, token.Text, token.Position, token.Source));
        used.AddRange(token.TrailingTrivia);
    }

    // Expands a macro's use into the input; false where a function-like macro's name has no ( after it, and stands for itself.
    bool Expanded(Input from, SyntaxToken name, Macro macro)
    {
        var expansion = name.Expansion ?? new MacroExpansion(macro.Name, name.Source, name.Span);
        if (macro.Builtin) return Builtin(from, name, expansion);
        var hidden = name.Hidden;
        List<List<SyntaxToken>>? arguments = null;
        if (macro.Parameters is not null)
        {
            var open = Take(from);
            if (open is null || open.Kind != SyntaxKind.OpenParenToken)
            {
                if (open is not null) from.Pending.Add(open);
                return false;
            }
            Use(from, name);
            Use(from, open);
            arguments = Arguments(from, macro, name, expansion, out var close);
            if (close is null) return true;
            hidden = HideSet.Intersection(name.Hidden, close.Hidden);
            if (!Counted(macro, arguments, name)) return true;
        }
        else Use(from, name);
        from.PutBack(Substituted(macro, arguments, new HideSet(macro.Name, hidden), expansion, name.SpaceBefore));
        return true;
    }

    // A macro's arguments, up to its ), which is null where there is none.
    List<List<SyntaxToken>> Arguments(Input from, Macro macro, SyntaxToken name, MacroExpansion expansion, out SyntaxToken? close)
    {
        var arguments = new List<List<SyntaxToken>> { new() };
        int depth = 0;
        while (true)
        {
            close = Take(from);
            if (close is null || close.Kind == SyntaxKind.EndOfFileToken)
            {
                Report(DiagnosticIds.MacroArguments, $"the arguments of the macro '{macro.Name}' have no ')'", name);
                if (close is not null) from.Pending.Add(close);
                close = null;
                return arguments;
            }
            Use(from, close);
            if (close.Kind == SyntaxKind.CloseParenToken && depth-- == 0) return arguments;
            if (close.Kind == SyntaxKind.OpenParenToken) depth++;
            if (close.Kind == SyntaxKind.CommaToken && depth == 0 && !(macro.Variadic && arguments.Count == macro.Parameters!.Length)) arguments.Add(new());
            else arguments[^1].Add(close.With(leading: [], trailing: [], expansion: close.Expansion ?? expansion));
        }
    }

    // Whether a use has as many arguments as the macro takes; those that may be left out are added, empty.
    bool Counted(Macro macro, List<List<SyntaxToken>> arguments, SyntaxToken name)
    {
        int wanted = macro.Parameters!.Length;
        if (wanted == 0 && arguments.Count == 1 && arguments[0].Count == 0) { arguments.Clear(); return true; }
        if (macro.Variadic && arguments.Count == wanted - 1) arguments.Add(new());
        if (arguments.Count == wanted) return true;
        Report(DiagnosticIds.MacroArguments, $"the macro '{macro.Name}' takes {(macro.Variadic ? $"at least {wanted - 1}" : wanted)} arguments, not {arguments.Count}", name);
        return false;
    }

    // A macro's body with its arguments in place of its parameters, # and ## carried out.
    List<SyntaxToken> Substituted(Macro macro, List<List<SyntaxToken>>? arguments, HideSet hidden, MacroExpansion expansion, bool spaceBefore)
    {
        var body = macro.Body;
        // A null is an argument without tokens beside a ##, the standard's placemarker.
        var result = new List<SyntaxToken?>();
        var expanded = arguments is null ? null : new List<SyntaxToken>?[arguments.Count];
        bool paste = false;
        void Add(SyntaxToken? token)
        {
            if (!paste) { result.Add(token); return; }
            paste = false;
            var left = result[^1];
            result.RemoveAt(result.Count - 1);
            if (left is null || token is null) result.Add(left ?? token);
            else Pasted(left, token, result);
        }
        for (int i = 0; i < body.Count; i++)
        {
            var token = body[i];
            if (token.Kind == SyntaxKind.HashHashToken) { paste = true; continue; }
            if (token.Kind == SyntaxKind.HashToken && arguments is not null)
            {
                Add(Stringized(token, arguments[macro.Parameter(body[++i])]));
                continue;
            }
            int parameter = arguments is null ? -1 : macro.Parameter(token);
            if (parameter < 0) { Add(token); continue; }
            bool beforePaste = i + 1 < body.Count && body[i + 1].Kind == SyntaxKind.HashHashToken;
            // `, ## __VA_ARGS__`, which GNU C defines and much code uses: the comma goes where there are no variable arguments,
            // and is not pasted where there are.
            bool comma = paste && macro.Variadic && parameter == macro.Parameters!.Length - 1 && result[^1] is { Kind: SyntaxKind.CommaToken };
            var argument = arguments![parameter];
            if (comma)
            {
                paste = false;
                if (argument.Count == 0) { result.RemoveAt(result.Count - 1); result.Add(null); continue; }
            }
            if (!(paste || beforePaste) || comma && !beforePaste) argument = expanded![parameter] ??= Expand(argument);
            if (argument.Count == 0) { Add(null); continue; }
            for (int k = 0; k < argument.Count; k++) Add(k == 0 ? argument[0].With(spaceBefore: token.SpaceBefore) : argument[k]);
        }
        var tokens = new List<SyntaxToken>(result.Count);
        for (int i = 0; i < result.Count; i++)
            if (result[i] is { } token)
                tokens.Add(token.With(leading: [], trailing: [], expansion: expansion, hidden: HideSet.Union(token.Hidden, hidden), spaceBefore: tokens.Count == 0 ? spaceBefore : token.SpaceBefore));
        return tokens;
    }

    // Two tokens as one (##); where they make none, an error, and both.
    void Pasted(SyntaxToken left, SyntaxToken right, List<SyntaxToken?> result)
    {
        var source = new SourceText(left.ValueText + right.ValueText, left.Source.Path);
        var ignored = new List<CaesarDiagnostic>();
        var lexer = new Lexer(source, ignored, 0, source.Length);
        var token = lexer.Read([]);
        if (ignored.Count > 0 || token.Text.Length != source.Length || token.Kind == SyntaxKind.BadToken)
        {
            Report(DiagnosticIds.BadPaste, $"'##' makes no token of '{left.ValueText}' and '{right.ValueText}'", left);
            result.Add(left);
            result.Add(right);
            return;
        }
        result.Add(token.With(hidden: HideSet.Intersection(left.Hidden, right.Hidden), spaceBefore: left.SpaceBefore));
    }

    // An argument as a string (#): its tokens' spellings, one space where there was any, and quotes and backslashes in its literals escaped.
    static SyntaxToken Stringized(SyntaxToken hash, List<SyntaxToken> argument)
    {
        var builder = new StringBuilder("\"");
        for (int i = 0; i < argument.Count; i++)
        {
            if (i > 0 && argument[i].SpaceBefore) builder.Append(' ');
            bool literal = argument[i].Kind is SyntaxKind.StringLiteralToken or SyntaxKind.CharacterLiteralToken;
            foreach (char c in argument[i].ValueText)
            {
                if (literal && c is '"' or '\\') builder.Append('\\');
                builder.Append(c);
            }
        }
        return Made(SyntaxKind.StringLiteralToken, builder.Append('"').ToString(), hash);
    }

    static SyntaxToken Made(SyntaxKind kind, string text, SyntaxToken at) => new(kind, text, text, at.Position, at.Source) { SpaceBefore = at.SpaceBefore };

    bool Builtin(Input from, SyntaxToken name, MacroExpansion expansion)
    {
        if (name.ValueText == "_Pragma") return PragmaOperator(from, name);
        Use(from, name);
        var frame = frames.Peek();
        var made = name.ValueText switch
        {
            "__LINE__" => Made(SyntaxKind.NumberToken, (expansion.Source.GetLinePosition(expansion.Span.Start).Line + 1
                + (ReferenceEquals(expansion.Source, frame.Source) ? frame.LineDelta : 0)).ToString(CultureInfo.InvariantCulture), name),
            "__FILE__" => Made(SyntaxKind.StringLiteralToken, "\"" + frame.Name.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"", name),
            _ => Made(SyntaxKind.NumberToken, counter++.ToString(CultureInfo.InvariantCulture), name),
        };
        from.Pending.Add(made.With(expansion: expansion, spaceBefore: name.SpaceBefore));
        return true;
    }

    // _Pragma("text") (6.10.9): the string's text carried out as a #pragma's.
    bool PragmaOperator(Input from, SyntaxToken name)
    {
        var open = Take(from);
        if (open is null || open.Kind != SyntaxKind.OpenParenToken)
        {
            if (open is not null) from.Pending.Add(open);
            return false;
        }
        var text = Take(from);
        var close = text is null ? null : Take(from);
        Use(from, name);
        Use(from, open);
        if (text is not null && text.Kind != SyntaxKind.EndOfFileToken) Use(from, text);
        if (close is not null && close.Kind != SyntaxKind.EndOfFileToken) Use(from, close);
        if (text is not { Kind: SyntaxKind.StringLiteralToken } || close is not { Kind: SyntaxKind.CloseParenToken })
        {
            Report(DiagnosticIds.BadDirective, "_Pragma takes one string", name);
            return true;
        }
        var spelling = text.ValueText;
        int quote = spelling.IndexOf('"');
        spelling = spelling[(quote + 1)..^1].Replace("\\\"", "\"").Replace("\\\\", "\\");
        var source = new SourceText("#pragma " + spelling, name.Location.Source.Path);
        var tokens = DirectiveTokens(new Frame(source, new Lexer(source, diagnostics), ""), [], out _);
        Pragma(tokens, 1, frames.Peek().Source);
        return true;
    }
}
