// Aster, the Native Pascal parser (TO-DO-PAS "Start the Project"): what language it parses. The dialect is Delphi 13
// (Documents/pascal/Native-Pascal-Dialect.md), and these are the values Delphi 13's own compiler gives its source.
namespace NativePascal.Aster;

public static class AsterLanguage
{
    /// <summary>The Delphi release whose language Aster parses.</summary>
    public const string Dialect = "delphi-13";

    /// <summary>Delphi 13's <c>CompilerVersion</c>, which <c>{$IF CompilerVersion >= …}</c> tests.</summary>
    public const double CompilerVersion = 37.0;

    /// <summary>Delphi 13's <c>RTLVersion</c>.</summary>
    public const double RtlVersion = 37.0;

    /// <summary>The symbol Delphi 13 defines for its version, which <c>{$IFDEF VER370}</c> tests.</summary>
    public const string VersionSymbol = "VER370";
}
