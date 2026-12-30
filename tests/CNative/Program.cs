// CNative: nc, the Native C compiler, built natively by Stage 0 (the platform's driver in this process, with the C# frontend) from its
// own C# source, as tests\PascalNative builds npas: one executable, work\nc.exe, with LLVM-C.dll and the headers beside it. Then its
// imports are checked, and each program of tests\CExecution is built by it and by Stage 0 at -O0 and -O2: the program must return 0, and
// its HNIR listings be Stage 0's, byte for byte; each wrong source must give the messages recorded for it. -O0 builds nc
// unoptimized, which is quicker; --reuse checks the nc that is there. Returns 1 if the build or a check fails.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;
using NativeC.Compiler;
using NativeCompiler.FrontendContract;
using NativeCompiler.Llvm;
using NativeCompiler.Platform;
using NativeCSharp.Frontend;

var root = FindRoot();
var work = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "work")).FullName;
var nc = Path.Combine(work, "nc.exe");
var failures = new ConcurrentBag<string>();
int checks = 0;
void Check(bool ok, string what)
{
    Interlocked.Increment(ref checks);
    if (!ok) { failures.Add(what); Console.WriteLine("FAILED " + what); }
}

if (!args.Contains("--reuse") || !File.Exists(nc))
{
    var (documents, projects) = Sources(Path.Combine(root, "src", "frontends", "c", "NativeC.Compiler", "NativeC.Compiler.csproj"));
    Console.WriteLine($"nc's source: {documents.Length} files of {projects.Length} projects ({string.Join(", ", projects)})");
    Check(!projects.Any(p => p.StartsWith("NativeCSharp.", StringComparison.Ordinal) || p.StartsWith("NativePascal.", StringComparison.Ordinal)),
        "nc's source holds nothing of the other languages");
    var clock = Stopwatch.StartNew();
    var timings = new List<(string Stage, TimeSpan Time)>();
    var built = Driver.BuildExecutable(new CSharpFrontend { Nullable = "enable" }, new SourceModule("nc", [.. documents]), nc, new DriverOptions
    {
        Win32Res = [Path.Combine(root, "Graphics", "NCP.res")], Timings = timings,
        // C#'s order: a type is initialized when it is first used, as the CLR initializes nc's.
        InitializeOnFirstUse = true, StackSize = Driver.StackSize, Optimize = !args.Contains("-O0"), Trace = args.Contains("--trace"),
    });
    foreach (var message in built.Messages.Take(100)) Console.WriteLine(message);
    if (!built.Succeeded) { Console.WriteLine($"FAIL: CNative: Stage 0 did not build nc ({built.Messages.Length} messages)"); return 1; }
    Console.WriteLine($"Stage 0 built nc.exe ({new FileInfo(nc).Length / 1024:N0} KB) in {clock.Elapsed.TotalSeconds:0} s: "
        + string.Join(", ", timings.Select(t => $"{t.Stage} {t.Time.TotalSeconds:0.0} s")));
}
File.Copy(Path.Combine(Toolchain.LlvmBin, "LLVM-C.dll"), Path.Combine(work, "LLVM-C.dll"), overwrite: true);
foreach (var part in new[] { "include", "lib" })
{
    var beside = Directory.CreateDirectory(Path.Combine(work, part)).FullName;
    foreach (var file in Directory.GetFiles(Path.Combine(root, "src", "frontends", "c", "NativeC.Helpers", part)))
        File.Copy(file, Path.Combine(beside, Path.GetFileName(file)), overwrite: true);
}

// Its imports: Windows' own libraries and LLVM-C, nothing of .NET's or of a C runtime's.
var (_, imports) = Run(Path.Combine(Toolchain.LlvmBin, "llvm-readobj.exe"), $"--coff-imports \"{nc}\"");
var libraries = Regex.Matches(imports, @"^\s*Name:\s*(\S+\.dll)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
    .Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().Order().ToList();
Check(libraries.Count > 0 && libraries.All(l => l is "kernel32.dll" or "ntdll.dll" or "icu.dll" or "advapi32.dll" or "user32.dll" or "ole32.dll" or "llvm-c.dll"),
    "nc.exe imports Windows' own libraries and LLVM-C only: " + string.Join(", ", libraries));
var (versionExit, version) = Run(nc, "--version");
Check(versionExit == 0 && version.StartsWith("nc " + Tool.PlatformVersion, StringComparison.Ordinal), $"nc --version: exit {versionExit}: {version}");

// Its own options: include folders and macros, joined to their values and apart, the preprocessed source, and the standard.
var options = Directory.CreateDirectory(Path.Combine(work, "options", "headers")).FullName;
var optioned = Path.Combine(work, "options", "optioned.c");
File.WriteAllText(Path.Combine(options, "header.h"), "#define FROM_HEADER 5\n");
File.WriteAllText(optioned, "#include <header.h>\nint main(void) { return VALUE - FROM_HEADER; }\n");
var optionedExe = Path.ChangeExtension(optioned, ".exe");
Check(Run(nc, $"-E -I\"{options}\" -DVALUE=7 \"{optioned}\"") is { Exit: 0 } e && e.Output.Trim() == "int main ( void ) { return 7 - 5 ; }", "nc -E writes the preprocessed source");
Check(Run(nc, $"-I \"{options}\" -D VALUE=7 -std=c17 \"{optioned}\" -o \"{optionedExe}\"") is { Exit: 0 } && Run(optionedExe, "") is { Exit: 2 }, "nc -I, -D and -std=c17");
Check(Run(nc, $"-I\"{options}\" -DVALUE=7 -UVALUE \"{optioned}\" -o \"{optionedExe}\"") is { Exit: 1 } u && u.Output.Contains("NCC1202", StringComparison.Ordinal), "nc -U takes a macro back");
Check(Run(nc, $"\"{optioned}\" -o \"{optionedExe}\"") is { Exit: 1 } h && h.Output.Contains("NCC1011", StringComparison.Ordinal), "nc reports a header it does not find");
Check(Run(nc, $"-std=c99 \"{optioned}\"") is { Exit: 2 }, "nc refuses another standard");

var execution = Path.Combine(root, "tests", "CExecution");
var programs = Directory.GetFiles(Path.Combine(execution, "programs"), "*.c").Where(p => !Path.GetFileNameWithoutExtension(p).EndsWith('2')).Order(StringComparer.Ordinal);
Parallel.ForEach(programs.SelectMany(p => new[] { (Path: p, Level: "-O0"), (Path: p, Level: "-O2") }), new ParallelOptions { MaxDegreeOfParallelism = ProcessorLimit.Count }, item =>
{
    var name = Path.GetFileNameWithoutExtension(item.Path);
    var second = item.Path[..^2] + "2.c";
    string[] sources = File.Exists(second) ? [item.Path, second] : [item.Path];
    // The module is named by its executable, so both are named alike in folders of their own.
    string Folder(string by) => Directory.CreateDirectory(Path.Combine(work, "programs", by + item.Level)).FullName;
    string native = Path.Combine(Folder("native"), name + ".exe"), stage0 = Path.Combine(Folder("stage0"), name + ".exe");
    var (exit, written) = Run(nc, $"{string.Join(' ', sources.Select(s => $"\"{s}\""))} -o \"{native}\" {item.Level} --no-debug --emit-hnir \"{Path.ChangeExtension(native, ".hnir")}\" --listings-without-spans");
    Check(exit == 0 && File.Exists(native), $"the native nc builds {name} at {item.Level}: exit {exit}: {written}");
    var module = new SourceModule(name, [.. sources.Select(s => new SourceDocument(s, File.ReadAllText(s)))]);
    var built = Driver.OnLargeStack(() => Driver.BuildExecutable(new CTool().Frontend(), module, stage0,
        new DriverOptions { Optimize = item.Level == "-O2", EmitHnir = Path.ChangeExtension(stage0, ".hnir"), ListingsWithoutSpans = true }));
    if (exit != 0 || !built.Succeeded) { Check(built.Succeeded, $"Stage 0 builds {name} at {item.Level}"); return; }
    Check(Run(native, "") is { Exit: 0 }, $"the native nc's {name} at {item.Level} returns 0");
    foreach (var listing in new[] { ".hnir", ".specialized.hnir" })
        Check(File.ReadAllBytes(Path.ChangeExtension(native, null) + listing).AsSpan().SequenceEqual(File.ReadAllBytes(Path.ChangeExtension(stage0, null) + listing)),
            $"{name}'s {listing[1..]} listing at {item.Level} is Stage 0's, byte for byte");
});
foreach (var source in Directory.GetFiles(Path.Combine(execution, "errors"), "*.c").Order(StringComparer.Ordinal))
{
    var (_, written) = Run(nc, $"\"{source}\" -o \"{Path.Combine(work, "wrong.exe")}\"");
    // Without the two lines that name nc, and the folder.
    var messages = string.Concat(written.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(2)
        .Select(m => m.Replace(Path.GetDirectoryName(source) + Path.DirectorySeparatorChar, "") + "\n"));
    Check(messages == File.ReadAllText(Path.ChangeExtension(source, ".expected")).ReplaceLineEndings("\n"), $"the native nc's messages of {Path.GetFileName(source)}:\n{messages}");
}
Console.WriteLine($"{(failures.IsEmpty ? "PASS" : "FAIL")}: CNative: {checks} checks of nc built natively by Stage 0, {failures.Count} failed");
return failures.IsEmpty ? 0 : 1;

static (int Exit, string Output) Run(string program, string arguments)
{
    using var process = HiddenDesktop.Start(program, arguments, input: null, envOverrides: null, captureError: true);
    if (!process.WaitForExit(300000)) { process.Kill(); return (-1, "runs longer than five minutes"); }
    return (process.ExitCode, process.Output.Result + process.Error.Result);
}

// A project's C# files and those of the projects it references, with the SDK's implicit usings on their first lines, as
// tests\PascalNative gathers npas's (its Program.cs says why NativeCompiler.Helpers is left out).
static (SourceDocument[] Documents, string[] Projects) Sources(string entry)
{
    const string ImplicitUsings = "using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Threading; using System.Threading.Tasks; ";
    var projects = new List<string>();
    void Visit(string project)
    {
        project = Path.GetFullPath(project);
        if (projects.Contains(project, StringComparer.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(project) == "NativeCompiler.Helpers") return;
        projects.Add(project);
        foreach (var reference in System.Xml.Linq.XDocument.Load(project).Descendants("ProjectReference"))
            Visit(Path.Combine(Path.GetDirectoryName(project)!, reference.Attribute("Include")!.Value));
    }
    Visit(entry);
    var documents = new List<SourceDocument>();
    foreach (var project in projects)
    {
        var folder = Path.GetDirectoryName(project)!;
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            if (Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar)[0] is not ("bin" or "obj")) documents.Add(new SourceDocument(file, ImplicitUsings + File.ReadAllText(file)));
        if (Path.GetFileNameWithoutExtension(project) == "NativeCompiler.Platform")
            documents.Add(new SourceDocument(Path.Combine(folder, "PlatformBuildInfo.g.cs"), Tool.BuildInfoSource(Tool.FormatBuildStamp(DateTime.Now), Tool.BuildCommit)));
    }
    return ([.. documents], [.. projects.Select(p => Path.GetFileNameWithoutExtension(p)!)]);
}

static string FindRoot()
{
    for (var at = new DirectoryInfo(AppContext.BaseDirectory); at is not null; at = at.Parent)
        if (File.Exists(Path.Combine(at.FullName, "DevTools.slnx"))) return at.FullName;
    throw new DirectoryNotFoundException("the repository's folder, with DevTools.slnx");
}
