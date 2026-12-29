// Checks of the platform's driver slice 8 (Documents/architecture/native-compiler-platform-driver-draft.md, section 4):
// programs as .nlibs (question 12), linking from .nlibs alone through both ncs and npas with no sources and no frontend
// invoked, byte-for-byte equality of the two executables (apart from PE link stamps, LinkStamps.Of) and their HNIR listings
// at -O0 and -O2, identical runtime outputs and exit codes, --library-path discovery, and error cases (zero entry points,
// two entry points, missing dependency, stale dependency, wrong options). Returns 1 if any check fails.
using System.Diagnostics;
using NativeCompiler.Compiler;
using NativeCompiler.FrontendContract;
using NativeCompiler.Linker;
using NativeCompiler.Modules;
using NativeCompiler.Platform;
using NativeCSharp.Compiler;
using NativePascal.Compiler;

int passed = 0, failed = 0;

void Check(bool ok, string description)
{
    if (ok) passed++;
    else
    {
        failed++;
        Console.WriteLine("FAIL: " + description);
    }
}

(int Exit, string Output, string Error) RunNcs(params string[] args)
{
    var (output, error) = (Console.Out, Console.Error);
    var (captured, failedOut) = (new StringWriter(), new StringWriter());
    Console.SetOut(captured);
    Console.SetError(failedOut);
    try { return (Ncs.Main(args), captured.ToString(), failedOut.ToString()); }
    finally
    {
        Console.SetOut(output);
        Console.SetError(error);
    }
}

(int Exit, string Output, string Error) RunNpas(params string[] args)
{
    var (output, error) = (Console.Out, Console.Error);
    var (captured, failedOut) = (new StringWriter(), new StringWriter());
    Console.SetOut(captured);
    Console.SetError(failedOut);
    try { return (Npas.Main(args), captured.ToString(), failedOut.ToString()); }
    finally
    {
        Console.SetOut(output);
        Console.SetError(error);
    }
}

(int Exit, string Output, string Error) RunNcp(params string[] args)
{
    var (output, error) = (Console.Out, Console.Error);
    var (captured, failedOut) = (new StringWriter(), new StringWriter());
    Console.SetOut(captured);
    Console.SetError(failedOut);
    try { return (Ncp.Main(args), captured.ToString(), failedOut.ToString()); }
    finally
    {
        Console.SetOut(output);
        Console.SetError(error);
    }
}

static (int Exit, string Output) RunExe(string path, params string[] arguments)
{
    var info = new ProcessStartInfo(path)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };
    foreach (var arg in arguments) info.ArgumentList.Add(arg);
    using var process = Process.Start(info)!;
    var stdout = process.StandardOutput.ReadToEnd();
    var stderr = process.StandardError.ReadToEnd();
    process.WaitForExit();
    return (process.ExitCode, (stdout + stderr).Replace("\r\n", "\n"));
}

static string? CompareExecutables(string aPath, string bPath)
{
    var a = File.ReadAllBytes(aPath);
    var b = File.ReadAllBytes(bPath);
    if (a.Length != b.Length) return $"sizes differ: {a.Length} vs {b.Length}";
    static void ZeroStamps(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        foreach (var stamp in LinkStamps.Of(stream))
            for (int i = 0; i < stamp.Length; i++) bytes[stamp.Offset + i] = 0;
    }
    ZeroStamps(a);
    ZeroStamps(b);
    for (int i = 0; i < a.Length; i++)
        if (a[i] != b[i]) return $"first differing byte outside LinkStamps at offset 0x{i:X}: 0x{a[i]:X2} vs 0x{b[i]:X2}";
    return null;
}

static string? CompareFiles(string aPath, string bPath)
{
    var a = File.ReadAllBytes(aPath);
    var b = File.ReadAllBytes(bPath);
    if (a.Length != b.Length) return $"sizes differ: {a.Length} vs {b.Length}";
    for (int i = 0; i < a.Length; i++)
        if (a[i] != b[i]) return $"first differing byte at offset 0x{i:X}: 0x{a[i]:X2} vs 0x{b[i]:X2}";
    return null;
}

var root = new DirectoryInfo(AppContext.BaseDirectory);
while (root.Parent is not null && !File.Exists(Path.Combine(root.FullName, "DevTools.slnx"))) root = root.Parent;
var config = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd('\\', '/')).Parent!.Name;
var npasRtl = Path.Combine(root.FullName, "src", "frontends", "pascal", "NativePascal.Compiler", "bin", config, "net10.0", "rtl");
var systemNlib = Path.Combine(npasRtl, "System.nlib");
Check(File.Exists(systemNlib), $"Native Pascal RTL System.nlib exists beside npas ({systemNlib})");

var work = Path.Combine(AppContext.BaseDirectory, "work");
if (Directory.Exists(work)) Directory.Delete(work, recursive: true);
Directory.CreateDirectory(work);

var srcDir = Directory.CreateDirectory(Path.Combine(work, "src")).FullName;
var nlibDir = Directory.CreateDirectory(Path.Combine(work, "nlibs")).FullName;
var coreDir = Directory.CreateDirectory(Path.Combine(work, "core")).FullName;
var coreNlib = Path.Combine(coreDir, "NativeCore.nlib");
var coreMathNlib = Path.Combine(coreDir, "CoreMath.nlib");

var emitCore = RunNcs("--emit-core", coreNlib);
Check(emitCore.Exit == 0 && File.Exists(coreNlib) && File.Exists(coreMathNlib),
    $"ncs --emit-core writes NativeCore.nlib and CoreMath.nlib: exit {emitCore.Exit}: {emitCore.Output.Trim()} {emitCore.Error.Trim()}");

// Shared Pascal unit used by both scenarios.
var geoSrc = Path.Combine(srcDir, "GeoUnit.pas");
File.WriteAllText(geoSrc, """
    unit GeoUnit;
    interface
    type
      TBox = class
      private
        FW, FH: Integer;
      public
        constructor Create(W, H: Integer);
        function Area: Integer;
      end;
    function Scale(X, Factor: Integer): Integer;
    function LabelOf(const Name: string; Value: Integer): string;
    implementation
    constructor TBox.Create(W, H: Integer);
    begin
      FW := W;
      FH := H;
    end;
    function TBox.Area: Integer;
    begin
      Result := FW * FH;
    end;
    function Scale(X, Factor: Integer): Integer;
    begin
      Result := X * Factor;
    end;
    function LabelOf(const Name: string; Value: Integer): string;
    var
      S: string;
    begin
      Str(Value, S);
      Result := Name + '=' + S;
    end;
    initialization
      WriteLn('geo:init');
    finalization
      WriteLn('geo:fin');
    end.
    """);

var geoNlib = Path.Combine(nlibDir, "GeoUnit.nlib");
var geoBuilt = RunNpas(geoSrc, "--rtl", npasRtl, "--emit-nlib", geoNlib);
Check(geoBuilt.Exit == 0 && File.Exists(geoNlib),
    $"npas --emit-nlib writes GeoUnit.nlib: exit {geoBuilt.Exit}: {geoBuilt.Output.Trim()} {geoBuilt.Error.Trim()}");
var showGeo = RunNpas("--show-nlib", geoNlib);
Check(showGeo.Exit == 0 && !showGeo.Output.Contains("a program", StringComparison.Ordinal),
    $"--show-nlib of a unit does not say 'a program': {showGeo.Output.Trim()}");

// =========================================================================
// Scenario 1: C# program + Pascal unit -> .nlibs -> linked via ncs & npas
// =========================================================================
var csAppSrc = Path.Combine(srcDir, "CSharpApp.cs");
File.WriteAllText(csAppSrc, """
    using System;
    using GeoUnit;

    static class Program
    {
        static int Main()
        {
            int scaled = Unit.Scale(6, 7);
            var box = new TBox(3, 5);
            int area = box.Area();
            box.Free();
            Console.WriteLine(Unit.LabelOf("scaled", scaled));
            Console.WriteLine("area=" + area);
            return 7;
        }
    }
    """);

var csAppNlib = Path.Combine(nlibDir, "CSharpApp.nlib");
var csAppBuilt = RunNcs(csAppSrc, "-l", geoNlib, "--library-path", "NativePascal=" + npasRtl, "--core", coreNlib, "--emit-nlib", csAppNlib);
Check(csAppBuilt.Exit == 0 && File.Exists(csAppNlib),
    $"ncs --emit-nlib writes C# program CSharpApp.nlib: exit {csAppBuilt.Exit}: {csAppBuilt.Output.Trim()} {csAppBuilt.Error.Trim()}");

var showCsAppNcs = RunNcs("--show-nlib", csAppNlib);
var showCsAppNpas = RunNpas("--show-nlib", csAppNlib);
Check(showCsAppNcs.Exit == 0 && showCsAppNcs.Output.Contains("a program", StringComparison.Ordinal),
    $"ncs --show-nlib of CSharpApp.nlib says 'a program': {showCsAppNcs.Output.Trim()}");
Check(showCsAppNpas.Exit == 0 && showCsAppNpas.Output.Contains("a program", StringComparison.Ordinal),
    $"npas --show-nlib of CSharpApp.nlib says 'a program': {showCsAppNpas.Output.Trim()}");

const string expectedCsOutput = "geo:init\nscaled=42\narea=15\ngeo:fin\n";

foreach (var opt in new[] { "-O0", "-O2" })
{
    var ncsDir = Directory.CreateDirectory(Path.Combine(work, "cs-ncs" + opt)).FullName;
    var npasDir = Directory.CreateDirectory(Path.Combine(work, "cs-npas" + opt)).FullName;
    var ncsExe = Path.Combine(ncsDir, "App.exe");
    var npasExe = Path.Combine(npasDir, "App.exe");
    var ncsHnir = Path.Combine(ncsDir, "App.hnir");
    var npasHnir = Path.Combine(npasDir, "App.hnir");

    string[] common = ["-l", coreMathNlib, "-l", coreNlib, "-l", systemNlib, "-l", geoNlib, "-l", csAppNlib, opt];
    var r1 = RunNcs([.. common, "--emit-hnir", ncsHnir, "-o", ncsExe]);
    var r2 = RunNpas([.. common, "--emit-hnir", npasHnir, "-o", npasExe]);
    Check(r1.Exit == 0 && File.Exists(ncsExe), $"ncs links C# program + Pascal unit from .nlibs ({opt}): exit {r1.Exit}: {r1.Output.Trim()} {r1.Error.Trim()}");
    Check(r2.Exit == 0 && File.Exists(npasExe), $"npas links C# program + Pascal unit from .nlibs ({opt}): exit {r2.Exit}: {r2.Output.Trim()} {r2.Error.Trim()}");

    if (r1.Exit == 0 && r2.Exit == 0)
    {
        var hnirDiff = CompareFiles(ncsHnir, npasHnir);
        Check(hnirDiff is null, $"C# program + Pascal unit ({opt}) HNIR listings equal byte for byte: {hnirDiff}");
        var specDiff = CompareFiles(Path.ChangeExtension(ncsHnir, ".specialized.hnir"), Path.ChangeExtension(npasHnir, ".specialized.hnir"));
        Check(specDiff is null, $"C# program + Pascal unit ({opt}) specialized HNIR listings equal byte for byte: {specDiff}");
        var exeDiff = CompareExecutables(ncsExe, npasExe);
        Check(exeDiff is null, $"C# program + Pascal unit ({opt}) executables equal byte for byte apart from LinkStamps: {exeDiff}");

        var run1 = RunExe(ncsExe);
        var run2 = RunExe(npasExe);
        Check(run1.Exit == 7 && run1.Output == expectedCsOutput, $"C# program ({opt}, ncs) output and exit code: exit {run1.Exit}, out '{run1.Output}'");
        Check(run2.Exit == 7 && run2.Output == expectedCsOutput, $"C# program ({opt}, npas) output and exit code: exit {run2.Exit}, out '{run2.Output}'");
    }
}

// Scenario 1 with --library-path resolving System.nlib, NativeCore.nlib, CoreMath.nlib automatically by hash.
{
    var ncsDir = Directory.CreateDirectory(Path.Combine(work, "cs-libpath-ncs")).FullName;
    var npasDir = Directory.CreateDirectory(Path.Combine(work, "cs-libpath-npas")).FullName;
    var ncsExe = Path.Combine(ncsDir, "App.exe");
    var npasExe = Path.Combine(npasDir, "App.exe");
    string[] common = ["-l", csAppNlib, "-l", geoNlib, "--library-path", npasRtl, "--library-path", coreDir, "-O2"];
    var r1 = RunNcs([.. common, "-o", ncsExe]);
    var r2 = RunNpas([.. common, "-o", npasExe]);
    Check(r1.Exit == 0 && r2.Exit == 0, $"both drivers link C# program from .nlibs with --library-path: ncs={r1.Exit} ({r1.Output.Trim()}), npas={r2.Exit} ({r2.Output.Trim()})");
    if (r1.Exit == 0 && r2.Exit == 0)
    {
        var exeDiff = CompareExecutables(ncsExe, npasExe);
        Check(exeDiff is null, $"C# program (--library-path) executables equal byte for byte apart from LinkStamps: {exeDiff}");
        var run1 = RunExe(ncsExe);
        var run2 = RunExe(npasExe);
        Check(run1.Exit == 7 && run1.Output == expectedCsOutput && run2 == run1, $"C# program (--library-path) outputs match: ncs=({run1.Exit}), npas=({run2.Exit})");
    }
}

// =========================================================================
// Scenario 2: Pascal program + C# library + Pascal unit -> .nlibs -> linked via ncs & npas
// =========================================================================
var calcSrc = Path.Combine(srcDir, "CalcLib.cs");
File.WriteAllText(calcSrc, """
    namespace Calc;

    public class Adder
    {
        readonly int _bias;
        public Adder(int bias) { _bias = bias; }
        public virtual int Apply(int x) => x + _bias;
        public static string Tag(string name, int total) => name + ":" + total;
    }
    """);

var calcNlib = Path.Combine(nlibDir, "CalcLib.nlib");
var calcBuilt = RunNcs(calcSrc, "--core", coreNlib, "--emit-nlib", calcNlib);
Check(calcBuilt.Exit == 0 && File.Exists(calcNlib),
    $"ncs --emit-nlib writes C# library CalcLib.nlib: exit {calcBuilt.Exit}: {calcBuilt.Output.Trim()} {calcBuilt.Error.Trim()}");
var showCalc = RunNcs("--show-nlib", calcNlib);
Check(showCalc.Exit == 0 && !showCalc.Output.Contains("a program", StringComparison.Ordinal),
    $"--show-nlib of C# library CalcLib.nlib does not say 'a program': {showCalc.Output.Trim()}");

var pasAppSrc = Path.Combine(srcDir, "PasApp.dpr");
File.WriteAllText(pasAppSrc, """
    program PasApp;
    uses
      GeoUnit, Calc;
    var
      Box: TBox;
      A: Adder;
      Total: Integer;
    begin
      Box := TBox.Create(4, 6);
      try
        A := Adder.Create(10);
        try
          Total := A.Apply(Box.Area + Scale(3, 5));
          WriteLn(Adder.Tag('total', Total));
          WriteLn(LabelOf('box', Box.Area));
        finally
          A.Free;
        end;
      finally
        Box.Free;
      end;
      ExitCode := 9;
    end.
    """);

var pasAppNlib = Path.Combine(nlibDir, "PasApp.nlib");
var pasAppBuilt = RunNpas(pasAppSrc, "-l", geoNlib, "-l", calcNlib, "-l", coreNlib, "--rtl", npasRtl, "--library-path", coreDir, "--emit-nlib", pasAppNlib);
Check(pasAppBuilt.Exit == 0 && File.Exists(pasAppNlib),
    $"npas --emit-nlib writes Pascal program PasApp.nlib: exit {pasAppBuilt.Exit}: {pasAppBuilt.Output.Trim()} {pasAppBuilt.Error.Trim()}");

var showPasAppNcs = RunNcs("--show-nlib", pasAppNlib);
var showPasAppNpas = RunNpas("--show-nlib", pasAppNlib);
Check(showPasAppNcs.Exit == 0 && showPasAppNcs.Output.Contains("a program (entry $main)", StringComparison.Ordinal),
    $"ncs --show-nlib of PasApp.nlib says 'a program (entry $main)': {showPasAppNcs.Output.Trim()}");
Check(showPasAppNpas.Exit == 0 && showPasAppNpas.Output.Contains("a program (entry $main)", StringComparison.Ordinal),
    $"npas --show-nlib of PasApp.nlib says 'a program (entry $main)': {showPasAppNpas.Output.Trim()}");

const string expectedPasOutput = "geo:init\ntotal:49\nbox=24\ngeo:fin\n";

foreach (var opt in new[] { "-O0", "-O2" })
{
    var ncsDir = Directory.CreateDirectory(Path.Combine(work, "pas-ncs" + opt)).FullName;
    var npasDir = Directory.CreateDirectory(Path.Combine(work, "pas-npas" + opt)).FullName;
    var ncsExe = Path.Combine(ncsDir, "PasApp.exe");
    var npasExe = Path.Combine(npasDir, "PasApp.exe");
    var ncsHnir = Path.Combine(ncsDir, "PasApp.hnir");
    var npasHnir = Path.Combine(npasDir, "PasApp.hnir");

    string[] common = ["-l", coreMathNlib, "-l", coreNlib, "-l", systemNlib, "-l", geoNlib, "-l", calcNlib, "-l", pasAppNlib, opt];
    var r1 = RunNcs([.. common, "--emit-hnir", ncsHnir, "-o", ncsExe]);
    var r2 = RunNpas([.. common, "--emit-hnir", npasHnir, "-o", npasExe]);
    Check(r1.Exit == 0 && File.Exists(ncsExe), $"ncs links Pascal program + C# library from .nlibs ({opt}): exit {r1.Exit}: {r1.Output.Trim()} {r1.Error.Trim()}");
    Check(r2.Exit == 0 && File.Exists(npasExe), $"npas links Pascal program + C# library from .nlibs ({opt}): exit {r2.Exit}: {r2.Output.Trim()} {r2.Error.Trim()}");

    if (r1.Exit == 0 && r2.Exit == 0)
    {
        var hnirDiff = CompareFiles(ncsHnir, npasHnir);
        Check(hnirDiff is null, $"Pascal program + C# library ({opt}) HNIR listings equal byte for byte: {hnirDiff}");
        var specDiff = CompareFiles(Path.ChangeExtension(ncsHnir, ".specialized.hnir"), Path.ChangeExtension(npasHnir, ".specialized.hnir"));
        Check(specDiff is null, $"Pascal program + C# library ({opt}) specialized HNIR listings equal byte for byte: {specDiff}");
        var exeDiff = CompareExecutables(ncsExe, npasExe);
        Check(exeDiff is null, $"Pascal program + C# library ({opt}) executables equal byte for byte apart from LinkStamps: {exeDiff}");

        var run1 = RunExe(ncsExe);
        var run2 = RunExe(npasExe);
        Check(run1.Exit == 9 && run1.Output == expectedPasOutput, $"Pascal program ({opt}, ncs) output and exit code: exit {run1.Exit}, out '{run1.Output}'");
        Check(run2.Exit == 9 && run2.Output == expectedPasOutput, $"Pascal program ({opt}, npas) output and exit code: exit {run2.Exit}, out '{run2.Output}'");
    }
}

// Scenario 2 with --library-path resolving System.nlib, NativeCore.nlib, CoreMath.nlib automatically by hash.
{
    var ncsDir = Directory.CreateDirectory(Path.Combine(work, "pas-libpath-ncs")).FullName;
    var npasDir = Directory.CreateDirectory(Path.Combine(work, "pas-libpath-npas")).FullName;
    var ncsExe = Path.Combine(ncsDir, "PasApp.exe");
    var npasExe = Path.Combine(npasDir, "PasApp.exe");
    string[] common = ["-l", pasAppNlib, "-l", geoNlib, "-l", calcNlib, "--library-path", npasRtl, "--library-path", coreDir, "-O2"];
    var r1 = RunNcs([.. common, "-o", ncsExe]);
    var r2 = RunNpas([.. common, "-o", npasExe]);
    Check(r1.Exit == 0 && r2.Exit == 0, $"both drivers link Pascal program from .nlibs with --library-path: ncs={r1.Exit} ({r1.Output.Trim()}), npas={r2.Exit} ({r2.Output.Trim()})");
    if (r1.Exit == 0 && r2.Exit == 0)
    {
        var exeDiff = CompareExecutables(ncsExe, npasExe);
        Check(exeDiff is null, $"Pascal program (--library-path) executables equal byte for byte apart from LinkStamps: {exeDiff}");
        var run1 = RunExe(ncsExe);
        var run2 = RunExe(npasExe);
        Check(run1.Exit == 9 && run1.Output == expectedPasOutput && run2 == run1, $"Pascal program (--library-path) outputs match: ncs=({run1.Exit}), npas=({run2.Exit})");
    }
}

// =========================================================================
// Scenario 3: Top-level statements C# program + Main(string[] args) wrapper
// =========================================================================
{
    var topSrc = Path.Combine(srcDir, "TopApp.cs");
    File.WriteAllText(topSrc, """
        System.Console.WriteLine("top:" + GeoUnit.Unit.Scale(5, 8));
        """);
    var topNlib = Path.Combine(nlibDir, "TopApp.nlib");
    var topBuilt = RunNcs(topSrc, "-l", geoNlib, "--library-path", "NativePascal=" + npasRtl, "--core", coreNlib, "--emit-nlib", topNlib);
    Check(topBuilt.Exit == 0 && File.Exists(topNlib),
        $"ncs --emit-nlib writes top-level statements C# program TopApp.nlib: exit {topBuilt.Exit}: {topBuilt.Output.Trim()} {topBuilt.Error.Trim()}");
    var showTop = RunNcs("--show-nlib", topNlib);
    Check(showTop.Exit == 0 && showTop.Output.Contains("a program", StringComparison.Ordinal),
        $"--show-nlib of top-level statements TopApp.nlib says 'a program': {showTop.Output.Trim()}");
    var ncsTopExe = Path.Combine(Directory.CreateDirectory(Path.Combine(work, "top-ncs")).FullName, "TopApp.exe");
    var npasTopExe = Path.Combine(Directory.CreateDirectory(Path.Combine(work, "top-npas")).FullName, "TopApp.exe");
    string[] common = ["-l", coreMathNlib, "-l", coreNlib, "-l", systemNlib, "-l", geoNlib, "-l", topNlib, "-O2"];
    var r1 = RunNcs([.. common, "-o", ncsTopExe]);
    var r2 = RunNpas([.. common, "-o", npasTopExe]);
    Check(r1.Exit == 0 && r2.Exit == 0, $"both drivers link top-level C# program from .nlibs: ncs={r1.Exit} ({r1.Output.Trim()}), npas={r2.Exit} ({r2.Output.Trim()})");
    if (r1.Exit == 0 && r2.Exit == 0)
    {
        var diff = CompareExecutables(ncsTopExe, npasTopExe);
        Check(diff is null, $"top-level C# program executables equal byte for byte apart from LinkStamps: {diff}");
        var run1 = RunExe(ncsTopExe);
        var run2 = RunExe(npasTopExe);
        Check(run1.Exit == 0 && run1.Output == "geo:init\ntop:40\ngeo:fin\n" && run2 == run1,
            $"top-level C# program outputs match: ncs=({run1.Exit}, '{run1.Output}'), npas=({run2.Exit}, '{run2.Output}')");
    }

    var argsSrc = Path.Combine(srcDir, "ArgsApp.cs");
    File.WriteAllText(argsSrc, """
        using System;
        static class Program
        {
            static int Main(string[] args)
            {
                Console.WriteLine(string.Join(",", args));
                return args.Length;
            }
        }
        """);
    var argsNlib = Path.Combine(nlibDir, "ArgsApp.nlib");
    var argsBuilt = RunNcs(argsSrc, "--core", coreNlib, "--emit-nlib", argsNlib);
    Check(argsBuilt.Exit == 0 && File.Exists(argsNlib),
        $"ncs --emit-nlib writes Main(string[] args) program ArgsApp.nlib: exit {argsBuilt.Exit}: {argsBuilt.Output.Trim()}");
    var showArgs = RunNcs("--show-nlib", argsNlib);
    Check(showArgs.Exit == 0 && showArgs.Output.Contains("a program (entry $entry)", StringComparison.Ordinal),
        $"--show-nlib of ArgsApp.nlib says 'a program (entry $entry)': {showArgs.Output.Trim()}");
    var ncsArgsExe = Path.Combine(Directory.CreateDirectory(Path.Combine(work, "args-ncs")).FullName, "ArgsApp.exe");
    var npasArgsExe = Path.Combine(Directory.CreateDirectory(Path.Combine(work, "args-npas")).FullName, "ArgsApp.exe");
    string[] argsCommon = ["-l", coreMathNlib, "-l", coreNlib, "-l", argsNlib, "-O2"];
    var a1 = RunNcs([.. argsCommon, "-o", ncsArgsExe]);
    var a2 = RunNpas([.. argsCommon, "-o", npasArgsExe]);
    Check(a1.Exit == 0 && a2.Exit == 0, $"both drivers link Main(string[] args) program from .nlibs: ncs={a1.Exit}, npas={a2.Exit}");
    if (a1.Exit == 0 && a2.Exit == 0)
    {
        var diff = CompareExecutables(ncsArgsExe, npasArgsExe);
        Check(diff is null, $"Main(string[] args) executables equal byte for byte apart from LinkStamps: {diff}");
        var run1 = RunExe(ncsArgsExe, "alpha", "beta");
        var run2 = RunExe(npasArgsExe, "alpha", "beta");
        Check(run1.Exit == 2 && run1.Output == "alpha,beta\n" && run2 == run1,
            $"Main(string[] args) outputs match: ncs=({run1.Exit}, '{run1.Output}'), npas=({run2.Exit}, '{run2.Output}')");
    }
}

// =========================================================================
// Scenario 4: Direct Driver.Build with Frontend == null (no frontend at all)
// =========================================================================
{
    var directExe = Path.Combine(Directory.CreateDirectory(Path.Combine(work, "direct")).FullName, "App.exe");
    var set = LibrarySet.Read([coreMathNlib, coreNlib, systemNlib, geoNlib, csAppNlib]);
    var built = Driver.Build(new BuildRequest(null, new SourceModule("App", []), directExe) { LibrarySet = set });
    Check(built.Succeeded && File.Exists(directExe), $"Driver.Build with Frontend=null succeeds: {string.Join(" | ", built.Messages)}");
    if (built.Succeeded)
    {
        var run = RunExe(directExe);
        Check(run.Exit == 7 && run.Output == expectedCsOutput, $"Driver.Build(null) output and exit code: exit {run.Exit}, out '{run.Output}'");
    }
}

// =========================================================================
// Scenario 4: Error cases through both ncs and npas
// =========================================================================
var errDir = Directory.CreateDirectory(Path.Combine(work, "errors")).FullName;

// 4a. Zero entry points (libraries only).
{
    string[] cmd = ["-l", coreMathNlib, "-l", coreNlib, "-l", calcNlib, "-o", Path.Combine(errDir, "NoEntry.exe")];
    var r1 = RunNcs(cmd);
    var r2 = RunNpas(cmd);
    Check(r1.Exit == 1 && r1.Output.Contains("NCP1005", StringComparison.Ordinal) && r1.Output.Contains("no entry point", StringComparison.Ordinal),
        $"ncs refuses .nlibs with zero entry points (NCP1005): exit {r1.Exit}, out '{r1.Output.Trim()}'");
    Check(r2.Exit == 1 && r2.Output.Contains("NCP1005", StringComparison.Ordinal) && r2.Output.Contains("no entry point", StringComparison.Ordinal),
        $"npas refuses .nlibs with zero entry points (NCP1005): exit {r2.Exit}, out '{r2.Output.Trim()}'");
}

// 4b. Two entry points (both CSharpApp.nlib and PasApp.nlib).
{
    string[] cmd = ["-l", coreMathNlib, "-l", coreNlib, "-l", systemNlib, "-l", geoNlib, "-l", calcNlib, "-l", csAppNlib, "-l", pasAppNlib, "-o", Path.Combine(errDir, "TwoEntries.exe")];
    var r1 = RunNcs(cmd);
    var r2 = RunNpas(cmd);
    Check(r1.Exit == 1 && r1.Output.Contains("NCP1005", StringComparison.Ordinal) && r1.Output.Contains("more than one library has an entry point", StringComparison.Ordinal),
        $"ncs refuses .nlibs with two entry points (NCP1005): exit {r1.Exit}, out '{r1.Output.Trim()}'");
    Check(r2.Exit == 1 && r2.Output.Contains("NCP1005", StringComparison.Ordinal) && r2.Output.Contains("more than one library has an entry point", StringComparison.Ordinal),
        $"npas refuses .nlibs with two entry points (NCP1005): exit {r2.Exit}, out '{r2.Output.Trim()}'");
}

// 4c. Missing dependency (CSharpApp.nlib without GeoUnit.nlib).
{
    string[] cmd = ["-l", coreMathNlib, "-l", coreNlib, "-l", csAppNlib, "-o", Path.Combine(errDir, "MissingDep.exe")];
    var r1 = RunNcs(cmd);
    var r2 = RunNpas(cmd);
    Check(r1.Exit == 1 && r1.Output.Contains("NCP1009", StringComparison.Ordinal) && r1.Output.Contains("GeoUnit", StringComparison.Ordinal),
        $"ncs refuses .nlib build with missing dependency (NCP1009): exit {r1.Exit}, out '{r1.Output.Trim()}'");
    Check(r2.Exit == 1 && r2.Output.Contains("NCP1009", StringComparison.Ordinal) && r2.Output.Contains("GeoUnit", StringComparison.Ordinal),
        $"npas refuses .nlib build with missing dependency (NCP1009): exit {r2.Exit}, out '{r2.Output.Trim()}'");
}

// 4d. Stale dependency (GeoUnit.nlib rebuilt with changed public declarations).
{
    var staleDir = Directory.CreateDirectory(Path.Combine(work, "stale")).FullName;
    var staleGeoSrc = Path.Combine(staleDir, "GeoUnit.pas");
    File.WriteAllText(staleGeoSrc, """
        unit GeoUnit;
        interface
        function Scale(X, Factor, Extra: Integer): Integer;
        implementation
        function Scale(X, Factor, Extra: Integer): Integer; begin Result := X * Factor + Extra; end;
        end.
        """);
    var staleGeoNlib = Path.Combine(staleDir, "GeoUnit.nlib");
    var staleBuilt = RunNpas(staleGeoSrc, "--rtl", npasRtl, "--emit-nlib", staleGeoNlib);
    Check(staleBuilt.Exit == 0, $"npas builds stale GeoUnit.nlib: exit {staleBuilt.Exit}");
    string[] cmd = ["-l", coreMathNlib, "-l", coreNlib, "-l", systemNlib, "-l", staleGeoNlib, "-l", csAppNlib, "-o", Path.Combine(errDir, "StaleDep.exe")];
    var r1 = RunNcs(cmd);
    var r2 = RunNpas(cmd);
    Check(r1.Exit == 1 && r1.Output.Contains("NCP1009", StringComparison.Ordinal) && r1.Output.Contains("was built against", StringComparison.Ordinal),
        $"ncs refuses .nlib build with stale dependency (NCP1009): exit {r1.Exit}, out '{r1.Output.Trim()}'");
    Check(r2.Exit == 1 && r2.Output.Contains("NCP1009", StringComparison.Ordinal) && r2.Output.Contains("was built against", StringComparison.Ordinal),
        $"npas refuses .nlib build with stale dependency (NCP1009): exit {r2.Exit}, out '{r2.Output.Trim()}'");
}

// 4e. --emit-nlib with no sources (-l only) is rejected as wrong command line (exit 2).
{
    var r1 = RunNcs("-l", geoNlib, "--emit-nlib", Path.Combine(errDir, "NoSrc.nlib"));
    var r2 = RunNpas("-l", geoNlib, "--emit-nlib", Path.Combine(errDir, "NoSrc.nlib"));
    Check(r1.Exit == 2 && r1.Error.Contains("no sources", StringComparison.Ordinal),
        $"ncs rejects --emit-nlib without sources (exit 2): exit {r1.Exit}, err '{r1.Error.Trim()}'");
    Check(r2.Exit == 2 && r2.Error.Contains("no sources", StringComparison.Ordinal),
        $"npas rejects --emit-nlib without sources (exit 2): exit {r2.Exit}, err '{r2.Error.Trim()}'");
}

// =========================================================================
// Scenario 5: ncp — One Command for Mixed Sources (TO-DO answer (c))
// =========================================================================
var ncpWork = Directory.CreateDirectory(Path.Combine(work, "ncp")).FullName;

// 5a. Mixed C# program + Pascal unit: one ncp command vs two commands (npas --emit-nlib + ncs -l) at -O0 and -O2.
foreach (var opt in new[] { "-O0", "-O2" })
{
    var twoDir = Directory.CreateDirectory(Path.Combine(ncpWork, "cs-two" + opt)).FullName;
    var oneDir = Directory.CreateDirectory(Path.Combine(ncpWork, "cs-one" + opt)).FullName;
    var twoExe = Path.Combine(twoDir, "App.exe");
    var oneExe = Path.Combine(oneDir, "App.exe");
    var twoHnir = Path.Combine(twoDir, "App.hnir");
    var oneHnir = Path.Combine(oneDir, "App.hnir");

    var rTwo = RunNcs(csAppSrc, "-l", geoNlib, "--library-path", "NativePascal=" + npasRtl, "--core", coreNlib, opt, "--emit-hnir", twoHnir, "-o", twoExe);
    var rOne = RunNcp(csAppSrc, geoSrc, "--rtl", npasRtl, "--core", coreNlib, opt, "--emit-hnir", oneHnir, "-o", oneExe);
    Check(rTwo.Exit == 0 && File.Exists(twoExe), $"two-command C# + Pascal unit ({opt}): exit {rTwo.Exit}: {rTwo.Output.Trim()} {rTwo.Error.Trim()}");
    Check(rOne.Exit == 0 && File.Exists(oneExe), $"ncp one-command C# + Pascal unit ({opt}): exit {rOne.Exit}: {rOne.Output.Trim()} {rOne.Error.Trim()}");
    if (rTwo.Exit == 0 && rOne.Exit == 0)
    {
        var hnirDiff = CompareFiles(twoHnir, oneHnir);
        Check(hnirDiff is null, $"ncp C# + Pascal unit ({opt}) HNIR equals two-command byte for byte: {hnirDiff}");
        var specDiff = CompareFiles(Path.ChangeExtension(twoHnir, ".specialized.hnir"), Path.ChangeExtension(oneHnir, ".specialized.hnir"));
        Check(specDiff is null, $"ncp C# + Pascal unit ({opt}) specialized HNIR equals two-command byte for byte: {specDiff}");
        var exeDiff = CompareExecutables(twoExe, oneExe);
        Check(exeDiff is null, $"ncp C# + Pascal unit ({opt}) executable equals two-command byte for byte apart from LinkStamps: {exeDiff}");
        var run = RunExe(oneExe);
        Check(run.Exit == 7 && run.Output == expectedCsOutput, $"ncp C# + Pascal unit ({opt}) output and exit code: exit {run.Exit}, out '{run.Output}'");
        var pdb = Path.ChangeExtension(oneExe, ".pdb");
        Check(File.Exists(pdb) == (opt == "-O0"), $"ncp C# + Pascal unit ({opt}) default PDB presence: {File.Exists(pdb)}");
    }
}

// 5b. Reversed order (unit before C# program), default output name, and multi-unit Pascal dependency ordering.
{
    var multiDir = Directory.CreateDirectory(Path.Combine(ncpWork, "cs-multi-pas")).FullName;
    var baseUnit = Path.Combine(multiDir, "BaseUnit.pas");
    var topUnit = Path.Combine(multiDir, "TopUnit.pas");
    var csMain = Path.Combine(multiDir, "MultiMain.cs");
    File.WriteAllText(baseUnit, """
        unit BaseUnit;
        interface
        function BaseVal: Integer;
        implementation
        function BaseVal: Integer;
        begin
          Result := 11;
        end;
        end.
        """);
    File.WriteAllText(topUnit, """
        unit TopUnit;
        interface
        uses BaseUnit;
        function Combined(X: Integer): Integer;
        implementation
        function Combined(X: Integer): Integer;
        begin
          Result := BaseVal + X;
        end;
        end.
        """);
    File.WriteAllText(csMain, """
        using System;
        using TopUnit;
        static class Program
        {
            static int Main()
            {
                Console.WriteLine("combined=" + Unit.Combined(31));
                return 0;
            }
        }
        """);
    // Pass TopUnit before BaseUnit and both before MultiMain.cs, omitting -o (must produce MultiMain.exe).
    var built = RunNcp(topUnit, baseUnit, csMain, "--rtl", npasRtl, "--core", coreNlib, "-O2");
    var defaultExe = Path.Combine(multiDir, "MultiMain.exe");
    Check(built.Exit == 0 && File.Exists(defaultExe),
        $"ncp orders dependent Pascal units and uses C# target for default output: exit {built.Exit}: {built.Output.Trim()} {built.Error.Trim()}");
    if (built.Exit == 0 && File.Exists(defaultExe))
    {
        var run = RunExe(defaultExe);
        Check(run.Exit == 0 && run.Output == "combined=42\n", $"ncp multi-unit C# program output: exit {run.Exit}, out '{run.Output}'");
    }
}

// 5c. Mixed Pascal program + C# library + positional GeoUnit.nlib: one ncp command vs two commands at -O0 and -O2.
foreach (var opt in new[] { "-O0", "-O2" })
{
    var twoDir = Directory.CreateDirectory(Path.Combine(ncpWork, "pas-two" + opt)).FullName;
    var oneDir = Directory.CreateDirectory(Path.Combine(ncpWork, "pas-one" + opt)).FullName;
    var twoExe = Path.Combine(twoDir, "PasApp.exe");
    var oneExe = Path.Combine(oneDir, "PasApp.exe");
    var twoHnir = Path.Combine(twoDir, "PasApp.hnir");
    var oneHnir = Path.Combine(oneDir, "PasApp.hnir");

    var rTwo = RunNpas(pasAppSrc, "-l", geoNlib, "-l", calcNlib, "--rtl", npasRtl, "--library-path", coreDir, opt, "--emit-hnir", twoHnir, "-o", twoExe);
    var rOne = RunNcp(pasAppSrc, calcSrc, geoNlib, "--rtl", npasRtl, "--core", coreNlib, opt, "--emit-hnir", oneHnir, "-o", oneExe);
    Check(rTwo.Exit == 0 && File.Exists(twoExe), $"two-command Pascal + C# library ({opt}): exit {rTwo.Exit}: {rTwo.Output.Trim()} {rTwo.Error.Trim()}");
    Check(rOne.Exit == 0 && File.Exists(oneExe), $"ncp one-command Pascal + C# library + positional .nlib ({opt}): exit {rOne.Exit}: {rOne.Output.Trim()} {rOne.Error.Trim()}");
    if (rTwo.Exit == 0 && rOne.Exit == 0)
    {
        var hnirDiff = CompareFiles(twoHnir, oneHnir);
        Check(hnirDiff is null, $"ncp Pascal + C# library ({opt}) HNIR equals two-command byte for byte: {hnirDiff}");
        var specDiff = CompareFiles(Path.ChangeExtension(twoHnir, ".specialized.hnir"), Path.ChangeExtension(oneHnir, ".specialized.hnir"));
        Check(specDiff is null, $"ncp Pascal + C# library ({opt}) specialized HNIR equals two-command byte for byte: {specDiff}");
        var exeDiff = CompareExecutables(twoExe, oneExe);
        Check(exeDiff is null, $"ncp Pascal + C# library ({opt}) executable equals two-command byte for byte apart from LinkStamps: {exeDiff}");
        var run = RunExe(oneExe);
        Check(run.Exit == 9 && run.Output == expectedPasOutput, $"ncp Pascal + C# library ({opt}) output and exit code: exit {run.Exit}, out '{run.Output}'");
    }
}

// 5d. All-sources Pascal program + Pascal unit + C# library in reversed order, default output name.
{
    var allDir = Directory.CreateDirectory(Path.Combine(ncpWork, "pas-all-src")).FullName;
    var localPas = Path.Combine(allDir, "PasAll.dpr");
    File.Copy(pasAppSrc, localPas, overwrite: true);
    var built = RunNcp(calcSrc, geoSrc, localPas, "--rtl", npasRtl, "--core", coreNlib, "-O2", "-g");
    var defaultExe = Path.Combine(allDir, "PasAll.exe");
    var pdb = Path.ChangeExtension(defaultExe, ".pdb");
    Check(built.Exit == 0 && File.Exists(defaultExe) && File.Exists(pdb),
        $"ncp builds all-sources CalcLib.cs + GeoUnit.pas + PasAll.dpr with default output and -g PDB: exit {built.Exit}: {built.Output.Trim()} {built.Error.Trim()}");
    if (built.Exit == 0 && File.Exists(defaultExe))
    {
        var run = RunExe(defaultExe);
        Check(run.Exit == 9 && run.Output == expectedPasOutput, $"ncp all-sources Pascal + C# output: exit {run.Exit}, out '{run.Output}'");
    }
}

// 5e. Single-language C#, single-language Pascal, --emit-nlib, positional .nlib-only linking, --show-nlib, --help.
{
    var csSingleNcs = Path.Combine(Directory.CreateDirectory(Path.Combine(ncpWork, "single-cs-ncs")).FullName, "Single.exe");
    var csSingleNcp = Path.Combine(Directory.CreateDirectory(Path.Combine(ncpWork, "single-cs-ncp")).FullName, "Single.exe");
    var soloCs = Path.Combine(srcDir, "SoloCs.cs");
    File.WriteAllText(soloCs, """
        static class Program { static int Main() { System.Console.WriteLine("solo-cs"); return 3; } }
        """);
    var s1 = RunNcs(soloCs, "--core", coreNlib, "-O2", "-o", csSingleNcs);
    var s2 = RunNcp(soloCs, "--core", coreNlib, "-O2", "-o", csSingleNcp);
    Check(s1.Exit == 0 && s2.Exit == 0 && CompareExecutables(csSingleNcs, csSingleNcp) is null,
        $"ncp single-language C# matches ncs byte for byte: ncs={s1.Exit}, ncp={s2.Exit}");

    var pasSoloSrc = Path.Combine(srcDir, "SoloPas.dpr");
    File.WriteAllText(pasSoloSrc, """
        program SoloPas;
        begin
          WriteLn('solo-pas');
          ExitCode := 4;
        end.
        """);
    var pasSingleNpas = Path.Combine(Directory.CreateDirectory(Path.Combine(ncpWork, "single-pas-npas")).FullName, "SoloPas.exe");
    var pasSingleNcp = Path.Combine(Directory.CreateDirectory(Path.Combine(ncpWork, "single-pas-ncp")).FullName, "SoloPas.exe");
    var p1 = RunNpas(pasSoloSrc, "--rtl", npasRtl, "-O2", "-o", pasSingleNpas);
    var p2 = RunNcp(pasSoloSrc, "--rtl", npasRtl, "-O2", "-o", pasSingleNcp);
    Check(p1.Exit == 0 && p2.Exit == 0 && CompareExecutables(pasSingleNpas, pasSingleNcp) is null,
        $"ncp single-language Pascal matches npas byte for byte: npas={p1.Exit}, ncp={p2.Exit}");

    // Single-language --emit-nlib for both languages via ncp.
    var emittedCsNlib = Path.Combine(ncpWork, "EmittedCalc.nlib");
    var emittedPasNlib = Path.Combine(ncpWork, "EmittedGeo.nlib");
    var ec = RunNcp(calcSrc, "--core", coreNlib, "--emit-nlib", emittedCsNlib);
    var ep = RunNcp(geoSrc, "--rtl", npasRtl, "--emit-nlib", emittedPasNlib);
    Check(ec.Exit == 0 && File.Exists(emittedCsNlib), $"ncp --emit-nlib builds C# .nlib: exit {ec.Exit}: {ec.Output.Trim()}");
    Check(ep.Exit == 0 && File.Exists(emittedPasNlib), $"ncp --emit-nlib builds Pascal .nlib: exit {ep.Exit}: {ep.Output.Trim()}");

    // Positional .nlib-only linking via ncp matches ncs/npas byte for byte.
    var posDir = Directory.CreateDirectory(Path.Combine(ncpWork, "pos-nlib-ncp")).FullName;
    var refDir = Directory.CreateDirectory(Path.Combine(ncpWork, "pos-nlib-ncs")).FullName;
    var posExe = Path.Combine(posDir, "App.exe");
    var refExe = Path.Combine(refDir, "App.exe");
    var ln1 = RunNcp(coreMathNlib, coreNlib, systemNlib, geoNlib, csAppNlib, "-O2", "-o", posExe);
    var ln2 = RunNcs("-l", coreMathNlib, "-l", coreNlib, "-l", systemNlib, "-l", geoNlib, "-l", csAppNlib, "-O2", "-o", refExe);
    Check(ln1.Exit == 0 && ln2.Exit == 0 && CompareExecutables(posExe, refExe) is null,
        $"ncp positional .nlib-only link matches ncs byte for byte: ncp={ln1.Exit} ({ln1.Output.Trim()}), ncs={ln2.Exit}");

    // --help and --show-nlib via ncp.
    var help = RunNcp("--help");
    Check(help.Exit == 0 && help.Output.Contains("ncp:", StringComparison.Ordinal)
        && help.Output.Contains("Native C# options:", StringComparison.Ordinal)
        && help.Output.Contains("Native Pascal options:", StringComparison.Ordinal)
        && help.Output.Contains("--unit-path", StringComparison.Ordinal)
        && help.Output.Contains("--nullable", StringComparison.Ordinal),
        $"ncp --help lists platform, C# and Pascal options: exit {help.Exit}");
    var showCs = RunNcp("--show-nlib", csAppNlib);
    var showPas = RunNcp("--show-nlib", geoNlib);
    Check(showCs.Exit == 0 && showCs.Output.Contains("a program", StringComparison.Ordinal) && showCs.Output.Contains("native-csharp", StringComparison.Ordinal),
        $"ncp --show-nlib shows C# program .nlib: exit {showCs.Exit}");
    Check(showPas.Exit == 0 && showPas.Output.Contains("native-pascal", StringComparison.Ordinal) && showPas.Output.Contains("unit GeoUnit", StringComparison.Ordinal),
        $"ncp --show-nlib shows Pascal unit .nlib: exit {showPas.Exit}");
}

// 5f. ncp error cases: unknown extension, two entry points across languages, two Pascal programs, --emit-nlib/--target library on mixed sources, no inputs.
{
    var badExt = Path.Combine(errDir, "notes.txt");
    File.WriteAllText(badExt, "hello");
    var rExt = RunNcp(badExt, "-o", Path.Combine(errDir, "BadExt.exe"));
    Check(rExt.Exit == 1 && rExt.Output.Contains("NCP1011", StringComparison.Ordinal) && rExt.Output.Contains(".txt", StringComparison.Ordinal),
        $"ncp refuses unknown extension with NCP1011: exit {rExt.Exit}, out '{rExt.Output.Trim()}'");

    var rTwoEntry = RunNcp(pasAppSrc, csAppSrc, geoNlib, "--rtl", npasRtl, "--core", coreNlib, "-o", Path.Combine(errDir, "BothMain.exe"));
    Check(rTwoEntry.Exit == 1 && rTwoEntry.Output.Contains("NCP1005", StringComparison.Ordinal) && rTwoEntry.Output.Contains("more than one entry point", StringComparison.Ordinal),
        $"ncp refuses mixed Pascal program + C# program with NCP1005: exit {rTwoEntry.Exit}, out '{rTwoEntry.Output.Trim()}'");

    var pasApp2 = Path.Combine(errDir, "PasApp2.dpr");
    File.WriteAllText(pasApp2, "program PasApp2; begin end.");
    var rTwoPas = RunNcp(pasAppSrc, pasApp2, "--rtl", npasRtl, "-o", Path.Combine(errDir, "TwoPas.exe"));
    Check(rTwoPas.Exit == 1 && rTwoPas.Output.Contains("NCP1005", StringComparison.Ordinal) && rTwoPas.Output.Contains("more than one Pascal program", StringComparison.Ordinal),
        $"ncp refuses two Pascal program sources with NCP1005: exit {rTwoPas.Exit}, out '{rTwoPas.Output.Trim()}'");

    var rMixNlib = RunNcp(csAppSrc, geoSrc, "--emit-nlib", Path.Combine(errDir, "Mixed.nlib"));
    Check(rMixNlib.Exit == 1 && rMixNlib.Output.Contains("NCP1011", StringComparison.Ordinal) && rMixNlib.Output.Contains("--emit-nlib", StringComparison.Ordinal),
        $"ncp refuses --emit-nlib on mixed sources with NCP1011: exit {rMixNlib.Exit}, out '{rMixNlib.Output.Trim()}'");

    var rMixLib = RunNcp(csAppSrc, geoSrc, "--target", "library", "-o", Path.Combine(errDir, "Mixed.dll"));
    Check(rMixLib.Exit == 1 && rMixLib.Output.Contains("NCP1011", StringComparison.Ordinal) && rMixLib.Output.Contains("--target library", StringComparison.Ordinal),
        $"ncp refuses --target library on mixed sources with NCP1011: exit {rMixLib.Exit}, out '{rMixLib.Output.Trim()}'");

    var rEmpty = RunNcp();
    Check(rEmpty.Exit == 2 && rEmpty.Error.Contains("ncp: no sources", StringComparison.Ordinal),
        $"ncp with no arguments returns exit 2: exit {rEmpty.Exit}, err '{rEmpty.Error.Trim()}'");
}

// ---------------------------------------------------------------------------
// 6. Driver Slice 9: npas --target library and --shared-core CLI behavior & refusals
// ---------------------------------------------------------------------------
{
    var s9Dir = Path.Combine(work, "slice9");
    var s9Core = Path.Combine(s9Dir, "core");
    var s9Lib = Path.Combine(s9Dir, "lib");
    var s9App = Path.Combine(s9Dir, "app");
    var s9Empty = Path.Combine(s9Dir, "empty");
    Directory.CreateDirectory(s9Core);
    Directory.CreateDirectory(s9Lib);
    Directory.CreateDirectory(s9App);
    Directory.CreateDirectory(s9Empty);

    var coreDll = Path.Combine(s9Core, "NativeCore.dll");
    var emitCoreDll = RunNcs("--emit-core-dll", coreDll);
    Check(emitCoreDll.Exit == 0 && File.Exists(coreDll) && File.Exists(Path.ChangeExtension(coreDll, ".nlib"))
        && File.Exists(Path.ChangeExtension(coreDll, ".exports")) && File.Exists(Path.ChangeExtension(coreDll, ".lib")),
        $"ncs --emit-core-dll builds NativeCore.dll for Driver Slice 9 checks: exit {emitCoreDll.Exit} {emitCoreDll.Output.Trim()}");

    var unitSrc = Path.Combine(s9Lib, "CalcUnit.pas");
    File.WriteAllText(unitSrc, """
        unit CalcUnit;
        interface
        function AddOne(X: Integer): Integer;
        implementation
        function AddOne(X: Integer): Integer;
        begin
          Result := X + 1;
        end;
        end.
        """);
    var progSrc = Path.Combine(s9App, "UseCalc.dpr");
    File.WriteAllText(progSrc, """
        program UseCalc;
        uses CalcUnit;
        begin
          WriteLn(AddOne(41));
        end.
        """);
    var dllSrc = Path.Combine(s9Dir, "NativeLib.dpr");
    File.WriteAllText(dllSrc, """
        library NativeLib;
        function Ping: Integer; stdcall; begin Result := 7; end;
        exports Ping;
        begin
        end.
        """);

    // 6a. npas --target library --shared-core builds .dll, .nlib (with Image & LayoutHash), .lib, and .exports.
    var s9CalcDll = Path.Combine(s9Lib, "CalcUnit.dll");
    var s9CalcNlib = Path.ChangeExtension(s9CalcDll, ".nlib");
    var s9CalcLib = Path.ChangeExtension(s9CalcDll, ".lib");
    var s9CalcExports = Path.ChangeExtension(s9CalcDll, ".exports");
    var buildLib = RunNpas(unitSrc, "--rtl", npasRtl, "--target", "library", "--shared-core", s9Core, "-o", s9CalcDll);
    Check(buildLib.Exit == 0 && File.Exists(s9CalcDll) && File.Exists(s9CalcNlib) && File.Exists(s9CalcLib) && File.Exists(s9CalcExports),
        $"npas --target library --shared-core produces .dll/.nlib/.lib/.exports: exit {buildLib.Exit} {buildLib.Output.Trim()}");
    if (File.Exists(s9CalcNlib) && File.Exists(s9CalcExports))
    {
        using var r = NlibReader.Open(s9CalcNlib);
        var expFirst = File.ReadLines(s9CalcExports).FirstOrDefault() ?? "";
        Check(r.Manifest.Image == "CalcUnit.dll" && r.Manifest.LayoutHash.Length == 64
            && expFirst == $"# abi {r.Manifest.AbiVersion} layout {r.Manifest.LayoutHash}",
            $"Pascal library .nlib records Image/LayoutHash matching .exports header: image='{r.Manifest.Image}', first='{expFirst}'");
    }

    // 6b. npas --shared-core builds and runs a Pascal executable importing the Pascal library DLL and NativeCore.dll.
    var useCalcExe = Path.Combine(s9App, "UseCalc.exe");
    var buildApp = RunNpas(progSrc, "--rtl", npasRtl, "--shared-core", s9Core, "-l", s9CalcNlib, "-o", useCalcExe);
    (int Exit, string Output) runApp = buildApp.Exit == 0 ? RunExe(useCalcExe) : (-1, "");
    Check(buildApp.Exit == 0 && runApp == (0, "42\n")
        && File.Exists(Path.Combine(s9App, "NativeCore.dll")) && File.Exists(Path.Combine(s9App, "CalcUnit.dll")),
        $"npas --shared-core links and runs against Pascal library DLL (copies DLLs beside exe): build={buildApp.Exit} ({buildApp.Output.Trim()}), run={runApp.Exit} '{runApp.Output.Trim()}'");

    // 6c. Target & --shared-core CLI refusals.
    var rLibOnProg = RunNpas(progSrc, "--rtl", npasRtl, "--target", "library", "--shared-core", s9Core, "-o", Path.Combine(s9Dir, "BadProg.dll"));
    Check(rLibOnProg.Exit == 2 && rLibOnProg.Error.Contains("--target library does not agree with the sources", StringComparison.Ordinal),
        $"npas refuses --target library on a program with exit 2: exit {rLibOnProg.Exit}, err '{rLibOnProg.Error.Trim()}'");

    var rExeOnUnit = RunNpas(unitSrc, "--rtl", npasRtl, "--target", "exe", "-o", Path.Combine(s9Dir, "BadUnit.exe"));
    Check(rExeOnUnit.Exit == 2 && rExeOnUnit.Error.Contains("--target exe does not agree with the sources", StringComparison.Ordinal),
        $"npas refuses --target exe on a unit with exit 2: exit {rExeOnUnit.Exit}, err '{rExeOnUnit.Error.Trim()}'");

    var rDllShared = RunNpas(dllSrc, "--rtl", npasRtl, "--target", "dll", "--shared-core", s9Core, "-o", Path.Combine(s9Dir, "BadDll.dll"));
    Check(rDllShared.Exit == 2 && rDllShared.Error.Contains("--shared-core", StringComparison.Ordinal),
        $"npas refuses --target dll with --shared-core (exit 2): exit {rDllShared.Exit}, err '{rDllShared.Error.Trim()}'");

    var rMissingCore = RunNpas(progSrc, "--rtl", npasRtl, "--shared-core", s9Empty, "-o", Path.Combine(s9Dir, "MissingCore.exe"));
    Check(rMissingCore.Exit == 1 && rMissingCore.Output.Contains("is missing 'NativeCore.dll'", StringComparison.Ordinal),
        $"npas refuses --shared-core pointing to folder missing NativeCore.dll: exit {rMissingCore.Exit}, out '{rMissingCore.Output.Trim()}'");

    var savedCoreCache = Environment.GetEnvironmentVariable("NATIVE_COMPILER_CORE_CACHE");
    Environment.SetEnvironmentVariable("NATIVE_COMPILER_CORE_CACHE", "off");
    try
    {
        var rNoCore = RunNpas(unitSrc, "--rtl", npasRtl, "--target", "library", "-o", Path.Combine(s9Dir, "NoCore.dll"));
        Check(rNoCore.Exit == 1 && rNoCore.Output.Contains("NCP1008", StringComparison.Ordinal),
            $"npas refuses --target library without --shared-core when cache is off (NCP1008): exit {rNoCore.Exit}, out '{rNoCore.Output.Trim()}'");
    }
    finally
    {
        Environment.SetEnvironmentVariable("NATIVE_COMPILER_CORE_CACHE", savedCoreCache);
    }
}

// ---------------------------------------------------------------------------
// 7. --version across ncs, npas, and ncp
// ---------------------------------------------------------------------------
{
    var ncsVer = RunNcs("--version");
    var npasVer = RunNpas("--version");
    var ncpVer = RunNcp("--version");
    Check(ncsVer.Exit == 0 && ncsVer.Output.Trim() == Tool.Version("ncs", "Native C# Compiler") && ncsVer.Error.Length == 0,
        $"ncs --version prints version and exits 0: exit {ncsVer.Exit}, out '{ncsVer.Output.Trim()}'");
    Check(npasVer.Exit == 0 && npasVer.Output.Trim() == Tool.Version("npas", "Native Pascal Compiler") && npasVer.Error.Length == 0,
        $"npas --version prints version and exits 0: exit {npasVer.Exit}, out '{npasVer.Output.Trim()}'");
    Check(ncpVer.Exit == 0 && ncpVer.Output.Trim() == Tool.Version("ncp", "Native Compiler Platform") && ncpVer.Error.Length == 0,
        $"ncp --version prints version and exits 0: exit {ncpVer.Exit}, out '{ncpVer.Output.Trim()}'");
    var ncsVerLines = ncsVer.Output.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
    Check(ncsVerLines.Length == 2
        && System.Text.RegularExpressions.Regex.IsMatch(ncsVerLines[0], $@"^ncs {System.Text.RegularExpressions.Regex.Escape(Tool.PlatformVersion)} \(\d{{4}}\.\d{{1,2}}\.\d{{1,2}}\.\d{{1,4}}-[0-9a-f]{{7}}\) Native C# Compiler$")
        && ncsVerLines[1].StartsWith("(Native Compiler Platform: HNIR format ", StringComparison.Ordinal)
        && ncsVerLines[1].EndsWith(')'),
        $"--version prints two lines with Optimax build number, compiler name, and platform details: '{string.Join(" | ", ncsVerLines)}'");
    Check(Tool.FormatBuildStamp(new DateTime(2026, 1, 2, 1, 34, 0)) == "2026.1.2.134"
        && Tool.FormatBuildStamp(new DateTime(2027, 1, 5, 0, 7, 0)) == "2027.1.5.7",
        "FormatBuildStamp omits leading zeros on month, day, and hour/minute");
    var ncsShort = RunNcs("--version", "--bogus");
    var npasShort = RunNpas("--version", "--bogus");
    var ncpShort = RunNcp("--version", "--bogus");
    Check(ncsShort.Exit == 0 && ncsShort.Output.Trim() == Tool.Version("ncs", "Native C# Compiler")
        && npasShort.Exit == 0 && npasShort.Output.Trim() == Tool.Version("npas", "Native Pascal Compiler")
        && ncpShort.Exit == 0 && ncpShort.Output.Trim() == Tool.Version("ncp", "Native Compiler Platform"),
        $"--version ends the command line where it appears on ncs, npas, and ncp");
    var ncsHelp = RunNcs("--help");
    var npasHelp = RunNpas("--help");
    var ncpHelp = RunNcp("--help");
    Check(ncsHelp.Output.Contains("--version", StringComparison.Ordinal)
        && npasHelp.Output.Contains("--version", StringComparison.Ordinal)
        && ncpHelp.Output.Contains("--version", StringComparison.Ordinal),
        "--help documents --version on ncs, npas, and ncp");
    static string? TooLong(string text) => text.Replace("\r\n", "\n").Split('\n').FirstOrDefault(l => l.Length > 120);
    Check(TooLong(ncsHelp.Output) is null && TooLong(npasHelp.Output) is null && TooLong(ncpHelp.Output) is null,
        $"every --help line fits in 120 columns (ncs: '{TooLong(ncsHelp.Output)}', npas: '{TooLong(npasHelp.Output)}', ncp: '{TooLong(ncpHelp.Output)}')");

    // Compiling prints the same identification banner as --version (once per invocation across ncs, npas, and ncp).
    var bannerDir = Directory.CreateDirectory(Path.Combine(work, "banner-check")).FullName;
    var csBannerSrc = Path.Combine(bannerDir, "Hello.cs");
    File.WriteAllText(csBannerSrc, "class P { static int Main() => 0; }");
    var pasBannerSrc = Path.Combine(bannerDir, "Hello.dpr");
    File.WriteAllText(pasBannerSrc, "program Hello; begin end.");

    var ncsBuild = RunNcs(csBannerSrc, "--core", coreNlib, "-O0", "-o", Path.Combine(bannerDir, "HelloCs.exe"));
    Check(ncsBuild.Exit == 0 && ncsBuild.Output.StartsWith(Tool.Version("ncs", "Native C# Compiler"), StringComparison.Ordinal),
        $"ncs prints --version banner when compiling: exit {ncsBuild.Exit}, out '{ncsBuild.Output.Trim()}'");
    var npasBuild = RunNpas(pasBannerSrc, "--rtl", npasRtl, "-O0", "-o", Path.Combine(bannerDir, "HelloPas.exe"));
    Check(npasBuild.Exit == 0 && npasBuild.Output.StartsWith(Tool.Version("npas", "Native Pascal Compiler"), StringComparison.Ordinal),
        $"npas prints --version banner when compiling: exit {npasBuild.Exit}, out '{npasBuild.Output.Trim()}'");
    var ncpSingle = RunNcp(csBannerSrc, "--core", coreNlib, "-O0", "-o", Path.Combine(bannerDir, "HelloNcp.exe"));
    Check(ncpSingle.Exit == 0 && ncpSingle.Output.StartsWith(Tool.Version("ncp", "Native Compiler Platform"), StringComparison.Ordinal),
        $"ncp prints --version banner on single-language compile: exit {ncpSingle.Exit}, out '{ncpSingle.Output.Trim()}'");
    var ncpMix = RunNcp(csAppSrc, geoSrc, "--rtl", npasRtl, "--core", coreNlib, "-O0", "-o", Path.Combine(bannerDir, "HelloMix.exe"));
    var ncpBanner = Tool.Version("ncp", "Native Compiler Platform");
    int firstBanner = ncpMix.Output.IndexOf(ncpBanner, StringComparison.Ordinal);
    int secondBanner = firstBanner >= 0 ? ncpMix.Output.IndexOf(ncpBanner, firstBanner + ncpBanner.Length, StringComparison.Ordinal) : -1;
    Check(ncpMix.Exit == 0 && firstBanner == 0 && secondBanner < 0,
        $"ncp prints --version banner exactly once on mixed-source compile: exit {ncpMix.Exit}, out '{ncpMix.Output.Trim()}'");
}

// ---------------------------------------------------------------------------
// 8. macOS Part 2: target selection CLI, AArch64/SysV AMD64 cross-compilation, and ld64.lld Mach-O linking
// ---------------------------------------------------------------------------
{
    var macDir = Directory.CreateDirectory(Path.Combine(work, "macos-part2")).FullName;
    var sdkDir = Path.Combine(macDir, "MacOSX.sdk");
    Directory.CreateDirectory(Path.Combine(sdkDir, "usr", "lib"));
    File.WriteAllText(Path.Combine(sdkDir, "SDKSettings.json"),
        "{\"Version\":\"15.2\",\"SupportedTargets\":{\"macosx\":{\"ValidArchs\":[\"arm64\",\"x86_64\"]}}}");
    File.WriteAllText(Path.Combine(sdkDir, "usr", "lib", "libSystem.tbd"),
        """
        --- !tapi-tbd
        tbd-version: 4
        targets: [ x86_64-macos, arm64-macos ]
        install-name: '/usr/lib/libSystem.B.dylib'
        exports:
          - targets: [ x86_64-macos, arm64-macos ]
            symbols: [ _write, _abort, _exit, __exit, _malloc, _calloc, _free, _realloc, _getenv, _mmap, _mprotect, _munmap, _nanosleep, _clock_gettime, _time, _localtime_r, _gmtime_r, _mktime, _timegm, _sysconf, _pthread_self, _pthread_exit, _pthread_threadid_np, _pthread_get_stackaddr_np, _pthread_get_stacksize_np, _pthread_key_create, _pthread_setspecific, _pthread_attr_init, _pthread_attr_destroy, _pthread_attr_setstacksize, _pthread_create, _pthread_join, _pthread_detach, _sched_yield, _os_unfair_lock_lock, _os_unfair_lock_unlock, _os_unfair_lock_trylock, _mach_task_self_, _task_info, __NSGetExecutablePath, _sigaction, _sigaltstack, _backtrace, _dladdr, _raise, ___cxa_atexit, __Unwind_RaiseException, __Unwind_Resume, __Unwind_GetLanguageSpecificData, __Unwind_GetRegionStart, __Unwind_GetIP, __Unwind_GetCFA, __Unwind_SetGR, __Unwind_SetIP, _bzero, ___bzero, _memcpy, _memmove, _memset, _memset_pattern16, __tlv_bootstrap, _dyld_stub_binder, ___chkstk_darwin, ___error, _strerror_r, _open, _close, _read, _pread, _pwrite, _lseek, _ftruncate, _fsync, _fcntl, _flock, _isatty, _ioctl, _tcgetattr, _tcsetattr, _stat, _lstat, _fstat, _opendir, _readdir, _statfs, _getfsstat, '_stat$INODE64', '_lstat$INODE64', '_fstat$INODE64', '_opendir$INODE64', '_readdir$INODE64', '_statfs$INODE64', '_getfsstat$INODE64', _closedir, _unlink, _rename, _mkdir, _rmdir, _chmod, _fchmod, _chflags, _utimes, _futimes, _symlink, _readlink, _realpath, _access, _msync, _kqueue, _kevent, _poll, _arc4random_buf, _CCKeyDerivationPBKDF, _getpid, _getuid, _geteuid, _gethostname, _uname, _setenv, _unsetenv, __NSGetEnviron, __NSGetArgc, __NSGetArgv, _getcwd, _chdir, _dlopen, _dlsym, _dlclose, _pthread_mutex_init, _pthread_mutex_destroy, _pthread_mutex_lock, _pthread_mutex_trylock, _pthread_mutex_unlock, _pthread_cond_init, _pthread_cond_destroy, _pthread_cond_wait, _pthread_cond_timedwait, _pthread_cond_signal, _pthread_cond_broadcast, _pipe, _posix_spawn_file_actions_init, _posix_spawn_file_actions_destroy, _posix_spawn_file_actions_adddup2, _posix_spawn_file_actions_addclose, _posix_spawn_file_actions_addchdir_np, _posix_spawnp, _waitpid, _kill, _socket, _bind, _listen, _accept, _connect, _send, _recv, _shutdown, _setsockopt, _getsockopt, _getsockname, _getpeername, _getaddrinfo, _freeaddrinfo, _inet_pton, _inet_ntop ]
        ...
        """);
    File.WriteAllText(Path.Combine(sdkDir, "usr", "lib", "libicucore.tbd"),
        """
        --- !tapi-tbd
        tbd-version: 4
        targets: [ x86_64-macos, arm64-macos ]
        install-name: '/usr/lib/libicucore.A.dylib'
        exports:
          - targets: [ x86_64-macos, arm64-macos ]
            symbols: [ _uloc_getName, _uloc_canonicalize, _uloc_getLanguage, _uloc_getCountry, _uloc_getParent, _uloc_getISO3Language, _uloc_getISO3Country, _uloc_getDisplayName, _uloc_getDisplayLanguage, _uloc_getDisplayCountry, _uloc_countAvailable, _uloc_getAvailable, _uloc_getCharacterOrientation, _uloc_setKeywordValue, _unum_open, _unum_getSymbol, _unum_getAttribute, _unum_toPattern, _unum_close, _udat_open, _udat_toPattern, _udat_getSymbols, _udat_countSymbols, _udat_setCalendar, _udat_close, _udatpg_open, _udatpg_getBestPattern, _udatpg_close, _ucal_open, _ucal_getAttribute, _ucal_close, _ucal_set, _ucal_get, _ucal_add, _ucal_getKeywordValuesForLocale, _ucal_getWindowsTimeZoneID, _ucal_getTimeZoneIDForWindowsID, _uenum_count, _uenum_next, _uenum_close, _uldn_open, _uldn_keyValueDisplayName, _uldn_close, _ures_open, _ures_getByKey, _ures_getSize, _ures_getStringByIndex, _ures_close, _ucol_open, _ucol_openRules, _ucol_strcoll, _ucol_setAttribute, _ucol_setMaxVariable, _ucol_getSortKey, _ucol_getRules, _ucol_getStrength, _ucol_openElements, _ucol_next, _ucol_previous, _ucol_getOffset, _ucol_closeElements, _ucol_getVersion, _usearch_openFromCollator, _usearch_setText, _usearch_setPattern, _usearch_first, _usearch_last, _usearch_getMatchedLength, _usearch_close, _uidna_openUTS46, _uidna_close, _uidna_nameToASCII, _uidna_nameToUnicode, _unorm2_getNFCInstance, _unorm2_getNFDInstance, _unorm2_getNFKCInstance, _unorm2_getNFKDInstance, _unorm2_isNormalized, _unorm2_normalize ]
        ...
        """);
    Directory.CreateDirectory(Path.Combine(sdkDir, "System", "Library", "Frameworks", "CoreFoundation.framework"));
    File.WriteAllText(Path.Combine(sdkDir, "System", "Library", "Frameworks", "CoreFoundation.framework", "CoreFoundation.tbd"),
        """
        --- !tapi-tbd
        tbd-version: 4
        targets: [ x86_64-macos, arm64-macos ]
        install-name: '/System/Library/Frameworks/CoreFoundation.framework/Versions/A/CoreFoundation'
        exports:
          - targets: [ x86_64-macos, arm64-macos ]
            symbols: [ _CFDataCreate, _CFStringCreateWithCString, _CFArrayCreate, _CFRelease ]
        ...
        """);
    Directory.CreateDirectory(Path.Combine(sdkDir, "System", "Library", "Frameworks", "Security.framework"));
    File.WriteAllText(Path.Combine(sdkDir, "System", "Library", "Frameworks", "Security.framework", "Security.tbd"),
        """
        --- !tapi-tbd
        tbd-version: 4
        targets: [ x86_64-macos, arm64-macos ]
        install-name: '/System/Library/Frameworks/Security.framework/Versions/A/Security'
        exports:
          - targets: [ x86_64-macos, arm64-macos ]
            symbols: [ _SecCertificateCreateWithData, _SecPolicyCreateSSL, _SecTrustCreateWithCertificates, _SecTrustEvaluateWithError ]
        ...
        """);

    var macSrc = Path.Combine(macDir, "MacHello.cs");
    File.WriteAllText(macSrc,
        """
        using System.Runtime.InteropServices;

        struct SmallPair { public long A; public double B; }
        struct BigBlock
        {
            public long F0, F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15;
            public long F16, F17, F18, F19, F20, F21, F22, F23, F24, F25, F26, F27, F28, F29, F30, F31, F32;
        }

        static partial class Program
        {
            [LibraryImport("libSystem", EntryPoint = "write")]
            static unsafe extern long PosixWrite(int fd, byte* buf, nuint count);

            static SmallPair MakePair(long a, double b) => new SmallPair { A = a, B = b };
            static long UsePair(SmallPair p) => p.A + (long)p.B;
            static long SumBig(BigBlock b) => b.F0 + b.F32;
            static int SumDirect(int a, int b, int c, int d, int e, int f, int g, int h, int i) => a + b + c + d + e + f + g + h + i;

            static unsafe int Main()
            {
                byte* msg = stackalloc byte[3];
                msg[0] = (byte)'O'; msg[1] = (byte)'K'; msg[2] = (byte)'\n';
                PosixWrite(1, msg, 3);
                var p = MakePair(10, 5.0);
                var big = default(BigBlock);
                big.F0 = 7;
                big.F32 = 11;
                int total = (int)(UsePair(p) + SumBig(big)) + SumDirect(1, 1, 1, 1, 1, 1, 1, 1, 1);
                return total; // 15 + 18 + 9 = 42
            }
        }
        """);

    // CLI error cases (approved Q1/Q2: --platform and --macos-version; no --rid or --target-triple).
    var noRid = RunNcs("--rid", "osx-arm64", macSrc);
    Check(noRid.Exit == 2 && noRid.Error.Contains("unknown option --rid", StringComparison.Ordinal),
        $"ncs does not accept --rid (exit 2): exit {noRid.Exit}, err '{noRid.Error.Trim()}'");

    var noTriple = RunNcs("--target-triple", "arm64-apple-macosx13.0", macSrc);
    Check(noTriple.Exit == 2 && noTriple.Error.Contains("unknown option --target-triple", StringComparison.Ordinal),
        $"ncs does not accept --target-triple (exit 2): exit {noTriple.Exit}, err '{noTriple.Error.Trim()}'");

    var badPlatform = RunNcs("--platform", "linux-mips", macSrc);
    Check(badPlatform.Exit == 2 && badPlatform.Error.Contains("--platform takes win-x64, win-arm64, win-x86, macos-arm64, macos-x64, macos-universal, linux-x64 or linux-arm64", StringComparison.Ordinal),
        $"ncs refuses unknown --platform (exit 2): exit {badPlatform.Exit}, err '{badPlatform.Error.Trim()}'");

    var winMacVer = RunNcs("--platform", "win-x64", "--macos-version", "14.0", macSrc);
    Check(winMacVer.Exit == 2 && winMacVer.Error.Contains("--macos-version is only supported when targeting macOS", StringComparison.Ordinal),
        $"ncs refuses --macos-version when targeting Windows (exit 2): exit {winMacVer.Exit}, err '{winMacVer.Error.Trim()}'");

    var macSubsys = RunNcs("--platform", "macos-arm64", "--subsystem", "windows", macSrc);
    Check(macSubsys.Exit == 2 && macSubsys.Error.Contains("--subsystem is only supported when targeting Windows", StringComparison.Ordinal),
        $"ncs refuses --subsystem when targeting macOS (exit 2): exit {macSubsys.Exit}, err '{macSubsys.Error.Trim()}'");

    var objdump = Path.Combine(NativeCompiler.Llvm.Toolchain.LlvmBin, "llvm-objdump.exe");
    foreach (var (platform, expectedCpu, expectCodesign) in new[] { ("macos-arm64", "ARM64", true), ("macos-x64", "X86_64", false) })
    {
        foreach (var opt in new[] { "-O2", "-O0" })
        {
            var outBin = Path.Combine(macDir, $"machello-{platform}{opt}");
            string[] ncsArgs = opt == "-O0"
                ? ["--platform", platform, "--macos-sdk", sdkDir, "--first-use", opt, "-o", outBin, macSrc]
                : ["--platform", platform, "--macos-sdk", sdkDir, opt, "-o", outBin, macSrc];
            var built = RunNcs(ncsArgs);
            Check(built.Exit == 0 && File.Exists(outBin),
                $"ncs --platform {platform} {opt} cross-compiles and links Mach-O binary: exit {built.Exit}, out '{built.Output.Trim()}', err '{built.Error.Trim()}'");
            if (built.Exit != 0 || !File.Exists(outBin)) continue;

            var hdr = RunExe(objdump, ["--macho", "--private-headers", outBin]);
            Check(hdr.Exit == 0
                && hdr.Output.Contains("MH_MAGIC_64", StringComparison.Ordinal)
                && hdr.Output.Contains(expectedCpu, StringComparison.Ordinal)
                && hdr.Output.Contains("LC_MAIN", StringComparison.Ordinal)
                && hdr.Output.Contains("LC_BUILD_VERSION", StringComparison.Ordinal)
                && hdr.Output.Contains("minos 13.0", StringComparison.Ordinal)
                && hdr.Output.Contains("/usr/lib/libSystem.B.dylib", StringComparison.Ordinal),
                $"Mach-O {platform} {opt} headers carry MH_MAGIC_64, {expectedCpu}, LC_MAIN, macos 13.0, and libSystem");
            if (expectCodesign)
                Check(hdr.Output.Contains("LC_CODE_SIGNATURE", StringComparison.Ordinal),
                    $"Mach-O {platform} {opt} carries LC_CODE_SIGNATURE (ad-hoc codesign for Apple Silicon)");

            var syms = RunExe(objdump, ["--macho", "--syms", "--indirect-symbols", outBin]);
            Check(syms.Exit == 0
                && syms.Output.Contains("_main", StringComparison.Ordinal)
                && syms.Output.Contains("_write", StringComparison.Ordinal)
                && syms.Output.Contains("_sigaction", StringComparison.Ordinal)
                && syms.Output.Contains("_backtrace", StringComparison.Ordinal)
                && syms.Output.Contains("_dladdr", StringComparison.Ordinal)
                && !syms.Output.Contains("ExitProcess", StringComparison.Ordinal)
                && !syms.Output.Contains("_fltused", StringComparison.Ordinal)
                && !syms.Output.Contains("_tls_used", StringComparison.Ordinal),
                $"Mach-O {platform} {opt} symbols include _main, _write, and POSIX fault handler and exclude Windows symbols");
        }
    }

    // Explicit --macos-version override (macos 14.0).
    var out14 = Path.Combine(macDir, "machello-14");
    var built14 = RunNcs("--platform", "macos-arm64", "--macos-version", "14.0", "--macos-sdk", sdkDir, "-O2", "-o", out14, macSrc);
    var hdr14 = built14.Exit == 0 && File.Exists(out14) ? RunExe(objdump, ["--macho", "--private-headers", out14]) : (Exit: -1, Output: "");
    Check(built14.Exit == 0 && hdr14.Exit == 0 && hdr14.Output.Contains("minos 14.0", StringComparison.Ordinal),
        $"--platform macos-arm64 --macos-version 14.0 embeds minos 14.0: exit {built14.Exit}, out '{built14.Output.Trim()}'");

    // macOS Part 3: --trace links cleanly against libSystem for both arm64 and x86_64 with zero Windows imports.
    var macTraceSrc = Path.Combine(macDir, "MacTrace.cs");
    File.WriteAllText(macTraceSrc,
        """
        using System;
        sealed class Node { public int Value; }
        static class Program
        {
            static int Main()
            {
                var n = new Node { Value = 42 };
                int v = n.Value;
                n.Free();
                return v;
            }
        }
        """);
    foreach (var platform in new[] { "macos-arm64", "macos-x64" })
    {
        var outTrace = Path.Combine(macDir, $"mactrace-{platform}");
        var builtTrace = RunNcs("--platform", platform, "--macos-sdk", sdkDir, "--first-use", "--trace", "-O2", "-o", outTrace, macTraceSrc);
        var symsTrace = builtTrace.Exit == 0 && File.Exists(outTrace) ? RunExe(objdump, ["--macho", "--syms", "--indirect-symbols", outTrace]) : (Exit: -1, Output: "");
        Check(builtTrace.Exit == 0 && symsTrace.Exit == 0
            && symsTrace.Output.Contains("__exit", StringComparison.Ordinal)
            && !symsTrace.Output.Contains("ExitProcess", StringComparison.Ordinal)
            && !symsTrace.Output.Contains("WideCharToMultiByte", StringComparison.Ordinal)
            && !symsTrace.Output.Contains("GetStdHandle", StringComparison.Ordinal),
            $"ncs --platform {platform} --trace links cleanly with POSIX kernel and no Win32 imports: exit {builtTrace.Exit}, out '{builtTrace.Output.Trim()}'");
    }

    // macOS Part 4: Native C# try/finally around an external call emits Mach-O Itanium/DWARF EH (__gcc_except_tab).
    var macEhSrc = Path.Combine(macDir, "MacEh.cs");
    File.WriteAllText(macEhSrc,
        """
        using System.Runtime.InteropServices;
        static partial class Program
        {
            [LibraryImport("libSystem", EntryPoint = "write")]
            static unsafe extern long PosixWrite(int fd, byte* buf, nuint count);
            static unsafe int Main()
            {
                int acc = 40;
                byte* b = stackalloc byte[1];
                b[0] = (byte)'!';
                try { PosixWrite(1, b, 1); }
                finally { acc += 2; }
                return acc;
            }
        }
        """);
    foreach (var platform in new[] { "macos-arm64", "macos-x64" })
    {
        var outEh = Path.Combine(macDir, $"maceh-{platform}");
        var builtEh = RunNcs("--platform", platform, "--macos-sdk", sdkDir, "--first-use", "-O0", "-o", outEh, macEhSrc);
        var hdrEh = builtEh.Exit == 0 && File.Exists(outEh) ? RunExe(objdump, ["--macho", "--private-headers", "--syms", "--indirect-symbols", outEh]) : (Exit: -1, Output: "");
        Check(builtEh.Exit == 0 && hdrEh.Exit == 0
            && hdrEh.Output.Contains("__gcc_except_tab", StringComparison.Ordinal)
            && hdrEh.Output.Contains("___nc_eh_personality", StringComparison.Ordinal)
            && hdrEh.Output.Contains("__Unwind_Resume", StringComparison.Ordinal)
            && !hdrEh.Output.Contains("__C_specific_handler", StringComparison.Ordinal),
            $"ncs --platform {platform} try/finally emits Mach-O DWARF EH (__gcc_except_tab): exit {builtEh.Exit}, out '{builtEh.Output.Trim()}'");
    }

    // macOS Part 5: universal binaries (llvm-lipo), --target dll (.dylib with C exports & __mod_init_func),
    // and multi-dylib shared-core linking (BackendImage.Core + BackendImage.Library + BackendImage.Client).
    var uniBin = Path.Combine(macDir, "machello-universal");
    var builtUni = RunNcs("--platform", "macos-universal", "--macos-sdk", sdkDir, "-O2", "-o", uniBin, macSrc);
    var uniHdr = builtUni.Exit == 0 && File.Exists(uniBin) ? RunExe(objdump, ["--macho", "--universal-headers", uniBin]) : (Exit: -1, Output: "");
    var uniArmHdr = builtUni.Exit == 0 && File.Exists(uniBin) ? RunExe(objdump, ["--macho", "--private-headers", "--arch=arm64", uniBin]) : (Exit: -1, Output: "");
    Check(builtUni.Exit == 0 && uniHdr.Exit == 0 && uniArmHdr.Exit == 0
        && uniHdr.Output.Contains("architecture arm64", StringComparison.Ordinal)
        && uniHdr.Output.Contains("architecture x86_64", StringComparison.Ordinal)
        && uniArmHdr.Output.Contains("LC_CODE_SIGNATURE", StringComparison.Ordinal),
        $"ncs --platform macos-universal produces fat Mach-O binary with arm64 (codesigned) and x86_64 slices: exit {builtUni.Exit}, out '{builtUni.Output.Trim()}'");

    // macos-universal with --regions and FrontendFactory uses a fresh frontend per slice and succeeds on generic overloads.
    var uniGenSrc = Path.Combine(macDir, "MacUniGeneric.cs");
    File.WriteAllText(uniGenSrc,
        """
        using System;
        class Box<T> { public void M<U>(U x) { } public void M<U>(U[] x) { } }
        static class P { static int Main() { var b = new Box<int>(); b.M<string>("hi"); b.Free(); return 42; } }
        """);
    var uniRegBin = Path.Combine(macDir, "macgen-universal");
    var builtUniReg = RunNcs("--platform", "macos-universal", "--regions", "--macos-sdk", sdkDir, "-O0", "-o", uniRegBin, uniGenSrc);
    Check(builtUniReg.Exit == 0 && File.Exists(uniRegBin),
        $"ncs --platform macos-universal --regions succeeds on generic overload program: exit {builtUniReg.Exit}, out '{builtUniReg.Output.Trim()}'");

    int factoryCalls = 0;
    var stageNames = new List<string>();
    var uniFactoryBin = Path.Combine(macDir, "macfactory-universal");
    var uniFactoryResult = Driver.Build(new BuildRequest(
        new NativeCSharp.Frontend.CSharpFrontend(),
        new NativeCompiler.FrontendContract.SourceModule("macfactory", [new NativeCompiler.FrontendContract.SourceDocument(uniGenSrc, File.ReadAllText(uniGenSrc))]),
        uniFactoryBin)
    {
        FrontendFactory = () => { factoryCalls++; return new NativeCSharp.Frontend.CSharpFrontend(); },
        Options = new BuildOptions
        {
            Optimize = false,
            TargetDescription = TargetDescription.ForMacOsUniversal(),
            MacOsSdk = sdkDir,
            Stage = (stage, work) => { stageNames.Add(stage); work(); },
        },
    });
    Check(uniFactoryResult.Succeeded && factoryCalls == 1 && stageNames.Count(s => s == "frontend") == 2 && File.Exists(uniFactoryBin),
        $"Driver.Build(macos-universal) invokes FrontendFactory for slice 2 and runs both frontend stages: ok={uniFactoryResult.Succeeded}, factoryCalls={factoryCalls}, frontends={stageNames.Count(s => s == "frontend")}, msgs='{string.Join(" | ", uniFactoryResult.Messages)}'");

    // LinkStamps masks Mach-O LC_UUID on both thin and universal fat Mach-O binaries.
    if (File.Exists(uniBin))
    {
        using var fs = File.OpenRead(uniBin);
        var stamps = NativeCompiler.Linker.LinkStamps.Of(fs);
        var hash = NativeCompiler.Linker.LinkStamps.ContentHash(uniBin);
        Check(stamps.Length == 2 && stamps.All(s => s.Length == 16 && s.What == "Mach-O LC_UUID") && hash.Length == 64,
            $"LinkStamps detects LC_UUID across both slices of universal Mach-O binary (stamps={stamps.Length})");
    }

    // --target dll on macos-arm64, macos-x64, and macos-universal (also testing default lib<Name>.dylib naming).
    var macDllSrc = Path.Combine(macDir, "MacExport.cs");
    File.WriteAllText(macDllSrc,
        """
        using System.Runtime.InteropServices;
        static partial class Exports
        {
            [LibraryImport("libSystem", EntryPoint = "write")]
            static unsafe extern long PosixWrite(int fd, byte* buf, nuint count);
            static int s_bias;
            static unsafe Exports()
            {
                byte* b = stackalloc byte[1];
                b[0] = (byte)'I';
                s_bias = (int)PosixWrite(1, b, 1) + 9;
            }
            [UnmanagedCallersOnly(EntryPoint = "add_pair")]
            public static int AddPair(int a, int b) => a + b + s_bias;
        }
        """);
    var defaultDylib = Path.Combine(macDir, "libMacExport.dylib");
    var builtDefaultDylib = RunNcs("--platform", "macos-arm64", "--target", "dll", "--macos-sdk", sdkDir, "-O2", macDllSrc);
    var defaultDylibHdr = builtDefaultDylib.Exit == 0 && File.Exists(defaultDylib)
        ? RunExe(objdump, ["--macho", "--private-headers", "--exports-trie", defaultDylib])
        : (Exit: -1, Output: "");
    Check(builtDefaultDylib.Exit == 0 && File.Exists(defaultDylib) && defaultDylibHdr.Exit == 0
        && defaultDylibHdr.Output.Contains("DYLIB", StringComparison.Ordinal)
        && defaultDylibHdr.Output.Contains("LC_ID_DYLIB", StringComparison.Ordinal)
        && defaultDylibHdr.Output.Contains("@rpath/libMacExport.dylib", StringComparison.Ordinal)
        && (defaultDylibHdr.Output.Contains("__init_offsets", StringComparison.Ordinal) || defaultDylibHdr.Output.Contains("__mod_init_func", StringComparison.Ordinal))
        && defaultDylibHdr.Output.Contains("_add_pair", StringComparison.Ordinal)
        && defaultDylibHdr.Output.Contains("LC_CODE_SIGNATURE", StringComparison.Ordinal),
        $"ncs --platform macos-arm64 --target dll defaults to libMacExport.dylib with MH_DYLIB, @rpath, dylib init, and _add_pair: exit {builtDefaultDylib.Exit}, out '{builtDefaultDylib.Output.Trim()}'");

    var x64Dylib = Path.Combine(macDir, "libMacExportX64.dylib");
    var builtX64Dylib = RunNcs("--platform", "macos-x64", "--target", "dll", "--macos-sdk", sdkDir, "--first-use", "-O2", "-o", x64Dylib, macDllSrc);
    var x64DylibHdr = builtX64Dylib.Exit == 0 && File.Exists(x64Dylib)
        ? RunExe(objdump, ["--macho", "--private-headers", "--exports-trie", x64Dylib])
        : (Exit: -1, Output: "");
    Check(builtX64Dylib.Exit == 0 && x64DylibHdr.Exit == 0
        && x64DylibHdr.Output.Contains("X86_64", StringComparison.Ordinal)
        && x64DylibHdr.Output.Contains("@rpath/libMacExportX64.dylib", StringComparison.Ordinal)
        && x64DylibHdr.Output.Contains("_add_pair", StringComparison.Ordinal),
        $"ncs --platform macos-x64 --target dll emits x86_64 MH_DYLIB exporting _add_pair: exit {builtX64Dylib.Exit}, out '{builtX64Dylib.Output.Trim()}'");

    var uniDylib = Path.Combine(macDir, "libMacExportUni.dylib");
    var builtUniDylib = RunNcs("--platform", "macos-universal", "--target", "dll", "--macos-sdk", sdkDir, "--first-use", "-O2", "-o", uniDylib, macDllSrc);
    var uniDylibHdr = builtUniDylib.Exit == 0 && File.Exists(uniDylib)
        ? RunExe(objdump, ["--macho", "--universal-headers", uniDylib])
        : (Exit: -1, Output: "");
    Check(builtUniDylib.Exit == 0 && uniDylibHdr.Exit == 0
        && uniDylibHdr.Output.Contains("architecture arm64", StringComparison.Ordinal)
        && uniDylibHdr.Output.Contains("architecture x86_64", StringComparison.Ordinal),
        $"ncs --platform macos-universal --target dll emits universal fat .dylib: exit {builtUniDylib.Exit}, out '{builtUniDylib.Output.Trim()}'");

    // Multi-dylib shared-core Mach-O link (BackendImage.Core -> libNativeCore.dylib, BackendImage.Library -> libCalc.dylib,
    // BackendImage.Client -> client executable linked directly against .dylibs with zero .lib files).
    var multiDir = Directory.CreateDirectory(Path.Combine(macDir, "multi-dylib")).FullName;
    var coreFn = new NativeCompiler.Hnir.Function("Core.Add", NativeCompiler.Hnir.FunctionKind.Static, null,
        [new NativeCompiler.Hnir.Parameter("a", NativeCompiler.Hnir.HType.I32), new NativeCompiler.Hnir.Parameter("b", NativeCompiler.Hnir.HType.I32)],
        NativeCompiler.Hnir.HType.I32, [],
        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(
            new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Add, new NativeCompiler.Hnir.ParamRef("a"), new NativeCompiler.Hnir.ParamRef("b")))));
    var libFn = new NativeCompiler.Hnir.Function("Calc.DoubleAdd", NativeCompiler.Hnir.FunctionKind.Static, null,
        [new NativeCompiler.Hnir.Parameter("x", NativeCompiler.Hnir.HType.I32)],
        NativeCompiler.Hnir.HType.I32, [],
        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(
            new NativeCompiler.Hnir.Call("Core.Add", [new NativeCompiler.Hnir.ParamRef("x"), new NativeCompiler.Hnir.ParamRef("x")]))));
    var mainFn = new NativeCompiler.Hnir.Function("Main", NativeCompiler.Hnir.FunctionKind.Static, null, [], NativeCompiler.Hnir.HType.I32, [],
        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(
            new NativeCompiler.Hnir.Call("Calc.DoubleAdd", [new NativeCompiler.Hnir.Const(21, NativeCompiler.Hnir.HType.I32)]))));

    var regFn = new NativeCompiler.Hnir.Function("Core.MakeRegion", NativeCompiler.Hnir.FunctionKind.Static, null, [],
        NativeCompiler.Hnir.HType.I64, [],
        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(
            new NativeCompiler.Hnir.RegionCall(NativeCompiler.Hnir.RegionOp.New, []))));
    var coreMod = new NativeCompiler.Hnir.Module("NativeCore", "hnir-test", NativeCompiler.Hnir.Verifier.PlatformContract, [], [], [], [], [coreFn, regFn]);
    var libMod = new NativeCompiler.Hnir.Module("libCalc", "hnir-test", NativeCompiler.Hnir.Verifier.PlatformContract, [], [], [], [], [coreFn, regFn, libFn]);
    var clientMod = new NativeCompiler.Hnir.Module("Client", "hnir-test", NativeCompiler.Hnir.Verifier.PlatformContract, [], [], [], [], [coreFn, regFn, libFn, mainFn]) { EntryPoint = "Main" };
    var layoutHash = new string('a', 64);

    foreach (var (arch, triple, cpu) in new[] { ("arm64", "arm64-apple-macosx13.0", "apple-m1"), ("x86_64", "x86_64-apple-macosx13.0", "x86-64") })
    {
        var archDir = Directory.CreateDirectory(Path.Combine(multiDir, arch)).FullName;
        var coreObj = Path.Combine(archDir, "core.o");
        var coreDylib = Path.Combine(archDir, "libNativeCore.dylib");
        var coreExports = new List<string>();
        var coreErrs = NativeCompiler.Llvm.Backend.EmitObject(coreMod, coreObj, new NativeCompiler.Llvm.BackendOptions
        {
            TargetTriple = triple, TargetCpu = cpu, Image = NativeCompiler.Llvm.BackendImage.Core, ImageName = "NativeCore", Exports = coreExports,
        });
        var coreLink = coreErrs.IsEmpty
            ? NativeCompiler.Linker.Linker.LinkMachODynamicLibrary([coreObj], coreDylib, arch, "13.0", sdkDir,
                exportedSymbols: coreExports.Select(e => NativeCompiler.Llvm.Backend.ImageSymbol("NativeCore", e)))
            : new NativeCompiler.Linker.LinkResult(false, string.Join("; ", coreErrs));

        var libObj = Path.Combine(archDir, "libCalc.o");
        var libDylib = Path.Combine(archDir, "libCalc.dylib");
        var libExports = new List<string>();
        var libErrs = coreLink.Succeeded
            ? NativeCompiler.Llvm.Backend.EmitObject(libMod, libObj, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = triple, TargetCpu = cpu, Image = NativeCompiler.Llvm.BackendImage.Library, ImageName = "libCalc",
                CoreExports = coreExports.ToHashSet(StringComparer.Ordinal), AbiVersion = NativeCompiler.Modules.Nlib.AbiVersion,
                LayoutHash = layoutHash, Exports = libExports,
            })
            : [new NativeCompiler.Llvm.BackendError("NCP1006", "core", coreLink.Output, null)];
        var libLink = libErrs.IsEmpty
            ? NativeCompiler.Linker.Linker.LinkMachODynamicLibrary([libObj], libDylib, arch, "13.0", sdkDir,
                libraries: [coreDylib],
                exportedSymbols: libExports.Select(e => NativeCompiler.Llvm.Backend.ImageSymbol("libCalc", e)))
            : new NativeCompiler.Linker.LinkResult(false, string.Join("; ", libErrs));

        var clientObj = Path.Combine(archDir, "client.o");
        var clientBin = Path.Combine(archDir, "client");
        var clientErrs = libLink.Succeeded
            ? NativeCompiler.Llvm.Backend.EmitObject(clientMod, clientObj, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = triple, TargetCpu = cpu, EntrySymbol = "main", Image = NativeCompiler.Llvm.BackendImage.Client,
                CoreExports = coreExports.ToHashSet(StringComparer.Ordinal),
                Images = [new NativeCompiler.Llvm.BackendLibraryImage("libCalc", libExports.ToHashSet(StringComparer.Ordinal), NativeCompiler.Modules.Nlib.AbiVersion, layoutHash)],
            })
            : [new NativeCompiler.Llvm.BackendError("NCP1006", "libCalc", libLink.Output, null)];
        var clientLink = clientErrs.IsEmpty
            ? NativeCompiler.Linker.Linker.LinkMachOExecutable([clientObj], clientBin, "main", arch, "13.0", sdkDir,
                libraries: [coreDylib, libDylib])
            : new NativeCompiler.Linker.LinkResult(false, string.Join("; ", clientErrs));

        var clientHdr = clientLink.Succeeded ? RunExe(objdump, ["--macho", "--private-headers", "--syms", "--indirect-symbols", clientBin]) : (Exit: -1, Output: "");
        var coreTrie = coreLink.Succeeded ? RunExe(objdump, ["--macho", "--exports-trie", coreDylib]) : (Exit: -1, Output: "");
        var libTrie = libLink.Succeeded ? RunExe(objdump, ["--macho", "--exports-trie", libDylib]) : (Exit: -1, Output: "");
        Check(coreLink.Succeeded && libLink.Succeeded && clientLink.Succeeded && clientHdr.Exit == 0
            && clientHdr.Output.Contains("@rpath/libNativeCore.dylib", StringComparison.Ordinal)
            && clientHdr.Output.Contains("@rpath/libCalc.dylib", StringComparison.Ordinal)
            && coreTrie.Output.Contains("___nc_core_start", StringComparison.Ordinal)
            && coreTrie.Output.Contains("___nc_region_new", StringComparison.Ordinal)
            && coreTrie.Output.Contains("___nc_posix_heap_alloc", StringComparison.Ordinal)
            && libTrie.Output.Contains("__nc_abi", StringComparison.Ordinal)
            && libTrie.Output.Contains("__nc_library_start", StringComparison.Ordinal),
            $"Mach-O {arch} multi-dylib shared-core (libNativeCore.dylib + libCalc.dylib + client) links directly with @rpath, __nc_abi, and regions: core='{coreLink.Output}', lib='{libLink.Output}', client='{clientLink.Output}'");
    }

    // macOS Part 6: NativeCore OS Layer Part 1 (Console, Environment, Path, File, Directory, FileStream, DriveInfo, Exceptions)
    // cross-compiles and links purely against libSystem with zero Windows imports on both arm64 and x86_64 ($INODE64 on x86_64).
    var macPal1Src = Path.Combine(macDir, "MacPal1.cs");
    File.WriteAllText(macPal1Src,
        """
        using System;
        using System.IO;
        using System.Runtime.InteropServices;

        static class Program
        {
            static int Main(string[] args)
            {
                Console.WriteLine($"mac={OperatingSystem.IsMacOS()} win={OperatingSystem.IsWindows()} arch={RuntimeInformation.ProcessArchitecture}");
                Console.WriteLine($"sep={Path.DirectorySeparatorChar} psep={Path.PathSeparator} pid={Environment.ProcessId} host={Environment.MachineName}");
                Console.Error.WriteLine($"os={Environment.OSVersion} desc={RuntimeInformation.OSDescription} args={args.Length}");
                var tmp = Path.Combine(Path.GetTempPath(), "nc-part6-" + Path.GetRandomFileName());
                Directory.CreateDirectory(tmp);
                var file = Path.Combine(tmp, "hello.txt");
                File.WriteAllText(file, "hello macOS" + Environment.NewLine);
                var text = File.ReadAllText(file);
                var mode = File.GetUnixFileMode(file);
                File.SetUnixFileMode(file, mode);
                using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read))
                {
                    var buf = new byte[16];
                    _ = fs.Read(buf, 0, buf.Length);
                }
                var entries = Directory.GetFiles(tmp);
                var rel = Path.GetRelativePath("/usr/local", "/usr/bin/env");
                var drives = DriveInfo.GetDrives();
                var env = Environment.GetEnvironmentVariables();
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                var now = DateTime.UtcNow;
                int caught = 0;
                try
                {
                    if (text.Length > 0) throw new InvalidOperationException("expected");
                }
                catch (InvalidOperationException ex)
                {
                    caught = ex.Message.Length;
                }
                File.Delete(file);
                Directory.Delete(tmp, true);
                return caught + entries.Length + rel.Length + drives.Length + env.Count + home.Length + (int)(now.Ticks & 7);
            }
        }
        """);
    foreach (var (platform, expectedStat) in new[] { ("macos-arm64", "_stat"), ("macos-x64", "_stat$INODE64") })
    {
        var outPal1 = Path.Combine(macDir, $"macpal1-{platform}");
        var builtPal1 = RunNcs("--platform", platform, "--macos-sdk", sdkDir, "-O2", "-o", outPal1, macPal1Src);
        var symsPal1 = builtPal1.Exit == 0 && File.Exists(outPal1)
            ? RunExe(objdump, ["--macho", "--syms", "--indirect-symbols", outPal1])
            : (Exit: -1, Output: "");
        Check(builtPal1.Exit == 0 && symsPal1.Exit == 0
            && symsPal1.Output.Contains("_write", StringComparison.Ordinal)
            && symsPal1.Output.Contains("_open", StringComparison.Ordinal)
            && symsPal1.Output.Contains(expectedStat, StringComparison.Ordinal)
            && symsPal1.Output.Contains("__NSGetArgv", StringComparison.Ordinal)
            && symsPal1.Output.Contains("_getcwd", StringComparison.Ordinal)
            && symsPal1.Output.Contains("___nc_eh_personality", StringComparison.Ordinal)
            && !symsPal1.Output.Contains("CreateFileW", StringComparison.Ordinal)
            && !symsPal1.Output.Contains("GetStdHandle", StringComparison.Ordinal)
            && !symsPal1.Output.Contains("ExitProcess", StringComparison.Ordinal)
            && !symsPal1.Output.Contains("GetCurrentDirectoryW", StringComparison.Ordinal)
            && !symsPal1.Output.Contains("FindFirstFileW", StringComparison.Ordinal)
            && !symsPal1.Output.Contains("RtlCaptureStackBackTrace", StringComparison.Ordinal)
            && !symsPal1.Output.Contains("__C_specific_handler", StringComparison.Ordinal),
            $"ncs --platform {platform} NativeCore Part 6 (Console/Env/Path/File/Dir/Stream/Drive/EH) links cleanly against libSystem ({expectedStat}) with zero Win32 imports: exit {builtPal1.Exit}, out '{builtPal1.Output.Trim()}', err '{builtPal1.Error.Trim()}'");
    }

    // macOS Part 7: NativeCore OS Layer Part 2 (Threads, Timers, Async/Task, Stopwatch, Process, Pipes, BSD Sockets)
    // cross-compiles and links purely against libSystem with zero Win32/Winsock imports on both arm64 and x86_64.
    var macPal2Src = Path.Combine(macDir, "MacPal2.cs");
    File.WriteAllText(macPal2Src,
        """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.IO;
        using System.IO.Pipes;
        using System.Net;
        using System.Net.Sockets;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Win32.SafeHandles;

        static class Program
        {
            static readonly object Gate = new object();

            static async Task<int> ComputeAsync()
            {
                await Task.Delay(1);
                return await Task.Run(() =>
                {
                    lock (Gate) return Thread.CurrentThread.ManagedThreadId;
                });
            }

            static int Main()
            {
                var sw = Stopwatch.StartNew();
                int ran = 0;
                using var mre = new ManualResetEvent(false);
                using var are = new AutoResetEvent(false);
                using var sem = new SemaphoreSlim(1, 2);
                var lazy = new Lazy<int>(() => 17);
                var t = new Thread(() =>
                {
                    sem.Wait();
                    Interlocked.Increment(ref ran);
                    sem.Release();
                    mre.Set();
                    are.Set();
                    Thread.Yield();
                });
                t.Start();
                mre.WaitOne(1000);
                are.WaitOne(1000);
                t.Join(1000);
                Thread.Sleep(0);
                int asyncId = ComputeAsync().GetAwaiter().GetResult();

                var psi = new ProcessStartInfo("/bin/echo", new[] { "hi" })
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                using (var proc = Process.Start(psi))
                {
                    _ = proc.StandardOutput.ReadToEnd();
                    proc.WaitForExit(1000);
                    if (!proc.HasExited) proc.Kill();
                }

                IPAddress.TryParse("127.0.0.1", out var v4);
                IPAddress.TryParse("::1", out var v6);
                var addrs = Dns.GetHostAddresses("localhost");
                using var sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                sock.NoDelay = true;
                sock.ReceiveTimeout = 500;
                var check = new List<Socket> { sock };
                Socket.Select(check, null, null, 0);
                using var uds = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                var uep = new UnixDomainSocketEndPoint("/tmp/nc-test.sock");
                if (uds.AddressFamily == uep.AddressFamily) ran++;
                using var pipeHandle = new SafePipeHandle(-1, false);
                sw.Stop();
                return ran + lazy.Value + asyncId + addrs.Length + (v4 != null ? 1 : 0) + (v6 != null ? 1 : 0) + (pipeHandle.IsInvalid ? 1 : 0) + (int)(sw.ElapsedMilliseconds & 7);
            }
        }
        """);
    foreach (var platform in new[] { "macos-arm64", "macos-x64" })
    {
        var outPal2 = Path.Combine(macDir, $"macpal2-{platform}");
        var builtPal2 = RunNcs("--platform", platform, "--macos-sdk", sdkDir, "-O2", "-o", outPal2, macPal2Src);
        var symsPal2 = builtPal2.Exit == 0 && File.Exists(outPal2)
            ? RunExe(objdump, ["--macho", "--syms", "--indirect-symbols", outPal2])
            : (Exit: -1, Output: "");
        Check(builtPal2.Exit == 0 && symsPal2.Exit == 0
            && symsPal2.Output.Contains("_pthread_create", StringComparison.Ordinal)
            && symsPal2.Output.Contains("_posix_spawnp", StringComparison.Ordinal)
            && symsPal2.Output.Contains("_waitpid", StringComparison.Ordinal)
            && symsPal2.Output.Contains("_socket", StringComparison.Ordinal)
            && symsPal2.Output.Contains("_poll", StringComparison.Ordinal)
            && symsPal2.Output.Contains("_getaddrinfo", StringComparison.Ordinal)
            && !symsPal2.Output.Contains("CreateThread", StringComparison.Ordinal)
            && !symsPal2.Output.Contains("CreateProcessW", StringComparison.Ordinal)
            && !symsPal2.Output.Contains("WSAStartup", StringComparison.Ordinal)
            && !symsPal2.Output.Contains("CreateEventW", StringComparison.Ordinal)
            && !symsPal2.Output.Contains("WaitForSingleObject", StringComparison.Ordinal)
            && !symsPal2.Output.Contains("QueryPerformanceCounter", StringComparison.Ordinal)
            && !symsPal2.Output.Contains("TrySubmitThreadpoolCallback", StringComparison.Ordinal)
            && !symsPal2.Output.Contains("CoInitializeEx", StringComparison.Ordinal),
            $"ncs --platform {platform} NativeCore Part 7 (Threads/Async/Stopwatch/Process/Pipes/Sockets) links cleanly against libSystem with zero Win32/Winsock imports: exit {builtPal2.Exit}, out '{builtPal2.Output.Trim()}', err '{builtPal2.Error.Trim()}'");
    }

    // macOS Part 8: NativeCore OS Layer Part 3 (ICU normalization, TimeZoneInfo TZif, Crypto arc4random/CommonCrypto PBKDF2,
    // and SslStream OpenSSL 3 + Apple Security.framework Keychain trust) links cleanly on arm64 and x86_64 with zero Win32/Schannel/Bcrypt imports.
    var macPal3Src = Path.Combine(macDir, "MacPal3.cs");
    File.WriteAllText(macPal3Src,
        """
        using System;
        using System.Globalization;
        using System.IO;
        using System.Net.Security;
        using System.Security.Authentication;
        using System.Security.Cryptography;
        using System.Security.Cryptography.X509Certificates;
        using System.Text;

        static class Program
        {
            static int Main()
            {
                string decomposed = "e\u0301";
                bool isNfc = decomposed.IsNormalized(NormalizationForm.FormC);
                string composed = decomposed.Normalize(NormalizationForm.FormC);
                var fr = CultureInfo.GetCultureInfo("fr-FR");
                string formatted = 1234.5.ToString("N2", fr);

                var localTz = TimeZoneInfo.Local;
                var tzZones = TimeZoneInfo.GetSystemTimeZones();
                TimeZoneInfo.TryFindSystemTimeZoneById("America/Chicago", out var chi);
                TimeZoneInfo.TryConvertWindowsIdToIanaId("Central Standard Time", out var iana);
                var now = DateTime.Now;
                var off = localTz.GetUtcOffset(now);

                byte[] rng = RandomNumberGenerator.GetBytes(32);
                byte[] sha = SHA256.HashData(rng);
                byte[] mac = HMACSHA256.HashData(sha, rng);
                byte[] key = Rfc2898DeriveBytes.Pbkdf2("password", rng, 1000, HashAlgorithmName.SHA256, 32);

                using var cert = new X509Certificate(key);
                string hash = cert.GetCertHashString(HashAlgorithmName.SHA256);

                using var mem = new MemoryStream();
                using var ssl = new SslStream(mem, true, (sender, c, chain, errs) => errs == SslPolicyErrors.None);
                if (ssl.IsAuthenticated)
                {
                    ssl.AuthenticateAsClient(new SslClientAuthenticationOptions
                    {
                        TargetHost = "example.com",
                        EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                    });
                    ssl.Write(key, 0, key.Length);
                    _ = ssl.Read(rng, 0, rng.Length);
                }

                return (isNfc ? 1 : 0) + composed.Length + formatted.Length + tzZones.Count
                    + (chi != null ? 1 : 0) + (iana != null ? 1 : 0) + (int)off.TotalMinutes
                    + mac.Length + key.Length + hash.Length;
            }
        }
        """);
    foreach (var platform in new[] { "macos-arm64", "macos-x64" })
    {
        var outPal3 = Path.Combine(macDir, $"macpal3-{platform}");
        var builtPal3 = RunNcs("--platform", platform, "--macos-sdk", sdkDir, "-O2", "-o", outPal3, macPal3Src);
        var symsPal3 = builtPal3.Exit == 0 && File.Exists(outPal3)
            ? RunExe(objdump, ["--macho", "--syms", "--indirect-symbols", "--dylibs-used", outPal3])
            : (Exit: -1, Output: "");
        Check(builtPal3.Exit == 0 && symsPal3.Exit == 0
            && symsPal3.Output.Contains("_unorm2_normalize", StringComparison.Ordinal)
            && symsPal3.Output.Contains("_arc4random_buf", StringComparison.Ordinal)
            && symsPal3.Output.Contains("_CCKeyDerivationPBKDF", StringComparison.Ordinal)
            && symsPal3.Output.Contains("_SecTrustEvaluateWithError", StringComparison.Ordinal)
            && symsPal3.Output.Contains("_CFDataCreate", StringComparison.Ordinal)
            && symsPal3.Output.Contains("Security.framework", StringComparison.Ordinal)
            && symsPal3.Output.Contains("CoreFoundation.framework", StringComparison.Ordinal)
            && symsPal3.Output.Contains("libicucore", StringComparison.Ordinal)
            && !symsPal3.Output.Contains("BCryptGenRandom", StringComparison.Ordinal)
            && !symsPal3.Output.Contains("BCryptDeriveKeyPBKDF2", StringComparison.Ordinal)
            && !symsPal3.Output.Contains("AcquireCredentialsHandleW", StringComparison.Ordinal)
            && !symsPal3.Output.Contains("InitializeSecurityContextW", StringComparison.Ordinal)
            && !symsPal3.Output.Contains("CertGetCertificateChain", StringComparison.Ordinal)
            && !symsPal3.Output.Contains("NormalizeString", StringComparison.Ordinal)
            && !symsPal3.Output.Contains("GetDynamicTimeZoneInformation", StringComparison.Ordinal)
            && !symsPal3.Output.Contains("RegOpenKeyExW", StringComparison.Ordinal),
            $"ncs --platform {platform} NativeCore Part 8 (ICU norm/TimeZoneInfo TZif/CommonCrypto/SslStream+Security.framework) links cleanly with zero Win32/Schannel/Bcrypt imports: exit {builtPal3.Exit}, out '{builtPal3.Output.Trim()}', err '{builtPal3.Error.Trim()}'");
    }

    // macOS Part 9: DWARF 4 debug info and .dSYM bundle generation (arm64, x86_64, --target dll, universal fat .dSYM,
    // --no-debug, -O2 -g --debug-static-names cpp), verified with llvm-dwarfdump --verify.
    var dwarfdump = Path.Combine(Path.GetDirectoryName(objdump)!, "llvm-dwarfdump.exe");
    var macDwarfSrc = Path.Combine(macDir, "MacDwarf.cs");
    File.WriteAllText(macDwarfSrc,
        """
        using System.Runtime.InteropServices;

        enum Color { Red = 1, Blue = 2 }

        class PointBox
        {
            public int X;
            public int Y;
            public PointBox(int x, int y) { X = x; Y = y; }
            public int Sum(int bias)
            {
                int local = X + Y;
                return local + bias;
            }
        }

        static class Program
        {
            static int s_total = 7;

            [UnmanagedCallersOnly(EntryPoint = "dwarf_add")]
            public static int Add(int a, int b)
            {
                int res = a + b + s_total;
                return res;
            }

            static int Main()
            {
                var c = Color.Blue;
                var box = new PointBox(10, 20);
                int sum = box.Sum((int)c) + s_total;
                return sum;
            }
        }
        """);

    // 1. Default -O0 on macos-arm64 emits <out>.dSYM passing llvm-dwarfdump --verify with CU, subprograms, locals, classes, enums, and lines.
    var dwarfArmOut = Path.Combine(macDir, "macdwarf-arm64");
    var builtDwarfArm = RunNcs("--platform", "macos-arm64", "--macos-sdk", sdkDir, "-O0", "-o", dwarfArmOut, macDwarfSrc);
    var dwarfArmDsym = dwarfArmOut + ".dSYM";
    var verifyArm = builtDwarfArm.Exit == 0 && Directory.Exists(dwarfArmDsym)
        ? RunExe(dwarfdump, ["--verify", dwarfArmDsym])
        : (Exit: -1, Output: "");
    var dumpArm = builtDwarfArm.Exit == 0 && Directory.Exists(dwarfArmDsym)
        ? RunExe(dwarfdump, ["--debug-info", "--debug-line", dwarfArmDsym])
        : (Exit: -1, Output: "");
    Check(builtDwarfArm.Exit == 0
        && File.Exists(Path.Combine(dwarfArmDsym, "Contents", "Info.plist"))
        && File.Exists(Path.Combine(dwarfArmDsym, "Contents", "Resources", "DWARF", "macdwarf-arm64"))
        && verifyArm.Exit == 0
        && dumpArm.Output.Contains("DW_TAG_compile_unit", StringComparison.Ordinal)
        && dumpArm.Output.Contains("Native Compiler Platform", StringComparison.Ordinal)
        && dumpArm.Output.Contains("DW_TAG_subprogram", StringComparison.Ordinal)
        && dumpArm.Output.Contains("PointBox", StringComparison.Ordinal)
        && dumpArm.Output.Contains("MacDwarf.cs", StringComparison.Ordinal)
        && dumpArm.Output.Contains("DW_TAG_enumeration_type", StringComparison.Ordinal),
        $"ncs --platform macos-arm64 -O0 emits verified DWARF 4 .dSYM bundle: exit {builtDwarfArm.Exit}, verify {verifyArm.Exit}, verifyOut '{verifyArm.Output.Trim()}', err '{builtDwarfArm.Error.Trim()}'");

    // 2. -O2 -g --debug-static-names cpp on macos-x64 emits verified .dSYM with C++ static global name (Program::s_total).
    var dwarfX64Out = Path.Combine(macDir, "macdwarf-x64");
    var builtDwarfX64 = RunNcs("--platform", "macos-x64", "--macos-sdk", sdkDir, "-O2", "-g", "--debug-static-names", "cpp", "-o", dwarfX64Out, macDwarfSrc);
    var dwarfX64Dsym = dwarfX64Out + ".dSYM";
    var verifyX64 = builtDwarfX64.Exit == 0 && Directory.Exists(dwarfX64Dsym)
        ? RunExe(dwarfdump, ["--verify", dwarfX64Dsym])
        : (Exit: -1, Output: "");
    var dumpX64 = builtDwarfX64.Exit == 0 && Directory.Exists(dwarfX64Dsym)
        ? RunExe(dwarfdump, ["--debug-info", dwarfX64Dsym])
        : (Exit: -1, Output: "");
    Check(builtDwarfX64.Exit == 0 && verifyX64.Exit == 0
        && dumpX64.Output.Contains("Program::s_total", StringComparison.Ordinal),
        $"ncs --platform macos-x64 -O2 -g --debug-static-names cpp emits verified .dSYM with Program::s_total: exit {builtDwarfX64.Exit}, verify {verifyX64.Exit}, err '{builtDwarfX64.Error.Trim()}'");

    // 3. -O0 --no-debug omits .dSYM.
    var noDebugOut = Path.Combine(macDir, "macdwarf-nodebug");
    var builtNoDebug = RunNcs("--platform", "macos-arm64", "--macos-sdk", sdkDir, "-O0", "--no-debug", "-o", noDebugOut, macDwarfSrc);
    Check(builtNoDebug.Exit == 0 && File.Exists(noDebugOut) && !Directory.Exists(noDebugOut + ".dSYM"),
        $"ncs --platform macos-arm64 -O0 --no-debug omits .dSYM: exit {builtNoDebug.Exit}");

    // 4. --target dll -O0 emits verified <dylib>.dSYM.
    var dwarfDllOut = Path.Combine(macDir, "libMacDwarf.dylib");
    var builtDwarfDll = RunNcs("--platform", "macos-arm64", "--target", "dll", "--macos-sdk", sdkDir, "-O0", "-o", dwarfDllOut, macDwarfSrc);
    var verifyDll = builtDwarfDll.Exit == 0 && Directory.Exists(dwarfDllOut + ".dSYM")
        ? RunExe(dwarfdump, ["--verify", dwarfDllOut + ".dSYM"])
        : (Exit: -1, Output: "");
    Check(builtDwarfDll.Exit == 0 && verifyDll.Exit == 0,
        $"ncs --platform macos-arm64 --target dll -O0 emits verified libMacDwarf.dylib.dSYM: exit {builtDwarfDll.Exit}, verify {verifyDll.Exit}, verifyOut '{verifyDll.Output.Trim()}'");

    // 5. --platform macos-universal -O0 emits universal fat .dSYM (arm64 + x86_64) passing llvm-dwarfdump --verify.
    var dwarfUniOut = Path.Combine(macDir, "macdwarf-universal");
    var builtDwarfUni = RunNcs("--platform", "macos-universal", "--macos-sdk", sdkDir, "-O0", "-o", dwarfUniOut, macDwarfSrc);
    var uniDwarfBin = Path.Combine(dwarfUniOut + ".dSYM", "Contents", "Resources", "DWARF", "macdwarf-universal");
    var uniFatInfo = builtDwarfUni.Exit == 0 && File.Exists(uniDwarfBin)
        ? RunExe(objdump, ["--macho", "--universal-headers", uniDwarfBin])
        : (Exit: -1, Output: "");
    var verifyUni = builtDwarfUni.Exit == 0 && Directory.Exists(dwarfUniOut + ".dSYM")
        ? RunExe(dwarfdump, ["--verify", dwarfUniOut + ".dSYM"])
        : (Exit: -1, Output: "");
    Check(builtDwarfUni.Exit == 0 && verifyUni.Exit == 0
        && uniFatInfo.Output.Contains("ARM64", StringComparison.Ordinal)
        && uniFatInfo.Output.Contains("X86_64", StringComparison.Ordinal),
        $"ncs --platform macos-universal -O0 emits verified universal fat .dSYM (arm64 + x86_64): exit {builtDwarfUni.Exit}, verify {verifyUni.Exit}, verifyOut '{verifyUni.Output.Trim()}'");

    // macOS Part 11: Native Pascal (npas) cross-compilation on macos-arm64, macos-x64, and macos-universal.
    var pasMacDir = Directory.CreateDirectory(Path.Combine(macDir, "pascal")).FullName;
    var pasRtlDir = Directory.CreateDirectory(Path.Combine(pasMacDir, "rtl")).FullName;
    var srcRtlDir = NativePascal.Helpers.RuntimeLibrary.Folder!;
    foreach (var pasFile in Directory.EnumerateFiles(srcRtlDir, "*.pas"))
        File.Copy(pasFile, Path.Combine(pasRtlDir, Path.GetFileName(pasFile)), overwrite: true);

    var rtlArm = RunNpas("--platform", "macos-arm64", "--build-rtl", "--rtl", pasRtlDir);
    var rtlX64 = RunNpas("--platform", "macos-x64", "--build-rtl", "--rtl", pasRtlDir);
    int armNlibs = Directory.Exists(Path.Combine(pasRtlDir, "macos-arm64"))
        ? Directory.GetFiles(Path.Combine(pasRtlDir, "macos-arm64"), "*.nlib").Length : 0;
    int x64Nlibs = Directory.Exists(Path.Combine(pasRtlDir, "macos-x64"))
        ? Directory.GetFiles(Path.Combine(pasRtlDir, "macos-x64"), "*.nlib").Length : 0;
    Check(rtlArm.Exit == 0 && rtlX64.Exit == 0 && armNlibs >= 40 && x64Nlibs >= 40,
        $"npas --build-rtl compiles cross-platform Pascal RTL for macos-arm64 ({armNlibs} .nlib) and macos-x64 ({x64Nlibs} .nlib): arm={rtlArm.Exit}, x64={rtlX64.Exit}, err='{rtlArm.Error.Trim()}{rtlX64.Error.Trim()}'");

    var macPasSrc = Path.Combine(pasMacDir, "MacPasApp.dpr");
    File.WriteAllText(macPasSrc,
        """
        program MacPasApp;
        uses
          System.SysUtils, System.Classes, System.Generics.Collections, System.Diagnostics, System.DateUtils, System.IOUtils, System.SyncObjs;
        var
          List: TStringList;
          Nums: TList<Integer>;
          Sw: TStopwatch;
          Cs: TCriticalSection;
          Sum: Integer;
        begin
          {$IFNDEF MACOS}
          {$MESSAGE ERROR 'MACOS not defined'}
          {$ENDIF}
          {$IFNDEF POSIX}
          {$MESSAGE ERROR 'POSIX not defined'}
          {$ENDIF}
          {$IFDEF MSWINDOWS}
          {$MESSAGE ERROR 'MSWINDOWS must not be defined on macOS'}
          {$ENDIF}
          Sw := TStopwatch.StartNew;
          List := TStringList.Create;
          Nums := TList<Integer>.Create;
          Cs := TCriticalSection.Create;
          try
            Cs.Enter;
            try
              List.Add(TPath.Combine('/tmp', 'hello.txt'));
              Nums.Add(20);
              Nums.Add(22);
              Sum := Nums[0] + Nums[1];
              WriteLn(Format('%s %d %d', [List[0], Sum, YearsBetween(Now, Now)]));
            finally
              Cs.Leave;
            end;
          finally
            Cs.Free;
            Nums.Free;
            List.Free;
          end;
          Sw.Stop;
          ExitCode := Sum;
        end.
        """);

    foreach (var (platform, expectedCpu, expectCodesign) in new[] { ("macos-arm64", "ARM64", true), ("macos-x64", "X86_64", false) })
    {
        var pasOut = Path.Combine(pasMacDir, $"macpas-{platform}");
        var builtPas = RunNpas("--platform", platform, "--macos-sdk", sdkDir, "--rtl", pasRtlDir, "-O2", "-g", "-o", pasOut, macPasSrc);
        var hdr = builtPas.Exit == 0 && File.Exists(pasOut) ? RunExe(objdump, ["--macho", "--private-headers", pasOut]) : (Exit: -1, Output: "");
        var verifyDsym = builtPas.Exit == 0 && Directory.Exists(pasOut + ".dSYM")
            ? RunExe(dwarfdump, ["--verify", pasOut + ".dSYM"]) : (Exit: -1, Output: "");
        Check(builtPas.Exit == 0 && hdr.Exit == 0
            && hdr.Output.Contains("MH_MAGIC_64", StringComparison.Ordinal)
            && hdr.Output.Contains(expectedCpu, StringComparison.Ordinal)
            && hdr.Output.Contains("/usr/lib/libSystem.B.dylib", StringComparison.Ordinal)
            && !hdr.Output.Contains("kernel32", StringComparison.OrdinalIgnoreCase)
            && (!expectCodesign || hdr.Output.Contains("LC_CODE_SIGNATURE", StringComparison.Ordinal))
            && verifyDsym.Exit == 0,
            $"npas --platform {platform} compiles & links Pascal RTL app + verified .dSYM: exit {builtPas.Exit}, dsym={verifyDsym.Exit}, err='{builtPas.Error.Trim()}'");
    }

    var pasUniOut = Path.Combine(pasMacDir, "macpas-universal");
    var builtPasUni = RunNpas("--platform", "macos-universal", "--macos-sdk", sdkDir, "--rtl", pasRtlDir, "-O2", "-o", pasUniOut, macPasSrc);
    var pasUniInfo = builtPasUni.Exit == 0 && File.Exists(pasUniOut) ? RunExe(objdump, ["--macho", "--universal-headers", pasUniOut]) : (Exit: -1, Output: "");
    Check(builtPasUni.Exit == 0 && pasUniInfo.Exit == 0
        && pasUniInfo.Output.Contains("ARM64", StringComparison.Ordinal)
        && pasUniInfo.Output.Contains("X86_64", StringComparison.Ordinal),
        $"npas --platform macos-universal emits universal fat Mach-O binary: exit {builtPasUni.Exit}, err='{builtPasUni.Error.Trim()}'");

    // Pascal --target dll -> Mach-O .dylib with exported C symbol.
    var pasDllSrc = Path.Combine(pasMacDir, "MacPasLib.dpr");
    File.WriteAllText(pasDllSrc,
        """
        library MacPasLib;
        function pas_add(A, B: Integer): Integer; cdecl;
        begin
          Result := A + B;
        end;
        exports
          pas_add;
        begin
        end.
        """);
    var pasDllOut = Path.Combine(pasMacDir, "libMacPasLib.dylib");
    var builtPasDll = RunNpas("--platform", "macos-arm64", "--target", "dll", "--macos-sdk", sdkDir, "--rtl", pasRtlDir, "-O2", "-o", pasDllOut, pasDllSrc);
    var pasDllTrie = builtPasDll.Exit == 0 && File.Exists(pasDllOut) ? RunExe(objdump, ["--macho", "--exports-trie", pasDllOut]) : (Exit: -1, Output: "");
    var pasDllHdr = builtPasDll.Exit == 0 && File.Exists(pasDllOut) ? RunExe(objdump, ["--macho", "--private-headers", pasDllOut]) : (Exit: -1, Output: "");
    Check(builtPasDll.Exit == 0 && pasDllHdr.Exit == 0
        && pasDllHdr.Output.Contains("DYLIB", StringComparison.Ordinal)
        && pasDllTrie.Output.Contains("_pas_add", StringComparison.Ordinal),
        $"npas --platform macos-arm64 --target dll emits Mach-O .dylib exporting _pas_add: exit {builtPasDll.Exit}, err='{builtPasDll.Error.Trim()}'");

    // Cross-language Pascal unit .nlib + C# program on macos-arm64.
    var pasUnitSrc = Path.Combine(pasMacDir, "MacMath.pas");
    File.WriteAllText(pasUnitSrc,
        """
        unit MacMath;
        interface
        function AddTen(X: Integer): Integer;
        implementation
        function AddTen(X: Integer): Integer;
        begin
          Result := X + 10;
        end;
        end.
        """);
    var pasUnitNlib = Path.Combine(pasMacDir, "MacMath.nlib");
    var builtPasUnit = RunNpas("--platform", "macos-arm64", "--emit-nlib", pasUnitNlib, "--rtl", pasRtlDir, pasUnitSrc);
    var mixedCsSrc = Path.Combine(pasMacDir, "UseMacMath.cs");
    File.WriteAllText(mixedCsSrc,
        """
        using MacMath;
        static class Program
        {
            static int Main() => Unit.AddTen(32);
        }
        """);
    var mixedOut = Path.Combine(pasMacDir, "mixed-macos-arm64");
    var builtMixed = builtPasUnit.Exit == 0
        ? RunNcs("--platform", "macos-arm64", "--macos-sdk", sdkDir, "-l", pasUnitNlib, "--library-path", "NativePascal=" + Path.Combine(pasRtlDir, "macos-arm64"), "-O2", "-o", mixedOut, mixedCsSrc)
        : (Exit: -1, Output: "", Error: "unit failed");
    var mixedHdr = builtMixed.Exit == 0 && File.Exists(mixedOut) ? RunExe(objdump, ["--macho", "--private-headers", mixedOut]) : (Exit: -1, Output: "");
    Check(builtPasUnit.Exit == 0 && builtMixed.Exit == 0 && mixedHdr.Exit == 0
        && mixedHdr.Output.Contains("ARM64", StringComparison.Ordinal)
        && mixedHdr.Output.Contains("/usr/lib/libSystem.B.dylib", StringComparison.Ordinal),
        $"cross-language Pascal .nlib + C# executable builds on macos-arm64: unit={builtPasUnit.Exit}, cs={builtMixed.Exit}, out='{builtMixed.Output.Trim()}', err='{builtPasUnit.Error.Trim()}{builtMixed.Error.Trim()}'");
}

// Prereq P1 (gui-framework-v1.md): public [NativeCounted] attribute, inheritance closure, NlibModifiers.Counted,
// cross-.nlib C# -> C# and C# -> Pascal lifetime & --trace zero-leak checks.
{
    var p1Dir = Path.Combine(work, "prereq-p1-counted");
    Directory.CreateDirectory(p1Dir);

    // 1. Same-module [NativeCounted] class + derived class + deterministic destructor + --trace LiveObjects() == 0.
    var sameModSrc = Path.Combine(p1Dir, "CountedSame.cs");
    File.WriteAllText(sameModSrc,
        """
        using System;

        [NativeCounted]
        class Resource
        {
            public static int Freed;
            public readonly string Tag;
            public Resource(string tag) { Tag = tag; }
            ~Resource() { Freed++; }
        }

        sealed class FontResource : Resource
        {
            public readonly int Size;
            public FontResource(string tag, int size) : base(tag) { Size = size; }
            ~FontResource() { Freed += 10; }
        }

        static class Program
        {
            static void Exercise()
            {
                var f = new FontResource("Segoe" + " UI", 12);
                Resource r = f;
                f.Free(); // safe no-op on counted class
                if (Resource.Freed != 0) throw new Exception("freed early");
                Object.FreeAndNil(ref f); // releases one reference; r still holds it
                if (Resource.Freed != 0) throw new Exception("freed while r alive");
                if (r.Tag != "Segoe UI") throw new Exception("bad tag");
                Object.FreeAndNil(ref r); // last reference gone -> runs ~FontResource + ~Resource
                if (Resource.Freed != 11) throw new Exception("expected 11, got " + Resource.Freed);
            }

            static int Main()
            {
                int before = NativeDiagnostics.LiveObjects();
                Exercise();
                int delta = NativeDiagnostics.LiveObjects() - before;
                Console.WriteLine($"freed={Resource.Freed} delta={delta}");
                return Resource.Freed == 11 && delta == 0 ? 0 : 1;
            }
        }
        """);
    foreach (var (label, extra) in new[] { ("-O0 --trace", new[] { "-O0", "--trace" }), ("-O2", new[] { "-O2" }) })
    {
        var exe = Path.Combine(p1Dir, label.Contains("trace") ? "CountedSameTrace.exe" : "CountedSameO2.exe");
        var built = RunNcs([.. extra, "-o", exe, sameModSrc]);
        var ran = built.Exit == 0 && File.Exists(exe) ? RunExe(exe, []) : (Exit: -1, Output: "");
        Check(built.Exit == 0 && ran.Exit == 0 && ran.Output.Contains("freed=11 delta=0", StringComparison.Ordinal),
            $"P1 same-module [NativeCounted] ({label}): build={built.Exit}, run={ran.Exit}, out='{ran.Output.Trim()}', err='{built.Output.Trim()}{built.Error.Trim()}'");
    }

    // 2. Inheritance closure: [NativeCounted] deriving from an uncounted class is refused.
    var badSrc = Path.Combine(p1Dir, "BadCounted.cs");
    File.WriteAllText(badSrc,
        """
        using System;
        class PlainBase { public int X; }
        [NativeCounted]
        class BadDerived : PlainBase { }
        static class Program { static int Main() => 0; }
        """);
    var badExe = Path.Combine(p1Dir, "BadCounted.exe");
    var builtBad = RunNcs("-o", badExe, badSrc);
    var badText = builtBad.Output + builtBad.Error;
    Check(builtBad.Exit != 0 && badText.Contains("deriving from the uncounted class", StringComparison.Ordinal),
        $"P1 rejects [NativeCounted] deriving from uncounted class: exit={builtBad.Exit}, out='{badText.Trim()}'");

    // 3. Cross-.nlib C# library exposing [NativeCounted] classes -> C# client + Pascal client.
    var libSrc = Path.Combine(p1Dir, "CountedLib.cs");
    File.WriteAllText(libSrc,
        """
        using System;

        namespace CountedLib
        {
            [NativeCounted]
            public class Token
            {
                public static int DestroyCount;
                public readonly int Id;
                public Token(int id) { Id = id; }
                ~Token() { DestroyCount += Id; }
            }

            public sealed class Brush : Token
            {
                public readonly string Name;
                public Brush(int id, string name) : base(id) { Name = name; }
                ~Brush() { DestroyCount += 100; }
            }
        }
        """);
    var libNlib = Path.Combine(p1Dir, "CountedLib.nlib");
    var builtLib = RunNcs("--emit-nlib", libNlib, libSrc);
    var showLib = builtLib.Exit == 0 ? RunNcs("--show-nlib", libNlib) : (Exit: -1, Output: "", Error: "");
    Check(builtLib.Exit == 0 && showLib.Exit == 0
        && showLib.Output.Contains("counted class CountedLib.Token", StringComparison.Ordinal)
        && showLib.Output.Contains("sealed counted class CountedLib.Brush", StringComparison.Ordinal),
        $"P1 --emit-nlib/--show-nlib records NlibModifiers.Counted: build={builtLib.Exit}, show={showLib.Exit}, out='{showLib.Output.Trim()}{builtLib.Output.Trim()}{builtLib.Error.Trim()}'");

    // 3a. C# client consuming CountedLib.nlib (including deriving from CountedLib.Token) under --trace.
    var csClientSrc = Path.Combine(p1Dir, "UseCountedCs.cs");
    File.WriteAllText(csClientSrc,
        """
        using System;
        using CountedLib;

        sealed class ClientToken : Token
        {
            public ClientToken(int id) : base(id) { }
            ~ClientToken() { Token.DestroyCount += 1000; }
        }

        static class Program
        {
            static void Run()
            {
                var b = new Brush(7, "Blue" + "!");
                var c = new ClientToken(3);
                if (b.Id != 7 || b.Name != "Blue!" || c.Id != 3) throw new Exception("bad fields");
                b.Free();
                c.Free();
            }

            static int Main()
            {
                int before = NativeDiagnostics.LiveObjects();
                Run();
                int delta = NativeDiagnostics.LiveObjects() - before;
                Console.WriteLine($"destroyed={Token.DestroyCount} delta={delta}");
                return Token.DestroyCount == 1110 && delta == 0 ? 0 : 1;
            }
        }
        """);
    var csClientExe = Path.Combine(p1Dir, "UseCountedCs.exe");
    var builtCsClient = builtLib.Exit == 0
        ? RunNcs("--trace", "-l", libNlib, "-o", csClientExe, csClientSrc)
        : (Exit: -1, Output: "", Error: "lib failed");
    var ranCsClient = builtCsClient.Exit == 0 && File.Exists(csClientExe) ? RunExe(csClientExe, []) : (Exit: -1, Output: "");
    Check(builtCsClient.Exit == 0 && ranCsClient.Exit == 0 && ranCsClient.Output.Contains("destroyed=1110 delta=0", StringComparison.Ordinal),
        $"P1 cross-.nlib C# -> C# [NativeCounted] (--trace): build={builtCsClient.Exit}, run={ranCsClient.Exit}, out='{ranCsClient.Output.Trim()}', err='{builtCsClient.Output.Trim()}{builtCsClient.Error.Trim()}'");

    // 3b. Native Pascal client consuming CountedLib.nlib (including record field & subclass) under --trace.
    var pasClientSrc = Path.Combine(p1Dir, "UseCountedPas.dpr");
    File.WriteAllText(pasClientSrc,
        """
        program UseCountedPas;
        uses
          CountedLib;

        type
          THolder = record
            B: Brush;
          end;

          TPasToken = class(Token)
          public
            constructor Create(AId: Integer);
          end;

        constructor TPasToken.Create(AId: Integer);
        begin
          inherited Create(AId);
        end;

        procedure Work;
        var
          H: THolder;
          T: TPasToken;
        begin
          H.B := Brush.Create(5, 'Red');
          T := TPasToken.Create(2);
          H.B.Free; // safe no-op on counted C# class
          T.Free;
        end;

        begin
          Work;
          WriteLn('destroyed=', Token.DestroyCount);
        end.
        """);
    var pasClientExe = Path.Combine(p1Dir, "UseCountedPas.exe");
    var builtPasClient = builtLib.Exit == 0
        ? RunNpas("--trace", "-l", libNlib, "-o", pasClientExe, pasClientSrc)
        : (Exit: -1, Output: "", Error: "lib failed");
    var ranPasClient = builtPasClient.Exit == 0 && File.Exists(pasClientExe) ? RunExe(pasClientExe, []) : (Exit: -1, Output: "");
    Check(builtPasClient.Exit == 0 && ranPasClient.Exit == 0 && ranPasClient.Output.Contains("destroyed=107", StringComparison.Ordinal),
        $"P1 cross-.nlib C# -> Pascal [NativeCounted] (--trace): build={builtPasClient.Exit}, run={ranPasClient.Exit}, out='{ranPasClient.Output.Trim()}', err='{builtPasClient.Output.Trim()}{builtPasClient.Error.Trim()}'");
}

// Prereq P2 (gui-framework-v1.md): --win32res and --win32-manifest CLI flags + RT_MANIFEST ordinal ID embedding.
{
    var p2Dir = Path.Combine(work, "prereq-p2-win32res");
    Directory.CreateDirectory(p2Dir);

    var resProbeSrc = Path.Combine(p2Dir, "ResProbe.cs");
    File.WriteAllText(resProbeSrc,
        """
        using System;
        using System.Runtime.InteropServices;
        using System.Text;

        static partial class Program
        {
            [LibraryImport("kernel32.dll", EntryPoint = "FindResourceW")]
            static unsafe extern nint FindResourceW(nint hModule, nint lpName, nint lpType);
            [LibraryImport("kernel32.dll", EntryPoint = "LoadResource")]
            static extern nint LoadResource(nint hModule, nint hResInfo);
            [LibraryImport("kernel32.dll", EntryPoint = "LockResource")]
            static extern unsafe byte* LockResource(nint hResData);
            [LibraryImport("kernel32.dll", EntryPoint = "SizeofResource")]
            static extern uint SizeofResource(nint hModule, nint hResInfo);

            static unsafe string? ReadRes(nint name, nint type)
            {
                nint hr = FindResourceW(0, name, type);
                if (hr == 0) return null;
                uint sz = SizeofResource(0, hr);
                nint hg = LoadResource(0, hr);
                if (hg == 0) return null;
                byte* ptr = LockResource(hg);
                if (ptr == null || sz == 0) return null;
                byte[] buf = new byte[(int)sz];
                for (int i = 0; i < (int)sz; i++) buf[i] = ptr[i];
                return Encoding.UTF8.GetString(buf);
            }

            static unsafe int Main()
            {
                string? manifest = ReadRes((nint)1, (nint)24);
                string customKey = "HELLO";
                string? custom;
                fixed (char* pKey = customKey)
                    custom = ReadRes((nint)pKey, (nint)10);
                Console.WriteLine("MANIFEST=" + (manifest ?? "NONE"));
                Console.WriteLine("CUSTOM=" + (custom ?? "NONE"));
                return 0;
            }
        }
        """);

    // 1. --win32-manifest default + --win32res <custom.res>
    var customResPath = Path.Combine(p2Dir, "custom.res");
    NativeCompiler.Linker.Linker.WriteResourceFile(customResPath, [(10, "HELLO", System.Text.Encoding.UTF8.GetBytes("NativeUI-Res-OK"))]);
    var probeDefaultExe = Path.Combine(p2Dir, "ResProbeDefault.exe");
    var builtDefault = RunNcs("--win32-manifest", "default", "--win32res", customResPath, "-o", probeDefaultExe, resProbeSrc);
    var ranDefault = builtDefault.Exit == 0 && File.Exists(probeDefaultExe) ? RunExe(probeDefaultExe, []) : (Exit: -1, Output: "");
    Check(builtDefault.Exit == 0 && ranDefault.Exit == 0
        && ranDefault.Output.Contains("Microsoft.Windows.Common-Controls", StringComparison.Ordinal)
        && ranDefault.Output.Contains("PerMonitorV2", StringComparison.Ordinal)
        && ranDefault.Output.Contains("CUSTOM=NativeUI-Res-OK", StringComparison.Ordinal),
        $"P2 --win32-manifest default + --win32res embeds RT_MANIFEST #1 and RT_RCDATA: build={builtDefault.Exit}, run={ranDefault.Exit}, out='{ranDefault.Output.Trim()}', err='{builtDefault.Output.Trim()}{builtDefault.Error.Trim()}'");

    // 2. --win32-manifest <custom.xml>
    var customManifestXml = Path.Combine(p2Dir, "custom.manifest");
    File.WriteAllText(customManifestXml, "<?xml version=\"1.0\" encoding=\"UTF-8\"?><assembly xmlns=\"urn:schemas-microsoft-com:asm.v1\" manifestVersion=\"1.0\"><description>CustomGuiApp</description></assembly>");
    var probeCustomExe = Path.Combine(p2Dir, "ResProbeCustom.exe");
    var builtCustom = RunNcs("--win32-manifest", customManifestXml, "-o", probeCustomExe, resProbeSrc);
    var ranCustom = builtCustom.Exit == 0 && File.Exists(probeCustomExe) ? RunExe(probeCustomExe, []) : (Exit: -1, Output: "");
    Check(builtCustom.Exit == 0 && ranCustom.Exit == 0
        && ranCustom.Output.Contains("CustomGuiApp", StringComparison.Ordinal)
        && ranCustom.Output.Contains("CUSTOM=NONE", StringComparison.Ordinal),
        $"P2 --win32-manifest <file> embeds custom XML manifest: build={builtCustom.Exit}, run={ranCustom.Exit}, out='{ranCustom.Output.Trim()}'");

    // 3. Error cases: missing file and macOS target rejection.
    var missingRes = RunNcs("--win32res", Path.Combine(p2Dir, "does-not-exist.res"), "-o", Path.Combine(p2Dir, "Bad1.exe"), resProbeSrc);
    var missingMan = RunNcs("--win32-manifest", Path.Combine(p2Dir, "does-not-exist.xml"), "-o", Path.Combine(p2Dir, "Bad2.exe"), resProbeSrc);
    var macMan = RunNcs("--platform", "macos-arm64", "--win32-manifest", "default", "-o", Path.Combine(p2Dir, "Bad3"), resProbeSrc);
    Check(missingRes.Exit != 0 && (missingRes.Output + missingRes.Error).Contains("--win32res file not found", StringComparison.Ordinal)
        && missingMan.Exit != 0 && (missingMan.Output + missingMan.Error).Contains("--win32-manifest file not found", StringComparison.Ordinal)
        && macMan.Exit == 2 && (macMan.Output + macMan.Error).Contains("only supported when targeting Windows", StringComparison.Ordinal),
        $"P2 rejects missing files and macOS target cleanly: res={missingRes.Exit}, man={missingMan.Exit}, mac={macMan.Exit}");
}

// Prereq P4 (gui-framework-v1.md): Pascal CSharpViews delegates (incl. ref-struct -> var) and multicast Add/Remove events.
{
    var p4Dir = Path.Combine(work, "prereq-p4-events");
    Directory.CreateDirectory(p4Dir);

    var csSrc = Path.Combine(p4Dir, "GuiEventsP4.cs");
    File.WriteAllText(csSrc,
        """
        #nullable enable
        using System;
        namespace GuiEventsP4
        {
            public struct ClosingEvent { public int Reason; public bool Cancel; }
            public delegate void NotifyHandler(Button sender);
            public delegate void ClosingHandler(Button sender, ref ClosingEvent e);
            public delegate void IdleHandler();
            public class Button
            {
                public static event IdleHandler? Idle;
                public event NotifyHandler? Click;
                public event ClosingHandler? Closing;
                public static void FireIdle() => Idle?.Invoke();
                public void FireClick() => Click?.Invoke(this);
                public bool FireClosing(int reason)
                {
                    var e = new ClosingEvent { Reason = reason, Cancel = false };
                    Closing?.Invoke(this, ref e);
                    return e.Cancel;
                }
                public void RunCallback(NotifyHandler handler) => handler(this);
            }
        }
        """);
    var pasSrc = Path.Combine(p4Dir, "UseGuiEventsP4.dpr");
    File.WriteAllText(pasSrc,
        """
        program UseGuiEventsP4;
        uses GuiEventsP4;
        type
          TApp = class
          public
            Clicks, Idles, LastReason: Integer;
            procedure OnIdle;
            procedure OnClick1(Sender: Button);
            procedure OnClick2(Sender: Button);
            procedure OnClosing(Sender: Button; var E: ClosingEvent);
          end;
        procedure TApp.OnIdle; begin Idles := Idles + 1; end;
        procedure TApp.OnClick1(Sender: Button); begin Clicks := Clicks + 1; end;
        procedure TApp.OnClick2(Sender: Button); begin Clicks := Clicks + 10; end;
        procedure TApp.OnClosing(Sender: Button; var E: ClosingEvent);
        begin
          LastReason := E.Reason;
          if E.Reason = 7 then E.Cancel := True;
        end;
        var App: TApp; Btn: Button; C1, C2: Boolean;
        begin
          App := TApp.Create;
          Btn := Button.Create;
          Button.AddIdle(App.OnIdle);
          Button.FireIdle;
          Button.RemoveIdle(App.OnIdle);
          Button.FireIdle;
          Btn.AddClick(App.OnClick1);
          Btn.AddClick(App.OnClick2);
          Btn.FireClick;
          Btn.RemoveClick(App.OnClick1);
          Btn.FireClick;
          Btn.RunCallback(App.OnClick1);
          Btn.AddClosing(App.OnClosing);
          C1 := Btn.FireClosing(3);
          C2 := Btn.FireClosing(7);
          WriteLn('idles=', App.Idles, ' clicks=', App.Clicks, ' reason=', App.LastReason, ' c1=', C1, ' c2=', C2);
          Btn.Free;
          App.Free;
        end.
        """);

    var libNlib = Path.Combine(p4Dir, "GuiEventsP4.nlib");
    var builtLib = RunNcs("--emit-nlib", libNlib, csSrc);
    var pasExe = Path.Combine(p4Dir, "UseGuiEventsP4.exe");
    var builtPas = builtLib.Exit == 0
        ? RunNpas("--trace", "-l", libNlib, "-o", pasExe, pasSrc)
        : (Exit: -1, Output: "", Error: "lib failed");
    var ranPas = builtPas.Exit == 0 && File.Exists(pasExe) ? RunExe(pasExe, []) : (Exit: -1, Output: "");
    Check(builtLib.Exit == 0 && builtPas.Exit == 0 && ranPas.Exit == 0
        && ranPas.Output.Contains("idles=1 clicks=22 reason=7 c1=FALSE c2=TRUE", StringComparison.Ordinal),
        $"P4 Pascal CSharpViews delegates and multicast ref-struct events (--trace): lib={builtLib.Exit}, pas={builtPas.Exit}, run={ranPas.Exit}, out='{ranPas.Output.Trim()}', err='{builtPas.Output.Trim()}{builtPas.Error.Trim()}'");
}

// Target Win-Arm64 Part 1: TargetDescription.WindowsArm64, CLI validation, automatic ARM64/CPUARM64 defines, and .nlib emission.
{
    var waDir = Directory.CreateDirectory(Path.Combine(work, "win-arm64-p1")).FullName;
    var parsed = TargetDescription.ParsePlatform("win-arm64");
    Check(parsed == TargetDescription.WindowsArm64
        && parsed.Triple == "aarch64-pc-windows-msvc"
        && parsed.Os == TargetOs.Windows
        && parsed.Arch == TargetArch.Arm64
        && parsed.Format == ObjectFormat.Coff
        && parsed.Exceptions == TargetExceptionModel.WindowsSeh
        && parsed.Abi == CallingAbi.Aapcs64
        && parsed.Cpu == "generic"
        && parsed.Platform == "win-arm64",
        $"TargetDescription.ParsePlatform(\"win-arm64\") produces WindowsArm64 ({parsed})");

    var csArmSrc = Path.Combine(waDir, "WinArm64Defines.cs");
    File.WriteAllText(csArmSrc, """
        public static class WinArm64Check
        {
            public static int Kind()
            {
        #if ARM64 && !MACOS
                return 64;
        #else
                #error expected ARM64 and !MACOS for win-arm64
        #endif
            }
        }
        """);
    var winArmMacVer = RunNcs("--platform", "win-arm64", "--macos-version", "14.0", csArmSrc);
    Check(winArmMacVer.Exit == 2 && winArmMacVer.Error.Contains("--macos-version is only supported when targeting macOS", StringComparison.Ordinal),
        $"ncs refuses --macos-version when targeting win-arm64 (exit 2): exit {winArmMacVer.Exit}, err '{winArmMacVer.Error.Trim()}'");

    var csArmNlib = Path.Combine(waDir, "WinArm64Defines.nlib");
    var builtCsNlib = RunNcs("--platform", "win-arm64", "--emit-nlib", csArmNlib, csArmSrc);
    Check(builtCsNlib.Exit == 0 && File.Exists(csArmNlib),
        $"ncs --platform win-arm64 --emit-nlib defines ARM64 and not MACOS: exit {builtCsNlib.Exit}, out '{builtCsNlib.Output.Trim()}'");

    var pasArmSrc = Path.Combine(waDir, "WinArm64Unit.pas");
    File.WriteAllText(pasArmSrc, """
        unit WinArm64Unit;
        interface
        function Kind: Integer;
        implementation
        function Kind: Integer;
        begin
        {$IF DEFINED(MSWINDOWS) and DEFINED(WIN64) and DEFINED(CPUARM64) and DEFINED(CPU64BITS) and not DEFINED(CPUX64) and not DEFINED(MACOS)}
          Result := 64;
        {$ELSE}
          {$MESSAGE FATAL 'expected MSWINDOWS/WIN64/CPUARM64/CPU64BITS without CPUX64/MACOS for win-arm64'}
        {$IFEND}
        end;
        end.
        """);
    var pasArmNlib = Path.Combine(waDir, "WinArm64Unit.nlib");
    var builtPasNlib = RunNpas("--platform", "win-arm64", "--emit-nlib", pasArmNlib, pasArmSrc);
    Check(builtPasNlib.Exit == 0 && File.Exists(pasArmNlib),
        $"npas --platform win-arm64 --emit-nlib defines MSWINDOWS/WIN64/CPUARM64/CPU64BITS: exit {builtPasNlib.Exit}, out '{builtPasNlib.Output.Trim()}'");

    // Target Win-Arm64 Part 2: cross-compile full C# EXE (console, FMA, large-stack __chkstk, SEH, fault conversion,
    // RuntimeInformation.ProcessArchitecture) at -O0 (with CodeView PDB) and -O2, plus --target dll and --shared-core,
    // verifying PE32+ IMAGE_FILE_MACHINE_ARM64 (0xAA64), COFF imports, and ARM64 .pdata/.xdata unwind tables.
    var readobj = Path.Combine(NativeCompiler.Llvm.Toolchain.LlvmBin, "llvm-readobj.exe");
    var fullArmSrc = Path.Combine(waDir, "WinArm64Full.cs");
    File.WriteAllText(fullArmSrc, """
        using System;
        using System.Runtime.InteropServices;

        static unsafe class Program
        {
            static int ProbeBigStack(int seed)
            {
                byte* buf = stackalloc byte[16384];
                buf[0] = (byte)seed;
                buf[16383] = (byte)(seed + 1);
                return buf[0] + buf[16383];
            }

            static int CheckSeh(int v)
            {
                int state = 0;
                try
                {
                    if (v < 0) throw new InvalidOperationException("neg");
                    return v;
                }
                catch (InvalidOperationException ex) when (ex.Message.Length > 0)
                {
                    state = 7;
                }
                finally
                {
                    state += 1;
                }
                return state;
            }

            static int CheckFault(int* p)
            {
                try
                {
                    return *p;
                }
                catch (NullReferenceException)
                {
                    return 99;
                }
            }

            static int Main()
            {
                double fma = Math.FusedMultiplyAdd(2.5, 4.0, 1.5);
                var arch = RuntimeInformation.ProcessArchitecture;
                int s = ProbeBigStack(3) + CheckSeh(-1) + CheckFault(null);
                Console.WriteLine($"{arch}:{fma}:{s}");
                return 0;
            }
        }
        """);

    foreach (var opt in new[] { "-O0", "-O2" })
    {
        var armExe = Path.Combine(waDir, $"WinArm64Full{opt}.exe");
        var armPdb = Path.ChangeExtension(armExe, ".pdb");
        var built = RunNcs("--platform", "win-arm64", opt, "-o", armExe, fullArmSrc);
        var hdrs = built.Exit == 0 && File.Exists(armExe) ? RunExe(readobj, ["--file-headers", "--coff-imports", "--unwind", armExe]) : (Exit: -1, Output: "");
        Check(built.Exit == 0 && File.Exists(armExe) && hdrs.Exit == 0
            && hdrs.Output.Contains("Format: COFF-ARM64", StringComparison.Ordinal)
            && hdrs.Output.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal)
            && hdrs.Output.Contains("kernel32.dll", StringComparison.OrdinalIgnoreCase)
            && hdrs.Output.Contains("ntdll.dll", StringComparison.OrdinalIgnoreCase)
            && hdrs.Output.Contains("__C_specific_handler", StringComparison.Ordinal)
            && hdrs.Output.Contains("RuntimeFunction", StringComparison.Ordinal)
            && File.Exists(armPdb) == (opt == "-O0"),
            $"ncs --platform win-arm64 {opt} emits PE32+ ARM64 EXE with SEH/unwind and default PDB={opt == "-O0"}: exit {built.Exit}, out '{built.Output.Trim()}', err '{built.Error.Trim()}'");
    }

    var armDllSrc = Path.Combine(waDir, "WinArm64Export.cs");
    File.WriteAllText(armDllSrc, """
        using System.Runtime.InteropServices;
        public static class Exports
        {
            [UnmanagedCallersOnly(EntryPoint = "add_arm64")]
            public static int Add(int a, int b) => a + b;
        }
        """);
    var armDll = Path.Combine(waDir, "WinArm64Export.dll");
    var builtDll = RunNcs("--platform", "win-arm64", "--target", "dll", "-O2", "-o", armDll, armDllSrc);
    var dllInfo = builtDll.Exit == 0 && File.Exists(armDll) ? RunExe(readobj, ["--file-headers", "--coff-exports", armDll]) : (Exit: -1, Output: "");
    Check(builtDll.Exit == 0 && File.Exists(armDll) && File.Exists(Path.ChangeExtension(armDll, ".lib")) && dllInfo.Exit == 0
        && dllInfo.Output.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal)
        && dllInfo.Output.Contains("Name: add_arm64", StringComparison.Ordinal),
        $"ncs --platform win-arm64 --target dll emits ARM64 DLL, .lib, and add_arm64 export: exit {builtDll.Exit}, out '{builtDll.Output.Trim()}'");

    var armCoreDir = Directory.CreateDirectory(Path.Combine(waDir, "shared-core")).FullName;
    var armCoreDll = Path.Combine(armCoreDir, "NativeCore.dll");
    var builtCore = RunNcs("--platform", "win-arm64", "--emit-core-dll", armCoreDll);
    var armClientExe = Path.Combine(armCoreDir, "WinArm64Client.exe");
    var builtClient = builtCore.Exit == 0
        ? RunNcs("--platform", "win-arm64", "--shared-core", armCoreDir, "-O2", "-o", armClientExe, fullArmSrc)
        : (Exit: -1, Output: "", Error: "core failed");
    var coreInfo = builtCore.Exit == 0 && File.Exists(armCoreDll) ? RunExe(readobj, ["--file-headers", armCoreDll]) : (Exit: -1, Output: "");
    var clientInfo = builtClient.Exit == 0 && File.Exists(armClientExe) ? RunExe(readobj, ["--file-headers", "--coff-imports", armClientExe]) : (Exit: -1, Output: "");
    Check(builtCore.Exit == 0 && builtClient.Exit == 0
        && coreInfo.Output.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal)
        && clientInfo.Output.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal)
        && clientInfo.Output.Contains("NativeCore.dll", StringComparison.OrdinalIgnoreCase),
        $"ncs --platform win-arm64 --emit-core-dll + --shared-core emits ARM64 NativeCore.dll and client EXE: core={builtCore.Exit}, client={builtClient.Exit}, out '{builtCore.Output.Trim()} {builtClient.Output.Trim()}'");

    // Target Win-Arm64 Part 3: npas --build-rtl --platform win-arm64 (all 67 Windows RTL/Winapi .nlibs into rtl\win-arm64\),
    // win-arm64 Pascal EXE & DLL, and mixed C#+Pascal ncp EXE.
    var armRtlDir = Directory.CreateDirectory(Path.Combine(waDir, "rtl-stage")).FullName;
    foreach (var pasUnit in Directory.EnumerateFiles(Path.Combine(root.FullName, "src", "frontends", "pascal", "NativePascal.Helpers", "Units"), "*.pas"))
        File.Copy(pasUnit, Path.Combine(armRtlDir, Path.GetFileName(pasUnit)), overwrite: true);
    var builtArmRtl = RunNpas("--platform", "win-arm64", "--build-rtl", "--rtl", armRtlDir, "--library-path", armCoreDir);
    var armRtlSubdir = Path.Combine(armRtlDir, "win-arm64");
    var pasCount = Directory.GetFiles(armRtlDir, "*.pas").Length;
    var nlibCount = Directory.Exists(armRtlSubdir) ? Directory.GetFiles(armRtlSubdir, "*.nlib").Length : 0;
    Check(builtArmRtl.Exit == 0 && nlibCount == pasCount && pasCount >= 67,
        $"npas --platform win-arm64 --build-rtl builds all {pasCount} Windows RTL/Winapi .nlibs into rtl\\win-arm64\\: exit {builtArmRtl.Exit}, wrote {nlibCount}, out '{builtArmRtl.Output.Trim()}'");

    var pasArmExeSrc = Path.Combine(waDir, "WinArm64App.dpr");
    File.WriteAllText(pasArmExeSrc, """
        program WinArm64App;
        uses System.SysUtils, System.Classes, System.Math, Winapi.Windows;
        var
          L: TStringList;
        begin
          L := TStringList.Create;
          try
            L.Add('Arch=' + IntToStr(Ord(TOSVersion.Architecture)));
            L.Add('Cos=' + FloatToStr(Cos(0.0)));
            WriteLn(L.Text);
          finally
            L.Free;
          end;
        end.
        """);
    var pasArmExe = Path.Combine(waDir, "WinArm64App.exe");
    var builtPasExe = RunNpas("--platform", "win-arm64", "--rtl", armRtlDir, "--library-path", armCoreDir, "-O2", "-o", pasArmExe, pasArmExeSrc);
    var pasExeInfo = builtPasExe.Exit == 0 && File.Exists(pasArmExe) ? RunExe(readobj, ["--file-headers", "--coff-imports", "--unwind", pasArmExe]) : (Exit: -1, Output: "");
    Check(builtPasExe.Exit == 0 && pasExeInfo.Exit == 0
        && pasExeInfo.Output.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal)
        && pasExeInfo.Output.Contains("kernel32.dll", StringComparison.OrdinalIgnoreCase)
        && pasExeInfo.Output.Contains("RuntimeFunction", StringComparison.Ordinal),
        $"npas --platform win-arm64 compiles Windows Pascal EXE with RTL/Winapi and unwind: exit {builtPasExe.Exit}, out '{builtPasExe.Output.Trim()}'");

    var pasArmDllSrc = Path.Combine(waDir, "WinArm64PasLib.dpr");
    File.WriteAllText(pasArmDllSrc, """
        library WinArm64PasLib;
        function MulArm64(A, B: Integer): Integer; stdcall;
        begin
          Result := A * B;
        end;
        exports MulArm64 name 'mul_arm64';
        begin
        end.
        """);
    var pasArmDll = Path.Combine(waDir, "WinArm64PasLib.dll");
    var builtPasDll = RunNpas("--platform", "win-arm64", "--rtl", armRtlDir, "-O2", "-o", pasArmDll, pasArmDllSrc);
    var pasDllInfo = builtPasDll.Exit == 0 && File.Exists(pasArmDll) ? RunExe(readobj, ["--file-headers", "--coff-exports", pasArmDll]) : (Exit: -1, Output: "");
    Check(builtPasDll.Exit == 0 && pasDllInfo.Exit == 0
        && pasDllInfo.Output.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal)
        && pasDllInfo.Output.Contains("Name: mul_arm64", StringComparison.Ordinal),
        $"npas --platform win-arm64 compiles Pascal DLL exporting mul_arm64: exit {builtPasDll.Exit}, out '{builtPasDll.Output.Trim()}'");

    var mixedPasSrc = Path.Combine(waDir, "MixedArm64Helper.pas");
    File.WriteAllText(mixedPasSrc, """
        unit MixedArm64Helper;
        interface
        function Triple(X: Integer): Integer;
        implementation
        function Triple(X: Integer): Integer;
        begin
          Result := X * 3;
        end;
        end.
        """);
    var mixedCsSrc = Path.Combine(waDir, "MixedArm64Main.cs");
    File.WriteAllText(mixedCsSrc, """
        using System;
        static class Program
        {
            static int Main()
            {
                Console.WriteLine(MixedArm64Helper.Unit.Triple(14));
                return 0;
            }
        }
        """);
    var mixedArmExe = Path.Combine(waDir, "MixedArm64.exe");
    var builtMixed = RunNcp("--platform", "win-arm64", "--rtl", armRtlDir, "-O2", "-o", mixedArmExe, mixedPasSrc, mixedCsSrc);
    var mixedInfo = builtMixed.Exit == 0 && File.Exists(mixedArmExe) ? RunExe(readobj, ["--file-headers", mixedArmExe]) : (Exit: -1, Output: "");
    Check(builtMixed.Exit == 0 && mixedInfo.Exit == 0
        && mixedInfo.Output.Contains("IMAGE_FILE_MACHINE_ARM64 (0xAA64)", StringComparison.Ordinal),
        $"ncp --platform win-arm64 compiles mixed C#+Pascal EXE: exit {builtMixed.Exit}, out '{builtMixed.Output.Trim()}'");

    // Part 5: ncs --emit-core --for-compiler <path> validates missing target and stamps NativeCore.nlib + CoreMath.nlib
    // with the target native compiler's exact content hash (ncs.exe + NativeCompiler.Platform.dll + NativeCore.dll).
    var missingCompilerEmit = RunNcs("--platform", "win-arm64", "--emit-core", Path.Combine(waDir, "missing-core.nlib"), "--for-compiler", Path.Combine(waDir, "does-not-exist-ncs.exe"));
    Check(missingCompilerEmit.Exit == 1 && missingCompilerEmit.Output.Contains("Could not find the target compiler", StringComparison.Ordinal),
        $"ncs --emit-core --for-compiler rejects missing file cleanly: exit {missingCompilerEmit.Exit}, out '{missingCompilerEmit.Output.Trim()}'");

    var targetCompDir = Directory.CreateDirectory(Path.Combine(waDir, "for-compiler-target")).FullName;
    var targetNcs = Path.Combine(targetCompDir, "ncs.exe");
    var targetPlat = Path.Combine(targetCompDir, "NativeCompiler.Platform.dll");
    var targetCore = Path.Combine(targetCompDir, "NativeCore.dll");
    File.Copy(armClientExe, targetNcs, overwrite: true);
    File.Copy(armDll, targetPlat, overwrite: true);
    File.Copy(armCoreDll, targetCore, overwrite: true);
    var crossCoreOutDir = Directory.CreateDirectory(Path.Combine(waDir, "for-compiler-out")).FullName;
    var crossCoreNlib = Path.Combine(crossCoreOutDir, "NativeCore.nlib");
    var crossMathNlib = Path.Combine(crossCoreOutDir, "CoreMath.nlib");
    var emittedCrossCore = RunNcs("--platform", "win-arm64", "--emit-core", crossCoreNlib, "--for-compiler", targetNcs);
    var expectedWriter = new NativeCompiler.Hnir.HnirBinary.Writer();
    expectedWriter.String("native-csharp compiler by content");
    expectedWriter.String(NativeCompiler.Linker.LinkStamps.ContentHash(targetNcs));
    expectedWriter.String(NativeCompiler.Linker.LinkStamps.ContentHash(targetPlat));
    expectedWriter.String(NativeCompiler.Linker.LinkStamps.ContentHash(targetCore));
    var expectedCompilerHash = Nlib.Hex(System.Security.Cryptography.SHA256.HashData(expectedWriter.ToArray()));
    string? actualCoreCompilerHash = null, actualMathCompilerHash = null;
    bool coreHasArm64Define = false;
    if (emittedCrossCore.Exit == 0 && File.Exists(crossCoreNlib) && File.Exists(crossMathNlib))
    {
        using var coreReader = NlibReader.Open(crossCoreNlib);
        actualCoreCompilerHash = coreReader.Manifest.Dependencies.FirstOrDefault(d => d.Name == "compiler")?.Hash;
        coreHasArm64Define = coreReader.Manifest.Defines.Contains("ARM64");
        using var mathReader = NlibReader.Open(crossMathNlib);
        actualMathCompilerHash = mathReader.Manifest.Dependencies.FirstOrDefault(d => d.Name == "compiler")?.Hash;
    }
    Check(emittedCrossCore.Exit == 0 && coreHasArm64Define
        && actualCoreCompilerHash == expectedCompilerHash
        && actualMathCompilerHash == expectedCompilerHash,
        $"ncs --platform win-arm64 --emit-core --for-compiler stamps NativeCore.nlib and CoreMath.nlib with target compiler hash + ARM64 define: exit {emittedCrossCore.Exit}, arm64={coreHasArm64Define}, coreMatch={actualCoreCompilerHash == expectedCompilerHash}, mathMatch={actualMathCompilerHash == expectedCompilerHash}");
}

// Target Linux Part 1: TargetDescription.LinuxX64/LinuxArm64, CLI validation, automatic LINUX/UNIX/POSIX/X64/ARM64 defines,
// ELF PIE executable and shared object (.so) linking with ld.lld, and live WSL2 execution (x64 native + arm64 via qemu-aarch64).
{
    var lxDir = Directory.CreateDirectory(Path.Combine(work, "linux-p1")).FullName;
    var parsedX64 = TargetDescription.ParsePlatform("linux-x64");
    Check(parsedX64 == TargetDescription.LinuxX64
        && parsedX64.Triple == "x86_64-unknown-linux-gnu"
        && parsedX64.Os == TargetOs.Linux
        && parsedX64.Arch == TargetArch.X64
        && parsedX64.Format == ObjectFormat.Elf
        && parsedX64.Exceptions == TargetExceptionModel.ItaniumDwarf
        && parsedX64.Abi == CallingAbi.SysVAmd64
        && parsedX64.Cpu == "x86-64"
        && parsedX64.Platform == "linux-x64",
        $"TargetDescription.ParsePlatform(\"linux-x64\") produces LinuxX64 ({parsedX64})");

    var parsedArm64 = TargetDescription.ParsePlatform("linux-arm64");
    Check(parsedArm64 == TargetDescription.LinuxArm64
        && parsedArm64.Triple == "aarch64-unknown-linux-gnu"
        && parsedArm64.Os == TargetOs.Linux
        && parsedArm64.Arch == TargetArch.Arm64
        && parsedArm64.Format == ObjectFormat.Elf
        && parsedArm64.Exceptions == TargetExceptionModel.ItaniumDwarf
        && parsedArm64.Abi == CallingAbi.Aapcs64
        && parsedArm64.Cpu == "generic"
        && parsedArm64.Platform == "linux-arm64",
        $"TargetDescription.ParsePlatform(\"linux-arm64\") produces LinuxArm64 ({parsedArm64})");

    var linuxSrc = Path.Combine(lxDir, "LinuxHello.cs");
    File.WriteAllText(linuxSrc, """
        struct Pair
        {
            public long A;
            public long B;
            public long Sum() => A + B;
        }

        static class Program
        {
            static Pair MakePair(long x, long y) => new Pair { A = x, B = y };

            static int Main()
            {
        #if LINUX && UNIX && POSIX && X64 && !MACOS
                var p = MakePair(19, 23);
                return (int)p.Sum();
        #elif LINUX && UNIX && POSIX && ARM64 && !MACOS
                var p = MakePair(20, 22);
                return (int)p.Sum();
        #else
                #error expected LINUX && UNIX && POSIX && (X64 || ARM64) && !MACOS
        #endif
            }
        }
        """);

    // CLI flag rejection checks (exit code 2).
    var badSub = RunNcs("--platform", "linux-x64", "--subsystem", "windows", linuxSrc);
    Check(badSub.Exit == 2 && badSub.Error.Contains("--subsystem is only supported when targeting Windows", StringComparison.Ordinal),
        $"ncs refuses --subsystem on linux-x64 (exit 2): exit {badSub.Exit}, err '{badSub.Error.Trim()}'");
    var badMan = RunNcs("--platform", "linux-x64", "--win32-manifest", "default", linuxSrc);
    Check(badMan.Exit == 2 && badMan.Error.Contains("--win32res and --win32-manifest are only supported when targeting Windows", StringComparison.Ordinal),
        $"ncs refuses --win32-manifest on linux-x64 (exit 2): exit {badMan.Exit}, err '{badMan.Error.Trim()}'");
    var badMacVer = RunNcs("--platform", "linux-x64", "--macos-version", "14.0", linuxSrc);
    Check(badMacVer.Exit == 2 && badMacVer.Error.Contains("--macos-version is only supported when targeting macOS", StringComparison.Ordinal),
        $"ncs refuses --macos-version on linux-x64 (exit 2): exit {badMacVer.Exit}, err '{badMacVer.Error.Trim()}'");
    var badMacSdk = RunNcs("--platform", "linux-x64", "--macos-sdk", lxDir, linuxSrc);
    Check(badMacSdk.Exit == 2 && badMacSdk.Error.Contains("--macos-sdk is only supported when targeting macOS", StringComparison.Ordinal),
        $"ncs refuses --macos-sdk on linux-x64 (exit 2): exit {badMacSdk.Exit}, err '{badMacSdk.Error.Trim()}'");
    var badSysroot = RunNcs("--platform", "win-x64", "--linux-sysroot", lxDir, linuxSrc);
    Check(badSysroot.Exit == 2 && badSysroot.Error.Contains("--linux-sysroot is only supported when targeting Linux", StringComparison.Ordinal),
        $"ncs refuses --linux-sysroot on win-x64 (exit 2): exit {badSysroot.Exit}, err '{badSysroot.Error.Trim()}'");

    // .nlib emission verifies automatic defines on both architectures.
    foreach (var plat in new[] { "linux-x64", "linux-arm64" })
    {
        var nlib = Path.Combine(lxDir, $"LinuxDefines-{plat}.nlib");
        var built = RunNcs("--platform", plat, "--emit-nlib", nlib, linuxSrc);
        Check(built.Exit == 0 && File.Exists(nlib),
            $"ncs --platform {plat} --emit-nlib defines LINUX/UNIX/POSIX/{(plat == "linux-arm64" ? "ARM64" : "X64")}: exit {built.Exit}, out '{built.Output.Trim()}'");
    }

    // ELF linking + llvm-readelf inspection + live WSL2 execution when sysroots are staged.
    var readelf = NativeCompiler.Llvm.Toolchain.LlvmReadelf;
    var linuxToolExe = Path.Combine(root.FullName, "tools", "Linux", "bin", "Release", "net10.0",
        OperatingSystem.IsWindows() ? "Linux.exe" : "Linux");
    var hasWsl = OperatingSystem.IsWindows() && File.Exists(linuxToolExe) && RunExe(linuxToolExe, ["check-wsl"]).Exit == 0;

    foreach (var (plat, arch, machine, expectedOut) in new[]
    {
        ("linux-x64", "x64", "Advanced Micro Devices X86-64", "Linux-x64!\n"),
        ("linux-arm64", "arm64", "AArch64", "Linux-arm64!\n"),
    })
    {
        var isArm64 = arch == "arm64";
        if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;

        var exePath = Path.Combine(lxDir, $"hello-{arch}-O2");
        var built = RunNcs("--platform", plat, "-O2", "-o", exePath, linuxSrc);
        var elfInfo = built.Exit == 0 && File.Exists(exePath) ? RunExe(readelf, ["-h", "-d", exePath]) : (Exit: -1, Output: "");
        Check(built.Exit == 0 && File.Exists(exePath) && elfInfo.Exit == 0
            && elfInfo.Output.Contains("Type:", StringComparison.Ordinal) && elfInfo.Output.Contains("DYN", StringComparison.Ordinal)
            && elfInfo.Output.Contains(machine, StringComparison.Ordinal)
            && elfInfo.Output.Contains("[$ORIGIN]", StringComparison.Ordinal)
            && elfInfo.Output.Contains("[libc.so.6]", StringComparison.Ordinal),
            $"ncs --platform {plat} -O2 emits ELF PIE executable with $ORIGIN RUNPATH and libc.so.6: exit {built.Exit}, out '{built.Output.Trim()}'");

        if (hasWsl && built.Exit == 0)
        {
            var ran = RunExe(linuxToolExe, ["run", "--arch", arch, exePath]);
            Check(ran.Exit == 42 && ran.Output == "",
                $"WSL2 execution of {plat} -O2 returns exit 42: exit {ran.Exit}, out '{ran.Output}'");
        }

        // Direct HNIR -> ELF PIE executable calling libc write(1, ...) at -O0 and -O2 to verify C ABI stdout I/O in WSL2.
        foreach (var opt in new[] { false, true })
        {
            var optLabel = opt ? "O2" : "O0";
            var msgBytes = System.Text.Encoding.UTF8.GetBytes(expectedOut);
            var hnirMod = new NativeCompiler.Hnir.Module($"LinuxWrite_{arch}_{optLabel}", "test", new NativeCompiler.Hnir.ContractVersion(1, 0),
                [NativeCompiler.Hnir.Capabilities.GlobalData], [], [], [],
                [
                    new NativeCompiler.Hnir.Function("libc.write", NativeCompiler.Hnir.FunctionKind.Static, null,
                        [new NativeCompiler.Hnir.Parameter("fd", NativeCompiler.Hnir.HType.I32),
                         new NativeCompiler.Hnir.Parameter("buf", new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.U8)),
                         new NativeCompiler.Hnir.Parameter("count", NativeCompiler.Hnir.HType.I64)],
                        NativeCompiler.Hnir.HType.I64, [], NativeCompiler.Hnir.Block.Of())
                    {
                        ImportLibrary = "libc",
                        ImportName = "write",
                    },
                    new NativeCompiler.Hnir.Function("Main", NativeCompiler.Hnir.FunctionKind.Static, null, [],
                        NativeCompiler.Hnir.HType.I32, [],
                        NativeCompiler.Hnir.Block.Of(
                            new NativeCompiler.Hnir.ExprStmt(new NativeCompiler.Hnir.Call("libc.write",
                            [
                                new NativeCompiler.Hnir.Const(1, NativeCompiler.Hnir.HType.I32),
                                new NativeCompiler.Hnir.AddressOf(new NativeCompiler.Hnir.GlobalRef("msg")),
                                new NativeCompiler.Hnir.Const((long)msgBytes.Length, NativeCompiler.Hnir.HType.I64),
                            ])),
                            new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(42, NativeCompiler.Hnir.HType.I32)))),
                ])
            {
                Globals =
                [
                    new NativeCompiler.Hnir.Global("msg", new NativeCompiler.Hnir.FixedBufferType(NativeCompiler.Hnir.HType.U8, msgBytes.Length))
                    {
                        Data = [.. msgBytes],
                        ReadOnly = true,
                    },
                ],
                EntryPoint = "Main",
            };
            var targetDesc = isArm64 ? TargetDescription.LinuxArm64 : TargetDescription.LinuxX64;
            var objPath = Path.Combine(lxDir, $"write-{arch}-{optLabel}.o");
            var writeExe = Path.Combine(lxDir, $"write-{arch}-{optLabel}");
            var (objs, errs) = NativeCompiler.Llvm.Backend.EmitObjects(hnirMod, objPath, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = targetDesc.Triple,
                TargetCpu = targetDesc.Cpu,
                EntrySymbol = "main",
                Optimize = opt,
            });
            var linked = errs.IsEmpty
                ? Linker.LinkElfExecutable(objs, writeExe, isArm64, imports: [("libc", "write")])
                : new LinkResult(false, string.Join("; ", errs));
            Check(errs.IsEmpty && linked.Succeeded && File.Exists(writeExe),
                $"HNIR -> ELF PIE libc write(1, ...) links for {plat} -{optLabel}: errs={errs.Length}, link='{linked.Output}'");
            if (hasWsl && linked.Succeeded)
            {
                var ran = RunExe(linuxToolExe, ["run", "--arch", arch, writeExe]);
                Check(ran.Exit == 42 && ran.Output == expectedOut,
                    $"WSL2 execution of HNIR libc write(1, ...) on {plat} -{optLabel} writes '{expectedOut.Trim()}' and exits 42: exit {ran.Exit}, out '{ran.Output}'");
            }
        }

        // Shared object (--target dll) with default lib*.so naming, DT_SONAME, and C export via --version-script.
        var soSrc = Path.Combine(lxDir, $"LinuxExport-{arch}.cs");
        File.WriteAllText(soSrc, """
            using System.Runtime.InteropServices;
            public static class Exports
            {
                [UnmanagedCallersOnly(EntryPoint = "add_linux")]
                public static int Add(int a, int b) => a + b;
            }
            """);
        var expectedSo = Path.Combine(lxDir, $"libLinuxExport-{arch}.so");
        var builtSo = RunNcs("--platform", plat, "--target", "dll", "-O2", soSrc);
        var soInfo = builtSo.Exit == 0 && File.Exists(expectedSo) ? RunExe(readelf, ["-h", "-d", "--dyn-syms", expectedSo]) : (Exit: -1, Output: "");
        Check(builtSo.Exit == 0 && File.Exists(expectedSo) && soInfo.Exit == 0
            && soInfo.Output.Contains(machine, StringComparison.Ordinal)
            && soInfo.Output.Contains($"[libLinuxExport-{arch}.so]", StringComparison.Ordinal)
            && soInfo.Output.Contains("add_linux", StringComparison.Ordinal),
            $"ncs --platform {plat} --target dll emits default lib*.so with DT_SONAME and add_linux export: exit {builtSo.Exit}, out '{builtSo.Output.Trim()}'");
    }
}

// Target Linux Part 2: Linux POSIX runtime kernel (TickCount/CLOCK_MONOTONIC, ProcessorCount/sysconf(84),
// StackAvailable/pthread_getattr_np, Committed/proc-self-statm, ModulePath/proc-self-exe, futex locks,
// mmap/mprotect/munmap regions with ELF nc_desc/nc_map bounds + tracked heap escape scanning, and
// Linux sigaction/sigaltstack fault reporting + SIGSEGV ucontext_t IP redirection to Itanium EH).
{
    var p2Dir = Directory.CreateDirectory(Path.Combine(work, "linux-p2")).FullName;
    var linuxToolExe = Path.Combine(root.FullName, "tools", "Linux", "bin", "Release", "net10.0",
        OperatingSystem.IsWindows() ? "Linux.exe" : "Linux");
    var hasWsl = OperatingSystem.IsWindows() && File.Exists(linuxToolExe) && RunExe(linuxToolExe, ["check-wsl"]).Exit == 0;

    foreach (var (plat, arch, isArm64) in new[]
    {
        ("linux-x64", "x64", false),
        ("linux-arm64", "arm64", true),
    })
    {
        if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
        var targetDesc = isArm64 ? TargetDescription.LinuxArm64 : TargetDescription.LinuxX64;

        // 2a. System values: TickCount, ProcessorCount, StackAvailable, Committed, ModulePath (/proc/self/exe).
        {
            var mod = new NativeCompiler.Hnir.Module($"LinuxSysVals_{arch}", "test", new NativeCompiler.Hnir.ContractVersion(1, 0),
                [NativeCompiler.Hnir.Capabilities.Strings, NativeCompiler.Hnir.Capabilities.Exceptions], [], [], [],
                [
                    new NativeCompiler.Hnir.Function("Main", NativeCompiler.Hnir.FunctionKind.Static, null, [],
                        NativeCompiler.Hnir.HType.I32,
                        [new NativeCompiler.Hnir.Local("p", NativeCompiler.Hnir.HType.String)],
                        NativeCompiler.Hnir.Block.Of(
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Le,
                                    new NativeCompiler.Hnir.SystemValue(NativeCompiler.Hnir.SystemValueKind.TickCount),
                                    new NativeCompiler.Hnir.Const(0L, NativeCompiler.Hnir.HType.I64)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(1, NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Lt,
                                    new NativeCompiler.Hnir.SystemValue(NativeCompiler.Hnir.SystemValueKind.ProcessorCount),
                                    new NativeCompiler.Hnir.Const(1, NativeCompiler.Hnir.HType.I32)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(2, NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Le,
                                    new NativeCompiler.Hnir.SystemValue(NativeCompiler.Hnir.SystemValueKind.StackAvailable),
                                    new NativeCompiler.Hnir.Const(4096L, NativeCompiler.Hnir.HType.I64)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(3, NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Le,
                                    new NativeCompiler.Hnir.SystemValue(NativeCompiler.Hnir.SystemValueKind.Committed),
                                    new NativeCompiler.Hnir.Const(0L, NativeCompiler.Hnir.HType.I64)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(4, NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("p"),
                                new NativeCompiler.Hnir.SystemValue(NativeCompiler.Hnir.SystemValueKind.ModulePath)),
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Le,
                                    new NativeCompiler.Hnir.StringLength(new NativeCompiler.Hnir.LocalRef("p")),
                                    new NativeCompiler.Hnir.Const(0, NativeCompiler.Hnir.HType.I32)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(5, NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne,
                                    new NativeCompiler.Hnir.StringChar(new NativeCompiler.Hnir.LocalRef("p"), new NativeCompiler.Hnir.Const(0, NativeCompiler.Hnir.HType.I32)),
                                    new NativeCompiler.Hnir.Const('/', NativeCompiler.Hnir.HType.Char)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(6, NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(0, NativeCompiler.Hnir.HType.I32)))),
                ])
            {
                EntryPoint = "Main",
            };
            var lowered = NativeCompiler.Lnir.LifetimeLowering.Lower(mod);
            var objPath = Path.Combine(p2Dir, $"sysvals-{arch}.o");
            var exePath = Path.Combine(p2Dir, $"sysvals-{arch}");
            var (objs, errs) = NativeCompiler.Llvm.Backend.EmitObjects(lowered, objPath, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = targetDesc.Triple,
                TargetCpu = targetDesc.Cpu,
                EntrySymbol = "main",
                Optimize = true,
            });
            var linked = errs.IsEmpty
                ? Linker.LinkElfExecutable(objs, exePath, isArm64)
                : new LinkResult(false, string.Join("; ", errs));
            Check(errs.IsEmpty && linked.Succeeded && File.Exists(exePath),
                $"Linux Part 2 system values binary links for {plat}: errs={errs.Length}, link='{linked.Output}'");
            if (hasWsl && linked.Succeeded)
            {
                var ran = RunExe(linuxToolExe, ["run", "--arch", arch, exePath]);
                Check(ran.Exit == 0,
                    $"WSL2 execution of Linux Part 2 system values (TickCount/ProcessorCount/StackAvailable/Committed/ModulePath) on {plat}: exit {ran.Exit}, out '{ran.Output}'");
            }
        }

        // 2b. Regions + tracked PosixHeapAlloc + futex locks + ELF nc_desc/nc_map section bounds + escape clearing.
        {
            var boxType = new NativeCompiler.Hnir.ClassType("Box");
            var mod = new NativeCompiler.Hnir.Module($"LinuxRegions_{arch}", "test", new NativeCompiler.Hnir.ContractVersion(1, 0),
                [],
                [new NativeCompiler.Hnir.ClassDef("Box", null, [new NativeCompiler.Hnir.Field("Next", boxType)], [])],
                [], [],
                [
                    new NativeCompiler.Hnir.Function("Box..ctor", NativeCompiler.Hnir.FunctionKind.Constructor, "Box",
                        [new NativeCompiler.Hnir.Parameter("this", boxType)],
                        NativeCompiler.Hnir.HType.Void, [], NativeCompiler.Hnir.Block.Of()),
                    new NativeCompiler.Hnir.Function("Main", NativeCompiler.Hnir.FunctionKind.Static, null, [],
                        NativeCompiler.Hnir.HType.I32,
                        [
                            new NativeCompiler.Hnir.Local("heapBox", boxType),
                            new NativeCompiler.Hnir.Local("regBox", boxType),
                            new NativeCompiler.Hnir.Local("r", NativeCompiler.Hnir.HType.I64),
                            new NativeCompiler.Hnir.Local("cleared", NativeCompiler.Hnir.HType.I64),
                        ],
                        NativeCompiler.Hnir.Block.Of(
                            new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("heapBox"),
                                new NativeCompiler.Hnir.New("Box", "Box..ctor", [])),
                            new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("r"),
                                new NativeCompiler.Hnir.RegionCall(NativeCompiler.Hnir.RegionOp.New, [])),
                            new NativeCompiler.Hnir.ExprStmt(new NativeCompiler.Hnir.RegionCall(NativeCompiler.Hnir.RegionOp.Use, [new NativeCompiler.Hnir.LocalRef("r")])),
                            new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("regBox"),
                                new NativeCompiler.Hnir.New("Box", "Box..ctor", [])),
                            new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.GlobalRef("s_ref"), new NativeCompiler.Hnir.LocalRef("regBox")),
                            new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.FieldRef(new NativeCompiler.Hnir.LocalRef("heapBox"), "Box", "Next"),
                                new NativeCompiler.Hnir.LocalRef("regBox")),
                            new NativeCompiler.Hnir.ExprStmt(new NativeCompiler.Hnir.RegionCall(NativeCompiler.Hnir.RegionOp.Use, [new NativeCompiler.Hnir.Const(0L, NativeCompiler.Hnir.HType.I64)])),
                            new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("cleared"),
                                new NativeCompiler.Hnir.RegionCall(NativeCompiler.Hnir.RegionOp.Free, [new NativeCompiler.Hnir.LocalRef("r")])),
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne,
                                    new NativeCompiler.Hnir.LocalRef("cleared"),
                                    new NativeCompiler.Hnir.Const(2L, NativeCompiler.Hnir.HType.I64)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.LocalRef("cleared"), NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne,
                                    new NativeCompiler.Hnir.GlobalRef("s_ref"),
                                    new NativeCompiler.Hnir.Const(null, NativeCompiler.Hnir.HType.Null)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(11, NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne,
                                    new NativeCompiler.Hnir.FieldRef(new NativeCompiler.Hnir.LocalRef("heapBox"), "Box", "Next"),
                                    new NativeCompiler.Hnir.Const(null, NativeCompiler.Hnir.HType.Null)),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(12, NativeCompiler.Hnir.HType.I32))), null),
                            new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(0, NativeCompiler.Hnir.HType.I32)))),
                ])
            {
                Globals = [new NativeCompiler.Hnir.Global("s_ref", boxType)],
                EntryPoint = "Main",
            };
            var objPath = Path.Combine(p2Dir, $"regions-{arch}.o");
            var exePath = Path.Combine(p2Dir, $"regions-{arch}");
            var (objs, errs) = NativeCompiler.Llvm.Backend.EmitObjects(mod, objPath, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = targetDesc.Triple,
                TargetCpu = targetDesc.Cpu,
                EntrySymbol = "main",
                Optimize = true,
            });
            var linked = errs.IsEmpty
                ? Linker.LinkElfExecutable(objs, exePath, isArm64)
                : new LinkResult(false, string.Join("; ", errs));
            Check(errs.IsEmpty && linked.Succeeded && File.Exists(exePath),
                $"Linux Part 2 regions + futex + nc_desc/nc_map links for {plat}: errs={errs.Length}, link='{linked.Output}'");
            if (hasWsl && linked.Succeeded)
            {
                var ran = RunExe(linuxToolExe, ["run", "--arch", arch, exePath]);
                Check(ran.Exit == 0,
                    $"WSL2 execution of Linux Part 2 regions/heap-scan on {plat} clears both static and heap refs: exit {ran.Exit}, out '{ran.Output}'");
            }
        }

        // 2c. Linux signal fault handler: uncaught SIGSEGV default report (stderr) + caught SIGSEGV -> NullRef recovery.
        {
            var nullPtrExpr = new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.Const(0L, NativeCompiler.Hnir.HType.I64),
                new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.I32));
            var crashMod = new NativeCompiler.Hnir.Module($"LinuxCrash_{arch}", "test", new NativeCompiler.Hnir.ContractVersion(1, 0),
                [NativeCompiler.Hnir.Capabilities.NullPointersFault], [], [], [],
                [
                    new NativeCompiler.Hnir.Function("Main", NativeCompiler.Hnir.FunctionKind.Static, null, [],
                        NativeCompiler.Hnir.HType.I32, [],
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Deref(nullPtrExpr))))
                    { NullPointersFault = true },
                ])
            { EntryPoint = "Main" };
            var crashObj = Path.Combine(p2Dir, $"crash-{arch}.o");
            var crashExe = Path.Combine(p2Dir, $"crash-{arch}");
            var (cObjs, cErrs) = NativeCompiler.Llvm.Backend.EmitObjects(crashMod, crashObj, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = targetDesc.Triple,
                TargetCpu = targetDesc.Cpu,
                EntrySymbol = "main",
                Optimize = true,
            });
            var cLinked = cErrs.IsEmpty ? Linker.LinkElfExecutable(cObjs, crashExe, isArm64) : new LinkResult(false, string.Join("; ", cErrs));
            Check(cErrs.IsEmpty && cLinked.Succeeded && File.Exists(crashExe),
                $"Linux Part 2 uncaught SIGSEGV fault-report binary links for {plat}: errs={cErrs.Length}, link='{cLinked.Output}'");
            if (hasWsl && cLinked.Succeeded)
            {
                var ran = RunExe(linuxToolExe, ["run", "--arch", arch, crashExe]);
                Check(ran.Exit != 0 && ran.Output.Contains("Fault report: signal 0x000000000000000B", StringComparison.Ordinal)
                    && ran.Output.Contains("   at ", StringComparison.Ordinal),
                    $"WSL2 uncaught SIGSEGV on {plat} prints Linux fault report + backtrace: exit {ran.Exit}, out '{ran.Output}'");
            }

            var exType = new NativeCompiler.Hnir.ClassType("Ex");
            var nullExType = new NativeCompiler.Hnir.ClassType("NullEx");
            var recoverMod = new NativeCompiler.Hnir.Module($"LinuxFaultRecover_{arch}", "test", new NativeCompiler.Hnir.ContractVersion(1, 0),
                [NativeCompiler.Hnir.Capabilities.Exceptions, NativeCompiler.Hnir.Capabilities.ExceptionFaults, NativeCompiler.Hnir.Capabilities.NullPointersFault],
                [
                    new NativeCompiler.Hnir.ClassDef("Ex", null, [], []),
                    new NativeCompiler.Hnir.ClassDef("NullEx", "Ex", [], []),
                ],
                [], [],
                [
                    new NativeCompiler.Hnir.Function("Ex..ctor", NativeCompiler.Hnir.FunctionKind.Constructor, "Ex",
                        [new NativeCompiler.Hnir.Parameter("this", exType)], NativeCompiler.Hnir.HType.Void, [], NativeCompiler.Hnir.Block.Of()),
                    new NativeCompiler.Hnir.Function("NullEx..ctor", NativeCompiler.Hnir.FunctionKind.Constructor, "NullEx",
                        [new NativeCompiler.Hnir.Parameter("this", nullExType)], NativeCompiler.Hnir.HType.Void, [], NativeCompiler.Hnir.Block.Of()),
                    new NativeCompiler.Hnir.Function("DereferenceNull", NativeCompiler.Hnir.FunctionKind.Static, null, [],
                        NativeCompiler.Hnir.HType.I32, [],
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Deref(nullPtrExpr))))
                    { NoInline = true, NullPointersFault = true },
                    new NativeCompiler.Hnir.Function("Main", NativeCompiler.Hnir.FunctionKind.Static, null, [],
                        NativeCompiler.Hnir.HType.I32, [],
                        NativeCompiler.Hnir.Block.Of(
                            new NativeCompiler.Hnir.Try(
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Call("DereferenceNull", []))),
                                [new NativeCompiler.Hnir.Catch("NullEx", null, null,
                                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(77, NativeCompiler.Hnir.HType.I32))))],
                                null),
                            new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(1, NativeCompiler.Hnir.HType.I32)))),
                ])
            {
                EntryPoint = "Main",
                ExceptionModel = new NativeCompiler.Hnir.ExceptionModel("Ex"),
                Failures = System.Collections.Immutable.ImmutableDictionary.CreateRange(
                    new Dictionary<NativeCompiler.Hnir.Failure, NativeCompiler.Hnir.FailureClass>
                    {
                        [NativeCompiler.Hnir.Failure.NullReference] = new NativeCompiler.Hnir.FailureClass("NullEx", "NullEx..ctor"),
                    }),
            };
            var recObj = Path.Combine(p2Dir, $"recover-{arch}.o");
            var recExe = Path.Combine(p2Dir, $"recover-{arch}");
            var (rObjs, rErrs) = NativeCompiler.Llvm.Backend.EmitObjects(recoverMod, recObj, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = targetDesc.Triple,
                TargetCpu = targetDesc.Cpu,
                EntrySymbol = "main",
                Optimize = true,
            });
            var rLinked = rErrs.IsEmpty ? Linker.LinkElfExecutable(rObjs, recExe, isArm64) : new LinkResult(false, string.Join("; ", rErrs));
            Check(rErrs.IsEmpty && rLinked.Succeeded && File.Exists(recExe),
                $"Linux Part 2 SIGSEGV->NullReference recovery binary links for {plat}: errs={rErrs.Length}, link='{rLinked.Output}'");
            if (hasWsl && rLinked.Succeeded)
            {
                var ran = RunExe(linuxToolExe, ["run", "--arch", arch, recExe]);
                Check(ran.Exit == 77,
                    $"WSL2 SIGSEGV->NullReference recovery via ucontext_t IP redirect on {plat} returns 77: exit {ran.Exit}, out '{ran.Output}'");
            }
        }
    }

    // Linux Part 4: Shared Objects (.so), $ORIGIN rpath, --version-script exports, DT_SONAME, .init_array/.fini_array,
    // --target dll, multi-.so shared core (libNativeCore.so + libCalc.so + client), cross-.so VMT/exceptions/regions/
    // canonical function pointers, relocatable $ORIGIN execution, and ABI layout-hash mismatch gate.
    var p4Dir = Directory.CreateDirectory(Path.Combine(work, "linux-p4")).FullName;
    var readelf = NativeCompiler.Llvm.Toolchain.LlvmReadelf;
    var dllSrc = Path.Combine(p4Dir, "LinuxExport.cs");
    File.WriteAllText(dllSrc,
        """
        using System.Runtime.InteropServices;

        public static class LinuxExport
        {
            static int s_base = ComputeBase();
            static int ComputeBase() => 100;

            [UnmanagedCallersOnly(EntryPoint = "add_pair")]
            public static int AddPair(int a, int b) => a + b;

            [UnmanagedCallersOnly(EntryPoint = "get_base")]
            public static int GetBase() => s_base;
        }
        """);

    foreach (var (plat, arch, machine, isArm64) in new[]
    {
        ("linux-x64", "x64", "Advanced Micro Devices X86-64", false),
        ("linux-arm64", "arm64", "AArch64", true),
    })
    {
        if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
        var targetDesc = isArm64 ? TargetDescription.LinuxArm64 : TargetDescription.LinuxX64;
        var archDir = Directory.CreateDirectory(Path.Combine(p4Dir, arch)).FullName;

        // 4a. ncs --target dll (default libLinuxExport.so on x64, explicit -o on arm64) + .init_array + --version-script.
        var soPath = isArm64 ? Path.Combine(archDir, "libLinuxExportArm64.so") : Path.Combine(p4Dir, "libLinuxExport.so");
        var soName = Path.GetFileName(soPath);
        var builtDll = isArm64
            ? RunNcs("--platform", plat, "--target", "dll", "-O2", "-o", soPath, dllSrc)
            : RunNcs("--platform", plat, "--target", "dll", "-O2", dllSrc);
        var soElf = builtDll.Exit == 0 && File.Exists(soPath)
            ? RunExe(readelf, ["-h", "-d", "-S", "--dyn-syms", "-W", soPath])
            : (Exit: -1, Output: "");
        Check(builtDll.Exit == 0 && File.Exists(soPath) && soElf.Exit == 0
            && soElf.Output.Contains("DYN", StringComparison.Ordinal)
            && soElf.Output.Contains(machine, StringComparison.Ordinal)
            && soElf.Output.Contains($"[{soName}]", StringComparison.Ordinal)
            && soElf.Output.Contains("[$ORIGIN]", StringComparison.Ordinal)
            && soElf.Output.Contains(".init_array", StringComparison.Ordinal)
            && soElf.Output.Contains(" add_pair", StringComparison.Ordinal)
            && soElf.Output.Contains(" get_base", StringComparison.Ordinal)
            && !soElf.Output.Contains("ComputeBase", StringComparison.Ordinal),
            $"Linux Part 4 ncs --platform {plat} --target dll emits {soName} with SONAME, $ORIGIN, .init_array, and version-scripted exports: exit {builtDll.Exit}, out '{builtDll.Output.Trim()}'");

        // 4b. HNIR --target dll with both .init_array ($attach) and .fini_array ($detach) tested live via dlopen/dlsym/dlclose.
        {
            var hookSo = Path.Combine(archDir, "libHooks.so");
            var hookObj = Path.Combine(archDir, "libHooks.o");
            var hookMod = new NativeCompiler.Hnir.Module($"Hooks_{arch}", "test", NativeCompiler.Hnir.Verifier.PlatformContract,
                [], [], [], [],
                [
                    new NativeCompiler.Hnir.Function("InitHook", NativeCompiler.Hnir.FunctionKind.Static, null, [], NativeCompiler.Hnir.HType.Void, [],
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.GlobalRef("state"), new NativeCompiler.Hnir.Const(100, NativeCompiler.Hnir.HType.I32)))),
                    new NativeCompiler.Hnir.Function("FiniHook", NativeCompiler.Hnir.FunctionKind.Static, null, [], NativeCompiler.Hnir.HType.Void, [],
                        NativeCompiler.Hnir.Block.Of(
                            new NativeCompiler.Hnir.If(
                                new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne,
                                    new NativeCompiler.Hnir.GlobalRef("out_ptr"),
                                    new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.Const(0L, NativeCompiler.Hnir.HType.I64), new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.I32))),
                                NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.Deref(new NativeCompiler.Hnir.GlobalRef("out_ptr")), new NativeCompiler.Hnir.Const(77, NativeCompiler.Hnir.HType.I32))),
                                null))),
                    new NativeCompiler.Hnir.Function("RunHook", NativeCompiler.Hnir.FunctionKind.Static, null,
                        [new NativeCompiler.Hnir.Parameter("p", new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.I32))],
                        NativeCompiler.Hnir.HType.I32, [],
                        NativeCompiler.Hnir.Block.Of(
                            new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.GlobalRef("out_ptr"), new NativeCompiler.Hnir.ParamRef("p")),
                            new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.GlobalRef("state")))),
                ])
            {
                Globals =
                [
                    new NativeCompiler.Hnir.Global("state", NativeCompiler.Hnir.HType.I32),
                    new NativeCompiler.Hnir.Global("out_ptr", new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.I32)),
                ],
                Initializers = ["InitHook"],
                Finalizers = ["FiniHook"],
                Exports = [new NativeCompiler.Hnir.Export("RunHook", "run_hook", 0)],
            };
            var (hObjs, hErrs) = NativeCompiler.Llvm.Backend.EmitObjects(hookMod, hookObj, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = targetDesc.Triple, TargetCpu = targetDesc.Cpu, Dll = true, Optimize = true,
            });
            var hLink = hErrs.IsEmpty
                ? Linker.LinkElfSharedLibrary(hObjs, hookSo, isArm64, exports: hookMod.Exports)
                : new LinkResult(false, string.Join("; ", hErrs));
            var hRead = hLink.Succeeded ? RunExe(readelf, ["-S", "--dyn-syms", "-W", hookSo]) : (Exit: -1, Output: "");
            Check(hErrs.IsEmpty && hLink.Succeeded && hRead.Exit == 0
                && hRead.Output.Contains(".init_array", StringComparison.Ordinal)
                && hRead.Output.Contains(".fini_array", StringComparison.Ordinal)
                && hRead.Output.Contains(" run_hook", StringComparison.Ordinal),
                $"Linux Part 4 --target dll emits .init_array + .fini_array + run_hook for {plat}: errs={hErrs.Length}, link='{hLink.Output}'");

            if (hasWsl && hLink.Succeeded && builtDll.Exit == 0)
            {
                // Copy libLinuxExport*.so beside the loader so dlopen("./<name>") resolves in one directory.
                var localExportSo = Path.Combine(archDir, soName);
                if (!string.Equals(Path.GetFullPath(soPath), Path.GetFullPath(localExportSo), StringComparison.OrdinalIgnoreCase))
                    File.Copy(soPath, localExportSo, overwrite: true);

                var charPtr = new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.U8);
                var voidPtr = new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.Void);
                var i32Ptr = new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.I32);
                byte[] PathBytes(string s) => [.. System.Text.Encoding.UTF8.GetBytes(s), 0];
                var addFnT = new NativeCompiler.Hnir.DelegateType([NativeCompiler.Hnir.HType.I32, NativeCompiler.Hnir.HType.I32], NativeCompiler.Hnir.HType.I32);
                var baseFnT = new NativeCompiler.Hnir.DelegateType([], NativeCompiler.Hnir.HType.I32);
                var hookFnT = new NativeCompiler.Hnir.DelegateType([i32Ptr], NativeCompiler.Hnir.HType.I32);
                var loaderMod = new NativeCompiler.Hnir.Module($"DlopenLoader_{arch}", "test", NativeCompiler.Hnir.Verifier.PlatformContract,
                    [NativeCompiler.Hnir.Capabilities.GlobalData, NativeCompiler.Hnir.Capabilities.Delegates], [], [], [],
                    [
                        new NativeCompiler.Hnir.Function("dlopen", NativeCompiler.Hnir.FunctionKind.Static, null,
                            [new NativeCompiler.Hnir.Parameter("p", charPtr), new NativeCompiler.Hnir.Parameter("f", NativeCompiler.Hnir.HType.I32)],
                            voidPtr, [], NativeCompiler.Hnir.Block.Of()) { ImportLibrary = "libdl.so.2", ImportName = "dlopen" },
                        new NativeCompiler.Hnir.Function("dlsym", NativeCompiler.Hnir.FunctionKind.Static, null,
                            [new NativeCompiler.Hnir.Parameter("h", voidPtr), new NativeCompiler.Hnir.Parameter("s", charPtr)],
                            voidPtr, [], NativeCompiler.Hnir.Block.Of()) { ImportLibrary = "libdl.so.2", ImportName = "dlsym" },
                        new NativeCompiler.Hnir.Function("dlclose", NativeCompiler.Hnir.FunctionKind.Static, null,
                            [new NativeCompiler.Hnir.Parameter("h", voidPtr)],
                            NativeCompiler.Hnir.HType.I32, [], NativeCompiler.Hnir.Block.Of()) { ImportLibrary = "libdl.so.2", ImportName = "dlclose" },
                        new NativeCompiler.Hnir.Function("Main", NativeCompiler.Hnir.FunctionKind.Static, null, [], NativeCompiler.Hnir.HType.I32,
                            [
                                new NativeCompiler.Hnir.Local("h1", voidPtr),
                                new NativeCompiler.Hnir.Local("h2", voidPtr),
                                new NativeCompiler.Hnir.Local("fAdd", voidPtr),
                                new NativeCompiler.Hnir.Local("fBase", voidPtr),
                                new NativeCompiler.Hnir.Local("fHook", voidPtr),
                                new NativeCompiler.Hnir.Local("finiFlag", NativeCompiler.Hnir.HType.I32),
                            ],
                            NativeCompiler.Hnir.Block.Of(
                                new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("h1"),
                                    new NativeCompiler.Hnir.Call("dlopen", [new NativeCompiler.Hnir.AddressOf(new NativeCompiler.Hnir.GlobalRef("p_exp")), new NativeCompiler.Hnir.Const(2 /* RTLD_NOW */, NativeCompiler.Hnir.HType.I32)])),
                                new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Eq, new NativeCompiler.Hnir.LocalRef("h1"), new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.Const(0L, NativeCompiler.Hnir.HType.I64), voidPtr)),
                                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(10, NativeCompiler.Hnir.HType.I32))), null),
                                new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("fAdd"),
                                    new NativeCompiler.Hnir.Call("dlsym", [new NativeCompiler.Hnir.LocalRef("h1"), new NativeCompiler.Hnir.AddressOf(new NativeCompiler.Hnir.GlobalRef("s_add"))])),
                                new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("fBase"),
                                    new NativeCompiler.Hnir.Call("dlsym", [new NativeCompiler.Hnir.LocalRef("h1"), new NativeCompiler.Hnir.AddressOf(new NativeCompiler.Hnir.GlobalRef("s_base"))])),
                                new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne,
                                        new NativeCompiler.Hnir.Invoke(new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.LocalRef("fAdd"), addFnT), [new NativeCompiler.Hnir.Const(19, NativeCompiler.Hnir.HType.I32), new NativeCompiler.Hnir.Const(23, NativeCompiler.Hnir.HType.I32)]) { Direct = true },
                                        new NativeCompiler.Hnir.Const(42, NativeCompiler.Hnir.HType.I32)),
                                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(11, NativeCompiler.Hnir.HType.I32))), null),
                                new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne,
                                        new NativeCompiler.Hnir.Invoke(new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.LocalRef("fBase"), baseFnT), []) { Direct = true },
                                        new NativeCompiler.Hnir.Const(100, NativeCompiler.Hnir.HType.I32)),
                                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(12, NativeCompiler.Hnir.HType.I32))), null),
                                new NativeCompiler.Hnir.ExprStmt(new NativeCompiler.Hnir.Call("dlclose", [new NativeCompiler.Hnir.LocalRef("h1")])),
                                new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("h2"),
                                    new NativeCompiler.Hnir.Call("dlopen", [new NativeCompiler.Hnir.AddressOf(new NativeCompiler.Hnir.GlobalRef("p_hook")), new NativeCompiler.Hnir.Const(2 /* RTLD_NOW */, NativeCompiler.Hnir.HType.I32)])),
                                new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Eq, new NativeCompiler.Hnir.LocalRef("h2"), new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.Const(0L, NativeCompiler.Hnir.HType.I64), voidPtr)),
                                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(13, NativeCompiler.Hnir.HType.I32))), null),
                                new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("fHook"),
                                    new NativeCompiler.Hnir.Call("dlsym", [new NativeCompiler.Hnir.LocalRef("h2"), new NativeCompiler.Hnir.AddressOf(new NativeCompiler.Hnir.GlobalRef("s_hook"))])),
                                new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne,
                                        new NativeCompiler.Hnir.Invoke(new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.LocalRef("fHook"), hookFnT), [new NativeCompiler.Hnir.AddressOf(new NativeCompiler.Hnir.LocalRef("finiFlag"))]) { Direct = true },
                                        new NativeCompiler.Hnir.Const(100, NativeCompiler.Hnir.HType.I32)),
                                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(14, NativeCompiler.Hnir.HType.I32))), null),
                                new NativeCompiler.Hnir.ExprStmt(new NativeCompiler.Hnir.Call("dlclose", [new NativeCompiler.Hnir.LocalRef("h2")])),
                                new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne, new NativeCompiler.Hnir.LocalRef("finiFlag"), new NativeCompiler.Hnir.Const(77, NativeCompiler.Hnir.HType.I32)),
                                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(15, NativeCompiler.Hnir.HType.I32))), null),
                                new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(42, NativeCompiler.Hnir.HType.I32)))),
                    ])
                {
                    EntryPoint = "Main",
                    Globals =
                    [
                        new NativeCompiler.Hnir.Global("p_exp", new NativeCompiler.Hnir.FixedBufferType(NativeCompiler.Hnir.HType.U8, PathBytes("./" + soName).Length)) { Data = [.. PathBytes("./" + soName)], ReadOnly = true },
                        new NativeCompiler.Hnir.Global("p_hook", new NativeCompiler.Hnir.FixedBufferType(NativeCompiler.Hnir.HType.U8, PathBytes("./libHooks.so").Length)) { Data = [.. PathBytes("./libHooks.so")], ReadOnly = true },
                        new NativeCompiler.Hnir.Global("s_add", new NativeCompiler.Hnir.FixedBufferType(NativeCompiler.Hnir.HType.U8, PathBytes("add_pair").Length)) { Data = [.. PathBytes("add_pair")], ReadOnly = true },
                        new NativeCompiler.Hnir.Global("s_base", new NativeCompiler.Hnir.FixedBufferType(NativeCompiler.Hnir.HType.U8, PathBytes("get_base").Length)) { Data = [.. PathBytes("get_base")], ReadOnly = true },
                        new NativeCompiler.Hnir.Global("s_hook", new NativeCompiler.Hnir.FixedBufferType(NativeCompiler.Hnir.HType.U8, PathBytes("run_hook").Length)) { Data = [.. PathBytes("run_hook")], ReadOnly = true },
                    ],
                };
                var loaderObj = Path.Combine(archDir, "dlopen-loader.o");
                var loaderExe = Path.Combine(archDir, "dlopen-loader");
                var (lObjs, lErrs) = NativeCompiler.Llvm.Backend.EmitObjects(loaderMod, loaderObj, new NativeCompiler.Llvm.BackendOptions
                {
                    TargetTriple = targetDesc.Triple, TargetCpu = targetDesc.Cpu, EntrySymbol = "main", Optimize = true,
                });
                var lLink = lErrs.IsEmpty ? Linker.LinkElfExecutable(lObjs, loaderExe, isArm64) : new LinkResult(false, string.Join("; ", lErrs));
                var lRun = lLink.Succeeded ? RunExe(linuxToolExe, ["run", "--arch", arch, loaderExe]) : (Exit: -1, Output: lLink.Output);
                Check(lErrs.IsEmpty && lLink.Succeeded && lRun.Exit == 42,
                    $"WSL2 dlopen/dlsym/dlclose + .init_array + .fini_array live test on {plat} returns 42: exit {lRun.Exit}, errs={lErrs.Length}, out '{lRun.Output}'");
            }
        }

        // 4c. Multi-.so shared-core (libNativeCore.so + libCalc.so + client): cross-.so calls, virtual dispatch,
        //     canonical FunctionAddress, Itanium EH + Phase-1 filter across .so, multi-image regions, $ORIGIN relocation, and ABI gate.
        {
            var multiDir = Directory.CreateDirectory(Path.Combine(archDir, "multi-so")).FullName;
            var caps = System.Collections.Immutable.ImmutableHashSet.Create(
                NativeCompiler.Hnir.Capabilities.Exceptions,
                NativeCompiler.Hnir.Capabilities.ExceptionFilters,
                NativeCompiler.Hnir.Capabilities.VirtualDispatch,
                NativeCompiler.Hnir.Capabilities.OwnershipFree);
            var objT = new NativeCompiler.Hnir.ClassType("CoreObj");
            var errT = new NativeCompiler.Hnir.ClassType("CoreError");
            var baseT = new NativeCompiler.Hnir.ClassType("CoreBase");
            var drvT = new NativeCompiler.Hnir.ClassType("CalcDerived");
            var calcErrT = new NativeCompiler.Hnir.ClassType("CalcError");
            var voidPtr = new NativeCompiler.Hnir.PointerType(NativeCompiler.Hnir.HType.Void);

            NativeCompiler.Hnir.ClassDef[] coreClasses =
            [
                new("CoreObj", null, [], []),
                new("CoreError", "CoreObj", [new NativeCompiler.Hnir.Field("code", NativeCompiler.Hnir.HType.I32)], []),
                new("CoreBase", "CoreObj", [], []),
            ];
            NativeCompiler.Hnir.ClassDef[] libClasses =
            [
                .. coreClasses,
                new("CalcDerived", "CoreBase", [], []),
                new("CalcError", "CoreError", [], []),
            ];

            NativeCompiler.Hnir.Function[] coreFuncs =
            [
                new("CoreObj..ctor", NativeCompiler.Hnir.FunctionKind.Constructor, "CoreObj", [new("this", objT)], NativeCompiler.Hnir.HType.Void, [], NativeCompiler.Hnir.Block.Of()),
                new("CoreError..ctor", NativeCompiler.Hnir.FunctionKind.Constructor, "CoreError", [new("this", errT), new("c", NativeCompiler.Hnir.HType.I32)], NativeCompiler.Hnir.HType.Void, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.FieldRef(new NativeCompiler.Hnir.ParamRef("this"), "CoreError", "code"), new NativeCompiler.Hnir.ParamRef("c")))),
                new("CoreBase..ctor", NativeCompiler.Hnir.FunctionKind.Constructor, "CoreBase", [new("this", baseT)], NativeCompiler.Hnir.HType.Void, [], NativeCompiler.Hnir.Block.Of()),
                new("CoreBase.Compute", NativeCompiler.Hnir.FunctionKind.Virtual, "CoreBase", [new("this", baseT), new("x", NativeCompiler.Hnir.HType.I32)], NativeCompiler.Hnir.HType.I32, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Add, new NativeCompiler.Hnir.ParamRef("x"), new NativeCompiler.Hnir.Const(1, NativeCompiler.Hnir.HType.I32))))),
                new("Core.Add", NativeCompiler.Hnir.FunctionKind.Static, null, [new("a", NativeCompiler.Hnir.HType.I32), new("b", NativeCompiler.Hnir.HType.I32)], NativeCompiler.Hnir.HType.I32, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Add, new NativeCompiler.Hnir.ParamRef("a"), new NativeCompiler.Hnir.ParamRef("b"))))),
                new("Core.MakeRegion", NativeCompiler.Hnir.FunctionKind.Static, null, [], NativeCompiler.Hnir.HType.I64, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.RegionCall(NativeCompiler.Hnir.RegionOp.New, [])))),
                new("Core.FreeRegion", NativeCompiler.Hnir.FunctionKind.Static, null, [new("r", NativeCompiler.Hnir.HType.I64)], NativeCompiler.Hnir.HType.Void, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.ExprStmt(new NativeCompiler.Hnir.RegionCall(NativeCompiler.Hnir.RegionOp.Free, [new NativeCompiler.Hnir.ParamRef("r")])))),
            ];

            NativeCompiler.Hnir.Function[] libFuncs =
            [
                .. coreFuncs,
                new("CalcDerived..ctor", NativeCompiler.Hnir.FunctionKind.Constructor, "CalcDerived", [new("this", drvT)], NativeCompiler.Hnir.HType.Void, [], NativeCompiler.Hnir.Block.Of()),
                new("CalcDerived.Compute", NativeCompiler.Hnir.FunctionKind.Virtual, "CalcDerived", [new("this", drvT), new("x", NativeCompiler.Hnir.HType.I32)], NativeCompiler.Hnir.HType.I32, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Call("Core.Add", [new NativeCompiler.Hnir.ParamRef("x"), new NativeCompiler.Hnir.Const(10, NativeCompiler.Hnir.HType.I32)]))))
                { Overrides = "CoreBase.Compute" },
                new("CalcError..ctor", NativeCompiler.Hnir.FunctionKind.Constructor, "CalcError", [new("this", calcErrT), new("c", NativeCompiler.Hnir.HType.I32)], NativeCompiler.Hnir.HType.Void, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.FieldRef(new NativeCompiler.Hnir.ParamRef("this"), "CoreError", "code"), new NativeCompiler.Hnir.ParamRef("c")))),
                new("Calc.DoubleAdd", NativeCompiler.Hnir.FunctionKind.Static, null, [new("x", NativeCompiler.Hnir.HType.I32)], NativeCompiler.Hnir.HType.I32, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Call("Core.Add", [new NativeCompiler.Hnir.ParamRef("x"), new NativeCompiler.Hnir.ParamRef("x")])))),
                new("Calc.MakeDerived", NativeCompiler.Hnir.FunctionKind.Static, null, [], baseT, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Convert(new NativeCompiler.Hnir.New("CalcDerived", "CalcDerived..ctor", []), baseT)))),
                new("Calc.ThrowError", NativeCompiler.Hnir.FunctionKind.Static, null, [new("c", NativeCompiler.Hnir.HType.I32)], NativeCompiler.Hnir.HType.Void, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Throw(new NativeCompiler.Hnir.New("CalcError", "CalcError..ctor", [new NativeCompiler.Hnir.ParamRef("c")])))),
                new("Calc.CoreAddAddr", NativeCompiler.Hnir.FunctionKind.Static, null, [], voidPtr, [],
                    NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.FunctionAddress("Core.Add")))),
            ];

            var clientMain = new NativeCompiler.Hnir.Function("Main", NativeCompiler.Hnir.FunctionKind.Static, null, [], NativeCompiler.Hnir.HType.I32,
                [
                    new("d", baseT),
                    new("e", errT),
                    new("caught", NativeCompiler.Hnir.HType.I32),
                    new("reg", NativeCompiler.Hnir.HType.I64),
                ],
                NativeCompiler.Hnir.Block.Of(
                    new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne, new NativeCompiler.Hnir.Call("Calc.DoubleAdd", [new NativeCompiler.Hnir.Const(21, NativeCompiler.Hnir.HType.I32)]), new NativeCompiler.Hnir.Const(42, NativeCompiler.Hnir.HType.I32)),
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(21, NativeCompiler.Hnir.HType.I32))), null),
                    new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("d"), new NativeCompiler.Hnir.Call("Calc.MakeDerived", [])),
                    new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne, new NativeCompiler.Hnir.VirtualCall("CoreBase.Compute", [new NativeCompiler.Hnir.LocalRef("d"), new NativeCompiler.Hnir.Const(7, NativeCompiler.Hnir.HType.I32)]), new NativeCompiler.Hnir.Const(17, NativeCompiler.Hnir.HType.I32)),
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(22, NativeCompiler.Hnir.HType.I32))), null),
                    new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne, new NativeCompiler.Hnir.FunctionAddress("Core.Add"), new NativeCompiler.Hnir.Call("Calc.CoreAddAddr", [])),
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(23, NativeCompiler.Hnir.HType.I32))), null),
                    new NativeCompiler.Hnir.Try(
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.ExprStmt(new NativeCompiler.Hnir.Call("Calc.ThrowError", [new NativeCompiler.Hnir.Const(99, NativeCompiler.Hnir.HType.I32)]))),
                        [new NativeCompiler.Hnir.Catch("CoreError", "e",
                            new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Eq, new NativeCompiler.Hnir.FieldRef(new NativeCompiler.Hnir.LocalRef("e"), "CoreError", "code"), new NativeCompiler.Hnir.Const(99, NativeCompiler.Hnir.HType.I32)),
                            NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("caught"), new NativeCompiler.Hnir.Const(1, NativeCompiler.Hnir.HType.I32))))],
                        null),
                    new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne, new NativeCompiler.Hnir.LocalRef("caught"), new NativeCompiler.Hnir.Const(1, NativeCompiler.Hnir.HType.I32)),
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(24, NativeCompiler.Hnir.HType.I32))), null),
                    new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("reg"), new NativeCompiler.Hnir.Call("Core.MakeRegion", [])),
                    new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Le, new NativeCompiler.Hnir.LocalRef("reg"), new NativeCompiler.Hnir.Const(0L, NativeCompiler.Hnir.HType.I64)),
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(25, NativeCompiler.Hnir.HType.I32))), null),
                    new NativeCompiler.Hnir.Assign(new NativeCompiler.Hnir.LocalRef("d"), new NativeCompiler.Hnir.Call("Calc.MakeDerived", [])),
                    new NativeCompiler.Hnir.If(new NativeCompiler.Hnir.Binary(NativeCompiler.Hnir.BinaryOp.Ne, new NativeCompiler.Hnir.VirtualCall("CoreBase.Compute", [new NativeCompiler.Hnir.LocalRef("d"), new NativeCompiler.Hnir.Const(5, NativeCompiler.Hnir.HType.I32)]), new NativeCompiler.Hnir.Const(15, NativeCompiler.Hnir.HType.I32)),
                        NativeCompiler.Hnir.Block.Of(new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(26, NativeCompiler.Hnir.HType.I32))), null),
                    new NativeCompiler.Hnir.ExprStmt(new NativeCompiler.Hnir.Call("Core.FreeRegion", [new NativeCompiler.Hnir.LocalRef("reg")])),
                    new NativeCompiler.Hnir.Return(new NativeCompiler.Hnir.Const(42, NativeCompiler.Hnir.HType.I32))));

            var coreMod = new NativeCompiler.Hnir.Module("NativeCore", "hnir-test", NativeCompiler.Hnir.Verifier.PlatformContract, caps, [.. coreClasses], [], [], [.. coreFuncs]);
            var libMod = new NativeCompiler.Hnir.Module("libCalc", "hnir-test", NativeCompiler.Hnir.Verifier.PlatformContract, caps, [.. libClasses], [], [], [.. libFuncs]);
            var clientMod = new NativeCompiler.Hnir.Module("Client", "hnir-test", NativeCompiler.Hnir.Verifier.PlatformContract, caps, [.. libClasses], [], [], [.. libFuncs, clientMain]) { EntryPoint = "Main" };
            var layoutHash = new string('a', 64);

            var coreObj = Path.Combine(multiDir, "core.o");
            var coreSo = Path.Combine(multiDir, "libNativeCore.so");
            var coreExports = new List<string>();
            var coreErrs = NativeCompiler.Llvm.Backend.EmitObject(coreMod, coreObj, new NativeCompiler.Llvm.BackendOptions
            {
                TargetTriple = targetDesc.Triple, TargetCpu = targetDesc.Cpu, Image = NativeCompiler.Llvm.BackendImage.Core, ImageName = "NativeCore", Exports = coreExports, Optimize = true,
            });
            var coreLink = coreErrs.IsEmpty
                ? Linker.LinkElfSharedLibrary([coreObj], coreSo, isArm64,
                    exportedSymbols: coreExports.Select(e => NativeCompiler.Llvm.Backend.ImageSymbol("NativeCore", e)))
                : new LinkResult(false, string.Join("; ", coreErrs));

            var libObj = Path.Combine(multiDir, "libCalc.o");
            var libSo = Path.Combine(multiDir, "libCalc.so");
            var libExports = new List<string>();
            var libErrs = coreLink.Succeeded
                ? NativeCompiler.Llvm.Backend.EmitObject(libMod, libObj, new NativeCompiler.Llvm.BackendOptions
                {
                    TargetTriple = targetDesc.Triple, TargetCpu = targetDesc.Cpu, Image = NativeCompiler.Llvm.BackendImage.Library, ImageName = "libCalc",
                    CoreExports = coreExports.ToHashSet(StringComparer.Ordinal), AbiVersion = NativeCompiler.Modules.Nlib.AbiVersion,
                    LayoutHash = layoutHash, Exports = libExports, Optimize = true,
                })
                : [new NativeCompiler.Llvm.BackendError("NCP1006", "core", coreLink.Output, null)];
            var libLink = libErrs.IsEmpty
                ? Linker.LinkElfSharedLibrary([libObj], libSo, isArm64, libraries: [coreSo],
                    exportedSymbols: libExports.Select(e => NativeCompiler.Llvm.Backend.ImageSymbol("libCalc", e)))
                : new LinkResult(false, string.Join("; ", libErrs));

            var clientObj = Path.Combine(multiDir, "client.o");
            var clientBin = Path.Combine(multiDir, "client");
            var clientErrs = libLink.Succeeded
                ? NativeCompiler.Llvm.Backend.EmitObject(clientMod, clientObj, new NativeCompiler.Llvm.BackendOptions
                {
                    TargetTriple = targetDesc.Triple, TargetCpu = targetDesc.Cpu, EntrySymbol = "main", Image = NativeCompiler.Llvm.BackendImage.Client,
                    CoreExports = coreExports.ToHashSet(StringComparer.Ordinal),
                    Images = [new NativeCompiler.Llvm.BackendLibraryImage("libCalc", libExports.ToHashSet(StringComparer.Ordinal), NativeCompiler.Modules.Nlib.AbiVersion, layoutHash)],
                    Optimize = true,
                })
                : [new NativeCompiler.Llvm.BackendError("NCP1006", "libCalc", libLink.Output, null)];
            var clientLink = clientErrs.IsEmpty
                ? Linker.LinkElfExecutable([clientObj], clientBin, isArm64, libraries: [coreSo, libSo])
                : new LinkResult(false, string.Join("; ", clientErrs));

            var clientDyn = clientLink.Succeeded ? RunExe(readelf, ["-d", "-W", clientBin]) : (Exit: -1, Output: "");
            var coreSyms = coreLink.Succeeded ? RunExe(readelf, ["--dyn-syms", "-W", coreSo]) : (Exit: -1, Output: "");
            var libSyms = libLink.Succeeded ? RunExe(readelf, ["--dyn-syms", "-W", libSo]) : (Exit: -1, Output: "");
            Check(coreLink.Succeeded && libLink.Succeeded && clientLink.Succeeded && clientDyn.Exit == 0
                && clientDyn.Output.Contains("[libNativeCore.so]", StringComparison.Ordinal)
                && clientDyn.Output.Contains("[libCalc.so]", StringComparison.Ordinal)
                && clientDyn.Output.Contains("[$ORIGIN]", StringComparison.Ordinal)
                && coreSyms.Output.Contains(" __nc_core_start", StringComparison.Ordinal)
                && coreSyms.Output.Contains(" __nc_region_new", StringComparison.Ordinal)
                && libSyms.Output.Contains("__nc_abi", StringComparison.Ordinal)
                && libSyms.Output.Contains("__nc_library_start", StringComparison.Ordinal),
                $"Linux Part 4 {plat} multi-.so shared core links cleanly with DT_NEEDED, $ORIGIN, __nc_abi, and regions: core='{coreLink.Output}', lib='{libLink.Output}', client='{clientLink.Output}'");

            if (hasWsl && coreLink.Succeeded && libLink.Succeeded && clientLink.Succeeded)
            {
                // Copy into a relocated directory so build-time paths are absent and $ORIGIN rpath is proven live.
                var relocDir = Directory.CreateDirectory(Path.Combine(archDir, "relocated")).FullName;
                var relocClient = Path.Combine(relocDir, "client");
                File.Copy(clientBin, relocClient, overwrite: true);
                File.Copy(coreSo, Path.Combine(relocDir, "libNativeCore.so"), overwrite: true);
                File.Copy(libSo, Path.Combine(relocDir, "libCalc.so"), overwrite: true);
                var ran = RunExe(linuxToolExe, ["run", "--arch", arch, relocClient]);
                Check(ran.Exit == 42,
                    $"WSL2 {plat} relocated multi-.so client (cross-.so VMT, canonical FunctionAddress, cross-.so Itanium EH + when-filter, multi-image regions) returns 42: exit {ran.Exit}, out '{ran.Output}'");

                // ABI mismatch gate: rebuild libCalc.so with a different LayoutHash and verify fail-fast message.
                var badObj = Path.Combine(multiDir, "libCalc-bad.o");
                var badSo = Path.Combine(relocDir, "libCalc.so");
                var badExports = new List<string>();
                var badErrs = NativeCompiler.Llvm.Backend.EmitObject(libMod, badObj, new NativeCompiler.Llvm.BackendOptions
                {
                    TargetTriple = targetDesc.Triple, TargetCpu = targetDesc.Cpu, Image = NativeCompiler.Llvm.BackendImage.Library, ImageName = "libCalc",
                    CoreExports = coreExports.ToHashSet(StringComparer.Ordinal), AbiVersion = NativeCompiler.Modules.Nlib.AbiVersion,
                    LayoutHash = new string('b', 64), Exports = badExports, Optimize = true,
                });
                var badLink = badErrs.IsEmpty
                    ? Linker.LinkElfSharedLibrary([badObj], badSo, isArm64, libraries: [coreSo],
                        exportedSymbols: badExports.Select(e => NativeCompiler.Llvm.Backend.ImageSymbol("libCalc", e)))
                    : new LinkResult(false, string.Join("; ", badErrs));
                if (badLink.Succeeded)
                {
                    var abiRan = RunExe(linuxToolExe, ["run", "--arch", arch, relocClient]);
                    Check(abiRan.Exit != 0 && abiRan.Output.Contains("shared object", StringComparison.Ordinal)
                        && abiRan.Output.Contains("bbbbbbbb", StringComparison.Ordinal),
                        $"WSL2 {plat} ABI mismatch gate rejects mismatched libCalc.so LayoutHash: exit {abiRan.Exit}, out '{abiRan.Output}'");
                }
                else
                    Check(false, $"Linux Part 4 {plat} ABI-mismatch libCalc.so link failed: {badLink.Output}");
            }
        }
    }

    // Linux Part 5: NativeCore Linux PAL Part 1 — Console, Environment, Paths, Files, Directories, stat/statvfs,
    // DriveInfo (/proc/mounts), FileInfo/DirectoryInfo, UnixFileMode, symlinks, RandomAccess, MemoryMappedFile,
    // FileSystemWatcher (inotify), InteropServices/NativeLibrary, and StackTraces on both linux-x64 and linux-arm64.
    var p5Dir = Directory.CreateDirectory(Path.Combine(work, "linux-p5")).FullName;
    var p5Src = Path.Combine(p5Dir, "LinuxPal1.cs");
    File.WriteAllText(p5Src,
        """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.IO;
        using System.IO.MemoryMappedFiles;
        using System.Runtime.InteropServices;
        using System.Text;
        using System.Threading;

        static class Program
        {
            static int Fail(int code, string detail)
            {
                Console.Error.WriteLine($"FAIL {code}: {detail}");
                return code;
            }

            static string CaptureTrace()
            {
                try { ThrowHelper(); return ""; }
                catch (InvalidOperationException ex) { return ex.StackTrace ?? ""; }
            }

            static void ThrowHelper() => throw new InvalidOperationException("boom");

            static unsafe int Main(string[] args)
            {
                // 1. Console
                if (Console.OutputEncoding.CodePage != 65001) return Fail(10, $"encoding={Console.OutputEncoding.CodePage}");
                if (!Console.IsOutputRedirected) return Fail(11, "expected redirected stdout");
                bool capsThrew = false;
                try { _ = Console.CapsLock; } catch (PlatformNotSupportedException) { capsThrew = true; }
                if (!capsThrew) return Fail(12, "CapsLock did not throw PNSE");

                // 2. Environment, OperatingSystem, RuntimeInformation
                if (Environment.NewLine != "\n") return Fail(20, "NewLine");
                if (!OperatingSystem.IsLinux() || OperatingSystem.IsMacOS() || OperatingSystem.IsWindows()) return Fail(21, "OperatingSystem.IsLinux");
                if (!OperatingSystem.IsOSPlatform("LINUX") || OperatingSystem.IsOSPlatform("OSX") || OperatingSystem.IsOSPlatform("WINDOWS")) return Fail(22, "IsOSPlatform");
                if (!RuntimeInformation.OSDescription.StartsWith("Linux ", StringComparison.Ordinal)) return Fail(23, $"OSDescription={RuntimeInformation.OSDescription}");
                if (Environment.OSVersion.Platform != PlatformID.Unix || Environment.OSVersion.Version.Major < 4) return Fail(24, $"OSVersion={Environment.OSVersion}");
                if (Environment.ProcessId <= 0 || Environment.SystemPageSize < 4096 || Environment.ProcessorCount < 1) return Fail(25, "proc/page/cpu");
                if (string.IsNullOrEmpty(Environment.MachineName)) return Fail(26, "MachineName");
                var procPath = Environment.ProcessPath;
                if (string.IsNullOrEmpty(procPath) || procPath[0] != '/') return Fail(27, $"ProcessPath={procPath}");
                if (args.Length != 2 || args[0] != "alpha" || args[1] != "beta 42") return Fail(28, $"args len={args.Length}");
                var cmdArgs = Environment.GetCommandLineArgs();
                if (cmdArgs.Length != 3 || cmdArgs[1] != "alpha" || cmdArgs[2] != "beta 42") return Fail(29, $"cmdArgs len={cmdArgs.Length}");

                Environment.SetEnvironmentVariable("NCP_P5_VAR", "linux_ok");
                if (Environment.GetEnvironmentVariable("NCP_P5_VAR") != "linux_ok") return Fail(30, "GetEnvironmentVariable");
                var allEnv = Environment.GetEnvironmentVariables();
                if ((string?)allEnv["NCP_P5_VAR"] != "linux_ok") return Fail(31, "GetEnvironmentVariables");
                Object.Free(allEnv);
                if (Environment.ExpandEnvironmentVariables("%NCP_P5_VAR%_end") != "linux_ok_end") return Fail(32, "ExpandEnvironmentVariables");
                Environment.SetEnvironmentVariable("NCP_P5_VAR", null);
                if (Environment.GetEnvironmentVariable("NCP_P5_VAR") != null) return Fail(33, "unset env");
                if (Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData) != "/usr/share") return Fail(34, "SpecialFolder");

                // 3. Path
                if (Path.DirectorySeparatorChar != '/' || Path.PathSeparator != ':') return Fail(40, "Path separators");
                if (Path.Combine("/a", "b", "c.txt") != "/a/b/c.txt") return Fail(41, "Path.Combine");
                if (Path.GetFullPath("/a/b/../c/./d") != "/a/c/d") return Fail(42, "Path.GetFullPath");
                if (!Path.GetTempPath().EndsWith('/')) return Fail(43, "GetTempPath");
                if (Path.GetRandomFileName().Length != 12) return Fail(44, "GetRandomFileName");

                // 4. Files, Directories, UnixFileMode, Timestamps, Symlinks, RandomAccess, MemoryMappedFile
                var tempDir = Directory.CreateTempSubdirectory("ncp_p5_");
                try
                {
                    var f1 = Path.Combine(tempDir.FullName, "hello.txt");
                    File.WriteAllText(f1, "hello");
                    File.AppendAllText(f1, " linux");
                    if (File.ReadAllText(f1) != "hello linux") return Fail(50, "ReadAllText");

                    var wantMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead;
                    File.SetUnixFileMode(f1, wantMode);
                    if (File.GetUnixFileMode(f1) != wantMode) return Fail(51, $"mode={File.GetUnixFileMode(f1)}");
                    var fi = new FileInfo(f1);
                    if (!fi.Exists || fi.Length != 11 || fi.UnixFileMode != wantMode) return Fail(52, $"fi len={fi.Length}");

                    var targetUtc = new DateTime(2025, 6, 15, 12, 30, 0, DateTimeKind.Utc);
                    File.SetLastWriteTimeUtc(f1, targetUtc);
                    var gotUtc = File.GetLastWriteTimeUtc(f1);
                    if (Math.Abs((gotUtc - targetUtc).TotalSeconds) > 2) return Fail(53, $"mtime={gotUtc:O}");

                    var f2 = Path.Combine(tempDir.FullName, "copy.txt");
                    File.Copy(f1, f2, overwrite: true);
                    var f3 = Path.Combine(tempDir.FullName, "moved.txt");
                    File.Move(f2, f3, overwrite: true);
                    if (File.Exists(f2) || File.ReadAllText(f3) != "hello linux") return Fail(54, "Copy/Move");

                    // Symlinks
                    var linkPath = Path.Combine(tempDir.FullName, "sym.txt");
                    File.CreateSymbolicLink(linkPath, f1);
                    var resolved = File.ResolveLinkTarget(linkPath, returnFinalTarget: true);
                    if (resolved == null || !resolved.FullName.EndsWith("hello.txt", StringComparison.Ordinal)) return Fail(55, $"link={resolved?.FullName}");
                    if (resolved != null) Object.Free(resolved);

                    // Directory enumeration (Linux struct dirent offset 19)
                    var sub = Path.Combine(tempDir.FullName, "sub");
                    Directory.CreateDirectory(sub);
                    File.WriteAllText(Path.Combine(sub, "nested.txt"), "ok");
                    var allFiles = Directory.GetFiles(tempDir.FullName, "*.txt", SearchOption.AllDirectories);
                    if (allFiles.Length < 4) return Fail(56, $"enum files={allFiles.Length}");

                    // RandomAccess
                    var raPath = Path.Combine(tempDir.FullName, "ra.bin");
                    using (var handle = File.OpenHandle(raPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                    {
                        byte[] payload = new byte[] { 10, 20, 30, 40, 50, 60, 70, 80 };
                        RandomAccess.Write(handle, payload, 16);
                        if (RandomAccess.GetLength(handle) != 24) return Fail(57, $"ra len={RandomAccess.GetLength(handle)}");
                        byte[] readBack = new byte[8];
                        int n = RandomAccess.Read(handle, readBack, 16);
                        if (n != 8 || readBack[0] != 10 || readBack[7] != 80) return Fail(58, $"ra read={n}");
                        RandomAccess.FlushToDisk(handle);
                    }

                    // MemoryMappedFile
                    using (var fs = new FileStream(raPath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                    using (var mmf = MemoryMappedFile.CreateFromFile(fs, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, leaveOpen: false))
                    using (var acc = mmf.CreateViewAccessor(0, 24, MemoryMappedFileAccess.ReadWrite))
                    {
                        byte* ptr = null;
                        acc.SafeMemoryMappedViewHandle.AcquirePointer(ref ptr);
                        try
                        {
                            if (ptr[16] != 10 || ptr[23] != 80) return Fail(59, $"mmf bytes={ptr[16]},{ptr[23]}");
                        }
                        finally { acc.SafeMemoryMappedViewHandle.ReleasePointer(); }
                    }

                    // 5. DriveInfo (statvfs + /proc/mounts)
                    var drives = DriveInfo.GetDrives();
                    bool sawRoot = false;
                    for (int i = 0; i < drives.Length; i++)
                    {
                        if (drives[i].Name == "/") sawRoot = true;
                        Object.Free(drives[i]);
                    }
                    if (!sawRoot) return Fail(60, "no / drive");
                    var rootDrive = new DriveInfo("/");
                    if (!rootDrive.IsReady || rootDrive.TotalSize <= 0 || rootDrive.AvailableFreeSpace <= 0 || rootDrive.DriveFormat.Length == 0)
                        return Fail(61, $"rootDrive fmt={rootDrive.DriveFormat} total={rootDrive.TotalSize}");
                    Object.Free(rootDrive);

                    // 6. FileSystemWatcher (inotify: Created, Changed, Renamed, Deleted)
                    var watchDir = Path.Combine(tempDir.FullName, "watch");
                    Directory.CreateDirectory(watchDir);
                    int sawCreated = 0, sawChanged = 0, sawRenamed = 0, sawDeleted = 0;
                    using (var fsw = new FileSystemWatcher(watchDir))
                    {
                        fsw.Created += (s, e) => { if (e.Name == "a.txt") Interlocked.Increment(ref sawCreated); };
                        fsw.Changed += (s, e) => { if (e.Name == "a.txt") Interlocked.Increment(ref sawChanged); };
                        fsw.Renamed += (s, e) => { if (e.OldName == "a.txt" && e.Name == "b.txt") Interlocked.Increment(ref sawRenamed); };
                        fsw.Deleted += (s, e) => { if (e.Name == "b.txt") Interlocked.Increment(ref sawDeleted); };
                        fsw.EnableRaisingEvents = true;
                        Thread.Sleep(50);
                        var wa = Path.Combine(watchDir, "a.txt");
                        var wb = Path.Combine(watchDir, "b.txt");
                        File.WriteAllText(wa, "one");
                        Thread.Sleep(50);
                        File.AppendAllText(wa, "two");
                        Thread.Sleep(50);
                        File.Move(wa, wb);
                        Thread.Sleep(50);
                        File.Delete(wb);
                        for (int t = 0; t < 40 && (Volatile.Read(ref sawCreated) == 0 || Volatile.Read(ref sawChanged) == 0 || Volatile.Read(ref sawRenamed) == 0 || Volatile.Read(ref sawDeleted) == 0); t++)
                            Thread.Sleep(50);
                    }
                    if (Volatile.Read(ref sawCreated) == 0 || Volatile.Read(ref sawChanged) == 0 || Volatile.Read(ref sawRenamed) == 0 || Volatile.Read(ref sawDeleted) == 0)
                        return Fail(62, $"fsw c={sawCreated} m={sawChanged} r={sawRenamed} d={sawDeleted}");

                    // 7. InteropServices / NativeLibrary & Marshal
                    var mem = Marshal.AllocHGlobal(64);
                    if (mem == IntPtr.Zero) return Fail(70, "AllocHGlobal");
                    Marshal.FreeHGlobal(mem);
                    var libHandle = NativeLibrary.Load("libc.so.6");
                    if (libHandle == IntPtr.Zero) return Fail(71, "NativeLibrary.Load");

                    // 8. StackTraces
                    var trace = CaptureTrace();
                    if (string.IsNullOrEmpty(trace) || !trace.Contains("   at ", StringComparison.Ordinal)) return Fail(80, $"trace={trace}");

                    Object.Free(fi);
                    Console.WriteLine($"PAL1_OK arch={RuntimeInformation.ProcessArchitecture}");
                    return 42;
                }
                finally
                {
                    try { Directory.Delete(tempDir.FullName, recursive: true); } catch { }
                    Object.Free(tempDir);
                }
            }
        }
        """);

    foreach (var (plat, arch, expectedArch, isArm64) in new[]
    {
        ("linux-x64", "x64", "X64", false),
        ("linux-arm64", "arm64", "Arm64", true),
    })
    {
        if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
        var outBin = Path.Combine(p5Dir, $"pal1-{arch}");
        var built = RunNcs("--platform", plat, "-O2", "-o", outBin, p5Src);
        var syms = built.Exit == 0 && File.Exists(outBin) ? RunExe(readelf, ["--dyn-syms", "-d", "-W", outBin]) : (Exit: -1, Output: "");
        Check(built.Exit == 0 && File.Exists(outBin) && syms.Exit == 0
            && syms.Output.Contains("[libc.so.6]", StringComparison.Ordinal)
            && !syms.Output.Contains("kernel32", StringComparison.OrdinalIgnoreCase)
            && !syms.Output.Contains("CreateFileW", StringComparison.Ordinal)
            && !syms.Output.Contains("ExitProcess", StringComparison.Ordinal),
            $"Linux Part 5 {plat} NativeCore PAL1 compiles cleanly with libc.so.6 and zero Win32 symbols: exit {built.Exit}, out '{built.Output.Trim()}', err '{built.Error.Trim()}'");
        if (hasWsl && built.Exit == 0 && File.Exists(outBin))
        {
            var ran = RunExe(linuxToolExe, ["run", "--arch", arch, outBin, "--", "alpha", "beta 42"]);
            Check(ran.Exit == 42 && ran.Output.Contains($"PAL1_OK arch={expectedArch}", StringComparison.Ordinal),
                $"WSL2 {plat} live NativeCore PAL1 (Console, Env, Path, File/Dir, stat/statvfs, DriveInfo, symlinks, RandomAccess, MMF, inotify FSW, NativeLibrary, StackTrace) returns 42: exit {ran.Exit}, out '{ran.Output}'");
        }
    }

    // Linux Part 6: NativeCore Linux PAL Part 2 — Threads, ThreadPool, Task/async/await, Synchronization,
    // Processes (posix_spawnp, stdout/stderr pipes, WorkingDirectory, Kill), NamedPipeServerStream (SafePipeHandle),
    // DNS (Linux addrinfo), Sockets (IPv4 TCP, IPv6 DualMode + SO_* option translation, Unix domain sockets, Select, NetworkStream).
    var p6Dir = Directory.CreateDirectory(Path.Combine(work, "linux-p6")).FullName;
    var p6Src = Path.Combine(p6Dir, "LinuxPal2.cs");
    File.WriteAllText(p6Src,
        """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.IO;
        using System.IO.Pipes;
        using System.Net;
        using System.Net.Sockets;
        using System.Runtime.InteropServices;
        using System.Text;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Win32.SafeHandles;

        static class Program
        {
            static ManualResetEventSlim? s_mre;
            static SemaphoreSlim? s_sem;

            static int Fail(int code, string detail)
            {
                Console.Error.WriteLine($"FAIL {code}: {detail}");
                return code;
            }

            static async Task<int> ComputeAsync(int a, int b)
            {
                await Task.Delay(15);
                return await Task.Run(() => a * 10 + b);
            }

            static int Main()
            {
                // 1. Threading, Locks, Events, Semaphore, ThreadPool, async/await
                int mainTid = Thread.CurrentThread.ManagedThreadId;
                int workerTid = 0;
                int sharedCounter = 0;
                var gate = new object();
                var threads = new Thread[4];
                for (int i = 0; i < 4; i++)
                {
                    threads[i] = new Thread(() =>
                    {
                        if (Volatile.Read(ref workerTid) == 0)
                            Interlocked.CompareExchange(ref workerTid, Thread.CurrentThread.ManagedThreadId, 0);
                        for (int k = 0; k < 250; k++)
                        {
                            lock (gate) sharedCounter++;
                        }
                    });
                    threads[i].Start();
                }
                for (int i = 0; i < 4; i++) threads[i].Join();
                if (sharedCounter != 1000) return Fail(10, $"counter={sharedCounter}");
                if (workerTid == 0 || workerTid == mainTid) return Fail(11, $"tid main={mainTid} worker={workerTid}");

                s_mre = new ManualResetEventSlim(false);
                ThreadPool.QueueUserWorkItem(_ => s_mre!.Set());
                if (!s_mre.Wait(5000)) return Fail(12, "ManualResetEventSlim timeout");
                s_sem = new SemaphoreSlim(0, 1);
                ThreadPool.QueueUserWorkItem(_ => s_sem!.Release());
                if (!s_sem.Wait(5000)) return Fail(13, "SemaphoreSlim timeout");

                int asyncVal = ComputeAsync(4, 2).GetAwaiter().GetResult();
                if (asyncVal != 42) return Fail(14, $"asyncVal={asyncVal}");

                // 2. Process: stdout + stderr + exit code + WorkingDirectory + Kill
                {
                    var psi = new ProcessStartInfo("/bin/sh");
                    psi.ArgumentList.Add("-c");
                    psi.ArgumentList.Add("echo out_hello; echo err_world >&2; exit 7");
                    psi.RedirectStandardOutput = true;
                    psi.RedirectStandardError = true;
                    using var p = Process.Start(psi);
                    p.WaitForExit();
                    string sout = p.StandardOutput.ReadToEnd().Trim();
                    string serr = p.StandardError.ReadToEnd().Trim();
                    if (p.ExitCode != 7 || sout != "out_hello" || serr != "err_world")
                        return Fail(20, $"proc exit={p.ExitCode} out='{sout}' err='{serr}'");
                }
                {
                    var psi = new ProcessStartInfo("/bin/pwd");
                    psi.WorkingDirectory = "/tmp";
                    psi.RedirectStandardOutput = true;
                    using var p = Process.Start(psi);
                    p.WaitForExit();
                    string pwd = p.StandardOutput.ReadToEnd().Trim();
                    if (p.ExitCode != 0 || pwd != "/tmp")
                        return Fail(21, $"pwd exit={p.ExitCode} out='{pwd}'");
                }
                {
                    var psi = new ProcessStartInfo("/bin/sleep");
                    psi.ArgumentList.Add("30");
                    using var p = Process.Start(psi);
                    Thread.Sleep(50);
                    if (p.HasExited) return Fail(22, "sleep exited prematurely");
                    p.Kill();
                    if (!p.WaitForExit(5000)) return Fail(23, "killed process did not exit");
                    if (p.ExitCode == 0) return Fail(24, $"killed exit={p.ExitCode}");
                }

                // 3. DNS & IPAddress
                string hostName = Dns.GetHostName();
                if (string.IsNullOrEmpty(hostName)) return Fail(30, "GetHostName empty");
                var addrs = Dns.GetHostAddresses("localhost");
                bool sawLoopback = false;
                for (int i = 0; i < addrs.Length; i++)
                {
                    if (IPAddress.IsLoopback(addrs[i])) sawLoopback = true;
                }
                if (!sawLoopback) return Fail(31, $"localhost addrs={addrs.Length}");
                if (!IPAddress.TryParse("::1", out var v6) || v6 == null || v6.ToString() != "::1") return Fail(32, "IPv6 parse");

                // 4. TcpListener / TcpClient IPv4 loopback + NetworkStream sync & async + options
                {
                    using var listener = new TcpListener(IPAddress.Loopback, 0);
                    listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                    listener.Start();
                    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                    if (port <= 0) return Fail(40, $"port={port}");

                    string serverGot = "";
                    var acceptTask = Task.Run(() =>
                    {
                        using var srv = listener.AcceptTcpClient();
                        srv.NoDelay = true;
                        srv.ReceiveTimeout = 5000;
                        srv.SendTimeout = 5000;
                        if (!srv.NoDelay || srv.ReceiveTimeout < 4000) return 1;
                        using var ns = srv.GetStream();
                        byte[] buf = new byte[64];
                        int n = ns.Read(buf, 0, buf.Length);
                        serverGot = Encoding.UTF8.GetString(buf, 0, n);
                        byte[] reply = Encoding.UTF8.GetBytes("pong:" + serverGot);
                        ns.Write(reply, 0, reply.Length);
                        return 0;
                    });

                    using var client = new TcpClient();
                    client.Connect(IPAddress.Loopback, port);
                    client.NoDelay = true;
                    using var cns = client.GetStream();
                    byte[] msg = Encoding.UTF8.GetBytes("ping");
                    cns.WriteAsync(msg, 0, msg.Length).GetAwaiter().GetResult();
                    byte[] rbuf = new byte[64];
                    int rn = cns.ReadAsync(rbuf, 0, rbuf.Length).GetAwaiter().GetResult();
                    string clientGot = Encoding.UTF8.GetString(rbuf, 0, rn);
                    int srvRc = acceptTask.GetAwaiter().GetResult();
                    if (srvRc != 0 || serverGot != "ping" || clientGot != "pong:ping")
                        return Fail(41, $"tcp4 srvRc={srvRc} s='{serverGot}' c='{clientGot}'");
                }

                // 5. Socket IPv6 DualMode + Select + Available + Blocking
                if (Socket.OSSupportsIPv6)
                {
                    using var s6 = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp);
                    s6.DualMode = true;
                    if (!s6.DualMode) return Fail(50, "DualMode get false");
                    s6.Bind(new IPEndPoint(IPAddress.IPv6Loopback, 0));
                    s6.Listen(4);
                    int port6 = ((IPEndPoint)s6.LocalEndPoint!).Port;

                    using var c6 = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp);
                    var accTask = s6.AcceptAsync();
                    c6.Connect(new IPEndPoint(IPAddress.IPv6Loopback, port6));
                    using var a6 = accTask.GetAwaiter().GetResult();
                    if (a6.AddressFamily != AddressFamily.InterNetworkV6) return Fail(51, $"a6 fam={a6.AddressFamily}");
                    c6.Send(Encoding.UTF8.GetBytes("v6ok"));
                    var readList = new List<Socket>();
                    readList.Add(a6);
                    Socket.Select(readList, null, null, 2_000_000);
                    if (readList.Count != 1) return Fail(52, $"Select count={readList.Count}");
                    if (a6.Available < 4) return Fail(53, $"Available={a6.Available}");
                    a6.Blocking = false;
                    if (a6.Blocking) return Fail(54, "Blocking=false");
                    a6.Blocking = true;
                    byte[] b6 = new byte[16];
                    int n6 = a6.Receive(b6);
                    if (Encoding.UTF8.GetString(b6, 0, n6) != "v6ok") return Fail(55, $"v6 recv='{Encoding.UTF8.GetString(b6, 0, n6)}'");
                }

                // 6. Unix domain socket + NamedPipeServerStream over connected fd (SafePipeHandle)
                {
                    var sockPath = Path.Combine(Path.GetTempPath(), $"ncp_p6_{Environment.ProcessId}.sock");
                    try { if (File.Exists(sockPath)) File.Delete(sockPath); } catch { }
                    try
                    {
                        using var usrv = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                        var ep = new UnixDomainSocketEndPoint(sockPath);
                        usrv.Bind(ep);
                        usrv.Listen(2);
                        var uaccTask = Task.Run(() => usrv.Accept());
                        using var ucli = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                        ucli.Connect(ep);
                        using var uacc = uaccTask.GetAwaiter().GetResult();

                        // Wrap client fd in NamedPipeServerStream (non-owning SafePipeHandle) to exercise Read/Write/WaitForConnection
                        using var pipeHandle = new SafePipeHandle(ucli.Handle, ownsHandle: false);
                        using var pipe = new NamedPipeServerStream(PipeDirection.InOut, false, false, pipeHandle);
                        pipe.WaitForConnection();
                        byte[] outBytes = Encoding.UTF8.GetBytes("uds_pipe");
                        pipe.Write(outBytes, 0, outBytes.Length);
                        byte[] gotSrv = new byte[16];
                        int gn = uacc.Receive(gotSrv);
                        if (Encoding.UTF8.GetString(gotSrv, 0, gn) != "uds_pipe")
                            return Fail(60, $"uds recv='{Encoding.UTF8.GetString(gotSrv, 0, gn)}'");
                        uacc.Send(Encoding.UTF8.GetBytes("uds_ack"));
                        byte[] gotCli = new byte[16];
                        int pn = pipe.Read(gotCli, 0, gotCli.Length);
                        if (Encoding.UTF8.GetString(gotCli, 0, pn) != "uds_ack")
                            return Fail(61, $"pipe read='{Encoding.UTF8.GetString(gotCli, 0, pn)}'");
                        pipe.Disconnect();
                    }
                    finally
                    {
                        try { if (File.Exists(sockPath)) File.Delete(sockPath); } catch { }
                    }
                }

                Console.WriteLine($"PAL2_OK arch={RuntimeInformation.ProcessArchitecture}");
                return 66;
            }
        }
        """);

    foreach (var (plat, arch, expectedArch, isArm64) in new[]
    {
        ("linux-x64", "x64", "X64", false),
        ("linux-arm64", "arm64", "Arm64", true),
    })
    {
        if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
        var outBin = Path.Combine(p6Dir, $"pal2-{arch}");
        var built = RunNcs("--platform", plat, "-O2", "-o", outBin, p6Src);
        var syms = built.Exit == 0 && File.Exists(outBin) ? RunExe(readelf, ["--dyn-syms", "-d", "-W", outBin]) : (Exit: -1, Output: "");
        Check(built.Exit == 0 && File.Exists(outBin) && syms.Exit == 0
            && syms.Output.Contains("[libc.so.6]", StringComparison.Ordinal)
            && !syms.Output.Contains("ws2_32", StringComparison.OrdinalIgnoreCase)
            && !syms.Output.Contains("WSAStartup", StringComparison.Ordinal)
            && !syms.Output.Contains("CreateProcessW", StringComparison.Ordinal),
            $"Linux Part 6 {plat} NativeCore PAL2 compiles cleanly with libc.so.6 and zero Win32/Winsock symbols: exit {built.Exit}, out '{built.Output.Trim()}', err '{built.Error.Trim()}'");
        if (hasWsl && built.Exit == 0 && File.Exists(outBin))
        {
            var ran = RunExe(linuxToolExe, ["run", "--arch", arch, outBin]);
            Check(ran.Exit == 66 && ran.Output.Contains($"PAL2_OK arch={expectedArch}", StringComparison.Ordinal),
                $"WSL2 {plat} live NativeCore PAL2 (Threads, Sync, Task/async, Process, DNS, IPv4/IPv6 Sockets, UDS, NamedPipe) returns 66: exit {ran.Exit}, out '{ran.Output}'");
        }
    }

    // Linux Part 7: NativeCore Linux PAL Part 3 — Dynamic versioned ICU (CultureInfo, CompareInfo, Normalization,
    // IdnMapping), TZif TimeZoneInfo (/usr/share/zoneinfo, DST, Windows<->IANA), Crypto (RandomNumberGenerator,
    // SHA256, HMACSHA256, PBKDF2-SHA1/SHA256 RFC vectors), and OpenSSL 3 SslStream + Linux CA trust/hostname checks.
    var p7Dir = Directory.CreateDirectory(Path.Combine(work, "linux-p7")).FullName;
    var p7Src = Path.Combine(p7Dir, "LinuxPal3.cs");
    File.WriteAllText(p7Src,
        """
        #nullable enable
        using System;
        using System.Diagnostics;
        using System.Globalization;
        using System.IO;
        using System.Net;
        using System.Net.Security;
        using System.Net.Sockets;
        using System.Runtime.InteropServices;
        using System.Security.Authentication;
        using System.Security.Cryptography;
        using System.Text;

        static class Program
        {
            static bool s_sawCert;
            static SslPolicyErrors s_sawUntrustedErr;
            static SslPolicyErrors s_sawMismatchErr;

            static int Fail(int code, string detail)
            {
                Console.Error.WriteLine($"FAIL {code}: {detail}");
                return code;
            }

            static string ToHex(byte[] bytes)
            {
                const string hex = "0123456789ABCDEF";
                var chars = new char[bytes.Length * 2];
                for (int i = 0; i < bytes.Length; i++)
                {
                    chars[i * 2] = hex[bytes[i] >> 4];
                    chars[i * 2 + 1] = hex[bytes[i] & 0xF];
                }
                return new string(chars);
            }

            static int Main()
            {
                bool isX64 = RuntimeInformation.ProcessArchitecture == Architecture.X64;

                // 1. TZif TimeZoneInfo (/usr/share/zoneinfo + DST transitions)
                var localTz = TimeZoneInfo.Local;
                if (string.IsNullOrEmpty(localTz.Id)) return Fail(10, "Local TZ id empty");
                var ny = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
                var nyWinter = ny.GetUtcOffset(new DateTime(2025, 1, 15, 12, 0, 0, DateTimeKind.Utc));
                var nySummer = ny.GetUtcOffset(new DateTime(2025, 7, 15, 12, 0, 0, DateTimeKind.Utc));
                if (nyWinter != TimeSpan.FromHours(-5) || nySummer != TimeSpan.FromHours(-4))
                    return Fail(11, $"NY offsets w={nyWinter} s={nySummer}");
                var tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
                if (tokyo.GetUtcOffset(new DateTime(2025, 7, 15, 12, 0, 0, DateTimeKind.Utc)) != TimeSpan.FromHours(9))
                    return Fail(12, "Tokyo offset");
                var allTzs = TimeZoneInfo.GetSystemTimeZones();
                if (allTzs.Count < 50) return Fail(13, $"tz count={allTzs.Count}");

                // 2. Dynamic versioned ICU (present on x64 WSL2; graceful fallback on minimal arm64)
                if (isX64)
                {
                    var fr = new CultureInfo("fr-FR");
                    if (fr.NumberFormat.NumberDecimalSeparator != ",")
                        return Fail(20, $"fr decimal sep='{fr.NumberFormat.NumberDecimalSeparator}'");
                    string nfd = "e\u0301";
                    string nfc = nfd.Normalize(NormalizationForm.FormC);
                    if (nfc != "\u00e9" || !nfc.IsNormalized(NormalizationForm.FormC))
                        return Fail(21, $"Normalize FormC len={nfc.Length}");
                    var uri = new Uri("https://m\u00fcnchen.de/");
                    if (uri.IdnHost != "xn--mnchen-3ya.de")
                        return Fail(22, $"IdnHost='{uri.IdnHost}'");
                    var de = new CultureInfo("de-DE");
                    if (de.CompareInfo.Compare("strasse", "STRASSE", CompareOptions.IgnoreCase) != 0)
                        return Fail(23, "CompareInfo IgnoreCase");
                    var est = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
                    if (est.GetUtcOffset(new DateTime(2025, 7, 15, 12, 0, 0, DateTimeKind.Utc)) != TimeSpan.FromHours(-4))
                        return Fail(24, $"Windows TZ EST offset={est.BaseUtcOffset}");
                }
                else
                {
                    // Verify graceful operation when ICU is absent on minimal sysroot.
                    var inv = CultureInfo.InvariantCulture;
                    if (inv.NumberFormat.NumberDecimalSeparator != ".")
                        return Fail(25, "InvariantCulture decimal sep");
                }

                // 3. Crypto: RandomNumberGenerator, SHA256, HMACSHA256, PBKDF2-SHA1/SHA256, FixedTimeEquals
                byte[] r1 = RandomNumberGenerator.GetBytes(32);
                byte[] r2 = RandomNumberGenerator.GetBytes(32);
                bool anyNonZero = false, anyDiff = false;
                for (int i = 0; i < 32; i++)
                {
                    if (r1[i] != 0) anyNonZero = true;
                    if (r1[i] != r2[i]) anyDiff = true;
                }
                if (!anyNonZero || !anyDiff) return Fail(30, "RNG entropy");

                byte[] sha = SHA256.HashData(Encoding.UTF8.GetBytes("abc"));
                if (ToHex(sha) != "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD")
                    return Fail(31, $"SHA256={ToHex(sha)}");

                byte[] hmac = HMACSHA256.HashData(Encoding.UTF8.GetBytes("key"), Encoding.UTF8.GetBytes("The quick brown fox jumps over the lazy dog"));
                if (ToHex(hmac) != "F7BC83F430538424B13298E6AA6FB143EF4D59A14946175997479DBC2D1A3CD8")
                    return Fail(32, $"HMACSHA256={ToHex(hmac)}");

                // RFC 6070 PBKDF2-HMAC-SHA1("password", "salt", 1, 20)
                byte[] dk1 = Rfc2898DeriveBytes.Pbkdf2("password", Encoding.UTF8.GetBytes("salt"), 1, HashAlgorithmName.SHA1, 20);
                if (ToHex(dk1) != "0C60C80F961F0E71F3A9B524AF6012062FE037A6")
                    return Fail(33, $"PBKDF2-SHA1={ToHex(dk1)}");

                // RFC 7914 PBKDF2-HMAC-SHA256("password", "salt", 2, 32)
                byte[] dk256 = Rfc2898DeriveBytes.Pbkdf2("password", Encoding.UTF8.GetBytes("salt"), 2, HashAlgorithmName.SHA256, 32);
                if (ToHex(dk256) != "AE4D0C95AF6B46D32D0ADFF928F06DD02A303F8EF3C251DFD6E2D85A95474C43")
                    return Fail(34, $"PBKDF2-SHA256={ToHex(dk256)}");

                if (!CryptographicOperations.FixedTimeEquals(dk256, dk256) || CryptographicOperations.FixedTimeEquals(dk1, dk256))
                    return Fail(35, "FixedTimeEquals");

                // 4. OpenSSL 3 SslStream + Linux CA trust store & hostname verification
                if (isX64)
                {
                    var tmp = Directory.CreateTempSubdirectory("ncp_p7_tls_");
                    try
                    {
                        string certPath = Path.Combine(tmp.FullName, "server.crt");
                        string keyPath = Path.Combine(tmp.FullName, "server.key");
                        string pyPath = Path.Combine(tmp.FullName, "tls_srv.py");

                        // Generate self-signed cert with SAN=DNS:localhost
                        var genPsi = new ProcessStartInfo("/usr/bin/openssl");
                        genPsi.ArgumentList.Add("req");
                        genPsi.ArgumentList.Add("-x509");
                        genPsi.ArgumentList.Add("-newkey"); genPsi.ArgumentList.Add("rsa:2048");
                        genPsi.ArgumentList.Add("-keyout"); genPsi.ArgumentList.Add(keyPath);
                        genPsi.ArgumentList.Add("-out"); genPsi.ArgumentList.Add(certPath);
                        genPsi.ArgumentList.Add("-days"); genPsi.ArgumentList.Add("1");
                        genPsi.ArgumentList.Add("-nodes");
                        genPsi.ArgumentList.Add("-subj"); genPsi.ArgumentList.Add("/CN=localhost");
                        genPsi.ArgumentList.Add("-addext"); genPsi.ArgumentList.Add("subjectAltName=DNS:localhost,IP:127.0.0.1");
                        genPsi.RedirectStandardOutput = true;
                        genPsi.RedirectStandardError = true;
                        using (var gp = Process.Start(genPsi))
                        {
                            gp.WaitForExit();
                            if (gp.ExitCode != 0) return Fail(40, $"openssl req failed: {gp.StandardError.ReadToEnd()}");
                        }

                        // Write local TLS echo server that handles 4 connections and exits
                        File.WriteAllText(pyPath,
                            "import socket, ssl, sys\n" +
                            "ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)\n" +
                            "ctx.load_cert_chain(sys.argv[1], sys.argv[2])\n" +
                            "srv = socket.socket(socket.AF_INET, socket.SOCK_STREAM)\n" +
                            "srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)\n" +
                            "srv.bind(('127.0.0.1', 0))\n" +
                            "srv.listen(8)\n" +
                            "print(srv.getsockname()[1], flush=True)\n" +
                            "for _ in range(4):\n" +
                            "    conn, _ = srv.accept()\n" +
                            "    try:\n" +
                            "        with ctx.wrap_socket(conn, server_side=True) as tls:\n" +
                            "            data = tls.recv(1024)\n" +
                            "            if data:\n" +
                            "                tls.sendall(b'TLS_ECHO:' + data)\n" +
                            "    except Exception:\n" +
                            "        pass\n" +
                            "    finally:\n" +
                            "        try: conn.close()\n" +
                            "        except Exception: pass\n" +
                            "srv.close()\n");

                        var srvPsi = new ProcessStartInfo("/usr/bin/python3");
                        srvPsi.ArgumentList.Add(pyPath);
                        srvPsi.ArgumentList.Add(certPath);
                        srvPsi.ArgumentList.Add(keyPath);
                        srvPsi.RedirectStandardOutput = true;
                        srvPsi.RedirectStandardError = true;
                        using var srvProc = Process.Start(srvPsi);
                        string? portLine = srvProc.StandardOutput.ReadLine();
                        if (string.IsNullOrEmpty(portLine) || !int.TryParse(portLine.Trim(), out int port))
                            return Fail(41, $"tls server port='{portLine}' err='{srvProc.StandardError.ReadToEnd()}'");

                        // 4A. Untrusted self-signed cert rejected by default validation
                        bool rejectedUntrusted = false;
                        using (var tc = new TcpClient())
                        {
                            tc.Connect(IPAddress.Loopback, port);
                            using var ssl = new SslStream(tc.GetStream(), false);
                            try { ssl.AuthenticateAsClient("localhost"); }
                            catch (AuthenticationException) { rejectedUntrusted = true; }
                        }
                        if (!rejectedUntrusted) return Fail(42, "untrusted cert was not rejected");

                        // 4B. Self-signed cert inspected via callback -> RemoteCertificateChainErrors, accepted -> encrypted echo
                        s_sawUntrustedErr = SslPolicyErrors.None;
                        s_sawCert = false;
                        using (var tc = new TcpClient())
                        {
                            tc.Connect(IPAddress.Loopback, port);
                            using var ssl = new SslStream(tc.GetStream(), false, (s, c, ch, err) =>
                            {
                                s_sawCert = c != null && c.GetRawCertData().Length > 100;
                                s_sawUntrustedErr = err;
                                return true;
                            });
                            ssl.AuthenticateAsClient("localhost");
                            if (!ssl.IsAuthenticated || !s_sawCert || s_sawUntrustedErr != SslPolicyErrors.RemoteCertificateChainErrors)
                                return Fail(43, $"4B auth={ssl.IsAuthenticated} cert={s_sawCert} err={s_sawUntrustedErr}");
                            byte[] req = Encoding.UTF8.GetBytes("hello_tls");
                            ssl.Write(req, 0, req.Length);
                            byte[] resp = new byte[64];
                            int rn = ssl.Read(resp, 0, resp.Length);
                            string got = Encoding.UTF8.GetString(resp, 0, rn);
                            if (got != "TLS_ECHO:hello_tls") return Fail(44, $"4B echo='{got}'");
                        }

                        // 4C. Trust self-signed cert via SSL_CERT_FILE -> SslPolicyErrors.None for localhost
                        Environment.SetEnvironmentVariable("SSL_CERT_FILE", certPath);
                        using (var tc = new TcpClient())
                        {
                            tc.Connect(IPAddress.Loopback, port);
                            using var ssl = new SslStream(tc.GetStream(), false);
                            ssl.AuthenticateAsClient("localhost");
                            byte[] req = Encoding.UTF8.GetBytes("trusted_ok");
                            ssl.Write(req, 0, req.Length);
                            byte[] resp = new byte[64];
                            int rn = ssl.Read(resp, 0, resp.Length);
                            if (Encoding.UTF8.GetString(resp, 0, rn) != "TLS_ECHO:trusted_ok")
                                return Fail(45, "4C trusted echo");
                        }

                        // 4D. Trusted CA + wrong hostname -> RemoteCertificateNameMismatch
                        s_sawMismatchErr = SslPolicyErrors.None;
                        using (var tc = new TcpClient())
                        {
                            tc.Connect(IPAddress.Loopback, port);
                            using var ssl = new SslStream(tc.GetStream(), false, (s, c, ch, err) =>
                            {
                                s_sawMismatchErr = err;
                                return false;
                            });
                            bool threw = false;
                            try { ssl.AuthenticateAsClient("wrong.example.test"); }
                            catch (AuthenticationException) { threw = true; }
                            if (!threw || s_sawMismatchErr != SslPolicyErrors.RemoteCertificateNameMismatch)
                                return Fail(46, $"4D threw={threw} err={s_sawMismatchErr}");
                        }
                        Environment.SetEnvironmentVariable("SSL_CERT_FILE", null);
                        srvProc.WaitForExit(3000);
                    }
                    finally
                    {
                        try { Directory.Delete(tmp.FullName, recursive: true); } catch { }
                    }
                }
                else
                {
                    // Minimal arm64 sysroot has no libssl.so.3: verify SslStream throws PlatformNotSupportedException cleanly.
                    bool sawPnse = false;
                    using var ms = new MemoryStream();
                    using var ssl = new SslStream(ms, true);
                    try { ssl.AuthenticateAsClient("localhost"); }
                    catch (PlatformNotSupportedException) { sawPnse = true; }
                    if (!sawPnse) return Fail(47, "expected PNSE when libssl.so.3 absent");
                }

                Console.WriteLine($"PAL3_OK arch={RuntimeInformation.ProcessArchitecture}");
                return 77;
            }
        }
        """);

    foreach (var (plat, arch, expectedArch, isArm64) in new[]
    {
        ("linux-x64", "x64", "X64", false),
        ("linux-arm64", "arm64", "Arm64", true),
    })
    {
        if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
        var outBin = Path.Combine(p7Dir, $"pal3-{arch}");
        var built = RunNcs("--platform", plat, "-O2", "-o", outBin, p7Src);
        var syms = built.Exit == 0 && File.Exists(outBin) ? RunExe(readelf, ["--dyn-syms", "-d", "-W", outBin]) : (Exit: -1, Output: "");
        Check(built.Exit == 0 && File.Exists(outBin) && syms.Exit == 0
            && syms.Output.Contains("[libc.so.6]", StringComparison.Ordinal)
            && !syms.Output.Contains("bcrypt", StringComparison.OrdinalIgnoreCase)
            && !syms.Output.Contains("secur32", StringComparison.OrdinalIgnoreCase)
            && !syms.Output.Contains("Security.framework", StringComparison.Ordinal),
            $"Linux Part 7 {plat} NativeCore PAL3 compiles cleanly with libc.so.6 and zero Win32/Darwin security symbols: exit {built.Exit}, out '{built.Output.Trim()}', err '{built.Error.Trim()}'");
        if (hasWsl && built.Exit == 0 && File.Exists(outBin))
        {
            var ran = RunExe(linuxToolExe, ["run", "--arch", arch, outBin]);
            Check(ran.Exit == 77 && ran.Output.Contains($"PAL3_OK arch={expectedArch}", StringComparison.Ordinal),
                $"WSL2 {plat} live NativeCore PAL3 (ICU, TZif TimeZoneInfo, RNG, SHA256/HMAC/PBKDF2, OpenSSL 3 SslStream) returns 77: exit {ran.Exit}, out '{ran.Output}'");
        }
    }

    // Linux Part 8: Embedded & split DWARF v5 debug information (-O0 default -g and -O2 -g), llvm-dwarfdump --verify,
    // Linker.SplitElfDebugSymbols (--only-keep-debug / --strip-debug / --add-gnu-debuglink), and live stack trace
    // file:line symbolization (both embedded DWARF and split .debug) in WSL2 on linux-x64 and linux-arm64.
    var p8Dir = Directory.CreateDirectory(Path.Combine(work, "linux-p8")).FullName;
    var p8Src = Path.Combine(p8Dir, "LinuxDwarf.cs");
    File.WriteAllText(p8Src,
        """
        #nullable enable
        using System;
        using System.Runtime.CompilerServices;

        static class Program
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            static void DeepBoom(int x)
            {
                if (x > 0) throw new InvalidOperationException("dwarf_boom");
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            static int FaultBoom(int[]? arr)
            {
                return arr!.Length;
            }

            static int Main()
            {
                string trace1 = "";
                try { DeepBoom(1); }
                catch (InvalidOperationException ex) { trace1 = ex.StackTrace ?? ""; }

                string trace2 = "";
                try { _ = FaultBoom(null); }
                catch (NullReferenceException ex) { trace2 = ex.StackTrace ?? ""; }

                Console.WriteLine("T1=" + trace1.Replace('\n', '|'));
                Console.WriteLine("T2=" + trace2.Replace('\n', '|'));
                return (trace1.Contains("   at ", StringComparison.Ordinal) && trace2.Contains("   at ", StringComparison.Ordinal)) ? 88 : 1;
            }
        }
        """);

    var dwarfdump = NativeCompiler.Llvm.Toolchain.LlvmDwarfdump;
    foreach (var (plat, arch, isArm64) in new[]
    {
        ("linux-x64", "x64", false),
        ("linux-arm64", "arm64", true),
    })
    {
        if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;

        // 1. -O0 (embedded DWARF v4 by default)
        var binO0 = Path.Combine(p8Dir, $"dwarf-o0-{arch}");
        var builtO0 = RunNcs("--platform", plat, "-O0", "-o", binO0, p8Src);
        var secsO0 = builtO0.Exit == 0 ? RunExe(readelf, ["-S", "-W", binO0]) : (Exit: -1, Output: "");
        var nameO0 = builtO0.Exit == 0 ? RunExe(dwarfdump, ["--regex", "--name=DeepBoom", binO0]) : (Exit: -1, Output: "");
        var srcO0 = builtO0.Exit == 0 ? RunExe(dwarfdump, ["--show-sources", binO0]) : (Exit: -1, Output: "");
        Check(builtO0.Exit == 0 && secsO0.Exit == 0 && nameO0.Exit == 0 && srcO0.Exit == 0
            && secsO0.Output.Contains(".debug_info", StringComparison.Ordinal)
            && secsO0.Output.Contains(".debug_line", StringComparison.Ordinal)
            && secsO0.Output.Contains(".note.gnu.build-id", StringComparison.Ordinal)
            && nameO0.Output.Contains("DW_TAG_subprogram", StringComparison.Ordinal)
            && nameO0.Output.Contains("DeepBoom", StringComparison.Ordinal)
            && srcO0.Output.Contains("LinuxDwarf.cs", StringComparison.Ordinal),
            $"Linux Part 8 {plat} -O0 embeds DWARF v4 with DeepBoom + LinuxDwarf.cs + build-id: build={builtO0.Exit}");

        // 2. -O2 -g + SplitElfDebugSymbols (.debug + .gnu_debuglink)
        var binO2 = Path.Combine(p8Dir, $"dwarf-o2-{arch}");
        var builtO2 = RunNcs("--platform", plat, "-O2", "-g", "-o", binO2, p8Src);
        var splitRes = builtO2.Exit == 0 ? NativeCompiler.Linker.Linker.SplitElfDebugSymbols(binO2) : new(false, "build failed");
        var debugFile = binO2 + ".debug";
        var secsStripped = splitRes.Succeeded ? RunExe(readelf, ["-S", "-W", binO2]) : (Exit: -1, Output: "");
        var verifySplit = splitRes.Succeeded && File.Exists(debugFile) ? RunExe(dwarfdump, ["--verify", debugFile]) : (Exit: -1, Output: "");
        var nameSplit = splitRes.Succeeded && File.Exists(debugFile) ? RunExe(dwarfdump, ["--regex", "--name=DeepBoom", debugFile]) : (Exit: -1, Output: "");
        var srcSplit = splitRes.Succeeded && File.Exists(debugFile) ? RunExe(dwarfdump, ["--show-sources", debugFile]) : (Exit: -1, Output: "");
        Check(builtO2.Exit == 0 && splitRes.Succeeded && File.Exists(debugFile)
            && secsStripped.Exit == 0 && verifySplit.Exit == 0 && nameSplit.Exit == 0 && srcSplit.Exit == 0
            && secsStripped.Output.Contains(".gnu_debuglink", StringComparison.Ordinal)
            && !secsStripped.Output.Contains(".debug_info", StringComparison.Ordinal)
            && nameSplit.Output.Contains("DW_TAG_subprogram", StringComparison.Ordinal)
            && nameSplit.Output.Contains("DeepBoom", StringComparison.Ordinal)
            && srcSplit.Output.Contains("LinuxDwarf.cs", StringComparison.Ordinal),
            $"Linux Part 8 {plat} -O2 -g splits valid DWARF v4 into .debug with .gnu_debuglink: build={builtO2.Exit}, split={splitRes.Succeeded} '{splitRes.Output}', verify={verifySplit.Exit} '{verifySplit.Output.Trim()}'");

        if (hasWsl && builtO0.Exit == 0 && builtO2.Exit == 0 && splitRes.Succeeded)
        {
            var ranO0 = RunExe(linuxToolExe, ["run", "--arch", arch, binO0]);
            var ranSplit = RunExe(linuxToolExe, ["run", "--arch", arch, binO2]);
            Check(ranO0.Exit == 88
                && ranO0.Output.Contains("DeepBoom", StringComparison.Ordinal)
                && ranO0.Output.Contains("LinuxDwarf.cs:line ", StringComparison.Ordinal)
                && ranO0.Output.Contains("FaultBoom", StringComparison.Ordinal),
                $"WSL2 {plat} -O0 live exception & fault stack trace (embedded DWARF) returns 88: exit {ranO0.Exit}, out '{ranO0.Output}'");
            Check(ranSplit.Exit == 88
                && ranSplit.Output.Contains("DeepBoom", StringComparison.Ordinal)
                && ranSplit.Output.Contains("LinuxDwarf.cs:line ", StringComparison.Ordinal)
                && ranSplit.Output.Contains("FaultBoom", StringComparison.Ordinal),
                $"WSL2 {plat} -O2 -g live exception & fault stack trace (split .debug via .gnu_debuglink) returns 88: exit {ranSplit.Exit}, out '{ranSplit.Output}'");
        }
    }

    // Linux Part 9: Native Pascal (npas) Linux cross-compilation, LINUX/LINUX64/POSIX/UNIX defines,
    // --build-rtl for linux-x64 and linux-arm64, comprehensive POSIX RTL live execution (TOSVersion, ParamStr,
    // TFile/TDirectory/FindFirst/stat/readdir, CreateGUID, TStopwatch, TThread/TCriticalSection/TEvent,
    // exceptions, TRegEx), Pascal --target dll (.so), and cross-language Pascal + C# (ncp) on Linux.
    var p9Dir = Directory.CreateDirectory(Path.Combine(work, "linux-p9")).FullName;
    var p9RtlDir = Path.Combine(p9Dir, "rtl");
    Directory.CreateDirectory(p9RtlDir);
    var srcRtlFolder = NativePascal.Helpers.RuntimeLibrary.Folder!;
    foreach (var pasFile in Directory.EnumerateFiles(srcRtlFolder, "*.pas"))
        File.Copy(pasFile, Path.Combine(p9RtlDir, Path.GetFileName(pasFile)), overwrite: true);

    var p9Dpr = Path.Combine(p9Dir, "LinuxPascal.dpr");
    File.WriteAllText(p9Dpr,
        """
        program LinuxPascal;
        {$APPTYPE CONSOLE}
        uses
          System.Types,
          System.SysUtils,
          System.Classes,
          System.IOUtils,
          System.SyncObjs,
          System.Diagnostics,
          System.DateUtils,
          System.RegularExpressions;

        var
          CS: TCriticalSection;
          Ev: TEvent;
          SharedVal: Integer;

        type
          TWorker = class(TThread)
          protected
            procedure Execute; override;
          end;

        procedure TWorker.Execute;
        var
          I: Integer;
        begin
          for I := 1 to 100 do
          begin
            CS.Acquire;
            try
              Inc(SharedVal);
            finally
              CS.Release;
            end;
          end;
          Ev.SetEvent;
        end;

        procedure Fail(Code: Integer; const Msg: string);
        begin
          Writeln('FAIL ', Code, ': ', Msg);
          Halt(Code);
        end;

        var
          ArchTag, TmpDir, F1, F2, Found: string;
          Files: TStringDynArray;
          G1, G2: TGUID;
          SW: TStopwatch;
          W: TWorker;
          Caught: Boolean;
        begin
          {$IFNDEF LINUX} Fail(1, 'LINUX not defined'); {$ENDIF}
          {$IFNDEF LINUX64} Fail(2, 'LINUX64 not defined'); {$ENDIF}
          {$IFNDEF POSIX} Fail(3, 'POSIX not defined'); {$ENDIF}
          {$IFNDEF UNIX} Fail(4, 'UNIX not defined'); {$ENDIF}
          {$IFDEF MSWINDOWS} Fail(5, 'MSWINDOWS defined'); {$ENDIF}
          {$IFDEF MACOS} Fail(6, 'MACOS defined'); {$ENDIF}
          {$IFDEF CPUX64} ArchTag := 'X64'; {$ENDIF}
          {$IFDEF CPUARM64} ArchTag := 'ARM64'; {$ENDIF}
          if ArchTag = '' then Fail(7, 'CPU arch define missing');

          if (TOSVersion.Platform <> TOSVersion.TPlatform.pfLinux) or (TOSVersion.Name <> 'Linux') then
            Fail(10, 'TOSVersion=' + TOSVersion.Name);

          if (ParamCount <> 2) or (ParamStr(1) <> 'hello') or (ParamStr(2) <> 'linux 99') then
            Fail(11, 'ParamCount=' + IntToStr(ParamCount) + ' p1=' + ParamStr(1) + ' p2=' + ParamStr(2));
          if (Length(ParamStr(0)) = 0) or (ParamStr(0)[1] <> '/') then
            Fail(12, 'ParamStr(0)=' + ParamStr(0));

          // Files, Directories, FindFirst/FindNext, stat/readdir
          TmpDir := TPath.Combine(TPath.GetTempPath, 'ncp_pas_p9_' + IntToStr(Integer(TThread.CurrentThread.ThreadID)));
          TDirectory.CreateDirectory(TmpDir);
          try
            F1 := TPath.Combine(TmpDir, 'alpha.txt');
            F2 := TPath.Combine(TmpDir, 'beta.txt');
            TFile.WriteAllText(F1, 'pascal-on-linux');
            if TFile.ReadAllText(F1) <> 'pascal-on-linux' then Fail(20, 'ReadAllText');
            if TFile.GetSize(F1) <> 15 then Fail(21, 'GetSize=' + IntToStr(TFile.GetSize(F1)));
            TFile.Copy(F1, F2, True);
            Files := TDirectory.GetFiles(TmpDir, '*.txt');
            if Length(Files) <> 2 then Fail(22, 'GetFiles=' + IntToStr(Length(Files)));
            Found := ExtractFileName(Files[0]) + ',' + ExtractFileName(Files[1]);
            if (Pos('alpha.txt', Found) = 0) or (Pos('beta.txt', Found) = 0) then Fail(23, 'Found=' + Found);
          finally
            TDirectory.Delete(TmpDir, True);
          end;

          // CreateGUID (getrandom)
          if (CreateGUID(G1) <> 0) or (CreateGUID(G2) <> 0) or (GUIDToString(G1) = GUIDToString(G2)) then
            Fail(30, 'CreateGUID');

          // TStopwatch (CLOCK_MONOTONIC = 1) & DateUtils
          SW := TStopwatch.StartNew;
          Sleep(15);
          SW.Stop;
          if SW.ElapsedMilliseconds < 5 then Fail(31, 'Stopwatch=' + IntToStr(SW.ElapsedMilliseconds));
          if DateTimeToUnix(Now, False) < 1700000000 then Fail(32, 'DateTimeToUnix');

          // TThread, TCriticalSection, TEvent
          SharedVal := 0;
          CS := TCriticalSection.Create;
          Ev := TEvent.Create(nil, True, False, '');
          try
            W := TWorker.Create(False);
            try
              if Ev.WaitFor(5000) <> wrSignaled then Fail(40, 'TEvent timeout');
              W.WaitFor;
            finally
              W.Free;
            end;
          finally
            Ev.Free;
            CS.Free;
          end;
          if SharedVal <> 100 then Fail(41, 'SharedVal=' + IntToStr(SharedVal));

          // Exceptions & RegEx
          Caught := False;
          try
            raise Exception.Create('pas_boom');
          except
            on E: Exception do
              Caught := E.Message = 'pas_boom';
          end;
          if not Caught then Fail(50, 'Exception not caught');
          if not TRegEx.IsMatch('linux-2026', '^linux-\d{4}$') then Fail(51, 'TRegEx');

          Writeln('PAS_OK arch=', ArchTag);
          Halt(99);
        end.
        """);

    var p9Unit = Path.Combine(p9Dir, "PasMathLib.pas");
    File.WriteAllText(p9Unit,
        """
        unit PasMathLib;
        interface
        function PasTripleAdd(A, B: Integer): Integer;
        implementation
        function PasTripleAdd(A, B: Integer): Integer;
        begin
          Result := A * 3 + B;
        end;
        end.
        """);

    var p9Cs = Path.Combine(p9Dir, "CallPas.cs");
    File.WriteAllText(p9Cs,
        """
        using System;
        static class Program
        {
            static int Main()
            {
                int v = PasMathLib.Unit.PasTripleAdd(10, 12);
                Console.WriteLine("ACROSS=" + v);
                return v == 42 ? 42 : 1;
            }
        }
        """);

    var p9Dll = Path.Combine(p9Dir, "PasExport.dpr");
    File.WriteAllText(p9Dll,
        """
        library PasExport;
        function PasAdd(A, B: Integer): Integer; cdecl;
        begin
          Result := A + B + 100;
        end;
        exports
          PasAdd;
        begin
        end.
        """);

    foreach (var (plat, arch, expectedArch, isArm64) in new[]
    {
        ("linux-x64", "x64", "X64", false),
        ("linux-arm64", "arm64", "ARM64", true),
    })
    {
        if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
        var buildRtl = RunNpas("--build-rtl", "--rtl", p9RtlDir, "--platform", plat);
        var rtlOutDir = Path.Combine(p9RtlDir, plat);
        var rtlCount = Directory.Exists(rtlOutDir) ? Directory.GetFiles(rtlOutDir, "*.nlib").Length : 0;
        Check(buildRtl.Exit == 0 && rtlCount >= 40,
            $"Linux Part 9 {plat} npas --build-rtl succeeds ({rtlCount} .nlib units): exit {buildRtl.Exit}, out '{buildRtl.Output.Trim()}'");

        var pasBin = Path.Combine(p9Dir, $"pas-app-{arch}");
        var builtPas = RunNpas("--platform", plat, "--rtl", p9RtlDir, "-O2", "-o", pasBin, p9Dpr);
        Check(builtPas.Exit == 0 && File.Exists(pasBin),
            $"Linux Part 9 {plat} npas compiles LinuxPascal.dpr: exit {builtPas.Exit}, out '{builtPas.Output.Trim()}', err '{builtPas.Error.Trim()}'");

        var pasSo = Path.Combine(p9Dir, $"libPasExport-{arch}.so");
        var builtSo = RunNpas("--platform", plat, "--rtl", p9RtlDir, "--target", "dll", "-o", pasSo, p9Dll);
        var soSyms = builtSo.Exit == 0 && File.Exists(pasSo) ? RunExe(readelf, ["--dyn-syms", "-W", pasSo]) : (Exit: -1, Output: "");
        Check(builtSo.Exit == 0 && File.Exists(pasSo) && soSyms.Exit == 0 && soSyms.Output.Contains("PasAdd", StringComparison.Ordinal),
            $"Linux Part 9 {plat} npas --target dll produces ELF .so exporting PasAdd: exit {builtSo.Exit}, out '{builtSo.Output.Trim()}'");

        var pasNlib = Path.Combine(p9Dir, $"PasMathLib-{arch}.nlib");
        var builtUnit = RunNpas("--platform", plat, "--rtl", p9RtlDir, "--emit-nlib", pasNlib, p9Unit);
        var acrossBin = Path.Combine(p9Dir, $"across-{arch}");
        var builtAcross = builtUnit.Exit == 0 ? RunNcs("--platform", plat, "--library-path", rtlOutDir, "-l", pasNlib, "-o", acrossBin, p9Cs) : (Exit: -1, Output: "", Error: "unit failed");
        Check(builtUnit.Exit == 0 && builtAcross.Exit == 0 && File.Exists(acrossBin),
            $"Linux Part 9 {plat} cross-language C# calling Pascal .nlib builds cleanly: unit={builtUnit.Exit}, cs={builtAcross.Exit}, out '{builtAcross.Output.Trim()}'");

        if (hasWsl && builtPas.Exit == 0 && File.Exists(pasBin))
        {
            var ranPas = RunExe(linuxToolExe, ["run", "--arch", arch, pasBin, "--", "hello", "linux 99"]);
            Check(ranPas.Exit == 99 && ranPas.Output.Contains($"PAS_OK arch={expectedArch}", StringComparison.Ordinal),
                $"WSL2 {plat} live LinuxPascal (defines, TOSVersion, ParamStr, TFile/TDirectory/stat/readdir, GUID, Stopwatch, TThread/SyncObjs, EH, RegEx) returns 99: exit {ranPas.Exit}, out '{ranPas.Output}'");
        }
        if (hasWsl && builtAcross.Exit == 0 && File.Exists(acrossBin))
        {
            var ranAcross = RunExe(linuxToolExe, ["run", "--arch", arch, acrossBin]);
            Check(ranAcross.Exit == 42 && ranAcross.Output.Contains("ACROSS=42", StringComparison.Ordinal),
                $"WSL2 {plat} live cross-language C# calling Pascal PasTripleAdd(10, 12) returns 42: exit {ranAcross.Exit}, out '{ranAcross.Output}'");
        }
    }
}

// Target Win32 Part 5: Win32 DLLs (--target dll with stdcall/cdecl exports, --emit-core-dll, --target library,
// --shared-core thin client with cross-DLL virtual override & exceptions) and 32-bit stdcall COM (managed QI + ole32).
if (OperatingSystem.IsWindows())
{
    var w5Dir = Directory.CreateDirectory(Path.Combine(work, "win32-p5")).FullName;
    var w5CoreDir = Directory.CreateDirectory(Path.Combine(w5Dir, "core")).FullName;

    var w5CabiCs = Path.Combine(w5Dir, "w5cabi.cs");
    File.WriteAllText(w5CabiCs,
        """
        using System.Runtime.CompilerServices;
        using System.Runtime.InteropServices;

        public static class Exports
        {
            static int s_bias = 10;

            [UnmanagedCallersOnly(EntryPoint = "add_std")]
            public static int AddStd(int a, int b) => a + b + s_bias;

            [UnmanagedCallersOnly(EntryPoint = "sub_cdecl", CallConvs = [typeof(CallConvCdecl)])]
            public static int SubCdecl(int a, int b) => a - b;
        }
        """);

    var w5HostCs = Path.Combine(w5Dir, "w5host.cs");
    File.WriteAllText(w5HostCs,
        """
        using System;
        using System.Runtime.InteropServices;

        [ComImport, Guid("11111111-2222-3333-4444-555555555555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMathCom { [PreserveSig] int Add(int a, int b); }

        [ComImport, Guid("22222222-3333-4444-5555-666666666666"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IExtraCom { [PreserveSig] int Mul(int a, int b); }

        class MyComObj : IMathCom, IExtraCom
        {
            public int Bias;
            public MyComObj(int bias) { Bias = bias; }
            public int Add(int a, int b) => a + b + Bias;
            public int Mul(int a, int b) => a * b;
        }

        [ComImport, Guid("0c733a30-2a1c-11ce-ade5-00aa0044773d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISequentialStream
        {
            [PreserveSig] int Read(nint pv, uint cb, out uint pcbRead);
            [PreserveSig] int Write(nint pv, uint cb, out uint pcbWritten);
        }

        class Program
        {
            [DllImport("w5cabi.dll", EntryPoint = "add_std")]
            static extern int AddStd(int a, int b);

            [DllImport("w5cabi.dll", EntryPoint = "sub_cdecl", CallingConvention = CallingConvention.Cdecl)]
            static extern int SubCdecl(int a, int b);

            [DllImport("ole32.dll")]
            static extern int CreateStreamOnHGlobal(nint hGlobal, int fDeleteOnRelease, out ISequentialStream ppstm);

            static unsafe int Main()
            {
                if (AddStd(12, 20) != 42) return 1;
                if (SubCdecl(50, 8) != 42) return 2;
                var obj = new MyComObj(2);
                IMathCom m = obj;
                if (m.Add(15, 25) != 42) return 3;
                IExtraCom ex = (IExtraCom)m;
                if (ex.Mul(6, 7) != 42) return 4;
                int hr = CreateStreamOnHGlobal(0, 1, out ISequentialStream stm);
                if (hr != 0 || stm is null) return 5;
                byte* buf = stackalloc byte[4];
                buf[0] = 42; buf[1] = 1; buf[2] = 2; buf[3] = 3;
                uint written = 0;
                hr = stm.Write((nint)buf, 4, out written);
                if (hr != 0 || written != 4) return 6;
                return 42;
            }
        }
        """);

    var w5CabiDll = Path.Combine(w5Dir, "w5cabi.dll");
    var w5HostExe = Path.Combine(w5Dir, "w5host.exe");
    var cabiBuild = RunNcs("--platform", "win-x86", "--target", "dll", "-o", w5CabiDll, w5CabiCs);
    Check(cabiBuild.Exit == 0 && File.Exists(w5CabiDll),
        $"Win32 Part 5 --target dll (stdcall+cdecl exports) builds: exit {cabiBuild.Exit}, out '{cabiBuild.Output.Trim()}'");
    var hostBuild = cabiBuild.Exit == 0 ? RunNcs("--platform", "win-x86", "-o", w5HostExe, w5HostCs) : (Exit: -1, Output: "", Error: "dll failed");
    Check(hostBuild.Exit == 0 && File.Exists(w5HostExe),
        $"Win32 Part 5 host EXE (DLL stdcall/cdecl + 32-bit COM + ole32) builds: exit {hostBuild.Exit}, out '{hostBuild.Output.Trim()}'");
    if (hostBuild.Exit == 0)
    {
        var hostRun = RunExe(w5HostExe, []);
        Check(hostRun.Exit == 42,
            $"Win32 Part 5 WOW64 C-ABI DLL + managed COM QI + ole32 ISequentialStream returns 42: exit {hostRun.Exit}, out '{hostRun.Output}'");
    }

    var w5LibCs = Path.Combine(w5Dir, "w5lib.cs");
    File.WriteAllText(w5LibCs,
        """
        using System;

        namespace W5Lib;

        public class LibError : Exception
        {
            public int Code;
            public LibError(int code) { Code = code; }
        }

        public class Calc
        {
            public int Bias;
            public Calc(int bias) { Bias = bias; }
            public virtual int Compute(int x) => x + Bias;
            public static void FailWith(int code) => throw new LibError(code);
            public static string Greet(string who) => "Hi " + who;
        }
        """);

    var w5ClientCs = Path.Combine(w5Dir, "w5client.cs");
    File.WriteAllText(w5ClientCs,
        """
        using System;
        using W5Lib;

        class SubCalc : Calc
        {
            public SubCalc(int bias) : base(bias) { }
            public override int Compute(int x) => base.Compute(x) * 2;
        }

        class Program
        {
            static int Main()
            {
                var c = new SubCalc(10);
                if (c.Compute(11) != 42) return 1;
                string g = Calc.Greet("Win32");
                if (g.Length != 8 || g[3] != 'W') return 2;
                int caught = 0;
                try { Calc.FailWith(42); }
                catch (LibError e) { caught = e.Code; }
                return caught;
            }
        }
        """);

    var w5CoreDll = Path.Combine(w5CoreDir, "NativeCore.dll");
    var w5LibDll = Path.Combine(w5Dir, "W5Lib.dll");
    var w5LibNlib = Path.Combine(w5Dir, "W5Lib.nlib");
    var w5ClientExe = Path.Combine(w5Dir, "w5client.exe");
    var coreDllBuild = RunNcs("--platform", "win-x86", "--emit-core-dll", w5CoreDll);
    Check(coreDllBuild.Exit == 0 && File.Exists(w5CoreDll),
        $"Win32 Part 5 --emit-core-dll builds 32-bit NativeCore.dll: exit {coreDllBuild.Exit}, out '{coreDllBuild.Output.Trim()}'");
    var libDllBuild = coreDllBuild.Exit == 0
        ? RunNcs("--platform", "win-x86", "--target", "library", "--shared-core", w5CoreDir, "-o", w5LibDll, w5LibCs)
        : (Exit: -1, Output: "", Error: "core dll failed");
    Check(libDllBuild.Exit == 0 && File.Exists(w5LibDll) && File.Exists(w5LibNlib),
        $"Win32 Part 5 --target library builds 32-bit W5Lib.dll + .nlib: exit {libDllBuild.Exit}, out '{libDllBuild.Output.Trim()}'");
    var clientBuild = libDllBuild.Exit == 0
        ? RunNcs("--platform", "win-x86", "--shared-core", w5CoreDir, "--library", w5LibNlib, "-o", w5ClientExe, w5ClientCs)
        : (Exit: -1, Output: "", Error: "lib dll failed");
    Check(clientBuild.Exit == 0 && File.Exists(w5ClientExe),
        $"Win32 Part 5 --shared-core thin client builds: exit {clientBuild.Exit}, out '{clientBuild.Output.Trim()}'");
    if (clientBuild.Exit == 0)
    {
        var clientRun = RunExe(w5ClientExe, []);
        Check(clientRun.Exit == 42,
            $"Win32 Part 5 WOW64 --shared-core + --target library cross-DLL virtual/string/exception returns 42: exit {clientRun.Exit}, out '{clientRun.Output}'");
    }
}

// Target Win32 Part 6: runtime\NativeCore Win32 PAL (Process, async FileStream OVERLAPPED, MemoryMappedFile,
// Sockets/DNS/fd_set, SslStream Schannel, StackTraces/dbghelp, ICU cdecl, Environment/RuntimeInformation) and
// 32-bit IntPtr/UIntPtr generic math, formatting, parsing, and conversions verified at -O0 and -O2 under WOW64.
if (OperatingSystem.IsWindows())
{
    var w6Dir = Directory.CreateDirectory(Path.Combine(work, "win32-p6")).FullName;
    var w6Cs = Path.Combine(w6Dir, "Win32Pal.cs");
    File.WriteAllText(w6Cs, """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics;
        using System.Globalization;
        using System.IO;
        using System.IO.MemoryMappedFiles;
        using System.Net;
        using System.Net.Security;
        using System.Net.Sockets;
        using System.Numerics;
        using System.Runtime.InteropServices;
        using System.Text;
        using System.Threading;
        using System.Threading.Tasks;

        static class Program
        {
            static int Failed;

            static void Check(bool ok, string name)
            {
                if (!ok) { Console.WriteLine("FAIL: " + name); Failed++; }
            }

            static int ByteCount<T>(T value) where T : IBinaryInteger<T> => value.GetByteCount();

            static void ThrowForStackTrace() => throw new InvalidOperationException("win32-trace");

            static int Main()
            {
                Check(IntPtr.Size == 4 && UIntPtr.Size == 4, "ptr size 4");
                Check(!Environment.Is64BitProcess && Environment.Is64BitOperatingSystem, "wow64 flags");
                Check(RuntimeInformation.ProcessArchitecture == Architecture.X86, "ProcessArchitecture X86");
                Check(RuntimeInformation.OSArchitecture == Architecture.X64 || RuntimeInformation.OSArchitecture == Architecture.Arm64, "OSArchitecture");
                Check(Environment.SystemPageSize == 4096 && Environment.WorkingSet > 0, "WorkingSet");

                Check(nint.MinValue == (nint)int.MinValue && nint.MaxValue == (nint)int.MaxValue, "nint range");
                Check(nuint.MinValue == 0 && nuint.MaxValue == (nuint)uint.MaxValue, "nuint range");
                Check(nint.LeadingZeroCount(1) == 31 && nuint.LeadingZeroCount(1) == 31, "LeadingZeroCount");
                Check(((nint)(-1)).ToString("X") == "FFFFFFFF", "nint hex");
                Check(!nint.TryParse("2147483648", CultureInfo.InvariantCulture, out _) && !nuint.TryParse("4294967296", CultureInfo.InvariantCulture, out _), "TryParse overflow");
                Check(ByteCount((nint)42) == 4 && ByteCount((nuint)42) == 4, "GetByteCount");
                bool i128Ov = false, bigOv = false;
                try { var _ = checked((nint)(Int128)3_000_000_000L); } catch (OverflowException) { i128Ov = true; }
                try { var _ = (nint)new BigInteger(3_000_000_000L); } catch (OverflowException) { bigOv = true; }
                Check(i128Ov && bigOv, "Int128/BigInteger 32-bit overflow");

                int tv = 0;
                var th = new Thread(() => { tv = 123; });
                th.Start(); th.Join();
                Check(tv == 123 && Task.Run(() => 456).GetAwaiter().GetResult() == 456, "Thread/ThreadPool");

                var tmp = Path.Combine(Path.GetTempPath(), "win32_p6_" + Environment.ProcessId + ".bin");
                try
                {
                    var data = Encoding.UTF8.GetBytes("Win32-Async-MMF");
                    using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.Asynchronous))
                    {
                        fs.WriteAsync(data, 0, data.Length).GetAwaiter().GetResult();
                        fs.Position = 0;
                        var back = new byte[data.Length];
                        int n = fs.ReadAsync(back, 0, back.Length).GetAwaiter().GetResult();
                        Check(n == data.Length && Encoding.UTF8.GetString(back) == "Win32-Async-MMF", "FileStream async");
                    }
                    using (var fs = new FileStream(tmp, FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (var mmf = MemoryMappedFile.CreateFromFile(fs, null, 0, MemoryMappedFileAccess.Read, HandleInheritability.None, true))
                    using (var acc = mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read))
                    {
                        Check(acc.Capacity >= data.Length, "MMF VirtualQuery");
                    }
                }
                finally { if (File.Exists(tmp)) File.Delete(tmp); }

                var psi = new ProcessStartInfo("cmd.exe", "/c echo WIN32_PROC_OK")
                {
                    RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, UseShellExecute = false,
                };
                using (var proc = Process.Start(psi)!)
                {
                    var outTxt = proc.StandardOutput.ReadToEnd().Trim();
                    proc.WaitForExit();
                    Check(proc.ExitCode == 0 && outTxt == "WIN32_PROC_OK", "Process redirect");
                }

                Check(Dns.GetHostAddresses("localhost").Length > 0, "Dns localhost");
                using (var listener = new TcpListener(IPAddress.Loopback, 0))
                {
                    listener.Start();
                    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                    var srv = Task.Run(() =>
                    {
                        using var s = listener.AcceptSocket();
                        var rl = new List<Socket> { s };
                        Socket.Select(rl, null, null, 2_000_000);
                        if (rl.Count != 1) return "";
                        var b = new byte[8];
                        int n = s.Receive(b);
                        s.Send(Encoding.ASCII.GetBytes("PONG"));
                        return Encoding.ASCII.GetString(b, 0, n);
                    });
                    using (var client = new TcpClient())
                    {
                        client.Connect(IPAddress.Loopback, port);
                        using var ns = client.GetStream();
                        ns.Write(Encoding.ASCII.GetBytes("PING"));
                        var r = new byte[8];
                        using var cts = new CancellationTokenSource(2000);
                        int rn = ns.ReadAsync(r, 0, r.Length, cts.Token).GetAwaiter().GetResult();
                        Check(Encoding.ASCII.GetString(r, 0, rn) == "PONG", "Socket ReadAsync");
                    }
                    Check(srv.GetAwaiter().GetResult() == "PING", "Socket Select");
                }

                using (var tlsL = new TcpListener(IPAddress.Loopback, 0))
                {
                    tlsL.Start();
                    int port = ((IPEndPoint)tlsL.LocalEndpoint).Port;
                    var tlsSrv = Task.Run(() =>
                    {
                        using var s = tlsL.AcceptSocket();
                        var h = new byte[64];
                        int n = s.Receive(h);
                        return n >= 2 && h[0] == 0x16 && h[1] == 0x03;
                    });
                    using (var c = new TcpClient())
                    {
                        c.Connect(IPAddress.Loopback, port);
                        using var ssl = new SslStream(c.GetStream(), false);
                        bool closed = false;
                        try { ssl.AuthenticateAsClient("localhost"); }
                        catch (IOException) { closed = true; }
                        catch (System.Security.Authentication.AuthenticationException) { closed = true; }
                        Check(closed && tlsSrv.GetAwaiter().GetResult(), "SslStream Schannel");
                    }
                }

                string trace = "";
                try { ThrowForStackTrace(); } catch (InvalidOperationException ex) { trace = ex.StackTrace ?? ""; }
                Check(trace.Contains("ThrowForStackTrace") && trace.Contains(":line "), "StackTraces PDB");

                Check(TimeZoneInfo.TryConvertWindowsIdToIanaId("Pacific Standard Time", out var iana) && iana == "America/Los_Angeles", "ICU TZ");
                Check(CultureInfo.GetCultureInfo("en-US").CompareInfo.Compare("abc", "ABC", CompareOptions.IgnoreCase) == 0, "ICU CompareInfo");

                return Failed == 0 ? 42 : Failed;
            }
        }
        """);

    foreach (var (label, w6Args) in new (string, string[])[]
    {
        ("-O0", ["--platform", "win-x86", "-O0"]),
        ("-O2", ["--platform", "win-x86", "-O2", "--debug"]),
    })
    {
        var w6Exe = Path.Combine(w6Dir, $"Win32Pal_{label.TrimStart('-')}.exe");
        var built = RunNcs([.. w6Args, "-o", w6Exe, w6Cs]);
        Check(built.Exit == 0 && File.Exists(w6Exe),
            $"Win32 Part 6 PAL + 32-bit nint/nuint builds ({label}): exit {built.Exit}, out '{built.Output.Trim()}'");
        if (built.Exit == 0)
        {
            var ran = RunExe(w6Exe, []);
            Check(ran.Exit == 42,
                $"Win32 Part 6 WOW64 PAL + 32-bit nint/nuint returns 42 ({label}): exit {ran.Exit}, out '{ran.Output}'");
        }
    }
}

// Target Win32 Part 7/8: Native Pascal (npas --platform win-x86) RTL .nlib build, defines/SizeOf/TOSVersion/Exceptions/
// Variants/Generics/RTTI/WinAPI stdcall callback/MakeObjectInstance x86 thunk/managed + Windows COM/StringRefCount COW,
// Win32 Pascal DLL (stdcall + cdecl exports), cross-language Pascal calling Win32 C# .nlib, and target-mismatch rejection.
if (OperatingSystem.IsWindows())
{
    var w7Dir = Directory.CreateDirectory(Path.Combine(work, "win32-p7")).FullName;
    var w7Rtl = Path.Combine(w7Dir, "rtl");
    Directory.CreateDirectory(w7Rtl);
    var srcRtl = NativePascal.Helpers.RuntimeLibrary.Folder!;
    foreach (var f in Directory.GetFiles(srcRtl, "*.pas"))
        File.Copy(f, Path.Combine(w7Rtl, Path.GetFileName(f)), overwrite: true);
    var rtlBuilt = RunNpas("--platform", "win-x86", "--build-rtl", "--rtl", w7Rtl);
    var win32SysNlib = Path.Combine(w7Rtl, "win-x86", "System.nlib");
    Check(rtlBuilt.Exit == 0 && File.Exists(win32SysNlib),
        $"Win32 Part 7 npas --platform win-x86 --build-rtl writes win-x86 RTL .nlib units: exit {rtlBuilt.Exit}, out '{rtlBuilt.Output.Trim()}'");

    var w7Pas = Path.Combine(w7Dir, "Win32PasCore.dpr");
    File.WriteAllText(w7Pas, """
        program Win32PasCore;
        uses
          System.SysUtils, System.Classes, System.Variants, System.Generics.Collections,
          System.Rtti, Winapi.Windows, Winapi.Messages, Winapi.CommCtrl, Winapi.ActiveX;
        type
          TMyObj = class
          public
            LastMsg: Cardinal;
            LastWParam: WPARAM;
            LastLParam: LPARAM;
            procedure WndProc(var Message: TMessage);
          end;
          TWndProcFn = function(Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): LRESULT; stdcall;
          IAdder = interface(IInterface)
            ['{11111111-2222-3333-4444-555555555555}']
            function Add(A, B: Integer): Integer; stdcall;
            function SafeMul(A, B: Integer): Integer; safecall;
          end;
          TAdder = class(TInterfacedObject, IAdder)
          public
            function Add(A, B: Integer): Integer; stdcall;
            function SafeMul(A, B: Integer): Integer; safecall;
          end;
        var
          EnumCount: Integer = 0;
        procedure TMyObj.WndProc(var Message: TMessage);
        begin
          LastMsg := Message.Msg; LastWParam := Message.WParam; LastLParam := Message.LParam;
          Message.Result := LRESULT(NativeInt(Message.WParam) + Message.LParam);
        end;
        function TAdder.Add(A, B: Integer): Integer; begin Result := A + B; end;
        function TAdder.SafeMul(A, B: Integer): Integer; begin Result := A * B; end;
        function EnumSystemCodePagesW(lpCodePageEnumProc: Pointer; dwFlags: Cardinal): BOOL; stdcall; external kernel32 name 'EnumSystemCodePagesW';
        function EnumCpCallback(lpCodePageString: PWideChar): Integer; stdcall;
        begin
          Inc(EnumCount);
          if EnumCount < 3 then Result := 1 else Result := 0;
        end;
        function Boom(X: Integer): Integer;
        begin
          if X = 0 then raise Exception.Create('win32-pas-boom');
          Result := X;
        end;
        var
          Obj: TMyObj; Thunk: Pointer; Fn: TWndProcFn; Res: LRESULT;
          V: Variant; N: NativeInt; List: TList<Integer>; Dict: TDictionary<string, Integer>;
          Adder: IAdder; Ctx: TRttiContext; RType: TRttiType; Caught: Boolean;
          S1, S2: string; A1, A2: AnsiString; Stm: IStream; Written, ReadCnt: FixedUInt;
          NewPos: LargeUInt; BufIn, BufOut: array[0..3] of Byte; SL: TStringList;
        begin
          {$IFNDEF WIN32} Halt(1); {$ENDIF}
          {$IFNDEF CPU386} Halt(2); {$ENDIF}
          {$IFNDEF CPUX86} Halt(3); {$ENDIF}
          {$IFNDEF CPU32BITS} Halt(4); {$ENDIF}
          {$IFDEF WIN64} Halt(5); {$ENDIF}
          if (SizeOf(Pointer) <> 4) or (SizeOf(NativeInt) <> 4) or (SizeOf(Extended) <> 8) then Halt(10);
          if (SizeOf(IInterface) <> 8) or (SizeOf(TMessage) <> 16) or (SizeOf(Variant) <> 24) or (SizeOf(TTbbutton) <> 20) then Halt(11);
          if TOSVersion.Architecture <> TOSVersion.TArchitecture.arIntelX86 then Halt(12);
          Caught := False;
          try Boom(0); except on E: Exception do Caught := E.Message = 'win32-pas-boom'; end;
          if not Caught then Halt(13);
          N := 12345; V := N;
          if (VarType(V) <> varInteger) or (Integer(V) <> 12345) then Halt(14);
          List := TList<Integer>.Create;
          try List.Add(10); List.Add(32); if List[0] + List[1] <> 42 then Halt(15); finally List.Free; end;
          Dict := TDictionary<string, Integer>.Create;
          try Dict.Add('k', 99); if Dict['k'] <> 99 then Halt(16); finally Dict.Free; end;
          Ctx := TRttiContext.Create;
          try RType := Ctx.GetType(TMyObj); if (RType = nil) or (RType.Name <> 'TMyObj') then Halt(17); finally Ctx.Free; end;
          if GetCurrentProcessId = 0 then Halt(18);
          GetWindowLongPtrW(0, GWL_STYLE);
          EnumSystemCodePagesW(@EnumCpCallback, 1);
          if EnumCount <> 3 then Halt(19);
          Obj := TMyObj.Create;
          try
            Thunk := MakeObjectInstance(Obj.WndProc);
            try
              Fn := TWndProcFn(Thunk);
              Res := Fn(HWND(1234), $0100, WPARAM(77), LPARAM(88));
              if (Obj.LastMsg <> $0100) or (Obj.LastWParam <> 77) or (Obj.LastLParam <> 88) or (Res <> 165) then Halt(20);
            finally FreeObjectInstance(Thunk); end;
          finally Obj.Free; end;
          Adder := TAdder.Create;
          if (Adder.Add(19, 23) <> 42) or (Adder.SafeMul(6, 7) <> 42) then Halt(21);
          if CreateStreamOnHGlobal(0, True, Stm) <> S_OK then Halt(22);
          BufIn[0] := 11; BufIn[1] := 22; BufIn[2] := 33; BufIn[3] := 44;
          Written := 0;
          if (Stm.Write(@BufIn[0], 4, @Written) <> S_OK) or (Written <> 4) then Halt(23);
          NewPos := 99;
          if (Stm.Seek(0, STREAM_SEEK_SET, NewPos) <> S_OK) or (NewPos <> 0) then Halt(24);
          ReadCnt := 0;
          if (Stm.Read(@BufOut[0], 4, @ReadCnt) <> S_OK) or (ReadCnt <> 4) or (BufOut[0] <> 11) or (BufOut[3] <> 44) then Halt(25);
          Stm := nil;
          if StringRefCount('lit') <> -1 then Halt(26);
          S1 := 'lit'; S1 := S1 + '!'; S2 := S1;
          if StringRefCount(S1) <> 2 then Halt(27);
          S2[1] := 'L'; if (S1 <> 'lit!') or (S2 <> 'Lit!') then Halt(28);
          A1 := AnsiString('abc') + AnsiString('d'); A2 := A1;
          if StringRefCount(A1) <> 2 then Halt(29);
          PAnsiChar(@A2[1])^ := 'X'; if (A1 <> 'abcd') or (A2 <> 'Xbcd') then Halt(30);
          SL := TStringList.Create;
          try SL.Add('b'); SL.Add('a'); SL.Sort; if (SL.Count <> 2) or (SL[0] <> 'a') then Halt(31); finally SL.Free; end;
          WriteLn('WIN32-PAS-CORE-OK');
          ExitCode := 42;
        end.
        """);

    foreach (var (label, pArgs) in new (string, string[])[]
    {
        ("-O0", ["--platform", "win-x86", "-O0", "--rtl", w7Rtl]),
        ("-O2", ["--platform", "win-x86", "-O2", "-g", "--rtl", w7Rtl]),
    })
    {
        var exe = Path.Combine(w7Dir, $"Win32PasCore_{label.TrimStart('-')}.exe");
        var built = RunNpas([.. pArgs, "-o", exe, w7Pas]);
        Check(built.Exit == 0 && File.Exists(exe),
            $"Win32 Part 7 Pascal RTL/COM/MakeObjectInstance builds ({label}): exit {built.Exit}, out '{built.Output.Trim()}'");
        if (built.Exit == 0)
        {
            var ran = RunExe(exe, []);
            Check(ran.Exit == 42 && ran.Output.Contains("WIN32-PAS-CORE-OK", StringComparison.Ordinal),
                $"Win32 Part 7 WOW64 Pascal RTL/COM/MakeObjectInstance returns 42 ({label}): exit {ran.Exit}, out '{ran.Output}'");
        }
    }

    // Win32 Pascal DLL (stdcall + cdecl exports) + Pascal host
    var w7DllPas = Path.Combine(w7Dir, "Win32PasDll.dpr");
    var w7Dll = Path.Combine(w7Dir, "Win32PasDll.dll");
    File.WriteAllText(w7DllPas, """
        library Win32PasDll;
        function AddStd(A, B: Integer): Integer; stdcall; begin Result := A + B; end;
        function MulCdecl(A, B: Integer): Integer; cdecl; begin Result := A * B; end;
        exports AddStd, MulCdecl;
        begin
        end.
        """);
    var w7HostPas = Path.Combine(w7Dir, "Win32PasHost.dpr");
    var w7HostExe = Path.Combine(w7Dir, "Win32PasHost.exe");
    File.WriteAllText(w7HostPas, """
        program Win32PasHost;
        function AddStd(A, B: Integer): Integer; stdcall; external 'Win32PasDll.dll';
        function MulCdecl(A, B: Integer): Integer; cdecl; external 'Win32PasDll.dll';
        begin
          if (AddStd(19, 23) <> 42) or (MulCdecl(6, 7) <> 42) then Halt(1);
          ExitCode := 42;
        end.
        """);
    var dllB = RunNpas("--platform", "win-x86", "-O2", "--rtl", w7Rtl, "-o", w7Dll, w7DllPas);
    var hostB = RunNpas("--platform", "win-x86", "-O2", "--rtl", w7Rtl, "-o", w7HostExe, w7HostPas);
    Check(dllB.Exit == 0 && hostB.Exit == 0 && File.Exists(w7Dll) && File.Exists(w7HostExe),
        $"Win32 Part 7 Pascal DLL + host build: dll={dllB.Exit}, host={hostB.Exit}");
    if (dllB.Exit == 0 && hostB.Exit == 0)
    {
        var ran = RunExe(w7HostExe, []);
        Check(ran.Exit == 42,
            $"Win32 Part 7 WOW64 Pascal DLL stdcall/cdecl exports return 42: exit {ran.Exit}, out '{ran.Output}'");
    }

    // Cross-language Win32: Pascal calling Win32 C# .nlib + rejecting a win-x64 .nlib
    var w7Cs = Path.Combine(w7Dir, "Win32CsLib.cs");
    var w7CsNlib32 = Path.Combine(w7Dir, "Win32CsLib.nlib");
    var w7CsNlib64 = Path.Combine(w7Dir, "Win64CsLib.nlib");
    File.WriteAllText(w7Cs, "namespace Win32Bridge { public static class Calc { public static int Combine(int a, int b) => a * 10 + b; } }");
    var cs32 = RunNcs("--platform", "win-x86", "--emit-nlib", w7CsNlib32, w7Cs);
    var cs64 = RunNcs("--platform", "win-x64", "--emit-nlib", w7CsNlib64, w7Cs);
    var w7UseCs = Path.Combine(w7Dir, "Win32PasUsesCs.dpr");
    var w7UseCsExe = Path.Combine(w7Dir, "Win32PasUsesCs.exe");
    File.WriteAllText(w7UseCs, """
        program Win32PasUsesCs;
        uses Win32Bridge;
        begin
          if Calc.Combine(4, 2) <> 42 then Halt(1);
          ExitCode := 42;
        end.
        """);
    var crossB = RunNpas("--platform", "win-x86", "-O2", "--rtl", w7Rtl, "--reference", $"Win32CsLib={w7CsNlib32}", "-o", w7UseCsExe, w7UseCs);
    Check(cs32.Exit == 0 && crossB.Exit == 0 && File.Exists(w7UseCsExe),
        $"Win32 Part 7 cross-language Pascal -> C# .nlib builds: cs={cs32.Exit}, pas={crossB.Exit}, out '{crossB.Output.Trim()}'");
    if (cs32.Exit == 0 && crossB.Exit == 0)
    {
        var ran = RunExe(w7UseCsExe, []);
        Check(ran.Exit == 42,
            $"Win32 Part 7 WOW64 cross-language Pascal -> C# .nlib returns 42: exit {ran.Exit}, out '{ran.Output}'");
    }
    var mismatchB = RunNpas("--platform", "win-x86", "-O0", "--rtl", w7Rtl, "--reference", $"Win64CsLib={w7CsNlib64}", "-o", Path.Combine(w7Dir, "Mismatch.exe"), w7UseCs);
    Check(cs64.Exit == 0 && mismatchB.Exit != 0,
        $"Win32 Part 7 npas --platform win-x86 rejects win-x64 .nlib: exit {mismatchB.Exit}, out '{mismatchB.Output.Trim()}'");
}

// =========================================================================
// C-ABI Struct-by-Value Interop against real Clang-compiled C shared libraries
// across win-x64, win-x86 (cdecl + stdcall), linux-x64 (WSL2), and linux-arm64 (qemu-aarch64).
// =========================================================================
{
    var cabiDir = Directory.CreateDirectory(Path.Combine(work, "cabi-struct-interop")).FullName;
    var llvmBin = Path.GetDirectoryName(NativeCompiler.Llvm.Toolchain.LlvmReadelf)!;
    var clangExe = Path.Combine(llvmBin, OperatingSystem.IsWindows() ? "clang.exe" : "clang");
    var lldLinkExe = Path.Combine(llvmBin, OperatingSystem.IsWindows() ? "lld-link.exe" : "lld-link");
    var ldLldExe = Path.Combine(llvmBin, OperatingSystem.IsWindows() ? "ld.lld.exe" : "ld.lld");

    if (File.Exists(clangExe))
    {
        var cSource = Path.Combine(cabiDir, "cabi_native.c");
        File.WriteAllText(cSource, """
            #include <stdint.h>

            #ifdef _WIN32
            #define EXPORT __declspec(dllexport)
            int _fltused = 0;
            #else
            #define EXPORT __attribute__((visibility("default")))
            #endif

            typedef struct { int32_t a; } S4;
            typedef struct { float a; float b; } S8f;
            typedef struct { int32_t a; int32_t b; int32_t c; } S12;
            typedef struct { double x; double y; } CGPoint;
            typedef struct { double w; double h; } CGSize;
            typedef struct { int64_t loc; int64_t len; } CFRange;
            typedef struct { int64_t tag; double val; } Mixed16;
            typedef struct { double val; int32_t a; float b; } Mixed16b;
            typedef struct { float a; float b; float c; float d; } Float4;
            typedef struct { int64_t a; int64_t b; int64_t c; } Big24;
            typedef struct { CGPoint origin; CGSize size; } CGRect;

            #ifdef USE_STDCALL
            #define CC __stdcall
            #else
            #define CC
            #endif

            EXPORT S4 CC add_s4(S4 x, S4 y) { S4 r = { x.a + y.a }; return r; }
            EXPORT S8f CC add_s8f(S8f x, S8f y) { S8f r = { x.a + y.a, x.b + y.b }; return r; }
            EXPORT S12 CC add_s12(S12 x, S12 y) { S12 r = { x.a + y.a, x.b + y.b, x.c + y.c }; return r; }
            EXPORT CGPoint CC offset_pt(CGPoint p, double dx, double dy) { CGPoint r = { p.x + dx, p.y + dy }; return r; }
            EXPORT CFRange CC extend_rng(CFRange r, int64_t delta) { CFRange o = { r.loc + 1, r.len + delta }; return o; }
            EXPORT Mixed16 CC bump_mix(Mixed16 m) { Mixed16 o = { m.tag + 10, m.val * 2.0 }; return o; }
            EXPORT Mixed16b CC bump_mixb(Mixed16b m) { Mixed16b o = { m.val + 1.5, m.a + 7, m.b + 0.5f }; return o; }
            EXPORT Float4 CC add_f4(Float4 x, Float4 y) { Float4 r = { x.a + y.a, x.b + y.b, x.c + y.c, x.d + y.d }; return r; }
            EXPORT Big24 CC add_big24(Big24 x, Big24 y) { Big24 r = { x.a + y.a, x.b + y.b, x.c + y.c }; return r; }
            EXPORT CGRect CC inset_rect(CGRect r, double dx, double dy) {
                CGRect o = { { r.origin.x + dx, r.origin.y + dy }, { r.size.w - 2.0 * dx, r.size.h - 2.0 * dy } };
                return o;
            }
            EXPORT double CC many_fp(double d0, double d1, double d2, double d3, double d4, double d5, double d6, CGPoint p) {
                return d0 + d1 + d2 + d3 + d4 + d5 + d6 + p.x * 10.0 + p.y * 100.0;
            }
            typedef CGRect (CC *RectCallback)(CGRect r, CGPoint p, CFRange rng);
            EXPORT CGRect CC invoke_cb(RectCallback cb, CGRect r, CGPoint p, CFRange rng) {
                return cb(r, p, rng);
            }
            """);

        // 1. Windows x64 and Windows x86 (stdcall + cdecl) against Clang-compiled C DLLs.
        if (OperatingSystem.IsWindows())
        {
            foreach (var (plat, triple, dllName, useStdCall) in new[]
            {
                ("win-x64", "x86_64-pc-windows-msvc", "cabi_win64.dll", false),
                ("win-x86", "i686-pc-windows-msvc", "cabi_win32_std.dll", true),
                ("win-x86", "i686-pc-windows-msvc", "cabi_win32_cdecl.dll", false),
            })
            {
                var sub = Directory.CreateDirectory(Path.Combine(cabiDir, Path.GetFileNameWithoutExtension(dllName))).FullName;
                var objFile = Path.Combine(sub, "cabi_native.obj");
                var dllFile = Path.Combine(sub, dllName);
                string[] clangArgs = useStdCall
                    ? ["--target=" + triple, "-DUSE_STDCALL", "-O2", "-c", cSource, "-o", objFile]
                    : ["--target=" + triple, "-O2", "-c", cSource, "-o", objFile];
                var cc = RunExe(clangExe, clangArgs);
                string[] linkArgs = plat == "win-x86" && useStdCall
                    ? ["/dll", "/noentry", "/machine:x86", $"/out:{dllFile}", objFile,
                       "/export:add_s4=_add_s4@8", "/export:add_s8f=_add_s8f@16", "/export:add_s12=_add_s12@24",
                       "/export:offset_pt=_offset_pt@32", "/export:extend_rng=_extend_rng@24", "/export:bump_mix=_bump_mix@16",
                       "/export:bump_mixb=_bump_mixb@16", "/export:add_f4=_add_f4@32", "/export:add_big24=_add_big24@48",
                       "/export:inset_rect=_inset_rect@48", "/export:many_fp=_many_fp@72", "/export:invoke_cb=_invoke_cb@68"]
                    : ["/dll", "/noentry", plat == "win-x86" ? "/machine:x86" : "/machine:x64", $"/out:{dllFile}", objFile];
                var ll = cc.Exit == 0 ? RunExe(lldLinkExe, linkArgs) : (Exit: -1, Output: cc.Output);
                Check(cc.Exit == 0 && ll.Exit == 0 && File.Exists(dllFile),
                    $"Clang builds C ABI test DLL {dllName} ({plat}): cc={cc.Exit} link={ll.Exit} '{ll.Output.Trim()}'");
                if (cc.Exit != 0 || ll.Exit != 0) continue;

                var ccAttr = useStdCall ? "CallingConvention.StdCall" : "CallingConvention.Cdecl";
                var cbAttr = useStdCall ? "[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvStdcall) })]" : "[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]";
                var fnPtr = useStdCall ? "delegate* unmanaged[Stdcall]<CGRect, CGPoint, CFRange, CGRect>" : "delegate* unmanaged[Cdecl]<CGRect, CGPoint, CFRange, CGRect>";
                var csPath = Path.Combine(sub, "CAbiHost.cs");
                File.WriteAllText(csPath, $$"""
                    using System;
                    using System.Runtime.CompilerServices;
                    using System.Runtime.InteropServices;

                    [StructLayout(LayoutKind.Sequential)] struct S4 { public int A; }
                    [StructLayout(LayoutKind.Sequential)] struct S8f { public float A; public float B; }
                    [StructLayout(LayoutKind.Sequential)] struct S12 { public int A; public int B; public int C; }
                    [StructLayout(LayoutKind.Sequential)] struct CGPoint { public double X; public double Y; }
                    [StructLayout(LayoutKind.Sequential)] struct CGSize { public double W; public double H; }
                    [StructLayout(LayoutKind.Sequential)] struct CFRange { public long Loc; public long Len; }
                    [StructLayout(LayoutKind.Sequential)] struct Mixed16 { public long Tag; public double Val; }
                    [StructLayout(LayoutKind.Sequential)] struct Mixed16b { public double Val; public int A; public float B; }
                    [StructLayout(LayoutKind.Sequential)] struct Float4 { public float A; public float B; public float C; public float D; }
                    [StructLayout(LayoutKind.Sequential)] struct Big24 { public long A; public long B; public long C; }
                    [StructLayout(LayoutKind.Sequential)] struct CGRect { public CGPoint Origin; public CGSize Size; }

                    static unsafe class Program
                    {
                        const string Lib = "{{dllName}}";
                        [DllImport(Lib, EntryPoint = "add_s4", CallingConvention = {{ccAttr}})] static extern S4 AddS4(S4 x, S4 y);
                        [DllImport(Lib, EntryPoint = "add_s8f", CallingConvention = {{ccAttr}})] static extern S8f AddS8f(S8f x, S8f y);
                        [DllImport(Lib, EntryPoint = "add_s12", CallingConvention = {{ccAttr}})] static extern S12 AddS12(S12 x, S12 y);
                        [DllImport(Lib, EntryPoint = "offset_pt", CallingConvention = {{ccAttr}})] static extern CGPoint OffsetPt(CGPoint p, double dx, double dy);
                        [DllImport(Lib, EntryPoint = "extend_rng", CallingConvention = {{ccAttr}})] static extern CFRange ExtendRng(CFRange r, long delta);
                        [DllImport(Lib, EntryPoint = "bump_mix", CallingConvention = {{ccAttr}})] static extern Mixed16 BumpMix(Mixed16 m);
                        [DllImport(Lib, EntryPoint = "bump_mixb", CallingConvention = {{ccAttr}})] static extern Mixed16b BumpMixB(Mixed16b m);
                        [DllImport(Lib, EntryPoint = "add_f4", CallingConvention = {{ccAttr}})] static extern Float4 AddF4(Float4 x, Float4 y);
                        [DllImport(Lib, EntryPoint = "add_big24", CallingConvention = {{ccAttr}})] static extern Big24 AddBig24(Big24 x, Big24 y);
                        [DllImport(Lib, EntryPoint = "inset_rect", CallingConvention = {{ccAttr}})] static extern CGRect InsetRect(CGRect r, double dx, double dy);
                        [DllImport(Lib, EntryPoint = "many_fp", CallingConvention = {{ccAttr}})] static extern double ManyFp(double d0, double d1, double d2, double d3, double d4, double d5, double d6, CGPoint p);
                        [DllImport(Lib, EntryPoint = "invoke_cb", CallingConvention = {{ccAttr}})] static extern CGRect InvokeCb({{fnPtr}} cb, CGRect r, CGPoint p, CFRange rng);

                        {{cbAttr}}
                        static CGRect MyCb(CGRect r, CGPoint p, CFRange rng) => new CGRect
                        {
                            Origin = new CGPoint { X = r.Origin.X + p.X + rng.Loc, Y = r.Origin.Y + p.Y + rng.Len },
                            Size = new CGSize { W = r.Size.W + 1.0, H = r.Size.H + 2.0 }
                        };

                        static int Main()
                        {
                            if (AddS4(new S4 { A = 19 }, new S4 { A = 23 }).A != 42) return 1;
                            var r8f = AddS8f(new S8f { A = 1.5f, B = 2.25f }, new S8f { A = 3.5f, B = 4.75f });
                            if (r8f.A != 5.0f || r8f.B != 7.0f) return 2;
                            var r12 = AddS12(new S12 { A = 1, B = 2, C = 3 }, new S12 { A = 10, B = 20, C = 30 });
                            if (r12.A != 11 || r12.B != 22 || r12.C != 33) return 3;
                            var rpt = OffsetPt(new CGPoint { X = 12.5, Y = -4.0 }, 2.5, 9.0);
                            if (rpt.X != 15.0 || rpt.Y != 5.0) return 4;
                            var rrng = ExtendRng(new CFRange { Loc = 100, Len = 50 }, 25);
                            if (rrng.Loc != 101 || rrng.Len != 75) return 5;
                            var rmix = BumpMix(new Mixed16 { Tag = 32, Val = 3.25 });
                            if (rmix.Tag != 42 || rmix.Val != 6.5) return 6;
                            var rmixb = BumpMixB(new Mixed16b { Val = 2.5, A = 3, B = 1.5f });
                            if (rmixb.Val != 4.0 || rmixb.A != 10 || rmixb.B != 2.0f) return 7;
                            var rf4 = AddF4(new Float4 { A = 1, B = 2, C = 3, D = 4 }, new Float4 { A = 10, B = 20, C = 30, D = 40 });
                            if (rf4.A != 11 || rf4.B != 22 || rf4.C != 33 || rf4.D != 44) return 8;
                            var rb24 = AddBig24(new Big24 { A = 1000, B = 2000, C = 3000 }, new Big24 { A = 1, B = 2, C = 3 });
                            if (rb24.A != 1001 || rb24.B != 2002 || rb24.C != 3003) return 9;
                            var rr = InsetRect(new CGRect { Origin = new CGPoint { X = 10, Y = 20 }, Size = new CGSize { W = 200, H = 100 } }, 5, 10);
                            if (rr.Origin.X != 15 || rr.Origin.Y != 30 || rr.Size.W != 190 || rr.Size.H != 80) return 10;
                            if (ManyFp(1, 2, 3, 4, 5, 6, 7, new CGPoint { X = 8, Y = 9 }) != 1008.0) return 11;
                            var cbRes = InvokeCb(&MyCb, rr, new CGPoint { X = 2, Y = 3 }, new CFRange { Loc = 10, Len = 20 });
                            if (cbRes.Origin.X != 27 || cbRes.Origin.Y != 53 || cbRes.Size.W != 191 || cbRes.Size.H != 82) return 12;
                            return 42;
                        }
                    }
                    """);

                foreach (var opt in new[] { "-O0", "-O2" })
                {
                    var exeFile = Path.Combine(sub, $"CAbiHost_{opt.TrimStart('-')}.exe");
                    var built = RunNcs("--platform", plat, opt, "-o", exeFile, csPath);
                    Check(built.Exit == 0 && File.Exists(exeFile),
                        $"C# C-ABI struct interop builds for {dllName} ({plat} {opt}): exit {built.Exit}, out '{built.Output.Trim()}'");
                    if (built.Exit == 0)
                    {
                        var ran = RunExe(exeFile, []);
                        Check(ran.Exit == 42,
                            $"C# <-> Clang C DLL struct-by-value interop ({dllName}, {plat}, {opt}) returns 42: exit {ran.Exit}, out '{ran.Output}'");
                    }
                }
            }
        }

        // 2. Linux x64 (SysV AMD64) and Linux arm64 (AAPCS64) against Clang-compiled C .so via WSL2 / qemu-aarch64.
        var linuxTool = Path.Combine(root.FullName, "tools", "Linux", "bin", config, "net10.0",
            OperatingSystem.IsWindows() ? "Linux.exe" : "Linux");
        if (!File.Exists(linuxTool))
            linuxTool = Path.Combine(root.FullName, "tools", "Linux", "bin", "Release", "net10.0",
                OperatingSystem.IsWindows() ? "Linux.exe" : "Linux");
        var cabiHasWsl = OperatingSystem.IsWindows() && File.Exists(linuxTool) && RunExe(linuxTool, ["check-wsl"]).Exit == 0;
        if (cabiHasWsl && File.Exists(ldLldExe))
        {
            foreach (var (plat, arch, triple, isArm64) in new[]
            {
                ("linux-x64", "x64", "x86_64-unknown-linux-gnu", false),
                ("linux-arm64", "arm64", "aarch64-unknown-linux-gnu", true),
            })
            {
                if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
                var sub = Directory.CreateDirectory(Path.Combine(cabiDir, plat)).FullName;
                var objFile = Path.Combine(sub, "cabi_native.o");
                var soFile = Path.Combine(sub, "libcabi_native.so");
                var cc = RunExe(clangExe, ["--target=" + triple, "-fPIC", "-O2", "-c", cSource, "-o", objFile]);
                var ll = cc.Exit == 0 ? RunExe(ldLldExe, ["-shared", "-o", soFile, objFile]) : (Exit: -1, Output: cc.Output);
                Check(cc.Exit == 0 && ll.Exit == 0 && File.Exists(soFile),
                    $"Clang builds C ABI test .so for {plat}: cc={cc.Exit} link={ll.Exit} '{ll.Output.Trim()}'");
                if (cc.Exit != 0 || ll.Exit != 0) continue;

                var csPath = Path.Combine(sub, "CAbiLinuxHost.cs");
                File.WriteAllText(csPath, """
                    using System;
                    using System.Runtime.CompilerServices;
                    using System.Runtime.InteropServices;

                    [StructLayout(LayoutKind.Sequential)] struct S4 { public int A; }
                    [StructLayout(LayoutKind.Sequential)] struct S8f { public float A; public float B; }
                    [StructLayout(LayoutKind.Sequential)] struct S12 { public int A; public int B; public int C; }
                    [StructLayout(LayoutKind.Sequential)] struct CGPoint { public double X; public double Y; }
                    [StructLayout(LayoutKind.Sequential)] struct CGSize { public double W; public double H; }
                    [StructLayout(LayoutKind.Sequential)] struct CFRange { public long Loc; public long Len; }
                    [StructLayout(LayoutKind.Sequential)] struct Mixed16 { public long Tag; public double Val; }
                    [StructLayout(LayoutKind.Sequential)] struct Mixed16b { public double Val; public int A; public float B; }
                    [StructLayout(LayoutKind.Sequential)] struct Float4 { public float A; public float B; public float C; public float D; }
                    [StructLayout(LayoutKind.Sequential)] struct Big24 { public long A; public long B; public long C; }
                    [StructLayout(LayoutKind.Sequential)] struct CGRect { public CGPoint Origin; public CGSize Size; }

                    static unsafe partial class Program
                    {
                        [LibraryImport("libdl.so.2", EntryPoint = "dlopen", StringMarshalling = StringMarshalling.Utf8)]
                        private static partial IntPtr DlOpen(string path, int flags);
                        [LibraryImport("libdl.so.2", EntryPoint = "dlsym", StringMarshalling = StringMarshalling.Utf8)]
                        private static partial IntPtr DlSym(IntPtr handle, string name);

                        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
                        static CGRect MyCb(CGRect r, CGPoint p, CFRange rng) => new CGRect
                        {
                            Origin = new CGPoint { X = r.Origin.X + p.X + rng.Loc, Y = r.Origin.Y + p.Y + rng.Len },
                            Size = new CGSize { W = r.Size.W + 1.0, H = r.Size.H + 2.0 }
                        };

                        static int Main()
                        {
                            var h = DlOpen("./libcabi_native.so", 2);
                            if (h == IntPtr.Zero) return 99;
                            var addS4 = (delegate* unmanaged[Cdecl]<S4, S4, S4>)DlSym(h, "add_s4");
                            var addS8f = (delegate* unmanaged[Cdecl]<S8f, S8f, S8f>)DlSym(h, "add_s8f");
                            var addS12 = (delegate* unmanaged[Cdecl]<S12, S12, S12>)DlSym(h, "add_s12");
                            var offsetPt = (delegate* unmanaged[Cdecl]<CGPoint, double, double, CGPoint>)DlSym(h, "offset_pt");
                            var extendRng = (delegate* unmanaged[Cdecl]<CFRange, long, CFRange>)DlSym(h, "extend_rng");
                            var bumpMix = (delegate* unmanaged[Cdecl]<Mixed16, Mixed16>)DlSym(h, "bump_mix");
                            var bumpMixB = (delegate* unmanaged[Cdecl]<Mixed16b, Mixed16b>)DlSym(h, "bump_mixb");
                            var addF4 = (delegate* unmanaged[Cdecl]<Float4, Float4, Float4>)DlSym(h, "add_f4");
                            var addBig24 = (delegate* unmanaged[Cdecl]<Big24, Big24, Big24>)DlSym(h, "add_big24");
                            var insetRect = (delegate* unmanaged[Cdecl]<CGRect, double, double, CGRect>)DlSym(h, "inset_rect");
                            var manyFp = (delegate* unmanaged[Cdecl]<double, double, double, double, double, double, double, CGPoint, double>)DlSym(h, "many_fp");
                            var invokeCb = (delegate* unmanaged[Cdecl]<delegate* unmanaged[Cdecl]<CGRect, CGPoint, CFRange, CGRect>, CGRect, CGPoint, CFRange, CGRect>)DlSym(h, "invoke_cb");

                            if (addS4(new S4 { A = 19 }, new S4 { A = 23 }).A != 42) return 1;
                            var r8f = addS8f(new S8f { A = 1.5f, B = 2.25f }, new S8f { A = 3.5f, B = 4.75f });
                            if (r8f.A != 5.0f || r8f.B != 7.0f) return 2;
                            var r12 = addS12(new S12 { A = 1, B = 2, C = 3 }, new S12 { A = 10, B = 20, C = 30 });
                            if (r12.A != 11 || r12.B != 22 || r12.C != 33) return 3;
                            var rpt = offsetPt(new CGPoint { X = 12.5, Y = -4.0 }, 2.5, 9.0);
                            if (rpt.X != 15.0 || rpt.Y != 5.0) return 4;
                            var rrng = extendRng(new CFRange { Loc = 100, Len = 50 }, 25);
                            if (rrng.Loc != 101 || rrng.Len != 75) return 5;
                            var rmix = bumpMix(new Mixed16 { Tag = 32, Val = 3.25 });
                            if (rmix.Tag != 42 || rmix.Val != 6.5) return 6;
                            var rmixb = bumpMixB(new Mixed16b { Val = 2.5, A = 3, B = 1.5f });
                            if (rmixb.Val != 4.0 || rmixb.A != 10 || rmixb.B != 2.0f) return 7;
                            var rf4 = addF4(new Float4 { A = 1, B = 2, C = 3, D = 4 }, new Float4 { A = 10, B = 20, C = 30, D = 40 });
                            if (rf4.A != 11 || rf4.B != 22 || rf4.C != 33 || rf4.D != 44) return 8;
                            var rb24 = addBig24(new Big24 { A = 1000, B = 2000, C = 3000 }, new Big24 { A = 1, B = 2, C = 3 });
                            if (rb24.A != 1001 || rb24.B != 2002 || rb24.C != 3003) return 9;
                            var rr = insetRect(new CGRect { Origin = new CGPoint { X = 10, Y = 20 }, Size = new CGSize { W = 200, H = 100 } }, 5, 10);
                            if (rr.Origin.X != 15 || rr.Origin.Y != 30 || rr.Size.W != 190 || rr.Size.H != 80) return 10;
                            if (manyFp(1, 2, 3, 4, 5, 6, 7, new CGPoint { X = 8, Y = 9 }) != 1008.0) return 11;
                            var cbRes = invokeCb(&MyCb, rr, new CGPoint { X = 2, Y = 3 }, new CFRange { Loc = 10, Len = 20 });
                            if (cbRes.Origin.X != 27 || cbRes.Origin.Y != 53 || cbRes.Size.W != 191 || cbRes.Size.H != 82) return 12;
                            return 42;
                        }
                    }
                    """);

                var exeFile = Path.Combine(sub, "cabi-linux-host");
                var built = RunNcs("--platform", plat, "-O2", "-o", exeFile, csPath);
                Check(built.Exit == 0 && File.Exists(exeFile),
                    $"C# C-ABI struct interop builds for {plat}: exit {built.Exit}, out '{built.Output.Trim()}'");
                if (built.Exit == 0)
                {
                    var ran = RunExe(linuxTool, ["run", "--arch", arch, exeFile]);
                    Check(ran.Exit == 42,
                        $"WSL2 C# <-> Clang C .so struct-by-value interop ({plat}) returns 42: exit {ran.Exit}, out '{ran.Output}'");
                }
            }
        }
    }
}

// =========================================================================
// NativeLibrary API (Load, TryLoad, GetExport, TryGetExport, Free) across
// win-x64, win-x86 (WOW64), linux-x64 (WSL2), and linux-arm64 (qemu-aarch64).
// =========================================================================
{
    var nlDir = Directory.CreateDirectory(Path.Combine(work, "native-library-api")).FullName;
    var nlSrc = Path.Combine(nlDir, "NativeLibraryCheck.cs");
    File.WriteAllText(nlSrc, """
        using System;
        using System.Runtime.InteropServices;

        static unsafe class Program
        {
            static int Main()
            {
                NativeLibrary.Free(IntPtr.Zero);
                if (NativeLibrary.TryLoad("no_such_ncp_lib_8888", out var bad) || bad != IntPtr.Zero) return 1;
                var asm = typeof(Program).Assembly;
                if (NativeLibrary.TryLoad("no_such_ncp_lib_8888", asm, null, out bad) || bad != IntPtr.Zero) return 2;

                string libName = OperatingSystem.IsWindows() ? "kernel32.dll"
                    : OperatingSystem.IsMacOS() ? "/usr/lib/libSystem.B.dylib"
                    : "libc.so.6";
                string symName = OperatingSystem.IsWindows() ? "GetCurrentProcessId" : "getpid";

                if (!NativeLibrary.TryLoad(libName, asm, null, out var h) || h == IntPtr.Zero) return 3;
                try
                {
                    if (NativeLibrary.TryGetExport(h, "no_such_ncp_export_8888", out var noSym) || noSym != IntPtr.Zero) return 4;
                    bool threwEp = false;
                    try { NativeLibrary.GetExport(h, "no_such_ncp_export_8888"); }
                    catch (EntryPointNotFoundException) { threwEp = true; }
                    if (!threwEp) return 5;

                    if (!NativeLibrary.TryGetExport(h, symName, out var s1) || s1 == IntPtr.Zero) return 6;
                    var s2 = NativeLibrary.GetExport(h, symName);
                    if (s1 != s2) return 7;

                    int pid = OperatingSystem.IsWindows()
                        ? (int)((delegate* unmanaged[Stdcall]<uint>)s2)()
                        : ((delegate* unmanaged[Cdecl]<int>)s2)();
                    if (pid <= 0 || pid != Environment.ProcessId) return 8;
                }
                finally
                {
                    NativeLibrary.Free(h);
                }
                return 42;
            }
        }
        """);

    if (OperatingSystem.IsWindows())
    {
        foreach (var plat in new[] { "win-x64", "win-x86" })
        {
            var exe = Path.Combine(nlDir, $"NativeLibraryCheck_{plat}.exe");
            var built = RunNcs("--platform", plat, "-O2", "-o", exe, nlSrc);
            Check(built.Exit == 0 && File.Exists(exe),
                $"NativeLibrary API check builds for {plat}: exit {built.Exit}, out '{built.Output.Trim()}'");
            if (built.Exit == 0)
            {
                var ran = RunExe(exe, []);
                Check(ran.Exit == 42,
                    $"NativeLibrary API check runs on {plat} and exits 42: exit {ran.Exit}, out '{ran.Output}'");
            }
        }
    }

    var nlLinuxTool = Path.Combine(root.FullName, "tools", "Linux", "bin", config, "net10.0",
        OperatingSystem.IsWindows() ? "Linux.exe" : "Linux");
    if (!File.Exists(nlLinuxTool))
        nlLinuxTool = Path.Combine(root.FullName, "tools", "Linux", "bin", "Release", "net10.0",
            OperatingSystem.IsWindows() ? "Linux.exe" : "Linux");
    var nlHasWsl = OperatingSystem.IsWindows() && File.Exists(nlLinuxTool) && RunExe(nlLinuxTool, ["check-wsl"]).Exit == 0;
    if (nlHasWsl)
    {
        foreach (var (plat, arch, isArm64) in new[] { ("linux-x64", "x64", false), ("linux-arm64", "arm64", true) })
        {
            if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
            var exe = Path.Combine(nlDir, $"native-library-check-{arch}");
            var built = RunNcs("--platform", plat, "-O2", "-o", exe, nlSrc);
            Check(built.Exit == 0 && File.Exists(exe),
                $"NativeLibrary API check builds for {plat}: exit {built.Exit}, out '{built.Output.Trim()}'");
            if (built.Exit == 0)
            {
                var ran = RunExe(nlLinuxTool, ["run", "--arch", arch, exe]);
                Check(ran.Exit == 42,
                    $"WSL2 NativeLibrary API check runs on {plat} and exits 42: exit {ran.Exit}, out '{ran.Output}'");
            }
        }
    }
}

// ---------------------------------------------------------------------------
// NativeNcp thin sibling-process dispatcher checks (Option A)
// ---------------------------------------------------------------------------
{
    var sibWork = Directory.CreateDirectory(Path.Combine(work, "native-ncp")).FullName;
    var sibBin = Directory.CreateDirectory(Path.Combine(sibWork, "bin")).FullName;
    var stage0NcsDir = Path.Combine(root.FullName, "src", "frontends", "csharp", "NativeCSharp.Compiler", "bin", config, "net10.0");
    var stage0NpasDir = Path.Combine(root.FullName, "src", "frontends", "pascal", "NativePascal.Compiler", "bin", config, "net10.0");
    static void CopyTree(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var dst = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            File.Copy(file, dst, overwrite: true);
        }
    }
    CopyTree(stage0NcsDir, sibBin);
    CopyTree(stage0NpasDir, sibBin);

    (int Exit, string Output, string Error) RunNativeNcp(params string[] args)
    {
        var (output, error) = (Console.Out, Console.Error);
        var (captured, failedOut) = (new StringWriter(), new StringWriter());
        Console.SetOut(captured);
        Console.SetError(failedOut);
        try { return (NativeNcp.Run(args, sibBin), captured.ToString(), failedOut.ToString()); }
        finally
        {
            Console.SetOut(output);
            Console.SetError(error);
        }
    }

    var nVer = RunNativeNcp("--version");
    Check(nVer.Exit == 0 && nVer.Output.Trim() == Tool.Version("ncp", "Native Compiler Platform") && nVer.Error.Length == 0,
        $"NativeNcp --version matches ncp --version: exit {nVer.Exit}, out '{nVer.Output.Trim()}'");
    var nHelp = RunNativeNcp("--help");
    var sHelp = RunNcp("--help");
    Check(nHelp.Exit == 0 && nHelp.Output == sHelp.Output,
        $"NativeNcp --help matches Stage 0 ncp --help identically: exit {nHelp.Exit}");

    // Mixed C# program + Pascal unit via NativeNcp sibling dispatch.
    var mixCsExe = Path.Combine(sibWork, "MixCs.exe");
    var mixCs = RunNativeNcp(csAppSrc, geoSrc, "--rtl", npasRtl, "--core", coreNlib, "-O2", "-o", mixCsExe);
    var ncpBanner = Tool.Version("ncp", "Native Compiler Platform");
    int b1 = mixCs.Output.IndexOf(ncpBanner, StringComparison.Ordinal);
    int b2 = b1 >= 0 ? mixCs.Output.IndexOf(ncpBanner, b1 + ncpBanner.Length, StringComparison.Ordinal) : -1;
    Check(mixCs.Exit == 0 && File.Exists(mixCsExe) && b1 == 0 && b2 < 0
        && !mixCs.Output.Contains("Native C# Compiler", StringComparison.Ordinal)
        && !mixCs.Output.Contains("Native Pascal Compiler", StringComparison.Ordinal),
        $"NativeNcp mixed C# + Pascal prints single ncp banner and builds exe: exit {mixCs.Exit}, out '{mixCs.Output.Trim()}'");
    if (mixCs.Exit == 0 && File.Exists(mixCsExe))
    {
        var run = RunExe(mixCsExe);
        Check(run.Exit == 7 && run.Output == expectedCsOutput,
            $"NativeNcp mixed C# + Pascal output and exit code: exit {run.Exit}, out '{run.Output}'");
    }

    // Mixed Pascal program + C# library + positional GeoUnit.nlib via NativeNcp.
    var mixPasExe = Path.Combine(sibWork, "MixPas.exe");
    var mixPas = RunNativeNcp(pasAppSrc, calcSrc, geoNlib, "--rtl", npasRtl, "--core", coreNlib, "-O2", "-o", mixPasExe);
    Check(mixPas.Exit == 0 && File.Exists(mixPasExe),
        $"NativeNcp mixed Pascal + C# library builds exe: exit {mixPas.Exit}, out '{mixPas.Output.Trim()}'");
    if (mixPas.Exit == 0 && File.Exists(mixPasExe))
    {
        var run = RunExe(mixPasExe);
        Check(run.Exit == 9 && run.Output == expectedPasOutput,
            $"NativeNcp mixed Pascal + C# library output and exit code: exit {run.Exit}, out '{run.Output}'");
    }

    // Multi-unit Pascal dependency ordering via npas --classify-sources.
    var ordDir = Directory.CreateDirectory(Path.Combine(sibWork, "ord")).FullName;
    var baseU = Path.Combine(ordDir, "BaseUnit.pas");
    var topU = Path.Combine(ordDir, "TopUnit.pas");
    var csM = Path.Combine(ordDir, "OrdMain.cs");
    File.WriteAllText(baseU, "unit BaseUnit; interface function BaseVal: Integer; implementation function BaseVal: Integer; begin Result := 11; end; end.");
    File.WriteAllText(topU, "unit TopUnit; interface uses BaseUnit; function Combined(X: Integer): Integer; implementation function Combined(X: Integer): Integer; begin Result := BaseVal + X; end; end.");
    File.WriteAllText(csM, "using System; using TopUnit; static class Program { static int Main() { Console.WriteLine(\"combined=\" + Unit.Combined(31)); return 0; } }");
    var ordBuilt = RunNativeNcp(topU, baseU, csM, "--rtl", npasRtl, "--core", coreNlib, "-O2");
    var ordExe = Path.Combine(ordDir, "OrdMain.exe");
    Check(ordBuilt.Exit == 0 && File.Exists(ordExe),
        $"NativeNcp orders dependent Pascal units via npas --classify-sources: exit {ordBuilt.Exit}, out '{ordBuilt.Output.Trim()}'");
    if (ordBuilt.Exit == 0 && File.Exists(ordExe))
    {
        var run = RunExe(ordExe);
        Check(run.Exit == 0 && run.Output == "combined=42\n", $"NativeNcp multi-unit output: exit {run.Exit}, out '{run.Output}'");
    }

    // Positional .nlib-only link runs in-process without spawning siblings; --show-nlib prints both views.
    var nlibExe = Path.Combine(sibWork, "PosNlib.exe");
    var nlibLink = RunNativeNcp(coreMathNlib, coreNlib, systemNlib, geoNlib, csAppNlib, "-O2", "-o", nlibExe);
    Check(nlibLink.Exit == 0 && File.Exists(nlibExe),
        $"NativeNcp positional .nlib-only link succeeds: exit {nlibLink.Exit}, out '{nlibLink.Output.Trim()}'");
    var showCsN = RunNativeNcp("--show-nlib", csAppNlib);
    var showPasN = RunNativeNcp("--show-nlib", geoNlib);
    Check(showCsN.Exit == 0 && showCsN.Output.Contains("native-csharp", StringComparison.Ordinal) && showCsN.Output.Contains("a program", StringComparison.Ordinal),
        $"NativeNcp --show-nlib shows C# program .nlib: exit {showCsN.Exit}");
    Check(showPasN.Exit == 0 && showPasN.Output.Contains("native-pascal", StringComparison.Ordinal) && showPasN.Output.Contains("unit GeoUnit", StringComparison.Ordinal),
        $"NativeNcp --show-nlib shows Pascal unit .nlib: exit {showPasN.Exit}");

    // Refusals: duplicate entry points and unknown extension.
    var dupEntry = RunNativeNcp(pasAppSrc, csAppSrc, geoNlib, "--rtl", npasRtl, "--core", coreNlib, "-o", Path.Combine(sibWork, "Dup.exe"));
    Check(dupEntry.Exit == 1 && dupEntry.Output.Contains("NCP1005", StringComparison.Ordinal) && dupEntry.Output.Contains("more than one entry point", StringComparison.Ordinal),
        $"NativeNcp refuses duplicate entry points with NCP1005: exit {dupEntry.Exit}, out '{dupEntry.Output.Trim()}'");
}

Console.WriteLine($"PlatformDrivers: {passed} passed, {failed} failed.");
return failed == 0 ? 0 : 1;
