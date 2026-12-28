// M4A's checks with IR the platform emits (Plan §13, §16 item 9; TO-DO "M4A: Exception Handling From
// Platform-Emitted IR"): the exception-handling spike's checks (prototypes/NativeCompiler.EHSpike), written as HNIR
// modules, lowered by NativeCompiler.LLVM, linked, and run at -O0, -O2 and -O2 in parts. The frontend does not lower classes or
// try yet, so the modules are built here; a pass-through frontend hands them to the driver, which verifies them.
//
// Each program records events in a Trace object (t.value = t.value * 10 + event) and returns the trace, so the
// exit code shows which events ran and in what order. Returns 1 if any check fails.
using System.Collections.Immutable;
using System.Diagnostics;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using static Build;

int checks = 0, failures = 0;
void Check(bool ok, string what)
{
    checks++;
    if (!ok) { failures++; Console.Error.WriteLine("CHECK failed: " + what); }
}

var work = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "programs")).FullName;
const int StatusIllegalInstruction = unchecked((int)0xC000001D);
const int NativeExceptionCode = unchecked((int)0xE04E4321);
const int FailFastCode = unchecked((int)0x80131623);

// Each program at -O0 and -O2, and at -O2 in four parts (TO-DO "Backend: Small Functions Inlined Across llvm-split's Parts"):
// the backend's parts, each function with those that reach its frame, each part with the others' small functions inlined into
// its tries, filters and finally blocks. With `error`, the program's standard error is those bytes too; with `strings`, its
// module has the strings capability, for a FailFast's message.
void Expect(string name, ImmutableArray<Function> functions, int expected, string what, bool ioErrorSealed = false, byte[]? error = null, bool strings = false)
{
    var module = MakeModule(name, functions, ioErrorSealed, strings);
    foreach (var (optimize, partitions, label) in new[] { (false, (int?)null, "O0"), (true, null, "O2"), (true, 4, "O2-parts") })
    {
        var exe = Path.Combine(work, $"{name}-{label}.exe");
        var result = Driver.BuildExecutable(new PassThrough(module), new SourceModule(name, [new SourceDocument(name + ".hnir", "")]), exe,
            new DriverOptions { Optimize = optimize, Partitions = partitions });
        int? code = null;
        byte[] written = [];
        if (result.Succeeded)
        {
            using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardError = error is not null })!;
            using var standardError = new MemoryStream();
            var reading = error is null ? Task.CompletedTask : process.StandardError.BaseStream.CopyToAsync(standardError);
            if (process.WaitForExit(10_000)) { code = process.ExitCode; reading.Wait(); written = standardError.ToArray(); }
            else process.Kill();
        }
        Check(code == expected && (error is null || written.AsSpan().SequenceEqual(error)),
            $"{name} -{label}: {what}: exit code {code?.ToString() ?? "(none)"}, expected {expected}"
            + (error is null ? "" : $"; standard error [{System.Text.Encoding.UTF8.GetString(written)}], expected [{System.Text.Encoding.UTF8.GetString(error)}]")
            + (result.Messages.IsEmpty ? "" : ": " + string.Join(" | ", result.Messages)));
    }
}

// A COFF object's symbols as the toolchain's llvm-nm lists them: each one's kind (U undefined, T code, …) and name.
List<(string Kind, string Name)> Symbols(string objectPath)
{
    var start = new ProcessStartInfo(Path.Combine(NativeCompiler.Llvm.Toolchain.LlvmBin, "llvm-nm.exe")) { UseShellExecute = false, RedirectStandardOutput = true };
    start.ArgumentList.Add(objectPath);
    using var process = Process.Start(start)!;
    var text = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return [.. text.Split('\n').Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Where(p => p.Length >= 2).Select(p => (p[^2], p[^1]))];
}

// A COFF object's symbols with the section each is in, as the toolchain's llvm-readobj lists them (Name:, then Section: .rdata (3)).
List<(string Name, string Section)> SymbolSections(string objectPath)
{
    var start = new ProcessStartInfo(Path.Combine(NativeCompiler.Llvm.Toolchain.LlvmBin, "llvm-readobj.exe")) { UseShellExecute = false, RedirectStandardOutput = true };
    start.ArgumentList.Add("--symbols");
    start.ArgumentList.Add(objectPath);
    using var process = Process.Start(start)!;
    var text = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    var found = new List<(string Name, string Section)>();
    string? symbol = null;
    foreach (var line in text.Split('\n').Select(l => l.Trim()))
        if (line.StartsWith("Name: ", StringComparison.Ordinal)) symbol = line["Name: ".Length..];
        else if (line.StartsWith("Section: ", StringComparison.Ordinal) && symbol is not null)
        {
            found.Add((symbol, line["Section: ".Length..].Split(' ')[0]));
            symbol = null;
        }
    return found;
}

var t = L("t");

// 1. finally runs on normal exit.
Expect("finally-normal", [MainOf([Var("t", TraceType)],
    Set(t, NewTrace()),
    new Try(Block.Of(Note(t, 1)), [], Block.Of(Note(t, 3))),
    Ret(Value(t)))], 13, "body, then finally");

// 2. C#'s two-pass order: the outer filter runs before the inner finally, which runs before the handler.
Expect("two-pass", [
    Static("ThrowThroughFinally", [Param("t", TraceType)], HType.Void, [],
        new Try(Block.Of(Note(P("t"), 1), new Throw(NewError("Error"))), [], Block.Of(Note(P("t"), 3)))),
    MainOf([Var("t", TraceType), Var("e", ErrorType)],
        Set(t, NewTrace()),
        new Try(Block.Of(Do(Invoke("ThrowThroughFinally", t))),
            [new Catch("Error", "e", Invoke("NoteTrue", t, I(2)), Block.Of(Note(t, 4)))], null),
        Ret(Value(t)))], 1234, "body, filter, finally, handler");

// 3. Clauses are tried in source order, by class and `when`; what no clause takes goes to the next handler.
Expect("clauses", [
    Static("Inner", [Param("t", TraceType)], HType.Void, [Var("o", new ClassType("Other")), Var("e", ErrorType), Var("io", new ClassType("IOError"))],
        new Try(Block.Of(new Throw(NewError("IOError"))),
        [
            new Catch("Other", "o", null, Block.Of(Note(P("t"), 9))),
            new Catch("Error", "e", Invoke("NoteFalse", P("t"), I(1)), Block.Of(Note(P("t"), 9))),
            new Catch("IOError", "io", null, Block.Of(Note(P("t"), 2))),
        ], null)),
    Static("Propagate", [Param("t", TraceType)], HType.Void, [Var("e", ErrorType)],
        new Try(Block.Of(new Throw(NewError("Other"))), [new Catch("Error", "e", null, Block.Of(Note(P("t"), 9)))], null)),
    MainOf([Var("t", TraceType), Var("o", new ClassType("Other"))],
        Set(t, NewTrace()),
        Do(Invoke("Inner", t)),
        new Try(Block.Of(Do(Invoke("Propagate", t))), [new Catch("Other", "o", null, Block.Of(Note(t, 3)))], null),
        Ret(Value(t)))], 123, "a declining filter, then the matching clause; an unmatched exception propagates");

// 3b. What a handler throws is not caught by a sibling clause of the same try, only by the handlers outside it.
Expect("sibling-clause", [MainOf([Var("t", TraceType), Var("e", ErrorType), Var("o", new ClassType("Other")), Var("o2", new ClassType("Other"))],
    Set(t, NewTrace()),
    new Try(Block.Of(
            new Try(Block.Of(new Throw(NewError("Error"))),
            [
                new Catch("Error", "e", null, Block.Of(Note(t, 1), new Throw(NewError("Other")))),
                new Catch("Other", "o", null, Block.Of(Note(t, 9))),
            ], null)),
        [new Catch("Other", "o2", null, Block.Of(Note(t, 2)))], null),
    Ret(Value(t)))], 12, "the outer clause takes it, the sibling does not");

// 4. Rethrow keeps the exception object's identity.
Expect("rethrow", [MainOf([Var("t", TraceType), Var("x", ErrorType), Var("e", ErrorType), Var("e2", ErrorType)],
    Set(t, NewTrace()),
    Set(L("x"), NewError("Error")),
    new Try(Block.Of(
            new Try(Block.Of(new Throw(L("x"))), [new Catch("Error", "e", null, Block.Of(Note(t, 1), new Rethrow()))], null)),
        [new Catch("Error", "e2", null, Block.Of(new If(new Binary(BinaryOp.Eq, L("e2"), L("x")), Block.Of(Note(t, 2)), null)))], null),
    Ret(Value(t)))], 12, "the outer handler gets the same object");

// 5. Cleanup during unwinding: a finally frees a resource (as `using` does, Plan §4.7) while the exception passes.
Expect("cleanup", [
    Static("UseResource", [Param("t", TraceType)], HType.Void, [Var("r", new ClassType("Other"))],
        Set(L("r"), new New("Other", "Other.ctor", [])),
        new Try(Block.Of(Note(P("t"), 1), new Throw(NewError("Error"))), [], Block.Of(new Free(L("r")), Note(P("t"), 2)))),
    MainOf([Var("t", TraceType), Var("e", ErrorType)],
        Set(t, NewTrace()),
        new Try(Block.Of(Do(Invoke("UseResource", t))), [new Catch("Error", "e", null, Block.Of(Note(t, 3)))], null),
        Ret(Value(t)))], 123, "the finally frees during unwinding, then the handler runs");

// 6. return inside try runs the finally blocks it leaves, innermost first.
Expect("return-through-finally", [
    Static("Leave", [Param("t", TraceType)], HType.I32, [],
        new Try(Block.Of(new Try(Block.Of(Note(P("t"), 1), Ret(I(7))), [], Block.Of(Note(P("t"), 2)))), [], Block.Of(Note(P("t"), 3)))),
    MainOf([Var("t", TraceType), Var("r", HType.I32)],
        Set(t, NewTrace()),
        Set(L("r"), Invoke("Leave", t)),
        Ret(new Binary(BinaryOp.Add, new Binary(BinaryOp.Mul, Value(t), I(10)), L("r"))))], 1237, "both finally blocks, then the value");

// 6b. Exits share the finally blocks they leave (TO-DO "Backend: A Large Async Method's Code Generation Time"): eight returns, a
//     break and a goto leave an inner try, the returns and the goto an outer one too. Each runs the finally blocks it leaves,
//     innermost first, and gives its value; the inner finally is emitted once for each destination (the return, the break's
//     and the goto's), once on normal exit and once while unwinding: 5 times, where a copy for each exit made 12.
Function ExitsThroughFinally() => Static("Exits", [Param("t", TraceType), Param("k", HType.I32)], HType.I32, [],
    new Try(Block.Of(
            new While(new Const(true, HType.Bool), Block.Of(
                new Try(new Block([
                        .. Enumerable.Range(0, 8).Select(i => (Stmt)new If(new Binary(BinaryOp.Eq, P("k"), I(i)), Block.Of(Ret(I(100 + i))), null)),
                        new If(new Binary(BinaryOp.Eq, P("k"), I(8)), Block.Of(new Break()), null),
                        new If(new Binary(BinaryOp.Eq, P("k"), I(9)), Block.Of(new Goto("after")), null),
                        Note(P("t"), 1)]),
                    [], Block.Of(Note(P("t"), 2))),
                new Break())),
            Note(P("t"), 4),
            Ret(I(12))),
        [], Block.Of(Note(P("t"), 3))),
    new Label("after"),
    Note(P("t"), 5),
    Ret(I(13)));
(int Trace, int Result)[] exits = [.. Enumerable.Range(0, 8).Select(i => (23, 100 + i)), (243, 12), (235, 13), (1243, 12)];
Expect("exits-share-finally", [ExitsThroughFinally(), MainOf([Var("t", TraceType), Var("ok", HType.I32)],
    [.. exits.SelectMany((e, k) => new Stmt[]
    {
        Set(t, NewTrace()),
        new If(new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Eq, Invoke("Exits", t, I(k)), I(e.Result)), new Binary(BinaryOp.Eq, Value(t), I(e.Trace))),
            Block.Of(Set(L("ok"), new Binary(BinaryOp.Add, L("ok"), I(1)))), null),
    }), Ret(L("ok"))])], exits.Length, "each exit runs the finally blocks it leaves, innermost first, and gives its value");
var (exitsIr, exitsErrors) = NativeCompiler.Llvm.Backend.EmitIr(MakeModule("exits-share-finally", [ExitsThroughFinally(), MainOf([], Ret(I(0)))]),
    new NativeCompiler.Llvm.BackendOptions { Optimize = false });
if (exitsIr is not null) File.WriteAllText(Path.Combine(work, "exits-share-finally-O0.ll"), exitsIr);
var innerFinallies = exitsIr is null ? -1 : System.Text.RegularExpressions.Regex.Matches(exitsIr, @"(call|invoke) void @""?Note""?\(ptr [^,]+, i32 2\)").Count;
Check(innerFinallies == 5, $"exits-share-finally: the inner finally emitted for each destination, on normal exit and while unwinding (5), not for each exit: {innerFinallies}"
    + (exitsErrors.IsEmpty ? "" : ": " + string.Join(" | ", exitsErrors.Select(e => e.Message))));

// 6c. A large cleanup reads its variables where they are (TO-DO "Backend: Five Functions' Code Generation of 24 to 52 Seconds Each"):
//     a finally that reads 64 variables and the trace, over a try of 128 calls that may throw, is past the backend's threshold, so its
//     cleanup funclet reads them through __nc_slot.n, and while unwinding sees each as the try left it: the sum of those assigned
//     before the throw, at each of six places (before a variable's assignment, after it, and none). Only that funclet reads so.
const int CleanupVariables = 64;
Expr Sum(int count) => Enumerable.Range(0, count).Select(k => (Expr)L($"x{k}")).Aggregate((a, b) => new Binary(BinaryOp.Add, a, b));
Function ReadsSlots() => Static("Steps", [Param("t", TraceType), Param("stop", HType.I32)], HType.I32,
    [.. Enumerable.Range(0, CleanupVariables).Select(k => Var($"x{k}", HType.I32))],
    new Try(new Block([.. Enumerable.Range(0, CleanupVariables).SelectMany(k => new Stmt[]
        {
            Do(Invoke("Stop", I(k), P("stop"))),
            Set(L($"x{k}"), I(k + 1)),
            Do(Invoke("Stop", I(1000 + k), P("stop"))),
        })]),
        [], Block.Of(Set(Value(P("t")), Sum(CleanupVariables)))),
    Ret(I(0)));
Function Stop() => Static("Stop", [Param("k", HType.I32), Param("stop", HType.I32)], HType.Void, [],
    new If(new Binary(BinaryOp.Eq, P("k"), P("stop")), Block.Of(new Throw(NewError("Error"))), null));
(int Stop, int Sum)[] stops = [(0, 0), (17, 17 * 18 / 2), (1017, 18 * 19 / 2), (63, 63 * 64 / 2), (1063, 64 * 65 / 2), (5000, 64 * 65 / 2)];
Function StepsMain() => MainOf([Var("t", TraceType), Var("e", ErrorType), Var("ok", HType.I32)],
    [.. stops.SelectMany(s => new Stmt[]
    {
        Set(t, NewTrace()),
        new Try(Block.Of(Do(Invoke("Steps", t, I(s.Stop)))), [new Catch("Error", "e", null, Block.Of())], null),
        new If(new Binary(BinaryOp.Eq, Value(t), I(s.Sum)), Block.Of(Set(L("ok"), new Binary(BinaryOp.Add, L("ok"), I(1)))), null),
    }), Ret(L("ok"))]);
Expect("cleanup-reads-slots", [Stop(), ReadsSlots(), StepsMain()], stops.Length, "the cleanup sees each variable as the try left it");
var (slotsIr, slotsErrors) = NativeCompiler.Llvm.Backend.EmitIr(MakeModule("cleanup-reads-slots", [Stop(), ReadsSlots(), StepsMain()]),
    new NativeCompiler.Llvm.BackendOptions { Optimize = false });
if (slotsIr is not null) File.WriteAllText(Path.Combine(work, "cleanup-reads-slots-O0.ll"), slotsIr);
var slotReads = slotsIr is null ? -1 : System.Text.RegularExpressions.Regex.Matches(slotsIr, @"call (i32|ptr) @__nc_slot\.\d+\(ptr").Count;
Check(slotReads == CleanupVariables + 1, $"cleanup-reads-slots: the cleanup's {CleanupVariables + 1} variables read through __nc_slot.n, and no other: {slotReads}"
    + (slotsErrors.IsEmpty ? "" : ": " + string.Join(" | ", slotsErrors.Select(e => e.Message))));

// 7. try with catch and finally: an exception from the handler still runs the finally and reaches the outer handler.
Expect("catch-and-finally", [MainOf([Var("t", TraceType), Var("e", ErrorType), Var("o", new ClassType("Other"))],
    Set(t, NewTrace()),
    new Try(Block.Of(
            new Try(Block.Of(new Throw(NewError("Error"))), [new Catch("Error", "e", null, Block.Of(Note(t, 1), new Throw(NewError("Other"))))],
                Block.Of(Note(t, 2)))),
        [new Catch("Other", "o", null, Block.Of(Note(t, 3)))], null),
    Ret(Value(t)))], 123, "handler, finally, outer handler");

// 8. Nested finally blocks run innermost first while unwinding.
Expect("nested-finally", [
    Static("Deep", [Param("t", TraceType)], HType.Void, [],
        new Try(Block.Of(new Try(Block.Of(new Throw(NewError("Error"))), [], Block.Of(Note(P("t"), 1)))), [], Block.Of(Note(P("t"), 2)))),
    MainOf([Var("t", TraceType), Var("e", ErrorType)],
        Set(t, NewTrace()),
        new Try(Block.Of(Do(Invoke("Deep", t))), [new Catch("Error", "e", null, Block.Of(Note(t, 3)))], null),
        Ret(Value(t)))], 123, "inner finally, outer finally, handler");

// 9. A fault that is not a Native C# exception passes every Native C# clause: here the trap of a null reference
//    (a hardware exception, STATUS_ILLEGAL_INSTRUCTION) ends the process instead of entering the handler.
Expect("fault-declined", [
    Static("ReadNull", [], HType.I32, [Var("n", TraceType)], Ret(Value(L("n")))),
    MainOf([Var("t", TraceType), Var("e", ErrorType)],
        Set(t, NewTrace()),
        new Try(Block.Of(Ret(Invoke("ReadNull"))), [new Catch("Error", "e", null, Block.Of(Ret(I(7))))], null),
        Ret(I(0)))], StatusIllegalInstruction, "the filter declines a foreign exception code");

// 10. An exception no handler takes ends the process with Native C#'s exception code.
Expect("unhandled", [MainOf([], new Throw(NewError("Error")), Ret(I(0)))], NativeExceptionCode, "the exception code is the exit code");

// 10b. A fail fast ends the process where it stands (TO-DO "Native C#: Debug.Fail and Debug.Assert Run finally Blocks Natively"):
//      kernel32's RaiseFailFastException, which goes to no handler, so no finally runs, here one that would throw an Error that the
//      handler around it takes and returns 7 with, whether the FailFast is in the finally's try or in a function that try calls; the
//      process ends with .NET's fail-fast code. Before, RaiseException of that code passed every Native C# filter, but the system's
//      filter at the thread's start took it and unwound to it, running the finally: these returned 7.
Expect("failfast-in-try", [
    Static("Fails", [], HType.Void, [], new Try(Block.Of(new FailFast(null)), [], Block.Of(new Throw(NewError("Error"))))),
    MainOf([Var("e", ErrorType)], new Try(Block.Of(Do(Invoke("Fails"))), [new Catch("Error", "e", null, Block.Of(Ret(I(7))))], null), Ret(I(0)))],
    FailFastCode, "no finally runs");
Expect("failfast-in-callee", [
    Static("Fail", [], HType.Void, [], new FailFast(null)),
    Static("Through", [], HType.Void, [], new Try(Block.Of(Do(Invoke("Fail"))), [], Block.Of(new Throw(NewError("Error"))))),
    MainOf([Var("e", ErrorType)], new Try(Block.Of(Do(Invoke("Through"))), [new Catch("Error", "e", null, Block.Of(Ret(I(7))))], null), Ret(I(0)))],
    FailFastCode, "no finally of a caller runs");

// 10c. A FailFast's constant message (TO-DO "Backend: A FailFast's Constant Message as One Constant"; a pruned function's stub writes
//      its name so): "Process terminated. ", the message's UTF-8 and a line's end, byte for byte, on the standard error, from one
//      constant of its bytes, before the process ends.
var constantMessage = "a constant message, na" + (char)0xEF + "ve " + (char)0x5E74;
Expect("failfast-constant-message", [
    Static("Fails", [], HType.Void, [], new Try(Block.Of(new FailFast(new Const(constantMessage, HType.String))), [], Block.Of(new Throw(NewError("Error"))))),
    MainOf([Var("e", ErrorType)], new Try(Block.Of(Do(Invoke("Fails"))), [new Catch("Error", "e", null, Block.Of(Ret(I(7))))], null), Ret(I(0)))],
    FailFastCode, "the message written, no finally run", error: System.Text.Encoding.UTF8.GetBytes("Process terminated. " + constantMessage + "\r\n"), strings: true);

// 11. A sealed class (ClassDef.Sealed; TO-DO "Native C#: A Sealed Class's Type Test as One Comparison"), IOError here, derived from
//     Error: a type test, a cast and a catch against it pass for its object and fail for its base's and for null. In an image whose
//     classes another image may derive from (a client of the core's DLL), a class that is not sealed is tested by __nc_is_instance,
//     which walks the object's chain; a sealed one compares the object's descriptor once, so the image has no such call.
Expr TimesTenPlus(Expr r, int n) => new Binary(BinaryOp.Add, new Binary(BinaryOp.Mul, r, I(10)), I(n));
var ioErrorType = new ClassType("IOError");
Function SealedTests() => MainOf([Var("x", HType.Object), Var("y", HType.Object), Var("n", HType.Object), Var("io", ioErrorType), Var("r", HType.I32)],
    Set(L("x"), new NativeCompiler.Hnir.Convert(NewError("IOError"), HType.Object)),
    Set(L("y"), new NativeCompiler.Hnir.Convert(NewError("Error"), HType.Object)),
    new If(new TypeTest(L("x"), ioErrorType), Block.Of(Set(L("r"), I(1))), null),
    new If(new TypeTest(L("y"), ioErrorType), Block.Of(Set(L("r"), I(8))), null),
    new If(new TypeTest(L("n"), ioErrorType), Block.Of(Set(L("r"), I(9))), null),
    Set(L("io"), new NativeCompiler.Hnir.Convert(L("x"), ioErrorType)),
    Set(L("r"), TimesTenPlus(L("r"), 2)),
    new Try(Block.Of(new Throw(NewError("IOError"))), [new Catch("IOError", null, null, Block.Of(Set(L("r"), TimesTenPlus(L("r"), 3))))], null),
    Ret(L("r")));
Expect("sealed", [SealedTests()], 123, "a type test, a cast and a catch against a sealed class", ioErrorSealed: true);
Expect("sealed-cast-fails", [MainOf([Var("y", HType.Object), Var("io", ioErrorType)],
    Set(L("y"), new NativeCompiler.Hnir.Convert(NewError("Error"), HType.Object)), Set(L("io"), new NativeCompiler.Hnir.Convert(L("y"), ioErrorType)), Ret(I(0)))],
    StatusIllegalInstruction, "a cast of its base's object to a sealed class fails (a trap, the module naming no failure class)", ioErrorSealed: true);
(string? Ir, string Errors) ClientIr(bool ioErrorSealed)
{
    var (ir, errors) = NativeCompiler.Llvm.Backend.EmitIr(MakeModule("sealed", [SealedTests()], ioErrorSealed),
        new NativeCompiler.Llvm.BackendOptions { Optimize = false, Image = NativeCompiler.Llvm.BackendImage.Client, CoreExports = new HashSet<string>() });
    return (ir, string.Join(" | ", errors.Select(e => e.Message)));
}
var sealedIr = ClientIr(true);
var openIr = ClientIr(false);
Check(sealedIr.Ir is { } withSealed && !withSealed.Contains("__nc_is_instance", StringComparison.Ordinal),
    "sealed: a client image compares a sealed class's descriptor once, without __nc_is_instance" + (sealedIr.Ir is null ? ": " + sealedIr.Errors : ""));
Check(openIr.Ir is { } withOpen && withOpen.Contains("@__nc_is_instance(", StringComparison.Ordinal),
    "sealed: a client image tests a class that is not sealed by __nc_is_instance" + (openIr.Ir is null ? ": " + openIr.Errors : ""));

// 12. A small function is inlined in each part that calls it (TO-DO "Backend: Small Functions Inlined Across llvm-split's Parts"):
//     Note, called by 24 functions that the split spreads over four parts, is called by none, so no part's object has it as an
//     undefined symbol.
{
    const string name = "inlined-across-parts";
    var steps = Enumerable.Range(0, 24).Select(k => Static($"Step{k}", [Param("t", TraceType)], HType.Void, [], Note(P("t"), 1))).ToList();
    var module = MakeModule(name, [.. steps, MainOf([Var("t", TraceType)], [Set(t, NewTrace()), .. steps.Select(s => Do(Invoke(s.Name, t))), Ret(Value(t))])]);
    var exe = Path.Combine(work, name + ".exe");
    var result = Driver.BuildExecutable(new PassThrough(module), new SourceModule(name, [new SourceDocument(name + ".hnir", "")]), exe,
        new DriverOptions { Optimize = true, Partitions = 4, KeepObject = true });
    int? code = null;
    if (result.Succeeded)
    {
        using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false })!;
        if (process.WaitForExit(10_000)) code = process.ExitCode;
        else process.Kill();
    }
    var expected = 0;
    for (int k = 0; k < steps.Count; k++) expected = unchecked(expected * 10 + 1);
    Check(code == expected, $"{name}: 24 notes: exit code {code?.ToString() ?? "(none)"}, expected {expected}" + (result.Messages.IsEmpty ? "" : ": " + string.Join(" | ", result.Messages)));
    var objects = Enumerable.Range(0, 4).Select(i => Path.Combine(work, $"{name}.{i}.obj")).Where(File.Exists).ToList();
    var calling = objects.Count(o => Symbols(o).Contains(("U", "Note")));
    var spread = objects.Count(o => Symbols(o).Any(s => s.Kind == "T" && s.Name.StartsWith("Step", StringComparison.Ordinal)));
    Check(objects.Count == 4 && spread > 1 && calling == 0, $"{name}: of {objects.Count} parts, {spread} define the callers and {calling} call Note, expected none");
}

// 13. Globals of constant bytes (Global.Data; Documents/architecture/core-math-library-v1-draft.md, sections 5.2 to 5.4), the backend's
//     beside the EH checks, with their machinery of -O0, -O2 and -O2 in parts: a read-only u16[4] and a writable struct of a u32[2] read
//     through their addresses, the writable one written, return what they hold; at -O0 the read-only one's symbol is in .rdata and the
//     writable one's in .data of the kept object, and a third, which no function names, has none of its bytes in the executable.
{
    const string name = "data-globals";
    ImmutableArray<byte> table = [0xB2, 0xA1, 0xD4, 0xC3, 0xF6, 0xE5, 0x18, 0x07];   // u16 0xA1B2, 0xC3D4, 0xE5F6, 0x0718
    ImmutableArray<byte> words = [0xA0, 0x86, 0x01, 0x00, 0x40, 0x0D, 0x03, 0x00];   // u32 100000, 200000
    var unused = System.Text.Encoding.ASCII.GetBytes("NCP-DATA-UNUSED!");
    Expr Table(int i) => new NativeCompiler.Hnir.Convert(new Deref(new Binary(BinaryOp.Add, new AddressOf(new GlobalRef("table")), I(i))), HType.I32);
    Expr WordAt(int i) => new Deref(new Binary(BinaryOp.Add, new AddressOf(new FieldRef(new GlobalRef("words"), "Words", "items")), I(i)));
    Expr Word(int i) => new NativeCompiler.Hnir.Convert(WordAt(i), HType.I32);
    // words[0] += table[1]; return table[0] + table[3] * 7 + words[0] + words[1] * 3;
    var main = MainOf([],
        Set(WordAt(0), new Binary(BinaryOp.Add, WordAt(0), new NativeCompiler.Hnir.Convert(Table(1), HType.U32))),
        Ret(new Binary(BinaryOp.Add, new Binary(BinaryOp.Add, Table(0), new Binary(BinaryOp.Mul, Table(3), I(7))),
            new Binary(BinaryOp.Add, Word(0), new Binary(BinaryOp.Mul, Word(1), I(3))))));
    var module = MakeModule(name, [main]) with
    {
        Capabilities = MakeModule(name, [main]).Capabilities.Add(Capabilities.GlobalData),
        Structs = [new StructDef("Words", [new Field("items", new FixedBufferType(HType.U32, 2))])],
        Globals =
        [
            new Global("table", new FixedBufferType(HType.U16, 4)) { Data = table, ReadOnly = true },
            new Global("words", new StructType("Words")) { Data = words },
            new Global("unused", new FixedBufferType(HType.U8, unused.Length)) { Data = [.. unused], ReadOnly = true },
        ],
    };
    const int expected = 0xA1B2 + 0x0718 * 7 + (100000 + 0xC3D4) + 200000 * 3;
    foreach (var (optimize, partitions, label) in new[] { (false, (int?)null, "O0"), (true, null, "O2"), (true, 4, "O2-parts") })
    {
        var exe = Path.Combine(work, $"{name}-{label}.exe");
        var result = Driver.BuildExecutable(new PassThrough(module), new SourceModule(name, [new SourceDocument(name + ".hnir", "")]), exe,
            new DriverOptions { Optimize = optimize, Partitions = partitions, KeepObject = true });
        int? code = null;
        if (result.Succeeded)
        {
            using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false })!;
            if (process.WaitForExit(10_000)) code = process.ExitCode;
            else process.Kill();
        }
        Check(code == expected, $"{name} -{label}: a read-only table and a writable one read, the writable one written: exit code {code?.ToString() ?? "(none)"}, expected {expected}"
            + (result.Messages.IsEmpty ? "" : ": " + string.Join(" | ", result.Messages)));
        if (optimize || !result.Succeeded) continue;
        var image = File.ReadAllBytes(exe);
        Check(image.AsSpan().IndexOf(unused) < 0 && image.AsSpan().IndexOf(table.AsSpan()) >= 0 && image.AsSpan().IndexOf(words.AsSpan()) >= 0,
            $"{name} -{label}: the executable holds the tables its functions name and none of the bytes of the one no function names");
        var objects = Directory.GetFiles(work, name + "-" + label + "*.obj").ToList();
        var sections = objects.SelectMany(SymbolSections).ToList();
        Check(sections.Contains(("data.table", ".rdata")) && sections.Contains(("data.words", ".data")) && !sections.Any(s => s.Name == "data.unused"),
            $"{name} -{label}: the read-only table's symbol is in .rdata and the writable one's in .data of the kept object ({string.Join(", ", objects.Select(Path.GetFileName))}): "
            + string.Join(", ", sections.Where(s => s.Name.StartsWith("data.", StringComparison.Ordinal))));
    }
}

// macOS Part 4: Itanium / DWARF exception handling verification for arm64 and x86_64 (-O2 and -O0):
// try/catch/finally, Phase-1 `when` filter before inner finally, nested try-in-finally, rethrow, and FaultsConvert trampoline.
{
    var macDir = Directory.CreateDirectory(Path.Combine(work, "macos-part4")).FullName;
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
            symbols: [ _write, _abort, _exit, __exit, _malloc, _calloc, _free, _realloc, _getenv, _sigaction, _sigaltstack, _backtrace, _dladdr, _raise, _os_unfair_lock_lock, _os_unfair_lock_unlock, _pthread_self, _pthread_get_stackaddr_np, _pthread_get_stacksize_np, __Unwind_RaiseException, __Unwind_Resume, __Unwind_GetLanguageSpecificData, __Unwind_GetRegionStart, __Unwind_GetIP, __Unwind_GetCFA, __Unwind_SetGR, __Unwind_SetIP, _bzero, ___bzero, _memcpy, _memmove, _memset, _memset_pattern16, __tlv_bootstrap, _dyld_stub_binder, ___chkstk_darwin ]
        ...
        """);

    var tr = L("t");
    var itaniumMod = MakeModule("itanium-eh", [
        Static("ThrowThroughFinally", [Param("t", TraceType)], HType.Void, [],
            new Try(Block.Of(Note(P("t"), 1), new Throw(NewError("IOError"))), [], Block.Of(Note(P("t"), 3)))),
        Static("RethrowHelper", [Param("t", TraceType)], HType.Void, [Var("e", ErrorType)],
            new Try(Block.Of(Do(Invoke("ThrowThroughFinally", P("t")))),
                [new Catch("Error", "e", null, Block.Of(new Rethrow()))],
                Block.Of(new Try(Block.Of(Note(P("t"), 5)), [new Catch("Other", null, null, Block.Of(Note(P("t"), 9)))], null)))),
        MainOf([Var("t", TraceType), Var("e", ErrorType)],
            Set(tr, NewTrace()),
            new Try(Block.Of(Do(Invoke("RethrowHelper", tr))),
                [
                    new Catch("IOError", "e", Invoke("NoteFalse", tr, I(7)), Block.Of(Note(tr, 8))),
                    new Catch("Error", "e", Invoke("NoteTrue", tr, I(2)), Block.Of(Note(tr, 4))),
                ],
                Block.Of(Note(tr, 6))),
            Ret(Value(tr)))
    ]) with
    {
        Capabilities = [Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.ExceptionFaults, Capabilities.OwnershipFree],
        Failures = ImmutableDictionary<Failure, FailureClass>.Empty
            .Add(Failure.NullReference, new FailureClass("Error", "Error.ctor"))
            .Add(Failure.AccessViolation, new FailureClass("IOError", "IOError.ctor"))
            .Add(Failure.DivideByZero, new FailureClass("Other", "Other.ctor")),
    };

    var objdump = Path.Combine(NativeCompiler.Llvm.Toolchain.LlvmBin, "llvm-objdump.exe");
    foreach (var target in new[] { TargetDescription.MacOsArm64, TargetDescription.MacOsX64 })
    {
        foreach (var optimize in new[] { true, false })
        {
            var bin = Path.Combine(macDir, $"itanium-eh-{target.Platform}-{(optimize ? "O2" : "O0")}");
            var built = Driver.BuildExecutable(new PassThrough(itaniumMod), new SourceModule("itanium-eh", [new SourceDocument("itanium-eh.hnir", "")]), bin,
                new DriverOptions { TargetDescription = target, MacOsSdk = sdkDir, Optimize = optimize });
            Check(built.Succeeded && File.Exists(bin),
                $"macos-part4 {target.Platform} {(optimize ? "-O2" : "-O0")}: Itanium/DWARF EH + Phase-1 filter + nested try-in-finally + rethrow + FaultsConvert build and link: "
                + string.Join(" | ", built.Messages));
            if (!built.Succeeded || !File.Exists(bin)) continue;
            var psi = new ProcessStartInfo(objdump) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var arg in new[] { "--macho", "--private-headers", "--syms", "--indirect-symbols", bin }) psi.ArgumentList.Add(arg);
            using var p = Process.Start(psi)!;
            var dump = p.StandardOutput.ReadToEnd();
            p.WaitForExit(10_000);
            Check(p.ExitCode == 0
                && dump.Contains("__gcc_except_tab", StringComparison.Ordinal)
                && dump.Contains("___nc_eh_personality", StringComparison.Ordinal)
                && dump.Contains("__Unwind_RaiseException", StringComparison.Ordinal)
                && dump.Contains("__Unwind_Resume", StringComparison.Ordinal)
                && dump.Contains("__Unwind_GetLanguageSpecificData", StringComparison.Ordinal)
                && dump.Contains("__Unwind_SetGR", StringComparison.Ordinal)
                && dump.Contains("__Unwind_SetIP", StringComparison.Ordinal)
                && dump.Contains("___nc_posix_fault_trampoline", StringComparison.Ordinal)
                && dump.Contains("__unwind_info", StringComparison.Ordinal)
                && !dump.Contains("__C_specific_handler", StringComparison.Ordinal)
                && !dump.Contains("RtlVirtualUnwind", StringComparison.Ordinal)
                && !dump.Contains("AddVectoredExceptionHandler", StringComparison.Ordinal),
                $"macos-part4 {target.Platform} {(optimize ? "-O2" : "-O0")}: Mach-O carries __gcc_except_tab, __nc_eh_personality, libunwind symbols, and fault trampoline with zero Windows SEH");
        }
    }
}

// Linux Part 3: Itanium / DWARF exception handling on ELF (.eh_frame + .gcc_except_table + libgcc_s)
// for linux-x64 and linux-arm64, verified structurally and live in WSL2 at -O0, -O2, and -O2 in 4 parts.
{
    var lxDir = Directory.CreateDirectory(Path.Combine(work, "linux-part3")).FullName;
    var root = new DirectoryInfo(AppContext.BaseDirectory);
    while (root is not null && !File.Exists(Path.Combine(root.FullName, "DevTools.slnx"))) root = root.Parent;
    var linuxTool = root is null ? null : Path.Combine(root.FullName, "tools", "Linux", "bin", "Release", "net10.0",
        OperatingSystem.IsWindows() ? "Linux.exe" : "Linux");

    (int Exit, string StdOut, string StdErr) RunTool(string exePath, params string[] args)
    {
        var psi = new ProcessStartInfo(exePath) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var proc = Process.Start(psi)!;
        var outTask = proc.StandardOutput.ReadToEndAsync();
        var errTask = proc.StandardError.ReadToEndAsync();
        if (!proc.WaitForExit(30_000)) { proc.Kill(); return (-1, "", "timed out"); }
        return (proc.ExitCode, outTask.Result, errTask.Result);
    }

    var hasWsl = OperatingSystem.IsWindows() && linuxTool is not null && File.Exists(linuxTool)
        && RunTool(linuxTool, "check-wsl").Exit == 0;
    var readelf = NativeCompiler.Llvm.Toolchain.LlvmReadelf;

    // Helper that checks an HNIR module on both linux-x64 and linux-arm64 across -O0, -O2, and -O2-parts.
    void ExpectLinux(string name, Module mod, int expectedExit, string what, bool checkParts = true,
        bool trace = false, Func<int, string, bool>? customCheck = null)
    {
        (bool Optimize, int? Partitions, string Label)[] configs = checkParts
            ? [(false, null, "O0"), (true, null, "O2"), (true, 4, "O2-parts")]
            : [(false, null, "O0"), (true, null, "O2")];
        foreach (var target in new[] { TargetDescription.LinuxX64, TargetDescription.LinuxArm64 })
        {
            var isArm64 = target == TargetDescription.LinuxArm64;
            if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
            var arch = isArm64 ? "arm64" : "x64";
            foreach (var (optimize, partitions, label) in configs)
            {
                var bin = Path.Combine(lxDir, $"{name}-{arch}-{label}");
                var built = Driver.BuildExecutable(new PassThrough(mod), new SourceModule(name, [new SourceDocument(name + ".hnir", "")]), bin,
                    new DriverOptions { TargetDescription = target, Optimize = optimize, Partitions = partitions, Trace = trace });
                if (!built.Succeeded || !File.Exists(bin))
                {
                    Check(false, $"linux-part3 {name} {target.Platform} -{label}: build failed: {string.Join(" | ", built.Messages)}");
                    continue;
                }
                if (!hasWsl) continue;
                var ran = RunTool(linuxTool!, "run", "--arch", arch, bin);
                var ok = customCheck is not null ? customCheck(ran.Exit, ran.StdErr) : ran.Exit == expectedExit;
                Check(ok, $"linux-part3 {name} {target.Platform} -{label}: {what}: exit {ran.Exit} (expected {expectedExit}), stderr [{ran.StdErr.Trim()}]");
            }
        }
    }

    // 3.1 Combined Itanium/DWARF ELF structure + live execution (two-pass filter, outlined try-in-finally, rethrow, FaultsConvert).
    {
        var tr = L("t");
        var combinedMod = MakeModule("lx-itanium-eh", [
            Static("ThrowThroughFinally", [Param("t", TraceType)], HType.Void, [],
                new Try(Block.Of(Note(P("t"), 1), new Throw(NewError("IOError"))), [], Block.Of(Note(P("t"), 3)))),
            Static("RethrowHelper", [Param("t", TraceType)], HType.Void, [Var("e", ErrorType)],
                new Try(Block.Of(Do(Invoke("ThrowThroughFinally", P("t")))),
                    [new Catch("Error", "e", null, Block.Of(new Rethrow()))],
                    Block.Of(new Try(Block.Of(Note(P("t"), 5)), [new Catch("Other", null, null, Block.Of(Note(P("t"), 9)))], null)))),
            MainOf([Var("t", TraceType), Var("e", ErrorType)],
                Set(tr, NewTrace()),
                new Try(Block.Of(Do(Invoke("RethrowHelper", tr))),
                    [
                        new Catch("IOError", "e", Invoke("NoteFalse", tr, I(7)), Block.Of(Note(tr, 8))),
                        new Catch("Error", "e", Invoke("NoteTrue", tr, I(2)), Block.Of(Note(tr, 4))),
                    ],
                    Block.Of(Note(tr, 6))),
                Ret(new Conditional(new Binary(BinaryOp.Eq, Value(tr), I(1372546)), I(42), I(1))))
        ]) with
        {
            Capabilities = [Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.ExceptionFaults, Capabilities.OwnershipFree],
            Failures = ImmutableDictionary<Failure, FailureClass>.Empty
                .Add(Failure.NullReference, new FailureClass("Error", "Error.ctor"))
                .Add(Failure.AccessViolation, new FailureClass("IOError", "IOError.ctor"))
                .Add(Failure.DivideByZero, new FailureClass("Other", "Other.ctor")),
        };

        foreach (var target in new[] { TargetDescription.LinuxX64, TargetDescription.LinuxArm64 })
        {
            var isArm64 = target == TargetDescription.LinuxArm64;
            if (NativeCompiler.Llvm.Toolchain.FindLinuxSysroot(isArm64) is null) continue;
            var arch = isArm64 ? "arm64" : "x64";
            foreach (var optimize in new[] { true, false })
            {
                var bin = Path.Combine(lxDir, $"lx-struct-{arch}-{(optimize ? "O2" : "O0")}");
                var built = Driver.BuildExecutable(new PassThrough(combinedMod), new SourceModule("lx-itanium-eh", [new SourceDocument("lx-itanium-eh.hnir", "")]), bin,
                    new DriverOptions { TargetDescription = target, Optimize = optimize });
                Check(built.Succeeded && File.Exists(bin),
                    $"linux-part3 struct {target.Platform} {(optimize ? "-O2" : "-O0")}: ELF build failed: {string.Join(" | ", built.Messages)}");
                if (!built.Succeeded || !File.Exists(bin)) continue;
                var sec = RunTool(readelf, "-S", "-W", bin);
                var syms = RunTool(readelf, "--syms", "--dyn-syms", "-W", bin);
                Check(sec.Exit == 0 && syms.Exit == 0
                    && sec.StdOut.Contains(".eh_frame", StringComparison.Ordinal)
                    && sec.StdOut.Contains(".eh_frame_hdr", StringComparison.Ordinal)
                    && sec.StdOut.Contains(".gcc_except_table", StringComparison.Ordinal)
                    && syms.StdOut.Contains("__nc_eh_personality", StringComparison.Ordinal)
                    && syms.StdOut.Contains("_Unwind_RaiseException", StringComparison.Ordinal)
                    && syms.StdOut.Contains("_Unwind_Resume", StringComparison.Ordinal)
                    && syms.StdOut.Contains("_Unwind_GetLanguageSpecificData", StringComparison.Ordinal)
                    && syms.StdOut.Contains("_Unwind_SetGR", StringComparison.Ordinal)
                    && syms.StdOut.Contains("_Unwind_SetIP", StringComparison.Ordinal)
                    && syms.StdOut.Contains("__nc_posix_fault_trampoline", StringComparison.Ordinal)
                    && !syms.StdOut.Contains("__C_specific_handler", StringComparison.Ordinal)
                    && !syms.StdOut.Contains("RtlVirtualUnwind", StringComparison.Ordinal)
                    && !syms.StdOut.Contains("AddVectoredExceptionHandler", StringComparison.Ordinal),
                    $"linux-part3 struct {target.Platform} {(optimize ? "-O2" : "-O0")}: ELF carries .eh_frame, .eh_frame_hdr, .gcc_except_table, __nc_eh_personality, libgcc_s _Unwind_*, and fault trampoline with zero Windows SEH");
            }
        }
        ExpectLinux("itanium-eh", combinedMod, 42, "two-pass filter, outlined try-in-finally, rethrow, and outer finally (trace 1372546)");
    }

    // 3.2 Two-pass C# order: outer filter runs before inner finally, which runs before handler.
    ExpectLinux("two-pass", MakeModule("lx-two-pass", [
        Static("ThrowThroughFinally", [Param("t", TraceType)], HType.Void, [],
            new Try(Block.Of(Note(P("t"), 1), new Throw(NewError("Error"))), [], Block.Of(Note(P("t"), 3)))),
        MainOf([Var("t", TraceType), Var("e", ErrorType)],
            Set(t, NewTrace()),
            new Try(Block.Of(Do(Invoke("ThrowThroughFinally", t))),
                [new Catch("Error", "e", Invoke("NoteTrue", t, I(2)), Block.Of(Note(t, 4)))], null),
            Ret(new Conditional(new Binary(BinaryOp.Eq, Value(t), I(1234)), I(42), I(1))))]),
        42, "body, filter, finally, handler (trace 1234)");

    // 3.3 Clauses, sibling-clause, rethrow, nested-finally, catch-and-finally, exits-share-finally.
    ExpectLinux("clauses", MakeModule("lx-clauses", [
        Static("Inner", [Param("t", TraceType)], HType.Void, [Var("o", new ClassType("Other")), Var("e", ErrorType), Var("io", new ClassType("IOError"))],
            new Try(Block.Of(new Throw(NewError("IOError"))),
            [
                new Catch("Other", "o", null, Block.Of(Note(P("t"), 9))),
                new Catch("Error", "e", Invoke("NoteFalse", P("t"), I(1)), Block.Of(Note(P("t"), 9))),
                new Catch("IOError", "io", null, Block.Of(Note(P("t"), 2))),
            ], null)),
        Static("Propagate", [Param("t", TraceType)], HType.Void, [Var("e", ErrorType)],
            new Try(Block.Of(new Throw(NewError("Other"))), [new Catch("Error", "e", null, Block.Of(Note(P("t"), 9)))], null)),
        MainOf([Var("t", TraceType), Var("o", new ClassType("Other"))],
            Set(t, NewTrace()),
            Do(Invoke("Inner", t)),
            new Try(Block.Of(Do(Invoke("Propagate", t))), [new Catch("Other", "o", null, Block.Of(Note(t, 3)))], null),
            Ret(Value(t)))]),
        123, "clauses in source order with declining filter and propagation");

    ExpectLinux("sibling-clause", MakeModule("lx-sibling", [MainOf([Var("t", TraceType), Var("e", ErrorType), Var("o", new ClassType("Other")), Var("o2", new ClassType("Other"))],
        Set(t, NewTrace()),
        new Try(Block.Of(
                new Try(Block.Of(new Throw(NewError("Error"))),
                [
                    new Catch("Error", "e", null, Block.Of(Note(t, 1), new Throw(NewError("Other")))),
                    new Catch("Other", "o", null, Block.Of(Note(t, 9))),
                ], null)),
            [new Catch("Other", "o2", null, Block.Of(Note(t, 2)))], null),
        Ret(Value(t)))]),
        12, "handler throw skips sibling clause");

    ExpectLinux("rethrow", MakeModule("lx-rethrow", [MainOf([Var("t", TraceType), Var("x", ErrorType), Var("e", ErrorType), Var("e2", ErrorType)],
        Set(t, NewTrace()),
        Set(L("x"), NewError("Error")),
        new Try(Block.Of(
                new Try(Block.Of(new Throw(L("x"))), [new Catch("Error", "e", null, Block.Of(Note(t, 1), new Rethrow()))], null)),
            [new Catch("Error", "e2", null, Block.Of(new If(new Binary(BinaryOp.Eq, L("e2"), L("x")), Block.Of(Note(t, 2)), null)))], null),
        Ret(Value(t)))]),
        12, "rethrow preserves exact exception object identity");

    ExpectLinux("catch-and-finally", MakeModule("lx-catch-finally", [MainOf([Var("t", TraceType), Var("e", ErrorType), Var("o", new ClassType("Other"))],
        Set(t, NewTrace()),
        new Try(Block.Of(
                new Try(Block.Of(new Throw(NewError("Error"))), [new Catch("Error", "e", null, Block.Of(Note(t, 1), new Throw(NewError("Other"))))],
                    Block.Of(Note(t, 2)))),
            [new Catch("Other", "o", null, Block.Of(Note(t, 3)))], null),
        Ret(Value(t)))]),
        123, "handler throws, finally runs, outer catch takes it");

    ExpectLinux("exits-share-finally", MakeModule("lx-exits", [ExitsThroughFinally(), MainOf([Var("t", TraceType), Var("ok", HType.I32)],
        [.. exits.SelectMany((e, k) => new Stmt[]
        {
            Set(t, NewTrace()),
            new If(new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Eq, Invoke("Exits", t, I(k)), I(e.Result)), new Binary(BinaryOp.Eq, Value(t), I(e.Trace))),
                Block.Of(Set(L("ok"), new Binary(BinaryOp.Add, L("ok"), I(1)))), null),
        }), Ret(L("ok"))])]),
        exits.Length, "return, break, and goto run shared finally blocks innermost first");

    // 3.4 Recursive Phase-1 `when` filter (directly validates Linux libgcc_s CFA frame lookup in ItaniumFindFrame):
    //     Rec(t, 1) -> Rec(t, 2) -> Rec(t, 3) throws Error.
    //     Phase 1: depth 3 filter notes 3 (declines), depth 2 filter notes 2 (declines), depth 1 filter notes 1 (accepts).
    //     Phase 2: depth 3 finally notes 6, depth 2 finally notes 5, depth 1 catch notes 9, depth 1 finally notes 4 -> trace 3216594.
    ExpectLinux("recursive-when-filter", MakeModule("lx-rec-when", [
        Static("CheckDepth", [Param("t", TraceType), Param("depth", HType.I32)], HType.Bool, [],
            Do(Invoke("Note", P("t"), P("depth"))),
            Ret(new Binary(BinaryOp.Eq, P("depth"), I(1)))),
        Static("Rec", [Param("t", TraceType), Param("depth", HType.I32)], HType.Void, [Var("e", ErrorType)],
            new Try(
                Block.Of(
                    new If(new Binary(BinaryOp.Eq, P("depth"), I(3)),
                        Block.Of(new Throw(NewError("Error"))),
                        Block.Of(Do(Invoke("Rec", P("t"), new Binary(BinaryOp.Add, P("depth"), I(1))))))),
                [new Catch("Error", "e", Invoke("CheckDepth", P("t"), P("depth")), Block.Of(Note(P("t"), 9)))],
                Block.Of(Do(Invoke("Note", P("t"), new Binary(BinaryOp.Add, P("depth"), I(3))))))),
        MainOf([Var("t", TraceType)],
            Set(t, NewTrace()),
            Do(Invoke("Rec", t, I(1))),
            Ret(new Conditional(new Binary(BinaryOp.Eq, Value(t), I(3216594)), I(42), I(1))))]),
        42, "recursive Phase-1 when filter binds each activation's own locals via libgcc_s CFA (trace 3216594)");

    // 3.5 Exception thrown inside a `when` filter declines cleanly and falls through to the next catch.
    ExpectLinux("filter-throws", MakeModule("lx-filter-throws", [
        Static("ThrowingFilter", [Param("t", TraceType)], HType.Bool, [],
            Note(P("t"), 1),
            new Throw(NewError("Other")),
            Ret(new Const(true, HType.Bool))),
        MainOf([Var("t", TraceType), Var("e", ErrorType), Var("e2", ErrorType)],
            Set(t, NewTrace()),
            new Try(Block.Of(new Throw(NewError("Error"))),
            [
                new Catch("Error", "e", Invoke("ThrowingFilter", t), Block.Of(Note(t, 9))),
                new Catch("Error", "e2", null, Block.Of(Note(t, 2))),
            ], null),
            Ret(Value(t)))]),
        12, "exception thrown inside a when filter declines cleanly");

    // 3.6 Lifetime on unwind: counted class with destructor & owned string field released in finally during unwind,
    //     verified with LiveObjects == 0 and --trace reporting zero leaks.
    {
        var trackedType = new ClassType("Tracked");
        var lifeMod = new Module("lx-lifetime-unwind", "hnir-test", Verifier.PlatformContract,
            [Capabilities.Strings, Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.OwnershipFree],
            [
                new ClassDef("Obj", null, [], []),
                new ClassDef("Error", "Obj", [], []),
                new ClassDef("Tracked", "Obj", [new Field("tag", HType.String)], []) { Counted = true },
            ],
            [],
            [],
            [
                new Function("Error.ctor", FunctionKind.Constructor, "Error", [Param("this", ErrorType)], HType.Void, [], Block.Of()),
                new Function("Tracked.ctor", FunctionKind.Constructor, "Tracked", [Param("this", trackedType)], HType.Void, [], Block.Of()),
                new Function("Tracked.Finalize", FunctionKind.Destructor, "Tracked", [Param("this", trackedType)], HType.Void, [],
                    Block.Of(Set(new GlobalRef("dtor_seen"), new StringLength(new FieldRef(P("this"), "Tracked", "tag"))))),
                Static("AllocAndThrow", [], HType.Void, [Var("x", trackedType)],
                    new Try(
                        Block.Of(
                            Set(L("x"), new New("Tracked", "Tracked.ctor", [])),
                            Set(new FieldRef(L("x"), "Tracked", "tag"), new Binary(BinaryOp.Add, new Const("ab", HType.String), new Const("cde", HType.String))),
                            new Throw(NewError("Error"))),
                        [],
                        Block.Of(new Release(L("x"))))),
                MainOf([Var("e", ErrorType)],
                    new Try(Block.Of(Do(Invoke("AllocAndThrow"))), [new Catch("Error", "e", null, Block.Of())], null),
                    new If(new Binary(BinaryOp.Ne, new GlobalRef("dtor_seen"), I(5)), Block.Of(Ret(I(1))), null),
                    new If(new Binary(BinaryOp.Ne, new LiveObjects(), I(0)), Block.Of(Ret(I(2))), null),
                    Ret(I(42))),
            ])
        { EntryPoint = "Main", LifetimesExplicit = true, Globals = [new Global("dtor_seen", HType.I32)] };
        ExpectLinux("lifetime-on-unwind", lifeMod, 42,
            "counted object destructor and string field release run on unwind with zero --trace leaks",
            trace: true, customCheck: (exit, stderr) => exit == 42 && !stderr.Contains("leaked", StringComparison.OrdinalIgnoreCase));
    }

    // 3.7 Unhandled exception & FailFast on Linux.
    ExpectLinux("unhandled", MakeModule("lx-unhandled", [MainOf([], new Throw(NewError("Error")), Ret(I(0)))]),
        1, "unhandled exception writes message to stderr and exits 1", checkParts: false,
        customCheck: (exit, stderr) => exit == 1 && stderr.Contains("Unhandled exception", StringComparison.Ordinal));

    ExpectLinux("failfast-in-try", MakeModule("lx-failfast", [
        Static("Fails", [], HType.Void, [], new Try(Block.Of(new FailFast(null)), [], Block.Of(new Throw(NewError("Error"))))),
        MainOf([Var("e", ErrorType)], new Try(Block.Of(Do(Invoke("Fails"))), [new Catch("Error", "e", null, Block.Of(Ret(I(7))))], null), Ret(I(0)))]),
        134, "FailFast terminates via SIGABRT without running finally or catch", checkParts: false,
        customCheck: (exit, _) => exit != 0 && exit != 7);

    // 3.8 Sealed class test and read-only/writable Global.Data on ELF.
    ExpectLinux("sealed", MakeModule("lx-sealed", [SealedTests()], ioErrorSealed: true), 123, "sealed class type test, cast, and catch");
    {
        ImmutableArray<byte> table = [0xB2, 0xA1, 0xD4, 0xC3, 0xF6, 0xE5, 0x18, 0x07];
        ImmutableArray<byte> words = [0xA0, 0x86, 0x01, 0x00, 0x40, 0x0D, 0x03, 0x00];
        Expr Table(int i) => new NativeCompiler.Hnir.Convert(new Deref(new Binary(BinaryOp.Add, new AddressOf(new GlobalRef("table")), I(i))), HType.I32);
        Expr WordAt(int i) => new Deref(new Binary(BinaryOp.Add, new AddressOf(new FieldRef(new GlobalRef("words"), "Words", "items")), I(i)));
        Expr Word(int i) => new NativeCompiler.Hnir.Convert(WordAt(i), HType.I32);
        const int expected = 0xA1B2 + 0x0718 * 7 + (100000 + 0xC3D4) + 200000 * 3;
        var sum = new Binary(BinaryOp.Add, new Binary(BinaryOp.Add, Table(0), new Binary(BinaryOp.Mul, Table(3), I(7))),
            new Binary(BinaryOp.Add, Word(0), new Binary(BinaryOp.Mul, Word(1), I(3))));
        var dataMain = MainOf([],
            Set(WordAt(0), new Binary(BinaryOp.Add, WordAt(0), new NativeCompiler.Hnir.Convert(Table(1), HType.U32))),
            Ret(new Conditional(new Binary(BinaryOp.Eq, sum, I(expected)), I(42), I(1))));
        var dataMod = MakeModule("lx-data-globals", [dataMain]) with
        {
            Capabilities = MakeModule("lx-data-globals", [dataMain]).Capabilities.Add(Capabilities.GlobalData),
            Structs = [new StructDef("Words", [new Field("items", new FixedBufferType(HType.U32, 2))])],
            Globals =
            [
                new Global("table", new FixedBufferType(HType.U16, 4)) { Data = table, ReadOnly = true },
                new Global("words", new StructType("Words")) { Data = words },
            ],
        };
        ExpectLinux("data-globals", dataMod, 42, "read-only and writable Global.Data tables on ELF");
    }
}

// Target Win32 Part 4: FS:[0] SEH (_except_handler3 + ntdll!RtlUnwind@16), catch/finally/when/rethrow/outlined-finally,
// hardware fault conversion (FaultVectored + ___nc_fault_entry), and PE32 CodeView PDBs at -O0, -O2, and -O2 in parts.
if (OperatingSystem.IsWindows())
{
    void ExpectWin32(string name, Module module, int expected, string what, bool debug = false)
    {
        var modes = debug
            ? new[] { (false, (int?)null, "O0-dbg") }
            : new[] { (false, (int?)null, "O0"), (true, (int?)null, "O2"), (true, (int?)4, "O2-parts") };
        foreach (var (optimize, partitions, label) in modes)
        {
            var exe = Path.Combine(work, $"win32-{name}-{label}.exe");
            var result = Driver.BuildExecutable(new PassThrough(module),
                new SourceModule(name, [new SourceDocument(name + ".hnir", "")]), exe,
                new DriverOptions { TargetDescription = TargetDescription.WindowsX86, Optimize = optimize, Partitions = partitions, Debug = debug });
            int? code = null;
            if (result.Succeeded)
            {
                using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardError = true })!;
                var err = process.StandardError.ReadToEndAsync();
                if (process.WaitForExit(10_000)) { code = process.ExitCode; err.Wait(); }
                else process.Kill();
            }
            Check(code == expected && (!debug || File.Exists(Path.ChangeExtension(exe, ".pdb"))),
                $"win32-{name} -{label}: {what}: exit {code?.ToString() ?? "(none)"}, expected {expected}"
                + (result.Messages.IsEmpty ? "" : ": " + string.Join(" | ", result.Messages)));
        }
    }

    // 1. Cross-frame throw through finally + when filters (false, throwing-in-filter, true) + outer finally
    var wThrow = Static("WThrow", [], HType.Void, [], new Throw(NewError("IOError")));
    var wThrough = Static("WThrough", [Param("t", TraceType)], HType.Void, [],
        new Try(Block.Of(Do(Invoke("WThrow"))), [], Block.Of(Note(P("t"), 1))));
    var wFilterThrows = Static("WFilterThrows", [Param("t", TraceType)], HType.Bool, [],
        Do(Invoke("Note", P("t"), I(2))), new Throw(NewError("Other")), Ret(new Const(true, HType.Bool)));
    var wCatchMain = MainOf([Var("t", TraceType)],
        Set(L("t"), NewTrace()),
        new Try(
            Block.Of(Do(Invoke("WThrough", L("t")))),
            [
                new Catch("IOError", null, Invoke("NoteFalse", L("t"), I(3)), Block.Of(Note(L("t"), 9))),
                new Catch("IOError", null, Invoke("WFilterThrows", L("t")), Block.Of(Note(L("t"), 9))),
                new Catch("Error", null, Invoke("NoteTrue", L("t"), I(5)), Block.Of(Note(L("t"), 4))),
            ],
            Block.Of(Note(L("t"), 6))),
        Ret(Value(L("t"))));
    // First-pass filter order: NoteFalse(3) -> WFilterThrows(2) -> NoteTrue(5); then unwind: WThrough finally(1), catch(4), outer finally(6) => 325146
    ExpectWin32("seh-when", MakeModule("win32-seh-when", [wThrow, wThrough, wFilterThrows, wCatchMain]), 325146,
        "Win32 SEH first-pass when filters, filter-throws, unwind finally, and catch");

    // 2. Rethrow + finally throws new exception + outlined finally (try/catch inside finally)
    var wNestedMain = MainOf([Var("t", TraceType)],
        Set(L("t"), NewTrace()),
        new Try(
            Block.Of(
                new Try(
                    Block.Of(
                        new Try(Block.Of(Do(Invoke("WThrow"))),
                            [new Catch("IOError", null, null, Block.Of(Note(L("t"), 1), new Rethrow()))], null)),
                    [],
                    Block.Of(
                        Note(L("t"), 2),
                        new Try(Block.Of(new Throw(NewError("Other"))),
                            [new Catch("Other", null, null, Block.Of(Note(L("t"), 3)))], null),
                        new Throw(NewError("Error"))))),
            [new Catch("Error", null, null, Block.Of(Note(L("t"), 4)))],
            Block.Of(Note(L("t"), 5))),
        Ret(Value(L("t"))));
    ExpectWin32("seh-nested", MakeModule("win32-seh-nested", [wThrow, wNestedMain]), 12345,
        "Win32 SEH rethrow, outlined finally with inner try/catch, and finally throwing");

    // 3. Hardware access violation (< 64 KB) converted to NullReference via FaultVectored + ___nc_fault_entry
    var wDeref = Static("WDeref", [Param("p", new PointerType(HType.I32))], HType.I32, [],
        Ret(new Deref(P("p")))) with { NoInline = true };
    var wFaultMain = MainOf([Var("t", TraceType), Var("v", HType.I32)],
        Set(L("t"), NewTrace()),
        new Try(
            Block.Of(
                new Try(
                    Block.Of(Set(L("v"), Invoke("WDeref", new NativeCompiler.Hnir.Convert(I(0x10), new PointerType(HType.I32))))),
                    [],
                    Block.Of(Note(L("t"), 1)))),
            [new Catch("Error", null, null, Block.Of(Note(L("t"), 2)))],
            Block.Of(Note(L("t"), 3))),
        Ret(new Binary(BinaryOp.Add, Value(L("t")), L("v"))));
    var wFaultMod = MakeModule("win32-hwfault", [wDeref, wFaultMain]) with
    {
        Capabilities = MakeModule("win32-hwfault", [wDeref, wFaultMain]).Capabilities.Add(Capabilities.ExceptionFaults),
        Failures = ImmutableDictionary<Failure, FailureClass>.Empty.Add(Failure.NullReference, new FailureClass("Error", "Error.ctor")),
    };
    ExpectWin32("hwfault", wFaultMod, 123, "Win32 hardware AV -> NullReference conversion with finally unwind");
    ExpectWin32("hwfault-pdb", wFaultMod, 123, "Win32 PE32 CodeView PDB emitted alongside -g build", debug: true);
}

if (failures > 0)
{
    Console.Error.WriteLine($"FAIL: {failures} of {checks} checks failed");
    return 1;
}
Console.WriteLine($"PASS: {checks} checks: the EH spike's checks with platform-emitted IR, and globals of constant bytes, at -O0, -O2 and -O2 in parts");
return 0;

/// <summary>Hands a prebuilt HNIR module to the driver as if a frontend had produced it; the host still verifies it.</summary>
sealed class PassThrough(Module module) : ILanguageFrontend
{
    public FrontendDescriptor Descriptor { get; } = new("hnir-test", "hnir", Verifier.PlatformContract, module.Capabilities);
    public FrontendResult Compile(SourceModule sources, FrontendOptions options) => new(module, []);
}

/// <summary>Shorthands for building the test programs, and the classes and helpers they share.</summary>
static class Build
{
    public static readonly ClassType TraceType = new("Trace");
    public static readonly ClassType ErrorType = new("Error");

    public static LocalRef L(string name) => new(name);
    public static ParamRef P(string name) => new(name);
    public static Const I(int value) => new(value, HType.I32);
    public static Call Invoke(string function, params Expr[] arguments) => new(function, [.. arguments]);
    public static Stmt Do(Expr e) => new ExprStmt(e);
    public static Stmt Set(Expr target, Expr value) => new Assign(target, value);
    public static Stmt Ret(Expr value) => new Return(value);
    public static Local Var(string name, HType type) => new(name, type);
    public static Parameter Param(string name, HType type) => new(name, type);
    public static Expr NewTrace() => new New("Trace", "Trace.ctor", []);
    public static Expr NewError(string cls) => new New(cls, cls + ".ctor", []);
    public static Expr Value(Expr trace) => new FieldRef(trace, "Trace", "value");
    public static Stmt Note(Expr trace, int n) => Do(Invoke("Note", trace, I(n)));


    public static Function Static(string name, ImmutableArray<Parameter> parameters, HType ret, ImmutableArray<Local> locals, params Stmt[] body) =>
        new(name, FunctionKind.Static, null, parameters, ret, locals, Block.Of(body));

    public static Function MainOf(ImmutableArray<Local> locals, params Stmt[] body) => Static("Main", [], HType.I32, locals, body);

    static Function Constructor(string cls) =>
        new(cls + ".ctor", FunctionKind.Constructor, cls, [new Parameter("this", new ClassType(cls))], HType.Void, [], Block.Of());

    /// <summary>The program: the shared classes and helpers, plus its own functions, with Main as the entry point; with the strings capability too where asked.</summary>
    public static Module MakeModule(string name, ImmutableArray<Function> functions, bool ioErrorSealed = false, bool strings = false)
    {
        var t = P("t");
        ImmutableArray<Function> shared =
        [
            Constructor("Trace"), Constructor("Error"), Constructor("IOError"), Constructor("Other"),
            // static void Note(Trace t, int n) => t.value = t.value * 10 + n;
            Static("Note", [Param("t", TraceType), Param("n", HType.I32)], HType.Void, [],
                Set(Value(t), new Binary(BinaryOp.Add, new Binary(BinaryOp.Mul, Value(t), I(10)), P("n")))),
            Static("NoteTrue", [Param("t", TraceType), Param("n", HType.I32)], HType.Bool, [], Do(Invoke("Note", t, P("n"))), Ret(new Const(true, HType.Bool))),
            Static("NoteFalse", [Param("t", TraceType), Param("n", HType.I32)], HType.Bool, [], Do(Invoke("Note", t, P("n"))), Ret(new Const(false, HType.Bool))),
        ];
        return new Module(name, "hnir-test", Verifier.PlatformContract,
            [Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.OwnershipFree, .. strings ? [Capabilities.Strings] : Array.Empty<string>()],
            [
                new ClassDef("Trace", null, [new Field("value", HType.I32)], []),
                new ClassDef("Error", null, [], []),
                new ClassDef("IOError", "Error", [], []) { Sealed = ioErrorSealed },
                new ClassDef("Other", null, [], []),
            ], [], [], [.. shared, .. functions]) { EntryPoint = "Main" };
    }
}
