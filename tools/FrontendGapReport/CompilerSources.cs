// The compiler's own source, for the gap report's --compiler (TO-DO "Self-Hosting: The Compiler's Gap Report"): the
// projects ncs (src\frontends\csharp\NativeCSharp.Compiler) is built from, found through their ProjectReferences, each
// project's C# files (bin and obj left out) with the implicit usings of its SDK project as usings of their own, written on
// their first line so that their lines keep their numbers: global ones would reach Roslyn's files too, which the same
// module compiles. The helper libraries, the C# frontend's NativeCSharp.Helpers and the platform's NativeCompiler.Helpers,
// are left out: the frontend lowers their members itself and compiles the core against their assemblies.
using System.Diagnostics;
using NativeCompiler.FrontendContract;
using NativeCompiler.Platform;

static class CompilerSources
{
    /// <summary>The usings an SDK project with ImplicitUsings enabled gives each of its files.</summary>
    const string ImplicitUsings = "using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Net.Http; using System.Threading; using System.Threading.Tasks; ";

    /// <summary>The abbreviated 7-character git commit hash at <paramref name="root"/>, falling back to Stage 0's commit.</summary>
    public static string? ReadGitCommit(string root)
    {
        try
        {
            var start = new ProcessStartInfo("git") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add("-C");
            start.ArgumentList.Add(root);
            start.ArgumentList.Add("rev-parse");
            start.ArgumentList.Add("--short=7");
            start.ArgumentList.Add("HEAD");
            using var process = Process.Start(start);
            if (process is not null)
            {
                var stdout = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                if (process.ExitCode == 0 && stdout.Length > 0) return stdout[..Math.Min(7, stdout.Length)];
            }
        }
        catch { }
        return Tool.BuildCommit;
    }

    /// <summary>Synthetic PlatformBuildInfo.g.cs document for native builds of NativeCompiler.Platform.</summary>
    public static SourceDocument BuildInfoDocument(string root, string platformFolder, string? buildStamp = null, string? commit = null) =>
        new(Path.Combine(platformFolder, "PlatformBuildInfo.g.cs"),
            Tool.BuildInfoSource(buildStamp ?? Tool.FormatBuildStamp(DateTime.Now), commit ?? ReadGitCommit(root)));

    /// <summary>The compiler's documents, and the projects they come from, ncs's first.</summary>
    public static (SourceDocument[] Documents, string[] Projects) Load(string root, string? buildStamp = null, string? commit = null)
    {
        var projects = new List<string>();
        void Visit(string project)
        {
            project = Path.GetFullPath(project);
            if (projects.Contains(project, StringComparer.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(project) is "NativeCSharp.Helpers" or "NativeCompiler.Helpers")
                return;
            projects.Add(project);
            foreach (var reference in System.Xml.Linq.XDocument.Load(project).Descendants("ProjectReference"))
                Visit(Path.Combine(Path.GetDirectoryName(project)!, reference.Attribute("Include")!.Value.Replace('\\', Path.DirectorySeparatorChar)));
        }
        Visit(Path.Combine(root, "src", "frontends", "csharp", "NativeCSharp.Compiler", "NativeCSharp.Compiler.csproj"));
        var documents = new List<SourceDocument>();
        foreach (var project in projects)
        {
            var folder = Path.GetDirectoryName(project)!;
            var built = new[] { Path.Combine(folder, "bin") + Path.DirectorySeparatorChar, Path.Combine(folder, "obj") + Path.DirectorySeparatorChar };
            foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Where(f => !built.Any(b => f.StartsWith(b, StringComparison.OrdinalIgnoreCase))).Order(StringComparer.Ordinal))
                documents.Add(new SourceDocument(file, ImplicitUsings + File.ReadAllText(file)));
            if (string.Equals(Path.GetFileNameWithoutExtension(project), "NativeCompiler.Platform", StringComparison.OrdinalIgnoreCase))
                documents.Add(BuildInfoDocument(root, folder, buildStamp, commit));
        }
        return ([.. documents], [.. projects.Select(p => Path.GetFileNameWithoutExtension(p))]);
    }
}
