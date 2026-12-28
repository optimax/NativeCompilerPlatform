// The preprocessor's checks (TO-DO-PAS "Aster: Conditional Compilation and Include Files"): the conditional directives,
// {$IF} expressions, symbols, the switches each token sees, include files read from memory, and each diagnostic.
using System.Text;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;

namespace PascalParser;

static class PreprocessorChecks
{
    const string CrLf = "\r\n";

    sealed class Environment : IConditionalEnvironment
    {
        public bool TryGetConstant(string name, out object? value)
        {
            value = name.Equals("LibVersion", StringComparison.OrdinalIgnoreCase) ? 5L : null;
            return value is not null;
        }

        public bool IsDeclared(string name) => name.Equals("TBytes", StringComparison.OrdinalIgnoreCase);
    }

    static List<SyntaxToken> Lex(string text, ParseOptions? options = null) =>
        [.. Lexer.Tokenize(SourceText.From(text, "main.pas"), options)];

    /// <summary>The names of the tokens but the end of file, joined by spaces.</summary>
    static string Words(string text, ParseOptions? options = null)
    {
        var tokens = Lex(text, options);
        return string.Join(" ", tokens.Take(tokens.Count - 1).Select(t => t.Text));
    }

    static IEnumerable<AsterDiagnostic> AllDiagnostics(IEnumerable<SyntaxToken> tokens)
    {
        foreach (var token in tokens)
        {
            foreach (var t in token.LeadingTrivia) foreach (var d in t.Diagnostics) yield return d;
            foreach (var d in token.Diagnostics) yield return d;
            foreach (var t in token.TrailingTrivia) foreach (var d in t.Diagnostics) yield return d;
        }
    }

    /// <summary>What of the tokens and trivia comes from one source, put together.</summary>
    static string TextOf(IEnumerable<SyntaxToken> tokens, SourceText source)
    {
        var builder = new StringBuilder();
        foreach (var token in tokens)
        {
            foreach (var t in token.LeadingTrivia) if (t.Source == source) builder.Append(t.Text);
            if (token.Source == source) builder.Append(token.Text);
            foreach (var t in token.TrailingTrivia) if (t.Source == source) builder.Append(t.Text);
        }
        return builder.ToString();
    }

    static void Diagnosed(Checks c, string text, string id, string what, ParseOptions? options = null)
    {
        var tokens = Lex(text, options);
        var found = AllDiagnostics(tokens).ToList();
        c.Check(found.Any(d => d.Id == id), $"{what}: {id} expected, got [{string.Join("; ", found)}]");
    }

    public static void Run(Checks c)
    {
        Conditionals(c);
        Expressions(c);
        Settings(c);
        Includes(c);
        Errors(c);
    }

    static void Conditionals(Checks c)
    {
        c.Equal("A", Words("{$IFDEF MSWINDOWS}A{$ELSE}B{$ENDIF}"), "MSWINDOWS is defined");
        c.Equal("B", Words("{$IFDEF LINUX}A{$ELSE}B{$ENDIF}"), "LINUX is not");
        c.Equal("A", Words("{$IFNDEF LINUX}A{$ELSE}B{$ENDIF}"), "IFNDEF");
        foreach (var symbol in new[] { "WIN64", "CPUX64", "CPU64BITS", "UNICODE", "CONDITIONALEXPRESSIONS", "DCC", "VER370", "NATIVEPASCAL" })
            c.Equal("y", Words("{$IFDEF " + symbol + "}y{$ENDIF}"), symbol + " is predefined");
        c.Equal("", Words("{$IFDEF WIN32}y{$ENDIF}"), "WIN32 is not defined");
        c.Equal("", Words("{$IFDEF CONSOLE}y{$ENDIF}"), "CONSOLE is not defined without {$APPTYPE CONSOLE}");
        c.Equal("y", Words("{$APPTYPE CONSOLE}{$IFDEF CONSOLE}y{$ENDIF}"), "{$APPTYPE CONSOLE} defines CONSOLE");
        c.Equal("c", Words("{$IFDEF X}{$IFDEF Y}a{$ENDIF}b{$ELSE}c{$ENDIF}"), "a conditional nested in a skipped one");
        c.Equal("a b", Words("{$IFDEF WIN64}{$IFDEF X}z{$ELSE}a{$ENDIF}b{$ENDIF}"), "a conditional nested in a taken one");
        c.Equal("a", Words("{$DEFINE FOO}{$IFDEF FOO}a{$ENDIF}{$UNDEF FOO}{$IFDEF foo}b{$ENDIF}"), "DEFINE and UNDEF, without case");
        c.Equal("d", Words("{$IFDEF DEBUG}d{$ENDIF}", new ParseOptions { Defines = ["DEBUG"] }), "a symbol defined by the options");
        c.Equal("", Words("{$IFDEF MSWINDOWS}m{$ENDIF}", new ParseOptions { PredefinedSymbols = false }), "no predefined symbols when asked");
        c.Equal("b", Words("{$IF False}a{$ELSEIF True}b{$ELSEIF True}c{$ELSE}d{$IFEND}"), "the first true ELSEIF is taken, IFEND ends");
        c.Equal("d", Words("{$IF False}a{$ELSEIF False}b{$ELSE}d{$ENDIF}"), "ELSE after false branches");
        c.Equal("x", Words("{$IFDEF NOPE}s := '{$ENDIF}';{$ENDIF}x"), "a directive's text in a skipped string does not end the region");
        c.Equal("x", Words("{$IFDEF NOPE}// {$ENDIF}" + CrLf + "{$ENDIF}x"), "nor one in a skipped line comment");

        var text = "{$IFDEF LINUX}uses Posix;{$ELSE}uses Windows;{$ENDIF}" + CrLf + "begin end.";
        var tokens = Lex(text);
        var main = tokens[0].Source;
        c.Equal(text, TextOf(tokens, main), "the source back with its skipped region");
        var disabled = tokens[0].LeadingTrivia.FirstOrDefault(t => t.Kind == SyntaxKind.DisabledTextTrivia);
        c.Equal("uses Posix;", disabled?.Text, "the skipped region is disabled-text trivia");
        c.Equal(3, tokens[0].LeadingTrivia.Count(t => t.Kind == SyntaxKind.DirectiveTrivia) + tokens.Skip(1).Sum(t => t.LeadingTrivia.Count(x => x.Kind == SyntaxKind.DirectiveTrivia)),
            "the three directives are trivia");
    }

    static void Expressions(Checks c)
    {
        bool If(string expression, ParseOptions? options = null) => Words("{$IF " + expression + "}y{$IFEND}", options) == "y";
        c.Check(If("CompilerVersion >= 37.0"), "CompilerVersion >= 37.0");
        c.Check(If("CompilerVersion = 37"), "CompilerVersion = 37");
        c.Check(!If("CompilerVersion < 30"), "not CompilerVersion < 30");
        c.Check(If("RTLVersion > 36"), "RTLVersion > 36");
        c.Check(If("Defined(WIN64) and not Defined(WIN32)"), "Defined(WIN64) and not Defined(WIN32)");
        c.Check(If("defined(win64) OR defined(nothing)"), "defined in lower case, or");
        c.Check(If("Declared(Integer)"), "Declared(Integer)");
        c.Check(!If("Declared(TNothing)"), "not Declared(TNothing)");
        c.Check(If("SizeOf(Pointer) = 8"), "SizeOf(Pointer) = 8");
        c.Check(If("SizeOf(Char) = 2"), "SizeOf(Char) = 2");
        c.Check(If("1 + 2 * 3 = 7"), "precedence of * over +");
        c.Check(If("(1 + 2) * 3 = 9"), "parentheses");
        c.Check(If("7 div 2 = 3"), "div");
        c.Check(If("7 mod 2 = 1"), "mod");
        c.Check(If("1 shl 4 = 16"), "shl");
        c.Check(If("-3 < 0"), "a negative number");
        c.Check(If("'a' + 'b' = 'ab'"), "strings");
        c.Check(If("True xor False"), "xor");
        c.Check(If("(CompilerVersion >= 24) and (CompilerVersion < 100)"), "a range of versions");
        c.Check(If("1.5 < 2"), "a real and an integer compared");
        var environment = new ParseOptions { Environment = new Environment() };
        c.Check(If("LibVersion > 4", environment), "a constant of the environment");
        c.Check(If("Declared(TBytes)", environment), "a name the environment declares");

        // A constant the unit declares before the directive, as the parser will tell the preprocessor.
        var lexer = new Lexer(SourceText.From("{$IF MyVersion >= 3}yes{$ELSE}no{$IFEND}", "main.pas"));
        lexer.Preprocessor.DeclareConstant("MyVersion", 3L);
        c.Equal("yes", lexer.Next().Text, "a constant of the unit in {$IF}");
    }

    static void Settings(Checks c)
    {
        var tokens = Lex("a {$R+} b {$RANGECHECKS OFF} c {$SCOPEDENUMS ON} d {$Q+,B+} e {$A4} f {$MINENUMSIZE 4} g {$WARNINGS OFF} h");
        SyntaxToken T(string name) => tokens.First(t => t.Text == name);
        c.Check(!T("a").Settings.IsOn('R'), "range checks are off by default");
        c.Check(T("b").Settings.IsOn('R'), "{$R+} turns them on for what follows");
        c.Check(!T("c").Settings.IsOn('R'), "{$RANGECHECKS OFF} turns them off");
        c.Equal("OFF", T("c").Settings.Option("SCOPEDENUMS"), "scoped enums are off by default");
        c.Equal("ON", T("d").Settings.Option("SCOPEDENUMS"), "{$SCOPEDENUMS ON}");
        c.Check(T("e").Settings.IsOn('Q') && T("e").Settings.IsOn('B'), "{$Q+,B+} sets both");
        c.Equal("8", T("a").Settings.Switch('A'), "alignment 8 by default");
        c.Equal("4", T("f").Settings.Switch('A'), "{$A4}");
        c.Equal("4", T("g").Settings.Switch('Z'), "{$MINENUMSIZE 4} is {$Z4}");
        c.Equal("OFF", T("h").Settings.Option("WARNINGS"), "{$WARNINGS OFF}");
        // A warning's switch by its name (TO-DO-PAS "Native Pascal: Named $WARN Switches"): kept in upper case under its name,
        // which the binder reads; one without ON, OFF, ERROR or DEFAULT is E1030 and changes nothing.
        var warn = Lex("a {$WARN BOUNDS_ERROR OFF} b {$warn bounds_error error} c {$WARN BOUNDS_ERROR} d");
        c.Check(warn.First(t => t.Text == "a").Settings.Warn("BOUNDS_ERROR") is null, "no warning's switch is set by default");
        c.Equal("OFF", warn.First(t => t.Text == "b").Settings.Warn("BOUNDS_ERROR"), "{$WARN BOUNDS_ERROR OFF}");
        c.Equal("ERROR", warn.First(t => t.Text == "c").Settings.Warn("BOUNDS_ERROR"), "{$warn bounds_error error} in any case");
        c.Equal("ERROR", warn.First(t => t.Text == "d").Settings.Warn("BOUNDS_ERROR"), "{$WARN BOUNDS_ERROR} changes nothing");
        c.Equal("E1030", string.Join(",", AllDiagnostics(warn).Select(d => d.Id)), "{$WARN BOUNDS_ERROR} is E1030");
        // A name dcc64 37.0 knows no warning of is E1030 naming it as written, and changes nothing; the words after a switch
        // are ignored (TO-DO-PAS "Native Pascal: E1030 for a $WARN Name dcc64 Does Not Know").
        var unknown = Lex("{$WARN Bogus OFF} a {$WARN 1012 OFF} b {$WARN} c {$WARN BOUNDS_ERROR OFF EXTRA} d");
        c.Equal("'Bogus' '1012' '' ", string.Concat(AllDiagnostics(unknown).Select(d => d.Message[d.Message.IndexOf('\'')..] + " ")),
            "E1030 names the name as written, a number, none");
        c.Check(unknown.First(t => t.Text == "c").Settings.Warn("BOGUS") is null, "{$WARN Bogus OFF} changes nothing");
        c.Equal("OFF", unknown.First(t => t.Text == "d").Settings.Warn("BOUNDS_ERROR"), "{$WARN BOUNDS_ERROR OFF EXTRA}");
        c.Check(ReferenceEquals(T("a").Settings, CompilerSettings.Default), "tokens before any switch share the defaults");
        c.Check(ReferenceEquals(T("b").Settings, T("b").Settings) && !ReferenceEquals(T("a").Settings, T("b").Settings), "a switch makes new settings");
        c.Equal("x", Words("{$R+}{$IFOPT R+}x{$ENDIF}"), "IFOPT R+ after {$R+}");
        c.Equal("y", Words("{$IFOPT R-}y{$ENDIF}"), "IFOPT R- by default");
        c.Equal("", Words("{$IFDEF NOPE}{$R+}{$ENDIF}{$IFOPT R+}z{$ENDIF}"), "a switch in a skipped region does nothing");
        // Resources (TO-DO-PAS "npas: Resources of {$R} Directives"): {$R file} and {$RESOURCE file} kept in their order, a
        // quoted name without its quotes and without the script after it; {$R+} a switch; one in a skipped region not kept.
        var resources = new Lexer(SourceText.From("{$R *.dfm} a {$R+} {$RESOURCE 'My Data.res' 'My Data.rc'} {$IFDEF NOPE}{$R Skipped.res}{$ENDIF} b", "main.pas"));
        while (resources.Next().Kind != SyntaxKind.EndOfFileToken) { }
        c.Equal("*.dfm|My Data.res", string.Join("|", resources.Preprocessor.Resources.Select(r => r.File)), "{$R} and {$RESOURCE} keep their files");
        c.Check(resources.Preprocessor.Settings.IsOn('R'), "{$R+} beside them is the range checks' switch");

        var lf = Lex(string.Join(CrLf, "{$TEXTBLOCK LF}", "S := '''", "  one", "  two", "  ''';"));
        c.Equal("one\ntwo", lf.First(t => t.Kind == SyntaxKind.StringLiteralToken).ValueText, "{$TEXTBLOCK LF} joins a multiline string's lines with LF");
    }

    static void Includes(Checks c)
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Path.GetFullPath("src/inc.inc")] = "a {$DEFINE FROM_INCLUDE}",
            [Path.GetFullPath("lib/common.inc")] = "c",
            [Path.GetFullPath("src/self.inc")] = "{$I self.inc}",
            [Path.GetFullPath("src/outer.inc")] = "o1 {$I inner.inc} o2",
            [Path.GetFullPath("src/inner.inc")] = "i",
            [Path.GetFullPath("src/open.inc")] = "{$IFDEF NOPE} skipped",
        };
        var options = new ParseOptions
        {
            IncludePaths = ["lib"],
            ReadFile = path => files.TryGetValue(Path.GetFullPath(path), out var text) ? SourceText.From(text, path) : null,
        };
        List<SyntaxToken> Read(string text) => [.. Lexer.Tokenize(SourceText.From(text, "src/main.pas"), options)];

        var text = "{$I inc.inc} b {$IFDEF FROM_INCLUDE}d{$ENDIF}";
        var tokens = Read(text);
        c.Equal("a b d", string.Join(" ", tokens.Take(tokens.Count - 1).Select(t => t.Text)), "an include file's tokens in place, its DEFINE in force after it");
        var a = tokens[0];
        c.Check(a.Source.Path.EndsWith("inc.inc") && a.Position == 0, "an included token's source and position are the include file's");
        var main = tokens[1].Source;
        c.Equal(text, TextOf(tokens, main), "the main file back from its own tokens and trivia");
        c.Equal("a {$DEFINE FROM_INCLUDE}", TextOf(tokens, a.Source), "the include file back from its own");
        c.Check(!AllDiagnostics(tokens).Any(), "no diagnostics: " + string.Join("; ", AllDiagnostics(tokens)));

        c.Equal("c", string.Join(" ", Read("{$INCLUDE common}").Where(t => t.Kind != SyntaxKind.EndOfFileToken).Select(t => t.Text)),
            "INCLUDE without an extension finds common.inc on the include path");
        c.Equal("o1 i o2 x", string.Join(" ", Read("{$I outer.inc} x").Where(t => t.Kind != SyntaxKind.EndOfFileToken).Select(t => t.Text)),
            "an include file includes another");
        c.Equal("a b", string.Join(" ", Read("{$I 'inc.inc'} b").Where(t => t.Kind != SyntaxKind.EndOfFileToken).Select(t => t.Text)),
            "a quoted include name");
        var recursive = AllDiagnostics(Read("{$I self.inc}")).ToList();
        c.Check(recursive.Any(d => d.Id == "NP1011"), "an include file including itself: NP1011, got " + string.Join("; ", recursive));
        var missing = AllDiagnostics(Read("{$I nothere.inc} x")).ToList();
        c.Check(missing.Any(d => d.Id == "F1026" && d.Severity == DiagnosticSeverity.Fatal), "a missing include file: F1026, fatal");
        c.Equal("x", string.Join(" ", Read("{$IFDEF NOPE}{$I nothere.inc}{$ENDIF}x").Where(t => t.Kind != SyntaxKind.EndOfFileToken).Select(t => t.Text)),
            "an include in a skipped region is not read");
        var leftOpen = Read("{$I open.inc} y");
        c.Equal("y", string.Join(" ", leftOpen.Where(t => t.Kind != SyntaxKind.EndOfFileToken).Select(t => t.Text)),
            "a conditional an include file leaves open ends with it: the includer goes on as it was");
        c.Check(AllDiagnostics(leftOpen).Count(d => d.Id == "E2280") == 1, "and it is E2280, once");
    }

    static void Errors(Checks c)
    {
        Diagnosed(c, "{$IFDEF X} a", "E2280", "a conditional the file ends in");
        var unterminated = AllDiagnostics(Lex("a {$IFDEF WIN64} b")).First(d => d.Id == "E2280");
        c.Equal(2, unterminated.Span.Start, "E2280 is at the directive that opened the conditional");
        var nested = AllDiagnostics(Lex("{$IFDEF WIN64}{$IFDEF WIN64} a")).ToList();
        c.Check(nested.Count == 2 && nested[0].Span.Start == 14 && nested[0].Severity == DiagnosticSeverity.Error
            && nested[1].Span.Start == 0 && nested[1].Severity == DiagnosticSeverity.Fatal,
            "two conditionals the file ends in: E2280 for the inner first, the outer last and fatal, as dcc64's, got " + string.Join("; ", nested));
        foreach (var name in new[] { "ENDIF", "IFEND", "ELSE" })
        {
            var invalid = AllDiagnostics(Lex("{$" + name.ToLowerInvariant() + "} x")).ToList();
            c.Check(invalid.Count == 1 && invalid[0].Id == "E1030" && invalid[0].Message == $"Invalid compiler directive: '${name}'",
                $"a {name} without IF: dcc64's E1030 '${name}', got " + string.Join("; ", invalid));
        }
        var elseIf = AllDiagnostics(Lex("{$ELSEIF True} x")).ToList();
        c.Check(elseIf.Count == 1 && elseIf[0].Message == "Invalid compiler directive: '$ELSEIF'", "an ELSEIF without IF: E1030");
        var elseIfOne = AllDiagnostics(Lex("{$ELSEIF 1} x")).ToList();
        c.Check(elseIfOne.Count == 1 && elseIfOne[0].Id == "E2012", "an ELSEIF without IF whose condition is no Boolean: E2012 alone, as dcc64's");
        c.Equal("a", Words("{$IFDEF WIN64}a{$ELSE}b{$ELSE}c{$ELSE}d{$ENDIF}"), "a second ELSE leaves out the source after it, as dcc64's");
        c.Check(!AllDiagnostics(Lex("{$IFDEF WIN64}{$ELSE}{$ELSE}{$ENDIF}")).Any(), "and is no error");
        var afterElse = AllDiagnostics(Lex("{$IFDEF X}{$ELSE}{$ELSEIF True}{$ENDIF}")).ToList();
        c.Check(afterElse.Count == 1 && afterElse[0].Id == "E2029" && afterElse[0].Message == "$IFEND expected but $ELSEIF found",
            "an ELSEIF after ELSE: dcc64's E2029, got " + string.Join("; ", afterElse));
        var noSymbol = AllDiagnostics(Lex("{$IFDEF}{$ENDIF}")).ToList();
        c.Check(noSymbol.Count == 1 && noSymbol[0].Id == "E2173" && noSymbol[0].Message == "Missing or invalid conditional symbol in '$IFDEF' directive",
            "an IFDEF without its symbol: E2173, the conditional open all the same, got " + string.Join("; ", noSymbol));
        Diagnosed(c, "{$IFOPT}{$ENDIF}", "E1030", "an IFOPT without its switch");
        Diagnosed(c, "{$IF Unknown > 1}{$IFEND}", "E2003", "an undeclared identifier in {$IF}");
        Diagnosed(c, "{$IF 1 +}{$IFEND}", "NP1012", "an expression that does not end");
        Diagnosed(c, "{$IF 1}{$IFEND}", "E2012", "an expression that is not Boolean");
        Diagnosed(c, "{$IF SizeOf(TNothing) = 1}{$IFEND}", "E2003", "SizeOf of a type Aster does not know");
        var message = AllDiagnostics(Lex("{$MESSAGE WARN 'Check this'} x")).ToList();
        c.Check(message.Count == 1 && message[0].Id == "NP1013" && message[0].Severity == DiagnosticSeverity.Warning && message[0].Message == "Check this",
            "{$MESSAGE WARN 'text'} is a warning with the text, got " + string.Join("; ", message));
        var hint = AllDiagnostics(Lex("{$MESSAGE 'Plain'} x")).ToList();
        c.Check(hint.Count == 1 && hint[0].Severity == DiagnosticSeverity.Hint, "{$MESSAGE 'text'} is a hint");
        var skipped = AllDiagnostics(Lex("{$IFDEF NOPE}{$MESSAGE ERROR 'no'}{$ENDIF} x")).ToList();
        c.Check(skipped.Count == 0, "a message in a skipped region is not reported");
    }
}
