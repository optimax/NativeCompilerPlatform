// The checks of Native Pascal's programs (TO-DO-PAS "Native Pascal: The First Programs"): each program of programs\ is built
// by the Native Pascal frontend and the platform's driver into a native Windows x64 executable, unoptimized (-O0) and
// optimized (-O2), run, and its standard output and exit code compared with what the program says it writes: its last
// comment, (* Output: … *), holds the output line by line, (* ExitCode: N *) the exit code where it is not 0, and
// (* Arguments: … *) the command line it is run with after its name, where it has one, (* Input: … *) the lines
// written to its standard input, where it reads them (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"), and
// (* BuildSeconds: N *) the seconds its build may take at most (TO-DO-PAS "Platform: Large Records Copied"),
// (* Runs: N *) the times a program of threads, whose timing load changes, is run again after its first run, all at once,
// each run's output the same (TO-DO-PAS "Native Pascal: ThreadClasses Under Load"), and
// (* Libraries: … *) the units it is built against as .nlib files too, in their order (TO-DO-PAS "Native Pascal: Units as
// .nlib"), each written from its source beside it, the program alone in a folder of its own, its output the same. Each
// program is also built at -O0 against the run-time library's .nlib files, which npas --build-rtl writes into a copy of
// the library first, its output the same, and both ways' build times are summed (TO-DO-PAS "Native Pascal: The Run-Time
// Library as .nlib Files"); the other builds take the library's sources (--rtl-sources to a --compiler). A program with
// (* Traced: <case> … *) comments is also built with --trace at -O0 and -O2 and run with each case's name, the lines it
// writes and the report --trace gives (TO-DO-PAS "Native Pascal: PascalExecution's Traced Tests and the Manuals on --trace's
// Checks"; CheckTraced). A program whose uses clause names the core's namespaces (NativeCore.System, for System.&Object) is
// built with the core from the core's cache, as npas builds it (Build), which FrontendContract writes. The
// arguments select programs by name, a "*" matching any characters; --jobs N builds N at a time. Then the examples of the
// documents of Documents\pascal (the Language Reference and the Getting Started: TO-DO-PAS "Native Pascal: The Language
// Reference and the Getting Started"), selected by "docs" or a document's name, the refusals, and npas's
// command line (TO-DO-PAS "npas: The Command Line"), run in this process one at a time on command-line\Options.dpr. With
// --compiler <npas.exe> (TO-DO-PAS "npas Natively"), that npas builds every program, example and refusal, and runs the
// command lines, instead of the driver and npas in this process: tests\PascalNative builds npas natively. Returns 1
// if any check fails.
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativePascal.Aster.Text;
using NativePascal.Compiler;
using NativePascal.Frontend;

var patterns = new List<string>();
int jobs = Environment.ProcessorCount;
string? compiler = null;
string? platformName = null;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--jobs" && i + 1 < args.Length) jobs = int.Parse(args[++i]);
    else if (args[i] == "--compiler" && i + 1 < args.Length) compiler = Path.GetFullPath(args[++i]);
    else if (args[i] == "--platform" && i + 1 < args.Length) platformName = args[++i];
    else patterns.Add(args[i]);
}
var targetPlatform = platformName is null ? TargetDescription.WindowsX64 : TargetDescription.ParsePlatform(platformName);
if (compiler is not null && !File.Exists(compiler))
{
    Console.WriteLine($"PascalExecution: no compiler {compiler}");
    return 1;
}
// What a death of this process that names no exception leaves behind (ExceptionsSeen, NativeExecution's; TO-DO "Platform: NativeExecution
// Died Once in LNIR's FinalReturn, With No Exception Named"): every exception thrown and each program begun and ended, in a log beside this
// program that a normal end deletes.
ExceptionsSeen.Install(Path.Combine(AppContext.BaseDirectory, "exceptions-seen.log"));

var folder = Path.Combine(FindRoot(), "tests", "PascalExecution", "programs");
var outputBase = compiler is null ? "programs" : "programs-compiler";
var output = Path.Combine(AppContext.BaseDirectory, targetPlatform == TargetDescription.WindowsX64 ? outputBase : $"{outputBase}-{targetPlatform.Platform}");
Directory.CreateDirectory(output);
// A library's source among them is built as a DLL for the programs that name it (Check), not as a program.
var programs = Directory.GetFiles(folder, "*.dpr").Order(StringComparer.OrdinalIgnoreCase)
    .Where(p => patterns.Count == 0 || patterns.Any(pattern => Matches(Path.GetFileNameWithoutExtension(p), pattern)))
    .Where(p => !Npas.IsLibrary(File.ReadAllText(p))).ToList();

var failures = new ConcurrentBag<string>();
int checks = 0;
// A program whose (* Libraries: … *) comment names units is also built against them as .nlib files (TO-DO-PAS "Native Pascal:
// Units as .nlib"): each built from its source with --emit-nlib, in the order named, against those before it, then the
// program, alone in a folder of its own, against them all; it must write what it writes built from the units' sources.
// The run-time library as .nlib files (TO-DO-PAS "Native Pascal: The Run-Time Library as .nlib Files"): its units written by
// npas --build-rtl into a copy of its folder, and every program built against them too, at -O0; it must write what it
// writes built from the library's sources, and the builds' times are summed both ways.
var rtl = Path.Combine(output, "rtl");
var rtlFailure = BuildRuntimeLibrary(compiler, rtl, targetPlatform);
if (rtlFailure is not null) failures.Add("the run-time library's .nlib files: " + rtlFailure);
var items = programs.SelectMany(p => new[] { (Path: p, Optimize: false, Libraries: false, Rtl: false), (Path: p, Optimize: true, Libraries: false, Rtl: false) })
    .Concat(programs.Where(p => LibrariesOf(File.ReadAllText(p)).Length > 0)
        .SelectMany(p => new[] { (Path: p, Optimize: false, Libraries: true, Rtl: false), (Path: p, Optimize: true, Libraries: true, Rtl: false) }))
    .Concat(programs.Where(_ => rtlFailure is null).Select(p => (Path: p, Optimize: false, Libraries: false, Rtl: true))).ToList();
int libraryPrograms = items.Count(i => i.Libraries) / 2;
int rtlPrograms = items.Count(i => i.Rtl);
Parallel.ForEach(items,
    new ParallelOptions { MaxDegreeOfParallelism = jobs }, item =>
    {
        var name = Path.GetFileNameWithoutExtension(item.Path) + (item.Optimize ? "-O2" : "-O0") + (item.Libraries ? "-nlib" : "") + (item.Rtl ? "-rtl" : "");
        using var running = ExceptionsSeen.Running(name);
        Interlocked.Increment(ref checks);
        try
        {
            var failure = item.Libraries ? CheckLibraries(compiler, item.Path, Path.Combine(output, name), item.Optimize, targetPlatform)
                : Check(compiler, item.Path, Path.Combine(output, name + ".exe"), item.Optimize, item.Rtl ? rtl : null, targetPlatform);
            if (failure is not null) failures.Add($"{name}: {failure}");
        }
        catch (Exception e)
        {
            failures.Add($"{name}: {e.GetType().Name}: {e.Message}");
        }
    });

// --trace's reports (TO-DO-PAS "Native Pascal: PascalExecution's Traced Tests and the Manuals on --trace's Checks"; Documents\decisions\
// NC-003.1-amendment-trace.md), as tests\NativeExecution's TraceReports expects C#'s: each program with (* Traced: … *) comments built
// with --trace at -O0 and -O2, run without arguments and with each case's name (CheckTraced).
var tracedPrograms = programs.Where(p => TracedCases(SourceEncoding.ReadText(p)).Count > 0).ToList();
Parallel.ForEach(tracedPrograms.SelectMany(p => new[] { (Path: p, Optimize: false), (Path: p, Optimize: true) }),
    new ParallelOptions { MaxDegreeOfParallelism = jobs }, item =>
    {
        var name = Path.GetFileNameWithoutExtension(item.Path) + (item.Optimize ? "-O2" : "-O0") + "-trace";
        using var running = ExceptionsSeen.Running(name);
        Interlocked.Increment(ref checks);
        try
        {
            if (CheckTraced(compiler, item.Path, Path.Combine(output, name + ".exe"), item.Optimize, targetPlatform) is { } failure) failures.Add($"{name}: {failure}");
        }
        catch (Exception e)
        {
            failures.Add($"{name}: {e.GetType().Name}: {e.Message}");
        }
    });

if (targetPlatform != TargetDescription.WindowsX64)
{
    foreach (var failure in failures.Order(StringComparer.Ordinal)) Console.WriteLine("FAILED " + failure);
    Console.WriteLine($"PascalExecution ({targetPlatform.Platform}): {checks} checks ({programs.Count} programs, -O0 and -O2, {libraryPrograms} of them against .nlib files too, {rtlPrograms} against the run-time library's .nlib files, {tracedPrograms.Count} built with --trace too)"
        + (compiler is null ? "" : $" through {compiler}") + $", {failures.Count} failed");
    return failures.IsEmpty ? 0 : 1;
}

// The documents' examples: in each Markdown document of Documents\pascal, a ```pascal block that is a program, followed
// with nothing but blank lines between by a ```text block, is built at -O0, run, and its output compared with the text;
// a text of diagnostics (": error ") is what the build must report instead, each line among its messages without the
// example's folder. A document's units (its ```pascal blocks that are units) are written beside each of its programs.
var documents = Directory.GetFiles(Path.Combine(FindRoot(), "Documents", "pascal"), "*.md").Order(StringComparer.OrdinalIgnoreCase)
    .Where(d => patterns.Count == 0 || patterns.Any(pattern => Matches("docs", pattern) || Matches(Path.GetFileNameWithoutExtension(d), pattern))).ToList();
var examples = new List<(string Name, string Source, string Expected)>();
foreach (var document in documents)
{
    var (units, programsShown) = Examples(File.ReadAllText(document));
    for (int i = 0; i < programsShown.Count; i++)
    {
        var name = $"{Path.GetFileNameWithoutExtension(document)}-{i + 1}";
        var exampleFolder = Path.Combine(output, "docs", name);
        if (Directory.Exists(exampleFolder)) Directory.Delete(exampleFolder, recursive: true);
        Directory.CreateDirectory(exampleFolder);
        foreach (var (unitName, unitText) in units) File.WriteAllText(Path.Combine(exampleFolder, unitName + ".pas"), unitText);
        var source = Path.Combine(exampleFolder, programsShown[i].Name + ".dpr");
        File.WriteAllText(source, programsShown[i].Text);
        examples.Add((name, source, programsShown[i].Expected));
    }
}
Parallel.ForEach(examples, new ParallelOptions { MaxDegreeOfParallelism = jobs }, example =>
{
    using var running = ExceptionsSeen.Running(example.Name);
    Interlocked.Increment(ref checks);
    try
    {
        var failure = CheckExample(compiler, example.Source, example.Expected);
        if (failure is not null) failures.Add($"{example.Name} ({Path.GetFileName(example.Source)}): {failure}");
    }
    catch (Exception e)
    {
        failures.Add($"{example.Name}: {e.GetType().Name}: {e.Message}");
    }
});

// What the lowering does not do yet is refused: NP0001 at the construct, and no module (the contract's rule 5).
(string Name, string Source, string Message)[] refusals =
[
    ("a nested routine's address", "program P; procedure Outer; procedure Inner; begin end; var P: Pointer; begin P := @Inner; end; begin Outer; end.", "a nested routine's address"),
    ("Exit out of a finally", "program P; begin try WriteLn(1); finally Exit; end; end.", "Break, Continue or Exit out of a finally clause"),
    ("raise; outside a handler", "program P; begin raise; end.", "a raise without an exception outside an exception handler"),
    ("implements of an interface not listed", "program P; type IFoo = interface procedure Go; end; IBar = interface end; TFoo = class(TInterfacedObject, IFoo) FBar: IBar; property Bar: IBar read FBar implements IBar; procedure Go; end; procedure TFoo.Go; begin end; var F: IFoo; begin F := TFoo.Create; end.",
        "implements of an interface its class does not list"),
    ("[Weak] in a record", "program P; type IFoo = interface end; R = record [Weak] F: IFoo; end; var V: R; begin V.F := nil; end.", "a [Weak] or [Unsafe] field of a record"),
    ("[Weak] by reference", "program P; type IFoo = interface end; var [Weak] F: IFoo; procedure Q(var X: IFoo); begin end; begin Q(F); end.",
        "a [Weak] or [Unsafe] reference passed by reference, its address taken, or changed but by an assignment"),
    ("a helper's virtual method", "program P; type TFoo = class end; TFooHelper = class helper for TFoo procedure Go; virtual; end; procedure TFooHelper.Go; begin end; var F: TFoo; begin F := TFoo.Create; F.Go; end.",
        "virtual methods of helpers"),
    ("a goto into an if statement", "program P; label 1; var B: Boolean; begin B := False; goto 1; if B then begin 1: WriteLn(1); end; end.",
        "a goto into a statement around its label"),
    ("a goto out of its routine", "program P; label 1; procedure Q; begin goto 1; end; begin Q; 1: end.", "a goto into a statement around its label"),
    ("a WideString to an external routine", "program P; procedure Q(const W: WideString); stdcall; external 'oleaut32.dll' name 'Q'; begin Q('x'); end.",
        "an external routine's parameter of a short string or a WideString"),
    ("WriteLn to a typed file", "program P; var F: file of Integer; begin WriteLn(F, 1); end.", "WriteLn to a typed file"),
    ("Write to an untyped file", "program P; var F: file; begin Write(F, 1); end.", "Write to an untyped file"),
    ("a counted field in a variant part", "program P; type TM = procedure of object; R = record case Integer of 0: (M: TM); 1: (P: Pointer); end; var V: R; begin V.P := nil; end.",
        "a managed field that a packed record or a variant part places where HNIR cannot"),
    ("a late-bound call", "program P; var V: Variant; begin V := 1; V.Go; end.", "a call late-bound through a variant"),
    ("an interface's method pointer", "program P; type IFoo = interface procedure Go; end; TFoo = class(TInterfacedObject, IFoo) procedure Go; end; TM = procedure of object; procedure TFoo.Go; begin end; var I: IFoo; M: TM; begin I := TFoo.Create; M := I.Go; end.",
        "an interface's method as a procedural value"),
    ("a COM method's record of a string", "program P; type R = record S: string; end; IC = interface(IUnknown) ['{0000010C-0000-0000-C000-000000000046}'] function Go(const V: R): Integer; stdcall; end; var C: IC; V: R; begin if C <> nil then C.Go(V); end.",
        "a COM method's parameter of this type"),
    ("a safecall method's string", "program P; type IC = interface(IUnknown) ['{0000010C-0000-0000-C000-000000000046}'] function Name: string; safecall; end; var C: IC; begin if C <> nil then WriteLn(C.Name); end.",
        "a COM method's result of this type"),
    ("a COM method's var IUnknown", "program P; type IC = interface(IUnknown) ['{0000010C-0000-0000-C000-000000000046}'] function Go(var U: IUnknown): HRESULT; stdcall; end; var C: IC; U: IUnknown; begin if C <> nil then C.Go(U); end.",
        "a COM method's parameter of this type"),
    ("a COM method's WideString by value", "program P; type IC = interface(IUnknown) ['{0000010C-0000-0000-C000-000000000046}'] function Go(const S: WideString): HRESULT; stdcall; end; var C: IC; begin if C <> nil then C.Go('x'); end.",
        "a COM method's parameter of this type"),
    ("a COM method's var dynamic array", "program P; type TA = array of Integer; IC = interface(IUnknown) ['{0000010C-0000-0000-C000-000000000046}'] function Go(var A: TA): HRESULT; stdcall; end; var C: IC; A: TA; begin if C <> nil then C.Go(A); end.",
        "a COM method's parameter of this type"),
    ("a class implementing a COM method with a dynamic array", "program P; type TA = array of Integer; IC = interface(IUnknown) ['{0000010C-0000-0000-C000-000000000046}'] function Go(A: TA): HRESULT; stdcall; end; TC = class(TInterfacedObject, IC) function Go(A: TA): HRESULT; stdcall; end; function TC.Go(A: TA): HRESULT; begin Result := 0; end; var C: IC; begin C := TC.Create; end.",
        "a class implementing a COM method with a dynamic array parameter"),
    ("a Pascal interface for Windows' untyped out", "program P; type IP = interface ['{6F1C2A42-8D3B-4E57-9A61-2B7C4D5E6F71}'] procedure X; end; function CoCreateInstance(const clsid: TGUID; unkOuter: Pointer; dwClsContext: Cardinal; const iid: TGUID; out pv): HRESULT; stdcall; external 'ole32.dll'; var U: IP; G: TGUID; begin CoCreateInstance(G, nil, 1, G, U); end.",
        "a Pascal interface given to an untyped parameter of an external routine or a COM method"),
    ("a COM interface's GUID for a Pascal interface", "program P; uses System.SysUtils; type IC = interface(IUnknown) ['{0000010C-0000-0000-C000-000000000046}'] function Go: Integer; stdcall; end; IP = interface ['{6F1C2A42-8D3B-4E57-9A61-2B7C4D5E6F72}'] procedure X; end; var U: IInterface; P: IP; begin if Supports(U, IC, P) then WriteLn('yes'); end.",
        "an interface's reference asked for by the GUID of an interface of the other kind, COM or Pascal"),
    ("an import by an index of 0","program P; procedure Q; stdcall; external 'user32.dll' index 0; begin Q; end.", "an external routine's index outside 1 to 65535"),
    ("an interface to an external routine", "program P; type IP = interface ['{6F1C2A42-8D3B-4E57-9A61-2B7C4D5E6F70}'] procedure X; end; procedure Q(const I: IP); stdcall; external 'user32.dll' name 'Q'; begin Q(nil); end.",
        "an external routine's parameter of an interface or a class reference"),
    ("a method pointer to an external routine", "program P; type TE = procedure of object; procedure Q(E: TE); stdcall; external 'user32.dll' name 'Q'; begin Q(nil); end.",
        "an external routine's parameter of a method pointer or a method reference"),
    ("a var string to an external routine", "program P; procedure Q(var S: string); stdcall; external 'user32.dll' name 'Q'; var S: string; begin Q(S); end.",
        "an external routine's var or out parameter of a string, a dynamic array or a procedural type"),
    ("a string from an external routine", "program P; function Q: string; stdcall; external 'user32.dll'; begin Q; end.",
        "an external routine's result of a string, a dynamic array, an interface or a procedural type"),
    // A library's exports: routines whose parameters and results are primitives or pointers (TO-DO-PAS "Native Pascal: Libraries").
    ("an exported routine's string", "library P; procedure Q(const S: string); begin end; exports Q; end.", "an exported routine's parameter of this type"),
    ("an export of a variable", "library P; var X: Integer; exports X; end.", "an export of what is not a routine of the program or its units"),
    // External routines' addresses and procedural values (TO-DO-PAS "Native Pascal: External Routines' Addresses").
    ("the address of one of the compiler's operations", "program P; var P: Pointer; begin P := @_GetInterface; end.", "the address of a routine that is one of the compiler's operations"),
    // A record cast to another record of its size where either holds a counted reference, whose bits would not be counted
    // (TO-DO-PAS "Native Pascal: A Record Cast to Another Record of Its Size").
    ("a record of a string cast to a record of a pointer", "program P; type TS = record S: string; end; TR = record P: Pointer; end; var A: TS; B: TR; begin B := TR(A); end.",
        "a conversion from P.TS to P.TR"),
    // Typecasts between references and ordinals that dcc64 takes and npas cannot give Delphi's bits of (TO-DO-PAS "Native
    // Pascal: Long Strings, Dynamic Arrays and Procedural Values Cast To and From Ordinals"): a string seen as an integer
    // passed by reference, whose place holds the platform's reference, not the data's address.
    ("a string cast to a NativeInt as a var argument", "program P; procedure Show(var N: NativeInt); begin WriteLn(N <> 0); end; var S: string; begin S := 'abc'; Show(NativeInt(S)); end.",
        "a long string, a dynamic array or a plain procedural value cast to or from an ordinal, passed by reference"),
    // A routine or an anonymous method of a TBox<NativeInt> given to a procedural type of a TBox<Int64>, one instance to dcc64
    // 37.0 on Win64, two in npas, which no thunk converts (TO-DO-PAS "Native Pascal: A Routine Given to a Procedural Type That
    // Names NativeInt's Other Type"; the Language Reference's section 16, item 32).
    ("a TBox<NativeInt> routine as a procedural value of TBox<Int64>",
        "program P; type TBox<T> = class end; TP = procedure(X: TBox<Int64>); procedure Q(X: TBox<NativeInt>); begin end; var F: TP; begin F := Q; end.",
        "a routine as a procedural value whose type names a generic instance of Int64 where the routine names one of NativeInt (or UInt64 and NativeUInt)"),
    ("a TBox<NativeInt> anonymous method of a reference of TBox<Int64>",
        "program P; type TBox<T> = class end; TR = reference to procedure(X: TBox<Int64>); var F: TR; begin F := procedure(X: TBox<NativeInt>) begin end; end.",
        "an anonymous method whose type names a generic instance of Int64 where it names one of NativeInt (or UInt64 and NativeUInt)"),
];
for (int r = 0; r < refusals.Length; r++)
{
    var (name, source, message) = refusals[r];
    checks++;
    if (compiler is not null)
    {
        // npas's messages: the refusal at its place (P.dpr(line,col): error NP0001: …), and no executable.
        var refusalFolder = Directory.CreateDirectory(Path.Combine(output, "refusals", (r + 1).ToString())).FullName;
        var file = Path.Combine(refusalFolder, "P.dpr");
        File.WriteAllText(file, source);
        var (code, written) = RunCompiler(compiler, [file, "-O0"]);
        bool located = written.Split('\n').Any(line => line.Contains("P.dpr(", StringComparison.Ordinal) && line.Contains(": error NP0001: ", StringComparison.Ordinal)
            && line.Contains(message, StringComparison.Ordinal));
        if (code == 0 || !located) failures.Add($"refusal of {name}: expected NP0001 \"{message}\", got exit code {code}:{Environment.NewLine}{written}");
        continue;
    }
    var result = FrontendHost.Compile(new PascalFrontend(), new SourceModule("P", [new SourceDocument(@"C:\PascalExecution\P.dpr", source)]));
    bool refused = result.Module is null && result.Diagnostics.Any(d => d.Id == "NP0001" && d.Span is not null && d.Message.Contains(message, StringComparison.Ordinal));
    if (!refused) failures.Add($"refusal of {name}: expected NP0001 \"{message}\", got " + string.Join("; ", result.Diagnostics));
}

// threadvar (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"): its variables thread-local globals, the others not,
// and so the run-time library's state of a thread (TO-DO-PAS "Native Pascal: Threads"): the console's buffer and
// InOutRes (ThreadVariables, Threads and RoutineAddresses show threads with their own).
{
    checks++;
    var threaded = FrontendHost.Compile(new PascalFrontend(), new SourceModule("P", [new SourceDocument(@"C:\PascalExecution\P.dpr",
        "program P; threadvar Counter: Integer; Name: string; var Shared: Integer; begin Counter := 1; Name := 'a'; Shared := Counter; WriteLn(IOResult); end.")]));
    var locals = threaded.Module is null ? "no module" : string.Join(" ", threaded.Module.Globals.Select(g => (g.ThreadLocal ? "thread-local " : "") + g.Name));
    bool ThreadLocal(string name, bool expected) => threaded.Module?.Globals.Any(g => g.Name == name && g.ThreadLocal == expected) == true;
    if (!ThreadLocal("P.Counter", true) || !ThreadLocal("P.Name", true) || !ThreadLocal("P.Shared", false) || !ThreadLocal("System.OutputBuffer", true)
        || !ThreadLocal("System.InOutRes", true))
        failures.Add("threadvar: Counter, Name, System's OutputBuffer and InOutRes thread-local, Shared not; got " + locals + "; " + string.Join("; ", threaded.Diagnostics));
}

// The target (Documents/architecture/frontend-contract-v1-draft.md, section 2.1; TO-DO-PAS "Native Pascal: The Frontend Contract 2.0's
// Target and Capabilities"; macOS Part 11): the frontend builds for Windows x64 and macOS (arm64/x64) and refuses other targets before
// it reads anything, NP0006 naming both, Windows on ARM and Windows x64 of another ABI version alike.
foreach (var target in new[] { new TargetDescription("aarch64-pc-windows-msvc", TargetDescription.WindowsX64.AbiVersion, 8),
    TargetDescription.WindowsX64 with { AbiVersion = TargetDescription.WindowsX64.AbiVersion - 1 } })
{
    checks++;
    var other = FrontendHost.Compile(new PascalFrontend(), new SourceModule("P", [new SourceDocument(@"C:\PascalExecution\P.dpr", "program P; begin WriteLn(42); end.")]),
        new FrontendOptions(NativeCompiler.Hnir.Verifier.PlatformCapabilities) { Target = target });
    var expected = $"Native Pascal builds for {TargetDescription.WindowsX64}, {TargetDescription.WindowsArm64}, {TargetDescription.WindowsX86}, {TargetDescription.MacOsArm64}, {TargetDescription.MacOsX64}, {TargetDescription.LinuxX64} or {TargetDescription.LinuxArm64}, not for {target}";
    if (other.Module is not null || other.Diagnostics is not [{ Id: "NP0006", Severity: Severity.Error, Span: null } refusal] || refusal.Message != expected)
        failures.Add($"the target {target}: expected NP0006 \"{expected}\" alone, got " + string.Join("; ", other.Diagnostics));
}

// npas: each run's exit code, and the executable it builds and what that writes, or the HNIR listing it writes (a .hnir) and
// a line it holds, or what npas writes.
var commandLine = Path.Combine(FindRoot(), "tests", "PascalExecution", "command-line");
var built = Path.Combine(output, "command-line");
Directory.CreateDirectory(built);
string Source(string name) => Path.Combine(commandLine, name);
var options = Source("Options.dpr");
var response = Path.Combine(built, "options.rsp");
File.WriteAllLines(response, ["# options for npas", "-U", Source("units"), "-I" + Source("include"), "-o", Path.Combine(built, "Quiet.exe"), "", options]);
var loud = Lines("LOUD", "42", "hello from the include file");
// Units as .nlib files (TO-DO-PAS "Native Pascal: Units as .nlib"): Base's and Middle's written, Top and UsesBoxes copied alone
// into a folder without the units' sources, and the .nlib files of a changed Base and of Boxes.
var nlibs = Path.Combine(built, "nlib");
if (Directory.Exists(nlibs)) Directory.Delete(nlibs, recursive: true);
Directory.CreateDirectory(Path.Combine(nlibs, "changed"));
string Nlib(string name) => Path.Combine(nlibs, name);
File.Copy(Source(Path.Combine("nlib", "Top.dpr")), Nlib("Top.dpr"));
File.Copy(Source(Path.Combine("nlib", "UsesBoxes.dpr")), Nlib("UsesBoxes.dpr"));
// Include files kept in a unit's .nlib (TO-DO-PAS "Native Pascal: Include Files in a Unit's .nlib"): UsesIncluded copied alone,
// without Included's and IncludedGeneric's include files, and built from their sources too.
File.Copy(Source(Path.Combine("nlib", "UsesIncluded.dpr")), Nlib("UsesIncluded.dpr"));
// Shapes.Declared's client copied alone, without the unit's source (TO-DO-PAS "Native Pascal: A Unit's .nlib Declarations of Format 3.0").
File.Copy(Source(Path.Combine("nlib", "UsesDeclared.dpr")), Nlib("UsesDeclared.dpr"));
// Makers.Derived's client copied alone, without its units' sources (the across draft's section 7.11, item 1).
File.Copy(Source(Path.Combine("nlib", "UsesMakers.dpr")), Nlib("UsesMakers.dpr"));
var included = Lines("(20, 30) (0, 0) included", "LOUD!", "b 1 2");
// programs\FinalizationAcross's output, as its (* Output: … *) comment has it, dcc64 37.0's.
var across = Lines("FinalAcrossBase: initialization", "program: started", "FinalAcrossEnder: ending FinalAcrossBase and FinalAcrossQuiet",
    "FinalAcrossBase: finalization", "FinalAcrossEnder: ended them", "program: ended", "FinalAcrossEnder: finalization");
// Two units of one name from two modules (TO-DO-PAS "Native Pascal: Units of One Name From Two Modules"): VendorA's and
// VendorB's Awesome.Text, and VendorA's Awesome.Extra built against VendorA's, named with their modules in front, given short
// names, and named by their .nlib files; NP0004 where a source does not tell them apart. Awesome.Extra beside the two with
// VendorB's named first, given in either order, binds to VendorA's by its hash (TO-DO-PAS "Native Pascal: F2051 for a Unit
// Built Against a Twin Named Second in the Uses Clause"). Each twin's classes made by a unit built against it, VendorB's, the
// second, by Awesome.Counts, and by the program, through makers named under the twin's prefix (TO-DO-PAS "Native Pascal: A
// Twin Unit's Makers Renamed by UnitLibrary.OwnNames"). VendorA's and VendorB's Shared.Shapes, whose classes implement
// interfaces through methods that are not virtual and by delegation, with Shared.UseA and Shared.UseB built against each:
// the names derived from each twin's (its interfaces' thunks and queries, its routine's address thunks) named under its
// prefix (TO-DO-PAS "Native Pascal: A Twin Unit's Interface Thunks Renamed by UnitLibrary.OwnNames").
foreach (var program in new[] { "UsesTwoModules.dpr", "UsesTwoAliases.dpr", "UsesTwoFiles.dpr", "UsesAmbiguous.dpr", "UsesTwinNamedSecond.dpr", "UsesTwinMakers.dpr",
    "UsesTwinThunks.dpr", "UsesTwinDelegates.dpr", "UsesTwinQueries.dpr", "UsesTwinComQueries.dpr", "UsesTwinAddresses.dpr" })
    File.Copy(Source(Path.Combine("nlib", program)), Nlib(program));
string Vendor(string vendor, string unit) => Source(Path.Combine("nlib", "modules", vendor, unit + ".pas"));
string[] TwoVendors() => ["--reference", "VendorA=" + Nlib("VendorA.nlib"), "--reference", "VendorB=" + Nlib("VendorB.nlib")];
string[] ShapeVendors() => ["--reference", "VendorA=" + Nlib("ShapesA.nlib"), "--reference", "VendorB=" + Nlib("ShapesB.nlib")];
string[] ShapeUsers() => ["-l", Nlib("UseA.nlib"), "-l", Nlib("UseB.nlib")];
var vendorsStart = Lines("VendorA's Awesome.Text starts", "VendorB's Awesome.Text starts");
var vendorsEnd = Lines("VendorB's Awesome.Text ends", "VendorA's Awesome.Text ends");
var twoModules = vendorsStart + Lines("A does this", "B does that, 9", "B does that, 9", "A does this; A does this", "Hello, Ann (A) / Hi, Bob (B1) / Hi, Bea (B2)",
    "TGreeter TGreeter TRUE FALSE", "8 12 6", "VendorA 3, VendorB 2") + vendorsEnd;
var twoAliases = vendorsStart + Lines("A does this | B does that, 9 | B does that, 9", "Hello, Cy (A)", "VendorA 1, VendorB 2") + vendorsEnd;
var twoFiles = vendorsStart + Lines("VendorA: A does this", "VendorB: B does that, 9") + vendorsEnd;
var twinNamedSecond = Lines("VendorB's Awesome.Text starts", "VendorA's Awesome.Text starts", "A does this; A does this", "A does this", "B does that, 9",
    "Hello, Ann (A) TRUE FALSE", "8 12 3", "VendorA 3, VendorB 1", "VendorA's Awesome.Text ends", "VendorB's Awesome.Text ends");
var twinMakers = vendorsStart + Lines("Hello, Ann (A) / Hi, Bob (B1) / Hi, Cy (B1)", "FALSE TRUE TRUE", "2 12 22", "5 34") + vendorsEnd;
// A C# library's .nlib as ncs writes one, made from its declarations, and the core's, the newest in its cache (TO-DO-PAS "Native
// Pascal: --show-nlib of a C# Library"; Documents/architecture/pascal-csharp-across-draft.md, section 8.11, item 11), each listed by
// --show-nlib as the platform lists it, then as the units npas generates of the namespaces it declares; the library's against the
// core, found in --library-path's folder by its declarations' hash. The cache holds the correctly rounded math library's files too
// (CoreMath-key.nlib; Documents/architecture/core-math-library-v1-draft.md, section 8.1), which are not the core's.
var coreCache = NativeCoreFolders.Cache();
var coreNlib = coreCache is not null && Directory.Exists(coreCache)
    ? new DirectoryInfo(coreCache).GetFiles("*.nlib").Where(f => !f.Name.StartsWith(NativeCoreFolders.MathName + "-", StringComparison.OrdinalIgnoreCase))
        .OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()?.FullName : null;
if (coreNlib is null) failures.Add($"no core's .nlib in its cache ({coreCache}) for --show-nlib to list: ncs writes it there as it builds a program, as FrontendContract does");
coreNlib ??= Nlib("NativeCore.nlib");
var csharpShapes = Nlib(Path.Combine("csharp", "Across.Shapes.nlib"));
WriteCSharpLibrary(csharpShapes, coreNlib);
// A run-time library with an error in one unit (TO-DO-PAS "npas: --build-rtl Reports a Unit That Fails"), each a copy with a
// line put into a unit: a space lost after procedure in System.SysUtils, which nearly every unit uses, and in System.Zip, the
// last unit written, a unit that does not parse, which left the order with the units before it and --build-rtl exiting 0;
// and an undeclared identifier in System.Zip.
const string LostSpace = "procedureBroken; begin end;";
int sysUtilsLine = RuntimeLibraryWithLine(compiler, Path.Combine(built, "rtl-sysutils"), "System.SysUtils", LostSpace);
int zipLine = RuntimeLibraryWithLine(compiler, Path.Combine(built, "rtl-zip"), "System.Zip", LostSpace);
int undeclaredLine = RuntimeLibraryWithLine(compiler, Path.Combine(built, "rtl-undeclared"), "System.Zip", "procedure Broken; begin Missing; end;");
// Sources whose diagnostics are on the lines dcc64 37.0 counts (TO-DO-PAS "Native Pascal: The End of File's Line and Lone CR Line
// Ends"), written here, as git keeps no lone CR: a CR alone ends a line, and the end of file found where something was expected is
// on the line after the file's last, column 1, with and without a line end after its last line; where dcc64 reads the end of file
// more than once before it reports it, a line further for each reading, the shared driver printing the offset Length + 1 + k k lines
// after the line after the last (TO-DO-PAS "Native Pascal: The End of File Read More Than Once and Its Messages"): a program's
// heading alone, two lines, dcc64's line 6.
var loneCr = Path.Combine(built, "LoneCR.dpr");
var headingAlone = Path.Combine(built, "HeadingAlone.dpr");
File.WriteAllText(headingAlone, "program HeadingAlone;\r\n{$APPTYPE CONSOLE}\r\n");
File.WriteAllText(loneCr, "program LoneCR;\r{$APPTYPE CONSOLE}\rbegin\r  X := 1;\rend.\r");
var endsEarly = Path.Combine(built, "EndsEarly.dpr");
File.WriteAllText(endsEarly, "program EndsEarly;\r\n{$APPTYPE CONSOLE}\r\nbegin\r\n  WriteLn(1);\r\n  WriteLn(2);\r\n  WriteLn(2)");
var loneCrEarly = Path.Combine(built, "LoneCREarly.dpr");
File.WriteAllText(loneCrEarly, "program LoneCREarly;\r{$APPTYPE CONSOLE}\rbegin\r  WriteLn(1);\r  WriteLn(2)\r");
(string Name, string[] Arguments, int ExitCode, string? Executable, string Expected)[] runs =
[
    ("a source of lone CR line ends", [loneCr, "-E", built], 1, null, "LoneCR.dpr(4,3): error E2003: Undeclared identifier: 'X'"),
    ("a source that ends early", [endsEarly, "-E", built], 1, null, "EndsEarly.dpr(7,1): error E2029: 'END' expected but end of file found"),
    ("a source of lone CR line ends that ends early", [loneCrEarly, "-E", built], 1, null,
        "LoneCREarly.dpr(7,1): error E2029: 'END' expected but end of file found"),
    ("a program's heading alone", [headingAlone, "-E", built], 1, null,
        "HeadingAlone.dpr(6,1): error E2029: Declaration expected but end of file found"),
    ("--help", ["--help"], 0, null, "--unit-path <folders>"),
    ("--version", ["--version"], 0, null, "npas 0.1"),
    ("an unknown option", ["--bogus", options], 2, null, "unknown option --bogus"),
    ("no sources", ["-O0"], 2, null, "no sources"),
    ("a missing source", [Source("Missing.dpr"), "-E", built], 1, null, "npas: error:"),
    ("a unit not found", [options, "-I", Source("include"), "-E", built], 1, null, "F2613"),
    // A diagnostic in a unit found on the unit path, by its line and column (TO-DO-PAS "npas: Lines and Columns of Diagnostics in Units").
    ("a diagnostic in a unit on the unit path", [Source("UsesBroken.dpr"), "-U", Source("units"), "-E", built], 1, null,
        Path.Combine("units", "Broken.pas") + "(12,22): error E2003: Undeclared identifier: 'Missing'"),
    // The same in a unit of code-page bytes (TO-DO-PAS "Native Pascal: A Code-Page Unit's Diagnostic Columns, as the Platform
    // Reads the Unit"): its first line's bytes C3 A9 E9 are not UTF-8, so npas reads the unit in the ANSI code page, three
    // characters, and the platform places the message in npas's text (IDocumentReading): (7,3), where a UTF-8 read, two
    // characters there, puts it at (7,4); dcc64 37.0 reports the error on line 7.
    ("a diagnostic in a code-page unit on the unit path", [Source("UsesCodePageBroken.dpr"), "-U", Source("units"), "-E", built], 1, null,
        Path.Combine("units", "CodePageBroken.pas") + "(7,3): error E2003: Undeclared identifier: 'Missing'"),
    // Resources of {$R} directives (TO-DO-PAS "npas: Resources of {$R} Directives"): a file not found, a form that is not one,
    // a file found in a resource folder (-R, --resource-path) by its name without .res.
    ("a resource file not found", [Source("MissingResource.dpr"), "-E", built], 1, null, "E1026: File not found: 'Missing.res'"),
    ("a form file that is not one", [Source("BrokenForm.dpr"), "-E", built], 1, null, "NP0005: Error in the form file"),
    ("-R and --resource-path", [Source("ResourcePath.dpr"), "-R" + Source("units"), "--resource-path", Source("resources"), "-E", built], 0,
        Path.Combine(built, "ResourcePath.exe"), Lines("Hello from a resource file")),
    ("-U, -I, -D and -E joined to their values", ["-U" + Source("units"), "-I" + Source("include"), "-DLOUD", "-E" + built, options], 0,
        Path.Combine(built, "Options.exe"), loud),
    ("--unit-path, --include-path, --define and -o", ["--unit-path", Source("units"), "--include-path", Source("include"), "--define", "LOUD", "-o",
        Path.Combine(built, "Loud.exe"), options], 0, Path.Combine(built, "Loud.exe"), loud),
    ("-U, -I, -D and -E before their values", ["-U", Source("units"), "-I", Source("include"), "-D", "LOUD;OTHER", "-E", Path.Combine(built, "Folder"), options], 0,
        Path.Combine(built, "Folder", "Options.exe"), loud),
    ("a unit named after the program", [options, Path.Combine(Source("units"), "Far.pas"), "-I", Source("include"), "-o", Path.Combine(built, "Named.exe")], 0,
        Path.Combine(built, "Named.exe"), Lines("quiet", "42", "hello from the include file")),
    ("a response file", ["@" + response], 0, Path.Combine(built, "Quiet.exe"), Lines("quiet", "42", "hello from the include file")),
    // A typed constant of a static array of numbers, a global of its bytes (TO-DO-PAS "Native Pascal: Typed Constants of Numbers as
    // Read-Only Data"); one that is a record's field copied at once from its bytes (TO-DO-PAS "Native Pascal: Transcendental
    // Functions"), its count a NativeInt, HNIR's nint (TO-DO-PAS "Native Pascal: C#'s int* and nint as One Type With Pascal's
    // PInteger and NativeInt in Generics").
    ("--emit-hnir of a constant table", [Source("ConstantTable.dpr"), "--emit-hnir", Path.Combine(built, "ConstantTable.hnir"), "--listings-without-spans",
        "-o", Path.Combine(built, "ConstantTable.exe")], 0, Path.Combine(built, "ConstantTable.hnir"),
        "global ConstantTable.Words: array[4] of u16 data 8 bytes sha256 ea99f710d9d0b8ba192295c969a63ed7ce8fc5743da20d2057fa2b6d2c404bfb"),
    ("--emit-hnir of a record's constant table", [Source("ConstantRecordTable.dpr"), "--emit-hnir", Path.Combine(built, "ConstantRecordTable.hnir"),
        "--listings-without-spans", "-o", Path.Combine(built, "ConstantRecordTable.exe")], 0, Path.Combine(built, "ConstantRecordTable.hnir"),
        "call System._Move(convert(call System._PCharOf(\"\\u0001\\u0002\\u0003\\u0004\") → u8*), convert(&global ConstantRecordTable.Held.ConstantRecordTable.TWords::Words.\"array[4] of u16\"::items → u8*), (nint)8)"),
    ("--emit-nlib of a unit", [Source(Path.Combine("nlib", "Base.pas")), "--emit-nlib", Nlib("Base.nlib")], 0, Nlib("Base.nlib"), ""),
    ("--emit-nlib against a .nlib", [Source(Path.Combine("nlib", "Middle.pas")), "--emit-nlib", Nlib("Middle.nlib"), "--nlib-version", "1.2", "-l", Nlib("Base.nlib")], 0,
        Nlib("Middle.nlib"), ""),
    ("-l with units' .nlib files and not their sources", [Nlib("Top.dpr"), "-l", Nlib("Base.nlib"), "--library", Nlib("Middle.nlib"), "-o", Nlib("Top.exe")], 0,
        Nlib("Top.exe"), Lines("hello from Base", "hello from Base, hello from Base")),
    ("--show-nlib", ["--show-nlib", Nlib("Middle.nlib")], 0, null, "Middle 1.2: native-pascal (delphi-13"),
    ("--show-nlib of a dependency", ["--show-nlib", Nlib("Middle.nlib")], 0, null, "depends on    Base "),
    // The platform's listing, with its references line, then the Pascal view (TO-DO-PAS "Native Pascal: npas on the Platform's Command Line").
    ("--show-nlib's references line", ["--show-nlib", Nlib("Middle.nlib")], 0, null, "references    "),
    ("--show-nlib's Pascal view", ["--show-nlib", Nlib("Middle.nlib")], 0, null, "// Middle.pas"),
    ("a .nlib not found", [Nlib("Top.dpr"), "-l", Nlib("Missing.nlib"), "-o", Nlib("Missing.exe")], 1, null, "F2613"),
    ("a file that is not a .nlib", [Nlib("Top.dpr"), "-l", options, "-o", Nlib("Bad.exe")], 1, null, "F2048: Bad unit format: "),
    ("--emit-nlib of another version of a unit", [Source(Path.Combine("nlib", "changed", "Base.pas")), "--emit-nlib", Nlib(Path.Combine("changed", "Base.nlib"))], 0,
        Nlib(Path.Combine("changed", "Base.nlib")), ""),
    ("a .nlib built against another version of a unit", [Nlib("Top.dpr"), "-l", Nlib(Path.Combine("changed", "Base.nlib")), "-l", Nlib("Middle.nlib"), "-o", Nlib("Other.exe")], 1,
        null, "F2051: Unit Middle was compiled with a different version of Base"),
    ("a unit not given as a .nlib nor found", [Nlib("Top.dpr"), "-l", Nlib("Middle.nlib"), "-o", Nlib("Alone.exe")], 1, null, "F2613"),
    // A unit's .nlib that a .nlib given depends on and the command line does not name, found in --library-path's folder by its name
    // and hash (TO-DO-PAS "Native Pascal: npas on the Platform's Command Line"); NATIVE_COMPILER_LIBRARIES' folder after the runs.
    ("--emit-nlib of a unit into a folder of libraries", [Source(Path.Combine("nlib", "Base.pas")), "--emit-nlib", Nlib(Path.Combine("found", "Base.nlib"))], 0,
        Nlib(Path.Combine("found", "Base.nlib")), ""),
    ("a unit's .nlib found in --library-path's folder", [Nlib("Top.dpr"), "-l", Nlib("Middle.nlib"), "--library-path", Nlib("found"), "-o", Nlib("LibraryPath.exe")], 0,
        Nlib("LibraryPath.exe"), Lines("hello from Base", "hello from Base, hello from Base")),
    ("a unit's .nlib found in --library-path's folder of a module", [Nlib("Top.dpr"), "-l", Nlib("Middle.nlib"), "--library-path", "Found=" + Nlib("found"),
        "-o", Nlib("LibraryPathModule.exe")], 0, Nlib("LibraryPathModule.exe"), Lines("hello from Base", "hello from Base, hello from Base")),
    ("--emit-nlib of a unit with a generic", [Source(Path.Combine("nlib", "Boxes.pas")), "--emit-nlib", Nlib("Boxes.nlib")], 0, Nlib("Boxes.nlib"), ""),
    ("a .nlib's generic instantiated", [Nlib("UsesBoxes.dpr"), "-l", Nlib("Boxes.nlib"), "-o", Nlib("UsesBoxes.exe")], 0, Nlib("UsesBoxes.exe"), Lines("1")),
    ("--emit-nlib of a unit with include files", [Source(Path.Combine("nlib", "Included.pas")), "--emit-nlib", Nlib("Included.nlib")], 0, Nlib("Included.nlib"), ""),
    ("--emit-nlib of a unit with generics and an include file", [Source(Path.Combine("nlib", "IncludedGeneric.pas")), "--emit-nlib", Nlib("IncludedGeneric.nlib")], 0,
        Nlib("IncludedGeneric.nlib"), ""),
    ("units' include files from their .nlib files", [Nlib("UsesIncluded.dpr"), "-l", Nlib("Included.nlib"), "-l", Nlib("IncludedGeneric.nlib"), "-o", Nlib("UsesIncluded.exe")], 0,
        Nlib("UsesIncluded.exe"), included),
    ("units with include files from their sources", [Source(Path.Combine("nlib", "UsesIncluded.dpr")), "-o", Path.Combine(built, "UsesIncluded.exe")], 0,
        Path.Combine(built, "UsesIncluded.exe"), included),
    // A unit's finalization named by another unit's code across a .nlib (TO-DO-PAS "Native Pascal: A Unit's .nlib Calling Another
    // Unit's Finalization"): programs\FinalizationAcross with FinalAcrossEnder's .nlib written against its units' sources, which the
    // program is built with, and with FinalAcrossEnder's source and its units' .nlib files, each at -O0 and -O2.
    ("--emit-nlib of a unit naming its units' finalization", [Path.Combine(folder, "FinalAcrossEnder.pas"), "--emit-nlib", Nlib("FinalAcrossEnder.nlib")], 0,
        Nlib("FinalAcrossEnder.nlib"), ""),
    ("its units' finalization named by a unit's .nlib", [Path.Combine(folder, "FinalizationAcross.dpr"), "-l", Nlib("FinalAcrossEnder.nlib"), "-o",
        Nlib("EnderNlib.exe")], 0, Nlib("EnderNlib.exe"), across),
    ("its units' finalization named by a unit's .nlib at -O2", [Path.Combine(folder, "FinalizationAcross.dpr"), "-l", Nlib("FinalAcrossEnder.nlib"), "-O2", "-o",
        Nlib("EnderNlibO2.exe")], 0, Nlib("EnderNlibO2.exe"), across),
    ("--emit-nlib of a unit with a finalization section", [Path.Combine(folder, "FinalAcrossBase.pas"), "--emit-nlib", Nlib("FinalAcrossBase.nlib")], 0,
        Nlib("FinalAcrossBase.nlib"), ""),
    ("--emit-nlib of a unit with nothing to finalize", [Path.Combine(folder, "FinalAcrossQuiet.pas"), "--emit-nlib", Nlib("FinalAcrossQuiet.nlib")], 0,
        Nlib("FinalAcrossQuiet.nlib"), ""),
    ("units' .nlib files' finalization named by a unit's source", [Path.Combine(folder, "FinalizationAcross.dpr"), "-l", Nlib("FinalAcrossBase.nlib"), "-l",
        Nlib("FinalAcrossQuiet.nlib"), "-o", Nlib("EnderSource.exe")], 0, Nlib("EnderSource.exe"), across),
    ("units' .nlib files' finalization named by a unit's source at -O2", [Path.Combine(folder, "FinalizationAcross.dpr"), "-l", Nlib("FinalAcrossBase.nlib"), "-l",
        Nlib("FinalAcrossQuiet.nlib"), "-O2", "-o", Nlib("EnderSourceO2.exe")], 0, Nlib("EnderSourceO2.exe"), across),
    ("--emit-nlib of VendorA's Awesome.Text", [Vendor("VendorA", "Awesome.Text"), "--emit-nlib", Nlib("VendorA.nlib")], 0, Nlib("VendorA.nlib"), ""),
    ("--emit-nlib of VendorB's Awesome.Text", [Vendor("VendorB", "Awesome.Text"), "--emit-nlib", Nlib("VendorB.nlib")], 0, Nlib("VendorB.nlib"), ""),
    ("--emit-nlib of a unit built against VendorA's Awesome.Text", [Vendor("VendorA", "Awesome.Extra"), "--emit-nlib", Nlib("Extra.nlib"), "-l", Nlib("VendorA.nlib")], 0,
        Nlib("Extra.nlib"), ""),
    ("--emit-nlib of a unit built against VendorB's Awesome.Text", [Vendor("VendorB", "Awesome.Counts"), "--emit-nlib", Nlib("Counts.nlib"), "-l", Nlib("VendorB.nlib")], 0,
        Nlib("Counts.nlib"), ""),
    ("units of one name named with their modules in front", [Nlib("UsesTwoModules.dpr"), .. TwoVendors(), "-l", Nlib("Extra.nlib"), "-o", Nlib("UsesTwoModules.exe")], 0,
        Nlib("UsesTwoModules.exe"), twoModules),
    ("units of one name given short names", [Nlib("UsesTwoAliases.dpr"), .. TwoVendors(), "-o", Nlib("UsesTwoAliases.exe")], 0, Nlib("UsesTwoAliases.exe"), twoAliases),
    ("units of one name named by their .nlib files", [Nlib("UsesTwoFiles.dpr"), "-o", Nlib("UsesTwoFiles.exe")], 0, Nlib("UsesTwoFiles.exe"), twoFiles),
    ("a unit built against the unit of one name named second in the uses clause", [Nlib("UsesTwinNamedSecond.dpr"), .. TwoVendors(), "-l", Nlib("Extra.nlib"),
        "-o", Nlib("UsesTwinNamedSecond.exe")], 0, Nlib("UsesTwinNamedSecond.exe"), twinNamedSecond),
    ("a unit built against the unit of one name named second in the uses clause and given second", [Nlib("UsesTwinNamedSecond.dpr"), "-l", Nlib("Extra.nlib"),
        "--reference", "VendorB=" + Nlib("VendorB.nlib"), "--reference", "VendorA=" + Nlib("VendorA.nlib"), "-o", Nlib("UsesTwinGivenSecond.exe")], 0,
        Nlib("UsesTwinGivenSecond.exe"), twinNamedSecond),
    ("each unit of one name's classes made by a unit built against it and by the program", [Nlib("UsesTwinMakers.dpr"), .. TwoVendors(), "-l", Nlib("Extra.nlib"),
        "-l", Nlib("Counts.nlib"), "-o", Nlib("UsesTwinMakers.exe")], 0, Nlib("UsesTwinMakers.exe"), twinMakers),
    ("--emit-nlib of VendorA's Shared.Shapes", [Vendor("VendorA", "Shared.Shapes"), "--emit-nlib", Nlib("ShapesA.nlib")], 0, Nlib("ShapesA.nlib"), ""),
    ("--emit-nlib of VendorB's Shared.Shapes", [Vendor("VendorB", "Shared.Shapes"), "--emit-nlib", Nlib("ShapesB.nlib")], 0, Nlib("ShapesB.nlib"), ""),
    ("--emit-nlib of a unit built against VendorA's Shared.Shapes", [Vendor("VendorA", "Shared.UseA"), "--emit-nlib", Nlib("UseA.nlib"), "-l", Nlib("ShapesA.nlib")], 0,
        Nlib("UseA.nlib"), ""),
    ("--emit-nlib of a unit built against VendorB's Shared.Shapes", [Vendor("VendorB", "Shared.UseB"), "--emit-nlib", Nlib("UseB.nlib"), "-l", Nlib("ShapesB.nlib")], 0,
        Nlib("UseB.nlib"), ""),
    ("units of one name whose classes implement interfaces through methods that are not virtual", [Nlib("UsesTwinThunks.dpr"), .. ShapeVendors(),
        "-o", Nlib("UsesTwinThunks.exe")], 0, Nlib("UsesTwinThunks.exe"), Lines("4 5 9 10", "4 6")),
    ("units of one name whose classes implement an interface by delegation", [Nlib("UsesTwinDelegates.dpr"), .. ShapeVendors(), .. ShapeUsers(),
        "-o", Nlib("UsesTwinDelegates.exe")], 0, Nlib("UsesTwinDelegates.exe"), Lines("7 70 7 70", "9 10")),
    ("units of one name's interfaces asked by as", [Nlib("UsesTwinQueries.dpr"), .. ShapeVendors(), .. ShapeUsers(), "-o", Nlib("UsesTwinQueries.exe")], 0,
        Nlib("UsesTwinQueries.exe"), Lines("4 4", "5 6 5")),
    ("units of one name's COM interfaces asked by as", [Nlib("UsesTwinComQueries.dpr"), .. ShapeVendors(), .. ShapeUsers(), "-o", Nlib("UsesTwinComQueries.exe")], 0,
        Nlib("UsesTwinComQueries.exe"), Lines("40 60 60")),
    ("units of one name's routines' addresses", [Nlib("UsesTwinAddresses.dpr"), .. ShapeVendors(), .. ShapeUsers(), "-o", Nlib("UsesTwinAddresses.exe")], 0,
        Nlib("UsesTwinAddresses.exe"), Lines("10 15 12", "10 15")),
    ("a unit of one name from two modules that the source does not tell apart", [Nlib("UsesAmbiguous.dpr"), .. TwoVendors(), "-o", Nlib("UsesAmbiguous.exe")], 1, null, "NP0004"),
    ("two units of one name from one module", [Nlib("UsesAmbiguous.dpr"), "-l", Nlib("VendorA.nlib"), "-l", Nlib("VendorB.nlib"), "-o", Nlib("UsesAmbiguous.exe")], 1, null, "F2048"),
    // A unit's .nlib declarations of format 3.0 (TO-DO-PAS "Native Pascal: A Unit's .nlib Declarations of Format 3.0"):
    // Shapes.Declared's, listed by --show-nlib, and its constructor's maker in its code, joined with a client's.
    ("--emit-nlib of a unit of a dotted name", [Source(Path.Combine("nlib", "Shapes.Declared.pas")), "--emit-nlib", Nlib("Shapes.Declared.nlib")], 0,
        Nlib("Shapes.Declared.nlib"), ""),
    ("--show-nlib of an enumeration, a set, a record with padding and a variant record", ["--show-nlib", Nlib("Shapes.Declared.nlib")], 0, null, Lines(
        "enum Shapes.Declared.TColorKind : u8  [Shapes.Declared.TColorKind]",
        "    static constant ckRed: Shapes.Declared.TColorKind = 0  []",
        "    static constant ckGreen: Shapes.Declared.TColorKind = 5  []",
        "    static constant ckBlue: Shapes.Declared.TColorKind = 6  []",
        "struct Shapes.Declared.TColorKinds (only native-pascal: a set)  []",
        "struct Shapes.Declared.TPointRec  [Shapes.Declared.TPointRec]",
        "    field X: i32  [Shapes.Declared.TPointRec.X]",
        "    field Y: i32  [Shapes.Declared.TPointRec.Y]",
        "    field Tag: u8  [Shapes.Declared.TPointRec.Tag]",
        "    field (unnamed): u8[7]  [Shapes.Declared.TPointRec.pad$1]",
        "    field Weight: f64  [Shapes.Declared.TPointRec.Weight]",
        "struct Shapes.Declared.TValue (only native-pascal: a variant record, TValue)  [Shapes.Declared.TValue]",
        "    field Kind: u8  [Shapes.Declared.TValue.Kind]",
        "    field (unnamed): u8[7]  [Shapes.Declared.TValue.pad$1]",
        "    field (unnamed): u8[8]  [Shapes.Declared.TValue.bytes$1]")),
    ("--show-nlib of a class: a maker, out, ref, defaults, class methods, properties", ["--show-nlib", Nlib("Shapes.Declared.nlib")], 0, null, Lines(
        "class Shapes.Declared.TShape : System.TObject  [Shapes.Declared.TShape]",
        "    field (unnamed): string  [Shapes.Declared.TShape.FName]",
        "    field (unnamed): u8  [Shapes.Declared.TShape.FKind]",
        "    field (unnamed): i32  [Shapes.Declared.TShape.FSides]",
        "    field (unnamed): delegate(Shapes.Declared.TShape) -> void  [Shapes.Declared.TShape.FOnChange]",
        "    virtual protected method GetArea(): f64  [Shapes.Declared.TShape.GetArea]",
        "    constructor Create(string AName, Shapes.Declared.TColorKind AKind = 6): void  [Shapes.Declared.TShape.Create; maker $make.Shapes.Declared.TShape.Shapes.Declared.TShape.Create]",
        "    method Describe(out string Text, i32 Times = 2): bool  [Shapes.Declared.TShape.Describe]",
        "    method Grow(ref Shapes.Declared.TPointRec Point, i32 By = 1): void  [Shapes.Declared.TShape.Grow]",
        "    method Paint(u8 Kinds): void (only native-pascal: a set, TColorKinds)  [Shapes.Declared.TShape.Paint]",
        "    static method Made(): i32  [Shapes.Declared.TShape.Made]",
        "    method Named(): string (only native-pascal: a class method, its class its Self)  [Shapes.Declared.TShape.Named]",
        "    property Name: string  [field Shapes.Declared.TShape.FName]",
        "    property Sides: i32  [field Shapes.Declared.TShape.FSides | Shapes.Declared.TShape.SetSides]",
        "    property Area: f64  [Shapes.Declared.TShape.GetArea]",
        "    default property Items(i32 Index): i32  [Shapes.Declared.TShape.GetItem]",
        "    property Corner: i32 index 2  [Shapes.Declared.TShape.GetCorner]",
        "    published property Kind: Shapes.Declared.TColorKind  [field Shapes.Declared.TShape.FKind | field Shapes.Declared.TShape.FKind]",
        "    published property OnChange: delegate(Shapes.Declared.TShape) -> void  [field Shapes.Declared.TShape.FOnChange | field Shapes.Declared.TShape.FOnChange]")),
    // A class reference type is Pascal's alone, but a member of it, a field, a property, a parameter or a result, is the class's handle,
    // class(C) (TO-DO-PAS "Native Pascal: A Class Reference in the Declarations as class(C)").
    ("--show-nlib of a class reference, a method pointer type, an interface, class references as members' types and a unit", ["--show-nlib",
        Nlib("Shapes.Declared.nlib")], 0, null, Lines(
        "class Shapes.Declared.TShapeClass (only native-pascal: a class reference)  []",
        "delegate Shapes.Declared.TShapeEvent  []",
        "    method Invoke(Shapes.Declared.TShape Sender): void  []",
        "interface Shapes.Declared.IShape : System.IInterface guid 6A1D3C52-0B1E-4F2A-9C3D-5E6F7A8B9C0D  [Shapes.Declared.IShape]",
        "    abstract method Area(): f64  [Shapes.Declared.IShape.Area]",
        "class Shapes.Declared.TShapeMaker : System.TObject  [Shapes.Declared.TShapeMaker]",
        "    field Made: class(Shapes.Declared.TShape)  [Shapes.Declared.TShapeMaker.Made]",
        "    constructor Create(): void  [System.TObject.Create; maker $make.Shapes.Declared.TShapeMaker.System.TObject.Create]",
        "    method Make(string AName): Shapes.Declared.TShape  [Shapes.Declared.TShapeMaker.Make]",
        "    property Making: class(Shapes.Declared.TShape)  [field Shapes.Declared.TShapeMaker.Made | field Shapes.Declared.TShapeMaker.Made]",
        "unit Shapes.Declared.Unit  []",
        "    static constant MaxShapes: i32 = 10  []",
        "    static constant Greeting: string = \"hello\"  []",
        "    static constant Ratio: f64 = 1.5  []",
        "    static constant Letter: char = Z  []",
        "    static constant Enabled: bool = True  []",
        "    static constant DefaultKind: Shapes.Declared.TColorKind = 5  []",
        "    static readonly field Version: i32  [Shapes.Declared.Version]",
        "    static field Counter: i32  [Shapes.Declared.Counter]",
        "    static method Total(i32* Values, i32 Values$high): i32 (only native-pascal: a routine of parameters Native Pascal passes in two)  [Shapes.Declared.Total]",
        "    static method KindName(Shapes.Declared.TColorKind Kind = 0): string  [Shapes.Declared.KindName]",
        "    static method MakeShape(class(Shapes.Declared.TShape) AClass, string AName): Shapes.Declared.TShape  [Shapes.Declared.MakeShape]",
        "    static method ShapeClassOf(Shapes.Declared.TShape Shape): class(Shapes.Declared.TShape)  [Shapes.Declared.ShapeClassOf]")),
    ("a client of a .nlib's classes, defaults and properties", [Nlib("UsesDeclared.dpr"), "-l", Nlib("Shapes.Declared.nlib"), "-o", Nlib("UsesDeclared.exe")], 0,
        Nlib("UsesDeclared.exe"), Lines("tritri 3 12 5 4.5 blue", "2 3 1 1 TShape 6 10 3 red")),
    // Crossing types keeping their identity in the declarations (TO-DO-PAS "Native Pascal: Neutral Declarations Keep a Crossing Type's
    // Identity"; Documents/architecture/pascal-csharp-across-draft.md, section 6.14): an array of an enumeration declared as an array
    // of the enumeration, its code's type, and System's ByteBool, WordBool and LongBool as distinct types with their two conversions.
    ("--emit-nlib of a unit of an enumeration's arrays", [Path.Combine(folder, "EnumerationArraysUnit.pas"), "--emit-nlib", Nlib("EnumerationArraysUnit.nlib")], 0,
        Nlib("EnumerationArraysUnit.nlib"), ""),
    ("--show-nlib of an enumeration's arrays", ["--show-nlib", Nlib("EnumerationArraysUnit.nlib")], 0, null, Lines(
        "struct EnumerationArraysUnit.TPalette  [EnumerationArraysUnit.TPalette]",
        "    field Shades: EnumerationArraysUnit.TShade[]  [EnumerationArraysUnit.TPalette.Shades]",
        "    field Name: string  [EnumerationArraysUnit.TPalette.Name]",
        "unit EnumerationArraysUnit.Unit  []",
        "    static field Kept: EnumerationArraysUnit.TShade[]  [EnumerationArraysUnit.Kept]",
        "    static method Shades(i32 Count): EnumerationArraysUnit.TShade[]  [EnumerationArraysUnit.Shades]",
        "    static method Darken(ref EnumerationArraysUnit.TShade[] A): void  [EnumerationArraysUnit.Darken]")),
    ("--show-nlib of System's ByteBool, WordBool and LongBool", ["--show-nlib", Path.Combine(rtl, "System.nlib")], 0, null, Lines(
        "distinct System.ByteBool : i8  [System.ByteBool]",
        "    static conversion op_Implicit(System.ByteBool Value): bool  [System.ByteBool.$toBoolean]",
        "    static conversion op_Implicit(bool Value): System.ByteBool  [System.ByteBool.$ofBoolean]",
        "distinct System.WordBool : i16  [System.WordBool]",
        "    static conversion op_Implicit(System.WordBool Value): bool  [System.WordBool.$toBoolean]",
        "    static conversion op_Implicit(bool Value): System.WordBool  [System.WordBool.$ofBoolean]",
        "distinct System.LongBool : i32  [System.LongBool]",
        "    static conversion op_Implicit(System.LongBool Value): bool  [System.LongBool.$toBoolean]",
        "    static conversion op_Implicit(bool Value): System.LongBool  [System.LongBool.$ofBoolean]")),
    // The constructors a class inherits in its unit's .nlib, each the declaring class's function with a maker of the class
    // (Documents/architecture/pascal-csharp-across-draft.md, section 7.11, item 1): Makers.Derived's classes, inheriting Makers.Base's
    // TBase, listed by --show-nlib after their own (an overload beside TBase's two, a reintroduce alone, an override in place of
    // TBase's, never TBase's private one nor TObject's Create; TBase's public ones beside a protected or strict protected one of
    // their name, which dcc64 from another unit does not reach, and a protected one a descendant reaches: TO-DO-PAS "Native Pascal:
    // A Protected Constructor Hiding an Ancestor's Public One in a Class's Declarations"), with an interface's GUID, and made through
    // them by a client of the two .nlib files, whose makers the join keeps once; dcc64's output.
    ("--emit-nlib of a unit whose class another unit's classes inherit", [Source(Path.Combine("nlib", "Makers.Base.pas")), "--emit-nlib", Nlib("Makers.Base.nlib")], 0,
        Nlib("Makers.Base.nlib"), ""),
    ("--emit-nlib of a unit of classes inheriting another unit's constructors", [Source(Path.Combine("nlib", "Makers.Derived.pas")), "--emit-nlib", Nlib("Makers.Derived.nlib"),
        "-l", Nlib("Makers.Base.nlib")], 0, Nlib("Makers.Derived.nlib"), ""),
    ("--show-nlib of inherited constructors with their makers and an interface's GUID", ["--show-nlib", Nlib("Makers.Derived.nlib")], 0, null, Lines(
        "class Makers.Derived.TOverloaded : Makers.Base.TBase  [Makers.Derived.TOverloaded]",
        "    constructor Create(i32 Count): void  [Makers.Derived.TOverloaded.Create; maker $make.Makers.Derived.TOverloaded.Makers.Derived.TOverloaded.Create]",
        "    constructor Create(): void  [Makers.Base.TBase.Create; maker $make.Makers.Derived.TOverloaded.Makers.Base.TBase.Create]",
        "    constructor Create(string Name): void  [Makers.Base.TBase.Create$2; maker $make.Makers.Derived.TOverloaded.Makers.Base.TBase.Create$2]",
        "    virtual constructor CreateSized(i32 Size): void  [Makers.Base.TBase.CreateSized; maker $make.Makers.Derived.TOverloaded.Makers.Base.TBase.CreateSized]",
        "class Makers.Derived.TReintroduced : Makers.Base.TBase  [Makers.Derived.TReintroduced]",
        "    constructor Create(bool Flag): void  [Makers.Derived.TReintroduced.Create; maker $make.Makers.Derived.TReintroduced.Makers.Derived.TReintroduced.Create]",
        "    virtual constructor CreateSized(i32 Size): void  [Makers.Base.TBase.CreateSized; maker $make.Makers.Derived.TReintroduced.Makers.Base.TBase.CreateSized]",
        "class Makers.Derived.TSized : Makers.Base.TBase  [Makers.Derived.TSized]",
        "    override constructor CreateSized(i32 Size): void  [Makers.Derived.TSized.CreateSized; maker $make.Makers.Derived.TSized.Makers.Derived.TSized.CreateSized]",
        "    constructor Create(): void  [Makers.Base.TBase.Create; maker $make.Makers.Derived.TSized.Makers.Base.TBase.Create]",
        "    constructor Create(string Name): void  [Makers.Base.TBase.Create$2; maker $make.Makers.Derived.TSized.Makers.Base.TBase.Create$2]",
        "class Makers.Derived.TDeeper : Makers.Derived.TSized  [Makers.Derived.TDeeper]",
        "    override constructor CreateSized(i32 Size): void  [Makers.Derived.TSized.CreateSized; maker $make.Makers.Derived.TDeeper.Makers.Derived.TSized.CreateSized]",
        "    constructor Create(): void  [Makers.Base.TBase.Create; maker $make.Makers.Derived.TDeeper.Makers.Base.TBase.Create]",
        "    constructor Create(string Name): void  [Makers.Base.TBase.Create$2; maker $make.Makers.Derived.TDeeper.Makers.Base.TBase.Create$2]",
        "class Makers.Derived.TProtected : Makers.Base.TBase  [Makers.Derived.TProtected]",
        "    protected constructor Create(bool Flag): void  [Makers.Derived.TProtected.Create; maker $make.Makers.Derived.TProtected.Makers.Derived.TProtected.Create]",
        "    constructor Create(): void  [Makers.Base.TBase.Create; maker $make.Makers.Derived.TProtected.Makers.Base.TBase.Create]",
        "    constructor Create(string Name): void  [Makers.Base.TBase.Create$2; maker $make.Makers.Derived.TProtected.Makers.Base.TBase.Create$2]",
        "    virtual constructor CreateSized(i32 Size): void  [Makers.Base.TBase.CreateSized; maker $make.Makers.Derived.TProtected.Makers.Base.TBase.CreateSized]",
        "class Makers.Derived.TProtectedChild : Makers.Derived.TProtected  [Makers.Derived.TProtectedChild]",
        "    protected constructor Create(bool Flag): void  [Makers.Derived.TProtected.Create; maker $make.Makers.Derived.TProtectedChild.Makers.Derived.TProtected.Create]",
        "    constructor Create(): void  [Makers.Base.TBase.Create; maker $make.Makers.Derived.TProtectedChild.Makers.Base.TBase.Create]",
        "    constructor Create(string Name): void  [Makers.Base.TBase.Create$2; maker $make.Makers.Derived.TProtectedChild.Makers.Base.TBase.Create$2]",
        "    virtual constructor CreateSized(i32 Size): void  [Makers.Base.TBase.CreateSized; maker $make.Makers.Derived.TProtectedChild.Makers.Base.TBase.CreateSized]",
        "class Makers.Derived.TStrictHidden : Makers.Base.TBase  [Makers.Derived.TStrictHidden]",
        "    protected constructor Create(bool Flag): void  [Makers.Derived.TStrictHidden.Create; maker $make.Makers.Derived.TStrictHidden.Makers.Derived.TStrictHidden.Create]",
        "    constructor Create(): void  [Makers.Base.TBase.Create; maker $make.Makers.Derived.TStrictHidden.Makers.Base.TBase.Create]",
        "    constructor Create(string Name): void  [Makers.Base.TBase.Create$2; maker $make.Makers.Derived.TStrictHidden.Makers.Base.TBase.Create$2]",
        "    virtual constructor CreateSized(i32 Size): void  [Makers.Base.TBase.CreateSized; maker $make.Makers.Derived.TStrictHidden.Makers.Base.TBase.CreateSized]",
        "interface Makers.Derived.IMade : System.IInterface guid 7C0D2E11-5A3B-4C6D-8E9F-A0B1C2D3E4F5  [Makers.Derived.IMade]")),
    ("a client making classes through the constructors they inherit, from .nlib files", [Nlib("UsesMakers.dpr"), "-l", Nlib("Makers.Base.nlib"), "-l", Nlib("Makers.Derived.nlib"),
        "-o", Nlib("UsesMakers.exe")], 0, Nlib("UsesMakers.exe"), Lines("TBase.Create", "TBase.Create(o)", "TOverloaded.Create", "TReintroduced.Create",
        "TBase.CreateSized, TSized.CreateSized TDeeper", "TBase.Create(d) TDeeper")),
    ("--show-nlib of a C# library", ["--show-nlib", csharpShapes, "--library-path", Path.GetDirectoryName(coreNlib)!], 0, null, "Across.Shapes 1.0: native-csharp"),
    ("--show-nlib of a C# library's declarations", ["--show-nlib", csharpShapes, "--library-path", Path.GetDirectoryName(coreNlib)!], 0, null, Lines(
        "enum Across.Shapes.Shade : i32  [Across.Shapes.Shade]",
        "    static constant Light: Across.Shapes.Shade = 0  []",
        "    static constant Dark: Across.Shapes.Shade = 1  []")),
    ("--show-nlib of a C# library's Pascal view", ["--show-nlib", csharpShapes, "--library-path", Path.GetDirectoryName(coreNlib)!], 0, null, Lines(
        "uses",
        "  NativeCore.System;",
        "",
        "type",
        "  __Unusable = record end;",
        "  {$MINENUMSIZE 4}",
        "  Shade = (Light = 0, Dark = 1);",
        "  Measure = class;",
        "  Measure = class sealed(NativeCore.System.&Object)",
        "  strict private",
        "    constructor Create; reintroduce;",
        "  public",
        "    class function Area(width: Integer; height: Integer): Integer; static;",
        "  end;")),
    ("--show-nlib of the core", ["--show-nlib", coreNlib], 0, null, "NativeCore 1.0: native-csharp"),
    ("--show-nlib of the core's Pascal view", ["--show-nlib", coreNlib], 0, null, Lines("unit System.IO;")),
    // A uses clause naming the core's namespaces with no C# library and no core named, and none beside npas: the core taken from
    // its cache (TO-DO-PAS "npas: The Core Looked For in the Core's Cache Too").
    ("uses System.IO with the core found in its cache", [Source("UsesCore.dpr"), "-o", Path.Combine(built, "UsesCore.exe")], 0, Path.Combine(built, "UsesCore.exe"),
        Lines("core 3 6")),
    // A Pascal class derived from a core's class, whose override the core's own code reaches through the base, its constructor
    // calling none of the base's (TO-DO-PAS "Native Pascal: A Pascal Class Derived From a C# Class" and the tasks of its
    // constructors and overrides; Documents/architecture/pascal-csharp-across-draft.md, section 8.13), at -O0 and -O2.
    ("a Pascal class derived from the core's TextWriter", [Source("DerivedCore.dpr"), "-o", Path.Combine(built, "DerivedCore.exe")], 0,
        Path.Combine(built, "DerivedCore.exe"), Lines("ABC", "D", "upper 6 TUpper System.IO.TextWriter")),
    ("a Pascal class derived from the core's TextWriter at -O2", [Source("DerivedCore.dpr"), "-O2", "-o", Path.Combine(built, "DerivedCoreO2.exe")], 0,
        Path.Combine(built, "DerivedCoreO2.exe"), Lines("ABC", "D", "upper 6 TUpper System.IO.TextWriter")),
    // Its field of a custom managed record begun by the platform when the object is made and ended when it is freed (TO-DO-PAS
    // "Platform: A Class's Managed Fields Initialized by the Platform When Its Object Is Made"), at -O0 and -O2.
    ("a managed record's field of a Pascal class derived from the core's TextWriter", [Source("DerivedManaged.dpr"), "-o", Path.Combine(built, "DerivedManaged.exe")], 0,
        Path.Combine(built, "DerivedManaged.exe"), Lines("Init", "Create 42", "ABC", "Fin 42", "end")),
    ("a managed record's field of a Pascal class derived from the core's TextWriter at -O2", [Source("DerivedManaged.dpr"), "-O2", "-o", Path.Combine(built, "DerivedManagedO2.exe")], 0,
        Path.Combine(built, "DerivedManagedO2.exe"), Lines("Init", "Create 42", "ABC", "Fin 42", "end")),
    ("--emit-nlib of a program", [options, "-U", Source("units"), "-I", Source("include"), "--emit-nlib", Nlib("Options.nlib")], 0, Nlib("Options.nlib"), ""),
    ("--show-nlib of a program", ["--show-nlib", Nlib("Options.nlib")], 0, null, "a program (entry $main)"),
    ("--emit-nlib of a library", [Source(Path.Combine("dll", "Area.dpr")), "--emit-nlib", Nlib("Area.nlib")], 1, null, "writes a unit or a program as a .nlib"),
    // A routine of the interface bound external in the implementation with a parameter of a procedural type, which a client
    // of the .nlib would call as a routine of the unit's own (TO-DO-PAS "Native Pascal: Routines of a Unit's Interface Bound
    // to a Library in Its Implementation").
    ("--emit-nlib of a unit binding a routine with a procedural parameter in its implementation", [Path.Combine(folder, "BoundCallbacks.pas"), "--emit-nlib",
        Nlib("BoundCallbacks.nlib")], 1, null, "BoundCallbacks.pas(19,1): error NP0001: Native Pascal does not lower a routine of the interface bound external"),
    // A library as a DLL, and its import library beside it (TO-DO-PAS "Native Pascal: Libraries").
    ("a library", [Source(Path.Combine("dll", "Area.dpr")), "-E", Path.Combine(built, "dll")], 0, Path.Combine(built, "dll", "Area.dll"), ""),
    // The platform's --target agreeing with what the first source builds, else the command line is wrong; --shared-core refused until
    // npas builds against the native core's DLL; --map, the linker's map (TO-DO-PAS "Native Pascal: npas on the Platform's Command Line").
    ("--target dll of a library", [Source(Path.Combine("dll", "Area.dpr")), "--target", "dll", "-E", Path.Combine(built, "dll-target")], 0,
        Path.Combine(built, "dll-target", "Area.dll"), ""),
    ("--target dll of a program", [options, "--target", "dll", "-E", built], 2, null, "--target dll does not agree with the sources, which build an executable: "),
    ("--target exe of a library", [Source(Path.Combine("dll", "Area.dpr")), "--target", "exe", "-E", built], 2, null,
        "--target exe does not agree with the sources, which build a DLL that any program loads: "),
    ("--target library of a program", [options, "--target", "library", "-E", built], 2, null, "--target library does not agree with the sources, which build an executable: "),
    ("--shared-core missing core files", [options, "--shared-core", built, "-E", built], 1, null, "is missing 'NativeCore.dll'"),
    ("--map", [options, "-U", Source("units"), "-I", Source("include"), "--map", "-o", Path.Combine(built, "Mapped.exe")], 0, Path.Combine(built, "Mapped.map"), ""),
    // The unit's diagnostic, and no .nlib, where a unit of the run-time library has an error.
    ("--build-rtl with System.SysUtils not parsing", ["--build-rtl", "--rtl", Path.Combine(built, "rtl-sysutils")], 1, null,
        Path.Combine("rtl-sysutils", "System.SysUtils.pas") + $"({sysUtilsLine},1): error E2029: Declaration expected but identifier 'procedureBroken' found"),
    ("--build-rtl with System.Zip not parsing", ["--build-rtl", "--rtl", Path.Combine(built, "rtl-zip")], 1, null,
        Path.Combine("rtl-zip", "System.Zip.pas") + $"({zipLine},1): error E2029: Declaration expected but identifier 'procedureBroken' found"),
    ("--build-rtl with an undeclared identifier in System.Zip", ["--build-rtl", "--rtl", Path.Combine(built, "rtl-undeclared")], 1, null,
        Path.Combine("rtl-undeclared", "System.Zip.pas") + $"({undeclaredLine},25): error E2003: Undeclared identifier: 'Missing'"),
];
foreach (var (name, arguments, exitCode, executable, expected) in runs)
{
    checks++;
    if (executable is not null && File.Exists(executable)) File.Delete(executable);
    var (code, written) = compiler is null ? RunNpas(arguments) : RunCompiler(compiler, arguments);
    if (code != exitCode) failures.Add($"npas with {name}: exit code {code}, not {exitCode}:{Environment.NewLine}{written}");
    else if (executable is null && !Normalize(written).Contains(expected, StringComparison.Ordinal)) failures.Add($"npas with {name}: no '{expected}' in:{Environment.NewLine}{written}");
    else if (executable is not null && !File.Exists(executable)) failures.Add($"npas with {name}: no {executable} written");
    else if (executable is not null && (executable.EndsWith(".nlib", StringComparison.Ordinal) || executable.EndsWith(".map", StringComparison.Ordinal))) { }
    else if (executable is not null && executable.EndsWith(".dll", StringComparison.Ordinal))
    {
        if (!File.Exists(Path.ChangeExtension(executable, ".lib"))) failures.Add($"npas with {name}: no import library beside {executable}");
    }
    else if (executable is not null && executable.EndsWith(".hnir", StringComparison.Ordinal))
    {
        if (!File.ReadAllText(executable).Contains(expected, StringComparison.Ordinal)) failures.Add($"npas with {name}: no '{expected}' in {executable}");
    }
    else if (executable is not null && Run(executable) is var (actual, _) && Normalize(actual ?? "") != expected)
        failures.Add($"npas with {name}: {executable} writes:{Environment.NewLine}{actual}");
}

// --past-unit-errors (TO-DO-PAS "Native Pascal: A Switch to Compile On Past a Used Unit's Errors"): command-line\UsesTwoBroken.dpr,
// whose two units and itself have errors. Without it npas stops at the first unit with errors, its F2063 last, as dcc64 37.0
// does; with it npas compiles on, the second unit's errors and F2063 after the first's, then the program's; each exit code 1.
// Their message lines, each file named without its folder.
int pastUnitErrorRuns = 0;
{
    string[] arguments = [Source("UsesTwoBroken.dpr"), "-U", Source("units"), "-E", built];
    string first = Lines("Broken.pas(12,22): error E2003: Undeclared identifier: 'Missing'",
        "UsesTwoBroken.dpr(6,3): error F2063: Could not compile used unit 'Broken.pas'");
    (string Name, string[] Given, string Expected)[] pastUnitErrors =
    [
        ("a used unit's errors", arguments, first),
        ("--past-unit-errors", [.. arguments, "--past-unit-errors"], first + Lines("AlsoBroken.pas(12,22): error E2003: Undeclared identifier: 'Missing2'",
            "UsesTwoBroken.dpr(6,11): error F2063: Could not compile used unit 'AlsoBroken.pas'",
            "UsesTwoBroken.dpr(8,35): error E2003: Undeclared identifier: 'Missing3'")),
    ];
    foreach (var (name, given, expected) in pastUnitErrors)
    {
        checks++;
        pastUnitErrorRuns++;
        var (code, written) = compiler is null ? RunNpas(given) : RunCompiler(compiler, given);
        var lines = string.Concat(Normalize(written).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith("npas ", StringComparison.Ordinal) && !line.StartsWith("(Native Compiler Platform:", StringComparison.Ordinal))
            .Select(line => line.IndexOf('(') is var at and > 0 ? Path.GetFileName(line[..at]) + line[at..] + "\n" : line + "\n"));
        if (code != 1 || lines != expected) failures.Add($"npas with {name}: exit code {code}, its lines:{Environment.NewLine}{written}");
    }
}

// NATIVE_COMPILER_LIBRARIES' folders, searched as --library-path's are, after them (TO-DO-PAS "Native Pascal: npas on the Platform's
// Command Line"): Middle.nlib's Base found in nlib\found, which the variable names, from a module, and the program built and run.
// The variable is set in this process for npas in it, or for the compiler given, which inherits it.
{
    checks++;
    var executable = Nlib("LibrariesVariable.exe");
    if (File.Exists(executable)) File.Delete(executable);
    string[] arguments = [Nlib("Top.dpr"), "-l", Nlib("Middle.nlib"), "-o", executable];
    var before = Environment.GetEnvironmentVariable(Tool.LibrariesVariable);
    Environment.SetEnvironmentVariable(Tool.LibrariesVariable, Nlib("missing") + ";Found=" + Nlib("found"));
    try
    {
        var (code, written) = compiler is null ? RunNpas(arguments) : RunCompiler(compiler, arguments);
        var (actual, _) = code == 0 && File.Exists(executable) ? Run(executable) : (null, 0);
        if (code != 0 || Normalize(actual ?? "") != Lines("hello from Base", "hello from Base, hello from Base"))
            failures.Add($"npas with a unit's .nlib found in NATIVE_COMPILER_LIBRARIES' folder: exit code {code}:{Environment.NewLine}{written}{actual}");
    }
    finally
    {
        Environment.SetEnvironmentVariable(Tool.LibrariesVariable, before);
    }
}

// The correctly rounded math library (TO-DO-PAS "Native Pascal: System and System.Math on the CoreMath Library"; Documents/
// architecture/core-math-library-v1-draft.md, section 14, the Pascal part): command-line\MathSin's Sin a call of CoreMath.nlib's
// cr_sin in its HNIR listing, which names no unit System.CoreMath. The run-time library's .nlib files written above: System.Math's,
// whose code calls the library, records it by its declarations' hash, in this process the hash of the newest in the core's cache,
// where npas found it; System's, whose code calls none, records none. Then with no core's cache (NATIVE_COMPILER_CORE_CACHE off)
// and no folder of NATIVE_COMPILER_LIBRARIES, the library nowhere npas looks, each against those .nlib files: command-line\
// ConstantTable, which calls no transcendental function, and command-line\MathNone, which uses System.Math and calls none of its,
// built and run, System.Math compiled from its source, as its .nlib records a library that is not there; MathSin refused at its
// Sin with F2613, naming CoreMath.nlib. The variables are set in this process for npas in it, or for the compiler given, which
// inherits them; where that compiler has CoreMath.nlib beside it, which it finds there, the builds without the library are not run.
int mathRuns = 0;
{
    mathRuns++;
    checks++;
    var listing = Path.Combine(built, "MathSin.hnir");
    if (File.Exists(listing)) File.Delete(listing);
    string[] listed = [Source("MathSin.dpr"), "--emit-hnir", listing, "--listings-without-spans", "-o", Path.Combine(built, "MathSin.exe")];
    var (listedCode, listedWritten) = compiler is null ? RunNpas(listed) : RunCompiler(compiler, listed);
    var listingText = listedCode == 0 && File.Exists(listing) ? File.ReadAllText(listing) : "";
    if (!listingText.Contains("call System._WriteReal(call \"CoreMath.CoreMathSin.cr_sin(double)\"(0.5), 0, 12)", StringComparison.Ordinal)
        || listingText.Contains("System.CoreMath", StringComparison.Ordinal))
        failures.Add($"npas with MathSin's HNIR listing: no call of CoreMath.nlib's cr_sin, or System.CoreMath named: exit code {listedCode}:{Environment.NewLine}{listedWritten}");
    string[] rtlNlibs = rtlFailure is null ? ["--rtl", rtl] : [];
    if (rtlFailure is null)
    {
        checks++;
        string? Recorded(string unit)
        {
            using var reader = NativeCompiler.Modules.NlibReader.Open(Path.Combine(rtl, unit + ".nlib"));
            return reader.Manifest.Dependencies.FirstOrDefault(d => d.Name == NativeCoreFolders.MathName)?.Hash;
        }
        var newestMath = coreCache is not null && Directory.Exists(coreCache)
            ? new DirectoryInfo(coreCache).GetFiles(NativeCoreFolders.MathName + "-*.nlib").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault() : null;
        var cachedHash = newestMath is null ? null : MathLibrary.Read(newestMath.FullName, null)?.Hash;
        var (systemMath, system) = (Recorded("System.Math"), Recorded("System"));
        if (systemMath is null || system is not null || compiler is null && systemMath != cachedHash)
            failures.Add($"the run-time library's .nlib files: System.Math's records CoreMath by {systemMath ?? "nothing"}, not by the core's cache's {cachedHash ?? "none"},"
                + $" or System's records {system ?? "nothing"}");
    }
    if (compiler is null || !File.Exists(Path.Combine(Path.GetDirectoryName(compiler)!, NativeCoreFolders.MathFile)))
    {
        var cacheBefore = Environment.GetEnvironmentVariable(NativeCoreFolders.CacheVariable);
        var librariesBefore = Environment.GetEnvironmentVariable(Tool.LibrariesVariable);
        Environment.SetEnvironmentVariable(NativeCoreFolders.CacheVariable, "off");
        Environment.SetEnvironmentVariable(Tool.LibrariesVariable, null);
        try
        {
            foreach (var (program, expected) in new[] { ("ConstantTable", Lines("5")), ("MathNone", Lines("2 2 1.414214")) })
            {
                mathRuns++;
                checks++;
                var executable = Path.Combine(built, "NoMath" + program + ".exe");
                if (File.Exists(executable)) File.Delete(executable);
                string[] arguments = [Source(program + ".dpr"), .. rtlNlibs, "-o", executable];
                var (code, written) = compiler is null ? RunNpas(arguments) : RunCompiler(compiler, arguments);
                var (actual, _) = code == 0 && File.Exists(executable) ? Run(executable) : (null, 0);
                if (code != 0 || Normalize(actual ?? "") != expected)
                    failures.Add($"npas with {program} and no CoreMath.nlib to be found: exit code {code}:{Environment.NewLine}{written}{actual}");
            }
            mathRuns++;
            checks++;
            var refusedExe = Path.Combine(built, "NoMathSin.exe");
            if (File.Exists(refusedExe)) File.Delete(refusedExe);
            string[] refused = [Source("MathSin.dpr"), .. rtlNlibs, "-o", refusedExe];
            var (refusedCode, refusedWritten) = compiler is null ? RunNpas(refused) : RunCompiler(compiler, refused);
            if (refusedCode != 1 || File.Exists(refusedExe) || !Normalize(refusedWritten).Contains("MathSin.dpr(7,11): error F2613: Unit 'CoreMath' not found.", StringComparison.Ordinal)
                || !refusedWritten.Contains("the correctly rounded math library " + NativeCoreFolders.MathFile + ", which is not in ", StringComparison.Ordinal))
                failures.Add($"npas with MathSin and no CoreMath.nlib to be found: exit code {refusedCode}, not 1 with F2613 at Sin naming {NativeCoreFolders.MathFile}:{Environment.NewLine}{refusedWritten}");
        }
        finally
        {
            Environment.SetEnvironmentVariable(NativeCoreFolders.CacheVariable, cacheBefore);
            Environment.SetEnvironmentVariable(Tool.LibrariesVariable, librariesBefore);
        }
    }
}

// npas -g and an unhandled exception's frames (TO-DO-PAS "npas: -g and the Unhandled Exception's Frames"; Documents/architecture/
// native-debug-info-v1-draft.md, sections 7.3 and 9, part 7): command-line\Unhandled.dpr built with -g at -O0 and -O2, without it,
// and with --debug-static-names cpp, run raising in a routine (no argument) and failing on a division by zero (divide). Delphi's
// lines on the standard error and exit code 1 as dcc64's; on the standard error after them the frames where it was raised: named by the PDB,
// at -O0 the raising routine's first at its line ("   at Unhandled.Load in …\Unhandled.dpr:line 29") and its callers', at -O2
// the raising routine's among them (an inlined call a frame of its own); without -g, and with -g and the PDB deleted, each its
// module and offset ("   at Unhandled.exe+0x1A2B"); with NATIVE_PASCAL_VERBOSE a line of the exception first, each named frame's
// module and offset after it, and why there are no names. The PDB (llvm-pdbutil): a Pascal compiland, Unhandled.Load with its
// parameter and its local, the source's lines, and the global Count named Unhandled.Count, or Unhandled::Count under cpp.
int unhandledBuilds = 0;
{
    var unhandled = Path.Combine(built, "unhandled");
    if (Directory.Exists(unhandled)) Directory.Delete(unhandled, recursive: true);
    var source = Source("Unhandled.dpr");
    string Frame(string routine, int line) => $"   at Unhandled.{routine} in {source}:line {line}";
    // The executable built in a folder of its own with the options; null where it was not.
    string? BuildUnhandled(string name, params string[] buildOptions)
    {
        unhandledBuilds++;
        checks++;
        var exe = Path.Combine(Directory.CreateDirectory(Path.Combine(unhandled, name)).FullName, "Unhandled.exe");
        string[] arguments = [source, .. buildOptions, "-o", exe];
        var (code, written) = compiler is null ? RunNpas(arguments) : RunCompiler(compiler, arguments);
        if (code == 0 && File.Exists(exe)) return exe;
        failures.Add($"npas -g and the unhandled exception's frames: Unhandled.dpr {string.Join(" ", buildOptions)}: exit code {code}:{Environment.NewLine}{written}");
        return null;
    }
    // The run's frames, each line of the standard error after Delphi's three; null, with a failure, where its standard output,
    // those lines or its exit code are not dcc64's (TO-DO-PAS "Native Pascal: The Unhandled Exception's Line With SysUtils as
    // dcc64's"): "Exception EClass in module Unhandled.exe at Offset.", its address any, the message's line and an empty one.
    string[]? Frames(string exe, string argument, string what, bool verbose = false)
    {
        checks++;
        var (output, error, code) = RunWithError(exe, argument, verbose ? "1" : null);
        var lines = error.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
        var (name, message) = argument == "divide" ? ("EDivByZero", "Division by zero.") : ("EConfig", "No settings file app.ini.");
        if (output is null || Normalize(output) != Lines("starting") || code != 1 || lines is not [var line, var text, "", ..] || text != message
            || !System.Text.RegularExpressions.Regex.IsMatch(line, $@"^Exception {name} in module Unhandled\.exe at [0-9A-F]{{16}}\.$"))
        {
            failures.Add($"the unhandled exception's frames, {what}: exit code {code}, standard output:{Environment.NewLine}{output}standard error:{Environment.NewLine}{error}");
            return null;
        }
        return lines[3..];
    }
    void Expect(bool holds, string what, string[]? lines)
    {
        if (lines is not null && !holds) failures.Add($"the unhandled exception's frames, {what}:{Environment.NewLine}{string.Join(Environment.NewLine, lines)}");
    }
    static bool OffsetFrame(string frame) => System.Text.RegularExpressions.Regex.IsMatch(frame, @"^   at (\S+\+0x[0-9A-F]+|0x[0-9A-F]{16})$");
    if (BuildUnhandled("g-O0", "-g", "-O0") is { } debug)
    {
        var lines = Frames(debug, "", "-g -O0");
        Expect(lines is [var first, var second, var third, ..] && first == Frame("Load", 29) && second == Frame("Start", 35)
            && third == $"   at $main in {source}:line 40", "-g -O0: Load at its raise, Start and the main block first", lines);
        lines = Frames(debug, "divide", "-g -O0, divide");
        Expect(lines is [var failed, var caller, ..] && failed == Frame("Divide", 18) && caller == Frame("Load", 27),
            "-g -O0, divide: Divide at its division, then Load", lines);
        lines = Frames(debug, "", "-g -O0 verbose", verbose: true);
        Expect(lines is [var header, var named, ..] && header.StartsWith("Exception EConfig in thread ", StringComparison.Ordinal)
            && header.EndsWith($" of {debug}: No settings file app.ini.", StringComparison.Ordinal)
            && System.Text.RegularExpressions.Regex.IsMatch(named, "^" + System.Text.RegularExpressions.Regex.Escape(Frame("Load", 29)) + @" \(Unhandled\.exe\+0x[0-9A-F]+\)$"),
            "-g -O0 verbose: the exception's line, then Load at its raise with its offset", lines);
        // The PDB: a Pascal compiland, Load with its parameter and local, the source's lines, the global by its dotted name.
        checks++;
        var pdb = Path.ChangeExtension(debug, ".pdb");
        var symbols = LlvmTool("llvm-pdbutil", "dump", "-symbols", pdb);
        var load = symbols.IndexOf("`Unhandled.Load`", StringComparison.Ordinal);
        var loadEnd = load < 0 ? -1 : symbols.IndexOf("S_END", load, StringComparison.Ordinal);
        var loadRecords = loadEnd < 0 ? "" : symbols[load..loadEnd];
        var main = symbols.IndexOf("`$main`", StringComparison.Ordinal);
        var mainEnd = main < 0 ? -1 : symbols.IndexOf("S_END", main, StringComparison.Ordinal);
        var mainRecords = mainEnd < 0 ? "" : symbols[main..mainEnd];
        var entries = PdbLines(LlvmTool("llvm-pdbutil", "dump", "-l", pdb), source);
        bool Local(string name) => System.Text.RegularExpressions.Regex.IsMatch(loadRecords, @"S_LOCAL \[size = \d+\] `" + name + "`");
        if (!symbols.Contains("language = pascal", StringComparison.Ordinal) || !Local("Name") || !Local("Size")
            || !System.Text.RegularExpressions.Regex.IsMatch(symbols, @"S_[LG]DATA32 \[size = \d+\] `Unhandled\.Count`")
            || !System.Text.RegularExpressions.Regex.IsMatch(mainRecords, @"S_LDATA32 \[size = \d+\] `Count`")
            || !new[] { 18, 27, 29, 35, 40 }.All(entries.Contains))
            failures.Add($"the PDB of npas -g: a Pascal compiland, Unhandled.Load with Name and Size, Unhandled.Count, function-scoped Count in $main, and Unhandled.dpr's lines 18, 27, 29, 35 and 40; Load's records:{Environment.NewLine}{loadRecords}"
                + $"{Environment.NewLine}$main's records:{Environment.NewLine}{mainRecords}{Environment.NewLine}lines: {string.Join(", ", entries.Order())}");
    }
    if (BuildUnhandled("g-O2", "-g", "-O2") is { } optimized)
    {
        var lines = Frames(optimized, "", "-g -O2");
        Expect(lines is not null && lines.Contains(Frame("Load", 29)), "-g -O2: Load at its raise among the frames", lines);
        lines = Frames(optimized, "divide", "-g -O2, divide");
        Expect(lines is not null && lines.Contains(Frame("Divide", 18)), "-g -O2, divide: Divide at its division among the frames", lines);
        File.Delete(Path.ChangeExtension(optimized, ".pdb"));
        lines = Frames(optimized, "", "-g -O2, the PDB deleted");
        Expect(lines is { Length: > 0 } && lines.All(OffsetFrame), "-g -O2, the PDB deleted: each frame its module and offset", lines);
    }
    if (BuildUnhandled("O0-no-debug", "-O0", "--no-debug") is { } plain)
    {
        checks++;
        if (File.Exists(Path.ChangeExtension(plain, ".pdb"))) failures.Add("npas -O0 --no-debug wrote a PDB");
        var lines = Frames(plain, "divide", "-O0 --no-debug");
        Expect(lines is { Length: > 0 } && lines.All(OffsetFrame), "-O0 --no-debug: each frame its module and offset", lines);
        lines = Frames(plain, "", "-O0 --no-debug, verbose", verbose: true);
        Expect(lines is { Length: > 2 } && lines[1..^1].All(OffsetFrame) && lines[^1] == "   (no Unhandled.pdb beside Unhandled.exe: npas -g writes it, which names its routines and their lines)",
            "-O0 --no-debug, verbose: offsets, and why there are no names", lines);
    }
    // npas's default (debug information part 8b, question 1's answer): -O0 writes a PDB by default, -O2 writes none.
    if (BuildUnhandled("default-O0", "-O0") is { } defaultO0)
    {
        checks++;
        if (!File.Exists(Path.ChangeExtension(defaultO0, ".pdb"))) failures.Add("npas -O0 wrote no PDB by default");
        var lines = Frames(defaultO0, "", "default -O0");
        Expect(lines is [var first, var second, var third, ..] && first == Frame("Load", 29) && second == Frame("Start", 35)
            && third == $"   at $main in {source}:line 40", "default -O0: writes PDB and names Load, Start and $main", lines);
    }
    if (BuildUnhandled("default-O2", "-O2") is { } defaultO2)
    {
        checks++;
        if (File.Exists(Path.ChangeExtension(defaultO2, ".pdb"))) failures.Add("npas -O2 wrote a PDB by default");
        var lines = Frames(defaultO2, "divide", "default -O2");
        Expect(lines is { Length: > 0 } && lines.All(OffsetFrame), "default -O2: no PDB, each frame its module and offset", lines);
    }
    // --debug-static-names cpp: the global by its C++ name.
    if (BuildUnhandled("cpp", "-g", "-O0", "--debug-static-names", "cpp") is { } cpp)
    {
        checks++;
        var symbols = LlvmTool("llvm-pdbutil", "dump", "-symbols", Path.ChangeExtension(cpp, ".pdb"));
        if (!System.Text.RegularExpressions.Regex.IsMatch(symbols, @"S_[LG]DATA32 \[size = \d+\] `Unhandled::Count`") || symbols.Contains("`Unhandled.Count`", StringComparison.Ordinal))
            failures.Add("the PDB of npas -g --debug-static-names cpp: the global Count named Unhandled::Count, not Unhandled.Count");
    }
    // Unhandled hardware access violation (Documents/architecture/access-violation-v1-draft.md, part 2): dcc64 37.0's two lines
    // on standard error (matching offsets), finally running first, exit code 1, stack trace starting at Fault's line 23 (no
    // __nc_fault_entry / __nc_fault_throw frames); plus persistent EExternal.ExceptionRecord, StrLen(nil) (wcslen at -O2) and
    // nil-object EAccessViolation message format ('details').
    var avSource = Source("UnhandledAccessViolation.dpr");
    var avExpectedDetails = Lines(
        "rec:TRUE code=C0000005 addr=TRUE n=2 p0=1 p1=0000000000000008",
        "strlen-nil:Read of address 0000000000000000",
        "nil-obj:Read of address 0000000000000000 rec:TRUE code=C0000005 addr=TRUE p0=0 p1=0");
    foreach (var (tag, opt) in new[] { ("av-O0", "-O0"), ("av-O2", "-O2") })
    {
        unhandledBuilds++;
        checks++;
        var avExe = Path.Combine(Directory.CreateDirectory(Path.Combine(unhandled, tag)).FullName, "UnhandledAccessViolation.exe");
        string[] avArgs = [avSource, "-g", opt, "-o", avExe];
        var (avCode, avWritten) = compiler is null ? RunNpas(avArgs) : RunCompiler(compiler, avArgs);
        if (avCode != 0 || !File.Exists(avExe))
        {
            failures.Add($"unhandled access violation ({tag}): build failed with exit code {avCode}:{Environment.NewLine}{avWritten}");
            continue;
        }
        checks++;
        var (avOut, avErr, avExit) = RunWithError(avExe, "", null);
        var avLines = avErr.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
        var headerMatch = avLines.Length > 0
            ? System.Text.RegularExpressions.Regex.Match(avLines[0], @"^Exception EAccessViolation in module UnhandledAccessViolation\.exe at ([0-9A-F]{16})\.$")
            : System.Text.RegularExpressions.Match.Empty;
        var msgMatch = avLines.Length > 1
            ? System.Text.RegularExpressions.Regex.Match(avLines[1], @"^Access violation at address [0-9A-F]{16} in module 'UnhandledAccessViolation\.exe' \(offset ([0-9A-F]+)\)\. Write of address 0000000000000000\.$")
            : System.Text.RegularExpressions.Match.Empty;
        bool offsetsAgree = headerMatch.Success && msgMatch.Success
            && Convert.ToUInt64(headerMatch.Groups[1].Value, 16) == Convert.ToUInt64(msgMatch.Groups[1].Value, 16);
        var avFrames = avLines.Length > 3 ? avLines[3..] : [];
        var faultFrame = $"   at UnhandledAccessViolation.Fault in {avSource}:line 23";
        bool framesOk = opt == "-O0"
            ? avFrames is [var f0, var f1, var f2, ..] && f0 == faultFrame
                && f1 == $"   at UnhandledAccessViolation.Caller in {avSource}:line 28"
                && f2 == $"   at $main in {avSource}:line 81"
            : avFrames.Length > 0 && avFrames[0] == faultFrame;
        if (avOut is null || Normalize(avOut) != Lines("start", "finally ran") || avExit != 1 || avLines.Length < 4 || avLines[2] != ""
            || !offsetsAgree || !framesOk)
            failures.Add($"unhandled access violation ({tag}): exit code {avExit}, stdout:{Environment.NewLine}{avOut}stderr:{Environment.NewLine}{avErr}");
        checks++;
        var (detOut, detErr, detExit) = RunWithError(avExe, "details", null);
        if (detOut is null || Normalize(detOut) != avExpectedDetails || detExit != 0 || detErr.Length > 0)
            failures.Add($"access violation details ({tag}): exit code {detExit}, stdout:{Environment.NewLine}{detOut}stderr:{Environment.NewLine}{detErr}");
    }
}

// The object models unified (TO-DO-PAS "Native Pascal: The Object Models Unified, the Pascal Part"; Documents/architecture/
// object-model-v1-draft.md, section 6): a program's class references are its classes' handles, its constructors HNIR's New and
// NewThrough, and its interface queries and message dispatch reads of its classes' descriptors, so its HNIR listing has no
// metaclass (a class C$class, a global $classref, an allocator $alloc), no maker of a class reference ($makeof), no function
// the lowering wrote of the whole program, and its class references are class handles.
string[] removedNames = ["$classref", "$alloc", "$makeof", "whole-program", "$GetInterface", "$ClassGetInterface", "$DispatchMessage", "$comunknown"];
foreach (var program in new[] { "ClassReferences", "SupportsClasses", "MessageMethods", "ComObjects" })
{
    checks++;
    var listing = Path.Combine(built, program + ".hnir");
    if (File.Exists(listing)) File.Delete(listing);
    string[] listingArguments = [Path.Combine(FindRoot(), "tests", "PascalExecution", "programs", program + ".dpr"), "--emit-hnir", listing, "--listings-without-spans",
        "-o", Path.Combine(built, program + ".exe")];
    var (code, written) = compiler is null ? RunNpas(listingArguments) : RunCompiler(compiler, listingArguments);
    if (code != 0 || !File.Exists(listing))
    {
        failures.Add($"the HNIR listing of {program}: exit code {code}:{Environment.NewLine}{written}");
        continue;
    }
    var lines = File.ReadAllLines(listing);
    var left = lines.Where(line => line.StartsWith("class ", StringComparison.Ordinal) && line.Split(' ')[1].EndsWith("$class", StringComparison.Ordinal)
        || removedNames.Any(removed => line.Contains(removed, StringComparison.Ordinal))).Take(5).ToList();
    if (left.Count > 0) failures.Add($"the HNIR listing of {program} has a metaclass, a maker of a class reference or a whole-program function:{Environment.NewLine}{string.Join(Environment.NewLine, left)}");
    if (!lines.Any(line => line.Contains("class-handle ", StringComparison.Ordinal))) failures.Add($"the HNIR listing of {program} has no class-handle");
}

foreach (var failure in failures.Order(StringComparer.Ordinal)) Console.WriteLine("FAILED " + failure);
Console.WriteLine($"PascalExecution: {checks} checks ({programs.Count} programs, -O0 and -O2, {libraryPrograms} of them against .nlib files too, {rtlPrograms} against the run-time library's .nlib files, {tracedPrograms.Count} built with --trace too, {examples.Count} documents' examples, {refusals.Length} refusals, {runs.Length + 1 + pastUnitErrorRuns + mathRuns + unhandledBuilds} npas command lines)"
    + (compiler is null ? "" : $" through {compiler}") + $", {failures.Count} failed");
Console.WriteLine($"PascalExecution: the programs' -O0 builds took {TimeSpan.FromTicks(BuildTimes.Sources * TimeSpan.TicksPerSecond / Stopwatch.Frequency).TotalSeconds:F1} s"
    + $" with the run-time library from its sources, {TimeSpan.FromTicks(BuildTimes.Nlibs * TimeSpan.TicksPerSecond / Stopwatch.Frequency).TotalSeconds:F1} s from its .nlib files"
    + $" (written in {BuildTimes.Library.TotalSeconds:F1} s), summed over {jobs} jobs");
return failures.IsEmpty ? 0 : 1;

// A program built, run and compared; null where its output and exit code are those it says, else what differs.
static string? Check(string? compiler, string source, string executable, bool optimize, string? rtl = null, TargetDescription? targetPlatform = null)
{
    var text = SourceEncoding.ReadText(source);
    var (expected, exitCode, arguments, input) = Expected(text);
    if (expected is null) return "no (* Output: … *) comment";
    // Its libraries first, as DLLs in a folder of its own with it, which Windows finds them in (TO-DO-PAS "Native Pascal: Libraries").
    if (DllsOf(text) is { Length: > 0 } dlls)
    {
        var folder = Path.Combine(Path.GetDirectoryName(executable)!, Path.GetFileNameWithoutExtension(executable));
        Directory.CreateDirectory(folder);
        executable = Path.Combine(folder, Path.GetFileNameWithoutExtension(source) + ".exe");
        foreach (var dll in dlls)
        {
            var library = Path.Combine(Path.GetDirectoryName(source)!, dll + ".dpr");
            var builtDll = Build(compiler, library, SourceEncoding.ReadText(library), Path.Combine(folder, dll + ".dll"), optimize, dll: true, rtl: rtl, targetPlatform: targetPlatform);
            if (!builtDll.Succeeded) return $"the build of {dll}.dll failed:\n  " + string.Join("\n  ", builtDll.Messages);
        }
    }
    var watch = Stopwatch.StartNew();
    var built = Build(compiler, source, text, executable, optimize, rtl: rtl, targetPlatform: targetPlatform);
    watch.Stop();
    if (!optimize) Interlocked.Add(ref rtl is null ? ref BuildTimes.Sources : ref BuildTimes.Nlibs, watch.ElapsedTicks);
    if (!built.Succeeded) return "the build failed:\n  " + string.Join("\n  ", built.Messages);
    if (BuildSeconds(text) is int seconds && watch.Elapsed.TotalSeconds > seconds)
        return $"its build took {watch.Elapsed.TotalSeconds:0.0} s, more than {seconds}";
    var (actual, code) = Run(executable, arguments, input);
    if (actual is null) return LimitPassed(code);
    var differences = new StringBuilder();
    if (Normalize(actual) != Normalize(expected))
        differences.Append($"its output differs:\n--- expected\n{Normalize(expected)}--- actual\n{Normalize(actual)}");
    if (code != exitCode) differences.Append($"its exit code is {code}, not {exitCode}");
    if (differences.Length == 0 && RunsOf(text) is int runs) differences.Append(RunAtOnce(executable, arguments, input, runs, expected, exitCode));
    return differences.Length == 0 ? null : differences.ToString();
}

// A program run the times given again, all at once, as its (* Runs: N *) comment asks (TO-DO-PAS "Native Pascal:
// ThreadClasses Under Load"): its threads' timing differs from run to run, and more under load. Empty where every run
// writes what the program says, else how the first that does not differs.
static string RunAtOnce(string executable, string arguments, string? input, int runs, string expected, int exitCode)
{
    var started = Enumerable.Range(0, runs).Select(_ => Start(executable, arguments, input)).ToList();
    var results = started.Select(Finish).ToList();
    for (int i = 0; i < runs; i++)
    {
        var (actual, code) = results[i];
        if (actual is null) return $"run {i + 2} of {runs + 1}, {runs} at once: {LimitPassed(code)}";
        if (Normalize(actual) != Normalize(expected))
            return $"run {i + 2} of {runs + 1}, {runs} at once: its output differs:\n--- expected\n{Normalize(expected)}--- actual\n{Normalize(actual)}";
        if (code != exitCode) return $"run {i + 2} of {runs + 1}, {runs} at once: its exit code is {code}, not {exitCode}";
    }
    return "";
}

// A program built by the driver in this process, or by the compiler given (its messages what it writes), at -O0 or -O2,
// against the .nlib files given; or, with emitNlib, a unit written there as a .nlib; or, with dll, a library as a DLL,
// which npas builds of a library's source by itself; with rtl, against the run-time library's .nlib files in that folder,
// else from its sources; with trace, as a --trace build (DriverOptions.Trace). A program whose uses clause names the core's
// namespaces (NativeCore.System, for System.&Object) takes the core from the core's cache, as npas finds it there (TO-DO-PAS
// "npas: The Core Looked For in the Core's Cache Too"; "Native Pascal: A System.&Object Compared With nil").
static (bool Succeeded, IReadOnlyList<string> Messages) Build(string? compiler, string source, string text, string executable, bool optimize,
    string[]? libraries = null, string? emitNlib = null, bool dll = false, string? rtl = null, bool trace = false, TargetDescription? targetPlatform = null)
{
    libraries ??= [];
    var effectiveTarget = targetPlatform ?? TargetDescription.WindowsX64;
    var target = emitNlib ?? executable;
    if (compiler is null)
    {
        var module = new SourceModule(Path.GetFileNameWithoutExtension(source), [new SourceDocument(source, text)]);
        var frontend = new PascalFrontend { RuntimeLibraryFolder = rtl, RuntimeLibraryNlibs = rtl is not null, CoreCache = NativeCoreFolders.Cache() };
        var built = Driver.BuildExecutable(frontend, module, executable,
            new DriverOptions { Optimize = optimize, Libraries = [.. libraries], EmitNlib = emitNlib, TargetDll = dll, Trace = trace, TargetDescription = effectiveTarget });
        return (built.Succeeded || (emitNlib is not null && File.Exists(emitNlib) && built.Messages.All(m => !m.Contains(": error ", StringComparison.Ordinal))), built.Messages);
    }
    if (File.Exists(target)) File.Delete(target);
    // Under npas's -O0 default (debug information part 8b), pass --no-debug explicitly when building the suite's programs
    // through --compiler, keeping plain -O0 builds fast and matching the in-process Driver.BuildExecutable builds.
    string[] arguments = emitNlib is null ? [source, "-o", executable, optimize ? "-O2" : "-O0", "--no-debug"] : [source, "--emit-nlib", emitNlib];
    string[] platform = effectiveTarget != TargetDescription.WindowsX64 ? ["--platform", effectiveTarget.Platform] : [];
    string[] runtime = rtl is null ? ["--rtl-sources"] : ["--rtl", rtl];
    string[] traced = trace ? ["--trace"] : [];
    var (code, written) = RunCompiler(compiler, [.. platform, .. arguments, .. runtime, .. traced, .. libraries.SelectMany(l => new[] { "-l", l })]);
    return (code == 0 && File.Exists(target), written.Split('\n', StringSplitOptions.RemoveEmptyEntries));
}

// A program of (* Traced: … *) comments built with --trace (TO-DO-PAS "Native Pascal: PascalExecution's Traced Tests and the Manuals
// on --trace's Checks"; Documents\decisions\NC-003.1-amendment-trace.md), run without arguments and with each case's name: null where
// each run gives what it should, else what differs. Without arguments it does nothing wrong: it writes its (* Output: … *), ends with
// its exit code, and its standard error reports nothing freed already. With a case's name it does to a freed object what the case
// names, which the build reports where it happens: it writes the case's lines but the last and ends with exit code 0xDF, the last line
// of its standard error is the case's last line, each "0x…" in it an address of sixteen hexadecimal digits, and no other line there
// reports anything freed already (the initializers' names, which a --trace build writes there, come before it). The cases are not run
// without --trace, where what they do is undefined: freed memory read, the heap corrupted.
static string? CheckTraced(string? compiler, string source, string executable, bool optimize, TargetDescription? targetPlatform = null)
{
    const int FreedExit = 0xDF;
    var text = SourceEncoding.ReadText(source);
    var (expected, exitCode, _, _) = Expected(text);
    if (expected is null) return "no (* Output: … *) comment";
    var built = Build(compiler, source, text, executable, optimize, trace: true, targetPlatform: targetPlatform);
    if (!built.Succeeded) return "the build with --trace failed:\n  " + string.Join("\n  ", built.Messages);
    var differences = new StringBuilder();
    var (output, error, code) = RunWithError(executable, "", null);
    if (output is null) return error;
    if (Normalize(output) != Normalize(expected))
        differences.Append($"its output differs:\n--- expected\n{Normalize(expected)}--- actual\n{Normalize(output)}");
    if (code != exitCode || error.Contains("freed already", StringComparison.Ordinal))
        differences.Append($"its exit code is {code} (expected {exitCode}), its standard error [{error.Trim()}], which reports nothing freed already\n");
    int hexDigits = (targetPlatform ?? TargetDescription.WindowsX64).PointerSize * 2;
    foreach (var (name, printed, report) in TracedCases(text))
    {
        var (caseOutput, caseError, caseCode) = RunWithError(executable, name, null);
        if (caseOutput is null)
        {
            differences.Append($"with {name}: {caseError}\n");
            continue;
        }
        var lines = caseError.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        if (caseCode != FreedExit) differences.Append($"with {name}: its exit code is {caseCode}, not {FreedExit} (0xDF): [{string.Join(" | ", lines)}]\n");
        if (Normalize(caseOutput) != printed) differences.Append($"with {name}: its output differs:\n--- expected\n{printed}--- actual\n{Normalize(caseOutput)}");
        if (lines.Length == 0 || !Reports(report, lines[^1], hexDigits) || lines.Count(line => line.Contains("freed already", StringComparison.Ordinal)) != 1)
            differences.Append($"with {name}: its standard error [{string.Join(" | ", lines)}] does not end with the one report [{report}]\n");
    }
    return differences.Length == 0 ? null : differences.ToString();
}

// The cases a program's (* Traced: <case> … *) comments give, in their order: each case's name, the lines the program writes for it
// (all of the comment's lines but the last, each ended by a line feed), and the report --trace gives (its last line). A comment that
// ends on its first line (the words "(* Traced: … *)" in a program's description) gives none.
static List<(string Case, string Output, string Report)> TracedCases(string text)
{
    const string Start = "(* Traced:";
    var cases = new List<(string, string, string)>();
    for (int at = text.IndexOf(Start, StringComparison.Ordinal); at >= 0; at = text.IndexOf(Start, at + Start.Length, StringComparison.Ordinal))
    {
        int line = text.IndexOf('\n', at), end = text.IndexOf("*)", at, StringComparison.Ordinal);
        if (line < 0 || end < 0) break;
        if (end < line) continue;
        var lines = text[(line + 1)..end].Replace("\r\n", "\n").Split('\n');
        if (lines is [.. var rest, ""]) lines = rest;
        if (lines.Length > 0) cases.Add((text[(at + Start.Length)..line].Trim(), Lines(lines[..^1]), lines[^1]));
    }
    return cases;
}

// Whether a line is the report given, each "0x…" in it an address of sixteen hexadecimal digits (not NativeExecution's "0x*", whose
// "0x*)" before a report's ")" would end the (* … *) comment that holds it).
static bool Reports(string report, string line, int hexDigits = 16) =>
    System.Text.RegularExpressions.Regex.IsMatch(line, "^" + string.Join($"0x[0-9a-f]{{{hexDigits}}}", report.Split("0x…").Select(System.Text.RegularExpressions.Regex.Escape)) + "$");

// The units a program's (* Libraries: … *) comment names, separated by spaces (its last such comment's); none where it has none.
static string[] LibrariesOf(string text) => Listed(text, "(* Libraries:");

// The libraries a program's (* DLLs: … *) comment names, as LibrariesOf: each programs\Name.dpr, built as Name.dll beside it.
static string[] DllsOf(string text) => Listed(text, "(* DLLs:");

// The names a program's last comment starting so lists, separated by blanks.
static string[] Listed(string text, string start)
{
    int at = text.LastIndexOf(start, StringComparison.Ordinal);
    if (at < 0) return [];
    int end = text.IndexOf("*)", at, StringComparison.Ordinal);
    return end < 0 ? [] : text[(at + start.Length)..end].Split((char[])[' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries);
}

// A program built against its units' .nlib files, each written from its source in programs\ into the folder given, then the
// program copied there alone and built against them: null where it writes what it says, else what differs.
static string? CheckLibraries(string? compiler, string source, string folder, bool optimize, TargetDescription? targetPlatform = null)
{
    if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    var units = Path.Combine(folder, "units");
    Directory.CreateDirectory(units);
    var libraries = new List<string>();
    foreach (var unit in LibrariesOf(File.ReadAllText(source)))
    {
        var unitSource = Path.Combine(Path.GetDirectoryName(source)!, unit + ".pas");
        var nlib = Path.Combine(units, unit + ".nlib");
        var written = Build(compiler, unitSource, SourceEncoding.ReadText(unitSource), Path.Combine(units, unit + ".exe"), optimize, [.. libraries], nlib, targetPlatform: targetPlatform);
        if (!written.Succeeded) return $"the unit {unit}'s .nlib was not written:\n  " + string.Join("\n  ", written.Messages);
        libraries.Add(nlib);
    }
    var alone = Path.Combine(folder, Path.GetFileName(source));
    File.Copy(source, alone);
    var text = SourceEncoding.ReadText(alone);
    var (expected, exitCode, arguments, input) = Expected(text);
    if (expected is null) return "no (* Output: … *) comment";
    var executable = Path.Combine(folder, Path.GetFileNameWithoutExtension(source) + ".exe");
    var built = Build(compiler, alone, text, executable, optimize, [.. libraries], targetPlatform: targetPlatform);
    if (!built.Succeeded) return "the build against the .nlib files failed:\n  " + string.Join("\n  ", built.Messages);
    var (actual, code) = Run(executable, arguments, input);
    if (actual is null) return LimitPassed(code);
    var differences = new StringBuilder();
    if (Normalize(actual) != Normalize(expected))
        differences.Append($"its output differs:\n--- expected\n{Normalize(expected)}--- actual\n{Normalize(actual)}");
    if (code != exitCode) differences.Append($"its exit code is {code}, not {exitCode}");
    if (differences.Length == 0 && RunsOf(text) is int runs) differences.Append(RunAtOnce(executable, arguments, input, runs, expected, exitCode));
    return differences.Length == 0 ? null : differences.ToString();
}

// The run-time library's sources copied into folder (CopyRuntimeLibrary) and its units written there as .nlib files by npas
// --build-rtl; null where that succeeds, else what went wrong.
static string? BuildRuntimeLibrary(string? compiler, string folder, TargetDescription? targetPlatform = null)
{
    if (!CopyRuntimeLibrary(compiler, folder)) return "no run-time library found";
    var effectiveTarget = targetPlatform ?? TargetDescription.WindowsX64;
    var watch = Stopwatch.StartNew();
    string[] arguments = effectiveTarget == TargetDescription.WindowsX64
        ? ["--build-rtl", "--rtl", folder]
        : ["--platform", effectiveTarget.Platform, "--build-rtl", "--rtl", folder];
    var (code, written) = compiler is null ? RunNpas(arguments) : RunCompiler(compiler, arguments);
    watch.Stop();
    BuildTimes.Library = watch.Elapsed;
    if (code != 0) return $"npas --build-rtl: exit code {code}:{Environment.NewLine}{written}";
    var expectedSystemNlib = effectiveTarget == TargetDescription.WindowsX64
        ? Path.Combine(folder, "System.nlib")
        : Path.Combine(folder, effectiveTarget.Platform, "System.nlib");
    if (!File.Exists(expectedSystemNlib)) return $"npas --build-rtl wrote no {Path.GetRelativePath(folder, expectedSystemNlib)}";
    return null;
}

// The run-time library's sources (those beside the compiler given, else the frontend's) copied into folder, without their .nlib
// files; false where there are none.
static bool CopyRuntimeLibrary(string? compiler, string folder)
{
    var beside = compiler is null ? null : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(compiler))!, "rtl");
    var sources = beside is not null && File.Exists(Path.Combine(beside, "System.pas")) ? beside : NativePascal.Helpers.RuntimeLibrary.Folder;
    if (sources is null) return false;
    if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    Directory.CreateDirectory(folder);
    foreach (var file in Directory.GetFiles(sources))
        if (!file.EndsWith(".nlib", StringComparison.OrdinalIgnoreCase)) File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
    return true;
}

// The run-time library's sources copied into folder (CopyRuntimeLibrary) with a line put into one unit, before its
// initialization section, else before its end., where a declaration may be (TO-DO-PAS "npas: --build-rtl Reports a Unit That
// Fails"): the line's number.
static int RuntimeLibraryWithLine(string? compiler, string folder, string unit, string line)
{
    if (!CopyRuntimeLibrary(compiler, folder)) throw new DirectoryNotFoundException("no run-time library found");
    var path = Path.Combine(folder, unit + ".pas");
    var lines = File.ReadAllLines(path).ToList();
    int at = lines.IndexOf("initialization");
    if (at < 0) at = lines.LastIndexOf("end.");
    lines.Insert(at, line);
    File.WriteAllLines(path, lines);
    return at + 1;
}

// The compiler given run with its arguments, what it writes to its standard output and error (line feeds between lines), and its
// exit code; -1 where it runs for more than 10 minutes.
static (int ExitCode, string Written) RunCompiler(string compiler, string[] arguments)
{
    var start = new ProcessStartInfo(compiler) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    if (!process.WaitForExit(TimeSpan.FromMinutes(10)))
    {
        process.Kill(entireProcessTree: true);
        return (-1, output.Result + error.Result);
    }
    return (process.ExitCode, (output.Result + error.Result).Replace("\r\n", "\n"));
}

// npas run in this process, what it writes to the console captured.
static (int ExitCode, string Written) RunNpas(string[] arguments)
{
    var writer = new StringWriter();
    var (standard, error) = (Console.Out, Console.Error);
    Console.SetOut(writer);
    Console.SetError(writer);
    try { return (Npas.Main(arguments), writer.ToString()); }
    finally
    {
        Console.SetOut(standard);
        Console.SetError(error);
    }
}

// A document's example built and run: null where it writes the text after it, or reports the diagnostics, else what differs.
static string? CheckExample(string? compiler, string source, string expected)
{
    var text = File.ReadAllText(source);
    var executable = Path.ChangeExtension(source, ".exe");
    var built = Build(compiler, source, text, executable, optimize: false);
    if (expected.Contains(": error ", StringComparison.Ordinal))
    {
        if (built.Succeeded) return "it was built, where the document shows diagnostics";
        var folder = Path.GetDirectoryName(source)! + Path.DirectorySeparatorChar;
        var messages = built.Messages.Select(m => m.Replace(folder, "", StringComparison.OrdinalIgnoreCase)).ToList();
        var missing = expected.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim())
            .Where(line => !messages.Any(m => m.Contains(line, StringComparison.Ordinal))).ToList();
        return missing.Count == 0 ? null : "no message\n  " + string.Join("\n  ", missing) + "\namong\n  " + string.Join("\n  ", messages);
    }
    if (!built.Succeeded) return "the build failed:\n  " + string.Join("\n  ", built.Messages);
    var (_, exitCode, arguments, input) = Expected(text);
    var (actual, code) = Run(executable, arguments, input);
    if (actual is null) return LimitPassed(code);
    if (Normalize(actual) != Normalize(expected)) return $"its output differs:\n--- expected\n{Normalize(expected)}--- actual\n{Normalize(actual)}";
    return code == exitCode ? null : $"its exit code is {code}, not {exitCode}";
}

// A Markdown document's units by name, and its programs, each with the ```text block after it.
static (List<(string Name, string Text)> Units, List<(string Name, string Text, string Expected)> Programs) Examples(string markdown)
{
    var lines = markdown.Replace("\r\n", "\n").Split('\n');
    // Each fenced block, its language, its text without the fence's indentation, and whether only blank lines follow it
    // up to the next block.
    var blocks = new List<(string Language, string Text, bool Adjacent)>();
    for (int i = 0; i < lines.Length; i++)
    {
        var line = lines[i].TrimStart();
        if (!line.StartsWith("```", StringComparison.Ordinal)) continue;
        var language = line[3..].Trim();
        int indent = lines[i].Length - line.Length;
        var text = new StringBuilder();
        for (i++; i < lines.Length && lines[i].Trim() != "```"; i++)
            text.Append(lines[i].Length >= indent && lines[i][..indent].Trim().Length == 0 ? lines[i][indent..] : lines[i].TrimStart()).Append('\n');
        int next = i + 1;
        while (next < lines.Length && lines[next].Trim().Length == 0) next++;
        blocks.Add((language, text.ToString(), next < lines.Length && lines[next].TrimStart().StartsWith("```", StringComparison.Ordinal)));
    }
    var units = new List<(string Name, string Text)>();
    var shown = new List<(string, string, string)>();
    for (int b = 0; b < blocks.Count; b++)
    {
        if (blocks[b].Language != "pascal") continue;
        var heading = System.Text.RegularExpressions.Regex.Match(blocks[b].Text, @"^(?:\s|\{[^}]*\}|\(\*.*?\*\)|//[^\n]*)*(?:(partial)\s+)?(unit|program)\s+([\w.]+)",
            System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!heading.Success) continue;
        if (heading.Groups[2].Value.Equals("unit", StringComparison.OrdinalIgnoreCase))
        {
            var unitName = heading.Groups[3].Value;
            if (heading.Groups[1].Success)
            {
                // Honor a leading `// FileName.pas` comment if present; else generate unique companion names.
                var commentFile = System.Text.RegularExpressions.Regex.Match(blocks[b].Text, @"^\s*//\s*([\w.]+)\.pas\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (commentFile.Success) unitName = commentFile.Groups[1].Value;
                else if (units.Any(u => u.Name.Equals(unitName, StringComparison.OrdinalIgnoreCase)))
                    unitName = unitName + ".Part" + (units.Count(u => u.Name.Equals(heading.Groups[3].Value, StringComparison.OrdinalIgnoreCase)
                        || u.Name.StartsWith(heading.Groups[3].Value + ".", StringComparison.OrdinalIgnoreCase)) + 1);
            }
            units.Add((unitName, blocks[b].Text));
        }
        else if (blocks[b].Adjacent && b + 1 < blocks.Count && blocks[b + 1].Language == "text") shown.Add((heading.Groups[3].Value, blocks[b].Text, blocks[b + 1].Text));
    }
    return (units, shown);
}

// Lines as a program writes them, each ended (the comparison is of ends of line as line feeds).
static string Lines(params string[] lines) => string.Concat(lines.Select(line => line + (char)10));

// A C# library's .nlib as ncs writes one, from its declarations (its view's and lowering's sections, which npas does not read,
// placeholders): Across.Shapes, built against the core given, an enumeration and a static class of a static method.
static void WriteCSharpLibrary(string path, string core)
{
    const string CSharp = "native-csharp";
    var shade = new NativeCompiler.Hnir.EnumType("Across.Shapes.Shade", (NativeCompiler.Hnir.PrimitiveType)NativeCompiler.Hnir.HType.I32);
    ImmutableArray<NativeCompiler.Modules.NlibType> types =
    [
        new(NativeCompiler.Modules.NlibTypeKind.Enum, "Across.Shapes", "Shade", "Across.Shapes.Shade", NativeCompiler.Modules.NlibModifiers.None)
        {
            Underlying = NativeCompiler.Hnir.HType.I32,
            Members = [.. new[] { "Light", "Dark" }.Select((member, i) => new NativeCompiler.Modules.NlibMember(NativeCompiler.Modules.NlibMemberKind.Constant,
                member, "", NativeCompiler.Modules.NlibModifiers.Static, shade) { Value = i })],
        },
        new(NativeCompiler.Modules.NlibTypeKind.Class, "Across.Shapes", "Measure", "Across.Shapes.Measure", NativeCompiler.Modules.NlibModifiers.Static)
        {
            Members =
            [
                new(NativeCompiler.Modules.NlibMemberKind.Method, "Area", "Across.Shapes.Measure.Area(int,int)", NativeCompiler.Modules.NlibModifiers.Static,
                    NativeCompiler.Hnir.HType.I32)
                {
                    Parameters = [new("width", NativeCompiler.Hnir.HType.I32, NativeCompiler.Modules.NlibPassing.Value),
                        new("height", NativeCompiler.Hnir.HType.I32, NativeCompiler.Modules.NlibPassing.Value)],
                },
            ],
        },
    ];
    var coreHash = File.Exists(core) ? NativeCompiler.Modules.NlibLibrary.Read(core).Manifest.DeclarationsHash : new string('0', 64);
    var manifest = new NativeCompiler.Modules.NlibManifest
    {
        Name = "Across.Shapes", Version = "1.0", LanguageId = CSharp, Dependencies = [new("NativeCore", coreHash)],
    };
    var code = new NativeCompiler.Hnir.Module("Across.Shapes", CSharp, NativeCompiler.Hnir.Verifier.PlatformContract, [], [], [], [], []);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllBytes(path, NativeCompiler.Modules.Nlib.Write(manifest, [
        new(NativeCompiler.Modules.Nlib.Declarations, NativeCompiler.Modules.Nlib.Platform, NativeCompiler.Modules.NlibDeclarations.Write(types)),
        new(NativeCompiler.Modules.Nlib.View, CSharp, [0xFF, 0xFE, 0xFD]), new("lowering", CSharp, [0xFF, 0xFE, 0xFD]),
        new(NativeCompiler.Modules.Nlib.Code, NativeCompiler.Modules.Nlib.Platform, NativeCompiler.Hnir.HnirBinary.Write(code))]).Bytes);
}

// The output, exit code, command line and input a program's last comments give.
static (string? Output, int ExitCode, string Arguments, string? Input) Expected(string text)
{
    const string OutputStart = "(* Output:", ExitStart = "(* ExitCode:", ArgumentsStart = "(* Arguments:", InputStart = "(* Input:";
    // The lines after a comment's start, up to its end.
    string? LinesOf(string comment)
    {
        int at = text.LastIndexOf(comment, StringComparison.Ordinal);
        if (at < 0) return null;
        int start = text.IndexOf('\n', at) + 1, end = text.IndexOf("*)", start, StringComparison.Ordinal);
        return start > 0 && end >= start ? text[start..end] : null;
    }
    string? output = LinesOf(OutputStart);
    int exitCode = 0;
    int exit = text.LastIndexOf(ExitStart, StringComparison.Ordinal);
    if (exit >= 0)
    {
        int end = text.IndexOf("*)", exit, StringComparison.Ordinal);
        if (end > exit) exitCode = int.Parse(text[(exit + ExitStart.Length)..end].Trim());
    }
    string arguments = "";
    int given = text.LastIndexOf(ArgumentsStart, StringComparison.Ordinal);
    if (given >= 0)
    {
        int end = text.IndexOf("*)", given, StringComparison.Ordinal);
        if (end > given) arguments = text[(given + ArgumentsStart.Length)..end].Trim();
    }
    return (output, exitCode, arguments, LinesOf(InputStart));
}

// The seconds a program's (* BuildSeconds: N *) comment gives its build, or null where it has none.
static int? BuildSeconds(string text)
{
    const string Start = "(* BuildSeconds:";
    int at = text.LastIndexOf(Start, StringComparison.Ordinal);
    int end = at < 0 ? -1 : text.IndexOf("*)", at, StringComparison.Ordinal);
    return end > at ? int.Parse(text[(at + Start.Length)..end].Trim()) : null;
}

// The times a program's (* Runs: N *) comment runs it again at once, or null where it has none.
static int? RunsOf(string text)
{
    const string Start = "(* Runs:";
    int at = text.LastIndexOf(Start, StringComparison.Ordinal);
    int end = at < 0 ? -1 : text.IndexOf("*)", at, StringComparison.Ordinal);
    return end > at ? int.Parse(text[(at + Start.Length)..end].Trim()) : null;
}

// A text's lines ended with LF, and the address after a runtime error's code as "<address>", so that a program's output
// compares with any address there: dcc64 37.0's and npas's programs write their own code's ("Runtime error 210 at
// 00007FF6BD31371F", TO-DO-PAS "Native Pascal: The Address After a Runtime Error's Code").
static string Normalize(string text) =>
    System.Text.RegularExpressions.Regex.Replace(text.Replace("\r\n", "\n"), @"(Runtime error +\d+ at )[0-9A-F]{16}\b", "${1}<address>");

// The executable's standard output, as UTF-8, and its exit code; a null output where it passes a run's limits (WaitWithinLimits).
// Its standard input is the input given, as UTF-8 without a byte order mark, where one is.
static (string? Output, int ExitCode) Run(string executable, string arguments = "", string? input = null) => Finish(Start(executable, arguments, input));

// The executable started on an isolated hidden desktop (AGENTS.md section 11), its standard output being read, and its
// standard input written, where an input is given. Its standard error is drained and dropped: what an unhandled exception's
// frames write there is checked by RunWithError's callers alone.
static HiddenProcess Start(string executable, string arguments, string? input) =>
    HiddenDesktop.Start(executable, arguments, input, envOverrides: null, captureError: false);

// A started executable's standard output and exit code, once it ends; a null output where it passes a run's limits
// (WaitWithinLimits), with the limit's code for LimitPassed.
static (string? Output, int ExitCode) Finish(HiddenProcess started)
{
    using var process = started;
    if (WaitWithinLimits(process) is var limit && limit != 0) return (null, limit);
    return (process.Output.Result, process.ExitCode);
}

// A process waited for until it ends, within a run's limits (TO-DO-PAS "Native Pascal: PascalExecution's Time Limit Under
// Load"): 20 seconds of its own processor time, for a program too slow or in a loop, and 5 minutes by the clock, for one that
// waits forever; on a machine loaded with other checks a run takes longer by the clock, not by its processor time. 0 where it
// ends, else the limit it passed, -1 the processor time's and -2 the clock's, the process killed.
static int WaitWithinLimits(HiddenProcess process)
{
    while (!process.WaitForExit(250))
    {
        TimeSpan processor, clock;
        try
        {
            processor = process.TotalProcessorTime;
            clock = DateTime.Now - process.StartTime;
        }
        catch (InvalidOperationException)
        {
            continue;
        }
        int limit = processor.TotalSeconds > 20 ? -1 : clock.TotalMinutes > 5 ? -2 : 0;
        if (limit == 0) continue;
        process.Kill();
        return limit;
    }
    return 0;
}

// The limit a run passed, in words, by the code WaitWithinLimits gives it.
static string LimitPassed(int limit) => limit == -2 ? "it did not end in 5 minutes" : "it used more than 20 seconds of processor time";

// The executable run on an isolated hidden desktop with an argument, and NATIVE_PASCAL_VERBOSE set to the value given where
// one is: its standard output and error, as UTF-8, and its exit code; a null output where it passes a run's limits
// (WaitWithinLimits), with the limit's code.
static (string? Output, string Error, int ExitCode) RunWithError(string executable, string argument, string? verbose)
{
    var envOverrides = new Dictionary<string, string?> { ["NATIVE_PASCAL_VERBOSE"] = verbose };
    var argString = argument.Length > 0 ? $"\"{argument}\"" : "";
    using var process = HiddenDesktop.Start(executable, argString, input: null, envOverrides, captureError: true);
    if (WaitWithinLimits(process) is var limit && limit != 0) return (null, LimitPassed(limit), limit);
    return (process.Output.Result, process.Error.Result, process.ExitCode);
}

// An LLVM tool of the pinned toolchain run with the arguments: what it writes to its standard output and error.
static string LlvmTool(string tool, params string[] arguments)
{
    var start = new ProcessStartInfo(Path.Combine(NativeCompiler.Llvm.Toolchain.LlvmBin, tool + ".exe")) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    var error = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return output + error.Result;
}

// The lines of a file's entries in what llvm-pdbutil dump -l shows: each "<line> <address> !" under a heading that names the file
// (its full path, then its checksum).
static HashSet<int> PdbLines(string lines, string file)
{
    var found = new HashSet<int>();
    var under = false;
    foreach (var line in lines.Split('\n'))
    {
        if (System.Text.RegularExpressions.Regex.IsMatch(line, @"^\s*[A-Za-z]:\\.*\(SHA-256: [0-9A-F]{64}\)\s*$|^\s*[A-Za-z]:\\\S+\s*$"))
            under = line.Trim().StartsWith(file + " ", StringComparison.OrdinalIgnoreCase) || line.Trim().Equals(file, StringComparison.OrdinalIgnoreCase);
        else if (under)
            foreach (System.Text.RegularExpressions.Match entry in System.Text.RegularExpressions.Regex.Matches(line, @"(\d+) [0-9A-F]{8} !")) found.Add(int.Parse(entry.Groups[1].Value));
    }
    return found;
}

static bool Matches(string name, string pattern)
{
    var parts = pattern.Split('*');
    if (!name.StartsWith(parts[0], StringComparison.OrdinalIgnoreCase)) return false;
    int at = parts[0].Length;
    for (int i = 1; i < parts.Length; i++)
    {
        int found = name.IndexOf(parts[i], at, StringComparison.OrdinalIgnoreCase);
        if (found < 0 || i == parts.Length - 1 && parts[i].Length > 0 && !name.EndsWith(parts[i], StringComparison.OrdinalIgnoreCase)) return false;
        at = found + parts[i].Length;
    }
    return true;
}

// The repository's root: the folder above this program's that holds DevTools.slnx.
static string FindRoot()
{
    for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        if (File.Exists(Path.Combine(directory.FullName, "DevTools.slnx"))) return directory.FullName;
    throw new DirectoryNotFoundException("DevTools.slnx was not found above " + AppContext.BaseDirectory);
}

// The programs' -O0 build times summed (Stopwatch ticks), with the run-time library from its sources and from its .nlib files, and
// the time npas --build-rtl took to write those.
static class BuildTimes
{
    public static long Sources;
    public static long Nlibs;
    public static TimeSpan Library;
}
