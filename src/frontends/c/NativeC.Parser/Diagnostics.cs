// Caesar's diagnostics: its own, which the frontend passes on. A message is printed as `file(line,column): error NCC1001: text`.
using NativeC.Caesar.Text;

namespace NativeC.Caesar;

public enum DiagnosticSeverity { Warning, Error }

/// <summary>A problem found in a source: its code, its text, and where it is.</summary>
public sealed record CaesarDiagnostic(string Id, DiagnosticSeverity Severity, string Message, SourceText Source, TextSpan Span)
{
    public override string ToString() =>
        $"{Source.Path}{Source.GetLinePosition(Span.Start)}: {(Severity == DiagnosticSeverity.Error ? "error" : "warning")} {Id}: {Message}";
}

/// <summary>The codes of the diagnostics of the lexer and the preprocessor (NCC10xx); the parser's are NCC11xx.</summary>
public static class DiagnosticIds
{
    public const string UnterminatedComment = "NCC1001";
    public const string UnterminatedLiteral = "NCC1002";
    public const string BadCharacter = "NCC1003";
    public const string BadNumber = "NCC1004";
    public const string BadEscape = "NCC1005";
    public const string EmptyCharacter = "NCC1006";
    public const string BadDirective = "NCC1010";
    public const string FileNotFound = "NCC1011";
    public const string IncludeTooDeep = "NCC1012";
    public const string BadConditional = "NCC1013";
    public const string BadExpression = "NCC1014";
    public const string BadMacro = "NCC1015";
    public const string MacroRedefined = "NCC1016";
    public const string MacroArguments = "NCC1017";
    public const string BadPaste = "NCC1018";
    public const string ErrorDirective = "NCC1019";
    public const string WarningDirective = "NCC1020";
    public const string Expected = "NCC1101";
    public const string ExpressionExpected = "NCC1102";
    public const string UnknownType = "NCC1103";
    public const string TypeMissing = "NCC1104";
    public const string DeclaratorExpected = "NCC1105";
    public const string NotSupported = "NCC1106";
}
