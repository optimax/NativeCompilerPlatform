// Delphi's preprocessing, which its compiler does in its scanner (TO-DO-PAS "Aster: Conditional Compilation and Include
// Files"): conditional symbols and the conditional directives, {$IF} expressions, the switches and options, include files
// and {$MESSAGE}. The lexer calls Apply for each directive it meets in active source; a directive that leaves source out
// makes the lexer skip it as disabled text up to the {$ELSE}, {$ELSEIF}, {$ENDIF} or {$IFEND} that ends the region.
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace NativePascal.Aster;

/// <summary>What the lexer does after a directive: go on, skip source as disabled text, or read an include file.</summary>
public enum DirectiveAction { Continue, Skip, Include }

/// <summary>
/// A resource file that a <c>{$R}</c> or <c>{$RESOURCE}</c> directive of active source names (TO-DO-PAS "npas: Resources of
/// {$R} Directives"): its name as written, without quotes (<c>*.dfm</c>, <c>Data.res</c>), and the directive's place; the
/// compiler finds it and links it into the executable. A second name (<c>{$R 'a.res' 'a.rc'}</c>, the script Delphi's IDE
/// compiles the first from) is not kept.
/// </summary>
public sealed record ResourceDirective(string File, SourceText Source, TextSpan Span);

public sealed class Preprocessor
{
    /// <summary>The symbols Delphi 13 defines for a Win64 x64 program, and Native Pascal's own (the dialect document, section 1.2).</summary>
    public static IReadOnlyList<string> PredefinedSymbols { get; } =
        ["MSWINDOWS", "WIN64", "CPUX64", "CPU64BITS", "UNICODE", "CONDITIONALEXPRESSIONS", "DCC", AsterLanguage.VersionSymbol, "NATIVEPASCAL"];

    /// <summary>Delphi 13 predefined conditional symbols for Windows x86 (Win32).</summary>
    public static IReadOnlyList<string> PredefinedSymbolsForWindowsX86 { get; } =
        ["MSWINDOWS", "WIN32", "CPU386", "CPUX86", "CPU32BITS", "UNICODE", "CONDITIONALEXPRESSIONS", "DCC", AsterLanguage.VersionSymbol, "NATIVEPASCAL", "NATIVE_PASCAL"];

    /// <summary>Delphi 13 predefined conditional symbols for Windows ARM64 (aarch64).</summary>
    public static IReadOnlyList<string> PredefinedSymbolsForWindowsArm64 { get; } =
        ["MSWINDOWS", "WIN64", "CPUARM64", "CPU64BITS", "UNICODE", "CONDITIONALEXPRESSIONS", "DCC", AsterLanguage.VersionSymbol, "NATIVEPASCAL", "NATIVE_PASCAL"];

    /// <summary>Delphi 13 predefined conditional symbols for macOS Apple Silicon (arm64).</summary>
    public static IReadOnlyList<string> PredefinedSymbolsForMacOsArm64 { get; } =
        ["MACOS", "MACOS64", "POSIX", "CPUARM64", "CPU64BITS", "UNICODE", "CONDITIONALEXPRESSIONS", "DCC", AsterLanguage.VersionSymbol, "NATIVEPASCAL", "NATIVE_PASCAL"];

    /// <summary>Delphi 13 predefined conditional symbols for macOS Intel (x86_64).</summary>
    public static IReadOnlyList<string> PredefinedSymbolsForMacOsX64 { get; } =
        ["MACOS", "MACOS64", "POSIX", "CPUX64", "CPU64BITS", "UNICODE", "CONDITIONALEXPRESSIONS", "DCC", AsterLanguage.VersionSymbol, "NATIVEPASCAL", "NATIVE_PASCAL"];

    /// <summary>Delphi 13 predefined conditional symbols for Linux x86_64.</summary>
    public static IReadOnlyList<string> PredefinedSymbolsForLinuxX64 { get; } =
        ["LINUX", "LINUX64", "POSIX", "POSIX64", "UNIX", "CPUX64", "CPU64BITS", "UNICODE", "CONDITIONALEXPRESSIONS", "DCC", AsterLanguage.VersionSymbol, "NATIVEPASCAL", "NATIVE_PASCAL"];

    /// <summary>Delphi 13 predefined conditional symbols for Linux ARM64 (aarch64).</summary>
    public static IReadOnlyList<string> PredefinedSymbolsForLinuxArm64 { get; } =
        ["LINUX", "LINUX64", "POSIX", "POSIX64", "UNIX", "CPUARM64", "CPU64BITS", "UNICODE", "CONDITIONALEXPRESSIONS", "DCC", AsterLanguage.VersionSymbol, "NATIVEPASCAL", "NATIVE_PASCAL"];

    sealed class Conditional(string name, SourceText source, TextSpan span, bool taken)
    {
        public string Name { get; } = name;
        public SourceText Source { get; } = source;
        public TextSpan Span { get; } = span;
        /// <summary>Whether one of its branches has been taken: the others are skipped.</summary>
        public bool Taken { get; set; } = taken;
        public bool ElseSeen { get; set; }
    }

    readonly ParseOptions options;
    readonly HashSet<string> symbols = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, object> constants = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> declared = new(StringComparer.OrdinalIgnoreCase);
    readonly List<Conditional> open = [];
    readonly List<ResourceDirective> resources = [];

    public Preprocessor(ParseOptions? options = null)
    {
        this.options = options ?? ParseOptions.Default;
        if (this.options.PredefinedSymbols)
            foreach (var symbol in this.options.PlatformSymbols ?? PredefinedSymbols) symbols.Add(symbol);
        foreach (var symbol in this.options.Defines) symbols.Add(symbol);
    }

    /// <summary>The switches and options in force.</summary>
    public CompilerSettings Settings { get; private set; } = CompilerSettings.Default;

    /// <summary>The resource files that the {$R} directives of active source name, in their order.</summary>
    public IReadOnlyList<ResourceDirective> Resources => resources;

    /// <summary>The include file an <see cref="DirectiveAction.Include"/> asks for.</summary>
    public SourceText? IncludeFile { get; private set; }

    public bool IsDefined(string symbol) => symbols.Contains(symbol);

    /// <summary>The symbols defined now.</summary>
    public IReadOnlyCollection<string> DefinedSymbols => symbols;

    /// <summary>A constant the unit declares, for <c>{$IF}</c> after it (the parser tells, as Delphi's compiler knows it).</summary>
    public void DeclareConstant(string name, object value)
    {
        constants[name] = value;
        declared.Add(name);
    }

    /// <summary>A name the unit declares, for <c>Declared(…)</c> after it.</summary>
    public void Declare(string name) => declared.Add(name);

    /// <summary>The conditionals still open, as (name, source, span) of the directive that opened each.</summary>
    public IEnumerable<(string Name, SourceText Source, TextSpan Span)> OpenConditionals
    {
        get
        {
            foreach (var c in open) yield return (c.Name, c.Source, c.Span);
        }
    }

    /// <summary>
    /// An include file's end: the conditionals it opened and left open are unterminated (E2280) and closed, so that its
    /// includer goes on as it was. A conditional ends in the file that opens it.
    /// </summary>
    public void CloseOpenedIn(SourceText file, List<AsterDiagnostic> problems)
    {
        while (open.Count > 0 && open[^1].Source == file)
        {
            problems.Add(AsterErrors.UnterminatedConditional(open[^1].Source, open[^1].Span));
            open.RemoveAt(open.Count - 1);
        }
    }

    /// <summary>A directive met in active source: its effect, and what the lexer does next; diagnostics go to <paramref name="problems"/>.</summary>
    public DirectiveAction Apply(CompilerDirective directive, SourceText source, TextSpan span, List<AsterDiagnostic> problems)
    {
        IncludeFile = null;
        string argument = directive.Argument;
        if (directive.IsSwitch)
        {
            // {$I+} and the other switches; a switch name that is also a directive (I, R) is a switch only so.
            foreach (var s in directive.Switches) Settings = Settings.WithSwitch(s.Letter, s.Setting);
            return DirectiveAction.Continue;
        }
        switch (directive.Name)
        {
            case "IFDEF":
            case "IFNDEF":
            {
                // Without a symbol, dcc64 37.0's E2173; the conditional opens all the same.
                var symbol = CompilerSettings.FirstWord(argument);
                if (symbol.Length == 0) problems.Add(AsterErrors.MissingConditionalSymbol(source, span, directive.Name));
                return Open(directive.Name, source, span, IsDefined(symbol) == (directive.Name == "IFDEF"));
            }
            case "IF": return Open(directive.Name, source, span, Evaluate(argument, source, span, problems));
            case "IFOPT":
                // Without a switch, dcc64 37.0's E1030 '$IFOPT'; the conditional opens all the same.
                if (CompilerSettings.FirstWord(argument).Length == 0) problems.Add(Invalid(directive.Name, source, span));
                return Open(directive.Name, source, span, IfOpt(argument));
            case "ELSEIF":
            {
                // Without its {$IF}, dcc64 37.0 evaluates the condition and reports it invalid (E1030) where that reports nothing.
                if (open.Count == 0)
                {
                    int before = problems.Count;
                    Evaluate(argument, source, span, problems);
                    if (problems.Count == before) problems.Add(Invalid(directive.Name, source, span));
                    return DirectiveAction.Continue;
                }
                // After {$ELSE}, dcc64 37.0's E2029 "$IFEND expected but $ELSEIF found", where the condition reports nothing.
                if (open[^1].ElseSeen)
                {
                    int before = problems.Count;
                    Evaluate(argument, source, span, problems);
                    if (problems.Count == before) problems.Add(AsterErrors.Expected(source, span, "$IFEND", "$" + directive.Name));
                    return DirectiveAction.Continue;
                }
                var top = open[^1];
                if (top.Taken) return DirectiveAction.Skip;
                if (!Evaluate(argument, source, span, problems)) return DirectiveAction.Skip;
                top.Taken = true;
                return DirectiveAction.Continue;
            }
            case "ELSE":
            {
                if (open.Count == 0)
                {
                    problems.Add(Invalid(directive.Name, source, span));
                    return DirectiveAction.Continue;
                }
                // A second {$ELSE} leaves out the source after it, without a diagnostic, as dcc64 37.0 reads it.
                var top = open[^1];
                if (top.ElseSeen) return DirectiveAction.Skip;
                top.ElseSeen = true;
                if (top.Taken) return DirectiveAction.Skip;
                top.Taken = true;
                return DirectiveAction.Continue;
            }
            case "ENDIF":
            case "IFEND":
                if (open.Count == 0) problems.Add(Invalid(directive.Name, source, span));
                else open.RemoveAt(open.Count - 1);
                return DirectiveAction.Continue;
            case "DEFINE":
                if (CompilerSettings.FirstWord(argument) is { Length: > 0 } defined) symbols.Add(defined);
                return DirectiveAction.Continue;
            case "UNDEF":
                symbols.Remove(CompilerSettings.FirstWord(argument));
                return DirectiveAction.Continue;
            case "I":
            case "INCLUDE":
                return Include(argument, source, span, problems);
            case "R":
            case "RESOURCE":
                Resource(argument, source, span, problems);
                return DirectiveAction.Continue;
            case "APPTYPE":
            {
                var type = CompilerSettings.FirstWord(argument).ToUpperInvariant();
                Settings = Settings.WithOption("APPTYPE", type);
                if (type == "CONSOLE") symbols.Add("CONSOLE");
                else symbols.Remove("CONSOLE");
                return DirectiveAction.Continue;
            }
            case "MESSAGE":
                Message(argument, source, span, problems);
                return DirectiveAction.Continue;
            case "RTTI":
                // {$RTTI INHERIT|EXPLICIT METHODS(…) FIELDS(…) PROPERTIES(…)}: what System.Rtti describes of the types after it.
                if (Settings.WithRtti(argument) is { } rtti) Settings = rtti;
                else problems.Add(AsterErrors.InvalidDirective(source, span, "{$RTTI " + argument.Trim() + "}"));
                return DirectiveAction.Continue;
            case "WARN":
                // {$WARN NAME ON|OFF|ERROR|DEFAULT}: a warning's switch from here (CompilerSettings.WithWarn); E1030 naming a
                // name dcc64 37.0 does not know, 'WARN' without one of those switches, as dcc64 reports it.
                if (Settings.WithWarn(argument, out var invalid) is { } warn) Settings = warn;
                else problems.Add(AsterErrors.InvalidDirective(source, span, invalid));
                return DirectiveAction.Continue;
        }
        if (Settings.Apply(directive.Name, argument) is { } changed) Settings = changed;
        // A name dcc64 37.0 knows no directive of ({$mode objfpc}, {$GOTO ON}, {$FOO}): E1030 naming it as written; one it
        // knows and npas leaves alone ({$L file}, {$IMAGEBASE $400000}, {$REGION}) nothing (KnownDirectives).
        else if (!IsKnownDirective(directive.Name)) problems.Add(AsterErrors.InvalidDirective(source, span, WrittenName(source, span)));
        // Switches with an item that is no switch and names none dcc64 knows ({$H+,FOO}): E1030 naming that item as written.
        else if (directive.Name.Length == 1 && argument.Length > 0 && argument[0] is '+' or '-' && UnknownSwitchItem(argument) is { } item)
            problems.Add(AsterErrors.InvalidDirective(source, span, item));
        return DirectiveAction.Continue;
    }

    /// <summary>
    /// The first item of a list of switches after its first letter's setting (+,FOO of {$H+,FOO}) that is a name dcc64 37.0
    /// knows no directive of (IsKnownDirective), as written; null where there is none. A letter and digits (K4) is not
    /// looked at: dcc64 names it otherwise ('$K4').
    /// </summary>
    static string? UnknownSwitchItem(string argument)
    {
        var parts = argument.Split(',');
        for (int i = 1; i < parts.Length; i++)
        {
            var item = parts[i].Trim();
            int end = 0;
            while (end < item.Length && item[end] is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z')) end++;
            if (end > 1 && (end == item.Length || item[end] is not (>= '0' and <= '9')) && !IsKnownDirective(item[..end].ToUpperInvariant())) return item[..end];
        }
        return null;
    }

    /// <summary>
    /// The names of the directives dcc64 37.0 knows, as its probes found them (TO-DO-PAS "Native Pascal: E1030 for a Compiler
    /// Directive npas Does Not Know, as dcc64"): any one letter ({$K foo}, {$N+}), the long names of the switches
    /// (CompilerSettings), the named options and the directives of conditional compilation, files, messages, regions, packages,
    /// C++ headers, the executable's header and linking. A directive of another name is E1030 (Apply): Free Pascal's (MODE,
    /// MODESWITCH, MACRO, GOTO, PACKRECORDS, CODEPAGE, PUSH, POP, NOTE, ERROR, LINKLIB, INTERFACES, CALLING, ASMMODE…) among
    /// them.
    /// </summary>
    static readonly HashSet<string> KnownDirectives = new(StringComparer.OrdinalIgnoreCase)
    {
        "ALIGN", "APPTYPE", "ASSERTIONS", "BOOLEVAL", "CODEALIGN", "DEBUGINFO", "DEFINE", "DENYPACKAGEUNIT", "DESCRIPTION",
        "DESIGNONLY", "ELSE", "ELSEIF", "ENDIF", "ENDREGION", "EXCESSPRECISION", "EXTENDEDSYNTAX", "EXTERNALSYM", "FINITEFLOAT",
        "HINTS", "HPPEMIT", "IF", "IFDEF", "IFEND", "IFNDEF", "IFOPT", "IMAGEBASE", "IMPLICITBUILD", "IMPORTEDDATA", "INCLUDE",
        "INLINE", "IOCHECKS", "LEGACYIFEND", "LIBSUFFIX", "LOCALSYMBOLS", "LONGSTRINGS", "MESSAGE", "METHODINFO", "MINENUMSIZE",
        "NODEFINE", "NOINCLUDE", "OBJEXPORTALL", "OBJTYPENAME", "OPENSTRINGS", "OPTIMIZATION", "OVERFLOWCHECKS", "POINTERMATH",
        "POPOPT", "PUSHOPT", "RANGECHECKS", "REFERENCEINFO", "REGION", "RTTI", "RUNONLY", "SAFEDIVIDE", "SCOPEDENUMS",
        "STACKFRAMES", "TYPEDADDRESS", "UNDEF", "VARPROPSETTER", "VARSTRINGCHECKS", "WARN", "WARNINGS", "WEAKPACKAGEUNIT",
        "WRITEABLECONST", "ZEROBASEDSTRINGS", "HIGHCHARUNICODE", "TEXTBLOCK", "EXTENSION", "LIBPREFIX", "LIBVERSION", "SOPREFIX",
        "SOSUFFIX", "SOVERSION", "MAXSTACKSIZE", "MINSTACKSIZE", "RESOURCERESERVE", "REALCOMPATIBILITY", "SETPEFLAGS",
        "SETPEOPTFLAGS", "SETPEOSVERSION", "SETPESUBSYSVERSION", "SETPEUSERVERSION", "STACKCHECKS", "STRONGLINKTYPES",
        "WEAKLINKRTTI", "OLDTYPELAYOUT", "LINK", "RESOURCE", "TYPEINFO", "DYNAMICBASE", "HIGHENTROPYVA", "LARGEADDRESSAWARE",
        "NXCOMPAT", "TSAWARE", "ALLOWBIND", "ALLOWISOLATION", "STRINGCHECKS", "AUTOBOX", "UNSAFECODE", "DEFINITIONINFO", "YD",
    };

    /// <summary>Whether dcc64 37.0 knows a directive's name (KnownDirectives): one letter, or a name it lists.</summary>
    static bool IsKnownDirective(string name) => name.Length == 1 || KnownDirectives.Contains(name);

    /// <summary>A directive's name as written, after its <c>{$</c> or <c>(*$</c>: its letters, digits and underscores.</summary>
    static string WrittenName(SourceText source, TextSpan span)
    {
        var text = source.ToString(span);
        int start = text.IndexOf('$') + 1, end = start;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_')) end++;
        return text[start..end];
    }

    /// <summary>E1030 for a conditional directive without its <c>{$IF…}</c>, as dcc64 37.0 names it (<c>'$ENDIF'</c>).</summary>
    static AsterDiagnostic Invalid(string name, SourceText source, TextSpan span) => AsterErrors.InvalidDirective(source, span, "$" + name);

    DirectiveAction Open(string name, SourceText source, TextSpan span, bool condition)
    {
        open.Add(new Conditional(name, source, span, condition));
        return condition ? DirectiveAction.Continue : DirectiveAction.Skip;
    }

    /// <summary><c>{$IFOPT R+}</c>: whether a switch has that setting.</summary>
    bool IfOpt(string argument)
    {
        var word = CompilerSettings.FirstWord(argument);
        return word.Length >= 2 && char.IsLetter(word[0]) && Settings.Switch(word[0]) == word.Substring(1);
    }

    /// <summary>Whether a path is rooted, as Windows' Path.IsPathRooted says: a separator first, or a drive (C: or C:\).</summary>
    static bool IsRooted(string path) =>
        path.Length >= 1 && path[0] is '\\' or '/' || path.Length >= 2 && path[1] == ':' && (path[0] | 0x20) is >= 'a' and <= 'z';

    DirectiveAction Include(string argument, SourceText source, TextSpan span, List<AsterDiagnostic> problems)
    {
        var name = argument.Trim();
        if (name.Length >= 2 && name[0] == '\'' && name[^1] == '\'') name = name.Substring(1, name.Length - 2);
        if (name.Length == 0)
        {
            problems.Add(AsterErrors.FileNotFound(source, span, name));
            return DirectiveAction.Continue;
        }
        var folders = new List<string>();
        if (IsRooted(name)) folders.Add("");
        else
        {
            folders.Add(Path.GetDirectoryName(source.Path) ?? "");
            foreach (var folder in options.IncludePaths) folders.Add(folder);
        }
        // Delphi assumes .pas for a name without an extension; .inc is the common one for include files.
        var names = Path.HasExtension(name) ? new[] { name } : new[] { name, name + ".pas", name + ".inc" };
        foreach (var folder in folders)
            foreach (var candidate in names)
            {
                var path = folder.Length == 0 ? candidate : Path.Combine(folder, candidate);
                if (options.Read(path) is { } text)
                {
                    IncludeFile = text;
                    return DirectiveAction.Include;
                }
            }
        problems.Add(AsterErrors.FileNotFound(source, span, name));
        return DirectiveAction.Continue;
    }

    /// <summary><c>{$R name}</c> or <c>{$R 'name'}</c>: the resource file kept (Resources); E1030 where it names none.</summary>
    void Resource(string argument, SourceText source, TextSpan span, List<AsterDiagnostic> problems)
    {
        var rest = argument.Trim();
        string name;
        if (rest.StartsWith('\''))
        {
            int end = rest.IndexOf('\'', 1);
            name = end < 0 ? "" : rest.Substring(1, end - 1);
        }
        else name = CompilerSettings.FirstWord(rest);
        if (name.Length == 0) problems.Add(AsterErrors.InvalidDirective(source, span, "{$R " + rest + "}"));
        else resources.Add(new ResourceDirective(name, source, span));
    }

    /// <summary><c>{$MESSAGE [HINT|WARN|ERROR|FATAL] 'text'}</c>: the program's own diagnostic; a hint by default, as Delphi's.</summary>
    static void Message(string argument, SourceText source, TextSpan span, List<AsterDiagnostic> problems)
    {
        var rest = argument.Trim();
        var severity = DiagnosticSeverity.Hint;
        var word = CompilerSettings.FirstWord(rest).ToUpperInvariant();
        switch (word)
        {
            case "HINT": severity = DiagnosticSeverity.Hint; break;
            case "WARN": severity = DiagnosticSeverity.Warning; break;
            case "ERROR": severity = DiagnosticSeverity.Error; break;
            case "FATAL": severity = DiagnosticSeverity.Fatal; break;
            default: word = ""; break;
        }
        rest = rest.Substring(word.Length).Trim();
        var tokens = Lexer.Tokenize(SourceText.From(rest));
        var text = tokens.Length > 0 && tokens[0].Kind == SyntaxKind.StringLiteralToken ? tokens[0].ValueText : rest;
        problems.Add(AsterErrors.UserMessage(source, span, severity, text));
    }

    // ----- {$IF} expressions -----

    /// <summary>
    /// Whether the directives applied are those after a source's final <c>end.</c> (Lexer.EndOfFileAfter), where the truth of
    /// an <c>{$IF}</c> or <c>{$ELSEIF}</c> changes nothing that is read: the binder evaluates their expressions in the scope
    /// of the unit's end, as dcc64 37.0 does (TO-DO-PAS "Native Pascal: Directives After the Final end. That Need the Binder";
    /// Binder.BindConditionsAfterEnd), and Evaluate leaves them false without a diagnostic.
    /// </summary>
    public bool AfterEnd { get; set; }

    /// <summary>An <c>{$IF}</c> expression's truth; false where it cannot be evaluated, with a diagnostic; false after the final end. (AfterEnd).</summary>
    bool Evaluate(string expression, SourceText source, TextSpan span, List<AsterDiagnostic> problems)
    {
        if (AfterEnd) return false;
        var evaluator = new ConditionEvaluator(this, Lexer.Tokenize(SourceText.From(expression)), source, span, problems);
        var value = evaluator.Run();
        if (evaluator.Failed) return false;
        if (value is bool truth) return truth;
        problems.Add(AsterErrors.ExpressionMustBeBoolean(source, span));
        return false;
    }

    /// <summary>A constant's value for <c>{$IF}</c>: Delphi's own, the unit's, or the environment's.</summary>
    internal bool TryGetConstant(string name, out object? value)
    {
        if (name.Equals("CompilerVersion", StringComparison.OrdinalIgnoreCase)) { value = AsterLanguage.CompilerVersion; return true; }
        if (name.Equals("RTLVersion", StringComparison.OrdinalIgnoreCase)) { value = AsterLanguage.RtlVersion; return true; }
        if (name.Equals("True", StringComparison.OrdinalIgnoreCase)) { value = true; return true; }
        if (name.Equals("False", StringComparison.OrdinalIgnoreCase)) { value = false; return true; }
        if (constants.TryGetValue(name, out var known)) { value = known; return true; }
        if (options.Environment is { } environment && environment.TryGetConstant(name, out value)) return true;
        value = null;
        return false;
    }

    internal bool IsDeclared(string name) =>
        declared.Contains(name) || TryGetConstant(name, out _) || SizeOfBuiltIn(name) > 0 || (options.Environment?.IsDeclared(name) ?? false);

    /// <summary>The size of a built-in type for <c>SizeOf</c> in <c>{$IF}</c> on the current target; 0 for another name.</summary>
    internal int SizeOfBuiltIn(string name)
    {
        int pointerSize = symbols.Contains("CPU32BITS") ? 4 : 8;
        return name.ToUpperInvariant() switch
        {
            "BYTE" or "SHORTINT" or "BOOLEAN" or "BYTEBOOL" or "ANSICHAR" or "UINT8" or "INT8" => 1,
            "WORD" or "SMALLINT" or "CHAR" or "WIDECHAR" or "WORDBOOL" or "UINT16" or "INT16" => 2,
            "INTEGER" or "CARDINAL" or "LONGINT" or "LONGWORD" or "SINGLE" or "LONGBOOL" or "FIXEDINT" or "FIXEDUINT" or "UINT32" or "INT32" => 4,
            "INT64" or "UINT64" or "DOUBLE" or "EXTENDED" or "REAL" or "COMP" or "CURRENCY" => 8,
            "POINTER" or "NATIVEINT" or "NATIVEUINT" or "STRING" or "UNICODESTRING" or "ANSISTRING" or "WIDESTRING" or "RAWBYTESTRING"
                or "PCHAR" or "PANSICHAR" or "PWIDECHAR" or "TOBJECT" or "TCLASS" or "IINTERFACE" or "IUNKNOWN" => pointerSize,
            _ => 0,
        };
    }

    /// <summary>Recursive descent over an <c>{$IF}</c> expression's tokens, with Delphi's precedence.</summary>
    sealed class ConditionEvaluator(Preprocessor owner, System.Collections.Immutable.ImmutableArray<SyntaxToken> tokens,
        SourceText source, TextSpan span, List<AsterDiagnostic> problems)
    {
        int index;
        public bool Failed { get; private set; }

        SyntaxToken Current => tokens[Math.Min(index, tokens.Length - 1)];

        public object? Run()
        {
            var value = Relation();
            if (!Failed && Current.Kind != SyntaxKind.EndOfFileToken) Fail();
            return Failed ? null : value;
        }

        void Fail()
        {
            if (Failed) return;
            Failed = true;
            var text = new System.Text.StringBuilder();
            foreach (var token in tokens) token.WriteTo(text);
            problems.Add(AsterErrors.InvalidConditionalExpression(source, span, text.ToString().Trim()));
        }

        object? Relation()
        {
            var left = Simple();
            while (!Failed && Current.Kind is SyntaxKind.EqualsToken or SyntaxKind.LessThanGreaterThanToken or SyntaxKind.LessThanToken
                or SyntaxKind.GreaterThanToken or SyntaxKind.LessThanEqualsToken or SyntaxKind.GreaterThanEqualsToken)
            {
                var op = Current.Kind;
                index++;
                var right = Simple();
                if (Failed) return null;
                int? order = Compare(left, right);
                if (order is null) { Fail(); return null; }
                left = op switch
                {
                    SyntaxKind.EqualsToken => order == 0,
                    SyntaxKind.LessThanGreaterThanToken => order != 0,
                    SyntaxKind.LessThanToken => order < 0,
                    SyntaxKind.GreaterThanToken => order > 0,
                    SyntaxKind.LessThanEqualsToken => order <= 0,
                    _ => order >= 0,
                };
            }
            return left;
        }

        object? Simple()
        {
            var left = Term();
            while (!Failed && Current.Kind is SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.OrKeyword or SyntaxKind.XorKeyword)
            {
                var op = Current.Kind;
                index++;
                var right = Term();
                if (Failed) return null;
                left = op switch
                {
                    SyntaxKind.PlusToken when left is string a && right is string b => a + b,
                    SyntaxKind.PlusToken => Arithmetic(left, right, (x, y) => x + y, (x, y) => x + y),
                    SyntaxKind.MinusToken => Arithmetic(left, right, (x, y) => x - y, (x, y) => x - y),
                    SyntaxKind.OrKeyword => Logic(left, right, (x, y) => x | y, (x, y) => x | y),
                    _ => Logic(left, right, (x, y) => x ^ y, (x, y) => x ^ y),
                };
                if (left is null) Fail();
            }
            return left;
        }

        object? Term()
        {
            var left = Factor();
            while (!Failed && Current.Kind is SyntaxKind.AsteriskToken or SyntaxKind.SlashToken or SyntaxKind.DivKeyword
                or SyntaxKind.ModKeyword or SyntaxKind.AndKeyword or SyntaxKind.ShlKeyword or SyntaxKind.ShrKeyword)
            {
                var op = Current.Kind;
                index++;
                var right = Factor();
                if (Failed) return null;
                left = op switch
                {
                    SyntaxKind.AsteriskToken => Arithmetic(left, right, (x, y) => x * y, (x, y) => x * y),
                    SyntaxKind.SlashToken => ToDouble(left) is double x && ToDouble(right) is double y ? x / y : null,
                    SyntaxKind.DivKeyword => left is long a && right is long b && b != 0 ? a / b : null,
                    SyntaxKind.ModKeyword => left is long a && right is long b && b != 0 ? a % b : null,
                    SyntaxKind.AndKeyword => Logic(left, right, (x, y) => x & y, (x, y) => x & y),
                    SyntaxKind.ShlKeyword => left is long a && right is long b ? a << (int)b : null,
                    _ => left is long a && right is long b ? (long)((ulong)a >> (int)b) : null,
                };
                if (left is null) Fail();
            }
            return left;
        }

        object? Factor()
        {
            var token = Current;
            switch (token.Kind)
            {
                case SyntaxKind.NotKeyword:
                {
                    index++;
                    var operand = Factor();
                    if (operand is bool b) return !b;
                    if (operand is long l) return ~l;
                    Fail();
                    return null;
                }
                case SyntaxKind.MinusToken:
                case SyntaxKind.PlusToken:
                {
                    index++;
                    var operand = Factor();
                    if (token.Kind == SyntaxKind.PlusToken && operand is long or double) return operand;
                    if (operand is long l) return -l;
                    if (operand is double d) return -d;
                    Fail();
                    return null;
                }
                case SyntaxKind.OpenParenToken:
                {
                    index++;
                    var inner = Relation();
                    if (Current.Kind != SyntaxKind.CloseParenToken) { Fail(); return null; }
                    index++;
                    return inner;
                }
                case SyntaxKind.IntegerLiteralToken:
                    index++;
                    return token.Value is ulong u && u <= long.MaxValue ? (long)u : (object)(double)(ulong)token.Value!;
                case SyntaxKind.RealLiteralToken:
                    index++;
                    return token.Value;
                case SyntaxKind.StringLiteralToken:
                    index++;
                    return token.ValueText;
                case SyntaxKind.IdentifierToken:
                    return Name();
            }
            Fail();
            return null;
        }

        /// <summary>A constant, or Defined, Declared or SizeOf with its argument.</summary>
        object? Name()
        {
            var token = Current;
            index++;
            var name = token.ValueText;
            bool call = Current.Kind == SyntaxKind.OpenParenToken;
            if (call && (name.Equals("Defined", StringComparison.OrdinalIgnoreCase) || name.Equals("Declared", StringComparison.OrdinalIgnoreCase)
                || name.Equals("SizeOf", StringComparison.OrdinalIgnoreCase)))
            {
                index++;
                var argument = new System.Text.StringBuilder();
                while (Current.Kind is SyntaxKind.IdentifierToken or SyntaxKind.DotToken || SyntaxFacts.IsReservedWord(Current.Kind))
                {
                    argument.Append(Current.ValueText);
                    index++;
                }
                if (argument.Length == 0 || Current.Kind != SyntaxKind.CloseParenToken) { Fail(); return null; }
                index++;
                var subject = argument.ToString();
                if (name.Equals("Defined", StringComparison.OrdinalIgnoreCase)) return owner.IsDefined(subject);
                if (name.Equals("Declared", StringComparison.OrdinalIgnoreCase)) return owner.IsDeclared(subject);
                int size = owner.SizeOfBuiltIn(subject);
                if (size > 0) return (long)size;
                if (owner.TryGetConstant("SizeOf(" + subject + ")", out var known)) return Normalize(known);
                problems.Add(AsterErrors.UndeclaredIdentifier(source, span, subject));
                Failed = true;
                return null;
            }
            if (owner.TryGetConstant(name, out var value)) return Normalize(value);
            problems.Add(AsterErrors.UndeclaredIdentifier(source, span, name));
            Failed = true;
            return null;
        }

        static object? Normalize(object? value) => value switch
        {
            int i => (long)i,
            ulong u when u <= long.MaxValue => (long)u,
            ulong u => (double)u,
            float f => (double)f,
            _ => value,
        };

        static double? ToDouble(object? value) => value switch { long l => l, double d => d, _ => null };

        static object? Arithmetic(object? left, object? right, Func<long, long, long> integer, Func<double, double, double> real)
        {
            if (left is long a && right is long b) return integer(a, b);
            if (ToDouble(left) is double x && ToDouble(right) is double y) return real(x, y);
            return null;
        }

        static object? Logic(object? left, object? right, Func<bool, bool, bool> boolean, Func<long, long, long> bits)
        {
            if (left is bool a && right is bool b) return boolean(a, b);
            if (left is long x && right is long y) return bits(x, y);
            return null;
        }

        static int? Compare(object? left, object? right)
        {
            if (left is long a && right is long b) return a.CompareTo(b);
            if (ToDouble(left) is double x && ToDouble(right) is double y) return x.CompareTo(y);
            if (left is string s && right is string t) return Math.Sign(string.CompareOrdinal(s, t));
            if (left is bool p && right is bool q) return p.CompareTo(q);
            return null;
        }
    }
}
