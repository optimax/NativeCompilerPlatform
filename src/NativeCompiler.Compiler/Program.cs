// ncp, the Native Compiler Platform's combined command line (TO-DO "Platform: One Command for Mixed Sources",
// user decision (c)): registers both Native C# (.cs) and Native Pascal (.pas, .dpr, .dpk) frontends with the
// platform's PlatformTool so one invocation builds mixed-source programs, single-language builds, or .nlib-only
// links. Each library language's sources compile into complete .nlib files joined by NlibJoin ("Across" decision 6(a)).
// This project sits outside src\core so NativeCompiler.Platform remains strictly frontend-free, native ncs stays
// without Aster, and native npas stays without Roslyn.
using System.Collections.Immutable;
using NativeCompiler.Platform;
using NativeCSharp.Compiler;
using NativePascal.Compiler;

namespace NativeCompiler.Compiler;

public static class Ncp
{
    public const string ToolName = "ncp";
    public const string ToolDisplayName = "Native Compiler Platform";
    public const string ToolTitle = "the Native Compiler Platform. C#, Delphi and .nlib inputs to a native Windows x64 executable or DLL.";

    public static ImmutableArray<RegisteredLanguage> Languages() =>
    [
        new RegisteredLanguage(new CSharpTool(), "Native C#", [".cs"]),
        new RegisteredLanguage(new PascalTool(), "Native Pascal", [".pas", ".dpr", ".dpk"]),
    ];

    public static int Main(string[] args) => PlatformTool.Main(args, ToolName, ToolTitle, Languages(), ToolDisplayName);
}
