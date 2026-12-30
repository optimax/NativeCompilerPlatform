// The checks of Native C programs. Each source of programs is built by the frontend and the driver at -O0 and -O2, with name2.c as its
// second unit where there is one, and run: a program checks itself and returns 0, or the line of the first check that fails; where
// a name.expected is beside it, what it writes must be that. Each source of errors must give the messages of its name.expected
// (--update writes them). The library's headers and functions are checked together (headers). Arguments select sources by name, a "*" matching any characters; --jobs N builds N at a time.
using System.Collections.Concurrent;
using NativeC.Compiler;
using NativeCompiler.FrontendContract;
using NativeCompiler.Platform;

var patterns = new List<string>();
bool update = false;
int jobs = ProcessorLimit.Count;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--update") update = true;
    else if (args[i] == "--jobs" && i + 1 < args.Length) jobs = int.Parse(args[++i]);
    else patterns.Add(args[i]);
}
var folder = Path.Combine(FindRoot(), "tests", "CExecution");
var output = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "programs")).FullName;
var failures = new ConcurrentBag<string>();
int checks = 0;

var programs = Sources("programs").Where(p => !Path.GetFileNameWithoutExtension(p).EndsWith('2')).ToList();
var items = programs.SelectMany(p => new[] { (Path: p, Optimize: false), (Path: p, Optimize: true) }).ToList();
Parallel.ForEach(items, new ParallelOptions { MaxDegreeOfParallelism = jobs }, item =>
{
    var name = Path.GetFileNameWithoutExtension(item.Path);
    Interlocked.Increment(ref checks);
    if (Run(item.Path, Path.Combine(output, name + (item.Optimize ? "-O2.exe" : "-O0.exe")), item.Optimize) is { } failure)
        failures.Add($"{name} {(item.Optimize ? "-O2" : "-O0")}: {failure}");
});

foreach (var path in Sources("errors"))
{
    checks++;
    var built = Build([path], Path.Combine(output, Path.GetFileNameWithoutExtension(path) + "-errors.exe"), optimize: false);
    // The messages without the folder, which is the checkout's.
    var written = string.Concat(built.Messages.Select(m => m.Replace(Path.GetDirectoryName(path) + Path.DirectorySeparatorChar, "") + "\n"));
    var expected = Path.ChangeExtension(path, ".expected");
    if (update) File.WriteAllText(expected, written);
    else if (!File.Exists(expected) || File.ReadAllText(expected).ReplaceLineEndings("\n") != written)
        failures.Add($"{Path.GetFileName(path)} gives other messages than its .expected (--update writes them):\n{written}");
}

// Every header but tgmath.h and iso646.h, which redefine names, included together, and the address taken of every function that the
// library's sources say they define: each is declared, compiled without a message, and linked.
if (patterns.Count == 0 || patterns.Contains("headers"))
{
    checks++;
    var library = Path.Combine(FindRoot(), "src", "frontends", "c", "NativeC.Helpers");
    var names = Directory.GetFiles(Path.Combine(library, "lib"), "*.c").Order(StringComparer.Ordinal).SelectMany(f =>
    {
        var text = File.ReadAllText(f);
        int start = text.IndexOf("Defines:", StringComparison.Ordinal) + 8;
        return text[start..text.IndexOf('.', start)].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }).Where(n => !n.StartsWith("__nc_", StringComparison.Ordinal)).ToList();
    var includes = Directory.GetFiles(Path.Combine(library, "include"), "*.h").Select(Path.GetFileName).Where(h => h is not ("tgmath.h" or "iso646.h")).Order(StringComparer.Ordinal);
    var source = Path.Combine(output, "headers.c");
    File.WriteAllText(source, string.Concat(includes.Select(h => $"#include <{h}>\n")) + "typedef void (*Function)(void);\nFunction all[] = {\n"
        + string.Concat(names.Select(n => $"    (Function){n},\n")) + "};\nint main(void)\n{\n    for (int i = 0; i < (int)(sizeof all / sizeof *all); i++) if (!all[i]) return 1;\n    return 0;\n}\n");
    var built = Build([source], Path.ChangeExtension(source, ".exe"), optimize: false);
    if (!built.Succeeded || built.Messages.Length > 0) failures.Add("headers: the library's functions together:\n" + string.Join("\n", built.Messages));
    else if (Run(source, Path.ChangeExtension(source, ".exe"), optimize: false) is { } failure) failures.Add("headers: " + failure);
    if (names.Count < 300) failures.Add($"headers: only {names.Count} functions found");
}

foreach (var failure in failures.Order(StringComparer.Ordinal)) Console.WriteLine("FAILED " + failure);
Console.WriteLine($"{(failures.IsEmpty && checks > 0 ? "PASS" : "FAIL")}: CExecution: {checks} checks ({programs.Count} programs, -O0 and -O2), {failures.Count} failed");
return failures.IsEmpty && checks > 0 ? 0 : 1;

IEnumerable<string> Sources(string kind) => Directory.GetFiles(Path.Combine(folder, kind), "*.c").Order(StringComparer.OrdinalIgnoreCase)
    .Where(p => patterns.Count == 0 || patterns.Any(pattern =>
        System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileNameWithoutExtension(p))));

static DriverResult Build(string[] sources, string executable, bool optimize)
{
    if (File.Exists(executable)) File.Delete(executable);
    // As nc makes it, with the headers beside this program as they are beside nc.
    var frontend = new CTool().Frontend();
    var module = new SourceModule(Path.GetFileNameWithoutExtension(sources[0]), [.. sources.Select(s => new SourceDocument(s, File.ReadAllText(s)))]);
    return Driver.OnLargeStack(() => Driver.BuildExecutable(frontend, module, executable, new DriverOptions { Optimize = optimize }));
}

static string? Run(string path, string executable, bool optimize)
{
    try
    {
        var second = path[..^2] + "2.c";
        var built = Build(File.Exists(second) ? [path, second] : [path], executable, optimize);
        if (!built.Succeeded) return "does not build:\n" + string.Join("\n", built.Messages);
        // On a desktop of its own, where a crash's message box disturbs nobody.
        using var process = HiddenDesktop.Start(executable, "", input: null, envOverrides: null, captureError: true);
        if (!process.WaitForExit(60000)) { process.Kill(); return "runs longer than a minute"; }
        var written = process.Output.Result;
        if (process.ExitCode != 0) return $"exit {process.ExitCode} (0x{process.ExitCode:X8})\n{written}{process.Error.Result}";
        var expected = Path.ChangeExtension(path, ".expected");
        return File.Exists(expected) && File.ReadAllText(expected).ReplaceLineEndings("\n") != written.ReplaceLineEndings("\n") ? "writes something else:\n" + written : null;
    }
    catch (Exception e) when (e is not OutOfMemoryException) { return e.ToString(); }
}

static string FindRoot()
{
    for (var at = new DirectoryInfo(AppContext.BaseDirectory); at is not null; at = at.Parent)
        if (File.Exists(Path.Combine(at.FullName, "DevTools.slnx"))) return at.FullName;
    throw new DirectoryNotFoundException("the repository's folder, with DevTools.slnx");
}
