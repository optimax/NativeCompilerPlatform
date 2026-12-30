// The preprocessor (6.10): it reads the lexer's tokens, carries out the directives between them, expands macros, and gives the tokens the
// parser reads, identifiers matched with keywords and literals given values. What it takes away stays as trivia of the next
// token: a directive, text a conditional leaves out, and each token of a macro's use. This file reads files and directives;
// Preprocessor.Macros.cs expands, Preprocessor.Conditions.cs evaluates #if.
using System.Globalization;
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;

namespace NativeC.Caesar;

public sealed partial class Preprocessor
{
    /// <summary>How deep files may include one another; the standard asks for 15.</summary>
    public const int MaxIncludeDepth = 200;

    sealed class Conditional(SourceText source, TextSpan span)
    {
        public readonly SourceText Source = source;
        public readonly TextSpan Span = span;
        /// <summary>Whether a group of it was taken, and whether its #else was read.</summary>
        public bool Taken, ElseSeen;
    }

    sealed class Frame(SourceText source, Lexer lexer, string folder)
    {
        public readonly SourceText Source = source;
        public readonly Lexer Lexer = lexer;
        public readonly string Folder = folder;
        public readonly Stack<Conditional> Conditionals = new();
        // What #line changed: the difference to the file's own lines, and the name.
        public int LineDelta;
        public string Name = source.Path;
    }

    readonly ParseOptions options;
    readonly List<CaesarDiagnostic> diagnostics = new();
    readonly Stack<Frame> frames = new();
    readonly HashSet<string> once = new(StringComparer.Ordinal);
    readonly Dictionary<string, SourceText?> files = new(StringComparer.Ordinal);
    readonly List<SourceText> sources = new();
    readonly Stack<int> packs = new();
    int pack;

    public Preprocessor(SourceText source, ParseOptions options)
    {
        this.options = options;
        input = new Input(true);
        Predefine();
        sources.Add(source);
        Enter(source);
    }

    /// <summary>The lexer's and the preprocessor's diagnostics so far, in the order they were found.</summary>
    public IReadOnlyList<CaesarDiagnostic> Diagnostics => diagnostics;
    /// <summary>The source and each file it included, each once, in the order they were first read.</summary>
    public IReadOnlyList<SourceText> Sources => sources;

    /// <summary>Adds the parser's diagnostic after those found so far.</summary>
    internal void Add(CaesarDiagnostic diagnostic) => diagnostics.Add(diagnostic);

    void Report(string id, string message, SourceText source, TextSpan span, DiagnosticSeverity severity = DiagnosticSeverity.Error)
    {
        var diagnostic = new CaesarDiagnostic(id, severity, message, source, span);
        if (diagnostics.Count == 0 || diagnostics[^1] != diagnostic) diagnostics.Add(diagnostic);
    }

    void Report(string id, string message, SyntaxToken at, DiagnosticSeverity severity = DiagnosticSeverity.Error) =>
        Report(id, message, at.Location.Source, at.Location.Span, severity);

    void Enter(SourceText source) =>
        frames.Push(new Frame(source, new Lexer(source, diagnostics), Path.GetDirectoryName(source.Path) ?? ""));

    /// <summary>The next token of the program; EndOfFileToken, again and again, at the end.</summary>
    public SyntaxToken Read()
    {
        var token = Next(input)!;
        if (used.Count > 0)
        {
            var leading = new List<SyntaxTrivia>(used);
            leading.AddRange(token.LeadingTrivia);
            used.Clear();
            token = token.With(leading: leading.ToArray());
        }
        return Finished(token);
    }

    // Translation phase 7: a preprocessing token as a token.
    SyntaxToken Finished(SyntaxToken token)
    {
        switch (token.Kind)
        {
            case SyntaxKind.IdentifierToken:
                var keyword = SyntaxFacts.KeywordKind(token.ValueText);
                return keyword == SyntaxKind.IdentifierToken && pack == 0 ? token : token.With(keyword, pack: pack);
            case SyntaxKind.NumberToken:
                var value = Literals.Number(token.ValueText, out var error);
                if (error is not null) Report(DiagnosticIds.BadNumber, error, token);
                return token.With(value is FloatingValue ? SyntaxKind.FloatingLiteralToken : SyntaxKind.IntegerLiteralToken, value ?? new IntegerValue(0, false, 0, true));
            case SyntaxKind.CharacterLiteralToken or SyntaxKind.StringLiteralToken:
                var errors = new List<string>();
                var text = Literals.Characters(token.ValueText, errors);
                for (int i = 0; i < errors.Count; i++) Report(DiagnosticIds.BadEscape, errors[i], token);
                if (token.Kind == SyntaxKind.CharacterLiteralToken && text.Characters.Count == 0) Report(DiagnosticIds.EmptyCharacter, "empty character constant", token);
                return token.With(value: text);
            case SyntaxKind.BadToken:
                Report(DiagnosticIds.BadCharacter, $"unexpected character '{token.ValueText}'", token);
                return token;
            default:
                return pack == 0 ? token : token.With(pack: pack);
        }
    }

    // The next token of the files, the directives before it carried out and in its leading trivia.
    SyntaxToken ReadFile()
    {
        var leading = new List<SyntaxTrivia>();
        while (true)
        {
            var frame = frames.Peek();
            frame.Lexer.ReadTrivia(leading, trailing: false);
            if (frame.Lexer.AtDirective)
            {
                Directive(frame, leading);
                continue;
            }
            int before = leading.Count;
            var token = frame.Lexer.Read(leading);
            if (token.Kind != SyntaxKind.EndOfFileToken) return token;
            while (frame.Conditionals.Count > 0)
            {
                var open = frame.Conditionals.Pop();
                Report(DiagnosticIds.BadConditional, "the conditional directive has no #endif", open.Source, open.Span);
            }
            if (frames.Count == 1) return token;
            frames.Pop();
        }
    }

    // A directive's tokens after its #, and its text as a trivia.
    List<SyntaxToken> DirectiveTokens(Frame frame, List<SyntaxTrivia> leading, out TextSpan span)
    {
        int start = frame.Lexer.Position, end = frame.Lexer.EndOfDirective(start);
        span = TextSpan.FromBounds(start, end);
        leading.Add(new SyntaxTrivia(SyntaxKind.DirectiveTrivia, frame.Source.ToString(span), start, frame.Source));
        var lexer = new Lexer(frame.Source, diagnostics, start, end);
        var tokens = new List<SyntaxToken>();
        var trivia = new List<SyntaxTrivia>();
        lexer.Read(trivia);
        while (true)
        {
            lexer.ReadTrivia(trivia, trailing: false);
            trivia.Clear();
            var token = lexer.Read(trivia, header: tokens.Count == 1 && tokens[0].ValueText is "include" or "include_next");
            if (token.Kind == SyntaxKind.EndOfFileToken) return tokens;
            tokens.Add(token.With(leading: [], trailing: []));
        }
    }

    void Directive(Frame frame, List<SyntaxTrivia> leading)
    {
        var tokens = DirectiveTokens(frame, leading, out var span);
        if (tokens.Count == 0) return;
        var name = tokens[0];
        void Bad(string message) => Report(DiagnosticIds.BadDirective, message, frame.Source, span);
        switch (name.ValueText)
        {
            case "include": Include(frame, tokens, span); return;
            case "define": Define(tokens); return;
            case "undef":
                if (tokens.Count < 2 || tokens[1].Kind != SyntaxKind.IdentifierToken) Bad("#undef needs a macro's name");
                else if (tokens[1].ValueText == "defined") Report(DiagnosticIds.BadMacro, "'defined' cannot be a macro", tokens[1]);
                else macros.Remove(tokens[1].ValueText);
                return;
            case "if" or "ifdef" or "ifndef":
                var opened = new Conditional(frame.Source, span) { Taken = Holds(tokens, span) };
                frame.Conditionals.Push(opened);
                if (!opened.Taken) SkipGroups(frame, leading);
                return;
            case "elif" or "elifdef" or "elifndef" or "else":
                if (!frame.Conditionals.TryPeek(out var open)) { Report(DiagnosticIds.BadConditional, $"#{name.ValueText} without #if", frame.Source, span); return; }
                Else(open, name.ValueText, span, frame.Source);
                SkipGroups(frame, leading);
                return;
            case "endif":
                if (!frame.Conditionals.TryPop(out _)) Report(DiagnosticIds.BadConditional, "#endif without #if", frame.Source, span);
                return;
            case "line": Line(frame, tokens, span); return;
            case "error" or "warning":
                bool isError = name.ValueText == "error";
                var message = tokens.Count == 1 ? "" : frame.Source.ToString(TextSpan.FromBounds(tokens[1].Position, tokens[^1].Span.End));
                Report(isError ? DiagnosticIds.ErrorDirective : DiagnosticIds.WarningDirective, message, frame.Source, span, isError ? DiagnosticSeverity.Error : DiagnosticSeverity.Warning);
                return;
            case "pragma": Pragma(tokens, 1, frame.Source); return;
            default: Bad($"unknown directive #{name.ValueText}"); return;
        }
    }

    void Else(Conditional open, string name, TextSpan span, SourceText source)
    {
        if (open.ElseSeen) Report(DiagnosticIds.BadConditional, $"#{name} after #else", source, span);
        open.ElseSeen |= name == "else";
    }

    // Leaves source out until a group of the innermost conditional is taken or its #endif is read, that directive in the trivia.
    void SkipGroups(Frame frame, List<SyntaxTrivia> leading)
    {
        int depth = 0;
        while (true)
        {
            frame.Lexer.SkipDisabled(leading);
            if (!frame.Lexer.AtDirective) return;
            // The names alone matter in a part left out; a nested conditional's directives and what is wrong in them do not.
            int reported = diagnostics.Count;
            var tokens = DirectiveTokens(frame, leading, out var span);
            var name = tokens.Count == 0 ? "" : tokens[0].ValueText;
            var open = frame.Conditionals.Peek();
            bool own = depth == 0 && name is "elif" or "elifdef" or "elifndef" or "else" or "endif";
            if (depth > 0 || !own) diagnostics.RemoveRange(reported, diagnostics.Count - reported);
            if (name is "if" or "ifdef" or "ifndef") depth++;
            else if (depth > 0) { if (name == "endif") depth--; }
            else if (name == "endif") { frame.Conditionals.Pop(); return; }
            else if (own)
            {
                Else(open, name, span, frame.Source);
                if (!open.Taken && (name == "else" || Holds(tokens, span))) { open.Taken = true; return; }
            }
        }
    }

    void Include(Frame frame, List<SyntaxToken> tokens, TextSpan span)
    {
        var name = HeaderName(tokens, 1, out bool quoted);
        if (name is null) { Report(DiagnosticIds.BadDirective, "#include needs a file's name, \"name\" or <name>", frame.Source, span); return; }
        if (Find(name, quoted, frame.Folder) is not { } found) { Report(DiagnosticIds.FileNotFound, $"'{name}' not found", frame.Source, tokens[1].Span); return; }
        if (once.Contains(found.Path)) return;
        if (frames.Count > MaxIncludeDepth) { Report(DiagnosticIds.IncludeTooDeep, $"'{name}': files include one another too deeply", frame.Source, tokens[1].Span); return; }
        Enter(found);
    }

    // The name of a header from a directive's tokens: as written, or as their macros expand.
    string? HeaderName(List<SyntaxToken> tokens, int from, out bool quoted)
    {
        quoted = false;
        if (tokens.Count <= from) return null;
        var first = tokens[from];
        if (first.Kind is not (SyntaxKind.HeaderNameToken or SyntaxKind.StringLiteralToken or SyntaxKind.LessToken))
        {
            tokens = Expand(tokens.GetRange(from, tokens.Count - from));
            from = 0;
            if (tokens.Count == 0) return null;
            first = tokens[0];
        }
        quoted = first.Kind == SyntaxKind.StringLiteralToken;
        if (quoted) return first.ValueText is ['"', _, .., '"'] ? first.ValueText[1..^1] : null;
        if (first.Kind == SyntaxKind.HeaderNameToken) return first.ValueText.Length > 2 ? first.ValueText[1..^1] : null;
        if (first.Kind != SyntaxKind.LessToken) return null;
        var name = "";
        for (int i = from + 1; i < tokens.Count; i++)
        {
            if (tokens[i].Kind == SyntaxKind.GreaterToken) return name.Length == 0 ? null : name;
            name += (tokens[i].SpaceBefore && name.Length > 0 ? " " : "") + tokens[i].ValueText;
        }
        return null;
    }

    SourceText? Find(string name, bool quoted, string folder)
    {
        if (Path.IsPathRooted(name)) return Open(name);
        if (quoted && Open(Path.Combine(folder, name)) is { } beside) return beside;
        for (int i = 0; i < options.IncludeFolders.Count; i++)
            if (Open(Path.Combine(options.IncludeFolders[i], name)) is { } found) return found;
        for (int i = 0; i < options.SystemFolders.Count; i++)
            if (Open(Path.Combine(options.SystemFolders[i], name)) is { } found) return found;
        return null;
    }

    SourceText? Open(string path)
    {
        if (files.TryGetValue(path, out var known)) return known;
        var source = options.ReadFile(path) is { } text ? new SourceText(text, path) : null;
        files[path] = source;
        if (source is not null) sources.Add(source);
        return source;
    }

    void Line(Frame frame, List<SyntaxToken> tokens, TextSpan span)
    {
        var line = Expand(tokens.GetRange(1, tokens.Count - 1));
        if (line.Count == 0 || !int.TryParse(line[0].ValueText, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            || line.Count > 2 || line.Count == 2 && line[1].Kind != SyntaxKind.StringLiteralToken)
        {
            Report(DiagnosticIds.BadDirective, "#line needs a line's number, and may name a file: #line 10 \"file.c\"", frame.Source, span);
            return;
        }
        // The line after the directive has the number.
        frame.LineDelta = number - (frame.Source.GetLinePosition(span.End).Line + 2);
        if (line.Count == 2) frame.Name = line[1].ValueText.Trim('"').Replace("\\\\", "\\");
    }

    // A pragma's tokens, after #pragma or in _Pragma's string: once and pack are carried out, any other is left alone.
    void Pragma(List<SyntaxToken> tokens, int from, SourceText source)
    {
        if (tokens.Count <= from) return;
        if (tokens[from].ValueText == "once") { once.Add(source.Path); return; }
        if (tokens[from].ValueText != "pack") return;
        int at = from + 1;
        bool Is(SyntaxKind kind) => at < tokens.Count && tokens[at].Kind == kind;
        int? Alignment() => Is(SyntaxKind.NumberToken) && int.TryParse(tokens[at].ValueText, NumberStyles.None, CultureInfo.InvariantCulture, out int n)
            && n is 1 or 2 or 4 or 8 or 16 ? n : null;
        if (!Is(SyntaxKind.OpenParenToken)) { Report(DiagnosticIds.BadDirective, "#pragma pack needs parentheses", tokens[from], DiagnosticSeverity.Warning); return; }
        at++;
        int set = 0;
        if (at < tokens.Count && tokens[at].ValueText is "push" or "pop")
        {
            bool push = tokens[at++].ValueText == "push";
            if (push) packs.Push(pack);
            else if (!packs.TryPop(out set)) Report(DiagnosticIds.BadDirective, "#pragma pack(pop) without a push", tokens[from], DiagnosticSeverity.Warning);
            if (push) set = pack;
            if (Is(SyntaxKind.CommaToken))
            {
                at++;
                if (Alignment() is { } pushed) { set = pushed; at++; }
                else at = tokens.Count;
            }
        }
        else if (Alignment() is { } given) { set = given; at++; }
        if (!Is(SyntaxKind.CloseParenToken)) { Report(DiagnosticIds.BadDirective, "#pragma pack takes push, pop and an alignment of 1, 2, 4, 8 or 16", tokens[from], DiagnosticSeverity.Warning); return; }
        pack = set;
    }
}
